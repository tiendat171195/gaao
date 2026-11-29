using System;
using System.Collections.Generic;
using NUnit.Framework;
using PawFit.Battle;
using PawFit.Core;
using PawFit.Pet;

namespace PawFit.Tests
{
    /// <summary>Phase 16.3: sổ chiêu, chấm luyện vẽ, độ thuần thục đòn vẽ hình.</summary>
    public class SkillBookTests
    {
        private static readonly DateTime T0 = new DateTime(2026, 11, 29, 8, 0, 0, DateTimeKind.Utc);
        private readonly TouchRecognizer _rec = new TouchRecognizer();

        [Test]
        public void Moves_FollowLessonOrder_UnlockByStage_WithElementShapes()
        {
            List<SkillBookEntry> fire = SkillBook.Moves(new BattleKit(BattleElement.Fire, 2), m => m == 0 ? 10 : m == 1 ? 4 : 0, m => 3, 10);
            Assert.AreEqual(7, fire.Count);
            CollectionAssert.AreEqual(BattleSession.LessonOrder, fire.ConvertAll(e => e.Move), "đúng thứ tự dạy ở sân tập");
            Assert.AreEqual("Cắn", fire[0].Name);
            Assert.IsTrue(fire[0].Learned);
            Assert.AreEqual(4, fire[1].Progress);
            Assert.IsFalse(fire[1].Learned);
            SkillBookEntry ball = fire.Find(e => e.Move == MoveKind.Special), storm = fire.Find(e => e.Move == MoveKind.Special2);
            SkillBookEntry breath = fire.Find(e => e.Move == MoveKind.Special3), ult = fire.Find(e => e.Move == MoveKind.Ultimate);
            Assert.AreEqual("Cầu lửa", ball.Name);
            Assert.AreEqual(Shape.Caret, ball.Shape);
            StringAssert.Contains("dấu mũ", ball.How);
            Assert.IsTrue(storm.Unlocked, "Teen: mở chiêu hệ 2");
            Assert.AreEqual("Lốc lửa", storm.Name);
            StringAssert.Contains("xoắn ốc", storm.How);
            Assert.IsFalse(breath.Unlocked);
            Assert.AreEqual("Phun lửa", breath.Name, "chưa mở vẫn ghi trước tên chiêu");
            Assert.AreEqual("Adult", breath.UnlockAt);
            Assert.AreEqual("Adult", ult.UnlockAt);
            StringAssert.Contains("Nộ", ult.Effect);
            Assert.AreEqual(0, ball.Stars, "chưa thuộc: chưa có sao");
            foreach (SkillBookEntry e in fire)
            {
                Assert.IsNotEmpty(e.Effect, e.Name);
                Assert.IsNotEmpty(e.How, e.Name);
                Assert.AreEqual(e.Slot >= 0, e.Drawn, e.Name);
            }

            List<SkillBookEntry> none = SkillBook.Moves(new BattleKit(BattleElement.None, 4), m => 10, m => 2, 10);
            Assert.AreEqual(5, none.Count, "chưa có hệ: không có chiêu hệ 2 / 3");
            Assert.AreEqual(Shape.V, none.Find(e => e.Move == MoveKind.Special).Shape);
            Assert.AreEqual(Shape.Z, none.Find(e => e.Move == MoveKind.Ultimate).Shape);
            Assert.AreEqual(2, none.Find(e => e.Move == MoveKind.Special).Stars);
            Assert.AreEqual(0, none.Find(e => e.Move == MoveKind.Quick).Stars, "đòn không vẽ hình: không có sao");
        }

