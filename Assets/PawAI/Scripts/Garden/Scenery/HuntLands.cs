using System;
using System.Collections.Generic;
using System.Numerics;
using PawAI.Battle;
using Noise3 = PawAI.Pet.Noise;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    /// <summary>Lớp tự sáng / tự chảy của cảnh map 4–10, vẽ bằng shader PawAI/ArenaFlow (Mode đúng số trong shader: 0 dung nham, 1 biển mây, 2 màng cổng, 3 thẻ sáng).</summary>
    public sealed class ArenaLayer
    {
        public string Name;
        public MeshData Mesh;
        public int Mode;
        public Vector4 A, B, C;
        public float Scale = 0.12f, Speed = 1f, Level = 1f;
    }

    /// <summary>Phần quay chậm của cảnh (cánh cối xay gió): lưới quanh gốc, quay quanh trục Z riêng.</summary>
    public sealed class ArenaSpin
    {
        public MeshData Mesh;
        public Vector3 At;
        public float Yaw, Speed;
    }

    /// <summary>
    /// Cảnh trận riêng cho map săn 4–10 (Dat 27/12: "Dựng cảnh riêng"), dựng theo tranh bản đồ của từng map, C# thuần, tất định.
    /// Hình bãi đi được + vật cản vẫn lấy đúng <see cref="HuntArena"/> của map (luật trận, độ khó không đổi): chỗ nào trận chặn thì ở đây có món chắn đúng chỗ.
    /// Camera săn nhìn từ −Z chúi 44°, màn dọc: chỉ thấy tới z ≈ 30 và |x| ≈ 8–10, nên món lớn của tranh nằm ở z 7–24; phía trước bãi chỉ món thấp.
    /// Nền trong bãi luôn tông vừa, ít hoạ tiết: bé, quái, vệt báo đòn đỏ và nét vẽ nổi lên trên.
    /// Nhẹ máy: đất 1 lưới, công trình 1 lưới, 1–3 lớp tự sáng; không đèn điểm.
    /// </summary>
    public static partial class HuntLands
    {
        /// <summary>Quái đứng ngoài mép đi được tới chừng này rồi mới vào: đất phẳng phải rộng hơn (m).</summary>
        public const float Apron = 2.1f;

        private static readonly Vector4 StoneEx = new Vector4(0.08f, 0f, 0f, 1f);

        public static bool Has(HuntMap look) => look != null && look.Land != HuntLand.None;

        private static float Out(int region, float radius, float x, float z) =>
            (float)Math.Sqrt(x * x + z * z) - HuntArena.For(region, radius).EdgeAt(x, z);

        // ------------------------------------------------------------------ độ cao

        /// <summary>Mép vực sau bãi (Núi Lửa, Cổng Sao).</summary>
        private static float Brink(float x, int seed) => 10.4f + 1.5f * (Fbm(x * 0.22f, seed, 3, seed) - 0.5f) + 0.35f * (float)Math.Sin(x * 1.3f + seed);

        /// <summary>Sông dung nham sau bãi: z theo x.</summary>
        private static float RiverZ(float x) => 8.7f + 0.45f * (float)Math.Sin(x * 0.55f + 0.8f);

        public static float Height(HuntLand land, int region, float radius, float x, float z)
        {
            float o = Out(region, radius, x, z);
            float free = Smooth(Apron, Apron + 2.5f, o);
            float bump = (Fbm(x * 0.16f + 3.7f, z * 0.16f - 1.3f, 3, 61 + (int)land) - 0.42f) * free;
            switch (land)
            {
                case HuntLand.Volcano:
                {
                    float trench = Smooth(1.05f, 0.55f, Math.Abs(z - RiverZ(x))) * 0.42f;
                    float edge = Brink(x, 7);
                    return Math.Max(-0.1f, bump * 0.9f) - trench - 7.4f * Smooth(edge, edge + 1.3f, z) * (0.7f + 0.55f * Fbm(x * 0.28f, z * 0.28f, 3, 12));
                }
                case HuntLand.Crystal:
                {
                    // lòng hang: vách đá dâng quanh phía sau + 2 bên, chừa 2 lối quái vào
                    float r = (float)Math.Sqrt(x * x + z * z), a = Math.Abs((float)Math.Atan2(z, x));
                    float back = Smooth(10.4f, 13.4f, z + 0.12f * x * x * 0.12f + 1.8f * (Fbm(x * 0.35f, 4f, 3, 23) - 0.5f)) * 8.5f;
                    float side = Smooth(11f, 15f, r) * 5f * Smooth(0.25f, 0.8f, Math.Min(a, Pi - a)) * Smooth(-7f, 0f, z);
                    float ledge = Fbm(x * 0.5f, z * 0.9f, 3, 29);
                    return Math.Max(-0.05f, bump * 0.6f) + Math.Max(back, side) * (0.75f + 0.5f * ledge);
                }
                case HuntLand.Wheat:
                    return Math.Max(-0.05f, bump * 0.9f) + 3.2f * Smooth(14f, 34f, z) * (0.6f + 0.7f * Fbm(x * 0.05f, z * 0.05f, 2, 33)) + 0.8f * Smooth(12f, 26f, Math.Abs(x));
                case HuntLand.NightWood:
                {
                    float pond = Smooth(1f, 0.72f, PondAt(x, z)) * 0.3f;
                    return Math.Max(-0.05f, bump * 0.9f) - pond + 3f * Smooth(12f, 30f, z) * (0.6f + 0.6f * Fbm(x * 0.06f, z * 0.06f, 2, 37)) + 1.2f * Smooth(12f, 26f, Math.Abs(x));
                }
                case HuntLand.Ice:
                {
                    // băng phẳng trong bãi + 2 vũng băng sau; tuyết dồn thành bờ quanh, đồi tuyết phía sau
                    float drift = Smooth(0.3f, 1.6f, o) * 0.09f + Smooth(Apron, Apron + 2.4f, o) * (0.18f + 0.55f * Fbm(x * 0.24f, z * 0.24f, 3, 41));
                    float pool = Smooth(1.15f, 0.95f, Puddle(x, z));
                    float bar = ArenaScenery.SandbarAt(region, radius, x, z, 0.1f, -0.2f) * 0.03f;
                    return Lerp(drift, 0.02f, pool) + bar + 3.6f * Smooth(12.5f, 30f, z) * (0.5f + 0.8f * Fbm(x * 0.07f, z * 0.07f, 2, 43)) + Smooth(11f, 24f, Math.Abs(x)) * 1.4f;
                }
                case HuntLand.Sky:
                {
                    float cut = IslandEdge(region, radius, (float)Math.Atan2(z, x)) - (float)Math.Sqrt(x * x + z * z);
                    return cut >= 0f ? 0f : SkyFloor;
                }
                default:
                {
                    float edge = Brink(x, 17) + 3.2f;
                    return Math.Max(-0.05f, bump * 0.5f) - 9f * Smooth(edge, edge + 1.2f, z);
                }
            }
        }

        public const float SkyFloor = -7f;

        /// <summary>Đỉnh Mây: mép đảo bãi đánh theo góc (luôn ngoài chỗ quái đứng chờ vào).</summary>
        private static float IslandEdge(int region, float radius, float a) =>
            HuntArena.For(region, radius).EdgeAngle(a) + Apron + 0.75f * Fbm((float)Math.Cos(a) * 1.8f + 5f, (float)Math.Sin(a) * 1.8f, 3, 47);

        private static float PondAt(float x, float z) => (float)Math.Sqrt((x - 3.7f) * (x - 3.7f) / 5.3f + (z - 9.3f) * (z - 9.3f) / 1.9f);

        private static float Puddle(float x, float z)
        {
            float a = (float)Math.Sqrt((x + 3.4f) * (x + 3.4f) / 5.8f + (z - 10.2f) * (z - 10.2f) / 1.8f), b = (float)Math.Sqrt((x - 4.6f) * (x - 4.6f) / 5f + (z - 9.4f) * (z - 9.4f) / 1.5f);
            return Math.Min(a, b) + 0.25f * (Fbm(x * 0.8f, z * 0.8f, 2, 45) - 0.5f);
        }

        // ------------------------------------------------------------------ dựng

        public static ArenaScene Build(HuntMap look, float radius)
        {
            var s = new ArenaScene { Region = look.Arena, Radius = radius, Look = look, Land = look.Land, Structures = new MeshData("LandStructures") };
            var b = new Builder(s);
            switch (look.Land)
            {
                case HuntLand.Volcano: b.Volcano(); break;
                case HuntLand.Crystal: b.Crystal(); break;
                case HuntLand.Wheat: b.Wheat(); break;
                case HuntLand.NightWood: b.NightWood(); break;
                case HuntLand.Ice: b.Ice(); break;
                case HuntLand.Sky: b.Sky(); break;
                default: b.Stars(); break;
            }
            s.FogStart = 34f;
            s.FogEnd = 110f;
            s.FogMix = look.FogMix;
            s.FogTint = Pal.Srgb(look.Fog);
            return s;
        }

        private sealed partial class Builder
        {
            private readonly ArenaScene _s;
            private readonly float _r;
            private readonly SceneryRng _rnd;
            private readonly HuntArena _a;
            private readonly MeshData _m;
            private readonly List<KeyValuePair<Vector2, float>> _blocked = new List<KeyValuePair<Vector2, float>>();
            private int _seed;

            public Builder(ArenaScene s)
            {
                _s = s;
                _r = s.Radius;
                _m = s.Structures;
                _rnd = new SceneryRng(8100 + (int)s.Land * 131);
                _a = HuntArena.For(s.Region, s.Radius);
                _seed = 9000 + (int)s.Land * 500;
                foreach (ArenaObstacle o in _a.Obstacles) Block(new Vector2(o.X, o.Y), o.Radius + 0.3f);
            }

            private static Vector4 H(string hex) => Pal.Hex(hex);

            private float Y(float x, float z) => _s.HeightAt(x, z);
            private Vector3 G(float x, float z, float dy = 0f) => new Vector3(x, Y(x, z) + dy, z);

            private void Block(Vector2 q, float rad) => _blocked.Add(new KeyValuePair<Vector2, float>(q, rad));

            private bool Clear(Vector2 q, float rad)
            {
                foreach (KeyValuePair<Vector2, float> b in _blocked)
                    if (Vector2.Distance(q, b.Key) < b.Value + rad) return false;
                return true;
            }

            /// <summary>Giữa camera và bãi: chỉ món thấp.</summary>
            private bool Front(float z) => z < -_r * 0.2f;

            /// <summary>Rải `count` món quanh bãi (ngoài chỗ quái đứng chờ vào), hộp x ±w, z z0..z1. `put(chỗ, trước bãi?)`.</summary>
            private void Scatter(int count, float w, float z0, float z1, float rad, Action<Vector2, bool> put, float outBy = Apron)
            {
                for (int tries = 0, n = 0; tries < count * 40 && n < count; tries++)
                {
                    var q = new Vector2(_rnd.Range(-w, w), _rnd.Range(z0, z1));
                    if (Out(_s.Region, _r, q.X, q.Y) < outBy + rad || !Clear(q, rad)) continue;
                    put(q, Front(q.Y));
                    Block(q, rad);
                    n++;
                }
            }

            /// <summary>Món nhỏ sát đất trong bãi (bé, quái đi xuyên qua): cao dưới 0,16 m.</summary>
            private void Inside(int count, Action<Vector2> put, float keep = 0.25f)
            {
                for (int tries = 0, n = 0; tries < count * 30 && n < count; tries++)
                {
                    float a = _rnd.Range(0f, 2f * Pi), d = (float)Math.Sqrt(_rnd.Next()) * (_a.MaxEdge + 1f);
                    var q = new Vector2((float)Math.Cos(a) * d, (float)Math.Sin(a) * d);
                    if (Out(_s.Region, _r, q.X, q.Y) > 1f || !Clear(q, keep)) continue;
                    put(q);
                    n++;
                }
            }

            private void Tree(float x, float z, string slot, TreeKind kind, float scale, Vector4? tint, bool far = false)
            {
                _s.Items.Add(new SceneryItem
                {
                    Kind = far ? PropKind.FarTree : PropKind.Tree, Slot = slot, Seed = far ? 700 + _seed++ % 12 : _seed++, Pos = G(x, z, -0.06f), Scale = scale, Tree = kind,
                    Yaw = _rnd.Range(0f, 360f), Tint = tint,
                });
                Block(new Vector2(x, z), 1.1f * scale);
            }

            // ---- mặt đất

            /// <summary>
            /// Lưới đất quạt tròn: dày trong bãi, thưa dần ra xa. `paint` trả màu (và với vật liệu Terrain: trọng số đất / đá, sỏi…). `reach(góc)` = bán kính cắt (null = tới Extent).
            /// </summary>
            private MeshData Ground(SceneryMat mat, GroundPaint paint, float extent = 46f, Func<float, float> reach = null, float fine = 0.42f)
            {
                var m = new MeshData("LandGround");
                var rings = new List<float>();
                for (float r = 0f; r < extent; r += r < 13f ? fine : r < 24f ? 0.9f : 3f) rings.Add(r);
                rings.Add(extent);
                const int seg = 150;
                int Vtx(float x, float z)
                {
                    float y = Y(x, z);
                    const float e = 0.35f;
                    float gx = (Y(x + e, z) - Y(x - e, z)) / (2f * e), gz = (Y(x, z + e) - Y(x, z - e)) / (2f * e);
                    float slope = (float)Math.Sqrt(gx * gx + gz * gz);
                    paint(x, z, y, slope, out Vector4 c, out Vector2 uv, out Vector4 ex);
                    return m.AddVertex(new Vector3(x, y, z), Vector3.UnitY, c, uv, ex);
                }
                int center = Vtx(0f, 0f), prev = -1;
                float top = rings[rings.Count - 1];
                for (int i = 1; i < rings.Count; i++)
                {
                    int first = m.VertexCount;
                    for (int k = 0; k < seg; k++)
                    {
                        float a = k * 2f * Pi / seg, r = reach != null ? rings[i] / top * (reach(a) - 0.02f) : rings[i];
                        Vtx((float)Math.Cos(a) * r, (float)Math.Sin(a) * r);
                    }
                    for (int k = 0; k < seg; k++)
                    {
                        int k1 = (k + 1) % seg;
                        if (prev < 0) m.AddTri(mat, center, first + k1, first + k);
                        else m.AddQuad(mat, prev + k, prev + k1, first + k1, first + k);
                    }
                    prev = first;
                }
                m.RecalculateNormals(false);
                return m;
            }

            /// <summary>0..1: 1 = giữa bãi, tan dần tới mép + 1,5 m (nền bãi sáng, êm hơn xung quanh).</summary>
            private float Calm(float x, float z) => Smooth(1.7f, -1.2f, Out(_s.Region, _r, x, z) + 0.9f * (Fbm(x * 0.5f, z * 0.5f, 2, 51) - 0.5f));

            /// <summary>Lối mòn sáng của bản đồ băng ngang bãi từ trái sang phải.</summary>
            private static float Trail(float x, float z, float half) =>
                Smooth(half + 0.55f, half - 0.35f, Math.Abs(z - (1.05f * (float)Math.Sin(x * 0.36f + 0.5f) - 0.3f)) + 0.5f * (Fbm(x * 0.9f, z * 0.9f, 2, 53) - 0.5f));

            /// <summary>Mặt phẳng lưới ô (dung nham, biển mây): màu đỉnh do `paint`.</summary>
            private static MeshData Sheet(string name, float x0, float x1, float z0, float z1, float step, Func<float, float, float> y, Func<float, float, Vector4> paint, SceneryMat mat = SceneryMat.Solid)
            {
                var m = new MeshData(name);
                int nx = Math.Max(1, (int)Math.Ceiling((x1 - x0) / step)), nz = Math.Max(1, (int)Math.Ceiling((z1 - z0) / step));
                for (int j = 0; j <= nz; j++)
                for (int i = 0; i <= nx; i++)
                {
                    float x = Lerp(x0, x1, i / (float)nx), z = Lerp(z0, z1, j / (float)nz);
                    m.AddVertex(new Vector3(x, y(x, z), z), Vector3.UnitY, paint(x, z));
                }
                for (int j = 0; j < nz; j++)
                for (int i = 0; i < nx; i++)
                {
                    int a = j * (nx + 1) + i;
                    m.AddQuad(mat, a, a + nx + 1, a + nx + 2, a + 1);
                }
                return m;
            }

            /// <summary>Dải chạy theo đường 3D (suối dung nham, khe nứt sáng): R đỉnh = gần bờ.</summary>
            private static void Ribbon(MeshData m, IReadOnlyList<Vector3> path, Func<float, float> width, Vector3 up, float shore = 1f, SceneryMat mat = SceneryMat.Solid, Vector4? color = null)
            {
                int start = m.VertexCount, n = path.Count;
                for (int i = 0; i < n; i++)
                {
                    Vector3 d = path[Math.Min(n - 1, i + 1)] - path[Math.Max(0, i - 1)];
                    Vector3 side = Vector3.Normalize(Vector3.Cross(up, d)) * (width(i / (float)(n - 1)) * 0.5f);
                    for (int k = 0; k < 3; k++)
                        m.AddVertex(path[i] + side * (k - 1), up, color ?? new Vector4(k == 1 ? 0.35f : shore, 0f, 0f, 1f), default, new Vector4(0.1f, 0f, 0f, 0f));
                }
                for (int i = 0; i + 1 < n; i++)
                for (int k = 0; k < 2; k++)
                {
                    int a = start + i * 3 + k;
                    Vector3 f = Vector3.Cross(m.Pos[a + 3] - m.Pos[a], m.Pos[a + 1] - m.Pos[a]);
                    if (Vector3.Dot(f, up) >= 0f) m.AddQuad(mat, a, a + 3, a + 4, a + 1);
                    else m.AddQuad(mat, a, a + 1, a + 4, a + 3);
                }
            }

            /// <summary>Vết nứt / nét mảnh vẽ sát mặt đất (đường gấp khúc ngẫu nhiên).</summary>
            private List<Vector3> Crack(Vector2 from, float yaw, float len, int steps, float dy, float wild = 0.7f)
            {
                var path = new List<Vector3>();
                Vector2 p = from;
                for (int i = 0; i <= steps; i++)
                {
                    path.Add(G(p.X, p.Y, dy));
                    yaw += _rnd.Range(-wild, wild);
                    p += new Vector2((float)Math.Cos(yaw), (float)Math.Sin(yaw)) * (len / steps);
                }
                return path;
            }

            private void Cracks(int count, Vector4 col, float width, float maxOut = 3f)
            {
                for (int i = 0; i < count; i++)
                {
                    float a = _rnd.Range(0f, 2f * Pi), d = (float)Math.Sqrt(_rnd.Next()) * (_r + maxOut);
                    var q = new Vector2((float)Math.Cos(a) * d, (float)Math.Sin(a) * d);
                    if (!Clear(q, 0.4f)) continue;
                    float w = width * _rnd.Range(0.6f, 1.2f);
                    Ribbon(_m, Crack(q, _rnd.Range(0f, 2f * Pi), _rnd.Range(0.9f, 2.4f), 5, 0.012f), t => w * (1f - 0.85f * t), Vector3.UnitY, color: col);
                }
            }

            private ArenaLayer Layer(string name, MeshData mesh, int mode, Vector4 a, Vector4 b, Vector4 c)
            {
                var l = new ArenaLayer { Name = name, Mesh = mesh, Mode = mode, A = a, B = b, C = c };
                _s.Layers.Add(l);
                return l;
            }

            private MeshData _glow;

            /// <summary>Quầng sáng mềm quay về camera (cộng sáng, không tốn đèn điểm).</summary>
            private void Halo(Vector3 at, float r, string hex, float power, int shape = 0, float tall = 1f)
            {
                if (_glow == null) Layer("Halos", _glow = new MeshData("LandHalos"), 3, Vector4.One, Vector4.One, Vector4.One);
                TowerSpire.LightCard(_glow, at, r, r * tall, shape, Pal.Hex(hex), power, _rnd.Next());
            }

            private static Vector4 L(string hex, float power) => TowerArenaLook.Linear(hex, power);
        }

        private delegate void GroundPaint(float x, float z, float y, float slope, out Vector4 col, out Vector2 uv, out Vector4 extra);
    }
}
