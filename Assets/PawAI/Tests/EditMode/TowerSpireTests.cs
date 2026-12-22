using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using PawAI.Garden;
using PawAI.Garden.Scenery;

namespace PawAI.Tests
{
    /// <summary>Tháp 3D của bản đồ Leo tháp (G63): độ cao, máy quay, đường nhảy, lưới hợp lệ + ngân sách đỉnh, cắt lát, ánh sáng chuyển khối.</summary>
    public class TowerSpireTests
    {
        private static SpireFloor Floor(int f, int next) => new SpireFloor
        {
            State = f < next ? SpireState.Cleared : f == next ? SpireState.Current : SpireState.Locked,
            Kind = f % 10 == 0 ? SpireKind.Boss : f % 10 == 5 ? SpireKind.Elite : f % 10 == 7 ? SpireKind.Trial : SpireKind.Normal,
            Tint = f % 3 == 0 ? "#4FA8FF" : null,
        };

        [Test]
        public void Floors_RiseAndBossesLineUp()
        {
            for (int f = 1; f <= TowerSpireMath.Floors; f++)
                Assert.GreaterOrEqual(TowerSpireMath.HeightOf(f) - TowerSpireMath.HeightOf(f - 1), TowerSpireMath.Rise - 1e-3f, "tầng " + f);
            Vector3 first = TowerSpireMath.Dir(TowerSpireMath.Angle(10));
            for (int f = 20; f <= 100; f += 10) Assert.Less(Vector3.Distance(first, TowerSpireMath.Dir(TowerSpireMath.Angle(f))), 1e-3f, "trùm tầng " + f + " phải thẳng hàng");
            Assert.AreEqual(TowerSpireMath.HeightOf(7), TowerSpireMath.Height(7f), 1e-3f);
            Assert.AreEqual((TowerSpireMath.HeightOf(7) + TowerSpireMath.HeightOf(8)) / 2f, TowerSpireMath.Height(7.5f), 1e-3f);
        }

        [Test]
        public void Camera_PutsTheFloorWhereAsked([Values(0.42f, 0.5625f, 0.75f)] float aspect)
        {
            foreach (int f in new[] { 1, 9, 10, 11, 57, 100 })
            {
                TowerCam cam = TowerSpireMath.Camera(f, aspect, 0.46f, 0.5f);
                Assert.IsTrue(cam.Project(TowerSpireMath.Spot(f), out Vector2 uv, out float depth));
                Assert.AreEqual(0.46f, uv.X, 0.01f, "tầng " + f);
                Assert.AreEqual(0.5f, uv.Y, 0.01f, "tầng " + f);
                Assert.Greater(depth, 10f);
                foreach (int side in new[] { f - 1, f + 1 })   // 2 bệ kề bên phải nằm trong màn
                    if (side >= 1 && side <= TowerSpireMath.Floors)
                    {
                        Assert.IsTrue(cam.Project(TowerSpireMath.Spot(side), out Vector2 q, out _));
                        Assert.That(q.X, Is.InRange(0.03f, 0.97f), "tầng " + side + " khi xem tầng " + f);
                    }
            }
        }

