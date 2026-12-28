using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>
    /// Nhịp của hướng dẫn đầu game (Dat 27/12: "phần hướng dẫn đầu game đang bị gấp quá, ví dụ cho ăn thì phải chờ ăn xong"):
    /// bé làm xong hẳn mới sang bước sau, chữ nào cũng đứng đủ lâu để đọc, và không kiểu bỏ dở nào làm người chơi bị kẹt.
    /// </summary>
    public class TutorialPaceTests
    {
        private const float Dt = 0.1f;
        private GardenFixture _f;
        private InMemorySaveService _save;
        private SettingsService _settings;
        private TutorialService _tut;
        private PetDoing _now;

        [SetUp]
        public void SetUp()
        {
            _f = new GardenFixture();
            _save = new InMemorySaveService(new NewtonsoftSerializer());
            _settings = new SettingsService(_save, _f.Bus);
            _now = PetDoing.Free;
            _tut = new TutorialService(_settings, _f.Pets, _f.Bus) { PetNow = () => _now };
        }

        /// <summary>Tới đầu bước `step` (bé rảnh).</summary>
        private void GoTo(TutorialStep step)
        {
            _tut.Start();
            for (int guard = 0; guard < 20 && _tut.Step != step; guard++)
            {
                if (_tut.Card.WaitFor is TutorialSignal s) _tut.Signal(s);
                else _tut.Next();
                Run(15f, () => _tut.Phase == TutorialPhase.Ask);
            }
            Assert.AreEqual(step, _tut.Step);
            Assert.AreEqual(TutorialPhase.Ask, _tut.Phase);
        }

        /// <summary>Cho trôi tối đa `seconds` giây hoặc tới khi `until`; trả số giây đã trôi.</summary>
        private float Run(float seconds, System.Func<bool> until = null)
        {
            float t = 0f;
            while (t < seconds && !(until != null && until()))
            {
                _tut.Update(Dt);
                t += Dt;
            }
            return t;
        }

        /// <summary>28/12: chọn hạt xong là bé chạy ra gieo rồi tưới, hướng dẫn chờ bé xong cả 2 việc; bé ngủ thì chỉ cách gọi dậy.</summary>
        [Test]
        public void Plant_WaitsWhilePetSowsAndWaters()
        {
            GoTo(TutorialStep.Plant);
            var farm = new FarmService(_f.Pets, _f.Care, _f.Time, _f.Bus);
            _f.Pets.Current.IsSleeping = true;
            _now = PetDoing.Asleep;
            Run(1f);
            StringAssert.Contains("Chạm 2 lần", _tut.Card.Body);
            _f.Pets.Current.IsSleeping = false;
            _now = PetDoing.Free;
            Run(1f);
            Assert.IsTrue(farm.Order(0, FarmJob.Sow, CropKind.Strawberry));
            _now = PetDoing.Chore;
            Run(0.3f);
            Assert.AreEqual(TutorialPhase.Watch, _tut.Phase);
            StringAssert.Contains("ra gieo hạt", _tut.Card.Body);
            Run(30f);
            farm.Do(farm.NextOrder(), out _);
            Assert.AreEqual(TutorialStep.Plant, _tut.Step, "bé còn đang tưới");
            Assert.AreEqual(TutorialPhase.Watch, _tut.Phase);
            _now = PetDoing.Free;
            Run(15f, () => _tut.Step == TutorialStep.Finish);
            Assert.AreEqual(TutorialStep.Finish, _tut.Step);
        }

        [Test]
        public void Feed_WaitsForTheWholeMeal_ThenRests_ThenBathe()
        {
            GoTo(TutorialStep.Feed);
            _tut.Signal(TutorialSignal.Fed);   // vừa chọn món: trước đây nhảy sang bước tắm ngay chỗ này
            _now = PetDoing.Eating;
            Assert.AreEqual(TutorialStep.Feed, _tut.Step);
            StringAssert.Contains("đang ăn", _tut.Card.Body);
            Assert.AreEqual(TutorialTarget.None, _tut.Card.Target, "đang chờ bé: không chỉ tay nữa");
            Run(48f);   // bữa dài nhất: bé từ tốn ăn hạt
            Assert.AreEqual(TutorialStep.Feed, _tut.Step, "bé còn đang ăn");
            Assert.AreEqual(TutorialPhase.Watch, _tut.Phase);
            Assert.IsFalse(_tut.CanContinue, "đang ăn bình thường: chưa cần nút Tiếp");
            _now = PetDoing.Free;
            _tut.Update(Dt);
            Assert.AreEqual(TutorialPhase.Watch, _tut.Phase, "vừa ngẩng đầu lên: còn liếm mép");
            Run(3f, () => _tut.Phase == TutorialPhase.Rest);
            Assert.AreEqual(TutorialPhase.Rest, _tut.Phase);
            StringAssert.Contains("ăn xong rồi", _tut.Card.Body);
            float rest = Run(10f, () => _tut.Step != TutorialStep.Feed);
            Assert.AreEqual(TutorialStep.Bathe, _tut.Step);
            Assert.GreaterOrEqual(rest, ReadTime.MinSeconds - Dt, "nghỉ một nhịp trước lời nhắc mới");
        }

        [Test]
        public void EveryLine_StaysLongEnoughToRead()
        {
            var shown = new Dictionary<string, float>();
            _tut.Start();
            float t = 0f;
            while (_tut.Active && t < 200f)
            {
                if (_tut.Phase == TutorialPhase.Ask)
                {
                    if (_tut.Card.WaitFor is TutorialSignal s) _tut.Signal(s);   // người chơi tay nhanh: làm ngay khi thấy
                    else _tut.Next();
                    continue;
                }
                _now = _tut.Phase == TutorialPhase.Watch && shown.GetValueOrDefault(_tut.Card.Body) < 0.5f ? PetDoing.Going : PetDoing.Free;   // bé làm thật nhanh
                string line = _tut.Card.Body;
                _tut.Update(Dt);
                shown[line] = shown.GetValueOrDefault(line) + Dt;
                t += Dt;
            }
            Assert.IsFalse(_tut.Active);
            Assert.GreaterOrEqual(shown.Count, 11, string.Join("\n", shown.Keys));
            foreach (KeyValuePair<string, float> line in shown)
                Assert.GreaterOrEqual(line.Value, ReadTime.Of(line.Key) - Dt, "mất trước khi kịp đọc: " + line.Key);
            Assert.Less(t, 60f, "cả hướng dẫn chỉ thêm tối đa 1 phút đọc chữ");
        }

        [Test]
        public void MealCutShort_WaitsForThePetToComeBack_AndNeverTraps()
        {
            GoTo(TutorialStep.Feed);
            _tut.Signal(TutorialSignal.Fed);
            _now = PetDoing.Eating;
            Run(6f);
            _now = PetDoing.Going;   // bạn gọi bé đi giữa bữa
            Run(2f);
            _now = PetDoing.MealLeft;
            Run(5f);
            Assert.AreEqual(TutorialStep.Feed, _tut.Step);
            StringAssert.Contains("bỏ dở", _tut.Card.Body);
            Assert.IsFalse(_tut.CanContinue);
            _now = PetDoing.Eating;   // bé quay lại ăn nốt
            Run(10f);
            StringAssert.Contains("đang ăn", _tut.Card.Body);
            _now = PetDoing.MealLeft;   // lại bỏ dở, lần này bỏ luôn
            Run(13f);
            Assert.IsTrue(_tut.CanContinue, "bé mãi chưa quay lại: có nút Tiếp");
            Assert.AreEqual(TutorialStep.Feed, _tut.Step);
            _now = PetDoing.Free;   // tô đã dọn
            Run(10f, () => _tut.Step != TutorialStep.Feed);
            Assert.AreEqual(TutorialStep.Bathe, _tut.Step, "không bấm gì cũng tự đi tiếp");
        }

        [Test]
        public void PetNeverFinishes_ButtonComes_AndWorks()
        {
            GoTo(TutorialStep.Bathe);
            _tut.Signal(TutorialSignal.Bathed);
            _now = PetDoing.Bathing;
            Run(59f);
            Assert.IsFalse(_tut.CanContinue);
            _tut.Next();
            Assert.AreEqual(TutorialStep.Bathe, _tut.Step);
            Run(2f);
            Assert.IsTrue(_tut.CanContinue);
            _tut.Next();
            Assert.AreEqual(TutorialStep.Plant, _tut.Step);
        }

        [Test]
        public void PetAsleep_CardShowsHowToWake_RefusalWhileAsleepDoesNotCount()
        {
            GoTo(TutorialStep.Feed);
            string ask = _tut.Card.Body;
            int changed = 0;
            _tut.Changed += () => changed++;
            _f.Pets.SetSleeping(true, SleepPlace.Grass);
            _now = PetDoing.Asleep;
            _tut.Update(Dt);
            Assert.AreEqual(1, changed, "View phải vẽ lại thẻ");
            StringAssert.Contains("gọi bé dậy", _tut.Card.Body);
            Assert.AreEqual(TutorialTarget.Pet, _tut.Card.Target);
            Assert.AreEqual(TutorialGesture.DoubleTap, _tut.Card.Gesture);
            Assert.AreEqual(CareResult.Refused, _f.Care.Feed());
            Assert.AreEqual(TutorialPhase.Ask, _tut.Phase, "bé ngủ thì chưa ăn: không qua bước");
            _f.Pets.SetSleeping(false);
            _now = PetDoing.Free;
            _tut.Update(Dt);
            Assert.AreEqual(ask, _tut.Card.Body);
            _tut.Signal(TutorialSignal.Fed);
            _now = PetDoing.Asleep;   // ăn xong lăn ra ngủ: đừng bắt chờ bé dậy
            Run(10f, () => _tut.Step != TutorialStep.Feed);
            Assert.AreEqual(TutorialStep.Bathe, _tut.Step);
        }

        [TestCase(TutorialSignal.Fed, TutorialStep.Feed, TutorialStep.Bathe)]
        [TestCase(TutorialSignal.Bathed, TutorialStep.Bathe, TutorialStep.Plant)]
        [TestCase(TutorialSignal.Planted, TutorialStep.Plant, TutorialStep.Finish)]
        public void AppClosedWhileWaiting_ResumesAtTheNextStep(TutorialSignal did, TutorialStep at, TutorialStep next)
        {
            GoTo(at);
            _tut.Signal(did);
            _now = PetDoing.Eating;
            Run(1f);
            _tut.Dispose();
            var again = new TutorialService(new SettingsService(_save, _f.Bus), _f.Pets, _f.Bus);
            again.Start();
            Assert.AreEqual(next, again.Step, "việc này làm rồi: mở lại không bắt làm lần nữa");
            Assert.AreEqual(TutorialPhase.Ask, again.Phase);
        }

        [Test]
        public void AppClosedBeforeActing_AsksTheSameStepAgain()
        {
            GoTo(TutorialStep.Bathe);
            _tut.Dispose();
            var again = new TutorialService(new SettingsService(_save, _f.Bus), _f.Pets, _f.Bus);
            again.Start();
            Assert.AreEqual(TutorialStep.Bathe, again.Step);
        }

        [Test]
        public void ActionDoneEarly_StillWaitsForThePet()
        {
            GoTo(TutorialStep.Pet);
            _tut.Signal(TutorialSignal.Fed);   // chưa tới bước cho ăn đã cho ăn
            _tut.Signal(TutorialSignal.Petted);
            _now = PetDoing.Eating;
            Run(20f);
            Assert.AreEqual(TutorialStep.Pet, _tut.Step, "bé đang ăn: chưa nhắc tắm");
            _now = PetDoing.Free;
            Run(10f, () => _tut.Step != TutorialStep.Pet);
            Assert.AreEqual(TutorialStep.Bathe, _tut.Step);
        }

        // ------------------------------------------------------------------ với bộ não thật của bé

        /// <summary>1 nhịp: bé thật cử động rồi hướng dẫn xem bé xong chưa.</summary>
        private void Live(float seconds, System.Func<bool> until = null)
        {
            for (float t = 0f; t < seconds && !(until != null && until()); t += Dt)
            {
                _f.Simulate(Dt, Dt);
                _tut.Update(Dt);
            }
        }

        [Test]
        public void Move_WaitsUntilThePetArrives()
        {
            GoTo(TutorialStep.Move);
            _tut.PetNow = () => _f.Brain.Doing;
            var far = _f.Pos + new System.Numerics.Vector2(3.4f, 0f);
            Assert.IsTrue(_f.Brain.CommandMoveTo(far, _f.Pos));
            _tut.Signal(TutorialSignal.Moved);
            Assert.AreEqual(PetDoing.Going, _f.Brain.Doing);
            Live(20f, () => _tut.Phase == TutorialPhase.Rest);
            Assert.AreEqual(TutorialPhase.Rest, _tut.Phase);
            Assert.AreEqual(PetActivity.Idle, _f.Brain.Activity, "bé tới nơi, đứng lại rồi");
            Live(10f, () => _tut.Step == TutorialStep.Pet);
            Assert.AreEqual(TutorialStep.Pet, _tut.Step);
        }

        [TestCase(BathDry.Groom)]
        [TestCase(BathDry.Towel)]
        [TestCase(BathDry.Bush)]
        [TestCase(BathDry.Sun)]
        public void Bathe_WaitsForTheWholeBath_AndTheDrying(BathDry dry)
        {
            GoTo(TutorialStep.Bathe);
            _tut.PetNow = () => _f.Brain.Doing;
            _f.Brain.ChooseBath = by => new BathChoice(BathStyle.Dip, BathFeel.Curious, dry);
            Assert.IsTrue(_f.Brain.CommandUseZone(ZoneType.Pond, _f.Pos));
            Live(30f, () => _tut.Phase == TutorialPhase.Watch);
            Assert.AreEqual(PetActivity.Bathing, _f.Brain.Activity, "bé vừa chạm nước: trước đây nhảy sang bước gieo hạt ngay chỗ này");
            float seconds = 0f;
            while (_tut.Step == TutorialStep.Bathe && seconds < 90f)
            {
                if (_tut.Phase == TutorialPhase.Rest) Assert.AreEqual(PetDoing.Free, _f.Brain.Doing);
                Live(Dt);
                seconds += Dt;
            }
            Assert.AreEqual(TutorialStep.Plant, _tut.Step);
            float least = _f.Cfg.BatheSeconds + (dry == BathDry.Towel ? BathMood.TowelWaitSeconds : dry == BathDry.Bush ? BathMood.BushDrySeconds : dry == BathDry.Sun ? BathMood.SunDrySeconds : 0f);
            Assert.Greater(seconds, least, "phải chờ hết cả lúc làm khô");
            Assert.Less(seconds, least + 8f);
        }

        [Test]
        public void TowelWait_TellsThePlayerToRub()
        {
            GoTo(TutorialStep.Bathe);
            _tut.Signal(TutorialSignal.Bathed);
            _now = PetDoing.Bathing;
            _tut.Update(Dt);
            _now = PetDoing.TowelWait;
            _tut.Update(Dt);
            StringAssert.Contains("lau khô", _tut.Card.Body, "bé chỉ ngồi chờ vài giây: nói ngay");
            Assert.AreEqual(TutorialTarget.Pet, _tut.Card.Target);
            Assert.AreEqual(TutorialGesture.Rub, _tut.Card.Gesture);
            _now = PetDoing.Petted;   // bạn đang lau
            Run(6f);
            Assert.AreEqual(TutorialStep.Bathe, _tut.Step, "chưa nhấc tay thì chưa sang bước sau");
        }

        /// <summary>Bé tự đi lang thang, tự làm việc riêng lúc rảnh thì không bắt người chơi chờ.</summary>
        [Test]
        public void WhatThePetDoesByItself_IsNotWaitedFor()
        {
            for (int i = 0; i < 3000; i++)
            {
                _f.Simulate(Dt, Dt);
                PetDoing d = _f.Brain.Doing;
                Assert.IsTrue(d == PetDoing.Free || d == PetDoing.Asleep, _f.Brain.Activity + " → " + d);
            }
        }

        [Test]
        public void PetBrain_SaysWhatThePlayerAskedFor()
        {
            _f.Brain.BeginPetting();
            Assert.AreEqual(PetDoing.Petted, _f.Brain.Doing);
            _f.Brain.EndPetting();
            Assert.AreEqual(PetDoing.Petted, _f.Brain.Doing, "còn đang nhảy lên mừng");
            _f.Brain.OnFed(20f);
            Assert.AreEqual(PetDoing.Eating, _f.Brain.Doing);
            _f.Simulate(21f);
            _f.Brain.CommandUseZone(ZoneType.Pond, _f.Pos);
            Assert.AreEqual(PetDoing.Going, _f.Brain.Doing);
        }
    }
}
