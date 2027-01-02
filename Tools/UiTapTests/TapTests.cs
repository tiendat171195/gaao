using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using PawAI.Battle.View;
using PawAI.Core.Unity;
using PawAI.Garden;
using PawAI.Garden.View;
using PawAI.Pet;
using UnityEngine;
using UnityEngine.UI;

namespace UiPreview.Tests
{
    [NonParallelizable]
    public sealed class TapTests
    {
        [SetUp]
        public void Clean()
        {
            GardenUi.Close();
            ActionMenu.Close();
            foreach (GameObject g in GameObject.Roots.ToArray()) UnityEngine.Object.Destroy(g);
            Screen.Set(1080, 1920);
            UiDump.DryRun = true;
            UiDump.Faults.Clear();
        }

        private static ArenaLobbyInfo Info() => new ArenaLobbyInfo
        {
            Season = "Mùa 1", Tier = "Bạc", NextTier = "Vàng", TierIndex = 1, Elo = 1142, TierFrom = 1000, TierTo = 1200, PetName = "Mochi", PetLine = "Mèo · Lửa", Power = 1286,
            CanFight = true,
        };

        /// <summary>Chạm nút chân mèo → Đấu trường → từng thẻ của sảnh → vào trận, toàn bằng cú chạm đúng chỗ trên màn. App (SceneFlow) không chạy ngoài Unity nên chỗ nối menu → sảnh chép theo SceneFlowHud.</summary>
        [TestCase(1080, 1920, 0, 0)]
        [TestCase(1080, 2400, 90, 40)]
        [TestCase(1536, 2048, 0, 0)]
        public void Menu_to_lobby_to_duel_and_tower(int w, int h, int top, int bottom)
        {
            Screen.Set(w, h, top, bottom);
            var log = new List<string>();
            ArenaLobby lobby = null;
            void OpenGate()   // như SceneFlow.OpenArena
            {
                lobby?.Close();
                GardenUi.ShowGrid("Đấu trường", null, new[]
                {
                    new GardenUi.GridTile { Name = "1vs1", Sub = "Bạc · 1142 Elo", Picture = "duel" }, new GardenUi.GridTile { Name = "Leo tháp", Sub = "Tầng 13 · ★ 30", Picture = "tower" },
                }, GardenUi.GridKind.Picture, i =>
                {
                    if (i == 0) lobby = ArenaLobby.Open(Info(), () => log.Add("tìm trận"), () => log.Add("đấu tập"), () => log.Add("đóng"), OpenGate);
                    else if (i == 1) log.Add("tháp");
                }, UiIcon.Sword);
            }
            GardenHud hud = GardenHud.Create();
            hud.MailPressed += () => ActionMenu.Toggle(hud.MailButton, new List<ActionMenu.Item>
            {
                new ActionMenu.Item("Cho ăn", UiIcon.Feed, () => log.Add("ăn")), new ActionMenu.Item("Trò chuyện", UiIcon.Chat, () => log.Add("chat")), new ActionMenu.Item("Ra ngoài", UiIcon.Outing, () => log.Add("ra ngoài")),
                new ActionMenu.Item("Đấu trường", UiIcon.Sword, OpenGate), new ActionMenu.Item("Nhật ký", UiIcon.Book, () => log.Add("sổ")), new ActionMenu.Item("Album", UiIcon.Camera, () => log.Add("album")), new ActionMenu.Item("Hòm thư", UiIcon.Mail, () => log.Add("thư")),
                new ActionMenu.Item("Cài đặt", UiIcon.Gear, () => log.Add("cài đặt")),
            });
            UiDump.Run(0.5f);
            Vector2 paw = UiTap.Centre(hud.MailButton);
            foreach (string item in new[] { "Cho ăn", "Trò chuyện", "Ra ngoài", "Nhật ký", "Album", "Hòm thư", "Cài đặt" })
            {
                Assert.That(UiTap.Tap(paw), "nút chân mèo");
                UiDump.Run(0.8f);
                int was = log.Count;
                Assert.That(UiTap.TapText(item), item);
                Assert.That(log.Count, Is.EqualTo(was + 1), item);
                UiDump.Run(0.2f);
            }
            log.Clear();
            Assert.That(UiTap.Tap(paw));
            UiDump.Run(0.8f);
            Assert.That(UiTap.TapText("Đấu trường"), "menu → 2 ô");
            UiDump.Run(0.8f);

            Assert.That(UiTap.Sees("Tập luyện"), Is.False, "mode đánh hình nộm đã bỏ (Dat 25/12)");
            Assert.That(UiTap.TapText("1vs1"), "ô 1vs1");
            UiDump.Run(0.8f);
            Assert.That(UiTap.Sees("ĐẤU TRƯỜNG 1VS1"));
            Assert.That(UiTap.TapText("Tìm trận"), "Tìm trận");
            Assert.That(UiTap.TapText("Đấu tập với bot"), "Đấu tập");
            Assert.That(log, Is.EqualTo(new[] { "tìm trận", "đấu tập" }));

            Button back = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).First(b => b.name == "Back");
            Assert.That(UiTap.Tap(UiTap.Centre((RectTransform)back.transform)), "mũi tên về 2 ô");
            UiDump.Run(0.8f);
            Assert.That(UiTap.TapText("Leo tháp"), "ô Leo tháp");
            Assert.That(log.Last(), Is.EqualTo("tháp"));
        }

