using NUnit.Framework;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Leo tháp (G53): dựng trận từng tầng — quái / bé nhiễm bóng, hệ khắc, boss, luật bãi, loài hiện hình.</summary>
    public class TowerFightTests
    {
        private static readonly HunterStats Me = new HunterStats { Hp = 300, Atk = 30, Def = 20, Spd = 25, Crit = 5 };
        private static readonly BattleKit Fire = new BattleKit(BattleElement.Fire, (int)EvolutionStage.Adult, (int)Species.Cat, 0);
        private static PetStats Foe => new PetStats { Hp = 300, Atk = 30, Def = 20, Spd = 25, Crit = 5 };

        [SetUp]
        public void SetUp() => TowerBook.Rebuild();

        private static TowerFloor First(System.Predicate<TowerFloor> p)
        {
            foreach (TowerFloor f in TowerBook.Floors)
                if (p(f)) return f;
            Assert.Fail("không có tầng nào như vậy");
            return null;
        }

        [Test]
        public void CounterOf_PicksTheElementThatBeatsMine()
        {
            Assert.AreEqual(BattleElement.Water, TowerFights.CounterOf(BattleElement.Fire, BattleElement.Light));
            Assert.AreEqual(BattleElement.Fire, TowerFights.CounterOf(BattleElement.Steel, BattleElement.Light));
            Assert.AreEqual(BattleElement.Light, TowerFights.CounterOf(BattleElement.None, BattleElement.Light), "bé chưa có hệ: giữ hệ của tầng");
            for (int e = 1; e <= 5; e++)
                Assert.AreEqual((BattleElement)e, DuelElements.Beats(TowerFights.CounterOf((BattleElement)e, BattleElement.None)));
        }

        [Test]
        public void FoeNameFor_CatOnly_SwapsSpeciesWord_KeepsMonsterAndCatNames()
        {
            TowerFloor v = First(x => !x.Monster && !x.Boss && x.Species != Species.Cat);
            string sp = SpeciesCatalog.Get(v.Species).Name, cat = SpeciesCatalog.Get(Species.Cat).Name;
            StringAssert.StartsWith(sp + " ", v.FoeName);
            Assert.AreEqual(cat + v.FoeName.Substring(sp.Length), TowerFights.FoeNameFor(v, false), "chỉ có Mèo: tên theo Mèo cho khớp hình");
            Assert.AreEqual(v.FoeName, TowerFights.FoeNameFor(v, true), "đủ loài: giữ tên gốc");
            TowerFloor m = First(x => x.Monster);
            Assert.AreEqual(m.FoeName, TowerFights.FoeNameFor(m, false));
            string dog = SpeciesCatalog.Get(Species.Dog).Name;
            foreach (TowerFloor f in TowerBook.Floors)   // không tầng nào còn sót tên loài khác khi hình là Mèo ("Đại Bàng Bão Cát" từng lọt vì viết hoa khác)
            {
                if (f.Monster) continue;
                string name = TowerFights.FoeNameFor(f, false), own = SpeciesCatalog.Get(f.Species).Name;
                if (f.Species != Species.Cat) StringAssert.DoesNotStartWith(own.ToUpperInvariant() + " ", name.ToUpperInvariant(), f.Code);
                StringAssert.DoesNotStartWith(dog + " ", name, f.Code);
            }
        }

        [Test]
        public void FoeElementFor_MatchesTheBuiltFight()
        {
            foreach (TowerFloor f in TowerBook.Floors)
            {
                if (f.Number % 7 != 0 && !f.Boss) continue;
                BattleElement shown = TowerFights.FoeElementFor(f, Fire.Element);
                TowerFight t = TowerFights.Build(f, Me, Fire, Foe, 9);
                Assert.AreEqual(t.FoeElement, shown, f.Code + ": bản đồ ghi đúng hệ đối thủ sẽ mang");
            }
        }

        [Test]
        public void MonsterFloor_MonsterSide_ThemeHazard()
        {
            TowerFloor f = First(x => x.Monster && !x.Boss && x.Block == 1);
            TowerFight t = TowerFights.Build(f, Me, Fire, Foe, 5);
            Assert.IsTrue(t.Monster);
            Assert.IsTrue(t.Sim.HasMonster);
            Assert.AreEqual(f.MonsterKind, t.Sim.Fighters[1].Monster.Kind);
            Assert.AreEqual(f.Elite, t.Sim.Fighters[1].Monster.Elite);
            Assert.AreEqual(f.Theme.Hazard, t.Sim.Config.Hazard, "luật bãi theo chủ đề");
            Assert.IsInstanceOf<LocalController>(t.Foe);
        }

        [Test]
        public void VillainFloor_Bot_SkillFromFloor_CatUntilAllSpecies()
        {
            TowerFloor f = First(x => !x.Monster && !x.Boss && !x.CounterPick && x.Block == 5);
            TowerFight t = TowerFights.Build(f, Me, Fire, Foe, 5);
            Assert.IsFalse(t.Sim.HasMonster);
            Assert.IsInstanceOf<BotController>(t.Foe);
            Assert.AreEqual(Species.Cat, t.FoeSpecies, "chưa mở nhiều loài: hiện hình mèo");
            Assert.AreEqual(f.Element, t.FoeElement);
            Assert.AreEqual((int)f.Stage, t.FoeKit.Stage);
            Assert.AreEqual(DuelBossKind.None, t.Sim.Fighters[1].Boss);

            TowerFight all = TowerFights.Build(f, Me, Fire, Foe, 5, allSpecies: true);
            Assert.AreEqual(f.Species, all.FoeSpecies);
            Assert.AreEqual((int)f.Species, all.FoeKit.Species);
        }

        [Test]
        public void CounterPickFloor_UsesElementThatBeatsMine()
        {
            TowerFloor f = First(x => x.CounterPick && x.Stage >= EvolutionStage.Child);
            TowerFight t = TowerFights.Build(f, Me, Fire, Foe, 5);
            Assert.AreEqual(BattleElement.Water, t.FoeElement);
            Assert.AreEqual(BattleElement.Water, t.Sim.Fighters[1].Kit.Element);
        }

        [Test]
        public void BabyVillain_HasNoElement()
        {
            TowerFloor f = First(x => !x.Monster && x.Stage == EvolutionStage.Baby);
            Assert.AreEqual(BattleElement.None, TowerFights.Build(f, Me, Fire, Foe, 5).FoeElement);
        }

        [Test]
        public void Bosses_MonsterBossEarly_VillainBossLate_ShifterAtTop()
        {
            TowerFight first = TowerFights.Build(TowerBook.Get(10), Me, Fire, Foe, 5);
            Assert.IsTrue(first.Monster);
            Assert.IsTrue(first.Sim.Fighters[1].Monster.Def.Boss, "tầng 10: trùm quái");

            TowerFight sixty = TowerFights.Build(TowerBook.Get(60), Me, Fire, Foe, 5);
            Assert.IsFalse(sixty.Monster);
            Assert.AreEqual(DuelBossKind.Villain, sixty.Sim.Fighters[1].Boss);

            TowerFight top = TowerFights.Build(TowerBook.Get(100), Me, Fire, Foe, 5);
            Assert.AreEqual(DuelBossKind.Shifter, top.Sim.Fighters[1].Boss);
        }

        [Test]
        public void SameFloorSameSeed_SameFight()
        {
            string Run()
            {
                TowerFight t = TowerFights.Build(TowerBook.Get(37), Me, Fire, Foe, 9);
                var me = new BotController(0.5f, 1);
                for (int i = 0; i < 30 * 60 && !t.Sim.IsOver; i++)
                {
                    t.Sim.Apply(0, me.Think(t.Sim, 0));
                    t.Sim.Apply(1, t.Foe.Think(t.Sim, 1));
                    t.Sim.Step();
                }
                return $"{t.Sim.Outcome} {t.Sim.Fighters[0].Body.Hp:R} {t.Sim.Fighters[1].Body.Hp:R}";
            }
            Assert.AreEqual(Run(), Run());
        }

        /// <summary>22/12/2026 (Dat chốt): trùm dung nham sợ Nước, kháng Lửa. Sách quái (dùng chung với Săn quái) giữ nguyên.</summary>
        [Test]
        public void LavaBoss_FearsWater_WithoutTouchingTheMonsterBook()
        {
            TowerFloor f = TowerBook.Get(50);
            Assert.AreEqual(BattleElement.Water, f.Weak);
            Assert.AreEqual(BattleElement.Fire, f.Resist);
            HuntMonster m = TowerFights.Build(f, Me, Fire, Foe, 9).Sim.Fighters[1].Monster;
            Assert.AreEqual(1, HuntElements.Match(BattleElement.Water, m.Def), "đòn Nước trong trận đau hơn");
            Assert.AreEqual(-1, HuntElements.Match(BattleElement.Fire, m.Def), "đòn Lửa bị kháng");
            Assert.AreEqual(0, HuntElements.Match(BattleElement.Steel, m.Def));
            MonsterDef book = MonsterBook.Get(MonsterKind.StoneGolem);
            Assert.AreEqual(BattleElement.Steel, book.Weak, "Người Đá Sương ở Săn quái vẫn như cũ");
            Assert.AreEqual(BattleElement.Water, book.Resist);
            Assert.AreSame(book.Special, m.Def.Special, "bộ đòn vẫn là của sách quái");

            foreach (TowerFloor x in TowerBook.Floors)
            {
                if (!x.Monster)
                {
                    Assert.AreEqual(BattleElement.None, x.Weak, x.Code);
                    continue;
                }
                MonsterDef d = TowerFights.Build(x, Me, Fire, Foe, 9).Sim.Fighters[1].Monster.Def;
                Assert.AreEqual(x.Weak, d.Weak, x.Code + ": thẻ tầng ghi sao thì trận tính vậy");
                Assert.AreEqual(x.Resist, d.Resist, x.Code);
                if (x.Number != 50) Assert.AreSame(MonsterBook.Get(x.MonsterKind), d, x.Code);
            }
        }

        /// <summary>22/12/2026 (Dat chốt): hết giờ trong tháp là thua — trước đó chạy vòng câu giờ rồi so % máu vẫn qua tầng.</summary>
        [Test]
        public void OutOfTime_IsALoss_EvenWithMoreHp()
        {
            Assert.AreEqual(-1, new DuelConfig().TimeoutLoser, "1vs1 vẫn so % máu");
            foreach (int floor in new[] { 12, 60, 100 })
            {
                TowerFight t = TowerFights.Build(TowerBook.Get(floor), Me, Fire, Foe, 9);
                DuelSimulation s = t.Sim;
                Assert.AreEqual(TowerBook.Config.TimeLimit, s.Config.DurationSeconds, "thời lượng theo sách tháp");
                Hunter me = s.Fighters[0].Body, foe = s.Fighters[1].Body;
                while (!s.IsOver)
                {
                    me.Hp = me.MaxHp;   // không ai gục được: chỉ còn hết giờ
                    foe.Hp = foe.MaxHp * 0.5f;
                    s.Apply(0, default);
                    s.Apply(1, t.Foe.Think(s, 1));
                    s.Step();
                }
                Assert.AreEqual("time", s.Reason);
                Assert.Greater(s.Fighters[0].Hp01, s.Fighters[1].Hp01, "bé còn nhiều máu hơn hẳn");
                Assert.AreEqual(BattleOutcome.Win1, s.Outcome, "mà hết giờ thì vẫn là thua");
            }
        }

        [Test]
        public void Service_BuildsFightWithCurrentPet()
        {
            var time = new ManualTimeProvider(new System.DateTime(2026, 12, 15, 8, 0, 0, System.DateTimeKind.Utc));
            var bus = new EventBus();
            GameConfig cfg = GameConfig.CreateDefault();
            var pets = new PetService(time, new SeededRandom(31), new InMemorySaveService(new NewtonsoftSerializer()), bus, cfg);
            pets.LoadOrCreate("Kem");
            var health = new HealthService(pets, time, cfg);
            var evo = new EvolutionService(pets, health, time, bus, cfg);
            var tower = new TowerService(pets, evo, health, null, time, bus, u => u);
            TowerFight t = tower.BuildFight(1, 3);
            Assert.AreEqual(evo.Stats.Hp * t.Sim.Config.HpScale * t.Sim.Config.StageHp[System.Math.Max(t.Sim.Fighters[0].Kit.Stage, t.Sim.Fighters[1].Kit.Stage)], t.Sim.Fighters[0].Body.MaxHp, 1e-3f);
            Assert.AreEqual(TowerBook.Get(1).Theme.Hazard, t.Sim.Config.Hazard);
        }
    }
}
