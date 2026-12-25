using System;
using System.Collections.Generic;
using System.Linq;
using PawAI.Core.Unity;
using PawAI.Garden.View;
using UnityEngine;
using UnityEngine.UI;
using PawAI.Pet;

namespace UiPreview
{
    /// <summary>
    /// Giao diện vườn: HUD, menu chân mèo, thẻ chọn, khay món, quầy, trò chuyện, đặt tên, báo, mẹo. App không nằm trong công cụ này nên chữ chép theo
    /// SceneFlow (SceneFlowHud / SceneFlowShop). Ảnh nền: &lt;ra&gt;/3d/vuon.png (chép sẵn 1 ảnh vườn vào đó).
    /// </summary>
    public static partial class Program
    {
        private const string GardenBack = "3d/vuon.png";

        /// <summary>Menu 7 mục như SceneFlowHud.</summary>
        private static void OpenMenu(RectTransform button)
        {
            foreach (Text t in UnityEngine.Object.FindObjectsByType<Text>(FindObjectsSortMode.None))   // gợi ý mấy lần đầu tắt khi menu mở (SceneFlow lo)
                if (t.text.StartsWith("Chạm để chọn")) t.transform.parent.gameObject.SetActive(false);
            ActionMenu.Open(button, new List<ActionMenu.Item>
            {
                new ActionMenu.Item("Cho ăn", UiIcon.Feed, null, true), new ActionMenu.Item("Trò chuyện", UiIcon.Chat, null),
                new ActionMenu.Item("Ra ngoài", UiIcon.Outing, null), new ActionMenu.Item("Tập & đấu", UiIcon.Train, null), new ActionMenu.Item("Nhật ký", UiIcon.Book, null),
                new ActionMenu.Item("Hòm thư", UiIcon.Mail, null, false, true), new ActionMenu.Item("Cài đặt", UiIcon.Gear, null),
            });
        }

