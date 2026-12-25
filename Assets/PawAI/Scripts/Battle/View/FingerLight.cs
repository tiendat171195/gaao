using System.Collections.Generic;
using UnityEngine;

namespace PawAI.Battle.View
{
    /// <summary>
    /// Ánh sáng chạy theo ngón tay (Dat 25/12), chung cho Săn quái, 1vs1 và tháp: 1 dải cọ liền, trơn, đầu to đuôi thon, màu chiêu bọc lõi trắng;
    /// đầu ngón tay có sao sáng, tàn nhỏ rơi lại dọc đường. Nhấc tay thì dải cháy dần từ đuôi lên.
    ///  * Full: giữ trọn nét đang vẽ (1vs1, tháp, lúc lần theo nét sáng). Không Full: chỉ 1 đuôi ngắn (Săn quái: nét chính đã nằm trên mặt đất).
    /// Chỉ hiển thị. Toạ độ: đơn vị giao diện, gốc ở góc dưới trái.
    /// </summary>
    public sealed class FingerLight
    {
        private const int Max = 150, Knots = 140;
        private const float TailSeconds = 0.3f, BurnSeconds = 0.3f, Step = 12f;
        private static readonly Color Ink = new Color(0.14f, 0.06f, 0.03f);

        private struct Knot
        {
            public Vector2 At;
            public float Time;
        }

        private readonly List<Knot> _raw = new List<Knot>(Max);
        private readonly List<Vector2> _p = new List<Vector2>(Knots), _soft = new List<Vector2>(Max);
        private readonly List<float> _w = new List<float>(Knots), _core = new List<float>(Knots), _age = new List<float>(Knots), _along = new List<float>(Knots);
        private readonly List<Color> _c = new List<Color>(Knots), _cc = new List<Color>(Knots);
        private readonly Sparks _sparks = new Sparks(60);
        private Color _color = Color.white, _now = Color.white;
        private bool _down;
        private float _up, _head, _shed;

        public bool Full { get; set; } = true;

        public Color Color { set => _color = RuneGlyph.Vivid(value); }

        public bool Busy => _raw.Count > 0 || _sparks.Any;

        public void Begin(Vector2 at, float now)
        {
            _raw.Clear();
            _down = true;
            _head = 0f;
            _shed = 0f;
            _now = _color;
            _raw.Add(new Knot { At = at, Time = now });
        }

        public void Move(Vector2 at, float now)
        {
            if (!_down || _raw.Count == 0) return;
            Vector2 last = _raw[_raw.Count - 1].At, d = at - last;
            float len = d.magnitude;
            if (len < 5f) return;
            if (_raw.Count >= Max) _raw.RemoveAt(0);
            _raw.Add(new Knot { At = at, Time = now });
            for (_shed += len; _shed > 26f; _shed -= 26f)   // cứ 1 đoạn đường rơi 1 tàn, vẽ nhanh hay chậm cũng đều
                _sparks.Emit(last + d * Random.value, 1, d / len * 60f, 70f, 17f, 0.55f, Color.Lerp(_now, Color.white, 0.5f), Random.value < 0.35f ? LightCanvas.Cell.Star : LightCanvas.Cell.Glow, 9f);
        }

        public void End()
        {
            if (!_down) return;
            _down = false;
            _up = 0f;
        }

        /// <summary>Vẽ trúng: dải sáng nổ thành sao.</summary>
        public void Burst(Color tone)
        {
            for (int i = 0; i < _raw.Count; i += 3) _sparks.Emit(_raw[i].At, 1, Vector2.zero, 240f, 26f, 0.6f, tone, i % 2 == 0 ? LightCanvas.Cell.Star : LightCanvas.Cell.Spark, 6f);
            End();
            _up = Mathf.Max(_up, BurnSeconds * 0.45f);   // nhường chỗ cho ấn mẫu bừng lên
        }

        public void Tick(LightCanvas on, float dt, float now)
        {
            _sparks.Tick(dt);
            _now = Color.Lerp(_now, _color, 1f - Mathf.Exp(-14f * dt));
            float burn = 0f;
            if (_down) _head = Mathf.MoveTowards(_head, 1f, dt * 9f);
            else if (_raw.Count > 0)
            {
                _up += dt;
                burn = Mathf.Clamp01(_up / BurnSeconds);
                _head = 1f - burn;
                if (burn >= 1f) _raw.Clear();
            }
            if (!Full && _down)
                while (_raw.Count > 2 && now - _raw[1].Time > TailSeconds) _raw.RemoveAt(0);
            Smooth();
            if (_p.Count > 1) Ribbon(on, now, burn);
            if (_p.Count > 0 && _head > 0.01f) Head(on, _p[_p.Count - 1], now);
            _sparks.Draw(on, 1f);
        }

