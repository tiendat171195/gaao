using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Garden.Scenery;
using PawAI.Online;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>G116 · Vườn có khách: mặt bằng, phòng vườn, nhiều khách cùng lúc, mỗi lúc 1 trận, ván cờ nhiều máy cùng xem.</summary>
    public class YardTests
    {
        private static YardMap _map;
        private static YardMap Map
        {
            get
            {
                if (_map != null) return _map;
                GardenLayout l = GardenLayout.CreateDefault();
                var t = new GardenTerrain(l);
                SceneryPlan plan = SceneryPlan.Build(t);
                return _map = new YardMap(l, t, plan.Trees, plan.HideBushes);
            }
        }

        // ------------------------------------------------------------------ mặt bằng

        [Test]
        public void Plan_MatchesTheGarden_AndTheGames()
        {
            Assert.AreEqual(PlayDate.Field, YardPlan.Grounds[0], "trận ở đúng bãi cũ");
            Assert.AreEqual((int)MeetAct.Greet, YardPlan.Greet);
            Assert.AreEqual((int)MeetAct.Chase, YardPlan.Chase);
            Assert.AreEqual((int)MeetAct.Spar, YardPlan.Spar);
            Assert.AreEqual((int)MeetAct.Board, YardPlan.Board);
            foreach (MeetAct a in (MeetAct[])Enum.GetValues(typeof(MeetAct))) Assert.AreEqual(a != MeetAct.Rest, YardPlan.IsPlay((int)a), a.ToString());
            Assert.IsTrue(YardPlan.IsMatch((int)MeetAct.Board), "Dat 2/1: tic tac toe chỉ 1 trận cùng thời điểm");
            Assert.IsFalse(YardPlan.IsMatch((int)MeetAct.Lick));
            Vector2 gate = YardPlan.Gate;
            Assert.That(gate.Y, Is.InRange(GardenSpots.GateZ0, GardenSpots.GateZ1), "khách vào đúng khe cổng");
        }

        [Test]
        public void Map_GroundsAreOpen_AndEveryPlaceCanBeReachedFromTheGate()
        {
            for (int i = 0; i < YardPlan.Grounds.Length; i++)
                for (int k = 0; k < 24; k++)
                {
                    double a = k / 24.0 * Math.PI * 2.0;
                    float r = i == 0 ? 2.4f : YardPlan.QuietRadius;
                    Vector2 p = YardPlan.Grounds[i] + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * r;
                    Assert.IsFalse(Map.Blocked(p, 0.1f), "bãi " + i + " vướng ở " + p);
                }
            Assert.IsFalse(Map.Blocked(YardPlan.Gate, 0.1f), "trong cổng đứng được");
            foreach (Vector2 to in YardPlan.Strolls.Concat(YardPlan.Grounds))
            {
                Assert.IsFalse(Map.Blocked(to, WalkGrid.Pad), "chỗ dạo " + to);
                List<Vector2> path = Map.Grid.Route(YardPlan.Gate, to);
                Assert.Less(Vector2.Distance(path[path.Count - 1], to), 0.01f);
                Vector2 at = YardPlan.Gate;
                foreach (Vector2 p in path)
                {
                    for (float k = 0f; k <= 1f; k += 0.05f) Assert.IsFalse(Map.Blocked(Vector2.Lerp(at, p, k), 0.1f), "đi xuyên vật tới " + to);
                    at = p;
                }
            }
            float apart = YardPlan.Grounds.SelectMany((a, i) => YardPlan.Grounds.Skip(i + 1).Select(b => Vector2.Distance(a, b))).Min();
            Assert.Greater(apart, 2f * YardPlan.QuietRadius, "2 cặp không giẫm lên nhau");
        }

        [Test]
        public void QuietGames_StayOnTheirSmallGround()
        {
            foreach (MeetAct act in new[] { MeetAct.Greet, MeetAct.Lick, MeetAct.Cuddle, MeetAct.Romp, MeetAct.Sing })
                for (int seed = 1; seed <= 4; seed++)
                {
                    var a = new ParkBody(new Vector2(5f, -8f), 0.9f, 2.2f, Map.Grid);
                    var b = new ParkBody(new Vector2(-4f, -7f), 1.1f, 2.6f, Map.Grid);
                    var m = new ParkMeet(a, b, "Kem", "Bơ", act, 1, 2, seed * 31, MeetPlace.Yard);
                    float t = 0f;
                    for (; t < 80f && !m.Over; t += 1f / 30f)
                    {
                        m.Update(1f / 30f);
                        if (m.Gathering) continue;
                        Assert.Less(Vector2.Distance(a.Pos, YardPlan.Grounds[1]), YardPlan.QuietRadius + 0.5f, act + " " + a.Pos);
                        Assert.Less(Vector2.Distance(b.Pos, YardPlan.Grounds[1]), YardPlan.QuietRadius + 0.5f, act + " " + b.Pos);
                    }
                    Assert.IsTrue(m.Over && m.Played, act.ToString());
                }
        }

        // ------------------------------------------------------------------ 1 máy người chơi: phiên vườn + các bé diễn trên màn hình

        private sealed class Phone : IParkSource
        {
            private readonly ParkHall _hall;
            private readonly string _id;
            private readonly Queue<ParkMsg> _in = new Queue<ParkMsg>();
            private readonly Dictionary<ParkMeet, ParkPlayInfo> _plays = new Dictionary<ParkMeet, ParkPlayInfo>();
            public double Now;
            public readonly ParkSession S;
            public readonly YardCast Cast = new YardCast(Map.Grid);
            public readonly List<string> Notes = new List<string>(), Games = new List<string>();
            public bool PetFree = true;
            public int Lag;   // tin tới trễ bấy nhiêu khung hình
            private readonly Queue<(int, ParkMsg)> _late = new Queue<(int, ParkMsg)>();
            private int _frame;

            public Phone(ParkHall hall, string id, string visit, double now = 0, string mind = null)
            {
                _hall = hall;
                _id = id;
                Now = now;
                Func<NetTicket> ticket = () => new NetTicket { PetName = "Bé " + id, Stage = 2, Ways = PetWays.Neighbour("dna" + id, 2).Write(), Board = mind };
                S = visit == null ? ParkSession.AtHome(this, ticket, () => new Vector2(1f, -3f)) : new ParkSession(this, ticket, visit);
                S.Note += Notes.Add;
                S.Entered += () =>
                {
                    Cast.Clear();
                    foreach (ParkPet p in S.Pets) Add(p);
                    foreach (ParkPlayInfo p in S.Plays) Begin(p);
                };
                S.Came += Add;
                S.Went += Cast.Remove;
                S.Moved += p => Cast.Find(p.N)?.Body.WalkTo(p.Goal, p.Run);
                S.PlayBegan += Begin;
                S.PlayEnded += p => Cast.End(p.A, p.B, p.Seed);
                S.BoardMoved += (p, moves) => Cast.Heard(p.Seed, moves);
                Cast.Mine = n => n == S.Me;
                Cast.Auto = n => S.Find(n) is ParkPet p && (p.Bot || p.Away);
                Cast.Decided = (p, moves) =>
                {
                    ParkPlayInfo i = S.PlayOf(S.Me);
                    if (i != null && i.Seed == p.Seed) S.Decided(i, moves);
                };
                Cast.Began += (m, p) => m.Date.BoardPlayed += g => Games.Add(p.Seed + ":" + string.Join("", g.Cells) + ":" + g.Winner);
                Cast.Ended += (m, p) =>
                {
                    ParkPlayInfo i = S.PlayOf(S.Me);
                    if (i != null && i.Seed == p.Seed) S.Finished(i, Cast.Find(S.Me).Body.Pos);
                };
            }

            private void Add(ParkPet p) => Cast.Add(p.N, p.PetName, p.At, 1f, 2.3f, ParkCards.WaysOf(p), ParkCards.MindOf(p), p.Host);

            private void Begin(ParkPlayInfo p) => Cast.Begin(new CastPlay
            {
                A = p.A, B = p.B, Act = p.Act, Ground = p.Ground, Bond = p.Bond, Seed = p.Seed, From = new Vector2(p.Ax, p.Az), With = new Vector2(p.Bx, p.Bz), Moves = p.Moves,
            });

            public bool Live => true;
            public bool Ready => true;
            public event Action<ParkMsg> Got;

            public void Send(ParkMsg m)
            {
                m = NetProto.Read<ParkMsg>(NetProto.Write(m));
                void Back(ParkMsg x) => _late.Enqueue((_frame + Lag, NetProto.Read<ParkMsg>(NetProto.Write(x))));
                if (m.T == ParkMsg.Visit) _hall.Visit(_id, m.Home, ParkCards.OfYard(m.Ticket, "Chủ " + _id), Back, Now);
                else if (m.T == ParkMsg.AtHome) _hall.AtHome(_id, ParkCards.OfYard(m.Ticket, "Chủ " + _id), m.X, m.Z, Back, Now);
                else _hall.On(_id, m, Now);
            }

            public void Update(float dt)
            {
                _frame++;
                while (_late.Count > 0 && _late.Peek().Item1 <= _frame) Got?.Invoke(_late.Dequeue().Item2);
            }

            /// <summary>Bé tự quyết như trong game (YardUrge), thay cho luôn nhận lời.</summary>
            public YardUrge Urge;

            public Phone Lives(ulong seed, Func<string> busy = null)
            {
                Urge = new YardUrge(S, new SeededRandom(seed), () => ParkCards.WaysOf(S.Mine)?.Manner) { Busy = busy };
                Urge.Stroll += to =>
                {
                    CastPet me = Cast.Find(S.Me);
                    Vector2 from = me.Body.Pos;
                    me.Body.WalkTo(to, false);
                    S.Go(from, to, false);
                };
                Urge.At = () => Cast.Find(S.Me) is CastPet me && me.Body.Meet == null && !me.Body.Moving ? me.Body.Pos : (Vector2?)null;
                return this;
            }

            public void Tick(float dt)
            {
                Now += dt;
                S.Update(dt);
                if (Urge != null) Urge.Tick(dt);
                else if (S.Inviter >= 0) S.Answer(PetFree);
                Cast.Tick(dt);
            }
        }

        private static ParkHall Hall(Func<string, string, string> may = null) => new ParkHall(new SeededRandom(5), (a, b) => true, null)
        {
            MayVisit = may,
            HostCard = o => o == "trống" ? null : new ParkPet { Name = "Chủ " + o, PetName = "Bé " + o, Stage = 2, Ways = PetWays.Neighbour("dna" + o, 2).Write() },
            BondOf = (a, b) => 1,
            NearCard = who => new ParkPet { Name = "Xóm " + who, PetName = "Xíu " + who, Stage = 2, Who = who, Dna = "n" + who },
        };

        private static double _clock;

        private static void Run(ParkHall h, double seconds, params Phone[] phones)
        {
            const float dt = 1f / 30f;
            for (int i = 0; i < seconds * 30; i++)
            {
                foreach (Phone p in phones) p.Tick(dt);
                _clock = phones[0].Now;
                if (i % 7 == 0) h.Tick(_clock);
            }
        }

        private static bool Until(ParkHall h, Func<bool> when, double seconds, params Phone[] phones)
        {
            for (double t = 0; t < seconds; t += 0.2)
            {
                if (when()) return true;
                Run(h, 0.2, phones);
            }
            return when();
        }

        // ------------------------------------------------------------------ cổng, khách

        [Test]
        public void ClosedGate_KeepsEveryoneOut_UntilAllowed()
        {
            bool open = false;
            ParkHall h = Hall((guest, owner) => open ? null : ParkMsg.Closed);
            var a = new Phone(h, "a", "lan");
            Run(h, 1, a);
            Assert.IsFalse(a.S.Online);
            Assert.AreEqual(ParkMsg.Closed, a.S.Refused);
            Assert.AreEqual(0, h.Yards);
            open = true;
            a = new Phone(h, "a", "lan");
            Run(h, 1, a);
            Assert.IsTrue(a.S.Online);
            Assert.IsTrue(a.S.HostPet.Away, "chủ vắng: bé tự chơi");
            Assert.AreEqual(0, a.S.HostPet.N);
            var none = new Phone(h, "b", "trống");
            Run(h, 1, none);
            Assert.AreEqual(ParkMsg.NoPet, none.S.Refused);
        }

        [Test]
        public void ManyFriends_AtOnce_UpToFour_NeighboursGiveWay()
        {
            ParkHall h = Hall();
            var host = new Phone(h, "lan", null);
            Run(h, 1, host);
            Assert.IsTrue(host.S.Online && host.S.Hosting);
            Assert.AreEqual(1, host.S.Pets.Count);
            host.S.NearCame(7);
            host.S.NearCame(7);
            host.S.NearCame(8);
            host.S.NearCame(9);
            Run(h, 1, host);
            Assert.AreEqual(2, h.GuestsOf("lan"), "hàng xóm ghé nhiều nhất 2 bé, không có 2 bé giống nhau");
            var guests = new List<Phone>();
            for (int i = 0; i < 4; i++)
            {
                guests.Add(new Phone(h, "g" + i, "lan", host.Now));
                Run(h, 1, guests.Prepend(host).ToArray());
                Assert.IsTrue(guests[i].S.Online, "khách " + i);
            }
            Assert.AreEqual(4, h.GuestsOf("lan"));
            Assert.AreEqual(0, host.S.Pets.Count(p => p.Bot), "bạn thật tới thì hàng xóm nhường chỗ");
            Assert.AreEqual(5, host.S.Pets.Count);
            CollectionAssert.AreEqual(host.S.Pets.Select(p => p.PetName), guests[2].S.Pets.Select(p => p.PetName), "máy nào cũng thấy cùng các bé");
            var late = new Phone(h, "g9", "lan", host.Now);
            Run(h, 1, late);
            Assert.AreEqual(ParkMsg.Full, late.S.Refused);
            StringAssert.Contains("qua chơi", host.Notes.Last());
        }

        [Test]
        public void HostComesAndGoes_GuestsStay()
        {
            ParkHall h = Hall();
            var a = new Phone(h, "a", "lan");
            Run(h, 1, a);
            Assert.IsTrue(a.S.HostPet.Away);
            var host = new Phone(h, "lan", null, a.Now);
            Run(h, 1, a, host);
            Assert.IsFalse(a.S.HostPet.Away, "chủ về: bé thật tiếp khách");
            Assert.AreEqual(2, h.People);
            Assert.AreEqual(1, h.Yards);
            host.S.Leave();
            Run(h, 1, a);
            Assert.IsTrue(a.S.Online && a.S.HostPet.Away, "chủ đi: khách vẫn ở lại");
            Assert.AreEqual(1, h.People);
            a.S.Leave();
            Assert.AreEqual(0, h.Yards);
            Assert.AreEqual(0, h.People);
        }

        [Test]
        public void ClosingTheGate_LetsGuestsFinish_ThenGoHome()
        {
            ParkHall h = Hall();
            var host = new Phone(h, "lan", null);
            Phone a = null, b = null;
            Run(h, 1, host);
            a = new Phone(h, "a", "lan", host.Now);
            b = new Phone(h, "b", "lan", host.Now);
            Run(h, 1, host, a, b);
            a.S.Ask(0, (int)MeetAct.Spar);
            Assert.IsTrue(Until(h, () => a.S.PlayOf(a.S.Me) != null, 3, host, a, b));
            h.SendHome("lan", host.Now);
            Run(h, 1, host, a, b);
            Assert.AreEqual(ParkMsg.Closed, b.S.Refused, "bé đang rảnh về ngay");
            Assert.IsNull(a.S.Refused, "bé đang chơi dở thì chơi nốt");
            Assert.IsTrue(Until(h, () => a.S.Refused == ParkMsg.Closed, 40, host, a, b), "chậm nhất nửa phút là về");
            Assert.AreEqual(0, h.GuestsOf("lan"));
            Assert.IsTrue(host.S.Online, "chủ vẫn ở nhà");
        }

        // ------------------------------------------------------------------ mỗi lúc 1 trận

        [Test]
        public void OnlyOneMatchAtATime_QuietGamesStillRun()
        {
            ParkHall h = Hall();
            var host = new Phone(h, "lan", null);
            Run(h, 1, host);
            Phone[] g = Enumerable.Range(0, 4).Select(i => new Phone(h, "g" + i, "lan", host.Now)).ToArray();
            Phone[] all = g.Prepend(host).ToArray();
            Run(h, 1, all);
            g[0].S.Ask(g[1].S.Me, (int)MeetAct.Board);
            Assert.IsTrue(Until(h, () => g[0].S.PlayOf(g[0].S.Me) != null, 3, all));
            Assert.AreEqual(0, g[0].S.PlayOf(g[0].S.Me).Ground);
            foreach (MeetAct act in new[] { MeetAct.Board, MeetAct.Chase, MeetAct.Spar })
            {
                g[2].S.Ask(g[3].S.Me, (int)act);
                Run(h, 1, all);
                Assert.IsNull(g[2].S.PlayOf(g[2].S.Me), act + ": đang có trận khác");
                StringAssert.Contains("Bé g0 và Bé g1 đang chơi dở", g[2].Notes.Last());
            }
            g[2].S.Ask(g[3].S.Me, (int)MeetAct.Lick);
            Assert.IsTrue(Until(h, () => g[2].S.PlayOf(g[2].S.Me) != null, 3, all), "trò hiền thì chơi cùng lúc được");
            Assert.AreNotEqual(0, g[2].S.PlayOf(g[2].S.Me).Ground);
            Assert.AreEqual(1, host.S.Plays.Count(p => YardPlan.IsMatch(p.Act)));
            g[2].S.Ask(g[3].S.Me, (int)MeetAct.Chase);   // đang chơi dở mà đòi trận: không được thì cứ chơi tiếp, không bị bỏ ngang
            Run(h, 1, all);
            Assert.AreEqual((int)MeetAct.Lick, g[2].S.PlayOf(g[2].S.Me)?.Act);
            Assert.IsTrue(Until(h, () => g[0].S.PlayOf(g[0].S.Me) == null, 400, all), "ván cờ rồi cũng xong");
            g[2].S.Ask(g[3].S.Me, (int)MeetAct.Chase);
            Assert.IsTrue(Until(h, () => g[2].S.PlayOf(g[2].S.Me)?.Act == (int)MeetAct.Chase, 3, all), "trận kia xong thì tới lượt");
        }

        /// <summary>Cả buổi 5 bé tự rủ nhau lung tung: không lúc nào có 2 trận, không lúc nào 2 cặp chung 1 bãi.</summary>
        [Test]
        public void NeverTwoMatches_WhateverPeopleAsk()
        {
            ParkHall h = Hall();
            var host = new Phone(h, "lan", null);
            Run(h, 0.5, host);
            Phone[] g = Enumerable.Range(0, 3).Select(i => new Phone(h, "g" + i, "lan", host.Now)).ToArray();
            Phone[] all = g.Prepend(host).ToArray();
            host.S.NearCame(3);
            var rng = new SeededRandom(77);
            int matches = 0, plays = 0, seen = 0;
            for (int s = 0; s < 400; s++)
            {
                Phone who = all[rng.Next(all.Length)];
                int to = rng.Next(5), act = rng.Next(10) - 1;
                if (s % 3 == 0) who.S.Ask(to, act);
                Run(h, 0.5, all);
                List<ParkPlayInfo> now = host.S.Plays.ToList();
                matches = Math.Max(matches, now.Count(p => YardPlan.IsMatch(p.Act)));
                plays = Math.Max(plays, now.Count);
                seen += now.Count;
                Assert.AreEqual(now.Count, now.Select(p => p.Ground).Distinct().Count());
            }
            Assert.AreEqual(1, matches);
            Assert.AreEqual(2, plays, "2 cặp chơi cùng lúc được");
            Assert.Greater(seen, 100);
        }

        // ------------------------------------------------------------------ ván cờ nhiều máy cùng xem

        [Test]
        public void Board_EveryPhoneShowsTheSameGame_EvenLateOrLagging()
        {
            for (int seed = 0; seed < 3; seed++)
            {
                ParkHall h = Hall();
                string clever = BoardMind.Make(0.9f, PetWays.Neighbour("dnaa", 2).Manner).Write(), simple = BoardMind.Make(0.15f, PetWays.Neighbour("dnab", 2).Manner).Write();
                var a = new Phone(h, "a", "lan", seed * 13.7, clever);
                var b = new Phone(h, "b", "lan", seed * 13.7, simple) { Lag = 12 + seed * 9 };
                var watch = new Phone(h, "c", "lan", seed * 13.7) { Lag = 5 };
                Run(h, 1.5, a, b, watch);
                Assert.IsTrue(Until(h, () => { a.S.Ask(b.S.Me, (int)MeetAct.Board); return a.S.PlayOf(a.S.Me)?.Act == (int)MeetAct.Board; }, 60, a, b, watch));
                Run(h, 32, a, b, watch);
                var late = new Phone(h, "d", "lan", a.Now);   // vào giữa ván
                Assert.IsTrue(Until(h, () => a.S.PlayOf(a.S.Me)?.Act != (int)MeetAct.Board, 420, a, b, watch, late), "ván cờ xong");
                Run(h, 20, a, b, watch, late);
                Assert.Greater(a.Games.Count, 0);
                CollectionAssert.AreEqual(a.Games, b.Games, "2 người chơi thấy cùng ván");
                CollectionAssert.AreEqual(a.Games, watch.Games, "người xem cũng vậy");
                CollectionAssert.IsSubsetOf(late.Games, a.Games, "người vào sau thấy đúng ván đang dở");
            }
        }

        [Test]
        public void Board_TheOwnersPhoneDecides_ForItsOwnPet()
        {
            var a = new MeetPet { Ways = PetWays.Neighbour("x", 2), Mind = BoardMind.Make(0.5f, PetWays.Neighbour("x", 2).Manner), Walk = 1f, Run = 2.4f };
            var b = new MeetPet { Ways = PetWays.Neighbour("y", 2), Mind = BoardMind.Make(0.5f, PetWays.Neighbour("y", 2).Manner), Walk = 1f, Run = 2.4f };
            var d = new PlayDate(a, b, "Kem", "Bơ", 2, new SeededRandom(4), MeetAct.Board);
            var sent = new List<string>();
            d.Share(who => who == 0, sent.Add);
            var g = new BoardGame();
            int games = 0;
            d.BoardPlayed += x => games++;
            string told = null;
            for (float t = 0f; t < 300f && !d.Over; t += 1f / 30f)
            {
                d.Update(1f / 30f);
                foreach (MeetPet m in new[] { a, b })
                    if (m.Moving)
                    {
                        Vector2 go = m.Goal - m.Pos;
                        if (go.Length() > 0.02f) m.Pos += Vector2.Normalize(go) * Math.Min(go.Length(), m.Speed / 30f);
                    }
                // "máy kia": bé Bơ luôn đi ô trống nhỏ nhất, không theo não mà máy này đoán
                string last = sent.LastOrDefault();
                if (d.Idea != null && d.Idea.Who == 1 && !d.Idea.Chosen)
                {
                    BoardMoves.TryRead(last ?? "10", out int round, out int first, out List<int> cells);
                    string now = d.Idea.Cells.Count(c => c != 0) == 0 && cells.Count > 0 ? null : last;
                    if (now == null) { first = 1; cells = new List<int>(); round = 1 + games; }
                    if (last == null) first = 1;
                    cells.Add(Enumerable.Range(0, 9).First(c => d.Idea.Cells[c] == 0));
                    string say = BoardMoves.Write(round, first, cells);
                    if (say == told) continue;
                    d.Hear(told = say);
                }
                if (d.Idea != null && d.Idea.Who == 1 && d.Idea.Chosen) Assert.AreEqual(told[told.Length - 1] - '0', d.Idea.Looking, "bé Bơ đi đúng ô máy kia báo");
            }
            Assert.IsTrue(d.Over);
            Assert.Greater(games, 0);
            Assert.IsTrue(sent.All(BoardMoves.Valid));
        }

        [Test]
        public void BoardMoves_RefusesNonsense()
        {
            Assert.IsTrue(BoardMoves.Valid("10408"));
            Assert.IsTrue(BoardMoves.Valid("21"));
            foreach (string bad in new[] { null, "", "1", "0040", "1240", "1044", "109", "10x", "1003142567", "10012345678888" }) Assert.IsFalse(BoardMoves.Valid(bad), bad);   // 0,3,1,4,2 = thắng rồi còn đi
        }

        // ------------------------------------------------------------------ chơi không mạng

        [Test]
        public void LocalYard_ThePetsPlayByThemselves()
        {
            var cfg = new GameConfig();
            DateTime utc = new DateTime(2027, 1, 2, 13, 0, 0, DateTimeKind.Utc);
            int next = 40;
            var host = new ParkPet { Name = "Lan", PetName = "Bơ", Stage = 2, Bot = true, Who = 12, Dna = "x" };
            var y = new LocalYard(new SeededRandom(8), cfg, () => utc, host, 1, () => next++);
            var s = new ParkSession(y, () => new NetTicket { PetName = "Kem", Stage = 2 }, "home-12");
            var acts = new List<int>();
            int most = 0;
            s.PlayBegan += p => { if (p.A == s.Me || p.B == s.Me) acts.Add(p.Act); };
            float left = 0f;
            for (int i = 0; i < 60 * 12 * 10; i++)
            {
                s.Update(0.1f);
                if (s.Inviter >= 0) s.Answer(true);
                ParkPlayInfo mine = s.PlayOf(s.Me);
                left = mine == null ? 20f : left - 0.1f;
                if (mine != null && left <= 0f) s.Finished(mine, new Vector2(0f, -4f));
                most = Math.Max(most, s.Pets.Count);
            }
            Assert.IsTrue(s.Online);
            Assert.IsFalse(s.Live);
            Assert.AreEqual((int)MeetAct.Greet, acts[0], "bé chủ nhà chạy ra đón trước");
            Assert.Greater(acts.Count, 12, "chơi xong lát sau lại rủ: " + acts.Count);
            Assert.Greater(acts.Distinct().Count(), 4, "đủ trò");
            Assert.That(most, Is.InRange(3, 4), "có hàng xóm khác ghé cùng");
            Assert.IsTrue(s.HostPet.Bot, "thẻ vẫn ghi là hàng xóm");
        }

        // ------------------------------------------------------------------ bé tự chơi (YardUrge)

        [Test]
        public void PetsPlayOnTheirOwn_OneMatchAtATime_EveryoneGetsATurn()
        {
            ParkHall h = Hall();
            var phones = new List<Phone> { new Phone(h, "lan", null).Lives(3) };
            Run(h, 1, phones.ToArray());
            for (int i = 0; i < 3; i++)
            {
                phones.Add(new Phone(h, "g" + i, "lan", phones[0].Now).Lives((ulong)(11 + i)));
                Run(h, 1, phones.ToArray());
            }
            var played = new HashSet<int>();
            int matches = 0, together = 0, last = 0;
            for (double t = 0; t < 420; t += 0.5)
            {
                Run(h, 0.5, phones.ToArray());
                List<ParkPlayInfo> now = phones[1].S.Plays.ToList();
                int m = now.Count(p => YardPlan.IsMatch(p.Act));
                Assert.LessOrEqual(m, 1, "mỗi lúc chỉ 1 trận");
                if (m == 1 && last == 0) matches++;
                last = m;
                if (now.Count > 1) together++;
                foreach (ParkPlayInfo p in now)
                {
                    played.Add(p.A);
                    played.Add(p.B);
                    Assert.AreNotEqual(p.A, p.B);
                }
                Assert.AreEqual(now.SelectMany(p => new[] { p.A, p.B }).Count(), now.SelectMany(p => new[] { p.A, p.B }).Distinct().Count(), "1 bé không chơi 2 trò cùng lúc");
                Assert.AreEqual(now.Count, now.Select(p => p.Ground).Distinct().Count(), "mỗi cặp 1 bãi");
            }
            Assert.AreEqual(4, played.Count, "bé nào cũng được chơi");
            Assert.GreaterOrEqual(matches, 2);
            Assert.Greater(together, 4, "trò hiền thì cặp khác vẫn chơi được cùng lúc");
        }

        [Test]
        public void IdlePets_StepOffAGroundInUse_AndWatchFromTheEdge()
        {
            for (int g = 0; g < YardPlan.Grounds.Length; g++)
                for (int k = 0; k < 12; k++)
                {
                    Vector2 at = YardPlan.Grounds[g] + new Vector2((float)Math.Cos(k), (float)Math.Sin(k)) * (k * 0.12f);
                    Assert.IsNull(YardPlan.StepAside(at, new List<int>()), "bãi trống thì đứng đâu cũng được");
                    Vector2? to = YardPlan.StepAside(at, new List<int> { g, g == 0 ? 1 : 0 });
                    Assert.IsTrue(to.HasValue, g + " " + at);
                    foreach (int b in new[] { g, g == 0 ? 1 : 0 }) Assert.Greater(Vector2.Distance(to.Value, YardPlan.Grounds[b]), YardPlan.KeepOff(b));
                    Assert.Less(Vector2.Distance(Map.Grid.Stand(to.Value), to.Value), 0.9f, "chỗ đứng xem phải đi tới được");
                }

            ParkHall h = Hall();
            var phones = new List<Phone> { new Phone(h, "lan", null).Lives(3) };
            Run(h, 1, phones.ToArray());
            for (int i = 0; i < 4; i++)
            {
                phones.Add(new Phone(h, "g" + i, "lan", phones[0].Now).Lives((ulong)(31 + i)));
                Run(h, 1, phones.ToArray());
            }
            int on = 0, all = 0;
            for (double t = 0; t < 240; t += 0.5)
            {
                Run(h, 0.5, phones.ToArray());
                foreach (ParkPlayInfo p in phones[0].S.Plays)
                    for (int i = 1; i < phones.Count; i++)
                    {
                        CastPet me = phones[i].Cast.Find(phones[i].S.Me);
                        if (me == null || me.Body.Meet != null || me.Body.Moving || phones[i].S.PlayOf(phones[i].S.Me) != null) continue;
                        all++;
                        if (Vector2.Distance(me.Body.Pos, YardPlan.Grounds[p.Ground]) < YardPlan.KeepOff(p.Ground) - 0.2f) on++;
                    }
            }
            TestContext.WriteLine(on + " / " + all + " lúc còn đứng trên bãi đang có cặp chơi");
            Assert.Greater(all, 200);
            Assert.Less(on, all * 0.08f, "chỉ vướng đúng một nhịp trước khi lùi ra");
        }

        [Test]
        public void HostAsleep_SaysSo_ThenPlaysOnceAwake()
        {
            ParkHall h = Hall();
            string busy = ParkMsg.Asleep;
            var host = new Phone(h, "lan", null).Lives(3, () => busy);
            Run(h, 1, host);
            var a = new Phone(h, "a", "lan", host.Now);
            var said = new List<string>();
            a.S.Note += said.Add;
            Run(h, 1, host, a);
            a.S.Ask(0, YardPlan.Board);
            Run(h, 3, host, a);
            Assert.IsNull(a.S.PlayOf(0));
            StringAssert.Contains("đang ngủ", said.Last());
            busy = null;
            Run(h, 9, host, a);
            a.S.Ask(0, YardPlan.Board);
            Assert.IsTrue(Until(h, () => a.S.PlayOf(0) != null, 4, host, a));
        }

        [Test]
        public void GateSpots_MatchTheFence()
        {
            Assert.AreEqual(GardenLayout.CreateDefault().Max.X, GardenSpots.GateX, 1e-4f);
            Assert.That(YardPlan.Gate.Y, Is.InRange(GardenSpots.GateZ0 + 0.5f, GardenSpots.GateZ1 - 0.5f), "khách vào đúng khe cổng");
            Assert.That(GardenSpots.GateX - YardPlan.Gate.X, Is.InRange(0.3f, 1.2f));
        }
    }
}
