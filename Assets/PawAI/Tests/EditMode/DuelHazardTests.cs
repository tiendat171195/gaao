using System;
using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Battle;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Leo tháp (G53): luật bãi 10 chủ đề — báo trước, trúng cả 2 bên, tất định, bot biết tránh.</summary>
    public class DuelHazardTests
    {
        private static readonly BattleKit Kit = new BattleKit(BattleElement.Fire, (int)EvolutionStage.Adult, (int)Species.Cat, 0);
        private static HunterStats Stats => new HunterStats { Hp = 400, Atk = 20, Def = 20, Spd = 20, Crit = 5 };

        private static DuelSimulation Sim(DuelHazard hz, ulong seed = 5)
        {
            var cfg = new DuelConfig { Hazard = hz };
            return new DuelSimulation(Stats, Stats, Kit, Kit, seed, cfg);
        }

        /// <summary>Chạy `seconds` giây, cả 2 bên đứng yên (hoặc theo lệnh `cmd0` cho bên 0); gom sự kiện.</summary>
        private static List<DuelEvent> Run(DuelSimulation sim, float seconds, Func<DuelSimulation, DuelCommand> cmd0 = null)
        {
            var ev = new List<DuelEvent>();
            int n = (int)Math.Round(seconds / sim.Config.TickSeconds);
            for (int i = 0; i < n && !sim.IsOver; i++)
            {
                sim.Apply(0, cmd0 != null ? cmd0(sim) : default);
                sim.Apply(1, default);
                sim.Step();
                ev.AddRange(sim.Events);
            }
            return ev;
        }

        private static void Put(DuelSimulation sim, int side, float x, float y)
        {
            sim.Fighters[side].Body.X = x;
            sim.Fighters[side].Body.Y = y;
        }

        [Test]
        public void NoHazard_PlainArena()
        {
            DuelSimulation sim = Sim(DuelHazard.None);
            Run(sim, 12f);
            Assert.AreEqual(0, sim.Patches.Count);
            Assert.AreEqual(0, sim.Pillars.Count);
            Assert.IsFalse(sim.FogHides(0));
            Assert.AreEqual(1f, sim.LightBonusOf(0));
            foreach (DuelStrike s in sim.Strikes) Assert.AreNotEqual(DuelStrikeKind.Hazard, s.Kind);
        }

        [Test]
        public void Spores_WarnFirst_ThenSlowAndPoison_BothSides()
        {
            DuelSimulation sim = Sim(DuelHazard.Spores);
            DuelPatch cloud = null;
            for (int i = 0; i < 30 * 6 && cloud == null; i++)
            {
                Run(sim, sim.Config.TickSeconds);
                foreach (DuelPatch p in sim.Patches) if (p.Kind == DuelHazard.Spores) cloud = p;
            }
            Assert.IsNotNull(cloud, "đám bào tử xuất hiện sau vài giây");
            Assert.IsFalse(cloud.Active, "báo trước rồi mới tỏa");
            Run(sim, cloud.Warn + 0.05f);
            Assert.IsTrue(cloud.Active);
            Put(sim, 0, cloud.X, cloud.Y);
            Put(sim, 1, cloud.X + 0.3f, cloud.Y);
            float slow = 0f;
            var ev = new List<DuelEvent>();
            for (int i = 0; i < 36; i++)   // bé biết tự bước ra khỏi đám bào tử nên xem từng bước
            {
                ev.AddRange(Run(sim, sim.Config.TickSeconds));
                slow = Math.Max(slow, Math.Min(sim.Fighters[0].SlowLeft, sim.Fighters[1].SlowLeft));
            }
            Assert.Greater(slow, 0f, "trong đám bào tử bị chậm");
            int hurt0 = ev.FindAll(e => e.Kind == HuntEventKind.PetHurt && e.Side == 0 && e.Target == -1).Count;
            int hurt1 = ev.FindAll(e => e.Kind == HuntEventKind.PetHurt && e.Side == 1 && e.Target == -1).Count;
            Assert.Greater(hurt0, 0, "bào tử trúng độc cả bé mình");
            Assert.Greater(hurt1, 0, "lẫn đối thủ");
        }

        [Test]
        public void Fog_HidesFarFoe_Only()
        {
            DuelSimulation sim = Sim(DuelHazard.Fog);
            Put(sim, 0, -2.5f, 0f);
            Put(sim, 1, 2.5f, 0f);
            Assert.IsTrue(sim.FogHides(0));
            Assert.IsTrue(sim.FogHides(1));
            Put(sim, 1, 0f, 0f);
            Assert.IsFalse(sim.FogHides(0));
        }

        [Test]
        public void Wind_WarnsThenPushesBoth()
        {
            DuelSimulation sim = Sim(DuelHazard.Wind);
            for (int i = 0; i < 30 * 8 && sim.WindWarnLeft <= 0f; i++) Run(sim, sim.Config.TickSeconds);
            Assert.Greater(sim.WindWarnLeft, 0f, "gió báo trước");
            Run(sim, sim.WindWarnLeft + 0.02f);
            Assert.Greater(sim.WindLeft, 0f);
            float cx = (sim.Fighters[0].X + sim.Fighters[1].X) * 0.5f, cy = (sim.Fighters[0].Y + sim.Fighters[1].Y) * 0.5f;
            Run(sim, 1f);
            float mx = (sim.Fighters[0].X + sim.Fighters[1].X) * 0.5f - cx, my = (sim.Fighters[0].Y + sim.Fighters[1].Y) * 0.5f - cy;
            Assert.Greater(mx * sim.WindDirX + my * sim.WindDirY, 0.5f, "cả 2 bên bị đẩy xuôi gió");
        }

        [Test]
        public void Crystals_PillarsBlockRunning()
        {
            DuelSimulation sim = Sim(DuelHazard.Crystals);
            Assert.AreEqual(4, sim.Pillars.Count);
            ArenaObstacle p = sim.Pillars[0];
            Put(sim, 0, p.X - 1.5f, p.Y);
            Put(sim, 1, -p.X, -p.Y - 2f);
            for (int i = 0; i < 60; i++)   // vuốt thẳng vào cột rồi để bé tự chạy tới đối thủ ở phía bên kia
            {
                Run(sim, sim.Config.TickSeconds, s => s.RollReady(0) ? DuelCommand.Roll(1f, 0f) : default);
                float d = (float)Math.Sqrt((sim.Fighters[0].X - p.X) * (sim.Fighters[0].X - p.X) + (sim.Fighters[0].Y - p.Y) * (sim.Fighters[0].Y - p.Y));
                Assert.GreaterOrEqual(d, p.Radius + sim.Fighters[0].Size * 0.8f - 1e-3f, "không chạy xuyên cột");
            }
        }

        [Test]
        public void Lava_TelegraphedPool_BurnsWhoStays()
        {
            DuelSimulation sim = Sim(DuelHazard.Lava);
            DuelStrike warn = null;
            for (int i = 0; i < 30 * 6 && warn == null; i++)
            {
                Run(sim, sim.Config.TickSeconds);
                foreach (DuelStrike s in sim.Strikes) if (s.Kind == DuelStrikeKind.Hazard && !s.Done) warn = s;
            }
            Assert.IsNotNull(warn);
            Assert.AreEqual(-1, warn.Owner, "luật bãi trúng cả 2 bên");
            Assert.AreEqual(DuelHazard.Lava, warn.Hazard);
            Assert.Greater(warn.Delay, 0.5f, "báo trước đủ lâu để chạy");
            Put(sim, 0, warn.Zone.X, warn.Zone.Y);
            float hp = sim.Fighters[0].Body.Hp;
            List<DuelEvent> ev = Run(sim, warn.Delay + 1.5f, s => default);
            Assert.IsTrue(ev.Exists(e => e.Kind == HuntEventKind.Hazard && e.Value == (int)DuelHazard.Lava));
            Assert.IsTrue(new List<DuelPatch>(sim.Patches).Exists(x => x.Kind == DuelHazard.Lava), "vũng dung nham còn cháy");
            Assert.Less(sim.Fighters[0].Body.Hp, hp - sim.Fighters[0].Body.MaxHp * 0.05f, "đứng lì trong vũng thì bỏng");
        }

        [Test]
        public void Swamp_SlowsRunning()
        {
            float Ran(bool bog)
            {
                DuelSimulation sim = Sim(DuelHazard.Swamp);
                DuelPatch b = null;
                foreach (DuelPatch p in sim.Patches) if (p.Kind == DuelHazard.Swamp && p.Radius > 1f) b = p;
                Assert.IsNotNull(b);
                float x0 = bog ? b.X - 0.4f : 3.5f, y0 = bog ? b.Y : -3.5f;
                Put(sim, 0, x0, y0);
                Put(sim, 1, 3.5f, 3.5f);
                Run(sim, 0.4f);   // bé tự chạy tới đối thủ
                float dx = sim.Fighters[0].X - x0, dy = sim.Fighters[0].Y - y0;
                return (float)Math.Sqrt(dx * dx + dy * dy);
            }
            Assert.Less(Ran(true), Ran(false) * 0.8f, "trong bùn chạy chậm hẳn");
        }

        [Test]
        public void Ice_KeepsSlidingAfterASwipe()
        {
            float Slide(DuelHazard hz)
            {
                DuelSimulation sim = Sim(hz);
                Put(sim, 0, -2.5f, -2f);
                Put(sim, 1, -2.5f, 2.5f);
                Run(sim, sim.Config.TickSeconds, s => DuelCommand.Roll(1f, 0f));
                for (int i = 0; i < 30 && sim.Fighters[0].Body.Rolling; i++) Run(sim, sim.Config.TickSeconds);
                sim.Fighters[0].Body.HurtLeft = 0.4f;   // khựng tại chỗ: chỉ còn đà trượt
                float x = sim.Fighters[0].X;
                Run(sim, 0.3f);
                return sim.Fighters[0].X - x;
            }
            Assert.Greater(Slide(DuelHazard.Ice), 0.25f, "trên băng lướt xong còn trượt");
            Assert.Less(Slide(DuelHazard.None), 0.05f);
        }

        [Test]
        public void Quicksand_PullsTowardCenter()
        {
            DuelSimulation sim = Sim(DuelHazard.Quicksand);
            DuelPatch pit = null;
            for (int i = 0; i < 30 * 6 && pit == null; i++)
            {
                Run(sim, sim.Config.TickSeconds);
                foreach (DuelPatch p in sim.Patches) if (p.Kind == DuelHazard.Quicksand) pit = p;
            }
            Assert.IsNotNull(pit);
            Run(sim, pit.Warn + 0.05f);
            Put(sim, 0, pit.X + 0.8f, pit.Y);
            Put(sim, 1, pit.X + 4f, pit.Y + 4f);
            sim.Fighters[0].Body.MoveX = 0f;
            Run(sim, 0.5f);
            float d = (float)Math.Sqrt((sim.Fighters[0].X - pit.X) * (sim.Fighters[0].X - pit.X) + (sim.Fighters[0].Y - pit.Y) * (sim.Fighters[0].Y - pit.Y));
            Assert.Less(d, 0.7f, "cát lún hút vào tâm");
        }

        [Test]
        public void Darkness_LampsGiveBonus()
        {
            DuelSimulation sim = Sim(DuelHazard.Darkness);
            DuelPatch lamp = new List<DuelPatch>(sim.Patches).Find(p => p.Kind == DuelHazard.Darkness);
            Assert.IsNotNull(lamp);
            Put(sim, 0, lamp.X, lamp.Y);
            Assert.AreEqual(sim.Config.Hazards.LampBonus, sim.LightBonusOf(0), 1e-4f);
            Put(sim, 0, 0f, -4f);
            Assert.AreEqual(1f, sim.LightBonusOf(0));
        }

        [Test]
        public void Lightning_StrikesBoth_HurtsAndStuns()
        {
            DuelSimulation sim = Sim(DuelHazard.Lightning);
            var bolts = new List<DuelStrike>();
            for (int i = 0; i < 30 * 6 && bolts.Count == 0; i++)
            {
                Run(sim, sim.Config.TickSeconds);
                foreach (DuelStrike s in sim.Strikes) if (s.Kind == DuelStrikeKind.Hazard && !s.Done) bolts.Add(s);
            }
            Assert.AreEqual(2, bolts.Count, "sét đánh vào chỗ cả 2 bên");
            float hp = sim.Fighters[1].Body.Hp;
            bool stunned = false;
            for (int i = 0; i < 60 && !stunned; i++)
            {
                Put(sim, 1, bolts[1].Zone.X, bolts[1].Zone.Y);
                Run(sim, sim.Config.TickSeconds);
                stunned = sim.Fighters[1].Stunned;
            }
            Assert.IsTrue(stunned, "dính sét thì choáng");
            Assert.Less(sim.Fighters[1].Body.Hp, hp - sim.Fighters[1].Body.MaxHp * 0.05f);
        }

        [TestCase(DuelHazard.Spores)]
        [TestCase(DuelHazard.Wind)]
        [TestCase(DuelHazard.Lava)]
        [TestCase(DuelHazard.Quicksand)]
        [TestCase(DuelHazard.Lightning)]
        [TestCase(DuelHazard.Ice)]
        public void SameSeed_SameHazards(DuelHazard hz)
        {
            string Play()
            {
                DuelSimulation sim = Sim(hz, 21);
                var a = new BotController(0.6f, 1);
                var b = new BotController(0.6f, 2);
                for (int i = 0; i < 30 * 40 && !sim.IsOver; i++)
                {
                    sim.Apply(0, a.Think(sim, 0));
                    sim.Apply(1, b.Think(sim, 1));
                    sim.Step();
                }
                return $"{sim.Outcome} {sim.Fighters[0].Body.Hp:R} {sim.Fighters[1].Body.Hp:R} {sim.Patches.Count}";
            }
            Assert.AreEqual(Play(), Play());
        }

        [Test]
        public void SkilledBot_StepsOutOfLava_MoreThanClumsyBot()
        {
            float Burned(float skill)
            {
                float total = 0f;
                for (ulong seed = 1; seed <= 8; seed++)
                {
                    DuelSimulation sim = Sim(DuelHazard.Lava, seed);
                    var a = new BotController(skill, seed * 3);
                    var b = new BotController(0.5f, seed * 5);
                    for (int i = 0; i < 30 * 40 && !sim.IsOver; i++)
                    {
                        sim.Apply(0, a.Think(sim, 0));
                        sim.Apply(1, b.Think(sim, 1));
                        sim.Step();
                        foreach (DuelEvent e in sim.Events)
                            if (e.Kind == HuntEventKind.PetHurt && e.Side == 0 && e.Target == -1) total += e.Amount;
                    }
                }
                return total;
            }
            Assert.Less(Burned(0.95f), Burned(0.05f), "bot giỏi chạy khỏi dung nham");
        }
    }
}
