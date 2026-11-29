using System;
using System.Collections.Generic;
using NUnit.Framework;
using PawFit.Battle;
using PawFit.Core;
using PawFit.Pet;

namespace PawFit.Tests
{
    /// <summary>Bé học cách bạn đánh + bé tự đánh (Phase 14.2).</summary>
    public class CombatLearningTests
    {
        private GardenFixture _f;

        [SetUp]
        public void SetUp() => _f = new GardenFixture();

        private BattleSession NewFight(ulong seed, BattleMode mode = BattleMode.BotFight) =>
            new BattleSession(mode, BotLevel.Normal, _f.Pets, _f.Evo, seed);

        /// <summary>Chạy hết 1 trận. `player` = người chơi giả điều khiển bé (null = không ai vuốt, hoặc bé tự đánh).</summary>
        private static List<BattleEvent> Run(BattleSession s, BattleBot player)
        {
            var events = new List<BattleEvent>();
            float dt = s.Sim.Config.TickSeconds;
            for (int i = 0; i < 20000 && !s.IsOver; i++)
            {
                if (player != null && !s.AutoOn)
                {
                    SwipeResult? sw = player.Think(s.Sim);
                    if (sw.HasValue) s.PlayerSwipe(sw.Value, events);
                }
                s.Advance(dt, events);
            }
            return events;
        }

        /// <summary>Dạy bé `fights` trận bằng người chơi giả có lối đánh `style`.</summary>
        private CombatMemory Teach(BotStyle style, int fights, ulong seed = 100)
        {
            var memory = new CombatMemory();
            BrainRules.Fix(new BrainData { Combat = memory });
            for (int i = 0; i < fights; i++)
            {
                BattleSession s = NewFight(seed + (ulong)i);
                s.AttachBrain(memory, null, null, "Hình nộm", 0, "2026-11-26");
                Run(s, new BattleBot(0, BotLevel.Normal, seed * 3 + (ulong)i, BotConfig.Persona(0.7f, style)));
            }
            return memory;
        }

        [Test]
        public void Recorder_LearnsHowYouFight()
        {
            CombatMemory careful = Teach(BotStyle.Defensive, 4);
            CombatMemory rush = Teach(BotStyle.Aggressive, 4);
            float g1 = BrainRules.Share(careful, CombatSituation.FoeWindup, CombatAction.Guard, 0f, 0f);
            float g2 = BrainRules.Share(rush, CombatSituation.FoeWindup, CombatAction.Guard, 0f, 0f);
            Assert.Greater(g1, g2 + 0.08f, "bạn hay đỡ thì bé ghi là bạn hay đỡ (" + g1 + " / " + g2 + ")");
            Assert.Less(rush.Gap, careful.Gap, "bạn đánh dồn: nhịp ngắn hơn");
            Assert.Greater(careful.Samples, 50);
            Assert.AreEqual(4, careful.Fights);
            Assert.AreEqual(4, careful.Recent.Count);
            Assert.IsFalse(careful.Recent[0].Auto);
            StringAssert.Contains("đỡ", BrainRules.StyleLine(careful));
        }

        [Test]
        public void AutoPilot_FightsLikeTeacher()
        {
            CombatMemory careful = Teach(BotStyle.Defensive, 5);
            CombatMemory rush = Teach(BotStyle.Aggressive, 5);
            int GuardsPerFight(CombatMemory m)
            {
                int guards = 0;
                for (int i = 0; i < 4; i++)
                {
                    BattleSession s = NewFight(900 + (ulong)i);
                    s.AttachBrain(m, new BattlePlan(), null, "Hình nộm", 0, "2026-11-27");
                    s.AutoOn = true;
                    Assert.IsTrue(s.AutoOn);
                    foreach (BattleEvent e in Run(s, null))
                        if ((e.Kind == BattleEventKind.Guard && e.Side == 0) || (e.Kind == BattleEventKind.Countered && e.Side == 0)) guards++;
                    Assert.IsTrue(s.Log.Auto, "trận bé tự đánh");
                }
                return guards;
            }
            Assert.Greater(GuardsPerFight(careful), GuardsPerFight(rush), "bé học bạn hay đỡ thì tự đánh cũng hay đỡ");
            Assert.AreEqual(4, careful.AutoFights);
        }

