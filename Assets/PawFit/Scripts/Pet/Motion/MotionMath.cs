using System;
using System.Numerics;

namespace PawFit.Pet
{
    /// <summary>
    /// Toán nhỏ cho chuyển động thân da liền (Phase 20.4), C# thuần (System.Numerics) nên chạy được ở công cụ xem trước + test.
    /// Quy ước góc giống hệt Unity (trục Y lên, Z trước, X phải): Euler(pitch, yaw, roll) = Unity Quaternion.Euler(x, y, z);
    /// pitch dương = chúi mũi xuống, yaw dương = quay sang phải, roll dương = nghiêng đầu sang trái.
    /// Số của quaternion giống Unity nên đổi sang UnityEngine.Quaternion chỉ cần chép (x, y, z, w).
    /// </summary>
    public static class MotionMath
    {
        public const float Deg = (float)(Math.PI / 180.0);
        public const float Tau = (float)(Math.PI * 2.0);
        public const float Pi = (float)Math.PI;

        /// <summary>Như Unity Quaternion.Euler(pitch, yaw, roll) (độ).</summary>
        public static Quaternion Euler(float pitch, float yaw, float roll) => Quaternion.CreateFromYawPitchRoll(yaw * Deg, pitch * Deg, roll * Deg);

        /// <summary>Xoay quanh trục (độ), như Unity Quaternion.AngleAxis.</summary>
        public static Quaternion Axis(Vector3 axis, float deg)
        {
            float l = axis.Length();
            if (l < 1e-6f || Math.Abs(deg) < 1e-5f) return Quaternion.Identity;
            return Quaternion.CreateFromAxisAngle(axis / l, deg * Deg);
        }

        /// <summary>Xoay ngắn nhất đưa hướng a về hướng b.</summary>
        public static Quaternion FromTo(Vector3 a, Vector3 b)
        {
            float la = a.Length(), lb = b.Length();
            if (la < 1e-7f || lb < 1e-7f) return Quaternion.Identity;
            a /= la;
            b /= lb;
            float d = Vector3.Dot(a, b);
            if (d > 0.999999f) return Quaternion.Identity;
            if (d < -0.999999f)
            {
                Vector3 ax = Vector3.Cross(Vector3.UnitX, a);
                if (ax.LengthSquared() < 1e-6f) ax = Vector3.Cross(Vector3.UnitY, a);
                return Quaternion.CreateFromAxisAngle(Vector3.Normalize(ax), Pi);
            }
            Vector3 c = Vector3.Cross(a, b);
            return Quaternion.Normalize(new Quaternion(c.X, c.Y, c.Z, 1f + d));
        }

        public static Vector3 Rotate(Quaternion q, Vector3 v) => Vector3.Transform(v, q);

        public static Quaternion Inv(Quaternion q) => Quaternion.Conjugate(q);

        public static Quaternion Slerp(Quaternion a, Quaternion b, float t) => t <= 0f ? a : t >= 1f ? b : Quaternion.Slerp(a, b, t);

        public static float Clamp01(float x) => x < 0f ? 0f : x > 1f ? 1f : x;

        public static float Clamp(float x, float a, float b) => x < a ? a : x > b ? b : x;

        public static float Lerp(float a, float b, float t) => a + (b - a) * t;

        /// <summary>0 → 1 mượt (smoothstep).</summary>
        public static float Smooth(float x)
        {
            x = Clamp01(x);
            return x * x * (3f - 2f * x);
        }

        public static float Smooth(float a, float b, float x) => Smooth((x - a) / (b - a));

        /// <summary>Hình chuông 0 → 1 → 0 trên t = 0..1.</summary>
        public static float Bell(float t) => t <= 0f || t >= 1f ? 0f : MathF.Sin(t * Pi);

        /// <summary>Lên trong `inEnd` đầu, giữ, xuống sau `outStart` (t = 0..1).</summary>
        public static float Hold(float t, float inEnd, float outStart) =>
            t <= 0f || t >= 1f ? 0f : t < inEnd ? Smooth(t / inEnd) : t > outStart ? Smooth((1f - t) / (1f - outStart)) : 1f;

        /// <summary>Đi tới mục tiêu không quá `maxDelta`.</summary>
        public static float Toward(float v, float goal, float maxDelta) => v < goal ? Math.Min(goal, v + maxDelta) : Math.Max(goal, v - maxDelta);

        /// <summary>Bám theo mục tiêu kiểu lò xo tắt dần (độc lập fps): mỗi giây còn lại e^-rate phần sai lệch.</summary>
        public static float Damp(float v, float goal, float rate, float dt) => goal + (v - goal) * MathF.Exp(-rate * dt);

        public static Vector3 Damp(Vector3 v, Vector3 goal, float rate, float dt) => goal + (v - goal) * MathF.Exp(-rate * dt);

        /// <summary>Phần lẻ 0..1.</summary>
        public static float Frac(float x) => x - MathF.Floor(x);

        public static bool Finite(Quaternion q) => float.IsFinite(q.X) && float.IsFinite(q.Y) && float.IsFinite(q.Z) && float.IsFinite(q.W);

        public static bool Finite(Vector3 v) => float.IsFinite(v.X) && float.IsFinite(v.Y) && float.IsFinite(v.Z);
    }
}
