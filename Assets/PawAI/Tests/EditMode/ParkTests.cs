using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Online;

namespace PawAI.Tests
{
    /// <summary>Công viên chung (G108): mặt bằng + đường đi, các chỗ chơi, 2 bé chơi chung giống nhau ở mọi máy, phòng công viên (xếp chỗ, rủ chơi, chống làm phiền).</summary>
    public class ParkTests
    {
        // ------------------------------------------------------------------ mặt bằng

        [Test]
        public void Plan_TablesMatch_AndPlayGroundsAreOpen()
        {
            Assert.AreEqual(ParkPlan.Spots.Length, ParkPlan.SpotSeats.Length);
            Assert.AreEqual(ParkPlan.Spots.Length, ParkPlan.SpotNames.Length);
            Assert.AreEqual(ParkPlan.Spots.Length, System.Enum.GetValues(typeof(ParkSpotKind)).Length);
            Assert.GreaterOrEqual(ParkPlan.Grounds.Length, ParkPlan.Seats / 2, "đủ bãi cho mọi cặp cùng chơi");
            Assert.AreEqual(PlayDate.FieldRadius, ParkPlan.GroundRadius);
            for (int i = 0; i < ParkPlan.Grounds.Length; i++)
            {
                Vector2 g = ParkPlan.Grounds[i];
                foreach (Vector3 b in ParkMap.Blockers)
                    Assert.Greater(Vector2.Distance(g, new Vector2(b.X, b.Y)) - b.Z, ParkPlan.GroundRadius - 0.05f, "bãi " + i + " vướng vật ở " + b);
                Assert.Less(g.Length() + ParkPlan.GroundRadius, ParkPlan.Radius);
                for (int j = 0; j < i; j++) Assert.Greater(Vector2.Distance(g, ParkPlan.Grounds[j]), 2 * ParkPlan.GroundRadius, "2 bãi đè nhau");
            }
            foreach (Vector2 s in ParkPlan.Strolls) Assert.IsFalse(ParkMap.Blocked(s), "chỗ dạo " + s);
            Assert.IsFalse(ParkMap.Blocked(ParkPlan.Gate));
        }

        [Test]
        public void Route_GoesAround_AndReachesEverySpot()
        {
            var from = new List<Vector2>(ParkPlan.Strolls) { ParkPlan.Gate };
            foreach (Vector2 a in from)
                for (int s = 0; s < ParkPlan.Spots.Length; s++)
                    for (int seat = 0; seat < ParkPlan.SpotSeats[s]; seat++)
                    {
                        Vector2 to = ParkSpots.Entry(s, seat);
                        Assert.IsFalse(ParkMap.Blocked(to, 0.1f), ParkPlan.SpotNames[s] + " ghế " + seat);
                        List<Vector2> r = ParkMap.Route(a, to);
                        Assert.Less(Vector2.Distance(r.Last(), to), 0.45f, ParkPlan.SpotNames[s] + " ghế " + seat);
                        Vector2 at = a;
                        float len = 0f;
                        foreach (Vector2 p in r)
                        {
                            for (float k = 0f; k <= 1f; k += 0.05f) Assert.IsFalse(ParkMap.Blocked(Vector2.Lerp(at, p, k), 0.12f), "đi xuyên vật từ " + a + " tới " + to);
                            len += Vector2.Distance(at, p);
                            at = p;
                        }
                        Assert.Less(len, Vector2.Distance(a, to) * 1.6f + 3f, "vòng quá xa");
                    }
        }

        [Test]
        public void Route_IntoTheFountain_StopsAtTheRim()
        {
            Vector2 end = ParkMap.Route(new Vector2(0f, -10f), Vector2.Zero).Last();
            Assert.That(end.Length(), Is.InRange(ParkMap.FountainRadius + 0.2f, ParkMap.FountainRadius + 1f));
            Assert.LessOrEqual(ParkMap.Route(Vector2.UnitY * 5f, new Vector2(80f, 0f)).Last().Length(), ParkPlan.Radius + 0.1f);
        }

