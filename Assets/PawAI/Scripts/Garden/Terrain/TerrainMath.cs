using System;
using System.Collections.Generic;
using System.Numerics;

namespace PawAI.Garden
{
    /// <summary>
    /// Hàm toán nhỏ cho địa hình + cảnh vật (Phase 21, C# thuần, tất định — cùng đầu vào luôn ra cùng kết quả).
    /// </summary>
    public static class TerrainMath
    {
        public const float Pi = (float)Math.PI;

        public static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
        public static float Clamp(float v, float lo, float hi) => v < lo ? lo : (v > hi ? hi : v);
        public static float Lerp(float a, float b, float t) => a + (b - a) * t;

        /// <summary>smoothstep(e0, e1, x): 0 ở e0, 1 ở e1, mượt ở 2 đầu. e0 &gt; e1 thì đảo chiều (1 ở e1 nhỏ hơn).</summary>
        public static float Smooth(float e0, float e1, float x)
        {
            float t = Clamp01((x - e0) / (e1 - e0));
            return t * t * (3f - 2f * t);
        }

        /// <summary>Góc a (rad) về khoảng (-π, π].</summary>
        public static float WrapAngle(float a)
        {
            while (a > Pi) a -= 2f * Pi;
            while (a <= -Pi) a += 2f * Pi;
            return a;
        }

