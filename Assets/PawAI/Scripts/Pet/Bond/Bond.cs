using System;
using System.Collections.Generic;
using PawAI.Core;

namespace PawAI.Pet
{
    /// <summary>Việc gì cho điểm tình thân (Phase 12.1). Chỉ số cố định: BondConfig.Points và trần điểm mỗi ngày theo đây.</summary>
    public enum BondSource
    {
        Feed = 0, Bathe = 1, Pet = 2, Sleep = 3, Wipe = 4, Play = 5, Fruit = 6, Favorite = 7, Trick = 8, TrickLearned = 9,
        Walk = 10, Greet = 11, Rest = 12, Workout = 13, Wish = 14, Dish = 15,
    }

    /// <summary>Điều bé đang mong muốn (Phase 13.1). Value tùy loại: loại quả / đồ chơi / trò / món nấu (-1 = món nào cũng được).</summary>
    public enum WishKind { Fruit = 0, Toy = 1, Bath = 2, Cuddle = 3, Walk = 4, Trick = 5, Nap = 6, Treasure = 7, Dish = 8 }

    /// <summary>1 mong muốn đang chờ bạn đoán ý: nảy ra lúc nào, hết hạn lúc nào, làm được bao nhiêu (vd số lượt vuốt ve).</summary>
    public sealed class WishState
    {
        public WishKind Kind;
        public int Value = -1;
        public DateTime StartUtc;
        public DateTime ExpireUtc;
        public int Progress;
    }

    /// <summary>Đếm việc trong 1 ngày để bé viết nhật ký (Phase 13.2).</summary>
    public sealed class DiaryDay
    {
        public string Day;
        public int Feeds, Baths, Cuddles, Sleeps, Plays, Fruits, Dishes, Walks, Tricks, Wishes, Gifts, Treasures, Wins;
        public bool FavoriteFruit, FavoriteDish, Greeted, Rain, Rainbow;
        public int LevelUp, Birthday;
        public List<int> Learned = new List<int>();
        public List<int> Places = new List<int>();
        public List<string> Friends = new List<string>();

        /// <summary>Điểm mốc tìm thấy hôm nay khi đi dạo (Phase 17, tên).</summary>
        public List<string> Landmarks = new List<string>();
        public string Dish;

        /// <summary>Mốc 6: chủ nói chuyện với bé mấy câu, đi săn mấy trận.</summary>
        public int Talks, Hunts;
    }

    /// <summary>
    /// Hình bé vẽ / dán trong nhật ký (mốc 6): chưa có LLM thì bé không viết chữ, trang nhật ký là tranh vẽ những việc trong ngày.
    /// Lưu file theo số: chỉ thêm ở cuối.
    /// </summary>
    public enum DiaryMark
    {
        Fed = 0, Fruit = 1, Dish = 2, Bath = 3, Cuddle = 4, Sleep = 5, Play = 6, Walk = 7, Trick = 8, Learned = 9, Wish = 10, Gift = 11,
        Treasure = 12, Win = 13, LevelUp = 14, Birthday = 15, Sun = 16, Rain = 17, Rainbow = 18, Greeted = 19, Talk = 20, Hunt = 21,
        Waited = 22, Friend = 23,
    }

    /// <summary>1 hình trong trang nhật ký: vẽ mấy lần (tối đa 3).</summary>
    public sealed class DiaryStamp
    {
        public int Mark;
        public int Count;
    }

    /// <summary>1 trang nhật ký bé viết cho 1 ngày.</summary>
    public sealed class DiaryEntry
    {
        public string Day;

        /// <summary>Lời bé viết (chỉ do bộ não LLM viết; null = trang tranh vẽ).</summary>
        public string Text;

        /// <summary>Mốc 6: tranh vẽ những việc trong ngày (hiện khi chưa có lời).</summary>
        public List<DiaryStamp> Stamps = new List<DiaryStamp>();

        /// <summary>Mốc 6: việc trong ngày kể thẳng (chỉ đưa cho LLM viết lại, không hiện cho người chơi).</summary>
        public string Facts;

        /// <summary>Bé thấy ngày hôm đó thế nào (VoiceMood): mặt bé vẽ ở góc trang.</summary>
        public int Mood;

        public bool Written => !string.IsNullOrWhiteSpace(Text);
    }

