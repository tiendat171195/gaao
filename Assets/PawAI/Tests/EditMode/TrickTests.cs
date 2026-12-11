using System;
using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Dạy bé làm trò (Phase 12.2): chuỗi vuốt, bé học theo tâm trạng, giới hạn mỗi ngày, bảo làm trò, Ultimate bằng trò.</summary>
    public class TrickTests
    {
        private GardenFixture _f;
        private BondService _bond;
        private TrickService _tricks;
        private readonly List<object> _events = new List<object>();

        [SetUp]
        public void SetUp()
        {
            _f = new GardenFixture();
            _bond = new BondService(_f.Pets, _f.Health, _f.Time, _f.Bus, new TestWallet(), null, utc => utc);
            _tricks = new TrickService(_f.Pets, _f.Health, _f.Time, _f.Bus, new SeededRandom(5), null, utc => utc);
            _events.Clear();
            _f.Bus.Subscribe<TrickLearned>(e => _events.Add(e));
            _f.Bus.Subscribe<TrickDone>(e => _events.Add(e));
        }

        private void Happy()
        {
            _f.Pets.SetNeedForDebug(NeedType.Mood, 100f);
            _f.Pets.SetNeedForDebug(NeedType.Satiety, 100f);
            _f.Pets.SetNeedForDebug(NeedType.Energy, 100f);
        }

        /// <summary>Dạy tới khi thuộc (bé vui hết cỡ). Trả số lượt đã dạy.</summary>
        private int TeachUntilLearned(TrickKind kind)
        {
            int lessons = 0;
            while (!_tricks.Knows(kind))
            {
                Happy();
                NewLessonDayIfNeeded();
                TrickAttempt r = _tricks.Teach(kind);
                Assert.IsFalse(r.Refused, r.Why);
                lessons++;
                Assert.Less(lessons, 30);
            }
            return lessons;
        }

        /// <summary>Hết lượt dạy hôm nay: coi như sang buổi dạy mới (không tua giờ để bé khỏi đói / bẩn trong test).</summary>
        private void NewLessonDayIfNeeded()
        {
            if (_tricks.LessonsLeftToday == 0) _f.Pets.Bond.LessonsToday = 0;
        }

        private void ReachBond(int level) => _bond.AddForDebug(_f.Pets.Config.Bond.LevelAt[level] - _bond.Points);

        [Test]
        public void Book_SixTricks_UniqueSequences_HarderNeedsCloserBond()
        {
            Assert.AreEqual(6, TrickBook.Count);
            var seqs = new HashSet<string>();
            int lvl = 0;
            foreach (TrickDef d in TrickBook.All)
            {
                Assert.IsTrue(seqs.Add(TrickBook.ArrowsText(d)), "mỗi trò 1 chuỗi riêng: " + d.Name);
                Assert.GreaterOrEqual(d.BondLevel, lvl);
                lvl = d.BondLevel;
                Assert.GreaterOrEqual(d.Arrows.Length, 3);
            }
            Assert.AreEqual("↓↓↓", TrickBook.ArrowsText(TrickBook.Def(TrickKind.Sit)));
            Assert.AreEqual("Nhảy múa", TrickBook.Name(TrickKind.Dance));
        }

        [Test]
        public void Gestures_ClassifyDirection_IgnoreShortOrDiagonal()
        {
            Assert.AreEqual(TrickArrow.Down, TrickGestures.Classify(3f, -80f, 40f));
            Assert.AreEqual(TrickArrow.Up, TrickGestures.Classify(-10f, 60f, 40f));
            Assert.AreEqual(TrickArrow.Right, TrickGestures.Classify(70f, 20f, 40f));
            Assert.AreEqual(TrickArrow.Left, TrickGestures.Classify(-50f, 0f, 40f));
            Assert.IsNull(TrickGestures.Classify(20f, 10f, 40f), "ngắn quá");
            Assert.IsNull(TrickGestures.Classify(60f, 58f, 40f), "chéo quá, không rõ hướng");
        }

        [Test]
        public void Lesson_FollowsSequence_WrongRestarts()
        {
            var sit = new TrickLesson(TrickBook.Def(TrickKind.Sit));
            Assert.AreEqual(LessonStep.Continue, sit.Feed(TrickArrow.Down));
            Assert.AreEqual(LessonStep.Continue, sit.Feed(TrickArrow.Down));
            Assert.AreEqual(LessonStep.Complete, sit.Feed(TrickArrow.Down));
            Assert.IsTrue(sit.IsComplete);
            Assert.AreEqual(LessonStep.Continue, sit.Feed(TrickArrow.Down), "xong rồi vuốt tiếp: lượt mới");
            Assert.AreEqual(1, sit.Index);

            var bow = new TrickLesson(TrickBook.Def(TrickKind.Bow));   // ↑↓↓
            bow.Feed(TrickArrow.Up);
            Assert.AreEqual(LessonStep.Wrong, bow.Feed(TrickArrow.Up));
            Assert.AreEqual(1, bow.Index, "sai mà trùng mũi tên đầu: tính là bắt đầu lại");
            Assert.AreEqual(1, bow.Mistakes);
            Assert.AreEqual(LessonStep.Wrong, bow.Feed(TrickArrow.Left));
            Assert.AreEqual(0, bow.Index);
            bow.Feed(TrickArrow.Up);
            bow.Feed(TrickArrow.Down);
            Assert.AreEqual(LessonStep.Complete, bow.Feed(TrickArrow.Down));
        }

        [Test]
        public void Teach_HappyPet_LearnsInAboutFiveLessons()
        {
            Assert.IsTrue(_tricks.IsUnlocked(TrickKind.Sit));
            int lessons = TeachUntilLearned(TrickKind.Sit);
            Assert.That(lessons, Is.InRange(5, 9));
            Assert.AreEqual(1, _tricks.LearnedCount);
            Assert.AreEqual(_tricks.Config.RepsToLearn, _tricks.Reps(TrickKind.Sit));
            var learned = (TrickLearned)_events.Find(o => o is TrickLearned);
            Assert.AreEqual(TrickKind.Sit, learned.Kind);
            Assert.AreEqual(1, learned.Count);
            BondConfig b = _f.Pets.Config.Bond;
            Assert.AreEqual(5 * b.Points[(int)BondSource.Trick] + b.Points[(int)BondSource.TrickLearned], _bond.Points, 1e-3f,
                            "mỗi lần làm đúng +2, thuộc trò +8");
            Assert.IsTrue(_tricks.Teach(TrickKind.Sit).Refused, "thuộc rồi thì không dạy nữa");
            StringAssert.Contains("đã thuộc", _tricks.Describe(TrickKind.Sit));
        }

        [Test]
        public void Teach_LockedTrick_NeedsCloserBond()
        {
            TrickAttempt r = _tricks.Teach(TrickKind.Jump);
            Assert.IsTrue(r.Refused);
            StringAssert.Contains("Quen thuộc", r.Why);
            StringAssert.Contains("cần Quen thuộc", _tricks.Describe(TrickKind.Jump));
            ReachBond(1);
            Happy();
            Assert.IsFalse(_tricks.Teach(TrickKind.Jump).Refused);
            Assert.IsTrue(_tricks.Teach(TrickKind.Dance).Refused, "Nhảy múa cần Thương lắm");
        }

        [Test]
        public void Teach_MoodAndHunger_ChangeChance()
        {
            Happy();
            Assert.AreEqual(_tricks.Config.MaxChance, _tricks.SuccessChance, 1e-4f);
            _f.Pets.SetNeedForDebug(NeedType.Mood, 0f);
            _f.Pets.SetNeedForDebug(NeedType.Satiety, 10f);
            Assert.AreEqual(0.35f, _tricks.SuccessChance, 1e-4f, "buồn + đói: khó học");
            _f.Pets.SetNeedForDebug(NeedType.Mood, 50f);
            _f.Pets.SetNeedForDebug(NeedType.Satiety, 80f);
            Assert.AreEqual(0.75f, _tricks.SuccessChance, 1e-4f);
        }

        [Test]
        public void Teach_SadHungryPet_LearnsSlowly_FailsDontCount()
        {
            int lessons = 0, ok = 0;
            while (!_tricks.Knows(TrickKind.Spin) && lessons < 60)
            {
                NewLessonDayIfNeeded();
                _f.Pets.SetNeedForDebug(NeedType.Mood, 0f);
                _f.Pets.SetNeedForDebug(NeedType.Satiety, 10f);
                _f.Pets.SetNeedForDebug(NeedType.Energy, 100f);
                TrickAttempt r = _tricks.Teach(TrickKind.Spin);
                Assert.IsFalse(r.Refused, r.Why);
                lessons++;
                if (r.Success) ok++;
                if (!_tricks.Knows(TrickKind.Spin)) Assert.AreEqual(ok, _tricks.Reps(TrickKind.Spin), "làm hỏng: không tính");
            }
            Assert.IsTrue(_tricks.Knows(TrickKind.Spin));
            Assert.AreEqual(_tricks.Config.RepsToLearn, ok);
            Assert.That(lessons, Is.InRange(9, 40), "buồn + đói: học chậm hơn hẳn (vui: ~5-6 lượt)");
        }

        [Test]
        public void Teach_LimitedLessonsPerDay_AndRefusesWhenTiredOrAsleep()
        {
            for (int i = 0; i < _tricks.Config.LessonsPerDay; i++)
            {
                _f.Pets.SetNeedForDebug(NeedType.Mood, 0f);   // buồn: học chậm, chưa thuộc ngay
                _f.Pets.SetNeedForDebug(NeedType.Energy, 100f);
                TrickKind k = i % 2 == 0 ? TrickKind.Sit : TrickKind.Spin;
                if (_tricks.Knows(k)) k = k == TrickKind.Sit ? TrickKind.Spin : TrickKind.Sit;
                Assert.IsFalse(_tricks.Teach(k).Refused, "lượt " + i);
            }
            Assert.AreEqual(0, _tricks.LessonsLeftToday);
            TrickAttempt r = _tricks.Teach(TrickKind.Spin);
            Assert.IsTrue(r.Refused);
            StringAssert.Contains("mai", r.Why);
            _f.Time.Advance(TimeSpan.FromDays(1));
            Assert.AreEqual(_tricks.Config.LessonsPerDay, _tricks.LessonsLeftToday);
            _f.Pets.SetNeedForDebug(NeedType.Energy, 5f);
            StringAssert.Contains("mệt", _tricks.Teach(TrickKind.Spin).Why);
            _f.Pets.SetNeedForDebug(NeedType.Energy, 100f);
            _f.Pets.SetSleeping(true);
            StringAssert.Contains("ngủ", _tricks.Teach(TrickKind.Spin).Why);
        }

        [Test]
        public void Teach_SpendsEnergy()
        {
            Happy();
            float e = _f.Pets.Current.Needs.Energy;
            _tricks.Teach(TrickKind.Sit);
            Assert.AreEqual(e - _tricks.Config.LessonEnergy, _f.Pets.Current.Needs.Energy, 0.05f);
        }

        [Test]
        public void Perform_KnownTrick_RewardEveryGap()
        {
            Assert.IsTrue(_tricks.Perform(TrickKind.Sit).Refused, "chưa thuộc");
            TeachUntilLearned(TrickKind.Sit);
            float pts = _bond.Points;
            _f.Pets.SetNeedForDebug(NeedType.Mood, 50f);
            TrickAttempt a = _tricks.Perform(TrickKind.Sit);
            Assert.IsTrue(a.Success);
            Assert.IsTrue(a.Rewarded);
            Assert.AreEqual(50f + _tricks.Config.PerformMood, _f.Pets.Current.Needs.Mood, 0.1f);
            Assert.AreEqual(pts + 2f, _bond.Points, 1e-3f);
            TrickAttempt b = _tricks.Perform(TrickKind.Sit);
            Assert.IsTrue(b.Success, "bảo là bé làm");
            Assert.IsFalse(b.Rewarded, "liền tay: không cộng thêm");
            _f.Time.Advance(TimeSpan.FromSeconds(_tricks.Config.PerformGapSeconds));
            Assert.IsTrue(_tricks.Perform(TrickKind.Sit).Rewarded);
            int performed = 0;
            foreach (object o in _events)
                if (o is TrickDone d && d.Performed) performed++;
            Assert.AreEqual(3, performed);
        }

        [Test]
        public void Spontaneous_OnlyWhenCloseAndHappy()
        {
            TeachUntilLearned(TrickKind.Sit);
            TeachUntilLearned(TrickKind.Spin);
            Happy();
            Assert.IsNull(_tricks.Spontaneous(0.01), "chưa đủ Thương lắm");
            ReachBond(4);
            Assert.AreEqual(TrickKind.Sit, _tricks.Spontaneous(0.01));
            Assert.AreEqual(TrickKind.Spin, _tricks.Spontaneous(0.2));
            Assert.IsNull(_tricks.Spontaneous(0.5), "không phải lúc nào cũng làm");
            _f.Pets.SetNeedForDebug(NeedType.Mood, 40f);
            Assert.IsNull(_tricks.Spontaneous(0.01), "bé đang buồn");
        }

        [Test]
        public void Ultimate_ByFourTricks_WithoutFighting()
        {
            PetData pet = _f.Pets.Current;
            _f.Pets.AgeForDebug(31);
            PetGrowth g = pet.Growth;
            g.Stage = EvolutionStage.Adult;
            g.Form = AdultForm.Light;
            g.CareHours.Clear();
            for (int i = 0; i < 168; i++) g.CareHours.Add(100f);
            EvolutionConfig c = _f.Pets.Config.Evolution;
            Assert.AreEqual(0, g.LearnedSkills, "chưa đấu trận nào");
            Assert.IsFalse(EvolutionRules.CanUltimate(pet, _f.Time.UtcNow, c));
            ReachBond(2);
            TeachUntilLearned(TrickKind.Sit);
            TeachUntilLearned(TrickKind.Spin);
            TeachUntilLearned(TrickKind.Jump);
            Assert.IsFalse(_tricks.EnoughForUltimate);
            Assert.IsFalse(EvolutionRules.CanUltimate(pet, _f.Time.UtcNow, c), "3 trò: chưa đủ");
            TeachUntilLearned(TrickKind.Roll);
            Assert.IsTrue(_tricks.EnoughForUltimate);
            Assert.IsTrue(EvolutionRules.CanUltimate(pet, _f.Time.UtcNow, c), "4 trò = thay cho 4 chiêu");
            var evolved = new List<PetEvolved>();
            _f.Bus.Subscribe<PetEvolved>(e => evolved.Add(e));
            Happy();
            _f.Time.Advance(TimeSpan.FromMinutes(10));
            _f.Pets.Tick();
            Assert.IsTrue(_f.Evo.Evolve(), "đủ điều kiện: vào kén, chạm thì lên");
            Assert.AreEqual(EvolutionStage.Ultimate, pet.Growth.Stage);
            Assert.AreEqual(1, evolved.Count);
        }

        [Test]
        public void LearnAllForDebug_OnlyUnlocked()
        {
            _tricks.LearnAllForDebug();
            Assert.AreEqual(2, _tricks.LearnedCount, "Mới quen: chỉ Ngồi + Xoay vòng");
            ReachBond(5);
            _tricks.LearnAllForDebug();
            Assert.AreEqual(6, _tricks.LearnedCount);
            Assert.AreEqual(6, _tricks.Known.Count);
        }
    }
}
