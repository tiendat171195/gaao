using System;
using System.Collections.Generic;
using PawAI.Battle;

namespace PawAI.Tests
{
    /// <summary>
    /// Ngón tay giả vẽ như người thật (G74): to nhỏ khác nhau, nghiêng, góc tù, chân dài chân ngắn, móc ở đầu / cuối nét, tay run, vòng hở
    /// hoặc lố, vẽ nhanh thì điểm đọc thưa. Điểm tính bằng điểm ảnh của màn dọc 1080 × 2400 (y hướng lên), đọc 60 lần mỗi giây.
    /// </summary>
    public sealed class HandDrawn
    {
        public const float W = 1080f, H = 2400f;

        /// <summary>Nét KHÔNG phải hình: chém thẳng, chém cong, nối vài con gần thẳng hàng, lượn qua đàn quái đứng lộn xộn.</summary>
        public enum Plain { Slash, Arc, Chain, Crowd }

        private readonly Random _r;

        public HandDrawn(int seed) => _r = new Random(seed);

        /// <summary>Nét vừa vẽ mất bao nhiêu giây.</summary>
        public float Seconds { get; private set; }

        private float U(float a, float b) => a + (b - a) * (float)_r.NextDouble();
        private float N(float s) => s * (float)(Math.Sqrt(-2.0 * Math.Log(1.0 - _r.NextDouble())) * Math.Cos(2.0 * Math.PI * _r.NextDouble()));
        private bool P(float p) => _r.NextDouble() < p;
        private float Size() => (float)Math.Exp(U((float)Math.Log(170f), (float)Math.Log(620f)));

        /// <summary>1 hình vẽ tay. sloppy 0..1 = ẩu tới đâu.</summary>
        public List<GPoint> Draw(Shape s, float sloppy)
        {
            float size = Size(), k = sloppy;
            var c = new List<GPoint>();
            switch (s)
            {
                case Shape.V:
                case Shape.Caret:
                {
                    float open = U(38f, 78f) * 0.5f * (float)Math.PI / 180f, up = s == Shape.V ? 1f : -1f;
                    float l1 = U(1f - 0.5f * k, 1f), l2 = U(1f - 0.5f * k, 1f);
                    c.Add(new GPoint(-(float)Math.Sin(open) * l1, up * (float)Math.Cos(open) * l1));
                    c.Add(new GPoint(0f, 0f));
                    c.Add(new GPoint((float)Math.Sin(open) * l2, up * (float)Math.Cos(open) * l2));
                    break;
                }
                case Shape.Z:
                {
                    float w = U(0.7f, 1.1f), h = U(0.7f, 1.2f), a = U(-0.18f, 0.18f) * k, b = U(-0.18f, 0.18f) * k;
                    c.Add(new GPoint(0f, h + a));
                    c.Add(new GPoint(w * U(1f - 0.35f * k, 1f), h));
                    c.Add(new GPoint(U(0f, 0.25f * k), 0f));
                    c.Add(new GPoint(w * U(1f - 0.35f * k, 1f), b));
                    if (P(0.25f))   // tia sét: chữ N / Z viết ngược
                        for (int i = 0; i < c.Count; i++) c[i] = new GPoint(-c[i].X, c[i].Y);
                    break;
                }
                case Shape.Circle:
                {
                    float turns = U(1f - 0.13f * k, 1f + 0.38f * k), a0 = U(0f, 6.28f), dir = P(0.5f) ? 1f : -1f, flat = U(1f - 0.3f * k, 1f + 0.25f * k), drift = N(0.1f * k), egg = U(0f, 0.12f * k);
                    for (int i = 0; i <= 48; i++)
                    {
                        float t = i / 48f, a = a0 + dir * t * turns * 6.2832f, r = 0.5f * (1f + drift * (t - 0.5f) * 2f + egg * (float)Math.Sin(2f * a));
                        c.Add(new GPoint(r * (float)Math.Cos(a), r * flat * (float)Math.Sin(a)));
                    }
                    break;
                }
                case Shape.Spiral:
                {
                    float turns = U(1.75f, 2.9f), a0 = U(0f, 6.28f), dir = P(0.5f) ? 1f : -1f, r0 = U(0.05f, 0.12f + 0.08f * k), flat = U(1f - 0.25f * k, 1f + 0.2f * k), pow = U(0.8f, 1.2f);
                    bool inward = P(0.5f);
                    for (int i = 0; i <= 90; i++)
                    {
                        float t = i / 90f, g = (float)Math.Pow(inward ? 1f - t : t, pow), a = a0 + dir * t * turns * 6.2832f, r = r0 + (0.5f - r0) * g;
                        c.Add(new GPoint(r * (float)Math.Cos(a), r * flat * (float)Math.Sin(a)));
                    }
                    break;
                }
                default:
                    Freehand(c, s, k);
                    break;
            }
            bool angular = s == Shape.V || s == Shape.Caret || s == Shape.Z || ShapeBook.Template(s).Count <= 8;
            float len = Length(c), speed = U(2.2f, 5.5f);   // khung hình mỗi giây (tay nhanh / chậm)
            Seconds = Math.Max(0.2f, len / speed * U(0.8f, 1.2f));
            return Finger(c, size, N(7f * k), angular ? U(0f, 0.16f * k) * Math.Min(1f, 2.2f / (c.Count - 1)) : 0f, angular ? N(0.05f * k) : 0f, k, Seconds);
        }

