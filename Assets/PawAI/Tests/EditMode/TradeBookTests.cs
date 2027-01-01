using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Economy;
using PawAI.Online;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Sổ thu chi cho máy chủ kiểm (GDD G105) + áp phần sửa của máy chủ. Luật kiểm của máy chủ test ở Server/PawAI.Server.Tests/CheatTests.</summary>
    public class TradeBookTests
    {
        private static readonly DateTime T0 = new DateTime(2027, 1, 5, 3, 0, 0, DateTimeKind.Utc);
        private ManualTimeProvider _time;
        private EventBus _bus;
        private GameConfig _cfg;
        private InMemorySaveService _save;
        private PetService _pets;
        private EconomyService _eco;
        private ShopService _shop;
        private GemWallet _gems;

        [SetUp]
        public void SetUp()
        {
            Features.Reset();
            _time = new ManualTimeProvider(T0);
            _cfg = GameConfig.CreateDefault();
            _save = new InMemorySaveService(new NewtonsoftSerializer());
            Boot();
        }

        private void Boot()
        {
            _bus = new EventBus();
            _pets = new PetService(_time, new SeededRandom(3), _save, _bus, _cfg);
            _pets.LoadOrCreate("Kem");
            _eco = new EconomyService(_pets, new MockAdService(1f), _time, _bus, _cfg);
            _shop = new ShopService(_pets, new HealthService(_pets, _time, _cfg), _eco, _time, _bus, _cfg, null, null, 5);
            _gems = new GemWallet(_pets, _bus);
        }

        private long In(string source) => TradeBook.Find(_pets.Book.In, source)?.Sum ?? 0;
        private long Good(ShopGood g, GoodFlow how) => TradeBook.Find(_pets.Book.Goods, TradeBook.GoodKey(g, how))?.Sum ?? 0;

        [Test]
        public void EveryCoinAndEveryGood_IsWritten_AndAddsUp()
        {
            Assert.IsFalse(_pets.Book.Old, "người mới: sổ có từ đồng đầu tiên");
            _eco.Add(40, "điểm danh ngày 7");
            _eco.Add(5, "thám hiểm 1-1");
            _shop.Buy(ShopGood.Kibble);
            _shop.Take(ShopGood.Kibble);
            _shop.Deliver(ShopGood.StoneAny, 1);
            Assert.IsTrue(_shop.PickStone(AdultForm.Fire));
            Assert.AreEqual(40, In(CoinReasons.CheckIn));
            Assert.AreEqual(5, In(CoinReasons.Hunt));
            Assert.AreEqual(50, _pets.Book.Out);
            Assert.AreEqual(_cfg.Economy.StartCoins + _pets.Book.In.Sum(x => x.Sum) - _pets.Book.Out, _eco.Coins);
            Assert.AreEqual(5, Good(ShopGood.Kibble, GoodFlow.Coin));
            Assert.AreEqual(1, Good(ShopGood.Kibble, GoodFlow.Use));
            Assert.AreEqual(1, Good(ShopGood.StoneFire, GoodFlow.Swap));
            Assert.AreEqual(1, Good(ShopGood.StoneAny, GoodFlow.Use));
            Boot();
            Assert.AreEqual(40, In(CoinReasons.CheckIn), "sổ nằm trong file lưu");
        }

        [Test]
        public void GemSpending_WaitsForNetwork_NothingIsTaken()
        {
            _gems.Refund(150, "test");
            bool online = false;
            _gems.Connected = () => online;
            Assert.AreEqual(ShopRefusal.NeedsNetwork, _shop.CheckBuyWithGems(ShopGood.StoneFire, _gems));
            Assert.AreEqual(ShopRefusal.NeedsNetwork, _shop.BuyWithGems(ShopGood.StoneFire, _gems));
            Assert.AreEqual(150, _gems.Gems);
            online = true;
            Assert.AreEqual(ShopRefusal.None, _shop.BuyWithGems(ShopGood.StoneFire, _gems));
            Assert.AreEqual(50, _pets.Book.GemOut);
            Assert.AreEqual(1, TradeBook.Find(_pets.Book.GemFor, TradeBook.GemGood(ShopGood.StoneFire)).N);
            _gems.Connected = null;   // bản không có máy chủ: như trước
            Assert.AreEqual(ShopRefusal.None, _shop.BuyWithGems(ShopGood.StoneFire, _gems));
        }

        [Test]
        public void OldSave_OpensTheBookMidway()
        {
            _save.TryLoad(PetService.SaveKey, out GameSave g);
            g.Book = null;
            _save.Save(PetService.SaveKey, g);
            Boot();
            Assert.IsTrue(_pets.Book.Old);
        }

        [Test]
        public void Fix_IsADifference_KeepsWhatHappenedMeanwhile_TellsAfterSaving()
        {
            _eco.Add(1000, "điểm danh");
            _shop.Buy(ShopGood.Kibble);
            _pets.Gems.Gems = 70;
            var savedWhenTold = new List<int>();
            _bus.Subscribe<CoinsChanged>(e =>
            {
                _save.TryLoad(PetService.SaveKey, out GameSave g);
                savedWhenTold.Add(g.Gems.Gems);
            });
            int coins = _eco.Coins, food = _shop.Count(ShopGood.Kibble);
            List<string> lines = SaveFixer.Apply(_pets, new SaveFix { Coins = -900, Gems = -70, Goods = new List<GoodFix> { new GoodFix { Good = 0, Delta = -2 }, new GoodFix { Good = 999, Delta = -1 } } }, _bus, T0);
            Assert.AreEqual(coins - 900, _eco.Coins);
            Assert.AreEqual(food - 2, _shop.Count(ShopGood.Kibble));
            Assert.AreEqual(0, _gems.Gems);
            Assert.AreEqual(3, lines.Count);
            CollectionAssert.AreEqual(new[] { 0 }, savedWhenTold, "báo sau khi đã sửa và lưu hết");
            SaveFixer.Apply(_pets, new SaveFix { Coins = -99999 }, _bus, T0);
            Assert.AreEqual(0, _eco.Coins, "không bao giờ âm");
        }

        [Test]
        public void Fix_ForAnotherPet_TouchesNoPet()
        {
            _pets.Current.Growth.GrowthHours = 100;
            SaveFixer.Apply(_pets, new SaveFix { PetId = "bé khác", DropHours = 50, MaxStage = 0 }, _bus, T0);
            Assert.AreEqual(100, _pets.Current.Growth.GrowthHours);
            SaveFixer.Apply(_pets, new SaveFix { PetId = _pets.Current.Id, DropHours = 50 }, _bus, T0);
            Assert.AreEqual(50, _pets.Current.Growth.GrowthHours);
        }

        /// <summary>Thêm chỗ cho Coin mới mà quên đặt nguồn: máy chủ chỉ cho trần rất thấp, người chơi sẽ bị trừ oan. Quét mã nguồn để báo sớm.</summary>
        [Test]
        public void EveryReasonInTheGame_HasASource()
        {
            string root = SourceRoot();
            if (root == null) Assert.Ignore("không thấy mã nguồn");
            var bad = new List<string>();
            int seen = 0;
            foreach (string f in Directory.GetFiles(root, "*.cs", SearchOption.AllDirectories))
                foreach (Match m in Regex.Matches(File.ReadAllText(f), @"(?:[Ww]allet|[Cc]oins|[Ee]co|EconomyService>\(\))\??\.Add\((?:[^()""]|\([^()]*\))*,\s*""([^""]*)"""))
                {
                    seen++;
                    if (CoinReasons.Of(m.Groups[1].Value) == CoinReasons.Other) bad.Add(Path.GetFileName(f) + ": " + m.Groups[1].Value);
                }
            Assert.Greater(seen, 9, "quét được các chỗ cộng Coin");
            Assert.IsEmpty(bad, "thêm nguồn vào CoinReasons và trần ở Server/PawAI.Server/Audit/CoinLimits.cs");
            Assert.AreEqual(CoinReasons.Evolve, CoinReasons.Of("lên Teen"));
            Assert.AreEqual(CoinReasons.Star, CoinReasons.Of("sao Ultimate 2"));
        }

        private static string SourceRoot()
        {
            for (DirectoryInfo d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent)
            {
                string p = Path.Combine(d.FullName, "Assets", "PawAI", "Scripts");
                if (Directory.Exists(p)) return p;
            }
            return null;
        }
    }
}
