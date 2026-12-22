using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using PawAI.Battle;

namespace PawAI.Tests
{
    /// <summary>
    /// Gai bóng trên lưng bé nhiễm bóng (Dat 22/12: "mèo boss có 4 cục gì trên lưng nhìn như lỗi"): gai phải mọc đúng mặt da, chạy suốt sống lưng,
    /// không chọc vào đầu / đuôi, và không đo được thì không có chiếc nào. Con thú ở đây ghép từ vài ống tròn, cao đúng 1 (chân ở y = 0, mặt về +Z).
    /// </summary>
    public class SpineThornsTests
    {
        private const float Top = 0.6f, TorsoY = 0.45f, TorsoR = 0.15f;

        private sealed class Beast
        {
            public readonly List<Vector3> Points = new List<Vector3>();
            public readonly List<int> Tris = new List<int>();
            public readonly List<bool> Torso = new List<bool>();

            /// <summary>Ống tròn từ a tới b; `rings` = số vòng đỉnh dọc ống (2 = cả ống chỉ có đỉnh ở 2 đầu, mặt giữa trơn không đỉnh nào).</summary>
            public Beast Tube(Vector3 a, Vector3 b, float r, int rings, bool torso)
            {
                const int sides = 16;
                Vector3 axis = Vector3.Normalize(b - a), u = Vector3.Normalize(Vector3.Cross(axis, Math.Abs(axis.Y) > 0.9f ? Vector3.UnitX : Vector3.UnitY)), v = Vector3.Cross(u, axis);
                int at = Points.Count;
                for (int k = 0; k < rings; k++)
                    for (int s = 0; s < sides; s++)
                    {
                        double w = s * 2.0 * Math.PI / sides;
                        Points.Add(Vector3.Lerp(a, b, k / (float)(rings - 1)) + (u * (float)Math.Sin(w) + v * (float)Math.Cos(w)) * r);
                        Torso.Add(torso);
                    }
                for (int k = 0; k + 1 < rings; k++)
                    for (int s = 0; s < sides; s++)
                    {
                        int p = at + k * sides + s, q = at + k * sides + (s + 1) % sides;
                        Tris.AddRange(new[] { p, q, q + sides, p, q + sides, p + sides });
                    }
                return this;
            }

            public List<SpineThorn> Find(int ridge = 7, int sides = 6) => SpineThorns.Find(Points, Tris, i => Torso[i], ridge, sides);
        }

        private static Beast Cat(int torsoRings = 2)
        {
            var c = new Beast();
            c.Tube(new Vector3(0f, TorsoY, -0.36f), new Vector3(0f, TorsoY, 0.34f), TorsoR, torsoRings, true);   // thân: lưng ở y = 0,6
            c.Tube(new Vector3(0f, 0.8f, 0.2f), new Vector3(0f, 0.8f, 0.55f), 0.2f, 3, false);                    // đầu: che lưng từ z = 0,2
            c.Tube(new Vector3(0f, 0.55f, -0.33f), new Vector3(0f, 0.9f, -0.4f), 0.03f, 3, false);               // đuôi: che lưng tới z ≈ −0,3
            foreach (float x in new[] { -0.08f, 0.08f })
                foreach (float z in new[] { -0.28f, 0.26f }) c.Tube(new Vector3(x, 0f, z), new Vector3(x, 0.4f, z), 0.04f, 2, false);
            return c;
        }

        [Test]
        public void RunsAlongTheWholeOpenBack_EvenWhenTheSmoothBackHasNoVertices()
        {
            // lưng mèo trơn có rất ít đỉnh: bản dò theo đỉnh bị dồn hết gai vào mông. Thưa hay dày đỉnh thì gai vẫn phải đứng y chỗ cũ.
            foreach (int rings in new[] { 2, 3, 30 })
            {
                List<SpineThorn> all = Cat(rings).Find(), ridge = all.FindAll(t => t.Ridge);
                Assert.AreEqual(7, ridge.Count, rings + " vòng đỉnh");
                Assert.AreEqual(12, all.Count - ridge.Count, "2 hàng bên, mỗi hàng 6");
                Assert.Greater(ridge[0].Root.Z, 0.08f, "bắt đầu từ sát gáy");
                Assert.Less(ridge[6].Root.Z, -0.2f, "chạy tới sát đuôi");
                float even = (ridge[0].Root.Z - ridge[6].Root.Z) / 6f;
                for (int i = 1; i < 7; i++) Assert.AreEqual(even, ridge[i - 1].Root.Z - ridge[i].Root.Z, 1e-3f, "cách đều, không dồn cục");
            }
        }

