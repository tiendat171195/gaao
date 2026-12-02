using PawFit.Core;

namespace PawFit.Pet
{
    /// <summary>
    /// 5 bộ thú test (Phase 20): 5 loài đã làm đẹp trọn × đủ 5 hệ để thử nhanh (bảng DEV ▸ Loài thú, ảnh xem trước, FBX mẫu Tools/Blender).
    /// DNA dựng cố định từ seed: lần nào cũng ra đúng con đó. Hệ do tiến hóa quyết định nên bộ test ghi luôn hệ của dạng Adult.
    /// </summary>
    public static class SpeciesTestSets
    {
        public sealed class Set
        {
            public string Name;
            public Species Species;
            public int Variant;
            public AdultForm Element;
            public ulong Seed;

            /// <summary>Tên file (FBX mẫu / ảnh): không dấu, không khoảng trắng.</summary>
            public string File;
        }

        public static readonly Set[] All =
        {
            new Set { Name = "Mèo Hỏa Ngục", Species = Species.Cat, Variant = 0, Element = AdultForm.Fire, Seed = 2001, File = "cat_fire" },
            new Set { Name = "Chim Băng Lam", Species = Species.Sparrow, Variant = 0, Element = AdultForm.Water, Seed = 2002, File = "bird_water" },
            new Set { Name = "Rắn Thạch Nhãn", Species = Species.Snake, Variant = 0, Element = AdultForm.Steel, Seed = 2003, File = "snake_steel" },
            new Set { Name = "Hổ Kim Quang", Species = Species.Tiger, Variant = 0, Element = AdultForm.Light, Seed = 2004, File = "tiger_light" },
            new Set { Name = "Rồng Hư Không", Species = Species.Dragon, Variant = 0, Element = AdultForm.Shadow, Seed = 2005, File = "dragon_shadow" },
        };

        public static PetDna Dna(Set s)
        {
            PetDna d = DnaGenerator.Random(new SeededRandom(s.Seed), 1, s.Species, s.Variant);
            d.HornCount = s.Species == Species.Dragon ? 2 : d.HornCount;
            return d;
        }

        /// <summary>Dáng thân theo chỉ số của loài ở giai đoạn đó (chỉ số chuẩn × hệ số loài + thưởng dạng Adult).</summary>
        public static BodyShape ShapeFor(PetDna dna, EvolutionStage stage, AdultForm form, StatsConfig c) => BodyShapeRules.ShapeFor(dna, stage, form, c);

        /// <summary>Bản vẽ của 1 bộ test ở giai đoạn đó.</summary>
        public static SpeciesBlueprint Blueprint(Set s, EvolutionStage stage, StatsConfig c)
        {
            PetDna d = Dna(s);
            return BlueprintBuilder.Build(d, stage, s.Element, ShapeFor(d, stage, s.Element, c));
        }
    }
}
