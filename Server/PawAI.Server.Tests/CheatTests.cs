using System;
using System.Linq;
using NUnit.Framework;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Economy;
using PawAI.Online;
using PawAI.Pet;

namespace PawAI.Server.Tests
{
    /// <summary>Chống sửa dữ liệu (GDD G105): thử từng kiểu gian lận, và người chơi thật thà thì không bị đụng tới.</summary>
    public class CheatTests
    {
        private Bench _b;

        [SetUp] public void SetUp() { Features.Reset(); _b = new Bench(); }
        [TearDown] public void TearDown() => _b.Dispose();

        /// <summary>Tổng trần 1 ngày của mọi nguồn không cần trận thắng thật. Gian lận khéo nhất cũng chỉ được nhận trước 1 ngày, hôm sau bị trừ vào trần.</summary>
        private static int DayCaps => CoinLimits.PerDay(GameConfig.CreateDefault()).Where(x => x.Key != CoinReasons.Pvp).Sum(x => x.Value);

        private Phone Started(int days = 2)
        {
            var p = new Phone(_b);
            p.Clean("người mới");
            for (int i = 0; i < days; i++)
            {
                p.BusyDay();
                p.Live(24);
                p.Clean("ngày " + i);
            }
            return p;
        }

        // ------------------------------------------------------------------ người chơi thật thà

        [Test]
        public void Honest_BusiestPlayer_60Days_NeverTouched()
        {
            var p = new Phone(_b);
            for (int day = 0; day < 60; day++)
            {
                p.BusyDay();
                if (day % 3 != 1) p.Clean("ngày " + day + " giữa ngày");
                p.Live(24);
                p.Clean("ngày " + day);
            }
            Assert.AreEqual(EvolutionStage.Ultimate, p.Evo.Stage);
            Ledger l = _b.Store.GetLedger(p.Id);
            Assert.AreEqual(p.Eco.Coins, l.Coins, "số đã công nhận đúng bằng ví");
            Assert.AreEqual(EvolutionStage.Ultimate, l.Verified.Stage);
            Assert.IsEmpty(p.Facts());
        }

        [TestCase(1)] [TestCase(10)] [TestCase(40)] [TestCase(200)]
        public void Honest_OfflineForDays_EverythingCounts(int days)
        {
            Phone p = Started();
            for (int d = 0; d < days; d++)
            {
                p.BusyDay(0);   // không mạng thì không có 1vs1
                p.Live(24);
            }
            int coins = p.Eco.Coins;
            p.Clean(days + " ngày không mạng");
            Assert.AreEqual(coins, p.Eco.Coins);
            Assert.AreEqual(coins, _b.Store.GetLedger(p.Id).Coins);
        }

        [Test]
        public void Honest_NewPlayer_FirstWeeksOffline_ThenConnects()
        {
            var p = new Phone(_b);
            for (int d = 0; d < 20; d++)
            {
                p.BusyDay(0);
                p.Live(24);
            }
            p.Clean("20 ngày đầu không mạng");
        }

        [TestCase(-26)] [TestCase(-5)] [TestCase(5)] [TestCase(13)]
        public void Honest_PhoneClockWrong_ByHours(int hours)
        {
            var p = new Phone(_b) { Skew = TimeSpan.FromHours(hours) };
            p.Sync();
            p.Boot();
            for (int d = 0; d < 12; d++)
            {
                p.BusyDay(0);
                p.Live(24);
                if (d % 4 == 3) p.Clean("lệch " + hours + " giờ, ngày " + d);
            }
        }

