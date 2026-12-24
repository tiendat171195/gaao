using System;
using System.Collections.Generic;

namespace PawAI.Battle
{
    /// <summary>1 điểm trên bãi săn (m).</summary>
    public readonly struct PathPoint
    {
        public readonly float X, Y;

        public PathPoint(float x, float y)
        {
            X = x;
            Y = y;
        }
    }

    /// <summary>
    /// G70 "Vẽ đường săn": nét ngón tay đang vẽ trên bãi (C# thuần, View chiếu điểm chạm xuống mặt bãi rồi <see cref="Add"/>).
    /// Điểm cách nhau ≥ <see cref="Gap"/>; dài hết mực thì nét dừng ở đó. Tự biết nét có khoanh thành vòng kín không.
    /// </summary>
    public sealed class HuntStroke
    {
        /// <summary>Khoảng cách tối thiểu giữa 2 điểm (m).</summary>
        public const float Gap = 0.12f;

        private readonly List<PathPoint> _p = new List<PathPoint>(96);

        public int Count => _p.Count;
        public PathPoint this[int i] => _p[i];

        /// <summary>Dài bao nhiêu mét (số mực tốn: HuntPathConfig.InkCost).</summary>
        public float Length { get; private set; }

        /// <summary>Nét đã dừng vì hết mực (ngón tay còn kéo tiếp cũng không dài thêm).</summary>
        public bool Dry { get; private set; }

        /// <summary>
        /// Đang khoanh dở: đã quay quá nửa vòng theo 1 chiều. Lúc này được vẽ nốt cho kín vòng dù mực đã cạn (đứt nét giữa vòng rất ức);
        /// quay quá 2 vòng (hết xoắn ốc) hoặc vẽ ngoằn ngoèo qua lại thì không tính.
        /// </summary>
        public bool Rounding => Math.Abs(_turn) >= HalfTurn && Math.Abs(_turn) <= FullTurn;

        private const float HalfTurn = 2.5f, FullTurn = 14f, TurnStep = 0.35f;
        private float _turn, _ax, _ay, _dx, _dy;
        private bool _dir;

        public void Clear()
        {
            _p.Clear();
            Length = 0f;
            Dry = false;
            _turn = 0f;
            _dir = false;
        }

        /// <summary>Cộng dồn góc quay của nét (bước ≥ TurnStep mét để tay run không tính).</summary>
        private void Turn(float x, float y)
        {
            float ux = x - _ax, uy = y - _ay, d = (float)Math.Sqrt(ux * ux + uy * uy);
            if (d < TurnStep) return;
            ux /= d;
            uy /= d;
            if (_dir) _turn += (float)Math.Atan2(_dx * uy - _dy * ux, _dx * ux + _dy * uy);
            _dir = true;
            _dx = ux;
            _dy = uy;
            _ax = x;
            _ay = y;
        }

        public void CopyFrom(HuntStroke o)
        {
            Clear();
            for (int i = 0; i < o._p.Count; i++) _p.Add(o._p[i]);
            Length = o.Length;
            Dry = o.Dry;
            _turn = o._turn;
            _ax = o._ax;
            _ay = o._ay;
            _dx = o._dx;
            _dy = o._dy;
            _dir = o._dir;
        }

        /// <summary>Thêm điểm ngón tay vừa tới. roundMax = dài tối đa khi đang khoanh dở (<see cref="Rounding"/>). maxLength = mực đang có vẽ được bao xa: dài hơn thì cắt đúng chỗ hết mực. true = nét dài thêm.</summary>
        public bool Add(float x, float y, float maxLength = float.MaxValue, float roundMax = 0f)
        {
            if (Dry) return false;
            if (Rounding) maxLength = Math.Max(maxLength, roundMax);
            if (_p.Count == 0)
            {
                _p.Add(new PathPoint(x, y));
                _ax = x;
                _ay = y;
                return true;
            }
            PathPoint a = _p[_p.Count - 1];
            float d = HuntMath.Dist(a.X, a.Y, x, y);
            if (d < Gap) return false;
            if (Length + d > maxLength)
            {
                Dry = true;
                float k = (maxLength - Length) / d;
                if (k * d < 0.02f) return false;
                x = a.X + (x - a.X) * k;
                y = a.Y + (y - a.Y) * k;
                d *= k;
            }
            int n = Math.Max(1, (int)Math.Ceiling(d / (Gap * 2f)));   // ngón tay lướt nhanh: 2 lần đọc cách xa nhau, chêm điểm cho đều
            for (int i = 1; i <= n; i++) _p.Add(new PathPoint(a.X + (x - a.X) * i / n, a.Y + (y - a.Y) * i / n));
            Length += d;
            Turn(x, y);
            return true;
        }

        private static readonly Shape[] Angular = { Shape.V, Shape.Caret, Shape.Z };

