using System;

namespace PawFit.Pet
{
    // Phase 19 · Hệ loài thú Gen 1. Số của mỗi enum = mã lưu trong DNA / file lưu: KHÔNG đổi thứ tự, thêm mới thì thêm ở cuối.

    /// <summary>12 loài thú Gen 1.</summary>
    public enum Species
    {
        Cat = 0, Dog = 1, Tiger = 2, Fox = 3, Rabbit = 4, Bear = 5,
        Chicken = 6, Sparrow = 7, Eagle = 8, Snake = 9, Turtle = 10, Dragon = 11,
    }

    /// <summary>
    /// Dáng thân = 1 bộ xương chuẩn (tên xương cố định trong <see cref="SpeciesBones"/>). Model ngoài (tool gen 3D) chỉ cần có
    /// đúng tên xương của dáng thân đó là game tự chạy được mọi chuyển động.
    /// </summary>
    public enum BodyPlan
    {
        Quadruped = 0,   // 4 chân + đuôi (mèo, chó, hổ, cáo, gấu)
        Hopper = 1,      // 4 chân, chân sau to, nhảy cóc (thỏ)
        GroundBird = 2,  // 2 chân + 2 cánh nhỏ, đi lạch bạch, bay ngắn (gà)
        Flyer = 3,       // 2 chân + 2 cánh, bay (chim sẻ, đại bàng)
        Serpent = 4,     // không chân, thân nhiều đốt (rắn)
        Shelled = 5,     // 4 chân ngắn + mai, rụt đầu (rùa)
        Dragon = 6,      // 4 chân + 2 cánh + cổ dài + đuôi dài (rồng)
    }

    /// <summary>Cách di chuyển trong vườn / trận.</summary>
    public enum Locomotion { Walk = 0, Lumber = 1, Hop = 2, Waddle = 3, Fly = 4, Slither = 5, Crawl = 6 }

    /// <summary>Độ hiếm (tỉ lệ nở / gặp).</summary>
    public enum Rarity { Common = 0, Uncommon = 1, Rare = 2, Epic = 3, Legendary = 4 }

    /// <summary>Kiểu ra đòn: hoạt cảnh thân + chân + đầu + cánh + đuôi (không phải cả người lao tới cứng đờ).</summary>
    public enum AttackMotion
    {
        Bite = 0,        // vươn cổ, há miệng táp
        ClawSwipe = 1,   // nhổm người, giơ chân trước cào chéo
        DoubleClaw = 2,  // cào trái rồi cào phải
        Pounce = 3,      // hạ thấp người, vồ tới bằng 2 chân trước
        Tackle = 4,      // cúi đầu húc vai
        Peck = 5,        // mổ nhanh liên tiếp
        WingBuffet = 6,  // dang cánh đập mạnh tạo gió
        TalonDive = 7,   // bay lên rồi bổ móng xuống
        TailWhip = 8,    // xoay người quất đuôi
        Kick = 9,        // đá hậu / đá cựa
        CoilStrike = 10, // cuộn chữ S rồi phóng đầu tới
        Constrict = 11,  // trườn tới quấn siết
        ShellSpin = 12,  // rụt vào mai, xoay tròn lao tới
        BodySlam = 13,   // đứng thẳng dậy rồi đập cả người xuống
        Breath = 14,     // ngẩng đầu, há miệng phun (lửa / nước / ánh sáng...)
        Roar = 15,       // gầm (sóng âm)
        HopStomp = 16,   // nhảy cao rồi đạp xuống

        // Phase 20: dáng tung chiêu riêng theo loài
        Gaze = 17,          // nhìn chằm chằm, mắt lóe sáng (rắn hóa đá, mèo mắt thần)
        FeatherVolley = 18, // 2 cánh quét ra trước phóng lông vũ
        Spit = 19,          // ngửa cổ ra sau rồi phun (rắn phun nọc / nham thạch)
        WingStorm = 20,     // bay vút lên, đập cánh thật mạnh tạo lốc
        Spin = 21,          // cuộn người xoay tròn (mèo xoay đuôi)
        Stalk = 22,         // hạ thấp người rình rồi bật lao tới (hổ)
    }

