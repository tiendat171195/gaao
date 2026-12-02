using System;
using System.Collections.Generic;
using System.Numerics;
using Noise3 = PawFit.Pet.Noise;
using static PawFit.Garden.TerrainMath;

namespace PawFit.Garden.Scenery
{
    /// <summary>Loại cây trong vườn (Phase 21). Mỗi loại 1 ô model ngoài: Tree_Oak, Tree_Apple, ... (Docs/GARDEN_SPEC.md).</summary>
    public enum TreeKind : byte { Oak = 0, Apple = 1, Birch = 2, Pine = 3, Cherry = 4, Willow = 5 }

    /// <summary>Cây đã dựng: lưới (vỏ cây = Solid, lá = Foliage) + thông tin cho game (chim đậu cành, quả táo, bóng mát, collider thân).</summary>
    public sealed class TreeModel
    {
        public TreeKind Kind;
        public MeshData Mesh;
        public float Height, TrunkRadius, CanopyRadius;
        public Vector3 CanopyCenter;

        /// <summary>Điểm chim đậu (trên cành gần nằm ngang), trong khung cây (gốc cây ở (0,0,0)).</summary>
        public readonly List<Vector3> Perches = new List<Vector3>();

        /// <summary>Chỗ quả (cây táo) trong khung cây.</summary>
        public readonly List<Vector3> Fruits = new List<Vector3>();
    }

    /// <summary>
    /// Dựng cây bằng code (C# thuần, tất định theo `seed`): thân cong có bạnh gốc, cành chính + cành phụ tỏa theo góc vàng,
    /// tán = nhiều chùm lá (lõi lá sẫm + 12–18 thẻ lá có lỗ, pháp tuyến bẻ ra ngoài cho tán sáng mềm như 1 khối).
    /// Thông: thân thẳng + tầng cành rủ + thẻ lá kim + lõi nón sẫm. Liễu: cành vồng lên rồi rủ dải lá dài xuống mặt nước.
    /// </summary>
    public static class TreeGen
    {
        private sealed class Spec
        {
            public float TrunkH, TrunkR, Lean, BranchLen, Elev, UpCurve, SubLen, ClumpR, CardSize, Flare = 0.7f;
            public int Main, Sub, Cards;
            public Vector4 Cell = TextureGen.CellBroadleaf;
            public Vector4[] Leaf;
            public Vector4 Bark0, Bark1;
            public float Streak = 0.8f, Wiggle = 0.12f;
            public bool Leader = true;
        }

