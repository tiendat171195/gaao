using System;
using System.Collections.Generic;

namespace PawAI.Battle
{
    /// <summary>
    /// G96 — đọc 1 nét vẽ là hình nào trong cả bộ chiêu (tối đa 20 hình). So nét với mẫu theo 2 thứ: chỗ từng điểm nằm và HƯỚNG tay đang đi ở đó
    /// (chữ U khác chữ V, hình vuông khác vòng tròn ở chỗ này); bề ngang bề dọc được co giãn vừa phải, nghiêng nhẹ vẫn nhận, vẽ ngược chiều hay
    /// bắt đầu ở góc khác của hình kín cũng nhận. Chỉ so với hình bé ĐÃ HỌC + hình đang chờ trên đầu quái, nên học ít thì gần như không nhầm.
    /// V, ∧, Z, ○, @ vẫn do <see cref="HuntGlyph"/> đọc (nhận nét chém thường rất chắc); lớp này đứng ngoài phân xử với các hình mới.
    /// </summary>
    public static class RuneReader
    {
        public const int N = 48;

        /// <summary>5 hình đời đầu, có cách đọc riêng.</summary>
        public const int Classic = (1 << (int)Shape.V) | (1 << (int)Shape.Caret) | (1 << (int)Shape.Z) | (1 << (int)Shape.Circle) | (1 << (int)Shape.Spiral);

        /// <summary>Lệch tới bấy nhiêu thì vẫn là hình đó (hình đang chờ trên đầu quái thì rộng tay hơn).</summary>
        public const float Loose = 0.16f, LooseWanted = 0.22f;

        /// <summary>Hình đang chờ được bớt bấy nhiêu lệch khi so với hình khác.</summary>
        private const float WantEdge = 0.045f;

        /// <summary>Lệch hướng nặng bằng mấy phần lệch chỗ; hình mà cách đọc riêng cũng nhận ra thì được bớt; điểm nét được khớp với điểm mẫu lệch tới mấy bước.</summary>
        private const float Turn = 0.4f, OldEdge = 0.03f;
        private const int Slack = 5;

        private const int Starts = 16;
        private static readonly Dictionary<Shape, Form> Forms = new Dictionary<Shape, Form>();

        private sealed class Form
        {
            public GPoint[][] Points;
            public GPoint[][] Heads;
            public float W, H;
        }

        /// <summary>
        /// Nét `raw` là hình gì (None = không phải hình). known = các hình bé biết (bit), want = các hình đang chờ; so trong cả hai.
        /// minLength = nét ngắn hơn thì thôi.
        /// </summary>
        public static Shape Read(IReadOnlyList<GPoint> raw, float minLength, int known, int want)
        {
            int pool = known | want, fresh = pool & ~Classic;
            Shape old = (pool & Classic) != 0 || fresh != 0 ? HuntGlyph.Read(raw, minLength, want) : Shape.None;
            if (fresh == 0) return (pool & HuntGlyph.Bit(old)) != 0 ? old : Shape.None;
            if (raw == null || raw.Count < 3 || Length(raw) < minLength) return Shape.None;
            GPoint[] p = HuntGlyph.Clean(raw);
            GPoint[] heads = Heads(p);
            Shape best = Shape.None;
            float bestD = float.MaxValue, second = float.MaxValue;
            for (int i = 1; i < 32; i++)
            {
                if ((pool & (1 << i)) == 0) continue;
                var s = (Shape)i;
                float d = Off(p, heads, s) - ((want & (1 << i)) != 0 ? WantEdge : 0f);
                if (s == old && s != Shape.Circle && s != Shape.Spiral) d -= OldEdge;   // cách đọc riêng cũng nói là hình này (vòng kín nào nó cũng gọi là tròn nên 2 hình tròn không được bớt)
                if (d < bestD)
                {
                    second = bestD;
                    bestD = d;
                    best = s;
                }
                else if (d < second) second = d;
            }
            bool oldOk = old != Shape.None && (pool & HuntGlyph.Bit(old)) != 0;
            if (best == Shape.None) return oldOk ? old : Shape.None;
            if ((Classic & HuntGlyph.Bit(best)) != 0) return oldOk ? old : Shape.None;   // giống hình đời đầu nhất: để cách đọc riêng quyết
            bool waited = (want & HuntGlyph.Bit(best)) != 0;
            if (bestD + (waited ? WantEdge : 0f) <= (waited ? LooseWanted : Loose)) return best;
            // méo quá: nét gãy khúc giống W, M hơn mà đọc thành V thì thà coi là nét chém còn hơn ra nhầm chiêu
            return oldOk && (old == Shape.Circle || old == Shape.Spiral || (want & HuntGlyph.Bit(old)) != 0) ? old : Shape.None;
        }

