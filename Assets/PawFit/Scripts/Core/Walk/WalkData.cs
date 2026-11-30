using System.Collections.Generic;

namespace PawFit.Core
{
    /// <summary>
    /// Đi dạo cùng bé (Phase 12.4, trong file lưu game; thú mất vẫn giữ): sổ hoa ép (đếm theo loài) + số lần đi ở từng nơi.
    /// Phase 17: bản đồ khám phá của từng nơi — sương mù đã xua, điểm mốc đã tìm thấy, mốc % khám phá đã nhận thưởng.
    /// Bạn bè bé gặp khi đi dạo là của riêng từng bé (nằm trong tình thân của bé).
    /// </summary>
    public sealed class WalkData
    {
        /// <summary>Số bông đã ép theo loài hoa (chỉ số = loài hoa của nơi đi dạo).</summary>
        public List<int> Flowers = new List<int>();

        /// <summary>Số lần đã đi dạo ở từng nơi (chỉ số = nơi đi dạo).</summary>
        public List<int> Places = new List<int>();

        public int Total;

        /// <summary>Sương mù đã xua ở từng nơi (chỉ số = nơi): mỗi ô 2 m 1 bit, chuỗi base64. Rỗng / null = chưa đi.</summary>
        public List<string> Explored = new List<string>();

        /// <summary>Điểm mốc đã tìm thấy ở từng nơi (bit i = điểm mốc i của nơi đó).</summary>
        public List<int> Landmarks = new List<int>();

        /// <summary>Số mốc % khám phá đã nhận thưởng ở từng nơi (25% / 50% / 75% / hết).</summary>
        public List<int> Milestones = new List<int>();
    }

    /// <summary>Vừa đi dạo xong 1 lượt (nhiệm vụ ngày, nhật ký nghe sự kiện này). Found = số món nhặt được, Landmarks = điểm mốc mới tìm thấy.</summary>
    public readonly struct WalkDone
    {
        public readonly int Place;
        public readonly int Found;
        public readonly int Landmarks;

        public WalkDone(int place, int found, int landmarks = 0)
        {
            Place = place;
            Found = found;
            Landmarks = landmarks;
        }
    }
}
