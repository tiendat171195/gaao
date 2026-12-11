using System;
using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Túi hạt giả cho test (đếm hạt bé tặng / nhặt khi đi dạo).</summary>
    internal sealed class TestSeedBag : ISeedBag
    {
        public readonly int[] Seeds = new int[4];

        public void AddSeeds(CropKind kind, int count) => Seeds[(int)kind] += count;

        public int Total => Seeds[0] + Seeds[1] + Seeds[2] + Seeds[3];
    }

    /// <summary>Tình thân (Phase 12.1): điểm, trần mỗi ngày, lên cấp, bỏ bê, bé ra chào, quà của bé, món khoái, bé an tâm, bé cũ.</summary>
    public class BondTests
    {
        private GardenFixture _f;
        private TestWallet _wallet;
        private TestSeedBag _seeds;
        private BondService _bond;
        private readonly List<object> _events = new List<object>();

        [TearDown]
        public void ResetFeatures() => Features.Reset();

        [SetUp]
        public void SetUp()
        {
            _f = new GardenFixture();
            _wallet = new TestWallet();
            _seeds = new TestSeedBag();
            _bond = new BondService(_f.Pets, _f.Health, _f.Time, _f.Bus, _wallet, _seeds, utc => utc);
            _events.Clear();
            _f.Bus.Subscribe<BondLevelUp>(e => _events.Add(e));
            _f.Bus.Subscribe<FavoriteFound>(e => _events.Add(e));
            _f.Bus.Subscribe<PetGreeted>(e => _events.Add(e));
            _f.Bus.Subscribe<BondGiftOpened>(e => _events.Add(e));
        }

        private BondConfig C => _f.Pets.Config.Bond;

        private void Days(double d) => _f.Time.Advance(TimeSpan.FromDays(d));

        /// <summary>Cộng thẳng tới mốc cấp `level` (qua đường DEV, bỏ qua trần ngày).</summary>
        private void ReachLevel(int level) => _bond.AddForDebug(C.LevelAt[level] - _bond.Points);

        private int Count<T>()
        {
            int n = 0;
            foreach (object o in _events)
                if (o is T) n++;
            return n;
        }

        [Test]
        public void NewPet_StartsAsStrangers_WithHatchedMemory()
        {
            Assert.AreEqual(0, _bond.Level);
            Assert.AreEqual("Mới quen", _bond.Title);
            Assert.AreEqual(0f, _bond.Points);
            BondData b = _f.Pets.Bond;
            Assert.AreEqual(1, b.Memories.Count);
            Assert.AreEqual(MemoryKind.Hatched, b.Memories[0].Kind);
            Assert.AreEqual(_f.Pets.Current.BornAtUtc, b.Memories[0].AtUtc);
            Assert.AreEqual(6, BondRules.Titles.Length);
            Assert.AreEqual("Tri kỷ", BondRules.Title(5));
            Assert.AreEqual("Tri kỷ", BondRules.Title(99), "quá cấp cao nhất: vẫn là Tri kỷ");
        }

        [Test]
        public void Points_CappedPerKindOfCare_AndPerDay()
        {
            for (int i = 0; i < 10; i++) _bond.Add(BondSource.Feed);
            Assert.AreEqual(C.SourceDailyCap, _bond.Points, 1e-3f, "cho ăn hoài cũng chỉ được 15 điểm 1 ngày");
            for (int i = 0; i < 10; i++) _bond.Add(BondSource.Bathe);
            for (int i = 0; i < 10; i++) _bond.Add(BondSource.Play);
            Assert.AreEqual(C.DailyCap, _bond.TodayPoints, 1e-3f);
            Assert.AreEqual(0f, _bond.Add(BondSource.Sleep), "chạm trần ngày rồi");
            Assert.AreEqual(C.DailyCap, _bond.Points, 1e-3f);
            Days(1);
            Assert.AreEqual(0f, _bond.TodayPoints, "sang ngày mới đếm lại");
            Assert.AreEqual(3f, _bond.Add(BondSource.Feed), 1e-3f);
        }

        [Test]
        public void Milestones_GreetAndNewTrick_IgnoreDailyCap()
        {
            for (int i = 0; i < 10; i++)
            {
                _bond.Add(BondSource.Feed);
                _bond.Add(BondSource.Bathe);
                _bond.Add(BondSource.Play);
            }
            Assert.AreEqual(C.DailyCap, _bond.TodayPoints, 1e-3f);
            Assert.AreEqual(C.Points[(int)BondSource.TrickLearned], _bond.Add(BondSource.TrickLearned), 1e-3f, "thuộc trò mới: vẫn được cộng");
        }

        [Test]
        public void Stroking_CountsOncePerGap_NotEveryStroke()
        {
            int added = 0;
            _f.Bus.Subscribe<BondChanged>(e => added++);
            for (int s = 0; s < 60; s++)   // xoa liên tục 1 phút: mỗi giây 1 lượt vuốt
            {
                _f.Care.Stroke();
                _f.Time.Advance(TimeSpan.FromSeconds(1));
            }
            Assert.AreEqual(4, added, "60 giây / 15 giây");
            Assert.AreEqual(8f, _bond.Points, 1e-3f);
        }

        [Test]
        public void CareActions_FromGarden_GivePoints()
        {
            _f.Pets.SetNeedForDebug(NeedType.Satiety, 20f);
            Assert.AreEqual(CareResult.Ok, _f.Care.Feed());
            Assert.AreEqual(3f, _bond.Points, 1e-3f);
            Assert.AreEqual(CareResult.Ok, _f.Care.Bathe());
            Assert.AreEqual(6f, _bond.Points, 1e-3f);
            _f.Pets.SetNeedForDebug(NeedType.Satiety, 100f);
            Assert.AreEqual(CareResult.Refused, _f.Care.Feed());
            Assert.AreEqual(6f, _bond.Points, 1e-3f, "bé không chịu ăn: không cộng");
        }

        [Test]
        public void LevelUp_PaysCoinsOnce_AndAnnounces()
        {
            ReachLevel(1);
            Assert.AreEqual(1, _bond.Level);
            Assert.AreEqual("Quen thuộc", _bond.Title);
            Assert.AreEqual(C.LevelCoins[1], _wallet.Coins);
            Assert.AreEqual(1, Count<BondLevelUp>());
            _bond.AddForDebug(C.LevelAt[3] - _bond.Points);   // nhảy 2 cấp 1 lúc: chúc mừng cả 2, trả Coin cả 2
            Assert.AreEqual(3, _bond.Level);
            Assert.AreEqual(C.LevelCoins[1] + C.LevelCoins[2] + C.LevelCoins[3], _wallet.Coins);
            Assert.AreEqual(3, Count<BondLevelUp>());
            ReachLevel(5);
            Assert.IsTrue(_bond.IsMaxLevel);
            Assert.AreEqual(1f, _bond.Progress01);
            int coins = _wallet.Coins;
            _bond.AddForDebug(500f);
            Assert.AreEqual(coins, _wallet.Coins, "đã Tri kỷ: không còn thưởng lên cấp");
        }

        [Test]
        public void Progress_WithinLevel()
        {
            _bond.AddForDebug(15f);
            Assert.AreEqual(0.5f, _bond.Progress01, 1e-3f, "15 / 30 điểm tới Quen thuộc");
            Assert.AreEqual(30f, _bond.NextAt);
            _bond.AddForDebug(45f);   // 60: giữa Quen thuộc (30) và Thân thiết (90)
            Assert.AreEqual(1, _bond.Level);
            Assert.AreEqual(0.5f, _bond.Progress01, 1e-3f);
        }

        [Test]
        public void MissedDays_LosePoints_NeverDropLevel_NotCountedTwice()
        {
            _bond.AddForDebug(40f);   // Quen thuộc (30), dư 10
            _bond.Add(BondSource.Feed);   // hôm nay có chăm: 43
            Assert.AreEqual(43f, _bond.Points, 1e-3f);
            Days(3);   // bỏ 2 ngày trọn
            Assert.AreEqual(0f, _bond.TodayPoints);
            Assert.AreEqual(2, _bond.MissedDays);
            Assert.AreEqual(43f - 2 * C.MissedDayPenalty, _bond.Points, 1e-3f);
            Days(1);   // hôm qua mở game mà không chăm: mất thêm đúng 1 ngày
            Assert.AreEqual(0f, _bond.TodayPoints);
            Assert.AreEqual(1, _bond.MissedDays);
            Assert.AreEqual(43f - 3 * C.MissedDayPenalty, _bond.Points, 1e-3f);
            Days(30);   // đi xa cả tháng: tính tối đa 3 ngày, không tụt cấp
            Assert.AreEqual(0f, _bond.TodayPoints);
            Assert.AreEqual(C.MaxMissedDays, _bond.MissedDays);
            Assert.AreEqual(C.LevelAt[1], _bond.Points, 1e-3f, "không tụt dưới mốc Quen thuộc");
            Assert.AreEqual(1, _bond.Level);
        }

        [Test]
        public void NextDayCare_NoPenalty()
        {
            _bond.Add(BondSource.Feed);
            Days(1);
            Assert.AreEqual(0f, _bond.TodayPoints);
            Assert.AreEqual(0, _bond.MissedDays);
            Assert.AreEqual(3f, _bond.Points, 1e-3f);
        }

        [Test]
        public void Greeting_OncePerDay_FromLevel1_AwakeAndHealthy()
        {
            Assert.IsFalse(_bond.GreetingPending, "mới quen: bé chưa ra chào");
            ReachLevel(1);
            Assert.IsTrue(_bond.GreetingPending);
            float mood = _f.Pets.Current.Needs.Mood = 50f;
            float pts = _bond.Points;
            Assert.IsTrue(_bond.Greet());
            Assert.AreEqual(mood + C.GreetMood, _f.Pets.Current.Needs.Mood, 0.5f);
            Assert.AreEqual(pts + C.Points[(int)BondSource.Greet], _bond.Points, 1e-3f);
            Assert.AreEqual(1, Count<PetGreeted>());
            Assert.IsFalse(_bond.GreetingPending);
            Assert.IsFalse(_bond.Greet(), "mỗi ngày 1 lần");
            Days(1);
            _f.Pets.Current.IsSleeping = true;
            Assert.IsFalse(_bond.GreetingPending, "bé đang ngủ thì không ra chào");
            _f.Pets.Current.IsSleeping = false;
            Assert.IsTrue(_bond.GreetingPending);
        }

        [Test]
        public void Greeting_AfterAbsence_TellsMissedDays()
        {
            ReachLevel(1);
            _bond.Add(BondSource.Feed);
            Days(3);
            Assert.IsTrue(_bond.Greet());
            var e = (PetGreeted)_events.Find(o => o is PetGreeted);
            Assert.AreEqual(2, e.MissedDays, "bé nhớ bạn: 2 ngày không gặp");
        }

        [Test]
        public void Gift_FromLevel2_OncePerDay_FixedPerDay()
        {
            ReachLevel(1);
            Assert.IsFalse(_bond.GiftReady, "Quen thuộc: chưa có quà");
            ReachLevel(2);
            Assert.IsTrue(_bond.GiftReady);
            BondGift preview = _bond.TodayGift;
            Assert.AreEqual(preview.Coins, _bond.TodayGift.Coins, "quà hôm nay cố định");
            Assert.That(preview.Coins, Is.InRange(C.GiftCoinsMin, C.GiftCoinsMax));
            int before = _wallet.Coins;
            BondGift g = _bond.OpenGift();
            Assert.AreEqual(preview.Coins, g.Coins);
            Assert.AreEqual(before + g.Coins, _wallet.Coins);
            Assert.AreEqual(g.HasSeed ? g.Seeds : 0, _seeds.Total);
            Assert.AreEqual(1, Count<BondGiftOpened>());
            Assert.IsFalse(_bond.GiftReady);
            Assert.AreEqual(0, _bond.OpenGift().Coins, "đã mở quà hôm nay");
            Days(1);
            Assert.IsTrue(_bond.GiftReady, "mai lại có quà");
        }

        [Test]
        public void Gift_OverManyDays_SometimesSeeds_SoulmateDoubles()
        {
            ReachLevel(2);
            int seedDays = 0;
            for (int d = 0; d < 60; d++)
            {
                BondGift g = _bond.OpenGift();
                Assert.That(g.Coins, Is.InRange(C.GiftCoinsMin, C.GiftCoinsMax));
                if (g.HasSeed) seedDays++;
                Days(1);
            }
            Assert.That(seedDays, Is.InRange(8, 36), "khoảng 35% ngày có kèm hạt");
            ReachLevel(5);
            BondGift soul = _bond.OpenGift();
            Assert.That(soul.Coins, Is.InRange(2 * C.GiftCoinsMin, 2 * C.GiftCoinsMax));
            Assert.IsTrue(soul.HasSeed);
            Assert.AreEqual(2, soul.Seeds);
        }

        [Test]
        public void Gift_NoFarm_SeedBecomesCoins()
        {
            var bond = new BondService(_f.Pets, _f.Health, _f.Time, _f.Bus, _wallet, null, utc => utc);
            bond.AddForDebug(C.LevelAt[5]);
            int before = _wallet.Coins;
            BondGift g = bond.OpenGift();
            Assert.IsFalse(g.HasSeed);
            Assert.AreEqual(before + g.Coins, _wallet.Coins);
            Assert.That(g.Coins, Is.InRange(2 * C.GiftCoinsMin + 10, 2 * C.GiftCoinsMax + 10));
            bond.Dispose();
        }

        [Test]
        public void Favorites_FollowPersonality_MoodyCanBeAnything()
        {
            var fruits = new HashSet<CropKind>();
            var toys = new HashSet<ToyKind>();
            for (uint s = 0; s < 64; s++)
            {
                var lazy = new HiddenGenes { Seed = s * 7919U, Personality = Personality.Lazy };
                CropKind f = BondRules.FavoriteFruit(lazy);
                Assert.That(f == CropKind.Pumpkin || f == CropKind.Carrot, "Lười biếng: khoái đồ ăn no lâu");
                Assert.AreEqual(f, BondRules.FavoriteFruit(lazy), "cố định theo bé");
                var moody = new HiddenGenes { Seed = s * 7919U, Personality = Personality.Moody };
                fruits.Add(BondRules.FavoriteFruit(moody));
                toys.Add(BondRules.FavoriteToy(moody));
                Assert.AreNotEqual(ToyKind.None, BondRules.FavoriteToy(lazy));
            }
            Assert.AreEqual(4, fruits.Count, "Thất thường: loại quả nào cũng có thể");
            Assert.AreEqual(3, toys.Count);
            Assert.IsNotEmpty(BondRules.FruitHint(new HiddenGenes { Personality = Personality.Calm }));
            Assert.AreEqual("Thất thường", PersonalityNames.Of(Personality.Moody));
        }

        [Test]
        public void FavoriteFruit_Discovered_ExtraMoodAndPoints()
        {
            var farm = new FarmService(_f.Pets, _f.Care, _f.Time, _f.Bus, _wallet);
            CropKind fav = _bond.FavoriteFruit;
            CropKind other = (CropKind)(((int)fav + 1) % 4);
            Assert.AreEqual(0, farm.InBasket(fav));
            _f.Pets.Farm.Basket[(int)other] = 1;
            _f.Pets.Farm.Basket[(int)fav] = 2;
            _f.Pets.SetNeedForDebug(NeedType.Satiety, 10f);
            _f.Pets.SetNeedForDebug(NeedType.Mood, 30f);
            Assert.AreEqual(CareResult.Ok, farm.Eat(other));
            Assert.IsFalse(_bond.FruitKnown);
            Assert.AreEqual(0, Count<FavoriteFound>());
            Assert.AreEqual(3f + 2f, _bond.Points, 1e-3f, "cho ăn + ăn quả vườn");
            float mood = _f.Pets.Current.Needs.Mood;
            Assert.AreEqual(CareResult.Ok, farm.Eat(fav));
            Assert.IsTrue(_bond.FruitKnown);
            Assert.AreEqual(1, Count<FavoriteFound>());
            Assert.AreEqual(5f + 3f + 2f + 5f, _bond.Points, 1e-3f, "món khoái: +5 nữa");
            float fruitMood = new FarmConfig().Crops[(int)fav].Mood;
            Assert.AreEqual(Math.Min(100f, mood + fruitMood + C.FavoriteFruitMood), _f.Pets.Current.Needs.Mood, 0.6f);
            Assert.AreEqual(CareResult.Ok, farm.Eat(fav));
            Assert.AreEqual(1, Count<FavoriteFound>(), "phát hiện 1 lần thôi");
            Assert.AreEqual(2, _f.Pets.Bond.FavoriteFruitTimes);
        }

        [Test]
        public void FavoriteToy_Discovered_SelfPlayGivesNothing()
        {
            var play = new PlayService(_f.Pets, _f.Health, _f.Evo, _f.Time, _f.Bus);
            ToyKind fav = _bond.FavoriteToy;
            PlayKind favPlay = fav == ToyKind.Ball ? PlayKind.Fetch : fav == ToyKind.Feather ? PlayKind.Pounce : PlayKind.BubblePop;
            PlayKind otherPlay = favPlay == PlayKind.Fetch ? PlayKind.Pounce : PlayKind.Fetch;
            Assert.IsTrue(play.Reward(PlayKind.SelfPlay));
            Assert.AreEqual(0f, _bond.Points, "bé tự chơi: không phải chơi cùng bạn");
            Assert.IsTrue(play.Reward(otherPlay));
            Assert.AreEqual(3f, _bond.Points, 1e-3f);
            Assert.IsFalse(_bond.ToyKnown);
            _f.Time.Advance(TimeSpan.FromSeconds(10));
            Assert.IsTrue(play.Reward(favPlay));
            Assert.IsTrue(_bond.ToyKnown);
            Assert.AreEqual(1, Count<FavoriteFound>());
            Assert.AreEqual(3f + 5f, _bond.Points, 1e-3f, "chơi món khoái: điểm món khoái");
            _f.Time.Advance(TimeSpan.FromSeconds(2));
            Assert.IsTrue(play.Reward(favPlay));
            Assert.AreEqual(8f, _bond.Points, 1e-3f, "chơi liên tục: 8 giây mới tính 1 lần");
        }

        [Test]
        public void CalmPet_NeedsDecaySlower_AtBondedAndSoulmate()
        {
            Assert.IsFalse(_f.Pets.Perks.Any);
            ReachLevel(2);
            Assert.IsFalse(_f.Pets.Perks.Any, "Thân thiết: chưa");
            ReachLevel(3);
            CarePerks p = _f.Pets.Perks;
            Assert.AreEqual(C.PerkCut, p.SatietyCut, 1e-4f);
            Assert.AreEqual(C.PerkCut, p.MoodCut, 1e-4f);
            ReachLevel(5);
            Assert.AreEqual(C.SoulCut, _f.Pets.Perks.HygieneCut, 1e-4f);
            _f.Pets.Cosmetics.Accessories.Add(AccessoryKind.Crown);
            _f.Pets.Cosmetics.Equipped = AccessoryKind.Crown;
            Assert.AreEqual(C.SoulCut + _f.Pets.Config.Perks.CrownAllCut, _f.Pets.Perks.EnergyCut, 1e-4f, "cộng dồn với vương miện");
        }

        [Test]
        public void UnlockText_Phase1_NoTricksOrWalks()
        {
            Features.Reset();
            StringAssert.Contains("chào", BondService.UnlockText(1, C));
            StringAssert.DoesNotContain("Nhảy cao", BondService.UnlockText(1, C), "Phase 1 gác dạy trò");
            StringAssert.DoesNotContain("Rừng Nấm", BondService.UnlockText(1, C), "Phase 1 gác đi dạo");
            string lv4 = BondService.UnlockText(4, C);
            Assert.IsTrue(lv4 == null || !lv4.Contains("tự làm trò"));
        }

        [Test]
        public void UnlockText_TellsWhatEachLevelOpens()
        {
            Features.EnableAll();   // tính năng đã gác ở Phase 1 (bản Phase 1: FeaturesTests)
            Assert.IsNull(BondService.UnlockText(0, C));
            StringAssert.Contains("chào", BondService.UnlockText(1, C));
            StringAssert.Contains("Nhảy cao", BondService.UnlockText(1, C));
            StringAssert.Contains("Rừng Nấm", BondService.UnlockText(1, C));
            StringAssert.Contains("quà", BondService.UnlockText(2, C));
            StringAssert.Contains("5%", BondService.UnlockText(3, C));
            StringAssert.Contains("tự làm trò", BondService.UnlockText(4, C));
            StringAssert.Contains("10%", BondService.UnlockText(5, C));
        }

        [Test]
        public void Bond_SavedAndLoaded()
        {
            _bond.AddForDebug(100f);
            _bond.Add(BondSource.Feed);
            var again = new GardenFixture(save: _f.Save, time: _f.Time);
            var bond2 = new BondService(again.Pets, again.Health, again.Time, again.Bus, _wallet, _seeds, utc => utc);
            Assert.AreEqual(103f, bond2.Points, 1e-3f);
            Assert.AreEqual(2, bond2.Level);
            Assert.AreEqual(3f, bond2.TodayPoints, 1e-3f);
            bond2.Dispose();
        }

        [Test]
        public void OldSave_PetGetsBondFromDaysRaised_NoCoins()
        {
            _f.Pets.AgeForDebug(10);
            _f.Pets.Current.Bond = null;   // file trước Phase 12
            _f.Pets.Save();
            float care = EvolutionRules.CareScore(_f.Pets.Current.Growth);
            var again = new GardenFixture(save: _f.Save, time: _f.Time);
            BondData b = again.Pets.Bond;
            Assert.AreEqual(Math.Min(C.LevelAt[3], 10f * C.BackfillPerDay * care / 100f), b.Points, 0.5f);
            Assert.AreEqual(BondRules.LevelOf(b.Points, C), b.Level, "cấp tặng sẵn: coi như đã đạt, không trả Coin");
            Assert.AreEqual(MemoryKind.Hatched, b.Memories[0].Kind);
            Assert.GreaterOrEqual(GameSave.CurrentVersion, 9, "file lưu từ bản 9 có tình thân");
        }

        [Test]
        public void Backfill_CappedAtBonded()
        {
            var pet = new PetData { BornAtUtc = GardenFixture.T0.AddDays(-100), Growth = new PetGrowth() };
            BondData b = BondRules.Backfill(pet, GardenFixture.T0, C, 100f);
            Assert.AreEqual(C.LevelAt[C.BackfillMaxLevel], b.Points);
            Assert.AreEqual(3, b.Level);
        }

        [Test]
        public void Memorial_KeepsBondAndMemories()
        {
            ReachLevel(2);
            MemoryLog.Add(_f.Pets.Bond, MemoryKind.FirstBath, _f.Time.UtcNow);
            _f.Pets.SetNeglectForDebug(_f.Pets.Config.Health.DeathAfterHours + 1);
            Assert.IsFalse(_f.Pets.HasPet);
            MemorialEntry m = _f.Pets.Memorials[_f.Pets.Memorials.Count - 1];
            Assert.AreEqual(2, m.BondLevel);
            Assert.AreEqual(2, m.Memories.Count);
            Assert.AreEqual(MemoryKind.FirstBath, m.Memories[1].Kind);
            Assert.IsNull(_f.Pets.Bond, "không có thú");
            Assert.AreEqual(0, _bond.Level);
            Assert.IsFalse(_bond.GreetingPending);
            Assert.AreEqual(0f, _bond.Add(BondSource.Feed));
        }
    }
}
