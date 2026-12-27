using System;
using System.Collections.Generic;
using System.Numerics;
using PawAI.Battle;
using Noise3 = PawAI.Pet.Noise;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    // Bố trí từng map 4–10 (xem HuntLands.cs cho phần chung).
    public static partial class HuntLands
    {
        private sealed partial class Builder
        {
            // ------------------------------------------------------------------ 4. Núi Lửa

            /// <summary>Bệ đá tro giữa biển dung nham: sông lửa ngay sau bãi, vách rơi xuống hồ lửa, núi lửa 3 dòng chảy, cây cháy, cột đá đen.</summary>
            public void Volcano()
            {
                Vector4 ash = H("#A8968B"), trail = H("#D2BCA6"), rock = H("#5B423B"), dark = H("#3C2B29"), basalt = H("#4B3A3A"), warm = H("#7A5347"), burn = H("#2E2220");
                Vector4 hot = L("#FFE08A", 2.1f), mid = L("#FF8A1C", 1.75f), crust = L("#C23A0C", 0.95f);
                _s.Ground = Ground(SceneryMat.Solid, (float x, float z, float y, float slope, out Vector4 c, out Vector2 uv, out Vector4 ex) =>
                {
                    float n = Fbm(x * 0.35f, z * 0.35f, 3, 71), calm = Calm(x, z);
                    c = Pal.Lerp(Pal.Lerp(rock, warm, n), ash, calm * (0.75f + 0.25f * n));
                    c = Pal.Lerp(c, trail, 0.55f * Trail(x, z, 0.8f) * Smooth(15f, 9f, Math.Abs(x)));
                    float river = Smooth(1.7f, 0.7f, Math.Abs(z - RiverZ(x)));
                    c = Pal.Lerp(c, Pal.Lerp(dark, H("#A8431C"), 0.45f), river * 0.8f);
                    c = Pal.Lerp(c, dark, Smooth(0.7f, 1.6f, slope) * 0.8f);
                    if (y < -2f) c = Pal.Lerp(c, H("#9A3A18"), Smooth(-3.5f, -7f, y) * 0.8f);
                    c = Pal.WithA(Pal.Mul(c, 0.86f + 0.28f * Fbm(x * 1.7f, z * 1.7f, 2, 72)), 0f);
                    uv = default;
                    ex = new Vector4(0.04f, 0f, 0f, 0.8f);
                });
                var river1 = new MeshData("LavaRiver");
                var path = new List<Vector3>();
                for (float x = -17f; x <= 17f; x += 0.7f) path.Add(new Vector3(x, -0.17f, RiverZ(x)));
                Ribbon(river1, path, t => 1.75f, Vector3.UnitY, 0.55f);
                // hồ lửa dưới vách vỏ nguội sẫm hơn (lớp riêng); 3 dòng chảy trên núi + khe nứt sáng ngoài bãi chung lưới với sông
                MeshData lake = Sheet("LavaLake", -34f, 34f, 9.5f, 44f, 2.4f, (x, z) => -7.1f, (x, z) => new Vector4(0.1f, 0f, 0f, 1f));
                var peak = new Vector3(-1.1f, -8f, 22.5f);
                Cone(_m, peak, 9.2f, 1.75f, 7.6f, 5, H("#3A2A2A"), H("#5C4038"), H("#9A4A26"));
                Shapes.Disc(river1, SceneryMat.Solid, Shapes.Place(peak + new Vector3(0f, 7.1f, 0f)), 1.7f, 18, Shapes.Flat(new Vector4(1f, 0f, 0f, 1f)));
                float[] yaws = { -2.35f, -1.62f, -0.95f };
                for (int k = 0; k < yaws.Length; k++)
                {
                    var flow = new List<Vector3>();
                    for (int i = 0; i <= 14; i++)
                    {
                        float t = i / 14f, a = yaws[k] + 0.22f * (float)Math.Sin(t * 5f + k * 2.1f) * t;
                        flow.Add(ConeAt(peak, 9.2f, 1.75f, 7.6f, 5, a, t) + new Vector3(0f, 0.16f, -0.1f));
                    }
                    Ribbon(river1, flow, t => 0.75f + 0.75f * t, Vector3.Normalize(new Vector3(0f, 0.75f, -0.65f)), 0.9f);
                }
                for (int i = 0; i < 26; i++)
                {
                    var q = new Vector2(_rnd.Range(-8.5f, 8.5f), _rnd.Range(-8.5f, 7.4f));
                    if (Out(_s.Region, _r, q.X, q.Y) < 1.6f) continue;
                    Ribbon(river1, Crack(q, _rnd.Range(0f, 6.2f), _rnd.Range(1.4f, 2.4f), 6, 0.03f), t => 0.03f + 0.2f * (float)Math.Sin(Pi * Math.Min(1f, 0.08f + t)), Vector3.UnitY);
                }
                Layer("Lava", river1, 0, hot, mid, crust).Scale = 0.2f;
                Layer("LavaLake", lake, 0, L("#FFB04A", 1.5f), L("#E0560F", 1.05f), L("#5E1C10", 0.8f)).Scale = 0.14f;
                Cracks(20, Pal.Mul(rock, 0.72f), 0.085f);
                // vật cản
                BasaltRock(_a.Obstacles[0], 21, basalt, warm);
                BasaltRock(_a.Obstacles[1], 22, basalt, warm);
                ArenaObstacle p = _a.Obstacles[2];
                for (int k = 0; k < 7; k++)
                {
                    float a = k * 2.4f, d = k == 0 ? 0f : p.Radius * 0.62f;
                    Prism(p.X + (float)Math.Cos(a) * d, p.Y + (float)Math.Sin(a) * d, p.Radius * 0.36f, 0.56f - 0.05f * k, basalt, H("#8C6F62"));
                }
                // cột đá đen hai bên mép vực
                foreach (float x0 in new[] { -7.4f, 5.9f })
                    for (int k = 0; k < 11; k++)
                    {
                        float a = k * 2.4f, d = 0.42f * (float)Math.Sqrt(k), x = x0 + (float)Math.Cos(a) * d * 1.3f, z = 7.2f + (x0 > 0f ? 0.4f : 0f) + (float)Math.Sin(a) * d * 0.7f;
                        if (Out(_s.Region, _r, x, z) > 1.2f) Prism(x, z, 0.4f, 2.2f - 0.17f * k, basalt, H("#7D6258"));
                    }
                var trees = new[] { new Vector3(-5.1f, 7.3f, 2.9f), new Vector3(4.1f, 7.5f, 2.4f), new Vector3(8.2f, 5.6f, 3.1f), new Vector3(-8.8f, 4.9f, 3f), new Vector3(-2.6f, 10f, 2.2f), new Vector3(6.8f, 10.1f, 2.4f) };
                for (int i = 0; i < trees.Length; i++) ArenaKit.DeadTree(_m, G(trees[i].X, trees[i].Y), trees[i].Z, 60 + i, burn);
                Scatter(46, 9.5f, -8.5f, 10.2f, 0.4f, (q, front) =>
                {
                    if (Math.Abs(q.Y - RiverZ(q.X)) < 1.25f) return;
                    float sz = front ? _rnd.Range(0.3f, 0.55f) : _rnd.Range(0.45f, 1.25f);
                    ArenaKit.Boulder(_m, G(q.X, q.Y, -0.05f), new Vector3(sz, sz * 0.75f, sz * 0.9f), _seed++, _rnd.Chance(0.5f) ? basalt : rock, warm, 0.5f, _rnd.Range(0f, 360f));
                }, 1.2f);
                Inside(26, q => Pebble(q, H("#6E5348"), 0.09f, 0.2f));
                Halo(peak + new Vector3(0f, 7.6f, -0.4f), 4.2f, "#FF7A2A", 0.5f);
                Halo(new Vector3(-3.5f, -0.1f, 8.6f), 2.2f, "#FF6A20", 0.22f, 0, 0.45f);
                Halo(new Vector3(3.2f, -0.1f, 8.8f), 2.4f, "#FF6A20", 0.22f, 0, 0.45f);
                _s.Motes = TowerMotes.Of(4)[0];
            }

            private void BasaltRock(ArenaObstacle o, int seed, Vector4 stone, Vector4 cover)
            {
                float d = o.Radius * 2.15f;
                ArenaKit.Boulder(_m, G(o.X, o.Y, -0.06f), new Vector3(d, d * 0.92f, d * 0.94f), seed, stone, cover, 0.6f, seed * 31f, 2);
                for (int k = 0; k < 3; k++)
                {
                    float a = k * 2.2f + seed;
                    ArenaKit.Boulder(_m, G(o.X + (float)Math.Cos(a) * o.Radius * 0.85f, o.Y + (float)Math.Sin(a) * o.Radius * 0.85f, -0.05f), new Vector3(d * 0.42f), seed + 50 + k, stone, cover, 0.5f, k * 70f);
                }
            }

            private void Prism(float x, float z, float r, float h, Vector4 side, Vector4 top)
            {
                float k = 0.85f + 0.3f * Rand(_seed++, 3, 71);
                ArenaKit.Prism(_m, Shapes.Place(G(x, z), 15f), 6, r, r * 0.95f, h, 0.06f, (q, n) => Pal.WithA(Pal.Mul(side, k * (0.6f + 0.5f * Clamp01(q.Y / Math.Max(0.2f, h)))), 0f), Shapes.Flat(Pal.Mul(top, k)), StoneEx, 0.3f);
            }

            private void Pebble(Vector2 q, Vector4 col, float s0, float s1)
            {
                float sz = _rnd.Range(s0, s1);
                Shapes.Ico(_m, SceneryMat.Solid, Shapes.Place(G(q.X, q.Y, -0.01f), _rnd.Range(0f, 360f)), new Vector3(sz * 0.6f, sz * 0.3f, sz * 0.5f), 0, null, Shapes.Flat(Pal.Mul(col, _rnd.Range(0.85f, 1.15f))), false, -0.3f, StoneEx);
            }

            private static float ConeRadius(float baseR, float topR, float t) => Lerp(topR, baseR, (float)Math.Pow(t, 1.45f));

            /// <summary>Điểm trên sườn núi lửa: t 0 = miệng, 1 = chân.</summary>
            private static Vector3 ConeAt(Vector3 at, float baseR, float topR, float h, int seed, float a, float t)
            {
                float ridge = Fbm((float)Math.Cos(a) * 2.6f + 9f, (float)Math.Sin(a) * 2.6f + t * 1.1f, 3, seed) - 0.5f;
                float r = ConeRadius(baseR, topR, t) * (1f + 0.3f * ridge * Smooth(0f, 0.4f, t));
                return at + new Vector3((float)Math.Cos(a) * r, h * (1f - t) + ridge * 0.9f * (1f - t * 0.5f), (float)Math.Sin(a) * r);
            }

            private static void Cone(MeshData m, Vector3 at, float baseR, float topR, float h, int seed, Vector4 low, Vector4 high, Vector4 rim)
            {
                const int rings = 11, sides = 44;
                int start = m.VertexCount;
                var part = new MeshData();
                for (int i = -1; i <= rings; i++)
                for (int k = 0; k < sides; k++)
                {
                    float a = k * 2f * Pi / sides, t = Math.Max(0, i) / (float)rings;
                    Vector3 p = ConeAt(at, baseR, topR, h, seed, a, t);
                    if (i < 0) p = new Vector3(at.X + (p.X - at.X) * 0.8f, p.Y - 0.9f, at.Z + (p.Z - at.Z) * 0.8f);   // mép trong miệng núi
                    float n = Fbm((float)Math.Cos(a) * 5f + 3f, (float)Math.Sin(a) * 5f + t * 4f, 3, seed + 1);
                    Vector4 c = Pal.Lerp(Pal.Lerp(high, low, t), rim, i < 0 ? 0.9f : Smooth(0.16f, 0f, t) * 0.7f + Smooth(0.75f, 1f, t) * 0.35f);
                    part.AddVertex(p, Vector3.UnitY, Pal.WithA(Pal.Mul(c, 0.7f + 0.6f * n), 0f), default, StoneEx);
                }
                for (int i = 0; i <= rings; i++)
                for (int k = 0; k < sides; k++)
                {
                    int k1 = (k + 1) % sides, a = i * sides;
                    part.AddQuad(SceneryMat.Solid, a + k, a + k1, a + sides + k1, a + sides + k);
                }
                part.RecalculateNormals(false);
                m.Append(part);
            }

            // ------------------------------------------------------------------ 5. Hang Pha Lê

            /// <summary>Lòng hang tím: vách đá dâng sau lưng, cụm pha lê khổng lồ tím / hồng / lam, măng đá, hồ nước xanh phát sáng, nấm sáng nhỏ.</summary>
            public void Crystal()
            {
                Vector4 floor = H("#A9A8DE"), deep = H("#5A4EA0"), wall = H("#5D4DA0"), night = H("#372C78"), light = H("#D3CDF4");
                _s.Ground = Ground(SceneryMat.Solid, (float x, float z, float y, float slope, out Vector4 c, out Vector2 uv, out Vector4 ex) =>
                {
                    float n = Fbm(x * 0.4f, z * 0.4f, 3, 73);
                    c = Pal.Lerp(Pal.Lerp(deep, wall, n), floor, Calm(x, z) * (0.8f + 0.2f * n));
                    c = Pal.Lerp(c, light, 0.5f * Trail(x, z, 0.8f) * Smooth(14f, 8f, Math.Abs(x)));
                    float layer = 0.5f + 0.5f * (float)Math.Sin(y * 3.1f + 2.5f * Fbm(x * 0.4f, z * 0.4f, 2, 74));   // vách có vỉa
                    c = Pal.Lerp(c, Pal.Lerp(night, wall, layer * 0.7f + 0.3f * n), Smooth(0.3f, 1.6f, y));
                    c = Pal.WithA(Pal.Mul(c, 0.88f + 0.26f * Fbm(x * 1.6f, z * 1.6f, 2, 75)), 0f);
                    uv = default;
                    ex = new Vector4(0.12f, 0f, 0f, 0.75f);
                });
                Cracks(18, Pal.Mul(deep, 0.85f), 0.08f);
                Vector4 vio0 = H("#6B3FC4"), vio1 = H("#C9A6FF"), pink0 = H("#C23C9C"), pink1 = H("#FFB4EA"), cy0 = H("#2A78C9"), cy1 = H("#A6F0FF");
                void Cluster(float x, float z, float h, float r, int n, int color, float dy = 0f)
                {
                    (Vector4 a, Vector4 b, string g) = color == 0 ? (vio0, vio1, "#B388FF") : color == 1 ? (pink0, pink1, "#FF8AD8") : (cy0, cy1, "#7FE4FF");
                    ArenaKit.CrystalCluster(_m, G(x, z, dy), h, r, n, _seed++, a, b, 0.75f);
                    if (h > 1.2f) Halo(G(x, z, h * 0.5f), h * 0.95f, g, 0.16f);
                    Block(new Vector2(x, z), r * 2.2f);
                }
                Cluster(-2.0f, 8.6f, 3.9f, 0.62f, 9, 0);
                Cluster(-4.6f, 8.9f, 2.7f, 0.42f, 7, 2);
                Cluster(0.7f, 9.2f, 2.5f, 0.4f, 7, 1);
                Cluster(6.9f, 8.9f, 3.4f, 0.55f, 8, 1);
                Cluster(-8.2f, 6.8f, 2.9f, 0.5f, 7, 1);
                Cluster(8.9f, 4.6f, 2.2f, 0.4f, 6, 2);
                Cluster(5.9f, 7.3f, 1.3f, 0.24f, 5, 2);
                Cluster(-5.9f, 6.6f, 1.5f, 0.26f, 6, 0);
                Cluster(2.0f, 11.2f, 2.4f, 0.4f, 6, 2, -0.2f);
                Cluster(-3.4f, 11.6f, 2.6f, 0.42f, 6, 1, -0.3f);
                Cluster(5.4f, 11.4f, 2.4f, 0.4f, 6, 1, -0.3f);
                // pha lê mọc trên vách
                Cluster(3.6f, 12.6f, 3.4f, 0.55f, 7, 0, -0.3f);
                Cluster(-6.2f, 12.4f, 2.8f, 0.5f, 7, 0, -0.3f);
                Cluster(-0.8f, 13.4f, 2.2f, 0.42f, 6, 2, -0.3f);
                for (int i = 0; i < 9; i++)   // măng đá
                {
                    float x = -9f + i * 2.2f + _rnd.Range(-0.6f, 0.6f), z = 10.3f + _rnd.Range(-0.5f, 1f);
                    if (!Clear(new Vector2(x, z), 0.3f)) continue;
                    ArenaKit.Spire(_m, G(x, z), _rnd.Range(1.4f, 2.8f), _rnd.Range(0.35f, 0.6f), _seed++, night, wall, 0.2f);
                }
                // hồ nước xanh phát sáng
                Pool(3.9f, 8.5f, 1.75f, 0.95f, H("#9FDCFF"), H("#3D9BF2"), H("#1B5CC8"), 0.55f);
                Halo(new Vector3(3.9f, 0.25f, 8.5f), 2.2f, "#4FB2FF", 0.16f, 0, 0.5f);
                // vật cản: 2 cụm pha lê, 1 tảng thấp mọc tinh thể
                ArenaObstacle o0 = _a.Obstacles[0], o1 = _a.Obstacles[1], o2 = _a.Obstacles[2];
                ArenaKit.CrystalCluster(_m, G(o0.X, o0.Y), 1.45f, o0.Radius * 0.5f, 8, 301, vio0, vio1, 0.6f, 0.45f);
                ArenaKit.CrystalCluster(_m, G(o1.X, o1.Y), 1.3f, o1.Radius * 0.48f, 7, 302, cy0, cy1, 0.6f, 0.45f);
                ArenaKit.Boulder(_m, G(o2.X, o2.Y, -0.08f), new Vector3(o2.Radius * 2.1f, 0.52f, o2.Radius * 1.9f), 33, wall, light, 0.6f, 40f, 2);
                ArenaKit.CrystalCluster(_m, G(o2.X, o2.Y, 0.2f), 0.42f, 0.1f, 5, 303, pink0, pink1, 0.6f);
                Scatter(52, 9f, -8.5f, 9.8f, 0.3f, (q, front) =>
                {
                    float k = _rnd.Next();
                    if (k < 0.4f) ArenaKit.CrystalCluster(_m, G(q.X, q.Y), front ? _rnd.Range(0.25f, 0.45f) : _rnd.Range(0.5f, 1.1f), front ? 0.08f : 0.14f, 4, _seed++, k < 0.14f ? pink0 : k < 0.27f ? cy0 : vio0, k < 0.14f ? pink1 : k < 0.27f ? cy1 : vio1, 0.65f);
                    else if (k < 0.7f) GlowShroom(q.X, q.Y, front ? 0.28f : _rnd.Range(0.35f, 0.7f), "#8FF3FF");
                    else
                    {
                        float sz = front ? _rnd.Range(0.3f, 0.5f) : _rnd.Range(0.5f, 1.1f);
                        ArenaKit.Boulder(_m, G(q.X, q.Y, -0.05f), new Vector3(sz, sz * 0.7f, sz * 0.9f), _seed++, wall, light, 0.35f, _rnd.Range(0f, 360f));
                    }
                }, 1.1f);
                Inside(22, q => Pebble(q, H("#6257A0"), 0.08f, 0.18f));
                _s.Motes = TowerMotes.Of(3)[0];
            }

            /// <summary>Nấm nhỏ mũ tròn phát sáng (hạt lam trên tranh hang và rừng đêm).</summary>
            private void GlowShroom(float x, float z, float h, string hex)
            {
                Vector4 cap = H(hex);
                ArenaKit.Mushroom(_m, G(x, z), h, h * 0.62f, _seed++, H("#D9D4EE"), cap, Vector4.One, 0.8f, 0f, false, 8);
            }

            /// <summary>Vũng nước phẳng hình bầu dục: viền sáng, lòng sẫm dần, mặt bóng.</summary>
            private void Pool(float cx, float cz, float rx, float rz, Vector4 rim, Vector4 mid, Vector4 deep, float emit, float y = 0.03f)
            {
                const int sides = 40;
                float[] rr = { 1f, 0.9f, 0.6f, 0f };
                Vector4[] cc = { rim, mid, Pal.Lerp(mid, deep, 0.6f), deep };
                int start = _m.VertexCount;
                for (int i = 0; i < 4; i++)
                for (int k = 0; k <= sides; k++)
                {
                    float a = k * 2f * Pi / sides, w = 1f + 0.12f * (float)Math.Sin(a * 3f + cx) + 0.06f * (float)Math.Sin(a * 5f + cz);
                    _m.AddVertex(new Vector3(cx + (float)Math.Cos(a) * rx * rr[i] * w, y, cz + (float)Math.Sin(a) * rz * rr[i] * w), Vector3.UnitY, Pal.WithA(cc[i], 0f), default, new Vector4(0.9f, emit * (i == 0 ? 1.3f : 1f), 0f, 0f));
                }
                for (int i = 0; i < 3; i++)
                for (int k = 0; k < sides; k++)
                {
                    int a = start + i * (sides + 1) + k;
                    _m.AddQuad(SceneryMat.Solid, a + sides + 1, a + sides + 2, a + 1, a);
                }
                Block(new Vector2(cx, cz), Math.Max(rx, rz));
            }

            // ------------------------------------------------------------------ 6. Đồng Hoàng Hôn

            /// <summary>Đồng vàng lúc chiều: vạt lúa chín sau bãi lay theo gió, cuộn rơm, bù nhìn, phong lá đỏ, rào gỗ.</summary>
            public void Wheat()
            {
                Vector4 gold = H("#B99445"), hay = H("#A88238"), far = H("#C99A3E"), olive = H("#8F8038");
                _s.Ground = Ground(SceneryMat.Terrain, (float x, float z, float y, float slope, out Vector4 c, out Vector2 uv, out Vector4 ex) =>
                {
                    float n = Fbm(x * 0.21f, z * 0.21f, 3, 77);
                    c = Pal.Lerp(Pal.Lerp(hay, olive, n), gold, Calm(x, z) * 0.7f);
                    c = Pal.Lerp(c, far, Smooth(13f, 22f, z));
                    c = Pal.Mul(c, 0.92f + 0.18f * n);
                    c.W = 0f;
                    float path = Trail(x, z, 0.85f) * Smooth(24f, 13f, Math.Abs(x));
                    uv = new Vector2(path * 0.92f, 0f);
                    ex = new Vector4(0f, 0f, 0.95f, Fbm(x * 0.8f + 5f, z * 0.8f, 2, 99));
                });
                var wheat = new MeshData("Wheat");
                Vector4 low = H("#94631F"), tip = H("#F0BE55"), ear = H("#FFD67A");
                void Field(float cx, float cz, float rx, float rz, float h, int perM)
                {
                    int n = (int)(Pi * rx * rz * perM);
                    for (int i = 0; i < n; i++)
                    {
                        Vector2 d = _rnd.InDisc();
                        float x = cx + d.X * rx, z = cz + d.Y * rz;
                        if (Out(_s.Region, _r, x, z) < 1.2f) continue;
                        float k = _rnd.Range(0.8f, 1.15f), a = _rnd.Range(0f, 2f * Pi);
                        var dir = new Vector3((float)Math.Cos(a) * 0.35f + 0.8f, 0f, (float)Math.Sin(a) * 0.6f);
                        FloraGen.Blade(wheat, SceneryMat.Grass, G(x, z, -0.03f), Vector3.Normalize(dir), h * k, 0.13f, 0.8f, Pal.Mul(low, k), Pal.Lerp(tip, ear, _rnd.Next()));
                    }
                    Block(new Vector2(cx, cz), Math.Min(rx, rz));
                }
                Field(-3.9f, 9.0f, 2.9f, 1.35f, 0.95f, 48);
                Field(3.7f, 10.3f, 3.2f, 1.5f, 1.0f, 44);
                Field(-1.2f, 13.2f, 4.2f, 1.7f, 1.0f, 34);
                Field(-8.6f, 11.6f, 2.6f, 2.0f, 1.0f, 30);
                Field(8.4f, 14.2f, 3.4f, 2.0f, 1.0f, 26);
                Field(1.5f, 18.4f, 6.5f, 1.9f, 1.1f, 16);
                Field(-8.5f, 19.5f, 4.5f, 2.0f, 1.1f, 14);
                _s.Plants = wheat;
                Bale(_a.Obstacles[0].X, _a.Obstacles[0].Y, _a.Obstacles[0].Radius * 0.95f, 1.15f, 24f);
                Bale(_a.Obstacles[1].X, _a.Obstacles[1].Y, _a.Obstacles[1].Radius * 0.95f, 0.8f, -30f);
                BaleBox(_a.Obstacles[2].X, _a.Obstacles[2].Y, 0.95f, 0.46f, 0.72f, 18f);
                Bale(6.9f, 8.0f, 0.8f, 1.2f, -35f);
                Bale(8.4f, 7.2f, 0.72f, 1.1f, 20f);
                Bale(-7.3f, 7.2f, 0.75f, 1.2f, 50f);
                Bale(0.4f, 10.6f, 0.7f, 1.1f, 10f);
                BaleBox(-8.6f, 3.6f, 1.1f, 0.55f, 0.8f, 30f);
                BaleBox(8.9f, -2.5f, 1.0f, 0.5f, 0.75f, 70f);
                Scarecrow(-3.7f, 8.6f);
                Fence(-10.5f, 7.9f, -5.6f, 7.55f);
                Fence(5.0f, 8.1f, 9.8f, 10.2f);
                Tree(-5.2f, 11.4f, "Tree_Maple", TreeKind.Maple, 0.95f, null);
                Tree(6.0f, 12.6f, "Tree_Maple", TreeKind.Maple, 1.0f, new Vector4(1.1f, 1.25f, 0.8f, 1f));
                Tree(2.2f, 15.4f, "Tree_Maple", TreeKind.Maple, 0.9f, new Vector4(1.15f, 1.5f, 0.7f, 1f));
                Tree(-10.6f, 2.6f, "Tree_Maple", TreeKind.Maple, 0.95f, null);
                Tree(11.2f, 4.8f, "Tree_Maple", TreeKind.Maple, 0.95f, new Vector4(1.1f, 1.4f, 0.75f, 1f));
                for (int i = 0; i < 26; i++)   // hàng cây xa đỏ cam
                {
                    float x = _rnd.Range(-22f, 22f), z = _rnd.Range(21f, 38f);
                    if (Clear(new Vector2(x, z), 1f)) Tree(x, z, "FarTree_Broadleaf", TreeKind.Oak, _rnd.Range(0.8f, 1.2f), Vector4.Lerp(new Vector4(3.2f, 0.85f, 0.45f, 1f), new Vector4(3f, 1.5f, 0.5f, 1f), _rnd.Next()), true);
                }
                Scatter(26, 9f, -8.5f, 8f, 0.4f, (q, front) =>
                {
                    float k = _rnd.Next(), sz = front ? _rnd.Range(0.25f, 0.4f) : _rnd.Range(0.3f, 0.6f);
                    if (k < 0.45f) Pumpkin(q.X, q.Y, sz * 0.55f);
                    else ArenaKit.Boulder(_m, G(q.X, q.Y, -0.05f), new Vector3(sz, sz * 0.65f, sz * 0.9f), _seed++, H("#9A8B70"), H("#B99445"), 0.4f, _rnd.Range(0f, 360f));
                }, 0.9f);
                Vector4 dry = H("#8F6E2C"), dryTip = H("#E2BC62");
                Inside(230, q =>   // cỏ khô thấp trong bãi
                {
                    if (Trail(q.X, q.Y, 0.85f) > 0.3f) return;
                    for (int k = 0; k < 3; k++)
                    {
                        float a = _rnd.Range(0f, 2f * Pi);
                        FloraGen.Blade(wheat, SceneryMat.Grass, G(q.X + _rnd.Range(-0.08f, 0.08f), q.Y + _rnd.Range(-0.08f, 0.08f)), new Vector3((float)Math.Cos(a), 0f, (float)Math.Sin(a)), _rnd.Range(0.09f, 0.15f), 0.035f, 1f, dry, dryTip);
                    }
                }, 0.1f);
                for (int i = 0; i < 150; i++)   // cỏ khô cao hơn quanh mép
                {
                    var q = new Vector2(_rnd.Range(-11f, 11f), _rnd.Range(-9f, 8.4f));
                    float o = Out(_s.Region, _r, q.X, q.Y);
                    if (o < 0.6f || !Clear(q, 0.1f)) continue;
                    for (int k = 0; k < 6; k++)
                    {
                        float a = _rnd.Range(0f, 2f * Pi);
                        FloraGen.Blade(wheat, SceneryMat.Grass, G(q.X + _rnd.Range(-0.18f, 0.18f), q.Y + _rnd.Range(-0.18f, 0.18f)), new Vector3((float)Math.Cos(a), 0f, (float)Math.Sin(a)), _rnd.Range(0.2f, Front(q.Y) ? 0.32f : 0.5f), 0.05f, 1f, dry, dryTip);
                    }
                }
                _s.Motes = new MoteLayer { Shape = MoteShape.Petal, Amount = 0.6f, SizeMin = 0.05f, SizeMax = 0.11f, Drift = new Vector3(0.9f, -0.3f, 0.2f), Sway = 0.6f, ColorA = "#E8662E", ColorB = "#F5B548", PowerA = 0.95f, PowerB = 0.95f, Flicker = 0f, Rate = 0.9f, Spin = 2.4f };
            }

            /// <summary>Cuộn rơm nằm ngang: thân vàng có thớ, 2 đầu xoắn ốc.</summary>
            private void Bale(float x, float z, float r, float len, float yaw)
            {
                Matrix4x4 xf = Matrix4x4.CreateRotationZ(Pi / 2f) * Shapes.Place(G(x, z, r * 0.94f), yaw);
                Vector4 body = H("#D9A347"), dark = H("#A8742A"), end = H("#E9BE68");
                var prof = new[] { new Vector2(r * 0.9f, -len * 0.5f), new Vector2(r, -len * 0.44f), new Vector2(r * 1.01f, 0f), new Vector2(r, len * 0.44f), new Vector2(r * 0.9f, len * 0.5f) };
                Shapes.Lathe(_m, SceneryMat.Solid, xf, prof, 20, (p, n) =>
                {
                    float band = Math.Abs(Math.Abs(p.Y) - len * 0.24f) < 0.03f ? 0.6f : 1f;
                    return Pal.WithA(Pal.Mul(Pal.Lerp(dark, body, 0.45f + 0.55f * Noise3.Value(new Vector3(p.X * 9f, p.Y * 3f, p.Z * 9f))), band), 0f);
                }, new Vector4(0.05f, 0f, 0.5f, 0f));
                foreach (float s in new[] { -1f, 1f })
                {
                    Matrix4x4 cap = Matrix4x4.CreateRotationX(s > 0f ? 0f : Pi) * Matrix4x4.CreateTranslation(0f, s * len * 0.5f, 0f) * xf;
                    const int turns = 5;
                    int c = _m.VertexCount;
                    Vector3 up = Vector3.Normalize(Vector3.TransformNormal(Vector3.UnitY, cap));
                    for (int i = 0; i <= turns; i++)
                    for (int k = 0; k <= 16; k++)
                    {
                        float a = k * 2f * Pi / 16f, rr = r * 0.9f * i / turns;
                        _m.AddVertex(Vector3.Transform(new Vector3((float)Math.Cos(a) * rr, 0f, (float)Math.Sin(a) * rr), cap), up, Pal.WithA(i % 2 == 0 ? end : Pal.Lerp(dark, end, 0.25f), 0f), default, new Vector4(0.05f, 0f, 0f, 0f));
                    }
                    for (int i = 0; i < turns; i++)
                    for (int k = 0; k < 16; k++)
                    {
                        int a = c + i * 17 + k;
                        _m.AddQuad(SceneryMat.Solid, a, a + 1, a + 18, a + 17);
                    }
                }
                Block(new Vector2(x, z), Math.Max(r, len * 0.5f));
            }

            private void BaleBox(float x, float z, float w, float h, float d, float yaw)
            {
                Vector4 body = H("#D9A347"), dark = H("#A8742A");
                Shapes.RoundedBox(_m, SceneryMat.Solid, Shapes.Place(G(x, z, h * 0.5f - 0.02f), yaw), new Vector3(w, h, d), (p, n) =>
                    Pal.WithA(Pal.Mul(Pal.Lerp(dark, body, 0.45f + 0.55f * Noise3.Value(new Vector3(p.X * 3f, p.Y * 12f, p.Z * 9f))), Math.Abs(Math.Abs(p.X) - w * 0.25f) < 0.05f ? 0.62f : 1f), 0f), 0.05f, new Vector4(0.05f, 0f, 0.4f, 0f));
                Block(new Vector2(x, z), w * 0.6f);
            }

            private void Pumpkin(float x, float z, float r)
            {
                Vector4 a = H("#E27A22"), b = H("#B4521A");
                Shapes.Ico(_m, SceneryMat.Solid, Shapes.Place(G(x, z, r * 0.7f), _rnd.Range(0f, 90f)), new Vector3(r, r * 0.78f, r), 2, d => 1f - 0.1f * Math.Abs((float)Math.Sin(Math.Atan2(d.Z, d.X) * 4.0)) * (1f - Math.Abs(d.Y)),
                           (p, n) => Pal.WithA(Pal.Lerp(b, a, Math.Abs((float)Math.Cos(Math.Atan2(p.Z, p.X) * 4.0))), 0f), true, -2f, new Vector4(0.35f, 0f, 0f, 0f));
                Shapes.Tube(_m, SceneryMat.Solid, new[] { G(x, z, r * 1.35f), G(x + r * 0.15f, z, r * 1.75f) }, new[] { r * 0.14f, r * 0.09f }, 5, Shapes.Flat(H("#5E6B2C")));
            }

            private void Plank(Vector3 a, Vector3 b, float r, Vector4 col, int sides = 6) =>
                Shapes.Tube(_m, SceneryMat.Solid, new[] { a, b }, new[] { r, r * 0.92f }, sides, Shapes.Flat(col), true, true, extra: new Vector4(0.05f, 0f, 0.9f, 0f));

            private void Fence(float x0, float z0, float x1, float z1)
            {
                int n = Math.Max(1, (int)Math.Round(Vector2.Distance(new Vector2(x0, z0), new Vector2(x1, z1)) / 1.5f));
                Vector4 wood = H("#8A6238");
                for (int i = 0; i <= n; i++)
                {
                    float t = i / (float)n, x = Lerp(x0, x1, t), z = Lerp(z0, z1, t);
                    Plank(G(x, z, -0.1f), G(x, z, 0.85f), 0.06f, wood);
                    if (i == n || i == n / 2) continue;
                    float xb = Lerp(x0, x1, (i + 1) / (float)n), zb = Lerp(z0, z1, (i + 1) / (float)n);
                    Plank(G(x, z, 0.68f), G(xb, zb, 0.64f), 0.04f, Pal.Mul(wood, 1.12f), 5);
                    Plank(G(x, z, 0.36f), G(xb, zb, 0.4f), 0.04f, Pal.Mul(wood, 1.05f), 5);
                }
            }

            private void Scarecrow(float x, float z)
            {
                Vector4 wood = H("#7A5633"), cloth = H("#B5452F"), sack = H("#E8CB94"), straw = H("#E5B657");
                Plank(G(x, z, -0.1f), G(x, z, 1.9f), 0.06f, wood);
                Plank(G(x - 0.75f, z, 1.38f), G(x + 0.75f, z, 1.44f), 0.05f, wood);
                Shapes.Lathe(_m, SceneryMat.Solid, Shapes.Place(G(x, z, 0.75f)), new[] { new Vector2(0.4f, 0f), new Vector2(0.3f, 0.35f), new Vector2(0.24f, 0.72f), new Vector2(0.08f, 0.8f) }, 10, (p, n) => Pal.WithA(Pal.Mul(cloth, 0.8f + 0.3f * p.Y), 0f), new Vector4(0.02f, 0f, 0f, 0f));
                foreach (float s in new[] { -1f, 1f })
                {
                    Shapes.Tube(_m, SceneryMat.Solid, new[] { G(x + s * 0.12f, z, 1.4f), G(x + s * 0.62f, z, 1.42f) }, new[] { 0.13f, 0.15f }, 8, Shapes.Flat(cloth));
                    Shapes.Tube(_m, SceneryMat.Solid, new[] { G(x + s * 0.6f, z, 1.42f), G(x + s * 0.82f, z, 1.36f) }, new[] { 0.09f, 0.13f }, 6, Shapes.Flat(straw));
                }
                Shapes.Ico(_m, SceneryMat.Solid, Shapes.Place(G(x, z, 1.78f)), new Vector3(0.24f, 0.26f, 0.23f), 2, null, Shapes.Flat(sack));
                Shapes.Lathe(_m, SceneryMat.Solid, Shapes.Place(G(x, z, 1.9f), 0f, 1f, 6f), new[] { new Vector2(0.46f, 0f), new Vector2(0.24f, 0.06f), new Vector2(0.16f, 0.24f), new Vector2(0.01f, 0.42f) }, 12, (p, n) => Pal.WithA(p.Y > 0.05f && p.Y < 0.1f ? cloth : straw, 0f), new Vector4(0.05f, 0f, 0f, 0f));
            }

            // ------------------------------------------------------------------ 7. Rừng Đêm

            /// <summary>Rừng nửa đêm: nấm khổng lồ lam / tím / ngọc phát sáng, ao soi trăng, đèn lồng, thông đen dày phía sau, đom đóm.</summary>
            public void NightWood()
            {
                Vector4 moss = H("#7DB0AE"), dark = H("#2C5560"), blue = H("#3A6474"), trail = H("#93AEB6");
                _s.Ground = Ground(SceneryMat.Terrain, (float x, float z, float y, float slope, out Vector4 c, out Vector2 uv, out Vector4 ex) =>
                {
                    float n = Fbm(x * 0.24f, z * 0.24f, 3, 79);
                    c = Pal.Lerp(Pal.Lerp(dark, blue, n), moss, Calm(x, z) * 0.85f);
                    c = Pal.Lerp(c, trail, 0.55f * Trail(x, z, 0.8f) * Smooth(15f, 9f, Math.Abs(x)));
                    c = Pal.Mul(c, 0.9f + 0.2f * n);
                    c.W = 0f;
                    uv = default;
                    ex = new Vector4(0f, 0f, 0f, Fbm(x * 0.8f + 5f, z * 0.8f, 2, 99));
                });
                Vector4 stem = H("#C9D3EA");
                void Giant(float x, float z, float h, float cap, string col, string spot, string halo, float power = 0.2f)
                {
                    Vector3 top = ArenaKit.Mushroom(_m, G(x, z), h, cap, _seed++, stem, H(col), H(spot), 0.62f, 0f, false);
                    Halo(top + new Vector3(0f, cap * 0.2f, -0.2f), cap * 2.1f, halo, power);
                    Block(new Vector2(x, z), cap * 0.6f);
                }
                Giant(-2.4f, 9.0f, 3.2f, 1.75f, "#4FC9F2", "#E8FDFF", "#62DCFF");
                Giant(-5.2f, 8.4f, 2.1f, 1.15f, "#5FE0B8", "#EFFFF6", "#6FF0C8");
                Giant(0.2f, 9.7f, 2.3f, 1.1f, "#A48CF0", "#F2EAFF", "#A88CFF");
                Giant(7.2f, 9.0f, 3.0f, 1.55f, "#B79BFA", "#F6EEFF", "#B08EFF");
                Giant(-8.6f, 5.4f, 2.6f, 1.4f, "#A48CF0", "#F2EAFF", "#A88CFF", 0.15f);
                Giant(9.3f, 4.2f, 2.2f, 1.2f, "#4FC9F2", "#E8FDFF", "#62DCFF", 0.15f);
                Giant(-0.9f, 13.6f, 3.0f, 1.5f, "#5FE0B8", "#EFFFF6", "#6FF0C8", 0.15f);
                Giant(5.6f, 14.4f, 3.2f, 1.6f, "#4FC9F2", "#E8FDFF", "#62DCFF", 0.15f);
                // ao soi trăng
                Pool(3.7f, 9.3f, 2.2f, 1.3f, H("#6FA9D8"), H("#2B5B9C"), H("#173A78"), 0.35f, -0.06f);
                Shapes.Disc(_m, SceneryMat.Solid, Shapes.Place(new Vector3(4.2f, -0.035f, 9.35f)), 0.42f, 20, Shapes.Flat(H("#F4F7FF")));
                SetEmit(21 + 1, 0.9f);
                Halo(new Vector3(4.2f, 0.05f, 9.3f), 1.5f, "#BFD8FF", 0.2f, 0, 0.6f);
                for (int k = 0; k < 9; k++)   // đá quanh ao
                {
                    float a = k * 0.72f + 0.2f, x = 3.7f + (float)Math.Cos(a) * 2.45f, z = 9.3f + (float)Math.Sin(a) * 1.5f, sz = _rnd.Range(0.3f, 0.55f);
                    ArenaKit.Boulder(_m, G(x, z, -0.05f), new Vector3(sz, sz * 0.7f, sz), _seed++, H("#5D7688"), H("#7FA3AC"), 0.5f, k * 50f);
                }
                foreach (Vector2 q in new[] { new Vector2(-3.6f, 6.9f), new Vector2(5.9f, 6.6f), new Vector2(-7.4f, 7.4f), new Vector2(1.6f, 7.7f) }) Lantern(q.X, q.Y);
                // vật cản: 2 nấm sáng, 1 gốc cây mọc nấm
                ArenaObstacle o0 = _a.Obstacles[0], o1 = _a.Obstacles[1], o2 = _a.Obstacles[2];
                Obst(o0, "#4FC9F2", "#E8FDFF");
                Obst(o1, "#B79BFA", "#F6EEFF");
                void Obst(ArenaObstacle o, string col, string spot)
                {
                    ArenaKit.Mushroom(_m, G(o.X, o.Y), 1.35f, o.Radius * 1.25f, _seed++, stem, H(col), H(spot), 0.55f, 0f, false);
                    for (int k = 0; k < 3; k++)
                    {
                        float a = k * 2.1f + 0.4f;
                        GlowShroom(o.X + (float)Math.Cos(a) * o.Radius * 0.75f, o.Y + (float)Math.Sin(a) * o.Radius * 0.75f, 0.42f, col);
                    }
                }
                Shapes.Lathe(_m, SceneryMat.Solid, Shapes.Place(G(o2.X, o2.Y, -0.05f)), new[] { new Vector2(o2.Radius * 1.05f, 0f), new Vector2(o2.Radius * 0.86f, 0.14f), new Vector2(o2.Radius * 0.8f, 0.46f) }, 14, (p, n) => Pal.WithA(Pal.Mul(H("#5A5560"), 0.7f + 0.7f * p.Y), 0f), new Vector4(0.03f, 0f, 1f, 0f));
                Shapes.Disc(_m, SceneryMat.Solid, Shapes.Place(G(o2.X, o2.Y, 0.41f)), o2.Radius * 0.8f, 14, (p, n) => Pal.WithA(H(p.Length() % 0.14f < 0.05f ? "#8D8290" : "#B8AAB0"), 0f));
                GlowShroom(o2.X + 0.32f, o2.Y - 0.2f, 0.3f, "#5FE0B8");
                Vector4 pine = new Vector4(0.42f, 0.72f, 1.5f, 1f);
                for (int tries = 0, n = 0; tries < 900 && n < 46; tries++)
                {
                    float x = _rnd.Range(-17f, 17f), z = _rnd.Range(9.8f, 30f);
                    if (!Clear(new Vector2(x, z), 0.8f) || (z < 12.5f && Math.Abs(x) < 6f)) continue;
                    Tree(x, z, "FarTree_Pine", TreeKind.Pine, _rnd.Range(0.62f, 1.05f), pine, true);
                    n++;
                }
                foreach (Vector3 q in new[] { new Vector3(-10.8f, 1.5f, 0.8f), new Vector3(11.2f, 0.5f, 0.85f), new Vector3(-11.5f, -3f, 0.8f) }) Tree(q.X, q.Y, "FarTree_Pine", TreeKind.Pine, q.Z, pine, true);
                Scatter(48, 9f, -8.5f, 9f, 0.3f, (q, front) =>
                {
                    float k = _rnd.Next();
                    if (k < 0.6f) GlowShroom(q.X, q.Y, front ? _rnd.Range(0.2f, 0.32f) : _rnd.Range(0.35f, 0.8f), k < 0.2f ? "#A48CF0" : k < 0.4f ? "#5FE0B8" : "#7FE4FF");
                    else
                    {
                        float sz = front ? _rnd.Range(0.25f, 0.42f) : _rnd.Range(0.35f, 0.8f);
                        ArenaKit.Boulder(_m, G(q.X, q.Y, -0.05f), new Vector3(sz, sz * 0.7f, sz * 0.9f), _seed++, H("#4E6878"), H("#6E9A9E"), 0.6f, _rnd.Range(0f, 360f));
                    }
                }, 0.9f);
                var grass = new MeshData("NightGrass");
                Tufts(grass, 170, H("#2F5F66"), H("#6FB3AE"), 0.12f, 0.17f, 0.2f, 0.45f);
                _s.Plants = grass;
                _s.Motes = TowerMotes.Of(0)[0];
            }

            /// <summary>Đặt độ phát sáng cho `count` đỉnh vừa thêm sau cùng.</summary>
            private void SetEmit(int count, float emit)
            {
                for (int i = Math.Max(0, _m.VertexCount - count); i < _m.VertexCount; i++) _m.Extra[i] = new Vector4(0.3f, emit, 0f, 0f);
            }

            /// <summary>Khóm cỏ: thấp trong bãi, cao hơn quanh mép (vật liệu cỏ, lay gió).</summary>
            private void Tufts(MeshData m, int count, Vector4 low, Vector4 tip, float in0, float in1, float out0, float out1, float w = 11f)
            {
                for (int i = 0; i < count * 2; i++)
                {
                    var q = new Vector2(_rnd.Range(-w, w), _rnd.Range(-9f, 9.4f));
                    float o = Out(_s.Region, _r, q.X, q.Y);
                    bool inside = o < 0.5f;
                    if (!Clear(q, 0.12f) || Trail(q.X, q.Y, 0.8f) > 0.4f || (inside && i % 3 != 0) || Y(q.X * 1.05f, q.Y * 1.05f) < -0.5f) continue;
                    int n = inside ? 4 : 7;
                    float spread = inside ? 0.1f : 0.2f;
                    for (int k = 0; k < n; k++)
                    {
                        float a = _rnd.Range(0f, 2f * Pi), h = inside ? _rnd.Range(in0, in1) : _rnd.Range(out0, Front(q.Y) ? Math.Min(out1, 0.32f) : out1);
                        FloraGen.Blade(m, SceneryMat.Grass, G(q.X + _rnd.Range(-spread, spread), q.Y + _rnd.Range(-spread, spread), -0.01f), new Vector3((float)Math.Cos(a), 0f, (float)Math.Sin(a)), h, inside ? 0.04f : 0.06f, 1f, low, tip);
                    }
                }
            }

            private void Lantern(float x, float z)
            {
                Vector4 wood = H("#6B4E3C");
                Plank(G(x, z, -0.1f), G(x, z, 1.25f), 0.045f, wood);
                Plank(G(x, z, 1.2f), G(x + 0.36f, z, 1.24f), 0.035f, wood, 5);
                Vector3 c = G(x + 0.32f, z, 0.98f);
                int from = _m.VertexCount;
                Shapes.Ico(_m, SceneryMat.Solid, Matrix4x4.CreateTranslation(c), new Vector3(0.13f, 0.17f, 0.13f), 1, null, Shapes.Flat(H("#FFC46B")), extra: new Vector4(0.3f, 1.6f, 0f, 0f));
                Shapes.Lathe(_m, SceneryMat.Solid, Shapes.Place(c + new Vector3(0f, 0.13f, 0f)), new[] { new Vector2(0.16f, 0f), new Vector2(0.03f, 0.1f) }, 8, Shapes.Flat(wood));
                Halo(c, 0.95f, "#FFB45C", 0.5f);
                Block(new Vector2(x, z), 0.3f);
            }

            // ------------------------------------------------------------------ 8. Hồ Băng

            /// <summary>Mặt hồ đóng băng nứt trắng, 3 ụ tuyết (chỗ chạy nhanh), thông phủ tuyết, cụm băng, người tuyết, đồi tuyết xa.</summary>
            public void Ice()
            {
                Vector4 ice = H("#8FBFE0"), deep = H("#5E9BCB"), snow = H("#E6EFF6"), shade = H("#B9CFE2"), crackC = H("#DDF0FB");
                _s.Ground = Ground(SceneryMat.Solid, (float x, float z, float y, float slope, out Vector4 c, out Vector2 uv, out Vector4 ex) =>
                {
                    float o = Out(_s.Region, _r, x, z), n = Fbm(x * 0.3f, z * 0.3f, 3, 81);
                    float bank = Smooth(0.1f, 1.1f, o + 1.1f * (Fbm(x * 0.6f, z * 0.6f, 2, 82) - 0.5f));
                    float bar = ArenaScenery.SandbarAt(_s.Region, _r, x, z, 0.08f, -0.14f);
                    float white = Math.Max(bank * Smooth(0.86f, 1.12f, Puddle(x, z)), bar);
                    Vector4 water = Pal.Lerp(deep, ice, 0.35f + 0.65f * Smooth(0.3f, 0.65f, n));
                    c = Pal.Lerp(water, Pal.Lerp(shade, snow, Smooth(0.25f, 0.6f, Fbm(x * 0.45f, z * 0.45f, 2, 83))), white);
                    c = Pal.WithA(c, 0f);
                    uv = default;
                    ex = new Vector4(Lerp(0.72f, 0.05f, white), 0f, 0f, 0.15f * white);
                }, fine: 0.3f);
                for (int i = 0; i < 17; i++)   // vết nứt trắng toả nhánh trên băng
                {
                    float a = _rnd.Range(0f, 2f * Pi), d = (float)Math.Sqrt(_rnd.Next()) * (_r - 0.3f);
                    var q = new Vector2((float)Math.Cos(a) * d, (float)Math.Sin(a) * d);
                    float yaw = _rnd.Range(0f, 2f * Pi), len = _rnd.Range(1.4f, 3.2f);
                    List<Vector3> main = Crack(q, yaw, len, 6, 0.012f, 0.5f);
                    Ribbon(_m, main, t => 0.055f * (1f - 0.8f * t), Vector3.UnitY, color: crackC);
                    Vector3 mid = main[2];
                    Ribbon(_m, Crack(new Vector2(mid.X, mid.Z), yaw + 1.1f, len * 0.5f, 4, 0.012f, 0.5f), t => 0.04f * (1f - 0.8f * t), Vector3.UnitY, color: crackC);
                }
                Vector4 rock = H("#7F94A8"), cap = H("#F2F7FB"), c0 = H("#2F86DC"), c1 = H("#BFEBFF"), needle = H("#3F7F86");
                foreach (ArenaObstacle o in _a.Obstacles)
                {
                    bool low = Front(o.Y);
                    float d = o.Radius * 2.15f;
                    ArenaKit.Boulder(_m, G(o.X, o.Y, -0.06f), new Vector3(d, low ? 0.52f : d * 0.8f, d * 0.95f), _seed++, rock, cap, 0.95f, o.X * 40f, 2);
                    if (!low) ArenaKit.CrystalCluster(_m, G(o.X + o.Radius * 0.35f, o.Y + 0.1f, 0.2f), 1.25f, 0.17f, 5, _seed++, c0, c1, 2.2f);
                }
                void Shard(float x, float z, float h, float r, int n)
                {
                    ArenaKit.CrystalCluster(_m, G(x, z), h, r, n, _seed++, c0, c1, 2.2f);
                    Block(new Vector2(x, z), r * 2.4f);
                }
                Shard(-2.7f, 10.4f, 3.1f, 0.5f, 9);
                Shard(-4.9f, 10.1f, 2.0f, 0.34f, 7);
                Shard(5.6f, 9.7f, 2.5f, 0.42f, 8);
                Shard(8.8f, 5.2f, 2.6f, 0.45f, 7);
                Shard(-9.2f, 3.6f, 2.0f, 0.36f, 6);
                Snowman(1.4f, 8.2f);
                var pines = new[] { new Vector3(-6.9f, 8.3f, 3.4f), new Vector3(8.3f, 8.2f, 3.6f), new Vector3(0.2f, 11.6f, 3.2f), new Vector3(-9.6f, 6.4f, 3.7f), new Vector3(3.1f, 12.4f, 3.6f), new Vector3(-5.6f, 13.2f, 3.8f), new Vector3(10.6f, 2.4f, 3.4f), new Vector3(-11f, 0.8f, 3.5f), new Vector3(7.2f, 12.8f, 3.6f) };
                for (int i = 0; i < pines.Length; i++)
                {
                    ArenaKit.SnowPine(_m, G(pines[i].X, pines[i].Y, -0.05f), pines[i].Z, 90 + i, needle, cap, 0.62f);
                    Block(new Vector2(pines[i].X, pines[i].Y), 1.1f);
                }
                for (int tries = 0, n = 0; tries < 600 && n < 26; tries++)
                {
                    float x = _rnd.Range(-17f, 17f), z = _rnd.Range(12.5f, 30f);
                    if (!Clear(new Vector2(x, z), 1f)) continue;
                    ArenaKit.SnowPine(_m, G(x, z, -0.05f), _rnd.Range(2.4f, 3.6f), _seed++, needle, cap, 0.7f);
                    Block(new Vector2(x, z), 1f);
                    n++;
                }
                Scatter(40, 9f, -8.5f, 9f, 0.35f, (q, front) =>
                {
                    float sz = front ? _rnd.Range(0.3f, 0.5f) : _rnd.Range(0.45f, 1f), k = _rnd.Next();
                    if (k < 0.3f) ArenaKit.CrystalCluster(_m, G(q.X, q.Y), front ? 0.4f : _rnd.Range(0.5f, 0.9f), 0.11f, 4, _seed++, c0, c1, 2f);
                    else if (k < 0.65f) ArenaKit.Boulder(_m, G(q.X, q.Y, -0.05f), new Vector3(sz, sz * 0.7f, sz * 0.9f), _seed++, rock, cap, 0.95f, _rnd.Range(0f, 360f));
                    else Shapes.Ico(_m, SceneryMat.Solid, Shapes.Place(G(q.X, q.Y, -0.04f), _rnd.Range(0f, 360f)), new Vector3(sz * 0.8f, sz * 0.32f, sz * 0.6f), 2, d => 0.92f + 0.16f * Noise3.Value(d * 2f + new Vector3(sz * 9f)), (p, m) => Pal.WithA(Pal.Lerp(shade, snow, Smooth(0f, 0.5f, m.Y)), 0f), true, -0.2f, new Vector4(0.05f, 0f, 0f, 0f));
                }, 0.9f);
                _s.Motes = new MoteLayer { Shape = MoteShape.Snow, Amount = 0.75f, SizeMin = 0.025f, SizeMax = 0.07f, Drift = new Vector3(0.3f, -0.75f, 0.1f), Sway = 0.5f, ColorA = "#FFFFFF", ColorB = "#F0F8FF", Flicker = 0f, Rate = 0.9f };
            }

            private void Snowman(float x, float z)
            {
                Vector4 snow = H("#EEF4F9"), shade = H("#BCD0E4"), black = H("#2B2B33"), red = H("#D8402F");
                PaintFn white = (p, n) => Pal.WithA(Pal.Lerp(shade, snow, Smooth(-0.6f, 0.3f, n.Y)), 0f);
                Shapes.Ico(_m, SceneryMat.Solid, Matrix4x4.CreateTranslation(G(x, z, 0.42f)), new Vector3(0.58f, 0.52f, 0.58f), 2, null, white);
                Shapes.Ico(_m, SceneryMat.Solid, Matrix4x4.CreateTranslation(G(x, z, 1.1f)), new Vector3(0.42f), 2, null, white);
                Shapes.Ico(_m, SceneryMat.Solid, Matrix4x4.CreateTranslation(G(x, z, 1.66f)), new Vector3(0.31f), 2, null, white);
                Shapes.Tube(_m, SceneryMat.Solid, new[] { G(x, z - 0.28f, 1.66f), G(x + 0.03f, z - 0.62f, 1.62f) }, new[] { 0.06f, 0.012f }, 6, Shapes.Flat(H("#F0892E")));
                foreach (float s in new[] { -1f, 1f })
                {
                    Shapes.Ico(_m, SceneryMat.Solid, Matrix4x4.CreateTranslation(G(x + s * 0.11f, z - 0.27f, 1.76f)), new Vector3(0.035f), 1, null, Shapes.Flat(black));
                    Plank(G(x + s * 0.36f, z, 1.2f), G(x + s * 0.95f, z - 0.05f, 1.55f), 0.03f, H("#5B4333"), 5);
                }
                Shapes.Lathe(_m, SceneryMat.Solid, Shapes.Place(G(x, z, 1.34f)), new[] { new Vector2(0.36f, 0f), new Vector2(0.37f, 0.08f), new Vector2(0.29f, 0.13f) }, 14, Shapes.Flat(red));
                Shapes.Lathe(_m, SceneryMat.Solid, Shapes.Place(G(x, z, 1.88f), 0f, 1f, 0f, 6f), new[] { new Vector2(0.4f, 0f), new Vector2(0.4f, 0.04f), new Vector2(0.25f, 0.05f), new Vector2(0.23f, 0.4f), new Vector2(0.002f, 0.41f) }, 14, (p, n) => Pal.WithA(p.Y > 0.05f && p.Y < 0.06f ? red : black, 0f));
                Block(new Vector2(x, z), 0.8f);
            }

            // ------------------------------------------------------------------ 9. Đỉnh Mây

            /// <summary>Bãi là đảo cỏ bay trên biển mây; đảo nhỏ quanh có anh đào, thông; cầu ván nối đảo; cối xay gió quay ở đảo sau.</summary>
            public void Sky()
            {
                Vector4 grass = H("#7FB650"), lush = H("#5E9A40"), sun = H("#A6CC63");
                _s.Ground = Ground(SceneryMat.Terrain, (float x, float z, float y, float slope, out Vector4 c, out Vector2 uv, out Vector4 ex) =>
                {
                    float n = Fbm(x * 0.23f, z * 0.23f, 3, 85), rim = Smooth(Apron - 0.2f, Apron + 0.7f, Out(_s.Region, _r, x, z));
                    c = Pal.Lerp(Pal.Lerp(lush, grass, n), sun, Calm(x, z) * 0.5f);
                    c.W = 0f;
                    uv = new Vector2(Math.Max(0.9f * Trail(x, z, 0.8f), rim * 0.15f), 0f);
                    ex = new Vector4(0f, 0f, 0.95f, Fbm(x * 0.8f + 5f, z * 0.8f, 2, 99));
                }, 10f, a => IslandEdge(_s.Region, _r, a));
                Skirt(_m, Vector3.Zero, a => IslandEdge(_s.Region, _r, a), 5.2f, 72, 201, Pal.Lerp(lush, grass, 0.5f));
                float yard = 0f;
                // đảo quanh: (x, y, z, bán kính)
                var isl = new[]
                {
                    new Vector4(-0.6f, -0.4f, 13.4f, 2.7f), new Vector4(-7.6f, 0.3f, 11.6f, 1.75f), new Vector4(6.6f, 0.5f, 11.8f, 2.0f), new Vector4(13.2f, -0.2f, 1.6f, 2.2f), new Vector4(-13f, -0.2f, 0.4f, 2.2f),
                    new Vector4(-5.6f, -0.8f, 19.5f, 2.2f), new Vector4(4.6f, -0.6f, 20.5f, 2.4f), new Vector4(-10.8f, -1.6f, 6.3f, 1.2f), new Vector4(11f, -1.4f, 7.3f, 1.3f),
                };
                for (int i = 0; i < isl.Length; i++)
                {
                    var at = new Vector3(isl[i].X, isl[i].Y, isl[i].Z);
                    float r = isl[i].W;
                    int sd = 210 + i;
                    Func<float, float> edge = a => r * (0.88f + 0.3f * Fbm((float)Math.Cos(a) * 1.5f + sd, (float)Math.Sin(a) * 1.5f, 2, sd));
                    IslandTop(at, edge, i % 2 == 0 ? grass : lush, sun);
                    Skirt(_m, at, edge, r * 1.05f + 0.6f, 30, sd, lush);
                    Block(new Vector2(at.X, at.Z), r);
                }
                void On(int i, float dx, float dz, string slot, TreeKind k, float sc, Vector4? tint) =>
                    _s.Items.Add(new SceneryItem { Kind = PropKind.Tree, Slot = slot, Seed = _seed++, Pos = new Vector3(isl[i].X + dx, isl[i].Y - 0.03f, isl[i].Z + dz), Scale = sc, Tree = k, Yaw = _rnd.Range(0f, 360f), Tint = tint });
                On(1, -0.2f, 0.2f, "Tree_Cherry", TreeKind.Cherry, 0.85f, null);
                On(2, 0.4f, 0.4f, "Tree_Cherry", TreeKind.Cherry, 0.95f, null);
                On(0, -1.5f, 0.6f, "Tree_Pine", TreeKind.Pine, 0.55f, null);
                On(5, 0f, 0f, "Tree_Cherry", TreeKind.Cherry, 0.8f, null);
                On(6, 0.7f, 0.3f, "Tree_Pine", TreeKind.Pine, 0.6f, null);
                On(3, 0.6f, 0.6f, "Tree_Cherry", TreeKind.Cherry, 0.85f, null);
                On(4, -0.6f, 0.6f, "Tree_Cherry", TreeKind.Cherry, 0.85f, null);
                float zb = IslandEdge(_s.Region, _r, Pi / 2f), a1 = (float)Math.Atan2(8.2f, -5.2f), a2 = (float)Math.Atan2(8.2f, 4.8f);
                Bridge(new Vector3(-0.4f, yard, zb - 0.25f), new Vector3(-0.55f, -0.4f, 13.4f - 2.35f), 1.0f, 0.18f, 301);
                Bridge(Rim(a1), new Vector3(-6.9f, 0.3f, 10.2f), 0.85f, 0.2f, 302);
                Bridge(Rim(a2), new Vector3(5.7f, 0.5f, 10.2f), 0.85f, 0.2f, 303);
                Bridge(Rim(0.08f), new Vector3(11.4f, -0.2f, 1.3f), 1f, 0.15f, 304);
                Bridge(Rim(Pi - 0.03f), new Vector3(-11.2f, -0.2f, 0.4f), 1f, 0.15f, 305);
                Bridge(new Vector3(-1.9f, -0.4f, 15.3f), new Vector3(-4.6f, -0.8f, 17.9f), 0.8f, 0.2f, 306);
                Bridge(new Vector3(1.1f, -0.4f, 15.2f), new Vector3(3.4f, -0.6f, 18.7f), 0.8f, 0.25f, 307);
                Vector3 Rim(float a) { float r = IslandEdge(_s.Region, _r, a) - 0.25f; return new Vector3((float)Math.Cos(a) * r, 0f, (float)Math.Sin(a) * r); }
                Windmill(new Vector3(isl[0].X + 0.5f, isl[0].Y, isl[0].Z + 0.5f), 2.6f);
                // vật cản: đá phủ cỏ, cụm cột đá thấp
                Vector4 stone = H("#A9A7A0"), moss = H("#7DB04E");
                BasaltRock(_a.Obstacles[0], 41, stone, moss);
                BasaltRock(_a.Obstacles[1], 42, stone, moss);
                ArenaObstacle p = _a.Obstacles[2];
                for (int k = 0; k < 6; k++)
                {
                    float a = k * 2.4f, d = k == 0 ? 0f : p.Radius * 0.62f;
                    Prism(p.X + (float)Math.Cos(a) * d, p.Y + (float)Math.Sin(a) * d, p.Radius * 0.36f, 0.54f - 0.06f * k, stone, moss);
                }
                Inside(16, q => Pebble(q, H("#B4B0A4"), 0.09f, 0.18f));
                var plants = new MeshData("SkyGrass");
                Tufts(plants, 150, H("#4F8A38"), H("#A9D46A"), 0.1f, 0.15f, 0.14f, 0.3f, 8f);
                Vector4[] petals = { H("#FFFFFF"), H("#FFD0E0"), H("#FFE48A") };
                for (int i = 0; i < 70; i++)   // hoa nhỏ rải trên cỏ
                {
                    float a = _rnd.Range(0f, 2f * Pi), d = (float)Math.Sqrt(_rnd.Next()) * (IslandEdge(_s.Region, _r, a) - 0.4f);
                    var q = new Vector2((float)Math.Cos(a) * d, (float)Math.Sin(a) * d);
                    if (!Clear(q, 0.1f) || Trail(q.X, q.Y, 0.8f) > 0.3f) continue;
                    ArenaKit.Spot(plants, G(q.X, q.Y, 0.07f), Vector3.UnitY, 0.05f, petals[i % 3], 0f);
                }
                _s.Plants = plants;
                Layer("CloudSea", Sheet("CloudSea", -46f, 46f, -22f, 62f, 4f, (x, z) => SkyFloor, (x, z) => Vector4.One), 1, L("#FFFFFF", 1.25f), L("#D9E9FA", 1.1f), L("#8FB8E4", 1.05f)).Scale = 0.1f;
                Vector4 cloud = H("#FFFFFF"), under = H("#B9D0EC");
                var puffs = new[]
                {
                    new Vector4(-3.6f, -3.4f, 9.4f, 1.5f), new Vector4(3.1f, -3.6f, 9.8f, 1.4f), new Vector4(-4.4f, -3.2f, 15.6f, 1.6f), new Vector4(3.6f, -2.9f, 16.2f, 1.5f), new Vector4(-0.6f, -3.3f, 20.5f, 1.8f), new Vector4(8.6f, -3.4f, 15.5f, 1.7f),
                    new Vector4(-9.8f, -3.5f, 16f, 1.7f), new Vector4(-2.6f, -4.4f, -9.4f, 1.6f), new Vector4(4.6f, -4.8f, -10.2f, 1.7f), new Vector4(9.6f, -3.8f, -4.5f, 1.5f), new Vector4(-9.8f, -3.9f, -4.8f, 1.6f), new Vector4(7.6f, -3.4f, 24f, 2f), new Vector4(-8.5f, -3.4f, 25f, 2f),
                };
                foreach (Vector4 puff in puffs)   // cụm mây bông trôi thấp giữa các đảo
                {
                    float x = puff.X, y = puff.Y - 0.9f, z = puff.Z, k = puff.W;
                    for (int j = 0; j < 6; j++)
                    {
                        float rr = k * (j == 0 ? 1f : _rnd.Range(0.45f, 0.8f));
                        Shapes.Ico(_m, SceneryMat.Solid, Matrix4x4.CreateTranslation(new Vector3(x + (j == 0 ? 0f : _rnd.Range(-1.7f, 1.7f) * k), y + rr * 0.1f, z + (j == 0 ? 0f : _rnd.Range(-0.7f, 0.7f) * k))), new Vector3(rr * 1.15f, rr * 0.7f, rr), 1 + (j < 3 ? 1 : 0), null,
                                   (q, n) => Pal.WithA(Pal.Lerp(under, cloud, Smooth(-0.35f, 0.45f, n.Y)), 0f), true, -2f, new Vector4(0.6f, 4.2f, 0f, 0f));
                    }
                }
                _s.Motes = TowerMotes.Of(2)[0];
            }

            private void IslandTop(Vector3 at, Func<float, float> edge, Vector4 a, Vector4 b)
            {
                const int sides = 30;
                var part = new MeshData();
                Vector4 Col(float x, float z) => Pal.WithA(Pal.Lerp(a, b, Fbm(x * 0.8f, z * 0.8f, 2, 87)), 0f);
                int c = part.AddVertex(at + new Vector3(0f, 0.1f, 0f), Vector3.UnitY, Col(at.X, at.Z), default, new Vector4(0.03f, 0f, 0f, 0f));
                foreach (float k in new[] { 0.55f, 1f })
                    for (int i = 0; i < sides; i++)
                    {
                        float t = i * 2f * Pi / sides, r = edge(t) * k;
                        var p = at + new Vector3((float)Math.Cos(t) * r, k < 1f ? 0.08f : 0f, (float)Math.Sin(t) * r);
                        part.AddVertex(p, Vector3.UnitY, Col(p.X, p.Z), default, new Vector4(0.03f, 0f, 0f, 0f));
                    }
                for (int i = 0; i < sides; i++)
                {
                    int j = (i + 1) % sides;
                    part.AddTri(SceneryMat.Solid, c, 1 + j, 1 + i);
                    part.AddQuad(SceneryMat.Solid, 1 + i, 1 + j, 1 + sides + j, 1 + sides + i);
                }
                part.RecalculateNormals(false);
                _m.Append(part);
            }

            /// <summary>Thân đảo bay: mép cỏ rủ, dưới là đất rồi đá thót dần thành chóp lởm chởm.</summary>
            private static void Skirt(MeshData m, Vector3 at, Func<float, float> edge, float depth, int sides, int seed, Vector4 grass)
            {
                Vector4 soil = H("#9C6B42"), rock = H("#8B7A70"), tip = H("#665A5E");
                float[] down = { 0f, 0.05f, 0.16f, 0.4f, 0.7f, 1f }, keep = { 0.97f, 1.012f, 0.97f, 0.78f, 0.46f, 0.08f };
                var part = new MeshData();
                for (int i = 0; i < down.Length; i++)
                for (int k = 0; k < sides; k++)
                {
                    float a = k * 2f * Pi / sides, n = Rand(k, i, seed) - 0.5f, r = edge(a) * keep[i] * (1f + (i > 1 ? 0.16f * n : 0f));
                    float y = i == 0 ? -0.015f : i == 1 ? -(0.16f + 0.22f * Rand(k, 7, seed)) : -depth * down[i] * (1f + (i > 1 ? 0.25f * n : 0f));
                    Vector4 c = i < 2 ? Pal.Mul(grass, i == 0 ? 1f : 0.75f) : i == 2 ? soil : i == 3 ? Pal.Lerp(soil, rock, 0.6f) : i == 4 ? rock : tip;
                    part.AddVertex(at + new Vector3((float)Math.Cos(a) * r, y, (float)Math.Sin(a) * r), Vector3.UnitY, Pal.WithA(Pal.Mul(c, 0.9f + 0.25f * n), 0f), default, i < 2 ? new Vector4(0.03f, 0f, 0f, 0f) : StoneEx);
                }
                for (int i = 0; i + 1 < down.Length; i++)
                for (int k = 0; k < sides; k++)
                {
                    int k1 = (k + 1) % sides, a = i * sides;
                    part.AddQuad(SceneryMat.Solid, a + k, a + k1, a + sides + k1, a + sides + k);
                }
                part.RecalculateNormals(false);
                m.Append(part);
            }

            /// <summary>Cầu ván treo giữa 2 điểm (võng `sag`): ván, 2 dây tay vịn, cọc 2 đầu.</summary>
            private void Bridge(Vector3 a, Vector3 b, float w, float sag, int seed)
            {
                Vector4 wood = H("#B07B45"), post = H("#7A5330"), rope = H("#D8BE8E");
                Vector3 d = b - a, flat = Vector3.Normalize(new Vector3(d.X, 0f, d.Z)), side = new Vector3(-flat.Z, 0f, flat.X);
                float len = d.Length(), yaw = (float)Math.Atan2(flat.X, flat.Z) * 180f / Pi;
                int n = Math.Max(2, (int)(len / 0.3f));
                Vector3 At(float t) => Vector3.Lerp(a, b, t) - new Vector3(0f, sag * 4f * t * (1f - t), 0f);
                for (int i = 0; i < n; i++)
                    Shapes.RoundedBox(_m, SceneryMat.Solid, Shapes.Place(At((i + 0.5f) / n), yaw + (Rand(seed, i, 88) - 0.5f) * 6f), new Vector3(w * (0.95f + 0.1f * Rand(seed, i, 89)), 0.06f, 0.24f), Shapes.Flat(Pal.Mul(wood, 0.82f + 0.36f * Rand(seed, i, 90))), 0.012f, new Vector4(0.05f, 0f, 0f, 0f));
                foreach (float s in new[] { -1f, 1f })
                {
                    Vector3 o = side * (s * w * 0.5f);
                    var line = new List<Vector3>();
                    var rad = new List<float>();
                    for (int i = 0; i <= 8; i++) { line.Add(At(i / 8f) + o + new Vector3(0f, 0.52f, 0f)); rad.Add(0.022f); }
                    Shapes.Tube(_m, SceneryMat.Solid, line, rad, 4, Shapes.Flat(rope));
                    foreach (Vector3 e in new[] { a, b }) Plank(e + o - new Vector3(0f, 0.25f, 0f), e + o + new Vector3(0f, 0.66f, 0f), 0.055f, post);
                }
            }

            /// <summary>Cối xay gió: tháp trắng mái đỏ, 4 cánh quay (phần quay tách riêng).</summary>
            private void Windmill(Vector3 at, float h)
            {
                Vector4 wall = H("#F2E9D8"), roof = H("#D2603E"), wood = H("#8A6038"), sail = H("#FFF7E6");
                Shapes.Lathe(_m, SceneryMat.Solid, Shapes.Place(at), new[] { new Vector2(0.72f, -0.1f), new Vector2(0.62f, h * 0.35f), new Vector2(0.48f, h * 0.8f) }, 14, (p, n) => Pal.WithA(Pal.Mul(wall, 0.82f + 0.2f * Clamp01(p.Y / h)), 0f), new Vector4(0.05f, 0f, 0f, 0.3f));
                Shapes.Lathe(_m, SceneryMat.Solid, Shapes.Place(at + new Vector3(0f, h * 0.8f, 0f)), new[] { new Vector2(0.62f, 0f), new Vector2(0.4f, 0.3f), new Vector2(0.01f, 0.7f) }, 14, Shapes.Flat(roof), new Vector4(0.1f, 0f, 0f, 0f));
                Shapes.RoundedBox(_m, SceneryMat.Solid, Shapes.Place(at + new Vector3(0f, 0.4f, -0.66f)), new Vector3(0.42f, 0.8f, 0.1f), Shapes.Flat(wood), 0.03f);
                var blades = new MeshData("Sails");
                for (int k = 0; k < 4; k++)
                {
                    Matrix4x4 rot = Matrix4x4.CreateRotationZ(k * Pi / 2f + 0.4f);
                    Shapes.RoundedBox(blades, SceneryMat.Solid, Matrix4x4.CreateTranslation(0f, 0.85f, 0f) * rot, new Vector3(0.07f, 1.7f, 0.06f), Shapes.Flat(wood), 0.01f);
                    Shapes.RoundedBox(blades, SceneryMat.Solid, Matrix4x4.CreateTranslation(0.2f, 1.02f, 0.01f) * rot, new Vector3(0.36f, 1.25f, 0.03f), Shapes.Flat(sail), 0.01f);
                }
                Shapes.Ico(blades, SceneryMat.Solid, Matrix4x4.Identity, new Vector3(0.13f), 1, null, Shapes.Flat(wood));
                _s.Spins.Add(new ArenaSpin { Mesh = blades, At = at + new Vector3(0f, h * 0.86f, -0.72f), Yaw = 0f, Speed = 28f });
            }

            // ------------------------------------------------------------------ 10. Cổng Sao

            /// <summary>Sân đá cổ giữa trời sao: cổng tròn xoáy sáng trên bệ 3 bậc, cột gãy hai bên, chòm sao nối nét, cây tím, sau lưng là biển sao.</summary>
            public void Stars()
            {
                Vector4 pave = H("#8C7BC6"), tile = H("#7565B0"), dark = H("#463A80"), stone = H("#A79CD0"), cover = H("#DCD2F6"), trail = H("#B3A4DC");
                _s.Ground = Ground(SceneryMat.Solid, (float x, float z, float y, float slope, out Vector4 c, out Vector2 uv, out Vector4 ex) =>
                {
                    float n = Fbm(x * 0.35f, z * 0.35f, 3, 91);
                    float cell = Rand((int)Math.Floor(x / 1.5f + 40f), (int)Math.Floor(z / 1.5f + 40f), 92);   // phiến lát đậm nhạt
                    c = Pal.Lerp(Pal.Lerp(dark, tile, 0.35f + 0.5f * n), Pal.Lerp(tile, pave, 0.45f + 0.55f * cell), Calm(x, z));
                    c = Pal.Lerp(c, trail, 0.42f * Trail(x, z, 0.8f) * Smooth(15f, 9f, Math.Abs(x)));
                    c = Pal.Lerp(c, H("#2A2160"), Smooth(-0.5f, -3f, y));
                    c = Pal.WithA(Pal.Mul(c, 0.9f + 0.2f * Fbm(x * 1.6f, z * 1.6f, 2, 93)), 0f);
                    uv = default;
                    ex = new Vector4(0.1f, 0f, 0f, 0.6f);
                });
                for (float g = -9f; g <= 9f; g += 1.5f)   // mạch lát, đứt đoạn như sân cũ
                    for (float t = -9f; t < 9f; t += 1.5f)
                    {
                        if (Rand((int)(g * 2f), (int)(t * 2f), 94) < 0.7f && Out(_s.Region, _r, g, t) < 1.6f) Ribbon(_m, new[] { G(g, t, 0.012f), G(g, t + 1.5f, 0.012f) }, k => 0.05f, Vector3.UnitY, color: Pal.Mul(tile, 0.72f));
                        if (Rand((int)(t * 2f), (int)(g * 2f), 95) < 0.7f && Out(_s.Region, _r, t, g) < 1.6f) Ribbon(_m, new[] { G(t, g, 0.012f), G(t + 1.5f, g, 0.012f) }, k => 0.05f, Vector3.UnitY, color: Pal.Mul(tile, 0.72f));
                    }
                Gate(new Vector3(-0.3f, 0f, 10.3f), stone, cover);
                // cột hai bên
                var cols = new[] { new Vector3(-4.6f, 8.3f, 2.6f), new Vector3(-6.8f, 7.4f, 1.3f), new Vector3(4.3f, 8.5f, 2.9f), new Vector3(6.6f, 7.6f, 1.7f), new Vector3(-8.9f, 5.2f, 2.2f), new Vector3(8.8f, 5f, 2.5f), new Vector3(-7.2f, 10.2f, 3.1f), new Vector3(3.4f, 12.4f, 2.2f) };
                for (int i = 0; i < cols.Length; i++)
                {
                    ArenaKit.Column(_m, G(cols[i].X, cols[i].Y, -0.05f), cols[i].Z, 0.34f, 400 + i, stone, cover, 0.6f, i % 3 != 0, i * 37f);
                    Block(new Vector2(cols[i].X, cols[i].Y), 0.7f);
                }
                BasaltRock(_a.Obstacles[0], 51, stone, cover);
                BasaltRock(_a.Obstacles[1], 52, stone, cover);
                ArenaObstacle p = _a.Obstacles[2];
                ArenaKit.Column(_m, G(p.X, p.Y, -0.05f), 0.42f, p.Radius * 0.56f, 409, stone, cover, 0.7f, true, 12f);
                Vector4 tint = new Vector4(0.95f, 0.72f, 1.7f, 1f);
                Tree(-5.0f, 12.0f, "Tree_Cherry", TreeKind.Cherry, 1.0f, tint);
                Tree(6.4f, 10.4f, "Tree_Cherry", TreeKind.Cherry, 1.1f, tint);
                Tree(-10.7f, 2.2f, "Tree_Cherry", TreeKind.Cherry, 1f, tint);
                Tree(10.9f, 1.2f, "Tree_Cherry", TreeKind.Cherry, 1f, tint);
                Vector4 vio0 = H("#5A4BC8"), vio1 = H("#C7C0FF"), cy0 = H("#2F7FD0"), cy1 = H("#B4F1FF"), pk0 = H("#B646B4"), pk1 = H("#FFC2F2");
                Scatter(46, 9f, -8.5f, 12.3f, 0.32f, (q, front) =>
                {
                    float k = _rnd.Next(), sz = front ? _rnd.Range(0.3f, 0.48f) : _rnd.Range(0.4f, 0.95f);
                    if (k < 0.5f) ArenaKit.CrystalCluster(_m, G(q.X, q.Y), front ? 0.4f : _rnd.Range(0.5f, 1.1f), front ? 0.09f : 0.14f, 4, _seed++, k < 0.17f ? cy0 : k < 0.33f ? pk0 : vio0, k < 0.17f ? cy1 : k < 0.33f ? pk1 : vio1, 0.6f);
                    else ArenaKit.Boulder(_m, G(q.X, q.Y, -0.05f), new Vector3(sz, sz * 0.7f, sz * 0.9f), _seed++, stone, cover, 0.5f, _rnd.Range(0f, 360f));
                }, 0.9f);
                // chòm sao nối nét, lơ lửng ngay trên mặt sân hai bên + trên biển sao phía sau
                Constellation(new[] { new Vector3(-8.2f, 0.5f, 6.9f), new Vector3(-6.9f, 0.7f, 6.2f), new Vector3(-5.9f, 1.0f, 7.0f), new Vector3(-4.9f, 0.7f, 6.7f) });
                Constellation(new[] { new Vector3(4.7f, 0.8f, 6.9f), new Vector3(5.8f, 1.1f, 6.4f), new Vector3(7.1f, 0.7f, 6.6f), new Vector3(8.0f, 1.2f, 7.5f), new Vector3(7.0f, 1.6f, 8.6f) });
                Constellation(new[] { new Vector3(-7f, -1.5f, 17f), new Vector3(-4.6f, -0.7f, 18.2f), new Vector3(-3.2f, -1.6f, 16.9f), new Vector3(-0.9f, -0.9f, 18.4f), new Vector3(1.4f, -1.7f, 17.2f) });
                Constellation(new[] { new Vector3(4f, -1.2f, 17.5f), new Vector3(5.7f, -0.5f, 19f), new Vector3(7.6f, -1.3f, 18f), new Vector3(9.4f, -0.4f, 19.6f) });
                for (int i = 0; i < 60; i++) Halo(new Vector3(_rnd.Range(-15f, 15f), _rnd.Range(-6f, -1.5f), _rnd.Range(15.5f, 34f)), _rnd.Range(0.14f, 0.42f), i % 3 == 0 ? "#FFE6B8" : i % 3 == 1 ? "#BFE2FF" : "#F2D2FF", 1.6f, 3);
                Layer("StarSea", Sheet("StarSea", -44f, 44f, 12f, 60f, 4f, (x, z) => -7.6f, (x, z) => Vector4.One), 1, L("#A66BE0", 0.85f), L("#4B3AA8", 0.75f), L("#1B1650", 0.7f)).Scale = 0.075f;
                _s.Motes = TowerMotes.Of(3)[0];
            }

            /// <summary>Cổng sao: bệ tròn 3 bậc, vòng đá ngả ra sau về phía người xem, màng xoáy sáng ở giữa, đèn quanh vòng.</summary>
            private void Gate(Vector3 at, Vector4 stone, Vector4 cover)
            {
                float[] rs = { 3.3f, 2.75f, 2.2f };
                PaintFn side = (p, n) => Pal.WithA(Pal.Mul(stone, 0.72f + 0.25f * Noise3.Value(p * 2f)), 0f), top = (p, n) => Pal.WithA(Pal.Mul(cover, 0.8f + 0.2f * Noise3.Value(p * 2f)), 0f);
                for (int i = 0; i < 3; i++) ArenaKit.Prism(_m, Shapes.Place(at + new Vector3(0f, i * 0.26f - 0.02f, 0f)), 20, rs[i], rs[i], 0.27f, 0f, side, top, StoneEx, 0.4f);
                const float tilt = 32f, R = 1.75f;
                Matrix4x4 xf = Matrix4x4.CreateRotationX(tilt * Pi / 180f) * Matrix4x4.CreateTranslation(at + new Vector3(0f, 0.72f + R * 0.9f, 0f));   // mặt vòng quay về −Z, ngả ngửa
                const int seg = 40;
                var part = new MeshData();
                float[] pr = { R, R, R + 0.46f, R + 0.46f }, pz = { -0.24f, 0.24f, 0.24f, -0.24f };
                for (int q = 0; q < 4; q++)
                for (int k = 0; k <= seg; k++)
                {
                    float a = k * 2f * Pi / seg, block = 1f + 0.05f * (Rand(k / 4, 3, 96) - 0.5f);
                    for (int e = 0; e < 2; e++)
                    {
                        int j = (q + e) % 4;
                        Vector4 c = Pal.Mul(q == 3 ? cover : stone, (k % 4 == 0 ? 0.6f : 0.95f) * block);
                        part.AddVertex(new Vector3((float)Math.Cos(a) * pr[j] * block, (float)Math.Sin(a) * pr[j] * block, pz[j]), Vector3.UnitY, Pal.WithA(c, 0f), default, StoneEx);
                    }
                }
                for (int q = 0; q < 4; q++)
                for (int k = 0; k < seg; k++)
                {
                    int b = q * (seg + 1) * 2 + k * 2;
                    part.AddQuad(SceneryMat.Solid, b, b + 1, b + 3, b + 2);
                }
                part.RecalculateNormals(false);
                _m.Append(part, xf);
                for (int k = 0; k < 12; k++)   // đèn quanh vòng
                {
                    float a = k * 2f * Pi / 12f + 0.26f;
                    Vector3 p = Vector3.Transform(new Vector3((float)Math.Cos(a) * (R + 0.23f), (float)Math.Sin(a) * (R + 0.23f), -0.27f), xf);
                    Shapes.Ico(_m, SceneryMat.Solid, Matrix4x4.CreateTranslation(p), new Vector3(0.085f), 1, null, Shapes.Flat(H("#D8F6FF")), extra: new Vector4(0.4f, 1.6f, 0f, 0f));
                }
                var disc = new MeshData("Portal");
                const int sides = 40, rings = 5;
                for (int i = 0; i <= rings; i++)
                for (int k = 0; k <= sides; k++)
                {
                    float a = k * 2f * Pi / sides, r = i / (float)rings, x = (float)Math.Cos(a) * r, y = (float)Math.Sin(a) * r;
                    disc.AddVertex(Vector3.Transform(new Vector3(x * R, y * R, 0f), xf), -Vector3.UnitZ, Vector4.One, new Vector2(0.5f + x * 0.5f, 0.5f + y * 0.5f));
                }
                for (int i = 0; i < rings; i++)
                for (int k = 0; k < sides; k++)
                {
                    int a = i * (sides + 1) + k;
                    disc.AddQuad(SceneryMat.Glow, a, a + sides + 1, a + sides + 2, a + 1);
                }
                Layer("Portal", disc, 2, L("#BFF4FF", 1.5f), L("#5FA8FF", 1.1f), L("#5A3CC8", 0.7f));
                Halo(at + new Vector3(0f, 2.4f, -0.6f), 3.6f, "#7FB4FF", 0.28f);
                Halo(at + new Vector3(0f, 2.4f, 0.2f), 3.4f, "#B98CFF", 0.3f, 6);
                Block(new Vector2(at.X, at.Z), 3.4f);
            }

            private void Constellation(Vector3[] at)
            {
                var toCam = Vector3.Normalize(new Vector3(0f, 0.7f, -0.72f));
                for (int i = 0; i < at.Length; i++)
                {
                    Halo(at[i], 0.4f, "#EAF4FF", 2.2f, 3);
                    if (i + 1 == at.Length) continue;
                    int from = _m.VertexCount;
                    Ribbon(_m, new[] { at[i], at[i + 1] }, t => 0.035f, toCam, color: H("#DCE8FF"));
                    SetEmit(_m.VertexCount - from, 1.2f);
                }
            }
        }
    }
}
