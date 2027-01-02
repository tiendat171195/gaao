using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using NUnit.Framework;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Online;
using PawAI.Pet;

namespace PawAI.Server.Tests
{
    /// <summary>Phần kiểm dữ liệu (GDD G105) qua HTTP + WebSocket thật, bằng đúng code mạng của game.</summary>
    public class CheatNetTests
    {
        private static void Until(Func<bool> done, params Action[] pumps)
        {
            var sw = Stopwatch.StartNew();
            while (!done())
            {
                if (sw.Elapsed.TotalSeconds > 10) Assert.Fail("Quá 10 giây mà chưa xong");
                foreach (Action p in pumps) p();
                Thread.Sleep(3);
            }
        }

        private static Device Connected(LiveServer server, string pet, InMemorySaveService save = null)
        {
            var d = new Device(server.BaseUrl, pet, save);
            d.Online.Start();
            Until(() => d.Online.State == OnlineState.Online && d.Online.Account.CheckedUtc != null, d.Pump);
            return d;
        }

        private static void Edit(Device d, Action<GameSave> edit)
        {
            d.Pets.Save();
            d.Save.TryLoad(PetService.SaveKey, out GameSave g);
            edit(g);
            d.Save.Save(PetService.SaveKey, g);
        }

        private static InMemorySaveService Copy(InMemorySaveService from)
        {
            var to = new InMemorySaveService(new NewtonsoftSerializer());
            from.TryLoad(PetService.SaveKey, out GameSave g);
            from.TryLoad(OnlineService.AccountKey, out AccountData a);
            to.Save(PetService.SaveKey, g);
            to.Save(OnlineService.AccountKey, a);
            return to;
        }

        [Test]
        public void EditedSave_IsFixed_AndThePlayerIsTold()
        {
            using (var server = new LiveServer())
            {
                Device d = Connected(server, "Kem");
                Edit(d, g => { g.Wallet = new WalletData { Coins = 88888 }; g.Gems = new GemData { Gems = 500 }; });
                d.Boot("Kem");
                IReadOnlyList<string> told = null;
                d.Bus.Subscribe<SaveFixed>(e => told = e.Lines);
                d.Online.Start();
                Until(() => told != null, d.Pump);
                CollectionAssert.AreEquivalent(new[] { "Coin: -88688", "Ngọc Mắt Mèo: -500" }, told);
                Assert.AreEqual(200, d.Pets.Wallet.Coins);
                Assert.AreEqual(0, d.Pets.Gems.Gems);
                Assert.AreEqual("Kem", d.Pets.Current.Name);
                long rev = d.Online.Account.SaveRevision;
                d.Online.UploadIfChanged();
                Until(() => d.Online.Account.SaveRevision > rev, d.Pump);
                Assert.AreEqual(200, server.Store.GetLedger(d.Online.PlayerId).Coins);
            }
        }

        [Test]
        public void TwoPhones_RestoredBackup_TakesNewerCopyFromServer()
        {
            using (var server = new LiveServer())
            {
                Device a = Connected(server, "Kem");
                InMemorySaveService backup = Copy(a.Save);   // bản sao lưu của điện thoại
                a.Pets.Current.Name = "Kem lớn";
                long rev = a.Online.Account.SaveRevision;
                a.Online.UploadIfChanged();
                Until(() => a.Online.Account.SaveRevision > rev, a.Pump);

                var b = new Device(server.BaseUrl, "Kem", backup);   // điện thoại mới khôi phục bản cũ
                Assert.AreEqual("Kem", b.Pets.Current.Name);
                bool told = false;
                b.Bus.Subscribe<NewerSaveFound>(_ => told = true);
                b.Online.Start();
                Until(() => b.Online.RestartPending, b.Pump);
                Assert.IsTrue(told);
                StringAssert.Contains("Kem lớn", server.Store.GetSave(b.Online.PlayerId).Data, "bản mới trên máy chủ còn nguyên");
                b.Boot("Kem");
                Assert.AreEqual("Kem lớn", b.Pets.Current.Name, "mở lại: chơi tiếp bản mới");
                b.Online.Start();
                b.Pets.Spend(NeedType.Energy, 5f);
                rev = b.Online.Account.SaveRevision;
                Until(() => b.Online.State == OnlineState.Online, b.Pump);
                b.Online.UploadIfChanged();
                Until(() => b.Online.Account.SaveRevision > rev, b.Pump);

                // máy kia vẫn mở: thành bản rẽ nhánh, không đè được
                a.Pets.Current.Name = "Đè";
                a.Online.UploadIfChanged();
                Until(() => a.Online.RestartPending, a.Pump);
                StringAssert.DoesNotContain("Đè", server.Store.GetSave(a.Online.PlayerId).Data);
            }
        }

