using System;
using System.Collections.Generic;
using NUnit.Framework;
using PawFit.Battle;
using PawFit.Core;
using PawFit.Garden;
using PawFit.Pet;

namespace PawFit.Tests
{
    /// <summary>Đi dạo (Phase 12.4): nơi mở theo tình thân, nhặt đồ, đánh hơi đào quà, vờn bướm, gặp bạn nhỏ, thưởng khi về nhà.</summary>
    public class WalkTests
    {
        private GardenFixture _f;
        private TestWallet _wallet;
        private TestSeedBag _seeds;
        private BondService _bond;
        private WalkService _walks;
        private readonly List<object> _events = new List<object>();

        [SetUp]
        public void SetUp()
        {
            _f = new GardenFixture();
            _wallet = new TestWallet();
            _seeds = new TestSeedBag();
            _bond = new BondService(_f.Pets, _f.Health, _f.Time, _f.Bus, _wallet, _seeds, utc => utc);
            _walks = new WalkService(_f.Pets, _f.Evo, _f.Health, _f.Time, _f.Bus, _wallet, _seeds, null, utc => utc);
            _events.Clear();
            _f.Bus.Subscribe<WalkDone>(e => _events.Add(e));
            _f.Bus.Subscribe<MemoryAdded>(e => _events.Add(e));
            _f.Pets.SetNeedForDebug(NeedType.Energy, 100f);
        }

        private static WalkResult Walk(WalkSession s, float skill = 0.8f, ulong botSeed = 3)
        {
            var bot = new WalkBot(skill, botSeed);
            int guard = 5000;
            while (!s.Finished && guard-- > 0)
            {
                bot.Act(s.Sim);
                s.Update(s.Sim.Config.TickSeconds);
            }
            return s.Result;
        }

        private void ReachBond(int level) => _bond.AddForDebug(_f.Pets.Config.Bond.LevelAt[level] - _bond.Points);

        private List<MemoryKind> Memories()
        {
            var list = new List<MemoryKind>();
            foreach (MemoryEntry e in _f.Pets.Bond.Memories) list.Add(e.Kind);
            return list;
        }

        [Test]
        public void Places_FiveUnlockedByBond_TwoFlowersEach()
        {
            Assert.AreEqual(5, WalkPlaces.Count);
            Assert.AreEqual(10, WalkPlaces.FlowerCount);
            Assert.AreEqual("Bồ công anh", WalkPlaces.FlowerName(0));
            Assert.AreEqual("Lan ánh trăng", WalkPlaces.FlowerName(9));
            Assert.IsTrue(_walks.IsUnlocked(0));
            Assert.IsFalse(_walks.IsUnlocked(1));
            Assert.IsFalse(_walks.CanStart(1, out string why));
            StringAssert.Contains("Quen thuộc", why);
            ReachBond(4);
            for (int p = 0; p < 5; p++) Assert.IsTrue(_walks.IsUnlocked(p), WalkPlaces.Def(p).Name);
        }

        [Test]
        public void Sim_SameSeedSameWalk_EndsAfterDuration()
        {
            var a = new WalkSimulation(0, 42);
            var b = new WalkSimulation(0, 42);
            WalkBot.Play(a, new WalkBot(0.7f, 1));
            WalkBot.Play(b, new WalkBot(0.7f, 1));
            Assert.IsTrue(a.Done);
            Assert.AreEqual(a.Config.Duration, a.Time, 0.05f);
            Assert.AreEqual(a.Loot.Found, b.Loot.Found);
            Assert.AreEqual(a.Loot.Coins, b.Loot.Coins);
            Assert.AreEqual(a.Meters, b.Meters, 1e-3f);
            Assert.Greater(a.Loot.Found, 5);
        }

