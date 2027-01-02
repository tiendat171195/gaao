using System;
using System.Collections.Generic;
using PawAI.Battle;
using PawAI.Core.Unity;
using PawAI.Economy;
using PawAI.Garden;
using PawAI.Garden.View;
using PawAI.Pet;
using UnityEngine;

namespace PawAI.App
{
    /// <summary>
    /// Thanh nhỏ trên cùng của vườn (Phase 18): tên bé + giai đoạn + tình thân (chạm = sổ tay), Coin đếm chạy (chạm = quầy hàng),
    /// hòm thư có chấm đỏ khi có quà / nhiệm vụ xong, chip tiến độ khi bộ não AI đang tự tải. Chỉ đọc service, không có luật game.
    /// </summary>
    public static partial class SceneFlow
    {
        private static GardenHud _hud;
        private static float _hudT;

        /// <summary>HUD vườn (lớp hướng dẫn chỉ vào các nút trên đó).</summary>
        public static GardenHud Hud => _hud;

        private static void BuildHud()
        {
            if (_hud != null) return;
            _hud = GardenHud.Create();
            _hud.PetPressed += () => OpenPetBook();
            _hud.CoinsPressed += CoinsPressed;
            _hud.MailPressed += OpenActionMenu;   // nút chân mèo góc dưới phải (hòm thư nằm trong menu)
            _hud.AiPressed += OpenMind;
            _hudT = 0f;
        }

        /// <summary>
        /// Mốc 5: chạm nút trò chuyện. Chủ gõ, bé kêu ngay (bong bóng trên đầu bé), có bộ não LLM thì vài giây sau bé trả lời
        /// (GardenLife hiện khi có <see cref="PetAnswered"/>). Bảng hiện 4 dòng chat gần nhất.
        /// </summary>
        private static void OpenChat()
        {
            if (!_services.TryGet(out BrainService brain)) return;
            var pets = _services.Get<PetService>();
            if (!pets.HasPet) return;
            string name = pets.Current.Name;
            GardenUi.OpenChat(name,
                () => ChatRules.Recent(brain.Data, 4, pets.Current?.Name ?? name, brain.Data?.OwnerName),
                () => brain.Answering,
                text =>
                {
                    PetLine? line = brain.Chat(text);
                    if (line.HasValue) Garden?.Life?.Talk?.Voice(line.Value, 2.6f);
                },
                ChatRules.Suggestions(name, PetService.SpeciesOf(pets.Current)));   // gợi ý có sẵn: gọi tên bé, lại đây, ngồi xuống, tiếng kêu...
        }

