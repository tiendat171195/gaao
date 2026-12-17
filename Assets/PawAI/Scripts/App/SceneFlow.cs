using System;
using System.Collections.Generic;
using PawAI.Battle;
using PawAI.Battle.View;
using PawAI.Core;
using PawAI.Economy;
using PawAI.Garden;
using PawAI.Garden.View;
using PawAI.Online;
using PawAI.Pet;
using UnityEngine;

namespace PawAI.App
{
    /// <summary>
    /// Chuyển màn: Vườn (dọc) ⇄ Sân tập / Màn đấu (ngang). Phase 5.1: quầy hàng + quảng cáo giả lập trong vườn.
    /// Phase 5.2: thẻ Phụ kiện / Trang trí trong quầy hàng.
    /// Phase 4.2 thêm PvP ở cổng đấu trường. Phase 7.2: Thám hiểm ở biển chỉ đường góc vườn.
    /// Chỉ nối UI với service — luật nằm ở BattleSession / ShopService / EconomyService / AdventureService.
    /// </summary>
    public static partial class SceneFlow
    {
        private static readonly string[] AccessoryNames = { "", "Nơ hồng", "Mũ len", "Khăn quàng", "Vương miện" };
        private static readonly string[] DecorNames = { "", "Dây đèn lồng", "Ghế gỗ", "Cối xay gió", "Vòm hoa" };
        private static readonly string[] ToyNames = { "", "Bóng cao su", "Cần lông vũ", "Máy thổi bong bóng" };
        private static readonly string[] ToyUses = { "", "vuốt để ném, bé chạy nhặt mang về", "kéo đi khắp vườn, bé đuổi theo vồ", "chạm để thổi, bé nhảy lên đớp" };

        private static int Pct(float cut) => (int)Math.Round(cut * 100f);

        /// <summary>Tác dụng của đồ trang trí (Phase 8.4) — số lấy từ PerksConfig / DailyConfig nên chỉnh số là chữ đổi theo.</summary>
        private static string DecorUse(DecorKind d)
        {
            PerksConfig p = _services.Get<PetService>().Config.Perks;
            switch (d)
            {
                case DecorKind.Lanterns: return "tối sáng ấm, bé ngủ hồi sức nhanh hơn " + Pct(p.LanternsSleepBoost) + "%";
                case DecorKind.Bench: return "bé ra ngồi nghỉ, năng lượng hao chậm " + Pct(p.BenchEnergyCut) + "%";
                case DecorKind.Windmill: return "mỗi ngày 1 túi bánh cho bé (no + vui)";
                case DecorKind.FlowerArch: return "bướm bay cho bé đuổi, vui hao chậm " + Pct(p.FlowerArchMoodCut) + "%";
                default: return "";
            }
        }

        /// <summary>Tác dụng của phụ kiện đang đeo (Phase 8.4). Không đổi chỉ số trận.</summary>
        private static string AccessoryUse(AccessoryKind a)
        {
            PerksConfig p = _services.Get<PetService>().Config.Perks;
            switch (a)
            {
                case AccessoryKind.Bow: return "vui hao chậm " + Pct(p.BowMoodCut) + "%";
                case AccessoryKind.Beanie: return "năng lượng hao chậm " + Pct(p.BeanieEnergyCut) + "%";
                case AccessoryKind.Scarf: return "no hao chậm " + Pct(p.ScarfSatietyCut) + "%";
                case AccessoryKind.Crown: return "cả 4 nhu cầu hao chậm " + Pct(p.CrownAllCut) + "%";
                default: return "";
            }
        }
        private static ServiceLocator _services;

        public static GardenScene Garden { get; private set; }
        public static BattleScene Battle { get; private set; }

        /// <summary>Màn Săn quái đang mở (Thám hiểm, Phase 9.3).</summary>
        public static HuntScene Hunt { get; private set; }

        /// <summary>Đang dạo cùng bé (màn đi dạo làm lại từ đầu; mốc 2 mới có cảnh).</summary>
        public static bool Walking { get; private set; }

        /// <summary>Màn đấu 1vs1 đang mở (người thật qua máy chủ hoặc người chơi ảo).</summary>
        public static DuelScene Duel { get; private set; }

        /// <summary>Đang ở màn đấu / Săn quái / Đi dạo (vườn tạm dừng, các thẻ trong vườn không mở).</summary>
        public static bool InFight => Battle != null || Hunt != null || Walking || Duel != null;

        public static void EnterGarden(ServiceLocator services)
        {
            if (Garden != null) return;
            _services = services;
            Garden = GardenScene.Enter(services);
            Garden.DummyTapped = OnDummyTapped;
            // Phase 1 (Features): quầy hàng + cổng đấu trường không dựng trong vườn; gác lại thì cũng không nối lối vào
            Garden.ShopTapped = Features.Shop ? OpenShop : (Action)null;
            Garden.MailboxTapped = OpenSettings;
            // 16/12: sân tập + đấu trường gộp ở sân sau: chạm cổng / biển / hình nộm đều mở sảnh chung (Tập luyện · 1vs1 · Leo tháp)
            Garden.ArenaTapped = Features.Pvp || Features.TrainingGround ? () => OpenArena(LobbyPage.Hub)
                               : Features.Tower ? () => OpenTower() : (Action)null;   // chỉ bật tháp: cổng mở thẳng bản đồ tháp
            Garden.AdventureTapped = OpenAdventure;
            if (Garden.Life != null && services.TryGet(out InstinctService instinct))   // bé ra cổng chờ đi dạo: chạm bé là đi
                Garden.Life.TapToWalk = () =>
                {
                    if (!Features.Walks || !instinct.WaitingForWalk || InFight) return false;
                    EnterWalk();
                    return true;
                };
            Garden.SeedShopTapped = OpenSeeds;   // vườn rau hết hạt / "Mua thêm hạt" (Phase 10.2)
            BuildHud();   // thanh nhỏ trên cùng: tên bé, Coin, hòm thư, tải AI (Phase 18)
            StartTutorial();   // lần đầu chơi: hướng dẫn từng bước (Phase 18)
            if (services.TryGet(out DailyService daily))   // việc mỗi ngày (Phase 7.3): báo xong nhiệm vụ / có quà
            {
                SnapshotQuests(daily);
                services.Get<EventBus>().Subscribe<DailyChanged>(_ => OnDailyChanged(daily));
                if (daily.GiftReady) GardenUi.Toast("Hòm thư có quà ngày " + daily.GiftDay + "/7 cho bạn!", 3f);
            }
            services.Get<EventBus>().Subscribe<PetEvolved>(e => OnEvolved(services));   // lên giai đoạn: báo chiêu mới mở (Phase 11)
            _inCeremony = false;
            services.Get<EventBus>().Subscribe<EvolutionCeremonyStarted>(_ => _inCeremony = true);   // lễ tiến hóa ~10s: giữ thẻ + dòng báo
            services.Get<EventBus>().Subscribe<EvolutionCeremonyDone>(_ =>
            {
                _inCeremony = false;
                FlushUnlockToast();
                FlushCareNews();
            });
            HookCare(services);   // tình thân, sổ tay, dạy trò, đi dạo (Phase 12)
            if (services.TryGet(out TipService tips))   // vào game sau 1 thời gian vắng: "trong lúc bạn vắng..."
            {
                string welcome = tips.WelcomeBack(services.Get<PetService>().LastAwayHours);
                if (welcome != null) GardenUi.Toast(welcome, 5f);
            }
        }

        /// <summary>Chạm hình nộm ở sân tập (16/12): mở sảnh sân tập &amp; đấu trường ở trang Tập luyện.</summary>
        private static void OnDummyTapped(int level)
        {
            TipDone(TipId.Training);
            OpenArena(LobbyPage.Training);
        }

        /// <summary>Sảnh trang Tập luyện: Huấn luyện (học chiêu) hoặc Đấu thử 90 giây với hình nộm cấp đó.</summary>
        private static void StartDummy(int level, bool learn)
        {
            TipDone(TipId.Training);
            if (!BattleSession.CanStart(_services.Get<PetService>(), _services.Get<HealthService>(), out string reason))
            {
                GardenUi.Toast("Thú " + reason + ".", 2.5f);
                return;
            }
            CloseLobby();
            EnterBattle(learn ? BattleMode.Training : BattleMode.BotFight, (BotLevel)level);
        }

        /// <summary>Vào màn đấu (vườn tạm dừng), xong thì quay về vườn.</summary>
        public static void EnterBattle(BattleMode mode, BotLevel level)
        {
            if (InFight || Garden == null) return;
            CancelSearch();   // đang tìm trận PvP mà vào sân tập thì thôi tìm
            var pets = _services.Get<PetService>();
            if (!BattleSession.CanStart(pets, _services.Get<HealthService>(), out string reason))
            {
                GardenUi.ShowCard("Chưa vào sân tập được", "Thú " + reason + ".");
                return;
            }
            GardenUi.Close();
            GardenUi.ClearNotices();
            PawAI.Walk.View.WalkPostcardView.HideNow();
            Garden.SetPaused(true);
            Battle = BattleScene.Enter(_services, mode, level, BattleClosed);
        }

        /// <summary>Rời màn đấu (mọi kiểu trận): mở lại vườn, báo nhiệm vụ ngày vừa xong trong trận.</summary>
        private static void BattleClosed()
        {
            Battle = null;
            Hunt = null;
            Walking = false;
            Duel = null;
            if (Garden != null) Garden.SetPaused(false);
            FlushQuestToast();
            FlushUnlockToast();
            FlushCareNews();
        }

        // ------------------------------------------------------------------
        // Việc mỗi ngày (Phase 7.3): quà mở game + 3 nhiệm vụ nhận ở hòm thư
        // ------------------------------------------------------------------

        private static bool[] _questDone = new bool[0];
        private static string _questDay;
        private static readonly List<string> _questToasts = new List<string>();

        private static void SnapshotQuests(DailyService daily)
        {
            IReadOnlyList<QuestState> q = daily.Quests;
            _questDay = daily.Today;
            _questDone = new bool[q.Count];
            for (int i = 0; i < q.Count; i++) _questDone[i] = q[i].Done;
        }

        /// <summary>Nhiệm vụ vừa xong: báo ngay ở vườn; đang đấu thì để lúc về vườn mới báo.</summary>
        private static void OnDailyChanged(DailyService daily)
        {
            IReadOnlyList<QuestState> q = daily.Quests;
            if (Features.Quests && daily.Today == _questDay && q.Count == _questDone.Length)   // Phase 1 ẩn nhiệm vụ: không báo xong
                for (int i = 0; i < q.Count; i++)
                    if (q[i].Done && !_questDone[i]) _questToasts.Add(DailyService.QuestText(q[i]));
            SnapshotQuests(daily);
            if (!InFight) FlushQuestToast();
        }

        private static string _unlockToast;

        /// <summary>Đang làm lễ tiến hóa (~10 giây): thẻ "bé đã thành ..." và dòng báo chiêu mới chờ lễ xong mới hiện.</summary>
        private static bool _inCeremony;

