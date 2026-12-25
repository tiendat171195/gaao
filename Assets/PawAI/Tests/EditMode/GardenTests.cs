using System;
using System.Numerics;
using NUnit.Framework;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Pet;

namespace PawAI.Tests
{
    public class GardenLayoutTests
    {
        [Test]
        public void SleepHut_PetLiesHeadToDoor_AndSlantedToCamera()
        {
            // 26/12: quay thẳng về camera thì chỉ thấy đầu bé, thân khuất sau đầu
            for (int deg = 0; deg < 360; deg += 10)
            {
                double cam = deg * Math.PI / 180.0;
                float lie = GardenSpots.BedLieYaw(new Vector2((float)Math.Sin(cam), (float)Math.Cos(cam)));
                Assert.That(lie, Is.InRange(65f, 115f), "đầu hướng ra cửa (+X), không chĩa vào vách, camera " + deg);
                double off = Math.Abs(deg - lie) % 360.0;
                Assert.Greater(Math.Min(off, 360.0 - off), 24.0, "không quay thẳng mặt vào camera, camera " + deg);
            }
            Assert.AreEqual(115f, GardenSpots.BedLieYaw(new Vector2(0f, -1f)), 0.1f, "góc máy mặc định: thấy cả mặt lẫn thân");
        }

        [Test]
        public void SleepHut_DoorFacesGardenLikeHouseDoor_AfterPropFitTurn()
        {
            // Dat 17/12 tối: "Chòi ngủ cũng bị ngược" — BedYaw -90 quên 180° bộ khớp đồ vật xoay thêm, cửa chòi quay vào hàng rào trái.
            // Khung bao Zone_Bed.fbx trong Unity (đo bằng Blender): rộng X 2,33 m, sâu Z 1,89 m, cao 2 m; mặt mở (thấy trọn đệm) ở -Z.
            PropFitResult fit = PropCatalog.Fit(PropCatalog.Get("Zone_Bed"), new Vector3(-1.166f, 0f, -0.943f), new Vector3(1.166f, 1.998f, 0.942f), 2900);
            Assert.AreEqual((int)GardenSpots.BedFitYaw, fit.Yaw, "bộ khớp xoay chòi 180° (FaceCamera), không xoay 90°");
            Vector2 door = GardenSpots.BedDoor;
            Assert.Greater(door.X, 0.99f, "cửa chòi nhìn +X ra giữa vườn, cùng hướng cửa nhà gỗ (HouseYaw 0)");
            Assert.AreEqual(0f, GardenSpots.HouseYaw, "nhà gỗ cửa +X");
            Vector2 toUse = GardenSpots.BedCushion - GardenSpots.BedCenter;
            Assert.Greater(Vector2.Dot(toUse, door), 1.1f, "chỗ bé đứng vào chòi ở trước cửa");
            Assert.Less(Math.Abs(toUse.Y), 0.2f, "chỗ đứng thẳng đệm");
            Assert.Greater(Vector2.Dot(GardenSpots.BedShelter - GardenSpots.BedCenter, door), 0.9f, "trú mưa dưới mái hiên phía cửa");
            GardenLayout l = GardenLayout.CreateDefault();
            Assert.IsTrue(l.Contains(GardenSpots.BedCenter + door * 2f, 0.3f), "trước cửa chòi là vườn, không phải hàng rào");
            Assert.IsFalse(l.Contains(GardenSpots.BedCenter - door * 2f, 0.3f), "lưng chòi quay ra hàng rào trái");
            Vector2 yawCheck = GardenSpots.YawDir(90f, new Vector2(0f, 1f));
            Assert.Greater(yawCheck.X, 0.99f, "xoay kiểu Unity: +90° đưa +Z sang +X");
        }