        /// <summary>
        /// G71: nét này là hình gì (theo mắt người chơi nhìn màn hình): ○ khoanh, @ xoắn ốc, V, ∧, Z (Z ngược và chữ N cũng tính).
        /// None = đường bình thường.
        /// </summary>
        public Shape Read(HuntPathConfig c)
        {
            if (_p.Count < 8 || Length < c.ShapeMinLength) return Shape.None;
            if (Math.Abs(_turn) >= c.SpiralTurn) return Shape.Spiral;
            if (FindLoop(c, out _, out _)) return Shape.Circle;
            if (Straight01 >= 0.93f) return Shape.None;
            // máy nhìn xiên nên trên màn hình bề dọc của bãi ngắn lại: đo theo hình người chơi thấy
            var seen = new List<GPoint>(_p.Count);
            foreach (PathPoint p in _p) seen.Add(new GPoint(p.X, p.Y * c.ViewSquash));
            Shape best = GestureMatcher.Best(seen, Angular, out float score);
            for (int turn = 0; turn < 3; turn++)   // chữ Z viết ngược, chữ N xuôi / ngược: vẫn là tia sét
            {
                var other = new List<GPoint>(seen.Count);
                foreach (GPoint p in seen) other.Add(turn == 0 ? new GPoint(-p.X, p.Y) : new GPoint(p.Y, turn == 1 ? p.X : -p.X));
                GestureMatcher.Best(other, new[] { Shape.Z }, out float z);
                if (z <= score) continue;
                score = z;
                best = Shape.Z;
            }
            return score >= c.ShapeScore ? best : Shape.None;
        }

        /// <summary>Mũi nhọn của chữ V / ∧: điểm cách xa đường nối 2 đầu nét nhất.</summary>
        public PathPoint Tip()
        {
            PathPoint a = _p[0], b = _p[_p.Count - 1], tip = b;
            float dx = b.X - a.X, dy = b.Y - a.Y, best = -1f;
            foreach (PathPoint p in _p)
            {
                float d = Math.Abs((p.X - a.X) * dy - (p.Y - a.Y) * dx);
                if (d <= best) continue;
                best = d;
                tip = p;
            }
            return tip;
        }

        /// <summary>Giữa nét (trung bình mọi điểm).</summary>
        public PathPoint Middle()
        {
            float x = 0f, y = 0f;
            foreach (PathPoint p in _p)
            {
                x += p.X;
                y += p.Y;
            }
            int n = Math.Max(1, _p.Count);
            return new PathPoint(x / n, y / n);
        }

        /// <summary>1 = thẳng tắp, 0 = vòng về chỗ cũ.</summary>
        public float Straight01 =>
            _p.Count < 2 || Length < 1e-4f ? 0f : HuntMath.Dist(_p[0].X, _p[0].Y, _p[_p.Count - 1].X, _p[_p.Count - 1].Y) / Length;

        /// <summary>
        /// Nét có khoanh thành vòng không (vẽ lố, đuôi thừa vẫn nhận): 2 điểm i, j gần chạm nhau mà đoạn giữa ôm 1 vùng đủ to, đủ tròn.
        /// Có nhiều cách chọn thì lấy vòng to nhất.
        /// </summary>
        public bool FindLoop(HuntPathConfig c, out int from, out int to)
        {
            from = to = -1;
            int n = _p.Count;
            if (n < 8 || Length < c.LoopMinLength) return false;
            var len = new float[n];
            var cross = new float[n];   // tổng dồn (x_i·y_{i+1} − x_{i+1}·y_i): diện tích đoạn i..j tính ngay, khỏi cộng lại
            for (int i = 1; i < n; i++)
            {
                len[i] = len[i - 1] + HuntMath.Dist(_p[i - 1].X, _p[i - 1].Y, _p[i].X, _p[i].Y);
                cross[i] = cross[i - 1] + _p[i - 1].X * _p[i].Y - _p[i].X * _p[i - 1].Y;
            }
            float best = c.LoopMinArea;
            for (int i = 0; i < n; i++)
                for (int j = n - 1; j > i + 6; j--)
                {
                    float arc = len[j] - len[i];
                    if (arc < c.LoopMinLength * 0.85f) break;
                    float gap = HuntMath.Dist(_p[i].X, _p[i].Y, _p[j].X, _p[j].Y);
                    if (gap > Math.Max(c.LoopClose, arc * c.LoopCloseShare)) continue;
                    float area = Math.Abs(cross[j] - cross[i] + _p[j].X * _p[i].Y - _p[i].X * _p[j].Y) * 0.5f;
                    if (area < best) continue;
                    float round = 4f * (float)Math.PI * area / ((arc + gap) * (arc + gap));   // 1 = tròn đều; vẽ qua vẽ lại thì gần 0
                    if (round < c.LoopRound) continue;
                    best = area;
                    from = i;
                    to = j;
                }
            return from >= 0;
        }
    }

    /// <summary>
    /// Đường bé sẽ chạy cho 1 nét vẽ: từ chỗ bé đứng tới đầu nét rồi đi hết nét; vòng qua đá, không ra khỏi bãi. View dùng chung để vẽ thử
    /// lúc ngón tay còn đang kéo (chỗ bé sắp chém, vòng khoanh ôm con nào).
    /// </summary>
    public sealed class HuntRoute
    {
        private readonly List<PathPoint> _p = new List<PathPoint>(128);
        private readonly List<PathPoint> _poly = new List<PathPoint>();

