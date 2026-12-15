using PawAI.Core.Unity;

namespace PawAI.Pet.View
{
    /// <summary>
    /// Phase 27 mốc 4: phát tiếng kêu của bé đang nuôi (đúng loài, bé nhỏ kêu cao, bé lớn kêu trầm). Mọi chỗ bé "kêu" gọi lớp này
    /// thay vì tự chọn tiếng, để loài mới chỉ cần thêm bộ tiếng ở <see cref="PetVoices"/>. Vườn gắn loài + tuổi bé khi bé đổi.
    /// </summary>
    public static class PetVoicePlayer
    {
        public static Species Species { get; set; } = Species.Cat;

        public static EvolutionStage Stage { get; set; } = EvolutionStage.Baby;

        /// <summary>Bé kêu theo cảm xúc (cao độ lệch ngẫu nhiên ±`jitter` cho đỡ nhàm).</summary>
        public static void Play(VoiceMood mood, float volume = 0.5f, float jitter = 0.06f)
        {
            float pitch = PetVoices.Pitch(Stage) * (1f + UnityEngine.Random.Range(-jitter, jitter));
            Sfx.Play(PetVoices.Sound(Species, mood), volume, pitch);
        }
    }
}
