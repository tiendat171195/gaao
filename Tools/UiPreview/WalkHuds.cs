using System.Linq;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Garden.View;
using PawAI.Walk.View;
using UnityEngine;

namespace UiPreview
{
    /// <summary>
    /// Giao diện màn đi dạo (23/12) đặt lên ảnh cảnh có sẵn: chép ảnh do Tools/GardenShot chụp vào &lt;ra&gt;/3d/&lt;tên&gt;_main.png rồi chạy Tools/UiPreview/shot.js.
    /// walk_book / walk_book2 = trang Đi dạo của sổ tay (lúc mở / kéo xuống phần chốn nhỏ).
    /// walk_views (bảng góc máy), walk_card (tấm ảnh lúc về).
    /// walk_road (đi đường), walk_sniff (bé rủ), walk_known (chốn đã biết), walk_place (tới nơi), walk_play (đang chơi ở chốn nhỏ), walk_fork (ngã rẽ).
    /// </summary>
    public static partial class Program
    {
        private static void WalkHuds()
        {
            const string pet = "Mochi";
            WalkBook("walk_book", 0f);
            WalkBook("walk_book2", 560f);
            WalkBook("walk_book3", 1500f);
            Hud("walk_road", WalkZones.Title(WalkZone.Meadow), 1.5f, h => h.Hint(pet + " đang hứng chí, chạy lon ton", 5f));
            Hud("walk_views", WalkZones.Title(WalkZone.Meadow), 1.5f, h =>
            {
                h.Views(WalkView.Front, v => { });
                h.OpenViews(true);
            });
            Hud("walk_wish", WalkZones.Title(WalkZone.Meadow), 1.5f, h => { });
            Hud("walk_rest", WalkZones.Title(WalkZone.Hilltop), 1.5f, h =>
            {
                h.RestButton(true);
                h.Hint("Có chỗ ngồi kìa. Bấm Ngồi nghỉ để cùng " + pet + " ngắm cảnh", 5f);
            });
            Hud("walk_idle", WalkZones.Title(WalkZone.Meadow), 12f, h => { });
            Postcard("walk_card", pet);
            foreach (NookAct act in new[] { NookAct.Swing, NookAct.Glow, NookAct.LeafBoat })
                Hud("walk_sniff" + (int)act, Road(act), 1.5f, h =>
                {
                    h.Join("Theo " + pet, () => { });
                    h.Hint(NookBook.Sense(act, pet), 5f);
                });
            Hud("walk_known", Road(NookAct.Swing), 1.5f, h => h.Join("Ghé " + NookBook.Name(0), () => { }));
            for (int i = 0; i < NookBook.Count; i++)
            {
                int id = i;
                Hud("walk_place" + i, Road((NookAct)i), 2.6f, h =>
                {
                    h.Calm(true);
                    h.Place(NookBook.Name(id), pet + " vừa tìm ra chốn này");
                });
            }
            Hud("walk_play", Road(NookAct.LeafBoat), 1.5f, h =>
            {
                h.Onward(() => { });
                h.Hint("Chạm để thả chiếc thuyền lá, chạm nước để đẩy nó đi", 5f);
            });
            WalkFork fork = WalkMap.For(WalkRoute.HillsAndStream).Forks[0];
            Hud("walk_fork", WalkZones.Title(WalkZone.Meadow), 1.5f, h => h.Fork(true, fork.Labels[0], fork.Labels[1], s => { }, false, true));
        }

