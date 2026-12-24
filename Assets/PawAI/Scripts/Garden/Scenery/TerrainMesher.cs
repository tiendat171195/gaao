using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading.Tasks;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    /// <summary>Lưới mặt đất + mặt nước đã dựng (Phase 21).</summary>
    public sealed class TerrainMeshes
    {
        /// <summary>Các khúc mặt đất (mỗi khúc 1 renderer: Unity tự bỏ khúc ngoài camera).</summary>
        public readonly List<MeshData> Chunks = new List<MeshData>();

        /// <summary>Lưới va chạm (trong vườn + ven rào): chạm đất, bóng lăn, NavMesh.</summary>
        public MeshData Collider;

        /// <summary>Mặt nước hồ (màu đỉnh: R = độ sâu 0..1, G = bọt bờ, A = độ đục).</summary>
        public MeshData PondWater;

        /// <summary>Dải nước suối + thác (UV.x = quãng đường dọc suối cho nước chảy, G = bọt, B = tốc độ).</summary>
        public MeshData StreamWater;

        /// <summary>Khối chặn lòng hồ cho NavMesh (không vẽ): bé không tự đi xuống nước, tắm thì do kịch bản tắm dẫn xuống.</summary>
        public MeshData PondPlug;
    }

    /// <summary>
    /// 4 ảnh vân mặt đất (Resources/Garden/Textures/Ground_*.png, dựng bằng Tools/Blender/garden_textures.py). Màu trung bình tuyến tính của từng ảnh
    /// do script in ra lúc dựng: dựng lại ảnh thì chép số mới vào đây để màu đỉnh nhuộm cỏ ra đúng mã màu.
    /// </summary>
    public static class GroundTex
    {
        public static readonly Vector4 GrassMean = new Vector4(0.0795f, 0.17f, 0.023f, 1f), DirtMean = new Vector4(0.258f, 0.165f, 0.0842f, 1f);
        public static readonly Vector4 PebbleMean = new Vector4(0.299f, 0.26f, 0.2037f, 1f), RockMean = new Vector4(0.2452f, 0.22f, 0.1684f, 1f);
    }

    /// <summary>
    /// Dựng lưới mặt đất từ <see cref="GardenTerrain"/> (C# thuần): lưới chữ nhật không đều — 0,2 m trong vườn, thưa dần (×1,5 mỗi bước) ra tới đồi xa.
    /// Đỉnh mang màu cỏ (xanh / khô theo độ ẩm) + trọng số 4 lớp ảnh vân (cỏ, đất, sỏi, đá); shader PawAI/Terrain trộn theo độ cao từng lớp
    /// nên ngọn cỏ trùm lên mép lối đi, viên sỏi nhô khỏi cát — không còn mép loang mờ (22/12).
    /// </summary>
    public static class TerrainMesher
    {
        public static readonly Vector4 LushGrass = Pal.Hex("#527430"), DryGrass = Pal.Hex("#8C9150"), Lawn = Pal.Hex("#4E6E2F"), FarHill = Pal.Hex("#4C6C30");

        /// <summary>Màu đồng cỏ ngoài rào: cỏ thấp xanh, cỏ cao ngả vàng, nền rừng.</summary>
        public static readonly Vector4 MeadowGreen = Pal.Hex("#5B7836"), HayGold = Pal.Hex("#A0955A"), ForestFloor = Pal.Hex("#42512A");

        /// <summary>Mỗi khúc mặt đất rộng bấy nhiêu ô lưới (23/12: 16 → 24, bớt một nửa số lượt vẽ).</summary>
        public const int ChunkCells = 24;

        /// <summary>Bước lưới nhìn thấy trong vườn (m): đủ mịn cho mép lối mòn, bóng râm quanh gốc cây. Lưới va chạm giữ bước 0,4 m như cũ.</summary>
        public const float FineStep = 0.2f, ColliderStep = 0.4f, EdgeStep = 0.75f;

        /// <param name="shade">Bóng râm sát vật (gốc cây, bụi, đá, nhà) 0..1 tại (x, z); null = không có.</param>
        public static TerrainMeshes Build(GardenTerrain t, Func<float, float, float> shade = null)
        {
            var o = new TerrainMeshes();
            Vector2 dmin = GardenTerrain.DetailMin, dmax = GardenTerrain.DetailMax;
            // vùng nhìn gần nhất: trong rào + 1 m
            var gx = (t.Layout.Min.X - 1f, t.Layout.Max.X + 1f, FineStep);
            var gz = (t.Layout.Min.Y - 1f, t.Layout.Max.Y + 1f, FineStep);
            // suối: lòng suối rộng ~0,6 m uốn khúc nên cần lưới mịn gấp đôi, không thì bờ suối gãy góc
            var sx = (t.CascadeAt.X - 1.15f, t.CascadeAt.X + 0.55f, FineStep * 0.5f);
            var sz = (2.8f, t.CascadeAt.Y + 0.6f, FineStep * 0.5f);
            const float band = GardenTerrain.EdgeBand;   // dải bìa rừng quanh vùng mịn
            Grid g = Sample(t, Lines(dmin.X - band, dmax.X + band, GardenTerrain.FarExtent, EdgeStep, new[] { (dmin.X, dmax.X, ColliderStep), gx, sx }),
                            Lines(dmin.Y - band, dmax.Y + band, GardenTerrain.FarExtent, EdgeStep, new[] { (dmin.Y, dmax.Y, ColliderStep), (dmin.Y - 4f, dmin.Y + 3f, 0.35f), gz, sz }), shade, true);   // dải trước rào: có đường mòn chạy ngang
            for (int j0 = 0; j0 < g.Nz - 1; j0 += ChunkCells)
            for (int i0 = 0; i0 < g.Nx - 1; i0 += ChunkCells)
            {
                int i1 = Math.Min(g.Nx - 1, i0 + ChunkCells), j1 = Math.Min(g.Nz - 1, j0 + ChunkCells);
                var m = new MeshData("Terrain_" + i0 + "_" + j0);
                AddGrid(m, SceneryMat.Terrain, i0, i1, j0, j1, g);
                o.Chunks.Add(m);
            }
            // va chạm: trong vườn + 2,5 m quanh rào; 0,4 m, mịn 0,2 m quanh hồ / suối / thác (dựng NavMesh nhanh)
            Vector2 pc = t.Pond.Center;
            float pr = t.Pond.Radius0 * 1.25f + 1.2f;
            List<float> xs = Lines(dmin.X, dmax.X, GardenTerrain.FarExtent, ColliderStep,
                                   new[] { (pc.X - pr, pc.X + pr, 0.2f), (t.CascadeAt.X - 1.4f, t.CascadeAt.X + 1.6f, 0.2f) });
            List<float> zs = Lines(dmin.Y, dmax.Y, GardenTerrain.FarExtent, ColliderStep,
                                   new[] { (pc.Y - pr, pc.Y + pr, 0.2f), (t.CascadeAt.Y - 1.0f, t.CascadeAt.Y + 1.0f, 0.2f) });
            int ci0 = Index(xs, t.Layout.Min.X - 2.5f), ci1 = Index(xs, t.Layout.Max.X + 2.5f);
            int cj0 = Index(zs, t.Layout.Min.Y - 2.5f), cj1 = Index(zs, t.Layout.Max.Y + 2.5f);
            Grid c = Sample(t, xs.GetRange(ci0, ci1 - ci0 + 1), zs.GetRange(cj0, cj1 - cj0 + 1), null, false);
            o.Collider = new MeshData("TerrainCollider");
            AddGrid(o.Collider, SceneryMat.Terrain, 0, c.Nx - 1, 0, c.Nz - 1, c);
            o.PondWater = PondWater(t);
            o.StreamWater = StreamWater(t);
            o.PondPlug = PondPlug(t);
            return o;
        }

        /// <summary>Lưới đã lấy mẫu: vị trí, pháp tuyến, màu + trọng số vân từng đỉnh.</summary>
        private sealed class Grid
        {
            public int Nx, Nz;
            public Vector3[] Pos, Nrm;
            public Vector4[] Col, Ex;
            public Vector2[] Uv;
        }

        private static Grid Sample(GardenTerrain t, List<float> xs, List<float> zs, Func<float, float, float> shade, bool look)
        {
            int nx = xs.Count, nz = zs.Count, n = nx * nz;
            var g = new Grid { Nx = nx, Nz = nz, Pos = new Vector3[n], Nrm = new Vector3[n], Col = new Vector4[n], Ex = new Vector4[n], Uv = new Vector2[n] };
            Parallel.For(0, nz, j =>   // từng hàng độc lập với nhau: chia cho mọi nhân máy (23/12, phần lâu nhất lúc vào vườn)
            {
                for (int i = 0; i < nx; i++)
                {
                    float x = xs[i], z = zs[j];
                    int k = j * nx + i;
                    float h = t.HeightAt(x, z);
                    g.Pos[k] = new Vector3(x, look ? h - SandDip(t, x, z) : h, z);
                    float sx = (i > 0 ? x - xs[i - 1] : xs[1] - xs[0]), sz = (j > 0 ? z - zs[j - 1] : zs[1] - zs[0]);
                    g.Nrm[k] = t.NormalAt(x, z, Math.Max(0.05f, Math.Min(sx, sz) * 0.5f));
                    if (!look) continue;
                    Shade(t, x, z, h, out g.Col[k], out g.Uv[k], out g.Ex[k]);
                    if (shade != null) g.Col[k].W = 1f - (1f - g.Col[k].W) * (1f - shade(x, z));
                }
            });
            return g;
        }

        /// <summary>Đất NHÌN THẤY dưới góc cát hạ xuống (24/12): bé cào hố thì thấy lòng cát, không lòi đất. Va chạm + độ cao bé đứng giữ nguyên.</summary>
        private static float SandDip(GardenTerrain t, float x, float z)
        {
            GardenZone litter = t.Layout.Get(ZoneType.Litter);
            if (litter == null) return 0f;
            float dx = x - litter.Center.X, dz = z - litter.Center.Y;
            return dx * dx + dz * dz > 1.7f ? 0f : 0.14f * Smooth(0.03f, 0.28f, SandBed.Rim(dx, dz));
        }

        private static int Index(List<float> lines, float v)
        {
            for (int i = 0; i < lines.Count; i++)
                if (lines[i] >= v) return i;
            return lines.Count - 1;
        }

        /// <summary>Đường lưới theo 1 trục: mịn `baseStep` trong [a, b] (chỗ cần mịn hơn dùng bước riêng), thưa dần ra `far`.</summary>
        public static List<float> Lines(float a, float b, float far, float baseStep, (float lo, float hi, float step)[] fine)
        {
            var list = new List<float>();
            var outer = new List<float>();
            float x = a, step = baseStep * 2f;
            while (x > -far + 1e-3f)
            {
                x = Math.Max(-far, x - step);
                outer.Add(x);
                step *= 1.5f;
            }
            outer.Reverse();
            list.AddRange(outer);
            x = a;
            list.Add(x);
            while (x < b - 1e-4f)
            {
                float st = baseStep;
                foreach (var f in fine)
                    if (x >= f.lo - 1e-4f && x < f.hi - 1e-4f) st = Math.Min(st, f.step);
                x = Math.Min(b, x + st);
                list.Add(x);
            }
            step = baseStep * 2f;
            while (x < far - 1e-3f)
            {
                x = Math.Min(far, x + step);
                list.Add(x);
                step *= 1.5f;
            }
            return list;
        }

        private static void AddGrid(MeshData m, SceneryMat mat, int i0, int i1, int j0, int j1, Grid g)
        {
            int w = i1 - i0 + 1;
            int start = m.VertexCount;
            m.Reserve(w * (j1 - j0 + 1), mat, (i1 - i0) * (j1 - j0) * 2);
            for (int j = j0; j <= j1; j++)
            for (int i = i0; i <= i1; i++)
            {
                int k = j * g.Nx + i;
                m.AddVertex(g.Pos[k], g.Nrm[k], g.Col[k], g.Uv[k], g.Ex[k]);
            }
            for (int j = 0; j < j1 - j0; j++)
            for (int i = 0; i < i1 - i0; i++)
            {
                int a = start + j * w + i, b = a + 1, c = a + w + 1, d = a + w;
                // mặt trên hướng lên: Cross(+z, +x) = +y → a, d, c, b ... chọn đường chéo theo độ lồi cho mượt
                Vector3 pa = m.Pos[a], pb = m.Pos[b], pcc = m.Pos[c], pd = m.Pos[d];
                if (Math.Abs(pa.Y - pcc.Y) < Math.Abs(pb.Y - pd.Y))
                {
                    m.AddTri(mat, a, d, c);
                    m.AddTri(mat, a, c, b);
                }
                else
                {
                    m.AddTri(mat, a, d, b);
                    m.AddTri(mat, b, d, c);
                }
            }
        }

        /// <summary>
        /// Màu cỏ + trọng số 4 lớp vân của 1 đỉnh mặt đất: `color` = màu cỏ, A = tối; `uv` = (đất, đá); `extra` = (sỏi, độ sâu dưới nước 0..1,
        /// giọng đất −1 bùn .. 0 .. +1 cát, mảng lớn 0..1). Phần còn lại là cỏ.
        /// </summary>
        public static void Shade(GardenTerrain t, float x, float z, float h, out Vector4 color, out Vector2 uv, out Vector4 extra)
        {
            GroundMix mix = t.MixAt(x, z, out float slope);
            Shade(t, x, z, h, mix, slope, out color, out uv, out extra);
        }

        /// <summary>Như trên khi đã có sẵn tỉ lệ vật liệu + độ dốc tại (x, z) (<see cref="GardenTerrain.MixAt(float, float, out float)"/>).</summary>
        public static void Shade(GardenTerrain t, float x, float z, float h, GroundMix mix, float slope, out Vector4 color, out Vector2 uv, out Vector4 extra)
        {
            var at = new Vector2(x, z);
            float inside = t.InsideWeight(x, z);
            float n1 = Fbm(x * 0.35f, z * 0.35f, 3, 101), n2 = Fbm(x * 1.7f, z * 1.7f, 2, 103);
            Vector4 grass = Pal.Lerp(DryGrass, LushGrass, mix.Lush);
            grass = Pal.Lerp(grass, Lawn, 0.45f * inside);
            grass = Pal.Mul(grass, 0.8f + 0.4f * n1);
            if (inside < 1f)   // ngoài rào: cỏ thấp xanh / vạt cỏ cao ngả vàng / nền rừng sẫm, đồi xa đổi giọng theo mảng lớn
            {
                Vector4 wild = Pal.Lerp(MeadowGreen, HayGold, 0.85f * GardenTerrain.Hay(x, z));
                wild = Pal.Lerp(wild, FarHill, 0.45f * Fbm(x * 0.04f, z * 0.04f, 3, 107));
                wild = Pal.Lerp(wild, ForestFloor, 0.8f * t.Woods(x, z));
                grass = Pal.Lerp(Pal.Mul(wild, 0.78f + 0.44f * n1), grass, inside);
            }
            float water = t.Pond.Contains(at) ? Math.Max(0f, t.WaterLevel - h) : t.StreamDepthAt(at);
            // lối mòn: đất nện lẫn sỏi, đậm giữa lối; bãi tắm: cát lẫn sỏi; bờ đá / lòng suối: sỏi cuội, chỗ dốc gắt mới là đá tảng
            float steep = Smooth(24f, 38f, slope) * (1f - t.StreamBed(at));
            float rock = mix.Rock * steep, pebble = mix.Rock * (1f - steep);
            float gravel = 0.55f * Smooth(0.42f, 0.62f, n2);
            pebble += mix.Path * gravel * 0.5f + mix.Sand * (0.18f + 0.5f * Smooth(0.45f, 0.65f, n2));
            float dirt = mix.Path * (1f - gravel * 0.5f) + mix.Soil + mix.Mud + mix.Sand * (0.82f - 0.5f * Smooth(0.45f, 0.65f, n2));
            float sum = dirt + rock + pebble + mix.Grass;
            if (sum > 1e-4f)
            {
                dirt /= sum;
                rock /= sum;
                pebble /= sum;
            }
            float earth = mix.Path + mix.Soil + mix.Sand + mix.Mud;
            float tone = earth > 1e-4f ? (mix.Sand - mix.Mud) / earth : 0f;
            // chân dốc sân sau tối nhẹ (bóng của bậc cao); đất / cát sát mép nước ướt sẫm
            float tt = t.TerraceT(x, z);
            float dark = 0.12f * Smooth(0.02f, 0.2f, tt) * Smooth(0.55f, 0.2f, tt);
            color = Pal.WithA(grass, dark);
            uv = new Vector2(dirt, rock);
            extra = new Vector4(pebble, Clamp01(water / Math.Max(0.1f, t.Pond.MaxDepth)), tone, Fbm(x * 0.8f + 5f, z * 0.8f, 2, 109));
        }

        // ------------------------------------------------------------------ nước

        private static MeshData PondWater(GardenTerrain t)
        {
            var m = new MeshData("PondWater");
            PondShape p = t.Pond;
            const int rings = 12, segs = 72;
            int center = m.AddVertex(new Vector3(p.Center.X, p.Level, p.Center.Y), Vector3.UnitY, WaterColor(t, p.Center));
            for (int r = 1; r <= rings; r++)
            for (int s = 0; s < segs; s++)
            {
                float a = s / (float)segs * 2f * Pi;
                float k = (float)Math.Pow(r / (float)rings, 0.75);
                float rr = (p.ShoreRadius(a) + 0.3f) * k;
                var q = p.Center + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * rr;
                m.AddVertex(new Vector3(q.X, p.Level, q.Y), Vector3.UnitY, WaterColor(t, q), new Vector2(q.X, q.Y));
            }
            for (int s = 0; s < segs; s++)
            {
                int a = 1 + s, b = 1 + (s + 1) % segs;
                m.AddTri(SceneryMat.Water, center, b, a);
            }
            for (int r = 1; r < rings; r++)
            for (int s = 0; s < segs; s++)
            {
                int a = 1 + (r - 1) * segs + s, b = 1 + (r - 1) * segs + (s + 1) % segs;
                int c = a + segs, d = b + segs;
                m.AddTri(SceneryMat.Water, a, b, d);
                m.AddTri(SceneryMat.Water, a, d, c);
            }
            return m;
        }

        private static Vector4 WaterColor(GardenTerrain t, Vector2 q)
        {
            float depth = Math.Max(0f, t.WaterLevel - t.HeightAt(q));
            if (!t.Pond.Contains(q)) depth = 0f;
            return new Vector4(Clamp01(depth / t.Pond.MaxDepth), Smooth(0.035f, 0.0f, depth) * 0.6f, 0f, 1f);
        }

        /// <summary>
        /// Mặt nước suối: 9 cột đỉnh ngang dòng, trải rộng quá mép nước một chút để bờ đất tự cắt ra đường mép tự nhiên (22/12: trước là dải nước
        /// 2 mép song song). UV0.x = quãng đường thật dọc mặt nước (tính cả độ rơi — đoạn thác dựng đứng không bị nén vân), UV0.y = ngang dòng 0..1.
        /// Màu: R độ sâu thật (0 ở mép .. 1 = 20 cm), G bọt, B tốc độ chảy (thác &gt; 1,2), A = 1, tan về 0 ở cửa hồ.
        /// </summary>
        private static MeshData StreamWater(GardenTerrain t)
        {
            var m = new MeshData("StreamWater");
            float len = t.StreamLength;
            const float step = 0.1f;
            const int cols = 9;
            int rows = 0;
            float dist = 0f, mouth = len;
            Vector3 prev = default;
            for (float a = 0f; a <= len; a += step)
                if (t.Pond.Contains(PolylinePoint(t.Stream, a, out _))) { mouth = a; break; }
            for (float a = 0f; a <= Math.Min(len, mouth + 0.45f) + 1e-3f; a += step)
            {
                Vector2 p = PolylinePoint(t.Stream, a, out Vector2 dir);
                var side = new Vector2(-dir.Y, dir.X);
                // cửa hồ: mặt suối hạ êm xuống ngang mặt hồ rồi tan dần vào nước hồ (không còn 1 dải trắng cắt ngang)
                float melt = Smooth(mouth + 0.45f, mouth + 0.05f, a), near = Smooth(mouth - 0.7f, mouth, a);
                float y = Math.Max(t.WaterLevel + 0.006f, t.StreamLevel(a));
                var here = new Vector3(p.X, y, p.Y);
                if (rows > 0) dist += Vector3.Distance(here, prev);
                prev = here;
                float slope = 0f;
                if (a + step <= len)
                {
                    float y2 = t.HeightAt(PolylinePoint(t.Stream, a + step, out _));
                    slope = (float)(Math.Atan2(Math.Max(0f, t.HeightAt(p) - y2), step) * 180.0 / Math.PI);
                }
                float pool = t.PoolWeight(a);
                float lip = Smooth(0.35f, 0f, Math.Abs(a - (t.CascadeAlong - 0.18f)));   // mép đá trên đỉnh thác: nước vồng trắng
                float fall = Smooth(18f, 40f, slope) * (1f - near);
                float foam = Clamp01(0.3f * Smooth(8f, 26f, slope) * (1f - 0.6f * near) + 0.2f * Smooth(0.6f, 0f, a) + 0.55f * fall + 0.5f * lip + 0.7f * pool);
                float speed = 0.45f + Smooth(3f, 20f, slope) * 0.5f + fall * 1.2f - pool * 0.15f;
                float w = t.StreamHalf(a) + Lerp(0.1f, 0f, fall);
                for (int c = 0; c < cols; c++)
                {
                    float u = c / (float)(cols - 1);
                    float edge = Math.Abs(u - 0.5f) * 2f;   // 0 giữa dòng → 1 sát bờ
                    Vector2 q = p + side * ((u - 0.5f) * 2f * w);
                    float depth = Math.Max(fall * 0.03f, y - t.HeightAt(q));   // thác: màn nước mỏng, không đo theo vách đá
                    var col = new Vector4(Clamp01(depth / 0.2f), Clamp01(foam), speed * (1f - 0.35f * edge * edge), melt);
                    m.AddVertex(new Vector3(q.X, y - 0.01f * edge * edge, q.Y), Vector3.UnitY, col, new Vector2(dist, u), new Vector4(dir.X, dir.Y, 0f, 0f));   // Extra.xy = hướng chảy
                }
                rows++;
            }
            for (int r = 0; r + 1 < rows; r++)
            for (int c = 0; c < cols - 1; c++)
            {
                int a = r * cols + c, b = a + 1, d = a + cols, e = d + 1;
                m.AddTri(SceneryMat.Water, a, e, d);
                m.AddTri(SceneryMat.Water, a, b, e);
            }
            m.RecalculateNormals(false);
            return m;
        }

        private static MeshData PondPlug(GardenTerrain t)
        {
            var m = new MeshData("PondPlug");
            PondShape p = t.Pond;
            const int segs = 48;
            float top = p.Level + 0.45f, bottom = p.Level - p.MaxDepth - 0.4f;
            int ct = m.AddVertex(new Vector3(p.Center.X, top, p.Center.Y), Vector3.UnitY, Vector4.One);
            int cb = m.AddVertex(new Vector3(p.Center.X, bottom, p.Center.Y), -Vector3.UnitY, Vector4.One);
            int first = m.VertexCount;
            for (int s = 0; s < segs; s++)
            {
                float a = s / (float)segs * 2f * Pi;
                Vector2 q = p.ShorePoint(a, -0.12f);
                m.AddVertex(new Vector3(q.X, top, q.Y), Vector3.UnitY, Vector4.One);
                m.AddVertex(new Vector3(q.X, bottom, q.Y), -Vector3.UnitY, Vector4.One);
            }
            for (int s = 0; s < segs; s++)
            {
                int a = first + s * 2, b = first + ((s + 1) % segs) * 2;
                m.AddTri(SceneryMat.Solid, ct, b, a);
                m.AddTri(SceneryMat.Solid, cb, a + 1, b + 1);
                m.AddTri(SceneryMat.Solid, a, b, b + 1);
                m.AddTri(SceneryMat.Solid, a, b + 1, a + 1);
            }
            return m;
        }
    }
}
