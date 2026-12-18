using System.Collections.Generic;
using UnityEngine;

namespace PawAI.Core.Unity
{
    /// <summary>
    /// Ảnh màu của model AI (Hunyuan3D...) để riêng ở Resources/ModelTextures/&lt;TênFile&gt;_Albedo.
    /// Ảnh nhúng sẵn trong FBX không phải lúc nào Unity cũng gắn vào vật liệu (bản chạy thử 12/12: chòi, cây, đá, mèo trắng trơn),
    /// nên lúc gắn model game kiểm tra: vật liệu nào chưa có ảnh màu thì lấy bản sao vật liệu + gắn ảnh riêng này.
    /// Vật liệu đã có ảnh (Unity nhập được ảnh nhúng) thì để nguyên. Không có file ảnh riêng thì cũng để nguyên.
    /// </summary>
    public static class ModelTextures
    {
        public const string Folder = "ModelTextures/";

        private static readonly Dictionary<string, Texture2D> TexCache = new Dictionary<string, Texture2D>();
        private static readonly Dictionary<string, Material> MatCache = new Dictionary<string, Material>();

        /// <summary>Tên file ảnh cho model `file` (không đuôi), vd "Zone_Bed" → "ModelTextures/Zone_Bed_Albedo".</summary>
        public static string PathFor(string file) => Folder + file + "_Albedo";

        /// <summary>Ảnh màu riêng của model (null = không có).</summary>
        public static Texture2D For(string file)
        {
            if (string.IsNullOrEmpty(file)) return null;
            if (TexCache.TryGetValue(file, out Texture2D t)) return t;
            t = Resources.Load<Texture2D>(PathFor(file));
            TexCache[file] = t;
            return t;
        }

        /// <summary>Vật liệu đã có ảnh màu thật (URP Lit: _BaseMap, Standard / glTF: _MainTex, baseColorTexture).</summary>
        public static bool HasBaseMap(Material m) => BaseMapOf(m) != null;

        /// <summary>
        /// Ảnh màu của vật liệu (null = không có). Ảnh bé xíu (≤ 8 px: ảnh trắng / xám mặc định Unity gắn khi không đọc được ảnh nhúng)
        /// coi như không có, để game gắn ảnh riêng thay vì để model trắng / xám trơn.
        /// </summary>
        public static Texture BaseMapOf(Material m)
        {
            if (m == null) return null;
            foreach (string p in BaseMapProps)
            {
                if (!m.HasProperty(p)) continue;
                Texture t = m.GetTexture(p);
                if (t != null && (t.width > 8 || t.height > 8)) return t;
            }
            return null;
        }

        private static readonly string[] BaseMapProps = { "_BaseMap", "_MainTex", "baseColorTexture" };

        /// <summary>
        /// Gắn ảnh màu riêng của model `file` vào mọi vật liệu chưa có ảnh trong `go` (bản sao vật liệu dùng chung theo file).
        /// Trả số vật liệu đã gắn ảnh. Gọi ngay sau Instantiate, trước khi code khác đọc ảnh của vật liệu (gió, da DNA...).
        /// </summary>
        public static int Fill(GameObject go, string file)
        {
            if (go == null || string.IsNullOrEmpty(file)) return 0;
            Texture2D tex = null;
            bool looked = false;
            int n = 0;
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                Material[] mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    Material src = mats[i];
                    if (src == null || HasBaseMap(src)) continue;
                    if (!looked)
                    {
                        tex = For(file);
                        looked = true;
                    }
                    if (tex == null) return n;
                    mats[i] = WithTexture(src, file, tex);
                    changed = true;
                    n++;
                }
                if (changed) r.sharedMaterials = mats;
            }
            return n;
        }

        private static Material WithTexture(Material src, string file, Texture2D tex)
        {
            string key = src.GetInstanceID() + "|" + file;
            if (MatCache.TryGetValue(key, out Material m) && m != null) return m;
            m = new Material(src) { name = src.name };
            if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
            if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tex);
            // màu vật liệu FBX từ Blender là xám 0,8: có ảnh rồi thì để trắng cho ảnh hiện đúng màu
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
            if (m.HasProperty("_Color")) m.SetColor("_Color", Color.white);
            MatCache[key] = m;
            return m;
        }
    }
}
