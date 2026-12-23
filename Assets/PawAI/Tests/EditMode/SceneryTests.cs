using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using PawAI.Garden;
using PawAI.Garden.Scenery;

namespace PawAI.Tests
{
    /// <summary>
    /// Phase 21.6: bản bố trí cảnh vật vườn (đặt theo địa hình, tránh lối mòn / chỗ đặt đồ / nước, tất định) + danh mục ô model ngoài
    /// (mọi món có ô, cỡ chuẩn khớp bản dựng bằng code, tự soát cỡ / tam giác, tự chỉnh gốc model AI xuất lệch, chọn kiểu tất định).
    /// </summary>
    public class SceneryTests
    {
        private static GardenTerrain _terrain;
        private static SceneryPlan _plan;

        /// <summary>Dựng 1 lần cho cả bộ test (dựng cây tốn thời gian).</summary>
        private static SceneryPlan Plan()
        {
            if (_plan != null) return _plan;
            _terrain = new GardenTerrain(GardenLayout.CreateDefault());
            _plan = SceneryPlan.Build(_terrain);
            return _plan;
        }

        private static Vector2 XZ(Vector3 p) => new Vector2(p.X, p.Z);

        private static void Bounds(MeshData m, out Vector3 min, out Vector3 max)
        {
            min = new Vector3(float.MaxValue);
            max = new Vector3(float.MinValue);
            foreach (Vector3 q in m.Pos)
            {
                min = Vector3.Min(min, q);
                max = Vector3.Max(max, q);
            }
        }

        /// <summary>Lưới bản dựng bằng code của món chuẩn (đúng như Tools/GardenPreview --slots xuất khuôn FBX).</summary>
        private static MeshData CodeMesh(SceneryItem std)
        {
            if (std.Kind == PropKind.Tree) return TreeGen.Build(std.Tree, std.Seed, 1f).Mesh;
            if (std.Kind == PropKind.House) return StructureGen.Cottage(std.Seed).Mesh;
            return SceneryMeshes.For(std);
        }

        // ------------------------------------------------------------------ cầu gỗ + đồ cảnh cố định (22/12)

        [Test]
        public void Dressing_NothingGrowsInside_BridgeStaysClear()
        {
            SceneryPlan p = Plan();
            foreach (SceneryItem it in p.Items)
            {
                if (!it.Inside || it.Kind == PropKind.FenceRails) continue;
                Vector2 q = XZ(it.Pos);
                foreach (DressingSpot d in GardenSpots.Dressing) Assert.IsFalse(d.Contains(q), it.Slot + " mọc trong " + d.Slot + " ở " + it.Pos);
                if (it.Kind != PropKind.House) Assert.IsFalse(GardenTerrain.OnBridge(q), it.Slot + " đội ván cầu ở " + it.Pos);
                if (it.Block > 0f) Assert.IsFalse(GardenTerrain.OnBridge(q, it.Block * 0.8f), it.Slot + " chắn cầu ở " + it.Pos);
            }
            Assert.AreEqual(SceneryPlan.HideBushCount, p.HideBushes.Count, "đủ bụi cho bé trốn");
        }

        [Test]
        public void DressingPlants_ClimbTheirFrames_AndStayLight()
        {
            // cây leo dựng bằng code phải ôm đúng khung model (vòm 2,1 × 2,9 m, cối xay 2,2 × 3,7 m)
            foreach ((string slot, MeshData m, int budget) in new[]
            {
                ("Decor_FlowerArch", DressingGen.ArchRoses(5), 3500), ("Decor_Windmill", DressingGen.MillIvy(5), 1800), ("Garden_Pots", DressingGen.PotPlants(5), 900),
            })
            {
                Assert.IsFalse(m.IsEmpty, slot);
                Assert.LessOrEqual(m.TriangleCount, budget, slot);
                Bounds(m, out Vector3 min, out Vector3 max);
                Vector3 size = PawAI.Core.PropCatalog.Get(slot).Size;
                Assert.Greater(min.Y, -0.3f, slot + " (gốc cắm xuống đất)");
                Assert.Less(max.Y, size.Y + 0.75f, slot);
                Assert.Less(Math.Max(Math.Abs(min.X), Math.Abs(max.X)), size.X * 0.5f + 0.45f, slot);
                Assert.Less(Math.Max(Math.Abs(min.Z), Math.Abs(max.Z)), size.Z * 0.5f + 0.45f, slot);
            }
        }

