using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Server.Tests
{
    /// <summary>Thư gửi từ máy chủ tới hòm thư (GDD G93): lệnh gửi / xem / gỡ + máy chủ thật + game thật.</summary>
    public class NoticeTests
    {
        [Test]
        public void SentByCommand_ReachesTheGame_RemovedToo_NoRestart()
        {
            string db = null;
            using (var server = new LiveServer(o => db = o.DbPath))
            {
                var phone = new Device(server.BaseUrl, "Mochi");
                var mail = new NoticeService(phone.Pets, phone.Clock, new EventBus());
                phone.Online.Mail = mail;
                phone.Online.Start();
                Wait(phone, () => phone.Online.State == PawAI.Online.OnlineState.Online);
                Assert.AreEqual(0, mail.Items.Count);

                var said = new StringWriter();
                Assert.AreEqual(0, NoticeBoard.Run(new[] { "notice", "Bảo trì tối nay", "Từ 23:00 tới 23:30.\\nTiến độ không bị ảnh hưởng." }, db, said));
                phone.Online.OnResume();
                Wait(phone, () => mail.Items.Count == 1);
                Assert.AreEqual("Bảo trì tối nay", mail.Items[0].Title);
                Assert.AreEqual("Từ 23:00 tới 23:30.\nTiến độ không bị ảnh hưởng.", mail.Items[0].Body);
                Assert.AreEqual(1, mail.Unread);

                said = new StringWriter();
                Assert.AreEqual(0, NoticeBoard.Run(new[] { "notice", "list" }, db, said));
                StringAssert.Contains("Bảo trì tối nay", said.ToString());
                string id = mail.Items[0].Id.Substring(2);
                Assert.AreEqual(1, NoticeBoard.Run(new[] { "notice", "remove", "0" }, db, said));
                Assert.AreEqual(0, NoticeBoard.Run(new[] { "notice", "remove", id }, db, said));
                phone.Online.OnResume();
                Wait(phone, () => mail.Items.Count == 0);
            }
        }

        [Test]
        public void Board_NewIdsNeverRepeat_BadFileKeepsLast_WrongCommandExplains()
        {
            string dir = Path.Combine(Path.GetTempPath(), "pawai-notice-" + Guid.NewGuid().ToString("N"));
            try
            {
                string db = Path.Combine(dir, "x.db");
                var board = new NoticeBoard(NoticeBoard.FileFor(db));
                DateTime now = DateTime.UtcNow;
                Notice a = board.Add("Một", "x", now), b = board.Add("Hai", "y", now);
                Assert.AreNotEqual(a.Id, b.Id);
                board.Remove(b.Id);
                Assert.AreEqual(1, board.Current(now).Count);
                Assert.AreEqual(0, board.Current(now.AddDays(NoticeService.KeepDays + 1)).Count, "thư cũ tự hết hạn");
                Thread.Sleep(20);
                File.WriteAllText(NoticeBoard.FileFor(db), "{hỏng");
                Assert.AreEqual(1, board.Current(now).Count);
                Assert.Throws<ArgumentException>(() => board.Add("  ", "x", now));
                var said = new StringWriter();
                Assert.AreEqual(2, NoticeBoard.Run(new[] { "notice" }, db, said));
                StringAssert.Contains("notice list", said.ToString());
            }
            finally { Directory.Delete(dir, true); }
        }

        private static void Wait(Device phone, Func<bool> done)
        {
            DateTime end = DateTime.UtcNow.AddSeconds(10);
            while (!done())
            {
                Assert.Less(DateTime.UtcNow, end, "chờ quá 10 giây");
                phone.Pump();
                Thread.Sleep(5);
            }
        }
    }
}
