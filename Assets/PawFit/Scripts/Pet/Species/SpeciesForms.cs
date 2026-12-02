using System;
using System.Collections.Generic;

namespace PawFit.Pet
{
    /// <summary>
    /// 1 dạng Loài × Hệ (Phase 20): bé loài nào lớn lên thành hệ nào thì thành 1 dạng riêng — tên riêng (vd "Mèo Hỏa Ngục"), bảng màu riêng,
    /// nét riêng (đuôi lửa, vây nước, giáp thép...), câu giới thiệu riêng, bộ chiêu riêng (xem PawFit.Battle.FormSkills).
    /// Hệ do tiến hóa (cách bạn chăm / tập) quyết định, KHÔNG do DNA: cùng 1 bé mèo có thể thành 1 trong 5 dạng mèo.
    /// </summary>
    public sealed class SpeciesForm
    {
        public Species Species;
        public AdultForm Element;

        /// <summary>Tên đầy đủ (vd "Mèo Hỏa Ngục") + phần danh hiệu sau tên loài ("Hỏa Ngục").</summary>
        public string Name, Epithet;

        /// <summary>Màu chính / phụ (bụng, mõm) / nhấn (vằn, móng, mào) / phát sáng của dạng này (#RRGGBB).</summary>
        public string Main, Second, Accent, Glow;

        /// <summary>Nét riêng của dạng (dùng cho model tạm của 7 loài chưa làm đẹp + gợi ý cho model đẹp).</summary>
        public VariantFeature Features;

        /// <summary>1 câu giới thiệu (sổ tay, thẻ tiến hóa).</summary>
        public string Blurb;

        /// <summary>true = loài đã làm đẹp trọn vẹn (model da bọc xương + bộ chiêu riêng + tập tính vườn riêng).</summary>
        public bool Showcase;
    }

    /// <summary>
    /// Danh mục 60 dạng Loài × Hệ (12 loài × 5 hệ: Lửa, Nước, Ánh Sáng, Thép, Bóng Tối) — C# thuần, dùng chung máy chủ.
    /// Phase 20 làm đẹp trọn 5 loài trước (Mèo, Chim, Rắn, Hổ, Rồng); 7 loài còn lại có tên + màu riêng nhưng tạm dùng model + bộ chiêu chung.
    /// </summary>
    public static class SpeciesForms
    {
        /// <summary>5 loài đã làm đẹp trọn vẹn (Phase 20).</summary>
        public static readonly Species[] ShowcaseSpecies = { Species.Cat, Species.Sparrow, Species.Snake, Species.Tiger, Species.Dragon };

        public static readonly AdultForm[] Elements = { AdultForm.Fire, AdultForm.Water, AdultForm.Light, AdultForm.Steel, AdultForm.Shadow };

        private static readonly SpeciesForm[] Table = Build();

        /// <summary>Cả 60 dạng (thứ tự: loài 0..11, mỗi loài Lửa, Nước, Ánh Sáng, Thép, Bóng Tối).</summary>
        public static IReadOnlyList<SpeciesForm> All => Table;

        public static bool IsShowcase(Species s) => Array.IndexOf(ShowcaseSpecies, s) >= 0;

        /// <summary>Dạng của loài + hệ (hệ None = chưa có dạng, trả null).</summary>
        public static SpeciesForm Get(Species s, AdultForm element)
        {
            if (element < AdultForm.Fire || element > AdultForm.Shadow) return null;
            int i = (int)s;
            if (i < 0 || i >= SpeciesCatalog.All.Length) i = 0;
            return Table[i * 5 + (int)element - 1];
        }

        public static SpeciesForm Of(PetDna dna, AdultForm element) => Get(dna != null ? (Species)dna.Species : Species.Cat, element);

        /// <summary>
        /// Tên hiện cho bạn: từ Adult = tên dạng (vd "Mèo Hỏa Ngục"); trước Adult = tên kiểu lông / dòng của bé (vd "Mèo Mướp").
        /// </summary>
        public static string DisplayName(PetDna dna, EvolutionStage stage, AdultForm form)
        {
            SpeciesForm f = stage >= EvolutionStage.Adult ? Of(dna, form) : null;
            return f != null ? f.Name : SpeciesCatalog.NameOf(dna);
        }

