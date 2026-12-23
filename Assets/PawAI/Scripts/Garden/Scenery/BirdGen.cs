using System;
using System.Numerics;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    /// <summary>Loài chim nhỏ ghé vườn: sẻ nâu, oanh ngực cam, bạc má xanh vàng.</summary>
    public enum BirdKind { Sparrow = 0, Robin = 1, Tit = 2 }

    /// <summary>
    /// Lưới chim nhỏ dựng bằng code (23/12, vườn yên bình hơn): thân cong liền từ đuôi tới đỉnh đầu, màu theo từng loài (lưng, ngực, bụng, má, mũ).
    /// 2 dáng: đứng (cánh xếp, có chân; gốc = giữa 2 bàn chân) và bay (thân nằm ngang, gốc = giữa thân; cánh là lưới riêng để đập). Đầu nhìn +Z.
    /// </summary>
    public static class BirdGen
    {
        /// <summary>To hơn chim thật một chút cho hợp cỡ bé: từ mỏ tới chóp đuôi ~0,24 m, đứng cao ~0,19 m.</summary>
        public const float Scale = 1.25f;

        /// <summary>Vai (gốc cánh) khi bay, trong khung thân: x theo bên.</summary>
        public static readonly Vector3 Shoulder = new Vector3(0.026f, 0.012f, 0.012f) * Scale;

        /// <summary>Độ cao giữa thân khi đứng (nối dáng đứng với dáng bay cho khỏi giật).</summary>
        public const float BodyHeight = 0.078f * Scale;

        private static readonly Vector4 Shine = new Vector4(0.12f, 0f, 0f, 0f);

        private sealed class Look
        {
            public Vector4 Crown, Cheek, Throat, Breast, Belly, Back, Wing, Bar, Beak, Leg;
            public bool Stripe;
        }

        private static Look Of(BirdKind k)
        {
            Vector4 h(string s) => Pal.Hex(s);
            switch (k)
            {
                case BirdKind.Robin:
                    return new Look
                    {
                        Crown = h("#7D6C52"), Cheek = h("#DB7A40"), Throat = h("#DB7A40"), Breast = h("#E08244"), Belly = h("#EFE9DC"), Back = h("#84725A"),
                        Wing = h("#6C5C46"), Bar = h("#A89878"), Beak = h("#3B322A"), Leg = h("#7A5A48"),
                    };
                case BirdKind.Tit:
                    return new Look
                    {
                        Crown = h("#4482C8"), Cheek = h("#F6F4EC"), Throat = h("#2B3444"), Breast = h("#F2D350"), Belly = h("#F5E188"), Back = h("#8FA55E"),
                        Wing = h("#4B7FB8"), Bar = h("#F4F2EA"), Beak = h("#2E2E30"), Leg = h("#5C6470"), Stripe = true,
                    };
                default:
                    return new Look
                    {
                        Crown = h("#74573F"), Cheek = h("#DDD4C5"), Throat = h("#3B302A"), Breast = h("#CDC0AA"), Belly = h("#EAE2D4"), Back = h("#94704C"),
                        Wing = h("#6B4B33"), Bar = h("#EEE7D9"), Beak = h("#3A342E"), Leg = h("#8A6A55"),
                    };
            }
        }

        /// <summary>1 vòng của khối cong: tâm (x, y, z) và 2 bán kính (ngang, lưng-bụng).</summary>
        private readonly struct Ring
        {
            public readonly Vector3 C;
            public readonly float Rx, Ry;

            public Ring(float x, float y, float z, float rx, float ry)
            {
                C = new Vector3(x, y, z) * Scale;
                Rx = rx * Scale;
                Ry = ry * Scale;
            }
        }

        /// <summary>Màu theo: dọc khối 0..1, phía lưng (1) / bụng (−1), pháp tuyến.</summary>
        private delegate Vector4 LoftPaint(float along, float dorsal, Vector3 normal);

        /// <summary>Khối cong nối các vòng (đường tâm nằm trong mặt phẳng đứng dọc thân). Hai đầu khép lại bằng 1 điểm.</summary>
        private static void Loft(MeshData m, Ring[] r, int sides, LoftPaint paint)
        {
            int n = r.Length, start = m.VertexCount;
            for (int i = 0; i < n; i++)
            {
                Vector3 d = r[Math.Min(n - 1, i + 1)].C - r[Math.Max(0, i - 1)].C;
                float len = d.Length();
                Vector3 t = d / len, u = Vector3.Normalize(new Vector3(0f, t.Z, -t.Y));   // u = phía lưng
                float slope = (r[Math.Min(n - 1, i + 1)].Ry - r[Math.Max(0, i - 1)].Ry) / len;
                for (int k = 0; k < sides; k++)
                {
                    float a = k * 2f * Pi / sides, c = (float)Math.Cos(a), s = (float)Math.Sin(a);
                    Vector3 p = r[i].C + u * (c * r[i].Ry) + Vector3.UnitX * (s * r[i].Rx);
                    Vector3 nrm = Vector3.Normalize(u * (c / r[i].Ry) + Vector3.UnitX * (s / r[i].Rx));
                    nrm = Vector3.Normalize(nrm - t * slope);
                    m.AddVertex(p, nrm, paint(i / (n - 1f), c, nrm), default, Shine);
                }
            }
            for (int i = 0; i + 1 < n; i++)
            for (int k = 0; k < sides; k++)
            {
                int a = start + i * sides + k, b = start + i * sides + (k + 1) % sides;
                m.AddQuad(SceneryMat.Solid, a, a + sides, b + sides, b);
            }
            Vector3 t0 = Vector3.Normalize(r[0].C - r[1].C), t1 = Vector3.Normalize(r[n - 1].C - r[n - 2].C);
            int e0 = m.AddVertex(r[0].C + t0 * (r[0].Ry * 0.6f), t0, paint(0f, 0f, t0), default, Shine);
            int e1 = m.AddVertex(r[n - 1].C + t1 * (r[n - 1].Ry * 0.6f), t1, paint(1f, 0f, t1), default, Shine);
            for (int k = 0; k < sides; k++)
            {
                int k1 = (k + 1) % sides;
                m.AddTri(SceneryMat.Solid, e0, start + k, start + k1);
                m.AddTri(SceneryMat.Solid, e1, start + (n - 1) * sides + k1, start + (n - 1) * sides + k);
            }
        }

        private static Vector4 BodyColor(Look l, float along, float headAt, float dorsal, Vector3 n)
        {
            // thân: lưng / bụng, ngực đậm hơn ở nửa trước
            Vector4 under = Pal.Lerp(l.Belly, l.Breast, Smooth(headAt - 0.38f, headAt - 0.12f, along));
            Vector4 c = Pal.Lerp(under, l.Back, Smooth(-0.05f, 0.35f, dorsal));
            // đầu: mũ ở trên, má 2 bên, họng phía trước dưới
            Vector4 head = Pal.Lerp(l.Cheek, l.Crown, Smooth(0.3f, 0.52f, n.Y));
            head = Pal.Lerp(head, l.Crown, Smooth(0.45f, 0.85f, dorsal));
            head = Pal.Lerp(head, l.Throat, Smooth(-0.1f, -0.4f, n.Y));
            if (l.Stripe && Math.Abs(n.X) > 0.35f) head = Pal.Lerp(head, l.Throat, Smooth(0.13f, 0.03f, Math.Abs(n.Y - 0.16f)));
            float h = Smooth(headAt - 0.04f, headAt + 0.05f, along);
            c = Pal.Lerp(c, l.Throat, Smooth(headAt - 0.17f, headAt - 0.05f, along) * Smooth(-0.35f, -0.7f, dorsal) * (1f - h));   // yếm dưới cằm
            return Pal.Lerp(c, head, h);
        }

        private static void Face(MeshData m, Look l, Vector3 beak, Vector3 tip, Vector3 eye)
        {
            var path = new[] { new Ring(0f, beak.Y, beak.Z, 0.0085f, 0.0075f), new Ring(0f, (beak.Y * 2f + tip.Y) / 3f, (beak.Z * 2f + tip.Z) / 3f, 0.006f, 0.0055f), new Ring(0f, tip.Y, tip.Z, 0.0014f, 0.0012f) };
            Loft(m, path, 6, (a, d, n) => l.Beak);
            var black = Pal.Hex("#15110F");
            for (int s = -1; s <= 1; s += 2)
                Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(new Vector3(eye.X * s, eye.Y, eye.Z) * Scale), new Vector3(0.0062f * Scale), 1, null, Shapes.Flat(black), extra: new Vector4(1f, 0f, 0f, 0f));
        }

        /// <summary>Chim đứng, cánh xếp sát thân. Gốc = giữa 2 bàn chân.</summary>
        public static MeshData Standing(BirdKind kind)
        {
            Look l = Of(kind);
            var m = new MeshData("Bird_" + kind);
            Loft(m, new[]
            {
                new Ring(0f, 0.060f, -0.060f, 0.010f, 0.008f), new Ring(0f, 0.064f, -0.044f, 0.026f, 0.022f), new Ring(0f, 0.070f, -0.020f, 0.038f, 0.034f),
                new Ring(0f, 0.078f, 0.006f, 0.044f, 0.041f), new Ring(0f, 0.091f, 0.027f, 0.042f, 0.040f), new Ring(0f, 0.109f, 0.038f, 0.035f, 0.035f),
                new Ring(0f, 0.126f, 0.043f, 0.034f, 0.034f), new Ring(0f, 0.142f, 0.045f, 0.027f, 0.028f), new Ring(0f, 0.152f, 0.045f, 0.012f, 0.013f),
            }, 12, (a, d, n) => BodyColor(l, a, 0.62f, d, n));
            Face(m, l, new Vector3(0f, 0.126f, 0.074f), new Vector3(0f, 0.121f, 0.098f), new Vector3(0.0262f, 0.132f, 0.061f));
            // đuôi chếch xuống
            Loft(m, new[] { new Ring(0f, 0.063f, -0.050f, 0.011f, 0.007f), new Ring(0f, 0.053f, -0.084f, 0.013f, 0.0045f), new Ring(0f, 0.042f, -0.120f, 0.016f, 0.0025f) }, 8,
                 (a, d, n) => Pal.Lerp(l.Back, Pal.Mul(l.Wing, 0.75f), Smooth(0.1f, 0.6f, a)));
            for (int s = -1; s <= 1; s += 2)
            {
                // cánh xếp: phiến dẹt ôm sườn, chóp thon về phía đuôi, 1 vạch sáng ngang
                Loft(m, new[]
                {
                    new Ring(0.034f * s, 0.094f, 0.026f, 0.005f, 0.008f), new Ring(0.040f * s, 0.089f, 0.011f, 0.009f, 0.021f), new Ring(0.039f * s, 0.080f, -0.014f, 0.009f, 0.024f),
                    new Ring(0.029f * s, 0.070f, -0.044f, 0.007f, 0.017f), new Ring(0.013f * s, 0.060f, -0.076f, 0.003f, 0.005f),
                }, 8, (a, d, n) => WingColor(l, a, d));
                var hip = new Vector3(0.014f * s, 0.044f, 0.004f) * Scale;
                var knee = new Vector3(0.016f * s, 0.020f, -0.003f) * Scale;
                var foot = new Vector3(0.017f * s, 0.004f, 0.004f) * Scale;
                Shapes.Tube(m, SceneryMat.Solid, new[] { hip, knee, foot }, new[] { 0.0042f, 0.0034f, 0.0034f }, 5, Shapes.Flat(l.Leg));
                for (int toe = -1; toe <= 1; toe++)
                {
                    var end = new Vector3((0.017f + toe * 0.009f) * s, 0.003f, 0.025f) * Scale;
                    Shapes.Tube(m, SceneryMat.Solid, new[] { foot, end }, new[] { 0.0034f, 0.0022f }, 4, Shapes.Flat(l.Leg));
                }
            }
            return m;
        }

        private static Vector4 WingColor(Look l, float along, float dorsal)
        {
            Vector4 c = Pal.Lerp(l.Wing, Pal.Mul(l.Wing, 0.62f), Smooth(0.5f, 1f, along));
            c = Pal.Lerp(c, l.Back, Smooth(0.4f, 0.9f, dorsal) * 0.7f);
            return Pal.Lerp(c, l.Bar, Smooth(0.1f, 0.02f, Math.Abs(along - 0.36f)) * Smooth(0.35f, -0.1f, dorsal));
        }

        /// <summary>Thân lúc bay (nằm ngang, chân co, đuôi xòe). Gốc = giữa thân. Cánh: <see cref="Wing"/> gắn ở <see cref="Shoulder"/>.</summary>
        public static MeshData Flying(BirdKind kind)
        {
            Look l = Of(kind);
            var m = new MeshData("BirdFly_" + kind);
            Loft(m, new[]
            {
                new Ring(0f, 0f, -0.066f, 0.010f, 0.008f), new Ring(0f, 0f, -0.046f, 0.026f, 0.022f), new Ring(0f, 0.001f, -0.018f, 0.037f, 0.033f), new Ring(0f, 0.003f, 0.010f, 0.041f, 0.037f),
                new Ring(0f, 0.008f, 0.036f, 0.037f, 0.036f), new Ring(0f, 0.013f, 0.054f, 0.033f, 0.033f), new Ring(0f, 0.015f, 0.070f, 0.032f, 0.032f), new Ring(0f, 0.014f, 0.086f, 0.024f, 0.024f),
                new Ring(0f, 0.013f, 0.095f, 0.010f, 0.010f),
            }, 12, (a, d, n) => BodyColor(l, a, 0.64f, d, n));
            Face(m, l, new Vector3(0f, 0.011f, 0.094f), new Vector3(0f, 0.007f, 0.118f), new Vector3(0.0250f, 0.022f, 0.077f));
            Loft(m, new[] { new Ring(0f, 0f, -0.056f, 0.012f, 0.007f), new Ring(0f, 0f, -0.092f, 0.022f, 0.004f), new Ring(0f, -0.002f, -0.128f, 0.032f, 0.002f) }, 8,
                 (a, d, n) => Pal.Lerp(l.Back, Pal.Mul(l.Wing, 0.75f), Smooth(0.1f, 0.6f, a)));
            return m;
        }

        /// <summary>1 cánh mở (side = +1 phải, −1 trái), gốc cánh ở (0,0,0), sải ra theo X: 2 mặt, lông cánh sẫm ở mép sau, vạch sáng ở giữa.</summary>
        public static MeshData Wing(BirdKind kind, int side)
        {
            Look l = Of(kind);
            var m = new MeshData("BirdWing_" + kind + (side < 0 ? "_L" : "_R"));
            float[] x = { 0f, 0.034f, 0.068f, 0.100f, 0.122f, 0.134f };
            float[] lead = { 0.020f, 0.030f, 0.028f, 0.014f, -0.002f, -0.018f };
            float[] trail = { -0.036f, -0.044f, -0.046f, -0.042f, -0.034f, -0.024f };
            float[] chord = { 0f, 0.28f, 0.42f, 0.7f, 1f };
            Vector4 dark = Pal.Mul(l.Wing, 0.6f);
            Vector4[] col = { l.Wing, l.Wing, l.Bar, dark, Pal.Lerp(dark, l.Bar, 0.15f) };
            int nx = x.Length, nc = chord.Length;
            for (int face = 1; face >= -1; face -= 2)
            {
                int start = m.VertexCount;
                for (int i = 0; i < nx; i++)
                for (int j = 0; j < nc; j++)
                {
                    float camber = 0.007f * (float)Math.Sin(Pi * chord[j]) * (1f - 0.6f * i / (nx - 1f));
                    var p = new Vector3(x[i] * side, camber + 0.0012f * face, Lerp(lead[i], trail[i], chord[j])) * Scale;
                    Vector4 c = face > 0 ? col[j] : Pal.Lerp(col[j], l.Belly, 0.45f);
                    m.AddVertex(p, new Vector3(0f, face, 0f), i == nx - 1 ? dark : c, default, Shine);
                }
                bool flip = side * face < 0;
                for (int i = 0; i + 1 < nx; i++)
                for (int j = 0; j + 1 < nc; j++)
                {
                    int a = start + i * nc + j, b = a + nc;
                    if (flip) m.AddQuad(SceneryMat.Solid, a, a + 1, b + 1, b);
                    else m.AddQuad(SceneryMat.Solid, a, b, b + 1, a + 1);
                }
            }
            return m;
        }
    }
}