        [Test]
        public void ArchRoses_GrowFromTheRealGround_OnTheLakeSide()
        {
            // chân phải của vòm đứng trên bờ hồ thấp hơn: gốc hồng + khóm hoa mọc từ mặt đất ở đó, phía trái giữ nguyên
            MeshData flat = DressingGen.ArchRoses(3), shore = DressingGen.ArchRoses(3, (x, z) => x > 0f ? -0.14f : 0f);
            float Low(MeshData m, bool right)
            {
                float y = 9f;
                foreach (Vector3 p in m.Pos)
                    if (p.X > 0.6f == right && Math.Abs(p.X) > 0.6f) y = Math.Min(y, p.Y);
                return y;
            }
            Assert.AreEqual(Low(flat, false), Low(shore, false), 1e-4f, "bên trái không đổi");
            Assert.Less(Low(shore, true), -0.15f, "bên phải chạm tới đất thấp");
            Assert.Greater(Low(shore, true), -0.35f);
            Assert.LessOrEqual(shore.TriangleCount, 3500);
        }

        [Test]
        public void BridgeCollider_MatchesTheDeckHeight()
        {
            MeshData m = DressingGen.BridgeCollider();
            int top = 0;
            for (int i = 0; i < m.Pos.Count; i++)
            {
                if (i % 4 >= 2) continue;   // mỗi hàng 4 đỉnh: 2 trên, 2 dưới
                top++;
                Assert.AreEqual(GardenSpots.BridgeDeck(m.Pos[i].X), m.Pos[i].Y, 0.03f, "ván ở x = " + m.Pos[i].X);
            }
            Assert.Greater(top, 8);
        }

        // ------------------------------------------------------------------ bản bố trí

        [Test]
        public void Plan_IsDeterministic()
        {
            SceneryPlan a = Plan();
            SceneryPlan b = SceneryPlan.Build(new GardenTerrain(GardenLayout.CreateDefault()));
            Assert.AreEqual(a.Items.Count, b.Items.Count);
            for (int i = 0; i < a.Items.Count; i++)
            {
                SceneryItem x = a.Items[i], y = b.Items[i];
                Assert.AreEqual(x.Slot, y.Slot, "món " + i);
                Assert.AreEqual(x.Seed, y.Seed, "món " + i);
                Assert.AreEqual(x.Pos, y.Pos, "món " + i + " " + x.Slot);
                Assert.AreEqual(x.Yaw, y.Yaw, "món " + i + " " + x.Slot);
                Assert.AreEqual(x.Scale, y.Scale, "món " + i + " " + x.Slot);
            }
        }

        [Test]
        public void Plan_HasEveryKindOfScenery()
        {
            SceneryPlan p = Plan();
            foreach (PropKind k in Enum.GetValues(typeof(PropKind)))
                if (k != PropKind.Custom) Assert.Greater(p.Count(k), 0, "thiếu " + k);
            Assert.AreEqual(1, p.Count(PropKind.House));
            Assert.AreEqual(2, p.Count(PropKind.GatePost), "cổng Thám hiểm có 2 cột");
            Assert.GreaterOrEqual(p.Count(PropKind.FarTree), 150, "rừng ngoài rào đủ dày");
        }

        [Test]
        public void Plan_EverythingSitsOnTheTerrain()
        {
            SceneryPlan p = Plan();
            GardenTerrain t = p.Terrain;
            foreach (SceneryItem it in p.Items)
            {
                if (it.Kind == PropKind.LilyPad || it.Kind == PropKind.Lotus)
                {
                    Assert.AreEqual(t.Pond.Level, it.Pos.Y, 1e-4f, it.Slot + " nổi đúng mặt nước");
                    Assert.Greater(t.Pond.Depth(XZ(it.Pos)), 0.1f, it.Slot + " ở chỗ nước sâu");
                    continue;
                }
                float ground = t.HeightAt(XZ(it.Pos));
                Assert.That(it.Pos.Y, Is.InRange(ground - 0.5f, ground + 0.01f), it.Slot + " ở " + it.Pos + " (đất " + ground + ")");
            }
        }

