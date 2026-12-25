using System;
using System.Collections.Generic;
using System.Globalization;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Garden
{
    /// <summary>Số liệu mong muốn của bé — GDD G33 (chỉnh ở đây, không phải sửa code).</summary>
    public sealed class WishConfig
    {
        /// <summary>Vào vườn bấy nhiêu phút thì bé nghĩ ra mong muốn đầu tiên; sau mỗi mong muốn, nghỉ GapMin..GapMax phút.</summary>
        public float FirstAfterMinutes = 3f;
        public float GapMinMinutes = 12f;
        public float GapMaxMinutes = 25f;

        /// <summary>Mong muốn chờ bấy nhiêu phút; mỗi ngày bé nghĩ ra tối đa PerDay điều.</summary>
        public float LastsMinutes = 20f;
        public int PerDay = 8;

        /// <summary>Hiểu ý bé: vui thêm + Coin. Quá hạn mà chưa làm: bé buồn xíu (−ExpireMood vui).</summary>
        public float Mood = 10f;
        public int Coins = 4;
        public float ExpireMood = 3f;

        /// <summary>Muốn được vuốt ve: xoa đủ bấy nhiêu lượt (mỗi lượt được cộng vui là 1).</summary>
        public int CuddleStrokes = 6;

        /// <summary>Muốn ngủ trưa khi năng lượng dưới mức này; muốn tắm khi sạch dưới mức này.</summary>
        public float NapBelowEnergy = 60f;
        public float BathBelowHygiene = 85f;

        /// <summary>Cơ hội ra từng loại (thứ tự WishKind): quả, đồ chơi, tắm, vuốt ve, đi dạo, làm trò, ngủ trưa, kho báu, món nấu.</summary>
        public float[] Weights = { 3f, 3f, 2f, 3f, 2f, 2f, 1.5f, 1.5f, 2f };

        /// <summary>Điều bé mong nhất hôm nay (Phase 14.5): bé hay đòi nó gấp bấy nhiêu lần tới khi bạn chiều bé.</summary>
        public float LeaningBoost = 4f;

        /// <summary>Mốc ghi sổ kỷ niệm "đã hiểu ý bé N lần".</summary>
        public int[] Milestones = { 1, 10, 30, 100 };
    }

    /// <summary>Bé vừa nghĩ ra mong muốn mới (Wish != null) / mong muốn vừa hết (Wish == null, Expired = quá hạn chưa làm).</summary>
    public readonly struct WishChanged
    {
        public readonly WishState Wish;
        public readonly bool Expired;

        /// <summary>Mong muốn vừa hết hạn (khi Expired), để não bé nhớ chủ để hụt việc gì.</summary>
        public readonly WishState Old;

        public WishChanged(WishState wish, bool expired, WishState old = null)
        {
            Wish = wish;
            Expired = expired;
            Old = old;
        }
    }

    /// <summary>Bạn vừa làm đúng điều bé mong (hiểu ý bé). Count = tổng số lần đã hiểu ý bé.</summary>
    public readonly struct WishFulfilled
    {
        public readonly WishKind Kind;
        public readonly int Value;
        public readonly int Coins;
        public readonly int Count;

        public WishFulfilled(WishKind kind, int value, int coins, int count)
        {
            Kind = kind;
            Value = value;
            Coins = coins;
            Count = count;
        }
    }

    /// <summary>
    /// Mong muốn của bé (Phase 13.1, C# thuần) — lý do để ngắm bé và đoán ý: lúc bạn đang chơi, thỉnh thoảng bé nghĩ ra 1 điều
    /// (bong bóng trên đầu): ăn 1 loại quả, chơi 1 món đồ chơi, được tắm, được vuốt ve, đi dạo, làm 1 trò, ngủ trưa, đào kho báu,
    /// ăn món bạn nấu. Chỉ nghĩ ra điều làm được ngay (có quả trong giỏ, có đồ chơi đó, đã thuộc trò...), hợp tính cách
    /// (bé hiếu động hay đòi chơi, bé lười hay đòi ngủ...) và món khoái. Làm đúng trong thời hạn: bé vui hẳn + Coin + tình thân;
    /// quá hạn thì bé buồn xíu. Chỉ nghĩ ra khi bạn đang mở game (View gọi <see cref="Update"/>), bé ngủ / ốm thì không đòi.
    /// </summary>
    public sealed class WishService : IDisposable
    {
        private readonly PetService _pets;
        private readonly HealthService _health;
        private readonly ITimeProvider _time;
        private readonly EventBus _bus;
        private readonly IRandom _rng;
        private readonly ICoinWallet _wallet;
        private readonly WishConfig _cfg;
        private readonly Func<DateTime, DateTime> _toLocal;
        private readonly ILog _log;
        private readonly List<IDisposable> _subs = new List<IDisposable>();
        private readonly List<WishKind> _kinds = new List<WishKind>();
        private readonly List<float> _weights = new List<float>();

        public WishService(PetService pets, HealthService health, ITimeProvider time, EventBus bus, IRandom rng, ICoinWallet wallet = null,
                           WishConfig cfg = null, Func<DateTime, DateTime> toLocal = null, ILog log = null)
        {
            _pets = pets ?? throw new ArgumentNullException(nameof(pets));
            _health = health ?? throw new ArgumentNullException(nameof(health));
            _time = time ?? throw new ArgumentNullException(nameof(time));
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
            _rng = rng ?? throw new ArgumentNullException(nameof(rng));
            _wallet = wallet;
            _cfg = cfg ?? new WishConfig();
            _toLocal = toLocal ?? (utc => utc.ToLocalTime());
            _log = log;
            _subs.Add(bus.Subscribe<FruitEaten>(e => Try(WishKind.Fruit, (int)e.Kind)));
            _subs.Add(bus.Subscribe<DishEaten>(e => Try(WishKind.Dish, (int)e.Kind)));
            _subs.Add(bus.Subscribe<PlayDone>(e =>
            {
                ToyKind toy = BondService.ToyOf(e.Kind);
                if (toy != ToyKind.None) Try(WishKind.Toy, (int)toy);
            }));
            _subs.Add(bus.Subscribe<CareDone>(OnCare));
            _subs.Add(bus.Subscribe<WalkDone>(e =>
            {
                if (e.Minutes >= 1f) Try(WishKind.Walk, -1);   // bé mong đi dạo: chuyến nào đi được 1 phút trở lên cũng chiều đúng ý
            }));
            _subs.Add(bus.Subscribe<TrickDone>(e =>
            {
                if (e.Performed || e.Success) Try(WishKind.Trick, (int)e.Kind);
            }));
            _subs.Add(bus.Subscribe<TreasureDug>(e => Try(WishKind.Treasure, -1)));
        }

        public WishConfig Config => _cfg;

        // ---- điều kiện từ các phần khác (App gắn; null = không có) ----

        /// <summary>Đi dạo được không (còn lượt hôm nay, bé đủ sức).</summary>
        public Func<bool> CanWalk { get; set; }

        /// <summary>Hôm nay còn kho báu chưa đào không.</summary>
        public Func<bool> TreasureLeft { get; set; }

        /// <summary>Có món trong hộp, hoặc nấu được món ngay không.</summary>
        public Func<bool> DishReady { get; set; }

        /// <summary>Có dạy trò không (mong muốn "làm trò" cần bé thuộc trò). null = có (như trước). Phase 1: <c>() => Features.Tricks</c>.</summary>
        public Func<bool> CanTrick { get; set; }

        /// <summary>
        /// Điều bé mong nhất hôm nay (Phase 14.5, App gắn BrainService.TodayIntent; null = không có): điều bé đòi đầu tiên trong ngày
        /// là nó (nếu làm được ngay), sau đó bé hay đòi nó hơn (×LeaningBoost) tới khi bạn chiều bé.
        /// </summary>
        public Func<DayIntent> Leaning { get; set; }

        /// <summary>
        /// Mốc 6: não bé quyết bé hay đòi loại nào lúc này (App gắn BrainService.WishTaste: tính nết hiện tại × thói quen của chủ
        /// quanh giờ này × chủ hay chiều / hay để hụt × trời). null = theo tính cách bẩm sinh như trước.
        /// </summary>
        public Func<WishKind, float> BrainTaste { get; set; }

        private BondData Bond => _pets.Bond;

        /// <summary>Điều bé đang mong (null = không có).</summary>
        public WishState Current => Bond?.Wish;

        /// <summary>Hôm nay bé đã nghĩ ra bao nhiêu mong muốn (trần mỗi ngày PerDay).</summary>
        public int MadeToday
        {
            get
            {
                BondData b = Bond;
                return b != null && b.WishDay == Today ? b.WishesToday : 0;
            }
        }

        public int DoneTotal => Bond?.WishesDone ?? 0;

        private string Today => _toLocal(_time.UtcNow).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        /// <summary>Còn bao nhiêu giây trước khi mong muốn hết hạn (0 nếu không có).</summary>
        public double SecondsLeft
        {
            get
            {
                WishState w = Current;
                return w == null ? 0 : Math.Max(0.0, (w.ExpireUtc - _time.UtcNow).TotalSeconds);
            }
        }

        /// <summary>
        /// Gọi đều đặn khi đang ở vườn (mỗi giây): hết hạn thì bỏ (bé buồn xíu), tới lúc thì bé nghĩ ra điều mới.
        /// Trả true nếu có đổi (View cập nhật bong bóng).
        /// </summary>
        public bool Update()
        {
            BondData b = Bond;
            PetData p = _pets.Current;
            if (b == null || p == null) return false;
            DateTime now = _time.UtcNow;
            if (b.Wish != null)
            {
                if (now < b.Wish.ExpireUtc) return false;
                WishState old = b.Wish;
                b.Wish = null;
                b.NextWishUtc = now.AddMinutes(Gap());
                if (!p.IsSleeping && _cfg.ExpireMood > 0f) _pets.Spend(NeedType.Mood, _cfg.ExpireMood);
                _pets.Save();
                _log?.Info("[PawAI] Mong muốn hết hạn: " + Text(old));
                _bus.Publish(new WishChanged(null, true, old));
                return true;
            }
            if (b.NextWishUtc == default)
            {
                b.NextWishUtc = now.AddMinutes(_cfg.FirstAfterMinutes);
                return false;
            }
            if (now < b.NextWishUtc || p.IsSleeping || _health.IsIll || MadeToday >= _cfg.PerDay) return false;
            WishState w = Pick(p, now);
            if (w == null)
            {
                b.NextWishUtc = now.AddMinutes(2);   // chưa có điều gì làm được ngay: lát nữa nghĩ lại
                return false;
            }
            b.Wish = w;
            CountToday(b);
            _pets.Save();
            _log?.Info("[PawAI] Bé mong muốn: " + Text(w));
            _bus.Publish(new WishChanged(w, false));
            return true;
        }

        /// <summary>Câu mong muốn hiện trong bong bóng.</summary>
        public static string Text(WishState w)
        {
            if (w == null) return "";
            switch (w.Kind)
            {
                case WishKind.Fruit: return "Muốn ăn " + CropNames.Of((CropKind)w.Value);
                case WishKind.Toy: return "Muốn chơi " + ToyNames.Of((ToyKind)w.Value);
                case WishKind.Bath: return "Muốn được tắm";
                case WishKind.Cuddle: return "Muốn được vuốt ve";
                case WishKind.Walk: return "Muốn đi dạo";
                case WishKind.Trick: return "Muốn làm trò " + TrickBook.Name((TrickKind)w.Value) + " cho bạn xem";
                case WishKind.Nap: return "Muốn ngủ trưa";
                case WishKind.Treasure: return "Muốn đào kho báu";
                default: return w.Value >= 0 ? "Muốn ăn " + DishBook.Name((DishKind)w.Value) : "Muốn ăn món bạn nấu";
            }
        }

        /// <summary>Tên việc viết thường giữa câu ("đi dạo", "ăn dâu tây", "chơi bóng cao su") — điều mong nhất hôm nay.</summary>
        public static string Label(WishKind k, int value)
        {
            switch (k)
            {
                case WishKind.Fruit: return "ăn " + Lower(CropNames.Of((CropKind)Math.Max(0, value)));
                case WishKind.Toy: return "chơi " + Lower(ToyNames.Of((ToyKind)Math.Max(1, value)));
                case WishKind.Bath: return "được tắm";
                case WishKind.Cuddle: return "được vuốt ve";
                case WishKind.Walk: return "đi dạo";
                case WishKind.Trick: return value >= 0 ? "làm trò " + Lower(TrickBook.Name((TrickKind)value)) + " cho bạn xem" : "làm trò cho bạn xem";
                case WishKind.Nap: return "ngủ trưa";
                case WishKind.Treasure: return "đào kho báu";
                default: return value >= 0 ? "ăn " + Lower(DishBook.Name((DishKind)value)) : "ăn món bạn nấu";
            }
        }

        private static string Lower(string s) => string.IsNullOrEmpty(s) ? s : char.ToLowerInvariant(s[0]) + s.Substring(1);

        /// <summary>
        /// Những điều bé có thể mong nhất cả ngày hôm nay (Phase 14.5, bộ não của bé chọn 1 mỗi sáng). Chỉ điều làm được trong ngày:
        /// quả đang có trong giỏ (tối đa 2 loại), đồ chơi đã có (tối đa 2 món), còn lượt đi dạo / kho báu, đã thuộc trò, có món...
        /// Quả / đồ chơi / món khoái của bé thì đánh dấu (bé tự biết mình khoái gì, dù bạn chưa phát hiện ra).
        /// </summary>
        public List<IntentOption> DayOptions()
        {
            var list = new List<IntentOption>();
            PetData p = _pets.Current;
            if (p == null) return list;
            List<CropKind> fruits = FruitChoices();
            CropKind favFruit = BondRules.FavoriteFruit(p.Hidden);
            FarmData farm = _pets.Farm;
            int Order(CropKind c) => (c == favFruit ? 1000 : 0) + farm.Basket[(int)c];   // quả khoái trước, rồi quả nhiều nhất
            fruits.Sort((a, b) => Order(b).CompareTo(Order(a)));
            for (int i = 0; i < fruits.Count && i < 2; i++) Add(list, WishKind.Fruit, (int)fruits[i], fruits[i] == favFruit);
            var toys = new List<ToyKind>(_pets.Cosmetics?.Toys ?? new List<ToyKind>());
            ToyKind favToy = BondRules.FavoriteToy(p.Hidden);
            toys.Sort((a, b) => (b == favToy).CompareTo(a == favToy));
            for (int i = 0; i < toys.Count && i < 2; i++) Add(list, WishKind.Toy, (int)toys[i], toys[i] == favToy);
            Add(list, WishKind.Cuddle, -1, false);
            Add(list, WishKind.Bath, -1, false);
            Add(list, WishKind.Nap, -1, false);
            if (CanWalk != null && CanWalk()) Add(list, WishKind.Walk, -1, false);
            if ((CanTrick == null || CanTrick()) && BondRules.TrickCount(p.Bond) > 0) Add(list, WishKind.Trick, -1, false);
            if (TreasureLeft != null && TreasureLeft()) Add(list, WishKind.Treasure, -1, false);
            if (DishReady != null && DishReady())
            {
                bool known = p.Bond != null && p.Bond.DishKnown;
                Add(list, WishKind.Dish, known ? (int)BondRules.FavoriteDish(p.Hidden) : -1, known);
            }
            return list;
        }

        private static void Add(List<IntentOption> list, WishKind k, int value, bool favorite) =>
            list.Add(new IntentOption { Kind = (int)k, Value = value, Label = Label(k, value), Favorite = favorite });

        /// <summary>Cách làm (dòng gợi ý dưới bong bóng / trong sổ tay).</summary>
        public static string HowTo(WishState w)
        {
            if (w == null) return "";
            switch (w.Kind)
            {
                case WishKind.Fruit: return "chạm khay ăn trước nhà gỗ, chọn " + CropNames.Of((CropKind)w.Value);
                case WishKind.Toy: return "chơi " + ToyNames.Of((ToyKind)w.Value) + " với bé";
                case WishKind.Bath: return "chạm 2 lần vào hồ";
                case WishKind.Cuddle: return "xoa qua lại trên người bé";
                case WishKind.Walk: return "cổng vườn góc phải phía trước ▸ Đi dạo";
                case WishKind.Trick: return "sổ tay ▸ Trò ▸ Làm";
                case WishKind.Nap: return "chạm 2 lần vào chòi ngủ";
                case WishKind.Treasure: return "chạm ụ đất có dấu X";
                default: return "khay ăn ▸ nấu món / cho bé ăn món đã nấu";
            }
        }

        // ------------------------------------------------------------------ bảng DEV

        /// <summary>Bảng DEV: bé nghĩ ra mong muốn ngay (bỏ qua giờ chờ + trần ngày). Trả mong muốn mới hoặc null.</summary>
        public WishState WishNowForDebug(WishKind? kind = null)
        {
            BondData b = Bond;
            PetData p = _pets.Current;
            if (b == null || p == null) return null;
            DateTime now = _time.UtcNow;
            WishState w = kind.HasValue ? Make(kind.Value, p, now) : Pick(p, now);
            if (w == null) return null;
            b.Wish = w;
            _pets.Save();
            _bus.Publish(new WishChanged(w, false));
            return w;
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
                case CareKind.Bathe: Try(WishKind.Bath, -1); break;
                case CareKind.Sleep: Try(WishKind.Nap, -1); break;
                case CareKind.Pet:   // mỗi lượt vuốt được cộng vui là 1 nấc
                    WishState w = Current;
                    if (w == null || w.Kind != WishKind.Cuddle) return;
                    w.Progress++;
                    if (w.Progress >= _cfg.CuddleStrokes) Try(WishKind.Cuddle, -1);
                    break;
            }
        }

        /// <summary>Việc vừa làm có đúng điều bé mong không; đúng thì thưởng.</summary>
        private void Try(WishKind kind, int value)
        {
            WishState w = Current;
            if (w == null || w.Kind != kind) return;
            if (w.Value >= 0 && w.Value != value) return;   // Value < 0 = loại nào cũng được
            BondData b = Bond;
            b.Wish = null;
            b.WishesDone++;
            b.NextWishUtc = _time.UtcNow.AddMinutes(Gap());
            if (_pets.HasPet) _pets.Care(NeedType.Mood, _cfg.Mood);
            if (_cfg.Coins > 0) _wallet?.Add(_cfg.Coins, "hiểu ý bé");
            foreach (int m in _cfg.Milestones)
                if (b.WishesDone == m) MemoryLog.Record(_pets, _bus, _time.UtcNow, MemoryKind.Wishes, m, null, true);
            _pets.Save();
            _log?.Info("[PawAI] Hiểu ý bé: " + Text(w) + " (lần thứ " + b.WishesDone + ")");
            _bus.Publish(new BondMoment(BondSource.Wish, "hiểu ý bé"));
            _bus.Publish(new WishFulfilled(w.Kind, w.Value, _cfg.Coins, b.WishesDone));
            _bus.Publish(new WishChanged(null, false));
        }

        private void CountToday(BondData b)
        {
            string today = Today;
            if (b.WishDay != today)
            {
                b.WishDay = today;
                b.WishesToday = 0;
            }
            b.WishesToday++;
        }

        private double Gap() => _cfg.GapMinMinutes + _rng.NextDouble() * Math.Max(0f, _cfg.GapMaxMinutes - _cfg.GapMinMinutes);

        /// <summary>
        /// Chọn 1 điều làm được ngay, theo trọng số × tính cách. Có điều bé mong nhất hôm nay (Phase 14.5): điều đầu tiên trong ngày
        /// là nó (nếu làm được ngay), sau đó nó nặng gấp LeaningBoost lần.
        /// </summary>
        private WishState Pick(PetData p, DateTime now)
        {
            DayIntent lean = Leaning?.Invoke();
            int lk = lean != null && lean.Kind >= 0 && lean.Kind <= (int)WishKind.Dish ? lean.Kind : -1;
            if (lk >= 0 && MadeToday == 0 && Possible((WishKind)lk, p)) return Make((WishKind)lk, p, now, lean.Value);
            _kinds.Clear();
            _weights.Clear();
            float total = 0f;
            for (int i = 0; i < _cfg.Weights.Length && i <= (int)WishKind.Dish; i++)
            {
                var k = (WishKind)i;
                if (!Possible(k, p)) continue;
                float taste = BrainTaste != null ? BrainTaste(k) : Taste(p.Hidden?.Personality ?? Personality.Calm, k);
                float w = Math.Max(0f, _cfg.Weights[i]) * Math.Max(0f, taste);
                if (i == lk) w *= Math.Max(1f, _cfg.LeaningBoost);
                if (w <= 0f) continue;
                _kinds.Add(k);
                _weights.Add(w);
                total += w;
            }
            if (_kinds.Count == 0) return null;
            double roll = _rng.NextDouble() * total;
            for (int i = 0; i < _kinds.Count; i++)
            {
                roll -= _weights[i];
                if (roll < 0) return Make(_kinds[i], p, now, (int)_kinds[i] == lk ? lean.Value : -1);
            }
            WishKind last = _kinds[_kinds.Count - 1];
            return Make(last, p, now, (int)last == lk ? lean.Value : -1);
        }

        /// <summary>Điều này làm được ngay bây giờ không (để bé không đòi thứ không có).</summary>
        private bool Possible(WishKind k, PetData p)
        {
            switch (k)
            {
                case WishKind.Fruit: return FruitChoices().Count > 0;
                case WishKind.Toy: return _pets.Cosmetics != null && _pets.Cosmetics.Toys.Count > 0;
                case WishKind.Bath: return p.Needs.Hygiene < _cfg.BathBelowHygiene;
                case WishKind.Cuddle: return true;
                case WishKind.Walk: return CanWalk != null && CanWalk();
                case WishKind.Trick: return (CanTrick == null || CanTrick()) && BondRules.TrickCount(p.Bond) > 0;
                case WishKind.Nap: return p.Needs.Energy < _cfg.NapBelowEnergy;
                case WishKind.Treasure: return TreasureLeft != null && TreasureLeft();
                default: return DishReady != null && DishReady();
            }
        }

        /// <summary>Dựng 1 mong muốn; `preferred` = quả / đồ chơi / trò / món cụ thể bé mong nhất hôm nay (-1 = để luật chọn).</summary>
        private WishState Make(WishKind k, PetData p, DateTime now, int preferred = -1)
        {
            var w = new WishState { Kind = k, StartUtc = now, ExpireUtc = now.AddMinutes(_cfg.LastsMinutes) };
            switch (k)
            {
                case WishKind.Fruit:
                {
                    List<CropKind> fruits = FruitChoices();
                    CropKind fav = BondRules.FavoriteFruit(p.Hidden);
                    if (preferred >= 0 && fruits.Contains((CropKind)preferred))
                    {
                        w.Value = preferred;
                        break;
                    }
                    if (fruits.Count == 0) fruits.Add(fav);
                    w.Value = (int)(fruits.Contains(fav) && _rng.NextDouble() < 0.5 ? fav : fruits[_rng.Next(fruits.Count)]);
                    break;
                }
                case WishKind.Toy:
                {
                    List<ToyKind> toys = _pets.Cosmetics?.Toys ?? new List<ToyKind>();
                    ToyKind fav = BondRules.FavoriteToy(p.Hidden);
                    if (preferred >= 0 && toys.Contains((ToyKind)preferred))
                    {
                        w.Value = preferred;
                        break;
                    }
                    w.Value = (int)(toys.Contains(fav) && _rng.NextDouble() < 0.5 ? fav : toys.Count > 0 ? toys[_rng.Next(toys.Count)] : fav);
                    break;
                }
                case WishKind.Trick:
                {
                    var known = new List<TrickKind>();
                    foreach (TrickDef d in TrickBook.All)
                        if (BondRules.Knows(p.Bond, d.Kind)) known.Add(d.Kind);
                    w.Value = preferred >= 0 && known.Contains((TrickKind)preferred) ? preferred
                            : known.Count > 0 ? (int)known[_rng.Next(known.Count)] : (int)TrickKind.Sit;
                    break;
                }
                case WishKind.Dish:   // đã biết món khoái thì hay đòi đúng món đó
                    w.Value = preferred >= 0 ? preferred
                            : p.Bond != null && p.Bond.DishKnown && _rng.NextDouble() < 0.5 ? (int)BondRules.FavoriteDish(p.Hidden) : -1;
                    break;
                default:
                    w.Value = -1;
                    break;
            }
            return w;
        }

        private List<CropKind> FruitChoices()
        {
            var list = new List<CropKind>();
            FarmData f = _pets.Farm;
            if (f?.Basket == null) return list;
            for (int i = 0; i < 4 && i < f.Basket.Count; i++)
                if (f.Basket[i] > 0) list.Add((CropKind)i);
            return list;
        }

        /// <summary>Tính cách đổi độ hay đòi: hiếu động hay đòi chơi, lười hay đòi ngủ + ăn, tò mò hay đòi đi dạo / đào kho báu...</summary>
        public static float Taste(Personality p, WishKind k)
        {
            switch (p)
            {
                case Personality.Playful: return k == WishKind.Toy ? 2f : k == WishKind.Walk ? 1.5f : 1f;
                case Personality.Lazy: return k == WishKind.Nap ? 2.5f : k == WishKind.Fruit || k == WishKind.Dish ? 1.5f : k == WishKind.Walk ? 0.6f : 1f;
                case Personality.Curious: return k == WishKind.Walk || k == WishKind.Treasure ? 2f : 1f;
                case Personality.Shy: return k == WishKind.Cuddle ? 2.2f : 1f;
                case Personality.Proud: return k == WishKind.Trick ? 2.2f : k == WishKind.Bath ? 1.4f : 1f;
                case Personality.Fiery: return k == WishKind.Toy || k == WishKind.Walk ? 1.5f : 1f;
                case Personality.Calm: return k == WishKind.Bath || k == WishKind.Cuddle ? 1.5f : 1f;
                default: return 1f;
            }
        }
    }
}
