using System;
using System.Numerics;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden
{
    /// <summary>
    /// Bé bơi ra vớt bóng rơi xuống hồ (Dat 12/12, C# thuần): chỗ xuống nước (bãi cát), tầm với của miệng, chỗ nhả bóng trên cỏ
    /// (xa hẳn bờ dốc để bóng không lăn ngược xuống hồ), bước đi / bơi mềm (tăng tốc êm, không vượt quá đích).
    /// View: PondBathView.Fetch.cs. Hồ bơi được ở mọi chỗ (bé nổi theo <see cref="BathPlan.RootHeight"/>).
    /// </summary>
    public static class PondFetchRules
    {
        /// <summary>Tốc độ bơi ra (m/giây), bơi về khi ngậm bóng, đi lên bờ.</summary>
        public const float SwimOut = 0.75f, SwimBack = 0.6f, WalkUp = 0.8f;

        /// <summary>Chỗ đứng xuống nước trên bãi cát / chỗ nhả bóng (m tính từ mép nước, dương = lên bờ).</summary>
        public const float EntryOffset = 0.35f, DropOffset = 1.35f;

        /// <summary>Bơi lâu quá chừng này (bóng trôi mãi, kẹt) thì quay về.</summary>
        public const float GiveUpSeconds = 30f;

        /// <summary>Bóng nổi sâu hơn chừng này (m) mới cần bơi; nông hơn thì bé đứng mép nước khều được.</summary>
        public const float SwimDepth = 0.03f;

        public static Vector2 Entry(PondShape pond) => pond.BeachPoint(EntryOffset);

        public static Vector2 DropPoint(PondShape pond) => pond.BeachPoint(DropOffset);

        /// <summary>Gốc thân bé cách bóng chừng này là miệng chạm bóng (thân cao `body` m).</summary>
        public static float Reach(float body) => 0.14f + 0.3f * Clamp(body, 0.2f, 1.6f);

        /// <summary>Bóng ở `ball` có phải bơi ra vớt không (đang nổi trong hồ, chỗ đủ sâu).</summary>
        public static bool NeedsSwim(GardenTerrain t, Vector2 ball) => t != null && t.WaterDepth(ball) > SwimDepth;

        /// <summary>
        /// 1 bước từ `from` tới `to`: tốc độ tăng êm theo `warm` giây đã đi (0 → đủ tốc trong 0,4 giây) và chậm lại 0,25 m cuối,
        /// không bao giờ vượt quá đích. `arrived` = đã tới (cách ≤ 2 mm).
        /// </summary>
        public static Vector2 Step(Vector2 from, Vector2 to, float speed, float warm, float dt, out bool arrived)
        {
            Vector2 d = to - from;
            float len = d.Length();
            if (!(len > 0.002f))
            {
                arrived = true;
                return to;
            }
            float v = speed * Smooth(0f, 0.4f, warm) * Math.Max(0.25f, Math.Min(1f, len / 0.25f));
            float step = Math.Max(0f, v * dt);
            arrived = step >= len;
            return arrived ? to : from + d / len * step;
        }
    }
}
