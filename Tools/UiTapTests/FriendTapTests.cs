using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Core.Unity;
using PawAI.Garden;
using PawAI.Garden.View;
using PawAI.Walk.View;
using UnityEngine;
using UnityEngine.UI;

namespace UiPreview.Tests
{
    /// <summary>Bạn bè (GDD G103): chạm thật từng nút trên 4 cỡ màn.</summary>
    [NonParallelizable]
    public sealed class FriendTapTests
    {
        [SetUp]
        public void Clean()
        {
            GardenUi.Close();
            ActionMenu.Close();
            foreach (GameObject g in GameObject.Roots.ToArray()) Object.Destroy(g);
            UiDump.DryRun = true;
            UiDump.Faults.Clear();
        }

        private static readonly object[] Sizes =
        {
            new object[] { 1080, 1920, 0, 0 }, new object[] { 1080, 2400, 90, 40 }, new object[] { 1536, 2048, 0, 0 }, new object[] { 750, 1334, 0, 0 },
        };

        [TestCaseSource(nameof(Sizes))]
        public void List_accepts_opens_and_rebuilds_when_news_comes(int w, int h, int top, int bottom)
        {
            Screen.Set(w, h, top, bottom);
            var log = new List<string>();
            FriendsPage page = Program.SampleFriends(true);
            GardenUi.ShowFriends(() => page, new FriendsActs
            {
                Open = id => log.Add("mở " + id), Accept = id => log.Add("nhận " + id), Refuse = id => log.Add("bỏ " + id), Add = () => log.Add("thêm"), CopyCode = () => log.Add("chép"), Gate = () => log.Add("cổng"),
            });
            UiDump.Run(0.6f);
            Assert.That(UiTap.Faults(), Is.Empty);
            foreach (string t in new[] { "Chép mã", "Thêm bạn", "Nhận", "Minh Khang" }) Assert.That(UiTap.TapText(t), t);
            Assert.That(UiTap.TapText("Cổng vườn đang đóng · 2 người xin qua"), "đóng mở cổng ngay ở thẻ Bạn bè");
            Assert.That(UiTap.Tap(UiTap.Centre((RectTransform)Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Single(b => b.name == "Refuse").transform)));
            Assert.That(log, Is.EqualTo(new[] { "chép", "thêm", "nhận a", "mở b", "cổng", "bỏ a" }));

            page = Program.SampleFriends(true);
            page.Version = 1;
            page.Asking.Clear();
            UiDump.Run(0.2f);
            Assert.That(UiTap.Sees("Nhận"), Is.False, "nhận lời xong thì hàng đó tự đi, không phải mở lại thẻ");
            Assert.That(UiTap.Sees("Minh Khang"));
        }

        [TestCaseSource(nameof(Sizes))]
        public void Neighbours_have_their_own_group_and_open(int w, int h, int top, int bottom)
        {
            Screen.Set(w, h, top, bottom);
            var log = new List<string>();
            FriendsPage page = Program.SampleFriends(false);
            GardenUi.ShowFriends(() => page, new FriendsActs { Open = id => log.Add(id) });
            UiDump.Run(0.6f);
            Assert.That(UiTap.Faults(), Is.Empty);
            Assert.That(UiTap.Sees("Hàng xóm của game"));
            Assert.That(UiTap.Sees("Bạn của bạn"), Is.False, "không có bạn thật thì không để nhóm trống");
            Assert.That(UiTap.TapText("Khoai2k9"));
            Assert.That(log, Is.EqualTo(new[] { "home-7" }));

            page = Program.SampleFriends(true);
            page.Version = 1;
            UiDump.Run(0.2f);
            Assert.That(UiTap.Sees("Bạn của bạn"), "có máy chủ: bạn thật đứng trước, hàng xóm nhóm riêng");
            Assert.That(UiTap.Sees("Hàng xóm của game"));
        }

        [TestCaseSource(nameof(Sizes))]
        public void Talk_sends_and_shows_the_new_line(int w, int h, int top, int bottom)
        {
            Screen.Set(w, h, top, bottom);
            List<FriendTalkLine> lines = Program.SampleTalk();
            int version = 1;
            bool back = false;
            GardenUi.ShowFriendTalk("Minh Khang", null, () => version, () => lines, t =>
            {
                lines.Add(new FriendTalkLine { Mine = true, Text = t });
                version++;
                return true;
            }, 160, () => back = true);
            UiDump.Run(0.6f);
            Assert.That(UiTap.Faults(), Is.Empty);
            Assert.That(GardenUi.FriendTalkOpen);
            Assert.That(UiTap.TapText("Chào bạn!"), "chạm câu gợi ý là gửi luôn");
            Assert.That(lines.Last().Text, Is.EqualTo("Chào bạn!"));
            Object.FindObjectsByType<InputField>(FindObjectsSortMode.None).Single().text = "Mai qua nha";
            Assert.That(UiTap.TapText("Gửi"));
            UiDump.Run(0.1f);
            Assert.That(UiTap.Sees("Mai qua nha"));
            Assert.That(Object.FindObjectsByType<InputField>(FindObjectsSortMode.None).Single().text, Is.Empty);
            Assert.That(UiTap.Tap(UiTap.Centre((RectTransform)Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Single(b => b.name == "Close").transform)));
            Assert.That(back);
        }

