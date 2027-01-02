using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Online;
using PawAI.Pet;

namespace PawAI.Server.Tests
{
    /// <summary>Công viên chung (GDD G108) chạy thật: máy chủ + 2 người chơi nối WebSocket.</summary>
    public partial class ServerTests
    {
        /// <summary>Nét riêng mỗi máy gửi lên (G111); không có trong bảng = bản game cũ, không gửi.</summary>
        private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, string> WaysSent = new System.Collections.Concurrent.ConcurrentDictionary<string, string>();

        private static ParkSession EnterPark(Player p)
        {
            Connect(p);
            return new ParkSession(p.Net, () =>
            {
                NetTicket t = NetTicket.From(p.Ticket());
                WaysSent.TryGetValue(p.Id, out t.Ways);
                return t;
            });
        }

        [Test]
        public void Park_TwoPlayers_Meet_Play_Befriend_Leave()
        {
            using (var server = new LiveServer(o => o.ParkNeighbours = 0))
            {
                Player a = NewPlayer(server, "Kem"), b = NewPlayer(server, "Bơ");
                ParkSession pa = EnterPark(a), pb = EnterPark(b);
                void A() { a.Pump(); pa.Update(0.01f); }
                void B() { b.Pump(); pb.Update(0.01f); }
                PumpUntil(() => pa.Online && pb.Online && pa.Pets.Count == 2 && pb.Pets.Count == 2, 10, A, B);
                Assert.IsTrue(pa.Live);
                Assert.AreEqual(2, pa.People);
                ParkPet other = pa.Pets.Single(p => p.N != pa.Me);
                Assert.AreEqual("Bơ", other.PetName);
                Assert.AreEqual(b.Name, other.Name, "thấy tên chủ do máy chủ giữ");
                Assert.AreEqual(b.Pets.DnaCode, other.Dna);
                Assert.IsFalse(other.Bot);

                ParkPet moved = null;
                pb.Moved += p => moved = p;
                pa.Go(ParkPlan.Gate, new Vector2(3f, -6f), true);
                PumpUntil(() => moved != null, 5, A, B);
                Assert.AreEqual(3f, moved.Gx, 0.01f);
                pa.Use((int)ParkSpotKind.Slide);
                PumpUntil(() => pb.Find(pa.Me).Spot == (int)ParkSpotKind.Slide && pa.Mine.Spot == (int)ParkSpotKind.Slide, 5, A, B);

                int said = -1;
                pb.Said += (n, k) => said = n == pa.Me ? k : said;
                pa.Say(1);
                PumpUntil(() => said == 1, 5, A, B);

                pa.Ask(pb.Me, 1);
                PumpUntil(() => pb.Inviter == pa.Me, 5, A, B);
                Assert.AreEqual(0, pb.Plays.Count, "chưa đồng ý thì chưa chơi");
                pb.Answer(true);
                PumpUntil(() => pa.Plays.Count == 1 && pb.Plays.Count == 1, 5, A, B);
                Assert.AreEqual(pa.Plays[0].Seed, pb.Plays[0].Seed, "2 máy diễn cùng 1 diễn biến");
                pa.Finished(pa.Plays[0], ParkPlan.Grounds[0]);
                PumpUntil(() => pa.Plays.Count == 0 && pb.Plays.Count == 0, 5, A, B);

                string note = null;
                pa.Note += t => note = t;
                pa.Befriend(pb.Me);
                PumpUntil(() => note != null, 5, A, B);
                Assert.AreEqual(a.Id, List(b).Requests.Single().Id, note);

                b.Net.Disconnect();
                PumpUntil(() => pa.Pets.Count == 1, 10, A);
                pa.Leave();
            }
        }

        [Test]
        public void Park_Alone_NeighboursAreLabelled_AndBadTicketIsRefused()
        {
            using (var server = new LiveServer())
            {
                Player a = NewPlayer(server, "Kem");
                Connect(a);
                var bad = new ParkSession(a.Net, () =>
                {
                    NetTicket t = NetTicket.From(a.Ticket());
                    t.Stats.Atk = NetProto.Bits(99999f);
                    return t;
                });
                int tries = 0;
                PumpUntil(() => ++tries > 150, 10, () => { a.Pump(); bad.Update(0.01f); });
                Assert.IsFalse(bad.Online);
                bad.Leave();

                ParkSession pa = EnterPark(a);
                PumpUntil(() => pa.Pets.Count >= 3, 15, () => { a.Pump(); pa.Update(0.01f); });
                Assert.AreEqual(1, pa.People);
                Assert.IsTrue(pa.Pets.Where(p => p.N != pa.Me).All(p => p.Bot && p.Who != null), "ghi rõ là hàng xóm, biết là ai để kết bạn");
                Assert.IsTrue(pa.Pets.Where(p => p.N != pa.Me).All(p => p.Name == Town.Of(p.Who.Value).Name && p.PetName == Town.Of(p.Who.Value).PetName), "máy chủ và máy người chơi cùng biết một người");
                pa.Leave();
            }
        }

        /// <summary>G111: nét riêng đi trọn vòng máy A → máy chủ → máy B, cả ở công viên lẫn thẻ bạn bè; bản game cũ không gửi thì vẫn chơi được, gửi bậy thì máy chủ bỏ.</summary>
        [Test]
        public void Park_AndFriends_SeeThePetsOwnWays()
        {
            using (var server = new LiveServer(o => o.ParkNeighbours = 0))
            {
                Player a = NewPlayer(server, "Kem"), b = NewPlayer(server, "Bơ"), old = NewPlayer(server, "Cũ"), bad = NewPlayer(server, "Phá");
                string kem = PetWays.Neighbour("kem", 3).Write(), bo = PetWays.Neighbour("bơ", 3).Write();
                WaysSent[a.Id] = kem;
                WaysSent[b.Id] = bo;
                WaysSent[bad.Id] = "<size=99>xin chào";
                Player[] all = { a, b, old, bad };
                ParkSession[] s = all.Select(EnterPark).ToArray();
                void Pump()
                {
                    for (int i = 0; i < all.Length; i++)
                    {
                        all[i].Pump();
                        s[i].Update(0.01f);
                    }
                }
                PumpUntil(() => s.All(x => x.Online && x.Pets.Count == 4), 15, Pump);
                foreach (ParkSession x in s)   // máy nào cũng thấy cùng 1 bộ nét, kể cả nét của chính mình
                {
                    Assert.AreEqual(kem, x.Pets.Single(p => p.PetName == "Kem").Ways);
                    Assert.AreEqual(bo, ParkCards.WaysOf(x.Pets.Single(p => p.PetName == "Bơ")).Write());
                    Assert.IsNull(x.Pets.Single(p => p.PetName == "Cũ").Ways);
                    Assert.IsNull(x.Pets.Single(p => p.PetName == "Phá").Ways, "sai khuôn thì không chuyển cho ai");
                }
                foreach (ParkSession x in s) x.Leave();
            }
        }
    }
}
