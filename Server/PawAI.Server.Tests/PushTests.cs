using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;
using Newtonsoft.Json.Linq;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Online;

namespace PawAI.Server.Tests
{
    /// <summary>Thông báo đẩy khi có người xin qua chơi (GDD G117): Google + Apple giả trong RAM, máy chủ thật.</summary>
    public partial class ServerTests
    {
        private const string Apns1 = "aaaabbbbccccddddeeeeffff0000111122223333444455556666777788889999", Token1 = "cXyZ0123456789_-AbCdEf:APA91bH-x_y0123456789";

        private sealed class NoonClock : ITimeProvider
        {
            /// <summary>Giữa trưa (UTC) của ngày thật, để test chạy lúc nào cũng không rơi vào giờ yên tĩnh.</summary>
            public TimeSpan Add = DateTime.UtcNow.Date.AddHours(12) - DateTime.UtcNow;
            public DateTime UtcNow => DateTime.UtcNow + Add;
        }

        private sealed class FakePush : HttpMessageHandler
        {
            public readonly List<(string url, JObject body, Dictionary<string, string> head)> Sent = new List<(string, JObject, Dictionary<string, string>)>();
            public Func<string, (int, string)> Answer = _ => (200, "{}");
            public RSA Google;
            public ECDsa Apple;
            public string GoogleScope;
            public Version Http;

            public int Count { get { lock (Sent) return Sent.Count; } }

            protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage req, CancellationToken ct)
            {
                string url = req.RequestUri.ToString(), text = await req.Content.ReadAsStringAsync(ct);
                if (url == "https://oauth2.googleapis.com/token")
                {
                    string jwt = Uri.UnescapeDataString(text).Split("assertion=")[1];
                    GoogleScope = (string)JObject.Parse(Encoding.UTF8.GetString(From64(jwt.Split('.')[1])))["scope"];
                    return new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("{\"access_token\":\"ve-push\",\"expires_in\":3599}") };
                }
                var head = req.Headers.ToDictionary(h => h.Key.ToLowerInvariant(), h => string.Join(",", h.Value));
                if (url.Contains("push.apple.com"))
                {
                    Http = req.Version;
                    string[] p = head["authorization"].Substring(7).Split('.');
                    Assert.IsTrue(Apple.VerifyData(Encoding.ASCII.GetBytes(p[0] + "." + p[1]), From64(p[2]), HashAlgorithmName.SHA256), "JWT ký đúng khóa .p8");
                    Assert.AreEqual("KEY1234567", (string)JObject.Parse(Encoding.UTF8.GetString(From64(p[0])))["kid"]);
                    Assert.AreEqual("TEAM123456", (string)JObject.Parse(Encoding.UTF8.GetString(From64(p[1])))["iss"]);
                }
                else Assert.AreEqual("Bearer ve-push", head["authorization"]);
                lock (Sent) Sent.Add((url, JObject.Parse(text), head));
                (int status, string body) = Answer(url);
                return new HttpResponseMessage((HttpStatusCode)status) { Content = new StringContent(body) };
            }
        }

        private static byte[] From64(string s)
        {
            s = s.Replace('-', '+').Replace('_', '/');
            return Convert.FromBase64String(s.PadRight(s.Length + (4 - s.Length % 4) % 4, '='));
        }

        private static string TempFile(string text)
        {
            string f = Path.GetTempFileName();
            File.WriteAllText(f, text);
            return f;
        }

        private static LiveServer PushServer(FakePush f, NoonClock clock, double hold = 0.15, string package = "com.tiedee.pawai", string project = "pawai-thu")
        {
            f.Google = RSA.Create(2048);
            f.Apple = ECDsa.Create(ECCurve.NamedCurves.nistP256);
            string key = TempFile(new JObject { ["client_email"] = "day@thu.iam.gserviceaccount.com", ["private_key_id"] = "k", ["private_key"] = f.Google.ExportPkcs8PrivateKeyPem(), ["project_id"] = project }.ToString());
            string app = TempFile(new JObject
            {
                ["project_info"] = new JObject { ["project_id"] = "pawai-thu", ["project_number"] = "123456" },
                ["client"] = new JArray(new JObject
                {
                    ["client_info"] = new JObject { ["mobilesdk_app_id"] = "1:123456:android:abc", ["android_client_info"] = new JObject { ["package_name"] = package } },
                    ["api_key"] = new JArray(new JObject { ["current_key"] = "cong-khai" }),
                }),
            }.ToString());
            string p8 = TempFile(f.Apple.ExportPkcs8PrivateKeyPem());
            return new LiveServer(o =>
            {
                o.FcmKeyFile = key;
                o.FcmAppFile = app;
                o.ApnsKeyFile = p8;
                o.ApnsKeyId = "KEY1234567";
                o.ApnsTeamId = "TEAM123456";
                o.PushHttp = f;
                o.PushHoldSeconds = hold;
                o.PushRetrySeconds = new[] { 0.05, 0.05 };
                o.Clock = clock;
            });
        }

        private static ApiResult<PushInfo> Register(Player p, string kind, string token, int offset = 0) =>
            Ask<PushInfo>(p, d => p.Api.PutPush(new PushTarget { Kind = kind, Token = token, OffsetMinutes = offset }, d));

        private static void WaitSent(FakePush f, int n) => PumpUntil(() => f.Count >= n, 5);

        /// <summary>Đợi đủ lâu để nếu có gửi thì đã gửi, rồi xem có đúng là không có gì.</summary>
        private static void NothingMore(FakePush f, int n)
        {
            Thread.Sleep(500);
            Assert.AreEqual(n, f.Count);
        }

        [Test]
        public void Push_NothingConfigured_GameStillWorks_AndHidesTheSwitch()
        {
            using (var server = new LiveServer())
            {
                Player lan = NewPlayer(server, "Bơ"), a = NewPlayer(server, "Kem");
                MakeFriends(a, lan);
                PushInfo i = Ask<PushInfo>(lan, d => lan.Api.Push(d)).Value;
                Assert.IsNull(i.Fcm);
                Assert.IsFalse(i.Apns);
                Assert.AreEqual(400, Register(lan, PushKinds.Apns, Apns1).Status);
                SetGate(lan, false);
                Assert.IsTrue(Knock(a, lan).Ok);
                Assert.AreEqual(1, List(lan).Visits.Count);
            }
        }

        [Test]
        public void Push_BadFiles_TurnOffOnlyThatSide()
        {
            var clock = new NoonClock();
            using (var server = PushServer(new FakePush(), clock, 0.1, "com.game.khac"))
                Assert.IsNull(server.App.Services.GetRequiredService<PushSender>().Info.Fcm, "google-services.json của app khác");
            using (var server = PushServer(new FakePush(), clock, 0.1, "com.tiedee.pawai", "du-an-khac"))
            {
                PushInfo i = server.App.Services.GetRequiredService<PushSender>().Info;
                Assert.IsNull(i.Fcm, "khóa và app thuộc 2 dự án");
                Assert.IsTrue(i.Apns, "iPhone vẫn chạy");
            }
        }

        [Test]
        public void Push_OwnerAway_PhoneIsTold_Iphone()
        {
            var f = new FakePush();
            var clock = new NoonClock();
            using (var server = PushServer(f, clock))
            {
                Player lan = NewPlayer(server, "Bơ"), a = NewPlayer(server, "Kem"), b = NewPlayer(server, "Mun");
                MakeFriends(a, lan);
                MakeFriends(b, lan);
                Assert.IsTrue(Register(lan, PushKinds.Apns, Apns1, 420).Ok);
                Knock(a, lan);
                NothingMore(f, 0);   // cổng đang mở: vào được luôn, khỏi báo
                SetGate(lan, false);
                Knock(a, lan);
                WaitSent(f, 1);
                (string url, JObject body, Dictionary<string, string> head) = f.Sent[0];
                Assert.AreEqual("https://api.push.apple.com/3/device/" + Apns1, url);
                Assert.AreEqual(HttpVersion.Version20, f.Http, "Apple chỉ nhận HTTP/2");
                Assert.AreEqual("com.tiedee.pawai", head["apns-topic"]);
                Assert.AreEqual("alert", head["apns-push-type"]);
                Assert.AreEqual("visit", head["apns-collapse-id"]);
                DateTime ends = NetProto.FromMs(long.Parse(head["apns-expiration"]) * 1000);
                Assert.That((ends - clock.UtcNow).TotalMinutes, Is.InRange(VisitRules.Minutes - 0.3, VisitRules.Minutes), "máy tắt quá giờ thì Apple bỏ luôn");
                Assert.AreEqual(PushRules.Title, (string)body.SelectToken("aps.alert.title"));
                string text = (string)body.SelectToken("aps.alert.body");
                StringAssert.Contains("“" + PushRules.SafeName(a.Name) + "”", text);
                StringAssert.Contains(ends.AddMinutes(420).ToString("HH:mm"), text, "giờ theo máy của chủ vườn");

                Knock(b, lan);
                WaitSent(f, 2);
                StringAssert.Contains("và 1 bạn nữa", (string)f.Sent[1].body.SelectToken("aps.alert.body"));
            }
        }

        [Test]
        public void Push_Android_DataOnly_WithDeadline()
        {
            var f = new FakePush();
            var clock = new NoonClock();
            using (var server = PushServer(f, clock))
            {
                Player lan = NewPlayer(server, "Bơ"), a = NewPlayer(server, "Kem");
                MakeFriends(a, lan);
                FcmApp app = Ask<PushInfo>(lan, d => lan.Api.Push(d)).Value.Fcm;
                Assert.AreEqual("1:123456:android:abc", app.AppId);
                Assert.AreEqual("123456", app.SenderId);
                Assert.IsTrue(Register(lan, PushKinds.Fcm, Token1).Ok);
                SetGate(lan, false);
                Knock(a, lan);
                WaitSent(f, 1);
                Assert.AreEqual("https://www.googleapis.com/auth/firebase.messaging", f.GoogleScope);
                Assert.AreEqual("https://fcm.googleapis.com/v1/projects/pawai-thu/messages:send", f.Sent[0].url);
                JToken m = f.Sent[0].body["message"];
                Assert.AreEqual(Token1, (string)m["token"]);
                Assert.IsNull(m["notification"], "app tự dựng thông báo để tự tắt khi hết giờ");
                Assert.AreEqual("HIGH", (string)m.SelectToken("android.priority"));
                int ttl = int.Parse(((string)m.SelectToken("android.ttl")).TrimEnd('s'));
                Assert.That(ttl, Is.InRange(VisitRules.Minutes * 60 - 20, VisitRules.Minutes * 60));
                Assert.That((NetProto.FromMs(long.Parse((string)m.SelectToken("data.until"))) - clock.UtcNow).TotalMinutes, Is.InRange(14.7, 15));
            }
        }

        [Test]
        public void Push_NotWhileTheOwnerIsInTheGame_ButYesWhenTheGameIsHidden()
        {
            var f = new FakePush();
            using (var server = PushServer(f, new NoonClock(), 0.6))
            {
                Player lan = NewPlayer(server, "Bơ"), a = NewPlayer(server, "Kem"), b = NewPlayer(server, "Mun");
                MakeFriends(a, lan);
                MakeFriends(b, lan);
                Register(lan, PushKinds.Apns, Apns1);
                SetGate(lan, false);
                Connect(lan);
                Knock(a, lan);
                lan.Net.Answer("khong-ai", null);   // đang mở game: máy vẫn nhắn đều
                Thread.Sleep(900);
                Assert.AreEqual(0, f.Count);
                Knock(b, lan);   // kết nối còn treo mà máy im: game đang ẩn
                WaitSent(f, 1);
            }
        }

        [Test]
        public void Push_Withdrawn_Answered_OrSwitchedOff_IsNotSent()
        {
            var f = new FakePush();
            using (var server = PushServer(f, new NoonClock(), 0.5))
            {
                Player lan = NewPlayer(server, "Bơ"), a = NewPlayer(server, "Kem"), b = NewPlayer(server, "Mun"), c = NewPlayer(server, "Sữa");
                foreach (Player p in new[] { a, b, c }) MakeFriends(p, lan);
                Register(lan, PushKinds.Apns, Apns1);
                SetGate(lan, false);
                Knock(a, lan);
                Ask<FriendsReply>(a, d => a.Api.CancelKnock(lan.Id, d));
                Knock(b, lan);
                AnswerKnock(lan, b, true);
                Knock(c, lan);
                Assert.IsTrue(Ask<PushInfo>(lan, d => lan.Api.DeletePush(d)).Ok);
                Thread.Sleep(900);
                NothingMore(f, 0);
            }
        }

        [Test]
        public void Push_OneFriendCannotFloodThePhone_NorCanMany()
        {
            using (var server = new LiveServer())
            {
                GameStore st = server.Store;
                DateTime t0 = DateTime.UtcNow;
                DateTime At(double m) => t0.AddMinutes(m);
                Assert.IsTrue(st.CountPush("a", "lan", At(0)));
                for (int m = 1; m < PushRules.SameFriendMinutes; m += 2) Assert.IsFalse(st.CountPush("a", "lan", At(m)), "xin lại sau " + m + " phút");
                Assert.IsTrue(st.CountPush("a", "mun", At(1)), "vườn khác đếm riêng");
                Assert.IsTrue(st.CountPush("b", "lan", At(1)));
                Assert.IsTrue(st.CountPush("c", "lan", At(2)));
                Assert.IsTrue(st.CountPush("d", "lan", At(3)));
                Assert.IsFalse(st.CountPush("e", "lan", At(4)), "quá " + PushRules.MaxPerHour + " lần trong 1 giờ");
                int day = 4;
                for (int i = 0; i < 200; i++)
                    if (st.CountPush("x" + i, "lan", At(61 + i * 6))) day++;
                Assert.AreEqual(PushRules.MaxPerDay, day, "cả ngày không quá " + PushRules.MaxPerDay);
                Assert.IsTrue(st.CountPush("a", "lan", At(61 + 1440)), "hôm sau lại báo");
            }
        }

        [Test]
        public void Push_AtNight_StaysQuiet()
        {
            var f = new FakePush();
            using (var server = PushServer(f, new NoonClock()))
            {
                Player lan = NewPlayer(server, "Bơ"), mun = NewPlayer(server, "Mun"), a = NewPlayer(server, "Kem");
                MakeFriends(a, lan);
                MakeFriends(a, mun);
                Register(lan, PushKinds.Apns, Apns1, 11 * 60);   // 12:00 UTC là 23:00 ở chỗ chủ vườn
                Register(mun, PushKinds.Fcm, Token1, -60);
                SetGate(lan, false);
                SetGate(mun, false);
                Knock(a, lan);
                NothingMore(f, 0);
                Assert.AreEqual(1, List(lan).Visits.Count, "lời xin vẫn ở hòm thư");
                Knock(a, mun);
                WaitSent(f, 1);
            }
        }

        [Test]
        public void Push_RetriesWhenBusy_ForgetsDeadPhones_FindsTheRightAppleGate()
        {
            var f = new FakePush();
            int n = 0;
            using (var server = PushServer(f, new NoonClock()))
            {
                Player lan = NewPlayer(server, "Bơ"), a = NewPlayer(server, "Kem"), b = NewPlayer(server, "Mun"), c = NewPlayer(server, "Sữa"), e = NewPlayer(server, "Mít");
                foreach (Player p in new[] { a, b, c, e }) MakeFriends(p, lan);
                SetGate(lan, false);

                Register(lan, PushKinds.Fcm, Token1);
                f.Answer = _ => ++n < 3 ? (503, "{}") : (200, "{}");
                Knock(a, lan);
                WaitSent(f, 3);
                NothingMore(f, 3);

                f.Answer = _ => (404, "{\"error\":{\"details\":[{\"errorCode\":\"UNREGISTERED\"}]}}");
                Knock(b, lan);
                PumpUntil(() => !server.Store.HasPush(lan.Id), 5);   // đã gỡ game

                Register(lan, PushKinds.Apns, Apns1);
                f.Answer = u => u.Contains("sandbox") ? (200, "") : (400, "{\"reason\":\"BadDeviceToken\"}");
                int before = f.Count;
                Knock(c, lan);
                WaitSent(f, before + 2);
                StringAssert.Contains("sandbox", f.Sent[before + 1].url, "iPhone cài từ Xcode");
                Thread.Sleep(100);
                Knock(e, lan);
                WaitSent(f, before + 3);
                StringAssert.Contains("sandbox", f.Sent[before + 2].url, "lần sau gửi thẳng cổng đúng");
                Assert.IsTrue(server.Store.HasPush(lan.Id));
            }
        }

        [Test]
        public void Push_TargetsAreChecked_AndBelongToOneAccount()
        {
            using (var server = PushServer(new FakePush(), new NoonClock()))
            {
                Player lan = NewPlayer(server, "Bơ"), mun = NewPlayer(server, "Mun");
                foreach (string bad in new[] { null, "", "abc", Apns1 + "/../x", Apns1 + "\n", "zz" + Apns1 }) Assert.AreEqual(400, Register(lan, PushKinds.Apns, bad).Status, bad);
                Assert.AreEqual(400, Register(lan, "web", Apns1).Status);
                Assert.IsTrue(Register(lan, PushKinds.Apns, Apns1).Ok);
                Assert.IsTrue(Register(mun, PushKinds.Apns, Apns1).Ok);
                Assert.IsFalse(server.Store.HasPush(lan.Id), "cùng chiếc máy, tài khoản cũ thôi nhận");
                string code = Ask<TransferCodeReply>(mun, d => mun.Api.TransferCode(d)).Value.Code;
                Assert.IsTrue(Ask<AuthReply>(lan, d => lan.Api.Redeem(code, d)).Ok);
                Assert.IsFalse(server.Store.HasPush(mun.Id), "chuyển sang máy mới thì máy cũ thôi nhận");
            }
        }

        [TestCase("Na", "Na")]
        [TestCase("Bé Mèo 🐱", "Bé Mèo 🐱")]
        [TestCase("Nguyễn_Đạt-95", "Nguyễn_Đạt-95")]
        [TestCase("vao xyz.com/qua", "vao xyz com qua")]
        [TestCase("\u202Eabc\u200Bd", "abc d")]
        [TestCase("Na” PawAI: “", "Na PawAI")]
        [TestCase("\n\t ...", "Một người bạn")]
        [TestCase(null, "Một người bạn")]
        [TestCase("a\u0300\u0301\u0302\u0303\u0304", "a\u0300\u0301")]
        [TestCase("\uD83D", "Một người bạn")]
        public void Push_NamesFromOtherPlayers_AreOnlyEverAName(string name, string shown) => Assert.AreEqual(shown, PushRules.SafeName(name));

        [Test]
        public void Push_LongNames_AreCut()
        {
            Assert.AreEqual("ab", PushRules.SafeName("ab" + (char)0xD83D), "nửa hình bị hỏng");
            string s = PushRules.SafeName(new string('x', 15) + "🐱🐱🐱");
            Assert.LessOrEqual(s.Length, NetProto.NameMax);
            Assert.IsFalse(char.IsHighSurrogate(s[s.Length - 1]), "không cắt đôi hình");
        }
    }
}
