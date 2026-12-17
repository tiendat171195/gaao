using System;
using System.Collections.Generic;

namespace PawAI.Battle
{
    /// <summary>
    /// Đường nét của 1 ấn (G60) để vẽ hướng dẫn: lấy đều điểm dọc mẫu <see cref="ShapeBook.Template"/> (khung 0..1, y hướng lên),
    /// điểm ở vị trí t (0..1 theo độ dài nét) cho "sao chổi" chạy dọc nét, hướng nét ở cuối cho mũi tên.
    /// C# thuần, test được.
    /// </summary>
    public static class RunePath
    {
        /// <summary>Mẫu nét đã căn giữa khung 0..1 (giữ tỉ lệ: hình dẹt như ∞ nằm giữa theo chiều dọc).</summary>
        public static List<GPoint> Fitted(Shape s)
        {
            List<GPoint> p = ShapeBook.Template(s);
            if (p.Count == 0) return p;
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue;
            foreach (GPoint q in p)
            {
                minX = Math.Min(minX, q.X);
                minY = Math.Min(minY, q.Y);
                maxX = Math.Max(maxX, q.X);
                maxY = Math.Max(maxY, q.Y);
            }
            float size = Math.Max(1e-4f, Math.Max(maxX - minX, maxY - minY));
            float ox = (size - (maxX - minX)) * 0.5f - minX, oy = (size - (maxY - minY)) * 0.5f - minY;
            for (int i = 0; i < p.Count; i++) p[i] = new GPoint((p[i].X + ox) / size, (p[i].Y + oy) / size);
            return p;
        }

        /// <summary>Tổng độ dài nét.</summary>
        public static float Length(IList<GPoint> p)
        {
            float d = 0f;
            for (int i = 1; i < p.Count; i++) d += Dist(p[i - 1], p[i]);
            return d;
        }

        /// <summary>Điểm ở vị trí t (0 = đầu nét, 1 = cuối nét) theo độ dài.</summary>
        public static GPoint At(IList<GPoint> p, float t)
        {
            if (p == null || p.Count == 0) return new GPoint(0f, 0f);
            if (p.Count == 1 || t <= 0f) return p[0];
            if (t >= 1f) return p[p.Count - 1];
            float want = t * Length(p);
            for (int i = 1; i < p.Count; i++)
            {
                float d = Dist(p[i - 1], p[i]);
                if (want <= d && d > 1e-6f)
                {
                    float k = want / d;
                    return new GPoint(p[i - 1].X + (p[i].X - p[i - 1].X) * k, p[i - 1].Y + (p[i].Y - p[i - 1].Y) * k);
                }
                want -= d;
            }
            return p[p.Count - 1];
        }

        /// <summary>n điểm cách đều dọc nét (n ≥ 2), đầu và cuối trùng đầu / cuối nét.</summary>
        public static GPoint[] Even(IList<GPoint> p, int n)
        {
            n = Math.Max(2, n);
            var r = new GPoint[n];
            for (int i = 0; i < n; i++) r[i] = At(p, i / (float)(n - 1));
            return r;
        }

        /// <summary>Hướng nét ở vị trí t (vector đơn vị, khung y hướng lên) — mũi tên ở cuối nét / đầu sao chổi.</summary>
        public static void Heading(IList<GPoint> p, float t, out float x, out float y)
        {
            const float h = 0.02f;
            GPoint a = At(p, Math.Max(0f, t - h)), b = At(p, Math.Min(1f, t + h));
            float dx = b.X - a.X, dy = b.Y - a.Y, m = (float)Math.Sqrt(dx * dx + dy * dy);
            if (m < 1e-6f)
            {
                x = 1f;
                y = 0f;
                return;
            }
            x = dx / m;
            y = dy / m;
        }

        /// <summary>Góc ngoặt gắt (hơn `degrees`) dọc mẫu: vị trí t của từng góc (để chấm sáng ở góc: người chơi biết chỗ đổi hướng).</summary>
        public static List<float> Corners(IList<GPoint> p, float degrees = 60f)
        {
            var r = new List<float>();
            if (p == null || p.Count < 3) return r;
            float total = Length(p), run = Dist(p[0], p[1]);
            for (int i = 1; i < p.Count - 1; i++)
            {
                float ax = p[i].X - p[i - 1].X, ay = p[i].Y - p[i - 1].Y, bx = p[i + 1].X - p[i].X, by = p[i + 1].Y - p[i].Y;
                float ma = (float)Math.Sqrt(ax * ax + ay * ay), mb = (float)Math.Sqrt(bx * bx + by * by);
                if (ma > 1e-6f && mb > 1e-6f)
                {
                    float cos = (ax * bx + ay * by) / (ma * mb);
                    if (Math.Acos(Math.Max(-1f, Math.Min(1f, cos))) * 180.0 / Math.PI >= degrees) r.Add(total > 0f ? run / total : 0f);
                }
                run += mb;
            }
            return r;
        }

        private static float Dist(GPoint a, GPoint b) => (float)Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y));
    }
}
