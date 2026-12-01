using System;
using PawFit.Core;

namespace PawFit.Pet
{
    /// <summary>
    /// Danh mục 12 loài thú Gen 1 (Phase 19, C# thuần, dùng chung máy chủ): dáng thân, cách di chuyển, chỉ số theo loài (tích ≈ 1:
    /// mạnh chỗ này thì yếu chỗ kia; Rồng hiếm nhỉnh hơn ~6%), bộ đòn (kiểu hoạt cảnh + tên đòn), đặc trưng chiến đấu, kiểu thủ, cách ăn,
    /// tiếng kêu, tập tính, bảng màu và 6 biến thể mỗi loài (hệ + nét đặc biệt + màu + độ hiếm). Sửa số ở đây, không phải sửa code.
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

        /// <summary>Tên hiện cho bạn: tên biến thể (vd "Mèo Đuôi Lửa", "Tam Đầu Ưng").</summary>
        public static string NameOf(PetDna dna) => VariantOf(dna)?.Name ?? Of(dna).Name;

        /// <summary>Hệ cố định của biến thể (None = lớn lên theo cách bạn tập như cũ).</summary>
        public static AdultForm FormOf(PetDna dna) => VariantOf(dna)?.Element ?? AdultForm.None;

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
                    V(0, "Mèo Nhà", AdultForm.None, VariantFeature.None, Rarity.Common, 40, null, null, null, "Mèo nhà quen thuộc, lớn lên theo cách bạn tập."),
                    V(1, "Mèo Đuôi Lửa", AdultForm.Fire, VariantFeature.FireTail | VariantFeature.EmberMarks, Rarity.Uncommon, 14, "#F47B3B", "#FFD8A8", "#FFCF4A", "Chóp đuôi luôn bập bùng 1 đốm lửa."),
                    V(2, "Mèo Băng", AdultForm.Water, VariantFeature.FrostCoat, Rarity.Uncommon, 14, "#A9D8F0", "#F1FAFF", "#6FC3E8", "Lông lấp lánh sương giá, đi tới đâu mát tới đó."),
                    V(3, "Mèo Sao", AdultForm.Light, VariantFeature.StarGlow, Rarity.Rare, 8, "#FFF1C9", "#FFFFFF", "#FFD15C", "Đốm lông sáng như sao, ban đêm phát sáng nhè nhẹ."),
                    V(4, "Mèo Thép", AdultForm.Steel, VariantFeature.MetalClaws | VariantFeature.MetalPlates, Rarity.Rare, 8, "#9DA9B5", "#D8DEE4", "#5F6B78", "Móng thép, vai có tấm giáp nhỏ."),
                    V(5, "Mèo Mun", AdultForm.Shadow, VariantFeature.GlowEyes | VariantFeature.ShadowWisps, Rarity.Rare, 8, "#2E2A38", "#4A4458", "#B486FF", "Đen tuyền, mắt tím sáng, khói bóng tối bay quanh."),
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
                    V(0, "Cún Nhà", AdultForm.None, VariantFeature.None, Rarity.Common, 40, null, null, null, "Cún nhà trung thành, lớn lên theo cách bạn tập."),
                    V(1, "Sói Lửa", AdultForm.Fire, VariantFeature.FlameMane | VariantFeature.FireTail, Rarity.Uncommon, 14, "#C4532F", "#F3C08A", "#FFB23E", "Bờm và đuôi rực lửa."),
                    V(2, "Husky Tuyết", AdultForm.Water, VariantFeature.FrostCoat, Rarity.Uncommon, 14, "#8FA7BF", "#F4F7FA", "#7FD0F5", "Mắt xanh băng, lông phủ tuyết."),
                    V(3, "Chó Thần Sấm", AdultForm.Light, VariantFeature.LightningMarks, Rarity.Rare, 8, "#F3D36B", "#FFF6D6", "#FFFFFF", "Vằn tia sét chạy dọc lưng."),
                    V(4, "Chó Giáp Thép", AdultForm.Steel, VariantFeature.MetalPlates, Rarity.Rare, 8, "#7F8B96", "#C7CED4", "#4C5662", "Lưng có giáp thép, rất lì đòn."),
                    V(5, "Sói Bóng Đêm", AdultForm.Shadow, VariantFeature.ShadowWisps | VariantFeature.GlowEyes, Rarity.Rare, 8, "#2B2733", "#5A5368", "#7D5CFF", "Sói đen, mắt tím, hú gọi bóng tối."),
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
                    V(0, "Hổ Vằn", AdultForm.None, VariantFeature.None, Rarity.Uncommon, 30, null, null, null, "Chúa sơn lâm tí hon, lớn lên theo cách bạn tập."),
                    V(1, "Hổ Lửa", AdultForm.Fire, VariantFeature.EmberMarks | VariantFeature.FireTail, Rarity.Rare, 12, "#F06A28", "#FFE1B8", "#2B1B12", "Vằn như than hồng, đuôi bốc lửa."),
                    V(2, "Hổ Trắng", AdultForm.Water, VariantFeature.WhiteCoat | VariantFeature.FrostCoat, Rarity.Rare, 12, "#F2F4F7", "#FFFFFF", "#2F3440", "Lông trắng tuyết, vằn đen, hơi thở lạnh."),
                    V(3, "Hổ Vàng Kim", AdultForm.Light, VariantFeature.StarGlow | VariantFeature.Halo, Rarity.Epic, 6, "#F6C85A", "#FFF3CF", "#9C6A1A", "Lông vàng óng, có vòng sáng sau đầu."),
                    V(4, "Hổ Thép", AdultForm.Steel, VariantFeature.MetalPlates | VariantFeature.MetalClaws, Rarity.Rare, 10, "#A57C52", "#E6D6C2", "#59626E", "Vằn là những tấm thép mảnh."),
                    V(5, "Hổ Đen", AdultForm.Shadow, VariantFeature.ShadowWisps | VariantFeature.GlowEyes, Rarity.Epic, 6, "#2A2630", "#565063", "#FF5A5A", "Hổ đen mắt đỏ, đi không một tiếng động."),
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
                    V(0, "Cáo Đỏ", AdultForm.None, VariantFeature.None, Rarity.Common, 40, null, null, null, "Cáo lửa đỏ tinh ranh, lớn lên theo cách bạn tập."),
                    V(1, "Cáo Lửa", AdultForm.Fire, VariantFeature.FireTail, Rarity.Uncommon, 14, "#F2582C", "#FFE0C2", "#FFC247", "Đuôi xù cháy rực như ngọn đuốc."),
                    V(2, "Cáo Tuyết", AdultForm.Water, VariantFeature.WhiteCoat | VariantFeature.FrostCoat, Rarity.Uncommon, 14, "#EEF3F8", "#FFFFFF", "#8DC9EB", "Trắng muốt như tuyết đầu mùa."),
                    V(3, "Cáo Ánh Trăng", AdultForm.Light, VariantFeature.StarGlow, Rarity.Rare, 8, "#F1E6C8", "#FFFDF3", "#BBA4FF", "Lông ánh bạc như trăng rằm."),
                    V(4, "Cáo Bóng", AdultForm.Shadow, VariantFeature.ShadowWisps | VariantFeature.GlowEyes, Rarity.Rare, 8, "#35304A", "#5E5675", "#A88BFF", "Lẩn vào bóng tối như làn khói."),
                    V(5, "Cửu Vĩ Hồ", AdultForm.Fire, VariantFeature.NineTails | VariantFeature.FireTail | VariantFeature.Halo, Rarity.Legendary, 1, "#FFF4E8", "#FFFFFF", "#FF6B4A", "Hồ ly 9 đuôi trong truyền thuyết."),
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
                    V(0, "Thỏ Bông", AdultForm.None, VariantFeature.None, Rarity.Common, 40, null, null, null, "Cục bông biết nhảy, lớn lên theo cách bạn tập."),
                    V(1, "Thỏ Lửa", AdultForm.Fire, VariantFeature.EmberMarks, Rarity.Uncommon, 14, "#F49A6A", "#FFE6D3", "#FF7043", "Chóp tai như than hồng."),
                    V(2, "Thỏ Tuyết", AdultForm.Water, VariantFeature.FrostCoat, Rarity.Uncommon, 14, "#E6F2FA", "#FFFFFF", "#7EC8E3", "Lông mịn như tuyết, mắt xanh nước."),
                    V(3, "Thỏ Kỳ Lân", AdultForm.Light, VariantFeature.UnicornHorn | VariantFeature.StarGlow, Rarity.Epic, 4, "#FFF7FB", "#FFFFFF", "#F7B6E0", "1 sừng kỳ lân lấp lánh giữa trán."),
                    V(4, "Thỏ Trăng", AdultForm.Shadow, VariantFeature.GlowEyes | VariantFeature.StarGlow, Rarity.Rare, 8, "#3B3A56", "#6C6A8E", "#FFE38A", "Thỏ ngọc cung trăng, lông màu đêm."),
                    V(5, "Thỏ Thép", AdultForm.Steel, VariantFeature.MetalPlates, Rarity.Rare, 8, "#A7AFB8", "#DDE2E7", "#5C6672", "Tai thép, đá hậu như búa."),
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
                    V(0, "Gấu Nâu", AdultForm.None, VariantFeature.None, Rarity.Uncommon, 30, null, null, null, "Gấu con mũm mĩm, lớn lên theo cách bạn tập."),
                    V(1, "Gấu Trúc", AdultForm.Light, VariantFeature.Panda, Rarity.Rare, 10, "#F5F3EF", "#FFFFFF", "#262326", "Hiền khô, ăn tre cả ngày."),
                    V(2, "Gấu Lửa", AdultForm.Fire, VariantFeature.FlameMane | VariantFeature.EmberMarks, Rarity.Rare, 10, "#9B3E22", "#F2B47A", "#FF8A3D", "Bờm lửa trên vai."),
                    V(3, "Gấu Bắc Cực", AdultForm.Water, VariantFeature.WhiteCoat | VariantFeature.FrostCoat, Rarity.Rare, 10, "#F3F6F8", "#FFFFFF", "#7CC6E8", "Trắng tinh, bơi giỏi."),
                    V(4, "Gấu Giáp Thép", AdultForm.Steel, VariantFeature.MetalPlates | VariantFeature.MetalClaws, Rarity.Rare, 10, "#6E6258", "#B8ADA2", "#56606B", "Giáp thép dày cộp trên lưng."),
                    V(5, "Gấu Bóng Đêm", AdultForm.Shadow, VariantFeature.ShadowWisps | VariantFeature.GlowEyes, Rarity.Epic, 5, "#232026", "#4B4552", "#C77DFF", "Gấu đen khổng lồ trong đêm."),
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
                    V(0, "Gà Ta", AdultForm.None, VariantFeature.None, Rarity.Common, 40, null, null, null, "Gà vườn chăm chỉ, lớn lên theo cách bạn tập."),
                    V(1, "Gà Chọi Lửa", AdultForm.Fire, VariantFeature.FlameMane | VariantFeature.FireTail, Rarity.Uncommon, 14, "#D2452B", "#F3A65A", "#FFD24A", "Mào và đuôi bốc lửa, máu chiến."),
                    V(2, "Gà Phượng", AdultForm.Light, VariantFeature.Phoenix | VariantFeature.Halo, Rarity.Epic, 4, "#FFC94A", "#FFF0C2", "#FF5A36", "Lông đuôi dài như phượng hoàng."),
                    V(3, "Gà Ác", AdultForm.Shadow, VariantFeature.Silkie | VariantFeature.GlowEyes, Rarity.Rare, 8, "#2C2A30", "#4A4652", "#6FE3FF", "Lông xù bông đen tuyền."),
                    V(4, "Gà Cựa Thép", AdultForm.Steel, VariantFeature.MetalClaws, Rarity.Rare, 8, "#C7CCD1", "#EEF1F4", "#59626E", "Cựa thép sáng loáng."),
                    V(5, "Gà Nước", AdultForm.Water, VariantFeature.WaterFins, Rarity.Uncommon, 14, "#6BB8E8", "#E6F6FF", "#2F7FB8", "Mào như vây cá, thích tắm."),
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
                    V(0, "Chim Sẻ", AdultForm.None, VariantFeature.None, Rarity.Common, 40, null, null, null, "Chim nhỏ líu lo, lớn lên theo cách bạn tập."),
                    V(1, "Chim Lửa", AdultForm.Fire, VariantFeature.FlameWings, Rarity.Uncommon, 14, "#F2643A", "#FFD2A8", "#FFC247", "Đầu cánh như tàn lửa."),
                    V(2, "Bói Cá", AdultForm.Water, VariantFeature.WaterFins, Rarity.Uncommon, 14, "#2E9BD6", "#F59B4C", "#FFFFFF", "Xanh biếc, lao xuống nước như tên bắn."),
                    V(3, "Vàng Anh", AdultForm.Light, VariantFeature.StarGlow, Rarity.Uncommon, 14, "#F7C843", "#FFF1B8", "#2B2B2B", "Vàng rực, hót hay nhất vườn."),
                    V(4, "Chim Thép", AdultForm.Steel, VariantFeature.MetalPlates, Rarity.Rare, 8, "#93A0AD", "#D5DCE2", "#4B5562", "Lông cánh như lá thép mỏng."),
                    V(5, "Chim Đêm", AdultForm.Shadow, VariantFeature.ShadowWisps | VariantFeature.GlowEyes, Rarity.Rare, 8, "#2E2C44", "#55507A", "#9AE6FF", "Bay trong đêm không tiếng động."),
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
                    V(0, "Đại Bàng Nâu", AdultForm.None, VariantFeature.None, Rarity.Rare, 30, null, "#F4F1EC", "#F2C94C", "Đầu trắng mỏ vàng, lớn lên theo cách bạn tập."),
                    V(1, "Đại Bàng Lửa", AdultForm.Fire, VariantFeature.FlameWings, Rarity.Rare, 12, "#B8442A", "#FFD9B0", "#FFB238", "Cánh rực lửa như phượng."),
                    V(2, "Đại Bàng Tuyết", AdultForm.Water, VariantFeature.FrostCoat | VariantFeature.WhiteCoat, Rarity.Rare, 12, "#E9EEF3", "#FFFFFF", "#78B9E3", "Trắng như núi tuyết."),
                    V(3, "Đại Bàng Sấm", AdultForm.Light, VariantFeature.LightningMarks | VariantFeature.GlowEyes, Rarity.Epic, 6, "#3B4A6B", "#E9F0FF", "#FFE45C", "Vỗ cánh là sấm chớp."),
                    V(4, "Đại Bàng Thép", AdultForm.Steel, VariantFeature.MetalPlates | VariantFeature.MetalClaws, Rarity.Rare, 10, "#6F7882", "#D3D9DF", "#F2C94C", "Lông cánh như lưỡi dao thép."),
                    new SpeciesVariant
                    {
                        Index = 5, Name = "Tam Đầu Ưng", Element = AdultForm.Shadow,
                        Features = VariantFeature.ThreeHeads | VariantFeature.ShadowWisps | VariantFeature.GlowEyes, Rarity = Rarity.Legendary, Weight = 2,
                        Main = "#2F2838", Second = "#E8E2F0", Accent = "#FF4D6D", Blurb = "Đại bàng 3 đầu huyền thoại: mỗi lần mổ là 3 nhát.",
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
                    V(0, "Rắn Lục", AdultForm.None, VariantFeature.None, Rarity.Uncommon, 30, null, null, null, "Rắn nhỏ hiền lành, lớn lên theo cách bạn tập."),
                    V(1, "Hổ Mang Lửa", AdultForm.Fire, VariantFeature.CobraHood | VariantFeature.EmberMarks, Rarity.Rare, 10, "#C9472B", "#F6C38A", "#FFD24A", "Bành mang rực lửa."),
                    V(2, "Rắn Nước", AdultForm.Water, VariantFeature.WaterFins, Rarity.Uncommon, 14, "#2F8FB8", "#BDE7F5", "#E8FBFF", "Bơi lặn như cá."),
                    V(3, "Rắn Vàng", AdultForm.Light, VariantFeature.StarGlow, Rarity.Rare, 10, "#E8B93E", "#FFF0B8", "#FFFFFF", "Vảy vàng như kim loại quý."),
                    new SpeciesVariant
                    {
                        Index = 4, Name = "Rắn Độc Tím", Element = AdultForm.Shadow, Features = VariantFeature.GlowEyes | VariantFeature.ShadowWisps,
                        Rarity = Rarity.Rare, Weight = 10, Main = "#5B3A7A", Second = "#C49BE8", Accent = "#7CFF6B", Blurb = "Nọc độc cực mạnh: cắn là ngấm độc.",
                        Combat = new CombatTraits { QuickDotChance = 0.55f, Dot = DotKind.Poison, DotPerSecond = 0.24f, DotSeconds = 3f, HeavyStunChance = 0.2f, StunSeconds = 0.7f, GuardTaken = 0.95f },
                    },
                    V(5, "Mãng Xà Hai Đầu", AdultForm.Steel, VariantFeature.TwinHeads | VariantFeature.MetalPlates, Rarity.Epic, 3, "#3F5A3A", "#C8D6A8", "#E8E8E8", "2 đầu cùng táp, vảy cứng như thép."),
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
                    V(0, "Rùa Xanh", AdultForm.None, VariantFeature.None, Rarity.Uncommon, 30, null, null, null, "Chậm mà chắc, lớn lên theo cách bạn tập."),
                    V(1, "Rùa Núi Lửa", AdultForm.Fire, VariantFeature.LavaShell, Rarity.Rare, 10, "#5A4A42", "#F2A65A", "#FF5A1F", "Mai nham thạch nứt đỏ."),
                    V(2, "Rùa Biển", AdultForm.Water, VariantFeature.WaterFins, Rarity.Uncommon, 14, "#3F8C8C", "#CFEDE6", "#7FD6E6", "Chân như mái chèo."),
                    V(3, "Rùa Pha Lê", AdultForm.Light, VariantFeature.CrystalShell | VariantFeature.StarGlow, Rarity.Epic, 5, "#BFE6E2", "#F4FFFD", "#9BE7FF", "Mai pha lê trong veo phát sáng."),
                    V(4, "Rùa Thép", AdultForm.Steel, VariantFeature.MetalPlates, Rarity.Rare, 10, "#6B747D", "#C6CCD2", "#3F4852", "Mai thép đinh tán."),
                    V(5, "Rùa Bóng", AdultForm.Shadow, VariantFeature.ShadowWisps, Rarity.Rare, 8, "#2F3A36", "#5E6E66", "#8AFFC1", "Mai đen có rêu phát sáng."),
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
                Palette = new[] { "#D2402C", "#2F86C8", "#F3C13A" },
                Blurb = "Huyền thoại cực hiếm: phun chiêu hệ bằng miệng, quất đuôi, bay bổ vuốt.",
                Variants = new[]
                {
                    V(0, "Rồng Lửa", AdultForm.Fire, VariantFeature.FlameWings | VariantFeature.FireTail, Rarity.Legendary, 20, "#D2402C", "#FFC98A", "#FFD24A", "Phun lửa thiêu rụi mọi thứ."),
                    V(1, "Rồng Nước", AdultForm.Water, VariantFeature.WaterFins | VariantFeature.Whiskers, Rarity.Legendary, 20, "#2F86C8", "#BFE9FF", "#E8FBFF", "Rồng phương Đông, gọi mưa."),
                    V(2, "Rồng Vàng", AdultForm.Light, VariantFeature.Halo | VariantFeature.StarGlow | VariantFeature.Whiskers, Rarity.Legendary, 12, "#F3C13A", "#FFF3C2", "#C0392B", "Rồng vàng hoàng gia, vảy sáng như nắng."),
                    V(3, "Rồng Thép", AdultForm.Steel, VariantFeature.MetalPlates | VariantFeature.MetalClaws, Rarity.Legendary, 16, "#7B8794", "#D7DDE3", "#3E4955", "Vảy thép đen bóng, vuốt sắc lẹm."),
                    V(4, "Rồng Bóng Đêm", AdultForm.Shadow, VariantFeature.ShadowWisps | VariantFeature.GlowEyes, Rarity.Legendary, 16, "#2A2336", "#57476E", "#B266FF", "Cánh như màn đêm, mắt tím rực."),
                    V(5, "Song Long", AdultForm.Light, VariantFeature.TwinHeads | VariantFeature.Halo, Rarity.Legendary, 4, "#3A6B4A", "#E7D9A8", "#FF6B3D", "Rồng 2 đầu: 1 đầu phun, 1 đầu cắn."),
                },
            };
            return list;
        }

        private static SpeciesVariant V(int index, string name, AdultForm element, VariantFeature features, Rarity rarity, int weight,
                                        string main, string second, string accent, string blurb) =>
            new SpeciesVariant
            {
                Index = index, Name = name, Element = element, Features = features, Rarity = rarity, Weight = weight,
                Main = main, Second = second, Accent = accent, Blurb = blurb,
            };
    }
}
