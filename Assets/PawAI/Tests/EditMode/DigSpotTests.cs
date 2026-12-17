using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using PawAI.Garden.Scenery;

namespace PawAI.Tests
{
    /// <summary>
    /// 17/12 (Dat: "làm đẹp hơn chỗ đào kho báu mỗi ngày, hiện hơi xấu và không thật"): điểm đào = đất xới thật bám theo dốc vườn,
    /// rương vùi, hố sau khi đào, vàng trong rương — lưới sạch (không NaN, màu trong 0..1), đúng cỡ, theo hạt giống.
    /// </summary>
    public class DigSpotTests
    {
        private static readonly Func<float, float, float> Slope = (x, z) => 0.08f * x - 0.05f * z;

        private static void AssertClean(MeshData m, string name)
        {
            Assert.IsFalse(m.IsEmpty, name + " rỗng");
            Assert.Greater(m.TriangleCount, 0, name);
            for (int i = 0; i < m.VertexCount; i++)
            {
                Vector3 p = m.Pos[i], n = m.Nrm[i];
                Vector4 c = m.Col[i];
                Assert.IsTrue(float.IsFinite(p.X) && float.IsFinite(p.Y) && float.IsFinite(p.Z), name + ": đỉnh NaN");
                Assert.IsTrue(float.IsFinite(n.X) && float.IsFinite(n.Y) && float.IsFinite(n.Z), name + ": pháp tuyến NaN");
                Assert.IsTrue(c.X >= 0f && c.X <= 1f && c.Y >= 0f && c.Y <= 1f && c.Z >= 0f && c.Z <= 1f, name + ": màu ngoài 0..1");
            }
        }

        [Test]
        public void EveryPiece_IsCleanMesh()
        {
            foreach (int seed in new[] { 1, 7, 42, 9973 })
            {
                AssertClean(DigSpotGen.Mound(seed, Slope), "ụ đất " + seed);
                AssertClean(DigSpotGen.Hole(seed, Slope), "hố " + seed);
                AssertClean(DigSpotGen.Chest(seed), "rương " + seed);
                AssertClean(DigSpotGen.ChestLid(seed), "nắp " + seed);
                AssertClean(DigSpotGen.Loot(seed), "vàng " + seed);
                AssertClean(DigSpotGen.Clod(seed), "cục đất " + seed);
            }
            AssertClean(DigSpotGen.Coin(), "xu");
        }

        [Test]
        public void Mound_HugsTheSlope_IsLow_AndLooksDifferentPerSpot()
        {
            MeshData m = DigSpotGen.Mound(5, Slope);
            float maxR = 0f, maxUp = 0f;
            for (int i = 0; i < m.VertexCount; i++)
            {
                Vector3 p = m.Pos[i];
                float up = p.Y - Slope(p.X, p.Z);
                Assert.GreaterOrEqual(up, -0.03f, "không chìm vào dốc");
                maxUp = Math.Max(maxUp, up);
                maxR = Math.Max(maxR, new Vector2(p.X, p.Z).Length());
            }
            Assert.That(maxUp, Is.InRange(0.06f, 0.25f), "ụ thấp như đất xới, không phải quả cầu");
            Assert.That(maxR, Is.InRange(DigSpotGen.Radius * 0.8f, DigSpotGen.Radius * 1.6f), "rộng cỡ 1 vòng bới + đất văng");
            MeshData other = DigSpotGen.Mound(6, Slope);
            Assert.AreNotEqual(m.Pos[m.VertexCount / 2], other.Pos[Math.Min(other.VertexCount - 1, m.VertexCount / 2)], "mỗi chỗ đào 1 dáng");
            Assert.AreEqual(m.VertexCount, DigSpotGen.Mound(5, Slope).VertexCount, "cùng hạt giống ra cùng lưới");
        }