        [Test]
        public void Climb_GoesUpInSmallHops_AndNeverHidesThePet()
        {
            for (int f = 1; f <= TowerSpireMath.Floors; f++)
            {
                Vector3[] p = TowerSpire.Climb(f);
                Assert.Less(Vector3.Distance(p[0], TowerSpireMath.Spot(f - 1)), 1e-3f);
                Assert.Less(Vector3.Distance(p[p.Length - 1], TowerSpireMath.Spot(f)), 1e-3f);
                for (int i = 1; i < p.Length; i++)
                {
                    Assert.Less(Vector3.Distance(p[i], p[i - 1]), 2.3f, "bước nhảy " + i + " lên tầng " + f);
                    Assert.GreaterOrEqual(p[i].Y, p[i - 1].Y - 1e-3f, "không nhảy xuống");
                    float r = new Vector2(p[i].X, p[i].Z).Length();
                    Assert.Greater(r, TowerSpireMath.WallR + 0.3f, "không chui vào tường");
                }
                if (!TowerSpireMath.IsBoss(f)) continue;
                // xem tầng trùm: các hòn đá không che bé đang đứng ở tầng dưới
                TowerCam cam = TowerSpireMath.Camera(f, 0.5625f, 0.46f, 0.49f);
                Assert.IsTrue(cam.Project(TowerSpireMath.Spot(f - 1) + new Vector3(0f, 0.6f, 0f), out Vector2 pet, out _));
                foreach (Vector3 s in TowerSpire.Path(f))
                    if (cam.Project(s, out Vector2 uv, out _)) Assert.Greater(Math.Abs(uv.X - pet.X), 0.05f, "đá che bé dưới chân trùm tầng " + f);
            }
        }

        [Test]
        public void EveryPart_IsValidAndWithinBudget([Values(-1, 0, 1, 2, 3, 4, 5, 6, 7, 8, 9, 10)] int id)
        {
            foreach (int next in new[] { 1, Math.Max(1, id * 10 + 6), 101 })   // chưa mở, đang leo dở, đã qua hết
            {
                SpireFloor Of(int f) => Floor(f, next);
                TowerSpirePart p = id < 0 ? TowerSpire.Base(Of) : id > 9 ? TowerSpire.Roof(Of) : TowerSpire.Block(id, Of);
                foreach (MeshData m in p.All())
                    if (!m.IsEmpty) Assert.IsTrue(m.IsValid(out string why), m.Name + ": " + why);
                Assert.IsFalse(p.Stone.IsEmpty);
                Assert.LessOrEqual(p.Stone.VertexCount, 46000, "đá của đoạn " + id);   // chặn phình to; số đỉnh thật sự phải vẽ xem test dưới
                Assert.LessOrEqual(p.VertexCount, 57000, "cả đoạn " + id);
                if (id < 0 || id > 9) continue;
                float lo = TowerSpireMath.BlockLow(id), hi = TowerSpireMath.BlockHigh(id);
                Assert.IsTrue(p.Stone.Pos.All(v => v.Y > lo - 3f && v.Y < hi + 5f), "đá phải nằm trong khoảng cao của khối");
                Assert.IsTrue(p.Stone.Extra.All(e => e.W >= -0.01f && e.W < 11f), "số thứ tự tầng 0..10");
            }
        }

        /// <summary>Điều máy phải vẽ: các lát tháp + đồ xa lọt vào khung hình ở mọi chỗ cuộn, màn dài lẫn màn thường.</summary>
        [Test]
        public void VisibleVertices_StayUnderBudget()
        {
            const int budget = 100000;   // đo 22/12 trên màn 20:9: nhiều nhất 98.466 (tầng 18, đã qua hết)
            var parts = new List<(int id, List<(Vector3 lo, Vector3 hi, int n)> cut)>();
            for (int id = -1; id <= 10; id++)
            {
                TowerSpirePart p = id < 0 ? TowerSpire.Base(f => Floor(f, 101)) : id > 9 ? TowerSpire.Roof(f => Floor(f, 101)) : TowerSpire.Block(id, f => Floor(f, 101));
                var cut = new List<(Vector3, Vector3, int)>();
                foreach (MeshData m in TowerSpire.Slice(p.Stone, id < 0 || id > 9 ? 1 : TowerSpire.Slices).Concat(new[] { p.Halo, p.Gate, p.Falls, p.Far, p.Cloud }))
                {
                    if (m.IsEmpty) continue;
                    Vector3 lo = m.Pos[0], hi = m.Pos[0];
                    foreach (Vector3 v in m.Pos) { lo = Vector3.Min(lo, v); hi = Vector3.Max(hi, v); }
                    cut.Add((lo, hi, m.VertexCount));
                }
                parts.Add((id, cut));
            }
            int worst = 0, at = 0;
            for (int f = 1; f <= 100; f++)
            {
                TowerCam cam = TowerSpireMath.Camera(f, 0.45f, 0.46f, 0.5f);
                int home = TowerSpireMath.BlockOf(f), sum = 0;
                foreach (var p in parts.Where(q => Math.Abs(q.id - home) <= 1))
                foreach (var c in p.cut)   // máy bỏ lưới có khung bao nằm hẳn trên / dưới khung hình
                {
                    float lo = 9f, hi = -9f;
                    for (int k = 0; k < 8; k++)
                        if (cam.Project(new Vector3((k & 1) == 0 ? c.lo.X : c.hi.X, (k & 2) == 0 ? c.lo.Y : c.hi.Y, (k & 4) == 0 ? c.lo.Z : c.hi.Z), out Vector2 uv, out _)) { lo = Math.Min(lo, uv.Y); hi = Math.Max(hi, uv.Y); }
                    if (hi > 0f && lo < 1f) sum += c.n;
                }
                if (sum > worst) { worst = sum; at = f; }
            }
            TestContext.WriteLine("Nhiều nhất " + worst + " đỉnh, ở tầng " + at);
            Assert.LessOrEqual(worst, budget, "tầng " + at);
        }

