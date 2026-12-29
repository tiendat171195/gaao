using System;
using System.Collections.Generic;
using System.Globalization;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Garden
{
    /// <summary>Điểm tình thân vừa đổi (View cập nhật thanh tim). Added = số điểm vừa cộng (âm = vừa mất vì bỏ bê).</summary>
    public readonly struct BondChanged
    {
        public readonly float Points;
        public readonly float Added;
        public readonly BondSource Source;
        public readonly int Level;

        public BondChanged(float points, float added, BondSource source, int level)
        {
            Points = points;
            Added = added;
            Source = source;
            Level = level;
        }
    }

    /// <summary>Vừa lên 1 cấp tình thân (View chúc mừng + kể điều mới mở). Coins = Coin thưởng lên cấp.</summary>
    public readonly struct BondLevelUp
    {
        public readonly int Level;
        public readonly int Coins;

        public BondLevelUp(int level, int coins)
        {
            Level = level;
            Coins = coins;
        }
    }

    public enum FavoriteKind { Fruit = 0, Toy = 1, Dish = 2 }

    /// <summary>Vừa phát hiện món khoái của bé. Value = CropKind (quả) / ToyKind (đồ chơi) / DishKind (món nấu, Phase 13.4).</summary>
    public readonly struct FavoriteFound
    {
        public readonly FavoriteKind Kind;
        public readonly int Value;

        public FavoriteFound(FavoriteKind kind, int value)
        {
            Kind = kind;
            Value = value;
        }
    }

    /// <summary>Quà bé tặng hôm nay: ít Coin, đôi khi kèm hạt giống.</summary>
    public struct BondGift
    {
        public int Coins;
        public bool HasSeed;
        public CropKind Crop;
        public int Seeds;

        public string Text => Coins + " Coin" + (HasSeed && Seeds > 0 ? " + " + Seeds + " hạt " + CropNames.Of(Crop) : "");
    }

    /// <summary>Vừa mở quà bé tặng.</summary>
    public readonly struct BondGiftOpened
    {
        public readonly BondGift Gift;
        public BondGiftOpened(BondGift gift) { Gift = gift; }
    }

    /// <summary>Bé vừa chạy ra chào bạn (lần đầu vào vườn trong ngày). MissedDays = số ngày bạn vắng mặt trước đó (bé nhớ bạn).</summary>
    public readonly struct PetGreeted
    {
        public readonly int MissedDays;
        public PetGreeted(int missedDays) { MissedDays = missedDays; }
    }

    /// <summary>
    /// Tình thân giữa bạn và bé (Phase 12.1, C# thuần) — cho người thích chăm bé hơn đánh nhau:
    ///  * Mỗi việc chăm (cho ăn, tắm, vuốt ve, ru ngủ, chơi, cho ăn quả vườn, dạy trò, đi dạo...) cho điểm tình thân,
    ///    có trần mỗi ngày (tổng + theo từng loại việc) => chăm đều mỗi ngày + làm đủ thứ việc mới nhanh thân.
    ///  * 6 cấp: Mới quen → Quen thuộc → Thân thiết → Gắn bó → Thương lắm → Tri kỷ. Lên cấp được Coin + mở điều mới:
    ///    bé ra chào, bé tặng quà mỗi ngày, bé an tâm (nhu cầu hao chậm), bé tự làm trò, nơi đi dạo mới, trò mới.
    ///  * Bỏ cả ngày không chăm thì mất ít điểm (không bao giờ tụt cấp).
    ///  * Món khoái theo tính cách (1 loại quả + 1 đồ chơi): tự khám phá; cho đúng món thì bé vui gấp bội.
    /// Ngày tính theo giờ trên máy như nhiệm vụ ngày. Quà mỗi ngày cố định theo (ngày, bé): mở lại game không đổi được.
    /// </summary>
    public sealed class BondService : IDisposable
    {
        private readonly PetService _pets;
        private readonly HealthService _health;
        private readonly ITimeProvider _time;
        private readonly EventBus _bus;
        private readonly ICoinWallet _wallet;
        private readonly ISeedBag _seeds;
        private readonly Func<DateTime, DateTime> _toLocal;
        private readonly ILog _log;
        private readonly List<IDisposable> _subs = new List<IDisposable>();
        private DateTime _lastPetUtc = DateTime.MinValue;
        private DateTime _lastPlayUtc = DateTime.MinValue;

        /// <param name="seeds">Nơi cất hạt giống bé tặng (vườn rau). null = đổi hạt thành Coin.</param>
        /// <param name="toLocal">Đổi giờ UTC ra giờ trên máy để tính "ngày" (mặc định ToLocalTime).</param>
        public BondService(PetService pets, HealthService health, ITimeProvider time, EventBus bus, ICoinWallet wallet = null,
                           ISeedBag seeds = null, Func<DateTime, DateTime> toLocal = null, ILog log = null)
        {
            _pets = pets ?? throw new ArgumentNullException(nameof(pets));
            _health = health ?? throw new ArgumentNullException(nameof(health));
            _time = time ?? throw new ArgumentNullException(nameof(time));
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
            _wallet = wallet;
            _seeds = seeds;
            _toLocal = toLocal ?? (utc => utc.ToLocalTime());
            _log = log;
            _subs.Add(bus.Subscribe<CareDone>(OnCare));
            _subs.Add(bus.Subscribe<PlayDone>(OnPlay));
            _subs.Add(bus.Subscribe<FruitEaten>(OnFruit));
            _subs.Add(bus.Subscribe<DishEaten>(OnDish));
            _subs.Add(bus.Subscribe<BondMoment>(e => Add(e.Source, e.Reason)));
            _subs.Add(bus.Subscribe<PetCreated>(e => MissedDays = 0));
        }

        public BondConfig Config => _pets.Config.Bond;

        private BondData Data => _pets.Bond;

        public string Today => DayKey(_time.UtcNow);

        public float Points => Data?.Points ?? 0f;

        public int Level => BondRules.Level(Data, Config);

        public string Title => BondRules.Title(Level);

        public bool IsMaxLevel => Level >= BondRules.MaxLevel(Config);

        /// <summary>Tiến độ tới cấp sau (0..1).</summary>
        public float Progress01 => BondRules.Progress01(Data, Config);

        public float NextAt => BondRules.NextAt(Level, Config);

        /// <summary>Điểm đã nhận hôm nay / trần mỗi ngày.</summary>
        public float TodayPoints
        {
            get
            {
                EnsureToday();
                return Data?.Today ?? 0f;
            }
        }

        public float DailyCap => Config.DailyCap;

        /// <summary>Lần sang ngày gần nhất: bạn đã vắng bấy nhiêu ngày không chăm bé (bé ra chào thì "nhớ bạn lắm").</summary>
        public int MissedDays { get; private set; }

        /// <summary>Điều mới mở ở cấp `level` (thẻ chúc mừng + sổ tay). Cấp 0: null.</summary>
        public static string UnlockText(int level, BondConfig c)
        {
            if (level <= 0 || c == null) return null;
            var parts = new List<string>();
            if (level == c.GreetLevel) parts.Add("mỗi ngày bé chạy ra chào bạn");
            if (level == c.GiftLevel) parts.Add("mỗi ngày bé tặng bạn 1 món quà nhỏ");
            if (level == c.PerkLevel) parts.Add("bé an tâm: đói, bẩn, mệt, buồn đều chậm hơn " + Percent(c.PerkCut));
            if (Features.Tricks && level == c.SpontaneousTrickLevel) parts.Add("lúc vui bé tự làm trò cho bạn xem");   // Phase 1 gác dạy trò + đi dạo
            if (level == c.SoulLevel) parts.Add("tri kỷ: nhu cầu chậm hơn " + Percent(c.SoulCut));
            if (level == c.DoubleGiftLevel) parts.Add("quà của bé gấp đôi");
            foreach (TrickDef t in TrickBook.All)
                if (Features.Tricks && t.BondLevel == level) parts.Add("dạy được trò " + t.Name);
            return parts.Count == 0 ? null : string.Join(" · ", parts);
        }

        // ------------------------------------------------------------------ cộng điểm

        /// <summary>Cộng điểm cho 1 việc (theo BondConfig.Points, có trần mỗi ngày). Trả số điểm thật sự cộng.</summary>
        public float Add(BondSource source, string reason = null) => AddPoints(source, BondRules.PointsFor(source, Config), reason);

        private float AddPoints(BondSource source, float pts, string reason)
        {
            BondData b = Data;
            if (b == null || pts <= 0f) return 0f;
            EnsureToday();
            BondConfig c = Config;
            int s = (int)source;
            while (b.TodayBySource.Count <= s) b.TodayBySource.Add(0f);
            bool milestone = source == BondSource.Greet || source == BondSource.TrickLearned;   // dịp đặc biệt: ngoài trần ngày
            float room = milestone ? pts : Math.Min(c.DailyCap - b.Today, c.SourceDailyCap - b.TodayBySource[s]);
            float add = Math.Max(0f, Math.Min(pts, room));
            string today = Today;
            bool cared = b.LastCareDay != today;
            b.LastCareDay = today;   // có chăm bé hôm nay (kể cả lúc đã chạm trần điểm)
            if (add <= 0f)
            {
                if (cared) _pets.Save();
                return 0f;
            }
            b.Points += add;
            if (!milestone) b.Today += add;
            b.TodayBySource[s] += add;
            _log?.Info("[PawAI] Tình thân +" + add.ToString("0.#") + " (" + (reason ?? source.ToString()) + ") = " + b.Points.ToString("0.#"));
            CheckLevelUp(b, c);
            _pets.Save();
            _bus.Publish(new BondChanged(b.Points, add, source, Level));
            return add;
        }

        private void CheckLevelUp(BondData b, BondConfig c)
        {
            int lvl = BondRules.LevelOf(b.Points, c);
            while (b.Level < lvl)
            {
                b.Level++;
                int coins = c.LevelCoins != null && b.Level < c.LevelCoins.Length ? c.LevelCoins[b.Level] : 0;
                if (coins > 0) _wallet?.Add(coins, "tình thân: " + BondRules.Title(b.Level));
                _log?.Info("[PawAI] Tình thân lên cấp " + b.Level + ": " + BondRules.Title(b.Level));
                _bus.Publish(new BondLevelUp(b.Level, coins));
            }
        }

        // ------------------------------------------------------------------ bé ra chào

        /// <summary>Hôm nay bé chưa ra chào bạn (đủ thân, bé đang thức và khỏe).</summary>
        public bool GreetingPending
        {
            get
            {
                EnsureToday();
                PetData p = _pets.Current;
                return p != null && Level >= Config.GreetLevel && !p.IsSleeping && !_health.IsIll && Data.GreetDay != Today;
            }
        }

        /// <summary>Bé chạy ra chào bạn (View gọi khi bé tới chỗ bạn): vui + điểm tình thân, mỗi ngày 1 lần.</summary>
        public bool Greet()
        {
            if (!GreetingPending) return false;
            Data.GreetDay = Today;
            _pets.Care(NeedType.Mood, Config.GreetMood);
            if (Add(BondSource.Greet, "bé ra chào") <= 0f) _pets.Save();
            _bus.Publish(new PetGreeted(MissedDays));
            return true;
        }

        // ------------------------------------------------------------------ quà của bé

        /// <summary>Hôm nay bé có quà cho bạn (đủ thân, bé thức, chưa mở quà hôm nay).</summary>
        public bool GiftReady
        {
            get
            {
                EnsureToday();
                PetData p = _pets.Current;
                return p != null && Level >= Config.GiftLevel && !p.IsSleeping && Data.GiftDay != Today;
            }
        }

        /// <summary>Quà của hôm nay (cố định theo ngày + bé; Tri kỷ: gấp đôi Coin, luôn kèm 2 hạt).</summary>
        public BondGift TodayGift
        {
            get
            {
                PetData p = _pets.Current;
                if (p == null) return default;
                BondConfig c = Config;
                var rng = new SeededRandom(Hash(Today) ^ (p.Hidden?.Seed ?? 0U), 29UL);
                var g = new BondGift { Coins = rng.Range(c.GiftCoinsMin, c.GiftCoinsMax + 1) };
                bool seed = rng.NextDouble() < c.GiftSeedChance;
                var crop = (CropKind)rng.Next(4);
                if (Level >= c.DoubleGiftLevel)
                {
                    g.Coins *= 2;
                    seed = true;
                }
                if (seed)
                {
                    g.HasSeed = true;
                    g.Crop = crop;
                    g.Seeds = Level >= c.DoubleGiftLevel ? 2 : 1;
                }
                return g;
            }
        }

        /// <summary>Mở quà bé tặng (Coin vào ví, hạt vào túi hạt). Chưa có quà: trả quà rỗng (Coins = 0).</summary>
        public BondGift OpenGift()
        {
            if (!GiftReady) return default;
            BondGift g = TodayGift;
            if (g.HasSeed && _seeds == null)   // không có vườn rau: đổi hạt ra Coin
            {
                g.Coins += 5 * g.Seeds;
                g.HasSeed = false;
                g.Seeds = 0;
            }
            Data.GiftDay = Today;
            if (g.Coins > 0) _wallet?.Add(g.Coins, "quà của bé");
            if (g.HasSeed && g.Seeds > 0) _seeds.AddSeeds(g.Crop, g.Seeds);
            _pets.Save();
            _log?.Info("[PawAI] Mở quà của bé: " + g.Text);
            _bus.Publish(new BondGiftOpened(g));
            return g;
        }

        // ------------------------------------------------------------------ món khoái

        public CropKind FavoriteFruit => BondRules.FavoriteFruit(_pets.Current?.Hidden);
        public ToyKind FavoriteToy => BondRules.FavoriteToy(_pets.Current?.Hidden);
        public bool FruitKnown => Data?.FruitKnown ?? false;
        public bool ToyKnown => Data?.ToyKnown ?? false;
        public string FruitHint => BondRules.FruitHint(_pets.Current?.Hidden);
        public string ToyHint => BondRules.ToyHint(_pets.Current?.Hidden);
        public DishKind FavoriteDish => BondRules.FavoriteDish(_pets.Current?.Hidden);
        public bool DishKnown => Data?.DishKnown ?? false;
        public string DishHint => BondRules.DishHint(_pets.Current?.Hidden);

        // ------------------------------------------------------------------ bảng DEV

        /// <summary>Bảng DEV: cộng thẳng điểm (bỏ qua trần ngày) để thử lên cấp nhanh.</summary>
        public void AddForDebug(float points)
        {
            BondData b = Data;
            if (b == null || points <= 0f) return;
            b.Points += points;
            CheckLevelUp(b, Config);
            _pets.Save();
            _bus.Publish(new BondChanged(b.Points, points, BondSource.Greet, Level));
        }

        /// <summary>Bảng DEV: coi như hôm qua mới chăm bé (sang ngày mới: bé ra chào + có quà lại).</summary>
        public void NewDayForDebug()
        {
            BondData b = Data;
            if (b == null) return;
            string yesterday = GameDay.Key(GameDay.Parse(Today) - 1);   // lùi theo khóa ngày: lịch game không bao giờ lùi, hỏi "hôm qua" thì nó vẫn trả hôm nay
            b.Day = yesterday;
            b.LastCareDay = yesterday;
            b.GreetDay = yesterday;
            b.GiftDay = yesterday;
            EnsureToday();
        }

        public void Dispose()
        {
            foreach (IDisposable s in _subs) s.Dispose();
            _subs.Clear();
        }

        // ------------------------------------------------------------------

        private void OnCare(CareDone e)
        {
            if (e.Result != CareResult.Ok) return;
            switch (e.Kind)
            {
                case CareKind.Feed: Add(BondSource.Feed, "cho ăn"); break;
                case CareKind.Bathe: Add(BondSource.Bathe, "tắm"); break;
                case CareKind.Sleep: Add(BondSource.Sleep, "ru ngủ"); break;
                case CareKind.Wipe: Add(BondSource.Wipe, "lau người"); break;
                case CareKind.Towel: Add(BondSource.Wipe, "lau khô sau tắm"); break;
                case CareKind.Rest: Add(BondSource.Rest, "ngồi ghế"); break;
                case CareKind.Workout: Add(BondSource.Workout, "chơi với hình nộm"); break;
                case CareKind.Pet:   // vuốt ve liên tục: cộng nhiều nhất mỗi PetGapSeconds
                    DateTime now = _time.UtcNow;
                    if ((now - _lastPetUtc).TotalSeconds < Config.PetGapSeconds) return;
                    _lastPetUtc = now;
                    Add(BondSource.Pet, "vuốt ve");
                    break;
            }
        }

        private void OnPlay(PlayDone e)
        {
            ToyKind toy = ToyOf(e.Kind);
            if (toy == ToyKind.None || Data == null) return;   // bé tự chơi / đuổi bướm: không phải bạn chơi cùng
            bool fav = toy == FavoriteToy;
            if (fav && !Data.ToyKnown)
            {
                Data.ToyKnown = true;
                _pets.Save();
                _log?.Info("[PawAI] Phát hiện món khoái: " + ToyNames.Of(toy));
                _bus.Publish(new FavoriteFound(FavoriteKind.Toy, (int)toy));
            }
            DateTime now = _time.UtcNow;
            if ((now - _lastPlayUtc).TotalSeconds < Config.PlayGapSeconds) return;
            _lastPlayUtc = now;
            if (!fav)
            {
                Add(BondSource.Play, "chơi " + ToyNames.Of(toy));
                return;
            }
            Data.FavoriteToyTimes++;
            _pets.Care(NeedType.Mood, Config.FavoriteToyMood);
            if (Add(BondSource.Favorite, "chơi món khoái") <= 0f) Add(BondSource.Play, "chơi " + ToyNames.Of(toy));
        }

        private void OnFruit(FruitEaten e)
        {
            if (Data == null) return;
            Add(BondSource.Fruit, "ăn " + CropNames.Of(e.Kind));
            if (e.Kind != FavoriteFruit || !_pets.HasPet) return;
            Data.FavoriteFruitTimes++;
            _pets.Care(NeedType.Mood, Config.FavoriteFruitMood);
            if (!Data.FruitKnown)
            {
                Data.FruitKnown = true;
                _log?.Info("[PawAI] Phát hiện món khoái: " + CropNames.Of(e.Kind));
                _bus.Publish(new FavoriteFound(FavoriteKind.Fruit, (int)e.Kind));
            }
            if (Add(BondSource.Favorite, "ăn món khoái") <= 0f) _pets.Save();
        }

        /// <summary>Bé ăn món bạn nấu (Phase 13.4): điểm "nấu cho bé"; đúng món khoái thì vui gấp bội + điểm món khoái.</summary>
        private void OnDish(DishEaten e)
        {
            BondData b = Data;
            if (b == null) return;
            if (e.Kind != FavoriteDish || !_pets.HasPet)
            {
                Add(BondSource.Dish, "ăn " + DishBook.Name(e.Kind));
                return;
            }
            b.FavoriteDishTimes++;
            _pets.Care(NeedType.Mood, Config.FavoriteFruitMood);
            if (!b.DishKnown)
            {
                b.DishKnown = true;
                _log?.Info("[PawAI] Phát hiện món khoái: " + DishBook.Name(e.Kind));
                _bus.Publish(new FavoriteFound(FavoriteKind.Dish, (int)e.Kind));
            }
            if (Add(BondSource.Favorite, "ăn món khoái") <= 0 && Add(BondSource.Dish, "ăn " + DishBook.Name(e.Kind)) <= 0) _pets.Save();
        }

        /// <summary>Trò chơi nào là bạn chơi cùng bé bằng đồ chơi nào (bé tự chơi / đuổi bướm: None).</summary>
        public static ToyKind ToyOf(PlayKind kind)
        {
            switch (kind)
            {
                case PlayKind.Fetch: return ToyKind.Ball;
                case PlayKind.Pounce: return ToyKind.Feather;
                case PlayKind.BubblePop: return ToyKind.Bubbles;
                default: return ToyKind.None;
            }
        }

        /// <summary>
        /// Sang ngày mới: đặt lại bộ đếm hôm nay; những ngày trọn vẹn không chăm bé (tính từ lần chăm gần nhất, tối đa
        /// MaxMissedDays ngày) thì mất ít điểm, nhưng không tụt dưới mốc của cấp đã đạt.
        /// </summary>
        private void EnsureToday()
        {
            BondData b = Data;
            if (b == null) return;
            string today = Today;
            if (b.Day == today) return;
            BondConfig c = Config;
            string from = Later(b.LastCareDay, b.MissCheckedDay);
            int missed = from == null ? 0 : Math.Max(0, Math.Min(c.MaxMissedDays, DaysBetween(from, today) - 1));
            MissedDays = missed;
            if (missed > 0)
            {
                float before = b.Points;
                float floor = c.LevelAt[Math.Max(0, Math.Min(BondRules.MaxLevel(c), b.Level))];
                b.Points = Math.Max(Math.Min(floor, before), before - missed * c.MissedDayPenalty);
                _log?.Info("[PawAI] Bé nhớ bạn: " + missed + " ngày không được chăm, tình thân " + before.ToString("0.#") + " → " +
                           b.Points.ToString("0.#"));
                if (b.Points < before) _bus.Publish(new BondChanged(b.Points, b.Points - before, BondSource.Greet, Level));
            }
            b.MissCheckedDay = DayKey(_time.UtcNow.AddDays(-1));
            b.Day = today;
            b.Today = 0f;
            b.TodayBySource.Clear();
            _pets.Save();
        }

        private static string Later(string a, string b) =>
            a == null ? b : b == null ? a : string.CompareOrdinal(a, b) >= 0 ? a : b;

        private static int DaysBetween(string from, string to)
        {
            if (!DateTime.TryParseExact(from, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime a)) return 0;
            if (!DateTime.TryParseExact(to, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime b)) return 0;
            return (int)Math.Round((b - a).TotalDays);
        }

        private string DayKey(DateTime utc) => _toLocal(utc).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        private static string Percent(float f) => Math.Round(f * 100f).ToString("0", CultureInfo.InvariantCulture) + "%";

        /// <summary>FNV-1a 32 bit (cố định trên mọi máy, khác string.GetHashCode).</summary>
        private static uint Hash(string s)
        {
            uint h = 2166136261U;
            foreach (char ch in s)
            {
                h ^= ch;
                h *= 16777619U;
            }
            return h;
        }
    }
}