        [Test]
        public void Plan_LandPlantsAreDry_PondPlantsAtTheWater()
        {
            SceneryPlan p = Plan();
            GardenTerrain t = p.Terrain;
            foreach (SceneryItem it in p.Items)
            {
                Vector2 q = XZ(it.Pos);
                switch (it.Kind)
                {
                    case PropKind.Tree:
                    case PropKind.Bush:
                    case PropKind.Flower:
                    case PropKind.Mushroom:
                    case PropKind.House:
                    case PropKind.FencePost:
                    case PropKind.GatePost:
                    case PropKind.SteppingStone:
                        Assert.IsFalse(t.WaterSurface(q, out _), it.Slot + " ở " + it.Pos + " không được nằm dưới nước");
                        break;
                    case PropKind.Reeds:
                        float shore = t.Pond.ShoreRadius((float)Math.Atan2(q.Y - t.Pond.Center.Y, q.X - t.Pond.Center.X));
                        Assert.Less(Math.Abs(Vector2.Distance(q, t.Pond.Center) - shore), 1.2f, "lau sậy mọc sát mép hồ");
                        break;
                }
            }
        }

        [Test]
        public void Plan_ObstaclesKeepPathsPadsAndBeachClear()
        {
            SceneryPlan p = Plan();
            GardenTerrain t = p.Terrain;
            Vector2 beach = t.Pond.BeachPoint(0.35f);   // chỗ bé lội xuống tắm
            foreach (SceneryItem it in p.Items)
            {
                if (it.Block <= 0f || it.Kind == PropKind.House) continue;
                Vector2 q = XZ(it.Pos);
                if (it.Kind != PropKind.GatePost)   // cột cổng đứng 2 bên lối mòn
                    foreach (List<Vector2> path in t.Paths)
                        Assert.Greater(TerrainMath.PolylineDistance(path, q, out _), it.Block + 0.2f, it.Slot + " ở " + it.Pos + " chắn lối mòn");
                bool fence = it.Kind == PropKind.FencePost || it.Kind == PropKind.GatePost;   // rào chạy theo biên vườn (cổng sân đấu đứng sát rào sau)
                bool layoutTree = it.Kind == PropKind.Tree;   // cây trong vườn đặt tay theo bố cục (vd anh đào đứng sau bia mộ): thân ngoài lõi chỗ phẳng là được
                if (!fence)
                    foreach (TerrainPad pad in t.Pads)
                        Assert.Greater(Vector2.Distance(q, pad.Center), pad.Radius * 0.8f + (layoutTree ? 0f : it.Block), it.Slot + " ở " + it.Pos + " đè chỗ " + pad.Name);
                Assert.Greater(Vector2.Distance(q, beach), 1f + it.Block, it.Slot + " chắn bãi tắm");
                // chỗ bé đứng dùng từng khu (trước chòi ăn, bãi tắm, trước bia mộ...) không bị vật cản chặn
                foreach (GardenZone z in t.Layout.Zones)
                    Assert.Greater(Vector2.Distance(q, z.UsePoint), it.Block + 0.45f, it.Slot + " ở " + it.Pos + " chặn chỗ đứng của khu " + z.Type);
            }
        }

