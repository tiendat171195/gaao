using System;
using System.Numerics;
using Noise3 = PawAI.Pet.Noise;

namespace PawAI.Garden.Scenery
{
    /// <summary>
    /// Khăn tắm lau khô lông cho bé (17/12, Dat: "thêm việc lau cho bé sau tắm"), C# thuần: tấm khăn bông màu kem, 2 sọc xanh nhạt ở 2 đầu,
    /// có viền dày, mặt khăn gợn bông (không phẳng lì), vắt vồng qua lưng bé — 2 mép buông xuống 2 bên hông.
    /// Gốc tọa độ = chỗ khăn chạm lưng (giữa khăn), X = ngang qua lưng (trái → phải), Z = dọc lưng (đuôi → đầu), Y lên.
    /// 2 lớp (mặt trên + mặt dưới) để nhìn từ dưới bụng vẫn thấy khăn.
    /// </summary>
    public static class TowelGen
    {
        /// <summary>Khăn cho bé cao ~0,55 m (View phóng theo thân bé).</summary>
        public const float Width = 0.42f, Length = 0.26f;

        /// <summary>2 mép khăn buông xuống bấy nhiêu mét dưới lưng.</summary>
        public const float Drape = 0.13f;

        private const float Thick = 0.008f;

        private static readonly Vector4 Cream = Pal.Hex("#F3E9DA"), CreamDeep = Pal.Hex("#E2D4C0");
        private static readonly Vector4 Stripe = Pal.Hex("#8DB6DA"), StripeThin = Pal.Hex("#C9DDF0");

        /// <summary>Độ cao mặt khăn (so với chỗ chạm lưng) tại x ngang qua lưng.</summary>
        public static float Sag(float x)
        {
            float u = Math.Min(1f, Math.Abs(x) / (Width * 0.5f));
            // lưng tròn: giữa khăn ôm sát, ra 2 bên cong xuống dần rồi buông thẳng
            return -Drape * u * u * (1.35f - 0.35f * u);
        }

        /// <summary>Màu khăn tại (u ngang 0..1, v dọc 0..1): kem, 2 dải sọc gần 2 mép buông, viền sẫm chút.</summary>
        public static Vector4 Paint(float u, float v, int seed)
        {
            float e = Math.Abs(u - 0.5f) * 2f;   // 0 giữa lưng .. 1 mép buông
            Vector4 c = Cream;
            if (e > 0.66f && e < 0.74f) c = Stripe;
            else if (e > 0.77f && e < 0.8f) c = StripeThin;
            if (e > 0.93f || v < 0.05f || v > 0.95f) c = Pal.Lerp(c, CreamDeep, 0.6f);   // viền khăn may dày
            float n = Noise3.Value(new Vector3(u * 38f, v * 26f, seed * 0.37f));   // sợi bông lấm tấm
            return Pal.Mul(c, 0.94f + 0.1f * n);
        }

        public static MeshData Towel(int seed = 0)
        {
            var m = new MeshData("Towel");
            const int nx = 18, nz = 9;
            int[,] top = new int[nx + 1, nz + 1], bot = new int[nx + 1, nz + 1];
            for (int i = 0; i <= nx; i++)
            for (int k = 0; k <= nz; k++)
            {
                float u = i / (float)nx, v = k / (float)nz;
                float x = (u - 0.5f) * Width, z = (v - 0.5f) * Length;
                float y = Sag(x);
                // khăn bông gợn nhẹ + 2 mép buông hơi xòe, so le
                float wob = 0.004f * (float)Math.Sin(u * 21f + seed) * (float)Math.Sin(v * 13f + 0.7f * seed);
                float flare = Math.Abs(u - 0.5f) * 2f;
                z *= 1f + 0.08f * flare * flare;
                y += wob - 0.012f * flare * flare * (float)Math.Sin(v * 6.3f + seed * 0.9f);
                Vector3 p = new Vector3(x, y, z);
                Vector3 nrm = Normal(x);
                Vector4 col = Paint(u, v, seed);
                Vector4 extra = new Vector4(0.03f, 0f, 0f, 0.35f);   // vải: không bóng, lốm đốm sợi
                top[i, k] = m.AddVertex(p + nrm * (Thick * 0.5f), nrm, col, new Vector2(u, v), extra);
                bot[i, k] = m.AddVertex(p - nrm * (Thick * 0.5f), -nrm, Pal.Mul(col, 0.9f), new Vector2(u, v), extra);
            }
            for (int i = 0; i < nx; i++)
            for (int k = 0; k < nz; k++)
            {
                m.AddQuad(SceneryMat.Solid, top[i, k], top[i, k + 1], top[i + 1, k + 1], top[i + 1, k]);
                m.AddQuad(SceneryMat.Solid, bot[i, k], bot[i + 1, k], bot[i + 1, k + 1], bot[i, k + 1]);
            }
            // viền dày quanh khăn (nối mặt trên với mặt dưới)
            for (int i = 0; i < nx; i++)
            {
                Rim(m, top[i, 0], top[i + 1, 0], bot[i + 1, 0], bot[i, 0]);
                Rim(m, top[i + 1, nz], top[i, nz], bot[i, nz], bot[i + 1, nz]);
            }
            for (int k = 0; k < nz; k++)
            {
                Rim(m, top[0, k + 1], top[0, k], bot[0, k], bot[0, k + 1]);
                Rim(m, top[nx, k], top[nx, k + 1], bot[nx, k + 1], bot[nx, k]);
            }
            return m;
        }

        /// <summary>Pháp tuyến mặt trên của khăn tại x (vuông góc với đường cong vắt qua lưng).</summary>
        private static Vector3 Normal(float x)
        {
            const float h = 0.002f;
            float dy = (Sag(x + h) - Sag(x - h)) / (2f * h);
            return Vector3.Normalize(new Vector3(-dy, 1f, 0f));
        }

        /// <summary>1 ô viền: 4 đỉnh mới (pháp tuyến hướng ra ngoài mép) để mép khăn sáng tối đúng.</summary>
        private static void Rim(MeshData m, int a, int b, int c, int d)
        {
            Vector3 pa = m.Pos[a], pb = m.Pos[b], pc = m.Pos[c];
            Vector3 n = Vector3.Cross(pb - pa, pc - pa);
            n = n.LengthSquared() > 1e-12f ? Vector3.Normalize(n) : Vector3.UnitY;
            Vector4 col = Pal.Mul(CreamDeep, 0.95f);
            var extra = new Vector4(0.03f, 0f, 0f, 0.35f);
            int A = m.AddVertex(pa, n, col, m.Uv[a], extra), B = m.AddVertex(pb, n, col, m.Uv[b], extra);
            int C = m.AddVertex(pc, n, col, m.Uv[c], extra), D = m.AddVertex(m.Pos[d], n, col, m.Uv[d], extra);
            m.AddQuad(SceneryMat.Solid, A, B, C, D);
        }
    }
}
