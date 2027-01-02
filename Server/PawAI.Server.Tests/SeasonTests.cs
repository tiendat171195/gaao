using System;
using System.IO;
using System.Threading;
using NUnit.Framework;
using PawAI.Core;

namespace PawAI.Server.Tests
{
    /// <summary>Mùa trong game do máy chủ định (GDD G112): lệnh đổi mùa + máy chủ thật + game thật.</summary>
    public class SeasonTests
    {
        [Test]
        public void SetByCommand_ReachesTheGame_NoRestart_KeptOffline()
        {
            string db = null;
            using (var server = new LiveServer(o => db = o.DbPath))
            {
                var phone = new Device(server.BaseUrl, "Mochi");
                var seasons = new SeasonService(phone.Clock);
                phone.Online.Seasons = seasons;
                phone.Online.Start();
                Wait(phone, () => phone.Online.State == PawAI.Online.OnlineState.Online);
                Assert.AreEqual(YearSeason.Spring, seasons.Now);

                var said = new StringWriter();
                Assert.AreEqual(0, SeasonBoard.Run(new[] { "season", "winter" }, db, said));
                phone.Online.OnResume();
                Wait(phone, () => seasons.Now == YearSeason.Winter);

                // mở lại game lúc mất mạng: lịch nhận lần cuối còn trong file tài khoản
                var again = new SeasonService(phone.Clock);
                phone.Online.Seasons = again;
                Assert.AreEqual(YearSeason.Winter, again.Now);
            }
        }

        [Test]
        public void Command_Explains_ListsAndRemoves()
        {
            string dir = Path.Combine(Path.GetTempPath(), "pawai-season-" + Guid.NewGuid().ToString("N")), db = Path.Combine(dir, "x.db");
            Directory.CreateDirectory(dir);
            try
            {
                var said = new StringWriter();
                Assert.AreNotEqual(0, SeasonBoard.Run(new[] { "season", "mua-gi-do" }, db, said));
                Assert.AreNotEqual(0, SeasonBoard.Run(new[] { "season", "spring", "31-31-2027" }, db, said));
                Assert.AreEqual(0, SeasonBoard.Run(new[] { "season", "spring", "2027-02-04" }, db, said));
                var board = new SeasonBoard(SeasonBoard.FileFor(db));
                Assert.AreEqual(1, board.Steps().Count);
                Assert.AreEqual(SeasonCalendar.Ms(new DateTime(2027, 2, 3, 17, 0, 0, DateTimeKind.Utc)), board.Steps()[0].FromMs, "0 giờ Việt Nam");
                Assert.AreEqual(0, SeasonBoard.Run(new[] { "season", "list" }, db, said));
                StringAssert.Contains("04/02/2027", said.ToString().Replace("2027-02-04", "04/02/2027"));
                Assert.AreEqual(0, SeasonBoard.Run(new[] { "season", "remove", "2027-02-04" }, db, said));
                Assert.AreEqual(0, new SeasonBoard(SeasonBoard.FileFor(db)).Steps().Count);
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
