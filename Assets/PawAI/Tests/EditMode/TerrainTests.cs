using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Garden;

namespace PawAI.Tests
{
    /// <summary>
    /// Phase 21.1: địa hình vườn có độ cao / độ sâu thật — hồ tắm sâu có bãi cát thoai thoải, sân sau nâng cao, đồi tưởng niệm,
    /// suối đổ thác xuống hồ, đồi núi ngoài rào; chỗ đặt đồ + chỗ bé đứng phẳng và khô; bé đi lên dốc được; tất định.
    /// </summary>
    public class TerrainTests
    {
        private static GardenTerrain Make(out GardenLayout layout)
        {
            layout = GardenLayout.CreateDefault();
            return new GardenTerrain(layout);
        }

        /// <summary>Điểm trên cạn có nằm ở chỗ được phép dốc (bờ hồ, vách thác, lòng suối) không.</summary>
        private static bool SteepAllowed(GardenTerrain t, Vector2 p)
        {
            Vector2 d = p - t.Pond.Center;
            float a = (float)Math.Atan2(d.Y, d.X);
            if (d.Length() < t.Pond.ShoreRadius(a) + t.Pond.BankWidth(a) + 0.2f) return true;
            if (Vector2.Distance(p, t.CascadeAt) < 1.9f) return true;
            return TerrainMath.PolylineDistance(t.Stream, p, out _) < 0.6f;
        }

        [Test]
        public void Pond_IsDeep_InTheMiddle_WithGentleBeach()
        {
            GardenTerrain t = Make(out _);
            Assert.Greater(t.WaterDepth(t.Pond.Center), 1.1f, "giữa hồ sâu hơn 1,1 m");
            Assert.Less(t.WaterLevel, -0.15f, "mặt nước thấp hơn mặt cỏ rõ ràng");
            // lội từ bãi cát vào: sâu dần, không hụt chân đột ngột
            float prev = 0f;
            for (float inward = 0.1f; inward <= 2.2f; inward += 0.1f)
            {
                float d = t.WaterDepth(t.Pond.BeachPoint(-inward));
                Assert.GreaterOrEqual(d, prev - 0.02f, "bãi tắm sâu dần (lội " + inward.ToString("0.0") + " m)");
                Assert.Less(d - prev, 0.08f, "không có bậc hụt chân");
                prev = d;
            }
            Assert.Less(t.WaterDepth(t.Pond.BeachPoint(-0.5f)), 0.25f, "lội 0,5 m nước mới tới chân");
            Assert.Greater(t.WaterDepth(t.Pond.BeachPoint(-1.5f)), 0.45f, "lội 1,5 m đã ngập bụng");
            // bờ đá phía sau: xuống sâu ngay
            float rockSide = t.Pond.BeachAngle + TerrainMath.Pi;
            Assert.Greater(t.WaterDepth(t.Pond.ShorePoint(rockSide, -0.3f)), 0.35f, "bờ đá dốc, sát bờ đã sâu");
        }

        [Test]
        public void PondUsePoint_IsDryBeach_RightAtTheWater()
        {
            GardenTerrain t = Make(out GardenLayout l);
            Vector2 use = l.Get(ZoneType.Pond).UsePoint;
            Assert.Less(Vector2.Distance(use, t.Pond.BeachPoint(0.35f)), 0.05f, "chỗ đứng tắm của bố cục = bãi cát của địa hình");
            Assert.AreEqual(0f, t.WaterDepth(use), "đứng trên cát khô");
            Assert.Less(t.SlopeDeg(use), 20f, "bãi cát thoai thoải");
            Assert.AreEqual(GroundKind.Sand, t.MixAt(use).Dominant);
            Assert.AreEqual(ZoneType.Pond, l.ZoneAt(l.Get(ZoneType.Pond).Center));
        }

        [Test]
        public void Terrace_IsRaised_TrainingGroundOnTop()
        {
            GardenTerrain t = Make(out GardenLayout l);
            float bed = t.HeightAt(l.Get(ZoneType.Bed).Center);
            float train = t.HeightAt(l.Get(ZoneType.TrainingGround).Center);
            float memorial = t.HeightAt(l.Get(ZoneType.Memorial).Center);
            Assert.AreEqual(GardenTerrain.TerraceHeight, train - bed, 0.06f, "sân tập cao hơn ổ ngủ ~0,7 m");
            Assert.Greater(memorial, train + 0.3f, "khu tưởng niệm trên đồi nhỏ, cao hơn sân tập");
            Assert.AreEqual(train, t.HeightAt(l.Get(ZoneType.TrainingGround).UsePoint), 0.03f, "chỗ đứng tập trên mặt sân");
        }

