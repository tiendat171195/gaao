using PawFit.Core;

namespace PawFit.Pet
{
    /// <summary>
    /// 5 bộ thú test (Phase 19): đủ 5 dáng thân + đủ 5 hệ để thử nhanh (bảng DEV ▸ Loài thú, ảnh xem trước, FBX mẫu Tools/Blender).
    /// DNA dựng cố định từ seed: lần nào cũng ra đúng con đó.
    /// </summary>
    public static class SpeciesTestSets
    {
        public sealed class Set
        {
            public string Name;
            public Species Species;
            public int Variant;
            public ulong Seed;

            /// <summary>Tên file (FBX mẫu / ảnh): không dấu, không khoảng trắng.</summary>
            public string File;
        }

        public static readonly Set[] All =
        {
            new Set { Name = "Hổ Lửa", Species = Species.Tiger, Variant = 1, Seed = 1901, File = "tiger_fire" },
            new Set { Name = "Tam Đầu Ưng", Species = Species.Eagle, Variant = 5, Seed = 1902, File = "eagle_three_heads" },
            new Set { Name = "Mãng Xà Hai Đầu", Species = Species.Snake, Variant = 5, Seed = 1903, File = "snake_twin_heads" },
            new Set { Name = "Gà Phượng", Species = Species.Chicken, Variant = 2, Seed = 1904, File = "chicken_phoenix" },
            new Set { Name = "Rồng Nước", Species = Species.Dragon, Variant = 1, Seed = 1905, File = "dragon_water" },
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
            AdultForm form = SpeciesCatalog.FormOf(d);
            return BlueprintBuilder.Build(d, stage, form, ShapeFor(d, stage, form, c));
        }
    }
}
