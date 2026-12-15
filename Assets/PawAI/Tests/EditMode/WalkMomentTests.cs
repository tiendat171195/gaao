using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PawAI.Garden;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Khoảnh khắc trên đường đi dạo: chọn theo giờ, trời, tính nết; gặp ở góc nhỏ hợp; bạn thú + kỷ vật ghi vào chuyến.</summary>
    public class WalkMomentTests
    {
        private static WalkMap Map => WalkMap.For(WalkRoute.HillsAndStream);
        private const float Dt = 1f / 30f;

        private static WalkConditions SunnyWindyDay => new WalkConditions { Time = WalkTime.Day, Hour = 10.5f, Sunny = true, Windy = true, Clear = true };
        private static WalkConditions ClearNight => new WalkConditions { Time = WalkTime.Night, Hour = 23f, Clear = true };

        private static WalkRunner Run(int seed, WalkMomentPlan plan, Action<WalkRunner> each = null)
        {
            var r = new WalkRunner(Map, new WalkRunnerConfig { Seed = seed }) { Plan = plan };
            for (float t = 0f; t < 1200f && !r.Done; t += Dt)
            {
                r.Tick(Dt);
                each?.Invoke(r);
                r.Events.Clear();
            }
            return r;
        }

        [Test]
        public void EveryMomentHasASpotOnTheRoute()
        {
            for (int m = 0; m < WalkCatalog.MomentCount; m++)
                Assert.That(Map.Spots.Any(p => WalkMoments.Fits((WalkMoment)m, p.Kind)), Is.True, ((WalkMoment)m).ToString());
        }

        [Test]
        public void PlanFollowsTimeAndSky()
        {
            var rng = new Random(3);
            for (int i = 0; i < 300; i++)
            {
                WalkMomentPlan night = WalkMoments.Plan(Map, ClearNight, null, null, rng);
                Assert.That(night.Planned, Has.No.Member((int)WalkMoment.ChaseButterfly), "đêm không có bướm");
                Assert.That(night.Planned, Has.No.Member((int)WalkMoment.RollInGrass));
                Assert.That(night.Planned, Has.No.Member((int)WalkMoment.RainShelter), "không mưa thì không trú mưa");
                WalkMomentPlan day = WalkMoments.Plan(Map, SunnyWindyDay, null, null, rng);
                Assert.That(day.Planned.Count, Is.InRange(2, 4));
                Assert.That(day.Planned, Has.No.Member((int)WalkMoment.PounceFirefly), "ban ngày không có đom đóm");
                Assert.That(day.Planned, Has.No.Member((int)WalkMoment.ShootingStar));
                Assert.That(day.Planned.Distinct().Count(), Is.EqualTo(day.Planned.Count));
                foreach (int m in day.Planned) Assert.That(day.Eligible, Has.Member(m));
            }
            WalkMomentPlan rain = WalkMoments.Plan(Map, new WalkConditions { Time = WalkTime.Day, Hour = 14f, Rain = true }, null, null, new Random(1));
            Assert.That(rain.Eligible, Has.Member((int)WalkMoment.RainShelter));
            Assert.That(rain.Eligible, Has.No.Member((int)WalkMoment.Dandelion), "mưa thì không có gió thổi bồ công anh");
        }

        [Test]
        public void NoRepeatOfLastTripWhenThereIsChoice()
        {
            var rng = new Random(9);
            for (int i = 0; i < 200; i++)
            {
                WalkMomentPlan first = WalkMoments.Plan(Map, SunnyWindyDay, null, null, rng);
                WalkMomentPlan next = WalkMoments.Plan(Map, SunnyWindyDay, null, first.Planned, rng);
                Assert.That(next.Planned.Intersect(first.Planned), Is.Empty);
            }
        }

        [Test]
        public void PersonalityShapesTheMoments()
        {
            int Count(float playful)
            {
                var rng = new Random(5);
                int n = 0;
                for (int i = 0; i < 1500; i++)
                    n += WalkMoments.Plan(Map, SunnyWindyDay, t => t == TraitKind.Playful ? playful : 0.3f, null, rng)
                                    .Planned.Count(m => WalkCatalog.Moment(m).Traits.Contains(TraitKind.Playful));
                return n;
            }
            int playfulPet = Count(1f), calmPet = Count(0f);
            TestContext.Out.WriteLine($"khoảnh khắc ham chơi: bé ham chơi {playfulPet}, bé không ham chơi {calmPet}");
            Assert.That(playfulPet, Is.GreaterThan(calmPet * 1.3));
        }

        [Test]
        public void RareMomentsAreRare()
        {
            var rng = new Random(11);
            int rare = 0;
            const int n = 4000;
            for (int i = 0; i < n; i++)
                if (WalkMoments.Plan(Map, ClearNight, null, null, rng).Planned.Any(m => WalkCatalog.Moment(m).Rare)) rare++;
            TestContext.Out.WriteLine($"chuyến có khoảnh khắc hiếm: {rare}/{n}");
            Assert.That(rare / (double)n, Is.InRange(0.09, 0.16));
        }

        [Test]
        public void TripsMeetTheirMomentsAtFittingSpots()
        {
            var counts = new List<int>();
            int keepsakes = 0;
            for (int seed = 1; seed <= 200; seed++)
            {
                WalkMomentPlan plan = WalkMoments.Plan(Map, SunnyWindyDay, null, null, new Random(seed * 7));
                var seen = new List<(int moment, int spot)>();
                int keepEvents = 0;
                WalkRunner r = Run(seed, plan, x =>
                {
                    foreach (WalkEvent e in x.Events)
                    {
                        if (e.Kind == WalkEventKind.Moment) seen.Add((e.Value, e.Spot));
                        if (e.Kind == WalkEventKind.Keepsake) keepEvents++;
                    }
                });
                Assert.That(r.Done, Is.True);
                Assert.That(r.Moments.Count, Is.LessThanOrEqualTo(WalkMoments.MaxPerTrip));
                Assert.That(r.Moments, Is.EqualTo(seen.Select(s => s.moment).ToList()));
                foreach ((int m, int spot) in seen)
                {
                    Assert.That(WalkMoments.Fits((WalkMoment)m, Map.Spots[spot].Kind), Is.True, $"{(WalkMoment)m} ở {Map.Spots[spot].Kind}");
                    Assert.That(r.Visited, Has.Member(spot));
                }
                foreach (int m in r.Moments)
                {
                    int c = WalkCatalog.Moment(m).Critter;
                    if (c >= 0) Assert.That(r.Critters, Has.Member(c));
                }
                Assert.That(keepEvents, Is.LessThanOrEqualTo(1));
                if (r.Keepsake >= 0)
                {
                    keepsakes++;
                    Assert.That(r.Moments.Any(m => WalkCatalog.Moment(m).Keepsakes.Contains((WalkKeepsake)r.Keepsake)), Is.True);
                }
                WalkTrip trip = r.ToTrip();
                Assert.That(trip.Moments, Is.EqualTo(r.Moments));
                Assert.That(trip.Critters, Is.EqualTo(r.Critters));
                Assert.That(trip.Keepsake, Is.EqualTo(r.Keepsake));
                Assert.That(trip.Hour, Is.EqualTo(10));
                counts.Add(r.Moments.Count);
            }
            TestContext.Out.WriteLine($"khoảnh khắc mỗi chuyến: {counts.Min()}–{counts.Max()} (tb {counts.Average():F2}), có kỷ vật {keepsakes}/200");
            Assert.That(counts.Count(c => c >= 2) / 200.0, Is.GreaterThanOrEqualTo(0.85), "đa số chuyến có từ 2 khoảnh khắc");
            Assert.That(counts.Average(), Is.InRange(2.0, 4.0));
            Assert.That(keepsakes, Is.InRange(40, 190), "không phải chuyến nào cũng có kỷ vật");
        }

        [Test]
        public void MomentsMakeThePetLingerLonger()
        {
            float with = 0f, without = 0f;
            for (int seed = 1; seed <= 60; seed++)
            {
                with += Run(seed, WalkMoments.Plan(Map, SunnyWindyDay, null, null, new Random(seed))).Elapsed;
                without += Run(seed, null).Elapsed;
            }
            Assert.That(with / 60f, Is.GreaterThan(without / 60f + 10f));
            Assert.That(with / 60f / 60f, Is.LessThanOrEqualTo(8f), "vẫn trong 8 phút");
        }

        [Test]
        public void TappingASpotCanBringAnExtraMoment()
        {
            var plan = new WalkMomentPlan { Conditions = SunnyWindyDay };
            plan.Eligible.Add((int)WalkMoment.SniffFlower);
            var r = new WalkRunner(Map, new WalkRunnerConfig { Seed = 4 }) { Plan = plan };
            WalkSpot flowers = Map.Spots.First(p => p.Kind == WalkSpotKind.Flowers && p.Edge == 0);
            Assert.That(r.Inspect(flowers.Id), Is.True);
            bool met = false;
            for (int i = 0; i < 30 * 30 && !met; i++)
            {
                r.Tick(Dt);
                met = r.Events.Any(e => e.Kind == WalkEventKind.Moment && e.Value == (int)WalkMoment.SniffFlower);
                r.Events.Clear();
            }
            Assert.That(met, Is.True);
            Assert.That(r.CurrentMoment, Is.EqualTo((int)WalkMoment.SniffFlower));
        }

        [Test]
        public void ThePetLeansTowardTheBranchWithAMomentWaiting()
        {
            int stream = 0;
            const int n = 300;
            for (int seed = 1; seed <= n; seed++)
            {
                var plan = new WalkMomentPlan { Conditions = SunnyWindyDay };
                plan.Planned.Add((int)WalkMoment.DuckParade);   // chỉ có ở ven suối / ao
                WalkRunner r = Run(seed, plan);
                if (r.Route.Contains(1)) stream++;
            }
            TestContext.Out.WriteLine($"bé tự chọn lối ven suối: {stream}/{n}");
            Assert.That(stream / (double)n, Is.GreaterThan(0.6));
        }

        [Test]
        public void ConditionsFromGardenWeather()
        {
            WalkConditions rain = WalkConditions.From(15f, new WeatherNow { Day = WeatherKind.Showers, Raining = true, Rain01 = 1f, Cloud01 = 1f }, 1u);
            Assert.That(rain.Rain, Is.True);
            Assert.That(rain.Windy || rain.Sunny || rain.Clear, Is.False);
            WalkConditions rainbow = WalkConditions.From(16f, new WeatherNow { Day = WeatherKind.Drizzle, Rainbow = true, Cloud01 = 0.4f }, 0u);
            Assert.That(rainbow.AfterRain, Is.True);
            Assert.That(rainbow.Time, Is.EqualTo(WalkTime.Sunset));
            WalkConditions cloudy = WalkConditions.From(9f, new WeatherNow { Day = WeatherKind.Cloudy, Cloud01 = 0.5f }, 0u);
            Assert.That(cloudy.Windy, Is.True, "ngày nhiều mây có gió");
            Assert.That(cloudy.Sunny, Is.False);
            WalkConditions night = WalkConditions.From(21f, new WeatherNow { Day = WeatherKind.Sunny, Cloud01 = 0.1f }, 0u);
            Assert.That(night.Clear, Is.True);
            Assert.That(night.Sunny, Is.False, "tối thì không tính nắng");
        }
    }
}
