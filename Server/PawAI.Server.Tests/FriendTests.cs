using System;
using System.Linq;
using NUnit.Framework;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Online;
using PawAI.Pet;

namespace PawAI.Server.Tests
{
    /// <summary>Bạn bè end-to-end (G103): mã kết bạn, lời mời, nhắn tin, qua thăm, khiêu chiến — qua HTTP + WebSocket thật.</summary>
    public partial class ServerTests
    {
        private static ApiResult<T> Ask<T>(Player p, Action<Action<ApiResult<T>>> call)
        {
            ApiResult<T> r = null;
            call(x => r = x);
            PumpUntil(() => r != null, 10, p.Pump);
            return r;
        }

        private static FriendsReply List(Player p) => Ask<FriendsReply>(p, p.Api.Friends).Value;

        private static Player NewPlayer(LiveServer s, string pet)
        {
            var p = new Player(s.BaseUrl, pet);
            Login(p);
            return p;
        }

        private static void MakeFriends(Player a, Player b)
        {
            Assert.IsTrue(Ask<FriendsReply>(a, d => a.Api.AddFriend(List(b).Code, d)).Ok);
            Assert.IsTrue(Ask<FriendsReply>(b, d => b.Api.AcceptFriend(a.Id, d)).Ok);
        }

        [Test]
        public void Friends_InviteAcceptChatRemove()
        {
            using (var server = new LiveServer())
            {
                Player a = NewPlayer(server, "Kem"), b = NewPlayer(server, "Bơ"), c = NewPlayer(server, "Mun");
                string codeB = List(b).Code;
                Assert.AreEqual(codeB, List(b).Code, "mã kết bạn cố định");
                Assert.AreEqual(404, Ask<FriendsReply>(a, d => a.Api.AddFriend("ZZZZ-ZZZZ", d)).Status);
                Assert.AreEqual(400, Ask<FriendsReply>(a, d => a.Api.AddFriend("abc", d)).Status);
                Assert.AreEqual("self", Ask<FriendsReply>(b, d => b.Api.AddFriend(codeB, d)).ErrorCode);
                Assert.AreEqual(403, Ask<FriendChat>(a, d => a.Api.Say(b.Id, "chào", d)).Status, "chưa là bạn thì không nhắn được");

                FriendsReply sent = Ask<FriendsReply>(a, d => a.Api.AddFriend(FriendRules.FormatCode(codeB).ToLowerInvariant(), d)).Value;
                Assert.AreEqual(b.Id, sent.Sent.Single().Id);
                Assert.AreEqual(0, sent.Friends.Count);
                Assert.AreEqual(a.Name, List(b).Requests.Single().Name);
                Assert.AreEqual(404, Ask<FriendsReply>(c, d => c.Api.AcceptFriend(a.Id, d)).Status, "người ngoài không nhận hộ được");
                Assert.AreEqual(a.Id, Ask<FriendsReply>(b, d => b.Api.AcceptFriend(a.Id, d)).Value.Friends.Single().Id);
                Assert.AreEqual(0, List(a).Sent.Count);
                Assert.AreEqual("already", Ask<FriendsReply>(a, d => a.Api.AddFriend(codeB, d)).ErrorCode);

                Assert.AreEqual(400, Ask<FriendChat>(a, d => a.Api.Say(b.Id, "  \n ", d)).Status);
                FriendChat chat = Ask<FriendChat>(a, d => a.Api.Say(b.Id, "chào <b>Bơ</b>\n" + new string('x', 500), d)).Value;
                Assert.IsTrue(chat.Lines.Single().Mine);
                StringAssert.StartsWith("chào bBơ/b x", chat.Lines[0].Text);
                Assert.LessOrEqual(chat.Lines[0].Text.Length, FriendRules.TextMax);
                FriendInfo atB = List(b).Friends.Single();
                Assert.AreEqual(1, atB.Unread);
                Assert.IsFalse(atB.Last.Mine);
                Assert.IsFalse(Ask<FriendChat>(b, d => b.Api.Chat(a.Id, d)).Value.Lines.Single().Mine);
                Assert.AreEqual(0, List(b).Friends.Single().Unread, "mở ra là đã đọc");
                Assert.AreEqual(403, Ask<FriendChat>(c, d => c.Api.Chat(a.Id, d)).Status, "người ngoài không đọc được");

                int last = 200;
                for (int i = 0; i < FriendRules.LinesPerMinute + 1; i++) last = Ask<FriendChat>(a, d => a.Api.Say(b.Id, "tin " + i, d)).Status;
                Assert.AreEqual(429, last, "nhắn quá nhanh");

                Assert.AreEqual(0, Ask<FriendsReply>(b, d => b.Api.RemoveFriend(a.Id, true, d)).Value.Friends.Count);
                Assert.AreEqual(0, List(a).Friends.Count, "hủy là hủy cả 2 phía");
                Assert.AreEqual(404, Ask<FriendsReply>(a, d => a.Api.AddFriend(codeB, d)).Status, "bị chặn: như không có mã này");
                Assert.IsTrue(Ask<FriendsReply>(b, d => b.Api.AddFriend(List(a).Code, d)).Ok, "người chặn đổi ý thì mời lại được");
                FriendsReply both = Ask<FriendsReply>(a, d => a.Api.AddFriend(codeB, d)).Value;
                Assert.AreEqual(b.Id, both.Friends.Single().Id, "2 người mời nhau = thành bạn luôn");
                Assert.AreEqual(0, Ask<FriendChat>(a, d => a.Api.Chat(b.Id, d)).Value.Lines.Count, "tin cũ đã xóa");
            }
        }