        [Test]
        public void LostReply_ThenReconnect_IsNotAFork()
        {
            using (var server = new LiveServer())
            {
                Device d = Connected(server, "Kem");
                long rev = d.Online.Account.SaveRevision;
                d.Save.TryLoad(OnlineService.AccountKey, out AccountData before);
                d.Pets.Spend(NeedType.Energy, 5f);
                d.Online.UploadIfChanged();
                d.Save.TryLoad(OnlineService.AccountKey, out AccountData sent);
                Assert.AreEqual(before.SaveIds.Count + 1, sent.SaveIds.Count, "ghi mã lần gửi trước khi gửi");
                Until(() => d.Online.Account.SaveRevision > rev, d.Pump);
                d.Save.Save(OnlineService.AccountKey, sent);   // máy tắt ngay sau khi gửi, không kịp nghe trả lời
                d.Boot("Kem");
                d.Online.Start();
                Until(() => d.Online.State == OnlineState.Online, d.Pump);
                Assert.IsFalse(d.Online.RestartPending);
                rev = d.Online.Account.SaveRevision;
                d.Pets.Spend(NeedType.Energy, 5f);
                d.Online.UploadIfChanged();
                Until(() => d.Online.Account.SaveRevision > rev, d.Pump);
            }
        }

        [Test]
        public void OldGameBuild_StillSaves_UntilSwitchedOff()
        {
            using (var server = new LiveServer())
            {
                Device d = Connected(server, "Kem");
                ApiResult<SaveReply> r = null;
                d.Api.PutSave(new SavePut { BaseRevision = d.Online.Account.SaveRevision, Data = "{\"Version\":16}" }, x => r = x);
                Until(() => r != null, d.Pump);
                Assert.IsTrue(r.Ok, r.Error);
                Assert.IsFalse(r.Value.Checked);
            }
            using (var server = new LiveServer(o => o.AllowOldBuilds = false))
            {
                Device d = Connected(server, "Kem");
                ApiResult<SaveReply> r = null;
                d.Api.PutSave(new SavePut { BaseRevision = d.Online.Account.SaveRevision, Data = "{\"Version\":16}" }, x => r = x);
                Until(() => r != null, d.Pump);
                Assert.AreEqual(426, r.Status);
            }
        }

        private static ServerNetworkManager Net(Device d)
        {
            var net = new ServerNetworkManager(d.Api.PvpUrl, () => d.Online.Account.Token, new SystemTimeProvider(), GameConfig.CreateDefault(), null, null, "test");
            bool? ok = null;
            net.Connect(null, x => ok = x);
            Until(() => ok.HasValue, d.Pump, net.Update);
            Assert.IsTrue(ok.Value);
            return net;
        }

        [Test]
        public void FriendChallenge_OnlyAcceptsThePetTheServerHasChecked()   // G103 chạy chung với G105
        {
            using (var server = new LiveServer())
            {
                Device a = Connected(server, "Kem"), b = Connected(server, "Bơ");
                Assert.AreEqual(AddFriendResult.Ok, server.Store.AddFriend(a.Online.PlayerId, server.Store.FriendCode(b.Online.PlayerId), DateTime.UtcNow, out _, out _));
                Assert.IsTrue(server.Store.AcceptFriend(b.Online.PlayerId, a.Online.PlayerId, DateTime.UtcNow, out _));
                ServerNetworkManager na = Net(a), nb = Net(b);
                Action[] all = { a.Pump, b.Pump, na.Update, nb.Update };
                MatchTicket T(Device d, EvolutionStage s, float hp) => new MatchTicket { PetName = d.Pets.Current.Name, DnaCode = d.Pets.DnaCode, Stage = s, Stats = new FighterStats(hp, 14f, 10f, 10f, 5f), LearnedMask = 3 };
                string endA = null, endB = null;
                DuelAskMsg ask = null;
                na.ChallengeEnded += (_, why) => endA = why;
                nb.ChallengeEnded += (_, why) => endB = why;
                nb.Challenged += m => ask = m;

                na.Challenge(b.Online.PlayerId, T(a, EvolutionStage.Adult, 320f));
                Until(() => endA != null, all);
                Assert.AreEqual(DuelAskMsg.Unchecked, endA, "khai giai đoạn cao hơn bé thật: không mời được");
                Assert.IsNull(ask, "bạn không bị làm phiền");

                endA = null;
                na.Challenge(b.Online.PlayerId, T(a, EvolutionStage.Baby, 130f));
                Until(() => ask != null, all);
                nb.Answer(a.Online.PlayerId, T(b, EvolutionStage.Adult, 320f));
                Until(() => endA != null && endB != null, all);
                Assert.AreEqual(DuelAskMsg.No, endA);
                Assert.AreEqual(DuelAskMsg.Unchecked, endB);

                ask = null;
                MatchInfo ma = null, mb = null;
                na.MatchFound += m => ma = m;
                nb.MatchFound += m => mb = m;
                na.Challenge(b.Online.PlayerId, T(a, EvolutionStage.Baby, 130f));
                Until(() => ask != null, all);
                nb.Answer(a.Online.PlayerId, T(b, EvolutionStage.Baby, 130f));
                Until(() => ma != null && mb != null, all);
                Assert.IsTrue(ma.Friendly);
                for (int side = 0; side < 2; side++) Assert.Less(ma.Feed.StatsOf(side).Hp, 110f, "chỉ số kẹp về bé máy chủ đã kiểm");
                Assert.AreEqual(ma.Feed.StatsOf(0).Hp, mb.Feed.StatsOf(0).Hp);
            }
        }

