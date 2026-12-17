using System;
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
                case DecorKind.Bench: return new Vector2(4.2f, 4.0f);        // 17/12 (Dat): gần bờ hồ, giữa sân tập và hồ, ngay dưới dãy 3 lồng đèn; quay ra ngắm ao sen
                case DecorKind.Windmill: return new Vector2(-8.0f, 10.6f);   // 17/12: trên sân sau góc trái (chỗ cũ nhường cho vườn rau cạnh góc cát)
                case DecorKind.FlowerArch: return new Vector2(-1.6f, -5.4f); // cổng hoa dẫn vào vườn rau
                default: return Vector2.Zero;
            }
        }

        /// <summary>Góc xoay (độ, quanh trục đứng) của đồ trang trí.</summary>
        public static float DecorYaw(DecorKind kind) =>
            kind == DecorKind.Bench ? BenchYaw : kind == DecorKind.Windmill ? -15f : kind == DecorKind.FlowerArch ? 60f : 0f;

        /// <summary>Ghế quay lưng về camera, mặt nhìn về tâm ao sen (Dat 16/12: "ghế nên hướng ra ao sen để ngắm").
        /// Mặt trước món (yaw 0) nhìn về -Z; xoay θ thì mặt trước = (-sin θ, -cos θ).</summary>
        public static float BenchYaw
        {
            get
            {
                Vector2 to = PondCenter - Decor(DecorKind.Bench);
                return (float)(System.Math.Atan2(-to.X, -to.Y) * 180.0 / System.Math.PI);
            }
        }

        /// <summary>Tâm ao sen (trùng tâm khu Pond trong GardenLayout).</summary>
        public static readonly Vector2 PondCenter = new Vector2(6.55f, 0.6f);

        /// <summary>Chỗ để đồ chơi (bóng nằm chờ / chậu cần lông vũ / máy bong bóng).</summary>
        public static Vector2 Toy(ToyKind kind)
        {
            switch (kind)
            {
                case ToyKind.Ball: return new Vector2(1.45f, 1.15f);   // Phase 21: cạnh ổ ngủ, xa bờ hồ (bóng không tự lăn xuống nước); 13/12: lùi khỏi vách chòi
                case ToyKind.Feather: return new Vector2(-1.6f, 2.3f);   // 17/12: nhường chỗ trước cửa nhà gỗ
                case ToyKind.Bubbles: return new Vector2(0.4f, 3.2f);   // dưới chân dốc sân sau, cạnh lối lên sân tập
                default: return Vector2.Zero;
            }
        }

        /// <summary>Gốc cây đặt sổ tay của bé (cạnh ổ ngủ) và chỗ hộp quà bé tặng (Phase 12).</summary>
        public static readonly Vector2 BookStand = new Vector2(-5.3f, -1.9f);   // 17/12: trước chòi ngủ, phía cửa nhà gỗ
        public static readonly Vector2 GiftBox = new Vector2(1.3f, -1.15f);

        /// <summary>Ổ rơm đặt trứng (cảnh nở bé đầu tiên + trứng sau khi bé mất): giữa vườn, cạnh chỗ bé xuất hiện,
        /// ngoài các lối đi (Dat 17/12: "ổ trứng thì đặt trung tâm vườn đi").</summary>
        public static readonly Vector2 EggNest = new Vector2(0.9f, -0.9f);

        /// <summary>Tâm chòi ngủ: ghép sát BÊN HÔNG nhà gỗ, phía camera, cùng sát hàng rào trái (Dat 17/12 trưa:
        /// "chòi ngủ bên hông nhà gỗ chứ k phải sau lưng"). Chòi xoay BedYaw: cửa chòi nhìn +X ra giữa vườn, cùng hướng cửa nhà gỗ.</summary>
        public static readonly Vector2 BedCenter = new Vector2(-8.6f, -1.05f);

        /// <summary>
        /// Góc xoay chòi ngủ (độ) cho cửa chòi nhìn +X, cùng hướng cửa nhà gỗ (Dat 17/12: "xoay chòi ngủ cùng hướng với nhà gỗ").
        /// File Zone_Bed.fbx có mặt mở (thấy trọn đệm) ở -Z, nhưng gắn vào game thì <see cref="PropCatalog.Fit"/> xoay mọi đồ vật
        /// 180° (FaceCamera) → trong khung chòi cửa nhìn +Z ⇒ cần +90° (bản đầu 17/12 để -90° nên cửa quay vào hàng rào trái, Dat 17/12 tối:
        /// "Chòi ngủ cũng bị ngược"). Chòi sau khi xoay chiếm x ±0,94, z ±1,17 quanh tâm.
        /// </summary>
        public const float BedYaw = 90f;

        /// <summary>Hướng cửa chòi ngủ trong vườn (x, z): cửa file -Z, bộ khớp xoay 180°, rồi xoay <see cref="BedYaw"/>.</summary>
        public static Vector2 BedDoor => YawDir(BedYaw + BedFitYaw, new Vector2(0f, -1f));

        /// <summary>Góc bộ khớp đồ vật xoay thêm cho Zone_Bed (FaceCamera, không xoay 90°).</summary>
        public const float BedFitYaw = 180f;

        /// <summary>Hướng (x, z) sau khi xoay quanh trục đứng `yaw` độ kiểu Unity (+90°: +Z → +X).</summary>
        public static Vector2 YawDir(float yaw, Vector2 dir)
        {
            double a = yaw * Math.PI / 180.0;
            float c = (float)Math.Cos(a), s = (float)Math.Sin(a);
            return new Vector2(dir.X * c + dir.Y * s, -dir.X * s + dir.Y * c);
        }

        /// <summary>Chỗ bé đứng trước cửa chòi ngủ (UsePoint của ổ ngủ): tới đây rồi nhảy qua vách thấp vào nằm trên đệm có sẵn trong chòi.
        /// 15/12 (Dat: "vừa có chòi ngủ vừa có ổ ngủ, gom lại thành 1"): bỏ đệm riêng ngoài trời, chòi là chỗ ngủ duy nhất.</summary>
        public static readonly Vector2 BedCushion = BedCenter + new Vector2(1.3f, -0.09f);   // ngay trước cửa chòi (+X), thẳng đệm (đệm lệch 3,8% bề ngang chòi)

        /// <summary>Chỗ trú mưa dưới mái hiên trước chòi ngủ.</summary>
        public static readonly Vector2 BedShelter = BedCenter + new Vector2(1.2f, -0.55f);

        /// <summary>Góc cát đi vệ sinh (16/12): góc trái phía sau, xa chỗ ăn.</summary>
        public static readonly Vector2 LitterBox = new Vector2(-6.5f, 6.4f);   // 17/12: chéo sau nhà gỗ (sau lưng nhà thì mái che mất), cạnh vườn rau

        /// <summary>Cổng vườn (16/12): biển Đi dạo + Săn quái ở góc phải phía trước, ngay trong khe hàng rào phải. Hòm thư đứng cạnh cổng.</summary>
        public static readonly Vector2 GardenGate = new Vector2(8.3f, -10.4f);
        public static readonly Vector2 Mailbox = new Vector2(6.6f, -11.7f);

        /// <summary>Cổng đấu trường, 3 hình nộm (so với tâm sân tập).</summary>
        public static readonly Vector2 ArenaGateOffset = new Vector2(0f, 3.4f);
        public static readonly Vector2[] DummyOffsets = { new Vector2(-2f, 1.3f), new Vector2(0f, 2f), new Vector2(2f, 1.3f) };

        /// <summary>Đèn nấm cạnh ổ ngủ (so với tâm ổ): góc chòi phía camera, ngoài lối vào cửa chòi.</summary>
        public static readonly Vector2 NightLampOffset = new Vector2(0.3f, -1.55f);

        /// <summary>Nhà gỗ đặt lệch khỏi tâm khu chòi ăn (17/12: nhà đứng đúng tâm khu).</summary>
        public static readonly Vector2 FoodHutOffset = Vector2.Zero;

        /// <summary>Góc xoay nhà gỗ (độ, quanh trục đứng). Model nhà có cửa nhìn +X, đầu hồi nhìn ra camera; nhà chiếm
        /// x -1,43..+1,68, z ±1,37 quanh tâm. 17/12 (Dat: "nhà gỗ như cũ đẹp hơn"): quay lại 0° như trước 16/12.</summary>
        public const float HouseYaw = 0f;

        /// <summary>Khay đồ ăn: trên cỏ ngay trước cửa nhà gỗ (cửa nhìn +X, ra giữa vườn). Dat 17/12: "khay ăn trước nhà gỗ chứ k phải bên hông".</summary>
        public static Vector2 FoodTray(GardenZone hut) => hut.Center + new Vector2(2.3f, -0.2f);

        /// <summary>Khe hở ở hàng rào PHẢI (16/12: cổng vườn góc phải phía trước) cho lối đi dạo / săn quái ra ngoài vườn (Z từ GateZ0 tới GateZ1).</summary>
        public const float GateZ0 = -11.4f, GateZ1 = -9.4f;
    }
}