        private static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / (float)0xFFFFFF;
            }
        }

        /// <summary>Số ngẫu nhiên tất định 0..1 theo 2 số nguyên + hạt giống (rải cây / đá / cỏ).</summary>
        public static float Rand(int a, int b, int seed) => Hash(a, b, seed);

        /// <summary>Nhiễu giá trị 2D, 0..1, mượt bậc 3 giữa các điểm lưới nguyên.</summary>
        public static float Noise(float x, float y, int seed = 0)
        {
            int xi = (int)Math.Floor(x), yi = (int)Math.Floor(y);
            float fx = x - xi, fy = y - yi;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            float a = Hash(xi, yi, seed), b = Hash(xi + 1, yi, seed);
            float c = Hash(xi, yi + 1, seed), d = Hash(xi + 1, yi + 1, seed);
            return Lerp(Lerp(a, b, fx), Lerp(c, d, fx), fy);
        }

        /// <summary>Tổng nhiều tầng nhiễu (0..1): đồi, vân cỏ, vân đá.</summary>
        public static float Fbm(float x, float y, int octaves, int seed = 0)
        {
            float s = 0f, amp = 0.5f, norm = 0f;
            for (int i = 0; i < octaves; i++)
            {
                s += Noise(x, y, seed + i * 17) * amp;
                norm += amp;
                x = x * 2.03f + 13.7f;
                y = y * 2.03f - 7.1f;
                amp *= 0.5f;
            }
            return s / norm;
        }

        /// <summary>Khoảng cách từ p tới đoạn thẳng ab; t = vị trí điểm gần nhất trên đoạn (0 ở a, 1 ở b).</summary>
        public static float SegmentDistance(Vector2 p, Vector2 a, Vector2 b, out float t)
        {
            Vector2 ab = b - a;
            float len2 = ab.LengthSquared();
            t = len2 < 1e-8f ? 0f : Clamp01(Vector2.Dot(p - a, ab) / len2);
            return Vector2.Distance(p, a + ab * t);
        }

        /// <summary>Khoảng cách tới đường gấp khúc; `along` = quãng đường (m) từ điểm đầu tới điểm gần nhất.</summary>
        public static float PolylineDistance(IReadOnlyList<Vector2> pts, Vector2 p, out float along)
        {
            along = 0f;
            if (pts == null || pts.Count == 0) return float.MaxValue;
            if (pts.Count == 1) return Vector2.Distance(p, pts[0]);
            float best = float.MaxValue, acc = 0f;
            for (int i = 0; i + 1 < pts.Count; i++)
            {
                float d = SegmentDistance(p, pts[i], pts[i + 1], out float t);
                float seg = Vector2.Distance(pts[i], pts[i + 1]);
                if (d < best)
                {
                    best = d;
                    along = acc + seg * t;
                }
                acc += seg;
            }
            return best;
        }

        /// <summary>Tổng chiều dài đường gấp khúc.</summary>
        public static float PolylineLength(IReadOnlyList<Vector2> pts)
        {
            float s = 0f;
            for (int i = 0; i + 1 < pts.Count; i++) s += Vector2.Distance(pts[i], pts[i + 1]);
            return s;
        }

        /// <summary>Điểm trên đường gấp khúc ở quãng đường `along` (m) từ điểm đầu (kẹp vào 2 đầu); `dir` = hướng đi tại đó.</summary>
        public static Vector2 PolylinePoint(IReadOnlyList<Vector2> pts, float along, out Vector2 dir)
        {
            dir = Vector2.UnitX;
            if (pts.Count == 0) return Vector2.Zero;
            if (pts.Count == 1) return pts[0];
            float acc = 0f;
            for (int i = 0; i + 1 < pts.Count; i++)
            {
                float seg = Vector2.Distance(pts[i], pts[i + 1]);
                if (seg < 1e-6f) continue;
                dir = (pts[i + 1] - pts[i]) / seg;
                if (along <= acc + seg || i + 2 == pts.Count)
                    return pts[i] + dir * Clamp(along - acc, 0f, seg);
                acc += seg;
            }
            return pts[pts.Count - 1];
        }

        /// <summary>Đường cong Catmull-Rom mịn đi qua mọi điểm điều khiển (mỗi đoạn chia `steps` phần).</summary>
        public static List<Vector2> CatmullRom(IReadOnlyList<Vector2> ctrl, int steps)
        {
            var o = new List<Vector2>();
            if (ctrl == null || ctrl.Count == 0) return o;
            if (ctrl.Count == 1)
            {
                o.Add(ctrl[0]);
                return o;
            }
            for (int i = 0; i + 1 < ctrl.Count; i++)
            {
                Vector2 p0 = ctrl[Math.Max(0, i - 1)], p1 = ctrl[i], p2 = ctrl[i + 1], p3 = ctrl[Math.Min(ctrl.Count - 1, i + 2)];
                for (int s = 0; s < steps; s++)
                {
                    float t = s / (float)steps, t2 = t * t, t3 = t2 * t;
                    o.Add(0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3));
                }
            }
            o.Add(ctrl[ctrl.Count - 1]);
            return o;
        }
    }

    /// <summary>
    /// Đường gấp khúc đã tính sẵn chiều dài từng đoạn + khung bao (23/12). Đo khoảng cách ra đúng số của <see cref="TerrainMath.PolylineDistance"/>
    /// nhưng nhanh hơn nhiều: dựng vườn hỏi hàng trăm nghìn lần, mỗi lần qua mọi lối mòn.
    /// </summary>
    internal sealed class Route
    {
        private readonly Vector2[] _a, _ab;
        private readonly float[] _len2, _len, _from;
        private readonly float _minX = float.MaxValue, _minZ = float.MaxValue, _maxX = float.MinValue, _maxZ = float.MinValue;

        public Route(IReadOnlyList<Vector2> pts)
        {
            int n = Math.Max(0, pts.Count - 1);
            _a = new Vector2[n];
            _ab = new Vector2[n];
            _len2 = new float[n];
            _len = new float[n];
            _from = new float[n];
            float acc = 0f;
            for (int i = 0; i < n; i++)
            {
                _a[i] = pts[i];
                _ab[i] = pts[i + 1] - pts[i];
                _len2[i] = _ab[i].LengthSquared();
                _len[i] = Vector2.Distance(pts[i], pts[i + 1]);
                _from[i] = acc;
                acc += _len[i];
            }
            foreach (Vector2 p in pts)
            {
                _minX = Math.Min(_minX, p.X);
                _maxX = Math.Max(_maxX, p.X);
                _minZ = Math.Min(_minZ, p.Y);
                _maxZ = Math.Max(_maxZ, p.Y);
            }
        }

        /// <summary>p có thể cách đường này dưới `within` mét không (so với khung bao nới rộng).</summary>
        public bool Near(Vector2 p, float within) =>
            p.X >= _minX - within && p.X <= _maxX + within && p.Y >= _minZ - within && p.Y <= _maxZ + within;

        /// <summary>Khoảng cách từ p tới đường; `along` = quãng đường (m) từ điểm đầu tới điểm gần nhất.</summary>
        public float Distance(Vector2 p, out float along)
        {
            float best = float.MaxValue;
            int at = -1;
            float atT = 0f;
            for (int i = 0; i < _a.Length; i++)
            {
                float px = p.X - _a[i].X, py = p.Y - _a[i].Y, bx = _ab[i].X, by = _ab[i].Y;
                float t = _len2[i] < 1e-8f ? 0f : TerrainMath.Clamp01((px * bx + py * by) / _len2[i]);
                float dx = p.X - (_a[i].X + bx * t), dy = p.Y - (_a[i].Y + by * t), d = dx * dx + dy * dy;
                if (d >= best) continue;
                best = d;
                at = i;
                atT = t;
            }
            along = at < 0 ? 0f : _from[at] + _len[at] * atT;
            return at < 0 ? float.MaxValue : (float)Math.Sqrt(best);
        }
    }
}