        [Test]
        public void Honest_PetDiesOffline_ItsEarningsStillCount_NewPetStartsClean()
        {
            Phone p = Started(8);
            p.BusyDay(0);
            p.Live(24 * 16, care: false);   // bỏ bê tới lúc bé mất
            Assert.IsFalse(p.Pets.HasPet);
            p.Live(30);
            Assert.IsNotNull(p.Pets.HatchEgg("Mít"));
            for (int d = 0; d < 9; d++)
            {
                p.BusyDay(0);
                p.Live(24);
            }
            p.Clean("bé cũ mất, bé mới 9 ngày, chưa nối lần nào");
            Assert.AreEqual(p.Pets.Current.Id, _b.Store.GetLedger(p.Id).Pet.Marks.Id);
            p.BusyDay();
            p.Live(24);
            p.Clean("chơi tiếp");
        }

        [Test]
        public void Honest_LostReplies_SameResult()
        {
            Phone p = Started();
            for (int i = 0; i < 5; i++)
            {
                p.BusyDay();
                Assert.IsNull(p.Send(heard: false).Fix, p.Facts());   // máy chủ nhận rồi, máy không nghe được
                p.Live(24);
            }
            p.Clean("nghe lại được");
            Assert.AreEqual(p.Eco.Coins, _b.Store.GetLedger(p.Id).Coins);
        }

        [Test]
        public void Honest_OldSave_FromBeforeTheBook_KeepsEverything()
        {
            Phone p = Started(25);
            int coins = p.Eco.Coins;
            string key = _b.Paid(p.Id);
            p.Gems.Refund(110, "mua", () => p.Pets.Purchases.Add(key));
            var q = new Phone(_b, "Kem", p.Save);   // cùng file lưu nhưng máy chủ chưa từng kiểm (bản game cũ chỉ cất)
            string key2 = _b.Paid(q.Id);
            q.Hack(g => { g.Book = null; g.Purchases.Keys[0] = key2; });
            Assert.IsTrue(q.Pets.Book.Old);
            q.Clean("file lưu cũ");
            Assert.AreEqual(coins, q.Eco.Coins);
            Assert.AreEqual(110, q.Gems.Gems);
            for (int d = 0; d < 5; d++)
            {
                q.BusyDay();
                q.Live(24);
                q.Clean("chơi tiếp sau khi lên bản mới");
            }
        }

        [Test]
        public void Honest_BuysGemsAndSpends_RefundFollowsTheWallet()
        {
            Phone p = Started();
            string key = _b.Paid(p.Id, StoreProducts.Gems240);
            p.Clean("đã trả tiền mà máy chưa giao: không báo lệch");
            p.Gems.Refund(240, "mua", () => p.Pets.Purchases.Add(key));
            Assert.IsTrue(p.Pass.BuyVip());
            Assert.AreEqual(ShopRefusal.None, p.Shop.BuyWithGems(ShopGood.StoneWater, p.Gems));
            Assert.IsTrue(p.Pass.ClaimAll().Count >= 0);
            p.Clean("mua VIP + đá");
            Assert.AreEqual(90, _b.Store.GetLedger(p.Id).Gems);
            _b.Store.SetRefunded(key, true, _b.Time.UtcNow);
            p.Clean("cửa hàng hoàn tiền, máy chưa biết");
            p.Pets.Gems.Gems -= 90;
            p.Pets.Purchases.Refunded.Add(new RefundedOrder { Key = key, Taken = 90 });
            p.Clean("máy đã thu lại");
            Assert.AreEqual(0, _b.Store.GetLedger(p.Id).Gems);
            p.Gems.Refund(90, "hủy hoàn tiền", () => p.Pets.Purchases.Refunded.Clear());
            p.Clean("hủy hoàn tiền");
            Assert.AreEqual(90, _b.Store.GetLedger(p.Id).Gems);
        }

        // ------------------------------------------------------------------ gian lận

        [Test]
        public void Cheat_AddedCoins_ArePulledBack_TheRestStays()
        {
            Phone p = Started();
            int real = p.Eco.Coins, food = p.Shop.FoodLeft;
            string pet = p.Pets.Current.Id;
            p.Hack(g => g.Wallet.Coins += 50000);
            SaveReply r = p.Send();
            Assert.AreEqual(-50000, r.Fix.Coins);
            Assert.AreEqual(real, p.Eco.Coins);
            Assert.AreEqual(food, p.Shop.FoodLeft);
            Assert.AreEqual(pet, p.Pets.Current.Id, "không đụng tới bé");
            p.Clean("sửa xong thì thôi");
        }

