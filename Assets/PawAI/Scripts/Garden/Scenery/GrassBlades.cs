using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading.Tasks;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    /// <summary>
    /// Lưới lá cỏ gọn (22/12): chỉ vị trí, pháp tuyến, màu 8 bit (A = độ lay theo gió) — 28 byte / đỉnh thay vì 64, vì cả vườn có vài trăm nghìn đỉnh cỏ.
    /// Vẽ bằng shader PawAI/Grass (đặc, không cắt alpha nên máy tầm trung vẽ nhanh hơn thẻ cỏ cũ).
    /// </summary>
    public sealed class BladeMesh
    {
        public readonly string Name;
        public readonly List<Vector3> Pos = new List<Vector3>();
        public readonly List<Vector3> Nrm = new List<Vector3>();

        /// <summary>Màu tuyến tính 8 bit: R | G &lt;&lt; 8 | B &lt;&lt; 16 | A &lt;&lt; 24.</summary>
        public readonly List<uint> Col = new List<uint>();
        public readonly List<int> Tris = new List<int>();

        public BladeMesh(string name) => Name = name;

        public int VertexCount => Pos.Count;
        public int TriangleCount => Tris.Count / 3;
        public bool IsEmpty => Tris.Count == 0;

        public int Add(Vector3 p, Vector3 n, Vector4 c, float sway)
        {
            Pos.Add(p);
            Nrm.Add(n);
            Col.Add(Byte(c.X) | (Byte(c.Y) << 8) | (Byte(c.Z) << 16) | (Byte(sway) << 24));
            return Pos.Count - 1;
        }

        /// <summary>Chừa sẵn chỗ cho `verts` đỉnh + `tris` tam giác.</summary>
        public void Reserve(int verts, int tris)
        {
            Pos.Capacity = Nrm.Capacity = Col.Capacity = Math.Max(Pos.Capacity, verts);
            Tris.Capacity = Math.Max(Tris.Capacity, tris * 3);
        }

        /// <summary>Xoá sạch để dựng khúc khác (giữ chỗ chứa, khỏi cấp phát lại).</summary>
        public void Clear()
        {
            Pos.Clear();
            Nrm.Clear();
            Col.Clear();
            Tris.Clear();
        }

        public void Tri(int a, int b, int c)
        {
            Tris.Add(a);
            Tris.Add(b);
            Tris.Add(c);
        }

        private static uint Byte(float v) => (uint)(Clamp01(v) * 255f + 0.5f);
    }

    /// <summary>
    /// Bóng râm sát vật (C# thuần): dưới tán cây, quanh gốc cây / bụi / đá / chân nhà / cột rào đất và cỏ tối dần như ngoài đời —
    /// nhờ vậy đồ vật "ngồi" trên mặt đất chứ không như dán lên. Nướng sẵn vào màu đỉnh, không tốn gì lúc chạy.
    /// </summary>
    public sealed class GroundShade
    {
        private struct Blob
        {
            public float X, Z, Cos, Sin, Hx, Hz, Soft, Dark;
        }

        private const float Cell = 1f;
        private readonly Dictionary<(int, int), List<Blob>> _grid = new Dictionary<(int, int), List<Blob>>();

        /// <summary>Vùng tối hình tròn: tối nhất `dark` trong bán kính `inner`, hết hẳn ở `outer`.</summary>
        public void Disc(Vector2 c, float inner, float outer, float dark) => Add(new Blob { X = c.X, Z = c.Y, Cos = 1f, Hx = inner, Hz = -1f, Soft = Math.Max(0.02f, outer - inner), Dark = dark }, outer);

        /// <summary>Vùng tối hình chữ nhật bo góc (nửa cạnh `half`, xoay `yaw` độ), nhạt dần trong `soft` mét quanh mép.</summary>
        public void Box(Vector2 c, Vector2 half, float yaw, float soft, float dark)
        {
            float a = yaw * Pi / 180f;
            Add(new Blob { X = c.X, Z = c.Y, Cos = (float)Math.Cos(a), Sin = (float)Math.Sin(a), Hx = half.X, Hz = half.Y, Soft = soft, Dark = dark }, half.Length() + soft);
        }

        private void Add(Blob b, float reach)
        {
            int x0 = (int)Math.Floor((b.X - reach) / Cell), x1 = (int)Math.Floor((b.X + reach) / Cell);
            int z0 = (int)Math.Floor((b.Z - reach) / Cell), z1 = (int)Math.Floor((b.Z + reach) / Cell);
            for (int x = x0; x <= x1; x++)
            for (int z = z0; z <= z1; z++)
            {
                if (!_grid.TryGetValue((x, z), out List<Blob> l)) _grid[(x, z)] = l = new List<Blob>();
                l.Add(b);
            }
        }

        /// <summary>Độ tối 0 (thoáng) .. 1 tại (x, z).</summary>
        public float At(float x, float z)
        {
            if (!_grid.TryGetValue(((int)Math.Floor(x / Cell), (int)Math.Floor(z / Cell)), out List<Blob> l)) return 0f;
            float light = 1f;
            foreach (Blob b in l)
            {
                float dx = x - b.X, dz = z - b.Z, d;
                if (b.Hz < 0f) d = (float)Math.Sqrt(dx * dx + dz * dz) - b.Hx;
                else
                {
                    // toạ độ trong khung hộp (Unity: yaw quay theo chiều kim đồng hồ nhìn từ trên)
                    float lx = Math.Abs(dx * b.Cos - dz * b.Sin) - b.Hx, lz = Math.Abs(dx * b.Sin + dz * b.Cos) - b.Hz;
                    float ox = Math.Max(0f, lx), oz = Math.Max(0f, lz);
                    d = (float)Math.Sqrt(ox * ox + oz * oz) + Math.Min(0f, Math.Max(lx, lz));
                }
                if (d >= b.Soft) continue;
                float k = 1f - Clamp01(d / b.Soft);
                light *= 1f - b.Dark * k * k * (3f - 2f * k);
            }
            return 1f - light;
        }

        /// <summary>Gom mọi vật đứng yên của bản bố trí vườn.</summary>
        public static GroundShade From(SceneryPlan plan)
        {
            var g = new GroundShade();
            foreach (SceneryItem it in plan.Items)
            {
                var c = new Vector2(it.Pos.X, it.Pos.Z);
                switch (it.Kind)
                {
                    case PropKind.Tree:
                    {
                        float trunk = it.Model != null ? it.Model.TrunkRadius : 0.16f * it.Scale, crown = it.Model != null ? it.Model.CanopyRadius : 1.6f * it.Scale;
                        g.Disc(c, trunk * 0.8f, trunk + 0.6f, 0.5f);
                        g.Disc(c, crown * 0.25f, crown * 1.1f, 0.22f);
                        break;
                    }
                    case PropKind.Bush: g.Disc(c, it.Scale * 0.6f, it.Scale * 1.35f, 0.55f); break;
                    case PropKind.Rock:
                    {
                        float r = Math.Max(it.Size.X, it.Size.Z) * 0.5f;
                        if (r > 0.13f) g.Disc(c, r * 0.65f, r + 0.1f + r * 0.35f, 0.45f);
                        break;
                    }
                    case PropKind.House: g.Box(c, new Vector2(1.45f, 1.3f), it.Yaw, 0.7f, 0.55f); break;
                    case PropKind.FencePost: g.Disc(c, 0.05f, 0.32f, 0.35f); break;
                    case PropKind.GatePost: g.Disc(c, 0.12f, 0.45f, 0.4f); break;
                    case PropKind.FarTree: if (Math.Abs(it.Pos.X) < 40f && Math.Abs(it.Pos.Z) < 45f) g.Disc(c, 0.4f, 1.9f * it.Scale, 0.4f); break;
                }
            }
            foreach (DressingSpot d in GardenSpots.Dressing) g.Box(d.At, d.Half * 0.9f, d.Yaw, 0.3f, 0.5f);
            foreach (float s in new[] { -1f, 1f }) g.Box(GardenSpots.Bridge + new Vector2(s * GardenSpots.BridgeLength * 0.42f, 0f), new Vector2(0.25f, GardenSpots.BridgeWidth * 0.5f), 0f, 0.35f, 0.5f);
            return g;
        }
    }

    /// <summary>Dựng khóm lá cỏ + hoa nhỏ mọc trong thảm cỏ (hình học thật, không thẻ ảnh).</summary>
    public static class GrassBlades
    {
        private static readonly Vector4 Dry = Pal.Hex("#B3A565"), Petal = Pal.Hex("#F7F4EA"), Yolk = Pal.Hex("#EDBB2E"), Butter = Pal.Hex("#F2CE3A"), Violet = Pal.Hex("#9A86D6"), SeedHead = Pal.Hex("#C9B98A");

        /// <summary>
        /// 1 khóm `blades` lá quanh `root`, ngả ra ngoài. `ground` = màu cỏ của nền ngay dưới gốc (khóm hòa vào thảm), `dark` = độ tối chỗ đó,
        /// `dry` 0..1 = phần lá úa vàng. Lá cong 1 phía: 4 đỉnh, 2 tam giác. `tall` = cỏ dại cao: lá 5 đỉnh cong mềm hơn, thi thoảng có bông cỏ.
        /// </summary>
        public static void Tuft(BladeMesh m, Vector3 root, Vector3 up, int seed, float height, float spread, int blades, float width, Vector4 ground, float dark, float dry, bool tall = false)
        {
            float light = 1f - dark, hue = (Rand(seed, 1, 61) - 0.5f) * 0.9f, turn = Rand(seed, 2, 61) * 6.283f;
            for (int b = 0; b < blades; b++)
            {
                float r1 = Rand(seed, b, 62), r2 = Rand(seed, b, 63), r3 = Rand(seed, b, 64), r4 = Rand(seed, b, 65);
                float a = turn + (b + (r1 - 0.5f) * 0.9f) * 6.283f / blades;
                var dir = new Vector3((float)Math.Cos(a), 0f, (float)Math.Sin(a));
                float twist = a + (r2 - 0.5f) * 1.6f;
                var lean = new Vector3((float)Math.Cos(twist), 0f, (float)Math.Sin(twist));
                var side = new Vector3(-lean.Z, 0f, lean.X) * (width * (0.75f + 0.5f * r3) * 0.5f);
                float h = height * (0.62f + 0.6f * r4), curve = 0.35f + 0.75f * r2;
                Vector3 p = root + dir * (spread * (0.25f + 0.75f * r3));
                Vector4 c = r1 < dry ? Pal.Lerp(ground, Dry, 0.7f) : Pal.Vary(ground, hue + (r3 - 0.5f) * 0.7f, 0.05f, 0.16f);
                Vector4 cb = Pal.Mul(c, 0.5f * light), cm = Pal.Mul(c, 0.95f * light), ct = Pal.Mul(c, 1.45f * light);
                Vector3 n = Vector3.Normalize(up + lean * 0.22f + side * (r4 > 0.5f ? 14f : -14f));
                float sway = Math.Min(tall ? 1f : 0.5f, h * 2.6f);   // lá cỏ thấp không quá 0,5: shader chỉ rẽ lá quá 0,5 ra khỏi đường nhìn của camera đi dạo
                Vector3 tip = p + Vector3.UnitY * (h * (1f - 0.22f * curve)) + lean * (h * 0.62f * curve);
                if (tall)
                {
                    Vector3 mid = p + Vector3.UnitY * (h * 0.58f) + lean * (h * 0.17f * curve);
                    int i0 = m.Add(p - side, n, cb, 0f), i1 = m.Add(p + side, n, cb, 0f);
                    int i2 = m.Add(mid + side * 0.8f, n, cm, sway * 0.35f), i3 = m.Add(mid - side * 0.8f, n, cm, sway * 0.35f), i4 = m.Add(tip, n, ct, sway);
                    m.Tri(i0, i3, i2);
                    m.Tri(i0, i2, i1);
                    m.Tri(i3, i4, i2);
                }
                else
                {
                    float s = r1 > 0.5f ? 1f : -1f;
                    Vector3 mid = p + Vector3.UnitY * (h * 0.52f) + lean * (h * 0.2f * curve) + side * (s * 0.95f);
                    int i0 = m.Add(p - side * s, n, cb, 0f), i1 = m.Add(p + side * s, n, cb, 0f), i2 = m.Add(mid, n, cm, sway * 0.35f), i3 = m.Add(tip, n, ct, sway);
                    m.Tri(i0, i1, i2);
                    m.Tri(i0, i2, i3);
                }
            }
            if (tall && Rand(seed, 3, 61) < 0.35f) Seeds(m, root, up, seed, height * 1.25f, light);
        }

        /// <summary>Cọng bông cỏ: cọng mảnh + bông thon màu rơm, vươn cao hơn khóm.</summary>
        private static void Seeds(BladeMesh m, Vector3 root, Vector3 up, int seed, float height, float light)
        {
            for (int k = 0; k < 2; k++)
            {
                float a = Rand(seed, k, 71) * 6.283f, h = height * (0.85f + 0.3f * Rand(seed, k, 72));
                var lean = new Vector3((float)Math.Cos(a), 0f, (float)Math.Sin(a));
                var side = new Vector3(-lean.Z, 0f, lean.X);
                Vector3 top = root + Vector3.UnitY * (h * 0.93f) + lean * (h * 0.3f), neck = root + Vector3.UnitY * (h * 0.74f) + lean * (h * 0.17f);
                Vector3 n = Vector3.Normalize(up + lean * 0.2f);
                Vector4 c = Pal.Mul(SeedHead, light), cs = Pal.Mul(SeedHead, 0.55f * light);
                float sway = Math.Min(1f, h * 2.2f);
                int s0 = m.Add(root - side * 0.0022f, n, cs, 0f), s1 = m.Add(root + side * 0.0022f, n, cs, 0f), s2 = m.Add(neck, n, cs, sway * 0.7f);
                m.Tri(s0, s2, s1);
                Vector3 mid = Vector3.Lerp(neck, top, 0.4f);
                int h0 = m.Add(neck, n, cs, sway * 0.7f), h1 = m.Add(mid + side * 0.009f, n, c, sway * 0.85f), h2 = m.Add(mid - side * 0.009f, n, c, sway * 0.85f), h3 = m.Add(top, n, c, sway);
                m.Tri(h0, h2, h1);
                m.Tri(h2, h3, h1);
            }
        }

        /// <summary>Hoa nhỏ mọc lẫn trong thảm cỏ: 0 cúc trắng nhụy vàng, 1 mao lương vàng, 2 hoa tím li ti. `size` = bán kính bông (m).</summary>
        public static void LawnFlower(BladeMesh m, Vector3 root, int seed, int kind, float height, float size, float light)
        {
            float a0 = Rand(seed, 1, 81) * 6.283f, tilt = (Rand(seed, 2, 81) - 0.5f) * 0.5f;
            var lean = new Vector3((float)Math.Cos(a0), 0f, (float)Math.Sin(a0));
            Vector3 head = root + Vector3.UnitY * height + lean * (height * 0.25f);
            Vector3 n = Vector3.Normalize(Vector3.UnitY + lean * tilt), ax = Vector3.Normalize(Vector3.Cross(n, new Vector3(0.31f, 0.2f, 0.93f))), ay = Vector3.Cross(ax, n);
            float sway = Math.Min(1f, height * 2.6f);
            Vector4 stem = Pal.Mul(GrassStem, light), petal = Pal.Mul(kind == 0 ? Petal : kind == 1 ? Butter : Violet, light), eye = Pal.Mul(kind == 0 ? Yolk : kind == 1 ? Yolk : Butter, light);
            var side = new Vector3(-lean.Z, 0f, lean.X) * 0.003f;
            m.Tri(m.Add(root - side, n, Pal.Mul(stem, 0.6f), 0f), m.Add(head, n, stem, sway), m.Add(root + side, n, Pal.Mul(stem, 0.6f), 0f));
            // cánh: hình sao 2 bán kính (đầu cánh / kẽ cánh)
            int petals = kind == 0 ? 8 : 5;
            int c = m.Add(head - n * (size * 0.12f), n, Pal.Mul(petal, 0.8f), sway), first = m.VertexCount;
            for (int k = 0; k < petals * 2; k++)
            {
                float a = a0 + k * 3.14159f / petals, r = size * (k % 2 == 0 ? 0.92f + 0.16f * Rand(seed, k, 82) : kind == 0 ? 0.62f : 0.7f);
                m.Add(head + ax * ((float)Math.Cos(a) * r) + ay * ((float)Math.Sin(a) * r) + n * (size * (k % 2 == 0 ? 0.18f : 0.02f)), n, k % 2 == 0 ? petal : Pal.Mul(petal, 0.78f), sway);
            }
            for (int k = 0; k < petals * 2; k++) m.Tri(c, first + (k + 1) % (petals * 2), first + k);
            // nhụy
            int e = m.Add(head + n * (size * 0.2f), n, Pal.Mul(eye, 1.1f), sway), ring = m.VertexCount;
            for (int k = 0; k < 5; k++)
            {
                float a = a0 + k * 1.2566f;
                m.Add(head + (ax * (float)Math.Cos(a) + ay * (float)Math.Sin(a)) * (size * 0.33f) + n * (size * 0.05f), n, Pal.Mul(eye, 0.8f), sway);
            }
            for (int k = 0; k < 5; k++) m.Tri(e, ring + (k + 1) % 5, ring + k);
        }

        private static readonly Vector4 GrassStem = Pal.Hex("#6E8F3A");
    }

    /// <summary>
    /// Thảm cỏ (22/12 làm lại): từng khóm lá cỏ 3D rải theo lưới lệch ngẫu nhiên trên nền ảnh cỏ, gom theo khúc 2,5 m (mỗi khúc 1 lưới, Unity tự bỏ
    /// khúc ngoài camera, khúc xa dùng bản thưa). Trong vườn: cỏ thảm ngắn lẫn cúc trắng; ven rào / gốc cây / quanh đá / mép lối đi cao hơn; ngoài rào: cỏ dại cao có bông.
    /// </summary>
    public static class GrassField
    {
        public const float ChunkSize = 2.5f;

        public sealed class Chunk
        {
            public Vector2 Min;
            public BladeMesh Near;   // đủ khóm
            public BladeMesh Far;    // 1/3 số khóm, lá to hơn (xa camera)
        }

        /// <summary>1 khóm cỏ đã chọn chỗ + tính đủ số liệu, chờ dựng lá.</summary>
        private struct Tuft
        {
            public Vector2 At;
            public Vector3 Root, Up;
            public Vector4 Ground;
            public float Height, Dark, Dry;
            public int Seed;
            public bool Tall, Flowers;
        }

        public static List<Chunk> Build(SceneryPlan plan, GroundShade shade = null, float outsideBand = 5f)
        {
            GardenTerrain t = plan.Terrain;
            GardenLayout l = t.Layout;
            shade = shade ?? GroundShade.From(plan);
            float x0 = l.Min.X - outsideBand, x1 = l.Max.X + outsideBand;
            var xs = new List<float>();
            for (float x = x0; x < x1; x += CellIn) xs.Add(x);
            // 23/12: chọn chỗ từng cột song song, chia về khúc theo đúng thứ tự cột, rồi dựng lá từng khúc song song: lần nào cũng ra y hệt
            var columns = new List<Tuft>[xs.Count];
            Func<Vector2, bool> covered = plan.CoverMap();
            Parallel.For(0, xs.Count, ix => columns[ix] = Column(plan, shade, covered, ix, xs[ix], outsideBand));
            var chunks = new Dictionary<(int, int), Chunk>();
            var content = new Dictionary<Chunk, List<Tuft>>();
            var order = new List<Chunk>();
            foreach (List<Tuft> column in columns)
                foreach (Tuft u in column)
                {
                    Chunk c = At(chunks, u.At, ChunkSize, "Grass");
                    if (!content.TryGetValue(c, out List<Tuft> list))
                    {
                        content[c] = list = new List<Tuft>();
                        order.Add(c);
                    }
                    list.Add(u);
                }
            Parallel.For(0, order.Count, i => Grow(order[i], content[order[i]]));
            return order;
        }

        private const float CellIn = 0.2f, CellOut = 0.4f;

        private static List<Tuft> Column(SceneryPlan plan, GroundShade shade, Func<Vector2, bool> covered, int ix, float x, float outsideBand)
        {
            var o = new List<Tuft>();
            GardenTerrain t = plan.Terrain;
            GardenLayout l = t.Layout;
            float z0 = l.Min.Y - outsideBand, z1 = l.Max.Y + outsideBand;
            int iz = 0;
            for (float z = z0; z < z1; z += CellIn, iz++)
            {
                bool inside = l.Contains(new Vector2(x, z), 0f);
                if (!inside && (ix % 2 != 0 || iz % 2 != 0)) continue;   // ngoài rào: lưới thưa 0,4 m
                float cell = inside ? CellIn : CellOut;
                var q = new Vector2(x + Rand(ix, iz, 1201) * cell, z + Rand(ix, iz, 1202) * cell);
                if (t.WaterSurface(q, out _)) continue;
                GroundMix mix = t.MixAt(q.X, q.Y, out float slope);
                float g = mix.Grass;
                if (g < 0.35f || Rand(ix, iz, 1204) > Smooth(0.3f, 0.7f, g)) continue;
                if (covered(q)) continue;
                GardenZone zone = null;
                foreach (GardenZone zz in l.Zones)
                    if (Vector2.Distance(q, zz.Center) < zz.Radius) { zone = zz; break; }
                if (zone != null && (zone.Type == ZoneType.Bed || zone.Type == ZoneType.Shop || zone.Type == ZoneType.Farm || zone.Type == ZoneType.Adventure || zone.Type == ZoneType.Litter)) continue;
                // cỏ thảm ngắn giữa vườn; cao dần ra ven rào, mép lối đi / bờ hồ (chỗ máy cắt không tới), gốc cây
                float edge = Math.Min(Math.Min(q.X - l.Min.X, l.Max.X - q.X), Math.Min(q.Y - l.Min.Y, l.Max.Y - q.Y));
                float dark = shade.At(q.X, q.Y), wild = inside ? Smooth(1.3f, 0.2f, edge) : 1f;
                float rough = Math.Max(Smooth(0.95f, 0.6f, g) * 0.35f, Smooth(0.2f, 0.45f, dark) * 0.4f);
                float h = Lerp(0.075f, 0.24f, Math.Max(wild, rough)) * (0.8f + 0.5f * Fbm(q.X * 0.8f, q.Y * 0.8f, 2, 1205));
                if (!inside) h = Lerp(0.2f, 0.46f, 0.65f * GardenTerrain.Hay(q.X, q.Y) + 0.35f * Fbm(q.X * 0.3f, q.Y * 0.3f, 2, 1206));   // 23/12: cao thấp theo vạt cỏ
                if (zone != null && zone.Type == ZoneType.Memorial) h *= 0.85f;
                var root = new Vector3(q.X, t.HeightAt(q) - 0.012f, q.Y);
                TerrainMesher.Shade(t, q.X, q.Y, root.Y, mix, slope, out Vector4 ground, out _, out _);
                bool tall = wild > 0.45f;
                o.Add(new Tuft
                {
                    At = q, Root = root, Up = t.NormalAt(q.X, q.Y, 0.1f), Ground = ground, Height = h, Dark = dark, Dry = 0.05f + 0.12f * (1f - mix.Lush),
                    Seed = ix * 7919 + iz, Tall = tall, Flowers = !tall && zone?.Type != ZoneType.TrainingGround,
                });
            }
            return o;
        }

        private static void Grow(Chunk c, List<Tuft> tufts)
        {
            int near = 0, nearTris = 0, far = 0, farTris = 0;   // lá thấp 4 đỉnh 2 tam giác, lá cao 5 đỉnh 3 tam giác; chừa thêm chút cho hoa + bông cỏ
            foreach (Tuft u in tufts)
            {
                near += u.Tall ? 8 * 5 : 6 * 4;
                nearTris += u.Tall ? 8 * 3 : 6 * 2;
                if (u.Seed % 3 != 0) continue;
                far += (u.Tall ? 6 : 5) * 4;
                farTris += (u.Tall ? 6 : 5) * 2;
            }
            c.Near.Reserve(near + near / 8, nearTris + nearTris / 8);
            c.Far.Reserve(far + far / 8, farTris + farTris / 8);
            foreach (Tuft u in tufts)
            {
                bool tall = u.Tall;
                GrassBlades.Tuft(c.Near, u.Root, u.Up, u.Seed, u.Height, tall ? 0.1f : 0.075f, tall ? 8 : 6, tall ? 0.012f : 0.0105f, u.Ground, u.Dark, u.Dry, tall);
                if (u.Seed % 3 == 0) GrassBlades.Tuft(c.Far, u.Root, u.Up, u.Seed, u.Height * 1.15f, tall ? 0.16f : 0.13f, tall ? 6 : 5, tall ? 0.022f : 0.02f, u.Ground, u.Dark, u.Dry);
                // cúc trắng / mao lương / hoa tím mọc thành đám trong thảm cỏ
                if (u.Flowers) Flowers(c.Near, c.Far, u.At, u.Root, u.Seed, u.Height, 1f - u.Dark);
            }
        }

        internal static Chunk At(Dictionary<(int, int), Chunk> chunks, Vector2 q, float size, string prefix)
        {
            var key = ((int)Math.Floor(q.X / size), (int)Math.Floor(q.Y / size));
            if (chunks.TryGetValue(key, out Chunk c)) return c;
            return chunks[key] = new Chunk
            {
                Min = new Vector2(key.Item1 * size, key.Item2 * size),
                Near = new BladeMesh(prefix + "_" + key.Item1 + "_" + key.Item2), Far = new BladeMesh(prefix + "Far_" + key.Item1 + "_" + key.Item2),
            };
        }

        /// <summary>Hoa li ti lẫn trong cỏ: ghi vào bản gần, bản xa (null = khỏi ghi bản đó).</summary>
        internal static void Flowers(BladeMesh near, BladeMesh far, Vector2 q, Vector3 root, int seed, float h, float light)
        {
            float patch = Fbm(q.X * 0.42f + 3f, q.Y * 0.42f, 2, 1211);
            float chance = 0.012f + 0.2f * Smooth(0.56f, 0.72f, patch);
            float r = Rand(seed, 4, 1212);
            if (r > chance) return;
            float pick = Fbm(q.X * 0.25f + 9f, q.Y * 0.25f, 2, 1213) + (Rand(seed, 5, 1212) - 0.5f) * 0.35f;
            int kind = pick < 0.62f ? 0 : pick < 0.72f ? 1 : 2;
            float size = (kind == 0 ? 0.019f : kind == 1 ? 0.014f : 0.011f) * (0.85f + 0.35f * Rand(seed, 6, 1212)), up = h * (0.95f + 0.35f * Rand(seed, 7, 1212));
            if (near != null) GrassBlades.LawnFlower(near, root, seed, kind, up, size, light);
            if (far != null && r < chance * 0.5f) GrassBlades.LawnFlower(far, root, seed, kind, up, size * 1.5f, light);
        }
    }
}