        // ------------------------------------------------------------------ chỗ chơi

        [Test]
        public void EverySpot_LoopsSmoothly_WithBeats()
        {
            for (int s = 0; s < ParkPlan.Spots.Length; s++)
                for (int seat = 0; seat < ParkPlan.SpotSeats[s]; seat++)
                {
                    float p = ParkSpots.Period(s);
                    ParkPose was = ParkSpots.At(s, seat, 20f);
                    for (float t = 20f; t < 20f + p * 2f; t += 1f / 60f)
                    {
                        ParkPose now = ParkSpots.At(s, seat, t);
                        float step = new Vector3(now.At.X - was.At.X, now.Up - was.Up, now.At.Y - was.At.Y).Length();
                        Assert.Less(step * 60f, 6.5f, ParkPlan.SpotNames[s] + " giật ở giây " + (t - 20f));
                        Assert.GreaterOrEqual(now.Up, -0.01f);
                        Assert.Greater(Vector2.Distance(now.At, now.Face), 0.3f);
                        was = now;
                    }
                    var beats = new List<ParkBeat>();
                    for (int i = 0; i < 300; i++) ParkSpots.Beats(s, seat, i * p / 100f, (i + 1) * p / 100f, beats);
                    Assert.GreaterOrEqual(beats.Count, 6, ParkPlan.SpotNames[s]);
                    Assert.LessOrEqual(beats.Count, 30, ParkPlan.SpotNames[s]);
                }
        }

        [Test]
        public void Seats_DontOverlap()
        {
            for (int s = 0; s < ParkPlan.Spots.Length; s++)
                for (int i = 0; i < ParkPlan.SpotSeats[s]; i++)
                    for (int j = 0; j < i; j++)
                        for (float t = 0f; t < ParkSpots.Period(s); t += 0.1f)
                        {
                            ParkPose a = ParkSpots.At(s, i, 20f + t), b = ParkSpots.At(s, j, 20f + t);
                            Assert.Greater(new Vector3(a.At.X - b.At.X, a.Up - b.Up, a.At.Y - b.At.Y).Length(), 0.5f, ParkPlan.SpotNames[s] + " ghế " + i + " đè " + j + " giây " + t);
                        }
        }

        [Test]
        public void Body_WalksToASpot_PlaysThere_AndLeavesSafely()
        {
            for (int s = 0; s < ParkPlan.Spots.Length; s++)
            {
                var b = new ParkBody(ParkPlan.Gate, 0.9f, 2.2f);
                var beats = new List<ParkBeat>();
                b.TakeSpot(s, 0);
                for (int i = 0; i < 30 * 60 && beats.Count < 4; i++) b.Tick(1f / 30f, beats);
                Assert.AreEqual(s, b.Spot);
                Assert.GreaterOrEqual(beats.Count, 4, ParkPlan.SpotNames[s]);
                b.WalkTo(new Vector2(0f, -8f), true);
                for (int i = 0; i < 30 * 40 && (b.Moving || i == 0); i++)
                {
                    b.Tick(1f / 30f, null);
                    if (i > 20) Assert.AreEqual(0f, b.Up, ParkPlan.SpotNames[s] + ": đã xuống đất");
                }
                Assert.Less(Vector2.Distance(b.Pos, new Vector2(0f, -8f)), 0.05f, ParkPlan.SpotNames[s]);
            }
        }

        // ------------------------------------------------------------------ 2 bé chơi chung

        private static ParkMeet Meet(MeetAct act, int seed, int bond, out ParkBody a, out ParkBody b)
        {
            a = new ParkBody(new Vector2(0f, -9f), 0.9f, 2.2f);
            b = new ParkBody(new Vector2(4.6f, 3.6f), 1.1f, 2.6f);
            return new ParkMeet(a, b, "Kem", "Bơ", act, 0, bond, seed);
        }

