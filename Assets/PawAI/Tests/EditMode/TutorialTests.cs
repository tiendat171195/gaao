using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Hướng dẫn người mới (Phase 18): đúng thứ tự, bước làm thử chờ việc thật, lưu / làm tiếp, bỏ qua, quà 1 lần.</summary>
    public class TutorialTests
    {
        private GardenFixture _f;
        private InMemorySaveService _save;
        private SettingsService _settings;
        private TipService _tips;
        private TutorialService _tut;
        private readonly List<int> _rewards = new List<int>();

        [SetUp]
        public void SetUp()
        {
            _f = new GardenFixture();
            _save = new InMemorySaveService(new NewtonsoftSerializer());
            _settings = new SettingsService(_save, _f.Bus);
            _tips = new TipService(_settings, _f.Pets, _f.Health, _f.Evo, new ExpressionConfig(), _f.Bus);
            _tut = New();
            _rewards.Clear();
        }

        private TutorialService New()
        {
            var t = new TutorialService(_settings, _f.Pets, _f.Bus, _tips);
            t.Completed += r => _rewards.Add(r);
            return t;
        }

        /// <summary>Làm đúng việc bước đang chờ (hoặc bấm nút ở bước giới thiệu), rồi chờ tới khi qua bước.</summary>
        private static void DoStep(TutorialService t)
        {
            TutorialCard c = t.Card;
            if (c.WaitFor.HasValue) Do(t, c.WaitFor.Value);
            else t.Next();
        }

        private static void Do(TutorialService t, TutorialSignal s)
        {
            t.Signal(s);
            Settle(t);
        }

        /// <summary>Cho thời gian trôi tới khi hết nhịp chờ (bé trong test rảnh nên chỉ chờ đọc chữ).</summary>
        private static void Settle(TutorialService t)
        {
            for (int i = 0; i < 200 && t.Active && t.Phase != TutorialPhase.Ask; i++) t.Update(0.1f);
            Assert.IsTrue(!t.Active || t.Phase == TutorialPhase.Ask, "kẹt ở nhịp chờ của bước " + t.Step);
        }

        [Test]
        public void NewPlayer_GoesThroughAllSteps_InOrder()
        {
            Assert.IsTrue(_tut.CanStart);
            _tut.Start();
            Assert.IsTrue(_tut.Active);
            Assert.AreEqual(TutorialStep.Hatch, _tut.Step, "người chơi mới: mở đầu bằng cảnh nở trứng");
            Assert.AreEqual(8, _tut.Count, "bé còn tên mặc định: có bước đặt tên");
            var seen = new List<TutorialStep>();
            for (int guard = 0; guard < 40 && _tut.Active; guard++)
            {
                seen.Add(_tut.Step);
                Assert.AreEqual(seen.Count, _tut.Index, "số thứ tự bước");
                DoStep(_tut);
            }
            CollectionAssert.AreEqual(new[]
            {
                TutorialStep.Hatch, TutorialStep.Name, TutorialStep.Move, TutorialStep.Pet, TutorialStep.Feed, TutorialStep.Bathe,
                TutorialStep.Plant, TutorialStep.Finish,
            }, seen);
            Assert.IsTrue(_tut.Done);
            Assert.IsFalse(_tut.Active);
            CollectionAssert.AreEqual(new[] { 60 }, _rewards, "xong cả hướng dẫn: quà 60 Coin");
        }

        [Test]
        public void TryStep_WaitsForRealAction_ButtonOnlyAfterLongWait()
        {
            _tut.Start();
            Do(_tut, TutorialSignal.Hatched);
            Do(_tut, TutorialSignal.Named);
            Assert.AreEqual(TutorialStep.Move, _tut.Step);
            Assert.IsFalse(_tut.CanContinue, "bước làm thử: chưa có nút Tiếp");
            _tut.Next();
            Assert.AreEqual(TutorialStep.Move, _tut.Step, "bấm Tiếp khi chưa làm thì không qua");
            _tut.Signal(TutorialSignal.Fed);   // việc của bước sau: nhớ lại, bước này chưa qua
            Assert.AreEqual(TutorialStep.Move, _tut.Step);
            _tut.Update(26f);
            Assert.IsTrue(_tut.CanContinue, "chờ lâu quá: hiện nút Tiếp để khỏi kẹt");
            _tut.Next();
            Assert.AreEqual(TutorialStep.Pet, _tut.Step);
        }

        [Test]
        public void GardenActions_DriveTrySteps()
        {
            var farm = new FarmService(_f.Pets, _f.Care, _f.Time, _f.Bus, new TestWallet());
            _tut.Start();
            Do(_tut, TutorialSignal.Hatched);
            Do(_tut, TutorialSignal.Named);
            _tips.Done(TipId.Move);   // bộ định tuyến chạm: bé chạy tới chỗ chạm
            Settle(_tut);
            Assert.AreEqual(TutorialStep.Pet, _tut.Step);
            _f.Care.Pet();   // chạm 1 cái: bé mừng, nhưng chưa phải vuốt ve
            Assert.AreEqual(TutorialPhase.Ask, _tut.Phase, "chạm 1 cái không làm bước Vuốt ve trôi qua");
            _f.Care.Stroke();
            Settle(_tut);
            Assert.AreEqual(TutorialStep.Feed, _tut.Step);
            _f.Bus.Publish(new CareDone(CareKind.Feed, CareResult.Refused, "no rồi"));   // bé lắc đầu cũng tính: bạn đã biết cách
            StringAssert.Contains("no rồi", _tut.Card.Body);
            Settle(_tut);
            Assert.AreEqual(TutorialStep.Bathe, _tut.Step);
            _f.Care.Bathe();
            Settle(_tut);
            Assert.AreEqual(TutorialStep.Plant, _tut.Step);
            Assert.AreEqual(FarmResult.Ok, farm.Plant(0, CropKind.Strawberry));
            Settle(_tut);
            Assert.AreEqual(TutorialStep.Finish, _tut.Step);
        }

        [Test]
        public void Hatch_EggNeedsThreeTaps()
        {
            _tut.Start();
            Assert.AreEqual(3, _tut.EggTapsLeft);
            Assert.IsFalse(_tut.TapEgg());
            Assert.IsFalse(_tut.TapEgg());
            Assert.AreEqual(1, _tut.EggTapsLeft);
            Assert.IsTrue(_tut.TapEgg(), "chạm lần 3: trứng nứt");
            Assert.AreEqual(0, _tut.EggTapsLeft);
            Assert.IsFalse(_tut.TapEgg());
            Assert.AreEqual(TutorialStep.Hatch, _tut.Step, "chờ cảnh nở xong View mới báo Hatched");
            Do(_tut, TutorialSignal.Hatched);
            Assert.AreEqual(TutorialStep.Name, _tut.Step);
            Assert.AreEqual(0, _tut.EggTapsLeft);
        }

        [Test]
        public void NoHatch_ForRestart_OrPlayerWithMemorial_OldSavedStepResumes()
        {
            var settings = new SettingsService(new InMemorySaveService(new NewtonsoftSerializer()), _f.Bus);
            settings.SetTutorial((int)TutorialStep.Shop, false);   // đang dở ở bản hướng dẫn 15 bước
            var tut = new TutorialService(settings, _f.Pets, _f.Bus);
            tut.Start();
            Assert.AreEqual(TutorialStep.Plant, tut.Step, "bước cũ đã bỏ: làm tiếp ở bước gieo hạt");
            var s2 = new SettingsService(new InMemorySaveService(new NewtonsoftSerializer()), _f.Bus);
            s2.SetTutorial((int)TutorialStep.Pet, false);
            var t2 = new TutorialService(s2, _f.Pets, _f.Bus);
            t2.Start();
            Assert.AreEqual(TutorialStep.Pet, t2.Step);
            Assert.IsFalse(TutorialService.CoveredTips.Length > 6, "mẹo quầy hàng / sổ tay / đi dạo... hiện đúng lúc, không bị coi là đã xem");
        }

        [Test]
        public void ActionDoneEarly_StepSkipsItselfLater()
        {
            _tut.Start();
            _tut.Signal(TutorialSignal.Fed);   // kéo táo cho bé ăn lúc còn ở bước đầu
            _tut.Signal(TutorialSignal.Planted);
            for (int guard = 0; guard < 20 && _tut.Step != TutorialStep.Pet; guard++) DoStep(_tut);
            Assert.AreEqual(TutorialStep.Pet, _tut.Step);
            DoStep(_tut);
            Assert.AreEqual(TutorialStep.Bathe, _tut.Step, "cho ăn rồi: qua luôn bước đó");
            DoStep(_tut);
            Assert.AreEqual(TutorialStep.Finish, _tut.Step, "gieo hạt rồi: qua luôn bước đó");
        }

        [Test]
        public void Progress_Saved_ResumesAfterRestart()
        {
            _tut.Start();
            for (int i = 0; i < 4; i++) DoStep(_tut);
            Assert.AreEqual(TutorialStep.Feed, _tut.Step);
            _tut.Dispose();
            var settings2 = new SettingsService(_save, _f.Bus);   // tắt game, mở lại
            var tut2 = new TutorialService(settings2, _f.Pets, _f.Bus);
            Assert.IsTrue(tut2.CanStart);
            tut2.Start();
            Assert.AreEqual(TutorialStep.Feed, tut2.Step, "làm tiếp đúng bước đang dở");
        }

        [Test]
        public void Skip_NoReward_TipsCoveredMarkedSeen()
        {
            _tut.Start();
            DoStep(_tut);
            _tut.Skip();
            Assert.IsTrue(_tut.Done);
            CollectionAssert.AreEqual(new[] { 0 }, _rewards, "bỏ qua: không có quà");
            foreach (TipId id in TutorialService.CoveredTips) Assert.IsTrue(_tips.Seen(id), "mẹo cùng nội dung khỏi nhắc: " + id);
            Assert.IsFalse(_tips.Seen(TipId.Camera), "mẹo hướng dẫn chưa chỉ thì vẫn còn");
            _tut.Signal(TutorialSignal.Moved);
            Assert.IsFalse(_tut.Active, "xong rồi thì việc trong vườn không mở lại hướng dẫn");
        }

        [Test]
        public void Restart_LearnAgain_RewardOnlyOnce()
        {
            _tut.Start();
            for (int guard = 0; guard < 40 && _tut.Active; guard++) DoStep(_tut);
            _tut.Restart();
            Assert.IsTrue(_tut.Active);
            Assert.AreEqual(TutorialStep.Welcome, _tut.Step);
            for (int guard = 0; guard < 40 && _tut.Active; guard++) DoStep(_tut);
            CollectionAssert.AreEqual(new[] { 60, 0 }, _rewards, "học lại không được thêm quà");
            StringAssert.DoesNotContain("Coin", TutorialService.CardOf(TutorialStep.Finish, "Kem", 0).Body);
        }

        [Test]
        public void OldPlayer_WhoSawTips_IsNotTutored()
        {
            var save = new InMemorySaveService(new NewtonsoftSerializer());
            var settings = new SettingsService(save, _f.Bus);
            settings.MarkTipSeen("tip.Move");   // đã chơi bản trước (mẹo đã từng hiện)
            var tut = new TutorialService(settings, _f.Pets, _f.Bus);
            Assert.IsTrue(tut.Done);
            Assert.IsFalse(tut.CanStart);
            tut.Start();
            Assert.IsFalse(tut.Active);
        }

        [Test]
        public void NamedPet_NoNameStep()
        {
            Assert.IsTrue(_f.Pets.Rename("Mochi"));
            _tut.Start();
            Assert.AreEqual(7, _tut.Count);
            Do(_tut, TutorialSignal.Hatched);
            Assert.AreEqual(TutorialStep.Move, _tut.Step, "bé có tên rồi: bỏ bước đặt tên");
            StringAssert.Contains("Mochi", _tut.Card.Title + _tut.Card.Body);
        }

        [Test]
        public void Rename_TrimsAndKeepsOldName_WhenBlank()
        {
            Assert.IsFalse(_f.Pets.Rename("   "), "tên trống: giữ tên cũ");
            Assert.AreEqual("Kem", _f.Pets.Current.Name);
            Assert.IsFalse(_f.Pets.Rename("Kem"), "trùng tên cũ");
            Assert.IsTrue(_f.Pets.Rename("  Bông   Gòn "));
            Assert.AreEqual("Bông Gòn", _f.Pets.Current.Name);
        }

        [Test]
        public void Cards_HaveText_TargetsAndButtons()
        {
            foreach (TutorialStep s in System.Enum.GetValues(typeof(TutorialStep)))
            {
                TutorialCard c = TutorialService.CardOf(s, "Kem", 60);
                Assert.IsFalse(string.IsNullOrEmpty(c.Title), s + " thiếu tiêu đề");
                Assert.IsFalse(string.IsNullOrEmpty(c.Body), s + " thiếu nội dung");
                Assert.IsFalse(string.IsNullOrEmpty(c.Button), s + " thiếu chữ nút");
                if (c.Gesture == TutorialGesture.Drag) Assert.AreNotEqual(TutorialTarget.None, c.DragTo, s + ": kéo thì phải có chỗ thả");
                if (c.WaitFor.HasValue && s != TutorialStep.Name)   // đặt tên là thẻ nhập riêng
                    Assert.IsFalse(c.Dim, s + ": bước làm thử không tối màn (cần thấy vườn để chạm)");
            }
            StringAssert.Contains("+60 Coin", TutorialService.CardOf(TutorialStep.Finish, "Kem", 60).Body);
        }
    }
}