        [Test]
        public void Plan_InsideTrees_HaveSpotsForHabits()
        {
            SceneryPlan p = Plan();
            int inside = 0;
            foreach (SceneryItem it in p.Of(PropKind.Tree))
            {
                if (!it.Inside) continue;
                inside++;
                TreeSpot spot = p.Trees.Find(s => s.Base == it.Pos);
                Assert.IsNotNull(spot, "cây " + it.Slot + " ở " + it.Pos + " thiếu chỗ tập tính");
                Assert.AreEqual(it.Tree, spot.Kind);
                Assert.Greater(spot.Height, 2f);
                Assert.Greater(spot.CanopyRadius, 0.5f);
                Assert.IsTrue(spot.Perches.Exists(c => c.Y - it.Pos.Y >= 1f && c.Y - it.Pos.Y <= 3.6f), "cây " + it.Slot + " có cành cho chim đậu");
            }
            Assert.AreEqual(SceneryPlan.InsideTreeLayout.Count, inside);
            Assert.AreEqual(inside, p.Trees.Count);
        }

        // ------------------------------------------------------------------ ngoài hàng rào (23/12)

        [Test]
        public void Outside_FrontStaysOpen_TreesGrowInWoods()
        {
            SceneryPlan p = Plan();
            GardenLayout l = p.Terrain.Layout;
            int nearTrees = 0;
            foreach (SceneryItem it in p.Items)
            {
                if (it.Inside || (it.Kind != PropKind.Tree && it.Kind != PropKind.FarTree)) continue;
                Vector2 q = XZ(it.Pos);
                Assert.IsFalse(q.Y < l.Min.Y && q.Y > l.Min.Y - 30f && Math.Abs(q.X) < 16f, it.Slot + " ở " + it.Pos + " chắn camera phía trước vườn");
                Assert.IsFalse(l.Contains(q, -1.5f), it.Slot + " ở " + it.Pos + " sát rào quá, tán đè vào vườn");
                Assert.Greater(p.Terrain.TrailDistance(q), 0.9f, it.Slot + " ở " + it.Pos + " mọc giữa đường mòn");
                if (it.Kind == PropKind.FarTree) Assert.Greater(p.Terrain.Woods(q.X, q.Y), 0.05f, "cây xa ở " + it.Pos + " đứng lẻ giữa đồng cỏ");
                if (l.Contains(q, -14f)) nearTrees++;
            }
            Assert.GreaterOrEqual(nearTrees, 40, "quanh vườn có đủ lùm cây");
        }

        [Test]
        public void Outside_FlowersGrowInDrifts_NotScattered()
        {
            SceneryPlan p = Plan();
            var spots = new List<Vector2>();
            foreach (SceneryItem it in p.Of(PropKind.Clump))
                if (!it.Inside && (it.Clump == ClumpKind.Meadow || it.Clump == ClumpKind.Lavender)) spots.Add(XZ(it.Pos));
            Assert.That(spots.Count, Is.InRange(80, 420), "số khóm hoa ngoài rào (nhiều quá thì nặng máy)");
            float sum = 0f;
            foreach (Vector2 a in spots)
            {
                float best = float.MaxValue;
                foreach (Vector2 b in spots) if (a != b) best = Math.Min(best, Vector2.Distance(a, b));
                sum += best;
            }
            // rải đều trên ~2.200 m² quanh rào thì khóm gần nhất cách trung bình 0,5·√(S/n); mọc thành dải thì gần hơn hẳn
            float even = 0.5f * (float)Math.Sqrt(2200.0 / spots.Count);
            Assert.Less(sum / spots.Count, even * 0.62f, "hoa dại phải mọc thành dải, không rải đều");
        }

        // ------------------------------------------------------------------ danh mục ô model ngoài

        [Test]
        public void Catalog_NamesUnique_AndEveryPlanItemHasItsSlot()
        {
            var names = new HashSet<string>();
            foreach (SlotInfo s in SceneryCatalog.Slots)
            {
                Assert.IsTrue(names.Add(s.Name), "trùng tên ô " + s.Name);
                Assert.AreSame(s, SceneryCatalog.Get(s.Name));
                Assert.IsFalse(string.IsNullOrEmpty(s.Title), s.Name);
                Assert.IsFalse(string.IsNullOrEmpty(s.ScaleRule), s.Name);
                Assert.Greater(s.TriBudget, 0, s.Name);
                Assert.Greater(s.Size.X, 0.02f, s.Name);
                Assert.Greater(s.Size.Z, 0.02f, s.Name);
                Assert.LessOrEqual(s.Min.Y, 0.3f, s.Name + ": đáy model phải sát gốc (mặt đất)");
            }
            Assert.IsNull(SceneryCatalog.Get("Tree_Banana"));
            Assert.IsNull(SceneryCatalog.Get(null));

            foreach (SceneryItem it in Plan().Items)
            {
                SlotInfo s = SceneryCatalog.Get(it.Slot);
                Assert.IsNotNull(s, "món " + it.Kind + " dùng ô lạ " + it.Slot);
                Assert.AreEqual(s.Kind, it.Kind, it.Slot);
            }
        }

