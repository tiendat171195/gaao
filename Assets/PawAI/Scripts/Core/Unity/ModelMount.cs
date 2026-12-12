using System.Collections.Generic;
using UnityEngine;

namespace PawAI.Core.Unity
{
    /// <summary>
    /// Gắn 1 model ngoài (Resources, FBX) không thuộc ô đồ vật / cảnh vật: quái săn, cây bãi săn. Co đều theo bề cao muốn có, đáy chạm gốc,
    /// giữa theo ngang, xoay trục `turn` trước khi đo. Không có file (hoặc DEV tắt model ngoài) → null, chỗ gọi dựng bản code như cũ.
    /// </summary>
    public static class ModelMount
    {
        private static readonly Dictionary<string, GameObject> Cache = new Dictionary<string, GameObject>();

        public static void ClearCache() => Cache.Clear();

        public static GameObject Load(string path)
        {
            if (!PropModels.Enabled || string.IsNullOrEmpty(path)) return null;
            if (Cache.TryGetValue(path, out GameObject p)) return p;
            p = Resources.Load<GameObject>(path);
            Cache[path] = p;
            if (p != null) Debug.Log("[PawAI] Dùng model ngoài " + path);
            return p;
        }

        public static bool Has(string path) => Load(path) != null;

        /// <summary>
        /// Gắn model `path` vào `parent` tại `localPos`, xoay quanh trục đứng `yaw` độ, bề cao `height` m. Trả khung giữ (con "Fit" → "Turn" → model)
        /// và cỡ sau khi co; null = không có file.
        /// </summary>
        public static Transform Place(string path, Transform parent, Vector3 localPos, float height, float yaw, Quaternion turn, out Vector3 size)
        {
            size = Vector3.zero;
            GameObject prefab = Load(path);
            if (prefab == null || parent == null || height <= 0f) return null;
            var holder = new GameObject(prefab.name).transform;
            holder.SetParent(parent, false);
            holder.localPosition = localPos;
            holder.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var fit = new GameObject("Fit").transform;
            fit.SetParent(holder, false);
            var spin = new GameObject("Turn").transform;
            spin.SetParent(fit, false);
            spin.localRotation = turn;
            GameObject go = Object.Instantiate(prefab, spin);
            go.name = prefab.name;
            ModelTextures.Fill(go, prefab.name);
            PropModels.Prepare(go, false);
            PropModels.Measure(fit, go, out Vector3 mn, out Vector3 mx, out int _);
            float h = mx.y - mn.y;
            float k = h > 1e-4f ? height / h : 1f;
            fit.localScale = Vector3.one * k;
            fit.localPosition = new Vector3(-(mn.x + mx.x) * 0.5f * k, -mn.y * k, -(mn.z + mx.z) * 0.5f * k);
            size = (mx - mn) * k;
            return holder;
        }
    }
}
