using System;
using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Pet;
using Vector2 = System.Numerics.Vector2;

namespace PawAI.Tests
{
    /// <summary>
    /// "Dạo cùng bé" mốc 5 (Brain): bé chọn chỗ dừng + lối rẽ theo tính nết, chỗ thích, trời; bạn thú quen; nhút nhát dạn dần;
    /// giờ quen đi dạo (bé nhắc + ra cổng chờ); nhật ký; câu nói tối đa 3 / chuyến.
    /// </summary>
    public class WalkMindTests
    {
        private static Func<TraitKind, float> Traits(params (TraitKind k, float v)[] set)
        {
            var d = new Dictionary<TraitKind, float>();
            foreach ((TraitKind k, float v) in set) d[k] = v;
            return k => d.TryGetValue(k, out float v) ? v : 0.5f;
        }

        private static WalkSpot Spot(WalkSpotKind kind, int id = 0, bool rest = false) => new WalkSpot { Id = id, Kind = kind, Rest = rest };

        private static WalkConditions Day => WalkConditions.Plain(10f);

        // ---------------------------------------------------------------- chỗ dừng

        [Test]
        public void Interest_FollowsTraits()
        {
            var playful = Traits((TraitKind.Playful, 1f), (TraitKind.Lazy, 0f), (TraitKind.Curious, 0.3f));
            var lazy = Traits((TraitKind.Playful, 0f), (TraitKind.Lazy, 1f), (TraitKind.Curious, 0.3f));
            var data = new WalkData();
            Assert.Greater(WalkMind.Interest(Spot(WalkSpotKind.Butterflies), playful, data, Day),
                           WalkMind.Interest(Spot(WalkSpotKind.Butterflies), lazy, data, Day), "bé ham chơi mê bướm");
            Assert.Greater(WalkMind.Interest(Spot(WalkSpotKind.Bench, rest: true), lazy, data, Day),
                           WalkMind.Interest(Spot(WalkSpotKind.Bench, rest: true), playful, data, Day) * 2f, "bé lười thích ngồi ghế");
            var brave = Traits((TraitKind.Brave, 1f));
            var timid = Traits((TraitKind.Brave, 0f));
            Assert.Greater(WalkMind.Interest(Spot(WalkSpotKind.BigRock), brave, data, Day), WalkMind.Interest(Spot(WalkSpotKind.BigRock), timid, data, Day));
            foreach (WalkSpotKind k in Enum.GetValues(typeof(WalkSpotKind)))
            {
                float v = WalkMind.Interest(Spot(k), null, data, Day);
                Assert.That(v, Is.InRange(0.4f, 2.4f), k.ToString());
                Assert.IsFalse(string.IsNullOrEmpty(WalkMind.SpotName(k)));
            }
        }

        [Test]
        public void Interest_LikedSpot_PullsHarder_RainPrefersShelter()
        {
            var t = Traits();
            var data = new WalkData();
            float before = WalkMind.Interest(Spot(WalkSpotKind.Flowers, 3), t, data, Day);
            while (data.SpotLikes.Count <= 3) data.SpotLikes.Add(0f);
            data.SpotLikes[3] = 2f;
            Assert.Greater(WalkMind.Interest(Spot(WalkSpotKind.Flowers, 3), t, data, Day), before + 0.3f, "chỗ bé thích: muốn ghé hơn");
            WalkConditions rain = Day;
            rain.Rain = true;
            Assert.Less(WalkMind.Interest(Spot(WalkSpotKind.Meadow), t, new WalkData(), rain), WalkMind.Interest(Spot(WalkSpotKind.Meadow), t, new WalkData(), Day));
            Assert.Greater(WalkMind.Interest(Spot(WalkSpotKind.Willow), t, new WalkData(), rain), WalkMind.Interest(Spot(WalkSpotKind.Willow), t, new WalkData(), Day));
        }

