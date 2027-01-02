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
        // 5 (24/12): đặt lại khuỷu / gối / cổ chân đúng chỗ (PawAI.Pet.LegRig), làm mượt trọng số da (SkinSmooth), thêm xương thịt mềm (SoftFlesh)
        // 7 (2/1): đặt lại khớp cổ / đầu / hàm / tai và trọng số da đầu (PawAI.Pet.HeadRig): Ultimate có khớp đầu nằm trong ngực, sừng dính vào tai
        public override uint GetVersion() => 7;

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
            foreach (var r in root.GetComponentsInChildren<SkinnedMeshRenderer>(true)) SharpenRig(r, root.transform, System.IO.Path.GetFileNameWithoutExtension(path));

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
            var nrm = new System.Numerics.Vector3[n != null ? n.Length : 0];
            for (int i = 0; i < nrm.Length; i++) nrm[i] = N(n[i]);
            if (PawAI.Pet.MeshWinding.Sound(pos, all, nrm)) return;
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
                PawAI.Pet.MeshWinding.FixNormals(pos, all, nrm);
                for (int i = 0; i < nrm.Length; i++) n[i] = new Vector3(nrm[i].X, nrm[i].Y, nrm[i].Z);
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
            Read(bw, idx, w);
            int changed = PawAI.Pet.TailSkin.Tidy(pos, idx, w, tail.ToArray(), chain, body) + PawAI.Pet.TailSkin.Fins(pos, mesh.triangles, idx, w, tail.ToArray(), chain);
            if (changed == 0) return;
            mesh.boneWeights = Write(idx, w);
            Debug.Log("[PawAI] " + mesh.name + ": dọn trọng số đuôi loang vào mông (" + changed + " đỉnh)");
        }

        private static readonly string[] LegNames = { "leg_fl", "leg_fr", "leg_bl", "leg_br" };

        /// <summary>
        /// Bộ xương nét hơn cho model gen (24/12, Dat: "làm nét model và xương"), file FBX giữ nguyên — chỉ sửa bản Unity nhập vào:
        ///  1. khuỷu, gối, gót, cổ chân dời về đúng chỗ gập của lưới, chia lại da chân theo khớp mới (LegRig);
        ///  2. trọng số da loang mượt vài cm ở vai, nách, háng, cổ: gập mạnh không gãy cạnh (SkinSmooth);
        ///  3. thêm 5 xương thịt mềm (bụng, ngực, mông, 2 má) để da rung rinh khi bé đi, nhảy, đáp (SoftFlesh).
        /// Tính trong khung gốc của model (mét, Y lên, mặt nhìn +Z). Tools/PetPreview làm đúng các bước này nên ảnh xem trước = game.
        /// </summary>
        private static void SharpenRig(SkinnedMeshRenderer r, Transform root, string model)
        {
            Mesh mesh = r.sharedMesh;
            Transform[] bones = r.bones;
            if (mesh == null || bones == null || bones.Length == 0) return;
            Matrix4x4[] bind = mesh.bindposes;
            BoneWeight[] bw = mesh.boneWeights;
            Vector3[] v = mesh.vertices;
            if (bind == null || bind.Length != bones.Length || bw == null || bw.Length != v.Length || v.Length == 0) return;
            var names = new List<string>();
            foreach (Transform b in bones) names.Add(b != null ? b.name : "");
            if (names.IndexOf("body") < 0 || names.IndexOf("leg_fl") < 0) return;

            Matrix4x4 toRoot = root.worldToLocalMatrix * r.transform.localToWorldMatrix, toMesh = toRoot.inverse;
            var pos = new System.Numerics.Vector3[v.Length];
            for (int i = 0; i < pos.Length; i++) pos[i] = N(toRoot.MultiplyPoint3x4(v[i]));
            var idx = new int[bw.Length * 4];
            var w = new float[bw.Length * 4];
            Read(bw, idx, w);
            Vector3 At(int i) => toRoot.MultiplyPoint3x4(bind[i].inverse.MultiplyPoint3x4(Vector3.zero));

            // 1. khớp chân
            var legs = new List<PawAI.Pet.LegRig.Leg>();
            foreach (string l in LegNames)
            {
                var leg = new PawAI.Pet.LegRig.Leg
                {
                    Front = l[4] == 'f', Upper = names.IndexOf(l), Lower = names.IndexOf(l + "_lower"), Hock = names.IndexOf(l + "_hock"), Foot = names.IndexOf(l + "_foot"),
                };
                if (!leg.Complete) continue;
                leg.UpperAt = N(At(leg.Upper));
                leg.LowerAt = N(At(leg.Lower));
                leg.FootAt = N(At(leg.Foot));
                if (leg.Hock >= 0) leg.HockAt = N(At(leg.Hock));
                legs.Add(leg);
            }
            int fixedLegs = PawAI.Pet.LegRig.Refit(pos, idx, w, legs);
            var moved = new Dictionary<Transform, Vector3>();
            foreach (PawAI.Pet.LegRig.Leg leg in legs)
            {
                Move(leg.Lower, leg.LowerAt);
                Move(leg.Hock, leg.HockAt);
                Move(leg.Foot, leg.FootAt);
            }
            // 1b. khớp đầu: đặt theo mặt thật, chia lại da đầu / cổ / ngực / hàm / tai
            int headJoints = FitHead(model, root, pos, mesh.triangles, idx, w, names, At, Move, moved);
            void Move(int bone, System.Numerics.Vector3 to)
            {
                if (bone < 0) return;
                Vector3 want = new Vector3(to.X, to.Y, to.Z), was = At(bone);
                if ((want - was).sqrMagnitude < 1e-10f) return;
                moved[bones[bone]] = root.TransformPoint(want);
                Vector3 d = toMesh.MultiplyVector(want - was);   // xương dời thẳng (không xoay): bindpose mới = bindpose cũ · dời ngược
                bind[bone] = bind[bone] * Matrix4x4.Translate(-d);
            }
            if (moved.Count > 0)
            {
                // dời khớp mà con cháu không phải khớp chân (điểm gắn...) đứng yên: đặt lại vị trí từ cha xuống con
                var all = root.GetComponentsInChildren<Transform>(true);
                var keep = new Vector3[all.Length];
                for (int i = 0; i < all.Length; i++) keep[i] = moved.TryGetValue(all[i], out Vector3 p) ? p : all[i].position;
                for (int i = 0; i < all.Length; i++) all[i].position = keep[i];
            }

            // 2. da mượt ở các khớp
            int smooth = PawAI.Pet.SkinSmooth.Relax(pos, mesh.triangles, idx, w, names);

            // 3. thịt mềm
            System.Numerics.Vector3? Joint(string n)
            {
                int i = names.IndexOf(n);
                return i >= 0 ? N(At(i)) : (System.Numerics.Vector3?)null;
            }
            List<PawAI.Pet.SoftFlesh.Bone> soft = PawAI.Pet.SoftFlesh.Add(pos, idx, w, names, Joint);
            if (soft.Count > 0)
            {
                var bb = new List<Transform>(bones);
                var binds = new List<Matrix4x4>(bind);
                foreach (PawAI.Pet.SoftFlesh.Bone s in soft)
                {
                    Transform host = bones[names.IndexOf(s.Host)];
                    Transform t = new GameObject(s.Name).transform;
                    t.SetParent(host, false);
                    t.position = root.TransformPoint(new Vector3(s.At.X, s.At.Y, s.At.Z));
                    bb.Add(t);
                    binds.Add(t.worldToLocalMatrix * r.transform.localToWorldMatrix);
                }
                bones = bb.ToArray();
                bind = binds.ToArray();
            }
            mesh.boneWeights = Write(idx, w);
            mesh.bindposes = bind;
            r.bones = bones;
            Debug.Log("[PawAI] " + mesh.name + ": chỉnh " + fixedLegs + " chân, " + headJoints + " khớp đầu, làm mượt da " + smooth + " đỉnh, thêm " + soft.Count + " xương thịt mềm");
        }

        /// <summary>
        /// Chạy <see cref="PawAI.Pet.HeadRig"/>: 2 mắt lấy từ file mí (Resources/Pets/Lids/tên.txt), ghép vào model bằng 3 mốc đầu – chóp đầu – mõm.
        /// 3 mốc đó được giữ lại tại chỗ cũ (mark_*) vì lúc chơi mí mắt, râu, bộ lông còn ghép theo chúng. Trả số khớp đã dời.
        /// </summary>
        private static int FitHead(string model, Transform root, System.Numerics.Vector3[] pos, int[] tris, int[] idx, float[] w, List<string> names,
                                   System.Func<int, Vector3> at, System.Action<int, System.Numerics.Vector3> move, Dictionary<Transform, Vector3> moved)
        {
            string file = "Assets/PawAI/Resources/Pets/Lids/" + model + ".txt";
            if (!System.IO.File.Exists(file)) return 0;
            PawAI.Pet.EyeLidData lids = PawAI.Pet.EyeLidData.Parse(System.IO.File.ReadAllText(file), out string err);
            if (lids == null || lids.Eyes.Count != 2)
            {
                Debug.LogWarning("[PawAI] " + model + ": không đọc được file mí mắt, để nguyên khớp đầu. " + err);
                return 0;
            }
            var nodes = new Dictionary<string, Transform>();
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true)) nodes[t.name] = t;
            System.Numerics.Vector3? Joint(string n)
            {
                int i = names.IndexOf(n);
                if (i >= 0) return N(at(i));
                return nodes.TryGetValue(n, out Transform t) ? N(root.InverseTransformPoint(t.position)) : (System.Numerics.Vector3?)null;
            }
            string[] refs = PawAI.Pet.EyeLidData.RefBones;
            var to = new System.Numerics.Vector3[refs.Length];
            for (int i = 0; i < refs.Length; i++)
            {
                System.Numerics.Vector3? p = Joint(refs[i]);
                if (!p.HasValue) return 0;
                to[i] = p.Value;
            }
            if (!PawAI.Pet.EyeLidData.TryFit(lids.Refs[refs[0]], lids.Refs[refs[1]], lids.Refs[refs[2]], to[0], to[1], to[2], out PawAI.Pet.EyeLidData.Fit fit)) return 0;
            Dictionary<string, System.Numerics.Vector3> plan = PawAI.Pet.HeadRig.Refit(pos, tris, idx, w, names, Joint, fit.Point(lids.Eyes[0].Center), fit.Point(lids.Eyes[1].Center),
                                                                                       fit.Direction(lids.Eyes[0].Normal) + fit.Direction(lids.Eyes[1].Normal));
            if (plan.Count == 0) return 0;
            Transform head = nodes[PawAI.Pet.SpeciesBones.Head];
            for (int i = 0; i < refs.Length; i++)
            {
                Transform m = new GameObject(PawAI.Pet.HeadRig.Mark + refs[i]).transform;
                m.SetParent(head, false);
                m.position = root.TransformPoint(new Vector3(to[i].X, to[i].Y, to[i].Z));
            }
            foreach (KeyValuePair<string, System.Numerics.Vector3> k in plan)
            {
                int i = names.IndexOf(k.Key);
                if (i >= 0) move(i, k.Value);
                else if (nodes.TryGetValue(k.Key, out Transform t)) moved[t] = root.TransformPoint(new Vector3(k.Value.X, k.Value.Y, k.Value.Z));
            }
            return plan.Count;
        }

        private static void Read(BoneWeight[] bw, int[] idx, float[] w)
        {
            for (int i = 0; i < bw.Length; i++)
            {
                BoneWeight b = bw[i];
                idx[4 * i] = b.boneIndex0; w[4 * i] = b.weight0;
                idx[4 * i + 1] = b.boneIndex1; w[4 * i + 1] = b.weight1;
                idx[4 * i + 2] = b.boneIndex2; w[4 * i + 2] = b.weight2;
                idx[4 * i + 3] = b.boneIndex3; w[4 * i + 3] = b.weight3;
            }
        }

        private static BoneWeight[] Write(int[] idx, float[] w)
        {
            var bw = new BoneWeight[idx.Length / 4];
            for (int i = 0; i < bw.Length; i++)
                bw[i] = new BoneWeight
                {
                    boneIndex0 = idx[4 * i], weight0 = w[4 * i],
                    boneIndex1 = idx[4 * i + 1], weight1 = w[4 * i + 1],
                    boneIndex2 = idx[4 * i + 2], weight2 = w[4 * i + 2],
                    boneIndex3 = idx[4 * i + 3], weight3 = w[4 * i + 3],
                };
            return bw;
        }

        private static System.Numerics.Vector3 N(Vector3 v) => new System.Numerics.Vector3(v.x, v.y, v.z);
    }
}
