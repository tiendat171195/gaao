using System;
using System.Collections.Generic;
using PawAI.Core;
using PawAI.Core.Audio;
using PawAI.Pet;

namespace PawAI.Garden
{
    /// <summary>Món bé ăn (Dat 16/12: hạt, cá, trái cây, sữa...). Số = thứ tự lưu trong MealData.Counts: thêm mới thì thêm ở cuối.</summary>
    public enum FoodKind
    {
        Kibble = 0,    // hạt: tô, bé cúi rộp rộp từng ngụm
        Fish = 1,      // cá: đĩa, bé nghiêng đầu gặm từ đuôi tới đầu, còn bộ xương
        Apple = 2,     // táo: đĩa, 4 miếng cắt, bé cắn từng miếng, còn lõi
        Milk = 3,      // sữa: đĩa lót chén nông, bé liếm chụt chụt, sữa cạn dần
        Porridge = 4,  // cháo (bé ốm): tô, húp từ từ
        Fruit = 5,     // quả vườn rau (giỏ quả): đĩa, bé cắn từng miếng
        Dish = 6,      // món nấu (hộp món): tô
        Snack = 7,     // túi bánh cối xay gió: đĩa 3 cái bánh
        Pate = 8,      // pate (quầy hàng 18/12): chén nông, bé liếm + gặm từng miếng mềm
    }

    /// <summary>Đồ đựng: tô (sâu), đĩa (phẳng), chén nông (sữa).</summary>
    public enum Vessel { Bowl = 0, Plate = 1, Saucer = 2 }

    /// <summary>Cách ăn theo tính háu ăn: ăn vội (vung vãi, nhanh), bình thường, từ tốn (chậm, nghỉ nhai, rửa mặt sau bữa).</summary>
    public enum EatManner { Gobble = 0, Steady = 1, Dainty = 2 }

    /// <summary>1 món: đựng gì, mấy miếng, mỗi miếng bao lâu, ăn bằng cử chỉ gì, cho bao nhiêu no / vui, ăn xong khát thêm (+) hay đỡ khát (−).</summary>
    public sealed class FoodDef
    {
        public FoodKind Kind;
        public string Name;
        public string Effect;
        public Vessel Vessel;
        public int Bites;
        public float BiteSeconds;
        public PetEmote Emote;
        public float Satiety, Mood, Energy;
        public float Thirst;

        /// <summary>Có trên khay chòi ăn không — quả vườn / món nấu / bánh đến từ chỗ khác.</summary>
        public bool OnTray;

        /// <summary>Quầy hàng 18/12: món khay phải mua ở quầy, mỗi bữa lấy 1 phần món này khỏi túi đồ. null = không bán (quả vườn, món nấu...).</summary>
        public ShopGood? Good;
    }

    /// <summary>Danh sách món (số liệu chỉnh ở đây).</summary>
    public static class FoodBook
    {
        private static readonly FoodDef[] Defs =
        {
            new FoodDef { Kind = FoodKind.Kibble, Name = "Hạt", Effect = "no lâu, ăn xong hay khát", Vessel = Vessel.Bowl, Bites = 12, BiteSeconds = 2.4f,
                          Emote = PetEmote.Crunch, Satiety = 35f, Mood = 4f, Thirst = 0.3f, OnTray = true, Good = ShopGood.Kibble },
            new FoodDef { Kind = FoodKind.Fish, Name = "Cá", Effect = "bé mê, vui nhiều, hơi khát", Vessel = Vessel.Plate, Bites = 9, BiteSeconds = 2.8f,
                          Emote = PetEmote.Gnaw, Satiety = 30f, Mood = 9f, Thirst = 0.22f, OnTray = true, Good = ShopGood.Fish },
            new FoodDef { Kind = FoodKind.Apple, Name = "Táo", Effect = "nhẹ bụng, thêm sức, đỡ khát", Vessel = Vessel.Plate, Bites = 8, BiteSeconds = 2.2f,
                          Emote = PetEmote.Nibble, Satiety = 20f, Mood = 5f, Energy = 4f, Thirst = -0.12f, OnTray = true, Good = ShopGood.Apple },
            new FoodDef { Kind = FoodKind.Milk, Name = "Sữa", Effect = "hết khát, vui, lưng lửng bụng", Vessel = Vessel.Saucer, Bites = 10, BiteSeconds = 2.8f,
                          Emote = PetEmote.Lap, Satiety = 14f, Mood = 7f, Thirst = -0.65f, OnTray = true, Good = ShopGood.Milk },
            new FoodDef { Kind = FoodKind.Porridge, Name = "Cháo", Effect = "ấm bụng, bé ốm ăn được", Vessel = Vessel.Bowl, Bites = 9, BiteSeconds = 2.8f,
                          Emote = PetEmote.Lap, Thirst = -0.15f, Good = ShopGood.Porridge },
            new FoodDef { Kind = FoodKind.Fruit, Name = "Quả vườn", Effect = "", Vessel = Vessel.Plate, Bites = 8, BiteSeconds = 2.2f,
                          Emote = PetEmote.Nibble, Thirst = -0.1f },
            new FoodDef { Kind = FoodKind.Dish, Name = "Món nấu", Effect = "", Vessel = Vessel.Bowl, Bites = 10, BiteSeconds = 2.2f,
                          Emote = PetEmote.Nibble, Thirst = 0.05f },
            new FoodDef { Kind = FoodKind.Snack, Name = "Bánh", Effect = "", Vessel = Vessel.Plate, Bites = 6, BiteSeconds = 2.4f,
                          Emote = PetEmote.Crunch, Thirst = 0.15f },
            new FoodDef { Kind = FoodKind.Pate, Name = "Pate", Effect = "no nhất, vui nhất, hơi khát", Vessel = Vessel.Saucer, Bites = 10, BiteSeconds = 2.6f,
                          Emote = PetEmote.Lap, Satiety = 40f, Mood = 14f, Thirst = 0.18f, OnTray = true, Good = ShopGood.Pate },
        };

