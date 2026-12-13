using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Săn quái kiểu mới (Phase 11.3): bãi rừng nhìn từ trên, kéo để chạy né vùng đỏ, đứng yên bé tự đánh, chiêu theo hệ mở dần theo tiến hóa.</summary>
    public class HuntTests
    {
        private static readonly HunterStats Pet = new HunterStats { Hp = 100f, Atk = 10f, Def = 10f, Spd = 10f, Crit = 0f };

        private static readonly BattleKit BabyKit = new BattleKit(BattleElement.None, 0);

        /// <summary>Màn tự đặt: 1 đợt gồm các quái cho trước (bên phải), chỉ số chuẩn bằng thú Baby.</summary>
        private static HuntPlan Plan(params MonsterKind[] kinds)
        {
            var p = new HuntPlan { RefHp = 100f, RefAtk = 10f, RefDef = 10f, RefSpd = 10f, Title = "test" };
            var w = new HuntWave();
            foreach (MonsterKind k in kinds) w.Spawns.Add(new HuntSpawn { Kind = k, Side = 1, Delay = 0.05f });
            p.Waves.Add(w);
            return p;
        }

        private static HuntSimulation Sim(HuntPlan plan, BattleKit? kit = null, ulong seed = 7, HuntConfig cfg = null) =>
            new HuntSimulation(plan, Pet, seed, cfg, kit ?? BabyKit);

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

        private static List<HuntEvent> Steps(HuntSimulation s, float seconds, Action<HuntSimulation> each = null)
        {
            var all = new List<HuntEvent>();
            int n = (int)Math.Ceiling(seconds / s.Config.TickSeconds);
            for (int i = 0; i < n && s.Outcome == HuntOutcome.None; i++)
            {
                each?.Invoke(s);
                s.Step();
                all.AddRange(s.Events);
            }
            return all;
        }

        /// <summary>Chạy tới khi đủ `count` quái ra sân rồi đặt từng con vào chỗ cho trước (đã vào bãi, chưa đánh).</summary>
        private static List<HuntMonster> Place(HuntSimulation s, params (float x, float y)[] at)
        {
            Run(s, x => x.Monsters.Count >= at.Length);
            var list = new List<HuntMonster>();
            for (int i = 0; i < at.Length; i++)
            {
                HuntMonster m = s.Monsters[i];
                m.Entered = true;
                m.X = at[i].x;
                m.Y = at[i].y;
                m.Cooldown = 99f;
                list.Add(m);
            }
            return list;
        }

        private static bool Has(List<HuntEvent> ev, HuntEventKind k) => ev.Exists(e => e.Kind == k);

        private static int HitsBy(List<HuntEvent> ev, HuntLook look) => ev.FindAll(e => e.Kind == HuntEventKind.Hit && e.Value == (int)look).Count;

        [Test]
        public void SameSeed_SameInputs_SameResult()
        {
            HuntPlan plan = HuntPlan.Create(1, 3, false, StatsRules.Compute(EvolutionStage.Child, AdultForm.None, 1f, new StatsConfig()));
            HunterStats hs = HunterStats.From(StatsRules.Compute(EvolutionStage.Child, AdultForm.None, 1f, new StatsConfig()));
            var kit = new BattleKit(BattleElement.Water, 1);
            var a = new HuntSimulation(plan, hs, 5, null, kit);
            var b = new HuntSimulation(plan, hs, 5, null, kit);
            HuntBot.Play(a, new HuntBot(0.6f, 3), out float ha);
            HuntBot.Play(b, new HuntBot(0.6f, 3), out float hb);
            Assert.AreEqual(a.Outcome, b.Outcome);
            Assert.AreEqual(a.Time, b.Time, 1e-5f);
            Assert.AreEqual(ha, hb, 1e-6f);
            Assert.AreEqual(a.Kills, b.Kills);
        }

        [Test]
        public void StandingStill_Baby_LungesAndBites_NearestMonster()
        {
            HuntSimulation s = Sim(Plan(MonsterKind.Slime));
            HuntMonster m = Place(s, (2f, -0.5f))[0];
            float hp = m.Hp;
            List<HuntEvent> ev = Steps(s, 1.5f);
            Assert.IsTrue(Has(ev, HuntEventKind.Lunge), "quái ở gần: bé tự lao tới");
            Assert.IsTrue(Has(ev, HuntEventKind.Bite), "tới sát: bé tự cắn");
            Assert.Greater(HitsBy(ev, HuntLook.Bite), 0);
            Assert.Less(m.Hp, hp);
            Assert.AreEqual(BattleElement.None, s.Melee.Element, "Baby: cào thường, chưa có hệ");
        }

        [Test]
        public void Moving_DoesNotAutoAttack_RunsAtMoveSpeed()
        {
            HuntSimulation s = Sim(Plan(MonsterKind.Slime));
            Place(s, (2.5f, -0.5f));
            float x0 = s.Hunter.X;
            List<HuntEvent> ev = Steps(s, 1f, x => x.SetMove(-1f, 0f));
            Assert.IsFalse(Has(ev, HuntEventKind.Bite) || Has(ev, HuntEventKind.Lunge), "đang chạy thì không tự đánh");
            Assert.AreEqual(s.Config.MoveSpeed * 1f, x0 - s.Hunter.X, 0.15f);
            Assert.AreEqual(HunterAction.Move, s.Hunter.Action);
        }

        [Test]
        public void Child_Fire_LungesAndClaws_NoAutoShot_Burns()
        {
            HuntSimulation s = Sim(Plan(MonsterKind.Golem), new BattleKit(BattleElement.Fire, 1));
            HuntMonster m = Place(s, (3f, -0.5f))[0];
            List<HuntEvent> ev = Steps(s, 2f);
            Assert.AreEqual(BattleElement.Fire, s.Melee.Element, "Child: đòn thường mang hệ");
            Assert.IsFalse(Has(ev, HuntEventKind.Bolt) || Has(ev, HuntEventKind.Shot), "đòn thường không bắn đạn (Dat 13/12)");
            Assert.IsTrue(Has(ev, HuntEventKind.Lunge), "tự lao tới");
            Assert.IsTrue(Has(ev, HuntEventKind.Bite), "tới sát mới cào");
            Assert.Greater(m.BurnLeft, 0f, "cào Lửa đốt cháy");
        }

        [Test]
        public void AutoAttack_IsMeleeOnly_EveryStageAndElement()
        {
            foreach (BattleElement e in new[] { BattleElement.Fire, BattleElement.Water, BattleElement.Light, BattleElement.Steel, BattleElement.Shadow })
                for (int stage = 1; stage <= 4; stage++)
                {
                    HuntSimulation s = Sim(Plan(MonsterKind.Golem), new BattleKit(e, stage, (int)Species.Cat, 0));
                    Place(s, (6f, -0.5f));   // ngoài tầm áp sát
                    List<HuntEvent> ev = Steps(s, 1f);
                    Assert.IsFalse(Has(ev, HuntEventKind.Bolt) || Has(ev, HuntEventKind.Shot), e + " stage " + stage + ": không tự bắn từ xa");
                    Assert.IsFalse(Has(ev, HuntEventKind.Hit), e + " stage " + stage + ": đứng xa thì không trúng đòn thường");
                    Assert.IsFalse(s.Projectiles.Any(p => p.FromHunter), e + " stage " + stage);
                }
        }

        [Test]
        public void Shadow_BlinksBehindMonster_Light_DashesFromFarther()
        {
            HuntSimulation sh = Sim(Plan(MonsterKind.Golem), new BattleKit(BattleElement.Shadow, 1, (int)Species.Cat, 0));
            HuntMonster m = Place(sh, (3f, -0.5f))[0];
            float x0 = sh.Hunter.X;
            List<HuntEvent> ev = Steps(sh, 0.1f);
            Assert.IsTrue(Has(ev, HuntEventKind.Lunge));
            Assert.Greater(sh.Hunter.X, m.X, "Bóng tối: hiện phía sau quái (đi xuyên qua)");
            Assert.Greater(sh.Hunter.X - x0, 3f, "dịch ngay trong 1 nhịp, không chạy");

            HuntSimulation li = Sim(Plan(MonsterKind.Golem), new BattleKit(BattleElement.Light, 1, (int)Species.Cat, 0));
            Place(li, (4.2f, -0.5f));
            Assert.IsTrue(Has(Steps(li, 0.2f), HuntEventKind.Lunge), "Ánh sáng: lóe tới từ xa hơn Baby");
            HuntSimulation baby = Sim(Plan(MonsterKind.Golem));
            Place(baby, (4.2f, -0.5f));
            Assert.IsFalse(Has(Steps(baby, 0.2f), HuntEventKind.Lunge), "Baby: xa quá thì đứng chờ");
        }

        [Test]
        public void Water_ClawSplashes_NeighbourMonster()
        {
            HuntSimulation s = Sim(Plan(MonsterKind.Golem, MonsterKind.Golem), new BattleKit(BattleElement.Water, 1, (int)Species.Cat, 0));
            List<HuntMonster> ms = Place(s, (1.4f, -0.5f), (1.4f, 0.55f));
            float hp1 = ms[1].Hp;
            Steps(s, 1.2f);
            Assert.Less(ms[1].Hp, hp1, "con đứng cạnh dính tóe sóng");
            Assert.Greater(ms[0].SlowLeft + ms[1].SlowLeft, 0f, "con bị cào chậm lại");
        }

        [Test]
        public void MeleeTelegraph_RunOut_Dodges_StayIn_GetsHit()
        {
            var cfg = new HuntConfig { InterruptBefore = 2f };   // tắt cắt đòn để xem đúng chuyện né / trúng
            int Play(bool run, out int dodges)
            {
                HuntSimulation s = Sim(Plan(MonsterKind.Slime), null, 7, cfg);
                HuntMonster m = Place(s, (0.92f, -0.5f))[0];
                m.Cooldown = 0f;
                Run(s, x => m.HasTelegraph);
                Assert.AreEqual(ZoneShape.Circle, m.Telegraph.Shape, "cắn: vòng đỏ trước mặt quái");
                Assert.IsTrue(m.Telegraph.Touches(s.Hunter.X, s.Hunter.Y, s.Config.HunterSize), "bé đang đứng trong vùng đỏ");
                float t = 0f;
                List<HuntEvent> ev = Run(s, x =>
                {
                    t += x.Config.TickSeconds;
                    if (run) x.SetMove(t < 0.3f ? -1f : -0.35f, 0f);
                    return m.Phase == MonsterPhase.Recover;
                });
                dodges = s.Dodges;
                return ev.FindAll(e => e.Kind == HuntEventKind.PetHurt).Count;
            }
            Assert.AreEqual(0, Play(true, out int d1), "chạy ra khỏi vùng đỏ: không trúng");
            Assert.AreEqual(1, d1, "né sát: tính 1 lần né");
            Assert.AreEqual(1, Play(false, out _), "đứng yên trong vùng đỏ: trúng");
        }

        [Test]
        public void Smash_BigRedCircle_AroundTheGolem()
        {
            HuntSimulation s = Sim(Plan(MonsterKind.Golem));
            HuntMonster m = Place(s, (1.1f, -0.5f))[0];
            m.Cooldown = 0f;
            Run(s, x => m.HasTelegraph);
            Assert.AreEqual(ZoneShape.Circle, m.Telegraph.Shape);
            Assert.AreEqual(MonsterBook.Get(MonsterKind.Golem).Primary.Radius, m.Telegraph.Radius, 1e-4f);
            Assert.AreEqual(m.X, m.Telegraph.X, 1e-4f, "vòng đỏ quanh thân");
            List<HuntEvent> ev = Run(s, x =>
            {
                x.SetMove(-1f, 0f);
                return m.Phase == MonsterPhase.Recover;
            });
            Assert.IsFalse(Has(ev, HuntEventKind.PetHurt), "chạy kịp ra khỏi vòng");
        }

        [Test]
        public void Ranged_ShotFollowsTheRedLine_SidestepDodges()
        {
            int Hurt(bool sidestep)
            {
                HuntSimulation s = Sim(Plan(MonsterKind.Mushroom));
                HuntMonster m = Place(s, (3.6f, -0.5f))[0];
                m.Cooldown = 0f;
                Run(s, x => m.HasTelegraph);
                Assert.AreEqual(ZoneShape.Line, m.Telegraph.Shape, "bắn: vệt đỏ về phía bé");
                Assert.Less(m.Telegraph.DirX, -0.9f);
                List<HuntEvent> ev = Run(s, x =>
                {
                    if (sidestep) x.SetMove(0f, x.Hunter.Y < 0.6f ? 1f : 0f);
                    foreach (HuntEvent e in x.Events)
                        if (e.Kind == HuntEventKind.ShotGone && e.Monster == m.Id) return true;   // hết phát bắn đầu
                    return false;
                }, 200);
                Assert.IsTrue(Has(ev, HuntEventKind.Shot));
                return ev.FindAll(e => e.Kind == HuntEventKind.PetHurt).Count;
            }
            Assert.AreEqual(0, Hurt(true), "bước ngang ra khỏi vệt: đạn bay qua");
            Assert.AreEqual(1, Hurt(false), "đứng trong vệt: trúng đạn");
        }

        [Test]
        public void Charge_WideRedLine_Sidestep_ThenBoarIsDizzy()
        {
            HuntSimulation s = Sim(Plan(MonsterKind.Boar));
            HuntMonster m = Place(s, (3.5f, -0.5f))[0];
            m.Cooldown = 0f;
            Run(s, x => m.HasTelegraph);
            Assert.AreEqual(MonsterMove.Charge, m.Attack.Move);
            Assert.AreEqual(ZoneShape.Line, m.Telegraph.Shape);
            Assert.Greater(m.Telegraph.Width, 1f, "vệt húc rộng bằng thân");
            List<HuntEvent> ev = Run(s, x =>
            {
                x.SetMove(0f, x.Hunter.Y < 1.2f ? 1f : 0f);
                return m.Dizzy;
            });
            Assert.IsTrue(Has(ev, HuntEventKind.Charge));
            Assert.IsFalse(Has(ev, HuntEventKind.PetHurt), "né ngang được cú húc");
            Assert.IsTrue(m.Dizzy, "húc hụt: heo choáng, dễ đánh");
        }

        [Test]
        public void Buttons_UnlockByEvolution_LockedIsReported()
        {
            HuntSimulation baby = Sim(Plan(MonsterKind.Slime));
            Place(baby, (3f, -0.5f));
            Assert.IsFalse(baby.Skill());
            Assert.IsFalse(baby.Defend());
            Assert.IsFalse(baby.Ultimate());
            baby.Step();
            Assert.AreEqual(3, new List<HuntEvent>(baby.Events).FindAll(e => e.Kind == HuntEventKind.Locked).Count + 0, "đã báo ở bước trước");
            Assert.IsNull(baby.SkillDef);

            HuntSimulation child = Sim(Plan(MonsterKind.Slime), new BattleKit(BattleElement.Water, 1));
            Place(child, (3f, -0.5f));
            Assert.AreEqual("Bóng nước", child.SkillDef.Name);
            Assert.IsTrue(child.Skill(), "Child: có chiêu hệ");
            Assert.IsFalse(child.Skill(), "đang hồi chiêu");
            Assert.IsFalse(child.Defend(), "thủ hệ chờ tới Teen");

            HuntSimulation teen = Sim(Plan(MonsterKind.Slime), new BattleKit(BattleElement.Water, 2));
            Place(teen, (3f, -0.5f));
            Assert.AreEqual("Màn nước", teen.DefenseDef.Name);
            Assert.IsTrue(teen.Defend());
            Assert.IsFalse(teen.Ultimate(), "Tuyệt chiêu chờ tới Adult");

            HuntSimulation adult = Sim(Plan(MonsterKind.Slime), new BattleKit(BattleElement.Water, 3));
            Place(adult, (3f, -0.5f));
            Assert.AreEqual("Vòi rồng nước", adult.SkillDef.Name, "Adult: chiêu hệ cấp 2");
            Assert.AreEqual("Sóng thần", adult.UltimateDef.Name);
            Assert.IsFalse(adult.Ultimate(), "chưa đầy Nộ");
            adult.Hunter.Rage = adult.Config.RageMax;
            Assert.IsTrue(adult.Ultimate());
            Assert.AreEqual(0f, adult.Hunter.Rage, "dùng hết Nộ");
            Assert.AreEqual("Đại hồng thủy", Sim(Plan(MonsterKind.Slime), new BattleKit(BattleElement.Water, 4)).UltimateDef.Name, "Ultimate: cấp 2");
        }

        [Test]
        public void Rage_OnlyBuildsOnceUltimateIsUnlocked()
        {
            HuntSimulation child = Sim(Plan(MonsterKind.Golem), new BattleKit(BattleElement.Fire, 1));
            Place(child, (3f, -0.5f));
            Steps(child, 2f);
            Assert.AreEqual(0f, child.Hunter.Rage, "chưa có Tuyệt chiêu: không tích Nộ");
            HuntSimulation adult = Sim(Plan(MonsterKind.Golem), new BattleKit(BattleElement.Fire, 3));
            Place(adult, (3f, -0.5f));
            Steps(adult, 2f);
            Assert.Greater(adult.Hunter.Rage, 0f);
        }

        [Test]
        public void Fireball_ExplodesOverAnArea_AndBurns()
        {
            HuntSimulation s = Sim(Plan(MonsterKind.Golem, MonsterKind.Golem), new BattleKit(BattleElement.Fire, 1));
            List<HuntMonster> ms = Place(s, (3f, -0.5f), (3.6f, 0.4f));
            Assert.IsTrue(s.Skill());
            List<HuntEvent> ev = Steps(s, 0.8f);
            var hit = new HashSet<int>();
            foreach (HuntEvent e in ev)
                if (e.Kind == HuntEventKind.Hit && e.Value == (int)HuntLook.Fireball) hit.Add(e.Monster);
            Assert.AreEqual(2, hit.Count, "nổ trúng cả 2 con đứng gần nhau");
            Assert.IsTrue(Has(ev, HuntEventKind.Strike));
            Assert.Greater(ms[1].BurnLeft, 0f);
        }

        [Test]
        public void WaterJet_PushesAlongTheJet_AndSlows()
        {
            HuntSimulation s = Sim(Plan(MonsterKind.Slime), new BattleKit(BattleElement.Water, 3));
            HuntMonster m = Place(s, (2f, -0.5f))[0];
            m.Hp = m.MaxHp = 9999f;
            Assert.IsTrue(s.Skill());
            Steps(s, 0.4f);
            Assert.Greater(m.X, 3f, "bị vòi rồng đẩy lùi");
            Assert.Greater(m.SlowLeft, 0f, "bị làm chậm");
        }

        [Test]
        public void LightPillars_FallOnThreeMonsters_AndStun()
        {
            HuntSimulation s = Sim(Plan(MonsterKind.Golem, MonsterKind.Golem, MonsterKind.Golem), new BattleKit(BattleElement.Light, 3));
            Place(s, (3f, -2f), (3f, 0f), (3f, 2f));
            Assert.IsTrue(s.Skill());
            Assert.AreEqual(3, s.Strikes.Count, "3 vùng vàng báo trước");
            List<HuntEvent> ev = Steps(s, 0.8f);
            Assert.AreEqual(3, ev.FindAll(e => e.Kind == HuntEventKind.Stunned).Count);
        }

        [Test]
        public void SteelSpikes_ThreeShots_Hammer_Stuns()
        {
            HuntSimulation spikes = Sim(Plan(MonsterKind.Golem), new BattleKit(BattleElement.Steel, 1));
            Place(spikes, (3f, -0.5f));
            Assert.IsTrue(spikes.Skill());
            Assert.AreEqual(3, spikes.Projectiles.Count, "3 mũi đinh thép tỏa ra");
            HuntSimulation hammer = Sim(Plan(MonsterKind.Golem), new BattleKit(BattleElement.Steel, 3));
            HuntMonster g = Place(hammer, (3f, -0.5f))[0];
            Assert.IsTrue(hammer.Skill());
            List<HuntEvent> ev = Steps(hammer, 0.6f);
            Assert.IsTrue(ev.Exists(e => e.Kind == HuntEventKind.Strike && e.Value == (int)HuntLook.Hammer));
            Assert.AreEqual(MonsterPhase.Stunned, g.Phase);
        }

        [Test]
        public void ShadowClaw_DashIsUntouchable_SlashesAlongThePath()
        {
            HuntSimulation s = Sim(Plan(MonsterKind.Golem), new BattleKit(BattleElement.Shadow, 1));
            HuntMonster m = Place(s, (2f, -0.5f))[0];
            Assert.IsTrue(s.Skill());
            s.Step();
            Assert.AreEqual(HunterAction.Dash, s.Hunter.Action);
            Assert.IsTrue(s.Hunter.Invulnerable, "đang lướt: không bị đánh trúng");
            List<HuntEvent> ev = Steps(s, 0.5f);
            Assert.AreEqual(1, HitsBy(ev, HuntLook.Claw), "chém trúng 1 lần khi lướt qua");
            Assert.Greater(s.Hunter.X, m.X - 0.5f, "lướt xuyên qua / tới sát quái");
        }

        [Test]
        public void FireBreath_BurnsInFiveTicks()
        {
            HuntSimulation s = Sim(Plan(MonsterKind.Golem), new BattleKit(BattleElement.Fire, 3));
            Place(s, (1.8f, -0.5f));
            Assert.IsTrue(s.Skill());
            List<HuntEvent> ev = Steps(s, 1.1f);
            Assert.AreEqual(5, ev.FindAll(e => e.Kind == HuntEventKind.Strike && e.Value == (int)HuntLook.FireBreath).Count, "phun lửa 5 nhịp");
            Assert.GreaterOrEqual(HitsBy(ev, HuntLook.FireBreath), 5);
        }

        /// <summary>Đứng yên cho 1 con Đá Rêu đập trúng; trả máu bé mất (bật thủ ngay trước khi trúng nếu `defend`).</summary>
        private static float SmashDamage(BattleKit kit, bool defend, out List<HuntEvent> ev)
        {
            var cfg = new HuntConfig { InterruptBefore = 2f };
            HuntSimulation s = Sim(Plan(MonsterKind.Golem), kit, 9, cfg);
            HuntMonster m = Place(s, (1.1f, -0.5f))[0];
            m.Hp = m.MaxHp = 9999f;
            m.Cooldown = 0f;
            Run(s, x => m.HasTelegraph);
            if (defend) Assert.IsTrue(s.Defend());
            float hp = s.Hunter.Hp;
            ev = Run(s, x => m.Phase == MonsterPhase.Recover);
            return hp - s.Hunter.Hp;
        }

        [Test]
        public void SteelArmor_TakesAFifth_WaterVeil_Absorbs()
        {
            float bare = SmashDamage(new BattleKit(BattleElement.Steel, 2), false, out _);
            float steel = SmashDamage(new BattleKit(BattleElement.Steel, 2), true, out List<HuntEvent> ev);
            Assert.Greater(bare, 0f);
            Assert.Less(steel, bare * 0.3f, "giáp thép: nhận 1/5 đòn");
            Assert.IsTrue(Has(ev, HuntEventKind.Shielded));
            float water = SmashDamage(new BattleKit(BattleElement.Water, 2), true, out ev);
            Assert.Less(water, bare, "màn nước đỡ trước");
            Assert.IsTrue(Has(ev, HuntEventKind.Shielded));
        }

        [Test]
        public void ShadowStealth_MonstersLoseTrack_NextHitCrits()
        {
            var cfg = new HuntConfig { InterruptBefore = 2f };
            HuntSimulation s = Sim(Plan(MonsterKind.Slime), new BattleKit(BattleElement.Shadow, 2), 7, cfg);
            HuntMonster m = Place(s, (0.92f, -0.5f))[0];
            m.Cooldown = 0f;
            Run(s, x => m.HasTelegraph);
            Assert.IsTrue(s.Defend());
            Assert.IsFalse(m.HasTelegraph, "quái mất dấu: thôi lấy đà");
            Assert.IsTrue(s.Hunter.Invisible);
            List<HuntEvent> ev = Steps(s, 1.4f, x => x.SetMove(-1f, 0f));
            Assert.IsFalse(Has(ev, HuntEventKind.PetHurt));
            Assert.IsTrue(s.Hunter.NextCrit, "đòn kế chí mạng");
        }

        [Test]
        public void LightShield_BlocksShots()
        {
            HuntSimulation s = Sim(Plan(MonsterKind.Mushroom), new BattleKit(BattleElement.Light, 2));
            HuntMonster m = Place(s, (5f, -0.5f))[0];   // ngoài tầm lóe tới của Cào Chớp, trong tầm bắn của nấm
            m.Cooldown = 0f;
            Run(s, x => m.HasTelegraph);
            Assert.IsTrue(s.Defend());
            List<HuntEvent> ev = Steps(s, 2f);
            Assert.IsTrue(ev.Exists(e => e.Kind == HuntEventKind.Shielded && e.Value == -1), "chặn đạn");
            Assert.IsFalse(Has(ev, HuntEventKind.PetHurt));
        }

        [Test]
        public void FireRing_BurnsMonstersAround()
        {
            HuntSimulation s = Sim(Plan(MonsterKind.Golem), new BattleKit(BattleElement.Fire, 2));
            HuntMonster m = Place(s, (1.3f, -0.5f))[0];
            Assert.IsTrue(s.Defend());
            Steps(s, 1f);
            Assert.Greater(m.BurnLeft, 0f, "vòng lửa đốt quái đứng gần");
        }

        [Test]
        public void Ultimates_Meteor_Judgement_Fortress_BlackHole()
        {
            HuntSimulation fire = Sim(Plan(MonsterKind.Golem, MonsterKind.Golem, MonsterKind.Golem, MonsterKind.Golem), new BattleKit(BattleElement.Fire, 3));
            Place(fire, (3f, -2f), (3f, 0f), (-3f, 1f), (0f, 3f));
            fire.Hunter.Rage = fire.Config.RageMax;
            Assert.IsTrue(fire.Ultimate());
            List<HuntEvent> ev = Steps(fire, 1.4f);
            var hit = new HashSet<int>();
            foreach (HuntEvent e in ev)
                if (e.Kind == HuntEventKind.Hit && e.Value == (int)HuntLook.Meteor) hit.Add(e.Monster);
            Assert.AreEqual(4, hit.Count, "thiên thạch rơi trúng 4 con");

            HuntSimulation light = Sim(Plan(MonsterKind.Golem, MonsterKind.Golem), new BattleKit(BattleElement.Light, 3));
            Place(light, (3f, -2f), (-3f, 2f));
            light.Hunter.Rage = light.Config.RageMax;
            light.Ultimate();
            Assert.AreEqual(2, Steps(light, 1f).FindAll(e => e.Kind == HuntEventKind.Stunned).Count, "phán quyết: choáng hết");

            HuntSimulation steel = Sim(Plan(MonsterKind.Golem), new BattleKit(BattleElement.Steel, 3));
            Place(steel, (2f, -0.5f));
            steel.Hunter.Rage = steel.Config.RageMax;
            steel.Ultimate();
            Assert.AreEqual(0.5f, steel.Hunter.ArmorFactor, 1e-4f, "pháo đài thép: giáp 50%");

            HuntSimulation shadow = Sim(Plan(MonsterKind.Golem, MonsterKind.Golem), new BattleKit(BattleElement.Shadow, 3));
            List<HuntMonster> two = Place(shadow, (2f, -1.5f), (2f, 1.5f));
            two[0].Hp = two[0].MaxHp = two[1].Hp = two[1].MaxHp = 9999f;
            float gap = Math.Abs(two[0].Y - two[1].Y);
            shadow.Hunter.Rage = shadow.Config.RageMax;
            shadow.Ultimate();
            Steps(shadow, 0.8f);
            Assert.Less(Math.Abs(two[0].Y - two[1].Y), gap - 0.8f, "hố đen hút 2 con lại gần nhau");
            Assert.IsTrue(Steps(shadow, 0.6f).Exists(e => e.Kind == HuntEventKind.Hit && e.Value == (int)HuntLook.BlackHole));
        }

        [Test]
        public void Boss_SummonsAndEnrages()
        {
            HuntSimulation s = Sim(Plan(MonsterKind.KingSlime));
            HuntMonster boss = Place(s, (3f, 0f))[0];
            List<HuntEvent> ev = Steps(s, boss.Def.SummonEvery * 0.7f + 0.5f, x => x.SetMove(-0.5f, 0f));
            Assert.IsTrue(Has(ev, HuntEventKind.Summon), "trùm gọi thêm quái");
            Assert.Greater(s.Monsters.Count, 1);
            boss.Hp = boss.MaxHp * 0.45f;
            boss.Phase = MonsterPhase.Approach;
            boss.Cooldown = 0f;
            HuntSimulation dummy = s;
            float hpBefore = boss.Hp;
            ev = Steps(dummy, 3f);
            Assert.IsTrue(boss.Enraged || boss.Hp >= hpBefore, "dưới nửa máu mà trúng đòn thì nổi giận");
        }

        [Test]
        public void Waves_ComeOneAfterAnother_ToTheEnd()
        {
            HuntPlan plan = HuntPlan.Create(0, 2, false, StatsRules.Compute(EvolutionStage.Baby, AdultForm.None, 0.6f, new StatsConfig()));
            HunterStats strong = HunterStats.From(StatsRules.Compute(EvolutionStage.Teen, AdultForm.None, 1f, new StatsConfig()));
            var s = new HuntSimulation(plan, strong, 3, null, new BattleKit(BattleElement.Fire, 2));
            var waves = new List<int>();
            var bot = new HuntBot(0.7f, 1);
            for (int i = 0; i < 20000 && s.Outcome == HuntOutcome.None; i++)
            {
                bot.Act(s, s.Config.TickSeconds);
                s.Step();
                foreach (HuntEvent e in s.Events)
                    if (e.Kind == HuntEventKind.WaveStart) waves.Add(e.Value);
            }
            Assert.AreEqual(HuntOutcome.Won, s.Outcome);
            CollectionAssert.AreEqual(new[] { 0, 1, 2 }, waves, "3 đợt lần lượt");
            Assert.AreEqual(plan.TotalMonsters, s.Kills);
        }

        [Test]
        public void StandingInRedZones_TheWholeTime_Loses()
        {
            var weak = new HunterStats { Hp = 30f, Atk = 3f, Def = 3f, Spd = 10f };
            var s = new HuntSimulation(Plan(MonsterKind.Golem, MonsterKind.Golem), weak, 3);
            for (int i = 0; i < 20000 && s.Outcome == HuntOutcome.None; i++) s.Step();
            Assert.AreEqual(HuntOutcome.Lost, s.Outcome, "không chạy né thì bị đập tới gục");
            Assert.AreEqual(HunterAction.Dead, s.Hunter.Action);
        }

        [Test]
        public void Balance_GrowingUpOpensTheMap()
        {
            var cfg = new StatsConfig();
            var adv = new AdventureConfig();
            PetStats Ref(EvolutionStage st, float f)
            {
                PetStats p = StatsRules.Compute(st, AdultForm.None, 1f, cfg);
                p.Hp *= f;
                p.Atk *= f;
                p.Def *= f;
                p.Spd *= f;
                return p;
            }
            int Wins(int region, int number, EvolutionStage pet, float skill, int runs)
            {
                HuntPlan plan = HuntPlan.Create(region, number, number == 5, Ref((EvolutionStage)region, adv.StageFactors[number - 1]));
                AdultForm form = pet >= EvolutionStage.Adult ? AdultForm.Fire : AdultForm.None;
                var hs = HunterStats.From(StatsRules.Compute(pet, form, 1f, cfg));
                var kit = new BattleKit(pet == EvolutionStage.Baby ? BattleElement.None : BattleElement.Fire, (int)pet);
                int w = 0;
                for (int i = 0; i < runs; i++)
                    if (HuntBot.Play(new HuntSimulation(plan, hs, (ulong)(100 + i), null, kit), new HuntBot(skill, (ulong)i), out _) == HuntOutcome.Won) w++;
                return w;
            }
            Assert.GreaterOrEqual(Wins(0, 1, EvolutionStage.Baby, 0.4f, 8), 7, "bé mới nở chơi vụng vẫn qua 1-1");
            Assert.GreaterOrEqual(Wins(1, 5, EvolutionStage.Child, 0.5f, 10), 6, "đúng giai đoạn, chơi khá: hạ được trùm");
            Assert.LessOrEqual(Wins(3, 5, EvolutionStage.Teen, 0.5f, 8), 2, "nhỏ hơn 1 giai đoạn: khó qua trùm");
            Assert.AreEqual(8, Wins(2, 5, EvolutionStage.Adult, 0.5f, 8), "lớn rồi quay lại vùng cũ: dễ");
        }

        [Test]
        public void NextAfter_OnlyWhenUnlocked()
        {
            var time = new ManualTimeProvider(GardenFixture.T0);
            var c = GameConfig.CreateDefault();
            var pets = new PetService(time, new SeededRandom(3), new InMemorySaveService(new NewtonsoftSerializer()), new EventBus(), c);
            pets.LoadOrCreate("Kem");
            var health = new HealthService(pets, time, c);
            var adv = new AdventureService(pets, new EvolutionService(pets, health, time, new EventBus(), c), health);
            Assert.AreEqual(-1, adv.NextAfter(0), "màn 1-2 chưa mở");
            adv.Complete(0, true, 0.8f);
            Assert.AreEqual(1, adv.NextAfter(0), "thắng 1-1 thì có nút Đánh tiếp 1-2");
            Assert.AreEqual(-1, adv.NextAfter(24), "màn cuối không có màn tiếp");
        }

        [Test]
        public void Session_Quit_IsALoss_CostsEnergy_ReportsBattleEnded()
        {
            var time = new ManualTimeProvider(GardenFixture.T0);
            var c = GameConfig.CreateDefault();
            var bus = new EventBus();
            var pets = new PetService(time, new SeededRandom(3), new InMemorySaveService(new NewtonsoftSerializer()), bus, c);
            pets.LoadOrCreate("Kem");
            var health = new HealthService(pets, time, c);
            var evo = new EvolutionService(pets, health, time, bus, c);
            var adv = new AdventureService(pets, evo, health, null, bus);
            var ended = new List<BattleEnded>();
            bus.Subscribe<BattleEnded>(e => ended.Add(e));
            float energy = pets.Current.Needs.Energy;
            HuntSession s = adv.StartHunt(0, 1);
            s.Events = bus;
            s.Update(2f);
            s.Quit();
            Assert.IsTrue(s.Finished);
            Assert.IsFalse(s.Won);
            Assert.AreEqual(0, s.Result.Stars);
            Assert.Less(pets.Current.Needs.Energy, energy, "đi săn tốn sức");
            Assert.AreEqual(1, ended.Count);
            Assert.IsFalse(ended[0].Won);
        }
    }
}


