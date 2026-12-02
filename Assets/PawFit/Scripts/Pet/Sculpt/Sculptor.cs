using System;
using System.Collections.Generic;
using System.Numerics;

namespace PawFit.Pet
{
    /// <summary>Vật liệu bề mặt 1 điểm da (shader CreatureSkin đọc từ vertex): màu, phát sáng, bóng, ánh kim, lông tơ ở viền.</summary>
    public struct Surf
    {
        public Vector3 Color;
        public float Glow, Gloss, Metal, Fuzz;

        public Surf(Vector3 color, float gloss = 0.12f, float fuzz = 1f, float metal = 0f, float glow = 0f)
        {
            Color = color;
            Gloss = gloss;
            Fuzz = fuzz;
            Metal = metal;
            Glow = glow;
        }

        public static Surf Lerp(Surf a, Surf b, float t)
        {
            t = t < 0f ? 0f : t > 1f ? 1f : t;
            return new Surf
            {
                Color = Vector3.Lerp(a.Color, b.Color, t), Glow = a.Glow + (b.Glow - a.Glow) * t, Gloss = a.Gloss + (b.Gloss - a.Gloss) * t,
                Metal = a.Metal + (b.Metal - a.Metal) * t, Fuzz = a.Fuzz + (b.Fuzz - a.Fuzz) * t,
            };
        }
    }

    /// <summary>Tô màu 1 vùng da tại điểm p (toạ độ model, m) có pháp tuyến n: hoa văn (vằn, đốm, vảy...) tính bằng toán theo vị trí.</summary>
    public delegate Surf RegionPaint(Vector3 p, Vector3 n);

    public enum BlobShape : byte { Ellipsoid = 0, Cone = 1 }

    /// <summary>
    /// 1 khối "đất nặn" của thân thú: elip hoặc nón bo tròn 2 đầu (viên thuốc 2 bán kính). Các khối hòa mềm vào nhau (smooth union) thành
    /// 1 lớp da liền mạch; khối Subtract khoét bớt (hốc miệng, hốc mắt). Mỗi khối thuộc 1 xương (da bám xương đó) + 1 vùng màu.
    /// </summary>
    public sealed class Blob
    {
        public BlobShape Shape;

        /// <summary>Elip: A = tâm; nón: A → B (bán kính RA → RB).</summary>
        public Vector3 A, B;

        public Vector3 Radii = new Vector3(0.1f);
        public Quaternion Rot = Quaternion.Identity;
        public float RA, RB;

        /// <summary>Bán kính hòa mềm với các khối đã có (m): lớn = chỗ nối tròn trịa như đất nặn, nhỏ = nét gọn.</summary>
        public float Blend = 0.03f;

        public int Bone, Region;
        public bool Subtract;

        /// <summary>Tên bộ phận (vd "body_rear", "chest", "leg_fl_shin", "tail_2_seg") để giáp / hiệu ứng tìm đúng mặt da; null = không cần tên.</summary>
        public string Name;

        /// <summary>
        /// Nón ép dẹt (tai, vây, cánh, lông vũ, nanh, móng): ép bề dày theo trục SquashAxis (vuông góc trục nón) còn Squash lần
        /// (1 = tròn, 0,3 = dẹt như lá). Elip không cần (đã có 3 bán kính riêng).
        /// </summary>
        public Vector3 SquashAxis = Vector3.UnitZ;
        public float Squash = 1f;

        // ---- tính sẵn
        internal Quaternion Inv;
        internal Vector3 Ba;
        internal float L2, Rr, A2, Il2;
        internal Vector3 Min, Max;