        /// <summary>Ô vuông (Ra ngoài, quầy hàng): chạm giữa ô nào ra đúng ô đó, ô chưa mua được vẫn nhận chạm để báo lý do, và mọi ô cùng 1 màu mặt (Dat 25/12: tô màu lệch gây khó hiểu).</summary>
        [TestCase(GardenUi.GridKind.Picture, 2)]
        [TestCase(GardenUi.GridKind.Icon, 4)]
        [TestCase(GardenUi.GridKind.Goods, 6)]
        public void Grid_tiles_take_the_tap_and_look_equal(GardenUi.GridKind kind, int n)
        {
            for (int k = 0; k < n; k++)
            {
                int got = -9;
                GardenUi.ShowGrid("Chọn", "Dòng giải thích", Enumerable.Range(0, n).Select(i => new GardenUi.GridTile { Name = "Ô " + i, Sub = "phụ", Icon = UiIcon.Gift, Picture = "walk", Price = "40", Locked = i == 1 && kind == GardenUi.GridKind.Goods ? "Thiếu 5 Coin" : null }).ToList(), kind, i => got = i);
                UiDump.Run(0.6f);
                List<Color> faces = UnityEngine.Object.FindObjectsByType<Image>(FindObjectsSortMode.None).Where(g => g.name == "Face" && g.transform.parent.name == "Tile").Select(g => g.color).ToList();
                Assert.That(faces.Count, Is.EqualTo(n));
                Assert.That(faces.Distinct().Count(), Is.EqualTo(1), "mọi ô cùng màu");
                Assert.That(UiTap.TapText("Ô " + k));
                Assert.That(got, Is.EqualTo(k));
                UiDump.Run(0.3f);
            }
        }

        /// <summary>Dat 2/1: vật phẩm khác cùng kiểu với đá nhưng kém 1 bậc. Món nào ở quầy cũng có ảnh xoay và hình riêng; đá không bao giờ rơi về kiểu vật phẩm thường.</summary>
        [Test]
        public void Every_good_has_its_own_turning_picture()
        {
            Resources.Loader = UiDump.LoadImage;   // các test khác chạy không có ảnh
            var seen = new HashSet<UiIcon>();
            foreach (PawAI.Core.ShopGoodDef d in PawAI.Core.ShopCatalog.All)
            {
                UiIcon icon = GardenUi.GoodIcon(d.Good);
                Assert.That(seen.Add(icon), d.Name + " trùng hình món khác");
                Assert.That(!(UiDump.LoadImage("UI/Icons/" + UiArt.FileName(icon), typeof(Texture2D)) is null), d.Name + " thiếu icon");
                Assert.That(ItemSpin.Has(icon), Is.EqualTo(d.Shelf != PawAI.Core.ShopShelf.Stone), d.Name);
            }
            foreach (UiIcon i in new[] { UiIcon.Coin, UiIcon.Bag, UiIcon.Chest, UiIcon.Gift, UiIcon.Strawberry, UiIcon.Carrot, UiIcon.Blueberry, UiIcon.Pumpkin }) Assert.That(ItemSpin.Has(i), i.ToString());
            Screen.Set(1080, 1920, 0, 0);
            GardenUi.ShowGrid("Kệ", "Bạn có 20 Coin", new[]
            {
                new GardenUi.GridTile { Name = "Hạt", Sub = "5 bát\nno lâu", Icon = UiIcon.Kibble, Price = "50", Locked = "Thiếu 30 Coin" },
                new GardenUi.GridTile { Name = "Táo", Sub = "4 quả\nnhẹ bụng", Icon = UiIcon.Apple, Price = "12" },
            }, GardenUi.GridKind.Goods, i => { });
            UiDump.Run(0.6f);
            Assert.That(UnityEngine.Object.FindObjectsByType<ItemSpin>(FindObjectsSortMode.None).Length, Is.EqualTo(2));
            Assert.That(Gems(), Is.Zero);
            Assert.That(Faces().Distinct().Count(), Is.EqualTo(1));
            GardenUi.Close();
            UiDump.Run(0.3f);
        }

