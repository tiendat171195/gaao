using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using PawAI.Garden;

namespace PawAI.Tests
{
    /// <summary>Bé tự đi trọn vòng "Đồi Cỏ và Suối": 4–8 phút, dừng ngắm 6–8 lần, ngã rẽ chờ rồi tự chọn, chạm/chạm đúp/ngồi nghỉ/xoa bé/về nhà.</summary>
    public class WalkRunnerTests
    {
        private static WalkMap Map => WalkMap.For(WalkRoute.HillsAndStream);
        private const float Dt = 1f / 30f;

        private static WalkRunner Run(int seed, Action<WalkRunner> each = null, float maxSeconds = 1200f)
        {
            var r = new WalkRunner(Map, new WalkRunnerConfig { Seed = seed });
            for (float t = 0f; t < maxSeconds && !r.Done; t += Dt)
            {
                r.Tick(Dt);
                each?.Invoke(r);
            }
            return r;
        }

        [Test]
        public void LeftAloneThePetWalksTheWholeLoopInFourToEightMinutes()
        {
            var minutes = new List<float>();
            var stops = new List<int>();
            for (int seed = 1; seed <= 200; seed++)
            {
                WalkRunner r = Run(seed);
                Assert.That(r.Done, Is.True, "seed " + seed + " chưa về tới nhà");
                Assert.That(r.Route.First(), Is.EqualTo(0));
                Assert.That(Map.Edges[r.Route.Last()].To, Is.EqualTo(Map.Gate));
                Assert.That(r.AutoChoices, Is.EqualTo(2));
                minutes.Add(r.Elapsed / 60f);
                stops.Add(r.Stops);
            }
            TestContext.Out.WriteLine($"phút: {minutes.Min():F1}–{minutes.Max():F1} (tb {minutes.Average():F1}); dừng: {stops.Min()}–{stops.Max()} (tb {stops.Average():F1})");
            Assert.That(minutes.Min(), Is.GreaterThanOrEqualTo(4f));
            Assert.That(minutes.Max(), Is.LessThanOrEqualTo(8f));
            Assert.That(stops.Average(), Is.InRange(5.5, 8.2));
            Assert.That(stops.Min(), Is.GreaterThanOrEqualTo(3));
        }

        [Test]
        public void SameSeedSameTrip()
        {
            WalkRunner a = Run(42), b = Run(42);
            Assert.That(a.Elapsed, Is.EqualTo(b.Elapsed));
            Assert.That(a.Visited, Is.EqualTo(b.Visited));
            Assert.That(a.Route, Is.EqualTo(b.Route));
        }

        [Test]
        public void BothBranchesGetPickedWhenThePetChooses()
        {
            var seen = new HashSet<int>();
            for (int seed = 1; seed <= 40; seed++) foreach (int e in Run(seed).Route) seen.Add(e);
            Assert.That(seen.Count, Is.EqualTo(Map.Edges.Count));
        }

        [Test]
        public void ThePetWaitsAtAForkThenTheOwnerCanChoose()
        {
            bool sawWait = false;
            WalkRunner r = Run(3, w =>
            {
                if (w.Phase != WalkPhase.AtFork) return;
                sawWait = true;
                Assert.That(w.Speed, Is.EqualTo(0f));
                WalkFork f = Map.ForkAt(Map.Edges[w.Edge].To);
                Assert.That(w.Choose(1), Is.True);
                Assert.That(w.Edge, Is.EqualTo(f.Edges[1]));
            });
            Assert.That(sawWait, Is.True);
            Assert.That(r.PlayerChoices, Is.EqualTo(2));
            Assert.That(r.AutoChoices, Is.EqualTo(0));
            Assert.That(r.Route, Is.EqualTo(new[] { 0, 2, 3, 4, 6 }));
        }

        [Test]
        public void ChoosingBeforeTheForkMeansNoStop()
        {
            bool stopped = false;
            int notices = 0;
            WalkRunner r = Run(5, w =>
            {
                foreach (WalkEvent ev in w.Events.ToList())
                    if (ev.Kind == WalkEventKind.NearFork)
                    {
                        notices++;
                        Assert.That(w.UpcomingFork, Is.Not.Null);
                        Assert.That(w.Choose(0), Is.True);
                        Assert.That(w.UpcomingFork, Is.Null);
                    }
                w.Events.Clear();
                if (w.Phase == WalkPhase.AtFork) stopped = true;
            });
            Assert.That(notices, Is.EqualTo(2));
            Assert.That(stopped, Is.False);
            Assert.That(r.Route, Is.EqualTo(new[] { 0, 1, 3, 4, 5 }));
        }

