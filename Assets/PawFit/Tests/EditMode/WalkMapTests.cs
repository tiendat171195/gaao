using System;
using System.Collections.Generic;
using NUnit.Framework;
using PawFit.Battle;
using PawFit.Core;
using PawFit.Garden;
using PawFit.Pet;

namespace PawFit.Tests
{
    /// <summary>Phase 17: bản đồ khám phá (cố định theo nơi), tìm đường, cầu qua hồ, sương mù lưu lại, điểm mốc, mốc % khám phá, đi kiểu mắt bé.</summary>
    public class WalkMapTests
    {
        private GardenFixture _f;
        private TestWallet _wallet;
        private TestSeedBag _seeds;
        private WalkService _walks;

        [SetUp]
        public void SetUp()
        {
            _f = new GardenFixture();
            _wallet = new TestWallet();
            _seeds = new TestSeedBag();
            _walks = new WalkService(_f.Pets, _f.Evo, _f.Health, _f.Time, _f.Bus, _wallet, _seeds, null, utc => utc);
            _f.Pets.SetNeedForDebug(NeedType.Energy, 100f);
        }

        private static float Dist(float ax, float ay, float bx, float by) => WalkMap.Dist(ax, ay, bx, by);

        private static WalkResult Walk(WalkSession s, float skill = 1f, ulong botSeed = 3)
        {
            var bot = new WalkBot(skill, botSeed);
            int guard = 10000;
            while (!s.Finished && guard-- > 0)
            {
                bot.Act(s.Sim);
                s.Update(s.Sim.Config.TickSeconds);
            }
            return s.Result;
        }

        private static float PathLength(float sx, float sy, List<float> p)
        {
            float len = 0f, x = sx, y = sy;
            for (int i = 0; i + 1 < p.Count; i += 2)
            {
                len += Dist(x, y, p[i], p[i + 1]);
                x = p[i];
                y = p[i + 1];
            }
            return len;
        }

        [Test]
        public void Map_FixedPerPlace_LandmarksReachable_TrailsClear()
        {
            for (int place = 0; place < WalkPlaces.Count; place++)
            {
                WalkMap a = WalkMap.Generate(place), b = WalkMap.Generate(place);
                string name = WalkPlaces.Def(place).Name;
                Assert.AreEqual(a.Props.Count, b.Props.Count, name + ": bản đồ cố định");
                Assert.AreEqual(a.Trails.Count, b.Trails.Count, name);
                Assert.AreEqual(WalkLandmarks.PerPlace, a.Landmarks.Count, name);
                for (int i = 0; i < a.Landmarks.Count; i++)
                {
                    Assert.AreEqual(a.Landmarks[i].X, b.Landmarks[i].X, 1e-4f, name);
                    Assert.AreEqual(a.Landmarks[i].Y, b.Landmarks[i].Y, 1e-4f, name);
                }
                Assert.IsTrue(a.Walkable(a.StartX, a.StartY), name + ": chỗ xuất phát đứng được");
                Assert.Greater(a.Props.Count, 60, name + ": có cây cối / đá");
                Assert.GreaterOrEqual(a.ExplorableCount, (int)(a.FogN * a.FogN * 0.75f), name + ": phần lớn bản đồ khám phá được");

                foreach (WalkLandmark lm in a.Landmarks)
                {
                    Assert.IsNotEmpty(lm.Name);
                    Assert.IsNotEmpty(lm.Def.Blurb);
                    Assert.Less(Math.Abs(lm.X), a.Half, name + " " + lm.Name);
                    Assert.Less(Math.Abs(lm.Y), a.Half, name + " " + lm.Name);
                    List<float> p = a.FindPath(a.StartX, a.StartY, lm.X, lm.Y);
                    Assert.IsNotNull(p, name + ": đi bộ tới được " + lm.Name);
                    Assert.LessOrEqual(Dist(p[p.Count - 2], p[p.Count - 1], lm.X, lm.Y), lm.Reach - 0.3f, name + ": tới đủ gần để tìm thấy " + lm.Name);
                }
                for (int i = 0; i < a.Landmarks.Count; i++)
                    for (int j = i + 1; j < a.Landmarks.Count; j++)
                        Assert.Greater(Dist(a.Landmarks[i].X, a.Landmarks[i].Y, a.Landmarks[j].X, a.Landmarks[j].Y), 5f, name + ": điểm mốc không chồng nhau");

                Assert.GreaterOrEqual(a.Trails.Count, WalkLandmarks.PerPlace - 1, name + ": đường mòn nối các điểm mốc");
                foreach (float[] t in a.Trails)
                    for (int i = 0; i + 1 < t.Length; i += 2)
                        Assert.IsTrue(a.Walkable(t[i], t[i + 1]), name + ": đường mòn không bị cây chắn");

                int friend = WalkLandmarks.FriendHome(place);
                Assert.IsTrue(a.Landmarks[friend].FriendHome, name);
                StringAssert.Contains(WalkPlaces.Def(place).Friend, a.Landmarks[friend].Name, name + ": nhà của bạn nhỏ nơi này");
            }
        }

