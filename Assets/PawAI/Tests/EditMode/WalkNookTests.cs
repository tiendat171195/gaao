using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using PawAI.Garden;
using PawAI.Garden.Scenery;

namespace PawAI.Tests
{
    /// <summary>"Chốn nhỏ" trên đường đi dạo (23/12): chỗ ẩn, lối vào, thung lũng nhìn từ mỏm đá và phần tính của việc nhỏ ở đó.</summary>
    public sealed class WalkNookTests
    {
        private static WalkMap Map => WalkMap.For(WalkRoute.HillsAndStream);

        [Test]
        public void EightNooks_EachWithItsOwnNameActAndTrail()
        {
            WalkMap m = Map;
            Assert.That(m.Nooks.Count, Is.EqualTo(Enum.GetValues(typeof(NookAct)).Length));
            Assert.That(m.Nooks.Select(k => k.Name).Distinct().Count(), Is.EqualTo(m.Nooks.Count));
            foreach (WalkNook k in m.Nooks)
            {
                Assert.That(m.Nooks[k.Id], Is.SameAs(k), "Id lưu trong sổ = thứ tự trong danh sách");
                Assert.That((int)k.Act, Is.EqualTo(k.Id));
                Assert.That(k.Length, Is.InRange(5f, 18f), k.Name + ": lối vào ngắn, đi vài giây là tới");
                Assert.That(k.S, Is.InRange(4f, m.Edges[k.Edge].Length - 4f), k.Name + " không rẽ ngay ngã ba");
                Vector2 start = k.Point(0f, out _), end = k.Point(k.Length, out _);
                Assert.That(m.PathDistance(start.X, start.Y), Is.LessThan(1.2f), k.Name + ": lối rẽ bắt đầu ở mép đường mòn");
                Assert.That(Vector2.Distance(end, k.Stand), Is.LessThan(0.05f), k.Name);
                Assert.That(Vector2.Distance(k.Stand, k.At), k.Act == NookAct.Swing ? Is.InRange(1.2f, 1.6f) : Is.LessThan(0.05f), k.Name + ": bé đứng ngay chỗ ngồi, riêng xích đu thì đứng sau ván rồi nhảy lên");
                Assert.That(m.PathDistance(k.At.X, k.At.Y), Is.GreaterThan(3.5f), k.Name + ": khuất khỏi đường mòn");
                NookFrame f = WalkNookProps.Frame(k.Act);
                Assert.That(f.Dist, Is.InRange(2f, 4.5f));
                Assert.That(f.Height, Is.InRange(0.6f, 2.6f));
            }
        }

        [Test]
        public void TrailsAreWalkable_NoWaterNoSteps()
        {
            WalkMap m = Map;
            foreach (WalkNook k in m.Nooks)
            {
                float last = float.NaN;
                for (float s = 0f; s <= k.Length; s += 0.25f)
                {
                    Vector2 q = k.Point(s, out _);
                    float y = m.FootY(q.X, q.Y);
                    if (m.Water(q.X, q.Y, out float surface)) Assert.That(y, Is.GreaterThan(surface), k.Name + ": chỉ qua nước trên cầu");
                    if (!float.IsNaN(last)) Assert.That(Math.Abs(y - last), Is.LessThan(0.3f), k.Name + " @" + s + ": không có bậc hụt chân");
                    last = y;
                }
            }
        }

        [Test]
        public void ValleyIsSeenFromTheLookout()
        {
            WalkMap m = Map;
            WalkNook k = m.Nooks[(int)NookAct.Cairn];
            Assert.That(Vector2.Distance(k.At, WalkValley.Seat), Is.LessThan(0.01f), "thung lũng tính theo đúng chỗ ngồi ở mỏm đá");
            Assert.That(Vector2.Dot(Vector2.Normalize(k.Look - k.At), WalkValley.Dir), Is.GreaterThan(0.99f));
            float eye = m.Height(k.At.X, k.At.Y) + 2f;
            Vector2 lake = WalkValley.At(WalkValley.LakeU, 0f);
            Assert.That(m.Raw(lake.X, lake.Y), Is.LessThan(WalkValley.LakeLevel - 0.6f), "lòng hồ sâu");
            Assert.That(eye - WalkValley.LakeLevel, Is.GreaterThan(6f), "nhìn từ trên cao xuống");
            for (float u = 6f; u < WalkValley.LakeU; u += 1f)   // đường nhìn tới giữa hồ không bị đất che
            {
                Vector2 q = WalkValley.At(u, 0f);
                float line = eye + (WalkValley.LakeLevel - eye) * (u / WalkValley.LakeU);
                Assert.That(m.Height(q.X, q.Y), Is.LessThan(line), "đất che hồ ở cách " + u + " m");
            }
            foreach (WalkEdge e in m.Edges)
                foreach (Vector2 p in e.Points) Assert.That(WalkValley.Lake(WalkValley.Of(p.X, p.Y).X, WalkValley.Of(p.X, p.Y).Y), Is.GreaterThan(1.5f), "đường mòn không chạm hồ");
        }