        /// <summary>Hình giống nhất trong `pool` và lệch bao nhiêu (0 = khít). Trận 1vs1 / Leo tháp dùng.</summary>
        public static Shape Best(IReadOnlyList<GPoint> raw, int pool, out float off)
        {
            off = float.MaxValue;
            Shape best = Shape.None;
            if (raw == null || raw.Count < 3 || Length(raw) <= 1e-6f) return best;
            GPoint[] p = HuntGlyph.Clean(raw);
            GPoint[] heads = Heads(p);
            for (int i = 1; i < 32; i++)
            {
                if ((pool & (1 << i)) == 0) continue;
                float d = Off(p, heads, (Shape)i);
                if (d >= off) continue;
                off = d;
                best = (Shape)i;
            }
            return best;
        }

        /// <summary>Nét đã chia đều lệch khỏi hình `s` bao nhiêu (trung bình lệch chỗ + lệch hướng), lấy bản mẫu khít nhất.</summary>
        private static float Off(GPoint[] p, GPoint[] heads, Shape s)
        {
            Form f = FormOf(s);
            if (_px == null)
            {
                _px = new float[N];
                _py = new float[N];
                _hx = new float[N];
                _hy = new float[N];
                _row = new float[N];
                _next = new float[N];
            }
            float x0 = float.MaxValue, x1 = float.MinValue, y0 = float.MaxValue, y1 = float.MinValue;
            foreach (GPoint q in p)
            {
                x0 = Math.Min(x0, q.X);
                x1 = Math.Max(x1, q.X);
                y0 = Math.Min(y0, q.Y);
                y1 = Math.Max(y1, q.Y);
            }
            float w = Math.Max(1e-5f, x1 - x0), h = Math.Max(1e-5f, y1 - y0);
            float kx = f.W / w, ky = f.H / h, ratio = kx / ky, held = Math.Max(1f / 1.9f, Math.Min(1.9f, ratio));
            float k = (float)Math.Sqrt(kx * ky), root = (float)Math.Sqrt(held);
            kx = k * root;
            ky = k / root;
            float stretch = 0.05f * Math.Abs((float)Math.Log(held)) + 0.3f * Math.Abs((float)Math.Log(ratio / held));
            float cx = (x0 + x1) * 0.5f, cy = (y0 + y1) * 0.5f;
            for (int i = 0; i < N; i++)
            {
                _px[i] = (p[i].X - cx) * kx;
                _py[i] = (p[i].Y - cy) * ky;
                float hx = heads[i].X * kx, hy = heads[i].Y * ky, hl = Math.Max(1e-9f, (float)Math.Sqrt(hx * hx + hy * hy));
                _hx[i] = hx / hl;
                _hy[i] = hy / hl;
            }
            // so nhanh từng cặp điểm để tìm 2 bản mẫu khít nhất, rồi mới so kỹ (cho phép tay đi nhanh chậm khác mẫu)
            int a = -1, b = -1;
            float da = float.MaxValue, db = float.MaxValue;
            for (int v = 0; v < f.Points.Length; v++)
            {
                float sum = 0f;
                for (int i = 0; i < N && sum < db; i++) sum += Cost(f, v, i, i);
                if (sum < da)
                {
                    b = a;
                    db = da;
                    a = v;
                    da = sum;
                }
                else if (sum < db)
                {
                    b = v;
                    db = sum;
                }
            }
            float best = Math.Min(Warp(f, a), b >= 0 ? Warp(f, b) : float.MaxValue) + stretch;
            return best;
        }

        [ThreadStatic] private static float[] _px, _py, _hx, _hy, _row, _next;

        private static float Cost(Form f, int v, int i, int j)
        {
            GPoint t = f.Points[v][j], h = f.Heads[v][j];
            float dx = _px[i] - t.X, dy = _py[i] - t.Y;
            return (float)Math.Sqrt(dx * dx + dy * dy) + Turn * (1f - _hx[i] * h.X - _hy[i] * h.Y);
        }

        /// <summary>So nét với bản mẫu `v`, mỗi điểm được khớp với điểm mẫu lệch trước / sau tới Slack bước (đi lệch đường chéo thì tốn thêm chút).</summary>
        private static float Warp(Form f, int v)
        {
            const float Off = 0.012f;
            for (int j = 0; j < N; j++) _row[j] = float.MaxValue;
            for (int i = 0; i < N; i++)
            {
                for (int j = 0; j < N; j++) _next[j] = float.MaxValue;
                for (int j = Math.Max(0, i - Slack); j <= Math.Min(N - 1, i + Slack); j++)
                {
                    float from = i == 0 && j == 0 ? 0f : float.MaxValue;
                    if (i > 0)
                    {
                        if (_row[j] < float.MaxValue) from = Math.Min(from, _row[j] + Off);
                        if (j > 0 && _row[j - 1] < float.MaxValue) from = Math.Min(from, _row[j - 1]);
                        if (j > 1 && _row[j - 2] < float.MaxValue) from = Math.Min(from, _row[j - 2] + Off);
                    }
                    else if (j > 0) from = j * Off * 2f;
                    if (from < float.MaxValue) _next[j] = from + Cost(f, v, i, j);
                }
                float[] t = _row;
                _row = _next;
                _next = t;
            }
            float best = float.MaxValue;
            for (int j = N - 1 - Slack; j < N; j++)
                if (_row[j] < float.MaxValue) best = Math.Min(best, _row[j] + (N - 1 - j) * Off * 2f);
            return best / N;
        }

