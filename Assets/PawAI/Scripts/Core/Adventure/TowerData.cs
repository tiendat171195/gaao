using System.Collections.Generic;

namespace PawAI.Core
{
    /// <summary>
    /// Tiến độ Leo tháp (GDD G53, trong file lưu game). Bé mất thì về 0 như Thám hiểm (bé mới leo lại từ tầng 1).
    /// </summary>
    public sealed class TowerData
    {
        /// <summary>Số sao (0..3) từng tầng (phần tử i = tầng i + 1). Thiếu phần tử = 0 sao (chưa qua).</summary>
        public List<int> Stars = new List<int>();

        /// <summary>Tầng thử thách đã đạt điều kiện (phần tử i = tầng i + 1; 1 = đạt).</summary>
        public List<int> Trials = new List<int>();

        /// <summary>Rương từng khối 10 tầng: bit 0 = rương boss đã nhận, bit 1 = rương sao đã nhận.</summary>
        public List<int> Chests = new List<int>();

        /// <summary>Danh hiệu "Kẻ chinh phục …" đang đeo (-1 = không đeo; số = khối đã hạ boss).</summary>
        public int Title = -1;

        public int Wins;
        public int Losses;

        /// <summary>Đánh lại tầng đã qua: ngày (số ngày từ 1/1/2000 theo giờ máy) + số lần đã nhận Coin hôm đó.</summary>
        public int RepeatDay;
        public int RepeatCount;
    }
}

namespace PawAI.Core
{
    /// <summary>Thắng 1 tầng tháp (nhiệm vụ / mẹo lắng nghe).</summary>
    public readonly struct TowerWon
    {
        public readonly int Floor;
        public readonly int Stars;
        public readonly int NewStars;
        public readonly bool FirstClear;

        public TowerWon(int floor, int stars, int newStars, bool firstClear)
        {
            Floor = floor;
            Stars = stars;
            NewStars = newStars;
            FirstClear = firstClear;
        }
    }
}
