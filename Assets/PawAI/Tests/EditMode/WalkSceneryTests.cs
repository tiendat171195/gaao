using System;
using System.Diagnostics;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using PawAI.Core;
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
            int ground = s.Ground.Sum(g => g.VertexCount), grass = s.Grass.Sum(g => g.Count);
            int trees = s.Items.Count(i => i.Kind == PropKind.Tree), far = s.Items.Count(i => i.Kind == PropKind.FarTree);
            TestContext.Out.WriteLine($"dựng {_ms} ms; đất {s.Ground.Count} ô {ground} đỉnh + xa {s.FarGround.VertexCount}; suối {s.Stream.VertexCount}, ao {s.Pond.VertexCount}; " +
                                      $"công trình {s.Structures.Sum(m => m.VertexCount)}; món {s.Items.Count} (cây {trees}, cây xa {far}); cỏ {s.Grass.Count} khúc {grass} khóm; vật cản {s.Blockers.Count}");
            Assert.That(_ms, Is.LessThan(20000));
            foreach (MeshData g in s.Ground) Assert.That(g.VertexCount, Is.LessThan(60000));
            Assert.That(trees, Is.InRange(200, 420));
            Assert.That(far, Is.GreaterThan(150));
            Assert.That(s.Seats.Count, Is.EqualTo(2));
            Assert.That(s.Signs.Count, Is.EqualTo(2));
            Assert.That(s.Stream.VertexCount, Is.GreaterThan(1000));
        }

        [Test]
        public void ShoresSlopeGentlyIntoTheWater()
        {
            WalkMap m = Scene.Map;
            // suối + ao: đất đi xuống nước liền một mạch, không có bậc; đúng mép thì đất ngang mặt nước
            float len = m.StreamCum[m.StreamCum.Length - 1];
            int checkedAt = 0;
            for (float a = 12f; a < len - 12f; a += 1.7f)
            {
                Vector2 c = TerrainMath.PolylinePoint(m.Stream, a, out Vector2 dir), side = new Vector2(-dir.Y, dir.X);
                foreach (float sg in new[] { -1f, 1f })
                {
                    Vector2 q = c + side * sg * m.StreamHalfAt(a);
                    if (m.StreamDistance(q.X, q.Y, 5f, out float along) < m.StreamHalfAt(along) - 0.05f || Math.Abs(along - a) > 0.4f) continue;   // khúc cong: điểm này gần khúc khác hơn
                    for (int i = 0; i < 3; i++) q = c + side * sg * m.StreamEdge(q.X, q.Y, along);
                    if (m.Cliff(q.X, q.Y) > 0.02f) continue;
                    Assert.That(m.Height(q.X, q.Y), Is.EqualTo(m.StreamLevelAt(along)).Within(0.05f), $"mép suối ở {q}");
                    Vector2 shallow = q - side * sg * 0.1f;
                    Assert.That(m.StreamLevelAt(along) - m.Height(shallow.X, shallow.Y), Is.LessThan(0.1f), $"bậc sát mép suối ở {q}");
                    checkedAt++;
                }
            }
            Assert.That(checkedAt, Is.GreaterThan(60));
            for (int k = 0; k < 72; k++)
            {
                var d = new Vector2((float)Math.Cos(k * Math.PI / 36), (float)Math.Sin(k * Math.PI / 36));
                Vector2 near = m.PondCenter + d;
                float edge = m.PondEdge(near.X, near.Y);
                Assert.That(edge, Is.InRange(m.PondRadius, m.PondRadius + WalkMap.PondBay + 0.15f));
                Vector2 q = m.PondCenter + d * edge;
                Assert.That(m.Height(q.X, q.Y), Is.EqualTo(m.PondLevel).Within(0.03f), $"mép ao ở {q}");
            }
        }

        [Test]
        public void StreamSheetReachesBothBanksAndNeverTurnsIntoAFall()
        {
            WalkMap m = Scene.Map;
            foreach (Vector4 c in Scene.Stream.Col) Assert.That(c.Z, Is.InRange(0.05f, 1.15f), "nhanh quá thì shader vẽ cả khúc suối thành màn nước trắng đục");
            // 2 cột ngoài cùng của lưới nước phải nằm trên bờ, không thì lộ mép lưới giữa dòng
            int dry = 0, rim = 0;
            for (int i = 0; i < Scene.Stream.VertexCount; i++)
            {
                float across = Scene.Stream.Uv[i].Y;
                if (across > 0.001f && across < 0.999f) continue;
                rim++;
                Vector3 p = Scene.Stream.Pos[i];
                if (m.Height(p.X, p.Z) > p.Y) dry++;
            }
            Assert.That(rim, Is.GreaterThan(200));
            Assert.That(dry, Is.GreaterThan(rim * 0.97f));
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
                        Assert.That(dp, Is.GreaterThan(1.1f), $"cây {it.Tree} sát đường ở {q}");
                        Assert.That(m.Water(q.X, q.Y, out _), Is.False);
                        break;
                    case PropKind.FarTree:
                        Assert.That(dp, Is.GreaterThan(12f));
                        break;
                    case PropKind.Rock:
                    case PropKind.Bush:
                        Assert.That(dp, Is.GreaterThan(0.6f), $"{it.Kind} {it.Size} chắn đường ở {q}");
                        break;
                    case PropKind.Flower:
                    case PropKind.Mushroom:
                        Assert.That(dp, Is.GreaterThan(0.55f));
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
                Assert.That(Scene.Blocked(p.Stand, 0f), Is.False, $"góc {p.Kind} bị chắn");
        }

        [Test]
        public void BenchSeatsSitAboveTheGround()
        {
            foreach (var kv in Scene.Seats)
            {
                float g = Scene.HeightAt(kv.Value.At.X, kv.Value.At.Z);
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
    
        [Test]
        public void ModelSlotsReplaceCodeBuiltProps()
        {
            WalkScene code = Scene;
            Assert.That(code.Placements, Is.Empty, "không có file model thì không đặt chỗ model nào");
            WalkScene m = WalkScenery.Build(WalkMap.For(WalkRoute.HillsAndStream), WalkScenery.ModelSlots);
            foreach (string slot in WalkScenery.ModelSlots)
            {
                Assert.That(PropCatalog.Get(slot), Is.Not.Null, slot + " có ô trong PropCatalog");
                Assert.That(PropCatalog.Get(slot).Group, Is.EqualTo(PropGroup.Walk));
            }
            int n(string slot) => m.Placements.Count(p => p.Slot == slot);
            Assert.That(n("Walk_Bench"), Is.EqualTo(code.Seats.Count), "mỗi chỗ ngồi 1 ghế model");
            Assert.That(n("Walk_Signpost"), Is.EqualTo(code.Signs.Count), "mỗi ngã rẽ 1 biển model");
            Assert.That(n("Walk_Lantern"), Is.GreaterThan(0));
            Assert.That(n("Walk_Fence"), Is.GreaterThan(0));
            Assert.That(n("Walk_Lotus"), Is.EqualTo(WalkNookProps.LotusCount));
            // điểm ngồi, biển, đèn vẫn còn (bé ngồi / ngó / đèn sáng như bản code)
            Assert.That(m.Seats.Count, Is.EqualTo(code.Seats.Count));
            Assert.That(m.Signs.Count, Is.EqualTo(code.Signs.Count));
            Assert.That(m.Lamps.Count, Is.EqualTo(code.Lamps.Count));
            Assert.That(m.Structures.Sum(x => x.VertexCount), Is.LessThan(code.Structures.Sum(x => x.VertexCount)), "phần code thay bằng model thì không dựng nữa");
            foreach (WalkPlacement p in m.Placements)
            {
                Assert.That(float.IsNaN(p.Yaw) || float.IsNaN(p.Pos.Y), Is.False, p.Slot);
                if (p.Slot == "Walk_Fence") Assert.That(p.Length, Is.InRange(0.5f, 4f), "đoạn rào giãn vừa phải");
                else Assert.That(p.Length, Is.EqualTo(0f));
                if (p.Slot == "Walk_Lotus") continue;
                Assert.That(Math.Abs(p.Pos.Y - code.Map.Height(p.Pos.X, p.Pos.Z)), Is.LessThan(0.6f), p.Slot + " chân bám đất");
            }
            Assert.That(m.Placements.Select(p => p.Seed).Distinct().Count(), Is.EqualTo(m.Placements.Count));
        }

        [Test]
        public void YawHelpersMatchUnityConvention()
        {
            // mặt trước model nhìn −Z khi yaw 0; quay yaw θ: −Z → (−sin θ, −cos θ)
            foreach (Vector2 f in new[] { new Vector2(0, -1), new Vector2(1, 0), new Vector2(-1, 0), new Vector2(0, 1), Vector2.Normalize(new Vector2(1, 1)) })
            {
                double t = WalkPlacement.YawFacing(f) * Math.PI / 180.0;
                Assert.That(-Math.Sin(t), Is.EqualTo(f.X).Within(1e-4));
                Assert.That(-Math.Cos(t), Is.EqualTo(f.Y).Within(1e-4));
                double a = WalkPlacement.YawAlong(f) * Math.PI / 180.0;   // trục X: (cos θ, −sin θ)
                Assert.That(Math.Cos(a), Is.EqualTo(f.X).Within(1e-4));
                Assert.That(-Math.Sin(a), Is.EqualTo(f.Y).Within(1e-4));
            }
        }
}
}
