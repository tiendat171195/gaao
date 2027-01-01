namespace PawAI.Core
{
    /// <summary>
    /// Ví Ngọc Mắt Mèo trong file lưu (26/12, GDD G90): tiền tệ mua bằng tiền thật. Của người chơi nên bé mất vẫn còn nguyên. Tách khỏi ví Coin để
    /// không bao giờ lẫn hai loại tiền.
    /// </summary>
    public sealed class GemData
    {
        public int Gems;

        /// <summary>Tổng đã nhận / đã tiêu từ trước tới nay (đối chiếu khi người chơi hỏi về đơn hàng).</summary>
        public long Got;
        public long Spent;
    }

    /// <summary>Số Ngọc vừa đổi. Delta âm = vừa tiêu hoặc bị thu lại do hoàn tiền.</summary>
    public readonly struct GemsChanged
    {
        public readonly int Gems;
        public readonly int Delta;
        public readonly string Reason;

        public GemsChanged(int gems, int delta, string reason)
        {
            Gems = gems;
            Delta = delta;
            Reason = reason;
        }
    }

    /// <summary>
    /// Ví Ngọc cho mọi tính năng dùng (đá chọn hệ, thẻ VIP của battle pass...). Lấy bằng <c>Services.Get&lt;IGemWallet&gt;()</c>.
    /// <para>Tiêu: <c>if (gems.TrySpend(100, "thẻ VIP", () => data.Vip = true)) ...</c>. Việc trong `grant` nằm cùng 1 lần lưu với việc trừ Ngọc nên tắt app
    /// lúc nào cũng không mất Ngọc oan. `grant` chỉ sửa dữ liệu trong file lưu, không tự gọi Save.</para>
    /// <para>Trả lại: <c>gems.Refund(100, "hủy thẻ VIP", () => data.Vip = false)</c>.</para>
    /// </summary>
    public interface IGemWallet
    {
        int Gems { get; }

        bool CanAfford(int price);

        /// <summary>Đang không nối được máy chủ nên chưa dùng Ngọc được (GDD G105: Ngọc mua bằng tiền thật, chỉ tiêu lúc máy chủ ghi được ngay).</summary>
        bool NeedsNetwork { get; }

        /// <summary>Trừ Ngọc rồi chạy `grant`, lưu 1 lần. Không đủ, hoặc chưa lưu được: không trừ, không giao, trả false.</summary>
        bool TrySpend(int amount, string reason, System.Action grant = null, System.Action undo = null);

        /// <summary>Trả lại Ngọc của 1 lần tiêu trước đó (hủy, lỗi giao hàng).</summary>
        void Refund(int amount, string reason, System.Action takeBack = null);
    }
}
