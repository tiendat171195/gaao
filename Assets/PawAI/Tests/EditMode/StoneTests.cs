using System;
using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Economy;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Đá chọn hệ (GDD G89) + mua bằng tiền thật (G90): hỏi đúng lúc, không mất đá oan, không thu tiền 2 lần, không mất hàng.</summary>
    public class StoneTests
    {
        private static readonly DateTime T0 = new DateTime(2026, 12, 26, 3, 0, 0, DateTimeKind.Utc);
        private ManualTimeProvider _time;
        private EventBus _bus;
        private GameConfig _cfg;
        private FlakySave _save;
        private PetService _pets;
        private EvolutionService _evo;
        private EconomyService _eco;
        private ShopService _shop;
        private GemWallet _gems;
        private TestStore _store;
        private TestReceiptChecker _checker;
        private PaymentService _pay;
        private List<PayStep> _steps;

        /// <summary>File lưu trong RAM, bật Full thì ghi file game bị lỗi (máy đầy bộ nhớ).</summary>
        private sealed class FlakySave : ISaveService
        {
            private readonly InMemorySaveService _in = new InMemorySaveService(new NewtonsoftSerializer());
            public bool Full;
            public int Writes;
            public bool Exists(string key) => _in.Exists(key);
            public void Save<T>(string key, T data)
            {
                if (key == PetService.SaveKey)
                {
                    Writes++;
                    if (Full) throw new System.IO.IOException("đầy bộ nhớ");
                }
                _in.Save(key, data);
            }
            public bool TryLoad<T>(string key, out T data) => _in.TryLoad(key, out data);
            public void Delete(string key) => _in.Delete(key);
        }

        [SetUp]
        public void SetUp()
        {
            Features.Reset();
            _time = new ManualTimeProvider(T0);
            _cfg = GameConfig.CreateDefault();
            _save = new FlakySave();
            Boot();
        }

        /// <summary>Mở app: dựng lại mọi thứ từ file lưu (gọi lại = tắt hẳn rồi mở).</summary>
        private void Boot(bool startStore = true)
        {
            _bus = new EventBus();
            _pets = new PetService(_time, new SeededRandom(7), _save, _bus, _cfg);
            _pets.LoadOrCreate("Kem");
            var health = new HealthService(_pets, _time, _cfg);
            _evo = new EvolutionService(_pets, health, _time, _bus, _cfg);
            _eco = new EconomyService(_pets, new MockAdService(_cfg.Economy.MockAdSeconds), _time, _bus, _cfg);
            _shop = new ShopService(_pets, health, _eco, _time, _bus, _cfg);
            _gems = new GemWallet(_pets, _bus);
            _store = new TestStore(_save);
            _checker = new TestReceiptChecker();
            _pay = new PaymentService(_store, _checker, _pets, _gems, _bus);
            _steps = new List<PayStep>();
            _bus.Subscribe<PaymentStepped>(e => _steps.Add(e.Step));
            if (startStore) _pay.Start();
        }

        private void ToElementTime()
        {
            for (int i = 0; i < 6 && !_evo.AsksElement; i++)
            {
                if (_evo.IsEvolutionPending) Assert.IsTrue(_evo.Evolve());
                else _evo.AddGrowthHoursForDebug(_evo.HoursToNext + 0.01);
            }
            Assert.IsTrue(_evo.AsksElement);
        }

        private void Wait(float seconds)
        {
            for (float t = 0f; t < seconds; t += 0.25f) _pay.Update(0.25f);
        }

        private int Stones => _shop.Count(ShopGood.StoneFire);

        // ------------------------------------------------------------------ đá

        [Test]
        public void Asks_OnlyWhenTeenIsReadyToBecomeAdult()
        {
            Assert.IsFalse(_evo.AsksElement);
            _evo.AddGrowthHoursForDebug(_evo.HoursToNext + 0.01);
            Assert.IsTrue(_evo.IsEvolutionPending);
            Assert.IsFalse(_evo.AsksElement, "Baby lên Child chưa có hệ: không hỏi");
            ToElementTime();
            Assert.AreEqual(EvolutionStage.Teen, _evo.Stage);
            Features.ElementStone = false;
            Assert.IsFalse(_evo.AsksElement, "tắt tính năng: chạm là lớn như cũ");
            Features.Reset();
            Assert.IsTrue(_evo.Evolve());
            Assert.IsFalse(_evo.AsksElement, "Adult rồi thì thôi");
        }

        [Test]
        public void NoStone_FollowsTodaysRule()
        {
            ToElementTime();
            AdultForm lean = _evo.LeaningForm;
            _shop.DebugGive(ShopGood.StoneFire, 1);
            Assert.IsTrue(_evo.Evolve());
            Assert.AreEqual(lean, _evo.Form, "không chọn: theo thang đo như trước");
            Assert.IsFalse(_pets.Current.Growth.FormByStone);
            Assert.AreEqual(1, Stones, "không dùng thì đá còn nguyên");
        }

        [TestCase(AdultForm.Fire)]
        [TestCase(AdultForm.Water)]
        [TestCase(AdultForm.Light)]
        [TestCase(AdultForm.Steel)]
        [TestCase(AdultForm.Shadow)]
        public void Stone_GivesExactlyTheChosenElement(AdultForm want)
        {
            ToElementTime();
            ShopGood mine = ElementStones.Of(want);
            Assert.AreEqual(want, ElementStones.FormOf(mine));
            foreach (AdultForm f in EvolutionRules.Forms)
                if (f != want) _shop.DebugGive(ElementStones.Of(f), 1);
            Assert.IsFalse(_evo.ChooseElement(want), "có đá hệ khác cũng không dùng thay được");
            _shop.DebugGive(mine, 2);
            Assert.IsFalse(_evo.ChooseElement(AdultForm.None));
            Assert.IsTrue(_evo.ChooseElement(want));
            Assert.AreEqual(want, _evo.NextElement, "lễ tiến hóa mang màu hệ đã chọn");
            Assert.AreEqual(2, _shop.Count(mine), "chưa lớn thì chưa trừ đá");
            Assert.IsTrue(_evo.Evolve());
            Assert.AreEqual(want, _evo.Form);
            Assert.AreEqual(1, _shop.Count(mine), "dùng 1 lần là hết viên đó");
            Boot();
            Assert.AreEqual(want, _evo.Form, "mở lại app vẫn đúng hệ");
            foreach (AdultForm f in EvolutionRules.Forms) Assert.AreEqual(1, _evo.StonesOf(f), f + ": đá hệ khác không bị đụng tới");
            _evo.AddGrowthHoursForDebug(24 * 30);
            Assert.AreEqual(want, _evo.LeaningForm, "lớn tiếp vẫn giữ hệ");
        }

        [Test]
        public void Stone_AppKilledDuringTheCeremony_KeepsStoneAndAsksAgain()
        {
            ToElementTime();
            _shop.DebugGive(ShopGood.StoneFire, 1);
            Assert.IsTrue(_evo.ChooseElement(AdultForm.Fire));
            _pets.Save();
            Boot();   // tắt app ở giây 5 của lễ
            Assert.AreEqual(1, Stones);
            Assert.AreEqual(AdultForm.None, _evo.Chosen);
            Assert.IsTrue(_evo.AsksElement, "mở lại thì hỏi lại từ đầu");
        }

        [Test]
        public void Stone_IsSpentInTheSameSaveAsTheEvolution()
        {
            ToElementTime();
            _shop.DebugGive(ShopGood.StoneFire, 1);
            _evo.ChooseElement(AdultForm.Fire);
            int before = _save.Writes;
            int writesAtBag = -1;
            _bus.Subscribe<BagChanged>(e => writesAtBag = _save.Writes);
            _bus.Subscribe<PetEvolved>(e => Assert.IsTrue(_save.TryLoad(PetService.SaveKey, out GameSave g) && g.Pet.Growth.Form == AdultForm.Fire && g.Bag.Counts[(int)ShopGood.StoneFire] == 0));
            _evo.Evolve();
            Assert.AreEqual(before + 1, writesAtBag, "1 lần lưu duy nhất chứa cả hệ mới lẫn đá đã trừ");
        }

        [Test]
        public void WaitingForever_LosesNothing()
        {
            ToElementTime();
            double hours = _evo.GrowthHours;
            for (int i = 0; i < 12; i++)
            {
                foreach (NeedType n in new[] { NeedType.Satiety, NeedType.Hygiene, NeedType.Energy, NeedType.Mood }) _pets.Care(n, 100f);
                _time.Advance(TimeSpan.FromHours(6));
                _pets.Tick();
            }
            Assert.IsTrue(_evo.AsksElement, "3 ngày không trả lời: vẫn chờ, không tự chọn thay");
            Assert.Greater(_evo.GrowthHours, hours + 60, "giờ lớn vẫn tích tiếp trong lúc chờ");
        }

        [Test]
        public void Stone_And_Ledger_SurviveDeath()
        {
            _shop.DebugGive(ShopGood.StoneFire, 1);
            _pets.Purchases.Add("test:abc");
            _pets.SetNeglectForDebug(_cfg.Health.DeathAfterHours + 1);
            Assert.IsFalse(_pets.HasPet);
            _pets.MakeEggReadyForDebug();
            _pets.HatchEgg("Miu");
            Boot();
            Assert.AreEqual(1, Stones, "bé mất, đá chưa dùng vẫn còn");
            Assert.IsTrue(_pets.Purchases.Has("test:abc"));
        }

        [Test]
        public void FiveStones_SamePrice_OnePictureEach_NoneOutsideTheFive()
        {
            var forms = new List<AdultForm>();
            foreach (ShopGoodDef d in ShopCatalog.OnShelf(ShopShelf.Stone))
            {
                Assert.AreEqual(ShopCatalog.StonePrice, d.Price, d.Name);
                Assert.AreEqual(ShopCatalog.StoneGems, d.GemPrice, d.Name);
                Assert.AreEqual(1, d.Pack);
                forms.Add(ElementStones.FormOf(d.Good));
            }
            CollectionAssert.AreEqual(EvolutionRules.Forms, forms);
            Assert.AreEqual(AdultForm.None, ElementStones.FormOf(ShopGood.Kibble));
            Assert.AreEqual(ShopRefusal.NotSold, _shop.CheckBuy(ShopGood.StoneAny));
        }

        [Test]
        public void GiftStone_IsSwappedForOneOfTheFive_InOneSave()
        {
            Assert.IsFalse(_shop.PickStone(AdultForm.Water), "không có viên nào để đổi");
            Assert.AreEqual(ShopRefusal.NotSold, _shop.Buy(ShopGood.StoneAny), "chỉ được tặng");
            _shop.Deliver(ShopGood.StoneAny, 2);
            Assert.IsFalse(_shop.PickStone(AdultForm.None));
            int writes = _save.Writes, coins = _eco.Coins;
            Assert.IsTrue(_shop.PickStone(AdultForm.Water));
            Assert.AreEqual(writes + 1, _save.Writes);
            Boot();
            Assert.AreEqual(1, _shop.Count(ShopGood.StoneAny), "đá chung trong file cũ / quà chưa chọn: còn nguyên, chọn lúc nào cũng được");
            Assert.AreEqual(1, _evo.StonesOf(AdultForm.Water));
            Assert.AreEqual(coins, _eco.Coins);
            ToElementTime();
            Assert.IsFalse(_evo.ChooseElement(AdultForm.Fire), "phải đổi ra viên của hệ đó trước");
            Assert.IsTrue(_shop.PickStone(AdultForm.Fire));
            Assert.IsTrue(_evo.ChooseElement(AdultForm.Fire));
            Assert.IsFalse(_shop.PickStone(AdultForm.Light), "mỗi viên đổi 1 lần");
        }

        [Test]
        public void Shop_SellsStoneForCoins_NotUsableFromBag()
        {
            int price = ShopCatalog.Of(ShopGood.StoneFire).Price;
            _eco.TrySpend(_eco.Coins, "test");
            _eco.Add(price - 1, "test");
            Assert.AreEqual(ShopRefusal.NotEnoughCoins, _shop.Buy(ShopGood.StoneFire));
            _eco.Add(1, "test");
            Assert.AreEqual(ShopRefusal.None, _shop.Buy(ShopGood.StoneFire));
            Assert.AreEqual(0, _eco.Coins);
            Assert.AreEqual(1, Stones);
            Assert.AreEqual(UseRefusal.AtEvolution, _shop.Use(ShopGood.StoneFire));
            Assert.AreEqual(1, Stones);
            CollectionAssert.Contains(ShopMenu.Entries(), ShopEntry.Stone);
            Features.ElementStone = false;
            CollectionAssert.DoesNotContain(ShopMenu.Entries(), ShopEntry.Stone);
            Features.Reset();
        }

        /// <summary>Đá phải đắt (không mua nổi ngay lần đầu bé lên Adult) mà vẫn dành dụm được bằng Coin (không ép nạp tiền).</summary>
        [Test]
        public void Price_IsDear_ButReachableWithCoinsOnly()
        {
            int price = ShopCatalog.Of(ShopGood.StoneFire).Price;
            foreach (PlayerProfile p in PlayerProfile.All)
            {
                ForecastResult hoard = EconomyForecast.Run(p, splurge: false);
                int adult = p.EvolveDays[2];
                Assert.Less(hoard.Days[adult].Balance, price, p.Name + ": bé đầu tiên lên Adult thì chưa đủ Coin");
                int day = hoard.Days.FindIndex(d => d.Balance >= price);
                Assert.That(day, Is.InRange(adult + 3, 30), p.Name + ": để dành thì trong 1 tháng là có 1 viên");
            }
        }

        // ------------------------------------------------------------------ tiền thật

        [Test]
        public void Pay_HappyPath_DeliversOnceAndClosesTheOrder()
        {
            Assert.AreEqual("49.000 ₫", _pay.PriceOf(StoreProducts.Gems50));
            Assert.AreEqual(PayBlock.None, _pay.Buy(StoreProducts.Gems50));
            Assert.AreEqual(PayBlock.Busy, _pay.Buy(StoreProducts.Gems50), "bấm 2 lần không ra 2 đơn");
            Wait(2f);
            Assert.AreEqual(50, _gems.Gems);
            Assert.AreEqual(0, _store.Unfinished, "đã báo cửa hàng là giao xong");
            CollectionAssert.AreEqual(new[] { PayStep.Paying, PayStep.Checking, PayStep.Delivered }, _steps);
            Assert.AreEqual(PayBlock.None, _pay.CheckBuy(StoreProducts.Gems50), "mua tiếp được");
            Boot();
            Assert.AreEqual(50, _gems.Gems, "mở lại app: không giao thêm");
        }

        [Test]
        public void Pay_CancelOrDecline_NothingChanges()
        {
            foreach (TestOutcome o in new[] { TestOutcome.Cancel, TestOutcome.Decline })
            {
                _store.Outcome = o;
                _pay.Buy(StoreProducts.Gems50);
                Wait(2f);
                Assert.AreEqual(0, _gems.Gems);
                Assert.AreEqual(PayBlock.None, _pay.CheckBuy(StoreProducts.Gems50));
            }
            CollectionAssert.AreEqual(new[] { PayStep.Paying, PayStep.Cancelled, PayStep.Paying, PayStep.Failed }, _steps);
        }

        [Test]
        public void Pay_NetworkLostAfterPaying_DeliversWhenItComesBack()
        {
            _pay.Buy(StoreProducts.Gems50);
            _checker.Offline = true;   // vừa trả tiền xong thì mất mạng
            Wait(20f);
            Assert.AreEqual(0, _gems.Gems);
            Assert.AreEqual(1, _store.Unfinished, "chưa giao thì chưa khép đơn");
            CollectionAssert.Contains(_steps, PayStep.Waiting);
            Assert.AreEqual(PayBlock.Busy, _pay.CheckBuy(StoreProducts.Gems50), "đơn cũ chưa xong: không cho trả tiền lần nữa");
            Boot();   // tắt hẳn app, mở lại
            Wait(1f);
            Assert.AreEqual(50, _gems.Gems);
            Assert.AreEqual(0, _store.Unfinished);
        }

        [Test]
        public void Pay_AppKilledAfterDelivery_BeforeClosing_NoDouble()
        {
            _pay.Buy(StoreProducts.Gems50);
            Wait(2f);
            Assert.AreEqual(50, _gems.Gems);
            // giả như lệnh khép đơn chưa tới cửa hàng: đơn cũ vẫn nằm đó
            _save.Save("teststore", new TestStore.Data { Next = 2, Unfinished = { new StorePurchase { Store = "test", ProductId = StoreProducts.Gems50, TransactionId = "T1", Proof = "test" } } });
            Boot();
            Wait(1f);
            Assert.AreEqual(50, _gems.Gems, "đơn đã có trong sổ: không giao lần 2");
            Assert.AreEqual(0, _store.Unfinished, "chỉ khép lại đơn");
        }

        [Test]
        public void Pay_SaveFails_NotClosed_DeliversLater()
        {
            _pay.Buy(StoreProducts.Gems50);
            _save.Full = true;
            Wait(2f);
            Assert.AreEqual(0, _gems.Gems, "chưa ghi được file: trả túi về như cũ");
            Assert.AreEqual(1, _store.Unfinished, "chưa lưu thì không được báo là đã giao");
            _save.Full = false;
            Wait(10f);
            Assert.AreEqual(50, _gems.Gems);
            Assert.AreEqual(0, _store.Unfinished);
        }

        [Test]
        public void Pay_BadReceipt_NoItem_OrderLeftOpenForRefund()
        {
            _checker.Reject = true;
            _pay.Buy(StoreProducts.Gems50);
            Wait(2f);
            Assert.AreEqual(0, _gems.Gems);
            Assert.AreEqual(PayStep.Rejected, _steps[_steps.Count - 1]);
            Assert.AreEqual(1, _store.Unfinished);
        }

        [Test]
        public void Pay_Approval_ArrivesLater()
        {
            _store.Outcome = TestOutcome.Approval;
            _pay.Buy(StoreProducts.Gems50);
            Wait(3f);
            Assert.AreEqual(PayStep.Deferred, _steps[_steps.Count - 1]);
            Assert.AreEqual(0, _gems.Gems);
            Wait(10f);
            Assert.AreEqual(50, _gems.Gems);
        }

        [Test]
        public void Pay_BlockedWithoutServerOrStore()
        {
            _checker.Offline = true;
            Assert.AreEqual(PayBlock.NoServer, _pay.Buy(StoreProducts.Gems50), "chưa chắc giao được hàng thì không cho trả tiền");
            Assert.IsEmpty(_steps);
            _checker.Offline = false;
            _store.State = StoreState.Failed;
            Assert.AreEqual(PayBlock.StoreDown, _pay.CheckBuy(StoreProducts.Gems50));
            _store.State = StoreState.Connecting;
            Assert.AreEqual(PayBlock.Connecting, _pay.CheckBuy(StoreProducts.Gems50));
            _store.State = StoreState.Ready;
            Features.RealMoney = false;
            Assert.AreEqual(PayBlock.NotOffered, _pay.CheckBuy(StoreProducts.Gems50));
            Features.Reset();
            var none = new PaymentService(null, null, _pets, _gems, _bus);   // bản phát hành chưa có máy chủ
            none.Start();
            none.Update(1f);
            Assert.AreEqual(PayBlock.NotOffered, none.CheckBuy(StoreProducts.Gems50));
            Assert.AreEqual(PayBlock.NotOffered, _pay.CheckBuy("com.la.la"));
        }

        [Test]
        public void Packs_GiveTheirGems_AndCostLessPerGemWhenBigger()
        {
            int sum = 0;
            float per = float.MaxValue;
            foreach (StoreProduct p in StoreProducts.All)
            {
                Assert.AreEqual(PayBlock.None, _pay.Buy(p.Id));
                Wait(2f);
                sum += p.Gems;
                Assert.AreEqual(sum, _gems.Gems);
                Assert.Less((float)p.SuggestedVnd / p.Gems, per, p.Id);
                per = (float)p.SuggestedVnd / p.Gems;
            }
            Assert.AreEqual(ShopCatalog.Of(ShopGood.StoneFire).GemPrice, StoreProducts.All[0].Gems, "gói lẻ vừa đúng 1 viên đá, không bắt mua thừa");
        }

        [Test]
        public void Gems_BuyTheStone_InOneSave()
        {
            Assert.AreEqual(ShopRefusal.NotEnoughCoins, _shop.BuyWithGems(ShopGood.StoneFire, _gems));
            Assert.AreEqual(ShopRefusal.NotSold, _shop.BuyWithGems(ShopGood.Kibble, _gems), "đồ ăn không bán bằng Ngọc");
            _gems.Refund(60, "test");
            int coins = _eco.Coins, writes = _save.Writes;
            Assert.AreEqual(ShopRefusal.None, _shop.BuyWithGems(ShopGood.StoneFire, _gems));
            Assert.AreEqual(writes + 1, _save.Writes);
            Assert.AreEqual(10, _gems.Gems);
            Assert.AreEqual(1, Stones);
            Assert.AreEqual(coins, _eco.Coins);
            _gems.Refund(500, "test");
            _save.Full = true;
            Assert.AreNotEqual(ShopRefusal.None, _shop.BuyWithGems(ShopGood.StoneFire, _gems));
            _save.Full = false;
            Assert.AreEqual(510, _gems.Gems, "chưa lưu được: Ngọc còn nguyên");
            Assert.AreEqual(1, Stones);
            _shop.BuyWithGems(ShopGood.StoneFire, _gems);
            _shop.BuyWithGems(ShopGood.StoneFire, _gems);
            Assert.AreEqual(ShopRefusal.BagFull, _shop.BuyWithGems(ShopGood.StoneFire, _gems));
        }

        private static PaidOrder Paid(string key, bool refunded = false) => new PaidOrder { Key = key, ProductId = StoreProducts.Gems50, Refunded = refunded };

        [Test]
        public void Reconcile_GivesBackPaidGemsMissingFromAnOlderSave()
        {
            string key = PurchaseKeys.Of(PurchaseKeys.Google, "token-1");
            var paid = new[] { Paid(key), new PaidOrder { Key = "google:x", ProductId = "com.mon.la" } };
            _pay.Reconcile(paid);
            Assert.AreEqual(50, _gems.Gems);
            _pay.Reconcile(paid);
            Assert.AreEqual(50, _gems.Gems, "đã có trong sổ thì thôi");
        }

        [Test]
        public void Refund_TakesBackOnlyUnspentGems_Once()
        {
            _pay.Reconcile(new[] { Paid("google:a"), Paid("google:b") });
            Assert.IsTrue(_gems.TrySpend(70, "tiêu"));
            _pay.Reconcile(new[] { Paid("google:a", true), Paid("google:b") });
            Assert.AreEqual(0, _gems.Gems, "chỉ còn 30 thì thu 30, không âm");
            _gems.Refund(50, "test");
            Boot();
            _pay.Reconcile(new[] { Paid("google:a", true), Paid("google:b") });
            Assert.AreEqual(50, _gems.Gems, "mỗi đơn chỉ thu 1 lần, không nợ sang lần nạp sau");
            _pay.Reconcile(new[] { Paid("google:a"), Paid("google:b") });
            Assert.AreEqual(80, _gems.Gems, "hủy hoàn tiền: trả lại đúng phần đã thu");
            _pay.Reconcile(new[] { Paid("google:c", true) });
            Assert.AreEqual(80, _gems.Gems, "hoàn tiền trước khi giao: không giao, không thu");
        }

        [Test]
        public void Keys_AreStableAndHideTheToken()
        {
            string k = PurchaseKeys.Of("google", "abc.def");
            Assert.AreEqual(k, PurchaseKeys.Of("google", "abc.def"));
            Assert.AreNotEqual(k, PurchaseKeys.Of("apple", "abc.def"));
            StringAssert.DoesNotContain("abc", k);
            Assert.IsNull(PurchaseKeys.Of("google", ""));
        }
    }
}
