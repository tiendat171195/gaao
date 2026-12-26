using System;
using System.Collections.Generic;
using System.Numerics;

namespace PawAI.Garden.Scenery
{
    /// <summary>Vật để vải nằm lên: đẩy điểm `p` ra ngoài bề mặt `off` mét nếu đang lún vào.</summary>
    public interface IClothBody
    {
        bool PushOut(ref Vector3 p, float off, out Vector3 n);
    }

    /// <summary>
    /// Hình bé đang nằm nhìn từ trên xuống, để đắp chăn (27/12, Dat: "Đổi luôn cái chăn"): bản đồ độ cao của da (thân, chân, đuôi) trên nền chỗ nằm (cỏ dốc, đệm, ghế).
    /// Cuộn tròn, nằm nghiêng, ngửa bụng hay loaf đều đo được, khác <see cref="BodyShell"/> (chỉ hợp thân dài dọc sống lưng). Đầu là 1 cột tròn: chăn né ra, không trùm mặt.
    /// Tọa độ của bé (X ngang, Y lên, Z trước). C# thuần.
    /// </summary>
    public sealed class LieShell : IClothBody
    {
        private const int N = 72;
        private const float Cell = 0.022f;

        /// <summary>Sườn bản đồ không dốc hơn thế này: chăn dày bắc qua khe hẹp, không chui thẳng xuống nách bé.</summary>
        private const float Slope = 2.6f;

        private readonly float[] _h = new float[N * N], _floor = new float[N * N];
        private float _x0, _z0, _cell = Cell;

        public bool Ready { get; private set; }

        /// <summary>Tâm đầu + bán kính (không tính tai).</summary>
        public Vector3 Head { get; private set; }
        public float HeadRadius { get; private set; }

        /// <summary>Giữa thân (x, z), chỗ cao nhất của thân so với nền, cỡ thân (căn bậc 3 thể tích dưới bản đồ, m): đổi kiểu nằm cũng gần như không đổi.</summary>
        public Vector2 Center { get; private set; }
        public float Tall { get; private set; }
        public float Bulk { get; private set; }

        /// <summary>Hướng từ thân ra đầu (đơn vị, x, z).</summary>
        public Vector2 Ahead { get; private set; } = Vector2.UnitY;

        /// <summary>
        /// Đo từ các điểm da `body` (thân + chân), `tail` (đuôi) và `head` (đầu, bỏ tai). `floor` = độ cao nền tại (x, z) theo tọa độ của bé, null = phẳng 0.
        /// false = quá ít điểm, giữ hình cũ.
        /// </summary>
        public bool Measure(IReadOnlyList<Vector3> body, IReadOnlyList<Vector3> tail, IReadOnlyList<Vector3> head, Func<float, float, float> floor = null)
        {
            if (body == null || body.Count < 24) return false;
            Vector3 lo = body[0], hi = body[0];
            var mean = Vector2.Zero;
            for (int i = 0; i < body.Count; i++)
            {
                lo = Vector3.Min(lo, body[i]);
                hi = Vector3.Max(hi, body[i]);
                mean += new Vector2(body[i].X, body[i].Z);
            }
            mean /= body.Count;
            if (!(hi.X - lo.X + hi.Z - lo.Z > 0.02f)) return false;
            _cell = Math.Max(Cell, (Math.Max(hi.X - lo.X, hi.Z - lo.Z) + 0.7f) / (N - 1));
            _x0 = (lo.X + hi.X - _cell * (N - 1)) * 0.5f;
            _z0 = (lo.Z + hi.Z - _cell * (N - 1)) * 0.5f;
            for (int j = 0; j < N; j++)
            for (int i = 0; i < N; i++) _h[j * N + i] = floor != null ? floor(_x0 + i * _cell, _z0 + j * _cell) : 0f;
            if (floor != null) Spread();   // lưng ghế, mép ghế: vải cũng không bám thẳng đứng
            Array.Copy(_h, _floor, _h.Length);
            Splat(body);
            float volume = 0f, tall = 0f;
            Spread();
            for (int k = 0; k < _h.Length; k++)
            {
                volume += (_h[k] - _floor[k]) * _cell * _cell;
                tall = Math.Max(tall, _h[k] - _floor[k]);
            }
            if (tail != null && tail.Count > 0)
            {
                Splat(tail);
                Spread();
            }
            Center = mean;
            Tall = tall;
            Bulk = (float)Math.Pow(Math.Max(1e-4f, volume), 1.0 / 3.0);
            if (head != null && head.Count >= 12)
            {
                lo = hi = head[0];
                for (int i = 1; i < head.Count; i++)
                {
                    lo = Vector3.Min(lo, head[i]);
                    hi = Vector3.Max(hi, head[i]);
                }
                Vector3 size = hi - lo;
                Head = (lo + hi) * 0.5f;
                HeadRadius = (size.X + size.Y + size.Z) / 6f;
                var d = new Vector2(Head.X, Head.Z) - mean;
                if (d.Length() > 0.03f) Ahead = Vector2.Normalize(d);
            }
            Ready = true;
            return true;
        }