        /// <summary>Số khối đá xoay đang hiện (GDD G89).</summary>
        private static int Gems() => UnityEngine.Object.FindObjectsByType<GemSpin>(FindObjectsSortMode.None).Length;

        private static List<Color> Faces() =>
            UnityEngine.Object.FindObjectsByType<Image>(FindObjectsSortMode.None).Where(g => g.name == "Face" && g.transform.parent.name == "Tile").Select(g => g.color).ToList();

        /// <summary>Đá chọn hệ (GDD G89): hỏi → mua bằng Coin / tiền → 5 hệ → xác nhận, chạm đúng chỗ trên màn ở 3 cỡ máy, và các lựa chọn ngang hàng cùng 1 màu.</summary>
        [TestCase(1080, 1920, 0, 0)]
        [TestCase(1080, 2400, 90, 40)]
        [TestCase(1536, 2048, 0, 0)]
        public void Stone_ask_buy_pick_confirm(int w, int h, int top, int bottom)
        {
            Screen.Set(w, h, top, bottom);
            Func<AdultForm, string> form = f => SpeciesForms.DisplayName(null, EvolutionStage.Adult, f);
            foreach ((string text, int want) in new[] { ("Để bé tự chọn", 0), ("Dùng đá chọn hệ", 1) })
            {
                int got = -9;
                StoneCards.Ask("Mochi", i => got = i);
                UiDump.Run(0.6f);
                foreach (string s in new[] { "Coin", "Ngọc", "nghiêng" }) Assert.That(UiTap.Mentions(s), Is.False, "thẻ hỏi không ghi giá, không lộ hệ (Dat 26/12): " + s);
                foreach (AdultForm f in EvolutionRules.Forms) Assert.That(UiTap.Mentions(StoneCards.ElementName(f)), "ô đá kể đủ 5 hệ: " + f);
                Assert.That(Faces().Count, Is.EqualTo(2));
                Assert.That(Faces().Distinct().Count(), Is.EqualTo(1), "2 lựa chọn ngang hàng cùng màu");
                Assert.That(Gems(), Is.EqualTo(1), "bộ đá xoay vòng trên ô đá");
                Assert.That(UiTap.TapText(text), text);
                Assert.That(got, Is.EqualTo(want));
                UiDump.Run(0.3f);
            }
            foreach ((string text, int want) in new[] { ("Bằng Coin", 0), ("Bằng Ngọc", 1) })
            {
                int got = -9;
                StoneCards.Buy(AdultForm.Water, form(AdultForm.Water), 780, 10, 0, 1500, 50, "Thiếu 720 Coin", null, false, i => got = i);
                UiDump.Run(0.6f);
                Assert.That(Faces().Distinct().Count(), Is.EqualTo(1), "Coin và Ngọc ngang hàng, không mời bên nào hơn");
                Assert.That(UiTap.Mentions("₫"), Is.False, "món trong game không có giá tiền thật (Dat 26/12)");
                Assert.That(Gems(), Is.EqualTo(2), "viên đang mua xoay trên sân khấu + khối Ngọc ở ô Bằng Ngọc");
                Assert.That(UiTap.TapText(text), text);
                Assert.That(got, Is.EqualTo(want));
                UiDump.Run(0.3f);
            }
            var packs = new[] { new GemPack { Gems = 50, Price = "49.000 ₫" }, new GemPack { Gems = 110, Price = "99.000 ₫" }, new GemPack { Gems = 240, Price = "199.000 ₫" } };
            for (int i = 0; i < packs.Length; i++)
            {
                int got = -9;
                GemCards.Packs(0, packs, null, false, x => got = x);
                UiDump.Run(0.6f);
                Assert.That(Faces().Count, Is.EqualTo(3));
                Assert.That(Faces().Distinct().Count(), Is.EqualTo(1), "3 gói cùng màu");
                Assert.That(UiTap.Sees(packs[i].Price), "giá của cửa hàng hiện trên ô");
                Assert.That(UiTap.TapText(packs[i].Gems + " Ngọc"));
                Assert.That(got, Is.EqualTo(i));
                UiDump.Run(0.3f);
            }
            StoneCards.Buy(AdultForm.Water, form(AdultForm.Water), 780, -1, 0, 1500, 50, null, null, false, i => { });
            UiDump.Run(0.6f);
            Assert.That(Faces().Count, Is.EqualTo(1), "bản không có Ngọc thì không có ô Ngọc");
            GardenUi.Close();
            UiDump.Run(0.3f);
            foreach (AdultForm f in EvolutionRules.Forms)
            {
                AdultForm got = AdultForm.None;
                bool? yes = null;
                for (int shop = 0; shop < 3; shop++)   // cùng 5 viên: lúc bé chờ lớn, ở kệ quầy hàng, chọn đá quà battle pass
                {
                    got = AdultForm.None;
                    if (shop == 0) StoneCards.Pick("Mochi", x => x == AdultForm.Fire ? 1 : 0, 0, form, x => got = x);
                    else if (shop == 2) StoneCards.Gift(x => 0, x => got = x);
                    else StoneCards.Shelf(780, 10, x => x == AdultForm.Fire ? 1 : 0, "1.500 Coin hoặc 50 Ngọc", false, x => got = x);
                    UiDump.Run(0.6f);
                    Assert.That(Faces().Count, Is.EqualTo(5));
                    Assert.That(Faces().Distinct().Count(), Is.EqualTo(1), "5 viên cùng màu ô");
                    Assert.That(Gems(), Is.EqualTo(5), "viên nào cũng xoay");
                    if (shop == 0) Assert.That(UiTap.Mentions("Coin"), Is.False, "chọn đá chưa ghi giá, vào thẻ mua mới có (Dat 26/12)");
                    Assert.That(UiTap.TapText(StoneCards.StoneName(f)), f.ToString());
                    Assert.That(got, Is.EqualTo(f));
                    UiDump.Run(0.3f);
                }
                StoneCards.Confirm("Mochi", f, form(f), x => yes = x);
                UiDump.Run(0.6f);
                Assert.That(UiTap.TapText(f == AdultForm.Fire ? "Chọn lại" : "Dùng đá"));
                Assert.That(yes, Is.EqualTo(f != AdultForm.Fire));
                UiDump.Run(0.3f);
            }
        }

