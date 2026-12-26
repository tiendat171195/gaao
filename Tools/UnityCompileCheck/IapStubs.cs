// Stub API của gói Unity In-App Purchasing v5 (com.unity.purchasing) — chỉ những gì PawAI.Store dùng, để kiểm tra biên dịch nhánh PAWAI_IAP ngoài Unity.
// Tên + kiểu chép từ tài liệu API chính thức (docs.unity3d.com/Packages/com.unity.purchasing@5.0/api, assembly Unity.Purchasing) và trang hướng dẫn
// docs.unity.com/en-us/iap, đọc ngày 26/12/2026. Chưa đối chiếu với mã nguồn gói 5.6.2 (máy làm việc không tải được gói); nâng cấp gói thì soát lại.
using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace UnityEngine.Purchasing
{
    public enum ProductType { Consumable, NonConsumable, Subscription }

    public enum PurchaseFailureReason
    {
        PurchasingUnavailable, ExistingPurchasePending, ProductUnavailable, SignatureInvalid, UserCancelled, PaymentDeclined, DuplicateTransaction, ValidationFailure,
        StoreNotConnected, PurchaseMissing, Unknown,
    }

    public class ProductDefinition
    {
        public ProductDefinition(string id, ProductType type) { this.id = id; this.type = type; }
        public string id { get; }
        public ProductType type { get; }
    }

    public class ProductMetadata { public string localizedPriceString { get; internal set; } }

    public class Product
    {
        public ProductDefinition definition { get; internal set; }
        public ProductMetadata metadata { get; internal set; }
        public bool availableToPurchase { get; internal set; }
    }

    public class CartItem { public Product Product { get; internal set; } }

    public interface ICart { IReadOnlyList<CartItem> Items(); }

    public interface IAppleOrderInfo { string jwsRepresentation { get; } }

    public interface IOrderInfo
    {
        IAppleOrderInfo Apple { get; }
        string Receipt { get; }
        string TransactionID { get; }
    }

    public abstract class Order
    {
        public ICart CartOrdered { get; internal set; }
        public IOrderInfo Info { get; internal set; }
    }

    public class PendingOrder : Order { }
    public class ConfirmedOrder : Order { }
    public class DeferredOrder : Order { }

    public class FailedOrder : Order
    {
        public PurchaseFailureReason FailureReason { get; internal set; }
        public string Details { get; internal set; }
    }

    public class ProductFetchFailed { }
    public class StoreConnectionFailureDescription { }
    public interface IRetryPolicy { }
    public interface IGooglePlayStoreExtendedService { void SetObfuscatedAccountId(string accountId); }
    public interface IAppleStoreExtendedService { void SetAppAccountToken(Guid appAccountToken); }

    public class StoreController
    {
        public IAppleStoreExtendedService AppleStoreExtendedService => null;
        public IGooglePlayStoreExtendedService GooglePlayStoreExtendedService => null;
        public event Action<PendingOrder> OnPurchasePending { add { } remove { } }
        public event Action<Order> OnPurchaseConfirmed { add { } remove { } }
        public event Action<FailedOrder> OnPurchaseFailed { add { } remove { } }
        public event Action<DeferredOrder> OnPurchaseDeferred { add { } remove { } }
        public event Action<StoreConnectionFailureDescription> OnStoreDisconnected { add { } remove { } }
        public event Action<List<Product>> OnProductsFetched { add { } remove { } }
        public event Action<ProductFetchFailed> OnProductsFetchFailed { add { } remove { } }
        public Task Connect() => Task.CompletedTask;
        public void FetchProducts(List<ProductDefinition> productDefinitions, IRetryPolicy retryPolicy = null) { }
        public void FetchPurchases() { }
        public Product GetProductById(string productId) => null;
        public void PurchaseProduct(string productId) { }
        public void ConfirmPurchase(PendingOrder order) { }
    }

    public static class UnityIAPServices { public static StoreController StoreController(string storeName = null) => new StoreController(); }
}