        [Test]
        public void Land_IsWalkable_SlopesUnder30Degrees()
        {
            GardenTerrain t = Make(out GardenLayout l);
            float worst = 0f;
            Vector2 at = default;
            for (float x = l.Min.X; x <= l.Max.X; x += 0.25f)
            for (float z = l.Min.Y; z <= l.Max.Y; z += 0.25f)
            {
                var p = new Vector2(x, z);
                if (SteepAllowed(t, p)) continue;
                float s = t.SlopeDeg(p);
                if (s > worst)
                {
                    worst = s;
                    at = p;
                }
            }
            Assert.Less(worst, 30f, "dốc nhất trên cạn ở " + at);
        }

        [Test]
        public void Pads_AreFlat()
        {
            GardenTerrain t = Make(out _);
            Assert.Greater(t.Pads.Count, 20);
            foreach (TerrainPad pad in t.Pads)
            {
                float lo = float.MaxValue, hi = float.MinValue;
                for (int i = 0; i < 16; i++)
                for (float r = 0f; r <= pad.Radius * 0.5f; r += pad.Radius * 0.125f)
                {
                    float a = i * 2f * TerrainMath.Pi / 16f;
                    float h = t.HeightAt(pad.Center + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * r);
                    lo = Math.Min(lo, h);
                    hi = Math.Max(hi, h);
                }
                Assert.Less(hi - lo, 0.035f, pad.Name + " phẳng (lệch " + (hi - lo).ToString("0.000") + " m)");
                Assert.Less(t.SlopeDeg(pad.Center), 6f, pad.Name + " không nghiêng");
            }
        }

        [Test]
        public void Bridge_SpansTheStream_AndIsWalkable()
        {
            // 22/12: cầu gỗ vồng bắc ngang suối. Bé bước từ bờ này sang bờ kia, không hụt chân, ván cao hơn mặt nước
            GardenTerrain t = Make(out _);
            Vector2 c = GardenSpots.Bridge;
            float half = GardenSpots.BridgeLength * 0.5f, prev = t.StandHeight(c.X - half - 0.3f, c.Y);
            int wet = 0;
            for (float x = -half - 0.3f; x <= half + 0.3f; x += 0.05f)
            {
                float h = t.StandHeight(c.X + x, c.Y);
                Assert.Less(Math.Abs(h - prev), 0.12f, "bậc ở x = " + x.ToString("0.00"));
                prev = h;
                if (!t.WaterSurface(new Vector2(c.X + x, c.Y), out float surface)) continue;
                wet++;
                Assert.Greater(h - surface, 0.2f, "ván cao hơn mặt nước ở x = " + x.ToString("0.00"));
                Assert.Less(Math.Abs(x), half - 0.3f, "đầu cầu gác lên bờ khô");
            }
            Assert.Greater(wet, 5, "có suối chảy dưới cầu");
            Assert.AreEqual(t.HeightAt(c.X, c.Y + 2f), t.StandHeight(c.X, c.Y + 2f), 1e-5f, "ngoài cầu là mặt đất");
            foreach (float side in new[] { -1f, 1f })
                Assert.Less(NearestPath(t, c + new Vector2(side * (half + 0.2f), 0f)), 0.45f, "có lối mòn tới đầu cầu");
        }

