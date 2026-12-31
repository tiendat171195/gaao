using System;
using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>
    /// GDD G101 (Dat 31/12: "Chỉ cộng khi lâu không tắm thôi. Đang cộng liên tục, người chơi có thể spam"): tắm chỉ cộng giờ lớn khi cách lần
    /// được cộng trước ≥ 20 giờ; tắm thêm vẫn sạch vẫn vui, không hiện chữ "+15 phút lớn"; tắt mở game không lách được.
    /// </summary>
    public class BathGrowthTests
    {
        private GardenFixture _f;
        private GrowthService _growth;
        private GameConfig _cfg;
        private List<GrowthGained> _shown;   // mỗi sự kiện có Minutes > 0 = 1 chữ bay lên trên đầu bé

        [SetUp]
        public void SetUp()
        {
            _cfg = GameConfig.CreateDefault();
            Open(new GardenFixture());
        }

        [TearDown]
        public void Close() => _growth.Dispose();

        private void Open(GardenFixture f)
        {
            _growth?.Dispose();
            _f = f;
            _shown = new List<GrowthGained>();
            _f.Bus.Subscribe<GrowthGained>(_shown.Add);
            _growth = new GrowthService(_f.Evo, _f.Bus, _cfg);
        }

        /// <summary>Tắt hẳn game rồi mở lại cùng file lưu, cùng đồng hồ.</summary>
        private void Reopen() => Open(new GardenFixture(9, _f.Save, _f.Time));

        /// <summary>Tắm 1 lần, trả số phút lớn được cộng (không tính giờ lớn tự nhiên).</summary>
        private double Bathe()
        {
            double before = _f.Evo.BonusHoursLeftToday;
            Assert.AreEqual(CareResult.Ok, _f.Care.Bathe());
            return (before - _f.Evo.BonusHoursLeftToday) * 60.0;
        }

        private void Wait(double hours)
        {
            _f.Time.Advance(TimeSpan.FromHours(hours));
            foreach (NeedType t in new[] { NeedType.Satiety, NeedType.Energy, NeedType.Mood }) _f.Pets.Care(t, 100f);
        }

        [Test]
        public void BathingOverAndOver_GrowsOnlyOnce()
        {
            Assert.AreEqual(15.0, Bathe(), 1e-6, "lần đầu: được cộng");
            for (int i = 0; i < 40; i++)   // trước 31/12: 32 lần tắm là đầy trần 8 giờ của cả ngày
            {
                _f.Time.Advance(TimeSpan.FromSeconds(20));
                Assert.AreEqual(0.0, Bathe(), 1e-9, "tắm liền tay lần " + (i + 2));
            }
            Assert.AreEqual(1, _shown.Count, "không được cộng thì không hiện chữ, không báo gì");
            Assert.AreEqual(15.0, _shown[0].Minutes, 1e-9);
        }

        [Test]
        public void BathWithoutGrowth_StillCleansAndCheers()
        {
            Bathe();
            _f.Pets.SetNeedForDebug(NeedType.Hygiene, 10f);
            _f.Pets.SetNeedForDebug(NeedType.Mood, 40f);
            Assert.AreEqual(0.0, Bathe(), 1e-9);
            Assert.AreEqual(10f + _f.Cfg.BatheHygiene, _f.Pets.Current.Needs.Hygiene, 0.1f);
            Assert.AreEqual(40f + _f.Cfg.BatheMood, _f.Pets.Current.Needs.Mood, 0.1f);
        }

        [Test]
        public void LongTimeWithoutBath_GrowsAgain()
        {
            Bathe();
            Wait(_cfg.Evolution.GrowBathGapHours - 0.1);
            Assert.AreEqual(0.1, _f.Evo.BathGrowthHoursLeft, 1e-3);
            Assert.AreEqual(0.0, Bathe(), 1e-9, "chưa đủ 20 giờ, dù đã sang ngày mới");
            Wait(0.2);
            Assert.AreEqual(0.0, _f.Evo.BathGrowthHoursLeft, 1e-9);
            Assert.AreEqual(15.0, Bathe(), 1e-6, "lần tắm lỡ ở giữa không bắt chờ lại từ đầu");
            Assert.AreEqual(0.0, Bathe(), 1e-9);
        }

        [Test]
        public void OneBathEveryDay_AlwaysGrows()
        {
            for (int day = 0; day < 6; day++)
            {
                Assert.AreEqual(15.0, Bathe(), 1e-6, "ngày " + day);
                Wait(day % 2 == 0 ? 22 : 25);   // giờ tắm mỗi ngày xê dịch
            }
        }

        [Test]
        public void ClosingTheGame_DoesNotResetTheWait()
        {
            Bathe();   // không gọi Save: cộng giờ lớn tự lưu ngay
            Reopen();
            Assert.AreEqual(20.0, _f.Evo.BathGrowthHoursLeft, 1e-3);
            Assert.AreEqual(0.0, Bathe(), 1e-9, "tắt mở game rồi tắm lại");
            Assert.AreEqual(0, _shown.Count);
            _f.Time.Advance(TimeSpan.FromHours(21));
            Reopen();
            Assert.AreEqual(15.0, Bathe(), 1e-6, "lâu rồi mới mở game: được cộng");
        }

        [Test]
        public void OldSave_AndNewPet_StartReady()
        {
            Assert.IsNull(_f.Pets.Current.Growth.LastBathGrowthUtc, "file lưu cũ không có trường này = null");
            Assert.AreEqual(15.0, Bathe(), 1e-6);
            _f.Pets.CreateNewPet("Mít");
            Assert.AreEqual(0.0, _f.Evo.BathGrowthHoursLeft, "bé mới không chịu giờ chờ của bé cũ");
        }

        [Test]
        public void ClockTurnedBack_WaitsAtMostOneGap()
        {
            _f.Pets.Current.Growth.LastBathGrowthUtc = _f.Time.UtcNow.AddDays(30);   // từng chỉnh giờ máy tới trước rồi trả lại
            Assert.AreEqual(0.0, Bathe(), 1e-9);
            Assert.LessOrEqual(_f.Evo.BathGrowthHoursLeft, 20.0);
            Wait(20.1);
            Assert.AreEqual(15.0, Bathe(), 1e-6);
        }

        [Test]
        public void BathAtTheDailyCap_DoesNotUseUpTheWait()
        {
            _f.Evo.AddGrowth(GrowthSource.Walk, 8 * 60);
            Assert.AreEqual(0.0, Bathe(), 1e-9, "đã đủ 8 giờ thưởng hôm nay");
            Assert.AreEqual(0.0, _f.Evo.BathGrowthHoursLeft, 1e-9, "không được cộng thì chưa tính là lần được cộng");
        }

        [Test]
        public void Gap_IsTheTimeACleanPetTakesToLookDirty()
        {
            float hours = (100f - new ExpressionConfig().DirtyBelowHygiene) / _cfg.Needs.HygieneDecayPerHour;
            Assert.AreEqual(hours, _cfg.Evolution.GrowBathGapHours, 0.01f, "đổi tốc độ bẩn thì xem lại giờ chờ");
        }
    }
}
