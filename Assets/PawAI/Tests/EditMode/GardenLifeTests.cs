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
    }
}