        /// <summary>Bản đồ tháp: chạm nút Vào trận là vào đúng tầng.</summary>
        [Test]
        public void Tower_map_fight_button_takes_the_tap()
        {
            int entered = Program.TapTower(12);
            Assert.That(entered, Is.EqualTo(13));
        }

        /// <summary>
        /// Thẻ kết quả Leo tháp: đánh hết trận rồi chạm từng nút. "Về vườn" chỉ rời trận (App mở lại vườn), không mở bản đồ hay trận sau; sao đã nằm trong file lưu.
        /// Thẻ nằm trọn trong màn và không cao quá 60% màn (bé đứng nửa trên).
        /// </summary>
        [TestCase(1080, 2340, 90, 40, false, "Về vườn", "rời")]
        [TestCase(1080, 2340, 90, 40, true, "Về vườn", "rời")]
        [TestCase(1080, 1920, 0, 0, false, "Về vườn", "rời")]
        [TestCase(1536, 2048, 0, 0, true, "Về vườn", "rời")]
        [TestCase(1080, 2340, 90, 40, false, "Bản đồ tháp", "rời,bản đồ")]
        [TestCase(1080, 2340, 90, 40, true, "Bản đồ tháp", "rời,bản đồ")]
        [TestCase(1080, 2340, 90, 40, false, "Tầng 13", "rời,tiếp")]
        [TestCase(1080, 1920, 0, 0, true, "Đánh lại", "rời,tiếp")]
        public void Tower_result_buttons_go_where_they_say(int w, int h, int top, int bottom, bool lose, string button, string went)
        {
            Screen.Set(w, h, top, bottom);
            (string[] to, int stars, string[] faults, float edge) = Program.TapResult(12, lose, button);
            Assert.That(faults, Is.Empty);
            Assert.That(string.Join(",", to), Is.EqualTo(went));
            Assert.That(stars, lose ? Is.Zero : Is.GreaterThan(0));
            Assert.That(edge, Is.InRange(0.3f, 0.6f));
        }