        public static int Count => Defs.Length;

        public static FoodDef Of(FoodKind k) => (int)k >= 0 && (int)k < Defs.Length ? Defs[(int)k] : Defs[0];

        /// <summary>5 món trên khay chòi ăn (mua ở quầy), theo thứ tự hiện trong bong bóng chọn món.</summary>
        public static readonly FoodKind[] Tray = { FoodKind.Kibble, FoodKind.Fish, FoodKind.Apple, FoodKind.Milk, FoodKind.Pate };

        /// <summary>Món khay ứng với 1 món của quầy (null = không phải đồ ăn khay).</summary>
        public static FoodKind? OfGood(ShopGood g)
        {
            foreach (FoodDef d in Defs)
                if (d.Good == g) return d.Kind;
            return null;
        }
    }

    /// <summary>1 nhịp trong bữa: cắn / liếm 1 miếng, hoặc ngừng nhai nhìn quanh, hoặc nghỉ cuối bữa.</summary>
    public enum MealStepKind { Bite = 0, Pause = 1, Finish = 2 }

    public struct MealStep
    {
        public MealStepKind Kind;
        public float Start, Seconds;
        public PetEmote Emote;

        /// <summary>Số vụn / giọt văng ra khỏi đồ đựng ở nhịp này (ăn vội nhiều, từ tốn gần như không).</summary>
        public int Spill;

        /// <summary>Phần món còn lại sau nhịp này (1 = đầy, 0 = hết).</summary>
        public float PortionAfter;
    }

    /// <summary>Kế hoạch 1 bữa: các nhịp theo thời gian (View chạy theo, không tự tính luật).</summary>
    public sealed class MealPlan
    {
        public FoodKind Food;
        public EatManner Style;
        public readonly List<MealStep> Steps = new List<MealStep>();
        public float TotalSeconds;

        /// <summary>Ăn vội: ăn xong mặt dính sữa / vụn (View vẽ ria sữa / vụn quanh mép).</summary>
        public bool MessyFace;

        public int BiteCount
        {
            get
            {
                int n = 0;
                foreach (MealStep s in Steps) if (s.Kind == MealStepKind.Bite) n++;
                return n;
            }
        }

        public int SpillTotal
        {
            get
            {
                int n = 0;
                foreach (MealStep s in Steps) n += s.Spill;
                return n;
            }
        }

        /// <summary>Nhịp đang chạy ở giây `t` của bữa (-1 = đã xong).</summary>
        public int StepAt(float t)
        {
            for (int i = 0; i < Steps.Count; i++)
                if (t < Steps[i].Start + Steps[i].Seconds) return i;
            return -1;
        }

