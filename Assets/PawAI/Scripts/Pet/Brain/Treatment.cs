using System;
using System.Collections.Generic;

namespace PawAI.Pet
{
    /// <summary>Brain thêm 4: bạn vừa đối xử với bé thế nào.</summary>
    public enum TreatKind { Praise = 0, Scold = 1, Play = 2 }

    /// <summary>
    /// Brain thêm 4: tính nết lớn theo cách bạn đối xử. Khen nhiều thì bé bạo dạn, mắng nhiều thì bé nhút nhát (bớt ham chơi),
    /// chơi với bé nhiều thì bé hiếu động (bớt lười). Mỗi tính đổi chậm, có trần mỗi ngày (BrainRules.Nudge); lúc tính nết đổi hẳn
    /// sang mức mới thì bé nhận ra, nhớ vào ký ức và nói với bạn (LLM viết).
    /// </summary>
    public static class TreatmentRules
    {
        public const float PraiseBrave = 0.008f;
        public const float ScoldBrave = -0.012f, ScoldPlayful = -0.004f;
        public const float PlayPlayful = 0.006f, PlayLazy = -0.003f;

        /// <summary>Bé nhút nhát (dạn dĩ dưới mức này) thì gặp bạn hay rụt rè, gọi thì lại gần dè dặt.</summary>
        public const float TimidBelow = 0.3f;

        /// <summary>Bé bạo dạn (dạn dĩ từ mức này) thì gọi là chạy ào tới sát bạn.</summary>
        public const float BoldFrom = 0.68f;

        public static (TraitKind kind, float delta)[] DriftOf(TreatKind t)
        {
            switch (t)
            {
                case TreatKind.Praise: return new[] { (TraitKind.Brave, PraiseBrave) };
                case TreatKind.Scold: return new[] { (TraitKind.Brave, ScoldBrave), (TraitKind.Playful, ScoldPlayful) };
                default: return new[] { (TraitKind.Playful, PlayPlayful), (TraitKind.Lazy, PlayLazy) };
            }
        }

        public static string CauseOf(TreatKind t) =>
            t == TreatKind.Praise ? "bạn hay khen bé" : t == TreatKind.Scold ? "bạn hay mắng bé" : "bạn hay chơi với bé";

        /// <summary>
        /// Đổi tính nết theo cách đối xử. Nếu 1 tính vừa đổi sang mức mới ("hơi rụt rè" → "khá dạn dĩ"...) thì trả "chuyện lúc này"
        /// cho LLM viết câu bé nói + ghi ký ức; không thì null.
        /// </summary>
        public static string Apply(BrainData b, TreatKind t, string day)
        {
            if (b == null) return null;
            BrainRules.Fix(b);
            string facts = null;
            foreach ((TraitKind kind, float delta) in DriftOf(t))
            {
                float before = b.Traits[(int)kind];
                string was = BrainRules.Word(kind, before);
                BrainRules.Nudge(b, kind, delta, day);
                string now = BrainRules.Word(kind, b.Traits[(int)kind]);
                if (now == was || facts != null) continue;
                BrainRules.Remember(b, "Dạo này mình thấy mình " + now + " hơn vì " + CauseOf(t).Replace("bé", "mình"), day, 3);
                facts = "Dạo này bé thấy mình " + now + " hơn trước, vì " + CauseOf(t) + ". Bé nói với bạn về chuyện mình đã đổi khác" +
                        (t == TreatKind.Scold ? ", giọng hơi buồn, hơi sợ." : ".");
            }
            return facts;
        }

        public static bool Timid(BrainData b) => b != null && BrainRules.Trait(b, TraitKind.Brave) < TimidBelow;
        public static bool Bold(BrainData b) => b != null && BrainRules.Trait(b, TraitKind.Brave) >= BoldFrom;
    }
}