        /// <summary>Thẻ ghi điều ước (đèn trời): gõ rồi chạm Thả đèn thì nhận đúng chữ; để trống vẫn thả; nút X thì không thả. Cả thẻ nằm trên bàn phím.</summary>
        [TestCase(1080, 1920, 0, 0)]
        [TestCase(1080, 2400, 90, 40)]
        [TestCase(1536, 2048, 0, 0)]
        public void Wish_card_takes_the_tap_above_the_keyboard(int w, int h, int top, int bottom)
        {
            Screen.Set(w, h, top, bottom);
            var got = new List<string>();
            InputField Open()
            {
                GardenUi.AskWish(got.Add);
                UiDump.Run(0.6f);
                return UnityEngine.Object.FindObjectsByType<InputField>(FindObjectsSortMode.None).Single();
            }
            InputField f = Open();
            Graphic field = UiTap.Top(UiTap.Centre((RectTransform)f.transform));
            Assert.That(field, Is.Not.Null.And.SameAs(f.targetGraphic), "chạm ô chữ phải tới ô chữ (mở bàn phím)");
            f.text = "Mong bé luôn khỏe";
            UiDump.Run(0.1f);
            Assert.That(UiTap.Sees("Còn " + (PawAI.Garden.WishRules.MaxChars - 17) + " chữ"));
            Text go = UnityEngine.Object.FindObjectsByType<Text>(FindObjectsSortMode.None).Single(t => t.text == "Thả đèn");
            Assert.That(UiTap.Centre(go.rectTransform).y / h, Is.GreaterThan(0.45f), "nút nằm trên vùng bàn phím");
            Assert.That(UiTap.TapText("Thả đèn"));
            Assert.That(got, Is.EqualTo(new[] { "Mong bé luôn khỏe" }));
            Assert.That(GardenUi.IsOpen, Is.False);

            Open();
            Assert.That(UiTap.TapText("Thả đèn"), "để trống vẫn thả được");
            Assert.That(got.Last(), Is.Empty);

            Open();
            Button x = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Single(b => b.gameObject.name == "Close");
            Assert.That(UiTap.Tap(UiTap.Centre((RectTransform)x.transform)), "nút X");
            Assert.That(GardenUi.IsOpen, Is.False);
            Assert.That(got.Count, Is.EqualTo(2), "đóng thẻ thì không thả");
        }

        /// <summary>Chạm nhanh 2 lần vào nút chân mèo: lần 2 không được trúng nhầm mục còn đang bung ra.</summary>
        [Test]
        public void Quick_second_tap_does_not_hit_an_item()
        {
            int hits = 0;
            GardenHud hud = GardenHud.Create();
            hud.MailPressed += () => ActionMenu.Toggle(hud.MailButton, Enumerable.Range(0, 8).Select(i => new ActionMenu.Item("Mục " + i, UiIcon.Gear, () => hits++)).ToList());
            UiDump.Run(0.5f);
            Vector2 paw = UiTap.Centre(hud.MailButton);
            UiTap.Tap(paw);
            UiDump.Run(0.1f);
            UiTap.Tap(paw);
            Assert.That(hits, Is.Zero);
            Assert.That(ActionMenu.IsOpen, Is.False);
        }

