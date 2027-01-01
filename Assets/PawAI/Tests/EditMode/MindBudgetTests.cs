using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using PawAI.Core;
using PawAI.Garden;
using NUnit.Framework;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Mốc 7: bé già, nhớ đầy, chat dài nhất vẫn phải vừa bộ nhớ ngữ cảnh của LLM nhỏ trên máy (lời nhắc + câu trả lời).</summary>
    public class MindBudgetTests
    {
        private static string Fill(string seed, int chars)
        {
            var s = seed;
            while (s.Length < chars) s += " " + seed;
            return s.Substring(0, chars);
        }

        private static MindPet Full()
        {
            const string vn = "bé nhớ hôm trời mưa bạn ôm bé vào lòng rồi cho ăn dâu tây";
            return new MindPet
            {
                Name = Fill("Kem", MindRules.MaxNameChars), Personality = 2, Stage = 3, Element = 1, AgeDays = 40, BondLevel = 4,
                Traits = Enumerable.Repeat(0.8f, BrainRules.TraitCount).ToList(),
                Summary = Fill(vn, BrainRules.MaxSummaryChars),
                Memories = Enumerable.Range(0, BrainRules.MaxMemories).Select(i => Fill(vn, BrainRules.MaxMemoryChars)).ToList(),
                Habits = Enumerable.Range(0, MindRules.MaxHabits).Select(i => Fill(vn, 80)).ToList(),
                Likes = Enumerable.Range(0, MindRules.MaxLikes).Select(i => Fill("dâu tây", 24)).ToList(),
                Owner = Fill("Đạt", MindRules.MaxNameChars),
            };
        }

        public static IEnumerable<TestCaseData> Calls()
        {
            const string vn = "hôm nay bạn cho bé ăn cá, tắm ở ao, chơi bóng, trời mưa";
            MindPet p = Full();
            var r = new MindRequest
            {
                Pet = p, Day = "2026-12-15", DayTitle = "Thứ ba 15/12", Weather = "Mưa rào",
                DayFacts = Fill(vn, MindRules.MaxFactsChars),
                Said = Fill("Kem ơi lại đây chơi với mình", MindRules.MaxTalkChars),
                Talk = Enumerable.Range(0, MindRules.MaxTalkLines).Select(i => Fill("Bạn: Kem ơi lại đây chơi", MindRules.MaxTalkChars)).ToList(),
                Style = Fill(vn, MindRules.MaxStyleChars),
                Fights = Enumerable.Range(0, MindRules.MaxFightLines).Select(i => Fill(vn, MindRules.MaxFightChars)).ToList(),
                Options = Enumerable.Range(0, MindRules.MaxOptions).Select(i => Fill("đi dạo ở đồi cỏ", MindRules.MaxOptionChars)).ToList(),
                Foe = new MindFoe { Name = "Chuột Đá", Element = 2, Kind = "quái nhỏ", Level = 5 },
                Cues = Enumerable.Range(0, 19).ToList(),
            };
            var wish = new MindRequest { Pet = p, Weather = "Mưa", Said = Fill("được vuốt ve", MindRules.MaxOptionChars), DayFacts = Fill(vn, 200) };
            yield return new TestCaseData("Diary", MindPrompts.Diary(r));
            yield return new TestCaseData("Self", MindPrompts.Self(r, Fill(vn, MindRules.MaxDiaryChars)));
            yield return new TestCaseData("Thoughts", MindPrompts.Thoughts(p, r.Cues, r.Weather));
            yield return new TestCaseData("Plan", MindPrompts.Plan(r, new BattlePlan()));
            yield return new TestCaseData("Intent", MindPrompts.Intent(r));
            yield return new TestCaseData("Ponder", MindPrompts.Ponder(r));
            yield return new TestCaseData("Chat", MindPrompts.Chat(r));
            yield return new TestCaseData("Wish", MindPrompts.Wish(wish));
            var say = new MindRequest { Pet = p, Weather = "Mưa rào", DayFacts = Fill(vn, MindPrompts.SayFactsChars) };
            yield return new TestCaseData("Say", MindPrompts.Say(say));   // Brain thêm 1–2: lời đón / kể chuyện cũ / kể giấc mơ
            for (int stage = 0; stage < 5; stage += 2)   // G104: điều bé nghĩ / phân vân, mọi cỡ tuổi
            {
                MindPet at = Full();
                at.Stage = stage;
                var think = new MindRequest { Pet = at, Weather = "Mưa rào", DayFacts = Fill(vn, MindPrompts.ThinkFactsChars) };
                yield return new TestCaseData("Think", MindPrompts.Think(think)).SetName("WorstCasePrompt_FitsContext(Think, stage " + stage + ")");
                think.Options = Enumerable.Range(0, MindRules.MaxDecideOptions).Select(i => Fill("ra bờ hồ (vì bé nhớ những lần được tắm mát)", MindRules.MaxDecideChars - 1)).ToList();
                yield return new TestCaseData("Decide", MindPrompts.Decide(think)).SetName("WorstCasePrompt_FitsContext(Decide, stage " + stage + ")");
            }
        }

        [TestCaseSource(nameof(Calls))]
        public void WorstCasePrompt_FitsContext(string kind, LlmCall call)
        {
            int tokens = MindBudget.Estimate(call);
            TestContext.Progress.WriteLine($"{kind}: {call.User.Length} chars, ~{tokens} tokens incl. reply {call.MaxTokens}");
            Assert.LessOrEqual(tokens, MindBudget.ContextTokens * 0.85f, kind + " phải vừa ngữ cảnh, chừa 15% vì token chỉ là ước lượng");
            if (kind == "Chat" || kind == "Wish" || kind == "Say" || kind == "Think" || kind == "Decide") Assert.LessOrEqual(tokens, 1200, kind + ": chủ đang chờ, lời nhắc phải ngắn để bé trả lời nhanh");
        }
    }

    /// <summary>Mốc 7: chơi lâu (1 tháng, ngày nào cũng chat hết lượt, mong muốn được chiều / để hụt) não vẫn gọn, LLM không vượt lượt.</summary>
    public class LongPlayBrainTests
    {
        [Test]
        public void MonthOfChattyOwner_BrainStaysSmall_LlmWithinDailyBudget()
        {
            var f = new GardenFixture();
            var mind = new FakeMind { Reply = r => new MindReply { Answer = "Mình thương bạn lắm luôn á" } };
            var brain = new BrainService(f.Pets, f.Time, f.Bus, utc => utc) { Mind = mind };
            string[] said = { "chào Kem", "Kem ngoan quá", "lại đây nào", "đi ngủ thôi", "mình tên là Đạt", "Kem có đói không" };
            for (int day = 0; day < 30; day++)
            {
                int before = mind.Requests.Count;
                for (int i = 0; i < 60; i++)
                {
                    brain.Chat(said[(day + i) % said.Length] + " " + new string('a', 60));
                    f.Time.Advance(TimeSpan.FromMinutes(5));
                }
                WishMind.Learn(f.Pets.Brain, (WishKind)(day % WishMind.Kinds), day % 3 != 0);
                Assert.LessOrEqual(mind.Requests.Count - before, brain.Config.ChatsPerDay, "không vượt lượt chat mỗi ngày (pin)");
                f.Time.Advance(TimeSpan.FromHours(19));
            }
            f.Pets.Save();
            int bytes = Encoding.UTF8.GetByteCount(new NewtonsoftSerializer().Serialize(f.Pets.Brain));
            TestContext.Progress.WriteLine($"brain after 30 chatty days: {bytes} bytes");
            Assert.Less(bytes, BrainRules.MaxBytes / 2, "não sau 1 tháng vẫn gọn, còn rộng chỗ");
        }
    }
}
