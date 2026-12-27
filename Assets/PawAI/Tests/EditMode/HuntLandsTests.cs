using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using PawAI.Battle;
using PawAI.Garden.Scenery;

namespace PawAI.Tests
{
    /// <summary>
    /// Cảnh trận riêng của map 4–10 (HuntLands): mỗi map 1 cảnh khác nhau, tất định; nền bãi phẳng tới tận chỗ quái đứng chờ vào;
    /// chỗ trận chặn thì có món chắn nhìn thấy, ngoài ra trong bãi không có gì cao; phía camera chỉ món thấp; nhẹ hơn 3 bãi gốc.
    /// </summary>
    public class HuntLandsTests
    {
        private const float R = 6f;
        private static readonly int[] Maps = { 3, 4, 5, 6, 7, 8, 9 };
        private static readonly Dictionary<int, ArenaScene> Cache = new Dictionary<int, ArenaScene>();

        private static ArenaScene Of(int map)
        {
            if (!Cache.TryGetValue(map, out ArenaScene s)) Cache[map] = s = ArenaScenery.Build(HuntMaps.Get(map).Arena, R, HuntMaps.Get(map));
            return s;
        }

        private static float Dist(float ax, float ay, float bx, float by) => (float)Math.Sqrt((ax - bx) * (ax - bx) + (ay - by) * (ay - by));

        private static bool OnObstacle(HuntArena walk, float x, float z, float margin)
        {
            foreach (ArenaObstacle o in walk.Obstacles)
                if (Dist(x, z, o.X, o.Y) <= o.Radius + margin) return true;
            return false;
        }

        [Test]
        public void MapsFourToTenEachHaveTheirOwnLand()
        {
            var seen = new HashSet<HuntLand>();
            for (int i = 0; i < HuntMaps.Count; i++)
            {
                HuntLand land = HuntMaps.Get(i).Land;
                if (i < 3) Assert.AreEqual(HuntLand.None, land, "map 1–3 giữ cảnh gốc");
                else Assert.IsTrue(land != HuntLand.None && seen.Add(land), "map " + (i + 1) + " có cảnh riêng, không trùng map khác");
            }
            Assert.AreEqual(HuntLand.None, ArenaScenery.Build(0, R).Land, "1vs1 không đổi");
        }

        [Test]
        public void BuildIsDeterministicAndValid([ValueSource(nameof(Maps))] int map)
        {
            HuntMap look = HuntMaps.Get(map);
            ArenaScene a = Of(map), b = ArenaScenery.Build(look.Arena, R, look);
            Assert.AreEqual(look.Land, a.Land);
            Assert.AreEqual(a.Items.Count, b.Items.Count);
            Assert.AreEqual(a.Structures.VertexCount, b.Structures.VertexCount);
            for (int i = 0; i < a.Structures.VertexCount; i += 37) Assert.AreEqual(a.Structures.Pos[i], b.Structures.Pos[i]);
            foreach (MeshData m in Meshes(a)) Assert.IsTrue(m.IsValid(out string why), m.Name + ": " + why);
            Assert.Greater(a.FogStart, 24f, "sương bắt đầu sau bãi");
            Assert.IsNotNull(a.Motes);
        }

        private static IEnumerable<MeshData> Meshes(ArenaScene s)
        {
            yield return s.Ground;
            yield return s.Structures;
            if (s.Plants != null) yield return s.Plants;
            foreach (ArenaLayer l in s.Layers) yield return l.Mesh;
            foreach (ArenaSpin p in s.Spins) yield return p.Mesh;
        }

        [Test]
        public void GroundIsFlatUnderTheFightAndWhereFoesWait([ValueSource(nameof(Maps))] int map)
        {
            ArenaScene s = Of(map);
            HuntArena walk = HuntArena.For(s.Region, R);
            for (int k = 0; k < 72; k++)
            {
                float a = k * (float)Math.PI / 36f, c = (float)Math.Cos(a), n = (float)Math.Sin(a);
                for (float r = 0f; r <= walk.EdgeAngle(a) + 1.7f; r += 0.4f)   // quái ra trận ở mép + 0,6 + cỡ thân (HuntSimulation.Spawn)
                    Assert.That(s.HeightAt(c * r, n * r), Is.InRange(-0.06f, 0.12f), $"nền phẳng ở góc {k * 5}°, cách tâm {r:0.0} m");
            }
        }

