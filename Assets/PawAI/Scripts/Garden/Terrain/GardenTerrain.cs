using System;
using System.Collections.Generic;
using System.Numerics;
using PawAI.Core;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden
{
    /// <summary>Loại mặt đất trội ở 1 điểm (màu + vân của mặt đất, chỗ mọc cỏ, tiếng bước chân).</summary>
    public enum GroundKind : byte { Grass = 0, Path = 1, Soil = 2, Sand = 3, Rock = 4, Mud = 5 }

    /// <summary>Trọng số vật liệu mặt đất ở 1 điểm (0..1, phần còn lại là cỏ).</summary>
    public struct GroundMix
    {
        public float Path, Soil, Sand, Rock, Mud;

        /// <summary>0 = cỏ khô nhạt (sân cao, ngoài rào xa), 1 = cỏ xanh mướt (gần nước, chỗ ẩm).</summary>
        public float Lush;

        public float Grass => Clamp01(1f - Path - Soil - Sand - Rock - Mud);

        public GroundKind Dominant
        {
            get
            {
                GroundKind k = GroundKind.Grass;
                float best = Grass;
                if (Path > best) { best = Path; k = GroundKind.Path; }
                if (Soil > best) { best = Soil; k = GroundKind.Soil; }
                if (Sand > best) { best = Sand; k = GroundKind.Sand; }
                if (Rock > best) { best = Rock; k = GroundKind.Rock; }
                if (Mud > best) k = GroundKind.Mud;
                return k;
            }
        }
    }

    /// <summary>Chỗ san phẳng (đặt đồ / chỗ bé đứng): trong 60% bán kính phẳng hẳn, ra tới mép thì hòa vào địa hình.</summary>
    public sealed class TerrainPad
    {
        public readonly Vector2 Center;
        public readonly float Radius;
        public readonly string Name;

        public TerrainPad(string name, Vector2 center, float radius)
        {
            Name = name;
            Center = center;
            Radius = radius;
        }
    }

    /// <summary>
    /// Hồ tắm (Phase 21): bờ uốn lượn, bãi cát thoai thoải ở hướng <see cref="BeachAngle"/> (phía giữa vườn — chỗ bé lội xuống),
    /// bờ đá dốc ở phía sau. Đáy lõm sâu dần, giữa hồ sâu <see cref="MaxDepth"/> mét.
    /// Góc tính trên mặt đất: 0 = +X (phải), π/2 = +Z (vào trong màn hình).
    /// </summary>
    public sealed class PondShape
    {
        public readonly Vector2 Center;
        public readonly float Radius0, Level, MaxDepth, BeachAngle;

        public PondShape(Vector2 center, float radius0, float level, float maxDepth, float beachAngle)
        {
            Center = center;
            Radius0 = radius0;
            Level = level;
            MaxDepth = maxDepth;
            BeachAngle = beachAngle;
        }

        /// <summary>Bán kính mép nước theo hướng (bờ uốn lượn tự nhiên, không tròn xoe).</summary>
        public float ShoreRadius(float angle) =>
            Radius0 * (1f + 0.09f * (float)Math.Sin(2f * angle + 0.5f) + 0.06f * (float)Math.Sin(3f * angle - 1.1f)
                          + 0.03f * (float)Math.Sin(5f * angle + 2f));

        /// <summary>1 = bãi cát thoai thoải (hướng BeachAngle), 0 = bờ đá dốc (phía đối diện).</summary>
        public float BeachFactor(float angle) => Smooth(0.05f, 0.85f, (float)Math.Cos(WrapAngle(angle - BeachAngle)));

        /// <summary>Bề rộng bờ dốc từ mép nước lên tới mặt cỏ (bãi cát rộng, bờ đá hẹp).</summary>
        public float BankWidth(float angle) => Lerp(0.45f, 0.95f, BeachFactor(angle));

        /// <summary>Hồ có chứa điểm p không (trong mép nước).</summary>
        public bool Contains(Vector2 p) => Depth(p) > 0f;

        /// <summary>Độ sâu nước tại p (m, &gt; 0 trong hồ, 0 trên bờ). Chưa tính gợn đáy (gợn ≤ 4 cm ở giữa hồ).</summary>
        public float Depth(Vector2 p) => Depth(p, out _, out _);

        /// <summary>Độ sâu + `s` = khoảng cách tới tâm / bán kính bờ (0 giữa hồ, 1 ở mép nước) + hướng.</summary>
        public float Depth(Vector2 p, out float s, out float angle)
        {
            Vector2 d = p - Center;
            float r = d.Length();
            angle = (float)Math.Atan2(d.Y, d.X);
            s = r / ShoreRadius(angle);
            if (s >= 1f) return 0f;
            float b = BeachFactor(angle);
            float om = 1f - s;
            float beach = 0.75f * (float)Math.Pow(om, 1.6) + 0.25f * (1f - s * s);   // thoai thoải: lội vào dần dần
            float s2 = s * s;
            float rock = 1f - s2 * s2;                                                // bờ đá: xuống sâu ngay
            return MaxDepth * Lerp(rock, beach, b);
        }

        /// <summary>Điểm cách mép nước `offset` m theo hướng `angle` (dương = lên bờ, âm = xuống nước).</summary>
        public Vector2 ShorePoint(float angle, float offset) =>
            Center + new Vector2((float)Math.Cos(angle), (float)Math.Sin(angle)) * (ShoreRadius(angle) + offset);

        /// <summary>Điểm trên bãi tắm (hướng BeachAngle) cách mép nước `offset` m.</summary>
        public Vector2 BeachPoint(float offset) => ShorePoint(BeachAngle, offset);
    }

    /// <summary>Mặt nước nuôi được cá koi, vịt: hồ sen trong vườn (<see cref="GardenTerrain"/>), ao sen trên đường đi dạo (WalkPondWater).</summary>
    public interface IPondWater
    {
        PondShape Shape { get; }
        float Level { get; }

        /// <summary>Độ sâu nước tại p (m), 0 = trên bờ.</summary>
        float DepthAt(Vector2 p);
    }

    /// <summary>Loại cây chính của 1 lùm ngoài rào.</summary>
    public enum GroveKind : byte { Oak = 0, Birch = 1, Pine = 2, Cherry = 3 }

    /// <summary>Một lùm cây ngoài hàng rào: tâm, bán kính (m), loại cây chính.</summary>
    public readonly struct Grove
    {
        public readonly GroveKind Kind;
        public readonly Vector2 At;
        public readonly float Radius;

        public Grove(GroveKind kind, float x, float z, float radius)
        {
            Kind = kind;
            At = new Vector2(x, z);
            Radius = radius;
        }
    }

    /// <summary>
    /// Địa hình vườn (Phase 21, C# thuần): độ cao mặt đất mọi chỗ (trong vườn + đồi núi ngoài rào), hồ tắm sâu,
    /// suối nhỏ từ đồi tưởng niệm đổ thác xuống hồ, lối mòn, chỗ san phẳng để đặt đồ. Unity dựng lưới + collider + NavMesh
    /// từ đây; đồ vật, bé, camera, chạm đất đều hỏi độ cao ở đây (không còn mặt đất phẳng y = 0).
    ///
    /// Hình dạng (vườn mặc định, X −10..10, Z −13..14):
    /// - Đồng cỏ giữa vườn cao ~0 m, gợn rất nhẹ (≤ 7 cm) cho tự nhiên.
    /// - Sân sau cao <see cref="TerraceHeight"/> (0,7 m) hình chữ U: giữa nhô ra trước (sân tập + cổng đấu trường ở trên cao),
    ///   2 bên lùi ra sau chừa chỗ cho đèn lồng / cối xay gió. Dốc lên sân rộng 3 m, ≤ 25° (bé đi lên được).
    /// - Đồi nhỏ đỉnh bằng ở góc tưởng niệm (+0,4 m), suối chảy ra từ sườn đồi, đổ thác qua mép sân sau xuống hồ.
    /// - Hồ tắm sâu 1,3 m, mặt nước thấp hơn cỏ 22 cm: bãi cát thoai thoải phía giữa vườn, bờ đá dốc phía sau.
    /// - Ngoài rào: đồi thấp 2 bên, đồi cao dần phía sau (tới ~18 m ở xa), phía trước thoải xuống rồi lên đồi xa.
    /// </summary>
    public sealed class GardenTerrain : IPondWater
    {
        public const float TerraceHeight = 0.7f;
        public const float TerraceHalf = 1.5f;
        public const float KnollHeight = 0.4f, KnollFlat = 2.5f, KnollRadius = 3.9f;
        public const float StreamHalfWidth = 0.3f, StreamDepth = 0.15f, StreamWater = 0.06f;
        public const float RippleAmp = 0.07f;

        /// <summary>Lưới mịn trong vườn (lưới địa hình + collider), ngoài vùng này là lưới thưa của đồi núi (dải bìa rừng: xem <see cref="EdgeBand"/>).</summary>
        public static readonly Vector2 DetailMin = new Vector2(-14f, -17f), DetailMax = new Vector2(14f, 18f);

        /// <summary>Quanh vùng lưới mịn thêm một dải bấy nhiêu mét lưới vừa (23/12): đường mòn + mảng màu đồng cỏ sát rào không gãy góc.</summary>
        public const float EdgeBand = 6f;

        /// <summary>Địa hình kéo ra tới đây (sương dày hẳn ở 70 m nên mép không bao giờ thấy).</summary>
        public const float FarExtent = 115f;

        public readonly GardenLayout Layout;
        public readonly PondShape Pond;
        public readonly Vector2 KnollCenter;
        public readonly List<TerrainPad> Pads = new List<TerrainPad>();

        /// <summary>Lối mòn đã làm mịn (rải đá lát, không mọc cỏ).</summary>
        public readonly List<List<Vector2>> Paths = new List<List<Vector2>>();

        /// <summary>
        /// Đường mòn ngoài hàng rào (23/12): chỉ để nhìn, bé không đi ra đó. Để riêng, không gộp vào <see cref="Paths"/>, nên cách xếp đồ trong vườn giữ nguyên.
        /// </summary>
        public readonly List<List<Vector2>> Trails = new List<List<Vector2>>();

        /// <summary>Suối nhỏ đã làm mịn: điểm đầu = mạch nước ở sườn đồi tưởng niệm, điểm cuối = đổ vào hồ.</summary>
        public readonly List<Vector2> Stream;

        /// <summary>Chỗ suối đổ thác qua mép sân sau (vách đá dựng đứng ~0,7 m).</summary>
        public readonly Vector2 CascadeAt;

        /// <summary>
        /// Vũng nước dưới chân thác (16/12): lòng suối loe rộng + sâu hơn chút ngay chỗ nước đổ xuống, có bọt + gợn tròn.
        /// `CascadeAlong` / `PoolAlong` = quãng đường dọc suối (m, tính từ mạch nước) tới mép thác / tâm vũng.
        /// </summary>
        public readonly Vector2 PoolAt;
        public readonly float CascadeAlong, PoolAlong;
        public const float PoolHalf = 0.45f, PoolWiden = 0.2f, PoolDeepen = 0.05f;

        /// <summary>Độ dài suối (m, dọc dòng).</summary>
        public readonly float StreamLength;

        private readonly float _streamMinX, _streamMaxX, _streamMinZ, _streamMaxZ;
        private readonly Route _streamRoute;
        private readonly Route[] _pathRoutes, _trailRoutes;   // bản tính sẵn của Paths / Trails để đo khoảng cách nhanh
        private readonly float[] _streamLevel;   // độ cao mặt nước mỗi LevelStep m dọc suối (chỉ đi xuống)
        private const float LevelStep = 0.1f;

        public GardenTerrain(GardenLayout layout)
        {
            Layout = layout;
            GardenZone pond = layout.Get(ZoneType.Pond);
            Pond = new PondShape(pond != null ? pond.Center : new Vector2(6.55f, 0.6f), 2.55f, -0.22f, 1.3f, -2.6f);
            GardenZone memorial = layout.Get(ZoneType.Memorial);
            KnollCenter = memorial != null ? memorial.Center + new Vector2(0.3f, 0.2f) : new Vector2(8.3f, 12.2f);

            // 22/12: uốn khúc như suối thật (trước là 1 dải gần thẳng), chỗ thắt chỗ phình theo StreamHalf
            Stream = CatmullRom(new[]
            {
                new Vector2(9.3f, 9.9f), new Vector2(8.9f, 8.9f), new Vector2(8.3f, 8.0f), new Vector2(8.08f, 7.6f),
                new Vector2(7.96f, 6.85f), new Vector2(7.4f, 6.1f), new Vector2(7.3f, 5.3f), new Vector2(7.82f, 4.5f),
                new Vector2(7.78f, 3.65f), new Vector2(7.38f, 2.7f),
            }, 6);
            StreamLength = PolylineLength(Stream);
            _streamRoute = new Route(Stream);
            CascadeAt = new Vector2(8.12f, TerraceZ(8.12f));
            PolylineDistance(Stream, CascadeAt, out CascadeAlong);
            PoolAlong = CascadeAlong + 0.55f;
            PoolAt = PolylinePoint(Stream, PoolAlong, out _);
            _streamMinX = float.MaxValue;
            _streamMaxX = float.MinValue;
            _streamMinZ = float.MaxValue;
            _streamMaxZ = float.MinValue;
            foreach (Vector2 p in Stream)
            {
                _streamMinX = Math.Min(_streamMinX, p.X - 1f);
                _streamMaxX = Math.Max(_streamMaxX, p.X + 1f);
                _streamMinZ = Math.Min(_streamMinZ, p.Y - 1f);
                _streamMaxZ = Math.Max(_streamMaxZ, p.Y + 1f);
            }

            BuildPaths(layout);
            BuildTrails();
            _pathRoutes = Paths.ConvertAll(l => new Route(l)).ToArray();
            _trailRoutes = Trails.ConvertAll(l => new Route(l)).ToArray();
            BuildPads(layout);
            _streamLevel = new float[(int)Math.Ceiling(StreamLength / LevelStep) + 1];
            for (int i = 0; i < _streamLevel.Length; i++)
            {
                float y = HeightAt(PolylinePoint(Stream, Math.Min(StreamLength, i * LevelStep), out _)) + StreamWater;
                _streamLevel[i] = i == 0 ? y : Math.Min(_streamLevel[i - 1], y);   // nước không chảy ngược lên
            }
            float end = GardenSpots.BridgeLength * 0.5f;
            BridgeBase = (HeightAt(GardenSpots.Bridge.X - end, GardenSpots.Bridge.Y) + HeightAt(GardenSpots.Bridge.X + end, GardenSpots.Bridge.Y)) * 0.5f;
        }

        /// <summary>Địa hình của vườn mặc định.</summary>
        public static GardenTerrain CreateDefault(GardenLayout layout) => new GardenTerrain(layout ?? GardenLayout.CreateDefault());

        // ------------------------------------------------------------------ hình dạng

        /// <summary>Đường giữa dốc lên sân sau (theo X): giữa vườn nhô ra trước, 2 bên lùi ra sau.</summary>
        public static float TerraceZ(float x) =>
            4.9f + 2.8f * Smooth(1.0f, 6.0f, Math.Abs(x)) + 0.22f * (float)Math.Sin(0.7f * x + 1.1f)
            // bên trái lùi dốc ra sau thêm: luống rau + góc cát nằm cạnh nhau sau nhà gỗ phải ở đất bằng (Dat 17/12)
            + FarmBay * Smooth(0.0f, 3.8f, -x) * Smooth(7.6f, 5.4f, -x);

        /// <summary>Độ lùi thêm của chân dốc ở góc sau bên trái (chỗ luống rau).</summary>
        public const float FarmBay = 1.6f;

        /// <summary>0 ở đồng cỏ, 1 trên sân sau (mượt qua dốc).</summary>
        public float TerraceT(float x, float z)
        {
            float tz = TerraceZ(x);
            float t = Smooth(tz - TerraceHalf, tz + TerraceHalf, z);
            float dc = Vector2.Distance(new Vector2(x, z), CascadeAt);
            if (dc < 1.8f)   // chỗ thác: mép sân dựng đứng thành vách
                t = Lerp(t, Smooth(tz - 0.22f, tz + 0.22f, z), Smooth(1.8f, 0.9f, dc));
            return t;
        }

        /// <summary>1 trong vườn, 0 khi ra ngoài rào quá 2 m (mượt ở giữa).</summary>
        public float InsideWeight(float x, float z)
        {
            float dx = Math.Max(Math.Max(Layout.Min.X - x, x - Layout.Max.X), 0f);
            float dz = Math.Max(Math.Max(Layout.Min.Y - z, z - Layout.Max.Y), 0f);
            return Smooth(2f, 0f, (float)Math.Sqrt(dx * dx + dz * dz));
        }

        private float OutsideHills(float x, float z)
        {
            float back = Smooth(14f, 42f, z) * 8f + Smooth(36f, 85f, z) * 10f;
            float side = Smooth(10.5f, 36f, Math.Abs(x)) * 4.5f + Smooth(30f, 85f, Math.Abs(x)) * 7f;
            float front = -Smooth(-13.5f, -24f, z) * 0.5f + Smooth(-32f, -85f, z) * 6f;
            float dx = Math.Max(Math.Max(Layout.Min.X - x, x - Layout.Max.X), 0f);
            float dz = Math.Max(Math.Max(Layout.Min.Y - z, z - Layout.Max.Y), 0f);
            float amp = 0.6f + Smooth(3f, 40f, Math.Max(dx, dz)) * 5f;
            float big = (Fbm(x * 0.045f, z * 0.045f, 4, 9) - 0.5f) * 2f;
            return back + side + front + big * amp;
        }

        /// <summary>
        /// Độ cao tự nhiên (chưa khoét hồ / suối). Chỗ san phẳng (đặt đồ, chỗ bé đứng) chỉ xóa gợn nhỏ ≤ 7 cm,
        /// không kéo dáng lớn (sân sau, đồi) — nên không bao giờ tạo vách dốc quanh chỗ đặt đồ.
        /// </summary>
        public float NaturalHeight(float x, float z)
        {
            float h = TerraceHeight * TerraceT(x, z);
            h += KnollHeight * Smooth(KnollRadius, KnollFlat, Vector2.Distance(new Vector2(x, z), KnollCenter));
            float inside = InsideWeight(x, z);
            if (inside > 0f)
            {
                float ripple = (Fbm(x * 0.21f, z * 0.21f, 3, 5) - 0.5f) * 2f * RippleAmp * inside;
                h += ripple * (1f - PadMask(x, z));
            }
            if (inside < 1f) h += (1f - inside) * OutsideHills(x, z);
            return h;
        }

        /// <summary>Độ cao mặt đất (m) tại (x, z) — kể cả đáy hồ, lòng suối.</summary>
        public float HeightAt(float x, float z)
        {
            float h = NaturalHeight(x, z);
            h = ApplyStream(x, z, h);
            return ApplyPond(x, z, h);
        }

        public float HeightAt(Vector2 p) => HeightAt(p.X, p.Y);

        /// <summary>1 ở giữa chỗ san phẳng (trong 60% bán kính), 0 ngoài mép.</summary>
        public float PadMask(float x, float z)
        {
            float best = 0f;
            for (int i = 0; i < Pads.Count; i++)
            {
                TerrainPad pad = Pads[i];
                float dx = x - pad.Center.X, dz = z - pad.Center.Y;
                if (Math.Abs(dx) >= pad.Radius || Math.Abs(dz) >= pad.Radius) continue;
                float d = (float)Math.Sqrt(dx * dx + dz * dz);
                if (d >= pad.Radius) continue;
                best = Math.Max(best, Smooth(pad.Radius, pad.Radius * 0.6f, d));
                if (best >= 1f) break;
            }
            return best;
        }

        private float ApplyStream(float x, float z, float h)
        {
            if (x < _streamMinX || x > _streamMaxX || z < _streamMinZ || z > _streamMaxZ) return h;
            float d = _streamRoute.Distance(new Vector2(x, z), out float along);
            float spring = Smooth(0.9f, 0f, along);   // mạch nước: vũng nhỏ rộng hơn ở đầu suối
            float pool = PoolWeight(along);
            float half = StreamHalf(along);
            if (d >= half + 0.25f) return h;
            // vũng dưới thác: sâu dần tới giữa vũng rồi giữ nguyên xuôi dòng (lòng suối không dốc ngược lên)
            float deepen = along < PoolAlong ? pool : 1f;
            return h - (StreamDepth + 0.05f * spring + PoolDeepen * deepen) * Smooth(half + 0.25f, half * 0.45f, d);
        }

        private float ApplyPond(float x, float z, float h)
        {
            var p = new Vector2(x, z);
            Vector2 d = p - Pond.Center;
            float r = d.Length();
            if (r > Pond.Radius0 * 1.25f + 1.1f) return h;
            float depth = Pond.Depth(p, out float s, out float angle);
            if (depth > 0f)
            {
                float bumps = (Fbm(x * 0.9f, z * 0.9f, 2, 31) - 0.5f) * 0.08f * Smooth(0.95f, 0.6f, s);
                return Pond.Level - depth + bumps;
            }
            float R = Pond.ShoreRadius(angle), W = Pond.BankWidth(angle);
            float t = (r - R) / W;
            if (t >= 1f) return h;
            return Lerp(Pond.Level, h, Smooth(0f, 1f, t));
        }

        /// <summary>Pháp tuyến mặt đất (hướng lên) tại p.</summary>
        public Vector3 NormalAt(float x, float z, float eps = 0.05f)
        {
            float hx = HeightAt(x + eps, z) - HeightAt(x - eps, z);
            float hz = HeightAt(x, z + eps) - HeightAt(x, z - eps);
            return Vector3.Normalize(new Vector3(-hx, 2f * eps, -hz));
        }

        /// <summary>Độ dốc (độ) tại p: 0 = phẳng.</summary>
        public float SlopeDeg(float x, float z)
        {
            Vector3 n = NormalAt(x, z);
            return (float)(Math.Acos(Clamp(n.Y, -1f, 1f)) * 180.0 / Math.PI);
        }

        public float SlopeDeg(Vector2 p) => SlopeDeg(p.X, p.Y);

        // ------------------------------------------------------------------ nước

        public float WaterLevel => Pond.Level;

        PondShape IPondWater.Shape => Pond;
        float IPondWater.Level => Pond.Level;
        float IPondWater.DepthAt(Vector2 p) => WaterDepth(p);

        /// <summary>Độ sâu nước hồ tại p (m) đo từ mặt nước tới đáy thật (kể cả gợn đáy). 0 = trên bờ.</summary>
        public float WaterDepth(Vector2 p)
        {
            if (!Pond.Contains(p)) return 0f;
            return Math.Max(0f, Pond.Level - HeightAt(p));
        }

        /// <summary>Nửa bề rộng lòng suối (m) ở quãng đường `along`: chỗ thắt chỗ phình, loe ở mạch nước, vũng chân thác và cửa hồ.</summary>
        public float StreamHalf(float along) =>
            StreamHalfWidth * Lerp(0.8f, 1.3f, Noise(along * 0.85f, 4.2f, 61)) + 0.25f * Smooth(0.9f, 0f, along) + PoolWiden * PoolWeight(along)
            + 0.14f * Smooth(StreamLength - 1.6f, StreamLength - 0.5f, along);

        /// <summary>Độ cao mặt nước suối ở quãng đường `along`.</summary>
        public float StreamLevel(float along)
        {
            float k = Clamp(along / LevelStep, 0f, _streamLevel.Length - 1.001f);
            int i = (int)k;
            return Lerp(_streamLevel[i], _streamLevel[i + 1], k - i);
        }

        /// <summary>1 trong lòng suối + bờ suối (toàn sỏi cuội, không lộ đá tảng), 0 ở ngoài và ở vách thác.</summary>
        public float StreamBed(Vector2 p)
        {
            if (p.X < _streamMinX || p.X > _streamMaxX || p.Y < _streamMinZ || p.Y > _streamMaxZ) return 0f;
            float d = _streamRoute.Distance(p, out float along);
            return Smooth(StreamHalf(along) + 0.5f, StreamHalf(along) + 0.3f, d) * Smooth(0.75f, 1.15f, Vector2.Distance(p, CascadeAt));
        }

        /// <summary>Độ sâu nước suối tại p (m); 0 = khô / không phải suối.</summary>
        public float StreamDepthAt(Vector2 p)
        {
            if (p.X < _streamMinX || p.X > _streamMaxX || p.Y < _streamMinZ || p.Y > _streamMaxZ) return 0f;
            float d = _streamRoute.Distance(p, out float along);
            return d > StreamHalf(along) + 0.25f ? 0f : Math.Max(0f, StreamLevel(along) - HeightAt(p));
        }

        /// <summary>Trong lòng suối (có nước chảy) không; `surface` = độ cao mặt nước suối.</summary>
        public bool InStream(Vector2 p, out float surface)
        {
            surface = 0f;
            if (p.X < _streamMinX || p.X > _streamMaxX || p.Y < _streamMinZ || p.Y > _streamMaxZ) return false;
            float d = _streamRoute.Distance(p, out float along);
            if (d > StreamHalf(along) * 0.8f) return false;
            surface = StreamLevel(along);
            return true;
        }

        /// <summary>Chỗ suối chảy vào hồ (điểm đầu tiên trên suối nằm trong hồ) + hướng nước chảy vào (shader: gợn + bọt ở cửa suối).</summary>
        public Vector2 StreamMouth(out Vector2 dir)
        {
            float len = StreamLength;
            for (float a = 0f; a <= len; a += 0.05f)
            {
                Vector2 p = PolylinePoint(Stream, a, out dir);
                if (Pond.Contains(p)) return p;
            }
            return PolylinePoint(Stream, len, out dir);
        }

        /// <summary>Chân thác: chỗ dòng nước đổ xuống chạm mặt vũng (x, y = mặt nước, z).</summary>
        public Vector3 FallFoot()
        {
            Vector2 p = PolylinePoint(Stream, CascadeAlong + 0.3f, out _);
            return new Vector3(p.X, HeightAt(p) + StreamWater, p.Y);
        }

        /// <summary>1 ở tâm vũng dưới chân thác, 0 khi cách tâm (dọc suối) quá <see cref="PoolHalf"/> m.</summary>
        public float PoolWeight(float along) => Smooth(PoolHalf, 0.12f, Math.Abs(along - PoolAlong));

        /// <summary>Có nước ở p không (hồ hoặc suối); `surface` = độ cao mặt nước.</summary>
        public bool WaterSurface(Vector2 p, out float surface)
        {
            if (Pond.Contains(p))
            {
                surface = Pond.Level;
                return true;
            }
            return InStream(p, out surface);
        }

        /// <summary>Điểm bờ khô gần nhất (cách mép nước `margin` m) — bé đang ở dưới nước cần lên bờ thì đi tới đây.</summary>
        public Vector2 NearestDryShore(Vector2 p, float margin = 0.35f)
        {
            Vector2 d = p - Pond.Center;
            float angle = d.LengthSquared() < 1e-6f ? Pond.BeachAngle : (float)Math.Atan2(d.Y, d.X);
            return Pond.ShorePoint(angle, margin);
        }

        // ------------------------------------------------------------------ bìa rừng + đồng cỏ ngoài hàng rào (23/12)

        /// <summary>
        /// Lùm cây ngay ngoài rào, đặt tay: chừa quãng trống giữa các lùm để nhìn ra đồng cỏ và đồi xa; phía trước (camera) không có lùm nào chắn.
        /// </summary>
        public static readonly IReadOnlyList<Grove> Groves = new[]
        {
            new Grove(GroveKind.Oak, -13.6f, 18.6f, 4.3f), new Grove(GroveKind.Birch, -5.6f, 20.0f, 3.2f),   // sau rào, bên trái đường mòn lên đồi
            new Grove(GroveKind.Pine, 7.4f, 20.2f, 3.9f), new Grove(GroveKind.Cherry, 15.2f, 17.8f, 3.6f),    // sau rào, bên phải
            new Grove(GroveKind.Oak, -15.6f, 7.0f, 3.5f), new Grove(GroveKind.Birch, -14.6f, -4.8f, 3.0f), new Grove(GroveKind.Pine, -18.6f, -16.5f, 3.4f),
            new Grove(GroveKind.Oak, 15.4f, 4.2f, 3.5f), new Grove(GroveKind.Birch, 15.8f, -5.2f, 2.5f), new Grove(GroveKind.Oak, 19.0f, -15.5f, 3.2f),
        };

        /// <summary>Rừng xa bắt đầu từ bấy nhiêu mét tính từ giữa vườn; gần hơn chỉ có các lùm đặt tay.</summary>
        public const float ForestFrom = 25f;

        /// <summary>Độ rậm cây 0 (đồng cỏ trống) .. 1 (giữa lùm / giữa rừng): dùng chung cho chỗ trồng cây, màu cỏ, lá rụng dưới gốc.</summary>
        public float Woods(float x, float z)
        {
            float best = 0f, wob = (Fbm(x * 0.31f + 5f, z * 0.31f, 2, 61) - 0.5f) * 0.7f;
            foreach (Grove g in Groves)
            {
                float dx = x - g.At.X, dz = z - g.At.Y, far = g.Radius * 1.6f;
                if (Math.Abs(dx) > far || Math.Abs(dz) > far) continue;
                best = Math.Max(best, Smooth(1.18f, 0.55f, (float)Math.Sqrt(dx * dx + dz * dz) / g.Radius + wob));
            }
            Vector2 mid = (Layout.Min + Layout.Max) * 0.5f;
            float away = Smooth(ForestFrom, ForestFrom + 7f, Vector2.Distance(new Vector2(x, z), mid));
            if (away > 0f) best = Math.Max(best, away * Smooth(0.47f, 0.57f, Fbm(x * 0.034f, z * 0.034f, 3, 909)));
            return best;
        }

        /// <summary>Đồng cỏ ngoài rào: 0 = cỏ thấp xanh mướt .. 1 = vạt cỏ cao đang trổ bông, ngả vàng (mảng lớn 6–15 m, mép loang tự nhiên).</summary>
        public static float Hay(float x, float z) =>
            Smooth(0.42f, 0.64f, 0.72f * Fbm(x * 0.075f + 3f, z * 0.075f, 2, 63) + 0.28f * Fbm(x * 0.33f, z * 0.33f, 2, 65));

        /// <summary>Khoảng cách tới đường mòn ngoài rào gần nhất (m).</summary>
        public float TrailDistance(Vector2 p) => Nearest(_trailRoutes, p, float.MaxValue);

        /// <summary>Khoảng cách tới đường gần nhất; xa quá `within` mét thì trả số rất lớn (bỏ qua nhanh nhờ khung bao).</summary>
        private static float Nearest(Route[] routes, Vector2 p, float within)
        {
            float d = float.MaxValue;
            foreach (Route r in routes)
                if (r.Near(p, within)) d = Math.Min(d, r.Distance(p, out _));
            return d;
        }

        // ------------------------------------------------------------------ vật liệu mặt đất

        /// <summary>Trọng số vật liệu mặt đất tại p (cỏ / lối mòn / đất nện / cát / đá / bùn) + độ xanh của cỏ.</summary>
        public GroundMix MixAt(float x, float z) => MixAt(x, z, out _);

        /// <summary>Như trên, trả thêm độ dốc (độ) đã tính bên trong để nơi gọi khỏi tính lại.</summary>
        public GroundMix MixAt(float x, float z, out float slope)
        {
            var p = new Vector2(x, z);
            var m = new GroundMix();

            // lối mòn (nửa bề rộng lớn nhất ~0,8 m nên xa quá 1 m là chắc chắn không phải lối)
            float dp = Nearest(_pathRoutes, p, 1f);
            // mép không đều (22/12): chỗ rộng chỗ hẹp, cỏ lấn vào từng lưỡi; vài đám cỏ thấp mọc giữa lối ít người đi
            float half = 0.4f + 0.2f * (Fbm(x * 0.6f + 11f, z * 0.6f, 2, 93) - 0.5f) + 0.26f * (Fbm(x * 2.3f, z * 2.3f, 2, 95) - 0.5f);
            m.Path = Smooth(half + 0.13f, half - 0.13f, dp) * (1f - 0.75f * Smooth(0.6f, 0.72f, Fbm(x * 1.1f + 4f, z * 1.1f, 2, 97)));
            float inside = InsideWeight(x, z), woods = inside < 1f ? Woods(x, z) * (1f - inside) : 0f;
            if (inside < 1f)   // đường mòn ngoài rào: hẹp hơn lối trong vườn, nhiều chỗ cỏ mọc kín lại
            {
                // dải bìa rừng lưới thưa hơn nên mép thoải hơn; xa nữa cỏ mọc kín (23/12: trước lên đồi sau vườn đường bị đứt thành từng mảng nâu)
                float beyond = Math.Max(Math.Max(DetailMin.X - x, x - DetailMax.X), Math.Max(DetailMin.Y - z, z - DetailMax.Y)), soft = 0.3f * Smooth(0f, 2f, beyond);
                // gần rào cỏ chỉ lấn từ mép vào (0,3), không cắt đứt đường ngay trước mắt lúc cảnh mở đầu nhìn toàn vườn; ra xa mới mọc kín (0,7)
                float grown = Lerp(0.3f, 0.7f, Smooth(0.5f, 4f, beyond)) * Smooth(0.6f, 0.78f, Fbm(x * 0.55f, z * 0.55f + 9f, 2, 97));
                float trail = Smooth(half + 0.26f + soft, half - 0.34f - soft, Nearest(_trailRoutes, p, 1.3f)) * (1f - Smooth(4f, 9f, beyond)) * (1f - grown);
                m.Path = Math.Max(m.Path, trail * (1f - inside));
            }
            float plaza = Vector2.Distance(p, Layout.PetSpawn);
            if (plaza < PlazaRadius + 0.6f) m.Path = Math.Max(m.Path, Smooth(PlazaRadius + 0.2f, PlazaRadius - 0.05f, plaza + 0.24f * (Fbm(x * 1.9f, z * 1.9f, 2, 99) - 0.5f)));

            // sân tập: đất nện. 23/12: mép lượn không đều, cỏ lấn vào từng lưỡi, ven sân còn sót đám cỏ; giữa sân (chỗ hay đứng đánh) mòn trơ, đất nhạt màu
            GardenZone train = Layout.Get(ZoneType.TrainingGround);
            float worn = 0f;
            if (train != null && Features.TrainingGround)
            {
                float dt = Vector2.Distance(p, train.Center);
                if (dt < train.Radius + 1f)
                {
                    float rim = train.Radius - 0.12f + 0.95f * (Fbm(x * 0.55f + 8f, z * 0.55f, 2, 81) - 0.5f) + 0.4f * (Fbm(x * 1.9f, z * 1.9f, 2, 83) - 0.5f);
                    float tufts = Smooth(0.56f, 0.7f, Fbm(x * 1.25f, z * 1.25f + 5f, 2, 85)) * Smooth(train.Radius * 0.35f, train.Radius * 0.8f, dt);
                    m.Soil = Smooth(rim + 0.3f, rim - 0.35f, dt) * (1f - 0.75f * tufts);
                    worn = Smooth(train.Radius * 0.8f, train.Radius * 0.2f, dt + 0.8f * (Fbm(x * 0.8f, z * 0.8f + 3f, 2, 86) - 0.5f));
                }
            }
            foreach (Vector2 plot in Layout.FarmPlots)   // 16/12: luống dài chạy ngang (FarmView.RowLength 3,1 m): đất dọc cả luống
            {
                float dx = Math.Max(0f, Math.Abs(p.X - plot.X) - 1.45f);
                m.Soil = Math.Max(m.Soil, Smooth(0.95f, 0.6f, (float)Math.Sqrt(dx * dx + (p.Y - plot.Y) * (p.Y - plot.Y))));
            }

            // góc cát đi vệ sinh (17/12, Dat: "bãi cát xấu ko giống thật"): cát tô thẳng lên mặt đất như bãi cát ở hồ, mép lượn không đều
            GardenZone litter = Layout.Get(ZoneType.Litter);
            if (litter != null)
            {
                float dl = Vector2.Distance(p, litter.Center);
                if (dl < litter.Radius + 0.8f)
                {
                    float wob = (Fbm(x * 1.4f, z * 1.4f, 2, 91) - 0.5f) * 0.45f;
                    float rim = litter.Radius + 0.12f + wob;
                    m.Sand = Math.Max(m.Sand, Smooth(rim + 0.1f, rim - 0.1f, dl));
                    m.Path *= 1f - m.Sand;
                }
            }

            // hồ: bãi cát phía bãi tắm, bờ đá phía sau; đáy cát -> bùn theo độ sâu
            float depth = Pond.Depth(p, out float s, out float angle);
            float b = Pond.BeachFactor(angle);
            if (depth > 0f)
            {
                m.Mud = Smooth(0.25f, 0.95f, depth);
                m.Sand = (1f - m.Mud) * (0.35f + 0.65f * b);
                m.Rock = (1f - m.Mud) * (1f - b) * 0.65f;
                m.Path = 0f;
            }
            else
            {
                float r = Vector2.Distance(p, Pond.Center), shore = Pond.ShoreRadius(angle), bank = Pond.BankWidth(angle);
                m.Path *= Smooth(shore + bank - 0.3f, shore + bank + 0.5f, r);   // lối mòn dừng trước bãi cát
                // bờ sỏi không còn là 1 vành đều (22/12): chỗ sỏi tràn rộng, chỗ cỏ mọc ra sát mép nước; bãi tắm luôn chừa đủ rộng
                float wob = Smooth(0.3f, 0.7f, Fbm(x * 0.75f, z * 0.75f, 2, 87)) + 0.3f * (Fbm(x * 2.6f, z * 2.6f, 2, 88) - 0.5f);
                float beach = shore + bank * Lerp(0.75f, 1.25f, wob), rocks = shore + bank * Lerp(0.1f, 1.15f, wob);
                m.Sand = Math.Max(m.Sand, b * Smooth(beach + 0.3f, beach - 0.15f, r));
                m.Rock = Math.Max(m.Rock, (1f - b) * 0.85f * Smooth(rocks + 0.22f, rocks - 0.14f, r));
            }

            // suối: lòng sỏi
            if (x >= _streamMinX && x <= _streamMaxX && z >= _streamMinZ && z <= _streamMaxZ)
            {
                float ds = _streamRoute.Distance(p, out float along);
                float hs = StreamHalf(along), spill = 0.42f * Smooth(0.35f, 0.75f, Fbm(x * 1.7f, z * 1.7f, 2, 89));   // sỏi tràn lên bờ từng chỗ
                m.Rock = Math.Max(m.Rock, Smooth(hs + 0.06f + spill, hs * 0.75f + spill * 0.5f, ds));
            }

            // dốc gắt: lộ đá (vách thác) / đất (mép sân sau)
            slope = SlopeDeg(x, z);
            m.Rock = Math.Max(m.Rock, Smooth(27f, 42f, slope) * Lerp(0.55f, 1f, inside));   // đồi ngoài rào: chỉ lộ đá lác đác
            m.Soil = Math.Max(m.Soil, Smooth(14f, 26f, slope) * 0.3f);
            // dưới tán rừng: cỏ thưa, lộ đất lẫn lá mục từng đám
            if (woods > 0f) m.Soil = Math.Max(m.Soil, woods * 0.5f * Smooth(0.35f, 0.65f, Fbm(x * 0.7f + 2f, z * 0.7f, 2, 67)));

            // cỏ xanh mướt gần nước, khô nhạt hơn ở sân cao + ngoài rào xa
            float nearWater = Smooth(Pond.Radius0 + 4.5f, Pond.Radius0, Vector2.Distance(p, Pond.Center));
            m.Lush = Clamp01(0.55f + 0.35f * nearWater - 0.12f * TerraceT(x, z)
                             + (Fbm(x * 0.13f, z * 0.13f, 2, 77) - 0.5f) * 0.5f);
            if (inside < 1f) m.Lush = Lerp(0.6f - 0.5f * Hay(x, z), m.Lush, inside);   // ngoài rào theo vạt cỏ (vạt cỏ cao khô vàng)

            if (worn > 0f)   // đất nhạt màu = pha chút cát
            {
                m.Sand = Math.Max(m.Sand, 0.3f * worn * m.Soil);
                m.Soil *= 1f - 0.3f * worn;
            }

            // chuẩn hóa: tổng các vật liệu không quá 1
            float sum = m.Path + m.Soil + m.Sand + m.Rock + m.Mud;
            if (sum > 1f)
            {
                m.Path /= sum;
                m.Soil /= sum;
                m.Sand /= sum;
                m.Rock /= sum;
                m.Mud /= sum;
            }
            return m;
        }

        public GroundMix MixAt(Vector2 p) => MixAt(p.X, p.Y);

        /// <summary>Có mọc cỏ được ở p không (không lối mòn, không đất nện, không cát / đá / nước, không chỗ đặt đồ).</summary>
        public float GrassAllowed(Vector2 p)
        {
            if (WaterSurface(p, out _)) return 0f;
            GroundMix m = MixAt(p);
            return m.Grass;
        }

        // ------------------------------------------------------------------ cầu gỗ qua suối (22/12)

        /// <summary>Độ cao chân cầu: mặt đất trung bình ở 2 đầu cầu.</summary>
        public float BridgeBase { get; private set; }

        /// <summary>q nằm dưới / trên mặt cầu (nới thêm `margin`).</summary>
        public static bool OnBridge(Vector2 q, float margin = 0f) =>
            Math.Abs(q.X - GardenSpots.Bridge.X) < GardenSpots.BridgeLength * 0.5f + margin && Math.Abs(q.Y - GardenSpots.Bridge.Y) < GardenSpots.BridgeWidth * 0.5f + margin;

        /// <summary>Độ cao chỗ đứng tại (x, z): mặt ván nếu đang ở trên cầu, không thì mặt đất.</summary>
        public float StandHeight(float x, float z)
        {
            float h = HeightAt(x, z);
            return OnBridge(new Vector2(x, z)) ? Math.Max(h, BridgeBase + GardenSpots.BridgeDeck(x - GardenSpots.Bridge.X)) : h;
        }

        // ------------------------------------------------------------------ dựng lối mòn + chỗ san phẳng

        private void BuildPaths(GardenLayout l)
        {
            Vector2 spawn = l.PetSpawn;
            GardenZone hut = l.Get(ZoneType.FoodHut), train = l.Get(ZoneType.TrainingGround), shop = l.Get(ZoneType.Shop);
            GardenZone memorial = l.Get(ZoneType.Memorial), adventure = l.Get(ZoneType.Adventure);
            GardenZone bed = l.Get(ZoneType.Bed), farm = l.Get(ZoneType.Farm);
            // góc nhà (16/12): lối từ bãi cỏ giữa vườn tới hiên chung của nhà gỗ + chòi ngủ
            if (hut != null) AddPath(spawn, new Vector2(-1.8f, -1.9f), new Vector2(-3.6f, -0.4f), hut.UsePoint);   // 17/12: tới khay trước cửa nhà gỗ
            if (bed != null) AddPath(new Vector2(-1.8f, -1.9f), new Vector2(-4.6f, -2.2f), new Vector2(-6.7f, -2.4f), bed.UsePoint);   // 17/12: chòi bên hông nhà gỗ, phía camera
            AddPath(spawn, new Vector2(1.4f, -2.15f), new Vector2(2.7f, -1.55f), Pond.BeachPoint(0.35f));
            if (train != null)   // thẳng lên dốc sân sau (giữa vườn giờ là bãi cỏ trống)
                AddPath(spawn, new Vector2(-0.5f, -0.4f), new Vector2(-0.7f, 2.2f), new Vector2(-0.5f, 4.4f), train.UsePoint);
            if (farm != null) AddPath(new Vector2(-0.6f, 1.6f), new Vector2(-0.85f, 2.8f), farm.UsePoint);   // 17/12: rẽ từ lối lên sân tập sang vườn rau
            if (shop != null) AddPath(spawn, new Vector2(-2.4f, -4.6f), new Vector2(-4.6f, -6.0f), shop.UsePoint);
            // lối dạo quanh hồ (22/12): từ bãi tắm men bờ tây, qua vòm hồng (23/12), qua trước ghế, chui dưới dây đèn lồng rồi lên cầu gỗ; bên kia là góc liễu yên tĩnh
            float bx = GardenSpots.BridgeLength * 0.5f;
            Vector2 bridge = GardenSpots.Bridge;
            AddPath(new Vector2(2.7f, -1.55f), new Vector2(2.52f, 0.0f), GardenSpots.Decor(DecorKind.FlowerArch), new Vector2(3.25f, 2.6f), new Vector2(4.15f, 3.08f), new Vector2(5.0f, 3.78f),
                    new Vector2(5.15f, 5.1f), bridge - new Vector2(bx + 0.3f, 0f));
            AddPath(bridge + new Vector2(bx + 0.25f, 0f), new Vector2(9.1f, 5.3f), new Vector2(8.75f, 4.35f), new Vector2(8.72f, 3.75f));
            if (train != null && memorial != null)
                AddPath(train.UsePoint, new Vector2(3.5f, 7.9f), new Vector2(5.6f, 9.6f), memorial.UsePoint);
            if (adventure != null)   // cổng vườn góc phải phía trước: ra khe hàng rào phải, rồi lối đất đi xa ra ngoài vườn
            {
                float gz = (GardenSpots.GateZ0 + GardenSpots.GateZ1) * 0.5f;
                AddPath(spawn, new Vector2(2.2f, -4.4f), new Vector2(4.6f, -7.6f), adventure.UsePoint);
                AddPath(adventure.UsePoint, adventure.Center + new Vector2(0.4f, -0.1f), new Vector2(l.Max.X, gz),
                        new Vector2(l.Max.X + 2.5f, gz + 0.5f), new Vector2(l.Max.X + 5f, gz - 0.4f), new Vector2(l.Max.X + 9f, gz + 0.6f),
                        new Vector2(l.Max.X + 14f, gz - 0.2f), new Vector2(l.Max.X + 22f, gz + 0.6f));
            }
        }

        /// <summary>
        /// Đường mòn ngoài rào: 1 lối tách từ đường ra cổng vườn, vòng qua đồng hoa phía trước; 1 lối sau cổng sân đấu lượn giữa 2 lùm cây lên đồi.
        /// </summary>
        private void BuildTrails()
        {
            Trails.Add(CatmullRom(new[]
            {
                new Vector2(12.6f, -10.1f), new Vector2(13.3f, -12.6f), new Vector2(11.4f, -15.4f), new Vector2(6.6f, -16.9f), new Vector2(0.8f, -16.3f),
                new Vector2(-5.2f, -17.0f), new Vector2(-10.6f, -19.6f), new Vector2(-16.5f, -22.4f), new Vector2(-26f, -23.5f), new Vector2(-38f, -29f),
            }, 8));
            Trails.Add(CatmullRom(new[]
            {
                new Vector2(0.1f, 14.5f), new Vector2(0.5f, 16.6f), new Vector2(-0.9f, 19.6f), new Vector2(-0.3f, 23.0f), new Vector2(2.6f, 26.6f),
                new Vector2(3.0f, 31f), new Vector2(-0.6f, 36f), new Vector2(-1.4f, 43f), new Vector2(3f, 52f),
            }, 8));
        }

        /// <summary>Sân đá nhỏ hình tròn ở giữa vườn (chỗ các lối mòn gặp nhau, bé hay đứng): đá lát phủ trong bán kính này (m).</summary>
        public const float PlazaRadius = 1.35f;

        /// <summary>Lối mòn qua các điểm, lượn nhẹ ±15 cm như lối đi mòn chân thật (2 đầu giữ nguyên chỗ).</summary>
        private void AddPath(params Vector2[] ctrl)
        {
            List<Vector2> line = CatmullRom(ctrl, 8);
            float len = PolylineLength(line), at = 0f;
            var o = new List<Vector2>(line.Count) { line[0] };
            for (int i = 1; i < line.Count - 1; i++)
            {
                at += Vector2.Distance(line[i - 1], line[i]);
                Vector2 d = Vector2.Normalize(line[i + 1] - line[i - 1]);
                float ends = Smooth(0f, 1.2f, Math.Min(at, len - at));
                Vector2 p = line[i] + new Vector2(-d.Y, d.X) * (0.36f * (Fbm(at * 0.55f + Paths.Count * 7.3f, 3.1f, 2, 91) - 0.5f) * ends);
                foreach (ToyKind k in new[] { ToyKind.Ball, ToyKind.Feather, ToyKind.Bubbles })   // không lượn vào chỗ đồ chơi
                {
                    Vector2 toy = GardenSpots.Toy(k);
                    if (Vector2.Distance(p, toy) < 0.9f && Vector2.Distance(line[i], toy) > 0.8f) p = toy + Vector2.Normalize(p - toy) * 0.9f;
                }
                o.Add(p);
            }
            o.Add(line[line.Count - 1]);
            Paths.Add(o);
        }

        private void BuildPads(GardenLayout l)
        {
            foreach (GardenZone z in l.Zones)
            {
                if (z.Type == ZoneType.Pond || z.Type == ZoneType.Adventure) continue;
                Pads.Add(new TerrainPad("Zone_" + z.Type, z.Center, z.Radius + 0.45f));
                if (Vector2.Distance(z.UsePoint, z.Center) > 0.3f) Pads.Add(new TerrainPad("Use_" + z.Type, z.UsePoint, 0.9f));
            }
            GardenZone adv = l.Get(ZoneType.Adventure);
            if (adv != null) Pads.Add(new TerrainPad("Zone_Adventure", adv.Center, 1.3f));
            Pads.Add(new TerrainPad("Spawn", l.PetSpawn, 1.1f));
            for (int i = 0; i < l.FarmPlots.Count; i++) Pads.Add(new TerrainPad("Farm" + i, l.FarmPlots[i], 1.0f));
            Pads.Add(new TerrainPad("FarmBasket", l.FarmBasket, 0.9f));
            foreach (DecorKind d in new[] { DecorKind.Lanterns, DecorKind.Bench, DecorKind.Windmill, DecorKind.FlowerArch })
                Pads.Add(new TerrainPad("Decor_" + d, GardenSpots.Decor(d), 1.25f));
            foreach (ToyKind t in new[] { ToyKind.Ball, ToyKind.Feather, ToyKind.Bubbles })
                Pads.Add(new TerrainPad("Toy_" + t, GardenSpots.Toy(t), 0.8f));
            Pads.Add(new TerrainPad("BookStand", GardenSpots.BookStand, 0.7f));
            Pads.Add(new TerrainPad("GiftBox", GardenSpots.GiftBox, 0.6f));
            Pads.Add(new TerrainPad("BedCushion", GardenSpots.BedCushion, 0.7f));
            Pads.Add(new TerrainPad("EggNest", GardenSpots.EggNest, 0.6f));
            Pads.Add(new TerrainPad("Mailbox", GardenSpots.Mailbox, 0.9f));
            foreach (DressingSpot d in GardenSpots.Dressing) Pads.Add(new TerrainPad(d.Slot, d.At, d.Reach + 0.3f));
            foreach (float s in new[] { -1f, 1f }) Pads.Add(new TerrainPad("Bridge", GardenSpots.Bridge + new Vector2(s * (GardenSpots.BridgeLength * 0.5f + 0.1f), 0f), 0.7f));
            GardenZone train = l.Get(ZoneType.TrainingGround);
            if (train != null) Pads.Add(new TerrainPad("ArenaGate", train.Center + GardenSpots.ArenaGateOffset, 2.0f));
        }
    }
}