        [Test]
        public void Catalog_EverySlotIsUsed_StandardItemAtScaleOne()
        {
            SceneryPlan p = Plan();
            foreach (SlotInfo s in SceneryCatalog.Slots)
            {
                Assert.IsTrue(p.Items.Exists(it => it.Slot == s.Name), "ô " + s.Name + " không món nào dùng");
                SceneryItem std = SceneryCatalog.Standard(p, s.Name);
                Assert.IsNotNull(std, s.Name);
                Assert.AreEqual(s.Name, std.Slot);
                Assert.AreEqual(Vector3.Zero, std.Pos);
                Assert.AreEqual(0f, std.Yaw);
                Assert.AreEqual(1f, SceneryCatalog.ModelScale(std), 1e-4f, s.Name + ": món chuẩn phải ở tỉ lệ 1");
            }
            Assert.IsNull(SceneryCatalog.Standard(p, "Tree_Banana"));
        }

        [Test]
        public void Catalog_SizesMatchTheCodeBuiltTemplates()
        {
            // khuôn FBX xuất từ bản code: danh mục ghi sai cỡ thì model ngoài làm theo khuôn sẽ bị báo lệch / chỉnh gốc oan
            SceneryPlan p = Plan();
            foreach (SlotInfo s in SceneryCatalog.Slots)
            {
                SceneryItem std = SceneryCatalog.Standard(p, s.Name);
                MeshData m = CodeMesh(std);
                Assert.IsFalse(m.IsEmpty, s.Name);
                Bounds(m, out Vector3 min, out Vector3 max);
                Vector3 size = max - min;
                for (int a = 0; a < 3; a++)
                {
                    float tol = Math.Max(0.06f, 0.08f * Comp(s.Size, a));
                    Assert.AreEqual(Comp(s.Min, a), Comp(min, a), tol, s.Name + " min trục " + "XYZ"[a]);
                    Assert.AreEqual(Comp(s.Max, a), Comp(max, a), tol, s.Name + " max trục " + "XYZ"[a]);
                    Assert.AreEqual(Comp(s.Size, a), Comp(size, a), tol, s.Name + " cỡ trục " + "XYZ"[a]);
                }
                // bản code nằm trong ngân sách mình đặt ra cho model ngoài
                Assert.LessOrEqual(m.TriangleCount, s.TriBudget, s.Name);
                // model ngoài làm đúng khuôn → đạt, không bị chỉnh gì
                ModelCheck c = SceneryCatalog.Check(s, min, max, m.TriangleCount);
                Assert.IsTrue(c.SizeOk && c.TrisOk, s.Name);
                Assert.IsFalse(c.Fixed, s.Name + " bản khuôn bị chỉnh gốc oan: " + c.Offset + " ×" + c.ScaleX);
            }
        }

        private static float Comp(Vector3 v, int a) => a == 0 ? v.X : a == 1 ? v.Y : v.Z;

