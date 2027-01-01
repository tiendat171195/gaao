using System;
using System.Collections.Generic;

namespace PawAI.Core
{
    /// <summary>1 dòng cộng dồn trong sổ thu chi: việc gì, mấy lần, tổng bao nhiêu. Chỉ tăng, không bao giờ giảm.</summary>
    public sealed class BookLine
    {
        public string K;
        public int N;
        public long Sum;
    }

    /// <summary>Món đồ vào / ra túi bằng cách nào.</summary>
    public enum GoodFlow
    {
        /// <summary>Mua bằng Coin / bằng Ngọc.</summary>
        Coin = 0, Gem = 1,

        /// <summary>Thuốc tặng lần ốm đầu.</summary>
        Free = 2,

        /// <summary>Quà battle pass.</summary>
        Pass = 3,

        /// <summary>Đổi từ viên đá chưa chọn hệ.</summary>
        Swap = 4,

        /// <summary>Đã dùng.</summary>
        Use = 5,

        /// <summary>Bảng DEV.</summary>
        Dev = 6,
    }

    /// <summary>
    /// Sổ thu chi của người chơi (GDD G105, trong file lưu): mỗi lần Coin, Ngọc, đồ trong túi đổi thì ghi 1 dòng cộng dồn. Chơi không mạng thì sổ cứ ghi,
    /// có mạng thì cả file lưu lên máy chủ: máy chủ lấy hiệu với lần trước rồi tính lại bằng luật của game, không tin thẳng số Coin trong ví.
    /// Cộng dồn nên gửi lại 2 lần, mất gói giữa chừng, gửi muộn 20 ngày đều ra cùng 1 kết quả. Chỉ có số, không có chữ nào của người chơi.
    /// </summary>
    public sealed class TradeBook
    {
        /// <summary>Lúc bắt đầu ghi sổ.</summary>
        public DateTime SinceUtc;

        /// <summary>Sổ mở giữa chừng (file lưu có từ trước khi có sổ, hoặc vừa thành tài khoản mới): máy chủ nhận số đang có làm mốc, chỉ chặn số vô lý.</summary>
        public bool Old;

        /// <summary>Coin thu theo nguồn (<see cref="CoinReasons"/>), tổng Coin đã chi.</summary>
        public List<BookLine> In = new List<BookLine>();
        public long Out;

        /// <summary>Đồ vào / ra túi: khóa = "số món:cách".</summary>
        public List<BookLine> Goods = new List<BookLine>();

        /// <summary>Tổng Ngọc đã tiêu + tiêu vào việc gì ("good:31", "vip:2").</summary>
        public long GemOut;
        public List<BookLine> GemFor = new List<BookLine>();

        public void Earn(string source, int amount) => Add(In, source, 1, amount);

        public void Good(ShopGood g, GoodFlow how, int units) => Add(Goods, GoodKey(g, how), 1, units);

        /// <summary>Tiêu Ngọc vào món `what`. n = -1: vừa hủy lần tiêu đó (chưa lưu được).</summary>
        public void Gem(string what, int n = 1) => Add(GemFor, what, n, 0);

        public static string GoodKey(ShopGood g, GoodFlow how) => (int)g + ":" + (int)how;
        public static string GemGood(ShopGood g) => "good:" + (int)g;
        public static string GemVip(int season) => "vip:" + season;

        public static BookLine Find(List<BookLine> list, string key) => list?.Find(x => x != null && x.K == key);

        private static void Add(List<BookLine> list, string key, int n, long sum)
        {
            BookLine l = Find(list, key);
            if (l == null) list.Add(l = new BookLine { K = key });
            l.N += n;
            l.Sum += sum;
        }

        /// <summary>File sửa tay / lỗi: không để null.</summary>
        public void Fix()
        {
            if (In == null) In = new List<BookLine>();
            if (Goods == null) Goods = new List<BookLine>();
            if (GemFor == null) GemFor = new List<BookLine>();
        }
    }

    /// <summary>
    /// Nguồn Coin, suy từ câu lý do lúc cộng ví (ICoinWallet.Add). Máy chủ có mức trần cho từng nguồn (CoinLimits.cs), nên thêm chỗ cho Coin mới thì thêm
    /// nguồn ở đây VÀ trần ở máy chủ. Lý do lạ vào "other", trần thấp (TradeBookTests báo lỗi nếu quên).
    /// </summary>
    public static class CoinReasons
    {
        public const string CheckIn = "checkin", Dig = "dig", Wish = "wish", Gift = "gift", Bond = "bond", Birthday = "birthday", Evolve = "evolve",
                            Star = "star", Hunt = "hunt", Monsters = "monsters", Tower = "tower", Pvp = "pvp", Bot = "bot", Ad = "ad", Pass = "pass",
                            Dev = "dev", Other = "other";

        private static readonly string[] Map =
        {
            "điểm danh", CheckIn, "đào kho báu", Dig, "hiểu ý bé", Wish, "quà của bé", Gift, "tình thân", Bond, "sinh nhật", Birthday, "sao Ultimate", Star,
            "lên ", Evolve, "thám hiểm", Hunt, "sổ tay quái", Monsters, "leo tháp", Tower, "thắng PvP", Pvp, "thắng hình nộm", Bot, "xem quảng cáo", Ad,
            "battle pass", Pass, "công cụ test", Dev, "DEV", Dev,
        };

        public static string Of(string reason)
        {
            if (!string.IsNullOrEmpty(reason))
                for (int i = 0; i < Map.Length; i += 2)
                    if (reason.StartsWith(Map[i], StringComparison.Ordinal)) return Map[i + 1];
            return Other;
        }
    }
}