        [Test]
        public void Signatures_Defenses_Counters_ReadNumbersFromConfig()
        {
            var cfg = new BattleConfig { MeteorSeconds = 0.9f, DodgeSeconds = 0.3f };
            List<SkillTip> sig = SkillBook.Signatures(cfg);
            CollectionAssert.AreEqual(new[] { "Sao băng", "Phản công", "Liên hoàn trảo", "Bổ núi" }, sig.ConvertAll(t => t.Name));
            StringAssert.Contains("0,9 giây", sig[0].How, "số theo BattleConfig, dấu phẩy kiểu Việt");
            List<SkillTip> def = SkillBook.Defenses(cfg);
            Assert.AreEqual(3, def.Count);
            StringAssert.Contains("0,3 giây", def[2].Effect);
            Assert.AreEqual(6, SkillBook.Counters.Length);
            Assert.AreEqual("1,6", SkillBook.Num(1.6f));
        }

        [Test]
        public void Practice_EveryElementShape_IsRecognized_WithStars()
        {
            foreach (BattleElement e in ElementSkills.Elements)
                for (int slot = 0; slot < 4; slot++)
                {
                    PracticeResult r = GesturePractice.Check(TouchRecognizerTests.Stroke(SkillGestures.Of(e, slot), 320f, 0f, 3f, seed: 9), e, slot, _rec);
                    Assert.IsTrue(r.Recognized, e + " ô " + slot + ": " + r.Tip);
                    Assert.GreaterOrEqual(r.Stars, 2, "vẽ sát mẫu: ít nhất 2 sao");
                    Assert.Greater(r.Score, 0.8f);
                    Assert.IsNotEmpty(r.Tip);
                }
            Assert.AreEqual("★★☆", GesturePractice.StarText(2));
            Assert.AreEqual(3, GesturePractice.Stars(1.25f));
            Assert.AreEqual(1, GesturePractice.Stars(0.9f));
        }

        [Test]
        public void Practice_Mistakes_GiveTheRightTip()
        {
            // vẽ chữ W (Phun lửa) khi đang luyện xoắn ốc (Lốc lửa)
            PracticeResult w = GesturePractice.Check(TouchRecognizerTests.Stroke(Shape.W), BattleElement.Fire, 1, _rec);
            Assert.IsFalse(w.Recognized);
            Assert.AreEqual(Shape.W, w.Got);
            StringAssert.Contains("chữ W", w.Tip);

            var line = new List<SwipePoint>();
            for (int i = 0; i <= 20; i++) line.Add(new SwipePoint(300f + 15f * i, 400f, i * 0.01));
            StringAssert.Contains("Nét thẳng", GesturePractice.Check(line, BattleElement.Fire, 0, _rec).Tip);

            var tap = new List<SwipePoint> { new SwipePoint(500f, 500f, 0), new SwipePoint(502f, 501f, 0.1) };
            StringAssert.Contains("đừng chỉ chạm", GesturePractice.Check(tap, BattleElement.Water, 0, _rec).Tip);

            StringAssert.Contains("nhanh hơn", GesturePractice.Check(TouchRecognizerTests.Stroke(Shape.Caret, seconds: 3.0), BattleElement.Fire, 0, _rec).Tip);

            // vòng tròn bé xíu ở hệ Lửa (hệ Lửa không có vòng tròn): nhắc vẽ to hơn
            PracticeResult small = GesturePractice.Check(TouchRecognizerTests.Stroke(Shape.Circle, 70f), BattleElement.Fire, 0, _rec);
            Assert.IsFalse(small.Recognized);
            StringAssert.Contains("to hơn", small.Tip);

            StringAssert.Contains("không cần vẽ", GesturePractice.Check(line, BattleElement.None, 1, _rec).Tip, "chưa có hệ: không có ô 1");
        }

