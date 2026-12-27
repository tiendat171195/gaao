using System;
using System.Collections.Generic;

namespace PawAI.Battle
{
    /// <summary>
    /// G74 — đọc hình tay vẽ ở "Vẽ đường săn": V, ∧, Z (Z ngược, N, tia sét), vòng tròn, xoắn ốc, hoặc None = đường thường.
    /// Không so với mẫu nữa (vẽ hẹp, nghiêng, chân dài chân ngắn là trượt) mà đo đúng cái làm nên hình: nét quay mấy vòng, bán kính có thu lại
    /// không, có mấy góc gập, gập về phía nào, 2 chân mở lên hay mở xuống. Đọc theo điểm NGÓN TAY trên màn hình nên bãi nhìn xiên, mép bãi,
    /// hết mực đều không làm méo hình.
    /// `want` = các hình đang chờ trên đầu quái (<see cref="Bit"/>): hình đang chờ thì dễ tính hơn, vì người chơi gần như chắc chắn định vẽ nó.
    /// </summary>
    public static class HuntGlyph
    {
        private const int Fine = 96, Coarse = 48;

        public static int Bit(Shape s) => 1 << (int)s;

        /// <summary>minLength = nét ngắn hơn thì không phải hình (cùng đơn vị với các điểm). Bề ngang, bề dọc phải cùng tỉ lệ, y hướng lên.</summary>
        public static Shape Read(IReadOnlyList<GPoint> raw, float minLength, int want = 0)
        {
            if (raw == null || raw.Count < 3) return Shape.None;
            float length = Length(raw);
            if (length < minLength || length <= 1e-6f) return Shape.None;
            GPoint[] p = Unhook(Smooth(Smooth(Resample(raw, 0f, length, Fine))));
            Shape round = Round(p, want);
            if (round != Shape.None) return round;
            Shape angular = Angular(Resample(p, 0f, Length(p), Coarse), want);
            if (angular != Shape.None) return angular;
            return Closed(p) ? Shape.Circle : Shape.None;
        }

        /// <summary>Nét đã là phẳng, bỏ móc 2 đầu, chia đều <see cref="RuneReader.N"/> điểm.</summary>
        internal static GPoint[] Clean(IReadOnlyList<GPoint> raw)
        {
            GPoint[] p = Unhook(Smooth(Resample(raw, 0f, Length(raw), Fine)));
            return Resample(p, 0f, Length(p), RuneReader.N - 1);
        }

        // ------------------------------------------------------------------ hình tròn: vòng tròn, xoắn ốc

        /// <summary>Nét quay đều 1 chiều gần đủ vòng trở lên. Xoắn ốc = quay từ 2 vòng, hoặc hơn 1 vòng mà bán kính thu / nở rõ.</summary>
        private static Shape Round(GPoint[] p, int want)
        {
            const int Chunk = 3;
            float signed = 0f, all = 0f;
            int n = (p.Length - 1) / Chunk;
            var turn = new float[n];   // góc quay dồn sau mỗi khúc
            for (int i = 1; i < n; i++)
            {
                float t = Turn(p[(i - 1) * Chunk], p[i * Chunk], p[(i + 1) * Chunk]);
                if (Math.Abs(t) > 2f) return Shape.None;   // gập ngược hẳn lại: hình góc, không phải hình tròn
                signed += t;
                all += Math.Abs(t);
                turn[i] = signed;
            }
            float around = Math.Abs(signed);
            if (around < 4.3f || around < 0.72f * all) return Shape.None;
            bool wantSpiral = (want & Bit(Shape.Spiral)) != 0, wantCircle = (want & Bit(Shape.Circle)) != 0;
            float laps = around / (2f * (float)Math.PI), grow = Growth(turn, around);
            float need = wantSpiral == wantCircle ? 1.6f : wantSpiral ? 1.35f : 1.9f;   // bán kính đầu to gấp mấy lần cuối
            if (laps >= (wantCircle && !wantSpiral ? 1.9f : 1.55f)) return Shape.Spiral;
            if (laps >= (wantSpiral && !wantCircle ? 1.1f : 1.3f) && grow >= need) return Shape.Spiral;
            if (around >= 5f || wantCircle) return Shape.Circle;
            float size = Size(p);
            return Dist(p[0], p[p.Length - 1]) <= 0.4f * size ? Shape.Circle : Shape.None;
        }

        /// <summary>Khúc cuối vòng to gấp mấy lần khúc đầu (hoặc ngược lại): quay cùng 1 góc mà đi dài hơn = vòng to hơn.</summary>
        private static float Growth(float[] turn, float around)
        {
            float part = around * 0.38f;
            int n = turn.Length, a = 0, b = n - 1;
            float end = Math.Abs(turn[n - 1]);
            while (a < n - 1 && Math.Abs(turn[a]) < part) a++;
            while (b > 0 && end - Math.Abs(turn[b]) < part) b--;
            float first = Math.Max(1f, a), last = Math.Max(1f, n - 1 - b);
            return Math.Max(first / last, last / first);
        }