        /// <summary>Bé vừa tiến hóa: báo chiêu vừa mở (đang đấu thì để lúc về vườn mới báo).</summary>
        private static void OnEvolved(ServiceLocator services)
        {
            string text = FormSkills.UnlockText(BattleSession.KitOf(services.Get<EvolutionService>()));   // Phase 20: tên dạng + chiêu riêng
            if (string.IsNullOrEmpty(text)) return;
            _unlockToast = text;
            if (!InFight) FlushUnlockToast();
        }

        private static void FlushUnlockToast()
        {
            if (string.IsNullOrEmpty(_unlockToast) || Garden == null || _inCeremony) return;
            GardenUi.Toast(_unlockToast, 5f);
            _unlockToast = null;
        }

        private static void FlushQuestToast()
        {
            if (_questToasts.Count == 0 || Garden == null) return;
            GardenUi.Toast("Xong nhiệm vụ: " + string.Join(" · ", _questToasts) + ". Mở hòm thư nhận Coin!", 3.5f);
            _questToasts.Clear();
        }

        /// <summary>Thẻ nhiệm vụ hôm nay: mỗi nhiệm vụ 1 dòng (xong thì bấm nhận Coin), thưởng thêm khi xong cả 3.</summary>
        private static void OpenQuests()
        {
            var daily = _services.Get<DailyService>();
            IReadOnlyList<QuestState> quests = daily.Quests;
            var labels = new List<string>();
            var enabled = new List<bool>();
            var actions = new List<Action>();
            for (int i = 0; i < quests.Count; i++)
            {
                QuestState q = quests[i];
                int qi = i;
                string text = DailyService.QuestText(q);
                if (q.Claimed) labels.Add("Đã nhận: " + text);
                else if (q.Done) labels.Add("Nhận +" + q.Coins + " Coin: " + text);
                else labels.Add(text + " · " + q.Progress + "/" + q.Target + " · +" + q.Coins + " Coin");
                enabled.Add(daily.CanClaim(i));
                actions.Add(() =>
                {
                    int coins = daily.Claim(qi);
                    if (coins > 0) GardenUi.Toast("+" + coins + " Coin");
                    OpenQuests();
                });
            }
            labels.Add(daily.BonusReady ? "Nhận thưởng xong cả 3: +" + daily.Config.AllDoneBonusCoins + " Coin"
                                        : "Xong cả 3 nhiệm vụ: thêm +" + daily.Config.AllDoneBonusCoins + " Coin");
            enabled.Add(daily.BonusReady);
            actions.Add(() =>
            {
                int coins = daily.ClaimBonus();
                if (coins > 0) GardenUi.Toast("+" + coins + " Coin · giỏi lắm!");
                OpenQuests();
            });
            int swap = SwapCandidate(daily);   // Phase 12: mỗi ngày đổi được 1 nhiệm vụ (ưu tiên nhiệm vụ đấu) sang 1 việc chăm bé
            if (swap >= 0)
            {
                labels.Add("Đổi nhiệm vụ \"" + DailyService.QuestText(quests[swap]) + "\" sang việc chăm bé");
                enabled.Add(true);
                actions.Add(() =>
                {
                    if (daily.Swap(swap)) GardenUi.Toast("Nhiệm vụ mới: " + DailyService.QuestText(daily.Quests[swap]), 3f);
                    OpenQuests();
                });
            }
            labels.Add("Quay lại");
            enabled.Add(true);
            actions.Add(OpenSettings);
            string body = "Đã xong " + daily.DoneCount + "/" + quests.Count + " · nhiệm vụ mới mỗi ngày\n" +
                          "Kho báu trong vườn hôm nay còn " + daily.DigsLeft;
            GardenUi.ShowChoice("Nhiệm vụ hôm nay", body, labels.ToArray(), i => actions[i]?.Invoke(), enabled.ToArray());
        }

        /// <summary>Nhiệm vụ nên gợi ý đổi: nhiệm vụ đấu chưa xong (người thích chăm bé không phải đánh nhau), không có thì -1.</summary>
        private static int SwapCandidate(DailyService daily)
        {
            IReadOnlyList<QuestState> q = daily.Quests;
            for (int i = 0; i < q.Count; i++)
            {
                QuestKind k = q[i].Kind;
                bool battle = k == QuestKind.WinAdventure || k == QuestKind.AdventureStar || k == QuestKind.WinBattle || k == QuestKind.PlayPvp ||
                              k == QuestKind.Hunt;
                if (battle && daily.CanSwap(i)) return i;
            }
            return -1;
        }

        // ------------------------------------------------------------------
        // Thám hiểm (Phase 7.2): biển chỉ đường góc sau bên trái vườn
        // ------------------------------------------------------------------

        private static readonly string[] DifficultyNames = { "Dễ", "Vừa", "Khó", "Rất khó" };

        private static string StarText(int n) => new string('★', Mathf.Clamp(n, 0, 3)) + new string('☆', 3 - Mathf.Clamp(n, 0, 3));

        /// <summary>
        /// Chạm biển chỉ đường góc vườn (Phase 12.4): chọn Đi dạo cùng bé (thư giãn, không quái) hay Săn quái rừng (Thám hiểm).
        /// </summary>
        public static void OpenAdventure()
        {
            if (Garden == null || InFight) return;
            TipDone(TipId.Adventure);
            if (!Features.Walks || !_services.TryGet(out WalkService _))   // Phase 1: chưa có đi dạo → vào thẳng bản đồ Săn quái
            {
                OpenHuntMap();
                return;
            }
            GardenUi.ShowChoice("Ra ngoài chơi", "Dạo cùng bé một vòng đồi cỏ và suối (không quái, không vội), hay đi săn quái rừng?",
                                new[] { "Đi dạo", "Săn quái (Thám hiểm)", "Thôi" }, i =>
                                {
                                    if (i == 0) EnterWalk();
                                    else if (i == 1) OpenHuntMap();
                                });
        }

        /// <summary>Bản đồ Săn quái: tổng sao, nút "Đánh tiếp" màn kế, 5 vùng (vùng chưa mở xám).</summary>
        public static void OpenHuntMap()
        {
            if (Garden == null || InFight || !_services.TryGet(out AdventureService adv)) return;
            var pets = _services.Get<PetService>();
            var labels = new List<string>();
            var enabled = new List<bool>();
            var actions = new List<Action>();
            int next = adv.NextStage;
            if (next >= 0)
            {
                AdventureStage ns = adv.Stages[next];
                labels.Add("Đánh tiếp: " + ns.Code + " " + ns.Creature + " · " + DifficultyNames[(int)adv.DifficultyOf(next)]);
                enabled.Add(true);
                actions.Add(() => OpenStage(next));
            }
            foreach (AdventureRegion r in adv.Regions)
            {
                bool open = adv.IsRegionUnlocked(r.Index);
                int ri = r.Index;
                labels.Add((ri + 1) + ". " + r.Name + " · ★ " + adv.RegionStars(ri) + "/" + r.StageCount * 3 + (open ? "" : " (khóa)"));
                enabled.Add(open);
                actions.Add(() => OpenRegion(ri));
            }
            labels.Add("Sổ tay quái rừng · đã gặp " + adv.MetCount + " loài");   // Phase 10.3
            enabled.Add(true);
            actions.Add(OpenBestiary);
            labels.Add("Thôi");
            enabled.Add(true);
            actions.Add(null);
            float energy = pets.HasPet ? pets.Current.Needs.Energy : 0f;
            string body = "Săn quái rừng theo từng đợt · tổng ★ " + adv.TotalStars + "/" + adv.MaxStars + " · năng lượng bé " + energy.ToString("0") + "/100" +
                          " (mỗi lần săn tốn " + new BattleSessionConfig().FightEnergyCost.ToString("0") + ")\n" +
                          "Thắng = 1 sao · còn ≥ 40% máu = 2 sao · ≥ 70% = 3 sao. Hạ trùm để mở vùng sau.";
            GardenUi.ShowChoice("Thám hiểm", body, labels.ToArray(), i => actions[i]?.Invoke(), enabled.ToArray());
        }

        /// <summary>1 vùng: 5 màn với sao + độ khó so với bé (màn chưa mở xám), Quay lại.</summary>
        private static void OpenRegion(int region)
        {
            var adv = _services.Get<AdventureService>();
            AdventureRegion r = adv.Regions[region];
            var labels = new List<string>();
            var enabled = new List<bool>();
            for (int k = 0; k < r.StageCount; k++)
            {
                int i = r.FirstStage + k;
                AdventureStage s = adv.Stages[i];
                bool open = adv.IsUnlocked(i);
                labels.Add(s.Code + " " + (s.Boss ? "TRÙM " : "") + s.Creature + " · " + StarText(adv.StarsOf(i)) +
                           (open ? " · " + DifficultyNames[(int)adv.DifficultyOf(i)] : " (khóa)"));
                enabled.Add(open);
            }
            labels.Add("Quay lại");
            enabled.Add(true);
            EvolutionStage last = adv.Stages[r.FirstStage + r.StageCount - 1].Stage;
            string body = r.Blurb + "\nSinh vật mạnh ngang bé giai đoạn " + r.Stage + (last != r.Stage ? " → " + last : "") + ".";
            GardenUi.ShowChoice(r.Name, body, labels.ToArray(), i =>
            {
                if (i < r.StageCount) OpenStage(r.FirstStage + i);
                else OpenHuntMap();
            }, enabled.ToArray());
        }

        /// <summary>1 màn: quái sẽ gặp, độ khó, thưởng, cách đánh; Đi săn! (xám kèm lý do nếu bé chưa đi được).</summary>
        private static void OpenStage(int stage)
        {
            var adv = _services.Get<AdventureService>();
            AdventureStage s = adv.Stages[stage];
            AdventureConfig c = adv.Config;
            int stars = adv.StarsOf(stage);
            string reward = stars == 0 ? "Thắng lần đầu: +" + s.Coins + " Coin" + (s.Boss ? " + mở vùng sau" : "")
                          : stars < 3 ? "Mỗi sao mới: +" + Mathf.RoundToInt(s.Coins * c.NewStarCoinFactor) + " Coin"
                          : "Đủ 3 sao · thắng lại: +" + Mathf.Max(1, Mathf.RoundToInt(s.Coins * c.RepeatCoinFactor)) + " Coin";
            HuntPlan plan = adv.PlanFor(stage);
            var names = new List<string>();
            foreach (MonsterKind k in plan.Kinds) names.Add(MonsterBook.Get(k).Name);
            var seeds = new List<string>();
            FarmService farm = _services.TryGet(out FarmService f) ? f : null;
            if (farm != null)
                foreach (CropKind k in HuntLoot.SeedsOf(s.Region)) seeds.Add(farm.Def(k).Name);
            string drops = farm == null ? "" : "\nQuái hay rơi hạt " + string.Join(", ", seeds) +
                           (s.Boss ? " · trùm rơi " + adv.Loot.BossSeeds + " hạt " + farm.Def(HuntLoot.BossSeed(s.Region)).Name : "");
            string body = "Mục tiêu: " + plan.GoalText + "\n" + (s.Boss ? "TRÙM vùng · " : "") + "Độ khó với bé: " + DifficultyNames[(int)adv.DifficultyOf(stage)] +
                          " · " + StarText(stars) + "\n" + reward + "\nGặp: " + string.Join(", ", names) + " · " + plan.Waves.Count + " đợt" +
                          (plan.Goal == HuntGoal.Collect ? " (quái ra liên tục)" : ", " + plan.TotalMonsters + " con") + drops + "\nKéo để chạy né vùng đỏ · thả tay bé tự đánh · " +
                          HuntSkills.Describe(BattleSession.KitOf(_services.Get<EvolutionService>()));
            bool ok = adv.CanStart(stage, out string reason);
            if (!ok) body += "\nChưa đi được: " + reason + ".";
            GardenUi.ShowChoice(s.Code + " · " + s.Creature, body, new[] { "Đi săn!", "Quay lại" }, i =>
            {
                if (i == 0) EnterAdventure(stage);
                else OpenRegion(s.Region);
            }, new[] { ok, true });
        }

