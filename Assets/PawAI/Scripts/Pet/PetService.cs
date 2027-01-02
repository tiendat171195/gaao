using System;
using System.Collections.Generic;
using PawAI.Core;

namespace PawAI.Pet
{
    /// <summary>Dữ liệu 1 con thú (lưu trên máy; có máy chủ riêng thì sao lưu thêm lên máy chủ).</summary>
    public sealed class PetData
    {
        public string Id;
        public string Name;
        public PetDna Dna;
        public HiddenGenes Hidden;
        public DateTime BornAtUtc;

        /// <summary>Thời điểm đã tính nhu cầu tới (để tính bù khi tắt app quay lại).</summary>
        public DateTime LastSimulatedUtc;

        public PetNeeds Needs;
        public bool IsSleeping;

        /// <summary>
        /// Đang ngủ ở đâu (<see cref="PawAI.Pet.SleepPlace"/>, 25/12) + điểm bé nằm trên mặt đất: tắt game mở lại bé vẫn nằm đúng chỗ đó.
        /// Thức = None. File cũ đang ngủ mà không có số này: hồi đó bé chỉ ngủ trong chòi (PetService.LoadOrCreate điền Hut).
        /// </summary>
        public SleepPlace SleepPlace;
        public float SleepX, SleepZ;

        /// <summary>Sức khỏe: đồng hồ bỏ bê, giai đoạn bệnh, hồi phục (Phase 2.1).</summary>
        public PetHealth Health = new PetHealth();

        /// <summary>Lớn lên: giai đoạn tiến hóa, dạng Adult, điểm tập, CareScore (Phase 2.2).</summary>
        public PetGrowth Growth = new PetGrowth();

        /// <summary>Bậc rank cao nhất con thú này từng đạt khi đấu PvP (ghi lên bia mộ). None = chưa đấu.</summary>
        public RankTier BestTier;

        /// <summary>
        /// Tình thân + món khoái + trò + sổ kỷ niệm (Phase 12). Cố ý không khởi tạo sẵn: file cũ đọc ra null thì
        /// PetService tặng sẵn điểm theo số ngày đã nuôi (xem <see cref="BondRules.Backfill"/>).
        /// </summary>
        public BondData Bond;

        /// <summary>
        /// Bộ não riêng của bé (Phase 14): tính nết, thói quen của bạn, điều bé nhớ, trí nhớ trận đấu. File cũ đọc ra null thì
        /// PetService tạo mới theo tính cách bẩm sinh (<see cref="BrainRules.NewBrain"/>).
        /// </summary>
        public BrainData Brain;

        /// <summary>Đi vệ sinh (16/12): bé buồn đi lúc nào, đã quen góc cát chưa, vệt bậy trên cỏ chưa dọn, góc cát bẩn tới đâu. null = file cũ.</summary>
        public PawAI.Core.ToiletData Toilet;

        /// <summary>Bữa ăn + khát nước (bản 15, Dat 16/12): khát tới đâu, đã ăn món gì bao nhiêu bữa. null = file cũ.</summary>
        public PawAI.Core.MealData Meals;

        /// <summary>Quầy hàng 18/12: bé đã xem pháo hoa bao nhiêu lần (càng quen càng bớt sợ). File cũ = 0.</summary>
        public int FireworksSeen;

        /// <summary>Lần gần nhất ngồi ghế được hồi sức (tắt mở game không hồi lại ngay được). null = chưa.</summary>
        public DateTime? LastBenchUtc;

        /// <summary>Lần vắng gần nhất bé đã tự làm những gì (GDD G107). null = chưa có / file cũ.</summary>
        public AwayLog Away;

        /// <summary>Bản sao đủ để đoán trước các chỉ số lúc vắng (thông báo): đổi thoải mái, bé thật không đổi.</summary>
        public PetData ForForecast()
        {
            var p = (PetData)MemberwiseClone();
            p.Needs = Needs?.Clone();
            p.Health = Health?.Clone();
            p.Away = null;
            if (Toilet != null)
                p.Toilet = new PawAI.Core.ToiletData
                {
                    Urge = Toilet.Urge, UpdatedUtc = Toilet.UpdatedUtc, Dirt = Toilet.Dirt, SandDays = Toilet.SandDays, Days = Toilet.Days,
                    LastDay = Toilet.LastDay, Mess = new List<PawAI.Core.ToiletMess>(Toilet.Mess ?? new List<PawAI.Core.ToiletMess>()),
                };
            if (Meals != null) p.Meals = new PawAI.Core.MealData { Thirst = Meals.Thirst, UpdatedUtc = Meals.UpdatedUtc };
            return p;
        }

        public double AgeDays(DateTime nowUtc) => (nowUtc - BornAtUtc).TotalDays;
    }

    /// <summary>File lưu game: 1 người = 1 thú (hoặc 1 quả trứng chờ nở) + các bia mộ.</summary>
    public sealed class GameSave
    {
        /// <summary>
        /// 2 = Phase 2.1 (thêm sức khỏe, trứng, bia mộ). 3 = Phase 5.1 (thêm ví Coin). 4 = Phase 5.2 (thêm phụ kiện + trang trí).
        /// 5 = Phase 4.3 (thêm rank Elo + mùa giải). 6 = Phase 7.2 (thêm Thám hiểm).
        /// 7 = Phase 7.3 (nhiệm vụ ngày, quà đăng nhập, điểm đào). 8 = Phase 10.2 (vườn rau).
        /// 9 = Phase 12 (tình thân, trò, sổ kỷ niệm, đi dạo). 10 = Phase 13 (mong muốn, nhật ký, món nấu).
        /// 11 = Phase 14 (bộ não riêng của bé: tính nết, thói quen, trí nhớ trận đấu).
        /// 12 = Phase 23 (giờ lớn: file cũ lấy giờ lớn = số giờ tuổi, giữ giai đoạn đang có; thuốc tặng lần ốm đầu).
        /// 13 = Phase 27 (Brain v2: lịch của chủ, nhật ký 7 ngày, cách dạy đánh khi săn, não sơ sinh theo loài).
        /// 14 = "Dạo cùng bé" làm lại từ đầu (sổ đi dạo cũ: hoa ép, sương mù, điểm mốc, bỏ đi; sổ mới bắt đầu từ 0).
        /// 15 = bữa ăn từ từ + khát nước (PetData.Meals; file cũ đọc ra null, MealService tự tạo: bé chưa khát).
        /// 16 = quầy hàng làm lại (18/12): túi đồ (GameSave.Bag) — thức ăn phải mua. File cũ đọc ra null: tạo túi kèm
        /// gói quà chào mừng (EconomyConfig.WelcomeBag) để người chơi cũ không bị đói ngay.
        /// File bản cũ vẫn đọc được.
        /// </summary>
        public const int CurrentVersion = 16;
        public int Version = CurrentVersion;

