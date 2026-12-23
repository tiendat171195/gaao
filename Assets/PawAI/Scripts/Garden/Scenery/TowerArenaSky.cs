using System;
using System.Collections.Generic;
using System.Numerics;
using static PawAI.Garden.Scenery.ArenaKit;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    /// <summary>
    /// Trời của 10 sân đấu tháp (22/12, C# thuần): thấy lúc ra trận, lúc thắng và ở mép trên màn khi đánh. Gốc lưới = mắt máy quay, +Z = hướng cổng.
    ///  * <see cref="Sky"/>: vòm màu + 2-3 dải núi / rừng xa + bóng công trình của chủ đề + mây (shader PawAI/Sky, không sương, 1 lượt vẽ mỗi loại).
    ///    Màu đỉnh R = vị trí trên dải màu chân trời → đỉnh trời, nên bóng xa luôn hợp tông trời.
    ///  * <see cref="Heaven"/>: trăng / mặt trời, sao, sao băng, cực quang, cầu vồng, sét xa, cửa sổ sáng đèn (PawAI/ArenaFlow kiểu 3, cộng sáng).
    /// </summary>
    public static partial class TowerArenaScenery
    {
        private const float SkyR = 118f;

        private static Vector3 Sphere(float az, float el, float r = SkyR) => new Vector3((float)(Math.Sin(az) * Math.Cos(el)), (float)Math.Sin(el), (float)(Math.Cos(az) * Math.Cos(el))) * r;

        // ------------------------------------------------------------------ bóng xa

        private static int Dot(MeshData m, float az, float el, float tone)
        {
            Vector3 p = Sphere(az, el);
            return m.AddVertex(p, Vector3.Normalize(-p), new Vector4(Clamp01(tone), 0f, 0f, 1f));
        }

        /// <summary>Dải núi vòng quanh: `top(az)` = độ cao (rad), đỉnh màu `t1`, chân tan vào chân trời màu `t0`.</summary>
        private static void Ridge(MeshData m, int seg, Func<float, float> top, float t1, float t0, float floor = -0.12f)
        {
            int start = m.VertexCount;
            for (int i = 0; i <= seg; i++)
            {
                float az = (i / (float)seg - 0.5f) * 2f * Pi, h = top(az);
                Dot(m, az, floor, t0);
                Dot(m, az, Lerp(floor, h, 0.55f), Lerp(t0, t1, 0.45f));
                Dot(m, az, h, t1);
            }
            for (int i = 0; i < seg; i++)
            for (int k = 0; k < 2; k++)
            {
                int a = start + i * 3 + k;
                m.AddQuad(SceneryMat.Sky, a, a + 1, a + 4, a + 3);
            }
        }

        /// <summary>1 hình bóng (đa giác nhìn được từ tâm): toạ độ x ngang, y lên, nhân `s` rad; màu theo chiều cao từ `t0` tới `t1`.</summary>
        private static void Cut(MeshData m, float az, float el, float s, float t0, float t1, params (float x, float y)[] pts)
        {
            float cx = 0f, cy = 0f, lo = 9f, hi = -9f;
            foreach ((float x, float y) in pts)
            {
                cx += x / pts.Length;
                cy += y / pts.Length;
                lo = Math.Min(lo, y);
                hi = Math.Max(hi, y);
            }
            float T(float y) => Lerp(t0, t1, hi - lo < 1e-4f ? 0f : (y - lo) / (hi - lo));
            int c = Dot(m, az + cx * s, el + cy * s, T(cy)), first = m.VertexCount;
            foreach ((float x, float y) in pts) Dot(m, az + x * s, el + y * s, T(y));
            for (int i = 0; i < pts.Length; i++) m.AddTri(SceneryMat.Sky, c, first + i, first + (i + 1) % pts.Length);
        }

        private static void Bar(MeshData m, float az, float el, float s, float t0, float t1, float x, float y, float w, float h) =>
            Cut(m, az, el, s, t0, t1, (x - w * 0.5f, y), (x + w * 0.5f, y), (x + w * 0.5f, y + h), (x - w * 0.5f, y + h));

        private static void CutMushroom(MeshData m, float az, float el, float s, float t0, float t1)
        {
            Cut(m, az, el, s, t0, t1, (-0.09f, 0f), (0.09f, 0f), (0.06f, 0.75f), (-0.06f, 0.75f));
            var cap = new (float, float)[11];
            for (int i = 0; i <= 8; i++)
            {
                float a = Pi * i / 8f;
                cap[i] = ((float)Math.Cos(a) * 0.52f, 0.68f + (float)Math.Sin(a) * 0.36f);
            }
            cap[9] = (-0.3f, 0.62f);
            cap[10] = (0.3f, 0.62f);
            Cut(m, az, el, s, t0 + (t1 - t0) * 0.6f, t1, cap);
        }

        private static void CutPine(MeshData m, float az, float el, float s, float t0, float t1)
        {
            for (int k = 0; k < 3; k++)
            {
                float w = 0.3f - 0.07f * k, y = 0.1f + 0.24f * k;
                Cut(m, az, el, s, Lerp(t0, t1, 0.3f * k), Lerp(t0, t1, 0.4f + 0.3f * k), (-w, y), (w, y), (0f, y + 0.46f));
            }
        }

        /// <summary>Tháp canh: thân, vành răng cưa, mái nhọn.</summary>
        private static void CutTower(MeshData m, float az, float el, float w, float h, float t0, float t1, bool roof = true)
        {
            Bar(m, az, el, 1f, t0, t1, 0f, 0f, w, h);
            Bar(m, az, el, 1f, t1, t1, 0f, h - w * 0.1f, w * 1.36f, w * 0.34f);
            for (int k = -1; k <= 1; k++) Bar(m, az, el, 1f, t1, t1, k * w * 0.52f, h + w * 0.2f, w * 0.28f, w * 0.2f);
            if (roof) Cut(m, az, el, 1f, t1, t1 * 1.1f, (-w * 0.56f, h + w * 0.22f), (w * 0.56f, h + w * 0.22f), (0f, h + w * 1.9f));
        }

        /// <summary>Đảo bay: mặt bằng, đáy vót nhọn; `trees` = vài tán cây trên mặt.</summary>
        private static void CutIsland(MeshData m, float az, float el, float s, float t0, float t1, bool trees)
        {
            Cut(m, az, el, s, t0, t1, (-0.62f, 0f), (-0.5f, 0.06f), (0.52f, 0.06f), (0.64f, 0f), (0.42f, -0.16f), (0.24f, -0.3f), (0.1f, -0.5f), (-0.06f, -0.56f), (-0.2f, -0.34f), (-0.44f, -0.18f));
            if (!trees) return;
            foreach ((float x, float r) in new[] { (-0.3f, 0.15f), (-0.08f, 0.2f), (0.2f, 0.13f) })
            {
                Bar(m, az, el, s, t1, t1, x, 0.05f, 0.035f, 0.14f);
                var leaf = new (float, float)[9];
                for (int i = 0; i < 9; i++) leaf[i] = (x + (float)Math.Cos(i / 9f * 2f * Pi) * r, 0.2f + r * 0.7f + (float)Math.Sin(i / 9f * 2f * Pi) * r * 0.85f);
                Cut(m, az, el, s, t0, t1 * 1.05f, leaf);
            }
        }

        private static void Cloud(MeshData m, float az, float el, float w, float h, float a = 1f)
        {
            Vector3 c = Sphere(az, el, SkyR * 0.97f), back = Vector3.Normalize(-c), right = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, back));
            int from = m.VertexCount;
            Shapes.Card(m, SceneryMat.Sky, c, right * w, Vector3.Cross(back, right) * h, Vector2.Zero, Vector2.One, new Vector4(1f, 1f, 0f, a), back, 1f, 1f);
            for (int i = from; i < m.VertexCount; i++) m.Col[i] = new Vector4(1f, 1f, 0f, a);
        }

        private static float Hills(float az, float freq, int seed, int oct = 3) => Fbm((float)Math.Cos(az) * freq + 9f, (float)Math.Sin(az) * freq + seed * 0.37f, oct, 760 + seed);

        /// <summary>Răng cưa: đỉnh nhọn (núi đá, tinh thể) thay vì đồi tròn.</summary>
        private static float Jag(float az, float freq, int seed)
        {
            float v = Hills(az, freq, seed, 4);
            return 1f - Math.Abs(v - 0.5f) * 3.2f;
        }

        /// <summary>Vòm trời: màu theo độ cao (0 = chân trời, 1 = đỉnh).</summary>
        private static void Dome(MeshData m)
        {
            const int segs = 28, rings = 9;
            for (int r = 0; r <= rings; r++)
            for (int s = 0; s <= segs; s++)
            {
                float t = r / (float)rings, el = Lerp(-0.42f, Pi * 0.5f, t * t * 0.55f + t * 0.45f), az = (s / (float)segs - 0.5f) * 2f * Pi;
                Dot(m, az, el, el <= 0f ? 0f : (float)Math.Pow(Clamp01((float)Math.Sin(el) * 1.25f), 1.15));
            }
            for (int r = 0; r < rings; r++)
            for (int s = 0; s < segs; s++)
            {
                int a = r * (segs + 1) + s;
                m.AddQuad(SceneryMat.Sky, a, a + segs + 1, a + segs + 2, a + 1);
            }
        }

        /// <summary>Vòm trời + bóng xa của chủ đề.</summary>
        public static MeshData Sky(int theme)
        {
            var m = new MeshData("ArenaSky");
            Dome(m);
            var rnd = new SceneryRng(61 + theme);
            float R(float a, float b) => rnd.Range(a, b);
            switch (theme)
            {
                case 0:   // rừng nấm khổng lồ chồng lớp
                    Ridge(m, 60, az => 0.05f + 0.1f * Hills(az, 2.2f, 1), 0.16f, 0.03f);
                    for (int i = 0; i < 24; i++) CutMushroom(m, i * 2f * Pi / 24f + R(-0.08f, 0.08f), 0.0f, R(0.15f, 0.28f), 0.05f, R(0.2f, 0.28f));
                    Ridge(m, 60, az => 0.02f + 0.09f * Hills(az, 3.4f, 2), 0.36f, 0.08f);
                    for (int i = 0; i < 22; i++) CutMushroom(m, i * 2f * Pi / 22f + R(-0.09f, 0.09f), -0.03f, R(0.1f, 0.19f), 0.14f, R(0.42f, 0.56f));
                    break;
                case 1:   // núi thuỷ mặc nhiều lớp trong sương + chùa
                    Ridge(m, 72, az => 0.09f + 0.22f * (float)Math.Pow(Hills(az, 2.4f, 3), 2.0) * 2f, 0.14f, 0f);
                    Ridge(m, 72, az => 0.05f + 0.17f * (float)Math.Pow(Hills(az, 3.6f, 4), 2.0) * 2f, 0.27f, 0.01f);
                    foreach ((float az, float s) in new[] { (-0.15f, 0.15f), (2.2f, 0.16f) })   // chùa 3 tầng mái cong
                        for (int k = 0; k < 3; k++)
                        {
                            float w = 0.3f - 0.07f * k, y = 0.3f + 0.27f * k;
                            Bar(m, az, 0.02f, s, 0.2f, 0.44f, 0f, y - 0.05f, w * 1.1f, 0.2f);
                            Cut(m, az, 0.02f, s, 0.4f, 0.5f, (-w * 1.35f, y + 0.16f), (-w * 0.8f, y + 0.13f), (w * 0.8f, y + 0.13f), (w * 1.35f, y + 0.16f), (w * 0.45f, y + 0.28f), (-w * 0.45f, y + 0.28f));
                        }
                    Ridge(m, 72, az => -0.01f + 0.12f * Hills(az, 4.6f, 5), 0.42f, 0.03f);
                    break;
                case 2:   // đồi xanh lượn sóng + đảo bay
                    foreach ((float az, float el, float s) in new[] { (-0.04f, 0.2f, 0.075f), (0.2f, 0.27f, 0.055f), (0.6f, 0.17f, 0.12f), (-0.9f, 0.22f, 0.13f), (2.4f, 0.2f, 0.12f), (-2.5f, 0.26f, 0.1f) }) CutIsland(m, az, el, s, 0.16f, 0.4f, true);
                    Ridge(m, 60, az => 0.05f + 0.13f * Hills(az, 1.9f, 6), 0.2f, 0.01f);
                    Ridge(m, 60, az => 0.01f + 0.11f * Hills(az, 2.8f, 7), 0.42f, 0.06f);
                    break;
                case 3:   // hang: vách tinh thể + nhũ đá treo
                    Ridge(m, 96, az => 0.12f + 0.16f * Jag(az, 4.4f, 8), 0.12f, 0.02f);
                    for (int i = 0; i < 30; i++)
                    {
                        float az = i * 2f * Pi / 30f + R(-0.08f, 0.08f), w = R(0.024f, 0.055f), h = R(0.16f, 0.36f), lean = R(-0.03f, 0.03f);
                        Cut(m, az, -0.05f, 1f, 0.05f, R(0.26f, 0.4f), (-w, 0f), (w, 0f), (w * 0.8f + lean, h * 0.72f), (lean, h), (-w * 0.8f + lean, h * 0.72f));
                    }
                    for (int i = 0; i < 26; i++)
                    {
                        float az = i * 2f * Pi / 26f + R(-0.1f, 0.1f), w = R(0.02f, 0.05f), h = R(0.2f, 0.42f);
                        Cut(m, az, 0.62f, 1f, 0.62f, 0.9f, (-w, 0f), (w, 0f), (w * 0.3f, -h * 0.7f), (0f, -h), (-w * 0.3f, -h * 0.7f));
                    }
                    break;
                case 4:   // núi lửa + vách đá nhọn
                    Ridge(m, 96, az => 0.04f + 0.09f * Jag(az, 3.2f, 9), 0.22f, 0.02f);
                    foreach ((float az, float s) in new[] { Volcanoes[0], Volcanoes[1], Volcanoes[2] })
                        Cut(m, az, -0.04f, s, 0.5f, 0.86f, (-1.05f, 0f), (1.05f, 0f), (0.62f, 0.26f), (0.34f, 0.58f), (0.17f, 0.86f), (0.06f, 0.81f), (-0.05f, 0.84f), (-0.17f, 0.88f), (-0.33f, 0.58f), (-0.6f, 0.28f));
                    Ridge(m, 96, az => -0.02f + 0.075f * Jag(az, 5.2f, 10), 0.6f, 0.12f);
                    break;
                case 5:   // rừng ngập mặn: tán cây dày + dây rủ
                    Ridge(m, 72, az => 0.05f + 0.1f * Hills(az, 4.4f, 11), 0.18f, 0.02f);
                    for (int i = 0; i < 26; i++)
                    {
                        float az = i * 2f * Pi / 26f + R(-0.1f, 0.1f), s = R(0.15f, 0.27f), k = R(-0.12f, 0.12f), tone = R(0.36f, 0.5f);
                        Cut(m, az, -0.04f, s, 0.12f, tone, (-0.12f, 0f), (0.12f, 0f), (0.05f + k * 0.5f, 0.4f), (0.07f + k, 0.75f), (-0.03f + k, 0.75f), (-0.06f + k * 0.5f, 0.4f));
                        for (int q = 0; q < 3; q++)   // tán dẹt nhiều tầng
                        {
                            float x = k + (q - 1) * 0.3f, y = 0.72f + (q == 1 ? 0.16f : 0f), w = R(0.24f, 0.36f);
                            Cut(m, az, -0.04f, s, tone * 0.8f, tone, (x - w, y), (x - w * 0.5f, y + 0.12f), (x + w * 0.4f, y + 0.14f), (x + w, y + 0.02f), (x + w * 0.5f, y - 0.05f), (x + w * 0.36f, y - 0.24f), (x + w * 0.2f, y - 0.05f), (x - w * 0.3f, y - 0.05f), (x - w * 0.42f, y - 0.3f), (x - w * 0.56f, y - 0.05f));
                        }
                    }
                    Ridge(m, 72, az => -0.01f + 0.09f * Hills(az, 6.5f, 12), 0.62f, 0.2f);
                    break;
                case 6:   // núi tuyết lớp lớp + rừng thông
                    Ridge(m, 110, az => 0.07f + 0.13f * Jag(az, 4.2f, 13), 0.2f, 0.01f);
                    Ridge(m, 110, az => 0.02f + 0.09f * Jag(az, 6.1f, 14), 0.4f, 0.03f);
                    for (int i = 0; i < 70; i++) CutPine(m, i * 2f * Pi / 70f + R(-0.04f, 0.04f), -0.04f, R(0.055f, 0.12f), 0.3f, 0.6f);
                    break;
                case 7:   // cồn cát + kim tự tháp + thành cổ
                    Ridge(m, 60, az => 0.03f + 0.05f * Hills(az, 1.6f, 15), 0.16f, 0f);
                    foreach ((float az, float s) in new[] { (-0.16f, 0.2f), (0.17f, 0.13f), (0.8f, 0.2f), (-0.9f, 0.16f), (1.7f, 0.2f), (-1.9f, 0.22f), (2.8f, 0.18f) })
                    {
                        Cut(m, az, -0.02f, s, 0.12f, 0.3f, (-0.8f, 0f), (0.12f, 0f), (0f, 0.78f));   // mặt sáng
                        Cut(m, az, -0.02f, s, 0.24f, 0.52f, (0.12f, 0f), (0.86f, 0f), (0f, 0.78f));   // mặt khuất nắng
                    }
                    Ridge(m, 60, az => -0.02f + 0.07f * Hills(az, 2.6f, 16), 0.4f, 0.1f);
                    break;
                case 8:   // lâu đài: nhiều tháp nhọn + tường thành
                    Ridge(m, 96, az => 0.03f + 0.08f * Jag(az, 3.4f, 17), 0.2f, 0.03f);
                    foreach ((float az, float w, float h) in CastleTowers()) CutTower(m, az, -0.04f, w, h, 0.18f, 0.7f);
                    Ridge(m, 220, az => 0.022f + ((int)Math.Floor((az + 9f) * 50f) % 2 == 0 ? 0.011f : 0f), 0.78f, 0.24f);
                    break;
                default:   // các đỉnh tháp nhô lên khỏi mây dông
                    foreach ((float az, float w, float h) in new[] { (-0.19f, 0.034f, 0.17f), (0.17f, 0.03f, 0.22f), (0.4f, 0.045f, 0.16f), (-0.55f, 0.05f, 0.2f), (0.95f, 0.04f, 0.22f), (-1.2f, 0.04f, 0.18f), (1.7f, 0.05f, 0.2f), (-1.9f, 0.04f, 0.24f), (2.5f, 0.05f, 0.18f), (-2.7f, 0.045f, 0.22f) }) CutTower(m, az, -0.06f, w, h, 0.26f, 0.62f);
                    for (int i = 0; i < 44; i++) Cloud(m, i * 2f * Pi / 44f + R(-0.05f, 0.05f), R(-0.03f, 0.03f), R(15f, 24f), R(4.5f, 8f));   // mây dày che chân tháp
                    break;
            }
            int clouds = theme == 2 ? 12 : theme == 9 ? 16 : theme == 3 ? 0 : theme == 7 || theme == 6 ? 9 : 7;
            for (int i = 0; i < clouds; i++)
                Cloud(m, i * 2f * Pi / clouds + R(-0.2f, 0.2f), theme == 9 ? R(0.16f, 0.62f) : theme == 2 ? R(0.12f, 0.42f) : R(0.24f, 0.5f), R(17f, 32f) * (theme == 9 ? 1.5f : 1f), R(4.5f, 8.5f) * (theme == 9 ? 1.4f : 1f), theme == 9 || theme == 2 ? 1f : 0.7f);
            return m;
        }

        private static readonly (float az, float s)[] Volcanoes = { (0.09f, 0.2f), (-1.1f, 0.24f), (2.3f, 0.26f) };

        private static IEnumerable<(float az, float w, float h)> CastleTowers() => new[]
        {
            (-0.24f, 0.034f, 0.2f), (-0.15f, 0.026f, 0.15f), (0.01f, 0.03f, 0.19f), (0.1f, 0.045f, 0.27f), (0.18f, 0.028f, 0.2f), (0.26f, 0.038f, 0.15f), (0.42f, 0.04f, 0.22f), (-0.42f, 0.045f, 0.18f),
            (0.66f, 0.04f, 0.17f), (-0.66f, 0.036f, 0.24f), (1.0f, 0.05f, 0.22f), (-1.0f, 0.045f, 0.19f), (1.5f, 0.045f, 0.24f), (-1.5f, 0.05f, 0.2f), (2.1f, 0.05f, 0.22f), (-2.1f, 0.045f, 0.18f), (2.8f, 0.05f, 0.24f),
        };

        // ------------------------------------------------------------------ thẻ sáng

        /// <summary>1 thẻ cộng sáng (PawAI/ArenaFlow kiểu 3). `hw`, `hh` = nửa rộng / nửa cao (m); hình: 0 quầng, 1 trăng, 2 cột sáng, 3 sao, 4 lửa, 5 sét, 6 hào quang, 7 sao băng, 8 cực quang, 9 cầu vồng.</summary>
        private static void Card(MeshData m, Vector3 at, float hw, float hh, int shape, Vector4 col, float power, float phase = 0f) => TowerSpire.LightCard(m, at, hw, hh, shape, col, power, phase);

        /// <summary>Trăng / mặt trời, sao, cực quang... của chủ đề (cùng khung với <see cref="Sky"/>).</summary>
        public static MeshData Heaven(int theme)
        {
            var m = new MeshData("ArenaHeaven");
            TowerArenaLook look = TowerArenaLook.Of(theme);
            Vector4 a = C(look.GlowA), b = C(look.GlowB), white = Vector4.One;
            var rnd = new SceneryRng(17 + theme);
            void Stars(int n, float lo, float hi, Vector4 c, float power)
            {
                for (int i = 0; i < n; i++)
                {
                    float az = i < n / 2 ? rnd.Range(-0.7f, 0.7f) : rnd.Range(-Pi, Pi), s = rnd.Range(0.35f, 0.95f) * (i % 9 == 0 ? 2.1f : 1f);
                    Card(m, Sphere(az, rnd.Range(lo, hi)), s, s, 3, Pal.Lerp(white, c, rnd.Next() * 0.8f), power * rnd.Range(0.5f, 1.4f), rnd.Next());
                }
            }
            void Meteors(Vector4 c, float power)
            {
                foreach ((float az, float el, float p) in new[] { (0.3f, 0.42f, 0.05f), (-0.1f, 0.36f, 0.4f), (0.45f, 0.3f, 0.72f) }) Card(m, Sphere(az, el), 8f, 0.32f, 7, c, power, p);
            }
            switch (theme)
            {
                case 0:
                    Card(m, Sphere(-0.13f, 0.245f), 17f, 17f, 1, Pal.Lerp(a, white, 0.35f), 0.6f);
                    Card(m, Sphere(-0.13f, 0.245f), 40f, 40f, 0, a, 0.32f);
                    Stars(44, 0.12f, 1f, a, 1.7f);
                    Card(m, Sphere(0.2f, 0.27f), 34f, 11f, 8, a, 0.6f, 0.2f);
                    Card(m, Sphere(-0.9f, 0.4f), 46f, 16f, 8, b, 0.5f, 0.6f);
                    Meteors(Pal.Lerp(white, a, 0.3f), 2.8f);
                    break;
                case 1:
                    Card(m, Sphere(0.13f, 0.2f), 15f, 15f, 1, C("#FFDF9E"), 0.5f);
                    Card(m, Sphere(0.13f, 0.2f), 52f, 52f, 6, C("#FFE3A8"), 0.34f, 0.4f);
                    Card(m, Sphere(0.13f, 0.16f), 60f, 34f, 0, C("#FFDCA0"), 0.26f);
                    break;
                case 2:
                    Card(m, Sphere(0.2f, 0.36f), 15f, 15f, 1, C("#FFF2C4"), 1.1f);
                    Card(m, Sphere(0.2f, 0.36f), 62f, 62f, 6, C("#FFEFB4"), 0.4f, 0.3f);
                    Card(m, Sphere(-0.02f, -0.04f), 44f, 48f, 9, white, 0.34f);
                    break;
                case 3:
                    Stars(60, 0.1f, 1.2f, a, 2f);
                    for (int i = 0; i < 9; i++)   // tia sáng lọt qua trần hang
                        Card(m, Sphere(i * 0.7f - 2.66f + rnd.Range(-0.12f, 0.12f), 0.22f), rnd.Range(4f, 8f), -30f, 2, i % 2 == 0 ? a : b, 0.4f, rnd.Next());
                    Card(m, Sphere(0f, 0.04f), 54f, 20f, 0, a, 0.32f);
                    break;
                case 4:
                    foreach ((float az, float s) in Volcanoes)   // miệng núi rực đỏ, cột lửa phun, 2 dòng dung nham chảy theo sườn
                    {
                        float top = -0.04f + 0.85f * s;
                        Card(m, Sphere(az, top + 0.04f), 100f * s, 84f * s, 0, C("#FF5A1E"), 0.8f);
                        Card(m, Sphere(az, top + 0.17f * s), 18f * s, 34f * s, 4, C("#FF7A2A"), 2.2f, Math.Abs(az));
                        Card(m, Sphere(az - 0.12f * s, top - 0.24f * s), 7f * s, 34f * s, 0, C("#FF8A34"), 2f, 0.3f);
                        Card(m, Sphere(az + 0.2f * s, top - 0.3f * s), 6f * s, 30f * s, 0, C("#FF7A2A"), 1.7f, 0.6f);
                    }
                    Card(m, Sphere(0.1f, 0f), 70f, 18f, 0, C("#FF6A24"), 0.5f);
                    Stars(26, 0.1f, 0.7f, C("#FF8A3C"), 2f);
                    Meteors(C("#FFA04A"), 3.4f);
                    break;
                case 5:
                    Card(m, Sphere(0.1f, 0.24f), 18f, 18f, 1, C("#E4F59A"), 0.6f);
                    Card(m, Sphere(0.1f, 0.24f), 48f, 48f, 0, a, 0.3f);
                    for (int i = 0; i < 12; i++)   // mắt loé trong rừng tối
                    {
                        float az = rnd.Range(-1.1f, 1.1f), el = rnd.Range(0.03f, 0.13f), p = rnd.Next();
                        foreach (float s in new[] { -0.011f, 0.011f }) Card(m, Sphere(az + s, el), 0.7f, 0.5f, 3, i % 3 == 0 ? C("#FF7A5A") : C("#FFF07A"), 1.9f, p);
                    }
                    break;
                case 6:
                    Card(m, Sphere(0f, 0.24f), 48f, 15f, 8, C("#4CF0AE"), 0.95f, 0.15f);
                    Card(m, Sphere(0.1f, 0.33f), 44f, 13f, 8, C("#6FA8FF"), 0.7f, 0.55f);
                    Card(m, Sphere(0.7f, 0.42f), 58f, 19f, 8, C("#7FC8FF"), 0.7f, 0.5f);
                    Card(m, Sphere(-0.9f, 0.4f), 58f, 20f, 8, C("#D79BFF"), 0.6f, 0.8f);
                    Stars(40, 0.16f, 1f, C("#BFE4FF"), 1.7f);
                    Meteors(white, 2.4f);
                    break;
                case 7:
                    Card(m, Sphere(0.02f, 0.16f), 30f, 30f, 1, C("#FFB84E"), 0.95f);
                    Card(m, Sphere(0.02f, 0.16f), 74f, 74f, 6, C("#FFA850"), 0.42f, 0.7f);
                    Card(m, Sphere(0.02f, 0.05f), 80f, 22f, 0, C("#FF8A3A"), 0.45f);
                    break;
                case 8:
                    Card(m, Sphere(-0.06f, 0.245f), 27f, 27f, 1, C("#C9B2FF"), 0.62f);
                    Card(m, Sphere(-0.06f, 0.245f), 64f, 64f, 0, a, 0.3f);
                    Stars(34, 0.2f, 1f, a, 1.5f);
                    foreach ((float az, float w, float h) in CastleTowers())   // cửa sổ sáng đèn trên các tháp
                        for (int k = 0; k < 3; k++) Card(m, Sphere(az + rnd.Range(-0.28f, 0.28f) * w, -0.04f + h * (0.42f + 0.2f * k)), 0.42f, 0.7f, 0, C("#FFB65A"), 4.5f, rnd.Next());
                    Meteors(Pal.Lerp(white, a, 0.4f), 2.6f);
                    break;
                default:
                    foreach ((float az, float el, float w, float h, float p) in new[] { (-0.13f, 0.17f, 7f, 21f, 0.13f), (0.1f, 0.2f, 8f, 25f, 0.57f), (0.24f, 0.14f, 6f, 18f, 0.86f), (-0.36f, 0.16f, 8f, 22f, 0.37f), (0.7f, 0.18f, 9f, 24f, 0.7f), (-0.9f, 0.18f, 9f, 24f, 0.25f), (1.8f, 0.2f, 10f, 26f, 0.48f), (-2f, 0.2f, 10f, 26f, 0.05f) })
                        Card(m, Sphere(az, el), w, h, 5, C("#CFE6FF"), 3.4f, p);
                    Card(m, Sphere(0f, 0.28f), 54f, 28f, 0, C("#8E8CFF"), 0.35f);
                    Stars(18, 0.3f, 1f, a, 1.4f);
                    break;
            }
            return m;
        }
    }
}
