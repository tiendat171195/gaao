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

    /// <summary>Vườn rau (Phase 10.2): gieo, lớn theo giờ thật 1 / 3 / 5 / 7 ngày, đất khô thì gần như đứng lại, hái vào giỏ, bé ăn quả, lưu file, thông báo.</summary>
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
            Assert.AreEqual(1, _farm.Seeds(CropKind.Blueberry));
            Assert.AreEqual(1, _farm.Seeds(CropKind.Pumpkin), "có sẵn 1 hạt cây 7 ngày");
            for (int i = 0; i < 3; i++) Assert.AreEqual(PlotStage.Empty, _farm.Stage(i));
            var again = new FarmService(_f.Pets, _f.Care, _f.Time, _f.Bus, _wallet);
            Assert.AreEqual(3, again.Seeds(CropKind.Strawberry), "không tặng lại lần 2");
            Assert.IsNull(_farm.Plot(3), "chỉ có 3 luống");
            Assert.AreEqual(FarmResult.BadPlot, _farm.Plant(-1, CropKind.Carrot));
        }

        [Test]
        public void Plant_GrowsWithRealTime_DrySoilAlmostStops()
        {
            Assert.AreEqual(FarmResult.Ok, _farm.Plant(0, CropKind.Strawberry));   // 24 giờ; gieo xong tưới luôn (ẩm 8 giờ)
            Assert.AreEqual(2, _farm.Seeds(CropKind.Strawberry));
            Assert.AreEqual(PlotStage.Seeded, _farm.Stage(0));
            Assert.IsTrue(_farm.IsWet(0));
            Assert.AreEqual(1f, _farm.Moisture01(0), 1e-3f);
            Assert.AreEqual(FarmResult.NotEmpty, _farm.Plant(0, CropKind.Carrot));
            Advance(3);   // ướt: 3 giờ thật = 3 giờ lớn
            Assert.AreEqual(3f / 24f, _farm.Progress01(0), 1e-3f);
            Assert.AreEqual(PlotStage.Sprout, _farm.Stage(0));
            Advance(5);
            Assert.AreEqual(8f / 24f, _farm.Progress01(0), 1e-3f);
            Assert.IsFalse(_farm.IsWet(0), "khô sau 8 giờ");
            Assert.AreEqual(0f, _farm.Wilt01(0), 1e-3f);
            Advance(4);   // khô: 4 giờ chỉ bằng 1 giờ lớn (chưa tới lượt sâu ở mốc này thì đúng bằng, có sâu thì chậm nữa)
            Assert.LessOrEqual(_farm.Progress01(0), 9f / 24f + 1e-3f);
            Assert.Greater(_farm.Progress01(0), 8.4f / 24f);
            Assert.Greater(_farm.Wilt01(0), 0.6f, "lá rũ dần");
            Assert.AreEqual(FarmResult.Ok, _farm.Water(0));
            Assert.AreEqual(0f, _farm.Wilt01(0), "tưới là tươi lại");
            Advance(200);
            Assert.AreEqual(PlotStage.Ripe, _farm.Stage(0), "bỏ quên thì chậm chứ không chết");
            Assert.IsTrue(_farm.IsRipe(0));
            Assert.IsTrue(_farm.AnyRipe);
            Assert.IsFalse(_farm.IsWet(0), "chín rồi thì không cần tưới");
            Assert.IsFalse(_farm.HasPest(0), "chín rồi thì sâu bỏ đi");
        }

        [Test]
        public void Water_TopsUpBelowHalf_NotBefore()
        {
            _farm.Plant(0, CropKind.Pumpkin);
            Advance(3);
            Assert.IsFalse(_farm.CanWater(0), "còn ẩm hơn nửa: chưa cần");
            Assert.AreEqual(FarmResult.AlreadyWet, _farm.Water(0));
            Advance(2);
            Assert.IsTrue(_farm.CanWater(0));
            Assert.AreEqual(FarmResult.Ok, _farm.Water(0), "vơi quá nửa: tưới thêm được, khỏi chờ khô");
            Assert.AreEqual(1f, _farm.Moisture01(0), 1e-3f);
            Assert.AreEqual(5f / 168f, _farm.Progress01(0), 1e-3f, "tưới không làm cây lớn vọt");
        }

        [Test]
        public void Stages_SevenLooks_InOrder_GrowingWithoutJumps()
        {
            var seen = new List<PlotStage>();
            float last = 0f;
            for (float k = 0f; k < 1f; k += 0.002f)
            {
                PlotStage st = CropStages.At(k);
                if (seen.Count == 0 || seen[seen.Count - 1] != st) seen.Add(st);
                if (st < PlotStage.Young) continue;
                float size = CropStages.Size(st, k);
                Assert.GreaterOrEqual(size, last - 1e-4f, "cây không bao giờ nhỏ lại");
                if (last > 0f) Assert.Less(size - last, 0.02f, "không nhảy cỡ ở mốc " + st);
                last = size;
            }
            Assert.AreEqual(PlotStage.Ripe, CropStages.At(1f));
            CollectionAssert.AreEqual(new[] { PlotStage.Seeded, PlotStage.Sprout, PlotStage.Young, PlotStage.Growing, PlotStage.Bloom, PlotStage.Fruiting }, seen);
            foreach (CropKind kind in FarmService.Kinds)
                for (int i = 1; i <= CropStages.Count; i++) Assert.IsNotEmpty(CropStages.Name(kind, (PlotStage)i));
        }

        /// <summary>Cho luống chín ngay (thử phần ăn quả, khỏi để bé nhịn đói cả tuần).</summary>
        private void Ripen(int i) => _f.Pets.Farm.Plots[i].GrownHours = _farm.Def(_f.Pets.Farm.Plots[i].Crop).GrowHours;

        /// <summary>Chăm 1 vụ: cứ `every` giờ ghé 1 lần, đất khô thì tưới, có sâu thì bắt. Trả (số giờ tới lúc chín, số lần tưới, số sâu).</summary>
        private (double hours, int waters, int pests) Tended(CropKind kind, double every)
        {
            _farm.AddSeeds(kind, 1);
            Assert.AreEqual(FarmResult.Ok, _farm.Plant(0, kind));
            double h = 0;
            int waters = 0, pests = 0;
            while (!_farm.IsRipe(0) && h < 900)
            {
                if (_farm.HasPest(0) && _farm.CatchPest(0) == FarmResult.Ok) pests++;
                if (_farm.CanWater(0) && _farm.Water(0) == FarmResult.Ok) waters++;
                Advance(every);
                h += every;
            }
            _farm.Harvest(0, out _);
            return (h, waters, pests);
        }

        [Test]
        public void Crops_Take_1_3_5_7_Days_NeverSooner()
        {
            // 25/12 (Dat: "tùy cây, từ 1 3 5 7 ngày ... phải chăm tưới nước hơn")
            var expect = new[] { (CropKind.Strawberry, 1, 1), (CropKind.Carrot, 3, 3), (CropKind.Blueberry, 5, 5), (CropKind.Pumpkin, 7, 7) };
            foreach ((CropKind kind, int days, int pests) in expect)
            {
                Assert.AreEqual(days, _farm.Def(kind).Days);
                (double h, int waters, int caught) = Tended(kind, 0.25);
                Assert.GreaterOrEqual(h, days * 24 - 0.01, kind + ": chăm kỹ mấy cũng không chín sớm hơn " + days + " ngày");
                Assert.LessOrEqual(h, days * 24 + 0.2 * pests + 0.5, kind + ": chăm đều thì đúng " + days + " ngày");
                Assert.AreEqual(pests, caught, kind + ": chừng mỗi ngày 1 con sâu");
                Assert.GreaterOrEqual(waters, days * 3 - 1, kind + ": phải tưới đều mỗi ngày");
            }
        }

        [Test]
        public void ThreeVisitsADay_IsEnough_OnceADayTakesAboutTwiceAsLong()
        {
            double Days(params double[] visits)
            {
                _farm.AddSeeds(CropKind.Pumpkin, 1);
                _farm.Plant(0, CropKind.Pumpkin);
                double t = visits[0];
                for (int k = 1; !_farm.IsRipe(0) && t < 3000; k++)
                {
                    double next = visits[k % visits.Length] + 24 * (k / visits.Length);
                    Advance(next - t);
                    t = next;
                    _farm.CatchPest(0);
                    _farm.Water(0);
                }
                _farm.Harvest(0, out _);
                return (t - visits[0]) / 24.0;
            }
            double three = Days(7, 14, 22), one = Days(20);
            Assert.That(three, Is.InRange(7.0, 8.5), "sáng, chiều, tối: gần đúng 7 ngày");
            Assert.That(one, Is.InRange(12.0, 19.0), "mỗi ngày 1 lần: lâu gấp đôi");
        }

        [Test]
        public void Pests_ComeWhileAppIsClosed_AndSlowTheCrop()
        {
            _farm.Plant(0, CropKind.Carrot);   // 72 giờ, sâu tới lần đầu lúc lớn ~20–42%
            Advance(110);   // tắt app mấy ngày, không tưới, không bắt sâu
            Assert.IsTrue(_farm.HasPest(0), "sâu tới lúc bạn đi vắng");
            Assert.IsFalse(_farm.IsRipe(0));
            float before = _farm.Progress01(0);
            Advance(1);
            Assert.AreEqual(0.125f / 72f, _farm.Progress01(0) - before, 1e-4f, "đất khô + có sâu: chỉ còn 1/8");
            _farm.CatchPest(0);
            _farm.Water(0);
            before = _farm.Progress01(0);
            Advance(0.2);
            Assert.AreEqual(0.2f / 72f, _farm.Progress01(0) - before, 1e-4f, "bắt sâu + tưới xong lớn lại bình thường");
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
                Advance(0.6);
                _farm.Stage(0);   // luống 0 đọc liên tục, luống 1 chỉ đọc 1 lần cuối
            }
            Assert.AreEqual(planted, b.UpdatedUtc);
            Assert.AreEqual(_farm.Progress01(0), _farm.Progress01(1), 1e-3f);
            Assert.AreEqual(_farm.HasPest(0), _farm.HasPest(1));
        }

        [TestCase(0, 6.0, 10.0)]    // trước 24/12: bí ngô 10 giờ
        [TestCase(1, 21.6, 36.0)]   // 24/12: bí ngô 36 giờ
        public void OldSave_KeepsProgress_NotRestarted(int rules, double grown, double was)
        {
            Assert.AreEqual(FarmResult.Ok, _farm.Plant(0, CropKind.Pumpkin));
            FarmData d = _f.Pets.Farm;
            d.GrowRules = rules;   // đã lớn 60%, đất khô
            d.Plots[0].GrownHours = grown;
            d.Plots[0].WetUntilUtc = _f.Time.UtcNow;
            d.Plots[0].UpdatedUtc = _f.Time.UtcNow;
            d.Seeds[(int)CropKind.Blueberry] = d.Seeds[(int)CropKind.Pumpkin] = 0;
            var again = new FarmService(_f.Pets, _f.Care, _f.Time, _f.Bus, _wallet);
            Assert.AreEqual((float)(grown / was), again.Progress01(0), 1e-3f, "đang lớn 60% thì vẫn 60%");
            Assert.IsTrue(again.IsWet(0), "đổi luật thì được tưới sẵn 1 lượt");
            Assert.AreEqual(FarmConfig.Rules, d.GrowRules);
            Assert.AreEqual(1, again.Seeds(CropKind.Blueberry), "vườn cũ hết hạt cây 5 / 7 ngày: tặng mỗi loại 1");
            Assert.AreEqual(1, again.Seeds(CropKind.Pumpkin));
            var third = new FarmService(_f.Pets, _f.Care, _f.Time, _f.Bus, _wallet);
            Assert.AreEqual((float)(grown / was), third.Progress01(0), 1e-3f, "chỉ đổi 1 lần");
            Assert.AreEqual(1, third.Seeds(CropKind.Pumpkin));
        }

        [Test]
        public void OldSave_RipeStaysRipe()
        {
            _farm.Plant(0, CropKind.Strawberry);
            FarmData d = _f.Pets.Farm;
            d.GrowRules = 1;
            d.Plots[0].GrownHours = 8;
            Assert.IsTrue(new FarmService(_f.Pets, _f.Care, _f.Time, _f.Bus, _wallet).IsRipe(0));
        }

        [Test]
        public void Pumpkin_RipeTimePredicted_ForNotification()
        {
            Assert.AreEqual(FarmResult.Ok, _farm.BuySeeds(CropKind.Pumpkin));
            Assert.AreEqual(15, _wallet.Coins);
            Assert.AreEqual(3, _farm.Seeds(CropKind.Pumpkin));
            _farm.Plant(0, CropKind.Pumpkin);   // 168 giờ
            DateTime t0 = _f.Time.UtcNow;
            Assert.AreEqual(t0.AddHours(8 + 160 * 4), _farm.RipeAtUtc(0).Value, "tưới 1 lần lúc gieo rồi bỏ: 8 giờ ẩm + 160 giờ lớn lúc khô (× 4)");
            Assert.AreEqual(TimeSpan.FromHours(168), _farm.TendedLeft(0).Value, "chăm đều: đúng 7 ngày");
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
        public void Pumpkin_RaisesHpAndAtk_ForGood_WithACap()
        {
            StatsConfig c = _f.Pets.Config.Stats;
            _farm.AddFruitForDebug(15);
            PetStats before = _f.Evo.Stats;
            float trained = 1f + _f.Evo.TrainedBonus;
            for (int i = 1; i <= 12; i++)
            {
                _f.Pets.SetNeedForDebug(NeedType.Satiety, 30f);
                Assert.AreEqual(CareResult.Ok, _farm.Eat(CropKind.Pumpkin));
                Assert.AreEqual(Math.Min(i, 10), _farm.TonicPercent);
            }
            PetStats after = _f.Evo.Stats;
            trained = (1f + _f.Evo.TrainedBonus) / trained;   // ăn cũng được điểm tập (G100), tách ra để đo riêng phần bí ngô
            Assert.AreEqual(before.Hp * 1.1f * trained, after.Hp, 0.01f, "Máu +10% là trần");
            Assert.AreEqual(before.Atk * 1.1f * trained, after.Atk, 0.01f);
            Assert.AreEqual(before.Def * trained, after.Def, 0.01f);
            Assert.AreEqual(before.Spd * trained, after.Spd, 0.01f);
            Assert.Greater(after.Power, before.Power);
            Assert.IsTrue(_farm.TonicFull);
            Assert.AreEqual(c.TonicMax, _f.Pets.Current.Growth.Tonic, "không cộng quá trần");
            Assert.Less(c.TonicStep * c.TonicMax, c.FormBonus * 0.5f, "chăm vườn có lợi nhưng không át dạng Adult");
            _f.Pets.SetNeedForDebug(NeedType.Satiety, 30f);
            trained = 1f + _f.Evo.TrainedBonus;
            _farm.Eat(CropKind.Strawberry);
            Assert.AreEqual(after.Hp * (1f + _f.Evo.TrainedBonus) / trained, _f.Evo.Stats.Hp, 0.01f, "quả khác không tăng chỉ số (ngoài điểm tập)");
        }

        [Test]
        public void Harvest_FillsBasket_PlotEmptyAgain()
        {
            _farm.Plant(2, CropKind.Strawberry);
            Assert.AreEqual(FarmResult.NotRipe, _farm.Harvest(2, out _));
            var got = new List<CropHarvested>();
            _f.Bus.Subscribe<CropHarvested>(e => got.Add(e));
            Advance(200);
            Assert.AreEqual(FarmResult.Ok, _farm.Harvest(2, out int n));
            Assert.AreEqual(4, n);
            Assert.AreEqual(4, _farm.InBasket(CropKind.Strawberry));
            Assert.AreEqual(1, got.Count);
            Assert.AreEqual(CropKind.Strawberry, got[0].Kind);
            Assert.AreEqual(PlotStage.Empty, _farm.Stage(2));
            Assert.AreEqual(FarmResult.Empty, _farm.Harvest(2, out _));
            Assert.AreEqual(FarmResult.Empty, _farm.Water(2));
        }

        [Test]
        public void Basket_HasCapPerKind()
        {
            var farm = new FarmService(_f.Pets, _f.Care, _f.Time, _f.Bus, _wallet, new FarmConfig { BasketMaxPerKind = 5 });
            farm.Plant(0, CropKind.Strawberry);
            farm.Plant(1, CropKind.Strawberry);
            farm.Plant(2, CropKind.Strawberry);
            Advance(200);
            Assert.AreEqual(FarmResult.Ok, farm.Harvest(0, out int a));
            Assert.AreEqual(FarmResult.Ok, farm.Harvest(1, out int b));
            Assert.AreEqual(4, a);
            Assert.AreEqual(1, b, "giỏ chỉ còn chỗ cho 1 quả");
            Assert.AreEqual(FarmResult.BasketFull, farm.Harvest(2, out _));
            Assert.IsTrue(farm.IsRipe(2), "giỏ đầy: quả vẫn ở luống chờ");
        }

        [Test]
        public void EatFruit_AppliesEffects_CountsAsFeeding_RefusedKeepsFruit()
        {
            _farm.Plant(0, CropKind.Carrot);
            Ripen(0);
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
            Assert.AreEqual(55f, _f.Pets.Current.Needs.Satiety, 0.01f, "cà rốt +15 no (26/12: vườn đỡ tiền ăn, không nuôi bé thay quầy)");
            Assert.AreEqual(62f, _f.Pets.Current.Needs.Energy, 0.01f, "cà rốt +12 năng lượng");
            Assert.AreEqual(5, _farm.InBasket(CropKind.Carrot));
            Assert.AreEqual(1, feeds, "ăn quả = 1 lần cho ăn (nhiệm vụ ngày, mẹo)");
            _f.Pets.SetNeedForDebug(NeedType.Satiety, 95f);
            Assert.IsFalse(_farm.CanEat(CropKind.Carrot, out string why));
            StringAssert.Contains("no", why);
            Assert.AreEqual(CareResult.Refused, _farm.Eat(CropKind.Carrot));
            Assert.AreEqual(5, _farm.InBasket(CropKind.Carrot), "bé không ăn thì quả vẫn còn trong giỏ");
            Assert.IsFalse(_farm.CanEat(CropKind.Pumpkin, out why), "giỏ không có bí ngô");
        }

        [Test]
        public void Blueberry_TrainsSpeed_ButNotWhenIll()
        {
            _farm.AddSeeds(CropKind.Blueberry, 2);
            _farm.Plant(0, CropKind.Blueberry);
            _farm.Plant(1, CropKind.Blueberry);
            Ripen(0);
            Ripen(1);
            _farm.Harvest(0, out _);
            _farm.Harvest(1, out _);
            Assert.AreEqual(16, _farm.InBasket(CropKind.Blueberry));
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
            _farm.Plant(1, CropKind.Pumpkin);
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
            Assert.AreEqual(1f / 72f, reopened.Progress01(1), 1e-3f, "tắt app cây vẫn lớn");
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