        /// <summary>Thú đang sống. null khi thú đã mất và trứng chưa nở.</summary>
        public PetData Pet;

        /// <summary>Trứng chờ nở (sau khi thú mất).</summary>
        public EggData Egg;

        /// <summary>
        /// 4 mẫu mèo đang chờ người chơi chọn (26/12): lúc đầu game (kèm bé tạm ở Pet) hoặc trứng sắp nở. null = không có gì phải chọn.
        /// File cũ đọc ra null: người đang nuôi bé không bị hỏi lại.
        /// </summary>
        public LitterData Litter;

        public List<MemorialEntry> Memorials = new List<MemorialEntry>();

        /// <summary>
        /// Ví Coin của người chơi (còn nguyên khi thú mất). Cố ý không khởi tạo sẵn: file cũ chưa có ví
        /// đọc ra null, lúc đó mới cấp số Coin khởi đầu (xem <see cref="PetService.Wallet"/>).
        /// </summary>
        public WalletData Wallet;

        /// <summary>Túi đồ mua ở quầy (bản 16): thức ăn, đồ chơi 1 lần, thuốc / vitamin. Cố ý không khởi tạo sẵn (xem PetService.Bag).</summary>
        public BagData Bag;

        /// <summary>Sổ giao dịch tiền thật đã giao hàng (GDD G90, của người chơi). File cũ chưa có thì tạo rỗng khi cần.</summary>
        public PurchaseLedger Purchases;

        /// <summary>Ví Ngọc Mắt Mèo, tiền tệ mua bằng tiền thật (GDD G90, của người chơi). File cũ chưa có thì tạo rỗng khi cần.</summary>
        public GemData Gems;

        /// <summary>Sổ thu chi + mốc của các bé đã mất mà máy chủ chưa xem (GDD G105, của người chơi). File cũ chưa có thì mở sổ lúc nạp.</summary>
        public TradeBook Book;
        public List<PetMarks> Gone;

        /// <summary>Phụ kiện + đồ trang trí đã mua (còn nguyên khi thú mất). File cũ chưa có thì tạo rỗng khi cần.</summary>
        public CosmeticsData Cosmetics;

        /// <summary>Rank Elo + mùa giải của người chơi (bé mất thì về như người mới). File cũ chưa có thì tạo khi cần (Elo khởi đầu).</summary>
        public RankData Rank;

        /// <summary>Tiến độ Thám hiểm (sao từng màn). File cũ chưa có thì tạo rỗng khi cần.</summary>
        public AdventureData Adventure;

        /// <summary>Tiến độ Leo tháp (G53: sao từng tầng, rương khối). File cũ chưa có thì tạo rỗng khi cần.</summary>
        public TowerData Tower;

        /// <summary>Điểm danh theo chuỗi ngày + điểm đào hôm nay. File cũ chưa có thì tạo khi cần.</summary>
        public DailyData Daily;

        /// <summary>Lịch ngày game (đổi ngày 6 giờ sáng GMT+7), battle pass, hòm thư (26/12, đều của người chơi). File cũ chưa có thì tạo khi cần.</summary>
        public CalendarData Calendar;
        public PassData Pass;
        public NoticeData Notices;

        /// <summary>Vườn rau: luống đất, hạt giống, giỏ quả (Phase 10.2). File cũ chưa có thì tạo khi cần.</summary>
        public FarmData Farm;

        /// <summary>Sổ "Dạo cùng bé" (bản 14: khoảnh khắc, bạn thú, kỷ vật, bưu thiếp; bé mất thì về 0). File cũ chưa có thì tạo khi cần.</summary>
        public WalkData Walk;

        /// <summary>Phase 23: đã nhận thuốc tặng lần bé ốm đầu tiên chưa (1 lần / người chơi, bé mới vẫn không nhận lại).</summary>
        public bool FreeMedicineGiven;

        /// <summary>
        /// Bé mất lúc chưa báo được máy chủ: rank trên máy chủ còn phải xóa (OnlineService báo ở lần nối tới, xong thì về false).
        /// </summary>
        public bool RankResetPending;
    }

    // ---- Sự kiện (View lắng nghe qua EventBus) ----

    /// <summary>Có thú mới (nở lần đầu, hoặc nở từ trứng).</summary>
    public readonly struct PetCreated
    {
        public readonly PetData Pet;
        public PetCreated(PetData pet) { Pet = pet; }
    }

    /// <summary>Đã nạp thú từ file lưu (đã tính bù thời gian vắng mặt).</summary>
    public readonly struct PetLoaded
    {
        public readonly PetData Pet;
        public readonly double HoursAway;
        public PetLoaded(PetData pet, double hoursAway) { Pet = pet; HoursAway = hoursAway; }
    }

    /// <summary>Nhu cầu hoặc trạng thái ngủ thay đổi.</summary>
    public readonly struct PetNeedsChanged
    {
        public readonly PetData Pet;
        public PetNeedsChanged(PetData pet) { Pet = pet; }
    }

    /// <summary>
    /// Quản lý vòng đời thú: nở / nạp / lưu, nhu cầu chạy theo giờ thực, sức khỏe (bỏ bê -> bệnh -> chết),
    /// bia mộ + trứng thừa hưởng 1 trait, nở trứng. Logic C# thuần: không dùng UnityEngine, phụ thuộc nhận qua constructor.
    /// </summary>
    public sealed class PetService
    {
        public const string SaveKey = "game";

        private readonly ITimeProvider _time;
        private readonly IRandom _rng;
        private readonly ISaveService _save;
        private readonly EventBus _bus;
        private readonly GameConfig _cfg;
        private readonly ILog _log;
        private GameSave _game;
        private bool _eggAnnounced;
        private readonly List<IPetStepper> _steppers = new List<IPetStepper>();

        public PetService(ITimeProvider time, IRandom rng, ISaveService save, EventBus bus, GameConfig cfg, ILog log = null)
        {
            _time = time ?? throw new ArgumentNullException(nameof(time));
            _rng = rng ?? throw new ArgumentNullException(nameof(rng));
            _save = save ?? throw new ArgumentNullException(nameof(save));
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
            _cfg = cfg ?? throw new ArgumentNullException(nameof(cfg));
            _log = log ?? NullLog.Instance;
        }

        /// <summary>Gắn thêm 1 bước tính theo thời gian (vd tiến hóa) — chạy sau nhu cầu + sức khỏe ở mỗi bước.</summary>
        public void AddStepper(IPetStepper stepper)
        {
            if (stepper != null && !_steppers.Contains(stepper)) _steppers.Add(stepper);
        }

        /// <summary>Lần mở game này, thú đã vắng người chơi bao nhiêu giờ (0 nếu thú mới / không có thú).</summary>
        public double LastAwayHours { get; private set; }

        /// <summary>Thú đang sống (null nếu thú đã mất và trứng chưa nở).</summary>
        public PetData Current => _game?.Pet;
        public bool HasPet => Current != null;

