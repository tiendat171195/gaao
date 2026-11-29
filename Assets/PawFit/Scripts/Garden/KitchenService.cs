using System;
using System.Collections.Generic;
using PawFit.Core;
using PawFit.Pet;

namespace PawFit.Garden
{
    /// <summary>1 món nấu: tên, 2 quả cần, bé ăn được gì (no / vui / năng lượng + điểm tập Sức mạnh / Tốc độ).</summary>
    public sealed class DishDef
    {
        public DishKind Kind;
        public float Satiety, Mood, Energy;
        public float Strength, Speed;
        public string Effect;

        public string Name => DishBook.Name(Kind);
        public CropKind A => DishBook.First(Kind);
        public CropKind B => DishBook.Second(Kind);
    }

    /// <summary>Số liệu bếp — GDD G32 (chỉnh ở đây, không phải sửa code).</summary>
    public sealed class KitchenConfig
    {
        /// <summary>Hộp món chứa tối đa bấy nhiêu phần mỗi món.</summary>
        public int MaxPerDish = 5;

        /// <summary>
        /// 10 món (thứ tự DishKind). Mỗi món mạnh hơn cộng 2 quả ăn riêng ~1,2–1,4 lần, nhiều vui hơn: nấu cho bé là đáng công.
        /// </summary>
        public readonly DishDef[] Dishes =
        {
            new DishDef { Kind = DishKind.Smoothie, Satiety = 22f, Mood = 30f, Effect = "ngọt mát: bé vui hẳn" },
            new DishDef { Kind = DishKind.CarrotStew, Satiety = 45f, Energy = 22f, Mood = 6f, Effect = "no lâu + khỏe khoắn (+năng lượng)" },
            new DishDef { Kind = DishKind.BlueberryJam, Satiety = 18f, Mood = 22f, Speed = 4f, Effect = "bé nhanh nhẹn (tập Tốc độ)" },
            new DishDef { Kind = DishKind.PumpkinPie, Satiety = 70f, Mood = 12f, Strength = 6f, Effect = "no căng, bé khỏe mạnh (tập Sức mạnh)" },
            new DishDef { Kind = DishKind.BerrySalad, Satiety = 36f, Mood = 20f, Energy = 12f, Effect = "giòn ngọt: vui + khỏe" },
            new DishDef { Kind = DishKind.BerryTart, Satiety = 24f, Mood = 30f, Speed = 2f, Effect = "bé mê tít, vui hẳn" },
            new DishDef { Kind = DishKind.PumpkinSweet, Satiety = 52f, Mood = 24f, Strength = 2f, Effect = "ngọt bùi, no lâu" },
            new DishDef { Kind = DishKind.CarrotJuice, Satiety = 26f, Energy = 25f, Mood = 12f, Speed = 2f, Effect = "tỉnh táo hẳn (+năng lượng)" },
            new DishDef { Kind = DishKind.PumpkinSoup, Satiety = 62f, Energy = 16f, Mood = 8f, Strength = 3f, Effect = "ấm bụng, no lâu" },
            new DishDef { Kind = DishKind.PumpkinTart, Satiety = 52f, Mood = 22f, Strength = 2f, Speed = 2f, Effect = "no lâu, khỏe + nhanh nhẹn" },
        };
    }

    public enum CookResult { Ok = 0, MissingFruit = 1, BoxFull = 2 }

    /// <summary>Vừa nấu xong 1 món. New = món lần đầu nấu (vào sổ công thức).</summary>
    public readonly struct DishCooked
    {
        public readonly DishKind Kind;
        public readonly bool New;

        public DishCooked(DishKind kind, bool isNew)
        {
            Kind = kind;
            New = isNew;
        }
    }

    /// <summary>Bé vừa ăn 1 món bạn nấu (tình thân: món khoái; mong muốn; sổ kỷ niệm; nhật ký nghe sự kiện này).</summary>
    public readonly struct DishEaten
    {
        public readonly DishKind Kind;
        public DishEaten(DishKind kind) { Kind = kind; }
    }

    /// <summary>
    /// Bếp nhỏ ở giỏ quả (Phase 13.4, C# thuần): 2 quả trong giỏ → 1 món (4 loại quả = 10 cặp = 10 món, cặp nào cũng ra món),
    /// món cất vào hộp (tối đa MaxPerDish phần mỗi món), món nấu lần đầu vào sổ công thức. Cho bé ăn món = 1 lần cho ăn
    /// (nhiệm vụ ngày, điểm Chăm sóc) nhưng no + vui hơn quả, có món tập Sức mạnh / Tốc độ. Mỗi bé có 1 món khoái riêng.
    /// Hộp món + sổ công thức thuộc về người chơi (bé mất vẫn giữ, như vườn rau).
    /// </summary>
    public sealed class KitchenService
    {
        private readonly PetService _pets;
        private readonly CareActionService _care;
        private readonly EvolutionService _evo;
        private readonly EventBus _bus;
        private readonly KitchenConfig _cfg;
        private readonly ILog _log;

        public KitchenService(PetService pets, CareActionService care, EvolutionService evo, EventBus bus, KitchenConfig cfg = null, ILog log = null)
        {
            _pets = pets ?? throw new ArgumentNullException(nameof(pets));
            _care = care ?? throw new ArgumentNullException(nameof(care));
            _evo = evo ?? throw new ArgumentNullException(nameof(evo));
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
            _cfg = cfg ?? new KitchenConfig();
            _log = log;
        }

        public KitchenConfig Config => _cfg;

        public static IEnumerable<DishKind> Kinds
        {
            get
            {
                for (int i = 0; i < DishBook.Count; i++) yield return (DishKind)i;
            }
        }

