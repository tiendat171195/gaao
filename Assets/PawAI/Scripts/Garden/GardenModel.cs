using System;
using System.Collections.Generic;
using System.Numerics;

namespace PawAI.Garden
{
    /// <summary>Các khu nằm TRÊN MAP vườn (không phải nút UI).</summary>
    /// <summary>Khu trong vườn. Bench (Phase 8.4) = ghế gỗ (16/12: vườn nào cũng có sẵn, quay ra ao sen): không nằm trong GardenLayout,
    /// bộ não giữ chỗ ghế riêng. Farm (Phase 10.2) = vườn rau 3 luống đất cong. Litter (16/12) = góc cát cho bé đi vệ sinh.</summary>
    public enum ZoneType { None = 0, FoodHut = 1, Pond = 2, TrainingGround = 3, Bed = 4, Memorial = 5, Shop = 6, Adventure = 7, Bench = 8, Farm = 9, Litter = 10 }

    /// <summary>
    /// 1 khu trong vườn. Tọa độ mặt đất dùng Vector2: X = trái/phải, Y = sâu vào trong màn hình
    /// (bên Unity đổi thành Vector3(x, 0, y)).
    /// </summary>
    public sealed class GardenZone
    {
        public readonly ZoneType Type;
        public readonly Vector2 Center;
        public readonly float Radius;

        /// <summary>Chỗ thú đứng để dùng khu này (vd trước cửa chòi ăn).</summary>
        public readonly Vector2 UsePoint;

        public GardenZone(ZoneType type, Vector2 center, float radius, Vector2 usePoint)
        {
            Type = type;
            Center = center;
            Radius = radius;
            UsePoint = usePoint;
        }
    }

    /// <summary>Bố cục vườn cố định (rộng, camera đi theo thú). Chỉ là dữ liệu + phép tính thuần.</summary>
    public sealed class GardenLayout
    {
        public Vector2 Min;
        public Vector2 Max;
        public Vector2 PetSpawn;
        public readonly List<GardenZone> Zones = new List<GardenZone>();

        /// <summary>
        /// Chỗ có thể hiện điểm đào kho báu (Phase 7.3): bãi cỏ trống, đã chừa khu, cây, đồ trang trí, lối đá.
        /// Mỗi ngày chọn vài chỗ trong danh sách này.
        /// </summary>
        public readonly List<Vector2> DigSpots = new List<Vector2>();

        /// <summary>Vườn rau (Phase 10.2): tâm từng luống đất, chỗ bé đứng chăm luống (phía sau luống, mặt nhìn về camera),
        /// giỏ quả đứng sát khay ăn trước nhà gỗ (25/12: gộp thành 1 chỗ cho ăn).</summary>
        public readonly List<Vector2> FarmPlots = new List<Vector2>();
        public readonly List<Vector2> FarmStands = new List<Vector2>();
        public Vector2 FarmBasket;

        /// <summary>`p` nằm dưới khay ăn hoặc giỏ quả (nới `margin` m): cỏ, hoa không mọc xuyên qua đó.</summary>
        public bool UnderFeeding(Vector2 p, float margin = 0f)
        {
            GardenZone hut = Get(ZoneType.FoodHut);
            return hut != null && (Vector2.Distance(p, GardenSpots.FoodTray(hut)) < 0.55f + margin || Vector2.Distance(p, FarmBasket) < 0.3f + margin);
        }

        /// <summary>Khoảng cách giữa 2 luống rau (m) và nửa bề dài luống (khớp FarmView.RowLength).</summary>
        public const float FarmPitch = 1.25f, FarmHalfRow = 1.55f;