        [Test]
        public void DefaultLayout_PlacesZonesAsDesigned()
        {
            GardenLayout l = GardenLayout.CreateDefault();
            Assert.Less(l.Get(ZoneType.FoodHut).Center.X, -3f, "chòi ăn bên trái");
            Assert.Greater(l.Get(ZoneType.Pond).Center.X, 3f, "hồ tắm bên phải");
            Assert.Greater(l.Get(ZoneType.TrainingGround).Center.Y, 5f, "sân tập phía sau");
            // 16/12 (Dat): chòi ngủ ghép sát nhà gỗ ở góc trái, giữa vườn để trống làm bãi cỏ chơi
            GardenZone bed = l.Get(ZoneType.Bed), hut = l.Get(ZoneType.FoodHut);
            Assert.Less(bed.Center.X, -3f, "chòi ngủ ở góc nhà bên trái");
            Assert.Less(Vector2.Distance(bed.Center, hut.Center), bed.Radius + hut.Radius + 0.3f, "chòi ngủ sát nhà gỗ");
            // 17/12 (Dat): chòi ngủ bên hông nhà gỗ phía camera (không phải sau lưng), cửa chòi cùng hướng cửa nhà (+X)
            Assert.Less(bed.Center.Y, hut.Center.Y - 1.5f, "chòi ngủ bên hông nhà gỗ, phía camera");
            Assert.Greater(bed.UsePoint.X, bed.Center.X + 1f, "cửa chòi ngủ nhìn ra giữa vườn như cửa nhà gỗ");
            Assert.Greater(GardenSpots.FoodTray(hut).X, hut.Center.X + 1.6f, "khay ăn trước cửa nhà gỗ");
            Assert.AreEqual(ZoneType.None, l.ZoneAt(Vector2.Zero), "giữa vườn là bãi cỏ trống");
            GardenZone gate = l.Get(ZoneType.Adventure);
            Assert.IsTrue(gate.Center.X > 6f && gate.Center.Y < -8f, "cổng vườn (đi dạo + săn quái) ở góc phải phía trước");
            GardenZone farm = l.Get(ZoneType.Farm);
            Assert.IsTrue(farm.Center.X < -2f && farm.Center.Y > 2.5f, "vườn rau phía sau bên trái (17/12: cạnh góc cát)");
            GardenZone litter = l.Get(ZoneType.Litter);
            Assert.IsTrue(litter.Center.X < -6f && litter.Center.Y > 4f, "góc cát ở góc trái phía sau");
            Assert.Less(Vector2.Distance(litter.Center, farm.Center), litter.Radius + farm.Radius + 0.8f, "vườn rau sát góc cát");
            Assert.Less(GardenSpots.EggNest.Length(), 2f, "ổ trứng giữa vườn");
            Assert.Greater(Vector2.Distance(litter.Center, GardenSpots.FoodTray(hut)), 4f, "góc cát xa chỗ ăn");
            GardenZone m = l.Get(ZoneType.Memorial);
            Assert.IsTrue(Math.Abs(m.Center.X) > 6f && m.Center.Y > 9f, "tưởng niệm ở góc");
            foreach (GardenZone z in l.Zones) Assert.IsTrue(l.Contains(z.Center, 1f), z.Type + " phải nằm trong vườn");
            GardenZone shop = l.Get(ZoneType.Shop);
            Assert.Less(shop.Center.Y, l.PetSpawn.Y - 2f, "quầy hàng phía trước (gần camera)");
            foreach (GardenZone z in l.Zones)
                if (z != shop) Assert.Greater(Vector2.Distance(z.Center, shop.Center), z.Radius + shop.Radius, "quầy hàng không đè lên " + z.Type);
            Assert.AreEqual(ZoneType.None, l.ZoneAt(shop.UsePoint), "chỗ đứng trước quầy nằm ngoài khu quầy");
        }

        [Test]
        public void ZoneAt_AndClamp()
        {
            GardenLayout l = GardenLayout.CreateDefault();
            Assert.AreEqual(ZoneType.Pond, l.ZoneAt(l.Get(ZoneType.Pond).Center));
            Assert.AreEqual(ZoneType.None, l.ZoneAt(l.PetSpawn));
            Vector2 c = l.Clamp(new Vector2(999f, -999f), 1f);
            Assert.AreEqual(l.Max.X - 1f, c.X, 1e-4);
            Assert.AreEqual(l.Min.Y + 1f, c.Y, 1e-4);
        }
    }

    public class GestureTests
    {
        private PointerGestureClassifier New() => new PointerGestureClassifier(0.3f, 14f);

        [Test]
        public void QuickStillPress_IsTap()
        {
            PointerGestureClassifier g = New();
            g.Down(new Vector2(100, 100), 0.0, PointerTarget.Ground);
            Assert.IsNull(g.Move(new Vector2(105, 102), 0.05));
            GestureEvent? e = g.Up(new Vector2(105, 102), 0.12);
            Assert.IsTrue(e.HasValue);
            Assert.AreEqual(GestureKind.Tap, e.Value.Kind);
            Assert.AreEqual(PointerTarget.Ground, e.Value.Target);
        }

        [Test]
        public void MovingPastThreshold_StartsDrag_KeepsTarget_EndsDrag()
        {
            PointerGestureClassifier g = New();
            g.Down(new Vector2(0, 0), 0.0, PointerTarget.Pet);
            GestureEvent? s = g.Move(new Vector2(20, 0), 0.05);
            Assert.AreEqual(GestureKind.DragStart, s.Value.Kind);
            Assert.AreEqual(PointerTarget.Pet, s.Value.Target);
            Assert.AreEqual(new Vector2(0, 0), s.Value.StartPosition);
            Assert.AreEqual(GestureKind.DragMove, g.Move(new Vector2(60, 10), 0.2).Value.Kind);
            GestureEvent? end = g.Up(new Vector2(80, 10), 1.5);
            Assert.AreEqual(GestureKind.DragEnd, end.Value.Kind);
            Assert.IsFalse(g.IsDown);
        }

        [Test]
        public void LongStillPress_IsNothing()
        {
            PointerGestureClassifier g = New();
            g.Down(new Vector2(0, 0), 0.0, PointerTarget.Ground);
            Assert.IsNull(g.Up(new Vector2(2, 2), 1.0));
            Assert.IsNull(g.Up(new Vector2(2, 2), 1.1), "nhấc tay khi chưa chạm xuống: bỏ qua");
            Assert.IsNull(g.Move(new Vector2(50, 50), 1.2));
        }

        [Test]
        public void DoubleTap_QuickAndClose_Counts_SlowOrFar_DoesNot()
        {
            var d = new DoubleTapDetector(0.4f, 60f);
            Assert.IsFalse(d.Tap(new Vector2(100, 100), 0.0), "chạm đầu: chờ");
            Assert.IsTrue(d.Pending);
            Assert.IsTrue(d.Tap(new Vector2(120, 110), 0.25), "chạm lần 2 nhanh, gần: chạm 2 lần");
            Assert.IsFalse(d.Pending);
            Assert.IsFalse(d.Tap(new Vector2(100, 100), 1.0));
            Assert.IsFalse(d.Tap(new Vector2(100, 100), 1.6), "chậm quá: lại là chạm đầu");
            Assert.IsFalse(d.Tap(new Vector2(300, 100), 1.7), "xa quá: lại là chạm đầu");
            Assert.IsTrue(d.Tap(new Vector2(310, 100), 1.8));
            Assert.IsFalse(d.Tap(new Vector2(0, 0), 3.0));
            Assert.IsFalse(d.Expired(3.2));
            Assert.IsTrue(d.Expired(3.5), "quá giờ chờ: báo 1 lần");
            Assert.IsFalse(d.Expired(3.6));
        }