        private static Form FormOf(Shape s)
        {
            lock (Forms)
            {
                if (Forms.TryGetValue(s, out Form f)) return f;
                GPoint[] t = Even(ShapeBook.Template(s));
                float x0 = 9f, x1 = -9f, y0 = 9f, y1 = -9f;
                foreach (GPoint q in t)
                {
                    x0 = Math.Min(x0, q.X);
                    x1 = Math.Max(x1, q.X);
                    y0 = Math.Min(y0, q.Y);
                    y1 = Math.Max(y1, q.Y);
                }
                for (int i = 0; i < N; i++) t[i] = new GPoint(t[i].X - (x0 + x1) * 0.5f, t[i].Y - (y0 + y1) * 0.5f);
                var all = new List<GPoint[]>();
                if (s == Shape.Spiral) Spirals(all);
                else Add(all, t, GestureMatcher.Closed(s));
                if (s != Shape.Spiral && Mirrored(s))
                {
                    var m = new GPoint[N];
                    for (int i = 0; i < N; i++) m[i] = new GPoint(-t[i].X, t[i].Y);
                    Add(all, m, GestureMatcher.Closed(s));
                }
                f = new Form { W = x1 - x0, H = y1 - y0, Points = all.ToArray(), Heads = new GPoint[all.Count][] };
                for (int i = 0; i < all.Count; i++)
                {
                    f.Heads[i] = Heads(all[i]);
                    for (int j = 0; j < N; j++)
                    {
                        GPoint q = f.Heads[i][j];
                        float l = Math.Max(1e-6f, (float)Math.Sqrt(q.X * q.X + q.Y * q.Y));
                        f.Heads[i][j] = new GPoint(q.X / l, q.Y / l);
                    }
                }
                Forms[s] = f;
                return f;
            }
        }

        /// <summary>Hình vẽ lật gương vẫn là nó.</summary>
        private static bool Mirrored(Shape s) =>
            s == Shape.Z || s == Shape.Spiral || s == Shape.Fish || s == Shape.Spring || s == Shape.Gem || s == Shape.Hourglass || s == Shape.Infinity;

        /// <summary>Xoắn ốc mỗi người vẽ 1 kiểu: mấy vòng, bắt đầu phía nào, xoay chiều nào cũng được.</summary>
        private static void Spirals(List<GPoint[]> all)
        {
            foreach (double laps in new[] { 1.8, 2.3, 2.9 })
                for (int k = 0; k < 6; k++)
                    for (int d = -1; d <= 1; d += 2)
                    {
                        var p = new List<GPoint>();
                        for (int i = 0; i <= 80; i++)
                        {
                            double t = i / 80.0, a = k * Math.PI / 3.0 + d * laps * 2.0 * Math.PI * t, r = 0.5 - 0.42 * t;
                            p.Add(new GPoint((float)(r * Math.Cos(a)), (float)(r * Math.Sin(a))));
                        }
                        Add(all, Even(p), false);
                    }
        }

        private static void Add(List<GPoint[]> all, GPoint[] t, bool closed)
        {
            for (int k = 0; k < (closed ? Starts : 1); k++)
            {
                var a = new GPoint[N];
                for (int i = 0; i < N; i++) a[i] = closed ? t[(i + k * (N - 1) / Starts) % (N - 1)] : t[i];
                var b = new GPoint[N];
                for (int i = 0; i < N; i++) b[i] = a[N - 1 - i];
                all.Add(a);
                all.Add(b);
            }
        }

        private static GPoint[] Heads(GPoint[] p)
        {
            var h = new GPoint[p.Length];
            for (int i = 0; i < p.Length; i++)
            {
                GPoint a = p[Math.Max(0, i - 1)], b = p[Math.Min(p.Length - 1, i + 1)];
                h[i] = new GPoint(b.X - a.X, b.Y - a.Y);
            }
            return h;
        }

        private static GPoint[] Even(IReadOnlyList<GPoint> p) => HuntGlyph.Resample(p, 0f, Length(p), N - 1);

        private static float Length(IReadOnlyList<GPoint> p)
        {
            float l = 0f;
            for (int i = 1; i < p.Count; i++) l += HuntMath.Dist(p[i - 1].X, p[i - 1].Y, p[i].X, p[i].Y);
            return l;
        }
    }
}
