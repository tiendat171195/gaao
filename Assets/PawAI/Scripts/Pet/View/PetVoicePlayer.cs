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

        /// <summary>G109: giọng riêng của bé này, lệch tối đa ±3% (Manner.Pitch).</summary>
        public static float Tone { get; set; } = 1f;

        private static VoiceMood _said;
        private static float _saidPitch = 1f;

        /// <summary>
        /// Bé kêu theo cảm xúc. Mỗi cảm xúc có nhiều bản thu nên cao độ chỉ lệch rất ít (`jitter` tối đa 3%): giọng thật mà kéo cao / trầm
        /// nhiều thì nghe ra ngay là băng tua.
        /// </summary>
        public static void Play(VoiceMood mood, float volume = 0.5f, float jitter = 0.03f)
        {
            float j = UnityEngine.Mathf.Min(0.03f, jitter);
            _said = mood;
            _saidPitch = PetVoices.Pitch(Stage) * Tone * (1f + UnityEngine.Random.Range(-j, j));
            Sfx.Play(PetVoices.Sound(Species, mood), volume, _saidPitch);
        }

        /// <summary>Tiếng vọng: đúng tiếng vừa kêu, nhỏ hơn, dội từ 1 bên.</summary>
        public static void Echo(float volume, float pan) => Sfx.Again(PetVoices.Sound(Species, _said), volume, _saidPitch, pan);

        /// <summary>Bé khác kêu (đối thủ trong trận): giọng theo tuổi của bé đó, lệch về phía bé đó.</summary>
        public static void PlayFor(EvolutionStage stage, VoiceMood mood, float volume, float pan, float tone = 1f) =>
            Sfx.Play(PetVoices.Sound(Species, mood), volume, PetVoices.Pitch(stage) * UnityEngine.Random.Range(0.93f, 0.99f) * tone, pan);
    }
}
