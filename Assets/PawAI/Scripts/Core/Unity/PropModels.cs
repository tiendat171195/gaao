using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using NVec3 = System.Numerics.Vector3;

namespace PawAI.Core.Unity
{
    /// <summary>1 model đồ vật đã gắn: model, khung "Fit" game tự khớp, khung bao sau khớp (khung của món giữ), các phần tách riêng.</summary>
    public sealed class PropMount
    {
        public PropSlot Slot;
        public GameObject Model;
        public Transform Fit;

        /// <summary>Khung bao sau khi khớp, trong khung của món giữ (đáy y = 0 hoặc tâm ở gốc tùy ô).</summary>
        public Vector3 Min, Max;

        /// <summary>Model mượn của ô khác (<see cref="PropCatalog.StandIn"/>): chỗ gọi tự thêm phần riêng của ô (vd sổ tay trên gốc cây).</summary>
        public bool StandIn;

        public Vector3 Size => Max - Min;
        public float Height => Max.y - Min.y;

        /// <summary>Phần con có đúng tên (tìm sâu), null = model không tách phần đó.</summary>
        public Transform Part(string name) => PropModels.FindPart(Model != null ? Model.transform : null, name);
    }

    /// <summary>Kết quả soát 1 file model đồ vật (Console + bảng DEV).</summary>
    public sealed class PropModelReport
    {
        public string Slot, File, Title;
        public Vector3 Measured;   // cỡ đo được của file (m, chưa co)
        public int Tris;
        public PropFitResult Fit;
        public string MissingParts;   // phần nên tách mà model chưa có ("" = đủ)
        public string Verdict;
        public bool Ok => Fit.Ok;
    }

    /// <summary>
    /// Ô model ngoài cho đồ vật (không phải thú, không phải cảnh vật): file Resources/Garden/Props/&lt;Tên&gt; (FBX / GLB qua importer / prefab)
    /// có thì game gắn model đó thay bản dựng bằng code, tự co cỡ + đặt gốc + (cần thì) xoay 90° theo <see cref="PropCatalog"/>.
    /// Không có file → trả null, chỗ gọi giữ nguyên bản code (vườn trông y như cũ). Bảng DEV ▸ Vườn 3D tắt được (chung nút với cảnh vật).
    /// </summary>
    public static class PropModels
    {
        /// <summary>Dùng model ngoài nếu có (DEV tắt được). Đổi xong phải vào lại vườn.</summary>
        public static bool Enabled { get; set; } = true;

        private static readonly Dictionary<string, GameObject[]> Cache = new Dictionary<string, GameObject[]>();
        private static readonly List<PropModelReport> ReportList = new List<PropModelReport>();

        /// <summary>Soát các file model đồ vật đã gắn (mỗi file 1 dòng).</summary>
        public static IReadOnlyList<PropModelReport> Reports => ReportList;

        public static void ClearCache()
        {
            Cache.Clear();
            ReportList.Clear();
            SoftModel.ClearCache();
        }

        /// <summary>Các kiểu model của ô (rỗng = không có, dùng bản code).</summary>
        public static GameObject[] Variants(string slot)
        {
            if (!Enabled || string.IsNullOrEmpty(slot) || PropCatalog.Get(slot) == null) return Array.Empty<GameObject>();
            if (Cache.TryGetValue(slot, out GameObject[] v)) return v;
            var list = new List<GameObject>();
            for (int i = 0; i < PropCatalog.MaxVariants; i++)
            {
                var p = Resources.Load<GameObject>(PropCatalog.Folder + PropCatalog.VariantName(slot, i));
                if (p != null) list.Add(p);
                else if (i == 0) break;   // không có kiểu chính thì bỏ qua kiểu phụ
            }
            v = list.ToArray();
            Cache[slot] = v;
            if (v.Length > 0) Debug.Log("[PawAI] Đồ vật dùng model ngoài " + PropCatalog.Folder + slot + (v.Length > 1 ? " (" + v.Length + " kiểu)" : ""));
            return v;
        }

        public static bool Has(string slot) => Variants(slot).Length > 0;

