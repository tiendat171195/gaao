using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using PawAI.Garden;
using PawAI.Garden.Scenery;

namespace PawAI.Tests
{
    /// <summary>Cỏ cảnh đi dạo dựng theo khúc (23/12): lúc dựng cảnh chỉ chọn chỗ, lá dựng khi bé tới gần, lần nào cũng ra y hệt; ảnh vòng bờ ao cho mặt nước soi.</summary>
    public class WalkGrassTests
    {
        private static WalkScene _scene;
        private static WalkScene Scene => _scene ??= WalkScenery.Build(WalkMap.For(WalkRoute.HillsAndStream));

        [Test]
        public void EveryPatchFitsAMeshAndGrowsTheSameEveryTime()
        {
            var mesh = new BladeMesh("a");
            var again = new BladeMesh("b");
            int most = 0, i = 0;
            foreach (WalkGrassPatch g in Scene.Grass)
            {
                Assert.That(g.Count, Is.GreaterThan(0));
                g.Grow(mesh, true);
                most = System.Math.Max(most, mesh.VertexCount);
                foreach (int t in mesh.Tris) Assert.That(t, Is.InRange(0, mesh.VertexCount - 1));
                if (i++ % 40 == 0)
                {
                    g.Grow(again, true);
                    Assert.That(again.Pos, Is.EqualTo(mesh.Pos), "cùng khúc phải ra cùng lưới");
                    Assert.That(again.Tris, Is.EqualTo(mesh.Tris));
                    again.Clear();
                }
                int near = mesh.VertexCount;
                mesh.Clear();
                Assert.That(mesh.IsEmpty);
                g.Grow(mesh, false);
                Assert.That(mesh.VertexCount, Is.LessThan(near + 1), "bản nhìn xa phải nhẹ hơn");
                mesh.Clear();
            }
            Assert.That(most, Is.LessThan(60000));
        }

        [Test]
        public void OnlyAFewPatchesAreNeededAtOnce()
        {
            // dọc cả tuyến: số đỉnh cỏ quanh bé (bản gần trong 29 m, bản xa trong 49 m) chỉ là một phần nhỏ của cả bản đồ
            WalkMap m = Scene.Map;
            var mesh = new BladeMesh("a");
            var near = new Dictionary<WalkGrassPatch, int>();
            var far = new Dictionary<WalkGrassPatch, int>();
            foreach (WalkGrassPatch g in Scene.Grass)
            {
                g.Grow(mesh, true);
                near[g] = mesh.VertexCount;
                mesh.Clear();
                g.Grow(mesh, false);
                far[g] = mesh.VertexCount;
                mesh.Clear();
            }
            int all = near.Values.Sum() + far.Values.Sum(), most = 0;
            foreach (WalkEdge e in m.Edges)
                for (float s = 0f; s < e.Length; s += 6f)
                {
                    Vector2 p = e.Point(s);
                    int n = Scene.Grass.Sum(g => (Vector2.Distance(g.Center, p) < 29f ? near[g] : 0) + (Vector2.Distance(g.Center, p) < 49f ? far[g] : 0));
                    most = System.Math.Max(most, n);
                }
            TestContext.Out.WriteLine("cỏ cả bản đồ " + all / 1000 + "k đỉnh, quanh bé nhiều nhất " + most / 1000 + "k");
            Assert.That(most, Is.LessThan(all / 3));
        }

        [Test]
        public void PondMirrorHoldsTheShoreButNeverTheSky()
        {
            WalkMap m = Scene.Map;
            var mirror = new WaterMirror(m.PondCenter, m.PondLevel, m.PondRadius * 0.97f, 90f);
            foreach (MeshData t in Scene.Ground) mirror.Add(t);
            mirror.Add(Scene.FarGround);
            foreach (MeshData t in SceneryMeshes.Batch(Scene.Items, 16f, it => it.Kind == PropKind.Tree, "T")) mirror.Add(t);
            TexData d = mirror.Bake("ring");
            Assert.That(d.Width, Is.EqualTo(WaterMirror.Wide));
            Assert.That(d.Height, Is.EqualTo(WaterMirror.High * 2), "nửa dưới màu, nửa trên khoảng cách");
            float low = 0f, high = 0f, trees = 0f;
            for (int x = 0; x < d.Width; x++)
            {
                low += d.Rgba[(1 * d.Width + x) * 4 + 3] / 255f;
                high += d.Rgba[((WaterMirror.High - 1) * d.Width + x) * 4 + 3] / 255f;
                byte shore = d.Rgba[((WaterMirror.High + 1) * d.Width + x) * 4], crown = d.Rgba[((WaterMirror.High + 12) * d.Width + x) * 4];
                Assert.That(shore, Is.InRange(60, 160), "sát mặt nước là bờ ao, cách tâm 6 - 20 m");
                Assert.That(crown, Is.GreaterThan(60), "khoảng cách nào cũng phải đọc được");
                trees += d.Rgba[(12 * d.Width + x) * 4 + 3] / 255f;
            }
            Assert.That(low / d.Width, Is.GreaterThan(0.5f), "sát mặt nước phải là bờ cỏ");
            Assert.That(high, Is.EqualTo(0f), "mép trên phải trống để soi trời");
            Assert.That(trees / d.Width, Is.InRange(0.08f, 0.9f), "có chỗ là tán cây, có chỗ hở trời");
        }

        [Test]
        public void LeafTintsKnowGreenLeavesFromEmptyCells()
        {
            float cover = 0f;
            for (int y = 0; y < LeafTints.Grid; y++)
                for (int x = 0; x < LeafTints.Grid; x++)
                {
                    Vector4 c = LeafTints.At(SceneryMat.Foliage, new Vector2((x + 0.5f) / LeafTints.Grid, (y + 0.5f) / LeafTints.Grid));
                    Assert.That(c.W, Is.InRange(0f, 1f));
                    cover += c.W;
                }
            Assert.That(cover / (LeafTints.Grid * LeafTints.Grid), Is.InRange(0.15f, 0.95f));
        }
    }
}