        internal void Prepare()
        {
            if (Shape == BlobShape.Ellipsoid)
            {
                Inv = Quaternion.Inverse(Rot);
                float r = Math.Max(Radii.X, Math.Max(Radii.Y, Radii.Z)) + Blend;
                Min = A - new Vector3(r);
                Max = A + new Vector3(r);
            }
            else
            {
                if (Squash < 0.999f)   // trục ép vuông góc trục nón
                {
                    Vector3 ax = Vector3.Normalize(B - A);
                    Vector3 u = SquashAxis - ax * Vector3.Dot(SquashAxis, ax);
                    SquashAxis = u.LengthSquared() > 1e-8f ? Vector3.Normalize(u) : Vector3.Normalize(Vector3.Cross(ax, Math.Abs(ax.Y) < 0.9f ? Vector3.UnitY : Vector3.UnitX));
                    Squash = Math.Max(0.05f, Squash);
                }
                Ba = B - A;
                L2 = Math.Max(1e-10f, Vector3.Dot(Ba, Ba));
                Rr = RA - RB;
                A2 = L2 - Rr * Rr;
                Il2 = 1f / L2;
                float ra = RA + Blend, rb = RB + Blend;
                Min = Vector3.Min(A - new Vector3(ra), B - new Vector3(rb));
                Max = Vector3.Max(A + new Vector3(ra), B + new Vector3(rb));
            }
        }

        /// <summary>Khoảng cách có dấu (âm = bên trong) — elip là xấp xỉ (đủ cho dựng mặt), nón bo tròn là chính xác.</summary>
        internal float Distance(Vector3 p)
        {
            if (Shape == BlobShape.Ellipsoid)
            {
                Vector3 q = Vector3.Transform(p - A, Inv);
                Vector3 r = Radii;
                float k0 = new Vector3(q.X / r.X, q.Y / r.Y, q.Z / r.Z).Length();
                float k1 = new Vector3(q.X / (r.X * r.X), q.Y / (r.Y * r.Y), q.Z / (r.Z * r.Z)).Length();
                return k1 > 1e-9f ? k0 * (k0 - 1f) / k1 : -Math.Min(r.X, Math.Min(r.Y, r.Z));
            }
            // nón bo tròn (Inigo Quilez, sdRoundCone); ép dẹt = kéo giãn không gian theo trục ép rồi nhân lại hệ số
            Vector3 pa = p - A;
            float scale = 1f;
            if (Squash < 0.999f)
            {
                pa += SquashAxis * (Vector3.Dot(pa, SquashAxis) * (1f / Squash - 1f));
                scale = Squash;
            }
            float y = Vector3.Dot(pa, Ba);
            float z = y - L2;
            Vector3 w = pa * L2 - Ba * y;
            float x2 = Vector3.Dot(w, w);
            float y2 = y * y * L2;
            float z2 = z * z * L2;
            float k = Math.Sign(Rr) * Rr * Rr * x2;
            if (Math.Sign(z) * A2 * z2 > k) return ((float)Math.Sqrt(x2 + z2) * Il2 - RB) * scale;
            if (Math.Sign(y) * A2 * y2 < k) return ((float)Math.Sqrt(x2 + y2) * Il2 - RA) * scale;
            return (((float)Math.Sqrt(Math.Max(0f, x2 * A2 * Il2)) + y * Rr) * Il2 - RA) * scale;
        }
    }

    /// <summary>1 xương: tên chuẩn (SpeciesBones), xương cha (−1 = gốc), vị trí lúc đứng yên trong toạ độ model.</summary>
    public sealed class SculptBone
    {
        public string Name;
        public int Parent = -1;
        public Vector3 Pos;
    }

    /// <summary>1 con mắt (khối cứng gắn xương đầu, vẽ bằng shader mắt): tâm, hướng nhìn, bán kính, màu mống mắt, cỡ đồng tử.</summary>
    public sealed class SculptEye
    {
        public int Bone;
        public Vector3 Center, Forward, Up = Vector3.UnitY;
        public float Radius;
        public PetColor Iris;

        /// <summary>Đồng tử (theo nửa bề ngang mắt): tròn ~0,2 × 0,27; mắt mèo / rắn: khe dọc 0,08 × 0,42.</summary>
        public float PupilX = 0.2f, PupilY = 0.27f;

        /// <summary>+1 mắt phải, −1 mắt trái (đốm sáng đối xứng).</summary>
        public int Side = 1;

        /// <summary>Mắt phát sáng (bóng tối, ánh sáng): nhân vào màu mống mắt.</summary>
        public float Glow;
    }

