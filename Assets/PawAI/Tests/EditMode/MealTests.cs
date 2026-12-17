using System;
using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Core.Audio;
using PawAI.Garden;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>
    /// Bữa ăn từ từ + menu + khát nước (Dat 16/12): bé ăn từng miếng theo tính háu ăn (ăn vội nhanh + vung vãi, từ tốn chậm + nghỉ nhai),
    /// mỗi món no / vui / khát khác nhau, khát lên theo giờ và sau món mặn, khát thì việc gấp là ra hồ uống, file lưu bản 15.
    /// </summary>
    public class MealTests
    {
        private static MealService Meals(GardenFixture f) => new MealService(f.Pets, f.Care, f.Time, f.Bus);

        private static void Greedy(GardenFixture f, float v)
        {
            BrainData b = f.Pets.Current.Brain;
            while (b.Traits.Count < BrainRules.TraitCount) b.Traits.Add(0.5f);
            b.Traits[(int)TraitKind.Greedy] = v;
        }

        // ------------------------------------------------------------------ cách ăn

        [Test]
        public void Style_FollowsGreed_PersonalityAndHunger()
        {
            var c = new MealConfig();
            Assert.AreEqual(EatManner.Gobble, MealRules.StyleOf(MealRules.Greed(0.9f, Personality.Calm, 80f, c), c), "rất háu ăn: ăn vội");
            Assert.AreEqual(EatManner.Dainty, MealRules.StyleOf(MealRules.Greed(0.4f, Personality.Shy, 80f, c), c), "nhút nhát, không háu: từ tốn");
            Assert.AreEqual(EatManner.Steady, MealRules.StyleOf(MealRules.Greed(0.5f, Personality.Curious, 80f, c), c));
            Assert.Greater(MealRules.Greed(0.5f, Personality.Fiery, 80f, c), MealRules.Greed(0.5f, Personality.Proud, 80f, c), "nóng nảy ăn vội hơn kiêu kỳ");
            Assert.Greater(MealRules.Greed(0.5f, Personality.Curious, 10f, c), MealRules.Greed(0.5f, Personality.Curious, 80f, c), "đói lả thì ăn vội hơn");
            Assert.AreEqual(EatManner.Gobble, MealRules.StyleOf(MealRules.Greed(0.5f, Personality.Fiery, 10f, c), c), "nóng nảy + đói lả: ngoạm lấy ngoạm để");
        }

        [Test]
        public void Plan_GobbleIsFastAndMessy_DaintyIsSlowWithPauses_PortionEndsAtZero()
        {
            var c = new MealConfig();
            foreach (FoodKind k in FoodBook.Tray)
            {
                FoodDef d = FoodBook.Of(k);
                MealPlan gob = MealRules.Plan(d, EatManner.Gobble, new Random(3), c);
                MealPlan mid = MealRules.Plan(d, EatManner.Steady, new Random(3), c);
                MealPlan dai = MealRules.Plan(d, EatManner.Dainty, new Random(3), c);
                Assert.Less(gob.TotalSeconds, mid.TotalSeconds, k + ": ăn vội nhanh hơn");
                Assert.Less(mid.TotalSeconds, dai.TotalSeconds, k + ": từ tốn chậm nhất");
                Assert.GreaterOrEqual(mid.TotalSeconds, 6f, k + ": bữa không còn ăn 1 phát là xong");
                Assert.Greater(gob.SpillTotal, mid.SpillTotal, k + ": ăn vội vung vãi");
                Assert.AreEqual(0, dai.SpillTotal, k + ": từ tốn không rơi vãi");
                Assert.IsTrue(gob.MessyFace && !dai.MessyFace);
                int pauses = 0;
                foreach (MealStep s in dai.Steps) if (s.Kind == MealStepKind.Pause) pauses++;
                Assert.GreaterOrEqual(pauses, 1, k + ": từ tốn ngừng nhai nhìn quanh");
                Assert.AreEqual(PetEmote.WashFace, dai.Steps[dai.Steps.Count - 1].Emote, "ăn xong từ tốn: rửa mặt");
                Assert.AreEqual(MealStepKind.Finish, gob.Steps[gob.Steps.Count - 1].Kind);
                foreach (MealPlan p in new[] { gob, mid, dai })
                {
                    float last = 1f;
                    for (float t = 0f; t <= p.TotalSeconds; t += 0.05f)
                    {
                        float now = p.PortionAt(t);
                        Assert.LessOrEqual(now, last + 1e-5f, k + " " + p.Style + ": phần món chỉ vơi dần");
                        last = now;
                    }
                    Assert.AreEqual(0f, p.PortionAt(p.TotalSeconds + 0.1f), 1e-4f, "ăn hết sạch");
                    Assert.AreEqual(1f, p.PortionAt(0f), 1e-4f, "lúc đầu còn đầy");
                    Assert.AreEqual(-1, p.StepAt(p.TotalSeconds + 0.01f));
                }
            }
        }

        [Test]
        public void Plan_MealsTakeTime_BitesAreReadable()
        {
            // Dat 16/12 tối: "tốc độ ăn nhanh quá" — bữa thường kéo dài cỡ nửa phút, mỗi miếng đủ lâu để thấy cúi, cắn, nhai.
            var c = new MealConfig();
            foreach (FoodKind k in FoodBook.Tray)
            {
                FoodDef d = FoodBook.Of(k);
                MealPlan gob = MealRules.Plan(d, EatManner.Gobble, new Random(5), c);
                MealPlan mid = MealRules.Plan(d, EatManner.Steady, new Random(5), c);
                Assert.GreaterOrEqual(mid.TotalSeconds, 18f, k + ": ăn bình thường không dưới ~18 giây (táo nhẹ nhất)");
                Assert.GreaterOrEqual(gob.TotalSeconds, 12f, k + ": ăn vội vẫn thấy được từng miếng");
                int pauses = 0;
                foreach (MealStep s in mid.Steps)
                {
                    if (s.Kind == MealStepKind.Bite) Assert.GreaterOrEqual(s.Seconds, 1.4f, k + ": một miếng đủ lâu để nhai");
                    if (s.Kind == MealStepKind.Pause) pauses++;
                }
                Assert.GreaterOrEqual(pauses, 1, k + ": ăn bình thường cũng có lúc ngừng nhai");
            }
        }

        [Test]
        public void Cues_FollowTheBiteRhythm_AndSoundLikeTheFood()
        {
            // tiếng ăn ăn nhập với miếng ăn: rắc rắc hạt khô, nhai mềm cá, liếm sữa từng nhịp, rơi đúng lúc hàm khép
            foreach (FoodKind k in FoodBook.Tray)
            foreach (PetEmote e in new[] { PetEmote.Crunch, PetEmote.Nibble, PetEmote.Gnaw, PetEmote.Lap, PetEmote.Gobble })
            {
                MealCue[] cues = MealCues.For(k, e);
                Assert.GreaterOrEqual(cues.Length, 3, k + " " + e + ": mỗi lượt nhai có vài tiếng");
                float last = 0f;
                foreach (MealCue q in cues)
                {
                    Assert.Greater(q.At, last, k + " " + e + ": tiếng xếp theo thời gian");
                    Assert.Less(q.At, 1f);
                    Assert.Greater(q.Gain, 0f);
                    last = q.At;
                }
            }
            bool Has(MealCue[] cues, SoundId id) { foreach (MealCue q in cues) if (q.Sound == id) return true; return false; }
            Assert.IsTrue(Has(MealCues.For(FoodKind.Kibble, PetEmote.Crunch), SoundId.ChewDry), "hạt khô: nhai giòn");
            Assert.IsTrue(Has(MealCues.For(FoodKind.Fish, PetEmote.Gnaw), SoundId.TearSoft), "cá: xé miếng mềm");
            Assert.IsFalse(Has(MealCues.For(FoodKind.Fish, PetEmote.Gnaw), SoundId.ChewDry), "cá không kêu rắc rắc");
            Assert.IsTrue(Has(MealCues.For(FoodKind.Milk, PetEmote.Lap), SoundId.LapOne), "sữa: liếm từng nhịp");
            Assert.AreEqual(0, MealCues.For(FoodKind.Kibble, PetEmote.WashFace).Length, "rửa mặt không có tiếng nhai");
        }

        [Test]
        public void Plan_EachFoodHasItsOwnWayOfEating()
        {
            var c = new MealConfig();
            PetEmote First(FoodKind k, EatManner s) => MealRules.Plan(FoodBook.Of(k), s, new Random(1), c).Steps[0].Emote;
            Assert.AreEqual(PetEmote.Crunch, First(FoodKind.Kibble, EatManner.Steady), "hạt: nhai rộp rộp");
            Assert.AreEqual(PetEmote.Gnaw, First(FoodKind.Fish, EatManner.Steady), "cá: nghiêng đầu gặm");
            Assert.AreEqual(PetEmote.Nibble, First(FoodKind.Apple, EatManner.Steady), "táo: cắn miếng nhỏ");
            Assert.AreEqual(PetEmote.Lap, First(FoodKind.Milk, EatManner.Steady), "sữa: liếm");
            Assert.AreEqual(PetEmote.Gobble, First(FoodKind.Fish, EatManner.Gobble), "ăn vội: rúc mặt ngoạm");
            Assert.AreEqual(PetEmote.Lap, First(FoodKind.Milk, EatManner.Gobble), "sữa thì vẫn phải liếm, chỉ nhanh hơn");
            var vessels = new HashSet<Vessel>();
            foreach (FoodKind k in FoodBook.Tray) vessels.Add(FoodBook.Of(k).Vessel);
            Assert.AreEqual(3, vessels.Count, "tô, đĩa, chén sữa");
            foreach (FoodKind k in FoodBook.Tray) Assert.IsTrue(PetEmotes.IsMeal(FoodBook.Of(k).Emote));
        }

        // ------------------------------------------------------------------ cho ăn theo món

        [Test]
        public void FeedTray_EachFoodDiffers_IllGetsPorridge_FullRefuses()
        {
            var f = new GardenFixture();
            MealService m = Meals(f);
            var done = new List<CareDone>();
            f.Bus.Subscribe<CareDone>(e => done.Add(e));
            f.Pets.SetNeedForDebug(NeedType.Satiety, 20f);
            f.Pets.SetNeedForDebug(NeedType.Mood, 50f);
            Assert.AreEqual(CareResult.Ok, m.FeedTray(FoodKind.Fish, out FoodKind served));
            Assert.AreEqual(FoodKind.Fish, served);
            Assert.AreEqual(20f + FoodBook.Of(FoodKind.Fish).Satiety, f.Pets.Current.Needs.Satiety, 0.5f);
            Assert.AreEqual(50f + FoodBook.Of(FoodKind.Fish).Mood, f.Pets.Current.Needs.Mood, 0.5f, "cá: bé vui nhiều");
            Assert.AreEqual(CareKind.Feed, done[done.Count - 1].Kind, "vẫn tính 1 lần cho ăn (nhiệm vụ, điểm chăm sóc)");
            Assert.AreEqual(1, m.Count(FoodKind.Fish));
            Assert.AreEqual((int)FoodKind.Fish, m.Data.LastFood);

            f.Pets.SetNeedForDebug(NeedType.Satiety, 95f);
            Assert.AreEqual(CareResult.Refused, m.FeedTray(FoodKind.Milk, out _), "no căng: không ăn");
            Assert.AreEqual("bé no rồi", m.WhyNot());

            f.Pets.SetNeedForDebug(NeedType.Satiety, 30f);
            f.Pets.Current.Health.Stage = HealthStage.Sick;
            Assert.AreEqual(FoodKind.Porridge, m.TrayFood(FoodKind.Fish), "bé ốm: khay chỉ có cháo");
            Assert.AreEqual(CareResult.Ok, m.FeedTray(FoodKind.Fish, out served));
            Assert.AreEqual(FoodKind.Porridge, served);
            Assert.AreEqual("cháo", done[done.Count - 1].Reason, "cháo là 1 việc chăm kỹ");
        }

        [Test]
        public void GobbleEater_GetsAMessyFace()
        {
            var f = new GardenFixture();
            MealService m = Meals(f);
            f.Pets.SetNeedForDebug(NeedType.Hygiene, 80f);
            m.StyleOverride = EatManner.Gobble;
            m.Ate(FoodKind.Kibble);
            Assert.Less(f.Pets.Current.Needs.Hygiene, 80f, "ăn vung vãi: lấm lem mặt mũi");
            f.Pets.SetNeedForDebug(NeedType.Hygiene, 80f);
            m.StyleOverride = EatManner.Dainty;
            m.Ate(FoodKind.Kibble);
            Assert.AreEqual(80f, f.Pets.Current.Needs.Hygiene, 0.01f, "ăn từ tốn: sạch sẽ");
        }

        [Test]
        public void Style_ComesFromThePetsBrain()
        {
            var f = new GardenFixture();
            MealService m = Meals(f);
            f.Pets.SetNeedForDebug(NeedType.Satiety, 80f);
            Greedy(f, 0.98f);
            Assert.AreEqual(EatManner.Gobble, m.Style, "não học được bé háu ăn");
            Greedy(f, 0.05f);
            Assert.AreEqual(EatManner.Dainty, m.Style);
        }

        // ------------------------------------------------------------------ khát nước

        [Test]
        public void Thirst_RisesWithTime_SlowerAsleep_FasterInSun_CappedOffline()
        {
            var f = new GardenFixture();
            MealService m = Meals(f);
            Assert.AreEqual(0f, m.Thirst, 1e-4f, "bé mới: chưa khát");
            f.Time.Advance(TimeSpan.FromHours(m.Config.ThirstHours * 0.5));
            Assert.AreEqual(0.5f, m.Thirst, 0.02f);
            Assert.IsFalse(m.Thirsty);
            f.Time.Advance(TimeSpan.FromHours(m.Config.ThirstHours * 0.3));
            Assert.IsTrue(m.Thirsty, "khát tới ngưỡng: ra hồ uống");

            var g = new GardenFixture();
            MealService s = Meals(g);
            g.Pets.Current.IsSleeping = true;
            Assert.IsNotNull(s.Data);
            g.Time.Advance(TimeSpan.FromHours(s.Config.ThirstHours));
            Assert.Less(s.Thirst, 0.4f, "ngủ thì khát chậm");
            Assert.Greater(s.Thirst, 0.2f);
            Assert.IsFalse(s.Thirsty, "đang ngủ: không đi uống");

            var h = new GardenFixture();
            MealService hot = Meals(h);
            hot.Heat = () => 1f;
            Assert.IsNotNull(hot.Data);
            h.Time.Advance(TimeSpan.FromHours(hot.Config.ThirstHours * 0.5));
            Assert.Greater(hot.Thirst, 0.7f, "nắng gắt khát nhanh");

            var k = new GardenFixture();
            MealService away = Meals(k);
            k.Pets.SetNeedForDebug(NeedType.Mood, 90f);
            Assert.IsNotNull(away.Data);
            k.Time.Advance(TimeSpan.FromDays(5));
            Assert.AreEqual(1f, away.Thirst, 1e-4f);
            Assert.GreaterOrEqual(k.Pets.Current.Needs.Mood, away.Config.FloorMood - 0.01f, "khát lâu chỉ kém vui, không kéo dưới mức sàn");
        }

        [Test]
        public void SaltyFoodMakesThirsty_MilkQuenches_DrinkingAtPondResets()
        {
            var f = new GardenFixture();
            MealService m = Meals(f);
            m.Ate(FoodKind.Kibble);
            m.Ate(FoodKind.Fish);
            Assert.Greater(m.Thirst, 0.45f, "ăn hạt + cá: khát");
            m.Ate(FoodKind.Milk);
            Assert.Less(m.Thirst, 0.1f, "uống sữa: hết khát");
            m.DebugThirst(0.9f);
            var drank = new List<PondDrank>();
            f.Bus.Subscribe<PondDrank>(e => drank.Add(e));
            f.Pets.SetNeedForDebug(NeedType.Mood, 50f);
            m.Drank();
            Assert.AreEqual(0f, m.Thirst, 1e-4f);
            Assert.Greater(f.Pets.Current.Needs.Mood, 50f, "uống đã: vui thêm");
            Assert.AreEqual(1, m.Data.PondDrinks);
            Assert.AreEqual(0.9f, drank[0].ThirstBefore, 1e-4f);
        }

        [Test]
        public void Chores_ThirstyPetGoesToDrink_AfterToilet_WithGap()
        {
            var f = new GardenFixture();
            var c = new GardenChores(null, f.Pets);
            bool toilet = true, thirsty = true;
            c.NeedsToilet = () => toilet;
            c.NeedsDrink = () => thirsty;
            Assert.AreEqual(HabitKind.Toilet, c.Next(), "vệ sinh vẫn gấp nhất");
            toilet = false;
            Assert.AreEqual(HabitKind.Drink, c.Next(), "khát: ra hồ uống");
            Assert.AreEqual(HabitKind.None, c.Next(), "vừa nhận việc: chờ giãn cách (bị gọi đi giữa chừng thì lát nữa đi lại)");
            c.Tick(c.Config.DrinkGapSeconds + 1f);
            Assert.AreEqual(HabitKind.Drink, c.Next());
            thirsty = false;
            c.Tick(c.Config.DrinkGapSeconds + 1f);
            Assert.AreEqual(HabitKind.None, c.Next());
            var h = new HabitService(f.Pets) { Chore = () => HabitKind.Drink };
            HabitPlan p = h.Pick(0.99, 0.99, 0.5);
            Assert.AreEqual(HabitKind.Drink, p.Kind, "khát là đi luôn, không chờ lượt tập tính");
        }

        // ------------------------------------------------------------------ file lưu

        [Test]
        public void Save_V15_KeepsMeals_OldFileStartsNotThirsty()
        {
            Assert.AreEqual(15, GameSave.CurrentVersion);
            var f = new GardenFixture();
            MealService m = Meals(f);
            m.Ate(FoodKind.Fish);
            m.DebugThirst(0.6f);
            f.Pets.Save();
            var again = new GardenFixture(save: f.Save, time: f.Time);
            MealService m2 = Meals(again);
            Assert.AreEqual(1, m2.Count(FoodKind.Fish));
            Assert.AreEqual(0.6f, m2.Thirst, 0.01f);

            again.Pets.Current.Meals = null;   // như file bản 14
            again.Pets.Save();
            var old = new GardenFixture(save: again.Save, time: again.Time);
            MealService m3 = Meals(old);
            Assert.AreEqual(0f, m3.Thirst, 1e-4f);
            Assert.AreEqual(FoodBook.Count, m3.Data.Counts.Count);
        }

        [Test]
        public void EatingLooksSlower_OneUnhurriedCyclePerBite_MealLengthUnchanged()
        {
            // 17/12 (Dat): "giảm tốc độ ăn của bé lại (hình ảnh) chứ không phải tăng số giây duration thời lượng ăn"
            var c = new MealConfig();
            foreach (FoodKind k in FoodBook.Tray)
            foreach (EatManner m in new[] { EatManner.Gobble, EatManner.Steady, EatManner.Dainty })
            {
                FoodDef d = FoodBook.Of(k);
                MealPlan plan = MealRules.Plan(d, m, new Random(9), c);
                float sum = 0f;
                foreach (MealStep s in plan.Steps)
                {
                    sum += s.Seconds;
                    if (s.Kind != MealStepKind.Bite) continue;
                    float len = MealCues.CycleSeconds(s.Emote, s.Seconds);
                    Assert.AreEqual(s.Seconds, len, 1e-4f, k + " " + m + ": 1 miếng = đúng 1 lượt cử chỉ, không lặp lượt ngắn");
                    int closes = 0;
                    foreach (MealCue q in MealCues.For(k, s.Emote)) if (q.Sound != SoundId.TearSoft) closes++;
                    float perSecond = closes / len;
                    Assert.LessOrEqual(perSecond, m == EatManner.Gobble ? 3.6f : 2.2f, k + " " + m + ": hàm nhai thong thả, nhìn rõ từng ngụm");
                }
                Assert.AreEqual(plan.TotalSeconds, sum, 1e-3f, "thời lượng bữa vẫn theo kế hoạch cũ");
            }
            Assert.AreEqual(PetEmotes.Seconds(PetEmote.Crunch), MealCues.CycleSeconds(PetEmote.Crunch, 0f), "không truyền độ dài: lượt chuẩn");

            // động tác thật kéo dài đúng số giây truyền vào
            SculptSpec spec = SpeciesSculpt.For(DnaGenerator.Random(new SeededRandom(21), 1, Species.Cat, 0), EvolutionStage.Adult, AdultForm.Fire);
            CreatureMotion cm = CreatureMotion.Create(spec, SpeciesCatalog.Get(Species.Cat), 3);
            cm.PlayEmote(PetEmote.Crunch, 4f);
            for (int i = 0; i < 210; i++) cm.Update(1f / 60f);
            Assert.AreEqual(PetEmote.Crunch, cm.CurrentEmote, "3,5 s: vẫn đang nhai (lượt 4 s)");
            for (int i = 0; i < 40; i++) cm.Update(1f / 60f);
            Assert.AreEqual(PetEmote.None, cm.CurrentEmote, "hết 4 s thì xong");
            cm.PlayEmote(PetEmote.Crunch);
            for (int i = 0; i < 140; i++) cm.Update(1f / 60f);
            Assert.AreEqual(PetEmote.None, cm.CurrentEmote, "gọi thường: độ dài chuẩn " + PetEmotes.Seconds(PetEmote.Crunch) + " s");
        }
    }
}