    /// <summary>Trò bé học được (Phase 12.2). Lưu file theo số.</summary>
    public enum TrickKind { Sit = 0, Spin = 1, Jump = 2, Roll = 3, Bow = 4, Dance = 5 }

    /// <summary>Hướng vuốt khi dạy trò (lên = về phía trên màn hình).</summary>
    public enum TrickArrow { Up = 0, Down = 1, Left = 2, Right = 3 }

    /// <summary>Loại kỷ niệm trong sổ kỷ niệm của bé (Phase 12.3). Lưu file theo số: chỉ thêm ở cuối.</summary>
    public enum MemoryKind
    {
        Hatched = 0, FirstFeed = 1, FirstBath = 2, FirstCuddle = 3, FirstPlay = 4, FirstFruit = 5, FirstSleep = 6,
        BondLevel = 7, Evolved = 8, FavoriteFruit = 9, FavoriteToy = 10, TrickLearned = 11, Recovered = 12, Birthday = 13,
        FirstWalk = 14, NewFriend = 15, NewFlower = 16, FirstWin = 17, NewPlace = 18,
        FirstDish = 19, FavoriteDish = 20, Wishes = 21, FirstRain = 22, Rainbow = 23,
        NewLandmark = 24, Explored = 25,

        /// <summary>Phase 20.5: lần đầu bé tự khoe kỹ năng giữa vườn (Extra = tên chiêu).</summary>
        FirstSkillShow = 26,
    }

    /// <summary>1 dòng trong sổ kỷ niệm. Value / Extra tùy loại (cấp tình thân, giai đoạn, loại quả, tên bạn mới...).</summary>
    public sealed class MemoryEntry
    {
        public MemoryKind Kind;
        public DateTime AtUtc;
        public int Value;
        public string Extra;
    }

    /// <summary>
    /// Tình thân của bạn với con thú này (Phase 12, nằm trong PetData: bé mất thì sổ kỷ niệm theo lên bia mộ).
    /// "Ngày" tính theo giờ trên máy (yyyy-MM-dd) như nhiệm vụ ngày.
    /// </summary>
    public sealed class BondData
    {
        /// <summary>Tổng điểm tình thân (không bao giờ tụt dưới mốc của cấp đã đạt).</summary>
        public float Points;

        /// <summary>Cấp cao nhất đã đạt (đã trả Coin lên cấp).</summary>
        public int Level;

        /// <summary>Ngày của bộ đếm hôm nay + điểm đã nhận hôm nay (tổng và theo từng BondSource).</summary>
        public string Day;
        public float Today;
        public List<float> TodayBySource = new List<float>();

        /// <summary>Ngày gần nhất bạn có chăm bé + ngày đã xét "bỏ bê cả ngày" tới (để không trừ điểm 2 lần).</summary>
        public string LastCareDay;
        public string MissCheckedDay;

        /// <summary>Ngày bé đã ra chào bạn / đã tặng quà.</summary>
        public string GreetDay;
        public string GiftDay;

        /// <summary>Đã phát hiện món khoái chưa (quả trong vườn rau / đồ chơi) + số lần đã cho bé món khoái.</summary>
        public bool FruitKnown;
        public bool ToyKnown;
        public int FavoriteFruitTimes;
        public int FavoriteToyTimes;

        /// <summary>Số lần bé làm đúng từng trò lúc dạy (chỉ số = TrickKind) + các trò đã thuộc (bit thứ TrickKind).</summary>
        public List<int> TrickReps = new List<int>();
        public int TrickMask;

        /// <summary>Ngày + số buổi dạy trò hôm nay (bé chỉ học bấy nhiêu buổi mỗi ngày).</summary>
        public string LessonDay;
        public int LessonsToday;

        /// <summary>Đi dạo (Phase 12.4): ngày + số lần đi hôm nay, tổng số lần, số lần gặp bạn ở từng nơi (chỉ số = nơi đi dạo).</summary>
        public string WalkDay;
        public int WalksToday;
        public int Walks;
        public List<int> Friends = new List<int>();

        /// <summary>Sổ kỷ niệm, cũ trước mới sau.</summary>
        public List<MemoryEntry> Memories = new List<MemoryEntry>();

        /// <summary>Mốc sinh nhật (số ngày tuổi) lớn nhất đã mừng.</summary>
        public int BirthdayDays;

