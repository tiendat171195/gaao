using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using NUnit.Framework;
using PawAI.Battle.View;
using PawAI.Core.Unity;
using PawAI.Garden.View;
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
                new ActionMenu.Item("Đấu trường", UiIcon.Sword, OpenGate), new ActionMenu.Item("Nhật ký", UiIcon.Book, () => log.Add("sổ")), new ActionMenu.Item("Hòm thư", UiIcon.Mail, () => log.Add("thư")),
                new ActionMenu.Item("Cài đặt", UiIcon.Gear, () => log.Add("cài đặt")),
            });
            UiDump.Run(0.5f);
            Vector2 paw = UiTap.Centre(hud.MailButton);
            foreach (string item in new[] { "Cho ăn", "Trò chuyện", "Ra ngoài", "Nhật ký", "Hòm thư", "Cài đặt" })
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

        /// <summary>Bản đồ tháp: chạm nút Vào trận là vào đúng tầng.</summary>
        [Test]
        public void Tower_map_fight_button_takes_the_tap()
        {
            int entered = Program.TapTower(12);
            Assert.That(entered, Is.EqualTo(13));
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
            hud.MailPressed += () => ActionMenu.Toggle(hud.MailButton, Enumerable.Range(0, 7).Select(i => new ActionMenu.Item("Mục " + i, UiIcon.Gear, () => hits++)).ToList());
            UiDump.Run(0.5f);
            Vector2 paw = UiTap.Centre(hud.MailButton);
            UiTap.Tap(paw);
            UiDump.Run(0.1f);
            UiTap.Tap(paw);
            Assert.That(hits, Is.Zero);
            Assert.That(ActionMenu.IsOpen, Is.False);
        }

        /// <summary>Mọi cảnh giao diện của UiPreview: nút nào đang hiện và bấm được thì chạm giữa nút phải tới nó.</summary>
        [TestCase("vuon")]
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
            GardenUi.ShowCrop("Bí ngô · luống 1", UiIcon.Pumpkin, 0.6f, new[] { 0f, 0.08f, 0.22f, 0.4f, 0.58f, 0.78f, 1f }, new[] { "Hạt", "Mầm", "Cây con", "Cây lớn", "Hoa", "Quả non", "Chín" },
                              "Đang ra hoa · ngày 5/7", "Chăm đều thì chín sau 2 ngày 19 giờ", 0.7f, "Đất còn ẩm 5 giờ nữa", "Đất khô thì cây gần như ngừng lớn.");
            UiDump.Run(0.8f);
            Assert.That(UiTap.Sees("Đang ra hoa · ngày 5/7"));
            Assert.That(GardenUi.IsOpen);
            GardenUi.Close();
            UiDump.Run(0.3f);
            Assert.That(GardenUi.IsOpen, Is.False);
        }
    }
}