        [Test]
        public void Catalog_ModelScale_FollowsThePlacement()
        {
            var rock = new SceneryItem { Kind = PropKind.Rock, Slot = "Rock_Large", Size = new Vector3(1.5f, 0.9f, 1.2f) };
            Assert.AreEqual(1.5f, SceneryCatalog.ModelScale(rock), 1e-4f, "đá lớn rộng 1,5 m = 1,5 lần đá chuẩn 1 m");
            var pebble = new SceneryItem { Kind = PropKind.Rock, Slot = "Rock_Small", Size = new Vector3(0.15f, 0.1f, 0.3f) };
            Assert.AreEqual(1f, SceneryCatalog.ModelScale(pebble), 1e-4f, "đá nhỏ theo cạnh ngang dài nhất (0,3 m)");
            Assert.AreEqual(1.6f, SceneryCatalog.ModelScale(new SceneryItem { Kind = PropKind.Bush, Scale = 0.8f }), 1e-4f);
            Assert.AreEqual(1f, SceneryCatalog.ModelScale(new SceneryItem { Kind = PropKind.SteppingStone, Scale = SceneryCatalog.StepStoneScale }), 1e-4f);
            Assert.AreEqual(1.5f, SceneryCatalog.ModelScale(new SceneryItem { Kind = PropKind.LilyPad, Scale = 0.3f }), 1e-4f);
            Assert.AreEqual(1.2f, SceneryCatalog.ModelScale(new SceneryItem { Kind = PropKind.Tree, Scale = 1.2f }), 1e-4f);
            Assert.AreEqual(1f, SceneryCatalog.ModelScale(new SceneryItem { Kind = PropKind.FencePost, Scale = 3f }), "cột rào không co giãn");
            Assert.AreEqual(1f, SceneryCatalog.ModelScale(new SceneryItem { Kind = PropKind.House, Scale = 2f }), "nhà không co giãn");

            // mọi món trong vườn có tỉ lệ hợp lý (model làm đúng cỡ chuẩn sẽ không bị phóng quá lố)
            foreach (SceneryItem it in Plan().Items)
                Assert.That(SceneryCatalog.ModelScale(it), Is.InRange(0.5f, 2f), it.Slot + " ở " + it.Pos);
        }

        [Test]
        public void Check_FlagsWrongUnits_AndTooManyTriangles()
        {
            SlotInfo oak = SceneryCatalog.Get("Tree_Oak");
            ModelCheck cm = SceneryCatalog.Check(oak, oak.Min * 100f, oak.Max * 100f, 3000);   // xuất theo cm
            Assert.IsFalse(cm.SizeOk);
            Assert.AreEqual(100f, cm.SizeRatio, 0.01f);
            ModelCheck tiny = SceneryCatalog.Check(oak, oak.Min * 0.01f, oak.Max * 0.01f, 3000);
            Assert.IsFalse(tiny.SizeOk);

            ModelCheck big = SceneryCatalog.Check(oak, oak.Min * 1.8f, oak.Max * 1.8f, 3000);   // cây to hơn chuẩn: vẫn được, game không dời gốc
            Assert.IsTrue(big.SizeOk);
            Assert.AreEqual(1.8f, big.SizeRatio, 1e-3f);
            Assert.IsFalse(big.Fixed);

            // cột cổng nằm ngang (xuất quên đổi trục Z lên → Y lên): cạnh dài nhất vẫn đúng nhưng cao chỉ còn bằng bề ngang → báo lỗi
            SlotInfo gate = SceneryCatalog.Get("Fence_GatePost");
            ModelCheck lying = SceneryCatalog.Check(gate, new Vector3(gate.Min.X, 0f, gate.Min.Y), new Vector3(gate.Max.X, gate.Size.Z, gate.Max.Y), 300);
            Assert.AreEqual(1f, lying.SizeRatio, 1e-3f);
            Assert.Less(lying.HeightRatio, 0.4f);
            Assert.IsFalse(lying.SizeOk);

            Assert.IsTrue(SceneryCatalog.Check(oak, oak.Min, oak.Max, oak.TriBudget * 3 / 2).TrisOk, "vượt tới 50% vẫn chấp nhận");
            Assert.IsFalse(SceneryCatalog.Check(oak, oak.Min, oak.Max, oak.TriBudget * 2).TrisOk);

            SlotInfo post = SceneryCatalog.Get("Fence_Post");
            ModelCheck flat = SceneryCatalog.Check(post, new Vector3(-0.06f, -0.12f, -0.06f), new Vector3(0.06f, 0.2f, 0.06f), 40);
            Assert.IsFalse(flat.SizeOk, "cột rào thấp tịt 0,32 m (chuẩn 1,04 m)");
        }