        /// <summary>
        /// Đi Săn quái 1 màn Thám hiểm (Phase 9.3, vườn tạm dừng). Hết trận: sao + Coin ở thẻ kết quả, nút Đánh lại,
        /// thắng mà có màn sau đã mở + bé đủ sức thì thêm nút Đánh tiếp.
        /// </summary>
        public static void EnterAdventure(int stage)
        {
            if (InFight || Garden == null || !_services.TryGet(out AdventureService adv)) return;
            if (!adv.CanStart(stage, out string reason))
            {
                GardenUi.ShowCard("Chưa đi được", "Chưa vào màn này được: " + reason + ".");
                return;
            }
            CancelSearch();   // đang tìm trận PvP mà đi săn thì thôi tìm
            AdventureStage s = adv.Stages[stage];
            AdventureRegion r = adv.Regions[s.Region];
            var opt = new HuntOptions
            {
                Stage = stage,
                Code = s.Code,
                Title = s.Creature + (s.Boss ? " · TRÙM" : ""),
                RegionName = r.Name,
                Lines = h => AdventureLines(adv, h),
                Again = () => EnterAdventure(stage),
                Next = h =>
                {
                    int next = h.Won ? adv.NextAfter(stage) : -1;
                    if (next < 0 || !adv.CanStart(next, out _)) return default;   // chưa mở / bé mệt: không có nút (thẻ có ghi lý do)
                    return new KeyValuePair<string, Action>("Đánh tiếp " + adv.Stages[next].Code, () => EnterAdventure(next));
                },
            };
            GardenUi.Close();
            GardenUi.ClearNotices();
            PawAI.Walk.View.WalkPostcardView.HideNow();
            Garden.SetPaused(true);
            Hunt = HuntScene.Enter(_services, opt, BattleClosed);
        }

        private static List<string> AdventureLines(AdventureService adv, HuntSession h)
        {
            var lines = new List<string>();
            AdventureResult r = h?.Result;
            if (r == null) return lines;
            AdventureStage s = adv.Stages[r.Stage];
            LootLines(h, lines);   // hạt giống nhặt được + thưởng sổ tay (thua cũng giữ, Phase 10.3)
            if (!r.Won)
            {
                lines.Insert(0, "Chưa qua được " + s.Creature);
                lines.Add("Thấy vùng đỏ dưới chân thì kéo để chạy ra (vòng = chạy xa tâm, vệt = bước ngang), đứng yên ngoài vùng đỏ để bé tự đánh");
                return lines;
            }
            lines.Add(StarText(r.Stars) + (r.NewStars > 0 ? "  (+" + r.NewStars + " sao mới)" : ""));
            if (r.Coins > 0) lines.Add("+" + r.Coins + " Coin");
            if (r.UnlockedRegion >= 0) lines.Add("Mở vùng mới: " + adv.Regions[r.UnlockedRegion].Name + "!");
            else if (r.FirstClear && r.Stage + 1 < adv.Stages.Count && adv.Stages[r.Stage + 1].Region == s.Region)
                lines.Add("Mở màn " + adv.Stages[r.Stage + 1].Code);
            int next = adv.NextAfter(r.Stage);
            if (next >= 0 && !adv.CanStart(next, out string why)) lines.Add("Màn sau chưa đi được: " + why);
            return lines;
        }

        /// <summary>Thẻ kết quả: "Nhặt được 2 hạt Dâu tây, 1 hạt Cà rốt" + "Sổ tay: Chất Nhờn 10 con · +20 Coin".</summary>
        private static void LootLines(HuntSession h, List<string> lines)
        {
            if (h.Drops.Count > 0 && _services.TryGet(out FarmService farm))
            {
                var count = new int[FarmService.Kinds.Length];
                foreach (SeedDrop d in h.Drops) count[(int)d.Kind] += d.Count;
                var parts = new List<string>();
                foreach (CropKind k in FarmService.Kinds)
                    if (count[(int)k] > 0) parts.Add(count[(int)k] + " hạt " + farm.Def(k).Name);
                lines.Add("Nhặt được " + string.Join(", ", parts) + " → gieo ở vườn rau");
            }
            foreach (BookReward b in h.BookRewards)
                lines.Add("Sổ tay: " + MonsterBook.Get(b.Kind).Name + (b.Milestone == 1 ? " lần đầu gặp" : " " + b.Milestone + " con") +
                          (b.Coins > 0 ? " · +" + b.Coins + " Coin" : ""));
        }

        /// <summary>Sổ tay quái rừng (Phase 10.3): loài đã gặp (số con đã hạ, mốc thưởng kế), loài chưa gặp hiện "???" + vùng có nó.</summary>
        private static void OpenBestiary()
        {
            var adv = _services.Get<AdventureService>();
            var lines = new List<string>();
            int shown = 0;
            foreach (MonsterKind k in AdventureService.BookKinds)
            {
                MonsterDef d = MonsterBook.Get(k);
                int region = HuntPlan.FirstRegionOf(k);
                if ((region < 0 || region >= adv.Regions.Count) && !adv.HasMet(k)) continue;   // loài của chương chưa có (Phase 24: 3 chương)
                shown++;
                string where = region >= 0 && region < adv.Regions.Count ? adv.Regions[region].Name : "?";
                if (!adv.HasMet(k))
                {
                    lines.Add("??? " + (d.Boss ? "(trùm) " : "") + "· chưa gặp · ở " + where);
                    continue;
                }
                (int need, int coins) = adv.NextMilestone(k);
                lines.Add((d.Boss ? "TRÙM " : "") + d.Name + " · đã hạ " + adv.KillsOf(k) +
                          (need > 0 ? " · mốc " + need + " con: +" + coins + " Coin" : " · đủ mọi mốc") + " · " + where);
            }
            string body = "Hạ đủ số con mỗi loài thì được thưởng Coin (lần đầu gặp cũng có quà).\n" + string.Join("\n", lines);
            GardenUi.ShowChoice("Sổ tay quái rừng · " + adv.MetCount + "/" + shown, body,
                                new[] { "Quay lại", "Thôi" }, i => { if (i == 0) OpenHuntMap(); });
        }

        // ------------------------------------------------------------------
        // Quầy hàng (Phase 5.1)
        // ------------------------------------------------------------------

        /// <summary>Chạm quầy hàng: thẻ có số Coin, 3 món dùng ngay (xám nếu chưa mua được), Phụ kiện, Trang trí, 2 kiểu quảng cáo, Thôi.</summary>
        public static void OpenShop()
        {
            if (Garden == null || InFight) return;
            TipDone(TipId.Shop);
            TutorialDid(TutorialSignal.ShopOpened);
            var shop = _services.Get<ShopService>();
            var eco = _services.Get<EconomyService>();
            EconomyConfig e = eco.Config;
            var labels = new List<string>();
            var enabled = new List<bool>();
            var actions = new List<Action>();
            foreach (ShopItem item in ShopService.Items)
            {
                ShopRefusal r = shop.Check(item);
                labels.Add(ItemName(item) + " · " + shop.PriceOf(item) + " Coin" + (r == ShopRefusal.None ? "" : " (" + Why(r, item) + ")"));
                enabled.Add(r == ShopRefusal.None);
                actions.Add(() => Buy(item));
            }
            if (_services.TryGet(out FarmService _))   // vườn rau (Phase 10.2)
            {
                labels.Add("Hạt giống cho vườn rau...");
                enabled.Add(true);
                actions.Add(OpenSeeds);
            }
            labels.Add("Đồ chơi cho bé...");
            enabled.Add(true);
            actions.Add(OpenToys);
            labels.Add("Phụ kiện cho bé...");
            enabled.Add(true);
            actions.Add(OpenAccessories);
            labels.Add("Trang trí vườn...");
            enabled.Add(true);
            actions.Add(OpenDecor);
            AdRefusal coinAd = eco.CanWatchAd(AdReward.Coins);
            labels.Add("Xem quảng cáo: +" + e.AdCoins + " Coin" + AdNote(coinAd));
            enabled.Add(coinAd == AdRefusal.None);
            actions.Add(() => WatchAd(AdReward.Coins));
            AdRefusal energyAd = eco.CanWatchAd(AdReward.Energy);
            labels.Add("Xem quảng cáo: +" + e.AdEnergy.ToString("0") + " năng lượng" + AdNote(energyAd));
            enabled.Add(energyAd == AdRefusal.None);
            actions.Add(() => WatchAd(AdReward.Energy));
            labels.Add("Thôi");
            enabled.Add(true);
            actions.Add(null);
            string body = "Bạn có " + eco.Coins + " Coin · quảng cáo còn " + eco.AdsLeftToday + "/" + eco.MaxAdsPerDay + " lượt hôm nay\n" +
                          "Đồ ăn thường ở chòi ăn vẫn miễn phí";
            GardenUi.ShowChoice("Quầy hàng", body, labels.ToArray(), i => actions[i]?.Invoke(), enabled.ToArray());
        }

        private static void Buy(ShopItem item)
        {
            var shop = _services.Get<ShopService>();
            int price = shop.PriceOf(item);
            ShopRefusal r = shop.Buy(item);
            if (r != ShopRefusal.None)
            {
                GardenUi.Toast("Chưa mua được: " + Why(r, item));
                return;
            }
            PetController pet = Garden != null ? Garden.Pet : null;
            if (pet != null && pet.Avatar != null) pet.Avatar.PlayEat();   // bé ăn bánh / uống nước / uống thuốc ngay
            ShopStallView stall = pet != null ? UnityEngine.Object.FindAnyObjectByType<ShopStallView>() : null;
            if (stall != null)   // có model ngoài Prop_Treat / Prop_Drink / Prop_Medicine: món bay từ quầy vào miệng bé
                PawAI.Core.Unity.PropFly.Launch(item == ShopItem.Treat ? "Prop_Treat" : item == ShopItem.Medicine ? "Prop_Medicine" : "Prop_Drink",
                                                Garden.transform, stall.transform.position + Vector3.up * 1.1f, () => pet != null ? pet.MouthPosition : Vector3.zero, 0.6f, 0f, 0.8f);
            PawAI.Core.Unity.Sfx.PlayVaried(item == ShopItem.Treat ? PawAI.Core.Audio.SoundId.Munch : PawAI.Core.Audio.SoundId.Gulp, 0.5f);
            GardenUi.Toast(ItemName(item) + ": -" + price + " Coin · còn " + _services.Get<EconomyService>().Coins + " Coin");
        }

