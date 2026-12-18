using System;
using System.Collections.Generic;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Garden
{
    /// <summary>Bé vừa ăn xong 1 bữa / vừa uống nước (EventBus, View + nhật ký dùng được).</summary>
    public readonly struct MealEaten
    {
        public readonly FoodKind Food;
        public readonly EatManner Style;
        public MealEaten(FoodKind food, EatManner style) { Food = food; Style = style; }
    }

    public readonly struct PondDrank
    {
        public readonly float ThirstBefore;
        public PondDrank(float before) { ThirstBefore = before; }
    }

    /// <summary>
    /// Bữa ăn từ từ + khát nước (Dat 16/12). C# thuần, không Unity:
    ///  * khay chòi ăn có 4 món (hạt, cá, táo, sữa), mỗi món no / vui / khát khác nhau; bé ốm thì khay đưa cháo;
    ///  * cách ăn theo tính háu ăn của bé (bộ não + tính cách DNA + đang đói): ăn vội (nhanh, vung vãi, lấm lem mặt) / vừa / từ tốn (chậm, nghỉ nhai, rửa mặt);
    ///  * khát tăng dần theo giờ (nắng thì nhanh, ngủ thì chậm), ăn hạt / cá khát thêm, sữa / quả đỡ khát; khát tới ngưỡng thì bé tự ra bờ hồ uống nước.
    /// Ăn quả vườn / món nấu / bánh: chỗ khác lo phần no / vui (FarmService, KitchenService, DecorLife), ở đây chỉ ghi bữa + khát.
    /// Quầy hàng 18/12: món khay phải mua (túi đồ = <see cref="Pantry"/>); mỗi bữa lấy 1 phần khỏi túi. Hết món + hết tiền + bé đói:
    /// khay vẫn đưa 1 bát cứu đói (hạt, bé ốm thì cháo), mỗi ngày có hạn.
    /// </summary>
    public sealed class MealService
    {
        private readonly PetService _pets;
        private readonly CareActionService _care;
        private readonly ITimeProvider _time;
        private readonly EventBus _bus;
        private readonly MealConfig _cfg;

        public MealService(PetService pets, CareActionService care, ITimeProvider time, EventBus bus, MealConfig cfg = null)
        {
            _pets = pets;
            _care = care;
            _time = time;
            _bus = bus;
            _cfg = cfg ?? new MealConfig();
        }

        public MealConfig Config => _cfg;

        /// <summary>Túi đồ (quầy hàng). null = khay miễn phí như trước (công cụ / test cũ).</summary>
        public IPantry Pantry { get; set; }

        /// <summary>Bữa vừa rồi là bát cứu đói (View nhắc "hết đồ ăn rồi, ra quầy mua nhé").</summary>
        public bool LastWasRation { get; private set; }

        /// <summary>Còn mấy phần món này trong túi (-1 = khay miễn phí, không đếm).</summary>
        public int Stock(FoodKind kind)
        {
            ShopGood? g = FoodBook.Of(kind).Good;
            return Pantry == null || !g.HasValue ? -1 : Pantry.Count(g.Value);
        }

        /// <summary>Khay có đưa được món này không (còn trong túi, hoặc khay miễn phí).</summary>
        public bool InStock(FoodKind kind) => Stock(kind) != 0;

        /// <summary>Túi hết sạch món khay bé ăn được lúc này (bé ốm: hết cháo; khỏe: hết cả 5 món).</summary>
        public bool TrayEmpty
        {
            get
            {
                if (Pantry == null) return false;
                if (IsIll) return !InStock(FoodKind.Porridge);
                foreach (FoodKind k in FoodBook.Tray)
                    if (InStock(k)) return false;
                return true;
            }
        }

        /// <summary>Lúc này khay phát được bát cứu đói (bé đói + túi hết + không đủ tiền mua).</summary>
        public bool RationReady => Pantry != null && _pets != null && _pets.HasPet && TrayEmpty && Pantry.RationReady(_pets.Current.Needs.Satiety, IsIll);

        /// <summary>Nắng gắt tới đâu 0..1 (bootstrap nối thời tiết). null = không tính.</summary>
        public Func<float> Heat { get; set; }

        /// <summary>DEV: ép cách ăn (null = theo tính bé).</summary>
        public EatManner? StyleOverride { get; set; }

        public MealData Data
        {
            get
            {
                if (_pets == null || !_pets.HasPet) return null;
                PetData p = _pets.Current;
                if (p.Meals == null) p.Meals = new MealData { UpdatedUtc = _time.UtcNow, LastDrinkUtc = _time.UtcNow };
                if (p.Meals.Counts == null) p.Meals.Counts = new List<int>();
                while (p.Meals.Counts.Count < FoodBook.Count) p.Meals.Counts.Add(0);
                return p.Meals;
            }
        }

        // ------------------------------------------------------------------ cách ăn

        /// <summary>Điểm háu ăn của bé lúc này 0..1.</summary>
        public float Greed
        {
            get
            {
                if (_pets == null || !_pets.HasPet) return 0.5f;
                PetData p = _pets.Current;
                return MealRules.Greed(BrainRules.Trait(p.Brain, TraitKind.Greedy), p.Hidden != null ? p.Hidden.Personality : Personality.Calm, p.Needs.Satiety, _cfg);
            }
        }

        public EatManner Style => StyleOverride ?? MealRules.StyleOf(Greed, _cfg);

        /// <summary>Kế hoạch bữa cho món này theo cách ăn của bé lúc này.</summary>
        public MealPlan PlanFor(FoodKind kind, Random rng) => MealRules.Plan(FoodBook.Of(kind), Style, rng ?? new Random(), _cfg);

        // ------------------------------------------------------------------ cho ăn

        /// <summary>Khay chòi ăn đưa món gì (bé ốm: luôn là cháo).</summary>
        public FoodKind TrayFood(FoodKind wanted) => IsIll ? FoodKind.Porridge : wanted;

        private bool IsIll => _pets != null && _pets.HasPet && HealthRules.IsIll(_pets.Current.Health.Stage);

        /// <summary>
        /// Cho ăn 1 món trên khay chòi ăn: no / vui / sức theo món (bé ốm: cháo, tính là 1 việc chăm kỹ). Đang ngủ / no rồi thì từ chối.
        /// Được thì ghi bữa + khát luôn (bữa trên màn hình kéo dài bao lâu không đổi luật).
        /// </summary>
        public CareResult FeedTray(FoodKind kind, out FoodKind served)
        {
            served = TrayFood(kind);
            LastWasRation = false;
            bool ration = false;
            float hungerBefore = _pets != null && _pets.HasPet ? _pets.Current.Needs.Satiety : 100f;
            if (Pantry != null && !InStock(served))
            {
                if (!RationReady) return CareResult.Refused;   // hết món này: View nhắc ra quầy mua
                ration = true;                                   // bát cứu đói: hạt (bé ốm: cháo), không lấy gì khỏi túi
                if (served != FoodKind.Porridge) served = FoodKind.Kibble;
            }
            CareResult r;
            if (served == FoodKind.Porridge || served == FoodKind.Kibble) r = _care.Feed();   // hạt = bữa chuẩn (như cho ăn cũ)
            else
            {
                FoodDef d = FoodBook.Of(served);
                r = _care.FeedMenu(d.Satiety, d.Mood, d.Energy, d.Name);
            }
            if (r != CareResult.Ok) return r;
            if (ration) LastWasRation = Pantry.TakeRation(hungerBefore, IsIll);   // tính lượt theo mức đói lúc xin ăn
            else if (Pantry != null && FoodBook.Of(served).Good is ShopGood g) Pantry.Take(g);
            Ate(served);
            return r;
        }

        /// <summary>Vì sao bé chưa ăn được lúc này ("đang ngủ", "no rồi"); null = ăn được.</summary>
        public string WhyNot()
        {
            if (_pets == null || !_pets.HasPet) return "chưa có bé";
            PetData p = _pets.Current;
            if (p.IsSleeping) return "đang ngủ";
            if (p.Needs.Satiety >= _care.FullSatiety) return "bé no rồi";
            return null;
        }

        /// <summary>Vì sao khay chưa đưa được món này: hết trong túi (null = đưa được, hoặc lý do ngủ / no ở <see cref="WhyNot()"/>).</summary>
        public string WhyNot(FoodKind kind)
        {
            string w = WhyNot();
            if (w != null) return w;
            FoodKind served = TrayFood(kind);
            if (InStock(served) || RationReady) return null;
            return "hết " + FoodBook.Of(served).Name.ToLowerInvariant() + " trong túi";
        }

        /// <summary>Ghi 1 bữa đã ăn (mọi nguồn): đếm món, khát thêm / bớt, ăn vội thì lấm lem mặt.</summary>
        public void Ate(FoodKind kind)
        {
            MealData d = Data;
            if (d == null) return;
            Update();
            FoodDef def = FoodBook.Of(kind);
            d.Counts[(int)kind]++;
            d.LastFood = (int)kind;
            d.Thirst = Clamp01(d.Thirst + def.Thirst);
            if (def.Thirst < -0.3f) d.LastDrinkUtc = _time.UtcNow;
            EatManner style = Style;
            if (style == EatManner.Gobble && _cfg.MessyHygiene > 0f)
            {
                PetNeeds n = _pets.Current.Needs;
                n.Set(NeedType.Hygiene, n.Hygiene - _cfg.MessyHygiene);
            }
            _pets.Save();
            _bus?.Publish(new MealEaten(kind, style));
        }

        public int Count(FoodKind k) => Data?.Counts[(int)k] ?? 0;

        // ------------------------------------------------------------------ khát nước

        public float Thirst
        {
            get
            {
                Update();
                return Data?.Thirst ?? 0f;
            }
        }

        /// <summary>Bé khát, cần ra hồ uống (đang ngủ thì chưa).</summary>
        public bool Thirsty
        {
            get
            {
                Update();
                MealData d = Data;
                return d != null && d.Thirst >= _cfg.ThirstyAt && !_pets.Current.IsSleeping;
            }
        }

        /// <summary>Tính khát tới bây giờ (tắt app lâu không dồn quá 12 giờ). Khát cháy họng lâu thì kém vui dần (không gây ốm).</summary>
        public void Update()
        {
            MealData d = Data;
            if (d == null) return;
            DateTime now = _time.UtcNow;
            if (now <= d.UpdatedUtc) return;
            double hours = Math.Min(12.0, (now - d.UpdatedUtc).TotalHours);
            d.UpdatedUtc = now;
            PetData p = _pets.Current;
            float before = d.Thirst;
            d.Thirst = Clamp01(d.Thirst + MealRules.ThirstGain(hours, p.IsSleeping, Heat?.Invoke() ?? 0f, _cfg));
            if (before >= 1f && d.Thirst >= 1f && p.Needs.Mood > _cfg.FloorMood)
                p.Needs.Set(NeedType.Mood, Math.Max(_cfg.FloorMood, p.Needs.Mood - (float)hours * _cfg.DryMoodPerHour));
        }

        /// <summary>Bé uống nước ở bờ hồ xong: hết khát, vui thêm chút.</summary>
        public void Drank()
        {
            MealData d = Data;
            if (d == null) return;
            Update();
            float before = d.Thirst;
            d.Thirst = 0f;
            d.LastDrinkUtc = _time.UtcNow;
            d.PondDrinks++;
            _pets.Care(NeedType.Mood, _cfg.DrinkMood);
            _pets.Save();
            _bus?.Publish(new PondDrank(before));
        }

        /// <summary>DEV: đặt mức khát.</summary>
        public void DebugThirst(float v)
        {
            MealData d = Data;
            if (d == null) return;
            d.Thirst = Clamp01(v);
            d.UpdatedUtc = _time.UtcNow;
        }

        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }
}
