using System;
using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>
    /// Phase 27 · Brain v2 mốc 1: não sơ sinh theo loài, bé học lịch của chủ (phai dần, đổi theo chủ sau ~3 ngày), nhật ký 7 ngày,
    /// nâng cấp não cũ, trần 64 KB, bé mất thì bé mới có não sơ sinh.
    /// </summary>
    public class BrainV2Tests
    {
        private static readonly DateTime T0 = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);
        private static readonly NewtonsoftSerializer Json = new NewtonsoftSerializer();

        private static int Bytes(BrainData b) => Encoding.UTF8.GetByteCount(Json.Serialize(b));

        [Test]
        public void Newborn_IsSpeciesInstinct_Empty()
        {
            var h = new HiddenGenes { Seed = 7, Personality = Personality.Calm };
            BrainData cat = BrainRules.NewBrain(h, Species.Cat);
            Assert.AreEqual(BrainRules.CurrentVersion, cat.Version);
            Assert.AreEqual((int)Species.Cat, cat.Species);
            Assert.AreEqual(SpeciesMind.For(Species.Cat).StartTrust, cat.Trust, 1e-6f);
            Assert.AreEqual(SpeciesMind.For(Species.Cat).StartSelfReliance, cat.SelfReliance, 1e-6f);
            Assert.AreEqual(OwnerRules.Acts * OwnerRules.Bins, cat.Owner.Bins.Count);
            foreach (float v in cat.Owner.Bins) Assert.AreEqual(0f, v, "sơ sinh: chưa biết gì về lịch của chủ");
            Assert.AreEqual(0, cat.Days.Count);
            Assert.AreEqual(0, cat.Hunt.OwnerFights);
            Assert.AreEqual(HuntStyle.Situations * HuntStyle.Actions, cat.Hunt.Counts.Count);
            Assert.AreEqual(0, cat.Memories.Count);

            BrainData dog = BrainRules.NewBrain(h, Species.Dog);
            Assert.AreEqual((int)Species.Dog, dog.Species);
            Assert.Greater(BrainRules.Trait(cat, TraitKind.Curious), BrainRules.Trait(dog, TraitKind.Curious), "mèo bẩm sinh tò mò hơn");
            Assert.Less(BrainRules.Trait(cat, TraitKind.Clingy), BrainRules.Trait(dog, TraitKind.Clingy), "mèo bẩm sinh ít bám hơn");
            Assert.AreEqual("cat", SpeciesMind.For(Species.Cat).Voice);
            Assert.AreEqual(10, SpeciesMind.For(Species.Cat).FightsToLearn);
        }

        [Test]
        public void OwnerSchedule_LearnsFeedTime_InAboutThreeDays()
        {
            BrainData b = BrainRules.NewBrain(new HiddenGenes { Seed = 3 });
            float half = SpeciesMind.For(Species.Cat).HabitHalfLifeHours;
            int sureDay = -1;
            for (int d = 0; d < 5; d++)
            {
                DateTime local = T0.AddDays(d).AddHours(7).AddMinutes(5);
                Assert.IsTrue(OwnerRules.Observe(b.Owner, OwnerAct.Feed, local, local, half));
                Assert.IsFalse(OwnerRules.Observe(b.Owner, OwnerAct.Feed, local.AddMinutes(5), local.AddMinutes(5), half), "cho ăn 2 món liền = 1 lần");
                int bin = OwnerRules.UsualBin(b.Owner, OwnerAct.Feed, out float s);
                Assert.AreEqual(14, bin, "7:00");
                if (sureDay < 0 && s >= OwnerRules.SureAt) sureDay = d + 1;
            }
            Assert.AreEqual(3, sureDay, "3 ngày liền đúng giờ thì bé chắc thói quen");
            Assert.AreEqual("7:00", OwnerRules.BinTime(14));
            Assert.AreEqual("6:30", OwnerRules.BinTime(13));
            Assert.AreEqual(-1, OwnerRules.UsualBin(b.Owner, OwnerAct.Bath, out _), "chưa tắm lần nào: chưa có thói quen");
        }

        [Test]
        public void OwnerSchedule_ChangedTime_PetFollowsAfterThreeToFiveDays()
        {
            BrainData b = BrainRules.NewBrain(new HiddenGenes { Seed = 3 });
            float half = SpeciesMind.For(Species.Cat).HabitHalfLifeHours;
            for (int d = 0; d < 20; d++)   // nuôi lâu: 20 ngày cho ăn 7:00
            {
                DateTime t = T0.AddDays(d).AddHours(7);
                OwnerRules.Observe(b.Owner, OwnerAct.Feed, t, t, half);
            }
            int switched = -1;
            for (int d = 20; d < 30; d++)   // đổi sang 18:00
            {
                DateTime t = T0.AddDays(d).AddHours(18);
                OwnerRules.Observe(b.Owner, OwnerAct.Feed, t, t, half);
                if (switched < 0 && OwnerRules.UsualBin(b.Owner, OwnerAct.Feed, out _) == 36) switched = d - 19;
            }
            Assert.GreaterOrEqual(switched, 3, "không quên giờ cũ ngay");
            Assert.LessOrEqual(switched, 5, "3-5 ngày là đổi theo chủ");
        }

        [Test]
        public void OwnerSchedule_Decays_ForgottenAfterLongAway()
        {
            BrainData b = BrainRules.NewBrain(new HiddenGenes { Seed = 3 });
            float half = SpeciesMind.For(Species.Cat).HabitHalfLifeHours;
            for (int d = 0; d < 4; d++)
            {
                DateTime t = T0.AddDays(d).AddHours(20);
                OwnerRules.Observe(b.Owner, OwnerAct.Visit, t, t, half);
            }
            OwnerRules.Decay(b.Owner, T0.AddDays(4 + 30), half);
            Assert.AreEqual(-1, OwnerRules.UsualBin(b.Owner, OwnerAct.Visit, out _), "1 tháng vắng: bé quên giờ chủ hay ghé");
        }

        [Test]
        public void DayLog_KeepsSevenDays()
        {
            var days = new List<DayLog>();
            for (int d = 0; d < 10; d++)
            {
                DayLog log = OwnerRules.Today(days, BrainRules.DayKey(T0.AddDays(d)));
                log.Acts[(int)OwnerAct.Feed]++;
                Assert.AreSame(log, OwnerRules.Today(days, BrainRules.DayKey(T0.AddDays(d))), "cùng ngày: cùng 1 trang");
            }
            Assert.AreEqual(OwnerRules.MaxDays, days.Count);
            Assert.AreEqual(BrainRules.DayKey(T0.AddDays(3)), days[0].Day, "bỏ ngày cũ nhất");
            Assert.AreEqual(BrainRules.DayKey(T0.AddDays(9)), days[6].Day);
        }

        [Test]
        public void OldBrain_Upgrades_KeepsTraitsAndOwnerHabits()
        {
            BrainData b = BrainRules.NewBrain(new HiddenGenes { Seed = 9, Personality = Personality.Playful });
            float playful = BrainRules.Trait(b, TraitKind.Playful);
            // như não trước Phase 27
            b.Version = 0;
            b.Owner = null;
            b.Days = null;
            b.Hunt = null;
            b.Trust = 0f;
            b.SelfReliance = 0f;
            b.FeedHours[7] = 9;
            b.FeedHours[19] = 4;
            b.VisitHours[20] = 5;
            b.VisitDays = 6;
            b.Memories.Add(new BrainMemory { Day = "2026-11-30", Text = "bạn cho ăn cá", Weight = 3 });
            BrainData loaded = Json.Deserialize<BrainData>(Json.Serialize(b));
            BrainRules.Fix(loaded);
            Assert.AreEqual(BrainRules.CurrentVersion, loaded.Version);
            Assert.AreEqual(playful, BrainRules.Trait(loaded, TraitKind.Playful), 1e-6f, "tính nết giữ nguyên");
            Assert.AreEqual(1, loaded.Memories.Count, "ký ức giữ nguyên");
            Assert.AreEqual(14, OwnerRules.UsualBin(loaded.Owner, OwnerAct.Feed, out float s), "giờ cho ăn quen cũ (7h) chuyển sang lịch mới");
            Assert.GreaterOrEqual(s, OwnerRules.SureAt * 0.8f);
            Assert.AreEqual(40, OwnerRules.UsualBin(loaded.Owner, OwnerAct.Visit, out _));
            Assert.Greater(loaded.Trust, SpeciesMind.For(Species.Cat).StartTrust, "đã gặp chủ 6 ngày: tin hơn bé mới");
            Assert.IsNotNull(loaded.Hunt);
            Assert.IsNotNull(loaded.Days);
            float before = loaded.Owner.Bins[(int)OwnerAct.Feed * OwnerRules.Bins + 14];
            BrainRules.Fix(loaded);
            Assert.AreEqual(before, loaded.Owner.Bins[(int)OwnerAct.Feed * OwnerRules.Bins + 14], "chỉ nâng cấp 1 lần");
        }

        [Test]
        public void FullBrain_StaysUnderCap_HandEditedGetsTrimmed()
        {
            BrainData b = BrainRules.NewBrain(new HiddenGenes { Seed = 5 });
            string longText = new string('a', BrainRules.MaxMemoryChars);
            for (int i = 0; i < BrainRules.MaxMemories; i++) b.Memories.Add(new BrainMemory { Day = "2026-12-01", Text = longText, Weight = i });
            for (int i = 0; i < BrainRules.MaxThoughts; i++) b.Thoughts.Add(new BrainThought { Cue = i % 10, Text = new string('b', BrainRules.MaxThoughtChars) });
            for (int d = 0; d < OwnerRules.MaxDays; d++) OwnerRules.Today(b.Days, BrainRules.DayKey(T0.AddDays(d)));
            for (int i = 0; i < b.Owner.Bins.Count; i++) b.Owner.Bins[i] = 1.2345678f;
            for (int i = 0; i < b.Hunt.Counts.Count; i++) b.Hunt.Counts[i] = 3.2345678f;
            b.SelfSummary = new string('c', BrainRules.MaxSummaryChars);
            Assert.Less(Bytes(b), BrainRules.MaxBytes, "não đầy đủ mọi khối vẫn dưới 64 KB");
            Assert.AreEqual(Bytes(b), BrainRules.Trim(b, Bytes), "dưới trần thì không cắt gì");
            Assert.AreEqual(BrainRules.MaxMemories, b.Memories.Count);

            for (int i = 0; i < 2000; i++) b.Thoughts.Add(new BrainThought { Cue = 1, Text = new string('d', 200) });   // file sửa tay
            Assert.Greater(Bytes(b), BrainRules.MaxBytes);
            int after = BrainRules.Trim(b, Bytes);
            Assert.LessOrEqual(after, BrainRules.MaxBytes);
            Assert.AreEqual(BrainRules.MaxMemories, b.Memories.Count, "cắt câu nghĩ sẵn trước, ký ức giữ");
        }

        [Test]
        public void Death_NewPetGetsNewbornBrain_SavedLocally()
        {
            var time = new ManualTimeProvider(T0);
            GameConfig cfg = GameConfig.CreateDefault();
            var save = new InMemorySaveService(Json);
            var pets = new PetService(time, new SeededRandom(41), save, new EventBus(), cfg);
            pets.LoadOrCreate("Kem");
            BrainData old = pets.Brain;
            Assert.AreEqual(BrainRules.CurrentVersion, old.Version);
            OwnerRules.Observe(old.Owner, OwnerAct.Feed, T0.AddHours(7), T0.AddHours(7), 60f);
            OwnerRules.Today(old.Days, "2026-12-01").Hunts = 4;
            old.Hunt.OwnerFights = 9;
            old.Trust = 0.9f;
            pets.Save();

            var reload = new PetService(time, new SeededRandom(42), save, new EventBus(), cfg);
            reload.LoadOrCreate("Kem");
            Assert.AreEqual(9, reload.Brain.Hunt.OwnerFights, "lưu trên máy: đóng mở app vẫn nhớ");
            Assert.AreEqual(1, reload.Brain.Days.Count);
            Assert.AreEqual(0.9f, reload.Brain.Trust, 1e-6f);
            Assert.AreEqual(14, OwnerRules.UsualBin(reload.Brain.Owner, OwnerAct.Feed, out _));

            pets.SetNeglectForDebug(cfg.Health.DeathAfterHours + 1);
            Assert.IsFalse(pets.HasPet);
            pets.MakeEggReadyForDebug();
            PetData baby = pets.HatchEgg("Miu");
            BrainData nb = baby.Brain;
            Assert.AreNotSame(old, nb);
            Assert.AreEqual(BrainRules.CurrentVersion, nb.Version);
            Assert.AreEqual(baby.Dna.Species, nb.Species, "não sơ sinh đúng loài của bé mới");
            Assert.AreEqual(0, nb.Hunt.OwnerFights, "bé mới chưa được dạy đánh");
            Assert.AreEqual(0, nb.Days.Count);
            Assert.AreEqual(-1, OwnerRules.UsualBin(nb.Owner, OwnerAct.Feed, out _), "bé mới chưa biết giờ của chủ");
            Assert.AreEqual(SpeciesMind.For(Species.Cat).StartTrust, nb.Trust, 1e-6f, "bé mới tin chủ như sơ sinh");
        }
    }
}
