using System;
using System.Collections.Generic;
using System.Numerics;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    /// <summary>Cảnh 1 bãi săn đã bố trí (toạ độ trong khung bãi: tâm bãi = gốc, camera nhìn về +Z).</summary>
    public sealed class ArenaScene
    {
        public int Region;
        public float Radius;
        /// <summary>Món cảnh vật như vườn: có model ngoài cùng ô thì Unity đặt model, không thì dựng bằng code (cùng bộ dựng của vườn).</summary>
        public readonly List<SceneryItem> Items = new List<SceneryItem>();
        /// <summary>Mặt đất (vật liệu Terrain: màu đỉnh + UV0 = trọng số cỏ / đá như vườn).</summary>
        public MeshData Ground;
        /// <summary>Mặt hồ (vật liệu Water), null = không có hồ.</summary>
        public MeshData Water;
        /// <summary>Sương theo vùng: bắt đầu / hết (m), màu pha vào màu sương giờ hiện tại của vườn theo `FogMix`.</summary>
        public float FogStart, FogEnd, FogMix;
        public Vector4 FogTint;
        /// <summary>Tô model ngoài của 1 ô theo vùng (rừng nấm tối hơn): ô → (màu, mức tô cả model). Ô không có thì giữ màu file.</summary>
        public readonly Dictionary<string, Vector4> ModelTint = new Dictionary<string, Vector4>();

        public float HeightAt(float x, float z) => ArenaScenery.Height(Region, Radius, x, z);
    }

    /// <summary>
    /// Bố trí cảnh quanh bãi săn (C# thuần, tất định theo vùng) — dùng lại cây / bụi / đá / nấm / lau / hoa của vườn (model Hunyuan nếu có,
    /// không thì bản dựng bằng code), thêm mặt đất nhấp nhô, rừng xa, hồ (Hồ Sương). Camera đi săn nhìn nghiêng thấp từ phía −Z:
    /// phía trước bãi (giữa camera và bãi) chỉ có món thấp để không che bé / quái; cây cao dồn ra 2 bên + phía sau.
    /// Chương 1–3 (Đồi Cỏ Gió, Rừng Nấm, Hồ Sương); vùng khác dùng bãi khối cũ.
    /// </summary>
    public static class ArenaScenery
    {
        public const string DarkTree = "Arena_DarkTree";
        public const float Extent = 70f;
        private static readonly Vector4[] Hydrangea = { Pal.Hex("#7EA4E0"), Pal.Hex("#F2A6C2"), Pal.Hex("#F4F1EA"), Pal.Hex("#B48ADA") };

        public static bool Supports(int region) => region >= 0 && region <= 2;

        /// <summary>Hồ sau bãi (Hồ Sương): tâm Z, bán trục X / Z.</summary>
        private static void Lake(float radius, out float cz, out float rx, out float rz)
        {
            cz = radius + 6.8f;
            rx = 10f;
            rz = 3.6f;
        }

        private static float LakeDist(float radius, float x, float z)
        {
            Lake(radius, out float cz, out float rx, out float rz);
            float dx = x / rx, dz = (z - cz) / rz;
            return (float)Math.Sqrt(dx * dx + dz * dz);
        }

        public const float LakeLevel = -0.12f;

        /// <summary>Độ cao mặt đất: bãi phẳng, ra ngoài nhấp nhô nhẹ, xa dần thành đồi thấp phía sau / 2 bên; Hồ Sương có lòng hồ.</summary>
        public static float Height(int region, float radius, float x, float z)
        {
            float r = (float)Math.Sqrt(x * x + z * z);
            float rim = radius + 1.2f;
            float out1 = Smooth(rim, rim + 6f, r);
            float bumps = (Fbm(x * 0.11f + 3.7f, z * 0.11f - 1.3f, 3, 61 + region) - 0.5f) * 1.5f * out1;
            float hills = Smooth(radius + 7f, 46f, z) * (2.2f + 2.6f * Fbm(x * 0.035f, 4.1f, 2, 77 + region))
                        + Smooth(radius + 9f, 44f, Math.Abs(x)) * 1.8f * Smooth(-14f, 4f, z);
            float h = Math.Max(-0.05f, bumps) + hills;
            if (region == 2)
            {
                float d = LakeDist(radius, x, z);
                float bank = Smooth(1.25f, 0.95f, d);   // bờ: kéo về mặt nước
                h = Lerp(h, LakeLevel + 0.06f, bank);
                h -= Smooth(1.0f, 0.55f, d) * 0.55f;   // lòng hồ
            }
            return h;
        }

        public static ArenaScene Build(int region, float radius)
        {
            var s = new ArenaScene { Region = region, Radius = radius };
            var b = new Builder(s);
            s.Ground = GroundMesh(s);
            switch (region)
            {
                case 0: b.Meadow(); break;
                case 1: b.MushroomWood(); break;
                default: b.MistLake(); break;
            }
            if (region == 2) s.Water = WaterMesh(s);
            switch (region)
            {
                // camera đi săn cách bé ~23 m: sương bắt đầu sau bãi, đậm dần về rừng xa
                case 0: s.FogStart = 34f; s.FogEnd = 120f; s.FogMix = 0f; s.FogTint = Pal.Hex("#CFE6F2"); break;
                case 1: s.FogStart = 27f; s.FogEnd = 80f; s.FogMix = 0.5f; s.FogTint = Pal.Hex("#8E86A8"); break;
                default: s.FogStart = 25f; s.FogEnd = 72f; s.FogMix = 0.45f; s.FogTint = Pal.Hex("#E4ECEF"); break;
            }
            return s;
        }

        // ------------------------------------------------------------------ mặt đất

        private static void GroundLook(ArenaScene s, float x, float z, out Vector4 col, out Vector2 uv)
        {
            float R = s.Radius, r = (float)Math.Sqrt(x * x + z * z);
            float n = Fbm(x * 0.21f, z * 0.21f, 3, 91 + s.Region);
            float big = Fbm(x * 0.05f + 9f, z * 0.05f, 2, 93 + s.Region);
            Vector4 grass, alt, arena, rimC;
            switch (s.Region)
            {
                case 0:
                    grass = Pal.Hex("#447F2B"); alt = Pal.Hex("#7A9442"); arena = Pal.Hex("#5C8E38"); rimC = Pal.Hex("#8C7352"); break;
                case 1:
                    grass = Pal.Hex("#34502A"); alt = Pal.Hex("#4C4560"); arena = Pal.Hex("#46663A"); rimC = Pal.Hex("#5A4836"); break;
                default:
                    grass = Pal.Hex("#4C7A45"); alt = Pal.Hex("#6E8C5E"); arena = Pal.Hex("#5E8A56"); rimC = Pal.Hex("#857E66"); break;
            }
            col = Pal.Lerp(grass, alt, Smooth(0.45f, 0.75f, big) * 0.8f);
            col = Pal.Mul(col, 0.9f + 0.2f * n);
            float inArena = Smooth(R + 0.15f, R - 0.35f, r);
            float rim = Smooth(R - 0.5f, R - 0.1f, r) * Smooth(R + 0.55f, R + 0.2f, r);   // viền đất quanh bãi: quái vào từ đây
            float worn = Smooth(0.58f, 0.72f, Fbm(x * 0.55f + 5f, z * 0.55f, 2, 97 + s.Region)) * 0.4f;   // mảng đất bị giẫm trong bãi
            col = Pal.Lerp(col, Pal.Lerp(Pal.Mul(arena, 0.94f + 0.12f * n), rimC, worn), inArena);
            col = Pal.Lerp(col, rimC, rim * 0.85f);
            float rock = 0f, soil = rim * 0.8f;
            if (s.Region == 2)
            {
                float d = LakeDist(R, x, z);
                float shore = Smooth(1.35f, 1.05f, d);
                col = Pal.Lerp(col, Pal.Hex("#B6A47F"), shore * 0.85f);
                col = Pal.Lerp(col, Pal.Hex("#4F5A47"), Smooth(1.0f, 0.8f, d));
                soil = Math.Max(soil, shore);
            }
            if (s.Region == 1) rock = Smooth(0.62f, 0.8f, n) * (1f - inArena) * 0.6f;
            float grassW = Clamp01(1f - soil - rock);
            uv = new Vector2(grassW, rock);
            col.W = 1f;
        }

        private static MeshData GroundMesh(ArenaScene s)
        {
            var m = new MeshData("ArenaGround");
            var rings = new List<float>();
            float R = s.Radius;
            for (float r = 0f; r < Extent;)
            {
                rings.Add(r);
                float step = r < R + 1.5f ? 0.5f : r < R + 16f ? 0.7f : r < 30f ? 1.6f : 4f;
                r += step;
            }
            rings.Add(Extent);
            const int seg = 128;
            int Vtx(float x, float z)
            {
                float y = Height(s.Region, R, x, z);
                GroundLook(s, x, z, out Vector4 c, out Vector2 uv);
                return m.AddVertex(new Vector3(x, y, z), Vector3.UnitY, c, uv, Vector4.Zero);
            }
            int center = Vtx(0f, 0f);
            int prev = -1;
            for (int i = 1; i < rings.Count; i++)
            {
                int first = m.VertexCount;
                for (int k = 0; k < seg; k++)
                {
                    float a = k * 2f * Pi / seg;
                    Vtx((float)Math.Cos(a) * rings[i], (float)Math.Sin(a) * rings[i]);
                }
                for (int k = 0; k < seg; k++)
                {
                    int k1 = (k + 1) % seg;
                    if (prev < 0) m.AddTri(SceneryMat.Terrain, center, first + k1, first + k);
                    else m.AddQuad(SceneryMat.Terrain, prev + k, prev + k1, first + k1, first + k);
                }
                prev = first;
            }
            m.RecalculateNormals(false);
            return m;
        }

        private static MeshData WaterMesh(ArenaScene s)
        {
            Lake(s.Radius, out float cz, out float rx, out float rz);
            var m = new MeshData("ArenaLake");
            const int seg = 72, rings = 6;
            int center = m.AddVertex(new Vector3(0f, LakeLevel, cz), Vector3.UnitY, new Vector4(1f, 0f, 0f, 1f), new Vector2(0f, cz));
            int prev = -1;
            for (int i = 1; i <= rings; i++)
            {
                float t = i / (float)rings * 1.04f;
                int first = m.VertexCount;
                for (int k = 0; k < seg; k++)
                {
                    float a = k * 2f * Pi / seg;
                    float x = (float)Math.Cos(a) * rx * t, z = cz + (float)Math.Sin(a) * rz * t;
                    float depth = Clamp01(LakeLevel - Height(s.Region, s.Radius, x, z)) / 0.6f;
                    float foam = Smooth(0.06f, 0f, Math.Max(0f, LakeLevel - Height(s.Region, s.Radius, x, z))) * 0.7f;
                    m.AddVertex(new Vector3(x, LakeLevel, z), Vector3.UnitY, new Vector4(Clamp01(depth), foam, 0f, 1f), new Vector2(x, z));
                }
                for (int k = 0; k < seg; k++)
                {
                    int k1 = (k + 1) % seg;
                    if (prev < 0) m.AddTri(SceneryMat.Water, center, first + k1, first + k);
                    else m.AddQuad(SceneryMat.Water, prev + k, prev + k1, first + k1, first + k);
                }
                prev = first;
            }
            return m;
        }

        // ------------------------------------------------------------------ bố trí món

        private sealed class Builder
        {
            private readonly ArenaScene _s;
            private readonly float _r;
            private readonly SceneryRng _rnd;
            private readonly List<KeyValuePair<Vector2, float>> _blocked = new List<KeyValuePair<Vector2, float>>();
            private int _seed;

            public Builder(ArenaScene s)
            {
                _s = s;
                _r = s.Radius;
                _rnd = new SceneryRng(4100 + s.Region * 97);
                _seed = 5000 + s.Region * 1000;
            }

            /// <summary>Phía trước bãi (giữa camera và bãi): chỉ món thấp.</summary>
            private bool Front(Vector2 q) => q.Y < -_r * 0.2f;

            /// <summary>Ngoài khung hình (sau lưng camera).</summary>
            private bool Hidden(Vector2 q) => q.Y < -_r - 2.5f && Math.Abs(q.X) < _r + 10f;

            private bool Free(Vector2 q, float rad)
            {
                if (q.Length() < _r + 0.3f + rad) return false;   // không lấn vào bãi
                if (_s.Region == 2 && LakeDist(_r, q.X, q.Y) < 1.08f) return false;
                foreach (KeyValuePair<Vector2, float> b in _blocked)
                    if (Vector2.Distance(q, b.Key) < b.Value + rad) return false;
                return true;
            }

            private Vector3 G(Vector2 q, float dy = 0f) => new Vector3(q.X, _s.HeightAt(q.X, q.Y) + dy, q.Y);

            private void Add(SceneryItem it, float block)
            {
                _s.Items.Add(it);
                if (block > 0f) _blocked.Add(new KeyValuePair<Vector2, float>(new Vector2(it.Pos.X, it.Pos.Z), block));
            }

            /// <summary>Điểm ngẫu nhiên trong vành [r0, r1] quanh bãi, theo góc a0..a1 (rad, 0 = +X, π/2 = phía sau).</summary>
            private Vector2 Ring(float r0, float r1, float a0 = 0f, float a1 = 2f * Pi)
            {
                float a = _rnd.Range(a0, a1), d = (float)Math.Sqrt(_rnd.Range(r0 * r0, r1 * r1));
                return new Vector2((float)Math.Cos(a) * d, (float)Math.Sin(a) * d);
            }

            private void Trees(int count, float r0, float r1, Func<SceneryRng, (string slot, TreeKind kind)> pick, float s0, float s1)
            {
                for (int tries = 0, n = 0; tries < 600 && n < count; tries++)
                {
                    Vector2 q = Ring(r0, r1);
                    if (q.Y < -1.2f || Hidden(q) || !Free(q, 1.3f)) continue;
                    (string slot, TreeKind kind) = pick(_rnd);
                    float sc = _rnd.Range(s0, s1);
                    Add(new SceneryItem { Kind = PropKind.Tree, Slot = slot, Seed = _seed++, Pos = G(q, -0.05f), Scale = sc, Tree = kind, Yaw = _rnd.Range(0f, 360f) }, 1.3f);
                    n++;
                }
            }

            private void FarTrees(int count, float pineChance)
            {
                for (int tries = 0, n = 0; tries < 6000 && n < count; tries++)
                {
                    Vector2 q = Ring(_r + 9f, 52f, -0.35f, Pi + 0.35f);
                    if (Hidden(q) || q.Y < -6f) continue;
                    float forest = Fbm(q.X * 0.06f, q.Y * 0.06f, 2, 313 + _s.Region);
                    if (_rnd.Next() > 0.25f + Smooth(0.35f, 0.6f, forest) * 0.75f) continue;
                    if (!Free(q, 1.1f)) continue;
                    TreeKind k = _rnd.Chance(pineChance) ? TreeKind.Pine : TreeKind.Oak;
                    Add(new SceneryItem
                    {
                        Kind = PropKind.FarTree, Slot = k == TreeKind.Pine ? "FarTree_Pine" : "FarTree_Broadleaf", Seed = 700 + (_seed++ % 400),
                        Pos = G(q, -0.1f), Scale = _rnd.Range(1.1f, 1.8f), Tree = k, Yaw = _rnd.Range(0f, 360f),
                    }, 1.1f);
                    n++;
                }
            }

            private void Bushes(int count, float r0, float r1, float flowerChance, float rad0 = 0.45f, float rad1 = 0.85f)
            {
                for (int tries = 0, n = 0; tries < 800 && n < count; tries++)
                {
                    Vector2 q = Ring(r0, r1);
                    float rad = _rnd.Range(rad0, rad1);
                    if (Front(q))   // phía trước: chỉ bụi thấp ở 2 góc khung hình, không chắn giữa bãi
                    {
                        if (Math.Abs(q.X) < _r * 0.6f) continue;
                        rad = Math.Min(rad, 0.5f);
                    }
                    if (Hidden(q) || !Free(q, rad)) continue;
                    bool flower = _rnd.Chance(flowerChance);
                    Add(new SceneryItem
                    {
                        Kind = PropKind.Bush, Slot = flower ? "Bush_Flower" : "Bush_Round", Seed = _seed++, Pos = G(q, -0.04f), Scale = rad, Inside = true,
                        Tint = flower ? Hydrangea[_rnd.Int(Hydrangea.Length)] : (Vector4?)null, Yaw = _rnd.Range(0f, 360f),
                    }, rad);
                    n++;
                }
            }

            private void Rocks(int count, float r0, float r1, float s0, float s1, float wet, float moss)
            {
                for (int tries = 0, n = 0; tries < 800 && n < count; tries++)
                {
                    Vector2 q = Ring(r0, r1);
                    float sz = _rnd.Range(s0, s1);
                    if (Front(q)) sz = Math.Min(sz, 0.42f);   // phía trước: đá thấp
                    if (Hidden(q) || !Free(q, sz * 0.5f)) continue;
                    var size = new Vector3(sz, sz * _rnd.Range(0.45f, 0.7f), sz * _rnd.Range(0.7f, 1f));
                    string slot = sz < 0.35f ? "Rock_Small" : sz < 0.75f ? "Rock_Medium" : "Rock_Large";
                    int seed = _seed++;
                    Add(new SceneryItem
                    {
                        Kind = PropKind.Rock, Slot = slot, Seed = seed, Pos = G(q, -size.Y * 0.22f), Yaw = _rnd.Range(0f, 360f), Size = size,
                        Scale = 1f, Inside = true, Wet = wet, Moss = moss, Faceted = _rnd.Chance(0.6f),
                    }, sz * 0.5f);
                    n++;
                }
            }

            private void Flowers(int patches, float r0, float r1, FlowerKind[] kinds, int perPatch = 5, bool frontOnly = false)
            {
                for (int p = 0; p < patches; p++)
                {
                    Vector2 c = frontOnly ? Ring(r0, r1, -Pi + 0.25f, -0.25f) : Ring(r0, r1);
                    if (Hidden(c)) continue;
                    FlowerKind k = kinds[_rnd.Int(kinds.Length)];
                    for (int i = 0; i < perPatch; i++)
                    {
                        Vector2 q = c + new Vector2(_rnd.Range(-0.7f, 0.7f), _rnd.Range(-0.5f, 0.5f));
                        if (!Free(q, 0.06f)) continue;
                        Add(new SceneryItem { Kind = PropKind.Flower, Slot = "Flower_" + k, Seed = _seed++, Pos = G(q, -0.01f), Flower = k, Scale = _rnd.Range(0.85f, 1.2f), Yaw = _rnd.Range(0f, 360f) }, 0.08f);
                    }
                }
            }

            private void Mushrooms(int count, float r0, float r1, float s0, float s1, bool allowFront, float frontMax)
            {
                for (int tries = 0, n = 0; tries < 800 && n < count; tries++)
                {
                    Vector2 q = Ring(r0, r1);
                    float sc = _rnd.Range(s0, s1);
                    if (Front(q)) { if (!allowFront) continue; sc = Math.Min(sc, frontMax); }
                    float rad = 0.05f * sc;
                    if (Hidden(q) || !Free(q, rad)) continue;
                    Add(new SceneryItem { Kind = PropKind.Mushroom, Slot = "Plant_Mushroom", Seed = _seed++, Pos = G(q, -0.005f), Yaw = _rnd.Range(0f, 360f), Scale = sc, Inside = true }, rad);
                    n++;
                }
            }

            private void Reeds(int count, Func<Vector2> where, float s0, float s1)
            {
                for (int tries = 0, n = 0; tries < 600 && n < count; tries++)
                {
                    Vector2 q = where();
                    if (Front(q) || Hidden(q) || !Free(q, 0.3f)) continue;
                    Add(new SceneryItem { Kind = PropKind.Reeds, Slot = "Plant_Reeds", Seed = _seed++, Pos = G(q, -0.02f), Yaw = _rnd.Range(0f, 360f), Scale = _rnd.Range(s0, s1), Inside = true }, 0.3f);
                    n++;
                }
            }

            // ------------------------------------------------------------------ 3 vùng

            /// <summary>Chương 1 Đồi Cỏ Gió: hoa dại quanh bãi, bụi tròn / cẩm tú cầu, sồi + táo + anh đào + thông, rừng xa trên đồi.</summary>
            public void Meadow()
            {
                Trees(12, _r + 3.2f, _r + 9.5f, rnd =>
                {
                    float p = rnd.Next();
                    return p < 0.4f ? ("Tree_Oak", TreeKind.Oak) : p < 0.62f ? ("Tree_Apple", TreeKind.Apple) : p < 0.8f ? ("Tree_Cherry", TreeKind.Cherry) : ("Tree_Pine", TreeKind.Pine);
                }, 0.95f, 1.3f);
                Bushes(18, _r + 0.7f, _r + 4.5f, 0.35f);
                Rocks(10, _r + 0.6f, _r + 7f, 0.3f, 0.9f, 0f, 0.35f);
                Flowers(30, _r + 0.4f, _r + 6f, new[] { FlowerKind.Daisy, FlowerKind.Poppy, FlowerKind.Buttercup, FlowerKind.Bluebell, FlowerKind.Lavender });
                Flowers(16, _r + 0.3f, _r + 3.5f, new[] { FlowerKind.Daisy, FlowerKind.Buttercup, FlowerKind.Poppy }, 6, true);   // dải hoa phía trước (thấp, không che)
                FarTrees(120, 0.35f);
            }

            /// <summary>Chương 2 Rừng Nấm: nấm khổng lồ + cụm nấm nhỏ, cây rừng tối, đá rêu, bụi tối, sương tím.</summary>
            public void MushroomWood()
            {
                Trees(10, _r + 3f, _r + 9f, rnd => rnd.Chance(0.7f) ? (DarkTree, TreeKind.Oak) : ("Tree_Pine", TreeKind.Pine), 0.95f, 1.35f);
                Mushrooms(14, _r + 1.2f, _r + 6f, 16f, 28f, false, 0f);   // nấm khổng lồ (1,5–2,6 m), 2 bên + phía sau
                Mushrooms(10, _r + 0.5f, _r + 3f, 6f, 11f, true, 4f);   // nấm vừa
                Mushrooms(34, _r + 0.3f, _r + 6f, 1.6f, 3.2f, true, 3.2f);   // cụm nấm nhỏ
                Rocks(12, _r + 0.6f, _r + 7f, 0.35f, 1.0f, 0.15f, 1f);
                Bushes(10, _r + 1f, _r + 5f, 0f, 0.5f, 0.9f);
                FarTrees(130, 0.6f);
                _s.ModelTint["Arena_DarkTree"] = Pal.Hex("#55684A", 0.45f);
                _s.ModelTint["Tree_Pine"] = Pal.Hex("#3F5A3A", 0.4f);
                _s.ModelTint["Bush_Round"] = Pal.Hex("#4E6B45", 0.4f);
                _s.ModelTint["Rock_Large"] = Pal.Hex("#6F7F5E", 0.3f);
                _s.ModelTint["Rock_Medium"] = Pal.Hex("#6F7F5E", 0.3f);
            }

            /// <summary>Chương 3 Hồ Sương: hồ sau bãi + lá súng, lau sậy bờ hồ, liễu rủ, đá ướt, hoa chuông, sương trắng.</summary>
            public void MistLake()
            {
                Lake(_r, out float cz, out float rx, out float rz);
                Vector2 Shore()
                {
                    float a = _rnd.Range(-0.2f, Pi + 0.2f);
                    float d = _rnd.Range(1.1f, 1.35f);
                    return new Vector2((float)Math.Cos(a) * rx * d, cz + (float)Math.Sin(a) * rz * d * (_rnd.Chance(0.5f) ? 1f : -1f));
                }
                Reeds(12, Shore, 0.9f, 1.3f);
                Trees(7, _r + 3f, _r + 10f, rnd => rnd.Chance(0.7f) ? ("Tree_Willow", TreeKind.Willow) : ("Tree_Pine", TreeKind.Pine), 1f, 1.3f);
                Rocks(14, _r + 0.6f, _r + 8f, 0.3f, 1.0f, 0.8f, 0.4f);
                Bushes(8, _r + 1f, _r + 5f, 0.25f);
                Flowers(16, _r + 0.4f, _r + 4.5f, new[] { FlowerKind.Bluebell, FlowerKind.Daisy, FlowerKind.Lavender });
                Flowers(12, _r + 0.3f, _r + 3.5f, new[] { FlowerKind.Bluebell, FlowerKind.Daisy }, 6, true);
                for (int i = 0; i < 16; i++)   // lá súng trên hồ
                {
                    float a = _rnd.Range(0f, 2f * Pi), d = (float)Math.Sqrt(_rnd.Range(0.04f, 0.8f));
                    var q = new Vector2((float)Math.Cos(a) * rx * d, cz + (float)Math.Sin(a) * rz * d);
                    _s.Items.Add(new SceneryItem
                    {
                        Kind = PropKind.LilyPad, Slot = "Plant_LilyPad", Seed = _seed++, Pos = new Vector3(q.X, LakeLevel + 0.012f, q.Y),
                        Scale = _rnd.Range(0.18f, 0.3f), Yaw = _rnd.Range(0f, 360f), Flag = _rnd.Chance(0.3f),
                    });
                }
                FarTrees(110, 0.5f);
                _s.ModelTint["Rock_Large"] = Pal.Hex("#8E9EA4", 0.3f);
                _s.ModelTint["Rock_Medium"] = Pal.Hex("#8E9EA4", 0.3f);
            }
        }
    }
}
