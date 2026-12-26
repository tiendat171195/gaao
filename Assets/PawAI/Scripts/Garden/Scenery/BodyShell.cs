using System;
using System.Collections.Generic;
using System.Numerics;

namespace PawAI.Garden.Scenery
{
    /// <summary>
    /// Hình thân bé đơn giản để vải nằm lên (26/12, khăn lau sau tắm): cắt thân thành nhiều lát dọc sống lưng, mỗi lát 1 vòng bán kính theo góc.
    /// Đo từ các điểm da thật đang cử động (tọa độ của bé: X ngang, Y lên, Z về phía đầu), nên bé ngồi, đứng, mập, gầy khăn đều ôm đúng.
    /// Góc 0 = đỉnh lưng, + = sang bên +X. C# thuần.
    /// </summary>
    public sealed class BodyShell
    {
        public const int Slices = 20, Bins = 32;

        /// <summary>Xa tâm lát quá bấy nhiêu lần nửa bề ngang thì không tính (chân duỗi ra xa).</summary>
        private const float Reach = 2.3f;

        private readonly float[] _cx = new float[Slices], _cy = new float[Slices];
        private readonly float[] _r = new float[Slices * Bins];
        private readonly float[] _tmp = new float[Slices * Bins];
        private float _z0, _dz = 0.05f;

        /// <summary>Mông / ngực của phần thân đo được (m, dọc Z).</summary>
        public float MinZ { get; private set; } = -0.35f;
        public float MaxZ { get; private set; } = 0.35f;

        /// <summary>Nửa bề ngang thân ở giữa mình (bỏ đầu, đuôi).</summary>
        public float Half { get; private set; } = 0.1f;

        public bool Ready { get; private set; }

        /// <summary>
        /// Đo lại từ các điểm da của THÂN (không đưa đầu, tai, đuôi vào: đuôi vểnh trên mông sẽ bị tưởng là lưng). `blend` 1 = lấy ngay, nhỏ hơn = ngả dần
        /// về số mới (đo vài lần mỗi giây mà khăn không giật). false = quá ít điểm, giữ hình cũ.
        /// </summary>
        public bool Measure(IReadOnlyList<Vector3> pts, float blend = 1f)
        {
            if (pts == null || pts.Count < 24) return false;
            if (!Ready) blend = 1f;
            float lo = float.MaxValue, hi = float.MinValue;
            for (int i = 0; i < pts.Count; i++)
            {
                lo = Math.Min(lo, pts[i].Z);
                hi = Math.Max(hi, pts[i].Z);
            }
            if (!(hi - lo > 0.02f)) return false;
            MinZ += (lo - MinZ) * blend;
            MaxZ += (hi - MaxZ) * blend;
            _z0 = MinZ;
            _dz = (MaxZ - MinZ) / (Slices - 1);

            // mỗi lát: mép trái, mép phải, đỉnh lưng
            float[] left = new float[Slices], right = new float[Slices], top = new float[Slices];
            for (int s = 0; s < Slices; s++) (left[s], right[s], top[s]) = (float.MaxValue, float.MinValue, float.MinValue);
            for (int i = 0; i < pts.Count; i++)
            {
                float f = (pts[i].Z - _z0) / _dz;
                for (int s = Math.Max(0, (int)Math.Floor(f)); s <= Math.Min(Slices - 1, (int)Math.Floor(f) + 1); s++)
                {
                    left[s] = Math.Min(left[s], pts[i].X);
                    right[s] = Math.Max(right[s], pts[i].X);
                    top[s] = Math.Max(top[s], pts[i].Y);
                }
            }
            Fill(top);
            var half = new List<float>();
            for (int s = 0; s < Slices; s++)
            {
                if (right[s] < left[s]) (left[s], right[s]) = s > 0 ? (left[s - 1], right[s - 1]) : (-Half, Half);
                if (s >= Slices / 5 && s < Slices * 4 / 5) half.Add((right[s] - left[s]) * 0.5f);
            }
            half.Sort();
            Half += (Math.Max(0.02f, half[half.Count / 2]) - Half) * blend;
            for (int s = 0; s < Slices; s++)
            {
                int a = Math.Max(0, s - 1), b = Math.Min(Slices - 1, s + 1);
                float cx = (left[a] + right[a] + 2f * (left[s] + right[s]) + left[b] + right[b]) * 0.125f;
                float cy = (top[a] + 2f * top[s] + top[b]) * 0.25f - Half * 0.95f;   // tâm lát = dưới đỉnh lưng khoảng 1 nửa bề ngang
                _cx[s] = Ready ? _cx[s] + (cx - _cx[s]) * blend : cx;
                _cy[s] = Ready ? _cy[s] + (cy - _cy[s]) * blend : cy;
            }

            Array.Clear(_tmp, 0, _tmp.Length);
            float cap = Half * Reach;
            for (int i = 0; i < pts.Count; i++)
            {
                float f = (pts[i].Z - _z0) / _dz;
                int s0 = (int)Math.Round(f);
                for (int s = Math.Max(0, s0 - 1); s <= Math.Min(Slices - 1, s0 + 1); s++)
                {
                    if (Math.Abs(f - s) > 0.8f) continue;
                    float x = pts[i].X - _cx[s], y = pts[i].Y - _cy[s], r = (float)Math.Sqrt(x * x + y * y);
                    if (r > cap) continue;
                    int k = s * Bins + BinOf(x, y);
                    _tmp[k] = Math.Max(_tmp[k], r);
                }
            }
            var ring = new float[Bins];
            for (int s = 0; s < Slices; s++)
            {
                Array.Copy(_tmp, s * Bins, ring, 0, Bins);
                FillRing(ring);
                for (int b = 0; b < Bins; b++)   // mịn 1 chút, không thấp hơn chỗ gồ
                {
                    float m = (ring[(b + Bins - 1) % Bins] + ring[(b + 1) % Bins]) * 0.25f + ring[b] * 0.5f;
                    float v = Math.Max(m, ring[b] * 0.985f);
                    int k = s * Bins + b;
                    _r[k] = Ready ? _r[k] + (v - _r[k]) * blend : v;
                }
            }
            Ready = true;
            return true;
        }

