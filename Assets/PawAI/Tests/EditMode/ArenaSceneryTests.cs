using System;
using System.Numerics;
using NUnit.Framework;
using PawAI.Garden.Scenery;

namespace PawAI.Tests
{
    /// <summary>
    /// Cảnh bãi săn chương 1–3 (ArenaScenery): tất định; trong bãi chỉ món sát đất (hoa, nấm nhỏ, đá kê, lá súng), món chắn ở ngoài;
    /// phía trước bãi (phía camera) chỉ món thấp; nền bãi phẳng (Hồ Sương: đáy cát ngập nước cạn); mép cảnh không tròn;
    /// mỗi món có bản dựng bằng code khi thiếu model; sương bắt đầu sau bãi.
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
        public void OnlyFloorItemsInsideArena([Values(0, 1, 2)] int region)
        {
            int floor = 0;
            foreach (SceneryItem it in ArenaScenery.Build(region, R).Items)
            {
                if (new Vector2(it.Pos.X, it.Pos.Z).Length() >= R + 0.2f) continue;
                Assert.IsTrue(ArenaScenery.IsFloorItem(it), it.Slot + " chắn trong bãi ở " + it.Pos);
                floor++;
            }
            Assert.Greater(floor, 10, "nền bãi có hoa / nấm nhỏ / đá kê / lá súng, không trống trơn");
        }

        [Test]
        public void SceneryEdgeIsNotCircular([Values(0, 1, 2)] int region)
        {
            float lo = float.MaxValue, hi = 0f;
            for (int k = 0; k < 64; k++)
            {
                float a = k * (float)Math.PI * 2f / 64f;
                float e = ArenaScenery.EdgeAt(region, R, (float)Math.Cos(a), (float)Math.Sin(a));
                lo = Math.Min(lo, e);
                hi = Math.Max(hi, e);
            }
            Assert.GreaterOrEqual(lo, R + 0.4f, "mép cảnh luôn ngoài vùng chơi");
            Assert.Greater(hi - lo, 0.5f, "mép cảnh so le, không phải 1 vòng tròn");
        }

        [Test]
        public void StructuresAreOutsideOrLowInsideArena([Values(0, 1, 2)] int region)
        {
            ArenaScene s = ArenaScenery.Build(region, R);
            Assert.IsNotNull(s.Structures, "mỗi chương có công trình riêng (phế tích / khúc gỗ + rễ / cầu ván)");
            Assert.IsTrue(s.Structures.IsValid(out string why), why);
            foreach (Vector3 p in s.Structures.Pos)
                if (new Vector2(p.X, p.Z).Length() < R - 0.1f)
                    Assert.Less(p.Y - s.HeightAt(p.X, p.Z), 0.3f, "trong bãi chỉ rễ thấp sát đất ở " + p);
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
            float floor = region == 2 ? ArenaScenery.LakeFloor : 0f;
            for (float x = -R; x <= R; x += 0.5f)
            for (float z = -R; z <= R; z += 0.5f)
                if (x * x + z * z <= R * R) Assert.AreEqual(floor, s.HeightAt(x, z), 0.02f, "nền bãi phẳng ở " + x + ", " + z);
        }

        [Test]
        public void HilltopDropsBehindAndHollowRisesAround()
        {
            Assert.Less(ArenaScenery.Build(0, R).HeightAt(0f, R + 14f), -4f, "đồi gió: sau bãi là vực xuống thung lũng");
            ArenaScene wood = ArenaScenery.Build(1, R);
            Assert.Greater(wood.HeightAt(0f, R + 10f), 1.5f, "rừng nấm: hõm đất, phía sau dâng cao");
            Assert.Less(wood.HeightAt(R + 9f, 0f), wood.HeightAt(0f, R + 9f), "2 bên (lối quái vào) thấp hơn phía sau");
        }

        [Test]
        public void MistLakeFightIsInShallowWater()
        {
            ArenaScene s = ArenaScenery.Build(2, R);
            Assert.IsTrue(s.Shallow);
            Assert.IsNotNull(s.Water);
            Assert.IsTrue(s.Water.IsValid(out string why), why);
            float depth = s.WaterY - s.HeightAt(0f, 0f);
            Assert.That(depth, Is.InRange(0.1f, 0.3f), "nước ngập chân bé (đứng ở y = 0), không ngập người");
            Assert.Greater(s.WaterY, 0f, "mặt nước trên chân bé");
            int lilies = 0, inside = 0;
            foreach (SceneryItem it in s.Items)
                if (it.Kind == PropKind.LilyPad)
                {
                    lilies++;
                    if (new Vector2(it.Pos.X, it.Pos.Z).Length() < R) inside++;
                    Assert.Greater(it.Pos.Y, s.WaterY, "lá súng nổi trên mặt nước");
                    Assert.Less(s.HeightAt(it.Pos.X, it.Pos.Z), s.WaterY, "lá súng nằm trên nước");
                }
            Assert.Greater(lilies, 8);
            Assert.Greater(inside, 3, "lá súng ngay trong bãi đánh");
            Assert.Less(s.HeightAt(0f, R + 6f), s.WaterY - 0.3f, "ngoài bãi là hồ sâu (không phải bãi đất)");
            Assert.IsNull(ArenaScenery.Build(0, R).Water);
            Assert.IsFalse(ArenaScenery.Build(0, R).Shallow);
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
