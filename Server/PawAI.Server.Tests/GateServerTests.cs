using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Online;

namespace PawAI.Server.Tests
{
    /// <summary>Cổng vườn (GDD G116) chạy thật: đóng mở cổng, xin qua chơi 15 phút, nhiều khách cùng lúc, đóng cổng thì khách về.</summary>
    public partial class ServerTests
    {
        private static ApiResult<FriendsReply> SetGate(Player p, bool open) => Ask<FriendsReply>(p, d => p.Api.SetGate(open, d));
        private static ApiResult<FriendsReply> Knock(Player p, Player at) => Ask<FriendsReply>(p, d => p.Api.Knock(at.Id, d));
        private static ApiResult<FriendsReply> AnswerKnock(Player p, Player who, bool yes) => Ask<FriendsReply>(p, d => p.Api.AnswerKnock(who.Id, yes, d));
        private static FriendInfo Of(ApiResult<FriendsReply> r, Player p) => r.Value.Friends.Single(f => f.Id == p.Id);

        private static void SendCard(Player p) => Assert.IsTrue(Ask<FriendChat>(p, d => p.Api.PutPet(new FriendPet { Ticket = NetTicket.From(p.Ticket()) }, d)).Ok);

        private static ParkSession GoTo(Player p, Player owner) => new ParkSession(p.Net, () => NetTicket.From(p.Ticket()), owner.Id);

        [Test]
        public void Gate_Closed_FriendsMustAsk_AndTheOwnerDecides()
        {
            using (var server = new LiveServer())
            {
                Player lan = NewPlayer(server, "Bơ"), a = NewPlayer(server, "Kem"), stranger = NewPlayer(server, "Mun");
                MakeFriends(a, lan);
                SendCard(lan);
                Assert.IsTrue(List(lan).GateOpen, "chưa đụng tới thì cổng mở như trước");
                Assert.AreEqual("open", Code(Knock(a, lan)) ?? "open", "cổng đang mở thì khỏi xin, cũng không báo lỗi");
                Assert.AreEqual(0, List(lan).Visits.Count);

                Assert.IsFalse(SetGate(lan, false).Value.GateOpen);
                FriendInfo seen = List(a).Friends.Single();
                Assert.IsFalse(seen.GateOpen);
                Assert.IsFalse(seen.CanWalkIn());
                Assert.IsNotNull(seen.Pet, "bản mới vẫn thấy bé (để nhắn tin, khiêu chiến)");

                Connect(a);
                ParkSession s = GoTo(a, lan);
                PumpUntil(() => s.Refused != null, 5, a.Pump, () => s.Update(0.01f));
                Assert.AreEqual(ParkMsg.Closed, s.Refused, "máy chủ chặn, không chỉ giao diện");
                s.Leave();

                Assert.AreEqual(403, Knock(stranger, lan).Status);
                FriendInfo asked = Of(Knock(a, lan), lan);
                Assert.AreEqual((int)VisitAskState.Waiting, asked.Ask);
                Assert.That(asked.AskLeft, Is.InRange(VisitRules.Minutes * 60 - 20, VisitRules.Minutes * 60));
                VisitAsk ask = List(lan).Visits.Single();
                Assert.AreEqual(a.Id, ask.Id);
                Assert.AreEqual(a.Name, ask.Name);

                Assert.AreEqual(0, AnswerKnock(lan, a, true).Value.Visits.Count, "trả lời xong thì lời xin rời hộp thư");
                Assert.AreEqual((int)VisitAskState.Yes, List(a).Friends.Single().Ask);
                s = GoTo(a, lan);
                PumpUntil(() => s.Online, 5, a.Pump, () => s.Update(0.01f));
                Assert.AreEqual("Bơ", s.HostPet.PetName);
                Assert.IsTrue(s.HostPet.Away);
                Assert.AreEqual(410, AnswerKnock(lan, a, false).Status, "trả lời rồi thì thôi");
            }
        }

        private static string Code(ApiResult<FriendsReply> r) => r.Ok ? null : r.ErrorCode;