        [Test]
        public void Map_LakeHasBridge_ShortcutAcross_CannotFallOff()
        {
            WalkMap m = WalkMap.For(2);
            Assert.GreaterOrEqual(m.Bridges.Count, 2, "Hồ Sương: cầu qua hồ + bến thuyền");
            WalkBridge bridge = m.Bridges[0];
            float mx = (bridge.X0 + bridge.X1) * 0.5f, my = (bridge.Y0 + bridge.Y1) * 0.5f;
            Assert.IsTrue(m.InWater(mx, my), "giữa cầu là mặt hồ");
            Assert.IsTrue(m.Walkable(mx, my), "nhưng đi trên cầu được");
            List<float> p = m.FindPath(bridge.X0, bridge.Y0, bridge.X1, bridge.Y1);
            Assert.IsNotNull(p);
            float straight = Dist(bridge.X0, bridge.Y0, bridge.X1, bridge.Y1);
            Assert.Less(PathLength(bridge.X0, bridge.Y0, p), straight * 1.3f, "đi tắt qua cầu, không phải vòng quanh hồ");
            List<float> toBridge = m.FindPath(m.StartX, m.StartY, mx, my);
            Assert.IsNotNull(toBridge, "từ chỗ xuất phát đi tới giữa cầu được");
            for (int i = 0; i + 1 < toBridge.Count; i += 2)
                Assert.IsTrue(!m.InWater(toBridge[i], toBridge[i + 1]) || m.BridgeAt(toBridge[i], toBridge[i + 1]) >= 0, "không lội qua nước");

            // đứng giữa cầu bước ngang ra mép: vẫn ở trên cầu, không rơi xuống hồ
            float x = mx, y = my, sx = -(bridge.Y1 - bridge.Y0) / straight, sy = (bridge.X1 - bridge.X0) / straight;
            for (int i = 0; i < 40; i++)
            {
                x += sx * 0.1f;
                y += sy * 0.1f;
                m.Collide(ref x, ref y, WalkMap.PetRadius, true);
            }
            Assert.GreaterOrEqual(m.BridgeAt(x, y), 0, "bước ra mép cầu: bị giữ lại trên cầu");

            // chạm xuống mặt hồ: bé đi tới bờ gần đó (hoặc không đi), không bao giờ lội xuống nước
            WalkWater lake = m.Waters[0];
            for (int k = 0; k < 12; k++)
            {
                float a = k * 0.52f, tx = lake.X + (float)Math.Cos(a) * 6f, ty = lake.Y + (float)Math.Sin(a) * 6f;
                List<float> q = m.FindPath(m.StartX, m.StartY, tx, ty);
                if (q == null) continue;
                float ex = q[q.Count - 2], ey = q[q.Count - 1];
                Assert.IsTrue(!m.InWater(ex, ey) || m.BridgeAt(ex, ey) >= 0, "chạm mặt hồ: dừng trên bờ / trên cầu");
            }
        }