        public GameConfig Config => _cfg;

        /// <summary>Trứng chờ nở (null nếu không có).</summary>
        public EggData Egg => _game?.Egg;

        /// <summary>Có trứng và đã tới lúc nở.</summary>
        public bool IsEggReady => Egg != null && _time.UtcNow >= Egg.ReadyAtUtc;

        /// <summary>Các bia mộ, cũ trước mới sau.</summary>
        public IReadOnlyList<MemorialEntry> Memorials =>
            _game?.Memorials != null ? (IReadOnlyList<MemorialEntry>)_game.Memorials : Array.Empty<MemorialEntry>();

        /// <summary>
        /// Ví Coin trong file lưu (EconomyService đọc / ghi qua đây, mỗi lần đổi thì gọi <see cref="Save"/>).
        /// Chưa có ví (người mới, hoặc file từ trước Phase 5.1) thì tạo ví với số Coin khởi đầu.
        /// null nếu chưa nạp file lưu (chưa gọi LoadOrCreate).
        /// </summary>
        public WalletData Wallet
        {
            get
            {
                if (_game == null) return null;
                return _game.Wallet ?? (_game.Wallet = new WalletData { Coins = _cfg.Economy.StartCoins });
            }
        }

        /// <summary>
        /// Túi đồ (bản 16). Người mới / file cũ chưa có túi: tạo túi kèm gói quà chào mừng (vài bữa ăn) để không đói ngay lúc đầu.
        /// null khi chưa nạp game.
        /// </summary>
        public BagData Bag
        {
            get
            {
                if (_game == null) return null;
                if (_game.Bag != null) return _game.Bag;
                var b = new BagData();
                int[] w = _cfg.Economy.WelcomeBag;
                if (w != null)
                    for (int i = 0; i + 1 < w.Length; i += 2)
                    {
                        int k = w[i];
                        while (b.Counts.Count <= k) b.Counts.Add(0);
                        b.Counts[k] += w[i + 1];
                    }
                return _game.Bag = b;
            }
        }

        /// <summary>Sổ giao dịch tiền thật đã giao hàng. null khi chưa nạp game.</summary>
        public PurchaseLedger Purchases => _game == null ? null : _game.Purchases ?? (_game.Purchases = new PurchaseLedger());

        /// <summary>Ví Ngọc Mắt Mèo (đọc / ghi qua IGemWallet). null khi chưa nạp game.</summary>
        public GemData Gems => _game == null ? null : _game.Gems ?? (_game.Gems = new GemData());

        /// <summary>Sổ thu chi (EconomyService, ShopService, GemWallet ghi; máy chủ đọc). null khi chưa nạp game.</summary>
        public TradeBook Book
        {
            get
            {
                if (_game == null) return null;
                if (_game.Book == null) _game.Book = new TradeBook { SinceUtc = _time.UtcNow, Old = true };   // file lưu có từ trước khi có sổ
                _game.Book.Fix();
                return _game.Book;
            }
        }

        /// <summary>Thành tài khoản mới trên máy chủ (tài khoản cũ đã chuyển máy hoặc không còn): máy chủ chưa biết gì về máy này, nhận số đang có làm mốc.</summary>
        public void RestartBook()
        {
            if (_game == null) return;
            _game.Book = new TradeBook { SinceUtc = _time.UtcNow, Old = true };
            _game.Gone = null;
            Save();
        }

        /// <summary>Máy chủ đã xem mốc của các bé này rồi: khỏi giữ.</summary>
        public void ForgetGone(ICollection<string> ids)
        {
            if (_game?.Gone == null || ids == null) return;
            _game.Gone.RemoveAll(x => x == null || ids.Contains(x.Id));
            if (_game.Gone.Count == 0) _game.Gone = null;
        }

        /// <summary>Rank của người chơi (RankService đọc / ghi qua đây). null nếu chưa nạp file lưu.</summary>
        public RankData Rank
        {
            get
            {
                if (_game == null) return null;
                return _game.Rank ?? (_game.Rank = new RankData { Elo = _cfg.Rank.StartElo, SeasonPeakElo = _cfg.Rank.StartElo });
            }
        }

        /// <summary>
        /// Tác dụng chăm sóc: đồ trang trí trong vườn + phụ kiện đang đeo (Phase 8.4) + bé an tâm nhờ tình thân (Phase 12.1).
        /// </summary>
        public CarePerks Perks => CarePerks.From(_game?.Cosmetics, _cfg.Perks, BondRules.Level(Current?.Bond, _cfg.Bond), _cfg.Bond);

        /// <summary>Tình thân của bé đang sống (BondService / TrickService / đi dạo đọc ghi qua đây). null nếu không có thú.</summary>
        public BondData Bond
        {
            get
            {
                PetData p = Current;
                if (p == null) return null;
                BondData b = p.Bond ?? (p.Bond = BondRules.NewBond(p.BornAtUtc));
                FixBond(b);
                return b;
            }
        }

        /// <summary>Bộ não riêng của bé đang sống (Phase 14: BrainService / trận đấu đọc ghi qua đây). null nếu không có thú.</summary>
        public BrainData Brain
        {
            get
            {
                PetData p = Current;
                if (p == null) return null;
                BrainData b = p.Brain ?? (p.Brain = BrainRules.NewBrain(p.Hidden, SpeciesOf(p)));
                BrainRules.Fix(b);
                b.Pliant = BrainRules.PliantOf((int)(p.Growth?.Stage ?? EvolutionStage.Baby));   // G109: bé nhỏ dễ đổi tính hơn
                return b;
            }
        }

        /// <summary>Sổ "Dạo cùng bé". null nếu chưa nạp file lưu.</summary>
        public WalkData Walk
        {
            get
            {
                if (_game == null) return null;
                WalkData w = _game.Walk ?? (_game.Walk = new WalkData());
                if (w.Moments == null) w.Moments = new List<int>();   // file sửa tay / lỗi: không để null
                if (w.LastMoments == null) w.LastMoments = new List<int>();
                if (w.Critters == null) w.Critters = new List<int>();
                if (w.Keepsakes == null) w.Keepsakes = new List<int>();
                if (w.Postcards == null) w.Postcards = new List<WalkPostcard>();
                if (w.SpotLikes == null) w.SpotLikes = new List<float>();
                if (w.ForkPicks == null) w.ForkPicks = new List<int>();
                if (w.Hours == null) w.Hours = new List<int>();
                if (float.IsNaN(w.Courage) || w.Courage < 0f) w.Courage = 0f;
                return w;
            }
        }

        /// <summary>Phụ kiện + đồ trang trí đã mua (CosmeticsService đọc / ghi qua đây). null nếu chưa nạp file lưu.</summary>
        public CosmeticsData Cosmetics
        {
            get
            {
                if (_game == null) return null;
                CosmeticsData c = _game.Cosmetics ?? (_game.Cosmetics = new CosmeticsData());
                if (c.Accessories == null) c.Accessories = new List<AccessoryKind>();   // file sửa tay / lỗi: không để null
                if (c.Decor == null) c.Decor = new List<DecorKind>();
                if (c.Toys == null) c.Toys = new List<ToyKind>();   // file trước Phase 8.3
                return c;
            }
        }

