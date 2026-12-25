using System;
using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Core.Audio;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Tiếng bé theo loài (Brain v2 mốc 4): mỗi cảm xúc một tiếng mèo riêng, bong bóng ký hiệu thay chữ.</summary>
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

        [Test]
        public void BattleAndRefuse_MapToTheirOwnRecordings()
        {
            Assert.AreEqual(SoundId.CatAttack, PetVoices.Sound(Species.Cat, VoiceMood.Attack));
            Assert.AreEqual(SoundId.CatHurt, PetVoices.Sound(Species.Cat, VoiceMood.Hurt));
            Assert.AreEqual(SoundId.CatYowl, PetVoices.Sound(Species.Cat, VoiceMood.Yowl));
            Assert.AreEqual(SoundId.CatRefuse, PetVoices.Sound(Species.Cat, VoiceMood.Refuse));
        }
    }
}