        /// <summary>Mong muốn (Phase 13.1): điều bé đang muốn (null = không), lúc bé sẽ nghĩ ra điều mới, đếm hôm nay + tổng số lần hiểu ý bé.</summary>
        public WishState Wish;
        public DateTime NextWishUtc;
        public string WishDay;
        public int WishesToday;
        public int WishesDone;

        /// <summary>Món nấu khoái (Phase 13.4): đã phát hiện chưa + số lần bé được ăn món khoái.</summary>
        public bool DishKnown;
        public int FavoriteDishTimes;

        /// <summary>Nhật ký (Phase 13.2): việc hôm nay, các trang đã viết (cũ trước mới sau), ngày bạn đã đọc trang mới nhất.</summary>
        public DiaryDay DiaryToday;
        public List<DiaryEntry> Diary = new List<DiaryEntry>();
        public string DiaryReadDay;
    }

    /// <summary>1 trò: tên, chuỗi vuốt để dạy, cần thân tới cấp nào bé mới chịu học, bé làm trò trông ra sao (để mô tả).</summary>
    public sealed class TrickDef
    {
        public TrickKind Kind;
        public string Name;
        public TrickArrow[] Arrows;
        public int BondLevel;
        public string Look;
    }

    /// <summary>Danh sách trò (dữ liệu cố định, dùng chung cho vườn, sổ tay, sổ kỷ niệm).</summary>
    public static class TrickBook
    {
        public static readonly TrickDef[] All =
        {
            new TrickDef { Kind = TrickKind.Sit, Name = "Ngồi", BondLevel = 0, Look = "ngồi xuống ngoan ngoãn",
                           Arrows = new[] { TrickArrow.Down, TrickArrow.Down, TrickArrow.Down } },
            new TrickDef { Kind = TrickKind.Spin, Name = "Xoay vòng", BondLevel = 0, Look = "xoay 1 vòng",
                           Arrows = new[] { TrickArrow.Left, TrickArrow.Up, TrickArrow.Right } },
            new TrickDef { Kind = TrickKind.Jump, Name = "Nhảy cao", BondLevel = 1, Look = "lấy đà nhảy thật cao",
                           Arrows = new[] { TrickArrow.Down, TrickArrow.Up, TrickArrow.Up } },
            new TrickDef { Kind = TrickKind.Roll, Name = "Lăn tròn", BondLevel = 2, Look = "nằm lăn 1 vòng",
                           Arrows = new[] { TrickArrow.Right, TrickArrow.Down, TrickArrow.Left } },
            new TrickDef { Kind = TrickKind.Bow, Name = "Cúi chào", BondLevel = 3, Look = "cúi đầu chào bạn",
                           Arrows = new[] { TrickArrow.Up, TrickArrow.Down, TrickArrow.Down } },
            new TrickDef { Kind = TrickKind.Dance, Name = "Nhảy múa", BondLevel = 4, Look = "nhún nhảy qua lại",
                           Arrows = new[] { TrickArrow.Left, TrickArrow.Right, TrickArrow.Left, TrickArrow.Right } },
        };

        public static int Count => All.Length;

        public static TrickDef Def(TrickKind kind) => (int)kind >= 0 && (int)kind < All.Length ? All[(int)kind] : All[0];

        public static string Name(TrickKind kind) => Def(kind).Name;

        /// <summary>Mũi tên để hiện cho người chơi (↑ ↓ ← →).</summary>
        public static string ArrowText(TrickArrow a) => a == TrickArrow.Up ? "↑" : a == TrickArrow.Down ? "↓" : a == TrickArrow.Left ? "←" : "→";

        public static string ArrowsText(TrickDef d)
        {
            var s = new System.Text.StringBuilder();
            foreach (TrickArrow a in d.Arrows) s.Append(ArrowText(a));
            return s.ToString();
        }
    }

    /// <summary>1 nơi đi dạo (Phase 12.4): tên, cần thân tới cấp nào, bạn nhỏ sống ở đó, 2 loài hoa để ép vào sổ.</summary>
    public sealed class WalkPlaceDef
    {
        public int Index;
        public string Name;
        public int BondLevel;
        public string Friend;
        public string[] Flowers;
        public string Blurb;
    }