        /// <summary>Tiến độ Thám hiểm (AdventureService đọc / ghi qua đây). null nếu chưa nạp file lưu.</summary>
        public AdventureData Adventure
        {
            get
            {
                if (_game == null) return null;
                AdventureData a = _game.Adventure ?? (_game.Adventure = new AdventureData());
                if (a.Stars == null) a.Stars = new List<int>();   // file sửa tay / lỗi: không để null
                if (a.Kills == null) a.Kills = new List<int>();   // file trước Phase 10.3
                if (a.BookLevel == null) a.BookLevel = new List<int>();
                return a;
            }
        }

        /// <summary>Tiến độ Leo tháp (TowerService đọc / ghi qua đây). null nếu chưa nạp file lưu.</summary>
        public TowerData Tower
        {
            get
            {
                if (_game == null) return null;
                TowerData t = _game.Tower ?? (_game.Tower = new TowerData());
                if (t.Stars == null) t.Stars = new List<int>();   // file sửa tay / lỗi: không để null
                if (t.Trials == null) t.Trials = new List<int>();
                if (t.Chests == null) t.Chests = new List<int>();
                return t;
            }
        }

        /// <summary>Lịch ngày game (GameCalendar đọc / ghi). null khi chưa nạp game.</summary>
        public CalendarData Calendar => _game == null ? null : _game.Calendar ?? (_game.Calendar = new CalendarData());

        /// <summary>Battle pass (PassService đọc / ghi). null khi chưa nạp game.</summary>
        public PassData Pass => _game == null ? null : _game.Pass ?? (_game.Pass = new PassData());

        /// <summary>Hòm thư (NoticeService đọc / ghi). null khi chưa nạp game.</summary>
        public NoticeData Notices => _game == null ? null : _game.Notices ?? (_game.Notices = new NoticeData());

        /// <summary>Điểm danh / điểm đào (DailyService đọc / ghi qua đây). null nếu chưa nạp file lưu.</summary>
        public DailyData Daily
        {
            get
            {
                if (_game == null) return null;
                DailyData d = _game.Daily ?? (_game.Daily = new DailyData());
                if (d.Dug == null) d.Dug = new List<int>();   // file sửa tay / lỗi: không để null
                return d;
            }
        }

        /// <summary>Số quả bổ bé đã ăn mà còn tính vào chỉ số (0..StatsConfig.TonicMax).</summary>
        public int Tonic => Current?.Growth != null ? Math.Max(0, Math.Min(_cfg.Stats.TonicMax, Current.Growth.Tonic)) : 0;

        /// <summary>Bé ăn 1 quả bổ (bí ngô, cây 7 ngày): Máu + Công tăng hẳn 1 bậc. false = đã đủ trần, không tăng nữa.</summary>
        public bool AddTonic()
        {
            if (Current?.Growth == null || Tonic >= _cfg.Stats.TonicMax) return false;
            Current.Growth.Tonic = Tonic + 1;
            return true;
        }

        /// <summary>Vườn rau (FarmService đọc / ghi qua đây). null nếu chưa nạp file lưu.</summary>
        public FarmData Farm
        {
            get
            {
                if (_game == null) return null;
                FarmData f = _game.Farm ?? (_game.Farm = new FarmData());
                if (f.Plots == null) f.Plots = new List<PlotState>();   // file sửa tay / lỗi: không để null
                if (f.Seeds == null) f.Seeds = new List<int>();
                if (f.Basket == null) f.Basket = new List<int>();
                if (f.Dishes == null) f.Dishes = new List<int>();   // file trước Phase 13.4
                if (f.Cooked == null) f.Cooked = new List<int>();
                if (f.Orders == null) f.Orders = new List<FarmOrder>();   // file trước 28/12
                for (int i = 0; i < f.Plots.Count; i++)
                    if (f.Plots[i] == null) f.Plots[i] = new PlotState();
                return f;
            }
        }

        /// <summary>Lưới đỡ người mới (Phase 23): thuốc đầu tiên miễn phí (1 lần / người chơi) — còn không.</summary>
        public bool FreeMedicineAvailable => _game != null && !_game.FreeMedicineGiven;

        /// <summary>Đã dùng thuốc tặng (ShopService gọi khi phát thuốc miễn phí).</summary>
        public void UseFreeMedicine()
        {
            if (_game == null || _game.FreeMedicineGiven) return;
            _game.FreeMedicineGiven = true;
            Save();
        }

        /// <summary>Mã DNA để khoe (PF-XXXX-XXXX-XXXX).</summary>
        public string DnaCode => HasPet ? DnaCodec.Encode(Current.Dna) : null;

        /// <summary>"Chăm đủ": cả 4 nhu cầu đạt ngưỡng cùng lúc (GDD G2).</summary>
        public bool IsFullyCared => HasPet && Current.Needs.AllAtLeast(_cfg.Needs.FullCareThreshold);

        // ------------------------------------------------------------------ chọn 1 trong 4 mẫu mèo (26/12)

        /// <summary>4 mẫu đang chờ chọn (null = không có).</summary>
        public LitterData Litter => _game?.Litter;

        /// <summary>
        /// Người chơi mới chưa chọn mẫu mèo: bé tạm chỉ giữ chỗ, giờ của bé đứng yên (không đói, không ốm, không lớn) tới lúc chọn xong.
        /// </summary>
        public bool IsChoosing => _game != null && _game.Litter != null && HasPet;

        /// <summary>Trứng tới lúc nở mà chưa chọn mẫu (chạm trứng thì mở màn chọn trước khi nở).</summary>
        public bool EggNeedsChoice => !HasPet && IsEggReady && !Egg.Chosen;

        /// <summary>Lứa đang chờ; trứng chưa có lứa thì bốc luôn (cả 4 mang nét thừa hưởng của trứng) và lưu lại. null = không có gì phải chọn.</summary>
        public LitterData OpenLitter()
        {
            if (_game == null) return null;
            if (_game.Litter == null && EggNeedsChoice)
            {
                _game.Litter = new LitterData { Options = CatLitter.Roll(_rng, Egg.Dna.Gen, Egg.Dna, Egg.Trait) };
                Save();
            }
            return _game.Litter;
        }