        [Test]
        public void Cheat_AddedCoins_WithForgedBook_LimitedToADaysWorth()
        {
            Phone p = Started();
            int real = p.Eco.Coins;
            foreach (string source in new[] { "checkin", "tower", "evolve", "star", "dev", "lạ hoắc", "pass", "pvp", "birthday" })
                p.Hack(g =>
                {
                    g.Wallet.Coins += 5000;
                    g.Book.In.Add(new BookLine { K = source, N = 1, Sum = (TradeBook.Find(g.Book.In, source)?.Sum ?? 0) + 5000 });
                    g.Book.In.RemoveAll(x => x.K == source && x != TradeBook.Find(g.Book.In.AsEnumerable().Reverse().ToList(), source));
                });
            p.Send();
            Assert.LessOrEqual(p.Eco.Coins, real + 2 * DayCaps, "nhiều nhất bằng phần chưa nhận trong ngày: " + p.Facts());
            p.Clean("sửa xong thì thôi");
            for (int i = 0; i < 10; i++)
            {
                p.Hack(g => { g.Wallet.Coins += 5000; TradeBook.Find(g.Book.In, "checkin").Sum += 5000; });
                p.Send();
            }
            Assert.LessOrEqual(p.Eco.Coins, real + 2 * DayCaps, "gửi bao nhiêu lần trong ngày cũng vậy");
        }

        [Test]
        public void Cheat_CoinsSpentBeforeSending_GoodsGoBack()
        {
            Phone p = Started();
            int stones = p.Shop.Count(ShopGood.StoneShadow);
            p.Hack(g => g.Wallet.Coins += 9000);
            while (p.Shop.Buy(ShopGood.StoneShadow) == ShopRefusal.None) { }
            Assert.Greater(p.Shop.Count(ShopGood.StoneShadow), stones);
            p.Send();
            Assert.AreEqual(stones, p.Shop.Count(ShopGood.StoneShadow), p.Facts());
            p.Clean("sửa xong thì thôi");
        }

        [Test]
        public void Cheat_GoodsAddedToBag_AreRemoved()
        {
            Phone p = Started();
            int pate = p.Shop.Count(ShopGood.Pate);
            p.Hack(g => { Fill(g); g.Bag.Counts[(int)ShopGood.StoneFire] += 5; g.Bag.Counts[(int)ShopGood.Pate] += 20; });
            SaveReply r = p.Send();
            Assert.AreEqual(2, r.Fix.Goods.Count);
            Assert.AreEqual(pate, p.Shop.Count(ShopGood.Pate));
            p.Clean("sửa xong thì thôi");

            p.Hack(g =>   // khai là đã mua mà không ghi chi
            {
                Fill(g);
                g.Bag.Counts[(int)ShopGood.StoneFire] += 5;
                g.Book.Goods.RemoveAll(x => x.K == "31:0");
                g.Book.Goods.Add(new BookLine { K = "31:0", N = 5, Sum = 5 + (_b.Store.GetLedger(p.Id).Goods.TryGetValue("31:0", out long v) ? v : 0) });
            });
            int before = p.Shop.Count(ShopGood.StoneFire);
            p.Send();
            Assert.LessOrEqual(p.Shop.Count(ShopGood.StoneFire), before - 4, p.Facts());
        }

