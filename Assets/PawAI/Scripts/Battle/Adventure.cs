using System;
using System.Collections.Generic;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Battle
{
    /// <summary>1 map trên bản đồ Săn quái (GDD G96). Stage = tuổi bé hợp với map.</summary>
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

        /// <summary>Quái khỏe ngang bé cỡ nào: 0 = Baby, 1 = Child, 2 = Teen, 3 = Adult, 4 = Ultimate, số lẻ = giữa 2 giai đoạn.</summary>
        public float Level;

        /// <summary>Thắng lần đầu thì học được chiêu này. null = màn này không dạy chiêu mới.</summary>
        public SkillInfo Lesson => SkillBook.TaughtAt(Index);

        /// <summary>Coin thưởng khi thắng lần đầu (1 sao).</summary>
        public int Coins;

        /// <summary>Mã màn hiện cho người chơi, vd "2-5".</summary>
        public string Code => (Region + 1) + "-" + Number;
    }

    /// <summary>Số liệu Thám hiểm (chỉnh ở đây, không phải sửa code) — GDD G15.</summary>
    public sealed class AdventureConfig
    {
        /// <summary>
        /// Sức quái ở đầu mỗi map + cuối map 10 (0 = Baby ... 4 = Ultimate, xem <see cref="AdventureStage.Level"/>), trong map tăng đều từng màn (G96: 10 map × 10 màn).
        /// Đo bằng máy chơi (GDD G96, Tools/HuntBalance): ở đúng tuổi, người mới vẫn qua được mấy map đầu, tới map 8–10 phải vẽ khéo.
        /// </summary>
        public float[] MapLevels = { 0f, 0.6f, 1.3f, 2f, 2.7f, 3f, 3.25f, 3.5f, 3.8f, 4.1f, 4.4f };

        /// <summary>
        /// Quái cắn mạnh gấp mấy, ở đầu mỗi map + cuối map 10: map 1 hiền, tăng dần tới map 4 rồi giữ nguyên (29/12, trước tăng tới 1,25): từ đó quái mạnh lên
        /// chỉ theo <see cref="MapLevels"/>, để bé khỏe nhất game (Ultimate + đủ bí ngô) với tay thường vẫn qua được map 8–10, riêng hệ Lửa còn khó (GDD G96, Tools/HuntBalance -- lực).
        /// </summary>
        public float[] MapAtk = { 0.35f, 0.6f, 0.7f, 0.73f, 0.73f, 0.73f, 0.73f, 0.73f, 0.73f, 0.73f, 0.73f };

        /// <summary>Tuổi bé thường đi tới màn này (ghi trên thẻ map, đo cân bằng): map 1 Baby rồi Child, map 2 Child, map 3 Teen, map 4–6 Adult, map 7 trở lên Ultimate.</summary>
        public static EvolutionStage StageFor(int index) =>
            index < 5 ? EvolutionStage.Baby : index < 20 ? EvolutionStage.Child : index < 30 ? EvolutionStage.Teen : index < 60 ? EvolutionStage.Adult : EvolutionStage.Ultimate;

        /// <summary>Màn giữ tổ (vừa đánh vừa giữ) và màn trùm: quái cắn nhẹ lại bấy nhiêu.</summary>
        public float ProtectAtk = 0.55f, BossAtk = 0.85f;

        private static float Along(float[] a, int index)
        {
            float x = index / (float)SkillBook.StagesPerMap;
            int i = Math.Max(0, Math.Min(a.Length - 2, (int)x));
            return a[i] + (a[i + 1] - a[i]) * (x - i);
        }

        public float LevelAt(int index) => Along(MapLevels, index);

        public float AtkAt(int index, HuntGoal goal) =>
            Along(MapAtk, index) * (goal == HuntGoal.Protect ? ProtectAtk : goal == HuntGoal.Boss ? BossAtk : 1f);

        /// <summary>Thắng còn ≥ bấy nhiêu %HP thì được 2 / 3 sao (thắng = 1 sao).</summary>
        public float TwoStarHp = 0.4f;
        public float ThreeStarHp = 0.7f;

        /// <summary>Coin thắng lần đầu = CoinsBase + CoinsPerStage × số thứ tự màn; trùm ×BossCoinFactor.</summary>
        public float CoinsBase = 2f;
        public float CoinsPerStage = 0.03f;   // 27/12: 100 màn ngắn thay 18 màn dài, tổng Coin cả bản đồ vẫn vừa (Docs/ECONOMY.md)
        public float BossCoinFactor = 2f;

        public int CoinsAt(int index) =>
            (int)Math.Round((CoinsBase + CoinsPerStage * index) * (index % SkillBook.StagesPerMap == SkillBook.StagesPerMap - 1 ? BossCoinFactor : 1f));

        /// <summary>Mỗi sao mới sau sao đầu được thêm bấy nhiêu phần Coin lần đầu; thắng lại (không thêm sao) được bấy nhiêu phần.</summary>
        public float NewStarCoinFactor = 0.5f;
        public float RepeatCoinFactor = 0.12f;

        /// <summary>Năng lượng của bé dưới mức này thì không đi thám hiểm được (mỗi trận tốn năng lượng như đấu Bot).</summary>
        public float MinEnergy = 15f;

        /// <summary>So lực chiến sinh vật / thú: dưới mốc đầu = Dễ, rồi Vừa, Khó, trên mốc cuối = Rất khó.</summary>
        public float[] DifficultyRatios = { 0.9f, 1.05f, 1.25f };

        /// <summary>
        /// Sổ tay quái rừng (Phase 10.3): hạ đủ số con của 1 loài thì được thưởng Coin, mỗi mốc 1 lần (lần đầu gặp cũng có quà).
        /// Trùm ít gặp nên mốc thấp hơn.
        /// </summary>
        public int[] BookMilestones = { 1, 10, 30, 100 };
        public int[] BookCoins = { 2, 6, 12, 30 };   // 22/12, 26/12 giảm (Docs/ECONOMY.md)
        public int[] BossBookMilestones = { 1, 3, 10, 25 };
        public int[] BossBookCoins = { 6, 10, 15, 30 };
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

        /// <summary>Phút lớn vừa cộng nhờ sao mới.</summary>
        public double Growth;

        /// <summary>Vừa thắng trùm lần đầu: mở map này (-1 = không mở map mới).</summary>
        public int UnlockedRegion = -1;

        /// <summary>Vừa thắng trùm map 3 mà bé chưa có hệ: map sau chờ bé tiến hóa.</summary>
        public bool WaitsForElement;

        /// <summary>Chiêu vừa học được nhờ thắng màn này lần đầu (null = không có).</summary>
        public SkillInfo Learned;
    }

    /// <summary>
    /// Thám hiểm (Phase 7.2, C# thuần): bản đồ 10 map × 10 màn (G96; trước đó 3 chương × 6 màn, 5 vùng × 5 màn — file lưu cũ tự đổi chỗ sao). Mỗi màn là 1 lần Săn quái rừng
    /// (HuntSession / HuntSimulation), màn cuối map có trùm. Thắng màn đầu tiên có ấn mới thì bé học được chiêu của ấn đó (<see cref="SkillBook"/>).
    /// Map 1–3 ai cũng đi được, từ map 4 cần bé đã tiến hóa vào hệ (<see cref="HasElement"/>).
    /// Thắng = 1 sao, còn ≥ 40% / 70% HP = 2 / 3 sao. Coin khi thắng lần đầu, mỗi sao mới, ít hơn khi thắng lại; giờ lớn chỉ theo sao mới (GDD G102).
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

        /// <summary>Kiểu bản đồ đang dùng (ghi vào file lưu để đổi chỗ sao khi bản đồ đổi): 0 = 5 vùng × 5 màn cũ, 1 = 3 chương × 6 màn, 2 = 10 map × 10 màn.</summary>
        public const int MapLayout = 2;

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
        /// File lưu từ bản đồ cũ. 5 vùng × 5 màn → 3 chương × 6 màn (sao trùm cũ sang màn trùm mới) → 10 map × 10 màn: chương 1 cũ thành map 1, chương 2 thành map 2–3,
        /// chương 3 thành map 4; đã đi được mấy phần chương thì mở sẵn bấy nhiêu phần map, sao giữ như cũ, không trả Coin lại. Bé đã có hệ thì giữ khiên hệ,
        /// chiêu hệ, Tuyệt chiêu đang có dù chưa tới map dạy chúng (<see cref="AdventureData.KeptSkills"/>).
        /// </summary>
        private void MigrateLayout(AdventureData d)
        {
            var old = new List<int>(d.Stars);
            int from = d.Layout;
            d.Layout = MapLayout;
            if (old.Count > 0)
            {
                int At(int i) => i >= 0 && i < old.Count ? old[i] : 0;
                if (from == 0)
                {
                    var six = new int[18];
                    for (int r = 0; r < 3; r++)
                    {
                        for (int n = 0; n < 4; n++) six[r * 6 + n] = At(r * 5 + n);
                        six[r * 6 + 4] = At(r * 5 + 4) > 0 ? 1 : 0;   // màn giữ tổ chưa có ở bản đồ đầu: đã hạ trùm thì coi như qua
                        six[r * 6 + 5] = At(r * 5 + 4);
                    }
                    old = new List<int>(six);
                }
                d.Stars.Clear();
                for (int i = 0; i < 40; i++)   // map 1 ← chương 1, map 2–3 ← chương 2, map 4 ← chương 3
                {
                    int chapter = i < 10 ? 0 : i < 30 ? 1 : 2, first = chapter == 0 ? 0 : chapter == 1 ? 10 : 30, count = chapter == 1 ? 20 : 10;
                    d.Stars.Add(Math.Max(0, Math.Min(3, At(chapter * 6 + (int)((i - first + 0.5f) * 6f / count)))));
                }
                while (d.Stars.Count > 0 && d.Stars[d.Stars.Count - 1] == 0) d.Stars.RemoveAt(d.Stars.Count - 1);
            }
            if (HasElement && (from == 1 || old.Count > 0)) d.KeptSkills = SkillBook.Bit(SkillId.Guard) | SkillBook.Bit(SkillId.Element) | SkillBook.Bit(SkillId.Ultimate);
        }

        // ------------------------------------------------------------------ chiêu đã học, bộ mang đi đấu (G96)

        private BattleKit Bare => BattleSession.KitOf(_evo);

        /// <summary>Bé đã tiến hóa vào hệ: đi được map 4 trở lên, dùng được chiêu hệ.</summary>
        public bool HasElement => _pets.HasPet && Bare.HasElement;

        /// <summary>Mọi chiêu bé đã học (bit theo <see cref="SkillId"/>): chữ V + chiêu của các màn dạy chiêu đã thắng.</summary>
        public int Learned
        {
            get
            {
                AdventureData d = Data;
                return SkillBook.Learned(i => StarsOf(i) > 0) | ((d?.KeptSkills ?? 0) & SkillBook.Everything);
            }
        }

        /// <summary>Chiêu dùng được ngay lúc này (chiêu hệ cần bé có hệ).</summary>
        public int Usable => SkillBook.Allowed(Learned, Bare);

        /// <summary>6 chiêu người chơi tự tay chọn (0 = chưa chọn lần nào), chưa bù chỗ trống.</summary>
        public int Chosen => (Data?.Loadout ?? 0) & Usable;

        /// <summary>Bộ mang vào 1vs1 / Leo tháp: chiêu đã chọn, còn chỗ thì tự thêm chiêu nên mang.</summary>
        public int Loadout => SkillBook.Loadout(Data?.Loadout ?? 0, Learned, Bare);

        public void SetLoadout(int moves)
        {
            AdventureData d = Data;
            if (d == null) return;
            d.Loadout = SkillBook.Trim(moves & Usable);
            _pets.Save();
        }

        /// <summary>Bộ chiêu của bé khi đi săn (mọi chiêu đã học) / khi đấu 1vs1, Leo tháp (6 chiêu đã chọn).</summary>
        public BattleKit HuntKit => Bare.WithMoves(Usable);
        public BattleKit DuelKit => Bare.WithMoves(Loadout);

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

        /// <summary>Màn đầu luôn mở; màn sau mở khi màn trước đã thắng (có sao). Từ map 4 còn cần bé đã tiến hóa vào hệ.</summary>
        public bool IsUnlocked(int stage) => stage >= 0 && stage < _stages.Count && (stage == 0 || StarsOf(stage - 1) > 0) && !NeedsElement(stage);

        /// <summary>Màn này đang khóa vì bé chưa có hệ (map 4 trở lên).</summary>
        public bool NeedsElement(int stage) => stage >= (SkillBook.ElementMap - 1) * SkillBook.StagesPerMap && !HasElement;

        public bool IsRegionUnlocked(int region) => region >= 0 && region < _regions.Count && IsUnlocked(_regions[region].FirstStage);

        /// <summary>Màn nên đánh tiếp: màn đã mở đầu tiên chưa có sao; thắng hết rồi thì màn chưa đủ 3 sao đầu tiên; -1 nếu đủ 3 sao cả bản đồ.</summary>
        public int NextStage
        {
            get
            {
                for (int i = 0; i < _stages.Count; i++)
                    if (IsUnlocked(i) && StarsOf(i) == 0) return i;
                for (int i = 0; i < _stages.Count; i++)
                    if (IsUnlocked(i) && StarsOf(i) < 3) return i;
                return -1;
            }
        }

        /// <summary>Chỉ số quái chuẩn của màn (công thức chỉ số thú G8 ở mức <see cref="AdventureStage.Level"/>).</summary>
        public PetStats CreatureStats(int stage)
        {
            AdventureStage s = _stages[stage];
            StatsConfig c = _pets.Config.Stats;
            return StatsAt(s.Level, c);
        }

        /// <summary>Chỉ số của thú chuẩn ở mức `level` (0 = Baby ... 4 = Ultimate, giữa 2 mức thì lấy ở giữa, quá 4 thì tăng tiếp cùng nhịp).</summary>
        public static PetStats StatsAt(float level, StatsConfig c)
        {
            float[] m = c.StageMultiplier;
            int i = Math.Max(0, Math.Min(m.Length - 2, (int)level));
            float k = m[i] + (m[i + 1] - m[i]) * (level - i);
            var p = new PetStats { Hp = c.BaseHp * k, Atk = c.BaseAtk * k, Def = c.BaseDef * k, Spd = c.BaseSpd * k, Crit = c.BaseCrit };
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
            else if (NeedsElement(stage)) reason = "chờ bé tiến hóa vào hệ mới đi được từ map " + SkillBook.ElementMap;
            else if (!IsUnlocked(stage)) reason = "chưa mở: thắng màn trước đã";
            else if (!BattleSession.CanStart(_pets, _health, out string why)) reason = _pets.HasPet ? "thú " + why : "chưa có bé";
            else if (_pets.Current.Needs.Energy < _cfg.MinEnergy)
                reason = Features.Shop ? "bé mệt rồi, cho bé ngủ hoặc uống nước tăng lực đã" : "bé mệt rồi, cho bé ngủ một lát đã";
            return reason == null;
        }

        /// <summary>Kịch bản Săn quái của màn: các đợt quái rừng + chỉ số quái chuẩn (cố định theo màn).</summary>
        public HuntPlan PlanFor(int stage)
        {
            AdventureStage s = _stages[stage];
            HuntPlan p = HuntPlan.Create(s.Region, s.Number, s.Boss, CreatureStats(stage));
            p.PathAtk = _cfg.AtkAt(stage, p.Goal);
            return p;
        }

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
            int known = r.FirstClear ? LearnedBefore(stage) : 0;
            if (r.FirstClear && s.Lesson != null && (known & s.Lesson.Bit) == 0) r.Learned = s.Lesson;
            float coins = 0f;
            for (int k = before + 1; k <= stars; k++) coins += k == 1 ? s.Coins : s.Coins * _cfg.NewStarCoinFactor;
            if (r.NewStars == 0) coins = s.Coins * _cfg.RepeatCoinFactor;
            r.Coins = Math.Max(1, (int)Math.Round(coins));
            if (_wallet != null) _wallet.Add(r.Coins, "thám hiểm " + s.Code);
            else r.Coins = 0;
            if (s.Boss && r.FirstClear && s.Region + 1 < _regions.Count)
            {
                if (IsRegionUnlocked(s.Region + 1)) r.UnlockedRegion = s.Region + 1;
                else r.WaitsForElement = NeedsElement(_regions[s.Region + 1].FirstStage);
            }
            r.Growth = _evo.AddStarGrowth(false, stage, stars, before);
            _pets.Save();
            _bus?.Publish(new AdventureWon(stage, stars, r.NewStars, r.FirstClear));
            return r;
        }

        /// <summary>Chiêu đã có trước khi tính màn `stage` (bản lưu cũ giữ sẵn vài chiêu hệ).</summary>
        private int LearnedBefore(int stage) => SkillBook.Learned(i => i != stage && StarsOf(i) > 0) | (Data?.KeptSkills ?? 0);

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
            for (int m = 0; m < HuntMaps.Count; m++)
            {
                HuntMap map = HuntMaps.Get(m);
                int first = _stages.Count;
                _regions.Add(new AdventureRegion
                {
                    Index = m, Name = map.Name, Blurb = map.Blurb, FirstStage = first, StageCount = SkillBook.StagesPerMap,
                    Stage = AdventureConfig.StageFor(first + SkillBook.StagesPerMap - 1),
                });
                for (int n = 1; n <= SkillBook.StagesPerMap; n++)
                {
                    bool boss = n == SkillBook.StagesPerMap;
                    int index = _stages.Count;
                    _stages.Add(new AdventureStage
                    {
                        Index = index, Region = m, Number = n, Boss = boss, Creature = HuntPlan.TitleFor(m, n, boss), Level = _cfg.LevelAt(index),
                        Stage = AdventureConfig.StageFor(index), Coins = _cfg.CoinsAt(index),
                    });
                }
            }
        }
    }
}