        /// <summary>Chọn mẫu thứ `index`: đầu game thì bé tạm được thay bằng bé này (vừa chào đời), trứng thì mang DNA này. Trả DNA đã chọn, null nếu không có.</summary>
        public PetDna ChooseFromLitter(int index)
        {
            LitterData l = Litter;
            if (l?.Options == null || index < 0 || index >= l.Options.Count || (!HasPet && Egg == null)) return null;
            PetDna dna = l.Options[index].Clone();
            _game.Litter = null;
            if (!HasPet)
            {
                Egg.Dna = dna;
                Egg.Chosen = true;
                Save();
                _log.Info("[PawAI] Đã chọn mẫu cho trứng: " + DnaCodec.Encode(dna));
                return dna;
            }
            PetData pet = NewPet(Current.Name, dna, DnaGenerator.RandomHidden(_rng));
            _game.Pet = pet;
            Save();
            _log.Info("[PawAI] Đã chọn mẫu mèo đầu tiên: DNA " + DnaCodec.Encode(dna));
            _bus.Publish(new PetCreated(pet));
            return dna;
        }

        /// <summary>Bày 4 mẫu ra chọn lại cho bé đang có (người mới lúc vào game; bảng DEV để xem thử màn chọn).</summary>
        public void OfferLitter()
        {
            RequirePet();
            _game.Litter = new LitterData { Options = CatLitter.Roll(_rng) };
            Save();
        }

        /// <summary>
        /// Nạp file lưu; chưa có thì cho nở thú mới. Tự tính bù thời gian đã trôi qua khi tắt app.
        /// offerChoice = người chơi mới được chọn 1 trong 4 mẫu mèo trước (<see cref="IsChoosing"/>); false = bốc thẳng 1 bé (test, công cụ).
        /// </summary>
        public void LoadOrCreate(string defaultName, bool offerChoice = false)
        {
            if (_save.TryLoad(SaveKey, out GameSave loaded) && loaded != null)
            {
                _game = loaded;
                Upgrade(_game, _time.UtcNow, _cfg);
                if (!HasPet && Egg == null)   // file không có thú lẫn trứng: nở thú mới, vẫn giữ bia mộ cũ
                {
                    CreateNewPet(defaultName);
                    if (offerChoice) OfferLitter();
                    return;
                }
                if (!HasPet)
                {
                    _log.Info("[PawAI] Nạp file: thú đã mất, có trứng chờ nở");
                    Tick();
                    return;
                }
                PetData pet = Current;
                if (pet.IsSleeping && pet.SleepPlace == SleepPlace.None) pet.SleepPlace = SleepPlace.Hut;   // file trước 25/12: ngủ = trong chòi
                double hoursAway = IsChoosing ? 0.0 : Math.Max(0.0, (_time.UtcNow - pet.LastSimulatedUtc).TotalHours);
                LastAwayHours = hoursAway;
                TickAway();
                _log.Info("[PawAI] Nạp thú '" + pet.Name + "', vắng " + hoursAway.ToString("0.0") + " giờ");
                if (HasPet) _bus.Publish(new PetLoaded(Current, hoursAway));
                return;
            }
            CreateNewPet(defaultName);
            if (offerChoice) OfferLitter();
        }

        /// <summary>Cho nở 1 con thú mới với DNA ngẫu nhiên (lần đầu chơi / công cụ test). Bia mộ cũ vẫn giữ.</summary>
        public PetData CreateNewPet(string name)
        {
            PetData pet = NewPet(name, DnaGenerator.Random(_rng, 1, Features.AllSpecies ? (Species?)null : Species.Cat), DnaGenerator.RandomHidden(_rng));
            if (_game == null) _game = new GameSave { Book = new TradeBook { SinceUtc = _time.UtcNow } };   // người mới: sổ ghi từ đồng Coin đầu tiên
            _game.Pet = pet;
            _game.Egg = null;
            _game.Litter = null;
            Save();
            _log.Info("[PawAI] Thú mới '" + pet.Name + "' DNA " + DnaCodec.Encode(pet.Dna));
            _bus.Publish(new PetCreated(pet));
            return pet;
        }

        /// <summary>Chạm trứng đã tới lúc: nở ra thú mới mang DNA của trứng. Chưa tới lúc thì trả null.</summary>
        public PetData HatchEgg(string name)
        {
            EggData egg = Egg;
            if (egg == null || HasPet || !IsEggReady) return null;
            PetData pet = NewPet(name, egg.Dna, egg.Hidden ?? DnaGenerator.RandomHidden(_rng));
            _game.Pet = pet;
            _game.Egg = null;
            _game.Litter = null;
            Save();
            _log.Info("[PawAI] Trứng nở: '" + pet.Name + "' DNA " + DnaCodec.Encode(pet.Dna) +
                      " · thừa hưởng " + egg.Trait + " từ '" + egg.ParentName + "'");
            _bus.Publish(new PetCreated(pet));
            return pet;
        }

        /// <summary>
        /// Áp dụng thời gian trôi qua tới hiện tại: nhu cầu + sức khỏe, theo từng bước nhỏ (tắt app lâu vẫn tính đúng
        /// lúc thú bắt đầu bị bỏ bê). Gọi đều đặn (mỗi giây) và khi app quay lại. Đồng hồ chỉnh lùi thì bỏ qua.
        /// </summary>
        public void Tick()
        {
            if (_game == null) return;
            DateTime now = _time.UtcNow;
            PetData pet = Current;
            if (IsChoosing)   // chưa chọn mẫu mèo: giờ của bé chưa chạy
            {
                pet.LastSimulatedUtc = now;
                return;
            }
            if (pet != null)
            {
                double hours = (now - pet.LastSimulatedUtc).TotalHours;
                if (hours > 0) Simulate(pet, hours, now);
            }
            if (Egg != null && !_eggAnnounced && now >= Egg.ReadyAtUtc)
            {
                _eggAnnounced = true;
                _bus.Publish(new EggReady(Egg));
            }
        }

        /// <summary>
        /// Quay lại app (mở lại / hết ẩn): tính bù khoảng vắng theo nếp riêng của bé lúc không có bạn, phần lớn là ngủ: năng lượng hồi,
        /// các nhu cầu khác hao chậm (<see cref="NeedsConfig.AwayDecayFactor"/>), đồng hồ bỏ bê chậm (<see cref="HealthConfig.AwayNeglectFactor"/>).
        /// Có <see cref="AwayLife"/> (GDD G107) thì bé sống thật trong khoảng đó: làm nốt việc đã nhờ, chơi, ngủ, dậy; ngủ / thức lúc quay lại là của nếp đó.
        /// </summary>
        public void TickAway()
        {
            bool lives = AwayLife != null;
            _away = true;
            if (lives) _together++;   // việc bé làm lúc vắng chỉ lưu 1 lần khi tính xong: tắt app giữa chừng thì lần sau tính lại từ đầu, không tính đôi
            try { Tick(); }
            finally
            {
                _away = false;
                if (lives) _together--;
            }
            if (lives) Save();
        }

        private bool _away;

        /// <summary>Nếp sống của bé lúc bạn không mở game (App nối). null = coi như ngủ suốt, trạng thái ngủ / thức giữ nguyên.</summary>
        public IAwayLife AwayLife { get; set; }

