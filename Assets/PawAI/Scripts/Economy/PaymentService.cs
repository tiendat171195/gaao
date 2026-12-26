using System;
using System.Collections.Generic;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Economy
{
    /// <summary>Vì sao lúc này chưa mua bằng tiền thật được (None = mua được).</summary>
    public enum PayBlock
    {
        None = 0,

        /// <summary>Bản này không bán bằng tiền thật (chưa có cửa hàng hoặc tính năng tắt): ẩn hẳn lựa chọn.</summary>
        NotOffered = 1,

        /// <summary>Đang nối cửa hàng.</summary>
        Connecting = 2,

        /// <summary>Không nối được cửa hàng, hoặc cửa hàng chưa bán món này.</summary>
        StoreDown = 3,

        /// <summary>Không hỏi được máy chủ kiểm biên lai: không cho trả tiền khi chưa chắc giao được hàng.</summary>
        NoServer = 4,

        /// <summary>Đang có 1 lần mua chưa xong.</summary>
        Busy = 5,
    }

    public enum PayStep
    {
        /// <summary>Bảng thanh toán của máy đang mở.</summary>
        Paying = 0,

        /// <summary>Đã trả tiền, đang hỏi máy chủ.</summary>
        Checking = 1,

        /// <summary>Đã trả tiền nhưng chưa hỏi được máy chủ: tự hỏi lại, Ngọc sẽ tới sau.</summary>
        Waiting = 2,

        /// <summary>Đơn đang chờ duyệt, chưa trừ tiền.</summary>
        Deferred = 3,

        /// <summary>Ngọc đã vào ví và đã lưu.</summary>
        Delivered = 4,

        /// <summary>Người chơi tự đóng bảng thanh toán, chưa trừ tiền.</summary>
        Cancelled = 5,

        /// <summary>Không mua được, chưa trừ tiền.</summary>
        Failed = 6,

        /// <summary>Máy chủ nói biên lai không hợp lệ: không giao.</summary>
        Rejected = 7,
    }

    /// <summary>Lần mua vừa sang bước mới (SceneFlow báo cho người chơi).</summary>
    public readonly struct PaymentStepped
    {
        public readonly PayStep Step;
        public readonly StoreProduct Product;
        public PaymentStepped(PayStep step, StoreProduct product) { Step = step; Product = product; }
    }

    /// <summary>
    /// Mua bằng tiền thật (GDD G90, C# thuần). Thứ tự cố định:
    /// cửa hàng thu tiền → máy chủ hỏi lại cửa hàng → Ngọc + khóa giao dịch vào CÙNG 1 lần lưu → mới báo cửa hàng "đã giao".
    /// <list type="bullet">
    /// <item>Tắt app / mất mạng ở bất kỳ bước nào: cửa hàng còn giữ đơn nên lần mở sau báo lại, làm tiếp từ đó.</item>
    /// <item>Đã giao mà chưa kịp báo: khóa giao dịch có trong sổ nên không giao lần 2, chỉ báo lại.</item>
    /// <item>Máy chủ giữ danh sách đã trả tiền: file lưu trên máy cũ hơn (chuyển máy) thì nhận bù ở <see cref="Reconcile"/>.</item>
    /// <item>Biên lai không hợp lệ: không giao, không khép đơn (Google tự hoàn tiền đơn không được nhận sau 3 ngày).</item>
    /// <item>Đơn đã giao rồi mới hoàn tiền: thu lại phần Ngọc chưa tiêu. Không để ví âm, không đụng món đã đổi hay bé đã tiến hóa.</item>
    /// </list>
    /// </summary>
    public sealed class PaymentService
    {
        private const float FirstRetry = 3f, MaxRetry = 300f, ForgetPaying = 120f;

        private sealed class Open
        {
            public StorePurchase Purchase;
            public StoreProduct Product;
            public bool Asking;
            public float RetryIn, Wait = FirstRetry;
        }

        private readonly IStorePlatform _store;
        private readonly IReceiptChecker _checker;
        private readonly PetService _pets;
        private readonly GemWallet _gems;
        private readonly EventBus _bus;
        private readonly ILog _log;
        private readonly List<Open> _open = new List<Open>();
        private string _paying;
        private float _payingLeft;

        public PaymentService(IStorePlatform store, IReceiptChecker checker, PetService pets, GemWallet gems, EventBus bus, ILog log = null)
        {
            _store = store;
            _checker = checker;
            _pets = pets ?? throw new ArgumentNullException(nameof(pets));
            _gems = gems ?? throw new ArgumentNullException(nameof(gems));
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
            _log = log ?? NullLog.Instance;
            if (_store == null || _checker == null) return;
            _store.Paid += OnPaid;
            _store.Failed += OnFailed;
            _store.Deferred += OnDeferred;
        }

        /// <summary>Vừa giao hàng: đẩy file lưu lên máy chủ ngay (App nối), kẻo mất máy là mất món.</summary>
        public Action Backup { get; set; }

        public IStorePlatform Store => _store;

        /// <summary>Có đang ở bản thử (không trừ tiền thật) không.</summary>
        public bool IsTest => _store != null && _store.IsTest;

        /// <summary>Số giao dịch đã trả tiền mà chưa giao xong.</summary>
        public int Waiting => _open.Count;

        public void Start() => _store?.Start();

        public string PriceOf(string productId) => _store?.PriceOf(productId);

        public PayBlock CheckBuy(string productId)
        {
            if (!Features.RealMoney || _store == null || _checker == null || StoreProducts.Of(productId) == null) return PayBlock.NotOffered;
            if (_store.State == StoreState.Off) return PayBlock.NotOffered;
            if (_store.State == StoreState.Connecting) return PayBlock.Connecting;
            if (_store.State == StoreState.Failed || _store.PriceOf(productId) == null) return PayBlock.StoreDown;
            if (_paying != null || _open.Count > 0) return PayBlock.Busy;
            return _checker.Ready(_store.Name) ? PayBlock.None : PayBlock.NoServer;
        }

        /// <summary>Mở bảng thanh toán của máy. Kết quả tới qua sự kiện <see cref="PaymentStepped"/>.</summary>
        public PayBlock Buy(string productId)
        {
            PayBlock b = CheckBuy(productId);
            if (b != PayBlock.None) return b;
            _paying = productId;
            _payingLeft = ForgetPaying;
            Step(PayStep.Paying, StoreProducts.Of(productId));
            _store.Buy(productId, _checker.AccountTag);
            return PayBlock.None;
        }

        public void Update(float deltaSeconds)
        {
            if (_store == null) return;
            _store.Update(deltaSeconds);
            if (_paying != null && (_payingLeft -= deltaSeconds) <= 0f) _paying = null;   // bảng thanh toán đóng mà không báo gì: đừng khóa nút mua mãi
            for (int i = _open.Count - 1; i >= 0; i--)
            {
                Open o = _open[i];
                if (o.Asking) continue;
                o.RetryIn -= deltaSeconds;
                if (o.RetryIn <= 0f) Ask(o);
            }
        }

        /// <summary>Vừa quay lại app hoặc vừa nối được máy chủ: hỏi lại ngay các đơn đang chờ.</summary>
        public void RetryNow()
        {
            foreach (Open o in _open) o.RetryIn = 0f;
        }

        // ------------------------------------------------------------------ cửa hàng báo về

        private void OnPaid(StorePurchase p)
        {
            StoreProduct product = StoreProducts.Of(p?.ProductId);
            if (product == null || p.Key == null)
            {
                _log.Warn("[PawAI] Cửa hàng báo món lạ: " + p?.ProductId);
                return;
            }
            if (_paying == p.ProductId) _paying = null;
            if (Ledger != null && Ledger.Has(p.Key))   // đã giao ở lần chạy trước, app tắt trước khi kịp báo
            {
                _store.Finish(p);
                return;
            }
            Open o = _open.Find(x => x.Purchase.Key == p.Key);
            if (o == null) _open.Add(o = new Open { Product = product });
            o.Purchase = p;   // giữ bản mới nhất của đơn (cửa hàng nối lại thì đơn cũ hết dùng được)
            if (!o.Asking) Ask(o);
        }

        private void OnFailed(string productId, StoreFailure why)
        {
            _paying = null;
            StoreProduct product = StoreProducts.Of(productId);
            _log.Info("[PawAI] Mua " + productId + " không thành: " + why);
            Step(why == StoreFailure.Cancelled ? PayStep.Cancelled : PayStep.Failed, product);
        }

        private void OnDeferred(string productId)
        {
            _paying = null;
            Step(PayStep.Deferred, StoreProducts.Of(productId));
        }

        // ------------------------------------------------------------------ hỏi máy chủ rồi giao

        private void Ask(Open o)
        {
            o.Asking = true;
            Step(PayStep.Checking, o.Product);
            _checker.Check(o.Purchase, (state, key) =>
            {
                o.Asking = false;
                if (!_open.Contains(o)) return;
                switch (state)
                {
                    case ReceiptState.Valid:
                        if (!Deliver(key ?? o.Purchase.Key, o.Purchase.Key, o.Product)) break;   // chưa lưu được: đơn vẫn mở, thử lại
                        _open.Remove(o);
                        _store.Finish(o.Purchase);
                        return;
                    case ReceiptState.Invalid:
                        _open.Remove(o);
                        _log.Warn("[PawAI] Máy chủ từ chối biên lai " + o.Purchase.Key);
                        Step(PayStep.Rejected, o.Product);
                        return;
                }
                o.RetryIn = o.Wait;
                o.Wait = Math.Min(MaxRetry, o.Wait * 2f);
                Step(PayStep.Waiting, o.Product);
            });
        }

        private PurchaseLedger Ledger => _pets.Purchases;

        /// <summary>Cộng Ngọc + ghi khóa vào sổ trong cùng 1 lần lưu. Đã có trong sổ thì thôi. false = chưa lưu được.</summary>
        private bool Deliver(string key, string localKey, StoreProduct product)
        {
            PurchaseLedger l = Ledger;
            if (l == null || product == null) return false;
            if (l.Has(key) || l.Has(localKey)) return true;
            try
            {
                _gems.AddPaid(product.Gems, () => { l.Add(key); l.Add(localKey); });
            }
            catch (Exception e)   // máy đầy bộ nhớ...: ví đã trả về như cũ, đừng báo cửa hàng là đã giao
            {
                l.Keys.Remove(key);
                l.Keys.Remove(localKey);
                _log.Error("[PawAI] Chưa lưu được Ngọc vừa mua: " + e.Message);
                return false;
            }
            _log.Info("[PawAI] Đã giao " + product.Gems + " Ngọc (" + key + ")");
            Step(PayStep.Delivered, product);
            Backup?.Invoke();
            return true;
        }

        /// <summary>
        /// Máy chủ gửi mọi giao dịch của tài khoản: giao bù những đơn sổ trên máy chưa có (file lưu cũ hơn lúc mua, vd vừa chuyển máy), thu lại Ngọc của đơn
        /// đã hoàn tiền, trả lại nếu việc hoàn tiền bị hủy.
        /// </summary>
        public void Reconcile(IEnumerable<PaidOrder> orders)
        {
            if (orders == null) return;
            foreach (PaidOrder e in orders)
            {
                StoreProduct product = StoreProducts.Of(e.ProductId);
                PurchaseLedger l = Ledger;
                if (product == null || string.IsNullOrEmpty(e.Key) || l == null) continue;
                if (e.Refunded || l.Refunded.Exists(x => x.Key == e.Key))
                {
                    if (l.Has(e.Key)) SettleRefund(l, e.Key, product, e.Refunded);
                    continue;   // hoàn tiền trước khi giao: khỏi giao
                }
                if (l.Has(e.Key) || _open.Exists(o => o.Purchase.Key == e.Key)) continue;   // đã giao, hoặc đang giao theo đường thường
                Deliver(e.Key, e.Key, product);
            }
        }

        private void SettleRefund(PurchaseLedger l, string key, StoreProduct product, bool refunded)
        {
            RefundedOrder was = l.Refunded.Find(x => x.Key == key);
            if (refunded == (was != null)) return;
            try
            {
                if (refunded)
                {
                    was = new RefundedOrder { Key = key, Taken = Math.Min(_gems.Gems, product.Gems) };
                    _gems.TakeRefunded(was.Taken, () => l.Refunded.Add(was));
                    _log.Info("[PawAI] Đơn " + key + " đã hoàn tiền: thu lại " + was.Taken + " Ngọc");
                }
                else _gems.Refund(was.Taken, "cửa hàng hủy việc hoàn tiền", () => l.Refunded.Remove(was));
            }
            catch (Exception e)   // chưa lưu được: lần nối máy chủ sau làm lại
            {
                if (refunded) l.Refunded.Remove(was);
                else l.Refunded.Add(was);
                _log.Error("[PawAI] Chưa lưu được việc hoàn tiền: " + e.Message);
            }
        }

        private void Step(PayStep s, StoreProduct p) => _bus.Publish(new PaymentStepped(s, p));
    }
}