        /// <summary>15 phút tính từ lúc gửi, theo đồng hồ máy chủ: duyệt muộn không được cộng thêm giờ.</summary>
        [Test]
        public void Knock_LivesFifteenMinutes_FromTheMomentItWasSent()
        {
            using (var server = new LiveServer())
            {
                Player lan = NewPlayer(server, "Bơ"), a = NewPlayer(server, "Kem"), b = NewPlayer(server, "Mun");
                MakeFriends(a, lan);
                MakeFriends(b, lan);
                GameStore st = server.Store;
                DateTime t0 = DateTime.UtcNow;
                DateTime At(double minutes) => t0.AddMinutes(minutes);
                bool May(Player p, double minutes) => st.MayVisit(p.Id, lan.Id, At(minutes), out _);
                st.SetGate(lan.Id, false, At(-60));
                Assert.AreEqual(KnockResult.Ok, st.Knock(a.Id, lan.Id, At(0)));
                Assert.IsFalse(May(a, 1), "chưa duyệt");
                Assert.AreEqual(KnockResult.Ok, st.Knock(a.Id, lan.Id, At(10)), "xin lại lúc còn hiệu lực: vẫn là lời xin cũ");
                Assert.IsTrue(st.AnswerKnock(lan.Id, a.Id, true, At(12)));
                Assert.IsTrue(May(a, 14.9));
                Assert.IsFalse(May(a, 15), "duyệt rồi mà vào sau 15 phút thì lời mời mất hiệu lực");
                Assert.AreEqual(0, st.FriendsOf(a.Id, At(15.1)).Friends.Single().Ask);
                Assert.IsTrue(st.VisitCounts(a.Id, lan.Id, At(40)), "vào kịp rồi chơi lâu thì vẫn được tính điểm thân");
                Assert.IsFalse(st.VisitCounts(b.Id, lan.Id, At(40)), "không được mời thì không");

                Assert.AreEqual(KnockResult.Ok, st.Knock(a.Id, lan.Id, At(20)), "hết hạn thì xin lời mới");
                Assert.AreEqual(1, st.FriendsOf(lan.Id, At(21)).Visits.Count);
                Assert.AreEqual(0, st.FriendsOf(lan.Id, At(36)).Visits.Count, "không ai trả lời: tự mất khỏi hộp thư");
                Assert.IsFalse(st.AnswerKnock(lan.Id, a.Id, true, At(36)), "duyệt muộn không được");

                Assert.AreEqual(KnockResult.Ok, st.Knock(a.Id, lan.Id, At(40)));
                Assert.IsTrue(st.AnswerKnock(lan.Id, a.Id, false, At(41)));
                Assert.AreEqual(KnockResult.TooSoon, st.Knock(a.Id, lan.Id, At(43)), "vừa bị từ chối");
                FriendInfo no = st.FriendsOf(a.Id, At(43)).Friends.Single();
                Assert.AreEqual((int)VisitAskState.No, no.Ask);
                Assert.AreEqual(180, no.AskLeft, "còn 3 phút nữa mới xin lại được");
                Assert.AreEqual(KnockResult.Ok, st.Knock(a.Id, lan.Id, At(46.1)));

                CollectionAssert.AreEqual(new[] { a.Id }, st.SetGate(lan.Id, true, At(47)), "mở cổng: người đang chờ được báo");
                Assert.IsTrue(May(a, 48));
                Assert.IsTrue(May(b, 48));
                st.SetGate(lan.Id, false, At(49));
                Assert.IsFalse(May(a, 50), "đóng lại thì lời xin cũ không còn");
                Assert.AreEqual(KnockResult.Ok, st.Knock(a.Id, lan.Id, At(50)));
                Assert.IsTrue(st.CancelKnock(a.Id, lan.Id, At(51)));
                Assert.AreEqual(0, st.FriendsOf(lan.Id, At(51)).Visits.Count);
                st.Knock(a.Id, lan.Id, At(53));
                st.RemoveFriend(a.Id, lan.Id, false);
                Assert.AreEqual(0, st.FriendsOf(lan.Id, At(53)).Visits.Count, "hủy bạn thì lời xin cũng mất");
            }
        }

        [Test]
        public void Knock_DoesNotPileUp()
        {
            using (var server = new LiveServer())
            {
                GameStore st = server.Store;
                DateTime now = DateTime.UtcNow;
                string New(string name) => st.CreateGuest(name, now, out _).Id;
                void Friends(string x, string y) => Assert.AreEqual(AddFriendResult.Ok, st.AddFriend(x, st.FriendCode(y), now, out _, out _), "mời");
                string me = New("a");
                var homes = new List<string>();
                for (int i = 0; i <= VisitRules.MaxSent; i++)
                {
                    string o = New("nhà" + i);
                    homes.Add(o);
                    Friends(me, o);
                    st.AcceptFriend(o, me, now, out _);
                    st.SetGate(o, false, now);
                    Assert.AreEqual(i < VisitRules.MaxSent ? KnockResult.Ok : KnockResult.TooManySent, st.Knock(me, o, now));
                }
                Assert.AreEqual(KnockResult.Ok, st.Knock(me, homes.Last(), now.AddMinutes(16)), "các lời cũ hết hạn thì gửi được tiếp");
            }
        }