        /// <summary>Album ảnh: lật trang, lọc theo bé, mở tấm, ghi chú, xoá (chạm nhanh 2 cái không mất ảnh), hoàn tác, hết giờ thì file mất hẳn. Toàn bằng cú chạm đúng chỗ.</summary>
        [TestCase(1080, 1920, 0, 0)]
        [TestCase(1080, 2400, 90, 40)]
        [TestCase(1536, 2048, 0, 0)]
        [TestCase(1920, 1080, 0, 0)]
        public void Album_flip_note_delete_undo(int w, int h, int top, int bottom)
        {
            Screen.Set(w, h, top, bottom);
            string root = Path.Combine(Path.GetTempPath(), "albumtap_" + Guid.NewGuid().ToString("N"));
            try
            {
                AlbumService album = Program.SampleAlbum(root, 6, true, out _);
                Assert.That(album.Photos().Count, Is.EqualTo(8));
                GardenUi.ShowAlbumBook(album, f => null);
                UiDump.Run(0.5f);
                Assert.That(UiTap.Sees("Trang 1 / 2"));
                Assert.That(UiTap.Tap(UiTap.Centre(Named("Next"))), "trang sau");
                Assert.That(UiTap.Sees("Trang 2 / 2"));
                Assert.That(UiTap.Tap(UiTap.Centre(Named("Next"))), Is.False, "trang cuối: mũi tên khóa");
                Assert.That(UiTap.Tap(UiTap.Centre(Named("Prev"))), "trang trước");
                Assert.That(UiTap.TapText("Bơ"), "lọc theo bé đã mất");
                UiDump.Run(0.5f);
                Assert.That(UiTap.Sees("Trang 1 / 1"));
                Assert.That(Prints().Count, Is.EqualTo(2));
                Assert.That(UiTap.TapText("Tất cả"));
                UiDump.Run(0.5f);

                AlbumPhoto third = album.Photos()[2];
                Assert.That(UiTap.Tap(UiTap.Centre(Prints()[2])), "mở tấm thứ 3");
                UiDump.Run(0.5f);
                Assert.That(UiTap.Sees(AlbumText.Day(third.AtUtc) + " · " + AlbumText.Clock(third.AtUtc)), "đúng tấm vừa chạm");

                Assert.That(UiTap.TapText(third.Note != null ? "Sửa ghi chú" : "Ghi chú"));
                UiDump.Run(0.5f);
                UnityEngine.Object.FindObjectsByType<InputField>(FindObjectsSortMode.None).Single().text = "Hôm nay vui <b>quá</b>";
                Assert.That(UiTap.TapText("Lưu"));
                UiDump.Run(0.5f);
                Assert.That(third.Note, Is.EqualTo("Hôm nay vui <b>quá</b>"));
                Assert.That(UiTap.Sees("Hôm nay vui <b>quá</b>"), "ghi chú hiện ngay dưới ảnh");

                Vector2 delete = UiTap.Centre(ButtonOf("Xóa ảnh"));
                Assert.That(UiTap.Tap(delete));
                Assert.That(UiTap.Tap(delete), "chạm nhanh lần 2 rơi vào Giữ lại");
                Assert.That(album.Photos().Count, Is.EqualTo(8), "chạm nhanh 2 cái không mất ảnh");
                Assert.That(UiTap.TapText("Xóa ảnh"));
                Assert.That(UiTap.TapText("Xóa thật"));
                UiDump.Run(0.5f);
                Assert.That(album.Photos().Count, Is.EqualTo(7));
                Assert.That(UiTap.TapText("Hoàn tác"));
                Assert.That(album.Photos().Count, Is.EqualTo(8));
                UiDump.Run(0.2f);
                Assert.That(Prints().Count, Is.EqualTo(4), "tấm vừa cứu hiện lại ngay");

                Assert.That(UiTap.Tap(UiTap.Centre(Prints()[2])));
                UiDump.Run(0.5f);
                Assert.That(UiTap.TapText("Xóa ảnh"));
                Assert.That(UiTap.TapText("Xóa thật"));
                string file = album.PathOf(third);
                UiDump.Run(9f);
                Assert.That(File.Exists(file), "còn giờ hoàn tác: file còn");
                UiDump.Run(2f);
                Assert.That(File.Exists(file), Is.False, "hết giờ: xoá hẳn");
                Assert.That(UiTap.Tap(UiTap.Centre(Named("Close"))));
                Assert.That(GardenUi.IsOpen, Is.False);
            }
            finally
            {
                GardenUi.Close();
                if (Directory.Exists(root)) Directory.Delete(root, true);
            }
        }