        /// <summary>
        /// Chạm mặt đất ở `p` thì trúng luống nào, -1 = ngoài vườn rau. Lấy luống GẦN NHẤT nên không có khe chết giữa 2 luống; ngón tay thường nhắm
        /// vào thân cây (cao hơn đất) nên điểm chạm rơi ra sau luống 1 chút: trừ lại `lean`.
        /// </summary>
        public int FarmRowAt(Vector2 p, float lean = 0.12f)
        {
            int best = -1;
            float bestD = FarmPitch * 0.6f;
            for (int i = 0; i < FarmPlots.Count; i++)
            {
                if (Math.Abs(p.X - FarmPlots[i].X) > FarmHalfRow + 0.4f) continue;
                float d = Math.Abs(p.Y - lean - FarmPlots[i].Y);
                if (d >= bestD) continue;
                bestD = d;
                best = i;
            }
            return best;
        }

        /// <summary>Vườn mặc định (bố cục 16/12, Dat duyệt): góc nhà bên trái (nhà gỗ chỗ ăn + chòi ngủ ghép sát, chung hiên),
        /// ao sen bên phải giữa vườn (suối từ đồi tưởng niệm đổ vào), sân tập + đấu trường ở sân sau, vườn rau 3 luống đất cong sau
        /// nhà gỗ, góc cát đi vệ sinh ở góc trái phía sau, cổng vườn (đi dạo + săn quái) ở góc phải phía trước.
        /// Giữa vườn để trống làm bãi cỏ chơi.</summary>
        public static GardenLayout CreateDefault()
        {
            var l = new GardenLayout
            {
                Min = new Vector2(-10f, -13f),
                Max = new Vector2(10f, 14f),
                PetSpawn = new Vector2(0f, -2.5f),
            };
            // chòi ngủ ghép sát bên hông nhà gỗ, phía camera (Dat 16/12: "nhà ăn và nhà ngủ là 1"; 17/12: "chòi ngủ bên hông nhà gỗ")
            l.Zones.Add(new GardenZone(ZoneType.Bed, GardenSpots.BedCenter, 1.4f, GardenSpots.BedCushion));
            l.Zones.Add(new GardenZone(ZoneType.FoodHut, new Vector2(-8.15f, 1.6f), 1.8f, new Vector2(-5.3f, 0.8f)));   // tâm = nhà gỗ sát hàng rào trái (17/12); bé đứng ăn trước khay ngoài cửa
            // hồ tắm (Phase 21: hồ sâu thật, GardenTerrain.Pond): UsePoint = bãi cát phía giữa vườn, bé đứng đây rồi lội xuống nước
            l.Zones.Add(new GardenZone(ZoneType.Pond, new Vector2(6.55f, 0.6f), 2.6f, new Vector2(3.87f, -1.01f)));
            // sân sau: cổng thi đấu (chạm = chọn 1vs1 / Leo tháp) + 1 hình nộm cho bé cào móng, khoe chiêu (26/12)
            l.Zones.Add(new GardenZone(ZoneType.TrainingGround, new Vector2(0f, 9.5f), 3.4f, new Vector2(0f, 6.8f)));
            l.Zones.Add(new GardenZone(ZoneType.Memorial, new Vector2(8f, 12f), 1.5f, new Vector2(6.9f, 10.9f)));
            // quầy hàng (18/12, Dat: "đặt ở góc trái bên dưới của vườn, khu để dành cho sân chơi"): góc trước bên trái
            l.Zones.Add(new GardenZone(ZoneType.Shop, new Vector2(-6.8f, -8.4f), 1.5f, new Vector2(-6.1f, -6.8f)));
            // cổng vườn (16/12): góc phải phía trước, khe ở hàng rào phải (Z GateZ0..GateZ1). Biển Đi dạo + Săn quái đứng trong cổng
            l.Zones.Add(new GardenZone(ZoneType.Adventure, GardenSpots.GardenGate, 1f, GardenSpots.GardenGate + new Vector2(-1.1f, 0.2f)));
            // vườn rau: 3 luống đất cong sau lưng nhà gỗ, cạnh góc cát (17/12: "luống rau dời về gần bãi cát"; góc trước bên trái để trống làm sân chơi sau này)
            l.Zones.Add(new GardenZone(ZoneType.Farm, new Vector2(-4.0f, 4.2f), 2.2f, new Vector2(-2.0f, 3.3f)));
            for (int i = 0; i < 3; i++)
            {
                // luống chạy ngang, cong nhẹ; luống gần camera hơn ở dưới. Chỗ bé đứng chăm = phía sau luống (bé quay mặt về camera)
                // 24/12 (Dat: "khó click do 3 luống sát nhau"): cách nhau FarmPitch, bé đi lọt giữa 2 luống
                float z = 2.95f + i * FarmPitch;
                l.FarmPlots.Add(new Vector2(-4.0f, z));
                l.FarmStands.Add(new Vector2(-4.0f + (i - 1) * 0.6f, z + 0.57f));
            }
            // 25/12 (Dat: "thay vị trí giỏ trái cây gần chỗ cho ăn luôn, để gộp thành 1 chỗ cho ăn thôi"): giỏ đứng ngay sau khay ăn, phía đầu luống rau
            l.FarmBasket = GardenSpots.FoodTray(l.Get(ZoneType.FoodHut)) + new Vector2(-0.24f, 0.93f);
            // góc cát đi vệ sinh: góc trái phía sau, xa chỗ ăn (16/12)
            l.Zones.Add(new GardenZone(ZoneType.Litter, GardenSpots.LitterBox, 0.95f, GardenSpots.LitterBox + new Vector2(0.3f, -1.0f)));
            l.DigSpots.AddRange(new[]
            {
                new Vector2(-1.4f, -4.4f), new Vector2(2.5f, -10.5f), new Vector2(-3.4f, -9.6f), new Vector2(7.5f, -4.5f),
                new Vector2(1.2f, 2.8f), new Vector2(3.2f, 3.5f), new Vector2(-1.5f, -9.8f), new Vector2(6.5f, 8f),
                new Vector2(-4f, 8f), new Vector2(4.8f, -7.0f), new Vector2(3.9f, -3.3f), new Vector2(-3.6f, -6.6f),   // (3,9; −3,3): trước là (1,8; 1,8), nay chân vòm hồng đứng đó
            });
            return l;
        }