        public IReadOnlyList<PathPoint> Points => _p;
        public float Length { get; private set; }

        /// <summary>Vuốt nhanh vào chỗ trống = lướt né theo hướng vuốt từ chỗ bé đứng.</summary>
        public bool Flick { get; private set; }

        /// <summary>G71: nét này là hình gì (None = đường thường) + mũi nhọn của V / ∧ + giữa nét.</summary>
        public Shape Shape { get; private set; }
        public PathPoint Tip { get; private set; }
        public PathPoint Middle { get; private set; }

        /// <summary>Nét khoanh kín: tâm + bán kính vòng.</summary>
        public bool Loop { get; private set; }
        public float CenterX { get; private set; }
        public float CenterY { get; private set; }
        public float Radius { get; private set; }

        /// <summary>Vòng khoanh (điểm nối tiếp, khép kín).</summary>
        public IReadOnlyList<PathPoint> Ring => _poly;

        public static HuntRoute Build(HuntStroke s, float fromX, float fromY, HuntArena arena, float bodySize, HuntPathConfig c, bool flick)
        {
            var r = new HuntRoute { Flick = flick };
            var raw = new List<PathPoint>(s.Count + 2) { new PathPoint(fromX, fromY) };
            if (flick && s.Count >= 2)
            {
                float dx = s[s.Count - 1].X - s[0].X, dy = s[s.Count - 1].Y - s[0].Y, d = Math.Max(1e-4f, (float)Math.Sqrt(dx * dx + dy * dy));
                float len = HuntMath.Clamp(s.Length, c.FlickMin, c.FlickMax);
                raw.Add(new PathPoint(fromX + dx / d * len, fromY + dy / d * len));
            }
            else
            {
                for (int i = 0; i < s.Count; i++)   // là phẳng tay run: mỗi điểm lấy trung bình với 2 điểm bên cạnh
                {
                    if (i == 0 || i == s.Count - 1) raw.Add(s[i]);
                    else raw.Add(new PathPoint((s[i - 1].X + s[i].X * 2f + s[i + 1].X) * 0.25f, (s[i - 1].Y + s[i].Y * 2f + s[i + 1].Y) * 0.25f));
                }
                r.Shape = s.Read(c);
                r.Middle = s.Middle();
                r.Tip = r.Shape == Shape.V || r.Shape == Shape.Caret ? s.Tip() : r.Middle;
                if (s.FindLoop(c, out int a, out int b)) r.SetLoop(s, a, b);
            }
            r._p.Add(raw[0]);
            for (int i = 1; i < raw.Count; i++) r.Walk(raw[i], arena, bodySize, 0);
            return r;
        }

        private void SetLoop(HuntStroke s, int a, int b)
        {
            Loop = true;
            float sx = 0f, sy = 0f;
            for (int i = a; i <= b; i++)
            {
                _poly.Add(s[i]);
                sx += s[i].X;
                sy += s[i].Y;
            }
            CenterX = sx / _poly.Count;
            CenterY = sy / _poly.Count;
            float r = 0f;
            foreach (PathPoint p in _poly) r += HuntMath.Dist(p.X, p.Y, CenterX, CenterY);
            Radius = r / _poly.Count;
        }

        /// <summary>Đi tiếp tới q: kéo vào trong bãi, né đá. Đoạn dài thì chia đôi tới khi đủ ngắn (đường xuyên tâm đá tự thành cung vòng qua).</summary>
        private void Walk(PathPoint q, HuntArena arena, float size, int depth)
        {
            float x = q.X, y = q.Y;
            arena.Clamp(ref x, ref y, size);
            PathPoint last = _p[_p.Count - 1];
            float d = HuntMath.Dist(last.X, last.Y, x, y);
            if (d > 0.3f && depth < 7)
            {
                Walk(new PathPoint((last.X + x) * 0.5f, (last.Y + y) * 0.5f), arena, size, depth + 1);
                Walk(q, arena, size, depth + 1);
                return;
            }
            if (d < 0.01f) return;
            _p.Add(new PathPoint(x, y));
            Length += d;
        }

        /// <summary>Điểm (x, y) nằm trong vòng khoanh (con quái to thì chạm mép cũng tính).</summary>
        public bool Inside(float x, float y, float size)
        {
            if (!Loop) return false;
            bool inside = false;
            for (int i = 0, j = _poly.Count - 1; i < _poly.Count; j = i++)
            {
                PathPoint a = _poly[i], b = _poly[j];
                if (a.Y > y != b.Y > y && x < (b.X - a.X) * (y - a.Y) / (b.Y - a.Y) + a.X) inside = !inside;
            }
            return inside || HuntMath.Dist(x, y, CenterX, CenterY) <= Radius * 0.85f + size * 0.5f;
        }
    }
}
