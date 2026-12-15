using System;
using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Bếp nhỏ (Phase 13.4): 10 cặp quả = 10 món, nấu lấy quả trong giỏ, hộp món, sổ công thức, cho bé ăn món, món khoái.</summary>
    public class KitchenTests
    {
        private GardenFixture _f;
        private BondService _bond;
        private MemoryService _mem;
        private KitchenService _kitchen;
        private readonly List<object> _events = new List<object>();

        [SetUp]
        public void SetUp()
        {
            _f = new GardenFixture();
            _bond = new BondService(_f.Pets, _f.Health, _f.Time, _f.Bus, new TestWallet(), null, utc => utc);
            _mem = new MemoryService(_f.Pets, _f.Time, _f.Bus, new TestWallet());
            _kitchen = new KitchenService(_f.Pets, _f.Care, _f.Evo, _f.Bus);
            new FarmService(_f.Pets, _f.Care, _f.Time, _f.Bus, new TestWallet());   // tạo giỏ quả
            _events.Clear();
            _f.Bus.Subscribe<DishCooked>(e => _events.Add(e));
            _f.Bus.Subscribe<DishEaten>(e => _events.Add(e));
            _f.Bus.Subscribe<FavoriteFound>(e => _events.Add(e));
        }

        private void Basket(CropKind k, int n)
        {
            Assert.GreaterOrEqual(_kitchen.BoxTotal, 0);   // bếp tự chuẩn bị giỏ quả + hộp món
            _f.Pets.Farm.Basket[(int)k] = n;
        }

        [Test]
        public void Book_TenDishes_EveryPairCooksSomething()
        {
            var seen = new HashSet<DishKind>();
            for (int a = 0; a < 4; a++)
                for (int b = a; b < 4; b++)
                {
                    DishKind d = DishBook.Of((CropKind)a, (CropKind)b);
                    Assert.AreEqual(d, DishBook.Of((CropKind)b, (CropKind)a), "không kể thứ tự");
                    Assert.IsTrue(seen.Add(d), "mỗi cặp 1 món riêng");
                    Assert.IsNotEmpty(DishBook.Name(d));
                }
            Assert.AreEqual(DishBook.Count, seen.Count);
            Assert.AreEqual("Dâu tây + Dâu tây", DishBook.Recipe(DishKind.Smoothie));
        }

        [Test]
        public void Cook_TakesTwoFruits_FirstTimeGoesIntoRecipeBook()
        {
            Basket(CropKind.Strawberry, 3);
            Basket(CropKind.Carrot, 1);
            Assert.IsFalse(_kitchen.Known(DishKind.BerrySalad));
            Assert.AreEqual(CookResult.Ok, _kitchen.Cook(CropKind.Strawberry, CropKind.Carrot, out DishKind d));
            Assert.AreEqual(DishKind.BerrySalad, d);
            Assert.AreEqual(2, _f.Pets.Farm.Basket[(int)CropKind.Strawberry]);
            Assert.AreEqual(0, _f.Pets.Farm.Basket[(int)CropKind.Carrot]);
            Assert.AreEqual(1, _kitchen.InBox(DishKind.BerrySalad));
            Assert.IsTrue(_kitchen.Known(DishKind.BerrySalad));
            Assert.AreEqual(1, _kitchen.KnownCount);
            Assert.IsTrue(((DishCooked)_events[0]).New);
            Assert.AreEqual(CookResult.MissingFruit, _kitchen.Cook(CropKind.Strawberry, CropKind.Carrot, out _), "hết cà rốt");
            Assert.AreEqual(CookResult.Ok, _kitchen.Cook(CropKind.Strawberry, CropKind.Strawberry, out DishKind s));
            Assert.AreEqual(DishKind.Smoothie, s);
            Assert.AreEqual(CookResult.MissingFruit, _kitchen.Cook(CropKind.Strawberry, CropKind.Strawberry, out _), "món 2 quả giống nhau cần 2 quả");
        }

        [Test]
        public void Cook_BoxHasLimitPerDish()
        {
            Basket(CropKind.Pumpkin, 20);
            for (int i = 0; i < _kitchen.Config.MaxPerDish; i++) Assert.AreEqual(CookResult.Ok, _kitchen.Cook(CropKind.Pumpkin, CropKind.Pumpkin, out _));
            Assert.AreEqual(CookResult.BoxFull, _kitchen.Cook(CropKind.Pumpkin, CropKind.Pumpkin, out _));
            Assert.AreEqual(20 - 2 * _kitchen.Config.MaxPerDish, _f.Pets.Farm.Basket[(int)CropKind.Pumpkin], "đầy hộp thì không lấy quả");
        }

        [Test]
        public void Serve_StrongerThanFruit_TrainsBothAxes()
        {
            Basket(CropKind.Blueberry, 1);
            Basket(CropKind.Pumpkin, 1);
            _kitchen.Cook(CropKind.Blueberry, CropKind.Pumpkin, out DishKind d);
            Assert.AreEqual(DishKind.PumpkinTart, d);
            _f.Pets.SetNeedForDebug(NeedType.Satiety, 10f);
            _f.Pets.SetNeedForDebug(NeedType.Mood, 20f);
            float str = _f.Evo.Training.Strength, spd = _f.Evo.Training.Speed;
            Assert.AreEqual(CareResult.Ok, _kitchen.Serve(d));
            DishDef def = _kitchen.Def(d);
            Assert.AreEqual(10f + def.Satiety, _f.Pets.Current.Needs.Satiety, 0.5f);
            Assert.Greater(_f.Pets.Current.Needs.Mood, 20f + def.Mood - 0.5f);
            Assert.AreEqual(str + def.Strength, _f.Evo.Training.Strength, 0.01f);
            Assert.AreEqual(spd + def.Speed, _f.Evo.Training.Speed, 0.01f);
            Assert.AreEqual(0, _kitchen.InBox(d));
            Assert.AreEqual(1, _events.FindAll(o => o is DishEaten).Count);
            Assert.AreEqual(CareResult.Refused, _kitchen.Serve(d), "hết món");
        }

        [Test]
        public void Serve_RefusedWhenFull_DishKept()
        {
            Basket(CropKind.Carrot, 2);
            _kitchen.Cook(CropKind.Carrot, CropKind.Carrot, out DishKind d);
            _f.Pets.SetNeedForDebug(NeedType.Satiety, 100f);
            Assert.IsFalse(_kitchen.CanServe(d, out string why));
            StringAssert.Contains("no", why);
            Assert.AreEqual(CareResult.Refused, _kitchen.Serve(d));
            Assert.AreEqual(1, _kitchen.InBox(d));
        }

        [Test]
        public void FavoriteDish_Discovered_RecordedInMemories()
        {
            DishKind fav = _bond.FavoriteDish;
            _f.Pets.Farm.Dishes.Clear();
            for (int i = 0; i < DishBook.Count; i++) _f.Pets.Farm.Dishes.Add(0);
            _f.Pets.Farm.Dishes[(int)fav] = 2;
            DishKind other = (DishKind)(((int)fav + 1) % DishBook.Count);
            _f.Pets.Farm.Dishes[(int)other] = 1;
            _f.Pets.SetNeedForDebug(NeedType.Satiety, 5f);
            _kitchen.Serve(other);
            Assert.IsFalse(_bond.DishKnown);
            Assert.AreEqual(_f.Pets.Config.Bond.Points[(int)BondSource.Dish], _bond.Points - 3f, 1e-3f, "cho ăn + nấu cho bé");
            _f.Pets.SetNeedForDebug(NeedType.Satiety, 5f);
            _kitchen.Serve(fav);
            Assert.IsTrue(_bond.DishKnown);
            var found = (FavoriteFound)_events.Find(o => o is FavoriteFound);
            Assert.AreEqual(FavoriteKind.Dish, found.Kind);
            Assert.AreEqual((int)fav, found.Value);
            var kinds = new List<MemoryKind>();
            foreach (MemoryEntry m in _mem.Entries) kinds.Add(m.Kind);
            Assert.AreEqual(1, kinds.FindAll(k => k == MemoryKind.FirstDish).Count);
            Assert.AreEqual(1, kinds.FindAll(k => k == MemoryKind.FavoriteDish).Count);
            Assert.Less(kinds.IndexOf(MemoryKind.FirstDish), kinds.IndexOf(MemoryKind.FavoriteDish));
            Assert.IsNotEmpty(BondRules.DishHint(_f.Pets.Current.Hidden));
        }

        [Test]
        public void FavoriteDish_ByPersonality_MoodyAnything()
        {
            var moody = new HashSet<DishKind>();
            for (uint s = 0; s < 200; s++)
            {
                DishKind lazy = BondRules.FavoriteDish(new HiddenGenes { Seed = s * 2654435761U, Personality = Personality.Lazy });
                Assert.That(lazy == DishKind.PumpkinPie || lazy == DishKind.CarrotStew);
                moody.Add(BondRules.FavoriteDish(new HiddenGenes { Seed = s * 2654435761U, Personality = Personality.Moody }));
            }
            Assert.Greater(moody.Count, 6);
        }
    }

    /// <summary>Mong muốn của bé (Phase 13.1): nghĩ ra điều làm được, hợp tính cách; làm đúng thì thưởng; quá hạn thì buồn xíu.</summary>
    public class WishTests
    {
        private GardenFixture _f;
        private TestWallet _wallet;
        private BondService _bond;
        private WishService _wishes;
        private readonly List<WishChanged> _changes = new List<WishChanged>();
        private readonly List<WishFulfilled> _done = new List<WishFulfilled>();

        [SetUp]
        public void SetUp()
        {
            _f = new GardenFixture();
            _wallet = new TestWallet();
            _bond = new BondService(_f.Pets, _f.Health, _f.Time, _f.Bus, _wallet, null, utc => utc);
            _wishes = new WishService(_f.Pets, _f.Health, _f.Time, _f.Bus, new SeededRandom(9), _wallet, null, utc => utc);
            _changes.Clear();
            _done.Clear();
            _f.Bus.Subscribe<WishChanged>(e => _changes.Add(e));
            _f.Bus.Subscribe<WishFulfilled>(e => _done.Add(e));
            _f.Pets.SetNeedForDebug(NeedType.Hygiene, 100f);   // sạch + khỏe: không đòi tắm / ngủ trưa
            _f.Pets.SetNeedForDebug(NeedType.Energy, 100f);
        }

        private void Minutes(double m) => _f.Time.Advance(TimeSpan.FromMinutes(m));

        /// <summary>Chạy Update tới khi bé nghĩ ra mong muốn (tua từng phút, tối đa `max` phút).</summary>
        private WishState WaitWish(int max = 60)
        {
            for (int i = 0; i < max && _wishes.Current == null; i++)
            {
                _wishes.Update();
                if (_wishes.Current != null) break;
                Minutes(1);
            }
            return _wishes.Current;
        }

        [Test]
        public void FirstWish_AfterAFewMinutes_OnlyWhatCanBeDone()
        {
            Assert.IsFalse(_wishes.Update(), "lần đầu chỉ hẹn giờ");
            Minutes(2);
            _wishes.Update();
            Assert.IsNull(_wishes.Current, "chưa tới 3 phút");
            Minutes(1.5);
            Assert.IsTrue(_wishes.Update());
            WishState w = _wishes.Current;
            Assert.IsNotNull(w);
            Assert.AreEqual(WishKind.Cuddle, w.Kind, "không có quả, đồ chơi, trò, đi dạo, kho báu, món nấu; sạch + khỏe: chỉ còn muốn được vuốt ve");
            Assert.AreEqual(1, _changes.Count);
            Assert.IsFalse(_changes[0].Expired);
            StringAssert.Contains("vuốt ve", WishService.Text(w));
            Assert.IsNotEmpty(WishService.HowTo(w));
        }

        [Test]
        public void Cuddle_SixStrokes_Rewarded()
        {
            WishState w = WaitWish();
            Assert.AreEqual(WishKind.Cuddle, w.Kind);
            _f.Pets.SetNeedForDebug(NeedType.Mood, 40f);
            for (int i = 0; i < 5; i++)
            {
                _f.Care.Stroke();
                _f.Time.Advance(TimeSpan.FromSeconds(1));
            }
            Assert.IsNotNull(_wishes.Current, "mới 5 lượt");
            _f.Care.Stroke();
            Assert.IsNull(_wishes.Current);
            Assert.AreEqual(1, _done.Count);
            Assert.AreEqual(_wishes.Config.Coins, _wallet.Coins);
            Assert.AreEqual(1, _wishes.DoneTotal);
            Assert.Greater(_f.Pets.Current.Needs.Mood, 40f + _wishes.Config.Mood);
            Assert.That(_f.Pets.Bond.Memories.Exists(m => m.Kind == MemoryKind.Wishes && m.Value == 1), "lần đầu hiểu ý bé");
            Assert.GreaterOrEqual(_bond.Points, _f.Pets.Config.Bond.Points[(int)BondSource.Wish]);
        }

        [Test]
        public void Fruit_WrongFruitDoesNotCount_RightFruitDoes()
        {
            var farm = new FarmService(_f.Pets, _f.Care, _f.Time, _f.Bus, _wallet);
            Assert.AreEqual(0, farm.InBasket(CropKind.Pumpkin));
            _f.Pets.Farm.Basket[(int)CropKind.Carrot] = 3;
            _f.Pets.Farm.Basket[(int)CropKind.Pumpkin] = 3;
            WishState w = _wishes.WishNowForDebug(WishKind.Fruit);
            Assert.That(w.Value == (int)CropKind.Carrot || w.Value == (int)CropKind.Pumpkin, "chỉ đòi quả đang có trong giỏ");
            CropKind want = (CropKind)w.Value, other = want == CropKind.Carrot ? CropKind.Pumpkin : CropKind.Carrot;
            _f.Pets.SetNeedForDebug(NeedType.Satiety, 10f);
            farm.Eat(other);
            Assert.IsNotNull(_wishes.Current, "ăn nhầm quả");
            _f.Pets.SetNeedForDebug(NeedType.Satiety, 10f);
            farm.Eat(want);
            Assert.IsNull(_wishes.Current);
            Assert.AreEqual(1, _done.Count);
            Assert.AreEqual((int)want, _done[0].Value);
        }

        [Test]
        public void Expired_PetALittleSad_NextWishLater()
        {
            WishState w = WaitWish();
            Assert.IsNotNull(w);
            _f.Pets.SetNeedForDebug(NeedType.Mood, 50f);
            Minutes(_wishes.Config.LastsMinutes + 0.5);
            Assert.IsTrue(_wishes.Update());
            Assert.IsNull(_wishes.Current);
            Assert.IsTrue(_changes[_changes.Count - 1].Expired);
            Assert.Less(_f.Pets.Current.Needs.Mood, 50f - _wishes.Config.ExpireMood + 0.5f);
            Assert.AreEqual(0, _done.Count);
            Minutes(_wishes.Config.GapMinMinutes - 1);
            _wishes.Update();
            Assert.IsNull(_wishes.Current, "nghỉ ít nhất GapMin phút");
            Assert.IsNotNull(WaitWish(30));
        }

        [Test]
        public void NoWishes_WhileSleepingOrIll()
        {
            _wishes.Update();
            Minutes(5);
            _f.Pets.SetNeedForDebug(NeedType.Energy, 40f);
            _f.Pets.SetSleeping(true);
            _wishes.Update();
            Assert.IsNull(_wishes.Current, "bé đang ngủ");
            _f.Pets.SetSleeping(false);
            _f.Pets.SetNeglectForDebug(_f.Pets.Config.Health.SickAfterHours + 1);
            _wishes.Update();
            Assert.IsNull(_wishes.Current, "bé đang ốm");
        }

        [Test]
        public void DailyCap_ThenNewDay()
        {
            int made = 0;
            for (int i = 0; i < 2000 && made < 20; i++)
            {
                if (_wishes.Update() && _wishes.Current != null) made++;
                Minutes(5);
                if (_f.Time.UtcNow.Date != GardenFixture.T0.Date) break;
                _f.Pets.SetNeedForDebug(NeedType.Energy, 100f);
                _f.Pets.SetNeedForDebug(NeedType.Satiety, 100f);
                _f.Pets.SetNeedForDebug(NeedType.Mood, 100f);
            }
            Assert.LessOrEqual(_wishes.MadeToday, _wishes.Config.PerDay);
            Assert.LessOrEqual(made, _wishes.Config.PerDay, "mỗi ngày tối đa PerDay mong muốn");
        }

        [Test]
        public void Taste_PlayfulAsksForToysMore_LazyForNaps()
        {
            Assert.Greater(WishService.Taste(Personality.Playful, WishKind.Toy), WishService.Taste(Personality.Lazy, WishKind.Toy));
            Assert.Greater(WishService.Taste(Personality.Lazy, WishKind.Nap), WishService.Taste(Personality.Playful, WishKind.Nap));
            Assert.Greater(WishService.Taste(Personality.Shy, WishKind.Cuddle), 1.5f);
            _f.Pets.Current.Hidden.Personality = Personality.Playful;
            _f.Pets.Cosmetics.Toys.Add(ToyKind.Ball);
            int toys = 0;
            for (int i = 0; i < 300; i++)
                if (_wishes.WishNowForDebug().Kind == WishKind.Toy) toys++;
            Assert.That(toys, Is.InRange(150, 260), "hiếu động + có bóng: hơn nửa số lần đòi chơi (vuốt ve là lựa chọn còn lại)");
        }

        [Test]
        public void Trick_PerformKnownTrick()
        {
            var tricks = new TrickService(_f.Pets, _f.Health, _f.Time, _f.Bus, new SeededRandom(2), null, utc => utc);
            tricks.LearnAllForDebug();
            WishState w = _wishes.WishNowForDebug(WishKind.Trick);
            Assert.That(w.Value == (int)TrickKind.Sit || w.Value == (int)TrickKind.Spin);
            tricks.Perform((TrickKind)w.Value);
            Assert.IsNull(_wishes.Current);
            Assert.AreEqual(1, _done.Count);
        }

        [Test]
        public void Trick_HiddenWhenTricksDeferred()
        {
            var tricks = new TrickService(_f.Pets, _f.Health, _f.Time, _f.Bus, new SeededRandom(2), null, utc => utc);
            tricks.LearnAllForDebug();
            _wishes.CanTrick = () => Features.Tricks;   // như GameBootstrap; Phase 1 gác dạy trò
            Features.Reset();
            for (int i = 0; i < 200; i++) Assert.AreNotEqual(WishKind.Trick, _wishes.WishNowForDebug()?.Kind, "Phase 1: bé không đòi làm trò");
            _wishes.CanTrick = () => true;
            var seen = new HashSet<WishKind>();
            for (int i = 0; i < 200; i++) seen.Add(_wishes.WishNowForDebug().Kind);
            CollectionAssert.Contains(seen, WishKind.Trick, "bật lại dạy trò thì có");
        }

        [Test]
        public void WalkAndTreasureAndDish_NeedHooks()
        {
            _wishes.CanWalk = () => true;
            _wishes.TreasureLeft = () => true;
            _wishes.DishReady = () => true;
            var seen = new HashSet<WishKind>();
            for (int i = 0; i < 200; i++) seen.Add(_wishes.WishNowForDebug().Kind);
            CollectionAssert.IsSupersetOf(seen, new[] { WishKind.Walk, WishKind.Treasure, WishKind.Dish, WishKind.Cuddle });
            CollectionAssert.DoesNotContain(seen, WishKind.Toy, "chưa có đồ chơi");
            _wishes.WishNowForDebug(WishKind.Walk);
            _f.Bus.Publish(new WalkDone(0, 5f, 1, 0, -1, true));
            Assert.AreEqual(WishKind.Walk, _done[_done.Count - 1].Kind, "đi dạo nơi nào cũng được");
            _wishes.WishNowForDebug(WishKind.Treasure);
            _f.Bus.Publish(new TreasureDug(DigPrize.Coins));
            Assert.AreEqual(WishKind.Treasure, _done[_done.Count - 1].Kind);
        }

        [Test]
        public void Wish_SavedAndLoaded()
        {
            WishState w = _wishes.WishNowForDebug(WishKind.Cuddle);
            var again = new GardenFixture(save: _f.Save, time: _f.Time);
            Assert.IsNotNull(again.Pets.Bond.Wish);
            Assert.AreEqual(w.Kind, again.Pets.Bond.Wish.Kind);
            Assert.AreEqual(w.ExpireUtc, again.Pets.Bond.Wish.ExpireUtc);
        }

        [Test]
        public void DailyQuest_UnderstandPet()
        {
            var daily = new DailyService(_f.Pets, _f.Time, _f.Bus, _wallet, _f.Layout, toLocal: utc => utc, hasWishes: () => true);
            Assert.IsNotNull(daily.Quests);
            _f.Pets.Daily.Quests.Clear();
            _f.Pets.Daily.Quests.Add(new QuestState { Kind = QuestKind.Wish, Target = 2, Coins = 20 });
            _f.Bus.Publish(new WishFulfilled(WishKind.Cuddle, -1, 5, 1));
            _f.Bus.Publish(new WishFulfilled(WishKind.Bath, -1, 5, 2));
            Assert.IsTrue(daily.Quests[0].Done);
            StringAssert.Contains("Hiểu ý bé", DailyService.QuestText(daily.Quests[0]));
        }
    }
}