        private static Spec SpecOf(TreeKind k)
        {
            switch (k)
            {
                case TreeKind.Apple:
                    return new Spec
                    {
                        TrunkH = 1.15f, TrunkR = 0.13f, Lean = 6f, Main = 4, BranchLen = 1.15f, Elev = 38f, UpCurve = 0.3f, Sub = 2, SubLen = 0.55f,
                        ClumpR = 0.72f, Cards = 14, CardSize = 0.52f, Leaf = new[] { Pal.Hex("#4A8634"), Pal.Hex("#609E41"), Pal.Hex("#7AB24E") },
                        Bark0 = Pal.Hex("#5E4A38"), Bark1 = Pal.Hex("#7F6650"), Wiggle = 0.16f,
                    };
                case TreeKind.Birch:
                    return new Spec
                    {
                        TrunkH = 2.7f, TrunkR = 0.095f, Lean = 5f, Main = 6, BranchLen = 0.9f, Elev = 52f, UpCurve = 0.45f, Sub = 1, SubLen = 0.45f,
                        ClumpR = 0.52f, Cards = 12, CardSize = 0.42f, Leaf = new[] { Pal.Hex("#78A93E"), Pal.Hex("#8DBA4D"), Pal.Hex("#A5CB5E") },
                        Bark0 = Pal.Hex("#E7E3D8"), Bark1 = Pal.Hex("#F4F1EA"), Streak = 0.3f, Flare = 0.35f, Wiggle = 0.06f,
                    };
                case TreeKind.Cherry:
                    return new Spec
                    {
                        TrunkH = 1.35f, TrunkR = 0.15f, Lean = 9f, Main = 5, BranchLen = 1.45f, Elev = 30f, UpCurve = 0.25f, Sub = 2, SubLen = 0.7f,
                        ClumpR = 0.82f, Cards = 16, CardSize = 0.56f, Cell = TextureGen.CellBlossom,
                        Leaf = new[] { Pal.Hex("#EFA9BE"), Pal.Hex("#F5C1D0"), Pal.Hex("#FAD6E0") },
                        Bark0 = Pal.Hex("#46302A"), Bark1 = Pal.Hex("#5F4337"), Wiggle = 0.22f, Leader = false,
                    };
                case TreeKind.Willow:
                    return new Spec
                    {
                        TrunkH = 1.5f, TrunkR = 0.19f, Lean = 10f, Main = 5, BranchLen = 1.5f, Elev = 50f, UpCurve = 0.2f, Sub = 1, SubLen = 0.6f,
                        ClumpR = 0.62f, Cards = 10, CardSize = 0.46f, Leaf = new[] { Pal.Hex("#7FAA45"), Pal.Hex("#93BA53"), Pal.Hex("#A8C863") },
                        Bark0 = Pal.Hex("#55473A"), Bark1 = Pal.Hex("#6E5E4C"), Wiggle = 0.14f,
                    };
                default:   // Oak: sồi tán tròn to, bóng mát
                    return new Spec
                    {
                        TrunkH = 1.7f, TrunkR = 0.18f, Lean = 5f, Main = 5, BranchLen = 1.45f, Elev = 34f, UpCurve = 0.35f, Sub = 2, SubLen = 0.75f,
                        ClumpR = 0.95f, Cards = 16, CardSize = 0.64f, Leaf = new[] { Pal.Hex("#3C762C"), Pal.Hex("#538D37"), Pal.Hex("#6FA347") },
                        Bark0 = Pal.Hex("#56412F"), Bark1 = Pal.Hex("#735C45"),
                    };
            }
        }