        [Test]
        public void Interest_CuriousPetDrawnToUnvisited()
        {
            var curious = Traits((TraitKind.Curious, 1f));
            var visited = new WalkData();
            visited.SpotLikes.Add(0.1f);
            Assert.Greater(WalkMind.Interest(Spot(WalkSpotKind.Mushrooms), curious, new WalkData(), Day),
                           WalkMind.Interest(Spot(WalkSpotKind.Mushrooms), curious, visited, Day), "chỗ chưa tới bao giờ: bé tò mò muốn ghé");
        }

        // ---------------------------------------------------------------- học sau chuyến

        [Test]
        public void Learn_Likes_Decay_Favourite_Forks_Courage_Hours()
        {
            var d = new WalkData();
            var trip = new WalkTrip { Minutes = 5f };
            trip.Spots.Add(2);
            trip.MomentSpots.Add(2);
            trip.Inspected.Add(4);
            trip.ForkPicks.Add(0 * 2 + 1);
            trip.Moments.Add((int)WalkMoment.FrogJump);
            trip.Moments.Add((int)WalkMoment.SniffFlower);
            Assert.AreEqual(-1, WalkMind.Favourite(d));
            bool fav = WalkMind.Learn(d, trip, 17);
            Assert.That(d.SpotLikes[2], Is.EqualTo(0.5f).Within(1e-4f));
            Assert.That(d.SpotLikes[4], Is.EqualTo(0.1f).Within(1e-4f));
            Assert.IsFalse(fav, "1 chuyến chưa đủ thành chỗ thích nhất");
            Assert.AreEqual(1, WalkMind.Picked(d, 0, 1));
            Assert.Greater(d.Courage, 0f, "nghe tiếng ếch: quen dần");
            Assert.AreEqual(1, d.Hours[17]);

            bool became = false;
            for (int i = 0; i < 3; i++) became |= WalkMind.Learn(d, trip, 17);
            Assert.IsTrue(became);
            Assert.AreEqual(2, WalkMind.Favourite(d), "chỗ hay có chuyện vui thành chỗ thích nhất");
            Assert.AreEqual(1.6f, WalkMind.LingerScale(new WalkSpot { Id = 2 }, d), 1e-4f, "chỗ thích nhất: nán lâu hơn");
            Assert.AreEqual(1f, WalkMind.LingerScale(new WalkSpot { Id = 9 }, d), 1e-4f);

            float like4 = d.SpotLikes[4];
            WalkMind.Learn(d, new WalkTrip { Minutes = 5f }, 17);
            Assert.Less(d.SpotLikes[4], like4, "lâu không ghé thì phai dần");
            for (int i = 0; i < 40; i++) WalkMind.Learn(d, trip, 17);
            Assert.LessOrEqual(d.SpotLikes[2], 3f, "có trần");
            Assert.LessOrEqual(d.Courage, 5f);
        }

        [Test]
        public void Learn_IgnoresJunk()
        {
            var d = new WalkData { SpotLikes = null, ForkPicks = null, Hours = null };
            var trip = new WalkTrip { Minutes = 0.5f };
            trip.Spots.Add(-3);
            trip.Spots.Add(99999);
            trip.ForkPicks.Add(-1);
            Assert.DoesNotThrow(() => WalkMind.Learn(d, trip, 30));
            Assert.AreEqual(0, d.SpotLikes.Count);
            Assert.AreEqual(0, d.Hours.Count, "chuyến dưới 1 phút / giờ sai không tính giờ quen");
            Assert.IsFalse(WalkMind.Learn(null, trip, 1));
        }

        [Test]
        public void UsualHour_NeedsThreeTripsAroundSameHour()
        {
            var d = new WalkData();
            var trip = new WalkTrip { Minutes = 5f };
            Assert.AreEqual(-1, WalkMind.UsualHour(d));
            WalkMind.Learn(d, trip, 18);
            WalkMind.Learn(d, trip, 9);
            Assert.AreEqual(-1, WalkMind.UsualHour(d));
            WalkMind.Learn(d, trip, 18);
            WalkMind.Learn(d, trip, 17);
            Assert.AreEqual(18, WalkMind.UsualHour(d));
        }

        // ---------------------------------------------------------------- ngã rẽ

