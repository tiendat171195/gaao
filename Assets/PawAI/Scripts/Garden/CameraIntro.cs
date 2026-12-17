using System;
using System.Numerics;

namespace PawAI.Garden
{
    /// <summary>1 khung hình của cảnh mở đầu: điểm nhìn đi từ giữa vườn tới bé được `FocusK` phần (0..1) + góc camera.</summary>
    public readonly struct IntroPose
    {
        public readonly float FocusK, Yaw, Pitch, Distance;
        public readonly bool Done;

        public IntroPose(float focusK, float yaw, float pitch, float distance, bool done)
        {
            FocusK = focusK;
            Yaw = yaw;
            Pitch = pitch;
            Distance = distance;
            Done = done;
        }
    }

    /// <summary>
    /// Cảnh mở đầu khi vừa mở game (17/12, Dat: "hiện tổng quan khu vườn với layout và bé đúng thực tế, sau đó zoom từ từ về bé để trở lại
    /// góc camera quen thuộc"), C# thuần: camera đứng cao trên giữa vườn (cùng hướng xoay với góc quen, nghiêng nhìn xuống nhiều hơn),
    /// lùi vừa đủ thấy cả vườn trên màn hình đang dùng (dọc / ngang), đứng yên ngắm chút, xoay rất nhẹ, rồi lướt chậm về bé:
    /// khoảng cách co theo cấp số nhân (cảm giác zoom đều), dừng êm đúng góc camera bạn đã chỉnh.
    /// </summary>
    public static class CameraIntro
    {
        /// <summary>Ngắm toàn cảnh (giây) trước khi lướt về bé.</summary>
        public const float HoldSeconds = 1.4f;

        /// <summary>Lướt từ toàn cảnh về bé (giây).</summary>
        public const float GlideSeconds = 5.2f;

        /// <summary>Bạn chạm / kéo giữa chừng: lướt nốt nhanh trong bấy nhiêu giây.</summary>
        public const float HurrySeconds = 0.9f;

        /// <summary>Góc nghiêng lúc toàn cảnh (độ, cao hơn góc quen để thấy rõ bố cục).</summary>
        public const float Pitch = 58f;

        /// <summary>Toàn cảnh lệch xoay bấy nhiêu độ so với góc quen, xoay dần về trong lúc lướt (có chuyển động, không như ảnh tĩnh).</summary>
        public const float DriftDegrees = 8f;

        /// <summary>Giới hạn khoảng cách toàn cảnh (m): gần quá không thấy hết, xa quá vườn bé tí trong sương.</summary>
        public const float MinDistance = 18f, MaxDistance = 62f;

        /// <summary>
        /// Khoảng cách camera (m) để thấy cả vườn [min, max] (x, z) khi nhìn vào giữa vườn ở góc `yawDeg` / `pitchDeg`, ống kính dọc `vfovDeg`,
        /// màn rộng / cao = `aspect`. Màn dọc hẹp: 2 mép trái phải được cắt bớt (giữ `widthShare` bề ngang) cho vườn khỏi bé xíu.
        /// </summary>
        public static float FrameDistance(Vector2 min, Vector2 max, float vfovDeg, float aspect, float yawDeg, float pitchDeg, float widthShare = 0.85f)
        {
            Vector2 c = (min + max) * 0.5f, h = (max - min) * 0.5f;
            float hx = h.X * (aspect < 1f ? widthShare : 1f);
            float tanV = (float)Math.Tan(vfovDeg * 0.5f * Math.PI / 180.0) * 0.94f;   // chừa mép 6%
            float tanH = (float)Math.Tan(vfovDeg * 0.5f * Math.PI / 180.0) * Math.Max(0.2f, aspect) * 0.94f;
            Quaternion rot = Rot(yawDeg, pitchDeg);
            Vector3 right = Vector3.Transform(Vector3.UnitX, rot), up = Vector3.Transform(Vector3.UnitY, rot), fwd = Vector3.Transform(Vector3.UnitZ, rot);
            var corners = new[] { new Vector3(-hx, 0f, -h.Y), new Vector3(hx, 0f, -h.Y), new Vector3(-hx, 0f, h.Y), new Vector3(hx, 0f, h.Y) };
            bool Fits(float d)
            {
                Vector3 cam = -fwd * d;
                foreach (Vector3 p in corners)
                {
                    Vector3 v = p - cam;
                    float z = Vector3.Dot(v, fwd);
                    if (z <= 0.5f) return false;
                    if (Math.Abs(Vector3.Dot(v, right)) > z * tanH || Math.Abs(Vector3.Dot(v, up)) > z * tanV) return false;
                }
                return true;
            }
            float lo = 2f, hi = 400f;
            if (!Fits(hi)) return MaxDistance;
            for (int i = 0; i < 40; i++)
            {
                float mid = (lo + hi) * 0.5f;
                if (Fits(mid)) hi = mid;
                else lo = mid;
            }
            return Math.Max(MinDistance, Math.Min(MaxDistance, hi));
        }

        /// <summary>
        /// Khung hình lúc `t` giây từ đầu cảnh: đứng ngắm `hold` giây (xoay rất chậm), rồi lướt `glide` giây từ (yaw0, pitch0, dist0) về
        /// góc quen (yaw1, pitch1, dist1). Khoảng cách co theo cấp số nhân, các số còn lại theo đường cong êm 2 đầu.
        /// </summary>
        public static IntroPose Pose(float t, float hold, float glide, float yaw0, float pitch0, float dist0, float yaw1, float pitch1, float dist1)
        {
            float u = glide > 1e-4f ? Clamp01((t - hold) / glide) : (t >= hold ? 1f : 0f);
            float e = Ease(u);
            float holdDrift = hold > 1e-4f ? Clamp01(t / hold) * 0.12f : 0f;   // lúc đứng ngắm: xoay chậm 12% quãng
            float yawK = Math.Max(holdDrift * (1f - e), e);
            float yaw = yaw0 + DeltaAngle(yaw0, yaw1) * yawK;
            float pitch = pitch0 + (pitch1 - pitch0) * e;
            float dist = (float)Math.Exp(Math.Log(Math.Max(0.1f, dist0)) + (Math.Log(Math.Max(0.1f, dist1)) - Math.Log(Math.Max(0.1f, dist0))) * e);
            float focusK = Ease(Clamp01(u * 1.15f));   // điểm nhìn tới bé sớm hơn chút: cuối cảnh chỉ còn zoom nhẹ
            return new IntroPose(focusK, Wrap(yaw), pitch, dist, u >= 1f);
        }

        /// <summary>Đường cong êm 2 đầu (smootherstep).</summary>
        public static float Ease(float u)
        {
            u = Clamp01(u);
            return u * u * u * (u * (u * 6f - 15f) + 10f);
        }

        /// <summary>Hướng camera như Unity Quaternion.Euler(pitch, yaw, 0).</summary>
        private static Quaternion Rot(float yawDeg, float pitchDeg) =>
            Quaternion.CreateFromYawPitchRoll(yawDeg * (float)Math.PI / 180f, pitchDeg * (float)Math.PI / 180f, 0f);

        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;

        private static float Wrap(float a)
        {
            a %= 360f;
            return a < 0f ? a + 360f : a;
        }

        private static float DeltaAngle(float a, float b)
        {
            float d = (b - a) % 360f;
            if (d > 180f) d -= 360f;
            if (d < -180f) d += 360f;
            return d;
        }
    }
}