    /// <summary>Các nơi đi dạo (dữ liệu cố định, dùng chung cho màn đi dạo, sổ tay, sổ kỷ niệm). Loài hoa: chỉ số = nơi × 2 + k.</summary>
    public static class WalkPlaces
    {
        public const int FlowersPerPlace = 2;

        public static readonly WalkPlaceDef[] All =
        {
            new WalkPlaceDef { Index = 0, Name = "Đồi Cỏ Gió", BondLevel = 0, Friend = "Thỏ Bông",
                               Flowers = new[] { "Bồ công anh", "Cỏ ba lá" }, Blurb = "đồi cỏ lộng gió, bướm bay khắp nơi" },
            new WalkPlaceDef { Index = 1, Name = "Rừng Nấm", BondLevel = 1, Friend = "Sóc Nâu",
                               Flowers = new[] { "Chuông xanh", "Hoa dại tím" }, Blurb = "rừng mát rượi, nấm mọc đầy gốc cây" },
            new WalkPlaceDef { Index = 2, Name = "Hồ Sương", BondLevel = 2, Friend = "Vịt Con",
                               Flowers = new[] { "Sen hồng", "Lục bình" }, Blurb = "mặt hồ phủ sương sớm, vịt con bơi lội" },
            new WalkPlaceDef { Index = 3, Name = "Suối Nước Nóng", BondLevel = 3, Friend = "Khỉ Tuyết",
                               Flowers = new[] { "Đỗ quyên", "Hoa trà" }, Blurb = "suối ấm bốc hơi, ngâm chân là hết mệt" },
            new WalkPlaceDef { Index = 4, Name = "Hang Pha Lê", BondLevel = 4, Friend = "Đom Đóm Pha Lê",
                               Flowers = new[] { "Hoa pha lê", "Lan ánh trăng" }, Blurb = "hang sâu lấp lánh, đom đóm soi đường" },
        };

        public static int Count => All.Length;

        public static int FlowerCount => All.Length * FlowersPerPlace;

        public static WalkPlaceDef Def(int place) => All[Math.Max(0, Math.Min(All.Length - 1, place))];

        public static string FlowerName(int flower) =>
            flower >= 0 && flower < FlowerCount ? All[flower / FlowersPerPlace].Flowers[flower % FlowersPerPlace] : "hoa";

        public static bool Unlocked(int place, int bondLevel) => place >= 0 && place < All.Length && bondLevel >= All[place].BondLevel;
    }

    /// <summary>Tên tiếng Việt + vài nét tính cách (sổ tay của bé).</summary>
    public static class PersonalityNames
    {
        private static readonly string[] Names = { "Điềm tĩnh", "Nóng nảy", "Hiếu động", "Nhút nhát", "Kiêu hãnh", "Lười biếng", "Tò mò", "Thất thường" };

        private static readonly string[] Blurbs =
        {
            "thích những thứ nhẹ nhàng, từ tốn",
            "mê đồ ăn đậm vị và trò chạy nhảy mạnh",
            "chỉ cần có trò chơi là vui cả ngày",
            "thích những thứ nhỏ xinh, dịu dàng",
            "thích được khen và những món \"sang\"",
            "khoái ăn no rồi nằm ườn",
            "cái gì lạ cũng muốn thử",
            "hôm nay thích thứ này, mai thích thứ khác — phải tự khám phá",
        };

        public static string Of(Personality p) => (int)p >= 0 && (int)p < Names.Length ? Names[(int)p] : p.ToString();

        public static string Blurb(Personality p) => (int)p >= 0 && (int)p < Blurbs.Length ? Blurbs[(int)p] : "";
    }

    /// <summary>Tên đồ chơi (dùng chung cho sổ tay, kỷ niệm, thông báo).</summary>
    public static class ToyNames
    {
        private static readonly string[] Names = { "", "Bóng cao su", "Cần lông vũ", "Máy thổi bong bóng" };

        public static string Of(ToyKind t) => (int)t > 0 && (int)t < Names.Length ? Names[(int)t] : "đồ chơi";
    }

    /// <summary>
    /// Luật tình thân (C# thuần, dùng chung cho vườn, đi dạo, thông báo, bia mộ): cấp theo điểm, món khoái theo tính cách,
    /// đếm trò đã thuộc, tình thân cho bé nuôi từ trước Phase 12.
    /// </summary>
    public static class BondRules
    {
        public static readonly string[] Titles = { "Mới quen", "Quen thuộc", "Thân thiết", "Gắn bó", "Thương lắm", "Tri kỷ" };

