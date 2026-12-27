using System;
using System.Numerics;

namespace PawAI.Garden.Scenery
{
    /// <summary>
    /// Cầu vồng sau mưa (27/12, Dat: "cầu vồng đang zoom theo xa gần, sửa lại cố định theo vườn"): bản cũ treo cách máy quay 7 m nên to nhỏ, chạy theo màn hình
    /// và vẽ đè lên mọi thứ. Giờ nó đứng 1 chỗ, 1 cỡ trong vườn như cây với hồ: bắc ngang ao sen, chân trái ở bờ cạnh vòm hồng, chân phải phía cây liễu. Lớp này không biết gì về máy quay.
    /// C# thuần: t = 0 chân phải, 0,5 đỉnh, 1 chân trái; k = 0 mép ngoài (đỏ), 1 mép trong (tím).
    /// </summary>
    public static class RainbowArc
    {
        /// <summary>Giữa 2 chân (x, z).</summary>
        public static readonly Vector2 Foot = new Vector2(6.2f, 1.2f);

        /// <summary>Bán kính mép ngoài, bề dày cả dải màu (m).</summary>
        public const float Radius = 2.85f, Band = 0.62f;

        /// <summary>Xoay quanh trục đứng và ngả ra sau (độ): góc máy quen cúi 50 độ, ngả chút thì vành đỡ bị bẹt.</summary>
        public const float Yaw = 0f, Lean = 12f;

        /// <summary>Lưới vẽ: số điểm dọc vòng cung, số vạch màu ngang dải.</summary>
        public const int Along = 49, Across = 9;

        private static readonly Vector3 Side, Up;

        static RainbowArc()
        {
            float y = Yaw * (float)Math.PI / 180f, l = Lean * (float)Math.PI / 180f;
            var back = new Vector3((float)Math.Sin(y), 0f, (float)Math.Cos(y));
            Side = new Vector3((float)Math.Cos(y), 0f, -(float)Math.Sin(y));
            Up = new Vector3(0f, (float)Math.Cos(l), 0f) + back * (float)Math.Sin(l);
        }

        /// <summary>1 điểm trên dải màu, `level` = độ cao 2 chân (mặt hồ).</summary>
        public static Vector3 At(float t, float k, float level)
        {
            float a = (float)Math.PI * t, r = Radius - Band * k;
            return new Vector3(Foot.X, level, Foot.Y) + (Side * (float)Math.Cos(a) + Up * (float)Math.Sin(a)) * r;
        }

        /// <summary>Đỉnh cầu vồng: bé ngước nhìn lên đây.</summary>
        public static Vector3 Top(float level) => At(0.5f, 0.5f, level);

        /// <summary>Độ đậm 0..1: 2 chân tan vào sương, 2 mép dải mờ dần.</summary>
        public static float Strength(float t, float k)
        {
            float leg = Smooth(Math.Min(t, 1f - t) / 0.2f), edge = Smooth(Math.Min(k, 1f - k) / 0.2f);
            return leg * edge;
        }

        /// <summary>Máy quay chui sát dải màu thì chỗ đó mờ đi cho khỏi phủ kín màn hình; từ 3 m trở ra luôn đậm như nhau.</summary>
        public static float Near(float metres) => Smooth((metres - 1.2f) / 1.8f);

        /// <summary>Màu quang phổ ở k (đỏ, cam, vàng, lục, lam, chàm, tím), chuyển liền nhau như cầu vồng thật.</summary>
        public static Vector3 Hue(float k)
        {
            float x = Clamp01((k - 0.12f) / 0.76f) * (Bands.Length - 1);
            int i = Math.Min(Bands.Length - 2, (int)x);
            return Vector3.Lerp(Bands[i], Bands[i + 1], x - i);
        }

        private static readonly Vector3[] Bands =
        {
            new Vector3(1f, 0.25f, 0.25f), new Vector3(1f, 0.58f, 0.2f), new Vector3(1f, 0.92f, 0.3f), new Vector3(0.35f, 0.9f, 0.4f),
            new Vector3(0.3f, 0.62f, 1f), new Vector3(0.38f, 0.36f, 0.95f), new Vector3(0.68f, 0.38f, 0.95f),
        };

        private static float Clamp01(float x) => x < 0f ? 0f : x > 1f ? 1f : x;

        private static float Smooth(float x)
        {
            x = Clamp01(x);
            return x * x * (3f - 2f * x);
        }
    }
}
