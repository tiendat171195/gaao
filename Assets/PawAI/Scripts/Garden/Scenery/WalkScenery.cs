using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading.Tasks;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    /// <summary>Cảnh 1 tuyến đi dạo đã dựng (toạ độ của <see cref="WalkMap"/>: cổng vườn = gốc, đường đi về phía +Z).</summary>
    public sealed class WalkScene
    {
        public const float TileSize = 24f, GrassChunk = 8f, PropCell = 16f;

        public WalkMap Map;

        /// <summary>Mặt đất mịn quanh tuyến, chia ô (bật / tắt theo khoảng cách camera). Vật liệu Terrain.</summary>
        public readonly List<MeshData> Ground = new List<MeshData>();

        /// <summary>Đồi xa bao quanh (lưới thưa, nằm thấp hơn ô mịn 1 chút ở chỗ chồng nhau).</summary>
        public MeshData FarGround;

        /// <summary>Mặt suối (dải theo lòng suối: R = độ sâu, G = bọt, B = tốc độ chảy, UV.x = quãng dọc suối) + thác ở nguồn suối + mặt ao.</summary>
        public MeshData Stream, Falls, Pond;

        /// <summary>Ao của cảnh: mặt nước soi vòng bờ (tuyến đi dạo lấy theo Map, công viên tự ghi).</summary>
        public Vector2 PondCenter;
        public float PondLevel, PondRadius;

        /// <summary>Cảnh nhìn xa từ mỏm đá mây (hồ, ruộng bậc thang, xóm nhỏ): chỉ vẽ khi camera ở quanh đỉnh đồi.</summary>
        public readonly List<MeshData> Vista = new List<MeshData>();

        /// <summary>Miệng ống khói mấy mái nhà bên hồ.</summary>
        public readonly List<Vector3> Smoke = new List<Vector3>();

        /// <summary>Giữa ô kính cửa sổ của xóm nhà ven hồ: đêm tỏa sáng ấm + in vệt vàng xuống mặt hồ.</summary>
        public readonly List<Vector3> Windows = new List<Vector3>();

        /// <summary>Cầu gỗ, ghế, biển chỉ đường, đèn lồng, cổng + rào vườn, nhà gỗ, cầu ao (vật liệu Solid / Glow): mỗi món 1 lưới, khuất camera thì khỏi vẽ.</summary>
        public readonly List<MeshData> Structures = new List<MeshData>();

        /// <summary>Cây, bụi, đá, hoa, nấm, lau, lá súng, đá bước (model ngoài cùng ô nếu có, không thì dựng bằng code).</summary>
        public readonly List<SceneryItem> Items = new List<SceneryItem>();

        /// <summary>Cỏ theo khúc GrassChunk m: mới chọn chỗ từng khóm, lá dựng khi camera tới gần.</summary>
        public readonly List<WalkGrassPatch> Grass = new List<WalkGrassPatch>();

        /// <summary>Vật cản tròn (x, z, bán kính): gốc cây, đá, biển, cột đèn → bé không đi xuyên khi rẽ ra cỏ.</summary>
        public readonly List<Vector3> Blockers = new List<Vector3>();

        /// <summary>Chỗ bày đồ theo mùa ven đường (G118). Seed = món thứ mấy trong 4 món của mùa.</summary>
        public readonly List<WalkPlacement> SeasonSpots = new List<WalkPlacement>();

        /// <summary>Ghế gỗ ven đường (bé nhảy lên ngồi) theo Id góc nhỏ.</summary>
        public readonly Dictionary<int, WalkSeat> Seats = new Dictionary<int, WalkSeat>();

        /// <summary>Biển chỉ đường ở ngã rẽ (theo Id ngã rẽ): chân cột + hướng 2 lối.</summary>
        public readonly Dictionary<int, Vector3> Signs = new Dictionary<int, Vector3>();

        /// <summary>Đèn lồng trên cột dọc đường (tâm hộp đèn): tối thì toả quầng sáng ấm.</summary>
        public readonly List<Vector3> Lamps = new List<Vector3>();

        /// <summary>Mốc 7: chỗ đặt model ngoài của đồ trên đường (ghế, đèn, biển, rào, sen, gốc rêu, hoa dại) thay bản code.</summary>
        public readonly List<WalkPlacement> Placements = new List<WalkPlacement>();

        /// <summary>Bóng râm mềm trên đất (x, z, bán kính, độ đậm): gốc cây, bụi, đá — thay cho bóng đổ nội bộ mà điện thoại không tính nổi.</summary>
        public readonly List<Vector4> Shades = new List<Vector4>();

        private Dictionary<long, List<int>> _blockGrid, _shadeGrid;

        public float HeightAt(float x, float z) => Map != null ? Map.Height(x, z) : ParkMap.Height(x, z);

        /// <summary>Mặt trên cùng ở (x, z): mặt nước nếu có nước, không thì mặt đất.</summary>
        public float TopAt(float x, float z)
        {
            if (Map != null) return Map.Water(x, z, out float y) ? y : Map.Height(x, z);
            float h = ParkMap.Height(x, z);
            return Vector2.Distance(new Vector2(x, z), PondCenter) < PondRadius * 1.1f ? Math.Max(h, PondLevel) : h;
        }

        /// <param name="benches">Tính cả ghế gỗ (máy quay thì không: bé đang ngồi ngay trên ghế).</param>
        public bool Blocked(Vector2 p, float pad = 0.25f, bool benches = true)
        {
            if (benches)
                foreach (WalkSeat s in Seats.Values)
                    if (WalkBench.Distance(s.Spot, p) < pad) return true;
            if (_blockGrid == null) return false;
            int cx = (int)Math.Floor(p.X / 4f), cz = (int)Math.Floor(p.Y / 4f);
            for (int x = cx - 1; x <= cx + 1; x++)
                for (int z = cz - 1; z <= cz + 1; z++)
                {
                    if (!_blockGrid.TryGetValue(Key(x, z), out List<int> list)) continue;
                    foreach (int i in list)
                    {
                        Vector3 b = Blockers[i];
                        if (Vector2.Distance(p, new Vector2(b.X, b.Y)) < b.Z + pad) return true;
                    }
                }
            return false;
        }

        /// <summary>Độ râm 0..0,6 của đất ở `p` (gốc cây, bụi, đá che nắng).</summary>
        public float Shade(Vector2 p)
        {
            if (_shadeGrid == null || !_shadeGrid.TryGetValue(Key((int)Math.Floor(p.X / 4f), (int)Math.Floor(p.Y / 4f)), out List<int> list)) return 0f;
            float light = 1f;
            foreach (int i in list)
            {
                Vector4 s = Shades[i];
                float d = Vector2.Distance(p, new Vector2(s.X, s.Y));
                if (d < s.Z) light *= 1f - s.W * Smooth(s.Z, s.Z * 0.2f, d);
            }
            return Math.Min(0.6f, 1f - light);
        }

        private static long Key(int x, int z) => ((long)x << 32) ^ (uint)z;

        private static void Index(Dictionary<long, List<int>> grid, int i, float cx, float cz, float r)
        {
            int x0 = (int)Math.Floor((cx - r) / 4f), x1 = (int)Math.Floor((cx + r) / 4f), z0 = (int)Math.Floor((cz - r) / 4f), z1 = (int)Math.Floor((cz + r) / 4f);
            for (int x = x0; x <= x1; x++)
                for (int z = z0; z <= z1; z++)
                {
                    long k = Key(x, z);
                    if (!grid.TryGetValue(k, out List<int> list)) grid[k] = list = new List<int>();
                    list.Add(i);
                }
        }

        internal void IndexBlockers()
        {
            _blockGrid = new Dictionary<long, List<int>>();
            for (int i = 0; i < Blockers.Count; i++) Index(_blockGrid, i, Blockers[i].X, Blockers[i].Y, Blockers[i].Z);
            _shadeGrid = new Dictionary<long, List<int>>();
            for (int i = 0; i < Shades.Count; i++) Index(_shadeGrid, i, Shades[i].X, Shades[i].Y, Shades[i].Z);
        }
    }

    /// <summary>1 ghế gỗ: chỗ đặt, độ cao mặt ghế và phần mặt ghế ngồi được (m từ tâm, theo hướng ghế quay mặt; `Back` = mặt trước lưng tựa).</summary>
    public struct WalkSeat
    {
        public WalkSpot Spot;
        public float Y, Back, Front;

        /// <summary>Tâm mặt ghế (toạ độ cảnh).</summary>
        public Vector3 At => new Vector3(Spot.At.X, Y, Spot.At.Y);
    }

    /// <summary>
    /// 1 món có model ngoài đặt trên đường (ô PropCatalog nhóm Walk). Yaw: độ, quay quanh Y kiểu Unity (0 = mặt trước model nhìn −Z
    /// như ở vườn). Length > 0: giãn trục X tới đúng chiều dài (đoạn rào).
    /// </summary>
    public struct WalkPlacement
    {
        public string Slot;
        public Vector3 Pos;
        public float Yaw;
        public float Length;
        public int Seed;

        /// <summary>Yaw để mặt trước model nhìn theo hướng `face` (toạ độ bản đồ: X, Y = z thế giới).</summary>
        public static float YawFacing(Vector2 face) => (float)(Math.Atan2(-face.X, -face.Y) * 180.0 / Math.PI);

        /// <summary>Yaw để trục X của model chạy dọc hướng `along`.</summary>
        public static float YawAlong(Vector2 along) => (float)(Math.Atan2(-along.Y, along.X) * 180.0 / Math.PI);
    }

    /// <summary>
    /// Dựng cảnh tuyến "Đồi Cỏ và Suối" (C# thuần, tất định). 23/12 làm lại (Dat: "cảnh đẹp hơn. Thật hơn, mang tính khám phá chữa lành"): đường mòn hẹp len giữa cỏ hoa,
    /// mỗi khúc một cảnh riêng theo <see cref="WalkZones"/>, tán cây che trên đầu, vách thác ở nguồn suối, 8 chốn nhỏ ẩn sau lối cỏ rạp.
    /// Các phần: đồ gỗ đá (file này), mặt đất (WalkGround.cs), nước (WalkWater.cs), cỏ (WalkGrass.cs), cây hoa từng cảnh (WalkPlants.cs), chốn nhỏ (WalkNookProps.cs).
    /// </summary>
    public static partial class WalkScenery
    {
        /// <summary>Các ô model ngoài của đồ trên đường (thiếu file nào thì món đó dựng bằng code như cũ).</summary>
        public static readonly string[] ModelSlots =
        {
            "Walk_Bench", "Walk_Lantern", "Walk_Signpost", "Walk_Fence", "Walk_Lotus", "Walk_MossStump", "Walk_Dandelion",
            "Walk_CatShrine", "Walk_HollowTree", "Walk_Pergola",
        };

        /// <summary>Vùng mặt đất mịn (ngoài vùng này là đồi xa lưới thưa).</summary>
        public const float InX0 = -104f, InX1 = 94.4f, InZ0 = -36f, InZ1 = 149.6f;

        private static readonly Vector4 WoodExtra = new Vector4(0.08f, 0f, 0.75f, Shapes.Grain);

        /// <summary>Dựng cảnh. `models` = các ô đang có file model (ô trong <see cref="ModelSlots"/> có file thì chỉ ghi chỗ đặt, không dựng code).</summary>
        public static WalkScene Build(WalkMap map, ICollection<string> models = null)
        {
            var s = new WalkScene { Map = map, PondCenter = map.PondCenter, PondLevel = map.PondLevel, PondRadius = map.PondRadius };
            var b = new Builder(s, models);
            b.Structures();
            b.Plants();
            s.IndexBlockers();
            Parallel.Invoke(() => BuildGround(s), () => s.FarGround = FarGround(s), () =>
            {
                s.Stream = StreamMesh(map);
                s.Falls = FallsMesh(map);
                s.Pond = PondMesh(map);
                BuildVista(s);
            }, () => BuildGrass(s));
            s.Structures.RemoveAll(m => m.IsEmpty);
            foreach (MeshData m in s.Structures) m.RecalculateNormals(false);
            return s;
        }

        // ------------------------------------------------------------------ đặt đồ

        private sealed partial class Builder
        {
            private readonly WalkScene _s;
            private readonly WalkMap _m;
            private readonly SceneryRng _rnd = new SceneryRng(9100);
            private MeshData _st;
            private readonly ICollection<string> _models;
            private int _seed = 9000;

            public Builder(WalkScene s, ICollection<string> models)
            {
                _s = s;
                _m = s.Map;
                _models = models;
            }

            private bool Has(string slot) => _models != null && _models.Contains(slot);

            /// <summary>Bắt đầu 1 món mới: các khối dựng tiếp theo vào lưới riêng này.</summary>
            private void Begin(string name) => _s.Structures.Add(_st = new MeshData(name));

            private void Shade(Vector2 q, float r, float k) => _s.Shades.Add(new Vector4(q.X, q.Y, r, k));

            private void Place(string slot, Vector3 pos, float yaw, float length = 0f) =>
                _s.Placements.Add(new WalkPlacement { Slot = slot, Pos = pos, Yaw = yaw, Length = length, Seed = _seed++ });

            private float H(Vector2 q) => _m.Height(q.X, q.Y);
            private Vector3 G(Vector2 q, float dy = 0f) => new Vector3(q.X, H(q) + dy, q.Y);
            private float PathD(Vector2 q) => _m.PathDistance(q.X, q.Y, 30f);

            /// <summary>Cách MÉP đường mòn bao nhiêu mét (âm = nằm trên đường).</summary>
            private float Off(Vector2 q)
            {
                float d = _m.PathDistance(q.X, q.Y, 30f, out int edge, out float s);
                return edge < 0 ? d : d - _m.PathHalf(edge, s);
            }

            private float TrailD(Vector2 q) => _m.TrailDistance(q.X, q.Y, 6f);

            private bool Dry(Vector2 q, float margin)
            {
                if (_m.Water(q.X, q.Y, out _)) return false;
                float ds = _m.StreamDistance(q.X, q.Y, 6f, out float along);
                if (ds < 6f && ds < _m.StreamHalfAt(along) + margin) return false;
                return Vector2.Distance(q, _m.PondCenter) > _m.PondEdge(q.X, q.Y) + margin;
            }

            private bool NearSpotLook(Vector2 q, float r)
            {
                foreach (WalkSpot p in _m.Spots)
                    if (Vector2.Distance(q, p.At) < r) return true;
                return false;
            }

            private void Block(Vector2 q, float r) => _s.Blockers.Add(new Vector3(q.X, q.Y, r));

            private bool Clear(Vector2 q, float r)
            {
                foreach (Vector3 b in _s.Blockers)
                    if (Vector2.Distance(q, new Vector2(b.X, b.Y)) < b.Z + r) return false;
                return true;
            }

            private void Add(SceneryItem it, float block)
            {
                _s.Items.Add(it);
                if (block > 0f) Block(new Vector2(it.Pos.X, it.Pos.Z), block);
            }

            // ---------------------------------------------------------- công trình

            public void Structures()
            {
                Gate();
                foreach (WalkCrossing c in _m.Crossings)
                    if (c.Bridge) Bridge(c);
                    else SteppingStones(c);
                foreach (WalkSpot p in _m.Spots)
                    if (p.Rest) Bench(p);
                foreach (WalkFork f in _m.Forks) Sign(f);
                foreach (WalkDeck d in _m.Decks) Pier(d);
                NookStructures();
                Lanterns();
                MeadowFence();
            }

            /// <summary>Cổng vườn nhà: 2 cột đèn + xà, rào chạy 2 bên, nhà gỗ + vài cây trong vườn phía sau (lúc về nhà thấy).</summary>
            private void Gate()
            {
                Begin("WalkGate");
                foreach (float sx in new[] { -1.15f, 1.15f })
                {
                    var q = new Vector2(sx, -1.2f);
                    StructureGen.GatePost(_st, G(q), _seed++);
                    Block(q, 0.22f);
                }
                Matrix4x4 beam = Matrix4x4.CreateTranslation(new Vector3(0f, H(new Vector2(0f, -1.2f)) + 1.95f, -1.2f));
                Shapes.RoundedBox(_st, SceneryMat.Solid, beam, new Vector3(2.7f, 0.14f, 0.16f), Wood(StructureGen.WoodPost, 77), 0.02f, WoodExtra);
                // rào vườn: từ 2 cột ra 2 bên rồi vòng về phía nam
                FenceRun(new[] { new Vector2(-1.45f, -1.2f), new Vector2(-14f, -1.6f), new Vector2(-22f, -4f), new Vector2(-24f, -16f) }, 2.1f);
                FenceRun(new[] { new Vector2(1.45f, -1.2f), new Vector2(14f, -1.6f), new Vector2(22f, -4f), new Vector2(24f, -16f) }, 2.1f);
                // nhà gỗ (cửa nhìn +X về phía cổng) + cây trong vườn
                Begin("WalkCottage");
                StructureModel hut = StructureGen.Cottage(41);
                var hutAt = new Vector2(-9f, -11f);
                _st.Append(hut.Mesh, Matrix4x4.CreateTranslation(G(hutAt, -0.05f)));
                Block(hutAt, 1.7f);
                Tree(new Vector2(8f, -9f), TreeKind.Apple, 1.05f);
                Tree(new Vector2(15f, -13f), TreeKind.Cherry, 1.0f);
                Tree(new Vector2(-17f, -8f), TreeKind.Apple, 0.95f);
                for (int i = 0; i < 26; i++)
                {
                    var q = new Vector2(_rnd.Range(-20f, 20f), _rnd.Range(-14f, -3f));
                    if (Math.Abs(q.X) < 2.5f) continue;
                    Flower(q, _rnd.Chance(0.5f) ? FlowerKind.Daisy : FlowerKind.Poppy);
                }
            }

            private void FenceRun(Vector2[] pts, float spacing)
            {
                bool model = Has("Walk_Fence");
                for (int i = 0; i + 1 < pts.Length; i++)
                {
                    float len = Vector2.Distance(pts[i], pts[i + 1]);
                    int n = Math.Max(1, (int)Math.Round(len / spacing));
                    for (int k = 0; k < n; k++)
                    {
                        Vector2 a = Vector2.Lerp(pts[i], pts[i + 1], k / (float)n), b = Vector2.Lerp(pts[i], pts[i + 1], (k + 1f) / n);
                        if (model)   // 1 đoạn rào model giữa 2 cột, giãn đúng chiều dài, chân bám đất thấp hơn
                        {
                            Vector2 mid = (a + b) * 0.5f;
                            Place("Walk_Fence", G(mid, Math.Min(H(a), H(b)) - H(mid) - 0.03f), WalkPlacement.YawAlong(b - a), Vector2.Distance(a, b));
                        }
                        else
                        {
                            StructureGen.FencePost(_st, G(a), _seed++);
                            StructureGen.FenceRails(_st, G(a), G(b), _seed++);
                        }
                        Block(a, 0.12f);
                    }
                }
                if (!model) StructureGen.FencePost(_st, G(pts[pts.Length - 1]), _seed++);
            }

            /// <summary>Hàng rào gỗ cũ chạy dọc đồng cỏ hoa (phía đông đoạn đầu) và rặng dã quỳ cuối dốc.</summary>
            private void MeadowFence()
            {
                Begin("WalkFence");
                foreach ((int edge, float s0, float s1, float side) in new[] { (0, 27.5f, 46f, 3.4f), (5, 65f, 84f, -1.75f) })
                {
                    WalkEdge e = _m.Edges[edge];
                    var pts = new List<Vector2>();
                    for (float s = s0; s <= s1; s += 2.2f)
                    {
                        Vector2 p = e.Point(s, out Vector2 dir);
                        pts.Add(p + new Vector2(dir.Y, -dir.X) * side);
                    }
                    FenceRun(pts.ToArray(), 2.2f);
                }
            }

            /// <summary>Cầu gỗ vồng qua suối: ván ngang theo mặt cầu, 2 tay vịn uốn theo vòm, cột chống 2 đầu.</summary>
            private void Bridge(WalkCrossing c)
            {
                Begin("WalkBridge");
                Vector2 d = c.B - c.A;
                float len = d.Length();
                Vector2 dir = d / len, side = new Vector2(-dir.Y, dir.X);
                float ext = 0.8f;   // cầu dài thêm mỗi đầu cho chân cầu bám bờ
                var a = c.A - dir * ext;
                float total = len + 2f * ext;
                float yaw = (float)Math.Atan2(-dir.Y, dir.X);
                int planks = (int)(total / 0.26f);
                float Deck(float u)   // u: 0..total từ a
                {
                    float t = (u - ext) / len;
                    if (t < 0f || t > 1f)
                    {
                        Vector2 q = a + dir * u;
                        float tc = Clamp01(t);
                        return Math.Max(H(q) + 0.08f, _m.BridgeDeck(c, tc) - Math.Abs(t - tc) * len * 0.35f);
                    }
                    return _m.BridgeDeck(c, t);
                }
                for (int i = 0; i < planks; i++)
                {
                    float u = (i + 0.5f) * total / planks;
                    Vector2 q = a + dir * u;
                    float y = Deck(u) - 0.04f;
                    float slope = (Deck(Math.Min(total, u + 0.15f)) - Deck(Math.Max(0f, u - 0.15f))) / 0.3f;
                    Vector4 col = Pal.Vary(StructureGen.WoodRail, _rnd.Range(-0.5f, 0.5f), 0.04f, 0.12f);
                    Matrix4x4 xf = Matrix4x4.CreateRotationX(0f) * Matrix4x4.CreateRotationZ((float)Math.Atan(slope)) * Matrix4x4.CreateRotationY(yaw) *
                                   Matrix4x4.CreateTranslation(new Vector3(q.X, y, q.Y));
                    // ván: dài theo bề ngang cầu (trục Z của khung sau khi xoay = side)
                    Shapes.RoundedBox(_st, SceneryMat.Solid, xf, new Vector3(0.23f, 0.06f, c.Width * (0.94f + _rnd.Range(0f, 0.08f))), Wood(col, _seed++), 0.012f, WoodExtra);
                }
                foreach (float sg in new[] { -1f, 1f })
                {
                    var rail = new List<Vector3>();
                    var beamPts = new List<Vector3>();
                    var radii = new List<float>();
                    var beamR = new List<float>();
                    for (int i = 0; i <= 16; i++)
                    {
                        float u = i * total / 16f;
                        Vector2 q = a + dir * u + side * (sg * (c.Width * 0.5f - 0.04f));
                        float y = Deck(u);
                        rail.Add(new Vector3(q.X, y + 0.72f, q.Y));
                        beamPts.Add(new Vector3(q.X, y - 0.12f, q.Y));
                        radii.Add(0.045f);
                        beamR.Add(0.07f);
                    }
                    Shapes.Tube(_st, SceneryMat.Solid, rail, radii, 8, Wood(StructureGen.WoodLight, _seed++), true, true, 0f, 0f, WoodExtra);
                    Shapes.Tube(_st, SceneryMat.Solid, beamPts, beamR, 8, Wood(StructureGen.WoodPost, _seed++), true, true, 0f, 0f, WoodExtra);
                    for (int i = 0; i <= 5; i++)
                    {
                        float u = i * total / 5f;
                        Vector2 q = a + dir * u + side * (sg * (c.Width * 0.5f - 0.04f));
                        float y = Deck(u);
                        float floor = Math.Min(H(q), y) - 0.3f;
                        Shapes.Tube(_st, SceneryMat.Solid, new[] { new Vector3(q.X, floor, q.Y), new Vector3(q.X, y + 0.78f, q.Y) }, new[] { 0.06f, 0.055f }, 8,
                                    Wood(StructureGen.WoodPost, _seed++), true, true, 0f, 0f, WoodExtra);
                    }
                }
            }

            /// <summary>Đá bước qua suối: phiến đá phẳng cách nhau ~0,55 m, nhô trên mặt nước.</summary>
            private void SteppingStones(WalkCrossing c)
            {
                float len = Vector2.Distance(c.A, c.B);
                int n = Math.Max(3, (int)Math.Round(len / 0.55f));
                Vector2 dir = Vector2.Normalize(c.B - c.A), side = new Vector2(-dir.Y, dir.X);
                for (int i = 0; i <= n; i++)
                {
                    Vector2 q = Vector2.Lerp(c.A, c.B, i / (float)n) + side * ((i % 2 == 0 ? 1f : -1f) * _rnd.Range(0.04f, 0.12f));
                    _m.StreamDistance(q.X, q.Y, 5f, out float along);
                    float y = Math.Max(_m.StreamLevelAt(along) + 0.02f, H(q) + 0.01f);
                    Add(new SceneryItem { Kind = PropKind.SteppingStone, Slot = "Stone_Step", Seed = _seed++, Pos = new Vector3(q.X, y, q.Y), Yaw = _rnd.Range(0f, 360f), Scale = _rnd.Range(0.5f, 0.62f) }, 0f);
                }
                // đá cuội lớn 2 bên chỗ lội
                for (int k = 0; k < 6; k++)
                {
                    Vector2 q = Vector2.Lerp(c.A, c.B, _rnd.Range(0.1f, 0.9f)) + side * ((k % 2 == 0 ? 1f : -1f) * _rnd.Range(0.9f, 2f));
                    if (PathD(q) < 1.2f) continue;
                    Rock(q, _rnd.Range(0.25f, 0.5f), 0.8f, 0.3f, 0.35f, false);
                }
            }

            /// <summary>Ghế gỗ ngắm cảnh: mặt ghế ở chỗ bé ngồi (At), quay mặt về hướng nhìn (Look), tựa lưng phía sau.</summary>
            private void Bench(WalkSpot p)
            {
                Vector2 f = Vector2.Normalize(p.Look - p.At), r = new Vector2(f.Y, -f.X);
                float y0 = H(p.At);
                float yaw = (float)Math.Atan2(-r.Y, r.X);   // trục X của ghế dọc theo r
                const float seat = 0.44f;
                Matrix4x4 Frame(Vector2 q, float y) => Matrix4x4.CreateRotationY(yaw) * Matrix4x4.CreateTranslation(new Vector3(q.X, y, q.Y));
                bool model = Has("Walk_Bench");
                if (model) Place("Walk_Bench", new Vector3(p.At.X, y0 - 0.02f, p.At.Y), WalkPlacement.YawFacing(f));   // ghế quay mặt ra cảnh
                else BenchMesh(p, f, r, y0, seat, Frame);
                _s.Seats[p.Id] = new WalkSeat
                {
                    Spot = p, Y = y0 + seat + 0.03f,
                    Back = model ? WalkBench.SeatBack : WalkBench.CodeSeatBack, Front = model ? WalkBench.SeatFront : WalkBench.CodeSeatFront,
                };
                // hoa nhỏ quanh chân ghế
                for (int i = 0; i < 8; i++)
                {
                    Vector2 q = p.At + r * _rnd.Range(-1.4f, 1.4f) - f * _rnd.Range(0.5f, 1.2f);
                    Flower(q, i % 3 == 0 ? FlowerKind.Lavender : FlowerKind.Daisy);
                }
            }

            private void BenchMesh(WalkSpot p, Vector2 f, Vector2 r, float y0, float seat, Func<Vector2, float, Matrix4x4> Frame)
            {
                Begin("WalkBench");
                for (int i = 0; i < 3; i++)   // 3 ván mặt ghế
                {
                    Vector2 q = p.At + f * ((i - 1) * 0.15f) - f * 0.02f;
                    Shapes.RoundedBox(_st, SceneryMat.Solid, Frame(q, y0 + seat), new Vector3(1.6f, 0.05f, 0.13f), Wood(Pal.Vary(StructureGen.WoodRail, i * 0.3f - 0.3f), _seed++), 0.012f, WoodExtra);
                }
                for (int i = 0; i < 2; i++)   // 2 ván tựa
                {
                    Vector2 q = p.At - f * 0.27f;
                    Matrix4x4 xf = Matrix4x4.CreateRotationX(-0.18f) * Frame(q, y0 + seat + 0.2f + i * 0.17f);
                    Shapes.RoundedBox(_st, SceneryMat.Solid, xf, new Vector3(1.6f, 0.11f, 0.04f), Wood(StructureGen.WoodRail, _seed++), 0.012f, WoodExtra);
                }
                foreach (float sx in new[] { -0.66f, 0.66f })
                    foreach (float sz in new[] { -0.18f, 0.16f })
                    {
                        Vector2 q = p.At + r * sx + f * sz;
                        float top = sz < 0f ? seat + 0.55f : seat;
                        Shapes.RoundedBox(_st, SceneryMat.Solid, Frame(q, H(q) + top * 0.5f - 0.05f), new Vector3(0.07f, top + 0.1f, 0.07f), Wood(StructureGen.WoodPost, _seed++), 0.01f, WoodExtra);
                    }
            }

            /// <summary>Biển gỗ ở ngã rẽ: cột + 2 tấm mũi tên chỉ theo 2 lối.</summary>
            private void Sign(WalkFork f)
            {
                Vector2 node = _m.Nodes[f.Node].At;
                Vector2 sum = Vector2.Zero;
                var dirs = new List<Vector2>();
                foreach (int e in f.Edges)
                {
                    Vector2 d = Vector2.Normalize(_m.Edges[e].Point(5f) - node);
                    dirs.Add(d);
                    sum += d;
                }
                Vector2 at = node + Vector2.Normalize(sum) * 2.4f;
                if (!Dry(at, 0.6f)) at = node - Vector2.Normalize(sum) * 1.8f;
                float y = H(at);
                if (Has("Walk_Signpost")) Place("Walk_Signpost", new Vector3(at.X, y - 0.03f, at.Y), WalkPlacement.YawFacing(node - at));   // mặt biển nhìn về ngã rẽ
                else SignMesh(at, y, dirs);
                Block(at, 0.2f);
                _s.Signs[f.Id] = new Vector3(at.X, y, at.Y);
                for (int i = 0; i < 6; i++) Flower(at + new Vector2(_rnd.Range(-0.6f, 0.6f), _rnd.Range(-0.6f, 0.6f)), FlowerKind.Buttercup);
            }

            private void SignMesh(Vector2 at, float y, List<Vector2> dirs)
            {
                Begin("WalkSign");
                Shapes.RoundedBox(_st, SceneryMat.Solid, Shapes.Place(new Vector3(at.X, y + 0.75f, at.Y)), new Vector3(0.1f, 1.6f, 0.1f), Wood(StructureGen.WoodPost, _seed++), 0.015f, WoodExtra);
                for (int i = 0; i < dirs.Count; i++)
                {
                    Vector2 d = dirs[i];
                    float yaw = (float)Math.Atan2(-d.Y, d.X);
                    var c = new Vector3(at.X + d.X * 0.3f, y + 1.32f - i * 0.24f, at.Y + d.Y * 0.3f);
                    Matrix4x4 xf = Matrix4x4.CreateRotationY(yaw) * Matrix4x4.CreateTranslation(c);
                    Shapes.RoundedBox(_st, SceneryMat.Solid, xf, new Vector3(0.62f, 0.17f, 0.04f), Wood(StructureGen.WoodLight, _seed++), 0.015f, WoodExtra);
                    Matrix4x4 tip = Matrix4x4.CreateRotationY(Pi / 4f) * Matrix4x4.CreateRotationY(yaw) * Matrix4x4.CreateTranslation(c + new Vector3(d.X * 0.31f, 0f, d.Y * 0.31f));
                    Shapes.RoundedBox(_st, SceneryMat.Solid, tip, new Vector3(0.12f, 0.17f, 0.12f), Wood(StructureGen.WoodLight, _seed++), 0.01f, WoodExtra);
                }
            }

            /// <summary>Cột đèn lồng thưa dọc đường (~38 m 1 cột, so le 2 bên), tránh chỗ qua suối, góc nhỏ, ngã rẽ.</summary>
            private void Lanterns()
            {
                int k = 0;
                foreach (WalkEdge e in _m.Edges)
                    for (float s = 14f; s < e.Length - 8f; s += 38f, k++)
                    {
                        Vector2 p = e.Point(s, out Vector2 dir);
                        Vector2 q = p + new Vector2(-dir.Y, dir.X) * (k % 2 == 0 ? 1.35f : -1.35f);
                        if (_m.OnCrossing(p) || !Dry(q, 0.5f) || NearSpotLook(q, 3f) || PathD(q) < 1.1f || TrailD(q) < 1.6f) continue;
                        if (Has("Walk_Lantern")) Place("Walk_Lantern", G(q, -0.05f), WalkPlacement.YawFacing(p - q));   // đèn nhìn ra đường
                        else
                        {
                            Begin("WalkLantern");
                            StructureGen.GatePost(_st, G(q, -0.05f), _seed++);
                        }
                        _s.Lamps.Add(G(q, Has("Walk_Lantern") ? 1.42f : 1.63f));   // ngay giữa ô kính
                        Block(q, 0.16f);
                    }
            }
        }

        private static PaintFn Wood(Vector4 c, int seed) => (p, n) =>
        {
            float v = Fbm(p.X * 2.5f + seed, p.Y * 9f + p.Z * 2.5f, 2, seed);
            return Pal.WithA(Pal.Mul(c, 0.85f + 0.25f * v), 0f);
        };
    }
}
