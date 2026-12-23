using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Garden.Scenery;

namespace PawAI.Tests
{
    /// <summary>Món nhỏ của vườn thay cho khối ghép (23/12): trái tim, vũng nước, lá sen bé ngậm, giỏ mây, bãi bậy, đồ đặt trên đá lát.</summary>
    public sealed class GardenTrinketTests
    {
        private static void Clean(MeshData m, string name, int budget)
        {
            Assert.Greater(m.TriangleCount, 0, name);
            Assert.LessOrEqual(m.TriangleCount, budget, name + ": số tam giác");
            for (int i = 0; i < m.VertexCount; i++)
            {
                Assert.IsTrue(!float.IsNaN(m.Pos[i].X + m.Pos[i].Y + m.Pos[i].Z), name + ": đỉnh hỏng " + i);
                Assert.AreEqual(1f, m.Nrm[i].Length(), 0.02f, name + ": pháp tuyến " + i);
            }
            int turned = 0;
            foreach (SceneryMat mat in new[] { SceneryMat.Solid, SceneryMat.Water })   // lá (Foliage) vẽ 2 mặt, không xét chiều
            {
                List<int> tris = m.Tris[(int)mat];
                for (int t = 0; tris != null && t < tris.Count; t += 3)
                {
                    int a = tris[t], b = tris[t + 1], c = tris[t + 2];
                    Vector3 g = Vector3.Cross(m.Pos[b] - m.Pos[a], m.Pos[c] - m.Pos[a]);
                    if (g.Length() < 1e-9f) continue;
                    if (Vector3.Dot(Vector3.Normalize(g), Vector3.Normalize(m.Nrm[a] + m.Nrm[b] + m.Nrm[c])) < -0.2f) turned++;
                }
            }
            Assert.AreEqual(0, turned, name + ": mặt quay ngược / " + m.TriangleCount);
        }

        [Test]
        public void Heart_IsPuffyClosedAndTheAskedWidth()
        {
            MeshData m = TrinketGen.Heart(0.24f, Vector4.One);
            Clean(m, "tim", 800);
            m.Bounds(out Vector3 min, out Vector3 max);
            Assert.AreEqual(0.24f, max.X - min.X, 0.006f, "bề rộng");
            Assert.AreEqual(0.108f, max.Z - min.Z, 0.01f, "độ dày: tim căng tròn, không phải miếng bìa");
            Assert.AreEqual(0f, (max.X + min.X) * 0.5f, 0.002f, "cân 2 bên");
            // kín: mỗi cạnh có đúng 2 mặt (gộp đỉnh trùng chỗ ở viền trước / sau)
            var id = new Dictionary<string, int>();
            int Weld(int i)
            {
                Vector3 p = m.Pos[i];
                string k = (Math.Round(p.X, 5) + 0.0) + "|" + (Math.Round(p.Y, 5) + 0.0) + "|" + (Math.Round(p.Z, 5) + 0.0);   // + 0.0: "-0" và "0" là một
                if (!id.TryGetValue(k, out int v)) id[k] = v = id.Count;
                return v;
            }
            var edges = new Dictionary<(int, int), int>();
            List<int> t = m.Tris[(int)SceneryMat.Solid];
            for (int i = 0; i < t.Count; i += 3)
                for (int e = 0; e < 3; e++)
                {
                    int a = Weld(t[i + e]), b = Weld(t[i + (e + 1) % 3]);
                    if (a == b) continue;
                    (int, int) k = a < b ? (a, b) : (b, a);
                    edges[k] = edges.TryGetValue(k, out int n) ? n + 1 : 1;
                }
            Assert.AreEqual(0, edges.Values.Count(n => n != 2), "tim không kín");
        }

        [Test]
        public void Puddle_IsFlatWithCrispWaterAndSoftWetRim()
        {
            for (int seed = 401; seed < 407; seed++)
            {
                MeshData m = TrinketGen.Puddle(seed);
                Clean(m, "vũng nước", 500);
                m.Bounds(out Vector3 min, out Vector3 max);
                Assert.AreEqual(0f, max.Y - min.Y, 1e-5f, "mặt nước phẳng");
                Assert.That(max.X - min.X, Is.InRange(0.8f, 1.35f), "vũng rộng khoảng 1 m");
                Assert.Greater(m.Col[0].W, 0.9f, "giữa vũng thấy rõ mặt nước");
                Assert.Greater(m.Col[0].X, 0.3f);
                for (int i = m.VertexCount - 32; i < m.VertexCount; i++) Assert.AreEqual(0f, m.Col[i].W, 1e-5f, "mép ngoài tan vào đất");
                Assert.IsTrue(m.Col.Any(c => c.X < 1e-5f && c.W > 0.4f), "có viền đất ướt sẫm quanh mép nước");
            }
        }

