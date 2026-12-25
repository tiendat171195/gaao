using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using PawAI.Garden;
using PawAI.Garden.Scenery;

namespace PawAI.Tests
{
    /// <summary>
    /// Thú trong vườn (23/12): vịt mẹ dắt con trên hồ, thỏ vào bãi cỏ, nai con ngoài rào. Đi đứng tất định theo seed nên test được: không lên bờ,
    /// không xuyên đá / gốc cây / đồ vật, né bé, đêm và mưa thì ngủ / về rừng. Kèm cây rau dựng bằng code và khăn của hình nộm.
    /// </summary>
    public class GardenAnimalsTests
    {
        private const float Dt = 1f / 30f;
        private static GardenTerrain _terrain;
        private static SceneryPlan _plan;

        private static SceneryPlan Plan()
        {
            if (_plan != null) return _plan;
            _terrain = new GardenTerrain(GardenLayout.CreateDefault());
            return _plan = SceneryPlan.Build(_terrain);
        }

        private static DuckFamily Ducks(int chicks = 3, int seed = 51)
        {
            SceneryPlan plan = Plan();
            return new DuckFamily(_terrain, plan.Items, chicks, seed);
        }

        private static WildVisitors Wild(int rabbits = 2, int deer = 2, int seed = 61)
        {
            SceneryPlan plan = Plan();
            return new WildVisitors(_terrain, plan, rabbits, deer, seed);
        }

        // ------------------------------------------------------------------ vịt

        [Test]
        public void Ducks_StayOnTheWater_InOrder_AndMoveCalmly()
        {
            foreach (int seed in new[] { 51, 7, 400 })
            {
                DuckFamily f = Ducks(3, seed);
                Assert.AreEqual(4, f.Ducks.Count);
                Assert.IsTrue(f.Ducks[0].Mother);
                Assert.Greater(f.OpenSpots.Count, 60, "hồ phải đủ chỗ thoáng cho vịt đi dạo");
                var heading = new float[4];
                for (int i = 0; i < 4; i++) heading[i] = f.Ducks[i].Heading;
                float swum = 0f, farthest = 0f;
                int dips = 0;
                Vector2 last = f.Ducks[0].Pos;
                for (int step = 0; step < 30 * 180; step++)
                {
                    f.Step(Dt, null);
                    dips += f.Dips.Count;
                    swum += Vector2.Distance(last, f.Ducks[0].Pos);
                    last = f.Ducks[0].Pos;
                    for (int i = 0; i < 4; i++)
                    {
                        Duck d = f.Ducks[i];
                        Assert.IsTrue(_terrain.Pond.Contains(d.Pos), "vịt " + i + " lên bờ ở " + d.Pos);
                        Assert.Greater(f.Room(d.Pos), -0.01f, "vịt " + i + " chui vào đá / lá sen ở " + d.Pos);
                        Assert.Less(Math.Abs((float)Math.IEEERemainder(d.Heading - heading[i], 2 * Math.PI)) / Dt, 6f, "quay phắt người");
                        Assert.Less(d.Speed, 1.2f);
                        heading[i] = d.Heading;
                        if (i > 0) farthest = Math.Max(farthest, Vector2.Distance(d.Pos, f.Ducks[0].Pos));
                    }
                }
                Assert.Greater(swum, 6f, "vịt mẹ phải bơi dạo chứ không đứng yên");
                Assert.Less(farthest, 1.4f, "vịt con không bị bỏ xa mẹ");
                Assert.Greater(dips, 3, "3 phút phải thấy vịt chúc đầu mò ăn vài lần");
            }
        }

        [Test]
        public void Ducks_KeepAwayFromABathingPet_AndSleepTogetherAtNight()
        {
            DuckFamily f = Ducks();
            Vector2 pet = _terrain.Pond.BeachPoint(-1.2f);
            float near = 99f;
            for (int step = 0; step < 30 * 120; step++)
            {
                Vector2 p = pet + new Vector2((float)Math.Sin(step * Dt * 0.6f), (float)Math.Cos(step * Dt * 0.45f)) * 0.5f;
                f.Step(Dt, p);
                if (step > 30 * 6)
                    foreach (Duck d in f.Ducks) near = Math.Min(near, Vector2.Distance(d.Pos, p));
            }
            Assert.Greater(near, 0.3f, "bé tắm không bơi xuyên qua vịt");

            for (int step = 0; step < 30 * 60; step++) f.Step(Dt, null, 1f);
            Assert.AreEqual(DuckFamily.Mode.Sleep, f.State);
            for (int i = 1; i < f.Ducks.Count; i++)
            {
                Assert.Less(Vector2.Distance(f.Ducks[i].Pos, f.Ducks[0].Pos), 0.5f, "đêm vịt con rúc quanh mẹ");
                Assert.Less(f.Ducks[i].Speed, 0.05f, "ngủ thì không bơi");
            }
            for (int step = 0; step < 30 * 30; step++) f.Step(Dt, null, 0f);
            Assert.AreNotEqual(DuckFamily.Mode.Sleep, f.State, "sáng dậy");
        }

