using System;
using System.Numerics;

namespace PawAI.Garden.Scenery
{
    /// <summary>
    /// Nhịp mở hộp quà bé tặng (29/12, Dat: "Hộp quà mở mỗi ngày vẫn hơi lỗi", "Lúc mở nắp"). Bản cũ: nắp là con của hộp nên hộp teo lại thì nắp đang bay bị kéo tụt
    /// ngược xuống đất, cả cảnh hết trong 0,75 giây. Giờ: hộp nhún xuống → nắp bật thẳng lên khỏi cổ hộp, lộn 1 vòng sang bên phải, rơi xuống cỏ, nảy nhẹ rồi nằm ngửa mặt nơ lên;
    /// hộp mở toang cho thấy bên trong 1 lúc, sau cùng hộp và nắp cùng thu nhỏ tại chỗ.
    /// C# thuần: t = giây từ lúc chạm, mét, gốc ở đáy hộp, trục +X sang phải, −Z về phía người chơi.
    /// </summary>
    public static class GiftBoxMotion
    {
        /// <summary>Nắp rời hộp lúc này; bắt đầu thu nhỏ lúc này; xong hẳn.</summary>
        public const float PopAt = 0.12f, ShrinkAt = 2.3f, Seconds = 2.65f;

        /// <summary>Nắp rơi cách tâm hộp bấy nhiêu, nghiêng về phía người chơi 1 chút cho khỏi khuất sau hộp.</summary>
        public static readonly Vector2 Landing = new Vector2(0.62f, -0.14f);

        /// <summary>Nắp lên cao hơn chỗ đậu bấy nhiêu (m), gia tốc rơi (chậm hơn thật cho kịp nhìn).</summary>
        private const float Rise = 0.44f, Gravity = 7f, HopSeconds = 0.26f, Hop = 0.045f;

        /// <summary>Nắp lên thẳng bấy nhiêu giây (thoát cổ hộp cao 4,7 cm) rồi mới dạt ngang và lộn.</summary>
        private const float Straight = 0.05f;

        public struct Pose
        {
            /// <summary>Tâm nắp.</summary>
            public Vector3 At;

            /// <summary>Góc lộn (độ, 0..360) quanh trục nằm ngang vuông góc hướng bay.</summary>
            public float Roll;

            /// <summary>Độ lắc còn lại lúc vừa rơi (độ).</summary>
            public float Rock;
        }

        /// <summary>Hộp co giãn: x = bề ngang, y = bề cao. Nhún xuống rồi bật lên, tắt dần.</summary>
        public static Vector2 Squash(float t)
        {
            float d;
            if (t <= 0f) d = 0f;
            else if (t < PopAt) d = 0.1f * Sin(t / PopAt * 0.5f * (float)Math.PI);
            else d = 0.1f * (float)Math.Cos((t - PopAt) * 24f) * (float)Math.Exp(-(t - PopAt) * 9f);
            return new Vector2(1f + d * 0.45f, 1f - d);
        }

        /// <summary>Cỡ của hộp, nắp, xu: 1, tới cuối thì thu về 0.</summary>
        public static float Shrink(float t)
        {
            float k = Clamp01((t - ShrinkAt) / (Seconds - ShrinkAt));
            return 1f - k * k * (3f - 2f * k);
        }

        /// <summary>Nắp chạm cỏ lần đầu lúc này. rest = tâm nắp lúc đậy, floor = tâm nắp lúc nằm trên cỏ (đều tính từ đáy hộp).</summary>
        public static float LandAt(float rest, float floor) => PopAt + UpSeconds + (float)Math.Sqrt(2f * Math.Max(0f, Peak(rest) - floor) / Gravity);

        private static float UpSeconds => (float)Math.Sqrt(2f * Rise / Gravity);

        private static float Peak(float rest) => rest * Squash(PopAt).Y + Rise;

        /// <summary>Tư thế nắp từ lúc rời hộp (t ≥ PopAt).</summary>
        public static Pose Lid(float t, float rest, float floor)
        {
            float land = LandAt(rest, floor), s = Math.Max(0f, t - PopAt), air = land - PopAt;
            if (t >= land)
            {
                float u = t - land, k = u / HopSeconds;
                return new Pose
                {
                    At = new Vector3(Landing.X, floor + (k < 1f ? Hop * 4f * k * (1f - k) : 0f), Landing.Y), Roll = 360f,
                    Rock = 7f * Sin(u * 22f) * (float)Math.Exp(-u * 7f) * Clamp01(k * 4f) * (k < 1f ? 1f : (float)Math.Exp(-(k - 1f) * 6f)),
                };
            }
            float go = Clamp01((s - Straight) / (air - Straight));
            float y = Peak(rest) - 0.5f * Gravity * (s - UpSeconds) * (s - UpSeconds);
            float spin = go * go * (3f - 2f * go);
            return new Pose { At = new Vector3(Landing.X * go, y, Landing.Y * go), Roll = 360f * spin };
        }

        private static float Sin(float a) => (float)Math.Sin(a);
        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }
}