        /// <summary>Trang Đi dạo của sổ tay: cùng cách ghép dòng với SceneFlowCare.BookWalks (App không nằm trong công cụ này).</summary>
        private static void WalkBook(string name, float scroll)
        {
            if (!Want(name)) return;
            foreach (GameObject g in GameObject.Roots.ToArray())
                if (g.name != "Main Camera" && g.name != "Sun") Object.Destroy(g);
            Screen.Set(1080, 1920, 0, 0);
            int[] visits = { 3, 1, 0, 2, 0, 0, 1, 0 };
            var rows = new System.Collections.Generic.List<BookRow>
            {
                BookRow.Head("Dạo cùng bé · 6 chuyến"),
                BookRow.Line("Bạn thú đã gặp: " + WalkCatalog.CritterName(0) + " ×2, " + WalkCatalog.CritterName(2) + " ×1"),
                new BookRow { Text = "Đi dạo một vòng " + WalkCatalog.RouteName(0), Button = "Đi dạo", Pressed = () => { }, Enabled = true },
                new BookRow { Text = "Ảnh và bưu thiếp của những chuyến đi nằm trong album", Button = "Album", Pressed = () => { } },
                BookRow.Head("Chốn nhỏ hai đứa tìm ra · " + visits.Count(v => v > 0) + "/" + NookBook.Count),
            };
            foreach (WalkNook k in WalkMap.For(WalkRoute.HillsAndStream).Nooks)
                rows.Add(visits[k.Id] == 0 ? BookRow.Line("???\n" + NookBook.Clue(k.Act), true)
                    : new BookRow { Text = k.Name + (visits[k.Id] > 1 ? "  ·  ghé " + visits[k.Id] + " lần" : "") + "\n" + NookBook.Story(k.Act), Button = k.Id != 6 ? "Xem ảnh" : null, Pressed = () => { } });
            rows.Add(BookRow.Head("Tem đi dạo · 2"));
            rows.Add(BookRow.Line("Làm đủ 3 điều muốn ngắm trong một chuyến thì được một con tem\nTem thứ 3: nghe nói có cá voi bơi trên trời"));
            rows.Add(BookRow.Head("Bạn tí hon · 4/" + WalkExtras.PeekCount));
            for (int i = 0; i < WalkExtras.PeekCount; i++) rows.Add(BookRow.Line(i % 3 == 0 ? WalkExtras.PeekName(i) + " ×2" : "???\n" + WalkExtras.PeekClue(i), i % 3 != 0));
            rows.Add(BookRow.Head("Điều lạ đã thấy · 3/" + WalkExtras.WonderCount));
            rows.Add(BookRow.Line(string.Join(", ", Enumerable.Range(0, 3).Select(WalkExtras.WonderName))));
            rows.Add(BookRow.Head("Kỷ vật bé ngậm về · 3/" + WalkCatalog.KeepsakeCount));
            for (int i = 0; i < WalkCatalog.KeepsakeCount; i++) rows.Add(BookRow.Line(i % 4 == 0 ? WalkCatalog.KeepsakeName(i) : "??? (chưa tìm thấy)", i % 4 != 0));
            GardenUi.ShowBook("Nhật ký của Mochi", "♥ Thân thiết · 120/200 điểm · hôm nay +12/30", 0.6f, new[] { "Tình thân", "Nhật ký", "Đi dạo" }, 2, rows, i => { });
            UiDump.Run(1f);
            foreach (UnityEngine.UI.ScrollRect r in Object.FindObjectsByType<UnityEngine.UI.ScrollRect>(FindObjectsSortMode.None)) r.content.anchoredPosition = new Vector2(0f, scroll);
            UiDump.Write(_out, name, "3d/" + name + "_main.png");
            GardenUi.Close();
        }

        /// <summary>Tấm ảnh trượt vào màn vườn lúc bé đi dạo về (nền: ảnh vườn chép sẵn vào 3d/&lt;tên&gt;_main.png; ảnh in: ô trống).</summary>
        private static void Postcard(string name, string pet)
        {
            if (!Want(name)) return;
            foreach (GameObject g in GameObject.Roots.ToArray())
                if (g.name != "Main Camera" && g.name != "Sun") Object.Destroy(g);
            Screen.Set(1080, 1920, 0, 0);
            WalkPostcardView.Show(new WalkPostcard { Moment = 1, Keepsake = 2, Nook = -1, Caption = "Hôm nay con chạy nhanh hơn cả bướm!" }, pet, null, null, null);
            UiDump.Run(1.5f);
            UiDump.Write(_out, name, "3d/" + name + "_main.png");
        }

        private static WalkMap _walkMap;

        /// <summary>Tên đoạn đường đang hiện lúc rẽ vào chốn nhỏ (đoạn không tên thì giữ tên đoạn ngay trước, như game).</summary>
        private static string Road(NookAct act)
        {
            WalkNook k = (_walkMap ??= WalkMap.For(WalkRoute.HillsAndStream)).Nooks[(int)act];
            for (float s = k.S; s > 0f; s -= 2f)
                if (WalkZones.Title(WalkZones.At(k.Edge, s)) is string t) return t;
            return WalkZones.Title(WalkZone.Meadow);
        }

        private static void Hud(string name, string title, float seconds, System.Action<WalkHud> act)
        {
            if (!Want(name)) return;
            foreach (GameObject g in GameObject.Roots.ToArray())
                if (g.name != "Main Camera" && g.name != "Sun") Object.Destroy(g);
            Screen.Set(1080, 1920, 0, 0);
            WalkHud hud = WalkHud.Create(null, title, () => { }, () => { }, () => { }, () => { }, () => { }, () => { });
            hud.Wishes(new[] { "Tìm 2 bạn tí hon đang nấp · 1/2", "Rung 3 cái cây cho lá rơi", "Chụp một tấm thật đẹp" }, new[] { false, true, false }, name == "walk_wish" ? 9f : 0f);
            act(hud);
            UiDump.Run(seconds);
            UiDump.Write(_out, name, "3d/" + name + "_main.png");
        }
    }
}
