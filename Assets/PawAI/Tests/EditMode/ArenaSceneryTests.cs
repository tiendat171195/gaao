using System;
using System.Numerics;
using NUnit.Framework;
using PawAI.Garden.Scenery;

namespace PawAI.Tests
{
    /// <summary>
    /// Cảnh bãi săn chương 1–3 (ArenaScenery): tất định, không lấn vào bãi, phía trước bãi (phía camera) chỉ món thấp,
    /// mặt đất phẳng trong bãi, mỗi món có bản dựng bằng code khi thiếu model, sương bắt đầu sau bãi.
    /// </summary>
    public class ArenaSceneryTests
    {
        private const float R = 6f;

        [Test]
        public void SupportsChapterOneToThreeOnly()
        {
            Assert.IsTrue(ArenaScenery.Supports(0));
            Assert.IsTrue(ArenaScenery.Supports(2));
            Assert.IsFalse(ArenaScenery.Supports(3));
            Assert.IsFalse(ArenaScenery.Supports(-1));
        }

        [Test]
        public void BuildIsDeterministic([Values(0, 1, 2)] int region)
        {
            ArenaScene a = ArenaScenery.Build(region, R), b = ArenaScenery.Build(region, R);
            Assert.AreEqual(a.Items.Count, b.Items.Count);
            for (int i = 0; i < a.Items.Count; i++)
            {
                Assert.AreEqual(a.Items[i].Slot, b.Items[i].Slot);
                Assert.AreEqual(a.Items[i].Pos, b.Items[i].Pos);
            }
            Assert.Greater(a.Items.Count, 80, "bãi có đủ cảnh vật");
        }

        [Test]
        public void NothingInsideArena([Values(0, 1, 2)] int region)
        {
            foreach (SceneryItem it in ArenaScenery.Build(region, R).Items)
                Assert.GreaterOrEqual(new Vector2(it.Pos.X, it.Pos.Z).Length(), R + 0.2f, it.Slot + " lấn vào bãi");
        }

        [Test]
        public void FrontOfArenaHasOnlyLowItems([Values(0, 1, 2)] int region)
        {
            foreach (SceneryItem it in ArenaScenery.Build(region, R).Items)
            {
                if (it.Pos.Z >= -R * 0.2f || Math.Abs(it.Pos.X) > R + 6f) continue;   // giữa camera và bãi (rừng xa 2 bên ngoài khung thì được)
                string at = it.Slot + " ở " + it.Pos;
                Assert.AreNotEqual(PropKind.Tree, it.Kind, at);
                Assert.AreNotEqual(PropKind.FarTree, it.Kind, at);
                if (it.Kind == PropKind.Mushroom) Assert.LessOrEqual(it.Scale, 4.01f, at);
                if (it.Kind == PropKind.Rock) Assert.LessOrEqual(it.Size.X, 0.43f, at);
                if (it.Kind == PropKind.Bush)
                {
                    Assert.LessOrEqual(it.Scale, 0.51f, at);
                    Assert.GreaterOrEqual(Math.Abs(it.Pos.X), R * 0.6f, at);
                }
                Assert.AreNotEqual(PropKind.Reeds, it.Kind, at);
            }
        }

        [Test]
        public void GroundIsFlatInsideArenaAndValid([Values(0, 1, 2)] int region)
        {
            ArenaScene s = ArenaScenery.Build(region, R);
            Assert.IsTrue(s.Ground.IsValid(out string why), why);
            for (float x = -R; x <= R; x += 0.5f)
            for (float z = -R; z <= R; z += 0.5f)
                if (x * x + z * z <= R * R) Assert.AreEqual(0f, s.HeightAt(x, z), 0.01f);
            Assert.Greater(s.HeightAt(0f, 40f), 1f, "đồi phía sau làm nền");
        }

        [Test]
        public void MistLakeHasWaterAndLilies()
        {
            ArenaScene s = ArenaScenery.Build(2, R);
            Assert.IsNotNull(s.Water);
            Assert.IsTrue(s.Water.IsValid(out string why), why);
            int lilies = 0;
            foreach (SceneryItem it in s.Items)
                if (it.Kind == PropKind.LilyPad)
                {
                    lilies++;
                    Assert.Greater(it.Pos.Y, ArenaScenery.LakeLevel, "lá súng nổi trên mặt hồ");
                    Assert.Less(s.HeightAt(it.Pos.X, it.Pos.Z), ArenaScenery.LakeLevel, "lá súng nằm trong lòng hồ");
                }
            Assert.Greater(lilies, 5);
            Assert.IsNull(ArenaScenery.Build(0, R).Water);
        }

        [Test]
        public void EveryItemHasCodeFallback([Values(0, 1, 2)] int region)
        {
            foreach (SceneryItem it in ArenaScenery.Build(region, R).Items)
            {
                Assert.IsFalse(string.IsNullOrEmpty(it.Slot));
                Assert.Greater(SceneryMeshes.For(it).TriangleCount, 0, it.Slot + " không dựng được bằng code");
            }
        }

        [Test]
        public void FogStartsBehindArena([Values(0, 1, 2)] int region)
        {
            ArenaScene s = ArenaScenery.Build(region, R);
            Assert.Greater(s.FogStart, 24f, "camera cách bé ~23 m: sương không phủ bãi");
            Assert.Greater(s.FogEnd, s.FogStart + 20f);
        }
    }
}
