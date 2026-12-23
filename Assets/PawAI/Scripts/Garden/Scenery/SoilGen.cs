using System;
using System.Numerics;
using Noise3 = PawAI.Pet.Noise;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    /// <summary>
    /// Luống rau đắp bằng đất tơi (23/12, C# thuần): sống luống cong nhẹ, sườn đổ tự nhiên, rãnh gieo nông ở giữa, cục đất vỡ quanh chân.
    /// Vẽ bằng shader mặt đất (SceneryMat.Terrain) nên cùng hạt đất với lối đi, mép luống liền vào nền; tưới thì sẫm + bóng dần (`_Soak`).
    /// Gốc ở giữa chân luống, dài theo X, đơn vị mét.
    /// </summary>
    public static class SoilGen
    {
        /// <summary>Luống cao / nửa bề ngang chân luống (m).</summary>
        public const float Height = 0.15f, HalfWidth = 0.34f;

        /// <summary>Bo đầu luống: 1 ở giữa, về 0 ở 2 đầu.</summary>
        private static float Plan(float u)
        {
            float e = Math.Max(0f, (Math.Abs(2f * u - 1f) - 0.84f) / 0.16f);
            return (float)Math.Sqrt(Math.Max(0f, 1f - e * e));
        }

        /// <summary>Độ cao mặt luống tại u (0..1 dọc luống), s (-1 mép gần camera .. 1 mép xa), chưa kể đất lổn nhổn.</summary>
        public static float Top(float u, float s = 0f)
        {
            float plan = Plan(u), a = Math.Abs(s), wave = 1f + 0.07f * (float)Math.Sin(u * 17f) + 0.05f * (float)Math.Sin(u * 31f + 1f);   // chỗ cao chỗ thấp như đắp tay
            return plan * (Height * wave * (0.7f + 0.3f * plan) * (1f - Smooth(0.36f, 1f, a)) - 0.016f * (float)Math.Exp(-a * a * 50f));
        }

        /// <summary>Điểm giữa luống tại u; luống võng `bow` mét về phía camera ở giữa.</summary>
        public static Vector3 Spine(float u, float length, float bow)
        {
            float k = 2f * u - 1f;
            return new Vector3((u - 0.5f) * length, 0f, -bow * (1f - k * k));
        }

        public static MeshData Bed(int seed, float length, float bow)
        {
            const int along = 84, across = 18;
            var m = new MeshData("SoilBed" + seed);
            var off = new Vector3(seed * 3.71f, 1.3f, seed * 5.13f);
            for (int i = 0; i <= along; i++)
            {
                float u = i / (float)along, k = 2f * u - 1f, plan = Plan(u);
                Vector3 c = Spine(u, length, bow), d = Vector3.Normalize(new Vector3(length, 0f, 4f * bow * k)), n = new Vector3(-d.Z, 0f, d.X);
                for (int j = 0; j <= across; j++)
                {
                    float s = j / (float)across * 2f - 1f, a = Math.Abs(s);
                    float edge = 0.84f + 0.32f * Noise3.Fbm(new Vector3(u * length * 2.4f, s < 0f ? 0f : 9f, 0f) + off, 2);   // chân luống lồi lõm
                    Vector3 p = c + n * (s * HalfWidth * (0.12f + 0.88f * plan) * edge);
                    float lump = Noise3.Fbm(new Vector3(p.X, 0f, p.Z) * 10f + off, 3) - 0.5f, crumb = Noise3.Value(new Vector3(p.X, 3f, p.Z) * 27f + off) - 0.5f;
                    float loose = plan * (1f - Smooth(0.78f, 1f, a));
                    float y = Top(u, s) + (lump * 0.07f + crumb * 0.028f) * loose;
                    if (j == 0 || j == across || i == 0 || i == along) y = -0.03f;   // mép chìm xuống nền
                    // chỗ trũng, rãnh giữa, chân luống tối hơn; mặt luống là đất mùn sẫm, ra mép thì về màu đất nền
                    float dark = 0.03f + 0.3f * Clamp01(0.4f - lump * 2.2f - crumb * 0.5f) + 0.12f * (float)Math.Exp(-a * a * 45f) + 0.16f * Smooth(0.5f, 0.85f, a) * Smooth(1f, 0.86f, a);
                    Put(m, p + new Vector3(0f, y, 0f), Clamp01(dark), -0.7f * (1f - Smooth(0.8f, 1f, a)) * plan);
                }
            }
            for (int i = 0; i < along; i++)
                for (int j = 0; j < across; j++)
                {
                    int a = i * (across + 1) + j, b = a + across + 1;
                    m.AddQuad(SceneryMat.Terrain, a, a + 1, b + 1, b);
                }
            m.RecalculateNormals(false);
            for (int i = 0; i < 40; i++)   // cục đất vỡ: phần lớn lăn xuống chân luống
            {
                float u = 0.02f + 0.96f * (i + Rand(seed, i, 701)) / 40f, q = Rand(seed, i, 703), side = Rand(seed, i, 705) < 0.5f ? -1f : 1f;
                float s = side * (i % 3 == 0 ? 0.25f + 0.4f * q : 0.72f + 0.42f * q), r = 0.011f + 0.021f * (float)Math.Pow(Rand(seed, i, 707), 1.7);
                float k = 2f * u - 1f;
                Vector3 d = Vector3.Normalize(new Vector3(length, 0f, 4f * bow * k)), n = new Vector3(-d.Z, 0f, d.X);
                Vector3 at = Spine(u, length, bow) + n * (s * HalfWidth * (0.12f + 0.88f * Plan(u)));
                Clod(m, at + new Vector3(0f, Math.Max(0f, Top(u, s)) + r * 0.3f, 0f), r, seed * 97 + i);
            }
            return m;
        }

        /// <summary>Cục đất vỡ cùng màu luống (20 tam giác).</summary>
        public static void Clod(MeshData m, Vector3 at, float r, int seed)
        {
            var off = new Vector3(seed * 1.37f, 2.1f, 0f);
            int first = m.VertexCount;
            Shapes.Ico(m, SceneryMat.Terrain, Shapes.Place(at, Rand(seed, 1, 709) * 360f), new Vector3(r, r * 0.68f, r * 0.84f), 0, d => 0.7f + 0.6f * Noise3.Value(d * 1.9f + off),
                       (p, n) => new Vector4(0f, 0f, 0f, 0.3f - 0.26f * Math.Max(0f, n.Y)), smooth: true, extra: new Vector4(0f, 0f, -0.45f, 0.5f));
            for (int i = first; i < m.VertexCount; i++) m.Uv[i] = new Vector2(1f, 0f);
        }

        /// <summary>Ụ đất tơi vừa gieo (~28 cm): giữa lõm có mấy hạt giống, quanh rìa vương cục đất. Cùng chất đất với luống nên tưới là sẫm theo.</summary>
        public static MeshData SeedHole(int seed)
        {
            var m = new MeshData("SeedHole");
            var off = new Vector3(seed * 1.9f, 4.1f, seed * 0.7f);
            const int rings = 6, segs = 16;
            float[] rad = { 0f, 0.025f, 0.05f, 0.08f, 0.118f, 0.155f }, high = { 0.016f, 0.02f, 0.036f, 0.046f, 0.022f, -0.03f };
            for (int r = 0; r < rings; r++)
                for (int k = 0; k < segs; k++)
                {
                    float a = k * 2f * Pi / segs;
                    var d = new Vector3((float)Math.Cos(a), 0f, (float)Math.Sin(a));
                    float n = Noise3.Fbm(d * rad[r] * 19f + off, 2) - 0.5f;
                    Put(m, d * (rad[r] * (1f + 0.4f * n)) + new Vector3(0f, high[r] + (r < rings - 1 ? n * 0.028f : 0f), 0f), r <= 1 ? 0.42f : r == 2 ? 0.22f : 0.06f + 0.2f * Clamp01(0.4f - n * 2f), -0.55f);
                }
            for (int r = 0; r + 1 < rings; r++)
                for (int k = 0; k < segs; k++)
                {
                    int a = r * segs + k, b = r * segs + (k + 1) % segs;
                    m.AddQuad(SceneryMat.Terrain, a, b, b + segs, a + segs);
                }
            m.RecalculateNormals(true);
            for (int i = 0; i < 6; i++)
            {
                float a = i * 1.05f + 0.6f * (Rand(seed, i, 711) - 0.5f), r = 0.085f + 0.075f * Rand(seed, i, 713);
                Clod(m, new Vector3((float)Math.Cos(a) * r, 0.036f - 0.32f * Math.Max(0f, r - 0.09f), (float)Math.Sin(a) * r), 0.009f + 0.012f * Rand(seed, i, 715), seed * 7 + i);
            }
            for (int i = 0; i < 4; i++)
            {
                float a = i * 1.7f + 0.4f, r = i == 0 ? 0.004f : 0.024f;
                Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateFromYawPitchRoll(a * 2f, 0.25f, 0f) * Matrix4x4.CreateTranslation((float)Math.Cos(a) * r, 0.026f, (float)Math.Sin(a) * r),
                           new Vector3(0.0145f, 0.008f, 0.0095f), 0, null, Shapes.Flat(Pal.Hex("#DCC79B")), smooth: true, extra: new Vector4(0.15f, 0f, 0f, 0f));
            }
            return m;
        }

        /// <summary>Đỉnh kiểu mặt đất: toàn đất (không cỏ / sỏi / đá), `dark` = bóng râm, `tone` &lt; 0 = mùn sẫm.</summary>
        private static int Put(MeshData m, Vector3 p, float dark, float tone) =>
            m.AddVertex(p, Vector3.UnitY, new Vector4(0f, 0f, 0f, dark), new Vector2(1f, 0f), new Vector4(0f, 0f, tone, 0.5f));
    }
}
