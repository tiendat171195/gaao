using System;
using NUnit.Framework;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Bãi săn theo hình từng chương: mép không tròn, đá / nấm / gốc cây chặn đường, nước cạn làm chậm (Hồ Sương).</summary>
    public class HuntArenaTests
    {
        private const float R = 6f;

        [Test]
        public void ChaptersOneToThreeHaveShapedEdges_OthersStayRound()
        {
            for (int region = 0; region < 3; region++)
            {
                HuntArena a = HuntArena.For(region, R);
                Assert.Greater(a.MaxEdge - a.MinEdge, 0.4f, $"chương {region + 1}: mép không còn là vòng tròn");
                Assert.GreaterOrEqual(a.MinEdge, 0.85f * R, $"chương {region + 1}: không hẹp quá");
                Assert.LessOrEqual(a.MaxEdge, 1.25f * R, $"chương {region + 1}: không rộng quá");
                Assert.GreaterOrEqual(a.Obstacles.Count, 3, $"chương {region + 1}: có vật cản");
            }
            HuntArena round = HuntArena.For(4, R);
            Assert.AreEqual(R, round.MinEdge, 1e-3f);
            Assert.AreEqual(R, round.MaxEdge, 1e-3f);
            Assert.AreEqual(0, round.Obstacles.Count);
            Assert.IsFalse(round.Shallow);
            Assert.AreEqual(1f, round.SpeedAt(1f, 2f));
        }

        [Test]
        public void StartSpotsWardAndEntryLanesStayClear()
        {
            for (int region = 0; region < 3; region++)
            {
                HuntArena a = HuntArena.For(region, R);
                Assert.IsFalse(a.HitsObstacle(0f, -0.5f, 1.2f), "chỗ bé đứng đầu trận");
                Assert.IsFalse(a.HitsObstacle(0f, -0.9f, 1.2f), "chỗ bé đứng màn giữ tổ");
                Assert.IsFalse(a.HitsObstacle(0f, 0.4f, 1.2f), "tổ chim");
                for (float x = -a.MaxEdge; x <= a.MaxEdge; x += 0.25f)
                    Assert.IsFalse(a.HitsObstacle(x, 0f, 0.9f), $"lối quái vào 2 bên (x = {x})");
                foreach (ArenaObstacle o in a.Obstacles)
                {
                    Assert.IsTrue(a.Inside(o.X, o.Y, o.Radius + 0.6f), "vật cản nằm trong bãi, chừa lối đi vòng phía ngoài");
                    foreach (ArenaObstacle p in a.Obstacles)
                        if (!p.Equals(o))
                            Assert.Greater(Math.Sqrt((o.X - p.X) * (o.X - p.X) + (o.Y - p.Y) * (o.Y - p.Y)), o.Radius + p.Radius + 1.2f, "giữa 2 vật cản vẫn lách qua được");
                }
            }
        }

        [Test]
        public void ClampPushesOutOfRocksOnlyForWalkers()
        {
            HuntArena a = HuntArena.For(0, R);
            ArenaObstacle o = a.Obstacles[0];
            float x = o.X + 0.1f, y = o.Y;
            a.Clamp(ref x, ref y, 0.4f, solid: false);
            Assert.AreEqual(o.X + 0.1f, x, 1e-4f, "bay: không bị đá chặn");
            a.Clamp(ref x, ref y, 0.4f);
            Assert.IsFalse(a.HitsObstacle(x, y, 0.39f), "đi bộ: bị đẩy ra khỏi đá");
            float fx = 30f, fy = 2f;
            a.Clamp(ref fx, ref fy, 0.4f);
            Assert.IsTrue(a.Inside(fx, fy, 0.39f), "ra ngoài mép thì kéo vào");
        }

        [Test]
        public void WalkersFindTheirWayAroundEveryObstacle()
        {
            for (int region = 0; region < 3; region++)
            {
                HuntArena a = HuntArena.For(region, R);
                foreach (ArenaObstacle o in a.Obstacles)
                    for (int k = 0; k < 8; k++)
                    {
                        double ang = k * Math.PI / 4.0;
                        float size = 0.45f, far = o.Radius + 1.6f;
                        float x = o.X + (float)Math.Cos(ang) * far, y = o.Y + (float)Math.Sin(ang) * far;
                        float tx = o.X - (float)Math.Cos(ang) * far, ty = o.Y - (float)Math.Sin(ang) * far;
                        a.Clamp(ref x, ref y, size);
                        a.Clamp(ref tx, ref ty, size);
                        float prefer = k % 2 == 0 ? 1f : -1f;
                        bool reached = false;
                        for (int step = 0; step < 300 && !reached; step++)
                        {
                            float dx = tx - x, dy = ty - y, d = (float)Math.Sqrt(dx * dx + dy * dy);
                            if (d < 0.3f)
                            {
                                reached = true;
                                break;
                            }
                            dx /= d;
                            dy /= d;
                            a.Avoid(x, y, size, ref dx, ref dy, prefer);
                            x += dx * 0.05f;
                            y += dy * 0.05f;
                            a.Clamp(ref x, ref y, size);
                            Assert.IsFalse(a.HitsObstacle(x, y, size - 0.01f), "không đi xuyên vật cản");
                        }
                        Assert.IsTrue(reached, $"chương {region + 1}: đi vòng qua vật cản ở ({o.X:0.0}, {o.Y:0.0}) từ hướng {k}");
                    }
            }
        }

        [Test]
        public void ChargeLineStopsAtTheFirstRock()
        {
            HuntArena a = HuntArena.For(0, R);
            ArenaObstacle o = a.Obstacles[0];
            float sx = o.X + 3f, sy = o.Y;   // đứng bên phải tảng đá, lao sang trái
            float solid = a.Chord(sx, sy, -1f, 0f, 0.5f);
            float air = a.Chord(sx, sy, -1f, 0f, 0.5f, solid: false);
            Assert.AreEqual(3f - o.Radius - 0.5f, solid, 0.1f, "lao húc dừng ở đá");
            Assert.Greater(air, solid + 1f, "bay thì qua đá tới tận mép bãi");
        }

        [Test]
        public void ShallowWaterSlowsWalkingButNotOnSandbars()
        {
            HuntArena lake = HuntArena.For(2, R);
            Assert.IsTrue(lake.Shallow);
            Assert.AreEqual(HuntArena.WaterSpeed, lake.SpeedAt(0f, 3.6f), 1e-3f, "giữa nước cạn");
            foreach (ArenaSandbar b in lake.Sandbars)
                Assert.AreEqual(1f, lake.SpeedAt(b.X, b.Y), 1e-3f, "trên doi cát: đi như đất");
            Assert.GreaterOrEqual(HuntArena.WaterSpeed, 0.75f, "chậm một chút thôi, vẫn né kịp");
            Assert.AreEqual(1f, HuntArena.For(0, R).SpeedAt(0f, 3.6f), "chương 1 không có nước");
        }

        [Test]
        public void HunterWadesSlowerInTheLakeAndCannotWalkThroughRocks()
        {
            float Moved(int region, float x, float y, float mx, float my, float seconds, out HuntSimulation sim)
            {
                HuntPlan plan = HuntPlan.Create(region, 1, false, StatsRules.Compute(EvolutionStage.Baby, AdultForm.None, 1f, new StatsConfig()));
                sim = new HuntSimulation(plan, new HunterStats { Hp = 1000f, Atk = 10f, Def = 10f, Spd = 10f }, 3);
                sim.Hunter.X = x;
                sim.Hunter.Y = y;
                sim.MoveTo(x + mx * 4f, y + my * 4f);
                int steps = (int)(seconds / sim.Config.TickSeconds);
                for (int i = 0; i < steps; i++) sim.Step();
                return (float)Math.Sqrt((sim.Hunter.X - x) * (sim.Hunter.X - x) + (sim.Hunter.Y - y) * (sim.Hunter.Y - y));
            }
            float dry = Moved(0, -2f, 3.6f, 1f, 0f, 0.4f, out _);
            float wet = Moved(2, -1.5f, 3.6f, 1f, 0f, 0.4f, out _);
            Assert.Less(wet, dry * 0.9f, "lội nước chậm hơn");
            Assert.Greater(wet, dry * 0.7f, "nhưng chỉ chậm một chút");

            ArenaObstacle rock = HuntArena.For(0, R).Obstacles[0];
            Moved(0, rock.X + 2.5f, rock.Y, -1f, 0f, 2f, out HuntSimulation s);
            Assert.IsFalse(s.Arena.HitsObstacle(s.Hunter.X, s.Hunter.Y, s.Config.HunterSize - 0.02f), "bé không đi xuyên đá");
        }

        /// <summary>Đánh cả màn bằng bot: quái đi đất không bao giờ kẹt trong đá, và bãi có vật cản không làm trận khó hẳn lên so với bãi tròn.</summary>
        [Test]
        public void ShapedArenasStayFairAndNobodyWalksInsideRocks()
        {
            var cfg = new StatsConfig();
            var adv = new AdventureConfig();
            for (int region = 0; region < 3; region++)
            {
                PetStats reference = StatsRules.Compute((EvolutionStage)region, AdultForm.None, 1f, cfg);
                int number = 3;
                float f = adv.StageFactors[number - 1];
                reference.Hp *= f;
                reference.Atk *= f;
                reference.Def *= f;
                reference.Spd *= f;
                var hs = HunterStats.From(StatsRules.Compute((EvolutionStage)region, AdultForm.None, 1f, cfg));
                var kit = new BattleKit(region == 0 ? BattleElement.None : BattleElement.Fire, region);
                int shaped = 0, round = 0;
                for (int i = 0; i < 8; i++)
                {
                    HuntPlan p1 = HuntPlan.Create(region, number, false, reference);
                    var sim = new HuntSimulation(p1, hs, (ulong)(300 + i), null, kit);
                    var bot = new HuntPathBot(0.5f, (ulong)i);
                    float dt = sim.Config.TickSeconds;
                    while (sim.Outcome == HuntOutcome.None)
                    {
                        bot.Act(sim, dt);
                        sim.Step();
                        foreach (HuntMonster m in sim.Monsters)
                            if (m.IsAlive && m.Entered && !m.Flying && m.Phase != MonsterPhase.Act)
                                Assert.IsFalse(sim.Arena.HitsObstacle(m.X, m.Y, m.Size * 0.75f), $"{m.Kind} kẹt trong vật cản (chương {region + 1}, {m.Phase} {m.PhaseT:0.00}, {m.X:0.00}, {m.Y:0.00})");
                        if (!sim.Hunter.OnPath && !sim.Hunter.Dashing)
                            Assert.IsFalse(sim.Arena.HitsObstacle(sim.Hunter.X, sim.Hunter.Y, sim.Config.HunterSize * 0.75f), $"bé kẹt trong vật cản (chương {region + 1}, {sim.Hunter.Action}, {sim.Hunter.X:0.00}, {sim.Hunter.Y:0.00})");
                    }
                    if (sim.Outcome == HuntOutcome.Won) shaped++;

                    HuntPlan p2 = HuntPlan.Create(region, number, false, reference);
                    p2.Region = 7;   // cùng quái, bãi tròn trơn
                    if (HuntPathBot.Play(new HuntSimulation(p2, hs, (ulong)(300 + i), null, kit), new HuntPathBot(0.5f, (ulong)i), out _) == HuntOutcome.Won) round++;
                }
                TestContext.WriteLine($"chương {region + 1}: thắng {shaped}/8 trên bãi mới, {round}/8 trên bãi tròn");
                Assert.GreaterOrEqual(shaped, round - 2, $"chương {region + 1}: bãi mới không khó hẳn lên");
                Assert.GreaterOrEqual(shaped, 5, $"chương {region + 1}: đúng giai đoạn vẫn qua được màn giữa");
            }
        }
    }
}