        /// <summary>Đầu bé (tâm + bán kính, không tính tai): khăn không chui vào đầu. Bán kính 0 = chưa đo.</summary>
        public Vector3 Head { get; private set; }
        public float HeadRadius { get; private set; }

        /// <summary>Phần lưng trống từ mông tới gáy (m).</summary>
        public float Back => Math.Max(0.1f, (HeadRadius > 0f ? Math.Min(MaxZ, Head.Z - HeadRadius * 0.75f) : MaxZ - 0.25f * (MaxZ - MinZ)) - MinZ);

        /// <summary>Đo đầu từ các điểm da đầu (bỏ tai).</summary>
        public void MeasureHead(IReadOnlyList<Vector3> pts, float blend = 1f)
        {
            if (pts == null || pts.Count < 12) return;
            Vector3 lo = pts[0], hi = pts[0];
            for (int i = 1; i < pts.Count; i++)
            {
                lo = Vector3.Min(lo, pts[i]);
                hi = Vector3.Max(hi, pts[i]);
            }
            Vector3 size = hi - lo;
            if (HeadRadius <= 0f) blend = 1f;
            Head += ((lo + hi) * 0.5f - Head) * blend;
            HeadRadius += ((size.X + size.Y + size.Z) / 6f - HeadRadius) * blend;
        }

        /// <summary>Thân tròn đều (chưa đo được hình thật).</summary>
        public void Round(float half, float backY, float minZ, float maxZ)
        {
            MinZ = minZ;
            MaxZ = maxZ;
            Half = half;
            _z0 = minZ;
            _dz = (maxZ - minZ) / (Slices - 1);
            for (int s = 0; s < Slices; s++) (_cx[s], _cy[s]) = (0f, backY - half);
            for (int k = 0; k < _r.Length; k++) _r[k] = half;
            Ready = true;
        }

        private static int BinOf(float x, float y)
        {
            double a = Math.Atan2(x, y) / (2.0 * Math.PI) * Bins;
            int b = (int)Math.Round(a);
            return ((b % Bins) + Bins) % Bins;
        }

        private static void Fill(float[] a)
        {
            for (int pass = 0; pass < a.Length; pass++)
            {
                bool gap = false;
                for (int i = 0; i < a.Length; i++)
                {
                    if (a[i] > float.MinValue) continue;
                    if (i > 0 && a[i - 1] > float.MinValue) a[i] = a[i - 1];
                    else if (i + 1 < a.Length && a[i + 1] > float.MinValue) a[i] = a[i + 1];
                    else gap = true;
                }
                if (!gap) return;
            }
            for (int i = 0; i < a.Length; i++)
                if (!(a[i] > float.MinValue)) a[i] = 0.3f;
        }

        /// <summary>Góc không có điểm da nào: nối thẳng giữa 2 góc có điểm.</summary>
        private void FillRing(float[] a)
        {
            int first = -1;
            for (int i = 0; i < Bins; i++)
                if (a[i] > 0f) { first = i; break; }
            if (first < 0)
            {
                for (int i = 0; i < Bins; i++) a[i] = Half;
                return;
            }
            int from = first;
            for (int n = 1; n <= Bins; n++)
            {
                int i = (first + n) % Bins;
                if (a[i] <= 0f) continue;
                int gap = (i - from + Bins) % Bins;
                if (gap == 0) gap = Bins;
                for (int j = 1; j < gap; j++) a[(from + j) % Bins] = a[from] + (a[i] - a[from]) * j / gap;
                from = i;
            }
        }

        // ---- vật phủ trên lưng (chăn lúc bé ốm nằm ngủ) ----
        private bool _covered;
        private Vector3 _coverAt, _coverHalf;

        /// <summary>Có chăn đắp trên lưng (khối `center`, nửa cạnh `half`, tọa độ của bé): khăn nằm trên mặt chăn, không chui vào chăn.</summary>
        public void Cover(Vector3 center, Vector3 half) => (_covered, _coverAt, _coverHalf) = (true, center, half);

        public void Uncover() => _covered = false;

