using System.Collections.Generic;
using UnityEngine;

namespace PawAI.Core.Unity
{
    /// <summary>
    /// Hình cho UI dựng bằng code (không cần file ảnh, Phase 18): chấm tròn mềm, khung bo góc 9 mảnh (co giãn không méo góc),
    /// bóng đổ mềm, vòng tròn, vạch kẻ. Tất cả màu trắng — tô màu bằng Image.color. Dựng 1 lần rồi dùng chung.
    /// 25/12 (bộ giao diện "giấy + gỗ"): thêm hình có màu sẵn, để Image.color = trắng: khung gỗ, tấm biển gỗ có vân, nhánh lá; và 2 hình xám để nhân
    /// màu: mặt giấy (mép sậm dần), mặt nút (gờ sáng trên, sậm dưới).
    /// </summary>
    public static class UiSprites
    {
        /// <summary>Bán kính góc gốc (điểm ảnh) của khung bo góc; Image.pixelsPerUnitMultiplier = RoundBase / bán kính muốn.</summary>
        public const int RoundBase = 64;

        /// <summary>Bán kính góc + độ nhòe gốc của bóng đổ.</summary>
        public const int ShadowRadius = 48, ShadowBlur = 28;

        /// <summary>Khung gỗ dày bao nhiêu điểm ảnh (gốc, ở bán kính RoundBase) — phần giấy bắt đầu từ đây.</summary>
        public const float FrameWidth = 16f;

        /// <summary>Lề 9 mảnh của tấm biển gỗ (điểm ảnh gốc).</summary>
        public const int BoardBorder = 36;

        private static Sprite _dot, _round, _shadow, _hole, _softGlow, _frame, _mat, _outline, _paper, _bevel, _board, _sprig;
        private static readonly Dictionary<int, Sprite> Rings = new Dictionary<int, Sprite>();

        /// <summary>Chấm tròn trắng 64 × 64, mép mịn 1 điểm ảnh (tô màu bằng Image.color).</summary>
        public static Sprite Dot()
        {
            if (_dot != null) return _dot;
            const int n = 64;
            _dot = Make(n, n, (x, y) => Mathf.Clamp01(n * 0.5f - Mathf.Sqrt(x * x + y * y)), Vector4.zero);
            return _dot;
        }

        /// <summary>Khung bo góc trắng (9 mảnh): Image.type = Sliced. Góc tròn bán kính RoundBase điểm ảnh, mép mịn.</summary>
        public static Sprite Round()
        {
            if (_round != null) return _round;
            const int r = RoundBase, n = r * 2 + 4;
            float half = n * 0.5f - 1f;
            _round = Make(n, n, (x, y) => Mathf.Clamp01(0.5f - RoundBox(x, y, half, half, r)), new Vector4(r + 2, r + 2, r + 2, r + 2));
            return _round;
        }

        /// <summary>Bóng đổ mềm (9 mảnh): khung bo góc nhòe dần ra ngoài ShadowBlur điểm ảnh. Đặt to hơn thẻ 2 × ShadowBlur.</summary>
        public static Sprite Shadow()
        {
            if (_shadow != null) return _shadow;
            const int r = ShadowRadius, b = ShadowBlur, n = (r + b) * 2 + 4;
            float half = n * 0.5f - b - 2f;
            _shadow = Make(n, n, (x, y) =>
            {
                float d = RoundBox(x, y, half, half, r);   // < 0: trong khung
                float k = Mathf.Clamp01(1f - (d + b * 0.35f) / b);
                return k * k * (3f - 2f * k);
            }, new Vector4(r + b + 2, r + b + 2, r + b + 2, r + b + 2));
            return _shadow;
        }

        /// <summary>Vòng tròn trắng dày `thickness` / 128 (đồng hồ, khung ảnh tròn, vòng chạm).</summary>
        public static Sprite Ring(int thickness = 10)
        {
            if (Rings.TryGetValue(thickness, out Sprite s) && s != null) return s;
            const int n = 128;
            float outer = n * 0.5f - 1f, inner = outer - thickness;
            s = Make(n, n, (x, y) =>
            {
                float d = Mathf.Sqrt(x * x + y * y);
                return Mathf.Clamp01(Mathf.Min(outer - d, d - inner) + 0.5f);
            }, Vector4.zero);
            Rings[thickness] = s;
            return s;
        }