        [Test]
        public void Meet_PlaysTheAskedGame_Once_InsideTheGround()
        {
            foreach (MeetAct act in new[] { MeetAct.Chase, MeetAct.Spar, MeetAct.Lick, MeetAct.Cuddle, MeetAct.Romp, MeetAct.Sing })
                for (int seed = 1; seed <= 6; seed++)
                {
                    ParkMeet m = Meet(act, seed * 977, 2, out ParkBody a, out ParkBody b);
                    float t = 0f;
                    for (; t < ParkPlan.PlaySeconds && !m.Over; t += 1f / 60f)
                    {
                        m.Update(1f / 60f);
                        while (m.TryBeat(out _)) { }
                        if (m.Gathering) continue;
                        Assert.Less(Vector2.Distance(a.Pos, ParkPlan.Grounds[0]), ParkPlan.GroundRadius + 0.4f);
                        Assert.Less(Vector2.Distance(b.Pos, ParkPlan.Grounds[0]), ParkPlan.GroundRadius + 0.4f);
                    }
                    Assert.IsTrue(m.Over, act + " quá giờ, seed " + seed);
                    Assert.IsTrue(m.Played, act.ToString());
                    Assert.IsNull(a.Meet);
                    Assert.Less(t, 75f, act.ToString());
                }
        }

        /// <summary>Máy 60 hình / giây và máy giật 20 hình / giây vẫn thấy cùng người thắng, cùng chỗ đứng lúc xong.</summary>
        [Test]
        public void Meet_LooksTheSame_OnFastAndSlowPhones()
        {
            string Play(float dt, int seed)
            {
                ParkMeet m = Meet(MeetAct.Spar, seed, 1, out ParkBody a, out ParkBody b);
                var said = new List<string>();
                for (float t = 0f; t < 90f && !m.Over; t += dt)
                {
                    m.Update(dt);
                    while (m.TryBeat(out MeetBeat x)) said.Add(x.Who + ":" + x.Cue);
                }
                return string.Join(",", said);
            }
            for (int seed = 1; seed < 8; seed++) Assert.AreEqual(Play(1f / 60f, seed), Play(1f / 20f, seed), "seed " + seed);
        }

        [Test]
        public void Meet_Strangers_AreShy_AndCanWalkAway()
        {
            ParkMeet m = Meet(MeetAct.Lick, 5, 0, out ParkBody a, out ParkBody b);
            for (float t = 0f; t < 60f && !m.Over; t += 1f / 30f) m.Update(1f / 30f);
            Assert.IsTrue(m.Over);
            Assert.IsFalse(m.Played, "mới gặp thì chưa cho liếm");

            m = Meet(MeetAct.Chase, 5, 2, out a, out b);
            for (float t = 0f; t < 12f; t += 1f / 30f) m.Update(1f / 30f);
            a.WalkTo(new Vector2(0f, -8f), false);
            Assert.IsTrue(m.Over);
            Assert.IsNull(b.Meet);
            Assert.AreEqual(ParkAnim.Stand, b.Anim);
        }

        // ------------------------------------------------------------------ phòng công viên

        private sealed class Visitor
        {
            public readonly string Id;
            public readonly List<ParkMsg> Got = new List<ParkMsg>();
            private readonly ParkHall _hall;

            public Visitor(ParkHall hall, string id, double now = 0)
            {
                _hall = hall;
                Id = id;
                hall.Join(id, new ParkPet { Name = "Chủ " + id, PetName = "Bé " + id, Stage = 2 }, Got.Add, now);
                N = Got.First(m => m.T == ParkMsg.RoomNow).N.Value;
            }

            public int N { get; }
            public void Say(ParkMsg m, double now = 1) => _hall.On(Id, m, now);
            public ParkMsg Last(string type) => Got.LastOrDefault(m => m.T == type);
            public int Count(string type) => Got.Count(m => m.T == type);
        }

