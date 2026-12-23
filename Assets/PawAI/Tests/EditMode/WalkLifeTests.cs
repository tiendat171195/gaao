using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using PawAI.Garden;
using PawAI.Garden.Scenery;

namespace PawAI.Tests
{
    /// <summary>Sự sống trên đường đi dạo (23/12): đàn chim giữa đường, cá koi + vịt trong ao sen, đàn cò trên thung lũng.</summary>
    public class WalkLifeTests
    {
        private static WalkMap Map => WalkMap.For(WalkRoute.HillsAndStream);
        private static WalkScene _scene;
        private static WalkScene Scene => _scene ?? (_scene = WalkScenery.Build(Map));

        private static Vector2 Flat(Vector3 p) => new Vector2(p.X, p.Z);

        private static WalkFlock Flock(int edge, float s, int seed, int count = 4)
        {
            WalkEdge e = Map.Edges[edge];
            return new WalkFlock(Map.FootY, e.Point(s), e.Point(s + 0.5f) - e.Point(s - 0.5f), count, seed);
        }

        [Test]
        public void Birds_Feed_On_The_Ground_Without_Overlapping_Until_The_Pet_Comes()
        {
            for (int seed = 1; seed <= 6; seed++)
            {
                WalkFlock f = Flock(0, 20f, seed);
                bool pecked = false, hopped = false;
                for (int i = 0; i < 60 * 30; i++)
                {
                    Assert.IsFalse(f.Step(1f / 60f, f.Center + new Vector2(0f, -9f)), "bé còn xa mà đã bay");
                    for (int a = 0; a < f.Birds.Count; a++)
                    {
                        RoadBird b = f.Birds[a];
                        float over = b.Pos.Y - Map.FootY(b.Pos.X, b.Pos.Z);
                        Assert.That(over, Is.InRange(-0.02f, 0.06f), "chân chim phải ở mặt đất");
                        hopped |= over > 0.02f;
                        pecked |= b.Pitch > 0.6f;
                        Assert.Less(Vector2.Distance(Flat(b.Pos), f.Center), 1.2f, "lạc khỏi đàn");
                        for (int c = a + 1; c < f.Birds.Count; c++) Assert.Greater(Vector2.Distance(Flat(b.Pos), Flat(f.Birds[c].Pos)), 0.1f, "2 con chồng nhau");
                    }
                }
                Assert.IsTrue(pecked && hopped, "chim phải vừa mổ vừa nhảy");
            }
        }

        [Test]
        public void Birds_Fly_Up_Together_When_The_Pet_Gets_Close_And_Leave()
        {
            for (int seed = 1; seed <= 12; seed++)
            {
                WalkEdge e = Map.Edges[2];
                WalkFlock f = Flock(2, 40f, seed);
                float s = 32f, flushed = -1f;
                int calls = 0;
                for (int i = 0; i < 60 * 25 && !f.Done; i++)
                {
                    float t = i / 60f;
                    s += 1.15f / 60f;
                    if (f.Step(1f / 60f, e.Point(s))) { calls++; flushed = t; }
                    foreach (RoadBird b in f.Birds)
                    {
                        Assert.Greater(b.Pos.Y, Map.FootY(b.Pos.X, b.Pos.Z) - 0.03f, "chim chui xuống đất");
                        if (flushed >= 0f && t > flushed + 1.1f) Assert.IsTrue(b.Flying, "cả đàn phải bay lên theo nhau");
                        if (flushed >= 0f && Math.Abs(t - flushed - 2.2f) < 0.01f) Assert.Greater(b.Pos.Y - Map.FootY(b.Pos.X, b.Pos.Z), 2.5f, "bay lên quá thấp");
                    }
                }
                Assert.AreEqual(1, calls, "chỉ giật mình 1 lần");
                Assert.IsTrue(f.Done, "bay đi hẳn sau vài giây");
            }
        }

        [Test]
        public void Bird_Places_Keep_Away_From_Stops_And_Crossings()
        {
            var filled = new int[Map.Edges.Count];
            const int runs = 60;
            for (int seed = 0; seed < runs; seed++)
            {
                var rnd = new SceneryRng(seed);
                foreach (WalkEdge e in Map.Edges)
                {
                    List<float> at = WalkFlock.PlacesOn(Map, e.Id, 0f, rnd);
                    filled[e.Id] += at.Count;
                    foreach (float s in at)
                    {
                        Assert.That(s, Is.InRange(8f, e.Length - 8f));
                        foreach (WalkNook k in Map.Nooks) Assert.IsFalse(k.Edge == e.Id && Math.Abs(k.S - s) < 6f, "chim đậu ngay lối vào chốn nhỏ");
                        Assert.IsFalse(Map.OnCrossing(e.Point(s)), "chim đậu giữa cầu");
                    }
                }
            }
            foreach (WalkEdge e in Map.Edges)
                if (e.Length > 90f) Assert.Greater(filled[e.Id], runs, e.Name + ": đoạn dài gần như không có chim");
        }