        [Test]
        public void Dressing_StandsClear_OfPathsAndPlacesThePetUses()
        {
            GardenTerrain t = Make(out GardenLayout l);
            Assert.GreaterOrEqual(GardenSpots.Dressing.Length, 5);
            foreach (DressingSpot d in GardenSpots.Dressing)
            {
                Assert.IsTrue(l.Contains(d.At, 0.2f), d.Slot + " trong vườn");
                Assert.IsFalse(t.WaterSurface(d.At, out _), d.Slot + " trên cạn");
                Assert.Greater(NearestPath(t, d.At), Math.Min(d.Half.X, d.Half.Y) + 0.2f, d.Slot + " không chắn lối mòn");
                Assert.IsFalse(GardenTerrain.OnBridge(d.At, d.Reach + 0.2f), d.Slot + " không chắn cầu");
                foreach (GardenZone z in l.Zones) Assert.IsFalse(d.Contains(z.UsePoint, 0.35f), d.Slot + " chắn chỗ bé đứng ở " + z.Type);
                foreach (Vector2 p in l.FarmStands) Assert.IsFalse(d.Contains(p, 0.3f), d.Slot + " chắn chỗ tưới rau");
                foreach (Vector2 p in l.DigSpots) Assert.IsFalse(d.Contains(p, 0.3f), d.Slot + " chắn chỗ đào");
                foreach (DecorKind k in new[] { DecorKind.Lanterns, DecorKind.Bench, DecorKind.Windmill, DecorKind.FlowerArch })
                    Assert.Greater(Vector2.Distance(GardenSpots.Decor(k), d.At), 0.9f, d.Slot + " đụng " + k);
                Assert.IsFalse(d.Contains(l.PetSpawn, 0.5f), d.Slot);
                Assert.IsFalse(d.Contains(GardenSpots.BedCushion, 0.35f), d.Slot);
                Assert.IsFalse(d.Contains(GardenSpots.BookStand, 0.35f), d.Slot);
            }
        }

        private static float NearestPath(GardenTerrain t, Vector2 p)
        {
            float best = float.MaxValue;
            foreach (List<Vector2> path in t.Paths) best = Math.Min(best, TerrainMath.PolylineDistance(path, p, out _));
            return best;
        }

        [Test]
        public void RoseArch_SpansTheLakesidePath_AndStandsOnTheGround()
        {
            // 23/12 (Dat: "vòm hồng tìm chỗ nào đặt cho hợp lý hơn"): bắc ngang đầu lối dạo ven hồ, bé đi từ sân giữa ra ghế là chui qua
            GardenTerrain t = Make(out GardenLayout l);
            Vector2 c = GardenSpots.Decor(DecorKind.FlowerArch);
            double yaw = GardenSpots.DecorYaw(DecorKind.FlowerArch) * Math.PI / 180.0;
            var along = new Vector2((float)Math.Sin(yaw), (float)Math.Cos(yaw));
            var side = new Vector2(along.Y, -along.X);
            float best = float.MaxValue, facing = 0f;
            foreach (List<Vector2> path in t.Paths)
                for (int i = 1; i < path.Count; i++)
                {
                    float d = TerrainMath.PolylineDistance(new List<Vector2> { path[i - 1], path[i] }, c, out _);
                    if (d >= best) continue;
                    best = d;
                    facing = Math.Abs(Vector2.Dot(Vector2.Normalize(path[i] - path[i - 1]), along));
                }
            Assert.Less(best, 0.15f, "lối đi chạy giữa vòm");
            Assert.Greater(facing, 0.97f, "vòm xoay theo hướng lối đi");
            foreach (float s in new[] { -1f, 1f })
                foreach (float z in new[] { -0.21f, 0.21f })
                {
                    Vector2 foot = c + side * (s * GardenSpots.ArchHalf) + along * z;
                    Assert.IsTrue(GardenSpots.ArchPost(foot), "chân vòm ở " + foot);
                    Assert.IsFalse(t.WaterSurface(foot, out _), "chân vòm trên cạn");
                    Assert.That(t.HeightAt(foot) - t.HeightAt(c), Is.InRange(-0.22f, 0.08f), "đá kê chôn 0,26 m phải chạm đất ở " + foot);
                }
            for (float s = -1.2f; s <= 1.2f; s += 0.1f)   // bé (bán kính 0,3 m) đi lọt
                foreach (float x in new[] { -0.45f, 0f, 0.45f }) Assert.IsFalse(GardenSpots.ArchPost(c + along * s + side * x, 0.3f), "khoảng giữa phải trống");
            foreach (Vector2 d in l.DigSpots) Assert.IsFalse(GardenSpots.ArchPost(d, 0.6f), "chân vòm đè chỗ đào " + d);
            foreach (GardenZone z in l.Zones) Assert.IsFalse(GardenSpots.ArchPost(z.UsePoint, 0.5f), "chân vòm chắn chỗ bé đứng ở " + z.Type);
            foreach (ToyKind k in new[] { ToyKind.Ball, ToyKind.Feather, ToyKind.Bubbles }) Assert.IsFalse(GardenSpots.ArchPost(GardenSpots.Toy(k), 0.4f), "chân vòm sát " + k);
        }

