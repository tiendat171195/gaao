using System;
using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Phiên đấu ở sân tập: Mode Huấn luyện (học chiêu) + Đấu Bot (Phase 3.2).</summary>
    public class BattleSessionTests
    {
        private static readonly DateTime T0 = new DateTime(2026, 11, 26, 8, 0, 0, DateTimeKind.Utc);
        private ManualTimeProvider _time;
        private EventBus _bus;
        private GameConfig _cfg;
        private PetService _pets;
        private HealthService _health;
        private EvolutionService _evo;

        [SetUp]
        public void SetUp()
        {
            _time = new ManualTimeProvider(T0);
            _bus = new EventBus();
            _cfg = GameConfig.CreateDefault();
            _pets = new PetService(_time, new SeededRandom(31), new InMemorySaveService(new NewtonsoftSerializer()), _bus, _cfg);
            _pets.LoadOrCreate("Kem");
            _health = new HealthService(_pets, _time, _cfg);
            _evo = new EvolutionService(_pets, _health, _time, _bus, _cfg);
        }

        private static SwipeResult S(SwipeKind k) => new SwipeResult { Kind = k, Quality = 1f };

        private BattleSession Training() => new BattleSession(BattleMode.Training, BotLevel.Easy, _pets, _evo, 5);

        /// <summary>Cho bé lớn tới `days` ngày lớn (giờ lớn), chạm kén cho lên hết các giai đoạn đã đủ.</summary>
        private void GrowTo(double days)
        {
            _evo.AddGrowthHoursForDebug(days * 24 - _evo.GrowthHours);
            _time.Advance(TimeSpan.FromHours(2));
            _pets.Tick();
            while (_evo.Evolve()) { }
            foreach (NeedType t in new[] { NeedType.Satiety, NeedType.Hygiene, NeedType.Energy, NeedType.Mood }) _pets.SetNeedForDebug(t, 100f);
        }

        [Test]
        public void CanStart_OnlyWhenHealthyAndAwake()
        {
            Assert.IsTrue(BattleSession.CanStart(_pets, _health, out _));
            _pets.SetSleeping(true);
            Assert.IsFalse(BattleSession.CanStart(_pets, _health, out _));
            _pets.SetSleeping(false);
            _pets.SetNeglectForDebug(80);
            Assert.IsFalse(BattleSession.CanStart(_pets, _health, out string reason));
            StringAssert.Contains("ốm", reason);
        }

        [Test]
        public void Training_WrongSwipe_IsNotPunished()
        {
            BattleSession s = Training();
            var notes = new List<SessionNote>();
            Assert.IsFalse(s.PlayerSwipe(SwipeResult.Wrong("không rõ hình"), null, notes));
            Assert.AreEqual(SessionNoteKind.Retry, notes[0].Kind);
            Assert.IsTrue(s.PlayerSwipe(S(SwipeKind.Horizontal)), "vuốt lại được ngay, không bị hở 1 giây");
        }

        [Test]
        public void Training_TenCorrectSwipes_LearnsSkill_ThenNextLesson()
        {
            BattleSession s = Training();
            Assert.AreEqual(0, s.Lesson, "học chiêu ngang trước");
            var notes = new List<SessionNote>();
            Assert.IsTrue(s.PlayerSwipe(S(SwipeKind.Up)));
            Assert.AreEqual(0, _evo.SkillProgress(0), "vuốt sai chiêu đang học thì không tính");
            s.Advance(1.5f);
            for (int i = 0; i < 60 && !_evo.IsLearned(0); i++)
            {
                s.PlayerSwipe(S(SwipeKind.Horizontal), null, notes);
                s.Advance(1.2f);
            }
            Assert.IsTrue(_evo.IsLearned(0));
            Assert.AreEqual(_cfg.Evolution.PracticeToLearn, _evo.SkillProgress(0));
            Assert.IsTrue(notes.Exists(n => n.Kind == SessionNoteKind.Learned && n.Skill == 0));
            Assert.AreEqual(1, s.Lesson, "chuyển sang học chiêu lên");
            Assert.Contains(0, s.Result.Learned);
            Assert.AreEqual(1, _pets.Current.Growth.LearnedSkills);
        }

        [Test]
        public void Training_SlowsDown_WhenDummyAttacks()
        {
            BattleSession s = Training();
            bool slow = false;
            var notes = new List<SessionNote>();
            for (int i = 0; i < 600 && !slow; i++)
            {
                s.Advance(0.05f, null, notes);
                slow = s.SlowMo;
            }
            Assert.IsTrue(slow, "hình nộm vung đòn thì chậm lại");
            Assert.AreEqual(0.3f, s.TimeScale, 1e-4f);
            Assert.IsTrue(notes.Exists(n => n.Kind == SessionNoteKind.GuardHint), "gợi ý vuốt xuống để đỡ");
        }

        [Test]
        public void BotFight_HitsGivePoints_WinGivesBonus_CostsEnergy()
        {
            float energy = _pets.Current.Needs.Energy;
            var s = new BattleSession(BattleMode.BotFight, BotLevel.Easy, _pets, _evo, 8);
            for (int i = 0; i < 2000 && !s.IsOver; i++)
            {
                s.PlayerSwipe(S(i % 2 == 0 ? SwipeKind.Horizontal : SwipeKind.Up));
                s.Advance(0.1f);
            }
            Assert.IsTrue(s.IsOver);
            Assert.IsTrue(s.Result.PlayerWon, "thú đánh liên tục thắng hình nộm Dễ");
            Assert.Greater(s.Result.Gained.Speed, 0f, "đòn ngang trúng => Tốc độ");
            Assert.GreaterOrEqual(s.Result.Gained.Strength, new BattleSessionConfig().WinStrength[0], "thắng được thêm Sức mạnh");
            Assert.AreEqual(energy - new BattleSessionConfig().FightEnergyCost, _pets.Current.Needs.Energy, 0.01f);
        }

        [Test]
        public void Ultimate_NeedsRage_InRealFight_ButNotInTraining()
        {
            GrowTo(_cfg.Evolution.AdultAtDays + 0.5);   // Tuyệt chiêu mở từ Adult (Phase 11)
            Assert.AreEqual(EvolutionStage.Adult, _evo.Stage);
            var fight = new BattleSession(BattleMode.BotFight, BotLevel.Easy, _pets, _evo, 4);
            var ev = new List<BattleEvent>();
            Assert.IsFalse(fight.PlayerSwipe(S(SwipeKind.Z), ev));
            Assert.IsTrue(ev.Exists(e => e.Kind == BattleEventKind.RageLow), "báo chưa đầy Nộ");
            Assert.IsTrue(Training().PlayerSwipe(S(SwipeKind.Z)), "huấn luyện: Z không cần Nộ");
        }

        [Test]
        public void SkillsUnlockWithEvolution_BabyOnlyBasic_ElementOnlyAfterEvolvingIntoIt()
        {
            var baby = new BattleSession(BattleMode.BotFight, BotLevel.Easy, _pets, _evo, 4);
            var ev = new List<BattleEvent>();
            Assert.IsFalse(baby.PlayerSwipe(S(SwipeKind.V), ev), "Baby chưa có chiêu hệ");
            Assert.IsTrue(ev.Exists(e => e.Kind == BattleEventKind.Locked && e.Move == MoveKind.Special));
            Assert.IsFalse(baby.PlayerSwipe(S(SwipeKind.Z), ev), "Baby chưa có Tuyệt chiêu");
            Assert.IsTrue(baby.PlayerSwipe(S(SwipeKind.Horizontal)), "cắn / húc / đỡ thì lúc nào cũng có");
            Assert.AreEqual(0, Training().Lesson, "huấn luyện Baby chỉ dạy chiêu đã mở");

            GrowTo(_cfg.Evolution.ChildAtDays + 0.5);
            Assert.AreEqual(EvolutionStage.Child, _evo.Stage);
            BattleKit child = BattleSession.KitOf(_evo);
            Assert.AreEqual(1, child.SpecialLevel, "Child: Chiêu riêng (V)");
            Assert.AreNotEqual(AdultForm.None, _evo.LeaningForm, "bé đang nghiêng tới 1 hệ...");
            Assert.AreEqual(BattleElement.None, child.Element, "...nhưng chưa tiến hóa vào hệ thì chưa có chiêu hệ (Dat 16/12)");
            Assert.IsFalse(child.ElementGuard);
            Assert.IsFalse(child.HasUltimate);
            var c = new BattleSession(BattleMode.BotFight, BotLevel.Easy, _pets, _evo, 4);
            Assert.IsTrue(c.PlayerSwipe(S(SwipeKind.V)), "Child vuốt V ra Chiêu riêng");
            Assert.AreEqual("Chiêu riêng", c.Sim.SpecOf(0, MoveKind.Special).Name, "chiêu không hệ");
            Assert.IsNull(HuntSkills.Defense(child), "săn: chưa có thủ hệ");
            SkillBookEntry v = SkillBook.Moves(child, null, null, 3).Find(e => e.Move == MoveKind.Special);
            Assert.IsTrue(v.Unlocked, "sổ chiêu: Chiêu riêng đã mở ở Child");
            Assert.IsFalse(SkillBook.Moves(child, null, null, 3).Exists(e => e.Move == MoveKind.Special2), "sổ chiêu: chưa có ô chiêu hệ 2");
            Assert.AreEqual(BattleElement.None, HuntSpecies.Melee(child).Element, "săn: đòn cào chưa mang hệ");

            GrowTo(_cfg.Evolution.TeenAtDays + 0.5);
            BattleKit teen = BattleSession.KitOf(_evo);
            Assert.AreEqual(BattleElement.None, teen.Element, "Teen vẫn chưa có hệ");
            Assert.IsFalse(teen.ElementGuard, "Teen: chưa có thế thủ hệ");
            Assert.IsFalse(teen.HasSpecial2);
            GrowTo(_cfg.Evolution.AdultAtDays + 0.5);
            BattleKit adult = BattleSession.KitOf(_evo);
            Assert.AreEqual((int)_evo.Form, (int)adult.Element, "Adult: hệ đã chốt");
            Assert.AreNotEqual(BattleElement.None, adult.Element);
            Assert.IsTrue(adult.ElementGuard && adult.HasSpecial2 && adult.HasSpecial3, "tiến hóa vào hệ: mở cả 3 chiêu hệ + thế thủ hệ");
            Assert.AreEqual(adult.Element, HuntSpecies.Melee(adult).Element, "săn: đòn cào mang hệ");
            Assert.AreEqual(2, adult.SpecialLevel, "Adult: chiêu riêng cấp 2");
            Assert.AreEqual(1, adult.UltimateLevel);
        }

        [Test]
        public void DebugElement_OverridesLocalKitOnly_KeepsStage()
        {
            GrowTo(_cfg.Evolution.ChildAtDays + 0.5);
            try
            {
                BattleSession.DebugElement = BattleElement.Water;
                BattleKit k = BattleSession.KitOf(_evo);
                Assert.AreEqual(BattleElement.Water, k.Element, "bảng DEV: thử chiêu hệ Nước");
                Assert.AreEqual(1, k.Stage, "giai đoạn vẫn theo bé thật (Child chưa có Tuyệt chiêu)");
                var s = new BattleSession(BattleMode.BotFight, BotLevel.Easy, _pets, _evo, 4);
                Assert.AreEqual("Vuốt Bọt Nước", s.Sim.SpecOf(BattleSession.PlayerSide, MoveKind.Special).Name, "mèo hệ Nước: chiêu Mèo Thủy Nguyệt");
            }
            finally
            {
                BattleSession.DebugElement = null;
            }
            Assert.AreEqual(BattleElement.None, BattleSession.KitOf(_evo).Element, "tắt ép hệ: về dáng thật (Child chưa có hệ)");
        }

        [Test]
        public void Training_BufferedSwipe_CountsAsPractice()
        {
            BattleSession s = Training();
            Assert.IsTrue(s.PlayerSwipe(S(SwipeKind.Horizontal)));
            Assert.AreEqual(1, _evo.SkillProgress(0));
            s.Advance(0.4f);   // huấn luyện chạy 0,75× => ~0,3 giây trận: còn ~0,3 giây hồi chiêu
            var notes = new List<SessionNote>();
            Assert.IsTrue(s.PlayerSwipe(S(SwipeKind.Horizontal), null, notes), "giữ trong bộ đệm");
            Assert.AreEqual(1, _evo.SkillProgress(0), "chưa ra đòn thì chưa tính");
            s.Advance(1f, null, notes);
            Assert.AreEqual(2, _evo.SkillProgress(0), "ra đòn từ bộ đệm vẫn tính 1 lần tập");
            Assert.IsTrue(notes.Exists(n => n.Kind == SessionNoteKind.Practiced));
        }

        [Test]
        public void BotFight_Quit_IsALoss()
        {
            var s = new BattleSession(BattleMode.BotFight, BotLevel.Hard, _pets, _evo, 2);
            s.Advance(1f);
            s.Quit();
            Assert.IsTrue(s.IsOver);
            Assert.IsFalse(s.Result.PlayerWon);
        }

        [Test]
        public void LearnedSkill_HitsHarder()
        {
            float before = new BattleSession(BattleMode.BotFight, BotLevel.Normal, _pets, _evo, 1).Sim.BaseDamage(0, MoveKind.Heavy, 1f);
            for (int i = 0; i < _cfg.Evolution.PracticeToLearn; i++) _evo.PracticeSkill(1);
            float after = new BattleSession(BattleMode.BotFight, BotLevel.Normal, _pets, _evo, 1).Sim.BaseDamage(0, MoveKind.Heavy, 1f);
            Assert.AreEqual(before / new BattleConfig().UnlearnedFactor, after, 1e-3f);
        }

        [Test]
        public void BotStats_ScaleWithPetAndLevel()
        {
            PetStats me = _evo.Stats;
            var easy = new BattleSession(BattleMode.BotFight, BotLevel.Easy, _pets, _evo, 1);
            var hard = new BattleSession(BattleMode.BotFight, BotLevel.Hard, _pets, _evo, 1);
            Assert.AreEqual(me.Atk * 0.7f, easy.Sim.Fighters[1].Stats.Atk, 1e-3f);
            Assert.AreEqual(me.Atk * 1.25f, hard.Sim.Fighters[1].Stats.Atk, 1e-3f);
            float speciesHp = SpeciesCatalog.Of(_pets.Current.Dna).Stats.Hp;   // Phase 19: chỉ số trong trận nhân hệ số loài (hình nộm không theo loài)
            Assert.AreEqual(me.Hp * new BattleConfig().HpScale * speciesHp, easy.Sim.Fighters[0].Stats.Hp, 1e-3f, "thú đấu bằng chỉ số thật (máu trong trận × HpScale × loài)");
        }
    }
}