        /// <summary>Quầng sáng tròn mờ dần từ giữa ra (vùng sáng của lớp hướng dẫn, ánh sáng sau phần thưởng).</summary>
        public static Sprite SoftGlow()
        {
            if (_softGlow != null) return _softGlow;
            const int n = 128;
            _softGlow = Make(n, n, (x, y) =>
            {
                float d = Mathf.Sqrt(x * x + y * y) / (n * 0.5f);
                float k = Mathf.Clamp01(1f - d);
                return k * k;
            }, Vector4.zero);
            return _softGlow;
        }

        /// <summary>Lỗ tròn: trong suốt ở giữa, đặc dần ra mép (lớp tối của hướng dẫn: soi sáng đúng chỗ cần chạm).</summary>
        public static Sprite Hole()
        {
            if (_hole != null) return _hole;
            const int n = 256;
            _hole = Make(n, n, (x, y) =>
            {
                float d = Mathf.Sqrt(x * x + y * y) / (n * 0.5f);
                float k = Mathf.Clamp01((d - 0.55f) / 0.4f);
                return k * k * (3f - 2f * k);
            }, Vector4.zero);
            return _hole;
        }

        // ------------------------------------------------------------------ giấy + gỗ (25/12)

        private static readonly Color WoodDark = new Color(0.31f, 0.19f, 0.11f), WoodMid = new Color(0.63f, 0.42f, 0.25f), WoodPale = new Color(0.78f, 0.56f, 0.35f);

        /// <summary>Khung gỗ rỗng ruột (9 mảnh, cùng cỡ góc với <see cref="Round"/>): viền sẫm, thân gỗ sáng dần phía trên, bóng đổ nhẹ vào mặt giấy.</summary>
        public static Sprite Frame()
        {
            if (_frame != null) return _frame;
            const int r = RoundBase, n = r * 2 + 4;
            float half = n * 0.5f - 1f;
            _frame = Paint(n, n, (x, y) =>
            {
                float d = -RoundBox(x, y, half, half, r);   // sâu vào trong bao nhiêu điểm ảnh
                float outer = Mathf.Clamp01(d + 0.5f);
                if (d > FrameWidth) return new Color(0.35f, 0.2f, 0.08f, 0.26f * Mathf.Pow(Mathf.Clamp01(1f - (d - FrameWidth) / 15f), 2f));   // giấy nằm lõm dưới khung
                float light = Mathf.Clamp(y / half, -1f, 1f);
                float grain = Noise(x * 0.09f, y * 0.09f) * 0.6f + Noise(d * 0.75f, (x + y) * 0.03f) * 0.4f;
                Color c = Color.Lerp(WoodMid, WoodPale, 0.34f + 0.3f * light + 0.42f * (grain - 0.5f));
                c = Color.Lerp(c, WoodDark, Mathf.Clamp01(1.4f - Mathf.Abs(d - 1.2f) * 0.6f));                                   // nét viền ngoài
                c = Color.Lerp(c, WoodDark, 0.8f * Mathf.Clamp01(1.3f - Mathf.Abs(d - FrameWidth + 0.6f) * 0.75f));              // nét viền trong
                c = Color.Lerp(c, new Color(0.96f, 0.8f, 0.58f), 0.42f * Mathf.Clamp01(1f - Mathf.Abs(d - 5.6f) * 0.7f) * Mathf.Clamp01(0.45f + light));
                c.a = outer;
                return c;
            }, new Vector4(r + 2, r + 2, r + 2, r + 2));
            return _frame;
        }

        /// <summary>Bìa khung tranh (9 mảnh, trắng): đặc ở 4 góc ngoài đường bo, rỗng bên trong. Đè lên ảnh chữ nhật, tô màu nền xung quanh → ảnh thành bo góc mà không cần Mask.</summary>
        public static Sprite Mat()
        {
            if (_mat != null) return _mat;
            const int r = RoundBase, n = r * 2 + 4;
            _mat = Make(n, n, (x, y) => Mathf.Clamp01(0.5f + RoundBox(x, y, n * 0.5f - 1f, n * 0.5f - 1f, r)), new Vector4(r + 2, r + 2, r + 2, r + 2));
            return _mat;
        }

        /// <summary>Viền mảnh rỗng ruột (9 mảnh, trắng): nét gỗ sáng quanh nền gỗ sẫm trong suốt.</summary>
        public static Sprite Outline()
        {
            if (_outline != null) return _outline;
            const int r = RoundBase, n = r * 2 + 4;
            float half = n * 0.5f - 1f;
            _outline = Make(n, n, (x, y) =>
            {
                float d = -RoundBox(x, y, half, half, r);
                return Mathf.Clamp01(Mathf.Min(d, 5.5f - d) + 0.5f);
            }, new Vector4(r + 2, r + 2, r + 2, r + 2));
            return _outline;
        }

