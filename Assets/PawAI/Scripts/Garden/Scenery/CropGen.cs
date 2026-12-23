using System;
using System.Numerics;
using Noise3 = PawAI.Pet.Noise;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    /// <summary>
    /// Cây rau dựng bằng code (23/12, C# thuần): bụi việt quất lá thật (ảnh lá trái xoan, lay theo gió) và ụ đất vừa gieo hạt.
    /// Thay 3 model cũ bị vỡ hình (lá thành mảnh tam giác, ụ đất thủng lỗ). Gốc ở mặt luống, đơn vị mét.
    /// </summary>
    public static class CropGen
    {
        /// <summary>Bụi việt quất cao ~0,4 m: 5 cành gỗ mảnh + tán lá; đang lớn có hoa chuông trắng, chín thì trĩu chùm quả xanh tím phủ phấn, lẫn vài quả còn hồng.</summary>
        public static MeshData Blueberry(int seed, bool ripe)
        {
            var m = new MeshData(ripe ? "BlueberryRipe" : "Blueberry");
            var rnd = new SceneryRng(seed * 23 + 5);
            Vector4 wood = Pal.Hex("#6E533B");
            for (int k = 0; k < 5; k++)
            {
                float a = k * 1.2566f + rnd.Range(-0.25f, 0.25f), lean = k == 0 ? 0.015f : rnd.Range(0.08f, 0.13f), h = k == 0 ? 0.33f : rnd.Range(0.22f, 0.29f);
                var o = new Vector3((float)Math.Cos(a), 0f, (float)Math.Sin(a));
                Shapes.Tube(m, SceneryMat.Solid, new[] { o * 0.012f - new Vector3(0f, 0.02f, 0f), o * (lean * 0.4f) + new Vector3(0f, h * 0.5f, 0f), o * lean + new Vector3(0f, h, 0f) },
                            new[] { 0.011f, 0.008f, 0.005f }, 4, Shapes.Flat(wood), capEnd: false, windTip: 0.3f, extra: new Vector4(0f, 0f, 0.9f, 0f));
            }
            // tán: ít thẻ lá TO (lá thật dài ~4 cm so với bụi 40 cm), mỗi cành 1 chòm cao thấp lệch nhau nên bụi không tròn vo
            var c = new Vector3(0f, 0.22f, 0f);
            var core = new Vector3(0f, 0.08f, 0f);
            const int leaves = 12;
            for (int i = 0; i < leaves; i++)
            {
                Vector3 d = Around(i, leaves, 1.3f, rnd);
                float r = rnd.Range(0.045f, 0.105f);
                Vector4 tint = i % 5 == 3 ? LeafCell.Tint(1.42f, 1.0f, 0.82f) : LeafCell.Tint(1.0f, 1.1f, 0.98f);   // lá non ngả đỏ như việt quất thật
                DressingGen.Card(m, c + d * r + new Vector3(0f, rnd.Range(-0.02f, 0.05f), 0f), Vector3.Normalize(d + rnd.InSphere() * 0.35f), rnd.Range(0.115f, 0.155f), LeafCell.Small,
                                 Pal.Mul(tint, (0.72f + 0.34f * (d.Y * 0.5f + 0.5f)) * rnd.Range(0.92f, 1.08f)), core, rnd.Range(0f, 6.28f), 0.35f);
            }
            if (!ripe)
            {
                for (int i = 0; i < 9; i++)   // hoa chuông trắng
                {
                    Vector3 d = Around(i, 9, 1.1f, rnd), p = c + d * new Vector3(0.16f, 0.15f, 0.16f);
                    Leafage.Bloom(m, c + d * 0.12f, p, d + new Vector3(0f, 0.3f, 0f), i % 2 == 0 ? 3 : 7, 0.42f, LeafCell.Tint(1.08f), 0.3f, i * 1.3f, stem: false);
                }
                return m;
            }
            Vector4 berry = Pal.Hex("#2C3872"), dusty = Pal.Hex("#7383BA"), young = Pal.Hex("#99506A");
            for (int g = 0; g < 8; g++)
            {
                Vector3 d = Around(g, 8, 1.15f, rnd), at = c + d * new Vector3(0.142f, 0.125f, 0.142f);
                Vector3 side = Vector3.Normalize(Vector3.Cross(d, Math.Abs(d.Y) < 0.9f ? Vector3.UnitY : Vector3.UnitX)), up = Vector3.Cross(side, d);
                for (int b = 0; b < 5; b++)
                {
                    float a = b * 2.4f + g, r = b == 0 ? 0f : 0.022f, size = rnd.Range(0.0145f, 0.0185f);
                    Vector3 p = at + (side * (float)Math.Cos(a) + up * (float)Math.Sin(a)) * r + d * (b == 0 ? 0.012f : 0f) - new Vector3(0f, 0.012f * (b % 3), 0f);
                    Vector4 skin = b == 4 && g % 3 == 0 ? young : Pal.Mul(berry, rnd.Range(0.86f, 1.12f));
                    Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(p), new Vector3(size, size * 0.94f, size), 0, null,
                               (q, n) => Pal.WithA(Pal.Lerp(skin, dusty, 0.42f * Smooth(0.1f, 1f, n.Y)), 0.35f), smooth: true, extra: new Vector4(0.12f, 0f, 0f, 0f));
                }
            }
            return m;
        }

        /// <summary>Ụ đất tơi vừa vun (~32 cm), giữa lõm có mấy hạt giống, quanh rìa vương vài cục đất vỡ.</summary>
        public static MeshData SeedHole(int seed)
        {
            var m = new MeshData("SeedHole");
            var rnd = new SceneryRng(seed * 31 + 7);
            var off = new Vector3(seed * 1.9f, 4.1f, seed * 0.7f);
            Vector4 soil = Pal.Hex("#553823");
            var profile = new[] { new Vector2(0.168f, -0.03f), new Vector2(0.125f, 0.026f), new Vector2(0.078f, 0.052f), new Vector2(0.045f, 0.04f), new Vector2(0.002f, 0.022f) };
            Shapes.Lathe(m, SceneryMat.Solid, Matrix4x4.Identity, profile, 12, (p, n) => soil, new Vector4(0.02f, 0f, 0f, 0.35f));
            for (int i = 0; i < m.VertexCount; i++)
            {
                Vector3 p = m.Pos[i];
                float r = (float)Math.Sqrt(p.X * p.X + p.Z * p.Z), n = Noise3.Fbm(new Vector3(p.X, 0f, p.Z) * 21f + off, 2);
                m.Pos[i] = new Vector3(p.X * (0.88f + 0.24f * n), p.Y + (n - 0.5f) * 0.03f, p.Z * (0.88f + 0.24f * n));
                m.Col[i] = Pal.WithA(Pal.Mul(soil, 0.62f + 0.75f * n - 0.18f * Smooth(0.06f, 0.02f, r)), 0f);   // lòng hốc ẩm hơn
            }
            for (int i = 0; i < 6; i++)
            {
                float a = i * 1.05f + rnd.Range(-0.3f, 0.3f), r = rnd.Range(0.09f, 0.16f);
                DressingGen.Clod(m, new Vector3((float)Math.Cos(a) * r, 0.03f - 0.17f * (r - 0.09f), (float)Math.Sin(a) * r), seed * 7 + i, rnd.Range(0.35f, 0.62f), false);
            }
            for (int i = 0; i < 4; i++)
            {
                float a = i * 1.7f + 0.4f, r = i == 0 ? 0.004f : 0.024f;
                Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateFromYawPitchRoll(a * 2f, 0.25f, 0f) * Matrix4x4.CreateTranslation((float)Math.Cos(a) * r, 0.034f, (float)Math.Sin(a) * r),
                           new Vector3(0.0145f, 0.008f, 0.0095f), 0, null, Shapes.Flat(Pal.Hex("#DCC79B")), smooth: true, extra: new Vector4(0.15f, 0f, 0f, 0f));
            }
            return m;
        }

        /// <summary>Hướng thứ i trong n hướng rải đều trên mặt cầu, từ đỉnh xuống (`span` 1 = nửa trên, 2 = cả cầu), lệch ngẫu nhiên chút.</summary>
        private static Vector3 Around(int i, int n, float span, SceneryRng rnd)
        {
            float y = 1f - (i + 0.5f) / n * span, r = (float)Math.Sqrt(Math.Max(0f, 1f - y * y)), a = i * 2.39996f + rnd.Range(-0.25f, 0.25f);
            return new Vector3((float)Math.Cos(a) * r, y, (float)Math.Sin(a) * r);
        }
    }
}
