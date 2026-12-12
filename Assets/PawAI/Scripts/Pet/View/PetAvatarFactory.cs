using UnityEngine;

namespace PawAI.Pet.View
{
    /// <summary>
    /// Dựng hình thú cho 1 GameObject theo loài: model ngoài trong Resources/Pets/Species (mèo: bộ Hunyuan theo tiến hóa, 12/2026),
    /// thiếu model thì dựng bằng khối từ bản vẽ (<see cref="SpeciesAvatar"/>); hỏng hết thì dùng thú tạm bằng khối.
    /// Bộ model mèo Gen 1 cũ đã bỏ khỏi game (12/2026, còn trong lịch sử git).
    /// </summary>
    public static class PetAvatarFactory
    {
        public static IPetAvatar Create(GameObject host, PetDna dna, bool forcePlaceholder = false)
        {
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
