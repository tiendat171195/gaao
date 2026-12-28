using System;
using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Garden.Scenery;
using PawAI.Pet;
using NVec3 = System.Numerics.Vector3;

namespace PawAI.Tests
{
    /// <summary>Bạn chạm luống = nhờ bé (Dat 28/12: "mọi thao tác nên để bé làm: từ gieo hạt, bắt sâu, tưới nước, thu hoạch"): vườn chỉ đổi khi bé làm tới.</summary>
    public class FarmOrderTests
    {
        private GardenFixture _f;
        private FarmService _farm;
        private int _watered;

        [SetUp]
        public void SetUp()
        {
            _f = new GardenFixture();
            _farm = new FarmService(_f.Pets, _f.Care, _f.Time, _f.Bus);
            _watered = 0;
            _f.Bus.Subscribe<CropWatered>(e => _watered++);
        }

        private void Grow(int plot)
        {
            _f.Pets.Farm.Plots[plot].GrownHours = _farm.Def(_farm.Plot(plot).Crop).GrowHours;
        }

        [Test]
        public void Sow_BedStaysEmptyUntilPetSows_ThenDry_ThenPetGoesForWater()
        {
            int seeds = _farm.Seeds(CropKind.Strawberry);
            Assert.IsTrue(_farm.Order(0, FarmJob.Sow, CropKind.Strawberry));
            Assert.IsFalse(_farm.Plot(0).Planted, "chọn hạt xong: bé còn đang chạy ra");
            Assert.AreEqual(seeds, _farm.Seeds(CropKind.Strawberry));
            FarmOrder o = _farm.NextOrder();
            Assert.AreEqual(FarmJob.Sow, o.Job);
            Assert.AreEqual(FarmResult.Ok, _farm.Do(o, out _));
            Assert.IsTrue(_farm.Plot(0).Planted);
            Assert.AreEqual(seeds - 1, _farm.Seeds(CropKind.Strawberry));
            Assert.IsFalse(_farm.IsWet(0), "gieo xong đất còn khô: không tự ướt nữa");
            o = _farm.NextOrder();
            Assert.AreEqual(FarmJob.Water, o.Job, "gieo xong bé đi múc nước");
            Assert.IsTrue(o.Auto);
            _farm.Do(o, out _);
            Assert.IsTrue(_farm.IsWet(0));
            Assert.AreEqual(0, _watered, "lần tưới lúc gieo là bé tự làm: không tính nhiệm vụ tưới");
            Assert.IsNull(_farm.NextOrder());
        }

        [Test]
        public void Seeds_WaitingInOrders_CannotBeSpentTwice()
        {
            int n = _farm.Seeds(CropKind.Pumpkin);
            Assert.AreEqual(1, n, "túi mở đầu có 1 hạt bí");
            Assert.IsTrue(_farm.Order(0, FarmJob.Sow, CropKind.Pumpkin));
            Assert.AreEqual(0, _farm.SeedsFree(CropKind.Pumpkin));
            Assert.IsFalse(_farm.Order(1, FarmJob.Sow, CropKind.Pumpkin));
        }

        [Test]
        public void EveryBed_EveryJob_GoesThroughThePet_AndCountsForMissions()
        {
            for (int i = 0; i < _farm.PlotCount; i++)
            {
                _farm.AddSeeds(CropKind.Carrot, 1);
                _farm.Plant(i, CropKind.Carrot, wet: false);
                Assert.AreEqual(FarmJob.Water, _farm.NeedOf(i), "luống " + (i + 1) + " khô");
                Assert.IsTrue(_farm.Order(i, FarmJob.Water));
                Assert.IsFalse(_farm.IsWet(i), "chưa ướt tới khi bé đổ nước");
                Assert.IsNull(_farm.NeedOf(i), "đã nhờ rồi: chạm lại thì xem thẻ");
                Assert.IsFalse(_farm.Order(i, FarmJob.Water), "không xếp hàng 2 lần");
            }
            for (int i = 0; i < _farm.PlotCount; i++)
            {
                FarmOrder o = _farm.NextOrder();
                Assert.AreEqual(i, o.Plot, "làm theo thứ tự bạn chạm");
                Assert.AreEqual(FarmResult.Ok, _farm.Do(o, out _));
            }
            Assert.AreEqual(_farm.PlotCount, _watered, "bạn nhờ bé tưới vẫn tính nhiệm vụ");
        }

        [Test]
        public void Bug_First_ThenRipe_ThenHarvestIntoBasket()
        {
            _farm.AddSeeds(CropKind.Carrot, 1);
            _farm.Plant(0, CropKind.Carrot, wet: false);
            _f.Pets.Farm.Plots[0].GrownHours = _farm.Def(CropKind.Carrot).GrowHours * 0.4f;
            Assert.IsTrue(_farm.AddPest(0));
            Assert.AreEqual(FarmJob.Bug, _farm.NeedOf(0), "có sâu thì bắt sâu trước");
            _farm.Order(0, FarmJob.Bug);
            Assert.IsTrue(_farm.HasPest(0), "sâu còn đó tới khi bé vồ trúng");
            Assert.AreEqual(FarmJob.Water, _farm.NeedOf(0), "chạm thêm: việc kế tiếp luống đang cần");
            Assert.AreEqual(FarmResult.Ok, _farm.Do(_farm.NextOrder(), out _));
            Assert.IsFalse(_farm.HasPest(0));
            Grow(0);
            Assert.AreEqual(FarmJob.Harvest, _farm.NeedOf(0));
            Assert.IsTrue(_farm.Order(0, FarmJob.Harvest));
            Assert.AreEqual(0, _farm.InBasket(CropKind.Carrot));
            Assert.AreEqual(FarmResult.Ok, _farm.Do(_farm.NextOrder(), out int got));
            Assert.AreEqual(_farm.Def(CropKind.Carrot).Yield, got);
            Assert.AreEqual(got, _farm.InBasket(CropKind.Carrot));
            Assert.IsFalse(_farm.Plot(0).Planted);
        }