        [Test]
        public void Ducks_SameSeed_SameTrip()
        {
            DuckFamily a = Ducks(3, 9), b = Ducks(3, 9);
            for (int step = 0; step < 30 * 40; step++)
            {
                a.Step(Dt, null);
                b.Step(Dt, null);
            }
            for (int i = 0; i < a.Ducks.Count; i++) Assert.AreEqual(a.Ducks[i].Pos, b.Ducks[i].Pos);
        }

        // ------------------------------------------------------------------ thỏ, nai

        [Test]
        public void Wild_HoursAndWeather()
        {
            Assert.AreEqual((0, 0), WildVisitors.Wanted(12f, 1f, 0f), "mưa: về rừng hết");
            Assert.AreEqual((0, 0), WildVisitors.Wanted(23f, 0f, 1f), "đêm: ngủ");
            Assert.AreEqual(2, WildVisitors.Wanted(7f, 0f, 0f).deer, "sáng sớm nai ra đồng cỏ");
            Assert.AreEqual(2, WildVisitors.Wanted(17f, 0f, 0f).deer, "xế chiều nai ra đồng cỏ");
            Assert.AreEqual(0, WildVisitors.Wanted(12.5f, 0f, 0f).deer, "trưa nai nằm trong rừng");
            Assert.GreaterOrEqual(WildVisitors.Wanted(12.5f, 0f, 0f).rabbits, 1, "trưa vẫn có thỏ");
        }

        [Test]
        public void Wild_WalkAroundEverything_DeerStayOutsideTheFence()
        {
            foreach (int seed in new[] { 61, 8, 333 })
            {
                WildVisitors w = Wild(2, 2, seed);
                Assert.Greater(w.LawnSpots.Count, 40);
                Assert.Greater(w.MeadowSpots.Count, 10);
                Assert.Greater(w.WoodSpots.Count, 5);
                Assert.Greater(w.Burrows.Count, 4);
                var last = new Vector2?[4];
                int onLawn = 0, deerSeen = 0;
                for (int step = 0; step < 30 * 300; step++)
                {
                    float t = step * Dt;
                    var pet = new Vector2((float)Math.Sin(t * 0.05f) * 6f, (float)Math.Cos(t * 0.031f) * 8f);
                    w.Step(Dt, pet, 2, 2);
                    for (int i = 0; i < w.Animals.Count; i++)
                    {
                        WildAnimal a = w.Animals[i];
                        if (a.State == WildAnimal.Mode.Gone)
                        {
                            last[i] = null;
                            continue;
                        }
                        Assert.IsFalse(_terrain.WaterSurface(a.Pos, out _), a.Kind + " đi trên hồ ở " + a.Pos);
                        Assert.IsFalse(_terrain.InStream(a.Pos, out _), a.Kind + " lội suối ở " + a.Pos);
                        bool inside = _terrain.Layout.Contains(a.Pos);
                        if (a.Kind == WildKind.Deer)
                        {
                            Assert.IsFalse(inside, "nai nhảy vào vườn ở " + a.Pos);
                            deerSeen++;
                        }
                        else if (inside) onLawn++;
                        if (last[i].HasValue) Assert.Less(Vector2.Distance(last[i].Value, a.Pos) / Dt, 3.6f, a.Kind + " dịch chuyển tức thời");
                        last[i] = a.Pos;
                        Assert.That(a.Graze, Is.InRange(0f, 1f));
                        Assert.That(a.Crouch, Is.InRange(0f, 1f));
                        Assert.That(a.Hop, Is.InRange(0f, 0.4f));
                        if (step % 10 != 0) continue;
                        foreach (SceneryItem it in _plan.Items)
                            if (it.Kind == PropKind.Tree || it.Kind == PropKind.FarTree)
                                Assert.Greater(Vector2.Distance(a.Pos, new Vector2(it.Pos.X, it.Pos.Z)), 0.12f, a.Kind + " xuyên gốc cây");
                    }
                }
                Assert.Greater(onLawn, 30 * 20, "thỏ phải vào gặm cỏ trong vườn");
                Assert.Greater(deerSeen, 30 * 40, "nai phải ra đồng cỏ");
            }
        }

