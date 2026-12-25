using System.Linq;
using PawAI.Battle.View;
using PawAI.Battle;
using UnityEngine;

namespace UiPreview
{
    /// <summary>Sảnh sân tập &amp; đấu trường: sanh_chung (3 thẻ), sanh_tap, sanh_1vs1, sanh_tim (đang tìm trận), sanh_thay (tìm thấy đối thủ), sanh_loi (báo lỗi).</summary>
    public static partial class Program
    {
        private static void Lobbies()
        {
            foreach (string page in new[] { "chung", "tap", "1vs1", "tim", "thay", "loi" })
            {
                string name = "sanh_" + page;
                if (!Want(name)) continue;
                foreach (GameObject g in GameObject.Roots.ToArray())
                    if (g.name != "Main Camera" && g.name != "Sun") Object.Destroy(g);
                Screen.Set(1080, 1920, 0, 0);
                var info = new ArenaLobbyInfo
                {
                    Season = "Mùa 1 · còn 12 ngày", Tier = "Bạc", NextTier = "Vàng", TierIndex = 1, Elo = 1142, TierFrom = 1000, TierTo = 1200, Wins = 18, Losses = 11, WinCoins = 20,
                    PetName = "Mochi", PetLine = "Mèo · Lửa · Trưởng thành", Power = 1286, Element = BattleElement.Fire, CanFight = true, TowerLine = "Tầng 13 · 30 sao",
                    DummyLines = new[] { "Thắng +5 Coin", "Thắng +10 Coin", "Thắng +20 Coin" }, SkillLine = "Thuộc 2/4 chiêu",
                };
                ArenaLobby l = ArenaLobby.Open(info, () => { }, () => { }, () => { }, () => { }, (i, t) => { }, () => { }, page == "chung" ? LobbyPage.Hub : page == "tap" ? LobbyPage.Training : LobbyPage.Duel);
                if (page == "tim") l.ShowSearching("Đang tìm đối thủ...", () => new ArenaSearchState { Seconds = 14f, Line = "Elo 1142 ±100 · lực chiến ±10%", Note = "Đã nới khoảng tìm", SuggestPractice = true }, () => { }, () => { });
                if (page == "thay") l.ShowFound(new ArenaFoe { PetName = "Mun", Player = "Minh Khang", Tier = "Bạc", Line = "Mèo · Thép · Trưởng thành", Elo = 1155, Power = 1302, Element = BattleElement.Steel }, 60f, () => { });
                if (page == "loi") l.ShowMessage("Chưa nối được", "Không gọi được máy chủ. Kiểm tra mạng rồi thử lại, hoặc đấu tập với bot trong lúc chờ.", "Đấu tập với bot", () => { });
                UiDump.Run(1.6f, 1f / 60f);
                UiDump.Write(_out, name, "3d/vuon.png");
            }
        }
    }
}
