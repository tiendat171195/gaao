using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Battle;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Sách tháp (GDD G53): 100 tầng, 10 chủ đề, boss mỗi 10 tầng, độ khó tăng dần, cố định theo số tầng.</summary>
    public class TowerBookTests
    {
        [SetUp]
        public void Fresh() => TowerBook.Rebuild();

        [Test]
        public void HundredFloors_TenThemes_EachThemeTenFloors()
        {
            Assert.AreEqual(100, TowerBook.Floors.Count);
            Assert.AreEqual(10, TowerBook.Themes.Count);
            var names = new HashSet<string>();
            foreach (TowerTheme t in TowerBook.Themes)
            {
                Assert.IsTrue(names.Add(t.Name), "tên chủ đề trùng: " + t.Name);
                Assert.AreNotEqual(DuelHazard.None, t.Hazard, t.Name + " có luật bãi");
                Assert.IsNotNull(t.Boss, t.Name + " có boss");
            }
            for (int n = 1; n <= 100; n++)
            {
                TowerFloor f = TowerBook.Get(n);
                Assert.AreEqual(n, f.Number);
                Assert.AreEqual((n - 1) / 10, f.Block);
                Assert.AreSame(TowerBook.Themes[f.Block], f.Theme);
                Assert.IsFalse(string.IsNullOrEmpty(f.FoeName), "tầng " + n + " có tên đối thủ");
                Assert.Greater(f.Coins, 0);
            }
            Assert.AreEqual("Rừng Nấm", TowerBook.Get(1).Theme.Name);
            Assert.AreEqual("Hồ Sương Mù", TowerBook.Get(11).Theme.Name);
            Assert.AreEqual("Đỉnh Tháp Sấm", TowerBook.Get(100).Theme.Name);
        }

        [Test]
        public void EveryTenthFloor_IsBoss_FifthElite_SeventhTrial()
        {
            for (int n = 1; n <= 100; n++)
            {
                TowerFloor f = TowerBook.Get(n);
                int k = (n - 1) % 10 + 1;
                Assert.AreEqual(k == 10, f.Boss, "tầng " + n);
                Assert.AreEqual(k == 5, f.Elite, "tầng " + n);
                Assert.AreEqual(k == 7, f.Kind == TowerFloorKind.Trial, "tầng " + n);
                Assert.AreEqual(k == 7, f.Trial != TowerTrial.None, "tầng " + n + " thử thách có điều kiện");
                if (f.Boss) Assert.AreEqual(f.Theme.Boss.Name, f.FoeName);
            }
            Assert.IsTrue(TowerBook.Get(100).Shifter, "Chúa Tể Bóng Đêm đổi hệ theo giai đoạn");
            Assert.AreEqual("Chúa Tể Bóng Đêm", TowerBook.Get(100).FoeName);
        }

        [Test]
        public void Opponents_MixMonstersAndVillains_InEveryBlock()
        {
            for (int b = 0; b < 10; b++)
            {
                int monsters = 0, villains = 0;
                for (int k = 1; k <= 9; k++)
                {
                    TowerFloor f = TowerBook.Get(b * 10 + k);
                    if (f.Monster)
                    {
                        monsters++;
                        CollectionAssert.Contains(f.Theme.Monsters, f.MonsterKind, "quái đúng chủ đề");
                        Assert.IsFalse(MonsterBook.Get(f.MonsterKind).Boss, "tầng thường không gặp quái trùm");
                    }
                    else
                    {
                        villains++;
                        CollectionAssert.Contains(f.Theme.Villains, f.Species, "loài đúng chủ đề");
                    }
                }
                Assert.GreaterOrEqual(monsters, 3, "khối " + b);
                Assert.GreaterOrEqual(villains, 4, "khối " + b);
            }
            int monsterBosses = 0;
            for (int b = 0; b < 10; b++)
                if (TowerBook.Get(b * 10 + 10).Monster)
                {
                    monsterBosses++;
                    Assert.IsTrue(MonsterBook.Get(TowerBook.Get(b * 10 + 10).MonsterKind).Boss);
                }
            Assert.AreEqual(5, monsterBosses, "5 boss quái trùm + 5 boss bé nhiễm bóng");
        }

        [Test]
        public void Difficulty_RisesFloorByFloor_BossesAreSpikes()
        {
            float Strength(TowerFloor f) => (float)System.Math.Pow(3.0, (int)f.Stage) * f.StatFactor * (f.HpFactor + 1f) * (0.5f + f.BotSkill);
            float prevBoss = 0f;
            for (int b = 0; b < 10; b++)
            {
                TowerFloor boss = TowerBook.Get(b * 10 + 10);
                for (int k = 1; k <= 9; k++)
                    Assert.Greater(Strength(boss), Strength(TowerBook.Get(b * 10 + k)), "boss khối " + b + " mạnh hơn tầng " + k);
                Assert.Greater(Strength(boss), prevBoss, "boss sau mạnh hơn boss trước");
                prevBoss = Strength(boss);
                Assert.Greater(Strength(TowerBook.Get(b * 10 + 5)), Strength(TowerBook.Get(b * 10 + 4)), "tinh anh là bậc nhảy");
            }
            for (int n = 2; n <= 100; n++)
            {
                Assert.GreaterOrEqual((int)TowerBook.Get(n).Stage, (int)TowerBook.Get(n - 1).Stage, "giai đoạn không lùi");
                if (TowerBook.Get(n).Stage == TowerBook.Get(n - 1).Stage)   // sang giai đoạn mới thì bot hạ tay nghề (đối thủ đã to hơn hẳn)
                    Assert.GreaterOrEqual(TowerBook.Get(n).BotSkill + 0.11f, TowerBook.Get(n - 1).BotSkill, "tay nghề không tụt mạnh");
            }
            Assert.AreEqual(EvolutionStage.Baby, TowerBook.Get(1).Stage);
            Assert.AreEqual(EvolutionStage.Child, TowerBook.Get(6).Stage);
            Assert.AreEqual(EvolutionStage.Teen, TowerBook.Get(21).Stage);
            Assert.AreEqual(EvolutionStage.Adult, TowerBook.Get(46).Stage);
            Assert.AreEqual(EvolutionStage.Ultimate, TowerBook.Get(81).Stage);
            Assert.Less(TowerBook.Get(1).BotSkill, 0.25f);
            Assert.Greater(TowerBook.Get(100).BotSkill, 0.6f);
        }

        [Test]
        public void SameStage_LaterFloorsHarder()
        {
            // cùng giai đoạn Adult: tầng 6 khối 6 (56) khó hơn tầng 6 khối 5 (46... là tầng 1 khối 5): so cùng vị trí trong khối
            for (int k = 1; k <= 10; k++)
            {
                TowerFloor a = TowerBook.Get(50 + k), b = TowerBook.Get(70 + k);
                Assert.AreEqual(EvolutionStage.Adult, a.Stage);
                Assert.AreEqual(EvolutionStage.Adult, b.Stage);
                Assert.Greater(b.StatFactor, a.StatFactor, "vị trí " + k);
            }
        }

        [Test]
        public void Floors_AreFixed_SameEveryBuild()
        {
            var first = new List<string>();
            foreach (TowerFloor f in TowerBook.Floors) first.Add(f.FoeName + "|" + f.Monster + "|" + f.Element + "|" + f.Style);
            TowerBook.Rebuild();
            for (int i = 0; i < 100; i++)
            {
                TowerFloor f = TowerBook.Floors[i];
                Assert.AreEqual(first[i], f.FoeName + "|" + f.Monster + "|" + f.Element + "|" + f.Style, "tầng " + (i + 1));
            }
        }

        [Test]
        public void CounterPick_OnlyLateFloorsFromSecondBlock_BabyHasNoElement()
        {
            for (int n = 1; n <= 100; n++)
            {
                TowerFloor f = TowerBook.Get(n);
                if (f.CounterPick)
                {
                    Assert.GreaterOrEqual(f.Block, 1);
                    Assert.IsTrue(f.InBlock == 6 || f.InBlock == 9);
                    Assert.IsFalse(f.Monster);
                }
                if (f.Stage == EvolutionStage.Baby && !f.Monster) Assert.AreEqual(BattleElement.None, f.Element);
                if (f.Trial == TowerTrial.NoGuard)   // bé người chơi có khiên hệ từ Adult (G58): đòi sớm hơn là thử thách tự đạt
                {
                    BattleKit pet = BattleKit.For((int)f.Stage, (int)AdultForm.Fire);
                    Assert.IsTrue(pet.ElementGuard, "tầng " + n + ": chưa có khiên thì không đòi bỏ khiên");
                }
            }
        }
    }
}
