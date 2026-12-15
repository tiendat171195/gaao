using NUnit.Framework;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Gợi ý có sẵn trong ô chat: chạm là gửi như gõ, nên mỗi gợi ý phải đọc ra đúng ý và bé học được.</summary>
    public class ChatSuggestionTests
    {
        private static BrainData NewBrain() => BrainRules.NewBrain(new HiddenGenes { Seed = 7, Personality = Personality.Playful }, Species.Cat);

        [Test]
        public void Suggestions_CallPetByName_AndUseSpeciesSound()
        {
            var cat = ChatRules.Suggestions("Mi", Species.Cat);
            CollectionAssert.Contains(cat, "Mi ơi");
            CollectionAssert.Contains(cat, "Lại đây");
            CollectionAssert.Contains(cat, "Ngồi xuống");
            CollectionAssert.Contains(cat, "Meo meo");
            CollectionAssert.Contains(ChatRules.Suggestions("Mực", Species.Dog), "Gâu gâu");
            Assert.AreEqual("Bánh ơi", ChatRules.Suggestions("Bánh Bao Béo", Species.Cat)[0], "tên dài thì gọi chữ đầu");
            Assert.AreEqual("Lại đây", ChatRules.Suggestions("  ", Species.Cat)[0], "chưa có tên thì bỏ gợi ý gọi tên");
            foreach (string s in cat) Assert.LessOrEqual(s.Length, ChatRules.MaxSaidChars);
        }

        [Test]
        public void LeftCounter_CountsDownFromLimit()
        {
            Assert.AreEqual("Còn 120 ký tự", ChatRules.LeftText(""));
            Assert.AreEqual(ChatRules.MaxSaidChars - 7, ChatRules.Left("Mi ơi à"));
            Assert.AreEqual(0, ChatRules.Left(new string('a', 200)), "không âm");
            Assert.AreEqual(120, ChatRules.Left(null));
        }

        [Test]
        public void EverySuggestion_ReadsAsIntended()
        {
            OwnerSaid call = ChatRules.Read("Mi ơi", "Mi");
            Assert.IsTrue(call.CalledPet);
            Assert.AreEqual(ChatIntent.Talk, call.Intent, "gọi tên: bé nhận ra tên thì chạy lại");
            Assert.AreEqual(ChatCommand.Come, ChatRules.Read("Lại đây", "Mi").Command);
            OwnerSaid sit = ChatRules.Read("Ngồi xuống", "Mi");
            Assert.AreEqual(ChatIntent.Command, sit.Intent);
            Assert.AreEqual(ChatCommand.Sit, sit.Command);
            Assert.AreEqual(ChatCommand.Sit, ChatRules.Read("ngoi xuong", "Mi").Command, "gõ không dấu cũng hiểu");
            Assert.AreEqual(ChatIntent.Mimic, ChatRules.Read("Meo meo", "Mi").Intent);
            Assert.AreEqual(ChatIntent.Mimic, ChatRules.Read("Gâu gâu", "Mi").Intent);
            Assert.AreEqual(ChatIntent.Praise, ChatRules.Read("Ngoan quá", "Mi").Intent);
            Assert.AreEqual(ChatCommand.Play, ChatRules.Read("Chơi nhé", "Mi").Command);
            Assert.AreNotEqual(ChatIntent.Mimic, ChatRules.Read("con mèo nhà ai đẹp thế", "Mi").Intent, "chữ \"mèo\" không phải bắt chước tiếng kêu");
        }

        [Test]
        public void NewbornCat_LearnsSit_AndMimic()
        {
            BrainData b = NewBrain();
            int need = SpeciesMind.For(Species.Cat).HearsToLearn;
            OwnerSaid s = default;
            for (int i = 1; i <= need; i++) s = ChatRules.Hear(b, ChatRules.Read("Ngồi xuống", "Mi"));
            Assert.IsTrue(s.Understood);
            Assert.AreEqual("cmd:Sit", s.JustLearned);
            Assert.AreEqual(VoiceMood.Content, ChatRules.MoodOf(s));
            StringAssert.Contains("ngồi xuống", ChatRules.MemoryOf(s, "Mi"));
            StringAssert.Contains("ngồi xuống", ChatRules.Gist(s, null));

            OwnerSaid m = ChatRules.Hear(b, ChatRules.Read("Meo meo", "Mi"));
            Assert.AreEqual(VoiceMood.Hello, ChatRules.MoodOf(m), "chưa quen thì kêu chào lại");
            m = ChatRules.Hear(b, ChatRules.Read("Meo meo", "Mi"));
            Assert.IsTrue(m.Understood, "tiếng kêu là giọng điệu: bé quen nhanh");
            Assert.AreEqual(VoiceMood.Happy, ChatRules.MoodOf(m));
        }
    }

    public class ChatSitInstinctTests
    {
        private GardenFixture _f;
        private InstinctService _in;

        [SetUp]
        public void SetUp()
        {
            _f = new GardenFixture();
            _in = new InstinctService(_f.Pets, _f.Time, _f.Bus, _f.Layout, new SeededRandom(3), utc => utc);
            _f.Pets.SetNeedForDebug(NeedType.Satiety, 90f);
            _f.Pets.SetNeedForDebug(NeedType.Energy, 90f);
            _f.Pets.SetNeedForDebug(NeedType.Hygiene, 90f);
            _f.Pets.SetNeedForDebug(NeedType.Mood, 80f);
        }

        [Test]
        public void Sit_Understood_PetSitsWhereItIs_LookingAtYou()
        {
            _f.Bus.Publish(new OwnerTalked(new OwnerSaid { Understood = true, Intent = ChatIntent.Command, Command = ChatCommand.Sit }));
            InstinctChoice c = _in.Choose(_f.Pos);
            Assert.AreEqual(IdleAct.Sit, c.Pose);
            Assert.IsTrue(c.LookAtPlayer);
            Assert.IsFalse(c.Run);
            Assert.AreEqual(_f.Pos, c.Target.Value, "ngồi ngay tại chỗ");
        }

        [Test]
        public void Sit_NotYetUnderstood_DoesNothingSpecial()
        {
            _f.Bus.Publish(new OwnerTalked(new OwnerSaid { Understood = false, Intent = ChatIntent.Command, Command = ChatCommand.Sit }));
            InstinctChoice c = _in.Choose(_f.Pos);
            Assert.IsFalse(c != null && c.Pose == IdleAct.Sit && c.LookAtPlayer && c.Target == _f.Pos && c.Drive == PetDrive.WatchPlayer && c.Linger == 12f,
                           "bé chưa hiểu lệnh thì không ngồi theo lệnh");
        }
    }
}
