using System;
using PawAI.Pet;

namespace PawAI.Garden
{
    /// <summary>Tuyến đi dạo. Phase 1 chỉ có 1 tuyến làm thật đẹp; Ven hồ sen + Rừng nấm để sau.</summary>
    public enum WalkRoute { HillsAndStream = 0 }

    /// <summary>17 khoảnh khắc trên đường (giá trị lưu vào file: chỉ thêm ở cuối, không đổi số).</summary>
    public enum WalkMoment
    {
        SniffFlower = 0, ChaseButterfly = 1, Dandelion = 2, WatchFish = 3, DrinkStream = 4, RollInGrass = 5, ClawTree = 6,
        DuckParade = 7, RabbitFollow = 8, SquirrelPinecone = 9, FrogJump = 10, PounceLeaf = 11, PounceFirefly = 12,
        RainShelter = 13, ShootingStar = 14, Rainbow = 15, Deer = 16,
    }

    /// <summary>Bạn thú bé gặp trên đường (bé nhớ từng con, càng gặp càng quen).</summary>
    public enum WalkCritter { Butterfly = 0, Rabbit = 1, Duck = 2, Squirrel = 3, Frog = 4, Fish = 5, Deer = 6, Firefly = 7 }

    /// <summary>Kỷ vật bé ngậm về (0 hoặc 1 món mỗi chuyến, chỉ để ngắm).</summary>
    public enum WalkKeepsake
    {
        MapleLeaf = 0, PineNeedle = 1, RoundPebble = 2, WhitePebble = 3, DuckFeather = 4, Pinecone = 5, DryDandelion = 6,
        SnailShell = 7, PressedFlower = 8, WillowTwig = 9, Acorn = 10, GlowStone = 11,
    }

    /// <summary>Khung giờ trên máy của 1 chuyến (ánh sáng + bạn thú hay gặp khác nhau).</summary>
    public enum WalkTime { Dawn = 0, Day = 1, Sunset = 2, Evening = 3, Night = 4 }

    /// <summary>Cần trời thế nào thì khoảnh khắc mới có.</summary>
    public enum WalkSky { Any = 0, Sunny = 1, Windy = 2, Rain = 3, Clear = 4, AfterRain = 5 }

    /// <summary>1 khoảnh khắc: tên, lúc nào có, hợp tính nết nào, gặp bạn thú nào, có thể mang về kỷ vật gì.</summary>
    public sealed class WalkMomentDef
    {
        public WalkMoment Kind;

        /// <summary>Tên ngắn (sổ kỷ niệm, nhật ký): "ngửi hoa dại".</summary>
        public string Name;

        /// <summary>Khung giờ có thể gặp (bit thứ WalkTime). 0 = giờ nào cũng được.</summary>
        public int Times;

        public WalkSky Sky;

        /// <summary>Hiếm: khoảng 1 lần trong WalkRules.RareEvery chuyến.</summary>
        public bool Rare;

        /// <summary>Khoảnh khắc lớn (camera vòng sang bên bé, có tiếng chuông, đáng lên bưu thiếp).</summary>
        public bool Big;

        /// <summary>Tính nết làm bé hay dừng ở khoảnh khắc này hơn. Rỗng = bé nào cũng hợp.</summary>
        public TraitKind[] Traits = Array.Empty<TraitKind>();

        /// <summary>Bạn thú gặp trong khoảnh khắc (-1 = không có).</summary>
        public int Critter = -1;

        /// <summary>Kỷ vật bé có thể ngậm về sau khoảnh khắc này.</summary>
        public WalkKeepsake[] Keepsakes = Array.Empty<WalkKeepsake>();
    }

    /// <summary>Dữ liệu cố định của "Dạo cùng bé": tên tuyến, khoảnh khắc, bạn thú, kỷ vật (mọi chỗ khác đọc từ đây).</summary>
    public static class WalkCatalog
    {
        private const int Daylight = (1 << (int)WalkTime.Dawn) | (1 << (int)WalkTime.Day) | (1 << (int)WalkTime.Sunset);
        private const int Dark = (1 << (int)WalkTime.Evening) | (1 << (int)WalkTime.Night);

        public static readonly string[] RouteNames = { "Đồi Cỏ và Suối" };

