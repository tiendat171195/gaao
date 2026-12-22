using System.Collections.Generic;

namespace PawAI.Battle.View
{
    /// <summary>Kết quả xếp hạng cho thẻ kết quả (App điền). EloBefore &lt; 0 = không đổi Elo (đấu tập / mất kết nối).</summary>
    public sealed class DuelReward
    {
        public int EloBefore = -1, EloAfter = -1;

        /// <summary>Bậc sau trận ("Vàng") + lên / xuống bậc.</summary>
        public string Tier;
        public bool Promoted, Demoted;
        public int Coins;

        /// <summary>Leo tháp: số sao tầng này sau trận (0..3), sao mới đạt thêm; -1 = không hiện hàng sao.</summary>
        public int Stars = -1;
        public int NewStars;

        /// <summary>Dòng thêm (vd "Đấu tập: không tính Elo", "Mất kết nối máy chủ").</summary>
        public List<string> Notes = new List<string>();
    }
}