        [Test]
        public void DoubleTap_RadiusFollowsScreenDensity()
        {
            // điện thoại 420 dpi: 2 lần chạm lệch 110 px (~6,6 mm) vẫn là chạm 2 lần; máy tính 96 dpi giữ 60 px
            DoubleTapDetector phone = DoubleTapDetector.ForScreen(420f / 160f), pc = DoubleTapDetector.ForScreen(96f / 160f);
            Assert.IsFalse(phone.Tap(new Vector2(500, 900), 0.0));
            Assert.IsTrue(phone.WouldDouble(new Vector2(600, 945), 0.42), "xem trước, chưa ghi nhận");
            Assert.IsTrue(phone.Tap(new Vector2(600, 945), 0.42));
            Assert.IsFalse(phone.WouldDouble(new Vector2(600, 945), 0.5), "đã tính xong thì thôi chờ");
            Assert.IsFalse(pc.Tap(new Vector2(500, 900), 0.0));
            Assert.IsFalse(pc.Tap(new Vector2(600, 945), 0.3));
        }

        [Test]
        public void EggNest_OnOpenGrass_NotInsideHouseOrAnyZone()
        {
            GardenLayout l = GardenLayout.CreateDefault();
            Assert.AreEqual(ZoneType.None, l.ZoneAt(GardenSpots.EggNest), "ổ trứng nằm trên bãi cỏ, không trong khu nào");
            foreach (GardenZone z in l.Zones)
                Assert.Greater(Vector2.Distance(GardenSpots.EggNest, z.Center), z.Radius + 1f, "ổ trứng cách hẳn " + z.Type);
            Assert.Greater(Vector2.Distance(GardenSpots.EggNest, GardenSpots.BedCenter), 5f, "Dat 12/12: ổ trứng từng nằm trong nhà");
        }
    }

    internal sealed class GardenFixture
    {
        public static readonly DateTime T0 = new DateTime(2026, 11, 26, 8, 0, 0, DateTimeKind.Utc);
        public readonly ManualTimeProvider Time;

        /// <summary>File lưu (truyền cùng 1 file cho 2 fixture = tắt game rồi mở lại).</summary>
        public readonly InMemorySaveService Save;
        public readonly GardenConfig Cfg = new GardenConfig();
        public readonly GardenLayout Layout = GardenLayout.CreateDefault();
        public readonly PetService Pets;
        public readonly HealthService Health;
        public readonly EvolutionService Evo;
        public readonly EventBus Bus = new EventBus();
        public readonly CareActionService Care;
        public readonly PetBrain Brain;
        public Vector2 Pos;

        public GardenFixture(ulong seed = 1, InMemorySaveService save = null, ManualTimeProvider time = null)
        {
            EventBus bus = Bus;
            var gameCfg = GameConfig.CreateDefault();
            Time = time ?? new ManualTimeProvider(T0);
            Save = save ?? new InMemorySaveService(new NewtonsoftSerializer());
            Pets = new PetService(Time, new SeededRandom(seed), Save, bus, gameCfg);
            Pets.LoadOrCreate("Kem");
            Health = new HealthService(Pets, Time, gameCfg);
            Evo = new EvolutionService(Pets, Health, Time, bus, gameCfg);
            Care = new CareActionService(Pets, Health, Evo, Cfg, Time, bus);
            Brain = new PetBrain(Layout, Cfg, new SeededRandom(seed + 7), Pets, Care);
            Pos = Layout.PetSpawn;
        }

        /// <summary>Mô phỏng: thú đi thẳng tới đích của bộ não với tốc độ đi / chạy.</summary>
        public void Simulate(float seconds, float dt = 0.1f)
        {
            for (float t = 0; t < seconds; t += dt)
            {
                Brain.Update(dt, Pos);
                if (!Brain.IsMoving) continue;
                float speed = (Brain.Run ? Cfg.RunSpeed : Cfg.WalkSpeed) * Brain.SpeedFactor;
                Vector2 d = Brain.Target - Pos;
                float len = d.Length();
                Pos = len <= speed * dt ? Brain.Target : Pos + d / len * speed * dt;
            }
        }
    }

    public class CareActionTests
    {
        [Test]
        public void Feed_RaisesSatiety_AndRefusesWhenFull()
        {
            var f = new GardenFixture();
            float before = f.Pets.Current.Needs.Satiety;
            Assert.AreEqual(CareResult.Ok, f.Care.Feed());
            Assert.AreEqual(Math.Min(100f, before + f.Cfg.FeedSatiety), f.Pets.Current.Needs.Satiety, 0.01f);
            f.Pets.Care(NeedType.Satiety, 100f);
            Assert.AreEqual(CareResult.Refused, f.Care.Feed(), "no rồi thì lắc đầu");
        }

        [Test]
        public void Feed_RefusedWhileSleeping()
        {
            var f = new GardenFixture();
            Assert.AreEqual(CareResult.Ok, f.Care.Sleep());
            Assert.AreEqual(CareResult.Refused, f.Care.Feed());
        }

