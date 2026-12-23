using PawAI.Core.Unity;
using UnityEngine;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Số đo khớp mềm của 1 loài (shader PawAI/Critter): mét, gốc giữa hai chân, +Z = đầu. Khớp = (cao, trước, trục nghiêng về trước (radian), nửa bề rộng
    /// vùng chuyển); chân = (hông cao, hông trước, nửa bề dày, độ cao khớp gối). Đo trên lưới model thật; để 0 = không có khớp đó.
    /// </summary>
    public sealed class CritterRig
    {
        public string Slot;

        /// <summary>Chiều cao đứng (m).</summary>
        public float Size;

        public Vector4 A, B, C, LegF, LegB;

        public static readonly CritterRig Duck = new CritterRig
        {
            Slot = "Critter_Duck", Size = 0.34f, A = new Vector4(0.205f, 0.1f, 0.1f, 0.035f), B = new Vector4(0.258f, 0.1f, 0.1f, 0.025f),
        };

        public static readonly CritterRig Duckling = new CritterRig
        {
            Slot = "Critter_Duckling", Size = 0.15f, B = new Vector4(0.082f, 0.024f, 0f, 0.01f),
        };

        public static readonly CritterRig Deer = new CritterRig
        {
            Slot = "Critter_Deer", Size = 1.25f, A = new Vector4(0.73f, 0.24f, 0.9f, 0.11f), B = new Vector4(0.97f, 0.35f, 0.9f, 0.07f),
            LegF = new Vector4(0.54f, 0.16f, 0.1f, 0.27f), LegB = new Vector4(0.6f, -0.4f, 0.17f, 0.33f),
        };

        /// <summary>Thỏ: A = hông (gập cả thân cho hai chân trước chạm đất), B = cổ, C = tai.</summary>
        public static readonly CritterRig Rabbit = new CritterRig
        {
            Slot = "Critter_Rabbit", Size = 0.32f, A = new Vector4(0.06f, -0.035f, 0f, 0.035f), B = new Vector4(0.168f, 0.03f, 0.1f, 0.018f), C = new Vector4(0.246f, 0.025f, 0f, 0.012f),
        };
    }

    /// <summary>
    /// 1 con thú nhỏ sống trong vườn (23/12): model Resources/Garden/Models/Critter_* (1 lưới, không xương) + shader khớp mềm PawAI/Critter.
    /// Root = chỗ đứng + hướng, Body = nhún / chúi / nghiêng; góc khớp đặt bằng <see cref="Bend"/>, <see cref="Legs"/>.
    /// </summary>
    public sealed class GardenCritter
    {
        public Transform Root { get; private set; }

        /// <summary>Khung thân, gốc ở `lift` mét trên bàn chân (vịt: mực nước, để chúc đầu quanh mực nước).</summary>
        public Transform Body { get; private set; }

        private Material _mat;

        public static GardenCritter Create(CritterRig rig, Transform parent, string name, float lift, bool shadow)
        {
            GameObject prefab = SceneryModels.Prefab(rig.Slot);
            Shader shader = Shader.Find("PawAI/Critter");
            if (prefab == null || shader == null || !shader.isSupported) return null;
            Transform root = Prim.Group(null, name), body = Prim.Group(root, "Body");   // đo lúc còn ở gốc toạ độ
            Transform feet = Prim.Group(body, "Feet");
            GameObject go = Fit(prefab, rig.Size, false, feet);
            if (go == null)
            {
                Object.Destroy(root.gameObject);
                return null;
            }
            var c = new GardenCritter { Root = root, Body = body };
            foreach (MeshRenderer r in go.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.sharedMaterial == null) continue;
                Material m = c._mat = new Material(shader) { name = "Garden_" + rig.Slot };   // mỗi con 1 vật liệu: góc khớp khác nhau
                Material src = r.sharedMaterial;
                Texture tex = src.HasProperty("_BaseMap") ? src.GetTexture("_BaseMap") : null;
                if (tex == null && src.HasProperty("_MainTex")) tex = src.GetTexture("_MainTex");
                if (tex != null) m.SetTexture("_BaseMap", tex);
                Matrix4x4 fit = feet.worldToLocalMatrix * r.transform.localToWorldMatrix;
                Vector3 o = fit.MultiplyPoint3x4(Vector3.zero), x = fit.MultiplyPoint3x4(Vector3.right) - o, y = fit.MultiplyPoint3x4(Vector3.up) - o, z = fit.MultiplyPoint3x4(Vector3.forward) - o;
                m.SetVector("_Fit0", new Vector4(x.x, y.x, z.x, o.x));
                m.SetVector("_Fit1", new Vector4(x.y, y.y, z.y, o.y));
                m.SetVector("_Fit2", new Vector4(x.z, y.z, z.z, o.z));
                m.SetVector("_JointA", rig.A);
                m.SetVector("_JointB", rig.B);
                m.SetVector("_JointC", rig.C);
                m.SetVector("_LegF", rig.LegF);
                m.SetVector("_LegB", rig.LegB);
                r.sharedMaterial = m;
                r.shadowCastingMode = shadow ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off;
            }
            feet.localPosition = new Vector3(0f, -lift, 0f);
            root.SetParent(parent, false);
            return c;
        }

        /// <summary>Góc khớp (radian): a, b, c = gập ở khớp A, B, C (dương = cúi về trước), turn = ngoảnh ngang ở khớp B (dương = sang phải).</summary>
        public void Bend(float a, float b, float c, float turn) => _mat?.SetVector("_Bend", new Vector4(a, b, c, turn));

        /// <summary>4 chân (trước trái, trước phải, sau trái, sau phải): đưa cả chân (dương = ra sau), gập ống chân.</summary>
        public void Legs(Vector4 swing, Vector4 knee)
        {
            _mat?.SetVector("_Swing", swing);
            _mat?.SetVector("_Knee", knee);
        }

        public void Destroy()
        {
            if (_mat != null) Object.Destroy(_mat);
        }

        /// <summary>
        /// Đặt model thú vào khung `body` (dùng chung với màn đi dạo): co cho cao đúng `size` mét (`byLength`: dài đúng `size`, cá), chân chạm gốc khung
        /// (cá: tâm ở gốc). Khung phải đang ở tỉ lệ 1. null = model hỏng, không có lưới.
        /// </summary>
        public static GameObject Fit(GameObject prefab, float size, bool byLength, Transform body)
        {
            var fit = new GameObject("Fit").transform;
            GameObject go = Object.Instantiate(prefab, fit);
            go.name = prefab.name;
            ModelTextures.Fill(go, prefab.name);
            SceneryModels.Prepare(go, true);
            Renderer[] rs = go.GetComponentsInChildren<Renderer>(true);
            if (rs.Length == 0)
            {
                Object.Destroy(fit.gameObject);
                return null;
            }
            Bounds b = rs[0].bounds;
            for (int i = 1; i < rs.Length; i++) b.Encapsulate(rs[i].bounds);
            float measured = byLength ? Mathf.Max(b.size.x, b.size.z) : b.size.y;
            Vector3 anchor = byLength ? b.center : new Vector3(b.center.x, b.min.y, b.center.z);
            go.transform.position -= anchor;
            fit.localScale = Vector3.one * (measured > 1e-4f ? size / measured : 1f);
            fit.SetParent(body, false);
            return go;
        }
    }
}