        private static int Share(WalkMap map, WalkFork fork, Func<TraitKind, float> t, WalkData d, bool tired, int seeds = 200)
        {
            int first = 0;
            for (int s = 0; s < seeds; s++)
                if (WalkMind.DecideFork(map, fork, t, d, Day, tired, null, new Random(s)) == 0) first++;
            return first;
        }

        [Test]
        public void DecideFork_ValidBranch_Favourite_Curious_Lazy()
        {
            WalkMap map = WalkMap.For(WalkRoute.HillsAndStream);
            WalkFork fork = map.Forks[0];
            var t = Traits();
            for (int s = 0; s < 30; s++)
            {
                int b = WalkMind.DecideFork(map, fork, t, new WalkData(), Day, false, null, new Random(s));
                Assert.That(b, Is.InRange(0, fork.Edges.Length - 1));
            }

            // chỗ thích nhất nằm trên lối 2: bé hay rẽ lối đó
            List<WalkSpot> second = WalkMind.BranchSpots(map, fork.Edges[1], out float len1);
            List<WalkSpot> first = WalkMind.BranchSpots(map, fork.Edges[0], out float len0);
            Assert.IsNotEmpty(second);
            Assert.IsNotEmpty(first);
            var fav = new WalkData();
            while (fav.SpotLikes.Count <= second[0].Id) fav.SpotLikes.Add(0f);
            fav.SpotLikes[second[0].Id] = 2.5f;
            Assert.Less(Share(map, fork, t, fav, false), 60, "lối có chỗ thích nhất được chọn nhiều hơn hẳn");

            // tò mò: lối ít đi hấp dẫn; ít tò mò: quen lối cũ
            var habit = new WalkData();
            for (int i = 0; i < 8; i++) habit.ForkPicks.Add(0);
            habit.ForkPicks[0] = 6;   // lối 1 đi 6 lần, lối 2 chưa đi
            var curious = Traits((TraitKind.Curious, 1f), (TraitKind.Lazy, 0.5f));
            var homebody = Traits((TraitKind.Curious, 0f), (TraitKind.Lazy, 0.5f));
            Assert.Less(Share(map, fork, curious, habit, false), Share(map, fork, homebody, habit, false), "bé tò mò thử lối mới");

            // mỏi chân: lối ngắn hơn
            int shortIdx = len0 <= len1 ? 0 : 1;
            int restedShort = Share(map, fork, t, new WalkData(), false);
            int tiredShort = Share(map, fork, t, new WalkData(), true);
            if (shortIdx == 0) Assert.Greater(tiredShort, restedShort);
            else Assert.Less(tiredShort, restedShort);
        }

        [Test]
        public void DecideFork_PlannedMomentPulls()
        {
            WalkMap map = WalkMap.For(WalkRoute.HillsAndStream);
            WalkFork fork = map.Forks[1];
            int none = 0, planned = 0;
            for (int s = 0; s < 200; s++)
            {
                if (WalkMind.DecideFork(map, fork, Traits(), new WalkData(), Day, false, e => 0, new Random(s)) == 1) none++;
                if (WalkMind.DecideFork(map, fork, Traits(), new WalkData(), Day, false, e => e == fork.Edges[1] ? 2 : 0, new Random(s)) == 1) planned++;
            }
            Assert.Greater(planned, none, "lối có chuyện hay đang chờ: bé hay rẽ");
            Assert.AreEqual(-1, WalkMind.DecideFork(map, null, null, null, Day, false, null, null));
        }

        // ---------------------------------------------------------------- bạn thú, dạn dĩ

        [Test]
        public void Friends_AfterThreeMeetings_StartleFadesWithCourage()
        {
            Assert.IsFalse(WalkMind.IsFriend(2));
            Assert.IsTrue(WalkMind.IsFriend(3));
            Assert.IsTrue(WalkMind.Startling((int)WalkMoment.FrogJump));
            Assert.IsTrue(WalkMind.Startling((int)WalkMoment.DuckParade));
            Assert.IsFalse(WalkMind.Startling((int)WalkMoment.SniffFlower));
            Assert.AreEqual(0.0, WalkMind.StartleChance(1f, 0f), 1e-9, "bé dạn dĩ không giật mình");
            double timid = WalkMind.StartleChance(0f, 0f);
            Assert.Greater(timid, 0.5);
            Assert.Less(WalkMind.StartleChance(0f, 2f), timid);
            Assert.Less(WalkMind.StartleChance(0f, 5f), 0.15, "quen hẳn thì hầu như không giật mình");
            Assert.That(WalkMind.StartleChance(-3f, -1f), Is.InRange(0.0, 0.8));
        }