    /// <summary>
    /// Bản dựng thân thú da liền (Phase 20): xương + các khối đất nặn + vùng màu + mắt. Sculptor biến bản dựng thành 1 lưới da liền mạch
    /// có trọng số bám xương (SkinnedMeshRenderer trong Unity), màu từng đỉnh, vật liệu từng đỉnh. C# thuần: Unity, máy chủ / công cụ đều dựng được,
    /// ảnh xem trước (Tools/SpeciesPreview + Blender) giống hệt trong game.
    /// </summary>
    public sealed class SculptSpec
    {
        public string Name;
        public readonly List<SculptBone> Bones = new List<SculptBone>();
        public readonly List<Blob> Blobs = new List<Blob>();
        public readonly List<RegionPaint> Regions = new List<RegionPaint>();
        public readonly List<SculptEye> Eyes = new List<SculptEye>();

        /// <summary>Cỡ ô lưới dựng mặt (m): nhỏ = mịn hơn, nhiều đỉnh hơn.</summary>
        public float Cell = 0.0125f;

        /// <summary>Độ rộng chuyển trọng số da giữa 2 khối / 2 xương (m) và độ rộng chuyển màu giữa 2 vùng.</summary>
        public float WeightWidth = 0.045f, ColorWidth = 0.018f;

        /// <summary>Tỉ lệ cả con trong game (loài × gene cỡ × giai đoạn) — lưới dựng ở cỡ gốc, Unity phóng to cả gốc.</summary>
        public float Scale = 1f;

        /// <summary>Độ cao đỉnh đầu (m, cỡ gốc): đặt bong bóng / chữ trên đầu.</summary>
        public float HeadTopY;

        /// <summary>Tâm sọ (toạ độ model) + bán kính sọ (m): gắn mũ / nơ / phụ kiện vừa đầu.</summary>
        public Vector3 HeadCenter;
        public float HeadRadius = 0.12f;

        public int BoneIndex(string name)
        {
            for (int i = 0; i < Bones.Count; i++)
                if (Bones[i].Name == name) return i;
            return -1;
        }

        public int AddBone(string name, string parent, Vector3 pos)
        {
            int i = BoneIndex(name);
            if (i >= 0) return i;
            Bones.Add(new SculptBone { Name = name, Parent = parent != null ? BoneIndex(parent) : -1, Pos = pos });
            return Bones.Count - 1;
        }

        public int AddRegion(RegionPaint paint)
        {
            Regions.Add(paint);
            return Regions.Count - 1;
        }

        public Blob Ellipsoid(string bone, int region, Vector3 center, Vector3 radii, float blend, Quaternion? rot = null, bool subtract = false)
        {
            var b = new Blob
            {
                Shape = BlobShape.Ellipsoid, A = center, Radii = Vector3.Max(radii, new Vector3(0.002f)), Rot = rot ?? Quaternion.Identity, Blend = Math.Max(0.001f, blend),
                Bone = Math.Max(0, BoneIndex(bone)), Region = region, Subtract = subtract,
            };
            Blobs.Add(b);
            return b;
        }

        /// <summary>Nón ép dẹt theo `flatAxis` còn `squash` lần bề dày (tai, vây, cánh, lông vũ).</summary>
        public Blob Flat(string bone, int region, Vector3 a, Vector3 b, float ra, float rb, float blend, Vector3 flatAxis, float squash, bool subtract = false)
        {
            Blob x = Cone(bone, region, a, b, ra, rb, blend, subtract);
            x.SquashAxis = flatAxis;
            x.Squash = squash;
            return x;
        }

        public Blob Cone(string bone, int region, Vector3 a, Vector3 b, float ra, float rb, float blend, bool subtract = false)
        {
            if (Vector3.DistanceSquared(a, b) < 1e-8f) b = a + new Vector3(0f, 1e-4f, 0f);
            var x = new Blob
            {
                Shape = BlobShape.Cone, A = a, B = b, RA = Math.Max(0.002f, ra), RB = Math.Max(0.002f, rb), Blend = Math.Max(0.001f, blend),
                Bone = Math.Max(0, BoneIndex(bone)), Region = region, Subtract = subtract,
            };
            Blobs.Add(x);
            return x;
        }
    }

