using System;
using System.Numerics;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    /// <summary>
    /// Ảnh cho không khí vườn (C# thuần, tất định):
    /// - <see cref="CloudShadow"/> lặp liền: R = mật độ mây (shader lấy ngưỡng theo độ mây che → mảng bóng mây trôi trên đất / mặt hồ).
    /// - <see cref="ButterflyAtlas"/> 2×2 ô, mỗi ô 1 bên cánh bướm (cánh trước + cánh sau, gốc cánh ở mép trái ô, đầu bướm phía trên):
    ///   bướm vua cam viền đen chấm trắng, bướm xanh lam, bướm trắng cải chóp đen, bướm vàng chanh. Lưới lật ô này làm cánh bên kia.
    /// Bạn có ảnh đẹp hơn thì đặt vào Resources/Garden/Textures/&lt;Tên&gt;.png (cùng bố cục), game dùng ảnh đó thay.
    /// </summary>
    public static class AtmosphereTextures
    {
        public const int ButterflyKinds = 4;

        /// <summary>Ô của loài bướm `kind` trong ảnh cánh (uvMin.x, uvMin.y, uvMax.x, uvMax.y).</summary>
        public static Vector4 ButterflyCell(int kind)
        {
            kind = ((kind % ButterflyKinds) + ButterflyKinds) % ButterflyKinds;
            float x = (kind % 2) * 0.5f, y = (kind / 2) * 0.5f;
            return new Vector4(x, y, x + 0.5f, y + 0.5f);
        }

        /// <summary>Màu thân bướm theo loài (r, g, b).</summary>
        public static Vector3 ButterflyBody(int kind)
        {
            switch (((kind % ButterflyKinds) + ButterflyKinds) % ButterflyKinds)
            {
                case 0: return new Vector3(0.12f, 0.08f, 0.06f);
                case 1: return new Vector3(0.1f, 0.11f, 0.16f);
                case 2: return new Vector3(0.22f, 0.22f, 0.2f);
                default: return new Vector3(0.3f, 0.28f, 0.12f);
            }
        }

        /// <summary>
        /// Bóng mây lặp liền (mặc định 256²): R = mật độ mây 0..1 (đám to, viền mềm), G = nhiễu nhỏ (viền mây lăn tăn),
        /// B = đám cỏ dày / mỏng (23/12: PawAI/Terrain trải 1 ảnh ~22 m → đốm cỡ 0,3–3 m, trung bình 0,5).
        /// </summary>
        public static TexData CloudShadow(int size = 256)
        {
            var t = new TexData("CloudShadow", size, size);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size, v = y / (float)size;
                float big = TextureGen.PFbm(u, v, 3, 4, 401);
                float warp = TextureGen.PFbm(u, v, 6, 3, 409);
                float d = Clamp01((big - 0.5f) * 1.9f + 0.5f + (warp - 0.5f) * 0.35f);
                float fine = TextureGen.PFbm(u, v, 16, 2, 419);
                float clump = TextureGen.PFbm(u + (warp - 0.5f) * 0.03f, v + (fine - 0.5f) * 0.02f, 9, 4, 431), tuft = TextureGen.PFbm(u, v, 48, 2, 433);
                t.Set(x, y, d, fine, Clamp01(0.5f + (clump - 0.5f) * 1.7f + (tuft - 0.5f) * 0.8f), 1f);
            }
            return t;
        }

        /// <summary>1 chiếc lá rơi (mặc định 64²): xám sáng (màu đỉnh nhuộm xanh / vàng / hồng cánh hoa), gân giữa sẫm, alpha = hình lá nhọn đầu.</summary>
        public static TexData DriftLeaf(int size = 64)
        {
            var t = new TexData("DriftLeaf", size, size);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = (x + 0.5f) / size * 2f - 1f, v = (y + 0.5f) / size;   // u ngang -1..1, v dọc 0 (cuống) .. 1 (chóp)
                float half = 0.62f * (float)Math.Pow(Math.Sin(Math.PI * Math.Min(1f, v * 1.05f)), 0.8) * (1f - 0.35f * v);
                float a = Clamp01((half - Math.Abs(u)) * size * 0.25f) * Smooth(0.02f, 0.06f, v);
                float stem = v < 0.1f && Math.Abs(u) < 0.05f ? 1f : 0f;   // cuống lá
                a = Math.Max(a, stem);
                float rib = 1f - Smooth(0.015f, 0.05f, Math.Abs(u));
                float side = Smooth(0.9f, 0.98f, Math.Abs((float)Math.Sin((v * 7f - Math.Abs(u) * 3f) * Math.PI))) * (1f - Smooth(0.3f, 0.6f, Math.Abs(u) / Math.Max(0.05f, half)));
                float shade = 0.92f - 0.08f * Math.Abs(u) - rib * 0.25f - side * 0.1f + (TextureGen.PNoise(x * 0.4f, y * 0.4f, 64, 451) - 0.5f) * 0.1f;
                t.Set(x, y, shade, shade, shade, a);
            }
            return t;
        }

        /// <summary>Độ "trong" của cánh (0 = ngoài cánh, 1 = trong cánh) tại (x, y) trong ô (0..1; x = 0 gốc cánh).</summary>
        public static float WingShape(float x, float y, int kind)
        {
            // cánh trước: elip dài chĩa lên + ra ngoài; cánh sau: tròn hơn, phía dưới. Bướm trắng / vàng cánh tròn hơn.
            bool round = kind >= 2;
            float fore = Ellipse(x, y, 0.47f, 0.69f, round ? 0.47f : 0.5f, round ? 0.3f : 0.26f, round ? 0.3f : 0.42f);
            float hind = Ellipse(x, y, 0.33f, 0.33f, round ? 0.35f : 0.33f, round ? 0.3f : 0.29f, -0.45f);
            float e = Math.Min(fore, hind);
            float root = Smooth(0f, 0.035f, x);   // gốc cánh dính thân
            return Clamp01((1f - e) * 14f) * root;
        }

        /// <summary>Giá trị elip: &lt; 1 trong elip (tâm cx, cy; bán kính rx, ry; xoay `rot` radian).</summary>
        private static float Ellipse(float x, float y, float cx, float cy, float rx, float ry, float rot)
        {
            float dx = x - cx, dy = y - cy;
            float c = (float)Math.Cos(rot), s = (float)Math.Sin(rot);
            float ax = dx * c + dy * s, ay = -dx * s + dy * c;
            return (float)Math.Sqrt(ax * ax / (rx * rx) + ay * ay / (ry * ry));
        }

        /// <summary>Ảnh cánh bướm 2×2 ô (mặc định 512², mỗi ô 256²). Alpha = hình cánh (mép mềm 1-2 px).</summary>
        /// <summary>Ô cánh chuồn chuồn trong ảnh chuồn chuồn: u 0 = gốc cánh → 1 = chóp, v 0..1 = ngang cánh (mép trước phía trên).</summary>
        public static readonly Vector4 DragonflyWingCell = new Vector4(0f, 0f, 0.5f, 1f);

        /// <summary>Ô thân chuồn chuồn (nhìn từ trên): u = ngang thân, v 0 = chóp đuôi → 1 = đầu.</summary>
        public static readonly Vector4 DragonflyBodyCell = new Vector4(0.5f, 0f, 1f, 1f);

        /// <summary>Màu thân chuồn chuồn theo loài: 0 = chuồn chuồn ớt đỏ, 1 = chuồn chuồn kim xanh lam, 2 = chuồn chuồn ngô vàng cam.</summary>
        public static Vector3 DragonflyColor(int kind)
        {
            switch (((kind % 3) + 3) % 3)
            {
                case 0: return new Vector3(1f, 0.22f, 0.12f);
                case 1: return new Vector3(0.22f, 0.58f, 1f);
                default: return new Vector3(0.98f, 0.62f, 0.16f);
            }
        }

        /// <summary>
        /// Ảnh chuồn chuồn (mặc định 2 ô 128²): ô trái = 1 cánh (màng trong ánh bạc, gân dọc + gân ngang mảnh, chấm cánh sẫm gần chóp mép trước),
        /// ô phải = thân nhìn từ trên (bụng dài đốt, ngực, đầu 2 mắt kép to), xám sáng để lưới nhuộm màu loài.
        /// </summary>
        public static TexData DragonflyAtlas(int cell = 128)
        {
            var t = new TexData("DragonflyAtlas", cell * 2, cell);
            for (int py = 0; py < cell; py++)
            for (int px = 0; px < cell; px++)
            {
                float x = (px + 0.5f) / cell, y = (py + 0.5f) / cell;
                // ---- cánh
                float chord = 0.42f * (float)Math.Sqrt(Clamp01(x * (1.03f - x) * 3.9f)) * (0.55f + 0.45f * Smooth(0f, 0.35f, x));
                float r = chord > 1e-3f ? (y - 0.52f) / chord : 9f;
                if (Math.Abs(r) < 1f && x > 0.01f)
                {
                    float vein = Math.Max(Smooth(0.86f, 0.94f, Math.Abs((float)Math.Cos(r * 7.5f))) * Smooth(0.05f, 0.2f, x) * 0.55f,
                                          Smooth(0.93f, 0.985f, Math.Abs((float)Math.Cos(x * 58f + r * 2f))) * 0.4f);
                    vein = Math.Max(vein, Smooth(0.78f, 0.92f, r));   // gân mép trước đậm
                    bool stigma = x > 0.82f && x < 0.9f && r > 0.45f;
                    var c = Vector3.Lerp(new Vector3(0.88f, 0.94f, 0.98f), new Vector3(0.32f, 0.37f, 0.42f), Clamp01(vein));
                    if (stigma) c = new Vector3(0.24f, 0.16f, 0.12f);
                    c *= 0.94f + 0.06f * (TextureGen.PNoise(x * 30f, y * 30f, 64, 471) - 0.5f) * 2f;
                    t.Set(px, py, c.X, c.Y, c.Z, 1f);
                }
                else t.Set(px, py, 0f, 0f, 0f, 0f);
                // ---- thân
                float u = Math.Abs(x - 0.5f), v = y;
                float a = 0f, shade = 0.86f;
                if (v < 0.62f)   // bụng: dài, thon dần về đuôi, có đốt
                {
                    float half = Lerp(0.045f, 0.085f, Smooth(0f, 0.55f, v));
                    a = u < half ? 1f : 0f;
                    shade = 0.82f - 0.22f * Smooth(0.82f, 0.97f, Math.Abs((float)Math.Cos(v * 9f * Pi))) - 0.15f * (u / Math.Max(half, 1e-3f));
                }
                float th = ((u / 0.16f) * (u / 0.16f)) + ((v - 0.7f) / 0.1f) * ((v - 0.7f) / 0.1f);   // ngực
                if (th < 1f)
                {
                    a = 1f;
                    shade = 0.9f - 0.2f * th;
                }
                for (int e = -1; e <= 1; e += 2)   // 2 mắt kép
                {
                    float dx = x - 0.5f - e * 0.1f, dy = v - 0.86f;
                    float d = (float)Math.Sqrt(dx * dx + dy * dy);
                    if (d < 0.11f)
                    {
                        a = 1f;
                        shade = 0.7f + 0.3f * Smooth(0.11f, 0f, d) + (d < 0.035f && dx * e > 0f ? 0.25f : 0f);
                    }
                }
                t.Set(cell + px, py, shade, shade, shade, a);
            }
            return t;
        }

        public static TexData ButterflyAtlas(int cell = 256)
        {
            var t = new TexData("ButterflyAtlas", cell * 2, cell * 2);
            for (int k = 0; k < ButterflyKinds; k++)
            {
                int ox = (k % 2) * cell, oy = (k / 2) * cell;
                for (int py = 0; py < cell; py++)
                for (int px = 0; px < cell; px++)
                {
                    float x = (px + 0.5f) / cell, y = (py + 0.5f) / cell;
                    float a = WingShape(x, y, k);
                    if (a <= 0f)
                    {
                        t.Set(ox + px, oy + py, 0f, 0f, 0f, 0f);
                        continue;
                    }
                    Vector3 c = WingColor(x, y, k);
                    t.Set(ox + px, oy + py, c.X, c.Y, c.Z, a);
                }
            }
            return t;
        }

        private static Vector3 WingColor(float x, float y, int kind)
        {
            bool round = kind >= 2;
            float fore = Ellipse(x, y, 0.47f, 0.69f, round ? 0.47f : 0.5f, round ? 0.3f : 0.26f, round ? 0.3f : 0.42f);
            float hind = Ellipse(x, y, 0.33f, 0.33f, round ? 0.35f : 0.33f, round ? 0.3f : 0.29f, -0.45f);
            bool isFore = fore < hind;
            float e = Math.Min(fore, hind);
            float border = Smooth(0.74f, 0.82f, e);   // viền ngoài
            // gân cánh tỏa ra từ gốc
            float ang = (float)Math.Atan2(y - 0.5f, x + 0.02f);
            float vein = Smooth(kind == 0 ? 0.955f : 0.975f, 0.997f, Math.Abs((float)Math.Cos(ang * (isFore ? 9f : 7f))));
            vein *= Smooth(0.12f, 0.3f, x);
            float grain = TextureGen.PNoise(x * 40f, y * 40f, 64, 431 + kind) - 0.5f;   // vảy phấn
            float r0 = (float)Math.Sqrt(x * x + (y - 0.5f) * (y - 0.5f));
            switch (kind)
            {
                case 0:
                {
                    // bướm vua: cam đậm → cam vàng ở giữa, gân + viền đen, 2 hàng chấm trắng trong viền, chóp cánh trước có mảng chấm trắng
                    var orange = Vector3.Lerp(new Vector3(0.93f, 0.45f, 0.06f), new Vector3(0.98f, 0.62f, 0.16f), Clamp01(1f - r0 * 1.2f));
                    var black = new Vector3(0.06f, 0.04f, 0.03f);
                    float veinK = Math.Max(vein, Smooth(0.68f, 0.74f, e));
                    var c = Vector3.Lerp(orange, black, Math.Max(veinK * 0.95f, border));
                    float dots = Dots(x, y, 0.055f, 0.016f, 441) * Smooth(0.8f, 0.84f, e) * (1f - Smooth(0.93f, 0.96f, e));
                    float tip = isFore && x > 0.6f && y > 0.74f ? Dots(x, y, 0.07f, 0.024f, 443) * Smooth(0.6f, 0.66f, e) * (1f - Smooth(0.76f, 0.8f, e)) : 0f;
                    c = Vector3.Lerp(c, new Vector3(0.97f, 0.95f, 0.9f), Math.Max(dots, tip));
                    return c * (1f + grain * 0.12f);
                }
                case 1:
                {
                    // bướm xanh lam: lam sáng ở gốc → lam đậm, viền xám đen mảnh, tua mép trắng
                    var blue = Vector3.Lerp(new Vector3(0.42f, 0.72f, 1f), new Vector3(0.13f, 0.35f, 0.86f), Clamp01(r0 * 1.3f));
                    var c = Vector3.Lerp(blue, new Vector3(0.1f, 0.12f, 0.2f), Math.Max(vein * 0.5f, Smooth(0.8f, 0.88f, e)));
                    float fringe = Smooth(0.93f, 0.97f, e);
                    c = Vector3.Lerp(c, new Vector3(0.95f, 0.96f, 1f), fringe);
                    if (!isFore) c = Vector3.Lerp(c, new Vector3(0.95f, 0.6f, 0.2f), Dots(x, y, 0.06f, 0.015f, 447) * Smooth(0.74f, 0.77f, e) * (1f - Smooth(0.82f, 0.85f, e)));
                    return c * (1f + grain * 0.1f);
                }
                case 2:
                {
                    // bướm trắng cải: trắng ngà, gốc hơi xám, chóp cánh trước đen, 1 chấm đen giữa cánh trước
                    var white = Vector3.Lerp(new Vector3(0.7f, 0.72f, 0.68f), new Vector3(0.97f, 0.96f, 0.9f), Smooth(0.05f, 0.3f, r0));
                    var c = Vector3.Lerp(white, new Vector3(0.6f, 0.62f, 0.58f), vein * 0.3f);
                    if (isFore)
                    {
                        float tip = Smooth(0.82f, 0.9f, x + y * 0.55f - 0.1f) * Smooth(0.6f, 0.75f, e);
                        float dot = 1f - Smooth(0.035f, 0.05f, Vector2.Distance(new Vector2(x, y), new Vector2(0.5f, 0.66f)));
                        c = Vector3.Lerp(c, new Vector3(0.1f, 0.1f, 0.1f), Math.Max(tip, dot));
                    }
                    return c * (1f + grain * 0.06f);
                }
                default:
                {
                    // bướm vàng chanh: vàng chanh, gân vàng đậm, 1 chấm cam giữa mỗi cánh
                    var yellow = Vector3.Lerp(new Vector3(0.98f, 0.92f, 0.32f), new Vector3(0.92f, 0.86f, 0.22f), Clamp01(r0));
                    var c = Vector3.Lerp(yellow, new Vector3(0.78f, 0.66f, 0.15f), vein * 0.5f + border * 0.25f);
                    var center = isFore ? new Vector2(0.5f, 0.68f) : new Vector2(0.38f, 0.34f);
                    float dot = 1f - Smooth(0.025f, 0.04f, Vector2.Distance(new Vector2(x, y), center));
                    c = Vector3.Lerp(c, new Vector3(0.95f, 0.5f, 0.12f), dot);
                    return c * (1f + grain * 0.06f);
                }
            }
        }

        /// <summary>Chấm tròn rải theo lưới ô `cell` (mỗi ô 1 chấm lệch ngẫu nhiên, bán kính `radius`): 1 = trong chấm.</summary>
        private static float Dots(float x, float y, float cell, float radius, int seed)
        {
            int cx = (int)Math.Floor(x / cell), cy = (int)Math.Floor(y / cell);
            float best = 9f;
            for (int j = -1; j <= 1; j++)
            for (int i = -1; i <= 1; i++)
            {
                int gx = cx + i, gy = cy + j;
                float px = (gx + 0.25f + 0.5f * Rand(gx, gy, seed)) * cell;
                float py = (gy + 0.25f + 0.5f * Rand(gx, gy, seed + 1)) * cell;
                best = Math.Min(best, (float)Math.Sqrt((px - x) * (px - x) + (py - y) * (py - y)));
            }
            return 1f - Smooth(radius * 0.7f, radius, best);
        }
    }
}