        private FarmData Data
        {
            get
            {
                FarmData f = _pets.Farm;
                if (f == null) return null;
                while (f.Basket.Count < 4) f.Basket.Add(0);
                while (f.Dishes.Count < DishBook.Count) f.Dishes.Add(0);
                while (f.Cooked.Count < DishBook.Count) f.Cooked.Add(0);
                return f;
            }
        }

        public DishDef Def(DishKind d) => _cfg.Dishes[Math.Max(0, Math.Min(_cfg.Dishes.Length - 1, (int)d))];

        public int InBox(DishKind d) => Data?.Dishes[(int)d] ?? 0;

        public int BoxTotal
        {
            get
            {
                int n = 0;
                foreach (DishKind d in Kinds) n += InBox(d);
                return n;
            }
        }

        /// <summary>Món đã nấu ít nhất 1 lần (có trong sổ công thức).</summary>
        public bool Known(DishKind d) => (Data?.Cooked[(int)d] ?? 0) > 0;

        public int KnownCount
        {
            get
            {
                int n = 0;
                foreach (DishKind d in Kinds)
                    if (Known(d)) n++;
                return n;
            }
        }

        private int Fruit(CropKind k) => Data?.Basket[(int)k] ?? 0;

        /// <summary>Nấu được món từ 2 quả này không (giỏ đủ quả, hộp món đó chưa đầy).</summary>
        public bool CanCook(CropKind a, CropKind b, out string why)
        {
            why = null;
            if (Data == null) why = "chưa có vườn rau";
            else if (a == b ? Fruit(a) < 2 : Fruit(a) < 1 || Fruit(b) < 1) why = "giỏ chưa đủ quả";
            else if (InBox(DishBook.Of(a, b)) >= _cfg.MaxPerDish) why = "hộp món này đầy rồi, cho bé ăn bớt đã";
            return why == null;
        }

        /// <summary>Có nấu được món nào không (giỏ có ít nhất 2 quả + còn chỗ trong hộp).</summary>
        public bool CanCookAny
        {
            get
            {
                foreach (DishKind d in Kinds)
                    if (CanCook(DishBook.First(d), DishBook.Second(d), out _)) return true;
                return false;
            }
        }

        /// <summary>Nấu: lấy 2 quả trong giỏ, thêm 1 phần món vào hộp. Món lần đầu nấu thì vào sổ công thức.</summary>
        public CookResult Cook(CropKind a, CropKind b, out DishKind dish)
        {
            dish = DishBook.Of(a, b);
            if (!CanCook(a, b, out string why)) return why != null && why.StartsWith("hộp", StringComparison.Ordinal) ? CookResult.BoxFull : CookResult.MissingFruit;
            FarmData f = Data;
            f.Basket[(int)a]--;
            f.Basket[(int)b]--;
            f.Dishes[(int)dish]++;
            bool isNew = f.Cooked[(int)dish] == 0;
            f.Cooked[(int)dish]++;
            _pets.Save();
            _log?.Info("[PawFit] Nấu " + DishBook.Name(dish) + (isNew ? " (món mới!)" : "") + " · hộp còn " + f.Dishes[(int)dish]);
            _bus.Publish(new FarmChanged(-1));   // giỏ quả vơi đi
            _bus.Publish(new DishCooked(dish, isNew));
            return CookResult.Ok;
        }

        public bool CanServe(DishKind d, out string why)
        {
            why = null;
            if (InBox(d) <= 0) why = "hộp hết " + DishBook.Name(d) + " rồi";
            else if (!_pets.HasPet) why = "chưa có bé";
            else if (_pets.Current.IsSleeping) why = "bé đang ngủ";
            else if (_pets.Current.Needs.Satiety >= _care.FullSatiety) why = "bé no rồi";
            return why == null;
        }

        /// <summary>Cho bé ăn 1 phần món trong hộp (1 lần cho ăn). Bé không chịu ăn thì món vẫn còn.</summary>
        public CareResult Serve(DishKind d)
        {
            if (!CanServe(d, out _)) return CareResult.Refused;
            DishDef def = Def(d);
            TrainingAxis? main = def.Strength >= def.Speed && def.Strength > 0f ? TrainingAxis.Strength : def.Speed > 0f ? TrainingAxis.Speed : (TrainingAxis?)null;
            float mainPts = main == TrainingAxis.Strength ? def.Strength : main == TrainingAxis.Speed ? def.Speed : 0f;
            CareResult r = _care.FeedFruit(def.Satiety, def.Mood, def.Energy, main, mainPts, def.Name);
            if (r != CareResult.Ok) return r;
            if (main == TrainingAxis.Strength && def.Speed > 0f && _pets.HasPet && !HealthRules.IsIll(_pets.Current.Health.Stage))
                _evo.AddTraining(TrainingAxis.Speed, def.Speed);   // món có cả 2 kiểu tập
            Data.Dishes[(int)d]--;
            _pets.Save();
            _bus.Publish(new FarmChanged(-1));
            _bus.Publish(new DishEaten(d));
            return r;
        }

        // ------------------------------------------------------------------ bảng DEV

        /// <summary>Bảng DEV: mỗi món thêm `each` phần vào hộp (thử cho bé ăn / món khoái nhanh).</summary>
        public void AddDishesForDebug(int each)
        {
            FarmData f = Data;
            if (f == null) return;
            foreach (DishKind d in Kinds) f.Dishes[(int)d] = Math.Min(_cfg.MaxPerDish, f.Dishes[(int)d] + each);
            _pets.Save();
            _bus.Publish(new FarmChanged(-1));
        }
    }
}