        public static readonly WalkMomentDef[] Moments =
        {
            new WalkMomentDef { Kind = WalkMoment.SniffFlower, Name = "ngửi hoa dại", Times = Daylight, Traits = new[] { TraitKind.Curious },
                                Keepsakes = new[] { WalkKeepsake.PressedFlower } },
            new WalkMomentDef { Kind = WalkMoment.ChaseButterfly, Name = "đuổi bướm", Times = 1 << (int)WalkTime.Day, Sky = WalkSky.Sunny,
                                Traits = new[] { TraitKind.Playful }, Critter = (int)WalkCritter.Butterfly, Big = true },
            new WalkMomentDef { Kind = WalkMoment.Dandelion, Name = "thổi bồ công anh bay", Times = Daylight, Sky = WalkSky.Windy,
                                Traits = new[] { TraitKind.Playful }, Keepsakes = new[] { WalkKeepsake.DryDandelion }, Big = true },
            new WalkMomentDef { Kind = WalkMoment.WatchFish, Name = "ngắm cá dưới suối", Times = Daylight, Traits = new[] { TraitKind.Curious },
                                Critter = (int)WalkCritter.Fish, Keepsakes = new[] { WalkKeepsake.SnailShell, WalkKeepsake.RoundPebble } },
            new WalkMomentDef { Kind = WalkMoment.DrinkStream, Name = "uống nước suối", Keepsakes = new[] { WalkKeepsake.WhitePebble } },
            new WalkMomentDef { Kind = WalkMoment.RollInGrass, Name = "lăn trên cỏ phơi nắng", Times = 1 << (int)WalkTime.Day, Sky = WalkSky.Sunny,
                                Traits = new[] { TraitKind.Lazy } },
            new WalkMomentDef { Kind = WalkMoment.ClawTree, Name = "mài vuốt vào thân cây", Traits = new[] { TraitKind.Competitive, TraitKind.Brave },
                                Keepsakes = new[] { WalkKeepsake.PineNeedle, WalkKeepsake.Acorn } },
            new WalkMomentDef { Kind = WalkMoment.DuckParade, Name = "ngồi đợi vịt mẹ dẫn vịt con qua đường",
                                Times = Daylight,
                                Traits = new[] { TraitKind.Clingy }, Critter = (int)WalkCritter.Duck, Keepsakes = new[] { WalkKeepsake.DuckFeather }, Big = true },
            new WalkMomentDef { Kind = WalkMoment.RabbitFollow, Name = "đi theo bạn thỏ", Times = Daylight, Traits = new[] { TraitKind.Curious, TraitKind.Brave },
                                Critter = (int)WalkCritter.Rabbit, Big = true },
            new WalkMomentDef { Kind = WalkMoment.SquirrelPinecone, Name = "bắt quả thông bạn sóc thả xuống", Times = Daylight,
                                Traits = new[] { TraitKind.Playful }, Critter = (int)WalkCritter.Squirrel, Keepsakes = new[] { WalkKeepsake.Pinecone }, Big = true },
            new WalkMomentDef { Kind = WalkMoment.FrogJump, Name = "nhìn bạn ếch nhảy xuống suối",
                                Times = (1 << (int)WalkTime.Sunset) | Dark, Traits = new[] { TraitKind.Curious }, Critter = (int)WalkCritter.Frog },
            new WalkMomentDef { Kind = WalkMoment.PounceLeaf, Name = "vồ lá rơi", Sky = WalkSky.Windy, Traits = new[] { TraitKind.Playful },
                                Keepsakes = new[] { WalkKeepsake.MapleLeaf } },
            new WalkMomentDef { Kind = WalkMoment.PounceFirefly, Name = "vồ đom đóm", Times = Dark, Traits = new[] { TraitKind.Playful },
                                Critter = (int)WalkCritter.Firefly, Big = true },
            new WalkMomentDef { Kind = WalkMoment.RainShelter, Name = "trú mưa dưới gốc cây", Sky = WalkSky.Rain, Keepsakes = new[] { WalkKeepsake.WillowTwig } },
            new WalkMomentDef { Kind = WalkMoment.ShootingStar, Name = "ngắm sao băng", Times = Dark, Sky = WalkSky.Clear, Rare = true, Big = true,
                                Keepsakes = new[] { WalkKeepsake.GlowStone } },
            new WalkMomentDef { Kind = WalkMoment.Rainbow, Name = "ngắm cầu vồng sau mưa", Times = Daylight, Sky = WalkSky.AfterRain, Rare = true, Big = true },
            new WalkMomentDef { Kind = WalkMoment.Deer, Name = "đứng im nhìn bạn nai ở bìa rừng", Times = 1 << (int)WalkTime.Dawn, Rare = true, Big = true,
                                Traits = new[] { TraitKind.Clingy }, Critter = (int)WalkCritter.Deer },
        };

        public static readonly string[] CritterNames = { "bướm", "thỏ", "vịt", "sóc", "ếch", "cá", "nai", "đom đóm" };

        public static readonly string[] KeepsakeNames =
        {
            "lá phong đỏ", "lá thông", "sỏi tròn", "sỏi trắng", "lông vịt", "quả thông", "bồ công anh khô", "vỏ ốc suối",
            "hoa dại ép", "nhánh liễu", "hạt sồi", "đá sáng",
        };

        /// <summary>Kỷ vật hiếm (chỉ có ở khoảnh khắc hiếm).</summary>
        public static bool RareKeepsake(int k) => k == (int)WalkKeepsake.GlowStone;

        public static int MomentCount => Moments.Length;
        public static int CritterCount => CritterNames.Length;
        public static int KeepsakeCount => KeepsakeNames.Length;

        public static WalkMomentDef Moment(int m) => Moments[Math.Max(0, Math.Min(Moments.Length - 1, m))];

        public static string RouteName(int route) => RouteNames[Math.Max(0, Math.Min(RouteNames.Length - 1, route))];

        public static string MomentName(int m) => m >= 0 && m < Moments.Length ? Moments[m].Name : "đi dạo";

        public static string CritterName(int c) => c >= 0 && c < CritterNames.Length ? CritterNames[c] : "bạn nhỏ";

        public static string KeepsakeName(int k) => k >= 0 && k < KeepsakeNames.Length ? KeepsakeNames[k] : null;

        /// <summary>Khung giờ của 1 giờ trên máy (0..23, có phút lẻ).</summary>
        public static WalkTime TimeOf(float hour)
        {
            hour = ((hour % 24f) + 24f) % 24f;
            if (hour >= 5f && hour < 8f) return WalkTime.Dawn;
            if (hour >= 8f && hour < 16f) return WalkTime.Day;
            if (hour >= 16f && hour < 18.5f) return WalkTime.Sunset;
            if (hour >= 18.5f && hour < 22f) return WalkTime.Evening;
            return WalkTime.Night;
        }

        /// <summary>Khoảnh khắc có hợp khung giờ không.</summary>
        public static bool FitsTime(WalkMomentDef d, WalkTime t) => d.Times == 0 || (d.Times & (1 << (int)t)) != 0;
    }
}