    /// <summary>Lưới da đã dựng: đỉnh (toạ độ model), pháp tuyến, màu + phát sáng, vật liệu (bóng, ánh kim, lông tơ, nhiễu bẩn), 4 xương / đỉnh.</summary>
    public sealed class SculptMesh
    {
        public SculptSpec Spec;
        public Vector3[] Positions, Normals;

        /// <summary>RGB = màu, A = độ phát sáng (0..1).</summary>
        public Vector4[] Colors;

        /// <summary>X = bóng, Y = ánh kim, Z = lông tơ ở viền, W = nhiễu cố định (vết bẩn không trôi khi cử động).</summary>
        public Vector4[] Surface;

        public int[] Triangles;

        /// <summary>4 xương mỗi đỉnh (chỉ số trong Spec.Bones) + trọng số (tổng = 1).</summary>
        public int[] BoneIndex;
        public float[] BoneWeight;

        public int VertexCount => Positions.Length;
        public int TriangleCount => Triangles.Length / 3;
    }

    /// <summary>
    /// Dựng lưới da liền mạch từ <see cref="SculptSpec"/> (C# thuần): trường khoảng cách có dấu (các khối hòa mềm) → Surface Nets trên lưới ô
    /// (chỉ tính các khối gần ô đang xét nên nhanh) → kéo đỉnh về đúng mặt + pháp tuyến mượt theo độ dốc trường → trọng số bám xương + màu
    /// theo độ gần các khối. ~6–12 nghìn tam giác / con, dựng 1 lần khi bé lớn / đổi dạng.
    /// </summary>
    public static class Sculptor
    {
        private const int Brick = 6;

        /// <summary>Khoảng cách có dấu tới thân (dùng cả mọi khối) — đặt mắt, sừng sát mặt da, test.</summary>
        public static float Distance(SculptSpec spec, Vector3 p)
        {
            foreach (Blob b in spec.Blobs) b.Prepare();
            return Eval(spec.Blobs, AllIndices(spec.Blobs.Count), p);
        }

        /// <summary>Điểm trên mặt da khi đi từ `from` (bên trong) theo hướng `dir` (tìm bằng chia đôi).</summary>
        public static Vector3 SurfacePoint(SculptSpec spec, Vector3 from, Vector3 dir, float maxDist = 0.6f)
        {
            foreach (Blob b in spec.Blobs) b.Prepare();
            int[] all = AllIndices(spec.Blobs.Count);
            dir = Vector3.Normalize(dir);
            float lo = 0f, hi = maxDist;
            if (Eval(spec.Blobs, all, from) > 0f) return from;
            for (int i = 0; i < 40; i++)
            {
                float mid = (lo + hi) * 0.5f;
                if (Eval(spec.Blobs, all, from + dir * mid) < 0f) lo = mid;
                else hi = mid;
            }
            return from + dir * ((lo + hi) * 0.5f);
        }

        private static int[] AllIndices(int n)
        {
            var a = new int[n];
            for (int i = 0; i < n; i++) a[i] = i;
            return a;
        }

        private static float SMin(float a, float b, float k)
        {
            float h = Math.Max(k - Math.Abs(a - b), 0f) / k;
            return Math.Min(a, b) - h * h * k * 0.25f;
        }

        private static float Eval(List<Blob> blobs, int[] idx, Vector3 p)
        {
            float d = 1e5f;
            bool any = false;
            for (int n = 0; n < idx.Length; n++)
            {
                Blob b = blobs[idx[n]];
                if (b.Subtract) continue;
                float di = b.Distance(p);
                d = any ? SMin(d, di, b.Blend) : di;
                any = true;
            }
            for (int n = 0; n < idx.Length; n++)
            {
                Blob b = blobs[idx[n]];
                if (!b.Subtract) continue;
                d = -SMin(-d, b.Distance(p), b.Blend);   // khoét: smooth max(d, -di)
            }
            return d;
        }