        [Test]
        public void WhenSent_WaitsForTheUpload_ThenRuns()
        {
            using (var server = new LiveServer())
            {
                Device d = Connected(server, "Kem");
                int ran = 0;
                long rev = d.Online.Account.SaveRevision;
                d.Pets.Current.Name = "Kem lớn";
                d.Online.WhenSent(() =>
                {
                    ran++;
                    StringAssert.Contains("Kem lớn", server.Store.GetSave(d.Online.PlayerId).Data, "máy chủ đã có bé lúc này");
                });
                Assert.AreEqual(0, ran, "có bé mới thì chờ gửi xong");
                Until(() => ran > 0, d.Pump);
                Assert.Greater(d.Online.Account.SaveRevision, rev);

                d.Pets.Current.Name = "Kem 2";
                d.Online.UploadIfChanged();   // đang gửi bản trước đó
                d.Pets.Current.Name = "Kem 3";
                d.Online.WhenSent(() =>
                {
                    ran++;
                    StringAssert.Contains("Kem 3", server.Store.GetSave(d.Online.PlayerId).Data, "gửi thêm lần nữa vì bé đã đổi");
                });
                Until(() => ran > 1, d.Pump);
                for (int i = 0; i < 20; i++) d.Pump();
                Assert.AreEqual(2, ran, "mỗi việc chạy đúng 1 lần");

                d.Pets.Current.Name = "Kem 4";
                d.Online.WhenSent(() => ran++, 0f);
                d.Pump();
                Assert.AreEqual(3, ran, "chờ quá lâu thì cứ làm");
            }
        }

        [Test]
        public void Pvp_OnlyAcceptsThePetTheServerHasChecked()
        {
            using (var server = new LiveServer(o =>
            {
                o.BotDelaySeconds = 0.0;
                // mặc định 1,5 tới 6 giây mới có 1 người chơi ảo, và chừng 4 người mới có 1 người vừa Elo + lực chiến: 10 giây có lúc không đủ
                o.Ghosts = new LocalNetworkConfig { GhostEverySecondsMin = 0.05, GhostEverySecondsMax = 0.2 };
            }))
            {
                Device d = Connected(server, "Kem");   // bé mới sinh: Baby
                var net = new ServerNetworkManager(d.Api.PvpUrl, () => d.Online.Account.Token, new SystemTimeProvider(), GameConfig.CreateDefault(), null, null, "test");
                MatchInfo match = null;
                net.MatchFound += m => match = m;
                bool? ok = null;
                net.Connect(null, x => ok = x);
                Until(() => ok.HasValue, d.Pump, net.Update);
                Assert.IsTrue(ok.Value);
                MatchTicket T(EvolutionStage s, float hp, float atk) => new MatchTicket { PetName = "Kem", DnaCode = d.Pets.DnaCode, Stage = s, Stats = new FighterStats(hp, atk, 10f, 10f, 5f), LearnedMask = 3 };

                net.FindMatch(T(EvolutionStage.Adult, 320f, 32f));
                Until(() => net.State == NetworkState.Online, d.Pump, net.Update);
                StringAssert.Contains("Máy chủ chưa nhận dữ liệu mới của bé", net.LastError);

                net.FindMatch(T(EvolutionStage.Baby, 130f, 14f));   // đúng giai đoạn nhưng chỉ số như bé đã tập đầy
                Until(() => match != null, d.Pump, net.Update);
                Assert.Less(match.Feed.StatsOf(match.Feed.ServerSide).Hp, 110f, "chỉ số kẹp về bé máy chủ đã kiểm");
            }
        }
    }
}