        [Test]
        public void EveryObstacleHasAVisibleBlocker([ValueSource(nameof(Maps))] int map)
        {
            ArenaScene s = Of(map);
            foreach (ArenaObstacle o in HuntArena.For(s.Region, R).Obstacles)
            {
                float top = 0f, reach = 0f;
                foreach (Vector3 p in s.Structures.Pos)
                {
                    float d = Dist(p.X, p.Z, o.X, o.Y);
                    if (d > o.Radius * 1.45f) continue;
                    if (d <= o.Radius) top = Math.Max(top, p.Y);
                    if (p.Y > 0.05f) reach = Math.Max(reach, d);
                }
                Assert.Greater(top, 0.35f, $"{o.Kind} ở ({o.X}, {o.Y}): trận chặn thì phải trông như chặn");
                Assert.Greater(reach, o.Radius * 0.6f, "món chắn to gần bằng vòng chặn thật");
                if (o.Y < -R * 0.2f) Assert.Less(top, 0.85f, "vật cản phía trước thấp, không che bé");
            }
        }

        [Test]
        public void NothingTallInsideTheArenaOrInFrontOfTheCamera([ValueSource(nameof(Maps))] int map)
        {
            ArenaScene s = Of(map);
            HuntArena walk = HuntArena.For(s.Region, R);
            foreach (MeshData m in new[] { s.Structures, s.Plants })
            {
                if (m == null) continue;
                foreach (Vector3 p in m.Pos)
                {
                    if (OnObstacle(walk, p.X, p.Z, 0.5f)) continue;
                    if (walk.Inside(p.X, p.Z, 0.1f)) Assert.Less(p.Y, 0.2f, m.Name + ": trong bãi chỉ món sát đất, ở " + p);
                    else if (p.Z < -R * 0.2f && Math.Abs(p.X) < 7f) Assert.Less(p.Y, 0.75f, m.Name + ": giữa camera và bãi chỉ món thấp, ở " + p);
                }
            }
            foreach (SceneryItem it in s.Items)
            {
                Assert.IsFalse(walk.Inside(it.Pos.X, it.Pos.Z, -1.2f), it.Slot + " mọc trong bãi ở " + it.Pos);
                Assert.IsTrue(it.Pos.Z > -R * 0.2f || Math.Abs(it.Pos.X) > R + 4f, it.Slot + " chắn trước camera ở " + it.Pos);
            }
        }

        [Test]
        public void LighterThanTheOldArenas([ValueSource(nameof(Maps))] int map)
        {
            ArenaScene s = Of(map);
            int tris = 0;
            foreach (MeshData m in Meshes(s)) tris += m.TriangleCount;
            foreach (SceneryItem it in s.Items) tris += SceneryMeshes.For(it).TriangleCount;
            Assert.Less(tris, 62000, "nhẹ hơn hẳn 3 bãi gốc (~97–132 nghìn tam giác)");
            Assert.LessOrEqual(s.Layers.Count, 4, "mỗi lớp tự sáng là 1 lượt vẽ");
        }

        [Test]
        public void GlowingLayersMatchTheMap()
        {
            Assert.IsTrue(HasMode(3, 0), "Núi Lửa có dung nham");
            Assert.IsTrue(HasMode(8, 1), "Đỉnh Mây có biển mây");
            Assert.IsTrue(HasMode(9, 2), "Cổng Sao có màng cổng xoáy");
            Assert.AreEqual(1, Of(8).Spins.Count, "cối xay gió quay");
            Assert.IsFalse(Of(7).Shallow, "Hồ Băng không bắn nước");
            Assert.IsNull(Of(7).Water);
        }

        private static bool HasMode(int map, int mode)
        {
            foreach (ArenaLayer l in Of(map).Layers) if (l.Mode == mode) return true;
            return false;
        }
    }
}