        [Test]
        public void Drive_ForwardTurnBack_AndBumpAtEdge()
        {
            var cfg = new WalkConfig { StartItems = 0, Butterflies = 0, FriendChance = 0f, SpawnEvery = 999f };
            var sim = new WalkSimulation(0, 1, cfg);
            float y0 = sim.PetY;
            for (int i = 0; i < 30; i++)
            {
                sim.SetDrive(1f, 0f);
                sim.Step();
            }
            Assert.AreEqual(cfg.MoveSpeed, sim.PetY - y0, 0.25f, "kéo lên 1 giây: đi thẳng ~3 m về phía Bắc");
            float x1 = sim.PetX, y1 = sim.PetY;
            for (int i = 0; i < 45; i++)
            {
                sim.SetDrive(0f, 1f);
                sim.Step();
            }
            Assert.Less(Dist(x1, y1, sim.PetX, sim.PetY), 0.05f, "kéo ngang: xoay tại chỗ");
            Assert.AreEqual(Math.PI * 0.5 + Math.PI * 0.5, Math.Abs(sim.Yaw), 0.2, "1,5 giây × 120°/giây = quay đầu về phía Nam");
            var kinds = new List<WalkEventKind>();
            for (int i = 0; i < 30 * 4; i++)   // đi thẳng về phía Nam: đụng mép khu đất
            {
                sim.SetDrive(1f, 0f);
                sim.Step();
                foreach (WalkEvent e in sim.Events) kinds.Add(e.Kind);
            }
            CollectionAssert.Contains(kinds, WalkEventKind.Bump, "đi đụng mép: có phản hồi đụng");
            Assert.AreEqual(-sim.Map.Half + WalkMap.PetRadius, sim.PetY, 0.05f);
            float y2 = sim.PetY;
            for (int i = 0; i < 30; i++)
            {
                sim.SetDrive(-1f, 0f);
                sim.Step();
            }
            Assert.AreEqual(cfg.MoveSpeed * cfg.BackSpeed, sim.PetY - y2, 0.25f, "kéo xuống: lùi chậm");
            sim.SetDrive(0f, 0f);
            sim.Step();
            Assert.IsFalse(sim.Moving, "thả tay: đứng lại");
        }

        [Test]
        public void GoTo_Tap_WalksAroundTrees_UnreachableRefused()
        {
            var cfg = new WalkConfig { StartItems = 0, Butterflies = 0, FriendChance = 0f, SpawnEvery = 999f, Duration = 9999f };
            var sim = new WalkSimulation(1, 2, cfg);   // Rừng Nấm: rậm nhất
            WalkMap m = sim.Map;
            var rng = new SeededRandom(5);
            int reached = 0;
            for (int k = 0; k < 6; k++)
            {
                float tx, ty;
                do
                {
                    tx = (float)(rng.NextDouble() * 2 - 1) * (m.Half - 2f);
                    ty = (float)(rng.NextDouble() * 2 - 1) * (m.Half - 2f);
                } while (!m.Walkable(tx, ty) || !m.Reachable(tx, ty) || Dist(tx, ty, sim.PetX, sim.PetY) < 10f);
                Assert.IsTrue(sim.GoTo(tx, ty), "chạm chỗ đứng được: bé tự đi");
                bool arrived = false;
                for (int i = 0; i < 30 * 60 && sim.AutoWalking; i++)
                {
                    sim.Step();
                    foreach (WalkEvent e in sim.Events) arrived |= e.Kind == WalkEventKind.Arrived;
                }
                Assert.IsTrue(arrived, "lần " + k + ": tới nơi");
                Assert.Less(Dist(sim.PetX, sim.PetY, tx, ty), 0.6f, "lần " + k + ": đứng đúng chỗ đã chạm");
                reached++;
            }
            Assert.AreEqual(6, reached);
            Assert.IsFalse(sim.GoTo(m.Half + 40f, 0f) && Dist(sim.PetX, sim.PetY, m.Half + 40f, 0f) < 1f, "chạm ngoài bản đồ: không ra khỏi khu đất");
            sim.SetDrive(1f, 0f);
            Assert.IsFalse(sim.AutoWalking, "kéo cần điều khiển: thôi tự đi");
        }