        // ------------------------------------------------------------------
        // Cổng đấu trường = PvP (Phase 4). Có máy chủ riêng: ghép + chạy trận + tính Elo ở máy chủ.
        // Chưa cấu hình máy chủ: mạng giả lập trên máy (người chơi ảo, Elo tính trên máy).
        // ------------------------------------------------------------------

        private static ArenaLobby _lobby;

        /// <summary>Mở sảnh sân tập &amp; đấu trường (16/12): trang chung 3 thẻ Tập luyện · 1vs1 · Leo tháp, hoặc thẳng trang 1vs1
        /// (huy hiệu bậc, Elo, thắng / thua, mùa, thẻ bé + nút Tìm trận / Đấu tập) như trước.</summary>
        public static void OpenArena() => OpenArena(LobbyPage.Hub);

        public static void OpenArena(LobbyPage page)
        {
            if (Garden == null || InFight) return;
            if (page != LobbyPage.Training) TipDone(TipId.Arena);
            GardenUi.Close();
            if (_lobby != null) _lobby.Close();
            _lobby = ArenaLobby.Open(LobbyInfo(), StartSearch, EnterDuelPractice, CloseLobby, Features.Tower ? () => OpenTower(-1, true) : (Action)null,
                                     Features.TrainingGround ? StartDummy : (Action<int, bool>)null, () => { CloseLobby(); OpenSkillBook(0); }, page);
        }

        private static void CloseLobby()
        {
            CancelSearch();
            if (_lobby != null) _lobby.Close();
            _lobby = null;
        }

        private static ArenaLobbyInfo LobbyInfo()
        {
            var rank = _services.Get<RankService>();
            var cfg = _services.Get<GameConfig>();
            var evo = _services.Get<EvolutionService>();
            var pets = _services.Get<PetService>();
            RankData d = rank.Current;
            RankTier tier = rank.Tier;
            int daysLeft = Math.Max(0, (int)Math.Ceiling((rank.SeasonEndsUtc - _services.Get<ITimeProvider>().UtcNow).TotalDays));
            string server = null;
            if (_services.TryGet(out OnlineService online))
                server = online.State == OnlineState.Online ? "Máy chủ: đã nối · " + online.Name
                       : online.State == OnlineState.Connecting ? "Máy chủ: đang nối..." : "Máy chủ: chưa nối được";
            bool can = RankService.CanPlayRanked(pets, _services.Get<HealthService>(), out string reason);
            bool trainable = BattleSession.CanStart(pets, _services.Get<HealthService>(), out string trainWhy);
            BattleKit kit = BattleSession.KitOf(evo);
            return new ArenaLobbyInfo
            {
                Tier = TierName(tier),
                TierIndex = Math.Max(0, (int)tier - 1),
                Elo = rank.Elo,
                TierFrom = TierStart(tier, cfg.Rank),
                TierTo = tier >= RankTier.Master ? 0 : TierStart(tier + 1, cfg.Rank),
                NextTier = tier >= RankTier.Master ? "" : TierName(tier + 1),
                Wins = d.Wins,
                Losses = d.Losses,
                Season = "Mùa " + rank.Season + " · còn " + daysLeft + " ngày",
                Server = server,
                WinCoins = cfg.Economy.PvpWinCoins,
                PetName = pets.HasPet ? pets.Current.Name : "Bé",
                Element = kit.Element,
                PetLine = DuelScene.KitLine(kit),
                Power = Mathf.RoundToInt(evo.Power),
                CanFight = can,
                Cant = reason,
                TowerLine = Features.Tower && _services.TryGet(out TowerService tower) ? "Tầng " + tower.NextFloor + " · ★ " + tower.TotalStars : null,
                Training = Features.TrainingGround,
                Pvp = Features.Pvp,
                DummyLines = DummyLines(cfg),
                SkillLine = SkillLine(evo),
                CanTrain = trainable,
                CantTrain = trainWhy,
            };
        }

        private static string[] DummyLines(GameConfig cfg)
        {
            int[] wins = cfg.Economy.BotWinCoins;
            var lines = new string[3];
            for (int i = 0; i < 3; i++)
                lines[i] = "Đấu thử thắng +" + (wins.Length > 0 ? wins[Mathf.Clamp(i, 0, wins.Length - 1)] : 0) + " Coin";
            return lines;
        }

        private static string SkillLine(EvolutionService evo)
        {
            bool[] m = evo.LearnedMask();
            if (m == null || m.Length == 0) return null;
            int n = 0;
            foreach (bool b in m) if (b) n++;
            return "thuộc " + n + "/" + m.Length + " chiêu";
        }

        private static int TierStart(RankTier t, RankConfig c) =>
            t >= RankTier.Master ? c.MasterAt : t == RankTier.Diamond ? c.DiamondAt : t == RankTier.Gold ? c.GoldAt : t == RankTier.Silver ? c.SilverAt : 0;

        /// <summary>Xếp hàng tìm đối thủ (Elo ±100, lực chiến ±10%; 30 giây nới khoảng; vắng người thì người chơi ảo, mọi hệ).</summary>
        private static void StartSearch()
        {
            var net = _services.Get<INetworkManager>();
            var pets = _services.Get<PetService>();
            var evo = _services.Get<EvolutionService>();
            var rank = _services.Get<RankService>();
            if (_lobby == null) return;
            if (!RankService.CanPlayRanked(pets, _services.Get<HealthService>(), out _))
            {
                _lobby.ShowHome(LobbyInfo());
                return;
            }
            // trạng thái sót từ trận trước (vd màn đấu lỗi giữa chừng không kịp LeaveMatch): không dọn thì FindMatch bỏ qua / ném lỗi
            // và nút "Tìm trận" bấm không ăn. Đang không ở trận nào nên trả về Online cho chắc.
            if (net.State == NetworkState.InMatch) net.LeaveMatch();
            else if (net.State == NetworkState.Searching)
            {
                net.MatchFound -= OnMatchFound;
                net.CancelFindMatch();
            }
            if (net.State != NetworkState.Online)
            {
                if (net is LocalNetworkManager) net.Connect("local", null);   // giả lập: nối ngay
                else
                {
                    ConnectThenSearch(net);
                    return;
                }
            }
            if (net.State != NetworkState.Online) return;
            PetStats ps = evo.Stats;
            bool[] learned = evo.LearnedMask();
            int mask = 0;
            for (int i = 0; i < learned.Length; i++) if (learned[i]) mask |= 1 << i;
            var ticket = new MatchTicket
            {
                Name = "Bạn",
                PetName = pets.Current.Name,
                DnaCode = pets.DnaCode,
                Elo = rank.Elo,
                Power = ps.Power,
                Stage = pets.Current.Growth.Stage,
                Stats = new FighterStats(ps.Hp, ps.Atk, ps.Def, ps.Spd, ps.Crit),
                LearnedMask = mask,
                // đối thủ dựng đúng dáng thú mình; máy chủ dựng bộ chiêu từ Stage + Form (Baby chưa có hệ, như BattleSession.KitOf)
                Form = evo.Stage == EvolutionStage.Baby ? AdultForm.None : evo.Stage >= EvolutionStage.Adult ? evo.Form : evo.LeaningForm,
                Accessory = pets.Cosmetics?.Equipped ?? AccessoryKind.None,
            };
            net.MatchFound -= OnMatchFound;
            net.MatchFound += OnMatchFound;
            net.FindMatch(ticket);
            ShowSearching();
        }

        /// <summary>
        /// Máy chủ riêng: chờ tài khoản đăng nhập xong + nối WebSocket, rồi mới tìm trận.
        /// Lỗi / quá 12 giây: báo lý do + gợi ý đấu tập với bot.
        /// </summary>
        private static void ConnectThenSearch(INetworkManager net)
        {
            _services.TryGet(out OnlineService online);
            if (online != null && online.State == OnlineState.Offline) online.OnResume();   // thử nối lại ngay
            float started = Time.realtimeSinceStartup;
            bool asked = false, done = false;
            ArenaLobby lobby = _lobby;
            lobby.ShowSearching("ĐANG NỐI MÁY CHỦ", () =>
            {
                if (!done && !asked && (online == null || online.State == OnlineState.Online))
                {
                    asked = true;
                    net.Connect(null, ok =>
                    {
                        if (done || _lobby != lobby || InFight) return;   // đã hủy / đã sang màn khác
                        done = true;
                        if (ok) StartSearch();
                        else ShowConnectFailed(net);
                    });
                }
                // chờ tài khoản tối đa 12 giây; đã hỏi nối mà máy chủ nhận kết nối nhưng không chào lại thì thêm tối đa 13 giây — không treo mãi
                if (!done && Time.realtimeSinceStartup - started > (asked ? 25f : 12f))
                {
                    done = true;
                    if (asked && net.State == NetworkState.Connecting) net.Disconnect();   // bỏ lần nối đang treo (callback sau đó bị `done` chặn)
                    ShowConnectFailed(net);
                }
                return new ArenaSearchState { HideTimer = true, Line = "Chờ chút nhé..." };
            }, () =>
            {
                done = true;
                lobby.ShowHome(LobbyInfo());
            }, EnterDuelPractice);
        }

        private static void ShowConnectFailed(INetworkManager net)
        {
            if (_lobby == null) return;
            string why = net is ServerNetworkManager s && !string.IsNullOrEmpty(s.LastError) ? s.LastError
                       : _services.TryGet(out OnlineService online) && !string.IsNullOrEmpty(online.LastError) ? online.LastError
                       : "Không kết nối được máy chủ";
            _lobby.ShowMessage("CHƯA VÀO ĐƯỢC", why + "\n\nĐấu tập với bot trong lúc chờ nhé?", "Đấu tập với bot", EnterDuelPractice);
        }

        private static void ShowSearching()
        {
            var net = _services.Get<INetworkManager>();
            var cfg = _services.Get<GameConfig>().Matchmaking;
            int elo = _services.Get<RankService>().Elo;
            _lobby.ShowSearching("ĐANG TÌM ĐỐI THỦ", () =>
            {
                // máy chủ rớt giữa lúc tìm, hoặc máy chủ từ chối vé (vd chỉ số thú không hợp lệ)
                if (net.State != NetworkState.Searching && net.State != NetworkState.InMatch)
                {
                    net.MatchFound -= OnMatchFound;
                    ShowConnectFailed(net);
                    return default;
                }
                double t = net.SearchSeconds;
                MatchSearchStatus status = net.SearchStatus;
                return new ArenaSearchState
                {
                    Seconds = (float)t,
                    Line = "Elo " + elo + " ±" + MatchmakingRules.EloWindow(t, cfg) + " · lực chiến ±" + Mathf.RoundToInt(MatchmakingRules.PowerWindow(t, cfg) * 100f) + "%",
                    Note = status == MatchSearchStatus.SuggestBot ? "Chưa thấy ai hợp — đấu tập trong lúc chờ?"
                         : status == MatchSearchStatus.Widened ? "Đã nới khoảng tìm" : "",
                    SuggestPractice = status == MatchSearchStatus.SuggestBot,
                };
            }, () =>
            {
                CancelSearch();
                _lobby?.ShowHome(LobbyInfo());
            }, () =>
            {
                CancelSearch();
                EnterDuelPractice();
            });
        }