        /// <summary>Quả khoái theo tính cách (2 lựa chọn, seed chọn 1). Thất thường: cả 4 loại đều có thể.</summary>
        private static readonly CropKind[][] FruitByPersonality =
        {
            new[] { CropKind.Blueberry, CropKind.Carrot },     // Điềm tĩnh
            new[] { CropKind.Strawberry, CropKind.Pumpkin },   // Nóng nảy
            new[] { CropKind.Strawberry, CropKind.Blueberry }, // Hiếu động
            new[] { CropKind.Blueberry, CropKind.Strawberry }, // Nhút nhát
            new[] { CropKind.Pumpkin, CropKind.Strawberry },   // Kiêu hãnh
            new[] { CropKind.Pumpkin, CropKind.Carrot },       // Lười biếng
            new[] { CropKind.Carrot, CropKind.Blueberry },     // Tò mò
        };

        private static readonly ToyKind[][] ToyByPersonality =
        {
            new[] { ToyKind.Bubbles, ToyKind.Feather },
            new[] { ToyKind.Ball, ToyKind.Feather },
            new[] { ToyKind.Ball, ToyKind.Bubbles },
            new[] { ToyKind.Feather, ToyKind.Bubbles },
            new[] { ToyKind.Ball, ToyKind.Bubbles },
            new[] { ToyKind.Bubbles, ToyKind.Ball },
            new[] { ToyKind.Feather, ToyKind.Ball },
        };

        public static int MaxLevel(BondConfig c) => Math.Max(0, c.LevelAt.Length - 1);

        public static int LevelOf(float points, BondConfig c)
        {
            int lvl = 0;
            for (int i = 1; i < c.LevelAt.Length; i++)
                if (points >= c.LevelAt[i]) lvl = i;
            return lvl;
        }

        /// <summary>Cấp hiện tại (cấp đã đạt không bao giờ mất). Chưa có dữ liệu = 0.</summary>
        public static int Level(BondData b, BondConfig c) => b == null || c == null ? 0 : Math.Max(b.Level, LevelOf(b.Points, c));

        public static string Title(int level) => Titles[Math.Max(0, Math.Min(Titles.Length - 1, level))];

        /// <summary>Điểm cần cho cấp sau (đã cấp cao nhất: mốc cấp đó).</summary>
        public static float NextAt(int level, BondConfig c) => c.LevelAt[Math.Min(MaxLevel(c), level + 1)];

        /// <summary>Tiến độ trong cấp hiện tại tới cấp sau (0..1). Cấp cao nhất: 1.</summary>
        public static float Progress01(BondData b, BondConfig c)
        {
            if (b == null) return 0f;
            int lvl = Level(b, c);
            if (lvl >= MaxLevel(c)) return 1f;
            float from = c.LevelAt[lvl], to = c.LevelAt[lvl + 1];
            return to <= from ? 1f : Math.Max(0f, Math.Min(1f, (b.Points - from) / (to - from)));
        }

        public static float PointsFor(BondSource s, BondConfig c) =>
            c.Points != null && (int)s >= 0 && (int)s < c.Points.Length ? c.Points[(int)s] : 0f;

        /// <summary>Phần nhu cầu hao chậm đi nhờ tình thân (Gắn bó 5%, Tri kỷ 10%).</summary>
        public static float NeedsCut(int level, BondConfig c) =>
            c == null ? 0f : level >= c.SoulLevel ? c.SoulCut : level >= c.PerkLevel ? c.PerkCut : 0f;

        public static CropKind FavoriteFruit(HiddenGenes h)
        {
            if (h == null) return CropKind.Strawberry;
            uint s = Mix(h.Seed, 0x51A7U);
            int p = (int)h.Personality;
            if (p < 0 || p >= FruitByPersonality.Length) return (CropKind)(s % 4U);   // Thất thường
            return FruitByPersonality[p][s & 1U];
        }