        /// <summary>Phần món còn lại ở giây `t` (giảm đều trong lúc cắn, giữ nguyên lúc nghỉ).</summary>
        public float PortionAt(float t)
        {
            float before = 1f;
            foreach (MealStep s in Steps)
            {
                if (t < s.Start) return before;
                if (t < s.Start + s.Seconds)
                {
                    if (s.Kind != MealStepKind.Bite) return before;
                    float u = (t - s.Start) / Math.Max(0.01f, s.Seconds);
                    return before + (s.PortionAfter - before) * Math.Min(1f, u * 1.4f);   // miếng cắn rời món ở đầu nhịp, phần sau là nhai
                }
                before = s.PortionAfter;
            }
            return before;
        }
    }

    public sealed class MealConfig
    {
        /// <summary>Điểm háu ăn ≥ mức này = ăn vội; ≤ mức kia = từ tốn.</summary>
        public float GobbleAbove = 0.62f, DaintyBelow = 0.4f;

        /// <summary>Nhân thời gian mỗi miếng theo cách ăn.</summary>
        public float GobbleSpeed = 0.7f, DaintySpeed = 1.35f;

        /// <summary>Ăn bình thường: cứ bấy nhiêu miếng thì ngừng liếm mép 1 lần (16/12 tối: bữa dài hơn, cần chỗ nghỉ cho dễ nhìn).</summary>
        public int SteadyPauseEvery = 4;

        /// <summary>Đói (no dưới mức này) thì ăn vội hơn.</summary>
        public float StarvingBelow = 20f, HungryBelow = 35f;

        /// <summary>Thức thì cứ bấy nhiêu giờ khát từ 0 lên 1; ngủ thì chậm lại (nhân SleepRate); trời nắng gắt khát nhanh hơn (× 1 + HeatBoost).</summary>
        public float ThirstHours = 5f, SleepRate = 0.3f, HeatBoost = 0.6f;

        /// <summary>Khát từ mức này là bé tự ra hồ uống nước (đi uống xong về 0).</summary>
        public float ThirstyAt = 0.75f;

        /// <summary>Khát cháy họng (= 1) lâu thì kém vui dần, nhưng không kéo dưới mức sàn (không gây ốm).</summary>
        public float DryMoodPerHour = 2f, FloorMood = 40f;

        /// <summary>Uống nước ở hồ xong: vui thêm.</summary>
        public float DrinkMood = 3f;

        /// <summary>Ăn vội: lấm lem mặt mũi (trừ sạch sẽ 1 chút).</summary>
        public float MessyHygiene = 2f;
    }

    /// <summary>1 tiếng nhai trong 1 lượt cử chỉ ăn: phát ở phần `At` (0..1) của cử chỉ = đúng lúc hàm khép / lưỡi chạm nước.</summary>
    public struct MealCue
    {
        public float At;
        public SoundId Sound;

        /// <summary>Nhân độ to (tiếng ngoạm / xé to hơn tiếng nhai).</summary>
        public float Gain;

        public MealCue(float at, SoundId sound, float gain = 1f)
        {
            At = at;
            Sound = sound;
            Gain = gain;
        }
    }

    /// <summary>
    /// Tiếng ăn theo nhịp hàm (Dat 16/12 tối: "âm thanh đang ăn nghe không ăn nhập"): trước đây mỗi miếng phát 1 đoạn tiếng dài, lệch nhịp với
    /// miệng bé và kiểu món (táo cũng "nhóp nhép" như hạt). Nay mỗi lượt cử chỉ có lịch tiếng khớp đúng chỗ hàm khép trong QuadMotion:
    /// hạt / bánh giòn khô, táo / quả giòn mọng, cá xé + nhai mềm, cháo / món nấu nhai mềm, sữa / nước liếm từng tiếng nhỏ.
    /// </summary>
    public static class MealCues
    {
        /// <summary>Món này nhai giòn khô (hạt, bánh)?</summary>
        public static bool Dry(FoodKind f) => f == FoodKind.Kibble || f == FoodKind.Snack;

        /// <summary>Món này cắn giòn mọng (táo, quả vườn)?</summary>
        public static bool Crisp(FoodKind f) => f == FoodKind.Apple || f == FoodKind.Fruit;

        /// <summary>
        /// Độ dài 1 lượt cử chỉ ăn khi bước bữa dài `stepSeconds`: kéo dãn bằng cả bước (1 miếng = 1 lượt, nhịp chậm rõ từng ngụm),
        /// kẹp trong 0,6..3,2 lần độ dài chuẩn cho dáng không méo. stepSeconds ≤ 0: độ dài chuẩn.
        /// </summary>
        public static float CycleSeconds(PetEmote e, float stepSeconds)
        {
            float b = Math.Max(0.1f, PetEmotes.Seconds(e));
            return stepSeconds > 0f ? Math.Max(0.6f * b, Math.Min(3.2f * b, stepSeconds)) : b;
        }