        private static void CancelSearch()
        {
            if (!_services.TryGet(out INetworkManager net) || net.State != NetworkState.Searching) return;
            net.MatchFound -= OnMatchFound;
            net.CancelFindMatch();
        }

        /// <summary>Ghép được: sảnh lật thẻ "?" thành đối thủ (bậc, Elo, loài · hệ, khắc hệ) ~1,6 giây rồi vào trận (màn VS ở đầu trận).</summary>
        private static void OnMatchFound(MatchInfo match)
        {
            var net = _services.Get<INetworkManager>();
            net.MatchFound -= OnMatchFound;
            if (!CanEnterDuel(net)) return;
            OpponentInfo o = match.Opponent;
            if (_lobby == null)
            {
                EnterRanked(match);
                return;
            }
            BattleKit kit = BattleKit.For((int)o.Stage, (int)o.Form, o.DnaCode);
            _lobby.ShowFound(new ArenaFoe
            {
                PetName = o.PetName,
                Player = o.Name,
                Tier = TierName(o.Elo),
                Elo = o.Elo,
                Power = Mathf.RoundToInt(o.Power),
                Element = kit.Element,
                Line = DuelScene.KitLine(kit),
            }, 1.6f, () => EnterRanked(match));
        }

        /// <summary>Còn vào trận được không (vườn còn, chưa ở trận khác, thú khỏe); không thì rời trận + báo.</summary>
        private static bool CanEnterDuel(INetworkManager net)
        {
            string reason = null;
            if (Garden != null && !InFight && RankService.CanPlayRanked(_services.Get<PetService>(), _services.Get<HealthService>(), out reason)) return true;
            net?.LeaveMatch();   // thú vừa ốm / ngủ / mất trong lúc tìm, hoặc đang ở trận khác
            if (!InFight)
            {
                if (_lobby != null) _lobby.ShowHome(LobbyInfo());
                GardenUi.Toast("Hủy trận: thú " + (reason ?? "không đấu được lúc này"));
            }
            return false;
        }

        /// <summary>
        /// Vào trận 1vs1 xếp hạng (màn dọc, camera nghiêng 45°). Cùng 1 trận cho mọi đối thủ, chỉ khác bên điều khiển đối thủ:
        /// qua máy chủ = RemoteController theo lệnh máy chủ chốt; mạng giả lập = người chơi ảo (BotController) chạy trên máy.
        /// Hết trận: RankService tính Elo + Coin (qua máy chủ thì chép số máy chủ gửi về), thẻ kết quả hiện thay đổi.
        /// </summary>
        private static void EnterRanked(MatchInfo match)
        {
            var net = _services.Get<INetworkManager>();
            if (!CanEnterDuel(net)) return;
            StartDuel(match.Opponent, match.Seed, match.Feed, false);
        }

        /// <summary>
        /// Đấu tập 1vs1 với bot (cùng trận, cùng luật): đối thủ ngẫu nhiên mọi loài / hệ, quanh lực chiến + Elo của mình,
        /// không tính Elo / Coin, vẫn tốn sức như 1 trận. Nút ở sảnh đấu trường + bảng DEV.
        /// </summary>
        public static void EnterDuelPractice()
        {
            if (Garden == null || InFight) return;
            CancelSearch();
            if (!RankService.CanPlayRanked(_services.Get<PetService>(), _services.Get<HealthService>(), out string reason))
            {
                GardenUi.Toast("Chưa đấu được: thú " + reason);
                return;
            }
            var evo = _services.Get<EvolutionService>();
            var cfg = _services.Get<GameConfig>();
            ulong seed = (ulong)DateTime.UtcNow.Ticks;
            var rng = new SeededRandom(seed, 11UL);
            float power = evo.Power * (float)(0.92 + 0.16 * rng.NextDouble());
            OpponentInfo o = BotPlayers.Create(rng.Next(BotPlayers.IdentityCount), _services.Get<RankService>().Elo, power, evo.Stage, cfg);
            StartDuel(o, seed, null, true);
        }

        private static void StartDuel(OpponentInfo o, ulong seed, NetMatchFeed feed, bool practice)
        {
            var net = _services.Get<INetworkManager>();
            var cfg = _services.Get<GameConfig>();
            var evo = _services.Get<EvolutionService>();
            if (_lobby != null) _lobby.Close();
            _lobby = null;
            var local = new LocalController();
            DuelSession session;
            if (feed != null) session = new DuelSession(feed, local);
            else
            {
                var sim = new DuelSimulation(HunterStats.From(evo.Stats), FeedSides.Hunter(o.Stats), BattleSession.KitOf(evo),
                                             BattleKit.For((int)o.Stage, (int)o.Form, o.DnaCode), seed);
                session = new DuelSession(sim, local, BotPlayers.DuelBotFor(o, seed * 7 + 3));
            }
            var opt = new DuelOptions
            {
                Session = session,
                Local = local,
                FoeName = o.PetName,
                FoePlayer = practice ? "Bot tập" : o.Name,
                FoeTitle = practice ? null : TierName(o.Elo) + " · Elo " + o.Elo,
                FoeDna = o.Dna ?? DnaCodec.Decode(o.DnaCode),
                FoeLook = BotPlayers.LookFor(o.Stage, o.Form, cfg.Evolution),
                FoeAccessory = o.Accessory,
                Practice = practice,
                Reward = s => practice ? PracticeReward() : feed != null ? ServerReward(feed) : Reward(_services.Get<RankService>().ApplyMatch(o.Elo, s.MyOutcome)),
                Again = practice ? (Action)EnterDuelPractice : () =>
                {
                    OpenArena();
                    if (_lobby != null && RankService.CanPlayRanked(_services.Get<PetService>(), _services.Get<HealthService>(), out _)) StartSearch();
                },
            };
            GardenUi.Close();
            GardenUi.ClearNotices();
            PawAI.Walk.View.WalkPostcardView.HideNow();
            Garden.SetPaused(true);
            Duel = DuelScene.Enter(_services, opt, () =>
            {
                if (!practice) net.LeaveMatch();
                BattleClosed();
            });
        }

        // ------------------------------------------------------------------
        // Leo tháp (GDD G53): bản đồ 100 tầng → trận 1vs1 với bot (bé nhiễm bóng / quái), cùng màn đấu
        // ------------------------------------------------------------------

        private static TowerMap _towerMap;
        private static bool _towerFromLobby;

        /// <summary>Mở bản đồ tháp, cuộn tới tầng `focus` (-1 = tầng kế). fromLobby = đóng bản đồ thì về sảnh đấu trường.</summary>
        public static void OpenTower(int focus = -1, bool fromLobby = false)
        {
            if (Garden == null || InFight || !_services.TryGet(out TowerService tower)) return;
            GardenUi.Close();
            CancelSearch();
            if (_lobby != null) _lobby.Close();
            _lobby = null;
            CloseTower();
            _towerFromLobby = fromLobby;
            var evo = _services.Get<EvolutionService>();
            _towerMap = TowerMap.Open(tower, evo.Power, BattleSession.KitOf(evo).Element, Features.AllSpecies, focus, EnterTowerFloor, () =>
            {
                bool back = _towerFromLobby;
                CloseTower();
                if (back) OpenArena();
            });
        }

        private static void CloseTower()
        {
            if (_towerMap != null) _towerMap.Close();
            _towerMap = null;
        }

        /// <summary>
        /// Vào 1 tầng tháp: dựng trận theo tầng (TowerService.BuildFight: bot theo tầng, khắc hệ, luật bãi, trùm), không tốn sức.
        /// Hết trận: ghi sao / Coin / rương; thắng thì nút "Tầng tiếp", thua thì "Đánh lại" (miễn phí), nút kia về bản đồ tháp.
        /// </summary>
        public static void EnterTowerFloor(int floor)
        {
            if (Garden == null || InFight || !_services.TryGet(out TowerService tower)) return;
            if (!tower.CanStart(floor, out string why))
            {
                GardenUi.Toast("Chưa đánh được tầng " + floor + ": " + why);
                return;
            }
            var cfg = _services.Get<GameConfig>();
            ulong seed = (ulong)DateTime.UtcNow.Ticks;
            TowerFight fight = tower.BuildFight(floor, seed);
            TowerFloor f = fight.Floor;
            CloseTower();
            if (_lobby != null) _lobby.Close();
            _lobby = null;
            var local = new LocalController();
            var session = new DuelSession(fight.Sim, local, fight.Foe);
            var rng = new SeededRandom(seed, 23UL);
            var opt = new DuelOptions
            {
                Session = session,
                Local = local,
                FoeName = TowerFights.FoeNameFor(f, Features.AllSpecies),
                FoePlayer = f.Code + " · " + f.Theme.Name,
                FoeTitle = f.Monster ? null : f.FoeTitle,
                FoeDna = DnaGenerator.Random(rng, 1, fight.FoeSpecies, 0),
                FoeLook = BotPlayers.LookFor(f.Stage, f.Stage >= EvolutionStage.Adult ? (AdultForm)(int)fight.FoeElement : AdultForm.None, cfg.Evolution),
                Tower = f,
                Free = true,
                BackLabel = "Bản đồ tháp",
            };
            opt.Back = () => OpenTower(floor);
            opt.Reward = s =>
            {
                DuelFighter me = s.Sim.Fighters[s.MySide];
                TowerResult r = tower.Complete(floor, s.Won, me.Hp01, s.Sim.Time, me.UsedGuard);
                int next = r.Next;
                if (s.Won && next > 0 && tower.IsUnlocked(next))
                {
                    opt.AgainLabel = "Tầng " + next;
                    opt.Again = () => EnterTowerFloor(next);
                }
                else
                {
                    opt.AgainLabel = "Đánh lại";
                    opt.Again = () => EnterTowerFloor(floor);
                }
                return TowerReward(f, r);
            };
            GardenUi.Close();
            GardenUi.ClearNotices();
            Garden.SetPaused(true);
            Duel = DuelScene.Enter(_services, opt, BattleClosed);
        }

