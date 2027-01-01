using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading.Tasks;
using PawAI.Core;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    /// <summary>
    /// Dựng cảnh công viên (G105, C# thuần, tất định): bãi cỏ tròn có hàng rào gỗ, sân lát đá quanh đài phun nước, 8 chỗ chơi, ao, hàng cây và đồi xa.
    /// Trả về cùng kiểu <see cref="WalkScene"/> với đường đi dạo nên dùng lại được trời, cỏ, cây, model ngoài của màn đó.
    /// </summary>
    public static class ParkScenery
    {
        private const float Inner = 30f, Cell = 0.5f;

        private static readonly Vector4 WoodExtra = new Vector4(0.08f, 0f, 0.75f, Shapes.Grain), StoneExtra = new Vector4(0.06f, 0f, 0f, 1f);

        private static PaintFn Wood(Vector4 c, int seed) => (p, n) => Pal.WithA(Pal.Mul(c, 0.86f + 0.24f * Fbm(p.X * 2.5f + seed, p.Y * 9f + p.Z * 2.5f, 2, seed)), 0f);
        private static PaintFn Stone(Vector4 c, int seed) => (p, n) => Pal.WithA(Pal.Mul(c, 0.82f + 0.3f * Fbm(p.X * 5f + seed, p.Y * 5f + p.Z * 5f, 3, seed)), 0f);
        private static PaintFn Paint(string hex) => Shapes.Flat(Pal.Hex(hex));

        /// <summary>Ô model ngoài (Resources/Garden/Props) công viên dùng nếu có file.</summary>
        public static readonly string[] ModelSlots = { "Walk_Fence", "Walk_Bench", "Walk_Lantern", "Toy_BubbleMachine" };

        private static Vector2 S(ParkSpotKind k) => ParkPlan.Spots[(int)k];
        private static Vector3 G(Vector2 p, float up = 0f) => new Vector3(p.X, ParkMap.Height(p) + up, p.Y);

        public static WalkScene Build(ICollection<string> models = null)
        {
            var s = new WalkScene { PondCenter = S(ParkSpotKind.Pond), PondLevel = ParkMap.PondLevel, PondRadius = ParkMap.PondRadius };
            var b = new Builder(s, models);
            b.All();
            s.IndexBlockers();
            Parallel.Invoke(() => Ground(s), () => s.FarGround = Far(), () => s.Pond = Pond(), () => Grass(s));
            return s;
        }

        // ------------------------------------------------------------------ mặt đất

        private static void Look(float x, float z, float h, out Vector4 col, out Vector2 uv, out Vector4 extra)
        {
            var p = new Vector2(x, z);
            float r = p.Length(), n = Fbm(x * 0.3f, z * 0.3f, 3, 1411), n2 = Fbm(x * 0.55f, z * 0.55f, 2, 1413), fine = Fbm(x * 1.3f, z * 1.3f, 2, 1419), big = Fbm(x * 0.035f + 4f, z * 0.035f, 3, 1415);
            Vector4 grass = Pal.Lerp(TerrainMesher.LushGrass, TerrainMesher.MeadowGreen, Smooth(0.35f, 0.65f, big));
            if (r < ParkMap.FenceRadius + 1f)   // bãi cỏ cắt tỉa: xanh hơn, vệt máy cắt thoáng thấy
            {
                float mow = 0.5f + 0.5f * (float)Math.Sin((x * 0.8f + z * 0.6f) * 2.1f);
                grass = Pal.Lerp(grass, Pal.Hex("#67903A"), 0.45f * Smooth(ParkMap.FenceRadius + 1f, ParkMap.FenceRadius - 1f, r));
                grass = Pal.Mul(grass, 0.97f + 0.07f * mow);
            }
            else grass = Pal.Lerp(grass, Pal.Lerp(TerrainMesher.FarHill, TerrainMesher.MeadowGreen, big), Smooth(20f, 70f, r) * 0.6f);
            Vector4 c = Pal.Mul(grass, 0.82f + 0.36f * n);
            float dirt = 0f, pebble = 0f, depth = 0f, dark = 0f, tone = 0f;

            float way = Clamp01(0.5f + (ParkMap.PathHalf - ParkMap.PathDistance(p) + (n2 - 0.5f) * 0.3f + (fine - 0.5f) * 0.18f) / 0.5f) * (z < -ParkMap.FenceRadius ? Smooth(-60f, -20f, z) : 1f);
            float plaza = Smooth(ParkMap.PlazaRadius + 0.35f, ParkMap.PlazaRadius - 0.05f, r + (fine - 0.5f) * 0.3f);
            way = Math.Max(way, plaza);
            if (way > 0f)
            {
                float gravel = Clamp01(0.35f * (0.4f + 1.2f * n) + 0.3f * plaza);
                dirt = way * (1f - gravel);
                pebble = way * gravel;
                tone = (fine - 0.5f) * 0.25f + 0.12f;
            }
            foreach (ParkSpotKind k in Worn)   // chỗ các bé hay giẫm: cỏ mòn lộ đất
            {
                float d = Vector2.Distance(p, S(k) + (k == ParkSpotKind.Slide ? new Vector2(1.9f, 0f) : Vector2.Zero)), edge = k == ParkSpotKind.Trampoline ? 1.9f : k == ParkSpotKind.Slide ? 0.9f : 1.5f;
                float w = Smooth(edge + 0.4f, edge - 0.5f, d + (n2 - 0.5f) * 0.9f) * 0.75f;
                dirt = Math.Max(dirt, w * (1f - pebble));
            }
            Vector2 pond = p - S(ParkSpotKind.Pond);
            float dp = pond.Length(), rim = ParkMap.PondEdge((float)Math.Atan2(pond.Y, pond.X));
            if (dp < rim + 1.4f)
            {
                float bank = Smooth(rim + 0.75f + (n - 0.5f) * 0.6f, rim + 0.1f, dp), stone = Smooth(0.35f, 0.65f, fine);
                dirt = Math.Max(dirt * (1f - bank), bank * (1f - stone));
                pebble = Math.Max(pebble, bank * stone);
                if (h < ParkMap.PondLevel) depth = Clamp01((ParkMap.PondLevel - h) / 0.5f) * Smooth(rim + 0.35f, rim + 0.05f, dp);
                else dark = 0.35f * Smooth(rim + 0.5f, rim, dp);
            }
            col = Pal.WithA(c, dark);
            uv = new Vector2(dirt, 0f);
            extra = new Vector4(pebble, depth, tone, 0f);
        }

        private static readonly ParkSpotKind[] Worn = { ParkSpotKind.Trampoline, ParkSpotKind.Slide, ParkSpotKind.Scratch, ParkSpotKind.Bubbles };

        private static Vector3 Normal(float x, float z)
        {
            const float e = 0.3f;
            return Vector3.Normalize(new Vector3(ParkMap.Height(x - e, z) - ParkMap.Height(x + e, z), 2f * e, ParkMap.Height(x, z - e) - ParkMap.Height(x, z + e)));
        }

        private static void Ground(WalkScene s)
        {
            const int tiles = 3;
            int n = (int)(2f * Inner / Cell), per = n / tiles;
            var made = new MeshData[tiles * tiles];
            Parallel.For(0, made.Length, k =>
            {
                int x0 = k % tiles * per, z0 = k / tiles * per;
                var m = new MeshData("ParkGround_" + k);
                for (int j = 0; j <= per; j++)
                    for (int i = 0; i <= per; i++)
                    {
                        float x = -Inner + (x0 + i) * Cell, z = -Inner + (z0 + j) * Cell, y = ParkMap.Height(x, z);
                        Vector3 nrm = Normal(x, z);
                        Look(x, z, y, out Vector4 c, out Vector2 uv, out Vector4 ex);
                        c.W = 1f - (1f - c.W) * (1f - s.Shade(new Vector2(x, z)));
                        if (ex.Y > 0f) nrm = Vector3.Normalize(Vector3.Lerp(nrm, Vector3.UnitY, 0.65f * Clamp01(ex.Y * 6f)));
                        m.AddVertex(new Vector3(x, y, z), nrm, c, uv, ex);
                    }
                int w = per + 1;
                for (int j = 0; j < per; j++)
                    for (int i = 0; i < per; i++) m.AddQuad(SceneryMat.Terrain, j * w + i, (j + 1) * w + i, (j + 1) * w + i + 1, j * w + i + 1);
                made[k] = m;
            });
            s.Ground.AddRange(made);
        }

        /// <summary>Độ cao của lưới đồi xa (thưa) ở (x, z): cây xa cắm theo số này mới không lơ lửng.</summary>
        private static float FarHeight(float x, float z)
        {
            if (Math.Abs(x) < Inner && Math.Abs(z) < Inner) return ParkMap.Height(x, z);
            float u = (float)Math.Floor(x / FarCell) * FarCell, v = (float)Math.Floor(z / FarCell) * FarCell, a = (x - u) / FarCell, b = (z - v) / FarCell;
            float H(float i, float j) => ParkMap.Height(i, j);
            return Lerp(Lerp(H(u, v), H(u + FarCell, v), a), Lerp(H(u, v + FarCell), H(u + FarCell, v + FarCell), a), b);
        }

        private const float FarCell = 6f, FarR = 282f;

        private static MeshData Far()
        {
            var m = new MeshData("ParkFarGround");
            int n = (int)(2f * FarR / FarCell), w = n + 1;
            for (int j = 0; j <= n; j++)
                for (int i = 0; i <= n; i++)
                {
                    float x = -FarR + i * FarCell, z = -FarR + j * FarCell;
                    bool lap = Math.Abs(x) < Inner + 0.1f && Math.Abs(z) < Inner + 0.1f;
                    float y = ParkMap.Height(x, z) - (lap ? 0.3f : 0f);
                    Look(x, z, y, out Vector4 c, out Vector2 uv, out Vector4 ex);
                    m.AddVertex(new Vector3(x, y, z), Vector3.UnitY, c, uv, ex);
                }
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    float x = -FarR + i * FarCell, z = -FarR + j * FarCell;
                    if (x > -Inner + FarCell - 0.1f && x + FarCell < Inner - FarCell + 0.1f && z > -Inner + FarCell - 0.1f && z + FarCell < Inner - FarCell + 0.1f) continue;   // chừa 1 ô chồng mép
                    m.AddQuad(SceneryMat.Terrain, j * w + i, (j + 1) * w + i, (j + 1) * w + i + 1, j * w + i + 1);
                }
            m.RecalculateNormals(false);
            return m;
        }

        private static MeshData Pond()
        {
            var m = new MeshData("ParkPond");
            const int segs = 64;
            float[] at = { 0.25f, 0.5f, 0.7f, 0.84f, 0.93f, 0.985f, 1.03f, 1.09f };
            Vector2 c = S(ParkSpotKind.Pond);
            Vector4 Col(Vector2 q)
            {
                float d = ParkMap.PondLevel - ParkMap.Height(q);
                return new Vector4(Clamp01(d / 0.8f), Smooth(0.05f, 0f, d) * 0.6f, 0f, 1f);
            }
            var open = new Vector4(0f, 0f, 1f, 0f);
            int mid = m.AddVertex(new Vector3(c.X, ParkMap.PondLevel, c.Y), Vector3.UnitY, Col(c), c, open);
            foreach (float r in at)
                for (int k = 0; k < segs; k++)
                {
                    float a = k / (float)segs * 2f * Pi;
                    Vector2 q = c + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * (ParkMap.PondEdge(a) * r);
                    m.AddVertex(new Vector3(q.X, ParkMap.PondLevel, q.Y), Vector3.UnitY, Col(q), q, open);
                }
            for (int k = 0; k < segs; k++) m.AddTri(SceneryMat.Water, mid, mid + 1 + (k + 1) % segs, mid + 1 + k);
            for (int r = 1; r < at.Length; r++)
                for (int k = 0; k < segs; k++)
                {
                    int a = mid + 1 + (r - 1) * segs + k, b = mid + 1 + (r - 1) * segs + (k + 1) % segs;
                    m.AddTri(SceneryMat.Water, a, b, b + segs);
                    m.AddTri(SceneryMat.Water, a, b + segs, a + segs);
                }
            return m;
        }

        /// <summary>Cỏ: bãi trong rào cắt thấp, sát hàng rào và ngoài rào cao dần.</summary>
        private static void Grass(WalkScene s)
        {
            const float step = 0.3f, reach = 27f;
            int n = (int)(2f * reach / step);
            var columns = new List<WalkScenery.Tuft>[n];
            Parallel.For(0, n, ix =>
            {
                var o = new List<WalkScenery.Tuft>();
                for (int iz = 0; iz < n; iz++)
                {
                    var q = new Vector2(-reach + (ix + Rand(ix, iz, 1421)) * step, -reach + (iz + Rand(ix, iz, 1422)) * step);
                    float r = q.Length();
                    if (r > reach) continue;
                    float wild = Smooth(ParkMap.FenceRadius - 1.1f, ParkMap.FenceRadius + 0.6f, r);
                    if (Rand(ix, iz, 1423) > Lerp(0.62f, 0.5f, wild) * Smooth(reach, reach - 4f, r)) continue;
                    if (s.Blocked(q, 0.02f) || Vector2.Distance(q, S(ParkSpotKind.Sand)) < ParkMap.SandRadius + 0.12f || Vector2.Distance(q, S(ParkSpotKind.Trampoline)) < 1.3f) continue;
                    Vector2 mat = q - S(ParkSpotKind.Picnic);
                    if (Math.Abs(mat.X) < 1.4f && Math.Abs(mat.Y) < 1.05f) continue;
                    Vector2 pond = q - S(ParkSpotKind.Pond);
                    if (pond.Length() < ParkMap.PondEdge((float)Math.Atan2(pond.Y, pond.X)) + 0.2f) continue;
                    float h = ParkMap.Height(q), clump = Fbm(q.X * 0.45f, q.Y * 0.45f, 2, 1425);
                    Look(q.X, q.Y, h, out Vector4 ground, out Vector2 uv, out Vector4 ex);
                    float g = 1f - uv.X - uv.Y - ex.X;
                    if (g < 0.3f || Rand(ix, iz, 1424) > Smooth(0.3f, 0.75f, g)) continue;
                    float ht = Lerp(0.085f + 0.05f * clump, 0.34f * (0.6f + 0.8f * clump), wild);
                    o.Add(new WalkScenery.Tuft
                    {
                        At = q, Root = new Vector3(q.X, h - 0.012f, q.Y), Ground = Pal.WithA(ground, 0f), Height = ht, Dark = s.Shade(q), Dry = 0.05f + 0.1f * wild * clump,
                        Seed = (ix * 7919 + iz) * 4 + (Rand(ix, iz, 1431) < 0.5f ? 1 : 0), Tall = ht > 0.24f, Near = true,
                    });
                }
                columns[ix] = o;
            });
            var patches = new Dictionary<(int, int), WalkGrassPatch>();
            foreach (List<WalkScenery.Tuft> column in columns)
                foreach (WalkScenery.Tuft u in column)
                {
                    var key = ((int)Math.Floor(u.At.X / WalkScene.GrassChunk), (int)Math.Floor(u.At.Y / WalkScene.GrassChunk));
                    if (!patches.TryGetValue(key, out WalkGrassPatch c))
                    {
                        patches[key] = c = new WalkGrassPatch(new Vector2(key.Item1, key.Item2) * WalkScene.GrassChunk);
                        s.Grass.Add(c);
                    }
                    c.Tufts.Add(u);
                }
        }

        // ------------------------------------------------------------------ đồ vật, cây

        private sealed class Builder
        {
            private readonly WalkScene _s;
            private readonly ICollection<string> _models;
            private readonly SceneryRng _rnd = new SceneryRng(10400);
            private int _seed = 10400;
            private MeshData _m;

            public Builder(WalkScene s, ICollection<string> models)
            {
                _s = s;
                _models = models;
            }

            private bool Has(string slot) => _models != null && _models.Contains(slot);
            private void Begin(string name) => _s.Structures.Add(_m = new MeshData(name));
            private void Box(Vector3 at, Vector3 size, PaintFn paint, Vector4 extra, float yaw = 0f, float round = 0.02f, float tiltX = 0f, float tiltZ = 0f) =>
                Shapes.RoundedBox(_m, SceneryMat.Solid, Shapes.Place(at, yaw, 1f, tiltX, tiltZ), size, paint, round, extra);
            private void Turned(Vector3 at, Vector2[] profile, int sides, PaintFn paint, Vector4 extra, SceneryMat mat = SceneryMat.Solid) => Shapes.Lathe(_m, mat, Shapes.Place(at), profile, sides, paint, extra);
            private void Shade(Vector2 q, float r, float k) => _s.Shades.Add(new Vector4(q.X, q.Y, r, k));
            private static Vector2[] P(params float[] v)
            {
                var o = new Vector2[v.Length / 2];
                for (int i = 0; i < o.Length; i++) o[i] = new Vector2(v[i * 2], v[i * 2 + 1]);
                return o;
            }

            public void All()
            {
                foreach (Vector3 b in ParkMap.Blockers) _s.Blockers.Add(b);
                Plaza();
                Fountain();
                Sand();
                Trampoline();
                Slide();
                Scratch();
                Picnic();
                Bubbles();
                Gate();
                Furniture();
                Trees();
                Flowers();
            }

            /// <summary>Sân lát đá: 4 vòng phiến đá quanh đài phun.</summary>
            private void Plaza()
            {
                Begin("ParkPlaza");
                for (int ring = 0; ring < 4; ring++)
                {
                    float r = ParkMap.FountainRadius + 0.28f + ring * 0.4f;
                    int n = (int)(r * 2f * Pi / 0.62f);
                    for (int i = 0; i < n; i++)
                    {
                        float a = (i + ring * 0.37f + (Rand(i, ring, 1441) - 0.5f) * 0.12f) / n * 2f * Pi, w = 2f * Pi * r / n - 0.045f;
                        var at = new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * r;
                        Vector4 c = Pal.Vary(Pal.Hex(ring == 3 ? "#B9A98E" : "#CDBFA6"), Rand(i, ring, 1442) * 2f - 1f, 0.03f, 0.13f);
                        Box(G(at, 0.006f), new Vector3(0.36f, 0.06f, w), Stone(c, _seed++), StoneExtra, -a * 180f / Pi, 0.02f);
                    }
                }
            }

            private void Fountain()
            {
                Begin("ParkFountain");
                PaintFn pale = Stone(Pal.Hex("#D8CCB6"), 3), dark = Stone(Pal.Hex("#B5A68C"), 5);
                float R = ParkMap.FountainRadius;
                Turned(Vector3.Zero, P(R + 0.06f, -0.05f, R + 0.06f, 0.08f, R - 0.04f, 0.13f, R - 0.06f, 0.3f, R + 0.05f, 0.36f, R + 0.05f, 0.43f, R - 0.02f, 0.46f, R - 0.2f, 0.46f, R - 0.26f, 0.42f, R - 0.28f, 0.12f, 0.3f, 0.1f), 48, pale, StoneExtra);
                Turned(Vector3.Zero, P(0.42f, 0.1f, 0.4f, 0.22f, 0.22f, 0.3f, 0.17f, 0.5f, 0.2f, 0.7f, 0.3f, 0.8f, 0.72f, 0.94f, 0.86f, 1.03f, 0.88f, 1.08f, 0.82f, 1.09f, 0.68f, 1.02f, 0.14f, 0.96f), 32, dark, StoneExtra);
                Turned(Vector3.Zero, P(0.14f, 0.96f, 0.1f, 1.1f, 0.09f, 1.3f, 0.16f, 1.38f, 0.38f, 1.47f, 0.44f, 1.53f, 0.4f, 1.55f, 0.08f, 1.49f), 24, pale, StoneExtra);
                // đệm thịt mèo bằng đá trên đỉnh: biểu tượng công viên
                Shapes.Ico(_m, SceneryMat.Solid, Shapes.Place(new Vector3(0f, 1.66f, 0f)), new Vector3(0.17f, 0.15f, 0.1f), 2, null, pale, true, -2f, extra: StoneExtra);
                for (int i = 0; i < 4; i++)
                {
                    float a = (-48f + i * 32f) * Pi / 180f;
                    Shapes.Ico(_m, SceneryMat.Solid, Shapes.Place(new Vector3((float)Math.Sin(a) * 0.21f, 1.67f + (float)Math.Cos(a) * 0.19f, 0f)), new Vector3(0.058f, 0.07f, 0.06f), 1, null, pale, true, -2f, extra: StoneExtra);
                }
                var water = new MeshData("ParkFountainWater");
                _s.Structures.Add(water);
                void Pool(float y, float r, int sides)
                {
                    var col = new Vector4(0.35f, 0.05f, 0f, 1f);
                    var open = new Vector4(0f, 0f, 1f, 0f);
                    int mid = water.AddVertex(new Vector3(0f, y, 0f), Vector3.UnitY, col, Vector2.Zero, open);
                    for (int k = 0; k < sides; k++)
                    {
                        float a = k / (float)sides * 2f * Pi;
                        var q = new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * r;
                        water.AddVertex(new Vector3(q.X, y, q.Y), Vector3.UnitY, new Vector4(0.25f, 0.35f, 0f, 1f), q, open);
                    }
                    for (int k = 0; k < sides; k++) water.AddTri(SceneryMat.Water, mid, mid + 1 + (k + 1) % sides, mid + 1 + k);
                }
                Pool(0.34f, R - 0.27f, 40);
                Pool(1.06f, 0.78f, 28);
                Pool(1.53f, 0.38f, 20);
                Shade(Vector2.Zero, R + 0.9f, 0.3f);
            }

            private void Sand()
            {
                Begin("ParkSand");
                Vector2 c = S(ParkSpotKind.Sand);
                float R = ParkMap.SandRadius;
                int start = _m.VertexCount;
                const int rings = 14, sides = 44;
                for (int i = 0; i <= rings; i++)
                    for (int k = 0; k <= sides; k++)
                    {
                        float a = k / (float)sides * 2f * Pi, r = R * i / rings;
                        float x = (float)Math.Cos(a) * r, z = (float)Math.Sin(a) * r, lump = Fbm(x * 1.7f + 2f, z * 1.7f, 2, 1451), ripple = Fbm(x * 7f, z * 7f, 2, 1452);
                        float y = 0.05f + 0.11f * lump * Smooth(R, R * 0.6f, r) + 0.02f * (ripple - 0.5f);
                        Vector4 col = Pal.Mul(Pal.Hex("#E3C993"), 0.8f + 0.26f * lump + 0.12f * ripple);
                        _m.AddVertex(G(c, 0f) + new Vector3(x, y, z), Vector3.UnitY, Pal.WithA(col, 0f), new Vector2(x, z), new Vector4(0.05f, 0f, 0f, 0.6f));
                    }
                for (int i = 0; i < rings; i++)
                    for (int k = 0; k < sides; k++)
                    {
                        int a = start + i * (sides + 1) + k, b = a + sides + 1;
                        _m.AddQuad(SceneryMat.Solid, a, a + 1, b + 1, b);
                    }
                _m.RecalculateNormals(false);
                // viền gỗ tròn: khúc gỗ ngắn dựng sát nhau, cao thấp so le
                const int logs = 46;
                for (int i = 0; i < logs; i++)
                {
                    float a = i / (float)logs * 2f * Pi, h = 0.15f + 0.07f * Rand(i, 7, 1453);
                    Vector3 at = G(c + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * (R + 0.06f), -0.05f);
                    Vector4 w = Pal.Vary(StructureGen.WoodRail, Rand(i, 8, 1453) * 2f - 1f, 0.03f, 0.12f);
                    Turned(at, P(0.135f, 0f, 0.135f, h, 0.115f, h + 0.025f, 0f, h + 0.03f), 9, Wood(w, _seed++), new Vector4(0.08f, 0f, 0.5f, 0f));
                }
                // xô nhựa, xẻng, lâu đài cát
                Vector3 pail = G(c + new Vector2(0.15f, 0.25f), 0.1f);
                Turned(pail, P(0.1f, 0f, 0.14f, 0.2f, 0.15f, 0.21f, 0.13f, 0.21f, 0.1f, 0.04f, 0f, 0.04f), 16, Paint("#E4574A"), new Vector4(0.35f, 0f, 0f, 0f));
                Box(pail + new Vector3(0.34f, 0.03f, 0.1f), new Vector3(0.3f, 0.025f, 0.035f), Paint("#3E8ED0"), new Vector4(0.35f, 0f, 0f, 0f), 35f, 0.01f);
                Vector3 castle = G(c + new Vector2(-0.25f, -0.15f), 0.08f);
                foreach (Vector2 t in new[] { new Vector2(0f, 0f), new Vector2(0.24f, 0.05f), new Vector2(0.08f, 0.24f) })
                    Turned(castle + new Vector3(t.X, 0f, t.Y), P(0.12f, 0f, 0.1f, 0.17f + 0.08f * t.X, 0.115f, 0.18f + 0.08f * t.X, 0.02f, 0.3f + 0.1f * t.X, 0f, 0.3f + 0.1f * t.X), 12, Shapes.Flat(Pal.Hex("#D8B97C")), new Vector4(0.05f, 0f, 0f, 0.6f));
            }

            private void Trampoline()
            {
                Begin("ParkTrampoline");
                Vector3 c = G(S(ParkSpotKind.Trampoline));
                float R = ParkMap.TrampolineRadius, y = ParkMap.TrampolineTop;
                for (int i = 0; i < 8; i++)
                {
                    float a = (i + 0.5f) / 8f * 2f * Pi;
                    Vector3 top = c + new Vector3((float)Math.Cos(a) * (R - 0.08f), y - 0.04f, (float)Math.Sin(a) * (R - 0.08f)), foot = new Vector3(top.X + (float)Math.Cos(a) * 0.1f, c.Y - 0.03f, top.Z + (float)Math.Sin(a) * 0.1f);
                    Shapes.Tube(_m, SceneryMat.Solid, new[] { foot, top }, new[] { 0.035f, 0.035f }, 8, Paint("#8C96A0"), extra: new Vector4(0.5f, 0f, 0f, 0f));
                }
                // vòng đệm 2 màu xen kẽ
                PaintFn pad = (p, n) =>
                {
                    float a = (float)Math.Atan2(p.Z, p.X) / (2f * Pi) * 16f;
                    return Pal.Hex(((int)Math.Floor(a) & 1) == 0 ? "#F2B632" : "#3FA7C9");
                };
                Turned(c, P(R - 0.34f, y - 0.02f, R - 0.32f, y + 0.025f, R - 0.1f, y + 0.035f, R + 0.02f, y + 0.005f, R + 0.02f, y - 0.05f, R - 0.1f, y - 0.07f).Reversed(), 64, pad, new Vector4(0.25f, 0f, 0f, 0f));
                // mặt bạt đen, lõm nhẹ giữa
                Turned(c, P(0f, y - 0.045f, 0.7f, y - 0.03f, R - 0.3f, y - 0.005f).Reversed(), 40, (p, n) => Pal.Mul(Pal.Hex("#3B4450"), 0.9f + 0.3f * ((float)Math.Floor(new Vector2(p.X, p.Z).Length() * 5f) % 2f)), new Vector4(0.15f, 0f, 0f, 0f));
                Shade(S(ParkSpotKind.Trampoline), R + 0.3f, 0.5f);
            }

            /// <summary>Cầu trượt gỗ hình nhà nhỏ: thang bậc phía tây, sàn có mái, máng trượt xanh phía đông.</summary>
            private void Slide()
            {
                Begin("ParkSlide");
                Vector3 c = G(S(ParkSpotKind.Slide));
                float top = ParkMap.SlideTop, from = ParkMap.DeckFrom, to = ParkMap.DeckTo, mid = (from + to) * 0.5f;
                const float half = 0.36f;
                PaintFn post = Wood(StructureGen.WoodPost, 21), light = Wood(StructureGen.WoodLight, 23);
                foreach (float x in new[] { from, to })
                    foreach (float z in new[] { -half, half }) Box(c + new Vector3(x, 1.12f, z), new Vector3(0.09f, 2.3f, 0.09f), post, WoodExtra, 0f, 0.02f);
                Box(c + new Vector3(mid, top - 0.035f, 0f), new Vector3(to - from + 0.1f, 0.06f, half * 2f), light, WoodExtra, 0f, 0.02f);
                foreach (float z in new[] { -half, half })   // lan can 2 bên sàn
                    foreach (float y in new[] { 0.22f, 0.42f }) Box(c + new Vector3(mid, top + y, z), new Vector3(to - from, 0.06f, 0.035f), light, WoodExtra, 0f, 0.012f);
                // mái 2 dốc đỏ cam
                foreach (float side in new[] { -1f, 1f })
                    Box(c + new Vector3(mid, top + 1.1f, side * 0.25f), new Vector3(to - from + 0.34f, 0.05f, 0.62f), Paint(side < 0f ? "#D9653B" : "#CC5A33"), new Vector4(0.2f, 0f, 0f, 0f), 0f, 0.02f, side * 32f);
                // thang: 2 tay vịn + 6 bậc
                const int steps = 6;
                float x0 = ParkMap.LadderX - 0.22f;
                for (int i = 0; i < steps; i++)
                {
                    float u = (i + 0.7f) / steps;
                    Box(c + new Vector3(Lerp(x0, from, u), top * u - 0.05f, 0f), new Vector3(0.2f, 0.05f, half * 1.7f), light, WoodExtra, 0f, 0.015f);
                }
                foreach (float z in new[] { -half, half })
                    Shapes.Tube(_m, SceneryMat.Solid, new[] { c + new Vector3(x0 - 0.05f, -0.03f, z), c + new Vector3(from, top - 0.02f, z) }, new[] { 0.045f, 0.045f }, 8, post, extra: new Vector4(0.08f, 0f, 0.6f, 0f));
                // máng trượt: đáy cong lòng máng + 2 thành
                const int n = 18;
                PaintFn chute = Paint("#49A9C4"), lip = Paint("#F4C542");
                for (int i = 0; i < n; i++)
                {
                    float xa = Lerp(to, ParkMap.ChuteEnd + 0.06f, i / (float)n), xb = Lerp(to, ParkMap.ChuteEnd + 0.06f, (i + 1) / (float)n);
                    float ya = ParkSpots.ChuteHeight(xa) - 0.03f, yb = ParkSpots.ChuteHeight(xb) - 0.03f, len = (float)Math.Sqrt((xb - xa) * (xb - xa) + (yb - ya) * (yb - ya)), tilt = (float)Math.Atan2(yb - ya, xb - xa) * 180f / Pi;
                    var at = new Vector3((xa + xb) * 0.5f, (ya + yb) * 0.5f, 0f);
                    Box(c + at, new Vector3(len + 0.02f, 0.03f, half * 1.5f), chute, new Vector4(0.45f, 0f, 0f, 0f), 0f, 0f, 0f, tilt);
                    foreach (float z in new[] { -half * 0.8f, half * 0.8f })
                        Box(c + at + new Vector3(0f, 0.08f, z), new Vector3(len + 0.02f, 0.18f, 0.035f), lip, new Vector4(0.4f, 0f, 0f, 0f), 0f, 0f, 0f, tilt);
                }
                Box(c + new Vector3(ParkMap.ChuteEnd - 0.15f, 0.04f, 0f), new Vector3(0.08f, 0.16f, half * 1.4f), post, WoodExtra);
                Shade(S(ParkSpotKind.Slide) + new Vector2(mid, 0f), 1.1f, 0.45f);
            }

            private void Scratch()
            {
                Begin("ParkScratch");
                for (int i = 0; i < 2; i++)
                {
                    Vector3 at = G(ParkMap.ScratchPost(i));
                    Box(at + new Vector3(0f, 0.03f, 0f), new Vector3(0.52f, 0.07f, 0.52f), Wood(StructureGen.WoodLight, 31 + i), WoodExtra, 0f, 0.02f);
                    var rope = new List<Vector2>();
                    float tall = i == 0 ? 1.25f : 0.98f;
                    for (float y = 0.06f; y < tall; y += 0.032f)   // dây thừng quấn từng vòng
                    {
                        rope.Add(new Vector2(0.088f, y));
                        rope.Add(new Vector2(0.102f, y + 0.016f));
                    }
                    Turned(at, rope.ToArray(), 16, (p, n) => Pal.Mul(Pal.Hex("#CDA66B"), 0.78f + 0.26f * Fbm(p.Y * 30f, (float)Math.Atan2(p.Z, p.X) * 3f, 2, 33)), new Vector4(0.05f, 0f, 0f, 0f));
                    string cap = i == 0 ? "#E98BA0" : "#7FB7D9";
                    Turned(at + new Vector3(0f, tall, 0f), P(0f, 0f, 0.24f, 0f, 0.27f, 0.035f, 0.24f, 0.07f, 0f, 0.085f), 24, Paint(cap), new Vector4(0.1f, 0f, 0f, 0f));
                    if (i == 0)   // tai mèo trên đỉnh trụ cao
                        foreach (float x in new[] { -0.12f, 0.12f })
                            Turned(at + new Vector3(x, tall + 0.06f, 0f), P(0.065f, 0f, 0.04f, 0.07f, 0f, 0.14f), 4, Paint(cap), new Vector4(0.1f, 0f, 0f, 0f));
                    Shade(ParkMap.ScratchPost(i), 0.6f, 0.35f);
                }
            }

            private void Picnic()
            {
                Begin("ParkPicnic");
                Vector3 c = G(S(ParkSpotKind.Picnic), 0.022f);
                const int nx = 14, nz = 10;
                const float w = 2.6f, d = 1.9f;
                int start = _m.VertexCount;
                Vector4 red = Pal.Hex("#DE6B5E"), cream = Pal.Hex("#FFF4E0"), pink = Pal.Hex("#F0B0A0");
                for (int j = 0; j < nz; j++)
                    for (int i = 0; i < nx; i++)   // ô ca rô: mỗi ô 4 đỉnh riêng cho màu sắc nét
                    {
                        bool a = (i & 1) == 0, b = (j & 1) == 0;
                        Vector4 col = a && b ? red : a || b ? pink : cream;
                        int v = _m.VertexCount;
                        for (int k = 0; k < 4; k++)
                        {
                            float x = ((i + (k & 1)) / (float)nx - 0.5f) * w, z = ((j + (k >> 1)) / (float)nz - 0.5f) * d;
                            float y = 0.012f * (float)Math.Sin(x * 5f + z * 2f) + 0.01f * (float)Math.Sin(z * 7f);
                            Vector2 at = S(ParkSpotKind.Picnic) + new Vector2(x, z);
                            _m.AddVertex(new Vector3(at.X, ParkMap.Height(at) + 0.03f + y, at.Y), Vector3.UnitY, col, new Vector2(x, z), new Vector4(0.05f, 0f, 0f, 0f));
                        }
                        _m.AddQuad(SceneryMat.Solid, v, v + 2, v + 3, v + 1);
                    }
                // giỏ mây, gối tròn
                Vector3 basket = c + new Vector3(0.95f, 0f, 0.68f);
                PaintFn wicker = (p, n) => Pal.Mul(Pal.Hex("#B98548"), 0.75f + 0.4f * (((int)Math.Floor(p.Y * 40f) + (int)Math.Floor(Math.Atan2(p.Z, p.X) * 9f)) & 1));
                Turned(basket, P(0.17f, 0f, 0.22f, 0.18f, 0.235f, 0.2f, 0.2f, 0.2f, 0.16f, 0.05f, 0f, 0.05f), 20, wicker, new Vector4(0.1f, 0f, 0f, 0f));
                var arc = new List<Vector3>();
                var thick = new List<float>();
                for (int i = 0; i <= 10; i++)
                {
                    float a = i / 10f * Pi;
                    arc.Add(basket + new Vector3((float)Math.Cos(a) * 0.21f, 0.18f + (float)Math.Sin(a) * 0.2f, 0f));
                    thick.Add(0.016f);
                }
                Shapes.Tube(_m, SceneryMat.Solid, arc, thick, 6, wicker, extra: new Vector4(0.1f, 0f, 0f, 0f));
                foreach (Vector3 fruit in new[] { new Vector3(-0.06f, 0.2f, 0.02f), new Vector3(0.07f, 0.2f, -0.05f), new Vector3(0.03f, 0.2f, 0.09f) })
                    Shapes.Ico(_m, SceneryMat.Solid, Shapes.Place(basket + fruit), new Vector3(0.07f), 2, null, Paint(fruit.Z > 0.05f ? "#F0A832" : "#D8402F"), true, -2f, new Vector4(0.4f, 0f, 0f, 0f));
                Shapes.Ico(_m, SceneryMat.Solid, Shapes.Place(c + new Vector3(-1f, 0.07f, 0.7f)), new Vector3(0.25f, 0.09f, 0.2f), 2, null, Paint("#8FC1B5"), true, -2f, new Vector4(0.08f, 0f, 0f, 0f));
            }

            /// <summary>Máy thổi bong bóng trên bệ đá (có file model thì dùng model).</summary>
            private void Bubbles()
            {
                Begin("ParkBubbles");
                Vector3 c = G(S(ParkSpotKind.Bubbles));
                Turned(c, P(0.36f, -0.04f, 0.36f, 0.06f, 0.3f, 0.1f, 0.28f, 0.3f, 0.34f, 0.34f, 0.34f, 0.39f, 0.3f, 0.41f, 0f, 0.41f), 24, Stone(Pal.Hex("#CFC2AA"), 41), StoneExtra);
                _s.Placements.Add(new WalkPlacement { Slot = "Toy_BubbleMachine", Pos = c + new Vector3(0f, 0.41f, 0f), Yaw = 0f, Seed = _seed++ });
                if (Has("Toy_BubbleMachine")) return;
                _s.Placements.RemoveAt(_s.Placements.Count - 1);
                Box(c + new Vector3(0f, 0.55f, 0f), new Vector3(0.34f, 0.28f, 0.26f), Wood(StructureGen.WoodLight, 43), WoodExtra);
                Turned(c + new Vector3(0f, 0.69f, 0f), P(0.04f, 0f, 0.05f, 0.1f, 0.16f, 0.24f, 0.17f, 0.25f, 0.03f, 0.1f), 16, Paint("#D9A441"), new Vector4(0.5f, 0f, 0f, 0f));
            }

            /// <summary>Cổng vào: 2 trụ đá, vòm gỗ cong, bàn chân mèo ở giữa.</summary>
            private void Gate()
            {
                Begin("ParkGate");
                float z = -ParkMap.FenceRadius;
                foreach (float x in new[] { -1.55f, 1.55f })
                {
                    Vector3 at = G(new Vector2(x, z));
                    Box(at + new Vector3(0f, 0.95f, 0f), new Vector3(0.42f, 2f, 0.42f), Stone(Pal.Hex("#CBBDA3"), _seed++), StoneExtra, 0f, 0.04f);
                    Box(at + new Vector3(0f, 1.99f, 0f), new Vector3(0.54f, 0.1f, 0.54f), Stone(Pal.Hex("#B3A58B"), _seed++), StoneExtra, 0f, 0.03f);
                    Shapes.RoundedBox(_m, SceneryMat.Glow, Shapes.Place(at + new Vector3(0f, 2.16f, 0f)), new Vector3(0.22f, 0.22f, 0.22f), Shapes.Flat(Pal.Hex("#FFD27A", 0f)), 0.03f);
                    Box(at + new Vector3(0f, 2.31f, 0f), new Vector3(0.3f, 0.05f, 0.3f), Wood(StructureGen.WoodPost, _seed++), WoodExtra);
                    _s.Lamps.Add(at + new Vector3(0f, 2.16f, 0f));
                }
                var arc = new List<Vector3>();
                var thick = new List<float>();
                float y0 = ParkMap.Height(0f, z);
                for (int i = 0; i <= 16; i++)
                {
                    float a = i / 16f * Pi;
                    arc.Add(new Vector3(-(float)Math.Cos(a) * 1.5f, y0 + 2f + (float)Math.Sin(a) * 1.05f, z));
                    thick.Add(0.07f);
                }
                Shapes.Tube(_m, SceneryMat.Solid, arc, thick, 8, Wood(StructureGen.WoodPost, 51), extra: new Vector4(0.08f, 0f, 0.6f, 0f));
                var sign = new Vector3(0f, y0 + 2.62f, z);
                Turned2(sign, 0.46f, "#F6E6C4");
                Pad(sign, 1.55f, "#E2725B");
                Shade(new Vector2(-1.55f, z), 0.8f, 0.3f);
                Shade(new Vector2(1.55f, z), 0.8f, 0.3f);
            }

            /// <summary>Đĩa gỗ tròn đứng, 2 mặt.</summary>
            private void Turned2(Vector3 at, float r, string hex)
            {
                Matrix4x4 up = Matrix4x4.CreateRotationX(Pi / 2f) * Matrix4x4.CreateTranslation(at);
                Shapes.Lathe(_m, SceneryMat.Solid, up, P(0f, -0.035f, r - 0.02f, -0.035f, r, -0.015f, r, 0.015f, r - 0.02f, 0.035f, 0f, 0.035f), 32, Paint(hex), new Vector4(0.12f, 0f, 0.3f, 0f));
            }

            /// <summary>Bàn chân mèo nổi ở cả 2 mặt biển.</summary>
            private void Pad(Vector3 at, float k, string hex)
            {
                PaintFn c = Paint(hex);
                var extra = new Vector4(0.2f, 0f, 0f, 0f);
                Shapes.Ico(_m, SceneryMat.Solid, Shapes.Place(at + new Vector3(0f, -0.07f, 0f)), new Vector3(0.13f * k, 0.1f * k, 0.05f), 2, null, c, true, -2f, extra);
                for (int i = 0; i < 4; i++)
                {
                    float a = (-51f + i * 34f) * Pi / 180f;
                    Shapes.Ico(_m, SceneryMat.Solid, Shapes.Place(at + new Vector3((float)Math.Sin(a) * 0.17f * k, -0.07f + (float)Math.Cos(a) * 0.17f * k, 0f)), new Vector3(0.042f * k, 0.053f * k, 0.05f), 2, null, c, true, -2f, extra);
                }
            }

            private void Furniture()
            {
                // rào gỗ quanh công viên, chừa cổng
                const int n = 54;
                for (int i = 0; i < n; i++)
                {
                    float a0 = (i / (float)n) * 2f * Pi - Pi / 2f, a1 = ((i + 1) / (float)n) * 2f * Pi - Pi / 2f;
                    Vector2 p = new Vector2((float)Math.Cos(a0), (float)Math.Sin(a0)) * ParkMap.FenceRadius, q = new Vector2((float)Math.Cos(a1), (float)Math.Sin(a1)) * ParkMap.FenceRadius;
                    if (i == 0) p = new Vector2(1.8f, -ParkMap.FenceRadius);
                    if (i == n - 1) q = new Vector2(-1.8f, -ParkMap.FenceRadius);
                    Vector2 mid = (p + q) * 0.5f;
                    if (Has("Walk_Fence") && i > 0 && i < n - 1)
                        _s.Placements.Add(new WalkPlacement { Slot = "Walk_Fence", Pos = G(mid, -0.03f), Yaw = WalkPlacement.YawAlong(q - p), Length = Vector2.Distance(p, q), Seed = _seed++ });
                    else if (Vector2.Distance(p, q) > 0.3f)
                    {
                        Begin("ParkFence");
                        StructureGen.FencePost(_m, G(p), _seed++);
                        StructureGen.FencePost(_m, G(q), _seed++);
                        StructureGen.FenceRails(_m, G(p), G(q), _seed++);
                    }
                }
                foreach (Vector4 b in ParkMap.Benches)
                {
                    Vector2 at = new Vector2(b.X, b.Y), face = new Vector2(b.Z, b.W) - at;
                    if (Has("Walk_Bench")) _s.Placements.Add(new WalkPlacement { Slot = "Walk_Bench", Pos = G(at, -0.02f), Yaw = WalkPlacement.YawFacing(face), Seed = _seed++ });
                    else
                    {
                        Begin("ParkBench");
                        float yaw = WalkPlacement.YawFacing(face);
                        Matrix4x4 xf = Shapes.Place(G(at), yaw);
                        foreach (Vector3 part in new[] { new Vector3(0f, 0.42f, 0f), new Vector3(0f, 0.75f, 0.2f) })
                            Shapes.RoundedBox(_m, SceneryMat.Solid, Matrix4x4.CreateTranslation(part) * xf, part.Z > 0f ? new Vector3(1.5f, 0.3f, 0.05f) : new Vector3(1.5f, 0.06f, 0.42f), Wood(StructureGen.WoodLight, _seed++), 0.02f, WoodExtra);
                        foreach (float x in new[] { -0.62f, 0.62f })
                            Shapes.RoundedBox(_m, SceneryMat.Solid, Matrix4x4.CreateTranslation(x, 0.2f, 0f) * xf, new Vector3(0.08f, 0.44f, 0.36f), Wood(StructureGen.WoodPost, _seed++), 0.02f, WoodExtra);
                    }
                    Shade(at, 0.9f, 0.35f);
                }
                foreach (Vector2 l in ParkMap.Lamps)
                {
                    bool model = Has("Walk_Lantern");
                    if (model) _s.Placements.Add(new WalkPlacement { Slot = "Walk_Lantern", Pos = G(l, -0.05f), Yaw = WalkPlacement.YawFacing(-l), Seed = _seed++ });
                    else
                    {
                        Begin("ParkLantern");
                        StructureGen.GatePost(_m, G(l, -0.05f), _seed++);
                    }
                    _s.Lamps.Add(G(l, model ? 1.42f : 1.63f));
                }
            }

            private void Tree(TreeKind k, Vector2 q, float scale, float block)
            {
                _s.Items.Add(new SceneryItem
                {
                    Kind = PropKind.Tree, Slot = "Tree_" + k, Seed = 9300 + (int)k * 10 + (k == TreeKind.GreatOak ? 0 : _rnd.Int(4)), Pos = G(q, -0.05f), Scale = (float)Math.Round(scale * 10f) / 10f,
                    Tree = k, Yaw = _rnd.Range(0f, 360f), Inside = true, Block = block,
                });
                Shade(q, 2.6f * scale, 0.3f);
                Shade(q, 0.9f, 0.3f);
            }

            private void Trees()
            {
                TreeKind[] inside = { TreeKind.Oak, TreeKind.Cherry, TreeKind.Maple, TreeKind.Birch };
                for (int i = 0; i < ParkMap.Trees.Length; i++) Tree(inside[i], new Vector2(ParkMap.Trees[i].X, ParkMap.Trees[i].Y), i == 0 ? 1.2f : 1f, ParkMap.Trees[i].Z);
                TreeKind[] ring = { TreeKind.Oak, TreeKind.Cherry, TreeKind.Birch, TreeKind.Maple, TreeKind.Oak, TreeKind.Willow };
                for (int i = 0; i < 34; i++)   // vành cây ngoài rào
                {
                    float a = (i + _rnd.Range(-0.3f, 0.3f)) / 34f * 2f * Pi - Pi / 2f, r = _rnd.Range(20f, 27f);
                    Vector2 q = new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * r;
                    if (q.Y < 0f && Math.Abs(q.X) < 4f) continue;   // lối vào cổng
                    TreeKind k = Vector2.Distance(q, S(ParkSpotKind.Pond)) < 15f && i % 2 == 0 ? TreeKind.Willow : ring[_rnd.Int(5)];
                    Tree(k, q, _rnd.Range(0.9f, 1.35f), 0.4f);
                }
                for (int i = 0; i < 250; i++)   // rừng xa trên đồi
                {
                    float a = _rnd.Range(0f, 2f * Pi), r = _rnd.Range(33f, 120f);
                    Vector2 q = new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * r;
                    if (q.Y < 0f && Math.Abs(q.X) < 6f) continue;
                    bool pine = _rnd.Chance(0.35f);
                    TreeKind k = pine ? TreeKind.Pine : _rnd.Chance(0.5f) ? TreeKind.Oak : TreeKind.Birch;
                    _s.Items.Add(new SceneryItem
                    {
                        Kind = PropKind.FarTree, Slot = pine ? "FarTree_Pine" : "FarTree_Broadleaf", Seed = 700 + _rnd.Int(40) + (int)k * 60, Pos = new Vector3(q.X, FarHeight(q.X, q.Y) - 0.3f, q.Y),
                        Scale = (float)Math.Round(_rnd.Range(1.2f, 2.1f) * 10f) / 10f, Tree = k, Yaw = _rnd.Range(0f, 360f),
                    });
                }
            }

            private void Bush(Vector2 q, float r, string tint)
            {
                _s.Items.Add(new SceneryItem
                {
                    Kind = PropKind.Bush, Slot = tint != null ? "Bush_Flower" : "Bush_Round", Seed = 9400 + _rnd.Int(8), Pos = G(q, -0.04f), Scale = (float)Math.Round(r * 10f) / 10f, Inside = true,
                    Yaw = _rnd.Range(0f, 360f), Tint = tint == null ? (Vector4?)null : Pal.Hex(tint),
                });
                Shade(q, r * 1.3f, 0.35f);
            }

            private void Clump(Vector2 q, ClumpKind k, float scale) => _s.Items.Add(new SceneryItem
            {
                Kind = PropKind.Clump, Slot = "Clump_" + k, Seed = 6000 + (int)k * 100 + _rnd.Int(4), Pos = G(q, -0.015f), Clump = k, Yaw = _rnd.Range(0f, 360f), Scale = scale * _rnd.Range(0.85f, 1.15f), Inside = true,
            });

            private void Flowers()
            {
                string[] tints = { "#F2A0B8", "#FFFFFF", "#F3CF5A", "#B79AE0" };
                for (int i = 0; i < 46; i++)   // bụi + hoa viền chân rào
                {
                    float a = (i + 0.5f) / 46f * 2f * Pi - Pi / 2f;
                    Vector2 q = new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * (ParkMap.FenceRadius + _rnd.Range(0.7f, 1.3f));
                    if (q.Y < 0f && Math.Abs(q.X) < 2.6f) continue;
                    Bush(q, _rnd.Range(0.5f, 0.8f), i % 3 == 0 ? tints[i / 3 % 4] : null);
                }
                ClumpKind[] beds = { ClumpKind.Lavender, ClumpKind.Cosmos, ClumpKind.Poppy, ClumpKind.Mix };
                for (int i = 0; i < 40; i++)
                {
                    float a = _rnd.Range(0f, 2f * Pi);
                    Vector2 q = new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * (ParkMap.FenceRadius - _rnd.Range(0.35f, 0.75f));
                    if (ParkMap.PathDistance(q) < 1.2f) continue;
                    Clump(q, beds[(int)((a + 0.4f) * 1.9f) % 4], 0.8f);
                }
                foreach (Vector3 t in ParkMap.Trees)   // gốc cây: khóm cây bóng râm
                    for (int i = 0; i < 4; i++)
                    {
                        float a = _rnd.Range(0f, 2f * Pi);
                        Clump(new Vector2(t.X + (float)Math.Cos(a) * (t.Z + 0.3f), t.Y + (float)Math.Sin(a) * (t.Z + 0.3f)), i % 2 == 0 ? ClumpKind.Hosta : ClumpKind.Fern, 0.7f);
                    }
                Clump(new Vector2(4.3f, 14.2f), ClumpKind.Petals, 1.2f);
                Vector2 pond = S(ParkSpotKind.Pond);
                for (int i = 0; i < 15; i++)   // bờ đông + bắc ao: lau, diên vĩ; bờ tây để trống cho các bé
                {
                    float a = _rnd.Range(-95f, 118f) * Pi / 180f;
                    Vector2 q = pond + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * (ParkMap.PondEdge(a) + _rnd.Range(0f, 0.3f));
                    if (i % 3 == 0) Clump(q, ClumpKind.Iris, 0.8f);
                    else _s.Items.Add(new SceneryItem { Kind = PropKind.Reeds, Slot = "Plant_Reeds", Seed = 9800 + _rnd.Int(6), Pos = G(q, -0.02f), Yaw = _rnd.Range(0f, 360f), Scale = (float)Math.Round(_rnd.Range(0.6f, 0.9f) * 10f) / 10f, Inside = true });
                }
                for (int i = 0; i < 11; i++)   // lá súng
                {
                    float a = _rnd.Range(-60f, 100f) * Pi / 180f;
                    Vector2 q = pond + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * _rnd.Range(1.4f, 2.7f);
                    _s.Items.Add(new SceneryItem { Kind = PropKind.LilyPad, Slot = "Plant_LilyPad", Seed = 9850 + i % 5, Pos = new Vector3(q.X, ParkMap.PondLevel, q.Y), Yaw = _rnd.Range(0f, 360f), Scale = _rnd.Range(0.18f, 0.28f), Flag = i % 4 == 1, Inside = true });
                }
                for (int i = 0; i < 9; i++)   // đá cuội quanh bờ
                {
                    float a = i / 9f * 2f * Pi + _rnd.Range(-0.2f, 0.2f), deg = a * 180f / Pi;
                    if (deg > 140f && deg < 220f) continue;
                    float sz = _rnd.Range(0.25f, 0.5f);
                    Vector2 q = pond + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * (ParkMap.PondEdge(a) + 0.15f);
                    _s.Items.Add(new SceneryItem { Kind = PropKind.Rock, Slot = "Rock_Small", Seed = 9500 + _rnd.Int(12), Pos = G(q, -sz * 0.2f), Yaw = _rnd.Range(0f, 360f), Size = new Vector3(sz, sz * 0.6f, sz * 0.8f), Inside = true, Wet = 0.3f, Moss = 0.3f, Faceted = false });
                }
            }
        }

        /// <summary>Đường viền viết từ trong ra ngoài: đảo lại để mặt ngửa lên trên.</summary>
        private static Vector2[] Reversed(this Vector2[] p)
        {
            Array.Reverse(p);
            return p;
        }
    }
}
