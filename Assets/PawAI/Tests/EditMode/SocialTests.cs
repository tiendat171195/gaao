using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Online;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Bạn bè phía máy khách (G102): hàng xóm lúc không mạng, chưa đọc, điểm thân, đối thủ dựng từ thẻ bé của bạn.</summary>
    public sealed class SocialTests
    {
        private InMemorySaveService _save;
        private ManualTimeProvider _time;
        private GameConfig _cfg;

        [SetUp]
        public void Setup()
        {
            _save = new InMemorySaveService(new NewtonsoftSerializer());
            _time = new ManualTimeProvider(new DateTime(2027, 1, 1, 5, 0, 0, DateTimeKind.Utc));
            _cfg = new GameConfig();
        }

        private FriendPet Mine()
        {
            OpponentInfo o = BotPlayers.Create(7, 1000, 300f, EvolutionStage.Teen, _cfg);
            return new FriendPet
            {
                Ticket = new NetTicket { PetName = "Bơ", DnaCode = o.DnaCode, Stage = (int)o.Stage, Form = (int)o.Form, Stats = NetStats.From(o.Stats), LearnedMask = o.LearnedMask, Moves = o.Moves },
            };
        }

        private SocialService Local() => new SocialService(new LocalFriends(_save, _time, new SeededRandom(3), _cfg, Mine, () => 1000)) { MyPet = Mine };

        private static void Run(SocialService s, float seconds)
        {
            for (float t = 0f; t < seconds; t += 0.1f) s.Update(0.1f);
        }

        [Test]
        public void Neighbours_AskAcceptChatVisit_AndSurviveRestart()
        {
            SocialService s = Local();
            Run(s, 0.2f);
            Assert.AreEqual(2, s.Requests.Count);
            Assert.AreEqual(2, s.Waiting);
            string id = s.Requests[0].Id;
            s.Accept(id);
            s.Remove(s.Requests[0].Id, false);
            Assert.AreEqual(1, s.Friends.Count);
            Assert.AreEqual(0, s.Requests.Count);
            Assert.AreEqual(1, s.Waiting, "lời chào chưa đọc");

            s.OpenChat(id);
            Assert.AreEqual(0, s.Waiting);
            Assert.AreEqual(1, s.Lines.Count);
            Assert.IsFalse(s.Say("   "));
            Assert.IsTrue(s.Say("đấu một trận không?"));
            Assert.AreEqual(2, s.Lines.Count);
            Run(s, 5f);
            Assert.AreEqual(3, s.Lines.Count, "hàng xóm trả lời");
            Assert.IsFalse(s.Lines[2].Mine);
            Assert.AreEqual(0, s.Waiting, "đang mở khung chat thì coi như đã đọc");

            FriendInfo told = null;
            s.NewLine += (f, l) => told = f;
            s.Say("chào");
            s.CloseChat();
            Run(s, 5f);
            Assert.AreEqual(id, told?.Id);
            Assert.AreEqual(1, s.Waiting);

            int got = -1;
            s.Visited(id, new VisitReport { Chase = 2, Lick = 1 }, (g, err) => got = g);
            Assert.AreEqual(6, got);
            s.Visited(id, new VisitReport { Chase = 40 }, (g, err) => got = g);
            Assert.AreEqual(14, got, "1 ngày tối đa 20 điểm");
            Assert.AreEqual(FriendBond.Familiar, FriendRules.Level(s.Find(id).Bond));

            SocialService again = Local();
            Run(again, 0.2f);
            Assert.AreEqual(20, again.Find(id).Bond);
            Assert.AreEqual(0, again.Requests.Count, "cùng ngày không có thêm ai");
            _time.Advance(TimeSpan.FromDays(1));
            again.Refresh();
            Assert.AreEqual(1, again.Requests.Count, "hôm sau thêm 1 nhà sang làm quen");
        }

        [Test]
        public void Code_IsCheckedBeforeAsking_AndOfflineSaysWhy()
        {
            SocialService s = Local();
            string err = null;
            s.Add("abc", e => err = e);
            StringAssert.Contains("8 chữ", err);
            s.Add("ABCD-EFGH", e => err = e);
            StringAssert.Contains("máy chủ", err);
        }

        [Test]
        public void Opponent_IsTheFriendsOwnPet()
        {
            SocialService s = Local();
            Run(s, 0.2f);
            FriendInfo f = s.Requests[0];
            OpponentInfo o = SocialService.Opponent(f, _cfg);
            Assert.AreEqual(f.Pet.Ticket.PetName, o.PetName);
            Assert.AreEqual(f.Pet.Ticket.DnaCode, o.DnaCode);
            Assert.AreEqual(EvolutionStage.Teen, o.Stage);
            float mine = SocialService.PowerOf(Mine().Ticket.Stats.ToStats(), _cfg.Stats);
            Assert.That(o.Power, Is.InRange(mine * 0.88f, mine * 1.12f));
            Assert.IsNull(SocialService.Opponent(new FriendInfo { Id = "x" }, _cfg), "bạn chưa có bé");
        }

        /// <summary>Nguồn giả kiểu máy chủ: đếm số lần gửi thẻ bé, tự đẩy tin.</summary>
        private sealed class Fake : IFriendSource
        {
            public FriendsReply All = new FriendsReply { Code = "ABCDEFGH" };
            public int Cards, Lists;
            public bool Live => true;
            public bool Ready { get; set; }
            public event Action<FriendMsg> News;
            public void Push(FriendMsg m) => News?.Invoke(m);

            public void List(Action<FriendsReply, string> done)
            {
                Lists++;
                done(All, null);
            }

            public void Add(string code, Action<FriendsReply, string> done) => done(null, "Không có ai dùng mã này");
            public void Accept(string id, Action<FriendsReply, string> done) => done(All, null);
            public void Remove(string id, bool block, Action<FriendsReply, string> done) => done(All, null);
            public void Chat(string id, Action<FriendChat, string> done) => done(new FriendChat(), null);
            public void Say(string id, string text, Action<FriendChat, string> done) => done(null, "Nhắn nhanh quá, chờ chút nhé");
            public void Visited(string id, VisitReport visit, Action<FriendsReply, string> done) => done(All, null);

            public void PutPet(FriendPet pet, Action<bool> done)
            {
                Cards++;
                done(true);
            }

            public void Update(float dt) { }
        }

        [Test]
        public void Server_SendsCardOnlyWhenChanged_TellsNewRequestOnce_KeepsListOnError()
        {
            var src = new Fake();
            FriendPet pet = Mine();
            var s = new SocialService(src) { MyPet = () => pet };
            Run(s, 60f);
            Assert.AreEqual(0, src.Lists + src.Cards, "chưa đăng nhập thì không gọi gì");
            src.Ready = true;
            src.All.Friends.Add(new FriendInfo { Id = "a", Name = "Lan" });
            var asked = new List<string>();
            s.NewRequest += f => asked.Add(f.Id);
            Run(s, 60f);
            Assert.AreEqual(1, src.Cards);
            pet.Decor = 2;
            Run(s, 30f);
            Assert.AreEqual(2, src.Cards);

            src.All = new FriendsReply { Code = "ABCDEFGH", Friends = src.All.Friends, Requests = { new FriendInfo { Id = "b" } } };
            src.Push(new FriendMsg { What = FriendMsg.List });
            src.Push(new FriendMsg { What = FriendMsg.List });
            Assert.AreEqual(new[] { "b" }, asked.ToArray());

            string err = null;
            s.Add("WXYZ2345", e => err = e);
            Assert.AreEqual("Không có ai dùng mã này", err);
            Assert.AreEqual(1, s.Friends.Count, "lỗi thì danh sách cũ còn nguyên");

            s.OpenChat("a");
            s.Say("alo", e => err = e);
            StringAssert.Contains("chờ chút", err);
            Assert.IsTrue(s.LinesLoaded);
        }

        [Test]
        public void NeighbourTalk_MatchesWholeWords()
        {
            var rng = new SeededRandom(1);
            for (int i = 0; i < 30; i++) StringAssert.DoesNotContain("tô hạt", NeighbourTalk.Reply("các bạn khỏe không", FriendBond.New, rng));
            Assert.That(Enumerable.Range(0, 20).Select(_ => NeighbourTalk.Reply("Bé mình ĐÓI rồi!", FriendBond.New, rng)).Any(t => t.Contains("hạt")));
        }
    }
}