        [Test]
        public void Wrong_code_stays_open_right_code_goes_back()
        {
            Screen.Set(1080, 1920, 0, 0);
            string answer = "Không có ai dùng mã này";
            bool back = false;
            GardenUi.AskFriendCode((c, a) => a(answer), () => back = true);
            UiDump.Run(0.5f);
            Object.FindObjectsByType<InputField>(FindObjectsSortMode.None).Single().text = "ABCD-EFGH";
            Assert.That(UiTap.TapText("Gửi lời mời"));
            Assert.That(UiTap.Sees(answer));
            Assert.That(back, Is.False);
            answer = null;
            Assert.That(UiTap.TapText("Gửi lời mời"));
            Assert.That(back);
        }

        [Test]
        public void Duel_ask_answers_once_and_times_out()
        {
            Screen.Set(1080, 1920, 0, 0);
            var log = new List<string>();
            void Ask(float s) => GardenUi.ShowDuelAsk("Lan khiêu chiến!", "Đấu không?", s, "Nhận lời", () => log.Add("có"), "Từ chối", () => log.Add("không"));
            Ask(30f);
            UiDump.Run(0.5f);
            Assert.That(UiTap.Faults(), Is.Empty);
            Assert.That(UiTap.TapText("Nhận lời"));
            UiDump.Run(0.5f);
            Assert.That(log, Is.EqualTo(new[] { "có" }));
            Ask(1f);
            UiDump.Run(1.6f);
            Assert.That(log, Is.EqualTo(new[] { "có", "không" }), "hết giờ tính là từ chối");
            Assert.That(GardenUi.IsOpen, Is.False);
        }

        [TestCaseSource(nameof(Sizes))]
        public void Visit_buttons_all_take_the_tap_and_share_one_paper(int w, int h, int top, int bottom)
        {
            Screen.Set(w, h, top, bottom);
            VisitHud hud = VisitHud.Create("Vườn nhà Lan", "Mochi và Bơ · Mới quen");
            var log = new List<MeetAct>();
            bool left = false;
            hud.Asked += log.Add;
            hud.Leave += () => left = true;
            hud.Say("Mochi và Bơ nhìn nhau dò xét...");
            UiDump.Run(0.5f);
            Assert.That(UiTap.Faults(), Is.Empty);
            foreach (MeetAct a in VisitHud.GardenActs) Assert.That(UiTap.TapText(VisitHud.NameOf(a)), a.ToString());
            Assert.That(log, Is.EqualTo(VisitHud.GardenActs));
            Assert.That(VisitHud.GardenActs, Is.EquivalentTo(VisitHud.Acts.Append(MeetAct.Board)), "vườn nhà bạn có đủ trò của công viên + cờ ca-rô");
            Assert.That(Object.FindObjectsByType<Image>(FindObjectsSortMode.None).Where(g => g.name == "Face" && g.transform.parent.name.StartsWith("Act")).Select(g => g.color).Distinct().Count(), Is.EqualTo(1));
            Assert.That(UiTap.TapText("Về nhà"));
            Assert.That(left);
        }

        // ------------------------------------------------------------------ cổng vườn, lời xin, khách (G116)

        private static Color[] Papers(System.Func<Transform, bool> which) =>
            Object.FindObjectsByType<Image>(FindObjectsSortMode.None).Where(g => g.name == "Face" && which(g.transform.parent)).Select(g => g.color).Distinct().ToArray();

        [TestCaseSource(nameof(Sizes))]
        public void Gate_card_lists_what_can_be_done_now(int w, int h, int top, int bottom)
        {
            Screen.Set(w, h, top, bottom);
            int hit = -1;
            Program.OpenGate(true, 0, 0, i => hit = i);
            UiDump.Run(0.6f);
            Assert.That(UiTap.Faults(), Is.Empty);
            Assert.That(UiTap.TapText("Đóng cổng"));
            Assert.That(hit, Is.EqualTo(0));
            GardenUi.Close();
            Program.OpenGate(false, 2, 1, i => hit = i);
            UiDump.Run(0.6f);
            Assert.That(UiTap.Faults(), Is.Empty);
            Assert.That(UiTap.TapText("Xem lời xin"));
            Assert.That(hit, Is.EqualTo(1));
        }