        [Test]
        public void Check_FixesPivots_ToolsOftenExportCentered()
        {
            // tool AI hay xuất gốc ở giữa khối: game dời lên cho đáy chạm đất như món chuẩn
            SlotInfo oak = SceneryCatalog.Get("Tree_Oak");
            Vector3 half = oak.Size * 0.5f;
            ModelCheck c = SceneryCatalog.Check(oak, -half, half, 3000);
            Assert.IsTrue(c.SizeOk);
            Assert.IsTrue(c.Fixed);
            Assert.AreEqual(oak.Min.Y + half.Y, c.Offset.Y, 1e-3f);
            Assert.AreEqual(0f, c.Offset.X, 1e-4f, "lệch tâm ngang ít (tán cây vốn lệch) thì giữ nguyên");
            Assert.AreEqual(0f, c.Offset.Z, 1e-4f);
            Assert.AreEqual(oak.Min.Y, -half.Y + c.Offset.Y, 1e-3f, "đáy sau khi dời = đáy chuẩn");

            // cây tán vươn hẳn sang 1 bên (gốc file vẫn ở chân thân, nằm trong khối): giữ nguyên, không kéo thân ra khỏi chỗ trồng
            var lean = new Vector3(1.2f, 0f, -1.1f);
            ModelCheck t = SceneryCatalog.Check(oak, oak.Min + lean, oak.Max + lean, 3000);
            Assert.IsFalse(t.Fixed, "tán lệch không phải lỗi gốc");
            // bụi xuất lệch chỗ (gốc nằm ngoài khối): dời về
            SlotInfo bush = SceneryCatalog.Get("Bush_Round");
            var away = new Vector3(2f, 0f, 0f);
            Assert.AreEqual(-2f, SceneryCatalog.Check(bush, bush.Min + away, bush.Max + away, 200).Offset.X, 1e-3f);

            // đá lớn đáy phẳng ở gốc (chưa chìm): game dìm xuống như đá chuẩn (chìm 1/3 dưới đất)
            SlotInfo rock = SceneryCatalog.Get("Rock_Large");
            Vector3 lift = new Vector3(0f, -rock.Min.Y, 0f);
            ModelCheck r = SceneryCatalog.Check(rock, rock.Min + lift, rock.Max + lift, 400);
            Assert.AreEqual(rock.Min.Y, r.Offset.Y, 1e-3f);
            Assert.AreEqual(0f, r.Offset.X, 1e-4f);
            // đá to gấp rưỡi, đáy chìm đúng tỉ lệ → không chỉnh
            Assert.IsFalse(SceneryCatalog.Check(rock, rock.Min * 1.5f, rock.Max * 1.5f, 400).Fixed);

            // hoa xuất lệch hẳn sang 1 bên (gốc không ở thân): dời về giữa
            SlotInfo poppy = SceneryCatalog.Get("Flower_Poppy");
            var shift = new Vector3(0.3f, 0f, -0.2f);
            ModelCheck f = SceneryCatalog.Check(poppy, poppy.Min + shift, poppy.Max + shift, 100);
            Assert.AreEqual(-0.3f, f.Offset.X, 1e-3f);
            Assert.AreEqual(0.2f, f.Offset.Z, 1e-3f);
            Assert.AreEqual(0f, f.Offset.Y, 1e-4f);

            // lá súng phẳng (cao 0): không chia cho 0, không dời đáy
            SlotInfo lily = SceneryCatalog.Get("Plant_LilyPad");
            ModelCheck l = SceneryCatalog.Check(lily, lily.Min, lily.Max, 20);
            Assert.IsTrue(l.SizeOk);
            Assert.IsFalse(l.Fixed);
            Assert.IsFalse(float.IsNaN(l.HeightRatio) || float.IsNaN(l.Offset.Y));
        }