        /// <summary>Nối các điểm chạm bằng đường cong trơn (Catmull-Rom), lấy đều mỗi Step; nét dài quá thì bỏ đoạn cũ nhất.</summary>
        private void Smooth()
        {
            _p.Clear();
            _age.Clear();
            int n = _raw.Count;
            if (n == 0) return;
            _soft.Clear();
            foreach (Knot k in _raw) _soft.Add(k.At);
            for (int pass = 0; pass < 2; pass++)   // xoa run tay + góc quá gắt, giữ nguyên 2 đầu
                for (int i = 1; i < n - 1; i++) _soft[i] = (_soft[i - 1] + _soft[i] * 2f + _soft[i + 1]) * 0.25f;
            float total = 0f;
            for (int i = 1; i < n; i++) total += (_soft[i] - _soft[i - 1]).magnitude;
            float step = Mathf.Max(Step, total / (Knots - 4)), next = 0f, run = 0f;
            for (int i = 1; i < n; i++)
            {
                Vector2 a = _soft[Mathf.Max(0, i - 2)], b = _soft[i - 1], c = _soft[i], d = _soft[Mathf.Min(n - 1, i + 1)];
                float len = Mathf.Max(1e-3f, (c - b).magnitude);
                for (; next < run + len; next += step)
                {
                    float t = (next - run) / len, t2 = t * t, t3 = t2 * t;
                    _p.Add(0.5f * (2f * b + (c - a) * t + (2f * a - 5f * b + 4f * c - d) * t2 + (3f * b - a - 3f * c + d) * t3));
                    _age.Add(Mathf.Lerp(_raw[i - 1].Time, _raw[i].Time, t));
                }
                run += len;
            }
            Vector2 tip = _raw[n - 1].At;
            if (_p.Count > 1 && (tip - _p[_p.Count - 1]).sqrMagnitude < 9f) _p[_p.Count - 1] = tip;
            else
            {
                _p.Add(tip);
                _age.Add(_raw[n - 1].Time);
            }
        }

        private void Ribbon(LightCanvas on, float now, float burn)
        {
            int n = _p.Count;
            _w.Clear();
            _core.Clear();
            _c.Clear();
            _cc.Clear();
            _along.Clear();
            Color edge = Color.Lerp(_now, new Color(_now.r * 0.5f, _now.g * 0.32f, _now.b * 0.5f), 0.22f);
            float len = (n - 1) * Step;
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)(n - 1), tail, a;
                if (Full)
                {
                    float back = (n - 1 - i) * Step;   // cách đầu ngón tay bao xa
                    tail = Mathf.Clamp01(t * len / 130f) * Mathf.Lerp(0.62f, 1f, Mathf.Exp(-back / 260f));
                    a = 1f;
                }
                else
                {
                    tail = Mathf.Clamp01(1f - (now - _age[i]) / TailSeconds) * t;
                    a = tail;
                }
                float left = Mathf.Clamp01((t - burn * 1.25f + 0.25f) / 0.25f);   // cháy từ đuôi lên
                a *= burn > 0f ? left * (1f - burn * burn) : 1f;
                float swell = 1f + 0.5f * burn;
                _w.Add(Mathf.Max(1.5f, 44f * tail * swell));
                _core.Add(Mathf.Max(1f, 17f * tail * (1f - 0.5f * burn)));
                _c.Add(new Color(edge.r, edge.g, edge.b, 0.96f * a));
                _cc.Add(new Color(1f, 1f, 1f, a));
                _along.Add(Mathf.Repeat(i * Step / 1400f, 1f));
            }
            for (int i = 1; i < n; i++)
                if (_along[i] < _along[i - 1])   // nét dài hơn dải cọ: đi ngược lại cho khỏi đứt thớ
                    for (int k = i; k < n; k++) _along[k] = 1f - _along[k];
            float glow = Full ? 1f - burn : Mathf.Clamp01(len / 80f) * (1f - burn);
            int from = Mathf.Min(n - 1, Full ? (int)(burn * n) : n / 3);
            on.Halo(_p, from, n - 1, 74f, new Color(Ink.r, Ink.g, Ink.b, 0.12f * glow), 24f);
            on.Halo(_p, from, n - 1, 104f, new Color(_now.r, _now.g, _now.b, 0.17f * glow), 26f);
            on.Stroke(_p, 0, n - 1, _w, _c, true, _along);
            on.Stroke(_p, 0, n - 1, _core, _cc, false);
        }

        private void Head(LightCanvas on, Vector2 at, float now)
        {
            float k = _head, beat = 1f + 0.08f * Mathf.Sin(now * 22f);
            on.Dab(at, 170f * k, new Color(_now.r, _now.g, _now.b, 0.5f * k));
            on.Dab(at, 78f * k * beat, new Color(1f, 1f, 1f, 0.95f * k));
            on.Dab(at, 150f * k * beat, new Color(1f, 1f, 1f, 0.95f * k), LightCanvas.Cell.Star, now * 70f);
            on.Dab(at, 96f * k, Color.Lerp(_now, Color.white, 0.4f), LightCanvas.Cell.Star, 45f - now * 50f);
        }
    }
}