        [Test]
        public void Cheat_Gems_Vip_Stones_WithoutPaying_AreAllRejected()
        {
            Phone p = Started();
            p.Hack(g => g.Gems = new GemData { Gems = 9999, Got = 9999 });
            Assert.IsTrue(p.Pass.BuyVip());
            p.Shop.BuyWithGems(ShopGood.StoneLight, p.Gems);
            p.Pass.ClaimAll();
            p.Send();
            Assert.AreEqual(0, p.Gems.Gems);
            Assert.IsFalse(p.Pass.Vip, p.Facts());
            Assert.AreEqual(0, p.Shop.Count(ShopGood.StoneLight));
            Assert.IsEmpty(p.Pass.Season.Paid, "quà VIP đã nhận cũng gỡ");
            p.Clean("sửa xong thì thôi");

            p.Hack(g => { g.Gems.Gems = 110; g.Purchases = new PurchaseLedger(); g.Purchases.Add("google:tự bịa"); });
            p.Send();
            Assert.AreEqual(0, p.Gems.Gems, "đơn tự bịa");
        }

        [Test]
        public void Cheat_SomeoneElsesOrder_GivesNothing()
        {
            Phone a = Started(1), b = new Phone(_b, "Bơ");
            b.Clean("người mới");
            string key = _b.Paid(a.Id);
            b.Hack(g => { g.Gems = new GemData { Gems = 110 }; g.Purchases = new PurchaseLedger(); g.Purchases.Add(key); });
            b.Send();
            Assert.AreEqual(0, b.Gems.Gems);
        }

        [Test]
        public void Cheat_Stars_BeyondThePet_AreDropped_NoCoins()
        {
            Phone p = Started(1);
            Assert.Less(p.Evo.Stage, EvolutionStage.Teen + 1);
            int real = p.Eco.Coins, had = p.Tower.Highest;
            p.Tower.SetAllForDebug(100, 3);
            p.Hunt.SetAllForDebug(3);
            p.Eco.Add(900, "leo tháp Tầng 100");
            SaveReply r = p.Send();
            Assert.IsNotNull(r.Fix, p.Facts());
            Assert.Greater(r.Fix.Tower.Count, 40, p.Facts());
            Assert.Less(p.Tower.Highest, 50, "chỉ còn tầng vừa tầm");
            Assert.LessOrEqual(p.Hunt.Stages.Count(s => p.Hunt.StarsOf(p.Hunt.Stages.ToList().IndexOf(s)) > 0), 30, "map 4 trở lên cần bé có hệ");
            Assert.Less(p.Eco.Coins - real, 900);
            p.Clean("sửa xong thì thôi");

            p.Hack(g => { while (g.Tower.Stars.Count < 60) g.Tower.Stars.Add(0); g.Tower.Stars[59] = 3; });   // nhảy cóc
            Assert.IsNotNull(p.Send().Fix);
            Assert.Less(p.Tower.StarsOf(60), 1);
        }

        [Test]
        public void Cheat_GrowthAndStage_FollowRealTime()
        {
            Phone p = Started(1);
            double real = p.Pets.Current.Growth.GrowthHours;
            p.Hack(g => { g.Pet.Growth.GrowthHours = 900; g.Pet.Growth.Stage = EvolutionStage.Ultimate; g.Pet.Growth.Form = AdultForm.Fire; });
            p.Send();
            Assert.Less(p.Pets.Current.Growth.GrowthHours, real + 48);
            Assert.LessOrEqual(p.Evo.Stage, EvolutionStage.Teen, p.Facts());
            p.Clean("sửa xong thì thôi");
            p.Hack(g => g.Pet.Growth.Stage = EvolutionStage.Adult);
            Assert.AreEqual((int)p.Send().Fix.MaxStage, (int)p.Evo.Stage);
        }

