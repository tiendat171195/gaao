using System;
using System.Collections.Generic;
using System.Numerics;
using Noise3 = PawAI.Pet.Noise;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    /// <summary>
    /// Cụm nấm lớn của Rừng Nấm (23/12, C# thuần). Model cụm nấm nhỏ chỉ 225 tam giác, phóng lên 1–4 m lộ hết góc cạnh, nên cụm lớn dựng riêng:
    /// mũ cong mượt vành lượn nhẹ, phiến nấm dưới mũ, vảy trắng nổi, vòng váy quanh thân, gốc phình lẫn rêu.
    /// Cùng cỡ gốc với ô Plant_Mushroom (cao 9,4 cm, nửa rộng ~4,8 cm): món tự nhân Scale như nấm nhỏ.
    /// </summary>
    public static class MushroomGen
    {
        /// <summary>Từ cỡ này trở lên dùng cụm nấm lớn; nhỏ hơn vẫn là nấm nhỏ (model ô Plant_Mushroom nếu có file).</summary>
        public const float LargeFrom = 6f;
        private const float Height = 0.094f, Neck = 0.62f;

        /// <summary>Đường viền mũ (bán kính, độ cao) với chiều cao cây = 1: phiến nấm từ cổ ra vành, rồi mặt trên từ vành lên chóp.</summary>
        private static readonly Vector2[] Profile =
        {
            new Vector2(0.07f, 0.672f), new Vector2(0.2f, 0.636f), new Vector2(0.34f, 0.596f), new Vector2(0.386f, 0.584f),
            new Vector2(0.404f, 0.602f), new Vector2(0.4f, 0.648f), new Vector2(0.37f, 0.727f), new Vector2(0.31f, 0.812f),
            new Vector2(0.222f, 0.886f), new Vector2(0.118f, 0.935f), new Vector2(0.0005f, 0.952f),
        };
        private const int Rim = 4;   // từ điểm này trở đi là mặt trên mũ

        private static readonly Vector4 CapTop = Pal.Hex("#8E2A22"), CapMid = Pal.Hex("#AE3A28"), CapRim = Pal.Hex("#CC6A44"),
            Cream = Pal.Hex("#F2E7CF"), GillDark = Pal.Hex("#A98F69"), StemLow = Pal.Hex("#C6B592"), Moss = Pal.Hex("#5F7434"), Wart = Pal.Hex("#F7EFDC");

        /// <summary>Cụm 3 cây: 1 cây chính đứng gần thẳng, 2 cây con ngả ra ngoài. `scale` = cỡ món (chỉ để chọn số mặt, không co giãn lưới).</summary>
        public static MeshData Cluster(int seed, float scale)
        {
            var m = new MeshData("MushroomLarge" + seed);
            var rnd = new SceneryRng(seed * 53 + 7);
            int sides = scale >= 20f ? 28 : 16;
            float a = rnd.Range(0f, 2f * Pi);
            One(m, rnd, Vector3.Zero, 1f, a, rnd.Range(0.03f, 0.09f), sides, scale >= 20f ? 19 : 12);
            for (int i = 0; i < 2; i++)
            {
                a += rnd.Range(1.9f, 2.7f);
                float k = i == 0 ? rnd.Range(0.5f, 0.6f) : rnd.Range(0.3f, 0.4f);
                float d = (i == 0 ? 0.24f : 0.2f) * Height;
                One(m, rnd, new Vector3((float)Math.Cos(a) * d, 0f, (float)Math.Sin(a) * d), k, a, rnd.Range(0.22f, 0.32f), sides * 2 / 3, scale >= 20f ? 10 : 7);
            }
            return m;
        }

        /// <summary>1 cây nấm ở `at`, cao `k` lần cây chính, ngả về góc `dirA` một đoạn `lean` (phần chiều cao).</summary>
        private static void One(MeshData m, SceneryRng rnd, Vector3 at, float k, float dirA, float lean, int sides, int warts)
        {
            float s = Height * k;
            var dir = new Vector3((float)Math.Cos(dirA), 0f, (float)Math.Sin(dirA));
            float w1 = rnd.Range(0f, 6.28f), w2 = rnd.Range(0f, 6.28f), droop = rnd.Range(0.012f, 0.03f), n0 = rnd.Range(0f, 50f);

            // thân: gốc phình, hơi cong theo hướng ngả; thớ dọc (Extra.z), rêu bám gốc
            var path = new List<Vector3>();
            var rad = new List<float>();
            const int n = 7;
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n;
                path.Add(at + dir * (lean * t * t * s) + new Vector3(0f, (t * (Neck + 0.045f) - (i == 0 ? 0.04f : 0f)) * s, 0f));
                rad.Add((0.078f + 0.062f * (float)Math.Exp(-t * 5.5f) + 0.012f * Smooth(0.75f, 1f, t)) * s);
            }
            Shapes.Tube(m, SceneryMat.Solid, path, rad, Math.Max(8, sides / 2), (p, nr) =>
            {
                float v = Noise3.Value(new Vector3((float)Math.Cos(p.X * 6.28f) * 2.5f, p.Y * 3f, (float)Math.Sin(p.X * 6.28f) * 2.5f + n0));
                Vector4 c = Pal.Mul(Pal.Lerp(StemLow, Cream, Smooth(0f, 0.55f, p.Y)), 0.84f + 0.24f * v);
                c = Pal.Lerp(c, Moss, 0.75f * Smooth(0.3f, 0.02f, p.Y + (v - 0.5f) * 0.25f));
                return Pal.WithA(Pal.Mul(c, Lerp(1f, 0.62f, Smooth(0.86f, 1f, p.Y))), 0f);   // khuất dưới mũ
            }, false, false, extra: new Vector4(0.05f, 0f, 0.45f, 0f));

            // mũ: nghiêng theo thân, vành lượn
            float tilt = (float)Math.Atan2(lean * 1.6f, Neck);
            Matrix4x4 xf = Matrix4x4.CreateTranslation(0f, -Neck, 0f) * Matrix4x4.CreateScale(s)
                           * Matrix4x4.CreateFromAxisAngle(new Vector3(dir.Z, 0f, -dir.X), tilt) * Matrix4x4.CreateTranslation(at + dir * (lean * s) + new Vector3(0f, Neck * s, 0f));
            Matrix4x4 nm = MeshData.NormalMatrix(xf);
            float Wave(float a) => 1f + 0.035f * (float)Math.Sin(3f * a + w1) + 0.022f * (float)Math.Sin(5f * a + w2);
            float Drop(float a, float r) => droop * (float)Math.Pow(r / 0.4f, 3) * (1f + (float)Math.Sin(2f * a + w2));
            int start = m.VertexCount, rows = Profile.Length;
            for (int i = 0; i < rows; i++)
            {
                Vector2 q = Profile[i], tg = Profile[Math.Min(rows - 1, i + 1)] - Profile[Math.Max(0, i - 1)];
                Vector2 pn = Vector2.Normalize(new Vector2(tg.Y, -tg.X));
                bool top = i >= Rim;
                for (int j = 0; j <= sides; j++)
                {
                    float a = j / (float)sides * 2f * Pi, ca = (float)Math.Cos(a), sa = (float)Math.Sin(a);
                    float r = q.X * Wave(a);
                    var local = new Vector3(r * ca, q.Y - Drop(a, q.X), r * sa);
                    float v = Noise3.Fbm(new Vector3(local.X * 9f + n0, local.Y * 9f, local.Z * 9f), 2);
                    Vector4 c;
                    if (top)
                    {
                        float t = q.X / 0.4f;
                        c = Pal.Lerp(Pal.Lerp(CapTop, CapMid, Smooth(0f, 0.6f, t)), CapRim, Smooth(0.6f, 1.05f, t + (v - 0.5f) * 0.3f) * 0.75f);
                        c = Pal.Mul(c, 0.8f + 0.42f * v);
                    }
                    else c = Pal.Mul(Pal.Lerp(GillDark, Cream, j % 2 == 0 ? 0.85f : 0.3f), Lerp(0.5f, 0.95f, q.X / 0.4f));   // phiến nấm: khe sáng tối xen nhau, trong tối
                    m.AddVertex(Vector3.Transform(local, xf), Vector3.Normalize(Vector3.TransformNormal(new Vector3(pn.X * ca, pn.Y, pn.X * sa), nm)),
                                Pal.WithA(c, 0f), default, new Vector4(top ? 0.32f : 0.03f, 0f, 0f, 0f));
                }
            }
            for (int i = 0; i + 1 < rows; i++)
            for (int j = 0; j < sides; j++)
            {
                int v = start + i * (sides + 1) + j;
                if (i == rows - 2) m.AddTri(SceneryMat.Solid, v, v + sides + 1, v + 1);
                else m.AddQuad(SceneryMat.Solid, v, v + sides + 1, v + sides + 2, v + 1);
            }

            // vảy trắng: vòm dẹt bám đúng mặt mũ, to nhỏ lẫn lộn, thưa dần ra vành
            Vector3 OnCap(float x, float z, float lift, out Vector3 nr)
            {
                float a = (float)Math.Atan2(z, x), r = (float)Math.Sqrt(x * x + z * z), q = Math.Min(r / Wave(a), 0.4f);
                int i = Rim + 1;
                while (i < rows - 2 && Profile[i + 1].X > q) i++;
                Vector2 p0 = Profile[i], p1 = Profile[i + 1], d = p1 - p0;
                float y = p0.Y + d.Y * Clamp01((q - p0.X) / d.X);
                Vector2 pn = Vector2.Normalize(new Vector2(d.Y, -d.X));
                nr = r > 1e-4f ? new Vector3(pn.X * x / r, pn.Y, pn.X * z / r) : Vector3.UnitY;
                return new Vector3(x, y - Drop(a, q), z) + nr * lift;
            }
            float w0 = rnd.Range(0f, 6.28f);
            for (int i = 0; i < warts; i++)
            {
                float d = 0.37f * (float)Math.Sqrt((i + 0.35f) / warts) * rnd.Range(0.94f, 1.04f), a = w0 + i * 2.39996f;
                float cx = (float)Math.Cos(a) * d, cz = (float)Math.Sin(a) * d, size = rnd.Range(0.022f, 0.044f) * Lerp(1.1f, 0.8f, d / 0.4f);
                const int seg = 7;
                Vector3 c0 = OnCap(cx, cz, size * 0.36f, out Vector3 cn);
                int first = m.AddVertex(Vector3.Transform(c0, xf), Vector3.Normalize(Vector3.TransformNormal(cn, nm)), Pal.WithA(Wart, 0f), default, new Vector4(0.05f, 0f, 0f, 0f));
                Vector3 side = Vector3.Normalize(Vector3.Cross(cn, Math.Abs(cn.Y) < 0.95f ? Vector3.UnitY : Vector3.UnitX)), up = Vector3.Cross(side, cn);
                for (int ring = 0; ring < 2; ring++)
                for (int j = 0; j < seg; j++)
                {
                    float b = j / (float)seg * 2f * Pi, rr = size * (ring == 0 ? 0.62f : 1f) * (0.84f + 0.32f * Rand(i * 31 + j, sides, 911));
                    Vector3 o = side * ((float)Math.Cos(b) * rr) + up * ((float)Math.Sin(b) * rr);
                    Vector3 p = OnCap(cx + o.X, cz + o.Z, ring == 0 ? size * 0.27f : -0.003f, out Vector3 pn2);
                    Vector3 nr2 = Vector3.Normalize(pn2 + Vector3.Normalize(o) * (ring == 0 ? 0.35f : 1.3f));
                    m.AddVertex(Vector3.Transform(p, xf), Vector3.Normalize(Vector3.TransformNormal(nr2, nm)), Pal.WithA(Pal.Mul(Wart, ring == 0 ? 0.97f : 0.74f), 0f), default, new Vector4(0.05f, 0f, 0f, 0f));
                }
                for (int j = 0; j < seg; j++)
                {
                    int j1 = (j + 1) % seg, i0 = first + 1 + j, i1 = first + 1 + j1;
                    Wound(m, first, i0, i1, cn, nm);
                    Wound(m, i0, i0 + seg, i1 + seg, cn, nm);
                    Wound(m, i0, i1 + seg, i1, cn, nm);
                }
            }

            // vòng váy quanh thân
            if (k < 0.45f) return;
            Vector3 At(float y) => at + dir * (lean * (y / Neck) * (y / Neck) * s) + new Vector3(0f, y * s, 0f);
            int skirt = m.VertexCount, ss = Math.Max(10, sides * 2 / 3);
            for (int i = 0; i < 3; i++)
            {
                float r = i == 0 ? 0.074f : i == 1 ? 0.118f : 0.152f, y = i == 0 ? 0.53f : i == 1 ? 0.497f : 0.452f;
                for (int j = 0; j <= ss; j++)
                {
                    float a = j / (float)ss * 2f * Pi, ruffle = i == 2 ? 0.012f * (float)Math.Sin(a * 6f + w1) : 0f;
                    var o = new Vector3((float)Math.Cos(a), 0f, (float)Math.Sin(a));
                    m.AddVertex(At(y + ruffle) + o * ((r + ruffle) * s), Vector3.Normalize(o + new Vector3(0f, 0.75f, 0f)), Pal.WithA(Pal.Mul(Cream, i == 0 ? 0.75f : i == 1 ? 0.95f : 1f), 0f), default, new Vector4(0.05f, 0f, 0.3f, 0f));
                }
            }
            for (int i = 0; i < 2; i++)
            for (int j = 0; j < ss; j++)
            {
                int v = skirt + (i + 1) * (ss + 1) + j;   // vòng dưới → vòng trên: mặt ngoài
                m.AddQuad(SceneryMat.Solid, v, v - ss - 1, v - ss, v + 1);
            }
        }

        /// <summary>Tam giác tự chọn chiều quay để mặt trước nhìn theo `outward` (khung của mũ).</summary>
        private static void Wound(MeshData m, int a, int b, int c, Vector3 outward, Matrix4x4 nm)
        {
            Vector3 f = Vector3.Cross(m.Pos[b] - m.Pos[a], m.Pos[c] - m.Pos[a]);
            if (Vector3.Dot(f, Vector3.TransformNormal(outward, nm)) >= 0f) m.AddTri(SceneryMat.Solid, a, b, c);
            else m.AddTri(SceneryMat.Solid, a, c, b);
        }
    }
}