        private void Simulate(PetData pet, double hours, DateTime now)
        {
            bool away = _away;
            float awayDecay = away ? Math.Max(0f, _cfg.Needs.AwayDecayFactor) : 1f;
            double neglect = away ? Math.Max(0.0, _cfg.Health.AwayNeglectFactor) : 1.0;
            double step = Math.Max(0.001, _cfg.Health.SimulationStepHours);
            double left = hours;
            CarePerks perks = Perks;   // đồ trang trí + phụ kiện: hao chậm hơn (Phase 8.4)
            IAwaySession life = away ? AwayLife?.Leave(pet, now.AddHours(-hours), false) : null;
            while (left > 1e-9)
            {
                double dt = Math.Min(step, left);
                bool asleep = pet.IsSleeping || (away && life == null && _cfg.Needs.AwaySleeps);
                if (life != null)
                {
                    DateTime at = now.AddHours(-left);
                    pet.IsSleeping = asleep = life.Asleep(pet, at, out DateTime until);
                    dt = Math.Min(dt, Math.Max(1.0 / 3600.0, (until - at).TotalHours));   // không bước qua lúc bé đổi việc
                }
                left -= dt;
                DateTime end = left > 1e-9 ? now.AddHours(-left) : now;
                float decay = NeedsSimulator.DecayFactor((end - pet.BornAtUtc).TotalHours - dt * 0.5, _cfg.Needs) * awayDecay;   // bé mới nở / bạn vắng: hao chậm
                NeedsSimulator.Advance(pet.Needs, dt, asleep, _cfg.Needs, perks, decay);
                HealthStage before = pet.Health.Stage;
                HealthChange change = HealthRules.Step(pet.Health, pet.Needs, dt, end, _cfg, neglect);
                if (change == HealthChange.Died)
                {
                    pet.LastSimulatedUtc = end;
                    life?.Back(pet, end);
                    Die(pet);
                    return;
                }
                if (change != HealthChange.None) PublishHealth(pet, before, change);
                foreach (IPetStepper s in _steppers) s.Step(pet, dt, end);
            }
            pet.LastSimulatedUtc = now;
            life?.Back(pet, now);
            _bus.Publish(new PetNeedsChanged(pet));
        }

        /// <summary>Chết vĩnh viễn: thêm bia mộ, đẻ trứng thừa hưởng 1 trait (nở sau 24h), thú biến mất khỏi file lưu.</summary>
        private void Die(PetData pet)
        {
            DateTime died = pet.Health.DiedAtUtc ?? _time.UtcNow;
            pet.Health.Stage = HealthStage.Dead;
            pet.Health.DiedAtUtc = died;
            var memorial = new MemorialEntry
            {
                PetId = pet.Id,
                Name = pet.Name,
                Dna = pet.Dna.Clone(),
                DnaCode = DnaCodec.Encode(pet.Dna),
                BornAtUtc = pet.BornAtUtc,
                DiedAtUtc = died,
                Stage = pet.Growth?.Stage ?? EvolutionStage.Baby,
                Form = pet.Growth?.Form ?? AdultForm.None,
                BestRank = pet.BestTier == RankTier.None ? null : pet.BestTier.ToString(),
                BondLevel = BondRules.Level(pet.Bond, _cfg.Bond),
                Tricks = BondRules.TrickCount(pet.Bond),
                Memories = pet.Bond?.Memories ?? new List<MemoryEntry>(),   // sổ kỷ niệm theo bé lên bia mộ
            };
            _game.Memorials.Add(memorial);
            _game.Egg = EggFactory.Lay(pet, died, _cfg.Health.EggAfterDeathHours, _rng);
            // lưới đỡ (Phase 23): bé mất lúc bạn vắng (đang tính bù thời gian) thì trứng nở được ngay khi bạn quay lại
            if (_cfg.Health.EggReadyOnReturn && (_time.UtcNow - died).TotalMinutes > 1.0 && _game.Egg.ReadyAtUtc > _time.UtcNow)
                _game.Egg.ReadyAtUtc = _time.UtcNow;
            if (_game.Gone == null) _game.Gone = new List<PetMarks>();
            _game.Gone.Add(PetMarks.Of(_game, pet));   // máy chủ cần để công nhận Coin bé này đã kiếm
            while (_game.Gone.Count > 20) _game.Gone.RemoveAt(0);
            _game.Pet = null;
            _eggAnnounced = false;
            ResetProgressOnDeath();
            Save();
            _log.Info("[PawAI] '" + pet.Name + "' đã mất sau " + memorial.AgeDaysAtDeath().ToString("0.0") +
                      " ngày. Trứng mới nở sau " + _cfg.Health.EggAfterDeathHours.ToString("0") + " giờ.");
            _bus.Publish(new PetDied(pet, memorial, _game.Egg));
        }

        /// <summary>
        /// Bé mất thì cả game về lại từ đầu cho bé mới (Dat, 13/12): bản đồ săn quái + sổ tay quái, rank, chuỗi quà ngày, vườn rau
        /// (luống, số lần thu hoạch, sổ công thức), đi dạo. Bộ não, tình thân, kỷ niệm theo từng bé nên bé mới tự có bộ mới.
        /// Chỉ giữ: Coin, đồ đã mua (phụ kiện, trang trí, đồ chơi), thức ăn (quả trong giỏ, hộp món đã nấu), hạt giống, bia mộ + trứng thừa hưởng 1 nét.
        /// Hôm nay quà ngày / nhiệm vụ đã nhận vẫn tính là đã nhận (không nhận lại Coin trong ngày), mai chuỗi bắt đầu từ ngày 1.
        /// </summary>
        private void ResetProgressOnDeath()
        {
            AdventureData a = _game.Adventure;
            if (a != null)
            {
                a.Stars?.Clear();
                a.Kills?.Clear();
                a.BookLevel?.Clear();
                a.Loadout = 0;     // bé mới học lại từ chữ V (G96)
                a.KeptSkills = 0;
                a.Wins = 0;
                a.Losses = 0;
            }
            TowerData tw = _game.Tower;
            if (tw != null)   // tháp: bé mới leo lại từ tầng 1 (rương nhận lại được như sao Thám hiểm)
            {
                tw.Stars?.Clear();
                tw.Trials?.Clear();
                tw.Chests?.Clear();
                tw.Title = -1;
                tw.Wins = 0;
                tw.Losses = 0;
            }
            _game.Rank?.ResetForNewPet(_cfg.Rank.StartElo);
            _game.RankResetPending = true;   // rank trên máy chủ (nếu có tài khoản) xóa ở lần nối tới
            if (_game.Daily != null) _game.Daily.Streak = 0;
            FarmData f = _game.Farm;
            if (f != null)
            {
                f.Plots?.Clear();   // FarmService tạo lại luống trống khi cần
                f.Orders?.Clear();
                f.Harvests = 0;
                f.Cooked?.Clear();   // sổ công thức về 0; hộp món đã nấu (Dishes) là thức ăn nên giữ
            }
            if (_game.Walk != null) _game.Walk = new WalkData();
        }

