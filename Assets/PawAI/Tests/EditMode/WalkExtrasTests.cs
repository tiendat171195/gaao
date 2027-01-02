using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Newtonsoft.Json;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Garden.Scenery;

namespace PawAI.Tests
{
    /// <summary>Mỗi chuyến đi dạo 1 khác (G110): điều lạ, bạn tí hon, điều muốn ngắm, ném que, máy nghiêng về phía cảnh đẹp.</summary>
    public class WalkExtrasTests
    {
        private static readonly WalkMap Map = WalkMap.For(WalkRoute.HillsAndStream);
        private static WalkScene _scene;
        private static WalkScene Scene => _scene ?? (_scene = WalkScenery.Build(Map));

        private static WalkConditions At(float hour, bool rain = false)
        {
            WalkConditions c = WalkConditions.Plain(hour);
            if (!rain) return c;
            c.Rain = true;
            c.Clear = c.Sunny = false;
            return c;
        }

        /// <summary>Ghi sổ như WalkService.Finish để thử nhiều chuyến liền.</summary>
        private static void Remember(WalkData d, WalkExtrasPlan p)
        {
            foreach (int k in p.Wonders)
            {
                d.LastWonders.Remove(k);
                d.LastWonders.Add(k);
            }
            while (d.LastWonders.Count > WalkExtras.Remember) d.LastWonders.RemoveAt(0);
            d.LastWishes = new List<int>(p.Wishes);
        }

        [Test]
        public void EveryHourHasSomethingInTheSky()
        {
            foreach (bool rain in new[] { false, true })
                for (int h = 0; h < 24; h++)
                {
                    WalkExtrasPlan p = WalkExtras.Plan(Map, Scene.Blockers, At(h, rain), null, new Random(h));
                    Assert.That(p.Wonders.Count, Is.InRange(1, 2), h + "h mưa=" + rain);
                    Assert.That(p.Wonders.Distinct().Count(), Is.EqualTo(p.Wonders.Count));
                }
        }

        [Test]
        public void DayTripsDoNotRepeatTheLastSky()
        {
            var d = new WalkData();
            List<int> before = null;
            for (int i = 0; i < 40; i++)
            {
                WalkExtrasPlan p = WalkExtras.Plan(Map, null, At(10f), d, new Random(i));
                if (before != null) Assert.That(p.Wonders.Intersect(before), Is.Empty, "chuyến " + i);
                before = new List<int>(p.Wonders);
                Remember(d, p);
            }
        }

