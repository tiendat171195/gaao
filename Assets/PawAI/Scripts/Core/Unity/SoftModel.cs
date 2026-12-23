using System;
using System.Collections.Generic;
using UnityEngine;

namespace PawAI.Core.Unity
{
    /// <summary>
    /// Model nhập từ FBX / GLB (vật liệu URP Lit) đổi sang shader PawAI/Model: chiếu sáng mềm, bóng mây trôi, ướt sẫm khi mưa, ăn ánh đèn đêm
    /// y như cỏ cây quanh nó (23/12 — trước đồ vật giữ URP Lit: bóng nhựa, đứng giữa mưa vẫn khô). Giữ nguyên ảnh, màu, cắt alpha, số mặt, tên vật liệu.
    /// Bản đổi dùng chung theo vật liệu gốc. Thiếu shader → để nguyên vật liệu gốc.
    /// </summary>
    public static class SoftModel
    {
        private static Shader _shader;
        private static bool _checked;
        private static readonly Dictionary<string, Material> Cache = new Dictionary<string, Material>();

        /// <summary>Shader PawAI/Model (null = thiếu hoặc máy không chạy được).</summary>
        public static Shader Shader
        {
            get
            {
                if (_checked) return _shader;
                _checked = true;
                Shader s = UnityEngine.Shader.Find("PawAI/Model");
                _shader = s != null && s.isSupported ? s : null;
                if (_shader == null) Debug.LogWarning("[PawAI] Thiếu shader PawAI/Model — model ngoài giữ vật liệu gốc.");
                return _shader;
            }
        }

        public static void ClearCache() => Cache.Clear();

        /// <summary>Đổi mọi vật liệu của model `go`. `gloss` = độ bóng (gỗ, đá ~0,05; đồ ăn, gốm ~0,15).</summary>
        public static void Apply(GameObject go, float gloss)
        {
            if (go == null || Shader == null) return;
            foreach (Renderer r in go.transform.GetComponentsInChildren<Renderer>(true))
            {
                Material[] mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    Material src = mats[i];
                    if (src == null || src.shader == null || src.shader.name.StartsWith("PawAI/", StringComparison.Ordinal)) continue;
                    string key = src.GetInstanceID() + "|" + gloss;
                    if (!Cache.TryGetValue(key, out Material m) || m == null)
                    {
                        m = From(src, Shader);
                        m.SetFloat("_Gloss", gloss);
                        Cache[key] = m;
                    }
                    mats[i] = m;
                    changed = true;
                }
                if (changed) r.sharedMaterials = mats;
            }
        }

        /// <summary>Vật liệu PawAI/Model mới mang ảnh + màu + cắt alpha + số mặt của vật liệu gốc (URP Lit / Standard / glTF), không lay gió.</summary>
        public static Material From(Material src, Shader shader)
        {
            var m = new Material(shader) { name = src.name };
            Texture tex = src.HasProperty("_BaseMap") ? src.GetTexture("_BaseMap") : null;
            if (tex == null && src.HasProperty("_MainTex")) tex = src.GetTexture("_MainTex");
            if (tex == null && src.HasProperty("baseColorTexture")) tex = src.GetTexture("baseColorTexture");
            if (tex != null)
            {
                m.SetTexture("_BaseMap", tex);
                string prop = src.HasProperty("_BaseMap") && src.GetTexture("_BaseMap") == tex ? "_BaseMap" : "_MainTex";
                if (src.HasProperty(prop))
                {
                    m.SetTextureScale("_BaseMap", src.GetTextureScale(prop));
                    m.SetTextureOffset("_BaseMap", src.GetTextureOffset(prop));
                }
            }
            m.SetColor("_BaseColor", MatColor.Get(src));
            bool clip = src.IsKeywordEnabled("_ALPHATEST_ON") || (src.HasProperty("_AlphaClip") && src.GetFloat("_AlphaClip") > 0.5f) ||
                        (src.HasProperty("_Surface") && src.GetFloat("_Surface") > 0.5f) || src.renderQueue == 2450;
            m.SetFloat("_AlphaClip", clip ? 1f : 0f);
            m.SetFloat("_Cutoff", src.HasProperty("_Cutoff") ? Mathf.Clamp(src.GetFloat("_Cutoff"), 0.2f, 0.8f) : 0.5f);
            m.SetFloat("_Cull", clip ? 0f : src.HasProperty("_Cull") ? src.GetFloat("_Cull") : 2f);   // lá / cánh hoa thẻ: 2 mặt
            m.renderQueue = clip ? 2450 : 2000;
            return m;
        }
    }
}
