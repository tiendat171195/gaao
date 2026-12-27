using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Thám hiểm (Phase 7.2): bản đồ, mở khóa, sao, Coin, độ khó, điều kiện vào trận, trận thật, lưu.</summary>
    public class AdventureTests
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

        private static readonly DateTime T0 = new DateTime(2026, 11, 28, 8, 0, 0, DateTimeKind.Utc);
        private ManualTimeProvider _time;
        private EventBus _bus;
        private GameConfig _cfg;
        private InMemorySaveService _save;
        private PetService _pets;
        private HealthService _health;
        private EvolutionService _evo;
        private TestWallet _wallet;
        private AdventureService _adv;

        [SetUp]
        public void SetUp()
        {
            _time = new ManualTimeProvider(T0);
            _bus = new EventBus();
            _cfg = GameConfig.CreateDefault();
            _save = new InMemorySaveService(new NewtonsoftSerializer());
            _pets = new PetService(_time, new SeededRandom(31), _save, _bus, _cfg);
            _pets.LoadOrCreate("Kem");
            _health = new HealthService(_pets, _time, _cfg);
            _evo = new EvolutionService(_pets, _health, _time, _bus, _cfg);
            _wallet = new TestWallet();
            _adv = new AdventureService(_pets, _evo, _health, _wallet, _bus);
        }

        /// <summary>Cho bé lớn thành Adult hệ Lửa (chỉ đổi trạng thái, không qua tiến hóa).</summary>
        private void GrowUp()
        {
            _pets.Current.Growth.Stage = EvolutionStage.Adult;
            _pets.Current.Growth.Form = AdultForm.Fire;
        }

        private void Clear(int from, int to)
        {
            for (int i = from; i < to; i++) _adv.Complete(i, true, 0.2f);
        }

        /// <summary>File lưu 3 chương × 6 màn, đánh xong `stages` màn đầu với `stars` sao.</summary>
        private void OldMap(int stages, int stars)
        {
            AdventureData d = _pets.Adventure;
            d.Layout = 1;
            d.Stars.Clear();
            for (int i = 0; i < stages; i++) d.Stars.Add(stars);
        }

        [Test]
        public void OldSave_ThreeChapters_OpensTheSameShareOfTheNewMap_WithoutCoins()
        {
            OldMap(3, 3);   // nửa chương 1
            Assert.AreEqual(5, _adv.NextStage, "nửa chương 1 cũ = nửa map 1 mới");
            Assert.AreEqual(3, _adv.StarsOf(0));
            Assert.AreEqual(AdventureService.MapLayout, _pets.Adventure.Layout);
            Assert.AreEqual(0, _wallet.Coins, "không trả Coin lại");
            Assert.IsTrue(SkillBook.Has(_adv.Learned, SkillId.Toss), "màn đã qua thì biết luôn chiêu của màn đó");

            OldMap(12, 1);   // xong 2 chương
            Assert.IsTrue(_adv.IsUnlocked(29));
            Assert.AreEqual(1, _adv.StarsOf(29));
            Assert.IsFalse(_adv.IsUnlocked(30), "chưa có hệ: map 4 vẫn đóng");
            Assert.AreEqual(0, _pets.Adventure.KeptSkills);
        }

        [Test]
        public void OldSave_GrownPet_KeepsItsElementSkills()
        {
            OldMap(12, 2);
            GrowUp();
            foreach (SkillId id in new[] { SkillId.Guard, SkillId.Element, SkillId.Ultimate })
                Assert.IsTrue(SkillBook.Has(_adv.Learned, id), id + ": đang có thì không bị mất");
            Assert.AreEqual(30, _adv.NextStage, "map 4 mở luôn");
        }

        [Test]
        public void OldSave_FiveByFive_StillOpens()
        {
            AdventureData d = _pets.Adventure;
            d.Layout = 0;
            d.Stars.Clear();
            for (int i = 0; i < 25; i++) d.Stars.Add(i < 10 ? 3 : 0);   // xong vùng 1–2
            Assert.AreEqual(3, _adv.StarsOf(0));
            Assert.IsTrue(_adv.IsUnlocked(29), "2 vùng cũ = 3 map mới");
            int again = _adv.TotalStars;
            Assert.AreEqual(again, _adv.TotalStars, "đổi chỗ sao chỉ chạy 1 lần");
        }

        [Test]
        public void Map_TenMaps_TenStagesEach_BossLast()
        {
            Assert.AreEqual(10, _adv.Regions.Count);
            Assert.AreEqual(100, _adv.Stages.Count);
            Assert.AreEqual(300, _adv.MaxStars);
            HuntGoal[] goals = { HuntGoal.Clear, HuntGoal.Clear, HuntGoal.Clear, HuntGoal.Elite, HuntGoal.Clear, HuntGoal.Clear, HuntGoal.Protect, HuntGoal.Clear, HuntGoal.Elite, HuntGoal.Boss };
            var names = new HashSet<string>();
            for (int i = 0; i < 100; i++)
            {
                AdventureStage s = _adv.Stages[i];
                Assert.AreEqual(i / 10, s.Region);
                Assert.AreEqual((i / 10 + 1) + "-" + (i % 10 + 1), s.Code);
                Assert.AreEqual(i % 10 == 9, s.Boss, s.Code);
                Assert.IsTrue(names.Add(s.Creature), "tên màn không trùng: " + s.Creature);
                Assert.AreEqual(goals[i % 10], _adv.PlanFor(i).Goal, s.Code);
                if (i > 0) Assert.GreaterOrEqual(_adv.CreatureStats(i).Hp, _adv.CreatureStats(i - 1).Hp, s.Code + ": quái không yếu đi");
            }
            foreach (AdventureRegion r in _adv.Regions)
                Assert.AreEqual(HuntMaps.Get(r.Index).BossName, _adv.Stages[r.FirstStage + 9].Creature, "màn trùm mang tên trùm");
        }

        /// <summary>Dat 27/12: 3 map đầu chỉ dạy chiêu không hệ, chiêu hệ từ map 4; ấn chỉ có hình đã học hoặc hình sắp dạy.</summary>
        [Test]
        public void Lessons_SpreadOverAllMaps_CommonFirst_SealsNeverAheadOfTheLesson()
        {
            int known = SkillBook.Bit(SkillId.Slam), taught = 0;
            for (int i = 0; i < 100; i++)
            {
                SkillInfo k = _adv.Stages[i].Lesson;
                HuntPlan p = _adv.PlanFor(i);
                foreach (Shape s in p.SealShapes)
                    Assert.IsTrue((SkillBook.Shapes(known) & HuntGlyph.Bit(s)) != 0 || (k != null && k.Shape == s), _adv.Stages[i].Code + ": ấn " + s + " chưa tới lượt");
                if (k == null) continue;
                taught++;
                CollectionAssert.Contains(p.SealShapes, k.Shape, _adv.Stages[i].Code + ": màn dạy chiêu nào thì có ấn hình đó");
                Assert.AreEqual(i / 10 >= 3, k.Elemental, k.Name + ": chiêu hệ chỉ từ map 4");
                known |= k.Bit;
            }
            Assert.AreEqual(SkillBook.Count - 1, taught, "V biết sẵn, còn lại học dần");
            Assert.AreEqual(SkillBook.Everything, known);
            for (int m = 0; m < 10; m++) Assert.IsTrue(_adv.Stages.Any(s => s.Region == m && s.Lesson != null), "map " + (m + 1) + " có chiêu mới");
        }

        [Test]
        public void FirstWin_TeachesTheNewSkill_Once()
        {
            Assert.AreEqual(SkillBook.Bit(SkillId.Slam), _adv.Learned, "mới nở: chỉ có chữ V");
            Assert.IsNull(_adv.Complete(0, true, 1f).Learned);
            Assert.IsNull(_adv.Complete(1, false, 0f).Learned, "thua thì chưa học");
            Assert.AreEqual(SkillId.Bolt, _adv.Complete(1, true, 0.2f).Learned.Id, "thắng 1-2: học chữ Z");
            Assert.IsTrue(SkillBook.Has(_adv.HuntKit.Moves, SkillId.Bolt));
            Assert.IsNull(_adv.Complete(1, true, 1f).Learned, "thắng lại không học nữa");
        }

        [Test]
        public void MapFour_WaitsForTheElement()
        {
            Clear(0, 29);
            AdventureResult last = _adv.Complete(29, true, 1f);
            Assert.IsTrue(last.WaitsForElement);
            Assert.AreEqual(-1, last.UnlockedRegion);
            Assert.IsFalse(_adv.IsUnlocked(30));
            Assert.IsFalse(_adv.CanStart(30, out string why));
            StringAssert.Contains("tiến hóa", why);
            foreach (string e in new[] { "Lửa", "Nước", "Ánh Sáng", "Thép", "Bóng" }) StringAssert.DoesNotContain(e, why, "không lộ hệ sắp tới");
            Assert.AreEqual(SkillBook.Common, _adv.Learned, "xong 3 map: đủ chiêu chung");
            GrowUp();
            Assert.IsTrue(_adv.CanStart(30, out _), "có hệ là đi tiếp được");
            Assert.AreEqual(SkillId.Twister, _adv.Complete(30, true, 1f).Learned.Id, "4-1 dạy lốc xoáy");
        }

        [Test]
        public void Loadout_AtMostSix_FillsItself_AndIsSaved()
        {
            Clear(0, 2);
            Assert.AreEqual(2, SkillBook.CountOf(_adv.DuelKit.Moves), "mới có 2 chiêu thì mang cả 2");
            Clear(2, 30);
            Assert.AreEqual(6, SkillBook.CountOf(_adv.Loadout), "chưa chọn thì bé tự chọn đủ 6");
            int want = SkillBook.Bit(SkillId.Net) | SkillBook.Bit(SkillId.Roar) | SkillBook.Bit(SkillId.Gather);
            _adv.SetLoadout(want | SkillBook.Bit(SkillId.Ultimate));
            Assert.AreEqual(want, _adv.Chosen, "chiêu chưa học thì không nhận");
            Assert.AreEqual(want, _adv.Loadout & want, "giữ đúng chiêu đã chọn");
            Assert.AreEqual(6, SkillBook.CountOf(_adv.Loadout));
            _adv.SetLoadout(SkillBook.Everything);
            Assert.LessOrEqual(SkillBook.CountOf(_adv.Chosen), 6);
            Assert.AreEqual(SkillBook.Common, _adv.HuntKit.Moves, "đi săn thì mang hết");
            Assert.IsTrue(_save.TryLoad(PetService.SaveKey, out GameSave g));
            Assert.AreEqual(_pets.Adventure.Loadout, g.Adventure.Loadout);
        }

        [Test]
        public void Unlock_StageByStage_BossOpensNextRegion()
        {
            Assert.IsTrue(_adv.IsUnlocked(0));
            Assert.IsFalse(_adv.IsUnlocked(1));
            Assert.IsFalse(_adv.IsRegionUnlocked(1));
            Assert.IsFalse(_adv.CanStart(1, out string why));
            StringAssert.Contains("chưa mở", why);
            _adv.Complete(0, false, 0f);
            Assert.IsFalse(_adv.IsUnlocked(1), "thua thì chưa mở màn sau");
            for (int i = 0; i < 9; i++) Assert.AreEqual(-1, _adv.Complete(i, true, 0.2f).UnlockedRegion);
            AdventureResult boss = _adv.Complete(9, true, 0.2f);
            Assert.AreEqual(1, boss.UnlockedRegion, "thắng trùm lần đầu: mở map 2");
            Assert.IsTrue(_adv.IsRegionUnlocked(1));
            Assert.AreEqual(10, _adv.NextStage, "màn nên đánh tiếp = màn đầu map 2");
            Assert.AreEqual(-1, _adv.Complete(9, true, 0.9f).UnlockedRegion, "thắng lại trùm không báo mở map nữa");
        }

        [Test]
        public void Stars_ByHpLeft_BestIsKept()
        {
            Assert.AreEqual(0, _adv.StarsFor(false, 1f));
            Assert.AreEqual(1, _adv.StarsFor(true, 0.39f));
            Assert.AreEqual(2, _adv.StarsFor(true, 0.4f));
            Assert.AreEqual(3, _adv.StarsFor(true, 0.7f));
            Assert.AreEqual(3, _adv.Complete(0, true, 0.95f).BestStars);
            AdventureResult worse = _adv.Complete(0, true, 0.1f);
            Assert.AreEqual(1, worse.Stars);
            Assert.AreEqual(3, worse.BestStars, "giữ số sao tốt nhất");
            Assert.AreEqual(3, _adv.StarsOf(0));
            Assert.AreEqual(3, _adv.TotalStars);
            Assert.AreEqual(3, _adv.RegionStars(0));
        }

        [Test]
        public void Coins_FirstClear_NewStars_Repeat_Boss()
        {
            AdventureStage s = _adv.Stages[0];
            AdventureResult first = _adv.Complete(0, true, 0.1f);   // 1 sao
            Assert.IsTrue(first.FirstClear);
            Assert.AreEqual(s.Coins, first.Coins);
            AdventureResult better = _adv.Complete(0, true, 0.8f);   // lên 3 sao: +2 sao mới
            Assert.AreEqual(2, better.NewStars);
            Assert.AreEqual((int)Math.Round(s.Coins * 0.5f * 2), better.Coins);
            AdventureResult again = _adv.Complete(0, true, 0.8f);   // không thêm sao
            Assert.AreEqual(0, again.NewStars);
            Assert.AreEqual(Math.Max(1, (int)Math.Round(s.Coins * _adv.Config.RepeatCoinFactor)), again.Coins, "thắng lại: ít Coin hơn");
            Assert.AreEqual(first.Coins + better.Coins + again.Coins, _wallet.Coins, "Coin vào ví");
            Assert.AreEqual(0, _adv.Complete(1, false, 0f).Coins, "thua: không có Coin");
            AdventureStage boss = _adv.Stages[9], before = _adv.Stages[8];
            Assert.Greater(boss.Coins, before.Coins * 1.5f, "trùm thưởng gấp đôi");
        }

        [Test]
        public void Difficulty_ComparedToPet()
        {
            Assert.AreEqual(EvolutionStage.Baby, _evo.Stage);
            Assert.LessOrEqual(_adv.DifficultyOf(0), AdventureDifficulty.Fair, "bé mới nở vs màn 1-1");
            Assert.AreEqual(AdventureDifficulty.VeryHard, _adv.DifficultyOf(99), "Baby vs trùm cuối");
        }

        [Test]
        public void CanStart_NeedsHealthyAwakePetWithEnergy()
        {
            Assert.IsTrue(_adv.CanStart(0, out _));
            _pets.SetSleeping(true);
            Assert.IsFalse(_adv.CanStart(0, out string sleeping));
            StringAssert.Contains("ngủ", sleeping);
            _pets.SetSleeping(false);
            _pets.Spend(NeedType.Energy, 100f);
            Assert.IsFalse(_adv.CanStart(0, out string tired));
            StringAssert.Contains("mệt", tired);
        }

        [Test]
        public void HuntPlan_MatchesStage_StableAndThemed()
        {
            HuntPlan p = _adv.PlanFor(0);
            Assert.AreEqual(_adv.CreatureStats(0).Atk, p.RefAtk, 1e-4f, "quái theo chỉ số chuẩn của màn");
            Assert.AreEqual(_adv.Config.AtkAt(0, HuntGoal.Clear), p.PathAtk, 1e-4f);
            Assert.Less(p.PathAtk, 0.5f, "map 1 quái cắn rất nhẹ");
            Assert.GreaterOrEqual(p.Waves.Count, 3, "vài đợt nối nhau");
            foreach (MonsterKind k in p.Kinds)
                Assert.IsTrue(k == MonsterKind.Slime, "màn đầu chỉ có chất nhờn: " + k);
            Assert.LessOrEqual(p.Waves[0].Spawns.Count, p.Waves[p.Waves.Count - 1].Spawns.Count, "đông dần");
            HuntPlan again = _adv.PlanFor(0);
            for (int w = 0; w < p.Waves.Count; w++)
                for (int i = 0; i < p.Waves[w].Spawns.Count; i++)
                {
                    Assert.AreEqual(p.Waves[w].Spawns[i].Kind, again.Waves[w].Spawns[i].Kind, "cùng màn = cùng đợt quái");
                    Assert.AreEqual(p.Waves[w].Spawns[i].Angle, again.Waves[w].Spawns[i].Angle, 1e-6f);
                }
            HuntPlan boss = _adv.PlanFor(19);   // trùm map 2
            Assert.IsTrue(boss.Boss);
            Assert.IsFalse(boss.Waves[0].Spawns.Exists(x => x.Kind == MonsterKind.MushroomKing), "đàn tới trước");
            Assert.IsTrue(boss.Waves[boss.Waves.Count - 1].Spawns.Exists(x => x.Kind == MonsterKind.MushroomKing), "trùm ở đợt cuối");
            Assert.Greater(_adv.PlanFor(99).RefHp, _adv.PlanFor(0).RefHp, "chương cuối quái trâu hơn hẳn");
        }

        [Test]
        public void EndToEnd_HuntFirstStage_WinStarsCoins_Saved()
        {
            var won = new List<AdventureWon>();
            var ended = new List<BattleEnded>();
            _bus.Subscribe<AdventureWon>(e => won.Add(e));
            _bus.Subscribe<BattleEnded>(e => ended.Add(e));
            float energy = _pets.Current.Needs.Energy;
            HuntSession s = _adv.StartHunt(0, 12345);
            s.Events = _bus;
            SessionPlayer.Play(s, 0.6f, 9);
            Assert.IsTrue(s.Finished);
            Assert.IsTrue(s.Won, "bé mới nở đánh khá thắng màn 1-1");
            AdventureResult r = s.Result;
            Assert.GreaterOrEqual(r.Stars, 1);
            Assert.Greater(r.Coins, 0);
            int book = 0;
            foreach (BookReward b in s.BookRewards) book += b.Coins;
            Assert.AreEqual(r.Coins + book, _wallet.Coins, "Coin thắng + quà sổ tay quái rừng (Phase 10.3)");
            Assert.Less(_pets.Current.Needs.Energy, energy, "trận tốn năng lượng");
            Assert.AreEqual(1, won.Count, "báo sự kiện thắng (cho nhiệm vụ ngày)");
            Assert.IsTrue(won[0].FirstClear);
            Assert.AreEqual(1, ended.Count, "báo hết trận (nhiệm vụ \"thắng N trận\")");
            Assert.AreEqual((int)BattleMode.Adventure, ended[0].Mode);
            Assert.IsTrue(ended[0].Won);
            Assert.Greater(s.StrengthGained, 0f, "hạ quái = điểm Sức mạnh");

            // nạp lại từ file lưu: tiến độ còn nguyên
            var again = new PetService(_time, new SeededRandom(32), _save, new EventBus(), _cfg);
            again.LoadOrCreate("Kem");
            var health = new HealthService(again, _time, _cfg);
            var adv = new AdventureService(again, new EvolutionService(again, health, _time, new EventBus(), _cfg), health);
            Assert.AreEqual(r.BestStars, adv.StarsOf(0));
            Assert.IsTrue(adv.IsUnlocked(1));
        }

        [Test]
        public void OldSave_WithoutAdventure_StartsEmpty()
        {
            _pets.Adventure.Stars.Add(2);
            _pets.Save();
            Assert.IsTrue(_save.TryLoad(PetService.SaveKey, out GameSave g));
            g.Adventure = null;   // như file từ trước Phase 7.2
            g.Version = 5;
            _save.Save(PetService.SaveKey, g);
            var old = new PetService(_time, new SeededRandom(33), _save, new EventBus(), _cfg);
            old.LoadOrCreate("Kem");
            Assert.IsNotNull(old.Adventure);
            Assert.AreEqual(0, old.Adventure.Stars.Count);
        }

        [Test]
        public void PetDeath_ResetsHuntMapAndBook_KeepsCoins()
        {
            Clear(0, 10);   // qua hết map 1, mở map 2
            _adv.SetLoadout(SkillBook.Bit(SkillId.Bolt));
            _pets.Adventure.KeptSkills = SkillBook.Bit(SkillId.Guard);
            _adv.Complete(10, false, 0f);
            var kills = new List<int>();
            for (int i = 0; i <= (int)MonsterKind.Slime; i++) kills.Add(i == (int)MonsterKind.Slime ? 12 : 0);
            _adv.RecordKills(kills);
            int coins = _wallet.Coins;
            int bookKills = _adv.KillsOf(MonsterKind.Slime);
            (int nextKills, _) = _adv.NextMilestone(MonsterKind.Slime);
            Assert.IsTrue(_adv.IsRegionUnlocked(1));
            Assert.Greater(coins, 0);

            _pets.SetNeglectForDebug(_cfg.Health.DeathAfterHours + 1);
            Assert.IsFalse(_pets.HasPet, "bé đã mất");

            Assert.AreEqual(0, _adv.TotalStars, "bé mất: sao về 0");
            Assert.IsFalse(_adv.IsUnlocked(1), "bé mất: chỉ còn màn 1-1 mở");
            Assert.IsFalse(_adv.IsRegionUnlocked(1), "bé mất: chương 2 khóa lại");
            Assert.AreEqual(0, _adv.NextStage, "đánh lại từ 1-1");
            Assert.AreEqual(SkillBook.Bit(SkillId.Slam), _adv.Learned, "bé mới học lại từ chữ V");
            Assert.AreEqual(0, _pets.Adventure.Loadout);
            Assert.AreEqual(0, _pets.Adventure.Wins);
            Assert.AreEqual(0, _pets.Adventure.Losses);
            Assert.AreEqual(0, _adv.KillsOf(MonsterKind.Slime), "sổ tay quái về 0");
            Assert.AreEqual(1, _adv.NextMilestone(MonsterKind.Slime).kills, "mốc sổ tay bắt đầu lại từ con đầu");
            Assert.AreEqual(0, _adv.MetCount);
            Assert.AreEqual(coins, _wallet.Coins, "Coin giữ nguyên");

            // file lưu cũng đã reset: bé mới nở ra vẫn bắt đầu từ 1-1
            _pets.MakeEggReadyForDebug();
            _pets.HatchEgg("Miu");
            var again = new PetService(_time, new SeededRandom(34), _save, new EventBus(), _cfg);
            again.LoadOrCreate("Miu");
            var health = new HealthService(again, _time, _cfg);
            var adv = new AdventureService(again, new EvolutionService(again, health, _time, new EventBus(), _cfg), health);
            Assert.AreEqual(0, adv.TotalStars);
            Assert.IsTrue(adv.IsUnlocked(0));
            Assert.IsFalse(adv.IsUnlocked(1));
            Assert.AreEqual(0, adv.KillsOf(MonsterKind.Slime));
            Assert.Greater(bookKills, 0);
            Assert.Greater(nextKills, 1);
        }
    }
}
