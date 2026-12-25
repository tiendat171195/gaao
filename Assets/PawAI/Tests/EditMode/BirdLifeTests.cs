using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using PawAI.Garden;
using PawAI.Garden.Scenery;

namespace PawAI.Tests
{
    /// <summary>
    /// Chim nhỏ trong vườn (23/12): đậu đúng chỗ, đứng trên cỏ trống (không trong nhà, bụi, nước), nhảy bước ngắn; bé tới gần thì bay ra xa;
    /// tối / mưa thì đi hết. Lưới chim nhẹ, mặt ngoài quay ra ngoài.
    /// </summary>
    public class BirdLifeTests
    {
        private static GardenTerrain _terrain;
        private static SceneryPlan _plan;

        private static BirdFlock Make(int count = 4, int seed = 31)
        {
            if (_terrain == null)
            {
                _terrain = new GardenTerrain(GardenLayout.CreateDefault());
                _plan = SceneryPlan.Build(_terrain);
            }
            return new BirdFlock(_terrain, _plan, count, seed);
        }

        private const float Dt = 1f / 30f;

        [Test]
        public void Birds_StandOnlyWhereTheyShould_AndMoveSmoothly()
        {
            foreach (int seed in new[] { 31, 4, 77 })
            {
                BirdFlock f = Make(4, seed);
                Assert.Greater(f.GroundSpots.Count, 60, "bãi cỏ còn nhiều chỗ trống");
                Assert.Greater(f.PerchSpots.Count, 20);
                var was = new Vector3[4];
                var mode = new GardenBird.Mode[4];
                int perched = 0, grounded = 0, flights = 0;
                for (int i = 0; i < 30 * 200; i++)
                {
                    f.Step(Dt, null, 4);
                    for (int k = 0; k < 4; k++)
                    {
                        GardenBird b = f.Birds[k];
                        if (b.State == GardenBird.Mode.Perch) perched++;
                        if (b.State == GardenBird.Mode.Ground)
                        {
                            grounded++;
                            Assert.IsTrue(f.Open(new Vector2(b.Pos.X, b.Pos.Z)), "đứng nhầm chỗ " + b.Pos);
                            float over = b.Pos.Y - _terrain.HeightAt(b.Pos.X, b.Pos.Z);
                            Assert.That(over, Is.InRange(-0.02f, 0.06f), "chân chạm cỏ (hoặc đang nhảy thấp)");
                        }
                        if (b.State == GardenBird.Mode.Fly)
                        {
                            if (mode[k] != GardenBird.Mode.Fly) flights++;
                            Assert.Greater(b.Pos.Y, _terrain.HeightAt(b.Pos.X, b.Pos.Z) + 0.05f, "bay chui xuống đất");
                        }
                        if (i > 0 && mode[k] != GardenBird.Mode.Gone && b.State != GardenBird.Mode.Gone)
                        {
                            float step = Vector3.Distance(b.Pos, was[k]) - (b.Standing != (mode[k] == GardenBird.Mode.Ground || mode[k] == GardenBird.Mode.Perch) ? BirdGen.BodyHeight : 0f);
                            Assert.Less(step, 8f * Dt, "nhảy cóc vị trí ở " + b.Pos + " " + mode[k] + "→" + b.State);
                        }
                        was[k] = b.Pos;
                        mode[k] = b.State;
                    }
                }
                Assert.Greater(perched, 600, "có lúc đậu cao");
                Assert.Greater(grounded, 600, "có lúc xuống cỏ");
                Assert.That(flights, Is.InRange(12, 140), "3 phút hơn: bay qua lại vừa phải, không nhốn nháo");
            }
        }

        [Test]
        public void Birds_DoNotFlyThroughTheHouse()
        {
            BirdFlock f = Make();
            int inside = 0, flying = 0;
            for (int i = 0; i < 30 * 600; i++)
            {
                f.Step(Dt, null, 4);
                foreach (GardenBird b in f.Birds)
                {
                    if (b.State != GardenBird.Mode.Fly) continue;
                    flying++;
                    Vector3 h = _plan.HousePos;
                    if (Math.Abs(b.Pos.X - h.X) < 1.3f && Math.Abs(b.Pos.Z - h.Z) < 1.2f && b.Pos.Y < h.Y + 2.4f) inside++;
                }
            }
            Assert.Greater(flying, 500);
            Assert.AreEqual(0, inside, "bay xuyên nhà gỗ");
        }

