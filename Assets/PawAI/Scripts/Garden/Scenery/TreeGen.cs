using System;
using System.Collections.Generic;
using System.Numerics;
using Noise3 = PawAI.Pet.Noise;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    /// <summary>Loại cây trong vườn (Phase 21). Mỗi loại 1 ô model ngoài: Tree_Oak, Tree_Apple, ... (Docs/GARDEN_SPEC.md).</summary>
    public enum TreeKind : byte
    {
        Oak = 0, Apple = 1, Birch = 2, Pine = 3, Cherry = 4, Willow = 5,
        /// <summary>Tuyến đi dạo (23/12): thông ba lá cao 10 m thân trơn, sồi già tán rộng có cành ngang treo xích đu, phong lá đỏ (TreeGenWild.cs).</summary>
        TallPine = 6, GreatOak = 7, Maple = 8,
    }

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
    /// Dựng cây bằng code (C# thuần, tất định theo `seed`). 22/12 làm lại cho giống cây thật: thân cong có rễ bạnh, cành chính + cành phụ tỏa theo góc vàng,
    /// tán ghép từ nhiều chùm thẻ lá phồng mang ảnh cành lá thật (LeafCell), chùm trong và dưới sẫm dần nên tán có chiều sâu, nắng lọt qua kẽ lá xuống cỏ.
    /// Thông: tầng cành xòe quanh thân. Liễu: dải lá vồng ra rồi rủ xuống. Cây xa: cùng ảnh lá, ít mảnh.
    /// </summary>
    public static partial class TreeGen
    {
        private const float Golden = 2.39996f;

        /// <summary>Kênh thớ dọc của vỏ bạch dương: PawAIScenery đổi thớ thành vệt đen nằm ngang trên nền trắng.</summary>
        private const float BirchBark = 2f;

        private sealed class Spec
        {
            public float TrunkH, TrunkR, Lean, BranchLen, Elev, UpCurve, SubLen, ClumpR, ClumpFlat = 0.8f, CardSize, Flare = 0.7f, From = 0.68f;
            public int Main, Sub, Cards;
            public Vector4 Cell = LeafCell.Small;
            public Vector4[] Leaf;
            public Vector4 Bark0, Bark1;
            public float Streak = 0.95f, Wiggle = 0.12f;
            public bool Leader = true;
            /// <summary>Ảnh lá lấy ở bảng <see cref="WildCell"/>.</summary>
            public bool Wild;
        }

        private static Spec SpecOf(TreeKind k)
        {
            switch (k)
            {
                case TreeKind.Apple:
                    return new Spec
                    {
                        TrunkH = 1.1f, TrunkR = 0.13f, Lean = 7f, Main = 5, BranchLen = 1.1f, Elev = 36f, UpCurve = 0.3f, Sub = 2, SubLen = 0.6f,
                        ClumpR = 0.56f, Cards = 11, CardSize = 0.66f, Leaf = new[] { LeafCell.Tint(1.0f, 1.0f, 1.0f), LeafCell.Tint(1.16f, 1.1f, 0.95f), LeafCell.Tint(1.3f, 1.2f, 1.0f) },
                        Bark0 = Pal.Hex("#57493C"), Bark1 = Pal.Hex("#7C6A58"), Wiggle = 0.18f,
                    };
                case TreeKind.Birch:
                    return new Spec
                    {
                        TrunkH = 4.0f, TrunkR = 0.1f, Lean = 4f, Main = 13, BranchLen = 1.0f, Elev = 50f, UpCurve = 0.1f, Sub = 1, SubLen = 0.4f, From = 0.36f,
                        ClumpR = 0.42f, ClumpFlat = 1f, Cards = 6, CardSize = 0.56f, Leaf = new[] { LeafCell.Tint(1.35f, 1.12f, 0.9f), LeafCell.Tint(1.6f, 1.25f, 1.0f), LeafCell.Tint(1.8f, 1.36f, 1.05f) },
                        Bark0 = Pal.Hex("#CFCBC0"), Bark1 = Pal.Hex("#E9E6DD"), Streak = BirchBark, Flare = 0.3f, Wiggle = 0.08f,
                    };
                case TreeKind.Cherry:
                    return new Spec
                    {
                        TrunkH = 1.25f, TrunkR = 0.15f, Lean = 10f, Main = 6, BranchLen = 1.5f, Elev = 27f, UpCurve = 0.22f, Sub = 2, SubLen = 0.75f,
                        ClumpR = 0.6f, ClumpFlat = 0.7f, Cards = 11, CardSize = 0.7f, Cell = LeafCell.Cherry,
                        Leaf = new[] { LeafCell.Tint(0.92f, 0.9f, 0.92f), LeafCell.Tint(1.0f, 1.0f, 1.0f), LeafCell.Tint(1.08f, 1.16f, 1.12f) },
                        Bark0 = Pal.Hex("#3E2E29"), Bark1 = Pal.Hex("#5E4A42"), Wiggle = 0.24f, Leader = false,
                    };
                case TreeKind.Willow:
                    return new Spec
                    {
                        TrunkH = 1.55f, TrunkR = 0.2f, Lean = 11f, Main = 6, BranchLen = 1.45f, Elev = 52f, UpCurve = 0.1f, Sub = 0, SubLen = 0.6f, Cell = LeafCell.Willow,
                        ClumpR = 0.5f, Cards = 0, CardSize = 0.7f, Leaf = new[] { LeafCell.Tint(0.62f, 0.68f, 0.6f), LeafCell.Tint(0.74f, 0.78f, 0.66f), LeafCell.Tint(0.88f, 0.88f, 0.72f) },
                        Bark0 = Pal.Hex("#4C4137"), Bark1 = Pal.Hex("#6F6253"), Wiggle = 0.16f,
                    };
                case TreeKind.Maple: return MapleSpec();
                default:   // Oak: sồi tán tròn to, bóng mát
                    return new Spec
                    {
                        TrunkH = 1.6f, TrunkR = 0.19f, Lean = 5f, Main = 6, BranchLen = 1.45f, Elev = 32f, UpCurve = 0.34f, Sub = 2, SubLen = 0.85f,
                        ClumpR = 0.68f, Cards = 12, CardSize = 0.82f, Cell = LeafCell.Oak,
                        Leaf = new[] { LeafCell.Tint(1.12f, 1.1f, 1.0f), LeafCell.Tint(1.32f, 1.25f, 1.05f), LeafCell.Tint(1.55f, 1.4f, 1.1f) },
                        Bark0 = Pal.Hex("#4B3E32"), Bark1 = Pal.Hex("#72614F"),
                    };
            }
        }

        /// <summary>Dựng 1 cây. `scale` = cỡ (1 = cỡ chuẩn: sồi ~4,5 m, táo ~3 m, bạch dương ~5 m, thông ~4,3 m, anh đào ~3,6 m, liễu ~3,8 m).</summary>
        /// <param name="far">Bản nhìn từ hơn 20 m (đi dạo): bỏ ống cành phụ (lá che hết), cành chính 3 cạnh; tán lá y như bản lowDetail.</param>
        public static TreeModel Build(TreeKind kind, int seed, float scale = 1f, bool lowDetail = false, bool far = false)
        {
            if (kind == TreeKind.Pine) return BuildPine(seed, scale, lowDetail);
            if (kind == TreeKind.TallPine) return BuildTallPine(seed, scale, lowDetail);
            if (kind == TreeKind.GreatOak) return BuildGreatOak(seed, scale);
            Spec s = SpecOf(kind);
            if (lowDetail)   // cây ngoài rào: ít cành phụ, ít thẻ lá, thẻ to hơn (nhìn xa, phần lớn nằm ngoài camera)
            {
                s.Sub = Math.Min(1, s.Sub);
                s.Cards = s.Cards * 3 / 4;
                s.CardSize *= 1.25f;
                s.ClumpR *= 1.15f;
            }
            var tm = new TreeModel { Kind = kind, Mesh = new MeshData("Tree_" + kind), TrunkRadius = s.TrunkR * scale };
            MeshData m = tm.Mesh;
            if (s.Wild) m.LeafMat = SceneryMat.Wild;
            var rnd = new SceneryRng(seed * 7919 + (int)kind * 104729);
            Vector4 barkExtra = new Vector4(0.04f, 0f, s.Streak, 0.05f);
            PaintFn bark = BarkPaint(kind, s, seed);

            // ---- thân: cong nhẹ, gốc bạnh thành mấy múi rễ
            float leanA = rnd.Range(0f, 2f * Pi), lean = s.Lean * Pi / 180f * rnd.Range(0.4f, 1f);
            var leanDir = new Vector3((float)Math.Cos(leanA), 0f, (float)Math.Sin(leanA));
            var trunk = new List<Vector3>();
            var trunkR = new List<float>();
            int tn = lowDetail ? 5 : kind == TreeKind.Birch ? 18 : 11;
            for (int i = 0; i <= tn; i++)
            {
                float t = (float)Math.Pow(i / (float)tn, kind == TreeKind.Birch ? 1.0 : 1.35);   // dày vòng ở gốc cho rễ bạnh mượt
                float y = t * s.TrunkH * scale - (i == 0 ? 0.05f * scale : 0f);
                Vector3 off = leanDir * ((float)Math.Sin(lean) * y * (0.6f + 0.4f * t))
                              + new Vector3(Wob(seed, t, 1), 0f, Wob(seed, t, 2)) * (s.Wiggle * scale * t);
                trunk.Add(new Vector3(off.X, y, off.Z));
                trunkR.Add(s.TrunkR * scale * (1f - (kind == TreeKind.Birch ? 0.82f : 0.42f) * t) * (1f + s.Flare * (float)Math.Exp(-t * s.TrunkH / 0.16f)));
            }
            float root0 = rnd.Range(0f, 6.28f);
            float roots = s.Flare * 0.42f;
            Shapes.Tube(m, SceneryMat.Solid, trunk, trunkR, lowDetail ? 6 : 11, bark, capEnd: kind != TreeKind.Birch, extra: barkExtra,
                        shape: (u, v) => 1f + roots * (float)Math.Cos(u * 5f * 2f * Pi + root0) * (float)Math.Exp(-v * s.TrunkH / 0.14f) + 0.06f * (float)Math.Cos(u * 3f * 2f * Pi + v * 5f + root0));
            Vector3 top = trunk[tn];
            float topR = trunkR[tn];

            // ---- cành chính (góc vàng) + cành phụ, chùm lá ở đầu cành
            var clumps = new List<KeyValuePair<Vector3, float>>();
            var tips = new List<Vector3>();   // đầu các cành chính xòe ngang
            float a0 = rnd.Range(0f, 6.28f);
            for (int b = 0; b < s.Main; b++)
            {
                bool leader = s.Leader && b == 0;
                float order = b / (float)Math.Max(1, s.Main - 1);
                float tStart = leader ? 1f : kind == TreeKind.Birch ? Lerp(1f, s.From, order) : rnd.Range(s.From, 1f);
                Vector3 start = PointOn(trunk, kind == TreeKind.Birch ? tStart : (float)Math.Pow(tStart, 1.0 / 1.35));
                float startR = Lerp(trunkR[1], topR, tStart) * (leader ? 0.85f : 0.62f);
                float az = a0 + b * Golden + rnd.Range(-0.3f, 0.3f);
                float el = (leader ? 78f : s.Elev + rnd.Range(-10f, 12f)) * Pi / 180f;
                var dir = new Vector3((float)(Math.Cos(el) * Math.Cos(az)), (float)Math.Sin(el), (float)(Math.Cos(el) * Math.Sin(az)));
                float len = s.BranchLen * scale * (leader ? (kind == TreeKind.Birch ? 0.35f : 0.72f) : rnd.Range(0.82f, 1.12f));
                if (kind == TreeKind.Birch && !leader) len *= 0.45f + 0.75f * (1f - Math.Abs(order - 0.62f) * 1.3f);   // tán thon: dài nhất ở lưng chừng dưới
                List<Vector3> path = Curve(start, dir, len, s.UpCurve, lowDetail ? 3 : 6, seed + b * 13, s.Wiggle * scale);
                if (kind == TreeKind.Birch) for (int i = 0; i < path.Count; i++) { float t = i / (float)(path.Count - 1); path[i] -= new Vector3(0f, len * 0.42f * t * t * t, 0f); }   // đầu cành rủ
                var radii = new List<float>();
                for (int i = 0; i < path.Count; i++) radii.Add(Lerp(startR, 0.022f * scale, (float)Math.Pow(i / (float)(path.Count - 1), 0.8)));
                Shapes.Tube(m, SceneryMat.Solid, path, radii, far ? 3 : lowDetail ? 4 : 6, bark, capEnd: false, windBase: 0.03f, windTip: 0.18f, extra: barkExtra);
                Vector3 tip = path[path.Count - 1];
                if (kind != TreeKind.Willow) clumps.Add(new KeyValuePair<Vector3, float>(tip + new Vector3(0f, 0.06f * scale, 0f), s.ClumpR * scale * rnd.Range(0.88f, 1.18f)));
                if (!leader) tips.Add(tip);
                // chim đậu: giữa cành, cành không quá dựng đứng
                if (!leader && Math.Abs(dir.Y) < 0.85f) tm.Perches.Add(PointOn(path, 0.55f) + new Vector3(0f, radii[Math.Min(3, radii.Count - 1)] + 0.02f, 0f));
                for (int k = 0; k < s.Sub; k++)
                {
                    float st = s.Sub == 1 ? 0.6f : rnd.Range(0.42f, 0.85f);
                    Vector3 sp = PointOn(path, st);
                    float side = ((k + b) % 2 == 0 ? 1f : -1f) * rnd.Range(0.5f, 0.85f);
                    Vector3 sd = Vector3.Normalize(Vector3.Transform(dir, Quaternion.CreateFromAxisAngle(Vector3.UnitY, side)) + new Vector3(0f, 0.32f, 0f));
                    float sl = s.SubLen * scale * rnd.Range(0.7f, 1.05f);
                    List<Vector3> spath = Curve(sp, sd, sl, s.UpCurve, lowDetail ? 2 : 4, seed + b * 13 + k * 5 + 3, s.Wiggle * scale * 0.5f);
                    float sr = Lerp(startR, 0.022f * scale, st) * 0.6f;
                    var srad = new List<float>();
                    for (int i = 0; i < spath.Count; i++) srad.Add(Lerp(sr, 0.012f * scale, i / (float)(spath.Count - 1)));
                    if (!far) Shapes.Tube(m, SceneryMat.Solid, spath, srad, lowDetail ? 3 : 5, bark, capEnd: false, windBase: 0.1f, windTip: 0.3f, extra: barkExtra);
                    clumps.Add(new KeyValuePair<Vector3, float>(spath[spath.Count - 1] + new Vector3(0f, 0.04f * scale, 0f), s.ClumpR * scale * rnd.Range(0.74f, 0.98f)));
                }
            }
            if (kind == TreeKind.Willow) return Weep(tm, s, seed, scale, top, lowDetail);
            // chùm giữa đỉnh cho tán tròn đầy (sồi, táo, anh đào)
            if (kind != TreeKind.Birch)
            {
                Vector3 c = Vector3.Zero;
                foreach (var cl in clumps) c += cl.Key;
                c /= clumps.Count;
                clumps.Add(new KeyValuePair<Vector3, float>(c + new Vector3(0f, s.ClumpR * scale * 0.5f, 0f), s.ClumpR * scale * 1.2f));
                // khe rộng giữa 2 cành cạnh nhau: thêm 1 chùm lấp vào, tán liền một khối thay vì mỗi cành một quả bóng (23/12)
                tips.Sort((p, q) => Math.Atan2(p.Z - top.Z, p.X - top.X).CompareTo(Math.Atan2(q.Z - top.Z, q.X - top.X)));
                for (int i = 0; i < tips.Count; i++)
                {
                    Vector3 p = tips[i], q = tips[(i + 1) % tips.Count];
                    if (Vector3.Distance(p, q) < s.ClumpR * scale * 1.9f) continue;
                    var mid = new Vector3((p.X + q.X) * 0.5f - top.X, 0f, (p.Z + q.Z) * 0.5f - top.Z);
                    float reach = 0.42f * (Vector2.Distance(new Vector2(p.X, p.Z), new Vector2(top.X, top.Z)) + Vector2.Distance(new Vector2(q.X, q.Z), new Vector2(top.X, top.Z)));
                    mid = mid.Length() > 0.2f * scale ? Vector3.Normalize(mid) * reach : Vector3.Normalize(new Vector3(p.Z - q.Z, 0f, q.X - p.X)) * reach;
                    clumps.Add(new KeyValuePair<Vector3, float>(new Vector3(top.X + mid.X, (p.Y + q.Y) * 0.5f + rnd.Range(-0.05f, 0.18f) * scale, top.Z + mid.Z), s.ClumpR * scale * rnd.Range(0.95f, 1.1f)));
                }
            }

            // ---- tán lá
            Vector3 canopy = Vector3.Zero;
            foreach (var cl in clumps) canopy += cl.Key;
            canopy /= Math.Max(1, clumps.Count);
            tm.CanopyCenter = canopy;
            float cr = 0f, height = 0f, low = float.MaxValue;
            foreach (var cl in clumps)
            {
                cr = Math.Max(cr, new Vector2(cl.Key.X - canopy.X, cl.Key.Z - canopy.Z).Length() + cl.Value);
                height = Math.Max(height, cl.Key.Y + cl.Value * s.ClumpFlat);
                low = Math.Min(low, cl.Key.Y - cl.Value * s.ClumpFlat);
            }
            tm.CanopyRadius = cr;
            tm.Height = height;
            var crown = new Vector4(canopy, cr);
            int ci = 0;
            foreach (var cl in clumps) Clump(m, cl.Key, cl.Value, crown, (height - low) * 0.5f, s, seed * 31 + ci++, scale, kind == TreeKind.Apple ? tm.Fruits : null);
            if (kind == TreeKind.Apple) Fruits(m, tm.Fruits, lowDetail);
            return tm;
        }

        // ------------------------------------------------------------------ chùm lá

        /// <summary>
        /// 1 chùm lá: thẻ phồng rải trên vỏ khối dẹt, xoay lộn xộn. Độ sáng theo chỗ đứng trong tán (`crown` = tâm + bán kính tán, `half` = nửa chiều cao tán):
        /// trong và dưới sẫm, ngoài và trên sáng — thay cho bóng đổ nội bộ mà điện thoại không tính nổi.
        /// </summary>
        private static void Clump(MeshData m, Vector3 c, float r, Vector4 crown, float half, Spec s, int seed, float scale, List<Vector3> fruitSpots)
        {
            var rnd = new SceneryRng(seed);
            var canopy = new Vector3(crown.X, crown.Y, crown.Z);
            Vector3 core = Vector3.Lerp(c, canopy, 0.45f) - new Vector3(0f, r * 0.35f, 0f);
            float tone = rnd.Range(-1f, 1f);
            for (int k = 0; k < s.Cards; k++)
            {
                // điểm trên vỏ cầu (xoắn ốc Fibonacci), ít thẻ ở đáy chùm
                float fy = 1f - (k + 0.5f) / s.Cards * 1.5f;
                float fr = (float)Math.Sqrt(Math.Max(0f, 1f - fy * fy)), fa = k * Golden + rnd.Range(-0.4f, 0.4f);
                var dir = Vector3.Normalize(new Vector3((float)Math.Cos(fa) * fr, fy, (float)Math.Sin(fa) * fr) + rnd.InSphere() * 0.3f);
                Vector3 off = dir * (r * rnd.Range(0.45f, 0.82f));
                off.Y *= s.ClumpFlat;
                Vector3 p = c + off;
                float h = s.CardSize * scale * 0.5f * rnd.Range(0.85f, 1.18f);
                Vector3 face = Vector3.Normalize(dir + rnd.InSphere() * 0.55f + new Vector3(0f, 0.3f, 0f));
                Frame(face, rnd.Range(0f, 6.28f), out Vector3 right, out Vector3 up);
                Vector3 q = p - canopy;
                q.Y *= crown.W / Math.Max(0.1f, half);
                float deep = Smooth(0.2f, 0.95f, q.Length() / crown.W), sky = 0.5f + 0.5f * Clamp(q.Y / crown.W * 1.2f, -1f, 1f);
                Vector4 col = Pal.Vary(s.Leaf[Math.Min(s.Leaf.Length - 1, (int)(rnd.Next() * s.Leaf.Length))], tone * 0.5f + rnd.Range(-0.6f, 0.6f), 0.035f, 0.1f);
                col = Pal.Mul(col, Lerp(0.5f, 1f, deep) * Lerp(0.68f, 1.06f, sky) * (dir.Y < -0.25f ? 0.82f : 1f));
                Leafage.Puff(m, p, right * h, up * h, s.Cell, col, core, 0.35f + 0.5f * rnd.Next());
                if (fruitSpots != null && dir.Y < 0.55f && dir.Y > -0.5f && rnd.Chance(0.3f)) fruitSpots.Add(c + new Vector3(dir.X, dir.Y * s.ClumpFlat - 0.12f, dir.Z) * (r * 0.87f));
            }
        }

        /// <summary>Khung thẻ lá: 2 cạnh vuông góc với `face`, xoay `spin`.</summary>
        private static void Frame(Vector3 face, float spin, out Vector3 right, out Vector3 up)
        {
            Vector3 a = Vector3.Normalize(Vector3.Cross(Math.Abs(face.Y) < 0.9f ? Vector3.UnitY : Vector3.UnitX, face)), b = Vector3.Cross(face, a);
            right = a * (float)Math.Cos(spin) + b * (float)Math.Sin(spin);
            up = Vector3.Cross(face, right);
        }

        /// <summary>Táo chín: cỡ táo thật (~11 cm, không phình theo cỡ cây), quả đỏ sẫm quả còn ngả vàng xanh ở cuống, có quả mọc cặp.</summary>
        private static void Fruits(MeshData m, List<Vector3> spots, bool lowDetail)
        {
            Vector4 red = Pal.Hex("#8E1518"), blush = Pal.Hex("#C24A35"), green = Pal.Hex("#A3A544");
            for (int i = 0; i < spots.Count; i++)
            {
                int twin = !lowDetail && Rand(i, 5, 617) < 0.35f ? 2 : 1;
                for (int j = 0; j < twin; j++)
                {
                    float size = 0.054f * (0.86f + 0.28f * Rand(i, 3 + j, 611)), raw = Rand(i, 7 + j, 613), turn = 6.28f * Rand(i, 9 + j, 619);
                    Vector3 at = spots[i] + j * new Vector3(0.085f * (float)Math.Cos(turn), -0.035f, 0.085f * (float)Math.Sin(turn));
                    Vector4 skin = Pal.Lerp(red, blush, raw > 0.75f ? 0.6f : raw * 0.3f);
                    var side = new Vector3((float)Math.Cos(turn), 0f, (float)Math.Sin(turn));
                    Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(at), new Vector3(size, size * 0.9f, size), lowDetail ? 0 : 1, null,
                               (p, n) => Pal.WithA(Pal.Lerp(Pal.Lerp(skin, blush, 0.5f * Smooth(0.1f, 0.9f, Vector3.Dot(n, side))), green, (raw > 0.75f ? 0.9f : 0.55f) * Smooth(0.6f, 1f, n.Y)), 0.35f),
                               smooth: true, extra: new Vector4(0.45f, 0f, 0f, 0f));
                }
            }
        }

        // ------------------------------------------------------------------ liễu rủ

        /// <summary>Tán liễu: dải lá xuất phát trên vòm, vồng ra rồi rủ gần chạm đất, mỗi dải ghép 2–3 đoạn chồng mép; đoạn trên gần thân sẫm hơn.</summary>
        private static TreeModel Weep(TreeModel tm, Spec s, int seed, float scale, Vector3 top, bool lowDetail)
        {
            MeshData m = tm.Mesh;
            var rnd = new SceneryRng(seed * 131 + 7);
            Vector3 hub = top + new Vector3(0f, 1.35f * scale, 0f);   // giữa vòm
            float R = 1.5f * scale;
            int n = lowDetail ? 44 : 78;
            for (int k = 0; k < n; k++)
            {
                float u = (k + 0.5f) / n, a = k * Golden + rnd.Range(-0.15f, 0.15f);
                var o = new Vector3((float)Math.Cos(a), 0f, (float)Math.Sin(a));
                var side = new Vector3(-o.Z, 0f, o.X);
                float r0 = R * 0.78f * (float)Math.Sqrt(u);                       // chỗ mọc trên vòm
                float y0 = hub.Y + 0.62f * scale * (1f - 1.1f * u) + rnd.Range(-0.08f, 0.08f) * scale;
                float reach = (0.42f + 0.34f * u) * scale * rnd.Range(0.8f, 1.2f);
                float floor = (u > 0.45f ? rnd.Range(0.3f, 0.95f) : rnd.Range(1.1f, 1.9f)) * scale;   // dải ngoài rủ gần đất, dải trong ngắn
                float drop = Math.Max(0.5f * scale, y0 - floor);
                Vector3 P(float t)
                {
                    float e = 1f - (1f - t) * (1f - t) * (1f - t);
                    return new Vector3(hub.X, 0f, hub.Z) + o * (r0 + reach * e) + new Vector3(0f, y0 + 0.16f * scale * (float)Math.Sin(Math.Min(1f, t * 3.2f) * Pi) - drop * (float)Math.Pow(t, 1.45), 0f);
                }
                float len = drop + reach * 0.8f, cardLen = 1.05f * scale;
                int cards = Math.Max(1, (int)Math.Ceiling((len - 0.2f * scale) / (cardLen * 0.8f)));
                Vector4 tone = Pal.Vary(s.Leaf[rnd.Int(s.Leaf.Length)], rnd.Range(-1f, 1f), 0.03f, 0.08f);
                for (int c = 0; c < cards; c++)
                {
                    float t0 = c / (float)cards * 0.98f, t1 = Math.Min(1f, (c + 1.28f) / cards);
                    const int seg = 3;
                    var path = new Vector3[seg + 1];
                    for (int i = 0; i <= seg; i++) path[i] = P(Lerp(t0, t1, i / (float)seg)) + o * (0.02f * scale * c);
                    float shade0 = Lerp(0.72f, 1.06f, u) * Lerp(1.08f, 0.86f, t0), shade1 = Lerp(0.72f, 1.06f, u) * Lerp(1.08f, 0.86f, t1);
                    Leafage.Ribbon(m, path, side + o * rnd.Range(-0.35f, 0.35f), rnd.Range(0.66f, 0.86f) * scale, s.Cell, Pal.Mul(tone, shade0), Pal.Mul(tone, shade1),
                                   t0 * 0.9f, t1, Vector3.Normalize(o + new Vector3(0f, 0.75f, 0f)), hang: true);
                }
            }
            tm.CanopyCenter = hub - new Vector3(0f, 0.55f * scale, 0f);
            tm.CanopyRadius = R * 0.78f + 0.62f * scale;
            tm.Height = hub.Y + 0.75f * scale;
            return tm;
        }

        // ------------------------------------------------------------------ thông

        private static TreeModel BuildPine(int seed, float scale, bool lowDetail)
        {
            var tm = new TreeModel { Kind = TreeKind.Pine, Mesh = new MeshData("Tree_Pine") };
            MeshData m = tm.Mesh;
            var rnd = new SceneryRng(seed * 4241 + 77);
            float H = 4.3f * scale * rnd.Range(0.94f, 1.06f), R0 = 0.14f * scale;
            tm.TrunkRadius = R0;
            Vector4 bark0 = Pal.Hex("#4A382C"), bark1 = Pal.Hex("#735848");
            PaintFn bark = (p, n) => Pal.WithA(Pal.Lerp(bark0, bark1, Noise3.Value(new Vector3(p.X * 9f, p.Y * 30f, seed))), 0f);
            var trunk = new List<Vector3>();
            var tr = new List<float>();
            for (int i = 0; i <= 7; i++)
            {
                float t = i / 7f;
                trunk.Add(new Vector3(Wob(seed, t, 3) * 0.05f * scale * t, t * H * 0.97f, Wob(seed, t, 4) * 0.05f * scale * t));
                tr.Add(R0 * (1f - 0.9f * t) * (1f + 0.5f * (1f - Smooth(0f, 0.12f, t))));
            }
            Shapes.Tube(m, SceneryMat.Solid, trunk, tr, 8, bark, extra: new Vector4(0.04f, 0f, 0.95f, 0.05f));
            float baseY = 0.62f * scale, lmax = 1.42f * scale, step = (lowDetail ? 0.36f : 0.27f) * scale;
            int whorl = 0;
            for (float y = baseY; y < H * 0.95f; y += step * Lerp(1.15f, 0.8f, (y - baseY) / (H - baseY)), whorl++)
            {
                float t = (y - baseY) / (H - baseY);
                float L = (lmax * (float)Math.Pow(1f - t, 0.85) + 0.16f * scale) * (whorl == 0 ? 0.86f : 1f);
                int count = t > 0.8f ? 5 : lowDetail ? 5 : 7;
                for (int b = 0; b < count; b++)
                {
                    float az = whorl * 0.9f + (b + rnd.Range(-0.2f, 0.2f)) * 2f * Pi / count, l = L * rnd.Range(0.84f, 1.1f);
                    var o = new Vector3((float)Math.Cos(az), 0f, (float)Math.Sin(az));
                    float rise = Lerp(-0.02f, 0.62f, t * t) + rnd.Range(-0.05f, 0.05f), sag = Lerp(0.34f, 0.1f, t);
                    Vector3 start = PointOn(trunk, y / (H * 0.97f));
                    int seg = lowDetail ? 2 : 3;
                    var path = new Vector3[seg + 1];
                    for (int i = 0; i <= seg; i++)
                    {
                        float k = i / (float)seg;
                        path[i] = start + o * (l * k * 0.97f) + new Vector3(0f, l * (rise * k - sag * k * k * (1.35f - 0.5f * k)), 0f);   // rủ xuống, đầu cành hơi cong lên
                    }
                    if (!lowDetail && Math.Abs(rise) < 0.35f && t < 0.6f && t > 0.1f) tm.Perches.Add(Vector3.Lerp(path[1], path[2], 0.2f) + new Vector3(0f, 0.05f, 0f));
                    float light = Lerp(1.25f, 1.75f, t) * rnd.Range(0.86f, 1.14f);
                    Vector4 inner = LeafCell.Tint(0.5f * light, 0.5f * light, 0.55f * light), outer = LeafCell.Tint(1.08f * light, 1.06f * light, 0.92f * light);
                    var side = new Vector3(-o.Z, 0f, o.X);
                    Vector3 lift = Vector3.Normalize(o * 0.55f + Vector3.UnitY);
                    float w = l * 0.98f;
                    // 2 mảnh nghiêng 2 bên như mái nhà: nhìn từ trên hay từ ngang cành đều dày
                    Leafage.Ribbon(m, path, side + new Vector3(0f, 0.3f, 0f), w, LeafCell.Pine, inner, outer, 0.08f, 0.6f, lift);
                    Leafage.Ribbon(m, path, side - new Vector3(0f, 0.42f, 0f), w * 0.9f, LeafCell.Pine, Pal.Mul(inner, 0.9f), Pal.Mul(outer, 0.88f), 0.08f, 0.6f, lift);
                }
            }
            for (int x = 0; x < 3; x++)   // ngọn
            {
                float a = x * Pi / 3f;
                Leafage.Ribbon(m, new[] { new Vector3(0f, H * 0.88f, 0f), new Vector3(0f, H + 0.06f * scale, 0f) }, new Vector3((float)Math.Cos(a), 0f, (float)Math.Sin(a)), 0.4f * scale,
                               LeafCell.Pine, LeafCell.Tint(1.1f, 1.1f, 1.0f), LeafCell.Tint(1.7f, 1.7f, 1.4f), 0.4f, 0.7f, Vector3.UnitY);
            }
            tm.Height = H + 0.1f * scale;
            tm.CanopyCenter = new Vector3(0f, baseY + (H - baseY) * 0.35f, 0f);
            tm.CanopyRadius = lmax + 0.1f * scale;
            return tm;
        }

        // ------------------------------------------------------------------ bụi cây + cây xa

        /// <summary>
        /// Bụi cây (gốc ở mặt đất): vòm thẻ lá phồng. `flowers` ≠ null = cẩm tú cầu, bông tròn nhuộm quanh màu đó; `azalea` = bụi đỗ quyên phủ hoa hồng.
        /// </summary>
        public static MeshData Bush(int seed, float radius, Vector4? flowers = null, bool azalea = false)
        {
            var m = new MeshData("Bush" + seed);
            var rnd = new SceneryRng(seed * 17 + 3);
            float r = radius;
            var c = new Vector3(0f, r * 0.4f, 0f);
            // vài múi to nhỏ chen nhau (22/12: bụi thật không tròn vo như quả bóng): 1 múi giữa cao + 3–5 múi quanh, thấp cao lệch nhau
            int sides = r > 0.5f ? 4 + rnd.Int(2) : 3 + rnd.Int(2);
            var lobe = new Vector4[sides + 1];
            float a0 = rnd.Range(0f, 6.28f), top = rnd.Range(0.6f, 0.7f);
            lobe[0] = new Vector4(rnd.Range(-0.1f, 0.1f) * r, r * rnd.Range(0.5f, 0.62f), rnd.Range(-0.1f, 0.1f) * r, r * top);
            for (int k = 0; k < sides; k++)
            {
                float a = a0 + (k + rnd.Range(-0.22f, 0.22f)) * 2f * Pi / sides, lr = r * rnd.Range(0.42f, 0.58f), d = r * 1.02f - lr;
                lobe[k + 1] = new Vector4((float)Math.Cos(a) * d, lr * rnd.Range(0.62f, 0.95f), (float)Math.Sin(a) * d, lr);
            }
            // lõi sẫm che khe hở + cành gốc
            Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(0f, r * 0.42f, 0f), new Vector3(r * 0.5f, r * 0.38f, r * 0.5f), 1, null, Shapes.Flat(Pal.Hex("#364A1C")), extra: new Vector4(0f, 0f, 0f, 0.6f));
            for (int k = 0; k < 3; k++)
            {
                float a = k * 2.1f + rnd.Range(0f, 1f);
                Vector3 e = new Vector3((float)Math.Cos(a) * r * 0.45f, r * 0.6f, (float)Math.Sin(a) * r * 0.45f);
                Shapes.Tube(m, SceneryMat.Solid, new[] { new Vector3(e.X * 0.15f, -0.03f, e.Z * 0.15f), e }, new[] { 0.035f * r, 0.016f * r }, 4,
                            Shapes.Flat(Pal.Hex("#4F4033")), capEnd: false, windTip: 0.3f, extra: new Vector4(0f, 0f, 0.9f, 0f));
            }
            Vector4 cell = azalea ? LeafCell.Azalea : LeafCell.Small;
            Vector4 lo = flowers.HasValue ? LeafCell.Tint(0.78f, 0.86f, 0.9f) : LeafCell.Tint(0.92f, 0.96f, 0.95f), hi = flowers.HasValue ? LeafCell.Tint(1.0f, 1.04f, 1.0f) : LeafCell.Tint(1.36f, 1.3f, 1.05f);
            float size = (flowers.HasValue ? 0.86f : 0.76f) * r, tone = rnd.Range(-1f, 1f);
            // điểm thứ k trên mặt ngoài các múi; false = nằm lọt trong múi khác
            bool Skin(int li, int k, int n, float jitter, out Vector3 p, out Vector3 d)
            {
                Vector4 l = lobe[li];
                float fy = 1f - (k + 0.5f) / n * 1.35f, fr = (float)Math.Sqrt(Math.Max(0f, 1f - fy * fy)), a = k * Golden + li * 1.7f + rnd.Range(-jitter, jitter);
                d = new Vector3((float)Math.Cos(a) * fr, fy, (float)Math.Sin(a) * fr);
                p = new Vector3(l.X, l.Y, l.Z) + d * (l.W * 0.82f);
                for (int o = 0; o < lobe.Length; o++)
                    if (o != li && Vector3.Distance(p, new Vector3(lobe[o].X, lobe[o].Y, lobe[o].Z)) < lobe[o].W * 0.52f) return false;
                return p.Y > r * 0.08f;
            }
            for (int li = 0; li < lobe.Length; li++)
            {
                int n = li == 0 ? (flowers.HasValue ? 12 : 15) : flowers.HasValue ? 8 : 9;
                float shade = rnd.Range(0.88f, 1.08f);   // múi này sáng, múi kia tối
                for (int k = 0; k < n; k++)
                {
                    if (!Skin(li, k, n, 0.3f, out Vector3 p, out Vector3 d)) continue;
                    Vector3 face = Vector3.Normalize(d + rnd.InSphere() * 0.35f + new Vector3(0f, 0.15f, 0f));
                    Frame(face, rnd.Range(0f, 6.28f), out Vector3 right, out Vector3 up);
                    float h = size * 0.5f * (0.82f + 0.42f * lobe[li].W / r) * rnd.Range(0.9f, 1.14f);
                    bool leafy = azalea && (k + li) % 4 == 3;   // xen vài chùm lá cho đỡ kín hoa
                    Vector4 col = azalea && !leafy ? LeafCell.Tint(rnd.Range(0.9f, 1.05f)) : Pal.Vary(Pal.Lerp(lo, hi, rnd.Next()), tone * 0.6f + rnd.Range(-0.5f, 0.5f), 0.03f, 0.1f);
                    float high = Smooth(0.1f, 0.95f, p.Y / r) * 0.55f + Smooth(-0.3f, 0.8f, d.Y) * 0.45f;
                    Leafage.Puff(m, p, right * h, up * h, leafy ? LeafCell.Small : cell, Pal.Mul(col, shade * Lerp(0.5f, 1.08f, high)),
                                 Vector3.Lerp(new Vector3(lobe[li].X, lobe[li].Y, lobe[li].Z), c, 0.35f) - new Vector3(0f, r * 0.2f, 0f), 0.25f + 0.5f * Math.Max(0f, d.Y), 0.32f);
                }
            }
            if (flowers.HasValue)
            {
                Vector4 f = flowers.Value;
                for (int li = 0; li < lobe.Length; li++)
                {
                    int n = li == 0 ? 6 : 4;
                    for (int k = 0; k < n; k++)
                    {
                        if (!Skin(li, k, n, 0.25f, out Vector3 p, out Vector3 d) || d.Y < -0.1f) continue;
                        p += d * (lobe[li].W * 0.24f);
                        float hr = r * rnd.Range(0.22f, 0.31f);
                        // màu cẩm tú cầu loang trong cùng 1 bụi: xanh ↔ tím ↔ hồng
                        Vector4 col = Pal.Vary(f, rnd.Range(-1f, 1f), 0.05f, 0.1f);
                        col = Pal.Mul(new Vector4(col.X, col.Y, col.Z, 0f), Lerp(0.8f, 1.06f, Smooth(0.2f, 1f, p.Y / r)));
                        Leafage.Dome(m, p, Vector3.Normalize(d + new Vector3(0f, 0.25f, 0f)), hr, hr * 0.62f, LeafCell.Hydrangea, col, 0.55f, rnd.Range(0f, 6f));
                    }
                }
            }
            return m;
        }

        /// <summary>Cây xa (rừng ngoài rào): thân mảnh + lõi tán sẫm + thẻ lá to phủ ngoài — nhìn xa vẫn ra tán lá thật, ít tam giác.</summary>
        public static MeshData Distant(TreeKind kind, int seed, float scale)
        {
            var m = new MeshData("Far_" + kind);
            var rnd = new SceneryRng(seed * 13 + 1);
            float h = (kind == TreeKind.Pine ? 5.2f : 4.4f) * scale * rnd.Range(0.85f, 1.2f);
            // thân: gốc loe chôn xuống đất, càng sát đất càng sẫm và xanh rêu (cây sát rào nhìn khá gần)
            Vector4 bark = kind == TreeKind.Birch ? Pal.Hex("#CBC7BC") : kind == TreeKind.Cherry ? Pal.Hex("#4E3B34") : Pal.Hex("#5E4F41"), foot = kind == TreeKind.Birch ? Pal.Hex("#57504A") : Pal.Hex("#3F3D28");
            Shapes.Tube(m, SceneryMat.Solid, new[] { new Vector3(0f, -0.08f, 0f), new Vector3(0f, 0.2f * scale, 0f), new Vector3(0f, h * 0.55f, 0f) }, new[] { 0.225f * scale, 0.14f * scale, 0.065f * scale }, kind == TreeKind.Pine ? 5 : 6,
                        (p, q) => Pal.WithA(Pal.Lerp(foot, bark, p.Y < 0.01f ? 0f : 1f), 0f), capEnd: false, extra: new Vector4(0.03f, 0f, kind == TreeKind.Birch ? BirchBark : 0.95f, 0.05f));
            if (kind == TreeKind.Pine)
            {
                // 23/12: ở cảnh đi dạo nhìn ngang tầm mắt, trước thấy trơ thân như cột nhiều tầng. Tầng càng lên cao càng ngắn thì càng sát nhau, cành rủ trùm lên
                // tầng dưới; lõi nón xanh sẫm che nốt kẽ hở.
                Shapes.Tube(m, SceneryMat.Solid, new[] { new Vector3(0f, h * 0.15f, 0f), new Vector3(0f, h * 0.22f, 0f), new Vector3(0f, h * 0.86f, 0f) }, new[] { 0.2f * scale, 0.46f * scale, 0.04f * scale }, 5,
                            Shapes.Flat(Pal.Hex("#2F4427")), capEnd: false, extra: new Vector4(0f, 0f, 0f, 0.5f));
                float y0 = h * 0.24f, y1 = h * 0.93f, y = y0;
                for (int i = 0; i < 11 && y < y1; i++)
                {
                    float t = (y - y0) / (y1 - y0), L = Lerp(1.5f, 0.34f, (float)Math.Pow(t, 0.92)) * scale;
                    int count = t < 0.3f ? 5 : 4;
                    for (int b = 0; b < count; b++)
                    {
                        float a = i * 0.8f + (b + rnd.Range(-0.15f, 0.15f)) * 2f * Pi / count, l = L * rnd.Range(0.85f, 1.12f), k = rnd.Range(0.85f, 1.15f) * Lerp(1.15f, 1.6f, t);
                        var o = new Vector3((float)Math.Cos(a), 0f, (float)Math.Sin(a));
                        var path = new[] { new Vector3(0f, y, 0f), new Vector3(0f, y - l * 0.16f, 0f) + o * (l * 0.55f), new Vector3(0f, y - l * 0.5f, 0f) + o * (l * 0.98f) };
                        Leafage.Ribbon(m, path, new Vector3(-o.Z, 0f, o.X), l * 1.5f, LeafCell.Pine, LeafCell.Tint(0.6f * k), LeafCell.Tint(k, k, 0.9f * k), 0.1f, 0.4f, Vector3.Normalize(o + new Vector3(0f, 1.2f, 0f)));
                    }
                    y += L * 0.41f;
                }
                Leafage.Ribbon(m, new[] { new Vector3(0f, h * 0.8f, 0f), new Vector3(0f, h * 1.02f, 0f) }, Vector3.UnitX, 0.6f * scale, LeafCell.Pine, LeafCell.Tint(1.2f), LeafCell.Tint(1.7f), 0.3f, 0.5f, Vector3.UnitY);
                return m;
            }
            bool birch = kind == TreeKind.Birch, cherry = kind == TreeKind.Cherry;   // 23/12: thêm anh đào xa (đốm hồng lác đác trên đồi)
            Vector4 leaf = birch ? LeafCell.Tint(1.6f, 1.25f, 1.0f) : cherry ? LeafCell.Tint(1.02f) : LeafCell.Tint(1.3f, 1.22f, 1.05f);
            leaf = Pal.Vary(leaf, rnd.Range(-1f, 1f), cherry ? 0.02f : 0.05f, cherry ? 0.06f : 0.14f);
            Vector4 dark = birch ? Pal.Hex("#3B4F22") : cherry ? Pal.Hex("#A9677F") : Pal.Hex("#2A4020");
            var c = new Vector3(0f, h * 0.68f, 0f);
            float rx = (birch ? 0.95f : 1.4f) * scale, ry = h * (cherry ? 0.27f : 0.32f);
            var off = new Vector3(seed * 0.7f);
            Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(c), new Vector3(rx * 0.8f, ry * 0.85f, rx * 0.8f), 1, d => 0.8f + 0.4f * Noise3.Value(d * 2f + off),
                       (p, n) => Pal.WithA(Pal.Mul(dark, 0.75f + 0.35f * Math.Max(0f, n.Y)), 0.1f), smooth: true);
            const int cards = 26;
            for (int k = 0; k < cards; k++)
            {
                float fy = 1f - (k + 0.5f) / cards * 1.7f, fr = (float)Math.Sqrt(Math.Max(0f, 1f - fy * fy)), a = k * Golden + rnd.Range(-0.3f, 0.3f);
                var d = new Vector3((float)Math.Cos(a) * fr, fy, (float)Math.Sin(a) * fr);
                float bump = 0.78f + 0.42f * Noise3.Value(d * 1.9f + off);
                Vector3 p = c + new Vector3(d.X * rx, d.Y * ry, d.Z * rx) * bump;
                Frame(Vector3.Normalize(d + rnd.InSphere() * 0.45f + new Vector3(0f, 0.2f, 0f)), rnd.Range(0f, 6.28f), out Vector3 right, out Vector3 up);
                float s2 = rx * rnd.Range(0.5f, 0.66f);
                Leafage.Puff(m, p, right * s2, up * s2, birch ? LeafCell.Small : cherry ? LeafCell.Cherry : LeafCell.Oak, Pal.Mul(Pal.Vary(leaf, rnd.Range(-1f, 1f), cherry ? 0.01f : 0.03f, 0.1f), Lerp(0.55f, 1.05f, Smooth(-0.7f, 0.7f, d.Y))), c, 0.35f, 0.28f);
            }
            return m;
        }

        // ------------------------------------------------------------------ tiện ích

        private static PaintFn BarkPaint(TreeKind kind, Spec s, int seed)
        {
            if (kind == TreeKind.Birch)   // bạch dương: trắng ngà, vệt đen ngang, gốc nứt sẫm
                return (p, n) =>
                {
                    float band = Noise3.Value(new Vector3(p.X * 3f, p.Y * 34f, seed * 1.3f));
                    float mark = Smooth(0.66f, 0.78f, band) * Smooth(0.4f, 0.65f, Noise3.Value(new Vector3((float)Math.Cos(p.X * 6.28f) * 2f, p.Y * 9f, seed)));
                    Vector4 c = Pal.Lerp(s.Bark0, s.Bark1, Noise3.Value(new Vector3(p.X * 5f, p.Y * 9f, seed + 3)));
                    c = Pal.Lerp(c, Pal.Hex("#4A423A"), 0.75f * (1f - Smooth(0f, 0.09f, p.Y)));
                    return Pal.WithA(Pal.Lerp(c, Pal.Hex("#2E2A26"), mark * 0.85f), 0f);
                };
            return (p, n) =>
            {
                float v = Noise3.Value(new Vector3((float)Math.Cos(p.X * 6.28f) * 1.6f, p.Y * 5f, seed * 0.7f + (float)Math.Sin(p.X * 6.28f) * 1.6f));
                Vector4 c = Pal.Lerp(s.Bark0, s.Bark1, v);
                float moss = Smooth(0.45f, 0.8f, Noise3.Value(new Vector3((float)Math.Cos(p.X * 6.28f) * 1.3f, p.Y * 5f, seed + 9f + (float)Math.Sin(p.X * 6.28f)))) * (1f - Smooth(0.05f, 0.55f, p.Y));
                return Pal.WithA(Pal.Lerp(c, Pal.Hex("#5C6B33"), 0.6f * moss), 0f);   // rêu ở gốc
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
