using System.Collections.Generic;
using PawAI.Core.Unity;
using PawAI.Garden.Scenery;
using UnityEngine;
using NVec3 = System.Numerics.Vector3;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Vườn sống động: model ngoài có ảnh riêng (Hunyuan3D, Meshy... — vật liệu KHÔNG tên PawAI_*) đổi sang shader PawAI/Model để
    /// lay theo gió như cây / hoa dựng bằng code, nhận bóng mây trôi, ướt sẫm khi mưa, chiếu sáng mềm cùng kiểu với cả vườn.
    /// Độ lay từng đỉnh tính theo dáng model (<see cref="WindBake"/>): gốc + thân đứng yên, tán / bông lay, mép tán lay nhiều hơn.
    /// Lưới bật Read/Write: nướng vào UV3 của bản sao lưới (dùng chung cho mọi chỗ đặt cùng file, gộp lô vẽ vẫn được).
    /// Lưới không Read/Write: shader tự tính theo độ cao trong khung lưới. Thiếu shader → giữ nguyên vật liệu gốc (không hỏng gì).
    /// </summary>
    public static class SceneryModelWind
    {
        /// <summary>Tắt được từ bảng DEV (đổi xong vào lại vườn).</summary>
        public static bool Enabled = true;

        private static readonly Dictionary<string, Material> MatCache = new Dictionary<string, Material>();
        private static readonly Dictionary<string, Mesh> MeshCache = new Dictionary<string, Mesh>();
        private static MaterialPropertyBlock _mpb;

        /// <summary>Xóa bộ nhớ đệm (vào lại vườn sau khi đổi model).</summary>
        public static void ClearCache()
        {
            MatCache.Clear();
            MeshCache.Clear();
        }

        /// <summary>
        /// Gọi sau khi gắn model vào khung `holder` (khung đang thẳng đứng, tỉ lệ 1, gốc = chân món). `file` = tên file model (nướng 1 lần mỗi file).
        /// </summary>
        public static void Apply(string slot, string file, GameObject go, Transform holder)
        {
            if (!Enabled || go == null || holder == null) return;
            Shader shader = SoftModel.Shader;
            if (shader == null) return;
            SlotInfo info = SceneryCatalog.Get(slot);
            WindProfile prof = info != null ? WindProfiles.For(info.Kind, slot) : WindProfile.Still;
            bool plant = prof.Moves;

            // khung bao cả model trong khung holder (mọi lưới con)
            var filters = go.GetComponentsInChildren<MeshFilter>(true);
            bool any = false;
            Vector3 mn = Vector3.zero, mx = Vector3.zero;
            foreach (MeshFilter f in filters)
            {
                if (f.sharedMesh == null) continue;
                Matrix4x4 m = holder.worldToLocalMatrix * f.transform.localToWorldMatrix;
                Bounds b = f.sharedMesh.bounds;
                for (int k = 0; k < 8; k++)
                {
                    Vector3 c = b.center + Vector3.Scale(b.extents, new Vector3((k & 1) != 0 ? 1f : -1f, (k & 2) != 0 ? 1f : -1f, (k & 4) != 0 ? 1f : -1f));
                    Vector3 q = m.MultiplyPoint3x4(c);
                    if (!any) { mn = q; mx = q; any = true; }
                    else { mn = Vector3.Min(mn, q); mx = Vector3.Max(mx, q); }
                }
            }
            if (!any) return;

            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (r is SkinnedMeshRenderer) continue;
                Material[] mats = r.sharedMaterials;
                MeshFilter mf = r.GetComponent<MeshFilter>();
                Mesh mesh = mf != null ? mf.sharedMesh : null;
                bool baked = plant && mesh != null && mesh.isReadable;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    Material src = mats[i];
                    if (src == null || src.name.StartsWith("PawAI_") || src.name.StartsWith("Garden_") || src.shader == shader) continue;
                    mats[i] = Convert(src, slot, prof, baked, shader);
                    changed = true;
                }
                if (!changed) continue;
                r.sharedMaterials = mats;
                if (!plant || mesh == null) continue;
                if (baked) mf.sharedMesh = Bake(slot, file, mesh, holder.worldToLocalMatrix * mf.transform.localToWorldMatrix, mn, mx, prof);
                else
                {
                    // không đọc được đỉnh: shader lay theo độ cao trong khung lưới
                    if (_mpb == null) _mpb = new MaterialPropertyBlock();
                    r.GetPropertyBlock(_mpb);
                    _mpb.SetFloat("_ModelMinY", mesh.bounds.min.y);
                    _mpb.SetFloat("_ModelHeight", Mathf.Max(0.01f, mesh.bounds.size.y));
                    r.SetPropertyBlock(_mpb);
                }
            }
        }

        /// <summary>Vật liệu PawAI/Model giữ ảnh + màu + cắt alpha của vật liệu gốc (URP Lit / Standard / glTF), độ lay theo ô.</summary>
        private static Material Convert(Material src, string slot, WindProfile prof, bool baked, Shader shader)
        {
            string key = src.GetInstanceID() + "|" + slot + "|" + (baked ? "b" : "h");
            if (MatCache.TryGetValue(key, out Material cached) && cached != null) return cached;
            Material m = SoftModel.From(src, shader);
            m.name = "Garden_Model_" + src.name;
            m.SetFloat("_Sway", prof.Sway);
            m.SetFloat("_Trunk", prof.Trunk);
            m.SetFloat("_Flutter", prof.Flutter);
            m.SetFloat("_PetPush", prof.PetPush);
            m.SetFloat("_BakedWind", baked ? 1f : 0f);
            m.SetFloat("_Translucency", prof.Translucency);
            m.SetFloat("_Gloss", prof.Gloss);
            m.SetFloat("_Wrap", prof.Moves ? 0.45f : 0.3f);
            MatCache[key] = m;
            return m;
        }

        /// <summary>Bản sao lưới có UV3 = (độ lay, pha cụm lá) theo khung holder. Mỗi file + lưới nướng 1 lần.</summary>
        private static Mesh Bake(string slot, string file, Mesh mesh, Matrix4x4 toHolder, Vector3 mn, Vector3 mx, WindProfile prof)
        {
            string key = slot + "|" + file + "|" + mesh.GetInstanceID();
            if (MeshCache.TryGetValue(key, out Mesh cached) && cached != null) return cached;
            var copy = Object.Instantiate(mesh);
            copy.name = mesh.name + "_Wind";
            var verts = new List<Vector3>(mesh.vertexCount);
            copy.GetVertices(verts);
            var pts = new List<NVec3>(verts.Count);
            foreach (Vector3 v in verts)
            {
                Vector3 p = toHolder.MultiplyPoint3x4(v);
                pts.Add(new NVec3(p.x, p.y, p.z));
            }
            System.Numerics.Vector2[] w = WindBake.Bake(pts, new NVec3(mn.x, mn.y, mn.z), new NVec3(mx.x, mx.y, mx.z), prof);
            var uv3 = new List<Vector2>(w.Length);
            foreach (System.Numerics.Vector2 x in w) uv3.Add(new Vector2(x.X, x.Y));
            copy.SetUVs(3, uv3);
            MeshCache[key] = copy;
            return copy;
        }
    }
}