    /// <summary>Kiểu thủ: giáp / thế thủ bám theo thân thú (thay vòng khiên tròn bọc quanh người).</summary>
    public enum DefenseStyle
    {
        FurPlates = 0,     // mảnh giáp gắn lưng / vai / đầu / chân (thú có lông)
        FeatherShield = 1, // xù lông + 2 cánh khép trước ngực, lông vũ cứng ánh kim
        WingWrap = 2,      // cánh lớn khép kín trước người
        ShellGuard = 3,    // rụt đầu chân vào mai, mai sáng lên
        ScaleHarden = 4,   // vảy cứng ánh kim chạy dọc thân + cuộn người
        HideArmor = 5,     // da dày + mảnh giáp to (gấu, rồng)
    }

    /// <summary>Cách ăn.</summary>
    public enum EatStyle { Chew = 0, Lap = 1, Nibble = 2, Peck = 3, Gulp = 4, Tear = 5 }

    /// <summary>Tiếng kêu (App chọn âm thanh / cao độ theo đây).</summary>
    public enum PetVoice { Meow = 0, Bark = 1, Roar = 2, Yip = 3, Squeak = 4, Growl = 5, Cluck = 6, Chirp = 7, Screech = 8, Hiss = 9, Grunt = 10, DragonRoar = 11 }

    /// <summary>Tập tính lúc rảnh trong vườn.</summary>
    public enum IdleAct
    {
        Groom = 0, Stretch = 1, TailFlick = 2, Sniff = 3, Scratch = 4, Dig = 5, Howl = 6, Pace = 7, ThumpFoot = 8, EarTwitch = 9,
        PeckGround = 10, Preen = 11, Crow = 12, Sing = 13, ScanAround = 14, SpreadWings = 15, TongueFlick = 16, CoilRest = 17,
        Sway = 18, Retract = 19, Sunbathe = 20, SmokePuff = 21, TailSweep = 22, Sit = 23, RollOver = 24,

        /// <summary>Phase 20.5: chồm lên thân cây mài vuốt (mèo, hổ, gấu) — tập tính vườn, không nằm trong danh sách tập tính rảnh.</summary>
        ClawTree = 25,
    }

    /// <summary>Loại sát thương theo thời gian của đòn (lửa đốt, nọc độc, chảy máu, giá rét).</summary>
    public enum DotKind { Fire = 0, Poison = 1, Bleed = 2, Frost = 3 }

    /// <summary>Nét đặc biệt của 1 biến thể (cờ bit; 1 biến thể có thể có nhiều nét).</summary>
    [Flags]
    public enum VariantFeature
    {
        None = 0,
        FireTail = 1 << 0,       // đuôi bốc lửa
        FlameMane = 1 << 1,      // bờm lửa
        FlameWings = 1 << 2,     // cánh lửa
        EmberMarks = 1 << 3,     // vằn / đốm than hồng
        FrostCoat = 1 << 4,      // lông / vảy phủ băng
        WaterFins = 1 << 5,      // vây nước
        StarGlow = 1 << 6,       // đốm sao phát sáng
        Halo = 1 << 7,           // vòng sáng sau đầu
        LightningMarks = 1 << 8, // vằn tia sét
        ShadowWisps = 1 << 9,    // khói bóng tối bay quanh
        GlowEyes = 1 << 10,      // mắt phát sáng
        MetalPlates = 1 << 11,   // tấm thép trên thân
        MetalClaws = 1 << 12,    // móng / cựa thép
        TwinHeads = 1 << 13,     // 2 đầu
        ThreeHeads = 1 << 14,    // 3 đầu
        NineTails = 1 << 15,     // 9 đuôi (cửu vĩ hồ)
        UnicornHorn = 1 << 16,   // 1 sừng kỳ lân
        CobraHood = 1 << 17,     // mang bành hổ mang
        CrystalShell = 1 << 18,  // mai pha lê
        LavaShell = 1 << 19,     // mai nham thạch
        WhiteCoat = 1 << 20,     // lông trắng (hổ trắng, cáo tuyết...)
        Panda = 1 << 21,         // lông đen trắng gấu trúc
        Silkie = 1 << 22,        // lông xù bông (gà ác)
        Phoenix = 1 << 23,       // lông đuôi phượng dài
        Whiskers = 1 << 24,      // râu rồng (rồng phương Đông)
        Mane = 1 << 25,          // bờm lông thường

