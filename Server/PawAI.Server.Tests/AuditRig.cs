using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Logging.Abstractions;
using NUnit.Framework;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Economy;
using PawAI.Garden;
using PawAI.Online;
using PawAI.Pet;

namespace PawAI.Server.Tests
{
    /// <summary>Máy chủ (kho dữ liệu + phần kiểm thật) với đồng hồ đặt tay, không qua mạng: mô phỏng nhiều ngày trong tích tắc.</summary>
    public sealed class Bench : IDisposable
    {
        public readonly ManualTimeProvider Time;
        public readonly GameStore Store;
        public readonly ServerOptions Options = new ServerOptions();
        public readonly SaveKeeper Keeper;
        private readonly string _dir = Path.Combine(Path.GetTempPath(), "pawai-audit-" + Guid.NewGuid().ToString("N"));
        private int _orders, _matches;

        public Bench(DateTime? start = null)
        {
            Time = new ManualTimeProvider(start ?? new DateTime(2027, 2, 1, 3, 0, 0, DateTimeKind.Utc));
            GameConfig cfg = GameConfig.CreateDefault();
            Store = new GameStore(Path.Combine(_dir, "t.db"), cfg.Rank);
            Keeper = new SaveKeeper(Store, Options, cfg, NullLogger<SaveKeeper>.Instance);
        }

        /// <summary>Cửa hàng xác nhận 1 đơn Ngọc của người chơi. Trả khóa của đơn.</summary>
        public string Paid(string playerId, string product = StoreProducts.Gems110)
        {
            string key = PurchaseKeys.Of(PurchaseKeys.Google, "GPA." + ++_orders);
            Assert.IsTrue(Store.ClaimPurchase(key, playerId, product, false, Time.UtcNow));
            return key;
        }

        /// <summary>1 trận 1vs1 người chơi này thắng trên máy chủ.</summary>
        public void Won(string playerId, bool friendly = false) =>
            Store.FinishMatch(new MatchRecord { Id = "m" + ++_matches, StartedUtc = Time.UtcNow, EndedUtc = Time.UtcNow, AId = playerId, BId = "bot", Outcome = (int)BattleOutcome.Win0, Reason = "ko", Friendly = friendly }, null, null, null, null);

        public void Dispose()
        {
            SqliteConnection.ClearAllPools();
            try
            {
                Directory.Delete(_dir, true);
            }
            catch (Exception)
            {
                // file tạm: xóa không được cũng không sao
            }
        }
    }

    /// <summary>1 điện thoại với đủ các service kiếm / tiêu thật của game, đồng hồ riêng (lệch `Skew` so với giờ thật).</summary>
    public sealed class Phone
    {
        public readonly Bench Bench;
        public readonly InMemorySaveService Save;
        public readonly NewtonsoftSerializer Json = new NewtonsoftSerializer();
        public readonly ManualTimeProvider Clock = new ManualTimeProvider(DateTime.UtcNow);
        public readonly GameConfig Cfg = GameConfig.CreateDefault();
        public TimeSpan Skew;
        public string Id;
        public long Revision;
        public List<string> Known = new List<string>();
        public EventBus Bus;
        public PetService Pets;
        public EvolutionService Evo;
        public EconomyService Eco;
        public ShopService Shop;
        public GemWallet Gems;
        public AdventureService Hunt;
        public TowerService Tower;
        public DailyService Daily;
        public PassService Pass;
        public BondService Bond;
        public bool Dev;

        public Phone(Bench bench, string pet = "Kem", InMemorySaveService save = null)
        {
            Bench = bench;
            Save = save ?? new InMemorySaveService(Json);
            Id = bench.Store.CreateGuest("Dat", bench.Time.UtcNow, out _).Id;
            Boot(pet);
        }