        [Test]
        public void Cheat_PhoneClockForward_30Days_NoGain()
        {
            Phone p = Started();
            int coins = p.Eco.Coins;
            double growth = p.Pets.Current.Growth.GrowthHours;
            for (int d = 0; d < 30; d++)   // tắt mạng, chỉnh giờ tới từng ngày, nhận quà từng ngày
            {
                p.Skew += TimeSpan.FromDays(1);
                p.Sync();
                p.Pets.Tick();
                foreach (NeedType n in new[] { NeedType.Satiety, NeedType.Hygiene, NeedType.Energy, NeedType.Mood }) p.Pets.Care(n, 100f);
                if (p.Evo.IsEvolutionPending) p.Evo.Evolve();
                p.Daily.ClaimGift();
                for (int i = 0; i < p.Daily.DigSpots.Count; i++) p.Daily.Dig(i, p.Daily.DigSpots[i]);
                for (int i = 0; i < 8; i++) p.Eco.Add(3, "hiểu ý bé");
            }
            p.Skew = TimeSpan.Zero;   // nối mạng: có giờ máy chủ
            p.Sync();
            p.Send();
            Assert.LessOrEqual(p.Eco.Coins, coins + 90 + 250, "thêm nhiều nhất phần 1 ngày + quà lên giai đoạn: " + p.Facts());
            Assert.Less(p.Pets.Current.Growth.GrowthHours, growth + 48);
            Assert.LessOrEqual(p.Pets.Current.LastSimulatedUtc, p.Clock.UtcNow, "bé không đứng yên chờ đồng hồ");
            p.Live(24);
            p.Clean("chơi tiếp bình thường");
        }

        [Test]
        public void Cheat_PassPoints_AndClaims()
        {
            Phone p = Started();
            int points = p.Pass.Points;
            p.Hack(g => g.Pass.Seasons.Last().Points = 3000);
            int got = p.Pass.ClaimAll().Count;
            Assert.Greater(got, 3);
            p.Send();
            Assert.LessOrEqual(p.Pass.Points, points + 2 * (70 + 400));
            Assert.LessOrEqual(p.Pass.Season.Free.DefaultIfEmpty(0).Max(), PassConfig.LevelOf(p.Pass.Points), p.Facts());
            p.Clean("sửa xong thì thôi");
        }

        [Test]
        public void Cheat_PvpCoins_NeedRealWins()
        {
            Phone p = Started(1);
            p.Live(24);
            p.Clean("nghỉ 1 ngày");
            int real = p.Eco.Coins;
            for (int i = 0; i < 5; i++) p.Eco.Add(14, "thắng PvP");
            p.Send();
            Assert.AreEqual(real, p.Eco.Coins, p.Facts());
        }

        [Test]
        public void Honest_VisitsParkAndFriendlyDuels_NothingIsPulledBack()   // G103 + G108 chạy chung với G105
        {
            Phone p = Started(1);
            for (int day = 0; day < 10; day++)
            {
                p.BusyDay();
                for (int i = 0; i < 6; i++)
                {
                    bool won = i % 2 == 0;
                    if (won) _b.Won(p.Id, true);
                    p.Bus.Publish(new BattleEnded((int)BattleMode.BotFight, won, false, false));   // đấu giao hữu tính như đấu tập
                    p.Pets.Spend(NeedType.Energy, ParkRewards.Energy(5, 8));
                    p.Pets.Care(NeedType.Mood, ParkRewards.Mood(5, 8, 0f));
                }
                p.Live(24);
                p.Clean("ngày đi chơi " + day);
            }
        }

        [Test]
        public void Cheat_FriendlyWins_DoNotPayForPvpCoins()   // 2 bạn nhường nhau thắng giao hữu rồi sửa file khai là thắng đấu hạng
        {
            Phone p = Started(1);
            p.Live(24);
            p.Clean("nghỉ 1 ngày");
            int real = p.Eco.Coins, coin = p.Cfg.Economy.PvpWinCoins;
            for (int i = 0; i < 5; i++)
            {
                _b.Won(p.Id, true);
                p.Eco.Add(coin, "thắng PvP");
            }
            p.Send();
            Assert.AreEqual(real, p.Eco.Coins, p.Facts());
            p.Live(24);   // có thể có thêm Coin của mốc lớn lên
            real = p.Eco.Coins;
            _b.Won(p.Id);
            p.Eco.Add(coin, "thắng PvP");
            p.Clean("thắng đấu hạng thật thì được đủ");
            Assert.AreEqual(real + coin, p.Eco.Coins);
        }