        /// <summary>Kiểu model cho món có hạt giống `seed` (null = không có model).</summary>
        public static GameObject Pick(string slot, int seed = 0)
        {
            GameObject[] v = Variants(slot);
            return v.Length == 0 ? null : v[PropCatalog.PickVariant(seed, v.Length)];
        }

        /// <summary>
        /// Gắn model của ô vào `holder` (khung con "Fit" → model), bỏ collider, tự khớp cỡ / gốc / trục, ghi bảng soát.
        /// null = ô không có file (hoặc DEV tắt) → chỗ gọi dựng bản code như cũ.
        /// </summary>
        public static PropMount Mount(string slot, Transform holder, int seed = 0)
        {
            PropSlot info = PropCatalog.Get(slot);
            GameObject prefab = info != null ? Pick(slot, seed) : null;
            bool standIn = false;
            if (prefab == null && info != null && PropCatalog.StandIn(slot) is string alt)   // chưa có file riêng: mượn model thật cùng kiểu
            {
                prefab = Pick(alt, seed);
                standIn = prefab != null;
            }
            if (prefab == null || holder == null) return null;
            var fit = new GameObject("Fit").transform;
            fit.SetParent(holder, false);
            GameObject go = UnityEngine.Object.Instantiate(prefab, fit);
            go.name = prefab.name;
            ModelTextures.Fill(go, prefab.name);   // ảnh màu riêng khi Unity không gắn ảnh nhúng của FBX
            SoftModel.Apply(go, info.Group == PropGroup.Food ? 0.16f : 0.05f);   // chiếu sáng cùng kiểu với cả vườn
            Prepare(go, info.Group == PropGroup.Food || (info.Group == PropGroup.Shop && info.Pivot == PropPivot.Center) || (info.Group == PropGroup.Walk && info.Size.Y < 0.48f));   // món nhỏ sát đất: không đổ bóng
            Measure(fit, go, out Vector3 mn, out Vector3 mx, out int tris);
            PropFitResult r = PropCatalog.Fit(info, new NVec3(mn.x, mn.y, mn.z), new NVec3(mx.x, mx.y, mx.z), tris);
            fit.localRotation = Quaternion.Euler(0f, r.Yaw, 0f);
            fit.localScale = Vector3.one * r.Scale;
            fit.localPosition = new Vector3(r.Offset.X, r.Offset.Y, r.Offset.Z);
            var m = new PropMount
            {
                Slot = info, Model = go, Fit = fit, StandIn = standIn,
                Min = new Vector3(r.Min.X, r.Min.Y, r.Min.Z), Max = new Vector3(r.Max.X, r.Max.Y, r.Max.Z),
            };
            Report(info, prefab.name, mx - mn, tris, r, m);
            return m;
        }

