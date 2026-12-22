using System;
using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Leo tháp (G53): mở tầng, sao, Coin lần đầu / sao mới / thử thách / đánh lại có giới hạn ngày, rương boss + danh hiệu, rương sao, lưu.</summary>
    public class TowerServiceTests
    {
        private sealed class TestWallet : ICoinWallet
        {
            public int Coins { get; private set; }
            public void Add(int amount, string reason) => Coins += amount;

            public bool TrySpend(int amount, string reason)
            {
                if (amount > Coins) return false;
                Coins -= amount;
                return true;
            }
        }

        private static readonly DateTime T0 = new DateTime(2026, 12, 15, 8, 0, 0, DateTimeKind.Utc);
        private ManualTimeProvider _time;
        private EventBus _bus;
        private GameConfig _cfg;
        private InMemorySaveService _save;
        private PetService _pets;
        private HealthService _health;
        private EvolutionService _evo;
        private TestWallet _wallet;
        private TowerService _tower;

        [SetUp]
        public void SetUp()
        {
            TowerBook.Rebuild();
            _time = new ManualTimeProvider(T0);
            _bus = new EventBus();
            _cfg = GameConfig.CreateDefault();
            _save = new InMemorySaveService(new NewtonsoftSerializer());
            _pets = new PetService(_time, new SeededRandom(31), _save, _bus, _cfg);
            _pets.LoadOrCreate("Kem");
            _health = new HealthService(_pets, _time, _cfg);
            _evo = new EvolutionService(_pets, _health, _time, _bus, _cfg);
            _wallet = new TestWallet();
            _tower = new TowerService(_pets, _evo, _health, _wallet, _time, _bus, utc => utc);
        }

        [Test]
        public void OnlyFirstFloorOpen_NextOpensAfterWin()
        {
            Assert.IsTrue(_tower.IsUnlocked(1));
            Assert.IsFalse(_tower.IsUnlocked(2));
            Assert.IsTrue(_tower.CanStart(1, out _));
            Assert.IsFalse(_tower.CanStart(2, out string why));
            StringAssert.Contains("chưa mở", why);
            Assert.AreEqual(1, _tower.NextFloor);

            TowerResult lost = _tower.Complete(1, false, 0f, 60f, false);
            Assert.AreEqual(0, lost.Stars);
            Assert.AreEqual(0, _wallet.Coins, "thua không có Coin");
            Assert.IsFalse(_tower.IsUnlocked(2));
            Assert.AreEqual(1, _pets.Tower.Losses);

            TowerResult won = _tower.Complete(1, true, 0.3f, 80f, false);
            Assert.AreEqual(1, won.Stars, "thắng sát nút, chậm: 1 sao");
            Assert.IsTrue(won.FirstClear);
            Assert.AreEqual(2, won.Next);
            Assert.IsTrue(_tower.IsUnlocked(2));
            Assert.AreEqual(1, _tower.Highest);
            Assert.AreEqual(2, _tower.NextFloor);
        }

        [Test]
        public void Stars_WinHpTime()
        {
            TowerFloor f = TowerBook.Get(3);
            Assert.AreEqual(0, TowerService.StarsFor(f, false, 1f, 10f));
            Assert.AreEqual(1, TowerService.StarsFor(f, true, 0.2f, f.TimeTarget + 5f));
            Assert.AreEqual(2, TowerService.StarsFor(f, true, 0.6f, f.TimeTarget + 5f));
            Assert.AreEqual(2, TowerService.StarsFor(f, true, 0.2f, f.TimeTarget - 5f));
            Assert.AreEqual(3, TowerService.StarsFor(f, true, 0.6f, f.TimeTarget - 5f));
        }

        [Test]
        public void Coins_FirstClear_NewStars_ThenRepeatCappedPerDay()
        {
            TowerFloor f = TowerBook.Get(1);
            TowerResult a = _tower.Complete(1, true, 0.2f, 100f, false);
            Assert.AreEqual(f.Coins, a.FloorCoins, "lần đầu: Coin tầng");
            Assert.AreEqual(a.Coins, _wallet.Coins);
            TowerResult b = _tower.Complete(1, true, 0.9f, 10f, false);
            Assert.AreEqual(2, b.NewStars);
            Assert.AreEqual((int)Math.Round(2 * _tower.Config.NewStarCoins * f.Coins), b.FloorCoins, "mỗi sao mới thêm 1 phần");
            Assert.IsFalse(b.FirstClear);

            int perRepeat = 1 + 1 / _tower.Config.RepeatPer;
            for (int i = 0; i < _tower.Config.RepeatPerDay; i++)
            {
                TowerResult r = _tower.Complete(1, true, 1f, 10f, false);
                Assert.AreEqual(perRepeat, r.Coins, "đánh lại lần " + (i + 1));
                Assert.IsFalse(r.RepeatCapped);
            }
            Assert.AreEqual(0, _tower.RepeatsLeftToday);
            TowerResult capped = _tower.Complete(1, true, 1f, 10f, false);
            Assert.AreEqual(0, capped.Coins);
            Assert.IsTrue(capped.RepeatCapped, "hết lượt có thưởng hôm nay");
            _time.Advance(TimeSpan.FromDays(1));
            Assert.AreEqual(_tower.Config.RepeatPerDay, _tower.RepeatsLeftToday, "qua ngày: lượt mới");
            Assert.AreEqual(perRepeat, _tower.Complete(1, true, 1f, 10f, false).Coins);
        }

        [Test]
        public void TrialFloor_BonusOnce_WhenConditionMet()
        {
            TowerFloor fast = TowerBook.Get(7);
            Assert.AreEqual(TowerTrial.Fast, fast.Trial);
            for (int n = 1; n <= 6; n++) _tower.Complete(n, true, 1f, 10f, false);
            TowerResult slow = _tower.Complete(7, true, 1f, _tower.Config.TrialFastSeconds + 5f, false);
            Assert.IsFalse(slow.TrialMet, "thắng chậm: chưa đạt thử thách");
            Assert.AreEqual(0, slow.TrialCoins);
            Assert.IsTrue(_tower.IsUnlocked(8), "vẫn qua tầng");
            TowerResult quick = _tower.Complete(7, true, 1f, 20f, false);
            Assert.IsTrue(quick.TrialMet && quick.TrialNew);
            Assert.AreEqual((int)Math.Round(_tower.Config.TrialCoins * fast.Coins), quick.TrialCoins);
            Assert.IsTrue(_tower.TrialDone(7));
            TowerResult again = _tower.Complete(7, true, 1f, 20f, false);
            Assert.IsTrue(again.TrialMet);
            Assert.IsFalse(again.TrialNew);
            Assert.AreEqual(0, again.TrialCoins, "thưởng thử thách 1 lần");

            Assert.IsTrue(TowerService.TrialMet(new TowerFloor { Trial = TowerTrial.NoGuard }, true, 0.1f, 80f, false));
            Assert.IsFalse(TowerService.TrialMet(new TowerFloor { Trial = TowerTrial.NoGuard }, true, 1f, 10f, true), "đã bật khiên");
            Assert.IsFalse(TowerService.TrialMet(new TowerFloor { Trial = TowerTrial.KeepHp }, true, 0.5f, 10f, false));
            Assert.IsFalse(TowerService.TrialMet(new TowerFloor { Trial = TowerTrial.KeepHp }, false, 1f, 10f, false), "thua thì không tính");
        }

        [Test]
        public void Boss_FirstWin_ChestTitleAndNextTheme_StarChestAtThreshold()
        {
            var won = new List<TowerWon>();
            _bus.Subscribe<TowerWon>(e => won.Add(e));
            for (int n = 1; n <= 9; n++) _tower.Complete(n, true, 0.3f, 100f, false);   // 1 sao mỗi tầng
            Assert.IsNull(_tower.Title);
            TowerResult boss = _tower.Complete(10, true, 0.3f, 100f, false);
            Assert.AreEqual(_tower.BossChestCoins(0), boss.BossChest);
            Assert.AreEqual("Kẻ chinh phục Rừng Nấm", boss.Title);
            Assert.AreEqual(1, boss.UnlockedBlock, "mở Hồ Sương Mù");
            Assert.AreEqual("Kẻ chinh phục Rừng Nấm", _tower.Title, "đeo danh hiệu mới");
            Assert.IsTrue(_tower.IsUnlocked(11));
            Assert.AreEqual(0, _tower.Complete(10, true, 0.3f, 100f, false).BossChest, "rương boss 1 lần");
            Assert.AreEqual(0, boss.StarChest, "10 sao: chưa đủ rương sao");
            Assert.AreEqual(11, won.Count, "mỗi trận thắng báo 1 lần (cả lần đánh lại boss)");

            int got = 0;
            for (int n = 1; n <= 10; n++) got += _tower.Complete(n, true, 1f, 1f, false).StarChest;   // lên 3 sao hết
            Assert.AreEqual(_tower.StarChestCoins(0), got, "đủ sao trong khối: rương sao đúng 1 lần");
            Assert.IsTrue(_tower.StarChestTaken(0));
            Assert.AreEqual(30, _tower.BlockStars(0));
            Assert.IsFalse(_tower.SetTitle(1), "chưa hạ boss khối 2 thì chưa đeo được");
        }

        [Test]
        public void Progress_SavedAndReloaded_ResetWhenPetDies_KeepsCoins()
        {
            for (int n = 1; n <= 10; n++) _tower.Complete(n, true, 1f, 10f, false);
            int coins = _wallet.Coins;
            var again = new PetService(_time, new SeededRandom(32), _save, new EventBus(), _cfg);
            again.LoadOrCreate("Kem");
            var health = new HealthService(again, _time, _cfg);
            var t2 = new TowerService(again, new EvolutionService(again, health, _time, new EventBus(), _cfg), health);
            Assert.AreEqual(10, t2.Highest);
            Assert.AreEqual(3, t2.StarsOf(10));
            Assert.IsTrue(t2.BossChestTaken(0));

            _pets.SetNeglectForDebug(_cfg.Health.DeathAfterHours + 1);
            Assert.IsFalse(_pets.HasPet);
            Assert.AreEqual(0, _tower.Highest, "bé mất: leo lại từ tầng 1");
            Assert.IsFalse(_tower.BossChestTaken(0));
            Assert.IsNull(_tower.Title);
            Assert.AreEqual(coins, _wallet.Coins, "Coin giữ nguyên");
            Assert.IsFalse(_tower.CanStart(1, out _), "chưa có bé");
        }

        [Test]
        public void FoeStats_FollowFloorStage_RecommendedPowerRises()
        {
            float prev = 0f;
            for (int b = 0; b < 10; b++)
            {
                float p = _tower.RecommendedPower(b * 10 + 10);
                Assert.Greater(p, prev, "boss khối " + b);
                prev = p;
            }
            PetStats baby = StatsRules.Compute(EvolutionStage.Baby, AdultForm.None, 1f, _cfg.Stats);
            PetStats f1 = _tower.FoeStats(1);
            Assert.AreEqual(baby.Atk * TowerBook.Get(1).StatFactor, f1.Atk, 1e-3f);
            Assert.Less(_tower.RecommendedPower(1), _tower.RecommendedPower(3));   // 1 và 5 (nấm đầu đàn) đều dễ như nhau với bé Baby
            Assert.Less(_tower.RecommendedPower(5), _tower.RecommendedPower(10));
        }

        [Test]
        public void Difficulty_FollowsTheRealOdds_NotJustPower()
        {
            Assert.AreEqual(AdventureDifficulty.Easy, _tower.DifficultyOf(1), "bé mới nở, tầng 1");
            Assert.AreEqual(AdventureDifficulty.VeryHard, _tower.DifficultyOf(6), "bé mới nở, tầng cho bé Child");

            _pets.Current.Growth.Stage = EvolutionStage.Ultimate;
            _pets.Current.Growth.Form = AdultForm.Shadow;
            float mine = _evo.Stats.Power;
            Assert.AreEqual(AdventureDifficulty.Easy, _tower.DifficultyOf(50), "bé lớn hơn trùm 1 giai đoạn");
            Assert.AreEqual(AdventureDifficulty.VeryHard, _tower.DifficultyOf(100), "trùm cuối, dù bé đã Ultimate");
            Assert.Greater(_tower.RecommendedPower(100), mine, "trùm cuối đề nghị cao hơn bé thường");
            for (int n = 81; n <= 100; n++)
                Assert.AreEqual(mine >= _tower.RecommendedPower(n), _tower.DifficultyOf(n) <= AdventureDifficulty.Fair, $"tầng {n}: 2 thanh lực chiến và nhãn nói cùng 1 ý");

            _pets.SetNeglectForDebug(_cfg.Health.SickAfterHours + 1);
            Assert.Less(_evo.Stats.Power, mine, "bé ốm yếu đi");
            Assert.AreEqual(AdventureDifficulty.VeryHard, _tower.DifficultyOf(95), "bé ốm thì tầng hợp sức cũng rất khó");
        }

        [Test]
        public void OldSave_WithoutTower_StartsEmpty()
        {
            _pets.Tower.Stars.Add(2);
            _pets.Save();
            Assert.IsTrue(_save.TryLoad(PetService.SaveKey, out GameSave g));
            g.Tower = null;
            _save.Save(PetService.SaveKey, g);
            var old = new PetService(_time, new SeededRandom(33), _save, new EventBus(), _cfg);
            old.LoadOrCreate("Kem");
            Assert.IsNotNull(old.Tower);
            Assert.AreEqual(0, old.Tower.Stars.Count);
        }
    }
}