        [Test]
        public void Fog_RevealsAsYouWalk_SavedMergedNeverShrinks()
        {
            WalkSession s1 = _walks.Start(0, 11);
            Assert.AreEqual(0f, s1.Sim.ExploredBefore01, "lần đầu tới: chưa khám phá gì");
            Assert.Greater(s1.Sim.Explored01, 0f, "đứng ở chỗ xuất phát đã thấy quanh mình");
            WalkResult r1 = Walk(s1);
            Assert.Greater(r1.ExploredAfter, 0.12f, "đi 1 lượt: khám phá kha khá");
            Assert.AreEqual(r1.ExploredAfter, _walks.Explored01(0), 1e-4f, "lưu lại % khám phá");
            StringAssert.Contains("Khám phá Đồi Cỏ Gió: ", r1.Lines()[0]);

            _f.Pets.SetNeedForDebug(NeedType.Energy, 100f);
            WalkSession s2 = _walks.Start(0, 12);
            Assert.AreEqual(r1.ExploredAfter, s2.Sim.ExploredBefore01, 1e-4f, "lần sau tới: bản đồ đã mở vẫn còn");
            for (int i = 0; i < 30; i++) s2.Update(s2.Sim.Config.TickSeconds);
            WalkResult r2 = s2.Finish();   // về ngay, gần như không đi
            Assert.GreaterOrEqual(r2.ExploredAfter, r1.ExploredAfter, "không bao giờ mất phần đã khám phá");
            Assert.AreEqual(r2.ExploredAfter, _walks.Explored01(0), 1e-4f);
            Assert.AreEqual(0f, _walks.Explored01(1), "nơi khác chưa đi");

            WalkFog fog = _walks.Fog(0);
            var copy = new WalkFog(fog.Map, fog.Save());
            Assert.AreEqual(fog.Revealed, copy.Revealed, "lưu / đọc lại sương mù");
            Assert.AreEqual(0, new WalkFog(fog.Map, "đây-không-phải-base64").Revealed, "chuỗi hỏng: coi như chưa đi");
        }

        [Test]
        public void Landmarks_FoundOnce_CoinsMemoryAndEvent()
        {
            var events = new List<WalkDone>();
            _f.Bus.Subscribe<WalkDone>(e => events.Add(e));
            WalkSession s = _walks.Start(0, 31);
            var seen = new List<int>();
            var bot = new WalkBot(1f, 4);
            while (!s.Finished)
            {
                bot.Act(s.Sim);
                s.Sim.Step();
                foreach (WalkEvent e in s.Sim.Events)
                    if (e.Kind == WalkEventKind.Landmark) seen.Add(e.Value);
                if (s.Sim.Done) s.Finish();
            }
            WalkResult r = s.Result;
            Assert.Greater(r.Landmarks.Count, 1, "bot đi tìm điểm mốc: lần đầu tìm được vài cái");
            CollectionAssert.AreEqual(seen, r.Landmarks);
            Assert.AreEqual(r.Landmarks.Count * _walks.Config.LandmarkReward(0), r.LandmarkCoins);
            Assert.AreEqual(r.Landmarks.Count, _walks.LandmarksFound(0));
            Assert.AreEqual(r.Landmarks.Count, r.LandmarksFound);
            foreach (int i in r.Landmarks) Assert.IsTrue(_walks.LandmarkFound(0, i));
            int memories = _f.Pets.Bond.Memories.FindAll(m => m.Kind == MemoryKind.NewLandmark).Count;
            Assert.AreEqual(r.Landmarks.Count, memories, "mỗi điểm mốc mới 1 kỷ niệm");
            StringAssert.Contains("Đồi Cỏ Gió", MemoryLog.Text(_f.Pets.Bond.Memories.Find(m => m.Kind == MemoryKind.NewLandmark), "Kem"));
            Assert.AreEqual(r.Landmarks.Count, events[0].Landmarks);
            Assert.IsTrue(r.Lines().Exists(l => l.StartsWith("Tìm thấy: ")));

            _f.Pets.SetNeedForDebug(NeedType.Energy, 100f);
            WalkResult again = Walk(_walks.Start(0, 32));
            foreach (int i in again.Landmarks) CollectionAssert.DoesNotContain(r.Landmarks, i, "đã tìm thấy rồi thì không thưởng lại");
            Assert.AreEqual(r.Landmarks.Count + again.Landmarks.Count, _walks.LandmarksFound(0));
            Assert.AreEqual(r.Landmarks.Count + again.Landmarks.Count, _f.Pets.Bond.Memories.FindAll(m => m.Kind == MemoryKind.NewLandmark).Count);
        }