        /// <summary>Bỏ collider có sẵn (game tự tạo collider theo cỡ chuẩn), đồ ăn nhỏ không đổ bóng.</summary>
        public static void Prepare(GameObject go, bool noShadow)
        {
            foreach (Collider c in go.transform.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.DestroyImmediate(c);
            if (!noShadow) return;
            foreach (Renderer r in go.transform.GetComponentsInChildren<Renderer>(true)) r.shadowCastingMode = ShadowCastingMode.Off;
        }

        /// <summary>Khung bao model trong khung `space` (dùng khung lưới của từng phần, nên khung giữ có xoay / co giãn vẫn đo đúng) + số tam giác (LOD0).</summary>
        public static void Measure(Transform space, GameObject go, out Vector3 mn, out Vector3 mx, out int tris)
        {
            mn = mx = Vector3.zero;
            tris = 0;
            bool any = false;
            var farLods = new HashSet<Renderer>();
            foreach (LODGroup g in go.transform.GetComponentsInChildren<LODGroup>(true))
            {
                LOD[] lods = g.GetLODs();
                for (int l = 1; l < lods.Length; l++)
                    if (lods[l].renderers != null)
                        foreach (Renderer lr in lods[l].renderers) if (lr != null) farLods.Add(lr);
            }
            foreach (Renderer rd in go.transform.GetComponentsInChildren<Renderer>(true))
            {
                if (farLods.Contains(rd)) continue;
                Mesh mesh = rd is SkinnedMeshRenderer sk ? sk.sharedMesh : rd.GetComponent<MeshFilter>() is MeshFilter mf ? mf.sharedMesh : null;
                if (mesh == null) continue;
                Bounds b = mesh.bounds;   // lưới da (skinned) cũng lấy khung lưới gốc: xương đang ở dáng nghỉ nên khớp đúng, localBounds tính theo xương gốc dễ lệch
                Vector3 c = b.center, e = b.extents;
                for (int k = 0; k < 8; k++)
                {
                    var corner = new Vector3(c.x + ((k & 1) != 0 ? e.x : -e.x), c.y + ((k & 2) != 0 ? e.y : -e.y), c.z + ((k & 4) != 0 ? e.z : -e.z));
                    Vector3 q = space.InverseTransformPoint(rd.transform.TransformPoint(corner));
                    if (!any) { mn = q; mx = q; any = true; }
                    else { mn = Vector3.Min(mn, q); mx = Vector3.Max(mx, q); }
                }
                for (int s = 0; s < mesh.subMeshCount; s++) tris += (int)(mesh.GetIndexCount(s) / 3);
            }
        }

        private static void Report(PropSlot info, string file, Vector3 measured, int tris, PropFitResult r, PropMount m)
        {
            foreach (PropModelReport old in ReportList)
                if (old.File == file) return;
            var missing = new List<string>();
            foreach (string p in info.Parts)
                if (p != "Tint" && m.Part(p) == null) missing.Add(p);
            var rep = new PropModelReport
            {
                Slot = info.Name, File = file, Title = info.Title, Measured = measured, Tris = tris, Fit = r,
                MissingParts = string.Join(", ", missing),
                Verdict = PropCatalog.Verdict(info, r, tris) + (missing.Count > 0 ? "; chưa tách phần " + string.Join(", ", missing) + " (game dùng phần dựng bằng code)" : ""),
            };
            ReportList.Add(rep);
            string line = "[PawAI] Model đồ vật " + file + ": " + measured.x.ToString("0.00") + " × " + measured.y.ToString("0.00") + " × " +
                          measured.z.ToString("0.00") + " → " + r.Size.X.ToString("0.00") + " × " + r.Size.Y.ToString("0.00") + " × " + r.Size.Z.ToString("0.00") +
                          " m, " + tris + " tam giác (ngân sách " + info.TriBudget + ") — " + rep.Verdict;
            if (rep.Ok) Debug.Log(line);
            else Debug.LogWarning(line + ". Xem Docs/MODEL_GEN_PLAN.md");
        }

        /// <summary>Tìm phần con theo tên (sâu, bỏ hậu tố ".001" Blender thêm khi trùng tên).</summary>
        public static Transform FindPart(Transform root, string name)
        {
            if (root == null || string.IsNullOrEmpty(name)) return null;
            for (int i = 0; i < root.childCount; i++)
            {
                Transform c = root.GetChild(i);
                if (SameName(c.name, name)) return c;
                Transform d = FindPart(c, name);
                if (d != null) return d;
            }
            return null;
        }

        private static bool SameName(string n, string want) =>
            n == want || (n.StartsWith(want, StringComparison.Ordinal) && n.Length > want.Length && n[want.Length] == '.');

        /// <summary>
        /// Tô màu model (hình nộm 3 mức, bát món nấu): phần / vật liệu có chữ "Tint" trong tên nhận màu `color` (trộn `marked`, 1 = đúng màu);
        /// model không đánh dấu phần nào thì cả model trộn `whole` (0 = để nguyên). Gọi lại nhiều lần vẫn tính từ màu gốc.
        /// </summary>
        public static void Tint(GameObject go, Color color, float marked = 1f, float whole = 0.4f)
        {
            if (go == null) return;
            PropTint state = go.GetComponent<PropTint>() ?? go.AddComponent<PropTint>();
            state.Apply(go, color, marked, whole);
        }
    }