        [Test]
        public void Friends_PetCardAndVisit()
        {
            using (var server = new LiveServer())
            {
                Player a = NewPlayer(server, "Kem"), b = NewPlayer(server, "Bơ");
                MakeFriends(a, b);
                Assert.IsNull(List(a).Friends[0].Pet);
                var card = new FriendPet { Ticket = NetTicket.From(b.Ticket()), Decor = 6 };
                card.Ticket.Ways = PetWays.Neighbour("bơ", 3).Write();
                card.Ticket.Board = BoardMind.Make(0.9f, null).Write();
                Assert.IsTrue(Ask<FriendChat>(b, d => b.Api.PutPet(card, d)).Ok);
                FriendPet seen = List(a).Friends[0].Pet;
                Assert.AreEqual(card.Ticket.Ways, seen.Ticket.Ways, "G111: qua thăm thấy đúng nét của bé bạn");
                Assert.AreEqual(card.Ticket.Board, seen.Ticket.Board, "G113: bé bạn khôn cỡ nào đi theo thẻ");
                Assert.AreEqual(0.9f, BoardMind.Read(seen.Ticket.Board, null).Wit, 0.03f);
                card.Ticket.Board = "<size=99>";
                Assert.IsTrue(Ask<FriendChat>(b, d => b.Api.PutPet(card, d)).Ok);
                Assert.IsNull(List(a).Friends[0].Pet.Ticket.Board, "sai khuôn thì bỏ, máy bạn tự đoán");
                Assert.AreEqual("Bơ", seen.Ticket.PetName);
                Assert.AreEqual(6, seen.Decor);
                Assert.AreEqual(b.Pets.DnaCode, seen.Ticket.DnaCode);
                card.Ticket.Stats.Atk = NetProto.Bits(99999f);
                Assert.AreEqual(400, Ask<FriendChat>(b, d => b.Api.PutPet(card, d)).Status, "chỉ số ăn gian bị từ chối");

                FriendsReply r = Ask<FriendsReply>(a, d => a.Api.Visited(b.Id, new VisitReport { Chase = 1, Lick = 1, Board = 1 }, d)).Value;
                Assert.AreEqual(6, r.Gained);
                Assert.AreEqual(6, r.Friends[0].Bond);
                Assert.AreEqual(FriendRules.PointsPerDay - 6, Ask<FriendsReply>(a, d => a.Api.Visited(b.Id, new VisitReport { Spar = 900 }, d)).Value.Gained, "mỗi ngày có mức tối đa");
                Assert.AreEqual(0, Ask<FriendsReply>(b, d => b.Api.Visited(a.Id, new VisitReport { Spar = 1 }, d)).Value.Gained, "mức chung của cả cặp");
                FriendInfo atB = List(b).Friends[0];
                Assert.AreEqual(FriendRules.PointsPerDay, atB.Bond);
                Assert.AreEqual(2, atB.Unread);
                StringAssert.Contains("rượt đuổi, liếm lông cho nhau, chơi cờ ca-rô", Ask<FriendChat>(b, d => b.Api.Chat(a.Id, d)).Value.Lines[0].Text);
                Assert.IsTrue(Ask<FriendChat>(b, d => b.Api.PutPet(new FriendPet(), d)).Ok);
                Assert.IsNull(List(a).Friends[0].Pet, "bé mất thì thẻ bé cũng đi");
            }
        }

