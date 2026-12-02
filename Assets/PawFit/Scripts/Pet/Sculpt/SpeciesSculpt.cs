using PawFit.Core;

namespace PawFit.Pet
{
    /// <summary>
    /// Chọn bộ dựng thân da liền theo loài (Phase 20): 5 loài đã làm đẹp (Mèo, Hổ, Chim, Rắn, Rồng) có bộ xương + thân riêng;
    /// 7 loài còn lại trả null = tạm dùng model ghép khối cũ (BlueprintBuilder) cho tới khi làm tiếp.
    /// </summary>
    public static class SpeciesSculpt
    {
        public static bool Has(Species s) => s == Species.Cat || s == Species.Tiger || s == Species.Sparrow || s == Species.Snake || s == Species.Dragon;

        private static StatsConfig _stats;

        /// <summary>Bản dựng của 1 con ở giai đoạn + hệ (dáng thân theo chỉ số tự tính). null = loài chưa có thân da liền.</summary>
        public static SculptSpec For(PetDna dna, EvolutionStage stage, AdultForm form, StatsConfig cfg = null)
        {
            if (dna == null || !Has((Species)dna.Species)) return null;
            cfg = cfg ?? (_stats ?? (_stats = GameConfig.CreateDefault().Stats));
            BodyShape shape = BodyShapeRules.ShapeFor(dna, stage, form, cfg);
            switch ((Species)dna.Species)
            {
                case Species.Cat:
                case Species.Tiger:
                    return FelineSculpt.Build(dna, stage, form, shape);
                case Species.Sparrow:
                    return BirdSculpt.Build(dna, stage, form, shape);
                case Species.Snake:
                    return SnakeSculpt.Build(dna, stage, form, shape);
                case Species.Dragon:
                    return DragonSculpt.Build(dna, stage, form, shape);
                default:
                    return null;
            }
        }
    }
}