        [Test]
        public void MasteryRules_StepTowardDrawQuality_StarsNeedLearned()
        {
            Assert.AreEqual(MasteryRules.Rate, MasteryRules.Step(0f, 1.3f), 1e-5f, "1 lần vẽ đẹp nhất: nhích 15%");
            float m = 0f;
            for (int i = 0; i < 20; i++) m = MasteryRules.Step(m, 1.3f);
            Assert.Greater(m, 0.9f);
            for (int i = 0; i < 20; i++) m = MasteryRules.Step(m, 0.85f);
            Assert.Less(m, 0.1f, "vẽ ẩu mãi thì tụt");
            Assert.AreEqual(0, MasteryRules.Stars(0.9f, false), "chưa thuộc: chưa có sao");
            Assert.AreEqual(1, MasteryRules.Stars(0.1f, true));
            Assert.AreEqual(2, MasteryRules.Stars(0.5f, true));
            Assert.AreEqual(3, MasteryRules.Stars(0.75f, true));
        }

        private (PetService pets, EvolutionService evo) NewPet()
        {
            var time = new ManualTimeProvider(T0);
            var bus = new EventBus();
            GameConfig cfg = GameConfig.CreateDefault();
            var pets = new PetService(time, new SeededRandom(5), new InMemorySaveService(new NewtonsoftSerializer()), bus, cfg);
            pets.LoadOrCreate("Kem");
            var evo = new EvolutionService(pets, new HealthService(pets, time, cfg), time, bus, cfg);
            return (pets, evo);
        }

        [Test]
        public void EvolutionService_Mastery_OnlyDrawnSkills_OldSaveGrows()
        {
            (PetService pets, EvolutionService evo) = NewPet();
            pets.Current.Growth.SkillMastery = null;   // file lưu trước Phase 16.3
            pets.Current.Growth.SkillProgress = new int[4];
            evo.TrainMastery((int)MoveKind.Quick, 1.3f);
            Assert.AreEqual(0f, evo.Mastery((int)MoveKind.Quick), "cắn không có độ thuần thục");
            evo.TrainMastery((int)MoveKind.Special2, 1.3f);
            Assert.AreEqual(MasteryRules.Rate, evo.Mastery((int)MoveKind.Special2), 1e-5f);
            Assert.AreEqual(7, pets.Current.Growth.SkillMastery.Length, "file cũ: tự nới đủ 7 ô");
            Assert.AreEqual(7, pets.Current.Growth.SkillProgress.Length);
            Assert.AreEqual(0, evo.MasteryStars((int)MoveKind.Special2), "chưa thuộc: chưa có sao");
            for (int i = 0; i < 10; i++) evo.PracticeSkill((int)MoveKind.Special2);
            Assert.AreEqual(1, evo.MasteryStars((int)MoveKind.Special2));
        }

        [Test]
        public void Session_YourDrawnSkill_TrainsMastery()
        {
            (PetService pets, EvolutionService evo) = NewPet();
            pets.Current.Growth.Stage = EvolutionStage.Adult;
            pets.Current.Growth.Form = AdultForm.Fire;
            var s = new BattleSession(BattleMode.BotFight, BotLevel.Easy, pets, evo, 3);
            Assert.AreEqual(BattleElement.Fire, s.Sim.KitOf(BattleSession.PlayerSide).Element);
            var ev = new List<BattleEvent>();
            for (int i = 0; i < 30; i++) s.Advance(1f / 30f, ev);   // qua lúc chờ ra đòn đầu
            Assert.IsTrue(s.PlayerSwipe(new SwipeResult { Kind = SwipeKind.Skill, Direction = 0, Quality = 1.3f }, ev), "vẽ Cầu lửa");
            Assert.IsTrue(ev.Exists(e => e.Kind == BattleEventKind.AttackStarted && e.Move == MoveKind.Special));
            Assert.AreEqual(MasteryRules.Rate, evo.Mastery((int)MoveKind.Special), 1e-4f, "vẽ đẹp nhất: độ thuần thục nhích lên");
            for (int i = 0; i < 40; i++) s.Advance(1f / 30f, ev);
            s.PlayerSwipe(new SwipeResult { Kind = SwipeKind.Tap, Quality = 1f }, ev);
            Assert.AreEqual(0f, evo.Mastery((int)MoveKind.Quick), "đòn không vẽ hình: không tính");
        }
    }
}