        /// <summary>Lịch tiếng của 1 lượt cử chỉ `e` khi ăn món `food` (mốc tăng dần, trong 0..1). Cử chỉ không phải ăn uống: rỗng.</summary>
        public static MealCue[] For(FoodKind food, PetEmote e)
        {
            SoundId chew = Dry(food) ? SoundId.ChewDry : SoundId.ChewSoft;
            SoundId bite = Dry(food) ? SoundId.BiteDry : Crisp(food) ? SoundId.BiteCrisp : SoundId.ChewSoft;
            switch (e)
            {
                // 17/12: nhịp hàm thưa lại (QuadMotion.EmotePose), mốc tiếng dời theo đúng lúc hàm khép
                case PetEmote.Crunch:   // cúi ngoạm (đỉnh cúi ~0,2) rồi ngẩng nhai: hàm khép ở 3/5, 4/5 (|sin(π·5t)| = 0)
                    return new[] { new MealCue(0.2f, bite, 1.1f), new MealCue(0.6f, chew), new MealCue(0.8f, chew, 0.8f) };
                case PetEmote.Nibble:   // cắn miếng nhỏ (đỉnh ~0,17) rồi nhai chóp chép: hàm khép ở 2/4, 3/4
                    return new[] { new MealCue(0.17f, bite, 1.1f), new MealCue(0.5f, chew), new MealCue(0.75f, chew, 0.8f) };
                case PetEmote.Gnaw:   // cá: gặm bằng răng hàm (hàm khép mỗi 1/4), giật đầu xé ở ~0,62
                    return new[] { new MealCue(0.25f, chew), new MealCue(0.5f, chew, 0.9f), new MealCue(0.62f, SoundId.TearSoft, 1.1f), new MealCue(0.75f, chew, 0.8f) };
                case PetEmote.Lap:   // lưỡi liếm 5 lần / lượt (|sin(π·5t)| = 0)
                    return new[] { new MealCue(0.2f, SoundId.LapOne), new MealCue(0.4f, SoundId.LapOne, 0.8f), new MealCue(0.6f, SoundId.LapOne, 0.95f), new MealCue(0.8f, SoundId.LapOne, 0.85f) };
                case PetEmote.Gobble:   // ăn vội: ngoạm liên hồi (hàm khép mỗi 1/5), to và dồn dập hơn
                    return new[] { new MealCue(0.2f, bite, 1.15f), new MealCue(0.4f, chew), new MealCue(0.6f, bite, 1f), new MealCue(0.8f, chew, 0.85f) };
                default: return Array.Empty<MealCue>();
            }
        }
    }

    /// <summary>Luật bữa ăn (C# thuần, tất định theo số ngẫu nhiên truyền vào).</summary>
    public static class MealRules
    {
        /// <summary>
        /// Điểm háu ăn 0..1: tính nết Háu ăn của bộ não + tính cách DNA (Nóng nảy / Ham chơi ăn vội; Điềm tĩnh / Nhút nhát / Kiêu kỳ ăn từ tốn)
        /// + đang đói thì vội hơn.
        /// </summary>
        public static float Greed(float greedyTrait, Personality personality, float satiety, MealConfig cfg)
        {
            float g = greedyTrait;
            switch (personality)
            {
                case Personality.Fiery: g += 0.15f; break;
                case Personality.Playful: g += 0.1f; break;
                case Personality.Moody: g += 0.04f; break;
                case Personality.Calm: g -= 0.1f; break;
                case Personality.Shy: g -= 0.15f; break;
                case Personality.Proud: g -= 0.12f; break;
                case Personality.Lazy: g -= 0.06f; break;
            }
            if (satiety < cfg.StarvingBelow) g += 0.15f;
            else if (satiety < cfg.HungryBelow) g += 0.07f;
            return Math.Max(0f, Math.Min(1f, g));
        }

        public static EatManner StyleOf(float greed, MealConfig cfg) =>
            greed >= cfg.GobbleAbove ? EatManner.Gobble : greed <= cfg.DaintyBelow ? EatManner.Dainty : EatManner.Steady;