        [Test]
        public void Yard_SeveralFriendsAtOnce_ThenTheGateCloses()
        {
            using (var server = new LiveServer())
            {
                Player lan = NewPlayer(server, "Bơ"), a = NewPlayer(server, "Kem"), b = NewPlayer(server, "Mun");
                MakeFriends(a, lan);
                MakeFriends(b, lan);
                SendCard(lan);
                foreach (Player p in new[] { lan, a, b }) Connect(p);
                ParkSession home = ParkSession.AtHome(lan.Net, () => NetTicket.From(lan.Ticket()), () => new System.Numerics.Vector2(1f, -3f)), sa = GoTo(a, lan), sb = GoTo(b, lan);
                void L() { lan.Pump(); home.Update(0.01f); if (home.Inviter >= 0) home.Answer(true); }
                void A() { a.Pump(); sa.Update(0.01f); if (sa.Inviter >= 0) sa.Answer(true); }
                void B() { b.Pump(); sb.Update(0.01f); if (sb.Inviter >= 0) sb.Answer(true); }
                PumpUntil(() => home.Online && home.Pets.Count == 3 && sa.Pets.Count == 3 && sb.Pets.Count == 3, 10, L, A, B);
                Assert.IsFalse(sa.HostPet.Away, "chủ đang ở nhà: bé thật tiếp khách");
                sa.Ask(sb.Me, YardPlan.Board);
                PumpUntil(() => home.Plays.Count == 1 && sb.Plays.Count == 1, 5, L, A, B);
                string note = null;
                home.Note += t => note = t;
                home.Ask(sa.Me, YardPlan.Chase);
                PumpUntil(() => note != null, 5, L, A, B);
                StringAssert.Contains("Kem đang chơi với bé khác", note);
                string moves = null;
                sb.BoardMoved += (p, m) => moves = m;
                sa.Decided(sa.PlayOf(sa.Me), "104");
                PumpUntil(() => moves == "104", 5, L, A, B);

                Assert.IsFalse(SetGate(lan, false).Value.GateOpen);
                Player c = NewPlayer(server, "Xíu");
                MakeFriends(c, lan);
                Connect(c);
                ParkSession sc = GoTo(c, lan);
                PumpUntil(() => sc.Refused == ParkMsg.Closed, 5, c.Pump, () => sc.Update(0.01f));
                Assert.IsTrue(sa.Online && sb.Online, "đang chơi dở thì chơi nốt");
                sa.Finished(sa.PlayOf(sa.Me), YardPlan.Grounds[0]);
                PumpUntil(() => sa.Refused == ParkMsg.Closed && sb.Refused == ParkMsg.Closed && home.Pets.Count == 1, 10, L, A, B);

                Assert.IsTrue(Ask<FriendsReply>(a, d => a.Api.Visited(lan.Id, new VisitReport { Chase = 1 }, d)).Ok, "vừa về sau lúc đóng cổng: vẫn tính điểm thân");
            }
        }

        /// <summary>Bản game cũ không biết cổng vườn: nhà đóng cổng thì không lấy được thẻ bé nên không tự mở vườn ra chơi được.</summary>
        [Test]
        public void Gate_HoldsForOldGamesToo()
        {
            using (var server = new LiveServer())
            {
                Player lan = NewPlayer(server, "Bơ"), a = NewPlayer(server, "Kem");
                MakeFriends(a, lan);
                SendCard(lan);
                FriendsReply Old() => Ask<FriendsReply>(a, d => a.Api.Call("GET", "/v1/friends", null, d)).Value;
                Assert.IsNotNull(Old().Friends.Single().Pet);
                SetGate(lan, false);
                Assert.IsNull(Old().Friends.Single().Pet);
                server.Store.SetGate(lan.Id, false, DateTime.UtcNow);
                Knock(a, lan);
                AnswerKnock(lan, a, true);
                Assert.IsNotNull(Old().Friends.Single().Pet, "được mời thì lại qua được");
            }
        }
    }
}
