using System;
using System.Collections.Generic;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Garden
{
    /// <summary>1 loại cây: lớn bao lâu, hái được mấy quả, giá gói hạt, bé ăn 1 quả thì được gì.</summary>
    public sealed class CropDef
    {
        public CropKind Kind;
        public string Name;

        /// <summary>Số giờ lớn tới lúc chín khi đất luôn ẩm. Đất khô thì gần như đứng lại (FarmConfig.DrySpeed).</summary>
        public float GrowHours;

        /// <summary>Số ngày lớn (1 / 3 / 5 / 7).</summary>
        public int Days => (int)Math.Round(GrowHours / 24f);

        /// <summary>Mỗi vụ sâu bò tới bấy nhiêu lần (rải đều lúc cây từ mầm tới gần chín).</summary>
        public int Pests;
        public int Yield;
        public int PackPrice;
        public int PackSeeds;

        /// <summary>Bé ăn 1 quả: cộng no / vui / năng lượng; có loại còn cho điểm tập (bé ốm thì không tập).</summary>
        public float Satiety, Mood, Energy;
        public TrainingAxis? Train;
        public float TrainPoints;

        /// <summary>Ăn 1 quả thì chỉ số chiến đấu (Máu, Công) tăng hẳn 1 bậc (EvolutionConfig: StatsConfig.TonicStep, có trần). Chỉ cây 7 ngày.</summary>
        public bool Tonic;

        /// <summary>Mô tả ngắn tác dụng (hiện ở quầy hạt giống / giỏ quả).</summary>
        public string Effect;
    }

    public sealed class FarmConfig
    {
        public int PlotCount = 3;

        /// <summary>
        /// 25/12 (Dat: "trồng cây lâu hơn, tùy cây, từ 1 3 5 7 ngày ... phải chăm tưới nước hơn"): đất ẩm cây lớn đúng tốc độ, đất khô chỉ còn
        /// DrySpeed (một phần tư) và lá rũ xuống. Không có tưới "nhanh gấp đôi" nữa nên cây 7 ngày không bao giờ chín sớm hơn 7 ngày.
        /// Mỗi lần tưới ẩm WaterHours giờ (gieo xong là tưới luôn): sáng, chiều, tối mỗi lúc 1 lần là đủ.
        /// </summary>
        public float DrySpeed = 0.25f;
        public float WaterHours = 8f;

        /// <summary>Đất còn ẩm dưới mức này (0..1 của WaterHours) thì tưới thêm được, không phải chờ khô hẳn.</summary>
        public float TopUpBelow = 0.5f;

        /// <summary>Khô bấy nhiêu giờ thì cây rũ hẳn (chỉ là hình: tưới là tươi lại, cây không chết).</summary>
        public float WiltHours = 6f;

        /// <summary>Mở vườn rau lần đầu được tặng (chỉ số = CropKind): đủ 4 loại để thấy cây 1, 3, 5, 7 ngày khác nhau.</summary>
        public int[] StarterSeeds = { 3, 2, 1, 1 };

        /// <summary>Giỏ quả chứa tối đa bấy nhiêu quả mỗi loại (đầy thì hái tiếp không vào giỏ được).</summary>
        public int BasketMaxPerKind = 30;

        /// <summary>Có sâu thì cây lớn chậm còn bấy nhiêu, tới khi bé bắt. Sâu tới lần đầu / lần cuối trong khoảng này của đời cây (0..1).</summary>
        public float PestSlow = 0.5f;
        public float PestFrom = 0.2f, PestTo = 0.88f;

        /// <summary>Luật lớn hiện tại (FarmData.GrowRules) + số giờ lớn của từng loại ở luật 0 (trước 24/12) và luật 1 (24/12), chỉ số = CropKind:
        /// đổi luống đang lớn trong file lưu cũ sang luật mới, giữ nguyên phần đã lớn.</summary>
        public const int Rules = 2;
        public readonly float[][] OldGrowHours = { new[] { 1.5f, 3f, 6f, 10f }, new[] { 8f, 14f, 24f, 36f } };

        /// <summary>Hai luật cũ: đất ẩm lớn nhanh gấp đôi.</summary>
        public const float OldWaterSpeed = 2f;

        public readonly CropDef[] Crops =
        {
            new CropDef
            {
                Kind = CropKind.Strawberry, Name = CropNames.Of(CropKind.Strawberry), GrowHours = 24f, Pests = 1, Yield = 4, PackPrice = 30, PackSeeds = 3,
                Satiety = 10f, Mood = 12f, Effect = "ngọt lịm: bé vui hẳn",
            },
            new CropDef
            {
                Kind = CropKind.Carrot, Name = CropNames.Of(CropKind.Carrot), GrowHours = 72f, Pests = 3, Yield = 6, PackPrice = 60, PackSeeds = 3,
                Satiety = 15f, Energy = 12f, Mood = 3f, Effect = "giòn rụm: bé khỏe khoắn (+năng lượng)",
            },
            new CropDef
            {
                Kind = CropKind.Blueberry, Name = CropNames.Of(CropKind.Blueberry), GrowHours = 120f, Pests = 5, Yield = 8, PackPrice = 75, PackSeeds = 3,
                Satiety = 8f, Mood = 6f, Train = TrainingAxis.Speed, TrainPoints = 2f, Effect = "bé nhanh nhẹn (tập Tốc độ)",
            },
            new CropDef
            {
                Kind = CropKind.Pumpkin, Name = CropNames.Of(CropKind.Pumpkin), GrowHours = 168f, Pests = 7, Yield = 3, PackPrice = 85, PackSeeds = 2,
                Satiety = 30f, Mood = 5f, Train = TrainingAxis.Strength, TrainPoints = 3f, Tonic = true, Effect = "no lâu, tăng hẳn 1% Máu và Công",
            },
        };
    }

    /// <summary>
    /// Luống đất đang ở giai đoạn nào (View dựng hình theo đây). 25/12 (Dat: "cho thấy rõ quá trình lớn lên của cây"): 7 dáng khác hẳn nhau:
    /// hạt → mầm → cây con → cây lớn → ra hoa → quả non → chín.
    /// </summary>
    public enum PlotStage { Empty = 0, Seeded = 1, Sprout = 2, Young = 3, Growing = 4, Bloom = 5, Fruiting = 6, Ripe = 7 }

    /// <summary>Mốc + tên từng giai đoạn của cây (dùng chung: luật, hình, thẻ tình trạng luống).</summary>
    public static class CropStages
    {
        /// <summary>Cây lớn tới bấy nhiêu phần (0..1) thì sang giai đoạn này; chỉ số = PlotStage.</summary>
        private static readonly float[] From = { 0f, 0f, 0.08f, 0.22f, 0.4f, 0.58f, 0.78f, 1f };

        public const int Count = 7;

        public static PlotStage At(float k)
        {
            if (k >= 1f - 1e-6f) return PlotStage.Ripe;
            int s = (int)PlotStage.Seeded;
            while (s + 1 < (int)PlotStage.Ripe && k >= From[s + 1]) s++;
            return (PlotStage)s;
        }

        public static float Start(PlotStage s) => From[(int)s];

        /// <summary>0..1: đi được bao nhiêu phần của riêng giai đoạn này.</summary>
        public static float Within(PlotStage s, float k)
        {
            if (s <= PlotStage.Empty || s >= PlotStage.Ripe) return 1f;
            float a = From[(int)s], b = From[(int)s + 1];
            return Math.Max(0f, Math.Min(1f, (k - a) / (b - a)));
        }

        /// <summary>Cỡ cây so với cây trưởng thành: to dần liền mạch từ cây con tới lúc ra hoa.</summary>
        public static float Size(PlotStage s, float k)
        {
            float t = Within(s, k);
            switch (s)
            {
                case PlotStage.Sprout: return 0.6f + 0.35f * t;   // mầm 2 lá là model riêng, tự nó đã nhỏ
                case PlotStage.Young: return 0.58f + 0.12f * t;
                case PlotStage.Growing: return 0.7f + 0.17f * t;
                case PlotStage.Bloom: return 0.87f + 0.13f * t;
                default: return 1f;
            }
        }

        public static string Name(CropKind kind, PlotStage s)
        {
            switch (s)
            {
                case PlotStage.Seeded: return "hạt đang nảy mầm";
                case PlotStage.Sprout: return "mầm non";
                case PlotStage.Young: return "cây con";
                case PlotStage.Growing: return "cây lớn";
                case PlotStage.Bloom: return kind == CropKind.Carrot ? "lá xum xuê" : "đang ra hoa";
                case PlotStage.Fruiting: return kind == CropKind.Carrot ? "củ đang to" : "quả non";
                case PlotStage.Ripe: return "chín rồi";
                default: return "trống";
            }
        }
    }

    /// <summary>Nhờ bé làm việc vườn: đang ra làm / đang bận, xong sẽ ra / đang ngủ / không nhờ được (chưa có bé, bé ốm).</summary>
    public enum PetHelp { Nobody = 0, Going = 1, Later = 2, Asleep = 3, Ill = 4 }

    public enum FarmResult { Ok = 0, BadPlot = 1, NotEmpty = 2, NoSeed = 3, Empty = 4, NotRipe = 5, AlreadyWet = 6, Ripe = 7, NotEnoughCoins = 8, BasketFull = 9 }

    /// <summary>Vườn rau vừa đổi (gieo / tưới / hái / mua hạt / ăn quả). Plot = luống vừa đổi, -1 = hạt / giỏ quả.</summary>
    public readonly struct FarmChanged
    {
        public readonly int Plot;
        public FarmChanged(int plot) { Plot = plot; }
    }

    /// <summary>Bạn vừa nhờ bé 1 việc ở vườn rau (hướng dẫn người mới: chọn hạt xong là chờ bé gieo).</summary>
    public readonly struct FarmOrdered
    {
        public readonly int Plot;
        public readonly FarmJob Job;

        public FarmOrdered(int plot, FarmJob job)
        {
            Plot = plot;
            Job = job;
        }
    }

    /// <summary>Vừa gieo 1 hạt (hướng dẫn người mới chờ việc này, Phase 23).</summary>
    public readonly struct CropPlanted
    {
        public readonly int Plot;
        public readonly CropKind Kind;

        public CropPlanted(int plot, CropKind kind)
        {
            Plot = plot;
            Kind = kind;
        }
    }

    /// <summary>Bé vừa ăn 1 quả trong giỏ (tình thân: món khoái, sổ kỷ niệm "quả đầu tiên" nghe sự kiện này).</summary>
    public readonly struct FruitEaten
    {
        public readonly CropKind Kind;
        public FruitEaten(CropKind kind) { Kind = kind; }
    }

    /// <summary>Vừa hái 1 luống: được `Count` quả `Kind` vào giỏ.</summary>
    public readonly struct CropHarvested
    {
        public readonly CropKind Kind;
        public readonly int Count;

        public CropHarvested(CropKind kind, int count)
        {
            Kind = kind;
            Count = count;
        }
    }

    /// <summary>
    /// Vườn rau (Phase 10.2, C# thuần): gieo hạt vào luống, cây lớn theo giờ thật (cả lúc tắt app) trong 1 / 3 / 5 / 7 ngày nếu đất luôn ẩm (mỗi lần
    /// tưới ẩm 8 giờ), đất khô thì gần như đứng lại; giữa chừng sâu bò tới, chừng mỗi ngày 1 con (bé rình rồi vồ), chín thì hái vào giỏ quả cạnh khay ăn;
    /// bé ăn quả thì được no + tác dụng riêng của từng loại (dâu tây: vui, cà rốt: năng lượng, việt quất: tập Tốc độ, bí ngô: tăng hẳn Máu + Công). Hạt mua ở quầy hàng,
    /// săn quái cũng rơi hạt (Phase 10.3). Không có héo / chết cây: để lâu quả vẫn chờ bạn hái.
    /// Lớn = tính lại từ mốc thời gian đã lưu nên không cần lưu mỗi giây; giờ máy lùi thì cây đứng yên (không tụt).
    /// </summary>
    public sealed class FarmService : ISeedBag
    {
        private readonly PetService _pets;
        private readonly CareActionService _care;
        private readonly ITimeProvider _time;
        private readonly EventBus _bus;
        private ICoinWallet _wallet;
        private readonly FarmConfig _cfg;
        private readonly ILog _log;

        public FarmService(PetService pets, CareActionService care, ITimeProvider time, EventBus bus, ICoinWallet wallet = null,
                           FarmConfig cfg = null, ILog log = null)
        {
            _pets = pets ?? throw new ArgumentNullException(nameof(pets));
            _care = care ?? throw new ArgumentNullException(nameof(care));
            _time = time ?? throw new ArgumentNullException(nameof(time));
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
            _wallet = wallet;
            _cfg = cfg ?? new FarmConfig();
            _log = log ?? NullLog.Instance;
        }

        public FarmConfig Config => _cfg;

        // ------------------------------------------------------------------ việc bé làm lúc bạn vắng (2/1, GDD G107)

        /// <summary>Ví Coin để mua hạt (App gắn sau: vườn rau dựng trước khi nạp file để tính các việc bé làm lúc vắng).</summary>
        public ICoinWallet Wallet { get => _wallet; set => _wallet = value; }

        private DateTime? _asOf;      // đang chạy lại chuyện đã qua: "bây giờ" là lúc đó
        private List<Action> _held;   // tin báo giữ lại tới khi chạy xong (kẻo nơi khác tính cây lớn vượt qua các việc còn lại)
        private bool _quiet;          // chỉ đoán trước: không lưu, không báo ai

        private DateTime Now => _asOf ?? _time.UtcNow;

        /// <summary>Làm 1 việc như thể đang là lúc `utc` (việc bé làm xong lúc bạn vắng: cây lớn, đất khô đúng từ lúc đó).</summary>
        public T At<T>(DateTime utc, Func<T> work)
        {
            DateTime? was = _asOf;
            _asOf = utc;
            try { return work(); }
            finally { _asOf = was; }
        }

        /// <summary>Giữ các tin báo lại; <see cref="Release"/> thì báo hết theo đúng thứ tự.</summary>
        public void Hold() => _held = _held ?? new List<Action>();

        public void Release()
        {
            List<Action> held = _held;
            _held = null;
            if (held == null) return;
            foreach (Action a in held) a();
        }

        private void Publish<T>(T e)
        {
            if (_quiet) return;
            if (_held != null) _held.Add(() => _bus.Publish(e));
            else _bus.Publish(e);
        }

        /// <summary>
        /// Luống chín sớm nhất nếu bé làm xong các việc này đúng giờ (thông báo "quả chín" lúc bạn thoát game mà bé còn việc gieo / tưới). Chạy trên bản sao:
        /// vườn thật không đổi.
        /// </summary>
        public DateTime? NextRipeAfter(IReadOnlyList<AwayJob> jobs)
        {
            FarmData f = Data;
            if (f == null || jobs == null || jobs.Count == 0) return NextRipeUtc;
            List<PlotState> plots = f.Plots;
            List<int> seeds = f.Seeds, basket = f.Basket;
            List<FarmOrder> orders = f.Orders;
            int harvests = f.Harvests;
            DateTime last = Now;
            _quiet = true;
            try
            {
                f.Plots = plots.ConvertAll(p => p.Clone());
                f.Seeds = new List<int>(seeds);
                f.Basket = new List<int>(basket);
                f.Orders = orders.ConvertAll(o => o.Clone());
                foreach (AwayJob j in jobs)
                {
                    FarmOrder o = OrderAt(j.Plot, j.Job);
                    if (o == null) continue;
                    last = j.DoneUtc;
                    At(last, () => Fits(o) ? Do(o, out _) : FarmResult.Empty);
                }
                return At(last, () => NextRipeUtc);
            }
            finally
            {
                f.Plots = plots;
                f.Seeds = seeds;
                f.Basket = basket;
                f.Orders = orders;
                f.Harvests = harvests;
                _quiet = false;
            }
        }

        public int PlotCount => _cfg.PlotCount;
        public static readonly CropKind[] Kinds = (CropKind[])Enum.GetValues(typeof(CropKind));

        public CropDef Def(CropKind kind)
        {
            foreach (CropDef d in _cfg.Crops)
                if (d.Kind == kind) return d;
            throw new ArgumentOutOfRangeException(nameof(kind), kind, "Chưa có thông số loại cây này");
        }

        /// <summary>Dữ liệu vườn rau (đủ số luống, đủ ô hạt / giỏ; lần đầu tặng gói hạt khởi đầu).</summary>
        private FarmData Data
        {
            get
            {
                FarmData f = _pets.Farm;
                if (f == null) return null;
                while (f.Plots.Count < _cfg.PlotCount) f.Plots.Add(new PlotState());
                int kinds = Kinds.Length;
                while (f.Seeds.Count < kinds) f.Seeds.Add(0);
                while (f.Basket.Count < kinds) f.Basket.Add(0);
                if (!f.StarterGiven)
                {
                    f.StarterGiven = true;
                    for (int i = 0; i < kinds && i < _cfg.StarterSeeds.Length; i++) f.Seeds[i] += Math.Max(0, _cfg.StarterSeeds[i]);
                    _pets.Save();
                }
                if (f.GrowRules < FarmConfig.Rules) Upgrade(f);
                return f;
            }
        }

        /// <summary>
        /// File lưu theo luật cũ: tính nốt phần lớn theo số giờ cũ rồi đổi sang số giờ mới (cây chín vẫn chín, lớn nửa chừng vẫn nửa chừng), tưới sẵn 1 lượt.
        /// Vườn cũ chưa từng có hạt cây 5 / 7 ngày thì tặng mỗi loại 1 hạt như túi mở đầu mới.
        /// </summary>
        private void Upgrade(FarmData f)
        {
            float[] was = _cfg.OldGrowHours[Math.Max(0, Math.Min(_cfg.OldGrowHours.Length - 1, f.GrowRules))];
            bool fresh = f.Harvests == 0 && !f.Plots.Exists(p => p.Planted) && f.Seeds[(int)CropKind.Blueberry] > 0;   // vườn vừa tạo: túi mở đầu đã đủ
            f.GrowRules = FarmConfig.Rules;
            if (!fresh)
                foreach (CropKind k in new[] { CropKind.Blueberry, CropKind.Pumpkin })
                    if (f.Seeds[(int)k] <= 0) f.Seeds[(int)k] = 1;
            DateTime now = Now;
            foreach (PlotState p in f.Plots)
            {
                if (!p.Planted || (int)p.Crop >= was.Length) continue;
                double old = was[(int)p.Crop], dt = Math.Max(0.0, (now - p.UpdatedUtc).TotalHours);
                double wet = Math.Max(0.0, Math.Min(dt, (p.WetUntilUtc - p.UpdatedUtc).TotalHours));
                double k = Math.Min(1.0, (p.GrownHours + (dt + wet * (FarmConfig.OldWaterSpeed - 1f)) * (p.Pest ? _cfg.PestSlow : 1.0)) / old);
                CropDef d = Def(p.Crop);
                p.GrownHours = k * d.GrowHours;
                if (now > p.UpdatedUtc) p.UpdatedUtc = now;
                p.WetUntilUtc = now.AddHours(_cfg.WaterHours);
                p.PestsCome = 0;
                while (p.PestsCome < d.Pests && PestPoint(p, d, p.PestsCome) <= k) p.PestsCome++;   // các lần sâu đã qua thì thôi
            }
            _pets.Save();
        }

        public int Seeds(CropKind kind) => Data?.Seeds[(int)kind] ?? 0;
        public int InBasket(CropKind kind) => Data?.Basket[(int)kind] ?? 0;

        public int SeedTotal
        {
            get
            {
                int n = 0;
                foreach (CropKind k in Kinds) n += Seeds(k);
                return n;
            }
        }

        public int BasketTotal
        {
            get
            {
                int n = 0;
                foreach (CropKind k in Kinds) n += InBasket(k);
                return n;
            }
        }

        // ------------------------------------------------------------------ luống đất

        /// <summary>Luống thứ i, đã tính lớn tới bây giờ. null nếu sai số luống / chưa nạp file lưu.</summary>
        public PlotState Plot(int i)
        {
            FarmData f = Data;
            if (f == null || i < 0 || i >= _cfg.PlotCount) return null;
            PlotState p = f.Plots[i];
            Grow(p, Now);
            return p;
        }

        public bool IsRipe(int i)
        {
            PlotState p = Plot(i);
            return p != null && p.Planted && p.GrownHours >= Def(p.Crop).GrowHours - 1e-6;
        }

        public bool IsWet(int i)
        {
            PlotState p = Plot(i);
            return p != null && p.Planted && !IsRipe(i) && p.WetUntilUtc > Now;
        }

        /// <summary>0..1: đất còn ẩm bao nhiêu (1 = vừa tưới). Luống trống / chín = 0.</summary>
        public float Moisture01(int i)
        {
            PlotState p = Plot(i);
            if (p == null || !p.Planted || IsRipe(i)) return 0f;
            return (float)Math.Max(0.0, Math.Min(1.0, (p.WetUntilUtc - Now).TotalHours / Math.Max(0.01, _cfg.WaterHours)));
        }

        /// <summary>0..1: cây khát tới mức nào (0 = đất còn ẩm, 1 = rũ hẳn). Chỉ để vẽ lá rũ.</summary>
        public float Wilt01(int i)
        {
            PlotState p = Plot(i);
            if (p == null || !p.Planted || IsRipe(i)) return 0f;
            return (float)Math.Max(0.0, Math.Min(1.0, (Now - p.WetUntilUtc).TotalHours / Math.Max(0.01, _cfg.WiltHours)));
        }

        /// <summary>Tưới được không: đang lớn và đất đã vơi ẩm quá nửa.</summary>
        public bool CanWater(int i)
        {
            PlotState p = Plot(i);
            return p != null && p.Planted && !IsRipe(i) && Moisture01(i) < _cfg.TopUpBelow;
        }

        /// <summary>Còn bao lâu nữa chín nếu từ giờ luôn giữ đất ẩm và bắt hết sâu (số nói với người chơi). null = luống trống.</summary>
        public TimeSpan? TendedLeft(int i)
        {
            PlotState p = Plot(i);
            if (p == null || !p.Planted) return null;
            return TimeSpan.FromHours(Math.Max(0.0, Def(p.Crop).GrowHours - p.GrownHours));
        }

        /// <summary>0..1: cây lớn được bao nhiêu phần.</summary>
        public float Progress01(int i)
        {
            PlotState p = Plot(i);
            if (p == null || !p.Planted) return 0f;
            return (float)Math.Min(1.0, p.GrownHours / Math.Max(1e-6, Def(p.Crop).GrowHours));
        }

        public PlotStage Stage(int i)
        {
            PlotState p = Plot(i);
            if (p == null || !p.Planted) return PlotStage.Empty;
            return CropStages.At(Progress01(i));
        }

        public bool AnyRipe
        {
            get
            {
                for (int i = 0; i < _cfg.PlotCount; i++)
                    if (IsRipe(i)) return true;
                return false;
            }
        }

        /// <summary>
        /// Lúc luống này chín (UTC) nếu không tưới thêm: hết ẩm thì lớn chậm hẳn, đang có sâu thì chậm nữa. null = luống trống.
        /// `newPests` = tính cả các lần sâu sắp tới mà không ai bắt (đúng lúc chín thật khi tắt app: dùng hẹn thông báo).
        /// </summary>
        public DateTime? RipeAtUtc(int i, bool newPests = false)
        {
            PlotState p = Plot(i);
            if (p == null || !p.Planted) return null;
            DateTime now = Now;
            var s = new Growth { Grown = p.GrownHours, Pest = p.Pest, Come = p.PestsCome };
            return now.AddHours(Run(p, ref s, now, double.PositiveInfinity, newPests));
        }

        /// <summary>Còn bao lâu nữa luống này chín (theo giờ của game). null = luống trống.</summary>
        public TimeSpan? TimeToRipe(int i)
        {
            DateTime? at = RipeAtUtc(i);
            if (!at.HasValue) return null;
            TimeSpan left = at.Value - Now;
            return left < TimeSpan.Zero ? TimeSpan.Zero : left;
        }

        /// <summary>Luống chín sớm nhất trong số luống đang lớn (để hẹn thông báo "quả chín rồi"). null = không có luống nào đang lớn.</summary>
        public DateTime? NextRipeUtc
        {
            get
            {
                DateTime? best = null;
                for (int i = 0; i < _cfg.PlotCount; i++)
                {
                    if (IsRipe(i)) continue;
                    DateTime? t = RipeAtUtc(i, true);
                    if (t.HasValue && (!best.HasValue || t.Value < best.Value)) best = t;
                }
                return best;
            }
        }

        /// <summary>Gieo 1 hạt vào luống trống.</summary>
        /// <param name="wet">Đất ẩm sẵn WaterHours giờ. Bé gieo thì false: gieo xong bé ra ao múc nước về tưới.</param>
        public FarmResult Plant(int i, CropKind kind, bool wet = true)
        {
            PlotState p = Plot(i);
            if (p == null) return FarmResult.BadPlot;
            if (p.Planted) return FarmResult.NotEmpty;
            FarmData f = Data;
            if (f.Seeds[(int)kind] <= 0) return FarmResult.NoSeed;
            DateTime now = Now;
            f.Seeds[(int)kind]--;
            p.Planted = true;
            p.Pest = false;
            p.PestsCome = 0;
            p.PestSeed = (int)(now.Ticks / TimeSpan.TicksPerSecond % 100000) * 7 + i;
            p.Crop = kind;
            p.GrownHours = 0;
            p.UpdatedUtc = now;
            p.WetUntilUtc = wet ? now.AddHours(_cfg.WaterHours) : p.WetUntilUtc > now ? p.WetUntilUtc : now;   // vừa mưa thì đất vẫn ẩm
            Changed(i, "gieo " + Def(kind).Name + " ở luống " + (i + 1));
            Publish(new CropPlanted(i, kind));
            return FarmResult.Ok;
        }

        /// <summary>Tưới luống đang lớn mà đất đã vơi ẩm quá nửa: ẩm đầy lại WaterHours giờ.</summary>
        /// <param name="byPet">Bé tự ý đi tưới, bạn không nhờ (không tính vào nhiệm vụ của người chơi).</param>
        public FarmResult Water(int i, bool byPet = false)
        {
            PlotState p = Plot(i);
            if (p == null) return FarmResult.BadPlot;
            if (!p.Planted) return FarmResult.Empty;
            if (IsRipe(i)) return FarmResult.Ripe;
            DateTime now = Now;
            if (!CanWater(i)) return FarmResult.AlreadyWet;
            p.WetUntilUtc = now.AddHours(_cfg.WaterHours);
            Changed(i, "tưới luống " + (i + 1));
            if (!byPet) Publish(new CropWatered(i));
            return FarmResult.Ok;
        }

        /// <summary>
        /// Mưa tưới cả vườn (Phase 13.3): luống đang lớn ẩm tới `until`. Luống còn ẩm gần tới đó (thiếu dưới 15 phút) thì để nguyên
        /// (mưa liên tục không phải lưu file mỗi giây). Trả số luống vừa được tưới.
        /// </summary>
        public int WaterAllUntil(DateTime until, string reason)
        {
            if (Data == null) return 0;
            int n = 0;
            for (int i = 0; i < _cfg.PlotCount; i++)
            {
                PlotState p = Plot(i);   // tính lớn tới bây giờ trước khi đổi giờ ẩm
                if (p == null || !p.Planted || IsRipe(i) || p.WetUntilUtc >= until.AddMinutes(-15)) continue;
                p.WetUntilUtc = until;
                n++;
            }
            if (n > 0) Changed(-1, reason);
            return n;
        }

        /// <summary>Hái luống đã chín: quả vào giỏ (giỏ có trần mỗi loại), luống trống lại để gieo tiếp.</summary>
        public FarmResult Harvest(int i, out int count)
        {
            count = 0;
            PlotState p = Plot(i);
            if (p == null) return FarmResult.BadPlot;
            if (!p.Planted) return FarmResult.Empty;
            if (!IsRipe(i)) return FarmResult.NotRipe;
            FarmData f = Data;
            int k = (int)p.Crop;
            if (f.Basket[k] >= _cfg.BasketMaxPerKind) return FarmResult.BasketFull;
            CropDef def = Def(p.Crop);
            count = Math.Min(def.Yield, _cfg.BasketMaxPerKind - f.Basket[k]);
            f.Basket[k] += count;
            f.Harvests++;
            p.Planted = false;
            p.Pest = false;
            p.PestsCome = 0;
            p.GrownHours = 0;
            Changed(i, "hái " + count + " " + def.Name + " ở luống " + (i + 1));
            Publish(new CropHarvested(def.Kind, count));
            return FarmResult.Ok;
        }

        // ------------------------------------------------------------------ việc nhờ bé (28/12)

        /// <summary>Việc bạn đã nhờ mà bé chưa làm xong, theo thứ tự nhờ.</summary>
        public IReadOnlyList<FarmOrder> Orders => Data?.Orders ?? (IReadOnlyList<FarmOrder>)Array.Empty<FarmOrder>();

        /// <summary>Việc đang chờ ở luống i (null = không có).</summary>
        public FarmOrder OrderAt(int i, FarmJob job)
        {
            foreach (FarmOrder o in Orders)
                if (o.Plot == i && o.Job == job) return o;
            return null;
        }

        public bool HasOrder(int i)
        {
            foreach (FarmOrder o in Orders)
                if (o.Plot == i) return true;
            return false;
        }

        /// <summary>Hạt còn chọn được: đã trừ các luống đang chờ bé ra gieo.</summary>
        public int SeedsFree(CropKind kind)
        {
            int n = Seeds(kind);
            foreach (FarmOrder o in Orders)
                if (o.Job == FarmJob.Sow && o.Crop == kind) n--;
            return Math.Max(0, n);
        }

        /// <summary>Nhờ bé 1 việc. false = luống đó đang không cần việc này, hoặc đã nhờ rồi.</summary>
        public bool Order(int plot, FarmJob job, CropKind crop = CropKind.Strawberry, bool auto = false)
        {
            FarmData f = Data;
            if (f == null || OrderAt(plot, job) != null) return false;
            if (job == FarmJob.Sow && SeedsFree(crop) <= 0) return false;
            var o = new FarmOrder { Plot = plot, Job = job, Crop = crop, Auto = auto };
            if (!Fits(o)) return false;
            f.Orders.Add(o);
            _pets.Save();
            if (!auto) Publish(new FarmOrdered(plot, job));
            return true;
        }

        /// <summary>Việc này lúc này còn làm được không (mưa tưới hộ rồi, sâu đã đi, giỏ đầy... thì thôi).</summary>
        public bool Fits(FarmOrder o)
        {
            PlotState p = Plot(o.Plot);
            if (p == null) return false;
            switch (o.Job)
            {
                case FarmJob.Sow: return !p.Planted && Seeds(o.Crop) > 0;
                case FarmJob.Bug: return HasPest(o.Plot);
                case FarmJob.Water: return CanWater(o.Plot) && !(o.Auto && IsWet(o.Plot));   // bé tự đi tưới sau khi gieo: trời mưa ướt rồi thì thôi
                default: return IsRipe(o.Plot) && !BasketFull(p.Crop);
            }
        }

        /// <summary>Việc luống đã trồng đang cần nhất mà bạn chưa nhờ: bắt sâu, hái, tưới. null = không cần gì (hoặc đã nhờ hết).</summary>
        public FarmJob? NeedOf(int i)
        {
            if (HasPest(i) && OrderAt(i, FarmJob.Bug) == null) return FarmJob.Bug;
            if (IsRipe(i)) return OrderAt(i, FarmJob.Harvest) == null ? FarmJob.Harvest : (FarmJob?)null;
            return CanWater(i) && OrderAt(i, FarmJob.Water) == null ? FarmJob.Water : (FarmJob?)null;
        }

        public bool BasketFull(CropKind kind) => InBasket(kind) >= _cfg.BasketMaxPerKind;

        /// <summary>Việc tiếp theo bé nên làm (bỏ luôn các việc không còn cần). `job` = chỉ hỏi loại việc này. null = hết việc.</summary>
        public FarmOrder NextOrder(FarmJob? job = null)
        {
            FarmData f = Data;
            if (f == null || f.Orders.Count == 0) return null;
            if (f.Orders.RemoveAll(o => o == null || !Fits(o)) > 0) _pets.Save();
            foreach (FarmOrder o in f.Orders)
                if (job == null || o.Job == job.Value) return o;
            return null;
        }

        /// <summary>Bé làm xong việc này (tới đúng lúc hạt rơi / sâu trúng vồ / nước đổ / quả vào lá): đổi vườn rau thật, bỏ khỏi danh sách.</summary>
        public FarmResult Do(FarmOrder o, out int count)
        {
            count = 0;
            if (o == null) return FarmResult.BadPlot;
            Data?.Orders.Remove(o);
            switch (o.Job)
            {
                case FarmJob.Sow:
                {
                    FarmResult r = Plant(o.Plot, o.Crop, wet: false);
                    if (r == FarmResult.Ok) Order(o.Plot, FarmJob.Water, auto: true);   // gieo xong bé đi múc nước tưới luống này
                    return r;
                }
                case FarmJob.Bug: return CatchPest(o.Plot);
                case FarmJob.Water: return Water(o.Plot, o.Auto);
                default: return Harvest(o.Plot, out count);
            }
        }

        // ------------------------------------------------------------------ sâu (16/12)

        public bool HasPest(int i)
        {
            PlotState p = Plot(i);
            return p != null && p.Planted && p.Pest;
        }

        /// <summary>Luống đầu tiên đang có sâu, -1 = không có.</summary>
        public int PestPlot
        {
            get
            {
                for (int i = 0; i < _cfg.PlotCount; i++)
                    if (HasPest(i)) return i;
                return -1;
            }
        }

        /// <summary>Lần sâu thứ k (0..) bò tới lúc cây lớn được bấy nhiêu phần (0..1): rải đều từ PestFrom tới PestTo, mỗi vụ lệch 1 chút.</summary>
        private double PestPoint(PlotState p, CropDef d, int k)
        {
            double step = (_cfg.PestTo - _cfg.PestFrom) / Math.Max(1, d.Pests);
            uint h = (uint)(p.PestSeed * 31 + k * 7919 + 17) * 2654435761u;
            return _cfg.PestFrom + step * (k + 0.5 + 0.6 * ((h >> 8) / 16777216.0 - 0.5));
        }

        /// <summary>Sâu chỉ bò tới cây đã nhú mầm, chưa chín.</summary>
        public bool CanGetPest(int i)
        {
            PlotState p = Plot(i);
            if (p == null || !p.Planted || p.Pest || IsRipe(i)) return false;
            return Stage(i) >= PlotStage.Sprout;
        }

        public bool AddPest(int i)
        {
            if (!CanGetPest(i)) return false;
            Data.Plots[i].Pest = true;   // Plot(i) đã tính lớn tới bây giờ: từ đây cây lớn chậm
            Changed(i, "sâu bò tới luống " + (i + 1));
            return true;
        }

        /// <summary>Bắt sâu ở luống i (bé vồ hoặc bạn nhặt): cây lớn lại bình thường.</summary>
        public FarmResult CatchPest(int i)
        {
            PlotState p = Plot(i);
            if (p == null) return FarmResult.BadPlot;
            if (!p.Pest) return FarmResult.Empty;
            p.Pest = false;
            Changed(i, "bắt sâu ở luống " + (i + 1));
            return FarmResult.Ok;
        }

        /// <summary>Luống đang lớn mà đất khô (cần tưới), -1 = không có. Bắt đầu tìm từ luống `from`.</summary>
        public int DryPlot(int from = 0)
        {
            for (int k = 0; k < _cfg.PlotCount; k++)
            {
                int i = (from + k) % _cfg.PlotCount;
                PlotState p = Plot(i);
                if (p != null && p.Planted && !IsRipe(i) && !IsWet(i)) return i;
            }
            return -1;
        }

        // ------------------------------------------------------------------ hạt giống + giỏ quả

        /// <summary>Mua 1 gói hạt ở quầy hàng.</summary>
        public FarmResult BuySeeds(CropKind kind)
        {
            FarmData f = Data;
            if (f == null || _wallet == null) return FarmResult.NotEnoughCoins;
            CropDef def = Def(kind);
            if (!_wallet.TrySpend(def.PackPrice, "gói hạt " + def.Name)) return FarmResult.NotEnoughCoins;
            f.Seeds[(int)kind] += def.PackSeeds;
            Changed(-1, "mua " + def.PackSeeds + " hạt " + def.Name);
            return FarmResult.Ok;
        }

        /// <summary>Thêm hạt (quái rừng rơi ra khi săn, Phase 10.3).</summary>
        public void AddSeeds(CropKind kind, int count)
        {
            FarmData f = Data;
            if (f == null || count <= 0) return;
            f.Seeds[(int)kind] += count;
            Changed(-1, "nhận " + count + " hạt " + Def(kind).Name);
        }

        /// <summary>Bé ăn được 1 quả loại này không (để báo lý do trước khi bé chạy ra giỏ). why = lý do không ăn được.</summary>
        public bool CanEat(CropKind kind, out string why)
        {
            why = null;
            if (InBasket(kind) <= 0) why = "giỏ hết " + Def(kind).Name + " rồi";
            else if (!_pets.HasPet) why = "chưa có bé";
            else if (_pets.Current.IsSleeping) why = "bé đang ngủ";
            else if (_pets.Current.Needs.Satiety >= _care.FullSatiety) why = "bé no rồi";
            return why == null;
        }

        /// <summary>Quả bổ đã tăng Máu + Công được bao nhiêu phần trăm + đã đủ trần chưa.</summary>
        public int TonicPercent => (int)Math.Round((StatsRules.TonicBoost(_pets.Tonic, _pets.Config.Stats) - 1f) * 100f);
        public bool TonicFull => _pets.Tonic >= _pets.Config.Stats.TonicMax;

        /// <summary>Bé ăn 1 quả trong giỏ (tính là 1 lần cho ăn: nhiệm vụ ngày, mẹo, điểm Chăm sóc). Bé không chịu ăn thì quả vẫn còn.</summary>
        public CareResult Eat(CropKind kind)
        {
            FarmData f = Data;
            if (f == null || f.Basket[(int)kind] <= 0) return CareResult.Refused;
            CropDef d = Def(kind);
            CareResult r = _care.FeedFruit(d.Satiety, d.Mood, d.Energy, d.Train, d.TrainPoints, d.Name);
            if (r != CareResult.Ok) return r;
            f.Basket[(int)kind]--;
            if (d.Tonic) _pets.AddTonic();
            Changed(-1, "bé ăn " + d.Name);
            Publish(new FruitEaten(kind));
            return r;
        }

        // ------------------------------------------------------------------ bảng DEV

        /// <summary>Bảng DEV: mọi luống đang lớn chín ngay.</summary>
        public void RipenAllForDebug()
        {
            FarmData f = Data;
            if (f == null) return;
            for (int i = 0; i < _cfg.PlotCount; i++)
            {
                PlotState p = Plot(i);
                if (p == null || !p.Planted) continue;
                p.GrownHours = Def(p.Crop).GrowHours;
            }
            Changed(-1, "DEV: chín hết");
        }

        public void AddSeedsForDebug(int each)
        {
            FarmData f = Data;
            if (f == null) return;
            foreach (CropKind k in Kinds) f.Seeds[(int)k] += each;
            Changed(-1, "DEV: +" + each + " hạt mỗi loại");
        }

        /// <summary>Bảng DEV: mỗi loại quả thêm `each` quả vào giỏ (không quá BasketMaxPerKind) — thử nấu món nhanh.</summary>
        public void AddFruitForDebug(int each)
        {
            FarmData f = Data;
            if (f == null) return;
            foreach (CropKind k in Kinds) f.Basket[(int)k] = Math.Min(_cfg.BasketMaxPerKind, f.Basket[(int)k] + each);
            Changed(-1, "DEV: +" + each + " quả mỗi loại vào giỏ");
        }

        // ------------------------------------------------------------------

        private struct Growth
        {
            public double Grown;
            public bool Pest;
            public int Come;
        }

        /// <summary>Tính lớn từ lần cuối tới `now` (cả lúc tắt app): đất khô lớn rất chậm, có sâu lớn chậm nửa, tới mốc thì sâu bò tới.</summary>
        private void Grow(PlotState p, DateTime now)
        {
            if (!p.Planted || now <= p.UpdatedUtc) return;   // giờ máy lùi: cây đứng yên, không tụt
            var s = new Growth { Grown = p.GrownHours, Pest = p.Pest, Come = p.PestsCome };
            Run(p, ref s, p.UpdatedUtc, (now - p.UpdatedUtc).TotalHours, true);
            p.GrownHours = s.Grown;
            p.Pest = s.Pest;
            p.PestsCome = s.Come;
            p.UpdatedUtc = now;
        }

        /// <summary>
        /// Cho cây lớn từ `from` tối đa `hours` giờ, chia đoạn ở lúc đất khô và lúc sâu tới (`newPests`). Trả số giờ đã chạy: dừng sớm khi chín.
        /// Con trước chưa bắt mà tới mốc sau thì vẫn 1 con (1 luống 1 con).
        /// </summary>
        private double Run(PlotState p, ref Growth s, DateTime from, double hours, bool newPests)
        {
            CropDef d = Def(p.Crop);
            double need = d.GrowHours, wet = (p.WetUntilUtc - from).TotalHours, t = 0.0;
            while (t < hours && s.Grown < need - 1e-9)
            {
                bool bug = newPests && s.Come < d.Pests;
                double goal = bug ? Math.Max(s.Grown, Math.Min(need, PestPoint(p, d, s.Come) * need)) : need;
                double speed = (t < wet ? 1.0 : Math.Max(0.01, _cfg.DrySpeed)) * (s.Pest ? _cfg.PestSlow : 1.0);
                double end = t < wet ? Math.Min(wet, hours) : hours, reach = t + (goal - s.Grown) / speed;
                if (reach > end)
                {
                    s.Grown += (end - t) * speed;
                    t = end;
                    continue;
                }
                s.Grown = goal;
                t = reach;
                if (!bug) break;
                s.Come++;
                if (goal < need) s.Pest = true;
            }
            if (s.Grown >= need - 1e-9)
            {
                s.Grown = need;
                s.Pest = false;   // chín rồi thì sâu bỏ đi
            }
            return t;
        }

        private void Changed(int plot, string what)
        {
            if (_quiet) return;
            _pets.Save();
            _log.Info("[PawAI] Vườn rau: " + what);
            Publish(new FarmChanged(plot));
        }
    }
}
