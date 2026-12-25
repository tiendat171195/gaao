using System.Collections.Generic;
using PawAI.Core.Unity;
using UnityEngine;
using UnityEngine.UI;

namespace PawAI.Battle.View
{
    /// <summary>
    /// Vẽ 1 ấn (G60) bằng UI: nét sáng 2 lớp (quầng màu hệ + lõi trắng), chấm xanh nhấp nháy ở chỗ bắt đầu, mũi tên ở cuối nét,
    /// chấm nhỏ ở các góc gãy, và "sao chổi" chạy dọc nét đúng chiều vẽ (kiểu Okami / Magic Touch: nhìn là biết vẽ từ đâu, đi đường nào).
    /// Dùng cho bảng hướng dẫn to giữa màn và biểu tượng nhỏ trên thẻ chiêu. Chỉ hiển thị, không nhận chạm.
    /// </summary>
    public sealed class RuneGlyph
    {
        private const int CometDots = 9;
        private const float CometSeconds = 1.05f, CometRest = 0.45f;

        public readonly RectTransform Root;
        private readonly float _size, _thick;
        private readonly bool _decor;
        private readonly List<Image> _glow = new List<Image>(), _core = new List<Image>(), _marks = new List<Image>();
        private readonly Image[] _comet = new Image[CometDots];
        private Image _start, _startRing;
        private List<GPoint> _path;
        private Color _color = Color.white;
        private float _t, _alpha = 1f, _lit = -1f;
        private bool _litBack;
        private readonly List<float> _at = new List<float>();   // cuối mỗi khúc nằm ở đâu dọc nét (0..1)
        private Shape _shape = Shape.None;

        /// <param name="size">cạnh khung (đơn vị UI)</param>
        /// <param name="thickness">độ dày lõi nét</param>
        /// <param name="decor">có chấm bắt đầu, mũi tên, chấm góc, sao chổi (bảng hướng dẫn) hay chỉ nét (thẻ chiêu nhỏ)</param>
        public RuneGlyph(Transform parent, float size, float thickness, bool decor, string name = "Rune")
        {
            _size = size;
            _thick = thickness;
            _decor = decor;
            Root = Ui.Node(parent, name);
            Root.sizeDelta = new Vector2(size, size);
            if (!decor) return;
            for (int i = 0; i < CometDots; i++)
            {
                _comet[i] = Ui.Img(Root, i == 0 ? UiSprites.SoftGlow() : UiSprites.Dot(), Color.clear, "Comet");
                _comet[i].rectTransform.anchorMin = _comet[i].rectTransform.anchorMax = new Vector2(0.5f, 0.5f);
            }
        }

        public Shape Shape => _shape;

        public bool Visible
        {
            get => Root.gameObject.activeSelf;
            set
            {
                if (Root.gameObject.activeSelf != value) Root.gameObject.SetActive(value);
            }
        }

        /// <summary>Độ đậm chung (0..1).</summary>
        public float Alpha
        {
            get => _alpha;
            set
            {
                if (Mathf.Approximately(_alpha, value)) return;
                _alpha = value;
                Paint();
            }
        }

        /// <summary>Phần nét ngón tay đã lần qua sáng vàng (0..1; back = lần từ cuối nét về). Chưa gọi lần nào = nét thường.</summary>
        public void Lit(float to, bool back = false)
        {
            if (Mathf.Approximately(_lit, to) && _litBack == back) return;
            _lit = to;
            _litBack = back;
            Paint();
        }

        /// <summary>Đổi ấn / màu (dựng lại nét khi đổi ấn).</summary>
        public void Set(Shape s, Color color)
        {
            _color = color;
            if (s != _shape)
            {
                _shape = s;
                Build();
            }
            Paint();
        }

        /// <summary>Gọi mỗi frame: sao chổi chạy dọc nét, chấm bắt đầu nhấp nháy.</summary>
        public void Tick(float dt)
        {
            if (!_decor || _path == null || _path.Count < 2 || !Visible) return;
            _t += dt;
            float cycle = CometSeconds + CometRest, k = Mathf.Repeat(_t, cycle) / CometSeconds;
            for (int i = 0; i < CometDots; i++)
            {
                float t = k - i * 0.035f;
                bool on = t >= 0f && t <= 1f && k <= 1f + CometDots * 0.035f;
                Image d = _comet[i];
                if (!on)
                {
                    d.color = Color.clear;
                    continue;
                }
                GPoint p = RunePath.At(_path, Mathf.Clamp01(t));
                d.rectTransform.anchoredPosition = Local(p);
                float head = 1f - i / (float)CometDots;
                float sz = i == 0 ? _thick * 4.2f : _thick * (0.5f + 1.1f * head);
                d.rectTransform.sizeDelta = new Vector2(sz, sz);
                d.color = i == 0 ? new Color(_color.r, _color.g, _color.b, 0.9f * _alpha) : new Color(1f, 1f, 1f, 0.95f * head * _alpha);
            }
            if (_startRing != null)
            {
                float pulse = Mathf.Repeat(_t, 0.9f) / 0.9f;
                _startRing.rectTransform.localScale = Vector3.one * (1f + 0.9f * pulse);
                _startRing.color = new Color(0.45f, 1f, 0.6f, (1f - pulse) * 0.85f * _alpha);
            }
        }

        private Vector2 Local(GPoint p) => new Vector2((p.X - 0.5f) * _size, (p.Y - 0.5f) * _size);

