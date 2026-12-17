using System;
using System.Collections.Generic;
using System.Numerics;
using Noise3 = PawAI.Pet.Noise;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    /// <summary>
    /// Điểm đào kho báu mỗi ngày (17/12, Dat: "làm đẹp hơn chỗ đào kho báu, hiện hơi xấu và không thật"), C# thuần:
    /// bản cũ = 2 quả cầu nâu + dấu X đỏ + 4 bi vàng xoay vòng. Bản mới như đất vừa bị xới thật:
    ///  * <see cref="Mound"/>: mảng đất loang mép không đều bám theo dốc vườn, ụ thấp lệch tâm, giữa ẩm sẫm, mép khô nhạt lẫn màu cỏ úa,
    ///    vụn đất lấm tấm; cục đất vỡ góc cạnh văng quanh, vài viên sỏi, 1–2 rễ cây bị bới trồi lên;
    ///  * <see cref="Chest"/> + <see cref="ChestLid"/>: rương gỗ sồi cũ (ván, đai sắt, góc đồng) — nằm vùi, chỉ ló 1 góc đồng
    ///    (đồng lóe sáng thỉnh thoảng là dấu "có gì dưới này"), lúc đào thì trồi lên, mở nắp;
    ///  * <see cref="Hole"/>: hố sau khi đào (lòng tối, viền đất tơi gồ lên) — mặt đất vườn không khoét được nên hố "lõm" bằng viền nổi + màu tối;
    ///  * <see cref="Clod"/>: cục đất văng ra lúc bé bới.
    /// Gốc mọi lưới ở tâm điểm đào trên mặt đất; `ground(x, z)` = độ cao mặt đất tại điểm lệch (x, z) so với độ cao tâm.
    /// </summary>
    public static class DigSpotGen
    {
        public static readonly Vector4 SoilWet = Pal.Hex("#4A3222"), SoilMid = Pal.Hex("#6B4A31"), SoilDry = Pal.Hex("#8C6B4C"),
                                       SoilGrassy = Pal.Hex("#6F6A3C"), HoleDark = Pal.Hex("#2A1C12"),
                                       Pebble = Pal.Hex("#9A958A"), RootCol = Pal.Hex("#6E5137"),
                                       Oak = Pal.Hex("#80583A"), OakDark = Pal.Hex("#4C331F"), Iron = Pal.Hex("#3D3936"), Brass = Pal.Hex("#C9A24C");

        /// <summary>Bán kính mảng đất xới (m).</summary>
        public const float Radius = 0.62f;

        /// <summary>Rương: rộng (X), cao thân (Y), sâu (Z); nắp cao LidH.</summary>
        public const float ChestW = 0.4f, ChestH = 0.2f, ChestD = 0.28f, LidH = 0.1f;

        /// <summary>Đất xới chưa đào: mảng đất + ụ + cục đất + sỏi + rễ.</summary>
        public static MeshData Mound(int seed, Func<float, float, float> ground)
        {
            var m = new MeshData("DigMound" + seed);
            var off = Off(seed);
            Func<float, float, float, float> height = MoundShape(seed);
            PaintFn soil = (p, n) =>
            {
                float rho = new Vector2(p.X, p.Z).Length() / Radius;
                float k = Noise3.Fbm(p * 9f + off, 3);
                Vector4 c = Pal.Lerp(SoilWet, SoilMid, Smooth(0.15f, 0.75f, rho) * 0.8f + (k - 0.5f) * 0.6f);
                c = Pal.Lerp(c, SoilDry, Smooth(0.55f, 0.95f, rho) * 0.7f);
                c = Pal.Lerp(c, SoilGrassy, Smooth(0.8f, 1f, rho) * 0.55f * (0.6f + k));   // mép lẫn cỏ úa
                if (Noise3.Value(p * 38f + off) > 0.8f) c = Pal.Mul(c, 0.72f);   // vụn đất sẫm lấm tấm
                else if (n.Y > 0.9f && Noise3.Value(p * 21f + off + new Vector3(2f)) > 0.78f) c = Pal.Lerp(c, SoilDry, 0.45f);   // mảng đất khô se mặt
                return Pal.WithA(c, 0f);
            };
            Patch(m, seed, ground, height, soil, Radius, 0.006f);
            // cục đất bới văng ra: nhiều ở mép, ít trên ụ
            int clods = 15 + (int)(Rand(seed, 5, 37) * 7f);
            for (int i = 0; i < clods; i++)
            {
                float a = Rand(seed, 100 + i, 41) * 2f * Pi;
                float rho = i < 5 ? 0.15f + 0.45f * Rand(seed, 200 + i, 43) : 0.7f + 0.5f * Rand(seed, 200 + i, 43);
                float x = (float)Math.Cos(a) * rho * Radius, z = (float)Math.Sin(a) * rho * Radius;
                float r = (0.014f + 0.026f * (float)Math.Pow(Rand(seed, 300 + i, 47), 1.6)) * (rho < 0.7f ? 1.25f : 1f);
                float y = ground(x, z) + (rho < 1f ? height(x, z, rho) : 0f) + r * 0.35f;
                AddClod(m, seed * 31 + i, new Vector3(x, y, z), r, Rand(seed, 400 + i, 53) * 360f);
            }
            // sỏi lẫn trong đất
            int pebbles = 3 + (int)(Rand(seed, 6, 59) * 3f);
            for (int i = 0; i < pebbles; i++)
            {
                float a = Rand(seed, 500 + i, 61) * 2f * Pi, rho = 0.3f + 0.85f * Rand(seed, 600 + i, 67);
                float x = (float)Math.Cos(a) * rho * Radius, z = (float)Math.Sin(a) * rho * Radius;
                float r = 0.014f + 0.016f * Rand(seed, 700 + i, 71);
                float y = ground(x, z) + (rho < 1f ? height(x, z, rho) : 0f) + r * 0.2f;
                Vector4 pc = Pal.Lerp(Pal.Mul(Pebble, 0.85f), Pal.Mul(Pebble, 1.12f), Rand(seed, 800 + i, 73));
                Shapes.Ico(m, SceneryMat.Solid, Shapes.Place(new Vector3(x, y, z), Rand(seed, 900 + i, 79) * 360f), new Vector3(r, r * 0.6f, r * 0.8f), 1,
                           d => 1f + 0.1f * (Noise3.Value(d * 3f + off) - 0.5f), Shapes.Flat(Pal.WithA(pc, 0f)), smooth: true, flattenBottom: -0.3f,
                           extra: new Vector4(0.25f, 0f, 0f, 1f));
            }
            // rễ cây bị bới trồi lên khỏi đất (cung cong chui lên rồi cắm xuống)
            int roots = 1 + (int)(Rand(seed, 7, 83) * 2f);
            for (int i = 0; i < roots; i++)
            {
                float a = Rand(seed, 1000 + i, 89) * 2f * Pi;
                var dir = new Vector2((float)Math.Cos(a), (float)Math.Sin(a));
                var side = new Vector2(-dir.Y, dir.X);
                float r0 = 0.45f * Radius + 0.25f * Radius * Rand(seed, 1100 + i, 97), len = 0.22f + 0.12f * Rand(seed, 1200 + i, 101);
                var path = new List<Vector3>();
                var radii = new List<float>();
                for (int s = 0; s <= 6; s++)
                {
                    float u = s / 6f;
                    Vector2 q = dir * (r0 + len * u) + side * (0.05f * (float)Math.Sin(u * 5f + a));
                    float rho = q.Length() / Radius;
                    float baseY = ground(q.X, q.Y) + (rho < 1f ? height(q.X, q.Y, rho) : 0f);
                    path.Add(new Vector3(q.X, baseY - 0.012f + 0.035f * (float)Math.Sin(u * Pi), q.Y));
                    radii.Add(0.011f * (1f - 0.5f * u) + 0.003f);
                }
                Shapes.Tube(m, SceneryMat.Solid, path, radii, 5, (p, n) => Pal.WithA(Pal.Lerp(RootCol, Pal.Mul(RootCol, 1.25f), Noise3.Value(p * 40f + off)), 0f),
                            capStart: false, capEnd: true, extra: new Vector4(0.1f, 0f, 1f, 0f));
            }
            return m;
        }

        /// <summary>Hố sau khi đào: lòng tối sâu dần vào giữa, viền đất tơi gồ quanh miệng hố, đất hất ra mép.</summary>
        public static MeshData Hole(int seed, Func<float, float, float> ground)
        {
            var m = new MeshData("DigHole" + seed);
            var off = Off(seed) + new Vector3(3f);
            Func<float, float, float, float> height = (x, z, rho) =>
            {
                float rim = (float)Math.Exp(-Math.Pow((rho - 0.58f) / 0.17f, 2)) * 0.075f;
                float lump = 0.7f + 0.6f * Noise3.Fbm(new Vector3(x * 7f, 2f, z * 7f) + off, 3);
                return rim * lump + 0.004f;
            };
            PaintFn paint = (p, n) =>
            {
                float rho = new Vector2(p.X, p.Z).Length() / Radius;
                float k = Noise3.Fbm(p * 10f + off, 3);
                Vector4 c = Pal.Lerp(HoleDark, SoilWet, Smooth(0.18f, 0.5f, rho) + (k - 0.5f) * 0.3f);
                c = Pal.Lerp(c, SoilMid, Smooth(0.5f, 0.75f, rho));
                c = Pal.Lerp(c, SoilDry, Smooth(0.8f, 1f, rho) * 0.6f);
                if (Noise3.Value(p * 34f + off) > 0.82f) c = Pal.Mul(c, 0.75f);
                return Pal.WithA(c, 0f);
            };
            Patch(m, seed + 7, ground, height, paint, Radius * 1.05f, 0.008f);
            int clods = 6 + (int)(Rand(seed, 9, 103) * 4f);
            for (int i = 0; i < clods; i++)
            {
                float a = Rand(seed, 1300 + i, 107) * 2f * Pi, rho = 0.5f + 0.35f * Rand(seed, 1400 + i, 109);
                float x = (float)Math.Cos(a) * rho * Radius, z = (float)Math.Sin(a) * rho * Radius;
                float r = 0.02f + 0.03f * Rand(seed, 1500 + i, 113);
                AddClod(m, seed * 17 + i, new Vector3(x, ground(x, z) + height(x, z, rho) + r * 0.35f, z), r, Rand(seed, 1600 + i, 127) * 360f);
            }
            return m;
        }

        /// <summary>1 cục đất vỡ góc cạnh (gốc ở tâm), để văng ra lúc bới.</summary>
        public static MeshData Clod(int seed, float size = 0.04f)
        {
            var m = new MeshData("Clod" + seed);
            AddClod(m, seed, Vector3.Zero, size, 0f);
            return m;
        }

        /// <summary>Thân rương gỗ sồi cũ: gốc ở giữa đáy; ván ngang có khe sẫm, 2 đai sắt, 4 góc trên bọc đồng.</summary>
        public static MeshData Chest(int seed)
        {
            var m = new MeshData("Chest" + seed);
            var off = Off(seed);
            PaintFn planks = (p, n) =>
            {
                float band = (p.Y + 0.5f * ChestH) / (ChestH / 3f);   // 3 tấm ván ngang
                float gap = Smooth(0.07f, 0.0f, Math.Abs(band - (float)Math.Round(band)));
                float grain = Noise3.Fbm(new Vector3(p.X * 5f, p.Y * 60f, p.Z * 5f) + off, 3);
                Vector4 c = Pal.Lerp(Pal.Mul(Oak, 0.82f), Pal.Mul(Oak, 1.1f), grain);
                c = Pal.Lerp(c, OakDark, gap * 0.85f);
                c = Pal.Lerp(c, Pal.Mul(SoilWet, 1.1f), Smooth(-0.02f, -0.1f, p.Y) * 0.5f);   // đáy dính đất
                return Pal.WithA(c, 0f);
            };
            Shapes.RoundedBox(m, SceneryMat.Solid, Shapes.Place(new Vector3(0f, ChestH * 0.5f, 0f)), new Vector3(ChestW, ChestH, ChestD), planks, 0.02f,
                              new Vector4(0.12f, 0f, 0f, 0.4f));
            foreach (float x in new[] { -0.12f, 0.12f })   // đai sắt
                Shapes.RoundedBox(m, SceneryMat.Solid, Shapes.Place(new Vector3(x, ChestH * 0.5f, 0f)), new Vector3(0.035f, ChestH + 0.008f, ChestD + 0.012f),
                                  Shapes.Flat(Pal.WithA(Iron, 0f)), 0.006f, new Vector4(0.35f, 0f, 0f, 0.6f));
            for (int sx = -1; sx <= 1; sx += 2)   // góc đồng (trên)
            for (int sz = -1; sz <= 1; sz += 2)
                Shapes.RoundedBox(m, SceneryMat.Solid, Shapes.Place(new Vector3(sx * (ChestW * 0.5f - 0.025f), ChestH - 0.03f, sz * (ChestD * 0.5f - 0.025f))),
                                  new Vector3(0.06f, 0.07f, 0.06f), Shapes.Flat(Pal.WithA(Brass, 0f)), 0.008f, new Vector4(0.75f, 0f, 0f, 0f));
            return m;
        }

        /// <summary>
        /// Nắp rương: gốc ở bản lề (mép sau, đáy nắp) — xoay quanh trục X là mở. Mặt trên cong nhẹ (3 bậc), ổ khóa đồng phía trước.
        /// </summary>
        public static MeshData ChestLid(int seed)
        {
            var m = new MeshData("ChestLid" + seed);
            var off = Off(seed) + new Vector3(5f);
            PaintFn wood = (p, n) =>
            {
                float grain = Noise3.Fbm(new Vector3(p.X * 60f, p.Y * 5f, p.Z * 5f) + off, 3);
                return Pal.WithA(Pal.Lerp(Pal.Mul(Oak, 0.85f), Pal.Mul(Oak, 1.12f), grain), 0f);
            };
            float z0 = ChestD * 0.5f;
            Shapes.RoundedBox(m, SceneryMat.Solid, Shapes.Place(new Vector3(0f, LidH * 0.35f, z0)), new Vector3(ChestW + 0.01f, LidH * 0.7f, ChestD + 0.01f), wood, 0.02f,
                              new Vector4(0.12f, 0f, 0f, 0.4f));
            Shapes.RoundedBox(m, SceneryMat.Solid, Shapes.Place(new Vector3(0f, LidH * 0.78f, z0)), new Vector3(ChestW - 0.01f, LidH * 0.4f, ChestD * 0.72f), wood, 0.03f,
                              new Vector4(0.12f, 0f, 0f, 0.4f));
            foreach (float x in new[] { -0.12f, 0.12f })
                Shapes.RoundedBox(m, SceneryMat.Solid, Shapes.Place(new Vector3(x, LidH * 0.5f, z0)), new Vector3(0.035f, LidH + 0.006f, ChestD + 0.02f),
                                  Shapes.Flat(Pal.WithA(Iron, 0f)), 0.006f, new Vector4(0.35f, 0f, 0f, 0.6f));
            Shapes.RoundedBox(m, SceneryMat.Solid, Shapes.Place(new Vector3(0f, LidH * 0.15f, ChestD + 0.012f)), new Vector3(0.07f, 0.08f, 0.02f),
                              Shapes.Flat(Pal.WithA(Brass, 0f)), 0.006f, new Vector4(0.8f, 0f, 0f, 0f));   // ổ khóa
            return m;
        }

        /// <summary>Góc trước-phải trên nắp (trong khung thân rương): chỗ ló khỏi đất khi rương nằm vùi nghiêng — lóe sáng báo "có kho báu".</summary>
        public static Vector3 PeekCorner => new Vector3(ChestW * 0.5f, ChestH + LidH * 0.7f, ChestD * 0.5f);

        /// <summary>Đống vàng đầy miệng rương (đặt trên thân rương, gốc = gốc rương): xu nằm chồng nghiêng ngả + vài viên đá quý.</summary>
        public static MeshData Loot(int seed)
        {
            var m = new MeshData("Loot" + seed);
            float hw = ChestW * 0.5f - 0.035f, hd = ChestD * 0.5f - 0.035f;
            int coins = 34;
            for (int i = 0; i < coins; i++)
            {
                float x = (Rand(seed, 2000 + i, 137) * 2f - 1f) * hw, z = (Rand(seed, 2100 + i, 139) * 2f - 1f) * hd;
                float pile = 0.045f * Math.Max(0f, 1f - (x * x) / (hw * hw) * 0.7f - (z * z) / (hd * hd) * 0.7f);
                var at = new Vector3(x, ChestH - 0.004f + pile * (0.6f + 0.4f * Rand(seed, 2200 + i, 149)), z);
                AddCoin(m, at, Rand(seed, 2300 + i, 151) * 360f, (Rand(seed, 2400 + i, 157) - 0.5f) * 50f, (Rand(seed, 2500 + i, 163) - 0.5f) * 50f);
            }
            Vector4[] gems = { Pal.Hex("#D8343F"), Pal.Hex("#2F7FD8"), Pal.Hex("#38B26A") };
            for (int i = 0; i < 3; i++)
            {
                var at = new Vector3((Rand(seed, 2600 + i, 167) * 2f - 1f) * hw * 0.7f, ChestH + 0.035f, (Rand(seed, 2700 + i, 173) * 2f - 1f) * hd * 0.6f);
                Shapes.Ico(m, SceneryMat.Solid, Shapes.Place(at, i * 47f), new Vector3(0.018f, 0.014f, 0.018f), 0, null, Shapes.Flat(Pal.WithA(gems[i], 0f)),
                           smooth: false, extra: new Vector4(0.9f, 0.35f, 0f, 0f));
            }
            return m;
        }

        /// <summary>1 đồng xu vàng (gốc ở tâm), cho xu nảy ra khỏi rương.</summary>
        public static MeshData Coin()
        {
            var m = new MeshData("Coin");
            AddCoin(m, Vector3.Zero, 0f, 0f, 0f);
            return m;
        }

        /// <summary>
        /// Ụ đất cao bao nhiêu (m, so với mặt đất) tại điểm lệch (x, z) so với tâm — để đặt rương vùi sao cho góc nắp ló lên vừa đủ.
        /// Ngoài mép mảng đất: 0.
        /// </summary>
        public static float MoundTop(int seed, float x, float z)
        {
            float rho = new Vector2(x, z).Length() / (Radius * 0.8f);   // mép loang ngắn nhất ~0,8 bán kính
            return rho < 1f ? Math.Max(0f, MoundShape(seed)(x, z, rho)) : 0f;
        }

        // ------------------------------------------------------------------ viên gạch

        /// <summary>Dáng ụ: gò thấp đỉnh lệch tâm, lổn nhổn, mặt lấm tấm vụn đất (ρ = khoảng cách / bán kính mép).</summary>
        private static Func<float, float, float, float> MoundShape(int seed)
        {
            var off = Off(seed);
            var hump = new Vector2(0.07f * (Rand(seed, 2, 31) - 0.5f) * 2f, 0.07f * (Rand(seed, 3, 31) - 0.5f) * 2f);   // đỉnh ụ lệch tâm
            return (x, z, rho) =>
            {
                float bump = (float)Math.Pow(Math.Max(0f, 1f - rho * rho), 1.6);
                float hx = x - hump.X * (1f - rho), hz = z - hump.Y * (1f - rho);
                float lump = 0.7f + 0.6f * Noise3.Fbm(new Vector3(hx * 5f, 0f, hz * 5f) + off, 3);
                float crumb = 0.016f * (Noise3.Fbm(new Vector3(x * 16f, 1f, z * 16f) + off, 2) - 0.5f) * 2f;
                return 0.12f * bump * lump + crumb * Smooth(1f, 0.6f, rho);
            };
        }

        private static readonly Vector4 Gold = Pal.Hex("#E9B83C");

        private static void AddCoin(MeshData m, Vector3 at, float yaw, float tiltX, float tiltZ)
        {
            const float r = 0.021f, t = 0.006f;
            var prof = new[] { new Vector2(0.0005f, -t * 0.5f), new Vector2(r, -t * 0.5f), new Vector2(r, t * 0.5f), new Vector2(r * 0.8f, t * 0.62f), new Vector2(0.0005f, t * 0.62f) };
            Shapes.Lathe(m, SceneryMat.Solid, Shapes.Place(at, yaw, 1f, tiltX, tiltZ), prof, 9,
                         (p, n) => Pal.WithA(Pal.Mul(Gold, n.Y > 0.5f ? 1.08f : 0.86f), 0f), new Vector4(0.85f, 0.18f, 0f, 0f));
        }

        private static Vector3 Off(int seed) => new Vector3(seed * 1.7f + 2.3f, seed * 0.37f + 0.4f, seed * 0.83f - 5.1f);

        /// <summary>
        /// Mảng đất tròn mép loang: 7 vòng × 32 nan, bám mặt đất (`ground`) + nổi thêm `height(x, z, ρ)` (ρ = khoảng cách / bán kính mép
        /// tại hướng đó), mép nâng `lift` m cho khỏi chìm vào cỏ.
        /// </summary>
        private static void Patch(MeshData m, int seed, Func<float, float, float> ground, Func<float, float, float, float> height, PaintFn paint, float radius, float lift)
        {
            const int rings = 9, segs = 40;
            var off = Off(seed);
            var local = new MeshData();
            var rim = new float[segs];
            for (int k = 0; k < segs; k++)
            {
                float a = k / (float)segs * 2f * Pi;
                var d = new Vector3((float)Math.Cos(a), 0f, (float)Math.Sin(a));
                rim[k] = radius * (0.8f + 0.36f * Noise3.Fbm(d * 1.6f + off, 3));
            }
            int center = local.AddVertex(new Vector3(0f, ground(0f, 0f) + lift + height(0f, 0f, 0f), 0f), Vector3.UnitY, Vector4.One, default, new Vector4(0.05f, 0f, 0f, 1f));
            for (int j = 1; j <= rings; j++)
            {
                float rho = j / (float)rings;
                for (int k = 0; k < segs; k++)
                {
                    float a = k / (float)segs * 2f * Pi;
                    float x = (float)Math.Cos(a) * rim[k] * rho, z = (float)Math.Sin(a) * rim[k] * rho;
                    float y = ground(x, z) + lift + (j < rings ? height(x, z, rho) : 0f);
                    local.AddVertex(new Vector3(x, y, z), Vector3.UnitY, Vector4.One, default, new Vector4(0.05f, 0f, 0f, 1f));
                }
            }
            int V(int j, int k) => j == 0 ? center : 1 + (j - 1) * segs + ((k % segs) + segs) % segs;
            for (int k = 0; k < segs; k++) local.AddTri(SceneryMat.Solid, center, V(1, k + 1), V(1, k));
            for (int j = 1; j < rings; j++)
                for (int k = 0; k < segs; k++)
                    local.AddQuad(SceneryMat.Solid, V(j, k), V(j, k + 1), V(j + 1, k + 1), V(j + 1, k));
            local.RecalculateNormals(false);
            for (int i = 0; i < local.VertexCount; i++) local.Col[i] = paint(local.Pos[i], local.Nrm[i]);
            m.Append(local);
        }

        /// <summary>Cục đất góc cạnh, dẹt đáy, màu đất lệch chút theo hạt giống.</summary>
        private static void AddClod(MeshData m, int seed, Vector3 at, float r, float yaw)
        {
            var off = Off(seed) * 0.37f;
            Vector4 c0 = Pal.Lerp(SoilWet, SoilDry, 0.15f + 0.6f * Rand(seed, 1, 131));
            Shapes.Ico(m, SceneryMat.Solid, Shapes.Place(at, yaw), new Vector3(r, r * 0.55f, r * 0.8f), 1,
                       d => 0.66f + 0.6f * Noise3.Fbm(d * 2.6f + off, 2),
                       (p, n) => Pal.WithA(Pal.Lerp(Pal.Mul(c0, 0.78f), Pal.Lerp(c0, SoilDry, 0.35f), Smooth(-0.3f, 0.9f, n.Y)), 0f),   // mặt trên khô se
                       smooth: false, flattenBottom: -0.4f, extra: new Vector4(0.04f, 0f, 0f, 1f));
        }
    }
}
