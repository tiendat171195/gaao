using System;
using System.Collections.Generic;
using System.Linq;
using PawAI.Core.Unity;
using PawAI.Garden;
using PawAI.Garden.View;
using PetDoing = PawAI.Garden.PetDoing;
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

        /// <summary>Menu 10 mục như SceneFlowHud.</summary>
        private static void OpenMenu(RectTransform button)
        {
            foreach (Text t in UnityEngine.Object.FindObjectsByType<Text>(FindObjectsSortMode.None))   // gợi ý mấy lần đầu tắt khi menu mở (SceneFlow lo)
                if (t.text.StartsWith("Chạm để chọn")) t.transform.parent.gameObject.SetActive(false);
            ActionMenu.Open(button, new List<ActionMenu.Item>
            {
                new ActionMenu.Item("Cho ăn", UiIcon.Feed, null, "Đang đói"), new ActionMenu.Item("Trò chuyện", UiIcon.Chat, null),
                new ActionMenu.Item("Ra ngoài", UiIcon.Outing, null), new ActionMenu.Item("Đấu trường", UiIcon.Sword, null), new ActionMenu.Item("Bạn bè", UiIcon.Heart, null, null, true), new ActionMenu.Item("Nhật ký", UiIcon.Book, null), new ActionMenu.Item("Album", UiIcon.Camera, null),
                new ActionMenu.Item("Battle pass", UiIcon.Pass, null, null, true), new ActionMenu.Item("Hòm thư", UiIcon.Mail, null, null, true), new ActionMenu.Item("Cài đặt", UiIcon.Gear, null),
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
                    new GardenUi.Setting { Label = "Bạn xin qua chơi", Icon = UiIcon.Mail, Sub = () => "Báo lúc cổng đóng, game đang tắt", On = () => true },
                    new GardenUi.Setting { Label = "Lưu ảnh đi dạo ra máy", Icon = UiIcon.Camera, Sub = () => "Vào album game và thư viện ảnh", On = () => true },
                    new GardenUi.Setting { Label = "Góc camera", Icon = UiIcon.Camera, Enabled = false, Sub = () => "Đang ở góc mặc định, dùng 2 ngón để chỉnh" },
                    new GardenUi.Setting { Label = "Bộ não AI của bé", Icon = UiIcon.Sparkle, Sub = () => "Đang bật" },
                    new GardenUi.Setting { Label = "Đổi biệt danh", Icon = UiIcon.Tag, Sub = () => "Minh Khang" },
                    new GardenUi.Setting { Label = "Mã chuyển máy", Icon = UiIcon.Phone, Sub = () => "Lấy mã để mang bé sang máy mới" },
                    new GardenUi.Setting { Label = "Nhập mã chuyển máy", Icon = UiIcon.Down, Sub = () => "Nhận bé từ máy cũ" },
                    new GardenUi.Setting { Label = "Xem lại hướng dẫn", Icon = UiIcon.Info, Sub = () => "Học lại từ đầu, mẹo cũng hiện lại" },
                    new GardenUi.Setting { Label = "Mã DNA của Mochi", Icon = UiIcon.Heart, Sub = () => "PF-7K2M9Q, chạm để copy" },
                }, "Tài khoản: Minh Khang · đã nối máy chủ\nPawAI 0.9.0");
            });
            GardenUi.GridTile T(string name, string sub, UiIcon icon, string price = null, string locked = null, string pic = null) => new GardenUi.GridTile { Name = name, Sub = sub, Icon = icon, Price = price, Locked = locked, Picture = pic };
            Garden("vuon_ra", h => GardenUi.ShowGrid("Ra ngoài chơi", null, new[] { T("Đi dạo", "Thong thả cùng bé", UiIcon.Outing, pic: "walk"), T("Săn quái", "★ 12/54", UiIcon.Sword, pic: "hunt"), T("Công viên", "Gặp các bé khác", UiIcon.Leaf, pic: "park") }, GardenUi.GridKind.Picture, i => { }, UiIcon.Outing));
            Garden("vuon_quay", h => GardenUi.ShowGrid("Quầy hàng", "Bạn có 1250 Coin\nĐồ ăn trong túi: 4 bát hạt, 2 chén sữa", new[] { T("Thức ăn", "Hạt, cá, táo, sữa, pate, cháo", UiIcon.Kibble), T("Pháo hoa, đèn trời", "Đốt 1 lần cho bé xem", UiIcon.Lantern),
                T("Thuốc, vitamin", "Chữa bệnh, thêm sức", UiIcon.Medicine), T("Túi đồ", "Đang có 3 loại món", UiIcon.Bag), T("Đá chọn hệ", "5 viên cho 5 hệ, dùng 1 lần", UiIcon.Stone), T("Ngọc Mắt Mèo", "Đang có 0", UiIcon.Gem) }, GardenUi.GridKind.Icon, i => { }));
            Garden("vuon_ke", h => GardenUi.ShowGrid("Thức ăn", "Bạn có 35 Coin · mua về cất trong túi, cho ăn ở khay chòi ăn", new[] { T("Hạt", "5 bát · có 4\nBữa chính rẻ, no lâu, ăn xong hay khát", UiIcon.Kibble, "50", "50 Coin · thiếu 15"), T("Táo", "4 quả · có 1\nNhẹ bụng, thêm sức, đỡ khát", UiIcon.Apple, "32"),
                T("Sữa", "4 chén · có 2\nHết khát, vui, lưng lửng bụng", UiIcon.Milk, "34"), T("Cá", "3 con\nBé mê, vui nhiều, hơi khát", UiIcon.Fish, "40", "40 Coin · thiếu 5"), T("Pate", "3 hộp\nBữa sang: no nhất, vui nhất", UiIcon.Pate, "45", "45 Coin · thiếu 10"),
                T("Cháo", "3 bát\nBé ốm chỉ ăn được cháo (1 việc chăm kỹ)", UiIcon.Porridge, "27") }, GardenUi.GridKind.Goods, i => { }, UiIcon.Kibble));
            Garden("vuon_phao", h => GardenUi.ShowGrid("Đồ chơi 1 lần", "Bạn có 1250 Coin · đốt 1 lần là hết\nBé gan thì ngồi ngắm, bé nhát có khi núp sau cây, chui bụi hay trốn vào góc. Xem nhiều lần bé quen dần", new[] { T("Pháo hoa nhỏ", "1 hộp\n3 quả pháo hoa. Bé ngắm say mê, hoặc sợ núp đi", UiIcon.Firework, "45"),
                T("Pháo hoa lớn", "1 hộp · có 1\n8 quả nổ to rực trời. Bé nhát dễ sợ trốn hơn", UiIcon.Firework, "100"), T("Đèn trời", "1 chiếc\nGhi điều ước rồi thả bay lên trời (vui)", UiIcon.Lantern, "35") }, GardenUi.GridKind.Goods, i => { }, UiIcon.Lantern));
            Garden("vuon_tui", h => GardenUi.ShowGrid("Túi đồ", "Đồ ăn: 4 bát hạt, 2 chén sữa (cho ăn ở khay chòi ăn)", new[] { T("Pháo hoa lớn", "Còn 1 hộp\nChạm để đốt", UiIcon.Firework), T("Vitamin", "", UiIcon.Vitamin, null, "Còn 2 viên · hôm nay uống rồi"), T("Đá Lửa", "Còn 1 viên · dùng 1 lần\nDùng lúc bé lên Adult", UiIcon.StoneFire), T("Mua thêm", "Ra quầy hàng", UiIcon.Coin) }, GardenUi.GridKind.Icon, i => { }, UiIcon.Bag));
            Garden("vuon_hoi", h => GardenUi.ShowChoice("Đèn trời", "Ghi điều ước rồi thả đèn ngay bây giờ?", new[] { "Ghi điều ước", "Cất vào túi" }, i => { }, null, new[] { UiIcon.Flame, UiIcon.Bag }));
            Garden("vuon_san", h => GardenUi.ShowChoice("Thám hiểm", "Săn quái rừng theo từng đợt · tổng ★ 12/54 · năng lượng bé 80/100 (mỗi lần săn tốn 10)\nThắng = 1 sao · còn ≥ 40% máu = 2 sao · ≥ 70% = 3 sao. Hạ trùm để mở chương sau.",
                new[] { "Đánh tiếp: 1-3 Nấm Con · vừa sức", "1. Rừng Nấm · ★ 12/18", "2. Hồ Sương · ★ 0/18 (khóa)", "3. Đồi Đá Cổ · ★ 0/18 (khóa)", "Sổ tay quái rừng · đã gặp 4 loài", "Thôi" }, i => { }, new[] { true, true, false, false, true, true }, new[] { UiIcon.Sword, UiIcon.Pin, UiIcon.Pin, UiIcon.Pin, UiIcon.Book, UiIcon.Close }));
            Garden("vuon_khay", h => GardenUi.ShowTiles("Khay đồ ăn", "Chọn món đổ vào khay cho Mochi", new[] { "Hạt", "Cá", "Táo", "Sữa" },
                new[] { "Còn 4 bát\nNo vừa", "Hết rồi\nMua ở quầy", "Còn 1 quả\nNgọt, vui thêm", "Còn 2 chén\nĐỡ khát" }, new[] { UiIcon.Bowl, UiIcon.Fish, UiIcon.Apple, UiIcon.Milk }, i => { }, 3, "Bé đang khát"));
            Garden("vuon_choan", h => GardenUi.ShowTiles("Cho bé ăn", "Bé ăn từ tốn, vừa ăn vừa ngó bạn. Bé đang khát: cho uống sữa, hoặc để bé tự ra hồ uống nước.",
                new[] { "Hạt · còn 4", "Cá · hết", "Táo · còn 1", "Sữa · còn 2", "Pate · còn 1", "Dâu tây · còn 4", "Cà rốt · còn 6", "Việt quất · còn 8", "Bí ngô · còn 3" },
                new[] { "No vừa", "No lâu, bé thích", "Ngọt, vui thêm", "Đỡ khát", "No và khỏe", "Ngọt lịm: bé vui hẳn", "Giòn rụm: bé khỏe khoắn (+năng lượng)", "Bé nhanh nhẹn (tập Tốc độ)", "No lâu, tăng hẳn 1% Máu và Công (đã +3%)" },
                new[] { UiIcon.Kibble, UiIcon.Fish, UiIcon.Apple, UiIcon.Milk, UiIcon.Pate, UiIcon.Strawberry, UiIcon.Carrot, UiIcon.Blueberry, UiIcon.Pumpkin }, i => { }, 3, "Bé đang khát", 5, "Trong giỏ quả"));
            Garden("vuon_luong", h => GardenUi.ShowCrop("Bí ngô · luống 1", UiIcon.Pumpkin, "Đất còn ẩm 5 giờ 36 phút, tới 19:35", 0.7f));
            // bong bóng trên đầu bé (28/12): điều bé mong, câu bé nói
            Garden("vuon_nghi", h => Talk(new Vector2(545f, 800f)).ShowWish(new WishState { Kind = WishKind.Fruit, Value = 0 }));
            Garden("vuon_noi", h => Talk(new Vector2(545f, 800f)).Say("Con muốn ra ao sen chơi với bạn", 60f));
            Thoughts();   // G104: cùng 1 lúc, 2 bé nuôi khác nhau; 5 giai đoạn; đang nghĩ / phân vân / câu đầu tiên
            Garden("vuon_chat", h => GardenUi.OpenChat("Mochi", () => new[] { "Bạn: Hôm nay con thích gì?", "Mochi: Con thích nằm cạnh hồ sen nghe nước chảy.", "Bạn: Lát nữa mình đi dạo nhé", "Mochi: Đi luôn được không ạ?" }, () => true, t => { }, new[] { "Mochi ơi", "Lại đây", "Ngồi xuống", "Meo meo", "Ngoan quá", "Chơi nhé" }));
            Garden("vuon_ten", h => GardenUi.AskName("Đặt tên cho bé nhé", t => { }));
            Garden("vuon_uoc", h =>
            {
                GardenUi.AskWish(t => { });
                foreach (InputField f in UnityEngine.Object.FindObjectsByType<InputField>(FindObjectsSortMode.None))
                {
                    f.placeholder.gameObject.SetActive(false);
                    f.text = "Mong bé Mochi luôn khỏe mạnh và cả nhà bình an";
                }
            });
            // đá chọn hệ (26/12): hỏi lúc sắp lên Adult → chọn hệ → xác nhận, và 2 cách mua
            Func<AdultForm, string> form = f => SpeciesForms.DisplayName(null, EvolutionStage.Adult, f);
            const string stonePrice = "1.500 Coin hoặc 50 Ngọc";
            Func<AdultForm, int> two = f => f == AdultForm.Fire || f == AdultForm.Shadow ? 1 : 0;
            Action<GardenHud> ready = h => { h.SetPet("Mochi", "Teen · chạm bé để lớn!"); h.SetGrowth(1f); };
            Garden("vuon_da_hoi", h => { ready(h); StoneCards.Ask("Mochi", i => { }); });
            Garden("vuon_da_mua", h => { ready(h); StoneCards.Buy(AdultForm.Fire, form(AdultForm.Fire), 1250, 0, 0, 1500, 50, "Thiếu 250 Coin", null, false, i => { }); });
            Garden("vuon_da_muaxong", h => StoneCards.Buy(AdultForm.Light, form(AdultForm.Light), 2650, 60, 1, 1500, 50, null, null, true, i => { }));
            var packs = new[] { new GemPack { Gems = 50, Price = "49.000 ₫" }, new GemPack { Gems = 110, Price = "99.000 ₫" }, new GemPack { Gems = 240, Price = "199.000 ₫" } };
            Garden("vuon_ngoc", h => { ready(h); GemCards.Packs(0, packs, null, false, i => { }); });
            Garden("vuon_ngoc_khoa", h => GemCards.Packs(60, packs, "Cần nối máy chủ", true, i => { }));
            Garden("vuon_da_chon", h => { ready(h); StoneCards.Pick("Mochi", two, 0, form, f => { }); });
            Garden("vuon_da_qua", h => StoneCards.Gift(two, f => { }));
            Garden("vuon_da_ke", h => StoneCards.Shelf(1250, 60, two, stonePrice, false, f => { }));
            Garden("vuon_da_xacnhan", h => { ready(h); StoneCards.Confirm("Mochi", AdultForm.Fire, form(AdultForm.Fire), ok => { }); });
            // phim đá xoay (GDD G89): DA_FPS hình / giây, DA_SEC giây, mỗi thẻ 1 phim
            void Film(string name, Action<GardenHud> act) => Garden(name, h =>
            {
                int fps = int.Parse(Environment.GetEnvironmentVariable("DA_FPS") ?? "15"), n = (int)(fps * float.Parse(Environment.GetEnvironmentVariable("DA_SEC") ?? "4", System.Globalization.CultureInfo.InvariantCulture));
                act(h);
                for (int i = 0; i < n; i++)
                {
                    UiDump.Run(1f / fps, 1f / fps);
                    UiDump.Write(_out, name + "_f" + i.ToString("000"), GardenBack);
                }
            });
            if (_only.Any(o => o.StartsWith("phim_da")))
            {
                Film("phim_da_hoi", h => { ready(h); StoneCards.Ask("Mochi", i => { }); });
                Film("phim_da_chon", h => { ready(h); StoneCards.Pick("Mochi", two, 0, form, f => { }); });
                Film("phim_da_mua", h => { ready(h); StoneCards.Buy(AdultForm.Water, form(AdultForm.Water), 1650, 60, 0, 1500, 50, null, null, false, i => { }); });
                GardenUi.GridTile G(string name, string sub, UiIcon icon, string price, string locked = null) => new GardenUi.GridTile { Name = name, Sub = sub, Icon = icon, Price = price, Locked = locked };
                Film("phim_da_quay", h => GardenUi.ShowGrid("Quầy hàng", "Bạn có 1250 Coin\nĐồ ăn trong túi: 4 bát hạt, 2 chén sữa", new[]
                {
                    T("Thức ăn", "Hạt, cá, táo, sữa, pate, cháo", UiIcon.Kibble), T("Pháo hoa, đèn trời", "Đốt 1 lần cho bé xem", UiIcon.Lantern), T("Thuốc, vitamin", "Chữa bệnh, thêm sức", UiIcon.Medicine),
                    T("Túi đồ", "Đang có 3 loại món", UiIcon.Bag), T("Đá chọn hệ", "5 viên cho 5 hệ, dùng 1 lần", UiIcon.Stone), T("Ngọc Mắt Mèo", "Đang có 60", UiIcon.Gem),
                }, GardenUi.GridKind.Icon, i => { }, UiIcon.Bag));
                Film("phim_da_an", h => GardenUi.ShowGrid("Thức ăn", "Bạn có 42 Coin · mua về cất trong túi, cho ăn ở khay chòi ăn", new[]
                {
                    G("Hạt", "5 bát · có 4\nBữa chính rẻ, no lâu, ăn xong hay khát", UiIcon.Kibble, "50", "50 Coin · thiếu 8"), G("Táo", "4 quả\nNhẹ bụng, thêm sức, đỡ khát", UiIcon.Apple, "32"),
                    G("Sữa", "4 chén · có 2\nHết khát, vui, lưng lửng bụng", UiIcon.Milk, "34"), G("Cá", "3 con\nBé mê, vui nhiều, hơi khát", UiIcon.Fish, "40"),
                    G("Pate", "3 hộp\nBữa sang: no nhất, vui nhất", UiIcon.Pate, "45", "45 Coin · thiếu 3"), G("Cháo", "3 bát\nBé ốm chỉ ăn được cháo", UiIcon.Porridge, "27"),
                }, GardenUi.GridKind.Goods, i => { }, UiIcon.Kibble));
                Film("phim_da_phao", h => GardenUi.ShowGrid("Pháo hoa, đèn trời", "Bạn có 1250 Coin · đốt 1 lần là hết", new[]
                {
                    G("Pháo hoa nhỏ", "1 hộp\n3 quả pháo hoa. Bé ngắm say mê", UiIcon.FireworkSmall, "45"), G("Pháo hoa lớn", "1 hộp\n8 quả nổ to rực trời", UiIcon.Firework, "100"), G("Đèn trời", "1 chiếc\nGhi điều ước rồi thả bay", UiIcon.Lantern, "35"),
                    G("Thuốc đặc trị", "1 lọ\nChữa cả Ốm lẫn Nguy kịch", UiIcon.StrongMedicine, "120"), G("Vitamin", "3 viên\n+năng lượng, +vui", UiIcon.Vitamin, "42"), G("Nước tăng lực", "1 chai\n+năng lượng nhiều", UiIcon.Energy, "28"),
                }, GardenUi.GridKind.Goods, i => { }, UiIcon.Lantern));
                Film("phim_da_soi", h =>   // soi 5 viên cỡ lớn
                {
                    Transform c = GardenUi.GemBench();
                    for (int i = 0; i < 5; i++) GemSpin.Single(c, EvolutionRules.Forms[i], 250f, new Vector2(0.5f, 0.5f), new Vector2(i % 2 == 0 ? -250f : 250f, 640f - i / 2 * 420f), true);
                    GemSpin.CatEye(c, 250f, new Vector2(0.5f, 0.5f), new Vector2(-250f, -620f));
                    GemSpin.Ring(c, 170f, 200f, new Vector2(0.5f, 0.5f), new Vector2(250f, -200f), true);
                });
            }
            Garden("vuon_uoctrong", h => GardenUi.AskWish(t => { }));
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
                new BookRow { Text = "Thân cấp 4 · còn 60 tim nữa lên cấp 5", Fill = 0.55f }, new BookRow { Text = "Ảnh và bưu thiếp nằm trong album", Button = "Album", Pressed = () => { } },
                BookRow.Head("Kỷ niệm"), BookRow.Picture(sun, 1), BookRow.Line("Cấp 6 · bé tự ra đón bạn ở cổng vườn", true), BookRow.Line("Cấp 7 · bé ngậm quà về cho bạn", true),
            }, i => { }));
            AlbumHuds();
            Garden("vuon_hoc", h => GardenUi.ShowLesson("Dạy trò: Ngồi", "Vuốt theo mũi tên, đúng 3 lần là bé nhớ.", new[] { "↑", "→", "↓" }, new[] { "Nghỉ" }, i => { }).SetStatus("Vuốt lên nào!"));
            Garden("vuon_hd", h => Lesson(h, PawAI.Garden.TutorialStep.Pet));
            Garden("vuon_hd_an_nhac", h => Lesson(h, PawAI.Garden.TutorialStep.Feed));
            Garden("vuon_hd_an_cho", h => Lesson(h, PawAI.Garden.TutorialStep.Feed, PetDoing.Eating));
            Garden("vuon_hd_an_xong", h => Lesson(h, PawAI.Garden.TutorialStep.Feed, PetDoing.Eating, 5f, PetDoing.Free));
            Garden("vuon_hd_lau", h => Lesson(h, PawAI.Garden.TutorialStep.Bathe, PetDoing.TowelWait));
            Garden("vuon_hd_tiep", h => Lesson(h, PawAI.Garden.TutorialStep.Feed, PetDoing.MealLeft, 14f, PetDoing.MealLeft));
            Garden("vuon_hd_ngu", h => Lesson(h, PawAI.Garden.TutorialStep.Feed, PetDoing.Asleep, 0f, PetDoing.Asleep, false));
            Garden("vuon_tranh", h => GardenUi.ShowPicturePage("Trang nhật ký của Mochi", "Thứ Sáu 25/12 · trời nắng", sun, 1));
            Garden("vuon_cho", h => GardenUi.ShowLive("Đang tải bộ não AI", () => "Mochi sắp biết nói chuyện.\n231 / 550 MB", new[] { "Tải ngầm", "Dừng tải" }, i => { }));
        }

        /// <summary>Thẻ hướng dẫn ở đầu bước `step`; có `doing` thì người chơi đã làm và bé đang làm việc đó `seconds` giây, rồi chuyển sang `then`.</summary>
        private static void Lesson(GardenHud h, PawAI.Garden.TutorialStep step, PetDoing doing = PetDoing.Free, float seconds = 0f, PetDoing? then = null, bool act = true)
        {
            var bus = new PawAI.Core.EventBus();
            var save = new PawAI.Core.InMemorySaveService(new PawAI.Core.NewtonsoftSerializer());
            var pets = new PetService(new PawAI.Core.ManualTimeProvider(new DateTime(2026, 12, 25, 8, 0, 0, DateTimeKind.Utc)), new PawAI.Core.SeededRandom(3), save, bus, PawAI.Core.GameConfig.CreateDefault());
            pets.LoadOrCreate("Mochi");
            PetDoing now = PetDoing.Free;
            var tut = new PawAI.Garden.TutorialService(new PawAI.Core.SettingsService(save, bus), pets, bus) { PetNow = () => now };
            tut.Start();
            TutorialView.Create(tut, null, h, pets, () => true);
            for (int i = 0; i < 400; i++)
            {
                UiDump.Run(0.1f);
                GardenUi.Close();
                if (tut.Phase != PawAI.Garden.TutorialPhase.Ask) continue;
                if (tut.Step == step) break;
                if (tut.Card.WaitFor.HasValue) tut.Signal(tut.Card.WaitFor.Value);
                else tut.Next();
            }
            UiDump.Run(0.5f);
            now = doing;
            if (doing == PetDoing.Free) return;
            if (act) tut.Signal(tut.Card.WaitFor.Value);
            UiDump.Run(0.1f + seconds);
            if (then.HasValue) now = then.Value;
        }

        /// <summary>Bong bóng của 1 bé có đầu nằm ở điểm ảnh `px` trên màn hình (bản giả đặt gốc canvas ở giữa màn hình, Unity thật ở góc dưới trái: trừ nửa màn hình).</summary>
        /// <summary>
        /// Mây suy nghĩ (G104). Hình trong mây lấy từ não thật nuôi bằng ThoughtDemo; câu chữ chỉ là ví dụ (máy này không chạy được LLM).
        /// Ảnh nền riêng: 3d/be_a.png, be_b.png (bé lớn), be_0.png (bé con); bé đứng giữa ảnh, đỉnh đầu đặt ở Head (tính từ dưới lên).
        /// </summary>
        private static void Thoughts()
        {
            var utc = new DateTime(2027, 1, 2, 19, 0, 0, DateTimeKind.Utc);
            BrainData Brain(DemoLife life)
            {
                BrainData b = BrainRules.NewBrain(new HiddenGenes { Seed = 5, Personality = Personality.Calm });
                BrainRules.Fix(b);
                ThoughtDemo.Raise(b, life, utc, u => u);
                return b;
            }
            ThoughtContext Ctx(BrainData b) => new ThoughtContext
            {
                Recall = b.Recall, Traits = b.Traits, Utc = utc,
                Now = new DriveContext { Hour = 19, Energy = 80f, Satiety = 80f, SinceMealMin = -1, SinceBathMin = -1, SincePlayMin = -1 },
            };
            PetThought Want(BrainData b, PetDrive d, int stage, string words) => new PetThought
            {
                Key = "drive:" + d, Pics = ThoughtRules.Chain(d, ThoughtRules.Explain(d, Ctx(b)), stage), Words = words,
            };
            BrainData water = Brain(DemoLife.WaterBuddy), night = Brain(DemoLife.NightLoner);
            Color teal = PawAI.Core.Unity.Prim.Hex(CoatLook.EyeHex[0]), amber = PawAI.Core.Unity.Prim.Hex(CoatLook.EyeHex[1]);
            void Shot(string name, string back, Color eye, Personality p, PetThought t, bool busy, float time = 0.9f) => Garden(name, h =>
            {
                PetTalkView v = Talk(back == "be_a" ? new Vector2(570f, 938f) : back == "be_b" ? new Vector2(522f, 936f) : new Vector2(556f, 868f));
                v.Nature(eye, p);
                v.Think(t, busy);
                v.Cloud.RevealForPreview(time);
            }, "3d/" + back + ".png");
            Shot("nghi_toi_a", "be_a", teal, Personality.Playful, Want(water, PetDrive.VisitPond, 3, "Tối nào con cũng ra hồ, nhớ bữa mẹ tắm cho con ghê"), false);
            Shot("nghi_toi_b", "be_b", amber, Personality.Proud, Want(night, PetDrive.Prowl, 3, "Trời tối em mới tỉnh, để em đi rình một vòng nha anh"), false);
            Shot("nghi_tam_a", "be_a", teal, Personality.Playful, Say(ThoughtRules.Feel(Stimulus.Bathed, 0.9f, RecallRules.Bond(water.Recall, "act:bath"), 3), "Nước mát quá, tắm nữa đi mẹ"), false);
            Shot("nghi_tam_b", "be_b", amber, Personality.Proud, Say(ThoughtRules.Feel(Stimulus.Bathed, -0.8f, RecallRules.Bond(night.Recall, "act:bath"), 3), "Lại ướt hết lông, em giận anh thiệt đó"), false);
            var choose = new PetThought { Key = "ponder" };
            choose.Options.AddRange(new[] { ThoughtRules.PicOf(PetDrive.VisitPond), ThoughtRules.PicOf(PetDrive.WatchPlayer), ThoughtRules.PicOf(PetDrive.VisitFarm) });
            Shot("nghi_phanvan", "be_a", teal, Personality.Playful, choose, true);
            Shot("nghi_chon", "be_a", teal, Personality.Playful, new PetThought { Key = "ponder", Options = choose.Options, Pick = 1, Words = "Hồ nước để mai, giờ con muốn ngồi cạnh mẹ" }, false);
            Shot("nghi_baby", "be_0", teal, Personality.Playful, new PetThought { Key = "first", First = true, Pics = { ThoughtPic.Owner }, Words = "Mẹ ơi" }, false);
            Shot("nghi_hinh", "be_a", teal, Personality.Playful, Want(water, PetDrive.VisitPond, 3, null), false);
        }

        private static PetThought Say(PetThought t, string words)
        {
            t.Words = words;
            return t;
        }

        public static PetTalkView Talk(Vector2 px)
        {
            PetTalkView v = PetTalkView.Create(null);
            v.BindAvatar(HeadOnly.At(Camera.main.ScreenPointToRay(new Vector3(px.x - 540f, px.y - 960f, 0f)).GetPoint(12.5f)));
            return v;
        }

        /// <summary>Thân bé giả chỉ có đỉnh đầu.</summary>
        public class HeadOnly : System.Reflection.DispatchProxy
        {
            private Vector3 _at;

            public static PawAI.Pet.View.IPetAvatar At(Vector3 at)
            {
                var a = Create<PawAI.Pet.View.IPetAvatar, HeadOnly>();
                ((HeadOnly)(object)a)._at = at;
                return a;
            }

            protected override object Invoke(System.Reflection.MethodInfo m, object[] args) => m.Name == "get_HeadTop" ? _at : m.ReturnType.IsValueType && m.ReturnType != typeof(void) ? Activator.CreateInstance(m.ReturnType) : null;
        }

        private static void Garden(string name, Action<GardenHud> act, string back = GardenBack)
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
            UiDump.Write(_out, name, back);
        }
    }
}

namespace PawAI.Garden.View
{
    public static partial class GardenUi
    {
        /// <summary>Bàn soi đá: 1 tấm nhung gần kín màn.</summary>
        public static Transform GemBench() => JewelCase(Bubble("Bench"), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(1040f, 1800f));
    }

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