        /// <summary>Mặt giấy (9 mảnh, xám để nhân màu): trắng ở giữa, sậm dần ra mép như giấy cũ.</summary>
        public static Sprite Paper()
        {
            if (_paper != null) return _paper;
            const int r = RoundBase, n = r * 2 + 4;
            float half = n * 0.5f - 1f;
            _paper = Paint(n, n, (x, y) =>
            {
                float d = -RoundBox(x, y, half, half, r), k = Mathf.Clamp01(1f - d / 60f);
                k *= k;
                return new Color(1f - 0.035f * k, 1f - 0.07f * k, 1f - 0.15f * k, Mathf.Clamp01(d + 0.5f));
            }, new Vector4(r + 2, r + 2, r + 2, r + 2));
            return _paper;
        }

        /// <summary>Mặt nút (9 mảnh, xám để nhân màu): gờ sáng sát mép trên, thân sậm nhẹ dần xuống dưới.</summary>
        public static Sprite Bevel()
        {
            if (_bevel != null) return _bevel;
            const int r = RoundBase, n = r * 2 + 4;
            float half = n * 0.5f - 1f;
            _bevel = Paint(n, n, (x, y) =>
            {
                float d = -RoundBox(x, y, half, half, r), up = Mathf.Clamp(y / half, -1f, 1f);
                float g = 0.965f + 0.025f * up;
                g = Mathf.Lerp(g, 1f, Mathf.Clamp01(1.5f - Mathf.Abs(d - 6f) * 0.42f) * Mathf.Clamp01(up * 1.6f));
                g *= 1f - 0.13f * Mathf.Clamp01(1f - d / 9f) * Mathf.Clamp01(-up * 1.5f);
                return new Color(g, Mathf.Lerp(1f, g, 1.12f), Mathf.Lerp(1f, g, 1.35f), Mathf.Clamp01(d + 0.5f));   // tối đi thì ngả ấm, không xám
            }, new Vector4(r + 2, r + 2, r + 2, r + 2));
            return _bevel;
        }

        /// <summary>Vành gỗ tròn (khoanh gỗ còn vỏ): ruột rỗng, bóng đổ nhẹ vào trong. Nút tròn của menu.</summary>
        public static Sprite Hoop()
        {
            if (_hoop != null) return _hoop;
            const int n = 256;
            const float R = 125f, Band = 21f;
            _hoop = Paint(n, n, (x, y) =>
            {
                float r = Mathf.Sqrt(x * x + y * y), a = Mathf.Atan2(y, x), edge = R + (Noise(a * 3.2f + 9f, 2f) - 0.5f) * 3f, d = edge - r;
                if (d > Band) return new Color(0.3f, 0.16f, 0.06f, 0.34f * Mathf.Pow(Mathf.Clamp01(1f - (d - Band) / 16f), 2f));
                float light = Mathf.Clamp(y / R, -1f, 1f), grain = Noise(a * 5f, d * 0.55f);
                Color c = Color.Lerp(WoodMid, WoodPale, 0.4f + 0.32f * light + 0.4f * (grain - 0.5f));
                c = Color.Lerp(c, new Color(0.97f, 0.82f, 0.6f), 0.5f * Mathf.Clamp01(1.2f - Mathf.Abs(d - 8f) * 0.45f) * Mathf.Clamp01(0.3f + light));
                c = Color.Lerp(c, WoodDark, Mathf.Clamp01(1.9f - Mathf.Abs(d - 1.6f) * 0.6f));
                c = Color.Lerp(c, WoodDark, 0.8f * Mathf.Clamp01(1.4f - Mathf.Abs(d - Band + 0.8f) * 0.7f));
                c.a = Mathf.Clamp01(d + 0.5f);
                return c;
            }, Vector4.zero);
            return _hoop;
        }

