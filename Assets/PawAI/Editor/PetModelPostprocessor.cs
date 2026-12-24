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
        // 2 (Dat 17/12): dọn trọng số đuôi loang vào mông (PawAI.Pet.TailSkin) — đổi số để Unity nhập lại các model mèo
        // 3 (Dat 22/12): bật Read/Write — bóng mờ lúc lướt né / đỡ đòn trên tháp chụp lưới bé bằng BakeMesh, bản build đọc được lưới
        // 4 (24/12): lật lại mảng lưới quay mặt vào trong (Cat_Ultimate_Water: thân thủng, nhìn xuyên vào ruột)
        public override uint GetVersion() => 4;

        private void OnPreprocessModel()
        {
            if (assetPath.Replace('\\', '/').Contains("/Resources/Pets/Species/") && assetImporter is ModelImporter mi) mi.isReadable = true;
        }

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
            foreach (var r in root.GetComponentsInChildren<SkinnedMeshRenderer>(true)) TidyTail(r, root.transform);

            foreach (var (mesh, _) in parts) FixInsideOut(mesh);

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

        /// <summary>Lưới có mảng quay mặt vào trong: lật lại (PawAI.Pet.MeshWinding). Đơn vị đo theo cỡ lưới nên mét hay xen-ti-mét đều được.</summary>
        private static void FixInsideOut(Mesh mesh)
        {
            Vector3[] v = mesh.vertices, n = mesh.normals;
            Vector3 size = mesh.bounds.size;
            float unit = 1f / Mathf.Max(1e-6f, Mathf.Max(size.x, Mathf.Max(size.y, size.z)));
            var pos = new System.Numerics.Vector3[v.Length];
            for (int i = 0; i < pos.Length; i++) pos[i] = N(v[i] * unit);
            int[] all = mesh.triangles;   // mọi mảnh vật liệu nối tiếp nhau, đúng thứ tự subMesh
            int flipped = PawAI.Pet.MeshWinding.Repair(pos, all);
            if (flipped == 0) return;
            for (int s = 0, at = 0; s < mesh.subMeshCount; s++)
            {
                var t = new int[mesh.GetTriangles(s).Length];
                System.Array.Copy(all, at, t, 0, t.Length);
                at += t.Length;
                mesh.SetTriangles(t, s);
            }
            if (n != null && n.Length == v.Length)
            {
                var nn = new System.Numerics.Vector3[n.Length];
                for (int i = 0; i < nn.Length; i++) nn[i] = N(n[i]);
                PawAI.Pet.MeshWinding.FixNormals(pos, all, nn);
                for (int i = 0; i < nn.Length; i++) n[i] = new Vector3(nn[i].X, nn[i].Y, nn[i].Z);
                mesh.normals = n;
            }
            Debug.Log("[PawAI] " + mesh.name + ": lật lại " + flipped + " mặt quay vào trong");
        }

        /// <summary>
        /// Trọng số đuôi loang vào mông (bộ gắn xương tự động): đỉnh ngoài ống đuôi trả trọng số đuôi về xương "body" — đuôi vẫy / buông
        /// không còn kéo lõm, gập nếp mông (Dat 17/12). Vị trí khớp lấy từ bindpose (cùng toạ độ với đỉnh lưới).
        /// </summary>
        private static void TidyTail(SkinnedMeshRenderer r, Transform root)
        {
            Mesh mesh = r.sharedMesh;
            Transform[] bones = r.bones;
            if (mesh == null || bones == null || bones.Length == 0) return;
            Matrix4x4[] bind = mesh.bindposes;
            BoneWeight[] bw = mesh.boneWeights;
            if (bind == null || bind.Length != bones.Length || bw == null || bw.Length == 0) return;
            int Index(string name)
            {
                for (int i = 0; i < bones.Length; i++)
                    if (bones[i] != null && bones[i].name == name) return i;
                return -1;
            }
            Vector3 At(int i) => bind[i].inverse.MultiplyPoint3x4(Vector3.zero);
            var tail = new List<int>();
            for (int i = 0; ; i++)
            {
                int b = Index("tail_" + i);
                if (b < 0) break;
                tail.Add(b);
            }
            int body = Index("body");
            if (tail.Count < 3 || body < 0) return;
            var chain = new List<System.Numerics.Vector3>();
            foreach (int b in tail) chain.Add(N(At(b)));
            Transform tip = null;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == "socket_tail_tip") tip = t;
            Vector3 last = At(tail[tail.Count - 1]), prev = At(tail[tail.Count - 2]);
            chain.Add(N(tip != null ? r.transform.InverseTransformPoint(tip.position) : last + (last - prev)));

            var verts = new List<Vector3>();
            mesh.GetVertices(verts);
            if (verts.Count != bw.Length) return;
            var pos = new System.Numerics.Vector3[verts.Count];
            for (int i = 0; i < pos.Length; i++) pos[i] = N(verts[i]);
            var idx = new int[bw.Length * 4];
            var w = new float[bw.Length * 4];
            for (int i = 0; i < bw.Length; i++)
            {
                BoneWeight b = bw[i];
                idx[4 * i] = b.boneIndex0; w[4 * i] = b.weight0;
                idx[4 * i + 1] = b.boneIndex1; w[4 * i + 1] = b.weight1;
                idx[4 * i + 2] = b.boneIndex2; w[4 * i + 2] = b.weight2;
                idx[4 * i + 3] = b.boneIndex3; w[4 * i + 3] = b.weight3;
            }
            int changed = PawAI.Pet.TailSkin.Tidy(pos, idx, w, tail.ToArray(), chain, body);
            if (changed == 0) return;
            for (int i = 0; i < bw.Length; i++)
                bw[i] = new BoneWeight
                {
                    boneIndex0 = idx[4 * i], weight0 = w[4 * i],
                    boneIndex1 = idx[4 * i + 1], weight1 = w[4 * i + 1],
                    boneIndex2 = idx[4 * i + 2], weight2 = w[4 * i + 2],
                    boneIndex3 = idx[4 * i + 3], weight3 = w[4 * i + 3],
                };
            mesh.boneWeights = bw;
            Debug.Log("[PawAI] " + mesh.name + ": dọn trọng số đuôi loang vào mông (" + changed + " đỉnh)");
        }

        private static System.Numerics.Vector3 N(Vector3 v) => new System.Numerics.Vector3(v.x, v.y, v.z);
    }
}