        public void Boot(string pet = "Kem")
        {
            Sync();
            Bus = new EventBus();
            Pets = new PetService(Clock, new SeededRandom(7), Save, Bus, Cfg);
            Pets.LoadOrCreate(pet);
            var cal = new GameCalendar(Pets, Clock, () => false);
            var health = new HealthService(Pets, Clock, Cfg);
            Eco = new EconomyService(Pets, new MockAdService(Cfg.Economy.MockAdSeconds), Clock, Bus, Cfg, null, cal.Clock);
            Shop = new ShopService(Pets, health, Eco, Clock, Bus, Cfg, null, cal.Clock, 5);
            Gems = new GemWallet(Pets, Bus);
            Evo = new EvolutionService(Pets, health, Clock, Bus, Cfg, cal.Clock);
            Hunt = new AdventureService(Pets, Evo, health, Eco, Bus);
            Tower = new TowerService(Pets, Evo, health, Eco, Bus);
            Daily = new DailyService(Pets, Clock, Bus, Eco, GardenLayout.CreateDefault(), null, cal.Clock);
            Pass = new PassService(Pets, cal, Clock, Bus, Eco, Shop, Gems, new NoticeService(Pets, Clock, Bus));
            Bond = new BondService(Pets, health, Clock, Bus, Eco, null, cal.Clock);
            _ = new GrowthService(Evo, Bus, Cfg, Eco);
            _ = new MemoryService(Pets, Clock, Bus, Eco);
        }

        public void Sync() => Clock.UtcNow = Bench.Time.UtcNow + Skew;

        /// <summary>Thời gian trôi, bé được chăm đủ.</summary>
        public void Live(double hours, bool care = true)
        {
            for (double left = hours; left > 1e-6; left -= 3)
            {
                Bench.Time.Advance(TimeSpan.FromHours(Math.Min(3, left)));
                Sync();
                Pets.Tick();
                if (!care || !Pets.HasPet) continue;
                foreach (NeedType n in new[] { NeedType.Satiety, NeedType.Hygiene, NeedType.Energy, NeedType.Mood }) Pets.Care(n, 100f);
                Pets.Current.Growth.Training.Care += 2f;   // tập đều, học đủ chiêu
                Pets.Current.Growth.LearnedSkills = 20;
                Pets.Current.Growth.Training.Strength += 2f;
                if (Evo.IsEvolutionPending) Evo.Evolve();
            }
        }

        /// <summary>File lưu đúng như lúc gửi, `edit` = người chơi sửa tay file trước khi gửi.</summary>
        public SavePut Packet(Action<GameSave> edit = null, string id = null)
        {
            Pets.Save();
            Assert.IsTrue(Save.TryLoad(PetService.SaveKey, out GameSave g));
            edit?.Invoke(g);
            return new SavePut { BaseRevision = Revision, Data = Json.Serialize(g), Id = id ?? Guid.NewGuid().ToString("N"), Known = new List<string>(Known), Dev = Dev };
        }

        /// <summary>Gửi lên và làm theo trả lời, y như OnlineService.</summary>
        public SaveReply Send(bool heard = true)
        {
            SavePut put = Packet();
            Known.Add(put.Id);
            List<string> gone = null;
            if (Save.TryLoad(PetService.SaveKey, out GameSave g)) gone = g.Gone?.ConvertAll(x => x.Id);
            PutResult r = Bench.Keeper.Put(Id, put, Bench.Time.UtcNow, out SaveReply reply);
            Assert.AreEqual(PutResult.Ok, r);
            if (!heard) return reply;   // mất mạng đúng lúc chờ trả lời
            Revision = reply.Revision;
            Known = new List<string> { put.Id };
            if (reply.Checked) Pets.ForgetGone(gone);
            if (reply.Fix != null) SaveFixer.Apply(Pets, reply.Fix, Bus, Clock.UtcNow);
            return reply;
        }

        /// <summary>Sửa thẳng file lưu đang chạy (app mod / sửa file rồi mở lại).</summary>
        public void Hack(Action<GameSave> edit)
        {
            Pets.Save();
            Save.TryLoad(PetService.SaveKey, out GameSave g);
            edit(g);
            Save.Save(PetService.SaveKey, g);
            Boot();
        }

