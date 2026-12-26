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
            GardenUi.ShowPass(p.Pass, p.Daily, new GardenUi.PassActions { BuyVip = () => asked++, Gems = () => p.Gems.Gems });
            Settle();
            Assert.That(p.Pass.Waiting, Is.EqualTo(3));
            Assert.That(UiTap.TapText("Nhận"), "nhận 1 phần quà ngay trên ô");
            Assert.That(p.Pass.Waiting, Is.EqualTo(2));
            Settle();
            Assert.That(UiTap.TapText("Nhận hết 2"));
            Assert.That(p.Pass.Waiting, Is.EqualTo(0));
            Settle();
            Assert.That(UiTap.TapText("Mở VIP · 100"));
            Assert.That(asked, Is.EqualTo(1));
            Assert.That(TapVipCell(5), "ô VIP đang mờ vẫn chạm được");
            Assert.That(asked, Is.EqualTo(2), "chạm quà VIP chưa mở thì sang mua VIP");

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
            Program.PassWorld p = Program.World(700, 140, false, 30);
            GardenUi.ShowCheckIn(p.Daily);
            Settle();
            Assert.That(UiTap.Top(new Vector2(w * 0.5f, h * 0.93f)), Is.Null, "bong bóng thường: chạm ngoài thẻ vẫn tới vườn");
            Assert.That(UiTap.TapText("Nhận " + p.Daily.GiftCoins + " Coin"));
            Assert.That(GardenUi.IsOpen, Is.False, "nhận xong thì đóng");

            int chose = -1;
            GardenUi.ShowVipOffer(p.Pass, p.Gems.Gems, i => chose = i);
            Settle();
            Assert.That(UiTap.Sees("Bạn đang có 140 Ngọc"));
            Assert.That(UiTap.Sees("Mùa này sắp hết"), "còn 6 ngày thì nhắc trước khi mua");
            Assert.That(UiTap.TapText("Để sau"));
            Assert.That(chose, Is.EqualTo(1));
            Assert.That(p.Gems.Gems, Is.EqualTo(140), "chưa bấm mua thì không trừ");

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

        /// <summary>
        /// Cả đường mua VIP bằng cú chạm thật, cửa hàng giả của game: 0 Ngọc → Mở VIP → thẻ nạp ghi còn thiếu → đóng thì về pass → nạp gói nhỏ vẫn thiếu → nạp tiếp → hỏi lại → mua → nhận quà.
        /// Chỗ nối thẻ nạp chép theo SceneFlow.OpenGems / OnPayment (SceneFlow không chạy ngoài Unity).
        /// </summary>
        [TestCase(1080, 1920, 0, 0)]
        [TestCase(1080, 2400, 90, 40)]
        [TestCase(1536, 2048, 0, 0)]
        [TestCase(750, 1334, 0, 0)]
        public void Vip_from_no_gems_to_claimed(int w, int h, int top, int bottom)
        {
            Screen.Set(w, h, top, bottom);
            Program.PassWorld p = Program.World(500);
            var store = new TestStore(new InMemorySaveService(new NewtonsoftSerializer()));
            var pay = new PaymentService(store, new TestReceiptChecker(), p.Pets, p.Gems, p.Bus);
            pay.Start();
            System.Action afterGems = null;
            VipFlow flow = null;
            void Pass(bool fresh) => GardenUi.ShowPass(p.Pass, p.Daily, new GardenUi.PassActions { BuyVip = () => flow.Open(), Gems = () => p.Gems.Gems, TopUp = () => TopUp(() => Pass(false), null) }, GardenUi.PassTab.Rewards, fresh);
            void TopUp(System.Action after, GemNeed need) => GemCards.Packs(p.Gems.Gems, StoreProducts.All.Select(x => new GemPack { Gems = x.Gems, Price = pay.PriceOf(x.Id) }).ToList(), null, pay.IsTest, i =>
            {
                if (i < 0)
                {
                    (need?.Cancel ?? after)();
                    return;
                }
                afterGems = after;
                Assert.That(pay.Buy(StoreProducts.All[i].Id), Is.EqualTo(PayBlock.None));
            }, need);
            p.Bus.Subscribe<PaymentStepped>(e =>
            {
                if (e.Step != PayStep.Delivered) return;
                System.Action next = afterGems;
                afterGems = null;
                next?.Invoke();
            });
            void Paid()
            {
                for (int i = 0; i < 20; i++) pay.Update(0.2f);
                Settle();
            }
            flow = new VipFlow { Pass = p.Pass, Gems = p.Gems, Sells = () => true, TopUp = TopUp, Back = Pass };
            Pass(false);
            Settle();

            Assert.That(UiTap.TapText("Mở VIP · 100"));
            Settle();
            Assert.That(UiTap.Sees("Thiếu 100 Ngọc"), "không có Ngọc: sang thẳng thẻ nạp");
            Assert.That(TapNamed("Close"));
            Settle();
            Assert.That(UiTap.Sees("Mở VIP · 100"), "đóng thẻ nạp thì về battle pass");

            Assert.That(TapVipCell(2));   // lần này vào từ 1 ô quà VIP đang mờ
            Settle();
            Assert.That(UiTap.Sees("Thiếu 100 Ngọc"));
            Assert.That(UiTap.TapText(pay.PriceOf(StoreProducts.All[0].Id)));
            Paid();
            Assert.That(p.Gems.Gems, Is.EqualTo(50));
            Assert.That(UiTap.Sees("Thiếu 50 Ngọc"), "vẫn thiếu: thẻ nạp ghi số mới");
            Assert.That(UiTap.TapText(pay.PriceOf(StoreProducts.All[1].Id)));
            Paid();
            Assert.That(p.Gems.Gems, Is.EqualTo(160));
            Assert.That(p.Pass.Vip, Is.False, "nạp xong chưa tự mua, còn hỏi lại");
            Assert.That(UiTap.TapText("Mua · 100"));
            Settle();
            Assert.That(p.Pass.Vip);
            Assert.That(p.Gems.Gems, Is.EqualTo(60));
            Assert.That(UiTap.Sees("Mở VIP · 100"), Is.False);
            Assert.That(p.Pass.Waiting, Is.EqualTo(3 + 5));
            Assert.That(UiTap.TapText("Nhận hết 8 phần quà"));
            Assert.That(p.Pass.Waiting, Is.EqualTo(0));

            Settle();
            Assert.That(UiTap.TapText("60"), "chạm số Ngọc cũng sang thẻ nạp");
            Settle();
            Assert.That(UiTap.Sees("Ngọc Mắt Mèo"));
        }

        private static bool TapNamed(string name)
        {
            RectTransform r = Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Where(b => b.name == name).Select(b => (RectTransform)b.transform).LastOrDefault();
            return r != null && UiTap.Tap(UiTap.Centre(r));
        }

        private static bool TapVipCell(int level) => TapNamed("Vip" + level);

        private static void Settle()
        {
            UiDump.Run(0.8f);
            Assert.That(UiTap.Faults(), Is.Empty);
        }
    }
}