        /// <summary>
        /// Hình bất kỳ vẽ theo trí nhớ (G96): đỉnh lệch chỗ, bề ngang bề dọc không đều, xiên, hình kín thì bắt đầu ở đâu đó và khép hụt / lố, có khi vẽ ngược chiều.
        /// </summary>
        private void Freehand(List<GPoint> c, Shape s, float k)
        {
            List<GPoint> t = ShapeBook.Template(s);
            bool corners = t.Count <= 8, back = P(0.35f);
            if (corners) for (int i = 0; i < t.Count; i++) t[i] = new GPoint(t[i].X + N(0.045f * k), t[i].Y + N(0.045f * k));
            if (GestureMatcher.Closed(s))
            {
                int n = t.Count - 1;
                t[n] = t[0];
                int from = corners && P(0.75f) ? 0 : _r.Next(n);
                var o = new List<GPoint>();
                for (int i = 0; i < n; i++) o.Add(t[(from + i) % n]);
                GPoint a = o[n - 1], b = o[0], z = o[1 % n];
                float end = U(-0.35f * k, 0.3f * k);   // âm = hở, dương = lố qua điểm đầu
                float seg = Math.Max(1e-3f, Gap(a, b)), reach = corners ? 0.3f : 0.12f / seg;
                o.Add(end < 0f ? new GPoint(b.X + (a.X - b.X) * -end * Math.Min(1f, reach * 2f), b.Y + (a.Y - b.Y) * -end * Math.Min(1f, reach * 2f)) : b);
                if (end > 0f) o.Add(new GPoint(b.X + (z.X - b.X) * end * 0.6f, b.Y + (z.Y - b.Y) * end * 0.6f));
                t = o;
            }
            if (back) t.Reverse();
            float wide = U(1f - 0.25f * k, 1f + 0.3f * k), slant = N(0.1f * k), w1 = U(0f, 6.28f), w2 = U(0f, 6.28f), warp = corners ? 0f : 0.05f * k;
            foreach (GPoint q in t)
            {
                float x = q.X - 0.5f, y = q.Y - 0.5f;
                float dx = warp * (float)Math.Sin(4f * y + w1), dy = warp * (float)Math.Sin(4f * x + w2);
                c.Add(new GPoint((x + dx + slant * y) * wide, y + dy));
            }
        }