        /// <summary>Món nấu khoái theo tính cách (2 lựa chọn, seed chọn 1). Thất thường: món nào cũng có thể.</summary>
        public static DishKind FavoriteDish(HiddenGenes h)
        {
            if (h == null) return DishKind.Smoothie;
            uint s = Mix(h.Seed, 0xD15AU);
            int p = (int)h.Personality;
            if (p < 0 || p >= DishByPersonality.Length) return (DishKind)(s % (uint)DishBook.Count);
            return DishByPersonality[p][s & 1U];
        }

        public static string DishHint(HiddenGenes h)
        {
            if (h == null) return "";
            DishKind d = FavoriteDish(h);
            return "bé thèm món có " + CropNames.Of(DishBook.First(d)).ToLowerInvariant() + " nấu cùng 1 thứ quả nữa";
        }

        private static readonly DishKind[][] DishByPersonality =
        {
            new[] { DishKind.BlueberryJam, DishKind.CarrotJuice },     // Điềm tĩnh
            new[] { DishKind.PumpkinSoup, DishKind.BerryTart },       // Nóng nảy
            new[] { DishKind.Smoothie, DishKind.BerryTart },          // Hiếu động
            new[] { DishKind.BerrySalad, DishKind.BlueberryJam },     // Nhút nhát
            new[] { DishKind.PumpkinTart, DishKind.PumpkinPie },      // Kiêu hãnh
            new[] { DishKind.PumpkinPie, DishKind.CarrotStew },       // Lười biếng
            new[] { DishKind.PumpkinSweet, DishKind.CarrotJuice },    // Tò mò
        };

        public static ToyKind FavoriteToy(HiddenGenes h)
        {
            if (h == null) return ToyKind.Ball;
            uint s = Mix(h.Seed, 0x70E5U);
            int p = (int)h.Personality;
            if (p < 0 || p >= ToyByPersonality.Length) return (ToyKind)(1 + s % 3U);
            return ToyByPersonality[p][s & 1U];
        }

        /// <summary>Gợi ý món khoái (chưa phát hiện thì sổ tay hiện câu này thay cho tên món).</summary>
        public static string FruitHint(HiddenGenes h)
        {
            if (h == null) return "";
            switch (FavoriteFruit(h))
            {
                case CropKind.Strawberry: return "bé hay nhìn về luống đất có quả màu đỏ";
                case CropKind.Carrot: return "bé thích nghe tiếng nhai giòn rụm";
                case CropKind.Blueberry: return "bé mê những quả tròn nhỏ xíu";
                default: return "bé thèm món gì đó to và no lâu";
            }
        }

        public static string ToyHint(HiddenGenes h)
        {
            if (h == null) return "";
            switch (FavoriteToy(h))
            {
                case ToyKind.Ball: return "bé thích đuổi theo thứ gì đó lăn tròn";
                case ToyKind.Feather: return "bé hay rình vồ những thứ phất phơ";
                default: return "bé thích nhìn những thứ lấp lánh bay lơ lửng";
            }
        }

        public static bool Knows(BondData b, TrickKind k) => b != null && (b.TrickMask & (1 << (int)k)) != 0;

        public static int TrickCount(BondData b)
        {
            if (b == null) return 0;
            int n = 0;
            for (int m = b.TrickMask; m != 0; m &= m - 1) n++;
            return n;
        }

        public static int TrickReps(BondData b, TrickKind k) =>
            b?.TrickReps != null && (int)k < b.TrickReps.Count ? b.TrickReps[(int)k] : 0;

        /// <summary>Tình thân cho bé mới nở: sổ kỷ niệm mở đầu bằng ngày bé chào đời.</summary>
        public static BondData NewBond(DateTime bornUtc)
        {
            var b = new BondData();
            b.Memories.Add(new MemoryEntry { Kind = MemoryKind.Hatched, AtUtc = bornUtc });
            return b;
        }

        /// <summary>
        /// Bé nuôi từ trước Phase 12 (file lưu chưa có tình thân): tặng sẵn điểm theo số ngày đã nuôi × mức chăm 7 ngày qua,
        /// tối đa tới cấp BackfillMaxLevel. Cấp tặng sẵn không trả Coin (đã tính là "đã đạt").
        /// </summary>
        public static BondData Backfill(PetData pet, DateTime now, BondConfig c, float careScore)
        {
            BondData b = NewBond(pet.BornAtUtc);
            double days = Math.Max(0.0, pet.AgeDays(now));
            float cap = c.LevelAt[Math.Max(0, Math.Min(MaxLevel(c), c.BackfillMaxLevel))];
            float pts = (float)(days * c.BackfillPerDay * Math.Max(0f, Math.Min(100f, careScore)) / 100.0);
            b.Points = Math.Max(0f, Math.Min(cap, pts));
            b.Level = LevelOf(b.Points, c);
            return b;
        }