        [Test]
        public void ValleyMeshes_FitTheHillsAround()
        {
            WalkScene s = WalkScenery.Build(Map);
            Assert.That(s.Vista.Select(x => x.Name), Is.EquivalentTo(new[] { "WalkValley", "WalkLake", "WalkTerraces", "WalkVillage" }));
            Assert.That(s.Smoke.Count, Is.EqualTo(3), "3 mái nhà, 3 ống khói");
            foreach (MeshData d in s.Vista)
            {
                Assert.That(d.IsEmpty, Is.False, d.Name);
                foreach (Vector3 p in d.Pos) Assert.That(float.IsNaN(p.X + p.Y + p.Z), Is.False, d.Name);
            }
            // mép lưới dày trùng lưới đồi xa: không hở khe
            MeshData far = s.FarGround, valley = s.Vista.First(x => x.Name == "WalkValley");
            var ring = far.Pos.Where(p => Math.Abs(p.X - WalkValley.X0) < 0.01f && p.Z >= WalkValley.Z0 && p.Z <= WalkValley.Z1).ToList();
            Assert.That(ring, Is.Not.Empty);
            foreach (Vector3 p in ring)
            {
                Vector3 near = valley.Pos.OrderBy(q => (q.X - p.X) * (q.X - p.X) + (q.Z - p.Z) * (q.Z - p.Z)).First();
                Assert.That(Math.Abs(near.Y - p.Y), Is.LessThan(0.02f));
            }
            Assert.That(s.Vista.Sum(x => x.VertexCount), Is.LessThan(26000), "cảnh xa không nặng hơn 1 ô cỏ");
        }

        [Test]
        public void Swing_GrowsWithPushes_NeverTooHigh_AndSettles()
        {
            var s = new SwingMotion(2.4f);
            for (int i = 0; i < 30; i++) s.Step(1f / 30f);
            float first = s.Amplitude;
            for (int k = 0; k < 40; k++)
            {
                s.Push();
                for (int i = 0; i < 20; i++)
                {
                    s.Step(1f / 30f);
                    Assert.That(Math.Abs(s.Angle), Is.LessThan(SwingMotion.MaxAngle + 0.03f), "không đu quá cao");
                }
            }
            Assert.That(s.Amplitude, Is.GreaterThan(first + 0.2f));
            for (int i = 0; i < 30 * 90; i++) s.Step(1f / 30f);
            Assert.That(s.Amplitude, Is.LessThan(0.12f), "thôi đẩy thì đu chậm dần");
            Assert.That(s.Period, Is.InRange(2.5f, 4f));
        }

        [Test]
        public void Swing_PushAlwaysHelps()
        {
            for (int wait = 0; wait < 40; wait++)
            {
                var s = new SwingMotion(2.4f);
                s.Push();
                for (int i = 0; i < wait * 2; i++) s.Step(1f / 30f);
                float before = s.Amplitude;
                float fit = s.Push();
                Assert.That(s.Amplitude, Is.GreaterThanOrEqualTo(Math.Min(before, SwingMotion.MaxAngle) - 1e-3f), "đẩy lệch nhịp cũng không hãm xích đu");
                Assert.That(fit, Is.InRange(0f, 1f));
            }
        }

        [Test]
        public void Breath_InHoldOutRest_OutIsLonger()
        {
            var b = new BreathGuide();
            var seen = new List<BreathStep> { b.Step };
            float t = 0f, max = 0f;
            while (b.Breaths < BreathGuide.Enough && t < 120f)
            {
                if (b.Tick(0.05f)) seen.Add(b.Step);
                t += 0.05f;
                Assert.That(b.Open, Is.InRange(0f, 1f));
                max = Math.Max(max, b.Open);
            }
            Assert.That(max, Is.EqualTo(1f).Within(1e-3f));
            Assert.That(t, Is.EqualTo(BreathGuide.Cycle * BreathGuide.Enough).Within(0.2f));
            Assert.That(seen.Take(5), Is.EqualTo(new[] { BreathStep.In, BreathStep.Hold, BreathStep.Out, BreathStep.Rest, BreathStep.In }));
            Assert.That(BreathGuide.OutTime, Is.GreaterThan(BreathGuide.InTime));
        }

        [Test]
        public void LeafBoat_StaysOnThePond_AndReachesLotus()
        {
            WalkMap m = Map;
            var lotus = new List<Vector2>();
            for (int i = 0; i < WalkNookProps.LotusCount; i++)
            {
                Vector2 q = WalkNookProps.LotusAt(m, i);
                Assert.That(Vector2.Distance(q, m.PondCenter), Is.LessThan(m.PondRadius), "sen mọc trong ao");
                lotus.Add(q);
            }
            Vector3 start = WalkNookProps.BoatAt(m);
            var boat = new LeafBoat(m, new Vector2(start.X, start.Z), 0f, lotus);
            var rnd = new Random(5);
            for (int i = 0; i < 30 * 180; i++)
            {
                if (i % 40 == 0)   // chạm sau lưng thuyền, đẩy về phía đóa sen chưa ghé gần nhất
                {
                    Vector2 goal = lotus.OrderBy(q => Vector2.Distance(q, boat.Pos) + (float)rnd.NextDouble() * 4f).First();
                    boat.Ripple(boat.Pos - Vector2.Normalize(goal - boat.Pos) * 0.6f);
                }
                boat.Step(1f / 30f, new Vector2(0.4f, 0.2f));
                Assert.That(Vector2.Distance(boat.Pos, m.PondCenter), Is.LessThan(m.PondRadius), "thuyền không trôi lên bờ");
                Assert.That(boat.Vel.Length(), Is.LessThan(1.2f));
            }
            Assert.That(boat.Visited, Is.GreaterThanOrEqualTo(WalkNookProps.LotusGoal));
        }

        [Test]
        public void Tunes_StayInThePlayableRange()
        {
            for (int i = 0; i < WalkNookProps.Chimes; i++) Assert.That(NookTunes.Chime(i), Is.InRange(0.5f, 2f));
            for (int i = 0; i < WalkNookProps.GlowCaps; i++) Assert.That(NookTunes.Glow(i), Is.InRange(0.5f, 2f));
            for (int i = 1; i < WalkNookProps.Chimes; i++) Assert.That(NookTunes.Chime(i), Is.GreaterThan(NookTunes.Chime(i - 1)), "ống ngắn dần thì cao dần");
        }
    }
}