        [Test]
        public void Cheat_ReplayAndReorder_OldPackets_ChangeNothing()
        {
            Phone p = Started();
            SavePut old = p.Packet();
            p.BusyDay();
            p.Live(24);
            p.Clean("ngày 3");
            string now = _b.Store.GetSave(p.Id).Data;
            int coins = _b.Store.GetLedger(p.Id).Coins;
            Assert.AreEqual(PutResult.Forked, _b.Keeper.Put(p.Id, old, _b.Time.UtcNow, out _), "gói cũ gửi lại");
            old.BaseRevision = p.Revision;   // khai là nối tiếp bản mới nhất
            _b.Keeper.Put(p.Id, old, _b.Time.UtcNow, out SaveReply r);
            Assert.LessOrEqual(_b.Store.GetLedger(p.Id).Coins, coins + 250);
            Assert.AreNotEqual(now, null);
            for (int i = 0; i < 20; i++)
            {
                old.BaseRevision = r.Revision;
                old.Id = Guid.NewGuid().ToString("N");
                _b.Keeper.Put(p.Id, old, _b.Time.UtcNow, out r);
            }
            Assert.LessOrEqual(_b.Store.GetLedger(p.Id).Coins, coins + 250, "gửi 20 lần không cộng dồn");
        }

        [Test]
        public void Cheat_ResetBookEveryTime_IsLimitedPerDay()
        {
            Phone p = Started();
            int real = p.Eco.Coins;
            for (int i = 0; i < 15; i++)
            {
                p.Hack(g => { g.Book = new TradeBook { Old = true, SinceUtc = _b.Time.UtcNow.AddSeconds(i) }; g.Wallet.Coins += 3000; });
                p.Send();
            }
            Assert.LessOrEqual(p.Eco.Coins, real + 2 * Auditor.OpenPerDay, p.Facts());
        }

        [Test]
        public void Cheat_NewAccount_FakeOldSave_IsCapped()
        {
            var p = new Phone(_b);
            p.Hack(g =>
            {
                g.Book = null;
                g.Wallet = new WalletData { Coins = 999999 };
                g.Gems = new GemData { Gems = 5000 };
                g.Pet.Growth.GrowthHours = 2000;
                g.Pet.Growth.Stage = EvolutionStage.Ultimate;
            });
            p.Send();
            Assert.LessOrEqual(p.Eco.Coins, 200 + Auditor.OpenPerDay * Auditor.OpenDays + 2000);
            Assert.AreEqual(0, p.Gems.Gems);
            Assert.LessOrEqual(p.Evo.Stage, EvolutionStage.Child, "bé mới sinh: " + p.Facts());
        }

        [Test]
        public void RestoredPhoneBackup_ServerCopyWins_NothingLost()
        {
            Phone p = Started();
            string backup = p.Json.Serialize(Load(p));
            long revision = p.Revision;
            var known = p.Known.ToList();
            p.BusyDay();
            p.Live(24);
            p.Clean("chơi tiếp");
            p.Save.Save(PetService.SaveKey, p.Json.Deserialize<GameSave>(backup));   // điện thoại mới khôi phục bản sao lưu 1 ngày trước
            p.Revision = revision;
            p.Known = known;
            p.Boot();
            SavePut put = p.Packet();
            string newest = _b.Store.GetSave(p.Id).Data;
            Assert.AreEqual(PutResult.Forked, _b.Keeper.Put(p.Id, put, _b.Time.UtcNow, out _));
            Assert.AreEqual(newest, _b.Store.GetSave(p.Id).Data, "bản mới trên máy chủ còn nguyên");
        }

        private static void Fill(GameSave g)
        {
            while (g.Bag.Counts.Count < 40) g.Bag.Counts.Add(0);
        }

        private static GameSave Load(Phone p)
        {
            p.Pets.Save();
            p.Save.TryLoad(PetService.SaveKey, out GameSave g);
            return g;
        }

