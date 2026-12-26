using System;
using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Nhịp mấy ngày đầu (Phase 23, Docs/PACING_PROPOSAL.md): lưới đỡ người mới, file cũ, thưởng khi lớn.</summary>
    public class NewbieSafetyTests
    {
        private static readonly DateTime T0 = new DateTime(2026, 11, 26, 8, 0, 0, DateTimeKind.Utc);
        private ManualTimeProvider _time;
        private InMemorySaveService _save;
        private EventBus _bus;
        private GameConfig _cfg;
        private PetService _pets;
        private HealthService _health;
        private EvolutionService _evo;

        private sealed class TestSeeds : ISeedBag
        {
            public readonly Dictionary<CropKind, int> Bag = new Dictionary<CropKind, int>();

            public void AddSeeds(CropKind kind, int count)
            {
                Bag.TryGetValue(kind, out int n);
                Bag[kind] = n + count;
            }
        }

        private sealed class TestCosmetics : ICosmeticsGrant
        {
            public readonly HashSet<DecorKind> Decor = new HashSet<DecorKind>();
            public readonly HashSet<AccessoryKind> Acc = new HashSet<AccessoryKind>();
            public bool Grant(AccessoryKind a) => Acc.Add(a);
            public bool Grant(DecorKind d) => Decor.Add(d);
            public int PriceOf(AccessoryKind a) => 120;
            public int PriceOf(DecorKind d) => 80;
        }

        [TearDown]
        public void ResetFeatures() => Features.Reset();

        [SetUp]
        public void SetUp()
        {
            _time = new ManualTimeProvider(T0);
            _save = new InMemorySaveService(new NewtonsoftSerializer());
            _bus = new EventBus();
            _cfg = GameConfig.CreateDefault();
            Open();
        }

        private void Open()
        {
            _pets = new PetService(_time, new SeededRandom(11), _save, _bus, _cfg);
            _pets.LoadOrCreate("Kem");
            _health = new HealthService(_pets, _time, _cfg);
            _evo = new EvolutionService(_pets, _health, _time, _bus, _cfg);
        }

        [Test]
        public void NeedsDecay_SlowerFirst72Hours()
        {
            float start = _pets.Current.Needs.Satiety;
            _time.Advance(TimeSpan.FromHours(4));
            _pets.Tick();
            Assert.AreEqual(start - 4 * _cfg.Needs.SatietyDecayPerHour * 0.75f, _pets.Current.Needs.Satiety, 0.05f, "3 ngày đầu hao ×0,75");
            Assert.AreEqual(0.75f, NeedsSimulator.DecayFactor(10, _cfg.Needs), 1e-6f);
            Assert.AreEqual(1f, NeedsSimulator.DecayFactor(72.5, _cfg.Needs), 1e-6f, "sau 72 giờ: tốc độ chuẩn");
        }

        [Test]
        public void DiedWhileAway_EggReadyOnReturn()
        {
            _time.Advance(TimeSpan.FromDays(9));   // vắng lâu: bé mất trong lúc vắng
            _pets.Tick();
            Assert.IsFalse(_pets.HasPet);
            Assert.IsNotNull(_pets.Egg);
            Assert.LessOrEqual(_pets.Egg.ReadyAtUtc, _time.UtcNow, "quay lại là trứng nở được ngay");
            Assert.IsNotNull(_pets.HatchEgg("Mít"));
        }

        [Test]
        public void OldSave_GrowthFromAge_NoFreeMedicine()
        {
            _time.Advance(TimeSpan.FromHours(30));
            _pets.Tick();
            Assert.IsTrue(_save.TryLoad(PetService.SaveKey, out GameSave g));
            g.Version = 11;
            g.FreeMedicineGiven = false;
            g.Pet.Growth.GrowthHours = 0;
            g.Pet.Growth.Stage = EvolutionStage.Teen;
            _save.Save(PetService.SaveKey, g);
            Open();
            Assert.AreEqual(30, _evo.GrowthHours, 0.1, "file cũ: giờ lớn = tuổi thật");
            Assert.AreEqual(EvolutionStage.Teen, _evo.Stage, "không lùi giai đoạn");
            Assert.IsFalse(_pets.FreeMedicineAvailable, "thuốc tặng chỉ cho người chơi mới");
        }

        [Test]
        public void Rewards_EachStage_CoinsSeedsDecorCrown()
        {
            Features.EnableAll();   // tính năng đã gác ở Phase 1 (bản Phase 1: FeaturesTests)
            var wallet = new TestWallet();
            var seeds = new TestSeeds();
            var cos = new TestCosmetics();
            var rewards = new List<GrowthRewarded>();
            _bus.Subscribe<GrowthRewarded>(rewards.Add);
            using (new GrowthService(_evo, _bus, _cfg, wallet, seeds, cos))
            {
                int[] c = _cfg.Economy.EvolveCoins;
                PetData pet = _pets.Current;
                _bus.Publish(new PetEvolved(pet, EvolutionStage.Baby, EvolutionStage.Child, AdultForm.None));
                Assert.AreEqual(c[0], wallet.Coins);
                _bus.Publish(new PetEvolved(pet, EvolutionStage.Child, EvolutionStage.Teen, AdultForm.None));
                Assert.AreEqual(c[0] + c[1], wallet.Coins);
                Assert.AreEqual(_cfg.Economy.TeenBlueberrySeeds, seeds.Bag[CropKind.Blueberry]);
                _bus.Publish(new PetEvolved(pet, EvolutionStage.Teen, EvolutionStage.Adult, AdultForm.Water));
                Assert.AreEqual(c[0] + c[1] + c[2], wallet.Coins);
                Assert.IsTrue(cos.Decor.Contains(DecorKind.Windmill));
                _bus.Publish(new PetEvolved(pet, EvolutionStage.Adult, EvolutionStage.Ultimate, AdultForm.Water));
                Assert.AreEqual(c[0] + c[1] + c[2] + c[3], wallet.Coins);
                Assert.AreEqual(1, cos.Acc.Count, "Vương miện");
                Assert.AreEqual(4, rewards.Count);
                StringAssert.Contains("Coin", rewards[0].Text);
            }
        }

        [Test]
        public void AdultGift_IsAlwaysSomethingTheGardenDoesNotHaveYet()
        {
            foreach (AdultForm f in (AdultForm[])Enum.GetValues(typeof(AdultForm)))
            {
                Assert.AreNotEqual(DecorKind.FlowerArch, GrowthService.DecorFor(f), f + ": vòm hồng đã đứng sẵn trong vườn, tặng nữa thì không thấy gì mới");
                Assert.AreNotEqual(DecorKind.Bench, GrowthService.DecorFor(f), f + ": ghế gỗ cũng đứng sẵn từ đầu");
            }
            Assert.AreEqual(DecorKind.Lanterns, GrowthService.DecorFor(AdultForm.Light));
            Assert.AreEqual(DecorKind.Windmill, GrowthService.DecorFor(AdultForm.Steel), "Dat 23/12");
        }

        [Test]
        public void Rewards_Phase1_CrownBecomesCoins()
        {
            Features.Reset();
            var wallet = new TestWallet();
            var cos = new TestCosmetics();
            using (new GrowthService(_evo, _bus, _cfg, wallet, null, cos))
            {
                _bus.Publish(new PetEvolved(_pets.Current, EvolutionStage.Adult, EvolutionStage.Ultimate, AdultForm.Water));
                Assert.AreEqual(0, cos.Acc.Count, "không tặng phụ kiện");
                Assert.AreEqual(_cfg.Economy.EvolveCoins[3] + _cfg.Economy.UltimateGiftCoins, wallet.Coins, "Coin lên Ultimate + Coin thay vương miện");
            }
        }

        [Test]
        public void Rewards_AlreadyOwnedDecor_BecomesCoins()
        {
            var wallet = new TestWallet();
            var cos = new TestCosmetics();
            cos.Decor.Add(DecorKind.Lanterns);
            using (new GrowthService(_evo, _bus, _cfg, wallet, null, cos))
            {
                _bus.Publish(new PetEvolved(_pets.Current, EvolutionStage.Teen, EvolutionStage.Adult, AdultForm.Fire));
                Assert.AreEqual(_cfg.Economy.EvolveCoins[2] + 80, wallet.Coins);
            }
        }

        [Test]
        public void Events_GiveGrowthMinutes()
        {
            using (var growth = new GrowthService(_evo, _bus, _cfg))
            {
                _bus.Publish(new CareDone(CareKind.Feed, CareResult.Ok, null));
                _bus.Publish(new CareDone(CareKind.Feed, CareResult.Refused, "no"));
                _bus.Publish(new WalkDone(0, 5f, 1, 0, -1, true));
                _bus.Publish(new BattleEnded(3, true));
                _bus.Publish(new BattleEnded(3, false));
                Assert.AreEqual(5 + 25 + 25, _evo.GrowthHours * 60, 1e-6);
                growth.TutorialDone();
                Assert.AreEqual(5 + 25 + 25 + 60, _evo.GrowthHours * 60, 1e-6);
            }
        }
    }
}
