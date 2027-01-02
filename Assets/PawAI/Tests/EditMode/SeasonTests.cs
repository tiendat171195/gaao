using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Garden.Scenery;

namespace PawAI.Tests
{
    /// <summary>Mùa do máy chủ định (G112): lịch mùa, trời theo mùa, tuyết, cảnh xuân.</summary>
    public class SeasonTests
    {
        private static readonly DateTime Day = new DateTime(2027, 3, 1, 5, 0, 0, DateTimeKind.Utc);

        private sealed class Clock : ITimeProvider
        {
            public DateTime UtcNow { get; set; } = Day;
        }

        private static SeasonStep Step(YearSeason s, DateTime from) => new SeasonStep { Season = (int)s, FromMs = SeasonCalendar.Ms(from) };

        [Test]
        public void NoCalendar_IsSpring_AndBadStepsAreDropped()
        {
            var s = new SeasonService(new Clock());
            Assert.That(s.Now, Is.EqualTo(YearSeason.Spring));
            s.Receive(new[] { new SeasonStep { Season = 99, FromMs = 1 }, null, new SeasonStep { Season = -1, FromMs = 2 } });
            Assert.That(s.Now, Is.EqualTo(YearSeason.Spring));
            Assert.That(s.Receive(null), Is.False);
        }

        [Test]
        public void TurnsOnTheSetDay_Offline_AndTellsOnce()
        {
            var clock = new Clock();
            var bus = new EventBus();
            int told = 0;
            bus.Subscribe<SeasonChanged>(e => told++);
            var s = new SeasonService(clock, bus);
            var steps = new[] { Step(YearSeason.Winter, Day.AddDays(3)), Step(YearSeason.Spring, Day.AddDays(-9)) };
            Assert.That(s.Receive(steps), Is.True);
            Assert.That(s.Receive(steps), Is.False, "lịch y hệt thì không phải đổi");
            Assert.That(s.Now, Is.EqualTo(YearSeason.Spring));
            clock.UtcNow = Day.AddDays(3).AddSeconds(1);
            s.Update();
            s.Update();
            Assert.That(s.Now, Is.EqualTo(YearSeason.Winter));
            Assert.That(told, Is.EqualTo(1));
        }

        [Test]
        public void SnowComesMoreInWinter_NoSeasonMeansNoSnow()
        {
            int Snowy(Func<DateTime, YearSeason> season)
            {
                int n = 0;
                for (int i = 0; i < 400; i++)
                {
                    var c = new Clock { UtcNow = Day.AddDays(i) };
                    if (new WeatherService(c) { Season = season }.Today.Snowy) n++;
                }
                return n;
            }
            int spring = Snowy(_ => YearSeason.Spring), winter = Snowy(_ => YearSeason.Winter);
            Assert.That(Snowy(null), Is.Zero);
            Assert.That(spring, Is.InRange(8, 70));
            Assert.That(winter, Is.GreaterThan(spring * 2));
        }

        [Test]
        public void SnowFalls_CoversTheGround_IsNotRain()
        {
            WeatherNow w = new WeatherService(new Clock()) { ForcedForDebug = WeatherKind.Snow }.Now;
            Assert.That(w.Snowing, Is.True);
            Assert.That(w.Snow01, Is.GreaterThan(0.5f));
            Assert.That(w.Raining, Is.False);
            AtmosphereLook l = Atmosphere.Compute(w, 0f, 0f, 50f, 8, YearSeason.Spring);
            Assert.That(l.SnowFall, Is.GreaterThan(0f));
            Assert.That(l.SnowCover, Is.GreaterThan(0.5f));
            Assert.That(l.Swallows, Is.Zero);
        }

        [Test]
        public void SpringSky_HasPetalsAndSwallows_OnlyInSpring_SwallowsSleepAtNight()
        {
            var w = new WeatherNow { Day = WeatherKind.Sunny };
            AtmosphereLook spring = Atmosphere.Compute(w, 0f, 0f, 50f, 8, YearSeason.Spring), none = Atmosphere.Compute(w, 0f, 0f, 50f, 8), night = Atmosphere.Compute(w, 0f, 1f, -20f, 8, YearSeason.Spring);
            Assert.That(spring.Spring, Is.EqualTo(1f));
            Assert.That(spring.Petals, Is.GreaterThan(0f));
            Assert.That(spring.Swallows, Is.InRange(1, Atmosphere.MaxSwallows));
            Assert.That(spring.Butterflies, Is.GreaterThan(none.Butterflies));
            Assert.That(none.Spring + none.Petals + none.Swallows, Is.Zero);
            Assert.That(night.Swallows, Is.Zero);
        }

        [Test]
        public void SpringFlowers_ValidAndLight_OffThePath()
        {
            for (int i = 0; i < SpringGen.Variants; i++)
            {
                MeshData m = SpringGen.Clump(i);
                Assert.That(m.IsValid(out string why), Is.True, i + ": " + why);
                Assert.That(m.TriangleCount, Is.LessThan(3200), "khóm " + i);
            }
            Assert.That(SpringGen.Swallow().IsValid(out _), Is.True);
            Assert.That(SpringGen.SwallowWing(1).IsValid(out _), Is.True);
            WalkMap map = WalkMap.For(WalkRoute.HillsAndStream);
            List<SpringSpot> walk = SpringGen.Along(map, WalkScenery.Build(map).Blockers);
            Assert.That(walk.Count, Is.InRange(60, 600));
            foreach (SpringSpot s in walk)
            {
                Assert.That(map.Water(s.At.X, s.At.Z, out _), Is.False);
                Assert.That(map.Edges.Min(e => TerrainMath.PolylineDistance(e.Points, new Vector2(s.At.X, s.At.Z), out _)), Is.GreaterThan(1f));
            }
            TestContext.WriteLine("đường dạo: " + walk.Count + " khóm, mỗi khóm " + Enumerable.Range(0, SpringGen.Variants).Average(i => SpringGen.Clump(i).TriangleCount).ToString("0") + " tam giác");
        }
    }
}
