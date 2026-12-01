using System.Collections.Generic;
using UnityEngine;

namespace PawFit.Core.Unity
{
    /// <summary>
    /// Hình cho UI dựng bằng code (không cần file ảnh, Phase 18): chấm tròn mềm, khung bo góc 9 mảnh (co giãn không méo góc),
    /// bóng đổ mềm, vòng tròn, vạch kẻ. Tất cả màu trắng — tô màu bằng Image.color. Dựng 1 lần rồi dùng chung.
    /// </summary>
    public static class UiSprites
    {
        /// <summary>Bán kính góc gốc (điểm ảnh) của khung bo góc; Image.pixelsPerUnitMultiplier = RoundBase / bán kính muốn.</summary>
        public const int RoundBase = 64;

        /// <summary>Bán kính góc + độ nhòe gốc của bóng đổ.</summary>
        public const int ShadowRadius = 48, ShadowBlur = 28;

        private static Sprite _dot, _round, _shadow, _hole, _softGlow;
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