        [Test]
        public void Koi_And_Ducks_Stay_In_The_Lotus_Pond()
        {
            var water = new WalkPondWater(Map);
            for (int seed = 1; seed <= 4; seed++)
            {
                var koi = new KoiPond(water, water.Things(Scene.Items, false), 7, seed);
                var ducks = new DuckFamily(water, water.Things(Scene.Items, true), 3, seed);
                Assert.Greater(ducks.OpenSpots.Count, 60, "ao phải còn nhiều chỗ thoáng cho vịt");
                Vector2 pet = Map.Edges[6].Point(38f);
                for (int i = 0; i < 60 * 90; i++)
                {
                    koi.Step(1f / 60f, pet);
                    ducks.Step(1f / 60f, pet);
                    if (i % 6 != 0) continue;
                    foreach (Koi k in koi.Fish) Assert.Greater(koi.Room(k.Pos), -0.06f, "cá lên bờ / xuyên sen");
                    foreach (Duck d in ducks.Ducks)
                    {
                        Assert.Greater(ducks.Room(d.Pos), -0.04f, "vịt lên bờ / chui gầm cầu");
                        Assert.Greater(water.DepthAt(d.Pos), 0.08f);
                    }
                }
            }
        }

        [Test]
        public void Koi_Gather_By_The_Pier_When_The_Pet_Sits_Still_There()
        {
            var water = new WalkPondWater(Map);
            Vector2 seat = Map.Nooks[(int)NookAct.LeafBoat].At;
            for (int seed = 1; seed <= 4; seed++)
            {
                var koi = new KoiPond(water, water.Things(Scene.Items, false), 7, seed);
                int close = 0;
                for (int i = 0; i < 60 * 45; i++)
                {
                    koi.Step(1f / 60f, seat, 0f, 0f, true);
                    int near = 0;
                    foreach (Koi k in koi.Fish)
                    {
                        Assert.AreNotEqual(Koi.Mode.Flee, k.State, "bé ngồi trên cầu, cá không việc gì phải sợ");
                        if (Vector2.Distance(k.Pos, seat) < 2.3f) near++;
                    }
                    if (i > 60 * 20 && near >= 3) close++;
                }
                Assert.Greater(close, 60 * 8, "bé ngồi yên thì cá phải tụ lại dưới cầu");
            }
        }

        [Test]
        public void Egrets_Glide_Over_The_Valley_Lake_Below_The_Lookout()
        {
            float eye = Map.Height(WalkValley.Seat.X, WalkValley.Seat.Y) + 0.5f;
            var was = new Vector3[WalkEgrets.Count];
            for (int i = 0; i < 60 * 40; i++)
                for (int k = 0; k < WalkEgrets.Count; k++)
                {
                    Vector3 p = WalkEgrets.At(k, 10f + i / 60f, out float heading, out _, out float flap);
                    Vector2 v = WalkValley.Of(p.X, p.Z);
                    Assert.That(v.X, Is.InRange(14f, 66f), "cò bay ngoài tầm hồ");
                    Assert.Greater(p.Y, Map.Raw(p.X, p.Z) + 1.2f, "cò chạm đất");
                    Assert.Less(p.Y, eye, "cò phải bay thấp hơn mỏm đá để nổi trên nền hồ");
                    Assert.That(flap, Is.InRange(-0.7f, 0.8f));
                    if (i > 0)
                    {
                        float step = Vector3.Distance(p, was[k]) * 60f;
                        Assert.That(step, Is.InRange(1.2f, 8f), "tốc độ cò " + step);
                        Vector3 d = p - was[k];
                        Assert.Greater(d.X * (float)Math.Sin(heading) + d.Z * (float)Math.Cos(heading), 0f, "cò bay giật lùi");
                    }
                    was[k] = p;
                    for (int j = 0; j < k; j++) Assert.Greater(Vector3.Distance(p, was[j]), 0.7f, "2 con cò chồng nhau");
                }
        }
    }
}