        /// <summary>Rank trên máy chủ còn phải xóa vì bé đã mất (OnlineService đọc / xóa cờ).</summary>
        public bool RankResetPending
        {
            get => _game != null && _game.RankResetPending;
            set
            {
                if (_game == null || _game.RankResetPending == value) return;
                _game.RankResetPending = value;
                Save();
            }
        }

        /// <summary>Hành động chăm sóc (cho ăn, tắm, vuốt ve...): tăng 1 nhu cầu, tối đa 100.</summary>
        public void Care(NeedType need, float amount)
        {
            RequirePet();
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount), "Chăm sóc chỉ làm tăng nhu cầu");
            Tick();
            if (!HasPet) return;   // vừa mất trong lúc tính bù
            PetData pet = Current;
            pet.Needs.Add(need, amount);
            HealthStage before = pet.Health.Stage;
            HealthChange change = HealthRules.AfterCare(pet.Health, pet.Needs, _time.UtcNow, _cfg);
            if (change != HealthChange.None) PublishHealth(pet, before, change);
            _bus.Publish(new PetNeedsChanged(pet));
            SaveAfterCare();
        }

        private DateTime _lastCareSaveUtc = DateTime.MinValue;

        /// <summary>
        /// Lưu sau lần chăm (tối đa 1 lần / 30 giây): app bị tắt đột ngột không kịp OnPause thì vẫn giữ được việc vừa chăm, lần mở
        /// sau không tính bù khoảng đó thành bỏ bê.
        /// </summary>
        private void SaveAfterCare()
        {
            DateTime now = _time.UtcNow;
            if ((now - _lastCareSaveUtc).TotalSeconds < 30.0 && now >= _lastCareSaveUtc) return;
            _lastCareSaveUtc = now;
            Save();
        }

        /// <summary>Tiêu hao nhu cầu (vd tập luyện tốn năng lượng + no bụng). amount >= 0.</summary>
        public void Spend(NeedType need, float amount)
        {
            RequirePet();
            if (amount < 0) throw new ArgumentOutOfRangeException(nameof(amount), "Tiêu hao phải >= 0");
            Tick();
            if (!HasPet) return;
            Current.Needs.Add(need, -amount);
            _bus.Publish(new PetNeedsChanged(Current));
        }

        /// <summary>Đặt lại tên cho bé (hướng dẫn người mới, Phase 18). Tên rỗng / trùng tên cũ thì thôi. Trả true nếu đã đổi.</summary>
        public bool Rename(string name)
        {
            if (!HasPet || string.IsNullOrWhiteSpace(name)) return false;
            string clean = PetNames.Normalize(name);
            if (string.IsNullOrEmpty(clean) || clean == Current.Name) return false;
            Current.Name = clean;
            Save();
            _log.Info("[PawAI] Đổi tên bé: " + clean);
            _bus.Publish(new PetNeedsChanged(Current));   // các nơi hiện tên bé vẽ lại
            return true;
        }

        /// <summary>
        /// Cho thú ngủ / thức. Khi ngủ, năng lượng hồi thay vì giảm. Lưu file ngay: app bị tắt đột ngột (không kịp báo ẩn app)
        /// thì lần mở sau bé vẫn đang ngủ như lúc bạn rời đi.
        /// </summary>
        public void SetSleeping(bool sleeping, SleepPlace place = SleepPlace.None, float x = 0f, float z = 0f)
        {
            RequirePet();
            Tick();
            if (!HasPet || Current.IsSleeping == sleeping) return;
            Current.IsSleeping = sleeping;
            Current.SleepPlace = sleeping ? place : SleepPlace.None;
            Current.SleepX = x;
            Current.SleepZ = z;
            Save();
            _bus.Publish(new PetNeedsChanged(Current));
        }

        /// <summary>Báo 1 thay đổi sức khỏe (dùng chung cho HealthService, vd khi bắt đầu hồi phục).</summary>
        public void PublishHealth(PetData pet, HealthStage before, HealthChange change)
        {
            _log.Info("[PawAI] Sức khỏe '" + pet.Name + "': " + before + " -> " + pet.Health.Stage + " (" + change + ")");
            _bus.Publish(new PetHealthChanged(pet, before, pet.Health.Stage, change));
        }

        // ------------------------------------------------------------------
        // CHỈ dùng cho công cụ test (Debug overlay) — vẫn đi qua đúng luật
        // ------------------------------------------------------------------

        /// <summary>Đặt thẳng 1 nhu cầu về giá trị bất kỳ 0..100.</summary>
        public void SetNeedForDebug(NeedType need, float value)
        {
            RequirePet();
            Tick();
            if (!HasPet) return;
            PetData pet = Current;
            pet.Needs.Set(need, value);
            HealthStage before = pet.Health.Stage;
            HealthChange change = HealthRules.CheckFullCare(pet.Health, pet.Needs, _cfg);
            if (change != HealthChange.None) PublishHealth(pet, before, change);
            _bus.Publish(new PetNeedsChanged(pet));
        }

        /// <summary>Đặt số giờ bị bỏ bê (để thử nhanh Mệt / Ốm / Nguy kịch / Chết). Bỏ dở hồi phục nếu có.</summary>
        public void SetNeglectForDebug(double hours)
        {
            RequirePet();
            Tick();
            if (!HasPet) return;
            PetData pet = Current;
            HealthConfig c = _cfg.Health;
            HealthStage before = pet.Health.Stage;
            pet.Health.NeglectHours = Math.Max(0.0, hours);
            pet.Health.Recovery = null;
            pet.Health.Marks = new CarefulCareMarks();
            if (hours >= c.DeathAfterHours)
            {
                pet.Health.DiedAtUtc = _time.UtcNow;
                Die(pet);
                return;
            }
            pet.Health.Stage = hours >= c.CriticalAfterHours ? HealthStage.Critical
                             : hours >= c.SickAfterHours ? HealthStage.Sick
                             : hours >= c.TiredAfterHours ? HealthStage.Tired
                             : HealthStage.Healthy;
            if (pet.Health.Stage != before) PublishHealth(pet, before, HealthChange.None);
        }

        /// <summary>
        /// Cho thú già thêm `days` ngày (thử tiến hóa nhanh): lùi ngày sinh + cộng `days` × 24 giờ lớn. Giai đoạn mới được xét ở
        /// lần tính tiếp theo (hoặc dùng EvolutionService.AddGrowthHoursForDebug để xét ngay).
        /// </summary>
        public void AgeForDebug(double days)
        {
            RequirePet();
            Tick();
            if (!HasPet || days <= 0) return;
            Current.BornAtUtc = Current.BornAtUtc.AddDays(-days);
            if (Current.Growth != null) Current.Growth.GrowthHours += days * 24.0;
            List<MemoryEntry> mem = Current.Bond?.Memories;   // dòng "chào đời" trong sổ kỷ niệm lùi theo ngày sinh
            if (mem != null && mem.Count > 0 && mem[0].Kind == MemoryKind.Hatched) mem[0].AtUtc = Current.BornAtUtc;
        }

        /// <summary>Cho trứng tới lúc nở ngay.</summary>
        public void MakeEggReadyForDebug()
        {
            if (Egg == null) return;
            Egg.ReadyAtUtc = _time.UtcNow;
            Tick();
        }

        private int _together;

        /// <summary>
        /// Làm nhiều việc trong 1 lần lưu (nhận quà battle pass: đánh dấu đã nhận + cộng Coin + bỏ đồ vào túi): tắt app giữa chừng không mất quà, không nhận đôi.
        /// </summary>
        public void SaveTogether(Action work)
        {
            _together++;
            try { work(); }
            finally { _together--; }
            Save();
        }

        public void Save()
        {
            if (_game == null || _together > 0) return;
            TrimBrain();
            _save.Save(SaveKey, _game);
        }

        private static readonly NewtonsoftSerializer BrainSizer = new NewtonsoftSerializer();
        private DateTime _brainTrimmedUtc;

        /// <summary>Giữ bộ não dưới 64 KB (Phase 27): đo 10 phút / lần, quá trần thì cắt thứ ít quan trọng nhất.</summary>
        private void TrimBrain()
        {
            BrainData b = _game.Pet?.Brain;
            DateTime now = _time.UtcNow;
            if (b == null || (now - _brainTrimmedUtc).TotalMinutes < 10 && _brainTrimmedUtc <= now) return;
            _brainTrimmedUtc = now;
            BrainRules.Trim(b, x => System.Text.Encoding.UTF8.GetByteCount(BrainSizer.Serialize(x)));
        }

        /// <summary>Loài của bé theo DNA (mã lạ thì coi là Mèo).</summary>
        public static Species SpeciesOf(PetData p)
        {
            int s = p?.Dna?.Species ?? 0;
            return Enum.IsDefined(typeof(Species), s) ? (Species)s : Species.Cat;
        }

        private PetData NewPet(string name, PetDna dna, HiddenGenes hidden)
        {
            DateTime now = _time.UtcNow;
            return new PetData
            {
                Id = Guid.NewGuid().ToString("N"),
                Name = PetNames.Normalize(name),
                Dna = dna,
                Hidden = hidden,
                BornAtUtc = now,
                LastSimulatedUtc = now,
                Needs = PetNeeds.Filled(_cfg.Needs.StartValue),
                Health = new PetHealth(),
                Growth = new PetGrowth(),
                Bond = BondRules.NewBond(now),
                Brain = BrainRules.NewBrain(hidden, (Species)dna.Species),   // bộ não sơ sinh của loài (Phase 14, 27)
            };
        }

        /// <summary>
        /// Đọc file lưu bản cũ: bổ sung phần còn thiếu (bản 1 chưa có sức khỏe / trứng / bia mộ; bản 2 chưa có ví, bản 3 chưa có
        /// đồ trang trí — tạo khi cần; bản 8 trở về trước chưa có tình thân: tặng sẵn điểm theo số ngày đã nuôi).
        /// </summary>
        private static void Upgrade(GameSave g, DateTime now, GameConfig cfg)
        {
            if (g.Memorials == null) g.Memorials = new List<MemorialEntry>();
            if (g.Pet != null)
            {
                if (g.Pet.Health == null) g.Pet.Health = new PetHealth();
                if (g.Pet.Health.Marks == null) g.Pet.Health.Marks = new CarefulCareMarks();
                if (g.Pet.Needs == null) g.Pet.Needs = PetNeeds.Filled(PetNeeds.Max);
                PetGrowth gr = g.Pet.Growth ?? (g.Pet.Growth = new PetGrowth());
                if (gr.Training == null) gr.Training = new TrainingVector();
                if (gr.TrainedToday == null) gr.TrainedToday = new TrainingVector();
                if (gr.CareHours == null) gr.CareHours = new List<float>();
                if (gr.SkillProgress == null || gr.SkillProgress.Length < 4)
                {
                    var sp = new int[4];   // file Phase 2.2 chỉ có số chiêu: coi như thuộc các chiêu đầu
                    for (int i = 0; i < Math.Min(4, gr.LearnedSkills); i++) sp[i] = 10;
                    gr.SkillProgress = sp;
                }
                if (g.Pet.Bond == null) g.Pet.Bond = BondRules.Backfill(g.Pet, now, cfg.Bond, EvolutionRules.CareScore(gr));
                FixBond(g.Pet.Bond);
                if (g.Pet.Brain == null) g.Pet.Brain = BrainRules.NewBrain(g.Pet.Hidden, SpeciesOf(g.Pet));   // file trước Phase 14: não mới theo tính cách bẩm sinh
                if (g.Pet.Brain.Version < 2) g.Pet.Brain.Species = (int)SpeciesOf(g.Pet);   // não trước Phase 27: ghi loài trước khi nâng cấp
                BrainRules.Fix(g.Pet.Brain);
                if (g.Version < 12)   // trước Phase 23 chưa có giờ lớn: lấy = số giờ tuổi (mốc mới thấp hơn nên không bé nào bị lùi giai đoạn)
                {
                    gr.GrowthHours = Math.Max(gr.GrowthHours, Math.Max(0.0, (now - g.Pet.BornAtUtc).TotalHours));
                    if (gr.Stage == EvolutionStage.Ultimate && gr.UltimateAtGrowthHours < 0) gr.UltimateAtGrowthHours = gr.GrowthHours;
                }
            }
            foreach (MemorialEntry m in g.Memorials)
                if (m != null && m.Memories == null) m.Memories = new List<MemoryEntry>();
            if (g.Version < 12) g.FreeMedicineGiven = true;   // thuốc tặng lần ốm đầu chỉ dành cho người chơi mới
            if (g.Version < 14) g.Walk = null;   // sổ đi dạo cũ (hoa, sương mù, điểm mốc) không dùng nữa: bắt đầu sổ mới
            if (g.Book == null) g.Book = new TradeBook { SinceUtc = now, Old = true };
            g.Version = GameSave.CurrentVersion;
        }

        /// <summary>File sửa tay / lỗi: không để danh sách nào null.</summary>
        private static void FixBond(BondData b)
        {
            if (b.TodayBySource == null) b.TodayBySource = new List<float>();
            if (b.TrickReps == null) b.TrickReps = new List<int>();
            if (b.Memories == null) b.Memories = new List<MemoryEntry>();
            if (b.Diary == null) b.Diary = new List<DiaryEntry>();   // file trước Phase 13
        }

        private void RequirePet()
        {
            if (!HasPet) throw new InvalidOperationException("Chưa có thú");
        }
    }
}