        /// <summary>1 nét thường (không phải hình).</summary>
        public List<GPoint> Draw(Plain p, float sloppy)
        {
            var c = new List<GPoint>();
            float size = Size() * 1.2f, k = sloppy, bend = 0f;
            switch (p)
            {
                case Plain.Slash:
                    c.Add(new GPoint(-0.5f, 0f));
                    c.Add(new GPoint(0.5f, 0f));
                    bend = N(0.05f);
                    break;
                case Plain.Arc:   // cong nhẹ tới 1/4 vòng
                {
                    float sweep = U(35f, 95f) * (float)Math.PI / 180f;
                    for (int i = 0; i <= 24; i++)
                    {
                        float a = (i / 24f - 0.5f) * sweep;
                        c.Add(new GPoint((float)Math.Sin(a) / sweep, (float)Math.Cos(a) / sweep));
                    }
                    break;
                }
                case Plain.Crowd:   // 9 con rải rác: từ chỗ bé nối 3–5 con gần nhau nhất, tránh quay ngoắt lại
                {
                    var m = new List<GPoint>();
                    for (int i = 0; i < 9; i++) m.Add(new GPoint(U(0f, 1f), U(0f, 1f)));
                    c.Add(new GPoint(U(0f, 1f), U(0f, 1f)));
                    int want = 3 + _r.Next(3);
                    for (int i = 0; i < want; i++)
                    {
                        GPoint at = c[c.Count - 1];
                        int best = -1;
                        float bd = 9f;
                        for (int j = 0; j < m.Count; j++)
                        {
                            float d = Gap(at, m[j]);
                            if (c.Count > 1)
                            {
                                GPoint b = c[c.Count - 2];
                                double turn = Math.Atan2((at.X - b.X) * (m[j].Y - at.Y) - (at.Y - b.Y) * (m[j].X - at.X), (at.X - b.X) * (m[j].X - at.X) + (at.Y - b.Y) * (m[j].Y - at.Y));
                                d += 0.35f * (float)Math.Abs(turn);
                            }
                            if (d >= bd) continue;
                            bd = d;
                            best = j;
                        }
                        if (best < 0) break;
                        c.Add(m[best]);
                        m.RemoveAt(best);
                    }
                    break;
                }
                default:   // nối 3–5 con quái: mỗi khúc bẻ dưới 45 độ
                {
                    float x = 0f, y = 0f, a = 0f;
                    int n = 2 + _r.Next(3);
                    c.Add(new GPoint(0f, 0f));
                    for (int i = 0; i < n; i++)
                    {
                        float l = U(0.2f, 0.45f);
                        x += l * (float)Math.Cos(a);
                        y += l * (float)Math.Sin(a);
                        c.Add(new GPoint(x, y));
                        a += U(-45f, 45f) * (float)Math.PI / 180f;
                    }
                    break;
                }
            }
            Seconds = Math.Max(0.3f, Length(c) / U(1.6f, 4f));
            return Finger(c, size, U(0f, 360f), U(0.02f, 0.1f), bend, k, Seconds);
        }

        /// <summary>Vuốt né: gần thẳng, rất nhanh.</summary>
        public List<GPoint> Flick()
        {
            var c = new List<GPoint> { new GPoint(-0.5f, 0f), new GPoint(0.5f, 0f) };
            Seconds = U(0.07f, 0.3f);
            return Finger(c, U(170f, 620f), U(0f, 360f), 0f, N(0.05f), 0.6f, Seconds);
        }

        private static float Length(List<GPoint> c)
        {
            float l = 0f;
            for (int i = 1; i < c.Count; i++) l += Gap(c[i - 1], c[i]);
            return l;
        }