        /// <summary>Trời, giờ, mùa nào thì gặp đúng thứ của lúc đó (G112).</summary>
        [Test]
        public void WeatherHourAndSeasonChangeWhatYouMeet()
        {
            WalkConditions spring = At(10f), springNight = At(22.5f), rain = At(10f, true), snow = At(10f);
            spring.Season = springNight.Season = YearSeason.Spring;
            snow.Snow = snow.Snowing = true;
            snow.Clear = snow.Sunny = false;
            var wonders = new Dictionary<string, HashSet<int>>();
            var peeks = new Dictionary<string, HashSet<int>>();
            var wishes = new Dictionary<string, HashSet<int>>();
            foreach ((string name, WalkConditions c) in new[] { ("thường", At(10f)), ("xuân", spring), ("đêm xuân", springNight), ("mưa", rain), ("tuyết", snow) })
            {
                wonders[name] = new HashSet<int>();
                peeks[name] = new HashSet<int>();
                wishes[name] = new HashSet<int>();
                for (int i = 0; i < 60; i++)
                {
                    WalkExtrasPlan p = WalkExtras.Plan(Map, Scene.Blockers, c, null, new Random(i));
                    wonders[name].UnionWith(p.Wonders);
                    wishes[name].UnionWith(p.Wishes);
                    peeks[name].UnionWith(p.Hiders.Select(h => h.Kind));
                }
            }
            void Only(Dictionary<string, HashSet<int>> got, int kind, params string[] when)
            {
                foreach (KeyValuePair<string, HashSet<int>> g in got) Assert.That(g.Value.Contains(kind), Is.EqualTo(when.Contains(g.Key)), kind + " lúc " + g.Key);
            }
            Only(wonders, (int)WalkWonder.PetalDance, "xuân");
            Only(wonders, (int)WalkWonder.Carps, "xuân");
            Only(wonders, (int)WalkWonder.GlowBlooms, "đêm xuân");
            Only(wonders, (int)WalkWonder.RainNotes, "mưa");
            Only(wonders, (int)WalkWonder.Crystals, "tuyết");
            Only(peeks, (int)WalkPeek.Bud, "xuân");
            Only(peeks, (int)WalkPeek.Moonflower, "đêm xuân");
            Only(peeks, (int)WalkPeek.Frog, "mưa");
            Only(peeks, (int)WalkPeek.Snowman, "tuyết");
            Only(wishes, (int)WalkWish.Puddle, "mưa");
            Only(wishes, (int)WalkWish.SnowPlay, "tuyết");
            Only(wishes, (int)WalkWish.Stars, "đêm xuân");
            foreach (WalkWonder k in new[] { WalkWonder.Balloons, WalkWonder.Kites, WalkWonder.Bubbles, WalkWonder.Planes }) Assert.That(wonders["tuyết"], Has.No.Member((int)k));
            var lines = new[] { spring, springNight, rain, snow }.Select(c => WalkExtras.SkyLine(c, "Miu")).ToList();
            Assert.That(lines, Has.None.Null);
            Assert.That(lines.Distinct().Count(), Is.EqualTo(4));
        }

        [Test]
        public void StampsUnlockTheRareOnes()
        {
            Assert.That(WalkExtras.Possible(WalkWonder.Jellies, At(21f), 0), Is.False);
            Assert.That(WalkExtras.Possible(WalkWonder.Jellies, At(21f), 1), Is.True);
            Assert.That(WalkExtras.Possible(WalkWonder.Whale, At(10f), 2), Is.False);
            Assert.That(WalkExtras.Possible(WalkWonder.Whale, At(10f), 3), Is.True);
            bool star = false;
            for (int i = 0; i < 40; i++)
            {
                Assert.That(WalkExtras.Plan(Map, Scene.Blockers, At(10f), null, new Random(i)).Hiders.Any(h => h.Kind == (int)WalkPeek.Star), Is.False);
                star |= WalkExtras.Plan(Map, Scene.Blockers, At(10f), new WalkData { Stamps = 4 }, new Random(i)).Hiders.Any(h => h.Kind == (int)WalkPeek.Star);
            }
            Assert.That(star, Is.True, "đủ tem mà 40 chuyến không gặp Sao Rơi");
        }

        [Test]
        public void HidersStandBehindSomethingNearThePath()
        {
            for (int seed = 0; seed < 12; seed++)
            {
                WalkExtrasPlan p = WalkExtras.Plan(Map, Scene.Blockers, At(seed * 2), null, new Random(seed));
                foreach (WalkEdge e in Map.Edges)
                {
                    List<WalkHider> here = p.Hiders.Where(h => h.Edge == e.Id).OrderBy(h => h.S).ToList();
                    if (e.Length > 25f) Assert.That(here.Count, Is.GreaterThan(0), "đoạn " + e.Id + " dài " + e.Length + " không có ai nấp");
                    for (int i = 1; i < here.Count; i++) Assert.That(here[i].S - here[i - 1].S, Is.GreaterThanOrEqualTo(WalkExtras.HiderGap));
                    foreach (WalkHider h in here)
                    {
                        Vector2 at = e.Point(h.S), c = new Vector2(h.Cover.X, h.Cover.Y);
                        Assert.That(Vector2.Distance(at, c) - h.Cover.Z, Is.LessThan(7f));
                        Assert.That(Map.Water(c.X, c.Y, out _), Is.False);
                        Assert.That(WalkExtras.PeekName(h.Kind), Is.Not.Null);
                    }
                }
            }
        }

