using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Khám phá khi đi dạo (23/12): bé đánh hơi ra lối cỏ, rủ bạn vào chốn nhỏ; theo thì vào, không theo thì đi tiếp, không có gì để thua.</summary>
    public sealed class WalkExploreTests
    {
        private static WalkMap Map => WalkMap.For(WalkRoute.HillsAndStream);
        private const float Dt = 1f / 30f;

        private static WalkRunner Make(int seed, Func<int, int> visits, float eager = 0f) =>
            new WalkRunner(Map, new WalkRunnerConfig { Seed = seed }) { NookVisits = visits, Eager = k => eager };

        private static List<WalkEvent> Run(WalkRunner r, Action<WalkRunner> each = null, float maxSeconds = 1500f)
        {
            var all = new List<WalkEvent>();
            for (float t = 0f; t < maxSeconds && !r.Done; t += Dt)
            {
                r.Tick(Dt);
                all.AddRange(r.Events);
                r.Events.Clear();
                each?.Invoke(r);
            }
            return all;
        }

        [Test]
        public void FirstTrip_ThePetFindsTheSwing_AndLeadsTheWayByItself()
        {
            var minutes = new List<float>();
            for (int seed = 1; seed <= 60; seed++)
            {
                WalkRunner r = Make(seed, _ => 0, 1f);
                List<WalkEvent> e = Run(r);
                Assert.That(r.Done, Is.True);
                WalkEvent call = e.First(x => x.Kind == WalkEventKind.NookCall), found = e.First(x => x.Kind == WalkEventKind.NookArrive);
                Assert.That(call.Value, Is.EqualTo((int)NookAct.Swing), "chốn đầu tiên nằm trước ngã rẽ: chuyến nào cũng đi ngang");
                Assert.That(found.Value, Is.EqualTo((int)NookAct.Swing));
                Assert.That(found.Auto, Is.True, "lần đầu tìm ra");
                Assert.That(e.First(x => x.Kind == WalkEventKind.NookEnter).Auto, Is.True, "bạn không chạm thì bé tự dẫn vào");
                Assert.That(r.Nooks.Count, Is.InRange(1, 2));
                minutes.Add(r.Elapsed / 60f);
            }
            TestContext.Out.WriteLine($"phút: {minutes.Min():F1}–{minutes.Max():F1} (tb {minutes.Average():F1})");
            Assert.That(minutes.Min(), Is.GreaterThanOrEqualTo(4f));
            Assert.That(minutes.Average(), Is.LessThanOrEqualTo(8f));
            Assert.That(minutes.Max(), Is.LessThanOrEqualTo(9f));
        }

        [Test]
        public void IgnoringTheCall_JustWalksOn()
        {
            for (int seed = 1; seed <= 30; seed++)
            {
                WalkRunner r = Make(seed, _ => 0);
                float s = -1f, waited = 0f;
                List<WalkEvent> e = Run(r, x =>
                {
                    if (x.Phase == WalkPhase.Sniff)
                    {
                        s = x.S;
                        waited += Dt;
                        Assert.That(x.Nook, Is.Not.Null);
                        Assert.That(x.NearNook, Is.SameAs(x.Nook));
                    }
                });
                Assert.That(s, Is.GreaterThan(0f));
                Assert.That(r.Nooks, Is.Empty);
                Assert.That(r.Calls, Is.InRange(1, r.Config.NookCalls));
                Assert.That(e.Count(x => x.Kind == WalkEventKind.NookPass), Is.EqualTo(r.Calls));
                Assert.That(waited, Is.InRange(r.Calls * (r.Config.NookWait - 0.2f), r.Calls * (r.Config.NookWait + 0.2f)));
                Assert.That(r.ToTrip().Nooks, Is.Empty);
            }
        }

        [Test]
        public void FollowingTheCall_TrailInSitTrailOut_BackWhereItLeft()
        {
            WalkRunner r = Make(5, _ => 0);
            var phases = new List<WalkPhase>();
            Vector2 last = r.Pos;
            float jump = 0f;
            string where = "";
            Run(r, x =>
            {
                if (x.Phase == WalkPhase.Sniff) Assert.That(x.EnterNook(x.Nook.Id), Is.True);
                if (phases.Count == 0 || phases[phases.Count - 1] != x.Phase) phases.Add(x.Phase);
                if (Vector2.Distance(last, x.Pos) > jump)
                {
                    jump = Vector2.Distance(last, x.Pos);
                    where = $"{x.Phase} đoạn {x.Edge} @{x.S:F1}";
                }
                last = x.Pos;
                if (x.InNook) Assert.That(x.Nook, Is.Not.Null);
                if (x.Phase == WalkPhase.AtNook) Assert.That(Vector2.Distance(x.Pos, x.Nook.Stand), Is.LessThan(0.02f));
            });
            Assert.That(jump, Is.LessThan(0.12f), "bé không nhảy cóc giữa các nhịp: " + where);
            int i = phases.IndexOf(WalkPhase.TrailIn);
            Assert.That(phases.Skip(i).Take(4), Is.EqualTo(new[] { WalkPhase.TrailIn, WalkPhase.AtNook, WalkPhase.TrailOut, WalkPhase.Walking }));
            Assert.That(r.Nooks, Does.Contain((int)NookAct.Swing));
            Assert.That(r.ToTrip().Nooks, Is.EqualTo(r.Nooks));
        }

        [Test]
        public void EveryNook_CanBeEnteredFromThePath_WithoutWadingOrJumping()
        {
            foreach (WalkNook k in Map.Nooks)
            {
                bool done = false;
                for (int seed = 1; seed <= 40 && !done; seed++)
                {
                    WalkRunner r = Make(seed, _ => 3);
                    Vector2 last = r.Pos;
                    Run(r, x =>
                    {
                        if (!done && x.NearNook != null && x.NearNook.Id == k.Id && x.Phase == WalkPhase.Walking) x.EnterNook(k.Id);
                        Assert.That(Vector2.Distance(last, x.Pos), Is.LessThan(0.12f), $"{k.Name}: {x.Phase} đoạn {x.Edge} @{x.S:F1}");
                        last = x.Pos;
                        if (x.InNook && Map.Water(x.Pos.X, x.Pos.Y, out float surface))
                            Assert.That(Map.FootY(x.Pos.X, x.Pos.Y), Is.GreaterThan(surface), k.Name + ": chân khô");
                        if (x.Phase == WalkPhase.AtNook && x.Nook.Id == k.Id)
                        {
                            done = true;
                            x.LeaveNook();
                        }
                    });
                }
                Assert.That(done, Is.True, k.Name + " vào được từ đường mòn");
            }
        }

        [Test]
        public void SittingAtANook_EndsWhenQuiet_WaitsWhileBusy_ButNotForever()
        {
            float Sit(Action<WalkRunner, float> each)
            {
                WalkRunner r = Make(9, _ => 0);
                float sat = 0f;
                bool was = false;
                for (int i = 0; i < 30 * 900 && !r.Done; i++)
                {
                    r.Tick(Dt);
                    if (r.Phase == WalkPhase.Sniff) r.EnterNook(r.Nook.Id);
                    if (r.Phase == WalkPhase.AtNook)
                    {
                        was = true;
                        sat += Dt;
                        each?.Invoke(r, sat);
                    }
                    else if (was) return sat;
                }
                return sat;
            }
            var c = new WalkRunnerConfig();
            Assert.That(Sit(null), Is.EqualTo(c.NookQuiet).Within(0.2f), "bạn không chạm gì: ngồi một lúc rồi đi");
            Assert.That(Sit((r, t) => { if (t < 60f) r.TouchNook(); }), Is.EqualTo(60f + c.NookQuiet).Within(0.3f), "còn chạm thì còn ngồi, bao lâu cũng được");
            Assert.That(Sit((r, t) => r.NookBusy = true), Is.EqualTo(c.NookIdle).Within(0.2f), "bỏ máy đó thì bé cũng đi tiếp");
            Assert.That(Sit((r, t) => { if (t > 3f) r.StandUp(); }), Is.EqualTo(3f).Within(0.2f), "nút Đi tiếp");
        }

        [Test]
        public void Calls_NewPlacesFirst_KnownOnlyWhenNothingNewAhead()
        {
            int again = 0, trips = 120;
            for (int seed = 1; seed <= trips; seed++)
            {
                // đã biết xích đu, còn lại chưa biết: phía trước luôn còn chỗ mới nên không rủ lại chỗ cũ
                List<WalkEvent> e = Run(Make(seed, id => id == (int)NookAct.Swing ? 2 : 0));
                Assert.That(e.Where(x => x.Kind == WalkEventKind.NookCall).All(x => x.Value != (int)NookAct.Swing), Is.True);
                Assert.That(e.Any(x => x.Kind == WalkEventKind.NookCall), Is.True, "lối nào cũng có ít nhất 1 chốn mới");
                // biết hết: thỉnh thoảng rủ quay lại 1 chỗ
                e = Run(Make(seed, _ => 2));
                int calls = e.Count(x => x.Kind == WalkEventKind.NookCall);
                Assert.That(calls, Is.LessThanOrEqualTo(3));
                if (calls > 0) again++;
            }
            Assert.That(again, Is.InRange(trips / 3, trips - 1), "chỗ quen vẫn được rủ lại, nhưng không phải chuyến nào cũng vậy");
        }

        [Test]
        public void AtMostTwoPlacesPerTrip_EvenWhenAlwaysFollowing_TripStaysShort()
        {
            var minutes = new List<float>();
            for (int seed = 1; seed <= 60; seed++)
            {
                WalkRunner r = Make(seed, _ => 0);
                Run(r, x => { if (x.Phase == WalkPhase.Sniff) x.EnterNook(x.Nook.Id); });
                Assert.That(r.Nooks.Count, Is.InRange(1, r.Config.NookMax));
                Assert.That(r.Nooks.Distinct().Count(), Is.EqualTo(r.Nooks.Count));
                minutes.Add(r.Elapsed / 60f);
            }
            TestContext.Out.WriteLine($"phút: {minutes.Min():F1}–{minutes.Max():F1} (tb {minutes.Average():F1})");
            Assert.That(minutes.Average(), Is.LessThanOrEqualTo(8f));
            Assert.That(minutes.Max(), Is.LessThanOrEqualTo(9f));
        }

        [Test]
        public void AllEightPlaces_FoundWithinAFewDays()
        {
            var days = new List<int>();
            for (int player = 1; player <= 20; player++)
            {
                var book = new int[Map.Nooks.Count];
                int trips = 0;
                while (book.Any(v => v == 0) && trips < 40)
                {
                    WalkRunner r = Make(player * 100 + trips, id => book[id]);
                    r.DecideFork = null;
                    r.Plan = WalkMoments.Plan(Map, WalkConditions.Plain(10f), _ => 0.5f, null, new Random(player * 7 + trips));
                    Run(r, x => { if (x.Phase == WalkPhase.Sniff) x.EnterNook(x.Nook.Id); });
                    foreach (int k in r.Nooks) book[k]++;
                    trips++;
                }
                days.Add(trips);
            }
            TestContext.Out.WriteLine($"chuyến để tìm đủ 8 chốn: {days.Min()}–{days.Max()} (tb {days.Average():F1})");
            Assert.That(days.Min(), Is.GreaterThanOrEqualTo(4), "không lộ hết trong 1 buổi");
            Assert.That(days.Max(), Is.LessThanOrEqualTo(16));
        }

        [Test]
        public void TappingElsewhereDuringTheCall_WalksOn_FarTapKeepsWaiting()
        {
            WalkRunner r = Make(3, _ => 0);
            Run(r, x =>
            {
                if (x.Phase != WalkPhase.Sniff) return;
                Assert.That(x.Inspect(-1), Is.False);
                Assert.That(x.Phase, Is.EqualTo(WalkPhase.Sniff), "chạm hụt không làm bé thôi rủ");
                x.PassNook();
                Assert.That(x.Phase, Is.EqualTo(WalkPhase.Walking));
                Assert.That(x.Nook, Is.Null);
                x.GoHome();
            });
            Assert.That(r.Done, Is.True);
        }

        // ------------------------------------------------------------------ lời kể

        [Test]
        public void BookTexts_ShortKindAndSpoilerFree()
        {
            Assert.That(NookBook.Count, Is.EqualTo(Map.Nooks.Count));
            foreach (NookAct a in Enum.GetValues(typeof(NookAct)))
            {
                string name = NookBook.Name((int)a);
                Assert.That(name, Is.Not.Null.And.Not.Empty);
                foreach (string text in new[] { NookBook.Sense(a, "Kem"), NookBook.Story(a), NookBook.Clue(a), NookBook.Scene(a) })
                {
                    Assert.That(text, Is.Not.Null.And.Not.Empty);
                    Assert.That(text.Length, Is.LessThanOrEqualTo(90), text);
                }
                Assert.That(NookBook.Sense(a, "Kem"), Does.StartWith("Kem"));
                Assert.That(NookBook.Clue(a), Does.Not.Contain(name), "gợi ý không nói tên chỗ chưa tìm ra");
            }
            Assert.That(Enum.GetValues(typeof(NookAct)).Cast<NookAct>().Select(NookBook.Clue).Distinct().Count(), Is.EqualTo(NookBook.Count));
            Assert.That(NookBook.Name(-1), Is.Null);
            Assert.That(NookBook.Name(99), Is.Null);
        }
    }

    /// <summary>Về nhà: chốn nhỏ vào sổ, vào kỷ niệm, lên bưu thiếp.</summary>
    public sealed class WalkExploreServiceTests
    {
        private GardenFixture _f;
        private WalkService _walks;
        private WalkDone _done;

        [SetUp]
        public void SetUp()
        {
            _f = new GardenFixture();
            _walks = new WalkService(_f.Pets, _f.Evo, _f.Health, _f.Time, _f.Bus, toLocal: utc => utc);
            _f.Bus.Subscribe<WalkDone>(e => _done = e);
            _f.Pets.SetNeedForDebug(NeedType.Mood, 40f);
        }

        private static WalkTrip Trip(params NookAct[] nooks)
        {
            var t = new WalkTrip { Minutes = 5f };
            foreach (NookAct k in nooks) t.Nooks.Add((int)k);
            return t;
        }

        [Test]
        public void Finish_CountsPlaces_FirstFindIsRemembered()
        {
            Assert.That(_walks.NooksFound, Is.Zero);
            Assert.That(_walks.NookEager(Map0), Is.EqualTo(1f), "chưa biết chốn nào: bé tự dẫn vào");
            WalkResult r = _walks.Finish(Trip(NookAct.Swing, NookAct.Breathe, NookAct.Swing));
            Assert.That(r.NewNooks, Is.EqualTo(new[] { 0, 1 }));
            Assert.That(r.Nooks, Is.EqualTo(new[] { 0, 1 }), "vào 1 chỗ 2 lần trong chuyến chỉ tính 1");
            Assert.That(_walks.NookVisits(0), Is.EqualTo(1));
            Assert.That(_walks.NooksFound, Is.EqualTo(2));
            Assert.That(_done.NookList, Is.EqualTo(new[] { 0, 1 }));
            Assert.That(MemoryLog.Has(_f.Pets.Bond, MemoryKind.NewLandmark, WalkRules.NookMemoryValue(0)), Is.True);
            StringAssert.Contains(NookBook.Name(0), MemoryLog.Text(_f.Pets.Bond.Memories.Find(m => m.Kind == MemoryKind.NewLandmark), "Kem"));

            int memories = _f.Pets.Bond.Memories.Count;
            r = _walks.Finish(Trip(NookAct.Swing));
            Assert.That(r.NewNooks, Is.Empty);
            Assert.That(_walks.NookVisits(0), Is.EqualTo(2));
            Assert.That(_f.Pets.Bond.Memories.Count, Is.EqualTo(memories), "ghé lại không thêm kỷ niệm mới");
            Assert.That(_walks.NookEager(Map0), Is.LessThan(1f));
        }

        private static WalkNook Map0 => WalkMap.For(WalkRoute.HillsAndStream).Nooks[0];

        [Test]
        public void Postcard_ShowsThePlace_WhenThePhotoIsThere()
        {
            WalkTrip t = Trip(NookAct.Cairn);
            t.Moments.Add((int)WalkMoment.SniffFlower);
            Assert.That(_walks.Finish(t).Postcard.Nook, Is.EqualTo((int)NookAct.Cairn), "không chọn ảnh nào: chốn vừa tìm ra lên bưu thiếp");
            StringAssert.Contains(NookBook.Name((int)NookAct.Cairn), WalkMind.PostcardStamp(_walks.Data.Postcards.Last()));

            t = Trip(NookAct.Cairn);
            t.Moments.Add((int)WalkMoment.SniffFlower);
            t.BestMoment = (int)WalkMoment.SniffFlower;
            WalkResult r = _walks.Finish(t);
            Assert.That(r.Postcard.Nook, Is.EqualTo(-1), "ảnh là khoảnh khắc khác");
            Assert.That(r.Postcard.Moment, Is.EqualTo((int)WalkMoment.SniffFlower));

            t = Trip(NookAct.LeafBoat);
            t.BestNook = (int)NookAct.LeafBoat;
            t.Moments.Add((int)WalkMoment.SniffFlower);
            r = _walks.Finish(t);
            Assert.That(r.Postcard.Nook, Is.EqualTo((int)NookAct.LeafBoat));
            Assert.That(r.Postcard.Moment, Is.EqualTo(-1), "ảnh ở chốn nhỏ thì không ghi khoảnh khắc khác");
            StringAssert.Contains("ao sen", _walks.PostcardFacts(r));
        }

        [Test]
        public void Places_MakeThePetHappy_LikeMoments_Capped()
        {
            float plain = _walks.Finish(Trip()).MoodGained;
            _f.Pets.SetNeedForDebug(NeedType.Mood, 40f);
            float one = _walks.Finish(Trip(NookAct.Glow)).MoodGained;
            Assert.That(one, Is.EqualTo(_walks.Config.LaterTripMood + _walks.Config.MomentMood).Within(0.6f));
            Assert.That(plain, Is.GreaterThan(one), "chuyến đầu ngày vẫn là chuyến vui nhất");
        }

        [Test]
        public void SavedBook_OldSaveHasNoPlaces_JunkIgnored()
        {
            var old = Newtonsoft.Json.JsonConvert.DeserializeObject<WalkData>("{\"Trips\":4,\"Postcards\":[{\"Day\":\"2026-12-01\",\"Hour\":9}]}");
            Assert.That(old.Nooks, Is.Not.Null.And.Empty);
            Assert.That(old.Postcards[0].Nook, Is.EqualTo(-1), "bưu thiếp cũ không bị gán nhầm chỗ");
            WalkTrip t = Trip();
            t.Nooks.AddRange(new[] { -1, 99, 3 });
            Assert.That(_walks.Finish(t).Nooks, Is.EqualTo(new[] { 3 }));
            string json = Newtonsoft.Json.JsonConvert.SerializeObject(_walks.Data);
            Assert.That(Newtonsoft.Json.JsonConvert.DeserializeObject<WalkData>(json).Nooks, Is.EqualTo(_walks.Data.Nooks));
        }
    }
}
