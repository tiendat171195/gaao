using UnityEngine;

namespace PawFit.Pet.View
{
    /// <summary>
    /// Dựng hình thú cho 1 GameObject theo loài (Phase 19): mèo dùng model Gen 1 (nếu nạp được), các loài khác (và mèo khi thiếu kit Gen 1)
    /// dựng từ bản vẽ kỹ thuật / model ngoài (<see cref="SpeciesAvatar"/>); hỏng hết thì dùng thú tạm bằng khối.
    /// </summary>
    public static class PetAvatarFactory
    {
        /// <summary>DEV: mèo cũng dựng từ bản vẽ (so sánh với model Gen 1).</summary>
        public static bool CatFromBlueprint { get; set; }

        public static IPetAvatar Create(GameObject host, PetDna dna, bool forcePlaceholder = false)
        {
            bool cat = dna == null || dna.Species == (int)Species.Cat;
            if (!forcePlaceholder && cat && !CatFromBlueprint && Gen1PetAvatar.KitAvailable)
            {
                var gen1 = host.AddComponent<Gen1PetAvatar>();
                gen1.Build(dna);
                if (gen1.IsBuilt) return gen1;
                Object.Destroy(gen1);
            }
            if (!forcePlaceholder)
            {
                var species = host.AddComponent<SpeciesAvatar>();
                species.Build(dna);
                if (species.IsBuilt) return species;
                Object.Destroy(species);
            }
            var placeholder = host.AddComponent<PlaceholderPetAvatar>();
            placeholder.Build(dna);
            return placeholder;
        }
    }
}