        /// <summary>Dựng 1 cây. `scale` = cỡ (1 = cỡ chuẩn: sồi ~4,5 m, táo ~3 m, bạch dương ~5 m, thông ~4,3 m, anh đào ~3,8 m, liễu ~4 m).</summary>
        public static TreeModel Build(TreeKind kind, int seed, float scale = 1f, bool lowDetail = false)
        {
            if (kind == TreeKind.Pine) return BuildPine(seed, scale);
            Spec s = SpecOf(kind);
            if (lowDetail)   // cây ngoài rào: ít cành phụ, ít thẻ lá hơn (nhìn xa, phần lớn nằm ngoài camera)
            {
                s.Sub = Math.Min(1, s.Sub);
                s.Cards = Math.Max(8, s.Cards * 2 / 3);
                s.CardSize *= 1.2f;
            }
            var tm = new TreeModel { Kind = kind, Mesh = new MeshData("Tree_" + kind), TrunkRadius = s.TrunkR * scale };
            MeshData m = tm.Mesh;
            var rnd = new SceneryRng(seed * 7919 + (int)kind * 104729);
            Vector4 barkExtra = new Vector4(0.06f, 0f, s.Streak, 0.15f);
            PaintFn bark = BarkPaint(kind, s, seed);

            // ---- thân: cong nhẹ, bạnh gốc
            float leanA = rnd.Range(0f, 2f * Pi), lean = s.Lean * Pi / 180f * rnd.Range(0.4f, 1f);
            var leanDir = new Vector3((float)Math.Cos(leanA), 0f, (float)Math.Sin(leanA));
            var trunk = new List<Vector3>();
            var trunkR = new List<float>();
            int tn = 8;
            for (int i = 0; i <= tn; i++)
            {
                float t = i / (float)tn;
                float y = t * s.TrunkH * scale;
                Vector3 off = leanDir * ((float)Math.Sin(lean) * y * (0.6f + 0.4f * t))
                              + new Vector3(Wob(seed, t, 1), 0f, Wob(seed, t, 2)) * (s.Wiggle * scale * t);
                trunk.Add(new Vector3(off.X, y, off.Z));
                float flare = 1f + s.Flare * (1f - Smooth(0f, 0.16f, t));
                trunkR.Add(s.TrunkR * scale * (1f - 0.42f * t) * flare);
            }
            Shapes.Tube(m, SceneryMat.Solid, trunk, trunkR, 9, bark, capEnd: true, extra: barkExtra);
            Vector3 top = trunk[tn];
            float topR = trunkR[tn];

            // ---- cành chính (góc vàng) + cành phụ, chùm lá ở đầu cành
            var clumps = new List<KeyValuePair<Vector3, float>>();
            float golden = 2.39996f;
            float a0 = rnd.Range(0f, 6.28f);
            for (int b = 0; b < s.Main; b++)
            {
                bool leader = s.Leader && b == 0;
                float tStart = leader ? 1f : rnd.Range(0.62f, 1f);
                Vector3 start = PointOn(trunk, tStart);
                float startR = Lerp(trunkR[0], topR, tStart) * (leader ? 0.85f : 0.62f);
                float az = a0 + b * golden + rnd.Range(-0.3f, 0.3f);
                float el = (leader ? 78f : s.Elev + rnd.Range(-10f, 12f)) * Pi / 180f;
                var dir = new Vector3((float)(Math.Cos(el) * Math.Cos(az)), (float)Math.Sin(el), (float)(Math.Cos(el) * Math.Sin(az)));
                float len = s.BranchLen * scale * (leader ? 0.75f : rnd.Range(0.8f, 1.15f));
                List<Vector3> path = Curve(start, dir, len, s.UpCurve * (kind == TreeKind.Willow ? 1.4f : 1f), 6, seed + b * 13, s.Wiggle * scale);
                var radii = new List<float>();
                for (int i = 0; i < path.Count; i++) radii.Add(Lerp(startR, 0.03f * scale, i / (float)(path.Count - 1)));
                Shapes.Tube(m, SceneryMat.Solid, path, radii, 6, bark, capEnd: true, windBase: 0.03f, windTip: 0.18f, extra: barkExtra);
                Vector3 tip = path[path.Count - 1];
                clumps.Add(new KeyValuePair<Vector3, float>(tip + new Vector3(0f, 0.12f * scale, 0f), s.ClumpR * scale * rnd.Range(0.85f, 1.2f)));
                // chim đậu: giữa cành, cành không quá dựng đứng
                if (!leader && Math.Abs(dir.Y) < 0.8f) tm.Perches.Add(PointOn(path, 0.55f) + new Vector3(0f, radii[3] + 0.02f, 0f));
                for (int k = 0; k < s.Sub; k++)
                {
                    float st = rnd.Range(0.45f, 0.85f);
                    Vector3 sp = PointOn(path, st);
                    float side = (k % 2 == 0 ? 1f : -1f) * rnd.Range(0.45f, 0.8f);
                    Vector3 sd = Vector3.Normalize(Vector3.Transform(dir, Quaternion.CreateFromAxisAngle(Vector3.UnitY, side)) + new Vector3(0f, 0.35f, 0f));
                    float sl = s.SubLen * scale * rnd.Range(0.7f, 1.05f);
                    List<Vector3> spath = Curve(sp, sd, sl, s.UpCurve, 4, seed + b * 13 + k * 5 + 3, s.Wiggle * scale * 0.5f);
                    float sr = Lerp(startR, 0.03f * scale, st) * 0.6f;
                    var srad = new List<float>();
                    for (int i = 0; i < spath.Count; i++) srad.Add(Lerp(sr, 0.015f * scale, i / (float)(spath.Count - 1)));
                    Shapes.Tube(m, SceneryMat.Solid, spath, srad, 5, bark, capEnd: true, windBase: 0.1f, windTip: 0.3f, extra: barkExtra);
                    clumps.Add(new KeyValuePair<Vector3, float>(spath[spath.Count - 1] + new Vector3(0f, 0.08f * scale, 0f), s.ClumpR * scale * rnd.Range(0.7f, 0.95f)));
                }
                if (kind == TreeKind.Willow) WillowStrands(m, path, s, seed + b * 31, scale, rnd);
            }
            // chùm giữa đỉnh cho tán tròn đầy (sồi, táo, anh đào)
            if (kind != TreeKind.Birch && kind != TreeKind.Willow)
            {
                Vector3 c = Vector3.Zero;
                foreach (var cl in clumps) c += cl.Key;
                c /= clumps.Count;
                clumps.Add(new KeyValuePair<Vector3, float>(c + new Vector3(0f, s.ClumpR * scale * 0.55f, 0f), s.ClumpR * scale * 1.15f));
            }

            // ---- tán lá
            Vector3 canopy = Vector3.Zero;
            foreach (var cl in clumps) canopy += cl.Key;
            canopy /= Math.Max(1, clumps.Count);
            tm.CanopyCenter = canopy;
            float cr = 0f, height = 0f;
            foreach (var cl in clumps)
            {
                cr = Math.Max(cr, new Vector2(cl.Key.X - canopy.X, cl.Key.Z - canopy.Z).Length() + cl.Value);
                height = Math.Max(height, cl.Key.Y + cl.Value);
            }
            tm.CanopyRadius = cr;
            tm.Height = height;
            int ci = 0;
            foreach (var cl in clumps) Clump(m, cl.Key, cl.Value, canopy, s, seed * 31 + ci++, scale, kind == TreeKind.Apple ? tm.Fruits : null);
            if (kind == TreeKind.Apple) Fruits(m, tm.Fruits, scale);
            return tm;
        }