        private static void GardenHuds()
        {
            Garden("vuon_hud", h => { });
            Garden("vuon_menu", h => OpenMenu(h.MailButton));
            Garden("vuon_phim", h =>   // phim lúc menu bung ra: 20 hình / giây
            {
                UiDump.Write(_out, "vuon_f00", GardenBack);
                OpenMenu(h.MailButton);
                for (int i = 1; i < 14; i++)
                {
                    UiDump.Write(_out, "vuon_f" + i.ToString("00"), GardenBack);
                    UiDump.Run(1f / 20f, 1f / 20f);
                }
            });
            Garden("vuon_caidat", h =>
            {
                bool day = false;
                GardenUi.ShowSettings("Cài đặt", new List<GardenUi.Setting>
                {
                    new GardenUi.Setting { Label = "Âm thanh", Icon = UiIcon.Sound, Sub = () => "Tiếng bé, vườn, trận đánh", On = () => true },
                    new GardenUi.Setting { Label = "Nhạc nền", Icon = UiIcon.Music, Sub = () => "Đang bật", On = () => true },
                    new GardenUi.Setting { Label = "Ngày đêm theo giờ máy", Icon = UiIcon.Moon, Sub = () => "Vườn luôn sáng như buổi trưa", On = () => day },
                    new GardenUi.Setting { Label = "Nhắc chăm bé", Icon = UiIcon.Bell, Sub = () => "Báo khi bé đói, buồn ngủ, ốm", On = () => true },
                    new GardenUi.Setting { Label = "Góc camera", Icon = UiIcon.Camera, Enabled = false, Sub = () => "Đang ở góc mặc định, dùng 2 ngón để chỉnh" },
                    new GardenUi.Setting { Label = "Bộ não AI của bé", Icon = UiIcon.Sparkle, Sub = () => "Đang bật" },
                    new GardenUi.Setting { Label = "Đổi biệt danh", Icon = UiIcon.Tag, Sub = () => "Minh Khang" },
                    new GardenUi.Setting { Label = "Mã chuyển máy", Icon = UiIcon.Phone, Sub = () => "Lấy mã để mang bé sang máy mới" },
                    new GardenUi.Setting { Label = "Nhập mã chuyển máy", Icon = UiIcon.Down, Sub = () => "Nhận bé từ máy cũ" },
                    new GardenUi.Setting { Label = "Xem lại hướng dẫn", Icon = UiIcon.Info, Sub = () => "Học lại từ đầu, mẹo cũng hiện lại" },
                    new GardenUi.Setting { Label = "Mã DNA của Mochi", Icon = UiIcon.Heart, Sub = () => "PF-7K2M9Q, chạm để copy" },
                }, "Tài khoản: Minh Khang · đã nối máy chủ\nPawAI 0.9.0");
            });
            Garden("vuon_thu", h => GardenUi.ShowChoice("Hòm thư", "Có quà ngày 3/7 cho bạn!\nBạn đã mở game 3 ngày liên tiếp, ngày 7 quà to nhất.", new[] { "Nhận +20 Coin", "Để sau" }, i => { }, null, new[] { UiIcon.Gift, UiIcon.Close }));
            Garden("vuon_quay", h => GardenUi.ShowChoice("Quầy hàng", "Bạn có 1250 Coin\nĐồ ăn trong túi: 4 bát hạt, 2 chén sữa",
                new[] { "Thức ăn · hạt, cá, táo, sữa, pate, cháo", "Pháo hoa & đèn trời · đốt 1 lần cho bé xem", "Thuốc & vitamin · chữa bệnh, thêm sức", "Túi đồ · 3 loại món", "Thôi" },
                i => { }, null, new[] { UiIcon.Kibble, UiIcon.Lantern, UiIcon.Medicine, UiIcon.Bag, UiIcon.Close }));
            Garden("vuon_ke", h => GardenUi.ShowChoice("Thức ăn", "Bạn có 40 Coin · món nào cũng mua theo gói, cất trong túi đồ, cho ăn ở khay chòi ăn\nTúi hết đồ ăn mà hết tiền: khay vẫn có bát cứu đói (2 bát còn lại hôm nay)",
                new[] { "Hạt · 5 bát · 20 Coin · no vừa, rẻ nhất · có 4", "Cá · 3 con · 30 Coin · no lâu, bé thích · có 0", "Táo · 4 quả · 24 Coin · ngọt, vui thêm · có 1", "Sữa · 3 chén · 27 Coin · đỡ khát · có 2", "Pate · 2 hộp · 60 Coin · no và khỏe · có 0 (thiếu Coin)", "Cháo · 2 tô · 45 Coin · dễ ăn lúc ốm · có 0 (thiếu Coin)", "Quay lại" },
                i => { }, new[] { true, true, true, true, false, false, true }, new[] { UiIcon.Kibble, UiIcon.Fish, UiIcon.Apple, UiIcon.Milk, UiIcon.Pate, UiIcon.Porridge, UiIcon.Back }));
            Garden("vuon_hoi", h => GardenUi.ShowChoice("Đèn trời", "Đốt ngay trong vườn cho bé xem?", new[] { "Đốt ngay", "Cất vào túi" }, i => { }, null, new[] { UiIcon.Flame, UiIcon.Bag }));
            Garden("vuon_3chon", h => GardenUi.ShowChoice("Ra ngoài với Mochi", "Trời đang nắng nhẹ, bé khỏe và vui.",
                new[] { "Đi dạo · Đồi Cỏ và Suối", "Săn quái · chương 2, màn 3", "Thôi" }, i => { }));
            Garden("vuon_khay", h => GardenUi.ShowTiles("Khay đồ ăn", "Chọn món đổ vào khay cho Mochi", new[] { "Hạt", "Cá", "Táo", "Sữa" },
                new[] { "Còn 4 bát\nNo vừa", "Hết rồi\nMua ở quầy", "Còn 1 quả\nNgọt, vui thêm", "Còn 2 chén\nĐỡ khát" }, new[] { UiIcon.Bowl, UiIcon.Fish, UiIcon.Apple, UiIcon.Milk }, i => { }, 3, "Bé đang khát"));
            Garden("vuon_choan", h => GardenUi.ShowTiles("Cho bé ăn", "Bé ăn từ tốn, vừa ăn vừa ngó bạn. Bé đang khát: cho uống sữa, hoặc để bé tự ra hồ uống nước.",
                new[] { "Hạt · còn 4", "Cá · hết", "Táo · còn 1", "Sữa · còn 2", "Pate · còn 1", "Dâu tây · còn 4", "Cà rốt · còn 6", "Việt quất · còn 8", "Bí ngô · còn 3" },
                new[] { "No vừa", "No lâu, bé thích", "Ngọt, vui thêm", "Đỡ khát", "No và khỏe", "Ngọt lịm: bé vui hẳn", "Giòn rụm: bé khỏe khoắn (+năng lượng)", "Bé nhanh nhẹn (tập Tốc độ)", "No lâu, tăng hẳn 1% Máu và Công (đã +3%)" },
                new[] { UiIcon.Kibble, UiIcon.Fish, UiIcon.Apple, UiIcon.Milk, UiIcon.Pate, UiIcon.Strawberry, UiIcon.Carrot, UiIcon.Blueberry, UiIcon.Pumpkin }, i => { }, 3, "Bé đang khát", 5, "Trong giỏ quả"));
            Garden("vuon_luong", h => GardenUi.ShowCrop("Bí ngô · luống 1", UiIcon.Pumpkin, 0.62f, new[] { 0f, 0.08f, 0.22f, 0.4f, 0.58f, 0.78f, 1f }, new[] { "Hạt", "Mầm", "Cây con", "Cây lớn", "Hoa", "Quả non", "Chín" },
                "Đang ra hoa · ngày 5/7", "Chăm đều thì chín sau 2 ngày 16 giờ", 0.7f, "Đất còn ẩm 5 giờ 36 phút nữa", "Đất khô thì cây gần như ngừng lớn. Chín được 3 quả: no lâu, tăng hẳn 1% Máu và Công."));
            Garden("vuon_chat", h => GardenUi.OpenChat("Mochi", () => new[] { "Bạn: Hôm nay con thích gì?", "Mochi: Con thích nằm cạnh hồ sen nghe nước chảy.", "Bạn: Lát nữa mình đi dạo nhé", "Mochi: Đi luôn được không ạ?" }, () => true, t => { }, new[] { "Mochi ơi", "Lại đây", "Ngồi xuống", "Meo meo", "Ngoan quá", "Chơi nhé" }));
            Garden("vuon_ten", h => GardenUi.AskName("Đặt tên cho bé nhé", t => { }));
            Garden("vuon_bao", h =>
            {
                GardenUi.ShowPage("Trang nhật ký của Mochi", "Thứ Sáu 25/12 · trời nắng", "Sáng nay bạn tới sớm hơn mọi hôm. Mình được ăn cá rồi ra bãi cát cào một cái hố thật to, xong lấp lại cho đẹp. Chiều gió mát, mình nằm cạnh hồ sen ngủ quên lúc nào không biết.");
                GardenUi.Tip("Chạm luống có sâu thì bé chạy ra vồ. Thấy giọt nước là luống đang khát.");
            });
            Garden("vuon_toast", h => { GardenUi.Toast("+5 bát hạt vào túi · -20 Coin · còn 1230 Coin", 9f); h.SetAi("Đang tải bộ não AI 42%", 0.42f); });
            string[] tabs = { "Tình thân", "Chỉ số", "Nhật ký", "Thói quen" };
            var sun = new List<DiaryStamp>
            {
                new DiaryStamp { Mark = (int)DiaryMark.Fed, Count = 2 }, new DiaryStamp { Mark = (int)DiaryMark.Cuddle, Count = 1 }, new DiaryStamp { Mark = (int)DiaryMark.Bath, Count = 1 },
                new DiaryStamp { Mark = (int)DiaryMark.Walk, Count = 1 }, new DiaryStamp { Mark = (int)DiaryMark.Win, Count = 1 },
            };
            Garden("vuon_so", h => GardenUi.ShowBook("Sổ tay của Mochi", "Mèo hệ Lửa · Thiếu niên · 5 ngày tuổi", 0.55f, tabs, 0, new List<BookRow>
            {
                BookRow.Head("Bé thích gì"), BookRow.Line("Món khoái: cá · đồ chơi khoái: quả bóng"),
                new BookRow { Text = "Thân cấp 4 · còn 60 tim nữa lên cấp 5", Fill = 0.55f }, new BookRow { Text = "Bưu thiếp đi dạo · 3 tấm", Button = "Xem", Pressed = () => { } },
                BookRow.Head("Kỷ niệm"), BookRow.Picture(sun, 1), BookRow.Line("Cấp 6 · bé tự ra đón bạn ở cổng vườn", true), BookRow.Line("Cấp 7 · bé ngậm quà về cho bạn", true),
            }, i => { }));
            Garden("vuon_buuthiep", h => GardenUi.ShowPostcards("Mochi", new List<PawAI.Core.WalkPostcard> { new PawAI.Core.WalkPostcard { Day = "2026-12-25", Hour = 16, Moment = 0, Keepsake = 0, Caption = "Suối hôm nay hát nhỏ xíu, mình nghe hết luôn." }, new PawAI.Core.WalkPostcard { Day = "2026-12-24" } }, 0, f => null));
            Garden("vuon_ve", h => GardenUi.ShowDrawPad("Luyện ấn: Vồ", "Vẽ một nét chữ Z, từ trái sang phải rồi kéo chéo xuống.", new List<Vector2> { new Vector2(0.2f, 0.8f), new Vector2(0.8f, 0.8f), new Vector2(0.2f, 0.2f), new Vector2(0.8f, 0.2f) }, d => default, new[] { "Chiêu khác", "Xong" }, i => { }));
            Garden("vuon_hoc", h => GardenUi.ShowLesson("Dạy trò: Ngồi", "Vuốt theo mũi tên, đúng 3 lần là bé nhớ.", new[] { "↑", "→", "↓" }, new[] { "Nghỉ" }, i => { }).SetStatus("Vuốt lên nào!"));
            Garden("vuon_hd", h =>
            {
                var bus = new PawAI.Core.EventBus();
                var save = new PawAI.Core.InMemorySaveService(new PawAI.Core.NewtonsoftSerializer());
                var pets = new PetService(new PawAI.Core.ManualTimeProvider(new DateTime(2026, 12, 25, 8, 0, 0, DateTimeKind.Utc)), new PawAI.Core.SeededRandom(3), save, bus, PawAI.Core.GameConfig.CreateDefault());
                pets.LoadOrCreate("Mochi");
                var tut = new PawAI.Garden.TutorialService(new PawAI.Core.SettingsService(save, bus), pets, bus);
                tut.Start();
                TutorialView.Create(tut, null, h, pets, () => true);
                for (int i = 0; i < 4 && tut.Step != PawAI.Garden.TutorialStep.Pet; i++)
                {
                    UiDump.Run(0.1f);
                    if (tut.Card.WaitFor.HasValue) tut.Signal(tut.Card.WaitFor.Value);
                    else tut.Next();
                    GardenUi.Close();
                }
            });
            Garden("vuon_tranh", h => GardenUi.ShowPicturePage("Trang nhật ký của Mochi", "Thứ Sáu 25/12 · trời nắng", sun, 1));
            Garden("vuon_cho", h => GardenUi.ShowLive("Đang tải bộ não AI", () => "Mochi sắp biết nói chuyện.\n231 / 550 MB", new[] { "Tải ngầm", "Dừng tải" }, i => { }));
        }