        private static float Gap(GPoint a, GPoint b) => (float)Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));

        /// <summary>Từ các đỉnh → đường tay người: bo góc, chân cong, móc 2 đầu, tay run, chậm lại ở góc; đọc 60 lần / giây.</summary>
        private List<GPoint> Finger(List<GPoint> c, float size, float lean, float round, float bow, float k, float seconds)
        {
            // chia dày, chân cong
            var d = new List<GPoint>();
            float total = Length(c);
            for (int i = 1; i < c.Count; i++)
            {
                float dx = c[i].X - c[i - 1].X, dy = c[i].Y - c[i - 1].Y, l = Gap(c[i - 1], c[i]);
                int n = Math.Max(1, (int)Math.Ceiling(l / total * 160f));
                for (int j = d.Count == 0 ? 0 : 1; j <= n; j++)
                {
                    float t = j / (float)n, b = bow * 4f * t * (1f - t);
                    d.Add(new GPoint(c[i - 1].X + dx * t - dy * b, c[i - 1].Y + dy * t + dx * b));
                }
            }
            int w = (int)(round * d.Count);   // bo góc: trung bình trượt
            if (w > 0)
            {
                var s = new List<GPoint>();
                for (int i = 0; i < d.Count; i++)
                {
                    int h = Math.Min(w, Math.Min(i, d.Count - 1 - i));
                    float x = 0f, y = 0f;
                    for (int j = i - h; j <= i + h; j++)
                    {
                        x += d[j].X;
                        y += d[j].Y;
                    }
                    s.Add(new GPoint(x / (2 * h + 1), y / (2 * h + 1)));
                }
                d = s;
            }
            if (P(0.3f * k)) Hook(d, false, total * U(0.04f, 0.12f));
            if (P(0.3f * k)) Hook(d, true, total * U(0.04f, 0.12f));
            float cos = (float)Math.Cos(lean * Math.PI / 180.0), sin = (float)Math.Sin(lean * Math.PI / 180.0), minX = 9f, maxX = -9f, minY = 9f, maxY = -9f;
            for (int i = 0; i < d.Count; i++)
            {
                d[i] = new GPoint(d[i].X * cos - d[i].Y * sin, d[i].X * sin + d[i].Y * cos);
                minX = Math.Min(minX, d[i].X);
                maxX = Math.Max(maxX, d[i].X);
                minY = Math.Min(minY, d[i].Y);
                maxY = Math.Max(maxY, d[i].Y);
            }
            float scale = size / Math.Max(1e-3f, Math.Max(maxX - minX, maxY - minY)), pw = (maxX - minX) * scale, ph = (maxY - minY) * scale;
            float ox = U(40f, Math.Max(41f, W - pw - 40f)), oy = U(H * 0.24f, H * 0.78f - ph);
            // đọc 60 lần / giây, chậm ở góc; tay run tần số thấp + 1 chút nhiễu
            int count = Math.Max(3, (int)(seconds * 60f)), at = 0;
            var speed = new float[d.Count];
            for (int i = 0; i < d.Count; i++)
            {
                int a = Math.Max(0, i - 4), b = Math.Min(d.Count - 1, i + 4);
                float straight = Gap(d[a], d[b]), arc = 0f;
                for (int j = a + 1; j <= b; j++) arc += Gap(d[j - 1], d[j]);
                speed[i] = 0.35f + 0.65f * (arc > 1e-5f ? straight / arc : 1f);
            }
            var time = new float[d.Count];
            for (int i = 1; i < d.Count; i++) time[i] = time[i - 1] + Gap(d[i - 1], d[i]) / speed[i];
            var o = new List<GPoint>();
            float wx = 0f, wy = 0f, shake = size * 0.012f * k + 0.7f;
            for (int i = 0; i < count; i++)
            {
                float t = time[time.Length - 1] * i / (count - 1);
                while (at < time.Length - 2 && time[at + 1] < t) at++;
                float f = Math.Max(0f, Math.Min(1f, (t - time[at]) / Math.Max(1e-6f, time[at + 1] - time[at])));
                wx = wx * 0.8f + N(shake * 0.6f);
                wy = wy * 0.8f + N(shake * 0.6f);
                o.Add(new GPoint(ox + (d[at].X + (d[at + 1].X - d[at].X) * f - minX) * scale + wx, oy + (d[at].Y + (d[at + 1].Y - d[at].Y) * f - minY) * scale + wy));
            }
            return o;
        }

        /// <summary>Móc nhỏ ở đầu / cuối nét (đặt tay xuống, nhấc tay lên bị quẹt).</summary>
        private void Hook(List<GPoint> d, bool end, float length)
        {
            GPoint a = end ? d[d.Count - 1] : d[0], b = end ? d[d.Count - 4] : d[3];
            double back = Math.Atan2(b.Y - a.Y, b.X - a.X), ang = back + (P(0.5f) ? 1 : -1) * U(40f, 130f) * Math.PI / 180.0;
            int n = 5;
            for (int i = 1; i <= n; i++)
            {
                var p = new GPoint(a.X + (float)Math.Cos(ang) * length * i / n, a.Y + (float)Math.Sin(ang) * length * i / n);
                if (end) d.Add(p);
                else d.Insert(0, p);
            }
        }

        // ------------------------------------------------------------------ chiếu xuống bãi như máy quay của màn săn

        /// <summary>Điểm trên bãi dưới điểm màn hình: đúng máy quay kiểu vẽ đường (ngước 44 độ, cách 24,3 m trên màn dọc, góc mở 48 độ).</summary>
        public static PathPoint Ground(GPoint screen)
        {
            const float Pitch = 44f, Fov = 48f, Far = 19.5f * (0.56f / (W / H));
            double p = Pitch * Math.PI / 180.0, tan = Math.Tan(Fov * 0.5 * Math.PI / 180.0);
            double sx = (screen.X / W * 2.0 - 1.0) * tan * W / H, sy = (screen.Y / H * 2.0 - 1.0) * tan;
            double ey = 0.3 + Math.Sin(p) * Far, ez = 0.9 - Math.Cos(p) * Far;
            // hướng nhìn (0, −sin, cos), hướng lên (0, cos, sin)
            double dy = -Math.Sin(p) + sy * Math.Cos(p), dz = Math.Cos(p) + sy * Math.Sin(p), t = -ey / dy;
            return new PathPoint((float)(sx * t), (float)(ez + dz * t));
        }
    }
}
