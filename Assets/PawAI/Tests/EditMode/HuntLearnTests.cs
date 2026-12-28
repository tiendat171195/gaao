using System;
using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>
    /// Bé học cách chủ đi săn (Phase 27 mốc 3, G75 học theo nét vẽ): hay quẹt / khoanh / đổi hình, phá ấn, né vùng đỏ, nối mấy con;
    /// đủ trận thì mở nút Tự đánh, bé tự vẽ theo đúng cách được dạy (dạy dở thì đánh dở), chủ chạm bãi là lấy lại tay.
    /// </summary>
    public class HuntLearnTests
    {
        private static HuntSimulation NewSim(ulong seed, int stage = 14)
        {
            HuntPlan plan = HuntRig.Stage(stage, BattleElement.Fire, out HunterStats pet, out BattleKit kit);
            return new HuntSimulation(plan, pet, seed, null, kit);
        }

        private static HuntHand Hand(float skill, Action<HuntHand> with = null)
        {
            HuntHand h = HuntHand.Of(skill);
            with?.Invoke(h);
            return h;
        }

        /// <summary>Chủ chỉ quẹt đường chém dài / chủ hay khoanh / chủ thích vẽ hình.</summary>
        private static HuntHand Slasher() => Hand(0.8f, h => { h.Loop = 0f; h.Free = 0f; h.Dodge = 0.3f; h.Chain = 7; });
        private static HuntHand Circler() => Hand(0.8f, h => { h.Loop = 1f; h.Free = 0f; h.Dodge = 0.3f; });
        private static HuntHand Artist() => Hand(0.8f, h => { h.Loop = 0f; h.Free = 1f; h.Dodge = 0.3f; h.Shapes = new[] { 0f, 0f, 1f, 0f }; });

        /// <summary>Chủ đánh `fights` trận bằng bàn tay `hand`, bé ngồi xem ghi vào `style`.</summary>
        private static void Teach(HuntStyle style, HuntHand hand, int fights, ulong seed0 = 100)
        {
            for (int f = 0; f < fights; f++)
            {
                HuntSimulation sim = NewSim(seed0 + (ulong)f);
                SessionPlayer.Teach(sim, new HuntRecorder(style), hand, seed0 + (ulong)f);
                HuntLearn.Credit(style, false, sim.Outcome == HuntOutcome.Won, sim.ScoreHp01);
            }
        }

        private static HuntStyle Fresh()
        {
            var h = new HuntStyle();
            OwnerRules.Fix(h);
            return h;
        }

        private static HuntStyle Taught(HuntHand hand, int fights, ulong seed0 = 100)
        {
            HuntStyle h = Fresh();
            Teach(h, hand, fights, seed0);
            return h;
        }

        /// <summary>Bé tự đánh `fights` trận: thắng mấy trận, trung bình mỗi trận khoanh / né / phá ấn bao nhiêu.</summary>
        private static (int wins, float loops, float hurts, float seals) Auto(HuntStyle style, int fights, int stage = 14)
        {
            int wins = 0, loops = 0, hurts = 0, seals = 0;
            for (int f = 0; f < fights; f++)
            {
                HuntSimulation sim = NewSim(500 + (ulong)f, stage);
                if (HuntPilot.Play(sim, new HuntPilot(style, 500 + (ulong)f)) == HuntOutcome.Won) wins++;
                loops += sim.Loops;
                hurts += sim.Hurts;
                seals += sim.SealsBroken;
            }
            return (wins, loops / (float)fights, hurts / (float)fights, seals / (float)fights);
        }

        [Test]
        public void Newborn_HuntInstinct_NoTeachingYet()
        {
            HuntStyle h = Fresh();
            Assert.AreEqual(HuntStyle.Kinds, h.Strokes.Count);
            Assert.AreEqual(HuntStyle.Targets, h.Target.Count);
            Assert.IsFalse(HuntLearn.CanAuto(h, Species.Cat));
            Assert.AreEqual(10, HuntLearn.FightsLeft(h, Species.Cat), "mèo cần 10 trận chủ tự đánh");
            Assert.AreEqual(HuntLearn.RedPrior, HuntLearn.RedShare(h), 1e-6f, "chưa học thì né theo bản năng mèo con");
            Assert.AreEqual(HuntLearn.SealPrior, HuntLearn.SealShare(h), 1e-6f);
            float sum = 0f;
            for (int k = 0; k < HuntStyle.Kinds; k++) sum += HuntLearn.StrokeShare(h, k);
            Assert.AreEqual(1f, sum, 1e-4f, "các loại nét cộng lại đủ 1");
            Assert.IsNull(HuntLearn.StyleLine(h, Species.Cat), "chưa dạy trận nào thì não chưa có gì để nói về đi săn");
        }

        /// <summary>Bản lưu thời kéo để chạy (trước G75): số trận đã dạy và tài né còn nguyên nên nút Tự đánh không bị khóa lại, thói quen vẽ học lại từ đầu.</summary>
        [Test]
        public void OldSave_KeepsFightsTaught_AndLearnsStrokesFromScratch()
        {
            var json = new NewtonsoftSerializer();
            HuntStyle h = json.Deserialize<HuntStyle>("{\"Counts\":[1.0,2.0,3.0],\"Ready\":[1.0],\"Target\":[4.0,5.0,6.0],\"Distance\":1.4,\"RedSeen\":20.0,\"RedDodged\":18.0,\"OwnerFights\":12,\"OwnerWins\":9,\"AutoFights\":3,\"AutoWins\":2}");
            OwnerRules.Fix(h);
            Assert.AreEqual(12, h.OwnerFights);
            Assert.AreEqual(3, h.AutoFights);
            Assert.IsTrue(HuntLearn.CanAuto(h, Species.Cat), "đã mở Tự đánh thì vẫn mở");
            Assert.Greater(HuntLearn.RedShare(h), 0.7f);
            Assert.AreEqual(HuntStyle.Kinds, h.Strokes.Count);
            Assert.AreEqual(0f, h.Strokes[0]);
            Assert.DoesNotThrow(() => HuntPilot.HandOf(h));
        }

        [Test]
        public void EachWayOfDrawing_IsRemembered()
        {
            HuntStyle slash = Taught(Slasher(), 3), ring = Taught(Circler(), 3), art = Taught(Artist(), 3);
            float Of(HuntStyle h, HuntGesture g) => HuntLearn.StrokeShare(h, (int)g);
            Assert.Greater(Of(slash, HuntGesture.Slash), Of(art, HuntGesture.Slash) + 0.04f, "chủ quẹt thì bé quẹt nhiều hơn");
            Assert.Greater(Of(ring, HuntGesture.Circle), Of(slash, HuntGesture.Circle) + 0.15f, "chủ khoanh thì bé khoanh nhiều hơn");
            Assert.Greater(Of(art, HuntGesture.Z), Of(slash, HuntGesture.Z) + 0.08f, "chủ mê vẽ sét thì bé cũng mê");
            Assert.Greater(slash.Chain, 1.5f, "quen nối nhiều con vào 1 nét");
            Assert.GreaterOrEqual(slash.Rest, 0f);
            StringAssert.Contains("quẹt", HuntLearn.StyleLine(slash, Species.Cat));
            StringAssert.Contains("khoanh", HuntLearn.StyleLine(ring, Species.Cat));
            StringAssert.Contains("3/10", HuntLearn.StyleLine(ring, Species.Cat));
        }

        [Test]
        public void SealsAndRedZones_TheOwnerIgnores_AreLearntAsIgnored()
        {
            HuntStyle care = Taught(Hand(0.9f, h => { h.Seal = 1f; h.Dodge = 1f; }), 3);
            HuntStyle sloppy = Taught(Hand(0.9f, h => { h.Seal = 0f; h.Dodge = 0f; h.Free = 0f; h.Loop = 0f; }), 3);
            Assert.Greater(care.SealSeen, 3f);
            Assert.Greater(sloppy.SealSeen, 3f);
            Assert.Greater(HuntLearn.SealShare(care), 0.6f, "chủ chịu phá ấn");
            Assert.Less(HuntLearn.SealShare(sloppy), HuntLearn.SealShare(care) - 0.1f, "chủ mặc kệ ấn");
            Assert.Greater(sloppy.RedSeen, 2f);
            Assert.Greater(HuntLearn.RedShare(care), HuntLearn.RedShare(sloppy) + 0.05f, "chủ né vùng đỏ / chủ đứng chịu");
        }

        [Test]
        public void Pilot_FightsTheWayItWasTaught()
        {
            HuntStyle slash = Taught(Slasher(), 10), ring = Taught(Circler(), 10);
            Assert.Less(HuntPilot.HandOf(slash).Loop + 0.3f, HuntPilot.HandOf(ring).Loop);
            Assert.Less(Auto(slash, 6).loops + 1f, Auto(ring, 6).loops, "dạy khoanh thì bé khoanh nhiều");

            // cùng lối vẽ, chỉ khác chuyện né vùng đỏ (tay vừa: tay giỏi lao suốt nên không né cũng ít khi trúng)
            HuntHand Plain() => Hand(0.3f, h => { h.Loop = 0f; h.Free = 0f; });
            HuntStyle dodge = Taught(Plain(), 10), stand = Taught(Plain(), 10);
            dodge.RedSeen = stand.RedSeen = 30f;
            dodge.RedDodged = 29f;
            stand.RedDodged = 0f;
            Assert.Less(Auto(dodge, 12, 17).hurts + 0.5f, Auto(stand, 12, 17).hurts, "dạy né thì bé né, dạy đứng chịu thì bé cũng đứng chịu đòn");
        }

        [Test]
        public void GoodTeacher_GoodAuto_PoorTeacher_PoorAuto()
        {
            HuntStyle good = Taught(Hand(0.95f), 12);
            HuntStyle poor = Taught(Hand(0.1f, h => { h.Seal = 0.1f; h.Dodge = 0f; }), 12);
            (int goodWins, _, float goodHurts, _) = Auto(good, 10, 9);
            (int poorWins, _, float poorHurts, _) = Auto(poor, 10, 9);
            TestContext.WriteLine("dạy giỏi thắng " + goodWins + "/10, dạy dở " + poorWins + "/10; trúng đòn " + goodHurts + " / " + poorHurts);
            Assert.Greater(goodWins, poorWins + 3, "auto mạnh hay yếu là do chủ dạy, không phải game tự đánh hộ");
            Assert.GreaterOrEqual(goodWins, 8, "dạy giỏi thì bé tự săn thắng được phần lớn");
        }

        /// <summary>Dat 25/12: "Giảm tự đánh xuống ngang người dạy": chủ còn vụng thì bé tự thắng cỡ như chủ, không hơn hẳn.</summary>
        [Test]
        public void Auto_IsAboutAsGoodAsItsTeacher()
        {
            const int fights = 16;
            foreach (bool sloppy in new[] { false, true })
            {
                HuntHand Teacher() => Hand(0.1f, h =>
                {
                    if (!sloppy) return;
                    h.Seal *= 0.4f;
                    h.Dodge *= 0.3f;
                });
                int owner = 0, pet = 0;
                HuntStyle style = Fresh();
                for (int f = 0; f < 12; f++)
                {
                    HuntSimulation sim = Real(900 + (ulong)f, 14);
                    SessionPlayer.Teach(sim, new HuntRecorder(style), Teacher(), 900 + (ulong)f);
                    HuntLearn.Credit(style, false, sim.Outcome == HuntOutcome.Won, sim.ScoreHp01);
                }
                foreach (int stage in new[] { 10, 13, 15 })   // 29/12: quái hết chậm lúc vẽ nên tay mới đã vất vả từ map 2
                {
                    for (int f = 0; f < fights; f++)
                        if (HuntPathBot.Play(Real(500 + (ulong)f, stage), new HuntPathBot(Teacher(), 40 + (ulong)f), out _) == HuntOutcome.Won) owner++;
                    for (int f = 0; f < fights; f++)
                        if (HuntPilot.Play(Real(500 + (ulong)f, stage), new HuntPilot(style, 500 + (ulong)f)) == HuntOutcome.Won) pet++;
                }
                TestContext.WriteLine((sloppy ? "chủ ẩu" : "chủ mới chơi") + " thắng " + owner + "/48, bé tự thắng " + pet + "/48");
                Assert.Less(owner, 44, "bài thử phải là chủ còn hay thua");
                Assert.LessOrEqual(pet, owner + 12, "bé không giỏi hơn hẳn người dạy");
                Assert.GreaterOrEqual(pet, owner - 16, "mà cũng không tệ hơn hẳn");
            }

            HuntSimulation Real(ulong seed, int stage)
            {
                HuntPlan plan = HuntRig.GameStage(stage, BattleElement.Fire, out HunterStats pet, out BattleKit kit);
                return new HuntSimulation(plan, pet, seed, null, kit);
            }
        }

        /// <summary>Dat 29/12: "Chế độ auto cũng dễ quá vì bé vẽ đúng và chậm nên k bao giờ quái đánh được": từ map 2 bé tự vẽ mà quái không chậm lại, nên có trúng đòn.</summary>
        [Test]
        public void Auto_FromTheSecondMap_FoesDoNotSlowDown_AndLandHits()
        {
            HuntStyle style = Taught(Hand(0.8f), 6);
            foreach (int stage in new[] { 2, 14, 34 })
            {
                HuntSimulation sim = NewSim(700, stage);
                var pilot = new HuntPilot(style, 700);
                float slowest = 1f;
                bool drew = false;
                while (sim.Outcome == HuntOutcome.None)
                {
                    pilot.Act(sim, sim.Config.TickSeconds);
                    sim.Step();
                    drew |= sim.Drawing;
                    slowest = Math.Min(slowest, sim.DrawScaleNow);
                }
                Assert.IsTrue(drew);
                if (stage < 10) Assert.Less(slowest, 0.5f, "map 1 vẫn chậm lúc bé vẽ");
                else Assert.AreEqual(1f, slowest, 1e-3f, HuntRig.Code(stage));
            }
            Assert.GreaterOrEqual(Auto(style, 8, 34).hurts, 1f, "map 4: bé tự đánh cũng phải trúng đòn");
        }

        [Test]
        public void Skill_FollowsHandSpeed_ButNeverAboveRecentForm()
        {
            HuntStyle Of(float speed, float form) { HuntStyle h = Fresh(); h.OwnerFights = 12; h.OwnerWins = (int)(12 * form); h.Speed = speed; h.FormFights = 6f; h.FormScore = 6f * form; return h; }
            Assert.AreEqual(0.5f, HuntPilot.SkillOf(Of(9f, 0.95f)), 0.05f, "vẽ 9 m/giây, trận nào cũng thắng đẹp: khéo vừa như chủ");
            Assert.Greater(HuntPilot.SkillOf(Of(11.4f, 0.98f)), HuntPilot.SkillOf(Of(7f, 0.98f)) + 0.4f);
            Assert.Less(HuntPilot.SkillOf(Of(16f, 0.4f)), 0.12f, "tay nhanh mà hay thua: bé cũng chỉ tới đó");
            Assert.LessOrEqual(HuntPilot.SkillOf(Of(-1f, 0.95f)), 0.3f, "bản lưu cũ chưa đo tốc độ tay");
            Assert.AreEqual(HuntPilot.SkillOf(null), HuntPilot.SkillOf(Fresh()), 0.1f, "chưa dạy trận nào thì còn vụng");
        }

        [Test]
        public void HandSpeed_IsMeasuredFromTheStroke()
        {
            foreach (float k in new[] { 0.1f, 0.5f, 0.9f })
                Assert.AreEqual(6f + 6f * k, Taught(Hand(k), 2).Speed, 0.8f, "tay nghề " + k);
            HuntStyle h = Fresh();
            HuntLearn.NoteSpeed(h, 0.5f, 0.2f);
            HuntLearn.NoteSpeed(h, float.NaN, 1f);
            HuntLearn.NoteSpeed(h, 5f, 0f);
            Assert.AreEqual(-1f, h.Speed, "nét quá ngắn / số hỏng thì không tính");
        }

        [Test]
        public void Pilot_SameSeed_SameFight()
        {
            HuntStyle h = Taught(Circler(), 2);
            HuntSimulation a = NewSim(77), b = NewSim(77);
            HuntPilot.Play(a, new HuntPilot(h, 5));
            HuntPilot.Play(b, new HuntPilot(h, 5));
            Assert.AreEqual(a.Outcome, b.Outcome);
            Assert.AreEqual(a.Hunter.Hp, b.Hunter.Hp, 1e-5f);
            Assert.AreEqual(a.Time, b.Time, 1e-5f);
        }

        [Test]
        public void ChangedStyle_PetFollowsAfterAFewFights()
        {
            HuntStyle h = Taught(Slasher(), 6);
            float before = HuntLearn.StrokeShare(h, (int)HuntGesture.Circle);
            Teach(h, Circler(), 4, 300);
            Assert.Greater(HuntLearn.StrokeShare(h, (int)HuntGesture.Circle), before + 0.1f, "đổi cách đánh vài trận thì bé đổi theo");
        }

        // ------------------------------------------------------------------ qua HuntSession (như trong game)

        private sealed class World
        {
            public readonly ManualTimeProvider Time = new ManualTimeProvider(GardenFixture.T0);
            public readonly EventBus Bus = new EventBus();
            public readonly PetService Pets;
            public readonly AdventureService Adv;
            public readonly List<HuntFinished> Finished = new List<HuntFinished>();

            public World()
            {
                GameConfig c = GameConfig.CreateDefault();
                Pets = new PetService(Time, new SeededRandom(3), new InMemorySaveService(new NewtonsoftSerializer()), Bus, c);
                Pets.LoadOrCreate("Kem");
                var health = new HealthService(Pets, Time, c);
                var evo = new EvolutionService(Pets, health, Time, Bus, c);
                Adv = new AdventureService(Pets, evo, health, null, Bus);
                Bus.Subscribe<HuntFinished>(e => Finished.Add(e));
            }

            public HuntSession Start(ulong seed)
            {
                HuntSession s = Adv.StartHunt(0, seed);
                s.Events = Bus;
                return s;
            }

            /// <summary>Chủ tự đánh tới hết trận.</summary>
            public void OwnerPlays(HuntSession s) => SessionPlayer.Play(s, 0.7f, 5);
        }

        [Test]
        public void Session_AutoLocked_UntilTaughtEnough_ThenUnlocks()
        {
            var w = new World();
            HuntSession first = w.Start(1);
            Assert.IsFalse(first.CanAuto);
            Assert.IsFalse(first.SetAuto(true), "chưa dạy đủ thì không bật được");
            Assert.AreEqual(0, first.Taught);
            Assert.AreEqual(10, first.FightsToLearn);
            w.OwnerPlays(first);
            Assert.AreEqual(1, w.Pets.Brain.Hunt.OwnerFights, "1 trận chủ tự đánh = 1 trận dạy");
            Assert.IsTrue(w.Finished[0].Taught);
            Assert.IsFalse(w.Finished[0].Unlocked);

            w.Pets.Brain.Hunt.OwnerFights = 9;
            HuntSession tenth = w.Start(2);
            w.OwnerPlays(tenth);
            Assert.IsTrue(tenth.UnlockedThisFight);
            Assert.IsTrue(w.Finished[1].Unlocked);
            Assert.IsTrue(tenth.CanAuto);
        }

        [Test]
        public void Session_QuitRightAway_TeachesNothing()
        {
            var w = new World();
            HuntSession s = w.Start(3);
            s.Update(2f);
            s.Quit();
            Assert.AreEqual(0, w.Pets.Brain.Hunt.OwnerFights, "vào rồi bỏ ngay không tính là dạy");
            Assert.IsFalse(w.Finished[0].Taught);
        }

        private static HuntStroke Across()
        {
            var line = new HuntStroke();
            line.Add(-1f, 0f);
            line.Add(2f, 0f);
            return line;
        }

        [Test]
        public void Session_Auto_PetDraws_OwnerTouchTakesBack_AutoFightDoesNotTeach()
        {
            var w = new World();
            w.Pets.Brain.Hunt.OwnerFights = 10;
            HuntSession s = w.Start(4);
            Assert.IsTrue(s.SetAuto(true));
            bool drew = false;
            for (int i = 0; i < 300; i++)
            {
                s.Update(s.Sim.Config.TickSeconds);
                drew |= s.Pilot.Drawing && s.Pilot.Plan.Count >= 2;   // View vẽ lại nét này cho chủ xem
            }
            Assert.IsTrue(s.Auto);
            Assert.IsTrue(drew);
            Assert.Greater(s.Sim.Strokes, 0, "bé tự vẽ mà lao");
            Assert.IsFalse(s.Stroke(Across(), 0.3f), "đang tự đánh thì nét của chủ chưa tính, phải lấy lại tay trước");
            Assert.IsFalse(s.MoveTo(1f, 1f));
            Assert.IsTrue(s.TakeBack());
            Assert.IsFalse(s.Auto, "chủ chạm bãi là lấy lại tay");
            Assert.IsTrue(s.TookBack);
            Assert.IsFalse(s.TakeBack(), "chỉ báo 1 lần");
            Assert.IsFalse(s.Sim.Drawing, "bỏ nét bé đang vẽ dở");
            Assert.IsTrue(s.MoveTo(1f, 1f));
            Assert.IsTrue(s.SetAuto(true));
            for (int i = 0; i < 20000 && !s.Finished; i++) s.Update(s.Sim.Config.TickSeconds);
            Assert.IsTrue(s.Finished);
            HuntStyle h = w.Pets.Brain.Hunt;
            Assert.AreEqual(10, h.OwnerFights, "trận bé tự đánh không tính là chủ dạy");
            Assert.AreEqual(1, h.AutoFights);
            Assert.IsTrue(w.Finished[0].Auto);
        }

        [Test]
        public void Brain_LogsHunts_AutoHunts_AndHuntStyleGoesIntoHabits()
        {
            var f = new GardenFixture();
            var brain = new BrainService(f.Pets, f.Time, f.Bus, utc => utc);
            BrainData b = f.Pets.Brain;
            b.Hunt.OwnerFights = 4;
            f.Bus.Publish(new HuntFinished(true, false, true, false));
            f.Bus.Publish(new HuntFinished(false, true, false, false));
            DayLog d = b.Days[b.Days.Count - 1];
            Assert.AreEqual(2, d.Hunts);
            Assert.AreEqual(1, d.HuntWins);
            Assert.AreEqual(1, d.AutoHunts);
            Assert.AreEqual(1, d.Acts[(int)OwnerAct.Hunt], "chỉ trận chủ tự đánh mới là việc chủ làm");
            Assert.IsTrue(BrainRules.HabitLines(b).Exists(l => l.Contains("4/10")), "lối săn học từ bạn đi vào não cho LLM");
            Assert.IsNotNull(brain);
        }

        [Test]
        public void FirstAutoWin_IsAMemory()
        {
            var f = new GardenFixture();
            var brain = new BrainService(f.Pets, f.Time, f.Bus, utc => utc);
            BrainData b = f.Pets.Brain;
            b.Hunt.AutoWins = 1;
            f.Bus.Publish(new HuntFinished(true, true, false, false));
            Assert.IsTrue(b.Memories.Exists(m => m.Text.Contains("tự săn thắng")));
            f.Bus.Publish(new HuntFinished(true, false, true, true));
            Assert.IsTrue(b.Memories.Exists(m => m.Text.Contains("tự săn được")), "bé nhớ ngày học xong");
            Assert.IsNotNull(brain);
        }
    }
}
