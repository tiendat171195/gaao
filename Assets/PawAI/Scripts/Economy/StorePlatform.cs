using System;
using PawAI.Core;

namespace PawAI.Economy
{
    /// <summary>Cửa hàng của máy (Google Play / App Store) đang ở đâu.</summary>
    public enum StoreState { Off = 0, Connecting = 1, Ready = 2, Failed = 3 }

    /// <summary>Vì sao lần mua không thành (đều chưa trừ tiền).</summary>
    public enum StoreFailure { Cancelled = 0, Declined = 1, NotAvailable = 2, Other = 3 }

    /// <summary>1 giao dịch đã trả tiền, cửa hàng đang giữ tới khi game báo đã giao hàng.</summary>
    public sealed class StorePurchase
    {
        public string Store;
        public string ProductId;
        public string TransactionId;

        /// <summary>Bằng chứng để máy chủ hỏi lại cửa hàng: Google = purchase token, Apple = giao dịch đã ký (JWS).</summary>
        public string Proof;

        /// <summary>Đơn hàng gốc của cửa hàng (lớp nối giữ để báo đã giao).</summary>
        public object Handle;

        public string Key => PurchaseKeys.Of(Store, TransactionId);
    }

    /// <summary>1 đơn máy chủ đang nhớ của tài khoản này.</summary>
    public struct PaidOrder
    {
        public string Key, ProductId;

        /// <summary>Cửa hàng đã hoàn tiền đơn này.</summary>
        public bool Refunded;
    }

    /// <summary>
    /// Cửa hàng tiền thật, tách khỏi luật để test được. Bản thật: PawAI.Store.UnityStore (gói Unity In-App Purchasing). Bản thử: <c>TestStore</c>.
    /// Mọi sự kiện chạy trên luồng chính. <see cref="Paid"/> có thể báo lại giao dịch cũ: người nghe phải tự chống giao 2 lần.
    /// </summary>
    public interface IStorePlatform
    {
        string Name { get; }

        /// <summary>true = bản thử, không trừ tiền thật (màn mua phải ghi rõ).</summary>
        bool IsTest { get; }

        StoreState State { get; }

        event Action<StorePurchase> Paid;
        event Action<string, StoreFailure> Failed;

        /// <summary>Chưa trả xong, chờ duyệt (phụ huynh duyệt trên iPhone, trả tiền mặt ở cửa hàng tiện lợi...). Duyệt xong thì có <see cref="Paid"/>.</summary>
        event Action<string> Deferred;

        void Start();
        void Update(float deltaSeconds);

        /// <summary>Giá đúng như cửa hàng sẽ thu, kèm ký hiệu tiền. null = cửa hàng chưa bán món này.</summary>
        string PriceOf(string productId);

        /// <summary>Mở bảng thanh toán của máy. `accountTag` = dấu tài khoản game gửi kèm (không phải thông tin cá nhân).</summary>
        void Buy(string productId, string accountTag);

        /// <summary>Đã giao hàng: cửa hàng khép giao dịch lại. Chỉ gọi sau khi món đã nằm trong file lưu.</summary>
        void Finish(StorePurchase purchase);
    }

    /// <summary>Nơi lớp nối cửa hàng thật tự đăng ký lúc mở game (asmdef PawAI.Store, chỉ có khi đã cài gói Unity In-App Purchasing).</summary>
    public static class StorePlatforms
    {
        public static Func<IStorePlatform> Real;
    }

    public enum ReceiptState
    {
        /// <summary>Máy chủ đã hỏi cửa hàng: đúng là đã trả tiền.</summary>
        Valid = 0,

        /// <summary>Biên lai giả, đã hoàn tiền, hoặc tài khoản khác dùng rồi: không giao.</summary>
        Invalid = 1,

        /// <summary>Chưa biết (mất mạng, máy chủ bận, cửa hàng chưa chốt tiền): hỏi lại sau.</summary>
        Unknown = 2,
    }

    /// <summary>Người kiểm biên lai: máy chủ riêng của game. Bản thử có bản giả chạy trên máy.</summary>
    public interface IReceiptChecker
    {
        /// <summary>Đang hỏi được, và máy chủ đã được cài để kiểm biên lai của cửa hàng này. false thì game không cho trả tiền.</summary>
        bool Ready(string store);

        /// <summary>Dấu tài khoản gửi kèm đơn hàng (băm từ mã người chơi).</summary>
        string AccountTag { get; }

        /// <summary>`done` nhận kết quả + khóa giao dịch do máy chủ tính (null = dùng khóa của máy).</summary>
        void Check(StorePurchase purchase, Action<ReceiptState, string> done);
    }
}
