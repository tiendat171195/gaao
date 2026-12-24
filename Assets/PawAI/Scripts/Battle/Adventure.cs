using System;
using System.Collections.Generic;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Battle
{
    /// <summary>1 vùng trên bản đồ Thám hiểm (GDD G15). Quái trong vùng có chỉ số theo giai đoạn tiến hóa <see cref="Stage"/>.</summary>
    public sealed class AdventureRegion
    {
        public int Index;
        public string Name;
        public string Blurb;
        public EvolutionStage Stage;
        public int FirstStage;
        public int StageCount;
    }

    /// <summary>1 màn Thám hiểm = 1 lần Săn quái (Phase 9.2: các đợt quái rừng, GDD G21). Màn cuối mỗi vùng là trùm.</summary>
    public sealed class AdventureStage
    {
        /// <summary>Số thứ tự trên cả bản đồ (0..).</summary>
        public int Index;

        public int Region;

        /// <summary>Thứ tự trong vùng (1..).</summary>
        public int Number;

        public bool Boss;

        /// <summary>Tên màn (màn trùm = tên trùm), vd "Bầy chất nhờn", "Vua Chất Nhờn".</summary>
        public string Creature;

        public EvolutionStage Stage;

        /// <summary>Chỉ số quái = chỉ số thú chuẩn của giai đoạn × hệ số này (trừ Crit).</summary>
        public float StatFactor;

        /// <summary>Coin thưởng khi thắng lần đầu (1 sao).</summary>
        public int Coins;

        /// <summary>Mã màn hiện cho người chơi, vd "2-5".</summary>
        public string Code => (Region + 1) + "-" + Number;
    }

    /// <summary>Số liệu Thám hiểm (chỉnh ở đây, không phải sửa code) — GDD G15.</summary>
    public sealed class AdventureConfig
    {
        /// <summary>
        /// Hệ số chỉ số quái của 6 màn trong 1 chương (màn 6 = trùm), so với thú chuẩn của giai đoạn màn đó (Phase 24: 3 chương × 6 màn).
        /// Màn 3 hái quả (quái kéo tới mãi) / màn 5 giữ tổ (phải chia sức giữ tổ) đã khó vì luật màn, nên hệ số không tăng đều.
        /// Đo bằng bot Săn quái (GDD G21, Tools/HuntBalance): ở đúng giai đoạn, người chơi khá thắng chắc màn đầu, trùm khó hơn.
        /// </summary>
        public float[] StageFactors = { 0.8f, 0.9f, 0.95f, 1.1f, 1.08f, 1.38f };

        /// <summary>
        /// Giai đoạn tiến hóa chuẩn của từng màn trong từng chương (chỉ số quái theo giai đoạn này). Phase 1 phát hành: 3 chương —
        /// Đồi Cỏ Gió (màn 1–3 cho Baby, 4–6 cho Child), Rừng Nấm (Teen), Hồ Sương (Adult). Thêm chương = thêm 1 dòng.
        /// </summary>
        public EvolutionStage[][] ChapterStages =
        {
            new[] { EvolutionStage.Baby, EvolutionStage.Baby, EvolutionStage.Baby, EvolutionStage.Child, EvolutionStage.Child, EvolutionStage.Child },
            new[] { EvolutionStage.Teen, EvolutionStage.Teen, EvolutionStage.Teen, EvolutionStage.Teen, EvolutionStage.Teen, EvolutionStage.Teen },
            new[] { EvolutionStage.Adult, EvolutionStage.Adult, EvolutionStage.Adult, EvolutionStage.Adult, EvolutionStage.Adult, EvolutionStage.Adult },
        };

        /// <summary>Thắng còn ≥ bấy nhiêu %HP thì được 2 / 3 sao (thắng = 1 sao).</summary>
        public float TwoStarHp = 0.4f;
        public float ThreeStarHp = 0.7f;

        /// <summary>Coin thắng lần đầu = CoinsBase + CoinsPerStage × số thứ tự màn; trùm ×BossCoinFactor.</summary>
        public int CoinsBase = 4;
        public int CoinsPerStage = 1;
        public float BossCoinFactor = 2f;

        /// <summary>Mỗi sao mới sau sao đầu được thêm bấy nhiêu phần Coin lần đầu; thắng lại (không thêm sao) được bấy nhiêu phần.</summary>
        public float NewStarCoinFactor = 0.5f;
        public float RepeatCoinFactor = 0.15f;

        /// <summary>Năng lượng của bé dưới mức này thì không đi thám hiểm được (mỗi trận tốn năng lượng như đấu Bot).</summary>
        public float MinEnergy = 15f;

        /// <summary>So lực chiến sinh vật / thú: dưới mốc đầu = Dễ, rồi Vừa, Khó, trên mốc cuối = Rất khó.</summary>
        public float[] DifficultyRatios = { 0.9f, 1.05f, 1.25f };

        /// <summary>
        /// Sổ tay quái rừng (Phase 10.3): hạ đủ số con của 1 loài thì được thưởng Coin, mỗi mốc 1 lần (lần đầu gặp cũng có quà).
        /// Trùm ít gặp nên mốc thấp hơn.
        /// </summary>
        public int[] BookMilestones = { 1, 10, 30, 100 };
        public int[] BookCoins = { 3, 8, 15, 40 };   // 22/12 giảm (Docs/ECONOMY.md)
        public int[] BossBookMilestones = { 1, 3, 10, 25 };
        public int[] BossBookCoins = { 8, 12, 20, 40 };
    }

    /// <summary>1 phần thưởng sổ tay quái rừng: hạ đủ `Milestone` con loài `Kind` → +`Coins`.</summary>
    public readonly struct BookReward
    {
        public readonly MonsterKind Kind;
        public readonly int Milestone;
        public readonly int Coins;

        public BookReward(MonsterKind kind, int milestone, int coins)
        {
            Kind = kind;
            Milestone = milestone;
            Coins = coins;
        }
    }

    public enum AdventureDifficulty { Easy = 0, Fair = 1, Hard = 2, VeryHard = 3 }

    /// <summary>Kết quả 1 trận Thám hiểm sau khi đã cộng sao + Coin.</summary>
    public sealed class AdventureResult
    {
        public int Stage;
        public bool Won;

        /// <summary>Sao của trận này (0..3) / sao tốt nhất của màn sau trận / số sao mới có thêm.</summary>
        public int Stars;
        public int BestStars;
        public int NewStars;

        public int Coins;
        public bool FirstClear;

        /// <summary>Vừa thắng trùm lần đầu: mở vùng này (-1 = không mở vùng mới).</summary>
        public int UnlockedRegion = -1;
    }

    /// <summary>
    /// Thám hiểm (Phase 7.2, C# thuần): bản đồ 3 chương × 6 màn (Phase 24; trước đó 5 vùng × 5 màn — file lưu cũ tự đổi chỗ sao). Từ Phase 9.2 mỗi màn là 1 lần Săn quái rừng (đánh theo đợt,
    /// khác trận 1-1 PvP — HuntSession / HuntSimulation), màn cuối vùng có trùm.
    /// Độ khó bám theo giai đoạn tiến hóa (chương 1 cho Baby + Child, chương 2 Teen, chương 3 Adult): bé lớn lên mới đi xa được.
    /// Thắng = 1 sao, còn ≥ 40% / 70% HP = 2 / 3 sao. Coin khi thắng lần đầu, mỗi sao mới, ít hơn khi thắng lại.
    /// Màn sau mở khi màn trước có sao; thắng trùm thì mở chương sau. Mỗi trận tốn năng lượng + no như đấu Bot.
    /// </summary>
    public sealed class AdventureService
    {
        private readonly PetService _pets;
        private readonly EvolutionService _evo;
        private readonly HealthService _health;
        private readonly ICoinWallet _wallet;
        private readonly EventBus _bus;
        private readonly AdventureConfig _cfg;
        private readonly List<AdventureRegion> _regions = new List<AdventureRegion>();
        private readonly List<AdventureStage> _stages = new List<AdventureStage>();

        public AdventureService(PetService pets, EvolutionService evo, HealthService health, ICoinWallet wallet = null,
                                EventBus bus = null, AdventureConfig cfg = null)
        {
            _pets = pets ?? throw new ArgumentNullException(nameof(pets));
            _evo = evo ?? throw new ArgumentNullException(nameof(evo));
            _health = health ?? throw new ArgumentNullException(nameof(health));
            _wallet = wallet;
            _bus = bus;
            _cfg = cfg ?? new AdventureConfig();
            BuildMap();
        }

        public AdventureConfig Config => _cfg;

        /// <summary>Nơi cất hạt giống quái rơi ra khi săn (App nối vào vườn rau, Phase 10.3). null = không rơi hạt.</summary>
        public ISeedBag Seeds { get; set; }

        /// <summary>Luật rơi hạt khi săn quái.</summary>
        public HuntLootConfig Loot { get; } = new HuntLootConfig();

        public IReadOnlyList<AdventureRegion> Regions => _regions;
        public IReadOnlyList<AdventureStage> Stages => _stages;
        public int MaxStars => _stages.Count * 3;

        /// <summary>Kiểu bản đồ đang dùng (ghi vào file lưu để đổi chỗ sao khi bản đồ đổi): 0 = 5 vùng × 5 màn cũ, 1 = 3 chương × 6 màn.</summary>
        public const int MapLayout = 1;

        private AdventureData Data
        {
            get
            {
                AdventureData d = _pets.Adventure;
                if (d != null && d.Layout < MapLayout) MigrateLayout(d);
                return d;
            }
        }

        /// <summary>
        /// File lưu từ bản đồ cũ 5 vùng × 5 màn: giữ sao màn 1–4 của 3 vùng đầu đúng chỗ, sao trùm cũ (màn 5) sang màn trùm mới (màn 6).
        /// Màn 5 mới (giữ tổ) chưa có sao — chơi bù. Vùng 4–5 cũ chưa có trong bản Phase 1 nên bỏ.
        /// </summary>
        private void MigrateLayout(AdventureData d)
        {
            if (d.Layout == 0 && d.Stars.Count > 0)
            {
                var old = new List<int>(d.Stars);
                d.Stars.Clear();
                int At(int i) => i < old.Count ? old[i] : 0;
                foreach (AdventureRegion r in _regions)
                {
                    while (d.Stars.Count < r.FirstStage + r.StageCount) d.Stars.Add(0);
                    for (int n = 1; n <= 4 && n <= r.StageCount; n++) d.Stars[r.FirstStage + n - 1] = At(r.Index * 5 + n - 1);
                    d.Stars[r.FirstStage + r.StageCount - 1] = At(r.Index * 5 + 4);
                }
                while (d.Stars.Count > 0 && d.Stars[d.Stars.Count - 1] == 0) d.Stars.RemoveAt(d.Stars.Count - 1);
            }
            d.Layout = MapLayout;
        }

        public int StarsOf(int stage)
        {
            AdventureData d = Data;
            return d != null && stage >= 0 && stage < d.Stars.Count ? Math.Max(0, Math.Min(3, d.Stars[stage])) : 0;
        }

        public int TotalStars
        {
            get
            {
                int n = 0;
                for (int i = 0; i < _stages.Count; i++) n += StarsOf(i);
                return n;
            }
        }

        public int RegionStars(int region)
        {
            if (region < 0 || region >= _regions.Count) return 0;
            AdventureRegion r = _regions[region];
            int n = 0;
            for (int i = 0; i < r.StageCount; i++) n += StarsOf(r.FirstStage + i);
            return n;
        }

        /// <summary>Màn đầu luôn mở; màn sau mở khi màn trước đã thắng (có sao).</summary>
        public bool IsUnlocked(int stage) => stage >= 0 && stage < _stages.Count && (stage == 0 || StarsOf(stage - 1) > 0);

        public bool IsRegionUnlocked(int region) => region >= 0 && region < _regions.Count && IsUnlocked(_regions[region].FirstStage);

        /// <summary>Màn nên đánh tiếp: màn đã mở đầu tiên chưa có sao; thắng hết rồi thì màn chưa đủ 3 sao đầu tiên; -1 nếu đủ 3 sao cả bản đồ.</summary>
        public int NextStage
        {
            get
            {
                for (int i = 0; i < _stages.Count; i++)
                    if (IsUnlocked(i) && StarsOf(i) == 0) return i;
                for (int i = 0; i < _stages.Count; i++)
                    if (StarsOf(i) < 3) return i;
                return -1;
            }
        }

        /// <summary>Chỉ số quái chuẩn của màn (đúng công thức chỉ số thú G8 của giai đoạn đó × hệ số màn).</summary>
        public PetStats CreatureStats(int stage)
        {
            AdventureStage s = _stages[stage];
            StatsConfig c = _pets.Config.Stats;
            PetStats p = StatsRules.Compute(s.Stage, AdultForm.None, 1f, c);
            p.Hp *= s.StatFactor;
            p.Atk *= s.StatFactor;
            p.Def *= s.StatFactor;
            p.Spd *= s.StatFactor;
            p.Power = StatsRules.Power(p, c);
            return p;
        }

        /// <summary>Độ khó so với thú hiện tại (lực chiến sinh vật / lực chiến thú, đã tính bệnh).</summary>
        public AdventureDifficulty DifficultyOf(int stage)
        {
            float mine = _evo.Stats.Power;
            if (mine <= 0f) return AdventureDifficulty.VeryHard;
            float ratio = CreatureStats(stage).Power / mine;
            float[] t = _cfg.DifficultyRatios;
            if (ratio < t[0]) return AdventureDifficulty.Easy;
            if (ratio < t[1]) return AdventureDifficulty.Fair;
            return ratio < t[2] ? AdventureDifficulty.Hard : AdventureDifficulty.VeryHard;
        }

        /// <summary>Đánh được màn này không: màn đã mở + thú khỏe, thức, đủ năng lượng.</summary>
        public bool CanStart(int stage, out string reason)
        {
            reason = null;
            if (stage < 0 || stage >= _stages.Count) reason = "không có màn này";
            else if (!IsUnlocked(stage)) reason = "chưa mở: thắng màn trước đã";
            else if (!BattleSession.CanStart(_pets, _health, out string why)) reason = _pets.HasPet ? "thú " + why : "chưa có bé";
            else if (_pets.Current.Needs.Energy < _cfg.MinEnergy)
                reason = Features.Shop ? "bé mệt rồi, cho bé ngủ hoặc uống nước tăng lực đã" : "bé mệt rồi, cho bé ngủ một lát đã";
            return reason == null;
        }

        /// <summary>Kịch bản Săn quái của màn: các đợt quái rừng + chỉ số quái chuẩn (cố định theo màn).</summary>
        public HuntPlan PlanFor(int stage, bool path = false)
        {
            AdventureStage s = _stages[stage];
            return path ? HuntPathPlans.Create(s.Region, s.Number, s.Boss, CreatureStats(stage))
                        : HuntPlan.Create(s.Region, s.Number, s.Boss, CreatureStats(stage));
        }

        /// <summary>Màn này có kiểu săn vẽ đường không (G70, bản thử: chương 1).</summary>
        public bool HasPath(int stage) => stage >= 0 && stage < _stages.Count && HuntPathConfig.Has(_stages[stage].Region);

        /// <summary>Đi săn màn này. Gọi <see cref="CanStart"/> trước.</summary>
        public HuntSession StartHunt(int stage, ulong seed, HuntConfig cfg = null) =>
            new HuntSession(_pets, _evo, this, stage, seed, cfg, null, Seeds, Loot);

        // ------------------------------------------------------------------ sổ tay quái rừng (Phase 10.3)

        private static readonly MonsterKind[] AllKinds = (MonsterKind[])Enum.GetValues(typeof(MonsterKind));

        /// <summary>Mọi loài quái (thứ tự trong sổ tay).</summary>
        public static IReadOnlyList<MonsterKind> BookKinds => AllKinds;

        public int KillsOf(MonsterKind kind)
        {
            AdventureData d = Data;
            int i = (int)kind;
            return d != null && i < d.Kills.Count ? Math.Max(0, d.Kills[i]) : 0;
        }

        /// <summary>Đã gặp (hạ được ít nhất 1 con) chưa: chưa gặp thì sổ tay hiện "???".</summary>
        public bool HasMet(MonsterKind kind) => KillsOf(kind) > 0;

        public int MetCount
        {
            get
            {
                int n = 0;
                foreach (MonsterKind k in AllKinds)
                    if (HasMet(k)) n++;
                return n;
            }
        }

        private int[] Milestones(MonsterKind kind) => MonsterBook.Get(kind).Boss ? _cfg.BossBookMilestones : _cfg.BookMilestones;
        private int[] MilestoneCoins(MonsterKind kind) => MonsterBook.Get(kind).Boss ? _cfg.BossBookCoins : _cfg.BookCoins;

        /// <summary>Mốc kế tiếp của loài này: (số con cần hạ, Coin thưởng); hết mốc thì (-1, 0).</summary>
        public (int kills, int coins) NextMilestone(MonsterKind kind)
        {
            AdventureData d = Data;
            int i = (int)kind;
            int level = d != null && i < d.BookLevel.Count ? d.BookLevel[i] : 0;
            int[] m = Milestones(kind), c = MilestoneCoins(kind);
            return level < m.Length ? (m[level], level < c.Length ? c[level] : 0) : (-1, 0);
        }

        /// <summary>Ghi số quái vừa hạ (theo loài) vào sổ tay; loài nào vượt mốc thì thưởng Coin (mỗi mốc 1 lần). HuntSession gọi khi hết trận.</summary>
        public List<BookReward> RecordKills(IReadOnlyList<int> killsByKind)
        {
            var rewards = new List<BookReward>();
            AdventureData d = Data;
            if (d == null || killsByKind == null) return rewards;
            bool any = false;
            for (int i = 0; i < killsByKind.Count && i < AllKinds.Length; i++)
            {
                int add = killsByKind[i];
                if (add <= 0) continue;
                any = true;
                while (d.Kills.Count <= i) d.Kills.Add(0);
                while (d.BookLevel.Count <= i) d.BookLevel.Add(0);
                d.Kills[i] += add;
                MonsterKind kind = AllKinds[i];
                int[] m = Milestones(kind), c = MilestoneCoins(kind);
                while (d.BookLevel[i] < m.Length && d.Kills[i] >= m[d.BookLevel[i]])
                {
                    int level = d.BookLevel[i];
                    int coins = level < c.Length ? c[level] : 0;
                    d.BookLevel[i]++;
                    if (_wallet != null && coins > 0) _wallet.Add(coins, "sổ tay quái: " + MonsterBook.Get(kind).Name + " " + m[level] + " con");
                    rewards.Add(new BookReward(kind, m[level], _wallet != null ? coins : 0));
                }
            }
            if (any) _pets.Save();
            return rewards;
        }

        /// <summary>Màn kế tiếp đã mở (nút "Đánh tiếp" ở thẻ kết quả), -1 nếu không có.</summary>
        public int NextAfter(int stage) => stage + 1 < _stages.Count && IsUnlocked(stage + 1) ? stage + 1 : -1;

        /// <summary>Sao của 1 trận theo kết quả + %HP thú còn lại (0 = thua / hòa / bỏ cuộc).</summary>
        public int StarsFor(bool won, float hpLeft01)
        {
            if (!won) return 0;
            if (hpLeft01 >= _cfg.ThreeStarHp - 1e-4f) return 3;
            return hpLeft01 >= _cfg.TwoStarHp - 1e-4f ? 2 : 1;
        }

        /// <summary>Hết 1 lần săn: tính sao (theo %HP bé còn lại), cộng Coin, ghi tiến độ, lưu file (HuntSession gọi).</summary>
        public AdventureResult Complete(int stage, bool won, float hpLeft01)
        {
            if (stage < 0 || stage >= _stages.Count) throw new ArgumentOutOfRangeException(nameof(stage));
            AdventureData d = Data ?? throw new InvalidOperationException("Chưa nạp file lưu");
            AdventureStage s = _stages[stage];
            int before = StarsOf(stage);
            int stars = StarsFor(won, hpLeft01);
            var r = new AdventureResult { Stage = stage, Won = won, Stars = stars, BestStars = Math.Max(before, stars) };
            if (!won)
            {
                d.Losses++;
                _pets.Save();
                return r;
            }
            d.Wins++;
            while (d.Stars.Count <= stage) d.Stars.Add(0);
            d.Stars[stage] = r.BestStars;
            r.NewStars = Math.Max(0, stars - before);
            r.FirstClear = before == 0;
            float coins = 0f;
            for (int k = before + 1; k <= stars; k++) coins += k == 1 ? s.Coins : s.Coins * _cfg.NewStarCoinFactor;
            if (r.NewStars == 0) coins = s.Coins * _cfg.RepeatCoinFactor;
            r.Coins = Math.Max(1, (int)Math.Round(coins));
            if (_wallet != null) _wallet.Add(r.Coins, "thám hiểm " + s.Code);
            else r.Coins = 0;
            if (s.Boss && r.FirstClear && s.Region + 1 < _regions.Count) r.UnlockedRegion = s.Region + 1;
            _pets.Save();
            _bus?.Publish(new AdventureWon(stage, stars, r.NewStars, r.FirstClear));
            return r;
        }

        /// <summary>Công cụ test (bảng DEV): mở hết bản đồ (mỗi màn 1 sao) hoặc xóa tiến độ.</summary>
        public void SetAllForDebug(int stars)
        {
            AdventureData d = Data;
            if (d == null) return;
            d.Stars.Clear();
            for (int i = 0; i < _stages.Count && stars > 0; i++) d.Stars.Add(Math.Min(3, stars));
            _pets.Save();
        }

        private void BuildMap()
        {
            AddRegion("Đồi Cỏ Gió", "Đồi cỏ sau vườn: chất nhờn lúc nhúc, dơi bay vù vù. Hợp với bé mới nở; nửa sau chương cho bé Child.");
            AddRegion("Rừng Nấm", "Rừng rậm đầy nấm phát sáng. Nấm độc phun bào tử dọc vệt đỏ: bước ngang là né được.");
            AddRegion("Hồ Sương", "Hồ nước phủ sương mờ. Đá rêu đập đất cả vòng đỏ to: thấy là chạy xa ra.");
        }

        /// <summary>1 chương: 6 màn, màn 6 trùm; giai đoạn chuẩn từng màn theo <see cref="AdventureConfig.ChapterStages"/>.</summary>
        private void AddRegion(string name, string blurb)
        {
            int ri = _regions.Count;
            if (ri >= _cfg.ChapterStages.Length) return;
            EvolutionStage[] stages = _cfg.ChapterStages[ri];
            var region = new AdventureRegion
            {
                Index = ri, Name = name, Blurb = blurb, Stage = stages[0], FirstStage = _stages.Count,
                StageCount = Math.Min(stages.Length, _cfg.StageFactors.Length),
            };
            _regions.Add(region);
            for (int n = 1; n <= region.StageCount; n++)
            {
                bool boss = n == region.StageCount;
                int index = _stages.Count;
                int coins = _cfg.CoinsBase + _cfg.CoinsPerStage * index;
                _stages.Add(new AdventureStage
                {
                    Index = index,
                    Region = ri,
                    Number = n,
                    Boss = boss,
                    Creature = HuntPlan.TitleFor(ri, n, boss),
                    Stage = stages[n - 1],
                    StatFactor = _cfg.StageFactors[n - 1],
                    Coins = boss ? (int)Math.Round(coins * _cfg.BossCoinFactor) : coins,
                });
            }
        }
    }
}
