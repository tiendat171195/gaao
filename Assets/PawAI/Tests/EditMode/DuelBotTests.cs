using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Battle;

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

        /// <summary>
        /// Vòng tròn 5 hệ (bot ngang tay, ngang chỉ số) ở mọi giai đoạn có hệ: không hệ nào trội / đuối hẳn, và khắc hệ là lợi thế chứ
        /// không phải thắng chắc (cân lại 15/12/2026; Tools/DuelBalance đo 200 trận / cặp ra 45–55% mỗi hệ, cặp khắc ~62–77%).
        /// </summary>
        [Test]
        public void ElementRoundRobin_EveryStage_Balanced_CountersNotDecisive()
        {
            const int games = 16;
            for (int stage = 1; stage <= 4; stage++)
            {
                var wins = new Dictionary<BattleElement, float>();
                var games0 = new Dictionary<BattleElement, int>();
                var pair = new Dictionary<(BattleElement, BattleElement), float>();
                ulong seed = 900UL + 1000UL * (ulong)stage;
                foreach (BattleElement a in Elements)
                    foreach (BattleElement b in Elements)
                    {
                        if (a == b) continue;
                        for (int i = 0; i < games; i++)
                        {
                            DuelSimulation s = Play(a, b, stage, 0.5f, 0.5f, seed++);
                            float wa = s.Outcome == BattleOutcome.Win0 ? 1f : s.Outcome == BattleOutcome.Draw ? 0.5f : 0f;
                            wins[a] = (wins.TryGetValue(a, out float x) ? x : 0f) + wa;
                            wins[b] = (wins.TryGetValue(b, out float y) ? y : 0f) + 1f - wa;
                            games0[a] = (games0.TryGetValue(a, out int ga) ? ga : 0) + 1;
                            games0[b] = (games0.TryGetValue(b, out int gb) ? gb : 0) + 1;
                            pair[(a, b)] = (pair.TryGetValue((a, b), out float p) ? p : 0f) + wa;
                        }
                    }
                foreach (BattleElement e in Elements)
                {
                    float rate = wins[e] / games0[e];
                    Assert.That(rate, Is.InRange(0.38f, 0.62f), "giai đoạn " + stage + ": " + e + " thắng " + rate);
                }
                foreach (BattleElement a in Elements)
                    foreach (BattleElement b in Elements)
                    {
                        if (a == b) continue;
                        float ab = (pair[(a, b)] + games - pair[(b, a)]) / (2f * games);   // a đánh b, tính cả 2 phía sân
                        Assert.LessOrEqual(ab, 0.85f, "giai đoạn " + stage + ": " + a + " thắng " + b + " " + ab);
                    }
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
