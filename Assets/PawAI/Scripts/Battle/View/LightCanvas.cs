using System.Collections.Generic;
using PawAI.Core.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Battle.View
{
    /// <summary>
    /// Giấy vẽ ánh sáng trên giao diện (Dat 25/12 "làm đẹp hiệu ứng hướng dẫn và ánh sáng vuốt"): 1 lưới tự dựng lại mỗi khung hình, 1 tấm ảnh chung, nên cả nét cọ,
    /// quầng, sao, tia và dấu chân chỉ tốn 1 lượt vẽ. Dùng vật liệu UI sẵn có (không shader riêng). Chỉ hiển thị, không nhận chạm.
    /// Cách dùng: Begin → Dab / Stroke / Dart → Commit.
    /// </summary>
    public sealed class LightCanvas : MaskableGraphic
    {
        /// <summary>Ô trong tấm ảnh chung.</summary>
        public enum Cell { Glow = 0, Star = 1, Paw = 2, Disc = 3, Ring = 4, Beam = 5, Spark = 6, Solid = 7, Seal = 8, Diamond = 9 }

        private const int W = 512, H = 256, S = 64, BrushH = 120;
        private static Texture2D _atlas;

        private readonly List<Vector3> _v = new List<Vector3>(1024);
        private readonly List<Color32> _c = new List<Color32>(1024);
        private readonly List<Vector2> _uv = new List<Vector2>(1024);
        private readonly List<int> _i = new List<int>(2048);

        public override Texture mainTexture => Atlas();

        public static LightCanvas Create(Transform parent, string name)
        {
            RectTransform rt = Ui.Node(parent, name);
            var l = rt.gameObject.AddComponent<LightCanvas>();
            l.raycastTarget = false;
            l.color = Color.white;
            return l;
        }

        public void Begin()
        {
            _v.Clear();
            _c.Clear();
            _uv.Clear();
            _i.Clear();
        }

        /// <summary>Đưa lưới vừa dựng lên màn.</summary>
        public void Commit() => SetVerticesDirty();

        protected override void OnPopulateMesh(VertexHelper vh)
        {
            vh.Clear();
            for (int i = 0; i < _v.Count; i++) vh.AddVert(_v[i], _c[i], _uv[i]);
            for (int i = 0; i + 2 < _i.Count; i += 3) vh.AddTriangle(_i[i], _i[i + 1], _i[i + 2]);
        }

        // ------------------------------------------------------------------ nét vẽ

        /// <summary>1 hình tròn / sao / dấu chân... tâm `at`, rộng × cao, xoay `deg` độ.</summary>
        public void Dab(Vector2 at, float w, float h, float deg, Color c, Cell cell)
        {
            if (c.a <= 0.004f || w <= 0.2f || h <= 0.2f) return;
            float a = deg * Mathf.Deg2Rad, cs = Mathf.Cos(a), sn = Mathf.Sin(a);
            var x = new Vector2(cs, sn) * (w * 0.5f);
            var y = new Vector2(-sn, cs) * (h * 0.5f);
            Uv(cell, out float u0, out float u1, out float v0, out float v1);
            Color32 k = c;
            int b = _v.Count;
            Put(at - x - y, k, u0, v0);
            Put(at - x + y, k, u0, v1);
            Put(at + x + y, k, u1, v1);
            Put(at + x - y, k, u1, v0);
            Quad(b, b + 1, b + 2, b + 3);
        }

        public void Dab(Vector2 at, float size, Color c, Cell cell = Cell.Glow, float deg = 0f) => Dab(at, size, size, deg, c, cell);

        /// <summary>Chuỗi quầng mềm dọc nét: sáng đều cả ở góc gập (dải rộng thì chồng lên nhau ở góc trong).</summary>
        public void Halo(IList<Vector2> p, int from, int to, float size, Color c, float step)
        {
            if (to < from) return;
            Dab(p[from], size, c);
            float run = 0f;
            for (int i = from + 1; i <= to; i++)
            {
                Vector2 d = p[i] - p[i - 1];
                float len = d.magnitude;
                for (float s = step - run; s <= len; s += step) Dab(p[i - 1] + d * (s / len), size, c);
                run = Mathf.Repeat(run + len, step);
            }
        }

        /// <summary>
        /// Dải theo đường gấp khúc: bề rộng và màu từng điểm. brush = thớ cọ khô chạy dọc nét, không thì mép mềm đều.
        /// `along` = vị trí dọc nét (0..1) để thớ cọ không trôi khi nét dài ra.
        /// </summary>
        public void Stroke(IList<Vector2> p, int from, int to, IList<float> width, IList<Color> tint, bool brush, IList<float> along = null)
        {
            if (to - from < 1) return;
            Uv(Cell.Beam, out float u0, out float u1, out float v0, out float v1);
            float mid = (u0 + u1) * 0.5f;
            if (brush)
            {
                v0 = (H - BrushH + 0.5f) / H;
                v1 = (H - 0.5f) / H;
            }
            int b = _v.Count;
            for (int i = from; i <= to; i++)
            {
                Vector2 a = i > from ? (p[i] - p[i - 1]).normalized : Vector2.zero, z = i < to ? (p[i + 1] - p[i]).normalized : Vector2.zero;
                Vector2 t = a + z;
                if (t.sqrMagnitude < 0.02f) t = i > from ? a : z;
                t.Normalize();
                var n = new Vector2(-t.y, t.x);
                float bend = i > from && i < to ? Mathf.Max(0.72f, Mathf.Abs(Vector2.Dot(n, new Vector2(-a.y, a.x)))) : 1f;   // góc gập: nới ra cho nét khỏi thắt
                n *= width[i] * 0.5f / bend;
                float u = brush ? 0.004f + 0.992f * (along != null ? along[i] : (i - from) / (float)(to - from)) : mid;
                Color32 c = tint[i];
                Put(p[i] + n, c, u, v1);
                Put(p[i] - n, c, u, v0);
                if (i == from) continue;
                int q = b + (i - from - 1) * 2;
                Quad(q, q + 2, q + 3, q + 1);
            }
        }

        /// <summary>Đầu mũi tên kiểu hất cọ: mũi nhọn, 2 cánh vuốt ra sau, khuyết ở lưng.</summary>
        public void Dart(Vector2 tip, Vector2 dir, float length, float wide, Color c)
        {
            if (c.a <= 0.004f) return;
            var n = new Vector2(-dir.y, dir.x);
            Uv(Cell.Solid, out float u0, out float u1, out float v0, out float v1);
            float u = (u0 + u1) * 0.5f, v = (v0 + v1) * 0.5f;
            Color32 k = c;
            int b = _v.Count;
            Put(tip, k, u, v);
            Put(tip - dir * length + n * (wide * 0.5f), k, u, v);
            Put(tip - dir * (length * 0.62f), k, u, v);
            Put(tip - dir * length - n * (wide * 0.5f), k, u, v);
            Quad(b, b + 1, b + 2, b + 3);
            k.a = 0;   // viền mờ dần 2 đơn vị quanh mũi tên cho mép mịn (giao diện không khử răng cưa)
            for (int i = 0; i < 4; i++)
            {
                Vector2 at = _v[b + i], prev = _v[b + (i + 3) % 4], next = _v[b + (i + 1) % 4], e = (at - prev).normalized + (next - at).normalized;
                Put(at + new Vector2(e.y, -e.x).normalized * 2.4f, k, u, v);   // 4 đỉnh đi ngược chiều kim đồng hồ: phía ngoài ở bên phải cạnh
            }
            for (int i = 0; i < 4; i++) Quad(b + i, b + (i + 1) % 4, b + 4 + (i + 1) % 4, b + 4 + i);
        }

        private void Put(Vector2 p, Color32 c, float u, float v)
        {
            _v.Add(p);
            _c.Add(c);
            _uv.Add(new Vector2(u, v));
        }

        private void Quad(int a, int b, int c, int d)
        {
            _i.Add(a);
            _i.Add(b);
            _i.Add(c);
            _i.Add(a);
            _i.Add(c);
            _i.Add(d);
        }

        // ------------------------------------------------------------------ tấm ảnh chung

        private static void Uv(Cell cell, out float u0, out float u1, out float v0, out float v1)
        {
            int k = (int)cell, col = k % (W / S), row = k / (W / S);
            u0 = (col * S + 0.5f) / W;
            u1 = ((col + 1) * S - 0.5f) / W;
            v0 = (row * S + 0.5f) / H;
            v1 = ((row + 1) * S - 0.5f) / H;
        }

        /// <summary>Tấm 512 × 256 vẽ bằng code: nửa dưới 10 ô 64 px, nửa trên 1 dải nét cọ dài.</summary>
        private static Texture2D Atlas()
        {
            if (_atlas != null) return _atlas;
            var px = new Color32[W * H];
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(255, 255, 255, 0);
            for (int k = 0; k <= (int)Cell.Diamond; k++)
                for (int y = 0; y < S; y++)
                    for (int x = 0; x < S; x++)
                        Set(px, k % (W / S) * S + x, k / (W / S) * S + y, Mask((Cell)k, (x + 0.5f) / S * 2f - 1f, (y + 0.5f) / S * 2f - 1f));
            for (int y = 0; y < BrushH; y++)
                for (int x = 0; x < W; x++)
                    Set(px, x, H - BrushH + y, Brush((x + 0.5f) / W, (y + 0.5f) / BrushH * 2f - 1f));
            _atlas = new Texture2D(W, H, TextureFormat.RGBA32, false) { name = "LightAtlas", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            _atlas.SetPixels32(px);
            _atlas.Apply(false, true);
            return _atlas;
        }

        private static void Set(Color32[] px, int x, int y, float a) => px[y * W + x] = new Color32(255, 255, 255, (byte)Mathf.RoundToInt(Mathf.Clamp01(a) * 255f));

        /// <summary>Thớ cọ: mép xơ theo nhiễu, vài sợi khô chạy dọc; giữa nét đặc.</summary>
        private static float Brush(float u, float v)
        {
            float edge = 0.83f + 0.07f * (UiSprites.Noise(u * 34f, v > 0f ? 3f : 11f) - 0.5f) * 2f + 0.04f * (UiSprites.Noise(u * 120f, v > 0f ? 23f : 31f) - 0.5f) * 2f;
            float a = Mathf.Clamp01((edge - Mathf.Abs(v)) / 0.13f);
            float hair = UiSprites.Noise(u * 16f + 40f, v * 11f + 7f), dry = Mathf.Clamp01((Mathf.Abs(v) - 0.25f) / 0.6f);
            return a * (1f - 0.62f * dry * Mathf.Clamp01((hair - 0.46f) / 0.22f));
        }

        private static float Mask(Cell cell, float x, float y)
        {
            float r = Mathf.Sqrt(x * x + y * y);
            switch (cell)
            {
                case Cell.Glow:
                {
                    float f = Mathf.Clamp01(1f - r);
                    return f * f * (3f - 2f * f);
                }
                case Cell.Star:   // 4 cánh nhọn + nhân
                {
                    float ax = Mathf.Abs(x), ay = Mathf.Abs(y);
                    float arm = Mathf.Clamp01(1f - ax) * Mathf.Clamp01(1f - ay / (0.1f * (1.02f - ax) + 0.004f)) + Mathf.Clamp01(1f - ay) * Mathf.Clamp01(1f - ax / (0.1f * (1.02f - ay) + 0.004f));
                    float core = Mathf.Clamp01(1f - r * 3.2f), soft = Mathf.Clamp01(1f - r * 1.6f);
                    return arm + core + soft * soft * 0.35f;
                }
                case Cell.Paw:
                {
                    float d = Mathf.Min(Oval(x, y + 0.3f, 0.44f, 0.36f), Mathf.Min(Mathf.Min(Oval(x + 0.62f, y - 0.1f, 0.19f, 0.25f), Oval(x - 0.62f, y - 0.1f, 0.19f, 0.25f)),
                                        Mathf.Min(Oval(x + 0.24f, y - 0.5f, 0.2f, 0.27f), Oval(x - 0.24f, y - 0.5f, 0.2f, 0.27f))));
                    return Mathf.Clamp01(0.5f - d * 16f);
                }
                case Cell.Disc:
                    return Mathf.Clamp01((0.94f - r) * 24f);
                case Cell.Ring:
                    return Mathf.Clamp01(1f - Mathf.Abs(r - 0.86f) / 0.055f) + 0.3f * Mathf.Clamp01(1f - Mathf.Abs(r - 0.82f) / 0.17f);
                case Cell.Beam:
                {
                    float f = Mathf.Clamp01(1f - Mathf.Abs(y));
                    return f * f * (3f - 2f * f);
                }
                case Cell.Spark:   // giọt sáng: đầu tròn bên phải, đuôi nhọn bên trái
                {
                    float t = Mathf.Clamp01((x + 1f) * 0.5f), half = 0.5f * t * Mathf.Sqrt(Mathf.Clamp01((1f - t) * 5f));
                    return half > 0.001f ? Mathf.Clamp01(1f - Mathf.Abs(y) / half) * (0.2f + 0.8f * t) * 1.5f : 0f;
                }
                case Cell.Solid:
                    return 1f;
                case Cell.Diamond:
                    return Mathf.Clamp01((0.9f - Mathf.Abs(x) - Mathf.Abs(y)) * 16f);
                default:   // Seal: vòng phép 2 lớp + 12 vạch + 4 nốt
                {
                    float line = Mathf.Max(Mathf.Clamp01(1f - Mathf.Abs(r - 0.92f) / 0.03f), 0.7f * Mathf.Clamp01(1f - Mathf.Abs(r - 0.74f) / 0.025f));
                    float turn = Mathf.Atan2(y, x) / (Mathf.PI * 2f) * 12f, off = Mathf.Abs(turn - Mathf.Round(turn)) / 12f * Mathf.PI * 2f * r;
                    if (r > 0.76f && r < 0.9f) line = Mathf.Max(line, 0.85f * Mathf.Clamp01(1f - off / 0.03f));
                    return line;
                }
            }
        }

        private static float Oval(float x, float y, float rx, float ry) => (Mathf.Sqrt(x * x / (rx * rx) + y * y / (ry * ry)) - 1f) * Mathf.Min(rx, ry);
    }
}
