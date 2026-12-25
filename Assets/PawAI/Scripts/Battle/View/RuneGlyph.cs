using System.Collections.Generic;
using PawAI.Core.Unity;
using UnityEngine;

namespace PawAI.Battle.View
{
    /// <summary>
    /// 1 ấn vẽ bằng ánh sáng (G60, làm lại 25/12 cho hợp lá bùa): nét cọ màu của chiêu, lõi sáng, viền mực sẫm cho nổi trên cỏ; chỗ bắt đầu là đồng giấy in dấu chân mèo,
    /// cuối nét hất thành mũi tên, có đốm sáng chạy đúng chiều vẽ. Phần ngón tay đã lần qua hóa vàng, tia bắn ra ở chỗ ngón tay.
    /// Mở ra thì nét tự viết ra từ đầu tới cuối. Dùng cho bảng hướng dẫn, nét sáng của lá bùa và ấn bừng lên khi vẽ trúng. Chỉ hiển thị, không nhận chạm.
    /// </summary>
    public sealed class RuneGlyph
    {
        private const int N = 64;
        private const float RunSeconds = 1.05f, RunRest = 0.35f, WriteSeconds = 0.32f;
        private static readonly Color Ink = new Color(0.16f, 0.07f, 0.03f), Cream = new Color(1f, 0.97f, 0.87f), Gold = new Color(1f, 0.76f, 0.2f), GoldHot = new Color(1f, 0.93f, 0.6f);

        public readonly RectTransform Root;
        private readonly LightCanvas _on;
        private readonly Sparks _sparks = new Sparks(40);
        private readonly float _size, _thick;
        private readonly bool _decor;
        private readonly Vector2[] _p = new Vector2[N];
        private readonly float[] _at = new float[N], _w = new float[N], _bodyW = new float[N], _coreW = new float[N];
        private readonly Color[] _bodyC = new Color[N], _coreC = new Color[N];
        private Vector2 _out = Vector2.right;
        private Color _color = Color.white, _deep = Color.white;
        private float _t, _written, _alpha = 1f, _lit = -1f, _shown, _turn;
        private bool _litBack, _held;
        private Shape _shape = Shape.None;