        // ---------------------------------------------------------------- lời nói

        [Test]
        public void Voice_AtMostThreeLines_OneEachThing_LastForImportant()
        {
            var v = new WalkVoice(3);
            Assert.IsTrue(v.Take(WalkTalk.Favourite, 4));
            Assert.IsFalse(v.Take(WalkTalk.Favourite, 4), "mỗi chuyện nói 1 lần");
            Assert.IsTrue(v.Take(WalkTalk.Startled, 10));
            Assert.IsFalse(v.Take(WalkTalk.Rest, 15), "lượt cuối dành cho chuyện quan trọng");
            Assert.IsTrue(v.Take(WalkTalk.Rare, 14));
            Assert.IsFalse(v.Take(WalkTalk.Friend, 2), "hết 3 câu");
            v.Refund();
            Assert.IsTrue(v.Take(WalkTalk.Friend, 2), "LLM không viết được thì trả lượt");
            Assert.AreEqual(3, v.Used);
        }

        [Test]
        public void Facts_OnlyGameFacts_ShortEnough_ForEveryTalk()
        {
            WalkConditions rain = WalkConditions.Plain(20f);
            rain.Rain = true;
            foreach (WalkTalk why in Enum.GetValues(typeof(WalkTalk)))
            {
                int value = why == WalkTalk.Friend ? (int)WalkCritter.Duck : why == WalkTalk.Favourite || why == WalkTalk.Rest
                    ? (int)WalkSpotKind.Bench : (int)WalkMoment.FrogJump;
                string f = WalkMind.Facts(why, value, 4, rain);
                StringAssert.Contains("Đồi Cỏ và Suối", f);
                StringAssert.Contains("mưa", f);
                Assert.LessOrEqual(f.Length, MindPrompts.SayFactsChars, why + ": " + f);
            }
            StringAssert.Contains("vịt", WalkMind.Facts(WalkTalk.Friend, (int)WalkCritter.Duck, 4, Day));
            StringAssert.Contains("lần thứ 4", WalkMind.Facts(WalkTalk.Friend, (int)WalkCritter.Duck, 4, Day));
            StringAssert.Contains("ghế gỗ", WalkMind.Facts(WalkTalk.Rest, (int)WalkSpotKind.Bench, 0, Day));
            StringAssert.Contains("ếch", WalkMind.Facts(WalkTalk.Startled, (int)WalkMoment.FrogJump, 0, Day));
            Assert.AreEqual(VoiceMood.Hello, WalkMind.MoodOf(WalkTalk.Friend));
        }
    }

    /// <summary>Mốc 5 phần nối vào game: WalkService học + báo, giờ quen đi dạo (bé nhắc, ra cổng chờ), nhật ký.</summary>
    public class WalkMindServiceTests
    {
        private GardenFixture _f;
        private WalkService _walks;
        private readonly List<WalkDone> _done = new List<WalkDone>();

        [SetUp]
        public void SetUp()
        {
            _f = new GardenFixture();
            _walks = new WalkService(_f.Pets, _f.Evo, _f.Health, _f.Time, _f.Bus, toLocal: utc => utc);
            _done.Clear();
            _f.Bus.Subscribe<WalkDone>(e => _done.Add(e));
            _f.Pets.SetNeedForDebug(NeedType.Energy, 90f);
        }

        private WalkTrip Trip(params WalkMoment[] moments)
        {
            var t = new WalkTrip { Minutes = 5f };
            foreach (WalkMoment m in moments) t.Moments.Add((int)m);
            return t;
        }

