using System;
using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Mẹo hướng dẫn theo tình huống: đúng lúc, mỗi mẹo 1 lần, tự làm rồi thì bỏ qua.</summary>
    public class TipTests
    {
        private GardenFixture _f;
        private InMemorySaveService _save;
        private SettingsService _settings;
        private TipService _tips;

        [TearDown]
        public void ResetFeatures() => Features.Reset();

        [SetUp]
        public void SetUp()
        {
            _f = new GardenFixture();
            _save = new InMemorySaveService(new NewtonsoftSerializer());
            _settings = new SettingsService(_save, _f.Bus);
            _tips = new TipService(_settings, _f.Pets, _f.Health, _f.Evo, new ExpressionConfig(), _f.Bus);
        }

        [Test]
        public void Phase1_TipBubblesOn()
        {
            Features.Reset();   // Dat 12/12: "Làm mẹo dạng bubble hiện lên HUD"
            _f.Pets.SetNeedForDebug(NeedType.Satiety, 5f);
            foreach (TipId id in new[] { TipId.Move, TipId.Pet, TipId.Lead }) _tips.Done(id);   // hướng dẫn đầu đã chỉ
            Assert.AreEqual(TipId.Feed, Next(10f), "bé đói: có bong bóng chỉ cách cho ăn");
        }

        [Test]
        public void Sick_ShowsAtOnce_RepeatsUntilRecovering_ListsWhatIsLeft()
        {
            _f.Pets.SetNeglectForDebug(_f.Pets.Config.Health.SickAfterHours + 1);
            Assert.IsTrue(_f.Health.IsIll);
            Assert.AreEqual(TipId.Sick, _tips.Update(0.5f), "bé ốm: chỉ cách chữa ngay, không chờ");
            string first = _tips.TextNow(TipId.Sick);
            StringAssert.Contains("3 việc", first);
            StringAssert.Contains("cháo", first);
            StringAssert.Contains("đắp chăn", first);
            StringAssert.Contains("lau người", first);
            StringAssert.Contains("quầy hàng", first, "18/12: quầy bán thuốc cảm / thuốc đặc trị");
            Assert.Greater(_tips.Seconds(TipId.Sick), _tips.Seconds(TipId.Feed), "mẹo chữa bệnh hiện lâu hơn");

            _f.Health.MarkCarefulCare(CarefulCareKind.Porridge);
            string mid = _tips.TextNow(TipId.Sick);
            StringAssert.Contains("1/3", mid);
            StringAssert.DoesNotContain("cháo", mid, "việc đã làm không nhắc lại");

            // chưa chữa xong: nhắc lại sau SickRepeatSeconds
            TipId? again = null;
            for (float t = 0; t <= _tips.Config.SickRepeatSeconds + 1f && again != TipId.Sick; t += 0.5f) again = _tips.Update(0.5f);
            Assert.AreEqual(TipId.Sick, again);

            _f.Health.MarkCarefulCare(CarefulCareKind.Blanket);
            _f.Health.MarkCarefulCare(CarefulCareKind.Wipe);
            Assert.IsTrue(_f.Health.IsRecovering);
            StringAssert.Contains("khỏi dần", _tips.TextNow(TipId.Sick));
            for (float t = 0; t < _tips.Config.SickRepeatSeconds + 5f; t += 0.5f)
                Assert.AreNotEqual(TipId.Sick, _tips.Update(0.5f), "đang khỏi dần: nhắc thưa hơn");
        }

        /// <summary>Cho thời gian trôi tới khi có mẹo (tối đa `maxSeconds`).</summary>
        private TipId? Next(float maxSeconds = 120f)
        {
            for (float t = 0; t < maxSeconds; t += 0.5f)
            {
                TipId? tip = _tips.Update(0.5f);
                if (tip.HasValue) return tip;
            }
            return null;
        }

        [Test]
        public void Intro_InOrder_WaitsForPlayerOrTimeout()
        {
            Assert.IsNull(_tips.Update(1f), "chưa tới 2,5 giây");
            Assert.AreEqual(TipId.Move, Next(5f));
            Assert.IsNull(Next(20f), "2 mẹo cách nhau tối thiểu 25 giây");
            _tips.Done(TipId.Move);   // người chơi chạm đất
            Assert.AreEqual(TipId.Pet, Next(10f));
            Assert.AreEqual(TipId.Lead, Next(60f), "chưa vuốt ve thì chờ 40 giây rồi mới chỉ tiếp");
        }

        [Test]
        public void NightTip_OnlyAtNight_AfterIntro()
        {
            bool night = false;
            _tips.IsNight = () => night;
            _tips.Done(TipId.Move);
            _tips.Done(TipId.Pet);
            _tips.Done(TipId.Lead);
            for (int i = 0; i < 60; i++) Assert.AreNotEqual(TipId.Night, _tips.Update(1f), "ban ngày không nói chuyện ban đêm");
            night = true;
            Assert.AreEqual(TipId.Night, Next(30f), "trời tối: giới thiệu ban đêm");
            for (int i = 0; i < 200; i++) Assert.AreNotEqual(TipId.Night, _tips.Update(1f), "chỉ 1 lần");
        }

        [Test]
        public void WishAndKitchenTips_WhenTheyHappen_DoneByEvents()
        {
            bool wish = false, cook = false;
            _tips.HasWish = () => wish;
            _tips.CanCook = () => cook;
            _tips.Done(TipId.Move);
            _tips.Done(TipId.Pet);
            _tips.Done(TipId.Lead);
            for (int i = 0; i < 40; i++) Assert.AreNotEqual(TipId.Wish, _tips.Update(1f), "chưa có mong muốn thì chưa chỉ");
            wish = true;
            Assert.AreEqual(TipId.Wish, Next(40f), "bong bóng đầu tiên hiện: chỉ cách hiểu ý bé");
            cook = true;
            for (int i = 0; i < 40; i++) Assert.AreNotEqual(TipId.Kitchen, _tips.Update(1f), "chưa biết vườn rau thì chưa chỉ nấu món");
            _tips.Done(TipId.Farm);
            Assert.AreEqual(TipId.Kitchen, Next(40f));
            Assert.IsTrue(_tips.Seen(TipId.Kitchen));
            _tips.Restart();
            _f.Bus.Publish(new DishCooked(DishKind.Smoothie, true));   // tự nấu trước khi được chỉ
            _f.Bus.Publish(new WishFulfilled(WishKind.Cuddle, -1, 5, 1));
            Assert.IsTrue(_tips.Seen(TipId.Kitchen));
            Assert.IsTrue(_tips.Seen(TipId.Wish));
            foreach (TipId id in Enum.GetValues(typeof(TipId))) Assert.IsNotEmpty(TipService.Text(id), id.ToString());
        }

        [Test]
        public void DoneBeforeShown_IsSkipped_SeenPersists()
        {
            _tips.Done(TipId.Move);
            _f.Care.Pet();   // vuốt ve qua luật chăm sóc thật => CareDone(Pet)
            TipId? first = Next(10f);
            Assert.AreEqual(TipId.Lead, first, "đã tự làm 2 việc đầu nên chỉ còn mẹo dắt");
            var again = new TipService(new SettingsService(_save, new EventBus()), _f.Pets, _f.Health, _f.Evo, new ExpressionConfig(), new EventBus());
            for (int i = 0; i < 20; i++)
            {
                TipId? t = again.Update(1f);
                Assert.IsFalse(t == TipId.Move || t == TipId.Pet || t == TipId.Lead, "mở lại app không hiện lại mẹo đã xem");
            }
        }

        [Test]
        public void Situational_HungryDirtySleepy_SickFirst()
        {
            _tips.Done(TipId.Move);
            _tips.Done(TipId.Pet);
            _tips.Done(TipId.Lead);
            _f.Pets.SetNeedForDebug(NeedType.Satiety, 10f);
            Assert.AreEqual(TipId.Feed, Next(10f));
            _f.Pets.SetNeedForDebug(NeedType.Hygiene, 10f);
            Assert.AreEqual(TipId.Bathe, Next(40f));
            _f.Pets.SetNeedForDebug(NeedType.Energy, 10f);
            Assert.AreEqual(TipId.Sleep, Next(40f));
            _f.Pets.SetNeglectForDebug(_f.Pets.Config.Health.SickAfterHours + 1);
            Assert.AreEqual(TipId.Sick, Next(40f));
        }

        [Test]
        public void Discovery_ShopTrainingAdventureArena_ByPlayTime()
        {
            Features.EnableAll();   // tính năng đã gác ở Phase 1 (bản Phase 1: FeaturesTests)
            foreach (TipId id in new[] { TipId.Move, TipId.Pet, TipId.Lead, TipId.Feed, TipId.Bathe, TipId.Sleep }) _tips.Done(id);
            var shown = new List<TipId>();
            for (int i = 0; i < 1200; i++)
            {
                TipId? t = _tips.Update(0.5f);
                if (t.HasValue) shown.Add(t.Value);
            }
            // Phase 9.1: mẹo chỉnh camera (2 ngón) đứng đầu phần khám phá; Phase 10.2: vườn rau ngay sau kho báu;
            // Phase 12: sổ tay của bé sau vườn rau, đi dạo sau quầy hàng (trước mọi mẹo đánh nhau)
            CollectionAssert.AreEqual(new[] { TipId.Camera, TipId.Dig, TipId.Farm, TipId.Book, TipId.Shop, TipId.Walk, TipId.Daily, TipId.Training,
                                              TipId.Adventure, TipId.Arena }, shown);
        }

        [Test]
        public void Discovery_Phase1_NoShop_WalkAndArenaBack()
        {
            Features.Reset();   // bản Phase 1: mẹo bong bóng bật, bỏ mẹo của tính năng đang gác
            Features.Shop = false;   // 18/12 quầy bật mặc định; ở đây soát lúc tắt quầy
            foreach (TipId id in new[] { TipId.Move, TipId.Pet, TipId.Lead, TipId.Feed, TipId.Bathe, TipId.Sleep }) _tips.Done(id);
            var shown = new List<TipId>();
            for (int i = 0; i < 1200; i++)
            {
                TipId? t = _tips.Update(0.5f);
                if (t.HasValue) shown.Add(t.Value);
            }
            CollectionAssert.AreEqual(new[] { TipId.Camera, TipId.Dig, TipId.Farm, TipId.Book, TipId.Walk, TipId.Daily, TipId.Training, TipId.Adventure, TipId.Arena }, shown);   // đi dạo bật lại (15/12); đấu trường + sân tập bật lại (16/12)
            foreach (TipId id in new[] { TipId.Sick, TipId.Daily, TipId.Adventure, TipId.Book, TipId.Wish })
            {
                string text = TipService.Text(id);
                StringAssert.DoesNotContain("quầy hàng", text, id.ToString());
                StringAssert.DoesNotContain("dạy bé", text, id.ToString());
            }
            StringAssert.Contains("sân sau", TipService.Text(TipId.Arena), "cổng đấu trường ở sân sau, sau sân tập");
            StringAssert.Contains("góc phải phía trước", TipService.Text(TipId.Adventure), "16/12: cổng vườn dời ra góc phải phía trước");
            StringAssert.Contains("leo tháp", TipService.Text(TipId.Arena));
            Features.Pvp = false;
            Features.Tower = false;
            foreach (TipId id in new[] { TipId.Daily, TipId.Adventure })
                StringAssert.DoesNotContain("đấu trường", TipService.Text(id), "tắt PvP + tháp: " + id);
        }

        [Test]
        public void Restart_ShowsAgain_NoTipsWithoutPet()
        {
            Assert.AreEqual(TipId.Move, Next(5f));
            _tips.Restart();
            Assert.AreEqual(TipId.Move, Next(5f), "xem lại hướng dẫn từ đầu");
            _f.Pets.SetNeglectForDebug(_f.Pets.Config.Health.DeathAfterHours + 1);
            Assert.IsNull(Next(60f), "đang chờ trứng nở thì không hiện mẹo");
        }

        [Test]
        public void WelcomeBack_DescribesState()
        {
            Assert.IsNull(_tips.WelcomeBack(0.5), "vắng chưa tới 1 giờ thì thôi");
            StringAssert.Contains("vẫn ổn", _tips.WelcomeBack(2));
            StringAssert.Contains("khỏe khoắn", _tips.WelcomeBack(8), "vắng lâu: bé ngủ phần lớn nên khỏe");
            _f.Pets.SetNeedForDebug(NeedType.Satiety, 10f);
            _f.Pets.SetNeedForDebug(NeedType.Hygiene, 10f);
            string text = _tips.WelcomeBack(6.2);
            StringAssert.Contains("6 giờ", text);
            StringAssert.Contains("đói", text);
            StringAssert.Contains("bẩn", text);
            StringAssert.Contains("3 ngày", _tips.WelcomeBack(75));
            _f.Pets.SetNeedForDebug(NeedType.Energy, 10f);
            _f.Care.Sleep();
            string asleep = _tips.WelcomeBack(3);
            StringAssert.Contains("đang ngủ", asleep, "bé ngủ từ lúc bạn rời đi: nói rõ là bé đang ngủ");
            StringAssert.DoesNotContain("buồn ngủ", asleep);
            foreach (TipId id in Enum.GetValues(typeof(TipId))) Assert.IsNotEmpty(TipService.Text(id));
        }
    }
}
