using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Brain thêm 2: bé tự kể chuyện cũ hợp lúc này + sáng ra kể giấc mơ đêm qua (lời do LLM viết).</summary>
    public class ReminisceRulesTests
    {
        private static BrainData WithMemories(params (string day, string text, int w)[] ms)
        {
            BrainData b = BrainRules.NewBrain(new HiddenGenes { Seed = 9 });
            foreach (var m in ms) b.Memories.Add(new BrainMemory { Day = m.day, Text = m.text, Weight = m.w });
            return b;
        }

        [Test]
        public void Pick_OnlyOldMemories_RainBringsBackRainStory()
        {
            BrainData b = WithMemories(("2026-12-15", "Hôm nay được tắm", 5), ("2026-12-14", "Trời mưa mình trú dưới gốc táo", 1),
                ("2026-12-13", "Bạn cho mình ăn cá ngon", 2));
            string[] rain = ReminisceRules.HintsOf(true, false, 15);
            int rainy = 0;
            for (int i = 0; i < 100; i++)
            {
                BrainMemory m = ReminisceRules.Pick(b, "2026-12-15", rain, i / 100.0);
                Assert.AreNotEqual("Hôm nay được tắm", m.Text, "chuyện hôm nay chưa thành chuyện cũ");
                if (m.Text.Contains("mưa")) rainy++;
            }
            Assert.Greater(rainy, 50, "đang mưa thì hay nhớ chuyện mưa");
            Assert.IsNull(ReminisceRules.Pick(WithMemories(("2026-12-15", "Hôm nay", 3)), "2026-12-15", rain, 0.5));
        }

        [Test]
        public void ToldStory_NotRetoldForAFewDays()
        {
            BrainData b = WithMemories(("2026-12-10", "Lần đầu thấy bướm", 3));
            ReminisceRules.MarkTold(b, "Lần đầu thấy bướm", "2026-12-12");
            Assert.IsNull(ReminisceRules.Pick(b, "2026-12-14", null, 0.3));
            Assert.IsNotNull(ReminisceRules.Pick(b, "2026-12-16", null, 0.3), "vài hôm sau kể lại được");
        }

        [Test]
        public void Facts_SayWhenAndWhy_DreamOnlyInTheMorning()
        {
            var m = new BrainMemory { Day = "2026-12-14", Text = "Trời mưa mình trú dưới gốc táo" };
            string f = ReminisceRules.Facts(m, "2026-12-15", ReminisceRules.HintsOf(true, false, 15));
            StringAssert.Contains("hôm qua", f);
            StringAssert.Contains("lúc này làm bé nhớ tới", f);
            StringAssert.Contains("gốc táo", f);
            var b = new BrainData { DreamPending = 1, DreamUtc = new DateTime(2026, 12, 15, 1, 0, 0, DateTimeKind.Utc) };
            Assert.IsTrue(ReminisceRules.DreamToTell(b, b.DreamUtc.AddHours(6), 7));
            Assert.IsFalse(ReminisceRules.DreamToTell(b, b.DreamUtc.AddHours(6), 15), "chiều rồi thì thôi kể mơ");
            Assert.IsFalse(ReminisceRules.DreamToTell(b, b.DreamUtc.AddHours(30), 7), "mơ từ hôm kia");
            StringAssert.Contains("dòng nước mát lành", ReminisceRules.DreamFacts(1));
            StringAssert.DoesNotContain("Nước", ReminisceRules.DreamFacts(1), "không nêu tên hệ");
        }
    }

    public class ReminisceServiceTests
    {
        private GardenFixture _f;
        private BrainService _brain;
        private DiaryService _diary;
        private FakeMind _mind;
        private readonly List<PetLine> _said = new List<PetLine>();

        [SetUp]
        public void SetUp()
        {
            _f = new GardenFixture();
            _diary = new DiaryService(_f.Pets, _f.Time, _f.Bus, utc => utc);
            _brain = new BrainService(_f.Pets, _f.Time, _f.Bus, utc => utc) { Diary = _diary, WeatherOf = d => "Mưa rào", BondLevel = () => 2, Roll = () => 0.01 };
            _mind = new FakeMind();
            _said.Clear();
            _f.Bus.Subscribe<PetAnswered>(e => _said.Add(e.Line));
        }

        private BrainData B => _f.Pets.Brain;

        private static List<BrainThought> Plenty() =>
            Enumerable.Range(0, 8).Select(i => new BrainThought { Cue = (int)MindCue.Idle, Text = "Câu nghĩ " + i }).ToList();

        [Test]
        public void MorningAfterDream_PetTellsTheDream_Once()
        {
            _brain.Mind = _mind;
            _mind.Reply = r => r.Kind == (int)MindKind.Reflect
                ? new MindReply { Diary = "Hôm nay vui", Dream = 1, Thoughts = Plenty(), Model = "fake" }
                : new MindReply { Answer = "Đêm qua mình mơ thấy suối mát lạnh, vui ghê", Model = "fake" };
            _f.Pets.SetNeedForDebug(NeedType.Satiety, 10f);
            _f.Care.Feed();
            _f.Time.Advance(TimeSpan.FromDays(1));   // 8 giờ sáng hôm sau
            _brain.BeginVisit();
            _brain.Update();
            Assert.AreEqual((int)MindKind.Reflect, _mind.Requests.Last().Kind);
            Assert.AreEqual(1, B.DreamPending, "bé mơ thấy dòng nước");
            _f.Time.Advance(TimeSpan.FromMinutes(5));
            _brain.Update();
            MindRequest say = _mind.Requests.Last();
            Assert.AreEqual((int)MindKind.Say, say.Kind);
            StringAssert.Contains("đêm qua bé mơ thấy dòng nước mát lành", say.DayFacts);
            Assert.AreEqual("Đêm qua mình mơ thấy suối mát lạnh, vui ghê", _said.Last().Text);
            Assert.AreEqual(-1, B.DreamPending);
            int n = _mind.Requests.Count;
            _f.Time.Advance(TimeSpan.FromMinutes(2));
            _brain.Update();
            Assert.IsFalse(_mind.Requests.Skip(n).Any(r => r.DayFacts != null && r.DayFacts.Contains("mơ thấy")), "kể 1 lần thôi");
        }

        [Test]
        public void RainyAfternoon_PetRecallsRainyMemory_LimitedPerDay()
        {
            _brain.Mind = _mind;
            _brain.RainingNow = () => true;
            _mind.Reply = r => r.Kind == (int)MindKind.Thoughts ? new MindReply { Thoughts = Plenty() } : new MindReply { Answer = "Bạn nhớ hôm mưa mình trú gốc táo không?" };
            B.Memories.Add(new BrainMemory { Day = "2026-11-24", Text = "Trời mưa mình trú dưới gốc táo", Weight = 1 });
            B.Memories.Add(new BrainMemory { Day = "2026-11-25", Text = "Bạn cho mình ăn cá ngon", Weight = 3 });
            _f.Time.UtcNow = GardenFixture.T0.Date.AddHours(15);
            _brain.BeginVisit();
            _brain.Update();   // nghĩ sẵn câu trước
            _f.Time.Advance(TimeSpan.FromMinutes(4));
            _brain.Update();
            MindRequest say = _mind.Requests.Last();
            Assert.AreEqual((int)MindKind.Say, say.Kind);
            StringAssert.Contains("gốc táo", say.DayFacts);
            StringAssert.Contains("hôm kia", say.DayFacts);
            Assert.AreEqual("Bạn nhớ hôm mưa mình trú gốc táo không?", _said.Last().Text);
            int told = 1;
            for (int i = 0; i < 40; i++)
            {
                _f.Time.Advance(TimeSpan.FromMinutes(15));
                int before = _mind.Requests.Count;
                _brain.Update();
                if (_mind.Requests.Skip(before).Any(r => r.Kind == (int)MindKind.Say)) told++;
            }
            Assert.LessOrEqual(told, ReminisceRules.PerDay, "mỗi ngày kể vài chuyện thôi");
            Assert.AreEqual(2, told, "chỉ còn 1 chuyện cũ chưa kể");
        }

        [Test]
        public void NoLlm_NoStory_SleepingPet_NoStory()
        {
            B.Memories.Add(new BrainMemory { Day = "2026-11-24", Text = "Trời mưa", Weight = 1 });
            _f.Time.UtcNow = GardenFixture.T0.Date.AddHours(15);
            _brain.BeginVisit();
            _f.Time.Advance(TimeSpan.FromMinutes(5));
            _brain.Update();
            Assert.AreEqual(0, _said.Count, "không có LLM: không có câu mẫu");
            _brain.Mind = _mind;
            _mind.Reply = r => new MindReply { Thoughts = Plenty(), Answer = "x" };
            _f.Pets.SetSleeping(true);
            _f.Time.Advance(TimeSpan.FromMinutes(5));
            _brain.Update();
            _f.Time.Advance(TimeSpan.FromMinutes(5));
            _brain.Update();
            Assert.IsFalse(_mind.Requests.Any(r => r.Kind == (int)MindKind.Say), "bé đang ngủ thì không kể");
        }
    }
}