        [Test]
        public void Bathe_RaisesHygiene_AndWakes()
        {
            var f = new GardenFixture();
            f.Time.Advance(TimeSpan.FromHours(10));
            f.Care.Sleep();
            float before = f.Pets.Current.Needs.Hygiene;
            f.Care.Bathe();
            Assert.Greater(f.Pets.Current.Needs.Hygiene, before);
            Assert.IsFalse(f.Pets.Current.IsSleeping);
        }

        [Test]
        public void Pet_AddsMood_OnlyOncePerCooldown()
        {
            var f = new GardenFixture();
            f.Time.Advance(TimeSpan.FromHours(4));
            f.Pets.Tick();
            float before = f.Pets.Current.Needs.Mood;
            f.Care.Pet();
            f.Care.Pet();
            f.Care.Pet();
            Assert.AreEqual(before + f.Cfg.PetMood, f.Pets.Current.Needs.Mood, 0.01f);
            f.Time.Advance(TimeSpan.FromSeconds(f.Cfg.PetMoodCooldownSeconds + 1));
            f.Care.Pet();
            Assert.Greater(f.Pets.Current.Needs.Mood, before + f.Cfg.PetMood);
        }

        [Test]
        public void Sleep_RefusedWhenEnergyHigh()
        {
            var f = new GardenFixture();
            f.Pets.Care(NeedType.Energy, 100f);
            Assert.AreEqual(CareResult.Refused, f.Care.Sleep());
            Assert.IsFalse(f.Pets.Current.IsSleeping);
        }
    }

    public class PetBrainTests
    {
        [Test]
        public void Idle_ThenWanders_InsideGarden_OutsideZones()
        {
            var f = new GardenFixture();
            bool wandered = false;
            for (int i = 0; i < 300 && !wandered; i++)
            {
                f.Simulate(0.1f);
                if (f.Brain.Activity == PetActivity.Wander)
                {
                    wandered = true;
                    Assert.IsTrue(f.Layout.Contains(f.Brain.Target, 0.9f));
                    Assert.AreEqual(ZoneType.None, f.Layout.ZoneAt(f.Brain.Target));
                }
            }
            Assert.IsTrue(wandered);
        }

        [Test]
        public void TapGround_RunsThere_ThenWaitsForPlayer()
        {
            var f = new GardenFixture();
            var dest = new Vector2(3f, 4f);
            f.Brain.CommandMoveTo(dest, f.Pos);
            Assert.AreEqual(PetActivity.MoveTo, f.Brain.Activity);
            Assert.IsTrue(f.Brain.Run);
            f.Simulate(5f);
            Assert.Less(Vector2.Distance(f.Pos, dest), f.Cfg.ArriveDistance + 0.01f);
            Assert.AreEqual(PetActivity.Idle, f.Brain.Activity);
            f.Simulate(3f);
            Assert.AreEqual(PetActivity.Idle, f.Brain.Activity, "vừa nghe lệnh xong: chưa tự đi lang thang ngay");
        }

        [Test]
        public void Sleepy_LiesDownInTheGarden_NotInTheHut()
        {
            var f = new GardenFixture();
            f.Pets.Current.Needs.Energy = 10f;
            f.Simulate(20f);
            Assert.AreEqual(PetActivity.Sleeping, f.Brain.Activity);
            Assert.IsTrue(f.Pets.Current.IsSleeping);
            Assert.AreEqual(SleepPlace.Grass, f.Brain.SleepingAt, "25/12 (Dat): tự ngủ ngoài vườn, không cần vào chòi");
            Assert.Greater(Vector2.Distance(f.Pos, f.Layout.Get(ZoneType.Bed).UsePoint), 2f);
        }

        [Test]
        public void Hungry_GoesToFoodHut()
        {
            var f = new GardenFixture();
            f.Pets.Current.Needs.Satiety = 10f;
            f.Simulate(2f);
            Assert.AreEqual(PetActivity.GoingToZone, f.Brain.Activity);
            Assert.AreEqual(ZoneType.FoodHut, f.Brain.ZoneGoal);
            Assert.AreEqual(f.Layout.Get(ZoneType.FoodHut).UsePoint, f.Brain.Target);
        }

        [Test]
        public void LeadAndDropIntoPond_Bathes()
        {
            var f = new GardenFixture();
            f.Time.Advance(TimeSpan.FromHours(12));
            f.Pets.Tick();
            float before = f.Pets.Current.Needs.Hygiene;
            Vector2 pond = f.Layout.Get(ZoneType.Pond).Center;
            f.Brain.BeginLead(f.Pos);
            f.Brain.Lead(pond);
            f.Simulate(1f);
            f.Brain.EndLead(pond, f.Pos);
            Assert.AreEqual(PetActivity.GoingToZone, f.Brain.Activity);
            f.Simulate(8f);
            Assert.Greater(f.Pets.Current.Needs.Hygiene, before, "đã tắm");
        }

        [Test]
        public void DoubleTapPond_PetGoesAndBathes_NoDragNeeded()
        {
            var f = new GardenFixture();
            f.Time.Advance(TimeSpan.FromHours(12));
            f.Pets.Tick();
            float before = f.Pets.Current.Needs.Hygiene;
            Vector2 pond = f.Layout.Get(ZoneType.Pond).Center;
            Assert.IsTrue(f.Brain.CommandGoTo(pond, f.Pos, out ZoneType zone));
            Assert.AreEqual(ZoneType.Pond, zone);
            Assert.AreEqual(PetActivity.GoingToZone, f.Brain.Activity);
            f.Simulate(10f);
            Assert.Greater(f.Pets.Current.Needs.Hygiene, before, "đã tắm");
        }