        public static float SpeedOf(EatManner s, MealConfig cfg) =>
            s == EatManner.Gobble ? cfg.GobbleSpeed : s == EatManner.Dainty ? cfg.DaintySpeed : 1f;

        /// <summary>
        /// Lên kế hoạch bữa: từng miếng (thời gian lệch ±15% cho tự nhiên), ăn vội thì cắn liền tù tì + văng vụn, mỗi miếng thứ 3 lắc đầu ngoạm mạnh;
        /// bình thường cứ vài miếng lại ngừng liếm mép; từ tốn cứ 2 miếng lại ngẩng lên nhai chậm nhìn quanh, xong bữa ngồi rửa mặt.
        /// </summary>
        public static MealPlan Plan(FoodDef food, EatManner style, Random rng, MealConfig cfg)
        {
            var plan = new MealPlan { Food = food.Kind, Style = style };
            float speed = SpeedOf(style, cfg);
            int bites = Math.Max(1, food.Bites + (style == EatManner.Gobble ? -1 : 0));   // ăn vội: ngoạm to hơn, ít miếng hơn
            float t = 0f;
            for (int i = 0; i < bites; i++)
            {
                float sec = food.BiteSeconds * speed * (0.85f + 0.3f * (float)rng.NextDouble());
                PetEmote e = food.Emote;
                if (style == EatManner.Gobble && e != PetEmote.Lap) e = PetEmote.Gobble;   // ăn vội: rúc mặt vào món, ngoạm lấy ngoạm để
                int spill = style == EatManner.Gobble ? 2 + rng.Next(3) : style == EatManner.Steady ? (rng.NextDouble() < 0.35 ? 1 : 0) : 0;
                plan.Steps.Add(new MealStep
                {
                    Kind = MealStepKind.Bite, Start = t, Seconds = sec, Emote = e, Spill = spill,
                    PortionAfter = i == bites - 1 ? 0f : 1f - (i + 1f) / bites,
                });
                t += sec;
                bool last = i == bites - 1;
                if (last) break;
                bool pause = style == EatManner.Dainty ? i % 2 == 1 : style == EatManner.Steady && cfg.SteadyPauseEvery > 0 && i % cfg.SteadyPauseEvery == cfg.SteadyPauseEvery - 1;
                if (pause)
                {
                    float ps = style == EatManner.Dainty ? 1.6f + 0.8f * (float)rng.NextDouble() : 1.2f;
                    plan.Steps.Add(new MealStep
                    {
                        Kind = MealStepKind.Pause, Start = t, Seconds = ps, Emote = PetEmote.LickLips,
                        PortionAfter = plan.Steps[plan.Steps.Count - 1].PortionAfter,
                    });
                    t += ps;
                }
            }
            // cuối bữa: ăn vội liếm sạch tô (đẩy tô xê dịch), từ tốn ngồi rửa mặt bằng chân, bình thường liếm mép
            PetEmote end = style == EatManner.Gobble ? PetEmote.Lap : style == EatManner.Dainty ? PetEmote.WashFace : PetEmote.LickLips;
            float es = PetEmotes.Seconds(end) * (style == EatManner.Gobble ? 1.6f : 1f);
            plan.Steps.Add(new MealStep { Kind = MealStepKind.Finish, Start = t, Seconds = es, Emote = end, PortionAfter = 0f });
            t += es;
            plan.TotalSeconds = t;
            plan.MessyFace = style == EatManner.Gobble;
            return plan;
        }

        /// <summary>Khát thêm sau `hours` giờ (thức / ngủ, nóng 0..1).</summary>
        public static float ThirstGain(double hours, bool sleeping, float heat, MealConfig cfg)
        {
            float rate = (sleeping ? cfg.SleepRate : 1f) * (1f + cfg.HeatBoost * Math.Max(0f, Math.Min(1f, heat))) / Math.Max(0.1f, cfg.ThirstHours);
            return (float)(hours * rate);
        }

        /// <summary>Câu tả cách ăn của bé (bong bóng chọn món).</summary>
        public static string StyleText(EatManner s)
        {
            switch (s)
            {
                case EatManner.Gobble: return "Bé háu ăn: ăn nhanh, ngoạm lấy ngoạm để, hay vung vãi";
                case EatManner.Dainty: return "Bé ăn từ tốn: cắn miếng nhỏ, nhai chậm, ăn xong rửa mặt";
                default: return "Bé ăn ngon lành, vừa phải";
            }
        }
    }
}