        [Test]
        public void PuddleSpots_LieInTheDirtOfPathsAwayFromPlacesToTap()
        {
            GardenLayout layout = GardenLayout.CreateDefault();
            var terrain = new GardenTerrain(layout);
            List<Vector4> spots = TrinketGen.PuddleSpots(terrain);
            Assert.AreEqual(6, spots.Count);
            CollectionAssert.AreEqual(spots, TrinketGen.PuddleSpots(terrain), "lần nào cũng cùng chỗ");
            for (int i = 0; i < spots.Count; i++)
            {
                var p = new Vector2(spots[i].X, spots[i].Y);
                Assert.Less(terrain.MixAt(p).Grass, 0.2f, "vũng nước nằm trên đất, không nằm trên cỏ: " + p);
                Assert.IsTrue(layout.Contains(p, 0.5f));
                Assert.AreEqual(ZoneType.None, layout.ZoneAt(p));
                Assert.IsFalse(terrain.WaterSurface(p, out _), "không trùng ao / suối");
                foreach (Vector2 d in layout.DigSpots) Assert.Greater(Vector2.Distance(p, d), 1f, "không đè ụ kho báu");
                Assert.That(spots[i].W, Is.InRange(0.6f, 1.25f));
                for (int k = i + 1; k < spots.Count; k++) Assert.Greater(Vector2.Distance(p, new Vector2(spots[k].X, spots[k].Y)), 2.3f, "2 vũng quá gần nhau");
            }
        }

        [Test]
        public void HeldLeaf_CupsTheWater()
        {
            MeshData leaf = TrinketGen.HeldLeaf(0.16f), water = TrinketGen.LeafWater(0.1f);
            Clean(leaf, "lá sen", 60);
            Clean(water, "nước trong lá", 80);
            leaf.Bounds(out Vector3 lo, out Vector3 hi);
            Assert.AreEqual(0.32f, hi.X - lo.X, 0.01f);
            Assert.Less(leaf.Pos[0].Y, -0.02f, "lòng lá lõm xuống để giữ nước");
            water.Bounds(out Vector3 wlo, out Vector3 whi);
            Assert.Less(whi.X, 0.12f, "nước nằm gọn trong lòng lá");
            Assert.Greater(water.Tris[(int)SceneryMat.Water].Count, 0, "dùng mặt nước của ao");
        }

        /// <summary>Lá sen che mưa lúc đi dạo: tán lá cao hơn chóp tai, rộng hơn đầu, cọng dừng đúng miệng dù mõm ngắn hay dài.</summary>
        [TestCase(-0.64f, 0.85f)]
        [TestCase(-0.2f, 2.2f)]
        [TestCase(-1.2f, 0.4f)]
        public void RainLeaf_CoversTheHeadAndEndsAtTheMouth(float mouthY, float mouthZ)
        {
            MeshData leaf = TrinketGen.RainLeaf(mouthY, mouthZ);
            Vector3 grip = TrinketGen.RainLeafMouth(mouthY, mouthZ);
            Clean(leaf, "lá sen che mưa", 400);
            float wide = 0f, low = 9f, near = 9f;
            foreach (Vector3 p in leaf.Pos)
            {
                float r = new Vector2(p.X, p.Z).Length();
                if (Math.Abs(p.X) > 0.2f)   // tán lá (cọng nằm giữa, x gần 0)
                {
                    wide = Math.Max(wide, r);
                    low = Math.Min(low, p.Y);
                }
                near = Math.Min(near, (p - grip).Length());
            }
            Assert.Greater(wide, 1.9f, "che được cả đầu");
            Assert.Greater(low, 0.55f, "không đè lên tai (chóp tai cao hơn đỉnh đầu chừng 0,5 bán kính)");
            Assert.Less(near, 0.08f, "cọng dừng ở miệng");
        }

        [Test]
        public void WickerBasketAndCurl_AreCleanAndSmall()
        {
            MeshData basket = TrinketGen.WickerBasket();
            Clean(basket, "giỏ mây", 5200);
            basket.Bounds(out Vector3 lo, out Vector3 hi);
            Assert.That(hi.X - lo.X, Is.InRange(0.33f, 0.4f));
            Assert.That(hi.Y, Is.InRange(0.3f, 0.36f), "có quai");
            Assert.GreaterOrEqual(lo.Y, -0.005f, "không chìm xuống đất");
            for (int seed = 1; seed < 6; seed++)
            {
                MeshData curl = TrinketGen.Curl(seed);
                Clean(curl, "bãi bậy", 520);
                curl.Bounds(out lo, out hi);
                Assert.That(hi.X - lo.X, Is.InRange(0.09f, 0.16f));
                Assert.That(hi.Y, Is.InRange(0.07f, 0.11f));
                Assert.GreaterOrEqual(lo.Y, -0.01f);
            }
        }

        [Test]
        public void StepTop_MatchesTheSlabMesh()
        {
            for (int seed = 2000; seed < 2030; seed++)
            {
                MeshData m = RockGen.SteppingStone(seed, 0.45f);
                float mid = m.Pos[m.VertexCount - 1].Y;
                Assert.AreEqual(RockGen.StepTop(seed), mid, 1e-4f, "đồ đặt lên sân đá phải nằm đúng mặt đá");
            }
        }
    }
}
