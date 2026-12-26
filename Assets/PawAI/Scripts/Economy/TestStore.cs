#if UNITY_EDITOR || DEVELOPMENT_BUILD || PAWAI_TEST
// Cả file này KHÔNG có trong bản phát hành: bản Release không có đường nào nhận món mà không trả tiền.
using System;
using System.Collections.Generic;
using PawAI.Core;

namespace PawAI.Economy
{
    /// <summary>Lần mua thử tới sẽ ra sao (bảng DEV chọn).</summary>
    public enum TestOutcome { Success = 0, Cancel = 1, Decline = 2, Approval = 3 }

    /// <summary>
    /// Cửa hàng giả để thử màn nạp tiền khi chưa có tài khoản cửa hàng. Giống cửa hàng thật ở chỗ khó nhất: đơn đã trả tiền nằm trong file riêng
    /// tới khi game báo đã giao, nên tắt hẳn app giữa chừng rồi mở lại thì đơn được báo lại.
    /// </summary>
    public sealed class TestStore : IStorePlatform
    {
        private const string SaveKey = "teststore";

        public sealed class Data
        {
            public int Next = 1;
            public List<StorePurchase> Unfinished = new List<StorePurchase>();
        }

        private readonly ISaveService _save;
        private readonly Data _data;
        private string _buying;
        private float _in;
        private StorePurchase _approval;
        private float _approveIn;

        public TestStore(ISaveService save)
        {
            _save = save ?? throw new ArgumentNullException(nameof(save));
            _data = save.TryLoad(SaveKey, out Data d) && d != null ? d : new Data();
        }

        public TestOutcome Outcome;

        /// <summary>Giây chờ bảng thanh toán giả.</summary>
        public float Seconds = 1f;

        public string Name => PurchaseKeys.Test;
        public bool IsTest => true;
        public StoreState State { get; set; } = StoreState.Off;
        public int Unfinished => _data.Unfinished.Count;

        public event Action<StorePurchase> Paid;
        public event Action<string, StoreFailure> Failed;
        public event Action<string> Deferred;

        public void Start()
        {
            State = StoreState.Ready;
            foreach (StorePurchase p in _data.Unfinished.ToArray()) Paid?.Invoke(p);
        }

        /// <summary>Giá gợi ý viết kiểu Việt Nam, vd "49.000 ₫".</summary>
        public string PriceOf(string productId)
        {
            StoreProduct p = StoreProducts.Of(productId);
            if (p == null) return null;
            string s = p.SuggestedVnd.ToString(System.Globalization.CultureInfo.InvariantCulture);
            for (int i = s.Length - 3; i > 0; i -= 3) s = s.Insert(i, ".");
            return s + " ₫";
        }

        public void Buy(string productId, string accountTag)
        {
            _buying = productId;
            _in = Seconds;
        }

        public void Update(float deltaSeconds)
        {
            if (_approval != null && (_approveIn -= deltaSeconds) <= 0f)
            {
                StorePurchase ok = _approval;
                _approval = null;
                Take(ok);
            }
            if (_buying == null || (_in -= deltaSeconds) > 0f) return;
            string id = _buying;
            _buying = null;
            var p = new StorePurchase { Store = Name, ProductId = id, TransactionId = "T" + _data.Next++, Proof = "test" };
            switch (Outcome)
            {
                case TestOutcome.Cancel: Failed?.Invoke(id, StoreFailure.Cancelled); break;
                case TestOutcome.Decline: Failed?.Invoke(id, StoreFailure.Declined); break;
                case TestOutcome.Approval:
                    _approval = p;
                    _approveIn = 10f;
                    Deferred?.Invoke(id);
                    break;
                default: Take(p); break;
            }
        }

        private void Take(StorePurchase p)
        {
            _data.Unfinished.Add(p);
            _save.Save(SaveKey, _data);
            Paid?.Invoke(p);
        }

        public void Finish(StorePurchase purchase)
        {
            _data.Unfinished.RemoveAll(x => x.TransactionId == purchase.TransactionId);
            _save.Save(SaveKey, _data);
        }
    }

    /// <summary>Máy chủ giả: gật mọi đơn của cửa hàng giả, hoặc giả vờ mất mạng / từ chối.</summary>
    public sealed class TestReceiptChecker : IReceiptChecker
    {
        public bool Offline, Reject;

        public bool Ready(string store) => store == PurchaseKeys.Test && !Offline;
        public string AccountTag => "test";

        public void Check(StorePurchase purchase, Action<ReceiptState, string> done) =>
            done(Offline ? ReceiptState.Unknown : Reject || purchase.Store != PurchaseKeys.Test ? ReceiptState.Invalid : ReceiptState.Valid, purchase.Key);
    }
}
#endif