        [Test]
        public void Wild_FleeFromThePet_AndGoHomeWhenItRains()
        {
            WildVisitors w = Wild();
            WildAnimal rabbit = null;
            for (int step = 0; step < 30 * 400 && rabbit == null; step++)
            {
                w.Step(Dt, null, 2, 2);
                foreach (WildAnimal a in w.Animals)
                    if (a.Kind == WildKind.Rabbit && a.State == WildAnimal.Mode.Graze && _terrain.Layout.Contains(a.Pos)) rabbit = a;
            }
            Assert.IsNotNull(rabbit, "6 phút phải có thỏ vào vườn");

            // bé đi thẳng tới con thỏ: thỏ chạy, không để bé chạm vào
            Vector2 pet = rabbit.Pos + new Vector2(4f, 0f);
            float near = 99f;
            bool fled = false;
            for (int step = 0; step < 30 * 12; step++)
            {
                Vector2 to = rabbit.Pos - pet;
                if (to.Length() > 0.05f) pet += Vector2.Normalize(to) * Math.Min(to.Length(), 0.9f * Dt);
                w.Step(Dt, pet, 2, 2);
                fled |= rabbit.State == WildAnimal.Mode.Flee;
                if (rabbit.State == WildAnimal.Mode.Gone) break;
                near = Math.Min(near, Vector2.Distance(rabbit.Pos, pet));
            }
            Assert.IsTrue(fled, "bé lại gần thì thỏ phải chạy");
            Assert.Greater(near, 0.6f, "bé không dẫm lên thỏ");

            // mưa: cả bọn về rừng trong 1,5 phút
            for (int step = 0; step < 30 * 90; step++) w.Step(Dt, null, 0, 0);
            foreach (WildAnimal a in w.Animals) Assert.AreEqual(WildAnimal.Mode.Gone, a.State, a.Kind + " còn ngoài mưa");
        }

        [Test]
        public void Rabbit_DodgesThePet_WhicheverSideItComesFrom()
        {
            // 23/12: bé chắn đúng lối về thì thỏ vòng né rồi mới về bụi, không chạy đâm vào bé (trước: 6% số lần)
            int hit = 0, runs = 0;
            foreach (int seed in new[] { 61, 75, 96, 145, 250 })
                for (int side = 0; side < 8; side++)
                {
                    WildVisitors w = Wild(2, 0, seed);
                    WildAnimal rabbit = null;
                    for (int step = 0; step < 30 * 400 && rabbit == null; step++)
                    {
                        w.Step(Dt, null, 2, 0);
                        foreach (WildAnimal a in w.Animals)
                            if (a.State == WildAnimal.Mode.Graze && _terrain.Layout.Contains(a.Pos)) rabbit = a;
                    }
                    Assert.IsNotNull(rabbit);
                    double ang = side * Math.PI / 4;
                    Vector2 pet = rabbit.Pos + new Vector2((float)Math.Cos(ang), (float)Math.Sin(ang)) * 4f;
                    float near = 99f;
                    for (int step = 0; step < 30 * 25 && rabbit.State != WildAnimal.Mode.Gone; step++)
                    {
                        Vector2 to = rabbit.Pos - pet;
                        if (to.Length() > 0.05f) pet += Vector2.Normalize(to) * Math.Min(to.Length(), 0.9f * Dt);
                        w.Step(Dt, pet, 2, 0);
                        if (rabbit.State != WildAnimal.Mode.Gone) near = Math.Min(near, Vector2.Distance(rabbit.Pos, pet));
                    }
                    Assert.AreEqual(WildAnimal.Mode.Gone, rabbit.State, "bé đuổi 25 giây thì thỏ phải trốn được");
                    runs++;
                    if (near < 0.6f) hit++;
                }
            Assert.AreEqual(40, runs);
            Assert.LessOrEqual(hit, 1, "thỏ chạy đâm vào bé");
        }

