using System;
using System.Collections.Generic;
using System.Numerics;
using Noise3 = PawAI.Pet.Noise;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    /// <summary>
    /// Cây mọc trên đồ cảnh (22/12, C# thuần): hồng leo phủ vòm hoa, thường xuân bám cối xay, cây trong chậu đất. Hình khung gỗ / đá là model
    /// (Tools/Blender/garden_build.py), phần lá hoa dựng ở đây để dùng chung ảnh lá + lay gió với cây trong vườn.
    /// Tọa độ = khung của model (gốc chân món, mặt trước nhìn -Z, đơn vị mét) nên số ở đây đi cặp với số trong garden_build.py.
    /// </summary>
    public static class DressingGen
    {
        // khung vòm: 2 cột ở x = ±0,93, cao 2,0; mái cung bán trục 0,93 × 0,80
        private const float ArchHalf = 0.93f, ArchSide = 2f, ArchRise = 0.8f, ArchDepth = 0.21f;

        /// <summary>Cục đất vỡ / viên sỏi nhỏ ở rãnh giữa các luống rau (~4 cm, 20 tam giác, lún một phần xuống đất).</summary>
        public static void Clod(MeshData m, Vector3 at, int seed, float size, bool pebble)
        {
            Vector3 r = (pebble ? new Vector3(0.035f, 0.02f, 0.028f) : new Vector3(0.045f, 0.028f, 0.038f)) * size;
            Vector4 c = Pal.Vary(pebble ? Pal.Hex("#8F897D") : Pal.Hex("#5C4029"), Rand(seed, 1, 611) * 2f - 1f, 0.03f, 0.16f);
            var off = new Vector3(seed * 1.7f);
            Matrix4x4 xf = Matrix4x4.CreateFromYawPitchRoll(Rand(seed, 2, 611) * 6.28f, Rand(seed, 3, 611) * 0.4f, 0f) * Matrix4x4.CreateTranslation(at);
            Shapes.Ico(m, SceneryMat.Solid, xf, r, 0, d => 0.75f + 0.5f * Noise3.Value(d * 1.7f + off), (p, n) => Pal.WithA(Pal.Mul(c, 0.72f + 0.28f * Math.Max(0f, n.Y)), 0f), smooth: pebble,
                       extra: new Vector4(pebble ? 0.2f : 0.03f, 0f, 0f, 0.2f));
        }

        /// <summary>Điểm trên khung vòm theo quãng đường `s` từ chân trái qua mái sang chân phải, + hướng ra ngoài vòm.</summary>
        private static Vector3 OnArch(float s, out Vector3 outward, out float length)
        {
            const float Arc = 2.72f;
            length = ArchSide * 2f + Arc;
            if (s < ArchSide) { outward = new Vector3(-1f, 0f, 0f); return new Vector3(-ArchHalf, s, 0f); }
            if (s > ArchSide + Arc) { outward = new Vector3(1f, 0f, 0f); return new Vector3(ArchHalf, length - s, 0f); }
            float a = Pi * (1f - (s - ArchSide) / Arc), c = (float)Math.Cos(a), n = (float)Math.Sin(a);
            outward = Vector3.Normalize(new Vector3(c * ArchRise, n * ArchHalf, 0f));
            return new Vector3(c * ArchHalf, ArchSide + n * ArchRise, 0f);
        }

        /// <summary>Hồng leo: mọc dày bên trái, vắt qua mái, thưa dần sang phải (chừa chỗ thấy khung gỗ); chân phải có bụi nhỏ mới leo. ~1.600 tam giác.</summary>
        public static MeshData ArchRoses(int seed)
        {
            var m = new MeshData("ArchRoses");
            var rnd = new SceneryRng(seed * 71 + 13);
            Vector4 bark = Pal.Hex("#5B4632"), barkTip = Pal.Hex("#6E6A3C");
            // thân leo: quấn quanh khung, thân già to ở gốc
            foreach ((float z, float to, float r, bool right) in new[] { (-0.2f, 5.0f, 0.02f, false), (0.2f, 4.2f, 0.017f, false), (0.05f, 2.6f, 0.013f, false), (-0.18f, 2.4f, 0.014f, true) })
            {
                var path = new List<Vector3>();
                var radii = new List<float>();
                float phase = rnd.Range(0f, 6f);
                for (float s = 0f; s <= to; s += 0.2f)
                {
                    OnArch(0f, out _, out float len);
                    Vector3 p = OnArch(right ? len - s : s, out Vector3 o, out _);
                    float w = Smooth(0f, 0.4f, s);
                    path.Add(p + o * (0.045f + 0.03f * (float)Math.Sin(s * 5.2f + phase)) + new Vector3(0f, -0.04f, z * (0.75f + 0.45f * (float)Math.Sin(s * 2.7f + phase)) * w + z * (1f - w)));
                    radii.Add(r * (1f - 0.7f * s / to));
                }
                Shapes.Tube(m, SceneryMat.Solid, path, radii, 5, (q, n) => Pal.WithA(Pal.Lerp(bark, barkTip, q.Y), 0f), extra: new Vector4(0.04f, 0f, 0.7f, 0.05f));
            }
            float Full(float s, float len)
            {
                float left = 1f - 0.62f * Smooth(2.9f, 5.0f, s), foot = 0.8f * Smooth(0.95f, 0.2f, len - s);
                return Math.Max(s < 0.12f ? 0.55f : left, foot) * (0.72f + 0.56f * Fbm(s * 1.5f, seed * 3.1f, 2, 57));
            }
            OnArch(0f, out _, out float total);
            // nền lá
            for (float s = 0.05f; s < total - 0.05f; s += 0.085f)
                for (int k = 0; k < 3; k++)
                {
                    if (rnd.Next() > Full(s, total) * 1.06f) continue;
                    Vector3 p = OnArch(s + rnd.Range(-0.05f, 0.05f), out Vector3 o, out _);
                    float side = k == 0 ? -1f : k == 1 ? 1f : rnd.Range(-0.7f, 0.7f), size = rnd.Range(0.13f, 0.2f);
                    Vector3 face = Vector3.Normalize(o * rnd.Range(0.55f, 1f) + new Vector3(rnd.Range(-0.3f, 0.3f), rnd.Range(0f, 0.35f), side * 0.8f));
                    Vector3 c = p + o * rnd.Range(0.02f, 0.11f) + new Vector3(0f, 0f, side * (ArchDepth + rnd.Range(-0.02f, 0.07f)));
                    float shade = rnd.Range(0.72f, 1.0f);
                    Card(m, c, face, size, k == 2 && rnd.Chance(0.4f) ? LeafCell.Ivy : LeafCell.Small, LeafCell.Tint(0.7f * shade, 0.86f * shade, 0.78f * shade), p - o * 0.3f, rnd.Range(0f, 6.28f), 0.22f);
                }
            // chùm hoa hồng: nở rộ trên mái và vai trái
            for (float s = 0.35f; s < total - 0.2f; s += 0.13f)
                for (int k = 0; k < 2; k++)
                {
                    float f = Full(s, total);
                    if (rnd.Next() > f * (0.45f + 0.5f * Smooth(0.8f, 2.4f, s) * Smooth(total - 0.6f, total - 2.6f, s))) continue;
                    Vector3 p = OnArch(s + rnd.Range(-0.06f, 0.06f), out Vector3 o, out _);
                    float side = k == 0 ? -1f : 1f;
                    Vector3 face = Vector3.Normalize(o * rnd.Range(0.6f, 1.1f) + new Vector3(0f, 0.25f, side * rnd.Range(0.45f, 0.9f)));
                    Vector3 c = p + o * rnd.Range(0.09f, 0.16f) + new Vector3(0f, 0f, side * (ArchDepth * rnd.Range(0.5f, 1f) + 0.06f));
                    float warm = rnd.Next();   // hồng phấn là chính, lẫn vài chùm hồng đậm / hồng kem
                    Vector4 tint = warm > 0.82f ? LeafCell.Tint(1.1f, 0.78f, 0.82f) : warm < 0.25f ? LeafCell.Tint(1.12f, 1.16f, 1.08f) : LeafCell.Tint(1.04f, 1f, 1f);
                    Card(m, c, face, rnd.Range(0.15f, 0.2f), LeafCell.Rose, tint, p - o * 0.25f, rnd.Range(0f, 6.28f), 0.25f);
                }
            // vài nhánh non buông xuống dưới mái
            for (int i = 0; i < 9; i++)
            {
                float s = rnd.Range(ArchSide - 0.1f, ArchSide + 1.9f);
                Vector3 p = OnArch(s, out Vector3 o, out _) - o * 0.03f + new Vector3(0f, 0f, rnd.Range(-0.24f, 0.24f));
                float len = rnd.Range(0.22f, 0.42f);
                var sway = new Vector3(rnd.Range(-0.08f, 0.08f), 0f, rnd.Range(-0.08f, 0.08f));
                Leafage.Ribbon(m, new[] { p, p + sway * 0.4f - new Vector3(0f, len * 0.5f, 0f), p + sway - new Vector3(0f, len, 0f) }, new Vector3(1f, 0f, 0.35f), 0.17f, LeafCell.Ivy,
                               LeafCell.Tint(0.8f, 0.92f, 0.8f), LeafCell.Tint(1f, 1.1f, 0.85f), 0.1f, 0.8f, new Vector3(0f, 0.5f, -0.8f), 0f, true);
            }
            // chân 2 bên: oải hương + ngọc trâm che đá kê
            foreach (float x in new[] { -1.06f, 1.05f })
                foreach (float z in new[] { -0.34f, 0.32f })
                {
                    if (rnd.Chance(0.6f)) Leafage.Fan(m, new Vector3(x + rnd.Range(-0.05f, 0.05f), 0f, z), rnd, LeafCell.Lavender, 0.42f, rnd.Range(0.36f, 0.44f), 3, 0.4f, LeafCell.Tint(1f), 1f, 0.05f);
                    else Leafage.Hosta(m, new Vector3(x, 0f, z), rnd, 0.24f, 9, rnd.Chance(0.5f), LeafCell.Tint(0.95f));
                }
            return m;
        }

        /// <summary>Thường xuân bám sườn trái cối xay (thân 8 cạnh, móng đá tròn) + khóm hoa quanh chân, chừa cửa ở mặt -Z.</summary>
        public static MeshData MillIvy(int seed)
        {
            var m = new MeshData("MillIvy");
            var rnd = new SceneryRng(seed * 37 + 5);
            float Wall(float y) => y < 0.54f ? 0.7f : Lerp(0.6f, 0.425f, (y - 0.52f) / 1.84f) * 0.97f + 0.035f;
            for (int i = 0; i < 96; i++)
            {
                float t = rnd.Next(), y = 0.03f + 1.75f * t * t, spread = Lerp(0.95f, 0.3f, y / 1.8f);
                float a = Pi + 0.25f + rnd.Range(-spread, spread) + 0.35f * (float)Math.Sin(y * 3.1f);   // sườn trái (x âm), lệch về phía sau
                var o = new Vector3((float)Math.Cos(a), 0f, (float)Math.Sin(a));
                Vector3 p = o * (Wall(y) + rnd.Range(0.0f, 0.035f)) + new Vector3(0f, y, 0f);
                float k = rnd.Range(0.75f, 1.08f);
                Card(m, p, Vector3.Normalize(o + new Vector3(rnd.Range(-0.25f, 0.25f), rnd.Range(0.05f, 0.45f), rnd.Range(-0.25f, 0.25f))), rnd.Range(0.09f, 0.15f) * (1.1f - 0.25f * y), LeafCell.Ivy,
                     LeafCell.Tint(0.95f * k, 1.02f * k, 0.85f * k), new Vector3(0f, y - 0.1f, 0f), rnd.Range(0f, 6.28f), 0.12f);
            }
            for (int i = 0; i < 15; i++)
            {
                float a = -Pi * 0.5f + (i + 1.35f) * 2f * Pi / 17f + rnd.Range(-0.08f, 0.08f), r = 0.82f + rnd.Range(0f, 0.12f);
                var p = new Vector3((float)Math.Cos(a) * r, 0f, (float)Math.Sin(a) * r);
                if (Math.Abs(p.X) < 0.42f && p.Z < 0f) continue;   // bậc cửa
                float w = rnd.Next();
                if (w < 0.4f) Leafage.Fan(m, p, rnd, LeafCell.Lavender, 0.4f, rnd.Range(0.34f, 0.46f), 3, 0.4f, LeafCell.Tint(1f), 1f, 0.05f);
                else if (w < 0.65f) Leafage.Fern(m, p, rnd, 0.34f, 8, LeafCell.Tint(0.92f, 1f, 0.86f));
                else if (w < 0.85f) Leafage.Hosta(m, p, rnd, 0.25f, 9, rnd.Chance(0.5f), LeafCell.Tint(0.95f));
                else Leafage.Fan(m, p, rnd, LeafCell.Wild, 0.4f, 0.4f, 3, 0.4f, LeafCell.Tint(0.95f), 1f, 0.05f);
            }
            return m;
        }

        /// <summary>Cây trong 3 chậu đất (Garden_Pots): chậu to đỗ quyên hồng, chậu vừa oải hương, chậu nhỏ hoa cúc.</summary>
        public static MeshData PotPlants(int seed)
        {
            var m = new MeshData("PotPlants");
            var rnd = new SceneryRng(seed * 19 + 3);
            var big = new Vector3(0f, 0.32f, 0f);
            for (int i = 0; i < 16; i++)
            {
                float a = i * 2.39996f, t = i / 15f, r = 0.17f * (float)Math.Sqrt(t);
                Vector3 o = Vector3.Normalize(new Vector3((float)Math.Cos(a) * r * 5f, 1.15f - 0.75f * t, (float)Math.Sin(a) * r * 5f));
                Card(m, big + new Vector3(0f, 0.06f, 0f) + o * 0.17f, o, 0.115f, i % 3 == 2 ? LeafCell.Small : LeafCell.Azalea, i % 3 == 2 ? LeafCell.Tint(0.8f, 0.95f, 0.8f) : LeafCell.Tint(1.02f, 0.98f, 1f), big - new Vector3(0f, 0.08f, 0f), rnd.Range(0f, 6.28f), 0.2f);
            }
            Leafage.Fan(m, new Vector3(0.37f, 0.22f, -0.09f), rnd, LeafCell.Lavender, 0.34f, 0.34f, 4, 0.42f, LeafCell.Tint(1.02f), 0.8f, 0.045f);
            var small = new Vector3(0.13f, 0.155f, -0.33f);
            Leafage.Hosta(m, small, rnd, 0.13f, 7, false, LeafCell.Tint(0.92f));
            for (int i = 0; i < 9; i++)
            {
                float a = i * 2.4f, r = 0.02f + 0.075f * (float)Math.Sqrt(i / 9f);
                var top = small + new Vector3((float)Math.Cos(a) * r * 1.3f, rnd.Range(0.1f, 0.16f), (float)Math.Sin(a) * r * 1.3f);
                Leafage.Bloom(m, small + new Vector3((float)Math.Cos(a) * r * 0.4f, 0f, (float)Math.Sin(a) * r * 0.4f), top, new Vector3((float)Math.Cos(a) * 0.4f, 1f, (float)Math.Sin(a) * 0.4f - 0.25f), 4 + i % 4, 0.8f, LeafCell.Tint(1f), 0.7f, a);
            }
            return m;
        }

        /// <summary>Màu khăn của 3 hình nộm: Dễ xanh rêu, Thường vàng nghệ, Khó đỏ gạch (màu nhuộm vải tự nhiên).</summary>
        public static readonly string[] ScarfColors = { "#5C7F48", "#C2923F", "#9C3F30" };

        /// <summary>4 ô kính cửa sổ của model nhà gỗ House_FoodHut trong khung nhà (gốc = chân nhà): (z trái, z phải, y dưới, y trên), đo trên lưới model.</summary>
        private static readonly Vector4[] CabinPanes =
        {
            new Vector4(0.615f, 0.740f, 0.808f, 1.042f), new Vector4(0.435f, 0.577f, 0.808f, 1.042f),
            new Vector4(0.593f, 0.752f, 0.552f, 0.767f), new Vector4(0.400f, 0.560f, 0.552f, 0.767f),
        };

        /// <summary>Giữa cửa sổ + bóng đèn tường của model nhà gỗ (khung nhà).</summary>
        public static readonly Vector3 CabinWindow = new Vector3(1.19f, 0.8f, 0.575f), CabinWallLamp = new Vector3(1.35f, 0.935f, 0.06f);

        /// <summary>
        /// Kính cửa sổ gắn lên model nhà gỗ (23/12; kính trong ảnh màu của model là mảng xanh tối, không bao giờ sáng): ban ngày kính bóng ánh trời,
        /// tối trong nhà lên đèn — sáng ấm nhất ở giữa dưới, 2 mép là nếp rèm.
        /// </summary>
        public static MeshData CabinGlass()
        {
            var m = new MeshData("CabinGlass");
            const int nz = 6, ny = 4;
            foreach (Vector4 p in CabinPanes)
            {
                int b = m.VertexCount;
                for (int j = 0; j <= ny; j++)
                for (int i = 0; i <= nz; i++)
                {
                    float z = TerrainMath.Lerp(p.X, p.Y, i / (float)nz), y = TerrainMath.Lerp(p.Z, p.W, j / (float)ny);
                    float side = Math.Abs(z - CabinWindow.Z) / 0.18f, up = (y - 0.55f) / 0.49f;
                    float curtain = Smooth(0.5f, 0.75f, side + 0.25f * up);
                    float fold = 0.5f + 0.5f * (float)Math.Sin(z * 210f + up * 1.5f);
                    float glow = TerrainMath.Lerp(0.36f - 0.17f * up, 0.17f + 0.08f * fold, curtain);
                    Vector4 c = Vector4.Lerp(Pal.Hex("#33434D", 0f), Pal.Hex("#7F98A6", 0f), 0.2f + 0.6f * up * up);     // ban ngày: phía trên ánh màu trời
                    c = Vector4.Lerp(c, Pal.Hex("#B9AC92", 0f), curtain * (0.35f + 0.25f * fold));
                    m.AddVertex(new Vector3(1.184f, y, z), Vector3.UnitX, c, new Vector2(i / (float)nz, j / (float)ny), new Vector4(0.85f, glow, 0f, 0f));
                }
                for (int j = 0; j < ny; j++)
                for (int i = 0; i < nz; i++)
                {
                    int a = b + j * (nz + 1) + i, d = a + nz + 1;
                    m.AddTri(SceneryMat.Glow, a, d, a + 1);
                    m.AddTri(SceneryMat.Glow, a + 1, d, d + 1);
                }
            }
            return m;
        }

        /// <summary>
        /// Khăn len quàng cổ hình nộm (23/12: phân 3 mức bằng khăn thay vì phủ màu cả người như đất sét). Khung hình nộm: gốc ở chân, cao `height`
        /// (số đo trên bản 2,05 m), mặt trước nhìn -Z: 2 vòng quấn cổ + nút + 2 đuôi khăn buông trước ngực, có sọc và tua. ~450 tam giác.
        /// </summary>
        public static MeshData Scarf(int level, float height = 2.05f)
        {
            var m = new MeshData("Scarf" + level);
            Vector4 main = Pal.Hex(ScarfColors[Math.Max(0, Math.Min(ScarfColors.Length - 1, level))]), band = Pal.Lerp(main, Pal.Hex("#EDE3CC"), 0.72f);
            var ex = new Vector4(0f, 0f, 0.55f, 0f);   // thớ sợi len
            float k = height / 2.05f;
            const int n = 14;
            for (int ring = 0; ring < 2; ring++)
            {
                var path = new Vector3[n + 1];
                var radii = new float[n + 1];
                float y = ring == 0 ? 1.462f : 1.535f, r = ring == 0 ? 0.245f : 0.222f, tilt = ring == 0 ? 0.03f : -0.022f;
                for (int i = 0; i <= n; i++)
                {
                    float a = i * 2f * Pi / n;
                    path[i] = new Vector3((float)Math.Cos(a) * r, y + tilt * (float)Math.Cos(a + 0.6f) + 0.008f * (float)Math.Sin(a * 3f + ring), (float)Math.Sin(a) * r) * k;
                    radii[i] = (0.05f + 0.006f * (float)Math.Sin(a * 4f + ring * 2f)) * k;
                }
                Shapes.Tube(m, SceneryMat.Solid, path, radii, 7, (p, q) => Pal.Mul(main, 0.72f + 0.34f * Math.Max(0f, q.Y) + 0.1f * (float)Math.Sin(p.Y * 60f)), capEnd: false, extra: ex);
            }
            Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(new Vector3(0.07f, 1.45f, -0.275f) * k), new Vector3(0.062f, 0.055f, 0.045f) * k, 1, null, (p, q) => Pal.Mul(main, 0.8f + 0.25f * q.Y), smooth: true, extra: ex);
            for (int t = 0; t < 2; t++)
            {
                float len = t == 0 ? 0.42f : 0.33f, x0 = t == 0 ? 0.045f : 0.1f, x1 = t == 0 ? -0.035f : 0.185f, w = 0.056f;
                const int rows = 6;
                int first = m.VertexCount;
                for (int side = 0; side < 2; side++)   // mặt trước + mặt sau
                for (int i = 0; i <= rows; i++)
                {
                    float v = i / (float)rows, y = 1.44f - len * v, chest = 0.25f + 0.085f * Smooth(1.5f, 1.2f, y);
                    var c = new Vector3(Lerp(x0, x1, v), y, -chest - 0.02f - (side == 0 ? 0.012f : 0f) - 0.012f * (float)Math.Sin(v * 5f + t));
                    bool stripe = i == rows - 1 || i == rows - 2;
                    Vector4 col = Pal.WithA(Pal.Mul(stripe ? band : main, (side == 0 ? 0.95f : 0.5f) * (0.88f + 0.18f * v)), 0.22f * v * v);
                    Vector3 nrm = side == 0 ? new Vector3(0f, 0.12f, -0.99f) : new Vector3(0f, 0f, 1f);
                    float ww = w * (1f + 0.18f * v);
                    m.AddVertex((c - new Vector3(ww, 0f, -0.006f)) * k, Vector3.Normalize(nrm + new Vector3(-0.35f, 0f, 0f)), col, default, ex);
                    m.AddVertex((c + new Vector3(ww, 0f, 0.006f)) * k, Vector3.Normalize(nrm + new Vector3(0.35f, 0f, 0f)), col, default, ex);
                }
                for (int i = 0; i < rows; i++)
                {
                    int a = first + i * 2, b = a + (rows + 1) * 2;
                    m.AddQuad(SceneryMat.Solid, a, a + 1, a + 3, a + 2);
                    m.AddQuad(SceneryMat.Solid, b + 1, b, b + 2, b + 3);
                }
                for (int f = 0; f < 5; f++)   // tua
                {
                    float x = x1 + (f - 2) * w * 0.52f, y = 1.44f - len, z = -(0.25f + 0.085f * Smooth(1.5f, 1.2f, y)) - 0.034f;
                    Vector4 c = Pal.WithA(Pal.Mul(band, 0.85f), 0.24f);
                    int q = m.AddVertex(new Vector3(x - 0.009f, y + 0.004f, z) * k, -Vector3.UnitZ, c, default, ex);
                    m.AddVertex(new Vector3(x + 0.009f, y + 0.004f, z) * k, -Vector3.UnitZ, c, default, ex);
                    m.AddVertex(new Vector3(x + 0.004f * (f - 2), y - 0.05f, z + 0.004f) * k, -Vector3.UnitZ, Pal.Mul(c, 0.9f), default, ex);
                    m.AddTri(SceneryMat.Solid, q, q + 1, q + 2);
                }
            }
            return m;
        }

        /// <summary>Mặt cầu cho collider + NavMesh: dải cong đúng công thức mặt ván (<see cref="GardenSpots.BridgeDeck"/>), dày 6 cm, gốc = chân cầu.</summary>
        public static MeshData BridgeCollider()
        {
            var m = new MeshData("BridgeDeck");
            const int n = 10;
            float hw = GardenSpots.BridgeWidth * 0.5f, hl = GardenSpots.BridgeLength * 0.5f;
            for (int i = 0; i <= n; i++)
            {
                float x = -hl + 2f * hl * i / n, y = GardenSpots.BridgeDeck(x);
                foreach (float d in new[] { 0f, -0.06f })
                    foreach (float z in new[] { -hw, hw })
                        m.AddVertex(new Vector3(x, y + d, z), Vector3.UnitY, Vector4.One);
            }
            for (int i = 0; i < n; i++)
            {
                int a = i * 4, b = a + 4;   // +0 trên trước, +1 trên sau, +2 dưới trước, +3 dưới sau
                Quad(a, a + 1, b + 1, b);
                Quad(a + 2, b + 2, b + 3, a + 3);
                Quad(a, b, b + 2, a + 2);
                Quad(a + 1, a + 3, b + 3, b + 1);
            }
            Quad(0, 2, 3, 1);
            Quad(n * 4, n * 4 + 1, n * 4 + 3, n * 4 + 2);
            return m;

            void Quad(int a, int b, int c, int d)
            {
                m.AddTri(SceneryMat.Solid, a, b, c);
                m.AddTri(SceneryMat.Solid, a, c, d);
            }
        }

        /// <summary>1 thẻ lá phồng nhìn về `face`, xoay `spin` quanh hướng đó.</summary>
        internal static void Card(MeshData m, Vector3 c, Vector3 face, float half, Vector4 cell, Vector4 tint, Vector3 core, float spin, float wind)
        {
            Vector3 x = Vector3.Normalize(Vector3.Cross(Math.Abs(face.Y) < 0.95f ? Vector3.UnitY : Vector3.UnitX, face)), y = Vector3.Cross(face, x);
            float cs = (float)Math.Cos(spin) * half, sn = (float)Math.Sin(spin) * half;
            Leafage.Puff(m, c, x * cs + y * sn, y * cs - x * sn, cell, tint, core, wind);
        }
    }
}
