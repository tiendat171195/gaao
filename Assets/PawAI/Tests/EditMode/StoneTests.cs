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
            _store = new TestStore(_save);
            _checker = new TestReceiptChecker();
            _pay = new PaymentService(_store, _checker, _pets, _shop, _bus);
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

        private int Stones => _shop.Count(ShopGood.ElementStone);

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
            _shop.DebugGive(ShopGood.ElementStone, 1);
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
            Assert.IsFalse(_evo.ChooseElement(want), "chưa có đá");
            _shop.DebugGive(ShopGood.ElementStone, 2);
            Assert.IsFalse(_evo.ChooseElement(AdultForm.None));
            Assert.IsTrue(_evo.ChooseElement(want));
            Assert.AreEqual(want, _evo.NextElement, "lễ tiến hóa mang màu hệ đã chọn");
            Assert.AreEqual(2, Stones, "chưa lớn thì chưa trừ đá");
            Assert.IsTrue(_evo.Evolve());
            Assert.AreEqual(want, _evo.Form);
            Assert.AreEqual(1, Stones);
            Boot();
            Assert.AreEqual(want, _evo.Form, "mở lại app vẫn đúng hệ");
            Assert.AreEqual(1, Stones);
            _evo.AddGrowthHoursForDebug(24 * 30);
            Assert.AreEqual(want, _evo.LeaningForm, "lớn tiếp vẫn giữ hệ");
        }

        [Test]
        public void Stone_AppKilledDuringTheCeremony_KeepsStoneAndAsksAgain()
        {
            ToElementTime();
            _shop.DebugGive(ShopGood.ElementStone, 1);
            Assert.IsTrue(_evo.ChooseElement(AdultForm.Shadow));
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
            _shop.DebugGive(ShopGood.ElementStone, 1);
            _evo.ChooseElement(AdultForm.Fire);
            int before = _save.Writes;
            int writesAtBag = -1;
            _bus.Subscribe<BagChanged>(e => writesAtBag = _save.Writes);
            _bus.Subscribe<PetEvolved>(e => Assert.IsTrue(_save.TryLoad(PetService.SaveKey, out GameSave g) && g.Pet.Growth.Form == AdultForm.Fire && g.Bag.Counts[30] == 0));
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
            _shop.DebugGive(ShopGood.ElementStone, 1);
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
        public void Shop_SellsStoneForCoins_NotUsableFromBag()
        {
            int price = ShopCatalog.Of(ShopGood.ElementStone).Price;
            _eco.TrySpend(_eco.Coins, "test");
            _eco.Add(price - 1, "test");
            Assert.AreEqual(ShopRefusal.NotEnoughCoins, _shop.Buy(ShopGood.ElementStone));
            _eco.Add(1, "test");
            Assert.AreEqual(ShopRefusal.None, _shop.Buy(ShopGood.ElementStone));
            Assert.AreEqual(0, _eco.Coins);
            Assert.AreEqual(1, Stones);
            Assert.AreEqual(UseRefusal.AtEvolution, _shop.Use(ShopGood.ElementStone));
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
            int price = ShopCatalog.Of(ShopGood.ElementStone).Price;
            foreach (PlayerProfile p in PlayerProfile.All)
            {
                ForecastResult hoard = EconomyForecast.Run(p, splurge: false);
                int adult = p.EvolveDays[2];
                Assert.Less(hoard.Days[adult].Balance, price, p.Name + ": bé đầu tiên lên Adult thì chưa đủ Coin");
                int day = hoard.Days.FindIndex(d => d.Balance >= price);
                Assert.That(day, Is.InRange(adult + 1, 21), p.Name + ": dành dụm thì trong 3 tuần là có 1 viên");
            }
        }

        // ------------------------------------------------------------------ tiền thật

        [Test]
        public void Pay_HappyPath_DeliversOnceAndClosesTheOrder()
        {
            Assert.AreEqual("49.000 ₫", _pay.PriceOf(StoreProducts.Stone));
            Assert.AreEqual(PayBlock.None, _pay.Buy(StoreProducts.Stone));
            Assert.AreEqual(PayBlock.Busy, _pay.Buy(StoreProducts.Stone), "bấm 2 lần không ra 2 đơn");
            Wait(2f);
            Assert.AreEqual(1, Stones);
            Assert.AreEqual(0, _store.Unfinished, "đã báo cửa hàng là giao xong");
            CollectionAssert.AreEqual(new[] { PayStep.Paying, PayStep.Checking, PayStep.Delivered }, _steps);
            Assert.AreEqual(PayBlock.None, _pay.CheckBuy(StoreProducts.Stone), "mua tiếp được");
            Boot();
            Assert.AreEqual(1, Stones, "mở lại app: không giao thêm");
        }

        [Test]
        public void Pay_CancelOrDecline_NothingChanges()
        {
            foreach (TestOutcome o in new[] { TestOutcome.Cancel, TestOutcome.Decline })
            {
                _store.Outcome = o;
                _pay.Buy(StoreProducts.Stone);
                Wait(2f);
                Assert.AreEqual(0, Stones);
                Assert.AreEqual(PayBlock.None, _pay.CheckBuy(StoreProducts.Stone));
            }
            CollectionAssert.AreEqual(new[] { PayStep.Paying, PayStep.Cancelled, PayStep.Paying, PayStep.Failed }, _steps);
        }

        [Test]
        public void Pay_NetworkLostAfterPaying_DeliversWhenItComesBack()
        {
            _pay.Buy(StoreProducts.Stone);
            _checker.Offline = true;   // vừa trả tiền xong thì mất mạng
            Wait(20f);
            Assert.AreEqual(0, Stones);
            Assert.AreEqual(1, _store.Unfinished, "chưa giao thì chưa khép đơn");
            CollectionAssert.Contains(_steps, PayStep.Waiting);
            Assert.AreEqual(PayBlock.Busy, _pay.CheckBuy(StoreProducts.Stone), "đơn cũ chưa xong: không cho trả tiền lần nữa");
            Boot();   // tắt hẳn app, mở lại
            Wait(1f);
            Assert.AreEqual(1, Stones);
            Assert.AreEqual(0, _store.Unfinished);
        }

        [Test]
        public void Pay_AppKilledAfterDelivery_BeforeClosing_NoDouble()
        {
            _pay.Buy(StoreProducts.Stone);
            Wait(2f);
            Assert.AreEqual(1, Stones);
            // giả như lệnh khép đơn chưa tới cửa hàng: đơn cũ vẫn nằm đó
            _save.Save("teststore", new TestStore.Data { Next = 2, Unfinished = { new StorePurchase { Store = "test", ProductId = StoreProducts.Stone, TransactionId = "T1", Proof = "test" } } });
            Boot();
            Wait(1f);
            Assert.AreEqual(1, Stones, "đơn đã có trong sổ: không giao lần 2");
            Assert.AreEqual(0, _store.Unfinished, "chỉ khép lại đơn");
        }

        [Test]
        public void Pay_SaveFails_NotClosed_DeliversLater()
        {
            _pay.Buy(StoreProducts.Stone);
            _save.Full = true;
            Wait(2f);
            Assert.AreEqual(0, Stones, "chưa ghi được file: trả túi về như cũ");
            Assert.AreEqual(1, _store.Unfinished, "chưa lưu thì không được báo là đã giao");
            _save.Full = false;
            Wait(10f);
            Assert.AreEqual(1, Stones);
            Assert.AreEqual(0, _store.Unfinished);
        }

        [Test]
        public void Pay_BadReceipt_NoItem_OrderLeftOpenForRefund()
        {
            _checker.Reject = true;
            _pay.Buy(StoreProducts.Stone);
            Wait(2f);
            Assert.AreEqual(0, Stones);
            Assert.AreEqual(PayStep.Rejected, _steps[_steps.Count - 1]);
            Assert.AreEqual(1, _store.Unfinished);
        }

        [Test]
        public void Pay_Approval_ArrivesLater()
        {
            _store.Outcome = TestOutcome.Approval;
            _pay.Buy(StoreProducts.Stone);
            Wait(3f);
            Assert.AreEqual(PayStep.Deferred, _steps[_steps.Count - 1]);
            Assert.AreEqual(0, Stones);
            Wait(10f);
            Assert.AreEqual(1, Stones);
        }

        [Test]
        public void Pay_BlockedWithoutServerOrStore()
        {
            _checker.Offline = true;
            Assert.AreEqual(PayBlock.NoServer, _pay.Buy(StoreProducts.Stone), "chưa chắc giao được hàng thì không cho trả tiền");
            Assert.IsEmpty(_steps);
            _checker.Offline = false;
            _store.State = StoreState.Failed;
            Assert.AreEqual(PayBlock.StoreDown, _pay.CheckBuy(StoreProducts.Stone));
            _store.State = StoreState.Connecting;
            Assert.AreEqual(PayBlock.Connecting, _pay.CheckBuy(StoreProducts.Stone));
            _store.State = StoreState.Ready;
            Features.RealMoney = false;
            Assert.AreEqual(PayBlock.NotOffered, _pay.CheckBuy(StoreProducts.Stone));
            Features.Reset();
            var none = new PaymentService(null, null, _pets, _shop, _bus);   // bản phát hành chưa có máy chủ
            none.Start();
            none.Update(1f);
            Assert.AreEqual(PayBlock.NotOffered, none.CheckBuy(StoreProducts.Stone));
            Assert.AreEqual(PayBlock.NotOffered, _pay.CheckBuy("com.la.la"));
        }

        [Test]
        public void Reconcile_GivesBackPaidItemsMissingFromAnOlderSave()
        {
            string key = PurchaseKeys.Of(PurchaseKeys.Google, "token-1");
            var paid = new List<KeyValuePair<string, string>> { new KeyValuePair<string, string>(key, StoreProducts.Stone), new KeyValuePair<string, string>("google:x", "com.mon.la") };
            _pay.Reconcile(paid);
            Assert.AreEqual(1, Stones);
            _pay.Reconcile(paid);
            Assert.AreEqual(1, Stones, "đã có trong sổ thì thôi");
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