        [Test]
        public void EveryThorn_GrowsOutOfTheSkin_LeaningBackward()
        {
            foreach (SpineThorn t in Cat().Find())
            {
                Vector3 p = t.Root;
                float skin = t.Ridge ? Top : TorsoY + (float)Math.Sqrt(TorsoR * TorsoR - p.X * p.X);
                Assert.AreEqual(skin, p.Y, 0.006f, "chân gai nằm đúng mặt da, không lơ lửng");
                Assert.AreEqual(1f, t.Dir.Length(), 1e-3f);
                Assert.Greater(t.Dir.Y, 0.5f, "chĩa lên");
                Assert.Less(t.Dir.Z, -0.2f, "ngả về đuôi");
                if (t.Ridge) Assert.AreEqual(0f, t.Dir.X, 1e-3f);
                else Assert.Greater(t.Dir.X * p.X, 0f, "hàng bên xoè ra ngoài");
                Assert.That(t.Length, Is.InRange(0.05f, 0.26f));
                Assert.That(t.Along, Is.InRange(0f, 1f));
                Assert.That(t.Vertex, Is.InRange(0, 31), "bám đúng xương của thân");
            }
        }

        [Test]
        public void KeepsClearOfHeadAndTail()
        {
            foreach (SpineThorn t in Cat(12).Find()) Assert.That(t.Root.Z, Is.InRange(-0.3f, 0.2f));
        }

        [Test]
        public void NothingToMeasure_MeansNoThorns()
        {
            Beast c = Cat();
            Assert.IsEmpty(SpineThorns.Find(null, c.Tris, i => true, 7, 6));
            Assert.IsEmpty(SpineThorns.Find(c.Points, null, i => true, 7, 6));
            Assert.IsEmpty(SpineThorns.Find(c.Points, c.Tris, i => false, 7, 6), "không biết đâu là thân");
            Assert.IsEmpty(SpineThorns.Find(new List<Vector3>(), new List<int>(), i => true, 7, 6));
            Assert.IsEmpty(SpineThorns.Find(c.Points, new List<int>(), i => c.Torso[i], 7, 6), "không có mặt nào để cắt");
            Assert.IsEmpty(c.Find(0, 0));

            var hood = new Beast();   // cả sống lưng bị thứ khác trùm kín (mai, áo choàng không bám xương thân)
            hood.Tube(new Vector3(0f, TorsoY, -0.36f), new Vector3(0f, TorsoY, 0.34f), TorsoR, 4, true);
            hood.Tube(new Vector3(0f, TorsoY, -0.5f), new Vector3(0f, TorsoY, 0.5f), 0.3f, 4, false);
            Assert.IsEmpty(hood.Find());
        }

        [Test]
        public void Blade_IsASharpClosedSpike_BrightOnlyAtTheTip()
        {
            var pos = new List<Vector3>();
            var nrm = new List<Vector3>();
            var col = new List<Vector4>();
            var surf = new List<Vector4>();
            var tris = new List<int>();
            SpineThorns.Blade(new Vector3(1f, 0.05f, 0.09f), pos, nrm, col, surf, tris);
            Assert.AreEqual(pos.Count, nrm.Count);
            Assert.AreEqual(pos.Count, col.Count);
            Assert.AreEqual(pos.Count, surf.Count);
            Assert.AreEqual(0, tris.Count % 3);
            Assert.That(tris.Count / 3, Is.InRange(16, 40), "gai rẻ: vài chục mặt");
            foreach (int t in tris) Assert.That(t, Is.InRange(0, pos.Count - 1));
            foreach (Vector3 n in nrm) Assert.AreEqual(1f, n.Length(), 1e-3f);
            for (int i = 0; i < tris.Count; i += 3)
            {
                Vector3 a = pos[tris[i]], f = Vector3.Cross(pos[tris[i + 1]] - a, pos[tris[i + 2]] - a);
                Assert.Greater(Vector3.Dot(f, nrm[tris[i]]), 0f, "mặt quay ra ngoài cùng chiều pháp tuyến");
            }
            for (int i = 0; i < pos.Count; i++)
                if (pos[i].Y < 0.5f) Assert.Less(col[i].W, 0.05f, "gốc gai không phát sáng");
                else if (pos[i].Y > 0.99f) Assert.Greater(col[i].W, 0.9f, "ngọn sáng rực");
        }
    }
}