        [Test]
        public void SpotsAndStandPoints_AreDryLand()
        {
            GardenTerrain t = Make(out GardenLayout l);
            var spots = new List<KeyValuePair<string, Vector2>>();
            foreach (GardenZone z in l.Zones)
            {
                spots.Add(new KeyValuePair<string, Vector2>("Use_" + z.Type, z.UsePoint));
                if (z.Type != ZoneType.Pond) spots.Add(new KeyValuePair<string, Vector2>("Zone_" + z.Type, z.Center));
            }
            foreach (Vector2 d in l.DigSpots) spots.Add(new KeyValuePair<string, Vector2>("Dig", d));
            foreach (Vector2 f in l.FarmPlots) spots.Add(new KeyValuePair<string, Vector2>("Farm", f));
            foreach (Vector2 f in l.FarmStands) spots.Add(new KeyValuePair<string, Vector2>("FarmStand", f));
            foreach (DecorKind k in new[] { DecorKind.Lanterns, DecorKind.Bench, DecorKind.Windmill, DecorKind.FlowerArch })
                spots.Add(new KeyValuePair<string, Vector2>("Decor_" + k, GardenSpots.Decor(k)));
            foreach (ToyKind k in new[] { ToyKind.Ball, ToyKind.Feather, ToyKind.Bubbles })
                spots.Add(new KeyValuePair<string, Vector2>("Toy_" + k, GardenSpots.Toy(k)));
            spots.Add(new KeyValuePair<string, Vector2>("BenchStand", GardenSpots.BenchStand));
            spots.Add(new KeyValuePair<string, Vector2>("Book", GardenSpots.BookStand));
            spots.Add(new KeyValuePair<string, Vector2>("Gift", GardenSpots.GiftBox));
            spots.Add(new KeyValuePair<string, Vector2>("Spawn", l.PetSpawn));
            foreach (KeyValuePair<string, Vector2> s in spots)
            {
                Assert.IsFalse(t.WaterSurface(s.Value, out _), s.Key + " không ở dưới nước / lòng suối");
                Assert.AreEqual(0f, t.WaterDepth(s.Value), s.Key);
            }
        }

        [Test]
        public void Toys_AreOffThePaths_AndAwayFromWater()
        {
            GardenTerrain t = Make(out _);
            foreach (ToyKind k in new[] { ToyKind.Ball, ToyKind.Feather, ToyKind.Bubbles })
            {
                Vector2 p = GardenSpots.Toy(k);
                foreach (List<Vector2> path in t.Paths)
                    Assert.Greater(TerrainMath.PolylineDistance(path, p, out _), 0.8f, k + " không nằm giữa lối mòn");
                Assert.Greater(Vector2.Distance(p, t.Pond.Center), t.Pond.Radius0 * 1.15f + 1.5f, k + " xa bờ hồ");
                Assert.Less(t.SlopeDeg(p), 4f, k + " nằm chỗ phẳng (bóng không tự lăn)");
            }
        }

        [Test]
        public void Stream_RunsFromTheKnoll_DownAWaterfall_IntoThePond()
        {
            GardenTerrain t = Make(out _);
            Vector2 spring = t.Stream[0], mouth = t.Stream[t.Stream.Count - 1];
            Assert.Greater(t.HeightAt(spring), GardenTerrain.TerraceHeight, "mạch nước ở sườn đồi trên sân sau");
            Assert.IsTrue(t.Pond.Contains(mouth), "suối đổ vào hồ");
            // nước chảy xuống: độ cao lòng suối không tăng khi đi xuôi dòng
            float len = TerrainMath.PolylineLength(t.Stream), prev = float.MaxValue, drop = 0f;
            for (float a = 0f; a <= len; a += 0.1f)
            {
                float h = t.HeightAt(TerrainMath.PolylinePoint(t.Stream, a, out _));
                Assert.LessOrEqual(h, prev + 0.03f, "suối không chảy ngược lên dốc (" + a.ToString("0.0") + " m)");
                if (prev < float.MaxValue) drop = Math.Max(drop, prev - h);
                prev = Math.Min(prev, h);
            }
            float above = t.HeightAt(TerrainMath.PolylinePoint(t.Stream, 0f, out _));
            Assert.Greater(above - t.WaterLevel, 0.9f, "từ mạch nước xuống mặt hồ cao gần 1 m");
            // thác: qua 0,6 m quanh chỗ thác thì tụt ≥ 0,4 m
            TerrainMath.PolylineDistance(t.Stream, t.CascadeAt, out float at);
            float top = t.HeightAt(TerrainMath.PolylinePoint(t.Stream, at - 0.3f, out _));
            float bottom = t.HeightAt(TerrainMath.PolylinePoint(t.Stream, at + 0.3f, out _));
            Assert.Greater(top - bottom, 0.4f, "có thác nhỏ ở mép sân sau");
        }