        private static RectTransform Named(string name) => (RectTransform)UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Single(b => b.gameObject.name == name).transform;
        private static RectTransform ButtonOf(string text) => (RectTransform)UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Single(b => b.GetComponentsInChildren<Text>(false).Any(t => t.text == text)).transform;
        private static List<RectTransform> Prints() => UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None).Where(b => b.gameObject.name == "Print").Select(b => (RectTransform)b.transform).ToList();

        /// <summary>Android 13 trở xuống: dải hỏi cất ảnh. Bấm Cất, bấm X, hoặc để tự đi: mỗi kiểu trả lời đúng 1 lần.</summary>
        [Test]
        public void Keep_shot_strip_answers_once()
        {
            var got = new List<bool>();
            GardenUi.AskKeepShot(1, got.Add);
            UiDump.Run(0.5f);
            Assert.That(UiTap.TapText("Cất vào album"));
            GardenUi.AskKeepShot(3, got.Add);
            UiDump.Run(0.5f);
            Assert.That(UiTap.Sees("Vừa chụp 3 tấm màn hình?"));
            Assert.That(UiTap.Tap(UiTap.Centre(Named("Skip"))));
            GardenUi.AskKeepShot(1, got.Add);
            UiDump.Run(9f);
            Assert.That(got, Is.EqualTo(new[] { true, false, false }));
        }

        /// <summary>Mọi cảnh giao diện của UiPreview: nút nào đang hiện và bấm được thì chạm giữa nút phải tới nó.</summary>
        [TestCase("vuon")]
        [TestCase("album")]
        [TestCase("sanh")]
        [TestCase("walk")]
        [TestCase("map_")]
        [TestCase("thangA")]
        [TestCase("thuaB")]
        [TestCase("tranA")]
        [TestCase("raquai_cham")]
        public void Every_visible_button_takes_the_tap(string scenes)
        {
            string dir = Path.Combine(Path.GetTempPath(), "uitap_" + Guid.NewGuid().ToString("N"));
            try
            {
                Program.Main(new[] { dir, scenes });
            }
            finally
            {
                if (Directory.Exists(dir)) Directory.Delete(dir, true);
            }
            Assert.That(UiDump.Faults, Is.Empty, string.Join("\n", UiDump.Faults));
        }

        /// <summary>Thẻ cho ăn gộp (25/12): 5 món trong túi + 4 loại quả + 2 ô bếp, ô nào chạm cũng ra đúng món đó, thẻ không tràn màn.</summary>
        [TestCase(1080, 1920, 0, 0, 5, 4)]
        [TestCase(1080, 2400, 90, 40, 5, 4)]
        [TestCase(1536, 2048, 0, 0, 5, 6)]
        [TestCase(1080, 1920, 0, 0, 5, 1)]
        [TestCase(1080, 1920, 0, 0, 5, 0)]
        public void Feeding_card_every_tile(int w, int h, int top, int bottom, int food, int fruit)
        {
            Screen.Set(w, h, top, bottom);
            var names = Enumerable.Range(0, food + fruit).Select(i => "Món số " + (char)('A' + i)).ToArray();
            for (int i = 0; i < names.Length; i++)
            {
                int got = -2;
                GardenUi.ShowTiles("Cho bé ăn", "Bé ăn từ tốn, ngẩng lên nhìn bạn giữa các miếng. Bé đang khát: cho uống sữa, hoặc để bé tự ra hồ uống nước.", names,
                                   names.Select(x => "No lâu, tăng hẳn 1% Máu và Công (đã +3%)").ToArray(), names.Select(x => UiIcon.Pumpkin).ToArray(), k => got = k, 3, "Bé đang khát",
                                   fruit > 0 ? food : -1, "Trong giỏ quả");
                UiDump.Run(0.8f);
                Assert.That(UiTap.TapText(names[i]), names[i]);
                Assert.That(got, Is.EqualTo(i), names[i]);
                UiDump.Run(0.3f);
            }
            Assert.That(UiDump.Faults, Is.Empty);
        }

        [Test]
        public void Crop_card_opens_and_closes()
        {
            GardenUi.ShowCrop("Bí ngô · luống 1", UiIcon.Pumpkin, "Đất còn ẩm 5 giờ, tới 19:30", 0.7f);
            UiDump.Run(0.8f);
            Assert.That(UiTap.Sees("Đất còn ẩm 5 giờ, tới 19:30"));
            Assert.That(GardenUi.IsOpen);
            GardenUi.Close();
            UiDump.Run(0.3f);
            Assert.That(GardenUi.IsOpen, Is.False);
        }
    }
}
