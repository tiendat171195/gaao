using System;
using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Economy;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Ví Ngọc Mắt Mèo (GDD G90): tiêu + giao hàng trong 1 lần lưu, trả lại được, bé mất vẫn còn.</summary>
    public class GemTests
    {
        private sealed class Disk : ISaveService
        {
            private readonly InMemorySaveService _in = new InMemorySaveService(new NewtonsoftSerializer());
            public bool Full;
            public int Writes;
            public bool Exists(string key) => _in.Exists(key);
            public bool TryLoad<T>(string key, out T data) => _in.TryLoad(key, out data);
            public void Delete(string key) => _in.Delete(key);
            public void Save<T>(string key, T data)
            {
                if (Full) throw new System.IO.IOException("đầy bộ nhớ");
                Writes++;
                _in.Save(key, data);
            }
        }

        private readonly GameConfig _cfg = GameConfig.CreateDefault();
        private Disk _disk;
        private PetService _pets;
        private GemWallet _gems;
        private List<GemsChanged> _seen;

        [SetUp]
        public void SetUp()
        {
            _disk = new Disk();
            Boot();
        }

        private void Boot()
        {
            var bus = new EventBus();
            _pets = new PetService(new ManualTimeProvider(new DateTime(2026, 12, 26, 3, 0, 0, DateTimeKind.Utc)), new SeededRandom(7), _disk, bus, _cfg);
            _pets.LoadOrCreate("Kem");
            _gems = new GemWallet(_pets, bus);
            _seen = new List<GemsChanged>();
            bus.Subscribe<GemsChanged>(e => _seen.Add(e));
        }

        [Test]
        public void Spend_And_Grant_AreOneSave()
        {
            Assert.AreEqual(0, _gems.Gems, "người mới không có Ngọc");
            Assert.IsFalse(_gems.TrySpend(1, "x", () => Assert.Fail("thiếu Ngọc thì không giao")));
            _gems.Refund(120, "test");
            int writes = _disk.Writes;
            Assert.IsTrue(_gems.TrySpend(100, "thẻ VIP", () => _pets.Bag.Used = 77));
            Assert.AreEqual(writes + 1, _disk.Writes, "trừ Ngọc và giao hàng cùng 1 lần lưu");
            Assert.AreEqual(-100, _seen[_seen.Count - 1].Delta);
            Boot();
            Assert.AreEqual(20, _gems.Gems);
            Assert.AreEqual(77, _pets.Bag.Used);
            Assert.AreEqual(120, _pets.Gems.Got);
            Assert.AreEqual(100, _pets.Gems.Spent);
        }

        [Test]
        public void SaveFails_NothingSpent_NothingGranted()
        {
            _gems.Refund(60, "test");
            _seen.Clear();
            bool vip = false;
            _disk.Full = true;
            Assert.IsFalse(_gems.TrySpend(50, "thẻ VIP", () => vip = true, () => vip = false));
            _disk.Full = false;
            Assert.AreEqual(60, _gems.Gems);
            Assert.AreEqual(0, _pets.Gems.Spent);
            Assert.IsFalse(vip);
            Assert.IsEmpty(_seen);
        }

        [Test]
        public void Gems_SurviveDeath_AndNeverMixWithCoins()
        {
            _gems.Refund(50, "test");
            int coins = _pets.Wallet.Coins;
            _pets.SetNeglectForDebug(_cfg.Health.DeathAfterHours + 1);
            Assert.IsFalse(_pets.HasPet);
            _pets.MakeEggReadyForDebug();
            _pets.HatchEgg("Miu");
            Boot();
            Assert.AreEqual(50, _gems.Gems);
            Assert.AreEqual(coins, _pets.Wallet.Coins);
            Assert.Throws<ArgumentOutOfRangeException>(() => _gems.TrySpend(-5, "x"));
        }
    }
}