        [Test]
        public void Finish_LearnsAndPublishesDetails()
        {
            WalkTrip trip = Trip(WalkMoment.FrogJump, WalkMoment.WatchFish);
            trip.Critters.Add((int)WalkCritter.Frog);
            trip.Spots.Add(1);
            trip.MomentSpots.Add(1);
            trip.Startles = 1;
            trip.Braved = 0;
            trip.Favourite = true;
            _walks.Finish(trip);
            Assert.AreEqual(1, _done.Count);
            WalkDone e = _done[0];
            CollectionAssert.AreEqual(new[] { (int)WalkMoment.FrogJump, (int)WalkMoment.WatchFish }, e.MomentList);
            CollectionAssert.AreEqual(new[] { (int)WalkCritter.Frog }, e.CritterList);
            Assert.AreEqual(1, e.Startles);
            Assert.IsTrue(e.Favourite);
            Assert.Greater(_walks.Data.SpotLikes[1], 0f, "Brain nhớ góc nhỏ bé vui");
            Assert.Greater(_walks.Data.Courage, 0f);
            Assert.AreEqual(1, _walks.Data.Hours[_f.Time.UtcNow.Hour], "nhớ giờ hay đi dạo");
        }

        [Test]
        public void Finish_ThirdMeeting_BecomesFriend_InBrainMemories()
        {
            BrainData b = _f.Pets.Brain;
            for (int i = 0; i < 3; i++)
            {
                WalkTrip t = Trip(WalkMoment.DuckParade);
                t.Critters.Add((int)WalkCritter.Duck);
                _walks.Finish(t);
                bool has = b.Memories.Exists(m => m.Text.Contains("bạn quen") && m.Text.Contains("vịt"));
                Assert.AreEqual(i == 2, has, "lần gặp thứ " + (i + 1));
            }
            Assert.IsTrue(_walks.IsFriend(WalkCritter.Duck));
        }

        [Test]
        public void Finish_FavouriteAndFirstBrave_RememberedOnce()
        {
            BrainData b = _f.Pets.Brain;
            for (int i = 0; i < 4; i++)
            {
                WalkTrip t = Trip(WalkMoment.SniffFlower);
                t.MomentSpots.Add(0);
                t.Spots.Add(0);
                _walks.Finish(t);
            }
            Assert.AreEqual(0, _walks.Favourite);
            Assert.AreEqual(1, b.Memories.FindAll(m => m.Text.Contains("thích nhất khi đi dạo")).Count);

            WalkTrip brave = Trip(WalkMoment.FrogJump);
            brave.Braved = 1;
            _walks.Finish(brave);
            _walks.Finish(brave);
            Assert.AreEqual(1, b.Memories.FindAll(m => m.Text.Contains("không còn giật mình")).Count);
            Assert.IsTrue(_walks.Data.BravedOnce);
        }

        [Test]
        public void ServiceHelpers_UsePetTraits()
        {
            BrainData b = _f.Pets.Brain;
            b.Traits[(int)TraitKind.Brave] = 1f;
            Assert.AreEqual(0.0, _walks.StartleChance, 1e-9);
            b.Traits[(int)TraitKind.Brave] = 0f;
            Assert.Greater(_walks.StartleChance, 0.5);
            b.Traits[(int)TraitKind.Lazy] = 1f;
            var bench = new WalkSpot { Id = 5, Kind = WalkSpotKind.Bench, Rest = true };
            float lazy = _walks.Interest(bench, WalkConditions.Plain(10f));
            b.Traits[(int)TraitKind.Lazy] = 0f;
            Assert.Greater(lazy, _walks.Interest(bench, WalkConditions.Plain(10f)));
        }