        [Test]
        public void Orders_NoLongerNeeded_AreDropped()
        {
            _farm.Order(0, FarmJob.Sow, CropKind.Strawberry);
            _farm.Do(_farm.NextOrder(), out _);
            _farm.WaterAllUntil(_f.Time.UtcNow.AddHours(3), "mưa");
            Assert.IsNull(_farm.NextOrder(), "vừa gieo thì mưa: bé khỏi đi múc nước");
            Assert.IsFalse(_farm.HasOrder(0));
            Assert.IsTrue(_farm.Order(0, FarmJob.Water), "mưa mới ướt sơ: bạn nhờ thì bé vẫn tưới cho đẫm");
            _farm.WaterAllUntil(_f.Time.UtcNow.AddHours(8), "mưa");
            Assert.IsNull(_farm.NextOrder(), "đất đẫm rồi");
        }

        [Test]
        public void LeavingTheGarden_AwakePetFinishes_SleepingPetKeepsOrdersInTheSave()
        {
            _farm.Order(0, FarmJob.Sow, CropKind.Strawberry);
            _f.Pets.Current.IsSleeping = true;
            Assert.AreEqual(0, _farm.FinishOrders(), "bé đang ngủ: việc chờ bé dậy");
            _f.Pets.Save();
            var again = new GardenFixture(1, _f.Save, _f.Time);
            var farm = new FarmService(again.Pets, again.Care, again.Time, again.Bus);
            Assert.AreEqual(FarmJob.Sow, farm.NextOrder().Job, "tắt game mở lại: việc vẫn còn");
            again.Pets.Current.IsSleeping = false;
            Assert.AreEqual(2, farm.FinishOrders(), "gieo + tưới");
            Assert.IsTrue(farm.Plot(0).Planted && farm.IsWet(0));
            Assert.IsNull(farm.NextOrder());
        }

        [Test]
        public void SickPet_DoesNotWork_UntilWell()
        {
            _farm.Order(0, FarmJob.Sow, CropKind.Strawberry);
            _f.Pets.Current.Health.Stage = HealthStage.Sick;
            Assert.AreEqual(0, _farm.FinishOrders());
            Assert.IsNotNull(_farm.OrderAt(0, FarmJob.Sow));
        }

        [Test]
        public void PlayfulHabits_YieldToOrders_UrgentOnesDoNot()
        {
            foreach (HabitKind k in new[] { HabitKind.ChaseButterfly, HabitKind.Sunbathe, HabitKind.SandPlay, HabitKind.Zoomies }) Assert.IsTrue(HabitService.YieldsToOrder(k), k.ToString());
            foreach (HabitKind k in new[] { HabitKind.Toilet, HabitKind.Drink, HabitKind.WaterCrops, HabitKind.CatchBug, HabitKind.SowSeeds, HabitKind.HarvestCrops, HabitKind.BushDry }) Assert.IsFalse(HabitService.YieldsToOrder(k), k.ToString());
            var kinds = new HashSet<HabitKind>();
            foreach (FarmJob j in Enum.GetValues(typeof(FarmJob))) Assert.IsTrue(kinds.Add(HabitService.KindOf(j)));
        }

        // ------------------------------------------------------------------ con sâu mới

        [Test]
        public void Caterpillar_OneBody_FeetOnTheLeaf_InEveryPose()
        {
            MeshData m = CaterpillarGen.Build();
            Assert.Less(m.Pos.Count, 6000, "nhẹ: 3 con cùng lúc vẫn ổn trên điện thoại");
            var p = new List<NVec3>();
            var n = new List<NVec3>();
            foreach (float arch in new[] { 0f, 0.5f, 1f })
                foreach (float wave in new[] { 0f, 1.5f, 3f })
                {
                    CaterpillarGen.Pose(m.Pos, m.Nrm, arch, wave, 10f, p, n);
                    Assert.AreEqual(m.Pos.Count, p.Count);
                    float lo = 1f, hi = 0f, left = 1f, right = -1f;
                    for (int i = 0; i < p.Count; i++)
                    {
                        Assert.IsFalse(float.IsNaN(p[i].X + p[i].Y + p[i].Z + n[i].X + n[i].Y + n[i].Z));
                        Assert.AreEqual(1f, n[i].Length(), 0.02f);
                        lo = Math.Min(lo, p[i].Y);
                        hi = Math.Max(hi, p[i].Y);
                        left = Math.Min(left, p[i].X);
                        right = Math.Max(right, p[i].X);
                    }
                    Assert.AreEqual(0f, lo, 0.02f, "chân chạm đất");
                    Assert.Less(hi, 0.26f);
                    Assert.That(right - left, Is.InRange(0.2f, 0.5f));
                }
        }
    }
}