        public GardenZone Get(ZoneType type)
        {
            foreach (GardenZone z in Zones)
                if (z.Type == type) return z;
            return null;
        }

        /// <summary>Điểm p đang nằm trong khu nào (dùng để biết thả thú vào hồ / ổ).</summary>
        public ZoneType ZoneAt(Vector2 p)
        {
            foreach (GardenZone z in Zones)
                if (Vector2.Distance(p, z.Center) <= z.Radius) return z.Type;
            return ZoneType.None;
        }

        public bool Contains(Vector2 p, float margin = 0f) =>
            p.X >= Min.X + margin && p.X <= Max.X - margin && p.Y >= Min.Y + margin && p.Y <= Max.Y - margin;

        /// <summary>Kéo 1 điểm về trong biên vườn (cách mép `margin` mét).</summary>
        public Vector2 Clamp(Vector2 p, float margin = 0f) =>
            new Vector2(Clamp(p.X, Min.X + margin, Max.X - margin), Clamp(p.Y, Min.Y + margin, Max.Y - margin));

        private static float Clamp(float v, float lo, float hi) => v < lo ? lo : (v > hi ? hi : v);
    }

    /// <summary>Số liệu điều khiển + chăm sóc trong vườn (chỉnh được, không phải sửa code logic).</summary>
    public sealed class GardenConfig
    {
        // ---- Cử chỉ ----
        /// <summary>Chạm nhanh hơn ngưỡng này (giây) mới tính là "chạm".</summary>
        public float TapMaxSeconds = 0.30f;

        /// <summary>Ngón tay dịch quá ngưỡng (pixel ở 160 dpi, nhân theo DPI thật) thì thành "kéo".</summary>
        public float DragThresholdPx = 14f;

