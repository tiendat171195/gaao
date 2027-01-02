using System;
using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Bộ não giả cho test: ghi lại yêu cầu, trả lời ngay theo `Reply` (null = giữ lại, chưa trả lời).</summary>
    public sealed class FakeMind : IMindLink
    {
        public bool Available { get; set; } = true;
        public readonly List<MindRequest> Requests = new List<MindRequest>();
        public readonly List<Action<MindReply, string>> Held = new List<Action<MindReply, string>>();
        public Func<MindRequest, MindReply> Reply;
        public string Error = "busy";
        public int Cancels;

        public float TimeoutSeconds => 0f;

        public void Cancel() => Cancels++;

        public void Think(MindRequest request, Action<MindReply, string> done)
        {
            Requests.Add(request);
            if (Reply == null)
            {
                Held.Add(done);
                return;
            }
            MindReply r = Reply(request);
            done(r, r == null ? Error : null);
        }
    }

    /// <summary>Bộ não riêng của bé (Phase 14.1): tính nết theo gene + đổi chậm theo cách nuôi, thói quen của bạn, điều bé nhớ.</summary>
    public class BrainRulesTests
    {
        [Test]
        public void NewBrain_FollowsPersonality_SameSeedSameBrain()
        {
            var playful = new HiddenGenes { Seed = 11, Personality = Personality.Playful };
            BrainData a = BrainRules.NewBrain(playful), b = BrainRules.NewBrain(playful);
            CollectionAssert.AreEqual(a.Traits, b.Traits);
            Assert.Greater(BrainRules.Trait(a, TraitKind.Playful), 0.75f, "bé hiếu động: rất ham chơi");
            Assert.Less(BrainRules.Trait(a, TraitKind.Lazy), 0.35f);
            BrainData shy = BrainRules.NewBrain(new HiddenGenes { Seed = 11, Personality = Personality.Shy });
            Assert.Less(BrainRules.Trait(shy, TraitKind.Brave), 0.35f, "bé nhút nhát: rụt rè");
            BrainData other = BrainRules.NewBrain(new HiddenGenes { Seed = 12, Personality = Personality.Playful });
            CollectionAssert.AreNotEqual(a.Traits, other.Traits, "cùng tính cách vẫn mỗi bé một khác");
            BrainData moody = BrainRules.NewBrain(new HiddenGenes { Seed = 5, Personality = Personality.Moody });
            foreach (float t in moody.Traits) Assert.That(t, Is.InRange(0.03f, 0.97f));
            StringAssert.Contains("ham chơi", BrainRules.Describe(a));
        }

        [Test]
        public void Nudge_CappedPerDay_SlowerNearTheEdge()
        {
            BrainData b = BrainRules.NewBrain(new HiddenGenes { Seed = 1, Personality = Personality.Calm });
            float start = BrainRules.Trait(b, TraitKind.Curious);
            for (int i = 0; i < 100; i++) BrainRules.Nudge(b, TraitKind.Curious, 0.01f, "2026-11-26");
            Assert.AreEqual(start + BrainRules.MaxDriftPerDay, BrainRules.Trait(b, TraitKind.Curious), 1e-4f, "1 ngày đổi tối đa 0,04");
            BrainRules.Nudge(b, TraitKind.Curious, 0.01f, "2026-11-27");
            Assert.Greater(BrainRules.Trait(b, TraitKind.Curious), start + BrainRules.MaxDriftPerDay, "sang ngày lại đổi tiếp");
            b.Traits[(int)TraitKind.Brave] = 0.95f;
            float near = BrainRules.Nudge(b, TraitKind.Brave, 0.01f, "2026-11-26");
            Assert.Less(near, 0.002f, "sát đỉnh: đổi rất chậm");
            Assert.LessOrEqual(BrainRules.Trait(b, TraitKind.Brave), BrainRules.TraitMax);
            Assert.AreEqual("rất dạn dĩ", BrainRules.Word(TraitKind.Brave, 0.95f));
            Assert.AreEqual("chăm chỉ", BrainRules.Word(TraitKind.Lazy, 0.3f));
        }

        [Test]
        public void Habits_UsualHour_NeedsEnoughAndClearPattern()
        {
            BrainData b = BrainRules.NewBrain(new HiddenGenes { Seed = 3 });
            var day = new DateTime(2026, 11, 1, 20, 10, 0, DateTimeKind.Utc);
            for (int i = 0; i < 4; i++) BrainRules.RecordVisit(b, day.AddDays(i), day.AddDays(i));
            Assert.AreEqual(-1, BrainRules.UsualHour(b.VisitHours, out _), "mới 4 lần: chưa nhận ra");
            BrainRules.RecordVisit(b, day.AddDays(4), day.AddDays(4));
            BrainRules.RecordVisit(b, day.AddDays(4).AddMinutes(30), day.AddDays(4).AddMinutes(30));   // 30 phút sau: cùng 1 lần ghé
            Assert.AreEqual(5, b.VisitHours[20]);
            Assert.AreEqual(20, BrainRules.UsualHour(b.VisitHours, out float share));
            Assert.AreEqual(1f, share, 1e-4f);
            Assert.AreEqual(5, b.VisitDays);
            var scattered = new List<int>(new int[24]);
            for (int h = 0; h < 24; h += 3) scattered[h] = 1;
            Assert.AreEqual(-1, BrainRules.UsualHour(scattered, out _), "ghé lung tung: không có giờ quen");
            StringAssert.Contains("20 giờ", string.Join(" | ", BrainRules.HabitLines(b)));
        }

        [Test]
        public void Remember_DedupesAndForgetsLightestWhenFull()
        {
            BrainData b = BrainRules.NewBrain(new HiddenGenes { Seed = 3 });
            BrainRules.Remember(b, "Bạn cho mình ăn bánh bí ngô", "2026-11-01", 3);
            BrainRules.Remember(b, "bạn cho mình ăn bánh bí ngô", "2026-11-02");
            Assert.AreEqual(1, b.Memories.Count);
            Assert.AreEqual(4, b.Memories[0].Weight);
            for (int i = 0; i < 30; i++) BrainRules.Remember(b, "Chuyện nhỏ số " + i, "2026-11-03");
            Assert.AreEqual(BrainRules.MaxMemories, b.Memories.Count);
            Assert.IsTrue(b.Memories.Exists(m => m.Text.StartsWith("Bạn cho mình ăn", StringComparison.Ordinal)), "điều quan trọng không bị quên");
            Assert.IsTrue(b.Memories.Exists(m => m.Text == "Chuyện nhỏ số 29"), "chuyện mới nhất còn nhớ");
        }

        [Test]
        public void Clean_StripsMarkupAndCuts()
        {
            Assert.AreEqual("Kem vui lắm", BrainRules.Clean("  **Kem**\n vui   lắm  ", 50));
            string cut = BrainRules.Clean("một hai ba bốn năm sáu bảy tám chín mười", 20);
            Assert.LessOrEqual(cut.Length, 21);
            StringAssert.EndsWith("…", cut);
            Assert.IsNull(BrainRules.Clean("  \n ", 10));
        }

        [Test]
        public void LocalPlan_FollowsTraitsAndLearnedGuard()
        {
            BrainData fiery = BrainRules.NewBrain(new HiddenGenes { Seed = 2, Personality = Personality.Fiery });
            BrainData shy = BrainRules.NewBrain(new HiddenGenes { Seed = 2, Personality = Personality.Shy });
            var foe = new MindFoe { Name = "Thỏ Lửa", Level = 1, Kind = "bot" };
            BattlePlan a = BrainRules.LocalPlan(fiery, foe), b = BrainRules.LocalPlan(shy, foe);
            Assert.Greater(a.Aggression, b.Aggression, "bé nóng nảy đánh dồn hơn bé nhút nhát");
            Assert.Greater(b.Guard, a.Guard);
            Assert.IsFalse(a.FromMind);
            Assert.IsNotEmpty(a.Tactic);
            Assert.IsNull(a.Shout, "chưa có LLM: bé không hô câu mẫu");
            // bạn luôn đỡ khi đối thủ vung đòn: bé học theo
            for (int i = 0; i < 30; i++) fiery.Combat.Counts[(int)CombatSituation.FoeWindup * CombatMemory.Actions + (int)CombatAction.Guard] += 1f;
            Assert.Greater(BrainRules.LocalPlan(fiery, foe).Guard, a.Guard + 0.15f);
        }

        [Test]
        public void Mind_ValidAndSanitize()
        {
            var pet = new MindPet { Name = "Kem", Traits = new List<float> { 0.5f, 0.5f, 0.5f, 0.5f, 0.5f, 0.5f, 0.5f } };
            Assert.IsTrue(MindRules.Valid(new MindRequest { Kind = 1, Pet = pet }, out _));
            Assert.IsFalse(MindRules.Valid(new MindRequest { Kind = 2, Pet = pet }, out string why), "lập chiến thuật cần đối thủ");
            StringAssert.Contains("đối thủ", why);
            Assert.IsFalse(MindRules.Valid(new MindRequest { Kind = 0, Pet = pet, DayFacts = new string('a', 5000) }, out _));
            Assert.IsFalse(MindRules.Valid(new MindRequest { Kind = 1, Pet = new MindPet { Name = "Kem", Traits = new List<float> { 2f } } }, out _));
            var raw = new MindReply
            {
                Diary = "# Nhật ký\n**Hôm nay** vui " + new string('x', 2000),
                Summary = "Mình là Kem",
                Memories = new List<string> { "a", "b", "c", "d", "e" },
                Nudges = new List<float> { 0.5f, -0.5f, float.NaN },
                Thoughts = new List<BrainThought> { new BrainThought { Cue = 99, Text = "sai" }, new BrainThought { Cue = 0, Text = "Gió mát ghê" } },
            };
            MindReply r = MindRules.Sanitize(raw, MindKind.Reflect);
            StringAssert.StartsWith("Nhật ký Hôm nay vui", r.Diary);
            Assert.LessOrEqual(r.Diary.Length, MindRules.MaxDiaryChars + 1);
            Assert.AreEqual(MindRules.MaxNewMemories, r.Memories.Count);
            Assert.AreEqual(BrainRules.TraitCount, r.Nudges.Count);
            Assert.AreEqual(MindRules.MaxNudge, r.Nudges[0], 1e-6f);
            Assert.AreEqual(-MindRules.MaxNudge, r.Nudges[1], 1e-6f);
            Assert.AreEqual(0f, r.Nudges[2]);
            Assert.AreEqual(1, r.Thoughts.Count, "lúc nói không có thật thì bỏ");
            var plan = MindRules.Sanitize(new MindReply { Plan = new BattlePlan { Aggression = 3f, Guard = -1f, Tactic = "Đánh!" } }, MindKind.Plan).Plan;
            Assert.AreEqual(1f, plan.Aggression);
            Assert.AreEqual(0f, plan.Guard);
            Assert.IsTrue(plan.FromMind);
            Assert.IsNull(MindRules.Sanitize(new MindReply(), MindKind.Thoughts), "không có gì dùng được");
        }
    }

    /// <summary>BrainService (Phase 14.1): học từ việc chăm thật, nhớ bạn khi vắng, hỏi bộ não LLM khi có, tự lo khi không có.</summary>
    public class BrainServiceTests
    {
        private GardenFixture _f;
        private BrainService _brain;
        private DiaryService _diary;
        private FakeMind _mind;
        private readonly List<BrainUpdated> _updates = new List<BrainUpdated>();

        [SetUp]
        public void SetUp()
        {
            _f = new GardenFixture();
            _diary = new DiaryService(_f.Pets, _f.Time, _f.Bus, utc => utc);
            _brain = new BrainService(_f.Pets, _f.Time, _f.Bus, utc => utc) { Diary = _diary, WeatherOf = d => "Nắng đẹp", BondLevel = () => 2 };
            _mind = new FakeMind();
            _updates.Clear();
            _f.Bus.Subscribe<BrainUpdated>(e => _updates.Add(e));
        }

        private BrainData B => _f.Pets.Brain;

        private static MindReply ReflectReply(MindRequest r) => new MindReply
        {
            Diary = "Hôm nay nắng đẹp. Bạn cho " + r.Pet.Name + " ăn no nê, " + r.Pet.Name + " thương bạn lắm!",
            Summary = "Mình là " + r.Pet.Name + ", mê được vuốt ve.",
            Memories = new List<string> { "Bạn hay cho mình ăn buổi sáng" },
            Nudges = new List<float> { 0.02f, 0f, 0.05f, 0f, 0f, 0f, 0f },
            Thoughts = new List<BrainThought> { new BrainThought { Cue = (int)MindCue.Idle, Text = "Bạn ơi, nắng đẹp ghê!" } },
            Model = "fake",
        };

        [Test]
        public void LearnsFromRealCare_TraitsDrift_TrainingIgnored()
        {
            Assert.IsNotNull(B, "bé mới có bộ não ngay");
            float playful = BrainRules.Trait(B, TraitKind.Playful), curious = BrainRules.Trait(B, TraitKind.Curious);
            float comp = BrainRules.Trait(B, TraitKind.Competitive);
            _f.Pets.SetNeedForDebug(NeedType.Satiety, 10f);
            _f.Care.Feed();
            Assert.AreEqual(1, B.Activities[(int)ActivityKind.Feed]);
            Assert.AreEqual(1, B.FeedHours[8], "cho ăn lúc 8 giờ");
            _f.Bus.Publish(new PlayDone(PlayKind.Fetch));
            _f.Bus.Publish(new WalkDone(0, 5f, 1, 0, -1, true));
            Assert.Greater(BrainRules.Trait(B, TraitKind.Playful), playful);
            Assert.Greater(BrainRules.Trait(B, TraitKind.Curious), curious);
            _f.Bus.Publish(new BattleEnded(0, true));
            Assert.AreEqual(comp, BrainRules.Trait(B, TraitKind.Competitive), 1e-6f, "huấn luyện với hình nộm không tính");
            _f.Bus.Publish(new BattleEnded(1, true));
            Assert.Greater(BrainRules.Trait(B, TraitKind.Competitive), comp);
            Assert.AreEqual(1, B.Activities[(int)ActivityKind.Fight]);
        }

        [Test]
        public void Visits_HabitAndMissingYou()
        {
            float clingy = BrainRules.Trait(B, TraitKind.Clingy);
            for (int i = 0; i < 5; i++)
            {
                _f.Time.UtcNow = GardenFixture.T0.Date.AddDays(i).AddHours(20.2);
                _brain.BeginVisit();
            }
            Assert.AreEqual(20, _brain.UsualVisitHour);
            Assert.IsTrue(_brain.AtUsualHour);
            _f.Time.UtcNow = GardenFixture.T0.Date.AddDays(4).AddHours(23.5);
            Assert.IsFalse(_brain.AtUsualHour);
            _f.Time.UtcNow = GardenFixture.T0.Date.AddDays(8).AddHours(20.1);   // vắng 4 ngày
            double away = _brain.BeginVisit();
            Assert.Greater(away, 90.0);
            Assert.Greater(BrainRules.Trait(B, TraitKind.Clingy), clingy, "vắng lâu: bé bám bạn hơn");
            Assert.IsTrue(B.Memories.Exists(m => m.Text.Contains("đi vắng 4 ngày")));
            StringAssert.Contains("20 giờ", BrainRules.Summary("Kem", B));
            PetLine? hi = _brain.TakeLine();
            Assert.IsTrue(hi.HasValue, "vắng lâu: bé ra chào");
            Assert.IsFalse(hi.Value.Spoken, "chưa có câu LLM: bé chỉ kêu, không có câu viết sẵn");
            Assert.AreEqual(WelcomeRules.MoodOf(_brain.Welcome), hi.Value.Mood, "kêu theo cách bé đón bạn (mừng / dỗi / rụt rè)");
            Assert.IsNull(_brain.TakeLine(), "chỉ chào 1 lần");
            B.Thoughts.Add(new BrainThought { Cue = (int)MindCue.Greeted, Text = "Bạn tới đúng giờ ghê" });
            _f.Time.UtcNow = GardenFixture.T0.Date.AddDays(9).AddHours(20.3);   // hôm sau lại đúng giờ quen
            _brain.BeginVisit();
            Assert.AreEqual("Ba mẹ tới đúng giờ ghê", _brain.TakeLine()?.Text, "có câu bộ não LLM viết sẵn thì nói câu đó");
            _f.Time.UtcNow = GardenFixture.T0.Date.AddDays(9).AddHours(20.6);   // ra vào lại ngay: thôi
            _brain.BeginVisit();
            Assert.IsNull(_brain.TakeLine());
        }

        [Test]
        public void Brain_SavedWithPet_OldSaveGetsNewBrain()
        {
            _f.Bus.Publish(new PlayDone(PlayKind.Fetch));
            float playful = BrainRules.Trait(B, TraitKind.Playful);
            var again = new GardenFixture(save: _f.Save, time: _f.Time);
            Assert.AreEqual(playful, BrainRules.Trait(again.Pets.Brain, TraitKind.Playful), 1e-6f);
            Assert.AreEqual(1, again.Pets.Brain.Activities[(int)ActivityKind.Play]);
            _f.Pets.Current.Brain = null;   // như file trước Phase 14
            _f.Pets.Save();
            var old = new GardenFixture(save: _f.Save, time: _f.Time);
            Assert.IsNotNull(old.Pets.Current.Brain);
            Assert.AreEqual(BrainRules.TraitCount, old.Pets.Current.Brain.Traits.Count);
            Assert.AreEqual(16, GameSave.CurrentVersion);
        }

        [Test]
        public void Offline_KeepsTemplateDiary_LocalPlan()
        {
            _brain.Mind = new OfflineMind();
            _f.Pets.SetNeedForDebug(NeedType.Satiety, 10f);
            _f.Care.Feed();
            _f.Time.Advance(TimeSpan.FromDays(1));
            string text = _diary.Latest.Text;
            _brain.Update();
            Assert.AreEqual(text, _diary.Latest.Text, "không có bộ não LLM: giữ trang luật viết");
            Assert.IsFalse(_brain.ReflectPending);
            BattlePlan got = null;
            _brain.RequestPlan(new MindFoe { Name = "Hình nộm", Kind = "bot", Level = 1 }, p => got = p);
            Assert.IsNotNull(got, "không có mạng: chiến thuật luật tính ngay");
            Assert.IsFalse(got.FromMind);
            Assert.IsNotNull(B.Plan);
        }

        [Test]
        public void Reflect_RewritesDiary_SummaryMemoriesNudgesThoughts()
        {
            _brain.Mind = _mind;
            _mind.Reply = ReflectReply;
            _f.Pets.SetNeedForDebug(NeedType.Satiety, 10f);
            _f.Care.Feed();
            _f.Time.Advance(TimeSpan.FromDays(1));
            Assert.IsNotNull(_diary.Latest);   // sang ngày: trang luật viết + báo DiaryWritten
            Assert.IsTrue(_brain.ReflectPending);
            float clingy = BrainRules.Trait(B, TraitKind.Clingy);
            _brain.Update();
            Assert.AreEqual(1, _mind.Requests.Count);
            MindRequest req = _mind.Requests[0];
            Assert.AreEqual((int)MindKind.Reflect, req.Kind);
            Assert.AreEqual("Kem", req.Pet.Name);
            Assert.AreEqual(7, req.Pet.Traits.Count);
            Assert.AreEqual(2, req.Pet.BondLevel);
            Assert.AreEqual("2026-11-26", req.Day);
            StringAssert.Contains("ăn 1 bữa", req.DayFacts);
            Assert.AreEqual("Nắng đẹp", req.Weather);
            Assert.Greater(req.Cues.Count, 20);
            Assert.IsTrue(MindRules.Valid(req, out string why), why);
            StringAssert.Contains("thương bạn lắm", _diary.Latest.Text, "trang nhật ký viết lại bằng lời của bé");
            Assert.AreEqual("Mình là Kem, mê được vuốt ve.", B.SelfSummary);
            Assert.IsTrue(B.Memories.Exists(m => m.Text == "Bạn hay cho mình ăn buổi sáng"));
            Assert.AreEqual(clingy + MindRules.MaxNudge * BrainRules.PliantOf(0), BrainRules.Trait(B, TraitKind.Clingy), 0.04f, "đổi tính nết có giới hạn");
            Assert.AreEqual("2026-11-26", B.ReflectDay);
            Assert.AreEqual("Ba mẹ ơi, nắng đẹp ghê!", _brain.TakeThought(MindCue.Idle));
            Assert.IsNull(_brain.TakeThought(MindCue.Idle), "câu đã nói thì bỏ");
            Assert.AreEqual(MindKind.Reflect, _updates[0].Kind);
            Assert.IsFalse(_brain.ReflectPending);
            _brain.Update();
            Assert.AreEqual(2, _mind.Requests.Count, "câu nghĩ sẵn còn ít: nghĩ thêm");
            Assert.AreEqual((int)MindKind.Thoughts, _mind.Requests[1].Kind);
        }

        [Test]
        public void Errors_BackOff_CallsCappedPerDay()
        {
            _brain.Mind = _mind;
            _mind.Reply = r => null;   // máy chủ bận
            _brain.Update();
            Assert.AreEqual(1, _mind.Requests.Count);
            Assert.AreEqual("busy", _brain.LastError);
            for (int i = 0; i < 5; i++) _brain.Update();
            Assert.AreEqual(1, _mind.Requests.Count, "lỗi: chờ 10 phút mới hỏi lại");
            _mind.Reply = r => new MindReply { Thoughts = new List<BrainThought> { new BrainThought { Cue = 0, Text = "Hi" } } };
            for (int i = 0; i < 40; i++)
            {
                _f.Time.Advance(TimeSpan.FromMinutes(11));
                B.Thoughts.Clear();
                _brain.Update();
            }
            Assert.AreEqual(_brain.Config.CallsPerDay, B.MindCallsToday, "mỗi ngày hỏi có giới hạn");
            Assert.AreEqual(0, _brain.CallsLeft);
        }

        [Test]
        public void SlowAnswer_TimesOut_LateReplyIgnored()
        {
            _brain.Mind = _mind;   // Reply = null: chưa trả lời
            _brain.Update();
            Assert.IsTrue(_brain.Thinking);
            _f.Time.Advance(TimeSpan.FromSeconds(_brain.Config.TimeoutSeconds + 1));
            _brain.Update();
            Assert.IsFalse(_brain.Thinking);
            Assert.AreEqual("timeout", _brain.LastError);
            _mind.Held[0](new MindReply { Thoughts = new List<BrainThought> { new BrainThought { Cue = 0, Text = "Muộn rồi" } } }, null);
            Assert.IsNull(_brain.TakeThought(MindCue.Idle), "trả lời tới muộn: bỏ");
        }

        [Test]
        public void Plan_FromMind_OrLocalWhenSlow()
        {
            _brain.Mind = _mind;
            B.Thoughts.Add(new BrainThought { Cue = 0, Text = "x" });
            B.ThoughtsUtc = _f.Time.UtcNow;
            for (int i = 0; i < 10; i++) B.Thoughts.Add(new BrainThought { Cue = 1, Text = "y" + i });
            _mind.Reply = r => r.Kind == (int)MindKind.Plan
                ? new MindReply { Plan = new BattlePlan { Aggression = 0.9f, Guard = 0.2f, Tactic = "Đánh dồn vào nó!", Shout = "Lên nào!" } }
                : null;
            var foe = new MindFoe { Name = "Thỏ Lửa", Element = 1, Kind = "monster", Level = 2 };
            BattlePlan got = null;
            int calls = 0;
            _brain.RequestPlan(foe, p =>
            {
                got = p;
                calls++;
            });
            Assert.AreEqual(1, calls);
            Assert.IsTrue(got.FromMind);
            Assert.AreEqual("Đánh dồn vào nó!", got.Tactic);
            MindRequest req = _mind.Requests[_mind.Requests.Count - 1];
            Assert.AreEqual("Thỏ Lửa", req.Foe.Name);
            StringAssert.Contains("quan sát", req.Style, "chưa học nhiều: nói rõ");
            _mind.Reply = null;   // lần này máy chủ chậm
            got = null;
            calls = 0;
            _brain.RequestPlan(foe, p =>
            {
                got = p;
                calls++;
            });
            Assert.IsTrue(_brain.PlanPending);
            _brain.ResolvePlanNow();   // hết giờ chờ trước trận
            Assert.AreEqual(1, calls);
            Assert.IsFalse(got.FromMind);
            _mind.Held[_mind.Held.Count - 1](new MindReply { Plan = new BattlePlan { Tactic = "Muộn" } }, null);
            Assert.AreEqual(1, calls, "trả lời muộn không gọi lại");
        }

        [Test]
        public void StartPlan_LocalNow_BetterMidFight_EndPlanStops()
        {
            var foe = new MindFoe { Name = "Hình nộm Khó", Kind = "bot", Level = 2 };
            int better = 0;
            BattlePlan now = _brain.StartPlan(foe, p => better++);
            Assert.IsNotNull(now);
            Assert.IsFalse(now.FromMind, "chưa có model: luật tính ngay");
            Assert.IsFalse(_brain.PlanPending);
            _brain.Mind = _mind;
            B.ThoughtsUtc = _f.Time.UtcNow;
            for (int i = 0; i < 10; i++) B.Thoughts.Add(new BrainThought { Cue = 1, Text = "y" + i });
            BattlePlan got = null;
            now = _brain.StartPlan(foe, p =>
            {
                got = p;
                better++;
            });
            Assert.IsFalse(now.FromMind, "LLM chưa nghĩ xong: trận vẫn bắt đầu ngay");
            Assert.IsTrue(_brain.PlanPending);
            _mind.Held[_mind.Held.Count - 1](new MindReply { Plan = new BattlePlan { Aggression = 0.9f, Tactic = "Đánh dồn!", Shout = "Lên nào!" } }, null);
            Assert.AreEqual(1, better, "nghĩ xong giữa trận: đổi chiến thuật");
            Assert.IsTrue(got.FromMind);
            Assert.AreEqual("Đánh dồn!", B.Plan.Tactic, "bé nhớ chiến thuật vừa nghĩ");
            _f.Time.Advance(TimeSpan.FromMinutes(1));
            now = _brain.StartPlan(foe, p => better++);
            int cancels = _mind.Cancels;
            _brain.EndPlan();   // hết trận trước khi LLM nghĩ xong
            Assert.AreEqual(cancels + 1, _mind.Cancels, "LLM đang nghĩ chiến thuật: dừng cho đỡ tốn pin");
            Assert.IsFalse(_brain.Thinking);
            _mind.Held[_mind.Held.Count - 1](new MindReply { Plan = new BattlePlan { Tactic = "Muộn" } }, null);
            Assert.AreEqual(1, better, "hết trận rồi: không gọi nữa");
            Assert.AreNotEqual("Muộn", B.Plan.Tactic);
        }

        [Test]
        public void Interrupt_OnPause_NoPenalty_AsksAgain()
        {
            _brain.Mind = _mind;
            _brain.Update();
            Assert.IsTrue(_brain.Thinking);
            int sent = _mind.Requests.Count;
            _brain.Interrupt();   // ẩn app giữa chừng
            Assert.IsFalse(_brain.Thinking);
            Assert.AreEqual(1, _mind.Cancels);
            Assert.IsNull(_brain.LastError, "không tính là lỗi");
            _mind.Held[_mind.Held.Count - 1](new MindReply { Thoughts = { new BrainThought { Cue = 0, Text = "Muộn rồi" } } }, null);
            Assert.IsNull(_brain.TakeThought(MindCue.Idle), "trả lời của lần đã thôi: bỏ");
            _brain.Update();   // quay lại app: nhờ lại ngay, không phải chờ
            Assert.AreEqual(sent + 1, _mind.Requests.Count);
        }

        [Test]
        public void ThoughtCues_Interleaved_EveryCueEarly()
        {
            _brain.Mind = _mind;
            _brain.Update();
            MindRequest req = _mind.Requests[_mind.Requests.Count - 1];
            Assert.AreEqual((int)MindKind.Thoughts, req.Kind);
            // Phase 1: không xin câu cho nấu món / làm trò (đã gác) + thắng / thua (chưa có chỗ nói)
            // Phase 27: bé chưa chắc giờ quen nào của bạn thì chưa xin câu tự nhắc
            var skipped = new[] { (int)MindCue.Cooked, (int)MindCue.Trick, (int)MindCue.Win, (int)MindCue.Lose,
                                  (int)MindCue.RemindFeed, (int)MindCue.RemindBath, (int)MindCue.RemindPlay, (int)MindCue.RemindBed,
                                  (int)MindCue.RemindWalk };
            foreach (int c in skipped) Assert.IsFalse(req.Cues.Contains(c), "không xin câu cho lúc đã gác: " + (MindCue)c);
            int live = MindRules.CueCount - skipped.Length;
            var first = new HashSet<int>(req.Cues.GetRange(0, live));
            Assert.AreEqual(live, first.Count, "vòng đầu: mỗi lúc 1 câu");
            int idle = req.Cues.FindAll(c => c == (int)MindCue.Idle).Count;
            Assert.AreEqual(_brain.Config.CuePlan[(int)MindCue.Idle], idle, "lúc rảnh rỗi vẫn đủ số câu");
        }

        [Test]
        public void Chatter_UsesBrainLines_ButNeedsComeFirst()
        {
            var chat = new ChatterService(_f.Pets, _f.Health, new SeededRandom(9));
            foreach (NeedType t in new[] { NeedType.Satiety, NeedType.Hygiene, NeedType.Energy, NeedType.Mood }) _f.Pets.SetNeedForDebug(t, 90f);
            B.Thoughts.Add(new BrainThought { Cue = (int)MindCue.Idle, Text = "Hôm nay mình nghĩ về bạn" });
            B.Thoughts.Add(new BrainThought { Cue = (int)MindCue.Fed, Text = "Món này ngon nhất trần đời" });
            chat.BrainLine = c =>
            {
                MindCue? cue = BrainService.CueOf(c, false, 12);
                return cue.HasValue ? _brain.TakeThought(cue.Value) : null;
            };
            _f.Pets.SetNeedForDebug(NeedType.Satiety, 10f);
            PetLine hungry = chat.Say(ChatterCue.Idle).Value;
            Assert.IsFalse(hungry.Spoken, "đói: kêu đòi ăn trước, không nói chuyện vu vơ");
            Assert.AreEqual(VoiceMood.Ask, hungry.Mood);
            _f.Pets.SetNeedForDebug(NeedType.Satiety, 90f);
            Assert.AreEqual("Hôm nay con nghĩ về ba mẹ", chat.Say(ChatterCue.Idle)?.Text);
            Assert.AreEqual("Món này ngon nhất trần đời", chat.Say(ChatterCue.Fed)?.Text);
            PetLine none = chat.Say(ChatterCue.Idle).Value;
            Assert.IsFalse(none.Spoken, "hết câu nghĩ sẵn: bé chỉ kêu (không còn câu mẫu)");
            Assert.AreEqual(MindCue.Rain, BrainService.CueOf(ChatterCue.Idle, true, 12));
            Assert.AreEqual(MindCue.Night, BrainService.CueOf(ChatterCue.Idle, false, 22));
            Assert.AreEqual(MindCue.Morning, BrainService.CueOf(ChatterCue.Idle, false, 7));
            Assert.IsNull(BrainService.CueOf(ChatterCue.WishMade, false, 12));
        }
    }
}
