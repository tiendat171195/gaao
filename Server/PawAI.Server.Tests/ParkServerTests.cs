using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Online;

namespace PawAI.Server.Tests
{
    /// <summary>Công viên chung (GDD G108) chạy thật: máy chủ + 2 người chơi nối WebSocket.</summary>
    public partial class ServerTests
    {
        private static ParkSession EnterPark(Player p)
        {
            Connect(p);
            return new ParkSession(p.Net, () => NetTicket.From(p.Ticket()));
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
                Assert.IsTrue(pa.Pets.Where(p => p.N != pa.Me).All(p => p.Bot));
                pa.Leave();
            }
        }
    }
}
