using System;
using System.Numerics;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    /// <summary>Ảnh dựng bằng code (RGBA 8 bit, hàng 0 = dưới cùng như Unity). Unity đổi ra Texture2D; công cụ xem trước ghi ra PNG.</summary>
    public sealed class TexData
    {
        public readonly string Name;
        public readonly int Width, Height;
        public readonly byte[] Rgba;

        public TexData(string name, int width, int height)
        {
            Name = name;
            Width = width;
            Height = height;
            Rgba = new byte[width * height * 4];
        }

        public void Set(int x, int y, float r, float g, float b, float a)
        {
            int i = (y * Width + x) * 4;
            Rgba[i] = ToByte(r);
            Rgba[i + 1] = ToByte(g);
            Rgba[i + 2] = ToByte(b);
            Rgba[i + 3] = ToByte(a);
        }

        public float Get(int x, int y, int channel) => Rgba[(y * Width + x) * 4 + channel] / 255f;

        private static byte ToByte(float v) => (byte)Math.Round(Clamp01(v) * 255f);
    }

    /// <summary>
    /// Ảnh cho cảnh vật (Phase 21, C# thuần, tất định). Đều là ảnh "xám sáng" để màu đỉnh nhuộm màu thật:
    /// - <see cref="LeafAtlas"/> 4×2 ô: chùm lá to (sồi, táo, bụi), lá kim (thông), chùm hoa (anh đào, hoa bụi), cành liễu rủ;
    ///   cụm cỏ thảm, cỏ dại cao có bông, cỏ ba lá, lá dương xỉ. Alpha = hình lá.
    /// - <see cref="GroundDetail"/> lặp liền: R = vân cỏ, G = hạt đất / cát / sỏi, B = vết nứt + địa y trên đá, A = nhiễu lớn (mảng đậm nhạt, sóng nước).
    /// - <see cref="SurfaceDetail"/> lặp liền: R = vân mịn, G = thớ dọc (vỏ cây, gỗ), B = lốm đốm đá, A = vân thớ gỗ.
    /// - <see cref="Cloud"/>: đám mây mềm (alpha).
    /// Bạn có ảnh đẹp hơn thì đặt vào Resources/Garden/Textures/&lt;Tên&gt;.png, game dùng ảnh đó thay (Docs/GARDEN_SPEC.md).
    /// </summary>
    public static class TextureGen
    {
        /// <summary>Ô trong ảnh lá (uvMin.x, uvMin.y, uvMax.x, uvMax.y).</summary>
        public static readonly Vector4 CellBroadleaf = new Vector4(0f, 0f, 0.25f, 0.5f);
        public static readonly Vector4 CellNeedles = new Vector4(0.25f, 0f, 0.5f, 0.5f);
        public static readonly Vector4 CellBlossom = new Vector4(0.5f, 0f, 0.75f, 0.5f);
        public static readonly Vector4 CellStrand = new Vector4(0.75f, 0f, 1f, 0.5f);
        /// <summary>Cụm cỏ thảm (lá cỏ mọc từ mép dưới ô) / cỏ dại cao có bông / lá cỏ ba lá / lá dương xỉ.</summary>
        public static readonly Vector4 CellLawn = new Vector4(0f, 0.5f, 0.25f, 1f);
        public static readonly Vector4 CellWild = new Vector4(0.25f, 0.5f, 0.5f, 1f);
        public static readonly Vector4 CellClover = new Vector4(0.5f, 0.5f, 0.75f, 1f);
        public static readonly Vector4 CellFern = new Vector4(0.75f, 0.5f, 1f, 1f);

        public static Vector2 CellMin(Vector4 cell) => new Vector2(cell.X, cell.Y);
        public static Vector2 CellMax(Vector4 cell) => new Vector2(cell.Z, cell.W);

        // ------------------------------------------------------------------ nhiễu lặp liền (vòng xuyến)

        private static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / (float)0xFFFFFF;
            }
        }

        private static int Wrap(int v, int p) => ((v % p) + p) % p;

        /// <summary>Nhiễu giá trị lặp lại sau `period` ô (ảnh ghép liền không thấy đường nối).</summary>
        public static float PNoise(float x, float y, int period, int seed)
        {
            int xi = (int)Math.Floor(x), yi = (int)Math.Floor(y);
            float fx = x - xi, fy = y - yi;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            int x0 = Wrap(xi, period), x1 = Wrap(xi + 1, period), y0 = Wrap(yi, period), y1 = Wrap(yi + 1, period);
            return Lerp(Lerp(Hash(x0, y0, seed), Hash(x1, y0, seed), fx), Lerp(Hash(x0, y1, seed), Hash(x1, y1, seed), fx), fy);
        }

        /// <summary>Tổng nhiều tầng nhiễu lặp liền; u, v ∈ [0, 1) trên toàn ảnh, `freq` ô ở tầng đầu.</summary>
        public static float PFbm(float u, float v, int freq, int octaves, int seed)
        {
            float s = 0f, amp = 0.5f, norm = 0f;
            for (int o = 0; o < octaves; o++)
            {
                s += PNoise(u * freq, v * freq, freq, seed + o * 31) * amp;
                norm += amp;
                freq *= 2;
                amp *= 0.5f;
            }
            return s / norm;
        }

        /// <summary>Ô Voronoi lặp liền: F1, F2 (khoảng cách tới 2 hạt gần nhất, đơn vị ô).</summary>
        private static void PVoronoi(float x, float y, int period, int seed, out float f1, out float f2)
        {
            int xi = (int)Math.Floor(x), yi = (int)Math.Floor(y);
            f1 = f2 = 9f;
            for (int j = -1; j <= 1; j++)
            for (int i = -1; i <= 1; i++)
            {
                int cx = xi + i, cy = yi + j;
                float px = cx + Hash(Wrap(cx, period), Wrap(cy, period), seed);
                float py = cy + Hash(Wrap(cx, period), Wrap(cy, period), seed + 7);
                float d = (float)Math.Sqrt((px - x) * (px - x) + (py - y) * (py - y));
                if (d < f1) { f2 = f1; f1 = d; }
                else if (d < f2) f2 = d;
            }
        }

        // ------------------------------------------------------------------ ảnh lá

        /// <summary>Ảnh lá 4×2 ô (mặc định 1024 × 512, mỗi ô 256²).</summary>
        public static TexData LeafAtlas(int cell = 256)
        {
            int w = cell * 4, h = cell * 2;
            var t = new TexData("LeafAtlas", w, h);
            var cov = new float[w * h];   // độ phủ (alpha)
            var val = new float[w * h];   // độ sáng
            var tint = new Vector3[w * h];
            for (int i = 0; i < tint.Length; i++) tint[i] = Vector3.One;
            var rng = new Random(2101);
            var cv = new Canvas { Cov = cov, Val = val, Tint = tint, W = w, H = h };

            // hàng dưới: chùm lá to — lá bầu dục đầu nhọn, gân giữa, tỏa ra từ tâm | lá kim | chùm hoa 5 cánh | cành liễu rủ
            DrawCluster(cv, 0, 0, cell, rng, leaves: 26, lenMin: 0.2f, lenMax: 0.3f, width: 0.42f, pointy: 0.75f);
            DrawNeedles(cv, cell, 0, cell, rng);
            DrawBlossoms(cv, cell * 2, 0, cell, rng);
            DrawStrand(cv, cell * 3, 0, cell, rng);
            // hàng trên: cụm cỏ thảm | cỏ dại cao có bông | cỏ ba lá | lá dương xỉ
            DrawGrass(cv, 0, cell, cell, rng, blades: 34, hMin: 0.45f, hMax: 0.95f, width: 0.05f, seeds: 0);
            DrawGrass(cv, cell, cell, cell, rng, blades: 26, hMin: 0.6f, hMax: 0.98f, width: 0.04f, seeds: 7);
            DrawClover(cv, cell * 2, cell, cell, rng);
            DrawFern(cv, cell * 3, cell, cell, rng);

            for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                float a = Clamp01(cov[i]);
                float v = a > 0f ? val[i] / Math.Max(1e-4f, cov[i]) : 0.8f;
                Vector3 c = tint[i] * Clamp(v, 0f, 1f);
                t.Set(x, y, c.X, c.Y, c.Z, a);
            }
            DilateColor(t);
            return t;
        }

        private sealed class Canvas
        {
            public float[] Cov, Val;
            public Vector3[] Tint;
            public int W, H;
        }

        private static void Splat(Canvas c, int x, int y, float a, float v) => Splat(c.Cov, c.Val, c.W, c.H, x, y, a, v);

        /// <summary>Lá cỏ: nét cong thon dần từ mép dưới ô lên ngọn (gốc sẫm, ngọn sáng).</summary>
        private static void DrawBlade(Canvas c, int ox, int oy, int cell, float x0, float height, float bend, float w0, float shade)
        {
            int steps = (int)(height * 1.6f) + 8;
            for (int k = 0; k <= steps; k++)
            {
                float s = k / (float)steps;
                float cx = ox + x0 + bend * s * s * height;
                float cy = oy + 1f + s * height;
                float r = Math.Max(0.55f, w0 * 0.5f * (float)Math.Pow(1f - s, 0.75));
                float v = shade * (0.74f + 0.26f * s);
                int x1 = (int)Math.Floor(cx - r - 1), x2 = (int)Math.Ceiling(cx + r + 1), y1 = (int)Math.Floor(cy - r - 1), y2 = (int)Math.Ceiling(cy + r + 1);
                for (int y = Math.Max(oy, y1); y <= Math.Min(oy + cell - 2, y2); y++)
                for (int x = Math.Max(ox, x1); x <= Math.Min(ox + cell - 2, x2); x++)
                {
                    float d = (float)Math.Sqrt((x + 0.5f - cx) * (x + 0.5f - cx) + (y + 0.5f - cy) * (y + 0.5f - cy));
                    float a = Clamp01(r - d + 0.5f);
                    if (a > 0f) Splat(c, x, y, a, v);
                }
            }
        }

        private static void DrawGrass(Canvas c, int ox, int oy, int cell, Random rng, int blades, float hMin, float hMax, float width, int seeds)
        {
            for (int b = 0; b < blades; b++)
            {
                float x0 = cell * (0.08f + 0.84f * (float)rng.NextDouble());
                float h = cell * (hMin + (hMax - hMin) * (float)rng.NextDouble());
                float bend = ((float)rng.NextDouble() - 0.5f) * 0.55f + (x0 / cell - 0.5f) * 0.4f;
                DrawBlade(c, ox, oy, cell, x0, h * 0.97f, bend, cell * width * (0.75f + 0.5f * (float)rng.NextDouble()), 0.85f + 0.15f * (float)rng.NextDouble());
            }
            for (int k = 0; k < seeds; k++)   // bông cỏ: chuỗi hạt thon ở ngọn
            {
                float x0 = cell * (0.15f + 0.7f * (float)rng.NextDouble());
                float h = cell * (0.8f + 0.17f * (float)rng.NextDouble());
                float bend = ((float)rng.NextDouble() - 0.5f) * 0.3f;
                DrawBlade(c, ox, oy, cell, x0, h * 0.82f, bend, cell * 0.018f, 0.8f);
                float tipX = ox + x0 + bend * h * 0.82f, tipY = oy + h * 0.82f;
                for (int g = 0; g < 7; g++)
                {
                    float gy = tipY + g * cell * 0.018f, gx = tipX + bend * g * 2f + (g % 2 == 0 ? 2f : -2f);
                    DrawLeaf(c.Cov, c.Val, c.W, c.H, ox, oy, cell, new Vector2(gx, gy), Pi / 2f + (g % 2 == 0 ? 0.5f : -0.5f), cell * 0.04f, cell * 0.022f, 0.3f, 1f);
                }
            }
        }

        private static void DrawClover(Canvas c, int ox, int oy, int cell, Random rng)
        {
            for (int k = 0; k < 9; k++)
            {
                var ctr = new Vector2(ox + cell * (0.15f + 0.7f * (float)rng.NextDouble()), oy + cell * (0.2f + 0.65f * (float)rng.NextDouble()));
                float rot = (float)(rng.NextDouble() * 6.28);
                float r = cell * (0.07f + 0.03f * (float)rng.NextDouble());
                DrawBlade(c, ox, oy, cell, ctr.X - ox, ctr.Y - oy, 0f, 2.5f, 0.6f);   // cuống
                for (int l = 0; l < 3; l++)
                    DrawLeaf(c.Cov, c.Val, c.W, c.H, ox, oy, cell, ctr, rot + l * 2.094f, r, r * 1.05f, 0.05f, 0.88f + 0.12f * (float)rng.NextDouble());
            }
        }

        private static void DrawFern(Canvas c, int ox, int oy, int cell, Random rng)
        {
            for (int f = 0; f < 3; f++)
            {
                float x0 = cell * (0.25f + 0.25f * f), bend = (f - 1) * 0.35f;
                float h = cell * (0.75f + 0.2f * (float)rng.NextDouble());
                DrawBlade(c, ox, oy, cell, x0, h, bend, 3.5f, 0.65f);   // sống lá
                for (float s = 0.12f; s < 0.96f; s += 0.06f)
                {
                    float px = ox + x0 + bend * s * s * h, py = oy + s * h;
                    float len = cell * 0.14f * (1f - s * 0.75f);
                    foreach (float side in new[] { -1f, 1f })
                        DrawLeaf(c.Cov, c.Val, c.W, c.H, ox, oy, cell, new Vector2(px, py), Pi / 2f + side * 1.15f + bend * s, len, len * 0.32f, 0.85f, 0.82f + 0.18f * (float)rng.NextDouble());
                }
            }
        }

        private static void Splat(float[] cov, float[] val, int w, int h, int x, int y, float a, float v)
        {
            if (x < 0 || y < 0 || x >= w || y >= h || a <= 0f) return;
            int i = y * w + x;
            float keep = cov[i];
            if (a > keep)   // lá phía trên đè lá phía dưới
            {
                val[i] = v * a;
                cov[i] = a;
            }
        }

        private static void DrawLeaf(float[] cov, float[] val, int texW, int texH, int ox, int oy, int cell, Vector2 basePt, float angle, float len, float wid, float pointy, float shade)
        {
            float ca = (float)Math.Cos(angle), sa = (float)Math.Sin(angle);
            int x0 = (int)Math.Floor(basePt.X - len - 2), x1 = (int)Math.Ceiling(basePt.X + len + 2);
            int y0 = (int)Math.Floor(basePt.Y - len - 2), y1 = (int)Math.Ceiling(basePt.Y + len + 2);
            for (int y = Math.Max(oy, y0); y <= Math.Min(oy + cell - 2, y1); y++)
            for (int x = Math.Max(ox, x0); x <= Math.Min(ox + cell - 2, x1); x++)
            {
                float dx = x + 0.5f - basePt.X, dy = y + 0.5f - basePt.Y;
                float u = (dx * ca + dy * sa) / len, wv = (-dx * sa + dy * ca);
                if (u < 0f || u > 1f) continue;
                float halfW = wid * 0.5f * (float)Math.Pow(Math.Sin(Pi * Math.Min(1f, u * (1f + (1f - pointy) * 0.3f))), 0.65) * (1f - 0.3f * u * pointy);
                float edge = halfW - Math.Abs(wv);
                float a = Clamp01(edge + 0.5f);
                if (a <= 0f) continue;
                float across = halfW > 0.01f ? Math.Abs(wv) / halfW : 1f;
                float v = shade * (0.8f + 0.2f * (1f - across)) - 0.14f * (float)Math.Exp(-wv * wv / 0.8f) * (u < 0.92f ? 1f : 0f);
                Splat(cov, val, texW, texH, x, y, a, v);
            }
        }

        private static void DrawCluster(Canvas cv, int ox, int oy, int cell, Random rng, int leaves, float lenMin, float lenMax, float width, float pointy)
        {
            var c = new Vector2(ox + cell * 0.5f, oy + cell * 0.5f);
            float R = cell * 0.46f;
            for (int k = 0; k < leaves; k++)
            {
                float a = (float)(rng.NextDouble() * 2 * Math.PI);
                float d = (float)(0.08 + 0.55 * Math.Sqrt(rng.NextDouble())) * R;
                float len = (float)(lenMin + rng.NextDouble() * (lenMax - lenMin)) * cell;
                var basePt = c + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * d;
                float ang = a + (float)(rng.NextDouble() - 0.5) * 1.1f;
                // không vượt ra ngoài ô
                Vector2 tip = basePt + new Vector2((float)Math.Cos(ang), (float)Math.Sin(ang)) * len;
                if (Vector2.Distance(tip, c) > R) len *= R / Math.Max(1f, Vector2.Distance(tip, c));
                DrawLeaf(cv.Cov, cv.Val, cv.W, cv.H, ox, oy, cell, basePt, ang, len, len * width, pointy, 0.86f + (float)rng.NextDouble() * 0.14f);
            }
        }

        private static void DrawNeedles(Canvas cv, int ox, int oy, int cell, Random rng)
        {
            var c = new Vector2(ox + cell * 0.5f, oy + cell * 0.5f);
            for (int b = 0; b < 7; b++)
            {
                float a = b * 2f * Pi / 7f + (float)(rng.NextDouble() - 0.5) * 0.5f;
                var dir = new Vector2((float)Math.Cos(a), (float)Math.Sin(a));
                float len = cell * (0.32f + (float)rng.NextDouble() * 0.12f);
                for (float s = 0.05f; s < 1f; s += 0.045f)
                {
                    Vector2 p = c + dir * (s * len);
                    foreach (float side in new[] { -1f, 1f })
                    {
                        float na = a + side * (0.75f + (float)(rng.NextDouble() - 0.5) * 0.3f);
                        float nl = cell * (0.075f + (float)rng.NextDouble() * 0.035f) * (1.1f - 0.4f * s);
                        DrawLeaf(cv.Cov, cv.Val, cv.W, cv.H, ox, oy, cell, p, na, nl, 2.6f, 0.2f, 0.85f + (float)rng.NextDouble() * 0.15f);
                    }
                }
                DrawLeaf(cv.Cov, cv.Val, cv.W, cv.H, ox, oy, cell, c, a, len, 3.2f, 0.1f, 0.62f);   // cành nhỏ sẫm
            }
        }

        private static void DrawBlossoms(Canvas cv, int ox, int oy, int cell, Random rng)
        {
            var c = new Vector2(ox + cell * 0.5f, oy + cell * 0.5f);
            float R = cell * 0.44f;
            for (int k = 0; k < 15; k++)
            {
                float a = (float)(rng.NextDouble() * 2 * Math.PI);
                float d = (float)Math.Sqrt(rng.NextDouble()) * R * 0.78f;
                Vector2 f = c + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * d;
                float pr = cell * (0.06f + (float)rng.NextDouble() * 0.025f);
                float rot = (float)(rng.NextDouble() * 2 * Math.PI);
                for (int p = 0; p < 5; p++)
                {
                    float pa = rot + p * 2f * Pi / 5f;
                    DrawLeaf(cv.Cov, cv.Val, cv.W, cv.H, ox, oy, cell, f, pa, pr * 1.55f, pr * 1.25f, 0.05f, 0.93f + (float)rng.NextDouble() * 0.07f);
                }
                // nhụy
                int r = (int)Math.Ceiling(pr * 0.45f);
                for (int y = -r; y <= r; y++)
                for (int x = -r; x <= r; x++)
                {
                    float dd = (float)Math.Sqrt(x * x + y * y);
                    if (dd > pr * 0.42f) continue;
                    int px = (int)f.X + x, py = (int)f.Y + y;
                    if (px < ox || py < oy || px >= ox + cell || py >= oy + cell) continue;
                    cv.Cov[py * cv.W + px] = 1f;
                    cv.Val[py * cv.W + px] = 0.95f;
                    cv.Tint[py * cv.W + px] = new Vector3(1f, 0.86f, 0.45f);
                }
            }
        }

        private static void DrawStrand(Canvas cv, int ox, int oy, int cell, Random rng)
        {
            for (int s = 0; s < 3; s++)
            {
                float x = ox + cell * (0.25f + 0.25f * s) + (float)(rng.NextDouble() - 0.5) * 8f;
                float top = oy + cell - 4, bottom = oy + 6 + (float)rng.NextDouble() * cell * 0.15f;
                // cành mảnh
                DrawLeaf(cv.Cov, cv.Val, cv.W, cv.H, ox, oy, cell, new Vector2(x, top), -Pi / 2f, top - bottom, 2.4f, 0.05f, 0.6f);
                for (float y = top - 6; y > bottom + 4; y -= 9f)
                    foreach (float side in new[] { -1f, 1f })
                    {
                        float a = -Pi / 2f + side * (0.55f + (float)(rng.NextDouble() - 0.5) * 0.3f);
                        float len = cell * (0.11f + (float)rng.NextDouble() * 0.04f);
                        DrawLeaf(cv.Cov, cv.Val, cv.W, cv.H, ox, oy, cell, new Vector2(x, y), a, len, len * 0.28f, 0.9f, 0.84f + (float)rng.NextDouble() * 0.16f);
                    }
            }
        }

        /// <summary>Lan màu ra viền trong suốt (mip map không bị viền đen quanh lá). Alpha giữ nguyên.</summary>
        private static void DilateColor(TexData t)
        {
            int w = t.Width, h = t.Height;
            var has = new bool[w * h];
            for (int i = 0; i < has.Length; i++) has[i] = t.Rgba[i * 4 + 3] > 0;
            for (int pass = 0; pass < 6; pass++)
            {
                var next = (bool[])has.Clone();
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int p = y * w + x;
                    if (has[p]) continue;
                    int n = 0, r = 0, g = 0, b = 0;
                    for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int xx = x + dx, yy = y + dy;
                        if (xx < 0 || yy < 0 || xx >= w || yy >= h || !has[yy * w + xx]) continue;
                        int j = (yy * w + xx) * 4;
                        r += t.Rgba[j];
                        g += t.Rgba[j + 1];
                        b += t.Rgba[j + 2];
                        n++;
                    }
                    if (n == 0) continue;
                    int i = p * 4;
                    t.Rgba[i] = (byte)(r / n);
                    t.Rgba[i + 1] = (byte)(g / n);
                    t.Rgba[i + 2] = (byte)(b / n);
                    next[p] = true;
                }
                has = next;
            }
        }

        // ------------------------------------------------------------------ vân mặt đất / bề mặt

        /// <summary>Vân mặt đất lặp liền (mặc định 256², phủ ~1,6 m mỗi lần lặp).</summary>
        public static TexData GroundDetail(int size = 256)
        {
            var t = new TexData("GroundDetail", size, size);
            var rng = new Random(77);
            var grass = new float[size * size];
            // vệt lá cỏ nhìn từ trên: nét ngắn sáng / tối nằm ngẫu nhiên
            for (int k = 0; k < size * size / 9; k++)
            {
                float x = (float)rng.NextDouble() * size, y = (float)rng.NextDouble() * size;
                float a = (float)(rng.NextDouble() * Math.PI);
                float len = 3f + (float)rng.NextDouble() * 5f, v = (float)(rng.NextDouble() - 0.45) * 0.5f;
                for (float s = 0f; s <= len; s += 0.7f)
                {
                    int px = Wrap((int)(x + Math.Cos(a) * s), size), py = Wrap((int)(y + Math.Sin(a) * s), size);
                    grass[py * size + px] += v * (1f - s / (len + 1f));
                }
            }
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size, v = y / (float)size;
                float r = 0.58f + (PFbm(u, v, 8, 4, 3) - 0.5f) * 0.55f + grass[y * size + x] * 0.55f;
                // đất / cát: hạt mịn + sỏi nhỏ
                float grain = PFbm(u, v, 48, 2, 11);
                PVoronoi(u * 18f, v * 18f, 18, 13, out float pf1, out float pf2);
                float pebble = Smooth(0.26f, 0.16f, pf1) * (Hash(Wrap((int)(u * 18f), 18), Wrap((int)(v * 18f), 18), 19) > 0.55f ? 1f : 0f);
                float g = 0.55f + (grain - 0.5f) * 0.5f + (PFbm(u, v, 6, 3, 17) - 0.5f) * 0.3f + pebble * 0.22f - Smooth(0.3f, 0.2f, pf1) * 0.06f;
                // đá: vết nứt (cạnh ô Voronoi) + đốm địa y
                PVoronoi(u * 7f, v * 7f, 7, 23, out float cf1, out float cf2);
                float crack = Smooth(0.07f, 0.0f, cf2 - cf1);
                float lichen = Smooth(0.62f, 0.75f, PFbm(u, v, 12, 3, 29));
                float b = 0.6f + (PFbm(u, v, 16, 3, 31) - 0.5f) * 0.45f - crack * 0.35f + lichen * 0.18f;
                float a = PFbm(u, v, 2, 3, 41);
                t.Set(x, y, r, g, b, a);
            }
            return t;
        }

        /// <summary>
        /// Vân mặt nước lặp liền (16/12, mặc định 256²) cho shader PawAI/Water: R = gợn mịn (suối kéo dài thành vệt chảy),
        /// G = ô bọt (cạnh ô Voronoi lổn nhổn như bọt li ti), B = nhiễu mịn, A = sóng lớn (mặt hồ, giống kênh A của GroundDetail).
        /// </summary>
        public static TexData WaterNoise(int size = 256)
        {
            var t = new TexData("WaterNoise", size, size);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size, v = y / (float)size;
                float r = PFbm(u, v, 8, 3, 71);
                PVoronoi(u * 10f, v * 10f, 10, 73, out float f1, out float f2);
                float lace = Smooth(0.14f, 0.0f, f2 - f1);                       // gân bọt giữa các ô
                float dots = Smooth(0.2f, 0.08f, f1) * (PNoise(u * 10f, v * 10f, 10, 77) > 0.55f ? 1f : 0f);   // bong bóng nhỏ
                float g = Math.Max(lace, dots * 0.8f) * (0.55f + 0.45f * PFbm(u, v, 4, 2, 79));
                float b = PFbm(u, v, 32, 2, 75);
                float a = PFbm(u, v, 2, 3, 41);
                t.Set(x, y, r, g, b, a);
            }
            return t;
        }

        /// <summary>Vân bề mặt lặp liền cho gỗ / vỏ cây / đá / vải (mặc định 256²).</summary>
        public static TexData SurfaceDetail(int size = 256)
        {
            var t = new TexData("SurfaceDetail", size, size);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size, v = y / (float)size;
                float fine = 0.6f + (PFbm(u, v, 16, 4, 51) - 0.5f) * 0.6f;
                // thớ dọc (vỏ cây, gỗ dựng đứng): nhiễu kéo dài theo V, rãnh sẫm
                float streak = PFbm(u * 1f, v * 0.125f, 32, 3, 53);
                float groove = Smooth(0.42f, 0.3f, streak);
                float g = 0.62f + (streak - 0.5f) * 0.5f - groove * 0.25f;
                // đá: lốm đốm
                float speck = PFbm(u, v, 64, 2, 57);
                float b = 0.6f + (PFbm(u, v, 8, 3, 59) - 0.5f) * 0.35f + (speck > 0.66f ? 0.2f : 0f) - (speck < 0.3f ? 0.12f : 0f);
                // vân thớ gỗ: vòng gợn chạy dọc U
                float warp = PFbm(u, v, 4, 2, 61);
                float ring = 0.5f + 0.5f * (float)Math.Sin((v * 24f + warp * 3.5f) * 2f * Pi);
                float a = 0.62f - ring * 0.18f + (fine - 0.6f) * 0.4f;
                t.Set(x, y, fine, g, b, a);
            }
            return t;
        }

        /// <summary>Đám mây mềm (alpha), mặc định 128².</summary>
        public static TexData Cloud(int size = 128)
        {
            var t = new TexData("Cloud", size, size);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)(size - 1) * 2f - 1f, v = y / (float)(size - 1) * 2f - 1f;
                float r = (float)Math.Sqrt(u * u * 0.8f + v * v * 2.2f);
                float n = PFbm(x / (float)size, y / (float)size, 4, 4, 71);
                float a = Clamp01((1f - r) * 1.6f + (n - 0.5f) * 1.2f - 0.15f);
                a = a * a * (3f - 2f * a);
                float shade = 0.82f + 0.18f * Clamp01(v * 0.5f + 0.6f);
                t.Set(x, y, shade, shade, Math.Min(1f, shade + 0.03f), a);
            }
            return t;
        }
    }
}