        [Test]
        public void DoubleTapZones_MapToActions_GrassJustWalks_AsleepIgnores()
        {
            var f = new GardenFixture();
            Assert.AreEqual(ZoneType.Bed, f.Brain.ZoneAtTap(f.Layout.Get(ZoneType.Bed).Center));
            Assert.AreEqual(ZoneType.FoodHut, f.Brain.ZoneAtTap(f.Layout.Get(ZoneType.FoodHut).Center));
            Vector2 grass = new Vector2(3f, 4f);
            Assert.AreEqual(ZoneType.None, f.Brain.ZoneAtTap(grass));
            Assert.IsTrue(f.Brain.CommandGoTo(grass, f.Pos, out ZoneType z));
            Assert.AreEqual(ZoneType.None, z);
            Assert.AreEqual(PetActivity.MoveTo, f.Brain.Activity);
            Assert.IsTrue(f.Brain.CommandGoTo(f.Layout.Get(ZoneType.Bed).Center, f.Pos, out z), "chạm 2 lần lúc đang chạy: đổi sang vào ổ");
            Assert.AreEqual(ZoneType.Bed, f.Brain.ZoneGoal);
            f.Care.Sleep();
            f.Simulate(0.2f);
            Assert.IsFalse(f.Brain.CommandGoTo(grass, f.Pos, out z), "bé đang ngủ: không nghe");
        }

        [Test]
        public void TapWhileSleeping_FirstNudges_SecondWakes_TapAwake_Reacts()
        {
            var f = new GardenFixture();
            f.Care.Sleep();
            f.Simulate(0.2f);
            Assert.AreEqual(PetActivity.Sleeping, f.Brain.Activity);
            Assert.AreEqual(PetTapResult.Nudged, f.Brain.OnTapped(), "chạm 1 lần: bé chỉ cựa mình");
            Assert.IsTrue(f.Pets.Current.IsSleeping, "chạm nhầm không làm bé thức");
            Assert.AreEqual(PetTapResult.Woke, f.Brain.OnTapped(), "chạm thêm ngay sau đó: bé dậy");
            Assert.IsFalse(f.Pets.Current.IsSleeping);
            Assert.AreEqual(WakeReason.Player, f.Brain.LastWake);
            Assert.AreEqual(PetTapResult.Reacted, f.Brain.OnTapped());
            Assert.AreEqual(PetActivity.Reacting, f.Brain.Activity);
            f.Simulate(f.Cfg.ReactSeconds + 0.2f);
            Assert.AreEqual(PetActivity.Idle, f.Brain.Activity);
        }

        [Test]
        public void SleepingPet_NudgeWearsOff_TwoSlowTapsDoNotWake()
        {
            var f = new GardenFixture();
            f.Care.Sleep();
            f.Simulate(0.2f);
            Assert.AreEqual(PetTapResult.Nudged, f.Brain.OnTapped());
            f.Simulate(f.Cfg.WakeTapWindowSeconds + 0.5f);
            Assert.AreEqual(PetTapResult.Nudged, f.Brain.OnTapped(), "2 lần chạm cách xa nhau: vẫn chỉ cựa mình");
            Assert.IsTrue(f.Pets.Current.IsSleeping);
        }

        [Test]
        public void SleepingPet_IgnoresGroundAndZoneCommands_DragStillWakes()
        {
            var f = new GardenFixture();
            f.Care.Sleep();
            f.Simulate(0.2f);
            Assert.IsFalse(f.Brain.CommandMoveTo(new Vector2(3f, 4f), f.Pos), "chạm đất lúc bé ngủ: bé không dậy chạy tới");
            Assert.IsFalse(f.Brain.CommandUseZone(ZoneType.FoodHut, f.Pos), "chạm khay đồ ăn lúc bé ngủ: bé không dậy");
            f.Simulate(1f);
            Assert.IsTrue(f.Pets.Current.IsSleeping);
            Assert.AreEqual(PetActivity.Sleeping, f.Brain.Activity);
            f.Brain.BeginLead(f.Pos);   // kéo bé đi = gọi bé dậy (chạm vào chính bé)
            Assert.IsFalse(f.Pets.Current.IsSleeping);
            Assert.AreEqual(PetActivity.Led, f.Brain.Activity);
            Assert.AreEqual(WakeReason.Player, f.Brain.LastWake);
            f.Brain.EndLead(f.Pos, f.Pos);
            Assert.IsTrue(f.Brain.CommandMoveTo(new Vector2(3f, 4f), f.Pos), "thức rồi thì nghe lời như cũ");
        }

        [Test]
        public void SleepingPet_WakesByItself_WhenRested_AfterAShortMomentOnScreen()
        {
            var f = new GardenFixture();
            f.Care.Sleep();
            f.Time.Advance(TimeSpan.FromHours(3));    // 80 + 3 x 15 > 95
            f.Pets.Tick();
            f.Simulate(0.3f);
            Assert.IsTrue(f.Pets.Current.IsSleeping, "đủ giấc rồi nhưng vẫn ngủ thêm chút cho bạn thấy");
            f.Simulate(f.Cfg.WakeGraceSeconds);
            Assert.IsFalse(f.Pets.Current.IsSleeping, "rồi vươn vai dậy");
            Assert.AreNotEqual(PetActivity.Sleeping, f.Brain.Activity);
            Assert.AreEqual(WakeReason.Rested, f.Brain.LastWake);
        }

