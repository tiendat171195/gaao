using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using PawAI.Garden;

namespace PawAI.Tests
{
    /// <summary>Tuyến "Đồi Cỏ và Suối": đồ thị khép kín về cổng, độ dài, góc nhỏ sát đường, đường không lội nước trừ chỗ qua suối.</summary>
    public class WalkRouteTests
    {
        private static WalkMap Map => WalkMap.For(WalkRoute.HillsAndStream);

        /// <summary>Mọi cách chọn ở 2 ngã rẽ: danh sách đoạn đi từ cổng về cổng.</summary>
        private static List<List<int>> AllLoops()
        {
            var result = new List<List<int>>();
            void Go(int node, List<int> sofar)
            {
                if (sofar.Count > 20) Assert.Fail("vòng lặp không về cổng");
                if (node == Map.Gate && sofar.Count > 0) { result.Add(new List<int>(sofar)); return; }
                WalkFork f = Map.ForkAt(node);
                IEnumerable<int> next = f != null ? f.Edges : new[] { node == Map.Gate ? 0 : Map.NextEdge(node) };
                foreach (int e in next)
                {
                    Assert.That(e, Is.GreaterThanOrEqualTo(0), "nút " + node + " cụt");
                    sofar.Add(e);
                    Go(Map.Edges[e].To, sofar);
                    sofar.RemoveAt(sofar.Count - 1);
                }
            }
            Go(Map.Gate, new List<int>());
            return result;
        }

        [Test]
        public void EveryForkCombinationLoopsBackToTheGate()
        {
            List<List<int>> loops = AllLoops();
            Assert.That(loops.Count, Is.EqualTo(4));
            foreach (List<int> loop in loops)
            {
                float len = 0f;
                int spots = 0;
                foreach (int e in loop)
                {
                    len += Map.Edges[e].Length;
                    foreach (WalkSpot s in Map.Spots) if (s.Edge == e) spots++;
                }
                TestContext.Out.WriteLine(string.Join("→", loop) + $"  {len:F0} m  {spots} góc");
                Assert.That(len, Is.InRange(330f, 460f), "độ dài vòng " + string.Join(",", loop));
                Assert.That(spots, Is.InRange(11, 17));
            }
        }

        [Test]
        public void ForksOfferTwoNamedBranchesFromTheSameNode()
        {
            Assert.That(Map.Forks.Count, Is.EqualTo(2));
            foreach (WalkFork f in Map.Forks)
            {
                Assert.That(f.Edges.Length, Is.EqualTo(2));
                Assert.That(f.Labels.Length, Is.EqualTo(2));
                foreach (int e in f.Edges) Assert.That(Map.Edges[e].From, Is.EqualTo(f.Node));
            }
        }

        [Test]
        public void SpotsSitBesideTheirPath()
        {
            foreach (WalkSpot s in Map.Spots)
            {
                Vector2 p = Map.Edges[s.Edge].Point(s.S);
                float d = Vector2.Distance(p, s.At);
                Assert.That(d, Is.LessThan(2f), s.Kind + " cách đường " + d);
                Assert.That(Vector2.Distance(s.At, s.Look), Is.InRange(1f, 18f), s.Kind + " nhìn");
                Assert.That(s.S, Is.InRange(1f, Map.Edges[s.Edge].Length - 1f), s.Kind + " sát đầu/cuối đoạn");
            }
            for (int i = 1; i < Map.Spots.Count; i++)
                if (Map.Spots[i].Edge == Map.Spots[i - 1].Edge)
                    Assert.That(Map.Spots[i].S - Map.Spots[i - 1].S, Is.GreaterThan(6f), "2 góc quá sát " + Map.Spots[i].Kind);
            Assert.That(Map.Spots.FindAll(s => s.Rest).Count, Is.EqualTo(2));
        }

        [Test]
        public void PathNeverWadesExceptAtTheCrossings()
        {
            int crossed = 0;
            foreach (WalkEdge e in Map.Edges)
                for (float s = 0f; s <= e.Length; s += 0.4f)
                {
                    Vector2 p = e.Point(s);
                    if (Map.OnCrossing(p)) { crossed++; Assert.That(Map.FootY(p.X, p.Y), Is.GreaterThan(SurfaceNear(p) + 0.03f), e.Name + " qua suối ướt chân"); continue; }
                    Assert.That(Map.Water(p.X, p.Y, out _), Is.False, $"{e.Name} lội nước ở {p}");
                }
            Assert.That(crossed, Is.GreaterThan(10));
        }

        private static float SurfaceNear(Vector2 p)
        {
            Map.StreamDistance(p.X, p.Y, 6f, out float along);
            return Map.StreamLevelAt(along);
        }

        [Test]
        public void StreamFlowsDownhillAndPondHoldsWater()
        {
            for (int i = 1; i < Map.StreamLevel.Length; i++) Assert.That(Map.StreamLevel[i], Is.LessThanOrEqualTo(Map.StreamLevel[i - 1] + 1e-4f));
            Assert.That(Map.Water(Map.PondCenter.X, Map.PondCenter.Y, out float y), Is.True);
            Assert.That(y, Is.EqualTo(Map.PondLevel));
            int wet = 0;
            for (int i = 0; i < Map.Stream.Count; i += 4)
                if (Map.Water(Map.Stream[i].X, Map.Stream[i].Y, out _)) wet++;
            Assert.That(wet, Is.GreaterThan(Map.Stream.Count / 4 - 2), "lòng suối có nước suốt dọc");
        }

        [Test]
        public void SlopesAlongThePathAreGentle()
        {
            float worst = 0f, top = float.MinValue;
            foreach (WalkEdge e in Map.Edges)
                for (float s = 0f; s + 1f <= e.Length; s += 1f)
                {
                    Vector2 a = e.Point(s), b = e.Point(s + 1f);
                    float sl = Math.Abs(Map.FootY(b.X, b.Y) - Map.FootY(a.X, a.Y));
                    worst = Math.Max(worst, sl);
                    top = Math.Max(top, Map.FootY(a.X, a.Y));
                }
            TestContext.Out.WriteLine($"dốc nhất {worst:F2} m/m, cao nhất {top:F1} m");
            Assert.That(worst, Is.LessThan(0.33f));
            Assert.That(top, Is.GreaterThan(5f), "đỉnh đồi phải cao để nhìn xuống thung lũng");
        }

        [Test]
        public void GateIsFlatAndRemainingLengthShrinksAlongTheWay()
        {
            Assert.That(Math.Abs(Map.Height(0f, 0f)), Is.LessThan(0.25f));
            float full = Map.RemainingLength(0, 0f, true), shortest = Map.RemainingLength(0, 0f, false);
            Assert.That(shortest, Is.LessThan(full));
            Assert.That(Map.RemainingLength(0, 30f, true), Is.EqualTo(full - 30f).Within(0.01f));
            Assert.That(Map.SpotsAhead(0, 0f), Is.InRange(11f, 17f));
        }
    }
}
