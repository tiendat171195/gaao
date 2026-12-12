using System;
using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>
    /// Phase 26 (Dat 12/12/2026): thang đo hệ nhiều yếu tố — 50% cách tập + 25% tập tính (DNA + đã sống) + 25% bé muốn (bộ não).
    /// Sống về đêm nghiêng Bóng tối, ban ngày nghiêng Ánh sáng, mê tắm nghiêng Nước; tập đều tay nghiêng Thép; bỏ bê chỉ cộng thêm Bóng tối.
    /// </summary>
    public class ElementScaleTests
    {
        private static readonly DateTime T0 = new DateTime(2026, 11, 26, 8, 0, 0, DateTimeKind.Utc);
        private GameConfig _cfg;
        private PetService _pets;
        private ManualTimeProvider _time;

        [SetUp]
        public void SetUp()
        {
            _time = new ManualTimeProvider(T0);
            _cfg = GameConfig.CreateDefault();
            _pets = new PetService(_time, new SeededRandom(21), new InMemorySaveService(new NewtonsoftSerializer()), new EventBus(), _cfg);
            _pets.LoadOrCreate("Kem");
            Pet.Hidden.Personality = Personality.Calm;
            Pet.Growth.CareHours = new List<float>();
            for (int i = 0; i < 48; i++) Pet.Growth.CareHours.Add(85f);
        }

        private PetData Pet => _pets.Current;
        private EvolutionConfig C => _cfg.Evolution;

        private void Train(float str, float spd, float care, float shadow) =>
            Pet.Growth.Training = new TrainingVector { Strength = str, Speed = spd, Care = care, Shadow = shadow };

        private void Want(params float[] v) => Pet.Brain.Recall.Desire = new List<float>(v);

        private static float Sum(float[] v)
        {
            float s = 0f;
            foreach (float x in v) s += x;
            return s;
        }

        [Test]
        public void Breakdown_PartsSumToOne_EvenForOldSave()
        {
            Pet.Growth.Lived = null;          // file trước Phase 26
            Pet.Brain.Recall.Desire = null;
            Train(0, 0, 0, 0);
            ElementBreakdown b = ElementScale.Breakdown(Pet, C);
            Assert.AreEqual(1f, Sum(b.Training), 1e-4f);
            Assert.AreEqual(1f, Sum(b.Habit), 1e-4f);
            Assert.AreEqual(1f, Sum(b.Desire), 1e-4f);
            Assert.AreEqual(1f, Sum(b.Total), 1e-4f);
        }

        [Test]
        public void StrongTraining_StillDecides_OverHabitsAndDesire()
        {
            Train(100, 10, 10, 10);
            ElementScale.AddLived(Pet, AdultForm.Shadow, 12f, T0, C);
            Want(0.1f, 0.1f, 0.1f, 0.1f, 0.6f);
            Assert.AreEqual(AdultForm.Fire, EvolutionRules.FormFor(Pet, C), "tập Sức mạnh trội hẳn: vẫn Lửa");
        }

        [Test]
        public void NightLife_TipsCloseRace_ToShadow()
        {
            Train(30, 30, 10, 22);
            Want(0.2f, 0.2f, 0.2f, 0.2f, 0.2f);
            Assert.AreNotEqual(AdultForm.Shadow, EvolutionRules.FormFor(Pet, C), "chưa sống về đêm: chưa ra Bóng tối");
            for (int d = 0; d < 6; d++) ElementScale.AddLived(Pet, AdultForm.Shadow, 12f, T0.AddDays(d), C);   // thức đêm cả tuần
            Assert.AreEqual(AdultForm.Shadow, EvolutionRules.FormFor(Pet, C), "sống về đêm nghiêng Bóng tối");
        }

        [Test]
        public void DayLife_PullsTowardLight_NightTowardShadow()
        {
            Train(20, 20, 20, 20);
            float before = ElementScale.Breakdown(Pet, C).Total[ElementScale.Index(AdultForm.Light)];
            for (int d = 0; d < 5; d++) ElementScale.AddLived(Pet, AdultForm.Light, 12f, T0.AddDays(d), C);
            ElementBreakdown b = ElementScale.Breakdown(Pet, C);
            Assert.Greater(b.Total[ElementScale.Index(AdultForm.Light)], before);
            Assert.Greater(b.Habit[ElementScale.Index(AdultForm.Light)], b.Habit[ElementScale.Index(AdultForm.Shadow)]);
        }

        [Test]
        public void BathLover_LeansWater()
        {
            Train(40, 34, 10, 5);
            for (int d = 0; d < 6; d++) ElementScale.AddLived(Pet, AdultForm.Water, 12f, T0.AddDays(d), C);
            Want(0.1f, 0.5f, 0.15f, 0.1f, 0.15f);
            Assert.AreEqual(AdultForm.Water, EvolutionRules.FormFor(Pet, C), "mê nước + muốn nước: thắng Lửa sát nút");
        }

        [Test]
        public void EvenTraining_OrRoutine_GivesSteel()
        {
            Train(30, 30, 30, 0);
            Want(0.2f, 0.2f, 0.2f, 0.2f, 0.2f);
            Assert.AreEqual(AdultForm.Steel, EvolutionRules.FormFor(Pet, C), "tập đều tay 3 hướng => Thép");
            Train(30, 26, 10, 0);
            Pet.Brain.Recall.Habits.Add(new OwnHabit { Cue = HabitCue.Dawn, Drive = PetDrive.Nap, Strength = 0.9f });
            Pet.Brain.Recall.Habits.Add(new OwnHabit { Cue = HabitCue.AfterMeal, Drive = PetDrive.Groom, Strength = 0.9f });
            Pet.Brain.Recall.Habits.Add(new OwnHabit { Cue = HabitCue.Evening, Drive = PetDrive.Patrol, Strength = 0.9f });
            ElementBreakdown b = ElementScale.Breakdown(Pet, C);
            Assert.AreEqual(ElementScale.Index(AdultForm.Steel), IndexOfMax(b.Habit), "sống nề nếp: tập tính nghiêng Thép");
        }

        [Test]
        public void Lived_CappedPerAgeDay_AndStopsAtAdult()
        {
            Assert.AreEqual(C.LivedDailyCap, ElementScale.AddLived(Pet, AdultForm.Shadow, 50f, T0, C), 1e-4f);
            Assert.AreEqual(0f, ElementScale.AddLived(Pet, AdultForm.Shadow, 5f, T0.AddHours(2), C), "đủ trần hôm nay");
            Assert.AreEqual(5f, ElementScale.AddLived(Pet, AdultForm.Water, 5f, T0.AddHours(2), C), "hệ khác trần riêng");
            Assert.AreEqual(5f, ElementScale.AddLived(Pet, AdultForm.Shadow, 5f, T0.AddDays(1), C), "ngày tuổi mới");
            Pet.Growth.Stage = EvolutionStage.Adult;
            Assert.AreEqual(0f, ElementScale.AddLived(Pet, AdultForm.Shadow, 5f, T0.AddDays(2), C), "đã chốt hệ: thôi ghi");
        }

        [Test]
        public void Desire_SeededFromDna_DriftsTowardWhatPetLikes()
        {
            RecallData r = Pet.Brain.Recall;
            r.Desire = null;
            List<float> d = ElementDesire.Ensure(r, Personality.Calm);
            Assert.AreEqual(1f, Sum(d.ToArray()), 1e-4f);
            float water = d[ElementScale.Index(AdultForm.Water)];
            RecallRules.Learn(r, "act:bath", 1f, "2026-11-26");
            RecallRules.Learn(r, "act:bath", 1f, "2026-11-27");
            RecallRules.Learn(r, "rain", 1f, "2026-11-27");
            ElementDesire.Daily(r, Pet.Brain.Traits, Personality.Calm, 7);
            Assert.Greater(r.Desire[ElementScale.Index(AdultForm.Water)], water, "mê tắm + mê mưa: bé muốn hệ Nước hơn");
            Assert.AreEqual(1f, Sum(r.Desire.ToArray()), 1e-4f);
        }

        [Test]
        public void Dream_ParsedFromLlm_NudgesDesire()
        {
            Assert.AreEqual(4, MindPrompts.ParseDream("Tự giới thiệu: Mình là Kem\nNhớ: a\nNhớ: b\nMơ thấy: 5"));
            Assert.AreEqual(-1, MindPrompts.ParseDream("Tự giới thiệu: Mình là Kem"));
            Assert.AreEqual(-1, MindPrompts.ParseDream("Mơ thấy: 9"));
            RecallData r = Pet.Brain.Recall;
            Want(0.2f, 0.2f, 0.2f, 0.2f, 0.2f);
            Assert.IsTrue(ElementDesire.Dream(r, Personality.Calm, 1));
            Assert.Greater(r.Desire[1], 0.2f);
            Assert.AreEqual(1f, Sum(r.Desire.ToArray()), 1e-4f);
            StringAssert.Contains("dòng nước", ElementDesire.DreamLine(1));
            StringAssert.DoesNotContain("Nước", ElementDesire.DreamLine(1), "giấc mơ không nêu tên hệ");
            var reply = new MindReply { Diary = "x", Dream = 7 };
            Assert.AreEqual(-1, MindRules.Sanitize(reply, MindKind.Reflect).Dream, "kẹp số giấc mơ");
        }

        [Test]
        public void Desire_MakesPetDoElementDrives()
        {
            RecallData r = Pet.Brain.Recall;
            var ctx = new DriveContext { Satiety = 90, Energy = 90, Hygiene = 90, Mood = 80, Hour = 22, SinceMealMin = -1, SinceBathMin = -1, SincePlayMin = -1 };
            Want(0.2f, 0.2f, 0.2f, 0.2f, 0.2f);
            float flat = ScoreOf(RecallRules.Score(r, ctx, null, T0), PetDrive.Prowl);
            Want(0.05f, 0.05f, 0.05f, 0.05f, 0.8f);
            float dark = ScoreOf(RecallRules.Score(r, ctx, null, T0), PetDrive.Prowl);
            Assert.Greater(dark, flat * 3f, "muốn Bóng tối: đêm hay đi rình");
            ctx.Hour = 10;
            Want(0.05f, 0.05f, 0.8f, 0.05f, 0.05f);
            Assert.Greater(ScoreOf(RecallRules.Score(r, ctx, null, T0), PetDrive.Sunbathe), 0.15f, "muốn Ánh sáng: ngày hay phơi nắng");
            Assert.AreEqual(0f, ScoreOf(RecallRules.Score(r, ctx, null, T0), PetDrive.Prowl), "ban ngày không đi rình");
        }

        [Test]
        public void UnlockText_DoesNotExplain_OnlyDescribesElement()
        {
            string child = FormSkills.UnlockText(new BattleKit(BattleElement.Fire, 1));
            StringAssert.DoesNotContain("nghiêng", child);
            StringAssert.DoesNotContain("cách bạn chăm", child);
            string adult = FormSkills.UnlockText(new BattleKit(BattleElement.Shadow, 3));
            StringAssert.Contains("Hệ Bóng Tối", adult);
            StringAssert.Contains("sống về đêm", adult);
        }

        private static float ScoreOf(List<DriveScore> list, PetDrive d)
        {
            foreach (DriveScore s in list) if (s.Drive == d) return s.Score;
            return 0f;
        }

        private static int IndexOfMax(float[] v)
        {
            int best = 0;
            for (int i = 1; i < v.Length; i++) if (v[i] > v[best]) best = i;
            return best;
        }
    }
}