namespace PawAI.Tests
{
    /// <summary>Cần điều khiển ảo của Săn quái (Phase 11.3).</summary>
    public class HuntStickTests
    {
        [Test]
        public void SmallDrag_IsStill_FullDrag_IsFullSpeed()
        {
            var s = new HuntStick(1f, 70f, 0.15f);
            Assert.AreEqual(0f, s.X);
            s.Down(500f, 500f);
            s.Drag(505f, 500f);
            Assert.AreEqual(0f, s.X, "kéo nhẹ trong vùng chết = đứng yên (bé tự đánh)");
            s.Drag(570f, 500f);
            Assert.AreEqual(1f, s.X, 1e-4f);
            Assert.AreEqual(0f, s.Y, 1e-4f);
            s.Drag(500f, 430f);
            Assert.AreEqual(-1f, s.Y, 1e-4f, "kéo xuống");
            s.Drag(549.5f, 549.5f);
            Assert.AreEqual(1f, Math.Sqrt(s.X * s.X + s.Y * s.Y), 0.02, "chéo: vẫn tối đa 1");
            s.Up();
            Assert.AreEqual(0f, s.X);
            Assert.IsFalse(s.Active);
        }

        [Test]
        public void FarDrag_BaseFollowsTheFinger()
        {
            var s = new HuntStick(1f, 70f);
            s.Down(100f, 100f);
            s.Drag(400f, 100f);
            Assert.AreEqual(400f - 105f, s.BaseX, 1e-3f, "gốc trượt theo, cách ngón tay 1,5 bán kính");
            s.Drag(240f, 100f);
            Assert.Less(s.X, 0f, "kéo ngược qua gốc là đổi hướng ngay (không phải kéo về tận chỗ chạm đầu)");
        }

        [Test]
        public void Radius_ScalesWithScreenDensity()
        {
            Assert.AreEqual(140f, new HuntStick(2f, 70f).Radius, 1e-4f);
        }
    }
}
