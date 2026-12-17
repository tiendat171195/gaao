using System;
using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Battle;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>G60 "đánh theo tay": lướt né, né chuẩn (Witch Time), đỡ đòn lúc lóe vàng, hạng nét vẽ ấn, vẽ ở đâu nhắm quái đó.</summary>
    public class HandPlayTests
    {
        private static readonly HunterStats Pet = new HunterStats { Hp = 100f, Atk = 10f, Def = 10f, Spd = 10f, Crit = 0f };
        private static readonly BattleKit CatBaby = new BattleKit(BattleElement.None, 0, (int)Species.Cat, 0);

        private static HuntPlan Plan(float refHp, params MonsterKind[] kinds)
        {
            var p = new HuntPlan { RefHp = refHp, RefAtk = 10f, RefDef = 10f, RefSpd = 10f, Title = "test" };
            var w = new HuntWave();
            foreach (MonsterKind k in kinds) w.Spawns.Add(new HuntSpawn { Kind = k, Side = 1, Delay = 0.05f });
            p.Waves.Add(w);
            return p;
        }

        private static List<HuntEvent> Run(HuntSimulation s, Func<HuntSimulation, bool> until, int maxSteps = 6000)
        {
            var all = new List<HuntEvent>();
            for (int i = 0; i < maxSteps && s.Outcome == HuntOutcome.None; i++)
            {
                s.Step();
                all.AddRange(s.Events);
                if (until(s)) break;
            }
            return all;
        }

        private static HuntMonster Near(HuntSimulation s)
        {
            Run(s, z => z.Monsters.Count >= 1);
            HuntMonster m = s.Monsters[0];
            m.Entered = true;
            m.X = s.Hunter.X + 1.2f;
            m.Y = s.Hunter.Y;
            m.Cooldown = 0f;
            m.Elite = true;   // bé tự cào không cắt được đòn đang lấy đà (để thấy rõ lóe vàng)
            return m;
        }

        private static float WindupLeft(HuntSimulation s) => s.Monsters.Count > 0 ? HandPlay.WindupLeftSeconds(s.Monsters[0]) : -1f;

        [Test]
        public void Roll_HasTwoCharges_IsInvulnerable_AndRecharges()
        {
            var sim = new HuntSimulation(Plan(400f, MonsterKind.Slime), Pet, 3, null, CatBaby);
            Assert.AreEqual(2, sim.RollsLeft);
            float x0 = sim.Hunter.X;
            Assert.IsTrue(sim.Roll(1f, 0f));
            Assert.IsTrue(sim.Hunter.Invulnerable, "lúc lướt không bị trúng đòn");
            Assert.IsFalse(sim.Roll(1f, 0f), "đang lướt thì không lướt chồng");
            Run(sim, z => !z.Hunter.Rolling, 200);
            Assert.Greater(sim.Hunter.X, x0 + 1.5f, "lướt đi xa");
            Assert.IsTrue(sim.Roll(-1f, 0f));
            Run(sim, z => !z.Hunter.Rolling, 200);
            Assert.AreEqual(0, sim.RollsLeft);
            Assert.IsFalse(sim.Roll(1f, 0f), "hết lượt lướt");
            Run(sim, z => z.RollsLeft == 2, 2000);
            Assert.AreEqual(2, sim.RollsLeft, "hồi lại đủ lượt");
        }

        [Test]
        public void Tap_WhileGoldFlash_Parries_StunsAndArmsStrongCounter()
        {
            var sim = new HuntSimulation(Plan(4000f, MonsterKind.Golem), Pet, 5, null, CatBaby);
            HuntMonster m = Near(sim);
            Run(sim, z => z.Parryable(m), 3000);
            Assert.IsTrue(sim.Parryable(m), "quái lấy đà tới lúc lóe vàng");
            float hp = sim.Hunter.Hp;
            Assert.IsTrue(sim.Tap(), "chạm lúc lóe vàng = đỡ");
            Assert.AreEqual(1, sim.Parries);
            Assert.AreNotEqual(MonsterPhase.Windup, m.Phase, "đòn bị hủy");
            Assert.IsTrue(sim.Hunter.CounterReady);
            Assert.AreEqual(sim.Config.ParryCounter, HandPlay.CounterMul(sim.Hunter, sim.Config), 1e-4f);
            Run(sim, z => false, 20);
            Assert.AreEqual(hp, sim.Hunter.Hp, 1e-3f, "đỡ rồi thì không mất máu");
        }

        [Test]
        public void Tap_TooEarly_LocksParryBriefly()
        {
            var sim = new HuntSimulation(Plan(4000f, MonsterKind.Golem), Pet, 5, null, CatBaby);
            HuntMonster m = Near(sim);
            Run(sim, z => WindupLeft(z) > z.Config.ParryWindow + 0.15f, 3000);
            Assert.Greater(WindupLeft(sim), sim.Config.ParryWindow, "còn sớm, chưa lóe vàng");
            sim.Tap();
            Assert.AreEqual(0, sim.Parries);
            Assert.Greater(sim.Hunter.ParryLock, 0f, "chạm sớm = khóa đỡ (không spam)");
        }

        [Test]
        public void Roll_RightBeforeHit_IsPerfect_SlowsMonsters()
        {
            var sim = new HuntSimulation(Plan(4000f, MonsterKind.Golem), Pet, 5, null, CatBaby);
            HuntMonster m = Near(sim);
            Run(sim, z => { float l = WindupLeft(z); return l >= 0f && l <= 0.08f; }, 3000);
            Assert.IsTrue(sim.Roll(0f, 1f), "lướt ngang ngay trước khi đòn ra");
            Run(sim, z => z.PerfectDodges > 0 || !z.Hunter.Rolling, 200);
            Assert.AreEqual(1, sim.PerfectDodges, "né chuẩn");
            Assert.Greater(sim.WitchLeft, 0f, "quái chậm lại (Witch Time)");
            Assert.AreEqual(sim.Config.PerfectCounter, HandPlay.CounterMul(sim.Hunter, sim.Config), 1e-4f);
        }

        [Test]
        public void RuneGrade_ScalesSkillPower()
        {
            HuntConfig c = new HuntConfig();
            Assert.AreEqual(2, HandPlay.RuneGrade(0.95f, c));
            Assert.AreEqual(1, HandPlay.RuneGrade(0.85f, c));
            Assert.AreEqual(0, HandPlay.RuneGrade(0.75f, c));
            Assert.Greater(HandPlay.RunePower(2, c), 1f);
            Assert.AreEqual(1f, HandPlay.RunePower(1, c), 1e-5f);
            Assert.Less(HandPlay.RunePower(0, c), 1f);
            for (int g = 0; g <= 2; g++) Assert.AreEqual(g, HandPlay.GradeOf(HandPlay.GradeByte(g)));
        }

        [Test]
        public void DuelCommand_PacksDodgeDirectionAndRuneGrade()
        {
            DuelCommand r = DuelCommand.Roll(-0.6f, 0.8f);
            DuelCommand r2 = DuelCommand.Unpack(r.Pack());
            Assert.AreEqual(DuelAction.Dodge, r2.Action);
            Assert.AreEqual(-0.6f, r2.X, 0.011f);
            Assert.AreEqual(0.8f, r2.Y, 0.011f);
            Assert.AreEqual(-1, r2.RuneGrade, "lướt không có hạng nét vẽ");

            for (int g = 0; g <= 2; g++)
            {
                DuelCommand d = DuelCommand.Unpack(DuelCommand.Drawn(DuelAction.Ultimate, g, 0.3f, 0f).Pack());
                Assert.AreEqual(DuelAction.Ultimate, d.Action);
                Assert.AreEqual(g, d.RuneGrade);
            }
            Assert.AreEqual(-1, DuelCommand.Unpack(DuelCommand.Do(DuelAction.Skill).Pack()).RuneGrade, "bot / nút = không vẽ");
        }
    }
}
