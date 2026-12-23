using System.Linq;
using PawAI.Garden;
using PawAI.Walk.View;
using UnityEngine;

namespace UiPreview
{
    /// <summary>
    /// Giao diện màn đi dạo (23/12) đặt lên ảnh cảnh có sẵn: chép ảnh do Tools/GardenShot chụp vào &lt;ra&gt;/3d/&lt;tên&gt;_main.png rồi chạy Tools/UiPreview/shot.js.
    /// walk_road (đi đường), walk_sniff (bé rủ), walk_known (chốn đã biết), walk_place (tới nơi), walk_play (đang chơi ở chốn nhỏ), walk_fork (ngã rẽ).
    /// </summary>
    public static partial class Program
    {
        private static void WalkHuds()
        {
            const string pet = "Mochi";
            Hud("walk_road", WalkZones.Title(WalkZone.Meadow), 1.5f, h => { });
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
            WalkHud hud = WalkHud.Create(null, title, () => { }, () => { }, () => { }, () => { });
            act(hud);
            UiDump.Run(seconds);
            UiDump.Write(_out, name, "3d/" + name + "_main.png");
        }
    }
}
