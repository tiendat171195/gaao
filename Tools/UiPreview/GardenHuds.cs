using System;
using System.Collections.Generic;
using System.Linq;
using PawAI.Core.Unity;
using PawAI.Garden.View;
using UnityEngine;
using UnityEngine.UI;

namespace UiPreview
{
    /// <summary>
    /// Giao diện vườn: HUD, menu chân mèo, thẻ chọn, khay món, quầy, trò chuyện, đặt tên, báo, mẹo. App không nằm trong công cụ này nên chữ chép theo
    /// SceneFlow (SceneFlowHud / SceneFlowShop). Ảnh nền: &lt;ra&gt;/3d/vuon.png (chép sẵn 1 ảnh vườn vào đó).
    /// </summary>
    public static partial class Program
    {
        private const string GardenBack = "3d/vuon.png";

        /// <summary>Menu bám nút theo toạ độ màn (canvas Overlay), công cụ này không giả lập được: đặt tay đúng chỗ nút chân mèo.</summary>
        private static void OpenMenu(RectTransform button)
        {
            foreach (Text t in UnityEngine.Object.FindObjectsByType<Text>(FindObjectsSortMode.None))   // gợi ý mấy lần đầu tắt khi menu mở (SceneFlow lo)
                if (t.text.StartsWith("Chạm để chọn")) t.transform.parent.gameObject.SetActive(false);
            ActionMenu.Open(button, new List<ActionMenu.Item>
            {
                new ActionMenu.Item("Cho ăn", UiIcon.Feed, null, true), new ActionMenu.Item("Chơi bóng", UiIcon.Ball, null), new ActionMenu.Item("Trò chuyện", UiIcon.Chat, null),
                new ActionMenu.Item("Ra ngoài", UiIcon.Outing, null), new ActionMenu.Item("Tập & đấu", UiIcon.Train, null), new ActionMenu.Item("Nhật ký", UiIcon.Book, null),
                new ActionMenu.Item("Hòm thư", UiIcon.Mail, null, false, true),
            });
            ActionMenu menu = UnityEngine.Object.FindObjectsByType<ActionMenu>(FindObjectsSortMode.None)[0];
            if (ActionMenu.Look == ActionMenu.MenuLook.Fan) Field<RectTransform>(menu, "_root").anchoredPosition = new Vector2(Screen.CanvasW * 0.5f - 104f, 124f - Screen.CanvasH * 0.5f);
            menu.enabled = false;
        }

        private static void GardenHuds()
        {
            Garden("vuon_hud", h => { });
            foreach (ActionMenu.MenuLook look in new[] { ActionMenu.MenuLook.Fan, ActionMenu.MenuLook.Shelf })
            {
                ActionMenu.Look = look;
                string tag = look == ActionMenu.MenuLook.Fan ? "vuon_menuA" : "vuon_menuB";
                Garden(tag, h => OpenMenu(h.MailButton));
                Garden(tag + "phim", h =>   // phim lúc menu bung ra: 15 hình / giây
                {
                    UiDump.Write(_out, tag + "_f00", GardenBack);
                    OpenMenu(h.MailButton);
                    for (int i = 1; i < 14; i++)
                    {
                        UiDump.Write(_out, tag + "_f" + i.ToString("00"), GardenBack);
                        UiDump.Run(1f / 20f, 1f / 20f);
                    }
                });
            }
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
            Garden("vuon_chat", h => GardenUi.OpenChat("Mochi", () => new[] { "Bạn: Hôm nay con thích gì?", "Mochi: Con thích nằm cạnh hồ sen nghe nước chảy.", "Bạn: Lát nữa mình đi dạo nhé", "Mochi: Đi luôn được không ạ?" }, () => true, t => { }, new[] { "Mochi ơi", "Lại đây", "Ngồi xuống", "Meo meo", "Ngoan quá", "Chơi nhé" }));
            Garden("vuon_ten", h => GardenUi.AskName("Đặt tên cho bé nhé", t => { }));
            Garden("vuon_bao", h =>
            {
                GardenUi.ShowPage("Trang nhật ký của Mochi", "Thứ Sáu 25/12 · trời nắng", "Sáng nay bạn tới sớm hơn mọi hôm. Mình được ăn cá rồi ra bãi cát cào một cái hố thật to, xong lấp lại cho đẹp. Chiều gió mát, mình nằm cạnh hồ sen ngủ quên lúc nào không biết.");
                GardenUi.Tip("Chạm luống có sâu thì bé chạy ra vồ. Tưới đều cây lớn nhanh gấp đôi.");
            });
            Garden("vuon_toast", h => { GardenUi.Toast("+5 bát hạt vào túi · -20 Coin · còn 1230 Coin", 9f); h.SetAi("Đang tải bộ não AI 42%", 0.42f); });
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