        // ------------------------------------------------------------------ chùm lá

        private static void Clump(MeshData m, Vector3 c, float r, Vector3 canopy, Spec s, int seed, float scale, List<Vector3> fruitSpots)
        {
            var rnd = new SceneryRng(seed);
            Vector4 dark = Pal.Mul(s.Leaf[0], s.Cell.Equals(TextureGen.CellBlossom) ? 0.82f : 0.62f);
            // lõi lá sẫm (che lỗ giữa các thẻ lá, tạo chiều sâu)
            var off = new Vector3(seed * 0.37f, seed * 0.11f, seed * 0.53f);
            Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(c), new Vector3(r * 0.7f, r * 0.58f, r * 0.7f), 1,
                       d => 0.85f + 0.3f * Noise3.Fbm(d * 1.7f + off, 2),
                       (p, n) => Pal.WithA(Pal.Lerp(Pal.Mul(dark, 0.85f), dark, 0.5f + 0.5f * n.Y), 0f), smooth: true);
            int cards = s.Cards;
            Vector2 uv0 = TextureGen.CellMin(s.Cell), uv1 = TextureGen.CellMax(s.Cell);
            for (int k = 0; k < cards; k++)
            {
                // điểm trên vỏ cầu (xoắn ốc Fibonacci), ít thẻ ở đáy chùm
                float fy = 1f - (k + 0.5f) / cards * 1.55f;
                float fr = (float)Math.Sqrt(Math.Max(0f, 1f - fy * fy));
                float fa = k * 2.39996f + rnd.Range(-0.4f, 0.4f);
                var dir = Vector3.Normalize(new Vector3((float)Math.Cos(fa) * fr, fy, (float)Math.Sin(fa) * fr) + rnd.InSphere() * 0.25f);
                Vector3 p = c + dir * (r * rnd.Range(0.5f, 0.92f));
                float half = s.CardSize * scale * 0.5f * rnd.Range(0.8f, 1.2f);
                Vector3 any = Math.Abs(dir.Y) < 0.9f ? Vector3.UnitY : Vector3.UnitX;
                Vector3 right = Vector3.Normalize(Vector3.Cross(any, dir));
                Vector3 up = Vector3.Normalize(Vector3.Cross(dir, right));
                float twist = rnd.Range(0f, 6.28f);
                Vector3 r2 = right * (float)Math.Cos(twist) + up * (float)Math.Sin(twist);
                Vector3 u2 = Vector3.Normalize(Vector3.Cross(dir, r2));
                Vector3 outward = p - canopy;
                outward = outward.LengthSquared() > 1e-6f ? Vector3.Normalize(outward) : Vector3.UnitY;
                Vector3 n = Vector3.Normalize(outward * 0.65f + dir * 0.35f + new Vector3(0f, 0.15f, 0f));
                Vector4 col = s.Leaf[rnd.Int(s.Leaf.Length)];
                col = Pal.Vary(col, rnd.Range(-1f, 1f), 0.04f, 0.08f);
                col = Pal.Mul(col, dir.Y < -0.2f ? 0.86f : (dir.Y > 0.5f ? 1.06f : 1f));
                float wind = 0.45f + 0.55f * rnd.Range(0f, 1f);
                Shapes.Card(m, SceneryMat.Foliage, p, r2 * half, u2 * half, uv0, uv1, col, n, wind * 0.6f, wind);
                if (fruitSpots != null && dir.Y < 0.35f && rnd.Range(0f, 1f) < 0.45f)
                    fruitSpots.Add(c + dir * (r * 0.86f));
            }
        }