        [Test]
        public void TappingASpotSendsThePetToLookAndCountsAsAStop()
        {
            var r = new WalkRunner(Map, new WalkRunnerConfig { Seed = 9, StopsMin = 0, StopsMax = 0 });
            for (int i = 0; i < 30; i++) r.Tick(Dt);
            WalkSpot first = Map.Spots.First(s => s.Edge == 0);
            Assert.That(r.Inspect(first.Id), Is.True);
            Assert.That(r.Events.Any(e => e.Kind == WalkEventKind.Inspect && e.Spot == first.Id));
            for (int i = 0; i < 30 * 40 && r.Phase != WalkPhase.Linger; i++) r.Tick(Dt);
            Assert.That(r.Phase, Is.EqualTo(WalkPhase.Linger));
            Assert.That(Vector2.Distance(r.Pos, first.At), Is.LessThan(0.1f));
            Assert.That(r.CurrentSpot, Is.SameAs(first));
            Assert.That(r.Stops, Is.EqualTo(1));
            for (int i = 0; i < 30 * 40 && r.Phase != WalkPhase.Walking; i++) r.Tick(Dt);
            Assert.That(r.Phase, Is.EqualTo(WalkPhase.Walking));
            Assert.That(r.S, Is.GreaterThanOrEqualTo(first.S - 0.01f), "không lùi lại đoạn đã đi");
            // spot trên đoạn khác / quá xa: bé không chạy
            WalkSpot far = Map.Spots.Last();
            Assert.That(r.Inspect(far.Id), Is.False);
        }

        [Test]
        public void DoubleTapOnGrassIsADetourThatStaysNearThePathAndOutOfWater()
        {
            var r = new WalkRunner(Map, new WalkRunnerConfig { Seed = 2, StopsMin = 0, StopsMax = 0 });
            for (int i = 0; i < 60; i++) r.Tick(Dt);
            float s0 = r.S;
            Assert.That(r.GoTo(r.Pos + new Vector2(40f, 0f)), Is.True);   // xa quá: bé chỉ ra tới mép cho phép
            for (int i = 0; i < 30 * 30 && r.Phase != WalkPhase.Linger; i++) r.Tick(Dt);
            Assert.That(r.Phase, Is.EqualTo(WalkPhase.Linger));
            Assert.That(r.LingerKind, Is.EqualTo(WalkLinger.Detour));
            Assert.That(Map.PathDistance(r.Pos.X, r.Pos.Y), Is.LessThanOrEqualTo(14.01f));
            Assert.That(Vector2.Distance(r.Pos, Map.Edges[r.Edge].Point(r.S)), Is.LessThan(15f));
            for (int i = 0; i < 30 * 40 && r.Phase != WalkPhase.Walking; i++) r.Tick(Dt);
            Assert.That(r.Phase, Is.EqualTo(WalkPhase.Walking));
            Assert.That(r.S, Is.GreaterThanOrEqualTo(s0));
            Assert.That(r.GoTo(r.Pos + new Vector2(0.3f, 0f)), Is.False, "chạm sát bé không tính");

            // chạm qua bên kia suối: bé dừng ở bờ, không lội
            var w = new WalkRunner(Map, new WalkRunnerConfig { Seed = 2, StopsMin = 0, StopsMax = 0 });
            for (int i = 0; i < 30 * 600 && !(w.Edge == 1 && w.S > 30f); i++) w.Tick(Dt);
            Assert.That(w.Edge, Is.EqualTo(1));
            if (w.Phase == WalkPhase.Walking && w.GoTo(w.Pos + new Vector2(0f, 9f)))
                for (int i = 0; i < 30 * 30 && w.Phase == WalkPhase.Approach; i++)
                {
                    w.Tick(Dt);
                    Assert.That(Map.Water(w.Pos.X, w.Pos.Y, out _), Is.False, "bé lội nước");
                }
        }

        [Test]
        public void TheDetourRespectsBlockers()
        {
            var r = new WalkRunner(Map, new WalkRunnerConfig { Seed = 2, StopsMin = 0, StopsMax = 0 })
            {
                Blocked = p => p.X > 3f,
            };
            for (int i = 0; i < 60; i++) r.Tick(Dt);
            Assert.That(r.GoTo(r.Pos + new Vector2(8f, 0f)), Is.True);
            for (int i = 0; i < 30 * 30 && r.Phase == WalkPhase.Approach; i++) r.Tick(Dt);
            Assert.That(r.Pos.X, Is.LessThanOrEqualTo(3f));
        }