        // ------------------------------------------------------------------ vận hành

        [Test]
        public void Observe_RecordsButChangesNothing_ThenEnforce_StartsFromThere()
        {
            _b.Options.Verify = VerifyMode.Observe;
            Phone p = Started(1);
            p.Hack(g => g.Wallet.Coins += 50000);
            int coins = p.Eco.Coins;
            Assert.IsNull(p.Send().Fix);
            StringAssert.Contains("Coin", p.Facts());
            Assert.AreEqual(coins, p.Eco.Coins);
            _b.Options.Verify = VerifyMode.Enforce;
            p.Clean("bật lại: lấy số đang có làm mốc, không phạt chuyện cũ");
        }

        [Test]
        public void DevBuild_OnlyFreeWhenServerAllows_TrustWorksOnce()
        {
            Phone p = Started(1);
            p.Dev = true;
            p.Hack(g => g.Wallet.Coins += 50000);
            Assert.IsNotNull(p.Send().Fix, "máy chủ thật không tin lời khai là bản Dev");
            _b.Options.AllowDev = true;
            p.Hack(g => g.Wallet.Coins += 50000);
            p.Clean("máy chủ thử");
            _b.Options.AllowDev = false;
            p.Hack(g => g.Wallet.Coins += 700);
            Assert.IsTrue(_b.Store.TrustNext(p.Id, _b.Time.UtcNow));
            p.Clean("được tin 1 lần");
            p.Hack(g => g.Wallet.Coins += 700);
            Assert.AreEqual(-700, p.Send().Fix.Coins);
        }

        [Test]
        public void OldBuild_IsStoredUnchecked_ThenUpgrades()
        {
            Phone p = new Phone(_b);
            for (int i = 0; i < 3; i++)
            {
                p.BusyDay();
                p.Live(24);
                SavePut put = p.Packet(g => { g.Book = null; g.Gone = null; });
                put.Id = null;
                put.Known = null;
                Assert.AreEqual(PutResult.Ok, _b.Keeper.Put(p.Id, put, _b.Time.UtcNow, out SaveReply r));
                Assert.IsFalse(r.Checked);
                p.Revision = r.Revision;
            }
            p.Hack(g => g.Book = null);
            p.Clean("lên bản mới");
        }

