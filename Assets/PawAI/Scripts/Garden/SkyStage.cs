using System;
using System.Numerics;

namespace PawAI.Garden
{
    /// <summary>1 khung hình của máy quay lúc xem pháo hoa / thả đèn trời. Góc như Unity: Pitch âm = ngước lên.</summary>
    public readonly struct SkyPose
    {
        public readonly Vector3 Eye;
        public readonly float Yaw, Pitch, Fov;

        public SkyPose(Vector3 eye, float yaw, float pitch, float fov)
        {
            Eye = eye;
            Yaw = yaw;
            Pitch = pitch;
            Fov = fov;
        }
    }

    /// <summary>
    /// Sân khấu ngắm trời (26/12), C# thuần. Góc máy thường của vườn cúi 50 độ nên không bao giờ thấy trời: pháo hoa cũ nổ lọt ra ngoài mép trên
    /// màn hình. Giờ hộp pháo / đèn trời luôn đặt ở vòng lát đá giữa vườn, máy quay hạ xuống sau lưng bé rồi ngước lên phía ao sen: bé ngồi ở dưới,
    /// cả bầu trời ở trên. Chỗ này trống, không có cây che (vị trí cố định, đã soi bằng Tools/GardenShot -show).
    /// </summary>
    public static class SkyStage
    {
        /// <summary>Chỗ đặt hộp pháo / đèn trời (x, z) và hướng nhìn (độ, 0 = nhìn vào sâu trong vườn).</summary>
        public static readonly Vector2 Spot = new Vector2(0.35f, -2.9f);

        public const float Yaw = 38f;

        /// <summary>Máy quay: lùi sau hộp, cao so với đất, ngước lên, ống kính dọc.</summary>
        public const float Back = 5.8f, Height = 1.2f, Pitch = -13.5f, Fov = 56f;

        /// <summary>Pháo nổ cách hộp chừng này mét về phía xa (nổ ngay trên đầu thì máy không ngước tới).</summary>
        public const float BurstAway = 8f;

        /// <summary>Bé ngồi lệch sang phải và gần máy quay hơn hộp pháo.</summary>
        public const float PetSide = 1.05f, PetBack = 1.1f;

        /// <summary>Máy quay lia sang chừng này để hộp và bé cân 2 bên khung hình.</summary>
        private const float Center = 0.55f;

        public static Vector2 Away => Dir(Yaw);

        public static Vector2 Right => Dir(Yaw + 90f);

        /// <summary>Chỗ bé ngồi xem pháo hoa.</summary>
        public static Vector2 PetSpot => Spot + Right * PetSide - Away * PetBack;

        /// <summary>Chỗ bé ngồi xem thả đèn: ngang hàng với đèn, vì máy quay đứng gần hơn.</summary>
        public static Vector2 LanternPetSpot => Spot + Right * 0.98f + Away * 0.15f;

        /// <summary>Màn hình dọc chuẩn 9:16. Máy dài hơn (9:20) thì mở ống kính theo chiều dọc để bề ngang vẫn thấy bằng ấy, pháo không bị cắt 2 bên.</summary>
        public const float BaseAspect = 9f / 16f;

        public static float FitFov(float fov, float aspect)
        {
            if (aspect >= BaseAspect || aspect <= 0f) return fov;
            double half = Math.Tan(fov * Math.PI / 360.0) * BaseAspect / Math.Max(0.38f, aspect);
            return (float)(Math.Atan(half) * 360.0 / Math.PI);
        }

        /// <summary>Góc máy xem pháo hoa. `ground` = độ cao mặt đất dưới chân máy, `aspect` = rộng / cao của màn hình.</summary>
        public static SkyPose Fireworks(float ground, float aspect = BaseAspect)
        {
            Vector2 e = Spot - Away * Back + Right * Center;
            return new SkyPose(new Vector3(e.X, ground + Height, e.Y), Yaw, Pitch, FitFov(Fov, aspect));
        }

        // ------------------------------------------------------------------ đèn trời

        /// <summary>Đèn phồng lên rồi lơ lửng ngang tầm mắt cho đọc điều ước (giây), sau đó mới bay.</summary>
        public const float Inflate = 1.9f, Hover = 2.7f;

        /// <summary>Đèn bay bao lâu thì hóa thành ngôi sao.</summary>
        public const float LanternSeconds = 17f;

        /// <summary>Tâm đèn cách chỗ đặt bao nhiêu (X sang phải, Y lên cao so với đất, Z ra xa) sau `t` giây.</summary>
        public static Vector3 Lantern(float t)
        {
            float rise = Ease((t - 0.4f) / (Inflate + 0.6f)) * 0.55f, y = 0.55f + rise;
            float f = t - Inflate - Hover;
            if (f <= 0f) return new Vector3(0f, y + 0.03f * (float)Math.Sin(t * 2.1f), 0f);
            float up = f < 3f ? 0.14f * f * f : 1.26f + 0.84f * (f - 3f);   // nhấc lên thật khẽ rồi mới bay đều
            float sway = Ease(f / 3f);
            return new Vector3((float)Math.Sin(f * 0.7f) * 0.5f * sway, y + up + 0.03f * (float)Math.Sin(t * 2.1f), Ease(f / 9f) * 5.5f);
        }

        /// <summary>Góc máy thả đèn: đứng gần cho đọc được chữ, đèn bay lên thì lùi ra và ngước theo.</summary>
        public static SkyPose LanternShot(float t, float ground, float aspect = BaseAspect)
        {
            float f = Ease((t - Inflate - Hover - 0.2f) / 4.5f);
            float back = Lerp(3.7f, 5.6f, f), side = Lerp(0.36f, 0.5f, f), fov = Lerp(46f, 54f, f);
            Vector2 e = Spot - Away * back + Right * side;
            float eye = Lerp(0.95f, 1.15f, f);
            Vector3 l = Lantern(t);
            float want = (float)(Math.Atan2(l.Y - eye, back + l.Z) * 180.0 / Math.PI);   // góc nhìn thẳng vào đèn
            float pitch = Lerp(-2f, -Math.Min(27f, want - Lerp(0f, 9f, f)), f);           // đèn ở nửa trên khung, bé vẫn còn ở mép dưới lúc đầu
            return new SkyPose(new Vector3(e.X, ground + eye, e.Y), Yaw, pitch, FitFov(fov, aspect));
        }

        public static float Ease(float u)
        {
            u = u < 0f ? 0f : u > 1f ? 1f : u;
            return u * u * (3f - 2f * u);
        }

        private static float Lerp(float a, float b, float t) => a + (b - a) * t;

        private static Vector2 Dir(float yawDeg)
        {
            float a = yawDeg * (float)Math.PI / 180f;
            return new Vector2((float)Math.Sin(a), (float)Math.Cos(a));
        }
    }
}