        public static SculptMesh Build(SculptSpec spec)
        {
            if (spec == null) throw new ArgumentNullException(nameof(spec));
            if (spec.Blobs.Count == 0) throw new InvalidOperationException("Bản dựng thân không có khối nào");
            List<Blob> blobs = spec.Blobs;
            foreach (Blob b in blobs) b.Prepare();
            float h = Math.Max(0.003f, spec.Cell);

            // ---- khung lưới
            Vector3 lo = new Vector3(float.MaxValue), hi = new Vector3(float.MinValue);
            foreach (Blob b in blobs)
            {
                if (b.Subtract) continue;
                lo = Vector3.Min(lo, b.Min);
                hi = Vector3.Max(hi, b.Max);
            }
            lo -= new Vector3(h * 2f);
            hi += new Vector3(h * 2f);
            int nx = (int)Math.Ceiling((hi.X - lo.X) / h) + 1, ny = (int)Math.Ceiling((hi.Y - lo.Y) / h) + 1, nz = (int)Math.Ceiling((hi.Z - lo.Z) / h) + 1;
            nx = Math.Min(nx, 400);
            ny = Math.Min(ny, 400);
            nz = Math.Min(nz, 400);
            int bx = (nx + Brick - 1) / Brick, by = (ny + Brick - 1) / Brick, bz = (nz + Brick - 1) / Brick;

            // ---- mỗi khối gạch Brick³ ô: danh sách khối ở gần (chỉ những khối này ảnh hưởng tới dấu của trường gần mặt da)
            var candidates = new int[bx * by * bz][];
            float band = h * 2.5f;
            var tmp = new List<int>();
            for (int k = 0; k < bz; k++)
                for (int j = 0; j < by; j++)
                    for (int i = 0; i < bx; i++)
                    {
                        Vector3 cmin = lo + new Vector3(i, j, k) * (Brick * h) - new Vector3(band);
                        Vector3 cmax = lo + new Vector3(i + 1, j + 1, k + 1) * (Brick * h) + new Vector3(band);
                        tmp.Clear();
                        for (int n = 0; n < blobs.Count; n++)
                        {
                            Blob b = blobs[n];
                            if (b.Max.X < cmin.X || b.Min.X > cmax.X || b.Max.Y < cmin.Y || b.Min.Y > cmax.Y || b.Max.Z < cmin.Z || b.Min.Z > cmax.Z) continue;
                            tmp.Add(n);
                        }
                        bool hasPositive = false;
                        foreach (int n in tmp)
                            if (!blobs[n].Subtract) { hasPositive = true; break; }
                        candidates[(k * by + j) * bx + i] = hasPositive ? tmp.ToArray() : null;
                    }

            int[] CandAt(Vector3 p)
            {
                int i = Clamp((int)((p.X - lo.X) / (h * Brick)), 0, bx - 1);
                int j = Clamp((int)((p.Y - lo.Y) / (h * Brick)), 0, by - 1);
                int k = Clamp((int)((p.Z - lo.Z) / (h * Brick)), 0, bz - 1);
                return candidates[(k * by + j) * bx + i];
            }

            float F(Vector3 p)
            {
                int[] c = CandAt(p);
                return c == null ? 1e3f : Eval(blobs, c, p);
            }

            // ---- giá trị trường ở góc ô
            var sdf = new float[nx * ny * nz];
            for (int z = 0; z < nz; z++)
                for (int y = 0; y < ny; y++)
                    for (int x = 0; x < nx; x++)
                        sdf[(z * ny + y) * nx + x] = F(lo + new Vector3(x, y, z) * h);

            // ---- Surface Nets: 1 đỉnh mỗi ô có mặt da đi qua (trung bình các điểm cắt trên 12 cạnh ô)
            var cellVert = new int[(nx - 1) * (ny - 1) * (nz - 1)];
            for (int i = 0; i < cellVert.Length; i++) cellVert[i] = -1;
            var pos = new List<Vector3>();
            int[,] edges = { { 0, 1 }, { 2, 3 }, { 4, 5 }, { 6, 7 }, { 0, 2 }, { 1, 3 }, { 4, 6 }, { 5, 7 }, { 0, 4 }, { 1, 5 }, { 2, 6 }, { 3, 7 } };
            var cv = new float[8];
            for (int z = 0; z < nz - 1; z++)
                for (int y = 0; y < ny - 1; y++)
                    for (int x = 0; x < nx - 1; x++)
                    {
                        int mask = 0;
                        for (int c = 0; c < 8; c++)
                        {
                            float v = sdf[((z + (c >> 2)) * ny + y + ((c >> 1) & 1)) * nx + x + (c & 1)];
                            cv[c] = v;
                            if (v < 0f) mask |= 1 << c;
                        }
                        if (mask == 0 || mask == 255) continue;
                        Vector3 sum = Vector3.Zero;
                        int cnt = 0;
                        for (int e = 0; e < 12; e++)
                        {
                            int a = edges[e, 0], b = edges[e, 1];
                            bool ia = (mask & (1 << a)) != 0, ib = (mask & (1 << b)) != 0;
                            if (ia == ib) continue;
                            float t = cv[a] / (cv[a] - cv[b]);
                            Vector3 pa = new Vector3(a & 1, (a >> 1) & 1, a >> 2), pb = new Vector3(b & 1, (b >> 1) & 1, b >> 2);
                            sum += pa + (pb - pa) * t;
                            cnt++;
                        }
                        cellVert[(z * (ny - 1) + y) * (nx - 1) + x] = pos.Count;
                        pos.Add(lo + (new Vector3(x, y, z) + sum / Math.Max(1, cnt)) * h);
                    }

            // ---- mặt: mỗi cạnh lưới đổi dấu = 1 tứ giác nối 4 ô quanh cạnh
            var tris = new List<int>();
            int CellIdx(int x, int y, int z) => (z * (ny - 1) + y) * (nx - 1) + x;
            for (int z = 0; z < nz; z++)
                for (int y = 0; y < ny; y++)
                    for (int x = 0; x < nx; x++)
                    {
                        float v0 = sdf[(z * ny + y) * nx + x];
                        bool in0 = v0 < 0f;
                        // cạnh theo X: 4 ô (x, y-1..y, z-1..z)
                        if (x < nx - 1 && y > 0 && z > 0 && y < ny - 1 && z < nz - 1 && in0 != (sdf[(z * ny + y) * nx + x + 1] < 0f))
                            Quad(tris, cellVert[CellIdx(x, y - 1, z - 1)], cellVert[CellIdx(x, y, z - 1)], cellVert[CellIdx(x, y, z)], cellVert[CellIdx(x, y - 1, z)], in0);
                        if (y < ny - 1 && x > 0 && z > 0 && x < nx - 1 && z < nz - 1 && in0 != (sdf[(z * ny + y + 1) * nx + x] < 0f))
                            Quad(tris, cellVert[CellIdx(x - 1, y, z - 1)], cellVert[CellIdx(x - 1, y, z)], cellVert[CellIdx(x, y, z)], cellVert[CellIdx(x, y, z - 1)], in0);
                        if (z < nz - 1 && x > 0 && y > 0 && x < nx - 1 && y < ny - 1 && in0 != (sdf[((z + 1) * ny + y) * nx + x] < 0f))
                            Quad(tris, cellVert[CellIdx(x - 1, y - 1, z)], cellVert[CellIdx(x, y - 1, z)], cellVert[CellIdx(x, y, z)], cellVert[CellIdx(x - 1, y, z)], in0);
                    }

            // ---- kéo đỉnh về đúng mặt da + pháp tuyến theo độ dốc trường
            int nv = pos.Count;
            var P = pos.ToArray();
            var N = new Vector3[nv];
            float eps = h * 0.3f;
            Vector3 Grad(Vector3 p) => new Vector3(F(p + new Vector3(eps, 0, 0)) - F(p - new Vector3(eps, 0, 0)),
                                                   F(p + new Vector3(0, eps, 0)) - F(p - new Vector3(0, eps, 0)),
                                                   F(p + new Vector3(0, 0, eps)) - F(p - new Vector3(0, 0, eps))) / (2f * eps);
            for (int i = 0; i < nv; i++)
            {
                Vector3 p = P[i];
                for (int it = 0; it < 2; it++)
                {
                    Vector3 g = Grad(p);
                    float gl = g.LengthSquared();
                    if (gl < 1e-8f) break;
                    Vector3 step = g * (F(p) / gl);
                    if (step.Length() > h) step = Vector3.Normalize(step) * h;   // không kéo quá 1 ô (tránh đỉnh nhảy sang mặt khác)
                    p -= step;
                }
                P[i] = p;
                Vector3 n = Grad(p);
                N[i] = n.LengthSquared() > 1e-10f ? Vector3.Normalize(n) : Vector3.UnitY;
            }

            // ---- chiều tam giác: tích có hướng (b-a)×(c-a) cùng chiều pháp tuyến ra ngoài (Unity coi là mặt trước)
            for (int t = 0; t < tris.Count; t += 3)
            {
                Vector3 a = P[tris[t]], b = P[tris[t + 1]], c = P[tris[t + 2]];
                Vector3 face = Vector3.Cross(b - a, c - a);
                if (Vector3.Dot(face, N[tris[t]] + N[tris[t + 1]] + N[tris[t + 2]]) < 0f)
                {
                    int s = tris[t + 1];
                    tris[t + 1] = tris[t + 2];
                    tris[t + 2] = s;
                }
            }

            // ---- trọng số bám xương + màu theo độ gần các khối
            var mesh = new SculptMesh
            {
                Spec = spec, Positions = P, Normals = N, Triangles = tris.ToArray(), Colors = new Vector4[nv], Surface = new Vector4[nv],
                BoneIndex = new int[nv * 4], BoneWeight = new float[nv * 4],
            };
            int nb = Math.Max(1, spec.Bones.Count), nr = Math.Max(1, spec.Regions.Count);
            var boneW = new float[nb];
            var regionW = new float[nr];
            var dist = new float[blobs.Count];
            for (int i = 0; i < nv; i++)
            {
                Vector3 p = P[i];
                int[] cand = CandAt(p) ?? AllIndices(blobs.Count);
                float dmin = float.MaxValue, rmin = float.MaxValue;
                foreach (int n in cand)
                {
                    float d = blobs[n].Distance(p);
                    dist[n] = d;
                    if (!blobs[n].Subtract) dmin = Math.Min(dmin, d);
                    rmin = Math.Min(rmin, blobs[n].Subtract ? Math.Abs(d) : d);
                }
                Array.Clear(boneW, 0, nb);
                Array.Clear(regionW, 0, nr);
                foreach (int n in cand)
                {
                    Blob b = blobs[n];
                    if (!b.Subtract)
                    {
                        float ww = Math.Max(spec.WeightWidth, b.Blend * 0.8f);
                        float t = (dist[n] - dmin) / ww;
                        if (t < 1f) boneW[Math.Min(nb - 1, b.Bone)] += (1f - t) * (1f - t);
                    }
                    float cw = Math.Max(spec.ColorWidth, b.Blend * 0.35f);
                    float dr = b.Subtract ? Math.Abs(dist[n]) : dist[n];
                    float tr = (dr - rmin) / cw;
                    if (tr < 1f) regionW[Math.Min(nr - 1, b.Region)] += (1f - tr) * (1f - tr);
                }
                TopFour(boneW, mesh.BoneIndex, mesh.BoneWeight, i * 4);
                // màu = trộn các vùng theo trọng số
                Surf acc = default;
                float wsum = 0f;
                for (int r = 0; r < nr; r++)
                {
                    float w = regionW[r];
                    if (w < 0.01f || r >= spec.Regions.Count || spec.Regions[r] == null) continue;
                    Surf s = spec.Regions[r](p, N[i]);
                    acc.Color += s.Color * w;
                    acc.Glow += s.Glow * w;
                    acc.Gloss += s.Gloss * w;
                    acc.Metal += s.Metal * w;
                    acc.Fuzz += s.Fuzz * w;
                    wsum += w;
                }
                if (wsum < 1e-6f) acc = new Surf(new Vector3(0.8f, 0.6f, 0.4f));
                else
                {
                    acc.Color /= wsum;
                    acc.Glow /= wsum;
                    acc.Gloss /= wsum;
                    acc.Metal /= wsum;
                    acc.Fuzz /= wsum;
                }
                mesh.Colors[i] = new Vector4(Clamp01(acc.Color.X), Clamp01(acc.Color.Y), Clamp01(acc.Color.Z), Clamp01(acc.Glow));
                mesh.Surface[i] = new Vector4(Clamp01(acc.Gloss), Clamp01(acc.Metal), Clamp01(acc.Fuzz), Noise.Value(p * 18f));
            }
            return mesh;
        }

