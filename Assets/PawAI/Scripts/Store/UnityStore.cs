#if PAWAI_IAP
using System;
using System.Collections.Generic;
using System.Linq;
using PawAI.Core;
using PawAI.Economy;
using UnityEngine;
using UnityEngine.Purchasing;
#endif

namespace PawAI.Store
{
#if PAWAI_IAP
    /// <summary>
    /// Google Play / App Store thật qua gói chính thức Unity In-App Purchasing v5 (StoreController). Chỉ chuyển lời, không có luật: luật ở
    /// <see cref="PaymentService"/>. Tự đăng ký lúc mở game; gỡ gói khỏi Packages/manifest.json thì file này tự tắt (PAWAI_IAP) và đá chỉ bán bằng Coin.
    /// </summary>
    public sealed class UnityStore : IStorePlatform
    {
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void Register() => StorePlatforms.Real = () => new UnityStore();

        private const float ReconnectSeconds = 60f;

        private StoreController _c;
        private float _reconnectIn = -1f;

#if UNITY_IOS
        public string Name => PurchaseKeys.Apple;
#else
        public string Name => PurchaseKeys.Google;
#endif
        public bool IsTest => false;
        public StoreState State { get; private set; } = StoreState.Off;

        public event Action<StorePurchase> Paid;
        public event Action<string, StoreFailure> Failed;
        public event Action<string> Deferred;

        public void Start()
        {
            if (_c != null) return;
            _c = UnityIAPServices.StoreController();
            _c.OnPurchasePending += OnPending;   // cả đơn mới lẫn đơn cũ chưa khép
            _c.OnPurchaseConfirmed += OnConfirmed;
            _c.OnPurchaseFailed += OnFailed;
            _c.OnPurchaseDeferred += o => Deferred?.Invoke(ProductOf(o));
            _c.OnStoreDisconnected += _ => Lost();
            _c.OnProductsFetched += OnProducts;
            _c.OnProductsFetchFailed += _ => Lost();
            Connect();
        }

        private async void Connect()
        {
            State = StoreState.Connecting;
            _reconnectIn = -1f;
            try
            {
                await _c.Connect();
                _c.FetchProducts(StoreProducts.All.Select(p => new ProductDefinition(p.Id, ProductType.Consumable)).ToList());
            }
            catch (Exception e)
            {
                Debug.LogWarning("[PawAI] Chưa nối được cửa hàng: " + e.Message);
                Lost();
            }
        }

        private void Lost()
        {
            State = StoreState.Failed;
            _reconnectIn = ReconnectSeconds;
        }

        public void Update(float deltaSeconds)
        {
            if (_reconnectIn < 0f) return;
            _reconnectIn -= deltaSeconds;
            if (_reconnectIn < 0f) Connect();
        }

        private void OnProducts(List<Product> products)
        {
            State = StoreState.Ready;
            _c.FetchPurchases();   // đơn đã trả tiền mà chưa khép (app bị tắt giữa chừng) sẽ được báo lại ở OnPurchasePending
        }

        public string PriceOf(string productId)
        {
            Product p = State == StoreState.Ready ? _c.GetProductById(productId) : null;
            return p != null && p.availableToPurchase ? p.metadata.localizedPriceString : null;
        }

        public void Buy(string productId, string accountTag)
        {
            // dấu tài khoản game (băm, không phải thông tin cá nhân): 2 cửa hàng dùng để chống gian lận, máy chủ đọc lại trong biên lai
            if (!string.IsNullOrEmpty(accountTag))
            {
                _c.GooglePlayStoreExtendedService?.SetObfuscatedAccountId(accountTag);
                if (Guid.TryParse(accountTag, out Guid id)) _c.AppleStoreExtendedService?.SetAppAccountToken(id);
            }
            _c.PurchaseProduct(productId);
        }

        private static string ProductOf(Order o) => o?.CartOrdered?.Items().FirstOrDefault()?.Product?.definition?.id;

        private void OnPending(PendingOrder o)
        {
            bool apple = Name == PurchaseKeys.Apple;
            Paid?.Invoke(new StorePurchase
            {
                Store = Name,
                ProductId = ProductOf(o),
                TransactionId = o.Info.TransactionID,   // trên Google Play đây chính là purchase token
                Proof = apple ? o.Info.Apple?.jwsRepresentation : o.Info.TransactionID,
                Handle = o,
            });
        }

        private void OnFailed(FailedOrder o)
        {
            StoreFailure why = o.FailureReason == PurchaseFailureReason.UserCancelled ? StoreFailure.Cancelled
                             : o.FailureReason == PurchaseFailureReason.PaymentDeclined ? StoreFailure.Declined
                             : o.FailureReason == PurchaseFailureReason.ProductUnavailable || o.FailureReason == PurchaseFailureReason.PurchasingUnavailable ||
                               o.FailureReason == PurchaseFailureReason.StoreNotConnected ? StoreFailure.NotAvailable : StoreFailure.Other;
            if (why != StoreFailure.Cancelled) Debug.LogWarning("[PawAI] Mua lỗi: " + o.FailureReason + " · " + o.Details);
            Failed?.Invoke(ProductOf(o), why);
        }

        private static void OnConfirmed(Order o)
        {
            // khép đơn lỗi thì cửa hàng báo lại đơn này ở lần mở game sau; sổ giao dịch giữ cho không giao 2 lần
            if (o is FailedOrder f) Debug.LogWarning("[PawAI] Chưa khép được đơn: " + f.FailureReason + " · " + f.Details);
        }

        public void Finish(StorePurchase purchase)
        {
            if (purchase.Handle is PendingOrder o) _c.ConfirmPurchase(o);
        }
    }
#endif
}