        /// <summary>Thẻ kết quả tháp: sao trận này (sao mới nảy lên), Coin, từng khoản thưởng, danh hiệu / chủ đề mới mở.</summary>
        private static DuelReward TowerReward(TowerFloor f, TowerResult r)
        {
            var d = new DuelReward { Stars = r.Won ? r.Stars : 0, NewStars = r.NewStars, Coins = r.Coins };
            if (!r.Won)
            {
                d.Notes.Add("Thua không mất gì — đánh lại miễn phí!");
                d.Notes.Add("Mẹo: " + f.Theme.HazardHint);
                return d;
            }
            if (r.FirstClear) d.Notes.Add("Lần đầu qua " + f.Code + ": +" + r.FloorCoins + " Coin");
            else if (r.RepeatCapped) d.Notes.Add("Hôm nay hết lượt đánh lại có thưởng");
            if (r.TrialNew) d.Notes.Add("Đạt thử thách (" + TowerBook.TrialText(f.Trial) + "): +" + r.TrialCoins + " Coin");
            if (r.BossChest > 0) d.Notes.Add("Rương trùm: +" + r.BossChest + " Coin · danh hiệu \"" + r.Title + "\"");
            if (r.StarChest > 0) d.Notes.Add("Rương sao của " + f.Theme.Name + ": +" + r.StarChest + " Coin");
            if (r.UnlockedBlock >= 0 && r.UnlockedBlock < TowerBook.Themes.Count) d.Notes.Add("Mở chủ đề mới: " + TowerBook.Themes[r.UnlockedBlock].Name + "!");
            if (r.Stars < 3) d.Notes.Add(r.Stars == 1 ? "Còn nhiều máu hơn + thắng nhanh hơn để thêm sao" : "Thêm 1 sao nữa để đủ 3 sao");
            return d;
        }

        private static DuelReward PracticeReward()
        {
            var r = new DuelReward();
            r.Notes.Add("Đấu tập: không tính Elo");
            return r;
        }

        /// <summary>Trận qua máy chủ: Elo / Coin theo máy chủ gửi về (mất kết nối: Elo cập nhật khi nối lại).</summary>
        private static DuelReward ServerReward(NetMatchFeed feed)
        {
            EndMsg end = feed.End;
            if (end == null || end.Rank == null)
            {
                if (_services.TryGet(out OnlineService online)) online.Refresh();
                var lost = new DuelReward();
                lost.Notes.Add(feed.Lost ? "Mất kết nối máy chủ: tính là bỏ cuộc" : "Bỏ cuộc");
                lost.Notes.Add("Elo cập nhật khi nối lại máy chủ");
                return lost;
            }
            return Reward(_services.Get<RankService>().ApplyServerMatch(end.Rank, end.EloBefore, end.Coins));
        }

        private static DuelReward Reward(RankResult r) => new DuelReward
        {
            EloBefore = r.EloBefore,
            EloAfter = r.EloAfter,
            Tier = TierName(r.TierAfter),
            Promoted = r.Promoted,
            Demoted = r.Demoted,
            Coins = r.CoinsWon,
        };

        private static void TipDone(TipId id)
        {
            if (_services.TryGet(out TipService tips)) tips.Done(id);
        }

        private static string TierName(int elo) => TierName(RankRules.TierOf(elo, _services.Get<GameConfig>().Rank));

        private static string TierName(RankTier t)
        {
            switch (t)
            {
                case RankTier.Silver: return "Bạc";
                case RankTier.Gold: return "Vàng";
                case RankTier.Diamond: return "Kim Cương";
                case RankTier.Master: return "Cao Thủ";
                default: return "Đồng";
            }
        }

        // ------------------------------------------------------------------
        // Hòm thư = cài đặt (GDD: "cài đặt = hòm thư ở cổng")
        // ------------------------------------------------------------------

        /// <summary>Chạm hòm thư: âm thanh, tài khoản (biệt danh, mã chuyển máy), xem lại hướng dẫn, copy mã DNA, phiên bản game.</summary>
        public static void OpenSettings()
        {
            if (Garden == null || InFight) return;
            TutorialDid(TutorialSignal.MailOpened);
            var settings = _services.Get<SettingsService>();
            var pets = _services.Get<PetService>();
            string dna = pets.DnaCode;
            string body = (dna != null ? "Mã DNA của " + pets.Current.Name + ": " + dna : "Chưa có thú (trứng đang chờ nở)") +
                          "\nPawAI " + Application.version;
            var labels = new List<string>();
            var enabled = new List<bool>();
            var actions = new List<Action>();
            if (_services.TryGet(out DailyService daily))   // việc mỗi ngày (Phase 7.3) ở đầu hòm thư
            {
                labels.Add(daily.GiftReady ? "Nhận quà ngày " + daily.GiftDay + "/7: +" + daily.GiftCoins + " Coin"
                                           : "Quà ngày " + daily.GiftDay + "/7: đã nhận · mai quay lại nhé");
                enabled.Add(daily.GiftReady);
                actions.Add(() =>
                {
                    int coins = daily.ClaimGift();
                    if (coins > 0) GardenUi.Toast("+" + coins + " Coin · chuỗi " + daily.Streak + " ngày liên tiếp");
                    OpenSettings();
                });
                if (Features.Quests)   // Phase 1 ẩn nhiệm vụ ngày (Dat 12/12), làm lại ở phase sau
                {
                    int claimable = 0;
                    for (int i = 0; i < daily.Quests.Count; i++)
                        if (daily.CanClaim(i)) claimable++;
                    if (daily.BonusReady) claimable++;
                    labels.Add("Nhiệm vụ hôm nay: xong " + daily.DoneCount + "/" + daily.Quests.Count + (claimable > 0 ? " · " + claimable + " phần thưởng chờ nhận" : ""));
                    enabled.Add(true);
                    actions.Add(OpenQuests);
                }
                body = "Mở game liên tiếp " + daily.Streak + " ngày · ngày 7 quà to nhất\n" + body;
            }
            labels.Add("Âm thanh: " + (settings.SoundOn ? "Bật (chạm để tắt)" : "Tắt (chạm để bật)"));
            enabled.Add(true);
            actions.Add(() =>
            {
                settings.ToggleSound();
                GardenUi.Toast(settings.SoundOn ? "Đã bật âm thanh" : "Đã tắt âm thanh");
                OpenSettings();
            });
            labels.Add("Nhạc nền: " + (settings.MusicOn ? "Bật (chạm để tắt)" : "Tắt (chạm để bật)"));
            enabled.Add(true);
            actions.Add(() =>
            {
                settings.ToggleMusic();
                GardenUi.Toast(settings.MusicOn ? "Đã bật nhạc nền" : "Đã tắt nhạc nền");
                OpenSettings();
            });
            labels.Add("Ngày / đêm theo giờ máy: " + (settings.DayNightOn ? "Bật (chạm để tắt)" : "Tắt — vườn luôn sáng (chạm để bật)"));
            enabled.Add(true);
            actions.Add(() =>
            {
                settings.SetDayNight(!settings.DayNightOn);
                GardenUi.Toast(settings.DayNightOn ? "Vườn sáng / tối theo giờ trên máy, đêm bé đi ngủ sớm hơn"
                                                   : "Vườn luôn sáng như buổi trưa, bé không có giờ đi ngủ");
                OpenSettings();
            });
            bool camDefault = Garden.CameraIsDefault;   // góc camera (Phase 9.1): chụm / xoay / kéo 2 ngón để chỉnh
            labels.Add(camDefault ? "Góc camera: mặc định (chụm / xoay / kéo 2 ngón để chỉnh)" : "Góc camera: đã chỉnh (chạm để về mặc định)");
            enabled.Add(!camDefault);
            actions.Add(() =>
            {
                Garden.ResetCameraView();
                GardenUi.Toast("Camera về góc mặc định");
                OpenSettings();
            });
            if (_services.TryGet(out OnlineService online))   // máy chủ riêng: tài khoản + chuyển máy
            {
                body += "\nTài khoản: " + (online.Name ?? "chưa có") + " · " +
                        (online.State == OnlineState.Online ? "đã nối máy chủ" : online.State == OnlineState.Connecting ? "đang nối..." : "chưa nối được");
                bool on = online.State == OnlineState.Online && !online.RestartPending;
                labels.Add("Đổi biệt danh");
                enabled.Add(on);
                actions.Add(() => AskNickname(online));
                labels.Add("Mã chuyển máy (sang máy mới)");
                enabled.Add(on);
                actions.Add(() => ShowTransferCode(online));
                labels.Add("Nhập mã chuyển máy");
                enabled.Add(on);
                actions.Add(() => AskTransferCode(online));
            }
            if (_services.TryGet(out NotificationService notify) && notify.Supported)   // thông báo nhắc chăm thú (Phase 4.5)
            {
                labels.Add("Thông báo nhắc chăm bé: " + (notify.Enabled ? "Bật (chạm để tắt)" : "Tắt (chạm để bật)"));
                enabled.Add(true);
                actions.Add(() =>
                {
                    if (notify.Enabled)
                    {
                        notify.Disable();
                        GardenUi.Toast("Đã tắt thông báo");
                    }
                    else EnableNotifications(notify);
                });
            }
            if (_services.TryGet(out MindHost mind))   // bộ não AI chạy ngay trên máy (Phase 14.3)
            {
                labels.Add("Bộ não AI của bé: " + mind.Status());
                enabled.Add(true);
                actions.Add(OpenMind);
            }
            labels.Add("Xem lại hướng dẫn");
            enabled.Add(true);
            actions.Add(RestartTutorial);
            labels.Add("Copy mã DNA");
            enabled.Add(dna != null);
            actions.Add(() =>
            {
                GUIUtility.systemCopyBuffer = dna;   // dán vào tin nhắn để khoe với bạn bè
                GardenUi.Toast("Đã copy " + dna);
            });
            labels.Add("Thôi");
            enabled.Add(true);
            actions.Add(null);
            GardenUi.ShowChoice("Hòm thư", body, labels.ToArray(), i => actions[i]?.Invoke(), enabled.ToArray());
        }

