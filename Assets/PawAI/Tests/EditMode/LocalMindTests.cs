using System;
using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>LLM giả cho test: ghi lại lời nhắc, trả lời theo `Answer` (null = giữ lại, chưa trả lời).</summary>
    public sealed class FakeLlm : ILocalLlm
    {
        public LocalLlmState State { get; set; } = LocalLlmState.Ready;
        public string Error => null;
        public readonly List<LlmCall> Calls = new List<LlmCall>();
        public readonly List<Action<string>> Held = new List<Action<string>>();
        public Func<LlmCall, string> Answer;
        public int Cancels;
        public string Loaded;

        public void Load(string modelPath, string systemPrompt)
        {
            Loaded = modelPath;
            State = LocalLlmState.Ready;
        }

        public void Generate(LlmCall call, Action<string> done)
        {
            Calls.Add(call);
            if (Answer == null) Held.Add(done);
            else done(Answer(call));
        }

        public void Cancel() => Cancels++;

        public void Unload() => State = LocalLlmState.Missing;
    }

    /// <summary>Bộ não LLM nhỏ chạy trên máy (Phase 14.3): lời nhắc, ngữ pháp, lọc câu, chuỗi việc, hủy.</summary>
    public class LocalMindTests
    {
        private static MindPet Pet() => new MindPet
        {
            Name = "Kem", Personality = (int)Personality.Playful, AgeDays = 12f, BondLevel = 2,
            Traits = new List<float> { 0.9f, 0.6f, 0.7f, 0.5f, 0.4f, 0.8f, 0.2f },
            Summary = "Mình là Kem, mê chơi bóng.",
            Memories = new List<string> { "Bạn hay cho mình ăn buổi sáng" },
            Habits = new List<string> { "Bạn hay ghé vườn khoảng 20 giờ" },
            Likes = new List<string> { "Dâu tây" },
        };

        private static MindRequest Reflect() => new MindRequest
        {
            Kind = (int)MindKind.Reflect, Pet = Pet(), Day = "2026-11-26", DayTitle = "Thứ năm 26/11", Weather = "Mưa phùn",
            DayFacts = "Bạn cho Kem ăn 3 bữa. Hai bạn đi dạo ở Đồi Cỏ Gió.",
            Cues = new List<int> { 0, 0, 1, 2, 2, 3, 4, 5, 7, 8, 13 },
        };

        /// <summary>Trả lời giả theo loại việc (nhận ra qua ngữ pháp).</summary>
        private static string Smart(LlmCall c)
        {
            if (c.Grammar.Contains("Tự giới thiệu")) return "Tự giới thiệu: Mình là Kem, ham chơi và mê dâu tây.\nNhớ: Đi dạo ở Đồi Cỏ Gió\nNhớ: Bạn cho mình ăn no";
            if (c.Grammar.Contains("[ABCD]")) return "Chiến thuật: B\nCâu hô: Kem lên nào!";
            if (c.Grammar.Contains("\"1. \""))
            {
                int n = c.Grammar.Split(new[] { " line" }, StringSplitOptions.None).Length - 1;   // số câu cần viết
                var lines = new List<string>();
                for (int i = 1; i <= n; i++) lines.Add(i + ". Câu số " + i + " của Kem nè");
                return string.Join("\n", lines);
            }
            return "Hôm nay mưa phùn mát lạnh. Bạn cho Kem ăn ba bữa no căng. Hai đứa mình đi dạo ở Đồi Cỏ Gió vui ghê!";
        }

        [Test]
        public void Prompts_CarryPetCard_AndShapeGrammar()
        {
            LlmCall diary = MindPrompts.Diary(Reflect());
            StringAssert.Contains("Tên: Kem", diary.User);
            StringAssert.Contains("Hiếu động", diary.User);
            StringAssert.Contains("rất ham chơi", diary.User);
            StringAssert.Contains("Đồi Cỏ Gió", diary.User);
            StringAssert.Contains("trời mưa phùn", diary.User);
            Assert.AreEqual("root ::= [^\\n]+", diary.Grammar, "nhật ký: 1 đoạn liền");
            MindPet grown = Pet();
            grown.Stage = (int)EvolutionStage.Adult;
            LlmCall t = MindPrompts.Thoughts(grown, new List<int> { 0, 7, 13 }, "Mưa rào");
            StringAssert.Contains("1. lúc rảnh rỗi trong vườn", t.User);
            StringAssert.Contains("2. khi trời mưa", t.User);
            StringAssert.Contains("3. khi vừa thắng trận", t.User);
            Assert.AreEqual("root ::= \"1. \" line \"\\n\" \"2. \" line \"\\n\" \"3. \" line\nline ::= [^\\n]+", t.Grammar);
            MindPet baby = Pet();
            baby.Stage = (int)EvolutionStage.Baby;
            StringAssert.Contains("word ::= ", MindPrompts.Thoughts(baby, new List<int> { 0 }, null).Grammar, "G104: bé mới nở chỉ bập bẹ vài chữ");
            LlmCall plan = MindPrompts.Plan(new MindRequest { Pet = Pet(), Foe = new MindFoe { Name = "Thỏ Lửa", Level = 2 } }, new BattlePlan { Guard = 0.8f });
            StringAssert.Contains("Thỏ Lửa (mạnh hơn bé)", plan.User);
            StringAssert.Contains("Gợi ý: A", plan.User, "gợi ý theo chiến thuật luật tính");
            StringAssert.Contains("[ABCD]", plan.Grammar);
            StringAssert.Contains("không nhắc tới AI", MindPrompts.System);
        }

        [Test]
        public void Filters_DropForeignLeakyOrBadLines()
        {
            Assert.AreEqual("Bạn ơi chơi với mình", MindPrompts.Line("Kem: \"Bạn ơi chơi với mình\"", "Kem", 60));
            Assert.IsNull(MindPrompts.Line("I am so happy to see you", "Kem", 60), "tiếng Anh");
            Assert.IsNull(MindPrompts.Line("Tôi là trợ lý ảo của bạn", "Kem", 60), "lộ chuyện là máy");
            Assert.IsNull(MindPrompts.Line("我很开心 vui quá", "Kem", 60), "chữ Hán");
            Assert.IsNotNull(MindPrompts.Line("Bạn là ai thế, chơi trò chơi không?", "Kem", 60), "\"ai\", \"trò chơi\" là tiếng Việt thường");
            List<BrainThought> th = MindPrompts.ParseThoughts("1. Gió mát quá đi\n2. Hello there friend you\n9. Câu thừa nè\n3. Mưa rồi bạn ơi", new List<int> { 0, 1, 7 }, "Kem");
            Assert.AreEqual(2, th.Count);
            Assert.AreEqual((int)MindCue.Rain, th[1].Cue);
            Assert.AreEqual("Mưa rồi bạn ơi", th[1].Text);
            string diary = MindPrompts.CleanDiary("Kem: Một. Hai nè. Ba ạ. Bốn đó. Năm nhé. Sáu luôn. Bảy dư ra.", "Kem");
            StringAssert.EndsWith("Sáu luôn.", diary, "tối đa 6 câu");
            Assert.IsNull(MindPrompts.CleanDiary("ngắn", "Kem"));
        }

        [Test]
        public void Reflect_DiaryThenSelfThenThoughts()
        {
            var llm = new FakeLlm { Answer = Smart };
            var link = new LocalMindLink(llm);
            MindReply got = null;
            link.Think(Reflect(), (r, e) => got = r);
            Assert.IsNotNull(got);
            Assert.AreEqual(2 + 2, llm.Calls.Count, "nhật ký + tự giới thiệu + 2 lượt câu nói (11 câu, 8 câu mỗi lượt)");
            StringAssert.StartsWith("Hôm nay mưa phùn", got.Diary);
            Assert.AreEqual("Mình là Kem, ham chơi và mê dâu tây.", got.Summary);
            CollectionAssert.AreEqual(new[] { "Đi dạo ở Đồi Cỏ Gió", "Bạn cho mình ăn no" }, got.Memories);
            Assert.AreEqual(11, got.Thoughts.Count);
            Assert.AreEqual((int)MindCue.Win, got.Thoughts[10].Cue);
            Assert.IsFalse(link.Busy);
            MindReply clean = MindRules.Sanitize(got, MindKind.Reflect);
            Assert.IsNotNull(clean, "qua được bộ lọc chung");
            Assert.AreEqual(BrainRules.TraitCount, clean.Nudges.Count);
        }

        [Test]
        public void Thoughts_CappedBatchesPerCall()
        {
            var llm = new FakeLlm { Answer = c => "1. Bạn ơi chơi với Kem nhé!\n2. Kem vui ghê!" };
            var link = new LocalMindLink(llm);
            var req = new MindRequest { Kind = (int)MindKind.Thoughts, Pet = Pet() };
            for (int i = 0; i < 37; i++) req.Cues.Add(i % MindRules.CueCount);
            MindReply got = null;
            link.Think(req, (r, e) => got = r);
            Assert.AreEqual(link.MaxThoughtBatches, llm.Calls.Count, "37 câu nhưng mỗi lần nhờ chỉ viết 2 lượt cho đỡ nóng máy");
            Assert.IsNotNull(got);
        }

        [Test]
        public void Reflect_BadStepsStillUseful_AllBadIsNull()
        {
            var llm = new FakeLlm { Answer = c => c.Grammar.Contains("Tự giới thiệu") ? "Tự giới thiệu: Mình là Kem nè\nNhớ: x\nNhớ: y" : "the quick brown fox and you" };
            MindReply got = null;
            new LocalMindLink(llm).Think(Reflect(), (r, e) => got = r);
            Assert.IsNotNull(got);
            Assert.IsNull(got.Diary, "nhật ký tiếng Anh: bỏ, giữ trang luật viết");
            Assert.AreEqual("Mình là Kem nè", got.Summary);
            Assert.AreEqual(0, got.Thoughts.Count);
            llm.Answer = c => "the quick brown fox and you";
            string error = null;
            got = new MindReply();
            new LocalMindLink(llm).Think(Reflect(), (r, e) =>
            {
                got = r;
                error = e;
            });
            Assert.IsNull(got);
            Assert.AreEqual("empty", error);
        }

        [Test]
        public void Plan_LetterToPreset_BlendedWithLearned()
        {
            var llm = new FakeLlm { Answer = Smart };
            var hint = new BattlePlan { Aggression = 0.3f, Guard = 0.7f, Special = 0.2f, Shout = "Không sợ đâu!" };
            MindReply got = null;
            new LocalMindLink(llm).Think(new MindRequest { Kind = (int)MindKind.Plan, Pet = Pet(), Foe = new MindFoe { Name = "Sóc" }, Hint = hint }, (r, e) => got = r);
            BattlePlan p = got.Plan;
            Assert.AreEqual(0.4f * 0.3f + 0.6f * 0.85f, p.Aggression, 1e-4f, "B = đánh dồn, vẫn giữ 40% thói quen đã học");
            Assert.AreEqual("Lao vào đánh dồn!", p.Tactic);
            Assert.AreEqual("Kem lên nào!", p.Shout);
            Assert.IsTrue(p.FromMind);
            Assert.IsNull(MindPrompts.ParsePlan("Chiến thuật: Z", hint, "Kem"));
            Assert.AreEqual(hint.Shout, MindPrompts.ParsePlan("Chiến thuật: A\nCâu hô: hello you and the world", hint, "Kem").Shout, "câu hô hỏng: giữ câu cũ");
        }

        [Test]
        public void LoadsOnDemand_OffOrFailed_CancelStopsChain()
        {
            var llm = new FakeLlm { State = LocalLlmState.Missing, Answer = Smart };
            int wakes = 0;
            var link = new LocalMindLink(llm) { Wake = () => wakes++ };
            MindReply got = null;
            link.Think(Reflect(), (r, e) => got = r);
            Assert.AreEqual(1, wakes, "model chưa nạp: nhờ nạp");
            Assert.IsTrue(link.Waiting);
            link.Tick(5);
            Assert.IsNull(got, "đang nạp: chờ");
            llm.State = LocalLlmState.Ready;
            link.Tick(1);
            Assert.IsNotNull(got, "nạp xong: làm luôn");
            llm.State = LocalLlmState.Loading;
            string error = null;
            link.Think(Reflect(), (r, e) => error = e);
            link.Tick(link.LoadWaitSeconds + 1);
            Assert.AreEqual("error", error, "nạp quá lâu: thôi");
            llm.State = LocalLlmState.Failed;
            Assert.IsFalse(link.Available, "model lỗi: bé dùng bộ não cục bộ");
            link.CanLoad = () => false;
            llm.State = LocalLlmState.Ready;
            Assert.IsFalse(link.Available, "chưa tải model");
            link.CanLoad = null;
            llm.Answer = null;
            link.Enabled = false;
            Assert.IsFalse(link.Available, "bạn tắt ở hòm thư");
            link.Enabled = true;
            bool called = false;
            link.Think(Reflect(), (r, e) => called = true);   // Answer = null: LLM giữ lại, chưa viết xong
            Assert.IsTrue(link.Busy);
            link.Cancel();
            Assert.AreEqual(1, llm.Cancels);
            int calls = llm.Calls.Count;
            llm.Held[llm.Held.Count - 1]("Hôm nay vui lắm bạn ơi, Kem được ăn no.");
            Assert.IsFalse(called, "đã hủy: không gọi lại, không viết bước sau");
            Assert.AreEqual(calls, llm.Calls.Count);
        }

        [Test]
        public void WithBrainService_LongTimeout_CancelOnTimeout()
        {
            var f = new GardenFixture();
            var diary = new DiaryService(f.Pets, f.Time, f.Bus, utc => utc);
            var brain = new BrainService(f.Pets, f.Time, f.Bus, utc => utc) { Diary = diary };
            var llm = new FakeLlm();   // chưa trả lời
            brain.Mind = new LocalMindLink(llm);
            brain.Update();   // nghĩ câu nói
            Assert.IsTrue(brain.Thinking);
            f.Time.Advance(TimeSpan.FromSeconds(60));
            brain.Update();
            Assert.IsTrue(brain.Thinking, "LLM trên máy được chờ lâu hơn 30 giây");
            f.Time.Advance(TimeSpan.FromSeconds(250));
            brain.Update();
            Assert.IsFalse(brain.Thinking);
            Assert.AreEqual(1, llm.Cancels, "quá giờ: bảo LLM dừng viết cho đỡ tốn pin");
            llm.Answer = Smart;
            f.Time.Advance(TimeSpan.FromMinutes(11));
            f.Pets.SetNeedForDebug(NeedType.Satiety, 10f);
            f.Care.Feed();
            f.Time.Advance(TimeSpan.FromDays(1));
            Assert.IsNotNull(diary.Latest);
            brain.Update();
            StringAssert.StartsWith("Hôm nay mưa phùn", diary.Latest.Text, "trang nhật ký do LLM trên máy viết lại");
            Assert.IsNotEmpty(f.Pets.Brain.SelfSummary);
        }

        [Test]
        public void Catalog_DefaultVerified_GgufCheck_Size()
        {
            Assert.IsTrue(LocalModels.Default.Verified);
            StringAssert.StartsWith("https://", LocalModels.Default.Url);
            StringAssert.EndsWith(".gguf", LocalModels.Default.File);
            Assert.AreSame(LocalModels.Default, LocalModels.Find("không có"));
            Assert.AreEqual("qwen3.5-0.8b", LocalModels.ForRam(6000).Id, "máy khỏe: model mặc định");
            Assert.AreEqual("qwen3.5-0.8b", LocalModels.ForRam(3500).Id);
            Assert.AreEqual("qwen2.5-0.5b", LocalModels.ForRam(3200).Id, "máy 3 đến 3,5 GB: model nhẹ hơn");
            Assert.AreEqual("qwen2.5-0.5b", LocalModels.ForRam(2000).Id, "thiếu RAM cả model nhẹ: trả model nhẹ nhất");
            Assert.Less(2000, LocalModels.ForRam(2000).MinRamMb, "nên MindHost thấy thiếu RAM, không tải, bé chỉ kêu");
            Assert.AreSame(LocalModels.Default, LocalModels.ForRam(0), "không đọc được RAM: dùng mặc định");
            Assert.IsTrue(LocalModels.LooksLikeGguf(new byte[] { (byte)'G', (byte)'G', (byte)'U', (byte)'F', 3 }));
            Assert.IsFalse(LocalModels.LooksLikeGguf(System.Text.Encoding.ASCII.GetBytes("<!DOCTYPE html>")));
            Assert.AreEqual("550 MB", LocalModels.Size(550L * 1024 * 1024));
            Assert.AreEqual("1,5 GB", LocalModels.Size(1536L * 1024 * 1024));
            Assert.IsNull(LocalLlmRegistry.Create(), "chưa cài plugin: không có bộ chạy");
        }
    }
}