        // Phase 20: kiểu lông / dòng máu (biến thể DNA giờ là kiểu lông, hệ do tiến hóa quyết định)
        Calico = 1 << 26,        // tam thể: mảng trắng / cam / đen
        Points = 1 << 27,        // kiểu Xiêm: mặt, tai, chân, đuôi sẫm màu
        SaberTeeth = 1 << 28,    // răng nanh kiếm (hổ răng kiếm)
    }

    /// <summary>Hệ số chỉ số theo loài (nhân vào HP / ATK / DEF / SPD trong trận + hiện ở sổ tay).</summary>
    public readonly struct StatMul
    {
        public readonly float Hp, Atk, Def, Spd;

        public StatMul(float hp, float atk, float def, float spd)
        {
            Hp = hp;
            Atk = atk;
            Def = def;
            Spd = spd;
        }

        public static readonly StatMul One = new StatMul(1f, 1f, 1f, 1f);

        /// <summary>Tích 4 hệ số (chỉ để tham khảo: cân bằng thật đo bằng Tools/BattleBalance — trong trận máu / công đáng giá hơn thủ / tốc độ).</summary>
        public float Product => Hp * Atk * Def * Spd;
    }

    /// <summary>
    /// Đặc trưng chiến đấu riêng của loài (không đổi luật chung, chỉ chỉnh số): đòn nhanh mấy nhát, đòn có gây sát thương theo
    /// thời gian không, thế thủ đỡ được bao nhiêu, nhảy / né lâu nhanh bao nhiêu.
    /// </summary>
    public sealed class CombatTraits
    {
        /// <summary>Đòn nhanh (chạm) đánh mấy nhát (mổ liên hoàn, cào 2 chân...); tổng sát thương nhân thêm QuickTotal.</summary>
        public int QuickHits = 1;
        public float QuickTotal = 1f;

        /// <summary>Hệ số sát thương đòn mạnh (giữ rồi thả) / bổ xuống từ trên cao.</summary>
        public float HeavyMul = 1f, DiveMul = 1f;

        /// <summary>
        /// Đòn nhanh / đòn mạnh có gây sát thương theo thời gian không: tỉ lệ 0..1 mỗi nhát trúng, loại (độc / chảy máu / băng giá / lửa),
        /// mỗi giây mất DotPerSecond × sát thương cả đòn đó, kéo dài DotSeconds giây (không đỡ được; dính lại chỉ kéo dài, không cộng dồn).
        /// </summary>
        public float QuickDotChance, HeavyDotChance;
        public DotKind Dot = DotKind.Bleed;
        public float DotPerSecond = 0.25f, DotSeconds = 2.5f;

        /// <summary>Đòn mạnh có làm choáng không (tỉ lệ, mấy giây).</summary>
        public float HeavyStunChance, StunSeconds = 0.6f;

        /// <summary>Thế thủ (vuốt xuống) chặn bớt sát thương nhân hệ số này (&lt; 1 = chặn tốt hơn) + dội lại bao nhiêu % đòn đã chặn.</summary>
        public float GuardTaken = 1f, GuardReflect;

        /// <summary>Thời gian ở trên không khi nhảy / thời gian chờ né lại (nhân hệ số).</summary>
        public float AirTime = 1f, DodgeCooldown = 1f;

        /// <summary>Né được thêm bao nhiêu % đòn dưới đất khi đang bay (chim) — 0 = không bay.</summary>
        public float FlyEvade;
    }