        [Test]
        public void SleepThenCloseApp_ReopenLater_StillSleeping()
        {
            // đúng lỗi bạn báo: cho bé ngủ -> tắt game (không gọi Save: vd app bị tắt đột ngột) -> mở lại
            var a = new GardenFixture();
            a.Pets.SetNeedForDebug(NeedType.Energy, 15f);
            a.Pets.SetNeedForDebug(NeedType.Satiety, 90f);
            a.Simulate(30f);
            Assert.IsTrue(a.Pets.Current.IsSleeping, "buồn ngủ thì tự nằm ngủ");
            a.Time.Advance(TimeSpan.FromMinutes(30));
            var b = new GardenFixture(2, a.Save, a.Time);   // mở lại game: nạp từ file
            Assert.IsTrue(b.Pets.Current.IsSleeping, "trạng thái ngủ đã được lưu ngay lúc bé ngủ");
            Assert.AreEqual(a.Pets.Current.SleepPlace, b.Brain.SleepingAt, "mở lại: vẫn ngủ đúng chỗ đó");
            b.Pos = new Vector2(b.Pets.Current.SleepX, b.Pets.Current.SleepZ);
            Assert.Less(Vector2.Distance(a.Pos, b.Pos), 0.01f);
            b.Simulate(10f);
            Assert.IsTrue(b.Pets.Current.IsSleeping, "mở lại sau 30 phút: bé vẫn đang ngủ");
            Assert.Greater(b.Pets.Current.Needs.Energy, 15f, "lúc tắt game bé vẫn ngủ: năng lượng hồi lên");
            b.Time.Advance(TimeSpan.FromHours(8));
            var c = new GardenFixture(3, a.Save, a.Time);   // mở lại sau 1 giấc dài (8 giờ sau, ban ngày)
            c.Pos = b.Pos;
            c.Simulate(1f);
            Assert.IsTrue(c.Pets.Current.IsSleeping, "vừa mở: vẫn thấy bé ngủ");
            c.Simulate(c.Cfg.WakeGraceSeconds + 0.5f);
            Assert.IsFalse(c.Pets.Current.IsSleeping, "ngủ đủ giấc thì dậy trước mắt bạn");
            Assert.AreEqual(WakeReason.Rested, c.Brain.LastWake);
        }
    }

    /// <summary>Thú ốm trong vườn (Phase 2.1).</summary>
    public class SickPetGardenTests
    {
        private static GardenFixture SickFixture(double neglectHours = 80)
        {
            var f = new GardenFixture();
            f.Pets.SetNeglectForDebug(neglectHours);
            Assert.IsTrue(f.Health.IsIll);
            return f;
        }

        [Test]
        public void SickPet_RefusesPond_EvenWhenDroppedThere()
        {
            GardenFixture f = SickFixture();
            float hygiene = f.Pets.Current.Needs.Hygiene;
            Assert.AreEqual(CareResult.Refused, f.Care.Bathe());
            Vector2 pond = f.Layout.Get(ZoneType.Pond).Center;
            f.Brain.BeginLead(f.Pos);
            f.Brain.Lead(pond);
            f.Simulate(1f);
            f.Brain.EndLead(pond, f.Pos);
            f.Simulate(12f);
            Assert.AreNotEqual(PetActivity.Bathing, f.Brain.Activity);
            Assert.AreEqual(hygiene, f.Pets.Current.Needs.Hygiene, 0.01f, "không tắm được");
        }

        [Test]
        public void SickPet_PorridgeBlanketWipe_IsOneCarefulRound()
        {
            GardenFixture f = SickFixture();
            Assert.AreEqual(CareResult.Ok, f.Care.Feed(), "cho ăn = bát cháo");
            f.Pets.Care(NeedType.Energy, 100f);
            Assert.AreEqual(CareResult.Ok, f.Care.Sleep(), "ốm thì nằm nghỉ được dù chưa buồn ngủ (đắp chăn)");
            Assert.IsFalse(f.Health.IsRecovering);
            float hygiene = f.Pets.Current.Needs.Hygiene;
            f.Brain.OnTapped();                                   // chạm = lau người
            Assert.Greater(f.Pets.Current.Needs.Hygiene, hygiene);
            Assert.IsTrue(f.Pets.Current.IsSleeping, "lau người không đánh thức thú");
            Assert.IsTrue(f.Health.IsRecovering, "đủ cháo + chăn + lau: bắt đầu hồi phục");
        }

        [Test]
        public void Wipe_PublishesWipe_AndHasCooldown()
        {
            GardenFixture f = SickFixture();
            var kinds = new System.Collections.Generic.List<CareKind>();
            f.Bus.Subscribe<CareDone>(e => kinds.Add(e.Kind));
            float h0 = f.Pets.Current.Needs.Hygiene;
            f.Care.Pet();
            f.Care.Pet();
            Assert.AreEqual(h0 + f.Cfg.WipeHygiene, f.Pets.Current.Needs.Hygiene, 0.01f, "lau liên tục chỉ tính 1 lần mỗi khoảng hồi");
            Assert.AreEqual(CareKind.Wipe, kinds[0]);
        }

        [Test]
        public void SickPet_WalksSlower_NeverRuns_AndRests()
        {
            GardenFixture f = SickFixture();
            float age = f.Cfg.AgeSpeed[(int)f.Pets.Current.Growth.Stage];   // bé nhỏ vốn đi chậm hơn
            Assert.AreEqual(Math.Max(f.Cfg.SlowestSpeed, f.Cfg.SickSpeedFactor * age), f.Brain.SpeedFactor, 1e-4f);
            Assert.Less(f.Brain.SpeedFactor, age, "ốm đi chậm hơn lúc khỏe");
            f.Brain.CommandMoveTo(new Vector2(3f, 4f), f.Pos);
            Assert.IsFalse(f.Brain.Run, "ốm không chạy");
            f.Pets.Current.Needs.Energy = 30f;
            f.Pets.Current.Needs.Satiety = 90f;
            float wait = 0f;
            for (; wait < 45f && f.Brain.Activity != PetActivity.Sleeping; wait += 1f) f.Simulate(1f);
            Assert.AreEqual(PetActivity.Sleeping, f.Brain.Activity, "mệt là tìm chỗ nằm nghỉ");
            GardenFixture c = SickFixture(130);
            Assert.AreEqual(Math.Max(f.Cfg.SlowestSpeed, f.Cfg.CriticalSpeedFactor * age), c.Brain.SpeedFactor, 1e-4f);
        }

