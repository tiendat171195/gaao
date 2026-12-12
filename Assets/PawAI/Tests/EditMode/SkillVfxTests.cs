using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Battle;
using PawAI.Core.Fx;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Phase 25: texture hiệu ứng tạo bằng code + kiểu chiêu riêng theo loài × hệ (bộ dùng chung PvE / PvP).</summary>
    public class SkillVfxTests
    {
        [Test]
        public void EveryCell_IsInRange_DeterministicAndClearAtCorners()
        {
            for (int c = 0; c < FxTextureMath.Count; c++)
            {
                float corner = FxTextureMath.Mask(c, 0.999f, 0.999f, out _);
                Assert.Less(corner, 0.05f, $"ô {c}: góc phải trong suốt (không lộ mép vuông)");
                float peak = 0f;
                for (int y = 0; y < 24; y++)
                    for (int x = 0; x < 24; x++)
                    {
                        float u = x / 11.5f - 1f, v = y / 11.5f - 1f;
                        float a = FxTextureMath.Mask(c, u, v, out float hot);
                        Assert.That(a, c < 4 ? Is.GreaterThanOrEqualTo(0f) : Is.InRange(0f, 1f), $"ô {c}");   // 4 ô cũ giữ nguyên hình cũ (GlowFx tự kẹp 0..1)
                        Assert.That(hot, Is.InRange(0f, 1f), $"ô {c}");
                        Assert.AreEqual(a, FxTextureMath.Mask(c, u, v, out _), $"ô {c}: cùng điểm phải ra cùng giá trị");
                        if (a > peak) peak = a;
                    }
                Assert.Greater(peak, 0.3f, $"ô {c}: phải có hình");
            }
        }

        [Test]
        public void ClawRibbon_IsSharpAtBothEnds_AndThickestPastTheMiddle()
        {
            Assert.Less(FxTextureMath.RibbonWidth(0f), 0.02f);
            Assert.Less(FxTextureMath.RibbonWidth(1f), 0.02f);
            float best = 0f, at = 0f;
            for (int i = 0; i <= 100; i++)
            {
                float w = FxTextureMath.RibbonWidth(i / 100f);
                if (w > best) { best = w; at = i / 100f; }
            }
            Assert.Greater(best, 0.9f);
            Assert.That(at, Is.InRange(0.5f, 0.75f), "vệt dày nhất ở chỗ móng đang rạch, hơi lệch về mũi");
        }

        [Test]
        public void ClawRibbon_HeadLeadsTail_AndMeetsAtEnd()
        {
            float prevHead = 0f, prevTail = 0f;
            for (int i = 0; i <= 40; i++)
            {
                FxTextureMath.RibbonSpan(i * 0.01f, 0.08f, 0.32f, out float tail, out float head);
                Assert.GreaterOrEqual(head + 1e-5f, prevHead);
                Assert.GreaterOrEqual(tail + 1e-5f, prevTail);
                Assert.GreaterOrEqual(head + 1e-5f, tail);
                prevHead = head;
                prevTail = tail;
            }
            FxTextureMath.RibbonSpan(0.32f, 0.08f, 0.32f, out float t1, out float h1);
            Assert.AreEqual(1f, h1, 1e-3f);
            Assert.AreEqual(h1, t1, 0.02f);
        }

        [Test]
        public void Cat_HasThreeOwnMovesPerElement_LastIsUltimate()
        {
            var all = new HashSet<MoveStyle>();
            for (int e = 1; e <= 5; e++)
            {
                var kit = new BattleKit((BattleElement)e, 4, (int)Species.Cat, 0);
                MoveStyle a = MoveStyles.For(kit, 0), b = MoveStyles.For(kit, 1), u = MoveStyles.For(kit, 2);
                Assert.AreNotEqual(MoveStyle.None, a);
                Assert.IsTrue(all.Add(a) && all.Add(b) && all.Add(u), $"hệ {e}: 3 chiêu phải khác nhau và không trùng hệ khác");
                Assert.IsFalse(MoveStyles.IsUltimate(a));
                Assert.IsFalse(MoveStyles.IsUltimate(b));
                Assert.IsTrue(MoveStyles.IsUltimate(u));
            }
            Assert.AreEqual(15, all.Count);
        }

        [Test]
        public void HuntSkills_CarryTheCatStyle_ByStage()
        {
            var teen = new BattleKit(BattleElement.Fire, 1, (int)Species.Cat, 0);
            var adult = new BattleKit(BattleElement.Fire, 3, (int)Species.Cat, 0);
            Assert.AreEqual(MoveStyle.CatFireClaws, HuntSkills.Special(teen).Style);
            Assert.AreEqual(MoveStyle.CatFirePounce, HuntSkills.Special(adult).Style);
            Assert.AreEqual(MoveStyle.CatFireNineLives, HuntSkills.Ultimate(adult).Style);
        }

        [Test]
        public void OtherSpecies_FallBackToElementLook_UntilTheirOwnMovesShip()
        {
            var dog = new BattleKit(BattleElement.Water, 4, (int)Species.Dog, 0);
            Assert.AreEqual(MoveStyle.None, MoveStyles.For(dog, 0));
            Assert.AreEqual(MoveStyle.None, MoveStyles.For(dog, 2));
            Assert.AreEqual(MoveStyle.None, MoveStyles.For(new BattleKit(BattleElement.None, 4, (int)Species.Cat, 0), 0));
            Assert.AreEqual(MoveStyle.None, HuntSkills.Ultimate(dog).Style);
        }
    }
}
