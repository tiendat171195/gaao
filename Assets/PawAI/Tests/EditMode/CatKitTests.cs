using System;
using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>
    /// Soát bộ chiêu Mèo 5 hệ (Lửa, Nước, Sáng, Thép, Bóng tối) cho Săn quái + 1vs1 (cùng HuntSkills):
    /// mỗi hệ có khiên (Teen), 2 chiêu hệ khác nhau (Child / Adult), Tuyệt chiêu (Adult, cấp 2 ở Ultimate), hình riêng của Mèo cho từng chiêu;
    /// đòn tự đánh luôn cận chiến, chỉ chiêu mới đánh xa. Mèo Sáng không còn yếu hẳn ở trùm chương 1–2.
    /// </summary>
    public class CatKitTests
    {
        private static readonly BattleElement[] Elements =
            { BattleElement.Fire, BattleElement.Water, BattleElement.Light, BattleElement.Steel, BattleElement.Shadow };

        private static BattleKit Cat(BattleElement e, EvolutionStage s) => new BattleKit(e, (int)s, (int)Species.Cat, 0);

        [Test]
        public void EveryElement_HasGuard_TwoSkills_AndUltimate_WithCatNames()
        {
            foreach (BattleElement e in Elements)
            {
                HuntSkillDef s1 = HuntSkills.Special(Cat(e, EvolutionStage.Child));
                HuntSkillDef s2 = HuntSkills.Special(Cat(e, EvolutionStage.Adult));
                HuntDefenseDef g = HuntSkills.Defense(Cat(e, EvolutionStage.Teen));
                HuntSkillDef u1 = HuntSkills.Ultimate(Cat(e, EvolutionStage.Adult));
                HuntSkillDef u2 = HuntSkills.Ultimate(Cat(e, EvolutionStage.Ultimate));
                Assert.IsNotNull(s1, e + ": chiêu Child");
                Assert.IsNotNull(s2, e + ": chiêu Adult");
                Assert.IsNotNull(g, e + ": khiên Teen");
                Assert.IsNotNull(u1, e + ": Tuyệt chiêu Adult");
                Assert.IsNotNull(u2, e + ": Tuyệt chiêu Ultimate");
                Assert.IsNull(HuntSkills.Defense(Cat(e, EvolutionStage.Child)), e + ": khiên hệ mở từ Teen");
                Assert.IsNull(HuntSkills.Ultimate(Cat(e, EvolutionStage.Teen)), e + ": Tuyệt chiêu mở từ Adult");

                Assert.AreNotEqual(s1.Name, s2.Name, e + ": 2 chiêu phải khác tên");
                Assert.AreNotEqual(s1.Look, s2.Look, e + ": 2 chiêu phải khác hình");
                Assert.AreNotEqual(u1.Name, u2.Name, e + ": Tuyệt chiêu cấp 2 có tên riêng");
                FormSkillSet set = FormSkills.Of(Species.Cat, e);
                Assert.IsFalse(set.Temporary, e + ": Mèo có bộ chiêu riêng, không dùng bộ chung của hệ");
                Assert.AreEqual(set.SpecialName(0), s1.Name);
                Assert.AreEqual(set.SpecialName(2), s2.Name);
                Assert.AreEqual(set.GuardName, g.Name);
                Assert.Greater(u1.Power, s2.Power, e + ": mỗi đòn Tuyệt chiêu đau hơn chiêu thường");
                Assert.GreaterOrEqual(u2.Power * Math.Max(1, u2.Count), u1.Power * Math.Max(1, u1.Count) * 0.95f, e + ": cấp 2 không yếu hơn cấp 1");
            }
        }

        [Test]
        public void EveryCatSkill_HasItsOwnLook_AcrossAllElements()
        {
            var seen = new HashSet<MoveStyle>();
            foreach (BattleElement e in Elements)
            {
                MoveStyle a = HuntSkills.Special(Cat(e, EvolutionStage.Child)).Style;
                MoveStyle b = HuntSkills.Special(Cat(e, EvolutionStage.Adult)).Style;
                MoveStyle u = HuntSkills.Ultimate(Cat(e, EvolutionStage.Adult)).Style;
                foreach (MoveStyle s in new[] { a, b, u })
                {
                    Assert.AreNotEqual(MoveStyle.None, s, e + ": chiêu Mèo phải có hình riêng");
                    Assert.IsTrue(seen.Add(s), e + ": hình " + s + " bị trùng");
                }
                Assert.IsTrue(MoveStyles.IsUltimate(u), e + ": Tuyệt chiêu có màn mở đầu");
                Assert.IsFalse(MoveStyles.IsUltimate(a) || MoveStyles.IsUltimate(b), e.ToString());
            }
            Assert.AreEqual(15, seen.Count);
        }

        [Test]
        public void AutoAttack_IsAlwaysMelee_OnlySkillsReachFar()
        {
            var cfg = new HuntConfig();
            foreach (BattleElement e in Elements)
                foreach (EvolutionStage st in new[] { EvolutionStage.Baby, EvolutionStage.Child, EvolutionStage.Teen, EvolutionStage.Adult, EvolutionStage.Ultimate })
                {
                    BattleKit kit = Cat(st == EvolutionStage.Baby ? BattleElement.None : e, st);
                    HuntMeleeDef m = HuntSpecies.Melee(kit);
                    Assert.LessOrEqual(m.SplashRadius, 1f, e + " " + st + ": tóe nước chỉ trúng quái đứng sát");
                    Assert.LessOrEqual(m.DashRange, 4f, e + " " + st + ": chỉ lao tới để cào, không bắn");
                    if (st == EvolutionStage.Baby) continue;
                    HuntSkillDef s = HuntSkills.Special(kit);
                    float reach = Reach(s);
                    Assert.Greater(reach, cfg.BiteReach + 2f, e + " " + st + ": chiêu hệ đánh xa hơn hẳn đòn thường");
                }

            // trong trận: đứng yên mà quái ở xa thì đòn tự đánh không chạm được quái (không có đạn tự bắn)
            foreach (BattleElement e in Elements)
            {
                var plan = new HuntPlan { RefHp = 400f, RefAtk = 10f, RefDef = 10f, RefSpd = 10f, Title = "test" };
                var wave = new HuntWave();
                wave.Spawns.Add(new HuntSpawn { Kind = MonsterKind.Golem, Side = 1, Delay = 0.05f });
                plan.Waves.Add(wave);
                var sim = new HuntSimulation(plan, new HunterStats { Hp = 500f, Atk = 10f, Def = 10f, Spd = 10f }, 5, null, Cat(e, EvolutionStage.Adult));
                for (int i = 0; i < 2000 && sim.Monsters.Count == 0; i++) sim.Step();
                for (int i = 0; i < 30 * 5; i++)
                {
                    HuntMonster mo = sim.Monsters[0];
                    mo.Entered = true;
                    mo.X = 0f;
                    mo.Y = 5.2f;   // giữ quái ở xa (bé đứng gần tâm), ngoài tầm lao tới
                    mo.Cooldown = 99f;
                    sim.Step();
                    foreach (HuntEvent ev in sim.Events)
                    {
                        Assert.AreNotEqual(HuntEventKind.Bolt, ev.Kind, e + ": không còn đạn hệ tự bắn");
                        Assert.AreNotEqual(HuntEventKind.Hit, ev.Kind, e + ": đòn tự đánh không với tới quái ở xa");
                    }
                }
            }
        }

        /// <summary>Chiêu với tới bao xa (m): đạn bay / rơi xuống chỗ quái = cả bãi, vệt / lướt = dài, quạt / quanh mình = bán kính.</summary>
        private static float Reach(HuntSkillDef s)
        {
            switch (s.Form)
            {
                case HuntSkillForm.Projectile:
                case HuntSkillForm.AtTargets: return 6f;
                case HuntSkillForm.Line:
                case HuntSkillForm.Dash:
                case HuntSkillForm.Vortex: return s.Length;
                default: return s.Radius;
            }
        }

        /// <summary>Mèo Sáng từng yếu hẳn ở trùm 1-6 / 2-6 (tay khá chỉ thắng 60%, tay vụng 27–40%) — giờ tay khá thắng ≥ 75%.</summary>
        [Test]
        public void LightCat_CanBeatEarlyBosses()
        {
            var cfg = GameConfig.CreateDefault();
            var adv = new AdventureConfig();
            for (int r = 0; r < 2; r++)
            {
                EvolutionStage stage = adv.ChapterStages[r][5];
                PetStats pet = StatsRules.Compute(stage, AdultForm.None, 1f, cfg.Stats);
                PetStats m = StatsRules.Compute(stage, AdultForm.None, 1f, cfg.Stats);
                float f = adv.StageFactors[5];
                m.Hp *= f; m.Atk *= f; m.Def *= f; m.Spd *= f;
                HuntPlan plan = HuntPlan.Create(r, 6, true, m);
                int wins = 0;
                const int runs = 20;
                for (int i = 0; i < runs; i++)
                {
                    var sim = new HuntSimulation(plan, HunterStats.From(pet), (ulong)(1000 + i * 7919 + 6 * 31 + r * 101), null, Cat(BattleElement.Light, stage));
                    if (HuntPathBot.Play(sim, new HuntPathBot(0.5f, (ulong)(77 + i)), out _) == HuntOutcome.Won) wins++;
                }
                TestContext.WriteLine("Mèo Sáng trùm " + (r + 1) + "-6: thắng " + wins + "/" + runs);
                Assert.GreaterOrEqual(wins, runs * 3 / 4, "trùm " + (r + 1) + "-6");
            }
        }

        /// <summary>Hệ số 1vs1 dò trên sức chiêu hiện tại của Săn quái: đổi chiêu Sáng khi săn mà quên chia ngược / dò lại (Tools/DuelBalance -- tune) thì test này báo.</summary>
        [Test]
        public void LightPower_In1v1_IsWhatWasTuned()
        {
            var d = new DuelConfig();
            HuntSkillDef ray = HuntSkills.Special(Cat(BattleElement.Light, EvolutionStage.Child));
            Assert.AreEqual(3.84f, ray.Power * DuelConfig.At(d.SkillMul, BattleElement.Light), 0.02f);
            HuntMeleeDef claw = HuntSpecies.Melee(Cat(BattleElement.Light, EvolutionStage.Child));
            HuntMeleeDef baby = HuntSpecies.Melee(Cat(BattleElement.None, EvolutionStage.Child));
            Assert.AreEqual(baby.PowerMul * 1.2f, claw.PowerMul * DuelConfig.At(d.MeleeMul, BattleElement.Light), 0.02f);
        }
    }
}