        [Test]
        public void HidingPlacesMoveBetweenTrips()
        {
            string Key(int seed) => string.Join("|", WalkExtras.Plan(Map, Scene.Blockers, At(10f), null, new Random(seed)).Hiders.Select(h => h.Edge + ":" + (int)h.S + ":" + h.Kind));
            Assert.That(Enumerable.Range(0, 20).Select(Key).Distinct().Count(), Is.EqualTo(20));
            Assert.That(Key(3), Is.EqualTo(Key(3)), "cùng hạt giống phải y hệt");
        }

        [Test]
        public void WishesAreThreeDifferentThingsAndChange()
        {
            var d = new WalkData();
            for (int i = 0; i < 60; i++)
            {
                WalkExtrasPlan p = WalkExtras.Plan(Map, Scene.Blockers, At(i % 24), d, new Random(i));
                Assert.That(p.Wishes.Count, Is.EqualTo(WalkExtras.WishesPerTrip));
                Assert.That(p.Wishes.Distinct().Count(), Is.EqualTo(3));
                foreach (int w in p.Wishes) Assert.That(WalkExtras.WishText(w), Is.Not.Null);
                Assert.That(p.Wishes.Skip(1).Intersect(d.LastWishes), Is.Empty, "2 chuyến liền lặp việc");
                Remember(d, p);
            }
        }

        [Test]
        public void WishCounterTellsOnce()
        {
            var w = new WalkWishes(new[] { (int)WalkWish.Trees, (int)WalkWish.Photo });
            Assert.That(w.Add(WalkWish.Trees), Is.False);
            Assert.That(w.Line((int)WalkWish.Trees), Does.EndWith("1/3"));
            Assert.That(w.Add(WalkWish.Cuddle), Is.False, "việc ngoài danh sách không báo xong");
            w.Add(WalkWish.Trees);
            Assert.That(w.Add(WalkWish.Trees), Is.True);
            Assert.That(w.Add(WalkWish.Trees), Is.False);
            Assert.That(w.AllDone, Is.False);
            Assert.That(w.Add(WalkWish.Photo), Is.True);
            Assert.That(w.AllDone, Is.True);
            Assert.That(new WalkWishes(null).AllDone, Is.False);
        }

        [Test]
        public void OldSaveLoadsWithEmptyExtras()
        {
            WalkData d = JsonConvert.DeserializeObject<WalkData>("{\"Trips\":5,\"Nooks\":[1]}");
            Assert.That(d.Stamps, Is.Zero);
            Assert.That(d.Peeks, Is.Empty);
            Assert.That(WalkExtras.Plan(Map, Scene.Blockers, At(10f), d, new Random(1)).Hiders, Is.Not.Empty);
        }

        // ------------------------------------------------------------------ ném que

        [Test]
        public void FetchRunsOutFastAndComesBack()
        {
            var r = new WalkRunner(Map, new WalkRunnerConfig { Seed = 4, Speed = 1.25f }) { Blocked = p => Scene.Blocked(p) };
            for (int i = 0; i < 60; i++) r.Tick(0.1f);
            r.Events.Clear();
            Vector2 side = new Vector2(r.Facing.Y, -r.Facing.X), to = r.Pos + r.Facing * 6f + side * 2f;
            Assert.That(r.Fetch(to), Is.True);
            Assert.That(r.Fetching, Is.True);
            float fast = 0f, t = 0f;
            bool picked = false;
            while (r.Fetching && t < 30f)
            {
                r.Tick(0.05f);
                t += 0.05f;
                if (r.Phase == WalkPhase.Approach) fast = Math.Max(fast, r.Speed);
                picked |= r.Phase == WalkPhase.Linger;
            }
            Assert.That(picked, Is.True);
            Assert.That(fast, Is.GreaterThan(1.25f * 1.5f), "ném que mà bé đi bộ ra nhặt");
            Assert.That(t, Is.LessThan(14f));
            Assert.That(r.Phase, Is.EqualTo(WalkPhase.Walking));
            Assert.That(r.Events.Any(e => e.Kind == WalkEventKind.Detour), Is.False);
        }

