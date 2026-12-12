using UnityEngine;

namespace PawAI.Pet.View
{
    /// <summary>
    /// Dựng hình thú cho 1 GameObject theo loài (Phase 19): mèo dùng model Gen 1 (nếu nạp được), các loài khác (và mèo khi thiếu kit Gen 1)
    /// dựng từ bản vẽ kỹ thuật / model ngoài (<see cref="SpeciesAvatar"/>); hỏng hết thì dùng thú tạm bằng khối.
    /// Có bộ model mèo theo tiến hóa (Resources/Pets/Species/Cat_*, Hunyuan 12/2026) thì mèo dùng bộ đó trước, Gen 1 chỉ còn là dự phòng.
    /// </summary>
    public static class PetAvatarFactory
    {
        /// <summary>DEV: mèo cũng dựng từ bản vẽ (so sánh với model Gen 1).</summary>
        public static bool CatFromBlueprint { get; set; }

        private static int _catModels = -1;

        /// <summary>Có model mèo theo tiến hóa trong Resources/Pets/Species/ (dò file Cat_Baby, nạp 1 lần).</summary>
        public static bool CatEvolutionModels
        {
            get
            {
                if (_catModels < 0)
                    _catModels = Resources.Load<GameObject>(SpeciesModel.ExternalFolder +
                                                            ModelCatalog.Name(Species.Cat, EvolutionStage.Baby, AdultForm.None)) != null ? 1 : 0;
                return _catModels == 1;
            }
        }

        public static IPetAvatar Create(GameObject host, PetDna dna, bool forcePlaceholder = false)
        {
            bool cat = dna == null || dna.Species == (int)Species.Cat;
            bool modelsFirst = SpeciesAvatar.UseExternalModels && CatEvolutionModels;
            bool gen1 = !forcePlaceholder && cat && !CatFromBlueprint && Gen1PetAvatar.KitAvailable;
            if (gen1 && !modelsFirst && TryGen1(host, dna, out IPetAvatar g)) return g;
            if (!forcePlaceholder)
            {
                var species = host.AddComponent<SpeciesAvatar>();
                species.Build(dna);
                if (species.IsBuilt) return species;
                Object.Destroy(species);
            }
            if (gen1 && modelsFirst && TryGen1(host, dna, out g)) return g;   // bộ model mèo lỗi: lùi về Gen 1
            var placeholder = host.AddComponent<PlaceholderPetAvatar>();
            placeholder.Build(dna);
            return placeholder;
        }

        private static bool TryGen1(GameObject host, PetDna dna, out IPetAvatar avatar)
        {
            avatar = null;
            if (dna == null) return false;
            var g = host.AddComponent<Gen1PetAvatar>();
            g.Build(dna);
            if (g.IsBuilt) { avatar = g; return true; }
            Object.Destroy(g);
            return false;
        }
    }
}
