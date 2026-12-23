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

        /// <summary>Mặt suối (dải theo lòng suối: R = độ sâu, G = bọt, B = tốc độ chảy, UV.x = quãng dọc suối) + mặt ao.</summary>
        public MeshData Stream, Pond;

        /// <summary>Cầu gỗ, ghế, biển chỉ đường, đèn lồng, cổng + rào vườn, nhà gỗ (vật liệu Solid / Glow).</summary>
        public MeshData Structures;

        /// <summary>Cây, bụi, đá, hoa, nấm, lau, lá súng, đá bước (model ngoài cùng ô nếu có, không thì dựng bằng code).</summary>
        public readonly List<SceneryItem> Items = new List<SceneryItem>();

        /// <summary>Cỏ theo khúc GrassChunk m (gần / xa).</summary>
        public readonly List<GrassField.Chunk> Grass = new List<GrassField.Chunk>();

        /// <summary>Vật cản tròn (x, z, bán kính): gốc cây, đá, biển, cột đèn → bé không đi xuyên khi rẽ ra cỏ.</summary>
        public readonly List<Vector3> Blockers = new List<Vector3>();

        /// <summary>Vị trí mặt ghế (bé nhảy lên ngồi) theo Id góc nhỏ.</summary>
        public readonly Dictionary<int, Vector3> Seats = new Dictionary<int, Vector3>();

        /// <summary>Biển chỉ đường ở ngã rẽ (theo Id ngã rẽ): chân cột + hướng 2 lối.</summary>
        public readonly Dictionary<int, Vector3> Signs = new Dictionary<int, Vector3>();

        /// <summary>Đèn lồng trên cột dọc đường (tâm hộp đèn): tối thì toả quầng sáng ấm.</summary>
        public readonly List<Vector3> Lamps = new List<Vector3>();

        /// <summary>Mốc 7: chỗ đặt model ngoài của đồ trên đường (ghế, đèn, biển, rào, sen, gốc rêu, hoa dại) thay bản code.</summary>
        public readonly List<WalkPlacement> Placements = new List<WalkPlacement>();

        private Dictionary<long, List<int>> _blockGrid;

        public float HeightAt(float x, float z) => Map.Height(x, z);

        public bool Blocked(Vector2 p, float pad = 0.25f)
        {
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

        private static long Key(int x, int z) => ((long)x << 32) ^ (uint)z;

        internal void IndexBlockers()
        {
            _blockGrid = new Dictionary<long, List<int>>();
            for (int i = 0; i < Blockers.Count; i++)
            {
                Vector3 b = Blockers[i];
                int x0 = (int)Math.Floor((b.X - b.Z) / 4f), x1 = (int)Math.Floor((b.X + b.Z) / 4f);
                int z0 = (int)Math.Floor((b.Y - b.Z) / 4f), z1 = (int)Math.Floor((b.Y + b.Z) / 4f);
                for (int x = x0; x <= x1; x++)
                    for (int z = z0; z <= z1; z++)
                    {
                        long k = Key(x, z);
                        if (!_blockGrid.TryGetValue(k, out List<int> list)) _blockGrid[k] = list = new List<int>();
                        list.Add(i);
                    }
            }
        }
    }

    /// <summary>
    /// Dựng cảnh tuyến "Đồi Cỏ và Suối" (C# thuần, tất định): thung lũng cỏ có suối uốn qua, gò cỏ gió phía đông, đồi tây có ghế ngắm cảnh,
    /// bìa rừng thông phía bắc, ao nhỏ có liễu ở chân đồi, cổng vườn nhà ở đầu tuyến. Đường mòn đất nện, cầu gỗ vồng + đá bước qua suối,
    /// đèn lồng thưa dọc đường (tối thì sáng), biển gỗ ở ngã rẽ. Cây cao luôn cách đường để camera sau lưng bé không bị chắn.
    /// </summary>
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

    public static class WalkScenery
    {
        /// <summary>Các ô model ngoài của đồ trên đường (thiếu file nào thì món đó dựng bằng code như cũ).</summary>
        public static readonly string[] ModelSlots =
        {
            "Walk_Bench", "Walk_Lantern", "Walk_Signpost", "Walk_Fence", "Walk_Lotus", "Walk_MossStump", "Walk_Dandelion",
        };

        /// <summary>Vùng mặt đất mịn (ngoài vùng này là đồi xa lưới thưa).</summary>
        public const float InX0 = -104f, InX1 = 92f, InZ0 = -36f, InZ1 = 148f;
        private const float Step = 0.8f;

        private static readonly Vector4 WoodExtra = new Vector4(0.08f, 0f, 0.75f, 0f);

        /// <summary>Dựng cảnh. `models` = các ô đang có file model (ô trong <see cref="ModelSlots"/> có file thì chỉ ghi chỗ đặt, không dựng code).</summary>
        public static WalkScene Build(WalkMap map, ICollection<string> models = null)
        {
            var s = new WalkScene { Map = map, Structures = new MeshData("WalkStructures") };
            var b = new Builder(s, models);
            b.Structures();
            b.Plants();
            s.IndexBlockers();
            BuildGround(s);
            s.FarGround = FarGround(s);
            s.Stream = StreamMesh(map);
            s.Pond = PondMesh(map);
            BuildGrass(s);
            s.Structures.RecalculateNormals(false);
            return s;
        }

        // ------------------------------------------------------------------ màu đất

        /// <summary>Màu cỏ + trọng số vân của 1 điểm mặt đất (cỏ / đất đường mòn / sỏi bờ suối / lá kim rừng thông / đá dốc): khuôn đỉnh như <see cref="TerrainMesher.Shade"/>.</summary>
        public static void GroundLook(WalkMap m, float x, float z, float h, float slope, out Vector4 col, out Vector2 uv, out Vector4 extra)
        {
            float n = Fbm(x * 0.3f, z * 0.3f, 3, 811), n2 = Fbm(x * 0.55f, z * 0.55f, 2, 813);
            float big = Fbm(x * 0.035f + 4f, z * 0.035f, 3, 815);
            // đồng cỏ: cùng bảng màu với vườn (23/12 — trước xanh chói, ra khỏi cổng như sang nơi khác); vạt cỏ khô, lên cao khô hơn (đỉnh đồi gió)
            Vector4 grass = Pal.Lerp(TerrainMesher.LushGrass, TerrainMesher.MeadowGreen, Smooth(0.35f, 0.65f, big));
            float hay = Math.Max(Smooth(0.52f, 0.76f, big) * 0.6f, Smooth(4.5f, 8f, h) * 0.45f);
            grass = Pal.Lerp(grass, TerrainMesher.HayGold, hay);
            // rừng thông: nền lá kim nâu xanh
            float pine = Smooth(110f, 124f, z + (n - 0.5f) * 8f);
            grass = Pal.Lerp(grass, Pal.Lerp(TerrainMesher.ForestFloor, Pal.Hex("#5E5236"), n2), pine * 0.8f);
            // xa ngoài thung lũng: xanh đậm hơn (đồi xa)
            float bx = Math.Max(Math.Max(InX0 + 8f - x, x - InX1 + 8f), 0f), bz = Math.Max(Math.Max(InZ0 + 8f - z, z - InZ1 + 8f), 0f);
            grass = Pal.Lerp(grass, Pal.Lerp(TerrainMesher.FarHill, TerrainMesher.MeadowGreen, big), Smooth(0f, 60f, (float)Math.Sqrt(bx * bx + bz * bz)) * 0.6f);
            Vector4 c = Pal.Mul(grass, 0.78f + 0.44f * n);
            float dirt = pine * 0.35f * n2, pebble = 0f, depth = 0f, tone = 0f, dark = 0f;   // rừng thông: đất + lá kim lộ ra giữa cỏ

            // đường mòn: đất nện lẫn sỏi. Trọng số thoải trên 1,7 m (hơn 2 ô lưới) và nhiễu chậm: shader tự cắt mép theo độ cao ngọn cỏ / viên sỏi
            // nên mép lượn mượt; trước dốc gắt + nhiễu dày hơn lưới nên mép gãy răng cưa.
            float dp = m.PathDistance(x, z, 3f);
            float path = Clamp01(0.5f + (0.84f - dp + (n - 0.5f) * 0.5f) / 1.7f);
            if (path > 0f)
            {
                float gravel = Smooth(0.42f, 0.66f, n2) * 0.4f;
                dirt = Math.Max(dirt, path * (1f - gravel));
                pebble = path * gravel;
                dark = 0.2f * pine * path;
            }

            // bờ suối: khúc bãi sỏi rộng, khúc bờ đất hẹp cỏ mọc sát nước (23/12: trước 2 dải sỏi rộng đều nhìn như kênh xây); lòng suối: sỏi ngập nước
            float ds = m.StreamDistance(x, z, WalkMap.StreamSpan, out float along);
            if (ds < WalkMap.StreamSpan)
            {
                float hw = m.StreamHalfAt(along), lvl = m.StreamLevelAt(along);
                float bar = Smooth(0.4f, 0.62f, Fbm(x * 0.14f + 9f, z * 0.14f, 2, 817));
                float bank = Smooth(hw + Lerp(0.8f, 2.7f, bar) + (n - 0.5f) * 0.6f, hw + 0.1f, ds), stone = Math.Max(Lerp(0.3f, 1f, bar), Smooth(hw + 0.1f, hw - 0.25f, ds));
                dirt = Math.Max(dirt * (1f - bank), bank * (1f - stone));
                pebble = Math.Max(pebble, bank * stone);
                tone = -0.45f * bank * (1f - stone);   // đất bờ ẩm
                // dưới nước: shader tự tối + ngả xanh theo độ sâu. Chỉ trong lòng suối: đất ngoài bờ trũng hơn mặt suối vẫn là đất khô
                if (h < lvl) depth = Clamp01((lvl - h) / 0.5f) * Smooth(hw + 0.35f, hw + 0.05f, ds);
                else dark = Math.Max(dark, 0.4f * Smooth(hw + 0.55f, hw, ds));   // dải ướt sát mép
            }
            // bờ ao: cát ẩm rồi bùn
            float dpo = Vector2.Distance(new Vector2(x, z), m.PondCenter);
            if (dpo < m.PondRadius + 2.5f)
            {
                float bank = Smooth(m.PondRadius + 1.4f + n * 0.6f, m.PondRadius - 0.2f, dpo);
                pebble *= 1f - bank;
                dirt = Math.Max(dirt, bank);
                tone = bank * Lerp(0.7f, -0.8f, Smooth(m.PondLevel + 0.1f, m.PondLevel - 0.35f, h));
                if (h < m.PondLevel) depth = Math.Max(depth, Clamp01((m.PondLevel - h) / 0.8f) * Smooth(m.PondRadius + 0.35f, m.PondRadius + 0.05f, dpo));
                else dark = Math.Max(dark, 0.35f * Smooth(m.PondRadius + 0.6f, m.PondRadius, dpo));
            }

            // dốc gắt: đá lộ
            float rock = Smooth(0.55f, 0.95f, slope) * (1f - path);
            dirt *= 1f - rock;
            pebble *= 1f - rock;
            float sum = Math.Max(1f, dirt + pebble + rock);
            col = Pal.WithA(c, dark);
            uv = new Vector2(dirt / sum, rock / sum);
            extra = new Vector4(pebble / sum, depth, tone, Fbm(x * 0.8f + 5f, z * 0.8f, 2, 821));
        }

        private static float Slope(WalkMap m, float x, float z)
        {
            Vector3 n = Normal(m, x, z);
            return (float)Math.Sqrt(n.X * n.X + n.Z * n.Z) / n.Y;
        }

        /// <summary>Pháp tuyến tính từ hàm độ cao: 2 ô đất cạnh nhau cùng pháp tuyến ở mép chung nên không lộ đường nối.</summary>
        private static Vector3 Normal(WalkMap m, float x, float z)
        {
            const float e = 0.5f;
            return Vector3.Normalize(new Vector3(m.Height(x - e, z) - m.Height(x + e, z), 2f * e, m.Height(x, z - e) - m.Height(x, z + e)));
        }

        // ------------------------------------------------------------------ mặt đất

        private static void BuildGround(WalkScene s)
        {
            WalkMap m = s.Map;
            var corners = new List<Vector2>();
            for (float tx = InX0; tx < InX1 - 0.01f; tx += WalkScene.TileSize)
                for (float tz = InZ0; tz < InZ1 - 0.01f; tz += WalkScene.TileSize) corners.Add(new Vector2(tx, tz));
            var tiles = new MeshData[corners.Count];
            Parallel.For(0, tiles.Length, k => tiles[k] = GroundTile(m, corners[k].X, corners[k].Y));   // từng ô đất độc lập: chia cho mọi nhân máy
            s.Ground.AddRange(tiles);
        }

        private static MeshData GroundTile(WalkMap m, float tx, float tz)
        {
            float x1 = Math.Min(InX1, tx + WalkScene.TileSize), z1 = Math.Min(InZ1, tz + WalkScene.TileSize);
            // ô có suối / ao: lưới mịn gấp đôi, đỉnh gần bờ dời đúng lên mép nước → bờ lượn theo dòng, không gãy góc (23/12)
            bool fine = HasWater(m, tx, tz, x1, z1);
            int nx = (int)Math.Round((x1 - tx) / Step) * (fine ? 2 : 1), nz = (int)Math.Round((z1 - tz) / Step) * (fine ? 2 : 1);
            var mesh = new MeshData("WalkGround_" + (int)tx + "_" + (int)tz);
            mesh.Reserve((nx + 1) * (nz + 1), SceneryMat.Terrain, nx * nz * 2);
            for (int j = 0; j <= nz; j++)
                for (int i = 0; i <= nx; i++)
                {
                    var q = new Vector2(tx + (x1 - tx) * i / nx, tz + (z1 - tz) * j / nz);
                    float shore = float.NaN;
                    if (fine && i > 0 && j > 0 && i < nx && j < nz) q = SnapToShore(m, q, Step * 0.27f, out shore);
                    float y = float.IsNaN(shore) ? m.Height(q.X, q.Y) : shore;
                    Vector3 nrm = Normal(m, q.X, q.Y);
                    GroundLook(m, q.X, q.Y, y, (float)Math.Sqrt(nrm.X * nrm.X + nrm.Z * nrm.Z) / nrm.Y, out Vector4 c, out Vector2 uv, out Vector4 ex);
                    mesh.AddVertex(new Vector3(q.X, y, q.Y), nrm, c, uv, ex);
                }
            if (fine) WeldEdges(mesh, nx, nz);
            for (int j = 0; j < nz; j++)
                for (int i = 0; i < nx; i++)
                {
                    int a = j * (nx + 1) + i, b = a + 1, c = a + nx + 1, d = c + 1;
                    mesh.AddQuad(SceneryMat.Terrain, a, c, d, b);
                }
            return mesh;
        }

        private static bool HasWater(WalkMap m, float x0, float z0, float x1, float z1)
        {
            const float pad = 2.5f;
            bool Near(Vector2 p, float r) => p.X > x0 - r && p.X < x1 + r && p.Y > z0 - r && p.Y < z1 + r;
            if (Near(m.PondCenter, m.PondRadius + pad)) return true;
            foreach (Vector2 p in m.Stream)
                if (Near(p, pad)) return true;
            return false;
        }

        /// <summary>Đỉnh lưới cách mép nước dưới `reach` thì dời ngang đúng lên mép (`level` = mực nước ở đó; NaN = giữ nguyên chỗ).</summary>
        private static Vector2 SnapToShore(WalkMap m, Vector2 q, float reach, out float level)
        {
            level = float.NaN;
            float ds = m.StreamDistance(q.X, q.Y, 5f, out float along);
            if (ds < 5f && ds > 1e-3f && along > 0.5f)
            {
                float off = m.StreamHalfAt(along) - ds;
                if (Math.Abs(off) < reach)
                {
                    Vector2 c = PolylinePoint(m.Stream, along, out _);
                    level = m.StreamLevelAt(along) + 0.004f;
                    return q + (q - c) / ds * off;
                }
            }
            float dp = Vector2.Distance(q, m.PondCenter);
            if (dp > 1e-3f && Math.Abs(m.PondRadius - dp) < reach)
            {
                level = m.PondLevel + 0.004f;
                return q + (q - m.PondCenter) / dp * (m.PondRadius - dp);
            }
            return q;
        }

        /// <summary>Ô mịn cạnh ô thưa: đỉnh lẻ trên mép nằm đúng giữa 2 đỉnh chẵn (độ cao, màu, trọng số) nên khít, không hở khe.</summary>
        private static void WeldEdges(MeshData mesh, int nx, int nz)
        {
            void Mid(int v, int a, int b)
            {
                mesh.Pos[v] = (mesh.Pos[a] + mesh.Pos[b]) * 0.5f;
                mesh.Nrm[v] = Vector3.Normalize(mesh.Nrm[a] + mesh.Nrm[b]);
                mesh.Col[v] = (mesh.Col[a] + mesh.Col[b]) * 0.5f;
                mesh.Uv[v] = (mesh.Uv[a] + mesh.Uv[b]) * 0.5f;
                mesh.Extra[v] = (mesh.Extra[a] + mesh.Extra[b]) * 0.5f;
            }
            int w = nx + 1;
            for (int i = 1; i < nx; i += 2)
                foreach (int row in new[] { 0, nz * w }) Mid(row + i, row + i - 1, row + i + 1);
            for (int j = 1; j < nz; j += 2)
                foreach (int col in new[] { 0, nx }) Mid(j * w + col, (j - 1) * w + col, (j + 1) * w + col);
        }

        private const float FarR = 320f, FarCell = 8f;

        /// <summary>Độ cao của lưới đồi xa ở (x, z) — nội suy đúng như mặt lưới thưa, cây xa cắm theo số này mới không lơ lửng.</summary>
        private static float FarSurface(WalkMap m, float x, float z)
        {
            float u = (x + FarR) / FarCell, v = (z - 50f + FarR) / FarCell;
            float x0 = -FarR + (float)Math.Floor(u) * FarCell, z0 = -FarR + (float)Math.Floor(v) * FarCell + 50f, fu = u - (float)Math.Floor(u), fv = v - (float)Math.Floor(v);
            return Lerp(Lerp(m.Raw(x0, z0), m.Raw(x0 + FarCell, z0), fu), Lerp(m.Raw(x0, z0 + FarCell), m.Raw(x0 + FarCell, z0 + FarCell), fu), fv);
        }

        /// <summary>Đồi xa: lưới 8 m tới 320 m, chồng vào mép vùng mịn 1 ô và hạ thấp 0,25 m ở đó (không hở khe).</summary>
        private static MeshData FarGround(WalkScene s)
        {
            WalkMap m = s.Map;
            const float R = FarR, cell = FarCell;
            int n = (int)(2f * R / cell);
            var mesh = new MeshData("WalkFarGround");
            var idx = new int[n + 1, n + 1];
            for (int j = 0; j <= n; j++)
                for (int i = 0; i <= n; i++)
                {
                    float x = -R + i * cell + 0f, z = -R + j * cell + 50f;
                    bool inner = x > InX0 + cell && x < InX1 - cell && z > InZ0 + cell && z < InZ1 - cell;
                    float y = m.Raw(x, z) - (inner || (x >= InX0 - 0.1f && x <= InX1 + 0.1f && z >= InZ0 - 0.1f && z <= InZ1 + 0.1f) ? 0.25f : 0f);
                    GroundLook(m, x, z, y, 0.2f, out Vector4 c, out Vector2 uv, out Vector4 ex);
                    idx[i, j] = mesh.AddVertex(new Vector3(x, y, z), Vector3.UnitY, c, uv, ex);
                }
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    float x0 = -R + i * cell, z0 = -R + j * cell + 50f;
                    // bỏ ô nằm trọn trong vùng mịn (chừa 1 ô chồng mép)
                    if (x0 >= InX0 + cell && x0 + cell <= InX1 - cell && z0 >= InZ0 + cell && z0 + cell <= InZ1 - cell) continue;
                    mesh.AddQuad(SceneryMat.Terrain, idx[i, j], idx[i, j + 1], idx[i + 1, j + 1], idx[i + 1, j]);
                }
            mesh.RecalculateNormals(false);
            return mesh;
        }

        // ------------------------------------------------------------------ nước

        private static MeshData StreamMesh(WalkMap m)
        {
            var mesh = new MeshData("WalkStream");
            float len = m.StreamCum[m.StreamCum.Length - 1];
            const float step = 0.45f;
            const int cols = 5;
            int rows = 0;
            for (float a = 0f; a <= len; a += step)
            {
                Vector2 p = PolylinePoint(m.Stream, a, out Vector2 dir);
                if (p.X > InX1 - 1f) break;
                var side = new Vector2(-dir.Y, dir.X);
                float y = m.StreamLevelAt(a), hw = m.StreamHalfAt(a) + 0.3f;
                float yNext = m.StreamLevelAt(Math.Min(len, a + 2f));
                float speed = 0.4f + Clamp01((y - yNext) / 0.25f) * 1.2f;
                for (int c = 0; c < cols; c++)
                {
                    float u = c / (float)(cols - 1);
                    Vector2 q = p + side * ((u - 0.5f) * 2f * hw);
                    float ground = m.Height(q.X, q.Y);
                    float depth = Clamp01((y - ground) / 0.45f);
                    float foam = Smooth(0.06f, 0f, y - ground) * 0.7f + 0.5f * Smooth(1.5f, 0f, a);
                    foreach (WalkCrossing cr in m.Crossings)
                        if (!cr.Bridge) foam += 0.45f * Smooth(1.6f, 0.3f, SegmentDistance(q, cr.A, cr.B, out _));
                    mesh.AddVertex(new Vector3(q.X, y, q.Y), Vector3.UnitY, new Vector4(depth, Clamp01(foam), speed, 1f), new Vector2(a, u), new Vector4(dir.X, dir.Y, 0f, 0f));   // Extra.xy = hướng chảy (shader nước)
                }
                rows++;
            }
            for (int r = 0; r + 1 < rows; r++)
                for (int c = 0; c + 1 < cols; c++)
                {
                    int a = r * cols + c, b = a + 1, d = a + cols, e = d + 1;
                    mesh.AddTri(SceneryMat.Water, a, e, d);
                    mesh.AddTri(SceneryMat.Water, a, b, e);
                }
            return mesh;
        }

        private static MeshData PondMesh(WalkMap m)
        {
            var mesh = new MeshData("WalkPond");
            const int rings = 10, segs = 56;
            float R = m.PondRadius + 0.6f;
            Vector4 Col(Vector2 q)
            {
                float d = m.PondLevel - m.Height(q.X, q.Y);
                return new Vector4(Clamp01(d / 0.8f), Smooth(0.05f, 0f, d) * 0.6f, 0f, 1f);
            }
            int center = mesh.AddVertex(new Vector3(m.PondCenter.X, m.PondLevel, m.PondCenter.Y), Vector3.UnitY, Col(m.PondCenter), m.PondCenter);
            for (int r = 1; r <= rings; r++)
                for (int k = 0; k < segs; k++)
                {
                    float a = k / (float)segs * 2f * Pi, rr = R * (float)Math.Pow(r / (float)rings, 0.8);
                    Vector2 q = m.PondCenter + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * rr;
                    mesh.AddVertex(new Vector3(q.X, m.PondLevel, q.Y), Vector3.UnitY, Col(q), q);
                }
            for (int k = 0; k < segs; k++) mesh.AddTri(SceneryMat.Water, center, 1 + (k + 1) % segs, 1 + k);
            for (int r = 1; r < rings; r++)
                for (int k = 0; k < segs; k++)
                {
                    int a = 1 + (r - 1) * segs + k, b = 1 + (r - 1) * segs + (k + 1) % segs, c = a + segs, d = b + segs;
                    mesh.AddTri(SceneryMat.Water, a, b, d);
                    mesh.AddTri(SceneryMat.Water, a, d, c);
                }
            return mesh;
        }

        // ------------------------------------------------------------------ cỏ

        private const float GrassStep = 0.42f, GrassReach = 22f, NearBand = 9f;   // xa đường (ngoài NearBand) lưới thưa gấp đôi

        private struct Tuft
        {
            public Vector2 At;
            public Vector3 Root;
            public Vector4 Ground;
            public float Height, Dry;
            public int Seed;
            public bool Tall, Near;
        }

        /// <summary>Rải cỏ: chọn chỗ từng cột song song, chia về khúc theo đúng thứ tự, dựng lá từng khúc song song (như <see cref="GrassField"/>).</summary>
        private static void BuildGrass(WalkScene s)
        {
            WalkMap m = s.Map;
            var xs = new List<float>();
            for (float x = m.Min.X - GrassReach; x < m.Max.X + GrassReach; x += GrassStep) xs.Add(x);
            var columns = new List<Tuft>[xs.Count];
            Parallel.For(0, xs.Count, ix => columns[ix] = GrassColumn(s, ix, xs[ix]));
            var chunks = new Dictionary<(int, int), GrassField.Chunk>();
            var content = new Dictionary<GrassField.Chunk, List<Tuft>>();
            var order = new List<GrassField.Chunk>();
            foreach (List<Tuft> column in columns)
                foreach (Tuft u in column)
                {
                    GrassField.Chunk c = GrassField.At(chunks, u.At, WalkScene.GrassChunk, "WalkGrass");
                    if (!content.TryGetValue(c, out List<Tuft> list))
                    {
                        content[c] = list = new List<Tuft>();
                        order.Add(c);
                    }
                    list.Add(u);
                }
            Parallel.For(0, order.Count, i => GrowGrass(order[i], content[order[i]]));
            s.Grass.AddRange(order);
        }

        private static List<Tuft> GrassColumn(WalkScene s, int ix, float x)
        {
            WalkMap m = s.Map;
            var o = new List<Tuft>();
            int iz = 0;
            for (float z = m.Min.Y - GrassReach; z < m.Max.Y + GrassReach; z += GrassStep, iz++)
            {
                float jx = Rand(ix, iz, 821), jz = Rand(ix, iz, 822);
                var q = new Vector2(x + jx * GrassStep, z + jz * GrassStep);
                float dp = m.PathDistance(q.X, q.Y, GrassReach + 1f);
                if (dp > GrassReach || dp < 0.95f) continue;
                bool inNear = dp < NearBand;
                if (!inNear && (ix % 2 != 0 || iz % 2 != 0)) continue;   // xa đường: lưới thưa
                if (m.Water(q.X, q.Y, out _)) continue;
                float ds = m.StreamDistance(q.X, q.Y, 4f, out float along);
                if (ds < 4f && ds < m.StreamHalfAt(along) + 0.2f) continue;
                if (Vector2.Distance(q, m.PondCenter) < m.PondRadius + 0.5f) continue;
                if (m.OnCrossing(q) || s.Blocked(q, 0.05f)) continue;
                float h = m.Height(q.X, q.Y);
                float slope = Slope(m, q.X, q.Y);
                GroundLook(m, q.X, q.Y, h, slope, out Vector4 ground, out Vector2 uv, out Vector4 gx);
                float g = 1f - uv.X - uv.Y - gx.X;
                if (g < 0.45f || Rand(ix, iz, 823) > Smooth(0.45f, 0.85f, g)) continue;
                float pine = Smooth(112f, 124f, q.Y);
                if (Rand(ix, iz, 824) < pine * 0.7f) continue;   // rừng thông: cỏ thưa
                // sát đường cỏ ngắn, xa ra cỏ dại cao lay gió; gò đông "đồi cỏ gió" cỏ cao hơn
                float wild = Smooth(1.6f, 5f, dp);
                float windy = (float)Math.Exp(-2.0 * ((q.X - 30f) * (q.X - 30f) + (q.Y - 76f) * (q.Y - 76f)) / (22f * 22f));
                float ht = Lerp(0.12f, 0.36f, wild) * (0.85f + 0.35f * Fbm(q.X * 0.7f, q.Y * 0.7f, 2, 825)) + 0.18f * windy * wild;
                if (!inNear) ht = Lerp(0.32f, 0.55f, Fbm(q.X * 0.25f, q.Y * 0.25f, 2, 826));
                float lush = 1f - Smooth(4.5f, 8f, h) * 0.5f;
                o.Add(new Tuft
                {
                    At = q, Root = new Vector3(q.X, h - 0.012f, q.Y), Ground = ground, Height = ht, Dry = 0.05f + 0.25f * (1f - lush),
                    Seed = ix * 7919 + iz, Tall = wild > 0.5f || !inNear, Near = inNear,
                });
            }
            return o;
        }

        private static void GrowGrass(GrassField.Chunk c, List<Tuft> tufts)
        {
            int near = 0, nearTris = 0, far = 0;
            foreach (Tuft u in tufts)
            {
                near += u.Tall ? 9 * 5 : 8 * 4;
                nearTris += u.Tall ? 9 * 3 : 8 * 2;
                if (u.Seed % 3 == 0) far += 6;
            }
            c.Near.Reserve(near + near / 8, nearTris + nearTris / 8);
            c.Far.Reserve(far * 4 + far / 2, far * 2 + far / 4);
            foreach (Tuft u in tufts)
            {
                bool tall = u.Tall;
                GrassBlades.Tuft(c.Near, u.Root, Vector3.UnitY, u.Seed, u.Height * 0.9f, tall ? 0.16f : 0.13f, tall ? 9 : 8, tall ? (u.Near ? 0.014f : 0.022f) : 0.0125f, u.Ground, 0f, u.Dry, tall);
                if (u.Seed % 3 == 0) GrassBlades.Tuft(c.Far, u.Root, Vector3.UnitY, u.Seed, u.Height, 0.24f, 6, tall ? 0.03f : 0.024f, u.Ground, 0f, u.Dry);
                if (!tall) GrassField.Flowers(c, u.At, u.Root, u.Seed, u.Height, 1f);
            }
        }

        // ------------------------------------------------------------------ bố trí

        private sealed class Builder
        {
            private readonly WalkScene _s;
            private readonly WalkMap _m;
            private readonly SceneryRng _rnd = new SceneryRng(9100);
            private readonly MeshData _st;
            private readonly ICollection<string> _models;
            private int _seed = 9000;

            public Builder(WalkScene s, ICollection<string> models)
            {
                _s = s;
                _m = s.Map;
                _st = s.Structures;
                _models = models;
            }

            private bool Has(string slot) => _models != null && _models.Contains(slot);

            private void Place(string slot, Vector3 pos, float yaw, float length = 0f) =>
                _s.Placements.Add(new WalkPlacement { Slot = slot, Pos = pos, Yaw = yaw, Length = length, Seed = _seed++ });

            private float H(Vector2 q) => _m.Height(q.X, q.Y);
            private Vector3 G(Vector2 q, float dy = 0f) => new Vector3(q.X, H(q) + dy, q.Y);
            private float PathD(Vector2 q) => _m.PathDistance(q.X, q.Y, 30f);

            private bool Dry(Vector2 q, float margin)
            {
                if (_m.Water(q.X, q.Y, out _)) return false;
                float ds = _m.StreamDistance(q.X, q.Y, 6f, out float along);
                if (ds < 6f && ds < _m.StreamHalfAt(along) + margin) return false;
                return Vector2.Distance(q, _m.PondCenter) > _m.PondRadius + margin;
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
                Lanterns();
                MeadowFence();
            }

            /// <summary>Cổng vườn nhà: 2 cột đèn + xà, rào chạy 2 bên, nhà gỗ + vài cây trong vườn phía sau (lúc về nhà thấy).</summary>
            private void Gate()
            {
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

            /// <summary>Hàng rào gỗ cũ chạy dọc mép đồng cỏ hoa (phía đông đoạn đầu), cách đường ~3,2 m.</summary>
            private void MeadowFence()
            {
                WalkEdge e = _m.Edges[0];
                var pts = new List<Vector2>();
                for (float s = 15f; s <= 33f; s += 2.2f)
                {
                    Vector2 p = e.Point(s, out Vector2 dir);
                    pts.Add(p + new Vector2(dir.Y, -dir.X) * 3.2f);
                }
                FenceRun(pts.ToArray(), 2.2f);
            }

            /// <summary>Cầu gỗ vồng qua suối: ván ngang theo mặt cầu, 2 tay vịn uốn theo vòm, cột chống 2 đầu.</summary>
            private void Bridge(WalkCrossing c)
            {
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
                if (Has("Walk_Bench")) Place("Walk_Bench", new Vector3(p.At.X, y0 - 0.02f, p.At.Y), WalkPlacement.YawFacing(f));   // ghế quay mặt ra cảnh
                else BenchMesh(p, f, r, y0, seat, Frame);
                _s.Seats[p.Id] = new Vector3(p.At.X, y0 + seat + 0.03f, p.At.Y);
                // hoa nhỏ quanh chân ghế
                for (int i = 0; i < 8; i++)
                {
                    Vector2 q = p.At + r * _rnd.Range(-1.4f, 1.4f) - f * _rnd.Range(0.5f, 1.2f);
                    Flower(q, i % 3 == 0 ? FlowerKind.Lavender : FlowerKind.Daisy);
                }
            }

            private void BenchMesh(WalkSpot p, Vector2 f, Vector2 r, float y0, float seat, Func<Vector2, float, Matrix4x4> Frame)
            {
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
                        if (_m.OnCrossing(p) || !Dry(q, 0.5f) || NearSpotLook(q, 4f) || PathD(q) < 1.1f) continue;
                        if (Has("Walk_Lantern")) Place("Walk_Lantern", G(q, -0.05f), WalkPlacement.YawFacing(p - q));   // đèn nhìn ra đường
                        else StructureGen.GatePost(_st, G(q, -0.05f), _seed++);
                        _s.Lamps.Add(G(q, -0.05f + 1.68f));
                        Block(q, 0.16f);
                    }
            }

            // ---------------------------------------------------------- cây cỏ

            public void Plants()
            {
                SpotProps();
                Willows();
                PineForest();
                MeadowTrees();
                Bushes();
                Rocks();
                Drifts();
                UnderTrees();
                Flowers();
                Mushrooms();
                WaterPlants();
                FarTrees();
            }

            private void Tree(Vector2 q, TreeKind k, float scale, float block = 0.55f)
            {
                // ít hạt giống + cỡ làm tròn → lưới cây dựng 1 lần dùng lại nhiều chỗ (nhẹ máy)
                int seed = 9300 + (int)k * 10 + _rnd.Int(6);
                Add(new SceneryItem
                {
                    Kind = PropKind.Tree, Slot = "Tree_" + k, Seed = seed, Pos = G(q, -0.05f), Scale = (float)Math.Round(scale * 10f) / 10f, Tree = k,
                    Yaw = _rnd.Range(0f, 360f), Inside = PathD(q) < (k == TreeKind.Willow ? 28f : 15f),   // cây xa đường: bản ít chi tiết
                }, block);
            }

            private bool TreeOk(Vector2 q, float minPath, float r = 1.6f) =>
                PathD(q) > minPath && Dry(q, 1.5f) && Clear(q, r) && !_m.OnCrossing(q) && q.Y > 4f;

            /// <summary>Món riêng của từng góc nhỏ (đá lớn, thông cổ thụ, liễu, cụm hoa...).</summary>
            private void SpotProps()
            {
                foreach (WalkSpot p in _m.Spots)
                {
                    Vector2 lk = p.Look;
                    switch (p.Kind)
                    {
                        case WalkSpotKind.BigRock:
                            Rock(lk + Vector2.Normalize(lk - p.At) * 0.6f, 1.6f, 0f, 0.55f, 0.3f, true);
                            break;
                        case WalkSpotKind.PineTrunk:
                            Tree(lk + Vector2.Normalize(lk - p.At) * 0.5f, TreeKind.Pine, 1.5f, 0.6f);
                            break;
                        case WalkSpotKind.Willow:
                            Tree(lk + Vector2.Normalize(lk - p.At) * 0.8f, TreeKind.Willow, 1.3f, 0.6f);
                            break;
                        case WalkSpotKind.Pinecones:
                            Tree(lk + Vector2.Normalize(lk - p.At) * 1.2f, TreeKind.Pine, 1.2f, 0.6f);
                            break;
                        case WalkSpotKind.Flowers:
                            for (int i = 0; i < 26; i++) Flower(lk + _rnd.InDisc() * 1.3f, i % 4 == 0 ? FlowerKind.Poppy : FlowerKind.Daisy);
                            break;
                        case WalkSpotKind.Wildflowers:
                            Drift(ClumpKind.Meadow, lk, new Vector2(1f, 0.4f), 3f, 1.7f, 12);
                            Drift(ClumpKind.Lavender, lk + Vector2.Normalize(lk - p.At) * 1.1f, new Vector2(1f, -0.2f), 2.6f, 0.9f, 7);
                            Drift(ClumpKind.Wild, lk, new Vector2(0.3f, 1f), 3.2f, 1.6f, 4);
                            for (int i = 0; i < 16; i++) Flower(lk + _rnd.InDisc() * 1.8f, (FlowerKind)_rnd.Int(5));
                            break;
                        case WalkSpotKind.Dandelions:
                            Clumps("Walk_Dandelion", lk, 4, 0.9f);
                            for (int i = 0; i < 22; i++) Flower(lk + _rnd.InDisc() * 1.2f, i % 3 == 0 ? FlowerKind.Buttercup : FlowerKind.Daisy);
                            break;
                        case WalkSpotKind.Butterflies:
                            for (int i = 0; i < 18; i++) Flower(lk + _rnd.InDisc() * 1.4f, i % 2 == 0 ? FlowerKind.Lavender : FlowerKind.Bluebell);
                            break;
                        case WalkSpotKind.Mushrooms:
                            if (Has("Walk_MossStump"))   // gốc cây rêu, nấm mọc quanh
                            {
                                Vector2 st = lk + Vector2.Normalize(lk - p.At) * 0.7f;
                                Place("Walk_MossStump", G(st, -0.04f), WalkPlacement.YawFacing(p.At - st));
                                Block(st, 0.35f);
                            }
                            for (int i = 0; i < 9; i++) Mushroom(lk + _rnd.InDisc() * 0.8f, _rnd.Range(1.1f, 1.9f));
                            break;
                        case WalkSpotKind.Clearing:
                            for (int i = 0; i < 14; i++) Flower(lk + _rnd.InDisc() * 2.2f, FlowerKind.Bluebell);
                            break;
                        case WalkSpotKind.Reeds:
                            for (int i = 0; i < 5; i++) Reeds(lk + _rnd.InDisc() * 0.9f, _rnd.Range(0.9f, 1.2f));
                            break;
                    }
                }
            }

            // ---------------------------------------------------------- khóm thấp mọc thành đám (cùng khóm lá có ảnh với vườn, 23/12)

            /// <summary>1 khóm nếu chỗ còn trống: không đè lên đường, nước, gốc cây, chỗ bé đứng ngắm.</summary>
            private void Clump(ClumpKind kind, Vector2 q, float scale, float dry = 0.4f)
            {
                if (!Dry(q, dry) || PathD(q) < 1.25f || _m.OnCrossing(q) || !Clear(q, 0.12f) || NearSpotLook(q, 0.8f)) return;
                int tone = (int)Clamp((Fbm(q.X * 0.06f + 31f, q.Y * 0.06f + 7f, 2, 1787) - 0.28f) * 9.1f, 0f, 3.99f);   // đám gần nhau cùng tông hoa
                Add(new SceneryItem
                {
                    Kind = PropKind.Clump, Slot = "Clump_" + kind, Seed = 6000 + (int)kind * 100 + tone * 4 + _rnd.Int(4), Pos = G(q, -0.015f), Clump = kind,
                    Yaw = _rnd.Range(0f, 360f), Scale = scale * _rnd.Range(0.84f, 1.16f), Inside = true,
                }, 0f);
            }

            /// <summary>1 dải khóm cùng loại chạy dọc `dir`: dày ở giữa, thưa và thấp dần ra 2 đầu.</summary>
            private void Drift(ClumpKind kind, Vector2 at, Vector2 dir, float length, float width, int count, float scale = 1f, float dry = 0.4f)
            {
                dir = Vector2.Normalize(dir);
                var side = new Vector2(-dir.Y, dir.X);
                for (int k = 0; k < count; k++)
                {
                    float t = _rnd.Next() + _rnd.Next() - 1f, w = _rnd.Range(-1f, 1f) * (1f - 0.55f * Math.Abs(t));
                    Clump(kind, at + dir * (t * length * 0.5f) + side * (w * width * 0.5f), scale * (1.12f - 0.3f * Math.Abs(t)), dry);
                }
            }

            /// <summary>Dải hoa, cỏ bông, dương xỉ so le 2 bên đường, mỗi 6–11 m một dải, loại cây theo nơi mọc.</summary>
            private void Drifts()
            {
                foreach (WalkEdge e in _m.Edges)
                {
                    float sg = _rnd.Chance(0.5f) ? 1f : -1f;
                    for (float s = 5f; s < e.Length - 3f; s += _rnd.Range(6f, 11f), sg = -sg)
                    {
                        Vector2 p = e.Point(s, out Vector2 dir);
                        Vector2 n = new Vector2(-dir.Y, dir.X) * sg, c = p + n * _rnd.Range(1.8f, 2.7f);
                        float ds = _m.StreamDistance(c.X, c.Y, 8f, out _), r = _rnd.Next();
                        ClumpKind k = c.Y > 108f ? (r < 0.7f ? ClumpKind.Fern : ClumpKind.Hosta)
                            : ds < 4.5f ? (r < 0.45f ? ClumpKind.Fern : r < 0.7f ? ClumpKind.Hosta : ClumpKind.Wild)
                            : H(c) > 5f ? (r < 0.55f ? ClumpKind.Lavender : ClumpKind.Wild)
                            : r < 0.5f ? ClumpKind.Meadow : r < 0.8f ? ClumpKind.Lavender : ClumpKind.Wild;
                        Drift(k, c, dir + n * _rnd.Range(-0.3f, 0.3f), _rnd.Range(1.8f, 4.2f), _rnd.Range(0.7f, 1.3f), 5 + _rnd.Int(6), k == ClumpKind.Fern ? 1.25f : 1.05f);
                    }
                }
            }

            /// <summary>Gốc cây gần đường: cánh hoa rụng dưới anh đào, lá rụng dưới sồi / táo / bạch dương, dương xỉ dưới thông.</summary>
            private void UnderTrees()
            {
                foreach (SceneryItem t in _s.Items.FindAll(i => i.Kind == PropKind.Tree))
                {
                    var b = new Vector2(t.Pos.X, t.Pos.Z);
                    if (PathD(b) > 13f || t.Tree == TreeKind.Willow) continue;
                    if (t.Tree == TreeKind.Pine)
                    {
                        for (int k = 0; k < 2; k++) Clump(ClumpKind.Fern, b + Vector2.Normalize(_rnd.InDisc() + new Vector2(1e-3f, 0f)) * _rnd.Range(0.75f, 1.2f), 1.1f);
                        continue;
                    }
                    ClumpKind litter = t.Tree == TreeKind.Cherry ? ClumpKind.Petals : ClumpKind.Leaves;
                    int n = t.Tree == TreeKind.Cherry ? 9 : 4;
                    for (int k = 0; k < n; k++)
                    {
                        Vector2 q = b + _rnd.InDisc() * (1.9f * t.Scale);
                        if (!Dry(q, 0.1f) || Slope(_m, q.X, q.Y) > 0.16f) continue;   // thảm lá phẳng: chỉ rải chỗ đất thoai thoải
                        Add(new SceneryItem { Kind = PropKind.Clump, Slot = "Clump_" + litter, Seed = 6000 + (int)litter * 100 + _rnd.Int(6), Pos = G(q, 0.012f), Clump = litter, Yaw = _rnd.Range(0f, 360f), Scale = _rnd.Range(0.9f, 1.3f), Inside = true }, 0f);
                    }
                    for (int k = 0; k < 2; k++) Clump(_rnd.Chance(0.5f) ? ClumpKind.Fern : ClumpKind.Hosta, b + Vector2.Normalize(_rnd.InDisc() + new Vector2(1e-3f, 0f)) * _rnd.Range(0.7f, 1.1f), 0.95f);
                }
            }

            /// <summary>Vài cụm hoa model ở góc hoa (có file), xen giữa hoa code.</summary>
            private void Clumps(string slot, Vector2 at, int n, float r)
            {
                if (!Has(slot)) return;
                for (int i = 0; i < n; i++)
                {
                    float a = i * 2f * Pi / n + 0.6f;
                    Vector2 q = at + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * r * (0.55f + 0.15f * i);
                    if (!Dry(q, 0.2f) || PathD(q) < 0.9f) continue;
                    Place(slot, G(q, -0.02f), i * 97f % 360f);
                }
            }

            private void Willows()
            {
                // quanh ao (phía xa đường) + vài cây rủ xuống suối
                foreach (float a in new[] { 2.3f, 3.4f, 4.6f })
                {
                    Vector2 q = _m.PondCenter + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * (_m.PondRadius + 1.6f);
                    if (TreeOk(q, 3.2f, 1.2f)) Tree(q, TreeKind.Willow, _rnd.Range(1.05f, 1.3f), 0.6f);
                }
                foreach (float along in new[] { 18f, 60f, 104f, 150f })
                {
                    Vector2 p = PolylinePoint(_m.Stream, along, out Vector2 dir);
                    foreach (float sg in new[] { 1f, -1f })
                    {
                        Vector2 q = p + new Vector2(-dir.Y, dir.X) * sg * (_m.StreamHalfAt(along) + 1.8f);
                        if (TreeOk(q, 4.5f, 1.4f)) { Tree(q, TreeKind.Willow, _rnd.Range(1f, 1.25f), 0.6f); break; }
                    }
                }
            }

            /// <summary>Bìa rừng thông phía bắc: dày dần về phía xa, cây gần đường thưa (không che camera).</summary>
            private void PineForest()
            {
                for (int tries = 0, n = 0; tries < 6000 && n < 95; tries++)
                {
                    var q = new Vector2(_rnd.Range(-98f, 40f), _rnd.Range(108f, 146f));
                    float dense = Smooth(112f, 132f, q.Y) * (0.55f + 0.45f * Fbm(q.X * 0.05f, q.Y * 0.05f, 2, 831));
                    if (_rnd.Next() > dense) continue;
                    if (!TreeOk(q, 4.2f, 1.5f)) continue;
                    Tree(q, _rnd.Chance(0.12f) ? TreeKind.Birch : TreeKind.Pine, _rnd.Range(1.0f, 1.6f));
                    n++;
                }
                // thông lác đác trên sườn bắc đồi tây
                for (int tries = 0, n = 0; tries < 1500 && n < 16; tries++)
                {
                    var q = new Vector2(_rnd.Range(-100f, -78f), _rnd.Range(70f, 112f));
                    if (!TreeOk(q, 5f, 2f)) continue;
                    Tree(q, TreeKind.Pine, _rnd.Range(0.9f, 1.3f));
                    n++;
                }
            }

            /// <summary>Cây lá rộng lác đác trên đồng cỏ: sồi, táo, anh đào, bạch dương ven suối; cách đường ≥ 5 m.</summary>
            private void MeadowTrees()
            {
                for (int tries = 0, n = 0; tries < 5000 && n < 46; tries++)
                {
                    var q = new Vector2(_rnd.Range(-98f, 60f), _rnd.Range(6f, 110f));
                    float hill = (float)Math.Exp(-2.0 * ((q.X + 76f) * (q.X + 76f) + (q.Y - 74f) * (q.Y - 74f)) / (14f * 14f));
                    if (hill > 0.4f) continue;   // đỉnh đồi trống để ngắm cảnh
                    float clump = Fbm(q.X * 0.06f, q.Y * 0.06f, 2, 833);
                    if (_rnd.Next() > Smooth(0.4f, 0.7f, clump)) continue;
                    if (!TreeOk(q, 5.5f, 2.2f)) continue;
                    float ds = _m.StreamDistance(q.X, q.Y, 12f, out _);
                    TreeKind k = ds < 9f ? TreeKind.Birch : _rnd.Chance(0.5f) ? TreeKind.Oak : _rnd.Chance(0.5f) ? TreeKind.Apple : TreeKind.Cherry;
                    Tree(q, k, _rnd.Range(0.95f, 1.35f));
                    n++;
                }
            }

            private void Bushes()
            {
                for (int tries = 0, n = 0; tries < 3000 && n < 60; tries++)
                {
                    var q = new Vector2(_rnd.Range(-96f, 58f), _rnd.Range(4f, 124f));
                    float dp = PathD(q);
                    if (dp < 2.4f || dp > 16f || !Dry(q, 1f) || NearSpotLook(q, 2.2f)) continue;
                    float rad = _rnd.Range(0.45f, 0.85f);
                    if (!Clear(q, rad + 0.2f)) continue;
                    bool flower = _rnd.Chance(0.35f);
                    Add(new SceneryItem
                    {
                        Kind = PropKind.Bush, Slot = flower ? "Bush_Flower" : "Bush_Round", Seed = 9400 + _rnd.Int(8), Pos = G(q, -0.04f),
                        Scale = (float)Math.Round(rad * 10f) / 10f, Inside = true, Yaw = _rnd.Range(0f, 360f),
                        Tint = flower ? (_rnd.Chance(0.5f) ? Pal.Hex("#F2A6C2") : Pal.Hex("#8EA8E6")) : (Vector4?)null,
                    }, rad * 0.8f);
                    n++;
                }
            }

            private void Rock(Vector2 q, float sz, float wet, float moss, float sink, bool block)
            {
                var size = new Vector3(sz, sz * _rnd.Range(0.5f, 0.7f), sz * _rnd.Range(0.7f, 1f));
                string slot = sz < 0.35f ? "Rock_Small" : sz < 0.75f ? "Rock_Medium" : "Rock_Large";
                Add(new SceneryItem
                {
                    Kind = PropKind.Rock, Slot = slot, Seed = 9500 + _rnd.Int(12), Pos = G(q, -size.Y * sink), Yaw = _rnd.Range(0f, 360f), Size = size,
                    Scale = 1f, Inside = true, Wet = wet, Moss = moss, Faceted = _rnd.Chance(0.5f),
                }, block ? sz * 0.5f : 0f);
            }

            private void Rocks()
            {
                // gò cỏ gió: đá lớn rải trên đỉnh gò
                for (int tries = 0, n = 0; tries < 600 && n < 9; tries++)
                {
                    Vector2 q = new Vector2(37f, 75f) + _rnd.InDisc() * 12f;
                    float sz = _rnd.Range(0.5f, 1.3f);
                    if (PathD(q) < 2f + sz * 0.5f || !Clear(q, sz * 0.5f + 0.3f) || !Dry(q, 1f)) continue;
                    Rock(q, sz, 0f, 0.5f, 0.28f, true);
                    n++;
                }
                // ven suối: đá cuội ướt tụ thành đám (1 hòn lớn, vài hòn nhỏ quanh), lấn ra giữa dòng
                for (float along = 4f; along < 190f; along += _rnd.Range(3.5f, 8f))
                {
                    Vector2 p = PolylinePoint(_m.Stream, along, out Vector2 dir);
                    if (p.X > InX1 - 4f) break;
                    Vector2 side = new Vector2(-dir.Y, dir.X) * (_rnd.Chance(0.5f) ? 1f : -1f), c = p + side * (_m.StreamHalfAt(along) * _rnd.Range(0.7f, 1.15f));
                    for (int k = _rnd.Int(4); k >= 0; k--)
                    {
                        float sz = k == 0 ? _rnd.Range(0.4f, 0.8f) : _rnd.Range(0.16f, 0.36f);
                        Vector2 q = k == 0 ? c : c + dir * _rnd.Range(-0.9f, 0.9f) + side * _rnd.Range(-0.5f, 0.45f);
                        if (PathD(q) < 1.1f + sz * 0.5f || _m.OnCrossing(q) || !Clear(q, sz * 0.5f)) continue;
                        Rock(q, sz, 0.9f, 0.45f, 0.38f, sz > 0.4f);
                    }
                }
                // đá lác đác trên đồng + đỉnh đồi
                for (int tries = 0, n = 0; tries < 1200 && n < 24; tries++)
                {
                    var q = new Vector2(_rnd.Range(-96f, 58f), _rnd.Range(4f, 130f));
                    float dp = PathD(q);
                    float sz = _rnd.Range(0.2f, 0.7f);
                    if (dp < 1.6f + sz || !Dry(q, 1f) || !Clear(q, sz * 0.5f + 0.3f) || NearSpotLook(q, 1.8f)) continue;
                    Rock(q, sz, 0f, 0.6f, 0.3f, sz > 0.4f);
                    n++;
                }
            }

            private void Flower(Vector2 q, FlowerKind k)
            {
                if (!Dry(q, 0.4f) || PathD(q) < 0.85f || _m.OnCrossing(q)) return;
                Add(new SceneryItem { Kind = PropKind.Flower, Slot = "Flower_" + k, Seed = 9600 + (int)k * 8 + _rnd.Int(8), Pos = G(q, -0.01f), Flower = k, Yaw = _rnd.Range(0f, 360f), Scale = _rnd.Range(0.85f, 1.2f), Inside = true }, 0f);
            }

            /// <summary>Hoa dại theo cụm 2 bên đường (đậm ở đồng cỏ hoa, oải hương trên đồi, chuông xanh ở bìa rừng).</summary>
            private void Flowers()
            {
                foreach (WalkEdge e in _m.Edges)
                    for (float s = 2f; s < e.Length; s += _rnd.Range(1.2f, 3.2f))
                    {
                        Vector2 p = e.Point(s, out Vector2 dir);
                        float density = e.Id == 0 ? 0.9f : 0.45f;
                        if (_rnd.Next() > density) continue;
                        float off = (_rnd.Chance(0.5f) ? 1f : -1f) * _rnd.Range(1.1f, 4.5f);
                        Vector2 c = p + new Vector2(-dir.Y, dir.X) * off;
                        FlowerKind k;
                        float h = H(c);
                        if (c.Y > 108f) k = _rnd.Chance(0.7f) ? FlowerKind.Bluebell : FlowerKind.Daisy;
                        else if (h > 5f) k = _rnd.Chance(0.6f) ? FlowerKind.Lavender : FlowerKind.Buttercup;
                        else k = (FlowerKind)_rnd.Int(5);
                        int count = _rnd.Int(4) + 2;
                        for (int i = 0; i < count; i++) Flower(c + _rnd.InDisc() * 0.6f, k);
                    }
            }

            private void Mushroom(Vector2 q, float scale)
            {
                if (!Dry(q, 0.5f) || PathD(q) < 0.9f) return;
                Add(new SceneryItem { Kind = PropKind.Mushroom, Slot = "Plant_Mushroom", Seed = 9700 + _rnd.Int(6), Pos = G(q, -0.005f), Yaw = _rnd.Range(0f, 360f), Scale = (float)Math.Round(scale * 10f) / 10f, Inside = true }, 0f);
            }

            private void Mushrooms()
            {
                for (int tries = 0, n = 0; tries < 800 && n < 40; tries++)
                {
                    var q = new Vector2(_rnd.Range(-80f, 30f), _rnd.Range(112f, 132f));
                    if (PathD(q) > 9f) continue;
                    Mushroom(q, _rnd.Range(0.8f, 1.4f));
                    n++;
                }
            }

            private void Reeds(Vector2 q, float scale)
            {
                if (PathD(q) < 1.2f || _m.OnCrossing(q) || !Clear(q, 0.2f)) return;
                Add(new SceneryItem { Kind = PropKind.Reeds, Slot = "Plant_Reeds", Seed = 9800 + _rnd.Int(6), Pos = G(q, -0.02f), Yaw = _rnd.Range(0f, 360f), Scale = (float)Math.Round(scale * 10f) / 10f, Inside = true }, 0f);
            }

            private void WaterPlants()
            {
                // lau sậy bờ ao + ven suối
                for (int i = 0; i < 16; i++)
                {
                    float a = _rnd.Range(0f, 2f * Pi);
                    Vector2 q = _m.PondCenter + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * (_m.PondRadius + _rnd.Range(-0.4f, 0.4f));
                    Reeds(q, _rnd.Range(0.8f, 1.2f));
                }
                // bờ suối: từng đám lau 2–4 khóm, xen dương xỉ + ngọc trâm + cỏ dại phủ mép nước
                for (float along = 5f; along < 185f; along += _rnd.Range(1.8f, 4.2f))
                {
                    Vector2 p = PolylinePoint(_m.Stream, along, out Vector2 dir);
                    if (p.X > InX1 - 4f) break;
                    Vector2 side = new Vector2(-dir.Y, dir.X) * (_rnd.Chance(0.5f) ? 1f : -1f);
                    float r = _rnd.Next(), hw = _m.StreamHalfAt(along);
                    if (r < 0.3f)
                        for (int k = _rnd.Int(3) + 2; k > 0; k--) Reeds(p + side * (hw + _rnd.Range(-0.1f, 0.35f)) + dir * _rnd.Range(-0.8f, 0.8f), _rnd.Range(0.7f, 1.1f));
                    else Drift(r < 0.55f ? ClumpKind.Fern : r < 0.68f ? ClumpKind.Hosta : ClumpKind.Wild, p + side * (hw + 0.55f), dir, 2.6f, 0.8f, 3 + _rnd.Int(4), 1.05f, 0.12f);
                }
                // lá súng trên ao
                int lilies = 0;
                for (int tries = 0; tries < 200 && lilies < 14; tries++)
                {
                    Vector2 q = _m.PondCenter + _rnd.InDisc() * (_m.PondRadius - 0.8f);
                    bool clash = false;
                    foreach (SceneryItem o in _s.Items)
                        if (o.Kind == PropKind.LilyPad && Vector2.Distance(q, new Vector2(o.Pos.X, o.Pos.Z)) < 0.5f) { clash = true; break; }
                    if (clash) continue;
                    Add(new SceneryItem
                    {
                        Kind = PropKind.LilyPad, Slot = "Plant_LilyPad", Seed = 9850 + lilies % 5, Pos = new Vector3(q.X, _m.PondLevel, q.Y), Yaw = _rnd.Range(0f, 360f),
                        Scale = _rnd.Range(0.18f, 0.28f), Flag = lilies % 4 == 1, Inside = true,
                    }, 0f);
                    lilies++;
                }
                if (!Has("Walk_Lotus")) return;
                for (int i = 0; i < 3; i++)   // 3 khóm sen nở trên ao (có file)
                {
                    float a = 0.9f + i * 1.9f;
                    Vector2 q = _m.PondCenter + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * (_m.PondRadius * 0.5f);
                    Place("Walk_Lotus", new Vector3(q.X, _m.PondLevel - 0.02f, q.Y), i * 131f % 360f);
                }
            }

            /// <summary>Rừng xa trên đồi bao quanh (cây xa rẻ máy): dày ở phía bắc (rừng thông), lác đác các phía khác.</summary>
            private void FarTrees()
            {
                for (int tries = 0, n = 0; tries < 12000 && n < 320; tries++)
                {
                    var q = new Vector2(_rnd.Range(-200f, 180f), _rnd.Range(-90f, 260f));
                    bool inBox = q.X > InX0 + 6f && q.X < InX1 - 6f && q.Y > InZ0 + 6f && q.Y < InZ1 - 6f;
                    if (inBox && q.Y < 132f) continue;
                    if (PathD(q) < 14f) continue;
                    if (q.Y < 0f && Math.Abs(q.X) < 30f) continue;   // sau cổng vườn: trống
                    float forest = Fbm(q.X * 0.02f, q.Y * 0.02f, 2, 837) + Smooth(120f, 170f, q.Y) * 0.4f;
                    if (_rnd.Next() > Smooth(0.35f, 0.75f, forest)) continue;
                    if (!Dry(q, 2f)) continue;
                    TreeKind k = q.Y > 115f || _rnd.Chance(0.3f) ? TreeKind.Pine : TreeKind.Oak;
                    Add(new SceneryItem
                    {
                        Kind = PropKind.FarTree, Slot = k == TreeKind.Pine ? "FarTree_Pine" : "FarTree_Broadleaf", Seed = 700 + _rnd.Int(40),
                        Pos = new Vector3(q.X, (inBox ? _m.Raw(q.X, q.Y) : FarSurface(_m, q.X, q.Y)) - 0.3f, q.Y), Scale = (float)Math.Round(_rnd.Range(1.2f, 2f) * 10f) / 10f, Tree = k, Yaw = _rnd.Range(0f, 360f),
                    }, 0f);
                    n++;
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