        [Test]
        public void Friends_Challenge_FriendlyMatch_NoElo()
        {
            using (var server = new LiveServer(o =>
            {
                o.BattleSeconds = 2f;
                o.ChallengeSeconds = 1.0;
            }))
            {
                Player a = NewPlayer(server, "Kem"), b = NewPlayer(server, "Bơ"), c = NewPlayer(server, "Mun");
                MakeFriends(a, b);
                string endedA = null, endedB = null;
                DuelAskMsg askB = null;
                FriendMsg news = null;
                a.Net.ChallengeEnded += (id, why) => endedA = why;
                b.Net.ChallengeEnded += (id, why) => endedB = why;
                b.Net.Challenged += m => askB = m;
                b.Net.FriendNews += m => news = m;

                a.Net.KeepOnline = true;   // tự nối, không cần gọi Connect
                PumpUntil(() => a.Net.State == NetworkState.Online, 10, a.Pump);
                Assert.IsTrue(List(b).Friends[0].Online);
                Assert.IsFalse(List(a).Friends[0].Online);
                Assert.IsTrue(a.Net.Challenge(b.Id, a.Ticket()));
                PumpUntil(() => endedA != null, 10, a.Pump);
                Assert.AreEqual(DuelAskMsg.Offline, endedA);

                Connect(b);
                Connect(c);
                endedA = null;
                c.Net.ChallengeEnded += (id, why) => endedA = why;
                c.Net.Challenge(b.Id, c.Ticket());
                PumpUntil(() => endedA != null, 10, c.Pump, b.Pump);
                Assert.IsNull(askB, "không phải bạn thì không mời đấu được");

                Ask<FriendChat>(a, d => a.Api.Say(b.Id, "đấu không?", d));
                PumpUntil(() => news != null, 10, a.Pump, b.Pump);
                Assert.AreEqual("đấu không?", news.Line.Text, "tin nhắn tới ngay");

                endedA = null;
                a.Net.Challenge(b.Id, a.Ticket());
                PumpUntil(() => askB != null, 10, a.Pump, b.Pump);
                Assert.AreEqual(a.Id, askB.Id);
                Assert.AreEqual("Kem", askB.PetName);
                b.Net.Answer(a.Id, null);
                PumpUntil(() => endedA != null, 10, a.Pump, b.Pump);
                Assert.AreEqual(DuelAskMsg.No, endedA);
                Assert.IsNull(a.Net.Asking);

                endedA = endedB = null;
                a.Net.Challenge(b.Id, a.Ticket());
                PumpUntil(() => endedA != null && endedB != null, 10, a.Pump, b.Pump);
                Assert.AreEqual(DuelAskMsg.Timeout, endedA, "để lâu thì hết hạn, báo cả 2 bên");

                askB = null;
                a.Net.Challenge(b.Id, a.Ticket());
                PumpUntil(() => askB != null, 10, a.Pump, b.Pump);
                Assert.IsTrue(b.Net.Answer(a.Id, b.Ticket()));
                PumpUntil(() => a.Match != null && b.Match != null, 10, a.Pump, b.Pump);
                Assert.IsTrue(a.Match.Friendly && b.Match.Friendly);
                Assert.AreEqual("Bơ", a.Match.Opponent.PetName);
                Enter(a);
                Enter(b);
                Fight(20, a, b);
                Assert.AreEqual(a.Session.Outcome, b.Session.Outcome);
                Assert.IsNull(a.Match.Feed.End.Rank);
                Assert.AreEqual(0, a.Match.Feed.End.Coins + b.Match.Feed.End.Coins);
                RankData rank = server.Store.GetRank(a.Id, DateTime.UtcNow);
                Assert.AreEqual(1000, rank.Elo);
                Assert.AreEqual(0, rank.Wins + rank.Losses + rank.Draws, "khiêu chiến không vào thành tích rank");
                Assert.AreEqual((int)FriendLineKind.Duel, Ask<FriendChat>(a, d => a.Api.Chat(b.Id, d)).Value.Lines.Last().Kind);
                a.Net.LeaveMatch();
                Assert.AreEqual(NetworkState.Online, a.Net.State, "đấu xong lại đấu tiếp được");
            }
        }

        [Test]
        public void Friends_ReplacedConnection_DoesNotPingPong()
        {
            using (var server = new LiveServer())
            {
                Player a = NewPlayer(server, "Kem");
                a.Net.KeepOnline = true;
                PumpUntil(() => a.Net.State == NetworkState.Online, 10, a.Pump);
                var twin = new Player(server.BaseUrl, "Kem") { Token = a.Token };
                Connect(twin);
                PumpUntil(() => a.Net.State == NetworkState.Offline, 10, a.Pump, twin.Pump);
                Assert.IsFalse(a.Net.KeepOnline, "máy khác đang dùng: không giành lại");
                Assert.AreEqual(NetworkState.Online, twin.Net.State);
            }
        }
    }
}