        [Test]
        public void DatabaseFromTheOldServer_IsUpgraded_SaveKept()
        {
            string dir = System.IO.Path.Combine(System.IO.Path.GetTempPath(), "pawai-old-" + Guid.NewGuid().ToString("N")), path = System.IO.Path.Combine(dir, "pawai.db");
            System.IO.Directory.CreateDirectory(dir);
            using (var db = new Microsoft.Data.Sqlite.SqliteConnection("Data Source=" + path + ";Pooling=False"))
            {
                db.Open();
                using (var cmd = db.CreateCommand())
                {
                    cmd.CommandText = @"CREATE TABLE players (id TEXT PRIMARY KEY, name TEXT NOT NULL, created_ms INTEGER NOT NULL, seen_ms INTEGER NOT NULL, elo INTEGER NOT NULL, season INTEGER NOT NULL DEFAULT 0,
                        wins INTEGER NOT NULL DEFAULT 0, losses INTEGER NOT NULL DEFAULT 0, draws INTEGER NOT NULL DEFAULT 0, peak INTEGER NOT NULL, last_tier INTEGER NOT NULL DEFAULT 0);
                        CREATE TABLE saves (player_id TEXT PRIMARY KEY REFERENCES players(id), revision INTEGER NOT NULL, data TEXT NOT NULL, updated_ms INTEGER NOT NULL);
                        CREATE TABLE matches (id TEXT PRIMARY KEY, started_ms INTEGER NOT NULL, ended_ms INTEGER NOT NULL, a_id TEXT NOT NULL, b_id TEXT NOT NULL, outcome INTEGER NOT NULL, reason TEXT NOT NULL,
                        ticks INTEGER NOT NULL, a_elo_before INTEGER NOT NULL, a_elo_after INTEGER NOT NULL, b_elo_before INTEGER NOT NULL, b_elo_after INTEGER NOT NULL);
                        INSERT INTO matches VALUES ('m1', 1, 2, 'pold', 'bot', 1, 'ko', 9, 1000, 1016, 1000, 984);
                        INSERT INTO players (id, name, created_ms, seen_ms, elo, peak) VALUES ('pold', 'Cũ', 1, 1, 1000, 1000);
                        INSERT INTO players (id, name, created_ms, seen_ms, elo, peak) VALUES ('pold2', 'Cũ 2', 1, 1, 1000, 1000);
                        INSERT INTO saves VALUES ('pold', 7, '{""Version"":16}', 5);";
                    cmd.ExecuteNonQuery();
                }
            }
            for (int open = 0; open < 2; open++)
            {
                var store = new GameStore(path, GameConfig.CreateDefault().Rank);
                SaveReply r = store.GetSave("pold");
                Assert.AreEqual(7, r.Revision);
                Assert.IsNull(r.Id);
                Assert.IsNull(store.GetLedger("pold"));
                // bạn bè chạy ngay trên file dữ liệu cũ, trận cũ vẫn là trận thật
                DateTime now = new DateTime(2027, 2, 1, 0, 0, 0, DateTimeKind.Utc);
                if (open == 0)
                {
                    Assert.AreEqual(AddFriendResult.Ok, store.AddFriend("pold", store.FriendCode("pold2"), now, out _, out _));
                    Assert.IsTrue(store.AcceptFriend("pold2", "pold", now, out _));
                    store.FinishMatch(new MatchRecord { Id = "m2", StartedUtc = now, EndedUtc = now, AId = "pold", BId = "pold2", Outcome = 1, Reason = "ko", Friendly = true }, null, null, null, null);
                }
                Assert.IsTrue(store.AreFriends("pold", "pold2"));
                Assert.AreEqual(2, store.MatchCount());
                int wins = -1;
                Assert.AreEqual(PutResult.Ok, store.PutSave("pold2", new SavePut { BaseRevision = open, Data = "{}", Id = "u" + open, Known = new System.Collections.Generic.List<string> { "u0" } }, now, (was, w) =>
                {
                    wins = w(0);
                    return null;
                }, out _, out _));
                Assert.AreEqual(0, wins);
            }
        }

        [Test]
        public void BrokenData_IsStored_NeverThrows()
        {
            Phone p = Started(1);
            foreach (Action<GameSave> wreck in new Action<GameSave>[]
            {
                g => g.Pet = null, g => g.Bag = null, g => g.Wallet = null, g => g.Pass = null, g => g.Book.In = null, g => g.Book.In.Add(null),
                g => g.Pet.Id = null, g => g.Pet.Growth = null, g => g.Pet.Growth.GrowthHours = double.NaN, g => g.Tower.Stars = Enumerable.Repeat(99, 5000).ToList(),
                g => g.Book.Out = long.MinValue, g => g.Book.In.ForEach(x => x.Sum = long.MaxValue), g => g.Book.GemFor.Add(new BookLine { K = "good:9999999999", N = 5 }),
                g => g.Pass.Seasons.Add(null), g => g.Bag.Counts.Clear(), g => g.Book.Goods.ForEach(x => x.Sum = long.MaxValue), g => g.Wallet.Coins = int.MinValue,
            })
            {
                SavePut put = p.Packet(wreck);
                Assert.AreEqual(PutResult.Ok, _b.Keeper.Put(p.Id, put, _b.Time.UtcNow, out SaveReply r));
                p.Revision = r.Revision;
                StringAssert.DoesNotContain("Không kiểm được", _b.Store.Audits(p.Id, 1).FirstOrDefault()?.Fact ?? "");
            }
        }
    }
}
