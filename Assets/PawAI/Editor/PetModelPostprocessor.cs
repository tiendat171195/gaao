using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace PawAI.EditorTools
{
    /// <summary>
    /// Model thú (FBX/GLB trong .../Resources/Pets/Species/): nướng "tọa độ nghỉ" vào UV3 lúc import để shader ModelSkin
    /// vẽ vết bùn, vệt lông ướt, giọt nước cố định trên thân bé (không trôi khi bé cử động / béo gầy).
    /// UV3 = (x, y, z đã chuẩn hóa về khoảng -1..1 quanh tâm model, w = độ cao 0 ở bàn chân → 1 ở đỉnh đầu).
    /// Đo trong không gian gốc của model (đã tính xoay của node con), nên trục Y luôn là trục đứng của bé.
    /// </summary>
    public sealed class PetModelPostprocessor : AssetPostprocessor
    {
        public override uint GetVersion() => 1;

        private void OnPostprocessModel(GameObject root)
        {
            string path = assetPath.Replace('\\', '/');
            if (!path.Contains("/Resources/Pets/Species/")) return;

            var parts = new List<(Mesh mesh, Matrix4x4 toRoot)>();
            var toRootInv = root.transform.worldToLocalMatrix;
            foreach (var r in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (r.sharedMesh != null) parts.Add((r.sharedMesh, toRootInv * r.transform.localToWorldMatrix));
            foreach (var f in root.GetComponentsInChildren<MeshFilter>(true))
                if (f.sharedMesh != null) parts.Add((f.sharedMesh, toRootInv * f.transform.localToWorldMatrix));
            if (parts.Count == 0) return;

            // khung chung cho mọi mảnh lưới của con thú (mắt, thân... cùng một hệ tọa độ)
            var verts = new List<Vector3>();
            var min = new Vector3(float.MaxValue, float.MaxValue, float.MaxValue);
            var max = new Vector3(float.MinValue, float.MinValue, float.MinValue);
            foreach (var (mesh, m) in parts)
            {
                mesh.GetVertices(verts);
                foreach (var v in verts)
                {
                    var p = m.MultiplyPoint3x4(v);
                    min = Vector3.Min(min, p);
                    max = Vector3.Max(max, p);
                }
            }
            var center = (min + max) * 0.5f;
            var size = max - min;
            float half = Mathf.Max(1e-4f, Mathf.Max(size.x, Mathf.Max(size.y, size.z)) * 0.5f);
            float height = Mathf.Max(1e-4f, size.y);

            var rest = new List<Vector4>();
            foreach (var (mesh, m) in parts)
            {
                mesh.GetVertices(verts);
                rest.Clear();
                foreach (var v in verts)
                {
                    var p = m.MultiplyPoint3x4(v);
                    var n = (p - center) / half;
                    rest.Add(new Vector4(n.x, n.y, n.z, Mathf.Clamp01((p.y - min.y) / height)));
                }
                mesh.SetUVs(3, rest);
            }
        }
    }
}
