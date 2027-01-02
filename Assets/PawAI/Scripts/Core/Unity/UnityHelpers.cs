using System.Collections.Generic;
using UnityEngine;
using NVec2 = System.Numerics.Vector2;

namespace PawAI.Core.Unity
{
    /// <summary>Đổi tọa độ logic (Vector2 mặt đất X, Y) <-> Unity (Vector3 x, 0, z).</summary>
    public static class VecExt
    {
        public static Vector3 ToWorld(this NVec2 p, float y = 0f) => new Vector3(p.X, y, p.Y);
        public static NVec2 ToGround(this Vector3 v) => new NVec2(v.x, v.z);
        public static System.Numerics.Vector3 ToNumerics(this Vector3 v) => new System.Numerics.Vector3(v.x, v.y, v.z);
        public static NVec2 ToNumerics(this Vector2 v) => new NVec2(v.x, v.y);
        public static Vector2 ToUnity(this NVec2 v) => new Vector2(v.X, v.Y);
    }

    /// <summary>
    /// Màu chính của vật liệu bất kể shader: _BaseColor (URP, PawAI/Model, ModelSkin...) hoặc _Color (shader cũ).
    /// Material.color đòi shader có _Color hoặc [MainColor], thiếu thì Unity báo lỗi mỗi lần gọi; shader không có màu thì bỏ qua.
    /// </summary>
    public static class MatColor
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        public static bool Has(Material m) => m != null && (m.HasProperty(BaseColorId) || m.HasProperty(ColorId));

        public static Color Get(Material m, Color fallback)
        {
            if (m == null) return fallback;
            if (m.HasProperty(BaseColorId)) return m.GetColor(BaseColorId);
            if (m.HasProperty(ColorId)) return m.GetColor(ColorId);
            return fallback;
        }

        public static Color Get(Material m) => Get(m, Color.white);

        public static void Set(Material m, Color c)
        {
            if (m == null) return;
            if (m.HasProperty(BaseColorId)) m.SetColor(BaseColorId, c);
            if (m.HasProperty(ColorId)) m.SetColor(ColorId, c);
        }
    }

    /// <summary>
    /// Tạo vật liệu URP Lit lúc chạy. Dùng chung 1 material gốc "Resources/PawAI/LitBase" (menu Setup tạo)
    /// để khi build, shader URP Lit chắc chắn được đóng gói.
    /// </summary>
    public static class MaterialFactory
    {
        private static Material _base, _glowBase;
        private static bool _glowLoaded;
        private static readonly Dictionary<long, Material> Cache = new Dictionary<long, Material>();
        private static readonly Dictionary<long, Material> GlowCache = new Dictionary<long, Material>();

        /// <summary>
        /// Vật liệu tự sáng, không nhận ánh sáng (Phase 10.1: đom đóm, sao trên mặt hồ, đèn ngủ, đèn chòi).
        /// Màu lớn hơn 1 (HDR) thì Bloom làm nó tỏa sáng trong đêm. Dùng material gốc "Resources/PawAI/GlowBase" (URP Unlit,
        /// menu PawAI ▸ Setup Project và menu Build tự tạo) để bản build chắc chắn có shader Unlit. Chưa có file đó:
        /// Editor tự tìm shader; bản build đành dùng Lit (vẫn thấy, chỉ không tỏa sáng).
        /// </summary>
        public static Material Glow(Color color)
        {
            long key = ((long)Mathf.Clamp(Mathf.RoundToInt(color.r * 40f), 0, 4095) << 24) |
                       ((long)Mathf.Clamp(Mathf.RoundToInt(color.g * 40f), 0, 4095) << 12) |
                       (long)Mathf.Clamp(Mathf.RoundToInt(color.b * 40f), 0, 4095);
            if (GlowCache.TryGetValue(key, out Material m) && m != null) return m;
            Material root = GlowBase;
            m = new Material(root != null ? root : Base) { color = color };
            GlowCache[key] = m;
            return m;
        }

        private static Material GlowBase
        {
            get
            {
                if (_glowLoaded) return _glowBase;
                _glowLoaded = true;
                _glowBase = Resources.Load<Material>("PawAI/GlowBase");
                if (_glowBase != null) return _glowBase;
                Shader sh = Shader.Find("Universal Render Pipeline/Unlit");
                if (sh != null) _glowBase = new Material(sh);
                Debug.LogWarning("[PawAI] Chưa có Resources/PawAI/GlowBase — chạy menu PawAI ▸ Setup Project (để đèn / đom đóm tỏa sáng trong bản build).");
                return _glowBase;
            }
        }

        public static Material Lit(Color color, float smoothness = 0.2f, float metallic = 0f)
        {
            Color32 c = color;
            long key = ((long)c.r << 40) | ((long)c.g << 32) | ((long)c.b << 24) | ((long)c.a << 16)
                       | ((long)Mathf.RoundToInt(smoothness * 100f) << 8) | (long)Mathf.RoundToInt(metallic * 100f);
            if (Cache.TryGetValue(key, out Material m) && m != null) return m;
            m = new Material(Base) { color = color };
            if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smoothness);
            if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metallic);
            Cache[key] = m;
            return m;
        }

        private static Material Base
        {
            get
            {
                if (_base != null) return _base;
                _base = Resources.Load<Material>("PawAI/LitBase");
                if (_base == null)
                {
                    Shader sh = Shader.Find("Universal Render Pipeline/Lit");
                    if (sh == null) sh = Shader.Find("Standard");
                    _base = new Material(sh);
                    Debug.LogWarning("[PawAI] Chưa có Resources/PawAI/LitBase — chạy menu PawAI ▸ Setup Project (cần cho bản build).");
                }
                return _base;
            }
        }
    }

    /// <summary>Tạo khối cơ bản có màu (thú tạm, đồ vật trong vườn dựng bằng code).</summary>
    public static class Prim
    {
        public static GameObject Make(PrimitiveType type, Transform parent, Vector3 localPos, Vector3 scale, Color color,
                                      bool keepCollider = false, float smoothness = 0.2f, Quaternion? rotation = null,
                                      string name = null)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            if (name != null) go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localRotation = rotation ?? Quaternion.identity;
            go.transform.localScale = scale;
            go.GetComponent<Renderer>().sharedMaterial = MaterialFactory.Lit(color, smoothness);
            // xóa ngay (không đợi cuối frame) để NavMesh không gom nhầm collider trang trí
            if (!keepCollider) Object.DestroyImmediate(go.GetComponent<Collider>());
            return go;
        }

        public static Color Hex(string hex) => ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.magenta;

        public static Transform Group(Transform parent, string name, Vector3 localPos = default)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = localPos;
            return t;
        }
    }
}