        // ---- Di chuyển ----
        public float WalkSpeed = 1.6f;
        public float RunSpeed = 3.4f;
        public float LeadSpeed = 4.2f;

        /// <summary>
        /// Bé càng nhỏ đi càng chậm (26/12, Dat: "di chuyển chân hơi nhanh, nhất là khi bé còn nhỏ"): mọi tốc độ trên nhân với số này.
        /// Theo thứ tự Baby, Child, Teen, Adult, Ultimate.
        /// </summary>
        public float[] AgeSpeed = { 0.45f, 0.53f, 0.66f, 0.84f, 0.92f };

        /// <summary>Vừa nhỏ vừa ốm thì cũng không chậm hơn mức này (0,58 m/giây): bé còn lết được về ổ trước khi bạn sốt ruột.</summary>
        public float SlowestSpeed = 0.36f;
        public float ArriveDistance = 0.4f;
        public float WanderRadius = 5f;
        public float IdleMinSeconds = 2.5f;
        public float IdleMaxSeconds = 6f;

        /// <summary>Sau lệnh của người chơi, thú chưa tự quyết trong khoảng này (giây).</summary>
        public float PlayerHoldSeconds = 10f;

        // ---- Chăm sóc ----
        /// <summary>Thả đồ ăn cách thú tối đa bấy nhiêu mét thì thú ăn.</summary>
        public float FeedReach = 1.3f;
        public float FeedSatiety = 35f;
        public float FeedMood = 4f;

        /// <summary>No từ mức này trở lên thì từ chối ăn (lắc đầu).</summary>
        public float FullSatiety = 92f;
        public float BatheHygiene = 60f;
        public float BatheMood = 3f;
        public float PetMood = 3f;

        /// <summary>Vuốt ve liên tục chỉ cộng vui mỗi bấy nhiêu giây.</summary>
        public float PetMoodCooldownSeconds = 4f;

        /// <summary>
        /// Vuốt ve = xoa qua lại trên người thú (Phase 8.2): mỗi lượt xoa cộng bấy nhiêu vui + điểm Chăm sóc,
        /// 2 lượt được cộng cách nhau ≥ StrokeCooldownSeconds. Xoa 10 giây ≈ +20 vui (chạm đơn: +3 mỗi 4 giây).
        /// </summary>
        public float StrokeMood = 1.5f;
        public float StrokeCooldownSeconds = 0.6f;
        public float StrokeCareFactor = 0.5f;

        // ---- Tự quyết của thú ----
        public float SleepyBelowEnergy = 20f;
        public float NotSleepyAboveEnergy = 95f;
        public float WakeAboveEnergy = 95f;
        public float HungryBelowSatiety = 35f;
        public float EatSeconds = 2.6f;   // Phase 24: nhai 2 miếng (vụn văng) rồi mới liếm mép / ngồi no nê

        /// <summary>1 buổi tập ở sân tập kéo dài bấy nhiêu giây.</summary>
        public float WorkoutSeconds = 4f;
        /// <summary>1 lần tắm ở hồ (Phase 21.5: lội xuống, ngâm / bơi / té nước theo loài, lội lên, lắc mình) kéo dài bấy nhiêu giây.</summary>
        public float BatheSeconds = 9f;
        public float ReactSeconds = 0.8f;

        /// <summary>Đi quá lâu chưa tới đích (bị kẹt) thì coi như đã tới.</summary>
        public float MoveTimeoutExtraSeconds = 4f;

        // ---- Thú mệt / ốm (Phase 2.1) ----
        /// <summary>Tốc độ đi so với lúc khỏe.</summary>
        public float TiredSpeedFactor = 0.85f;
        public float SickSpeedFactor = 0.65f;
        public float CriticalSpeedFactor = 0.45f;