        /// <summary>
        /// Hòm thư ▸ Bộ não AI (Phase 14.3; Phase 18: tự tải khi có Wi-Fi, tải xong tự bật — không cần bấm): trạng thái, bật / tắt,
        /// cho tải bằng 4G / 5G, thử tải lại ngay, xóa. Model do game tự chọn theo RAM máy, người chơi không đổi. Có model thì bé tự nghĩ bằng AI ngay trên máy: không cần mạng, không gửi gì đi.
        /// </summary>
        public static void OpenMind()
        {
            if (Garden == null || InFight || !_services.TryGet(out MindHost mind)) return;
            var settings = _services.Get<SettingsService>();
            var pets = _services.Get<PetService>();
            string pet = pets.HasPet ? pets.Current.Name : "bé";
            LocalModelInfo model = mind.Model;
            string body = pet + " tự nghĩ bằng 1 AI nhỏ chạy ngay trên máy (không gửi gì lên mạng): viết nhật ký bằng lời của mình, nghĩ câu nói, " +
                          "nghĩ chiến thuật lúc tự đánh. Model tự tải khi có Wi-Fi (khoảng " + LocalModels.Size(model.ApproxBytes) +
                          "), tải xong tự bật — bạn không cần bấm gì. Chưa có model bé vẫn học thói quen + cách đánh như thường." +
                          "\nTrạng thái: " + mind.Status();
            if (!mind.Installed)
            {
                GardenUi.ShowCard("Bộ não AI của " + pet, body + "\nCài plugin LLMUnity rồi build lại (Docs/BUILD.md ▸ Bộ não AI trên máy).");
                return;
            }
            if (_services.TryGet(out BrainService brain) && brain.Data != null && brain.Data.MindCallsTotal > 0)
                body += "\nBé đã nghĩ bằng AI " + brain.Data.MindCallsTotal + " lần · hôm nay còn " + brain.CallsLeft + " lượt";
            var labels = new List<string>();
            var enabled = new List<bool>();
            var actions = new List<Action>();
            NetKind net = MindHost.Net;
            bool netOk = net == NetKind.Wifi || (net == NetKind.Cellular && settings.MindOnCellular);
            if (mind.Download.Busy)
            {
                labels.Add("Xem tiến độ tải (" + Mathf.RoundToInt(mind.Download.Progress * 100f) + "%)");
                enabled.Add(true);
                actions.Add(() => ShowModelDownload(mind));
            }
            else if (!mind.HasModel && mind.RamOk && settings.MindOn && netOk && mind.Auto.RetryIn > 0f)
            {
                labels.Add("Thử tải lại ngay");   // đang chờ lượt tự thử lại
                enabled.Add(true);
                actions.Add(() =>
                {
                    mind.StartDownload();
                    ShowModelDownload(mind);
                });
            }
            labels.Add(settings.MindOn ? "Tắt bộ não AI (bé dùng bộ não thường)" : "Bật bộ não AI");
            enabled.Add(true);
            actions.Add(() =>
            {
                settings.SetMind(!settings.MindOn);
                GardenUi.Toast(settings.MindOn ? (mind.HasModel ? pet + " sẽ tự nghĩ bằng AI trên máy" : "Bật rồi · có Wi-Fi là bé tự tải bộ não AI")
                                               : "Đã tắt · " + pet + " dùng bộ não thường");
                OpenMind();
            });
            if (!mind.HasModel)
            {
                labels.Add(settings.MindOnCellular ? "Tải bằng 4G / 5G: đang cho phép" : "Tải bằng 4G / 5G: đang tắt (chỉ Wi-Fi)");
                enabled.Add(mind.RamOk);
                actions.Add(() =>
                {
                    if (settings.MindOnCellular)
                    {
                        settings.SetMindOnCellular(false);
                        OpenMind();
                        return;
                    }
                    GardenUi.ShowChoice("Tải bằng 4G / 5G?", "Model nặng khoảng " + LocalModels.Size(model.ApproxBytes) +
                                        ", tải bằng 4G / 5G sẽ tốn dung lượng mạng. Cho phép tải cả khi không có Wi-Fi?",
                                        new[] { "Cho phép", "Thôi, chờ Wi-Fi" }, i =>
                                        {
                                            if (i == 0) settings.SetMindOnCellular(true);
                                            OpenMind();
                                        });
                });
                long part = ModelDownloader.PartBytes(mind.ModelPath);
                if (part > 0 && !mind.Download.Busy)
                {
                    labels.Add("Xóa phần đã tải dở (" + LocalModels.Size(part) + ")");
                    enabled.Add(true);
                    actions.Add(() =>
                    {
                        mind.DeleteModel();
                        OpenMind();
                    });
                }
            }
            else
            {
                if (mind.LlmState == LocalLlmState.Failed)
                {
                    labels.Add("Thử nạp lại model");
                    enabled.Add(true);
                    actions.Add(() =>
                    {
                        mind.Retry();
                        OpenMind();
                    });
                }
                labels.Add("Xóa model (trả lại khoảng " + LocalModels.Size(model.ApproxBytes) + " bộ nhớ máy)");
                enabled.Add(true);
                actions.Add(() => GardenUi.ShowChoice("Xóa model?", "Bé vẫn giữ tính nết, kỷ niệm và cách đánh đã học. Muốn xóa hẳn thì tắt bộ não AI " +
                                                      "trước, không thì có Wi-Fi bé lại tự tải.",
                                                      new[] { "Xóa", "Thôi" }, i =>
                                                      {
                                                          if (i == 0) mind.DeleteModel();
                                                          OpenMind();
                                                      }));
            }
            labels.Add("Quay lại hòm thư");
            enabled.Add(true);
            actions.Add(OpenSettings);
            GardenUi.ShowChoice("Bộ não AI của " + pet, body, labels.ToArray(), i => actions[i]?.Invoke(), enabled.ToArray());
        }

        private static void ShowModelDownload(MindHost mind)
        {
            GardenUi.ShowLive("Đang tải bộ não AI", () =>
            {
                ModelDownloader d = mind.Download;
                if (d.Busy)
                    return "Đã tải " + Mathf.RoundToInt(d.Progress * 100f) + "% · " + LocalModels.Size(d.Bytes) + " / " + LocalModels.Size(d.Total) +
                           "\nCứ chơi tiếp, tải xong bé tự bật. Tắt app thì lần sau tải tiếp từ chỗ dừng. Muốn dừng hẳn thì tắt bộ não AI ở hòm thư.";
                return d.State == ModelDownloadState.Done ? "Tải xong! Từ giờ bé tự nghĩ bằng AI trên máy."
                                                          : "Tải chưa xong: " + (d.Error ?? "đã dừng") + " · bé tự thử lại sau";
            }, new[] { "Chơi tiếp" }, null);
        }

        /// <summary>Hỏi bật thông báo (1 lần, sau khi chơi một lúc): thẻ giải thích trước, đồng ý mới xin quyền của máy.</summary>
        public static void AskNotifications()
        {
            if (Garden == null || InFight || GardenUi.IsOpen || !_services.TryGet(out NotificationService notify)) return;
            var pets = _services.Get<PetService>();
            string pet = pets.HasPet ? pets.Current.Name : "bé";
            GardenUi.ShowChoice("Bật thông báo?",
                                "PawAI sẽ báo khi " + pet + " đói, buồn ngủ, lấm lem hay bị ốm lúc bạn không mở game.\n" +
                                "Đêm 22:00–08:00 không báo. Tắt lúc nào cũng được ở hòm thư.",
                                new[] { "Bật thông báo", "Để sau" }, i =>
                                {
                                    if (i == 0) EnableNotifications(notify);
                                    else
                                    {
                                        notify.Disable();
                                        GardenUi.Toast("Bật lại lúc nào cũng được ở hòm thư");
                                    }
                                });
        }

        private static void EnableNotifications(NotificationService notify)
        {
            notify.Enable(ok =>
            {
                if (ok)
                {
                    GardenUi.Toast("Đã bật thông báo nhắc chăm bé");
                    return;
                }
                GardenUi.ShowChoice("Máy đang chặn thông báo", "Mở Cài đặt của máy để cho PawAI gửi thông báo?",
                                    new[] { "Mở Cài đặt", "Thôi" }, i => { if (i == 0) notify.OpenSystemSettings(); });
            });
        }

        private static void AskNickname(OnlineService online)
        {
            GardenUi.AskName("Biệt danh của bạn", name =>
                online.Rename(name, (ok, msg) => GardenUi.Toast(ok ? "Biệt danh mới: " + msg : "Chưa đổi được: " + msg)), "Biệt danh...", required: false);
        }

        /// <summary>Máy cũ: xin mã chuyển máy (dùng 1 lần, có hạn) để nhập ở máy mới.</summary>
        private static void ShowTransferCode(OnlineService online)
        {
            GardenUi.ShowLive("Mã chuyển máy", () => "Đang lấy mã...", (string[])null, null);
            online.RequestTransferCode((reply, error) =>
            {
                if (Garden == null || InFight) return;
                if (reply == null)
                {
                    GardenUi.Close();
                    GardenUi.Toast("Chưa lấy được mã: " + error);
                    return;
                }
                string until = NetProto.FromMs(reply.ExpiresUtcMs).ToLocalTime().ToString("dd/MM HH:mm");
                GardenUi.ShowChoice("Mã chuyển máy", reply.Code + "\nDùng 1 lần, hạn tới " + until +
                                    ".\nỞ máy mới: Hòm thư ▸ Nhập mã chuyển máy. Nhập xong thì thú sang máy mới, máy này thành tài khoản khác.",
                                    new[] { "Copy mã", "Đóng" }, i =>
                                    {
                                        if (i != 0) return;
                                        GUIUtility.systemCopyBuffer = reply.Code;
                                        GardenUi.Toast("Đã copy " + reply.Code);
                                    });
            });
        }

        /// <summary>Máy mới: nhập mã → nhận tài khoản + thú (đặt chờ), đóng game mở lại thì thay dữ liệu.</summary>
        private static void AskTransferCode(OnlineService online)
        {
            GardenUi.AskName("Nhập mã chuyển máy", code =>
                GardenUi.ShowChoice("Chuyển dữ liệu về máy này?",
                                    "Thú, Coin, đồ và rank trên máy này sẽ bị THAY bằng dữ liệu của mã. Không hoàn tác được.",
                                    new[] { "Chuyển", "Thôi" }, i =>
                                    {
                                        if (i != 0) return;
                                        GardenUi.ShowLive("Đang chuyển dữ liệu", () => "Chờ chút nhé...", (string[])null, null);
                                        online.RedeemTransferCode(code, (ok, msg) =>
                                        {
                                            GardenUi.Close();
                                            if (!ok || !online.RestartPending)
                                            {
                                                GardenUi.ShowCard(ok ? "Đã nhận tài khoản" : "Chưa chuyển được", msg);
                                                return;
                                            }
                                            GardenUi.ShowChoice("Đã nhận dữ liệu", msg, new[] { "Đóng game" }, _ => QuitGame());
                                        });
                                    }), "XXXX-XXXX-XXXX", required: false);
        }

        /// <summary>Đóng game để lần mở sau thay dữ liệu chuyển máy (iOS không cho app tự tắt: nhắc người chơi tự tắt).</summary>
        private static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#elif UNITY_IOS
            GardenUi.ShowCard("Mở lại game", "Vuốt tắt hẳn PawAI (đa nhiệm) rồi mở lại để chơi tiếp với thú vừa chuyển.", 30f);
#else
            Application.Quit();
#endif
        }

        /// <summary>Thẻ Phụ kiện: món chưa có = mua (mua xong đeo luôn); món đã có = chạm để đeo / tháo. Mỗi lúc đeo 1 món.</summary>
        private static void OpenAccessories()
        {
            var cos = _services.Get<CosmeticsService>();
            var labels = new List<string>();
            var enabled = new List<bool>();
            var actions = new List<Action>();
            foreach (AccessoryKind a in CosmeticsService.Accessories)
            {
                string name = AccessoryNames[(int)a];
                if (cos.Owns(a))
                {
                    bool wearing = cos.Equipped == a;
                    labels.Add(name + (wearing ? " · đang đeo (chạm để tháo)" : " · đã có (chạm để đeo)") + " · " + AccessoryUse(a));
                    enabled.Add(true);
                    actions.Add(() =>
                    {
                        cos.Toggle(a);
                        GardenUi.Toast(wearing ? "Đã tháo " + name : "Bé đeo " + name);
                    });
                    continue;
                }
                CosmeticRefusal r = cos.CheckBuy(a);
                labels.Add(name + " · " + cos.PriceOf(a) + " Coin · " + AccessoryUse(a) + (r == CosmeticRefusal.NotEnoughCoins ? " (thiếu Coin)" : ""));
                enabled.Add(r == CosmeticRefusal.None);
                actions.Add(() => BuyAccessory(a));
            }
            labels.Add("Quay lại");
            enabled.Add(true);
            actions.Add(OpenShop);
            string body = "Bạn có " + _services.Get<EconomyService>().Coins + " Coin · mỗi lúc đeo 1 món\n" +
                          "Món đang đeo giúp bé đỡ hao nhu cầu · không đổi chỉ số trận (đấu công bằng)";
            if (!_services.Get<PetService>().HasPet) body += " · thú mới nở sẽ đeo";
            GardenUi.ShowChoice("Phụ kiện", body, labels.ToArray(), i => actions[i]?.Invoke(), enabled.ToArray());
        }

