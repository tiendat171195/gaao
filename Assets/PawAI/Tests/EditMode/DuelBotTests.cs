using System;
using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Bot 1vs1 (BotController): né vùng chiêu, dùng khiên / chiêu theo hệ, lùi khi máu thấp, giỏi thắng dở, cân bằng hệ.</summary>
    public class DuelBotTests
    {
        private static readonly BattleElement[] Elements = { BattleElement.Fire, BattleElement.Water, BattleElement.Light, BattleElement.Steel, BattleElement.Shadow };

        private static DuelSimulation Play(BattleElement a, BattleElement b, int stage, float skillA, float skillB, ulong seed, List<DuelEvent> log = null)
        {
            DuelSimulation s = DuelSimulationTests.Sim(DuelSimulationTests.Cat(a, stage), DuelSimulationTests.Cat(b, stage), seed);
            var bots = new IDuelController[] { new BotController(skillA, seed * 3 + 1), new BotController(skillB, seed * 5 + 2) };
            while (!s.IsOver)
            {
                for (int side = 0; side < 2; side++) s.Apply(side, bots[side].Think(s, side));
                s.Step();
                log?.AddRange(s.Events);
            }
            return s;
        }

        [Test]
        public void BotVsBot_FinishesWithKo_InReasonableTime()
        {
            foreach (BattleElement e in Elements)
            {
                DuelSimulation s = Play(e, Elements[((int)e) % 5], 3, 0.5f, 0.5f, 11UL + (ulong)e);
                Assert.IsTrue(s.IsOver);
                Assert.Greater(s.Time, 8f, e + ": trận không chớp nhoáng");
                Assert.Less(s.Time, s.Config.DurationSeconds, e + ": bot đánh thật, không đứng nhìn tới hết giờ");
            }
        }

        [Test]
        public void SkilledBot_DodgesZones_MoreThanClumsyBot()
        {
            int good = 0, bad = 0;
            for (ulong seed = 1; seed <= 12; seed++)
            {
                // đối thủ Ánh Sáng Adult: cột sáng rơi xuống chỗ đứng => phải chạy ra
                good += Play(BattleElement.Light, BattleElement.Fire, 3, 0.5f, 0.95f, seed).Fighters[1].Dodges;
                bad += Play(BattleElement.Light, BattleElement.Fire, 3, 0.5f, 0.05f, seed).Fighters[1].Dodges;
            }
            Assert.Greater(good, bad);
        }

        [Test]
        public void SkilledBot_BeatsClumsyBot_MostOfTheTime()
        {
            int wins = 0, games = 0;
            foreach (BattleElement e in Elements)
                for (int i = 0; i < 8; i++)
                {
                    bool goodFirst = i % 2 == 0;
                    DuelSimulation s = Play(e, e, 3, goodFirst ? 0.9f : 0.1f, goodFirst ? 0.1f : 0.9f, 500UL + (ulong)(i * 7) + (ulong)e);
                    if (s.Outcome == (goodFirst ? BattleOutcome.Win0 : BattleOutcome.Win1)) wins++;
                    games++;
                }
            Assert.Greater(wins, games * 0.55f, wins + "/" + games);
        }

        [Test]
        public void EveryElement_UsesItsSkillGuardAndUltimate()
        {
            foreach (BattleElement e in Elements)
            {
                var log = new List<DuelEvent>();
                Play(e, Elements[((int)e) % 5], 4, 0.8f, 0.5f, 21UL + (ulong)e, log);
                Assert.IsTrue(DuelSimulationTests.Has(log, HuntEventKind.Skill, 0), e + ": dùng chiêu hệ");
                Assert.IsTrue(DuelSimulationTests.Has(log, HuntEventKind.Defend, 0), e + ": bật khiên hệ");
                Assert.IsTrue(DuelSimulationTests.Has(log, HuntEventKind.Ultimate, 0), e + ": tung Tuyệt chiêu khi đầy Nộ");
                Assert.IsTrue(DuelSimulationTests.Has(log, HuntEventKind.Pounce, 0), e + ": có vồ");
            }
        }

        [Test]
        public void LowHp_NoGuard_BacksOff()
        {
            DuelSimulation s = DuelSimulationTests.Sim(DuelSimulationTests.Cat(BattleElement.None, 1), DuelSimulationTests.Cat(BattleElement.None, 1));
            DuelSimulationTests.Put(s, -0.5f, 0f, 0.5f, 0f);
            s.Fighters[0].Body.Hp = s.Fighters[0].Body.MaxHp * 0.1f;
            var bot = new BotController(0.8f, 4UL);
            float edge0 = s.Gap;
            for (int i = 0; i < 30; i++)
            {
                s.Apply(0, bot.Think(s, 0));
                s.Fighters[1].Body.AttackCd = 999f;
                s.Fighters[1].Body.PounceCd = 999f;
                s.Step();
            }
            Assert.Greater(s.Gap, edge0 + 1f, "máu thấp, đối thủ khỏe hơn: lùi ra");
        }

        [Test]
        public void Bot_AtFullHp_ClosesDistance()
        {
            DuelSimulation s = DuelSimulationTests.Sim(DuelSimulationTests.Cat(BattleElement.Fire, 1), DuelSimulationTests.Cat(BattleElement.None, 1));
            float edge0 = s.Gap;
            var bot = new BotController(0.95f, 9UL, BotStyle.Aggressive);
            for (int i = 0; i < 45; i++)
            {
                s.Apply(0, bot.Think(s, 0));
                s.Step();
            }
            Assert.Less(s.Gap, edge0 - 1f, "Lửa hăng: lao vào");
        }

        /// <summary>Chỉ số đúng như trận thật: từ Adult mỗi dạng được cộng 1 chỉ số (Lửa ATK, Nước SPD, Sáng HP, Thép DEF, Bóng chí mạng).</summary>
        private static HunterStats RealStats(BattleElement e, int stage) =>
            HunterStats.From(StatsRules.Compute((EvolutionStage)stage, stage >= (int)EvolutionStage.Adult ? (AdultForm)(int)e : AdultForm.None, 1f, new StatsConfig()));

        /// <summary>Vòng tròn 5 hệ, mỗi cặp `games` trận cho mỗi phía sân: [a, b] = tỉ lệ a thắng b.</summary>
        private static float[,] RoundRobin(int stage, int games, Func<ulong, IDuelController> player)
        {
            var win = new float[5, 5];
            for (int a = 0; a < 5; a++)
                for (int b = 0; b < 5; b++)
                {
                    if (a == b) continue;
                    for (int i = 0; i < games; i++)
                    {
                        ulong seed = (ulong)(stage * 100000 + a * 9000 + b * 900 + i + 1);
                        var s = new DuelSimulation(RealStats(Elements[a], stage), RealStats(Elements[b], stage), DuelSimulationTests.Cat(Elements[a], stage),
                                                   DuelSimulationTests.Cat(Elements[b], stage), seed);
                        IDuelController p0 = player(seed * 3 + 1), p1 = player(seed * 5 + 2);
                        while (!s.IsOver)
                        {
                            s.Apply(0, p0.Think(s, 0));
                            s.Apply(1, p1.Think(s, 1));
                            s.Step();
                        }
                        win[a, b] += s.Outcome == BattleOutcome.Win0 ? 1f : s.Outcome == BattleOutcome.Draw ? 0.5f : 0f;
                    }
                }
            var rate = new float[5, 5];
            for (int a = 0; a < 5; a++)
                for (int b = 0; b < 5; b++)
                    if (a != b) rate[a, b] = (win[a, b] + games - win[b, a]) / (2f * games);
            return rate;
        }

        private static float Average(float[,] rate, int a)
        {
            float sum = 0f;
            for (int b = 0; b < 5; b++) sum += a == b ? 0f : rate[a, b];
            return sum / 4f;
        }

        /// <summary>
        /// Hai NGƯỜI cùng đánh rát, chỉ số thật: không hệ nào trội / đuối hẳn và khắc hệ là lợi thế thật nhưng không phải thắng chắc (22/12/2026; trước đó
        /// Nước thắng 88%, Bóng 12–15%, Bóng khắc Nước mà chỉ thắng 10%). Tools/DuelBalance đo 150 trận / cặp: mỗi hệ 43–63%, hệ khắc ~74%.
        /// </summary>
        [Test]
        public void PressingPlayers_RealStats_EveryElementHasAChance([Values(3, 4)] int stage, [Values(0.3f, 0.6f, 0.9f)] float dodge)
        {
            float[,] rate = RoundRobin(stage, 14, x => new PressingPlayer(x, dodge));
            float counters = 0f;
            for (int a = 0; a < 5; a++)
            {
                Assert.That(Average(rate, a), Is.InRange(0.32f, 0.68f), Elements[a] + " thắng " + Average(rate, a));
                for (int b = 0; b < 5; b++)
                    if (DuelElements.Beats(Elements[a]) == Elements[b])
                    {
                        counters += rate[a, b] / 5f;
                        Assert.That(rate[a, b], Is.InRange(0.4f, 0.97f), Elements[a] + " khắc " + Elements[b] + " " + rate[a, b]);
                    }
            }
            Assert.That(counters, Is.InRange(0.6f, 0.86f), "hệ khắc thắng " + counters);
        }

        /// <summary>Thói quen người mới (quên nút khiên) và bot: vẫn không hệ nào thua chắc.</summary>
        [Test]
        public void ForgettingTheShield_OrBots_NoElementIsHopeless([Values(3, 4)] int stage)
        {
            float[,] forget = RoundRobin(stage, 14, x => new PressingPlayer(x) { NoGuard = true }), bots = RoundRobin(stage, 14, x => new BotController(0.5f, x));
            for (int a = 0; a < 5; a++)
            {
                Assert.That(Average(forget, a), Is.InRange(0.3f, 0.7f), "quên khiên: " + Elements[a] + " thắng " + Average(forget, a));
                Assert.That(Average(bots, a), Is.InRange(0.22f, 0.72f), "bot: " + Elements[a] + " thắng " + Average(bots, a));
            }
        }

        /// <summary>Child / Teen: chỉ bé nhiễm bóng trong tháp có hệ (G58) — bộ đòn cấp 1 vẫn phải ngang nhau để tầng nào cũng ra tầng nấy.</summary>
        [Test]
        public void ElementKits_ChildAndTeen_StayEven([Values(1, 2)] int stage)
        {
            float[,] rate = RoundRobin(stage, 16, x => new BotController(0.5f, x));
            for (int a = 0; a < 5; a++)
            {
                Assert.That(Average(rate, a), Is.InRange(0.36f, 0.64f), "giai đoạn " + stage + ": " + Elements[a] + " thắng " + Average(rate, a));
                for (int b = 0; b < 5; b++) Assert.LessOrEqual(rate[a, b], 0.88f, "giai đoạn " + stage + ": " + Elements[a] + " thắng " + Elements[b] + " " + rate[a, b]);
            }
        }

        [Test]
        public void LocalController_BuffersPressUntilReady_ThenExpires()
        {
            DuelSimulation s = DuelSimulationTests.Sim(DuelSimulationTests.Cat(BattleElement.Fire, 1), DuelSimulationTests.Cat(BattleElement.None, 1));
            DuelSimulationTests.Put(s, -2.5f, 0f, 2.5f, 0f);
            var me = new LocalController();
            s.Fighters[0].Body.SkillCd = 0.1f;   // còn hồi 0,1 giây: bấm sớm vẫn được giữ lại
            me.Press(DuelAction.Skill, s.Time);
            bool cast = false;
            for (int i = 0; i < 10 && !cast; i++)
            {
                DuelCommand c = me.Think(s, 0);
                cast = c.Action == DuelAction.Skill;
                s.Apply(0, c);
                s.Step();
            }
            Assert.IsTrue(cast, "ra chiêu khi hết hồi");

            s.Fighters[0].Body.SkillCd = 5f;
            me.Press(DuelAction.Skill, s.Time);
            for (int i = 0; i < 20; i++)
            {
                Assert.AreEqual(DuelAction.None, me.Think(s, 0).Action);
                s.Step();
            }
            Assert.AreEqual(DuelAction.None, me.Pending, "quá bộ đệm: bỏ");

            me.SetMove(0.5f, 0f);
            DuelCommand mv = me.Think(s, 0);
            Assert.AreEqual(50, mv.MoveX);
        }
    }
}