        private static ParkHall Hall(System.Func<string, string, bool> friends = null, int fill = 0) =>
            new ParkHall(new SeededRandom(9), friends, fill > 0 ? new FixedCrowd(i => new ParkPet { Name = "Hàng xóm " + i, PetName = "Bé" + i, Stage = 1 }, fill) : null);

        [Test]
        public void Hall_PlayersMeet_MoveAndLeave()
        {
            ParkHall h = Hall();
            var a = new Visitor(h, "a");
            var b = new Visitor(h, "b");
            Assert.AreEqual(1, h.Rooms);
            Assert.AreEqual(2, b.Last(ParkMsg.RoomNow).Pets.Count);
            Assert.AreEqual("Bé b", a.Last(ParkMsg.In).Pet.PetName);
            b.Say(new ParkMsg { T = ParkMsg.Move, X = 1f, Z = 2f, Gx = 500f, Gz = float.NaN, Run = true });
            ParkMsg mv = a.Last(ParkMsg.Move);
            Assert.AreEqual(b.N, mv.N);
            Assert.LessOrEqual(new Vector2(mv.Gx.Value, mv.Gz.Value).Length(), ParkPlan.Radius + 0.01f, "đích ngoài hàng rào bị kéo về");
            Assert.IsNull(b.Last(ParkMsg.Move), "không gửi lại cho chính mình");
            h.Leave("b");
            Assert.AreEqual(b.N, a.Last(ParkMsg.Out).N);
            h.Leave("a");
            Assert.AreEqual(0, h.Rooms);
            Assert.AreEqual(0, h.People);
        }

        [Test]
        public void Hall_FillsRooms_AndPutsFriendsTogether()
        {
            ParkHall h = Hall((x, y) => x[0] == 'f' && y[0] == 'f');
            var all = new List<Visitor>();
            for (int i = 0; i < ParkPlan.Seats; i++) all.Add(new Visitor(h, "p" + i));
            Assert.AreEqual(1, h.Rooms);
            var f1 = new Visitor(h, "f1");
            Assert.AreEqual(2, h.Rooms, "phòng đầy thì mở phòng mới");
            h.Leave("p0");
            var f2 = new Visitor(h, "f2");   // phòng đầu đông hơn nhưng bạn ở phòng 2
            Assert.AreEqual("Bé f2", f1.Last(ParkMsg.In).Pet.PetName);
            Assert.IsTrue(f1.Last(ParkMsg.In).Pet.Friend);
        }

        [Test]
        public void Hall_SpotSeats_AreNotShared()
        {
            ParkHall h = Hall();
            int spot = (int)ParkSpotKind.Slide;
            var v = new List<Visitor>();
            for (int i = 0; i < 3; i++)
            {
                v.Add(new Visitor(h, "v" + i));
                v[i].Say(new ParkMsg { T = ParkMsg.Use, Spot = spot });
            }
            Assert.AreEqual(0, v[0].Got.Where(m => m.T == ParkMsg.Use && m.N == v[0].N).Last().Seat);
            Assert.AreEqual(1, v[0].Got.Where(m => m.T == ParkMsg.Use && m.N == v[1].N).Last().Seat);
            Assert.AreEqual(-1, v[2].Last(ParkMsg.Use).Seat, "hết chỗ: chỉ báo người hỏi");
            Assert.IsFalse(v[0].Got.Any(m => m.T == ParkMsg.Use && m.N == v[2].N));
            v[0].Say(new ParkMsg { T = ParkMsg.Move, Gx = 0f, Gz = -8f });
            v[2].Say(new ParkMsg { T = ParkMsg.Use, Spot = spot });
            Assert.AreEqual(0, v[2].Last(ParkMsg.Use).Seat);
            v[2].Say(new ParkMsg { T = ParkMsg.Use, Spot = 99 });   // số lạ: bỏ qua
        }

