using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Online;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>G111: bé mang nét riêng sang nhà bạn và công viên; 2 bé khác tính gặp nhau thì cư xử khác nhau, máy nào cũng thấy như nhau.</summary>
    public class PetWaysTests
    {
        private static readonly DateTime Now = new DateTime(2027, 1, 2, 12, 0, 0, DateTimeKind.Utc);

        private static BrainData Raised(DemoLife life)
        {
            BrainData b = BrainRules.NewBrain(new HiddenGenes { Seed = 7, Personality = Personality.Calm });
            ThoughtDemo.Raise(b, life, Now, u => u);
            return b;
        }

        private static PetWays Warm => PetWays.Of(Raised(DemoLife.WaterBuddy), 3);
        private static PetWays Cold => PetWays.Of(Raised(DemoLife.NightLoner), 3);

        /// <summary>Energy, Close, Timid, Lazy, Curious, Groomer, Bold, Rival, Trust.</summary>
        private static PetWays Make(string axes, string quirks = "") => PetWays.Read("1" + axes + quirks);

        // ------------------------------------------------------------------ mã gửi đi

        [Test]
        public void Code_RoundTrips_AndCarriesOnlyMannerAndQuirks()
        {
            BrainData b = Raised(DemoLife.WaterBuddy);
            b.Rituals.Add(new Ritual { Cue = (int)RitualCue.Arrive, Act = (int)RitualAct.PawWave, Why = "vì bé thương mẹ" });
            b.Rituals.Add(new Ritual { Cue = (int)RitualCue.Won, Act = (int)RitualAct.Sing });
            PetWays w = PetWays.Of(b, 3);
            string code = w.Write();
            Assert.LessOrEqual(code.Length, PetWays.MaxLength);
            Assert.IsTrue(code.All(c => c < 128 && char.IsLetterOrDigit(c)), "chỉ chữ + số, không lọt lời bé nói: " + code);
            PetWays back = PetWays.Read(code);
            Assert.AreEqual(code, back.Write());
            Assert.AreEqual((int)RitualAct.PawWave, back.ActAt(RitualCue.Arrive));
            Assert.AreEqual((int)RitualAct.Sing, back.ActAt(RitualCue.Won));
            Assert.AreEqual(-1, back.ActAt(RitualCue.Rain));
            Manner live = MannerRules.Of(b, 3);
            Assert.AreEqual(live.Tap, back.Manner.Tap, "ở công viên bé vẫn đáp như ở nhà");
            Assert.AreEqual(live.Pace, back.Manner.Pace, 0.02f);
            CollectionAssert.AreEqual(MannerRules.Axes(w.Manner), MannerRules.Axes(back.Manner), "máy mình và máy bạn tính từ cùng 1 số");
        }

        [Test]
        public void Code_BadOrMissing_IsIgnored()
        {
            string ok = Warm.Write();
            Assert.IsNotNull(PetWays.Read(ok));
            foreach (string bad in new[] { null, "", "1", "2" + ok.Substring(1), ok + "0", ok + "9a", ok + "0z", ok.Replace(ok[1], '<'), "1AAAAAAAAZ", new string('1', 500), ok + "0a1a2a3a4a5a6a" })
                Assert.IsNull(PetWays.Read(bad), bad);
            Assert.IsNull(PetWays.Clean("<b>xin chào</b>"));
            Assert.IsNull(PetWays.Of(null, 2));
        }

        [Test]
        public void Ticket_ForFights_CarriesNothing_AndOldMessagesStillRead()
        {
            Assert.IsNull(NetTicket.From(new MatchTicket { PetName = "Kem", DnaCode = "" }).Ways);
            StringAssert.DoesNotContain("Ways", NetProto.Write(new NetTicket { PetName = "Kem" }), "không có thì không gửi");
            ParkPet old = NetProto.Read<ParkPet>("{\"N\":2,\"PetName\":\"Bơ\",\"Stage\":1}");
            Assert.IsNull(ParkCards.WaysOf(old), "máy chủ cũ: bé đi dáng chung, không lỗi");
            ParkPet card = ParkCards.Of(new NetTicket { PetName = "Bơ", Ways = Cold.Write() }, "Lan");
            Assert.AreEqual(Cold.Write(), ParkCards.WaysOf(card).Write());
            Assert.IsNull(ParkCards.Of(new NetTicket { PetName = "Bơ", Ways = "phá" }, "Lan").Ways);
        }

        // ------------------------------------------------------------------ hàng xóm

        [Test]
        public void Neighbours_EachHaveTheirOwnWay_SameOnEveryPhone()
        {
            var cfg = new GameConfig();
            var taps = new HashSet<TapStyle>();
            var codes = new HashSet<string>();
            for (int i = 0; i < 40; i++)
            {
                ParkPet p = ParkCards.Neighbour(i * 7919, 1000, 1 + i % 3, cfg);
                PetWays w = ParkCards.WaysOf(p);
                Assert.AreEqual(w.Write(), ParkCards.WaysOf(NetProto.Read<ParkPet>(NetProto.Write(p))).Write());
                taps.Add(w.Manner.Tap);
                codes.Add(w.Write());
                Assert.GreaterOrEqual(w.AnyAct, 0, "hàng xóm nào cũng có nết riêng");
            }
            Assert.GreaterOrEqual(taps.Count, 5, string.Join(",", taps));
            Assert.GreaterOrEqual(codes.Count, 38);
        }

        // ------------------------------------------------------------------ 2 bé gặp nhau

        private sealed class Meeting
        {
            public readonly MeetPet A, B;
            public readonly PlayDate Date;
            public readonly List<MeetBeat> Beats = new List<MeetBeat>();
            public readonly List<MeetAct> Done = new List<MeetAct>();
            public readonly List<string> Said = new List<string>();
            public float Time, WalkedA, WalkedB;

            public Meeting(PetWays a, PetWays b, int bond, ulong seed, MeetAct? only = null)
            {
                A = new MeetPet { Pos = PlayDate.Field + new Vector2(-2.4f, 0.2f), Walk = 0.9f, Run = 2.2f, Ways = a };
                B = new MeetPet { Pos = PlayDate.Field + new Vector2(2.4f, -0.2f), Walk = 0.9f, Run = 2.2f, Ways = b };
                Date = new PlayDate(A, B, "Kem", "Bơ", bond, new SeededRandom(seed), only);
                Date.Finished += Done.Add;
            }

            public void Tick(float dt = 1f / 30f)
            {
                Date.Update(dt);
                while (Date.TryBeat(out MeetBeat b)) Beats.Add(b);
                if (Said.Count == 0 || Said[Said.Count - 1] != Date.Say) Said.Add(Date.Say);
                WalkedA += Step(A, dt);
                WalkedB += Step(B, dt);
                Vector2 apart = Date.Apart();
                A.Pos += apart;
                B.Pos -= apart;
                Time += dt;
            }

            private static float Step(MeetPet p, float dt)
            {
                if (!p.Moving) return 0f;
                Vector2 d = p.Goal - p.Pos;
                float step = Math.Min(p.Speed * dt, d.Length());
                if (step > 1e-5f) p.Pos += d / d.Length() * step;
                return step;
            }

            public bool Until(MeetAct act, float seconds)
            {
                int had = Done.Count(d => d == act);
                for (float end = Time + seconds; Time < end;)
                {
                    Tick();
                    if (Done.Count(d => d == act) > had) return true;
                }
                return false;
            }
        }

        [Test]
        public void Greeting_BoldOneComes_ShyOneWaitsAndStepsBack()
        {
            for (ulong seed = 1; seed < 9; seed++)
            {
                var m = new Meeting(Warm, Cold, 0, seed);
                Assert.IsTrue(m.Until(MeetAct.Greet, 20f));
                Assert.Greater(m.WalkedA, m.WalkedB * 1.5f, "bé quấn người đi tới nhiều hơn");
                Assert.AreEqual(0, m.Beats.First(b => b.Cue == MeetCue.Sniff).Who, "bé dạn hít mũi trước");
                StringAssert.Contains("Bơ hơi ngại", string.Join("|", m.Said));

                var flip = new Meeting(Cold, Warm, 0, seed);   // đổi chỗ: vẫn là bé nhát đó lùi
                Assert.IsTrue(flip.Until(MeetAct.Greet, 20f));
                Assert.Greater(flip.WalkedB, flip.WalkedA * 1.5f);
                StringAssert.Contains("Kem hơi ngại", string.Join("|", flip.Said));
            }
        }

        [Test]
        public void LeftAlone_PairsPickDifferentGames()
        {
            Dictionary<MeetAct, int> Play(PetWays w)
            {
                var n = new Dictionary<MeetAct, int>();
                for (ulong seed = 1; seed <= 10; seed++)
                {
                    var m = new Meeting(w, w, 2, seed);
                    while (m.Time < 240f)
                    {
                        m.Tick();
                        Assert.Less(Vector2.Distance(m.A.Pos, PlayDate.Field), PlayDate.FieldRadius + 0.6f);
                        Assert.Less(Vector2.Distance(m.B.Pos, PlayDate.Field), PlayDate.FieldRadius + 0.6f);
                    }
                    foreach (MeetAct a in m.Done) n[a] = n.TryGetValue(a, out int v) ? v + 1 : 1;
                }
                return n;
            }
            int At(Dictionary<MeetAct, int> d, MeetAct a) => d.TryGetValue(a, out int v) ? v : 0;
            Dictionary<MeetAct, int> wild = Play(Make("TKDBNBRRM")), calm = Play(Make("BNDTFTHBM"));
            string told = "hiếu động " + string.Join(" ", wild) + " | điềm đạm " + string.Join(" ", calm);
            TestContext.WriteLine(told);
            Assert.Greater(At(wild, MeetAct.Chase) + At(wild, MeetAct.Spar), 2 * (At(calm, MeetAct.Chase) + At(calm, MeetAct.Spar)), told);
            Assert.Greater(At(calm, MeetAct.Lick) + At(calm, MeetAct.Cuddle), At(wild, MeetAct.Lick) + At(wild, MeetAct.Cuddle), told);
        }

        [Test]
        public void EveryGame_PlaysThrough_ForAnyTwoPets_WithinTheParkLimit()
        {
            var cfg = new GameConfig();
            foreach (MeetAct act in new[] { MeetAct.Chase, MeetAct.Spar, MeetAct.Lick, MeetAct.Cuddle, MeetAct.Romp, MeetAct.Sing })
                for (int i = 0; i < 12; i++)
                {
                    PetWays a = ParkCards.WaysOf(ParkCards.Neighbour(i * 31 + 5, 1000, 3, cfg)), b = i % 4 == 0 ? null : ParkCards.WaysOf(ParkCards.Neighbour(i * 77 + 9, 1000, 3, cfg));
                    var m = new Meeting(a, b, 1 + i % 3, (ulong)(i + 1), act);
                    while (!m.Date.Over && m.Time < 90f) m.Tick();
                    Assert.IsTrue(m.Date.Over, act + " " + i);
                    Assert.Less(m.Time, 75f, act + " " + i);
                    Assert.Contains(act, m.Done, act + " " + i);
                    Assert.AreEqual(MeetPose.Stand, m.A.Pose);
                    Assert.AreEqual(MeetPose.Stand, m.B.Pose);
                }
        }

        [Test]
        public void Quirks_ShowUpWithOtherPets()
        {
            // bé A: thấy bạn tới là vẫy chân (0e), thắng thì xoay vòng (7a), chơi xong thì vươn vai (4g)
            PetWays a = Make("MMDHKKPPM", "0e4g7a");
            var m = new Meeting(a, Cold, 2, 3);
            Assert.IsTrue(m.Until(MeetAct.Greet, 20f));
            Assert.IsTrue(m.Beats.Any(b => b.Who == 0 && b.Cue == MeetCue.Quirk && b.Arg == (int)RitualAct.PawWave));
            m.Date.Ask(MeetAct.Romp);
            Assert.IsTrue(m.Until(MeetAct.Romp, 40f));
            Assert.IsTrue(m.Beats.Any(b => b.Who == 1 && b.Cue == MeetCue.Quirk), "bé kia bắt chước nết của bé A");
            int won = 0;
            for (ulong seed = 1; seed < 9; seed++)
            {
                var s = new Meeting(a, Cold, 2, seed, MeetAct.Spar);
                while (!s.Date.Over && s.Time < 90f) s.Tick();
                if (s.Beats.Any(b => b.Who == 0 && b.Cue == MeetCue.Quirk && b.Arg == (int)RitualAct.Spin)) won++;
            }
            Assert.Greater(won, 3, "thắng trận thì làm nết riêng");
        }

        [Test]
        public void ParkMeet_TwoPhones_SeeTheSameGame()
        {
            List<string> Play(float dt, int seed)
            {
                var a = new ParkBody(new Vector2(0f, -9f), 0.9f, 2.2f) { Ways = PetWays.Read(Warm.Write()) };
                var b = new ParkBody(new Vector2(4.6f, 3.6f), 1.1f, 2.6f) { Ways = PetWays.Read(Cold.Write()) };
                var m = new ParkMeet(a, b, "Kem", "Bơ", MeetAct.Spar, 0, 1, seed);
                var said = new List<string>();
                for (float t = 0f; t < 90f && !m.Over; t += dt)
                {
                    m.Update(dt);
                    while (m.TryBeat(out MeetBeat x)) said.Add(x.Who + ":" + x.Cue + ":" + x.Arg);
                }
                Assert.IsTrue(m.Played);
                return said;
            }
            for (int seed = 1; seed < 8; seed++) CollectionAssert.AreEqual(Play(1f / 60f, seed), Play(1f / 20f, seed), "seed " + seed);
        }

        /// <summary>Cùng 1 bé hàng xóm, cùng may rủi, 2 bé nuôi khác nhau: câu chuyện ra khác nhau (in ra để đọc).</summary>
        [Test]
        public void SameNeighbour_DifferentPets_DifferentStory()
        {
            PetWays friend = PetWays.Neighbour("hàng xóm", 3);
            foreach (MeetAct act in new[] { MeetAct.Chase, MeetAct.Spar, MeetAct.Lick })
            {
                List<string> Story(PetWays w)
                {
                    var m = new Meeting(w, friend, 1, 5, act);
                    while (!m.Date.Over && m.Time < 90f) m.Tick();
                    return m.Said.Where(x => x != "").Distinct().ToList();
                }
                List<string> warm = Story(Warm), cold = Story(Cold);
                TestContext.WriteLine(act + "\n  quấn chủ: " + string.Join(" / ", warm) + "\n  cú đêm:   " + string.Join(" / ", cold));
                CollectionAssert.AreNotEqual(warm, cold);
            }
            var greet = new[] { Warm, Cold }.Select(w =>
            {
                var m = new Meeting(w, friend, 0, 5);
                m.Until(MeetAct.Greet, 20f);
                return string.Join(" / ", m.Said.Distinct());
            }).ToArray();
            TestContext.WriteLine("Chào\n  quấn chủ: " + greet[0] + "\n  cú đêm:   " + greet[1]);
            TestContext.WriteLine(MannerRules.Describe(Warm.Manner) + "\n" + MannerRules.Describe(Cold.Manner) + "\n" + MannerRules.Describe(friend.Manner));
            Assert.AreNotEqual(greet[0], greet[1]);
        }

        [Test]
        public void Opposite_IsReallyOpposite()
        {
            PetWays o = PetWays.Opposite(Warm);
            Assert.AreNotEqual(Warm.Manner.Tap, o.Manner.Tap);
            Assert.Less(o.Manner.Gaze, 0.25f);
        }
    }
}