        /// <summary>Lá bùa giấy: mép xé tay, sậm dần ra mép, 1 nét khung mảnh bên trong. Thẻ chiêu.</summary>
        public static Sprite Talisman()
        {
            if (_talisman != null) return _talisman;
            const int w = 220, h = 256;
            _talisman = Paint(w, h, (x, y) =>
            {
                float torn = (Noise(x * 0.055f + 3f, y * 0.055f + 8f) - 0.5f) * 7f + (Noise(x * 0.2f, y * 0.2f) - 0.5f) * 1.6f;
                float d = -RoundBox(x, y, w * 0.5f - 5f, h * 0.5f - 5f, 16f) + torn, fold = Noise(x * 0.02f + 5f, y * 0.05f);
                Color c = Color.Lerp(new Color(1f, 0.965f, 0.875f), new Color(0.93f, 0.82f, 0.62f), Mathf.Clamp01(1f - d / 34f) * 0.75f + (fold - 0.5f) * 0.25f);
                c = Color.Lerp(c, new Color(0.62f, 0.42f, 0.22f), Mathf.Clamp01(1.5f - Mathf.Abs(d - 1.4f) * 0.6f));
                float line = -RoundBox(x, y, w * 0.5f - 18f, h * 0.5f - 18f, 8f);
                c = Color.Lerp(c, new Color(0.72f, 0.5f, 0.28f), 0.5f * Mathf.Clamp01(1.3f - Mathf.Abs(line) * 0.8f));
                c.a = Mathf.Clamp01(d + 0.5f);
                return c;
            }, Vector4.zero);
            return _talisman;
        }

        private static Sprite _hoop, _talisman;

        /// <summary>Tấm biển gỗ có vân chạy ngang (9 mảnh, lề <see cref="BoardBorder"/>): đầu đề thẻ, chip trên HUD, dòng báo nhanh.</summary>
        public static Sprite Board()
        {
            if (_board != null) return _board;
            const int w = 512, h = 128, r = 24;
            _board = Paint(w, h, (x, y) =>
            {
                float wave = (Noise(x * 0.028f + 7f, y > 0f ? 3f : 9f) - 0.5f) * 3.2f;   // mép ván đẽo tay, không thẳng băng
                float d = -RoundBox(x, y, w * 0.5f - 2f, h * 0.5f - 2.6f + wave, r), up = y / (h * 0.5f);
                float bend = (Noise(x * 0.011f, y * 0.03f) - 0.5f) * 26f;
                float line = Mathf.Sin((y + bend) * 0.42f + Noise(x * 0.02f, y * 0.06f) * 2.4f), fine = Noise(x * 0.035f, (y + bend) * 0.9f);
                Color c = Color.Lerp(WoodMid, WoodPale, 0.3f + 0.13f * up + 0.15f * line + 0.3f * (fine - 0.5f));
                c = Color.Lerp(c, WoodDark, 0.3f * Mathf.Clamp01(line * -6f - 4.7f));                                             // vài thớ sẫm
                c = Color.Lerp(c, new Color(0.97f, 0.82f, 0.6f), 0.5f * Mathf.Clamp01(1.2f - Mathf.Abs(d - 6.4f) * 0.5f) * Mathf.Clamp01(up * 1.7f));
                c = Color.Lerp(c, WoodDark, 0.5f * Mathf.Clamp01(1f - d / 12f) * Mathf.Clamp01(-up * 1.7f));                      // bề dày tấm ván
                c = Color.Lerp(c, WoodDark, Mathf.Clamp01(1.9f - Mathf.Abs(d - 1.5f) * 0.65f));
                c.a = Mathf.Clamp01(d + 0.5f);
                return c;
            }, new Vector4(BoardBorder, BoardBorder, BoardBorder, BoardBorder));
            return _board;
        }

        /// <summary>Nhánh 3 lá + 1 bông hoa nhỏ cài ở góc biển gỗ (có màu sẵn, 160 × 128).</summary>
        public static Sprite Sprig()
        {
            if (_sprig != null) return _sprig;
            _sprig = Paint(160, 128, (x, y) =>
            {
                Color c = new Color(0.2f, 0.32f, 0.12f, 0f);
                Leaf(ref c, x, y, 2f, -14f, 158f, 74f, new Color(0.45f, 0.66f, 0.26f));
                Leaf(ref c, x, y, 6f, -10f, 28f, 66f, new Color(0.55f, 0.74f, 0.3f));
                Leaf(ref c, x, y, 2f, -8f, 98f, 60f, new Color(0.38f, 0.58f, 0.24f));
                for (int i = 0; i < 5; i++)
                {
                    float a = (i * 72f + 18f) * Mathf.Deg2Rad;
                    Blob(ref c, x, y, 4f + Mathf.Cos(a) * 12f, -16f + Mathf.Sin(a) * 12f, 9.5f, new Color(1f, 0.95f, 0.9f), new Color(0.72f, 0.5f, 0.42f));
                }
                Blob(ref c, x, y, 4f, -16f, 7f, new Color(1f, 0.77f, 0.28f), new Color(0.78f, 0.48f, 0.14f));
                return c;
            }, Vector4.zero);
            return _sprig;
        }