        [Test]
        public void ChangingYourMindEndsTheFetch()
        {
            var r = new WalkRunner(Map, new WalkRunnerConfig { Seed = 4 });
            for (int i = 0; i < 60; i++) r.Tick(0.1f);
            Assert.That(r.Fetch(r.Pos + r.Facing * 7f), Is.True);
            for (int i = 0; i < 400 && r.Phase != WalkPhase.Linger; i++) r.Tick(0.05f);
            Assert.That(r.GoTo(r.Pos + r.Facing * 3f + new Vector2(2f, 0f)), Is.True);
            Assert.That(r.Fetching, Is.False);
        }

        // ------------------------------------------------------------------ máy nghiêng về phía cảnh đẹp

        [Test]
        public void CameraLeansTowardTheView()
        {
            Assert.That(WalkScenic.Turn(new Vector2(0f, 1f), new Vector2(1f, 0f)), Is.EqualTo(90f).Within(0.01f));
            int seen = 0;
            foreach (WalkEdge e in Map.Edges)
            {
                float was = 0f;
                for (float s = 0f; s < e.Length; s += 1f)
                {
                    Vector2 p = e.Point(s, out Vector2 dir);
                    float yaw = WalkScenic.Yaw(Map, e.Id, s, p, dir);
                    Assert.That(Math.Abs(yaw), Is.LessThanOrEqualTo(WalkScenic.MostYaw + 0.01f));
                    if (WalkScenic.View(Map, e.Id, s, p, out Vector2 at) && Vector2.Distance(at, p) < 28f)
                    {
                        float turn = WalkScenic.Turn(dir, Vector2.Normalize(at - p));
                        if (Math.Abs(turn) > 20f && Math.Abs(turn) < 115f)
                        {
                            Assert.That(Math.Sign(yaw), Is.EqualTo(Math.Sign(turn)), "đoạn " + e.Id + " mét " + s);
                            seen++;
                        }
                    }
                    was = yaw;
                }
                Assert.That(float.IsNaN(was), Is.False);
            }
            Assert.That(seen, Is.GreaterThan(40));
        }

        // ------------------------------------------------------------------ hình khối

        [Test]
        public void EveryModelIsValidAndLight()
        {
            for (int k = 0; k < WalkExtras.WonderCount; k++)
            {
                Assert.That(WalkExtras.WonderName(k), Is.Not.Null);
                Assert.That(WalkExtras.WonderLine(k), Is.Not.Null);
                MeshData m = WalkWonderGen.Make((WalkWonder)k, k);
                if (m == null) continue;
                Assert.That(m.IsValid(out string why), Is.True, (WalkWonder)k + ": " + why);
                Assert.That(m.TriangleCount, Is.InRange(4, 9000), ((WalkWonder)k).ToString());
            }
            for (int k = 0; k < WalkExtras.PeekCount; k++)
            {
                MeshData m = WalkWonderGen.Peek((WalkPeek)k);
                Assert.That(m.IsValid(out string why), Is.True, (WalkPeek)k + ": " + why);
                Assert.That(m.TriangleCount, Is.LessThan(6000), ((WalkPeek)k).ToString());
                m.Bounds(out Vector3 min, out Vector3 max);
                Assert.That(max.Y, Is.InRange(0.25f, 0.42f), ((WalkPeek)k).ToString());
                Assert.That(min.Y, Is.InRange(-0.03f, 0.02f), ((WalkPeek)k).ToString());
                Assert.That(WalkExtras.PeekClue(k), Is.Not.Null);
            }
            Assert.That(WalkWonderGen.Stick().IsValid(out _), Is.True);
            Assert.That(WalkWonderGen.WhaleTail().IsValid(out _), Is.True);
        }
    }
}