        private static uint Mix(uint seed, uint salt)
        {
            uint h = seed ^ salt;
            h ^= h >> 16;
            h *= 0x7FEB352DU;
            h ^= h >> 15;
            h *= 0x846CA68BU;
            h ^= h >> 16;
            return h;
        }
    }

    /// <summary>
    /// Ghi kỷ niệm vào sổ (dùng chung cho vườn và đi dạo). Sổ luôn xếp theo thời gian (ghi bù dòng cũ, vd sinh nhật lúc tắt app,
    /// thì chen đúng chỗ). Sổ đầy thì bỏ dòng cũ nhất, giữ dòng "chào đời".
    /// </summary>
    public static class MemoryLog
    {
        public const int MaxEntries = 80;

        public static bool Has(BondData b, MemoryKind kind)
        {
            if (b?.Memories == null) return false;
            foreach (MemoryEntry m in b.Memories)
                if (m.Kind == kind) return true;
            return false;
        }

        public static bool Has(BondData b, MemoryKind kind, int value, string extra = null)
        {
            if (b?.Memories == null) return false;
            foreach (MemoryEntry m in b.Memories)
                if (m.Kind == kind && m.Value == value && (extra == null || m.Extra == extra)) return true;
            return false;
        }

        public static MemoryEntry Add(BondData b, MemoryKind kind, DateTime atUtc, int value = 0, string extra = null)
        {
            if (b == null) return null;
            if (b.Memories == null) b.Memories = new List<MemoryEntry>();
            while (b.Memories.Count >= MaxEntries) b.Memories.RemoveAt(b.Memories.Count > 1 ? 1 : 0);
            var e = new MemoryEntry { Kind = kind, AtUtc = atUtc, Value = value, Extra = extra };
            int at = b.Memories.Count;
            while (at > 0 && b.Memories[at - 1].AtUtc > atUtc) at--;
            b.Memories.Insert(at, e);
            return e;
        }

        /// <summary>
        /// Ghi 1 kỷ niệm cho bé đang sống, lưu file và báo View (dùng chung cho vườn và đi dạo).
        /// once = chỉ ghi nếu sổ chưa có dòng cùng loại (+ cùng Value). Trả null nếu không ghi.
        /// </summary>
        public static MemoryEntry Record(PetService pets, EventBus bus, DateTime now, MemoryKind kind, int value = 0, string extra = null,
                                         bool once = false)
        {
            BondData b = pets?.Bond;
            if (b == null) return null;
            if (once && Has(b, kind, value)) return null;
            MemoryEntry e = Add(b, kind, now, value, extra);
            pets.Save();
            bus?.Publish(new MemoryAdded(e));
            return e;
        }