        [Test]
        public void Bot_TypicalWalk_FindsAHandfulOfThings()
        {
            int found = 0, coins = 0, flowers = 0, seeds = 0, runs = 40;
            for (int s = 0; s < runs; s++)
            {
                var sim = new WalkSimulation(0, (ulong)(100 + s));
                WalkBot.Play(sim, new WalkBot(0.6f, (ulong)s));
                found += sim.Loot.Found - sim.Loot.Landmarks.Count;
                coins += sim.Loot.Coins - sim.Loot.LandmarkCoins - sim.Loot.MilestoneCoins;
                flowers += sim.Loot.FlowerTotal;
                seeds += sim.Loot.SeedTotal;
            }
            float avgFound = found / (float)runs, avgCoins = coins / (float)runs;
            TestContext.WriteLine($"Đồi Cỏ Gió, trung bình (không tính điểm mốc): {avgFound:0.0} món · {avgCoins:0.0} Coin · {flowers / (float)runs:0.0} hoa · {seeds / (float)runs:0.0} hạt");
            Assert.That(avgFound, Is.InRange(14f, 34f));
            Assert.That(avgCoins, Is.InRange(10f, 28f), "đi dạo đủ ra Coin nhưng không hơn đánh nhau");
            Assert.Greater(flowers / (float)runs, 4f, "hoa nhiều nhất");
        }

        [Test]
        public void Sniff_StandStillNearSparkle_DigsUpGift()
        {
            var cfg = new WalkConfig { ItemWeights = new[] { 0f, 0f, 0f, 0f, 1f }, StartItems = 1, Butterflies = 0, FriendChance = 0f, SpawnEvery = 999f };
            var sim = new WalkSimulation(0, 7, cfg);
            WalkItem spot = sim.Items[0];
            Assert.AreEqual(WalkItemKind.Sniff, spot.Kind);
            Assert.IsTrue(sim.GoToItem(spot.Id), "chạm chỗ đất lấp lánh: bé tự tìm đường tới");
            var kinds = new List<WalkEventKind>();
            int guard = 2000;
            while (sim.AutoWalking && guard-- > 0)
            {
                Assert.AreEqual(0, sim.Loot.Sniffs, "đang đi: chưa đào");
                sim.Step();
                foreach (WalkEvent e in sim.Events) kinds.Add(e.Kind);
            }
            CollectionAssert.Contains(kinds, WalkEventKind.Arrived);
            Assert.LessOrEqual(Dist(sim.PetX, sim.PetY, spot.X, spot.Y), cfg.SniffReach, "tới sát chỗ đánh hơi thì dừng");
            for (int i = 0; i < 60 && sim.Loot.Sniffs == 0; i++)
            {
                sim.Step();
                foreach (WalkEvent e in sim.Events) kinds.Add(e.Kind);
            }
            Assert.AreEqual(1, sim.Loot.Sniffs);
            CollectionAssert.Contains(kinds, WalkEventKind.SniffStart);
            CollectionAssert.Contains(kinds, WalkEventKind.Dug);
            Assert.IsTrue(sim.Loot.Coins > 0 || sim.Loot.SeedTotal > 0);
        }

        /// <summary>Chạm bạn nhỏ cho bé tự đi tới chào (bạn ở quanh nhà mình, có thể xa).</summary>
        private static List<WalkEventKind> MeetFriend(WalkSimulation sim)
        {
            var kinds = new List<WalkEventKind>();
            for (int i = 0; i < 30 * 120 && !sim.Loot.FriendMet; i++)
            {
                WalkItem f = sim.Friend;
                Assert.IsNotNull(f, "bạn nhỏ ở nhà");
                if (!sim.AutoWalking) Assert.IsTrue(sim.GoToItem(f.Id), "tìm được đường tới bạn nhỏ");
                sim.Step();
                foreach (WalkEvent e in sim.Events) kinds.Add(e.Kind);
            }
            return kinds;
        }

