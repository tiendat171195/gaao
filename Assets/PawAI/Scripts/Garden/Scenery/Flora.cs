using System;
using System.Collections.Generic;
using System.Numerics;
using Noise3 = PawAI.Pet.Noise;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    /// <summary>Đá: tảng sần sùi có rêu phía trên, sẫm khi ướt (bờ hồ, lòng suối). Gốc ở tâm khối, đặt lún xuống đất ~20% chiều cao.</summary>
    public static class RockGen
    {
        public static readonly Vector4 StoneLight = Pal.Hex("#9A958A"), StoneDark = Pal.Hex("#68645C"), Moss = Pal.Hex("#5F7F34");

        /// <summary>Đá kích thước `size` (rộng, cao, sâu — m). `faceted` = mặt cắt góc cạnh (đá núi), false = tròn nhẵn (đá cuội).</summary>
        public static MeshData Rock(int seed, Vector3 size, float moss = 0.5f, float wet = 0f, bool faceted = true, int subdiv = 2)
        {
            var m = new MeshData("Rock" + seed);
            var off = new Vector3(seed * 1.37f + 3.1f, seed * 0.91f - 7.7f, seed * 2.13f + 1.9f);
            float rough = faceted ? 0.36f : 0.2f;
            Func<Vector3, float> disp = d => 0.8f + rough * (Noise3.Fbm(d * 1.4f + off, 3) - 0.5f) * 2f * 0.55f + 0.1f * (Noise3.Fbm(d * 4.2f + off, 2) - 0.5f);
            Vector4 baseCol = Pal.Lerp(StoneDark, StoneLight, 0.35f + 0.5f * Hash01(seed));
            PaintFn paint = (p, n) =>
            {
                Vector3 q = new Vector3(p.X / Math.Max(0.05f, size.X), p.Y / Math.Max(0.05f, size.Y), p.Z / Math.Max(0.05f, size.Z));
                float k = Noise3.Fbm(q * 3.3f + off, 3);
                Vector4 c = Pal.Lerp(Pal.Mul(baseCol, 0.78f), Pal.Mul(baseCol, 1.12f), k);
                float top = Smooth(0.35f, 0.85f, n.Y);
                c = Pal.Lerp(c, Pal.Mul(c, 1.08f), top * 0.5f);   // mặt trên hứng nắng, bạc màu
                float mossW = moss * top * Smooth(0.42f, 0.62f, Noise3.Fbm(q * 2.4f + off + new Vector3(9f), 2));
                c = Pal.Lerp(c, Pal.Vary(Moss, k - 0.5f), mossW);
                float lowWet = wet * Smooth(0.1f, -0.4f, q.Y);   // phần dưới (gần nước) sẫm + bóng
                c = Pal.Mul(c, 1f - 0.32f * lowWet);
                return Pal.WithA(c, 0f);
            };
            Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.Identity, size * 0.5f, subdiv, disp, paint, smooth: !faceted, flattenBottom: -0.55f,
                       extra: new Vector4(0.08f + 0.3f * wet, 0f, 0f, 1f));
            return m;
        }

        /// <summary>Đá lát lối đi: phiến dẹt bo tròn, hơi nghiêng ngả.</summary>
        public static MeshData SteppingStone(int seed, float size)
        {
            var off = new Vector3(seed * 0.7f, 1.3f, seed * 1.9f);
            var m = new MeshData("Step" + seed);
            Vector4 c0 = Pal.Lerp(Pal.Hex("#9C968B"), Pal.Hex("#837D72"), Hash01(seed * 7 + 1));
            PaintFn paint = (p, n) =>
            {
                float k = Noise3.Fbm(p * 7f + off, 3);
                Vector4 c = Pal.Lerp(Pal.Mul(c0, 0.82f), Pal.Mul(c0, 1.1f), k);
                c = Pal.Lerp(c, Pal.Hex("#7E9446"), 0.35f * Smooth(0.9f, 0.4f, n.Y) * Smooth(0.5f, 0.7f, Noise3.Fbm(p * 5f + off + new Vector3(4f), 2)));
                return Pal.WithA(c, 0f);
            };
            Func<Vector3, float> disp = d => 1f + 0.12f * (Noise3.Fbm(d * 1.8f + off, 2) - 0.5f) * 2f;
            Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.Identity, new Vector3(size * 0.5f, 0.04f, size * 0.42f), 1, disp, paint, smooth: true, flattenBottom: -0.2f,
                       extra: new Vector4(0.1f, 0f, 0f, 1f));
            return m;
        }

        internal static float Hash01(int i) => Rand(i, 17, 991);
    }

    public enum FlowerKind : byte { Daisy = 0, Poppy = 1, Bluebell = 2, Lavender = 3, Buttercup = 4 }

    /// <summary>
    /// Cỏ, hoa, lau sậy, lá súng, nấm (Phase 21, C# thuần). Lá cỏ / cánh hoa dùng vật liệu Grass (2 mặt, lay gió, màu đỉnh).
    /// Pháp tuyến lá cỏ gần như hướng lên để cả thảm cỏ sáng mềm, không lốm đốm mặt tối.
    /// </summary>
    public static class FloraGen
    {
        public static readonly Vector4 GrassBase = Pal.Hex("#2F5A1F"), GrassTip = Pal.Hex("#86B84A"), GrassDry = Pal.Hex("#A9AA58");

        /// <summary>
        /// 1 khóm cỏ ở `root` (thế giới): `blades` lá cao `height` (m), `lush` 0 = khô vàng, 1 = xanh mướt.
        /// Ghi thẳng vào `m` (gộp hàng nghìn khóm thành 1 lưới / khúc).
        /// </summary>
        public static void GrassTuft(MeshData m, Vector3 root, int seed, float height, float lush, int blades, float spread = 0.07f)
        {
            for (int b = 0; b < blades; b++)
            {
                float r1 = Rand(seed, b, 11), r2 = Rand(seed, b, 12), r3 = Rand(seed, b, 13), r4 = Rand(seed, b, 14);
                float a = r1 * 2f * Pi;
                var off = new Vector3((float)Math.Cos(a), 0f, (float)Math.Sin(a)) * (spread * (float)Math.Sqrt(r2));
                float lean = a + (r3 - 0.5f) * 1.2f;
                var dir = new Vector3((float)Math.Cos(lean), 0f, (float)Math.Sin(lean));
                float h = height * (0.65f + 0.55f * r4);
                float curve = 0.25f + 0.6f * r3;
                float w = Math.Max(0.008f, height * 0.11f) * (0.8f + 0.4f * r2);
                Vector4 tip = Pal.Lerp(GrassDry, GrassTip, lush);
                tip = Pal.Vary(tip, (r1 - 0.5f) * 1.4f, 0.05f, 0.12f);
                Vector4 bottom = Pal.Lerp(Pal.Mul(GrassBase, 1.1f), GrassBase, lush);
                Blade(m, SceneryMat.Grass, root + off, dir, h, w, curve, bottom, tip);
            }
        }

        /// <summary>
        /// Khóm cỏ dạng thẻ (Phase 21): 2–3 thẻ đứng chéo nhau mang ảnh cụm cỏ (TextureGen.CellLawn / CellWild) — mỗi thẻ ~15 lá cỏ chỉ với 2 tam giác,
        /// nên thảm cỏ dày hơn hẳn lá cỏ dựng bằng hình học. Gốc sẫm, ngọn sáng; gốc đứng yên, ngọn lay theo gió (A).
        /// </summary>
        public static void GrassCards(MeshData m, Vector3 root, int seed, float height, float width, float lush, bool wild, int cards = 2, Vector4? ground = null)
        {
            Vector4 cell = wild ? TextureGen.CellWild : TextureGen.CellLawn;
            Vector2 uv0 = TextureGen.CellMin(cell), uv1 = TextureGen.CellMax(cell);
            float a0 = Rand(seed, 1, 15) * Pi;
            Vector4 tip = Pal.Vary(Pal.Lerp(GrassDry, GrassTip, lush), (Rand(seed, 2, 15) - 0.5f) * 1.4f, 0.05f, 0.1f);
            Vector4 bottom = Pal.Mul(Pal.Lerp(Pal.Mul(GrassBase, 1.15f), GrassBase, lush), 0.95f);
            if (ground.HasValue)   // cỏ thảm: lấy màu nền dưới gốc → khóm cỏ hòa vào thảm, chỉ ngọn sáng hơn
            {
                Vector4 g = ground.Value;
                bottom = Pal.Mul(g, 1.0f);
                tip = Pal.Lerp(Pal.Mul(g, wild ? 1.35f : 1.3f), tip, wild ? 0.45f : 0.2f);
            }
            float h = height * (0.8f + 0.4f * Rand(seed, 3, 15)), w = width * (0.85f + 0.3f * Rand(seed, 4, 15));
            var lean = new Vector3((Rand(seed, 5, 15) - 0.5f) * 0.25f * h, 0f, (Rand(seed, 6, 15) - 0.5f) * 0.25f * h);
            for (int k = 0; k < cards; k++)
            {
                float a = a0 + k * Pi / cards;
                var right = new Vector3((float)Math.Cos(a), 0f, (float)Math.Sin(a)) * (w * 0.5f);
                Vector3 n = Vector3.Normalize(new Vector3(0f, 0.8f, 0f) + Vector3.Normalize(Vector3.Cross(right, Vector3.UnitY)) * 0.2f);
                // lật ảnh ngẫu nhiên cho đỡ lặp
                bool flip = Rand(seed, 7 + k, 15) > 0.5f;
                Vector2 u0 = flip ? new Vector2(uv1.X, uv0.Y) : uv0, u1 = flip ? new Vector2(uv0.X, uv1.Y) : uv1;
                int i0 = m.AddVertex(root - right, n, Pal.WithA(bottom, 0f), new Vector2(u0.X, u0.Y));
                int i1 = m.AddVertex(root - right + new Vector3(0f, h, 0f) + lean, n, Pal.WithA(tip, 1f), new Vector2(u0.X, u1.Y));
                int i2 = m.AddVertex(root + right + new Vector3(0f, h, 0f) + lean, n, Pal.WithA(tip, 1f), new Vector2(u1.X, u1.Y));
                int i3 = m.AddVertex(root + right, n, Pal.WithA(bottom, 0f), new Vector2(u1.X, u0.Y));
                m.AddQuad(SceneryMat.Foliage, i0, i1, i2, i3);
            }
        }

        /// <summary>1 lá cỏ / lá sậy: thon dần lên ngọn, cong theo `dir`, 3 tam giác. Gốc lay 0, ngọn lay 1.</summary>
        public static void Blade(MeshData m, SceneryMat mat, Vector3 root, Vector3 dir, float h, float w, float curve, Vector4 bottom, Vector4 tip)
        {
            Vector3 side = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, dir)) * (w * 0.5f);
            Vector3 mid = root + Vector3.UnitY * (h * 0.55f) + dir * (h * 0.12f * curve);
            Vector3 top = root + Vector3.UnitY * (h * (1f - 0.12f * curve)) + dir * (h * 0.38f * curve);
            Vector3 face = Vector3.Normalize(Vector3.Cross(side, top - root));
            Vector3 n = Vector3.Normalize(Vector3.UnitY * 0.8f + face * 0.2f);
            Vector4 midC = Pal.Lerp(bottom, tip, 0.55f);
            int a = m.AddVertex(root - side, n, Pal.WithA(bottom, 0f));
            int b = m.AddVertex(root + side, n, Pal.WithA(bottom, 0f));
            int c = m.AddVertex(mid + side * 0.7f, n, Pal.WithA(midC, 0.3f));
            int d = m.AddVertex(mid - side * 0.7f, n, Pal.WithA(midC, 0.3f));
            int e = m.AddVertex(top, n, Pal.WithA(tip, 1f));
            m.AddTri(mat, a, d, c);
            m.AddTri(mat, a, c, b);
            m.AddTri(mat, d, e, c);
        }

        /// <summary>1 bông hoa (gốc ở mặt đất), cao ~0,18–0,35 m.</summary>
        public static MeshData Flower(FlowerKind kind, int seed)
        {
            var m = new MeshData("Flower_" + kind);
            float r = Rand(seed, 1, 21), r2 = Rand(seed, 2, 21);
            float h = (kind == FlowerKind.Lavender ? 0.34f : kind == FlowerKind.Poppy ? 0.3f : 0.22f) * (0.8f + 0.4f * r);
            var lean = new Vector3((float)Math.Cos(r2 * 6.28f), 0f, (float)Math.Sin(r2 * 6.28f));
            Vector4 stem = Pal.Hex("#4E7D2E"), stemTip = Pal.Hex("#6F9E3C");
            Blade(m, SceneryMat.Grass, Vector3.Zero, lean, h, 0.012f, 0.25f, stem, stemTip);
            // 2 lá dưới gốc
            for (int k = 0; k < 2; k++)
            {
                float a = r2 * 6.28f + k * 3.1f + 0.8f;
                Blade(m, SceneryMat.Grass, Vector3.Zero, new Vector3((float)Math.Cos(a), 0f, (float)Math.Sin(a)), h * 0.45f, 0.035f, 0.9f, stem, stemTip);
            }
            Vector3 head = new Vector3(0f, h * (1f - 0.12f * 0.25f), 0f) + lean * (h * 0.38f * 0.25f);
            switch (kind)
            {
                case FlowerKind.Daisy:
                    Petals(m, head, 11, 0.045f, 0.013f, 0.15f, Pal.Hex("#FBFAF4"), Pal.Hex("#FFFFFF"), seed);
                    Bud(m, head + new Vector3(0f, 0.006f, 0f), 0.016f, Pal.Hex("#F2C230"));
                    break;
                case FlowerKind.Buttercup:
                    Petals(m, head, 5, 0.028f, 0.018f, 0.55f, Pal.Hex("#F4C531"), Pal.Hex("#FFE25C"), seed);
                    Bud(m, head + new Vector3(0f, 0.008f, 0f), 0.009f, Pal.Hex("#C98E1F"));
                    break;
                case FlowerKind.Poppy:
                    Petals(m, head, 4, 0.045f, 0.035f, 0.75f, Pal.Hex("#C8261E"), Pal.Hex("#F0443A"), seed);
                    Bud(m, head + new Vector3(0f, 0.012f, 0f), 0.012f, Pal.Hex("#2A2420"));
                    break;
                case FlowerKind.Bluebell:
                    for (int k = 0; k < 3; k++)
                    {
                        float a = k * 1.7f + r * 3f;
                        Vector3 p = head + new Vector3((float)Math.Cos(a) * 0.025f, -k * 0.022f, (float)Math.Sin(a) * 0.025f);
                        Bell(m, p, 0.017f, Pal.Hex("#6C7FD8"), Pal.Hex("#9AA9F0"));
                    }
                    break;
                case FlowerKind.Lavender:   // bông dài: 2 lá cỏ tím chéo nhau (thay 9 nụ tròn — ít tam giác hơn 10 lần)
                    for (int k = 0; k < 2; k++)
                    {
                        float a = k * 1.57f + r2 * 3f;
                        Blade(m, SceneryMat.Grass, head - new Vector3(0f, 0.1f, 0f), new Vector3((float)Math.Cos(a), 0f, (float)Math.Sin(a)), 0.13f, 0.028f, 0.15f,
                              Pal.Hex("#6F55AE"), Pal.Hex("#A587E0"));
                    }
                    break;
            }
            return m;
        }

        private static void Petals(MeshData m, Vector3 c, int count, float len, float wid, float cup, Vector4 inner, Vector4 outer, int seed)
        {
            for (int k = 0; k < count; k++)
            {
                float a = k * 2f * Pi / count + Rand(seed, k, 31) * 0.3f;
                var d = new Vector3((float)Math.Cos(a), cup, (float)Math.Sin(a));
                d = Vector3.Normalize(d);
                Vector3 side = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, d)) * (wid * 0.5f);
                Vector3 n = Vector3.Normalize(Vector3.UnitY + d * 0.3f);
                int i0 = m.AddVertex(c, n, Pal.WithA(inner, 0.6f));
                int i1 = m.AddVertex(c + d * (len * 0.55f) + side, n, Pal.WithA(outer, 0.8f));
                int i2 = m.AddVertex(c + d * len, n, Pal.WithA(outer, 0.9f));
                int i3 = m.AddVertex(c + d * (len * 0.55f) - side, n, Pal.WithA(outer, 0.8f));
                m.AddTri(SceneryMat.Grass, i0, i1, i2);
                m.AddTri(SceneryMat.Grass, i0, i2, i3);
            }
        }

        private static void Bud(MeshData m, Vector3 c, float r, Vector4 col)
        {
            var local = new MeshData();
            Shapes.Ico(local, SceneryMat.Grass, Matrix4x4.Identity, new Vector3(r, r * 0.8f, r), 0, null, Shapes.Flat(Pal.WithA(col, 0.7f)));
            m.Append(local, Matrix4x4.CreateTranslation(c));
        }

        private static void Bell(MeshData m, Vector3 c, float r, Vector4 a, Vector4 b)
        {
            var prof = new[] { new Vector2(r * 0.15f, r * 1.1f), new Vector2(r * 0.7f, r * 0.7f), new Vector2(r, 0f), new Vector2(r * 1.15f, -r * 0.15f) };
            var local = new MeshData();
            Shapes.Lathe(local, SceneryMat.Grass, Matrix4x4.Identity, prof, 5, (p, n) => Pal.WithA(Pal.Lerp(b, a, p.Y / (r * 1.1f) + 0.3f), 0.8f));
            m.Append(local, Matrix4x4.CreateTranslation(c - new Vector3(0f, r, 0f)));
        }

        /// <summary>Khóm lau sậy bờ hồ: lá dài + vài bông nến (cattail) nâu.</summary>
        public static MeshData Reeds(int seed, float height = 0.9f)
        {
            var m = new MeshData("Reeds" + seed);
            Vector4 bot = Pal.Hex("#4F6E2C"), top = Pal.Hex("#A8B85E");
            int n = 7 + (int)(Rand(seed, 0, 41) * 5);
            for (int k = 0; k < n; k++)
            {
                float a = Rand(seed, k, 42) * 6.28f, d = Rand(seed, k, 43) * 0.18f;
                var root = new Vector3((float)Math.Cos(a) * d, 0f, (float)Math.Sin(a) * d);
                float lean = a + (Rand(seed, k, 44) - 0.5f) * 0.8f;
                float h = height * (0.6f + 0.5f * Rand(seed, k, 45));
                Blade(m, SceneryMat.Grass, root, new Vector3((float)Math.Cos(lean), 0f, (float)Math.Sin(lean)), h, 0.028f, 0.35f + Rand(seed, k, 46) * 0.4f, bot, top);
            }
            for (int k = 0; k < 3; k++)   // bông nến
            {
                float a = Rand(seed, k, 47) * 6.28f, d = Rand(seed, k, 48) * 0.12f;
                var root = new Vector3((float)Math.Cos(a) * d, 0f, (float)Math.Sin(a) * d);
                float h = height * (0.95f + 0.3f * Rand(seed, k, 49));
                var stem = new List<Vector3> { root, root + new Vector3(0.02f, h * 0.5f, 0.01f), root + new Vector3(0.04f, h, 0.02f) };
                Shapes.Tube(m, SceneryMat.Grass, stem, new[] { 0.006f, 0.005f, 0.004f }, 3, Shapes.Flat(Pal.Hex("#6E8A3A")), windBase: 0f, windTip: 0.7f);
                var head = new List<Vector3> { stem[2] - new Vector3(0f, 0.16f, 0f), stem[2] - new Vector3(0f, 0.02f, 0f) };
                Shapes.Tube(m, SceneryMat.Solid, head, new[] { 0.02f, 0.018f }, 6, Shapes.Flat(Pal.Hex("#6B4428")), capStart: true, capEnd: true, windBase: 0.65f, windTip: 0.7f);
            }
            return m;
        }

        /// <summary>Lá súng nổi trên mặt nước (gốc ở tâm lá, mặt lá ở y = 0). `flower` = có bông súng.</summary>
        public static MeshData LilyPad(int seed, float radius, bool flower)
        {
            var m = new MeshData("Lily" + seed);
            Vector4 c0 = Pal.Vary(Pal.Hex("#3F7D34"), Rand(seed, 1, 51) - 0.5f);
            Shapes.Disc(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(0f, 0.004f, 0f), radius, 14, (p, n) =>
            {
                float rr = new Vector2(p.X, p.Z).Length() / Math.Max(0.01f, radius);
                return Pal.WithA(Pal.Lerp(Pal.Mul(c0, 1.15f), Pal.Mul(c0, 0.85f), rr), 0f);
            }, notch: 0.22f);
            if (flower)
            {
                Vector4 petal = Rand(seed, 2, 51) > 0.5f ? Pal.Hex("#F6D3E1") : Pal.Hex("#FBF7F2");
                Vector3 c = new Vector3(radius * 0.15f, 0.03f, -radius * 0.1f);
                Petals(m, c, 8, 0.07f, 0.03f, 0.9f, Pal.Mul(petal, 0.95f), petal, seed);
                Petals(m, c + new Vector3(0f, 0.01f, 0f), 6, 0.05f, 0.026f, 1.6f, petal, Pal.Mul(petal, 1.05f), seed + 9);
                Bud(m, c + new Vector3(0f, 0.02f, 0f), 0.016f, Pal.Hex("#F2C230"));
            }
            return m;
        }

        /// <summary>
        /// Khóm sen (16/12, gốc ở mặt nước, `scale` 1 ≈ khóm rộng ~1 m, cao ~0,6 m): 5–7 lá sen tròn nổi sát mặt nước,
        /// 2–3 lá sen vươn cao trên cọng (lá hình phễu nông, mép gợn sóng, lay nhẹ trong gió), 1–2 bông sen hồng nở
        /// (3 vòng cánh khum: gốc trắng ngà → đầu cánh hồng đậm, gương sen vàng giữa) + 1–2 nụ sen hồng búp măng.
        /// </summary>
        /// <summary>1 bông sen của khóm: chỗ gắn đầu bông (tọa độ khóm), cỡ, hạt giống cánh.</summary>
        public readonly struct LotusHead
        {
            public readonly Vector3 Pos;
            public readonly float Size;
            public readonly int Seed;

            public LotusHead(Vector3 pos, float size, int seed)
            {
                Pos = pos;
                Size = size;
                Seed = seed;
            }
        }

        /// <summary>Đầu các bông sen của khóm `seed` (khớp đúng chỗ cọng hoa trong <see cref="Lotus"/>).</summary>
        public static List<LotusHead> LotusHeads(int seed, float scale = 1f)
        {
            var o = new List<LotusHead>(2);
            int flowers = 1 + (Rand(seed, 4, 71) > 0.45f ? 1 : 0);
            for (int k = 0; k < flowers; k++)
            {
                FlowerStem(seed, k, scale, out _, out Vector3 head);
                o.Add(new LotusHead(head, 0.075f * scale * (0.9f + 0.25f * Rand(seed, k, 84)), seed + k * 13));
            }
            return o;
        }

        private static void FlowerStem(int seed, int k, float scale, out Vector3 root, out Vector3 head)
        {
            float a = Rand(seed, k, 82) * 6.28f + 1.3f;
            var lean = new Vector3((float)Math.Cos(a), 0f, (float)Math.Sin(a));
            root = lean * (0.05f * scale);
            float h = (0.36f + 0.2f * Rand(seed, k, 83)) * scale;
            head = root + lean * (0.06f * scale) + new Vector3(0f, h, 0f);
        }

        /// <param name="liveFlowers">true = bỏ bông nở khỏi lưới khóm (chỉ còn cọng): vườn dựng bông riêng nở / khép theo giờ (GardenLotusBloom).</param>
        public static MeshData Lotus(int seed, float scale = 1f, bool liveFlowers = false)
        {
            var m = new MeshData("Lotus" + seed);
            Vector4 leaf = Pal.Vary(Pal.Hex("#4C8A36"), (Rand(seed, 1, 71) - 0.5f) * 0.6f);
            Vector4 leafRim = Pal.Mul(leaf, 0.78f), leafHeart = Pal.Lerp(leaf, Pal.Hex("#A9C860"), 0.45f);
            Vector4 stemCol = Pal.Hex("#5E8A35");
            // lá nổi
            int floats = 5 + (int)(Rand(seed, 2, 71) * 3);
            for (int k = 0; k < floats; k++)
            {
                float a = k * 2f * Pi / floats + (Rand(seed, k, 72) - 0.5f) * 0.7f;
                float d = (0.16f + 0.3f * Rand(seed, k, 73)) * scale;
                float r = (0.1f + 0.07f * Rand(seed, k, 74)) * scale;
                var c = new Vector3((float)Math.Cos(a) * d, 0.004f + k * 0.0012f, (float)Math.Sin(a) * d);
                LotusLeaf(m, SceneryMat.Solid, c, r, 0.05f, Matrix4x4.CreateRotationY(Rand(seed, k, 75) * 6.28f), leafHeart, leaf, leafRim, 0f);
            }
            // lá vươn cao trên cọng
            int tall = 2 + (int)(Rand(seed, 3, 71) * 2);
            for (int k = 0; k < tall; k++)
            {
                float a = Rand(seed, k, 76) * 6.28f;
                var lean = new Vector3((float)Math.Cos(a), 0f, (float)Math.Sin(a));
                var root = lean * (Rand(seed, k, 77) * 0.12f * scale);
                float h = (0.26f + 0.22f * Rand(seed, k, 78)) * scale;
                Vector3 tip = root + lean * (0.12f * scale) + new Vector3(0f, h, 0f);
                var stem = new List<Vector3> { root, root + lean * (0.03f * scale) + new Vector3(0f, h * 0.55f, 0f), tip };
                Shapes.Tube(m, SceneryMat.Grass, stem, new[] { 0.008f * scale, 0.007f * scale, 0.006f * scale }, 3, Shapes.Flat(stemCol), windBase: 0f, windTip: 0.55f);
                float r = (0.11f + 0.05f * Rand(seed, k, 79)) * scale;
                Matrix4x4 tilt = Matrix4x4.CreateRotationY(Rand(seed, k, 80) * 6.28f) * Matrix4x4.CreateFromAxisAngle(Vector3.Normalize(new Vector3(-lean.Z, 0f, lean.X)), 0.35f + 0.25f * Rand(seed, k, 81));
                LotusLeaf(m, SceneryMat.Grass, tip + new Vector3(0f, 0.004f, 0f), r, 0.32f, tilt, leafHeart, leaf, leafRim, 0.6f);
            }
            // bông sen nở
            int flowers = 1 + (Rand(seed, 4, 71) > 0.45f ? 1 : 0);
            for (int k = 0; k < flowers; k++)
            {
                FlowerStem(seed, k, scale, out Vector3 root, out Vector3 head);
                float h = head.Y;
                // cọng hoa không lay gió khi bông dựng riêng (bông riêng không lay theo → cọng lay sẽ lệch khỏi bông)
                var stem = new List<Vector3> { root, root + new Vector3(0f, h * 0.6f, 0f), head };
                Shapes.Tube(m, SceneryMat.Grass, stem, new[] { 0.007f * scale, 0.006f * scale, 0.005f * scale }, 3, Shapes.Flat(stemCol), windBase: 0f, windTip: liveFlowers ? 0f : 0.45f);
                if (!liveFlowers) LotusFlower(m, head, 0.075f * scale * (0.9f + 0.25f * Rand(seed, k, 84)), seed + k * 13);
            }
            // nụ sen
            int buds = 1 + (Rand(seed, 5, 71) > 0.5f ? 1 : 0);
            for (int k = 0; k < buds; k++)
            {
                float a = Rand(seed, k, 85) * 6.28f;
                var lean = new Vector3((float)Math.Cos(a), 0f, (float)Math.Sin(a));
                var root = lean * (0.08f * scale);
                float h = (0.24f + 0.16f * Rand(seed, k, 86)) * scale;
                Vector3 top = root + lean * (0.05f * scale) + new Vector3(0f, h, 0f);
                var stem = new List<Vector3> { root, root + new Vector3(0f, h * 0.6f, 0f), top };
                Shapes.Tube(m, SceneryMat.Grass, stem, new[] { 0.006f * scale, 0.005f * scale, 0.0045f * scale }, 3, Shapes.Flat(stemCol), windBase: 0f, windTip: 0.5f);
                float br = 0.024f * scale;
                var prof = new[] { new Vector2(0.004f * scale, 0f), new Vector2(br * 0.95f, br * 0.9f), new Vector2(br * 0.85f, br * 1.9f), new Vector2(br * 0.35f, br * 2.8f), new Vector2(0.0005f, br * 3.3f) };
                var local = new MeshData();
                Vector4 baseC = Pal.Hex("#E9D8C8"), tipC = Pal.Hex("#E6588C");
                Shapes.Lathe(local, SceneryMat.Grass, Matrix4x4.Identity, prof, 7, (p, n) => Pal.WithA(Pal.Lerp(baseC, tipC, Clamp01(p.Y / (br * 3.3f) * 1.3f - 0.15f)), 0.5f));
                m.Append(local, Matrix4x4.CreateTranslation(top));
            }
            return m;
        }

        /// <summary>
        /// 1 lá sen tròn (không khía như lá súng): tâm thấp, mép cong lên `cup` × bán kính, mép gợn sóng; tâm lá màu nhạt, mép sẫm.
        /// `xf` xoay quanh tâm lá, `sway` = độ lay (kênh A, vật liệu Grass); lá nổi dùng Solid (A = 0).
        /// </summary>
        private static void LotusLeaf(MeshData m, SceneryMat mat, Vector3 c, float r, float cup, Matrix4x4 xf, Vector4 heart, Vector4 mid, Vector4 rim, float sway)
        {
            const int sides = 16;
            Vector3 P(float rr, float a)
            {
                float y = cup * r * rr * rr + (rr > 0.9f ? 0.06f * r * (float)Math.Sin(a * 7f) * cup * 3f : 0f);
                return new Vector3((float)Math.Cos(a) * r * rr, y, (float)Math.Sin(a) * r * rr);
            }
            Vector3 Nrm(float rr, float a)
            {
                float g = 2f * cup * rr;   // dy/d(rr·r)
                return Vector3.Normalize(new Vector3(-(float)Math.Cos(a) * g, 1f, -(float)Math.Sin(a) * g));
            }
            Matrix4x4 nm = MeshData.NormalMatrix(xf);
            int Add(float rr, float a, Vector4 col) =>
                m.AddVertex(c + Vector3.Transform(P(rr, a), xf), Vector3.Normalize(Vector3.TransformNormal(Nrm(rr, a), nm)), Pal.WithA(col, sway * rr));
            int ci = Add(0f, 0f, heart);
            int ring1 = m.VertexCount;
            for (int k = 0; k < sides; k++) Add(0.55f, k * 2f * Pi / sides, mid);
            int ring2 = m.VertexCount;
            for (int k = 0; k < sides; k++) Add(1f, k * 2f * Pi / sides, rim);
            for (int k = 0; k < sides; k++)
            {
                int k1 = (k + 1) % sides;
                m.AddTri(mat, ci, ring1 + k1, ring1 + k);
                m.AddTri(mat, ring1 + k, ring1 + k1, ring2 + k1);
                m.AddTri(mat, ring1 + k, ring2 + k1, ring2 + k);
            }
        }

        /// <summary>Bông sen nở: 3 vòng cánh khum (ngoài xòe, trong dựng), gốc cánh trắng ngà → đầu cánh hồng; gương sen vàng giữa.</summary>
        private static void LotusFlower(MeshData m, Vector3 c, float size, int seed, float open = 1f, float sway = 0.45f)
        {
            open = Clamp01(open);
            Vector4 baseC = Pal.Hex("#FBEFE8"), tipC = Pal.Hex("#EE6A9B"), deep = Pal.Hex("#D9447B");
            // khép: cánh dựng đứng, chụm đầu lại thành nụ (cánh ngoài ôm cánh trong); nở: xòe ra 3 tầng
            float close = 1f - open;
            LotusPetals(m, c, 8, size * Lerp(0.82f, 1.0f, open), size * 0.55f, Lerp(4.2f, 0.55f, open), baseC, tipC, seed, 0f, close * 0.75f, sway);
            LotusPetals(m, c + new Vector3(0f, size * 0.08f, 0f), 7, size * Lerp(0.78f, 0.9f, open), size * 0.5f, Lerp(5f, 1.35f, open), baseC, deep, seed + 3, 0.4f, close * 0.7f, sway);
            LotusPetals(m, c + new Vector3(0f, size * 0.14f, 0f), 5, size * Lerp(0.66f, 0.7f, open), size * 0.42f, Lerp(6f, 2.6f, open), baseC, tipC, seed + 7, 0.9f, close * 0.6f, sway);
            if (open < 0.25f) return;   // khép thì gương sen nằm khuất trong nụ
            float ps = size * Smooth(0.25f, 0.7f, open);
            // gương sen + nhị vàng
            var pod = new[] { new Vector2(ps * 0.08f, ps * 0.05f), new Vector2(ps * 0.2f, ps * 0.22f), new Vector2(ps * 0.2f, ps * 0.3f), new Vector2(0.0005f, ps * 0.31f) };
            var local = new MeshData();
            Shapes.Lathe(local, SceneryMat.Grass, Matrix4x4.Identity, pod, 7, (p, n) => Pal.WithA(p.Y > ps * 0.28f ? Pal.Hex("#D8C24A") : Pal.Hex("#B9C455"), sway));
            m.Append(local, Matrix4x4.CreateTranslation(c));
            Bud(m, c + new Vector3(0f, ps * 0.2f, 0f), ps * 0.27f, Pal.Hex("#F4C93A"));
        }

        /// <summary>
        /// 1 bông sen riêng (gốc = đầu cọng, cỡ 1 = bông 7,5 cm) với độ nở `open` 0 = khép thành nụ .. 1 = nở xòe. Vườn dựng sẵn vài mức nở
        /// rồi đổi lưới theo giờ (sáng nở, chiều khép). Kênh A = 0 (bông không lay theo gió: cọng hoa cũng đứng yên).
        /// </summary>
        public static MeshData LotusBlossom(float open, int seed, float size = 0.075f)
        {
            var m = new MeshData("LotusBlossom" + seed + "_" + (int)(open * 100f));
            LotusFlower(m, Vector3.Zero, size, seed, open, 0f);
            return m;
        }

        /// <summary>1 vòng cánh sen: cánh bầu dục nhọn đầu, lòng cánh lõm (2 mép cánh nhô lên), `cup` càng lớn cánh càng dựng.</summary>
        private static void LotusPetals(MeshData m, Vector3 c, int count, float len, float wid, float cup, Vector4 baseC, Vector4 tipC, int seed, float phase,
                                        float curl = 0f, float sway = 0.5f)
        {
            for (int k = 0; k < count; k++)
            {
                float a = (k + phase) * 2f * Pi / count + (Rand(seed, k, 87) - 0.5f) * 0.25f;
                var d = Vector3.Normalize(new Vector3((float)Math.Cos(a), cup, (float)Math.Sin(a)));
                Vector3 side = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, d));
                Vector3 inward = Vector3.Normalize(Vector3.Cross(d, side));   // pháp tuyến mặt trong cánh (hướng vào giữa / lên)
                float l = len * (0.9f + 0.2f * Rand(seed, k, 88));
                Vector3 n = inward;
                float w = wid * (1f - 0.25f * curl);
                // curl: đầu cánh chụm vào trục bông (bông khép như nụ)
                Vector3 axisTip = c + new Vector3(0f, l * 0.95f, 0f);
                Vector3 tip = Vector3.Lerp(c + d * l + inward * (w * 0.12f), axisTip, curl);
                Vector3 mid = c + Vector3.Lerp(d * (l * 0.5f), new Vector3(0f, l * 0.5f, 0f), curl * 0.5f);
                float sa = sway, sb = sway > 0f ? sway + 0.05f : 0f, sc = sway > 0f ? sway + 0.1f : 0f;
                int i0 = m.AddVertex(c + d * (l * 0.05f), n, Pal.WithA(baseC, sa));
                int i1 = m.AddVertex(mid + (d * (l * 0.45f) - d * (l * 0.5f)) + side * (w * 0.5f) + inward * (w * 0.18f), n, Pal.WithA(Pal.Lerp(baseC, tipC, 0.35f), sb));
                int i2 = m.AddVertex(mid - inward * (w * 0.06f), n, Pal.WithA(Pal.Lerp(baseC, tipC, 0.45f), sb));
                int i3 = m.AddVertex(mid + (d * (l * 0.45f) - d * (l * 0.5f)) - side * (w * 0.5f) + inward * (w * 0.18f), n, Pal.WithA(Pal.Lerp(baseC, tipC, 0.35f), sb));
                int i4 = m.AddVertex(tip, n, Pal.WithA(tipC, sc));
                m.AddTri(SceneryMat.Grass, i0, i1, i2);
                m.AddTri(SceneryMat.Grass, i0, i2, i3);
                m.AddTri(SceneryMat.Grass, i1, i4, i2);
                m.AddTri(SceneryMat.Grass, i2, i4, i3);
            }
        }

        /// <summary>Nấm mũ đỏ chấm trắng (dưới gốc cây): cute, nhỏ ~0,1 m.</summary>
        public static MeshData Mushroom(int seed, float size = 0.11f)
        {
            var m = new MeshData("Mushroom" + seed);
            float s = size * (0.8f + 0.4f * Rand(seed, 1, 61));
            var stem = new[] { new Vector2(s * 0.2f, 0f), new Vector2(s * 0.17f, s * 0.35f), new Vector2(s * 0.15f, s * 0.62f) };
            Shapes.Lathe(m, SceneryMat.Solid, Matrix4x4.Identity, stem, 7, Shapes.Flat(Pal.Hex("#F1E9D8")));
            var cap = new[] { new Vector2(s * 0.1f, s * 0.58f), new Vector2(s * 0.5f, s * 0.6f), new Vector2(s * 0.48f, s * 0.75f), new Vector2(s * 0.3f, s * 0.92f), new Vector2(0.001f, s * 0.98f) };
            var off = new Vector3(seed * 0.3f);
            Shapes.Lathe(m, SceneryMat.Solid, Matrix4x4.Identity, cap, 10, (p, n) =>
            {
                float spot = Noise3.Value(p * (9f / s) + off);
                return Pal.WithA(spot > 0.72f && n.Y > 0.2f ? Pal.Hex("#FFF8EE") : Pal.Hex("#C8352B"), 0f);
            }, new Vector4(0.35f, 0f, 0f, 0f));
            return m;
        }
    }
}