        /// <summary>Câu hiện trong sổ kỷ niệm.</summary>
        public static string Text(MemoryEntry e, string petName)
        {
            string n = string.IsNullOrEmpty(petName) ? "Bé" : petName;
            switch (e.Kind)
            {
                case MemoryKind.Hatched: return n + " chào đời";
                case MemoryKind.FirstFeed: return "Bữa ăn đầu tiên bạn cho " + n + " ăn";
                case MemoryKind.FirstBath: return "Lần đầu " + n + " được tắm";
                case MemoryKind.FirstCuddle: return "Lần đầu bạn vuốt ve " + n;
                case MemoryKind.FirstPlay: return "Lần đầu chơi " + ToyNames.Of((ToyKind)e.Value) + " cùng nhau";
                case MemoryKind.FirstFruit: return n + " nếm quả đầu tiên từ vườn rau: " + CropNames.Of((CropKind)e.Value);
                case MemoryKind.FirstSleep: return "Lần đầu bạn ru " + n + " ngủ";
                case MemoryKind.BondLevel: return "Hai bạn đã thành " + BondRules.Title(e.Value);
                case MemoryKind.Evolved: return n + " lớn lên thành " + StageText((EvolutionStage)e.Value, e.Extra);
                case MemoryKind.FavoriteFruit: return "Phát hiện " + n + " mê " + CropNames.Of((CropKind)e.Value);
                case MemoryKind.FavoriteToy: return "Phát hiện " + n + " mê " + ToyNames.Of((ToyKind)e.Value);
                case MemoryKind.TrickLearned: return n + " học được trò " + TrickBook.Name((TrickKind)e.Value);
                case MemoryKind.Recovered: return n + " khỏi ốm nhờ bạn chăm";
                case MemoryKind.Birthday: return n + " tròn " + AgeText(e.Value);
                case MemoryKind.FirstWalk: return "Lần đầu đi dạo cùng nhau" + (string.IsNullOrEmpty(e.Extra) ? "" : " ở " + e.Extra);
                case MemoryKind.NewFriend: return n + " kết bạn với " + (e.Extra ?? "1 bạn mới");
                case MemoryKind.NewFlower: return "Ép bông " + (e.Extra ?? "hoa") + " đầu tiên vào sổ";
                case MemoryKind.FirstWin: return n + " thắng trận đầu tiên";
                case MemoryKind.NewPlace: return "Lần đầu tới " + (e.Extra ?? "nơi mới");
                case MemoryKind.FirstDish: return "Món đầu tiên bạn nấu cho " + n + ": " + DishBook.Name((DishKind)e.Value);
                case MemoryKind.FavoriteDish: return "Phát hiện " + n + " mê món " + DishBook.Name((DishKind)e.Value);
                case MemoryKind.Wishes: return e.Value <= 1 ? "Lần đầu bạn hiểu ý " + n : "Bạn đã hiểu ý " + n + " " + e.Value + " lần";
                case MemoryKind.FirstRain: return n + " thấy cơn mưa đầu tiên";
                case MemoryKind.Rainbow: return n + " cùng bạn ngắm cầu vồng";
                case MemoryKind.NewLandmark: return n + " tìm thấy " + (e.Extra ?? "1 nơi lạ");
                case MemoryKind.Explored: return n + " khám phá hết " + (e.Extra ?? "1 vùng đất");
                case MemoryKind.FirstSkillShow: return n + " lần đầu khoe " + (e.Extra ?? "kỹ năng") + " giữa vườn";
                default: return n;
            }
        }

        /// <summary>Mốc tuổi đọc cho dễ: 7 = "1 tuần tuổi", 30 = "1 tháng tuổi", 365 = "1 năm tuổi".</summary>
        public static string AgeText(int days)
        {
            if (days > 0 && days % 365 == 0) return days / 365 + " năm tuổi";
            if (days == 30 || days == 60 || days == 90) return days / 30 + " tháng tuổi";
            if (days > 0 && days % 7 == 0 && days <= 28) return days / 7 + " tuần tuổi";
            return days + " ngày tuổi";
        }

        /// <summary>Kỷ niệm cũ lưu tên hệ ("Lửa"), từ Phase 20 lưu tên dạng ("Mèo Hỏa Ngục").</summary>
        private static string StageText(EvolutionStage s, string form) =>
            string.IsNullOrEmpty(form) ? s.ToString() : Array.IndexOf(OldElementNames, form) >= 0 ? s + " hệ " + form : form + " (" + s + ")";

        private static readonly string[] OldElementNames = { "Lửa", "Nước", "Ánh Sáng", "Thép", "Bóng Tối" };
    }

    // ---- Sự kiện ----

    /// <summary>
    /// Có khoảnh khắc thân nhau ngoài vườn (đi dạo, dạy trò...): BondService cộng điểm theo BondConfig.Points của `Source`.
    /// Bên gửi không tự quyết số điểm (mọi con số ở 1 chỗ).
    /// </summary>
    public readonly struct BondMoment
    {
        public readonly BondSource Source;
        public readonly string Reason;

        public BondMoment(BondSource source, string reason = null)
        {
            Source = source;
            Reason = reason;
        }
    }

    /// <summary>Sổ kỷ niệm vừa có thêm 1 dòng (View hiện "📖 Kỷ niệm mới").</summary>
    public readonly struct MemoryAdded
    {
        public readonly MemoryEntry Entry;
        public MemoryAdded(MemoryEntry entry) { Entry = entry; }
    }
}