        /// <summary>Vòng méo, gấp khúc (khoanh kiểu đa giác): 2 đầu gần chạm nhau, ôm 1 vùng đủ đầy.</summary>
        private static bool Closed(GPoint[] p)
        {
            float length = Length(p), area = 0f;
            for (int i = 0; i < p.Length; i++)
            {
                GPoint a = p[i], b = p[(i + 1) % p.Length];
                area += a.X * b.Y - b.X * a.Y;
            }
            float gap = Dist(p[0], p[p.Length - 1]), around = length + gap;
            return gap <= 0.12f * length && 2f * (float)Math.PI * Math.Abs(area) / (around * around) >= 0.5f;
        }

        // ------------------------------------------------------------------ hình góc: V, ∧, Z

        private static Shape Angular(GPoint[] p, int want)
        {
            float length = Length(p);
            Fit(p, out float[] err, out int[][] corner);
            // tia sét: 2 góc gập (trở lên) ngược chiều nhau
            bool wantZ = (want & Bit(Shape.Z)) != 0, wantV = (want & (Bit(Shape.V) | Bit(Shape.Caret))) != 0;
            for (int k = 3; k <= 4; k++)
            {
                if (k == 4 && err[4] > 0.6f * err[3]) break;
                int[] c = corner[k];
                float least = float.MaxValue, leg = float.MaxValue, net = 0f;
                bool zig = true;
                float was = 0f;
                for (int i = 0; i < k; i++) leg = Math.Min(leg, Dist(p[c[i]], p[c[i + 1]]));
                for (int i = 1; i < k; i++)
                {
                    float t = Turn(p[c[i - 1]], p[c[i]], p[c[i + 1]]);
                    if (i > 1 && t * was >= 0f) zig = false;
                    was = t;
                    net += t;
                    least = Math.Min(least, Math.Abs(t));
                }
                bool only = wantZ && !wantV;
                // không ai chờ chữ Z thì phải ra dáng Z thật (góc nhọn, khúc đầu song song khúc cuối): lượn qua đàn quái cũng gãy khúc như vậy
                if (zig && least >= (only ? 1.1f : wantZ ? 1.1f : 1.35f) && (wantZ || Math.Abs(net) <= 1.1f) && leg >= (wantV && !wantZ ? 0.15f : 0.1f) * length && err[k] <= (only ? 0.045f : 0.035f)) return Shape.Z;
            }
            // V / ∧: đúng 1 góc gập, 2 chân mở lên = V, mở xuống = ∧
            {
                int c = corner[2][1];
                GPoint tip = p[c], a = p[0], b = p[p.Length - 1];
                float la = Dist(tip, a), lb = Dist(tip, b);
                if (Math.Min(la, lb) < 0.24f * Math.Max(la, lb)) return Shape.None;
                float bend = Math.Abs(Turn(a, tip, b));
                if (bend < (wantV ? 1.05f : 1.4f) || err[2] > (wantV ? 0.07f : 0.06f)) return Shape.None;
                float x = (a.X - tip.X) / la + (b.X - tip.X) / lb, y = (a.Y - tip.Y) / la + (b.Y - tip.Y) / lb, l = (float)Math.Sqrt(x * x + y * y);
                if (l < 1e-4f) return Shape.None;
                y /= l;
                bool v = (want & Bit(Shape.V)) != 0, hat = (want & Bit(Shape.Caret)) != 0;
                if (y >= (v && !hat ? 0.2f : 0.5f)) return Shape.V;
                if (y <= (hat && !v ? -0.2f : -0.5f)) return Shape.Caret;
                return Shape.None;
            }
        }

        /// <summary>
        /// Đường gấp khúc 2, 3, 4 khúc khít nét nhất (quy hoạch động trên các điểm): err[k] = lệch trung bình / chiều dài nét, corner[k] = các đỉnh.
        /// </summary>
        private static void Fit(GPoint[] p, out float[] err, out int[][] corner)
        {
            int n = p.Length;
            float length = Length(p);
            var cost = new float[n, n];
            for (int i = 0; i < n; i++)
                for (int j = i + 2; j < n; j++)
                {
                    float dx = p[j].X - p[i].X, dy = p[j].Y - p[i].Y, l2 = dx * dx + dy * dy, sum = 0f;
                    for (int m = i + 1; m < j; m++)
                    {
                        float ex = p[m].X - p[i].X, ey = p[m].Y - p[i].Y;
                        float t = l2 > 1e-12f ? HuntMath.Clamp((ex * dx + ey * dy) / l2, 0f, 1f) : 0f;
                        ex -= t * dx;
                        ey -= t * dy;
                        sum += ex * ex + ey * ey;
                    }
                    cost[i, j] = sum;
                }
            err = new float[5];
            corner = new int[5][];
            var best = new float[n];
            var from = new int[5][];
            for (int j = 0; j < n; j++) best[j] = cost[0, j];
            for (int k = 2; k <= 4; k++)
            {
                var next = new float[n];
                from[k] = new int[n];
                for (int j = 0; j < n; j++)
                {
                    next[j] = float.MaxValue;
                    for (int i = 0; i < j; i++)
                    {
                        float c = best[i] + cost[i, j];
                        if (c >= next[j]) continue;
                        next[j] = c;
                        from[k][j] = i;
                    }
                }
                best = next;
                err[k] = (float)Math.Sqrt(best[n - 1] / n) / length;
                var c2 = new int[k + 1];
                c2[k] = n - 1;
                for (int s = k; s >= 2; s--) c2[s - 1] = from[s][c2[s]];
                corner[k] = c2;
            }
        }