        [Test]
        public void Hall_Play_NeedsConsent_ThenFlowsFreely()
        {
            ParkHall h = Hall();
            var a = new Visitor(h, "a");
            var b = new Visitor(h, "b");
            a.Say(new ParkMsg { T = ParkMsg.Ask, To = b.N, Act = 1 });
            Assert.AreEqual(a.N, b.Last(ParkMsg.Ask).N);
            Assert.AreEqual(0, b.Count(ParkMsg.Play), "chưa đồng ý thì chưa chơi");
            b.Say(new ParkMsg { T = ParkMsg.Yes, To = a.N }, 2);
            ParkPlayInfo p = a.Last(ParkMsg.Play).Now;
            Assert.AreEqual(1, p.Act);
            Assert.AreEqual(0, p.Bond, "lần đầu");
            Assert.AreEqual(p.Seed, b.Last(ParkMsg.Play).Now.Seed);
            var late = new Visitor(h, "c", 3);
            Assert.AreEqual(1, late.Last(ParkMsg.RoomNow).Plays.Count, "người tới sau cũng thấy");
            late.Say(new ParkMsg { T = ParkMsg.Ask, To = a.N, Act = 2 }, 4);
            Assert.AreEqual(ParkMsg.Busy, late.Last(ParkMsg.No).Why);

            a.Say(new ParkMsg { T = ParkMsg.Done, Act = p.Seed, X = 3f, Z = -10f }, 30);
            Assert.AreEqual(1, late.Count(ParkMsg.Stop));
            b.Say(new ParkMsg { T = ParkMsg.Ask, To = a.N, Act = 3 }, 31);
            Assert.AreEqual(3, a.Last(ParkMsg.Play).Now.Act, "đã chơi với nhau rồi thì khỏi hỏi lại");
            Assert.AreEqual(1, a.Last(ParkMsg.Play).Now.Bond);
            a.Say(new ParkMsg { T = ParkMsg.Done, Act = p.Seed }, 31.1);   // báo muộn của lượt cũ
            Assert.AreEqual(1, late.Count(ParkMsg.Stop));
            b.Say(new ParkMsg { T = ParkMsg.Move, Gx = 0f, Gz = 8f }, 32);
            Assert.AreEqual(2, late.Count(ParkMsg.Stop), "chủ gọi đi chỗ khác = thôi chơi");
        }

        [Test]
        public void Hall_Pestering_IsStopped()
        {
            ParkHall h = Hall();
            var a = new Visitor(h, "a");
            var b = new Visitor(h, "b");
            double t = 1;
            void AskNo()
            {
                a.Say(new ParkMsg { T = ParkMsg.Ask, To = b.N, Act = 2 }, t);
                b.Say(new ParkMsg { T = ParkMsg.No, To = a.N }, t);
            }
            AskNo();
            Assert.AreEqual(ParkMsg.Refused, a.Last(ParkMsg.No).Why);
            a.Say(new ParkMsg { T = ParkMsg.Ask, To = b.N, Act = 2 }, t + 2);
            Assert.AreEqual(ParkMsg.Wait, a.Last(ParkMsg.No).Why);
            Assert.AreEqual(1, b.Count(ParkMsg.Ask));
            t += ParkPlan.AskAgainSeconds + 1;
            AskNo();
            Assert.AreEqual(2, b.Count(ParkMsg.Ask));
            a.Say(new ParkMsg { T = ParkMsg.Ask, To = b.N, Act = 2 }, t + 9999);
            Assert.AreEqual(2, b.Count(ParkMsg.Ask), "từ chối 2 lần: không làm phiền nữa");
            b.Say(new ParkMsg { T = ParkMsg.Yes, To = a.N }, t + 9999);
            Assert.AreEqual(0, a.Count(ParkMsg.Play), "không nhận được lời rủ không có");
            for (int i = 0; i < 20; i++) a.Say(new ParkMsg { T = ParkMsg.Talk, Say = 0 }, t + 10000 + i * 0.1);
            Assert.LessOrEqual(b.Count(ParkMsg.Talk), 2, "nói liên tục bị chặn bớt");
            a.Say(new ParkMsg { T = ParkMsg.Talk, Say = 999 }, t + 20000);
            Assert.LessOrEqual(b.Count(ParkMsg.Talk), 2);
        }

