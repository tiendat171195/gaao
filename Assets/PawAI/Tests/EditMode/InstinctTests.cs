using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>
    /// Bộ não 2 lớp (Phase 22, GDD G40): trí nhớ tạm thời + phản xạ, cảm giác thích / ghét phai dần, thói quen hình thành từ lặp lại,
    /// nét riêng mỗi bé, LLM chỉ chọn tâm trạng (lỗi / không có thì luật tự chọn ngay), nhật ký kể bé thấy thế nào.
    /// </summary>
    public class InstinctTests
    {
        private GardenFixture _f;
        private InstinctService _in;
        private readonly List<PetLine> _said = new List<PetLine>();

        [SetUp]
        public void SetUp()
        {
            _f = new GardenFixture();
            _in = new InstinctService(_f.Pets, _f.Time, _f.Bus, _f.Layout, new SeededRandom(5), utc => utc) { Speak = s => _said.Add(s) };
            _in.Config.LineGapSeconds = 0f;
            _said.Clear();
            Full();
        }

        private RecallData R => _in.Recall;

        private void Full()
        {
            _f.Pets.SetNeedForDebug(NeedType.Satiety, 90f);
            _f.Pets.SetNeedForDebug(NeedType.Energy, 90f);
            _f.Pets.SetNeedForDebug(NeedType.Hygiene, 90f);
            _f.Pets.SetNeedForDebug(NeedType.Mood, 80f);
        }

        private void At(int day, int hour)
        {
            _f.Time.UtcNow = GardenFixture.T0.Date.AddDays(day).AddHours(hour);
        }

        // ------------------------------------------------------------------ nét riêng

        [Test]
        public void Quirks_SeededFromDna_StablePerPet_DifferBetweenPets()
        {
            Quirks a = RecallRules.Seed(1234, Personality.Calm), b = RecallRules.Seed(1234, Personality.Calm);
            Assert.AreEqual(a.Chronotype, b.Chronotype);
            Assert.AreEqual(a.WaterLove, b.WaterLove);
            int differ = 0;
            for (uint s = 1; s <= 20; s++)
            {
                Quirks o = RecallRules.Seed(s * 7919u, Personality.Calm);
                if (Math.Abs(o.WaterLove - a.WaterLove) > 0.1f || Math.Abs(o.Routine - a.Routine) > 0.1f) differ++;
            }
            Assert.Greater(differ, 10, "bé khác DNA thì nét riêng khác nhau");
            Assert.Greater(RecallRules.Seed(99, Personality.Shy).Wary, RecallRules.Seed(99, Personality.Fiery).Wary, "bé nhút nhát dè dặt hơn bé nóng tính");
            Assert.IsTrue(_in.Recall.Quirks.Set, "bé mới có nét riêng ngay");
        }

        [Test]
        public void Taste_EachPetHasOwnFavouriteAndDislikedFood()
        {
            bool liked = false, disliked = false;
            for (uint s = 1; s < 200; s++)
            {
                float t = RecallRules.Taste(s, "food:1");
                liked |= t > 0.45f;
                disliked |= t < -0.15f;
                Assert.AreEqual(t, RecallRules.Taste(s, "food:1"), "cùng bé cùng món: cùng vị");
            }
            Assert.IsTrue(liked && disliked, "có bé mê cà rốt, có bé chê");
        }

        // ------------------------------------------------------------------ trí nhớ tạm thời

        [Test]
        public void ShortTermMemory_FadesWithinMinutes_AndMergesBursts()
        {
            var r = new RecallData();
            DateTime t = GardenFixture.T0;
            RecallRules.Perceive(r, Stimulus.Petted, 0.5f, t);
            RecallRules.Perceive(r, Stimulus.Petted, 0.5f, t.AddSeconds(5));
            Assert.AreEqual(1, r.Recent.Count, "vuốt liền nhau: gộp 1 lần, mạnh hơn");
            float now = RecallRules.Activation(r, Stimulus.Petted, t.AddSeconds(5));
            float later = RecallRules.Activation(r, Stimulus.Petted, t.AddMinutes(4).AddSeconds(5));
            Assert.AreEqual(now / 2f, later, 0.05f, "sau 1 chu kỳ bán rã (4 phút) còn một nửa");
            Assert.Less(RecallRules.Activation(r, Stimulus.Petted, t.AddHours(1)), 0.01f, "1 tiếng sau gần như quên");
            RecallRules.Affect(r, t.AddSeconds(5), out float val, out _);
            Assert.Greater(val, 0f);
        }

        // ------------------------------------------------------------------ phản xạ

        [Test]
        public void PlayerArrives_PetComesToGreet_ThenLooksAtPlayer()
        {
            _f.Brain.Instinct = _in.Choose;
            _f.Brain.Sense = _in.Sense;
            Vector2 start = _f.Pos;
            _in.BeginVisit();
            _f.Simulate(1.5f);
            Assert.AreEqual(PetDrive.GreetPlayer, _in.LastDrive, "bạn vừa tới: bé ra đón trước mọi việc khác");
            Assert.Less(_f.Brain.Target.Y, start.Y, "đi về phía bạn (phía camera)");
            bool looked = false;
            for (int i = 0; i < 40 && !looked; i++)
            {
                _f.Simulate(0.25f);
                looked = _f.Brain.Lingering && _f.Brain.Activity == PetActivity.Reacting;
            }
            Assert.IsTrue(looked, "tới nơi: đứng lại nhìn bạn");
            Assert.IsTrue(_in.FeelingsOf(BrainRules.DayKey(_f.Time.UtcNow)).Exists(s => s.StartsWith("Bạn")), "nhật ký nhớ là bé ra đón bạn");
        }

        [Test]
        public void WokenByPlayer_PetSulksAway_AndRemembersItDislikesIt()
        {
            _f.Pets.SetNeedForDebug(NeedType.Energy, 50f);
            Assert.AreEqual(CareResult.Ok, _f.Care.Sleep());
            _f.Brain.Sense = _in.Sense;
            Vector2 pos = _f.Pos;
            _f.Brain.Update(0.1f, pos);
            Assert.AreEqual(PetTapResult.Nudged, _f.Brain.OnTapped());
            Assert.AreEqual(PetTapResult.Woke, _f.Brain.OnTapped());
            InstinctChoice c = _in.Choose(pos);
            Assert.IsNotNull(c);
            Assert.AreEqual(PetDrive.Sulk, c.Drive, "bị đánh thức: cáu, bỏ ra chỗ khác");
            Assert.Greater(c.Target.Value.Y, pos.Y, "đi xa khỏi bạn");
            Assert.AreEqual(IdleAct.Groom, c.Pose);
            Assert.Less(RecallRules.Affinity(R, "act:wake"), 0f);
            Assert.IsTrue(_said.Exists(l => !l.Spoken && l.Mood == VoiceMood.Grumble), "bị đánh thức: càu nhàu (tiếng kêu, không có câu mẫu)");
            Assert.IsTrue(_in.FeelingsOf(BrainRules.DayKey(_f.Time.UtcNow)).Exists(s => s.Contains("đánh thức")));
        }

        [Test]
        public void TooMuchPetting_ShyPetWalksOff_ClingyPetEnjoysIt()
        {
            _f.Pets.Brain.Traits[(int)TraitKind.Clingy] = 0.1f;
            R.Quirks.Social = 0.2f;
            for (int i = 0; i < 12; i++)
            {
                _f.Bus.Publish(new CareDone(CareKind.Pet, CareResult.Ok, null));
                _f.Time.Advance(TimeSpan.FromSeconds(1));
            }
            Assert.AreEqual(PetDrive.Sulk, _in.Choose(_f.Pos)?.Drive, "bé không bám người: vuốt mãi thì bỏ đi");

            var g = new GardenFixture(2);
            var clingy = new InstinctService(g.Pets, g.Time, g.Bus, g.Layout, new SeededRandom(5), utc => utc);
            g.Pets.Brain.Traits[(int)TraitKind.Clingy] = 0.95f;
            clingy.Recall.Quirks.Social = 0.9f;
            for (int i = 0; i < 12; i++)
            {
                g.Bus.Publish(new CareDone(CareKind.Pet, CareResult.Ok, null));
                g.Time.Advance(TimeSpan.FromSeconds(1));
            }
            Assert.AreNotEqual(PetDrive.Sulk, clingy.Choose(g.Pos)?.Drive ?? PetDrive.None, "bé bám người: thích được vuốt lâu");
            Assert.Greater(RecallRules.Affinity(clingy.Recall, "act:pet"), 0.3f);
        }

        // ------------------------------------------------------------------ thói quen

        [Test]
        public void FeedingSameTimeForDays_PetLearnsMealtime_AndWaitsAtFoodHut()
        {
            R.Quirks.Routine = 0.5f;
            for (int day = 0; day < 8; day++)
            {
                At(day, 18);
                Full();   // ngày nào cũng chăm (nhảy giờ không chăm thì bé ốm / bỏ đi)
                _f.Bus.Publish(new CareDone(CareKind.Feed, CareResult.Ok, null));   // bạn cho ăn lúc 6 giờ tối
            }
            float s = RecallRules.HabitStrength(R, HabitCue.Evening, PetDrive.WaitFood);
            Assert.GreaterOrEqual(s, RecallRules.HabitNoteAt, "8 tối liền cho ăn lúc 6 giờ: thành nếp");
            Assert.AreEqual(0f, RecallRules.HabitStrength(R, HabitCue.Dawn, PetDrive.WaitFood), "sáng sớm thì chưa");
            Assert.IsTrue(_f.Pets.Brain.Memories.Exists(m => m.Text.Contains("chòi ăn")), "bé tự biết mình có nếp này (LLM đọc được)");

            At(8, 18);
            Full();
            _f.Pets.SetNeedForDebug(NeedType.Satiety, 60f);
            _in.Recall.LastAttentionUtc = _f.Time.UtcNow;
            int waits = 0;
            for (int i = 0; i < 30; i++)
            {
                InstinctChoice c = _in.Choose(_f.Pos);
                if (c?.Drive == PetDrive.WaitFood)
                {
                    waits++;
                    GardenZone hut = _f.Layout.Get(ZoneType.FoodHut);
                    Assert.Less(Vector2.Distance(c.Target.Value, hut.UsePoint), 1.5f);
                    Assert.IsTrue(c.LookAtPlayer, "ngồi chờ ở chòi ăn nhìn bạn");
                    break;
                }
                _f.Time.Advance(TimeSpan.FromSeconds(20));
            }
            Assert.AreEqual(1, waits, "tới giờ ăn quen: bé ra chòi ăn ngóng");

            // sáng hôm sau cùng mức đói: không có nếp nên ít ngóng hơn hẳn
            var evening = RecallRules.Score(R, new DriveContext { Satiety = 60f, Energy = 90f, Hour = 18, SinceMealMin = -1, SinceBathMin = -1, SincePlayMin = -1 },
                                            _f.Pets.Brain.Traits.ToArray(), _f.Time.UtcNow);
            var morning = RecallRules.Score(R, new DriveContext { Satiety = 60f, Energy = 90f, Hour = 7, SinceMealMin = -1, SinceBathMin = -1, SincePlayMin = -1 },
                                            _f.Pets.Brain.Traits.ToArray(), _f.Time.UtcNow);
            Assert.Greater(Share(evening, PetDrive.WaitFood), Share(morning, PetDrive.WaitFood) * 2f);
        }

        private static float Share(List<DriveScore> list, PetDrive d)
        {
            float total = 0f, mine = 0f;
            foreach (DriveScore s in list)
            {
                total += s.Score;
                if (s.Drive == d) mine += s.Score;
            }
            return total > 0f ? mine / total : 0f;
        }

        [Test]
        public void Habits_RoutineLoversFormFasterAndForgetSlower()
        {
            var keen = new RecallData { Quirks = new Quirks { Set = true, Routine = 0.9f } };
            var loose = new RecallData { Quirks = new Quirks { Set = true, Routine = 0.1f } };
            DateTime t = GardenFixture.T0;
            for (int i = 0; i < 5; i++)
            {
                string day = BrainRules.DayKey(t.AddDays(i));
                RecallRules.Practice(keen, HabitCue.AfterMeal, PetDrive.Nap, t.AddDays(i), day);
                RecallRules.Practice(loose, HabitCue.AfterMeal, PetDrive.Nap, t.AddDays(i), day);
                RecallRules.Practice(keen, HabitCue.AfterMeal, PetDrive.Nap, t.AddDays(i).AddMinutes(2), day);   // dồn liền: không tính thêm
            }
            float k = RecallRules.HabitStrength(keen, HabitCue.AfterMeal, PetDrive.Nap), l = RecallRules.HabitStrength(loose, HabitCue.AfterMeal, PetDrive.Nap);
            Assert.Greater(k, l, "bé thích nếp quen thành thói quen nhanh hơn");
            Assert.AreEqual(5, RecallRules.HabitOf(keen, HabitCue.AfterMeal, PetDrive.Nap).Reps);

            keen.ConsolidatedDay = loose.ConsolidatedDay = BrainRules.DayKey(t.AddDays(4));
            string later = BrainRules.DayKey(t.AddDays(14));
            RecallRules.Consolidate(keen, later, t.AddDays(14));
            RecallRules.Consolidate(loose, later, t.AddDays(14));
            float k2 = RecallRules.HabitStrength(keen, HabitCue.AfterMeal, PetDrive.Nap), l2 = RecallRules.HabitStrength(loose, HabitCue.AfterMeal, PetDrive.Nap);
            Assert.Less(k2, k, "10 ngày bỏ: nếp nhạt đi");
            Assert.Greater(k2, l2, "bé thích nếp quen nhớ nếp lâu hơn");
        }

        // ------------------------------------------------------------------ trí nhớ dài hạn

        [Test]
        public void Bonds_LearnSlowlyOnceSettled_AndFadeUnlessStrong()
        {
            var r = new RecallData();
            DateTime t = GardenFixture.T0;
            string d0 = BrainRules.DayKey(t);
            for (int i = 0; i < 10; i++) RecallRules.Learn(r, "act:bath", -0.8f, d0);
            float afraid = RecallRules.Affinity(r, "act:bath");
            Assert.Less(afraid, -0.6f, "tắm nhiều lần mà sợ: nhớ là sợ tắm");
            RecallRules.Learn(r, "act:bath", 0.8f, d0);
            Assert.Less(RecallRules.Affinity(r, "act:bath"), -0.4f, "1 lần dễ chịu chưa xóa được 10 lần sợ");

            RecallRules.Learn(r, "food:2", 0.6f, d0);   // ăn đúng 1 lần
            r.ConsolidatedDay = d0;
            RecallRules.Consolidate(r, BrainRules.DayKey(t.AddDays(30)), t.AddDays(30));
            Assert.IsNull(RecallRules.Bond(r, "food:2"), "chuyện 1 lần, 30 ngày sau quên hẳn");
            Assert.Less(RecallRules.Affinity(r, "act:bath"), -0.1f, "nỗi sợ đã chắc thì nhớ lâu");
            Assert.Greater(RecallRules.Affinity(r, "act:bath"), afraid, "nhưng cũng nhạt dần");
        }

        [Test]
        public void StrongBond_BecomesMemoryForTheMind_AndDiaryFeeling()
        {
            R.Quirks.WaterLove = 0f;
            for (int i = 0; i < 6; i++)
            {
                _f.Time.Advance(TimeSpan.FromHours(3));
                _f.Bus.Publish(new CareDone(CareKind.Bathe, CareResult.Ok, null));
            }
            Assert.IsTrue(_f.Pets.Brain.Memories.Exists(m => m.Text == "Mình sợ tắm lắm"));
            string day = BrainRules.DayKey(_f.Time.UtcNow);
            List<string> feel = _in.FeelingsOf(day);
            Assert.IsTrue(feel.Exists(s => s.Contains("sợ nước")));
            string page = DiaryService.Compose(new DiaryDay { Baths = 1 }, "Kem", Personality.Shy, null, feel);
            StringAssert.Contains("sợ nước", page, "trang nhật ký luật viết cũng kể bé thấy sao");
        }

        [Test]
        public void LivedHabits_FeedElementScale_BathLoverAddsWater_FearfulDoesNot()
        {
            var lived = new Dictionary<AdultForm, float>();
            _in.Lived = (f, v) => lived[f] = (lived.TryGetValue(f, out float o) ? o : 0f) + v;
            R.Quirks.WaterLove = 1f;
            _f.Bus.Publish(new CareDone(CareKind.Bathe, CareResult.Ok, null));
            Assert.Greater(lived.TryGetValue(AdultForm.Water, out float w) ? w : 0f, 0f, "mê tắm: cộng điểm tập tính Nước");
            lived.Clear();
            R.Quirks.WaterLove = 0f;
            _f.Time.Advance(TimeSpan.FromHours(3));
            _f.Bus.Publish(new CareDone(CareKind.Bathe, CareResult.Ok, null));
            Assert.IsFalse(lived.ContainsKey(AdultForm.Water), "sợ nước: không cộng");
        }

        [Test]
        public void ElementDrives_HaveHabitLines()
        {
            foreach (PetDrive d in new[] { PetDrive.Prowl, PetDrive.Sunbathe, PetDrive.Spar, PetDrive.Patrol })
                Assert.IsNotNull(InstinctService.HabitLine(new OwnHabit { Cue = HabitCue.Evening, Drive = d }), d.ToString());
            Assert.AreEqual(AdultForm.Shadow, InstinctService.ElementOf(PetDrive.Prowl));
            Assert.AreEqual(AdultForm.None, InstinctService.ElementOf(PetDrive.Nap));
        }

        // ------------------------------------------------------------------ LLM chỉ chọn tâm trạng, không bao giờ phải chờ

        private BrainService Mind(FakeMind fake)
        {
            var brain = new BrainService(_f.Pets, _f.Time, _f.Bus, utc => utc) { Mind = fake };
            brain.PonderSource = _in.PonderRequest;
            brain.PonderDone = _in.PonderDone;
            _in.Speak = s => _said.Add(s);
            _in.MindAvailable = () => brain.MindReady;
            BrainData b = _f.Pets.Brain;
            b.Thoughts.Clear();
            for (int i = 0; i < 8; i++) b.Thoughts.Add(new BrainThought { Cue = 0, Text = "Hì" });
            b.ThoughtsUtc = _f.Time.UtcNow;   // câu nói còn mới: lượt này dành cho tâm trạng
            return brain;
        }

        [Test]
        public void NoMind_ReactiveLayerChoosesMindsetItself()
        {
            BrainService brain = Mind(new FakeMind { Available = false });
            brain.Update();
            Assert.IsNotNull(_in.Choose(_f.Pos) ?? new InstinctChoice(), "không chờ gì");
            Assert.IsNotNull(_in.CurrentMindset, "không có LLM: luật chọn tâm trạng ngay");
            Assert.IsFalse(_in.CurrentMindset.FromMind);
        }

        [Test]
        public void Mind_PicksMindset_PetSaysWhy_BoundedPerDay()
        {
            var fake = new FakeMind { Reply = r => r.Kind == (int)MindKind.Ponder ? new MindReply { Choice = 1, Reason = "Mình muốn nằm cạnh bạn một chút" } : null };
            BrainService brain = Mind(fake);
            brain.Update();
            MindRequest req = fake.Requests.Find(r => r.Kind == (int)MindKind.Ponder);
            Assert.IsNotNull(req, "đến lúc: hỏi LLM tâm trạng");
            Assert.IsTrue(MindRules.Valid(req, out string why), why);
            Assert.GreaterOrEqual(req.Options.Count, 2);
            Mindset m = _in.CurrentMindset;
            Assert.IsNotNull(m);
            Assert.IsTrue(m.FromMind);
            Assert.AreEqual(RecallRules.MindsetOption(m.Kind), req.Options[1], "đúng lựa chọn LLM chọn");
            Assert.IsTrue(_said.Exists(l => l.Text == "Mình muốn nằm cạnh bạn một chút"), "bé nói lý do bằng câu của LLM");

            int asked = 1;
            for (int i = 0; i < 40; i++)   // cả ngày hỏi tối đa PondersPerDay lần
            {
                _f.Time.Advance(TimeSpan.FromMinutes(20));
                BrainData b = _f.Pets.Brain;
                b.ThoughtsUtc = _f.Time.UtcNow;
                brain.Update();
                asked = fake.Requests.FindAll(r => r.Kind == (int)MindKind.Ponder).Count;
                if (BrainRules.DayKey(_f.Time.UtcNow) != BrainRules.DayKey(GardenFixture.T0)) break;
            }
            Assert.LessOrEqual(asked, _in.Config.PondersPerDay, "đỡ tốn pin: vài lần / ngày");
        }

        [Test]
        public void MindFails_FallsBackToRulesAtOnce()
        {
            var fake = new FakeMind { Reply = r => null };
            BrainService brain = Mind(fake);
            brain.Update();
            Assert.IsTrue(fake.Requests.Exists(r => r.Kind == (int)MindKind.Ponder));
            Assert.IsNotNull(_in.CurrentMindset, "LLM lỗi: luật chọn ngay, bé không đứng chờ");
            Assert.IsFalse(_in.CurrentMindset.FromMind);

            var slow = new FakeMind();   // giữ lại không trả lời
            var g = new GardenFixture(3);
            var inst = new InstinctService(g.Pets, g.Time, g.Bus, g.Layout, new SeededRandom(1), utc => utc);
            var b2 = new BrainService(g.Pets, g.Time, g.Bus, utc => utc) { Mind = slow, PonderSource = inst.PonderRequest, PonderDone = inst.PonderDone };
            g.Pets.Brain.Thoughts.Clear();
            for (int i = 0; i < 8; i++) g.Pets.Brain.Thoughts.Add(new BrainThought { Cue = 0, Text = "Hì" });
            g.Pets.Brain.ThoughtsUtc = g.Time.UtcNow;
            b2.Update();
            Assert.IsTrue(b2.Thinking);
            b2.Interrupt();   // ẩn app giữa chừng
            Assert.IsNotNull(inst.CurrentMindset, "hủy giữa chừng: vẫn có tâm trạng luật chọn");
        }

        [Test]
        public void MindsetBiasesWhatPetWantsToDo()
        {
            var ctx = new DriveContext { Satiety = 60f, Energy = 60f, Hour = 13, SinceMealMin = -1, SinceBathMin = -1, SincePlayMin = -1 };
            var r = new RecallData { Quirks = RecallRules.Seed(7, Personality.Calm) };
            DateTime t = GardenFixture.T0;
            r.Mindset = new Mindset { Kind = MindsetKind.Sleepy, UntilUtc = t.AddMinutes(30) };
            float sleepy = Share(RecallRules.Score(r, ctx, null, t), PetDrive.Nap);
            r.Mindset = new Mindset { Kind = MindsetKind.Curious, UntilUtc = t.AddMinutes(30) };
            float curious = Share(RecallRules.Score(r, ctx, null, t), PetDrive.Nap);
            Assert.Greater(sleepy, curious * 2f);
            Assert.AreEqual(PetDrive.None, RecallRules.Pick(new List<DriveScore>(), 0.5));
        }

        // ------------------------------------------------------------------ lưu + file cũ

        [Test]
        public void Recall_SavedWithPet_AndOldSavesStillLoad()
        {
            RecallRules.Practice(R, HabitCue.Evening, PetDrive.Nap, _f.Time.UtcNow, "2026-11-26");
            RecallRules.Learn(R, "player", 0.7f, "2026-11-26");
            _f.Pets.Save();
            var again = new GardenFixture(1, _f.Save, _f.Time);
            RecallData r2 = again.Pets.Brain.Recall;
            Assert.AreEqual(1, r2.Habits.Count);
            Assert.AreEqual(R.Quirks.WaterLove, r2.Quirks.WaterLove);
            Assert.Greater(RecallRules.Affinity(r2, "player"), 0.1f);

            var old = new BrainData { Recall = null };
            BrainRules.Fix(old);
            Assert.IsNotNull(old.Recall, "file trước Phase 22: có trí nhớ trống");
            old.Recall.Habits.Add(null);
            old.Recall.Bonds.Add(new Association { Key = "x", Affinity = 9f });
            BrainRules.Fix(old);
            Assert.AreEqual(0, old.Recall.Habits.Count);
            Assert.AreEqual(1f, old.Recall.Bonds[0].Affinity);
        }

        // ------------------------------------------------------------------ lời nhắc LLM

        [Test]
        public void Prompts_DiaryUsesPersonalityVoice_PonderUsesPickGrammar()
        {
            var pet = new MindPet { Name = "Kem", Personality = (int)Personality.Shy, Traits = new List<float> { 0.5f, 0.5f, 0.5f, 0.5f, 0.5f, 0.5f, 0.5f } };
            LlmCall diary = MindPrompts.Diary(new MindRequest { Pet = pet, Day = "2026-11-26", DayFacts = "Bị tắm... mình sợ nước muốn khóc luôn." });
            StringAssert.Contains("rụt rè", diary.User);
            StringAssert.Contains("thấy thế nào", diary.User);
            var req = new MindRequest { Kind = (int)MindKind.Ponder, Pet = pet, Options = new List<string> { "buồn ngủ", "đói bụng", "muốn chơi" }, DayFacts = "Vừa nãy: bị đánh thức." };
            LlmCall ponder = MindPrompts.Ponder(req);
            StringAssert.Contains("[1-3]", ponder.Grammar);
            StringAssert.Contains("bị đánh thức", ponder.User);
            Assert.AreEqual(1, MindPrompts.ParseIntent("Chọn: 2\nVì: Bụng Kem réo rồi nè", 3, "Kem", out string why));
            Assert.IsNotNull(why);
            Assert.IsFalse(MindRules.Valid(new MindRequest { Kind = (int)MindKind.Ponder, Pet = pet, Options = new List<string> { "a" } }, out _));
            Assert.IsNotNull(MindRules.Sanitize(new MindReply { Choice = 0, Reason = "ok" }, MindKind.Ponder));

            var llm = new FakeLlm { Answer = c => "Chọn: 3\nVì: Mình muốn chạy nhảy quá" };
            MindReply got = null;
            new LocalMindLink(llm).Think(req, (r, e) => got = r);
            Assert.IsNotNull(got, "LLM trên máy trả lời tâm trạng");
            Assert.AreEqual(2, got.Choice);
        }
    }
}
