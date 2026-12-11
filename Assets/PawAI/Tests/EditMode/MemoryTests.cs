using System;
using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Sổ kỷ niệm (Phase 12.3): những lần đầu tiên, lên cấp tình thân, lớn lên, trò mới, sinh nhật, sổ luôn theo thời gian.</summary>
    public class MemoryTests
    {
        private GardenFixture _f;
        private TestWallet _wallet;
        private BondService _bond;
        private MemoryService _mem;
        private readonly List<PetBirthday> _birthdays = new List<PetBirthday>();
        private int _added;

        [SetUp]
        public void SetUp()
        {
            _f = new GardenFixture();
            _wallet = new TestWallet();
            _bond = new BondService(_f.Pets, _f.Health, _f.Time, _f.Bus, _wallet, null, utc => utc);
            _mem = new MemoryService(_f.Pets, _f.Time, _f.Bus, _wallet);
            _birthdays.Clear();
            _added = 0;
            _f.Bus.Subscribe<PetBirthday>(e => _birthdays.Add(e));
            _f.Bus.Subscribe<MemoryAdded>(e => _added++);
        }

        private int CountOf(MemoryKind kind)
        {
            int n = 0;
            foreach (MemoryEntry e in _mem.Entries)
                if (e.Kind == kind) n++;
            return n;
        }

        [Test]
        public void FirstTimes_RecordedOnce()
        {
            _f.Pets.SetNeedForDebug(NeedType.Satiety, 10f);
            _f.Care.Feed();
            _f.Care.Feed();
            _f.Care.Bathe();
            _f.Care.Stroke();
            _f.Pets.SetNeedForDebug(NeedType.Energy, 40f);
            _f.Care.Sleep();
            Assert.AreEqual(1, CountOf(MemoryKind.FirstFeed));
            Assert.AreEqual(1, CountOf(MemoryKind.FirstBath));
            Assert.AreEqual(1, CountOf(MemoryKind.FirstCuddle));
            Assert.AreEqual(1, CountOf(MemoryKind.FirstSleep));
            Assert.AreEqual(5, _mem.Count, "chào đời + 4 lần đầu");
            Assert.AreEqual(4, _added);
            StringAssert.Contains("Kem", _mem.Text(_mem.Entries[0]));
        }

        [Test]
        public void Refused_NotRecorded()
        {
            _f.Pets.SetNeedForDebug(NeedType.Satiety, 100f);
            Assert.AreEqual(CareResult.Refused, _f.Care.Feed());
            Assert.AreEqual(0, CountOf(MemoryKind.FirstFeed));
        }

        [Test]
        public void FruitAndFavorite_Recorded()
        {
            var farm = new FarmService(_f.Pets, _f.Care, _f.Time, _f.Bus, _wallet);
            Assert.AreEqual(0, farm.InBasket(CropKind.Carrot));
            CropKind fav = _bond.FavoriteFruit;
            _f.Pets.Farm.Basket[(int)fav] = 2;
            _f.Pets.SetNeedForDebug(NeedType.Satiety, 10f);
            farm.Eat(fav);
            farm.Eat(fav);
            Assert.AreEqual(1, CountOf(MemoryKind.FirstFruit));
            Assert.AreEqual(1, CountOf(MemoryKind.FavoriteFruit));
            MemoryEntry e = _mem.Entries[_mem.Count - 1];
            Assert.AreEqual(MemoryKind.FavoriteFruit, e.Kind);
            StringAssert.Contains(CropNames.Of(fav), _mem.Text(e));
        }

        [Test]
        public void BondLevels_Tricks_Evolution_Recorded()
        {
            _bond.AddForDebug(95f);   // Quen thuộc + Thân thiết
            Assert.AreEqual(2, CountOf(MemoryKind.BondLevel));
            var tricks = new TrickService(_f.Pets, _f.Health, _f.Time, _f.Bus, new SeededRandom(3), null, utc => utc);
            tricks.LearnAllForDebug();
            Assert.AreEqual(4, CountOf(MemoryKind.TrickLearned), "Ngồi, Xoay vòng, Nhảy cao, Lăn tròn");
            _f.Pets.AgeForDebug(1.05);
            _f.Time.Advance(TimeSpan.FromMinutes(1));
            _f.Pets.Tick();
            Assert.AreEqual(0, CountOf(MemoryKind.Evolved), "đủ giờ lớn: chờ trong kén");
            Assert.IsTrue(_f.Evo.Evolve());
            Assert.AreEqual(1, CountOf(MemoryKind.Evolved));
            MemoryEntry ev = _mem.Entries[_mem.Count - 1];
            StringAssert.Contains("Child", _mem.Text(ev));
        }

        [Test]
        public void RecoveredAndFirstWin_Recorded()
        {
            PetData p = _f.Pets.Current;
            _f.Pets.PublishHealth(p, HealthStage.Sick, HealthChange.Cured);
            Assert.AreEqual(1, CountOf(MemoryKind.Recovered));
            _f.Bus.Publish(new BattleEnded(0, true));
            Assert.AreEqual(0, CountOf(MemoryKind.FirstWin), "Huấn luyện: không tính");
            _f.Bus.Publish(new BattleEnded(1, true));
            _f.Bus.Publish(new BattleEnded(2, true));
            Assert.AreEqual(1, CountOf(MemoryKind.FirstWin));
        }

        [Test]
        public void Birthday_OneWeek_GiftOnce()
        {
            Assert.AreEqual(7, _mem.NextBirthday(out double left));
            Assert.AreEqual(7.0, left, 0.01);
            _f.Pets.AgeForDebug(6.9);
            _f.Time.Advance(TimeSpan.FromMinutes(1));
            _f.Pets.Tick();
            Assert.AreEqual(0, _birthdays.Count, "chưa tròn 1 tuần");
            _f.Pets.AgeForDebug(0.11);
            _f.Time.Advance(TimeSpan.FromMinutes(1));
            _f.Pets.Tick();
            Assert.AreEqual(1, _birthdays.Count);
            Assert.AreEqual(7, _birthdays[0].Days);
            Assert.AreEqual(_mem.Config.BirthdayCoins[0], _wallet.Coins);
            Assert.AreEqual(1, CountOf(MemoryKind.Birthday));
            _f.Time.Advance(TimeSpan.FromMinutes(5));
            _f.Pets.Tick();
            Assert.AreEqual(1, _birthdays.Count, "không mừng lại");
            Assert.AreEqual(14, _mem.NextBirthday(out _));
            MemoryEntry b = null;
            foreach (MemoryEntry e in _mem.Entries)
                if (e.Kind == MemoryKind.Birthday) b = e;
            StringAssert.Contains("1 tuần tuổi", _mem.Text(b));
            Assert.AreEqual(_f.Pets.Current.BornAtUtc.AddDays(7), b.AtUtc, "ghi đúng ngày tròn tuổi");
        }

        [Test]
        public void Birthday_ManyAtOnce_OnlyLatestCelebrated_AllRecordedInOrder()
        {
            _f.Care.Bathe();   // 1 kỷ niệm "hôm nay"
            _f.Pets.AgeForDebug(31);
            _f.Time.Advance(TimeSpan.FromMinutes(1));
            _f.Pets.Tick();
            Assert.AreEqual(1, _birthdays.Count);
            Assert.AreEqual(30, _birthdays[0].Days);
            Assert.AreEqual(_mem.Config.BirthdayCoins[2], _wallet.Coins, "chỉ quà mốc 1 tháng");
            Assert.AreEqual(3, CountOf(MemoryKind.Birthday));
            for (int i = 1; i < _mem.Count; i++)
                Assert.LessOrEqual(_mem.Entries[i - 1].AtUtc, _mem.Entries[i].AtUtc, "sổ xếp theo thời gian");
            Assert.AreEqual(MemoryKind.Hatched, _mem.Entries[0].Kind);
        }

        [Test]
        public void Log_SortedInsert_FullBookKeepsHatched()
        {
            BondData b = BondRules.NewBond(GardenFixture.T0);
            MemoryLog.Add(b, MemoryKind.FirstBath, GardenFixture.T0.AddDays(2));
            MemoryLog.Add(b, MemoryKind.FirstFeed, GardenFixture.T0.AddDays(1));
            Assert.AreEqual(MemoryKind.FirstFeed, b.Memories[1].Kind);
            Assert.AreEqual(MemoryKind.FirstBath, b.Memories[2].Kind);
            for (int i = 0; i < 100; i++) MemoryLog.Add(b, MemoryKind.NewFlower, GardenFixture.T0.AddDays(3 + i), i, "hoa " + i);
            Assert.AreEqual(MemoryLog.MaxEntries, b.Memories.Count);
            Assert.AreEqual(MemoryKind.Hatched, b.Memories[0].Kind, "giữ dòng chào đời");
            Assert.AreEqual(99, b.Memories[b.Memories.Count - 1].Value);
        }

        [Test]
        public void Texts_AllKinds_AndAges()
        {
            foreach (MemoryKind k in Enum.GetValues(typeof(MemoryKind)))
            {
                string t = MemoryLog.Text(new MemoryEntry { Kind = k, Value = 1, Extra = "Đồi Cỏ Gió" }, "Kem");
                Assert.IsFalse(string.IsNullOrEmpty(t), k.ToString());
            }
            Assert.AreEqual("1 tuần tuổi", MemoryLog.AgeText(7));
            Assert.AreEqual("2 tuần tuổi", MemoryLog.AgeText(14));
            Assert.AreEqual("1 tháng tuổi", MemoryLog.AgeText(30));
            Assert.AreEqual("50 ngày tuổi", MemoryLog.AgeText(50));
            Assert.AreEqual("100 ngày tuổi", MemoryLog.AgeText(100));
            Assert.AreEqual("1 năm tuổi", MemoryLog.AgeText(365));
            StringAssert.Contains("Thân thiết", MemoryLog.Text(new MemoryEntry { Kind = MemoryKind.BondLevel, Value = 2 }, "Kem"));
            StringAssert.Contains("Lăn tròn", MemoryLog.Text(new MemoryEntry { Kind = MemoryKind.TrickLearned, Value = 3 }, "Kem"));
        }

        [Test]
        public void Record_Once_SameValueOnly()
        {
            DateTime now = _f.Time.UtcNow;
            Assert.IsNotNull(MemoryLog.Record(_f.Pets, _f.Bus, now, MemoryKind.NewFriend, 0, "Thỏ Bông", true));
            Assert.IsNull(MemoryLog.Record(_f.Pets, _f.Bus, now, MemoryKind.NewFriend, 0, "Thỏ Bông", true));
            Assert.IsNotNull(MemoryLog.Record(_f.Pets, _f.Bus, now, MemoryKind.NewFriend, 1, "Sóc Nâu", true));
            Assert.AreEqual(2, CountOf(MemoryKind.NewFriend));
        }
    }
}