        [Test]
        public void Milestones_PaidOnce_ExploreAllMemory()
        {
            // bản đồ đã mở gần hết, chỉ còn quanh chỗ xuất phát: vừa bước vào là đủ 100%
            WalkMap m = WalkMap.For(0);
            var fog = new WalkFog(m);
            for (int f = 0; f < m.FogN * m.FogN; f++)
                if (Dist(m.FogX(f), m.FogY(f), m.StartX, m.StartY) > 5f) fog.Reveal(m.FogX(f), m.FogY(f), 0.1f);
            Assert.Less(fog.Explored01, 1f);
            _f.Pets.Walk.Explored.Add(fog.Save());

            WalkSession s = _walks.Start(0, 3);
            Assert.AreEqual(1f, s.Sim.Explored01, 1e-4f, "đứng ở chỗ xuất phát là xua hết sương");
            var kinds = new List<WalkEventKind>();
            for (int i = 0; i < 30; i++)
            {
                s.Sim.SetDrive(1f, 0f);
                s.Sim.Step();
                foreach (WalkEvent e in s.Sim.Events) kinds.Add(e.Kind);
            }
            WalkResult r = s.Finish();
            CollectionAssert.AreEqual(new[] { 0, 1, 2, 3 }, r.Milestones, "4 mốc 25% / 50% / 75% / hết");
            Assert.AreEqual(4, kinds.FindAll(k => k == WalkEventKind.Milestone).Count);
            Assert.AreEqual(10 + 15 + 20 + 40, r.MilestoneCoins);
            Assert.AreEqual(4, _walks.MilestonesDone(0));
            Assert.IsTrue(_f.Pets.Bond.Memories.Exists(e => e.Kind == MemoryKind.Explored && e.Value == 0), "kỷ niệm: khám phá hết Đồi Cỏ Gió");
            Assert.IsTrue(r.Lines().Exists(l => l.StartsWith("Khám phá hết Đồi Cỏ Gió")));

            _f.Pets.SetNeedForDebug(NeedType.Energy, 100f);
            WalkResult again = Walk(_walks.Start(0, 4));
            Assert.AreEqual(0, again.Milestones.Count, "mốc đã thưởng: không thưởng lại");
            Assert.AreEqual(0, again.MilestoneCoins);
            Assert.AreEqual(1, _f.Pets.Bond.Memories.FindAll(e => e.Kind == MemoryKind.Explored).Count);
        }

        [Test]
        public void Hint_NearestUnknownLandmark_BearingFollowsFacing()
        {
            var cfg = new WalkConfig { StartItems = 0, Butterflies = 0, FriendChance = 0f, SpawnEvery = 999f };
            var sim = new WalkSimulation(3, 1, cfg);
            int i = sim.NearestUnknown(200f, out float dist, out float bearing);
            Assert.GreaterOrEqual(i, 0);
            Assert.Greater(dist, 5f);
            WalkLandmark lm = sim.Map.Landmarks[i];
            for (int k = 0; k < 30; k++)   // quay mặt về phía điểm mốc
            {
                sim.SetMove(lm.X - sim.PetX, lm.Y - sim.PetY);
                sim.Step();
            }
            sim.NearestUnknown(200f, out _, out bearing);
            Assert.Less(Math.Abs(bearing), 0.2f, "đang nhìn thẳng về phía điểm mốc");
            Assert.Less(Math.Abs(sim.BearingTo(lm.X, lm.Y)), 0.2f);
            Assert.AreEqual(-1, sim.NearestUnknown(0.5f, out _, out _), "ngoài tầm: không gợi ý");
        }