        [Test]
        public void Friend_AtHome_MeetForGift_WalksAlong_ThenGoesHome()
        {
            var cfg = new WalkConfig { FriendChance = 1f, StartItems = 0, Butterflies = 0, SpawnEvery = 999f, Duration = 999f };
            var sim = new WalkSimulation(2, 9, cfg);
            Assert.IsTrue(sim.FriendComing);
            WalkItem friend = sim.Friend;
            WalkLandmark home = sim.Map.Landmarks[WalkLandmarks.FriendHome(2)];
            Assert.AreEqual("Tổ của Vịt Con", home.Name);
            Assert.Less(Dist(friend.X, friend.Y, home.X, home.Y), home.Def.R + 3f, "bạn nhỏ ở ngay cạnh nhà mình");
            List<WalkEventKind> kinds = MeetFriend(sim);
            CollectionAssert.Contains(kinds, WalkEventKind.FriendArrived);
            CollectionAssert.Contains(kinds, WalkEventKind.FriendMet);
            Assert.IsTrue(sim.Loot.FriendMet);
            Assert.AreEqual(cfg.FriendCoins + sim.Loot.LandmarkCoins + sim.Loot.MilestoneCoins, sim.Loot.Coins);

            // chào xong: bạn đi cùng bé (bé đi đâu bạn theo đó)
            for (int i = 0; i < 30 * 6; i++)
            {
                sim.SetDrive(1f, 0.3f);
                sim.Step();
                foreach (WalkEvent e in sim.Events) kinds.Add(e.Kind);
            }
            Assert.Less(Dist(friend.X, friend.Y, sim.PetX, sim.PetY), 3f, "bạn nhỏ đi theo bé");
            CollectionAssert.DoesNotContain(kinds, WalkEventKind.FriendLeft);
            for (int i = 0; i < 30 * 40; i++)
            {
                sim.SetDrive(0f, 0f);
                sim.Step();
                foreach (WalkEvent e in sim.Events) kinds.Add(e.Kind);
            }
            CollectionAssert.Contains(kinds, WalkEventKind.FriendLeft, "đi cùng 1 lúc rồi bạn về nhà");
            Assert.IsNull(sim.Friend, "bạn về tới nhà");
        }

        [Test]
        public void Friend_StaysAroundHome_WhenNotVisited()
        {
            var cfg = new WalkConfig { FriendChance = 1f, StartItems = 0, Butterflies = 0, SpawnEvery = 999f };
            var sim = new WalkSimulation(0, 4, cfg);
            WalkItem f = sim.Friend;
            float hx = f.HomeX, hy = f.HomeY, far = 0f;
            var kinds = new List<WalkEventKind>();
            for (int i = 0; i < 30 * 60; i++)
            {
                sim.Step();
                foreach (WalkEvent e in sim.Events) kinds.Add(e.Kind);
                far = Math.Max(far, Dist(f.X, f.Y, hx, hy));
            }
            Assert.IsNotNull(sim.Friend, "không ghé thì bạn vẫn ở nhà");
            Assert.LessOrEqual(far, cfg.FriendHomeRadius + 0.6f, "bạn lang thang quanh nhà");
            Assert.Greater(far, 0.3f, "bạn có đi lại chứ không đứng im");
            CollectionAssert.DoesNotContain(kinds, WalkEventKind.FriendLeft);
            var none = new WalkSimulation(0, 4, new WalkConfig { FriendChance = 0f });
            Assert.IsFalse(none.FriendComing);
            Assert.IsNull(none.Friend);
        }

        [Test]
        public void Seeds_NearHomeOnlyCheapOnes()
        {
            var cfg = new WalkConfig { ItemWeights = new[] { 0f, 0f, 0f, 1f, 0f }, StartItems = 9, Butterflies = 0, FriendChance = 0f };
            var home = new WalkSimulation(0, 5, cfg);
            foreach (WalkItem it in home.Items) Assert.Less(it.Value, 2, "Đồi Cỏ Gió: chỉ dâu tây / cà rốt");
            var far = new HashSet<int>();
            for (ulong s = 0; s < 20; s++)
                foreach (WalkItem it in new WalkSimulation(4, s, cfg).Items) far.Add(it.Value);
            Assert.AreEqual(4, far.Count, "Hang Pha Lê: có cả hạt quý");
        }

