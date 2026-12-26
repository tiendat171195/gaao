using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using PawAI.Garden;
using PawAI.Garden.Scenery;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>
    /// 26/12 (Dat, ảnh máy thật): "Bé ngồi xích đu ko vừa, đi xuyên qua ghế và ngồi xuyên qua ghế, mũi bé lỗi khi đi dạo".
    /// Chỗ ngồi vừa với khổ người đo trên 12 model thật, ghế là vật cứng, đồ ngậm không che mũi, mũ nằm trên lông.
    /// </summary>
    public class SeatTests
    {
        /// <summary>Khổ người lúc ngồi đo bằng Tools/PetPreview ("size": true): chân sau, chân trước, nửa rộng chân, lưng, ngực, nửa rộng thân, mõm, nửa rộng đầu, cao.</summary>
        private static readonly Dictionary<string, float[]> Boxes = new Dictionary<string, float[]>
        {
            { "Cat_Adult_Fire", new[] { -0.282f, 0.250f, 0.177f, -0.330f, 0.298f, 0.183f, 0.346f, 0.192f, 0.814f } },
            { "Cat_Adult_Light", new[] { -0.234f, 0.337f, 0.149f, -0.293f, 0.397f, 0.220f, 0.434f, 0.205f, 0.860f } },
            { "Cat_Adult_Shadow", new[] { -0.282f, 0.262f, 0.174f, -0.374f, 0.320f, 0.189f, 0.362f, 0.217f, 0.830f } },
            { "Cat_Adult_Steel", new[] { -0.233f, 0.352f, 0.169f, -0.292f, 0.385f, 0.202f, 0.436f, 0.192f, 0.857f } },
            { "Cat_Adult_Water", new[] { -0.292f, 0.269f, 0.178f, -0.332f, 0.306f, 0.184f, 0.352f, 0.258f, 0.833f } },
            { "Cat_Baby", new[] { -0.211f, 0.369f, 0.155f, -0.235f, 0.397f, 0.166f, 0.428f, 0.195f, 0.654f } },
            { "Cat_Teen", new[] { -0.291f, 0.250f, 0.173f, -0.345f, 0.285f, 0.199f, 0.361f, 0.205f, 0.815f } },
            { "Cat_Ultimate_Fire", new[] { -0.267f, 0.426f, 0.201f, -0.344f, 0.454f, 0.201f, 0.455f, 0.236f, 0.881f } },
            { "Cat_Ultimate_Light", new[] { -0.180f, 0.513f, 0.194f, -0.290f, 0.513f, 0.194f, 0.509f, 0.196f, 0.994f } },
            { "Cat_Ultimate_Shadow", new[] { -0.212f, 0.415f, 0.201f, -0.318f, 0.417f, 0.204f, 0.433f, 0.249f, 0.892f } },
            { "Cat_Ultimate_Steel", new[] { -0.191f, 0.488f, 0.210f, -0.310f, 0.488f, 0.210f, 0.488f, 0.230f, 0.945f } },
            { "Cat_Ultimate_Water", new[] { -0.405f, 0.574f, 0.203f, -0.439f, 0.574f, 0.203f, 0.606f, 0.267f, 0.913f } },
        };

        private static WalkMap Map => WalkMap.For(WalkRoute.HillsAndStream);

        private static IEnumerable<(string Name, SitBox Box)> Pets()
        {
            foreach (KeyValuePair<string, float[]> k in Boxes)
            {
                float[] f = k.Value;
                var b = new SitBox { FootBack = f[0], FootFront = f[1], FootHalf = f[2], BodyBack = f[3], BodyFront = f[4], BodyHalf = f[5], HeadFront = f[6], HeadHalf = f[7], Top = f[8] };
                foreach (float s in new[] { 0.9f, 1f, 1.1f }) yield return (k.Key + " x" + s, b.Scaled(s));
                if (k.Key == "Cat_Baby") yield return ("Child", b.Scaled(0.84f / 0.72f));
            }
        }

        [Test]
        public void OnTheBench_TheBodyStaysOffTheBackrest_AndTheFeetStayOnTheSeat()
        {
            foreach ((string name, SitBox b) in Pets())
            foreach (float side in new[] { -1f, 1f })
            {
                SeatPose s = SeatFit.Bench(b, WalkBench.SeatBack, WalkBench.SeatFront, WalkBench.Half, side);
                float a = s.Turn * (float)Math.PI / 180f, sin = (float)Math.Sin(a), cos = (float)Math.Cos(a);
                Vector2 P(float x, float z) => new Vector2(s.Side + x * cos + z * sin, s.Ahead - x * sin + z * cos);   // ngang ghế, ra trước
                foreach (float x in new[] { -b.BodyHalf, b.BodyHalf })
                    Assert.Greater(P(x, b.BodyBack).Y, WalkBench.SeatBack, name + ": lưng / hông lấn vào lưng tựa");
                foreach (float x in new[] { -b.FootHalf, b.FootHalf })
                foreach (float z in new[] { b.FootBack, b.FootFront })
                {
                    Vector2 p = P(x, z);
                    Assert.That(p.Y, Is.InRange(WalkBench.SeatBack, WalkBench.SeatFront + 0.03f), name + ": bàn chân ra ngoài mặt ghế (trước / sau)");
                    Assert.Less(Math.Abs(p.X), WalkBench.Half, name + ": bàn chân thò khỏi đầu ghế");
                }
            }
        }

        [Test]
        public void AsleepOnTheBench_TheWiderBodyStillFits()
        {
            foreach ((string name, SitBox b) in Pets())
            {
                SitBox lie = SeatFit.Lying(b);
                SeatPose s = SeatFit.Bench(lie, WalkBench.SeatBack, WalkBench.SeatFront, WalkBench.Half, 1f);
                Assert.Greater(s.Ahead - lie.BodyHalf, WalkBench.SeatBack, name + ": nằm lấn vào lưng tựa");
                Assert.Less(s.Ahead, WalkBench.SeatFront - 0.12f, name + ": nằm lọt ra mép ghế");
            }
        }

        [Test]
        public void TheSwing_FitsEveryPet_FeetOnThePlank_RopesOutside()
        {
            foreach ((string name, SitBox b) in Pets())
            {
                SeatFit.Swing(b, out float deep, out float half, out float ahead);
                Assert.LessOrEqual(b.FootFront + ahead, deep * 0.5f, name + ": chân trước ra khỏi ván");
                Assert.GreaterOrEqual(b.FootBack + ahead, -deep * 0.5f, name + ": chân sau ra khỏi ván");
                Assert.Greater(half, b.BodyHalf + 0.05f, name + ": dây cứa vào thân");
                Assert.Greater(half, b.HeadHalf + 0.05f, name + ": dây cứa vào đầu");
                Assert.Less(deep, 1.31f);
            }
        }

        [Test]
        public void HoppingOnAndOff_ClearsTheEdgeOfTheSeat()
        {
            foreach (float lift in new[] { WalkBench.SeatY, -WalkBench.SeatY })
            {
                float from = lift > 0f ? 0f : -lift;   // độ cao lúc bật nhảy
                Assert.That(SeatFit.Hop(0f, lift), Is.EqualTo(0f).Within(1e-4f));
                Assert.That(SeatFit.Hop(1f, lift), Is.EqualTo(lift).Within(1e-4f));
                for (float k = 0f; k <= 1f; k += 0.02f)
                {
                    float d = lift > 0f ? 1f - k : k;   // còn cách chỗ ngồi bao nhiêu phần quãng đường
                    float across = 0.15f + d * (WalkBench.Step - 0.15f), y = from + SeatFit.Hop(k, lift);
                    if (across - 0.25f < WalkBench.Front && lift > 0f) Assert.Greater(y, WalkBench.SeatY - 0.02f, $"k {k:0.00}: bụng quệt mép ghế");
                    Assert.Less(y, 1.4f, "không nhảy vọt quá cao");
                }
            }
        }

        [Test]
        public void ThePath_NeverComesNearAWalkBench()
        {
            foreach (WalkSpot p in Map.Spots.Where(s => s.Rest))
            foreach (WalkEdge e in Map.Edges)
                for (float s = 0f; s <= e.Length; s += 0.1f)
                    Assert.Greater(WalkBench.Distance(p, e.Point(s)), 0.6f, $"ghế {p.Id}: lối đi {e.Id} mét {s:0} sát ghế");
        }

        [Test]
        public void WalkingToAndFromEveryBench_ThePetNeverStepsIntoIt()
        {
            foreach (WalkSpot bench in Map.Spots.Where(s => s.Rest))
            {
                float near = 9f;
                bool sat = false;
                var r = new WalkRunner(Map, new WalkRunnerConfig { Seed = 3 + bench.Id });
                for (float t = 0f; t < 900f && !r.Done; t += 1f / 30f)
                {
                    if (!sat && r.NearRest == bench) sat = r.Rest();
                    r.Tick(1f / 30f);
                    foreach (WalkSpot b in Map.Spots.Where(s => s.Rest)) near = Math.Min(near, WalkBench.Distance(b, r.Pos));
                }
                Assert.Greater(near, 0.25f, $"ghế {bench.Id}: bé đi lấn vào ghế");
            }
        }

        [Test]
        public void GoingRoundABench_NeverCutsAcrossIt()
        {
            WalkSpot b = Map.Spots.First(s => s.Rest);
            var rnd = new Random(5);
            var way = new List<Vector2>();
            for (int i = 0; i < 600; i++)
            {
                Vector2 From() { double a = rnd.NextDouble() * 6.283; float d = 1.35f + 2.5f * (float)rnd.NextDouble(); return b.At + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * d; }
                Vector2 p = From(), q = From();
                way.Clear();
                way.Add(p);
                way.AddRange(WalkBench.Around(b, p, q));
                way.Add(q);
                for (int k = 0; k + 1 < way.Count; k++)
                    for (float t = 0f; t <= 1f; t += 0.02f)
                        Assert.Greater(WalkBench.Distance(b, Vector2.Lerp(way[k], way[k + 1], t)), 0.12f, $"lần {i}: {p} → {q}");
            }
        }

        [Test]
        public void TheGardenBench_IsFarEnoughFromWhereThePetStands()
        {
            Assert.That(Vector2.Distance(GardenSpots.BenchStand, GardenSpots.Decor(PawAI.Core.DecorKind.Bench)), Is.EqualTo(GardenSpots.BenchStep).Within(1e-3f));
            Assert.Greater(GardenSpots.BenchStep, WalkBench.Front + 0.3f + 0.2f, "NavMesh chừa quanh ghế 0,3 m: chỗ đứng phải nằm hẳn ngoài");
            Assert.IsFalse(GardenSpots.ArchPost(GardenSpots.BenchStand, 0.4f));
        }

        // ------------------------------------------------------------------ kỷ vật ngậm ở miệng

        [Test]
        public void EveryKeepsake_IsASoundMesh_AndLeavesTheNoseClear()
        {
            foreach (WalkKeepsake k in Enum.GetValues(typeof(WalkKeepsake)))
            foreach (bool held in new[] { true, false })
            {
                MeshData m = KeepsakeGen.Make(k, held);
                string id = k + (held ? " (ngậm)" : "");
                Assert.Greater(m.VertexCount, 20, id);
                Assert.Less(m.VertexCount, 7000, id + ": quá nặng cho 1 món nhỏ");
                var hi = new Vector3(-9f);
                for (int i = 0; i < m.VertexCount; i++)
                {
                    Vector3 p = m.Pos[i], n = m.Nrm[i];
                    Assert.IsFalse(float.IsNaN(p.X + p.Y + p.Z + n.X + n.Y + n.Z), id + ": đỉnh hỏng (NaN làm trắng cả màn hình)");
                    Assert.Less(p.Length(), 1f, id + ": to hơn đầu bé");
                    hi = Vector3.Max(hi, p);
                    if (held && Math.Abs(p.X) < KeepsakeGen.NoseHalf) Assert.Less(p.Y, KeepsakeGen.NoseClear, id + ": che mũi");
                }
                if (held) Assert.Greater(hi.Z, 0.04f, id + ": nằm trước mõm, không lặn vào mặt");
            }
        }

        // ------------------------------------------------------------------ chỗ đội mũ / ngậm đồ đo trên da

        /// <summary>Đầu mẫu: cầu bẹt, mõm nhô ra trước, sừng mảnh mọc giữa đỉnh.</summary>
        private static List<Vector3> Skull(float top, bool horn)
        {
            var p = new List<Vector3>();
            for (int i = 0; i < 4000; i++)
            {
                float y = 1f - 2f * (i + 0.5f) / 4000f, a = i * 2.39996f, q = (float)Math.Sqrt(1f - y * y);
                p.Add(new Vector3(q * (float)Math.Cos(a) * 1.05f, y * top, q * (float)Math.Sin(a)));
            }
            for (int i = 0; i < 200; i++)   // mõm: chóp mũi ở (0; −0,35; 1,2)
                p.Add(new Vector3(0.12f * (float)Math.Cos(i), -0.35f - 0.25f * (i % 20) / 20f, 1.2f - 0.1f * (i % 20) / 20f - 0.05f * Math.Abs((float)Math.Cos(i))));
            if (horn)
                for (int i = 0; i < 60; i++) p.Add(new Vector3(0.45f, top + 0.6f * i / 60f, 0.05f));
            return p;
        }

        [Test]
        public void TheCrown_SitsOnTheSkin_EvenWithAHorn()
        {
            foreach (float top in new[] { 0.7f, 0.95f })
            foreach (bool horn in new[] { false, true })
            {
                HeadWear w = HeadWear.Measure(Skull(top, horn));
                float skin = top * (float)Math.Sqrt(1f - w.CrownRing * w.CrownRing);
                Assert.That(w.CrownAt.Y, Is.EqualTo(skin).Within(0.05f), $"cao {top}, sừng {horn}");
                Assert.Greater(w.CrownUp.Y, 0.97f, "chỏm đầu cân thì vương miện thẳng");
            }
        }

        [Test]
        public void TheMouth_IsJustUnderTheNose_OnTheSkin()
        {
            HeadWear w = HeadWear.Measure(Skull(0.9f, false));
            Assert.That(w.Nose.Z, Is.EqualTo(1.2f).Within(0.06f));
            Assert.That(w.Nose.Y - w.Mouth.Y, Is.EqualTo(0.2f).Within(0.01f), "miệng dưới mũi 0,2 bán kính đầu");
            Assert.That(w.Mouth.Z, Is.InRange(1.05f, 1.2f), "nằm trên da mõm");
            Assert.That(w.Mouth.X, Is.EqualTo(0f).Within(1e-4f));
            Assert.IsNull(HeadWear.Measure(new List<Vector3>()));
        }
    }
}