        [Test]
        public void Hall_Timeouts_AskPlayIdle()
        {
            ParkHall h = Hall();
            var a = new Visitor(h, "a");
            var b = new Visitor(h, "b");
            a.Say(new ParkMsg { T = ParkMsg.Ask, To = b.N, Act = 1 }, 1);
            h.Tick(2);
            Assert.IsNull(a.Last(ParkMsg.No));
            h.Tick(1 + ParkPlan.AskSeconds);
            Assert.AreEqual(ParkMsg.Timeout, a.Last(ParkMsg.No).Why);
            Assert.AreEqual(a.N, b.Last(ParkMsg.Stop).N, "bảng hỏi tự gỡ");
            a.Say(new ParkMsg { T = ParkMsg.Ask, To = b.N, Act = 1 }, 20);
            b.Say(new ParkMsg { T = ParkMsg.Yes, To = a.N }, 20);
            h.Tick(21 + ParkPlan.PlaySeconds);
            Assert.AreEqual(2, a.Count(ParkMsg.Stop) + b.Count(ParkMsg.Stop) - 1);
            b.Say(new ParkMsg { T = ParkMsg.Talk, Say = 1 }, 500);
            h.Tick(21 + ParkPlan.IdleSeconds);
            Assert.IsFalse(h.Has("a"), "đứng im quá lâu: nhường chỗ");
            Assert.AreEqual(ParkMsg.Timeout, a.Last(ParkMsg.Out).Why);
            Assert.IsTrue(h.Has("b"));
        }

        [Test]
        public void Hall_Neighbours_KeepCompany_ThenMakeRoom()
        {
            ParkHall h = Hall(null, 3);
            var a = new Visitor(h, "a");
            double t = 0;
            void Run(double seconds)
            {
                for (double end = t + seconds; t < end; t += 0.25) h.Tick(t);
            }
            Run(30);
            List<ParkPet> came = a.Got.Where(m => m.T == ParkMsg.In).Select(m => m.Pet).ToList();
            Assert.AreEqual(2, came.Count, "1 người + 2 hàng xóm = 3");
            Assert.IsTrue(came.All(p => p.Bot), "ghi rõ là hàng xóm");
            a.Say(new ParkMsg { T = ParkMsg.Ask, To = came[0].N, Act = 1 }, t);
            Run(5);
            Assert.AreEqual(1, a.Got.Count(m => m.T == ParkMsg.Play && (m.Now.A == a.N || m.Now.B == a.N)), "hàng xóm nhận lời");
            a.Say(new ParkMsg { T = ParkMsg.Move, Gx = 0f, Gz = -8f }, t);
            Run(400);   // G111: mỗi bé hàng xóm một nhịp, có bé lười đứng nghỉ lâu (trung bình 60 hạt giống vẫn đi nhiều như trước)
            Assert.Greater(a.Count(ParkMsg.Move), 8, "hàng xóm đi lại");
            Assert.Greater(a.Count(ParkMsg.Use), 2, "và ghé chỗ chơi");
            var more = new List<Visitor>();
            for (int i = 0; i < ParkPlan.Seats - 1; i++) more.Add(new Visitor(h, "n" + i, t));
            Assert.AreEqual(1, h.Rooms, "hàng xóm nhường chỗ cho người thật");
            Assert.AreEqual(ParkPlan.Seats, h.People);
        }

