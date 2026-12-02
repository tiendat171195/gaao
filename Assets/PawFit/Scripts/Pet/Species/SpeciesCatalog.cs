using System;
using PawFit.Core;

namespace PawFit.Pet
{
    /// <summary>
    /// Danh mục 12 loài thú Gen 1 (Phase 19, C# thuần, dùng chung máy chủ): dáng thân, cách di chuyển, chỉ số theo loài (tích ≈ 1:
    /// mạnh chỗ này thì yếu chỗ kia; Rồng hiếm nhỉnh hơn ~6%), bộ đòn (kiểu hoạt cảnh + tên đòn), đặc trưng chiến đấu, kiểu thủ, cách ăn,
    /// tiếng kêu, tập tính, bảng màu và 6 biến thể mỗi loài (Phase 20: kiểu lông / dòng máu + màu lúc bé + độ hiếm; hệ do tiến hóa quyết định,
    /// mỗi loài × hệ là 1 dạng riêng ở <see cref="SpeciesForms"/>). Sửa số ở đây, không phải sửa code.
    /// Loài / biến thể lưu bằng số trong DNA: thêm mới thì thêm ở cuối, không đổi thứ tự.
    /// </summary>
    public static class SpeciesCatalog
    {
        /// <summary>8 màu nhấn (gene Accent): móng, sừng, mỏ, viền lông, hoa văn.</summary>
        public static readonly string[] AccentColors = { "#FFD15C", "#FFFFFF", "#2B2730", "#E8553F", "#4FA7E8", "#5CC48A", "#A98BF0", "#F59BC1" };

        public static readonly SpeciesDef[] All = Build();

        public static bool IsKnown(int species) => species >= 0 && species < All.Length;

        public static SpeciesDef Get(Species s) => All[IsKnown((int)s) ? (int)s : 0];

        public static SpeciesDef Of(PetDna dna) => Get(dna != null ? (Species)dna.Species : Species.Cat);

        public static SpeciesVariant VariantOf(PetDna dna) => Of(dna).Variant(dna?.Variant ?? 0);

        /// <summary>Tên kiểu lông / dòng của bé (vd "Mèo Mướp", "Tam Đầu Ưng"). Từ Adult tên hiện là tên dạng: xem <see cref="SpeciesForms.DisplayName"/>.</summary>
        public static string NameOf(PetDna dna) => VariantOf(dna)?.Name ?? Of(dna).Name;

        /// <summary>Độ hiếm hiện cho bạn = loài hoặc biến thể, cái nào hiếm hơn.</summary>
        public static Rarity RarityOf(PetDna dna)
        {
            SpeciesDef s = Of(dna);
            SpeciesVariant v = VariantOf(dna);
            return v != null && v.Rarity > s.Rarity ? v.Rarity : s.Rarity;
        }

        /// <summary>Đặc trưng chiến đấu: biến thể có bộ riêng (vd 3 đầu) thì dùng bộ đó, không thì của loài.</summary>
        public static CombatTraits CombatOf(Species s, int variant)
        {
            SpeciesDef d = Get(s);
            return d.Variant(variant)?.Combat ?? d.Combat;
        }

        public static string RarityName(Rarity r) =>
            r == Rarity.Legendary ? "Huyền thoại" : r == Rarity.Epic ? "Sử thi" : r == Rarity.Rare ? "Hiếm" : r == Rarity.Uncommon ? "Khá hiếm" : "Thường";

        /// <summary>Chọn loài khi nở trứng theo trọng số (Rồng ≈ 1%).</summary>
        public static Species RollSpecies(IRandom rng)
        {
            int total = 0;
            foreach (SpeciesDef d in All) total += d.Weight;
            int r = rng.Next(Math.Max(1, total));
            foreach (SpeciesDef d in All)
            {
                if (r < d.Weight) return d.Id;
                r -= d.Weight;
            }
            return Species.Cat;
        }

        /// <summary>Chọn biến thể trong loài theo trọng số.</summary>
        public static int RollVariant(Species s, IRandom rng)
        {
            SpeciesDef d = Get(s);
            int total = 0;
            foreach (SpeciesVariant v in d.Variants) total += v.Weight;
            int r = rng.Next(Math.Max(1, total));
            foreach (SpeciesVariant v in d.Variants)
            {
                if (r < v.Weight) return v.Index;
                r -= v.Weight;
            }
            return 0;
        }

        // ================================================================== số liệu

