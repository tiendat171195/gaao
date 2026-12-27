using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PawAI.Battle;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Bảng 20 chiêu (GDD G96): mở dần theo màn, 3 map đầu không chiêu hệ, mang 6 chiêu đi đấu, và máy đọc nét không lẫn hình nọ sang hình kia.</summary>
    public class SkillBookTests
    {
        private static BattleKit Kit(BattleElement e, int stage = 3) => new BattleKit(e, stage, (int)Species.Cat, 0);

        [Test]
        public void TwentySkills_EachWithItsOwnShape_TaughtInOrder()
        {
            Assert.AreEqual(20, SkillBook.All.Count);
            Assert.AreEqual(20, SkillBook.All.Select(k => k.Shape).Distinct().Count(), "mỗi chiêu 1 hình riêng");
            int[] at = SkillBook.All.Select(k => k.Lesson).ToArray();
            CollectionAssert.AreEqual(at.OrderBy(x => x).ToArray(), at, "xếp theo thứ tự học");
            Assert.AreEqual(-1, at[0], "chữ V biết sẵn");
            Assert.AreEqual(Shape.V, SkillBook.All[0].Shape);
            Assert.AreEqual(Shape.Z, SkillBook.TaughtAt(1).Shape, "thắng màn 1-2 thì học chữ Z");
            Assert.AreEqual(Shape.Spiral, SkillBook.TaughtAt(30).Shape, "map 4 mở đầu bằng lốc xoáy");
            Assert.Greater(at[at.Length - 1], 85, "trải tới map cuối");
        }

        [Test]
        public void FirstThreeMaps_TeachOnlyCommonSkills_ElementSkillsFromMap4()
        {
            foreach (SkillInfo k in SkillBook.All) Assert.AreEqual(k.Lesson >= 30, k.Elemental, k.Name);
            int all = SkillBook.Everything;
            Assert.AreEqual(SkillBook.Common, SkillBook.Allowed(all, Kit(BattleElement.None, 2)), "bé chưa có hệ: không chiêu hệ nào");
            Assert.AreEqual(all, SkillBook.Allowed(all, Kit(BattleElement.Fire)));
            foreach (SkillType t in new[] { SkillType.Attack, SkillType.Guard, SkillType.Heal, SkillType.Trap })
                Assert.IsTrue(SkillBook.All.Any(k => !k.Elemental && k.Type == t), "3 map đầu đã đủ loại: " + t);
        }

        [Test]
        public void EverySkill_HasACooldown_ExceptTheUltimate()
        {
            foreach (SkillInfo k in SkillBook.All)
            {
                float hunt = k.HuntCooldown, duel = DuelMoves.Wait(k.Id, Kit(BattleElement.Fire));
                if (k.Id == SkillId.Ultimate) continue;
                Assert.Greater(hunt, 2f, k.Name);
                Assert.Greater(duel, 1.5f, k.Name);
            }
        }

        [Test]
        public void Loadout_KeepsChoices_FillsUpToSix_AndNeverMore()
        {
            BattleKit fire = Kit(BattleElement.Fire), teen = Kit(BattleElement.None, 2);
            int learned = SkillBook.Learned(i => i < 40);
            int chosen = SkillBook.Bit(SkillId.Net) | SkillBook.Bit(SkillId.Roar);
            int m = SkillBook.Loadout(chosen, learned, fire);
            Assert.AreEqual(chosen, m & chosen, "chiêu đã chọn vẫn ở đó");
            Assert.AreEqual(SkillBook.LoadoutSize, SkillBook.CountOf(m));
            Assert.AreEqual(0, SkillBook.Loadout(SkillBook.Bit(SkillId.Spirit), learned, fire) & SkillBook.Bit(SkillId.Spirit), "chưa học thì không mang được");
            Assert.AreEqual(0, SkillBook.Loadout(0, SkillBook.Everything, teen) & ~SkillBook.Common);
            Assert.AreEqual(1, SkillBook.CountOf(SkillBook.Loadout(0, SkillBook.Learned(i => false), Kit(BattleElement.None, 0))), "bé mới nở: chỉ chữ V");
        }

        [Test]
        public void Safe_CleansWhateverTheNetworkSends()
        {
            foreach (int raw in new[] { -1, 0, int.MaxValue, 1, 1 << 30, SkillBook.Everything })
            {
                foreach (BattleKit k in new[] { Kit(BattleElement.None, 0), Kit(BattleElement.None, 2), Kit(BattleElement.Water), Kit(BattleElement.Shadow, 4) })
                {
                    int m = SkillBook.Safe(raw, k);
                    Assert.Greater(m, 0);
                    Assert.LessOrEqual(SkillBook.CountOf(m), SkillBook.LoadoutSize);
                    Assert.AreEqual(m, SkillBook.Allowed(m, k));
                    Assert.AreEqual(m, SkillBook.Safe(m, k), "lọc lần 2 không đổi (2 máy + máy chủ khớp nhau)");
                }
            }
        }

        // ------------------------------------------------------------------ đọc nét

        /// <summary>Biết đủ 20 hình mà vẽ tay vừa (kiểu người thường, cong, méo, nghiêng) vẫn đọc đúng; không hình nào hay bị nhầm sang hình khác.</summary>
        [Test]
        public void ReadsEachShape_AmongAllTwenty()
        {
            const int n = 40;
            int known = SkillBook.Shapes(SkillBook.Everything);
            foreach (SkillInfo k in SkillBook.All)
            {
                int right = 0;
                for (int i = 0; i < n; i++)
                    if (RuneReader.Read(new HandDrawn(1000 + i).Draw(k.Shape, 0.4f), 0f, known, 0) == k.Shape) right++;
                Assert.GreaterOrEqual(right, (int)(n * 0.92f), k.Name + " " + k.Shape + ": " + right + "/" + n);
            }
        }

        [Test]
        public void ShapesNotLearntYet_AreNeverRead()
        {
            int baby = SkillBook.Shapes(SkillBook.Learned(i => i < 1));
            foreach (SkillInfo k in SkillBook.All)
            {
                Shape s = RuneReader.Read(new HandDrawn(5).Draw(k.Shape, 0.2f), 0f, baby, 0);
                Assert.IsTrue(s == Shape.None || s == Shape.V, k.Shape + " đọc ra " + s);
            }
        }
    }
}
