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
    /// Phase 27 mốc 3: bé học cách chủ đi săn (xông / lùi / né vùng đỏ / nhắm quái), đủ trận thì mở nút Tự đánh,
    /// bé tự đánh theo đúng cách được dạy (dạy dở thì đánh dở), chủ kéo cần là lấy lại tay.
    /// </summary>
    public class HuntLearnTests
    {
        private static readonly HunterStats Stats = new HunterStats { Hp = 100f, Atk = 10f, Def = 10f, Spd = 10f, Crit = 0f };
        private static readonly BattleKit Kit = new BattleKit(BattleElement.None, 0);

        private static HuntSimulation NewSim(ulong seed, int number = 1)
        {
            HuntPlan plan = HuntPlan.Create(0, number, false, StatsRules.Compute(EvolutionStage.Child, AdultForm.None, 1f, new StatsConfig()));
            return new HuntSimulation(plan, Stats, seed, null, Kit);
        }

        /// <summary>Chủ kiểu "xông thẳng": luôn chạy vào con gần nhất, không né gì.</summary>
        private static void Rusher(HuntSimulation sim)
        {
            HuntMonster m = HuntSituations.Nearest(sim, out float edge);
            if (m == null || edge < 0.3f)
            {
                sim.SetMove(0f, 0f);
                return;
            }
            sim.SetMove(m.X - sim.Hunter.X, m.Y - sim.Hunter.Y);
        }

        /// <summary>Chủ kiểu "thả diều": quái tới gần thì lùi ra.</summary>
        private static void Kiter(HuntSimulation sim)
        {
            HuntMonster m = HuntSituations.Nearest(sim, out float edge);
            if (m == null || edge > 2.5f)
            {
                sim.SetMove(0f, 0f);
                return;
            }
            sim.SetMove(sim.Hunter.X - m.X, sim.Hunter.Y - m.Y);
        }

        /// <summary>Chủ đứng yên cả trận (để bé tự cào, không bao giờ né).</summary>
        private static void Stander(HuntSimulation sim) => sim.SetMove(0f, 0f);

        /// <summary>Chủ đánh `fights` trận theo kiểu `policy`, bé ngồi xem ghi vào `style`.</summary>
        private static void Teach(HuntStyle style, Action<HuntSimulation> policy, int fights, ulong seed0 = 100)
        {
            for (int f = 0; f < fights; f++)
            {
                HuntSimulation sim = NewSim(seed0 + (ulong)f);
                var rec = new HuntRecorder(style);
                float dt = sim.Config.TickSeconds;
                for (int i = 0; i < 20000 && sim.Outcome == HuntOutcome.None; i++)
                {
                    policy(sim);
                    rec.Observe(sim, sim.Hunter.MoveX, sim.Hunter.MoveY, dt);
                    sim.Step();
                }
                HuntLearn.Credit(style, false, sim.Outcome == HuntOutcome.Won);
            }
        }

        private static HuntStyle Fresh()
        {
            var h = new HuntStyle();
            OwnerRules.Fix(h);
            return h;
        }

        /// <summary>Phần việc chạy `move` chủ chọn, gộp mọi tình huống.</summary>
        private static float Share(HuntStyle h, HuntMove move)
        {
            float all = 0f, one = 0f;
            for (int s = 0; s < HuntStyle.Situations; s++)
            for (int a = 0; a < HuntStyle.FirstButton; a++)
            {
                float c = h.Counts[HuntLearn.Index(s, a)];
                all += c;
                if (a == (int)move) one += c;
            }
            return all > 0f ? one / all : 0f;
        }

        /// <summary>Bé tự đánh `fights` trận: số lần né sát vùng đỏ, khoảng cách trung bình tới quái gần nhất, số trận thắng.</summary>
        private static (int dodges, float edge, int wins) Auto(HuntStyle style, int fights, ulong seed0 = 500)
        {
            int hurts = 0, wins = 0, n = 0;
            float edgeSum = 0f;
            for (int f = 0; f < fights; f++)
            {
                HuntSimulation sim = NewSim(seed0 + (ulong)f);
                var pilot = new HuntPilot(style, seed0 + (ulong)f);
                float dt = sim.Config.TickSeconds;
                for (int i = 0; i < 20000 && sim.Outcome == HuntOutcome.None; i++)
                {
                    pilot.Act(sim, dt);
                    if (HuntSituations.Nearest(sim, out float e) != null && e < 20f)
                    {
                        edgeSum += e;
                        n++;
                    }
                    sim.Step();
                }
                hurts += sim.Dodges;
                if (sim.Outcome == HuntOutcome.Won) wins++;
            }
            return (hurts, n > 0 ? edgeSum / n : 0f, wins);
        }

        [Test]
        public void Newborn_HuntInstinct_NoTeachingYet()
        {
            HuntStyle h = Fresh();
            Assert.AreEqual(HuntStyle.Situations * HuntStyle.Actions, h.Counts.Count);
            Assert.AreEqual(HuntStyle.Situations * HuntStyle.Buttons, h.Ready.Count);
            Assert.IsFalse(HuntLearn.CanAuto(h, Species.Cat));
            Assert.AreEqual(10, HuntLearn.FightsLeft(h, Species.Cat), "mèo cần 10 trận chủ tự đánh");
            Assert.AreEqual(HuntLearn.RedPrior, HuntLearn.RedShare(h), 1e-6f, "chưa học thì né theo bản năng mèo con");
            Assert.IsNull(HuntLearn.StyleLine(h, Species.Cat), "chưa dạy trận nào thì não chưa có gì để nói về đi săn");
        }

        [Test]
        public void OldLayout_IsResetNotScrambled()
        {
            var h = new HuntStyle { Counts = new List<float>(new float[42]), Target = new List<float> { 1f, 2f } };
            h.Counts[5] = 3f;
            OwnerRules.Fix(h);
            Assert.AreEqual(HuntStyle.Situations * HuntStyle.Actions, h.Counts.Count);
            Assert.AreEqual(0f, h.Counts[5], "bố cục cũ thì đếm lại từ đầu, không lệch cột");
            Assert.AreEqual(HuntStyle.Targets, h.Target.Count);
        }

        [Test]
        public void Rusher_TeachesRushing_Kiter_TeachesKeepingAway()
        {
            HuntStyle rush = Fresh(), kite = Fresh();
            Teach(rush, Rusher, 3);
            Teach(kite, Kiter, 3);
            Assert.Greater(Share(rush, HuntMove.Approach), Share(kite, HuntMove.Approach) + 0.05f, "chủ xông thì bé xông nhiều hơn");
            Assert.Greater(Share(kite, HuntMove.Retreat), Share(rush, HuntMove.Retreat) + 0.2f, "chủ thả diều thì bé lùi nhiều hơn");
            Assert.Less(rush.Distance + 0.5f, kite.Distance, "khoảng cách quen: chủ xông đứng sát, chủ thả diều đứng xa");
            StringAssert.Contains("xông", HuntLearn.StyleLine(rush, Species.Cat));
            StringAssert.Contains("3/10", HuntLearn.StyleLine(rush, Species.Cat));
        }

        [Test]
        public void GoodDodger_TeachesDodging_StanderTeachesTakingHits()
        {
            HuntStyle dodge = Fresh(), stand = Fresh();
            Teach(dodge, s => _dodgeBot.Act(s, s.Config.TickSeconds), 3);
            Teach(stand, Stander, 3);
            Assert.Greater(dodge.RedSeen, 2f);
            Assert.Greater(stand.RedSeen, 2f);
            Assert.Greater(HuntLearn.RedShare(dodge), 0.55f, "chủ né giỏi");
            Assert.Less(HuntLearn.RedShare(stand), 0.15f, "chủ đứng chịu đòn");
        }

        private readonly HuntBot _dodgeBot = new HuntBot(1f, 9);

        [Test]
        public void Pilot_FightsTheWayItWasTaught()
        {
            HuntStyle rush = Fresh(), kite = Fresh();
            Teach(rush, Rusher, 10);
            Teach(kite, Kiter, 10);
            (int _, float rushEdge, int _) = Auto(rush, 6);
            (int _, float kiteEdge, int _) = Auto(kite, 6);
            Assert.Less(rushEdge + 0.3f, kiteEdge, "dạy xông thì bé áp sát, dạy thả diều thì bé giữ xa");

            // cùng lối chạy, chỉ khác chuyện né vùng đỏ
            HuntStyle dodge = Fresh(), stand = Fresh();
            Teach(dodge, Rusher, 10);
            Teach(stand, Rusher, 10);
            dodge.RedSeen = stand.RedSeen = 30f;
            dodge.RedDodged = 29f;
            stand.RedDodged = 0f;
            (int dodged, float _, int _) = Auto(dodge, 8);
            (int stood, float _, int _) = Auto(stand, 8);
            Assert.Greater(dodged, stood * 3, "dạy né thì bé né, dạy đứng chịu thì bé cũng đứng chịu đòn");
        }

        [Test]
        public void GoodTeacher_GoodAuto_PoorTeacher_PoorAuto()
        {
            HuntStyle good = Fresh(), poor = Fresh();
            var gb = new HuntBot(0.9f, 9);
            var pb = new HuntBot(0.3f, 9);
            Teach(good, s => gb.Act(s, s.Config.TickSeconds), 10);
            Teach(poor, s => pb.Act(s, s.Config.TickSeconds), 10);
            (int _, float _, int goodWins) = Auto(good, 8);
            (int _, float _, int poorWins) = Auto(poor, 8);
            (int _, float _, int newbornWins) = Auto(Fresh(), 8);
            Assert.Greater(goodWins, poorWins + 1, "auto mạnh hay yếu là do chủ dạy, không phải game tự đánh hộ");
            Assert.GreaterOrEqual(poorWins, newbornWins);
            Assert.GreaterOrEqual(goodWins, 4, "dạy giỏi thì bé tự săn thắng được phần lớn");
        }

        [Test]
        public void Auto_UnderstandsLevelGoal_PicksFruit()
        {
            HuntStyle good = Fresh();
            var gb = new HuntBot(0.9f, 9);
            Teach(good, s => gb.Act(s, s.Config.TickSeconds), 10);
            int wins = 0;
            for (int f = 0; f < 8; f++)
            {
                HuntSimulation sim = NewSim(500 + (ulong)f, 3);
                Assert.AreEqual(HuntGoal.Collect, sim.Plan.Goal);
                if (HuntPilot.Play(sim, new HuntPilot(good, (ulong)f)) == HuntOutcome.Won) wins++;
            }
            Assert.GreaterOrEqual(wins, 4, "màn hái quả: bé tự đi hái");
        }

        [Test]
        public void Pilot_SameSeed_SameFight()
        {
            HuntStyle h = Fresh();
            Teach(h, Rusher, 2);
            HuntSimulation a = NewSim(77), b = NewSim(77);
            HuntPilot.Play(a, new HuntPilot(h, 5));
            HuntPilot.Play(b, new HuntPilot(h, 5));
            Assert.AreEqual(a.Outcome, b.Outcome);
            Assert.AreEqual(a.Hunter.Hp, b.Hunter.Hp, 1e-5f);
            Assert.AreEqual(a.Time, b.Time, 1e-5f);
        }

        [Test]
        public void Pilot_UsesButtons_AsOftenAsOwner()
        {
            HuntStyle eager = Fresh(), saver = Fresh();
            int s = (int)HuntSituation.Near;
            for (int i = 0; i < 40; i++)
            {
                HuntLearn.CountReady(eager, s, 0);
                HuntLearn.Count(eager, s, HuntStyle.FirstButton + 0);   // chủ có chiêu là bấm ngay
                HuntLearn.CountReady(saver, s, 0);   // chủ để dành, không bấm
            }
            Assert.Greater(HuntLearn.ButtonRate(eager, s, 0), 0.85f);
            Assert.Less(HuntLearn.ButtonRate(saver, s, 0), 0.02f);
        }

        [Test]
        public void ChangedStyle_PetFollowsAfterAFewFights()
        {
            HuntStyle h = Fresh();
            Teach(h, Kiter, 6);
            float before = Share(h, HuntMove.Approach);
            Teach(h, Rusher, 4, 300);
            Assert.Greater(Share(h, HuntMove.Approach), before, "đổi cách đánh vài trận thì bé đổi theo");
            Assert.Less(h.Distance, 1f, "khoảng cách quen cũng đổi theo");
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

            /// <summary>Chủ tự đánh kiểu xông tới hết trận.</summary>
            public void OwnerPlays(HuntSession s)
            {
                for (int i = 0; i < 20000 && !s.Finished; i++)
                {
                    HuntMonster m = HuntSituations.Nearest(s.Sim, out float edge);
                    if (m == null || edge < 0.3f) s.Move(0f, 0f);
                    else s.Move(m.X - s.Sim.Hunter.X, m.Y - s.Sim.Hunter.Y);
                    s.Update(s.Sim.Config.TickSeconds);
                }
            }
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

        [Test]
        public void Session_Auto_PetFights_OwnerTouchTakesBack_AutoFightDoesNotTeach()
        {
            var w = new World();
            w.Pets.Brain.Hunt.OwnerFights = 10;
            HuntSession s = w.Start(4);
            Assert.IsTrue(s.SetAuto(true));
            float x0 = s.Sim.Hunter.X, y0 = s.Sim.Hunter.Y;
            for (int i = 0; i < 300; i++)
            {
                s.Move(0f, 0f);   // View gửi cần điều khiển rỗng mỗi khung hình: bé vẫn tự đánh
                s.Update(s.Sim.Config.TickSeconds);
            }
            Assert.IsTrue(s.Auto);
            Assert.Greater(Math.Abs(s.Sim.Hunter.X - x0) + Math.Abs(s.Sim.Hunter.Y - y0), 0.3f, "bé tự chạy tới đánh");
            s.Move(1f, 0f);
            Assert.IsFalse(s.Auto, "chủ kéo cần là lấy lại tay");
            Assert.IsTrue(s.TookBack);
            Assert.IsTrue(s.SetAuto(true));
            for (int i = 0; i < 20000 && !s.Finished; i++)
            {
                s.Move(0f, 0f);
                s.Update(s.Sim.Config.TickSeconds);
            }
            Assert.IsTrue(s.Finished);
            HuntStyle h = w.Pets.Brain.Hunt;
            Assert.AreEqual(10, h.OwnerFights, "trận bé tự đánh không tính là chủ dạy");
            Assert.AreEqual(1, h.AutoFights);
            Assert.IsTrue(w.Finished[0].Auto);
        }

        [Test]
        public void Session_SkillPressDuringAuto_TakesBack()
        {
            var w = new World();
            w.Pets.Brain.Hunt.OwnerFights = 10;
            HuntSession s = w.Start(5);
            s.SetAuto(true);
            s.Pounce();
            Assert.IsFalse(s.Auto);
            Assert.IsTrue(s.TookBack);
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