        [TestCaseSource(nameof(Sizes))]
        public void Mail_holds_visit_asks_on_top_answers_in_place_and_drops_them_when_gone(int w, int h, int top, int bottom)
        {
            Screen.Set(w, h, top, bottom);
            var log = new List<string>();
            MailAsks asks = Program.SampleAsks((id, yes) => log.Add(id + (yes ? " có" : " không")), 14, 6, 1);
            var mail = Program.World(0).Mail;
            GardenUi.ShowMail(mail, null, asks);
            UiDump.Run(0.6f);
            Assert.That(UiTap.Faults(), Is.Empty);
            Assert.That(UiTap.Sees("Xin qua chơi"));
            Assert.That(UiTap.Sees("còn 14 phút"));
            Assert.That(UiTap.TapText("Mời qua chơi"));
            Assert.That(UiTap.TapText("Để hôm khác"));
            Assert.That(log, Is.EqualTo(new[] { "v0 có", "v0 không" }), "nút của hàng trên cùng");
            Assert.That(Papers(p => p.name == "LetIn" || p.name == "NotNow"), Has.Length.EqualTo(1), "2 câu trả lời ngang hàng: cùng 1 màu giấy");

            List<MailAsk> rows = asks.List();
            asks.List = () => rows;
            rows.RemoveAt(0);   // hết 15 phút
            UiDump.Run(0.3f);
            Assert.That(UiTap.Sees("Minh Khang xin qua chơi"), Is.False, "hết hạn là tự biến mất, không phải mở lại hòm thư");
            Assert.That(UiTap.TapText("Mời qua chơi"));
            Assert.That(log.Last(), Is.EqualTo("v1 có"));
            rows.Clear();
            UiDump.Run(0.3f);
            Assert.That(UiTap.Sees("Xin qua chơi"), Is.False);
            Assert.That(UiTap.Faults(), Is.Empty);
        }

        [TestCaseSource(nameof(Sizes))]
        public void Guest_card_offers_every_game_on_one_paper(int w, int h, int top, int bottom)
        {
            Screen.Set(w, h, top, bottom);
            var log = new List<MeetAct>();
            foreach (MeetAct a in VisitHud.GardenActs)
            {
                GardenUi.ShowGuest("Rủ bé Bơ chơi gì?", "Bé của Minh Khang", log.Add);
                UiDump.Run(0.6f);
                Assert.That(UiTap.Faults(), Is.Empty);
                Assert.That(Papers(p => p.name.StartsWith("Act")), Has.Length.EqualTo(1));
                Assert.That(UiTap.TapText(VisitHud.NameOf(a)), a.ToString());
                Assert.That(GardenUi.IsOpen, Is.False, "chọn xong thẻ tự đóng để ngắm 2 bé chơi");
            }
            Assert.That(log, Is.EqualTo(VisitHud.GardenActs));
        }

        [TestCaseSource(nameof(Sizes))]
        public void Visit_with_many_pets_names_them_and_says_who_is_picked(int w, int h, int top, int bottom)
        {
            Screen.Set(w, h, top, bottom);
            VisitHud hud = VisitHud.Create("Vườn nhà Lan", "Mochi và Bơ · Mới quen");
            var log = new List<MeetAct>();
            hud.Asked += log.Add;
            for (int n = 0; n < 5; n++) hud.Over.Tags.Add(n, n == 1 ? null : "Bé " + n + " · Chủ " + n, false);
            hud.Sub("Mochi và Bơ · Mới quen · 5 bé");
            hud.Who("Rủ bé Bơ · chạm bé khác để đổi");
            hud.Over.Tags.Pick(0);
            hud.Say("Khoai liếm lông cho Tí.");
            UiDump.Run(0.5f);
            Assert.That(UiTap.Faults(), Is.Empty);
            Assert.That(UiTap.Sees("Rủ bé Bơ · chạm bé khác để đổi"));
            foreach (MeetAct a in VisitHud.GardenActs) Assert.That(UiTap.TapText(VisitHud.NameOf(a)), a.ToString());
            Assert.That(log, Is.EqualTo(VisitHud.GardenActs), "dòng tên bé đang rủ không che nút nào");
            hud.Note("Sân đang có 2 bé đấu, chờ xong nhé");
            UiDump.Run(0.3f);
            Assert.That(UiTap.Faults(), Is.Empty);
            Assert.That(UiTap.Sees("Sân đang có 2 bé đấu, chờ xong nhé"));
        }

