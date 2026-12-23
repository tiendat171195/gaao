using System;
using System.Numerics;
using NUnit.Framework;
using PawAI.Battle;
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
            HuntArena walk = HuntArena.For(region, R);
            foreach (SceneryItem it in ArenaScenery.Build(region, R).Items)
            {
                if (!walk.Inside(it.Pos.X, it.Pos.Z, -0.2f)) continue;
                if (OnObstacle(walk, it.Pos.X, it.Pos.Z, 0.15f)) continue;   // món chắn đúng chỗ vật cản của trận
                Assert.IsTrue(ArenaScenery.IsFloorItem(it), it.Slot + " chắn trong bãi ở " + it.Pos);
                floor++;
            }
            Assert.Greater(floor, 10, "nền bãi có hoa / nấm nhỏ / đá kê / lá súng, không trống trơn");
        }

        private static bool OnObstacle(HuntArena walk, float x, float z, float margin)
        {
            foreach (ArenaObstacle o in walk.Obstacles)
                if ((x - o.X) * (x - o.X) + (z - o.Y) * (z - o.Y) <= (o.Radius + margin) * (o.Radius + margin)) return true;
            return false;
        }

        [Test]
        public void EveryObstacleHasAVisibleBlocker([Values(0, 1, 2)] int region)
        {
            ArenaScene s = ArenaScenery.Build(region, R);
            foreach (ArenaObstacle o in HuntArena.For(region, R).Obstacles)
            {
                float tallest = 0f;
                foreach (SceneryItem it in s.Items)
                    if (!ArenaScenery.IsFloorItem(it) && Dist(it.Pos.X, it.Pos.Z, o.X, o.Y) <= o.Radius) tallest = 1f;
                foreach (Vector3 p in s.Structures.Pos)
                    if (Dist(p.X, p.Z, o.X, o.Y) <= o.Radius) tallest = Math.Max(tallest, p.Y - s.HeightAt(p.X, p.Z));
                Assert.Greater(tallest, 0.3f, $"{o.Kind} ở ({o.X}, {o.Y}) có món chắn nhìn thấy (chặn thật thì phải trông như chặn)");
            }
        }

        private static float Dist(float ax, float ay, float bx, float by) => (float)Math.Sqrt((ax - bx) * (ax - bx) + (ay - by) * (ay - by));

        [Test]
        public void SceneryEdgeIsNotCircular([Values(0, 1, 2)] int region)
        {
            float lo = float.MaxValue, hi = 0f;
            for (int k = 0; k < 64; k++)
            {
                float a = k * (float)Math.PI * 2f / 64f;
                float e = ArenaScenery.EdgeAt(region, R, (float)Math.Cos(a), (float)Math.Sin(a));
                Assert.GreaterOrEqual(e - HuntArena.For(region, R).EdgeAngle(a), 0.39f, "mép cảnh luôn ngoài vùng chơi");
                lo = Math.Min(lo, e);
                hi = Math.Max(hi, e);
            }
            Assert.Greater(hi - lo, 0.5f, "mép cảnh so le, không phải 1 vòng tròn");
        }

        [Test]
        public void StructuresAreOutsideOrLowInsideArena([Values(0, 1, 2)] int region)
        {
            ArenaScene s = ArenaScenery.Build(region, R);
            Assert.IsNotNull(s.Structures, "mỗi chương có công trình riêng (phế tích / khúc gỗ + rễ / cầu ván)");
            Assert.IsTrue(s.Structures.IsValid(out string why), why);
            HuntArena walk = HuntArena.For(region, R);
            foreach (Vector3 p in s.Structures.Pos)
                if (walk.Inside(p.X, p.Z, 0.1f) && !OnObstacle(walk, p.X, p.Z, 0.45f))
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
                if (it.Kind == PropKind.Rock)
                {
                    if (OnObstacle(HuntArena.For(region, R), it.Pos.X, it.Pos.Z, 0.15f))   // đá chặn đường phía trước: to nhưng lún thấp, không che bé
                        Assert.Less(it.Pos.Y + it.Size.Y - ArenaScenery.Build(region, R).HeightAt(it.Pos.X, it.Pos.Z), 0.45f, at);
                    else Assert.LessOrEqual(it.Size.X, 0.43f, at);
                }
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
            HuntArena walk = HuntArena.For(region, R);
            for (float x = -R - 1f; x <= R + 1f; x += 0.5f)
            for (float z = -R - 1f; z <= R + 1f; z += 0.5f)
            {
                if (!walk.Inside(x, z, 0.3f)) continue;
                bool bar = false;
                foreach (ArenaSandbar b in walk.Sandbars) bar |= Dist(x, z, b.X, b.Y) < b.Radius + 0.75f;
                if (!bar) Assert.AreEqual(floor, s.HeightAt(x, z), 0.02f, "nền bãi phẳng ở " + x + ", " + z);
            }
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
            float depth = s.WaterY - s.HeightAt(0f, -0.5f);
            Assert.That(depth, Is.InRange(0.1f, 0.3f), "nước ngập chân bé (đứng ở y = 0, chỗ đứng đầu trận), không ngập người");
            foreach (ArenaSandbar b in HuntArena.For(2, R).Sandbars)   // doi cát: trận không làm chậm ở đây, cảnh cũng khô ở đây
            {
                float sand = s.HeightAt(b.X, b.Y);
                Assert.Greater(sand, ArenaScenery.WaterLevel(2, R, b.X, b.Y), "mặt doi cát nhô khỏi nước");
                Assert.That(sand, Is.InRange(-0.03f, 0.01f), "mặt cát ngang chân bé (không lún, không lơ lửng)");
                float wx = b.X + b.Radius + 0.5f, wz = b.Y;
                Assert.Greater(ArenaScenery.WaterLevel(2, R, wx, wz), s.HeightAt(wx, wz), "ra khỏi doi là nước lại");
            }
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
        public void LargeMushroom_IsSmoothOutwardAndSizedLikeTheSmallSlot([Values(8f, 36f)] float scale)
        {
            for (int seed = 0; seed < 12; seed++)
            {
                MeshData m = MushroomGen.Cluster(5000 + seed, scale);
                Assert.IsTrue(m.IsValid(out string why), why);
                Assert.Less(m.TriangleCount, scale < 20f ? 1700 : 3000, "nhẹ đủ cho cả chục cụm trong khung");
                float top = 0f, reach = 0f;
                foreach (Vector3 p in m.Pos)
                {
                    top = Math.Max(top, p.Y);
                    reach = Math.Max(reach, Dist(p.X, p.Z, 0f, 0f));
                }
                Assert.That(top, Is.InRange(0.08f, 0.1f), "cao như ô Plant_Mushroom: đổi cụm không đổi cỡ nấm trong bãi");
                Assert.Less(reach, 0.062f, "không xòe quá chỗ đã chừa quanh cụm");
                int wrong = 0;
                System.Collections.Generic.List<int> t = m.Tris[(int)SceneryMat.Solid];
                for (int i = 0; i < t.Count; i += 3)
                {
                    Vector3 f = Vector3.Cross(m.Pos[t[i + 1]] - m.Pos[t[i]], m.Pos[t[i + 2]] - m.Pos[t[i]]);
                    if (Vector3.Dot(f, m.Nrm[t[i]] + m.Nrm[t[i + 1]] + m.Nrm[t[i + 2]]) < 0f) wrong++;
                }
                Assert.LessOrEqual(wrong, m.TriangleCount / 50, "mặt quay ra ngoài, không bị thủng khi bỏ mặt sau");
            }
        }

        [Test]
        public void MushroomWood_BigOnesUseTheLargeCluster()
        {
            int large = 0, small = 0;
            foreach (SceneryItem it in ArenaScenery.Build(1, R).Items)
            {
                if (it.Kind != PropKind.Mushroom) continue;
                bool big = it.Scale >= MushroomGen.LargeFrom;
                Assert.AreEqual(big ? ArenaScenery.LargeMushroom : "Plant_Mushroom", it.Slot, "nấm nhỏ phóng to lộ góc cạnh");
                if (big) large++;
                else small++;
            }
            Assert.Greater(large, 10);
            Assert.Greater(small, 20);
        }

        [Test]
        public void MistLake_SandAndWaterBlendWithoutSteps()
        {
            // trọng số ngập nước phải tăng dần qua mép doi cát: nhảy bậc là mép bám theo ô lưới thành răng cưa
            ArenaScene s = ArenaScenery.Build(2, R);
            foreach (ArenaSandbar b in HuntArena.For(2, R).Sandbars)
            {
                bool dry = false, wet = false;
                for (int i = 0; i < s.Ground.VertexCount; i++)
                {
                    float d = Dist(s.Ground.Pos[i].X, s.Ground.Pos[i].Z, b.X, b.Y), under = s.Ground.Extra[i].Y;
                    if (d < b.Radius - 0.4f) { dry = true; Assert.Less(under, 0.01f, "giữa doi cát khô"); }
                    if (d > b.Radius + 0.35f && d < b.Radius + 0.5f) { wet = true; Assert.Greater(under, 0.03f, "ra khỏi doi là ngập"); }
                }
                Assert.IsTrue(dry && wet, "lưới đất đủ dày quanh doi cát");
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