        [Test]
        public void Check_StretchesRailsBetweenPosts()
        {
            SlotInfo rails = SceneryCatalog.Get("Fence_Rails");
            // đoạn rào dài 3 m, gốc ở đầu: game co lại cho vừa khoảng 2 cột (−0,03 → 2,03 m, lấn vào 2 cột)
            ModelCheck c = SceneryCatalog.Check(rails, new Vector3(0f, rails.Min.Y, rails.Min.Z), new Vector3(3f, rails.Max.Y, rails.Max.Z), 60);
            Assert.IsTrue(c.SizeOk, "thanh rào so cỡ theo bề cao, không theo bề dài");
            Assert.AreEqual(rails.Size.X / 3f, c.ScaleX, 1e-4f);
            Assert.AreEqual(rails.Min.X, 0f * c.ScaleX + c.Offset.X, 1e-3f);
            Assert.AreEqual(rails.Max.X, 3f * c.ScaleX + c.Offset.X, 1e-3f);

            // gốc ở giữa đoạn: cũng ra đúng 2 đầu
            ModelCheck mid = SceneryCatalog.Check(rails, new Vector3(-1.2f, rails.Min.Y, -0.02f), new Vector3(1.2f, rails.Max.Y, 0.02f), 60);
            Assert.AreEqual(rails.Min.X, -1.2f * mid.ScaleX + mid.Offset.X, 1e-3f);
            Assert.AreEqual(rails.Max.X, 1.2f * mid.ScaleX + mid.Offset.X, 1e-3f);

            // làm đúng khuôn: không giãn
            ModelCheck ok = SceneryCatalog.Check(rails, rails.Min, rails.Max, 60);
            Assert.AreEqual(1f, ok.ScaleX);
            Assert.IsFalse(ok.Fixed);
            Assert.IsFalse(ok.Turned);

            // đoạn rào chạy dọc Z (xoay nhầm 90°): báo lỗi, không giãn X lố (×70)
            ModelCheck turned = SceneryCatalog.Check(rails, new Vector3(-0.017f, rails.Min.Y, 0f), new Vector3(0.017f, rails.Max.Y, 2f), 60);
            Assert.IsTrue(turned.Turned);
            Assert.IsFalse(turned.SizeOk);
            Assert.AreEqual(1f, turned.ScaleX);
        }

        [Test]
        public void Variants_NamedAndPickedDeterministically()
        {
            Assert.AreEqual("Tree_Oak", SceneryCatalog.VariantName("Tree_Oak", 0));
            Assert.AreEqual("Tree_Oak_2", SceneryCatalog.VariantName("Tree_Oak", 1));
            Assert.AreEqual("Tree_Oak_4", SceneryCatalog.VariantName("Tree_Oak", SceneryCatalog.MaxVariants - 1));

            List<SceneryItem> items = Plan().Items;
            for (int count = 1; count <= SceneryCatalog.MaxVariants; count++)
            {
                var used = new int[count];
                foreach (SceneryItem it in items)
                {
                    int v = SceneryCatalog.PickVariant(it, count);
                    Assert.That(v, Is.InRange(0, count - 1));
                    Assert.AreEqual(v, SceneryCatalog.PickVariant(it, count), "cùng món luôn cùng kiểu");
                    used[v]++;
                }
                for (int v = 0; v < count; v++)
                    Assert.Greater(used[v], items.Count / count / 2, count + " kiểu: kiểu " + v + " ít quá (" + used[v] + "/" + items.Count + ")");
            }

            // cột rào đứng liền nhau (hạt giống liền số) không ra hàng lặp đều 1-2-3-4-1-2-3-4
            var posts = new List<int>();
            foreach (SceneryItem it in Plan().Of(PropKind.FencePost)) posts.Add(SceneryCatalog.PickVariant(it, 4));
            int periodic = 0;
            for (int i = 4; i < posts.Count; i++)
                if (posts[i] == posts[i - 4]) periodic++;
            Assert.Less(periodic, (posts.Count - 4) * 0.6f, "kiểu cột rào lặp đều theo chu kỳ 4");
        }
    }
}