        [Test]
        public void Service_DailyLimit_AndRefusals()
        {
            for (int i = 0; i < _walks.Config.WalksPerDay; i++)
            {
                _f.Pets.SetNeedForDebug(NeedType.Energy, 100f);
                WalkSession s = _walks.Start(0, (ulong)i);
                Assert.IsNotNull(s, "lượt " + i);
                s.Finish();
            }
            Assert.AreEqual(0, _walks.WalksLeftToday);
            Assert.IsNull(_walks.Start(0, 9));
            Assert.IsFalse(_walks.CanStart(0, out string why));
            StringAssert.Contains("mai", why);
            _f.Time.Advance(TimeSpan.FromDays(1));
            Assert.AreEqual(_walks.Config.WalksPerDay, _walks.WalksLeftToday);
            _f.Pets.SetNeedForDebug(NeedType.Energy, 10f);
            Assert.IsFalse(_walks.CanStart(0, out why));
            StringAssert.Contains("mệt", why);
            _f.Pets.SetNeedForDebug(NeedType.Energy, 100f);
            _f.Pets.SetSleeping(true);
            Assert.IsFalse(_walks.CanStart(0, out why));
            StringAssert.Contains("ngủ", why);
        }

        [Test]
        public void ComeHome_RewardsSavedOnce()
        {
            _f.Pets.SetNeedForDebug(NeedType.Mood, 40f);
            float energy = _f.Pets.Current.Needs.Energy;
            WalkSession s = _walks.Start(0, 11);
            WalkResult r = Walk(s);
            Assert.IsTrue(s.Finished);
            Assert.AreSame(r, s.Finish(), "bấm về nhà lần nữa: không cộng lại");
            Assert.AreEqual(r.Coins, _wallet.Coins);
            Assert.AreEqual(r.Seeds[0] + r.Seeds[1] + r.Seeds[2] + r.Seeds[3], _seeds.Total);
            Assert.Greater(r.MoodGained, 10f);
            Assert.Less(_f.Pets.Current.Needs.Energy, energy, "đi dạo tốn sức");
            Assert.Greater(r.SpeedGained, 0f, "đi nhiều = tập Tốc độ");
            Assert.Greater(r.Meters, 30f);
            WalkData w = _f.Pets.Walk;
            Assert.AreEqual(1, w.Total);
            Assert.AreEqual(1, w.Places[0]);
            for (int i = 0; i < WalkPlaces.FlowerCount; i++) Assert.AreEqual(r.Flowers[i], w.Flowers[i]);
            Assert.AreEqual(1, _events.FindAll(o => o is WalkDone).Count);
            Assert.AreEqual(_f.Pets.Config.Bond.Points[(int)BondSource.Walk], _bond.Points, 1e-3f, "đi dạo = thân thêm");
            Assert.IsNotEmpty(r.Lines());
        }

