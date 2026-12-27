using System;
using System.Collections.Generic;

// Phần 3D của UnityEngine thu gọn (CÓ TÍNH TOÁN THẬT): vị trí / xoay / co giãn trong thế giới, lưới, vật liệu, biến shader chung, đèn, sương, máy quay.
// Đủ để chạy đúng mã TowerMapWorld + GlowFx ngoài Unity rồi ghi cả cảnh ra cho Tools/TowerPreview tô.
namespace UnityEngine
{
    using UnityEngine.Rendering;

    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 zero => default;
        public static Vector3 one => new Vector3(1f, 1f, 1f);
        public static Vector3 up => new Vector3(0f, 1f, 0f);
        public static Vector3 down => new Vector3(0f, -1f, 0f);
        public static Vector3 right => new Vector3(1f, 0f, 0f);
        public static Vector3 left => new Vector3(-1f, 0f, 0f);
        public static Vector3 forward => new Vector3(0f, 0f, 1f);
        public static Vector3 back => new Vector3(0f, 0f, -1f);
        public float sqrMagnitude => x * x + y * y + z * z;
        public float magnitude => MathF.Sqrt(sqrMagnitude);
        public Vector3 normalized { get { float m = magnitude; return m > 1e-5f ? this / m : zero; } }
        public void Normalize() => this = normalized;
        public float this[int i]
        {
            get => i == 0 ? x : i == 1 ? y : z;
            set { if (i == 0) x = value; else if (i == 1) y = value; else z = value; }
        }
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator -(Vector3 a) => new Vector3(-a.x, -a.y, -a.z);
        public static Vector3 operator *(Vector3 a, float d) => new Vector3(a.x * d, a.y * d, a.z * d);
        public static Vector3 operator *(float d, Vector3 a) => a * d;
        public static Vector3 operator /(Vector3 a, float d) => new Vector3(a.x / d, a.y / d, a.z / d);
        public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public static Vector3 Cross(Vector3 a, Vector3 b) => new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        public static Vector3 Scale(Vector3 a, Vector3 b) => new Vector3(a.x * b.x, a.y * b.y, a.z * b.z);
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => a + (b - a) * Mathf.Clamp01(t);
        public static Vector3 LerpUnclamped(Vector3 a, Vector3 b, float t) => a + (b - a) * t;
        public static float Distance(Vector3 a, Vector3 b) => (a - b).magnitude;
        public static Vector3 ProjectOnPlane(Vector3 v, Vector3 n) { float m = n.sqrMagnitude; return m < 1e-8f ? v : v - n * (Dot(v, n) / m); }
        public static Vector3 Min(Vector3 a, Vector3 b) => new Vector3(MathF.Min(a.x, b.x), MathF.Min(a.y, b.y), MathF.Min(a.z, b.z));
        public static Vector3 Max(Vector3 a, Vector3 b) => new Vector3(MathF.Max(a.x, b.x), MathF.Max(a.y, b.y), MathF.Max(a.z, b.z));
        public static Vector3 MoveTowards(Vector3 c, Vector3 t, float d) { Vector3 v = t - c; float m = v.magnitude; return m <= d || m < 1e-6f ? t : c + v / m * d; }
    }

    public struct Vector4
    {
        public float x, y, z, w;
        public Vector4(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public static Vector4 zero => default;
        public static implicit operator Vector3(Vector4 v) => new Vector3(v.x, v.y, v.z);
        public static Vector4 operator *(Vector4 v, float k) => new Vector4(v.x * k, v.y * k, v.z * k, v.w * k);
    }

    public struct Quaternion
    {
        public float x, y, z, w;
        public Quaternion(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public static Quaternion identity => new Quaternion(0f, 0f, 0f, 1f);

        /// <summary>Góc quanh trục z (độ): UI chỉ xoay quanh trục này.</summary>
        internal float Z => 2f * MathF.Atan2(z, w) * Mathf.Rad2Deg;

        public static Quaternion AngleAxis(float deg, Vector3 axis)
        {
            axis = axis.normalized;
            float h = deg * Mathf.Deg2Rad * 0.5f, s = MathF.Sin(h);
            return new Quaternion(axis.x * s, axis.y * s, axis.z * s, MathF.Cos(h));
        }

        /// <summary>Thứ tự của Unity: xoay z, rồi x, rồi y.</summary>
        public static Quaternion Euler(float x, float y, float z) => AngleAxis(y, Vector3.up) * AngleAxis(x, Vector3.right) * AngleAxis(z, Vector3.forward);

        public static Quaternion Inverse(Quaternion q) => new Quaternion(-q.x, -q.y, -q.z, q.w);

        public static Quaternion operator *(Quaternion a, Quaternion b) => new Quaternion(
            a.w * b.x + a.x * b.w + a.y * b.z - a.z * b.y,
            a.w * b.y + a.y * b.w + a.z * b.x - a.x * b.z,
            a.w * b.z + a.z * b.w + a.x * b.y - a.y * b.x,
            a.w * b.w - a.x * b.x - a.y * b.y - a.z * b.z);

        public static Vector3 operator *(Quaternion q, Vector3 v)
        {
            var u = new Vector3(q.x, q.y, q.z);
            Vector3 t = 2f * Vector3.Cross(u, v);
            return v + q.w * t + Vector3.Cross(u, t);
        }

        public static Quaternion Slerp(Quaternion a, Quaternion b, float t)
        {
            t = Mathf.Clamp01(t);
            float d = a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w, s = d < 0f ? -1f : 1f;
            d = MathF.Min(1f, MathF.Abs(d));
            float ka = 1f - t, kb = t;
            if (d < 0.9995f)
            {
                float h = MathF.Acos(d), n = MathF.Sin(h);
                ka = MathF.Sin(ka * h) / n;
                kb = MathF.Sin(kb * h) / n;
            }
            kb *= s;
            var q = new Quaternion(a.x * ka + b.x * kb, a.y * ka + b.y * kb, a.z * ka + b.z * kb, a.w * ka + b.w * kb);
            float m = MathF.Sqrt(q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w);
            return new Quaternion(q.x / m, q.y / m, q.z / m, q.w / m);
        }

        public static Quaternion LookRotation(Vector3 fwd) => LookRotation(fwd, Vector3.up);

        public static Quaternion LookRotation(Vector3 fwd, Vector3 up)
        {
            Vector3 f = fwd.normalized, r = Vector3.Cross(up, f).normalized, u = Vector3.Cross(f, r);
            float m00 = r.x, m01 = u.x, m02 = f.x, m10 = r.y, m11 = u.y, m12 = f.y, m20 = r.z, m21 = u.z, m22 = f.z;
            float tr = m00 + m11 + m22;
            if (tr > 0) { float s = MathF.Sqrt(tr + 1) * 2; return new Quaternion((m21 - m12) / s, (m02 - m20) / s, (m10 - m01) / s, 0.25f * s); }
            if (m00 > m11 && m00 > m22) { float s = MathF.Sqrt(1 + m00 - m11 - m22) * 2; return new Quaternion(0.25f * s, (m01 + m10) / s, (m02 + m20) / s, (m21 - m12) / s); }
            if (m11 > m22) { float s = MathF.Sqrt(1 + m11 - m00 - m22) * 2; return new Quaternion((m01 + m10) / s, 0.25f * s, (m12 + m21) / s, (m02 - m20) / s); }
            { float s = MathF.Sqrt(1 + m22 - m00 - m11) * 2; return new Quaternion((m02 + m20) / s, (m12 + m21) / s, 0.25f * s, (m10 - m01) / s); }
        }
    }

    /// <summary>Ma trận 3 × 4 (cột = trục đã co giãn, cột cuối = vị trí).</summary>
    internal struct Mat34
    {
        public Vector3 X, Y, Z, T;

        public static Mat34 TRS(Vector3 t, Quaternion r, Vector3 s) => new Mat34 { X = r * Vector3.right * s.x, Y = r * Vector3.up * s.y, Z = r * Vector3.forward * s.z, T = t };
        public Vector3 Dir(Vector3 v) => X * v.x + Y * v.y + Z * v.z;
        public Vector3 Point(Vector3 v) => Dir(v) + T;
        public static Mat34 operator *(Mat34 a, Mat34 b) => new Mat34 { X = a.Dir(b.X), Y = a.Dir(b.Y), Z = a.Dir(b.Z), T = a.Point(b.T) };

        public Mat34 Inverse()
        {
            Vector3 a = Vector3.Cross(Y, Z), b = Vector3.Cross(Z, X), c = Vector3.Cross(X, Y);
            float d = Vector3.Dot(X, a);
            d = MathF.Abs(d) < 1e-12f ? 0f : 1f / d;
            a *= d;
            b *= d;
            c *= d;
            return new Mat34
            {
                X = new Vector3(a.x, b.x, c.x), Y = new Vector3(a.y, b.y, c.y), Z = new Vector3(a.z, b.z, c.z),
                T = new Vector3(-Vector3.Dot(a, T), -Vector3.Dot(b, T), -Vector3.Dot(c, T)),
            };
        }

        /// <summary>16 số, hàng trước (engine.js nhân v * M theo cách của Unity: hàng 1 = X.x Y.x Z.x T.x).</summary>
        public float[] Rows => new[] { X.x, Y.x, Z.x, T.x, X.y, Y.y, Z.y, T.y, X.z, Y.z, Z.z, T.z, 0f, 0f, 0f, 1f };
    }

    public struct BoneWeight
    {
        public int boneIndex0, boneIndex1, boneIndex2, boneIndex3;
        public float weight0, weight1, weight2, weight3;
    }

    /// <summary>Ma trận 4 × 4 không phối cảnh (hàng cuối luôn 0 0 0 1).</summary>
    public struct Matrix4x4
    {
        private Mat34 _m;
        private bool _set;
        internal Mat34 M { get => _set ? _m : Mat34.TRS(Vector3.zero, Quaternion.identity, Vector3.one); set { _m = value; _set = true; } }
        internal Vector3 Move => M.T;
        public static Matrix4x4 identity => default;
        public static Matrix4x4 Translate(Vector3 v) => TRS(v, Quaternion.identity, Vector3.one);
        public static Matrix4x4 TRS(Vector3 t, Quaternion r, Vector3 s) => new Matrix4x4 { M = Mat34.TRS(t, r, s) };
        public Matrix4x4 inverse => new Matrix4x4 { M = M.Inverse() };
        public Vector3 MultiplyPoint3x4(Vector3 p) => M.Point(p);
        public Vector3 MultiplyVector(Vector3 v) => M.Dir(v);
        public static Matrix4x4 operator *(Matrix4x4 a, Matrix4x4 b) => new Matrix4x4 { M = a.M * b.M };
    }

    public struct Bounds
    {
        public void Expand(float d) => size += Vector3.one * d;
        public void SetMinMax(Vector3 lo, Vector3 hi) { center = (lo + hi) * 0.5f; size = hi - lo; }
        public void Encapsulate(Vector3 p) => SetMinMax(Vector3.Min(min, p), Vector3.Max(max, p));
        public void Encapsulate(Bounds b) => SetMinMax(Vector3.Min(min, b.min), Vector3.Max(max, b.max));
        public Vector3 extents => size * 0.5f;
        public Vector3 center, size;
        public Bounds(Vector3 c, Vector3 s) { center = c; size = s; }
        public Vector3 min => center - size * 0.5f;
        public Vector3 max => center + size * 0.5f;
    }

    public sealed class Mesh : Object
    {
        internal readonly List<Vector3> Verts = new List<Vector3>(), Normals = new List<Vector3>();
        internal readonly List<Color> Cols = new List<Color>();
        internal readonly List<Vector2> Uv0 = new List<Vector2>();
        internal readonly List<Vector4> Uv1 = new List<Vector4>();

        /// <summary>Kênh 3 (UV3): độ lay gió nướng sẵn vào model ngoài.</summary>
        internal readonly List<Vector4> Uv3 = new List<Vector4>();
        internal readonly List<List<int>> Subs = new List<List<int>>();
        private Bounds? _bounds;
        public Bounds bounds
        {
            get
            {
                if (_bounds.HasValue) return _bounds.Value;
                if (Verts.Count == 0) return default;
                Vector3 lo = Verts[0], hi = Verts[0];
                foreach (Vector3 p in Verts)
                {
                    lo = Vector3.Min(lo, p);
                    hi = Vector3.Max(hi, p);
                }
                var b = new Bounds();
                b.SetMinMax(lo, hi);
                _bounds = b;
                return b;
            }
            set => _bounds = value;
        }
        public BoneWeight[] boneWeights { get; set; }
        public Matrix4x4[] bindposes { get; set; }

        /// <summary>Lưới chụp từ nhân vật (BakeMesh): chỉ nhớ là con nào, cỡ nào.</summary>
        internal PawAI.Battle.View.ActorModel Actor;
        internal float ActorScale = 1f;
        public int vertexCount => Actor is null ? Verts.Count : 1;
        public int subMeshCount { get => Subs.Count; set { while (Subs.Count < value) Subs.Add(new List<int>()); while (Subs.Count > value) Subs.RemoveAt(Subs.Count - 1); } }
        public IndexFormat indexFormat { get; set; }
        public void MarkDynamic() { }
        public void UploadMeshData(bool markNoLongerReadable) { }
        internal Mesh Copy()
        {
            var c = new Mesh { name = name };
            c.Verts.AddRange(Verts);
            c.Normals.AddRange(Normals);
            c.Cols.AddRange(Cols);
            c.Uv0.AddRange(Uv0);
            c.Uv1.AddRange(Uv1);
            c.Uv3.AddRange(Uv3);
            foreach (List<int> t in Subs) c.Subs.Add(new List<int>(t));
            return c;
        }
        public void Clear() { Verts.Clear(); Normals.Clear(); Cols.Clear(); Uv0.Clear(); Uv1.Clear(); Uv3.Clear(); Subs.Clear(); _bounds = null; }
        public void SetVertices(List<Vector3> v) { Verts.Clear(); Verts.AddRange(v); _bounds = null; }
        public Vector3[] vertices { get => Verts.ToArray(); set { Verts.Clear(); Verts.AddRange(value); _bounds = null; } }
        public Vector3[] normals { get => Normals.ToArray(); set { Normals.Clear(); Normals.AddRange(value); } }
        public Vector2[] uv { get => Uv0.ToArray(); set { Uv0.Clear(); Uv0.AddRange(value); } }
        public Color[] colors { get => Cols.ToArray(); set { Cols.Clear(); Cols.AddRange(value); } }
        public void GetNormals(List<Vector3> to) { to.Clear(); to.AddRange(Normals); }
        public void GetColors(List<Color> to) { to.Clear(); to.AddRange(Cols); }
        public void GetUVs(int ch, List<Vector2> to)
        {
            to.Clear();
            if (ch == 0) to.AddRange(Uv0);
            else foreach (Vector4 v in ch == 3 ? Uv3 : Uv1) to.Add(new Vector2(v.x, v.y));
        }
        public void GetUVs(int ch, List<Vector4> to)
        {
            to.Clear();
            if (ch == 0) foreach (Vector2 v in Uv0) to.Add(new Vector4(v.x, v.y, 0f, 0f));
            else to.AddRange(ch == 3 ? Uv3 : Uv1);
        }
        public uint GetIndexCount(int sub) => (uint)Subs[sub].Count;
        public int[] GetTriangles(int sub) => Subs[sub].ToArray();
        public bool isReadable => true;

        /// <summary>Lưới chụp từ nhân vật thì trả đỉnh của model thật (dáng nghỉ) đã nhân cỡ.</summary>
        public void GetVertices(List<Vector3> v)
        {
            v.Clear();
            if (Actor is null)
            {
                v.AddRange(Verts);
                return;
            }
            Mesh rig = Actor.Rig();
            if (rig is null) return;
            foreach (Vector3 p in rig.Verts) v.Add(p * ActorScale);
        }
        public void SetNormals(List<Vector3> v) { Normals.Clear(); Normals.AddRange(v); }
        public void SetColors(List<Color> c) { Cols.Clear(); Cols.AddRange(c); }
        public void SetColors(List<Color32> c) { Cols.Clear(); foreach (Color32 x in c) Cols.Add(new Color(x.r / 255f, x.g / 255f, x.b / 255f, x.a / 255f)); }
        public void SetUVs(int ch, List<Vector2> u)
        {
            if (ch == 0) { Uv0.Clear(); Uv0.AddRange(u); return; }
            List<Vector4> to = ch == 3 ? Uv3 : Uv1;
            to.Clear();
            foreach (Vector2 p in u) to.Add(new Vector4(p.x, p.y, 0f, 0f));
        }
        public void SetUVs(int ch, List<Vector4> u) { List<Vector4> to = ch == 3 ? Uv3 : Uv1; to.Clear(); to.AddRange(u); }
        public void SetUVs(int ch, Vector4[] u) { List<Vector4> to = ch == 3 ? Uv3 : Uv1; to.Clear(); to.AddRange(u); }
        public void SetTriangles(List<int> t, int sub) { if (Subs.Count <= sub) subMeshCount = sub + 1; Subs[sub].Clear(); Subs[sub].AddRange(t); }
        public void RecalculateBounds() => _bounds = null;
        public void RecalculateNormals()
        {
            var n = new Vector3[Verts.Count];
            foreach (List<int> t in Subs)
                for (int i = 0; i + 2 < t.Count; i += 3)
                {
                    Vector3 f = Vector3.Cross(Verts[t[i + 1]] - Verts[t[i]], Verts[t[i + 2]] - Verts[t[i]]);
                    n[t[i]] += f;
                    n[t[i + 1]] += f;
                    n[t[i + 2]] += f;
                }
            Normals.Clear();
            foreach (Vector3 v in n) Normals.Add(v.normalized);
        }

        /// <summary>Lưới đọc từ FBX (rig.js) không đánh chỉ số: cứ 3 đỉnh liền nhau là 1 mặt.</summary>
        public int[] triangles
        {
            get
            {
                var all = new List<int>();
                foreach (List<int> t in Subs) all.AddRange(t);
                for (int i = 0; Subs.Count == 0 && i < Verts.Count; i++) all.Add(i);
                return all.ToArray();
            }
            set => SetTriangles(new List<int>(value), 0);
        }
    }

    /// <summary>Uốn lưới da theo xương ngay trên CPU (như GPU làm trong game): đỉnh + pháp tuyến ra toạ độ thế giới.</summary>
    internal static class Skinning
    {
        public static void Pose(SkinnedMeshRenderer r, List<Vector3> pos, List<Vector3> nrm)
        {
            Mesh m = r.sharedMesh;
            var world = new Mat34[r.bones.Length];
            for (int i = 0; i < world.Length; i++) world[i] = r.bones[i].World;
            for (int i = 0; i < m.Verts.Count; i++)
            {
                BoneWeight w = m.boneWeights[i];
                Vector3 p = default, n = default;
                void Add(int b, float k)
                {
                    if (k <= 0f) return;
                    p += world[b].Point(m.Verts[i] + m.bindposes[b].Move) * k;
                    n += world[b].Dir(m.Normals[i]) * k;
                }
                Add(w.boneIndex0, w.weight0);
                Add(w.boneIndex1, w.weight1);
                Add(w.boneIndex2, w.weight2);
                Add(w.boneIndex3, w.weight3);
                pos.Add(p);
                nrm.Add(n.normalized);
            }
        }
    }

    public sealed class MeshFilter : Component { public Mesh sharedMesh { get; set; } }

    /// <summary>Khối cơ bản đúng cỡ của Unity (cầu / hộp cạnh 1, trụ + viên thuốc cao 2).</summary>
    internal static class Shapes
    {
        private static readonly Dictionary<PrimitiveType, Mesh> All = new Dictionary<PrimitiveType, Mesh>();

        public static Mesh Of(PrimitiveType t)
        {
            if (All.TryGetValue(t, out Mesh m)) return m;
            m = new Mesh { name = t.ToString() };
            m.Subs.Add(new List<int>());
            if (t == PrimitiveType.Cube)
                foreach (Vector3 n in new[] { Vector3.up, Vector3.down, Vector3.left, Vector3.right, Vector3.forward, Vector3.back })
                {
                    Vector3 u = MathF.Abs(n.y) > 0.5f ? Vector3.forward : Vector3.up, r = Vector3.Cross(u, n);
                    int k = m.Verts.Count;
                    foreach (Vector2 c in new[] { new Vector2(-0.5f, -0.5f), new Vector2(-0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0.5f, -0.5f) }) Add(n * 0.5f - r * c.x + u * c.y, n);
                    m.Subs[0].AddRange(new[] { k, k + 1, k + 2, k, k + 2, k + 3 });
                }
            else
            {
                bool tube = t == PrimitiveType.Cylinder;
                int rows = tube ? 3 : 10, cols = 18;
                for (int j = 0; j <= rows; j++)
                    for (int i = 0; i <= cols; i++)
                    {
                        float a = i / (float)cols * 2f * MathF.PI, b = (j / (float)rows - 0.5f) * MathF.PI;
                        Vector3 side = new Vector3(MathF.Cos(a), 0f, MathF.Sin(a));
                        if (tube) Add(j == 0 ? Vector3.down : j == rows ? Vector3.up : side * 0.5f + Vector3.up * (j == 1 ? -1f : 1f), j == 0 ? Vector3.down : j == rows ? Vector3.up : side);
                        else
                        {
                            Vector3 n = side * MathF.Cos(b) + Vector3.up * MathF.Sin(b);
                            Add(n * 0.5f + (t == PrimitiveType.Capsule ? Vector3.up * (j * 2 < rows ? -0.5f : 0.5f) : Vector3.zero), n);
                        }
                    }
                for (int j = 0; j < rows; j++)
                    for (int i = 0; i < cols; i++)
                    {
                        int k = j * (cols + 1) + i, q = k + cols + 1;
                        m.Subs[0].AddRange(new[] { k, q, q + 1, k, q + 1, k + 1 });
                    }
            }
            return All[t] = m;

            void Add(Vector3 p, Vector3 n)
            {
                m.Verts.Add(p);
                m.Normals.Add(n);
            }
        }
    }

    public class Renderer : Component
    {
        internal MaterialPropertyBlock Block;
        public void SetPropertyBlock(MaterialPropertyBlock b) => Block = b?.Copy();
        public void GetPropertyBlock(MaterialPropertyBlock b)
        {
            b.Props.Clear();
            if (Block != null) foreach (KeyValuePair<int, float[]> kv in Block.Props) b.Props[kv.Key] = kv.Value;
        }
        public Material[] sharedMaterials { get; set; } = { null };
        public Material sharedMaterial { get => sharedMaterials.Length > 0 ? sharedMaterials[0] : null; set => sharedMaterials = new[] { value }; }
        public Material material { get => sharedMaterial; set => sharedMaterial = value; }
        public Material[] materials { get => sharedMaterials; set => sharedMaterials = value; }
        public ShadowCastingMode shadowCastingMode { get; set; } = ShadowCastingMode.On;
        public bool receiveShadows { get; set; }
        public bool enabled { get; set; } = true;

        /// <summary>Khung bao giả định của nhân vật (model FBX chỉ nạp lúc tô).</summary>
        internal float ActorHeight;
        public Bounds bounds
        {
            get
            {
                Mesh m = ActorHeight > 0f ? null : GetComponent<MeshFilter>()?.sharedMesh;
                if (!(m is null) && m.Verts.Count > 0)   // khung bao trong thế giới của khung bao lưới
                {
                    Bounds l = m.bounds, w = default;
                    for (int i = 0; i < 8; i++)
                    {
                        Vector3 p = transform.TransformPoint(new Vector3((i & 1) == 0 ? l.min.x : l.max.x, (i & 2) == 0 ? l.min.y : l.max.y, (i & 4) == 0 ? l.min.z : l.max.z));
                        if (i == 0) w = new Bounds(p, Vector3.zero);
                        else w.Encapsulate(p);
                    }
                    return w;
                }
                float h = ActorHeight * transform.lossyScale.y;
                return new Bounds(transform.position + Vector3.up * (h * 0.5f), new Vector3(h * 0.7f, h, h * 0.7f));
            }
        }
    }

    public sealed class MeshRenderer : Renderer { public int sortingOrder { get; set; } }

    public sealed class SkinnedMeshRenderer : Renderer
    {
        internal PawAI.Battle.View.ActorModel Actor;
        private Mesh _mesh = new Mesh { name = "Actor" };
        private Transform[] _bones;
        public Mesh sharedMesh { get => (Actor is null ? null : Actor.Rig()) ?? _mesh; set => _mesh = value; }
        public Transform[] bones { get => Actor is null ? _bones : Actor.Bones(); set => _bones = value; }
        public Transform rootBone { get; set; }
        public bool updateWhenOffscreen { get; set; }
        public Bounds localBounds { get; set; }
        public void BakeMesh(Mesh m, bool useScale)
        {
            m.Actor = Actor;
            m.ActorScale = useScale ? transform.lossyScale.y : 1f;
        }
    }

    public sealed class MaterialPropertyBlock
    {
        internal readonly Dictionary<int, float[]> Props = new Dictionary<int, float[]>();
        public void SetVector(int id, Vector4 v) => Props[id] = new[] { v.x, v.y, v.z, v.w };
        public void SetFloat(int id, float v) => Props[id] = new[] { v };
        public void SetFloat(string n, float v) => SetFloat(Shader.PropertyToID(n), v);
        public void SetColor(int id, Color c) { Color l = c.linear; Props[id] = new[] { l.r, l.g, l.b, l.a }; }
        public void SetColor(string n, Color c) => SetColor(Shader.PropertyToID(n), c);
        internal MaterialPropertyBlock Copy()
        {
            var b = new MaterialPropertyBlock();
            foreach (KeyValuePair<int, float[]> kv in Props) b.Props[kv.Key] = kv.Value;
            return b;
        }
    }

    public enum TextAlignment { Left, Center, Right }
    public sealed class TextMesh : Component
    {
        public string text { get; set; } = "";
        public Font font { get; set; }
        public int fontSize { get; set; }
        public float characterSize { get; set; } = 1f;
        public float lineSpacing { get; set; } = 1f;
        public TextAnchor anchor { get; set; }
        public TextAlignment alignment { get; set; }
        public FontStyle fontStyle { get; set; }
        public Color color { get; set; } = Color.white;
    }

    public sealed class Shader : Object
    {
        internal static readonly Dictionary<string, float[]> Globals = new Dictionary<string, float[]>();
        internal static readonly Dictionary<int, string> Names = new Dictionary<int, string>();
        public bool isSupported => true;
        public static Shader Find(string n) => new Shader { name = n };
        public static int PropertyToID(string n)
        {
            Names[n.GetHashCode()] = n;
            return n.GetHashCode();
        }
        public static void SetGlobalFloat(string n, float v) => Globals[n] = new[] { v };
        public static void SetGlobalVector(string n, Vector4 v) => Globals[n] = new[] { v.x, v.y, v.z, v.w };
        public static void SetGlobalVector(int n, Vector4 v) => SetGlobalVector(Names[n], v);
        public static void SetGlobalFloat(int n, float v) => SetGlobalFloat(Names[n], v);
        internal static readonly Dictionary<string, Texture> GlobalTex = new Dictionary<string, Texture>();
        public static void SetGlobalTexture(string n, Texture t) => GlobalTex[n] = t;
        public static void SetGlobalColor(string n, Color c)
        {
            Color l = c.linear;
            Globals[n] = new[] { l.r, l.g, l.b, l.a };
        }
        public static float GetGlobalFloat(string n) => Globals.TryGetValue(n, out float[] v) ? v[0] : 0f;
        public static Vector4 GetGlobalVector(int n) => GetGlobalVector(Names[n]);
        public static Vector4 GetGlobalVector(string n) => Globals.TryGetValue(n, out float[] v) && v.Length > 3 ? new Vector4(v[0], v[1], v[2], v[3]) : default;
    }

    public class Material : Object
    {
        internal readonly Dictionary<string, float[]> Props = new Dictionary<string, float[]>();
        internal readonly Dictionary<string, Texture> Textures = new Dictionary<string, Texture>();
        internal Color Base = Color.white;
        public Shader shader { get; set; }
        public int renderQueue { get; set; } = 2000;
        public Color color { get => Base; set => Base = value; }
        private readonly Dictionary<string, Vector4> _st = new Dictionary<string, Vector4>();
        public Vector2 GetTextureScale(string n) => _st.TryGetValue(n, out Vector4 v) ? new Vector2(v.x, v.y) : Vector2.one;
        public Vector2 GetTextureOffset(string n) => _st.TryGetValue(n, out Vector4 v) ? new Vector2(v.z, v.w) : Vector2.zero;
        public void SetTextureScale(string n, Vector2 s) { Vector2 o = GetTextureOffset(n); _st[n] = new Vector4(s.x, s.y, o.x, o.y); }
        public void SetTextureOffset(string n, Vector2 o) { Vector2 s = GetTextureScale(n); _st[n] = new Vector4(s.x, s.y, o.x, o.y); }
        public Material(Shader s) { shader = s; }
        public Material(Material m)
        {
            shader = m.shader;
            name = m.name;
            Base = m.Base;
            renderQueue = m.renderQueue;
            foreach (KeyValuePair<string, float[]> kv in m.Props) Props[kv.Key] = kv.Value;
            foreach (KeyValuePair<string, Texture> kv in m.Textures) Textures[kv.Key] = kv.Value;
        }
        public bool HasProperty(string n)
        {
            if (shader.name == "Universal Render Pipeline/Lit" && (n == "_BaseMap" || n == "_Smoothness" || n == "_Metallic" || n == "_Cull" || n == "_Cutoff")) return true;
            if (shader.name == "PawAI/Gen1Eye") return n == "_IrisColor";
            if (shader.name == "PawAI/Water") return n == "_ShallowColor" || n == "_DeepColor" || n == "_FoamColor" || n == "_NoiseTex";
            if (shader.name == "PawAI/Model" && (n == "_BaseMap" || n == "_Glow" || n == "_Gloss" || n == "_Cutoff" || n == "_Cull" || n == "_AlphaClip")) return true;
            return n == "_BaseColor" || (shader.name == "PawAI/CreatureSkin" && (n == "_Flash" || n == "_GlowScale" || n == "_FuzzScale" || n == "_GlowPulse"));
        }
        public bool HasProperty(int n) => Shader.Names.TryGetValue(n, out string s) && HasProperty(s);
        public void SetFloat(int n, float v) => SetFloat(Shader.Names[n], v);
        public void SetFloat(string n, float v) => Props[n] = new[] { v };
        public void SetVector(int n, Vector4 v) => SetVector(Shader.Names[n], v);
        public void SetVector(string n, Vector4 v) => Props[n] = new[] { v.x, v.y, v.z, v.w };
        public void SetTexture(string n, Texture t) => Textures[n] = t;
        public void SetColor(int n, Color c) => Base = c;
        public void SetColor(string n, Color c)
        {
            if (n == "_BaseColor") { Base = c; return; }
            Color l = c.linear;
            Props[n] = new[] { l.r, l.g, l.b, l.a };
        }
        public Color GetColor(int n) => Base;
        public Color GetColor(string n)
        {
            if (n == "_BaseColor" || !Props.TryGetValue(n, out float[] v) || v.Length < 4) return Base;
            float G(float x) => Mathf.Pow(Mathf.Max(0f, x), 1f / 2.2f);
            return new Color(G(v[0]), G(v[1]), G(v[2]), v[3]);
        }
        internal readonly HashSet<string> Keywords = new HashSet<string>();
        public void EnableKeyword(string n) => Keywords.Add(n);
        public void DisableKeyword(string n) => Keywords.Remove(n);
        public bool IsKeywordEnabled(string n) => Keywords.Contains(n);
        public Texture GetTexture(string n) => Textures.TryGetValue(n, out Texture t) ? t : null;
        public float GetFloat(string n) => Props.TryGetValue(n, out float[] v) ? v[0] : n == "_Cull" ? 2f : n == "_Cutoff" ? 0.5f : 0f;
        public Texture mainTexture { get => GetTexture("_BaseMap"); set => SetTexture("_BaseMap", value); }
        public void SetOverrideTag(string n, string v) { }
        public bool enableInstancing { get; set; }
    }

    public enum LightType { Spot, Directional, Point }
    public sealed class Light : Behaviour
    {
        public LightType type { get; set; } = LightType.Directional;
        public Color color { get; set; } = Color.white;
        public float intensity { get; set; } = 1f;
        public float shadowStrength { get; set; } = 1f;
        public LightShadows shadows { get; set; }
        public float range { get; set; } = 10f;
    }
    public enum LightShadows { None, Hard, Soft }

    public enum FogMode { Linear = 1, Exponential, ExponentialSquared }
    public static class RenderSettings
    {
        public static AmbientMode ambientMode;
        public static Color ambientSkyColor = Color.white, ambientEquatorColor = Color.white, ambientGroundColor = Color.white, fogColor = Color.white;
        public static bool fog;
        public static FogMode fogMode;
        public static float fogStartDistance = 20f, fogEndDistance = 60f;
    }

    public sealed class Camera : Behaviour
    {
        public static Camera main;
        public float fieldOfView { get; set; } = 40f;
        public float nearClipPlane { get; set; } = 0.3f;
        public float farClipPlane { get; set; } = 200f;
        public int cullingMask { get; set; } = -1;
        public float aspect => Screen.width / (float)Screen.height;
        public Color backgroundColor { get; set; }
        public CameraClearFlags clearFlags { get; set; }

        public Vector3 WorldToScreenPoint(Vector3 p)
        {
            Vector3 v = p - transform.position;
            float z = Vector3.Dot(v, transform.forward), h = Mathf.Max(0.01f, z) * Mathf.Tan(fieldOfView * 0.5f * Mathf.Deg2Rad);
            return new Vector3((Vector3.Dot(v, transform.right) / (h * aspect) * 0.5f + 0.5f) * Screen.width, (Vector3.Dot(v, transform.up) / h * 0.5f + 0.5f) * Screen.height, z);
        }

        public Ray ScreenPointToRay(Vector3 s)
        {
            float t = Mathf.Tan(fieldOfView * 0.5f * Mathf.Deg2Rad);
            Vector3 d = transform.forward + transform.right * ((s.x / Screen.width * 2f - 1f) * t * aspect) + transform.up * ((s.y / Screen.height * 2f - 1f) * t);
            return new Ray(transform.position, d.normalized);
        }
    }

    public struct Ray
    {
        public Vector3 origin { get; set; }
        public Vector3 direction { get; set; }
        public Ray(Vector3 o, Vector3 d) { origin = o; direction = d; }
        public Vector3 GetPoint(float distance) => origin + direction * distance;
    }

    public enum CameraClearFlags { Skybox = 1, SolidColor = 2, Depth = 3, Nothing = 4 }
    public enum FindObjectsSortMode { None, InstanceID }
    public static class QualitySettings { public static int GetQualityLevel() => 2; public static ColorSpace activeColorSpace => ColorSpace.Linear; }
    public enum ColorSpace { Uninitialized = -1, Gamma = 0, Linear = 1 }
    public enum RuntimeInitializeLoadType { AfterSceneLoad = 0, BeforeSceneLoad = 1, AfterAssembliesLoaded = 2, BeforeSplashScreen = 3, SubsystemRegistration = 4 }
    [AttributeUsage(AttributeTargets.Method)]
    public sealed class RuntimeInitializeOnLoadMethodAttribute : Attribute { public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType t) { } }
    public static class SystemInfo { public static int systemMemorySize => 6000; }
}

namespace UnityEngine.Rendering
{
    public enum ShadowCastingMode { Off = 0, On = 1, TwoSided = 2, ShadowsOnly = 3 }
    public enum IndexFormat { UInt16, UInt32 }
    public enum BlendMode { Zero = 0, One = 1, SrcAlpha = 5, OneMinusSrcAlpha = 10 }
    public enum AmbientMode { Skybox = 0, Trilight = 1, Flat = 3 }
}