        private void Splat(IReadOnlyList<Vector3> pts)
        {
            for (int n = 0; n < pts.Count; n++)
            {
                float x = (pts[n].X - _x0) / _cell, z = (pts[n].Z - _z0) / _cell;
                int i = (int)Math.Floor(x), j = (int)Math.Floor(z);
                if (i < 0 || j < 0 || i >= N - 1 || j >= N - 1) continue;
                for (int b = 0; b < 2; b++)
                for (int a = 0; a < 2; a++)
                {
                    int k = (j + b) * N + i + a;
                    if (pts[n].Y > _h[k]) _h[k] = pts[n].Y;
                }
            }
        }

        /// <summary>Hạn chế độ dốc: mỗi ô không thấp hơn ô bên cạnh quá 1 bậc (2 lượt quét xuôi, ngược). Lấp luôn kẽ giữa các điểm da.</summary>
        private void Spread()
        {
            float s1 = Slope * _cell, s2 = s1 * 1.41421f;
            for (int j = 0; j < N; j++)
            for (int i = 0; i < N; i++)
            {
                float v = _h[j * N + i];
                if (i > 0) v = Math.Max(v, _h[j * N + i - 1] - s1);
                if (j > 0) v = Math.Max(v, _h[(j - 1) * N + i] - s1);
                if (i > 0 && j > 0) v = Math.Max(v, _h[(j - 1) * N + i - 1] - s2);
                if (i < N - 1 && j > 0) v = Math.Max(v, _h[(j - 1) * N + i + 1] - s2);
                _h[j * N + i] = v;
            }
            for (int j = N - 1; j >= 0; j--)
            for (int i = N - 1; i >= 0; i--)
            {
                float v = _h[j * N + i];
                if (i < N - 1) v = Math.Max(v, _h[j * N + i + 1] - s1);
                if (j < N - 1) v = Math.Max(v, _h[(j + 1) * N + i] - s1);
                if (i < N - 1 && j < N - 1) v = Math.Max(v, _h[(j + 1) * N + i + 1] - s2);
                if (i > 0 && j < N - 1) v = Math.Max(v, _h[(j + 1) * N + i - 1] - s2);
                _h[j * N + i] = v;
            }
        }

        /// <summary>Độ cao mặt bé (hoặc nền) tại (x, z).</summary>
        public float Height(float x, float z) => Sample(_h, x, z);

        public float Floor(float x, float z) => Sample(_floor, x, z);

        private float Sample(float[] m, float x, float z)
        {
            float fx = Math.Max(0f, Math.Min(N - 1.001f, (x - _x0) / _cell)), fz = Math.Max(0f, Math.Min(N - 1.001f, (z - _z0) / _cell));
            int i = (int)fx, j = (int)fz, k = j * N + i;
            fx -= i;
            fz -= j;
            float a = m[k] + (m[k + 1] - m[k]) * fx, b = m[k + N] + (m[k + N + 1] - m[k + N]) * fx;
            return a + (b - a) * fz;
        }

        public bool PushOut(ref Vector3 p, float off, out Vector3 n)
        {
            n = Vector3.UnitY;
            if (!Ready) return false;
            bool hit = false;
            if (HeadRadius > 0f && p.Y < Head.Y + HeadRadius)
            {
                float x = p.X - Head.X, z = p.Z - Head.Z, r = HeadRadius * 0.92f + off, l2 = x * x + z * z;
                if (l2 < r * r)
                {
                    float l = (float)Math.Sqrt(l2);
                    n = l > 1e-4f ? new Vector3(x / l, 0f, z / l) : new Vector3(-Ahead.X, 0f, -Ahead.Y);
                    p += n * (r - l);
                    hit = true;
                }
            }
            float h = Height(p.X, p.Z), e = _cell;
            var up = new Vector3(Height(p.X - e, p.Z) - Height(p.X + e, p.Z), 2f * e, Height(p.X, p.Z - e) - Height(p.X, p.Z + e));
            up = Vector3.Normalize(up);
            float gap = (h - p.Y) * up.Y + off;   // khoảng cách tới mặt nghiêng
            if (gap <= 0f) return hit;
            p += up * gap;
            n = up;
            return true;
        }
    }
}
