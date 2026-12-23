using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using PawAI.Garden;
using PawAI.Garden.Scenery;

namespace PawAI.Tests
{
    /// <summary>23/12: dựng vườn chia cho nhiều nhân máy + tra bảng tính sẵn — phải ra đúng như cách tính thẳng, lần nào cũng như nhau.</summary>
    public class SceneryBuildTests
    {
        private static IEnumerable<Vector2> Points(int count, float reach)
        {
            var rnd = new Random(11);
            for (int i = 0; i < count; i++) yield return new Vector2((float)(rnd.NextDouble() * 2 - 1) * reach, (float)(rnd.NextDouble() * 2 - 1) * reach);
        }

        [Test]
        public void TrailDistance_IsTheRealDistance()
        {
            var t = new GardenTerrain(GardenLayout.CreateDefault());
            foreach (Vector2 p in Points(1500, 45f))
            {
                float want = float.MaxValue;
                foreach (List<Vector2> line in t.Trails) want = Math.Min(want, TerrainMath.PolylineDistance(line, p, out _));
                Assert.AreEqual(want, t.TrailDistance(p), 1e-4f, "đường mòn gần nhất ở " + p);
            }
        }

        [Test]
        public void Paths_AreDirt_AndOnlyNearTheLine()
        {
            var t = new GardenTerrain(GardenLayout.CreateDefault());
            int on = 0;
            foreach (Vector2 p in Points(4000, 10f))
            {
                float d = float.MaxValue;
                foreach (List<Vector2> line in t.Paths) d = Math.Min(d, TerrainMath.PolylineDistance(line, p, out _));
                float path = t.MixAt(p).Path;
                if (d > 1f && Vector2.Distance(p, t.Layout.PetSpawn) > GardenTerrain.PlazaRadius + 0.7f) Assert.AreEqual(0f, path, 1e-6f, "xa lối " + d + " m vẫn ra đất: " + p);
                if (path > 0.5f) on++;
            }
            Assert.Greater(on, 60, "vẫn còn lối mòn");
        }

        [Test]
        public void CoverMap_AnswersLikeCovered()
        {
            SceneryPlan plan = SceneryPlan.Build(new GardenTerrain(GardenLayout.CreateDefault()));
            Func<Vector2, bool> map = plan.CoverMap();
            int hidden = 0;
            foreach (Vector2 q in Points(5000, 14f))
            {
                bool want = plan.Covered(q);
                Assert.AreEqual(want, map(q), "có vật che ở " + q);
                if (want) hidden++;
            }
            Assert.Greater(hidden, 50);
        }

        [Test]
        public void Building_InParallel_GivesTheSameGardenEveryTime()
        {
            var a = Build();
            var b = Build();
            Assert.AreEqual(a.Count, b.Count);
            for (int i = 0; i < a.Count; i++) Assert.AreEqual(a[i], b[i], "phần thứ " + i + " khác nhau giữa 2 lần dựng");
        }

        private static List<string> Build()
        {
            var o = new List<string>();
            var t = new GardenTerrain(GardenLayout.CreateDefault());
            SceneryPlan plan = SceneryPlan.Build(t);
            GroundShade shade = GroundShade.From(plan);
            foreach (MeshData m in TerrainMesher.Build(t, shade.At).Chunks) o.Add(Print(m));
            foreach (GrassField.Chunk c in GrassField.Build(plan, shade)) o.Add(c.Min + "|" + Print(c.Near) + "|" + Print(c.Far));
            foreach (MeshData m in SceneryMeshes.Batch(plan.Items, 8f, it => it.Kind != PropKind.House, "Props"))
            {
                Assert.LessOrEqual(m.VertexCount, 60000, m.Name);
                o.Add(Print(m));
            }
            return o;
        }

        private static string Print(MeshData m)
        {
            double sum = 0;
            for (int i = 0; i < m.VertexCount; i++) sum += (m.Pos[i].X * 3.0 + m.Pos[i].Y * 7.0 + m.Pos[i].Z * 11.0 + m.Col[i].X + m.Extra[i].X) * (i % 97 + 1);
            return m.Name + ":" + m.VertexCount + ":" + m.TriangleCount + ":" + sum.ToString("R");
        }

        private static string Print(BladeMesh m)
        {
            double sum = 0;
            for (int i = 0; i < m.VertexCount; i++) sum += (m.Pos[i].X * 3.0 + m.Pos[i].Y * 7.0 + m.Pos[i].Z * 11.0 + m.Col[i]) * (i % 97 + 1);
            return m.Name + ":" + m.VertexCount + ":" + m.TriangleCount + ":" + sum.ToString("R");
        }
    }
}
