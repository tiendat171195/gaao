using System;
using System.Numerics;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    /// <summary>
    /// Cây rau dựng bằng code (23/12, C# thuần) từ ảnh lá thật, lay theo gió: việt quất, dâu tây, cà rốt.
    /// Thay các model cũ bị vỡ hình lúc giảm lưới (lá thành mảnh tam giác to như giấy gấp). Gốc ở mặt luống, đơn vị mét.
    /// 25/12: mỗi loại 5 dáng khác hẳn nhau theo <see cref="PlotStage"/>: cây con (ít lá) → cây lớn → ra hoa → quả non còn xanh → chín.
    /// </summary>
    public static class CropGen
    {
        /// <summary>Bụi việt quất cao ~0,4 m: 5 cành gỗ mảnh + tán lá; đang lớn có hoa chuông trắng, chín thì trĩu chùm quả xanh tím phủ phấn, lẫn vài quả còn hồng.</summary>
        public static MeshData Blueberry(int seed, PlotStage stage)
        {
            bool ripe = stage == PlotStage.Ripe, young = stage == PlotStage.Young;
            var m = new MeshData("Blueberry" + stage);
            var rnd = new SceneryRng(seed * 23 + 5);
            Vector4 wood = Pal.Hex("#6E533B");
            for (int k = 0; k < (young ? 3 : 5); k++)
            {
                float a = k * (young ? 2.0944f : 1.2566f) + rnd.Range(-0.25f, 0.25f), lean = k == 0 ? 0.015f : rnd.Range(0.08f, 0.13f), h = k == 0 ? 0.33f : rnd.Range(0.22f, 0.29f);
                var o = new Vector3((float)Math.Cos(a), 0f, (float)Math.Sin(a));
                Shapes.Tube(m, SceneryMat.Solid, new[] { o * 0.012f - new Vector3(0f, 0.02f, 0f), o * (lean * 0.4f) + new Vector3(0f, h * 0.5f, 0f), o * lean + new Vector3(0f, h, 0f) },
                            new[] { 0.011f, 0.008f, 0.005f }, 4, Shapes.Flat(wood), capEnd: false, windTip: 0.3f, extra: new Vector4(0f, 0f, 0.9f, 0f));
            }
            // tán: ít thẻ lá TO (lá thật dài ~4 cm so với bụi 40 cm), mỗi cành 1 chòm cao thấp lệch nhau nên bụi không tròn vo
            var c = new Vector3(0f, 0.22f, 0f);
            var core = new Vector3(0f, 0.08f, 0f);
            int leaves = young ? 6 : stage == PlotStage.Growing ? 10 : 12;
            for (int i = 0; i < leaves; i++)
            {
                Vector3 d = Around(i, leaves, 1.3f, rnd);
                float r = rnd.Range(0.045f, 0.105f);
                Vector4 tint = i % 5 == 3 ? LeafCell.Tint(1.42f, 1.0f, 0.82f) : LeafCell.Tint(1.0f, 1.1f, 0.98f);   // lá non ngả đỏ như việt quất thật
                DressingGen.Card(m, c + d * r + new Vector3(0f, rnd.Range(-0.02f, 0.05f), 0f), Vector3.Normalize(d + rnd.InSphere() * 0.35f), rnd.Range(0.115f, 0.155f), LeafCell.Small,
                                 Pal.Mul(tint, (0.72f + 0.34f * (d.Y * 0.5f + 0.5f)) * rnd.Range(0.92f, 1.08f)), core, rnd.Range(0f, 6.28f), 0.35f);
            }
            if (young || stage == PlotStage.Growing) return m;   // chưa tới tuổi ra hoa
            if (stage == PlotStage.Bloom)
            {
                for (int i = 0; i < 12; i++)   // hoa chuông trắng
                {
                    Vector3 d = Around(i, 12, 1.1f, rnd), p = c + d * new Vector3(0.16f, 0.15f, 0.16f);
                    Leafage.Bloom(m, c + d * 0.12f, p, d + new Vector3(0f, 0.3f, 0f), i % 2 == 0 ? 3 : 7, 0.5f, LeafCell.Tint(1.16f), 0.3f, i * 1.3f, stem: false);
                }
                return m;
            }
            Vector4 berry = Pal.Hex("#2C3872"), dusty = Pal.Hex("#7383BA"), rosy = Pal.Hex("#99506A"), green = Pal.Hex("#9DB96A");
            for (int g = 0; g < 8; g++)
            {
                Vector3 d = Around(g, 8, 1.15f, rnd), at = c + d * new Vector3(0.142f, 0.125f, 0.142f);
                Vector3 side = Vector3.Normalize(Vector3.Cross(d, Math.Abs(d.Y) < 0.9f ? Vector3.UnitY : Vector3.UnitX)), up = Vector3.Cross(side, d);
                for (int b = 0; b < (ripe ? 5 : 4); b++)
                {
                    float a = b * 2.4f + g, r = b == 0 ? 0f : 0.022f, size = rnd.Range(0.0145f, 0.0185f) * (ripe ? 1f : 0.82f);
                    Vector3 p = at + (side * (float)Math.Cos(a) + up * (float)Math.Sin(a)) * r + d * (b == 0 ? 0.012f : 0f) - new Vector3(0f, 0.012f * (b % 3), 0f);
                    Vector4 skin = !ripe ? Pal.Mul((b + g) % 3 == 0 ? rosy : green, rnd.Range(0.94f, 1.1f)) : b == 4 && g % 3 == 0 ? rosy : Pal.Mul(berry, rnd.Range(0.86f, 1.12f));
                    Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(p), new Vector3(size, size * 0.94f, size), 0, null,
                               (q, n) => Pal.WithA(Pal.Lerp(skin, dusty, (ripe ? 0.42f : 0.1f) * Smooth(0.1f, 1f, n.Y)), 0.35f), smooth: true, extra: new Vector4(0.12f, 0f, 0f, 0f));
                }
            }
            return m;
        }

        /// <summary>
        /// Khóm dâu tây rộng ~0,36 m: lá chét ba nổi gân, cuống tỏa quanh gốc; đang lớn có hoa trắng nhụy vàng, chín thì quả đỏ rủ quanh khóm, lẫn 1–2 quả còn xanh.
        /// </summary>
        public static MeshData Strawberry(int seed, PlotStage stage)
        {
            bool ripe = stage == PlotStage.Ripe, small = stage == PlotStage.Fruiting;
            var m = new MeshData("Strawberry" + stage);
            var rnd = new SceneryRng(seed * 29 + 11);
            float a0 = rnd.Range(0f, 2f * Pi);
            int leaves = stage == PlotStage.Young ? 5 : stage == PlotStage.Growing ? 9 : 13;
            const float big = 1.22f;
            for (int k = 0; k < leaves; k++)
            {
                float a = a0 + k * 2.39996f + rnd.Range(-0.2f, 0.2f), inner = k / (float)leaves;   // lá mọc sau đứng thẳng ở giữa
                var o = new Vector3((float)Math.Cos(a), 0f, (float)Math.Sin(a));
                Vector3 knee = o * (big * Lerp(0.115f, 0.03f, inner) * rnd.Range(0.9f, 1.1f)) + new Vector3(0f, big * Lerp(0.075f, 0.175f, inner) * rnd.Range(0.9f, 1.1f), 0f);
                Stalk(m, o * 0.012f, knee, 0.0042f, 0.3f);
                Vector4 tint = Pal.Mul(Pal.Vary(LeafCell.Tint(1.12f, 1.2f, 0.62f), rnd.Range(-1f, 1f), 0.04f, 0.1f), 0.8f + 0.28f * inner);
                for (int q = -1; q <= 1; q++)
                {
                    float b = a + q * 1.18f, len = big * 0.073f * (q == 0 ? 1.08f : 0.95f) * rnd.Range(0.92f, 1.08f) * (1f - 0.18f * inner);
                    var d = new Vector3((float)Math.Cos(b), 0f, (float)Math.Sin(b));
                    float droop = Lerp(-0.34f, 0.12f, inner);   // lá ngoài rủ xuống, lá giữa ngửa lên
                    var path = new[] { knee, knee + d * (len * 0.5f) + new Vector3(0f, len * (0.5f * droop + 0.14f), 0f), knee + d * len + new Vector3(0f, len * droop, 0f) };
                    Leafage.Ribbon(m, path, new Vector3(-d.Z, 0f, d.X), len * 1.12f, LeafletCell, Pal.Mul(tint, 0.72f), tint, 0.3f, 0.5f, Vector3.UnitY, 0.3f);
                }
            }
            for (int i = 0; i < (ripe ? 1 : small ? 2 : stage == PlotStage.Bloom ? 6 : 0); i++)   // hoa trắng nhụy vàng vươn khỏi tán lá
            {
                float a = a0 + 0.7f + i * (small ? 3.1f : 1.05f);
                Vector3 o = new Vector3((float)Math.Cos(a), 0f, (float)Math.Sin(a)), top = o * rnd.Range(0.07f, 0.13f) + new Vector3(0f, rnd.Range(0.2f, 0.235f), 0f);
                Leafage.Bloom(m, o * 0.02f + new Vector3(0f, 0.05f, 0f), top, o * 0.4f + Vector3.UnitY, 3, 0.46f, LeafCell.Tint(1.14f, 1.16f, 1.12f), 0.4f, i * 1.3f);
            }
            if (!ripe && !small) return m;
            Vector4 red = Pal.Hex("#C81E2A"), deep = Pal.Hex("#A3121F"), pale = Pal.Hex("#E9B79A"), green = Pal.Hex("#C9CF94");
            for (int i = 0; i < 10; i++)
            {
                if (small && i % 4 == 3) continue;   // quả non: ít quả hơn, nhỏ, trắng xanh
                float a = a0 + i * 0.6283f + rnd.Range(-0.16f, 0.16f), r = i % 2 == 0 ? rnd.Range(0.175f, 0.2f) : rnd.Range(0.13f, 0.15f), size = rnd.Range(1.35f, 1.65f);
                bool raw = small || i == 6;
                var o = new Vector3((float)Math.Cos(a), 0f, (float)Math.Sin(a));
                Vector3 at = o * r + new Vector3(0f, i % 2 == 0 ? 0.062f + rnd.Range(-0.006f, 0.014f) : rnd.Range(0.12f, 0.155f), 0f);   // vòng ngoài nằm sát đất, vòng trong treo ngang tán lá
                Stalk(m, o * 0.02f + new Vector3(0f, 0.07f, 0f), at + new Vector3(0f, 0.03f, 0f), 0.0035f, 0.1f);
                Matrix4x4 xf = Matrix4x4.CreateScale(raw ? size * 0.7f : size) * Matrix4x4.CreateRotationZ(rnd.Range(-0.5f, 0.1f)) * Matrix4x4.CreateRotationY(-a) * Matrix4x4.CreateTranslation(at);
                Berry(m, xf, raw ? green : red, raw ? green : deep, pale);
            }
            return m;
        }

        /// <summary>Quả dâu: thân hình tim ngược có hạt lấm tấm, vai nhạt màu, đài lá xanh xoè trên cuống.</summary>
        private static void Berry(MeshData m, Matrix4x4 xf, Vector4 skin, Vector4 tip, Vector4 shoulder)
        {
            var profile = new[] { new Vector2(0.001f, -0.04f), new Vector2(0.011f, -0.032f), new Vector2(0.0205f, -0.013f), new Vector2(0.0235f, 0.004f), new Vector2(0.018f, 0.0155f), new Vector2(0.004f, 0.019f) };
            Shapes.Lathe(m, SceneryMat.Solid, xf, profile, 8, (p, n) => Pal.WithA(Pal.Lerp(Pal.Lerp(tip, skin, Smooth(-0.04f, -0.008f, p.Y)), shoulder, 0.55f * Smooth(0.009f, 0.018f, p.Y)), 0f),
                         new Vector4(0.42f, 0f, 0f, 0.35f));
            Vector4 leaf = Pal.Hex("#5C8A34");
            for (int k = 0; k < 6; k++)
            {
                float a = k * 1.0472f;
                Vector3 d = new Vector3((float)Math.Cos(a), 0f, (float)Math.Sin(a)), side = new Vector3(-d.Z, 0f, d.X);
                Vector3 n = Vector3.Normalize(Vector3.TransformNormal(Vector3.UnitY + d * 0.3f, xf));
                int i0 = m.AddVertex(Vector3.Transform(new Vector3(0f, 0.0215f, 0f) - side * 0.006f, xf), n, leaf, default, new Vector4(0.05f, 0f, 0f, 0f));
                int i1 = m.AddVertex(Vector3.Transform(new Vector3(0f, 0.0215f, 0f) + side * 0.006f, xf), n, leaf, default, new Vector4(0.05f, 0f, 0f, 0f));
                int i2 = m.AddVertex(Vector3.Transform(d * 0.025f + new Vector3(0f, 0.017f, 0f), xf), n, Pal.Mul(leaf, 1.2f), default, new Vector4(0.05f, 0f, 0f, 0f));
                m.AddTri(SceneryMat.Solid, i0, i1, i2);
            }
        }

        /// <summary>Khóm cà rốt cao ~0,28 m: lá xẻ nhỏ như lông chim, mọc chụm rồi xoè; chín thì vai củ cam nhô khỏi đất.</summary>
        public static MeshData Carrot(int seed, PlotStage stage)
        {
            bool ripe = stage == PlotStage.Ripe, root = ripe || stage == PlotStage.Fruiting;
            var m = new MeshData("Carrot" + stage);
            var rnd = new SceneryRng(seed * 37 + 3);
            float a0 = rnd.Range(0f, 2f * Pi), crown = ripe ? 0.04f : root ? 0.016f : 0.004f;
            int fronds = stage == PlotStage.Young ? 3 : stage == PlotStage.Growing ? 6 : 9;
            for (int k = 0; k < fronds; k++)
            {
                float a = a0 + k * 2.39996f + rnd.Range(-0.25f, 0.25f), inner = k / (float)fronds;
                float len = (stage >= PlotStage.Bloom ? 0.36f : 0.31f) * rnd.Range(0.88f, 1.1f), lean = Lerp(0.78f, 0.16f, inner);   // lá ngoài ngả, lá giữa đứng
                var o = new Vector3((float)Math.Cos(a), 0f, (float)Math.Sin(a));
                Vector3 At(float t) => o * (0.008f + len * lean * (0.35f * t + 0.65f * t * t)) + new Vector3(0f, crown + len * (1.02f * t - (0.18f + 0.42f * lean) * t * t), 0f);
                Vector4 tint = Pal.Mul(Pal.Vary(LeafCell.Tint(1.02f, 1.08f, 0.86f), rnd.Range(-1f, 1f), 0.04f, 0.1f), 0.8f + 0.3f * inner);
                var path = new[] { At(0f), At(0.33f), At(0.56f), At(0.78f), At(1f) };
                Leafage.Ribbon(m, path, new Vector3(-o.Z, 0f, o.X), len * 0.62f, LeafCell.CarrotLeaf(k % 2 == 1), Pal.Mul(tint, 0.62f), tint, 0f, 0.9f, Vector3.UnitY, 0.26f);
            }
            if (!root) return m;
            float big = ripe ? 1f : 0.62f;   // củ đang to: mới nhô một chút vai cam
            Vector4 orange = Pal.Hex("#E07424"), dusk = Pal.Hex("#B4531B"), top = Pal.Hex("#7E7A3A");
            var profile = new[] { new Vector2(0.041f, -0.05f), new Vector2(0.047f, 0.004f), new Vector2(0.043f, 0.029f), new Vector2(0.027f, 0.042f), new Vector2(0.003f, 0.045f) };
            Shapes.Lathe(m, SceneryMat.Solid, Matrix4x4.CreateScale(big) * Matrix4x4.CreateRotationZ(rnd.Range(-0.12f, 0.12f)), profile, 10, (p, n) => Pal.WithA(Pal.Lerp(Pal.Lerp(dusk, orange, Smooth(-0.02f, 0.006f, p.Y)), top, Smooth(0.034f, 0.044f, p.Y)), 0f),
                         new Vector4(0.24f, 0f, 0.35f, 0.15f));
            return m;
        }

        /// <summary>Phần phiến lá (không cuống) của lá ngọc trâm xanh: lá trái xoan nổi gân, nhuộm lại làm lá chét dâu tây.</summary>
        private static readonly Vector4 LeafletCell = new Vector4(0.13f, 0.527f, 0.2445f, 0.742f);

        /// <summary>Cuống lá mảnh từ `a` tới `b` (2 tam giác, 2 mặt).</summary>
        private static void Stalk(MeshData m, Vector3 a, Vector3 b, float width, float wind)
        {
            Vector3 w = Vector3.Cross(b - a, Vector3.UnitX + Vector3.UnitZ * 0.6f);
            w = w.LengthSquared() > 1e-10f ? Vector3.Normalize(w) * (width * 0.5f) : Vector3.UnitX * (width * 0.5f);
            Vector2 uv = LeafCell.At(LeafCell.LotusLeaf, 0.5f, 0.28f);
            Vector4 c0 = Pal.WithA(LeafCell.Tint(0.8f, 0.78f, 0.6f), 0f), c1 = Pal.WithA(LeafCell.Tint(1.1f, 1.15f, 0.8f), wind);
            int i0 = m.AddVertex(a - w, Vector3.UnitY, c0, uv), i1 = m.AddVertex(a + w, Vector3.UnitY, c0, uv);
            int i2 = m.AddVertex(b + w * 0.7f, Vector3.UnitY, c1, uv), i3 = m.AddVertex(b - w * 0.7f, Vector3.UnitY, c1, uv);
            m.AddQuad(SceneryMat.Foliage, i0, i1, i2, i3);
        }

        /// <summary>Hướng thứ i trong n hướng rải đều trên mặt cầu, từ đỉnh xuống (`span` 1 = nửa trên, 2 = cả cầu), lệch ngẫu nhiên chút.</summary>
        private static Vector3 Around(int i, int n, float span, SceneryRng rnd)
        {
            float y = 1f - (i + 0.5f) / n * span, r = (float)Math.Sqrt(Math.Max(0f, 1f - y * y)), a = i * 2.39996f + rnd.Range(-0.25f, 0.25f);
            return new Vector3((float)Math.Cos(a) * r, y, (float)Math.Sin(a) * r);
        }
    }
}
