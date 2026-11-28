using System.Collections.Generic;

namespace PawFit.Core
{
    /// <summary>
    /// Đi dạo cùng bé (Phase 12.4, trong file lưu game; thú mất vẫn giữ): sổ hoa ép (đếm theo loài) + số lần đi ở từng nơi.
    /// Bạn bè bé gặp khi đi dạo là của riêng từng bé (nằm trong tình thân của bé).
    /// </summary>
    public sealed class WalkData
    {
        /// <summary>Số bông đã ép theo loài hoa (chỉ số = loài hoa của nơi đi dạo).</summary>
        public List<int> Flowers = new List<int>();

        /// <summary>Số lần đã đi dạo ở từng nơi (chỉ số = nơi đi dạo).</summary>
        public List<int> Places = new List<int>();

        public int Total;
    }

    /// <summary>Vừa đi dạo xong 1 lượt (nhiệm vụ ngày nghe sự kiện này). Found = số món nhặt được.</summary>
    public readonly struct WalkDone
    {
        public readonly int Place;
        public readonly int Found;

        public WalkDone(int place, int found)
        {
            Place = place;
            Found = found;
        }
    }
}