        /// <summary>Tứ giác (a, b, c, d) → 2 tam giác theo đường chéo ngắn hơn (chiều sửa sau theo pháp tuyến).</summary>
        private static void Quad(List<int> tris, int a, int b, int c, int d, bool flip)
        {
            if (a < 0 || b < 0 || c < 0 || d < 0) return;
            if (flip)
            {
                int s = b;
                b = d;
                d = s;
            }
            tris.Add(a); tris.Add(b); tris.Add(c);
            tris.Add(a); tris.Add(c); tris.Add(d);
        }

        private static void TopFour(float[] w, int[] idx, float[] wt, int at)
        {
            for (int k = 0; k < 4; k++)
            {
                int best = -1;
                float bw = 0f;
                for (int i = 0; i < w.Length; i++)
                {
                    if (w[i] <= bw) continue;
                    bool used = false;
                    for (int q = 0; q < k; q++)
                        if (idx[at + q] == i && wt[at + q] > 0f) { used = true; break; }
                    if (used) continue;
                    best = i;
                    bw = w[i];
                }
                idx[at + k] = Math.Max(0, best);
                wt[at + k] = best >= 0 ? bw : 0f;
            }
            float sum = wt[at] + wt[at + 1] + wt[at + 2] + wt[at + 3];
            if (sum <= 1e-8f)
            {
                wt[at] = 1f;
                return;
            }
            for (int k = 0; k < 4; k++) wt[at + k] /= sum;
        }

