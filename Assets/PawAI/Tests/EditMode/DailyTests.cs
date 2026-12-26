using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Việc mỗi ngày (Phase 7.3): điểm danh theo chuỗi ngày, bảng tự mở, điểm đào kho báu.</summary>
    public class DailyTests
    {
        private sealed class TestWallet : ICoinWallet
        {
            public int Coins { get; private set; }
            public void Add(int amount, string reason) => Coins += amount;

            public bool TrySpend(int amount, string reason)
            {
                if (amount > Coins) return false;
                Coins -= amount;
                return true;
            }
        }

        private static readonly DateTime T0 = new DateTime(2026, 11, 28, 9, 0, 0, DateTimeKind.Utc);
        private ManualTimeProvider _time;
        private EventBus _bus;
        private GameConfig _cfg;
        private InMemorySaveService _save;
        private PetService _pets;
        private GardenLayout _layout;
        private TestWallet _wallet;
        private DailyService _daily;

        [SetUp]
        public void SetUp()
        {
            _time = new ManualTimeProvider(T0);
            _bus = new EventBus();
            _cfg = GameConfig.CreateDefault();
            _save = new InMemorySaveService(new NewtonsoftSerializer());
            _pets = new PetService(_time, new SeededRandom(41), _save, _bus, _cfg);
            _pets.LoadOrCreate("Kem");
            _layout = GardenLayout.CreateDefault();
            _wallet = new TestWallet();
            _daily = NewService();
        }

        [TearDown]
        public void TearDown() => Features.Reset();

        private DailyService NewService() => new DailyService(_pets, _time, _bus, _wallet, _layout, toLocal: utc => utc);

        private void NextDay(int days = 1) => _time.Advance(TimeSpan.FromDays(days));

        [Test]
        public void Gift_StreakGrowsDaily_ResetsWhenSkipped_Cycles7Days()
        {
            int[] c = new DailyConfig().StreakCoins;
            Assert.AreEqual(1, _daily.Streak);
            Assert.IsTrue(_daily.GiftReady);
            Assert.AreEqual(c[0], _daily.ClaimGift());
            Assert.IsFalse(_daily.GiftReady, "mỗi ngày nhận 1 lần");
            Assert.AreEqual(0, _daily.ClaimGift());
            NextDay();
            Assert.AreEqual(2, _daily.Streak);
            Assert.AreEqual(c[1], _daily.ClaimGift());
            NextDay(2);   // bỏ 1 ngày
            Assert.AreEqual(1, _daily.Streak, "bỏ 1 ngày: chuỗi về ngày 1");
            for (int i = 0; i < 6; i++)
            {
                NextDay();
                _daily.ClaimGift();
            }
            Assert.AreEqual(7, _daily.GiftDay);
            NextDay();
            Assert.AreEqual(8, _daily.Streak);
            Assert.AreEqual(1, _daily.GiftDay, "hết 7 ngày quay lại quà ngày 1");
            Assert.AreEqual(c[0] + c[1] + c[1] + c[2] + c[3] + c[4] + c[5] + c[6], _wallet.Coins, "ngày chuỗi về 1 (sau khi bỏ ngày) chưa bấm nhận");
        }

        [Test]
        public void Streak_MissedDays_StepBackOneTierEach_NotReset()
        {
            Assert.AreEqual(1, DailyService.NextStreak(0, null, "2026-12-10", 1));
            Assert.AreEqual(5, DailyService.NextStreak(5, "2026-12-10", "2026-12-10", 1), "cùng ngày");
            Assert.AreEqual(6, DailyService.NextStreak(5, "2026-12-10", "2026-12-11", 1), "ngày liền");
            Assert.AreEqual(4, DailyService.NextStreak(5, "2026-12-10", "2026-12-12", 1), "bỏ 1 ngày: lùi 1 bậc");
            Assert.AreEqual(2, DailyService.NextStreak(5, "2026-12-10", "2026-12-14", 1), "bỏ 3 ngày: lùi 3 bậc");
            Assert.AreEqual(1, DailyService.NextStreak(5, "2026-12-10", "2026-12-30", 1), "không xuống dưới 1");
            Assert.AreEqual(1, DailyService.NextStreak(5, "2026-12-10", "2026-12-12", 0), "tắt lùi bậc: về 1 như cũ");
            Assert.AreEqual(1, _daily.Streak);
            for (int i = 0; i < 4; i++) { NextDay(); Assert.AreEqual(i + 2, _daily.Streak); }
            Assert.AreEqual(5, _daily.Streak);
            NextDay(2);
            Assert.AreEqual(4, _daily.Streak, "bỏ 1 ngày khi đang ngày 5: còn ngày 4");
        }

        [Test]
        public void CheckIn_OpensOncePerDay_StillClaimableAfterClosing()
        {
            Assert.IsTrue(_daily.ShouldShow, "lần vào đầu tiên trong ngày: bảng tự mở");
            _daily.MarkShown();
            Assert.IsFalse(_daily.ShouldShow, "đóng mà chưa nhận: hôm nay không tự mở nữa");
            Assert.IsTrue(_daily.GiftReady, "nhưng vẫn nhận được");
            var again = new PetService(_time, new SeededRandom(42), _save, new EventBus(), _cfg);
            again.LoadOrCreate("Kem");
            Assert.IsFalse(new DailyService(again, _time, new EventBus(), null, _layout, toLocal: utc => utc).ShouldShow, "mở lại app cùng ngày: không tự mở");
            NextDay();
            Assert.IsTrue(_daily.ShouldShow, "ngày mới");
            _daily.ClaimGift();
            Assert.IsFalse(_daily.ShouldShow, "nhận rồi thì thôi");
        }

        [Test]
        public void CheckIn_DayStartsAt6AmVietnam()
        {
            _time.UtcNow = new DateTime(2026, 12, 25, 22, 59, 0, DateTimeKind.Utc);   // 5:59 sáng 26/12 GMT+7
            var d = new DailyService(_pets, _time, _bus, _wallet, _layout);
            Assert.AreEqual("2026-12-25", d.Today);
            d.ClaimGift();
            Assert.IsFalse(d.GiftReady);
            _time.Advance(TimeSpan.FromMinutes(1));   // 6:00
            Assert.AreEqual("2026-12-26", d.Today);
            Assert.IsTrue(d.GiftReady);
            Assert.AreEqual(2, d.Streak);
        }

        [Test]
        public void Dig_NearSpotOnly_OncePerDay_NewSpotsTomorrow()
        {
            IReadOnlyList<Vector2> spots = _daily.DigSpots;
            Assert.AreEqual(2, spots.Count);
            foreach (Vector2 p in spots) Assert.IsTrue(_layout.DigSpots.Contains(p), "điểm đào lấy từ danh sách chỗ trống của vườn");
            Assert.AreNotEqual(spots[0], spots[1]);
            DigResult far = _daily.Dig(0, spots[0] + new Vector2(5f, 0f));
            Assert.IsFalse(far.Ok);
            StringAssert.Contains("xa", far.Reason);
            float energy = _pets.Current.Needs.Energy;
            DigResult ok = _daily.Dig(0, spots[0] + new Vector2(0.5f, 0.5f));
            Assert.IsTrue(ok.Ok);
            Assert.Greater(ok.Coins, 0);
            Assert.AreEqual(ok.Coins, _wallet.Coins);
            if (ok.Prize == DigPrize.Energy) Assert.Greater(_pets.Current.Needs.Energy, energy);
            Assert.IsFalse(_daily.Dig(0, spots[0]).Ok, "mỗi điểm đào 1 lần / ngày");
            Assert.AreEqual(1, _daily.DigsLeft);
            _pets.SetSleeping(true);
            Assert.IsFalse(_daily.Dig(1, spots[1]).Ok, "bé đang ngủ");
            _pets.SetSleeping(false);
            NextDay();
            Assert.AreEqual(2, _daily.DigsLeft, "ngày mới: điểm đào mới");
            Assert.IsFalse(_daily.IsDug(0));
        }

        [Test]
        public void Dig_SamePrizeAfterReload()
        {
            IReadOnlyList<Vector2> spots = _daily.DigSpots;
            Vector2 p = spots[1];
            _save.TryLoad(PetService.SaveKey, out GameSave snapshot);   // trước khi đào
            DigResult a = _daily.Dig(1, p);
            _save.Save(PetService.SaveKey, snapshot);   // "mở lại game" từ file trước khi đào
            var again = new PetService(_time, new SeededRandom(42), _save, new EventBus(), _cfg);
            again.LoadOrCreate("Kem");
            var d2 = new DailyService(again, _time, new EventBus(), new TestWallet(), _layout, toLocal: utc => utc);
            Assert.AreEqual(p, d2.DigSpots[1], "cùng ngày + cùng người chơi = cùng điểm đào");
            DigResult b = d2.Dig(1, p);
            Assert.AreEqual(a.Prize, b.Prize, "đào lại không đổi được phần thưởng");
            Assert.AreEqual(a.Coins, b.Coins);
        }

        [Test]
        public void DigSpots_AreOnOpenGrass()
        {
            Assert.GreaterOrEqual(_layout.DigSpots.Count, 8);
            foreach (Vector2 p in _layout.DigSpots)
            {
                Assert.IsTrue(_layout.Contains(p, 1f), p + " phải nằm trong vườn");
                foreach (GardenZone z in _layout.Zones)
                    Assert.Greater(Vector2.Distance(p, z.Center), z.Radius + 0.8f, p + " đè lên khu " + z.Type);
            }
        }

        [Test]
        public void OldSave_WithoutDaily_StartsFresh()
        {
            _pets.Save();
            Assert.IsTrue(_save.TryLoad(PetService.SaveKey, out GameSave g));
            g.Daily = null;   // như file từ trước Phase 7.3
            g.Version = 6;
            _save.Save(PetService.SaveKey, g);
            var old = new PetService(_time, new SeededRandom(43), _save, new EventBus(), _cfg);
            old.LoadOrCreate("Kem");
            Assert.IsNotNull(old.Daily);
            var d = new DailyService(old, _time, new EventBus(), null, _layout, toLocal: utc => utc);
            Assert.AreEqual(1, d.Streak);
        }
    }
}