        /// <summary>
        /// Nút chân mèo góc dưới phải bung vòng việc với bé (chạm bé vẫn là vuốt ve / chọc bé).
        /// Mọi nút cùng màu; bé đói thì Cho ăn có nhãn nhỏ "Đang đói"; Battle pass có chấm đỏ khi có quà chờ nhận, Hòm thư khi có thư chưa đọc; Cài đặt có mục riêng, Chơi bóng bỏ khỏi menu vì quả bóng có sẵn ngoài vườn (Dat 25/12).
        /// Mỗi nút gọi đúng lối vào cũ (khay đồ ăn, biển Ra ngoài, cổng sân sau, sổ tay, hòm thư), không thêm luật mới.
        /// </summary>
        private static void OpenActionMenu()
        {
            if (Garden == null || InFight || _services == null || GardenUi.CapturesInput || _hud == null) return;
            _hud.MenuUsed();
            var pets = _services.Get<PetService>();
            var items = new List<ActionMenu.Item>();
            if (pets.HasPet && Garden.Pet != null)
            {
                bool hungry = pets.Current.Needs != null && pets.Current.Needs.Satiety < 35f;
                items.Add(new ActionMenu.Item("Cho ăn", UiIcon.Feed, () => Garden?.OpenFoodMenu(), hungry ? "Đang đói" : null));
                if (_services.TryGet(out BrainService _)) items.Add(new ActionMenu.Item("Trò chuyện", UiIcon.Chat, OpenChat));
                items.Add(new ActionMenu.Item("Ra ngoài", UiIcon.Outing, OpenAdventure));
                if (Garden.ArenaTapped != null) items.Add(new ActionMenu.Item("Đấu trường", UiIcon.Sword, () => Garden?.ArenaTapped?.Invoke()));
                if (FriendsOn) items.Add(new ActionMenu.Item("Bạn bè", UiIcon.Heart, OpenFriends, null, FriendsWaiting));
                items.Add(new ActionMenu.Item(PawAI.Core.Features.Book ? "Sổ tay" : "Nhật ký", UiIcon.Book, () => OpenPetBook()));
            }
            if (_services.TryGet(out AlbumService _)) items.Add(new ActionMenu.Item("Album", UiIcon.Camera, () => OpenAlbum()));   // kể cả lúc ấp trứng: ảnh của bé trước vẫn còn
            if (PassWaiting(out bool pass)) items.Add(new ActionMenu.Item("Battle pass", UiIcon.Pass, () => OpenPass(), null, pass));
            else items.Add(new ActionMenu.Item("Điểm danh", UiIcon.Calendar, OpenCheckIn, null, pass));   // battle pass tắt: vẫn nhận được quà ngày
            items.Add(new ActionMenu.Item("Hòm thư", UiIcon.Mail, () => OpenMail(), null, MailWaiting));
            items.Add(new ActionMenu.Item("Cài đặt", UiIcon.Gear, OpenSettings));
            ActionMenu.Toggle(_hud.MailButton, items);
        }

        /// <summary>
        /// Chạm Coin trên HUD: mở quầy hàng. Phase 1 ẩn quầy (<see cref="PawAI.Core.Features.Shop"/>): mở thẻ hạt giống (chỗ tiêu Coin còn lại),
        /// tắt cả mua hạt thì chỉ báo số Coin.
        /// </summary>
        private static void CoinsPressed()
        {
            if (PawAI.Core.Features.Shop) OpenShop();
            else if (PawAI.Core.Features.SeedShop && _services.TryGet(out FarmService _)) OpenSeeds();
            else if (_services.TryGet(out EconomyService eco)) GardenUi.Toast("Bạn có " + eco.Coins + " Coin");
        }

        /// <summary>GameBootstrap gọi mỗi frame: ẩn khi ở màn khác, cập nhật số liệu 4 lần / giây.</summary>
        public static void TickHud(float dt)
        {
            if (_hud == null || _services == null) return;
            bool show = AtGarden;
            _hud.SetVisible(show);
            if (!show) ActionMenu.Close();
            if (!show || (_hudT -= dt) > 0f) return;
            _hudT = 0.25f;
            var pets = _services.Get<PetService>();
            if (pets.HasPet)
            {
                var evo = _services.Get<EvolutionService>();
                // Phase 23: dòng phụ cho biết bé lớn tiếp khi nào (hoặc "chạm bé để lớn!"), thanh mảnh là vòng lớn
                _hud.SetPet(pets.Current.Name, GrowthText.Chip(evo, ElementSkills.StageName((int)evo.Stage)));
                _hud.SetGrowth(evo.NextStage == null ? -1f : (evo.IsEvolutionPending ? 1f : evo.ProgressToNext));
            }
            else
            {
                _hud.SetPet("Trứng mới", pets.IsEggReady ? "sắp nở rồi!" : "đang ấp...");
                _hud.SetGrowth(-1f);
            }
            _hud.SetChat(pets.HasPet);
            if (_services.TryGet(out EconomyService economy)) _hud.SetCoins(economy.Coins);
            PassWaiting(out bool pass);
            _hud.SetMailBadge(pass || MailWaiting || FriendsWaiting);
            TickFriends();
            TickCheckIn();
            TickCall();
            if (_services.TryGet(out MindHost mind) && mind.Download.Busy)
                _hud.SetAi("Đang tải bộ não AI " + Mathf.RoundToInt(mind.Download.Progress * 100f) + "%", mind.Download.Progress);
            else _hud.SetAi(null, -1f);
        }
    }
}