        [Test]
        public void RestingOnABenchUntilStandingUpOrTimeout()
        {
            var r = new WalkRunner(Map, new WalkRunnerConfig { Seed = 4, StopsMin = 0, StopsMax = 0 });
            bool rested = false;
            for (int i = 0; i < 30 * 900 && !r.Done; i++)
            {
                r.Tick(Dt);
                if (!rested && r.NearRest != null)
                {
                    Assert.That(r.Rest(), Is.True);
                    rested = true;
                }
                if (r.Phase == WalkPhase.Resting) break;
            }
            Assert.That(r.Phase, Is.EqualTo(WalkPhase.Resting));
            float sat = r.Elapsed;
            for (int i = 0; i < 30 * 10; i++) r.Tick(Dt);
            Assert.That(r.Phase, Is.EqualTo(WalkPhase.Resting));
            r.StandUp();
            Assert.That(r.Phase, Is.EqualTo(WalkPhase.Return));
            Assert.That(r.Events.Any(e => e.Kind == WalkEventKind.RestEnd));

            // không bấm đứng dậy: tối đa RestMax giây
            var q = new WalkRunner(Map, new WalkRunnerConfig { Seed = 4, StopsMin = 0, StopsMax = 0, RestMax = 20f });
            for (int i = 0; i < 30 * 900 && q.Phase != WalkPhase.Resting; i++)
            {
                q.Tick(Dt);
                if (q.NearRest != null) q.Rest();
            }
            float start = q.Elapsed;
            for (int i = 0; i < 30 * 60 && q.Phase == WalkPhase.Resting; i++) q.Tick(Dt);
            Assert.That(q.Elapsed - start, Is.InRange(19f, 21f));
        }

        [Test]
        public void HoldingThePetFreezesItAndGoHomeEndsAnytime()
        {
            var r = new WalkRunner(Map, new WalkRunnerConfig { Seed = 6 });
            for (int i = 0; i < 90; i++) r.Tick(Dt);
            Vector2 at = r.Pos;
            r.Hold(true);
            for (int i = 0; i < 300; i++) r.Tick(Dt);
            Assert.That(r.Pos, Is.EqualTo(at));
            Assert.That(r.Speed, Is.EqualTo(0f));
            r.Hold(false);
            for (int i = 0; i < 60; i++) r.Tick(Dt);
            Assert.That(r.Pos, Is.Not.EqualTo(at));
            r.GoHome();
            Assert.That(r.Done, Is.True);
            Assert.That(r.Events.Last().Kind, Is.EqualTo(WalkEventKind.Home));
            WalkTrip trip = r.ToTrip();
            Assert.That(trip.Minutes, Is.EqualTo(r.Elapsed / 60f));
            Assert.That(trip.Route, Is.EqualTo((int)WalkRoute.HillsAndStream));
        }

        [Test]
        public void ThePetNeverWadesAndStaysCloseToThePath()
        {
            for (int seed = 1; seed <= 30; seed++)
                Run(seed, w =>
                {
                    if (!Map.OnCrossing(w.Pos)) Assert.That(Map.Water(w.Pos.X, w.Pos.Y, out _), Is.False, $"seed {seed} lội ở {w.Pos}");
                    Assert.That(Map.PathDistance(w.Pos.X, w.Pos.Y), Is.LessThan(2.6f));
                });
        }

        [Test]
        public void ALongWalkMakesThePetYawnOnce()
        {
            var r = new WalkRunner(Map, new WalkRunnerConfig { Seed = 1, TiredAt = 30f });
            int yawns = 0;
            for (int i = 0; i < 30 * 120; i++)
            {
                r.Tick(Dt);
                yawns += r.Events.Count(e => e.Kind == WalkEventKind.Tired);
                r.Events.Clear();
            }
            Assert.That(yawns, Is.EqualTo(1));
        }

        [Test]
        public void InterestShapesWhereThePetStops()
        {
            int waterStops = 0, plainStops = 0;
            for (int seed = 1; seed <= 60; seed++)
            {
                var r = new WalkRunner(Map, new WalkRunnerConfig { Seed = seed })
                {
                    Interest = s => s.Kind == WalkSpotKind.StreamBank || s.Kind == WalkSpotKind.StreamDrink || s.Kind == WalkSpotKind.Pond ? 3f : 0.6f,
                    DecideFork = f => 0,
                };
                for (float t = 0f; t < 1200f && !r.Done; t += Dt) r.Tick(Dt);
                foreach (int id in r.Visited)
                    if (Map.Spots[id].Kind == WalkSpotKind.StreamBank || Map.Spots[id].Kind == WalkSpotKind.StreamDrink) waterStops++;
                    else plainStops++;
                Assert.That(r.Route[1], Is.EqualTo(Map.Forks[0].Edges[0]));
            }
            Assert.That(waterStops / 60f, Is.GreaterThan(1.4f), "bé mê nước hay dừng ở suối");
        }
    }
}
