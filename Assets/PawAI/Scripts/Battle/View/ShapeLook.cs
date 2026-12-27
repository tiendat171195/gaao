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
        /// <summary>Mọi hình có chiêu, theo thứ tự học (nét đơn giản tới phức tạp).</summary>
        public static readonly Shape[] All = Shapes();

        private static Shape[] Shapes()
        {
            var s = new Shape[SkillBook.Count];
            for (int i = 0; i < s.Length; i++) s[i] = SkillBook.All[i].Shape;
            return s;
        }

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
                case Shape.U: return new Color(0.58f, 0.86f, 0.36f);
                case Shape.W: return new Color(1f, 0.44f, 0.42f);
                case Shape.Heart: return new Color(1f, 0.5f, 0.7f);
                case Shape.Triangle: return new Color(0.76f, 0.66f, 0.3f);
                case Shape.M: return new Color(1f, 0.7f, 0.36f);
                case Shape.Square: return new Color(0.4f, 0.76f, 0.66f);
                case Shape.Infinity: return new Color(0.5f, 0.7f, 1f);
                case Shape.Fish: return new Color(0.3f, 0.78f, 0.9f);
                case Shape.Hourglass: return new Color(0.9f, 0.62f, 0.5f);
                case Shape.Star: return new Color(1f, 0.76f, 0.2f);
                case Shape.Spring: return new Color(0.38f, 0.9f, 0.76f);
                case Shape.Crown: return new Color(0.94f, 0.8f, 0.4f);
                case Shape.Clover: return new Color(0.36f, 0.84f, 0.46f);
                case Shape.Gem: return new Color(0.56f, 0.88f, 1f);
                case Shape.CatFace: return new Color(0.9f, 0.6f, 0.96f);
                default: return Color.white;
            }
        }

        /// <summary>Việc hình đó làm, 1 chữ (sách chiêu <see cref="SkillBook"/>).</summary>
        public static string Word(Shape s) => SkillBook.OfShape(s)?.Word ?? "";

        /// <summary>Hình đó làm gì, nói trọn câu (chạm vào thẻ thì hiện).</summary>
        public static string Deed(Shape s) => SkillBook.OfShape(s)?.Deed ?? "";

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
                case Shape.U: return "chữ U";
                case Shape.W: return "chữ W";
                case Shape.Heart: return "trái tim";
                case Shape.Triangle: return "tam giác";
                case Shape.M: return "chữ M";
                case Shape.Square: return "hình vuông";
                case Shape.Infinity: return "số 8 nằm ngang";
                case Shape.Fish: return "con cá";
                case Shape.Hourglass: return "đồng hồ cát";
                case Shape.Star: return "ngôi sao";
                case Shape.Spring: return "lò xo";
                case Shape.Crown: return "vương miện";
                case Shape.Clover: return "cỏ bốn lá";
                case Shape.Gem: return "viên ngọc";
                case Shape.CatFace: return "mặt mèo";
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