        [Test]
        public void Memories_FirstWalk_NewFlower_NewFriend_NewPlace()
        {
            var cfg = new WalkConfig { FriendChance = 1f };
            var walks = new WalkService(_f.Pets, _f.Evo, _f.Health, _f.Time, _f.Bus, _wallet, _seeds, cfg, utc => utc);
            WalkSession first = walks.Start(0, 21);
            MeetFriend(first.Sim);
            WalkResult r = Walk(first, 1f);
            Assert.IsTrue(r.FriendMet, "bạn nhỏ ở nhà, chạm bạn để bé tới chào");
            Assert.IsTrue(r.NewFriend);
            Assert.AreEqual(1, walks.FriendMeets(0));
            Assert.AreEqual(1, walks.FriendsMade);
            List<MemoryKind> m = Memories();
            CollectionAssert.Contains(m, MemoryKind.FirstWalk);
            CollectionAssert.Contains(m, MemoryKind.NewFriend);
            Assert.AreEqual(r.NewFlowers.Count, m.FindAll(k => k == MemoryKind.NewFlower).Count);
            Assert.Greater(r.NewFlowers.Count, 0);
            Assert.AreEqual(r.NewFlowers.Count, walks.SpeciesFound);

            ReachBond(1);
            _f.Pets.SetNeedForDebug(NeedType.Energy, 100f);
            WalkResult r2 = Walk(walks.Start(1, 22), 1f);
            Assert.IsTrue(r2.NewPlace);
            CollectionAssert.Contains(Memories(), MemoryKind.NewPlace);
            _f.Pets.SetNeedForDebug(NeedType.Energy, 100f);
            WalkResult r3 = Walk(walks.Start(0, 23), 1f);
            Assert.IsFalse(r3.NewPlace, "Đồi Cỏ Gió đã tới rồi");
            if (r3.FriendMet)
            {
                Assert.IsFalse(r3.NewFriend);
                Assert.AreEqual(2, r3.FriendMeets);
            }
            Assert.AreEqual(1 + (r2.NewFriend ? 1 : 0), Memories().FindAll(k => k == MemoryKind.NewFriend).Count, "Thỏ Bông chỉ ghi 1 lần");
        }

        [Test]
        public void NewFlowerBonus_PaidOncePerSpecies()
        {
            var cfg = new WalkConfig { ItemWeights = new[] { 1f, 0f, 0f, 0f, 0f }, FriendChance = 0f, Butterflies = 0 };
            var walks = new WalkService(_f.Pets, _f.Evo, _f.Health, _f.Time, _f.Bus, _wallet, _seeds, cfg, utc => utc);
            WalkResult r = Walk(walks.Start(0, 5), 1f);
            Assert.AreEqual(2, r.NewFlowers.Count, "chỉ có hoa: ép được cả 2 loài của Đồi Cỏ Gió");
            Assert.AreEqual(2 * cfg.NewFlowerCoins + r.LandmarkCoins + r.MilestoneCoins, r.Coins, "Coin = loài hoa mới + điểm mốc + mốc khám phá");
            _f.Pets.SetNeedForDebug(NeedType.Energy, 100f);
            WalkResult again = Walk(walks.Start(0, 6), 1f);
            Assert.AreEqual(0, again.NewFlowers.Count);
            Assert.AreEqual(again.LandmarkCoins + again.MilestoneCoins, again.Coins);
        }

        [Test]
        public void ComeHomeEarly_LessHappy()
        {
            WalkSession s = _walks.Start(0, 3);
            _f.Pets.SetNeedForDebug(NeedType.Mood, 30f);
            for (int i = 0; i < 30 * 6; i++) s.Update(s.Sim.Config.TickSeconds);   // 6 giây rồi về
            WalkResult r = s.Finish();
            Assert.Less(r.MoodGained, _walks.Config.Mood * 0.5f);
            Assert.AreEqual(1, _f.Pets.Walk.Total, "về sớm vẫn tính 1 lượt");
        }

        [Test]
        public void NoFarm_SeedsBecomeCoins()
        {
            var cfg = new WalkConfig { ItemWeights = new[] { 0f, 0f, 0f, 1f, 0f }, FriendChance = 0f, Butterflies = 0 };
            var walks = new WalkService(_f.Pets, _f.Evo, _f.Health, _f.Time, _f.Bus, _wallet, null, cfg, utc => utc);
            WalkResult r = Walk(walks.Start(0, 8), 1f);
            int seeds = r.Seeds[0] + r.Seeds[1] + r.Seeds[2] + r.Seeds[3];
            Assert.Greater(seeds, 0);
            Assert.AreEqual(5 * seeds + r.LandmarkCoins + r.MilestoneCoins, _wallet.Coins);
        }

