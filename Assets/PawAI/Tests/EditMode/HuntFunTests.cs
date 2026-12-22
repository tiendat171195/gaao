using System;
using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>
    /// Săn quái thú vị hơn (Phase 24): đòn riêng theo loài (cận chiến + nút Vồ), khắc hệ, chuỗi đòn, né đẹp → phản đòn,
    /// quái hở, thế đứng + phá thế, trùm 2 giai đoạn + đòn đặc biệt, 5 kiểu mục tiêu màn, quái đầu đàn.
    /// </summary>
    public class HuntFunTests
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

        private static HuntMonster PlaceFirst(HuntSimulation s, float x, float y, float cooldown = 99f)
        {
            Run(s, z => z.Monsters.Count >= 1);
            HuntMonster m = s.Monsters[0];
            m.Entered = true;
            m.X = x;
            m.Y = y;
            m.Cooldown = cooldown;
            return m;
        }

        private static HuntEvent? FirstHit(List<HuntEvent> ev, Predicate<HuntEvent> extra = null)
        {
            foreach (HuntEvent e in ev)
                if (e.Kind == HuntEventKind.Hit && (extra == null || extra(e))) return e;
            return null;
        }

        [Test]
        public void Species_GivesOwnMeleeAndPounce()
        {
            HuntMeleeDef catMelee = HuntSpecies.Melee(CatBaby);
            HuntPounceDef catPounce = HuntSpecies.Pounce(CatBaby);
            Assert.AreEqual("Cào", catMelee.Name);
            Assert.AreEqual(HuntLook.Swipe, catMelee.Look);
            Assert.AreEqual("Vồ", catPounce.Name);
            Assert.AreEqual(HuntLook.PounceSlam, catPounce.Look);

            var dog = new BattleKit(BattleElement.None, 0, (int)Species.Dog, 0);
            Assert.AreEqual("Húc vai", HuntSpecies.Pounce(dog).Name, "mỗi loài 1 đòn nặng riêng, lấy tên từ SpeciesDef");
            Assert.AreNotEqual(catPounce.Look, HuntSpecies.Pounce(dog).Look, "khác loài khác hình đòn");

            var none = new BattleKit(BattleElement.None, 0);
            Assert.AreEqual("Cắn", HuntSpecies.Melee(none).Name, "chưa rõ loài: cắn thường");
            Assert.AreEqual("Vồ", HuntSpecies.Pounce(none).Name);
            foreach (Species sp in Enum.GetValues(typeof(Species)))
            {
                var kit = new BattleKit(BattleElement.Fire, 2, (int)sp, 0);
                Assert.Greater(HuntSpecies.Pounce(kit).Power, 1f, sp + ": vồ mạnh hơn 1 nhát thường");
                Assert.IsFalse(string.IsNullOrEmpty(HuntSpecies.Melee(kit).Name), sp + ": có tên đòn cận chiến");
            }
        }

        [Test]
        public void Element_WeakAndResist_ChangeDamage()
        {
            var cfg = new HuntConfig();
            MonsterDef slime = MonsterBook.Get(MonsterKind.Slime);
            Assert.AreEqual(1, HuntElements.Match(BattleElement.Fire, slime));
            Assert.AreEqual(-1, HuntElements.Match(BattleElement.Water, slime));
            Assert.AreEqual(0, HuntElements.Match(BattleElement.None, slime));
            Assert.AreEqual(cfg.WeakMultiplier, HuntElements.Factor(BattleElement.Fire, slime, cfg));
            Assert.AreEqual(cfg.ResistMultiplier, HuntElements.Factor(BattleElement.Water, slime, cfg));
            foreach (MonsterKind k in Enum.GetValues(typeof(MonsterKind)))
            {
                MonsterDef d = MonsterBook.Get(k);
                Assert.AreNotEqual(BattleElement.None, d.Weak, k + ": quái nào cũng có hệ khắc");
                Assert.AreNotEqual(d.Weak, d.Resist, k.ToString());
            }
        }

        [Test]
        public void ElementClaw_OnWeakMonster_TaggedWeak()
        {
            var fire = new HuntSimulation(Plan(400f, MonsterKind.Slime), Pet, 3, null, new BattleKit(BattleElement.Fire, 1, (int)Species.Cat, 0));
            PlaceFirst(fire, 2.5f, 0f);
            HuntEvent? hit = FirstHit(Run(fire, z => false, 300), e => e.Value == (int)fire.Melee.Look);
            Assert.IsTrue(hit.HasValue, "Child tự lao tới cào");
            Assert.IsTrue((hit.Value.Tag & HuntHitTag.Weak) != 0, "cào Lửa vào Chất Nhờn: Khắc hệ");

            var water = new HuntSimulation(Plan(400f, MonsterKind.Slime), Pet, 3, null, new BattleKit(BattleElement.Water, 1, (int)Species.Cat, 0));
            PlaceFirst(water, 2.5f, 0f);
            HuntEvent? w = FirstHit(Run(water, z => false, 300), e => e.Value == (int)water.Melee.Look);
            Assert.IsTrue(w.HasValue);
            Assert.IsTrue((w.Value.Tag & HuntHitTag.Resist) != 0, "cào Nước vào Chất Nhờn: bị kháng");
        }

        [Test]
        public void Melee_UsesSpeciesLook_AndBuildsCombo()
        {
            var sim = new HuntSimulation(Plan(2000f, MonsterKind.Golem), Pet, 5, null, CatBaby);
            PlaceFirst(sim, 0.9f, 0f);
            List<HuntEvent> ev = Run(sim, z => z.Hunter.Combo >= 6);
            Assert.GreaterOrEqual(sim.Hunter.Combo, 6, "đánh liên tục: chuỗi đòn tăng");
            Assert.IsTrue(FirstHit(ev, e => e.Value == (int)HuntLook.Swipe).HasValue, "mèo cào chứ không cắn");
            // lâu không trúng: chuỗi tự hết
            sim.Monsters[0].X = 5f;
            sim.Monsters[0].Y = 0f;
            sim.Hunter.AttackCd = 99f;
            Run(sim, z => false, (int)(sim.Config.ComboWindow / sim.Config.TickSeconds) + 5);
            Assert.AreEqual(0, sim.Hunter.Combo);
            Assert.GreaterOrEqual(sim.Hunter.MaxCombo, 6, "chuỗi dài nhất vẫn giữ để tính thưởng");
        }

        [Test]
        public void GettingHit_BreaksCombo()
        {
            var sim = new HuntSimulation(Plan(3000f, MonsterKind.KingSlime), Pet, 9, null, CatBaby);
            HuntMonster boss = PlaceFirst(sim, 1.2f, 0f, 0.3f);
            bool sawCombo = false, broke = false;
            for (int i = 0; i < 9000 && sim.Outcome == HuntOutcome.None && !broke; i++)
            {
                int before = sim.Hunter.Combo;
                sim.Step();
                if (before >= 2) sawCombo = true;
                foreach (HuntEvent e in sim.Events)
                    if (e.Kind == HuntEventKind.PetHurt && sawCombo)
                    {
                        Assert.AreEqual(0, sim.Hunter.Combo, "trúng đòn: mất chuỗi");
                        broke = true;
                    }
                sim.Hunter.Hp = sim.Hunter.MaxHp;   // đứng chịu đòn mãi không chết
                if (boss.Phase == MonsterPhase.Stunned) boss.StunLeft = 0f;
            }
            Assert.IsTrue(broke, "trùm phải đánh trúng được bé đứng yên");
        }

        [Test]
        public void CounterAfterPerfectDodge_IsCritWithBonus()
        {
            var sim = new HuntSimulation(Plan(2000f, MonsterKind.Golem), Pet, 5, null, CatBaby);
            PlaceFirst(sim, 0.9f, 0f);
            sim.Hunter.CounterLeft = sim.Config.CounterWindow;   // như vừa né đẹp
            Assert.IsTrue(sim.Hunter.CounterReady);
            HuntEvent? hit = FirstHit(Run(sim, z => z.Counters > 0, 200));
            Assert.IsTrue(hit.HasValue);
            Assert.IsTrue((hit.Value.Tag & HuntHitTag.Counter) != 0, "đòn kế sau né đẹp là phản đòn");
            Assert.IsTrue(hit.Value.Crit, "phản đòn luôn chí mạng");
            Assert.AreEqual(1, sim.Counters);
            Assert.IsFalse(sim.Hunter.CounterReady, "chỉ 1 đòn phản");
        }

        [Test]
        public void Pounce_FliesInvulnerable_HitsOpenMonsterHarder()
        {
            var sim = new HuntSimulation(Plan(2000f, MonsterKind.Golem), Pet, 5, null, CatBaby);
            HuntMonster m = PlaceFirst(sim, 2.6f, 0f);
            sim.Hunter.AttackCd = 99f;
            Assert.IsTrue(sim.PounceReady, "Baby cũng có nút Vồ");
            Assert.IsTrue(sim.Pounce());
            Assert.AreEqual(HunterAction.Pounce, sim.Hunter.Action);
            Assert.IsTrue(sim.Hunter.Invulnerable, "đang bay vồ: không bị trúng đòn");
            List<HuntEvent> ev = Run(sim, z => z.Hunter.Action != HunterAction.Pounce, 120);
            HuntEvent? normal = FirstHit(ev, e => e.Value == (int)HuntLook.PounceSlam);
            Assert.IsTrue(normal.HasValue, "vồ trúng");
            Assert.IsFalse(sim.PounceReady, "vồ xong phải chờ hồi");

            var sim2 = new HuntSimulation(Plan(2000f, MonsterKind.Golem), Pet, 5, null, CatBaby);
            HuntMonster m2 = PlaceFirst(sim2, 2.6f, 0f);
            sim2.Hunter.AttackCd = 99f;
            m2.Phase = MonsterPhase.Stunned;
            m2.StunLeft = 3f;
            Assert.IsTrue(sim2.IsOpen(m2), "quái choáng = đang hở");
            sim2.Pounce();
            HuntEvent? open = FirstHit(Run(sim2, z => z.Hunter.Action != HunterAction.Pounce, 120), e => e.Value == (int)HuntLook.PounceSlam);
            Assert.IsTrue(open.HasValue);
            Assert.IsTrue((open.Value.Tag & HuntHitTag.Open) != 0);
            if (!normal.Value.Crit && !open.Value.Crit) Assert.Greater(open.Value.Amount, normal.Value.Amount * 1.4f, "vồ quái hở đau hơn hẳn");
            Assert.Less(m2.Hp, m.Hp);
        }

        [Test]
        public void BossPoise_Full_Staggers_AndOpens()
        {
            var sim = new HuntSimulation(Plan(3000f, MonsterKind.StoneGolem), Pet, 5, null, CatBaby);
            HuntMonster boss = PlaceFirst(sim, 1.4f, 0f);
            Assert.IsTrue(boss.HasPoise);
            boss.Poise = sim.Config.PoiseMax - 0.5f;
            List<HuntEvent> ev = Run(sim, z => boss.StaggerLeft > 0f, 300);
            Assert.IsTrue(ev.Exists(e => e.Kind == HuntEventKind.Staggered), "đầy thế đứng: trùm bị phá thế");
            Assert.AreEqual(MonsterPhase.Stunned, boss.Phase);
            Assert.IsTrue(sim.IsOpen(boss), "trùm bị phá thế = đang hở, vồ vào");
        }

        [Test]
        public void Boss_PhaseTwo_Roars_ThenUsesSpecial()
        {
            foreach (MonsterKind kind in new[] { MonsterKind.KingSlime, MonsterKind.MushroomKing })
            {
                var sim = new HuntSimulation(Plan(3000f, kind), Pet, 11, null, CatBaby);
                HuntMonster boss = PlaceFirst(sim, 2.5f, 0f, 0.5f);
                MonsterAttackDef special = boss.Def.Special;
                Assert.IsNotNull(special, kind + " có đòn đặc biệt giai đoạn 2");
                boss.Hp = boss.MaxHp * sim.Config.PhaseTwoBelow + 1f;
                List<HuntEvent> ev = Run(sim, z => boss.BossPhase == 1, 600);
                Assert.AreEqual(1, boss.BossPhase, kind + " sang giai đoạn 2");
                Assert.IsTrue(ev.Exists(e => e.Kind == HuntEventKind.BossPhase));
                Assert.Greater(boss.RoarLeft, 0f, "gầm lên, không ăn đòn 1 lúc");
                bool seen = false;
                for (int i = 0; i < 3000 && sim.Outcome == HuntOutcome.None && !seen; i++)
                {
                    sim.Step();
                    sim.Hunter.Hp = sim.Hunter.MaxHp;
                    if (boss.Phase == MonsterPhase.Windup && boss.Attack == special)
                    {
                        seen = true;
                        if (special.Move == MonsterMove.Rain) Assert.AreEqual(special.Zones - 1, boss.ExtraZones.Count, "mưa đòn: nhiều vùng đỏ cùng lúc");
                    }
                }
                Assert.IsTrue(seen, kind + " dùng đòn đặc biệt");
            }
        }

        /// <summary>22/12/2026: xong chiêu riêng trùm chỉ nghỉ như đòn thường. Trước đó nó chờ luôn 7 giây hồi chiêu rồi mới đánh tiếp, đứng im cho bé cào.</summary>
        [Test]
        public void Boss_AfterSpecial_AttacksAgainSoon()
        {
            int bosses = 0;
            foreach (MonsterDef def in MonsterBook.All)
            {
                if (!def.Boss) continue;
                bosses++;
                var sim = new HuntSimulation(Plan(3000f, def.Kind), Pet, 11, null, CatBaby);
                HuntMonster boss = PlaceFirst(sim, 2.5f, 0f, 0.5f);
                boss.Hp = boss.MaxHp * sim.Config.PhaseTwoBelow + 1f;
                Run(sim, z => boss.BossPhase == 1, 600);
                float idle = -1f, longest = 0f;
                int seen = 0;
                bool special = false;
                for (int i = 0; i < 6000 && sim.Outcome == HuntOutcome.None && seen < 3; i++)
                {
                    sim.Hunter.Hp = sim.Hunter.MaxHp;   // không ai gục, trùm không nổi giận, không bị phá thế
                    boss.Hp = boss.MaxHp * 0.5f;
                    boss.Poise = 0f;
                    sim.Step();
                    if (boss.Phase == MonsterPhase.Recover) special = boss.Attack == def.Special;
                    else if (boss.Phase == MonsterPhase.Approach && special) idle = idle < 0f ? 0f : idle + sim.Config.TickSeconds;
                    else if (boss.Phase == MonsterPhase.Windup && idle >= 0f)
                    {
                        longest = Math.Max(longest, idle);
                        idle = -1f;
                        special = false;
                        seen++;
                    }
                }
                Assert.AreEqual(3, seen, def.Name + ": dùng chiêu riêng rồi đánh tiếp");
                Assert.Less(longest, def.Primary.Cooldown + 1f, def.Name + ": đứng im quá lâu sau chiêu riêng");
            }
            Assert.AreEqual(5, bosses);
        }

        [Test]
        public void Stages_HaveVariedGoals()
        {
            PetStats st = StatsRules.Compute(EvolutionStage.Child, AdultForm.None, 1f, new StatsConfig());
            Assert.AreEqual(HuntGoal.Clear, HuntPlan.Create(0, 1, false, st).Goal);
            Assert.AreEqual(HuntGoal.Collect, HuntPlan.Create(0, 3, false, st).Goal);
            HuntPlan elite = HuntPlan.Create(0, 4, false, st);
            Assert.AreEqual(HuntGoal.Elite, elite.Goal);
            Assert.IsTrue(elite.Waves.Exists(w => w.Spawns.Exists(s => s.Elite)), "màn đầu đàn có quái đầu đàn");
            HuntPlan protect = HuntPlan.Create(0, 5, false, st);
            Assert.AreEqual(HuntGoal.Protect, protect.Goal);
            Assert.IsTrue(protect.Waves.Exists(w => w.Spawns.Exists(s => s.Raider)), "màn giữ tổ có quái phá tổ");
            Assert.AreEqual(HuntGoal.Boss, HuntPlan.Create(0, 6, true, st).Goal);
            foreach (HuntPlan p in new[] { elite, protect }) Assert.IsFalse(string.IsNullOrEmpty(p.GoalText));
        }

        [Test]
        public void Collect_PickingBerries_Wins()
        {
            PetStats st = StatsRules.Compute(EvolutionStage.Baby, AdultForm.None, 1f, new StatsConfig());
            HuntPlan plan = HuntPlan.Create(0, 3, false, st);
            var sim = new HuntSimulation(plan, HunterStats.From(st), 21, null, CatBaby);
            HuntOutcome o = HuntBot.Play(sim, new HuntBot(0.8f, 4), out _);
            Assert.AreEqual(HuntOutcome.Won, o);
            Assert.GreaterOrEqual(sim.Collected, plan.GoalCount, "thắng = hái đủ quả");
        }

        [Test]
        public void Protect_WardBroken_Loses()
        {
            var plan = Plan(400f, MonsterKind.Slime, MonsterKind.Slime);
            plan.Goal = HuntGoal.Protect;
            List<HuntSpawn> spawns = plan.Waves[0].Spawns;
            for (int i = 0; i < spawns.Count; i++)
            {
                HuntSpawn sp = spawns[i];
                sp.Raider = true;
                spawns[i] = sp;
            }
            var sim = new HuntSimulation(plan, Pet, 13, null, CatBaby);
            Assert.IsTrue(sim.HasWard);
            sim.Hunter.Atk = 0.01f;   // bé không hạ nổi quái: quái phá được tổ
            List<HuntEvent> ev = new List<HuntEvent>();
            for (int i = 0; i < 20000 && sim.Outcome == HuntOutcome.None; i++)
            {
                sim.SetMove(0f, -1f);   // chạy xa khỏi tổ
                sim.Step();
                ev.AddRange(sim.Events);
                sim.Hunter.Hp = sim.Hunter.MaxHp;
            }
            Assert.AreEqual(HuntOutcome.Lost, sim.Outcome);
            Assert.IsTrue(ev.Exists(e => e.Kind == HuntEventKind.WardHurt));
            Assert.IsTrue(ev.Exists(e => e.Kind == HuntEventKind.WardBroken));
            Assert.AreEqual(0f, sim.WardHp01);
        }

        [Test]
        public void Elite_IsBiggerAndTougher()
        {
            var plan = Plan(100f, MonsterKind.Boar, MonsterKind.Boar);
            HuntSpawn e = plan.Waves[0].Spawns[1];
            e.Elite = true;
            plan.Waves[0].Spawns[1] = e;
            var sim = new HuntSimulation(plan, Pet, 3, null, CatBaby);
            Run(sim, z => z.Monsters.Count >= 2);
            HuntMonster a = sim.Monsters[0], b = sim.Monsters[1];
            Assert.IsFalse(a.Elite);
            Assert.IsTrue(b.Elite);
            Assert.Greater(b.Size, a.Size);
            Assert.Greater(b.MaxHp, a.MaxHp * 2f);
            Assert.IsTrue(b.HasPoise && !a.HasPoise, "đầu đàn có thế đứng, phá được");
        }

        [Test]
        public void SameSeed_WithBotPouncing_SameResult()
        {
            PetStats st = StatsRules.Compute(EvolutionStage.Child, AdultForm.None, 1f, new StatsConfig());
            HuntPlan plan = HuntPlan.Create(0, 6, true, st);
            var kit = new BattleKit(BattleElement.Fire, 1, (int)Species.Cat, 0);
            var a = new HuntSimulation(plan, HunterStats.From(st), 77, null, kit);
            var b = new HuntSimulation(plan, HunterStats.From(st), 77, null, kit);
            HuntOutcome oa = HuntBot.Play(a, new HuntBot(0.6f, 5), out float ha);
            HuntOutcome ob = HuntBot.Play(b, new HuntBot(0.6f, 5), out float hb);
            Assert.AreEqual(oa, ob);
            Assert.AreEqual(ha, hb);
            Assert.AreEqual(a.Time, b.Time);
            Assert.AreEqual(a.Hunter.MaxCombo, b.Hunter.MaxCombo);
            Assert.AreEqual(a.Counters, b.Counters);
        }
    }
}
