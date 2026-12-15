using System;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using PawAI.Garden;
using PawAI.Garden.Scenery;

namespace PawAI.Tests
{
    /// <summary>Cảnh tuyến đi dạo: dựng được, không món nào chắn đường / nằm dưới nước, lưới vừa sức máy, bé không đâm vào vật cản.</summary>
    public class WalkSceneryTests
    {
        private static WalkScene _scene;
        private static long _ms;

        private static WalkScene Scene
        {
            get
            {
                if (_scene != null) return _scene;
                var sw = Stopwatch.StartNew();
                _scene = WalkScenery.Build(WalkMap.For(WalkRoute.HillsAndStream));
                _ms = sw.ElapsedMilliseconds;
                return _scene;
            }
        }

        [Test]
        public void BuildsWithinBudget()
        {
            WalkScene s = Scene;
            int ground = s.Ground.Sum(g => g.VertexCount), grassNear = s.Grass.Sum(g => g.Near.VertexCount), grassFar = s.Grass.Sum(g => g.Far.VertexCount);
            int trees = s.Items.Count(i => i.Kind == PropKind.Tree), far = s.Items.Count(i => i.Kind == PropKind.FarTree);
            TestContext.Out.WriteLine($"dựng {_ms} ms; đất {s.Ground.Count} ô {ground} đỉnh + xa {s.FarGround.VertexCount}; suối {s.Stream.VertexCount}, ao {s.Pond.VertexCount}; " +
                                      $"công trình {s.Structures.VertexCount}; món {s.Items.Count} (cây {trees}, cây xa {far}); cỏ {s.Grass.Count} khúc {grassNear}/{grassFar} đỉnh; vật cản {s.Blockers.Count}");
            Assert.That(_ms, Is.LessThan(20000));
            foreach (MeshData g in s.Ground) Assert.That(g.VertexCount, Is.LessThan(60000));
            foreach (GrassField.Chunk c in s.Grass) Assert.That(c.Near.VertexCount, Is.LessThan(60000));
            Assert.That(trees, Is.InRange(90, 220));
            Assert.That(far, Is.GreaterThan(150));
            Assert.That(s.Seats.Count, Is.EqualTo(2));
            Assert.That(s.Signs.Count, Is.EqualTo(2));
            Assert.That(s.Stream.VertexCount, Is.GreaterThan(1000));
        }

        [Test]
        public void NothingStandsOnThePathOrInTheWater()
        {
            WalkMap m = Scene.Map;
            foreach (SceneryItem it in Scene.Items)
            {
                var q = new Vector2(it.Pos.X, it.Pos.Z);
                float dp = m.PathDistance(q.X, q.Y, 30f);
                switch (it.Kind)
                {
                    case PropKind.Tree:
                        Assert.That(dp, Is.GreaterThan(2.4f), $"cây {it.Tree} sát đường ở {q}");
                        Assert.That(m.Water(q.X, q.Y, out _), Is.False);
                        break;
                    case PropKind.FarTree:
                        Assert.That(dp, Is.GreaterThan(12f));
                        break;
                    case PropKind.Rock:
                    case PropKind.Bush:
                        Assert.That(dp, Is.GreaterThan(0.9f), $"{it.Kind} {it.Size} chắn đường ở {q}");
                        break;
                    case PropKind.Flower:
                    case PropKind.Mushroom:
                        Assert.That(dp, Is.GreaterThan(0.8f));
                        Assert.That(m.Water(q.X, q.Y, out _), Is.False, $"{it.Kind} dưới nước ở {q}");
                        break;
                    case PropKind.LilyPad:
                        Assert.That(m.Water(q.X, q.Y, out _), Is.True);
                        break;
                }
            }
        }

        [Test]
        public void ThePathItselfIsFreeOfBlockers()
        {
            WalkMap m = Scene.Map;
            foreach (WalkEdge e in m.Edges)
                for (float s = 0f; s < e.Length; s += 0.5f)
                {
                    Vector2 p = e.Point(s);
                    Assert.That(Scene.Blocked(p, 0f), Is.False, $"{e.Name} bị chắn ở {p}");
                }
            foreach (WalkSpot p in m.Spots)
                Assert.That(Scene.Blocked(p.At, 0f), Is.False, $"góc {p.Kind} bị chắn");
        }

        [Test]
        public void BenchSeatsSitAboveTheGround()
        {
            foreach (var kv in Scene.Seats)
            {
                float g = Scene.HeightAt(kv.Value.X, kv.Value.Z);
                Assert.That(kv.Value.Y - g, Is.InRange(0.35f, 0.6f));
            }
        }

        [Test]
        public void LanternsLineThePathAndGlowAboveTheGround()
        {
            Assert.That(Scene.Lamps.Count, Is.GreaterThanOrEqualTo(6), "đủ đèn lồng để tối còn thấy đường");
            foreach (var l in Scene.Lamps)
            {
                float g = Scene.HeightAt(l.X, l.Z);
                Assert.That(l.Y - g, Is.InRange(1.5f, 1.8f), "hộp đèn ở đầu cột");
                Assert.That(Scene.Map.PathDistance(l.X, l.Z, 30f), Is.InRange(0.9f, 3f), "đèn đứng sát mép đường mòn");
            }
        }

        [Test]
        public void WalksWithSceneryBlockersStillFinish()
        {
            for (int seed = 1; seed <= 20; seed++)
            {
                var r = new WalkRunner(Scene.Map, new WalkRunnerConfig { Seed = seed }) { Blocked = p => Scene.Blocked(p) };
                float t = 0f;
                int k = 0;
                while (!r.Done && t < 1200f)
                {
                    r.Tick(1f / 30f);
                    t += 1f / 30f;
                    // chạm đúp mỗi 40 giây (người chơi chạm liên tục thì chuyến dài ra theo ý họ, không phải lỗi)
                    if (++k % 1200 == 0) r.GoTo(r.Pos + new Vector2((seed % 3 - 1) * 9f, 6f));
                    if (r.Phase == WalkPhase.Approach) Assert.That(Scene.Blocked(r.Pos, 0f), Is.False, $"seed {seed} đâm vào vật cản ở {r.Pos}");
                }
                Assert.That(r.Done, Is.True, $"seed {seed}: {r.Phase} edge {r.Edge} s {r.S:F1} pos {r.Pos} t {t:F0}");
            }
        }
    }
}