        private static SpeciesDef[] Build()
        {
            var list = new SpeciesDef[12];

            list[(int)Species.Cat] = new SpeciesDef
            {
                Id = Species.Cat, Name = "Mèo", Plan = BodyPlan.Quadruped, Move = Locomotion.Walk, Rarity = Rarity.Common, Weight = 14,
                Stats = new StatMul(1f, 1.05f, 0.95f, 1.12f), Size = 1f, Horns = true,
                Combat = new CombatTraits { QuickDotChance = 0.15f, Dot = DotKind.Bleed, DotPerSecond = 0.25f, DotSeconds = 2f, DodgeCooldown = 0.9f },
                Quick = AttackMotion.ClawSwipe, Heavy = AttackMotion.Pounce, Dive = AttackMotion.Pounce, Cast = AttackMotion.TailWhip, Ultimate = AttackMotion.DoubleClaw,
                QuickName = "Cào", HeavyName = "Vồ", DiveName = "Vồ từ trên",
                Defense = DefenseStyle.FurPlates, Eat = EatStyle.Chew, Voice = PetVoice.Meow,
                Idles = new[] { IdleAct.Groom, IdleAct.Stretch, IdleAct.TailFlick, IdleAct.RollOver },
                Palette = new[] { "#F2A65A", "#F6E3C7", "#9AA3AD", "#C2B6A6", "#F4F1EC", "#E8B07A" },
                Blurb = "Lanh lẹ, né giỏi; cào trúng hay để lại vết xước rỉ máu.",
                Variants = new[]
                {
                    V(0, "Mèo Mướp", VariantFeature.None, Rarity.Common, 40, null, null, null, "Mèo mướp vằn quen thuộc; lớn lên thành dạng nào là do bạn chăm và tập."),
                    V(1, "Mèo Tam Thể", VariantFeature.Calico, Rarity.Uncommon, 14, "#F6F1EA", "#FFFFFF", "#E8944A", "Lông 3 màu trắng, cam, đen: mỗi bé 1 kiểu mảng không đụng hàng."),
                    V(2, "Mèo Xiêm", VariantFeature.Points, Rarity.Uncommon, 14, "#F2E4CF", "#FFF8EE", "#5B4636", "Thân kem, mặt tai chân đuôi sẫm màu, mắt xanh biếc."),
                    V(3, "Mèo Mun", VariantFeature.None, Rarity.Rare, 8, "#34303A", "#4A4552", "#FFD15C", "Đen tuyền bóng mượt, mắt vàng như 2 đồng xu."),
                    V(4, "Mèo Tuyết", VariantFeature.WhiteCoat, Rarity.Rare, 8, "#F7F5F2", "#FFFFFF", "#9ACBEB", "Trắng như bông, có bé 2 mắt 2 màu."),
                    V(5, "Linh Miêu", VariantFeature.Mane, Rarity.Epic, 4, "#C9A06E", "#F2E2C8", "#3A2E26", "Mèo rừng quý hiếm: bờm má xù, chóp tai có túm lông.", bloodline: "Linh Miêu"),
                },
            };

            list[(int)Species.Dog] = new SpeciesDef
            {
                Id = Species.Dog, Name = "Chó", Plan = BodyPlan.Quadruped, Move = Locomotion.Walk, Rarity = Rarity.Common, Weight = 14,
                Stats = new StatMul(1.06f, 1.01f, 1f, 0.92f), Size = 1.05f,
                Combat = new CombatTraits { HeavyMul = 1.1f, HeavyStunChance = 0.1f, GuardTaken = 0.92f },
                Quick = AttackMotion.Bite, Heavy = AttackMotion.Tackle, Dive = AttackMotion.Pounce, Cast = AttackMotion.Roar, Ultimate = AttackMotion.Bite,
                QuickName = "Cắn", HeavyName = "Húc vai", DiveName = "Vồ cắn",
                Defense = DefenseStyle.FurPlates, Eat = EatStyle.Chew, Voice = PetVoice.Bark,
                Idles = new[] { IdleAct.Sniff, IdleAct.Scratch, IdleAct.Dig, IdleAct.Howl },
                Palette = new[] { "#E39A57", "#E8C27A", "#F2EEE6", "#9C6B4A", "#A39E9A" },
                Blurb = "Bền bỉ, húc vai đủ lực có thể làm đối thủ choáng.",
                Variants = new[]
                {
                    V(0, "Cún Vàng", VariantFeature.None, Rarity.Common, 40, null, null, null, "Cún nhà trung thành; lớn lên thành dạng nào là do bạn chăm và tập."),
                    V(1, "Chó Đốm", VariantFeature.None, Rarity.Uncommon, 14, "#F4F1EC", "#FFFFFF", "#2E2A30", "Lông trắng lốm đốm đen, chạy nhanh như gió."),
                    V(2, "Husky", VariantFeature.None, Rarity.Uncommon, 14, "#8FA7BF", "#F4F7FA", "#7FD0F5", "Mắt xanh, mặt nạ trắng, thích hú."),
                    V(3, "Chó Mực", VariantFeature.None, Rarity.Rare, 8, "#2E2A30", "#4A4550", "#E8B07A", "Đen bóng, khôn lanh, giữ nhà giỏi."),
                    V(4, "Chó Lông Xù", VariantFeature.None, Rarity.Rare, 8, "#EAD3A8", "#FFF6E6", "#B07A47", "Lông xù như cục bông biết chạy."),
                    V(5, "Sói Xám", VariantFeature.Mane, Rarity.Epic, 4, "#8C8A86", "#E4E1DC", "#4A4744", "Dòng sói hoang: bờm cổ dày, mắt vàng sắc.", bloodline: "Sói"),
                },
            };

            list[(int)Species.Tiger] = new SpeciesDef
            {
                Id = Species.Tiger, Name = "Hổ", Plan = BodyPlan.Quadruped, Move = Locomotion.Walk, Rarity = Rarity.Uncommon, Weight = 7,
                Stats = new StatMul(0.93f, 1.07f, 0.92f, 0.95f), Size = 1.25f,
                Combat = new CombatTraits { QuickHits = 2, QuickTotal = 1.05f, QuickDotChance = 0.2f, Dot = DotKind.Bleed, DotPerSecond = 0.25f, DotSeconds = 2f, HeavyMul = 1.08f },
                Quick = AttackMotion.DoubleClaw, Heavy = AttackMotion.Pounce, Dive = AttackMotion.Pounce, Cast = AttackMotion.Roar, Ultimate = AttackMotion.TailWhip,
                QuickName = "Cào đôi", HeavyName = "Vồ mồi", DiveName = "Vồ từ trên",
                Defense = DefenseStyle.FurPlates, Eat = EatStyle.Tear, Voice = PetVoice.Roar,
                Idles = new[] { IdleAct.Stretch, IdleAct.Pace, IdleAct.Groom, IdleAct.Sit },
                Palette = new[] { "#EE8B2F", "#E9A23B", "#D9772A" },
                Blurb = "Đánh mạnh: cào 2 chân liên tiếp, vồ mồi rất đau, quất đuôi khi tung Tuyệt chiêu.",
                Variants = new[]
                {
                    V(0, "Hổ Vằn", VariantFeature.None, Rarity.Uncommon, 30, null, null, null, "Chúa sơn lâm tí hon; lớn lên thành dạng nào là do bạn chăm và tập."),
                    V(1, "Hổ Trắng", VariantFeature.WhiteCoat, Rarity.Rare, 12, "#F2F4F7", "#FFFFFF", "#2F3440", "Lông trắng vằn đen, cực hiếm trong rừng."),
                    V(2, "Hổ Vàng", VariantFeature.None, Rarity.Rare, 12, "#F2C25A", "#FFF1CF", "#A0702A", "Lông vàng nhạt vằn nâu, hiền mà oai."),
                    V(3, "Hổ Đen", VariantFeature.None, Rarity.Epic, 6, "#2E2A2E", "#4A444A", "#151215", "Vằn đen trên nền đen, chỉ thấy rõ khi có nắng."),
                    V(4, "Hổ Tuyết", VariantFeature.None, Rarity.Rare, 10, "#D9D4CC", "#F7F4EF", "#5C5650", "Lông xám bạc đốm hoa, đuôi dài xù như báo tuyết."),
                    new SpeciesVariant
                    {
                        Index = 5, Name = "Hổ Răng Kiếm", Features = VariantFeature.SaberTeeth, Rarity = Rarity.Legendary, Weight = 3,
                        Main = "#D59A55", Second = "#F6E3C4", Accent = "#5A3A22", Blurb = "Dòng hổ cổ đại: 2 răng nanh dài như kiếm, cắn là rách da.", Bloodline = "Răng Kiếm",
                        Combat = new CombatTraits { QuickHits = 2, QuickTotal = 1.05f, QuickDotChance = 0.28f, Dot = DotKind.Bleed, DotPerSecond = 0.25f, DotSeconds = 2.2f, HeavyMul = 1.1f },
                    },
                },
            };

            list[(int)Species.Fox] = new SpeciesDef
            {
                Id = Species.Fox, Name = "Cáo", Plan = BodyPlan.Quadruped, Move = Locomotion.Walk, Rarity = Rarity.Common, Weight = 11,
                Stats = new StatMul(1f, 1.09f, 0.92f, 1.18f), Size = 0.95f,
                Combat = new CombatTraits { DodgeCooldown = 0.8f, QuickTotal = 0.98f },
                Quick = AttackMotion.Bite, Heavy = AttackMotion.Pounce, Dive = AttackMotion.HopStomp, Cast = AttackMotion.TailWhip, Ultimate = AttackMotion.TailWhip,
                QuickName = "Táp", HeavyName = "Nhảy vồ", DiveName = "Đạp từ trên",
                Defense = DefenseStyle.FurPlates, Eat = EatStyle.Nibble, Voice = PetVoice.Yip,
                Idles = new[] { IdleAct.Sniff, IdleAct.TailFlick, IdleAct.EarTwitch, IdleAct.Dig },
                Palette = new[] { "#E36A2E", "#EF8C3C", "#D9622B" },
                Blurb = "Nhanh nhẹn, né lại rất nhanh; vẫy đuôi tung chiêu.",
                Variants = new[]
                {
                    V(0, "Cáo Đỏ", VariantFeature.None, Rarity.Common, 40, null, null, null, "Cáo lửa đỏ tinh ranh; lớn lên thành dạng nào là do bạn chăm và tập."),
                    V(1, "Cáo Tuyết", VariantFeature.WhiteCoat, Rarity.Uncommon, 14, "#EEF3F8", "#FFFFFF", "#8DC9EB", "Trắng muốt, đuôi to như chiếc khăn quàng."),
                    V(2, "Cáo Sa Mạc", VariantFeature.None, Rarity.Uncommon, 14, "#E8C79A", "#FFF3DE", "#B07A47", "Tai to như 2 chiếc lá, nghe được cả tiếng sâu bò."),
                    V(3, "Cáo Bạc", VariantFeature.None, Rarity.Rare, 8, "#7C7F88", "#D9DCE2", "#2F3238", "Lông xám bạc ánh kim, chóp đuôi trắng."),
                    V(4, "Cáo Đen", VariantFeature.None, Rarity.Rare, 8, "#2F2B30", "#4D4850", "#E8E2D8", "Đen tuyền, chóp đuôi trắng như ngọn nến."),
                    V(5, "Cửu Vĩ Hồ", VariantFeature.NineTails | VariantFeature.Halo, Rarity.Legendary, 1, "#FFF4E8", "#FFFFFF", "#FF6B4A", "Hồ ly 9 đuôi trong truyền thuyết.", bloodline: "Cửu Vĩ"),
                },
            };

            list[(int)Species.Rabbit] = new SpeciesDef
            {
                Id = Species.Rabbit, Name = "Thỏ", Plan = BodyPlan.Hopper, Move = Locomotion.Hop, Rarity = Rarity.Common, Weight = 11,
                Stats = new StatMul(1.05f, 1.01f, 0.95f, 1.2f), Size = 0.85f,
                Combat = new CombatTraits { AirTime = 1.2f, DiveMul = 1.18f, DodgeCooldown = 0.9f },
                Quick = AttackMotion.Kick, Heavy = AttackMotion.HopStomp, Dive = AttackMotion.HopStomp, Cast = AttackMotion.Kick, Ultimate = AttackMotion.HopStomp,
                QuickName = "Đá hậu", HeavyName = "Nhảy đạp", DiveName = "Đạp sao băng",
                Defense = DefenseStyle.FurPlates, Eat = EatStyle.Nibble, Voice = PetVoice.Squeak,
                Idles = new[] { IdleAct.ThumpFoot, IdleAct.EarTwitch, IdleAct.Groom, IdleAct.Sit },
                Palette = new[] { "#F6F2EE", "#B98A63", "#A9A6AE", "#EEDCC0" },
                Blurb = "Nhảy cao, ở trên không lâu; đạp từ trên xuống cực mạnh.",
                Variants = new[]
                {
                    V(0, "Thỏ Bông", VariantFeature.None, Rarity.Common, 40, null, null, null, "Cục bông biết nhảy; lớn lên thành dạng nào là do bạn chăm và tập."),
                    V(1, "Thỏ Nâu", VariantFeature.None, Rarity.Uncommon, 14, "#B98A63", "#F2E2CF", "#6E4A33", "Lông nâu như đất rừng, nhảy cực xa."),
                    V(2, "Thỏ Tai Cụp", VariantFeature.None, Rarity.Uncommon, 14, "#EEDCC0", "#FFFFFF", "#B98A63", "2 tai cụp xuống như chiếc mũ len."),
                    V(3, "Thỏ Đốm", VariantFeature.None, Rarity.Rare, 8, "#F6F2EE", "#FFFFFF", "#3A3438", "Trắng đốm đen như bò sữa tí hon."),
                    V(4, "Thỏ Xám", VariantFeature.None, Rarity.Rare, 8, "#A9A6AE", "#E9E7EC", "#5C5962", "Xám tro mềm mượt, mắt đen láy."),
                    V(5, "Thỏ Kỳ Lân", VariantFeature.UnicornHorn, Rarity.Epic, 4, "#FFF7FB", "#FFFFFF", "#F7B6E0", "1 sừng kỳ lân lấp lánh giữa trán.", bloodline: "Kỳ Lân"),
                },
            };

            list[(int)Species.Bear] = new SpeciesDef
            {
                Id = Species.Bear, Name = "Gấu", Plan = BodyPlan.Quadruped, Move = Locomotion.Lumber, Rarity = Rarity.Uncommon, Weight = 6,
                Stats = new StatMul(1.11f, 0.97f, 1.1f, 0.74f), Size = 1.35f,
                Combat = new CombatTraits { HeavyMul = 1.15f, HeavyStunChance = 0.15f, GuardTaken = 0.9f },
                Quick = AttackMotion.ClawSwipe, Heavy = AttackMotion.BodySlam, Dive = AttackMotion.BodySlam, Cast = AttackMotion.Roar, Ultimate = AttackMotion.BodySlam,
                QuickName = "Vả", HeavyName = "Đập người", DiveName = "Đè xuống",
                Defense = DefenseStyle.HideArmor, Eat = EatStyle.Chew, Voice = PetVoice.Growl,
                Idles = new[] { IdleAct.Scratch, IdleAct.Sit, IdleAct.Sniff, IdleAct.RollOver },
                Palette = new[] { "#8A5A3C", "#B07A47", "#6E4A33" },
                Blurb = "Trâu bò: máu dày, đứng dậy đập cả người xuống làm choáng.",
                Variants = new[]
                {
                    V(0, "Gấu Nâu", VariantFeature.None, Rarity.Uncommon, 30, null, null, null, "Gấu con mũm mĩm; lớn lên thành dạng nào là do bạn chăm và tập."),
                    V(1, "Gấu Trúc", VariantFeature.Panda, Rarity.Rare, 10, "#F5F3EF", "#FFFFFF", "#262326", "Hiền khô, ăn tre cả ngày.", bloodline: "Gấu Trúc"),
                    V(2, "Gấu Ngựa", VariantFeature.None, Rarity.Rare, 10, "#2B2628", "#F2E6C8", "#C9B48A", "Lông đen, ngực có vầng trăng khuyết màu kem."),
                    V(3, "Gấu Trắng", VariantFeature.WhiteCoat, Rarity.Rare, 10, "#F3F6F8", "#FFFFFF", "#7CC6E8", "Trắng tinh như tuyết."),
                    V(4, "Gấu Mật", VariantFeature.None, Rarity.Rare, 10, "#C98A3E", "#F6DDB0", "#6E4A23", "Lông màu mật ong, mũi thính tìm tổ ong giỏi."),
                    V(5, "Gấu Xám Khổng Lồ", VariantFeature.None, Rarity.Epic, 5, "#7A6A5E", "#CDBFB2", "#3E342E", "Gấu xám to gấp rưỡi bạn bè cùng tuổi."),
                },
            };

            list[(int)Species.Chicken] = new SpeciesDef
            {
                Id = Species.Chicken, Name = "Gà", Plan = BodyPlan.GroundBird, Move = Locomotion.Waddle, Rarity = Rarity.Common, Weight = 12,
                Stats = new StatMul(0.98f, 1.12f, 0.9f, 1.08f), Size = 0.85f,
                Combat = new CombatTraits { QuickHits = 2, AirTime = 1.1f, DiveMul = 1.05f },
                Quick = AttackMotion.Peck, Heavy = AttackMotion.Kick, Dive = AttackMotion.TalonDive, Cast = AttackMotion.WingBuffet, Ultimate = AttackMotion.Peck,
                QuickName = "Mổ liên hoàn", HeavyName = "Đá cựa", DiveName = "Vỗ cánh đạp",
                Defense = DefenseStyle.FeatherShield, Eat = EatStyle.Peck, Voice = PetVoice.Cluck,
                Idles = new[] { IdleAct.PeckGround, IdleAct.Scratch, IdleAct.Preen, IdleAct.Crow },
                Palette = new[] { "#F7F4EE", "#B5653A", "#E9C88E", "#E0A54A" },
                Blurb = "Mổ 2 phát liền, đá cựa đau điếng; vỗ cánh nhảy lâu.",
                Variants = new[]
                {
                    V(0, "Gà Ta", VariantFeature.None, Rarity.Common, 40, null, null, null, "Gà vườn chăm chỉ; lớn lên thành dạng nào là do bạn chăm và tập."),
                    V(1, "Gà Chọi", VariantFeature.None, Rarity.Uncommon, 14, "#B5453A", "#E9A65A", "#2B2420", "Gà chọi dáng đứng thẳng, máu chiến."),
                    V(2, "Gà Phượng Hoàng", VariantFeature.Phoenix, Rarity.Epic, 4, "#FFC94A", "#FFF0C2", "#FF5A36", "Lông đuôi dài thướt tha như phượng hoàng.", bloodline: "Phượng"),
                    V(3, "Gà Ác", VariantFeature.Silkie, Rarity.Rare, 8, "#2C2A30", "#4A4652", "#6FE3FF", "Lông xù bông đen tuyền.", bloodline: "Gà Ác"),
                    V(4, "Gà Tre", VariantFeature.None, Rarity.Uncommon, 14, "#D98A3A", "#F6D59A", "#2E5A3A", "Nhỏ xíu mà gáy to nhất xóm."),
                    V(5, "Gà Đông Tảo", VariantFeature.None, Rarity.Rare, 8, "#E9C88E", "#FFF3D6", "#B5653A", "Chân to như cột nhà, đá 1 phát rất đau."),
                },
            };

            list[(int)Species.Sparrow] = new SpeciesDef
            {
                Id = Species.Sparrow, Name = "Chim", Plan = BodyPlan.Flyer, Move = Locomotion.Fly, Rarity = Rarity.Common, Weight = 11,
                Stats = new StatMul(0.96f, 1.07f, 0.88f, 1.4f), Size = 0.7f,
                Combat = new CombatTraits { QuickHits = 2, QuickTotal = 0.95f, AirTime = 1.25f, FlyEvade = 0.12f },
                Quick = AttackMotion.Peck, Heavy = AttackMotion.WingBuffet, Dive = AttackMotion.TalonDive, Cast = AttackMotion.WingBuffet, Ultimate = AttackMotion.WingBuffet,
                QuickName = "Mổ", HeavyName = "Đập cánh", DiveName = "Lao mổ",
                Defense = DefenseStyle.FeatherShield, Eat = EatStyle.Peck, Voice = PetVoice.Chirp,
                Idles = new[] { IdleAct.Preen, IdleAct.Sing, IdleAct.PeckGround, IdleAct.SpreadWings },
                Palette = new[] { "#A9774D", "#8E7F72", "#B58B5E", "#7D6A5A" },
                Blurb = "Bay lượn khó trúng, rất nhanh nhưng máu mỏng.",
                Variants = new[]
                {
                    V(0, "Chim Sẻ", VariantFeature.None, Rarity.Common, 40, null, null, null, "Chim nhỏ líu lo; lớn lên thành dạng nào là do bạn chăm và tập."),
                    V(1, "Chim Sâu", VariantFeature.None, Rarity.Uncommon, 14, "#9CC452", "#F4F0C8", "#3B3B3B", "Xanh lá non, nhỏ nhất vườn mà bắt sâu giỏi nhất vườn."),
                    V(2, "Bói Cá", VariantFeature.None, Rarity.Uncommon, 14, "#2E9BD6", "#F59B4C", "#FFFFFF", "Xanh biếc ngực cam, lao xuống nước như tên bắn."),
                    V(3, "Vàng Anh", VariantFeature.None, Rarity.Uncommon, 14, "#F7C843", "#FFF1B8", "#2B2B2B", "Vàng rực, hót hay nhất vườn."),
                    V(4, "Chim Ruồi", VariantFeature.None, Rarity.Rare, 8, "#3FBF9B", "#E9F7F0", "#E0457B", "Lông xanh ánh cầu vồng, vỗ cánh nhanh tới mức đứng yên giữa trời."),
                    V(5, "Chim Thiên Đường", VariantFeature.Phoenix, Rarity.Epic, 4, "#E8553F", "#FFE3A8", "#3B5BDB", "Lông đuôi dài rực rỡ, múa đẹp nhất rừng.", bloodline: "Thiên Đường"),
                },
            };

            list[(int)Species.Eagle] = new SpeciesDef
            {
                Id = Species.Eagle, Name = "Đại bàng", Plan = BodyPlan.Flyer, Move = Locomotion.Fly, Rarity = Rarity.Rare, Weight = 4,
                Stats = new StatMul(0.93f, 1.12f, 0.95f, 0.96f), Size = 1.15f,
                Combat = new CombatTraits { DiveMul = 1.25f, FlyEvade = 0.06f, QuickDotChance = 0.1f, Dot = DotKind.Bleed, DotPerSecond = 0.25f, DotSeconds = 2f },
                Quick = AttackMotion.Peck, Heavy = AttackMotion.TalonDive, Dive = AttackMotion.TalonDive, Cast = AttackMotion.WingBuffet, Ultimate = AttackMotion.TalonDive,
                QuickName = "Mổ móc", HeavyName = "Bổ móng", DiveName = "Bổ nhào",
                Defense = DefenseStyle.WingWrap, Eat = EatStyle.Tear, Voice = PetVoice.Screech,
                Idles = new[] { IdleAct.ScanAround, IdleAct.Preen, IdleAct.SpreadWings },
                Palette = new[] { "#7A5232", "#4A3424", "#A8763E" },
                Blurb = "Chúa bầu trời: bổ móng từ trên cao cực mạnh, cánh lớn khép lại làm khiên.",
                Variants = new[]
                {
                    V(0, "Đại Bàng Nâu", VariantFeature.None, Rarity.Rare, 30, null, "#F4F1EC", "#F2C94C", "Đầu trắng mỏ vàng; lớn lên thành dạng nào là do bạn chăm và tập."),
                    V(1, "Đại Bàng Đầu Trắng", VariantFeature.None, Rarity.Rare, 12, "#4A3424", "#FFFFFF", "#F2C94C", "Thân nâu sẫm, đầu trắng tinh."),
                    V(2, "Đại Bàng Vàng", VariantFeature.None, Rarity.Rare, 12, "#A8763E", "#F2DDB0", "#F2C94C", "Lông vàng nâu óng ả dưới nắng."),
                    V(3, "Đại Bàng Đen", VariantFeature.None, Rarity.Epic, 6, "#2F2A2C", "#5A5254", "#F2C94C", "Đen tuyền, sải cánh rộng nhất."),
                    V(4, "Diều Hâu", VariantFeature.None, Rarity.Rare, 10, "#9C7A5A", "#F2E6D6", "#E8B04A", "Nhỏ hơn mà nhanh hơn, mắt tinh nhất trời."),
                    new SpeciesVariant
                    {
                        Index = 5, Name = "Tam Đầu Ưng", Features = VariantFeature.ThreeHeads, Rarity = Rarity.Legendary, Weight = 2,
                        Main = "#5A4636", Second = "#F2EEE8", Accent = "#F2C94C", Blurb = "Đại bàng 3 đầu huyền thoại: mỗi lần mổ là 3 nhát.", Bloodline = "Tam Đầu",
                        Combat = new CombatTraits { QuickHits = 3, QuickTotal = 1.08f, DiveMul = 1.2f, FlyEvade = 0.06f, QuickDotChance = 0.1f, Dot = DotKind.Bleed, DotPerSecond = 0.25f, DotSeconds = 2f },
                    },
                },
            };

            list[(int)Species.Snake] = new SpeciesDef
            {
                Id = Species.Snake, Name = "Rắn", Plan = BodyPlan.Serpent, Move = Locomotion.Slither, Rarity = Rarity.Uncommon, Weight = 6,
                Stats = new StatMul(0.94f, 1.06f, 0.95f, 0.98f), Size = 1.1f,
                Combat = new CombatTraits { QuickDotChance = 0.35f, Dot = DotKind.Poison, DotPerSecond = 0.22f, DotSeconds = 3f, HeavyStunChance = 0.25f, StunSeconds = 0.7f, GuardTaken = 0.95f },
                Quick = AttackMotion.Bite, Heavy = AttackMotion.Constrict, Dive = AttackMotion.CoilStrike, Cast = AttackMotion.CoilStrike, Ultimate = AttackMotion.Constrict,
                QuickName = "Táp nanh", HeavyName = "Siết", DiveName = "Phóng mổ",
                Defense = DefenseStyle.ScaleHarden, Eat = EatStyle.Gulp, Voice = PetVoice.Hiss,
                Idles = new[] { IdleAct.TongueFlick, IdleAct.CoilRest, IdleAct.Sway },
                Palette = new[] { "#5DAA4E", "#7FAF4A", "#4E9A6A", "#8E9A4A" },
                Blurb = "Nanh có nọc độc (mất máu dần), siết chặt làm đối thủ choáng.",
                Variants = new[]
                {
                    V(0, "Rắn Lục", VariantFeature.None, Rarity.Uncommon, 30, null, null, null, "Rắn nhỏ hiền lành; lớn lên thành dạng nào là do bạn chăm và tập."),
                    new SpeciesVariant
                    {
                        Index = 1, Name = "Rắn Cạp Nia", Features = VariantFeature.None, Rarity = Rarity.Rare, Weight = 10,
                        Main = "#2B2B30", Second = "#F2F2F2", Accent = "#F2F2F2", Blurb = "Khoang đen trắng xen kẽ, nọc cực mạnh: cắn là ngấm độc.",
                        Combat = new CombatTraits { QuickDotChance = 0.55f, Dot = DotKind.Poison, DotPerSecond = 0.24f, DotSeconds = 3f, HeavyStunChance = 0.2f, StunSeconds = 0.7f, GuardTaken = 0.95f },
                    },
                    V(2, "Rắn Hổ Mang", VariantFeature.CobraHood, Rarity.Rare, 10, "#8A6A3E", "#E8D7A8", "#2E2420", "Bành mang dựng đứng, phì 1 tiếng ai cũng sợ.", bloodline: "Hổ Mang"),
                    V(3, "Rắn Sọc Dưa", VariantFeature.None, Rarity.Uncommon, 14, "#7FAF4A", "#E6E8A8", "#3E5A2A", "Sọc dọc như vỏ dưa, trườn nhanh nhất họ."),
                    V(4, "Rắn San Hô", VariantFeature.None, Rarity.Rare, 8, "#D9442B", "#F2D04A", "#1F1B1E", "Khoang đỏ vàng đen rực rỡ như san hô."),
                    V(5, "Mãng Xà Hai Đầu", VariantFeature.TwinHeads, Rarity.Epic, 3, "#3F5A3A", "#C8D6A8", "#E8E8E8", "2 đầu cùng táp, không bao giờ ngủ cả 2 đầu 1 lúc.", bloodline: "Song Đầu"),
                },
            };

            list[(int)Species.Turtle] = new SpeciesDef
            {
                Id = Species.Turtle, Name = "Rùa", Plan = BodyPlan.Shelled, Move = Locomotion.Crawl, Rarity = Rarity.Uncommon, Weight = 6,
                Stats = new StatMul(1.18f, 0.9f, 1.35f, 0.74f), Size = 0.95f,
                Combat = new CombatTraits { GuardTaken = 0.6f, GuardReflect = 0.25f, HeavyMul = 1.05f, DodgeCooldown = 1.3f, AirTime = 0.8f },
                Quick = AttackMotion.Bite, Heavy = AttackMotion.ShellSpin, Dive = AttackMotion.ShellSpin, Cast = AttackMotion.Breath, Ultimate = AttackMotion.ShellSpin,
                QuickName = "Đớp", HeavyName = "Xoay mai", DiveName = "Đè mai",
                Defense = DefenseStyle.ShellGuard, Eat = EatStyle.Chew, Voice = PetVoice.Grunt,
                Idles = new[] { IdleAct.Retract, IdleAct.Sunbathe, IdleAct.Stretch },
                Palette = new[] { "#6E9A4E", "#4E8C7C", "#7FA05A" },
                Blurb = "Thủ cực chắc: rụt vào mai chặn gần hết đòn và dội lại 1 phần.",
                Variants = new[]
                {
                    V(0, "Rùa Xanh", VariantFeature.None, Rarity.Uncommon, 30, null, null, null, "Chậm mà chắc; lớn lên thành dạng nào là do bạn chăm và tập."),
                    V(1, "Rùa Vàng", VariantFeature.None, Rarity.Rare, 10, "#C9A43E", "#F6E7B0", "#6E5A23", "Mai vàng óng, nhìn là thấy may mắn."),
                    V(2, "Rùa Biển", VariantFeature.WaterFins, Rarity.Uncommon, 14, "#3F8C8C", "#CFEDE6", "#7FD6E6", "Chân như mái chèo, bơi giỏi hơn bò."),
                    V(3, "Rùa Thần", VariantFeature.Halo, Rarity.Epic, 5, "#5E7A4A", "#E8E2B8", "#E8C24A", "Rùa già nghìn tuổi trong truyện cổ, mai có vân như chữ cổ.", bloodline: "Rùa Thần"),
                    V(4, "Rùa Gai", VariantFeature.None, Rarity.Rare, 10, "#6B5A42", "#D8C8A8", "#3E3426", "Mai đầy gai nhọn, ai cắn là đau răng."),
                    V(5, "Rùa Đá", VariantFeature.None, Rarity.Rare, 8, "#7A7E80", "#C8CCCE", "#4A4E50", "Mai xám như đá cuội, nằm im ai cũng tưởng hòn đá."),
                },
            };

            list[(int)Species.Dragon] = new SpeciesDef
            {
                Id = Species.Dragon, Name = "Rồng", Plan = BodyPlan.Dragon, Move = Locomotion.Fly, Rarity = Rarity.Legendary, Weight = 1,
                Stats = new StatMul(1.04f, 1.06f, 1.02f, 0.88f), Size = 1.4f, Horns = true,
                Combat = new CombatTraits { HeavyMul = 1.1f, DiveMul = 1.1f, GuardTaken = 0.92f, AirTime = 1.1f },
                Quick = AttackMotion.Bite, Heavy = AttackMotion.TailWhip, Dive = AttackMotion.TalonDive, Cast = AttackMotion.Breath, Ultimate = AttackMotion.Breath,
                QuickName = "Cắn", HeavyName = "Quất đuôi", DiveName = "Bổ vuốt",
                Defense = DefenseStyle.HideArmor, Eat = EatStyle.Gulp, Voice = PetVoice.DragonRoar,
                Idles = new[] { IdleAct.SmokePuff, IdleAct.SpreadWings, IdleAct.TailSweep, IdleAct.Stretch },
                Palette = new[] { "#4E9A6A", "#3F8C8C", "#7A9A4E", "#5C8A9E" },
                Blurb = "Huyền thoại cực hiếm: phun chiêu hệ bằng miệng, quất đuôi, bay bổ vuốt.",
                Variants = new[]
                {
                    V(0, "Rồng Con", VariantFeature.None, Rarity.Legendary, 30, null, null, null, "Rồng con mới nở; lớn lên thành dạng nào là do bạn chăm và tập."),
                    V(1, "Long Phương Đông", VariantFeature.Whiskers, Rarity.Legendary, 16, "#3F9E7A", "#E8F2C8", "#E8C24A", "Thân dài, râu mềm như dải lụa, bay như lướt trên mây.", bloodline: "Phương Đông"),
                    V(2, "Rồng Ngọc", VariantFeature.None, Rarity.Legendary, 12, "#3FAE8E", "#D6F2E6", "#F2E6A8", "Vảy xanh ngọc trong veo."),
                    V(3, "Rồng Hồng Ngọc", VariantFeature.None, Rarity.Legendary, 12, "#D9467A", "#FFD6E6", "#FFE6A8", "Vảy đỏ hồng như ngọc ruby."),
                    V(4, "Rồng Mây", VariantFeature.None, Rarity.Legendary, 10, "#EEF1F6", "#FFFFFF", "#A8C8E8", "Trắng như mây trời, bay lên là lẫn vào mây."),
                    V(5, "Song Long", VariantFeature.TwinHeads, Rarity.Legendary, 4, "#3A6B4A", "#E7D9A8", "#FF6B3D", "Rồng 2 đầu: 1 đầu phun, 1 đầu cắn.", bloodline: "Song Long"),
                },
            };
            return list;
        }

        private static SpeciesVariant V(int index, string name, VariantFeature features, Rarity rarity, int weight,
                                        string main, string second, string accent, string blurb, string bloodline = null) =>
            new SpeciesVariant
            {
                Index = index, Name = name, Features = features, Rarity = rarity, Weight = weight,
                Main = main, Second = second, Accent = accent, Blurb = blurb, Bloodline = bloodline,
            };
    }
}