        [Test]
        public void Hall_Neighbours_StopTheirGame_WhenAPersonAsks_AndHaveDifferentNames()
        {
            int made = 0;
            var h = new ParkHall(new SeededRandom(9), null, new FixedCrowd(i => new ParkPet { PetName = made++ < 2 ? "Xíu" : "Bé " + made, Stage = 2 }, 3));
            var a = new Visitor(h, "a");
            double t = 0;
            ParkPlayInfo pair = null;
            for (; t < 2000 && pair == null; t += 0.25)
            {
                h.Tick(t);
                ParkMsg ask = a.Last(ParkMsg.Ask);
                if (ask != null)
                {
                    a.Say(new ParkMsg { T = ParkMsg.No, To = ask.N }, t);
                    a.Got.Remove(ask);
                }
                a.Say(new ParkMsg { T = ParkMsg.Use, Spot = 0 }, t);   // còn ở đây, đang bận chỗ chơi
                pair = a.Last(ParkMsg.Play)?.Now;
            }
            Assert.IsNotNull(pair, "2 bé hàng xóm có lúc chơi với nhau");
            List<ParkPet> came = a.Got.Where(m => m.T == ParkMsg.In).Select(m => m.Pet).ToList();
            Assert.AreEqual(came.Count, came.Select(p => p.PetName).Distinct().Count(), "không trùng tên");
            a.Say(new ParkMsg { T = ParkMsg.Ask, To = pair.B, Act = 2 }, t);
            for (double end = t + 4; t < end; t += 0.25) h.Tick(t);
            ParkPlayInfo mine = a.Last(ParkMsg.Play).Now;
            Assert.IsTrue(mine.A == a.N && mine.B == pair.B, "bé bỏ ra chơi với người thật");
        }

        // ------------------------------------------------------------------ máy người chơi

        private sealed class Wire : IParkSource
        {
            private readonly ParkHall _hall;
            private readonly string _id;
            public bool Up = true;
            public double Now;

            public Wire(ParkHall hall, string id)
            {
                _hall = hall;
                _id = id;
            }

            public bool Live => true;
            public bool Ready => Up;
            public event System.Action<ParkMsg> Got;

            public void Send(ParkMsg m)
            {
                m = NetProto.Read<ParkMsg>(NetProto.Write(m));
                if (m.T == ParkMsg.Join) _hall.Join(_id, ParkCards.Of(m.Ticket, "Chủ " + _id), x => Got?.Invoke(NetProto.Read<ParkMsg>(NetProto.Write(x))), Now);
                else _hall.On(_id, m, Now);
            }

            public void Update(float dt) => Now += dt;
        }

        [Test]
        public void Session_TwoPhones_SeeEachOther_PlayAndReconnect()
        {
            ParkHall h = Hall();
            Wire wa = new Wire(h, "a"), wb = new Wire(h, "b");
            var a = new ParkSession(wa, () => new NetTicket { PetName = "Kem", Stage = 2 });
            var b = new ParkSession(wb, () => new NetTicket { PetName = "Bơ", Stage = 1 });
            var notes = new List<string>();
            a.Note += notes.Add;
            a.Update(0.1f);
            b.Update(0.1f);
            Assert.IsTrue(a.Online && b.Online);
            Assert.AreEqual(2, a.People);
            Assert.AreEqual("Bơ", a.Find(b.Me).PetName);
            StringAssert.Contains("Chủ b dắt bé Bơ", notes.Single());
            b.Go(b.Mine.At, new Vector2(3f, 4f), true);
            Assert.AreEqual(3f, a.Find(b.Me).Gx, 0.01f);
            a.Ask(b.Me, 2);
            Assert.AreEqual(a.Me, b.Inviter);
            Assert.AreEqual(2, b.InviteAct);
            b.Answer(true);
            Assert.AreEqual(1, a.Plays.Count);
            Assert.AreEqual(a.Plays[0].Seed, b.Plays[0].Seed);
            Assert.AreEqual(-1, a.Asked);
            a.Finished(a.Plays[0], new Vector2(1f, 1f));
            Assert.AreEqual(0, b.Plays.Count);

            wb.Up = false;
            h.Leave("b");
            b.Update(0.1f);
            Assert.IsFalse(b.Online);
            Assert.AreEqual(1, a.Pets.Count);
            wb.Up = true;
            b.Update(0.1f);
            Assert.IsTrue(b.Online, "nối lại thì tự vào lại");
            Assert.AreEqual(2, a.Pets.Count);
            a.Leave();
            Assert.AreEqual(1, b.Pets.Count);
        }

