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

        [Test]
        public void Pvp_OnlyAcceptsThePetTheServerHasChecked()
        {
            using (var server = new LiveServer(o => o.BotDelaySeconds = 0.1))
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