        [Test]
        public void Brain_WalkHabit_RemindsAndExpects_NoTrustLossWhenMissed()
        {
            var brain = new BrainService(_f.Pets, _f.Time, _f.Bus, utc => utc);
            var expects = new List<PetExpects>();
            _f.Bus.Subscribe<PetExpects>(e => expects.Add(e));
            DateTime Day(int d, int h, int m) => GardenFixture.T0.Date.AddDays(d).AddHours(h).AddMinutes(m);
            for (int d = 1; d <= 3; d++)
            {
                _f.Time.UtcNow = Day(d, 18, 0);
                _f.Pets.SetNeedForDebug(NeedType.Energy, 90f);
                _walks.Finish(Trip(WalkMoment.SniffFlower));
            }
            BrainData b = _f.Pets.Brain;
            Assert.AreEqual(18 * 60, OwnerRules.SureMinute(b.Owner, OwnerAct.Walk), "bé biết giờ bạn hay dẫn đi dạo");
            CollectionAssert.Contains(BrainRules.HabitLines(b), "Bạn hay dẫn bé đi dạo lúc 18:00");
            Assert.AreEqual(MindCue.RemindWalk, BrainService.RemindCue(OwnerAct.Walk));

            _f.Time.UtcNow = Day(4, 17, 35);
            brain.Update();
            Assert.IsTrue(expects.Exists(e => e.Act == OwnerAct.Walk), "bé tự nhắc trước giờ đi dạo");
            Assert.AreEqual(OwnerAct.Walk, brain.Expecting);

            float trust = b.Trust;
            _f.Time.UtcNow = Day(4, 21, 0);
            brain.Update();
            Assert.AreEqual(trust, b.Trust, 1e-6f, "đi dạo là thư giãn: bạn bận thì bé không giận");
            Assert.AreEqual(0, b.Owner.Missed[(int)OwnerAct.Walk]);
        }

        [Test]
        public void Instinct_WaitsAtWalkGate_TapToGo()
        {
            bool can = true;
            var inst = new InstinctService(_f.Pets, _f.Time, _f.Bus, _f.Layout, new SeededRandom(5), utc => utc)
            {
                Expecting = () => OwnerAct.Walk, CanWalk = () => can,
            };
            InstinctChoice c = inst.Choose(new Vector2(0f, 0f));
            Assert.IsNotNull(c);
            Assert.AreEqual(PetDrive.WaitWalk, c.Drive);
            Assert.IsTrue(c.LookAtPlayer);
            Assert.Less(Vector2.Distance(c.Target.Value, _f.Layout.Get(ZoneType.Adventure).UsePoint), 1f);
            Assert.IsTrue(inst.WaitingForWalk);
            _f.Time.Advance(TimeSpan.FromMinutes(2));
            Assert.IsFalse(inst.WaitingForWalk, "chờ một lúc rồi thôi");

            var tired = new InstinctService(_f.Pets, _f.Time, _f.Bus, _f.Layout, new SeededRandom(5), utc => utc)
            {
                Expecting = () => OwnerAct.Walk, CanWalk = () => false,
            };
            InstinctChoice d = tired.Choose(new Vector2(0f, 0f));
            Assert.IsTrue(d == null || d.Drive != PetDrive.WaitWalk, "mệt / ốm: không ra cổng chờ");
        }

        [Test]
        public void Diary_KeepsWalkMoments_AndBravery()
        {
            var diary = new DiaryService(_f.Pets, _f.Time, _f.Bus, utc => utc);
            WalkTrip t = Trip(WalkMoment.WatchFish, WalkMoment.FrogJump);
            t.Braved = 1;
            _walks.Finish(t);
            DiaryDay d = _f.Pets.Bond.DiaryToday;
            Assert.IsNotNull(d);
            CollectionAssert.AreEqual(new[] { (int)WalkMoment.WatchFish, (int)WalkMoment.FrogJump }, d.Moments);
            Assert.IsTrue(d.Braved);
            _f.Time.Advance(TimeSpan.FromDays(1));
            _f.Bus.Publish(new WalkDone(0, 5f, 0, 0, -1, true));   // sang ngày mới: trang hôm qua được viết
            DiaryEntry e = System.Linq.Enumerable.FirstOrDefault(diary.Entries, x => x.Facts != null && x.Facts.Contains("ngắm cá"));
            Assert.IsNotNull(e, "nhật ký kể chuyện trên đường đi dạo");
            StringAssert.Contains("không còn giật mình", e.Facts);
            diary.Dispose();
        }
    }
}
