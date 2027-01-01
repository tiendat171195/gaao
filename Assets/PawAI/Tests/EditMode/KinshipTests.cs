using System;
using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>G106: bé xưng con / em, gọi ba / mẹ / anh / chị thay cho "mình" và "bạn".</summary>
    public class KinshipTests
    {
        [TestCase("mẹ", "Mình nhớ bạn lắm, bạn ơi!", "Con nhớ mẹ lắm, mẹ ơi!")]
        [TestCase("anh", "Bạn tắm cho mình nha", "Anh tắm cho em nha")]
        [TestCase(null, "Mình muốn ngồi cạnh bạn", "Con muốn ngồi cạnh ba mẹ")]
        [TestCase("ba", "Hôm nay mình kết bạn với bạn thỏ", "Hôm nay con kết bạn với bạn thỏ")]
        [TestCase("ba", "Bé rình đom đóm một mình, rồi giật mình", "Bé rình đom đóm một mình, rồi giật mình")]
        [TestCase("ba", "Mình chơi với bạn Bông, bạn đừng lo", "Con chơi với bạn Bông, ba đừng lo")]
        [TestCase("chị", "Tôi thương bạn", "Em thương chị")]
        public void Dress_SpeaksLikeFamily_AndIsStable(string call, string text, string want)
        {
            string s = Kinship.Dress(text, call);
            Assert.AreEqual(want, s);
            Assert.AreEqual(want, Kinship.Dress(s, call), "đổi 2 lần vẫn y như vậy");
        }

        [Test]
        public void Dress_OwnerName_AnhKeepsIt_MeDropsIt()
        {
            Assert.AreEqual("Chào anh Đạt nha", Kinship.Dress("Chào bạn Đạt nha", "anh", "Đạt"));
            Assert.AreEqual("Chào mẹ nha", Kinship.Dress("Chào bạn Đạt nha", "mẹ", "Đạt"));
        }

        [Test]
        public void EveryChoice_HasSelfWord()
        {
            foreach (string c in Kinship.Choices)
            {
                Assert.AreEqual(c, Kinship.Clean(c));
                Assert.AreEqual(c == "anh" || c == "chị" ? "em" : "con", Kinship.SelfOf(c));
            }
            Assert.IsNull(Kinship.Clean("sếp"));
            Assert.AreEqual("ba mẹ", Kinship.CallOf("sếp"));
            Assert.AreEqual("Hôm qua bạn tắm cho bé, bạn vui", Kinship.Undress("Hôm qua mẹ tắm cho bé, mẹ vui", "mẹ"));
        }

        [TestCase("Gọi mẹ đi Kem", "mẹ", false)]
        [TestCase("gọi mình là ba nhé", "ba", false)]
        [TestCase("kêu anh nha", "anh", false)]
        [TestCase("Mẹ về rồi nè", "mẹ", true)]
        [TestCase("lại đây với ba", "ba", true)]
        [TestCase("ba con cá", null, false)]
        [TestCase("để mình gọi anh shipper", null, false)]
        [TestCase("mình tên là Đạt", null, false)]
        public void Heard_LearnsFromChat(string text, string want, bool hint)
        {
            OwnerSaid s = ChatRules.Read(text, "Kem");
            Assert.AreEqual(want, s.OwnerCall);
            if (want != null) Assert.AreEqual(hint, s.CallHint);
            if (want != null && !hint) Assert.IsNull(s.OwnerName, "\"ba\" là cách gọi, không phải tên");
        }

        [Test]
        public void Chat_TellingCall_ChangesHowPetSpeaks_HintNeverOverrides()
        {
            var f = new GardenFixture();
            var llm = new Echo();
            var brain = new BrainService(f.Pets, f.Time, f.Bus, utc => utc) { Mind = new LocalMindLink(llm), Stage = () => 3 };
            var heard = new List<string>();
            f.Bus.Subscribe<PetAnswered>(e => heard.Add(e.Line.Text));
            llm.Answer = "Mình thương bạn lắm";
            brain.Chat("Kem ơi");
            Assert.AreEqual("Con thương ba mẹ lắm", heard[0], "chưa chọn: không đoán người chơi là nam hay nữ");
            brain.Chat("gọi anh đi");
            Assert.AreEqual("Em thương anh lắm", heard[1]);
            brain.Chat("mẹ về rồi nè");
            Assert.AreEqual("anh", brain.OwnerCall, "đã chọn rồi thì lời tự xưng không đổi được");
            brain.SetOwnerCall("mẹ");
            brain.Chat("mình mệt quá");
            Assert.AreEqual("Con thương mẹ lắm", heard[3]);
            string last = llm.Calls[llm.Calls.Count - 1];
            StringAssert.Contains("xưng \"con\", gọi \"mẹ\"", last);
            StringAssert.Contains("mẹ mệt quá", last, "\"mình\" của người chơi là mẹ, không phải con");
            StringAssert.DoesNotContain("gọi \"bạn\"", last);
        }

        [Test]
        public void EveryPrompt_TellsPetHowToSpeak()
        {
            var pet = new MindPet { Name = "Kem", Stage = 3, Call = "mẹ" };
            var r = new MindRequest { Pet = pet, DayFacts = "Bạn vừa tắm cho bé", Said = "Kem ơi", Options = new List<string> { "ra hồ", "ngủ" }, Cues = new List<int> { 0 } };
            foreach (MindKind k in new[] { MindKind.Chat, MindKind.Wish, MindKind.Say, MindKind.Think, MindKind.Decide, MindKind.Intent, MindKind.Ponder, MindKind.Thoughts, MindKind.Reflect })
            {
                var llm = new Echo();
                r.Kind = (int)k;
                new LocalMindLink(llm).Think(r, (a, e) => { });
                StringAssert.Contains("\"con\"", llm.Calls[0], k.ToString());
                StringAssert.Contains("\"mẹ\"", llm.Calls[0], k.ToString());
            }
        }

        [Test]
        public void AskedOnce_AndSavedWithPet()
        {
            var f = new GardenFixture();
            var brain = new BrainService(f.Pets, f.Time, f.Bus, utc => utc);
            Assert.IsTrue(brain.ShouldAskCall);
            brain.CallAsked();
            Assert.IsFalse(brain.ShouldAskCall, "đóng thẻ thì không hỏi lại");
            brain.SetOwnerCall("chị");
            var again = new GardenFixture(1, f.Save, f.Time);
            Assert.AreEqual("chị", again.Pets.Brain.OwnerCall);
        }

        private sealed class Echo : ILocalLlm
        {
            public string Answer = "Mình vui quá";
            public readonly List<string> Calls = new List<string>();
            public LocalLlmState State => LocalLlmState.Ready;
            public void Generate(LlmCall call, Action<string> done)
            {
                Calls.Add(call.User);
                done(Answer);
            }
            public string Error => null;
            public void Load(string modelPath, string systemPrompt) { }
            public void Unload() { }
            public void Cancel() { }
        }
    }
}
