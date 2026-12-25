using System.Collections.Generic;
using PawAI.Core.Unity;
using UnityEngine;

namespace PawAI.Battle.View
{
    /// <summary>
    /// G71: mỗi hình vẽ 1 màu, 1 chữ, 1 huy hiệu (đĩa tối viền màu, nét trắng). Dùng chung cho ấn trên đầu quái, thẻ hình ở đáy màn, chữ nổi,
    /// hiệu ứng: nhìn màu là biết vẽ gì. Huy hiệu nướng sẵn 1 ảnh mỗi hình nên cả chục ấn trên màn vẫn chỉ vài lượt vẽ.
    /// </summary>
    public static class ShapeLook
    {
        /// <summary>Thứ tự thẻ ở đáy màn.</summary>
        public static readonly Shape[] All = { Shape.V, Shape.Caret, Shape.Z, Shape.Circle, Shape.Spiral };

        private static readonly Dictionary<Shape, Sprite> Badges = new Dictionary<Shape, Sprite>();

        public static Color Of(Shape s)
        {
            switch (s)
            {
                case Shape.V: return new Color(1f, 0.56f, 0.28f);
                case Shape.Caret: return new Color(0.45f, 0.95f, 0.5f);
                case Shape.Z: return new Color(1f, 0.88f, 0.3f);
                case Shape.Circle: return new Color(0.42f, 0.85f, 1f);
                case Shape.Spiral: return new Color(0.8f, 0.56f, 1f);
                default: return Color.white;
            }
        }

        /// <summary>Việc hình đó làm, 1 chữ.</summary>
        public static string Word(Shape s)
        {
            switch (s)
            {
                case Shape.V: return "NỆN";
                case Shape.Caret: return "HẤT";
                case Shape.Z: return "SÉT";
                case Shape.Circle: return "GOM";
                case Shape.Spiral: return "LỐC";
                default: return "";
            }
        }

        /// <summary>Hình đó làm gì, nói trọn câu (chạm vào thẻ thì hiện).</summary>
        public static string Deed(Shape s)
        {
            switch (s)
            {
                case Shape.V: return "nện cả đám ở mũi nhọn";
                case Shape.Caret: return "hất tung cả đám";
                case Shape.Z: return "sét nhảy từ con này sang con kia";
                case Shape.Circle: return "gom cả đàn vào giữa rồi tung chiêu";
                case Shape.Spiral: return "cuốn cả đàn vào lốc xoáy";
                default: return "";
            }
        }

        /// <summary>Tên để nhắc bằng chữ ("Vẽ chữ V", "Vẽ mái nhà"...).</summary>
        public static string Say(Shape s)
        {
            switch (s)
            {
                case Shape.V: return "chữ V";
                case Shape.Caret: return "mái nhà";
                case Shape.Z: return "tia chớp Z";
                case Shape.Circle: return "vòng tròn";
                case Shape.Spiral: return "xoắn ốc";
                default: return "";
            }
        }

        private static readonly Dictionary<Shape, Sprite> Strokes = new Dictionary<Shape, Sprite>();

        /// <summary>Riêng nét hình (trắng, đầu tròn), tô màu tùy chỗ: mực trên lá bùa, trắng trên ấn gỗ.</summary>
        public static Sprite Stroke(Shape s)
        {
            if (Strokes.TryGetValue(s, out Sprite b) && b != null) return b;
            List<GPoint> fit = RunePath.Fitted(s);
            IList<GPoint> path = fit.Count > 7 ? (IList<GPoint>)RunePath.Even(fit, 40) : fit;
            const int N = 160;
            return Strokes[s] = UiSprites.Make(N, N, (x, y) => Mathf.Clamp01(8.4f + (UiSprites.Noise(x * 0.045f + 4f, y * 0.045f + 7f) - 0.5f) * 6f - Far(path, 0.5f + x / (N * 0.84f), 0.5f + y / (N * 0.84f)) * 0.84f * N), Vector4.zero);
        }

        /// <summary>Màu mực của hình trên giấy: cùng tông, đậm hẳn xuống.</summary>
        public static Color Ink(Color tone) => Color.Lerp(tone, new Color(0.36f, 0.1f, 0.02f), 0.34f);

        public static Sprite Badge(Shape s)
        {
            if (Badges.TryGetValue(s, out Sprite b) && b != null) return b;
            return Badges[s] = Bake(s);
        }

        private static Sprite Bake(Shape s)
        {
            const int N = 128;
            List<GPoint> fit = RunePath.Fitted(s);
            IList<GPoint> path = fit.Count > 7 ? (IList<GPoint>)RunePath.Even(fit, 30) : fit;
            Color tone = Of(s);
            var tex = new Texture2D(N, N, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, name = "Seal" + s };
            var px = new Color32[N * N];
            for (int y = 0; y < N; y++)
                for (int x = 0; x < N; x++)
                {
                    float ux = (x + 0.5f) / N, uy = (y + 0.5f) / N;
                    float r = Mathf.Sqrt((ux - 0.5f) * (ux - 0.5f) + (uy - 0.5f) * (uy - 0.5f)) * N;
                    float d = Far(path, 0.5f + (ux - 0.5f) / 0.56f, 0.5f + (uy - 0.5f) / 0.56f) * 0.56f * N;   // hình nằm gọn trong đĩa
                    float disc = Mathf.Clamp01(62f - r), rim = Mathf.Clamp01(r - 54f), core = Mathf.Clamp01(6.4f - d), halo = Mathf.Clamp01(1f - (d - 6f) / 9f);
                    Color c = Color.Lerp(new Color(1f, 0.955f, 0.86f, 1f), Ink(tone), Mathf.Max(rim, halo * 0.16f));   // mặt giấy, vành + nét mực màu hệ
                    c = Color.Lerp(c, Ink(tone), core);
                    c.a *= disc;
                    px[y * N + x] = c;
                }
            tex.SetPixels32(px);
            tex.Apply();
            return Sprite.Create(tex, new Rect(0f, 0f, N, N), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect, Vector4.zero);
        }

        private static float Far(IList<GPoint> p, float x, float y)
        {
            float best = 9f;
            for (int i = 1; i < p.Count; i++)
            {
                float ax = p[i - 1].X, ay = p[i - 1].Y, dx = p[i].X - ax, dy = p[i].Y - ay, l = dx * dx + dy * dy;
                float t = l > 1e-8f ? Mathf.Clamp01(((x - ax) * dx + (y - ay) * dy) / l) : 0f;
                float ex = x - ax - dx * t, ey = y - ay - dy * t;
                best = Mathf.Min(best, ex * ex + ey * ey);
            }
            return Mathf.Sqrt(best);
        }
    }
}
