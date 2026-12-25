using System.Linq;
using PawAI.Battle.View;
using PawAI.Battle;
using UnityEngine;

namespace UiPreview
{
    /// <summary>Sảnh đấu trường: sanh_chung (2 ô 1vs1 · Leo tháp), sanh_1vs1, sanh_tim (đang tìm trận), sanh_thay (tìm thấy đối thủ), sanh_loi (báo lỗi).</summary>
    public static partial class Program
    {
        private static void Lobbies()
        {
            foreach (string page in new[] { "chung", "1vs1", "tim", "thay", "loi" })
            {
                string name = "sanh_" + page;
                if (!Want(name)) continue;
                foreach (GameObject g in GameObject.Roots.ToArray())
                    if (g.name != "Main Camera" && g.name != "Sun") Object.Destroy(g);
                Screen.Set(1080, 1920, 0, 0);
                var info = new ArenaLobbyInfo
                {
                    Season = "Mùa 1 · còn 12 ngày", Tier = "Bạc", NextTier = "Vàng", TierIndex = 1, Elo = 1142, TierFrom = 1000, TierTo = 1200, Wins = 18, Losses = 11, WinCoins = 20,
                    PetName = "Mochi", PetLine = "Mèo · Lửa · Trưởng thành", Power = 1286, Element = BattleElement.Fire, CanFight = true,
                };
                if (page == "chung")
                {
                    PawAI.Garden.View.GardenUi.ShowGrid("Đấu trường", null, new[]
                    {
                        new PawAI.Garden.View.GardenUi.GridTile { Name = "1vs1", Sub = "Bạc · 1142 Elo", Picture = "duel" },
                        new PawAI.Garden.View.GardenUi.GridTile { Name = "Leo tháp", Sub = "Tầng 13 · ★ 30", Picture = "tower" },
                    }, PawAI.Garden.View.GardenUi.GridKind.Picture, _ => { }, PawAI.Core.Unity.UiIcon.Sword);
                    UiDump.Run(1.6f, 1f / 60f);
                    UiDump.Write(_out, name, "3d/cong.png");
                    PawAI.Garden.View.GardenUi.Close();
                    continue;
                }
                ArenaLobby l = ArenaLobby.Open(info, () => { }, () => { }, () => { }, () => { });
                if (page == "tim") l.ShowSearching("Đang tìm đối thủ...", () => new ArenaSearchState { Seconds = 14f, Line = "Elo 1142 ±100 · lực chiến ±10%", Note = "Đã nới khoảng tìm", SuggestPractice = true }, () => { }, () => { });
                if (page == "thay") l.ShowFound(new ArenaFoe { PetName = "Mun", Player = "Minh Khang", Tier = "Bạc", Line = "Mèo · Thép · Trưởng thành", Elo = 1155, Power = 1302, Element = BattleElement.Steel }, 60f, () => { });
                if (page == "loi") l.ShowMessage("Chưa nối được", "Không gọi được máy chủ. Kiểm tra mạng rồi thử lại, hoặc đấu tập với bot trong lúc chờ.", "Đấu tập với bot", () => { });
                UiDump.Run(1.6f, 1f / 60f);
                UiDump.Write(_out, name, "3d/vuon.png");
            }
        }
    }
}
