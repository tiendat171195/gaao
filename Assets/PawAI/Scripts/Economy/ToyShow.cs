using System;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Economy
{
    /// <summary>Bé xem pháo hoa / đèn trời thế nào (Dat 18/12: "bé chiêm ngưỡng pháo hoa hoặc sợ núp sau cây hoặc chui vào góc, bụi cây").</summary>
    public enum ShowReaction
    {
        /// <summary>Ngồi ngước nhìn say mê, mắt long lanh, nổ quả nào nhún theo quả đó.</summary>
        Admire = 0,

        /// <summary>Hơi sợ: chạy ra núp sau gốc cây, ló đầu ngó lên trời, cuối buổi mới dám ra.</summary>
        PeekTree = 1,

        /// <summary>Sợ: chui tọt vào bụi cây, bụi run theo mỗi tiếng nổ.</summary>
        HideBush = 2,

        /// <summary>Sợ lắm: chạy vào góc chòi ngủ nằm co rúm, đợi hết pháo mới ló ra.</summary>
        HideCorner = 3,
    }

    /// <summary>1 buổi bắn pháo hoa / thả đèn trời vừa bắt đầu (View dựng hiệu ứng + cho bé phản ứng).</summary>
    public readonly struct ToyShowStarted
    {
        public readonly ShopGood Good;
        public readonly ShowReaction Reaction;

        /// <summary>Số quả pháo (đèn trời: 1).</summary>
        public readonly int Rockets;

        /// <summary>Nỗi sợ đã tính 0..1 (View chỉnh độ run, DEV xem).</summary>
        public readonly float Fear;

        public readonly float MoodDelta;

        public ToyShowStarted(ShopGood good, ShowReaction reaction, int rockets, float fear, float moodDelta)
        {
            Good = good;
            Reaction = reaction;
            Rockets = rockets;
            Fear = fear;
            MoodDelta = moodDelta;
        }
    }

    /// <summary>
    /// Luật xem pháo hoa (C# thuần, test được). Nỗi sợ 0..1 = gốc theo loại pháo + tính Can đảm của bộ não + tính cách DNA − đã quen
    /// (mỗi lần xem bớt sợ một chút, tối đa 2 lần: bé quen dần chứ không hết sợ hẳn, 2/1) ± tâm trạng hôm đó. Dưới 0,4 ngắm say mê; 0,4–0,62 núp sau cây ló đầu ngó; trên đó trốn hẳn
    /// (bụi cây hoặc góc chòi; rất sợ thì vào góc chòi). Đèn trời không nổ: bé nào cũng ngắm.
    /// </summary>
    public static class ShowRules
    {
        public const float AdmireBelow = 0.4f, PeekBelow = 0.62f, CornerAbove = 0.82f;

        public static int RocketsOf(ShopGood g) => g == ShopGood.FireworksBig ? 8 : g == ShopGood.FireworksSmall ? 3 : 1;

        public static bool IsShow(ShopGood g) => g == ShopGood.FireworksSmall || g == ShopGood.FireworksBig || g == ShopGood.SkyLantern;

        /// <summary>Tính cách DNA cộng / trừ bao nhiêu sợ (nhút nhát sợ nhất, nóng nảy / tò mò thích tiếng nổ).</summary>
        public static float PersonalityFear(Personality p)
        {
            switch (p)
            {
                case Personality.Shy: return 0.25f;
                case Personality.Moody: return 0.1f;
                case Personality.Lazy: return 0.03f;
                case Personality.Calm: return -0.05f;
                case Personality.Playful: return -0.06f;
                case Personality.Proud: return -0.1f;
                case Personality.Curious: return -0.14f;
                case Personality.Fiery: return -0.16f;
                default: return 0f;
            }
        }

        /// <summary>Nỗi sợ 0..1. brave = tính Can đảm 0..1 (0,5 = trung bình); seen = số lần đã xem pháo; noise 0..1.</summary>
        public static float Fear(ShopGood g, float brave, Personality p, int seen, double noise)
        {
            if (g == ShopGood.SkyLantern) return 0f;
            float f = 0.36f + (g == ShopGood.FireworksBig ? 0.14f : 0f)
                      + (0.5f - Clamp01(brave)) * 0.6f
                      + PersonalityFear(p)
                      - 0.05f * Math.Min(Math.Max(0, seen), 2)
                      + ((float)noise - 0.5f) * 0.5f;
            return Clamp01(f);
        }

        /// <summary>Cách bé xem theo nỗi sợ. hasBush = vườn có bụi gần đủ chui (không thì trốn góc chòi); pick 0..1 chọn bụi / góc.</summary>
        public static ShowReaction React(float fear, bool hasBush, double pick)
        {
            if (fear < AdmireBelow) return ShowReaction.Admire;
            if (fear < PeekBelow) return ShowReaction.PeekTree;
            if (fear >= CornerAbove || !hasBush) return ShowReaction.HideCorner;
            return pick < 0.55 ? ShowReaction.HideBush : ShowReaction.HideCorner;
        }

        public static float MoodOf(ShowReaction r, EconomyConfig c)
        {
            switch (r)
            {
                case ShowReaction.Admire: return c.ShowAdmireMood;
                case ShowReaction.PeekTree: return c.ShowPeekMood;
                default: return c.ShowHideMood;
            }
        }

        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }
}
