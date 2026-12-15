using System;
using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Core.Audio;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Tiếng bé theo loài (Brain v2 mốc 4): mỗi cảm xúc một tiếng mèo riêng, ngữ điệu đúng (hỏi thì lên giọng, buồn thì xuống giọng), bong bóng ký hiệu thay chữ.</summary>
    public class PetVoiceTests
    {
        [Test]
        public void EachMood_HasOwnCatSound_AndGlyph()
        {
            var sounds = new HashSet<SoundId>();
            foreach (VoiceMood m in Enum.GetValues(typeof(VoiceMood)))
            {
                sounds.Add(PetVoices.Sound(Species.Cat, m));
                Assert.IsFalse(string.IsNullOrEmpty(PetVoices.Glyph(m)), m.ToString());
                Assert.LessOrEqual(PetVoices.Glyph(m).Length, 4, "bong bóng ký hiệu ngắn");
            }
            Assert.AreEqual(Enum.GetValues(typeof(VoiceMood)).Length, sounds.Count, "mỗi cảm xúc một tiếng khác nhau");
            foreach (SoundId id in sounds) StringAssert.StartsWith("Cat", id.ToString(), "bé mèo chỉ kêu tiếng mèo");
        }

        [Test]
        public void Baby_SoundsHigher_ThanAdult()
        {
            Assert.Greater(PetVoices.Pitch(EvolutionStage.Baby), PetVoices.Pitch(EvolutionStage.Teen));
            Assert.Greater(PetVoices.Pitch(EvolutionStage.Teen), PetVoices.Pitch(EvolutionStage.Adult));
        }

        [Test]
        public void PetLine_Kinds()
        {
            Assert.IsTrue(PetLine.Words("Chào bạn", VoiceMood.Hello).Spoken);
            Assert.IsFalse(PetLine.Words("  ", VoiceMood.Hello).Spoken, "câu rỗng = chỉ kêu");
            Assert.IsFalse(PetLine.Sound(VoiceMood.Ask).Quiet);
            Assert.IsTrue(PetLine.Murmur(VoiceMood.Ask).Quiet);
        }

        /// <summary>Cao độ (Hz) đoạn [from, to) theo tự tương quan.</summary>
        private static float PitchOf(float[] s, float from, float to)
        {
            int a = (int)(s.Length * from), n = (int)(s.Length * to) - a;
            int minLag = SoundSynth.Rate / 1400, maxLag = SoundSynth.Rate / 250;
            double best = double.MinValue; int lag = minLag;
            for (int L = minLag; L <= maxLag; L++)
            {
                double sum = 0, e = 1e-9;
                for (int i = a; i < a + n - L; i++) { sum += s[i] * s[i + L]; e += s[i] * s[i]; }
                double r = sum / e;
                if (r > best) { best = r; lag = L; }
            }
            return SoundSynth.Rate / (float)lag;
        }

        [Test]
        public void Intonation_AskRises_SadFalls()
        {
            float[] ask = SoundSynth.Sound(SoundId.CatMeowAsk);
            Assert.Greater(PitchOf(ask, 0.7f, 0.85f), PitchOf(ask, 0.15f, 0.3f) * 1.1f, "meo? cuối câu lên giọng");
            float[] sad = SoundSynth.Sound(SoundId.CatMewSad);
            Assert.Less(PitchOf(sad, 0.7f, 0.85f), PitchOf(sad, 0.15f, 0.3f) * 0.95f, "meo buồn đi xuống");
        }

        [Test]
        public void CatSounds_AreDistinct()
        {
            var ids = new[] { SoundId.CatMeow, SoundId.CatTrill, SoundId.CatChirp, SoundId.CatMeowAsk, SoundId.CatMewSad, SoundId.CatYawn, SoundId.CatMrr, SoundId.CatMew, SoundId.CatGrumble };
            var sig = new HashSet<string>();
            foreach (SoundId id in ids)
            {
                float[] s = SoundSynth.Sound(id);
                sig.Add(s.Length + ":" + Math.Round(s[s.Length / 2], 3));
                Assert.Less(s.Length, SoundSynth.Rate * 1.6f, id + ": tiếng kêu ngắn gọn");
            }
            Assert.AreEqual(ids.Length, sig.Count);
        }
    }
}
