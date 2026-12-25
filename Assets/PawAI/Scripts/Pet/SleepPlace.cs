using System.Numerics;

namespace PawAI.Pet
{
    /// <summary>
    /// Bé đang ngủ ở đâu (Dat 25/12: "bé có thể tự ngủ bất kì đâu ngoài vườn, trên bãi cỏ, trên ghế gỗ. Chứ ko cần phải vào chòi ngủ").
    /// Bé tự ngủ thì chỉ chọn Grass / Tree / Bench / Porch; Hut chỉ khi người chơi chạm 2 lần vào chòi. Số lưu trong file (PetData.SleepPlace): đừng đổi.
    /// </summary>
    public enum SleepPlace
    {
        None = 0,
        Grass = 1,   // bãi cỏ
        Tree = 2,    // dưới tán cây (râm mát, đỡ mưa)
        Bench = 3,   // trên ghế gỗ
        Porch = 4,   // trước cửa chòi, chỗ bé vẫn trú mưa khi gần đó không có cây
        Hut = 5,     // trên đệm trong chòi ngủ (bạn bảo vào)
    }

    /// <summary>1 chỗ ngủ: loại chỗ + điểm bé đứng trên mặt đất (ghế, chòi: đứng đây rồi nhảy lên).</summary>
    public readonly struct SleepSpot
    {
        public readonly SleepPlace Place;
        public readonly Vector2 At;

        public SleepSpot(SleepPlace place, Vector2 at)
        {
            Place = place;
            At = at;
        }
    }
}
