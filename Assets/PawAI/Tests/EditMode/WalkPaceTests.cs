using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>
    /// 25/12 (Dat: "tùy vào brain bé đang muốn gì mà có thể đi nhanh hơn"): nhịp đi theo tính nết, sức, bụng, trời, thứ phía trước;
    /// đổi nhịp có đà, tới nơi thì dừng xem, chuyến vẫn đủ dài. Góc máy bạn chỉnh (WalkOrbit): giữ nguyên, có giới hạn, nhớ được.
    /// </summary>
    public class WalkPaceTests
    {
        private static WalkMap Map => WalkMap.For(WalkRoute.HillsAndStream);

        private static Func<TraitKind, float> Who(TraitKind strong, float value = 0.95f, float rest = 0.35f) => k => k == strong ? value : rest;

        private static WalkAhead Open => new WalkAhead { SpotIn = float.MaxValue, NookIn = float.MaxValue, Critter = -1, HomeIn = 300f };

        /// <summary>Hỏi não nhiều lần cùng 1 tình huống: tỉ lệ từng dáng đi + từng lý do.</summary>
        private static float Share(WalkAhead a, PaceMood m, Func<TraitKind, float> trait, Func<PaceWish, bool> which, int favourite = -1, Func<int, bool> friend = null)
        {
            var rng = new Random(5);
            int hit = 0;
            for (int i = 0; i < 600; i++)
                if (which(WalkPace.Decide(a, m, trait, null, favourite, friend, rng))) hit++;
            return hit / 600f;
        }

        private static bool Fast(PaceWish w) => w.Gait >= WalkGait.Trot;

        private struct Trip
        {
            public float Minutes, MeanSpeed, MaxStep;
            public int Changes, Stops;
            public bool Done;
        }

        private static Trip Go(int seed, PaceMood mood, Func<TraitKind, float> trait, float speed = 1.2f)
        {
            const float dt = 1f / 30f;
            var rng = new Random(seed * 7);
            var r = new WalkRunner(Map, new WalkRunnerConfig { Seed = seed, Speed = speed });
            r.Pace = a => WalkPace.Decide(a, mood, trait, null, -1, null, rng);
            var t = new Trip();
            float was = 0f, sum = 0f;
            int n = 0;
            while (!r.Done && r.Elapsed < 1500f)
            {
                r.Tick(dt);
                if (r.Phase == WalkPhase.Walking)
                {
                    sum += r.Speed;
                    n++;
                    t.MaxStep = Math.Max(t.MaxStep, Math.Abs(r.Speed - was) / dt);
                }
                was = r.Speed;
                t.Changes += r.Events.Count(e => e.Kind == WalkEventKind.Pace);
                r.Events.Clear();
            }
            t.Done = r.Done;
            t.Minutes = r.Elapsed / 60f;
            t.MeanSpeed = sum / Math.Max(1, n);
            t.Stops = r.Stops;
            return t;
        }

        [Test]
        public void TraitsPullThePace()
        {
            PaceMood m = PaceMood.Fine;
            float playful = Share(Open, m, Who(TraitKind.Playful), Fast), lazy = Share(Open, m, Who(TraitKind.Lazy), Fast);
            Assert.That(playful, Is.GreaterThan(0.6f));
            Assert.That(lazy, Is.LessThan(0.25f));
            Assert.That(Share(Open, m, Who(TraitKind.Lazy), w => w.Gait == WalkGait.Stroll), Is.GreaterThan(0.4f));
            Assert.That(Share(Open, m, Who(TraitKind.Clingy), w => w.Why == WalkWhy.Clingy), Is.GreaterThan(Share(Open, m, Who(TraitKind.Playful), w => w.Why == WalkWhy.Clingy)));
        }

        [Test]
        public void TiredOrSadPetsNeverRun()
        {
            PaceMood weak = PaceMood.Fine, sad = PaceMood.Fine;
            weak.Energy = 0.1f;
            sad.Mood = 0.05f;
            WalkAhead tired = Open;
            tired.Tired = true;
            Assert.That(Share(Open, weak, Who(TraitKind.Playful), Fast), Is.Zero);
            Assert.That(Share(tired, PaceMood.Fine, Who(TraitKind.Playful), Fast), Is.Zero);
            Assert.That(Share(Open, sad, _ => 0.5f, w => w.Gait == WalkGait.Stroll), Is.GreaterThan(0.6f));
        }

        [Test]
        public void RainHungerAndHomePullForward()
        {
            PaceMood wet = PaceMood.Fine, hungry = PaceMood.Fine;
            wet.Rain = true;
            hungry.Satiety = 0.1f;
            Assert.That(Share(Open, wet, _ => 0.5f, w => w.Why == WalkWhy.Rain), Is.GreaterThan(0.5f));
            WalkAhead near = Open;
            near.HomeIn = 80f;
            Assert.That(Share(near, hungry, _ => 0.5f, w => w.Why == WalkWhy.Hungry), Is.GreaterThan(0.6f));
            Assert.That(Share(Open, hungry, _ => 0.5f, w => w.Why == WalkWhy.Hungry), Is.Zero, "còn xa nhà thì chưa nghĩ tới bữa ăn");
        }

        [Test]
        public void RunsToTheFavouriteSpotAndToFriends()
        {
            WalkAhead a = Open;
            a.Spot = Map.Spots.First(s => !s.Rest);
            a.SpotIn = 18f;
            Assert.That(Share(a, PaceMood.Fine, _ => 0.5f, w => w.Why == WalkWhy.Favourite && w.Gait == WalkGait.Dash, a.Spot.Id), Is.GreaterThan(0.6f));
            a.Lively = true;
            a.Critter = 1;
            Assert.That(Share(a, PaceMood.Fine, _ => 0.5f, w => w.Why == WalkWhy.Friend, -1, c => c == 1), Is.GreaterThan(0.6f));
            Assert.That(Share(a, PaceMood.Fine, _ => 0.5f, w => w.Why == WalkWhy.Friend, -1, c => false), Is.Zero);
        }

        [Test]
        public void ThePetCatchesItsBreathAfterARun()
        {
            WalkAhead a = Open;
            a.Last = WalkGait.Dash;
            Assert.That(Share(a, PaceMood.Fine, Who(TraitKind.Playful), w => w.Gait == WalkGait.Dash), Is.Zero);
        }

        [Test]
        public void UrgingWorksUnlessThePetIsSpent()
        {
            var rng = new Random(3);
            PaceMood weak = PaceMood.Fine;
            weak.Energy = 0.1f;
            for (int i = 0; i < 50; i++)
            {
                Assert.That(WalkPace.Urge(PaceMood.Fine, _ => 0.5f, false, rng).Gait, Is.GreaterThanOrEqualTo(WalkGait.Trot));
                Assert.That(WalkPace.Urge(weak, _ => 0.5f, false, rng).Why, Is.EqualTo(WalkWhy.NotNow));
                Assert.That(WalkPace.Urge(PaceMood.Fine, _ => 0.5f, true, rng).Why, Is.EqualTo(WalkWhy.NotNow));
            }
            var r = new WalkRunner(Map, new WalkRunnerConfig { Seed = 2, Speed = 1.2f });
            for (int i = 0; i < 90; i++) r.Tick(1f / 30f);
            float before = r.Speed;
            r.Pace = _ => new PaceWish { Gait = WalkGait.Walk, Seconds = 60f };
            r.Urge(PaceMood.Fine, _ => 0.2f);
            for (int i = 0; i < 60 && r.Phase == WalkPhase.Walking; i++) r.Tick(1f / 30f);
            Assert.That(r.Speed, Is.GreaterThan(before * 1.35f));
        }

        [Test]
        public void EveryReasonHasALineExceptPlainWalking()
        {
            foreach (WalkWhy why in Enum.GetValues(typeof(WalkWhy)))
                for (int pick = 0; pick < 4; pick++)
                {
                    string line = WalkPace.Line(new PaceWish { Why = why, Gait = WalkGait.Dash }, "Mochi", pick);
                    if (why == WalkWhy.None) Assert.That(line, Is.Null);
                    else Assert.That(line, Does.Contain("Mochi").And.Not.Contain("{"), why.ToString());
                }
        }

        [Test]
        public void TripsStayAGoodLengthAndPaceChangesAreSmooth()
        {
            PaceMood weak = PaceMood.Fine;
            weak.Energy = 0.25f;
            var mean = new Dictionary<string, float>();
            foreach ((string name, PaceMood m, Func<TraitKind, float> t) in new (string, PaceMood, Func<TraitKind, float>)[]
                     {
                         ("thường", PaceMood.Fine, _ => 0.5f), ("ham chơi", PaceMood.Fine, Who(TraitKind.Playful)),
                         ("lười", PaceMood.Fine, Who(TraitKind.Lazy)), ("mệt", weak, _ => 0.5f),
                     })
            {
                List<Trip> trips = Enumerable.Range(1, 25).Select(s => Go(s, m, t)).ToList();
                mean[name] = trips.Average(x => x.MeanSpeed);
                TestContext.Out.WriteLine($"{name}: {trips.Min(x => x.Minutes):F1}–{trips.Max(x => x.Minutes):F1} phút, {mean[name]:F2} m/s, đổi nhịp {trips.Average(x => x.Changes):F0} lần, dừng {trips.Average(x => x.Stops):F1}");
                foreach (Trip x in trips)
                {
                    Assert.That(x.Done, Is.True);
                    Assert.That(x.Minutes, Is.InRange(3.5f, 9f), name);
                    Assert.That(x.MaxStep, Is.LessThan(WalkPace.SlowDown + 0.05f), name + ": đổi tốc độ giật cục");
                }
                Assert.That(trips.Average(x => x.Changes), Is.InRange(5f, 40f), name);
                Assert.That(trips.Average(x => x.Stops), Is.GreaterThan(4.5f), name + ": chạy qua mất chỗ ngắm");
            }
            Assert.That(mean["ham chơi"], Is.GreaterThan(mean["thường"] * 1.08f));
            Assert.That(mean["lười"], Is.LessThan(mean["thường"] * 0.92f));
            Assert.That(mean["mệt"], Is.LessThan(mean["lười"] * 1.05f));
        }

        [Test]
        public void LittleLegsWalkSlower_ButEveryAgeGetsHomeInTime()
        {
            float was = 0f;
            foreach (EvolutionStage s in new[] { EvolutionStage.Baby, EvolutionStage.Child, EvolutionStage.Teen, EvolutionStage.Adult, EvolutionStage.Ultimate })
            {
                float v = WalkPace.Speed(s);
                Assert.That(v, Is.GreaterThan(was), s + ": lớn hơn thì đi nhanh hơn");
                was = v;
                List<Trip> trips = Enumerable.Range(1, 25).Select(i => Go(i, PaceMood.Fine, _ => 0.5f, v)).ToList();
                TestContext.Out.WriteLine($"{s}: {v:F2} m/s, {trips.Min(x => x.Minutes):F1}–{trips.Max(x => x.Minutes):F1} phút (tb {trips.Average(x => x.Minutes):F1})");
                Assert.That(trips.All(x => x.Done), Is.True);
                Assert.That(trips.Max(x => x.Minutes), Is.LessThan(11f), s.ToString());
            }
        }

        [Test]
        public void TheGardenStaysOutOfSightOfTheWalk()
        {
            // cảnh đi dạo đặt cách vườn 720 m (WalkStage.WorldPos), máy nhìn xa 420 m: mép bản đồ phía vườn phải còn cách vườn hơn thế
            const float stage = 720f, far = 420f, garden = 60f;
            TestContext.Out.WriteLine($"bản đồ {Map.Min} – {Map.Max}");
            Assert.That(stage + Map.Min.X - garden, Is.GreaterThan(far));
        }

        // ------------------------------------------------------------------ góc máy

        [Test]
        public void TheChosenAngleStaysAndHasLimits()
        {
            var o = new WalkOrbit();
            Assert.That(o.Auto, Is.True);
            o.Drag(100f, 0f);
            Assert.That(o.Auto, Is.False);
            Assert.That(o.Now.Yaw, Is.EqualTo(WalkOrbit.Of(WalkView.Behind).Yaw + 36f).Within(0.01f));
            for (int i = 0; i < 100; i++) o.Drag(37f, 90f);
            Assert.That(o.Now.Pitch, Is.EqualTo(WalkOrbit.MinPitch));
            Assert.That(o.Now.Yaw, Is.InRange(-180f, 180f));
            o.Drag(0f, -50f);
            Assert.That(o.Now.Pitch, Is.EqualTo(WalkOrbit.MinPitch + 11f).Within(0.01f), "kéo quá đà rồi kéo ngược lại phải ăn ngay");
            for (int i = 0; i < 100; i++) o.Pinch(1.2f);
            Assert.That(o.Now.Dist, Is.EqualTo(WalkOrbit.MinDist).Within(0.001f));
            for (int i = 0; i < 100; i++) o.Pinch(0.8f);
            Assert.That(o.Now.Dist, Is.EqualTo(WalkOrbit.MaxDist).Within(0.001f));
            o.Pinch(0f);
            o.Pinch(float.NaN);
            Assert.That(o.Now.Dist, Is.EqualTo(WalkOrbit.MaxDist).Within(0.001f));
            o.Pick(WalkView.Behind);
            Assert.That(o.Auto, Is.True);
        }

        [Test]
        public void TheChosenAngleIsRemembered()
        {
            foreach (WalkView v in Enum.GetValues(typeof(WalkView)))
            {
                var a = new WalkOrbit();
                a.Pick(v);
                a.Drag(-61f, 23f);
                a.Pinch(1.3f);
                var b = new WalkOrbit();
                b.Load(a.Save());
                Assert.That(b.View, Is.EqualTo(v));
                Assert.That(b.Now.Yaw, Is.EqualTo(a.Now.Yaw).Within(0.1f));
                Assert.That(b.Now.Pitch, Is.EqualTo(a.Now.Pitch).Within(0.1f));
                Assert.That(b.Now.Dist, Is.EqualTo(a.Now.Dist).Within(0.02f));
                Assert.That(WalkOrbit.Name(v), Is.Not.Empty);
            }
            foreach (string bad in new[] { null, "", "9;0;0;1", "1;x;0;1", "1;0;0;NaN", "2;0;0;-1", "1;2;3" })
            {
                var o = new WalkOrbit();
                o.Load(bad);
                Assert.That(o.Auto, Is.True, bad);
            }
        }
    }
}
