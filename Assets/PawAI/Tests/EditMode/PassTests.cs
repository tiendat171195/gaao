using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Economy;
using PawAI.Garden;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Battle pass (GDD G92), ngày game 6 giờ sáng GMT+7, hòm thư (GDD G93).</summary>
    public class PassTests
    {
        /// <summary>10:00 sáng thứ Bảy 26/12/2026 giờ Việt Nam.</summary>
        private static readonly DateTime T0 = new DateTime(2026, 12, 26, 3, 0, 0, DateTimeKind.Utc);

        private ManualTimeProvider _time;
        private EventBus _bus;
        private GameConfig _cfg;
        private InMemorySaveService _save;
        private PetService _pets;
        private GameCalendar _cal;
        private EconomyService _eco;
        private ShopService _shop;
        private GemWallet _gems;
        private NoticeService _mail;
        private PassService _pass;
        private bool _server;

        [SetUp]
        public void SetUp()
        {
            Features.Reset();
            _server = false;
            _time = new ManualTimeProvider(T0);
            _cfg = GameConfig.CreateDefault();
            _save = new InMemorySaveService(new NewtonsoftSerializer());
            Boot();
        }

        [TearDown]
        public void TearDown()
        {
            _pass.Dispose();
            Features.Reset();
        }

        /// <summary>Mở app (lại) từ file lưu.</summary>
        private void Boot()
        {
            _pass?.Dispose();
            _bus = new EventBus();
            _pets = new PetService(_time, new SeededRandom(31), _save, _bus, _cfg);
            _pets.LoadOrCreate("Kem");
            _cal = new GameCalendar(_pets, _time, () => _server);
            var health = new HealthService(_pets, _time, _cfg);
            _eco = new EconomyService(_pets, new MockAdService(_cfg.Economy.MockAdSeconds), _time, _bus, _cfg, null, _cal.Clock);
            _shop = new ShopService(_pets, health, _eco, _time, _bus, _cfg, null, _cal.Clock, 5);
            _gems = new GemWallet(_pets, _bus);
            _mail = new NoticeService(_pets, _time, _bus);
            _pass = new PassService(_pets, _cal, _time, _bus, _eco, _shop, _gems, _mail);
        }

        private void Points(int n) => _pass.AddPointsForDebug(n);
        private void NextDay(int n = 1) => _time.Advance(TimeSpan.FromDays(n));

        /// <summary>Làm đủ 1 nhiệm vụ bằng sự kiện thật của game.</summary>
        private void Do(QuestKind k, int n)
        {
            for (int i = 0; i < n; i++)
                switch (k)
                {
                    case QuestKind.Feed: _bus.Publish(new CareDone(CareKind.Feed, CareResult.Ok, null)); break;
                    case QuestKind.Bathe: _bus.Publish(new CareDone(CareKind.Bathe, CareResult.Ok, null)); break;
                    case QuestKind.Workout: _bus.Publish(new CareDone(CareKind.Workout, CareResult.Ok, null)); break;
                    case QuestKind.Cuddle:
                        _time.Advance(TimeSpan.FromSeconds(5));
                        _bus.Publish(new CareDone(CareKind.Pet, CareResult.Ok, null));
                        break;
                    case QuestKind.Wish: _bus.Publish(new WishFulfilled(WishKind.Cuddle, -1, 5, 1)); break;
                    case QuestKind.Talk: _bus.Publish(new OwnerTalked(default)); break;
                    case QuestKind.Play: _bus.Publish(new PlayDone(PlayKind.Fetch)); break;
                    case QuestKind.Hunt: _bus.Publish(new MonstersHunted(1)); break;
                    case QuestKind.Fight: _bus.Publish(new BattleEnded(i % 2 + 1, false)); break;
                    case QuestKind.Walk: _bus.Publish(new WalkDone(0, 3f, 0, 0, -1, false)); break;
                    case QuestKind.Dig: _bus.Publish(new TreasureDug(DigPrize.Coins)); break;
                    case QuestKind.Photo: _bus.Publish(new PhotoKept()); break;
                    case QuestKind.Water: _bus.Publish(new CropWatered(0)); break;
                    default: Assert.Fail("Nhiệm vụ " + k + " không có sự kiện nào đếm"); break;
                }
        }

        // ------------------------------------------------------------------ ngày game

        [Test]
        public void GameDay_ChangesAt6AmVietnam_WhateverThePhoneZone()
        {
            var before = new DateTime(2026, 12, 25, 22, 59, 59, DateTimeKind.Utc);   // 5:59:59 sáng 26/12 ở Việt Nam
            Assert.AreEqual("2026-12-25", GameDay.Key(GameDay.Of(before)));
            Assert.AreEqual("2026-12-26", GameDay.Key(GameDay.Of(before.AddSeconds(1))));
            Assert.AreEqual(before.AddSeconds(1), GameDay.StartUtc(GameDay.Of(before) + 1));
            Assert.AreEqual(GameDay.Of(T0), GameDay.Parse(GameDay.Key(GameDay.Of(T0))));
            Assert.AreEqual(DayOfWeek.Monday, GameDay.Date(GameDay.WeekStart(GameDay.Of(T0))).DayOfWeek);
            for (int d = 0; d < 14; d++) Assert.That(GameDay.Of(T0) + d - GameDay.WeekStart(GameDay.Of(T0) + d), Is.InRange(0, 6));
        }

        [Test]
        public void Calendar_ClockSetBack_HoldsTheDay_ThenCatchesUp()
        {
            int d = _cal.Today;
            _time.Advance(TimeSpan.FromDays(1));   // chỉnh máy tới ngày mai
            Assert.AreEqual(d + 1, _cal.Today);
            _time.UtcNow = T0;   // rồi chỉnh về
            Assert.AreEqual(d + 1, _cal.Today, "ngày đã dùng rồi, không quay lại nhận lần nữa");
            _time.UtcNow = T0.AddDays(1);
            Assert.AreEqual(d + 1, _cal.Today, "tới đúng ngày đó thật: không có quà thứ hai");
            _time.UtcNow = T0.AddDays(2);
            Assert.AreEqual(d + 2, _cal.Today);
        }

        /// <summary>GDD G102: có mạng → tắt mạng, chỉnh máy tới từng ngày lấy quà → bật mạng lại. Mỗi ngày mở lố phải chờ 1 ngày thật, lặp bao nhiêu lần cũng vậy.</summary>
        [Test]
        public void Calendar_StepForwardOffline_ThenOnline_NeverGivesMoreDaysThanReal()
        {
            _server = true;
            int d = _cal.Today;
            var keys = new List<int> { d };   // mỗi lần ngày game đổi = mở lại hết lượt trong ngày
            void See()
            {
                int now = _cal.Today;
                if (keys[keys.Count - 1] != now) keys.Add(now);
            }
            for (int real = 0; real < 20; real++)
            {
                for (int loop = 0; loop < 3; loop++)
                {
                    _server = false;
                    for (int i = 1; i <= 4; i++)
                    {
                        _time.UtcNow = T0.AddDays(real + i);
                        See();
                    }
                    _time.UtcNow = T0.AddDays(real);
                    _server = true;
                    See();
                }
            }
            Assert.LessOrEqual(keys.Count, 20 + 5, "20 ngày thật: không mở được hơn 20 ngày (+ mấy ngày ứng trước)");
            int ahead = _cal.Today - (d + 19);
            Assert.That(ahead, Is.InRange(0, 5));
            _time.UtcNow = T0.AddDays(19 + ahead + 1);
            Assert.AreEqual(d + 19 + ahead + 1, _cal.Today, "chờ đủ thì chạy lại bình thường");
        }

        [Test]
        public void Calendar_OneWrongFarDate_WaitsOnlyAFewDays()
        {
            _server = true;
            int d = _cal.Today;
            _server = false;
            _time.UtcNow = T0.AddDays(400);
            Assert.AreEqual(d + 400, _cal.Today);
            _time.UtcNow = T0;
            _server = true;
            Assert.AreEqual(d + 2, _cal.Today, "mở 1 ngày xa: chờ 2 ngày, không phải 400 ngày");
            for (int i = 1; i < 10; i++)
            {
                _time.UtcNow = T0.AddDays(i);
                Assert.AreEqual(Math.Max(d + 2, d + i), _cal.Today);
            }
        }

        [Test]
        public void FightMission_QuittingDoesNotCount()
        {
            PassMission m = _pass.Weekly.FirstOrDefault(x => x.Kind == QuestKind.Fight) ?? _pass.Daily.FirstOrDefault(x => x.Kind == QuestKind.Fight);
            if (m == null)
            {
                m = _pets.Pass.Weekly[0];
                m.Kind = QuestKind.Fight;
            }
            int before = m.Progress;
            for (int i = 0; i < 5; i++) _bus.Publish(new BattleEnded(1, false, true));
            Assert.AreEqual(before, m.Progress, "vào trận rồi thoát ngay không tính");
            _bus.Publish(new BattleEnded(1, false));
            Assert.AreEqual(before + 1, m.Progress, "đánh hết trận, thua vẫn tính");
        }

        [Test]
        public void Calendar_PhoneWasFarAhead_RecoversWithoutFreeGift_LimitedOffline()
        {
            var daily = new DailyService(_pets, _time, _bus, _eco, GardenLayout.CreateDefault(), toLocal: _cal.Clock);
            daily.ClaimGift();
            int d = _cal.Today;
            for (int i = 1; i <= GameCalendar.OfflineRebases; i++)
            {
                _time.UtcNow = T0.AddDays(400 + i * 40);
                Assert.IsTrue(daily.GiftReady);
                _time.UtcNow = T0;
                Assert.AreEqual(d, _cal.Today, "máy từng sai ngày xa: về lại ngày đúng");
                Assert.IsFalse(daily.GiftReady, "hôm nay coi như đã nhận");
            }
            _time.UtcNow = T0.AddDays(900);
            int far = _cal.Today;
            _time.UtcNow = T0;
            Assert.AreEqual(far, _cal.Today, "không mạng: quá số lần thì đứng yên");
            _server = true;
            Assert.AreEqual(d, _cal.Today, "có giờ máy chủ thì luôn về đúng ngày");
        }

        [Test]
        public void Calendar_OldSave_KeepsTodayClaimed()
        {
            // bản cũ tính ngày theo giờ máy: 2 giờ sáng 26/12 đã nhận quà "26/12", ngày game lúc đó mới là 25/12
            _time.UtcNow = new DateTime(2026, 12, 25, 19, 0, 0, DateTimeKind.Utc);
            _pets.Daily.LastLoginDay = "2026-12-26";
            _pets.Daily.Streak = 4;
            _pets.Daily.GiftClaimed = true;
            _pets.Calendar.Day = 0;
            var daily = new DailyService(_pets, _time, _bus, _eco, GardenLayout.CreateDefault(), toLocal: _cal.Clock);
            Assert.IsFalse(daily.GiftReady);
            Assert.AreEqual(4, daily.Streak, "chuỗi ngày giữ nguyên khi lên bản mới");
            _time.Advance(TimeSpan.FromHours(10));   // trưa 26/12
            Assert.IsFalse(daily.GiftReady);
            _time.Advance(TimeSpan.FromHours(20));   // sáng 27/12
            Assert.IsTrue(daily.GiftReady);
            Assert.AreEqual(5, daily.Streak);
        }

        // ------------------------------------------------------------------ nhiệm vụ

        [Test]
        public void Missions_3Daily5Weekly_AllCountable_PointsAddThemselves()
        {
            for (int day = 0; day < 25; day++)
            {
                Assert.AreEqual(3, _pass.Daily.Count);
                Assert.AreEqual(5, _pass.Weekly.Count);
                var kinds = new HashSet<QuestKind>();
                foreach (PassMission m in _pass.Weekly) Assert.IsTrue(kinds.Add(m.Kind), "nhiệm vụ tuần không trùng nhau");
                int fights = 0;
                foreach (PassMission m in _pass.Weekly)
                    if (m.Kind == QuestKind.Hunt || m.Kind == QuestKind.Fight) fights++;
                Assert.LessOrEqual(fights, 1, "người không thích đánh nhau vẫn làm được gần hết");
                foreach (PassMission m in new List<PassMission>(_pass.Daily)) Do(m.Kind, m.Target - m.Progress);
                Assert.IsTrue(_pass.AllDailyDone);
                NextDay();
            }
            Assert.Greater(_pass.Points, 25 * 70 - 1);
        }

        [Test]
        public void Missions_DailyPoints_BonusOnce_RefusedCareNotCounted()
        {
            foreach (PassMission m in _pass.Weekly) m.Progress = m.Target;   // chỉ xét nhiệm vụ ngày
            int grow = 0;
            _bus.Subscribe<QuestCompleted>(e => grow++);
            _pets.Pass.Daily = new List<PassMission>
            {
                new PassMission { Kind = QuestKind.Feed, Target = 2, Points = 20 }, new PassMission { Kind = QuestKind.Hunt, Target = 8, Points = 20 },
                new PassMission { Kind = QuestKind.Walk, Target = 1, Points = 20 },
            };
            _bus.Publish(new CareDone(CareKind.Feed, CareResult.Refused, "no rồi"));
            Assert.AreEqual(0, _pass.Daily[0].Progress);
            Do(QuestKind.Feed, 3);
            Assert.AreEqual(20, _pass.Points);
            _bus.Publish(new MonstersHunted(20));
            Assert.AreEqual(40, _pass.Points);
            _bus.Publish(new WalkDone(0, 0.5f, 0, 0, -1, true));
            Assert.AreEqual(40, _pass.Points, "vừa ra cổng đã về thì chưa tính");
            Do(QuestKind.Walk, 2);
            Assert.AreEqual(70, _pass.Points, "xong cả 3: thêm 10 điểm, 1 lần");
            Assert.AreEqual(3, grow, "mỗi nhiệm vụ ngày vẫn thêm giờ lớn cho bé");
        }

        [Test]
        public void Missions_CuddleSpamCountsOnce_PetPlayingAloneDoesNot()
        {
            Assert.AreEqual(3, _pass.Daily.Count);
            _pets.Pass.Daily[0] = new PassMission { Kind = QuestKind.Cuddle, Target = 5, Points = 20 };
            _pets.Pass.Daily[1] = new PassMission { Kind = QuestKind.Play, Target = 3, Points = 20 };
            _bus.Publish(new CareDone(CareKind.Pet, CareResult.Ok, null));
            _bus.Publish(new CareDone(CareKind.Pet, CareResult.Ok, null));
            Assert.AreEqual(1, _pass.Daily[0].Progress);
            _bus.Publish(new PlayDone(PlayKind.SelfPlay));
            Assert.AreEqual(0, _pass.Daily[1].Progress);
        }

        [Test]
        public void Missions_OnlyDoable_StableAfterReopen_SwapOncePerDay()
        {
            _pass.CanDo = k => k != QuestKind.Water && k != QuestKind.Play && k != QuestKind.Workout;
            for (int day = 0; day < 30; day++)
            {
                NextDay();
                foreach (PassMission m in _pass.Daily) Assert.IsTrue(_pass.CanDo(m.Kind), m.Kind + " hôm nay không làm được");
            }
            QuestKind a = _pass.Daily[0].Kind, b = _pass.Daily[1].Kind, c = _pass.Daily[2].Kind;
            Boot();
            CollectionAssert.AreEqual(new[] { a, b, c }, new[] { _pass.Daily[0].Kind, _pass.Daily[1].Kind, _pass.Daily[2].Kind });
            Assert.IsTrue(_pass.Swap(1));
            CollectionAssert.DoesNotContain(new[] { a, b, c, QuestKind.Hunt, QuestKind.Fight }, _pass.Daily[1].Kind, "đổi sang việc khác, không phải đánh nhau");
            Assert.IsFalse(_pass.Swap(1), "mỗi ngày 1 lượt");
            NextDay();
            Assert.IsTrue(_pass.CanSwap(0));
        }

        [Test]
        public void Missions_WeekChangesMonday6Am()
        {
            _pass.Weekly[0].Progress = 1;   // thứ Bảy 26/12
            _time.UtcNow = new DateTime(2026, 12, 27, 22, 59, 0, DateTimeKind.Utc);   // 5:59 sáng thứ Hai
            Assert.AreEqual(1, _pass.Weekly[0].Progress);
            Assert.AreEqual(1.0, _pass.UntilWeekly.TotalMinutes, 0.01);
            _time.Advance(TimeSpan.FromMinutes(1));
            foreach (PassMission m in _pass.Weekly) Assert.AreEqual(0, m.Progress);
        }

        // ------------------------------------------------------------------ quà

        [Test]
        public void Claim_OnlyReached_Once_FreeAndVip()
        {
            Assert.IsFalse(_pass.Claim(1, false, out _), "chưa tới mốc");
            Points(100);
            Assert.AreEqual(1, _pass.Level);
            Assert.AreEqual(1, _pass.Waiting);
            int had = _shop.Count(ShopGood.Kibble);
            Assert.IsTrue(_pass.Claim(1, false, out PassReward r));
            Assert.AreEqual(had + r.Count, _shop.Count(ShopGood.Kibble));
            Assert.IsFalse(_pass.Claim(1, false, out _), "nhận 1 lần");
            Assert.IsFalse(_pass.Claim(1, true, out _), "chưa có VIP");
            Boot();
            Assert.IsTrue(_pass.Claimed(1, false), "mở lại app vẫn nhớ");
            Assert.AreEqual(0, _pass.Waiting);
        }

        [Test]
        public void Vip_CostsGems_PastLevelsClaimable_LastsOneSeason()
        {
            Points(500);
            _pass.ClaimAll();
            Assert.IsFalse(_pass.BuyVip(), "thiếu Ngọc");
            Assert.AreEqual(0, _mail.Unread);
            _gems.Refund(130, "test");
            Assert.IsTrue(_pass.BuyVip());
            Assert.AreEqual(130 - PassConfig.VipGems, _gems.Gems);
            Assert.IsFalse(_pass.BuyVip(), "mua rồi không trừ lần nữa");
            Assert.AreEqual(5, _pass.Waiting, "quà VIP 5 mốc đã qua");
            Assert.AreEqual(1, _mail.Unread, "có biên nhận trong hòm thư");
            int coins = _eco.Coins;
            List<PassReward> got = _pass.ClaimAll();
            Assert.AreEqual(coins + 60, _eco.Coins, "Coin gộp thành 1 dòng");
            Assert.AreEqual(1, got.FindAll(x => x.IsCoin).Count);
            Boot();
            Assert.IsTrue(_pass.Vip);
            _time.UtcNow = new DateTime(2027, 1, 24, 23, 0, 0, DateTimeKind.Utc);   // 6:00 sáng thứ Hai 25/1
            Assert.IsFalse(_pass.Vip, "mùa mới không tự gia hạn");
            Assert.AreEqual(130 - PassConfig.VipGems, _gems.Gems, "không tự trừ Ngọc");
        }

        [Test]
        public void SeasonEnd_UnclaimedGoesToBag_WithNotice_OldPointsGone()
        {
            Points(1050);
            _gems.Refund(100, "test");
            _pass.BuyVip();
            _pass.Claim(1, false, out _);
            int lanterns = _shop.Count(ShopGood.FireworksBig), coins = _eco.Coins;
            _time.UtcNow = new DateTime(2027, 1, 24, 22, 59, 0, DateTimeKind.Utc);
            Assert.AreEqual(1050, _pass.Points, "5:59 sáng 25/1 vẫn là mùa cũ");
            Assert.AreEqual(1, _pass.DaysLeft);
            _time.Advance(TimeSpan.FromMinutes(1));
            Assert.AreEqual(0, _pass.Points);
            Assert.AreEqual("Battle pass mùa 2", _pass.SeasonName);
            Assert.AreEqual(lanterns + 1, _shop.Count(ShopGood.FireworksBig));
            Assert.Greater(_eco.Coins, coins);
            Notice end = _mail.Find("g:end1");
            Assert.IsNotNull(end);
            StringAssert.Contains("mốc 10/30", end.Body);
            StringAssert.Contains("pháo hoa lớn", end.Body);
            Assert.IsNotNull(_mail.Find("g:open2"));
            int after = _eco.Coins;
            Boot();
            Assert.AreEqual(0, _pass.Points);
            Assert.AreEqual(after, _eco.Coins, "không trả quà lần hai");
        }

        [Test]
        public void Seasons_FiveWholeWeeks_NotMonths()
        {
            int first = GameDay.Parse(PassConfig.SeasonOne);
            Assert.AreEqual(DayOfWeek.Monday, GameDay.Date(first).DayOfWeek);
            Assert.AreEqual(0, PassConfig.SeasonDays % 7, "nhiệm vụ tuần không bị mùa cắt ngang");
            Assert.AreEqual(1, PassConfig.SeasonOf(first - 200), "trước ngày mở vẫn là Mùa 1");
            for (int s = 1; s <= 12; s++)
            {
                Assert.AreEqual(s, PassConfig.SeasonOf(PassConfig.SeasonEnd(s) - 1));
                Assert.AreEqual(s + 1, PassConfig.SeasonOf(PassConfig.SeasonEnd(s)), "mùa sau nối ngay");
            }
            Assert.AreEqual("Battle pass mùa 1", _pass.SeasonName);
            Points(200);
            _time.UtcNow = new DateTime(2027, 1, 10, 3, 0, 0, DateTimeKind.Utc);
            Assert.AreEqual(200, _pass.Points, "sang tháng mới không mất điểm");
            Assert.AreEqual("25/1", _pass.EndText());
        }

        [Test]
        public void OldMonthlySave_BecomesThisSeason_KeepsPointsVipClaims()
        {
            _pets.Pass.Seasons.Clear();
            _pets.Pass.Seasons.Add(new PassSeason { Id = 202611, Points = 300 });   // tháng trước chưa kịp khép
            _pets.Pass.Seasons.Add(new PassSeason { Id = 202612, Points = 1240, Vip = true, Free = { 1, 3 }, Paid = { 1 } });
            _mail.Post("vip202612", "Đã mở VIP battle pass tháng 12", "x");
            int had = _shop.Count(ShopGood.Kibble);
            Boot();
            Assert.AreEqual(1240, _pass.Points);
            Assert.IsTrue(_pass.Vip);
            Assert.IsTrue(_pass.Claimed(3, false) && _pass.Claimed(1, true));
            Assert.AreEqual(1, _pets.Pass.Seasons.Count);
            Assert.AreEqual(1, _pets.Pass.Seasons[0].Id);
            Assert.AreEqual(had + 3, _shop.Count(ShopGood.Kibble), "quà tháng cũ hơn trả nốt vào túi");
            Assert.IsNull(_mail.Find("g:vip202612"));
            StringAssert.Contains("VIP", _mail.Find("g:season1").Body);
            int coins = _eco.Coins;
            Boot();
            Assert.AreEqual(1240, _pass.Points);
            Assert.AreEqual(coins, _eco.Coins, "chỉ đổi 1 lần");
        }

        [Test]
        public void DebugNextSeason_ClosesAndOpens()
        {
            Points(500);
            _pass.NextSeasonForDebug();
            Assert.AreEqual(2, _pass.Number);
            Assert.AreEqual(0, _pass.Points);
            Assert.IsNotNull(_mail.Find("g:end1"));
            Boot();
            Assert.AreEqual(2, _pass.Number);
        }

        [Test]
        public void SeasonEnd_AwayForMonths_StillDelivered()
        {
            Points(300);
            _time.Advance(TimeSpan.FromDays(120));
            Assert.AreEqual(0, _pass.Points);
            Assert.IsNotNull(_mail.Find("g:end1"));
        }

        [Test]
        public void WrongClockIntoNextSeason_KeepsPointsAndVip()
        {
            Points(400);
            _gems.Refund(100, "test");
            _pass.BuyVip();
            _time.UtcNow = T0.AddDays(60);
            Assert.AreEqual(0, _pass.Points);
            _time.UtcNow = T0;
            _server = true;
            Assert.AreEqual(400, _pass.Points, "sửa giờ đúng lại: mùa cũ còn nguyên");
            Assert.IsTrue(_pass.Vip);
            Assert.AreEqual(0, _pass.Waiting, "quà đã tự vào túi thì không nhận lại");
            Points(100);
            Assert.AreEqual(1 + 1, _pass.Waiting, "đi tiếp bình thường");
        }

        [Test]
        public void PetDeath_KeepsPass()
        {
            Points(700);
            _gems.Refund(100, "test");
            _pass.BuyVip();
            _pass.Claim(3, false, out _);
            _pets.SetNeglectForDebug(2000);
            _time.Advance(TimeSpan.FromMinutes(1));
            _pets.Tick();
            Assert.IsFalse(_pets.HasPet);
            Assert.AreEqual(700, _pass.Points);
            Assert.IsTrue(_pass.Vip);
            Assert.IsTrue(_pass.Claimed(3, false));
            Assert.IsTrue(_pass.Claim(5, false, out _), "đang ấp trứng vẫn nhận được quà");
        }

        [Test]
        public void Rewards_NoPower_NoSeeds_NothingRandom()
        {
            int free = 0;
            for (int i = 1; i <= PassConfig.Levels; i++)
            {
                if (PassConfig.Reward(i, false).Any) free++;
                Assert.IsTrue(PassConfig.Reward(i, true).Any, "VIP mốc nào cũng có quà");
                Assert.LessOrEqual(PassConfig.Reward(i, true).Count, 5);
            }
            Assert.That(free, Is.InRange(15, 20));
            Assert.IsTrue(PassConfig.Reward(30, false).Any, "mốc cuối hàng thường cũng có quà");
            Assert.AreEqual(ShopGood.StoneAny, PassConfig.Reward(30, true).Good);
            Assert.Less(PassConfig.ValueUpTo(30, false), 450f, "hàng thường chừng 15 Coin mỗi ngày trở lại (Docs/ECONOMY.md)");
        }

        [Test]
        public void Pace_NormalPlayerFinishes_CasualGetsHalf()
        {
            Assert.That(3000f / PlayerProfile.Normal.PassPointsPerDay, Is.LessThan(PassConfig.SeasonDays - 5f), "người chơi thường xong mùa, còn dư gần 1 tuần phòng khi bận");
            Assert.That(PlayerProfile.Casual.PassPointsPerDay * PassConfig.SeasonDays / 100f, Is.InRange(14f, 22f));
        }

        [Test]
        public void SwitchedOff_NothingCounts()
        {
            Features.BattlePass = false;
            Do(QuestKind.Feed, 20);
            Features.BattlePass = true;
            Assert.AreEqual(0, _pass.Points);
        }

        // ------------------------------------------------------------------ hòm thư

        [Test]
        public void Mail_ServerNotices_AddUpdateRemove_DeletedStaysDeleted()
        {
            var a = new Notice { Id = "1", Title = "Bảo trì", Body = "Máy chủ nghỉ 2 giờ", AtUtc = T0.AddHours(-2) };
            var b = new Notice { Id = "2", Title = "Bản mới", Body = "Có <b>battle pass</b>", AtUtc = T0.AddHours(-1) };
            Assert.AreEqual(2, _mail.Receive(new[] { a, b }));
            Assert.AreEqual("s:2", _mail.Items[0].Id, "mới nhất ở đầu");
            Assert.AreEqual("Có bbattle pass/b", _mail.Items[0].Body, "không nhận thẻ định dạng");
            Assert.AreEqual(0, _mail.Receive(new[] { a, b }), "tải lại không thành thư mới");
            _mail.MarkRead("s:1");
            Assert.AreEqual(1, _mail.Unread);
            a.Body = "Máy chủ nghỉ 3 giờ";
            _mail.Receive(new[] { a, b });
            Assert.AreEqual("Máy chủ nghỉ 3 giờ", _mail.Find("s:1").Body);
            Assert.IsTrue(_mail.Find("s:1").Read);
            _mail.Delete("s:2");
            Assert.AreEqual(0, _mail.Receive(new[] { a, b }), "đã xóa thì không hiện lại");
            _mail.Receive(new Notice[0]);
            Assert.AreEqual(0, _mail.Items.Count, "gỡ trên máy chủ thì gỡ theo");
        }

        [Test]
        public void Mail_CapsOldAndMany_DeleteRead()
        {
            for (int i = 0; i < NoticeService.Max + 5; i++)
            {
                _time.Advance(TimeSpan.FromMinutes(1));
                Assert.IsTrue(_mail.Post("k" + i, "Thư " + i, "x"));
            }
            Assert.AreEqual(NoticeService.Max, _mail.Items.Count);
            Assert.IsFalse(_mail.Post("k9", "Thư 9", "x"), "mỗi việc 1 thư");
            _mail.MarkRead(_mail.Items[0].Id);
            Assert.AreEqual(1, _mail.DeleteRead());
            NextDay(NoticeService.KeepDays + 1);
            _mail.Post("moi", "Thư mới", "x");
            Assert.AreEqual(1, _mail.Items.Count, "thư quá 60 ngày tự dọn");
        }
    }
}