        private static void BuyAccessory(AccessoryKind a)
        {
            var cos = _services.Get<CosmeticsService>();
            int price = cos.PriceOf(a);
            CosmeticRefusal r = cos.Buy(a);
            GardenUi.Toast(r == CosmeticRefusal.None
                               ? "Bé đeo " + AccessoryNames[(int)a] + " · -" + price + " Coin · còn " + _services.Get<EconomyService>().Coins + " Coin"
                               : "Chưa mua được: " + Why(r));
        }

        /// <summary>Thẻ Đồ chơi (Phase 8.3): mua 1 lần, món đó nằm trong vườn để chơi với bé (camera lia tới + chỉ cách chơi).</summary>
        private static void OpenToys()
        {
            var cos = _services.Get<CosmeticsService>();
            var labels = new List<string>();
            var enabled = new List<bool>();
            var actions = new List<Action>();
            foreach (ToyKind t in CosmeticsService.Toys)
            {
                string name = ToyNames[(int)t];
                CosmeticRefusal r = cos.CheckBuy(t);
                labels.Add(r == CosmeticRefusal.AlreadyOwned ? name + " (có trong vườn: " + ToyUses[(int)t] + ")"
                               : name + " · " + cos.PriceOf(t) + " Coin · " + ToyUses[(int)t] + (r == CosmeticRefusal.NotEnoughCoins ? " (thiếu Coin)" : ""));
                enabled.Add(r == CosmeticRefusal.None);
                actions.Add(() => BuyToy(t));
            }
            labels.Add("Quay lại");
            enabled.Add(true);
            actions.Add(OpenShop);
            string body = "Bạn có " + _services.Get<EconomyService>().Coins + " Coin · mua 1 lần là có mãi\n" +
                          "Mỗi lượt chơi: bé vui lên + tập Tốc độ (tốn chút sức) · bé chán thì tự đẩy bóng chơi";
            GardenUi.ShowChoice("Đồ chơi", body, labels.ToArray(), i => actions[i]?.Invoke(), enabled.ToArray());
        }

        private static void BuyToy(ToyKind t)
        {
            var cos = _services.Get<CosmeticsService>();
            int price = cos.PriceOf(t);
            CosmeticRefusal r = cos.Buy(t);   // vườn nghe ToyAdded: bày món mới + camera lia tới + chỉ cách chơi
            GardenUi.Toast(r == CosmeticRefusal.None
                               ? ToyNames[(int)t] + " đã vào vườn · -" + price + " Coin · còn " + _services.Get<EconomyService>().Coins + " Coin"
                               : "Chưa mua được: " + Why(r));
        }

        /// <summary>Thẻ Hạt giống (Phase 10.2): gói hạt từng loại (giá, chín sau bao lâu, tác dụng khi bé ăn), đang có mấy hạt.</summary>
        private static void OpenSeeds()
        {
            if (Garden == null || InFight || !_services.TryGet(out FarmService farm)) return;
            var eco = _services.Get<EconomyService>();
            var labels = new List<string>();
            var enabled = new List<bool>();
            var actions = new List<Action>();
            foreach (CropKind k in FarmService.Kinds)
            {
                CropDef d = farm.Def(k);
                bool afford = eco.Coins >= d.PackPrice;
                labels.Add(d.PackSeeds + " hạt " + d.Name + " · " + d.PackPrice + " Coin · chín sau " + FarmView.GrowText(d, farm.Config) + ", " + d.Yield +
                           " quả / hạt · " + d.Effect + " · đang có " + farm.Seeds(k) + (afford ? "" : " (thiếu Coin)"));
                enabled.Add(afford);
                actions.Add(() => BuySeeds(k));
            }
            labels.Add(Features.Shop ? "Quay lại" : "Thôi");   // Phase 1: thẻ hạt giống mở thẳng từ vườn rau / Coin, không qua quầy
            enabled.Add(true);
            actions.Add(Features.Shop ? OpenShop : (Action)null);
            string body = "Bạn có " + eco.Coins + " Coin · gieo ở vườn rau trước chòi ăn, tưới đều thì cây lớn nhanh gấp đôi\n" +
                          "Quả hái được để trong giỏ cạnh chòi ăn · săn quái rừng cũng nhặt được hạt";
            GardenUi.ShowChoice("Hạt giống", body, labels.ToArray(), i => actions[i]?.Invoke(), enabled.ToArray());
        }

        private static void BuySeeds(CropKind k)
        {
            var farm = _services.Get<FarmService>();
            CropDef d = farm.Def(k);
            if (farm.BuySeeds(k) != FarmResult.Ok)
            {
                GardenUi.Toast("Chưa mua được: thiếu Coin");
                return;
            }
            GardenUi.Toast("+" + d.PackSeeds + " hạt " + d.Name + " (có " + farm.Seeds(k) + ") · -" + d.PackPrice + " Coin · chạm luống trống ở vườn rau để gieo", 3f);
            OpenSeeds();
        }

        /// <summary>Thẻ Trang trí: mua 1 lần, món đó đứng luôn ở chỗ của nó trong vườn (camera lia tới cho xem).</summary>
        private static void OpenDecor()
        {
            var cos = _services.Get<CosmeticsService>();
            var labels = new List<string>();
            var enabled = new List<bool>();
            var actions = new List<Action>();
            foreach (DecorKind d in CosmeticsService.Decorations)
            {
                if (d == DecorKind.FlowerArch && !Features.FlowerArch) continue;   // 17/12: cổng vườn bướm tạm tắt
                string name = DecorNames[(int)d];
                CosmeticRefusal r = cos.CheckBuy(d);
                labels.Add(r == CosmeticRefusal.AlreadyOwned ? name + " (đã có: " + DecorUse(d) + ")"
                               : name + " · " + cos.PriceOf(d) + " Coin · " + DecorUse(d) + (r == CosmeticRefusal.NotEnoughCoins ? " (thiếu Coin)" : ""));
                enabled.Add(r == CosmeticRefusal.None);
                actions.Add(() => BuyDecor(d));
            }
            labels.Add("Quay lại");
            enabled.Add(true);
            actions.Add(OpenShop);
            string body = "Bạn có " + _services.Get<EconomyService>().Coins + " Coin\n" +
                          "Mua 1 lần là có mãi, mỗi món có chỗ riêng trong vườn và bé dùng được (chạm vào món đó để thử)";
            GardenUi.ShowChoice("Trang trí vườn", body, labels.ToArray(), i => actions[i]?.Invoke(), enabled.ToArray());
        }

        private static void BuyDecor(DecorKind d)
        {
            var cos = _services.Get<CosmeticsService>();
            int price = cos.PriceOf(d);
            CosmeticRefusal r = cos.Buy(d);   // vườn nghe DecorAdded: dựng món mới + camera lia tới
            GardenUi.Toast(r == CosmeticRefusal.None
                               ? DecorNames[(int)d] + " đã vào vườn · -" + price + " Coin · còn " + _services.Get<EconomyService>().Coins + " Coin"
                               : "Chưa mua được: " + Why(r));
        }

        private static string Why(CosmeticRefusal r) =>
            r == CosmeticRefusal.NotEnoughCoins ? "thiếu Coin" : r == CosmeticRefusal.AlreadyOwned ? "đã có rồi" : r.ToString();

        /// <summary>Quảng cáo tự nguyện: màn giả lập đếm ngược (bản dev), xem hết thì thưởng, xong mở lại quầy.</summary>
        private static void WatchAd(AdReward reward)
        {
            var eco = _services.Get<EconomyService>();
            bool started = eco.WatchAd(reward, outcome =>
            {
                GardenUi.Close();   // tắt màn quảng cáo giả
                GardenUi.Toast(AdText(outcome, eco));
                if (Garden != null && !InFight) OpenShop();
            });
            if (started && eco.Ads is MockAdService mock && mock.IsShowing)
                GardenUi.ShowLive("Quảng cáo (giả lập)",
                                  () => "Bản dev chưa có quảng cáo thật.\nXem hết để nhận thưởng · còn " +
                                        Mathf.CeilToInt(Mathf.Max(0f, mock.SecondsLeft)) + " giây",
                                  "Bỏ qua (không nhận thưởng)", mock.Skip);
        }

        private static string ItemName(ShopItem item) =>
            item == ShopItem.Medicine ? "Thuốc chữa bệnh" : item == ShopItem.Treat ? "Bánh thưởng (no + vui)" : "Nước tăng lực";

        private static string Why(ShopRefusal r, ShopItem item)
        {
            switch (r)
            {
                case ShopRefusal.NoPet: return "chưa có thú";
                case ShopRefusal.NotIll: return "bé đang khỏe";
                case ShopRefusal.AlreadyMedicated: return "đã uống thuốc rồi";
                case ShopRefusal.Sleeping: return "bé đang ngủ";
                case ShopRefusal.NotNeeded: return item == ShopItem.Treat ? "bé no rồi" : "bé còn khỏe re";
                case ShopRefusal.NotEnoughCoins: return "thiếu Coin";
                default: return r.ToString();
            }
        }

        private static string AdNote(AdRefusal r)
        {
            switch (r)
            {
                case AdRefusal.None: return "";
                case AdRefusal.DailyLimit: return " (hết lượt hôm nay)";
                case AdRefusal.NoPet: return " (chưa có thú)";
                case AdRefusal.EnergyFull: return " (bé còn đầy sức)";
                default: return " (chưa có quảng cáo)";
            }
        }

        private static string AdText(AdOutcome o, EconomyService eco)
        {
            if (o.Refusal != AdRefusal.None) return "Chưa xem được quảng cáo" + AdNote(o.Refusal);
            switch (o.Result)
            {
                case AdResult.Completed:
                    string gift = o.Reward == AdReward.Coins ? "+" + o.Amount.ToString("0") + " Coin" : "+" + o.Amount.ToString("0") + " năng lượng cho bé";
                    return gift + " · còn " + eco.AdsLeftToday + " lượt hôm nay";
                case AdResult.Skipped: return "Bỏ qua giữa chừng nên không có thưởng";
                default: return "Quảng cáo lỗi, thử lại sau nhé";
            }
        }
    }
}