    /// <summary>
    /// 1 biến thể của loài (DNA "Variant") = kiểu lông / dòng máu (Phase 20): tên, nét đặc biệt (tam thể, 3 đầu, 9 đuôi...), bảng màu lúc bé,
    /// độ hiếm. KHÔNG quyết định hệ nữa: hệ (dạng Adult) do tiến hóa quyết định, xem <see cref="SpeciesForms"/>.
    /// </summary>
    public sealed class SpeciesVariant
    {
        public int Index;
        public string Name;

        /// <summary>Tên dòng máu đặc biệt (vd "Cửu Vĩ", "Tam Đầu") hiện kèm tên dạng khi lớn; null = kiểu lông thường.</summary>
        public string Bloodline;

        public VariantFeature Features;
        public Rarity Rarity;

        /// <summary>Trọng số khi nở trong cùng loài (số càng lớn càng hay gặp).</summary>
        public int Weight;

        /// <summary>Màu lúc bé (trước khi hệ đổi màu): chính / phụ (bụng, mõm) / nhấn (móng, sừng, mỏ, hoa văn) dạng #RRGGBB. Trống = theo bảng màu của loài.</summary>
        public string Main, Second, Accent;

        /// <summary>1 câu giới thiệu (sổ tay / thẻ nở trứng).</summary>
        public string Blurb;

        /// <summary>Đặc trưng chiến đấu riêng của biến thể (vd 3 đầu = mổ 3 nhát). null = dùng của loài.</summary>
        public CombatTraits Combat;

        public bool Has(VariantFeature f) => (Features & f) != 0;

        /// <summary>Số đầu (1, 2 hoặc 3).</summary>
        public int Heads => Has(VariantFeature.ThreeHeads) ? 3 : Has(VariantFeature.TwinHeads) ? 2 : 1;
    }

    /// <summary>1 loài: dáng thân, cách di chuyển, chỉ số, bộ đòn, kiểu thủ, cách ăn, tiếng kêu, tập tính, biến thể.</summary>
    public sealed class SpeciesDef
    {
        public Species Id;
        public string Name;
        public BodyPlan Plan;
        public Locomotion Move;
        public Rarity Rarity;

        /// <summary>Trọng số khi nở trứng (loài hiếm có trọng số nhỏ).</summary>
        public int Weight;

        public StatMul Stats = StatMul.One;
        public CombatTraits Combat = new CombatTraits();

        /// <summary>Đòn theo nút: chạm (nhanh), giữ rồi thả (mạnh), nhảy rồi vuốt xuống (bổ), tung chiêu hệ (dáng tung chiêu), Tuyệt chiêu.</summary>
        public AttackMotion Quick, Heavy, Dive, Cast, Ultimate;

        /// <summary>Tên đòn hiện trên màn (theo loài): đòn nhanh / đòn mạnh / bổ xuống.</summary>
        public string QuickName, HeavyName, DiveName;

        public DefenseStyle Defense;
        public EatStyle Eat;
        public PetVoice Voice;
        public IdleAct[] Idles = new IdleAct[0];

        /// <summary>Cỡ thân so với mèo (1 = bằng mèo; gấu, rồng to hơn; chim sẻ nhỏ hơn).</summary>
        public float Size = 1f;

        /// <summary>Bảng màu tự nhiên của loài (#RRGGBB) cho biến thể không có màu riêng: DNA chọn 1 màu trong bảng.</summary>
        public string[] Palette = new string[0];

        /// <summary>Có sừng theo gene không (mèo Gen 1 có sừng "fantasy", rồng luôn có sừng; chim / rắn không).</summary>
        public bool Horns;

        public SpeciesVariant[] Variants = new SpeciesVariant[0];

        /// <summary>1 câu giới thiệu loài.</summary>
        public string Blurb;

        public SpeciesVariant Variant(int index) =>
            Variants.Length == 0 ? null : Variants[Math.Max(0, Math.Min(Variants.Length - 1, index))];

        public bool Flies => Move == Locomotion.Fly;
    }
}