        public void Clean(string why)
        {
            SaveReply r = Send();
            Assert.IsTrue(r.Checked, why);
            Assert.IsNull(r.Fix, why + ": " + Facts());
        }

        public string Facts()
        {
            var s = new List<string>();
            foreach (AuditRow a in Bench.Store.Audits(Id, 30)) s.Add(a.Fact);
            return string.Join(" · ", s);
        }

        /// <summary>1 ngày chơi của người chăm nhất: nhận đủ mọi nguồn có trần, săn, leo tháp, nhiệm vụ, mua sắm.</summary>
        public void BusyDay(int pvpWins = 5)
        {
            Daily.ClaimGift();
            for (int i = 0; i < Daily.DigSpots.Count; i++) Daily.Dig(i, Daily.DigSpots[i]);
            for (int i = 0; i < 8; i++) Eco.Add(new WishConfig().Coins, "hiểu ý bé");
            Eco.Add(Cfg.Bond.GiftCoinsMax * 2, "quà của bé");
            for (int i = 0; i < pvpWins; i++)
            {
                Bench.Won(Id);
                Eco.Add(Cfg.Economy.PvpWinCoins, "thắng PvP");
            }
            for (int i = 0; i < 6 && Hunt.NextStage >= 0; i++) Hunt.Complete(Hunt.NextStage, true, i % 2 == 0 ? 1f : 0.3f);
            Hunt.Complete(0, true, 1f);
            var kills = new int[AdventureService.BookKinds.Count];
            for (int i = 0; i < kills.Length; i++) kills[i] = 4;
            Hunt.RecordKills(kills);
            for (int i = 0; i < 3; i++)
            {
                int f = Tower.Highest + 1;
                if (f > TowerConfig.Floors || (int)TowerBook.Get(f).Stage > (int)Evo.Stage + 1) break;
                Tower.Complete(f, true, 0.9f, 20f, false);
            }
            foreach (PassMission m in new List<PassMission>(Pass.Daily)) Finish(m);
            foreach (PassMission m in new List<PassMission>(Pass.Weekly)) Finish(m);
            Pass.ClaimAll();
            for (int i = 0; i < 40; i++) Evo.AddGrowth(GrowthSource.Wish);   // đầy trần giờ thưởng trong ngày
            foreach (ShopGood g in new[] { ShopGood.Kibble, ShopGood.Milk, ShopGood.Vitamin, ShopGood.FireworksSmall }) Shop.Buy(g);
            for (int i = 0; i < 6; i++) Shop.Take(ShopGood.Kibble);
            Shop.Take(ShopGood.Milk);
            if (Eco.Coins > ShopCatalog.Of(ShopGood.StoneFire).Price + 200) Shop.Buy(ShopGood.StoneFire);
        }

        private void Finish(PassMission m)
        {
            for (int i = m.Progress; i < m.Target; i++)
                switch (m.Kind)
                {
                    case QuestKind.Feed: Bus.Publish(new CareDone(CareKind.Feed, CareResult.Ok, null)); break;
                    case QuestKind.Bathe: Bus.Publish(new CareDone(CareKind.Bathe, CareResult.Ok, null)); break;
                    case QuestKind.Workout: Bus.Publish(new CareDone(CareKind.Workout, CareResult.Ok, null)); break;
                    case QuestKind.Hunt: Bus.Publish(new MonstersHunted(1)); break;
                    case QuestKind.Talk: Bus.Publish(new OwnerTalked()); break;
                    case QuestKind.Photo: Bus.Publish(new PhotoKept()); break;
                    case QuestKind.Water: Bus.Publish(new CropWatered()); break;
                    case QuestKind.Walk: Bus.Publish(new WalkDone(0, 5f, 0, 0, -1, false)); break;
                    case QuestKind.Wish: Bus.Publish(new WishFulfilled()); break;
                    case QuestKind.Dig: Bus.Publish(new TreasureDug(DigPrize.Coins)); break;
                }
        }
    }
}