        /// <summary>Chữ dòng máu đặc biệt (vd "dòng Cửu Vĩ") cho thẻ thú: chỉ biến thể có thân đặc biệt (nhiều đầu / 9 đuôi...), còn lại trống.</summary>
        public static string BloodlineTag(PetDna dna)
        {
            SpeciesVariant v = SpeciesCatalog.VariantOf(dna);
            return v != null && !string.IsNullOrEmpty(v.Bloodline) ? "dòng " + v.Bloodline : "";
        }

        /// <summary>5 tên dạng của 1 loài theo thứ tự Lửa, Nước, Ánh Sáng, Thép, Bóng Tối (sổ tay: "bé có thể thành...").</summary>
        public static string[] NamesOf(Species s)
        {
            var names = new string[5];
            for (int i = 0; i < 5; i++) names[i] = Get(s, Elements[i]).Name;
            return names;
        }

        // ================================================================== số liệu

        private static SpeciesForm[] Build()
        {
            var t = new SpeciesForm[12 * 5];

            void F(Species s, AdultForm e, string name, string epithet, string main, string second, string accent, string glow, VariantFeature feat, string blurb)
            {
                t[(int)s * 5 + (int)e - 1] = new SpeciesForm
                {
                    Species = s, Element = e, Name = name, Epithet = epithet, Main = main, Second = second, Accent = accent, Glow = glow,
                    Features = feat, Blurb = blurb, Showcase = IsShowcase(s),
                };
            }

            const AdultForm Fi = AdultForm.Fire, Wa = AdultForm.Water, Li = AdultForm.Light, St = AdultForm.Steel, Sh = AdultForm.Shadow;

            // ---- Mèo: lanh lẹ, vuốt sắc, nhảy vồ
            F(Species.Cat, Fi, "Mèo Hỏa Ngục", "Hỏa Ngục", "#E8582C", "#FFD9B0", "#FFC23D", "#FF7A1F", VariantFeature.FireTail | VariantFeature.EmberMarks,
              "Vằn lông như than hồng, chóp đuôi là ngọn lửa không bao giờ tắt; vuốt tới đâu lửa bùng tới đó.");
            F(Species.Cat, Wa, "Mèo Thủy Nguyệt", "Thủy Nguyệt", "#5AA8E6", "#EAF7FF", "#9BE3FF", "#63D2FF", VariantFeature.FrostCoat | VariantFeature.WaterFins,
              "Lông xanh như mặt hồ dưới trăng, tai có vây mỏng; nhẹ như bọt nước, đi không để lại dấu chân.");
            F(Species.Cat, Li, "Mèo Thánh Quang", "Thánh Quang", "#FFE9B0", "#FFFFFF", "#FFC93C", "#FFF1A8", VariantFeature.StarGlow | VariantFeature.Halo,
              "Đốm lông sáng như sao, vòng hào quang mờ sau đầu; ban đêm bé tự phát sáng soi đường.");
            F(Species.Cat, St, "Mèo Thiết Trảo", "Thiết Trảo", "#8E9AA6", "#D9E0E6", "#4E5966", "#8FE3FF", VariantFeature.MetalClaws | VariantFeature.MetalPlates,
              "Móng thép sáng loáng, vai và trán có giáp mỏng; cào 1 phát xé cả tấm khiên.");
            F(Species.Cat, Sh, "Mèo Dạ Ảnh", "Dạ Ảnh", "#3A3148", "#5D4F73", "#B07CFF", "#C38BFF", VariantFeature.ShadowWisps | VariantFeature.GlowEyes,
              "Đen như đêm, mắt tím rực, khói bóng tối vương theo bước chân; thoắt ẩn thoắt hiện như 1 cái bóng.");

            // ---- Chó (model + chiêu tạm)
            F(Species.Dog, Fi, "Chó Hỏa Lang", "Hỏa Lang", "#C4532F", "#F3C08A", "#FFB23E", "#FF7A1F", VariantFeature.FlameMane | VariantFeature.FireTail, "Bờm và đuôi rực lửa, sủa 1 tiếng là tàn lửa bay.");
            F(Species.Dog, Wa, "Chó Băng Tuyết", "Băng Tuyết", "#8FA7BF", "#F4F7FA", "#7FD0F5", "#63D2FF", VariantFeature.FrostCoat, "Mắt xanh băng, lông phủ tuyết, chạy trên băng không trượt.");
            F(Species.Dog, Li, "Chó Thần Sấm", "Thần Sấm", "#F3D36B", "#FFF6D6", "#FFFFFF", "#FFF1A8", VariantFeature.LightningMarks, "Vằn tia sét chạy dọc lưng, chạy nhanh như chớp.");
            F(Species.Dog, St, "Chó Giáp Thép", "Giáp Thép", "#7F8B96", "#C7CED4", "#4C5662", "#8FE3FF", VariantFeature.MetalPlates, "Lưng có giáp thép, rất lì đòn.");
            F(Species.Dog, Sh, "Chó Sói Đêm", "Sói Đêm", "#2B2733", "#5A5368", "#7D5CFF", "#C38BFF", VariantFeature.ShadowWisps | VariantFeature.GlowEyes, "Sói đen mắt tím, hú gọi bóng tối.");

            // ---- Hổ: chúa sơn lâm, rình mồi, vồ mạnh
            F(Species.Tiger, Fi, "Hổ Viêm Vương", "Viêm Vương", "#F06A28", "#FFE1B8", "#2B1B12", "#FF8A2A", VariantFeature.EmberMarks | VariantFeature.FireTail | VariantFeature.FlameMane,
              "Vằn đen viền lửa, bờm vai bốc cháy khi giận; tiếng gầm làm cỏ quanh đó cháy sém.");
            F(Species.Tiger, Wa, "Hổ Băng Sơn", "Băng Sơn", "#F2F5F8", "#FFFFFF", "#2F3A4A", "#7FD8FF", VariantFeature.WhiteCoat | VariantFeature.FrostCoat,
              "Bạch hổ núi tuyết, vằn xám xanh, hơi thở đóng băng; bước tới đâu sương giá đọng tới đó.");
            F(Species.Tiger, Li, "Hổ Kim Quang", "Kim Quang", "#F6C85A", "#FFF3CF", "#9C6A1A", "#FFE27A", VariantFeature.StarGlow | VariantFeature.Halo,
              "Lông vàng óng như nắng, vằn nâu sáng lấp lánh, vầng sáng sau đầu như vua của rừng.");
            F(Species.Tiger, St, "Hổ Thiết Giáp", "Thiết Giáp", "#B08458", "#E6D6C2", "#59626E", "#8FE3FF", VariantFeature.MetalPlates | VariantFeature.MetalClaws,
              "Vằn là những tấm thép mảnh ôm lấy thân, móng và nanh bằng thép; đứng yên như 1 pho tượng đồng.");
            F(Species.Tiger, Sh, "Hổ U Minh", "U Minh", "#2A2630", "#4C4458", "#FF4D5E", "#FF5A6E", VariantFeature.ShadowWisps | VariantFeature.GlowEyes,
              "Hổ đen vằn đỏ thẫm, mắt đỏ rực, đi không 1 tiếng động; con mồi chỉ thấy 2 đốm mắt trong đêm.");

            // ---- Cáo (model + chiêu tạm)
            F(Species.Fox, Fi, "Cáo Hỏa Hồ", "Hỏa Hồ", "#F2582C", "#FFE0C2", "#FFC247", "#FF7A1F", VariantFeature.FireTail, "Đuôi xù cháy rực như ngọn đuốc.");
            F(Species.Fox, Wa, "Cáo Băng Tuyết", "Băng Tuyết", "#EEF3F8", "#FFFFFF", "#8DC9EB", "#63D2FF", VariantFeature.WhiteCoat | VariantFeature.FrostCoat, "Trắng muốt như tuyết đầu mùa.");
            F(Species.Fox, Li, "Cáo Ánh Trăng", "Ánh Trăng", "#F1E6C8", "#FFFDF3", "#BBA4FF", "#FFF1A8", VariantFeature.StarGlow, "Lông ánh bạc như trăng rằm.");
            F(Species.Fox, St, "Cáo Thiết Vĩ", "Thiết Vĩ", "#9DA5AE", "#DCE1E6", "#4E5966", "#8FE3FF", VariantFeature.MetalPlates, "Đuôi bọc vảy thép, quất như roi sắt.");
            F(Species.Fox, Sh, "Cáo Ảo Ảnh", "Ảo Ảnh", "#35304A", "#5E5675", "#A88BFF", "#C38BFF", VariantFeature.ShadowWisps | VariantFeature.GlowEyes, "Lẩn vào bóng tối như làn khói.");

            // ---- Thỏ (model + chiêu tạm)
            F(Species.Rabbit, Fi, "Thỏ Lửa Hồng", "Lửa Hồng", "#F49A6A", "#FFE6D3", "#FF7043", "#FF7A1F", VariantFeature.EmberMarks, "Chóp tai như than hồng.");
            F(Species.Rabbit, Wa, "Thỏ Tuyết", "Tuyết", "#E6F2FA", "#FFFFFF", "#7EC8E3", "#63D2FF", VariantFeature.FrostCoat, "Lông mịn như tuyết, mắt xanh nước.");
            F(Species.Rabbit, Li, "Thỏ Ngọc", "Ngọc", "#FFF7FB", "#FFFFFF", "#F7B6E0", "#FFF1A8", VariantFeature.StarGlow | VariantFeature.Halo, "Thỏ ngọc cung trăng, lấp lánh như sao.");
            F(Species.Rabbit, St, "Thỏ Thép", "Thép", "#A7AFB8", "#DDE2E7", "#5C6672", "#8FE3FF", VariantFeature.MetalPlates, "Tai thép, đá hậu như búa.");
            F(Species.Rabbit, Sh, "Thỏ Bóng Trăng", "Bóng Trăng", "#3B3A56", "#6C6A8E", "#FFE38A", "#C38BFF", VariantFeature.GlowEyes | VariantFeature.ShadowWisps, "Lông màu đêm, mắt vàng như trăng khuyết.");

            // ---- Gấu (model + chiêu tạm)
            F(Species.Bear, Fi, "Gấu Núi Lửa", "Núi Lửa", "#9B3E22", "#F2B47A", "#FF8A3D", "#FF7A1F", VariantFeature.FlameMane | VariantFeature.EmberMarks, "Bờm lửa trên vai, đập đất là nứt ra nham thạch.");
            F(Species.Bear, Wa, "Gấu Bắc Cực", "Bắc Cực", "#F3F6F8", "#FFFFFF", "#7CC6E8", "#63D2FF", VariantFeature.WhiteCoat | VariantFeature.FrostCoat, "Trắng tinh, bơi giỏi, ôm 1 cái là lạnh run.");
            F(Species.Bear, Li, "Gấu Mặt Trời", "Mặt Trời", "#E0A74A", "#FFF1C9", "#FFFFFF", "#FFF1A8", VariantFeature.StarGlow | VariantFeature.Halo, "Ngực có vầng mặt trời vàng, ấm áp như nắng sớm.");
            F(Species.Bear, St, "Gấu Giáp Thép", "Giáp Thép", "#6E6258", "#B8ADA2", "#56606B", "#8FE3FF", VariantFeature.MetalPlates | VariantFeature.MetalClaws, "Giáp thép dày cộp trên lưng.");
            F(Species.Bear, Sh, "Gấu Hắc Ám", "Hắc Ám", "#232026", "#4B4552", "#C77DFF", "#C38BFF", VariantFeature.ShadowWisps | VariantFeature.GlowEyes, "Gấu đen khổng lồ trong đêm.");

            // ---- Gà (model + chiêu tạm)
            F(Species.Chicken, Fi, "Gà Chọi Lửa", "Chọi Lửa", "#D2452B", "#F3A65A", "#FFD24A", "#FF7A1F", VariantFeature.FlameMane | VariantFeature.FireTail, "Mào và đuôi bốc lửa, máu chiến.");
            F(Species.Chicken, Wa, "Gà Nước", "Nước", "#6BB8E8", "#E6F6FF", "#2F7FB8", "#63D2FF", VariantFeature.WaterFins, "Mào như vây cá, thích tắm.");
            F(Species.Chicken, Li, "Gà Phượng", "Phượng", "#FFC94A", "#FFF0C2", "#FF5A36", "#FFF1A8", VariantFeature.Phoenix | VariantFeature.Halo, "Lông đuôi dài như phượng hoàng.");
            F(Species.Chicken, St, "Gà Cựa Thép", "Cựa Thép", "#C7CCD1", "#EEF1F4", "#59626E", "#8FE3FF", VariantFeature.MetalClaws, "Cựa thép sáng loáng.");
            F(Species.Chicken, Sh, "Gà Ác Hắc Vũ", "Hắc Vũ", "#2C2A30", "#4A4652", "#6FE3FF", "#C38BFF", VariantFeature.GlowEyes | VariantFeature.ShadowWisps, "Lông đen tuyền, mắt xanh lạnh.");

            // ---- Chim: bay lượn, mổ nhanh, gió từ cánh
            F(Species.Sparrow, Fi, "Chim Hỏa Vũ", "Hỏa Vũ", "#EE5A2E", "#FFD2A8", "#FFC247", "#FF8A2A", VariantFeature.FlameWings | VariantFeature.FireTail,
              "Lông cánh đỏ như tàn lửa, đuôi xòe như ngọn đuốc nhỏ; vỗ cánh là rơi xuống mưa tia lửa.");
            F(Species.Sparrow, Wa, "Chim Băng Lam", "Băng Lam", "#2E9BD6", "#FFE2C2", "#E9FBFF", "#7FDBFF", VariantFeature.WaterFins | VariantFeature.FrostCoat,
              "Xanh biếc như bói cá, đầu cánh đọng sương băng; lao xuống nước nhanh như mũi tên.");
            F(Species.Sparrow, Li, "Chim Thiên Quang", "Thiên Quang", "#F7C843", "#FFF6CF", "#FFFFFF", "#FFF0A0", VariantFeature.StarGlow | VariantFeature.Halo,
              "Vàng rực như nắng, đuôi có lông sáng lấp lánh; tiếng hót trong như chuông.");
            F(Species.Sparrow, St, "Chim Thiết Vũ", "Thiết Vũ", "#93A0AD", "#DCE2E8", "#4B5562", "#8FE3FF", VariantFeature.MetalPlates | VariantFeature.MetalClaws,
              "Lông cánh như lá thép mỏng, sắc như dao; bay qua là nghe tiếng kim loại ngân lên.");
            F(Species.Sparrow, Sh, "Chim Dạ Vũ", "Dạ Vũ", "#2E2C4A", "#56507E", "#9AE6FF", "#8FA8FF", VariantFeature.ShadowWisps | VariantFeature.GlowEyes,
              "Lông màu trời đêm điểm sao xanh, bay trong bóng tối không 1 tiếng động.");

            // ---- Đại bàng (model + chiêu tạm)
            F(Species.Eagle, Fi, "Đại Bàng Lửa", "Lửa", "#B8442A", "#FFD9B0", "#FFB238", "#FF7A1F", VariantFeature.FlameWings, "Cánh rực lửa như phượng.");
            F(Species.Eagle, Wa, "Đại Bàng Tuyết", "Tuyết", "#E9EEF3", "#FFFFFF", "#78B9E3", "#63D2FF", VariantFeature.FrostCoat | VariantFeature.WhiteCoat, "Trắng như núi tuyết.");
            F(Species.Eagle, Li, "Đại Bàng Sấm", "Sấm", "#3B4A6B", "#E9F0FF", "#FFE45C", "#FFF1A8", VariantFeature.LightningMarks | VariantFeature.GlowEyes, "Vỗ cánh là sấm chớp.");
            F(Species.Eagle, St, "Đại Bàng Thép", "Thép", "#6F7882", "#D3D9DF", "#F2C94C", "#8FE3FF", VariantFeature.MetalPlates | VariantFeature.MetalClaws, "Lông cánh như lưỡi dao thép.");
            F(Species.Eagle, Sh, "Đại Bàng Đêm", "Đêm", "#2F2838", "#E8E2F0", "#FF4D6D", "#C38BFF", VariantFeature.ShadowWisps | VariantFeature.GlowEyes, "Bóng đen sải cánh che cả mặt trăng.");

            // ---- Rắn: trườn, nọc độc, quấn siết
            F(Species.Snake, Fi, "Rắn Dung Nham", "Dung Nham", "#3A2A26", "#FF9A3D", "#FF5A1F", "#FF6A1A", VariantFeature.EmberMarks | VariantFeature.CobraHood,
              "Vảy đen nứt ra những vệt nham thạch đỏ rực, mang bành như miệng núi lửa; nọc nóng như lửa.");
            F(Species.Snake, Wa, "Rắn Băng Ngọc", "Băng Ngọc", "#2F8FC8", "#CDEFFF", "#F2FCFF", "#7FDBFF", VariantFeature.WaterFins | VariantFeature.FrostCoat,
              "Vảy xanh trong như ngọc bích, sống lưng có vây mỏng; trườn qua đâu đọng sương băng tới đó.");
            F(Species.Snake, Li, "Rắn Hoàng Kim", "Hoàng Kim", "#E8B93E", "#FFF0B8", "#FFFFFF", "#FFE27A", VariantFeature.StarGlow | VariantFeature.Halo,
              "Vảy vàng như kim loại quý, nhìn vào là chói mắt; cuộn mình lại như 1 vầng mặt trời nhỏ.");
            F(Species.Snake, St, "Rắn Thạch Nhãn", "Thạch Nhãn", "#7D858C", "#C9CED2", "#3E464E", "#8FE3FF", VariantFeature.MetalPlates | VariantFeature.GlowEyes,
              "Vảy cứng như đá xám ánh thép, đôi mắt xanh lạnh: ai nhìn thẳng vào là hóa đá trong chốc lát.");
            F(Species.Snake, Sh, "Rắn Độc Ảnh", "Độc Ảnh", "#4A2F66", "#B48BDC", "#7CFF6B", "#9DFF6B", VariantFeature.ShadowWisps | VariantFeature.GlowEyes,
              "Tím thẫm có vân độc xanh lục phát sáng, nọc độc mạnh nhất rừng; lẩn trong bóng tối như 1 làn khói.");

            // ---- Rùa (model + chiêu tạm)
            F(Species.Turtle, Fi, "Rùa Núi Lửa", "Núi Lửa", "#5A4A42", "#F2A65A", "#FF5A1F", "#FF7A1F", VariantFeature.LavaShell, "Mai nham thạch nứt đỏ.");
            F(Species.Turtle, Wa, "Rùa Biển", "Biển", "#3F8C8C", "#CFEDE6", "#7FD6E6", "#63D2FF", VariantFeature.WaterFins, "Chân như mái chèo, gọi được sóng nhỏ.");
            F(Species.Turtle, Li, "Rùa Pha Lê", "Pha Lê", "#BFE6E2", "#F4FFFD", "#9BE7FF", "#FFF1A8", VariantFeature.CrystalShell | VariantFeature.StarGlow, "Mai pha lê trong veo phát sáng.");
            F(Species.Turtle, St, "Rùa Thép", "Thép", "#6B747D", "#C6CCD2", "#3F4852", "#8FE3FF", VariantFeature.MetalPlates, "Mai thép đinh tán.");
            F(Species.Turtle, Sh, "Rùa Bóng", "Bóng", "#2F3A36", "#5E6E66", "#8AFFC1", "#C38BFF", VariantFeature.ShadowWisps, "Mai đen có rêu phát sáng.");

            // ---- Rồng: huyền thoại, bay, phun chiêu hệ bằng miệng
            F(Species.Dragon, Fi, "Rồng Hỏa Diệm", "Hỏa Diệm", "#C93A26", "#FFC98A", "#FFD24A", "#FF7A1F", VariantFeature.FlameWings | VariantFeature.FireTail | VariantFeature.FlameMane,
              "Vảy đỏ thẫm viền vàng, màng cánh như lửa cháy; mỗi hơi thở là 1 cột lửa.");
            F(Species.Dragon, Wa, "Rồng Thủy Thần", "Thủy Thần", "#2F86C8", "#BFE9FF", "#E8FBFF", "#7FDBFF", VariantFeature.WaterFins | VariantFeature.Whiskers,
              "Rồng nước phương Đông, râu dài, vây như sóng; bay tới đâu mưa rơi tới đó.");
            F(Species.Dragon, Li, "Rồng Thái Dương", "Thái Dương", "#F3C13A", "#FFF3C2", "#C0392B", "#FFE27A", VariantFeature.Halo | VariantFeature.StarGlow,
              "Rồng vàng hoàng gia, vảy sáng như nắng, sau đầu là vầng mặt trời.");
            F(Species.Dragon, St, "Rồng Thiết Lân", "Thiết Lân", "#6F7B88", "#D7DDE3", "#3E4955", "#8FE3FF", VariantFeature.MetalPlates | VariantFeature.MetalClaws,
              "Vảy thép đen bóng xếp lớp như giáp trụ, vuốt và sừng sắc lẹm.");
            F(Species.Dragon, Sh, "Rồng Hư Không", "Hư Không", "#2A2336", "#57476E", "#B266FF", "#C38BFF", VariantFeature.ShadowWisps | VariantFeature.GlowEyes,
              "Cánh như màn đêm đầy sao tím, mắt tím rực; nơi rồng bay qua ánh sáng cũng tắt.");

            foreach (SpeciesForm f in t)
                if (f == null) throw new InvalidOperationException("Thiếu dạng loài × hệ trong SpeciesForms");
            return t;
        }
    }
}