        [Test]
        public void MoundTop_MatchesMesh_AndIsZeroOutside()
        {
            Func<float, float, float> flat = (x, z) => 0f;
            MeshData m = DigSpotGen.Mound(9, flat);
            Assert.AreEqual(0f, DigSpotGen.MoundTop(9, DigSpotGen.Radius * 1.2f, 0f), "ngoài mảng đất: 0");
            float peak = 0f;
            for (float x = -0.3f; x <= 0.3f; x += 0.05f)
                for (float z = -0.3f; z <= 0.3f; z += 0.05f)
                {
                    float h = DigSpotGen.MoundTop(9, x, z);
                    Assert.GreaterOrEqual(h, 0f);
                    peak = Math.Max(peak, h);
                }
            float meshPeak = 0f;
            for (int i = 0; i < m.VertexCount; i++)
                if (new Vector2(m.Pos[i].X, m.Pos[i].Z).Length() < 0.3f) meshPeak = Math.Max(meshPeak, m.Pos[i].Y);
            Assert.AreEqual(meshPeak, peak, 0.07f, "độ cao ụ để đặt rương khớp với lưới (± cục đất nằm trên)");
        }

        [Test]
        public void Hole_HasRaisedRim_AndDarkPit()
        {
            Func<float, float, float> flat = (x, z) => 0f;
            MeshData h = DigSpotGen.Hole(3, flat);
            float centerY = float.MaxValue, rimY = 0f, centerDark = 1f, rimLight = 0f;
            for (int i = 0; i < h.VertexCount; i++)
            {
                float r = new Vector2(h.Pos[i].X, h.Pos[i].Z).Length() / DigSpotGen.Radius;
                float lum = (h.Col[i].X + h.Col[i].Y + h.Col[i].Z) / 3f;
                if (r < 0.12f)
                {
                    centerY = Math.Min(centerY, h.Pos[i].Y);
                    centerDark = Math.Min(centerDark, lum);
                }
                if (r > 0.5f && r < 0.65f)
                {
                    rimY = Math.Max(rimY, h.Pos[i].Y);
                    rimLight = Math.Max(rimLight, lum);
                }
            }
            Assert.Greater(rimY, centerY + 0.03f, "viền đất tơi gồ lên quanh miệng hố");
            Assert.Less(centerDark, rimLight * 0.75f, "lòng hố tối hơn viền");
        }

        [Test]
        public void Chest_Lid_Loot_FitTogether()
        {
            MeshData body = DigSpotGen.Chest(4), lid = DigSpotGen.ChestLid(4), loot = DigSpotGen.Loot(4);
            Bounds(body, out Vector3 bMin, out Vector3 bMax);
            Assert.AreEqual(0f, bMin.Y, 0.01f, "gốc thân rương ở đáy");
            Assert.AreEqual(DigSpotGen.ChestH, bMax.Y, 0.02f);
            Bounds(lid, out Vector3 lMin, out Vector3 lMax);
            Assert.AreEqual(0f, lMin.Z, 0.015f, "gốc nắp ở bản lề (mép sau)");
            Assert.AreEqual(DigSpotGen.ChestD, lMax.Z, 0.04f, "nắp phủ hết chiều sâu rương");
            Bounds(loot, out Vector3 vMin, out Vector3 vMax);
            Assert.GreaterOrEqual(vMin.Y, DigSpotGen.ChestH - 0.03f, "vàng nằm trên miệng rương");
            Assert.LessOrEqual(Math.Abs(vMax.X), DigSpotGen.ChestW * 0.5f + 0.01f, "vàng không tràn ra ngoài rương");
            Assert.AreEqual(DigSpotGen.ChestH + DigSpotGen.LidH * 0.7f, DigSpotGen.PeekCorner.Y, 1e-4f, "chỗ lóe sáng là góc nắp");
        }

        private static void Bounds(MeshData m, out Vector3 min, out Vector3 max)
        {
            min = new Vector3(float.MaxValue);
            max = new Vector3(float.MinValue);
            for (int i = 0; i < m.VertexCount; i++)
            {
                min = Vector3.Min(min, m.Pos[i]);
                max = Vector3.Max(max, m.Pos[i]);
            }
        }
    }
}