        [Test]
        public void LocalPark_Offline_HasNeighboursOnly()
        {
            var cfg = new GameConfig();
            var s = new ParkSession(new LocalPark(new SeededRandom(3), cfg, () => new DateTime(2027, 1, 2, 13, 0, 0, DateTimeKind.Utc)), () => new NetTicket { PetName = "Kem", Stage = 2 });
            for (int i = 0; i < 300; i++) s.Update(0.1f);
            Assert.IsTrue(s.Online);
            Assert.IsFalse(s.Live);
            Assert.AreEqual(1, s.People);
            Assert.That(s.Pets.Count, Is.InRange(LocalPark.Quiet, LocalPark.Busy), "20 giờ tối: công viên đông");
            foreach (ParkPet p in s.Pets.Where(p => p.N != s.Me))
            {
                Assert.IsTrue(p.Bot, "thẻ ghi rõ là hàng xóm");
                Assert.IsNotNull(p.Who);
                Assert.AreEqual(Town.Of(p.Who.Value).PetName, p.PetName);
                Assert.AreEqual(Town.Of(p.Who.Value).Name, p.Name);
            }
            Assert.AreEqual(s.Pets.Count - 1, s.Pets.Where(p => p.Bot).Select(p => p.Who).Distinct().Count());
        }

        [Test]
        public void LocalPark_IsNeverEmpty_AroundTheClock_AndPeopleComeAndGo()
        {
            var cfg = new GameConfig();
            var line = new List<string>();
            for (int h = 0; h < 24; h += 2)
            {
                var now = new DateTime(2027, 1, 2, h, 0, 0, DateTimeKind.Utc);
                var s = new ParkSession(new LocalPark(new SeededRandom((ulong)h + 1), cfg, () => now), () => new NetTicket { PetName = "Kem", Stage = 2 });
                int went = 0, came = 0, least = 99, most = 0;
                s.Went += _ => went++;
                s.Came += _ => came++;
                for (int i = 0; i < 6000; i++)   // 10 phút
                {
                    now = now.AddSeconds(0.1);
                    s.Update(0.1f);
                    if (i < 300) continue;
                    least = Math.Min(least, s.Pets.Count);
                    most = Math.Max(most, s.Pets.Count);
                }
                line.Add((h + 7) % 24 + "h:" + least + "-" + most + " (tới " + came + ", về " + went + ")");
                Assert.That(least, Is.GreaterThanOrEqualTo(LocalPark.Quiet - 2), line.Last());
                Assert.That(most, Is.LessThanOrEqualTo(LocalPark.Busy + 1), line.Last());
                Assert.Greater(came, 0, line.Last());
            }
            TestContext.WriteLine(string.Join(", ", line));
        }

        [Test]
        public void Rewards_AreCappedPerDay()
        {
            Assert.AreEqual(5f + 6f, ParkRewards.Mood(1, 2, 0f));
            Assert.AreEqual(ParkRewards.MoodPerDay, ParkRewards.Mood(99, 8, 0f));
            Assert.AreEqual(4f, ParkRewards.Mood(99, 8, 20f));
            Assert.AreEqual(0f, ParkRewards.Mood(99, 8, 24f), "hết phần trong ngày");
            Assert.AreEqual(ParkRewards.MaxEnergy, ParkRewards.Energy(99, 8));
        }
    }
}
