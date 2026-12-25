using PawAI.Core.Audio;

namespace PawAI.Pet
{
    /// <summary>
    /// Phase 27 mốc 4: bé kêu kiểu gì (mỗi loài 1 bộ tiếng). Bé không có câu nào viết sẵn trong code: chữ chỉ đến từ bộ não LLM,
    /// không có câu LLM thì bé chỉ kêu + 1 dấu nhỏ trên đầu (♪ ♥ ? …), giống thú thật.
    /// </summary>
    public enum VoiceMood
    {
        /// <summary>Nói chuyện thường ("meo").</summary>
        Talk = 0,
        /// <summary>Chào, mừng bạn tới (kêu rung "brrrp").</summary>
        Hello = 1,
        /// <summary>Vui, thích ("mrrp!").</summary>
        Happy = 2,
        /// <summary>Đòi, hỏi, nhắc ("meo?" lên giọng cuối).</summary>
        Ask = 3,
        /// <summary>Buồn, tủi (kêu rên xuống giọng).</summary>
        Sad = 4,
        /// <summary>Buồn ngủ (ngáp).</summary>
        Sleepy = 5,
        /// <summary>Dễ chịu, thoải mái ("mrr" khe khẽ).</summary>
        Content = 6,
        /// <summary>Ngạc nhiên, tò mò ("mi!" ngắn).</summary>
        Surprise = 7,
        /// <summary>Khó chịu, cằn nhằn (gừ trầm).</summary>
        Grumble = 8,
        /// <summary>Không chịu ("ưm": lắc đầu chê đồ ăn, chưa hiểu, đang mệt).</summary>
        Refuse = 9,
        /// <summary>Trong trận: gầm gừ ra đòn (ngắn, gắt).</summary>
        Attack = 10,
        /// <summary>Trong trận: kêu đau khi trúng đòn.</summary>
        Hurt = 11,
        /// <summary>Trong trận: gào dài lúc tung Tuyệt chiêu.</summary>
        Yowl = 12,
    }

    /// <summary>1 lần bé "nói": có chữ (câu bộ não LLM viết) hoặc chỉ kêu. Quiet = kêu mà không hiện dấu trên đầu.</summary>
    public readonly struct PetLine
    {
        public readonly string Text;
        public readonly VoiceMood Mood;
        public readonly bool Quiet;

        private PetLine(string text, VoiceMood mood, bool quiet)
        {
            Text = string.IsNullOrWhiteSpace(text) ? null : text;
            Mood = mood;
            Quiet = quiet;
        }

        /// <summary>Có chữ để hiện không.</summary>
        public bool Spoken => Text != null;

        /// <summary>Câu của bộ não LLM (null / rỗng = chỉ kêu).</summary>
        public static PetLine Words(string text, VoiceMood mood) => new PetLine(text, mood, false);

        /// <summary>Chỉ kêu + dấu nhỏ trên đầu.</summary>
        public static PetLine Sound(VoiceMood mood) => new PetLine(null, mood, false);

        /// <summary>Chỉ kêu, không hiện gì (vd lúc bong bóng mong muốn đang hiện).</summary>
        public static PetLine Murmur(VoiceMood mood) => new PetLine(null, mood, true);

        public override string ToString() => Text ?? ("(" + Mood + ")");
    }

    /// <summary>Bộ tiếng kêu theo loài + dấu trên đầu theo cảm xúc (C# thuần, test được).</summary>
    public static class PetVoices
    {
        private static readonly SoundId[] Cat =
        {
            SoundId.CatMeow, SoundId.CatTrill, SoundId.CatChirp, SoundId.CatMeowAsk, SoundId.CatMewSad,
            SoundId.CatYawn, SoundId.CatMrr, SoundId.CatMew, SoundId.CatGrumble, SoundId.CatRefuse,
            SoundId.CatAttack, SoundId.CatHurt, SoundId.CatYowl,
        };

        private static readonly string[] Glyphs = { "♪", "♪♪", "♥", "?", "…", "z z", "~", "!", "…!", "…", "!", "!", "!!" };

        /// <summary>Tiếng của loài cho cảm xúc này. Loài chưa có bộ riêng thì dùng bộ của <see cref="SpeciesMind.Voice"/>.</summary>
        public static SoundId Sound(Species species, VoiceMood mood)
        {
            SoundId[] set = Set(SpeciesMind.For(species).Voice);
            int i = (int)mood;
            return i >= 0 && i < set.Length ? set[i] : set[0];
        }

        /// <summary>Dấu nhỏ hiện trên đầu khi bé chỉ kêu.</summary>
        public static string Glyph(VoiceMood mood)
        {
            int i = (int)mood;
            return i >= 0 && i < Glyphs.Length ? Glyphs[i] : Glyphs[0];
        }

        /// <summary>Bé nhỏ kêu cao hơn, bé lớn kêu trầm hơn (tỉ lệ cao độ khi phát).</summary>
        public static float Pitch(EvolutionStage stage)
        {
            switch (stage)
            {
                case EvolutionStage.Baby: return 1.12f;
                case EvolutionStage.Child: return 1.06f;
                case EvolutionStage.Teen: return 1f;
                case EvolutionStage.Adult: return 0.94f;
                default: return 0.9f;
            }
        }

        private static SoundId[] Set(string voice)
        {
            switch (voice)
            {
                default: return Cat;   // "cat" (loài mới thêm bộ tiếng ở đây)
            }
        }
    }
}
