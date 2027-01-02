using System;
using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Online;

namespace PawAI.Tests
{
    /// <summary>Đăng ký máy nhận thông báo khi có bạn xin qua chơi (GDD G117). Phần máy chủ gửi: Server/PawAI.Server.Tests/PushTests.cs.</summary>
    public class VisitPushTests
    {
        private sealed class Net : IHttpTransport
        {
            public readonly List<string> Calls = new List<string>();
            public readonly List<PushTarget> Put = new List<PushTarget>();
            public int Status = 200;
            public PushInfo Info = new PushInfo { Apns = true };

            public void Send(HttpCall call, Action<HttpReply> done)
            {
                Calls.Add(call.Method + " " + call.Url.Substring("http://x".Length));
                if (call.Method == "PUT") Put.Add(NetProto.Read<PushTarget>(call.Body));
                done(new HttpReply { Status = Status, Body = Status == 200 ? NetProto.Write(Info) : "" });
            }
        }

        private sealed class Phone : IPushTokens
        {
            public string Token = "dia-chi-1";
            public int Asks;
            public string KindFor(PushInfo server) => server.Apns ? PushKinds.Apns : null;

            public void Fetch(PushInfo server, Action<string> done)
            {
                Asks++;
                done(Token);
            }
        }

        private Net _net;
        private Phone _phone;
        private ServerApi _api;
        private string _account;
        private bool _wanted;
        private int _offset;

        private VisitPush New()
        {
            _net = _net ?? new Net();
            _phone = new Phone();
            _api = new ServerApi("http://x", _net);
            _account = "p1";
            _wanted = true;
            _offset = 420;
            return new VisitPush(_api, _phone) { Account = () => _account, Wanted = () => _wanted, OffsetMinutes = () => _offset };
        }

        [SetUp]
        public void Clean() => _net = null;

        private void Run(VisitPush v, float seconds = 3f)
        {
            for (float t = 0f; t < seconds; t += 0.5f)
            {
                _api.Update();
                v.Update(0.5f);
            }
            _api.Update();
        }

        [Test]
        public void RegistersOncePerLaunch_ThenOnlyWhenSomethingChanges()
        {
            VisitPush v = New();
            Assert.IsFalse(v.Available, "chưa hỏi máy chủ thì chưa hiện công tắc");
            Run(v, 30f);
            CollectionAssert.AreEqual(new[] { "GET /v1/push", "PUT /v1/me/push" }, _net.Calls);
            Assert.AreEqual("dia-chi-1", _net.Put[0].Token);
            Assert.AreEqual(PushKinds.Apns, _net.Put[0].Kind);
            Assert.AreEqual(420, _net.Put[0].OffsetMinutes);
            Assert.IsTrue(v.Available);
            Assert.IsTrue(v.Registered);

            _offset = 480;   // bay sang múi giờ khác
            Run(v);
            Assert.AreEqual(480, _net.Put[1].OffsetMinutes);
            _account = "p2";   // xin tài khoản mới
            Run(v);
            Assert.AreEqual(3, _net.Put.Count);

            _wanted = false;
            Run(v, 10f);
            Assert.AreEqual("DELETE /v1/me/push", _net.Calls[_net.Calls.Count - 1]);
            Assert.IsFalse(v.Registered);
            Assert.AreEqual(5, _net.Calls.Count, "tắt rồi thì thôi, không gọi mãi");
            _wanted = true;
            Run(v);
            Assert.IsTrue(v.Registered);
        }

        [Test]
        public void OldServer_OrNothingConfigured_StaysSilent()
        {
            _net = new Net { Status = 404 };
            VisitPush v = New();
            Run(v, 300f);
            Assert.AreEqual(1, _net.Calls.Count, "máy chủ bản cũ: hỏi 1 lần rồi thôi");
            Assert.IsFalse(v.Available);
            Assert.AreEqual(0, _phone.Asks);

            _net = new Net { Info = new PushInfo { Fcm = new FcmApp { ProjectId = "x" } } };   // chỉ có Android, máy này là iPhone
            v = New();
            Run(v, 300f);
            Assert.IsFalse(v.Available);
            Assert.AreEqual(1, _net.Calls.Count);
        }

        [Test]
        public void Offline_Waits_AndRetriesMoreAndMoreSlowly()
        {
            VisitPush v = New();
            _account = null;
            Run(v, 60f);
            Assert.IsEmpty(_net.Calls, "chưa nối máy chủ");
            _account = "p1";
            _net.Status = 0;
            Run(v, 3600f);
            Assert.That(_net.Calls.Count, Is.InRange(4, 8), "1 giờ mất mạng không gọi dồn dập");
            _net.Status = 200;
            v.RetryNow();
            Run(v);
            Assert.IsTrue(v.Registered);
        }

        [Test]
        public void PhoneGivesNoAddress_TriesAgainLater_OrAtOnceWhenSwitchedOn()
        {
            VisitPush v = New();
            _phone.Token = null;
            Run(v, 50f);
            Assert.AreEqual(1, _phone.Asks);
            Assert.IsEmpty(_net.Put);
            _phone.Token = "dia-chi-2";
            v.RetryNow();
            Run(v);
            Assert.AreEqual("dia-chi-2", _net.Put[0].Token);
        }

        [Test]
        public void Switch_FollowsTheReminderSwitch_UntilItIsSetOnItsOwn()
        {
            var save = new InMemorySaveService(new NewtonsoftSerializer());
            var s = new SettingsService(save, new EventBus());
            Assert.IsFalse(s.VisitPushOn, "chưa cho phép thông báo gì");
            s.SetNotifications(true);
            Assert.IsTrue(s.VisitPushOn);
            s.SetNotifications(false);
            Assert.IsFalse(s.VisitPushOn);
            s.SetVisitPush(true);   // không cần nhắc chăm bé, chỉ cần biết bạn xin qua
            Assert.IsTrue(s.VisitPushOn);
            Assert.IsFalse(s.Current.NotificationsOn == true);
            s.SetNotifications(true);
            s.SetVisitPush(false);
            s = new SettingsService(save, new EventBus());
            Assert.IsFalse(s.VisitPushOn, "đã tắt riêng thì nhớ");
            Assert.IsTrue(s.Current.NotificationsOn == true);
        }

        [Test]
        public void Text_KeepsTheNameInsideQuotes_AndSaysUntilWhen()
        {
            var ends = new DateTime(2027, 1, 2, 9, 5, 0);
            Assert.AreEqual("“Na” xin dắt bé qua vườn. Trả lời trước 09:05 nhé.", PushRules.Body("Na", 0, ends));
            Assert.AreEqual("“Na” và 2 bạn nữa xin dắt bé qua vườn. Trả lời trước 09:05 nhé.", PushRules.Body("Na", 2, ends));
            StringAssert.StartsWith("“bi khoa x com”", PushRules.Body("bi khoa: x.com", 0, ends));
            StringAssert.DoesNotContain("Na", PushRules.Title);
        }
    }
}
