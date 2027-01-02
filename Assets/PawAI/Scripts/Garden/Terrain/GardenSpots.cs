using System;
using System.Numerics;
using PawAI.Core;

namespace PawAI.Garden
{
    /// <summary>1 món đồ cảnh cố định: ô model, chỗ (x, z), góc xoay, nửa khối chặn (trong khung món) và chiều cao.</summary>
    public readonly struct DressingSpot
    {
        public readonly string Slot;
        public readonly Vector2 At, Half;
        public readonly float Yaw, Height;

        public DressingSpot(string slot, Vector2 at, float yaw, Vector2 half, float height)
        {
            Slot = slot;
            At = at;
            Yaw = yaw;
            Half = half;
            Height = height;
        }

        /// <summary>q nằm trong khối món (nới thêm `margin`).</summary>
        public bool Contains(Vector2 q, float margin = 0f)
        {
            Vector2 d = q - At;
            double a = Yaw * Math.PI / 180.0;
            float c = (float)Math.Cos(a), s = (float)Math.Sin(a);
            return Math.Abs(d.X * c - d.Y * s) < Half.X + margin && Math.Abs(d.X * s + d.Y * c) < Half.Y + margin;
        }

        /// <summary>Bán kính trùm khối món.</summary>
        public float Reach => Half.Length();
    }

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
                case DecorKind.FlowerArch: return new Vector2(2.65f, 1.55f);  // 23/12 (Dat: "tìm chỗ nào đặt cho hợp lý hơn"): bắc qua đầu lối dạo ven hồ, qua vòm là tới ghế, dây đèn lồng, cầu gỗ
                default: return Vector2.Zero;
            }
        }

        /// <summary>Góc xoay (độ, quanh trục đứng) của đồ trang trí.</summary>
        public static float DecorYaw(DecorKind kind) =>
            kind == DecorKind.Bench ? BenchYaw : kind == DecorKind.Windmill ? -15f : kind == DecorKind.FlowerArch ? 16f : 0f;   // vòm xoay theo hướng lối đi chui qua nó

        /// <summary>Điểm này có vướng 1 trong 2 chân vòm hồng không (`margin` = chừa thêm quanh chân, m). Khoảng giữa 2 chân là lối đi, chui qua được.</summary>
        public static bool ArchPost(Vector2 p, float margin = 0f)
        {
            float a = DecorYaw(DecorKind.FlowerArch) * (float)Math.PI / 180f, c = (float)Math.Cos(a), s = (float)Math.Sin(a);
            Vector2 d = p - Decor(DecorKind.FlowerArch);
            return Math.Abs(Math.Abs(d.X * c - d.Y * s) - ArchHalf) < 0.13f + margin && Math.Abs(d.X * s + d.Y * c) < 0.33f + margin;
        }

        /// <summary>Nửa khoảng cách 2 chân vòm hồng (m, tính tới giữa chân; khớp model trong garden_build.py).</summary>
        public const float ArchHalf = 0.93f;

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

        /// <summary>Bé đứng trước ghế chừng này (m, tính từ tâm ghế) rồi mới nhảy lên: ghế sâu 0,78 m, đứng gần hơn thì đầu và ngực đã lấn vào mặt ghế.</summary>
        public const float BenchStep = 1.1f;

        /// <summary>Chỗ bé đứng trước ghế gỗ trong vườn.</summary>
        public static Vector2 BenchStand => Decor(DecorKind.Bench) + Vector2.Normalize(PondCenter - Decor(DecorKind.Bench)) * BenchStep;

        /// <summary>Tâm ao sen (trùng tâm khu Pond trong GardenLayout).</summary>
        public static readonly Vector2 PondCenter = new Vector2(6.55f, 0.6f);

        /// <summary>Chỗ để đồ chơi (bóng nằm chờ / chậu cần lông vũ / máy bong bóng).</summary>
        public static Vector2 Toy(ToyKind kind)
        {
            switch (kind)
            {
                case ToyKind.Ball: return new Vector2(1.2f, 0.75f);   // giữa bãi cỏ, xa bờ hồ (bóng không tự lăn xuống nước); 23/12: lùi khỏi chân vòm hồng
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

        /// <summary>
        /// Bé nằm trong chòi quay về đâu (độ, kiểu Unity): đầu hướng ra cửa (lệch tối đa 25°, hai bên là vách), chọn phía mà camera thấy bé
        /// chếch chừng 55°: rõ cả mặt lẫn thân. Quay thẳng về camera như trước (26/12) thì chỉ thấy đầu, và đầu bé lớn chạm vách bên.
        /// </summary>
        public static float BedLieYaw(Vector2 toCam)
        {
            const double cone = 25.0, slant = 55.0;
            double door = Math.Atan2(BedDoor.X, BedDoor.Y) * 180.0 / Math.PI;
            if (toCam.LengthSquared() < 1e-4f) return (float)door;
            double cam = Turn(Math.Atan2(toCam.X, toCam.Y) * 180.0 / Math.PI - door);
            double best = 0.0, miss = double.MaxValue;
            foreach (double side in new[] { -slant, slant })
            {
                double lie = Math.Max(-cone, Math.Min(cone, cam + side)), off = Math.Abs(Math.Abs(Turn(cam - lie)) - slant);
                if (off >= miss) continue;
                miss = off;
                best = lie;
            }
            return (float)(door + best);
        }

        private static double Turn(double deg) => deg - 360.0 * Math.Round(deg / 360.0);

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
        /// 15/12 (Dat: "vừa có chòi ngủ vừa có ổ ngủ, gom lại thành 1"): bỏ đệm riêng ngoài trời. 25/12: bé tự ngủ khắp vườn (SleepSpots), chỉ vào chòi khi bạn chạm 2 lần vào chòi.</summary>
        public static readonly Vector2 BedCushion = BedCenter + new Vector2(1.3f, -0.09f);   // ngay trước cửa chòi (+X), thẳng đệm (đệm lệch 3,8% bề ngang chòi)

        /// <summary>Chỗ trú mưa dưới mái hiên trước chòi ngủ.</summary>
        public static readonly Vector2 BedShelter = BedCenter + new Vector2(1.2f, -0.55f);

        /// <summary>Góc cát đi vệ sinh (16/12): góc trái phía sau, xa chỗ ăn.</summary>
        public static readonly Vector2 LitterBox = new Vector2(-6.5f, 6.4f);   // 17/12: chéo sau nhà gỗ (sau lưng nhà thì mái che mất), cạnh vườn rau

        /// <summary>Cổng vườn (16/12): biển Đi dạo + Săn quái ở góc phải phía trước, ngay trong khe hàng rào phải. Hòm thư đứng cạnh cổng.</summary>
        public static readonly Vector2 GardenGate = new Vector2(8.3f, -10.4f);
        public static readonly Vector2 Mailbox = new Vector2(6.6f, -11.7f);

        /// <summary>Cổng thi đấu, giữa sân sau (so với tâm sân). 26/12 (Dat: "cổng thi đấu thể hiện rõ ra để dễ click"): to hơn, kéo gần lại, trước cổng để trống.</summary>
        public static readonly Vector2 ArenaGateOffset = new Vector2(0f, 2.6f);

        /// <summary>Cổng to hơn cỡ model bấy nhiêu lần (2,6 m → 3,4 m).</summary>
        public const float ArenaGateScale = 1.3f;

        /// <summary>Hình nộm (Dat 26/12: "giữ lại 1 hình nộm thôi", vật trang trí cho bé cào / khoe chiêu): lệch hẳn sang trái, không che cổng.</summary>
        public static readonly Vector2 DummyOffset = new Vector2(-1.45f, -0.95f);

        /// <summary>Hình nộm cao 1,35 m: bé chồm lên với tới bụng bao rơm.</summary>
        public const float DummyScale = 0.66f;

        /// <summary>Chạm 2 lần xuống đất cách hình nộm chừng này (m) cũng là bảo bé ra chơi với nó.</summary>
        public const float DummyReach = 1.1f;

        public static Vector2 Dummy(GardenZone yard) => yard.Center + DummyOffset;

        /// <summary>Chỗ bé đứng cào hình nộm: bên phải nó, hơi ra phía trước (người chơi thấy bé nghiêng người).</summary>
        public static Vector2 DummyStand(GardenZone yard) => Dummy(yard) + new Vector2(0.6f, -0.2f);

        /// <summary>Chỗ bé đứng khoe chiêu tầm xa vào hình nộm: lùi ra cho thấy trọn chiêu (chiêu cận chiến thì đứng ở DummyStand).</summary>
        public static Vector2 DummyShow(GardenZone yard) => Dummy(yard) + new Vector2(1.5f, -0.5f);

        /// <summary>Đèn nấm cạnh ổ ngủ (so với tâm ổ): góc chòi phía camera, ngoài lối vào cửa chòi.</summary>
        public static readonly Vector2 NightLampOffset = new Vector2(0.3f, -1.55f);

        /// <summary>Nhà gỗ đặt lệch khỏi tâm khu chòi ăn (17/12: nhà đứng đúng tâm khu).</summary>
        public static readonly Vector2 FoodHutOffset = Vector2.Zero;

        /// <summary>Góc xoay nhà gỗ (độ, quanh trục đứng). Model nhà có cửa nhìn +X, đầu hồi nhìn ra camera; nhà chiếm
        /// x -1,43..+1,68, z ±1,37 quanh tâm. 17/12 (Dat: "nhà gỗ như cũ đẹp hơn"): quay lại 0° như trước 16/12.</summary>
        public const float HouseYaw = 0f;

        /// <summary>Khay đồ ăn: trên cỏ ngay trước cửa nhà gỗ (cửa nhìn +X, ra giữa vườn). Dat 17/12: "khay ăn trước nhà gỗ chứ k phải bên hông".</summary>
        public static Vector2 FoodTray(GardenZone hut) => hut.Center + new Vector2(2.3f, -0.2f);

        /// <summary>
        /// Đồ cảnh cố định (22/12, làm lại cảnh vườn): có sẵn, không mua. Model Resources/Garden/Props/&lt;Slot&gt; dựng đúng mét, gốc = chân món,
        /// mặt trước nhìn -Z (camera) khi Yaw = 0. Địa hình san phẳng, cây cỏ tránh, bé đi vòng (Half = nửa khối chặn, 0 = đi xuyên được).
        /// </summary>
        public static readonly DressingSpot[] Dressing =
        {
            new DressingSpot("Garden_StoneLantern", new Vector2(5.36f, 3.24f), 12f, new Vector2(0.26f, 0.26f), 0.9f),    // bờ bắc hồ, giữa ghế gỗ và cửa suối: tối soi xuống mặt nước
            new DressingSpot("Garden_Barrel", new Vector2(-6.92f, -0.14f), 0f, new Vector2(0.32f, 0.32f), 0.78f),        // góc nhà hứng nước mưa (không che khay đồ ăn)
            new DressingSpot("Garden_Pots", new Vector2(-6.02f, -0.12f), 0f, new Vector2(0.3f, 0.3f), 0.34f),            // cạnh thùng hứng nước, góc nhà (25/12: nhường chỗ cạnh khay cho giỏ quả)
            new DressingSpot("Garden_WoodPile", new Vector2(-9.4f, -3.5f), -90f, new Vector2(0.72f, 0.3f), 1.15f),       // sát rào trái, quay mặt ra vườn
            new DressingSpot("Garden_BirdHouse", new Vector2(5.7f, -4.7f), 24f, new Vector2(0.1f, 0.1f), 1.9f),          // giữa bãi cỏ phía Nam hồ, xa chỗ bé đào
            // 4 chỗ bày đồ theo mùa (G118): khối chặn cố định, model đổi theo mùa (SeasonAssets)
            new DressingSpot("Season_0", new Vector2(-3.0f, 1.0f), 0f, new Vector2(0.4f, 0.36f), 1.2f),                   // giữa vườn, cạnh lối ra sân tập
            new DressingSpot("Season_1", new Vector2(-5.6f, -4.2f), -14f, new Vector2(0.44f, 0.36f), 0.9f),               // bãi cỏ trước chòi ngủ
            new DressingSpot("Season_2", new Vector2(5.1f, -2.8f), 16f, new Vector2(0.55f, 0.42f), 1.1f),                 // bờ nam hồ
            new DressingSpot("Season_3", new Vector2(-4.5f, 10.6f), -8f, new Vector2(0.5f, 0.42f), 0.6f),                 // trên sân sau, giữa cối xay và sân tập
        };

        /// <summary>Cầu gỗ vồng bắc ngang suối (dọc trục X). Số trùng BRIDGE trong Tools/Blender/garden_build.py: mặt cầu bé đi khớp đúng ván.</summary>
        public static readonly Vector2 Bridge = new Vector2(7.38f, 5.95f);
        public const float BridgeLength = 2.7f, BridgeWidth = 1.16f, BridgeRise = 0.27f, BridgeLip = 0.07f;

        /// <summary>Độ cao mặt ván so với chân cầu, `along` = lệch dọc cầu so với giữa cầu (m).</summary>
        public static float BridgeDeck(float along)
        {
            float t = 2f * along / BridgeLength;
            return BridgeLip + BridgeRise * (1f - t * t);
        }

        /// <summary>Khe hở ở hàng rào PHẢI (16/12: cổng vườn góc phải phía trước) cho lối đi dạo / săn quái ra ngoài vườn (Z từ GateZ0 tới GateZ1).</summary>
        public const float GateZ0 = -11.4f, GateZ1 = -9.4f;

        /// <summary>Hàng rào phải (có test giữ khớp với GardenLayout.Max).</summary>
        public const float GateX = 10f;
    }
}
