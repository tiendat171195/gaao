using System.Linq;
using PawAI.Battle.View;
using PawAI.Battle;
using UnityEngine;

namespace UiPreview
{
    /// <summary>Sảnh đấu trường: sanh_chung (2 ô 1vs1 · Leo tháp), sanh_1vs1, sanh_tim (đang tìm trận), sanh_thay (tìm thấy đối thủ), sanh_loi (báo lỗi).</summary>
    public static partial class Program
    {
        private static readonly BattleKit Mochi = new BattleKit(BattleElement.Fire, (int)PawAI.Pet.EvolutionStage.Adult, (int)PawAI.Pet.Species.Cat, 0);

        /// <summary>Bản đồ săn quái (sanmap_&lt;số màn đã qua&gt;) và màn chọn 6 chiêu (chonchieu_&lt;số màn đã qua&gt;, kèm _day = 1 ô còn trống).</summary>
        private static void HuntMaps()
        {
            FightScreen();
            void Clean()
            {
                foreach (GameObject g in GameObject.Roots.ToArray())
                    if (g.name != "Main Camera" && g.name != "Sun") Object.Destroy(g);
            }
            foreach (int done in new[] { 0, 6, 13, 30, 47, 99 })
            {
                foreach (int map in new[] { -1, 3 })
                {
                    string name = "sanmap_" + done + (map >= 0 ? "_map" + (map + 1) : "");
                    if (!Want(name)) continue;
                    Clean();
                    AdventureService adv = HuntAt(done);
                    HuntMapView v = HuntMapView.Open(adv, 80f, -1, _ => { }, () => { }, () => { });
                    if (map >= 0) v.ShowMap(map);
                    UiDump.Run(1.6f, 1f / 60f);
                    UiDump.Write(_out, name, "3d/vuon.png");
                }
                string pick = "chonchieu_" + done;
                if (!Want(pick)) continue;
                Clean();
                AdventureService a = HuntAt(done);
                SkillPickView.Open(a.Usable, a.Loadout, a.DuelKit, _ => { }, () => { });
                UiDump.Run(1.6f, 1f / 60f);
                UiDump.Write(_out, pick, "3d/vuon.png");
            }
        }

        /// <summary>Bé đúng tuổi đã qua `done` màn đầu.</summary>
        internal static AdventureService HuntAt(int done)
        {
            Tower(1, out PawAI.Pet.EvolutionService evo);
            PawAI.Pet.EvolutionStage age = done >= 30 && done < 40 && System.Environment.GetEnvironmentVariable("HUNT_TEEN") == "1" ? PawAI.Pet.EvolutionStage.Teen : AdventureConfig.StageFor(System.Math.Min(99, done));
            _pets.Current.Growth.Stage = age;
            _pets.Current.Growth.Form = age >= PawAI.Pet.EvolutionStage.Adult ? PawAI.Pet.AdultForm.Fire : PawAI.Pet.AdultForm.None;
            var bus = new PawAI.Core.EventBus();
            var adv = new AdventureService(_pets, evo, new PawAI.Pet.HealthService(_pets, new PawAI.Core.ManualTimeProvider(new System.DateTime(2026, 12, 24, 8, 0, 0, System.DateTimeKind.Utc)), PawAI.Core.GameConfig.CreateDefault()), new Wallet(), bus);
            for (int i = 0; i < done; i++) adv.Complete(i, true, i % 3 == 0 ? 1f : i % 3 == 1 ? 0.5f : 0.8f);
            return adv;
        }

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
                    Kit = Mochi.WithMoves(SkillBook.Loadout(0, SkillBook.Everything, Mochi)), PickSkills = () => { },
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
                if (page == "thay") l.ShowFound(new ArenaFoe { PetName = "Mun", Player = "Khoai2k9", Near = true, Tier = "Bạc", Line = "Mèo · Thép · Adult", Elo = 1155, Power = 1302, Element = BattleElement.Steel }, 60f, () => { });
                if (page == "loi") l.ShowMessage("Chưa nối được", "Không gọi được máy chủ. Kiểm tra mạng rồi thử lại, hoặc đấu tập với bot trong lúc chờ.", "Đấu tập với bot", () => { });
                UiDump.Run(1.6f, 1f / 60f);
                UiDump.Write(_out, name, "3d/vuon.png");
            }
        }
    }
}
