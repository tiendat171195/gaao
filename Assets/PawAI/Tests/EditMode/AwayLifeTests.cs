using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>
    /// GDD G107 (Dat 2/1: "sửa lại time lúc tôi k vào app. Bé tự hoạt động riêng trong lúc người chơi k vào app: làm việc đã được giao trước đó, tự chơi, tự ngủ"):
    /// việc đã nhờ chạy theo giờ thật, xong thì bé sống theo não + nhu cầu của mình, không kiếm thêm được gì.
    /// </summary>
    public class AwayLifeTests
    {
        /// <summary>1 lần mở game, nối như GameBootstrap: vườn rau + nếp sống có trước khi nạp file. Giờ "trên máy" = UTC.</summary>
        private sealed class World
        {
            public readonly ManualTimeProvider Time;
            public readonly InMemorySaveService Save;
            public readonly EventBus Bus = new EventBus();
            public readonly GameConfig Cfg = GameConfig.CreateDefault();
            public readonly PetService Pets;
            public readonly EvolutionService Evo;
            public readonly FarmService Farm;
            public readonly AwayLife Life;
            public readonly GardenLayout Layout = GardenLayout.CreateDefault();
            public bool Home = true, Rain;
            public int Watered, Planted, Harvested;

            public World(DateTime? at = null, World before = null, bool open = true)
            {
                Time = before?.Time ?? new ManualTimeProvider(at ?? new DateTime(2026, 11, 26, 9, 0, 0, DateTimeKind.Utc));
                Save = before?.Save ?? new InMemorySaveService(new NewtonsoftSerializer());
                Pets = new PetService(Time, new SeededRandom(5), Save, Bus, Cfg);
                var health = new HealthService(Pets, Time, Cfg);
                Evo = new EvolutionService(Pets, health, Time, Bus, Cfg);
                var garden = new GardenConfig();
                var care = new CareActionService(Pets, health, Evo, garden, Time, Bus);
                Farm = new FarmService(Pets, care, Time, Bus);
                var day = new DayCycle(() => Time.UtcNow);
                Life = new AwayLife(Layout, garden) { Farm = Farm, ToLocal = u => u, Bedtime = day.BedtimeAt, Raining = _ => Rain, AtHome = () => Home };
                Pets.AwayLife = Life;
                Pets.LoadOrCreate("Kem");
                Bus.Subscribe<CropWatered>(_ => Watered++);
                Bus.Subscribe<CropPlanted>(_ => Planted++);
                Bus.Subscribe<CropHarvested>(_ => Harvested++);
                if (before == null)
                {
                    Pets.Current.Id = "be-thu";   // nếp cố định cho test
                    Pets.Current.Meals = new MealData { UpdatedUtc = Time.UtcNow };
                    Pets.Current.Toilet = new ToiletData { UpdatedUtc = Time.UtcNow, SandDays = 9 };
                    Energy(80);
                }
                if (open) Life.Open();
            }

            public PetData Pet => Pets.Current;
            public void Energy(float v) => Pet.Needs.Set(NeedType.Energy, v);

            /// <summary>3 luống đã gieo từ trước, đất khô.</summary>
            public World DryBeds(int n = 3)
            {
                for (int i = 0; i < n; i++)
                {
                    Farm.AddSeeds(CropKind.Carrot, 1);
                    Farm.Plant(i, CropKind.Carrot, wet: false);
                }
                Planted = 0;
                return this;
            }

            /// <summary>Ẩn app rồi quay lại.</summary>
            public AwayScene Away(TimeSpan t)
            {
                Pets.Tick();
                Pets.Save();
                Time.Advance(t);
                Pets.TickAway();
                return Life.Settle(Pet, null, new SeededRandom(3));
            }

            /// <summary>App bị tắt hẳn rồi mở lại.</summary>
            public World Killed(TimeSpan t, bool open = true)
            {
                Pets.Tick();
                Pets.Save();
                Time.Advance(t);
                return new World(null, this, open);
            }
        }

        private static readonly TimeSpan Night = TimeSpan.FromHours(10);

        // ------------------------------------------------------------------ việc đã nhờ

        [Test]
        public void AFewSecondsAway_NothingIsFinishedYet()
        {
            World w = new World().DryBeds();
            for (int i = 0; i < 3; i++) Assert.IsTrue(w.Farm.Order(i, FarmJob.Water));
            AwayScene scene = w.Away(TimeSpan.FromSeconds(5));
            Assert.AreEqual(3, w.Farm.Orders.Count, "mới 5 giây: bé còn chưa múc xong nước");
            Assert.AreEqual(0, w.Watered);
            Assert.IsFalse(w.Farm.IsWet(0));
            Assert.IsNull(scene, "chuyển app chớp nhoáng: cảnh để nguyên");
            Assert.IsFalse(w.Pet.IsSleeping);
            Assert.IsNull(w.Pet.Away, "không có gì để kể");
        }

        [Test]
        public void Jobs_AreDoneOneAfterAnother_OnlyAsFarAsTheTimeAllows()
        {
            double one = Seconds(FarmJob.Water, 0, out Vector2 at), two = Seconds(FarmJob.Water, 1, at, out at), three = Seconds(FarmJob.Water, 2, at, out _);
            Assert.That(one, Is.InRange(12, 36), "1 lượt tưới lâu như trên màn hình");
            foreach ((double gone, int done) in new[] { (one - 2, 0), (one + 1, 1), (one + two + 1, 2), (one + two + three + 1, 3) })
            {
                World w = new World().DryBeds();
                for (int i = 0; i < 3; i++) w.Farm.Order(i, FarmJob.Water);
                w.Away(TimeSpan.FromSeconds(gone));
                Assert.AreEqual(done, w.Watered, "vắng " + gone.ToString("0") + " giây");
                Assert.AreEqual(3 - done, w.Farm.Orders.Count);
                for (int i = 0; i < 3; i++) Assert.AreEqual(i < done, w.Farm.IsWet(i), "luống " + (i + 1));
            }
        }

        private static double Seconds(FarmJob job, int plot, out Vector2 end) => Seconds(job, plot, GardenLayout.CreateDefault().PetSpawn, out end);

        private static double Seconds(FarmJob job, int plot, Vector2 from, out Vector2 end) =>
            new AwayLife(GardenLayout.CreateDefault(), new GardenConfig()).JobSeconds(job, plot, from, EvolutionStage.Baby, out end);

        [Test]
        public void JobInProgress_OnlyTheRestIsLeft()
        {
            double one = Seconds(FarmJob.Water, 0, out _);
            World w = new World().DryBeds(1);
            w.Farm.Order(0, FarmJob.Water);
            w.Farm.Orders[0].StartedUtc = w.Time.UtcNow.AddSeconds(-(one - 5));   // trên màn hình bé làm gần xong rồi bạn mới thoát
            w.Away(TimeSpan.FromSeconds(3));
            Assert.AreEqual(0, w.Watered, "còn 5 giây nữa mới xong");
            Assert.AreEqual(one - 5, (w.Time.UtcNow - w.Farm.Orders[0].StartedUtc.Value).TotalSeconds, 0.1, "cảnh đứng hình 3 giây đó: không tính là đã làm trên màn hình");
            w.Away(TimeSpan.FromSeconds(6));
            Assert.AreEqual(1, w.Watered);
        }

        [Test]
        public void SoilIsWet_FromTheMomentThePetPoured_NotFromTheReturn()
        {
            World w = new World().DryBeds(1);
            DateTime left = w.Time.UtcNow;
            w.Farm.Order(0, FarmJob.Water);
            w.Away(TimeSpan.FromHours(4));
            DateTime wetTo = w.Farm.Plot(0).WetUntilUtc;
            Assert.That((wetTo - left).TotalHours, Is.InRange(8.0, 8.02), "ẩm 8 giờ kể từ lúc đổ nước");
            Assert.That(w.Farm.Plot(0).GrownHours, Is.InRange(3.95, 4.0), "đất ẩm thì cây lớn suốt 4 giờ bạn vắng");
        }

        [Test]
        public void SowThenWater_ThenHarvest_FollowInOrder_AndCountAsUsual()
        {
            var w = new World();
            w.Farm.Order(0, FarmJob.Sow, CropKind.Strawberry);
            w.Farm.Order(1, FarmJob.Sow, CropKind.Strawberry);
            w.Away(TimeSpan.FromMinutes(5));
            Assert.AreEqual(2, w.Planted);
            Assert.IsTrue(w.Farm.IsWet(0) && w.Farm.IsWet(1), "gieo xong bé đi tưới");
            Assert.AreEqual(0, w.Watered, "lần tưới sau khi gieo là bé tự làm: không tính nhiệm vụ");
            Assert.AreEqual(0, w.Farm.Orders.Count);
            w.Farm.RipenAllForDebug();
            w.Farm.Order(0, FarmJob.Harvest);
            w.Away(TimeSpan.FromMinutes(3));
            Assert.AreEqual(1, w.Harvested);
            Assert.AreEqual(4, w.Farm.InBasket(CropKind.Strawberry));
        }

        [Test]
        public void SleepingPet_WorksAfterItWakes_IllPetDoesNot()
        {
            World w = new World().DryBeds(1);
            w.Farm.Order(0, FarmJob.Water);
            w.Energy(50);
            w.Pets.SetSleeping(true, SleepPlace.Hut);
            w.Away(TimeSpan.FromHours(1));
            Assert.AreEqual(0, w.Watered, "1 giờ: còn đang ngủ");
            Assert.IsTrue(w.Pet.IsSleeping);
            Assert.AreEqual(SleepPlace.Hut, w.Pet.SleepPlace, "vẫn giấc đó, chỗ đó");
            w.Away(TimeSpan.FromHours(4));
            Assert.AreEqual(1, w.Watered, "ngủ đủ dậy là làm");

            World ill = new World().DryBeds(1);
            ill.Farm.Order(0, FarmJob.Water);
            ill.Pet.Health.Stage = HealthStage.Sick;
            ill.Pet.Health.NeglectHours = 60;
            ill.Away(TimeSpan.FromHours(2));
            Assert.AreEqual(0, ill.Watered);
            Assert.AreEqual(1, ill.Farm.Orders.Count, "ốm: việc chờ bé khỏe");
        }

        [Test]
        public void AppKilledMidJobs_SameResultAsBackground_EventsWaitUntilEveryoneListens()
        {
            World a = new World().DryBeds(), b = new World().DryBeds();
            foreach (World w in new[] { a, b })
                for (int i = 0; i < 3; i++) w.Farm.Order(i, FarmJob.Water);
            a.Away(TimeSpan.FromMinutes(10));
            World c = b.Killed(TimeSpan.FromMinutes(10), open: false);
            Assert.AreEqual(0, c.Watered, "chưa ai sẵn sàng nghe: giữ tin lại");
            for (int i = 0; i < 3; i++) Assert.AreEqual(a.Farm.Plot(i).WetUntilUtc, c.Farm.Plot(i).WetUntilUtc, "luống " + (i + 1));
            c.Life.Open();
            Assert.AreEqual(3, c.Watered, "mở xong thì nhiệm vụ nhận đủ 3 lần tưới");
            Assert.AreEqual(a.Pet.Needs.Energy, c.Pet.Needs.Energy, 1e-3);
            Assert.AreEqual(AwayStory.Facts(a.Pet.Away), AwayStory.Facts(c.Pet.Away));
            World again = c.Killed(TimeSpan.Zero);
            Assert.AreEqual(0, again.Watered, "tắt mở lại: không tính lần 2");
        }

        [Test]
        public void OutWithYou_JobsWaitForTheGarden()
        {
            World w = new World().DryBeds(1);
            w.Farm.Order(0, FarmJob.Water);
            w.Home = false;   // đang đi săn / dạo / leo tháp mà ẩn app
            Assert.IsNull(w.Away(TimeSpan.FromMinutes(30)));
            Assert.AreEqual(1, w.Farm.Orders.Count);
            Assert.IsFalse(w.Pet.IsSleeping);
        }

        [Test]
        public void RainedMeanwhile_PetSkipsTheJob_AndDoesNotClaimIt()
        {
            World w = new World().DryBeds(1);
            w.Farm.Order(0, FarmJob.Water);
            w.Farm.WaterAllUntil(w.Time.UtcNow.AddHours(8), "mưa");
            w.Away(TimeSpan.FromMinutes(10));
            Assert.AreEqual(0, w.Watered);
            Assert.AreEqual(0, w.Farm.Orders.Count);
            Assert.IsNull(w.Pet.Away.Find(AwayAct.Job, (int)FarmJob.Water));
        }

        // ------------------------------------------------------------------ sống riêng

        [Test]
        public void TenMinutes_PetLivesOn_ThenIsSomewhereThatFits()
        {
            World w = new World().DryBeds(2);
            w.Farm.Order(0, FarmJob.Water);
            w.Farm.Order(1, FarmJob.Water);
            AwayScene s = w.Away(TimeSpan.FromMinutes(10));
            AwayLog log = w.Pet.Away;
            Assert.AreEqual(2, log.Find(AwayAct.Job, (int)FarmJob.Water).Times);
            Assert.AreEqual(10.0 / 60, log.Hours, 1e-6);
            Assert.AreEqual(10.0, log.Did.Sum(n => n.Minutes), 0.1, "kể đủ 10 phút, không hở, không chồng");
            Assert.IsNotNull(s);
            Assert.IsNull(w.Away(TimeSpan.Zero), "không vắng thêm thì không dựng lại cảnh");
            Assert.IsFalse(s.Asleep);
            Assert.IsNotNull(log.Did.FirstOrDefault(n => n.Act != AwayAct.Job), "xong việc thì bé làm chuyện của mình");
            TestContext.WriteLine(AwayStory.Facts(log) + " → " + AwayStory.NameOf(log.Now, log.NowWhat));
        }

        [Test]
        public void OneNight_SleepsMostly_WakesInTheMorning_Rested()
        {
            for (int k = 0; k < 20; k++)
            {
                var w = new World(new DateTime(2026, 11, 26, 21, 0, 0, DateTimeKind.Utc));
                w.Pet.Id = "be-" + k;
                AwayScene s = w.Away(Night);   // 21 giờ → 7 giờ sáng
                AwayLog log = w.Pet.Away;
                Assert.That(log.Minutes(AwayAct.Sleep) / 60, Is.InRange(6.5, 9.9), w.Pet.Id + ": ngủ cả đêm");
                Assert.That(w.Pet.Needs.Energy, Is.GreaterThan(85f), "sáng ra khỏe khoắn");
                Assert.AreEqual(600, log.Did.Sum(n => n.Minutes), 0.5);
                if (k < 4) TestContext.WriteLine(AwayStory.Join(AwayStory.Did(log, 9)) + " → " + AwayStory.NameOf(log.Now, log.NowWhat) + " ở " + s.At);
            }
        }

        [Test]
        public void DeepNight_OpenTheGame_PetIsAsleepAndStaysAsleep()
        {
            var w = new World(new DateTime(2026, 11, 26, 20, 0, 0, DateTimeKind.Utc));
            AwayScene s = w.Away(TimeSpan.FromHours(6));   // 2 giờ sáng
            Assert.IsTrue(s.Asleep && w.Pet.IsSleeping);
            Assert.IsFalse(s.Rouse, "nửa đêm: cứ ngủ");
            Assert.AreNotEqual(SleepPlace.None, w.Pet.SleepPlace);
            Assert.AreEqual(s.At, new Vector2(w.Pet.SleepX, w.Pet.SleepZ));
        }

        [Test]
        public void Daytime_MostlyNaps_ButPlaysToo_AndNapEndsWhenYouReturn()
        {
            int naps = 0, roused = 0, drank = 0;
            double asleep = 0, play = 0, all = 0;
            for (int k = 0; k < 60; k++)
            {
                var w = new World();
                w.Pet.Id = "ngay-" + k;
                w.Pet.Meals.Thirst = 0.4f;
                double hours = 4 + k * 0.1;   // nhiều độ dài khác nhau: 13 giờ → 19 giờ
                AwayScene s = w.Away(TimeSpan.FromHours(hours));
                asleep += w.Pet.Away.Minutes(AwayAct.Sleep);
                play += w.Pet.Away.Minutes(AwayAct.Play);
                all += hours * 60;
                if (w.Pet.Away.Find(AwayAct.Drink) != null) drank++;
                if (!s.Asleep) continue;
                naps++;
                if (s.Rouse) roused++;
            }
            TestContext.WriteLine($"ngủ {asleep / all:P0}, chơi {play / all:P0}, quay lại gặp đang ngủ {naps}/60");
            Assert.That(asleep / all, Is.InRange(0.5, 0.85), "đa số là ngủ (Dat 12/12)");
            Assert.That(play / all, Is.GreaterThan(0.05));
            Assert.That(drank, Is.GreaterThan(5), "khát thì tự ra hồ uống");
            Assert.AreEqual(naps, roused, "chợp mắt ban ngày mà còn sức: thấy bạn là tự dậy");
            Assert.That(naps, Is.InRange(20, 52));
        }

        [Test]
        public void TiredPet_JustSleeps_HungryPet_WaitsAtTheTray()
        {
            var tired = new World();
            tired.Energy(12);
            Assert.IsTrue(tired.Away(TimeSpan.FromMinutes(40)).Asleep, "kiệt sức: ngủ liền");
            Assert.IsNull(tired.Pet.Away.Find(AwayAct.Play, (int)HabitKind.Zoomies));
            Assert.IsFalse(tired.Life.Scene.Rouse, "còn mệt: để bé ngủ");

            var hungry = new World();
            hungry.Pet.Needs.Set(NeedType.Satiety, 20);
            hungry.Away(TimeSpan.FromMinutes(30));
            Assert.That(hungry.Pet.Away.Minutes(AwayAct.Hungry), Is.GreaterThan(5));
            Assert.AreEqual(0, hungry.Pet.Away.Minutes(AwayAct.Play), "đói không chơi");
        }

        [Test]
        public void RainyDay_NoButterfliesNoSunbathing()
        {
            for (int k = 0; k < 20; k++)
            {
                var w = new World { Rain = true };
                w.Pet.Id = "mua-" + k;
                w.Away(TimeSpan.FromHours(6));
                Assert.IsNull(w.Pet.Away.Find(AwayAct.Play, (int)HabitKind.ChaseButterfly));
            }
        }

        [Test]
        public void SameLeave_SameLife_HoweverOftenItIsReplayed()
        {
            World a = new World().DryBeds(1), b = new World().DryBeds(1);
            a.Farm.Order(0, FarmJob.Water);
            b.Farm.Order(0, FarmJob.Water);
            a.Away(TimeSpan.FromHours(30));
            b.Away(TimeSpan.FromHours(30));
            CollectionAssert.AreEqual(a.Pet.Away.Did.Select(n => n.Act + ":" + n.What + ":" + n.Times), b.Pet.Away.Did.Select(n => n.Act + ":" + n.What + ":" + n.Times));
        }

        // ------------------------------------------------------------------ không kiếm thêm được gì

        [Test]
        public void SeveralDays_EarnNothing_NeedsAndHealthAsBefore()
        {
            World w = new World().DryBeds(), old = new World();
            old.Pets.AwayLife = null;   // luật cũ: ngủ suốt
            int coins = w.Pets.Wallet.Coins;
            float bond = w.Pets.Bond.Points, trust = w.Pets.Brain.Trust;
            old.Pets.Tick();
            old.Time.Advance(TimeSpan.FromDays(3));
            old.Pets.TickAway();
            AwayScene s = w.Away(TimeSpan.FromDays(3));
            Assert.AreEqual(coins, w.Pets.Wallet.Coins);
            Assert.AreEqual(bond, w.Pets.Bond.Points);
            Assert.AreEqual(trust, w.Pets.Brain.Trust);
            Assert.AreEqual(old.Pet.Growth.GrowthHours, w.Pet.Growth.GrowthHours, 0.25, "giờ lớn: như trước, không cộng thêm (lệch tối đa 1 bước tính)");
            foreach (NeedType n in new[] { NeedType.Satiety, NeedType.Hygiene, NeedType.Mood })
                Assert.AreEqual(old.Pet.Needs.Get(n), w.Pet.Needs.Get(n), 0.05, n + ": đói, bẩn, buồn như trước");
            Assert.AreEqual(old.Pet.Health.Stage, w.Pet.Health.Stage);
            Assert.AreEqual(old.Pet.Health.NeglectHours, w.Pet.Health.NeglectHours, 0.3);
            Assert.AreEqual(0, w.Watered);
            Assert.IsFalse(w.Farm.IsWet(0), "không nhờ thì bé không tưới hộ: vẫn cần bạn chăm vườn");
            Assert.That(w.Pet.Toilet.Mess.Count, Is.LessThanOrEqualTo(1));
            Assert.That(w.Pet.Toilet.Dirt, Is.LessThan(new ToiletConfig().RefuseDirt), "không bẩn tới mức bé chê");
            Assert.AreEqual(9, w.Pet.Toilet.SandDays, "không tự luyện lúc vắng");
            TestContext.WriteLine(AwayStory.Join(AwayStory.Did(w.Pet.Away, 9)) + " → " + AwayStory.NameOf(w.Pet.Away.Now, w.Pet.Away.NowWhat));
            Assert.IsNotNull(s);
        }

        [Test]
        public void VeryLongNeglect_StillEndsTheSameWay_AndQueueDiesWithThePet()
        {
            World w = new World().DryBeds(1), old = new World();
            old.Pets.AwayLife = null;
            w.Pet.Health.Stage = HealthStage.Healthy;
            w.Farm.Order(0, FarmJob.Harvest);
            old.Time.Advance(TimeSpan.FromDays(40));
            old.Pets.TickAway();
            w.Time.Advance(TimeSpan.FromDays(40));
            w.Pets.TickAway();
            Assert.IsFalse(w.Pets.HasPet);
            Assert.IsNull(w.Life.Settle(w.Pet, null, null));
            Assert.AreEqual((old.Pets.Memorials[0].DiedAtUtc - old.Pets.Memorials[0].BornAtUtc).TotalHours,
                            (w.Pets.Memorials[0].DiedAtUtc - w.Pets.Memorials[0].BornAtUtc).TotalHours, 2.0, "mốc mất không đổi");
            var back = new World(null, w);
            Assert.IsFalse(back.Pets.HasPet, "đã lưu");
        }

        [Test]
        public void OpenAndClose_ManyTimes_IsNotFasterThanStayingAway()
        {
            World w = new World().DryBeds();
            for (int i = 0; i < 3; i++) w.Farm.Order(i, FarmJob.Water);
            for (int k = 0; k < 10; k++) w.Away(TimeSpan.FromSeconds(2));   // mở ra tắt vào 10 lần trong 20 giây
            Assert.AreEqual(0, w.Watered, "mỗi lần làm lại từ đầu việc đang dở, không được lợi");
        }

        [Test]
        public void ClockTurnedBack_NothingHappens()
        {
            World w = new World().DryBeds(1);
            w.Farm.Order(0, FarmJob.Water);
            w.Pets.Tick();
            w.Time.Advance(TimeSpan.FromHours(-5));
            w.Pets.TickAway();
            Assert.AreEqual(0, w.Watered);
            Assert.AreEqual(1, w.Farm.Orders.Count);
            Assert.IsNull(w.Life.Settle(w.Pet, null, null));
        }

        // ------------------------------------------------------------------ thông báo đoán trước khớp với lúc tính thật

        [Test]
        public void Notifications_UseTheSameLife_AndKnowAboutPendingJobs()
        {
            World w = new World().DryBeds(1);
            w.Farm.Order(0, FarmJob.Water);
            w.Farm.Order(1, FarmJob.Sow, CropKind.Strawberry);
            w.Pets.Tick();
            DateTime now = w.Time.UtcNow;
            string before = new NewtonsoftSerializer().Serialize(w.Pet) + new NewtonsoftSerializer().Serialize(w.Pets.Farm);
            DateTime? ripe = null;
            List<PlannedNotification> plan = NotificationPlanner.Plan(w.Pet, null, now, TimeSpan.Zero, w.Cfg, new ExpressionConfig(), null, default, w.Farm.NextRipeUtc, w.Life,
                                                                      jobs => ripe = w.Farm.NextRipeAfter(jobs));
            Assert.AreEqual(before, new NewtonsoftSerializer().Serialize(w.Pet) + new NewtonsoftSerializer().Serialize(w.Pets.Farm), "chỉ đoán: bé và vườn không đổi");
            Assert.AreEqual(0, w.Planted);
            Assert.IsFalse(plan.Any(p => p.Kinds.Contains(PetAlertKind.Sleepy)), "bé tự ngủ được");
            w.Away(TimeSpan.FromMinutes(5));
            Assert.IsTrue(ripe.HasValue);
            Assert.AreEqual(w.Farm.NextRipeUtc.Value.Ticks, ripe.Value.Ticks, TimeSpan.TicksPerMinute * 2.0, "quả chín đúng lúc đã hẹn");
            PlannedNotification hungry = plan.First(p => p.Kinds.Contains(PetAlertKind.Hungry));
            w.Time.UtcNow = hungry.FireUtc.AddHours(1);
            w.Pets.TickAway();
            Assert.That(w.Pet.Needs.Satiety, Is.LessThan(new ExpressionConfig().HungryBelowSatiety + 0.5f), "báo đói thì mở ra đúng là đói");
        }

        // ------------------------------------------------------------------ kể lại

        [Test]
        public void Story_TellsJobsFirst_ThenTheRest_InPlainWords()
        {
            var log = new AwayLog { LeftUtc = new DateTime(2026, 1, 1, 21, 0, 0), BackUtc = new DateTime(2026, 1, 2, 7, 0, 0) };
            log.Add(AwayAct.Sleep, 0, 470, true);
            log.Add(AwayAct.Play, (int)HabitKind.ClawTree, 9, true);
            log.Add(AwayAct.Play, (int)HabitKind.ChaseButterfly, 20, true);
            log.Add(AwayAct.Job, (int)FarmJob.Water, 0.5, true);
            log.Add(AwayAct.Job, (int)FarmJob.Water, 0.5, true);
            Assert.AreEqual("Lúc bạn vắng 10 giờ, bé tưới 2 luống, ngủ 8 giờ và đuổi bướm.", AwayStory.Facts(log));
            CollectionAssert.AreEqual(new[] { ThoughtPic.Farm, ThoughtPic.Spot, ThoughtPic.Sleep }, AwayStory.Pics(log, 3));
            Assert.AreEqual(1, AwayStory.Pics(log, 1).Count, "bé nhỏ: 1 hình");
            Assert.IsNull(AwayStory.Facts(null));
            Assert.That(WelcomeRules.Facts(WelcomeKind.Sulk, 90).Length + 1 + AwayStory.Facts(log, 2).Length, Is.LessThanOrEqualTo(MindPrompts.SayFactsChars), "lời đón + chuyện lúc vắng vừa khung của bộ não AI");
        }

        [Test]
        public void EveryActivity_HasAName()
        {
            foreach (AwayAct a in Enum.GetValues(typeof(AwayAct)))
                if (a != AwayAct.None) Assert.IsNotNull(AwayStory.NameOf(a, 0), a.ToString());
            foreach (Species s in Enum.GetValues(typeof(Species)))
                foreach (HabitKind k in HabitService.HabitsOf(s))
                    if (k != HabitKind.Explore) Assert.AreNotEqual("khám phá vườn", AwayStory.NameOf(AwayAct.Play, (int)k), k.ToString());
        }

        // ------------------------------------------------------------------ bé dậy khi thấy bạn

        [Test]
        public void Rouse_WakesANappingPetInSeconds_WithoutCountingAsWokenByYou()
        {
            var f = new GardenFixture();
            f.Pets.Current.Needs.Set(NeedType.Energy, 70);
            f.Pets.SetSleeping(true, SleepPlace.Grass, 1, 1);
            Stimulus? felt = null;
            f.Brain.Sense = s => felt = s;
            f.Brain.Rouse();
            f.Simulate(3);
            Assert.IsTrue(f.Pets.Current.IsSleeping, "ngủ thêm vài giây cho bạn kịp thấy");
            f.Simulate(4);
            Assert.IsFalse(f.Pets.Current.IsSleeping);
            Assert.AreEqual(WakeReason.OwnerBack, f.Brain.LastWake);
            Assert.IsNull(felt, "không phải bị đánh thức: không dỗi");
        }
    }
}