        private static void Fruits(MeshData m, List<Vector3> spots, float scale)
        {
            Vector4 red = Pal.Hex("#C9302A"), red2 = Pal.Hex("#E24C35");
            for (int i = 0; i < spots.Count; i++)
            {
                Vector4 c = (i % 3 == 0) ? red2 : red;
                Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(spots[i]), new Vector3(0.055f * scale), 1, null,
                           (p, n) => Pal.WithA(Pal.Lerp(Pal.Mul(c, 0.8f), Pal.Mul(c, 1.1f), 0.5f + 0.5f * n.Y), 0.5f), smooth: true,
                           extra: new Vector4(0.55f, 0f, 0f, 0f));
            }
        }

        private static void WillowStrands(MeshData m, List<Vector3> branch, Spec s, int seed, float scale, SceneryRng rnd)
        {
            Vector2 uv0 = TextureGen.CellMin(TextureGen.CellStrand), uv1 = TextureGen.CellMax(TextureGen.CellStrand);
            for (int k = 0; k < 6; k++)
            {
                float t = 0.35f + 0.65f * (k / 5f);
                Vector3 topPt = PointOn(branch, t) + rnd.InSphere() * (0.12f * scale);
                float len = Math.Min(topPt.Y - 0.35f, rnd.Range(1.2f, 2.1f) * scale);
                if (len < 0.4f) continue;
                Vector3 center = topPt - new Vector3(0f, len * 0.5f, 0f);
                float a = rnd.Range(0f, 3.14f);
                for (int x = 0; x < 2; x++)   // 2 thẻ chéo nhau cho dải lá có độ dày
                {
                    var right = new Vector3((float)Math.Cos(a + x * 1.57f), 0f, (float)Math.Sin(a + x * 1.57f)) * (0.2f * scale);
                    Vector3 n = Vector3.Normalize(new Vector3(center.X, 0.4f, center.Z) + new Vector3(0.001f));
                    Vector4 col = Pal.Vary(s.Leaf[rnd.Int(s.Leaf.Length)], rnd.Range(-1f, 1f), 0.04f, 0.08f);
                    Shapes.Card(m, SceneryMat.Foliage, center, right, new Vector3(0f, len * 0.5f, 0f), uv0, uv1, col, n, 1f, 0.25f);
                }
            }
        }

        // ------------------------------------------------------------------ thông

        private static TreeModel BuildPine(int seed, float scale)
        {
            var tm = new TreeModel { Kind = TreeKind.Pine, Mesh = new MeshData("Tree_Pine") };
            MeshData m = tm.Mesh;
            var rnd = new SceneryRng(seed * 4241 + 77);
            float H = 4.3f * scale * rnd.Range(0.9f, 1.1f), R0 = 0.14f * scale;
            tm.TrunkRadius = R0;
            Vector4 bark0 = Pal.Hex("#5A4030"), bark1 = Pal.Hex("#7A5A40");
            PaintFn bark = (p, n) => Pal.WithA(Pal.Lerp(bark0, bark1, Noise3.Value(new Vector3(p.X * 9f, p.Y * 30f, seed))), 0f);
            var trunk = new List<Vector3>();
            var tr = new List<float>();
            for (int i = 0; i <= 6; i++)
            {
                float t = i / 6f;
                trunk.Add(new Vector3(Wob(seed, t, 3) * 0.05f * scale * t, t * H, Wob(seed, t, 4) * 0.05f * scale * t));
                tr.Add(R0 * (1f - 0.85f * t) * (1f + 0.5f * (1f - Smooth(0f, 0.12f, t))));
            }
            Shapes.Tube(m, SceneryMat.Solid, trunk, tr, 8, bark, extra: new Vector4(0.05f, 0f, 0.9f, 0.1f));
            // lõi nón sẫm lấp tán
            float baseY = 0.75f * scale, lmax = 1.35f * scale;
            var prof = new List<Vector2>();
            for (int i = 0; i <= 6; i++)
            {
                float t = i / 6f;
                prof.Add(new Vector2(Math.Max(0.02f, lmax * 0.62f * (1f - t)), baseY + 0.15f * scale + t * (H - baseY)));
            }
            for (int i = 0; i < prof.Count; i++) prof[i] = new Vector2(prof[i].X * 0.8f, prof[i].Y);
            Shapes.Lathe(m, SceneryMat.Solid, Matrix4x4.Identity, prof, 9, (p, n) => Pal.WithA(Pal.Hex("#22432A"), 0f));
            Vector4[] needle = { Pal.Hex("#2F5C37"), Pal.Hex("#3D6E43"), Pal.Hex("#4F824B") };
            Vector2 uv0 = TextureGen.CellMin(TextureGen.CellNeedles), uv1 = TextureGen.CellMax(TextureGen.CellNeedles);
            int whorl = 0;
            for (float y = baseY; y < H * 0.93f; y += 0.32f * scale, whorl++)
            {
                float t = (y - baseY) / (H - baseY);
                float L = lmax * (float)Math.Pow(1f - t, 0.95) + 0.18f * scale;
                int count = 5;
                for (int b = 0; b < count; b++)
                {
                    float az = whorl * 1.1f + b * 2f * Pi / count + rnd.Range(-0.25f, 0.25f);
                    float el = rnd.Range(-0.32f, 0.02f);
                    var dir = new Vector3((float)(Math.Cos(el) * Math.Cos(az)), (float)Math.Sin(el), (float)(Math.Cos(el) * Math.Sin(az)));
                    Vector3 start = new Vector3(0f, y, 0f);
                    var path = new List<Vector3> { start, start + dir * (L * 0.5f), start + dir * L + new Vector3(0f, 0.08f * L, 0f) };
                    Shapes.Tube(m, SceneryMat.Solid, path, new[] { 0.035f * scale * (1f - t * 0.6f), 0.02f * scale, 0.008f * scale }, 4, bark,
                                windBase: 0.05f, windTip: 0.4f, extra: new Vector4(0.05f, 0f, 0.6f, 0f));
                    if (Math.Abs(dir.Y) < 0.3f && t < 0.6f) tm.Perches.Add(path[1] + new Vector3(0f, 0.04f, 0f));
                    for (int c = 0; c < 3; c++)
                    {
                        float st = c == 0 ? 0.35f : (c == 1 ? 0.65f : 0.92f);
                        Vector3 cp = PointOn(path, st) + new Vector3(0f, 0.05f * scale, 0f);
                        Vector3 side = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, dir));
                        float half = L * (c == 0 ? 0.36f : (c == 1 ? 0.3f : 0.22f)) + 0.08f * scale;
                        // tán lá kim xòe gần nằm ngang (nhìn từ trên thấy rõ từng tầng), hơi chúc mép xuống
                        Vector3 right = dir * half, up = Vector3.Normalize(side + new Vector3(0f, 0.12f + (c - 1) * 0.08f, 0f)) * (half * 0.8f);
                        Vector3 n = Vector3.Normalize(new Vector3(dir.X, 0.6f + t * 0.4f, dir.Z));
                        Vector4 col = Pal.Mul(needle[rnd.Int(3)], 1.0f + 0.3f * t + 0.1f * c);
                        Shapes.Card(m, SceneryMat.Foliage, cp, right, up, uv0, uv1, col, n, 0.35f, 0.75f);
                    }
                }
            }
            // ngọn
            Vector3 tip = new Vector3(0f, H, 0f);
            for (int x = 0; x < 2; x++)
            {
                var right = new Vector3((float)Math.Cos(x * 1.57f), 0f, (float)Math.Sin(x * 1.57f)) * (0.22f * scale);
                Shapes.Card(m, SceneryMat.Foliage, tip - new Vector3(0f, 0.2f * scale, 0f), right, new Vector3(0f, 0.32f * scale, 0f), uv0, uv1, needle[2], Vector3.UnitY, 0.3f, 0.6f);
            }
            tm.Height = H + 0.1f * scale;
            tm.CanopyCenter = new Vector3(0f, baseY + (H - baseY) * 0.35f, 0f);
            tm.CanopyRadius = lmax + 0.2f * scale;
            return tm;
        }

        // ------------------------------------------------------------------ bụi cây + cây xa

        /// <summary>Bụi cây tròn (gốc ở mặt đất): lõi lá + thẻ lá; `flowers` ≠ null = bụi có hoa (cẩm tú cầu) màu đó.</summary>
        public static MeshData Bush(int seed, float radius, Vector4? flowers = null, Vector4[] leafTones = null)
        {
            var m = new MeshData("Bush" + seed);
            var s = new Spec
            {
                Cards = 13, CardSize = radius * 0.9f, ClumpR = radius,
                Leaf = leafTones ?? new[] { Pal.Hex("#3F7A30"), Pal.Hex("#55903A"), Pal.Hex("#6CA548") },
            };
            Vector3 c = new Vector3(0f, radius * 0.72f, 0f);
            Clump(m, c, radius, c - new Vector3(0f, radius * 0.4f, 0f), s, seed, 1f, null);
            if (flowers.HasValue)
            {
                var rnd = new SceneryRng(seed * 3 + 5);
                Vector2 uv0 = TextureGen.CellMin(TextureGen.CellBlossom), uv1 = TextureGen.CellMax(TextureGen.CellBlossom);
                for (int k = 0; k < 8; k++)
                {
                    Vector3 d = Vector3.Normalize(rnd.InSphere() + new Vector3(0f, 1.1f, 0f));
                    Vector3 p = c + d * (radius * 0.92f);
                    Vector3 right = Vector3.Normalize(Vector3.Cross(Vector3.UnitY + new Vector3(0.01f), d)) * (radius * 0.33f);
                    Vector3 up = Vector3.Normalize(Vector3.Cross(d, right)) * (radius * 0.33f);
                    Shapes.Card(m, SceneryMat.Foliage, p, right, up, uv0, uv1, Pal.Vary(flowers.Value, rnd.Range(-1f, 1f), 0.03f, 0.08f), d, 0.5f, 0.8f);
                }
            }
            return m;
        }

        /// <summary>Cây xa (rừng nền ngoài rào): ít tam giác, không thẻ lá — sương phủ mờ nên chỉ cần dáng.</summary>
        public static MeshData Distant(TreeKind kind, int seed, float scale)
        {
            var m = new MeshData("Far_" + kind);
            var rnd = new SceneryRng(seed * 13 + 1);
            float h = (kind == TreeKind.Pine ? 5.2f : 4.2f) * scale * rnd.Range(0.85f, 1.2f);
            Vector4 bark = Pal.Hex("#5A4636");
            Shapes.Tube(m, SceneryMat.Solid, new[] { Vector3.Zero, new Vector3(0f, h * 0.45f, 0f) }, new[] { 0.16f * scale, 0.1f * scale }, 5, Shapes.Flat(bark), capEnd: false);
            if (kind == TreeKind.Pine)
            {
                Vector4 g = Pal.Vary(Pal.Hex("#244A2C"), rnd.Range(-1f, 1f), 0.03f, 0.12f);
                for (int i = 0; i < 3; i++)
                {
                    float y0 = h * (0.18f + i * 0.24f), r = 1.25f * scale * (1f - i * 0.27f);
                    var prof = new[] { new Vector2(r, y0), new Vector2(r * 0.55f, y0 + h * 0.2f), new Vector2(0.02f, y0 + h * 0.38f) };
                    Shapes.Lathe(m, SceneryMat.Solid, Matrix4x4.Identity, prof, 7, (p, n) => Pal.WithA(Pal.Mul(g, 0.85f + 0.3f * n.Y), 0f));
                }
            }
            else
            {
                Vector4 g = kind == TreeKind.Birch ? Pal.Hex("#6E9A3C") : Pal.Hex("#3D7029");
                g = Pal.Vary(g, rnd.Range(-1f, 1f), 0.04f, 0.14f);
                var off = new Vector3(seed * 0.7f);
                int blobs = 3 + rnd.Int(2);
                for (int i = 0; i < blobs; i++)
                {
                    Vector3 c = new Vector3(rnd.Range(-0.7f, 0.7f) * scale, h * rnd.Range(0.6f, 0.9f), rnd.Range(-0.7f, 0.7f) * scale);
                    float r = 1.25f * scale * rnd.Range(0.7f, 1.05f);
                    Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(c), new Vector3(r, r * 0.85f, r), 1, d => 0.85f + 0.3f * Noise3.Value(d * 2f + off),
                               (p, n) => Pal.WithA(Pal.Mul(g, 0.78f + 0.32f * Math.Max(0f, n.Y)), 0f));
                }
            }
            return m;
        }

        // ------------------------------------------------------------------ tiện ích

        private static PaintFn BarkPaint(TreeKind kind, Spec s, int seed)
        {
            if (kind == TreeKind.Birch)   // bạch dương: trắng, vệt đen ngang
                return (p, n) =>
                {
                    float band = Noise3.Value(new Vector3(p.X * 3f, p.Y * 26f, seed * 1.3f));
                    float mark = Smooth(0.68f, 0.78f, band) * Smooth(0.4f, 0.7f, Noise3.Value(new Vector3(p.X * 9f, p.Y * 8f, seed)));
                    Vector4 c = Pal.Lerp(s.Bark0, s.Bark1, Noise3.Value(new Vector3(p.X * 5f, p.Y * 5f, seed + 3)));
                    return Pal.WithA(Pal.Lerp(c, Pal.Hex("#2E2A26"), mark * 0.85f), 0f);
                };
            return (p, n) =>
            {
                float v = Noise3.Value(new Vector3(p.X * 8f, p.Y * 4f, seed * 0.7f));
                Vector4 c = Pal.Lerp(s.Bark0, s.Bark1, v);
                c = Pal.Lerp(c, Pal.Hex("#5F7A35"), 0.25f * Smooth(0.75f, 0.9f, Noise3.Value(new Vector3(p.X * 3f, p.Y * 6f, seed + 9f))) * (1f - p.Y));   // rêu ở gốc
                return Pal.WithA(c, 0f);
            };
        }

        /// <summary>Đường cành: đi theo `dir`, cong dần lên (`up`), lượn nhẹ.</summary>
        private static List<Vector3> Curve(Vector3 start, Vector3 dir, float len, float up, int n, int seed, float wiggle)
        {
            var pts = new List<Vector3>();
            for (int i = 0; i <= n; i++)
            {
                float t = i / (float)n;
                Vector3 p = start + dir * (len * t) + new Vector3(0f, len * up * t * t, 0f)
                            + new Vector3(Wob(seed, t, 5), Wob(seed, t, 6) * 0.5f, Wob(seed, t, 7)) * (wiggle * t);
                pts.Add(p);
            }
            return pts;
        }

        private static Vector3 PointOn(List<Vector3> pts, float t)
        {
            float f = Clamp01(t) * (pts.Count - 1);
            int i = Math.Min(pts.Count - 2, (int)Math.Floor(f));
            return Vector3.Lerp(pts[i], pts[i + 1], f - i);
        }

        private static float Wob(int seed, float t, int ch) => (Noise3.Value(new Vector3(t * 2.3f, seed * 0.173f, ch * 3.7f)) - 0.5f) * 2f;
    }
}