        private static float Dist(float ax, float ay, float bx, float by) =>
            (float)Math.Sqrt((ax - bx) * (ax - bx) + (ay - by) * (ay - by));
    }

    /// <summary>Nhiệm vụ ngày cho người thích chăm bé (Phase 12): làm trò, đi dạo, đổi 1 nhiệm vụ đấu sang việc chăm.</summary>
    public class CozyDailyTests
    {
        private GardenFixture _f;
        private DailyService _daily;

        [SetUp]
        public void SetUp()
        {
            _f = new GardenFixture();
            _daily = new DailyService(_f.Pets, _f.Time, _f.Bus, new TestWallet(), _f.Layout, toLocal: utc => utc,
                                      hasTricks: () => true, hasWalks: () => true);
        }

        private void SetQuests(params (QuestKind kind, int target)[] qs)
        {
            DailyData d = _f.Pets.Daily;
            Assert.IsNotNull(_daily.Quests);
            d.Quests.Clear();
            foreach ((QuestKind k, int t) in qs) d.Quests.Add(new QuestState { Kind = k, Target = t, Coins = 10 });
        }

        [Test]
        public void TrickAndWalk_CountTowardQuests()
        {
            SetQuests((QuestKind.Trick, 2), (QuestKind.Walk, 1), (QuestKind.Feed, 1));
            _f.Bus.Publish(new TrickDone(TrickKind.Sit, false, false, false));
            _f.Bus.Publish(new TrickDone(TrickKind.Sit, true, true, false));
            _f.Bus.Publish(new WalkDone(0, 5));
            Assert.IsTrue(_daily.Quests[0].Done);
            Assert.IsTrue(_daily.Quests[1].Done);
            StringAssert.Contains("làm trò", DailyService.QuestText(_daily.Quests[0]));
            StringAssert.Contains("đi dạo", DailyService.QuestText(_daily.Quests[1]));
        }

        [Test]
        public void CarePool_IncludesTricksAndWalks_OverManyDays()
        {
            var seen = new HashSet<QuestKind>();
            for (int d = 0; d < 120; d++)
            {
                foreach (QuestState q in _daily.Quests) seen.Add(q.Kind);
                _f.Time.Advance(TimeSpan.FromDays(1));
            }
            CollectionAssert.IsSupersetOf(seen, new[] { QuestKind.Trick, QuestKind.Walk });
        }

        [Test]
        public void Swap_BattleQuestToCare_OncePerDay()
        {
            SetQuests((QuestKind.Feed, 1), (QuestKind.PlayPvp, 1), (QuestKind.Dig, 2));
            Assert.IsTrue(_daily.CanSwap(1));
            Assert.IsTrue(_daily.Swap(1));
            QuestKind k = _daily.Quests[1].Kind;
            CollectionAssert.Contains(new[] { QuestKind.Bathe, QuestKind.Cuddle, QuestKind.Workout, QuestKind.Trick, QuestKind.Walk }, k,
                                      "đổi sang việc chăm chưa có trong danh sách");
            Assert.IsTrue(_daily.SwapUsedToday);
            Assert.IsFalse(_daily.CanSwap(2), "mỗi ngày 1 lượt đổi");
            Assert.IsFalse(_daily.Swap(2));
            _f.Time.Advance(TimeSpan.FromDays(1));
            Assert.IsFalse(_daily.SwapUsedToday);
        }

        [Test]
        public void Swap_NotForDoneOrClaimed()
        {
            SetQuests((QuestKind.Feed, 1), (QuestKind.WinBattle, 1), (QuestKind.Dig, 2));
            _f.Pets.Daily.Quests[0].Progress = 1;
            Assert.IsFalse(_daily.CanSwap(0), "xong rồi");
            Assert.IsFalse(_daily.CanSwap(5));
            Assert.IsTrue(_daily.CanSwap(1));
        }
    }
}
