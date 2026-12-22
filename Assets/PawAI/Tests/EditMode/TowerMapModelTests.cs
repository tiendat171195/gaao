using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Garden.Scenery;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Bản đồ tháp (G63): trạng thái tầng, khắc hệ, thưởng ghi trên thẻ đúng số game trả, đủ màu cho 10 chủ đề.</summary>
    public class TowerMapModelTests
    {
        private sealed class Purse : ICoinWallet
        {
            public int Coins { get; private set; }
            public void Add(int amount, string reason) => Coins += amount;
            public bool TrySpend(int amount, string reason) => false;
        }

        private TowerService _tower;

        [SetUp]
        public void SetUp()
        {
            TowerBook.Rebuild();
            var time = new ManualTimeProvider(new DateTime(2026, 12, 22, 8, 0, 0, DateTimeKind.Utc));
            var bus = new EventBus();
            GameConfig cfg = GameConfig.CreateDefault();
            var pets = new PetService(time, new SeededRandom(5), new InMemorySaveService(new NewtonsoftSerializer()), bus, cfg);
            pets.LoadOrCreate("Kem");
            var health = new HealthService(pets, time, cfg);
            _tower = new TowerService(pets, new EvolutionService(pets, health, time, bus, cfg), health, new Purse(), time, bus, utc => utc);
        }

        private void ClearTo(int floor)
        {
            for (int f = _tower.NextFloor; f <= floor; f++) _tower.Complete(f, true, 1f, 5f, false);
        }

        [Test]
        public void States_FollowProgress()
        {
            Assert.AreEqual(TowerNodeState.Current, TowerMapModel.StateOf(_tower, 1));
            Assert.AreEqual(TowerNodeState.Locked, TowerMapModel.StateOf(_tower, 2));
            Assert.IsTrue(TowerMapModel.BlockOpen(_tower, 0));
            Assert.IsFalse(TowerMapModel.BlockOpen(_tower, 1), "khối 2 mở khi hạ trùm tầng 10");

            ClearTo(10);
            Assert.AreEqual(TowerNodeState.Cleared, TowerMapModel.StateOf(_tower, 10));
            Assert.AreEqual(TowerNodeState.Current, TowerMapModel.StateOf(_tower, 11));
            Assert.AreEqual(TowerNodeState.Locked, TowerMapModel.StateOf(_tower, 12));
            Assert.IsTrue(TowerMapModel.BlockOpen(_tower, 1));
            Assert.IsFalse(TowerMapModel.BlockOpen(_tower, 2));
        }

        [Test]
        public void Prizes_AreExactlyWhatTheTowerPays()
        {
            for (int f = 1; f <= TowerConfig.Floors; f++)
            {
                Dictionary<TowerPrizeKind, TowerPrize> p = TowerMapModel.Prizes(_tower, f).ToDictionary(x => x.Kind);
                Assert.IsTrue(p.Values.All(x => !x.Taken), "tầng " + f + " chưa đánh: chưa khoản nào đã nhận");
                TowerNodeInfo node = TowerMapModel.Node(_tower, f, BattleElement.Fire);
                TowerResult r = _tower.Complete(f, true, 1f, 5f, false);
                Assert.AreEqual(3, r.Stars);
                Assert.AreEqual(r.FloorCoins, p[TowerPrizeKind.FirstClear].Coins + p[TowerPrizeKind.NewStar].Coins, "tầng " + f);
                Assert.AreEqual(r.TrialCoins, p.TryGetValue(TowerPrizeKind.Trial, out TowerPrize t) ? t.Coins : 0, "thử thách tầng " + f);
                Assert.AreEqual(r.BossChest, p.TryGetValue(TowerPrizeKind.BossChest, out TowerPrize b) ? b.Coins : 0, "rương trùm tầng " + f);
                Assert.AreEqual(r.BossChest, node.ChestCoins, "nhãn trên bệ tầng " + f);
                Assert.AreEqual(p[TowerPrizeKind.FirstClear].Coins, node.Coins);

                List<TowerPrize> after = TowerMapModel.Prizes(_tower, f);
                Assert.IsTrue(after.Where(x => x.Kind != TowerPrizeKind.Repeat).All(x => x.Taken), "đánh trọn tầng " + f + ": mọi khoản đã nhận");
                Assert.AreEqual(1, after.Count(x => x.Kind == TowerPrizeKind.Repeat));
            }
        }

        [Test]
        public void Prizes_AfterOneStar_ShowTheRest()
        {
            ClearTo(22);
            Assert.AreEqual(1, _tower.Complete(23, true, 0.2f, 900f, true).Stars);
            TowerPrize star = TowerMapModel.Prizes(_tower, 23).Single(x => x.Kind == TowerPrizeKind.NewStar);
            Assert.IsFalse(star.Taken);
            Assert.AreEqual(_tower.Complete(23, true, 1f, 5f, true).FloorCoins, star.Coins, "đánh lại đủ 3 sao được đúng số ghi trên thẻ");

            TowerPrize again = TowerMapModel.Prizes(_tower, 23).Single(x => x.Kind == TowerPrizeKind.Repeat);
            Assert.AreEqual(_tower.Complete(23, true, 1f, 5f, true).FloorCoins, again.Coins, "đánh lại tầng đủ sao");
            for (int i = 0; i < _tower.Config.RepeatPerDay; i++) _tower.Complete(23, true, 1f, 5f, true);
            Assert.IsTrue(TowerMapModel.Prizes(_tower, 23).Single(x => x.Kind == TowerPrizeKind.Repeat).Taken, "hết lượt trong ngày");
        }

        [Test]
        public void Match_FollowsElementRules()
        {
            int good = 0, bad = 0;
            for (int f = 1; f <= TowerConfig.Floors; f++)
            {
                TowerFloor floor = TowerBook.Get(f);
                Assert.AreEqual(0, TowerMapModel.MatchFor(floor, BattleElement.None), "bé chưa có hệ thì không lợi, không thiệt");
                foreach (BattleElement mine in new[] { BattleElement.Fire, BattleElement.Water, BattleElement.Light, BattleElement.Shadow, BattleElement.Steel })
                {
                    TowerNodeInfo n = TowerMapModel.Node(_tower, f, mine);
                    int want = floor.Monster ? (n.Weak == mine ? 1 : n.Resist == mine ? -1 : 0) : DuelElements.Match(mine, n.Element);
                    Assert.AreEqual(want, n.Match, "tầng " + f + " bé hệ " + mine);
                    if (n.Match > 0) good++;
                    if (n.Match < 0) bad++;
                }
            }
            Assert.Greater(good, 20);
            Assert.Greater(bad, 20);
        }

        [Test]
        public void Looks_CoverEveryTheme()
        {
            Assert.AreEqual(TowerBook.Themes.Count, TowerLooks.Count);
            Assert.AreEqual(TowerBook.Themes.Count, TowerArenaLook.Count);
            Assert.AreEqual(TowerBook.Themes.Count, TowerMotes.Count);
            Assert.AreEqual(TowerBook.Themes.Count, TowerSpireMath.Blocks);
            Assert.AreEqual(TowerConfig.Floors, TowerSpireMath.Floors);
            var hex = new Regex("^#[0-9A-F]{6}$");
            for (int t = 0; t < TowerLooks.Count; t++)
            {
                TowerLook l = TowerLooks.Of(t);
                foreach (string c in new[] { l.SkyTop, l.SkyLow, l.Far, l.Near, l.Stone, l.Glow }) StringAssert.IsMatch(hex.ToString(), c, "chủ đề " + t);
            }
            foreach (BattleElement e in new[] { BattleElement.Fire, BattleElement.Water, BattleElement.Light, BattleElement.Shadow, BattleElement.Steel })
                StringAssert.IsMatch(hex.ToString(), TowerLooks.ElementHex(e));
            Assert.IsNull(TowerLooks.ElementHex(BattleElement.None));
        }
    }
}
