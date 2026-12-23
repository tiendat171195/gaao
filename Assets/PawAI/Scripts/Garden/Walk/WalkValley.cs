using System;
using System.Numerics;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden
{
    /// <summary>
    /// Thung lũng trước "Mỏm đá mây" (23/12): phần thưởng cho ai theo bé ra tới mỏm đá — hồ nước dưới đáy, ruộng bậc thang trên sườn đối diện, xóm nhỏ ven hồ.
    /// Toạ độ riêng: u = xa dần theo hướng nhìn từ chỗ ngồi, w = sang phải. Không ai đi tới đó nên chỉ là cảnh nhìn.
    /// </summary>
    public static class WalkValley
    {
        /// <summary>Chỗ ngồi ở mỏm đá (trùng <see cref="NookAct.Cairn"/>, có test giữ) + hướng nhìn.</summary>
        public static readonly Vector2 Seat = new Vector2(-81.6f, 72.6f), Dir = Vector2.Normalize(new Vector2(-4.4f, -1.6f)), Right = new Vector2(Dir.Y, -Dir.X);

        /// <summary>Mặt hồ (m), tâm hồ cách chỗ ngồi `LakeU` m; hồ dài ngang tầm nhìn 2 × LakeW, rộng 2 × LakeD.</summary>
        public const float LakeLevel = 0.5f, LakeU = 37f, LakeW = 21f, LakeD = 9.5f;

        /// <summary>Sườn ruộng bậc thang: từ u = SlopeU0 tới SlopeU1, ngang trong khoảng ± SlopeW.</summary>
        public const float SlopeU0 = 52f, SlopeU1 = 94f, SlopeW = 30f;

        /// <summary>Ô đất xa quanh thung lũng dựng lưới dày (m, bội của lưới đồi xa 8 m).</summary>
        public const float X0 = -176f, X1 = -104f, Z0 = 18f, Z1 = 98f;

        public static Vector2 At(float u, float w) => Seat + Dir * u + Right * w;

        public static Vector2 Of(float x, float z)
        {
            var d = new Vector2(x - Seat.X, z - Seat.Y);
            return new Vector2(Vector2.Dot(d, Dir), Vector2.Dot(d, Right));
        }

        /// <summary>1 = mép nước, nhỏ hơn 1 = trong hồ (bờ lượn theo nhiễu).</summary>
        public static float Lake(float u, float w)
        {
            float a = (u - LakeU - 0.006f * w * w) / LakeD, b = w / LakeW;
            return a * a + b * b + (Fbm(u * 0.11f + 2f, w * 0.11f, 2, 7451) - 0.5f) * 0.9f;
        }

        /// <summary>Như <see cref="Lake(float, float)"/> nhưng nhận toạ độ trong cảnh.</summary>
        public static float LakeAt(float x, float z)
        {
            Vector2 v = Of(x, z);
            return Lake(v.X, v.Y);
        }

        /// <summary>Khoét lòng hồ + đắp sườn đối diện vào độ cao gốc `h`.</summary>
        public static float Shape(float x, float z, float h)
        {
            Vector2 v = Of(x, z);
            if (v.X < 16f || v.X > 190f || Math.Abs(v.Y) > 90f) return h;
            float side = Smooth(56f, 26f, Math.Abs(v.Y));
            // sườn đồi có mấy sống đồi nhô ra lõm vào: bờ ruộng bậc thang uốn theo
            float lobe = 6f * (float)Math.Sin(v.Y * 0.135f + 0.9f) + 2.6f * (float)Math.Sin(v.Y * 0.31f + 2f);
            h += 9f * Smooth(SlopeU0 - 1f, SlopeU1 + 4f, v.X + lobe * Smooth(SlopeU0 - 4f, SlopeU0 + 10f, v.X)) * side * Smooth(180f, 120f, v.X);
            float e = Lake(v.X, v.Y);
            if (e < 3.2f) h = Lerp(h, LakeLevel + (e < 1f ? -1.8f * (float)Math.Pow(1f - e, 0.62) : 0.22f * (e - 1f)), Smooth(3.2f, 1.5f, e));
            return h;
        }
    }
}