        [Test]
        public void HealthyAgain_AfterTiredIsCared_RunsNormally()
        {
            var f = new GardenFixture();
            f.Pets.SetNeglectForDebug(30);
            float age = f.Cfg.AgeSpeed[(int)f.Pets.Current.Growth.Stage];
            Assert.AreEqual(f.Cfg.TiredSpeedFactor * age, f.Brain.SpeedFactor, 1e-4f);
            foreach (NeedType t in new[] { NeedType.Satiety, NeedType.Hygiene, NeedType.Energy, NeedType.Mood })
                f.Pets.Care(t, 100f);
            Assert.AreEqual(age, f.Brain.SpeedFactor, 1e-4f);
            f.Brain.CommandMoveTo(new Vector2(3f, 4f), f.Pos);
            Assert.IsTrue(f.Brain.Run);
        }

        [Test]
        public void Expression_ShowsSickness()
        {
            GardenFixture f = SickFixture(130);
            var expr = new PetExpressionService(f.Pets, f.Brain, new ExpressionConfig(), new SeededRandom(1));
            expr.Update(0.1f);
            PetExpression e = expr.Current;
            Assert.IsTrue(e.Has(PetCondition.Critical));
            Assert.AreEqual(1f, e.Sickness);
            Assert.LessOrEqual(e.EyeOpen, new ExpressionConfig().CriticalEyeOpen);
            Assert.GreaterOrEqual(e.Droop, new ExpressionConfig().CriticalDroop);
            f.Health.GiveMedicine();
            expr.Update(0.1f);
            Assert.IsTrue(expr.Current.Has(PetCondition.Recovering));
        }

        [Test]
        public void DeadPet_BrainAndCareDoNothing()
        {
            GardenFixture f = SickFixture();
            f.Pets.SetNeglectForDebug(500);
            Assert.IsFalse(f.Pets.HasPet);
            Assert.DoesNotThrow(() => f.Simulate(1f));
            Assert.AreEqual(CareResult.Refused, f.Care.Feed());
            Assert.DoesNotThrow(() => f.Brain.OnTapped());
            var expr = new PetExpressionService(f.Pets, f.Brain, new ExpressionConfig(), new SeededRandom(1));
            Assert.AreEqual(ExpressionCue.None, expr.Update(0.1f));
        }
    }

    /// <summary>Nguồn điểm tập trong vườn (Phase 2.2).</summary>
    public class GardenTrainingTests
    {
        [Test]
        public void CareActions_AddCarePoints()
        {
            var f = new GardenFixture();
            f.Pets.SetNeedForDebug(NeedType.Satiety, 20f);
            f.Care.Feed();
            f.Care.Bathe();
            Assert.AreEqual(f.Pets.Config.Evolution.CareFeed + f.Pets.Config.Evolution.CareBathe, f.Evo.Training.Care, 1e-3f);
        }

        [Test]
        public void DropAtTrainingGround_Workouts_ForStrength()
        {
            Features.TrainingGround = true;   // sân tập gác ở Phase 1 (Dat 13/12); test hành vi khi bật lại
            try { DropAtTrainingGround(); }
            finally { Features.Reset(); }
        }

        [Test]
        public void Phase1_TrainingGroundHidden_DropJustWalksThere()
        {
            Features.Reset();
            Features.TrainingGround = false;   // 16/12 sân tập bật mặc định; test giữ hành vi khi tắt (DEV)
            var f = new GardenFixture();
            Vector2 ground = GardenSpots.Dummy(f.Layout.Get(ZoneType.TrainingGround));
            Assert.AreEqual(ZoneType.None, f.Brain.ZoneAtTap(ground), "chạm 2 lần lên sân sau: chỉ đi tới đó");
            f.Brain.BeginLead(f.Pos);
            f.Brain.Lead(ground);
            f.Simulate(1f);
            f.Brain.EndLead(ground, f.Pos);
            Assert.AreNotEqual(PetActivity.GoingToZone, f.Brain.Activity);
            for (int i = 0; i < 200; i++)
            {
                f.Simulate(0.1f);
                Assert.AreNotEqual(PetActivity.Training, f.Brain.Activity, "không còn hình nộm để đấm");
            }
            Features.Reset();
        }

        private static void DropAtTrainingGround()
        {
            var f = new GardenFixture();
            float energy = f.Pets.Current.Needs.Energy;
            Vector2 ground = GardenSpots.Dummy(f.Layout.Get(ZoneType.TrainingGround));
            f.Brain.BeginLead(f.Pos);
            f.Brain.Lead(ground);
            f.Simulate(1f);
            f.Brain.EndLead(ground, f.Pos);
            Assert.AreEqual(PetActivity.GoingToZone, f.Brain.Activity);
            bool trained = false;
            for (int i = 0; i < 200 && !trained; i++)
            {
                f.Simulate(0.1f);
                trained = f.Brain.Activity == PetActivity.Training;
            }
            Assert.IsTrue(trained, "tới sân tập thì đấm hình nộm");
            Assert.AreEqual(f.Pets.Config.Evolution.WorkoutStrength, f.Evo.Training.Strength, 1e-3f);
            Assert.Less(f.Pets.Current.Needs.Energy, energy);
            f.Simulate(f.Cfg.WorkoutSeconds + 0.5f);
            Assert.AreNotEqual(PetActivity.Training, f.Brain.Activity);
        }

