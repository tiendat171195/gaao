using System.Linq;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Economy;
using PawAI.Garden.View;
using UnityEngine;
using UnityEngine.UI;

namespace UiPreview.Tests
{
    /// <summary>Battle pass, điểm danh, hòm thư (GDD G92, G93): chạm thật từng nút trên 4 cỡ màn.</summary>
    [NonParallelizable]
    public sealed class PassTapTests
    {
        [SetUp]
        public void Clean()
        {
            GardenUi.Close();
            foreach (GameObject g in GameObject.Roots.ToArray()) Object.Destroy(g);
            UiDump.DryRun = true;
            UiDump.Faults.Clear();
        }

        [TestCase(1080, 1920, 0, 0)]
        [TestCase(1080, 2400, 90, 40)]
        [TestCase(1536, 2048, 0, 0)]
        [TestCase(750, 1334, 0, 0)]
        public void Pass_claim_tabs_swap_checkin_all_take_the_tap(int w, int h, int top, int bottom)
        {
            Screen.Set(w, h, top, bottom);
            Program.PassWorld p = Program.World(500, 130);
            int asked = 0;
            GardenUi.ShowPass(p.Pass, p.Daily, () => asked++);
            Settle();
            Assert.That(p.Pass.Waiting, Is.EqualTo(3));
            Assert.That(UiTap.TapText("Nhận"), "nhận 1 phần quà ngay trên ô");
            Assert.That(p.Pass.Waiting, Is.EqualTo(2));
            Settle();
            Assert.That(UiTap.TapText("Nhận hết 2 phần quà"));
            Assert.That(p.Pass.Waiting, Is.EqualTo(0));
            Settle();
            Assert.That(UiTap.TapText("Mở VIP · 100"));
            Assert.That(asked, Is.EqualTo(1));

            Assert.That(UiTap.TapText("Nhiệm vụ"));
            Settle();
            string before = PassConfig.MissionText(p.Pass.Daily[0].Kind, p.Pass.Daily[0].Target);
            Assert.That(UiTap.Sees(before));
            Assert.That(UiTap.TapText("Đổi"));
            Settle();
            Assert.That(UiTap.Sees(before), Is.False, "đổi sang nhiệm vụ khác");
            Assert.That(UiTap.Sees("Đổi"), Is.False, "mỗi ngày 1 lần");

            Assert.That(UiTap.TapText("Điểm danh"));
            Settle();
            int coins = p.Coins.Coins;
            Assert.That(UiTap.TapText("Nhận " + p.Daily.GiftCoins + " Coin"));
            Assert.That(p.Coins.Coins, Is.EqualTo(coins + p.Daily.GiftCoins));
            Settle();
            Assert.That(UiTap.Sees("Đã nhận hôm nay"));
        }

        [TestCase(1080, 1920, 0, 0)]
        [TestCase(1080, 2400, 90, 40)]
        [TestCase(1536, 2048, 0, 0)]
        [TestCase(750, 1334, 0, 0)]
        public void Checkin_vip_and_mail_take_the_tap(int w, int h, int top, int bottom)
        {
            Screen.Set(w, h, top, bottom);
            Program.PassWorld p = Program.World(700, 40, false, 26);
            GardenUi.ShowCheckIn(p.Daily);
            Settle();
            Assert.That(UiTap.Top(new Vector2(w * 0.5f, h * 0.93f)), Is.Null, "bong bóng thường: chạm ngoài thẻ vẫn tới vườn");
            Assert.That(UiTap.TapText("Nhận " + p.Daily.GiftCoins + " Coin"));
            Assert.That(GardenUi.IsOpen, Is.False, "nhận xong thì đóng");

            int chose = -1;
            GardenUi.ShowVipOffer(p.Pass, p.Gems.Gems, true, i => chose = i);
            Settle();
            Assert.That(UiTap.Sees("Bạn đang có 40 Ngọc, còn thiếu 60"));
            Assert.That(UiTap.Sees("Mùa này sắp hết"), "còn 6 ngày thì nhắc trước khi mua");
            Assert.That(UiTap.TapText("Nạp thêm Ngọc"));
            Assert.That(chose, Is.EqualTo(0));

            p.Mail.Receive(Program.SampleNotices(p.Time.UtcNow));
            GardenUi.ShowMail(p.Mail);
            Settle();
            Assert.That(UiTap.Sees("Xóa thư đã đọc"), Is.False);
            Assert.That(UiTap.TapText("Bảo trì máy chủ tối nay"));
            Settle();
            Assert.That(p.Mail.Unread, Is.EqualTo(1), "mở ra là đã đọc");
            Assert.That(UiTap.TapText("Quay lại"));
            Settle();
            Assert.That(UiTap.TapText("Xóa thư đã đọc"));
            Settle();
            Assert.That(p.Mail.Items.Count, Is.EqualTo(1));
            Assert.That(UiTap.TapText("Bản mới: battle pass và album ảnh"));
            Settle();
            Assert.That(UiTap.TapText("Xóa thư"));
            Settle();
            Assert.That(UiTap.Sees("Chưa có thư nào"));
        }

        private static void Settle()
        {
            UiDump.Run(0.8f);
            Assert.That(UiTap.Faults(), Is.Empty);
        }
    }
}
