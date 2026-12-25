using System;
using System.Numerics;
using NUnit.Framework;
using PawAI.Garden;

namespace PawAI.Tests
{
    /// <summary>Hình lễ tiến hóa (26/12): lụa bay liền mạch, đóa sen không bao giờ khép thành quả bóng trùm bé, hết lễ thì tắt sạch.</summary>
    public class EvolutionBloomTests
    {
        private const float Dt = 1f / 60f;

        /// <summary>Mọi điểm cánh hoa ở giây `t`.</summary>
        private static void EachPetal(float t, Action<int, float, Vector3> see)
        {
            BloomPose p = EvolutionBloom.At(t);
            for (int ring = 0; ring < 2; ring++)
                for (int i = 0; i < (ring == 0 ? EvolutionBloom.OuterPetals : EvolutionBloom.InnerPetals); i++)
                    for (int a = 0; a <= 8; a++)
                        for (int c = -2; c <= 2; c++)
                            see(ring, a / 8f, EvolutionBloom.Petal(p, ring, i, c / 2f, a / 8f));
        }

        [Test]
        public void Ribbons_FlyWithoutJumps()   // bay nhanh cũng được, miễn không đổi hướng đột ngột
        {
            for (int i = 0; i < EvolutionBloom.Ribbons; i++)
            {
                Vector3 last = EvolutionBloom.Ribbon(i, 0f), step = EvolutionBloom.Ribbon(i, Dt) - last;
                for (float t = Dt; t < 10f; t += Dt)
                {
                    Vector3 now = EvolutionBloom.Ribbon(i, t), move = now - last;
                    Assert.IsTrue(float.IsFinite(now.X + now.Y + now.Z));
                    bool burst = MathF.Abs(t - EvolutionCeremony.EvolveAt) < 2f * Dt;   // đúng lúc sáng lóa thì cố ý bung vụt ra
                    if (!burst) Assert.Less(Vector3.Distance(move, step), 0.06f, "dải " + i + " gãy đường bay ở giây " + t);
                    step = move;
                    Assert.Greater(now.Y, 0f, "dải " + i + " chui xuống đất ở giây " + t);
                    last = now;
                }
            }
        }

        [Test]
        public void Petals_StayAboveGround_AndMoveSmoothly()
        {
            var last = new Vector3[(EvolutionBloom.OuterPetals + EvolutionBloom.InnerPetals) * 45];
            for (float t = 0f; t < 10f; t += Dt)
            {
                int k = 0;
                bool first = t == 0f;
                float at = t;
                EachPetal(t, (ring, along, v) =>
                {
                    Assert.IsTrue(float.IsFinite(v.X + v.Y + v.Z));
                    Assert.GreaterOrEqual(v.Y, 0f);
                    if (!first) Assert.Less(Vector3.Distance(v, last[k]), 0.35f, "cánh hoa giật ở giây " + at);
                    last[k++] = v;
                });
            }
        }

        /// <summary>"K hiện 1 cục bong bóng nữa": cánh hoa luôn hở phía trên đầu bé và không cao quá ngực.</summary>
        [Test]
        public void Flower_NeverClosesIntoABall()
        {
            for (float t = 0f; t < 10f; t += 0.1f)
            {
                if (EvolutionBloom.At(t).Glow < 0.02f) continue;
                float at = t;
                EachPetal(t, (ring, along, v) =>
                {
                    float r = MathF.Sqrt(v.X * v.X + v.Z * v.Z);
                    Assert.Less(v.Y, 1.75f, "cánh cao trùm bé ở giây " + at);
                    if (v.Y > 0.8f) Assert.Greater(r, 0.75f, "cánh chụm vào trên người bé ở giây " + at);
                });
            }
        }

        [Test]
        public void Flower_StandsAroundPet_WhenItGrows_ThenOpensAndFades()
        {
            BloomPose grow = EvolutionBloom.At(EvolutionCeremony.EvolveAt), after = EvolutionBloom.At(9.2f);
            Assert.Greater(grow.Glow, 0.95f);
            Assert.Greater(grow.Grow, 0.99f);
            Assert.Less(grow.Open, 0.05f);
            Assert.Greater(after.Open, 0.9f);
            Assert.AreEqual(0f, EvolutionBloom.At(EvolutionCeremony.Duration).Glow, 0.01f);
        }

        [Test]
        public void Everything_StartsDark_AndEndsDark()
        {
            foreach (float t in new[] { 0f, EvolutionCeremony.Duration })
            {
                Assert.AreEqual(0f, EvolutionBloom.CircleGlow(t), 0.01f);
                Assert.AreEqual(0f, EvolutionBloom.RibbonGlow(t), 0.01f);
                Assert.AreEqual(0f, EvolutionBloom.Dusk(t), 0.01f);
                Assert.AreEqual(0f, EvolutionBloom.At(t).Glow, 0.01f);
            }
            Assert.AreEqual(1f, EvolutionBloom.CircleSweep(2f), 0.001f);
        }

        /// <summary>Bé thở sáng êm, không nhấp nháy: mỗi giây sáng tối nhiều nhất 3 lần (an toàn cho người nhạy với ánh chớp).</summary>
        [Test]
        public void PetGlow_NeverStrobes()
        {
            var c = new EvolutionCeremony();
            c.Start();
            var turns = new System.Collections.Generic.List<float>();
            float last = 0f, dir = 0f;
            for (float t = 0f; t < EvolutionCeremony.Duration; t += Dt)
            {
                c.Tick(Dt);
                float w = c.WhiteAmount, d = w - last;
                if (MathF.Abs(d) > 1e-4f)
                {
                    if (dir != 0f && MathF.Sign(d) != MathF.Sign(dir)) turns.Add(t);
                    dir = d;
                }
                last = w;
            }
            for (int i = 0; i + 6 < turns.Count; i++) Assert.Greater(turns[i + 6] - turns[i], 1f, "nhấp nháy quá nhanh quanh giây " + turns[i]);
        }
    }
}
