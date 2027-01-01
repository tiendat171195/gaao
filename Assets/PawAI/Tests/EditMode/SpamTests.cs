using System;
using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Economy;
using PawAI.Garden;
using PawAI.Online;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>
    /// GDD G102 (Dat 02/01: "Kiểm tra mọi thứ có thể spam rồi chặn"): giờ lớn của tháp / săn trả theo từng sao, mỗi sao 1 lần; các chỗ làm đi làm lại
    /// để lấy thưởng khác đều có chốt chặn, tắt mở game không lách được.
    /// </summary>
    public class SpamTests
    {
        private GardenFixture _f;
        private GameConfig _cfg;
        private GrowthService _growth;
        private EconomyService _eco;
        private TowerService _tower;
        private AdventureService _hunt;
        private RankService _rank;
        private List<GrowthGained> _shown;

        [SetUp]
        public void SetUp()
        {
            TowerBook.Rebuild();
            _cfg = GameConfig.CreateDefault();
            Open(new GardenFixture());
        }

        [TearDown]
        public void Close() => _growth.Dispose();

        private void Open(GardenFixture f)
        {
            _growth?.Dispose();
            _f = f;
            _shown = new List<GrowthGained>();
            _f.Bus.Subscribe<GrowthGained>(_shown.Add);
            _growth = new GrowthService(_f.Evo, _f.Bus, _cfg);
            _eco = new EconomyService(_f.Pets, new MockAdService(), _f.Time, _f.Bus, _cfg);
            _tower = new TowerService(_f.Pets, _f.Evo, _f.Health, _eco, _f.Bus);
            _hunt = new AdventureService(_f.Pets, _f.Evo, _f.Health, _eco, _f.Bus);
            _rank = new RankService(_f.Pets, _f.Time, _f.Bus, _cfg, _eco);
        }

        private void Reopen() => Open(new GardenFixture(9, _f.Save, _f.Time));

        private double Bonus(Action act)
        {
            double before = _f.Evo.BonusHoursLeftToday;
            act();
            return Math.Round((before - _f.Evo.BonusHoursLeftToday) * 60.0, 6);
        }

        /// <summary>Thắng tầng 1 được đúng `stars` sao (1 sao: còn ít máu + chậm).</summary>
        private TowerResult Tower(int stars, int floor = 1)
        {
            TowerResult r = _tower.Complete(floor, stars > 0, stars >= 2 ? 1f : 0.1f, stars >= 3 ? 5f : 900f, true);
            Assert.AreEqual(stars, r.Stars);
            return r;
        }

        private AdventureResult Hunt(int stars, int stage = 0) =>
            _hunt.Complete(stage, stars > 0, stars >= 3 ? 1f : stars == 2 ? _hunt.Config.TwoStarHp : 0.05f);

        // ------------------------------------------------------------------ sao

        [Test]
        public void Tower_PaysEachStarOnce_LikeDatSaid()
        {
            Assert.AreEqual(30, _tower.GrowthLeft(1));
            Assert.AreEqual(10, Bonus(() => Assert.AreEqual(10, Tower(1).Growth, 1e-6)), "màn 1 được 1 sao: 10 phút");
            Assert.AreEqual(0, Bonus(() => Tower(1)), "đánh lại vẫn 1 sao: không có gì");
            Assert.AreEqual(20, Bonus(() => Assert.AreEqual(20, Tower(3).Growth, 1e-6)), "đánh lại được 3 sao: thêm 20 phút");
            Assert.AreEqual(0, _tower.GrowthLeft(1));
            int coins = _eco.Coins;
            for (int i = 0; i < 30; i++) Assert.AreEqual(0, Bonus(() => Tower(3)));
            Assert.AreEqual(coins, _eco.Coins, "hết sao mới thì cũng hết Coin");
            Assert.AreEqual(2, _shown.Count, "chữ \"+N phút lớn\" chỉ hiện 2 lần thật sự được cộng");
        }

        [Test]
        public void Tower_LoseOrQuit_GivesNothing()
        {
            for (int i = 0; i < 30; i++)
                Assert.AreEqual(0, Bonus(() =>
                {
                    Tower(0);
                    _f.Bus.Publish(new BattleEnded(1, false, true, true));
                }));
            Assert.AreEqual(0, Bonus(() => _f.Bus.Publish(new BattleEnded(1, true, false, true))), "thắng tháp không tính thêm là 1 buổi tập");
        }

        [Test]
        public void Hunt_PaysEachStarOnce_SameTotalAsBefore()
        {
            Assert.AreEqual(15, Bonus(() => Hunt(1)));
            Assert.AreEqual(10, Bonus(() => Hunt(2)));
            Assert.AreEqual(10, Bonus(() => Hunt(3)));
            for (int i = 0; i < 20; i++) Assert.AreEqual(0, Bonus(() => Hunt(3)));
            Assert.AreEqual(35, Bonus(() => Hunt(3, 1)), "3 sao ngay lần đầu = 25 + 10 như trước");
            Assert.AreEqual(0, Bonus(() => _f.Bus.Publish(new BattleEnded(3, true))));
        }

        [Test]
        public void Stars_SurviveReopen()
        {
            Tower(1);
            Hunt(2);
            Reopen();
            Assert.AreEqual(0, Bonus(() => Tower(1)));
            Assert.AreEqual(0, Bonus(() => Hunt(2)));
            Assert.AreEqual(20, Bonus(() => Tower(3)));
            Assert.AreEqual(10, Bonus(() => Hunt(3)));
        }

        [Test]
        public void OldSave_StarsAlreadyThere_CountAsPaid()
        {
            _f.Pets.Adventure.Layout = 2;
            _f.Pets.Tower.Stars.AddRange(new[] { 2, 3 });
            _f.Pets.Adventure.Stars.AddRange(new[] { 3, 1 });
            Assert.IsNull(_f.Pets.Current.Growth.TowerStarsPaid);
            Assert.AreEqual(10, _tower.GrowthLeft(1));
            Assert.AreEqual(10, Bonus(() => Tower(3)), "tầng 1 đang 2 sao: chỉ còn sao thứ 3");
            Assert.AreEqual(0, Bonus(() => Tower(3, 2)));
            Assert.AreEqual(0, Bonus(() => Hunt(3)));
            Assert.AreEqual(20, Bonus(() => Hunt(3, 1)));
        }

        [Test]
        public void StarsOverDailyCap_AreKeptForAnotherDay()
        {
            _f.Evo.AddGrowth(GrowthSource.Walk, 8 * 60 - 15);   // hôm nay chỉ còn 15 phút
            TowerResult r = Tower(3);
            Assert.AreEqual(10, r.Growth, 1e-6, "vừa 1 sao, không trả nửa sao");
            Assert.AreEqual(20, r.GrowthLeft, 1e-6);
            _f.Evo.AddGrowth(GrowthSource.Walk, 5);
            Assert.AreEqual(0, Tower(3).Growth);
            Assert.IsTrue(_shown[_shown.Count - 1].CapReached);
            _f.Time.Advance(TimeSpan.FromDays(1));
            foreach (NeedType t in new[] { NeedType.Satiety, NeedType.Energy, NeedType.Mood }) _f.Pets.Care(t, 100f);
            Assert.AreEqual(20, Bonus(() => Tower(3)), "hôm sau thắng lại thì nhận nốt");
            Assert.AreEqual(0, _tower.GrowthLeft(1));
        }

        // ------------------------------------------------------------------ các chỗ khác

        [Test]
        public void Training_OnlyWins_AndCappedPerDay()
        {
            Assert.AreEqual(0, Bonus(() => _f.Bus.Publish(new BattleEnded(1, false))), "thua đấu tập");
            Assert.AreEqual(0, Bonus(() => _f.Bus.Publish(new BattleEnded(1, false, true))), "bỏ cuộc");
            Assert.AreEqual(20, Bonus(() => _f.Bus.Publish(new BattleEnded(1, true))));
            double sum = 0;
            for (int i = 0; i < 10; i++) sum += Bonus(() => _f.Bus.Publish(new CareDone(CareKind.Workout, CareResult.Ok, null)));
            Assert.AreEqual(40, sum, 1e-6, "hình nộm + đấu tập cộng lại 60 phút / ngày");
            _f.Time.Advance(TimeSpan.FromDays(1));
            Assert.AreEqual(20, Bonus(() => _f.Bus.Publish(new BattleEnded(1, true))), "hôm sau tính lại");
        }

        [Test]
        public void Pvp_CoinsForFirstWinsOfTheDay_EloStillCounts()
        {
            int per = _cfg.Economy.PvpWinCoins, max = _cfg.Economy.PvpPaidWinsPerDay;
            _rank.ApplyMatch(1000, BattleOutcome.Win1);
            Assert.AreEqual(max, _rank.PaidWinsLeft, "thua không mất lượt");
            int start = _eco.Coins;
            for (int i = 0; i < 3; i++) Assert.AreEqual(per, _rank.ApplyMatch(1000, BattleOutcome.Win0).CoinsWon);
            Reopen();
            for (int i = 3; i < max; i++) Assert.AreEqual(per, _rank.ApplyMatch(1000, BattleOutcome.Win0).CoinsWon);
            RankResult r = _rank.ApplyMatch(1000, BattleOutcome.Win0);
            Assert.AreEqual(0, r.CoinsWon);
            Assert.IsTrue(r.CoinsCapped);
            Assert.Greater(r.Delta, 0, "Elo vẫn lên");
            var server = new RankData { Elo = 1200, Season = _rank.Season };
            Assert.AreEqual(0, _rank.ApplyServerMatch(server, 1190, per).CoinsWon, "trận qua máy chủ cùng 1 hạn mức");
            Assert.AreEqual(start + max * per, _eco.Coins);
            _f.Time.Advance(TimeSpan.FromDays(1));
            Assert.AreEqual(per, _rank.ApplyServerMatch(server, 1190, per).CoinsWon, "ngày mới có lại");
        }

        [Test]
        public void Bench_Cooldown_SurvivesReopen()
        {
            _f.Pets.Spend(NeedType.Energy, 60f);
            _f.Care.RestOnBench();
            float e = _f.Pets.Current.Needs.Energy;
            for (int i = 0; i < 5; i++)
            {
                _f.Pets.Save();
                Reopen();
                _f.Care.RestOnBench();
            }
            Assert.AreEqual(e, _f.Pets.Current.Needs.Energy, 1e-3f, "tắt mở game không hồi sức lại ngay");
            _f.Time.Advance(TimeSpan.FromMinutes(_f.Cfg.BenchRestCooldownMinutes + 1));
            _f.Pets.Tick();
            e = _f.Pets.Current.Needs.Energy;
            _f.Care.RestOnBench();
            Assert.Greater(_f.Pets.Current.Needs.Energy, e);
        }
    }
}
