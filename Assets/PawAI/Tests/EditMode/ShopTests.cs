using System;
using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Economy;
using PawAI.Garden;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>
    /// Quầy hàng làm lại (18/12): túi đồ lưu trong file (bản 16, có gói quà chào mừng), thức ăn phải mua (khay chỉ đưa món còn trong túi,
    /// bát cứu đói khi hết tiền), đồ chơi 1 lần (pháo hoa: bé ngắm / núp sau cây / chui bụi / trốn góc theo tính bé, quen dần bớt sợ),
    /// thuốc / vitamin / nước tăng lực, và khung cân bằng thu / chi (EconomyForecast).
    /// </summary>
    public class ShopTests
    {
        private static readonly DateTime T0 = new DateTime(2026, 11, 26, 3, 0, 0, DateTimeKind.Utc);   // 10:00 giờ Việt Nam
        private static readonly Func<DateTime, DateTime> Vietnam = utc => utc.AddHours(7);

        private ManualTimeProvider _time;
        private EventBus _bus;
        private GameConfig _cfg;
        private InMemorySaveService _save;
        private PetService _pets;
        private HealthService _health;
        private EvolutionService _evo;
        private EconomyService _eco;
        private ShopService _shop;
        private CareActionService _care;
        private MealService _meals;

        [SetUp]
        public void SetUp()
        {
            _time = new ManualTimeProvider(T0);
            _bus = new EventBus();
            _cfg = GameConfig.CreateDefault();
            _save = new InMemorySaveService(new NewtonsoftSerializer());
            Boot();
        }

        private void Boot()
        {
            _pets = new PetService(_time, new SeededRandom(31), _save, _bus, _cfg);
            _pets.LoadOrCreate("Kem");
            _health = new HealthService(_pets, _time, _cfg);
            _evo = new EvolutionService(_pets, _health, _time, _bus, _cfg);
            _eco = new EconomyService(_pets, new MockAdService(_cfg.Economy.MockAdSeconds), _time, _bus, _cfg, null, Vietnam);
            _shop = new ShopService(_pets, _health, _eco, _time, _bus, _cfg, null, Vietnam, 5);
            _care = new CareActionService(_pets, _health, _evo, new GardenConfig(), _time, _bus);
            _meals = new MealService(_pets, _care, _time, _bus) { Pantry = _shop };
        }

        private int Price(ShopGood g) => ShopCatalog.Of(g).Price;

        private void Empty()
        {
            foreach (ShopGoodDef d in ShopCatalog.All) _shop.DebugGive(d.Good, -_shop.Count(d.Good));
        }

        // ------------------------------------------------------------------ danh mục

        [Test]
        public void Catalog_ThreeShelves_FoodCoversEveryTrayDish_AndSlotsAreModelFiles()
        {
            Assert.GreaterOrEqual(ShopCatalog.OnShelf(ShopShelf.Food).Count, 6, "hạt, cá, táo, sữa, pate, cháo");
            Assert.GreaterOrEqual(ShopCatalog.OnShelf(ShopShelf.Toy).Count, 2);
            Assert.GreaterOrEqual(ShopCatalog.OnShelf(ShopShelf.Care).Count, 4);
            foreach (FoodKind k in FoodBook.Tray)
            {
                ShopGood? g = FoodBook.Of(k).Good;
                Assert.IsTrue(g.HasValue && ShopCatalog.Sells(g.Value), k + ": món khay phải bán ở quầy");
                Assert.AreEqual(k, FoodBook.OfGood(g.Value));
            }
            Assert.AreEqual(ShopGood.Porridge, FoodBook.Of(FoodKind.Porridge).Good, "cháo cho bé ốm cũng phải mua");
            var names = new HashSet<string>();
            foreach (ShopGoodDef d in ShopCatalog.All)
            {
                Assert.Greater(d.Price, 0, d.Name);
                Assert.Greater(d.Pack, 0, d.Name);
                Assert.IsFalse(string.IsNullOrEmpty(d.Note), d.Name);
                Assert.IsTrue(d.Slot.StartsWith("Shop_"), d.Slot);
                Assert.IsTrue(names.Add(d.Slot), "trùng file model " + d.Slot);
                Assert.IsNotNull(PropCatalog.Get(d.Slot), d.Slot + ": chưa có ô model (Resources/Garden/Props)");
            }
            // 1 bữa không quá rẻ cũng không quá đắt so với thu 1 ngày (Docs/ECONOMY.md)
            foreach (ShopGoodDef d in ShopCatalog.OnShelf(ShopShelf.Food)) Assert.That(d.UnitPrice, Is.InRange(5f, 15f), d.Name);
        }

        // ------------------------------------------------------------------ túi đồ + mua

        [Test]
        public void Bag_NewPlayer_GetsWelcomeFood_SavedWithGame()
        {
            Assert.AreEqual(16, GameSave.CurrentVersion);
            Assert.AreEqual(6, _shop.Count(ShopGood.Kibble));
            Assert.AreEqual(2, _shop.Count(ShopGood.Milk));
            Assert.AreEqual(1, _shop.Count(ShopGood.Vitamin));
            Assert.AreEqual(ShopRefusal.None, _shop.Buy(ShopGood.Pate));
            Boot();   // tắt app mở lại
            Assert.AreEqual(3, _shop.Count(ShopGood.Pate), "túi đồ nằm trong file lưu");
            Assert.AreEqual(200 - Price(ShopGood.Pate), _eco.Coins);
        }

        [Test]
        public void Buy_AddsWholePack_ChargesOnce_RefusesWhenPoorOrFull()
        {
            var bought = new List<ShopPurchased>();
            _bus.Subscribe<ShopPurchased>(bought.Add);
            Assert.AreEqual(ShopRefusal.None, _shop.Buy(ShopGood.Kibble));
            Assert.AreEqual(6 + ShopCatalog.Of(ShopGood.Kibble).Pack, _shop.Count(ShopGood.Kibble));
            Assert.AreEqual(200 - Price(ShopGood.Kibble), _eco.Coins);
            Assert.AreEqual(1, bought.Count);

            _eco.TrySpend(_eco.Coins - 5, "thử");
            Assert.AreEqual(ShopRefusal.NotEnoughCoins, _shop.Buy(ShopGood.Fish));
            Assert.AreEqual(5, _eco.Coins, "không đủ tiền thì không trừ gì");
            Assert.AreEqual(0, _shop.Count(ShopGood.Fish));

            _eco.Add(5000, "thử");
            _shop.DebugGive(ShopGood.FireworksBig, ShopCatalog.Of(ShopGood.FireworksBig).MaxStock);
            Assert.AreEqual(ShopRefusal.BagFull, _shop.CheckBuy(ShopGood.FireworksBig), "chặn mua dồn");
        }

        [Test]
        public void Bag_KeptWhenPetDies()
        {
            _shop.Buy(ShopGood.FireworksSmall);
            _pets.SetNeglectForDebug(_cfg.Health.DeathAfterHours + 1);
            Assert.IsFalse(_pets.HasPet);
            Assert.AreEqual(1, _shop.Count(ShopGood.FireworksSmall));
            Assert.AreEqual(UseRefusal.NoPet, _shop.CheckUse(ShopGood.FireworksSmall));
        }

        // ------------------------------------------------------------------ khay chòi ăn lấy từ túi

        [Test]
        public void Tray_TakesOnePortionPerMeal_OutOfStockRefuses()
        {
            _pets.SetNeedForDebug(NeedType.Satiety, 20f);
            Assert.AreEqual(CareResult.Ok, _meals.FeedTray(FoodKind.Kibble, out FoodKind served));
            Assert.AreEqual(FoodKind.Kibble, served);
            Assert.AreEqual(5, _shop.Count(ShopGood.Kibble), "mỗi bữa 1 bát");
            Assert.AreEqual(0, _shop.Count(ShopGood.Fish));
            _pets.SetNeedForDebug(NeedType.Satiety, 20f);
            Assert.AreEqual(CareResult.Refused, _meals.FeedTray(FoodKind.Fish, out _), "chưa mua cá thì khay không có cá");
            Assert.AreEqual(20f, _pets.Current.Needs.Satiety, 0.01f);
            StringAssert.Contains("hết cá", _meals.WhyNot(FoodKind.Fish));
            _shop.Buy(ShopGood.Fish);
            Assert.AreEqual(CareResult.Ok, _meals.FeedTray(FoodKind.Fish, out _));
            Assert.AreEqual(2, _shop.Count(ShopGood.Fish));
            Assert.IsFalse(_meals.LastWasRation);
        }

        [Test]
        public void Tray_Pate_IsRichestMeal()
        {
            FoodDef pate = FoodBook.Of(FoodKind.Pate);
            foreach (FoodKind k in FoodBook.Tray)
                if (k != FoodKind.Pate)
                {
                    Assert.Greater(pate.Satiety, FoodBook.Of(k).Satiety - 0.01f, k.ToString());
                    Assert.Greater(pate.Mood, FoodBook.Of(k).Mood, k.ToString());
                }
            _shop.Buy(ShopGood.Pate);
            _pets.SetNeedForDebug(NeedType.Satiety, 30f);
            Assert.AreEqual(CareResult.Ok, _meals.FeedTray(FoodKind.Pate, out _));
            Assert.AreEqual(70f, _pets.Current.Needs.Satiety, 0.01f);
        }

        [Test]
        public void Tray_IllPet_NeedsBoughtPorridge()
        {
            _pets.SetNeglectForDebug(_cfg.Health.SickAfterHours + 1);
            _pets.SetNeedForDebug(NeedType.Satiety, 50f);
            Assert.AreEqual(CareResult.Refused, _meals.FeedTray(FoodKind.Kibble, out FoodKind served), "ốm chỉ ăn cháo, túi chưa có cháo (còn tiền mua)");
            Assert.AreEqual(FoodKind.Porridge, served);
            _shop.Buy(ShopGood.Porridge);
            Assert.AreEqual(CareResult.Ok, _meals.FeedTray(FoodKind.Kibble, out served));
            Assert.AreEqual(FoodKind.Porridge, served);
            Assert.AreEqual(2, _shop.Count(ShopGood.Porridge));
            Assert.AreEqual(6, _shop.Count(ShopGood.Kibble), "bé ốm không đụng tới hạt");
        }

        [Test]
        public void Ration_OnlyWhenBrokeHungryAndEmpty_LimitedPerDay()
        {
            Empty();
            _pets.SetNeedForDebug(NeedType.Satiety, 20f);
            Assert.IsTrue(_meals.TrayEmpty);
            Assert.IsFalse(_meals.RationReady, "còn tiền mua thì phải mua, không phát cứu đói");
            Assert.AreEqual(CareResult.Refused, _meals.FeedTray(FoodKind.Kibble, out _));

            _eco.TrySpend(_eco.Coins - (ShopCatalog.CheapestFoodPrice - 1), "thử");
            Assert.IsTrue(_meals.RationReady);
            Assert.AreEqual(CareResult.Ok, _meals.FeedTray(FoodKind.Pate, out FoodKind served));
            Assert.AreEqual(FoodKind.Kibble, served, "cứu đói là bát hạt");
            Assert.IsTrue(_meals.LastWasRation);
            Assert.AreEqual(55f, _pets.Current.Needs.Satiety, 0.01f);
            Assert.IsFalse(_meals.RationReady, "no hơn mức đói thì thôi");

            for (int i = 1; i < _cfg.Economy.RationsPerDay; i++)
            {
                _pets.SetNeedForDebug(NeedType.Satiety, 20f);
                Assert.AreEqual(CareResult.Ok, _meals.FeedTray(FoodKind.Kibble, out _));
            }
            _pets.SetNeedForDebug(NeedType.Satiety, 20f);
            Assert.AreEqual(0, _shop.RationsLeftToday);
            Assert.AreEqual(CareResult.Refused, _meals.FeedTray(FoodKind.Kibble, out _), "hết lượt cứu đói hôm nay");

            _time.Advance(TimeSpan.FromHours(24));
            _pets.Tick();
            _pets.SetNeedForDebug(NeedType.Satiety, 20f);
            Assert.AreEqual(_cfg.Economy.RationsPerDay, _shop.RationsLeftToday, "sang ngày có lượt mới");
        }

        // ------------------------------------------------------------------ thuốc, vitamin, nước tăng lực

        [Test]
        public void Medicine_ColdCuresSick_NotCritical_StrongCuresBoth()
        {
            _pets.UseFreeMedicine();
            _eco.Add(1000, "thử");
            _shop.Buy(ShopGood.Medicine);
            Assert.AreEqual(UseRefusal.NotIll, _shop.CheckUse(ShopGood.Medicine), "khỏe thì cất thuốc trong túi");
            _pets.SetNeglectForDebug(_cfg.Health.SickAfterHours + 1);
            Assert.AreEqual(UseRefusal.None, _shop.Use(ShopGood.Medicine));
            Assert.IsTrue(_health.IsRecovering);
            Assert.AreEqual(TreatmentKind.Medicine, _pets.Current.Health.Recovery.Method);
            Assert.AreEqual(0, _shop.Count(ShopGood.Medicine));
            _shop.Buy(ShopGood.Medicine);
            Assert.AreEqual(UseRefusal.AlreadyMedicated, _shop.Use(ShopGood.Medicine));
            Assert.AreEqual(1, _shop.Count(ShopGood.Medicine), "từ chối thì không mất thuốc");

            _pets.SetNeglectForDebug(_cfg.Health.CriticalAfterHours + 1);
            _pets.Current.Health.Recovery = null;
            Assert.AreEqual(HealthStage.Critical, _health.Stage);
            Assert.AreEqual(UseRefusal.TooSick, _shop.Use(ShopGood.Medicine), "nguy kịch cần thuốc đặc trị");
            _shop.Buy(ShopGood.StrongMedicine);
            Assert.AreEqual(UseRefusal.None, _shop.Use(ShopGood.StrongMedicine));
            Assert.IsTrue(_health.IsRecovering);
            Assert.AreEqual(Price(ShopGood.StrongMedicine), _health.MedicineCost);
        }

        [Test]
        public void Medicine_FirstIllness_OneFreeBottle()
        {
            Assert.AreEqual(Price(ShopGood.Medicine), _shop.PriceOf(ShopGood.Medicine), "khỏe: giá thường");
            _pets.SetNeglectForDebug(_cfg.Health.SickAfterHours + 1);
            Assert.AreEqual(0, _shop.PriceOf(ShopGood.Medicine), "lần ốm đầu: tặng thuốc cảm");
            Assert.AreEqual(Price(ShopGood.StrongMedicine), _shop.PriceOf(ShopGood.StrongMedicine), "không tặng lọ đặc trị khi chỉ ốm thường");
            Assert.AreEqual(ShopRefusal.None, _shop.Buy(ShopGood.Medicine));
            Assert.AreEqual(200, _eco.Coins);
            Assert.AreEqual(1, _shop.Count(ShopGood.Medicine));
            Assert.IsFalse(_pets.FreeMedicineAvailable);
            Assert.AreEqual(Price(ShopGood.Medicine), _shop.PriceOf(ShopGood.Medicine), "lần sau trả tiền");
            Assert.AreEqual(UseRefusal.None, _shop.Use(ShopGood.Medicine));
        }

        [Test]
        public void Vitamin_OncePerDay_EnergyDrink_GivesEnergy()
        {
            _pets.SetNeedForDebug(NeedType.Energy, 40f);
            _pets.SetNeedForDebug(NeedType.Mood, 40f);
            Assert.AreEqual(UseRefusal.None, _shop.Use(ShopGood.Vitamin));
            Assert.AreEqual(40f + _cfg.Economy.VitaminEnergy, _pets.Current.Needs.Energy, 0.01f);
            Assert.AreEqual(40f + _cfg.Economy.VitaminMood, _pets.Current.Needs.Mood, 0.01f);
            _shop.Buy(ShopGood.Vitamin);
            Assert.AreEqual(UseRefusal.AlreadyToday, _shop.Use(ShopGood.Vitamin));
            _time.Advance(TimeSpan.FromHours(24));
            _pets.SetNeedForDebug(NeedType.Energy, 40f);
            Assert.AreEqual(UseRefusal.None, _shop.Use(ShopGood.Vitamin), "sang ngày uống tiếp được");

            _shop.Buy(ShopGood.EnergyDrink);
            _pets.SetNeedForDebug(NeedType.Energy, 30f);
            Assert.AreEqual(UseRefusal.None, _shop.Use(ShopGood.EnergyDrink));
            Assert.AreEqual(30f + _cfg.Economy.EnergyDrinkEnergy, _pets.Current.Needs.Energy, 0.01f);
            _shop.Buy(ShopGood.EnergyDrink);
            _pets.SetNeedForDebug(NeedType.Energy, 95f);
            Assert.AreEqual(UseRefusal.NotNeeded, _shop.Use(ShopGood.EnergyDrink));
            _pets.SetNeedForDebug(NeedType.Energy, 30f);
            _pets.SetSleeping(true);
            Assert.AreEqual(UseRefusal.Sleeping, _shop.Use(ShopGood.EnergyDrink));
            Assert.AreEqual(UseRefusal.AtTray, _shop.CheckUse(ShopGood.Kibble), "thức ăn cho ở khay chòi ăn");
        }

        // ------------------------------------------------------------------ đồ chơi 1 lần: pháo hoa, đèn trời

        [Test]
        public void Fireworks_UsedOnce_ShowStarts_PetLearnsToBeLessScared()
        {
            var shows = new List<ToyShowStarted>();
            _bus.Subscribe<ToyShowStarted>(shows.Add);
            _shop.Buy(ShopGood.FireworksSmall);
            Assert.AreEqual(UseRefusal.None, _shop.Use(ShopGood.FireworksSmall));
            Assert.AreEqual(0, _shop.Count(ShopGood.FireworksSmall), "dùng 1 lần là hết");
            Assert.AreEqual(1, shows.Count);
            Assert.AreEqual(3, shows[0].Rockets);
            Assert.AreEqual(1, _pets.Current.FireworksSeen);
            Assert.AreEqual(UseRefusal.NoneLeft, _shop.Use(ShopGood.FireworksSmall));

            _shop.Buy(ShopGood.SkyLantern);
            _shop.Use(ShopGood.SkyLantern);
            Assert.AreEqual(ShowReaction.Admire, shows[1].Reaction, "đèn trời không nổ: bé nào cũng ngắm");
            Assert.AreEqual(1, _pets.Current.FireworksSeen, "đèn trời không tính là xem pháo");

            _shop.Buy(ShopGood.FireworksBig);
            _pets.SetSleeping(true);
            Assert.AreEqual(UseRefusal.Sleeping, _shop.Use(ShopGood.FireworksBig));
            _pets.SetSleeping(false);
            _pets.SetNeglectForDebug(_cfg.Health.SickAfterHours + 1);
            Assert.AreEqual(UseRefusal.Ill, _shop.Use(ShopGood.FireworksBig), "bé ốm: để bé nghỉ");
            Assert.AreEqual(1, _shop.Count(ShopGood.FireworksBig));
        }

        [Test]
        public void ShowRules_ShyTimidHides_BraveFieryAdmires_BigScarier_HabitDulls()
        {
            float shy = ShowRules.Fear(ShopGood.FireworksSmall, 0.15f, Personality.Shy, 0, 0.5);
            float brave = ShowRules.Fear(ShopGood.FireworksSmall, 0.85f, Personality.Fiery, 0, 0.5);
            Assert.AreNotEqual(ShowReaction.Admire, ShowRules.React(shy, true, 0.2));
            Assert.AreEqual(ShowReaction.Admire, ShowRules.React(brave, true, 0.2));
            Assert.Greater(ShowRules.Fear(ShopGood.FireworksBig, 0.5f, Personality.Calm, 0, 0.5),
                           ShowRules.Fear(ShopGood.FireworksSmall, 0.5f, Personality.Calm, 0, 0.5), "pháo lớn đáng sợ hơn");
            Assert.Less(ShowRules.Fear(ShopGood.FireworksSmall, 0.3f, Personality.Shy, 5, 0.5), shy, "xem nhiều lần thì quen");
            Assert.AreEqual(0f, ShowRules.Fear(ShopGood.SkyLantern, 0f, Personality.Shy, 0, 1));

            Assert.AreEqual(ShowReaction.PeekTree, ShowRules.React(0.5f, true, 0.1), "hơi sợ: núp sau cây ló đầu ngó");
            Assert.AreEqual(ShowReaction.HideBush, ShowRules.React(0.7f, true, 0.1), "sợ: chui bụi");
            Assert.AreEqual(ShowReaction.HideCorner, ShowRules.React(0.7f, true, 0.9), "hoặc trốn vào góc chòi");
            Assert.AreEqual(ShowReaction.HideCorner, ShowRules.React(0.7f, false, 0.1), "không có bụi gần: trốn góc chòi");
            Assert.AreEqual(ShowReaction.HideCorner, ShowRules.React(0.95f, true, 0.1), "sợ lắm: vào góc chòi");

            // 4 cách xem đều có thể xảy ra với bé trung bình (đủ ngẫu nhiên)
            var seen = new HashSet<ShowReaction>();
            var rng = new Random(3);
            foreach (Personality p in Enum.GetValues(typeof(Personality)))
                for (int i = 0; i < 40; i++)
                    seen.Add(ShowRules.React(ShowRules.Fear(ShopGood.FireworksBig, (float)rng.NextDouble(), p, rng.Next(3), rng.NextDouble()), true, rng.NextDouble()));
            Assert.AreEqual(4, seen.Count);
        }

        [Test]
        public void Fireworks_MoodFollowsReaction()
        {
            _shop.ReactionOverride = ShowReaction.Admire;
            _shop.Buy(ShopGood.FireworksSmall);
            _pets.SetNeedForDebug(NeedType.Mood, 50f);
            _shop.Use(ShopGood.FireworksSmall);
            Assert.AreEqual(50f + _cfg.Economy.ShowAdmireMood, _pets.Current.Needs.Mood, 0.01f);
            _shop.ReactionOverride = ShowReaction.HideCorner;
            _shop.Buy(ShopGood.FireworksSmall);
            _pets.SetNeedForDebug(NeedType.Mood, 50f);
            _shop.Use(ShopGood.FireworksSmall);
            Assert.AreEqual(50f + _cfg.Economy.ShowHideMood, _pets.Current.Needs.Mood, 0.01f, "sợ trốn: hơi tụt vui");
        }

        [Test]
        public void ShowReactions_OnlyFromShop_NotPickedByBrain()
        {
            foreach (HabitKind k in new[] { HabitKind.ShowWatch, HabitKind.ShowPeekTree, HabitKind.ShowHideBush, HabitKind.ShowHideCorner })
            {
                Assert.IsTrue(HabitService.IsShowReaction(k), k.ToString());
                Assert.AreEqual(HabitService.ShowSeconds, HabitService.SecondsOf(k), k.ToString());
            }
            Assert.IsFalse(HabitService.IsShowReaction(HabitKind.HideBush));
            Assert.AreEqual(VoiceMood.Surprise, HabitService.VoiceOf(HabitKind.ShowWatch));
            Assert.AreEqual(VoiceMood.Sad, HabitService.VoiceOf(HabitKind.ShowHideCorner));
            foreach (Species sp in (Species[])Enum.GetValues(typeof(Species)))
                foreach (HabitKind k in HabitService.HabitsOf(sp))
                    Assert.IsFalse(HabitService.IsShowReaction(k), sp + " tự chọn " + k);
        }

        [Test]
        public void ShopOnByDefault_FoodMustBeBought()
        {
            Features.Reset();
            Assert.IsTrue(Features.Shop, "18/12: thức ăn phải mua → quầy luôn mở");
        }

        [Test]
        public void Menu_OnlyFoodFireworksMedicineBagStoneGems_OldShopHidden()
        {
            Features.Reset();
            CollectionAssert.AreEqual(new[] { ShopEntry.Food, ShopEntry.OneTimeToys, ShopEntry.Care, ShopEntry.Bag, ShopEntry.Stone, ShopEntry.Gems }, ShopMenu.Entries(),
                                      "Dat 18/12: làm lại quầy, không giữ các phần trước đó (phụ kiện, trang trí, đồ chơi vườn, hạt giống, quảng cáo)");
            // 3 kệ chỉ có thức ăn / pháo hoa + đèn trời / thuốc + vitamin + nước tăng lực
            foreach (ShopGoodDef d in ShopCatalog.OnShelf(ShopShelf.Toy))
                Assert.IsTrue(d.Good == ShopGood.FireworksSmall || d.Good == ShopGood.FireworksBig || d.Good == ShopGood.SkyLantern, d.Name);
            foreach (ShopGoodDef d in ShopCatalog.OnShelf(ShopShelf.Care))
                Assert.IsTrue(d.Good == ShopGood.Medicine || d.Good == ShopGood.StrongMedicine || d.Good == ShopGood.Vitamin || d.Good == ShopGood.EnergyDrink, d.Name);
            foreach (ShopGoodDef d in ShopCatalog.OnShelf(ShopShelf.Food)) Assert.IsNotNull(FoodBook.OfGood(d.Good), d.Name);
        }

        [Test]
        public void Menu_OldEntriesComeBackOnlyWithTheirSwitch()
        {
            try
            {
                Features.EnableAll();
                Assert.AreEqual(12, ShopMenu.Entries().Count);
                CollectionAssert.DoesNotContain(ShopMenu.Entries(false), ShopEntry.Seeds, "chưa có vườn rau thì không bán hạt");
                Features.Reset();
                Features.DurableGoods = true;
                CollectionAssert.IsSubsetOf(new[] { ShopEntry.GardenToys, ShopEntry.Accessories, ShopEntry.Decor }, ShopMenu.Entries());
                CollectionAssert.DoesNotContain(ShopMenu.Entries(), ShopEntry.AdCoins);
            }
            finally { Features.Reset(); }
        }

        // ------------------------------------------------------------------ cân bằng thu / chi (Docs/ECONOMY.md)

        [Test]
        public void Forecast_EarnAndSpend_StayInBand()
        {
            Features.Reset();
            foreach (PlayerProfile p in PlayerProfile.All)
            {
                ForecastResult r = EconomyForecast.Run(p), hoard = EconomyForecast.Run(p, splurge: false);
                Assert.Greater(r.MinBalance, 80f, p.Name + ": không bao giờ cạn ví vì tiền ăn");
                float net = hoard.AvgDailyIncome(3, 29) - hoard.AvgSpendNoCosmetics(3, 29);
                Assert.That(net, Is.InRange(3f, 45f), p.Name + ": dư mỗi ngày (thu đều − ăn, thuốc bổ), còn chỗ cho thưởng nhiệm vụ / battle pass");
                Assert.Less(r.Days[29].Balance, 1500f, p.Name + ": không dư tiền quá nhiều sau 30 ngày");
                Assert.Less(hoard.Days[29].Balance, 3500f, p.Name + ": kể cả khi không mua thêm gì");
                Assert.AreEqual(0, r.CosmeticsTotal, "đồ lâu dài đang gác: không tính là chỗ tiêu");
                Assert.AreEqual(0f, r.Days[10].Seeds, "hạt giống không bán: nhặt khi săn");
            }
            ForecastResult casual = EconomyForecast.Run(PlayerProfile.Casual), normal = EconomyForecast.Run(PlayerProfile.Normal);
            ForecastResult hard = EconomyForecast.Run(PlayerProfile.Hardcore);
            Assert.That(casual.AvgFood(3, 29), Is.InRange(5f, 20f), "chơi ít vẫn mua đủ ăn");
            Assert.That(normal.AvgDailyIncome(3, 29), Is.InRange(45f, 90f));
            Assert.Greater(hard.AvgSpendNoCosmetics(3, 29), normal.AvgSpendNoCosmetics(3, 29), "chơi nhiều thì tiêu nhiều");
            // tháp là nguồn Coin 1 lần lớn nhất của người cày: không được vượt hẳn thu đều (bản 18/12 bỏ sót nguồn này)
            Assert.Less(hard.AvgTower(3, 29), hard.AvgDailyIncome(3, 29) * 0.6f);
            Assert.Greater(EconomyForecast.FruitSatietyPerCoin(new FarmConfig()), 0f);
            // quả vườn không rẻ hơn hẳn đồ ăn mua (trồng rau không thay hẳn quầy)
            float kibble = FoodBook.Of(FoodKind.Kibble).Satiety / ShopCatalog.Of(ShopGood.Kibble).UnitPrice;
            Assert.Less(EconomyForecast.FruitSatietyPerCoin(new FarmConfig()), kibble * 1.3f);
            // 26/12 (Dat: "Giảm tỉ lệ rớt hạt giống đi"): hạt vừa sức 3 luống, vườn đỡ tiền ăn chứ không nuôi bé thay quầy
            Assert.That(normal.AvgSeedsFound(3, 29), Is.InRange(0.4f, 1f), "người chơi thường nhặt chừng 1 hạt mỗi 1 đến 2 ngày");
            Assert.That(normal.AvgFruitShare(3, 29), Is.InRange(0.3f, 0.75f));
            Assert.Greater(normal.AvgFood(3, 29), normal.AvgDailyIncome(3, 29) * 0.25f, "đồ ăn là khoản chi thật");
            // sau 3 tháng ví người chơi bình thường không phình
            foreach (PlayerProfile p in PlayerProfile.All)
                Assert.Less(EconomyForecast.Run(p, 90).Days[89].Balance, 1500f, p.Name + ": 90 ngày");
            Assert.That(EconomyForecast.PacksTheBedsTake(new FarmConfig()), Is.InRange(0.2f, 0.4f), "3 luống, cây 1 đến 7 ngày: chừng 3 đến 4 ngày hết 1 gói hạt");
        }

        private static ForecastResult Pass(Func<ForecastResult> off)
        {
            Features.BattlePass = false;
            try { return off(); }
            finally { Features.BattlePass = true; }
        }

        [Test]
        public void Forecast_FollowsFeatureSwitches()
        {
            try
            {
                Features.Reset();
                ForecastResult now = EconomyForecast.Run(PlayerProfile.Normal);
                Features.EnableAll();
                ForecastResult all = EconomyForecast.Run(PlayerProfile.Normal);
                Assert.Greater(all.AvgDailyIncome(3, 29), now.AvgDailyIncome(3, 29), "bật quảng cáo thì thu nhiều hơn");
                Assert.AreEqual(2410f, all.CosmeticsTotal, 0.5f, "đồ lâu dài bán lại: có chỗ tiêu 1 lần");
                Assert.IsTrue(all.AllCosmeticsDay < 0 || all.AllCosmeticsDay > 5, "không sắm hết trong vài ngày đầu (-1 = 30 ngày chưa sắm đủ)");
                Assert.Greater(all.Days[10].Seeds, 0f);
                Features.Reset();
                Assert.That(now.AvgDailyIncome(3, 29) - Pass(() => EconomyForecast.Run(PlayerProfile.Normal)).AvgDailyIncome(3, 29), Is.InRange(8f, 16f), "đường thường của battle pass: chừng 15 Coin mỗi ngày trở lại");
                PlayerProfile vip = PlayerProfile.Normal;
                vip.Vip = true;
                Assert.Less(EconomyForecast.Run(vip, 90).Days[89].Balance, 1800f, "có VIP 3 tháng liền ví vẫn không phình");
                Features.Tower = false;
                Assert.AreEqual(0f, EconomyForecast.Run(PlayerProfile.Normal).AvgTower(0, 29));
            }
            finally { Features.Reset(); }
        }
    }
}
