using System;
using System.Collections.Generic;
using System.Globalization;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Economy
{
    /// <summary>Lý do quầy không bán món đó lúc này (None = mua được).</summary>
    public enum ShopRefusal
    {
        None = 0,
        NotEnoughCoins = 1,

        /// <summary>Túi đã đủ món này (chặn mua dồn).</summary>
        BagFull = 2,

        /// <summary>Quầy không bán món này.</summary>
        NotSold = 3,

        /// <summary>Mua bằng Ngọc cần nối máy chủ (GDD G105).</summary>
        NeedsNetwork = 4,
    }

    /// <summary>Lý do chưa dùng được 1 món trong túi (None = dùng được).</summary>
    public enum UseRefusal
    {
        None = 0,

        /// <summary>Túi hết món này.</summary>
        NoneLeft = 1,

        /// <summary>Không có bé (đã mất, đang chờ trứng nở).</summary>
        NoPet = 2,

        /// <summary>Bé đang ngủ.</summary>
        Sleeping = 3,

        /// <summary>Bé khỏe (hoặc chỉ Mệt), chưa cần thuốc.</summary>
        NotIll = 4,

        /// <summary>Thuốc cảm không chữa được Nguy kịch (cần thuốc đặc trị).</summary>
        TooSick = 5,

        /// <summary>Đã uống thuốc trong đợt hồi phục này rồi.</summary>
        AlreadyMedicated = 6,

        /// <summary>Bé đang đầy năng lượng: uống phí.</summary>
        NotNeeded = 7,

        /// <summary>Hôm nay đã uống vitamin rồi.</summary>
        AlreadyToday = 8,

        /// <summary>Thức ăn: cho ăn ở khay chòi ăn, không dùng ở túi đồ.</summary>
        AtTray = 9,

        /// <summary>Bé đang ốm: không xem pháo hoa được (để bé nghỉ).</summary>
        Ill = 10,

        /// <summary>Đá chọn hệ: dùng ở thẻ hỏi lúc bé sắp lên Adult, không dùng ở túi đồ.</summary>
        AtEvolution = 11,
    }

    /// <summary>Vừa mua 1 lần (View: tiếng xu, món bay vào túi).</summary>
    public readonly struct ShopPurchased
    {
        public readonly ShopGood Good;
        public readonly int Price;
        public readonly int Added;

        public ShopPurchased(ShopGood good, int price, int added)
        {
            Good = good;
            Price = price;
            Added = added;
        }
    }

    /// <summary>Vừa cho bé dùng 1 món trong túi (thuốc, vitamin, nước tăng lực, đồ chơi 1 lần).</summary>
    public readonly struct ShopGoodUsed
    {
        public readonly ShopGood Good;
        public ShopGoodUsed(ShopGood good) { Good = good; }
    }

    /// <summary>
    /// Quầy hàng làm lại (18/12, C# thuần). Mua = trừ Coin, thêm cả gói vào TÚI ĐỒ (GameSave.Bag, còn nguyên khi bé mất).
    /// Dùng: thức ăn ở khay chòi ăn (MealService qua <see cref="IPantry"/>, mỗi bữa 1 phần); thuốc / vitamin / nước tăng lực / đồ chơi 1 lần
    /// dùng ở túi đồ (<see cref="Use"/>). Thuốc đi qua HealthService (luật G4); lần ốm đầu được tặng 1 lọ (Phase 23).
    /// Lưới đỡ: túi hết đồ ăn + ví không đủ mua gói rẻ nhất + bé đói → khay phát bát cứu đói, mỗi ngày có hạn (EconomyConfig.RationsPerDay).
    /// </summary>
    public sealed class ShopService : IPantry
    {
        private readonly PetService _pets;
        private readonly HealthService _health;
        private readonly ICoinWallet _wallet;
        private readonly ITimeProvider _time;
        private readonly EventBus _bus;
        private readonly GameConfig _cfg;
        private readonly ILog _log;
        private readonly Func<DateTime, DateTime> _toLocal;
        private readonly Random _rng;

        public ShopService(PetService pets, HealthService health, ICoinWallet wallet, ITimeProvider time, EventBus bus, GameConfig cfg,
                           ILog log = null, Func<DateTime, DateTime> toLocal = null, int seed = 0)
        {
            _pets = pets ?? throw new ArgumentNullException(nameof(pets));
            _health = health ?? throw new ArgumentNullException(nameof(health));
            _wallet = wallet ?? throw new ArgumentNullException(nameof(wallet));
            _time = time ?? throw new ArgumentNullException(nameof(time));
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
            _cfg = cfg ?? throw new ArgumentNullException(nameof(cfg));
            _log = log ?? NullLog.Instance;
            _toLocal = toLocal ?? (utc => utc.ToLocalTime());
            _rng = seed != 0 ? new Random(seed) : new Random();
        }

        /// <summary>Vườn có bụi cây gần bé để chui trốn không (View nối; null = coi như có).</summary>
        public Func<bool> BushNearby { get; set; }

        /// <summary>DEV / test: ép cách bé xem pháo hoa (null = theo tính bé).</summary>
        public ShowReaction? ReactionOverride { get; set; }

        private EconomyConfig E => _cfg.Economy;

        // ------------------------------------------------------------------ túi đồ

        private BagData Bag => _pets.Bag;

        public int Count(ShopGood g)
        {
            BagData b = Bag;
            int i = (int)g;
            return b == null || i < 0 || i >= b.Counts.Count ? 0 : b.Counts[i];
        }

        /// <summary>Tổng số phần thức ăn trong túi.</summary>
        public int FoodLeft
        {
            get
            {
                int n = 0;
                foreach (ShopGoodDef d in ShopCatalog.All)
                    if (d.Shelf == ShopShelf.Food) n += Count(d.Good);
                return n;
            }
        }

        private void Change(ShopGood g, int delta, GoodFlow how)
        {
            BagData b = Bag;
            if (b == null || delta == 0) return;
            _pets.Book.Good(g, how, Math.Abs(delta));
            int i = (int)g;
            while (b.Counts.Count <= i) b.Counts.Add(0);
            b.Counts[i] = Math.Max(0, b.Counts[i] + delta);
            if (delta > 0) b.Bought += delta;
            else b.Used -= delta;
            _pets.Save();
            _bus.Publish(new BagChanged(g, b.Counts[i], delta));
        }

        // ------------------------------------------------------------------ mua

        /// <summary>Giá 1 lần mua lúc này. Lần ốm đầu: lọ thuốc chữa được bệnh hiện tại là quà tặng (0 Coin).</summary>
        public int PriceOf(ShopGood g)
        {
            if (!ShopCatalog.Sells(g)) return 0;
            if (FreeMedicineNow(g)) return 0;
            return ShopCatalog.Of(g).Price;
        }

        /// <summary>Thuốc này đang được tặng (bé đang ốm lần đầu, thuốc chữa được giai đoạn hiện tại, túi chưa có thuốc chữa được).</summary>
        public bool FreeMedicineNow(ShopGood g)
        {
            if (g != ShopGood.Medicine && g != ShopGood.StrongMedicine) return false;
            if (!_pets.HasPet || !_pets.FreeMedicineAvailable || !_health.IsIll) return false;
            bool critical = _health.Stage == HealthStage.Critical;
            if (critical && g == ShopGood.Medicine) return false;
            if (!critical && g == ShopGood.StrongMedicine) return false;   // ốm thường: tặng thuốc cảm, không tặng lọ đắt
            return Count(ShopGood.StrongMedicine) == 0 && (critical || Count(ShopGood.Medicine) == 0);
        }

        public ShopRefusal CheckBuy(ShopGood g)
        {
            if (!ShopCatalog.Sells(g) || ShopCatalog.Of(g).GiftOnly) return ShopRefusal.NotSold;
            ShopGoodDef d = ShopCatalog.Of(g);
            if (Count(g) >= d.MaxStock) return ShopRefusal.BagFull;
            return _wallet.Coins >= PriceOf(g) ? ShopRefusal.None : ShopRefusal.NotEnoughCoins;
        }

        /// <summary>Mua 1 lần (cả gói vào túi). Bị từ chối thì không trừ tiền.</summary>
        public ShopRefusal Buy(ShopGood g)
        {
            if (_pets.HasPet) _pets.Tick();   // tính tới đúng bây giờ (bé có thể vừa ốm: thuốc tặng)
            ShopRefusal r = CheckBuy(g);
            if (r != ShopRefusal.None) return r;
            int price = PriceOf(g);
            ShopGoodDef d = ShopCatalog.Of(g);
            if (!_wallet.TrySpend(price, "mua " + d.Name)) return ShopRefusal.NotEnoughCoins;
            int add = price == 0 ? 1 : d.Pack;   // MaxStock chỉ chặn mua thêm khi đã đủ; gói đang mua vẫn đủ cả gói
            if (price == 0) _pets.UseFreeMedicine();
            Change(g, add, price == 0 ? GoodFlow.Free : GoodFlow.Coin);
            _log.Info("[PawAI] Quầy hàng: mua " + d.Name + " ×" + add + " giá " + price + " Coin");
            _bus.Publish(new ShopPurchased(g, price, add));
            return ShopRefusal.None;
        }

        /// <summary>Mua được bằng Ngọc lúc này không (GDD G90). NotEnoughCoins = thiếu Ngọc.</summary>
        public ShopRefusal CheckBuyWithGems(ShopGood g, IGemWallet gems)
        {
            if (!ShopCatalog.Sells(g) || ShopCatalog.Of(g).GemPrice <= 0) return ShopRefusal.NotSold;
            if (Count(g) >= ShopCatalog.Of(g).MaxStock) return ShopRefusal.BagFull;
            if (gems == null || !gems.CanAfford(ShopCatalog.Of(g).GemPrice)) return ShopRefusal.NotEnoughCoins;
            return gems.NeedsNetwork ? ShopRefusal.NeedsNetwork : ShopRefusal.None;
        }

        /// <summary>Đổi Ngọc lấy 1 lần mua. Trừ Ngọc và bỏ món vào túi cùng 1 lần lưu.</summary>
        public ShopRefusal BuyWithGems(ShopGood g, IGemWallet gems)
        {
            ShopRefusal r = CheckBuyWithGems(g, gems);
            if (r != ShopRefusal.None) return r;
            ShopGoodDef d = ShopCatalog.Of(g);
            BagData b = Bag;
            int i = (int)g;
            while (b.Counts.Count <= i) b.Counts.Add(0);
            bool ok = gems.TrySpend(d.GemPrice, "mua " + d.Name, () =>
            {
                b.Counts[i] += d.Pack;
                b.Bought += d.Pack;
                _pets.Book.Good(g, GoodFlow.Gem, d.Pack);
                _pets.Book.Gem(TradeBook.GemGood(g));
            }, () =>
            {
                b.Counts[i] -= d.Pack;
                b.Bought -= d.Pack;
                _pets.Book.Good(g, GoodFlow.Gem, -d.Pack);
                _pets.Book.Gem(TradeBook.GemGood(g), -1);
            });
            if (!ok) return ShopRefusal.NotEnoughCoins;
            _bus.Publish(new BagChanged(g, b.Counts[i], d.Pack));
            _bus.Publish(new ShopPurchased(g, 0, d.Pack));
            return ShopRefusal.None;
        }

        /// <summary>Đổi 1 viên đá chưa chọn hệ (quà battle pass) lấy viên của hệ `f`, cùng 1 lần lưu. false = không có viên nào để đổi.</summary>
        public bool PickStone(AdultForm f)
        {
            if (f == AdultForm.None || Count(ShopGood.StoneAny) <= 0) return false;
            _pets.SaveTogether(() =>
            {
                Change(ShopGood.StoneAny, -1, GoodFlow.Use);
                Change(ElementStones.Of(f), 1, GoodFlow.Swap);
            });
            return true;
        }

        // ------------------------------------------------------------------ dùng (túi đồ)

        public UseRefusal CheckUse(ShopGood g)
        {
            if (!ShopCatalog.Sells(g)) return UseRefusal.NoneLeft;
            ShopGoodDef d = ShopCatalog.Of(g);
            if (d.Shelf == ShopShelf.Food) return UseRefusal.AtTray;
            if (d.Shelf == ShopShelf.Stone) return UseRefusal.AtEvolution;
            if (Count(g) <= 0) return UseRefusal.NoneLeft;
            if (!_pets.HasPet) return UseRefusal.NoPet;
            PetData pet = _pets.Current;
            switch (g)
            {
                case ShopGood.Medicine:
                case ShopGood.StrongMedicine:
                    if (!_health.IsIll) return UseRefusal.NotIll;
                    if (g == ShopGood.Medicine && _health.Stage == HealthStage.Critical) return UseRefusal.TooSick;
                    RecoveryState rec = pet.Health.Recovery;
                    if (rec != null && rec.Method == TreatmentKind.Medicine) return UseRefusal.AlreadyMedicated;
                    return UseRefusal.None;   // đang ngủ vẫn cho uống thuốc được (đút thuốc)
                case ShopGood.Vitamin:
                    if (pet.IsSleeping) return UseRefusal.Sleeping;
                    if (Bag?.VitaminDay == TodayKey()) return UseRefusal.AlreadyToday;
                    if (pet.Needs.Energy >= E.CareFullAbove && pet.Needs.Mood >= E.CareFullAbove) return UseRefusal.NotNeeded;
                    return UseRefusal.None;
                case ShopGood.EnergyDrink:
                    if (pet.IsSleeping) return UseRefusal.Sleeping;
                    if (pet.Needs.Energy >= E.CareFullAbove) return UseRefusal.NotNeeded;
                    return UseRefusal.None;
                default:   // đồ chơi 1 lần
                    if (pet.IsSleeping) return UseRefusal.Sleeping;
                    if (_health.IsIll) return UseRefusal.Ill;
                    return UseRefusal.None;
            }
        }

        /// <summary>Cho bé dùng 1 món trong túi. Đồ chơi 1 lần: tính cách bé xem rồi báo <see cref="ToyShowStarted"/> cho View diễn.</summary>
        public UseRefusal Use(ShopGood g)
        {
            if (_pets.HasPet) _pets.Tick();
            UseRefusal r = CheckUse(g);
            if (r != UseRefusal.None) return r;
            PetData pet = _pets.Current;
            switch (g)
            {
                case ShopGood.Medicine:
                case ShopGood.StrongMedicine:
                    if (!_health.GiveMedicine()) return UseRefusal.NotIll;
                    break;
                case ShopGood.Vitamin:
                    _pets.Care(NeedType.Energy, E.VitaminEnergy);
                    _pets.Care(NeedType.Mood, E.VitaminMood);
                    Bag.VitaminDay = TodayKey();
                    break;
                case ShopGood.EnergyDrink:
                    _pets.Care(NeedType.Energy, E.EnergyDrinkEnergy);
                    break;
                default:
                    Show(g, pet);
                    break;
            }
            Change(g, -1, GoodFlow.Use);
            _log.Info("[PawAI] Túi đồ: dùng " + ShopCatalog.Of(g).Name + " · còn " + Count(g));
            _bus.Publish(new ShopGoodUsed(g));
            return UseRefusal.None;
        }

        private void Show(ShopGood g, PetData pet)
        {
            float brave = BrainRules.Trait(pet.Brain, TraitKind.Brave);
            Personality p = pet.Hidden != null ? pet.Hidden.Personality : Personality.Calm;
            bool fireworks = g != ShopGood.SkyLantern;
            float fear = ShowRules.Fear(g, brave, p, pet.FireworksSeen, _rng.NextDouble());
            ShowReaction react = ReactionOverride ?? ShowRules.React(fear, BushNearby?.Invoke() ?? true, _rng.NextDouble());
            if (!fireworks) react = ShowReaction.Admire;
            float mood = ShowRules.MoodOf(react, E);
            if (mood > 0f) _pets.Care(NeedType.Mood, mood);
            else if (mood < 0f) pet.Needs.Set(NeedType.Mood, Math.Max(0f, pet.Needs.Mood + mood));
            if (fireworks) pet.FireworksSeen++;
            _pets.Save();
            _bus.Publish(new ToyShowStarted(g, react, ShowRules.RocketsOf(g), fear, mood));
        }

        // ------------------------------------------------------------------ IPantry: khay chòi ăn

        public bool Take(ShopGood g)
        {
            if (Count(g) <= 0) return false;
            Change(g, -1, GoodFlow.Use);
            return true;
        }

        public int RationsLeftToday
        {
            get
            {
                BagData b = Bag;
                if (b == null) return 0;
                int used = b.RationDay == TodayKey() ? b.RationsToday : 0;
                return Math.Max(0, E.RationsPerDay - used);
            }
        }

        public bool RationReady(float satiety, bool ill)
        {
            if (Bag == null || satiety >= E.RationBelow || RationsLeftToday <= 0) return false;
            int need = ill ? ShopCatalog.Of(ShopGood.Porridge).Price : ShopCatalog.CheapestFoodPrice;
            return _wallet.Coins < need;
        }

        public bool TakeRation(float satiety, bool ill)
        {
            if (!RationReady(satiety, ill)) return false;
            BagData b = Bag;
            string today = TodayKey();
            if (b.RationDay != today)
            {
                b.RationDay = today;
                b.RationsToday = 0;
            }
            b.RationsToday++;
            _pets.Save();
            _log.Info("[PawAI] Khay chòi ăn: bát cứu đói (túi hết đồ ăn, ví " + _wallet.Coins + " Coin) · còn " + RationsLeftToday + " bát hôm nay");
            return true;
        }

        /// <summary>Quà battle pass vào túi. Không xét MaxStock: quà đã hứa thì luôn vào đủ.</summary>
        public void Deliver(ShopGood g, int n)
        {
            if (n > 0) Change(g, n, GoodFlow.Pass);
        }

        // ------------------------------------------------------------------ DEV

        /// <summary>Bảng DEV: thêm / bớt món trong túi không tốn tiền.</summary>
        public void DebugGive(ShopGood g, int n) => Change(g, n, n > 0 ? GoodFlow.Dev : GoodFlow.Use);

        /// <summary>Các món đang có trong túi (thứ tự quầy).</summary>
        public List<ShopGoodDef> InBag(ShopShelf? shelf = null)
        {
            var list = new List<ShopGoodDef>();
            foreach (ShopGoodDef d in ShopCatalog.All)
                if ((!shelf.HasValue || d.Shelf == shelf.Value) && Count(d.Good) > 0) list.Add(d);
            return list;
        }

        private string TodayKey() => _toLocal(_time.UtcNow).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }
}