        /// <summary>Từ tâm lát đi theo góc `angle` thì ra khỏi chăn ở xa bao nhiêu (0 = không gặp chăn).</summary>
        private float CoverRadius(float z, float angle)
        {
            if (!_covered || Math.Abs(z - _coverAt.Z) > _coverHalf.Z) return 0f;
            float dx = (float)Math.Sin(angle), dy = (float)Math.Cos(angle), ox = CenterX(z) - _coverAt.X, oy = CenterY(z) - _coverAt.Y;
            float near = 0f, far = float.MaxValue;
            if (!Span(ox, dx, _coverHalf.X, ref near, ref far) || !Span(oy, dy, _coverHalf.Y, ref near, ref far)) return 0f;
            return far;
        }

        private static bool Span(float o, float d, float half, ref float near, ref float far)
        {
            if (Math.Abs(d) < 1e-6f) return Math.Abs(o) <= half;
            float a = (-half - o) / d, b = (half - o) / d;
            near = Math.Max(near, Math.Min(a, b));
            far = Math.Min(far, Math.Max(a, b));
            return near <= far;
        }

        private void Slice(float z, out int s, out float f)
        {
            float t = Math.Max(0f, Math.Min(Slices - 1.001f, (z - _z0) / _dz));
            s = (int)t;
            f = t - s;
        }

        public float CenterX(float z)
        {
            Slice(z, out int s, out float f);
            return _cx[s] + (_cx[s + 1] - _cx[s]) * f;
        }

        public float CenterY(float z)
        {
            Slice(z, out int s, out float f);
            return _cy[s] + (_cy[s + 1] - _cy[s]) * f;
        }

        /// <summary>Bán kính da tại lát z, góc `angle` (rad, 0 = đỉnh lưng).</summary>
        public float Radius(float z, float angle)
        {
            Slice(z, out int s, out float f);
            float a = angle / (2f * (float)Math.PI) * Bins;
            a -= (float)Math.Floor(a / Bins) * Bins;
            int b = (int)a % Bins, c = (b + 1) % Bins;
            float g = a - (float)Math.Floor(a);
            float r0 = _r[s * Bins + b] + (_r[s * Bins + c] - _r[s * Bins + b]) * g;
            float r1 = _r[(s + 1) * Bins + b] + (_r[(s + 1) * Bins + c] - _r[(s + 1) * Bins + b]) * g;
            float skin = r0 + (r1 - r0) * f;
            return _covered ? Math.Max(skin, CoverRadius(z, angle)) : skin;
        }

        /// <summary>Điểm cách mặt da `off` mét tại lát z, góc `angle`.</summary>
        public Vector3 Point(float z, float angle, float off = 0f)
        {
            float r = Radius(z, angle) + off;
            return new Vector3(CenterX(z) + r * (float)Math.Sin(angle), CenterY(z) + r * (float)Math.Cos(angle), z);
        }

        /// <summary>Hướng thẳng ra khỏi da.</summary>
        public Vector3 Normal(float z, float angle)
        {
            const float e = 0.12f;
            float h = _dz * 0.75f;
            Vector3 u = Point(z, angle + e) - Point(z, angle - e), v = Point(z + h, angle) - Point(z - h, angle);
            Vector3 n = Vector3.Cross(v, u);
            var radial = new Vector3((float)Math.Sin(angle), (float)Math.Cos(angle), 0f);
            if (n.LengthSquared() < 1e-12f) return radial;
            n = Vector3.Normalize(n);
            return Vector3.Dot(n, radial) < 0.2f ? radial : n;
        }

        /// <summary>Đẩy điểm `p` ra ngoài da `off` mét nếu đang lún vào. true = có chạm; `n` = hướng ra khỏi da.</summary>
        public bool PushOut(ref Vector3 p, float off, out Vector3 n)
        {
            n = Vector3.UnitY;
            bool head = false;
            if (HeadRadius > 0f)
            {
                Vector3 h = p - Head;
                float r1 = HeadRadius * 0.97f + off, l2 = h.LengthSquared();
                if (l2 < r1 * r1 && l2 > 1e-10f)
                {
                    n = h / (float)Math.Sqrt(l2);
                    p = Head + n * r1;
                    head = true;
                }
            }
            if (!Ready || p.Z < MinZ || p.Z > MaxZ) return head;
            float x = p.X - CenterX(p.Z), y = p.Y - CenterY(p.Z), d2 = x * x + y * y;
            float lim = Half * (Reach + 0.05f) + off;
            if (_covered) lim = Math.Max(lim, _coverHalf.X + _coverHalf.Y + Math.Abs(CenterY(p.Z) - _coverAt.Y) + off);
            if (d2 > lim * lim) return head;
            float angle = (float)Math.Atan2(x, y), d = (float)Math.Sqrt(d2), r = Radius(p.Z, angle) + off;
            if (d >= r) return head;
            n = Normal(p.Z, angle);
            var radial = new Vector3((float)Math.Sin(angle), (float)Math.Cos(angle), 0f);
            p += n * ((r - d) * Vector3.Dot(n, radial));
            return true;
        }
    }
}
