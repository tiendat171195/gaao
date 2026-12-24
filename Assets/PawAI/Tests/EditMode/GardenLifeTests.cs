using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Garden.Scenery;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>
    /// Làm lại vườn 16/12 (Dat): gió có đợt (cây ngả, lá xào xạc to dần rồi lặng), bụi cây bé chui vào trốn, việc bé tự làm trong vườn
    /// thành nếp quen trong bộ não (giờ nào hay làm việc gì) và nếp quen làm bé hay tự làm việc đó hơn.
    /// </summary>
    public class GardenLifeTests
    {
        // ------------------------------------------------------------------ gió

        [Test]
        public void Gust_Envelope_RisesHoldsFalls()
        {
            Assert.AreEqual(0f, WindGusts.Envelope(0f), 1e-4f);
            Assert.AreEqual(1f, WindGusts.Envelope(WindGusts.Rise + 0.5f), 1e-4f, "giữa đợt gió là mạnh nhất");
            Assert.AreEqual(0f, WindGusts.Envelope(WindGusts.Length + 0.1f), 1e-4f, "hết đợt là lặng");
            float prev = -1f;
            for (float t = 0f; t <= WindGusts.Rise; t += 0.1f)
            {
                float e = WindGusts.Envelope(t);
                Assert.GreaterOrEqual(e, prev - 1e-5f, "gió lên dần, không giật");
                prev = e;
            }
        }

        [Test]
        public void Gust_ComesSoonerInStorm_AndSwellsThenCalms()
        {
            Assert.Less(WindGusts.Gap(1f, 1f, 0.5), WindGusts.Gap(0f, 0f, 0.5), "bão: đợt gió dày hơn");
            var g = new WindGusts(1f);
            float peak = 0f;
            bool started = false;
            for (int i = 0; i < 200; i++)
            {
                g.Step(0.05f, 0.5f, 0.2f, 0.5);
                started |= g.Started;
                peak = Math.Max(peak, g.Swell);
            }
            Assert.IsTrue(started);
            Assert.Greater(peak, 0.5f, "đợt gió đủ mạnh để cây ngả rõ");
            for (int i = 0; i < 40; i++) g.Step(0.05f, 0.5f, 0.2f, 0.5);
            Assert.LessOrEqual(WindGusts.WindWith(1f, 1f), 1f);
            Assert.Greater(WindGusts.RustleVolume(0.3f, 1f, 1f), WindGusts.RustleVolume(0.3f, 0f, 1f), "đợt gió thì lá xào xạc to hơn");
            Assert.Greater(WindGusts.RustleVolume(0.3f, 0.5f, 1f), WindGusts.RustleVolume(0.3f, 0.5f, 0f), "gần cây nghe to hơn");
        }

        // ------------------------------------------------------------------ bụi trốn

        [Test]
        public void HideBushes_SpreadAroundGarden_InsideFence()
        {
            GardenLayout layout = GardenLayout.CreateDefault();
            SceneryPlan plan = SceneryPlan.Build(new GardenTerrain(layout));
            Assert.GreaterOrEqual(plan.HideBushes.Count, 5, "có đủ bụi để bé chọn chỗ trốn");
            for (int i = 0; i < plan.HideBushes.Count; i++)
            {
                BushSpot b = plan.HideBushes[i];
                Assert.That(b.Center.X, Is.InRange(layout.Min.X + 0.5f, layout.Max.X - 0.5f), "bụi " + i);
                Assert.That(b.Center.Y, Is.InRange(layout.Min.Y + 0.5f, layout.Max.Y - 0.5f), "bụi " + i);
                Assert.Greater(b.Radius, 0.3f);
                Assert.Less(b.Front.Y, b.Center.Y, "bé đứng phía trước bụi (phía máy quay) rồi mới chui vào");
                for (int j = 0; j < i; j++)
                    Assert.Greater(Vector2.Distance(b.Center, plan.HideBushes[j].Center), 2f, "các bụi không chồng lên nhau");
            }
        }

        [Test]
        public void HideBush_IsAPlayHabit_ForCatLikeSpecies()
        {
            CollectionAssert.Contains(HabitService.HabitsOf(Species.Cat), HabitKind.HideBush);
            Assert.IsTrue(HabitService.IsPlay(HabitKind.HideBush));
            CollectionAssert.DoesNotContain(HabitService.HabitsOf(Species.Snake), HabitKind.HideBush);
            var b = new BrainData { Traits = new List<float> { 0.5f, 0.5f, 0.5f, 0.5f, 0.5f, 0.5f, 0.5f } };
            Assert.Greater(HabitService.Weight(HabitKind.HideBush, b, 12f, true), HabitService.Weight(HabitKind.HideBush, b, 12f, false), "trời mưa bé hay chui bụi");
        }

        // ------------------------------------------------------------------ việc gấp + nếp quen

        [Test]
        public void Chore_ComesFirst_EvenRightAfterAnotherHabit()
        {
            var f = new GardenFixture(3);
            f.Pets.Current.Needs.Energy = 90f;
            f.Pets.Current.Needs.Satiety = 90f;
            HabitKind chore = HabitKind.None;
            var h = new HabitService(f.Pets) { Hour = () => 10f, Rainy = () => false, Chore = () => chore };
            Assert.IsNull(h.Pick(0.99, 0.99, 0.5), "chưa có việc, chưa tới giờ tập tính");
            chore = HabitKind.Toilet;
            HabitPlan p = h.Pick(0.99, 0.99, 0.5);
            Assert.IsNotNull(p);
            Assert.AreEqual(HabitKind.Toilet, p.Kind, "buồn đi vệ sinh là đi luôn");
        }

        [Test]
        public void Learned_HabitIsPickedMoreOften()
        {
            var b = new BrainData { Traits = new List<float> { 0.5f, 0.5f, 0.5f, 0.5f, 0.5f, 0.5f, 0.5f } };
            HabitKind[] cat = HabitService.HabitsOf(Species.Cat);
            int plain = 0, learned = 0;
            for (int i = 0; i < 400; i++)
            {
                double roll = (i + 0.5) / 400.0;
                if (HabitService.Choose(cat, b, 12f, false, HabitKind.None, roll) == HabitKind.HideBush) plain++;
                if (HabitService.Choose(cat, b, 12f, false, HabitKind.None, roll, k => k == HabitKind.HideBush ? 1f : 0f) == HabitKind.HideBush) learned++;
            }
            Assert.Greater(learned, plain * 2, "giờ này bé quen trốn bụi thì hay trốn hơn hẳn");
        }

        [Test]
        public void Deeds_BecomeHabits_InTheBrain()
        {
            var f = new GardenFixture();
            var inst = new InstinctService(f.Pets, f.Time, f.Bus, f.Layout, new SeededRandom(5), utc => utc);
            Assert.AreEqual(0f, inst.HabitPull(HabitKind.HideBush), 1e-4f);
            for (int day = 0; day < 6; day++)
            {
                f.Time.UtcNow = GardenFixture.T0.Date.AddDays(day).AddHours(16);
                f.Bus.Publish(new PetDeed(DeedKind.FoundInBush));
                f.Bus.Publish(new PetDeed(DeedKind.WaterCrops));
            }
            Assert.Greater(inst.HabitPull(HabitKind.HideBush), 0.2f, "chiều nào bạn cũng chơi trốn tìm: thành nếp");
            Assert.Greater(inst.HabitPull(HabitKind.WaterCrops), 0.2f, "chiều nào cũng tưới rau: thành nếp");
            Assert.AreEqual(inst.HabitPull(HabitKind.WaterCrops), inst.HabitPull(HabitKind.CatchBug), 1e-4f, "tưới rau và bắt sâu chung nếp chăm vườn");
            Assert.AreEqual(0f, inst.HabitPull(HabitKind.Zoomies), 1e-4f, "tập tính khác không có nếp");
            Assert.AreEqual(PetDrive.None, InstinctService.DriveOf(DeedKind.ToiletGrass), "đi bậy không thành nếp tốt");
            Assert.AreEqual(PetDrive.Toilet, InstinctService.DriveOf(DeedKind.ToiletSand));
        }

        // ------------------------------------------------------------------ vườn rau: sâu + việc bé tự làm

        private static FarmService Farm(GardenFixture f) => new FarmService(f.Pets, f.Care, f.Time, f.Bus, new TestWallet { Coins = 100 });

        [Test]
        public void Pests_OnlyOnSproutedCrops_SlowGrowth_CaughtOrHarvested()
        {
            var f = new GardenFixture();
            FarmService farm = Farm(f);
            farm.Plant(0, CropKind.Carrot);
            Assert.IsFalse(farm.CanGetPest(0), "vừa gieo: sâu chưa bò tới");
            f.Time.Advance(TimeSpan.FromHours(1.5));   // ẩm: 3 giờ lớn / 14 giờ = mầm
            Assert.AreEqual(PlotStage.Sprout, farm.Stage(0));
            Assert.IsFalse(farm.HasPest(0), "mầm vừa nhú: chưa tới lượt sâu");
            Assert.IsTrue(farm.AddPest(0));
            Assert.IsFalse(farm.AddPest(1), "luống trống thì không có sâu");
            Assert.IsTrue(farm.HasPest(0));
            Assert.AreEqual(0, farm.PestPlot);
            Assert.IsFalse(farm.AddPest(0), "1 luống 1 con thôi");

            var clean = new GardenFixture();
            FarmService other = Farm(clean);
            other.Plant(0, CropKind.Carrot);
            clean.Time.Advance(TimeSpan.FromHours(1.5));
            f.Time.Advance(TimeSpan.FromHours(1));
            clean.Time.Advance(TimeSpan.FromHours(1));
            Assert.Less(farm.Progress01(0), other.Progress01(0), "sâu gặm lá: cây lớn chậm hơn");
            Assert.Greater(farm.TimeToRipe(0).Value, other.TimeToRipe(0).Value, "chín muộn hơn");

            Assert.AreEqual(FarmResult.Ok, farm.CatchPest(0));
            Assert.IsFalse(farm.HasPest(0));
            Assert.AreEqual(-1, farm.PestPlot);
            Assert.AreEqual(FarmResult.Empty, farm.CatchPest(0), "không có sâu thì không bắt được");
        }

        [Test]
        public void DryPlot_FindsGrowingBedWithDrySoil()
        {
            var f = new GardenFixture();
            FarmService farm = Farm(f);
            Assert.AreEqual(-1, farm.DryPlot(), "chưa gieo: không có luống cần tưới");
            farm.AddSeeds(CropKind.Pumpkin, 1);
            farm.Plant(1, CropKind.Pumpkin);
            Assert.AreEqual(-1, farm.DryPlot(), "gieo xong là ẩm");
            f.Time.Advance(TimeSpan.FromHours(2.1));
            Assert.AreEqual(1, farm.DryPlot());
            Assert.AreEqual(1, farm.DryPlot(2), "tìm vòng từ luống sau");
            farm.Water(1);
            Assert.AreEqual(-1, farm.DryPlot());
        }

        private static (GardenFixture f, FarmService farm, GardenChores c) Chores()
        {
            var f = new GardenFixture();
            f.Pets.SetNeedForDebug(NeedType.Energy, 90f);
            f.Pets.SetNeedForDebug(NeedType.Satiety, 90f);
            FarmService farm = Farm(f);
            var c = new GardenChores(farm, f.Pets);
            return (f, farm, c);
        }

        [Test]
        public void Chores_WaterDryBeds_SoonerWhenLearned_NotInRain()
        {
            var (f, farm, c) = Chores();
            farm.AddSeeds(CropKind.Pumpkin, 1);
            farm.Plant(0, CropKind.Pumpkin);
            f.Time.Advance(TimeSpan.FromHours(2.1));   // đất khô
            c.Tick(10f);
            Assert.AreEqual(HabitKind.None, c.Next(), "luống mới khô: bé chưa để ý");
            float learned = 1f;
            c.Learned = k => k == HabitKind.WaterCrops ? learned : 0f;
            c.Tick(10f);
            Assert.AreEqual(HabitKind.WaterCrops, c.Next(), "bé quen tưới giờ này: ra tưới ngay");
            Assert.AreEqual(HabitKind.None, c.Next(), "vừa nhận việc: nghỉ giãn cách");

            var (f2, farm2, c2) = Chores();
            farm2.AddSeeds(CropKind.Pumpkin, 1);
            farm2.Plant(0, CropKind.Pumpkin);
            f2.Time.Advance(TimeSpan.FromHours(2.1));
            bool rain = true;
            c2.Raining = () => rain;
            c2.Tick(c2.Config.DryNoticeSeconds + 1f);
            Assert.AreEqual(HabitKind.None, c2.Next(), "trời mưa tưới hộ rồi");
            rain = false;
            Assert.AreEqual(HabitKind.WaterCrops, c2.Next(), "khô lâu rồi: bé chưa quen cũng tự để ý");
        }

        [Test]
        public void Chores_ToiletFirst_ThenBug_NothingWhenAsleepOrTired()
        {
            var (f, farm, c) = Chores();
            farm.Plant(0, CropKind.Carrot);
            f.Time.Advance(TimeSpan.FromHours(1.5));
            farm.AddPest(0);
            Assert.IsTrue(farm.HasPest(0));
            c.Tick(c.Config.BugNoticeSeconds + 1f);
            bool toilet = true;
            c.NeedsToilet = () => toilet;
            Assert.AreEqual(HabitKind.Toilet, c.Next(), "buồn đi vệ sinh là việc gấp nhất");
            toilet = false;
            f.Pets.SetNeedForDebug(NeedType.Energy, 5f);
            Assert.AreEqual(HabitKind.None, c.Next(), "mệt lả: không làm việc vườn");
            f.Pets.SetNeedForDebug(NeedType.Energy, 90f);
            Assert.AreEqual(HabitKind.CatchBug, c.Next(), "có sâu: bé ra bắt");
        }

        [Test]
        public void Chores_AskBug_GoesRightAfterCurrentTask()
        {
            var (f, farm, c) = Chores();
            farm.Plant(0, CropKind.Carrot);
            f.Time.Advance(TimeSpan.FromHours(1.5));
            farm.AddPest(0);
            c.Tick(1f);
            Assert.AreEqual(HabitKind.None, c.Next(), "sâu vừa tới: bé chưa để ý");
            c.AskBug();
            Assert.AreEqual(HabitKind.CatchBug, c.Next(), "bạn chỉ con sâu lúc bé bận: rảnh cái là ra bắt");
        }

        // ------------------------------------------------------------------ đi vệ sinh

        private static ToiletService Toilet(GardenFixture f) => new ToiletService(f.Pets, f.Time, f.Bus, null, utc => utc);

        [Test]
        public void Toilet_UrgeBuildsWhileAwake_SlowerAsleep_CappedOffline()
        {
            var f = new GardenFixture();
            ToiletService t = Toilet(f);
            Assert.IsNotNull(t.Data);
            Assert.IsFalse(t.Urgent);
            f.Time.Advance(TimeSpan.FromHours(t.Config.AwakeHours * 0.5));
            t.Update();
            Assert.AreEqual(0.5f, t.Data.Urge, 0.02f);
            f.Time.Advance(TimeSpan.FromHours(t.Config.AwakeHours * 0.6));
            Assert.IsTrue(t.Urgent, "thức đủ lâu: buồn đi");
            Assert.AreEqual(1f, t.Data.Urge, 1e-4f, "không dồn quá 1");

            var g = new GardenFixture();
            ToiletService s = Toilet(g);
            g.Pets.Current.IsSleeping = true;
            g.Time.Advance(TimeSpan.FromHours(s.Config.AwakeHours));
            s.Update();
            Assert.Less(s.Data.Urge, 0.5f, "ngủ thì buồn chậm");
            Assert.IsFalse(s.Urgent, "đang ngủ thì không đi");
        }

        [Test]
        public void Toilet_KittenGoesOnGrass_LearnsSandInAboutAWeek_CatsCover()
        {
            var f = new GardenFixture();
            ToiletService t = Toilet(f);
            var deeds = new List<DeedKind>();
            var done = new List<ToiletDone>();
            f.Bus.Subscribe<PetDeed>(d => deeds.Add(d.Kind));
            f.Bus.Subscribe<ToiletDone>(d => done.Add(d));
            Assert.AreEqual(0f, t.Learned, 1e-4f);
            Assert.IsFalse(t.ChooseSand(0.01), "mèo con chưa quen: đi bậy trên cỏ");
            ToiletMess m = t.Went(false, new Vector2(1f, 2f));
            Assert.IsNotNull(m);
            Assert.AreEqual(1, t.MessCount);
            Assert.AreEqual(DeedKind.ToiletGrass, deeds[deeds.Count - 1]);
            Assert.AreEqual(0f, t.Data.Urge, 1e-4f, "đi xong nhẹ người");

            t.Guide();
            Assert.IsTrue(t.ChooseSand(0.99), "bạn chỉ góc cát: bé ra góc cát");
            Assert.IsNull(t.Went(true, Vector2.Zero), "góc cát: không có bãi trên cỏ");
            Assert.IsFalse(t.Guided, "chỉ 1 lần");
            Assert.IsTrue(done[done.Count - 1].Sand);
            Assert.IsTrue(done[done.Count - 1].Covered, "mèo cào cát lấp lại");
            Assert.AreEqual(DeedKind.ToiletSand, deeds[deeds.Count - 1]);
            Assert.IsTrue(t.Rake(), "cào sạch góc cát");

            for (int day = 1; day <= 6; day++)   // mỗi ngày bạn chỉ bé ra góc cát 1 lần
            {
                f.Time.Advance(TimeSpan.FromDays(1));
                t.Guide();
                t.Went(true, Vector2.Zero);
                t.Rake();
            }
            Assert.GreaterOrEqual(t.Learned, 1f, "khoảng 1 tuần: quen hẳn");
            Assert.IsTrue(t.ChooseSand(0.99), "quen rồi: tự ra góc cát");
            Assert.IsTrue(ToiletService.Covers(Species.Cat));
            Assert.IsFalse(ToiletService.Covers(Species.Dog), "chó không cào lấp");
        }

        [Test]
        public void Toilet_DirtySandRefused_MessMakesPetDirtyButNeverSick()
        {
            var f = new GardenFixture();
            ToiletService t = Toilet(f);
            t.DebugSet(0f, 7);
            for (int i = 0; i < t.Config.RefuseDirt; i++) t.Went(true, Vector2.Zero);
            Assert.IsTrue(t.SandDirty);
            Assert.IsFalse(t.ChooseSand(0.0), "góc cát bẩn quá: bé chê, ra cỏ");
            Assert.IsTrue(t.Rake());
            Assert.IsTrue(t.ChooseSand(0.0));

            f.Pets.SetNeedForDebug(NeedType.Hygiene, 90f);
            f.Pets.SetNeedForDebug(NeedType.Mood, 90f);
            HealthStage before = f.Pets.Current.Health.Stage;
            t.Went(false, new Vector2(2f, 2f));
            f.Time.Advance(TimeSpan.FromHours(0.1));
            t.Update();
            Assert.IsFalse(t.Flies(t.Data.Mess[0]), "mới bậy: chưa có ruồi");
            for (int h = 0; h < 40; h++)
            {
                f.Time.Advance(TimeSpan.FromHours(1));
                t.Update();
            }
            Assert.IsTrue(t.Flies(t.Data.Mess[0]), "để lâu: có ruồi");
            Assert.Less(f.Pets.Current.Needs.Hygiene, 90f, "bé bẩn dần");
            Assert.GreaterOrEqual(f.Pets.Current.Needs.Hygiene, t.Config.FloorHygiene - 1e-3f, "không kéo xuống tới mức ốm");
            Assert.GreaterOrEqual(f.Pets.Current.Needs.Mood, t.Config.FloorMood - 1e-3f);
            Assert.AreEqual(before, f.Pets.Current.Health.Stage, "không dọn cũng không ốm");
            Assert.IsTrue(t.Clean(0));
            Assert.AreEqual(0, t.MessCount);
        }
    }
}