        /// <summary>Công viên (G108): mọi nút nhận đúng ngón tay ở mọi cỡ màn, 2 nút trả lời lời rủ không che nhau, các lựa chọn cùng 1 màu giấy.</summary>
        [TestCaseSource(nameof(Sizes))]
        public void Park_buttons_take_the_tap(int w, int h, int top, int bottom)
        {
            Screen.Set(w, h, top, bottom);
            ParkHud hud = ParkHud.Create(null);
            hud.SetFade(0f, 0f, null);
            var log = new List<string>();
            hud.Said += k => log.Add("nói " + k);
            hud.Place += k => log.Add("chỗ " + k);
            hud.Asked += a => log.Add("rủ " + a);
            hud.Answered += y => log.Add(y ? "có" : "không");
            hud.Befriend += () => log.Add("kết bạn");
            hud.Stop += () => log.Add("nghỉ");
            hud.Home += () => log.Add("về");
            void Run()
            {
                UiDump.Run(0.4f);
                Assert.That(UiTap.Faults(), Is.Empty);
            }
            Run();
            for (int i = 0; i < ParkPlan.Phrases.Length; i++)
            {
                hud.TogglePhrases();
                Run();
                Assert.That(UiTap.TapText(ParkPlan.Phrases[i]), ParkPlan.Phrases[i]);
                Assert.That(hud.PanelOpen, Is.False);
            }
            for (int i = 0; i < ParkPlan.SpotNames.Length; i++)
            {
                hud.TogglePlaces();
                Run();
                Assert.That(UiTap.TapText(ParkPlan.SpotNames[i]), ParkPlan.SpotNames[i]);
            }
            Assert.That(log, Is.EqualTo(Enumerable.Range(0, 8).Select(i => "nói " + i).Concat(Enumerable.Range(0, 8).Select(i => "chỗ " + i))));
            log.Clear();
            var card = new ParkCard { Title = "Rủ bé Bơ chơi gì?", Sub = "Bé của Lan", Friend = "Kết bạn với Lan" };
            foreach (MeetAct a in VisitHud.Acts)
            {
                hud.ShowCard(card);
                Run();
                Assert.That(UiTap.TapText(VisitHud.NameOf(a)), a.ToString());
            }
            hud.ShowCard(card);
            Run();
            Assert.That(Object.FindObjectsByType<Image>(FindObjectsSortMode.None).Where(g => g.name == "Face" && (g.transform.parent.name.StartsWith("Ask") || g.transform.parent.name == "Befriend")).Select(g => g.color).Distinct().Count(), Is.EqualTo(1));
            Assert.That(UiTap.TapText("Kết bạn với Lan"));
            Assert.That(log, Is.EqualTo(VisitHud.Acts.Select(a => "rủ " + a).Append("kết bạn")));
            log.Clear();
            hud.Invite("Bé Bơ rủ chơi rượt đuổi", 0.5f);
            Run();
            Assert.That(UiTap.TapText("Chơi luôn"));
            Assert.That(UiTap.TapText("Để sau"));
            hud.Invite(null, 0f);
            hud.Tell("Mochi rượt Bơ", true);
            Run();
            Assert.That(UiTap.TapText("Nghỉ chơi"));
            Assert.That(UiTap.TapText("Về nhà"));
            Assert.That(log, Is.EqualTo(new[] { "có", "không", "nghỉ", "về" }));
        }

        /// <summary>Menu chân mèo giờ có 10 mục: không mục nào đè mục nào.</summary>
        [TestCaseSource(nameof(Sizes))]
        public void Ten_menu_items_do_not_cover_each_other(int w, int h, int top, int bottom)
        {
            Screen.Set(w, h, top, bottom);
            GardenHud hud = GardenHud.Create();
            var hit = new List<int>();
            ActionMenu.Open(hud.MailButton, Enumerable.Range(0, 10).Select(i => new ActionMenu.Item("Mục " + i, UiIcon.Gear, () => hit.Add(i))).ToList());
            UiDump.Run(1.2f);
            Assert.That(UiTap.Faults(), Is.Empty);
            for (int i = 0; i < 10; i++)
            {
                if (!ActionMenu.IsOpen)
                {
                    ActionMenu.Open(hud.MailButton, Enumerable.Range(0, 10).Select(k => new ActionMenu.Item("Mục " + k, UiIcon.Gear, () => hit.Add(k))).ToList());
                    UiDump.Run(1.2f);
                }
                Assert.That(UiTap.TapText("Mục " + i), "Mục " + i);
                UiDump.Run(0.1f);
            }
            Assert.That(hit, Is.EqualTo(Enumerable.Range(0, 10)));
        }
    }
}
