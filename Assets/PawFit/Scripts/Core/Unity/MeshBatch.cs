using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace PawFit.Core.Unity
{
    /// <summary>Hình mẫu đơn vị (đỉnh + pháp tuyến + tam giác) để gộp nhiều vật thành ít mesh.</summary>
    public sealed class MeshShape
    {
        public readonly Vector3[] V;
        public readonly Vector3[] N;
        public readonly int[] T;

        public MeshShape(Vector3[] v, Vector3[] n, int[] t)
        {
            V = v;
            N = n;
            T = t;
        }
    }

    /// <summary>
    /// Hình mẫu ít đỉnh cho cảnh dựng bằng code (Phase 17): cầu bán kính 0,5 ở giữa; trụ / nón bán kính 0,5, đáy ở y = 0, cao 1;
    /// hộp 1 × 1 × 1 ở giữa; đĩa tròn bán kính 0,5 nằm ngang ở y = 0 (chỉ mặt trên). Ít đỉnh hơn khối có sẵn của Unity nhiều lần.
    /// </summary>
    public static class MeshShapes
    {
        public static readonly MeshShape Sphere = MakeSphere(12, 8);
        public static readonly MeshShape LowSphere = MakeSphere(8, 5);
        public static readonly MeshShape Cylinder = MakeCylinder(10);
        public static readonly MeshShape Cone = MakeCone(10);
        public static readonly MeshShape Box = MakeBox();
        public static readonly MeshShape Disc = MakeDisc(16);

        private static MeshShape MakeSphere(int lon, int lat)
        {
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var t = new List<int>();
            for (int j = 0; j <= lat; j++)
            {
                float a = Mathf.PI * j / lat, y = Mathf.Cos(a), r = Mathf.Sin(a);
                for (int i = 0; i <= lon; i++)
                {
                    float b = 2f * Mathf.PI * i / lon;
                    var d = new Vector3(Mathf.Cos(b) * r, y, Mathf.Sin(b) * r);
                    v.Add(d * 0.5f);
                    n.Add(d);
                }
            }
            for (int j = 0; j < lat; j++)
                for (int i = 0; i < lon; i++)
                {
                    int a = j * (lon + 1) + i, b = a + lon + 1;
                    t.Add(a);
                    t.Add(a + 1);
                    t.Add(b);
                    t.Add(a + 1);
                    t.Add(b + 1);
                    t.Add(b);
                }
            return new MeshShape(v.ToArray(), n.ToArray(), t.ToArray());
        }

        private static MeshShape MakeCylinder(int seg)
        {
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var t = new List<int>();
            for (int i = 0; i <= seg; i++)   // thân
            {
                float b = 2f * Mathf.PI * i / seg;
                var d = new Vector3(Mathf.Cos(b), 0f, Mathf.Sin(b));
                v.Add(d * 0.5f);
                n.Add(d);
                v.Add(d * 0.5f + Vector3.up);
                n.Add(d);
            }
            for (int i = 0; i < seg; i++)
            {
                int a = i * 2;
                t.Add(a);
                t.Add(a + 1);
                t.Add(a + 2);
                t.Add(a + 1);
                t.Add(a + 3);
                t.Add(a + 2);
            }
            Cap(v, n, t, seg, 1f, Vector3.up);
            Cap(v, n, t, seg, 0f, Vector3.down);
            return new MeshShape(v.ToArray(), n.ToArray(), t.ToArray());
        }

        private static void Cap(List<Vector3> v, List<Vector3> n, List<int> t, int seg, float y, Vector3 normal)
        {
            int c = v.Count;
            v.Add(new Vector3(0f, y, 0f));
            n.Add(normal);
            for (int i = 0; i <= seg; i++)
            {
                float b = 2f * Mathf.PI * i / seg;
                v.Add(new Vector3(Mathf.Cos(b) * 0.5f, y, Mathf.Sin(b) * 0.5f));
                n.Add(normal);
            }
            for (int i = 0; i < seg; i++)
            {
                t.Add(c);
                if (normal.y > 0f)
                {
                    t.Add(c + i + 2);
                    t.Add(c + i + 1);
                }
                else
                {
                    t.Add(c + i + 1);
                    t.Add(c + i + 2);
                }
            }
        }

        private static MeshShape MakeCone(int seg)
        {
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var t = new List<int>();
            float slope = 0.5f;   // pháp tuyến nghiêng theo sườn nón (bán kính 0,5, cao 1)
            for (int i = 0; i < seg; i++)
            {
                float b0 = 2f * Mathf.PI * i / seg, b1 = 2f * Mathf.PI * (i + 1) / seg, bm = (b0 + b1) * 0.5f;
                Vector3 d0 = new Vector3(Mathf.Cos(b0), 0f, Mathf.Sin(b0)), d1 = new Vector3(Mathf.Cos(b1), 0f, Mathf.Sin(b1));
                Vector3 dm = new Vector3(Mathf.Cos(bm), 0f, Mathf.Sin(bm));
                int k = v.Count;
                v.Add(d0 * 0.5f);
                n.Add((d0 + Vector3.up * slope).normalized);
                v.Add(d1 * 0.5f);
                n.Add((d1 + Vector3.up * slope).normalized);
                v.Add(Vector3.up);
                n.Add((dm + Vector3.up * slope).normalized);
                t.Add(k);
                t.Add(k + 2);
                t.Add(k + 1);
            }
            Cap(v, n, t, seg, 0f, Vector3.down);
            return new MeshShape(v.ToArray(), n.ToArray(), t.ToArray());
        }

        private static MeshShape MakeBox()
        {
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var t = new List<int>();
            Vector3[] dirs = { Vector3.up, Vector3.down, Vector3.right, -Vector3.right, Vector3.forward, Vector3.back };
            foreach (Vector3 d in dirs)
            {
                Vector3 u = Mathf.Abs(d.y) > 0.5f ? Vector3.right : Vector3.up;
                Vector3 w = Vector3.Cross(d, u);
                int k = v.Count;
                v.Add((d - u - w) * 0.5f);
                v.Add((d + u - w) * 0.5f);
                v.Add((d + u + w) * 0.5f);
                v.Add((d - u + w) * 0.5f);
                for (int i = 0; i < 4; i++) n.Add(d);
                t.Add(k);
                t.Add(k + 1);
                t.Add(k + 2);
                t.Add(k);
                t.Add(k + 2);
                t.Add(k + 3);
            }
            return new MeshShape(v.ToArray(), n.ToArray(), t.ToArray());
        }

        private static MeshShape MakeDisc(int seg)
        {
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var t = new List<int>();
            Cap(v, n, t, seg, 0f, Vector3.up);
            return new MeshShape(v.ToArray(), n.ToArray(), t.ToArray());
        }
    }

    /// <summary>
    /// Gộp hàng trăm vật tĩnh (cây, đá, đường mòn...) thành ít mesh: chia theo ô vuông `chunk` mét (để camera không nhìn thì Unity
    /// bỏ qua cả ô) và theo vật liệu (mỗi màu 1 vật liệu dùng chung). Mỗi mesh tối đa ~60.000 đỉnh (chỉ số 16 bit, chạy mọi máy).
    /// Tọa độ đưa vào là tọa độ local của transform cha lúc Build.
    /// </summary>
    public sealed class MeshBatch
    {
        private const int MaxVerts = 60000;

        private sealed class Bucket
        {
            public Material Mat;
            public bool Shadows;
            public readonly List<Vector3> V = new List<Vector3>();
            public readonly List<Vector3> N = new List<Vector3>();
            public readonly List<int> T = new List<int>();
        }

        private readonly Dictionary<(int, int, Material, bool), List<Bucket>> _buckets = new Dictionary<(int, int, Material, bool), List<Bucket>>();
        private readonly float _chunk;

        public MeshBatch(float chunk = 16f)
        {
            _chunk = Mathf.Max(1f, chunk);
        }

        /// <summary>Số đỉnh đã thêm (để biết cảnh nặng cỡ nào).</summary>
        public int Vertices { get; private set; }

        public void Add(MeshShape s, Vector3 pos, Quaternion rot, Vector3 scale, Color color, float smoothness = 0.2f, bool shadows = true) =>
            AddWith(s, pos, rot, scale, MaterialFactory.Lit(color, smoothness), shadows);

        /// <summary>Vật tự sáng (pha lê, nấm phát sáng, đèn): màu HDR lớn hơn 1 thì Bloom làm nó tỏa sáng.</summary>
        public void AddGlow(MeshShape s, Vector3 pos, Quaternion rot, Vector3 scale, Color hdr) =>
            AddWith(s, pos, rot, scale, MaterialFactory.Glow(hdr), false);

        public void AddWith(MeshShape s, Vector3 pos, Quaternion rot, Vector3 scale, Material mat, bool shadows)
        {
            if (s == null || mat == null) return;
            var key = (Mathf.FloorToInt(pos.x / _chunk), Mathf.FloorToInt(pos.z / _chunk), mat, shadows);
            if (!_buckets.TryGetValue(key, out List<Bucket> list))
            {
                list = new List<Bucket>();
                _buckets[key] = list;
            }
            Bucket b = list.Count > 0 ? list[list.Count - 1] : null;
            if (b == null || b.V.Count + s.V.Length > MaxVerts)
            {
                b = new Bucket { Mat = mat, Shadows = shadows };
                list.Add(b);
            }
            int start = b.V.Count;
            var inv = new Vector3(1f / NonZero(scale.x), 1f / NonZero(scale.y), 1f / NonZero(scale.z));
            for (int i = 0; i < s.V.Length; i++)
            {
                b.V.Add(pos + rot * Vector3.Scale(scale, s.V[i]));
                b.N.Add((rot * Vector3.Scale(inv, s.N[i])).normalized);
            }
            for (int i = 0; i < s.T.Length; i++) b.T.Add(start + s.T[i]);
            Vertices += s.V.Length;
        }

        private static float NonZero(float f) => Mathf.Abs(f) < 1e-4f ? (f < 0f ? -1e-4f : 1e-4f) : f;

        /// <summary>Dựng các mesh làm con của `parent`. Trả số mesh đã dựng (≈ số lần vẽ tối đa).</summary>
        public int Build(Transform parent, string name = "Batch")
        {
            int made = 0;
            foreach (List<Bucket> list in _buckets.Values)
                foreach (Bucket b in list)
                {
                    if (b.V.Count == 0) continue;
                    var go = new GameObject(name);
                    go.transform.SetParent(parent, false);
                    var mesh = new Mesh { name = name };
                    mesh.indexFormat = IndexFormat.UInt16;
                    mesh.SetVertices(b.V);
                    mesh.SetNormals(b.N);
                    mesh.SetTriangles(b.T, 0);
                    mesh.RecalculateBounds();
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    var r = go.AddComponent<MeshRenderer>();
                    r.sharedMaterial = b.Mat;
                    r.shadowCastingMode = b.Shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                    r.receiveShadows = true;
                    made++;
                }
            _buckets.Clear();
            return made;
        }
    }
}
