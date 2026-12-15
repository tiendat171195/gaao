using System;

namespace PawAI.Battle
{
    /// <summary>
    /// Toán dùng chung của luật đánh kiểu Săn quái (C# thuần): Săn quái (<see cref="HuntSimulation"/>) và đấu 1vs1
    /// (DuelSimulation) dùng cùng công thức sát thương, khoảng cách, hướng nhìn.
    /// </summary>
    public static class HuntMath
    {
        /// <summary>Sát thương 1 đòn: sức × ATK² / (ATK + DEF).</summary>
        public static float Damage(float power, float atk, float def) => power * atk * atk / Math.Max(1f, atk + def);

        public static float Dist(float ax, float ay, float bx, float by)
        {
            float dx = ax - bx, dy = ay - by;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        public static float Clamp(float v, float lo, float hi) => v < lo ? lo : v > hi ? hi : v;

        /// <summary>Quay bé về hướng (dx, dy); hướng quá ngắn thì giữ nguyên.</summary>
        public static void Face(Hunter h, float dx, float dy)
        {
            float d = (float)Math.Sqrt(dx * dx + dy * dy);
            if (d < 1e-4f) return;
            h.FaceX = dx / d;
            h.FaceY = dy / d;
        }

        /// <summary>Dao động sát thương ±8% (cùng dải với Săn quái).</summary>
        public static float Vary(double roll) => 0.92f + (float)roll * 0.16f;
    }
}
