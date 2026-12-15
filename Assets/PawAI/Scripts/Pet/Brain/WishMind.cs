using System;
using System.Collections.Generic;

namespace PawAI.Pet
{
    /// <summary>
    /// Mốc 6: bé mong gì là do não quyết (C# thuần). Độ hay đòi 1 loại mong muốn = tính nết hiện tại (đổi dần theo cách nuôi)
    /// × thói quen của chủ quanh giờ này (chủ hay chơi lúc 20:00 thì 20:00 bé hay đòi chơi) × điều bé đã học (chủ hay chiều thì
    /// bé đòi tiếp, chủ hay để bé chờ hụt thì bé ít đòi, tự lo) × trời (mưa thì muốn rúc vào lòng, nắng thì muốn ra ngoài).
    /// </summary>
    public static class WishMind
    {
        public const int Kinds = 9;

        /// <summary>Mỗi lần học, điều cũ phai còn bấy nhiêu (khoảng 10 lần mong muốn là bé đổi thói).</summary>
        public const float Fade = 0.9f;

        /// <summary>Hệ số chủ hay chiều / hay bỏ: 0.4 (luôn để bé chờ hụt) .. 1.6 (luôn chiều).</summary>
        public const float LearnLow = 0.4f, LearnSpan = 1.2f;

        /// <summary>Thói quen chắc của chủ quanh giờ này làm bé đòi gấp tối đa bấy nhiêu lần.</summary>
        public const float HabitBoost = 2f;

        public const float RainCozy = 1.5f, RainOut = 0.5f, SunOut = 1.3f;

        /// <summary>Chủ vừa chiều (done) / để hụt 1 mong muốn: ghi vào não, mọi loại phai nhẹ để điều gần đây nặng hơn.</summary>
        public static void Learn(BrainData b, WishKind k, bool done)
        {
            if (b == null) return;
            b.WishDone = BrainRules.Size(b.WishDone, Kinds, 0f);
            b.WishMissed = BrainRules.Size(b.WishMissed, Kinds, 0f);
            for (int i = 0; i < Kinds; i++)
            {
                b.WishDone[i] *= Fade;
                b.WishMissed[i] *= Fade;
            }
            int n = (int)k;
            if (n < 0 || n >= Kinds) return;
            if (done) b.WishDone[n] += 1f;
            else b.WishMissed[n] += 1f;
        }

        /// <summary>Chủ hay chiều loại này không: 0..1 (0.5 = chưa biết).</summary>
        public static float Answered(BrainData b, WishKind k)
        {
            int n = (int)k;
            float done = b?.WishDone != null && n >= 0 && n < b.WishDone.Count ? b.WishDone[n] : 0f;
            float missed = b?.WishMissed != null && n >= 0 && n < b.WishMissed.Count ? b.WishMissed[n] : 0f;
            return (done + 1f) / (done + missed + 2f);
        }

        /// <summary>Việc của chủ gắn với loại mong muốn (null = không có).</summary>
        public static OwnerAct? ActOf(WishKind k)
        {
            switch (k)
            {
                case WishKind.Fruit:
                case WishKind.Dish: return OwnerAct.Feed;
                case WishKind.Bath: return OwnerAct.Bath;
                case WishKind.Cuddle: return OwnerAct.Cuddle;
                case WishKind.Toy:
                case WishKind.Trick: return OwnerAct.Play;
                case WishKind.Nap: return OwnerAct.Bedtime;
                default: return null;
            }
        }

        /// <summary>Tính nết nào làm bé hay đòi loại này (tính nết 0..1, 0.5 là thường → ×1).</summary>
        public static float FromTraits(BrainData b, WishKind k)
        {
            float T(TraitKind t) => 0.5f + BrainRules.Trait(b, t);   // 0.5..1.5
            switch (k)
            {
                case WishKind.Toy: return T(TraitKind.Playful);
                case WishKind.Walk: return (T(TraitKind.Curious) + T(TraitKind.Brave) + T(TraitKind.Playful)) / 3f;
                case WishKind.Treasure: return T(TraitKind.Curious);
                case WishKind.Cuddle: return T(TraitKind.Clingy);
                case WishKind.Nap: return T(TraitKind.Lazy);
                case WishKind.Fruit:
                case WishKind.Dish: return T(TraitKind.Greedy);
                case WishKind.Trick: return (T(TraitKind.Competitive) + T(TraitKind.Clingy)) / 2f;
                default: return 1f;   // tắm: theo độ bẩn là chính
            }
        }

        /// <summary>Chủ hay làm việc gắn với loại này quanh giờ này không: 1 (không) .. HabitBoost (thói quen chắc).</summary>
        public static float FromHabit(BrainData b, WishKind k, DateTime local)
        {
            OwnerAct? act = ActOf(k);
            if (act == null || b?.Owner == null) return 1f;
            float around = OwnerRules.Around(b.Owner, act.Value, OwnerRules.BinOf(local));
            return 1f + (HabitBoost - 1f) * Math.Min(1f, Math.Max(0f, around / OwnerRules.SureAt));
        }

        public static float FromWeather(WishKind k, bool raining, bool sunny)
        {
            if (raining)
            {
                if (k == WishKind.Cuddle || k == WishKind.Nap) return RainCozy;
                if (k == WishKind.Walk || k == WishKind.Treasure) return RainOut;
            }
            else if (sunny && (k == WishKind.Walk || k == WishKind.Toy || k == WishKind.Treasure)) return SunOut;
            return 1f;
        }

        /// <summary>Độ hay đòi 1 loại mong muốn lúc này (nhân với trọng số gốc của loại đó).</summary>
        public static float Taste(BrainData b, WishKind k, DateTime local, bool raining, bool sunny)
        {
            if (b == null) return 1f;
            return FromTraits(b, k) * FromHabit(b, k, local) * (LearnLow + LearnSpan * Answered(b, k)) * FromWeather(k, raining, sunny);
        }

        /// <summary>Lý do bé mong (kể thẳng cho LLM, không hiện cho người chơi): điều nào trong não đẩy mạnh nhất.</summary>
        public static string Why(BrainData b, WishKind k, DateTime local, bool raining, bool sunny)
        {
            if (b == null) return null;
            var why = new List<string>();
            if (FromHabit(b, k, local) >= 1.5f) why.Add("giờ này bạn hay " + Doing(k));
            if (FromWeather(k, raining, sunny) > 1f) why.Add(raining ? "trời đang mưa" : "trời đang nắng đẹp");
            if (Answered(b, k) >= 0.7f) why.Add("bạn hay chiều bé việc này");
            else if (Answered(b, k) <= 0.3f) why.Add("bạn hay để bé chờ việc này");
            if (FromTraits(b, k) >= 1.3f) why.Add("bé vốn mê việc này");
            return why.Count == 0 ? null : string.Join(", ", why);
        }

        private static string Doing(WishKind k)
        {
            switch (k)
            {
                case WishKind.Fruit:
                case WishKind.Dish: return "cho bé ăn";
                case WishKind.Bath: return "tắm cho bé";
                case WishKind.Cuddle: return "vuốt ve bé";
                case WishKind.Nap: return "cho bé ngủ";
                default: return "chơi với bé";
            }
        }
    }
}