        [Test]
        public void Wild_GrazeWhereTheCameraCanSee()
        {
            WildVisitors w = Wild();
            foreach (Vector2 q in w.LawnSpots) Assert.IsTrue(w.InView(q), "thỏ ăn cỏ khuất sau tán cây ở " + q);
            foreach (Vector2 q in w.MeadowSpots) Assert.IsTrue(w.InView(q), "nai ăn cỏ khuất sau tán cây ở " + q);
        }

        // ------------------------------------------------------------------ cây rau, khăn hình nộm

        [Test]
        public void Crops_FitTheirSlots()
        {
            for (PlotStage stage = PlotStage.Young; stage <= PlotStage.Ripe; stage++)
                for (int seed = 0; seed < 4; seed++)
                {
                    Fits(CropGen.Blueberry(seed, stage), 0.28f, 0.5f, 0.6f, 2500);
                    Fits(CropGen.Strawberry(seed, stage), 0.14f, 0.34f, 0.52f, 2000);
                    Fits(CropGen.Carrot(seed, stage), 0.16f, 0.42f, 0.72f, 500);
                }
            Fits(TrinketGen.WaterDrop(0.2f), 0.1f, 0.2f, 0.2f, 500);   // giọt nước báo luống khát

            void Fits(MeshData m, float low, float high, float wide, int tris)
            {
                Assert.IsTrue(m.IsValid(out string why), m.Name + ": " + why);
                m.Bounds(out Vector3 min, out Vector3 max);
                Assert.That(max.Y, Is.InRange(low, high), m.Name + " cao");
                Assert.Less(Math.Max(max.X - min.X, max.Z - min.Z), wide, m.Name + " không lấn sang cây bên cạnh");
                Assert.LessOrEqual(m.TriangleCount, tris, m.Name);
            }
            MeshData hole = SoilGen.SeedHole(3);
            hole.Bounds(out Vector3 lo, out Vector3 hi);
            Assert.Less(hi.Y, 0.12f, "ụ gieo hạt nằm sát luống");
            Assert.Less(hi.X - lo.X, 0.4f);
            Assert.LessOrEqual(hole.TriangleCount, 500);
        }

        [Test]
        public void SoilBeds_AreHeapedEarth_AndCropsStandOnThem()
        {
            const float length = 3.34f, bow = 0.22f;
            for (int seed = 0; seed < 3; seed++)
            {
                MeshData m = SoilGen.Bed(seed, length, bow);
                Assert.IsTrue(m.IsValid(out string why), why);
                Assert.IsTrue(m.Has(SceneryMat.Terrain), "vẽ bằng shader mặt đất để liền màu với nền");
                Assert.LessOrEqual(m.TriangleCount, 4200);
                m.Bounds(out Vector3 min, out Vector3 max);
                Assert.That(max.Y, Is.InRange(0.12f, 0.24f), "luống cao vừa phải");
                Assert.Less(min.Y, 0f, "mép luống chìm xuống nền, không hở");
                Assert.Less(max.X - min.X, length + 0.1f);
                Assert.Less(max.Z - min.Z, 0.8f + bow, "không trùm sang luống bên cạnh");
                // gốc cây đặt theo SoilGen.Top: phải khớp mặt đất thật, không lơ lửng cũng không ngập
                for (int k = 0; k < 6; k++)
                {
                    float u = (k + 0.5f) / 6f;
                    Vector3 root = SoilGen.Spine(u, length, bow) + new Vector3(0f, SoilGen.Top(u), 0f);
                    float ground = m.Pos.Where(p => Math.Abs(p.X - root.X) < 0.05f && Math.Abs(p.Z - root.Z) < 0.05f).Average(p => p.Y);
                    Assert.AreEqual(ground, root.Y, 0.03f, "luống " + seed + " cây " + k);
                }
            }
        }

        [Test]
        public void Scarves_WrapTheDummysNeck_AndTellTheLevelsApart()
        {
            Assert.AreEqual(3, DressingGen.ScarfColors.Length);
            Assert.AreEqual(3, new HashSet<string>(DressingGen.ScarfColors).Count);
            for (int level = 0; level < 3; level++)
            {
                MeshData m = DressingGen.Scarf(level);
                m.Bounds(out Vector3 min, out Vector3 max);
                Assert.That(min.Y, Is.InRange(0.9f, 1.2f), "đuôi khăn buông trước ngực, không chạm đất");
                Assert.That(max.Y, Is.InRange(1.45f, 1.7f), "vòng khăn ở cổ");
                Assert.LessOrEqual(m.TriangleCount, 900);
            }
        }
    }
}
