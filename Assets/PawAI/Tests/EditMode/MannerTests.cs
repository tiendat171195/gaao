using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>G109: não quyết cả dáng điệu, không chỉ việc bé làm.</summary>
    public class MannerRulesTests
    {
        private static readonly DateTime Now = new DateTime(2027, 1, 2, 19, 0, 0, DateTimeKind.Utc);

        private static BrainData Raised(DemoLife life, uint seed = 5)
        {
            BrainData b = BrainRules.NewBrain(new HiddenGenes { Seed = seed, Personality = Personality.Calm });
            ThoughtDemo.Raise(b, life, Now, u => u);
            return b;
        }

        [Test]
        public void TwoUpbringings_MoveLookAndAnswerDifferently()
        {
            Manner a = MannerRules.Of(Raised(DemoLife.WaterBuddy), 2), b = MannerRules.Of(Raised(DemoLife.NightLoner), 2);
            TestContext.Progress.WriteLine("A " + MannerRules.Describe(a) + " | pace " + a.Pace + " gaze " + a.Gaze + " rest " + a.Rest);
            TestContext.Progress.WriteLine("B " + MannerRules.Describe(b) + " | pace " + b.Pace + " gaze " + b.Gaze + " rest " + b.Rest);
            Assert.Greater(a.Pace, b.Pace * 1.2f, "dáng đi khác hẳn, mắt thường thấy được");
            Assert.Greater(a.Gaze, b.Gaze * 3f);
            Assert.Less(a.Rest, b.Rest * 0.8f);
            Assert.Greater(a.Chatty, b.Chatty + 0.25f);
            Assert.AreNotEqual(a.Tap, b.Tap);
            Assert.AreNotEqual(a.AfterPet, b.AfterPet);
        }

        [Test]
        public void Newborns_AreAlreadyVaried_NoStyleDominates()
        {
            var taps = new int[MannerRules.TapCount];
            var combos = new HashSet<string>();
            const int N = 800;
            for (uint i = 1; i <= N; i++)
            {
                BrainData b = BrainRules.NewBrain(new HiddenGenes { Seed = i * 7919u, Personality = (Personality)(i % 8) });
                Manner m = MannerRules.Of(b, 2);
                taps[(int)m.Tap]++;
                combos.Add(m.Tap + "/" + m.AfterPet + "/" + (int)(m.Pace * 10f) + "/" + (int)(m.Gaze * 5f));
                Assert.AreEqual(1f, m.Taps.Sum(), 1e-3f);
                Assert.AreEqual(1f, m.AfterPets.Sum(), 1e-3f);
            }
            TestContext.Progress.WriteLine(string.Join(", ", taps.Select((n, i) => (TapStyle)i + " " + n)) + " · " + combos.Count + " kiểu");
            Assert.Less(taps.Max(), N * 0.5f, "không kiểu nào chiếm nửa số bé");
            Assert.GreaterOrEqual(taps.Count(n => n > N * 0.02f), 6);
            Assert.Greater(combos.Count, 60);
        }

        /// <summary>Cùng 1 bé lúc nở (cùng gene), nuôi 7 ngày theo 2 cách bằng đúng luật học: thành 2 bé khác nhau.</summary>
        [Test]
        public void SameEgg_SevenDaysOfCare_BecomesTwoDifferentPets()
        {
            BrainData Grow(bool warm)
            {
                BrainData b = BrainRules.NewBrain(new HiddenGenes { Seed = 77, Personality = Personality.Calm });
                for (int d = 0; d < 7; d++)
                {
                    b.Pliant = BrainRules.PliantOf(d < 1 ? 0 : d < 3 ? 1 : 2);
                    string day = "2027-01-" + (d + 1).ToString("00");
                    for (int i = 0; i < 6; i++)
                    {
                        if (warm)
                        {
                            BrainRules.Nudge(b, TraitKind.Clingy, 0.01f, day);
                            TreatmentRules.Apply(b, TreatKind.Play, day);
                            TreatmentRules.Apply(b, TreatKind.Praise, day);
                            RecallRules.Learn(b.Recall, "player", 0.5f, day);
                        }
                        else
                        {
                            TreatmentRules.Apply(b, TreatKind.Scold, day);
                            RecallRules.Learn(b.Recall, "player", -0.2f, day);
                        }
                    }
                }
                b.Trust = warm ? 0.7f : 0.2f;
                return b;
            }
            Manner a = MannerRules.Of(Grow(true), 2), c = MannerRules.Of(Grow(false), 2);
            TestContext.Progress.WriteLine(MannerRules.Describe(a) + " || " + MannerRules.Describe(c));
            Assert.AreNotEqual(a.Tap, c.Tap);
            Assert.AreEqual(TapStyle.StepBack, c.Tap, "bị mắng nhiều: chạm là lùi lại");
            Assert.Greater(a.Pace, c.Pace + 0.08f);
            Assert.Greater(a.Gaze, c.Gaze + 0.15f);
        }

        [Test]
        public void Young_ChangesFaster_ThanGrown()
        {
            float Shift(int stage)
            {
                BrainData b = BrainRules.NewBrain(new HiddenGenes { Seed = 3, Personality = Personality.Calm });
                b.Pliant = BrainRules.PliantOf(stage);
                float was = BrainRules.Trait(b, TraitKind.Playful);
                for (int i = 0; i < 40; i++) BrainRules.Nudge(b, TraitKind.Playful, 0.01f, "2027-01-01");
                return BrainRules.Trait(b, TraitKind.Playful) - was;
            }
            Assert.AreEqual(BrainRules.MaxDriftPerDay, Shift(4), 1e-3f, "Ultimate: đúng trần cũ");
            Assert.AreEqual(BrainRules.MaxDriftPerDay * 2.6f, Shift(0), 1e-3f);
            for (int s = 1; s < 5; s++) Assert.LessOrEqual(BrainRules.PliantOf(s), BrainRules.PliantOf(s - 1));
        }

        [Test]
        public void Glance_ShareOfTime_FollowsGaze_IdlePosesFollowBrain()
        {
            foreach (DemoLife life in new[] { DemoLife.WaterBuddy, DemoLife.NightLoner })
            {
                Manner m = MannerRules.Of(Raised(life), 3);
                int on = 0;
                for (int i = 0; i < 1800; i++)
                    if (MannerRules.Glancing(m, i * 0.05f)) on++;
                Assert.AreEqual(m.Gaze, on / 1800f, 0.02f);
            }
            Manner night = MannerRules.Of(Raised(DemoLife.NightLoner), 3), water = MannerRules.Of(Raised(DemoLife.WaterBuddy), 3);
            int Count(Manner m, IdleAct a) => Enumerable.Range(0, 1000).Count(i => MannerRules.PickIdle(m, Species.Cat, i / 1000.0) == a);
            Assert.Greater(Count(night, IdleAct.Groom), Count(water, IdleAct.Groom) * 2);
            Assert.Greater(Count(water, IdleAct.RollOver), Count(night, IdleAct.RollOver) * 2);
            Assert.IsNull(MannerRules.PickIdle(water, Species.Dog, 0.5), "loài khác giữ bộ dáng của loài");
            Assert.IsNull(MannerRules.PickIdle(null, Species.Cat, 0.5));
        }

        [Test]
        public void EmptyBrain_IsAverage_NoCrash()
        {
            Manner m = MannerRules.Of(null, 9);
            Assert.AreEqual(TapStyle.Hop, m.Tap);
            Assert.AreEqual(AfterPetStyle.Hop, m.AfterPet);
            Assert.AreEqual(1f, m.Pace);
            Assert.AreEqual(TapStyle.Hop, MannerRules.PickTap(null, 0.9));
        }
    }

    /// <summary>G109: nết riêng bé tự có, AI chọn, tới lúc là làm.</summary>
    public class RitualTests
    {
        private sealed class Rig
        {
            public readonly GardenFixture F = new GardenFixture(3);
            public readonly FakeMind Mind = new FakeMind { Available = false };
            public readonly BrainService Brain;
            public readonly InstinctService Instinct;
            public readonly ThoughtService Thoughts;
            public readonly RitualService Rituals;
            public readonly List<RitualAct> Done = new List<RitualAct>();
            public bool Leisure = true;

            public Rig(EvolutionStage stage = EvolutionStage.Teen, DemoLife life = DemoLife.WaterBuddy)
            {
                F.Pets.Current.Growth.Stage = stage;
                F.Pets.Current.Needs.Energy = F.Pets.Current.Needs.Satiety = 82f;
                Brain = new BrainService(F.Pets, F.Time, F.Bus, utc => utc) { Mind = Mind, Stage = () => (int)F.Pets.Current.Growth.Stage };
                Instinct = new InstinctService(F.Pets, F.Time, F.Bus, F.Layout, new SeededRandom(5), utc => utc)
                { InGarden = () => true, MindAvailable = () => Brain.MindReady, Expecting = () => null };
                Thoughts = new ThoughtService(F.Pets, F.Time, F.Bus, Brain, Instinct, utc => utc) { AtLeisure = () => false };
                Rituals = new RitualService(F.Pets, F.Time, F.Bus, Brain, Instinct, Thoughts, utc => utc)
                {
                    AtLeisure = () => Leisure, Perform = a => { Done.Add(a); return true; },
                };
                ThoughtDemo.Raise(Data, life, F.Time.UtcNow, u => u);
            }

            public BrainData Data => F.Pets.Brain;

            public void Seconds(int n)
            {
                for (int i = 0; i < n; i++)
                {
                    F.Time.Advance(TimeSpan.FromSeconds(1));
                    Rituals.Tick();
                }
            }
        }

        [Test]
        public void Ai_PicksOneOfThree_PetShowsIt_ThenDoesItEveryTime()
        {
            var r = new Rig();
            r.Mind.Available = true;
            r.Seconds(40);
            MindRequest q = r.Mind.Requests.Single();
            Assert.AreEqual((int)MindKind.Decide, q.Kind);
            Assert.IsTrue(q.Ritual);
            Assert.AreEqual(3, q.Options.Count);
            Assert.AreEqual(3, q.Options.Distinct().Count());
            Assert.IsTrue(r.Thoughts.Busy, "mây hiện bé đang nghĩ");
            TestContext.Progress.WriteLine(string.Join(" | ", q.Options) + "\n" + MindPrompts.Decide(q).User);
            StringAssert.Contains("kể vì sao mình thích làm vậy, xưng \"mình\", gọi \"bạn\", giọng ", MindPrompts.Decide(q).User);
            int before = r.Brain.DecidesLeft;
            r.Mind.Held.Single()(new MindReply { Choice = 2, Reason = "Con thích làm vậy lắm" }, null);
            Assert.AreEqual(before, r.Brain.DecidesLeft, "không tốn lượt phân vân");
            Ritual got = r.Data.Rituals.Single();
            Assert.AreEqual(q.Options[2], RitualRules.Label(got), "đúng nết AI chọn");
            Assert.AreEqual("Con thích làm vậy lắm", got.Why);
            Assert.AreEqual("Con thích làm vậy lắm", r.Thoughts.Now.Words);
            r.Seconds(3);
            CollectionAssert.AreEqual(new[] { (RitualAct)got.Act }, r.Done, "làm cho bạn thấy ngay");

            r.F.Time.Advance(TimeSpan.FromMinutes(30));
            r.Leisure = false;
            r.Instinct.Moment((RitualCue)got.Cue);
            r.Seconds(5);
            Assert.AreEqual(1, r.Done.Count, "đang bận thì chờ");
            r.Leisure = true;
            r.Seconds(2);
            Assert.AreEqual(2, r.Done.Count, "rảnh là làm");
            r.Instinct.Moment((RitualCue)got.Cue);
            r.Seconds(5);
            Assert.AreEqual(2, r.Done.Count, "không làm lại liên tục");
        }

        [Test]
        public void OnePerStage_OnePerDay_NeedsLiving()
        {
            var r = new Rig(EvolutionStage.Child);
            r.Mind.Available = true;
            r.Mind.Reply = q => new MindReply { Choice = 0, Reason = "Con thích" };
            r.Seconds(40);
            Assert.AreEqual(1, r.Data.Rituals.Count);
            r.Data.RitualLived = 99;
            r.Thoughts.Close(r.Thoughts.Now);
            r.Seconds(300);
            Assert.AreEqual(1, r.Data.Rituals.Count, "mỗi ngày 1 nết");
            r.F.Time.Advance(TimeSpan.FromDays(1));
            r.F.Pets.Current.Needs.Energy = r.F.Pets.Current.Needs.Satiety = 82f;
            r.Seconds(5);
            Assert.AreEqual(2, r.Data.Rituals.Count);
            r.F.Time.Advance(TimeSpan.FromDays(1));
            r.Data.RitualLived = 99;
            r.Thoughts.Close(r.Thoughts.Now);
            r.Seconds(300);
            Assert.AreEqual(2, r.Data.Rituals.Count, "Child: tối đa 2");
            Assert.AreNotEqual(r.Data.Rituals[0].Cue, r.Data.Rituals[1].Cue);
            Assert.AreNotEqual(r.Data.Rituals[0].Act, r.Data.Rituals[1].Act);
        }

        [Test]
        public void AiBroken_NothingChosenAtRandom_AsksAgainLater()
        {
            var r = new Rig();
            r.Mind.Available = true;
            r.Mind.Reply = q => null;
            r.Seconds(40);
            Assert.AreEqual(1, r.Mind.Requests.Count);
            Assert.AreEqual(0, r.Data.Rituals.Count);
            Assert.IsNull(r.Thoughts.Now);
            r.Seconds(60);
            Assert.AreEqual(1, r.Mind.Requests.Count, "chờ rồi mới hỏi lại");
        }

        [Test]
        public void NoAi_BrainRulesPick_ButNoWords()
        {
            var r = new Rig();
            r.Data.RitualLived = RitualRules.LivedToGrow;
            r.Seconds(60);
            Assert.AreEqual(0, r.Data.Rituals.Count, "chờ bộ não AI thêm một thời gian");
            r.Data.RitualLived = RitualRules.LivedToGrow * 2;
            r.Seconds(3);
            Assert.AreEqual(1, r.Data.Rituals.Count);
            Assert.IsNull(r.Data.Rituals[0].Why);
        }

        [Test]
        public void StrokingManyTimes_CountsOnce()
        {
            var r = new Rig();
            r.Data.RitualSeen[(int)RitualCue.AfterPet] = 0;
            for (int i = 0; i < 30; i++) r.Instinct.Moment(RitualCue.AfterPet);
            Assert.AreEqual(1, r.Data.RitualSeen[(int)RitualCue.AfterPet]);
        }

        [Test]
        public void DifferentLives_DifferentChoices_AndPetKnowsItsOwn()
        {
            var a = new Rig();
            var b = new Rig(EvolutionStage.Teen, DemoLife.NightLoner);
            List<string> la = RitualRules.Candidates(a.Data, 2, 5).Select(RitualRules.Label).ToList(), lb = RitualRules.Candidates(b.Data, 2, 5).Select(RitualRules.Label).ToList();
            TestContext.Progress.WriteLine(string.Join(" | ", la) + "\n" + string.Join(" | ", lb));
            Assert.AreEqual(3, la.Count);
            Assert.IsEmpty(la.Intersect(lb));
            RitualRules.Adopt(a.Data, RitualRules.Candidates(a.Data, 2, 5)[0], null, "2027-01-02");
            StringAssert.Contains(la[0], a.Brain.Sketch().Habits[0], "hỏi lúc trò chuyện thì bé biết nết của mình");
            Assert.LessOrEqual(a.Brain.Sketch().Habits.Count, MindRules.MaxHabits);
        }

        [Test]
        public void ManyPets_RitualSetsRarelyRepeat()
        {
            var seen = new Dictionary<string, int>();
            for (uint i = 1; i <= 400; i++)
            {
                BrainData b = BrainRules.NewBrain(new HiddenGenes { Seed = i * 104729u, Personality = (Personality)(i % 8) });
                RitualRules.Fix(b);
                for (int c = 0; c < RitualRules.CueCount; c++) b.RitualSeen[c] = 5 + (int)((i * 31 + c * 17) % 20);
                for (int s = 0; s < 3; s++) RitualRules.Adopt(b, RitualRules.Candidates(b, s, i * 104729u)[0], null, "d" + s);
                string key = string.Join("+", b.Rituals.Select(RitualRules.Label).OrderBy(x => x));
                seen[key] = seen.TryGetValue(key, out int n) ? n + 1 : 1;
            }
            TestContext.Progress.WriteLine(seen.Count + "/400 bộ nết khác nhau, trùng nhiều nhất " + seen.Values.Max());
            Assert.Greater(seen.Count, 360);
        }

        [Test]
        public void BadSave_IsCleaned()
        {
            BrainData b = BrainRules.NewBrain(new HiddenGenes { Seed = 1 });
            b.Rituals = new List<Ritual> { null, new Ritual { Cue = 99 }, new Ritual { Cue = 1, Act = 2 } };
            b.RitualSeen = null;
            b.Pliant = float.NaN;
            BrainRules.Fix(b);
            Assert.AreEqual(1, b.Rituals.Count);
            Assert.AreEqual(RitualRules.CueCount, b.RitualSeen.Count);
            Assert.AreEqual(1f, b.Pliant);
        }
    }
}
