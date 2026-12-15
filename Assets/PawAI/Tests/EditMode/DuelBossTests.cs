using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Battle;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Leo tháp (G53): boss bé nhiễm bóng — gầm sang giai đoạn 2 (miễn thương, đánh mạnh hơn), nổi giận, Chúa Tể Bóng Đêm đổi hệ.</summary>
    public class DuelBossTests
    {
        private static readonly BattleKit Hero = new BattleKit(BattleElement.Fire, (int)EvolutionStage.Adult, (int)Species.Cat, 0);
        private static readonly BattleKit Villain = new BattleKit(BattleElement.Shadow, (int)EvolutionStage.Adult, (int)Species.Cat, 0);

        private static HunterStats Stats(float hp, float atk) => new HunterStats { Hp = hp, Atk = atk, Def = 10f, Spd = 20f, Crit = 5f };

        private static DuelSimulation Boss(DuelBossKind kind, ulong seed = 3)
        {
            var sim = new DuelSimulation(Stats(200, 20), Stats(200, 20), Hero, Villain, seed);
            sim.SetBoss(1, kind);
            return sim;
        }

        /// <summary>Đặt máu boss rồi chạy 1 bước (không ai ra lệnh); trả sự kiện của bước đó.</summary>
        private static List<DuelEvent> SetHp(DuelSimulation sim, float hp01)
        {
            Hunter b = sim.Fighters[1].Body;
            b.Hp = b.MaxHp * hp01;
            sim.Apply(0, default);
            sim.Apply(1, default);
            sim.Step();
            return new List<DuelEvent>(sim.Events);
        }

        private static bool Has(List<DuelEvent> ev, HuntEventKind k, int side) => ev.Exists(e => e.Kind == k && e.Side == side);

        [Test]
        public void NotABoss_NoPhases()
        {
            var sim = new DuelSimulation(Stats(200, 20), Stats(200, 20), Hero, Villain, 3);
            List<DuelEvent> ev = SetHp(sim, 0.2f);
            Assert.IsFalse(Has(ev, HuntEventKind.BossPhase, 1));
            Assert.IsFalse(sim.Fighters[1].Enraged);
        }

        [Test]
        public void PhaseTwo_Roars_Invulnerable_HitsHarder()
        {
            DuelSimulation sim = Boss(DuelBossKind.Villain);
            DuelFighter b = sim.Fighters[1];
            float atk = b.Body.Atk;
            Assert.IsFalse(Has(SetHp(sim, 0.7f), HuntEventKind.BossPhase, 1), "trên 66 % chưa sang giai đoạn 2");
            List<DuelEvent> ev = SetHp(sim, 0.6f);
            Assert.IsTrue(Has(ev, HuntEventKind.BossPhase, 1));
            Assert.AreEqual(1, b.BossPhase);
            Assert.Greater(b.Body.Atk, atk, "giai đoạn 2 đánh mạnh hơn");
            Assert.Greater(b.RoarLeft, 0f);
            Assert.IsTrue(b.Body.Invulnerable, "đang gầm thì không ăn đòn");
            Assert.IsFalse(sim.SkillReady(1), "đang gầm thì không ra chiêu");
            float x = b.X, y = b.Y;
            for (int i = 0; i < 10; i++) SetHp(sim, 0.6f);
            Assert.AreEqual(x, b.X, 1e-4f, "đang gầm thì đứng yên");
            Assert.AreEqual(y, b.Y, 1e-4f);
            for (int i = 0; i < 60; i++) SetHp(sim, 0.6f);
            Assert.LessOrEqual(b.RoarLeft, 0f, "gầm xong thì đánh tiếp");
            Assert.IsFalse(Has(SetHp(sim, 0.6f), HuntEventKind.BossPhase, 1), "giai đoạn 2 chỉ 1 lần");
        }

        [Test]
        public void Enrage_BelowAThird_FasterCooldowns()
        {
            DuelSimulation sim = Boss(DuelBossKind.Villain);
            DuelFighter b = sim.Fighters[1];
            SetHp(sim, 0.6f);
            for (int i = 0; i < 60; i++) SetHp(sim, 0.6f);
            Assert.IsFalse(b.Enraged);
            List<DuelEvent> ev = SetHp(sim, 0.3f);
            Assert.IsTrue(Has(ev, HuntEventKind.Enrage, 1));
            Assert.IsTrue(b.Enraged);
            Assert.AreEqual(2, b.BossPhase);

            // chiêu hồi nhanh hơn khi nổi giận
            b.Body.SkillCd = 0f;
            Assert.IsTrue(sim.Apply(1, DuelCommand.Move(0f, 0f, DuelAction.Skill)));
            Assert.AreEqual(b.SkillDef.Cooldown * sim.Config.BossEnrageCooldown, b.Body.SkillCd, 1e-3f);
        }

        [Test]
        public void Shifter_ChangesElement_EachFifthOfHp()
        {
            DuelSimulation sim = Boss(DuelBossKind.Shifter);
            DuelFighter b = sim.Fighters[1];
            Assert.AreEqual(BattleElement.Shadow, b.Kit.Element);
            var seen = new List<BattleElement>();
            foreach (float hp in new[] { 0.9f, 0.79f, 0.59f, 0.39f, 0.19f, 0.05f })
            {
                foreach (DuelEvent e in SetHp(sim, hp))
                    if (e.Kind == HuntEventKind.Shift && e.Side == 1) seen.Add((BattleElement)e.Value);
                while (b.RoarLeft > 0f) SetHp(sim, hp);
            }
            CollectionAssert.AreEqual(new[] { BattleElement.Fire, BattleElement.Water, BattleElement.Light, BattleElement.Steel }, seen);
            Assert.AreEqual(BattleElement.Steel, b.Kit.Element);
            Assert.AreEqual(BattleElement.Steel, b.SkillDef.Element, "bộ chiêu đổi theo hệ mới");
            Assert.AreEqual(HuntSkills.Defense(Villain.WithElement(BattleElement.Steel)).Name, b.DefenseDef.Name, "khiên cũng đổi theo hệ");
        }

        [Test]
        public void BossFight_SameSeed_SameResult()
        {
            string Run()
            {
                DuelSimulation sim = Boss(DuelBossKind.Shifter, 11);
                var a = new BotController(0.6f, 1);
                var c = new BotController(0.6f, 2);
                for (int i = 0; i < 30 * 90 && !sim.IsOver; i++)
                {
                    sim.Apply(0, a.Think(sim, 0));
                    sim.Apply(1, c.Think(sim, 1));
                    sim.Step();
                }
                return $"{sim.Outcome} {sim.Fighters[0].Body.Hp:R} {sim.Fighters[1].Body.Hp:R} {sim.Fighters[1].Kit.Element}";
            }
            Assert.AreEqual(Run(), Run());
        }
    }
}