        private void Build()
        {
            foreach (Image i in _glow) Object.Destroy(i.gameObject);
            foreach (Image i in _core) Object.Destroy(i.gameObject);
            foreach (Image i in _marks) Object.Destroy(i.gameObject);
            _glow.Clear();
            _core.Clear();
            _marks.Clear();
            _at.Clear();
            _start = _startRing = null;
            _path = _shape == Shape.None ? null : RunePath.Fitted(_shape);
            if (_path == null || _path.Count < 2) return;
            // hình cong (U, ∞, vòng): lấy đều 26 điểm; hình gãy (V, Z, ∧...): giữ đúng các đỉnh cho góc sắc
            IList<GPoint> pts = _path.Count > 7 ? (IList<GPoint>)RunePath.Even(_path, 26) : _path;
            if (_lit >= 0f) pts = RunePath.Even(_path, 41);   // nét để lần theo: chia đều cho phần sáng chạy mượt
            for (int i = 1; i < pts.Count; i++) _at.Add((i - 0.5f) / (pts.Count - 1));
            for (int i = 1; i < pts.Count; i++) Segment(pts, i, _thick * 2.8f, _glow, "Glow", _lit >= 0f);
            for (int i = 1; i < pts.Count; i++) Segment(pts, i, _thick, _core, "Core", _lit >= 0f);
            if (!_decor) return;
            foreach (float c in RunePath.Corners(_path))   // góc gãy: chấm sáng nhỏ = chỗ đổi hướng
            {
                Image m = Ui.Img(Root, UiSprites.Dot(), Color.white, "Corner");
                Place(m, Local(RunePath.At(_path, c)), _thick * 1.9f);
                _marks.Add(m);
            }
            RunePath.Heading(_path, 1f, out float hx, out float hy);   // mũi tên ở cuối nét
            Vector2 end = Local(_path[_path.Count - 1]);
            float ang = Mathf.Atan2(hy, hx) * Mathf.Rad2Deg;
            for (int s = -1; s <= 1; s += 2)
            {
                float a = (ang + 180f + 38f * s) * Mathf.Deg2Rad;
                Vector2 tip = end + new Vector2(hx, hy) * _thick * 1.2f;
                Vector2 tail = tip + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * _thick * 3.6f;
                Image arm = Ui.Rounded(Root, Color.white, _thick * 0.5f, "Arrow");
                Line(arm, tip, tail, _thick);
                _marks.Add(arm);
            }
            _startRing = Ui.Img(Root, UiSprites.Ring(8), Color.white, "StartRing");
            Place(_startRing, Local(_path[0]), _thick * 4.4f);
            _start = Ui.Img(Root, UiSprites.Dot(), Color.white, "Start");
            Place(_start, Local(_path[0]), _thick * 2.6f);
            _marks.Add(_startRing);
            _marks.Add(_start);
            foreach (Image c in _comet) c.transform.SetAsLastSibling();
        }

        private void Segment(IList<GPoint> p, int n, float thick, List<Image> into, string name, bool dense)
        {
            Image img = dense ? Ui.Img(Root, null, Color.white, name) : Ui.Rounded(Root, Color.white, thick * 0.5f, name);   // khúc nhỏ sát nhau: đầu vuông, gần như không chồng, khỏi thành chuỗi hạt
            Vector2 a = Local(p[n - 1]), b = Local(p[n]);
            Line(img, a, b, thick);
            if (dense)   // chỗ nét quay thì khúc dài thêm vừa đủ che khe ở mép ngoài
                img.rectTransform.sizeDelta = new Vector2((b - a).magnitude + 1.5f + thick * 0.5f * (Bend(p, n - 1) + Bend(p, n)), thick);
            into.Add(img);
        }

        /// <summary>tan(nửa góc quay) tại đỉnh i, không quá 1.</summary>
        private static float Bend(IList<GPoint> p, int i)
        {
            if (i <= 0 || i >= p.Count - 1) return 0f;
            var u = new Vector2(p[i].X - p[i - 1].X, p[i].Y - p[i - 1].Y);
            var v = new Vector2(p[i + 1].X - p[i].X, p[i + 1].Y - p[i].Y);
            float turn = Mathf.Abs(Mathf.Atan2(u.x * v.y - u.y * v.x, u.x * v.x + u.y * v.y));
            return Mathf.Min(1f, Mathf.Tan(Mathf.Min(1.5f, turn * 0.5f)));
        }

        private static void Line(Image img, Vector2 a, Vector2 b, float thick)
        {
            RectTransform rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            Vector2 d = b - a;
            rt.anchoredPosition = (a + b) * 0.5f;
            rt.sizeDelta = new Vector2(d.magnitude + thick, thick);
            rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg);
            img.raycastTarget = false;
        }

        private static void Place(Image img, Vector2 at, float size)
        {
            RectTransform rt = img.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = at;
            rt.sizeDelta = new Vector2(size, size);
            img.raycastTarget = false;
        }

        private void Paint()
        {
            for (int i = 0; i < _core.Count; i++)
            {
                bool lit = _lit > 0f && (_litBack ? 1f - _at[i] : _at[i]) <= _lit;
                _glow[i].color = lit ? new Color(1f, 0.76f, 0.2f, 0.5f * _alpha) : new Color(_color.r, _color.g, _color.b, 0.32f * _alpha);
                _core[i].color = lit ? new Color(1f, 0.9f, 0.45f, _alpha) : new Color(1f, 1f, 1f, 0.92f * _alpha);
            }
            foreach (Image i in _marks)
                if (i != _startRing)
                    i.color = i == _start ? new Color(0.45f, 1f, 0.6f, _alpha) : new Color(1f, 0.95f, 0.75f, 0.95f * _alpha);
        }
    }
}