        private static void Garden(string name, Action<GardenHud> act)
        {
            if (!Want(name)) return;
            GardenUi.Close();
            GardenUi.ClearNotices();
            foreach (GameObject g in GameObject.Roots.ToArray())
                if (g.name != "Main Camera" && g.name != "Sun") UnityEngine.Object.Destroy(g);
            Screen.Set(1080, 1920, 0, 0);
            GardenHud hud = GardenHud.Create();
            hud.SetPet("Mochi", "lớn tiếp sau 1 ngày 4 giờ");
            hud.SetGrowth(0.62f);
            hud.SetCoins(1250);
            hud.SetChat(true);
            hud.SetMailBadge(true);
            UiDump.Run(0.5f);
            act(hud);
            UiDump.Run(1.2f);
            UiDump.Write(_out, name, GardenBack);
        }
    }
}

namespace PawAI.Garden.View
{
    /// <summary>Bản giả đủ cho TutorialView: không có vườn thật, chỉ xem thẻ lời dẫn.</summary>
    public sealed class GardenScene : MonoBehaviour
    {
        public Camera Camera => null;
        public bool InOpeningHatch => true;
        public Vector3? AnchorOf(PawAI.Garden.TutorialTarget t) => null;
        public void FocusOn(Vector3? at) { }
        public void BeginOpeningHatch(Action tap, Action done) { }
        public void EndOpeningHatch() { }
    }
}

namespace UnityEngine
{
    /// <summary>Bản giả: nhớ trong lúc chạy.</summary>
    public static class PlayerPrefs
    {
        private static readonly System.Collections.Generic.Dictionary<string, int> Ints = new System.Collections.Generic.Dictionary<string, int>();
        public static int GetInt(string key, int otherwise = 0) => Ints.TryGetValue(key, out int v) ? v : otherwise;
        public static void SetInt(string key, int value) => Ints[key] = value;
    }
}