        /// <summary>
        /// Bỏ cái móc nhỏ ở 2 đầu nét (đặt tay xuống / nhấc tay lên bị quẹt): khúc ngắn mà gập GẤP. Vòng tròn, xoắn ốc cong đều nên không bị cắt.
        /// </summary>
        private static GPoint[] Unhook(GPoint[] p)
        {
            const int Near = 3;
            int n = p.Length, max = (int)(n * HookMax), from = 0, to = n - 1;
            float worst = HookTurn;
            for (int j = Near; j <= max; j++)
            {
                float t = Math.Abs(Turn(p[j - Near], p[j], p[j + Near]));
                if (t <= worst) continue;
                worst = t;
                from = j;
            }
            worst = HookTurn;
            for (int j = n - 1 - Near; j >= n - 1 - max; j--)
            {
                float t = Math.Abs(Turn(p[j - Near], p[j], p[j + Near]));
                if (t <= worst) continue;
                worst = t;
                to = j;
            }
            if (from == 0 && to == n - 1) return p;
            var mid = new List<GPoint>(n);
            for (int i = from; i <= to; i++) mid.Add(p[i]);
            return Resample(mid, 0f, Length(mid), Fine);
        }

        private const float HookMax = 0.125f, HookTurn = 0.72f;

        // ------------------------------------------------------------------ đồ nghề

        /// <summary>Góc quay tại b khi đi a → b → c (rad, + = quay trái).</summary>
        private static float Turn(GPoint a, GPoint b, GPoint c)
        {
            float ux = b.X - a.X, uy = b.Y - a.Y, vx = c.X - b.X, vy = c.Y - b.Y;
            return (float)Math.Atan2(ux * vy - uy * vx, ux * vx + uy * vy);
        }

        private static float Dist(GPoint a, GPoint b) => HuntMath.Dist(a.X, a.Y, b.X, b.Y);

        private static float Length(IReadOnlyList<GPoint> p)
        {
            float l = 0f;
            for (int i = 1; i < p.Count; i++) l += Dist(p[i - 1], p[i]);
            return l;
        }

        private static float Size(GPoint[] p)
        {
            float x0 = float.MaxValue, x1 = float.MinValue, y0 = float.MaxValue, y1 = float.MinValue;
            foreach (GPoint q in p)
            {
                x0 = Math.Min(x0, q.X);
                x1 = Math.Max(x1, q.X);
                y0 = Math.Min(y0, q.Y);
                y1 = Math.Max(y1, q.Y);
            }
            return Math.Max(x1 - x0, y1 - y0);
        }

        /// <summary>Chia đoạn from..to (theo chiều dài) thành n khúc bằng nhau.</summary>
        internal static GPoint[] Resample(IReadOnlyList<GPoint> p, float from, float to, int n)
        {
            var o = new GPoint[n + 1];
            float at = 0f;
            int k = 1;
            for (int i = 0; i <= n; i++)
            {
                float want = from + (to - from) * i / n;
                float seg = Dist(p[k - 1], p[k]);
                while (k < p.Count - 1 && at + seg < want)
                {
                    at += seg;
                    k++;
                    seg = Dist(p[k - 1], p[k]);
                }
                float t = seg > 1e-9f ? HuntMath.Clamp((want - at) / seg, 0f, 1f) : 1f;
                o[i] = new GPoint(p[k - 1].X + (p[k].X - p[k - 1].X) * t, p[k - 1].Y + (p[k].Y - p[k - 1].Y) * t);
            }
            return o;
        }

        private static GPoint[] Smooth(GPoint[] p)
        {
            var o = (GPoint[])p.Clone();
            for (int i = 1; i < p.Length - 1; i++) o[i] = new GPoint((p[i - 1].X + 2f * p[i].X + p[i + 1].X) * 0.25f, (p[i - 1].Y + 2f * p[i].Y + p[i + 1].Y) * 0.25f);
            return o;
        }
    }
}
