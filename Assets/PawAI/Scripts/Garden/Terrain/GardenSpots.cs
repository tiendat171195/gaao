using System.Numerics;
using PawAI.Core;

namespace PawAI.Garden
{
    /// <summary>
    /// Chỗ đặt các món trong vườn mặc định (Phase 21: gom về 1 nơi C# thuần). Trước đây số nằm rải trong View
    /// (DecorBuilder, ToyPlayground, sổ tay, hộp quà...); nay View đọc ở đây và địa hình (GardenTerrain) san phẳng
    /// đúng những chỗ này để món đồ đứng vững, không lơ lửng / lún trên dốc.
    /// </summary>
    public static class GardenSpots
    {
        /// <summary>Chỗ đặt (tọa độ mặt đất) đồ trang trí mua ở quầy. Mặt trước món nhìn về phía camera.</summary>
        public static Vector2 Decor(DecorKind kind)
        {
            switch (kind)
            {
                case DecorKind.Lanterns: return new Vector2(4.7f, 5.0f);     // sau hồ, dưới chân dốc sân tập
                case DecorKind.Bench: return new Vector2(4.9f, -3.3f);       // trước hồ, nhìn ra bãi tắm (Phase 21: lùi khỏi bờ dốc)
                case DecorKind.Windmill: return new Vector2(-5.6f, 5.6f);    // sau chòi ăn
                case DecorKind.FlowerArch: return new Vector2(-4.6f, -7.4f); // phía trước bên trái
                default: return Vector2.Zero;
            }
        }

        /// <summary>Góc xoay (độ, quanh trục đứng) của đồ trang trí.</summary>
        public static float DecorYaw(DecorKind kind) =>
            kind == DecorKind.Bench ? 25f : kind == DecorKind.Windmill ? -15f : kind == DecorKind.FlowerArch ? -20f : 0f;

        /// <summary>Chỗ để đồ chơi (bóng nằm chờ / chậu cần lông vũ / máy bong bóng).</summary>
        public static Vector2 Toy(ToyKind kind)
        {
            switch (kind)
            {
                case ToyKind.Ball: return new Vector2(1.45f, 1.15f);   // Phase 21: cạnh ổ ngủ, xa bờ hồ (bóng không tự lăn xuống nước); 13/12: lùi khỏi vách chòi
                case ToyKind.Feather: return new Vector2(-2.4f, 1.8f);
                case ToyKind.Bubbles: return new Vector2(0.4f, 3.2f);   // dưới chân dốc sân sau, cạnh lối lên sân tập
                default: return Vector2.Zero;
            }
        }

        /// <summary>Gốc cây đặt sổ tay của bé (cạnh ổ ngủ) và chỗ hộp quà bé tặng (Phase 12).</summary>
        public static readonly Vector2 BookStand = new Vector2(-1.95f, -0.75f);
        public static readonly Vector2 GiftBox = new Vector2(1.3f, -1.15f);

        /// <summary>Ổ rơm đặt trứng (cảnh nở bé đầu tiên + trứng sau khi bé mất): trên cỏ trước chòi ngủ, phía camera,
        /// để mái chòi không che (Dat, bản chạy thử 12/12: "ổ trứng để ngoài chòi đi, để trong chòi không thấy").</summary>
        public static readonly Vector2 EggNest = new Vector2(-0.8f, -1.55f);

        /// <summary>Đệm ngủ của bé: trên cỏ ngay trước chòi ngủ, phía camera (Dat 12/12: "bé ngủ trong chòi là không thấy bé, làm kiểu bé nằm trên đệm").
        /// Là chỗ bé đứng dùng khu ổ ngủ (UsePoint). 13/12: lùi hẳn ra trước chòi (trước đây đè lên mép chòi, Dat: "lỗi ổ ngủ rồi").</summary>
        public static readonly Vector2 BedCushion = new Vector2(0.3f, -1.3f);

        /// <summary>Chỗ trú mưa dưới mái hiên trước chòi ngủ (cạnh đệm, đệm thì ở ngoài trời).</summary>
        public static readonly Vector2 BedShelter = new Vector2(-0.6f, -0.62f);

        /// <summary>Hòm thư cạnh cổng đấu trường, cổng đấu trường, 3 hình nộm (so với tâm sân tập).</summary>
        public static readonly Vector2 MailboxOffset = new Vector2(-2.4f, 3.0f);
        public static readonly Vector2 ArenaGateOffset = new Vector2(0f, 3.4f);
        public static readonly Vector2[] DummyOffsets = { new Vector2(-2f, 1.3f), new Vector2(0f, 2f), new Vector2(2f, 1.3f) };

        /// <summary>Đèn nấm cạnh ổ ngủ (so với tâm ổ).</summary>
        public static readonly Vector2 NightLampOffset = new Vector2(-1.6f, 0.65f);

        /// <summary>Chòi ăn đặt lệch khỏi tâm khu một chút (so với tâm khu chòi ăn).</summary>
        public static readonly Vector2 FoodHutOffset = new Vector2(-0.6f, 0.2f);

        /// <summary>Khay đồ ăn: giữa chỗ bé đứng ăn và tâm khu chòi ăn.</summary>
        public static Vector2 FoodTray(GardenZone hut) => Vector2.Lerp(hut.UsePoint, hut.Center, 0.55f);

        /// <summary>Khe hở ở hàng rào trái cho lối mòn Thám hiểm đi ra ngoài vườn (Z từ GateZ0 tới GateZ1).</summary>
        public const float GateZ0 = 9f, GateZ1 = 11f;
    }
}