        [Test]
        public void Birds_FleeFromThePet_FarAway_AndNeverLandNextToIt()
        {
            BirdFlock f = Make();
            for (int i = 0; i < 60; i++) f.Step(Dt, null, 4);
            int scares = 0;
            for (int round = 0; round < 25; round++)
            {
                GardenBird target = null;
                for (int i = 0; i < 30 * 45 && target == null; i++)   // có lúc cả 4 con cùng đậu cành ~25 giây
                {
                    f.Step(Dt, null, 4);
                    foreach (GardenBird b in f.Birds) if (b.State == GardenBird.Mode.Ground) target = b;
                }
                Assert.IsNotNull(target);
                var pet = new Vector2(target.Pos.X + 1.2f, target.Pos.Z);
                f.Step(Dt, pet, 4);
                Assert.AreEqual(GardenBird.Mode.Fly, target.State, "bé sát bên thì phải bay");
                Assert.Greater(f.Startled.Count, 0, "có tiếng vỗ cánh");
                scares++;
                for (int i = 0; i < 30 * 5; i++)
                {
                    f.Step(Dt, pet, 4);
                    foreach (GardenBird b in f.Birds)
                        if (b.State == GardenBird.Mode.Ground) Assert.Greater(Vector2.Distance(new Vector2(b.Pos.X, b.Pos.Z), pet), BirdFlock.FleeNear - 0.25f, "không đứng cạnh bé");
                }
            }
            Assert.AreEqual(25, scares);
        }

        [Test]
        public void Birds_LeaveAtNightOrRain_AndComeBack_Deterministic()
        {
            BirdFlock a = Make(), b = Make();
            for (int i = 0; i < 30 * 30; i++) { a.Step(Dt, null, 4); b.Step(Dt, null, 4); }
            for (int k = 0; k < 4; k++) Assert.Less(Vector3.Distance(a.Birds[k].Pos, b.Birds[k].Pos), 1e-5f);
            for (int i = 0; i < 30 * 12; i++) a.Step(Dt, null, 0);
            foreach (GardenBird x in a.Birds) Assert.AreEqual(GardenBird.Mode.Gone, x.State, "tối: về tổ hết");
            for (int i = 0; i < 30 * 40; i++) a.Step(Dt, null, 4);
            int here = 0;
            foreach (GardenBird x in a.Birds) if (x.State != GardenBird.Mode.Gone) here++;
            Assert.AreEqual(4, here, "sáng: chim lại tới");
            var sunny = new WeatherNow { Day = WeatherKind.Sunny, Cloud01 = 0.2f };
            Assert.AreEqual(Atmosphere.MaxBirds, Atmosphere.Compute(sunny, 0f, 0f, 45f).Birds);
            Assert.AreEqual(0, Atmosphere.Compute(sunny, 0f, 1f, 45f).Birds);
            Assert.AreEqual(0, Atmosphere.Compute(new WeatherNow { Day = WeatherKind.Showers, Cloud01 = 1f, Raining = true, Rain01 = 1f }, 1f, 0f, 45f).Birds);
        }

        [Test]
        public void BirdMeshes_AreLight_ClosedOutward_AndDifferent()
        {
            var seen = new HashSet<string>();
            foreach (BirdKind k in new[] { BirdKind.Sparrow, BirdKind.Robin, BirdKind.Tit })
            {
                MeshData stand = BirdGen.Standing(k), fly = BirdGen.Flying(k), wing = BirdGen.Wing(k, 1);
                Assert.Less(stand.TriangleCount, 1100);
                Assert.Less(fly.TriangleCount + 2 * wing.TriangleCount, 900);
                float min = float.MaxValue, max = float.MinValue, z0 = float.MaxValue, z1 = float.MinValue;
                foreach (Vector3 p in stand.Pos)
                {
                    min = Math.Min(min, p.Y);
                    max = Math.Max(max, p.Y);
                    z0 = Math.Min(z0, p.Z);
                    z1 = Math.Max(z1, p.Z);
                }
                Assert.That(min, Is.InRange(-0.004f, 0.004f), "chân chạm đất");
                Assert.That(max, Is.InRange(0.15f, 0.24f), "cao chừng 1/3 bé mèo con");
                Assert.That(z1 - z0, Is.InRange(0.2f, 0.32f));
                foreach (MeshData m in new[] { stand, fly, wing, BirdGen.Wing(k, -1) })
                {
                    List<int> t = m.Tris[(int)SceneryMat.Solid];
                    int bad = 0;
                    for (int i = 0; i < t.Count; i += 3)
                    {
                        Vector3 n = Vector3.Cross(m.Pos[t[i + 1]] - m.Pos[t[i]], m.Pos[t[i + 2]] - m.Pos[t[i]]);
                        if (n.LengthSquared() < 1e-16f) continue;
                        if (Vector3.Dot(n, m.Nrm[t[i]] + m.Nrm[t[i + 1]] + m.Nrm[t[i + 2]]) < 0f) bad++;
                    }
                    Assert.AreEqual(0, bad, m.Name + ": tam giác lộn mặt");
                }
                Vector4 c = stand.Col[12 * 4 + 6];   // ngực
                seen.Add(c.X.ToString("0.00") + c.Y.ToString("0.00") + c.Z.ToString("0.00"));
            }
            Assert.AreEqual(3, seen.Count, "3 loài 3 màu ngực");
        }
    }
}