        /// <summary>Thú ốm: năng lượng dưới mức này thì tự về ổ nằm nghỉ (nguy kịch: ngưỡng cao hơn => nằm gần như cả ngày).</summary>
        public float SickRestBelowEnergy = 60f;
        public float CriticalRestBelowEnergy = 90f;

        /// <summary>Chạm vào thú đang ốm = lau người bằng khăn ấm.</summary>
        public float WipeHygiene = 15f;
        public float WipeMood = 2f;
        public float WipeCooldownSeconds = 3f;

        /// <summary>Tắm xong được lau khăn khô lông (17/12): cộng vui.</summary>
        public float TowelMood = 6f;

        // ---- Ghế gỗ (Phase 8.4) ----
        /// <summary>Bé rảnh mà năng lượng dưới mức này thì có lúc (xác suất mỗi lần tự quyết) tự ra ghế ngồi nghỉ bấy nhiêu giây.</summary>
        public float BenchRestBelowEnergy = 65f;
        public float BenchRestChance = 0.35f;
        public float BenchRestSeconds = 9f;

        /// <summary>Mỗi lần ngồi ghế: năng lượng + vui, cộng nhiều nhất mỗi bấy nhiêu phút (ngồi liên tục không cộng mãi).</summary>
        public float BenchRestEnergy = 4f;
        public float BenchRestMood = 2f;
        public float BenchRestCooldownMinutes = 10f;

        /// <summary>Thả bé (đang dắt) cách tâm ghế dưới bấy nhiêu mét = bé lên ghế ngồi.</summary>
        public float BenchDropRadius = 1.1f;

        // ---- Ban đêm (Phase 10.1) ----
        /// <summary>Giờ đi ngủ (DayCycle.IsBedtime): năng lượng dưới mức này là bé tự về ổ (ban ngày chỉ khi dưới SleepyBelowEnergy).</summary>
        public float NightSleepyBelowEnergy = 55f;

        /// <summary>Bạn đánh thức bé lúc nửa đêm (chạm bé / dắt bé): bé thức thêm bấy nhiêu giây rồi mới buồn ngủ lại.</summary>
        public float NightWakeSnoozeSeconds = 180f;

        // ---- Giấc ngủ (sửa lỗi "mở lại game thấy bé không ngủ") ----
        /// <summary>
        /// Vừa vào vườn mà bé đang ngủ đã đủ giấc (ngủ lúc bạn tắt game): bé ngủ thêm bấy nhiêu giây cho bạn thấy bé đang ngủ,
        /// rồi mới vươn vai dậy (có báo "ngủ đủ giấc, dậy rồi"). Trước đây bé dậy ngay khung hình đầu nên trông như không hề ngủ.
        /// </summary>
        public float WakeGraceSeconds = 5f;

        /// <summary>Bé còn tỉnh (năng lượng ≥ NotSleepyAboveEnergy) mà bạn bắt vào chòi: nằm ít nhất bấy nhiêu giây rồi mới tự dậy (25/12).</summary>
        public float ForcedRestSeconds = 60f;

        /// <summary>Tới chỗ ngủ thì đi sát điểm đã chọn chừng này (m) rồi mới nằm (đi chơi thì ArriveDistance là đủ).</summary>
        public float LieDistance = 0.2f;

        /// <summary>Ngủ ngoài trời: cứ bấy nhiêu giây bé cảm thấy trời 1 lần (mưa ướt thì dậy đi chỗ khô ngủ tiếp).</summary>
        public float SleepFeelSeconds = 3f;

        /// <summary>
        /// Bé đang ngủ: chạm vào bé 1 lần chỉ làm bé cựa mình; chạm thêm trong bấy nhiêu giây mới gọi bé dậy.
        /// Chạm nhầm (vd chạm tắt dòng chữ lúc mới mở game, camera đang canh giữa bé) không làm bé thức.
        /// </summary>
        public float WakeTapWindowSeconds = 3f;
    }
}
