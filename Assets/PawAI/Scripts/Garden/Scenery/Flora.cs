using System;
using System.Collections.Generic;
using System.Numerics;
using Noise3 = PawAI.Pet.Noise;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    public enum FlowerKind : byte { Daisy = 0, Poppy = 1, Bluebell = 2, Lavender = 3, Buttercup = 4 }

    /// <summary>
    /// Khóm cây thấp (22/12): oải hương, hoa đồng nội, dương xỉ, ngọc trâm, cỏ bông; Petals / Leaves = thảm cánh hoa / lá rụng dưới gốc cây.
    /// Từ Muhly (23/12) = cây cỏ hoang của tuyến đi dạo, ảnh ở bảng <see cref="WildCell"/>: cỏ hồng, cỏ lau, cánh bướm, lupin, dã quỳ, cỏ hoa lẫn, anh túc, diên vĩ,
    /// bồ công anh; Clover..VioletPetals = thảm phẳng nhìn từ trên (cỏ ba lá, lá kim, lá phong, rêu, bèo, cánh tử đằng); Bracken = dương xỉ rừng cao ngang ngực bé.
    /// </summary>
    public enum ClumpKind : byte
    {
        Lavender = 0, Meadow = 1, Fern = 2, Hosta = 3, Wild = 4, Petals = 5, Leaves = 6,
        Muhly = 7, Silver = 8, Cosmos = 9, Lupine = 10, DaQuy = 11, Mix = 12, Poppy = 13, Iris = 14, Dandelion = 15,
        Clover = 16, Needles = 17, MapleLeaves = 18, Moss = 19, Duckweed = 20, VioletPetals = 21,
        Bracken = 22,
    }

    /// <summary>
    /// Cỏ, hoa, lau sậy, lá súng, nấm (Phase 21, C# thuần). Lá cỏ / cánh hoa dùng vật liệu Grass (2 mặt, lay gió, màu đỉnh).
    /// Pháp tuyến lá cỏ gần như hướng lên để cả thảm cỏ sáng mềm, không lốm đốm mặt tối.
    /// </summary>
    public static partial class FloraGen
    {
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

        /// <summary>1 cây hoa lẻ (gốc ở mặt đất), cao ~0,18–0,35 m: cọng + vài lá gốc + đầu hoa có ảnh ngửa lên trời (22/12). 10–30 tam giác.</summary>
        public static MeshData Flower(FlowerKind kind, int seed)
        {
            var m = new MeshData("Flower_" + kind);
            float r = Rand(seed, 1, 21), r2 = Rand(seed, 2, 21);
            float h = (kind == FlowerKind.Lavender ? 0.34f : kind == FlowerKind.Poppy ? 0.3f : 0.22f) * (0.8f + 0.4f * r);
            var lean = new Vector3((float)Math.Cos(r2 * 6.28f), 0f, (float)Math.Sin(r2 * 6.28f));
            Vector4 stem = Pal.Hex("#4E7D2E"), stemTip = Pal.Hex("#7FA848");
            for (int k = 0; k < 3; k++)   // lá gốc
            {
                float a = r2 * 6.28f + k * 2.2f + 0.8f;
                Blade(m, SceneryMat.Grass, Vector3.Zero, new Vector3((float)Math.Cos(a), 0f, (float)Math.Sin(a)), h * (0.42f + 0.12f * Rand(seed, k, 22)), 0.022f, 0.9f, stem, stemTip);
            }
            Vector3 head = new Vector3(0f, h * 0.97f, 0f) + lean * (h * 0.12f), face = new Vector3(lean.X * 0.3f, 1f, lean.Z * 0.3f - 0.2f);
            Vector4 tint = LeafCell.Tint(0.96f + 0.08f * r);
            switch (kind)
            {
                case FlowerKind.Daisy: Leafage.Bloom(m, Vector3.Zero, head, face, 4 + (int)(r * 3.99f), 1.15f, tint, 0.9f, r2 * 6.28f); break;
                case FlowerKind.Buttercup: Leafage.Bloom(m, Vector3.Zero, head, face, r > 0.5f ? 12 : 13, 1.1f, tint, 0.9f, r2 * 6.28f); break;
                case FlowerKind.Poppy: Leafage.Bloom(m, Vector3.Zero, head, face, r2 > 0.8f ? 15 : 14, 1.05f, tint, 0.9f, r2 * 6.28f); break;
                case FlowerKind.Bluebell:
                    for (int k = 0; k < 3; k++)
                    {
                        float a = k * 2.1f + r * 3f;
                        Vector3 p = head + new Vector3((float)Math.Cos(a) * 0.045f, -k * 0.028f, (float)Math.Sin(a) * 0.045f);
                        Leafage.Bloom(m, Vector3.Zero, p, face + new Vector3((float)Math.Cos(a), 0f, (float)Math.Sin(a)) * 0.35f, 8 + (seed + k) % 2, 0.72f, tint, 0.9f, a);
                    }
                    break;
                case FlowerKind.Lavender:   // bông dài: 2 lá cỏ tím chéo nhau
                    Blade(m, SceneryMat.Grass, Vector3.Zero, lean, h, 0.01f, 0.25f, stem, stemTip);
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

        private static void Bud(MeshData m, Vector3 c, float r, Vector4 col)
        {
            var local = new MeshData();
            Shapes.Ico(local, SceneryMat.Grass, Matrix4x4.Identity, new Vector3(r, r * 0.8f, r), 0, null, Shapes.Flat(Pal.WithA(col, 0.7f)));
            m.Append(local, Matrix4x4.CreateTranslation(c));
        }

        /// <summary>Khóm lau sậy bờ hồ (22/12: thẻ lá có ảnh): lá dài cong ra ngoài + bông nến nâu, vài bông nến khối thật ở giữa cho dày.</summary>
        public static MeshData Reeds(int seed, float height = 0.9f)
        {
            var m = new MeshData("Reeds" + seed);
            var rnd = new SceneryRng(seed * 53 + 7);
            Leafage.Fan(m, Vector3.Zero, rnd, LeafCell.Reeds, height * 0.8f, height, 4, 0.3f, LeafCell.Tint(rnd.Range(0.92f, 1.1f), rnd.Range(0.94f, 1.06f), 0.9f), 1f, 0.07f);
            for (int k = 0; k < 2; k++)
            {
                float a = Rand(seed, k, 47) * 6.28f, d = 0.03f + Rand(seed, k, 48) * 0.09f;
                var root = new Vector3((float)Math.Cos(a) * d, 0f, (float)Math.Sin(a) * d);
                float h = height * (0.92f + 0.22f * Rand(seed, k, 49));
                var stem = new List<Vector3> { root, root + new Vector3(0.02f, h * 0.5f, 0.01f), root + new Vector3(0.04f, h, 0.02f) };
                Stalk(m, stem, 0.006f, 0.004f, 0f, 0.7f, 0.9f);
                var head = new List<Vector3> { stem[2] - new Vector3(0f, 0.15f, 0f), stem[2] - new Vector3(0f, 0.02f, 0f) };
                Shapes.Tube(m, SceneryMat.Grass, head, new[] { 0.018f, 0.016f }, 5, Shapes.Flat(Pal.Hex("#6B4428")), capStart: true, capEnd: true, windBase: 0.6f, windTip: 0.7f);
            }
            return m;
        }

        /// <summary>Cọng cây thủy sinh: ống 3 cạnh lấy màu từ giữa lá sen trong ảnh lá, lay cùng nhịp với lá (chung vật liệu Foliage).</summary>
        internal static void Stalk(MeshData m, List<Vector3> path, float r0, float r1, float wind0, float wind1, float tint)
        {
            var radii = new float[path.Count];
            for (int i = 0; i < radii.Length; i++) radii[i] = Lerp(r0, r1, i / (float)(radii.Length - 1));
            var local = new MeshData();
            Shapes.Tube(local, SceneryMat.Foliage, path, radii, 3, Shapes.Flat(LeafCell.Tint(tint)), windBase: wind0, windTip: wind1);
            for (int i = 0; i < local.VertexCount; i++) local.Uv[i] = LeafCell.At(LeafCell.LotusLeaf, 0.5f, 0.3f);
            m.Append(local, Matrix4x4.Identity);
        }

        /// <summary>
        /// Lá súng nổi trên mặt nước (gốc ở tâm lá, mặt lá sát y = 0): lá có gân, khía chữ V, vài lá già ngả nâu vàng. `flower` = có bông súng cánh nhọn.
        /// </summary>
        public static MeshData LilyPad(int seed, float radius, bool flower)
        {
            var m = new MeshData("Lily" + seed);
            float age = Rand(seed, 1, 51), v = Rand(seed, 3, 51);
            Vector4 tint = age > 0.84f ? LeafCell.Tint(1.5f, 1.02f, 0.62f) : LeafCell.Tint(0.82f + 0.3f * v, 0.86f + 0.18f * v, 0.9f);
            Leafage.Pad(m, Matrix4x4.CreateTranslation(0f, 0.014f + 0.004f * v, 0f), radius, LeafCell.LilyPad, tint, 0f, 0.05f, 0f, seed);
            if (flower)
            {
                Vector4 petal = Rand(seed, 2, 51) > 0.5f ? Pal.Hex("#F4B9D0") : Pal.Hex("#FBF7F2");
                WaterLily(m, new Vector3(radius * 0.2f, 0.022f, -radius * 0.15f), 0.075f, petal, seed);
            }
            return m;
        }

        /// <summary>Bông súng nổi: 3 vòng cánh nhọn xòe như sao, nhị vàng.</summary>
        private static void WaterLily(MeshData m, Vector3 c, float size, Vector4 petal, int seed)
        {
            Vector4 root = Pal.Lerp(petal, Pal.Hex("#FFF7E0"), 0.6f), tip = Pal.Mul(petal, 1.03f);
            LotusPetals(m, c, 8, size, size * 0.4f, 0.35f, root, tip, seed, 0f, 0f, 0f);
            LotusPetals(m, c + new Vector3(0f, size * 0.08f, 0f), 7, size * 0.86f, size * 0.36f, 0.95f, root, tip, seed + 3, 0.5f, 0f, 0f);
            LotusPetals(m, c + new Vector3(0f, size * 0.14f, 0f), 5, size * 0.62f, size * 0.3f, 2f, root, petal, seed + 7, 0.2f, 0f, 0f);
            Bud(m, c + new Vector3(0f, size * 0.24f, 0f), size * 0.2f, Pal.Hex("#F6C83A"));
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
            float hue = Rand(seed, 1, 71);
            Vector4 leaf = LeafCell.Tint(0.84f + 0.24f * hue, 0.9f + 0.12f * hue, 0.88f);
            // lá nổi
            int floats = 5 + (int)(Rand(seed, 2, 71) * 3);
            for (int k = 0; k < floats; k++)
            {
                float a = k * 2f * Pi / floats + (Rand(seed, k, 72) - 0.5f) * 0.7f;
                float d = (0.16f + 0.3f * Rand(seed, k, 73)) * scale;
                float r = (0.1f + 0.07f * Rand(seed, k, 74)) * scale;
                var c = new Vector3((float)Math.Cos(a) * d, 0.013f + k * 0.0012f, (float)Math.Sin(a) * d);
                Leafage.Pad(m, Matrix4x4.CreateRotationY(Rand(seed, k, 75) * 6.28f) * Matrix4x4.CreateTranslation(c), r, LeafCell.LotusLeaf, Pal.Mul(leaf, 0.86f + 0.2f * Rand(seed, k, 89)), 0f, 0.06f, 0f, seed + k);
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
                Stalk(m, stem, 0.008f * scale, 0.006f * scale, 0f, 0.6f, 0.85f);
                float r = (0.11f + 0.05f * Rand(seed, k, 79)) * scale;
                Matrix4x4 tilt = Matrix4x4.CreateRotationY(Rand(seed, k, 80) * 6.28f) * Matrix4x4.CreateFromAxisAngle(Vector3.Normalize(new Vector3(-lean.Z, 0f, lean.X)), 0.35f + 0.25f * Rand(seed, k, 81));
                Leafage.Pad(m, tilt * Matrix4x4.CreateTranslation(tip), r * 1.12f, LeafCell.LotusLeaf, Pal.Mul(leaf, 1.02f + 0.12f * Rand(seed, k, 90)), 0.3f, 0.16f, 0.6f, seed + 20 + k);
            }
            // bông sen nở
            int flowers = 1 + (Rand(seed, 4, 71) > 0.45f ? 1 : 0);
            for (int k = 0; k < flowers; k++)
            {
                FlowerStem(seed, k, scale, out Vector3 root, out Vector3 head);
                float h = head.Y;
                // cọng hoa không lay gió khi bông dựng riêng (bông riêng không lay theo → cọng lay sẽ lệch khỏi bông)
                var stem = new List<Vector3> { root, root + new Vector3(0f, h * 0.6f, 0f), head };
                Stalk(m, stem, 0.007f * scale, 0.005f * scale, 0f, liveFlowers ? 0f : 0.45f, 0.95f);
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
                Stalk(m, stem, 0.006f * scale, 0.0045f * scale, 0f, 0.5f, 0.95f);
                float br = 0.024f * scale;
                var prof = new[] { new Vector2(0.004f * scale, 0f), new Vector2(br * 0.95f, br * 0.9f), new Vector2(br * 0.85f, br * 1.9f), new Vector2(br * 0.35f, br * 2.8f), new Vector2(0.0005f, br * 3.3f) };
                var local = new MeshData();
                Vector4 baseC = Pal.Hex("#E9D8C8"), tipC = Pal.Hex("#E6588C");
                Shapes.Lathe(local, SceneryMat.Grass, Matrix4x4.Identity, prof, 7, (p, n) => Pal.WithA(Pal.Lerp(baseC, tipC, Clamp01(p.Y / (br * 3.3f) * 1.3f - 0.15f)), 0.5f));
                m.Append(local, Matrix4x4.CreateTranslation(top));
            }
            return m;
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

        /// <summary>
        /// 1 khóm cây thấp dựng bằng thẻ lá có ảnh (16–60 tam giác): đứng thành luống dọc rào, lối đi, quanh gốc cây, khe đá. Gốc ở mặt đất.
        /// Cỡ 1: oải hương cao ~0,42 m, hoa đồng nội ~0,4 m, cỏ bông ~0,55 m, dương xỉ / ngọc trâm rộng ~0,7 m, thảm cánh hoa / lá rụng rộng 1,1 m.
        /// </summary>
        public static MeshData Clump(ClumpKind kind, int seed, float scale = 1f, Vector4? tint = null, bool low = false)
        {
            var m = new MeshData("Clump_" + kind + seed);
            var rnd = new SceneryRng(seed * 71 + 5 + (int)kind * 13);
            Vector4 t = tint ?? LeafCell.Tint(rnd.Range(0.95f, 1.08f), rnd.Range(0.95f, 1.05f), rnd.Range(0.94f, 1.06f));
            switch (kind)
            {
                case ClumpKind.Lavender: Leafage.Fan(m, Vector3.Zero, rnd, LeafCell.Lavender, 0.46f * scale, 0.42f * scale, 5, 0.42f, t, 0.8f, 0.06f * scale); break;
                case ClumpKind.Meadow: Meadow(m, rnd, seed / 4 % 4, scale, t); break;
                case ClumpKind.Wild: Leafage.Fan(m, Vector3.Zero, rnd, LeafCell.Wild, 0.62f * scale, 0.55f * scale, 4, 0.36f, t, 1f, 0.06f * scale); break;
                case ClumpKind.Fern: Leafage.Fern(m, Vector3.Zero, rnd, 0.42f * scale, low ? 6 : 7, t, low); break;
                case ClumpKind.Hosta: Leafage.Hosta(m, Vector3.Zero, rnd, 0.32f * scale, low ? 7 : 9, rnd.Chance(0.4f), t, low); break;
                case ClumpKind.Petals:
                case ClumpKind.Leaves: Litter(m, rnd, kind == ClumpKind.Petals ? LeafCell.Petals : LeafCell.Fallen, 0.55f * scale, kind == ClumpKind.Petals ? t : Pal.Mul(LeafCell.Tint(0.78f, 0.74f, 0.7f), rnd.Range(0.85f, 1.05f))); break;
                default: Wild(m, kind, rnd, seed / 4 % 4, scale, t, low); break;
            }
            return m;
        }

        // mỗi bảng = 1 kiểu đám hoa: cánh bướm hồng, cúc trắng + mao lương, xanh tím, anh túc
        private static readonly int[][] MeadowMix =
        {
            new[] { 0, 1, 3, 0, 2, 1, 5, 3 }, new[] { 4, 6, 5, 12, 7, 4, 13, 6 }, new[] { 8, 10, 9, 11, 5, 8, 10, 7 }, new[] { 14, 15, 4, 14, 8, 15, 6, 12 },
        };

        /// <summary>Khóm hoa đồng nội: nền lá mảnh + 9–12 bông có cọng, cao ở giữa, ngả dần ra ngoài.</summary>
        private static void Meadow(MeshData m, SceneryRng rnd, int mix, float scale, Vector4 tint)
        {
            Leafage.Fan(m, Vector3.Zero, rnd, LeafCell.Blades, 0.44f * scale, 0.24f * scale, 3, 0.55f, Pal.Mul(LeafCell.Tint(0.95f, 1.05f, 0.8f), 1f), 0.5f, 0.05f * scale);
            int n = 9 + rnd.Int(4);
            float a0 = rnd.Range(0f, 2f * Pi);
            for (int k = 0; k < n; k++)
            {
                float a = a0 + k * 2.39996f, d = (float)Math.Sqrt((k + 0.4f) / n) * 0.23f * scale;
                var o = new Vector3((float)Math.Cos(a), 0f, (float)Math.Sin(a));
                float h = (0.38f - 0.55f * d / scale + rnd.Range(-0.05f, 0.04f)) * scale;
                Vector3 face = new Vector3(rnd.Range(-0.3f, 0.3f), 1f, rnd.Range(-0.45f, 0.15f)) + o * (d / scale * 1.6f);
                Leafage.Bloom(m, o * (d * 0.35f), o * d + new Vector3(0f, h, 0f), face, MeadowMix[mix][rnd.Int(8)], rnd.Range(0.85f, 1.15f) * (0.4f + 0.6f * scale), tint, 0.85f, rnd.Range(0f, 6.28f));
            }
        }

        /// <summary>Thảm cánh hoa / lá rụng: 3 tấm ảnh nhỏ xoay lệch nhau nằm trên ngọn cỏ, mỏng dần ra mép.</summary>
        private static void Litter(MeshData m, SceneryRng rnd, Vector4 cell, float r, Vector4 tint)
        {
            for (int k = 0; k < 3; k++)
            {
                float a = rnd.Range(0f, 2f * Pi), half = r * rnd.Range(0.55f, 0.72f), at = rnd.Range(0f, 2f * Pi), d = k == 0 ? 0f : r * 0.42f;
                var c = new Vector3((float)Math.Cos(at) * d, 0.03f + k * 0.006f, (float)Math.Sin(at) * d);
                Vector3 x = new Vector3((float)Math.Cos(a), 0f, (float)Math.Sin(a)) * half, z = new Vector3(-(float)Math.Sin(a), 0f, (float)Math.Cos(a)) * half;
                Vector4 col = Pal.Mul(tint, rnd.Range(0.92f, 1.06f));
                int i0 = m.AddVertex(c - x - z, Vector3.UnitY, col, LeafCell.At(cell, 0f, 0f));
                int i1 = m.AddVertex(c - x + z, Vector3.UnitY, col, LeafCell.At(cell, 0f, 1f));
                int i2 = m.AddVertex(c + x + z, Vector3.UnitY, col, LeafCell.At(cell, 1f, 1f));
                int i3 = m.AddVertex(c + x - z, Vector3.UnitY, col, LeafCell.At(cell, 1f, 0f));
                m.AddQuad(m.LeafMat, i0, i1, i2, i3);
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