        /// <summary>26/12: hình nộm là chỗ bé chơi, không phải mode đấu. Đủ 30 điểm / ngày thì bé vẫn ra chơi, chỉ thôi cộng Sức mạnh.</summary>
        [Test]
        public void Dummy_PetPlays_StillPlaysPastTheDailyCap()
        {
            Features.Reset();
            var f = new GardenFixture();
            var plays = 0;
            f.Brain.DummyPlay = () =>
            {
                plays++;
                return HabitService.DummyPlay(new BattleKit(BattleElement.None, (int)EvolutionStage.Teen, 0, 0), 0.0, 0.0);
            };
            GardenZone yard = f.Layout.Get(ZoneType.TrainingGround);
            int rounds = (int)Math.Round(f.Pets.Config.Evolution.DailyTrainingCap / f.Pets.Config.Evolution.WorkoutStrength) + 2;
            for (int k = 0; k < rounds; k++)
            {
                f.Pets.SetNeedForDebug(NeedType.Energy, 90f);
                f.Pets.SetNeedForDebug(NeedType.Satiety, 90f);
                Assert.IsTrue(f.Brain.CommandUseZone(ZoneType.TrainingGround, f.Pos), "lượt " + k);
                for (int i = 0; i < 400 && plays == k; i++) f.Simulate(0.1f);
                Assert.AreEqual(k + 1, plays, "lượt " + k + ": bé ra tới hình nộm và chơi");
                Assert.Less(Vector2.Distance(f.Pos, GardenSpots.Dummy(yard)), GardenSpots.DummyReach, "đứng sát hình nộm");
                f.Simulate(12f);
            }
            Assert.AreEqual(f.Pets.Config.Evolution.DailyTrainingCap, f.Evo.Training.Strength, 1e-3f, "vẫn đúng mức tối đa 1 ngày");
        }

        [Test]
        public void Dummy_YoungPetClaws_AdultMayShowItsSkill()
        {
            for (double r = 0.0; r < 1.0; r += 0.1)
            {
                HabitPlan young = HabitService.DummyPlay(new BattleKit(BattleElement.None, (int)EvolutionStage.Teen, 0, 0), r, r);
                Assert.AreEqual(HabitKind.ClawTree, young.Kind, "chưa có hệ thì chỉ cào móng");
                Assert.IsTrue(young.Dummy);
            }
            foreach (BattleElement el in new[] { BattleElement.Fire, BattleElement.Water, BattleElement.Light, BattleElement.Steel, BattleElement.Shadow })
            {
                var kit = new BattleKit(el, (int)EvolutionStage.Adult, 0, 0);
                HabitPlan show = HabitService.DummyPlay(kit, 0.1, 0.5);
                Assert.AreEqual(HabitKind.SkillShow, show.Kind, el + " khoe chiêu");
                Assert.IsTrue(show.Dummy);
                Assert.IsFalse(show.Upward, "nhắm vào hình nộm chứ không tung lên trời");
                Assert.AreEqual(HabitKind.ClawTree, HabitService.DummyPlay(kit, 0.95, 0.5).Kind, "thỉnh thoảng vẫn cào");
            }
        }

        /// <summary>Cổng và hình nộm cách nhau đủ xa để chạm không lẫn, hình nộm không đứng chắn trước lối vào cổng; xa hình nộm thì chạm 2 lần chỉ là đi tới đó.</summary>
        [Test]
        public void Yard_GateAndDummyDoNotGetInEachOthersWay()
        {
            Features.Reset();
            var f = new GardenFixture();
            GardenZone yard = f.Layout.Get(ZoneType.TrainingGround);
            Vector2 dummy = GardenSpots.Dummy(yard), gate = yard.Center + GardenSpots.ArenaGateOffset;
            Assert.Greater(Vector2.Distance(dummy, gate), 3f);
            Assert.Greater(Math.Abs(dummy.X - gate.X), 1.2f, "lối thẳng vào cổng để trống");
            Assert.AreEqual(ZoneType.TrainingGround, f.Brain.ZoneAtTap(dummy));
            Assert.AreEqual(ZoneType.None, f.Brain.ZoneAtTap(yard.Center + new Vector2(0.9f, 0.6f)), "sân trống trước cổng");
        }

        [Test]
        public void SickPet_RefusesWorkout()
        {
            var f = new GardenFixture();
            f.Pets.SetNeglectForDebug(80);
            Assert.AreEqual(CareResult.Refused, f.Care.Workout());
            Assert.AreEqual(0f, f.Evo.Training.Strength);
        }

        [Test]
        public void LeadingThePet_TrainsSpeed()
        {
            var f = new GardenFixture();
            f.Brain.BeginLead(f.Pos);
            Vector2 far = f.Pos + new Vector2(0f, 8f);
            f.Brain.Lead(far);
            f.Simulate(8f);   // bé con chạy chậm hơn, phần thưởng vẫn tính theo mét
            f.Brain.EndLead(far, f.Pos);
            Assert.AreEqual(8f * f.Pets.Config.Evolution.SpeedPerMeterLed, f.Evo.Training.Speed, 0.1f, "chạy theo tay 8 mét");
        }
    }
}