        /// <param name="size">cạnh khung (đơn vị UI)</param>
        /// <param name="thickness">độ dày nét</param>
        /// <param name="decor">có chỗ bắt đầu, mũi tên, vòng phép, đốm chạy (hướng dẫn) hay chỉ nét (ấn bừng sáng)</param>
        public RuneGlyph(Transform parent, float size, float thickness, bool decor, string name = "Rune")
        {
            _size = size;
            _thick = thickness;
            _decor = decor;
            _on = LightCanvas.Create(parent, name);
            Root = _on.rectTransform;
            Root.sizeDelta = new Vector2(size, size);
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

        /// <summary>Độ đậm chung (0..1), hiện ra ở lần Tick sau.</summary>
        public float Alpha
        {
            get => _alpha;
            set => _alpha = value;
        }

        /// <summary>Ngón tay đang đặt lên màn: cất đốm chạy mẫu, tia bắn ở chỗ đang lần tới.</summary>
        public bool Held { set => _held = value; }

        /// <summary>Phần nét ngón tay đã lần qua hóa vàng (0..1; back = lần từ cuối nét về). Chưa gọi lần nào = nét thường.</summary>
        public void Lit(float to, bool back = false)
        {
            _lit = to;
            _litBack = back;
        }

        /// <summary>Viết lại nét từ đầu (mỗi lần mở).</summary>
        public void Write()
        {
            _written = _shown = _t = 0f;
            _sparks.Clear();
        }

        public void Set(Shape s, Color color)
        {
            _color = _decor ? Vivid(color) : Color.Lerp(Vivid(color), Color.white, 0.22f);
            _deep = Color.Lerp(_color, new Color(_color.r * 0.45f, _color.g * 0.3f, _color.b * 0.4f), 0.35f);
            if (s != _shape)
            {
                _shape = s;
                Build();
                Write();
            }
            if (!_decor) _written = 1f;
            Paint();
        }

        /// <summary>Màu dùng cho ánh sáng: rực hơn, đủ sáng để nổi trên cỏ mà vẫn ra màu hệ.</summary>
        public static Color Vivid(Color c)
        {
            float hi = Mathf.Max(c.r, Mathf.Max(c.g, c.b)), lo = Mathf.Min(c.r, Mathf.Min(c.g, c.b));
            if (hi < 1e-3f) return Color.white;
            float k = 1f / hi, pull = lo * k * 0.55f;   // bớt phần trắng lẫn trong màu
            float F(float v) => Mathf.Clamp01((v * k - pull) / (1f - pull));
            return new Color(F(c.r), F(c.g), F(c.b), 1f);
        }

        /// <summary>Gọi mỗi khung hình.</summary>
        public void Tick(float dt)
        {
            if (_shape == Shape.None || !Visible) return;
            _t += dt;
            _turn += dt * 14f;
            _written = Mathf.Min(1f, _written + dt / WriteSeconds);
            _shown = Mathf.MoveTowards(_shown, Mathf.Max(0f, _lit), dt * 5f);   // phần vàng đuổi theo ngón tay cho mượt
            if (_shown > _lit) _shown = Mathf.Max(0f, _lit);
            _sparks.Tick(dt);
            if (_decor)
            {
                if (_written < 1f && _t > 0.02f) _sparks.Emit(On(Ease(_written)), 1, Vector2.zero, 90f, _thick * 1.1f, 0.4f, Cream, LightCanvas.Cell.Star, _thick * 0.4f);
                else if (_held && _lit > 0.01f && _lit < 0.995f && Random.value < dt * 46f)
                    _sparks.Emit(On(_litBack ? 1f - _shown : _shown), 1, Vector2.zero, 210f, _thick * 0.95f, 0.45f, GoldHot, Random.value < 0.4f ? LightCanvas.Cell.Star : LightCanvas.Cell.Spark, 4f);
            }
            Paint();
        }

        // ------------------------------------------------------------------ dựng nét

        private static float Ease(float k) => 1f - (1f - k) * (1f - k);

        private Vector2 On(float t)
        {
            float f = Mathf.Clamp01(t) * (N - 1);
            int i = Mathf.Min(N - 2, (int)f);
            return Vector2.Lerp(_p[i], _p[i + 1], f - i);
        }

        /// <summary>Đường nét đều điểm, góc gập bo nhẹ như tay cầm cọ xoay ngòi; bề rộng theo kiểu bút lông (nét xiên đậm hơn, 2 đầu thon).</summary>
        private void Build()
        {
            if (_shape == Shape.None) return;
            List<GPoint> path = RunePath.Fitted(_shape);
            if (path.Count < 2) return;
            GPoint[] e = RunePath.Even(path, N);
            for (int i = 0; i < N; i++)
            {
                _p[i] = new Vector2((e[i].X - 0.5f) * _size, (e[i].Y - 0.5f) * _size);
                _at[i] = i / (float)(N - 1);
            }
            for (int pass = 0; pass < 2; pass++)
            {
                Vector2 was = _p[0];
                for (int i = 1; i < N - 1; i++)
                {
                    Vector2 now = _p[i];
                    _p[i] = (was + now * 2f + _p[i + 1]) * 0.25f;
                    was = now;
                }
            }
            for (int i = 0; i < N; i++)
            {
                Vector2 d = _p[Mathf.Min(N - 1, i + 1)] - _p[Mathf.Max(0, i - 1)];
                float slant = Mathf.Abs(Mathf.Sin(Mathf.Atan2(d.y, d.x) - 0.7f)), t = _at[i];
                _w[i] = (0.82f + 0.3f * slant) * Mathf.Lerp(0.55f, 1f, Mathf.Clamp01(t / 0.07f)) * Mathf.Lerp(0.5f, 1f, Mathf.Clamp01((1f - t) / 0.12f));
            }
            RunePath.Heading(path, 1f, out float hx, out float hy);
            _out = new Vector2(hx, hy);
        }

        private static Color A(Color c, float a) => new Color(c.r, c.g, c.b, a);

        private void Paint()
        {
            _on.Begin();
            if (_shape != Shape.None && _alpha > 0.01f)
            {
                float a = _alpha, wrote = Ease(_written);
                int last = Mathf.Clamp(Mathf.CeilToInt(wrote * (N - 1)), 1, N - 1);
                bool gold = !_decor;   // ấn bừng sáng: cả nét rực màu của nó
                float cycle = RunSeconds + RunRest, run = _held || _written < 1f ? -1f : Mathf.Repeat(_t - WriteSeconds, cycle) / RunSeconds;
                if (_decor) _on.Dab(Vector2.zero, _size * 1.5f * (0.9f + 0.1f * wrote), A(_color, 0.3f * a * wrote), LightCanvas.Cell.Seal, _turn);   // vòng phép xoay chậm sau nét
                _on.Halo(_p, 0, last, _thick * 4.4f, A(Ink, 0.2f * a), _thick * 1.1f);
                _on.Halo(_p, 0, last, _thick * 5.6f, A(_color, (gold ? 0.2f : 0.11f) * a), _thick * 1.3f);
                for (int i = 0; i <= last; i++)
                {
                    float t = _at[i], done = _lit > 0f ? Mathf.Clamp01((_shown - (_litBack ? 1f - t : t)) / 0.025f + 0.5f) * (_shown > 0f ? 1f : 0f) : 0f;
                    float wave = run >= 0f ? Mathf.Exp(-Sq((t - run) / (t < run ? 0.13f : 0.03f))) : 0f, ripple = 0.5f + 0.5f * Mathf.Sin((t * 5f - _t * 1.5f) * Mathf.PI * 2f);
                    _bodyW[i] = _thick * 2.5f * _w[i] * (1f + 0.22f * done + 0.2f * wave);
                    _bodyC[i] = A(Color.Lerp(Color.Lerp(_deep, _color, gold ? 1f : 0.4f + 0.35f * ripple + 0.25f * wave), Gold, done), (gold ? 1f : Mathf.Lerp(0.88f, 1f, done)) * a);
                    _coreW[i] = _thick * _w[i] * (0.72f + 0.55f * done + 0.85f * wave);
                    _coreC[i] = A(Color.Lerp(Cream, GoldHot, done * 0.5f), (gold ? 1f : Mathf.Max(done, 0.42f + 0.22f * ripple + wave)) * a);
                }
                if (_shown > 0.01f)
                {
                    int cut = Mathf.Clamp(Mathf.RoundToInt((_litBack ? 1f - _shown : _shown) * (N - 1)), 0, last);
                    _on.Halo(_p, _litBack ? cut : 0, _litBack ? last : cut, _thick * 6.4f, A(Gold, 0.17f * a), _thick * 1.3f);
                }
                if (_decor && wrote > 0.97f) Arrow(a, _litBack ? _shown > 0.03f : _shown > 0.97f);
                _on.Stroke(_p, 0, last, _bodyW, _bodyC, true, _at);
                _on.Stroke(_p, 0, last, _coreW, _coreC, false);
                if (_decor)
                {
                    Start(a);
                    if (run >= 0f && run <= 1.12f)   // đốm sáng dẫn đường
                    {
                        Vector2 h = On(run);
                        float f = Mathf.Clamp01((1.12f - run) / 0.12f) * a;
                        _on.Dab(h, _thick * 6f, A(_color, 0.55f * f));
                        _on.Dab(h, _thick * 3.2f, A(Color.white, 0.9f * f));
                        _on.Dab(h, _thick * 6.4f, A(Color.white, f), LightCanvas.Cell.Star, _t * 90f);
                    }
                    if (_written < 1f) _on.Dab(On(wrote), _thick * 5.5f, A(Color.white, a), LightCanvas.Cell.Star, _t * 200f);
                    if (_held && _shown > 0.01f)
                    {
                        Vector2 h = On(_litBack ? 1f - _shown : _shown);
                        _on.Dab(h, _thick * 8f, A(Gold, 0.55f * a));
                        _on.Dab(h, _thick * 7f, A(Color.white, a), LightCanvas.Cell.Star, _t * 130f);
                    }
                }
                _sparks.Draw(_on, a);
            }
            _on.Commit();
        }

        private void Arrow(float a, bool lit)
        {
            Vector2 tip = _p[N - 1] + _out * _thick * 2.5f;
            _on.Dart(tip + _out * _thick * 0.5f, _out, _thick * 4.7f, _thick * 5.1f, A(Ink, 0.55f * a));
            _on.Dart(tip, _out, _thick * 4f, _thick * 4.3f, A(lit ? Gold : _color, a));
            _on.Dart(tip - _out * _thick * 0.75f, _out, _thick * 2.5f, _thick * 2.4f, A(Cream, 0.95f * a));
        }

        /// <summary>Chỗ đặt ngón tay: đồng giấy viền gỗ in dấu chân mèo, vòng sáng lan ra mời chạm; lần từ cuối nét về thì đồng giấy mờ đi.</summary>
        private void Start(float a)
        {
            bool begun = _shown > 0.02f && !_litBack;
            float beat = Mathf.Repeat(_t, 1.1f) / 1.1f, d = _thick * 3.3f, fade = _shown > 0.02f ? (begun ? 0.8f : 0.5f) : 1f;
            if (!begun && !_held) _on.Dab(_p[0], d * (1.2f + 1.1f * beat), A(Cream, (1f - beat) * 0.9f * a), LightCanvas.Cell.Ring);
            _on.Dab(_p[0], d * 1.9f, A(Ink, 0.4f * a * fade));
            _on.Dab(_p[0], d * 1.2f, A(new Color(0.45f, 0.25f, 0.12f), a * fade), LightCanvas.Cell.Disc);
            _on.Dab(_p[0], d * 1.02f, A(begun ? GoldHot : new Color(1f, 0.95f, 0.82f), a * fade), LightCanvas.Cell.Disc);
            _on.Dab(_p[0] - new Vector2(0f, d * 0.03f), d * 0.66f, A(_deep, a * fade), LightCanvas.Cell.Paw);
        }

        private static float Sq(float v) => v * v;
    }
}
