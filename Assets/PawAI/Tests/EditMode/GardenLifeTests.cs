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
            Assert.AreEqual(0, farm.RollPests(5.0, () => 0.0), "vừa gieo: sâu chưa bò tới");
            f.Time.Advance(TimeSpan.FromHours(0.5));   // ẩm: 1 giờ lớn / 3 giờ = mầm
            Assert.AreEqual(PlotStage.Sprout, farm.Stage(0));
            Assert.AreEqual(0, farm.RollPests(1.0, () => 0.99), "xui thì không có");
            Assert.AreEqual(1, farm.RollPests(1.0, () => 0.0), "mầm nhú: sâu bò tới, luống trống thì không");
            Assert.IsTrue(farm.HasPest(0));
            Assert.AreEqual(0, farm.PestPlot);
            Assert.AreEqual(0, farm.RollPests(1.0, () => 0.0), "1 luống 1 con thôi");

            var clean = new GardenFixture();
            FarmService other = Farm(clean);
            other.Plant(0, CropKind.Carrot);
            clean.Time.Advance(TimeSpan.FromHours(0.5));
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
            var c = new GardenChores(farm, f.Pets) { InGarden = () => true, Roll = () => 0.99 };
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
            f.Time.Advance(TimeSpan.FromHours(0.5));
            c.Roll = () => 0.0;
            c.Tick(GardenChores.PestRollSeconds + 1f);   // sâu bò tới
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
    }
}
