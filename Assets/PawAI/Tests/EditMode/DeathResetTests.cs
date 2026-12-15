using System;
using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>
    /// Bé mất thì cả game về lại từ đầu cho bé mới (Dat, 13/12): reset săn quái + sổ tay, rank, chuỗi quà ngày, vườn rau, đi dạo,
    /// bộ não. Chỉ giữ Coin, đồ đã mua, thức ăn, hạt giống (+ bia mộ, trứng).
    /// </summary>
    public class DeathResetTests
    {
        private static readonly DateTime T0 = new DateTime(2026, 12, 13, 8, 0, 0, DateTimeKind.Utc);
        private ManualTimeProvider _time;
        private GameConfig _cfg;
        private InMemorySaveService _save;
        private PetService _pets;

        [SetUp]
        public void SetUp()
        {
            _time = new ManualTimeProvider(T0);
            _cfg = GameConfig.CreateDefault();
            _save = new InMemorySaveService(new NewtonsoftSerializer());
            _pets = new PetService(_time, new SeededRandom(41), _save, new EventBus(), _cfg);
            _pets.LoadOrCreate("Kem");
        }

        private void Die() => _pets.SetNeglectForDebug(_cfg.Health.DeathAfterHours + 1);

        [Test]
        public void Death_ResetsEverything_KeepsCoinsItemsFood()
        {
            // tiến độ của bé cũ
            _pets.Adventure.Stars.AddRange(new[] { 3, 3, 2 });
            _pets.Adventure.Kills.Add(40);
            _pets.Adventure.BookLevel.Add(3);
            _pets.Adventure.Wins = 9;
            _pets.Rank.Elo = 1400;
            _pets.Rank.Wins = 12;
            _pets.Rank.SeasonPeakElo = 1450;
            _pets.Rank.LastSeasonTier = RankTier.Gold;
            _pets.Daily.Streak = 5;
            _pets.Daily.LastLoginDay = "2026-12-13";
            _pets.Daily.GiftClaimed = true;
            FarmData farm = _pets.Farm;
            farm.Plots.Add(new PlotState { Planted = true, GrownHours = 5 });
            farm.Seeds.AddRange(new[] { 2, 1 });
            farm.Basket.AddRange(new[] { 4, 0, 1 });
            farm.Dishes.Add(2);
            farm.Cooked.Add(3);
            farm.Harvests = 7;
            _pets.Walk.Keepsakes.Add(1);
            _pets.Walk.Trips = 6;
            _pets.Wallet.Coins = 777;
            _pets.Cosmetics.Accessories.Add(AccessoryKind.Bow);
            _pets.Cosmetics.Equipped = AccessoryKind.Bow;
            _pets.Cosmetics.Toys.Add(ToyKind.Ball);
            BrainData oldBrain = _pets.Current.Brain;
            oldBrain.Memories.Add(new BrainMemory { Day = "2026-12-12", Text = "bạn cho ăn cá", Weight = 5 });
            while (oldBrain.FeedHours.Count < 24) oldBrain.FeedHours.Add(0);
            oldBrain.FeedHours[19] = 6;
            oldBrain.Combat.Fights = 8;
            _pets.Save();

            Die();
            Assert.IsFalse(_pets.HasPet);

            // reset
            Assert.AreEqual(0, _pets.Adventure.Stars.Count, "săn quái về 1-1");
            Assert.AreEqual(0, _pets.Adventure.Kills.Count, "sổ tay quái về 0");
            Assert.AreEqual(0, _pets.Adventure.BookLevel.Count);
            Assert.AreEqual(0, _pets.Adventure.Wins);
            Assert.AreEqual(_cfg.Rank.StartElo, _pets.Rank.Elo, "rank về như người mới");
            Assert.AreEqual(0, _pets.Rank.Wins);
            Assert.AreEqual(_cfg.Rank.StartElo, _pets.Rank.SeasonPeakElo);
            Assert.AreEqual(RankTier.None, _pets.Rank.LastSeasonTier);
            Assert.IsTrue(_pets.RankResetPending);
            Assert.AreEqual(0, _pets.Daily.Streak, "chuỗi quà ngày bắt đầu lại");
            Assert.IsTrue(_pets.Daily.GiftClaimed, "quà hôm nay đã nhận thì không nhận lại trong ngày");
            Assert.AreEqual(0, farm.Plots.Count, "luống rau về trống");
            Assert.AreEqual(0, farm.Harvests);
            Assert.AreEqual(0, farm.Cooked.Count, "sổ công thức về 0");
            Assert.AreEqual(0, _pets.Walk.Keepsakes.Count, "kỷ vật / đi dạo về 0");
            Assert.AreEqual(0, _pets.Walk.Trips);

            // giữ
            Assert.AreEqual(777, _pets.Wallet.Coins, "Coin giữ");
            CollectionAssert.Contains(_pets.Cosmetics.Accessories, AccessoryKind.Bow, "phụ kiện đã mua giữ");
            CollectionAssert.Contains(_pets.Cosmetics.Toys, ToyKind.Ball, "đồ chơi giữ");
            CollectionAssert.AreEqual(new[] { 2, 1 }, farm.Seeds, "hạt giống giữ");
            CollectionAssert.AreEqual(new[] { 4, 0, 1 }, farm.Basket, "quả trong giỏ (thức ăn) giữ");
            CollectionAssert.AreEqual(new[] { 2 }, farm.Dishes, "hộp món đã nấu (thức ăn) giữ");
            Assert.AreEqual(1, _pets.Memorials.Count, "bia mộ bé cũ");
            Assert.IsNotNull(_pets.Egg);

            // bé mới: bộ não mới tinh; mở lại app vẫn đúng
            _pets.MakeEggReadyForDebug();
            PetData baby = _pets.HatchEgg("Miu");
            Assert.AreNotSame(oldBrain, baby.Brain);
            Assert.AreEqual(0, baby.Brain.Memories.Count, "bé mới không nhớ chuyện của bé cũ");
            int feeds = 0;
            foreach (int h in baby.Brain.FeedHours) feeds += h;
            Assert.AreEqual(0, feeds, "thói quen giờ cho ăn học lại từ đầu");
            Assert.AreEqual(0, baby.Brain.Combat.Fights, "trí nhớ trận đấu mới");

            var again = new PetService(_time, new SeededRandom(42), _save, new EventBus(), _cfg);
            again.LoadOrCreate("Miu");
            Assert.AreEqual("Miu", again.Current.Name);
            Assert.AreEqual(0, again.Adventure.Stars.Count);
            Assert.AreEqual(_cfg.Rank.StartElo, again.Rank.Elo);
            Assert.AreEqual(777, again.Wallet.Coins);
            Assert.AreEqual(0, again.Current.Brain.Memories.Count);
        }

        [Test]
        public void Death_NoServer_PendingFlagClearsWhenSet()
        {
            Die();
            Assert.IsTrue(_pets.RankResetPending);
            _pets.RankResetPending = false;
            var again = new PetService(_time, new SeededRandom(43), _save, new EventBus(), _cfg);
            again.LoadOrCreate("Kem");
            Assert.IsFalse(again.RankResetPending, "đã báo máy chủ thì lưu lại cờ false");
        }
    }
}
