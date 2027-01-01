using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>G104: luật của mây suy nghĩ.</summary>
    public class ThoughtRulesTests
    {
        private static readonly DateTime Evening = new DateTime(2027, 1, 2, 19, 0, 0, DateTimeKind.Utc);

        private static BrainData Raised(DemoLife life)
        {
            BrainData b = BrainRules.NewBrain(new HiddenGenes { Seed = 5, Personality = Personality.Calm });
            BrainRules.Fix(b);
            ThoughtDemo.Raise(b, life, Evening, u => u);
            return b;
        }

        private static ThoughtContext Ctx(BrainData b, int hour = 19) => new ThoughtContext
        {
            Recall = b.Recall, Traits = b.Traits, Utc = Evening,
            Now = new DriveContext { Hour = hour, Energy = 80f, Satiety = 80f, SinceMealMin = -1, SinceBathMin = -1, SincePlayMin = -1 },
        };

        private static PetDrive Top(BrainData b)
        {
            ThoughtContext c = Ctx(b);
            return RecallRules.Score(b.Recall, c.Now, b.Traits.ToArray(), c.Utc).Where(s => s.Drive != PetDrive.None).OrderByDescending(s => s.Score).First().Drive;
        }

        [Test]
        public void SameMoment_TwoUpbringings_WantDifferentThings_ForDifferentReasons()
        {
            BrainData water = Raised(DemoLife.WaterBuddy), night = Raised(DemoLife.NightLoner);
            PetDrive a = Top(water), b = Top(night);
            Assert.AreNotEqual(a, b, "cùng 7 giờ tối: 2 bé muốn 2 việc khác nhau");
            List<ThoughtReason> why = ThoughtRules.Explain(PetDrive.WatchPlayer, Ctx(water)), other = ThoughtRules.Explain(PetDrive.WatchPlayer, Ctx(night));
            Assert.AreNotEqual(why[0].Text, other[0].Text, "cùng 1 việc, lý do cũng khác");
            TestContext.Progress.WriteLine(a + ": " + ThoughtRules.Facts(a, ThoughtRules.Explain(a, Ctx(water)), null));
            TestContext.Progress.WriteLine(b + ": " + ThoughtRules.Facts(b, ThoughtRules.Explain(b, Ctx(night)), null));
        }

        [Test]
        public void Bath_LovedOrFeared_DifferentPicture()
        {
            Association good = RecallRules.Bond(Raised(DemoLife.WaterBuddy).Recall, "act:bath"), bad = RecallRules.Bond(Raised(DemoLife.NightLoner).Recall, "act:bath");
            PetThought a = ThoughtRules.Feel(Stimulus.Bathed, 0.9f, good, 2), b = ThoughtRules.Feel(Stimulus.Bathed, -0.8f, bad, 2);
            CollectionAssert.AreEqual(new[] { ThoughtPic.Bath, ThoughtPic.Love }, a.Pics);
            CollectionAssert.AreEqual(new[] { ThoughtPic.Bath, ThoughtPic.Hurt }, b.Pics);
            StringAssert.Contains("cũng thích", a.Facts);
            StringAssert.Contains("không chịu nổi", b.Facts);
            Assert.IsNull(ThoughtRules.Feel(Stimulus.Bathed, 0.1f, good, 2), "thấy bình thường thì không phô");
        }

        [Test]
        public void Chain_GrowsWithStage_WantIsLast_NoRepeat()
        {
            BrainData b = Raised(DemoLife.WaterBuddy);
            int last = 0;
            for (int stage = 0; stage < 5; stage++)
            {
                List<ThoughtPic> pics = ThoughtRules.Chain(PetDrive.VisitPond, ThoughtRules.Explain(PetDrive.VisitPond, Ctx(b)), stage);
                Assert.AreEqual(ThoughtPic.Pond, pics[pics.Count - 1]);
                Assert.LessOrEqual(pics.Count, ThoughtRules.PicCount(stage));
                Assert.GreaterOrEqual(pics.Count, last, "càng lớn nghĩ càng đủ ý");
                CollectionAssert.AllItemsAreUnique(pics);
                last = pics.Count;
            }
            Assert.AreEqual(3, last);
        }

        [Test]
        public void EveryDrive_HasReason_PictureAndLabelAgree()
        {
            foreach (DemoLife life in new[] { DemoLife.WaterBuddy, DemoLife.NightLoner })
                foreach (PetDrive d in Enum.GetValues(typeof(PetDrive)))
                {
                    List<ThoughtReason> why = ThoughtRules.Explain(d, Ctx(Raised(life)));
                    Assert.IsNotEmpty(why, d.ToString());
                    if (ThoughtRules.LabelOf(d) != null) Assert.AreNotEqual(ThoughtPic.None, ThoughtRules.PicOf(d), d + ": có lời thì phải có hình");
                    string facts = ThoughtRules.Facts(d, why, "gốc cây to");
                    if (facts != null) Assert.LessOrEqual(facts.Length, MindPrompts.ThinkFactsChars);
                }
        }

        [Test]
        public void Explain_NeverNamesTheElementTheBrainLeansTo()
        {
            BrainData b = Raised(DemoLife.WaterBuddy);
            for (int e = 0; e < 5; e++)
            {
                b.Recall.Desire = Enumerable.Range(0, 5).Select(i => i == e ? 1f : 0f).ToList();
                foreach (PetDrive d in Enum.GetValues(typeof(PetDrive)))
                    foreach (ThoughtReason r in ThoughtRules.Explain(d, Ctx(b)))
                        StringAssert.DoesNotMatch("(?i)\\bhệ\\b", r.Text);   // thẻ chọn hệ giấu bé nghiêng hệ nào
            }
        }

        [TestCase(0, "Ôm con đi", "Ôm con đi")]
        [TestCase(0, "Con muốn ra hồ chơi với bạn", null)]
        [TestCase(0, "Nước kìa! Con muốn ra hồ chơi", "Nước kìa!")]
        [TestCase(1, "Con thích nước, con muốn ra hồ chơi với bạn", "Con thích nước")]
        [TestCase(4, "Con muốn ra hồ chơi với bạn", "Con muốn ra hồ chơi với bạn")]
        public void Fit_CutsAtPause_NeverMidSentence(int stage, string text, string want) => Assert.AreEqual(want, ThoughtRules.Fit(text, stage));

        [Test]
        public void SmallStages_GrammarLimitsWords()
        {
            StringAssert.Contains("word ::=", ThoughtRules.LineGrammar(0));
            Assert.AreEqual(ThoughtRules.MaxWords(0) - 1, ThoughtRules.LineGrammar(0).Split(new[] { ")?" }, StringSplitOptions.None).Length - 1);
            string g = ThoughtRules.LineGrammar(0);
            Assert.AreEqual(g.Count(c => c == '('), g.Count(c => c == ')'));
            StringAssert.DoesNotContain("word", ThoughtRules.LineGrammar(3));
        }

        [Test]
        public void Styles_DifferByPersonality()
        {
            var all = Enum.GetValues(typeof(Personality)).Cast<Personality>().Select(ThoughtRules.StyleOf).ToList();
            Assert.AreEqual(all.Count, all.Select(s => s.Tempo + "/" + s.Sway + "/" + s.SwaySpeed).Distinct().Count(), "mỗi tính cách 1 nhịp mây riêng");
            foreach (ThoughtStyle s in all) Assert.That(s.Size, Is.InRange(0.85f, 1.1f));
        }

        [Test]
        public void Sayings_OnePerStage_SurviveSave()
        {
            BrainData b = Raised(DemoLife.WaterBuddy);
            Assert.IsTrue(ThoughtRules.KeepSaying(b, 1, "Con tên Kem", "2027-01-02", 1.2f));
            Assert.IsFalse(ThoughtRules.KeepSaying(b, 1, "Câu khác", "2027-01-03", 2f), "giữ câu đầu tiên");
            Assert.IsTrue(ThoughtRules.KeepSaying(b, 0, "Bạn ơi", "2027-01-01", 0.1f));
            var s = new NewtonsoftSerializer();
            BrainData back = s.Deserialize<BrainData>(s.Serialize(b));
            BrainRules.Fix(back);
            Assert.AreEqual(2, back.Sayings.Count);
            Assert.AreEqual("Bạn ơi", back.Sayings[0].Text);
            BrainData old = s.Deserialize<BrainData>("{}");
            BrainRules.Fix(old);
            Assert.IsNotNull(old.Sayings, "file lưu cũ chưa có phần này vẫn mở được");
        }
    }

    /// <summary>G104: mây suy nghĩ trong lúc chơi (não thật + AI giả).</summary>
    public class ThoughtServiceTests
    {
        private sealed class Rig
        {
            public readonly GardenFixture F = new GardenFixture(3);
            public readonly FakeMind Mind = new FakeMind { Available = false };
            public readonly BrainService Brain;
            public readonly InstinctService Instinct;
            public readonly ThoughtService Thoughts;
            public readonly List<ThoughtChanged> Seen = new List<ThoughtChanged>();
            public int Hurries;
            public bool Leisure = true;

            public Rig(EvolutionStage stage = EvolutionStage.Teen)
            {
                F.Time.Advance(TimeSpan.FromHours(4));
                F.Pets.Current.Growth.Stage = stage;
                F.Pets.Current.Needs.Energy = F.Pets.Current.Needs.Satiety = 82f;
                Brain = new BrainService(F.Pets, F.Time, F.Bus, utc => utc) { Mind = Mind, Stage = () => (int)F.Pets.Current.Growth.Stage };
                Instinct = new InstinctService(F.Pets, F.Time, F.Bus, F.Layout, new SeededRandom(5), utc => utc)
                {
                    InGarden = () => true, MindAvailable = () => Brain.MindReady, Expecting = () => null,
                };
                Thoughts = new ThoughtService(F.Pets, F.Time, F.Bus, Brain, Instinct, utc => utc) { AtLeisure = () => Leisure, Hurry = () => Hurries++ };
                F.Bus.Subscribe<ThoughtChanged>(e => Seen.Add(e));
                ThoughtDemo.Raise(Data, DemoLife.WaterBuddy, F.Time.UtcNow, u => u);
            }

            public BrainData Data => F.Pets.Brain;

            public void Seconds(int n)
            {
                for (int i = 0; i < n; i++)
                {
                    F.Time.Advance(TimeSpan.FromSeconds(1));
                    Thoughts.Tick();
                }
            }

            public void Follow(PetDrive d) => Instinct.Followed(new InstinctChoice { Drive = d });
        }

        [Test]
        public void NoAi_ShowsPicturesOnly_NoWords_NoSparkle()
        {
            var r = new Rig();
            r.Seconds(60);
            r.Follow(PetDrive.VisitPond);
            PetThought t = r.Thoughts.Now;
            Assert.IsNotNull(t);
            Assert.AreEqual(ThoughtPic.Pond, t.Pics.Last());
            Assert.Greater(t.Pics.Count, 1, "thấy được vì sao");
            Assert.IsNull(t.Words, "không có câu viết sẵn");
            Assert.IsFalse(r.Seen.Any(e => e.Busy), "AI không chạy thì không giả vờ đang nghĩ");
            Assert.AreEqual(ThoughtTap.Peek, r.Thoughts.Tap());
            Assert.AreEqual(ThoughtTap.None, r.Thoughts.Tap());
        }

        [Test]
        public void Ai_WritesWords_TapGoesDeeper_TapAgainTalks()
        {
            var r = new Rig();
            ThoughtRules.KeepSaying(r.Data, 2, "Con lớn rồi", "2027-01-01", 3f);
            r.Leisure = false;   // đang dở tay: chưa phân vân
            r.Mind.Available = true;
            r.Seconds(60);
            r.Follow(PetDrive.VisitPond);
            Assert.IsTrue(r.Thoughts.Busy, "chấm đang nghĩ hiện trong lúc AI chạy");
            Assert.AreEqual(ThoughtTap.None, r.Thoughts.Tap(), "đang nghĩ thì chờ");
            MindRequest q = r.Mind.Requests.Single();
            Assert.AreEqual((int)MindKind.Think, q.Kind);
            StringAssert.Contains("ra bờ hồ", q.DayFacts);
            r.Mind.Held.Single()(new MindReply { Answer = "Con nhớ hồ nước" }, null);
            Assert.AreEqual("Con nhớ hồ nước", r.Thoughts.Now.Words);
            Assert.IsFalse(r.Thoughts.Busy);

            r.Mind.Held.Clear();
            Assert.AreEqual(ThoughtTap.Peek, r.Thoughts.Tap());
            StringAssert.Contains("Con nhớ hồ nước", r.Mind.Requests.Last().DayFacts);
            StringAssert.Contains("nước bắn tung tóe", r.Mind.Requests.Last().DayFacts, "Teen trở lên: nối với chuyện cũ hợp điều đang nghĩ");
            r.Mind.Held.Single()(new MindReply { Answer = "Hôm đó vui ghê" }, null);
            Assert.AreEqual("Hôm đó vui ghê", r.Thoughts.Now.Words);
            Assert.AreEqual(ThoughtTap.Talk, r.Thoughts.Tap());
            Assert.IsNull(r.Thoughts.Now);
        }

        [Test]
        public void Ai_Chooses_AndPetReallyDoesIt()
        {
            var r = new Rig();
            ThoughtRules.KeepSaying(r.Data, 2, "Con lớn rồi", "2027-01-01", 3f);
            r.Mind.Available = true;
            r.Mind.Reply = q => q.Kind == (int)MindKind.Decide ? new MindReply { Choice = 1, Reason = "Con thích cái này hơn" } : null;
            r.Seconds(120);
            PetThought t = r.Seen.Select(e => e.Thought).LastOrDefault(x => x != null && x.Options.Count > 0);
            Assert.IsNotNull(t, "lúc rảnh bé phân vân");
            Assert.AreEqual(1, t.Pick);
            Assert.AreEqual("Con thích cái này hơn", t.Words);
            MindRequest sent = r.Mind.Requests.Last(q => q.Kind == (int)MindKind.Decide);
            Assert.GreaterOrEqual(sent.Options.Count, 2);
            Assert.AreEqual(1, r.Hurries, "đi làm luôn");
            InstinctChoice c = r.Instinct.Choose(r.F.Layout.PetSpawn);
            Assert.IsNotNull(c);
            Assert.AreEqual(t.Options[1], ThoughtRules.PicOf(c.Drive), "làm đúng việc AI chọn");
        }

        [Test]
        public void AiFailsToChoose_PetFollowsItsOwnBrain()
        {
            var r = new Rig();
            ThoughtRules.KeepSaying(r.Data, 2, "Con lớn rồi", "2027-01-01", 3f);
            r.Mind.Available = true;
            r.Mind.Reply = q => null;
            r.Seconds(120);
            PetThought t = r.Seen.Select(e => e.Thought).LastOrDefault(x => x != null && x.Options.Count > 0);
            Assert.IsNotNull(t);
            Assert.AreEqual(0, t.Pick);
            Assert.IsNull(t.Words);
            Assert.IsFalse(r.Thoughts.Busy, "không kẹt ở trạng thái đang nghĩ");
        }

        [Test]
        public void Baby_NeverPonders_ButSaysFirstWords_KeptOnce()
        {
            var r = new Rig(EvolutionStage.Baby);
            r.Mind.Available = true;
            r.Mind.Reply = q => q.Kind == (int)MindKind.Think ? new MindReply { Answer = "Bạn ơi" } : null;
            r.Seconds(300);
            Assert.AreEqual("Bạn ơi", r.Data.Sayings.Single().Text);
            Assert.AreEqual(0, r.Data.Sayings.Single().Stage);
            Assert.AreEqual(1, r.Seen.Count(e => !e.Busy && e.Thought != null && e.Thought.First && e.Thought.Words != null));
            Assert.IsFalse(r.Mind.Requests.Any(q => q.Kind == (int)MindKind.Decide), "Baby chưa biết phân vân");
            Assert.AreEqual(r.Brain.Config.ThinksPerDay, r.Brain.ThinksLeft, "câu đầu tiên không tốn lượt");

            r.F.Pets.Current.Growth.Stage = EvolutionStage.Child;
            r.F.Bus.Publish(new PetEvolved(r.F.Pets.Current, EvolutionStage.Baby, EvolutionStage.Child, AdultForm.None));
            r.Seconds(120);
            Assert.AreEqual(2, r.Data.Sayings.Count, "lên giai đoạn: thêm 1 câu đầu tiên");
        }

        [Test]
        public void FirstWords_FailingModel_StopsAfterFewTries()
        {
            var r = new Rig(EvolutionStage.Baby);
            r.Mind.Available = true;
            r.Mind.Reply = q => null;
            r.Seconds(900);
            Assert.AreEqual(r.Thoughts.Config.FirstTries, r.Mind.Requests.Count(q => q.Kind == (int)MindKind.Think));
            Assert.IsEmpty(r.Data.Sayings);
        }

        [Test]
        public void Asleep_OrHushed_NoThoughts()
        {
            var r = new Rig();
            r.Mind.Available = true;
            r.Thoughts.Hushed = () => true;
            r.Seconds(200);
            r.Follow(PetDrive.VisitPond);
            r.Instinct.Felt(Stimulus.Bathed, 0.9f, null);
            Assert.IsNull(r.Thoughts.Now);
            Assert.IsEmpty(r.Mind.Requests);
        }

        [Test]
        public void Felt_RealBathLearned_ShowsAtOnce()
        {
            var r = new Rig();
            r.Seconds(60);
            r.F.Pets.Current.Needs.Hygiene = 20f;
            r.F.Bus.Publish(new CareDone(CareKind.Bathe, CareResult.Ok, null));
            Assert.IsNotNull(r.Thoughts.Now, "vừa tắm xong: thấy ngay bé nghĩ gì");
            StringAssert.StartsWith("felt:", r.Thoughts.Now.Key);
            Assert.AreEqual(ThoughtPic.Love, r.Thoughts.Now.Pics.Last());
        }

        [Test]
        public void Chat_ShowsThinkingUntilAnswer()
        {
            var r = new Rig();
            ThoughtRules.KeepSaying(r.Data, 2, "Con lớn rồi", "2027-01-01", 3f);
            r.Mind.Available = true;
            r.Brain.Chat("Kem đang nghĩ gì vậy");
            Assert.IsTrue(r.Thoughts.Busy, "bé đang nghĩ câu trả lời");
            r.Mind.Held.Last()(new MindReply { Answer = "Con nghĩ về bạn" }, null);
            Assert.IsNull(r.Thoughts.Now, "nhường bong bóng nói");
        }

        [Test]
        public void LongEvening_StaysWithinDailyBudget_AndNotNoisy()
        {
            var r = new Rig();
            r.Mind.Available = true;
            r.Mind.Reply = q => new MindReply { Choice = 0, Reason = "Con chọn cái này", Answer = "Con nghĩ vậy đó" };
            var drives = new[] { PetDrive.VisitPond, PetDrive.Groom, PetDrive.WatchPlayer, PetDrive.VisitFarm, PetDrive.Patrol };
            int clouds = 0;
            PetThought last = null;
            for (int s = 0; s < 3 * 3600; s++)
            {
                r.Seconds(1);
                if (s % 50 == 0) r.Follow(drives[s / 50 % drives.Length]);
                if (r.Thoughts.Now != null && r.Thoughts.Now != last) clouds++;
                last = r.Thoughts.Now;
            }
            Assert.LessOrEqual(r.Mind.Requests.Count(q => q.Kind == (int)MindKind.Think), r.Brain.Config.ThinksPerDay + 1, "+1 = câu đầu tiên");
            Assert.LessOrEqual(r.Mind.Requests.Count(q => q.Kind == (int)MindKind.Decide), r.Brain.Config.DecidesPerDay);
            Assert.That(clouds, Is.InRange(30, 180), "đủ thường để thấy bé đang nghĩ, không dày hơn 1 mây mỗi phút");
            TestContext.Progress.WriteLine(clouds + " clouds in 3h, " + r.Mind.Requests.Count + " AI calls");
        }
    }
}
