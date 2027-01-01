using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Mốc 5: chủ gõ chat với bé. Luật đọc ý + đếm số lần nghe; LLM viết câu bé trả lời từ não + đoạn chat.</summary>
    public class OwnerChatRulesTests
    {
        private static BrainData NewBrain() => BrainRules.NewBrain(new HiddenGenes { Seed = 7, Personality = Personality.Playful }, Species.Cat);

        [Test]
        public void Read_FindsIntent_WithOrWithoutAccents()
        {
            Assert.AreEqual(ChatIntent.Greet, ChatRules.Read("Chào Kem", "Kem").Intent);
            Assert.AreEqual(ChatIntent.Praise, ChatRules.Read("Kem giỏi quá", "Kem").Intent);
            Assert.AreEqual(ChatIntent.Love, ChatRules.Read("thuong Kem nhieu", "Kem").Intent);
            Assert.AreEqual(ChatIntent.Scold, ChatRules.Read("Không được cắn dây điện", "Kem").Intent);
            Assert.AreEqual(ChatIntent.Bye, ChatRules.Read("bye nha", "Kem").Intent);
            Assert.AreEqual(ChatIntent.Bye, ChatRules.Read("Chúc ngủ ngon nhé", "Kem").Intent, "chúc ngủ ngon là tạm biệt, không phải lệnh đi ngủ");
            OwnerSaid come = ChatRules.Read("Kem lại đây", "Kem");
            Assert.AreEqual(ChatIntent.Command, come.Intent);
            Assert.AreEqual(ChatCommand.Come, come.Command);
            Assert.IsTrue(come.CalledPet, "gọi đúng tên bé");
            Assert.AreEqual(ChatCommand.Eat, ChatRules.Read("đi ăn thôi", "Kem").Command);
            Assert.AreEqual(ChatIntent.Question, ChatRules.Read("hôm nay vui không?", "Kem").Intent);
            Assert.AreEqual(ChatIntent.Talk, ChatRules.Read("trời hôm nay đẹp", "Kem").Intent);
            Assert.IsNull(ChatRules.Read("   ", "Kem").Text, "câu rỗng bỏ qua");
        }

        [Test]
        public void Read_Introduce_TakesOwnerName()
        {
            OwnerSaid s = ChatRules.Read("Mình tên là đạt nha", "Kem");
            Assert.AreEqual(ChatIntent.Introduce, s.Intent);
            Assert.AreEqual("Đạt", s.OwnerName);
            Assert.AreEqual("Minh Anh", ChatRules.Read("gọi mình là minh anh", "Kem").OwnerName);
            Assert.IsNull(ChatRules.CleanName("<b>@@</b>"));
            string longName = ChatRules.CleanName("Abcdefghijklmnopqrstuvwxyz");
            Assert.IsTrue(longName == null || longName.Length <= ChatRules.MaxNameChars, "tên quá dài bị cắt / bỏ");
        }

        [Test]
        public void NewbornCat_LearnsCommand_AfterHearingEnough()
        {
            BrainData b = NewBrain();
            int need = SpeciesMind.For(Species.Cat).HearsToLearn;
            OwnerSaid s = default;
            for (int i = 1; i <= need; i++)
            {
                s = ChatRules.Hear(b, ChatRules.Read("lại đây", "Kem"));
                if (i < need)
                {
                    Assert.IsFalse(s.Understood, "bé sơ sinh chưa hiểu lệnh");
                    Assert.AreEqual(VoiceMood.Ask, ChatRules.MoodOf(s), "chưa hiểu thì ngơ ngác");
                }
            }
            Assert.IsTrue(s.Understood);
            Assert.AreEqual("cmd:Come", s.JustLearned, "lần đủ đầu tiên: bé vừa học được");
            Assert.AreEqual(VoiceMood.Hello, ChatRules.MoodOf(s));
            StringAssert.Contains("gọi", ChatRules.MemoryOf(s, "Kem"));
            OwnerSaid again = ChatRules.Hear(b, ChatRules.Read("lại đây", "Kem"));
            Assert.IsTrue(again.Understood);
            Assert.IsNull(again.JustLearned);
        }

        [Test]
        public void Name_KnownAfterBeingCalled_Introduce_UnderstoodAtOnce()
        {
            BrainData b = NewBrain();
            OwnerSaid s = default;
            for (int i = 0; i < 4; i++) s = ChatRules.Hear(b, ChatRules.Read("Kem ơi", "Kem"));
            Assert.IsTrue(s.KnowsName, "nghe gọi tên đủ lần thì nhận ra tên mình");
            OwnerSaid intro = ChatRules.Hear(b, ChatRules.Read("tên mình là Dat", "Kem"));
            Assert.IsTrue(intro.Understood);
            StringAssert.Contains("Dat", ChatRules.MemoryOf(intro, "Kem"));
        }

        [Test]
        public void Tone_LearnedFaster_ThanCommands_HeardListCapped()
        {
            BrainData b = NewBrain();
            OwnerSaid s = ChatRules.Hear(b, ChatRules.Read("giỏi lắm", "Kem"));
            Assert.IsFalse(s.Understood);
            s = ChatRules.Hear(b, ChatRules.Read("giỏi lắm", "Kem"));
            Assert.IsTrue(s.Understood, "giọng khen bé hiểu sau 2 lần");
            Assert.AreEqual(VoiceMood.Happy, ChatRules.MoodOf(s));
            for (int i = 0; i < 100; i++) ChatRules.Count(b, "k" + i, 1);
            Assert.LessOrEqual(b.Heard.Count, ChatRules.MaxHeard);
            Assert.IsTrue(b.Heard.Any(h => h.Key == "tone:Praise"), "từ nghe nhiều được giữ, bỏ từ nghe ít");
        }

        [Test]
        public void ChatLog_Capped_RecentFormatsBothSides()
        {
            BrainData b = NewBrain();
            for (int i = 0; i < 30; i++) ChatRules.Add(b, new ChatLine { Owner = true, Text = "câu " + i });
            ChatRules.Add(b, new ChatLine { Mood = (int)VoiceMood.Happy });
            Assert.LessOrEqual(b.Chat.Count, ChatRules.MaxChat);
            List<string> recent = ChatRules.Recent(b, 2, "Kem", "Đạt");
            Assert.AreEqual(2, recent.Count);
            StringAssert.StartsWith("Đạt: ", recent[0]);
            StringAssert.StartsWith("Kem: ", recent[1]);
            b.Chat = null;
            b.Heard = null;
            ChatRules.Fix(b);
            Assert.IsNotNull(b.Chat);
            Assert.IsNotNull(b.Heard);
        }

        [Test]
        public void MindRules_ChatRequest_ValidatedAndAnswerCleaned()
        {
            var pet = new MindPet { Name = "Kem", Stage = 1, Traits = Enumerable.Repeat(0.5f, BrainRules.TraitCount).ToList() };
            var ok = new MindRequest { Kind = (int)MindKind.Chat, Pet = pet, Said = "Kem ơi" };
            Assert.IsTrue(MindRules.Valid(ok, out _), "câu chat hợp lệ");
            Assert.IsFalse(MindRules.Valid(new MindRequest { Kind = (int)MindKind.Chat, Pet = pet, Said = " " }, out _), "chat phải có câu chủ nói");
            Assert.IsFalse(MindRules.Valid(new MindRequest { Kind = (int)MindKind.Chat, Pet = pet, Said = new string('a', 200) }, out _));
            MindReply r = MindRules.Sanitize(new MindReply { Answer = "  Kem nghe nè <b>bạn</b>  " }, MindKind.Chat);
            Assert.IsNotNull(r);
            Assert.IsNotNull(r.Answer);
            Assert.LessOrEqual(r.Answer.Length, MindRules.MaxAnswerChars);
            Assert.IsFalse(r.Answer.Contains("<"));
        }

        [Test]
        public void ParseAnswer_KeepsShortLine_RejectsJunk()
        {
            Assert.IsNotNull(MindPrompts.ParseAnswer("Meo, Kem nhớ bạn lắm đó!", "Kem"));
            Assert.IsNull(MindPrompts.ParseAnswer("Kem: tôi là trợ lý ảo", "Kem"));
            Assert.IsNull(MindPrompts.ParseAnswer(string.Join(" ", Enumerable.Repeat("meo", 30)), "Kem"), "quá dài");
            Assert.IsNull(MindPrompts.ParseAnswer("", "Kem"));
            string prompt = MindPrompts.Chat(new MindRequest
            {
                Kind = (int)MindKind.Chat,
                Pet = new MindPet { Name = "Kem", Stage = 1, Owner = "Đạt" },
                Said = "Kem ăn chưa?",
                Talk = { "Đạt: chào Kem", "Kem: (kêu ♪)" },
            }).User;
            StringAssert.Contains("Kem ăn chưa?", prompt);
            StringAssert.Contains("Đạt", prompt, "tên chủ vào lời nhắc");
            StringAssert.Contains("chào Kem", prompt, "đoạn chat vừa rồi vào lời nhắc");
        }
    }

    public class OwnerChatServiceTests
    {
        private GardenFixture _f;
        private BrainService _brain;
        private FakeMind _mind;
        private readonly List<PetLine> _answers = new List<PetLine>();
        private readonly List<OwnerSaid> _heard = new List<OwnerSaid>();

        [SetUp]
        public void SetUp()
        {
            _f = new GardenFixture();
            _mind = new FakeMind();
            _brain = new BrainService(_f.Pets, _f.Time, _f.Bus, utc => utc);
            _answers.Clear();
            _heard.Clear();
            _f.Bus.Subscribe<PetAnswered>(e => _answers.Add(e.Line));
            _f.Bus.Subscribe<OwnerTalked>(e => _heard.Add(e.Said));
        }

        private string Name => _f.Pets.Current.Name;
        private BrainData B => _f.Pets.Brain;

        [Test]
        public void NoLlm_PetOnlyMakesSound_LogsBothSides()
        {
            PetLine? line = _brain.Chat("chào bé");
            Assert.IsTrue(line.HasValue);
            Assert.IsFalse(line.Value.Spoken, "chưa có LLM thì bé chỉ kêu, không có câu mẫu");
            Assert.AreEqual(VoiceMood.Hello, line.Value.Mood);
            Assert.AreEqual(2, B.Chat.Count);
            Assert.IsTrue(B.Chat[0].Owner);
            Assert.IsFalse(B.Chat[1].Owner);
            Assert.IsNull(B.Chat[1].Text);
            Assert.AreEqual(1, _heard.Count);
            Assert.IsNull(_brain.Chat(""), "câu rỗng bỏ qua");
        }

        [Test]
        public void Sleeping_PetDoesNotHear()
        {
            _f.Pets.SetSleeping(true);
            PetLine? line = _brain.Chat("lại đây");
            Assert.AreEqual(VoiceMood.Sleepy, line.Value.Mood);
            Assert.AreEqual(0, _heard.Count, "đang ngủ: không nghe");
            Assert.IsTrue(B.Heard == null || B.Heard.Count == 0);
        }

        [Test]
        public void Introduce_PetRemembersOwnerName_FedToNextPrompt()
        {
            _brain.Mind = _mind;
            _mind.Reply = r => new MindReply { Answer = "Chào bạn Đạt nha" };
            _brain.Chat("mình tên là Đạt");
            Assert.AreEqual("Đạt", B.OwnerName);
            Assert.IsTrue(B.Memories.Any(m => m.Text.Contains("Đạt")), "bé nhớ tên chủ");
            _brain.Chat("đi chơi không?");
            MindRequest last = _mind.Requests.Last();
            Assert.AreEqual((int)MindKind.Chat, last.Kind);
            Assert.AreEqual("Đạt", last.Pet.Owner);
            Assert.AreEqual("đi chơi không?", last.Said);
            Assert.IsTrue(last.Talk.Any(t => t.Contains("bạn tên là Đạt")), "G106: \"mình\" của chủ là chủ; đoạn chat trước vào lời nhắc");
            Assert.IsTrue(last.Talk.Any(t => t.Contains("Chào bạn Đạt")), "câu bé đã trả lời cũng vào");
        }

        [Test]
        public void Llm_AnswerArrivesLater_AsPetAnswered()
        {
            _brain.Mind = _mind;   // Reply null: giữ lại, trả lời sau
            PetLine? now = _brain.Chat("Kem giỏi quá");
            Assert.IsFalse(now.Value.Spoken, "phản ứng ngay chỉ là tiếng kêu");
            Assert.IsTrue(_brain.Answering);
            Assert.AreEqual(1, B.Chat.Count, "câu trả lời chưa tới");
            _mind.Held[0](new MindReply { Answer = "Hihi bé giỏi thiệt hả" }, null);
            Assert.IsFalse(_brain.Answering);
            Assert.AreEqual(1, _answers.Count);
            Assert.IsTrue(_answers[0].Spoken);
            Assert.AreEqual("Hihi bé giỏi thiệt hả", _answers[0].Text);
            Assert.AreEqual("Hihi bé giỏi thiệt hả", B.Chat.Last().Text);
        }

        [Test]
        public void Llm_Fails_PetJustSounds_NoAnswerEvent()
        {
            _brain.Mind = _mind;
            _mind.Reply = r => null;
            _brain.Chat("chào");
            Assert.AreEqual(0, _answers.Count);
            Assert.AreEqual(2, B.Chat.Count, "lỗi thì ghi tiếng kêu thay câu trả lời");
            Assert.IsNull(B.Chat[1].Text);
        }

        [Test]
        public void DailyBudget_StopsLlm_ButPetStillReacts()
        {
            _brain.Mind = _mind;
            _mind.Reply = r => new MindReply { Answer = "meo meo" };
            int budget = _brain.Config.ChatsPerDay;
            for (int i = 0; i < budget + 3; i++) _brain.Chat("chào " + i);
            Assert.AreEqual(budget, _mind.Requests.Count(r => r.Kind == (int)MindKind.Chat));
            Assert.AreEqual(0, _brain.ChatsLeft);
            Assert.IsTrue(_brain.Chat("chào nữa").HasValue, "hết lượt LLM bé vẫn kêu");
            _f.Time.UtcNow = _f.Time.UtcNow.AddDays(1);
            Assert.AreEqual(budget, _brain.ChatsLeft, "qua ngày có lượt mới");
        }

        [Test]
        public void Chat_PreemptsBackgroundThought()
        {
            _brain.Mind = _mind;   // giữ lại mọi lượt
            _brain.ThinkNowForDebug();   // gửi việc ngầm (nghĩ câu)
            int before = _mind.Requests.Count;
            Assert.Greater(before, 0, "bé đang nghĩ câu ngầm");
            Assert.AreNotEqual((int)MindKind.Chat, _mind.Requests[0].Kind);
            _brain.Chat("chào bé");
            Assert.AreEqual(1, _mind.Cancels, "việc ngầm nhường cho câu chat");
            Assert.AreEqual((int)MindKind.Chat, _mind.Requests.Last().Kind);
            Assert.IsTrue(_brain.Answering);
        }

        [Test]
        public void Praise_RaisesTrust_OnlyFirstTalksOfDayCount()
        {
            float t0 = B.Trust;
            for (int i = 0; i < 2; i++) _brain.Chat("giỏi lắm");
            float t1 = B.Trust;
            Assert.Greater(t1, t0, "được khen (bé đã hiểu) thì tin chủ hơn");
            for (int i = 0; i < 30; i++) _brain.Chat("giỏi lắm");
            Assert.Less(B.Trust - t1, 0.1f, "khen dồn không cày được");
        }
    }
}