        [Test]
        public void SameInput_SameTower()
        {
            TowerSpirePart a = TowerSpire.Block(3, f => Floor(f, 34)), b = TowerSpire.Block(3, f => Floor(f, 34));
            CollectionAssert.AreEqual(a.Stone.Pos, b.Stone.Pos);
            CollectionAssert.AreEqual(a.Far.Pos, b.Far.Pos);
        }

        [Test]
        public void Slice_KeepsEveryTriangle()
        {
            MeshData m = TowerSpire.Block(0, f => Floor(f, 4)).Stone;
            List<MeshData> cut = TowerSpire.Slice(m, TowerSpire.Slices);
            Assert.AreEqual(TowerSpire.Slices, cut.Count);
            for (int k = 0; k < m.Tris.Length; k++) Assert.AreEqual(m.Tris[k].Count, cut.Sum(c => c.Tris[k].Count), "vật liệu " + k);
            foreach (MeshData c in cut) Assert.IsTrue(c.IsValid(out string why), why);
            Assert.LessOrEqual(cut.Max(c => c.VertexCount), 20000, "mỗi lát đủ nhỏ cho chỉ số 16 bit");
            Assert.AreSame(m, TowerSpire.Slice(m, 1).Single());
        }

        [Test]
        public void Light_FadesAcrossBlocks()
        {
            for (float f = 1f; f < 100f; f += 0.05f)
            {
                SpireLook a = SpireLook.At(f, 18f), b = SpireLook.At(f + 0.05f, 18f);
                Assert.Less((a.Fog - b.Fog).Length(), 0.09f, "sương giật ở " + f);
                Assert.Less((a.SkyTop - b.SkyTop).Length(), 0.09f, "trời giật ở " + f);
                Assert.Greater(a.FogStart, 18f, "sương bắt đầu sau lưng tháp");
            }
        }

        [Test]
        public void Motes_AreSane()
        {
            for (int t = 0; t < TowerMotes.Count; t++)
            {
                MoteLayer[] l = TowerMotes.Of(t);
                Assert.AreEqual(2, l.Length);
                foreach (MoteLayer m in l)
                {
                    Assert.That(m.Amount, Is.InRange(0.05f, 1f));
                    Assert.LessOrEqual(m.SizeMin, m.SizeMax);
                    Assert.Less(m.SizeMax, 3f);
                }
            }
            MeshData mesh = TowerMotes.Mesh(120, 4);
            Assert.AreEqual(480, mesh.VertexCount);
            Assert.IsTrue(mesh.IsValid(out string why), why);
        }
    }
}