    /// <summary>Giữ bản vật liệu riêng + màu gốc để tô lại nhiều lần (không sửa vật liệu dùng chung của file).</summary>
    public sealed class PropTint : MonoBehaviour
    {
        private readonly List<Material> _mats = new List<Material>();
        private readonly List<Color> _orig = new List<Color>();
        private readonly List<bool> _marked = new List<bool>();
        private bool _ready, _anyMarked;

        public void Apply(GameObject go, Color color, float marked, float whole)
        {
            if (!_ready) Collect(go);
            for (int i = 0; i < _mats.Count; i++)
            {
                if (_mats[i] == null) continue;
                float k = _anyMarked ? (_marked[i] ? marked : 0f) : whole;
                MatColor.Set(_mats[i], Color.Lerp(_orig[i], color, k));
            }
        }

        private void Collect(GameObject go)
        {
            _ready = true;
            foreach (Renderer r in go.transform.GetComponentsInChildren<Renderer>(true))
            {
                bool part = HasTint(r.transform, go.transform);
                Material[] src = r.sharedMaterials;
                var copy = new Material[src.Length];
                for (int i = 0; i < src.Length; i++)
                {
                    if (src[i] == null) continue;
                    copy[i] = new Material(src[i]);
                    bool mark = part || src[i].name.IndexOf("Tint", StringComparison.OrdinalIgnoreCase) >= 0;
                    _mats.Add(copy[i]);
                    _orig.Add(MatColor.Get(copy[i]));
                    _marked.Add(mark);
                    _anyMarked |= mark;
                }
                r.sharedMaterials = copy;
            }
        }

        private static bool HasTint(Transform t, Transform stop)
        {
            for (; t != null; t = t.parent)
            {
                if (t.name.IndexOf("Tint", StringComparison.OrdinalIgnoreCase) >= 0) return true;
                if (t == stop) break;
            }
            return false;
        }
    }

    /// <summary>
    /// Món bay (đồ ăn từ giỏ / quầy vào miệng bé): model ngoài của ô bay theo đường vòng rồi biến mất.
    /// Không có model → trả null, chỗ gọi giữ nguyên hiệu ứng cũ (hoặc không có gì như trước).
    /// </summary>
    public sealed class PropFly : MonoBehaviour
    {
        private Vector3 _from;
        private Func<Vector3> _to;
        private float _t, _dur, _delay, _arc;
        private Vector3 _scale;

        public static PropFly Launch(string slot, Transform parent, Vector3 from, Func<Vector3> to, float duration = 0.55f, float delay = 0f,
                                     float arc = 0.6f, Action<GameObject> tint = null, float size = 1f)
        {
            if (to == null || !PropModels.Has(slot)) return null;
            var root = new GameObject("Fly_" + slot);
            root.transform.SetParent(parent, false);
            root.transform.position = from;
            if (PropModels.Mount(slot, root.transform) is PropMount m) tint?.Invoke(m.Model);
            PropFly f = root.AddComponent<PropFly>();
            f._from = from;
            f._to = to;
            f._dur = Mathf.Max(0.05f, duration);
            f._delay = delay;
            f._arc = arc;
            f._scale = Vector3.one * size;
            root.transform.localScale = f._scale;
            if (delay > 0f) root.transform.localScale = Vector3.zero;   // chờ tới lượt bay thì mới hiện
            return f;
        }

        private void Update()
        {
            if (_delay > 0f)
            {
                _delay -= Time.deltaTime;
                return;
            }
            _t += Time.deltaTime / _dur;
            float k = Mathf.Clamp01(_t);
            Vector3 to = _to();
            Vector3 p = Vector3.Lerp(_from, to, k);
            p.y += Mathf.Sin(k * Mathf.PI) * _arc;
            transform.position = p;
            transform.localScale = _scale * Mathf.Lerp(1f, 0.35f, k * k);
            transform.Rotate(0f, 360f * Time.deltaTime, 0f);
            if (_t >= 1f) Destroy(gameObject);
        }
    }
}