        private static void Leaf(ref Color c, float x, float y, float x0, float y0, float angle, float len, Color body)
        {
            float a = angle * Mathf.Deg2Rad, cs = Mathf.Cos(a), sn = Mathf.Sin(a);
            float u = ((x - x0) * cs + (y - y0) * sn) / len, v = (-(x - x0) * sn + (y - y0) * cs) / len;
            if (u < -0.05f || u > 1.08f) return;
            float wide = 0.29f * Mathf.Sin(Mathf.Clamp01(u) * Mathf.PI * (1.12f - 0.12f * u)) + 0.004f, d = (wide - Mathf.Abs(v)) * len;
            Color t = Color.Lerp(body, Color.white, v > 0f ? 0.12f : 0f);
            t = Color.Lerp(t, body * 0.62f, Mathf.Clamp01(1.3f - Mathf.Abs(v) * len * 0.8f) * (u < 0.86f ? 0.8f : 0f));
            t = Color.Lerp(t, new Color(0.17f, 0.28f, 0.1f), Mathf.Clamp01(2.6f - d) * 0.85f);
            Over(ref c, t, Mathf.Clamp01(d + 0.5f));
        }

        private static void Blob(ref Color c, float x, float y, float cx, float cy, float r, Color body, Color rim)
        {
            float d = r - Mathf.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy));
            Over(ref c, Color.Lerp(body, rim, Mathf.Clamp01(1.8f - d) * 0.75f), Mathf.Clamp01(d + 0.5f));
        }

        private static void Over(ref Color c, Color top, float a)
        {
            if (a <= 0f) return;
            float under = c.a * (1f - a), sum = a + under;
            c = new Color((top.r * a + c.r * under) / sum, (top.g * a + c.g * under) / sum, (top.b * a + c.b * under) / sum, sum);
        }

        /// <summary>Nhiễu mượt 0..1 (không dùng Mathf.PerlinNoise để máy nào cũng ra đúng 1 hình).</summary>
        public static float Noise(float x, float y)
        {
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
            float fx = x - ix, fy = y - iy;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            return Mathf.Lerp(Mathf.Lerp(Hash(ix, iy), Hash(ix + 1, iy), fx), Mathf.Lerp(Hash(ix, iy + 1), Hash(ix + 1, iy + 1), fx), fy);
        }

        private static float Hash(int x, int y)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263);
                h = (h ^ (h >> 13)) * 1274126177u;
                return ((h ^ (h >> 16)) & 0xFFFF) / 65535f;
            }
        }

        /// <summary>Như <see cref="Make"/> nhưng hình có màu sẵn.</summary>
        public static Sprite Paint(int w, int h, System.Func<float, float, Color> color, Vector4 border)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    Color c = color(x + 0.5f - w * 0.5f, y + 0.5f - h * 0.5f);
                    px[y * w + x] = new Color32((byte)(Mathf.Clamp01(c.r) * 255f), (byte)(Mathf.Clamp01(c.g) * 255f), (byte)(Mathf.Clamp01(c.b) * 255f), (byte)(Mathf.Clamp01(c.a) * 255f));
                }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }

        /// <summary>Khoảng cách có dấu tới khung bo góc (tâm 0, nửa rộng hx, nửa cao hy, bán kính góc r).</summary>
        public static float RoundBox(float x, float y, float hx, float hy, float r)
        {
            float qx = Mathf.Abs(x) - (hx - r), qy = Mathf.Abs(y) - (hy - r);
            float ox = Mathf.Max(qx, 0f), oy = Mathf.Max(qy, 0f);
            return Mathf.Sqrt(ox * ox + oy * oy) + Mathf.Min(Mathf.Max(qx, qy), 0f) - r;
        }

        /// <summary>Dựng texture trắng w × h với độ trong suốt = alpha(x, y) (x, y tính từ tâm, đơn vị điểm ảnh) rồi bọc thành Sprite.</summary>
        public static Sprite Make(int w, int h, System.Func<float, float, float> alpha, Vector4 border)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float a = alpha(x + 0.5f - w * 0.5f, y + 0.5f - h * 0.5f);
                    px[y * w + x] = new Color32(255, 255, 255, (byte)(Mathf.Clamp01(a) * 255f));
                }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0f, 0f, w, h), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, border);
        }
    }
}