        [Test]
        public void Diary_MentionsLandmarksFoundToday()
        {
            var d = new DiaryDay { Day = "2026-11-30", Walks = 1 };
            d.Places.Add(0);
            d.Landmarks.Add("Cối xay gió");
            d.Landmarks.Add("Cây sồi già");
            StringAssert.Contains("Hai bạn đi dạo ở Đồi Cỏ Gió, tìm thấy Cối xay gió và Cây sồi già.", DiaryService.Compose(d, "Kem", Personality.Calm, "Nắng đẹp"));

            var diary = new DiaryService(_f.Pets, _f.Time, _f.Bus, utc => utc);
            WalkResult r = Walk(_walks.Start(0, 31));
            Assert.Greater(r.Landmarks.Count, 0);
            DiaryEntry page = diary.WriteNowForDebug();
            StringAssert.Contains(WalkLandmarks.Def(0, r.Landmarks[0]).Name, page.Text, "nhật ký hôm đó kể điểm mốc bé tìm thấy");
            StringAssert.DoesNotContain(" ở Đồi Cỏ Gió, tìm thấy", page.Text.Replace("đi dạo ở Đồi Cỏ Gió", ""), "chỉ ghi tên điểm mốc, không lặp tên nơi");
            diary.Dispose();
        }

        [Test]
        public void OldSave_WithoutMapFields_LoadsAndGrows()
        {
            var ser = new NewtonsoftSerializer();
            WalkData old = ser.Deserialize<WalkData>("{\"Flowers\":[2,1],\"Places\":[3],\"Total\":3}");
            Assert.IsNotNull(old.Explored);
            Assert.IsNotNull(old.Landmarks);
            Assert.IsNotNull(old.Milestones);
            Assert.AreEqual(0, old.Explored.Count);

            _f.Pets.Walk.Explored.Clear();
            _f.Pets.Walk.Landmarks.Clear();
            _f.Pets.Walk.Milestones.Clear();
            WalkResult r = Walk(_walks.Start(0, 8), 0.6f);
            Assert.AreEqual(1, _f.Pets.Walk.Explored.Count, "file cũ: tự nới chỗ lưu bản đồ");
            Assert.AreEqual(1, _f.Pets.Walk.Landmarks.Count);
            Assert.AreEqual(1, _f.Pets.Walk.Milestones.Count);
            Assert.AreEqual(r.ExploredAfter, _walks.Explored01(0), 1e-4f);
        }

        [Test]
        public void Bot_FirstWalks_ExploreFindCoins_InRange()
        {
            int runs = 24;
            float found = 0f, coins = 0f, landmarks = 0f, explored = 0f, meters = 0f;
            int friends = 0;
            for (int s = 0; s < runs; s++)
            {
                var sim = new WalkSimulation(s % WalkPlaces.Count, (ulong)(200 + s));
                WalkBot.Play(sim, new WalkBot(0.6f, (ulong)s));
                found += sim.Loot.Found;
                coins += sim.Loot.Coins - sim.Loot.LandmarkCoins - sim.Loot.MilestoneCoins;
                landmarks += sim.Loot.Landmarks.Count;
                explored += sim.Explored01;
                meters += sim.Meters;
                if (sim.Loot.FriendMet) friends++;
            }
            TestContext.WriteLine($"lượt đầu trung bình: {found / runs:0.0} món · {coins / runs:0.0} Coin (không tính khám phá) · " +
                                  $"{landmarks / runs:0.0} điểm mốc · khám phá {explored / runs * 100f:0}% · {meters / runs:0} m · gặp bạn {friends}/{runs}");
            Assert.That(found / runs, Is.InRange(14f, 40f));
            Assert.That(coins / runs, Is.InRange(12f, 32f), "đi dạo ra Coin vừa phải");
            Assert.That(landmarks / runs, Is.InRange(2f, 6f), "lượt đầu tìm được vài điểm mốc, chưa hết");
            Assert.That(explored / runs, Is.InRange(0.15f, 0.7f), "1 lượt chưa khám phá hết: phải quay lại");
            Assert.That(friends, Is.InRange(runs / 3, runs), "bạn nhỏ hay ở nhà, đi ngang là gặp");
        }
    }
}
