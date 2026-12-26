using System;
using PawAI.Pet;

namespace PawAI.Garden
{
    /// <summary>
    /// Cất bước và dừng bước trong vườn (26/12, Dat: "di chuyển còn hơi cứng"): trước đây bé từ đứng yên lên hết tốc độ trong chưa tới 0,1 giây rồi tới nơi
    /// phanh cũng gấp như vậy, thân giật tới giật lui. Giờ từ Child trở lên đi nhanh dần rồi thả chậm trước khi tới nơi. Baby giữ nguyên như cũ.
    /// C# thuần.
    /// </summary>
    public static class GardenPace
    {
        /// <summary>Nhanh dần / chậm dần tối đa (m/giây²), tốc độ còn lại lúc chạm đích (m/giây).</summary>
        public const float Gain = 2.4f, Ease = 5f, Brake = 1.5f, Arrive = 0.3f;

        /// <summary>`now` tốc độ khung trước, `want` tốc độ muốn đi, `left` còn bao xa tới đích (≤ 0 = đích chỉ là điểm đi ngang qua: khỏi hãm).</summary>
        public static float Step(float now, float want, float left, EvolutionStage stage, float dt)
        {
            if (stage == EvolutionStage.Baby || !(dt > 0f)) return want;
            float goal = left > 0f ? Math.Min(want, Arrive + MathF.Sqrt(2f * Brake * left)) : want;
            return goal > now ? Math.Min(goal, Math.Max(now, Math.Min(Arrive, goal)) + Gain * dt) : Math.Max(goal, now - Ease * dt);
        }
    }
}
