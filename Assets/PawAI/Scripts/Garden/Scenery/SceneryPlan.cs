using System;
using System.Collections.Generic;
using System.Numerics;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    /// <summary>Loại món cảnh vật trong bản bố trí.</summary>
    public enum PropKind : byte
    {
        Tree = 0, Bush = 1, Rock = 2, Flower = 3, Reeds = 4, LilyPad = 5, Mushroom = 6, SteppingStone = 7,
        FencePost = 8, FenceRails = 9, GatePost = 10, House = 11, FarTree = 12, Lotus = 13, Clump = 14,
    }

    /// <summary>
    /// 1 món cảnh vật đã đặt chỗ. `Slot` = tên ô model ngoài: có file Resources/Garden/Models/&lt;Slot&gt; thì Unity dùng model đó
    /// (đặt ở Pos, xoay Yaw, co giãn Scale), không thì dựng bằng code theo Seed (Docs/GARDEN_SPEC.md).
    /// </summary>
    public sealed class SceneryItem
    {
        public PropKind Kind;
        public string Slot;
        public int Seed;
        public Vector3 Pos;
        public float Yaw;
        public float Scale = 1f;
        public Vector3 Size;
        public Vector3 End;
        public TreeKind Tree;
        public FlowerKind Flower;
        public ClumpKind Clump;
        public Vector4? Tint;
        /// <summary>Đá: độ ướt (sát nước), rêu, góc cạnh (false = cuội tròn). Lá súng: Flag = có bông súng. Sen: Flag = bông dựng riêng (nở / khép theo giờ).</summary>
        public float Wet, Moss;
        public bool Faceted = true, Flag;
        /// <summary>Bán kính vật cản trụ (m) cho NavMesh + va chạm; 0 = không chặn (cỏ, hoa, lá súng).</summary>
        public float Block;
        public bool Inside;
        /// <summary>Cây trong vườn: lưới + chỗ chim đậu (dựng sẵn để game biết cành ở đâu).</summary>
        public TreeModel Model;
        /// <summary>Đá lát sân: đường viền riêng của phiến (m, quanh Pos) để các phiến ghép khít nhau; null = phiến lẻ hình ngẫu nhiên theo Seed.</summary>
        public Vector2[] Outline;
    }

    /// <summary>Cây trong vườn cho tập tính (chim đậu cành, mèo cào cây, rắn nằm bóng mát, rồng bay vòng).</summary>
    public sealed class TreeSpot
    {
        public TreeKind Kind;
        public Vector3 Base;
        public float Height, TrunkRadius, CanopyRadius;
        public Vector3 CanopyCenter;
        public readonly List<Vector3> Perches = new List<Vector3>();
    }

    /// <summary>
    /// Bụi cây bé chui vào trốn được (16/12, Dat: "bụi cỏ thì bé có thể trốn vào đó + hiệu ứng nếu bé chui vào hoặc đi xuyên qua"):
    /// bụi to, không chặn lối (bé lách qua được), lá rung + lá bật ra khi bé chui vào / đi xuyên qua.
    /// </summary>
    public sealed class BushSpot
    {
        public Vector3 Pos;
        public float Radius;

        /// <summary>Chỗ đứng ngoài bụi phía camera (bé đứng đây rồi lách vào).</summary>
        public Vector2 Front;

        public Vector2 Center => new Vector2(Pos.X, Pos.Z);
    }

    /// <summary>
    /// Bố trí cảnh vật vườn (Phase 21, C# thuần, tất định): cây, bụi, đá, hoa, lau sậy, lá súng, nấm, đá lát lối mòn, hàng rào, nhà gỗ, rừng ngoài rào.
    /// Mọi món tránh lối mòn, khu chức năng, chỗ đặt đồ, lòng hồ (trừ cây thủy sinh) và tránh nhau; cây cao không đứng chắn trước camera.
    /// </summary>
    public sealed class SceneryPlan
    {
        public readonly GardenTerrain Terrain;
        public readonly List<SceneryItem> Items = new List<SceneryItem>();
        public readonly List<TreeSpot> Trees = new List<TreeSpot>();

        /// <summary>Bụi to bé chui vào trốn được (16/12).</summary>
        public readonly List<BushSpot> HideBushes = new List<BushSpot>();

        public const int HideBushCount = 6;

        /// <summary>Gốc nhà gỗ (khu chòi ăn) + mặt nhìn (+X).</summary>
        public Vector3 HousePos;

        private readonly List<KeyValuePair<Vector2, float>> _blocked = new List<KeyValuePair<Vector2, float>>();

        public SceneryPlan(GardenTerrain terrain)
        {
            Terrain = terrain;
        }

        public IEnumerable<SceneryItem> Of(PropKind kind)
        {
            foreach (SceneryItem it in Items)
                if (it.Kind == kind) yield return it;
        }

        public int Count(PropKind kind)
        {
            int n = 0;
            foreach (SceneryItem it in Items)
                if (it.Kind == kind) n++;
            return n;
        }

        public static SceneryPlan Build(GardenTerrain t, bool treeModels = true)
        {
            var p = new SceneryPlan(t);
            p.PlaceHouse();
            p.PlaceFence();
            p.PlaceTrees(treeModels);
            p.PlacePondPlants();
            p.PlaceRocks();
            p.PlaceStepStones();
            p.PlaceHideBushes();
            p.PlaceBushes();
            p.PlaceFlowers();
            p.PlaceClumps();
            p.PlaceMushrooms();
            p.PlaceFarTrees();
            return p;
        }

        // ------------------------------------------------------------------ kiểm tra chỗ trống

        private Vector3 G(Vector2 q, float up = 0f) => new Vector3(q.X, Terrain.HeightAt(q) + up, q.Y);

        private float PathDistance(Vector2 q)
        {
            float d = float.MaxValue;
            foreach (List<Vector2> path in Terrain.Paths) d = Math.Min(d, PolylineDistance(path, q, out _));
            return d;
        }

        /// <summary>Chỗ q (bán kính r) còn trống: trong / ngoài vườn đúng ý, không lối mòn, khu, chỗ đặt đồ, nước, suối, món chặn khác.</summary>
        private bool Free(Vector2 q, float r, bool inside, bool allowWater = false, float pathGap = 0.55f, bool respectPads = true)
        {
            GardenLayout l = Terrain.Layout;
            bool isIn = l.Contains(q, 0.25f);
            if (inside != isIn) return false;
            if (!allowWater && (Terrain.Pond.Depth(q) > 0f || Vector2.Distance(q, Terrain.Pond.Center) < Terrain.Pond.ShoreRadius((float)Math.Atan2(q.Y - Terrain.Pond.Center.Y, q.X - Terrain.Pond.Center.X)) + 0.25f + r))
                return false;
            if (PolylineDistance(Terrain.Stream, q, out float along) < Terrain.StreamHalf(along) + 0.15f + r) return false;
            if (GardenTerrain.OnBridge(q, r + 0.12f)) return false;
            if (PathDistance(q) < pathGap + r) return false;
            if (inside)
            {
                foreach (GardenZone z in l.Zones)
                    if (Vector2.Distance(q, z.Center) < z.Radius + r * 0.8f) return false;
                if (respectPads)
                    foreach (TerrainPad pad in Terrain.Pads)
                        if (Vector2.Distance(q, pad.Center) < pad.Radius * 0.85f + r) return false;
            }
            foreach (KeyValuePair<Vector2, float> b in _blocked)
                if (Vector2.Distance(q, b.Key) < b.Value + r) return false;
            return true;
        }

        private SceneryItem Add(SceneryItem it, float blockFootprint)
        {
            Items.Add(it);
            if (blockFootprint > 0f) _blocked.Add(new KeyValuePair<Vector2, float>(new Vector2(it.Pos.X, it.Pos.Z), blockFootprint));
            return it;
        }

        // ------------------------------------------------------------------ nhà + hàng rào

        private void PlaceHouse()
        {
            GardenZone hut = Terrain.Layout.Get(ZoneType.FoodHut);
            if (hut == null) return;
            Vector2 c = hut.Center + GardenSpots.FoodHutOffset;
            HousePos = G(c);
            Add(new SceneryItem { Kind = PropKind.House, Slot = "House_FoodHut", Seed = 5, Pos = HousePos, Yaw = GardenSpots.HouseYaw, Inside = true, Block = 1.4f }, 1.8f);
        }

        private void PlaceFence()
        {
            GardenLayout l = Terrain.Layout;
            float x0 = l.Min.X, x1 = l.Max.X, z0 = l.Min.Y, z1 = l.Max.Y;
            var ring = new List<Vector2>();
            for (float x = x0; x < x1 - 0.01f; x += 2f) ring.Add(new Vector2(x, z0));        // trước: trái → phải
            var right = new List<float> { GardenSpots.GateZ0, GardenSpots.GateZ1 };            // phải: trước → sau, chừa khe cổng vườn (16/12)
            for (float z = z0; z < z1 - 0.01f; z += 2f)
                if (z > GardenSpots.GateZ1 + 0.3f || z < GardenSpots.GateZ0 - 0.3f) right.Add(z);
            right.Sort();
            foreach (float z in right) ring.Add(new Vector2(x1, z));
            for (float x = x1; x > x0 + 0.01f; x -= 2f) ring.Add(new Vector2(x, z1));        // sau: phải → trái
            for (float z = z1; z > z0 + 0.01f; z -= 2f) ring.Add(new Vector2(x0, z));        // trái: sau → trước
            for (int i = 0; i < ring.Count; i++)
            {
                Vector2 a = ring[i], b = ring[(i + 1) % ring.Count];
                bool gate = Math.Abs(a.X - x1) < 0.01f && (Math.Abs(a.Y - GardenSpots.GateZ0) < 0.01f || Math.Abs(a.Y - GardenSpots.GateZ1) < 0.01f);
                Add(new SceneryItem { Kind = gate ? PropKind.GatePost : PropKind.FencePost, Slot = gate ? "Fence_GatePost" : "Fence_Post", Seed = i, Pos = G(a), Inside = true, Block = 0.12f }, 0.3f);
                bool gap = Math.Abs(a.X - x1) < 0.01f && Math.Abs(b.X - x1) < 0.01f && Math.Abs(a.Y - GardenSpots.GateZ0) < 0.01f && Math.Abs(b.Y - GardenSpots.GateZ1) < 0.01f;
                if (!gap) Add(new SceneryItem { Kind = PropKind.FenceRails, Slot = "Fence_Rails", Seed = i, Pos = G(a), End = G(b), Inside = true }, 0f);
            }
        }

        // ------------------------------------------------------------------ cây

        private struct TreePick
        {
            public TreeKind Kind;
            public Vector2 At;
            public float Scale;
            public TreePick(TreeKind k, float x, float z, float s) { Kind = k; At = new Vector2(x, z); Scale = s; }
        }

        /// <summary>Cây trong vườn đặt tay theo bố cục: 2 bên + phía sau, phía trước để trống cho camera.</summary>
        public static readonly IReadOnlyList<(TreeKind kind, float x, float z, float scale)> InsideTreeLayout = new[]
        {
            (TreeKind.Cherry, 9.3f, 13.1f, 1.1f),    // đồi tưởng niệm: anh đào hoa hồng
            (TreeKind.Willow, 9.35f, 3.55f, 1.0f),   // bờ hồ: liễu rủ xuống mặt nước
            (TreeKind.Apple, -9.3f, -5.6f, 0.95f),   // 17/12: sát rào trái phía trước (chỗ cũ chắn trước chòi ngủ)
            (TreeKind.Apple, -5.6f, 11.1f, 0.9f),   // 17/12: dời ra sân sau, chỗ cũ tán che chòi ngủ + góc cát
            (TreeKind.Oak, -8.8f, 12.6f, 1.1f),      // góc sau trái
            (TreeKind.Oak, -4.7f, 13.0f, 1.0f),      // sau sân tập
            (TreeKind.Oak, 4.7f, 13.1f, 1.05f),
            (TreeKind.Birch, 9.2f, -5.3f, 1.0f),     // bên phải: nhóm bạch dương thân trắng
            (TreeKind.Birch, 9.3f, -3.6f, 0.9f),
            (TreeKind.Birch, 9.0f, -7.6f, 0.85f),    // 16/12: lùi khỏi cổng vườn
            (TreeKind.Pine, -3.0f, 12.3f, 0.9f),     // 17/12: sau sân tập bên trái (giữ thứ tự: seed + khuôn Tree_Pine theo cây này)
            (TreeKind.Oak, -8.9f, -11.5f, 0.72f),    // góc trước trái (thấp, không chắn camera)
            (TreeKind.Pine, 6.6f, 12.9f, 0.75f),
        };

        private void PlaceTrees(bool models)
        {
            int seed = 100;
            foreach (var tp in InsideTreeLayout)
            {
                var q = new Vector2(tp.x, tp.z);
                var it = new SceneryItem
                {
                    Kind = PropKind.Tree, Slot = "Tree_" + tp.kind, Seed = seed++, Pos = G(q), Scale = tp.scale, Tree = tp.kind, Inside = true,
                    Yaw = Rand(seed, 3, 201) * 360f, Block = 0.22f * tp.scale,
                };
                Add(it, 0.9f * tp.scale);
                if (models)
                {
                    it.Model = TreeGen.Build(tp.kind, it.Seed, tp.scale);
                    Trees.Add(Spot(it));
                }
            }
            // hàng cây ngay ngoài rào (cây đủ chi tiết vì nhìn khá gần): 2 bên + phía sau
            var rnd = new SceneryRng(311);
            int placed = 0;
            for (int tries = 0; tries < 400 && placed < 12; tries++)
            {
                GardenLayout l = Terrain.Layout;
                float side = rnd.Next();
                Vector2 q;
                if (side < 0.35f) q = new Vector2(l.Min.X - rnd.Range(1.6f, 6f), rnd.Range(l.Min.Y + 1f, l.Max.Y + 4f));
                else if (side < 0.7f) q = new Vector2(l.Max.X + rnd.Range(1.6f, 6f), rnd.Range(l.Min.Y + 1f, l.Max.Y + 4f));
                else q = new Vector2(rnd.Range(l.Min.X - 4f, l.Max.X + 4f), l.Max.Y + rnd.Range(1.6f, 6f));
                if (!Free(q, 1.6f, false)) continue;
                TreeKind k = q.Y > l.Max.Y ? (rnd.Chance(0.45f) ? TreeKind.Pine : TreeKind.Oak) : (rnd.Chance(0.3f) ? TreeKind.Birch : rnd.Chance(0.5f) ? TreeKind.Oak : TreeKind.Pine);
                float sc = rnd.Range(0.9f, 1.25f);
                var it = new SceneryItem { Kind = PropKind.Tree, Slot = "Tree_" + k, Seed = 400 + placed, Pos = G(q), Scale = sc, Tree = k, Yaw = rnd.Range(0f, 360f), Block = 0f };
                Add(it, 1.6f);
                if (models) it.Model = TreeGen.Build(k, it.Seed, sc, lowDetail: true);
                placed++;
            }
        }

        private static TreeSpot Spot(SceneryItem it)
        {
            TreeModel m = it.Model;
            var s = new TreeSpot
            {
                Kind = it.Tree, Base = it.Pos, Height = m.Height, TrunkRadius = m.TrunkRadius, CanopyRadius = m.CanopyRadius,
                CanopyCenter = it.Pos + Rotate(m.CanopyCenter, it.Yaw),
            };
            foreach (Vector3 p in m.Perches) s.Perches.Add(it.Pos + Rotate(p, it.Yaw));
            return s;
        }

        /// <summary>Xoay điểm quanh trục đứng `yaw` độ (giống Unity Quaternion.Euler(0, yaw, 0)).</summary>
        public static Vector3 Rotate(Vector3 p, float yaw)
        {
            float a = yaw * Pi / 180f, c = (float)Math.Cos(a), s = (float)Math.Sin(a);
            return new Vector3(p.X * c + p.Z * s, p.Y, -p.X * s + p.Z * c);
        }

        private void PlaceFarTrees()
        {
            GardenLayout l = Terrain.Layout;
            var rnd = new SceneryRng(907);
            int n = 0;
            for (int tries = 0; tries < 9000 && n < 260; tries++)
            {
                float a = rnd.Range(0f, 2f * Pi), d = rnd.Range(12f, 92f);
                Vector2 c = (l.Min + l.Max) * 0.5f;
                var q = c + new Vector2((float)Math.Cos(a) * d * 1.05f, (float)Math.Sin(a) * d);
                if (l.Contains(q, -7.5f)) continue;
                if (q.Y < l.Min.Y && q.Y > l.Min.Y - 30f && Math.Abs(q.X) < 16f) continue;   // phía trước camera: để trống
                // càng xa càng thưa; mảng rừng theo nhiễu
                float forest = Fbm(q.X * 0.03f, q.Y * 0.03f, 3, 909);
                if (rnd.Next() > Smooth(0.35f, 0.6f, forest) * (1f - Smooth(40f, 95f, d) * 0.5f)) continue;
                bool clash = false;
                foreach (KeyValuePair<Vector2, float> b in _blocked)
                    if (Vector2.Distance(q, b.Key) < b.Value + 2.2f) { clash = true; break; }
                if (clash) continue;
                TreeKind k = Terrain.HeightAt(q) > 6f || rnd.Chance(0.35f) ? TreeKind.Pine : (rnd.Chance(0.25f) ? TreeKind.Birch : TreeKind.Oak);
                Add(new SceneryItem { Kind = PropKind.FarTree, Slot = k == TreeKind.Pine ? "FarTree_Pine" : "FarTree_Broadleaf", Seed = 700 + n, Pos = G(q, -0.1f), Scale = rnd.Range(1.1f, 1.9f), Tree = k, Yaw = rnd.Range(0f, 360f) }, 1.6f);
                n++;
            }
        }

        // ------------------------------------------------------------------ hồ, đá, đá lát

        private void PlacePondPlants()
        {
            PondShape pond = Terrain.Pond;
            var rnd = new SceneryRng(515);
            // lau sậy dọc bờ đá + cửa suối
            int k = 0;
            for (float a = -1.4f; a < 2.4f; a += rnd.Range(0.42f, 0.7f))
            {
                if (pond.BeachFactor(a) > 0.35f) continue;
                Vector2 q = pond.ShorePoint(a, rnd.Range(-0.15f, 0.12f));
                Add(new SceneryItem { Kind = PropKind.Reeds, Slot = "Plant_Reeds", Seed = 30 + k++, Pos = G(q, -0.02f), Yaw = rnd.Range(0f, 360f), Scale = rnd.Range(0.8f, 1.15f), Inside = true }, 0.25f);
            }
            // khóm sen (16/12, Dat: "hồ sen vẫn thế"): 4 khóm lá tròn + bông hồng vươn cao dọc bờ đá, chừa bãi tắm + cửa suối + giữa hồ cho bé bơi
            int lotus = 0;
            foreach (float a0 in new[] { -1.05f, -0.2f, 0.55f, 1.95f })
            {
                float a = a0 + rnd.Range(-0.1f, 0.1f);
                if (pond.BeachFactor(a) > 0.2f) continue;
                Vector2 dirA = new Vector2((float)Math.Cos(a), (float)Math.Sin(a));
                for (float s = 0.72f; s > 0.3f; s -= 0.06f)
                {
                    Vector2 q = pond.Center + dirA * (pond.ShoreRadius(a) * s);
                    if (pond.Depth(q) < 0.32f) continue;
                    Add(new SceneryItem
                    {
                        Kind = PropKind.Lotus, Slot = "Plant_Lotus", Seed = 90 + lotus, Pos = new Vector3(q.X, pond.Level, q.Y), Yaw = rnd.Range(0f, 360f),
                        Scale = rnd.Range(0.85f, 1.1f), Inside = true,
                    }, 0f);
                    lotus++;
                    break;
                }
            }
            // lá súng (22/12): từng cụm 4–7 lá to nhỏ chen nhau ở chỗ sâu, tránh bãi tắm + khóm sen + khoảng giữa cho bé bơi
            int lilies = 0, groups = 0;
            for (int tries = 0; tries < 400 && groups < 5; tries++)
            {
                Vector2 c = pond.Center + rnd.InDisc() * (pond.Radius0 * 0.92f);
                float depth = pond.Depth(c, out float s, out float ang);
                if (depth < 0.3f || s > 0.85f) continue;
                if (Math.Abs(WrapAngle(ang - pond.BeachAngle)) < 1.0f && s > 0.25f) continue;
                bool clash = false;
                foreach (SceneryItem o in Items)
                    if ((o.Kind == PropKind.LilyPad && Vector2.Distance(c, new Vector2(o.Pos.X, o.Pos.Z)) < 0.85f) ||
                        (o.Kind == PropKind.Lotus && Vector2.Distance(c, new Vector2(o.Pos.X, o.Pos.Z)) < 0.85f)) { clash = true; break; }
                if (clash) continue;
                groups++;
                int n = 4 + rnd.Int(4), bloom = rnd.Int(3);
                float a0 = rnd.Range(0f, 2f * Pi);
                for (int i = 0; i < n; i++)
                {
                    float a = a0 + i * 2.39996f, d = i == 0 ? 0f : 0.2f + 0.085f * i;
                    Vector2 q = c + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * d;
                    if (pond.Depth(q) < 0.2f) continue;
                    Add(new SceneryItem
                    {
                        Kind = PropKind.LilyPad, Slot = "Plant_LilyPad", Seed = 60 + lilies, Pos = new Vector3(q.X, pond.Level, q.Y), Yaw = rnd.Range(0f, 360f),
                        Scale = i == 0 ? rnd.Range(0.2f, 0.27f) : rnd.Range(0.11f, 0.2f), Flag = i == bloom, Inside = true,
                    }, 0f);
                    lilies++;
                }
            }
        }

        private void AddRock(Vector2 q, Vector3 size, int seed, float wet, float moss, bool inside, float sink = 0.22f, bool faceted = true)
        {
            float cls = Math.Max(size.X, size.Z);
            if (cls < 0.16f) { size *= 0.16f / cls; cls = 0.16f; }   // nhỏ hơn nữa thì lẫn vào sỏi của nền
            if (GardenTerrain.OnBridge(q, cls * 0.5f + 0.05f)) return;   // không đội ván cầu
            foreach (DressingSpot d in GardenSpots.Dressing)
                if (d.Contains(q, cls * 0.46f)) return;                   // không đè lên đèn đá, thùng nước...
            float high = size.Y * (1f - sink);
            string slot = cls < 0.35f ? "Rock_Small" : cls < 0.75f ? "Rock_Medium" : "Rock_Large";
            Add(new SceneryItem
            {
                Kind = PropKind.Rock, Slot = slot, Seed = seed, Pos = G(q, -size.Y * sink), Yaw = Rand(seed, 5, 301) * 360f, Size = size,
                Scale = 1f, Inside = inside, Block = inside && cls > 0.36f && high > 0.16f ? cls * 0.42f : 0f, Wet = wet, Moss = moss, Faceted = faceted,
            }, cls * 0.45f);
        }

        /// <summary>Cỡ hòn đá bề ngang `w`: cao + sâu lệch tự nhiên.</summary>
        private static Vector3 RockSize(SceneryRng rnd, float w, float low = 0.55f, float high = 0.78f) => new Vector3(w, w * rnd.Range(low, high), w * rnd.Range(0.74f, 0.98f));

        /// <summary>Đá xếp thành cụm: 1 tảng to + vài hòn nhỏ nép quanh (22/12: đá tự nhiên không rải thành hàng đều).</summary>
        private void RockCluster(SceneryRng rnd, ref int seed, Vector2 at, float big, int small, float wet, float moss, bool inside, float sink, bool check = false)
        {
            AddRock(at, RockSize(rnd, big), seed++, wet, moss, inside, sink);
            float a0 = rnd.Range(0f, 2f * Pi);
            for (int k = 0; k < small; k++)
            {
                float a = a0 + k * 2.1f + rnd.Range(-0.4f, 0.4f), w = big * rnd.Range(0.28f, 0.52f);
                Vector2 q = at + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * (big * 0.46f + w * rnd.Range(0.3f, 0.6f));
                if (check && !Free(q, w * 0.3f, inside, pathGap: 0.55f, respectPads: false)) continue;
                AddRock(q, RockSize(rnd, w, 0.48f, 0.7f), seed++, wet, moss * 0.8f, inside, 0.3f, rnd.Chance(0.5f));
            }
        }

        private void PlaceRocks()
        {
            PondShape pond = Terrain.Pond;
            var rnd = new SceneryRng(613);
            int seed = 1000;
            // bờ đá hồ: từng cụm, giữa các cụm chừa chỗ cho lau sậy + cỏ mọc ra sát nước. Phía camera (góc −1,2) đá thấp để không che mặt hồ
            foreach ((float a0, float big, int small) in new[] { (-1.2f, 0.4f, 3), (-0.6f, 0.62f, 4), (0.05f, 0.82f, 4), (0.66f, 0.66f, 3), (1.7f, 0.95f, 4), (2.22f, 0.5f, 3) })
            {
                float a = a0 + rnd.Range(-0.06f, 0.06f);
                RockCluster(rnd, ref seed, pond.ShorePoint(a, 0.06f), big, small, 1f, 0.5f, true, 0.3f);
            }
            for (int k = 0; k < 4; k++)   // vài tảng chìm dưới nước nông, thấy mờ mờ
            {
                float a = -0.9f + k * 0.8f;
                AddRock(pond.ShorePoint(a, -rnd.Range(0.35f, 0.6f)), RockSize(rnd, rnd.Range(0.4f, 0.65f)), seed++, 1f, 0f, true, 0.35f, false);
            }
            // vài viên đá nhỏ ở 2 rìa bãi tắm
            foreach (float da in new[] { -0.75f, 0.8f })
                for (int k = 0; k < 3; k++)
                {
                    float w = rnd.Range(0.14f, 0.32f);
                    AddRock(pond.ShorePoint(pond.BeachAngle + da + (k - 1) * 0.13f, rnd.Range(0f, 0.3f)), RockSize(rnd, w, 0.5f, 0.65f), seed++, 0.6f, 0.15f, true, 0.32f, false);
                }
            PlaceFallRocks(rnd, ref seed);
            // mạch nước: vòng đá quanh đầu suối
            Vector2 spring = Terrain.Stream[0], cas = Terrain.CascadeAt;
            for (int i = 0; i < 6; i++)
            {
                float a = i / 6f * 2f * Pi + 0.4f, w = rnd.Range(0.3f, 0.52f);
                if (i == 3) continue;   // chỗ nước chảy ra
                AddRock(spring + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * 0.66f, RockSize(rnd, w), seed++, 0.6f, 0.75f, true, 0.28f);
            }
            // suối: đá cuội 2 bên bờ (dày ở chỗ uốn khúc) + vài hòn nhô giữa dòng cho nước lượn quanh
            float len = Terrain.StreamLength;
            for (float a = 0.9f; a < len - 0.5f; a += rnd.Range(0.34f, 0.62f))
            {
                Vector2 c = PolylinePoint(Terrain.Stream, a, out Vector2 d2);
                if (Vector2.Distance(c, cas) < 1.15f || pond.Depth(c) > 0f) continue;
                float half = Terrain.StreamHalf(a), w = rnd.Range(0.14f, 0.34f);
                var sd = new Vector2(-d2.Y, d2.X) * (rnd.Chance(0.5f) ? 1f : -1f);
                bool mid = rnd.Chance(0.22f);
                AddRock(c + sd * (mid ? half * rnd.Range(0.1f, 0.5f) : half + rnd.Range(0.02f, 0.2f)), RockSize(rnd, mid ? w * 0.75f : w, 0.5f, 0.72f), seed++, mid ? 1f : 0.7f, mid ? 0.1f : 0.45f, true, 0.3f, false);
            }
            // mép sân sau: cụm đá lún nửa ở vai dốc, thưa dần (chỗ trống để cây thấp mọc) — nhìn từ camera thấy rõ bậc cao, chừa lối lên
            for (float x = Terrain.Layout.Min.X + 0.7f; x < Terrain.Layout.Max.X - 0.5f; x += rnd.Range(1.0f, 1.9f))
            {
                var q = new Vector2(x, GardenTerrain.TerraceZ(x) + GardenTerrain.TerraceHalf * rnd.Range(0.35f, 0.8f));
                if (Vector2.Distance(q, cas) < 1.9f) continue;
                float big = rnd.Range(0.32f, 0.72f);
                if (!Free(q, big * 0.45f, true, pathGap: 0.8f, respectPads: false)) continue;
                bool padHit = false;
                foreach (TerrainPad pad in Terrain.Pads)
                    if (Vector2.Distance(q, pad.Center) < pad.Radius * 0.75f) { padHit = true; break; }
                if (!padHit) RockCluster(rnd, ref seed, q, big, 1 + rnd.Int(3), 0f, 0.8f, true, 0.34f, true);
            }
            // cạnh gốc cây: 1 tảng rêu nép vào rễ (cây + đá + dương xỉ thành 1 góc nhỏ)
            foreach (TreeSpot t in Trees)
            {
                if (t.Kind == TreeKind.Cherry || t.Kind == TreeKind.Willow || rnd.Chance(0.35f)) continue;
                for (int tries = 0; tries < 8; tries++)
                {
                    float a = rnd.Range(0f, 2f * Pi), big = rnd.Range(0.34f, 0.6f);
                    Vector2 q = new Vector2(t.Base.X, t.Base.Z) + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * (t.TrunkRadius + big * 0.5f + 0.16f);
                    if (!Terrain.Layout.Contains(q, 0.4f) || PathDistance(q) < 0.8f || Terrain.PadMask(q.X, q.Y) > 0.2f || Terrain.WaterSurface(q, out _)) continue;
                    RockCluster(rnd, ref seed, q, big, 1 + rnd.Int(2), 0f, 0.95f, true, 0.3f, true);
                    break;
                }
            }
            // rải rác trong vườn (góc rào) + ngoài rào
            for (int tries = 0, n = 0; tries < 300 && n < 5; tries++)
            {
                var q = new Vector2(rnd.Range(Terrain.Layout.Min.X + 0.6f, Terrain.Layout.Max.X - 0.6f), rnd.Range(Terrain.Layout.Min.Y + 0.6f, Terrain.Layout.Max.Y - 0.6f));
                if (!Free(q, 0.4f, true, pathGap: 0.9f)) continue;
                RockCluster(rnd, ref seed, q, rnd.Range(0.28f, 0.5f), 1 + rnd.Int(2), 0f, 0.6f, true, 0.32f, true);
                n++;
            }
            for (int tries = 0, n = 0; tries < 400 && n < 40; tries++)
            {
                float a = rnd.Range(0f, 2f * Pi), d = rnd.Range(13f, 45f);
                var q = new Vector2((float)Math.Cos(a) * d, (float)Math.Sin(a) * d * 1.1f);
                if (!Free(q, 0.8f, false)) continue;
                AddRock(q, RockSize(rnd, rnd.Range(0.5f, 1.6f), 0.45f, 0.75f), seed++, 0f, 0.7f, false, 0.3f);
                n++;
            }
        }

        /// <summary>
        /// Đá quanh thác (22/12 xếp lại): 2 bên mép thác là chồng tảng to rêu phủ, giữa là gờ đá nước tràn qua, chân thác có hòn đá nước bắn vào.
        /// Toạ độ theo dòng: `u` = lệch ngang (dương = bên phải khi nhìn xuôi dòng ra trước), `v` = xuôi dòng (m) tính từ mép thác.
        /// </summary>
        private void PlaceFallRocks(SceneryRng rnd, ref int seed)
        {
            Vector2 cas = Terrain.CascadeAt;
            PolylinePoint(Terrain.Stream, Terrain.CascadeAlong, out Vector2 dir);
            var side = new Vector2(-dir.Y, dir.X);
            foreach ((float u, float v, float w, float h, float sink, float wet, float moss) in new[]
            {
                (0.78f, -0.02f, 0.95f, 0.9f, 0.2f, 0.7f, 0.9f), (0.72f, 0.5f, 0.66f, 0.5f, 0.25f, 1f, 0.6f), (1.38f, 0.12f, 0.72f, 0.62f, 0.25f, 0.3f, 0.9f), (1.12f, 0.66f, 0.38f, 0.26f, 0.3f, 0.6f, 0.5f),
                (-0.8f, 0.0f, 0.92f, 1.0f, 0.2f, 0.7f, 0.9f), (-0.66f, 0.52f, 0.58f, 0.42f, 0.25f, 1f, 0.55f), (-1.36f, 0.14f, 0.8f, 0.66f, 0.25f, 0.3f, 0.95f), (-1.05f, 0.7f, 0.34f, 0.22f, 0.3f, 0.7f, 0.4f),
                (0.62f, -0.62f, 0.42f, 0.3f, 0.35f, 0.9f, 0.7f), (-0.6f, -0.7f, 0.36f, 0.26f, 0.35f, 0.9f, 0.7f),
                (0.17f, -0.16f, 0.5f, 0.24f, 0.72f, 1f, 0f), (-0.22f, -0.13f, 0.46f, 0.24f, 0.76f, 1f, 0f), (0.2f, 0.74f, 0.26f, 0.16f, 0.25f, 1f, 0f), (-0.24f, 0.62f, 0.3f, 0.19f, 0.25f, 1f, 0f),
            })
                AddRock(cas + side * u + dir * v, new Vector3(w, h, w * rnd.Range(0.78f, 0.96f)), seed++, wet, moss, true, sink, w > 0.45f);
        }

        private void PlaceStepStones()
        {
            var rnd = new SceneryRng(719);
            int seed = 2000;
            GardenLayout l = Terrain.Layout;
            // sân đá tròn giữa vườn: các phiến ghép khít (ô Voronoi của điểm rải đều), khe 3–4 cm có rêu / cỏ
            const float reach = GardenTerrain.PlazaRadius;
            List<Vector2> sites = PavingSites(rnd, reach - 0.08f, 0.4f);
            for (int i = 0; i < sites.Count; i++)
            {
                if (sites[i].Length() > reach - 0.1f) continue;   // vòng điểm ngoài chỉ để cắt mép
                Vector2[] cell = PavingCell(sites, i, 0.02f, reach + 0.06f);
                if (cell == null) continue;
                Vector2 q = l.PetSpawn + sites[i];
                float size = 0f;
                foreach (Vector2 v in cell) size = Math.Max(size, v.Length() * 2f);
                Add(new SceneryItem { Kind = PropKind.SteppingStone, Slot = "Stone_Step", Seed = seed++, Pos = G(q, -0.012f), Scale = Clamp(size, 0.2f, 0.7f), Outline = cell, Inside = true }, 0f);
            }
            // lối mòn: phiến lớn đặt so le theo bước chân, đá nhỏ chèn 2 bên
            var placed = new List<KeyValuePair<Vector2, float>>();
            foreach (List<Vector2> path in Terrain.Paths)
            {
                float len = PolylineLength(path);
                int k = 0;
                for (float a = 0.25f; a < len - 0.15f; k++)
                {
                    float scale = rnd.Range(0.4f, 0.54f);
                    Vector2 c = PolylinePoint(path, a, out Vector2 dir);
                    a += scale * 0.5f + rnd.Range(0.32f, 0.4f);
                    bool inside = l.Contains(c, 0.2f);
                    if (!inside && rnd.Chance(0.55f)) continue;   // lối đất ngoài rào: thưa đá
                    var side = new Vector2(-dir.Y, dir.X);
                    float off = (k % 2 == 0 ? 1f : -1f) * rnd.Range(0.05f, 0.13f);
                    if (Stone(c + side * off, scale, 0.88f, inside) && rnd.Chance(0.75f))
                        Stone(c - side * (Math.Sign(off) * (scale * 0.5f + rnd.Range(0.05f, 0.12f))) + dir * rnd.Range(-0.12f, 0.12f), rnd.Range(0.2f, 0.27f), 0.95f, inside);
                }
            }

            bool Stone(Vector2 q, float scale, float gap, bool inside)
            {
                if (inside && l.ZoneAt(q) != ZoneType.None) return false;
                if (Vector2.Distance(q, l.PetSpawn) < reach + scale * 0.5f + 0.02f) return false;
                if (Terrain.Pond.Depth(q) > 0f || Terrain.MixAt(q).Sand > 0.5f || Terrain.WaterSurface(q, out _)) return false;
                foreach (KeyValuePair<Vector2, float> s in placed)   // 2 lối gặp nhau: không chồng phiến
                    if (Vector2.Distance(q, s.Key) < (s.Value + scale) * 0.5f * gap) return false;
                placed.Add(new KeyValuePair<Vector2, float>(q, scale));
                Add(new SceneryItem { Kind = PropKind.SteppingStone, Slot = "Stone_Step", Seed = seed++, Pos = G(q, -0.012f), Yaw = rnd.Range(0f, 360f), Scale = scale, Inside = inside }, 0f);
                return true;
            }
        }

        /// <summary>Điểm rải đều trong đĩa bán kính `r` (cách nhau ~`gap` m) + 1 vòng điểm ngoài mép để ô ngoài cùng khép kín.</summary>
        private static List<Vector2> PavingSites(SceneryRng rnd, float r, float gap)
        {
            var o = new List<Vector2>();
            for (int tries = 0; tries < 900; tries++)
            {
                float a = rnd.Range(0f, 2f * Pi), d = (float)Math.Sqrt(rnd.Range(0f, 1f)) * r;
                var q = new Vector2((float)Math.Cos(a) * d, (float)Math.Sin(a) * d);
                bool ok = true;
                foreach (Vector2 p in o) ok &= Vector2.Distance(p, q) > gap;
                if (ok) o.Add(q);
            }
            const int rim = 22;
            for (int k = 0; k < rim; k++)
            {
                float a = (k + rnd.Range(-0.25f, 0.25f)) * 2f * Pi / rim, d = r + gap * rnd.Range(0.72f, 0.95f);
                o.Add(new Vector2((float)Math.Cos(a) * d, (float)Math.Sin(a) * d));
            }
            return o;
        }

        /// <summary>Ô Voronoi của điểm thứ `i`, thụt vào `joint` m mỗi phía (khe đá), không ra quá `limit` m; toạ độ quanh điểm đó. null = quá bé.</summary>
        private static Vector2[] PavingCell(List<Vector2> sites, int i, float joint, float limit)
        {
            Vector2 c = sites[i];
            var poly = new List<Vector2> { new Vector2(-2f, -2f), new Vector2(2f, -2f), new Vector2(2f, 2f), new Vector2(-2f, 2f) };
            for (int j = 0; j < sites.Count && poly.Count > 2; j++)
            {
                if (j == i) continue;
                Vector2 d = sites[j] - c;
                float len = d.Length();
                if (len < 1.6f) Clip(poly, d / len, len * 0.5f - joint);
            }
            for (int k = 0; k < 24 && poly.Count > 2; k++)   // mép sân tròn
            {
                float a = k * 2f * Pi / 24f;
                var n = new Vector2((float)Math.Cos(a), (float)Math.Sin(a));
                Clip(poly, n, limit - Vector2.Dot(c, n));
            }
            float area = 0f;
            for (int k = 0; k < poly.Count; k++)
            {
                Vector2 p = poly[k], q = poly[(k + 1) % poly.Count];
                area += (p.X * q.Y - q.X * p.Y) * 0.5f;
            }
            return poly.Count < 3 || area < 0.02f ? null : poly.ToArray();
        }

        /// <summary>Cắt đa giác lồi bằng nửa mặt phẳng dot(p, n) ≤ d.</summary>
        private static void Clip(List<Vector2> poly, Vector2 n, float d)
        {
            var o = new List<Vector2>();
            for (int k = 0; k < poly.Count; k++)
            {
                Vector2 p = poly[k], q = poly[(k + 1) % poly.Count];
                float a = Vector2.Dot(p, n) - d, b = Vector2.Dot(q, n) - d;
                if (a <= 0f) o.Add(p);
                if (a < 0f != b < 0f && Math.Abs(a - b) > 1e-6f) o.Add(p + (q - p) * (a / (a - b)));
            }
            poly.Clear();
            poly.AddRange(o);
        }

        // ------------------------------------------------------------------ bụi, hoa, nấm

        private static readonly Vector4[] Hydrangea = { Pal.Hex("#7EA4E0"), Pal.Hex("#F2A6C2"), Pal.Hex("#F4F1EA"), Pal.Hex("#B48ADA") };

        // chỗ đặt bụi trốn (rìa vườn + 2 bụi gần giữa), lệch quanh đó tới khi trống
        private static readonly Vector2[] HideBushPlaces =
        {
            new Vector2(-9.0f, -5.2f), new Vector2(-3.0f, -11.6f), new Vector2(7.9f, -6.5f), new Vector2(-6.0f, 12.2f),
            new Vector2(5.6f, 12.0f), new Vector2(3.6f, 5.2f), new Vector2(-8.9f, 10.4f), new Vector2(8.9f, 5.0f), new Vector2(-1.2f, 12.4f),
        };

        private void PlaceHideBushes()
        {
            GardenLayout l = Terrain.Layout;
            int seed = 2900;
            foreach (Vector2 c in HideBushPlaces)
            {
                if (HideBushes.Count >= HideBushCount) break;
                const float r = 0.8f;
                Vector2? spot = null;
                for (int ring = 0; ring <= 5 && spot == null; ring++)
                    for (int k = 0; k < Math.Max(1, ring * 6) && spot == null; k++)
                    {
                        float a = k * 2f * Pi / Math.Max(1, ring * 6);
                        Vector2 q = c + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * ring * 0.25f;
                        if (!Free(q, r, true, false, 0.9f)) continue;
                        bool nearDig = false;
                        foreach (Vector2 d in l.DigSpots) if (Vector2.Distance(d, q) < r + 0.9f) nearDig = true;
                        if (nearDig || l.Clamp(q, 0.9f) != q) continue;
                        spot = q;
                    }
                if (spot == null) continue;
                Vector2 p = spot.Value;
                Add(new SceneryItem
                {
                    Kind = PropKind.Bush, Slot = "Bush_Round", Seed = seed++, Pos = G(p, -0.04f), Scale = r, Inside = true,
                    Yaw = (seed * 47) % 360, Block = 0f,   // không chặn: bé lách vào được
                }, r + 0.1f);
                // chỗ đứng: phía camera (phía trước, Y nhỏ hơn); sát rào trước thì đứng phía trong vườn
                Vector2 toMid = l.Clamp(new Vector2(p.X * 0.6f, p.Y - 1.6f), 0.6f) - p;
                Vector2 dir = toMid.LengthSquared() > 1e-4f ? Vector2.Normalize(toMid) : new Vector2(0f, -1f);
                HideBushes.Add(new BushSpot { Pos = G(p), Radius = r, Front = l.Clamp(p + dir * (r + 0.45f), 0.5f) });
            }
        }

        private void PlaceBushes()
        {
            GardenLayout l = Terrain.Layout;
            var rnd = new SceneryRng(821);
            int seed = 3000;
            // dọc rào phía trong (chừa cổng, lối mòn)
            var edge = new List<Vector2>();
            for (float x = l.Min.X + 1.4f; x < l.Max.X - 1.2f; x += rnd.Range(2.0f, 3.2f)) { edge.Add(new Vector2(x, l.Min.Y + 0.85f)); edge.Add(new Vector2(x + 0.7f, l.Max.Y - 0.85f)); }
            for (float z = l.Min.Y + 1.6f; z < l.Max.Y - 1.2f; z += rnd.Range(2.0f, 3.2f)) { edge.Add(new Vector2(l.Min.X + 0.85f, z)); edge.Add(new Vector2(l.Max.X - 0.85f, z + 0.6f)); }
            foreach (Vector2 e in edge)
            {
                Vector2 q = e + rnd.InDisc() * 0.25f;
                if (q.X > l.Max.X - 2f && q.Y > GardenSpots.GateZ0 - 1.2f && q.Y < GardenSpots.GateZ1 + 1.2f) continue;   // cổng vườn
                float r = rnd.Range(0.38f, 0.62f);
                if (!Free(q, r, true)) continue;
                bool flower = rnd.Chance(0.45f);
                Add(new SceneryItem
                {
                    Kind = PropKind.Bush, Slot = flower ? "Bush_Flower" : "Bush_Round", Seed = seed++, Pos = G(q, -0.03f), Scale = r, Inside = true,
                    Tint = flower ? Hydrangea[rnd.Int(Hydrangea.Length)] : (Vector4?)null, Yaw = rnd.Range(0f, 360f), Block = r * 0.75f,
                }, r);
            }
            // ngoài rào: bụi lác đác
            for (int tries = 0, n = 0; tries < 600 && n < 45; tries++)
            {
                float a = rnd.Range(0f, 2f * Pi), d = rnd.Range(11.5f, 30f);
                var q = new Vector2((float)Math.Cos(a) * d * 1.0f, (float)Math.Sin(a) * d * 1.15f);
                float r = rnd.Range(0.5f, 0.95f);
                if (!Free(q, r, false)) continue;
                bool flower = rnd.Chance(0.2f);
                Add(new SceneryItem
                {
                    Kind = PropKind.Bush, Slot = flower ? "Bush_Flower" : "Bush_Round", Seed = seed++, Pos = G(q, -0.05f), Scale = r,
                    Tint = flower ? Hydrangea[rnd.Int(Hydrangea.Length)] : (Vector4?)null, Yaw = rnd.Range(0f, 360f),
                }, r);
                n++;
            }
        }

        private void PlaceFlowers()
        {
            GardenLayout l = Terrain.Layout;
            var rnd = new SceneryRng(929);
            int seed = 4000;
            var patches = new List<KeyValuePair<Vector2, FlowerKind[]>>();
            // quanh gốc cây trong vườn, trước nhà, khu tưởng niệm, 2 bên bãi tắm
            foreach (TreeSpot t in Trees)
            {
                float a = rnd.Range(0f, 6.28f);
                patches.Add(new KeyValuePair<Vector2, FlowerKind[]>(new Vector2(t.Base.X, t.Base.Z) + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * rnd.Range(1.0f, 1.6f),
                                                                     new[] { (FlowerKind)rnd.Int(5), (FlowerKind)rnd.Int(5) }));
            }
            if (HousePos != default) patches.Add(new KeyValuePair<Vector2, FlowerKind[]>(new Vector2(HousePos.X + 4.6f, HousePos.Z - 0.4f), new[] { FlowerKind.Poppy, FlowerKind.Daisy }));   // 17/12: bên phải lối vào cửa nhà
            GardenZone mem = l.Get(ZoneType.Memorial);
            if (mem != null)
                for (int i = 0; i < 3; i++)
                {
                    float a = 3.6f + i * 0.9f;
                    patches.Add(new KeyValuePair<Vector2, FlowerKind[]>(mem.Center + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * (mem.Radius + 0.5f), new[] { FlowerKind.Bluebell, FlowerKind.Daisy }));
                }
            foreach (float da in new[] { -1.1f, 1.15f })
                patches.Add(new KeyValuePair<Vector2, FlowerKind[]>(Terrain.Pond.ShorePoint(Terrain.Pond.BeachAngle + da, 0.9f), new[] { FlowerKind.Buttercup, FlowerKind.Lavender }));
            for (int i = 0; i < 10; i++)   // rải thêm dọc rào
            {
                float t = rnd.Next();
                Vector2 q = t < 0.5f ? new Vector2(rnd.Range(l.Min.X + 1f, l.Max.X - 1f), t < 0.25f ? l.Min.Y + 0.7f : l.Max.Y - 0.7f)
                                     : new Vector2(t < 0.75f ? l.Min.X + 0.7f : l.Max.X - 0.7f, rnd.Range(l.Min.Y + 1f, l.Max.Y - 1f));
                patches.Add(new KeyValuePair<Vector2, FlowerKind[]>(q, new[] { (FlowerKind)rnd.Int(5) }));
            }
            foreach (KeyValuePair<Vector2, FlowerKind[]> pt in patches)
            {
                int n = 4 + rnd.Int(7);
                float r = rnd.Range(0.35f, 0.75f);
                for (int i = 0; i < n; i++)
                {
                    Vector2 q = pt.Key + rnd.InDisc() * r;
                    if (!Free(q, 0.05f, true, pathGap: 0.45f, respectPads: true)) continue;
                    FlowerKind k = pt.Value[rnd.Int(pt.Value.Length)];
                    Add(new SceneryItem { Kind = PropKind.Flower, Slot = "Flower_" + k, Seed = seed++, Pos = G(q, -0.01f), Flower = k, Yaw = rnd.Range(0f, 360f), Scale = rnd.Range(0.85f, 1.2f), Inside = true }, 0f);
                }
            }
            // hoa dại lẻ trong vườn + đồng hoa ngoài rào
            for (int tries = 0, n = 0; tries < 900 && n < 45; tries++)
            {
                var q = new Vector2(rnd.Range(l.Min.X + 0.5f, l.Max.X - 0.5f), rnd.Range(l.Min.Y + 0.5f, l.Max.Y - 0.5f));
                if (!Free(q, 0.05f, true, pathGap: 0.5f)) continue;
                FlowerKind k = rnd.Chance(0.5f) ? FlowerKind.Daisy : (rnd.Chance(0.5f) ? FlowerKind.Buttercup : FlowerKind.Bluebell);
                Add(new SceneryItem { Kind = PropKind.Flower, Slot = "Flower_" + k, Seed = seed++, Pos = G(q, -0.01f), Flower = k, Yaw = rnd.Range(0f, 360f), Scale = rnd.Range(0.8f, 1.1f), Inside = true }, 0f);
                n++;
            }
            for (int tries = 0, n = 0; tries < 1200 && n < 100; tries++)
            {
                float a = rnd.Range(0f, 2f * Pi), d = rnd.Range(11f, 24f);
                var q = new Vector2((float)Math.Cos(a) * d, (float)Math.Sin(a) * d * 1.1f);
                if (!Free(q, 0.05f, false, pathGap: 0.4f)) continue;
                if (Fbm(q.X * 0.15f, q.Y * 0.15f, 2, 931) < 0.5f) continue;   // đồng hoa thành mảng
                FlowerKind k = (FlowerKind)rnd.Int(5);
                Add(new SceneryItem { Kind = PropKind.Flower, Slot = "Flower_" + k, Seed = seed++, Pos = G(q, -0.01f), Flower = k, Yaw = rnd.Range(0f, 360f), Scale = rnd.Range(0.9f, 1.3f) }, 0f);
                n++;
            }
        }

        // ------------------------------------------------------------------ luống hoa, dương xỉ, cỏ bông (22/12)

        /// <summary>Đặt 1 khóm cây thấp nếu chỗ còn trống (không chặn lối: bé đi xuyên qua được).</summary>
        private bool AddClump(ClumpKind kind, Vector2 q, float scale, ref int seed, SceneryRng rnd, bool inside = true, float pathGap = 0.38f, float room = 0.12f)
        {
            if (!Free(q, room, inside, pathGap: pathGap)) return false;
            GroundMix mix = Terrain.MixAt(q);
            if (mix.Path + mix.Soil > 0.3f || (mix.Grass < 0.45f && kind < ClumpKind.Fern)) return false;   // không mọc trên lối đất, sân đá
            Add(new SceneryItem
            {
                Kind = PropKind.Clump, Slot = "Clump_" + kind, Seed = 6000 + (int)kind * 100 + Variant(q) * 4 + seed++ % 4, Pos = G(q, -0.015f), Clump = kind,
                Yaw = rnd.Range(0f, 360f), Scale = scale * rnd.Range(0.84f, 1.16f), Inside = inside,
            }, 0f);
            return true;
        }

        /// <summary>Khóm nép sát chân món đồ: chỉ tránh nước, lối đi, trong khối món và mặt cầu (bỏ qua vùng san phẳng quanh món).</summary>
        private void AddClumpNear(ClumpKind kind, Vector2 q, float scale, ref int seed, SceneryRng rnd)
        {
            if (!Terrain.Layout.Contains(q, 0.25f) || Terrain.WaterSurface(q, out _) || GardenTerrain.OnBridge(q, 0.1f) || PathDistance(q) < 0.42f) return;
            foreach (DressingSpot d in GardenSpots.Dressing)
                if (d.Contains(q, 0.04f)) return;
            if (Terrain.SlopeDeg(q.X, q.Y) > 30f) return;
            Add(new SceneryItem
            {
                Kind = PropKind.Clump, Slot = "Clump_" + kind, Seed = 6000 + (int)kind * 100 + Variant(q) * 4 + seed++ % 4, Pos = G(q, -0.015f), Clump = kind,
                Yaw = rnd.Range(0f, 360f), Scale = scale * rnd.Range(0.9f, 1.1f), Inside = true,
            }, 0f);
        }

        /// <summary>Kiểu đám (0–3) theo chỗ: các khóm gần nhau cùng tông hoa, đi xa mới đổi tông.</summary>
        private static int Variant(Vector2 q) => (int)Clamp((Fbm(q.X * 0.17f + 31f, q.Y * 0.17f + 7f, 2, 1787) - 0.28f) * 9.1f, 0f, 3.99f);

        /// <summary>Một dải khóm cùng loại chạy dọc `dir`, dày ở giữa, thưa và thấp dần ra 2 đầu — mọc thành đám như ngoài đời, không rải đều.</summary>
        private void Drift(SceneryRng rnd, ref int seed, ClumpKind kind, Vector2 at, Vector2 dir, float length, float width, int count, float scale, float pathGap = 0.38f)
        {
            dir = Vector2.Normalize(dir);
            var side = new Vector2(-dir.Y, dir.X);
            for (int k = 0; k < count; k++)
            {
                float t = (rnd.Next() + rnd.Next()) - 1f, s = rnd.Range(-1f, 1f) * (1f - 0.55f * Math.Abs(t));
                AddClump(kind, at + dir * (t * length * 0.5f) + side * (s * width * 0.5f), scale * (1.08f - 0.3f * Math.Abs(t)), ref seed, rnd, true, pathGap);
            }
        }

        private void PlaceClumps()
        {
            GardenLayout l = Terrain.Layout;
            var rnd = new SceneryRng(1733);
            int seed = 0;
            // luống hoa chân rào: 4 phía, từng đoạn cùng loại nối nhau (theo nhiễu mượt), chừa vài quãng trống cho thoáng
            for (int e = 0; e < 4; e++)
            {
                bool alongX = e < 2;
                float a0 = alongX ? l.Min.X : l.Min.Y, a1 = alongX ? l.Max.X : l.Max.Y;
                for (float a = a0 + 0.5f; a < a1 - 0.4f; a += rnd.Range(0.26f, 0.44f))
                {
                    float n = Fbm(a * 0.42f + e * 17.3f, e * 5.1f, 2, 1741), kindN = Fbm(a * 0.3f + e * 9.7f, 40f + e * 3f, 2, 1747);
                    if (n < 0.4f) continue;
                    float off = rnd.Range(0.32f, 0.5f + 0.75f * (n - 0.4f) / 0.4f);
                    Vector2 q = e == 0 ? new Vector2(a, l.Min.Y + off) : e == 1 ? new Vector2(a, l.Max.Y - off) : e == 2 ? new Vector2(l.Min.X + off, a) : new Vector2(l.Max.X - off, a);
                    if (e == 3 && a > GardenSpots.GateZ0 - 0.8f && a < GardenSpots.GateZ1 + 0.8f) continue;   // cổng vườn
                    ClumpKind k = Shade(q) > 0.35f ? (rnd.Chance(0.6f) ? ClumpKind.Fern : ClumpKind.Hosta)
                                : kindN < 0.44f ? ClumpKind.Lavender : kindN < 0.56f ? ClumpKind.Meadow : rnd.Chance(0.6f) ? ClumpKind.Meadow : ClumpKind.Wild;
                    AddClump(k, q, 1f, ref seed, rnd);
                }
            }
            // 2 bên lối đi: vài dải oải hương / hoa đồng nội ở chỗ lối uốn cong, không viền kín
            int pathNo = 0;
            foreach (List<Vector2> path in Terrain.Paths)
            {
                float len = PolylineLength(path);
                pathNo++;
                for (float a = 1.1f + 0.4f * (pathNo % 3); a < len - 0.6f; a += rnd.Range(1.5f, 2.5f))
                {
                    Vector2 c = PolylinePoint(path, a, out Vector2 d);
                    var sd = new Vector2(-d.Y, d.X) * (rnd.Chance(0.5f) ? 1f : -1f);
                    Drift(rnd, ref seed, rnd.Chance(0.55f) ? ClumpKind.Lavender : ClumpKind.Meadow, c + sd * rnd.Range(0.76f, 0.95f), d, rnd.Range(1.1f, 2f), 0.5f, 6 + rnd.Int(5), 0.8f, 0.36f);
                }
            }
            // gốc cây: dương xỉ + ngọc trâm trong bóng râm; anh đào rải cánh hoa, sồi / bạch dương rải lá
            foreach (TreeSpot t in Trees)
            {
                var b = new Vector2(t.Base.X, t.Base.Z);
                int n = 3 + rnd.Int(4);
                float a0 = rnd.Range(0f, 2f * Pi);
                for (int k = 0; k < n; k++)
                {
                    float a = a0 + k * rnd.Range(0.5f, 0.95f);   // dồn về 1 phía, phía kia trống
                    Vector2 q = b + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * (t.TrunkRadius + rnd.Range(0.35f, 0.75f));
                    AddClump(t.Kind == TreeKind.Pine ? ClumpKind.Fern : rnd.Chance(0.55f) ? ClumpKind.Fern : ClumpKind.Hosta, q, rnd.Range(0.8f, 1.05f), ref seed, rnd, true, 0.45f, 0.02f);
                }
                ClumpKind litter = t.Kind == TreeKind.Cherry ? ClumpKind.Petals : ClumpKind.Leaves;
                if (t.Kind == TreeKind.Willow || t.Kind == TreeKind.Pine) continue;
                int m = t.Kind == TreeKind.Cherry ? 15 : 4;
                for (int k = 0; k < m; k++)
                {
                    Vector2 q = b + rnd.InDisc() * (t.CanopyRadius * (t.Kind == TreeKind.Cherry ? 1.35f : 1.05f));
                    if (!l.Contains(q, 0.4f) || Terrain.WaterSurface(q, out _) || Terrain.SlopeDeg(q.X, q.Y) > 9f) continue;
                    Add(new SceneryItem { Kind = PropKind.Clump, Slot = "Clump_" + litter, Seed = 6000 + (int)litter * 100 + rnd.Int(6), Pos = G(q, 0f), Clump = litter, Yaw = rnd.Range(0f, 360f), Scale = rnd.Range(0.85f, 1.2f), Inside = true }, 0f);
                }
            }
            // khe đá bờ hồ, bờ suối, chân thác: dương xỉ, ngọc trâm, cỏ bông
            PondShape pond = Terrain.Pond;
            for (float a = 0f; a < 2f * Pi; a += rnd.Range(0.16f, 0.34f))
            {
                if (pond.BeachFactor(a) > 0.25f) continue;
                Vector2 q = pond.ShorePoint(a, rnd.Range(0.36f, 0.85f));
                AddClump(rnd.Chance(0.45f) ? ClumpKind.Hosta : rnd.Chance(0.5f) ? ClumpKind.Fern : ClumpKind.Wild, q, 0.92f, ref seed, rnd, true, 0.45f, 0.02f);
            }
            float sl = Terrain.StreamLength;
            for (float a = 0.4f; a < sl - 0.3f; a += rnd.Range(0.3f, 0.65f))
            {
                Vector2 c = PolylinePoint(Terrain.Stream, a, out Vector2 d);
                var sd = new Vector2(-d.Y, d.X) * (rnd.Chance(0.5f) ? 1f : -1f);
                AddClump(rnd.Chance(0.5f) ? ClumpKind.Fern : rnd.Chance(0.5f) ? ClumpKind.Hosta : ClumpKind.Wild, c + sd * (Terrain.StreamHalf(a) + rnd.Range(0.24f, 0.6f)), 0.85f, ref seed, rnd, true, 0.45f, 0.02f);
            }
            // vai dốc sân sau: hoa đồng nội + cỏ bông xen đá
            for (float x = l.Min.X + 0.8f; x < l.Max.X - 0.6f; x += rnd.Range(0.4f, 0.9f))
            {
                float n = Fbm(x * 0.4f, 71f, 2, 1759);
                if (n < 0.42f) continue;
                AddClump(n > 0.56f ? ClumpKind.Lavender : rnd.Chance(0.6f) ? ClumpKind.Meadow : ClumpKind.Wild, new Vector2(x, GardenTerrain.TerraceZ(x) + rnd.Range(-0.35f, 0.75f)), 0.95f, ref seed, rnd);
            }
            // chân đồ cảnh (đèn đá, thùng nước, chậu, kệ củi, nhà chim) + 4 góc cầu gỗ: vài khóm nép vào cho món như mọc lên từ vườn
            foreach (DressingSpot d in GardenSpots.Dressing)
            {
                bool shade = d.Slot == "Garden_StoneLantern" || d.Slot == "Garden_Barrel" || d.Slot == "Garden_WoodPile";
                int n = d.Slot == "Garden_Pots" ? 3 : 5;
                float a0 = rnd.Range(0f, 2f * Pi);
                for (int k = 0; k < n; k++)
                {
                    float a = a0 + k * rnd.Range(0.6f, 1.1f);
                    var o = new Vector2((float)Math.Cos(a), (float)Math.Sin(a));
                    float r = d.Half.X + 0.1f;
                    while (r < 1.2f && d.Contains(d.At + o * r, 0.1f)) r += 0.05f;
                    AddClumpNear(shade ? (rnd.Chance(0.5f) ? ClumpKind.Fern : ClumpKind.Hosta) : k % 2 == 0 ? ClumpKind.Lavender : ClumpKind.Meadow, d.At + o * (r + rnd.Range(0.02f, 0.14f)), rnd.Range(0.62f, 0.85f), ref seed, rnd);
                }
            }
            foreach ((float u, float v, ClumpKind k) in new[] { (-1.32f, 0.86f, ClumpKind.Hosta), (-1.02f, 1.0f, ClumpKind.Fern), (-1.3f, -0.88f, ClumpKind.Wild), (1.22f, 0.9f, ClumpKind.Fern), (1.42f, 0.82f, ClumpKind.Hosta), (1.18f, -0.92f, ClumpKind.Hosta), (0.92f, -0.98f, ClumpKind.Fern) })
                AddClumpNear(k, GardenSpots.Bridge + new Vector2(u, v), 0.8f, ref seed, rnd);
            // khu tưởng niệm, trước nhà: dải hoa riêng
            GardenZone mem = l.Get(ZoneType.Memorial);
            if (mem != null)
                for (int k = 0; k < 14; k++)
                {
                    float a = 2.4f + k * 0.26f;
                    AddClump(k % 3 == 0 ? ClumpKind.Meadow : ClumpKind.Lavender, mem.Center + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * (mem.Radius + rnd.Range(0.25f, 0.6f)), 0.9f, ref seed, rnd);
                }
            // đồng cỏ ngoài rào: từng mảng hoa đồng nội + cỏ bông, thưa dần ra xa
            for (int tries = 0, n = 0; tries < 2600 && n < 230; tries++)
            {
                float a = rnd.Range(0f, 2f * Pi), d = 11f + 21f * rnd.Next() * (0.35f + 0.65f * rnd.Next());
                var q = new Vector2((float)Math.Cos(a) * d, (float)Math.Sin(a) * d * 1.12f);
                float f = Fbm(q.X * 0.13f + 7f, q.Y * 0.13f, 2, 1777);
                if (f < 0.5f) continue;
                if (AddClump(f > 0.62f ? ClumpKind.Meadow : rnd.Chance(0.3f) ? ClumpKind.Meadow : ClumpKind.Wild, q, 1.2f, ref seed, rnd, false, 0.45f)) n++;
            }
        }

        /// <summary>Độ râm 0..1 tại q (dưới tán cây trong vườn).</summary>
        private float Shade(Vector2 q)
        {
            float s = 0f;
            foreach (TreeSpot t in Trees) s = Math.Max(s, 1f - Smooth(t.CanopyRadius * 0.55f, t.CanopyRadius * 1.1f, Vector2.Distance(q, new Vector2(t.Base.X, t.Base.Z))));
            return s;
        }

        private void PlaceMushrooms()
        {
            var rnd = new SceneryRng(1031);
            int seed = 5000;
            foreach (TreeSpot t in Trees)
            {
                if (t.Kind != TreeKind.Oak && t.Kind != TreeKind.Birch && t.Kind != TreeKind.Pine) continue;
                int n = 1 + rnd.Int(3);
                for (int i = 0; i < n; i++)
                {
                    float a = rnd.Range(0f, 6.28f);
                    Vector2 q = new Vector2(t.Base.X, t.Base.Z) + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * rnd.Range(t.TrunkRadius + 0.25f, t.TrunkRadius + 0.7f);
                    if (!Terrain.Layout.Contains(q, 0.3f) || PathDistance(q) < 0.4f) continue;
                    Add(new SceneryItem { Kind = PropKind.Mushroom, Slot = "Plant_Mushroom", Seed = seed++, Pos = G(q, -0.005f), Yaw = rnd.Range(0f, 360f), Scale = rnd.Range(0.8f, 1.2f), Inside = true }, 0f);
                }
            }
        }

        // ------------------------------------------------------------------ chỗ không mọc cỏ

        /// <summary>Có vật che (gốc cây, đá, nhà, bụi) ở q không — cỏ không mọc xuyên qua.</summary>
        public bool Covered(Vector2 q)
        {
            foreach (SceneryItem it in Items)
            {
                float r;
                switch (it.Kind)
                {
                    case PropKind.Tree: r = (it.Model != null ? it.Model.TrunkRadius : 0.2f) + 0.12f; break;
                    case PropKind.Rock: r = Math.Max(it.Size.X, it.Size.Z) * 0.42f; break;
                    case PropKind.SteppingStone: r = it.Scale * 0.42f; break;
                    case PropKind.House: r = 0f; break;
                    case PropKind.Bush: r = it.Scale * 0.55f; break;
                    default: continue;
                }
                if (Math.Abs(q.X - it.Pos.X) > r || Math.Abs(q.Y - it.Pos.Z) > r) continue;
                if (Vector2.Distance(q, new Vector2(it.Pos.X, it.Pos.Z)) < r) return true;
            }
            if (GardenTerrain.OnBridge(q, 0.06f)) return true;
            foreach (DressingSpot d in GardenSpots.Dressing)
                if (d.Contains(q, 0.02f)) return true;
            if (HousePos != default && q.X - HousePos.X > -1.5f && q.X - HousePos.X < 1.75f && Math.Abs(q.Y - HousePos.Z) < 1.42f) return true;   // nhà HouseYaw 0: cửa nhìn +X
            return false;
        }
    }
}
