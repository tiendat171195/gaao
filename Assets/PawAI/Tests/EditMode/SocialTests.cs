using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Online;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Bạn bè phía máy khách (G103): hàng xóm lúc không mạng, chưa đọc, điểm thân, đối thủ dựng từ thẻ bé của bạn.</summary>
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

        private SocialService Local() => new SocialService(new LocalFriends(_save, _time, new SeededRandom(3), _cfg, Mine)) { MyPet = Mine };

        private static void Run(SocialService s, float seconds)
        {
            for (float t = 0f; t < seconds; t += 0.1f) s.Update(0.1f);
        }

        [Test]
        public void Neighbours_AskAcceptChatVisit_AndSurviveRestart()
        {
            SocialService s = Local();
            Run(s, 0.2f);
            Assert.AreEqual(3, s.Requests.Count);
            Assert.AreEqual(3, s.Waiting);
            string id = s.Requests[0].Id;
            Assert.IsTrue(s.Requests.All(f => f.IsNear()), "hồ sơ ghi rõ là hàng xóm");
            s.Accept(id);
            s.Remove(s.Requests[0].Id, false);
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
            Run(s, 1f);
            Assert.AreEqual(2, s.Lines.Count, "còn đang gõ");
            Run(s, 9f);
            Assert.AreEqual(3, s.Lines.Count, "hàng xóm trả lời");
            Assert.IsFalse(s.Lines[2].Mine);
            Assert.AreEqual(0, s.Waiting, "đang mở khung chat thì coi như đã đọc");

            FriendInfo told = null;
            s.NewLine += (f, l) => told = f;
            s.Say("chào");
            s.CloseChat();
            Run(s, 10f);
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
            Assert.That(again.Requests.Count, Is.InRange(1, 2), "hôm sau thêm 1, 2 nhà sang làm quen");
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
            Assert.IsTrue(o.Near);
            Assert.AreEqual((double)EvolutionStage.Teen, (double)o.Stage, 1.0, "sàn sàn tuổi bé mình");
            Assert.AreEqual(SocialService.PowerOf(f.Pet.Ticket.Stats.ToStats(), _cfg.Stats), o.Power, 1f);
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

            public readonly List<string> Gate = new List<string>();
            public bool Old;
            private void Did(string what, Action<FriendsReply, string> done)
            {
                Gate.Add(what);
                if (Old) done(null, "Máy chủ cần cập nhật bản mới để dùng phần này");
                else done(All, null);
            }

            public void SetGate(bool open, Action<FriendsReply, string> done)
            {
                if (!Old) All.GateOpen = open;
                Did(open ? "mở" : "đóng", done);
            }

            public void Knock(string id, Action<FriendsReply, string> done) => Did("xin " + id, done);
            public void CancelKnock(string id, Action<FriendsReply, string> done) => Did("rút " + id, done);
            public void AnswerKnock(string id, bool yes, Action<FriendsReply, string> done) => Did((yes ? "cho " : "thôi ") + id, done);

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
            var scene = new TalkScene { Pet = "Mun", MyPet = "Bơ", Stage = EvolutionStage.Teen, Hour = 15.0 };
            for (int i = 0; i < 30; i++) StringAssert.DoesNotContain("tô hạt", NeighbourTalk.Reply("các bạn khỏe không", scene, rng));
            Assert.That(Enumerable.Range(0, 20).Select(_ => NeighbourTalk.Reply("Bé mình ĐÓI rồi!", scene, rng)).Any(t => t.Contains("hạt")));
        }

        // ------------------------------------------------------------------ G114: hàng xóm sống như người chơi

        private LocalFriends Near(ulong seed = 3) => new LocalFriends(_save, _time, new SeededRandom(seed), _cfg, Mine);

        private static FriendsReply List(IFriendSource s)
        {
            FriendsReply r = null;
            s.List((x, _) => r = x);
            return r;
        }

        private static List<FriendLine> Chat(IFriendSource s, string id)
        {
            List<FriendLine> l = null;
            s.Chat(id, (c, _) => l = c?.Lines);
            return l;
        }

        private static void Tick(LocalFriends s, double seconds)
        {
            for (double t = 0; t < seconds; t += 0.5) s.Update(0.5f);
        }

        /// <summary>Chơi 1 lúc, đồng hồ chạy theo.</summary>
        private void Play(LocalFriends s, double minutes)
        {
            for (double t = 0; t < minutes * 60.0; t += 2.0)
            {
                _time.Advance(TimeSpan.FromSeconds(2));
                s.Update(2f);
            }
        }

        /// <summary>Kết bạn với `count` người đang chơi (đang làm `doing`).</summary>
        private List<string> Befriend(LocalFriends s, int count, TownDoing? doing)
        {
            var ids = new List<string>();
            foreach (int who in Town.Playing(_time.UtcNow, doing))
            {
                if (ids.Count == count) break;
                s.Invite(who);
                Tick(s, 60);
                if (s.Knows(who)) ids.Add("home-" + who);
            }
            Assert.AreEqual(count, ids.Count);
            return ids;
        }

        private string Friend(LocalFriends s, Func<int, bool> who)
        {
            int id = Enumerable.Range(0, Town.Size).Select(i => Town.IdAt(i, _time.UtcNow)).First(who);
            s.Invite(id);
            for (int i = 0; i < 40 && !s.Knows(id); i++)
            {
                Tick(s, 300);
                s.Invite(id);
            }
            Assert.IsTrue(s.Knows(id));
            Tick(s, 60);
            return "home-" + id;
        }

        [Test]
        public void Reply_TakesSecondsWhenPlaying_WaitsForMorningWhenAsleep_EvenAcrossRestart()
        {
            _time.UtcNow = new DateTime(2027, 1, 2, 14, 0, 0, DateTimeKind.Utc);   // 21 giờ ở Việt Nam
            LocalFriends s = Near();
            DateTime late = new DateTime(2027, 1, 2, 18, 30, 0, DateTimeKind.Utc);   // 1 giờ 30 khuya
            string id = Friend(s, w => Town.At(w, _time.UtcNow).Online && Town.LifeOf(w).Rhythm == TownRhythm.Office && !Town.At(w, late).Online);
            int had = Chat(s, id).Count;
            s.Say(id, "chào bạn", (_, __) => { });
            Tick(s, 9);
            Assert.AreEqual(had + 2, Chat(s, id).Count, "đang chơi thì trả lời sau vài giây");

            _time.UtcNow = late;
            had = Chat(s, id).Count;
            s.Say(id, "ngủ chưa", (_, __) => { });
            Tick(s, 1200);
            Assert.AreEqual(had + 1, Chat(s, id).Count, "đang ngủ thì chưa thấy tin");
            _time.Advance(TimeSpan.FromHours(7));
            s = Near(8);   // tắt game, sáng mở lại
            Tick(s, 2);
            List<FriendLine> lines = Chat(s, id);
            FriendLine answer = lines.First(l => !l.Mine && l.Id > lines.Last(m => m.Mine).Id);
            double hour = Town.HourOf(DateTimeOffset.FromUnixTimeMilliseconds(answer.Ms).UtcDateTime);
            Assert.That(hour, Is.InRange(5.9, 7.2), "tin trả lời mang giờ họ thức dậy");
        }

        [Test]
        public void Neighbours_StartTalking_ButNeverPester()
        {
            _time.UtcNow = new DateTime(2027, 1, 2, 12, 0, 0, DateTimeKind.Utc);
            LocalFriends s = Near();
            Befriend(s, 12, null);
            var told = new List<DateTime>();
            s.News += m => { if (m.What == FriendMsg.Chat) told.Add(_time.UtcNow); };
            Play(s, 240);
            Assert.That(told.Count, Is.InRange(1, LocalFriends.TalksPerDay), "4 giờ liền cũng chỉ vài tin");
            for (int i = 1; i < told.Count; i++) Assert.That((told[i] - told[i - 1]).TotalMinutes, Is.GreaterThanOrEqualTo(LocalFriends.TalkGapMinutes));
        }

        [Test]
        public void ComingBackLater_FindsAtMostTwoMessages_FromWhenTheyPlayed()
        {
            _time.UtcNow = new DateTime(2027, 1, 2, 12, 0, 0, DateTimeKind.Utc);
            LocalFriends s = Near();
            List(s);
            Befriend(s, 12, null);
            int most = 0;
            for (int d = 0; d < 6; d++)
            {
                DateTime left = _time.UtcNow;
                int before = List(s).Friends.Sum(f => f.Unread);
                _time.Advance(TimeSpan.FromHours(11));
                s = Near((ulong)d + 20);
                FriendsReply r = List(s);
                int come = r.Friends.Sum(f => f.Unread) - before;
                most = Math.Max(most, come);
                Assert.That(come, Is.InRange(0, 2));
                foreach (FriendInfo f in r.Friends.Where(f => f.Unread > 0 && f.Last != null && f.Last.Ms > new DateTimeOffset(left).ToUnixTimeMilliseconds()))
                    Assert.LessOrEqual(f.Last.Ms, new DateTimeOffset(_time.UtcNow).ToUnixTimeMilliseconds());
            }
            Assert.Greater(most, 0);
        }

        [Test]
        public void Neighbours_Grow_AndNeverFloodTheList()
        {
            LocalFriends s = Near();
            for (int d = 0; d < 40; d++)
            {
                FriendsReply r = List(s);
                Assert.That(r.Requests.Count, Is.LessThanOrEqualTo(LocalFriends.MaxAsking));
                foreach (FriendInfo q in r.Requests.ToArray()) s.Accept(q.Id, (_, __) => { });
                _time.Advance(TimeSpan.FromDays(1));
            }
            FriendsReply all = List(s);
            Assert.AreEqual(LocalFriends.MaxNeighbours, all.Friends.Count + all.Requests.Count);
            Assert.Greater(all.Friends.Count(f => f.Pet.Ticket.Stage >= (int)EvolutionStage.Adult), 8, "bé của họ cũng lớn dần");
            Assert.AreEqual(all.Friends.Count, all.Friends.Select(f => f.Pet.Ticket.DnaCode).Distinct().Count());
        }

        [Test]
        public void OldSave_KeepsFriends_WithoutABurstOfNews()
        {
            _time.UtcNow = new DateTime(2027, 1, 2, 13, 30, 0, DateTimeKind.Utc);
            var old = new LocalFriendsData { LastDay = "2026-12-31", NextLine = 9 };
            foreach (int who in Town.Playing(_time.UtcNow).Take(6)) old.Rows.Add(new LocalFriendRow { Id = "home-" + who, Identity = who, State = 1, Bond = 30 });
            old.Rows.Add(new LocalFriendRow { Id = "home-7", Identity = 7, State = 1, Bond = 30 });
            _save.Save(LocalFriends.SaveKey, old);
            LocalFriends s = Near();
            FriendsReply r = List(s);
            Assert.AreEqual(7, r.Friends.Count);
            Assert.AreEqual(BotPlayers.Create(7, 1000, 300f, EvolutionStage.Teen, _cfg).Name, r.Friends.Last().Name);
            Play(s, 25);
            Assert.That(List(s).Friends.Sum(f => f.Unread), Is.LessThanOrEqualTo(3));
        }

        [Test]
        public void Around_ShowsPeoplePlayingNow_AndInviteGetsAnAnswer()
        {
            _time.UtcNow = new DateTime(2027, 1, 2, 13, 30, 0, DateTimeKind.Utc);
            LocalFriends s = Near();
            IReadOnlyList<FriendInfo> around = s.Around(3);
            Assert.AreEqual(3, around.Count);
            Assert.IsTrue(around.All(f => f.Online && f.IsNear() && f.Doing > 0));
            CollectionAssert.AreEqual(around.Select(f => f.Id), s.Around(3).Select(f => f.Id), "không nhảy lung tung mỗi lần vẽ");
            int who = int.Parse(around[0].Id.Substring(5));
            StringAssert.Contains("Đã gửi lời mời", s.Invite(who));
            Assert.AreEqual(1, List(s).Sent.Count);
            StringAssert.Contains("chưa trả lời", s.Invite(who));
            Tick(s, 60);
            Assert.AreEqual(0, List(s).Sent.Count, "đang chơi thì trả lời trong 1 phút");
        }

        [Test]
        public void Duel_IsAnswered_ResultIsTalkedAbout_BondPerDayIsCapped()
        {
            _time.UtcNow = new DateTime(2027, 1, 2, 13, 30, 0, DateTimeKind.Utc);
            LocalFriends s = Near();
            List<string> ids = Befriend(s, 5, TownDoing.Arena);
            int yes = Enumerable.Range(0, 60).Count(_ => s.AskDuel(ids[0]).Yes);
            Assert.That(yes, Is.InRange(50, 60));
            int had = Chat(s, ids[0]).Count;
            s.Dueled(ids[0], 1.0);
            Tick(s, 20);
            List<FriendLine> lines = Chat(s, ids[0]);
            Assert.AreEqual(had + 2, lines.Count);
            Assert.AreEqual((int)FriendLineKind.Duel, lines[lines.Count - 2].Kind);

            int total = 0;
            foreach (string id in ids) s.Visited(id, new VisitReport { Chase = 20 }, (r, _) => total += r.Gained);
            Assert.AreEqual(LocalFriends.BondPerDay, total, "nhiều hàng xóm cũng không cày vui được");
        }

        // ------------------------------------------------------------------ có máy chủ: bạn thật trước, hàng xóm sau

        [Test]
        public void Mixed_PeopleFirst_ThenNeighbours_EachToTheRightPlace()
        {
            var people = new Fake { Ready = true };
            people.All.Friends.Add(new FriendInfo { Id = "a", Name = "Lan" });
            var near = Near();
            var s = new SocialService(new MixedFriends(people, near)) { MyPet = Mine };
            Run(s, 0.3f);
            Assert.IsTrue(s.Live);
            Assert.AreSame(near, s.Near);
            Assert.AreEqual("ABCDEFGH", s.Code);
            Assert.AreEqual("a", s.Friends[0].Id);
            Assert.AreEqual(3, s.Requests.Count);
            s.Accept(s.Requests[0].Id);
            Assert.AreEqual(2, s.Friends.Count);
            Assert.IsFalse(s.Friends[0].IsNear());
            Assert.IsTrue(s.Friends[1].IsNear());

            s.OpenChat("a");
            string err = null;
            s.Say("alo", e => err = e);
            StringAssert.Contains("chờ chút", err, "nhắn bạn thật đi qua máy chủ");
            s.OpenChat(s.Friends[1].Id);
            Assert.IsTrue(s.Say("alo"));
            Assert.AreEqual(2, s.Lines.Count);
            Run(s, 4f);
            Assert.AreEqual(1, people.Cards, "thẻ bé vẫn gửi lên máy chủ");
        }

        [Test]
        public void Mixed_NoNetwork_StillHasNeighbours_ThenRealFriendsComeIn()
        {
            var people = new Fake();
            people.All.Friends.Add(new FriendInfo { Id = "a", Name = "Lan" });
            people.All.Requests.Add(new FriendInfo { Id = "q", Name = "Huy" });
            var s = new SocialService(new MixedFriends(people, Near())) { MyPet = Mine };
            var asked = new List<string>();
            s.NewRequest += f => asked.Add(f.Id);
            Run(s, 0.3f);
            Assert.AreEqual(3, s.Requests.Count);
            Assert.AreEqual(0, s.Friends.Count);
            StringAssert.Contains("máy chủ", s.Error);
            string err = null;
            s.Add("WXYZ2345", e => err = e);
            StringAssert.Contains("máy chủ", err);
            people.Ready = true;
            Run(s, 0.3f);
            Assert.AreEqual(1, s.Friends.Count, "nối được thì tải bạn thật ngay, không chờ 90 giây");
            Assert.AreEqual("q", s.Requests[0].Id, "người thật đứng trước hàng xóm");
            Assert.AreEqual(0, asked.Count, "lời mời có từ trước không báo lại mỗi lần mở game");
            people.All = new FriendsReply { Code = "ABCDEFGH", Friends = people.All.Friends, Requests = { new FriendInfo { Id = "q" }, new FriendInfo { Id = "r" } } };
            people.Push(new FriendMsg { What = FriendMsg.List });
            Assert.AreEqual(new[] { "r" }, asked.ToArray());
            Assert.IsNull(s.Error);
            people.Ready = false;
            s.Refresh();
            Assert.AreEqual("a", s.Friends[0].Id, "rớt mạng thì bạn thật vẫn còn trong danh sách");
        }

        [Test]
        public void Mixed_ManyRealFriends_NoMoreNeighboursKnock()
        {
            var people = new Fake { Ready = true };
            for (int i = 0; i < MixedFriends.EnoughPeople; i++) people.All.Friends.Add(new FriendInfo { Id = "p" + i, Name = "N" + i });
            var s = new SocialService(new MixedFriends(people, Near())) { MyPet = Mine };
            Run(s, 0.3f);
            Assert.AreEqual(0, s.Requests.Count);
            Assert.AreEqual(MixedFriends.EnoughPeople, s.Friends.Count);
        }

        // ------------------------------------------------------------------ G116: cổng vườn

        [Test]
        public void Gate_ClosedOffline_IsRemembered_AndSentOnceConnected()
        {
            var people = new Fake();
            people.All.GateOpen = true;
            var s = new SocialService(new MixedFriends(people, Near())) { MyPet = Mine };
            Run(s, 0.3f);
            Assert.IsTrue(s.GateOpen, "mặc định mở như trước nay");
            s.SetGate(false);
            Assert.IsFalse(s.GateOpen);
            Assert.AreEqual(0, people.Gate.Count, "chưa có mạng");

            s = new SocialService(new MixedFriends(people, Near(5))) { MyPet = Mine };   // tắt game mở lại
            Run(s, 0.3f);
            Assert.IsFalse(s.GateOpen);
            people.Ready = true;
            Run(s, 0.5f);
            Assert.AreEqual(new[] { "đóng" }, people.Gate.ToArray());
            Assert.IsFalse(s.GateOpen);
            Assert.IsFalse(s.GateNeedsNewServer);

            people.All.GateOpen = true;   // mở từ máy khác
            s.Refresh();
            Assert.IsTrue(s.GateOpen);
        }

        [Test]
        public void Gate_OldServer_KeepsFriends_AndSaysSo()
        {
            var people = new Fake { Ready = true, Old = true };
            people.All.Friends.Add(new FriendInfo { Id = "a", Name = "Lan" });
            var s = new SocialService(new MixedFriends(people, Near())) { MyPet = Mine };
            Run(s, 0.3f);
            s.SetGate(false);
            Run(s, 0.3f);
            s.Refresh();
            Assert.IsFalse(s.GateOpen, "với hàng xóm vẫn đóng được");
            Assert.IsTrue(s.GateNeedsNewServer);
            Assert.AreEqual("a", s.Friends[0].Id);
            Assert.IsTrue(s.CanWalkIn(s.Friends[0]), "máy chủ bản cũ không nói cổng nhà bạn: cứ qua như trước");
        }

        [Test]
        public void Knock_CountsDownOnItsOwn_AndTellsEachAnswerOnce()
        {
            var src = new Fake { Ready = true };
            FriendInfo F(int ask, int left) => new FriendInfo { Id = "a", Name = "Lan", GateOpen = false, Ask = ask, AskLeft = left };
            FriendsReply R(FriendInfo f, params VisitAsk[] v) => new FriendsReply { Code = "ABCDEFGH", GateOpen = false, Friends = { f }, Visits = v.ToList() };
            src.All = R(F((int)VisitAskState.Waiting, 900));
            var s = new SocialService(src) { MyPet = Mine };
            var told = new List<string>();
            s.Knocked += v => told.Add("xin " + v.Id);
            s.KnockAnswered += (f, a) => told.Add(f.Id + " " + a);
            Run(s, 10f);
            Assert.AreEqual(VisitAskState.Waiting, s.AskOf(s.Friends[0]));
            Assert.That(s.LeftOf(s.Friends[0]), Is.InRange(889, 892));
            Assert.IsFalse(s.CanWalkIn(s.Friends[0]));

            src.All = R(F((int)VisitAskState.Yes, 30), new VisitAsk { Id = "b", Name = "Hà", LeftSeconds = 20 });
            src.Push(new FriendMsg { What = FriendMsg.List });
            src.Push(new FriendMsg { What = FriendMsg.List });
            Assert.AreEqual(new[] { "xin b", "a Yes" }, told.ToArray());
            Assert.IsTrue(s.CanWalkIn(s.Friends[0]));
            Assert.AreEqual(1, s.Visits.Count);

            Run(s, 21f);
            Assert.AreEqual(0, s.Visits.Count, "hết 15 phút thì tự rời hộp thư");
            Assert.IsTrue(s.CanWalkIn(s.Friends[0]));
            Run(s, 10f);
            Assert.IsFalse(s.CanWalkIn(s.Friends[0]), "được cho qua mà để quá giờ: lời mời hết hiệu lực");
            Assert.AreEqual("a None", told.Last());
        }

        [Test]
        public void NeighbourGate_AnswersMyKnock_ExpiresAfter15MinutesFromAsking()
        {
            _time.UtcNow = new DateTime(2027, 1, 2, 13, 0, 0, DateTimeKind.Utc);
            LocalFriends s = Near();
            string id = Friend(s, w => !Town.GateOpen(w, _time.UtcNow) && Town.At(w, _time.UtcNow).Online);
            FriendInfo F() => List(s).Friends.First(f => f.Id == id);
            while (Town.GateOpen(int.Parse(id.Substring(5)), _time.UtcNow) || !Town.At(int.Parse(id.Substring(5)), _time.UtcNow).Online) _time.Advance(TimeSpan.FromMinutes(1));
            Assert.AreEqual(false, F().GateOpen);
            DateTime asked = _time.UtcNow;
            s.Knock(id, (_, __) => { });
            Assert.AreEqual((int)VisitAskState.Waiting, F().Ask);
            Assert.AreEqual(900, F().AskLeft);
            Play(s, 1);
            Assert.AreNotEqual((int)VisitAskState.Waiting, F().Ask, "đang chơi thì trả lời trong vòng 1 phút");
            if (F().Ask == (int)VisitAskState.Yes)
            {
                _time.UtcNow = asked.AddMinutes(14.9);
                Assert.IsTrue(F().CanWalkIn());
                _time.UtcNow = asked.AddMinutes(15.1);
                Assert.IsTrue(Town.GateOpen(int.Parse(id.Substring(5)), _time.UtcNow) || !F().CanWalkIn(), "15 phút tính từ lúc gửi lời xin");
            }
        }

        [Test]
        public void MyGate_ClosedStopsNeighbours_TheyAskAFewTimes_OpenLetsThemDropBy()
        {
            _time.UtcNow = new DateTime(2027, 1, 2, 12, 0, 0, DateTimeKind.Utc);
            LocalFriends s = Near();
            Befriend(s, 10, null);
            s.SetGate(false, (_, __) => { });
            int came = 0, knocks = 0;
            string last = null;
            for (double t = 0; t < 180 * 60; t += 2)
            {
                _time.Advance(TimeSpan.FromSeconds(2));
                s.Update(2f);
                if (s.NextVisitor(null, 2f) >= 0) came++;
                List<VisitAsk> v = List(s).Visits;
                Assert.LessOrEqual(v.Count, 1);
                if (v.Count == 1 && last != v[0].Id) knocks++;
                last = v.Count == 1 ? v[0].Id : null;
            }
            Assert.AreEqual(0, came, "cổng đóng: không ai tự vào");
            Assert.That(knocks, Is.InRange(1, LocalFriends.KnocksPerDay));

            _time.Advance(TimeSpan.FromHours(24));
            while (Town.Playing(_time.UtcNow, null).Count() < 50) _time.Advance(TimeSpan.FromMinutes(20));
            Assert.IsTrue(s.DevKnock());
            VisitAsk ask = List(s).Visits.Single();
            s.AnswerKnock(ask.Id, true, (_, __) => { });
            Assert.AreEqual(0, List(s).Visits.Count);
            Assert.AreEqual(-1, s.NextVisitor(null, 1f), "vừa gật, họ còn đang đi");
            _time.Advance(TimeSpan.FromSeconds(8));
            Assert.AreEqual("home-" + s.NextVisitor(null, 1f), ask.Id, "được cho qua thì tới dù cổng đóng");
            Assert.AreEqual(-1, s.NextVisitor(null, 1f));

            Assert.IsTrue(s.DevKnock());
            ask = List(s).Visits.Single();
            s.AnswerKnock(ask.Id, true, (_, __) => { });
            _time.Advance(TimeSpan.FromMinutes(15.1));
            Assert.AreEqual(-1, s.NextVisitor(null, 1f), "vườn không có ai đón trong 15 phút: lời mời hết hiệu lực");

            s.SetGate(true, (_, __) => { });
            came = 0;
            for (double t = 0; t < 120 * 60; t += 2)
            {
                _time.Advance(TimeSpan.FromSeconds(2));
                s.Update(2f);
                if (s.NextVisitor(null, 2f) >= 0) came++;
            }
            Assert.That(came, Is.InRange(1, LocalFriends.VisitsPerDay * 2));
        }

        [Test]
        public void Knock_ServerCountdown_KeepsRunning_WhenANeighbourThingHappens()
        {
            var people = new Fake { Ready = true };
            people.All.GateOpen = false;
            people.All.Friends.Add(new FriendInfo { Id = "a", Name = "Lan", GateOpen = false, Ask = (int)VisitAskState.Yes, AskLeft = 60 });
            people.All.Visits = new List<VisitAsk> { new VisitAsk { Id = "b", Name = "Hà", LeftSeconds = 50 } };
            var s = new SocialService(new MixedFriends(people, Near())) { MyPet = Mine };
            Run(s, 30f);
            string near = s.Requests.First(f => f.IsNear()).Id;
            s.Accept(near);   // chuyện của hàng xóm: danh sách ghép lại, không hỏi máy chủ
            Assert.That(s.LeftOf(s.Friends.First(f => f.Id == "a")), Is.InRange(28, 32));
            Assert.That(s.LeftOf(s.Visits[0]), Is.InRange(18, 22));
            Run(s, 22f);
            s.Remove(near, false);
            Assert.AreEqual(0, s.Visits.Count);
            Run(s, 10f);
            Assert.IsFalse(s.CanWalkIn(s.Friends.First(f => f.Id == "a")));
        }
    }
}
