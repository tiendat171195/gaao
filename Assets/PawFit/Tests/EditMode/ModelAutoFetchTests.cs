using NUnit.Framework;
using PawFit.Pet;

namespace PawFit.Tests
{
    /// <summary>Tự tải bộ não AI (Phase 18): chỉ Wi-Fi (trừ khi cho phép 4G), tạm dừng khi rời Wi-Fi, lỗi thì thử lại thưa dần.</summary>
    public class ModelAutoFetchTests
    {
        private ModelAutoFetch _f;

        [SetUp]
        public void SetUp() => _f = new ModelAutoFetch();

        private FetchAction Tick(float s, NetKind net, bool busy = false, bool hasModel = false, bool mindOn = true, bool cellular = false,
                                 bool installed = true, bool ramOk = true) =>
            _f.Tick(s, installed, ramOk, hasModel, busy, mindOn, net, cellular);

        [Test]
        public void StartsOnWifi_AfterShortDelay()
        {
            Assert.AreEqual(FetchAction.None, Tick(2f, NetKind.Wifi), "vừa vào game: chờ vườn dựng xong");
            Assert.AreEqual(FetchAction.Start, Tick(5f, NetKind.Wifi));
            Assert.AreEqual(FetchAction.None, Tick(1f, NetKind.Wifi, busy: true), "đang tải: không làm gì thêm");
        }

        [Test]
        public void Cellular_OnlyWhenAllowed()
        {
            Assert.AreEqual(FetchAction.None, Tick(10f, NetKind.Cellular), "4G / 5G: chờ Wi-Fi");
            Assert.AreEqual(FetchWait.WaitWifi, _f.State(true, true, false, false, true, NetKind.Cellular, false));
            Assert.AreEqual(FetchAction.Start, Tick(1f, NetKind.Cellular, cellular: true), "bạn cho phép thì tải luôn");
            Assert.AreEqual(FetchAction.None, Tick(1f, NetKind.None), "mất mạng: không tải");
            Assert.AreEqual(FetchWait.WaitNet, _f.State(true, true, false, false, true, NetKind.None, false));
        }

        [Test]
        public void LeavingWifi_Pauses_ThenResumesOnWifi()
        {
            Tick(10f, NetKind.Wifi);
            Assert.AreEqual(FetchAction.Pause, Tick(1f, NetKind.Cellular, busy: true), "rời Wi-Fi giữa chừng: tạm dừng, giữ phần đã tải");
            Assert.IsTrue(_f.PausedForCellular);
            Assert.AreEqual(FetchAction.None, Tick(1f, NetKind.Cellular));
            Assert.AreEqual(FetchAction.Start, Tick(1f, NetKind.Wifi), "có Wi-Fi lại: tải tiếp ngay");
            Assert.IsFalse(_f.PausedForCellular);
        }

        [Test]
        public void Failures_RetryWithGrowingWait()
        {
            Tick(10f, NetKind.Wifi);
            _f.Failed();
            Assert.AreEqual(FetchWait.Retrying, _f.State(true, true, false, false, true, NetKind.Wifi, false));
            Assert.AreEqual(FetchAction.None, Tick(19f, NetKind.Wifi), "lỗi lần 1: chờ 20 giây");
            Assert.AreEqual(FetchAction.Start, Tick(1.5f, NetKind.Wifi));
            _f.Failed();
            Assert.AreEqual(FetchAction.None, Tick(59f, NetKind.Wifi), "lỗi lần 2: chờ 1 phút");
            Assert.AreEqual(FetchAction.Start, Tick(1.5f, NetKind.Wifi));
            for (int i = 0; i < 6; i++) _f.Failed();
            Assert.AreEqual(600f, _f.RetryIn, 0.01f, "lỗi mãi: cứ 10 phút thử 1 lần");
            _f.Reset();
            Assert.AreEqual(0, _f.Fails);
            Assert.AreEqual(FetchAction.Start, Tick(0.1f, NetKind.Wifi), "bạn bấm tải lại / tải xong: hết chờ");
        }

        [Test]
        public void NoDownload_WhenNotNeededOrNotPossible()
        {
            Assert.AreEqual(FetchAction.None, Tick(10f, NetKind.Wifi, hasModel: true), "có model rồi");
            Assert.AreEqual(FetchAction.None, Tick(10f, NetKind.Wifi, installed: false), "bản build chưa có bộ chạy AI");
            Assert.AreEqual(FetchAction.None, Tick(10f, NetKind.Wifi, ramOk: false), "máy không đủ RAM");
            Assert.AreEqual(FetchAction.None, Tick(10f, NetKind.Wifi, mindOn: false), "bạn đã tắt bộ não AI");
            Assert.AreEqual(FetchAction.Pause, Tick(1f, NetKind.Wifi, busy: true, mindOn: false), "tắt bộ não AI lúc đang tải: dừng tải");
            Assert.AreEqual(FetchWait.Done, _f.State(true, true, true, false, true, NetKind.Wifi, false));
            Assert.AreEqual(FetchWait.Unsupported, _f.State(true, false, false, false, true, NetKind.Wifi, false));
            Assert.AreEqual(FetchWait.Off, _f.State(true, true, false, false, false, NetKind.Wifi, false));
        }
    }
}
