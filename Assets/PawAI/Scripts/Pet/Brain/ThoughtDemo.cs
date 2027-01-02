using System;

namespace PawAI.Pet
{
    /// <summary>2 kiểu nuôi để so 2 bé (bảng DEV, test, ảnh xem thử).</summary>
    public enum DemoLife { WaterBuddy = 0, NightLoner = 1 }

    /// <summary>
    /// G104 · Chỉ cho bảng DEV / test: "nuôi nhanh" não của bé 10 ngày theo 1 kiểu bằng đúng các luật học thật (<see cref="RecallRules.Learn"/>,
    /// <see cref="RecallRules.Practice"/>, <see cref="OwnerRules.Observe"/>...), để so 2 bé nuôi khác nhau nghĩ khác nhau ra sao cùng 1 lúc.
    /// </summary>
    public static class ThoughtDemo
    {
        public const int Days = 10;

        public static string NameOf(DemoLife life) => life == DemoLife.WaterBuddy ? "Quấn chủ, mê nước" : "Cú đêm, sợ nước";

        public static void Raise(BrainData b, DemoLife life, DateTime utc, Func<DateTime, DateTime> toLocal)
        {
            if (b?.Recall == null || b.Owner == null) return;
            bool water = life == DemoLife.WaterBuddy;
            RecallData r = b.Recall;
            r.Bonds.Clear();
            r.Habits.Clear();
            r.Recent.Clear();
            r.Places?.Clear();
            r.Mindset = null;
            r.Quirks = new Quirks
            {
                Set = true, Chronotype = water ? 0.15f : 0.95f, Social = water ? 0.9f : 0.2f, Wary = water ? 0.2f : 0.7f, Groomer = water ? 0.3f : 0.75f,
                Routine = 0.6f, Restless = water ? 0.6f : 0.4f, WaterLove = water ? 0.95f : 0.05f, Napper = water ? 0.3f : 0.6f, NapSpot = r.Quirks?.NapSpot ?? 0,
            };
            void Trait(TraitKind k, float v)
            {
                if (b.Traits != null && (int)k < b.Traits.Count) b.Traits[(int)k] = v;
            }
            Trait(TraitKind.Clingy, water ? 0.9f : 0.15f);
            Trait(TraitKind.Brave, water ? 0.6f : 0.35f);
            Trait(TraitKind.Curious, water ? 0.6f : 0.4f);
            Trait(TraitKind.Playful, water ? 0.8f : 0.3f);
            Trait(TraitKind.Lazy, water ? 0.25f : 0.55f);
            Trait(TraitKind.Competitive, water ? 0.4f : 0.5f);
            b.Trust = water ? 0.85f : 0.35f;
            DateTime local = toLocal(utc);
            for (int d = Days; d >= 1; d--)
            {
                DateTime day = utc.AddDays(-d);
                string key = BrainRules.DayKey(toLocal(day));
                RecallRules.Learn(r, "act:bath", water ? 0.9f : -0.85f, key);
                RecallRules.Learn(r, "player", water ? 0.9f : 0.25f, key);
                if (water) RecallRules.Learn(r, "player", 0.8f, key);
                RecallRules.Learn(r, "spot:" + (int)PetSpot.Pond, water ? 0.9f : -0.4f, key);
                RecallRules.Learn(r, "rain", water ? 0.6f : -0.6f, key);
                HabitCue cue = RecallRules.CueOfHour(local.Hour);   // nếp của đúng lúc này trong ngày: so 2 bé cùng 1 giờ
                RecallRules.Practice(r, cue, water ? PetDrive.VisitPond : PetDrive.Groom, day, key);
                RecallRules.Practice(r, HabitCue.Evening, water ? PetDrive.WatchPlayer : PetDrive.Prowl, day.AddHours(1), key);
                RecallRules.Practice(r, HabitCue.AfterMeal, water ? PetDrive.VisitPond : PetDrive.Nap, day.AddHours(2), key);
            }
            b.Memories.Clear();
            string past = BrainRules.DayKey(toLocal(utc.AddDays(-3)));
            BrainRules.Remember(b, water ? "hôm đó bạn tắm cho bé ở hồ, nước bắn tung tóe" : "đêm đó bé rình đom đóm một mình tới khuya", past, 3);
            b.Sayings?.Clear();
            RitualRules.Fix(b);   // G109: những lúc bé này hay trải qua; nết riêng bắt đầu lại từ đầu
            b.Rituals.Clear();
            b.RitualDay = null;
            b.RitualLived = RitualRules.LivedToGrow * 2;
            for (int i = 0; i < RitualRules.CueCount; i++) b.RitualSeen[i] = 0;
            b.RitualSeen[(int)RitualCue.AfterMeal] = Days;
            b.RitualSeen[(int)(water ? RitualCue.AfterBath : RitualCue.AfterWake)] = Days;
            b.RitualSeen[(int)(water ? RitualCue.AfterPet : RitualCue.Rain)] = Days;
            b.LastThinkUtc = b.LastDecideUtc = default;
            b.ThinksToday = b.DecidesToday = 0;
        }
    }
}