        [Test]
        public void HillsOutside_FrameTheGarden()
        {
            GardenTerrain t = Make(out GardenLayout l);
            Assert.Greater(t.HeightAt(0f, 40f), 5f, "đồi cao phía sau vườn");
            Assert.Greater(t.HeightAt(30f, 0f), 2f, "đồi 2 bên");
            Assert.Greater(t.HeightAt(-30f, 0f), 2f);
            for (float x = l.Min.X; x <= l.Max.X; x += 0.5f)
            for (float z = l.Min.Y; z <= l.Max.Y; z += 0.5f)
            {
                float h = t.HeightAt(x, z);
                Assert.Greater(h, t.WaterLevel - t.Pond.MaxDepth - 0.1f);
                Assert.Less(h, 1.3f, "trong vườn không có đồi cao che mất bé");
            }
        }

        [Test]
        public void GroundMix_MatchesPlaces()
        {
            GardenTerrain t = Make(out GardenLayout l);
            Features.Reset();
            Features.TrainingGround = false;
            Assert.AreNotEqual(GroundKind.Soil, t.MixAt(l.Get(ZoneType.TrainingGround).Center).Dominant, "tắt sân tập: không còn nền đất nện");
            Features.TrainingGround = true;
            try { Assert.AreEqual(GroundKind.Soil, t.MixAt(l.Get(ZoneType.TrainingGround).Center).Dominant, "sân tập đất nện"); }
            finally { Features.Reset(); }
            Assert.AreEqual(GroundKind.Mud, t.MixAt(t.Pond.Center).Dominant, "đáy hồ sâu là bùn");
            Assert.AreEqual(GroundKind.Sand, t.MixAt(t.Pond.BeachPoint(-0.3f)).Dominant, "chỗ cạn ở bãi tắm là cát");
            Assert.AreEqual(GroundKind.Path, t.MixAt(t.Paths[0][t.Paths[0].Count / 2]).Dominant, "lối mòn");
            Assert.AreEqual(GroundKind.Grass, t.MixAt(new Vector2(-3f, -9f)).Dominant, "bãi cỏ");
            float lushPond = t.MixAt(t.Pond.ShorePoint(1.2f, 1.6f)).Lush, lushFar = t.MixAt(new Vector2(0f, 30f)).Lush;
            Assert.Greater(lushPond, lushFar, "cỏ gần hồ xanh hơn cỏ đồi xa");
        }

        [Test]
        public void NearestDryShore_LeadsOutOfTheWater()
        {
            GardenTerrain t = Make(out _);
            foreach (Vector2 inWater in new[] { t.Pond.Center, t.Pond.BeachPoint(-1f), t.Pond.ShorePoint(1f, -0.6f) })
            {
                Vector2 shore = t.NearestDryShore(inWater);
                Assert.AreEqual(0f, t.WaterDepth(shore), "điểm bờ khô");
                Assert.Less(Vector2.Distance(shore, inWater), t.Pond.Radius0 * 1.25f + 0.5f, "bờ gần nhất, không vòng xa");
            }
        }

        [Test]
        public void Terrain_IsDeterministic()
        {
            GardenTerrain a = Make(out _), b = Make(out _);
            var rng = new Random(5);
            for (int i = 0; i < 200; i++)
            {
                float x = (float)(rng.NextDouble() * 60 - 30), z = (float)(rng.NextDouble() * 60 - 30);
                Assert.AreEqual(a.HeightAt(x, z), b.HeightAt(x, z));
                Assert.AreEqual(a.MixAt(x, z).Dominant, b.MixAt(x, z).Dominant);
            }
        }
    }
}
