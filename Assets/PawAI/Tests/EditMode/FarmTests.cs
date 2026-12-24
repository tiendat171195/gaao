using System;
using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Ví giả cho test (không cần cả EconomyService).</summary>
    internal sealed class TestWallet : ICoinWallet
    {
        public int Coins { get; set; }

        public void Add(int amount, string reason) => Coins += amount;

        public bool TrySpend(int amount, string reason)
        {
            if (Coins < amount) return false;
            Coins -= amount;
            return true;
        }
    }

    /// <summary>Vườn rau (Phase 10.2): gieo, lớn theo giờ thật, tưới lớn nhanh gấp đôi, hái vào giỏ, bé ăn quả, lưu file, thông báo.</summary>
    public class FarmTests
    {
        private GardenFixture _f;
        private TestWallet _wallet;
        private FarmService _farm;

        [SetUp]
        public void SetUp()
        {
            _f = new GardenFixture();
            _wallet = new TestWallet { Coins = 100 };
            _farm = new FarmService(_f.Pets, _f.Care, _f.Time, _f.Bus, _wallet);
        }

        private void Advance(double hours) => _f.Time.Advance(TimeSpan.FromHours(hours));

        [Test]
        public void StarterSeeds_GivenOnce_PlotsStartEmpty()
        {
            Assert.AreEqual(3, _farm.PlotCount);
            Assert.AreEqual(3, _farm.Seeds(CropKind.Strawberry), "tặng 3 hạt dâu tây để gieo thử");
            Assert.AreEqual(2, _farm.Seeds(CropKind.Carrot));
            Assert.AreEqual(0, _farm.Seeds(CropKind.Pumpkin));
            for (int i = 0; i < 3; i++) Assert.AreEqual(PlotStage.Empty, _farm.Stage(i));
            var again = new FarmService(_f.Pets, _f.Care, _f.Time, _f.Bus, _wallet);
            Assert.AreEqual(3, again.Seeds(CropKind.Strawberry), "không tặng lại lần 2");
            Assert.IsNull(_farm.Plot(3), "chỉ có 3 luống");
            Assert.AreEqual(FarmResult.BadPlot, _farm.Plant(-1, CropKind.Carrot));
        }

        [Test]
        public void Plant_GrowsWithRealTime_WetSoilTwiceAsFast()
        {
            Assert.AreEqual(FarmResult.Ok, _farm.Plant(0, CropKind.Strawberry));   // 8 giờ; gieo xong tưới luôn (ẩm 1,5 giờ)
            Assert.AreEqual(2, _farm.Seeds(CropKind.Strawberry));
            Assert.AreEqual(PlotStage.Seeded, _farm.Stage(0));
            Assert.IsTrue(_farm.IsWet(0));
            Assert.AreEqual(FarmResult.NotEmpty, _farm.Plant(0, CropKind.Carrot));
            Advance(0.5);   // ướt: 30 phút = 1 giờ lớn
            Assert.AreEqual(1f / 8f, _farm.Progress01(0), 1e-3f);
            Advance(1);
            Assert.AreEqual(3f / 8f, _farm.Progress01(0), 1e-3f);
            Assert.AreEqual(PlotStage.Sprout, _farm.Stage(0));
            Assert.IsFalse(_farm.IsWet(0), "khô sau 1,5 giờ");
            Advance(12);   // khô + sâu gặm: chậm hơn nhưng vẫn chín
            Assert.AreEqual(PlotStage.Ripe, _farm.Stage(0));
            Assert.IsTrue(_farm.IsRipe(0));
            Assert.IsTrue(_farm.AnyRipe);
            Assert.IsFalse(_farm.IsWet(0), "chín rồi thì không cần tưới");
            Assert.IsFalse(_farm.HasPest(0), "chín rồi thì sâu bỏ đi");
        }

        /// <summary>Chăm 1 vụ: cứ `every` giờ ghé 1 lần, đất khô thì tưới, có sâu thì bắt. Trả (số giờ tới lúc chín, số lần tưới, số sâu).</summary>
        private (double hours, int waters, int pests) Tended(CropKind kind, double every)
        {
            _farm.AddSeeds(kind, 1);
            Assert.AreEqual(FarmResult.Ok, _farm.Plant(0, kind));
            double h = 0;
            int waters = 0, pests = 0;
            while (!_farm.IsRipe(0) && h < 200)
            {
                if (_farm.HasPest(0) && _farm.CatchPest(0) == FarmResult.Ok) pests++;
                if (!_farm.IsWet(0) && _farm.Water(0) == FarmResult.Ok) waters++;
                Advance(every);
                h += every;
            }
            _farm.Harvest(0, out _);
            return (h, waters, pests);
        }

        [Test]
        public void Crops_TakeHalfADayAndMore_WithWateringAndPests()
        {
            // 24/12 (Dat: "thời gian thu hoạch sớm quá, kéo dài lâu hơn cho người chơi tưới nước, bắt sâu")
            var expect = new[] { (CropKind.Strawberry, 4.0, 1), (CropKind.Carrot, 7.0, 2), (CropKind.Blueberry, 12.0, 3), (CropKind.Pumpkin, 18.0, 4) };
            foreach ((CropKind kind, double best, int pests) in expect)
            {
                (double h, int waters, int caught) = Tended(kind, 0.05);
                Assert.AreEqual(best, h, 0.6, kind + ": tưới đều, bắt sâu ngay thì nhanh gấp đôi");
                Assert.AreEqual(pests, caught, kind + ": số lần sâu bò tới");
                Assert.GreaterOrEqual(waters, (int)(best / 1.5) - 1, kind + ": phải tưới nhiều lần");
            }
        }

        [Test]
        public void Pests_ComeWhileAppIsClosed_AndSlowTheCrop()
        {
            _farm.Plant(0, CropKind.Carrot);
            Advance(13);   // tắt app cả buổi, không tưới, không bắt sâu
            Assert.IsTrue(_farm.HasPest(0), "sâu tới lúc bạn đi vắng");
            Assert.IsFalse(_farm.IsRipe(0), "sâu gặm: 14 giờ kéo dài thêm");
            float before = _farm.Progress01(0);
            Advance(1);
            Assert.AreEqual(0.5f / 14f, _farm.Progress01(0) - before, 1e-3f, "có sâu lớn chậm một nửa");
            _farm.CatchPest(0);
            before = _farm.Progress01(0);
            Advance(0.2);
            Assert.AreEqual(0.2f / 14f, _farm.Progress01(0) - before, 1e-3f, "bắt sâu xong lớn lại bình thường");
        }

        [Test]
        public void SameGrowth_WhetherCheckedOftenOrOnce()
        {
            _farm.Plant(0, CropKind.Carrot);
            _farm.Plant(1, CropKind.Carrot);
            PlotState a = _f.Pets.Farm.Plots[0], b = _f.Pets.Farm.Plots[1];
            b.PestSeed = a.PestSeed;
            DateTime planted = a.UpdatedUtc;
            for (int i = 0; i < 90; i++)
            {
                Advance(0.1);
                _farm.Stage(0);   // luống 0 đọc liên tục, luống 1 chỉ đọc 1 lần cuối
            }
            Assert.AreEqual(planted, b.UpdatedUtc);
            Assert.AreEqual(_farm.Progress01(0), _farm.Progress01(1), 1e-3f);
            Assert.AreEqual(_farm.HasPest(0), _farm.HasPest(1));
        }

        [Test]
        public void OldSave_KeepsProgress_NotRestarted()
        {
            _farm.AddSeeds(CropKind.Pumpkin, 1);
            Assert.AreEqual(FarmResult.Ok, _farm.Plant(0, CropKind.Pumpkin));
            FarmData d = _f.Pets.Farm;
            d.GrowRules = 0;   // file lưu trước 24/12: bí ngô 10 giờ, đã lớn 6 giờ, đất khô
            d.Plots[0].GrownHours = 6;
            d.Plots[0].WetUntilUtc = _f.Time.UtcNow;
            d.Plots[0].UpdatedUtc = _f.Time.UtcNow;
            var again = new FarmService(_f.Pets, _f.Care, _f.Time, _f.Bus, _wallet);
            Assert.AreEqual(0.6f, again.Progress01(0), 1e-3f, "đang lớn 60% thì vẫn 60%");
            Assert.AreEqual(1, d.GrowRules);
            var third = new FarmService(_f.Pets, _f.Care, _f.Time, _f.Bus, _wallet);
            Assert.AreEqual(0.6f, third.Progress01(0), 1e-3f, "chỉ đổi 1 lần");
        }

        [Test]
        public void Pumpkin_DryAndWetSchedule_RipeTimePredicted()
        {
            Assert.AreEqual(FarmResult.Ok, _farm.BuySeeds(CropKind.Pumpkin));
            Assert.AreEqual(40, _wallet.Coins);
            Assert.AreEqual(2, _farm.Seeds(CropKind.Pumpkin));
            _farm.Plant(0, CropKind.Pumpkin);   // 36 giờ
            DateTime t0 = _f.Time.UtcNow;
            Assert.AreEqual(t0.AddHours(34.5), _farm.RipeAtUtc(0).Value, "tưới 1 lần lúc gieo: 1,5 giờ ẩm (= 3 giờ lớn) + 33 giờ khô");
            Advance(3);
            Assert.AreEqual(0.125f, _farm.Progress01(0), 1e-4f);
            Assert.IsFalse(_farm.IsWet(0), "đất khô sau 1,5 giờ");
            Assert.AreEqual(FarmResult.Ok, _farm.Water(0));
            Assert.AreEqual(FarmResult.AlreadyWet, _farm.Water(0));
            Assert.AreEqual(_f.Time.UtcNow.AddHours(30), _farm.RipeAtUtc(0).Value, "31,5 giờ còn lại: 1,5 giờ ẩm (= 3) + 28,5 giờ khô");
            Assert.AreEqual(TimeSpan.FromHours(30), _farm.TimeToRipe(0).Value);
            Assert.Greater(_farm.NextRipeUtc.Value, _farm.RipeAtUtc(0).Value, "giờ hẹn báo tính cả sâu sắp tới: không báo chín khi cây chưa chín");
            DateTime ring = _farm.NextRipeUtc.Value;
            _f.Time.UtcNow = ring.AddMinutes(1);
            Assert.IsTrue(_farm.IsRipe(0), "không ghé lần nào nữa thì chín đúng giờ hẹn");
            Advance(20);
            Assert.IsTrue(_farm.IsRipe(0), "để lâu vẫn chín đó chờ bạn, không héo");
            Assert.AreEqual(FarmResult.Ripe, _farm.Water(0));
            Assert.IsNull(_farm.NextRipeUtc, "chín hết rồi thì không hẹn báo nữa");
        }

        [Test]
        public void Harvest_FillsBasket_PlotEmptyAgain()
        {
            _farm.Plant(2, CropKind.Strawberry);
            Assert.AreEqual(FarmResult.NotRipe, _farm.Harvest(2, out _));
            var got = new List<CropHarvested>();
            _f.Bus.Subscribe<CropHarvested>(e => got.Add(e));
            Advance(14);
            Assert.AreEqual(FarmResult.Ok, _farm.Harvest(2, out int n));
            Assert.AreEqual(3, n);
            Assert.AreEqual(3, _farm.InBasket(CropKind.Strawberry));
            Assert.AreEqual(1, got.Count);
            Assert.AreEqual(CropKind.Strawberry, got[0].Kind);
            Assert.AreEqual(PlotStage.Empty, _farm.Stage(2));
            Assert.AreEqual(FarmResult.Empty, _farm.Harvest(2, out _));
            Assert.AreEqual(FarmResult.Empty, _farm.Water(2));
        }

        [Test]
        public void Basket_HasCapPerKind()
        {
            var farm = new FarmService(_f.Pets, _f.Care, _f.Time, _f.Bus, _wallet, new FarmConfig { BasketMaxPerKind = 4 });
            farm.Plant(0, CropKind.Strawberry);
            farm.Plant(1, CropKind.Strawberry);
            farm.Plant(2, CropKind.Strawberry);
            Advance(14);
            Assert.AreEqual(FarmResult.Ok, farm.Harvest(0, out int a));
            Assert.AreEqual(FarmResult.Ok, farm.Harvest(1, out int b));
            Assert.AreEqual(3, a);
            Assert.AreEqual(1, b, "giỏ chỉ còn chỗ cho 1 quả");
            Assert.AreEqual(FarmResult.BasketFull, farm.Harvest(2, out _));
            Assert.IsTrue(farm.IsRipe(2), "giỏ đầy: quả vẫn ở luống chờ");
        }

        [Test]
        public void EatFruit_AppliesEffects_CountsAsFeeding_RefusedKeepsFruit()
        {
            _farm.Plant(0, CropKind.Carrot);
            Advance(28);
            _farm.Harvest(0, out _);
            _f.Pets.SetNeedForDebug(NeedType.Satiety, 40f);
            _f.Pets.SetNeedForDebug(NeedType.Energy, 50f);
            int feeds = 0;
            _f.Bus.Subscribe<CareDone>(e =>
            {
                if (e.Kind == CareKind.Feed && e.Result == CareResult.Ok) feeds++;
            });
            Assert.IsTrue(_farm.CanEat(CropKind.Carrot, out _));
            Assert.AreEqual(CareResult.Ok, _farm.Eat(CropKind.Carrot));
            Assert.AreEqual(65f, _f.Pets.Current.Needs.Satiety, 0.01f, "cà rốt +25 no");
            Assert.AreEqual(62f, _f.Pets.Current.Needs.Energy, 0.01f, "cà rốt +12 năng lượng");
            Assert.AreEqual(2, _farm.InBasket(CropKind.Carrot));
            Assert.AreEqual(1, feeds, "ăn quả = 1 lần cho ăn (nhiệm vụ ngày, mẹo)");
            _f.Pets.SetNeedForDebug(NeedType.Satiety, 95f);
            Assert.IsFalse(_farm.CanEat(CropKind.Carrot, out string why));
            StringAssert.Contains("no", why);
            Assert.AreEqual(CareResult.Refused, _farm.Eat(CropKind.Carrot));
            Assert.AreEqual(2, _farm.InBasket(CropKind.Carrot), "bé không ăn thì quả vẫn còn trong giỏ");
            Assert.IsFalse(_farm.CanEat(CropKind.Pumpkin, out why), "giỏ không có bí ngô");
        }

        [Test]
        public void Blueberry_TrainsSpeed_ButNotWhenIll()
        {
            _farm.AddSeeds(CropKind.Blueberry, 2);
            _farm.Plant(0, CropKind.Blueberry);
            _farm.Plant(1, CropKind.Blueberry);
            Advance(48);
            _farm.Harvest(0, out _);
            _farm.Harvest(1, out _);
            Assert.AreEqual(8, _farm.InBasket(CropKind.Blueberry));
            _f.Pets.SetNeedForDebug(NeedType.Satiety, 30f);
            float speed = _f.Evo.Training.Get(TrainingAxis.Speed);
            Assert.AreEqual(CareResult.Ok, _farm.Eat(CropKind.Blueberry));
            Assert.AreEqual(speed + 2f, _f.Evo.Training.Get(TrainingAxis.Speed), 1e-3f, "việt quất: +2 điểm Tốc độ");
        }

        [Test]
        public void BuySeeds_NotEnoughCoins_BuysNothing()
        {
            _wallet.Coins = 10;
            Assert.AreEqual(FarmResult.NotEnoughCoins, _farm.BuySeeds(CropKind.Strawberry));
            Assert.AreEqual(3, _farm.Seeds(CropKind.Strawberry));
            Assert.AreEqual(10, _wallet.Coins);
            Assert.AreEqual(FarmResult.NoSeed, _farm.Plant(0, CropKind.Pumpkin));
            var noWallet = new FarmService(_f.Pets, _f.Care, _f.Time, _f.Bus);
            Assert.AreEqual(FarmResult.NotEnoughCoins, noWallet.BuySeeds(CropKind.Carrot));
        }

        [Test]
        public void ClockGoingBack_DoesNotShrinkGrowth()
        {
            _farm.Plant(0, CropKind.Carrot);
            Advance(1);
            float p = _farm.Progress01(0);
            _f.Time.UtcNow = _f.Time.UtcNow.AddHours(-5);   // đổi giờ máy lùi
            Assert.AreEqual(p, _farm.Progress01(0), 1e-5f, "cây đứng yên, không tụt");
            Assert.IsFalse(_farm.IsRipe(0));
        }

        [Test]
        public void Farm_PersistsInSave_OldSaveGetsAFreshFarm()
        {
            var save = new InMemorySaveService(new NewtonsoftSerializer());
            var time = new ManualTimeProvider(GardenFixture.T0);
            var cfg = GameConfig.CreateDefault();
            FarmService Open(out PetService pets)
            {
                var bus = new EventBus();
                pets = new PetService(time, new SeededRandom(5), save, bus, cfg);
                pets.LoadOrCreate("Kem");
                var health = new HealthService(pets, time, cfg);
                var evo = new EvolutionService(pets, health, time, bus, cfg);
                var care = new CareActionService(pets, health, evo, new GardenConfig(), time, bus);
                return new FarmService(pets, care, time, bus);
            }

            FarmService farm = Open(out _);
            farm.Plant(1, CropKind.Carrot);
            time.Advance(TimeSpan.FromHours(1));
            FarmService reopened = Open(out _);
            Assert.AreEqual(1, reopened.Seeds(CropKind.Carrot), "đã gieo 1 trong 2 hạt");
            Assert.AreEqual(2f / 14f, reopened.Progress01(1), 1e-3f, "tắt app cây vẫn lớn (1 giờ ẩm = 2 giờ lớn)");
            Assert.IsTrue(save.TryLoad(PetService.SaveKey, out GameSave g));
            Assert.AreEqual(GameSave.CurrentVersion, g.Version);
            Assert.IsNotNull(g.Farm);
            g.Farm = null;   // như file từ trước Phase 10.2
            g.Version = 7;
            save.Save(PetService.SaveKey, g);
            FarmService old = Open(out _);
            Assert.AreEqual(3, old.Seeds(CropKind.Strawberry), "file cũ: vườn rau mới + gói hạt khởi đầu");
            Assert.AreEqual(PlotStage.Empty, old.Stage(1));
        }

        [Test]
        public void Notification_CropRipe_IsPlannedWhenRipe()
        {
            DateTime now = GardenFixture.T0;   // 8:00 UTC, giờ trên máy = UTC: ngoài giờ yên tĩnh
            List<PlannedNotification> plan = NotificationPlanner.Plan(null, null, now, TimeSpan.Zero, GameConfig.CreateDefault(),
                                                                      new ExpressionConfig(), null, default, now.AddHours(3));
            Assert.AreEqual(1, plan.Count);
            Assert.AreEqual(PetAlertKind.CropRipe, plan[0].Kind);
            Assert.AreEqual(now.AddHours(3), plan[0].FireUtc);
            StringAssert.Contains("chín", plan[0].Title);
            Assert.AreEqual(0, NotificationPlanner.Plan(null, null, now, TimeSpan.Zero, GameConfig.CreateDefault(), new ExpressionConfig(),
                                                        null, default, now.AddHours(-1)).Count, "đã chín sẵn lúc rời game: không báo");
        }
    }
}
