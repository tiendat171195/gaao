using System;
using System.Collections.Generic;
using System.Numerics;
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
    /// Dựng lưới mặt đất từ <see cref="GardenTerrain"/> (C# thuần): lưới chữ nhật không đều — mịn 0,4 m trong vườn, 0,2 m quanh hồ / suối / thác,
    /// thưa dần (×1,5 mỗi bước) ra tới đồi xa. Màu đỉnh trộn cỏ (xanh / khô theo độ ẩm), lối mòn, đất nện, cát (ướt sẫm sát nước), đá, bùn đáy hồ.
    /// </summary>
    public static class TerrainMesher
    {
        public static readonly Vector4 LushGrass = Pal.Hex("#447F2B"), DryGrass = Pal.Hex("#869C47"), Lawn = Pal.Hex("#3A6E26");
        public static readonly Vector4 PathC = Pal.Hex("#8C7352"), SoilC = Pal.Hex("#9C7E57"), SandDry = Pal.Hex("#B6A47F"), SandWet = Pal.Hex("#857456");
        public static readonly Vector4 RockC = Pal.Hex("#827E75"), MudC = Pal.Hex("#4F4737"), MudDeep = Pal.Hex("#2C2A22"), FarHill = Pal.Hex("#4E7A33");

        public const int ChunkCells = 16;

        public static TerrainMeshes Build(GardenTerrain t)
        {
            var o = new TerrainMeshes();
            Vector2 dmin = GardenTerrain.DetailMin, dmax = GardenTerrain.DetailMax;
            Vector2 pc = t.Pond.Center;
            float pr = t.Pond.Radius0 * 1.25f + 1.2f;
            List<float> xs = Lines(dmin.X, dmax.X, GardenTerrain.FarExtent, 0.4f,
                                   new[] { (pc.X - pr, pc.X + pr, 0.2f), (t.CascadeAt.X - 1.4f, t.CascadeAt.X + 1.6f, 0.2f) });
            List<float> zs = Lines(dmin.Y, dmax.Y, GardenTerrain.FarExtent, 0.4f,
                                   new[] { (pc.Y - pr, pc.Y + pr, 0.2f), (t.CascadeAt.Y - 1.0f, t.CascadeAt.Y + 1.0f, 0.2f) });
            int nx = xs.Count, nz = zs.Count;
            var pos = new Vector3[nx * nz];
            var nrm = new Vector3[nx * nz];
            var col = new Vector4[nx * nz];
            var uv = new Vector2[nx * nz];
            var ex = new Vector4[nx * nz];
            for (int j = 0; j < nz; j++)
            for (int i = 0; i < nx; i++)
            {
                float x = xs[i], z = zs[j];
                int k = j * nx + i;
                float h = t.HeightAt(x, z);
                pos[k] = new Vector3(x, h, z);
                float sx = (i > 0 ? x - xs[i - 1] : xs[1] - xs[0]), sz = (j > 0 ? z - zs[j - 1] : zs[1] - zs[0]);
                nrm[k] = t.NormalAt(x, z, Math.Max(0.05f, Math.Min(sx, sz) * 0.5f));
                Shade(t, x, z, h, out col[k], out uv[k], out ex[k]);
            }
            // khúc hiển thị
            for (int j0 = 0; j0 < nz - 1; j0 += ChunkCells)
            for (int i0 = 0; i0 < nx - 1; i0 += ChunkCells)
            {
                int i1 = Math.Min(nx - 1, i0 + ChunkCells), j1 = Math.Min(nz - 1, j0 + ChunkCells);
                var m = new MeshData("Terrain_" + i0 + "_" + j0);
                AddGrid(m, SceneryMat.Terrain, i0, i1, j0, j1, nx, pos, nrm, col, uv, ex);
                o.Chunks.Add(m);
            }
            // va chạm: trong vườn + 2,5 m quanh rào
            float cx0 = t.Layout.Min.X - 2.5f, cx1 = t.Layout.Max.X + 2.5f, cz0 = t.Layout.Min.Y - 2.5f, cz1 = t.Layout.Max.Y + 2.5f;
            int ci0 = Index(xs, cx0), ci1 = Index(xs, cx1), cj0 = Index(zs, cz0), cj1 = Index(zs, cz1);
            o.Collider = new MeshData("TerrainCollider");
            AddGrid(o.Collider, SceneryMat.Terrain, ci0, ci1, cj0, cj1, nx, pos, nrm, col, uv, ex);
            o.PondWater = PondWater(t);
            o.StreamWater = StreamWater(t);
            o.PondPlug = PondPlug(t);
            return o;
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

        private static void AddGrid(MeshData m, SceneryMat mat, int i0, int i1, int j0, int j1, int nx,
                                    Vector3[] pos, Vector3[] nrm, Vector4[] col, Vector2[] uv, Vector4[] ex)
        {
            int w = i1 - i0 + 1;
            int start = m.VertexCount;
            for (int j = j0; j <= j1; j++)
            for (int i = i0; i <= i1; i++)
            {
                int k = j * nx + i;
                m.AddVertex(pos[k], nrm[k], col[k], uv[k], ex[k]);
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

        /// <summary>Màu + trọng số vân của 1 đỉnh mặt đất.</summary>
        public static void Shade(GardenTerrain t, float x, float z, float h, out Vector4 color, out Vector2 uv, out Vector4 extra)
        {
            GroundMix mix = t.MixAt(x, z);
            float inside = t.InsideWeight(x, z);
            float n1 = Fbm(x * 0.35f, z * 0.35f, 3, 101), n2 = Fbm(x * 1.7f, z * 1.7f, 2, 103);
            Vector4 grass = Pal.Lerp(DryGrass, LushGrass, mix.Lush);
            grass = Pal.Lerp(grass, Lawn, 0.45f * inside);   // trong vườn: nền thảm cỏ sẫm hơn (dưới lá cỏ)
            grass = Pal.Mul(grass, 0.9f + 0.2f * n1);
            if (inside < 1f)   // đồi xa: mảng xanh đậm / vàng lớn
            {
                float patch = Fbm(x * 0.04f, z * 0.04f, 3, 107);
                grass = Pal.Lerp(grass, Pal.Lerp(FarHill, Pal.Hex("#93A955"), patch), (1f - inside) * 0.6f);
            }
            float water = t.Pond.Contains(new Vector2(x, z)) ? Math.Max(0f, t.WaterLevel - h) : 0f;
            float wet = Smooth(t.WaterLevel + 0.14f, t.WaterLevel - 0.01f, h);
            Vector4 sand = Pal.Lerp(SandDry, SandWet, wet);
            Vector4 path = Pal.Mul(PathC, 0.9f + 0.2f * n2);
            Vector4 soil = Pal.Mul(SoilC, 0.88f + 0.22f * n2);
            Vector4 rock = Pal.Lerp(Pal.Mul(RockC, 0.85f + 0.25f * n2), Pal.Hex("#6E8A40"), 0.35f * Smooth(0.5f, 0.8f, n1) * (1f - wet));
            Vector4 mud = Pal.Lerp(MudC, MudDeep, Smooth(0.3f, 1.2f, water));
            float g = mix.Grass;
            Vector4 c = grass * g + path * mix.Path + soil * mix.Soil + sand * mix.Sand + rock * mix.Rock + mud * mix.Mud;
            float sum = g + mix.Path + mix.Soil + mix.Sand + mix.Rock + mix.Mud;
            if (sum > 1e-4f) c /= sum;
            // chân dốc sân sau hơi sẫm (như bóng đổ của bậc cao), đỉnh dốc sáng hơn chút → nhìn từ trên thấy rõ bậc
            float tt = t.TerraceT(x, z);
            float foot = Smooth(0.02f, 0.2f, tt) * Smooth(0.55f, 0.2f, tt), crest = Smooth(0.8f, 0.97f, tt) * Smooth(1.01f, 0.97f, tt);
            c = Pal.Mul(c, 1f - 0.12f * foot + 0.05f * crest);
            if (water > 0f)   // dưới nước: tối + ngả xanh theo độ sâu
            {
                float k = Smooth(0f, 1.0f, water);
                c = new Vector4(c.X * Lerp(1f, 0.55f, k), c.Y * Lerp(1f, 0.7f, k), c.Z * Lerp(1f, 0.74f, k), c.W);
            }
            color = new Vector4(c.X, c.Y, c.Z, 0f);
            uv = new Vector2(g, mix.Rock);
            extra = new Vector4(Clamp01(mix.Path + mix.Soil + mix.Sand + mix.Mud), Clamp01(water / Math.Max(0.1f, t.Pond.MaxDepth)), 0f, 0f);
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
        /// Mặt nước suối (16/12 làm lại cho "chảy thật"): 5 cột đỉnh ngang dòng (giữa sâu, 2 mép nông có bọt viền), rộng ~0,44 m,
        /// loe ra ở mạch nước + vũng dưới chân thác. UV0.x = quãng đường thật dọc mặt nước (tính cả độ rơi — đoạn thác dựng đứng
        /// không bị nén vân), UV0.y = ngang dòng 0..1. Màu: R độ sâu, G bọt, B tốc độ chảy (thác &gt; 1,2), A = 1.
        /// </summary>
        private static MeshData StreamWater(GardenTerrain t)
        {
            var m = new MeshData("StreamWater");
            float len = PolylineLength(t.Stream);
            const float step = 0.1f, half = 0.22f;
            const int cols = 5;
            int rows = 0;
            float prevY = float.MaxValue, dist = 0f;
            Vector3 prev = default;
            for (float a = 0f; a <= len + 1e-3f; a += step)
            {
                Vector2 p = PolylinePoint(t.Stream, a, out Vector2 dir);
                if (t.Pond.Depth(p) > 0.12f) break;   // đã vào hồ
                var side = new Vector2(-dir.Y, dir.X);
                float y = t.HeightAt(p) + GardenTerrain.StreamWater;
                if (y > prevY) y = prevY;   // nước không chảy ngược lên
                prevY = y;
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
                float fall = Smooth(18f, 40f, slope);
                float foam = Clamp01(0.25f * Smooth(10f, 30f, slope) + 0.35f * Smooth(0.8f, 0f, a) + 0.55f * fall + 0.5f * lip + 0.75f * pool);
                float speed = 0.45f + Smooth(3f, 20f, slope) * 0.5f + fall * 1.2f - pool * 0.15f;
                float w = half * (1f + 0.6f * Smooth(0.9f, 0f, a)) + GardenTerrain.PoolWiden * 0.9f * pool;
                float depth = 0.32f + 0.25f * pool - 0.15f * fall;
                for (int c = 0; c < cols; c++)
                {
                    float u = c / (float)(cols - 1);
                    float edge = Math.Abs(u - 0.5f) * 2f;   // 0 giữa dòng → 1 sát bờ
                    Vector2 q = p + side * ((u - 0.5f) * 2f * w);
                    var col = new Vector4(depth * (1f - 0.7f * edge * edge), Clamp01(foam + 0.45f * edge * edge * edge), speed * (1f - 0.25f * edge * edge), 1f);
                    m.AddVertex(new Vector3(q.X, y - 0.012f * edge * edge, q.Y), Vector3.UnitY, col, new Vector2(dist, u), new Vector4(dir.X, dir.Y, 0f, 0f));   // Extra.xy = hướng chảy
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