        [Test]
        public void AutoPilot_Deterministic_RespectsLockedMoves()
        {
            CombatMemory m = Teach(BotStyle.Technical, 2);
            string Play(out List<BattleEvent> events)
            {
                var copy = new CombatMemory { Counts = new List<float>(m.Counts), Gap = m.Gap, React = m.React, Quality = m.Quality, Fights = m.Fights };
                BattleSession s = NewFight(4242);
                s.AttachBrain(copy, new BattlePlan { Aggression = 0.8f }, new List<float> { 0.5f, 0.5f, 0.5f, 0.5f, 0.8f, 0.5f, 0.2f }, "Hình nộm", 0, "d");
                s.AutoOn = true;
                events = Run(s, null);
                return s.Result.Outcome + " " + s.Sim.Fighters[0].Hp.ToString("0.000") + " " + s.Sim.Fighters[1].Hp.ToString("0.000");
            }
            string a = Play(out List<BattleEvent> ea), b = Play(out _);
            Assert.AreEqual(a, b, "cùng seed + cùng trí nhớ: trận y hệt");
            bool special = _f.Evo.Stage >= EvolutionStage.Child;   // bé mới nở: chưa có chiêu riêng
            foreach (BattleEvent e in ea)
                if (e.Kind == BattleEventKind.AttackStarted && e.Side == 0 && !special)
                    Assert.That(e.Move == MoveKind.Quick || e.Move == MoveKind.Heavy, "chiêu chưa mở thì bé không dùng: " + e.Move);
        }

        [Test]
        public void Auto_OnlyWhereFair_YouCanTakeOver()
        {
            var memory = new CombatMemory();
            BrainRules.Fix(new BrainData { Combat = memory });
            BattleSession training = NewFight(1, BattleMode.Training);
            training.AttachBrain(memory, null, null, "Hình nộm", 0, "d");
            training.AutoOn = true;
            Assert.IsFalse(training.AutoAllowed);
            Assert.IsFalse(training.AutoOn, "Huấn luyện: bạn phải tự vuốt để học chiêu");
            var ghost = new RankedOpponent { Name = "Ma", Stats = new FighterStats(100, 10, 10, 10, 0.05f), Bot = BotConfig.Persona(0.5f, BotStyle.Balanced) };
            var ranked = new BattleSession(_f.Pets, _f.Evo, ghost, 7);
            ranked.AttachBrain(memory, null, null, "Ma", 0, "d");
            ranked.AutoOn = true;
            Assert.IsFalse(ranked.AutoOn, "PvP: không cho bé tự đánh");
            BattleSession fight = NewFight(3);
            fight.AttachBrain(memory, null, null, "Hình nộm", 0, "d");
            fight.AutoOn = true;
            Assert.IsTrue(fight.AutoOn);
            for (int i = 0; i < 30; i++) fight.Advance(fight.Sim.Config.TickSeconds);
            fight.PlayerSwipe(new SwipeResult { Kind = SwipeKind.Horizontal, Quality = 1f, Direction = 1 });
            Assert.IsFalse(fight.AutoOn, "bạn vuốt: bạn giành lại quyền điều khiển");
            Run(fight, null);
            Assert.IsNotNull(fight.Log);
            Assert.IsFalse(fight.Log.Auto, "bé tự đánh chưa tới nửa trận");
            Assert.AreEqual(1, memory.Fights);
        }

        [Test]
        public void AutoPilot_WinsSometimes_NotUnbeatable()
        {
            CombatMemory m = Teach(BotStyle.Balanced, 3);
            int wins = 0;
            for (int i = 0; i < 12; i++)
            {
                BattleSession s = NewFight(5000 + (ulong)i);
                s.AttachBrain(m, BrainRules.LocalPlan(_f.Pets.Brain, new MindFoe { Level = 1 }), _f.Pets.Brain.Traits, "Hình nộm", 0, "d");
                s.AutoOn = true;
                Run(s, null);
                if (s.Result.PlayerWon) wins++;
            }
            Assert.That(wins, Is.InRange(2, 11), "bé tự đánh có thắng có thua (thắng " + wins + "/12)");
        }

        [Test]
        public void AutoWin_HalfCoins()
        {
            var wallet = new TestWallet();
            int Coins(bool auto)
            {
                for (ulong seed = 1; seed < 200; seed++)
                {
                    var memory = new CombatMemory();
                    BrainRules.Fix(new BrainData { Combat = memory });
                    var s = new BattleSession(BattleMode.BotFight, BotLevel.Easy, _f.Pets, _f.Evo, seed, null, null, null, wallet);
                    s.AttachBrain(memory, new BattlePlan(), null, "Hình nộm", 0, "d");
                    s.AutoOn = auto;
                    Run(s, auto ? null : new BattleBot(0, BotLevel.Hard, seed, BotConfig.Persona(0.9f, BotStyle.Balanced)));
                    if (s.Result.PlayerWon) return s.Result.Coins;
                }
                return -1;
            }
            int manual = Coins(false), auto = Coins(true);
            Assert.Greater(manual, 0);
            Assert.AreEqual((int)Math.Ceiling(manual * 0.5), auto, "bé tự đánh thắng: nửa Coin");
        }
    }
}
