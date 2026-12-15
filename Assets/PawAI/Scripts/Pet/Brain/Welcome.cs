using System;

namespace PawAI.Pet
{
    /// <summary>Bé đón bạn quay lại sau khi vắng lâu (Brain thêm 1): theo độ tin + tính nết + bạn vắng bao lâu.</summary>
    public enum WelcomeKind { None = 0, Overjoyed = 1, Sulk = 2, Shy = 3 }

    /// <summary>
    /// Brain thêm 1 (C# thuần): bạn vắng lâu rồi quay lại, não bé chọn cách đón. Tin bạn thì mừng quýnh chạy ào ra; tin vừa vừa mà bạn
    /// vắng quá lâu (bé bám bạn, chưa quen tự lo) thì dỗi quay lưng không thèm nhìn, chờ bạn dỗ; chưa tin / bé dè dặt thì rụt rè đứng xa
    /// rồi lại gần từng chút. Không có câu mẫu: lời đón do LLM viết từ <see cref="Facts"/>, không có LLM thì bé chỉ kêu + dáng điệu.
    /// </summary>
    public static class WelcomeRules
    {
        /// <summary>Vắng từ bấy nhiêu giờ mới tính là "quay lại sau lâu" (ít hơn thì bé chào như thường).</summary>
        public const double LongAwayHours = 8;

        /// <summary>Vắng quá bấy nhiêu giờ bé mới bắt đầu tủi; thêm 48 giờ nữa là tủi nhất.</summary>
        public const double HurtFromHours = 24, HurtSpanHours = 48;

        /// <summary>Tủi từ mức này thì dỗi (trừ khi rất tin bạn: vẫn mừng quýnh).</summary>
        public const float SulkAt = 0.4f, LoyalTrust = 0.8f;

        /// <summary>Chưa tin bạn bằng ngần này (hoặc ghét bạn, hoặc bé dè dặt mà chưa tin lắm) thì rụt rè.</summary>
        public const float ShyTrust = 0.25f, ShyAffinity = -0.2f, WaryShy = 0.75f, WaryTrust = 0.45f;

        /// <summary>Bé tủi bao nhiêu (0..1): vắng càng lâu, bé càng bám bạn, càng chưa quen tự lo thì càng tủi.</summary>
        public static float Hurt(BrainData b, double awayHours)
        {
            if (b == null || awayHours <= HurtFromHours) return 0f;
            float gone = (float)Math.Min(1.0, (awayHours - HurtFromHours) / HurtSpanHours);
            float clingy = 0.6f + 0.8f * BrainRules.Trait(b, TraitKind.Clingy);   // 0.6..1.4
            float alone = 1f - 0.7f * Math.Max(0f, Math.Min(1f, b.SelfReliance));
            return Math.Min(1f, gone * clingy * alone);
        }

        /// <summary>Chọn cách đón. `affinity` = bé thích bạn (-1..1, trí nhớ ngắn), `wary` = độ dè dặt bẩm sinh (0..1).</summary>
        /// <summary>Bé nhút nhát mà chưa tin bạn tới mức này thì vẫn rụt rè.</summary>
        public const float TimidTrust = 0.6f;

        public static WelcomeKind Pick(BrainData b, float affinity, float wary, double awayHours)
        {
            if (b == null || awayHours < LongAwayHours) return WelcomeKind.None;
            float trust = b.Trust;
            if (trust < ShyTrust || affinity < ShyAffinity || wary > WaryShy && trust < WaryTrust) return WelcomeKind.Shy;
            if (TreatmentRules.Timid(b) && trust < TimidTrust) return WelcomeKind.Shy;   // Brain thêm 4: bị mắng nhiều thành nhút nhát
            if (Hurt(b, awayHours) >= SulkAt && trust < LoyalTrust) return WelcomeKind.Sulk;
            return WelcomeKind.Overjoyed;
        }

        /// <summary>Bé kêu gì lúc đón (không có LLM thì chỉ có tiếng kêu này).</summary>
        public static VoiceMood MoodOf(WelcomeKind k)
        {
            switch (k)
            {
                case WelcomeKind.Overjoyed: return VoiceMood.Happy;
                case WelcomeKind.Sulk: return VoiceMood.Grumble;
                case WelcomeKind.Shy: return VoiceMood.Surprise;
                default: return VoiceMood.Hello;
            }
        }

        /// <summary>Bạn vắng bao lâu, nói kiểu bé hiểu.</summary>
        public static string AwayText(double hours)
        {
            if (hours < 20) return "gần nửa ngày";
            int days = Math.Max(1, (int)Math.Round(hours / 24.0));
            return days + " ngày";
        }

        /// <summary>Chuyện lúc này kể cho LLM viết lời đón (không hiện cho người chơi).</summary>
        public static string Facts(WelcomeKind k, double awayHours)
        {
            string away = "Bạn vừa quay lại sau " + AwayText(awayHours) + " vắng nhà. ";
            switch (k)
            {
                case WelcomeKind.Overjoyed: return away + "Bé mừng quýnh, chạy ào ra quấn lấy bạn.";
                case WelcomeKind.Sulk: return away + "Bé tủi vì chờ lâu, đang dỗi: quay lưng không thèm nhìn bạn, chờ bạn dỗ.";
                case WelcomeKind.Shy: return away + "Bé chưa quen bạn lắm, rụt rè đứng xa nhìn rồi mới dám lại gần từng chút.";
                default: return null;
            }
        }

        /// <summary>Bạn dỗ được bé hết dỗi (kể cho LLM).</summary>
        public static string MadeUpFacts() => "Bé đang dỗi vì bạn đi vắng lâu, bạn vừa dỗ bé. Bé hết dỗi, lại gần bạn, vẫn còn làm nũng một chút.";

        /// <summary>Điều bé nhớ về lần này (đưa vào ký ức, LLM đọc lại sau).</summary>
        public static string Memory(WelcomeKind k, double awayHours)
        {
            string away = "Bạn đi vắng " + AwayText(awayHours);
            switch (k)
            {
                case WelcomeKind.Sulk: return away + ", mình dỗi bạn một trận";
                case WelcomeKind.Shy: return away + ", mình thấy hơi lạ bạn";
                default: return away + ", mình nhớ bạn lắm";
            }
        }
    }
}