        private static int Clamp(int v, int a, int b) => v < a ? a : v > b ? b : v;
        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }

    /// <summary>Nhiễu 3D cố định (không ngẫu nhiên theo lần chạy): vằn, đốm, vảy, vết bẩn.</summary>
    public static class Noise
    {
        private static float Hash(int x, int y, int z)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + z * 1274126177);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / (float)0xFFFFFF;
            }
        }

        private static float Smooth(float t) => t * t * (3f - 2f * t);

        /// <summary>Nhiễu giá trị 0..1, mượt (nội suy bậc 3 giữa các điểm lưới nguyên).</summary>
        public static float Value(Vector3 p)
        {
            int x = (int)Math.Floor(p.X), y = (int)Math.Floor(p.Y), z = (int)Math.Floor(p.Z);
            float fx = Smooth(p.X - x), fy = Smooth(p.Y - y), fz = Smooth(p.Z - z);
            float L(float a, float b, float t) => a + (b - a) * t;
            float x00 = L(Hash(x, y, z), Hash(x + 1, y, z), fx), x10 = L(Hash(x, y + 1, z), Hash(x + 1, y + 1, z), fx);
            float x01 = L(Hash(x, y, z + 1), Hash(x + 1, y, z + 1), fx), x11 = L(Hash(x, y + 1, z + 1), Hash(x + 1, y + 1, z + 1), fx);
            return L(L(x00, x10, fy), L(x01, x11, fy), fz);
        }

        /// <summary>Tổng nhiều tầng nhiễu (mây / vân đá).</summary>
        public static float Fbm(Vector3 p, int octaves = 3)
        {
            float s = 0f, a = 0.5f, norm = 0f;
            for (int i = 0; i < octaves; i++)
            {
                s += Value(p) * a;
                norm += a;
                p *= 2.03f;
                a *= 0.5f;
            }
            return s / norm;
        }
    }
}
