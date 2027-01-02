using System.Collections.Generic;
using PawAI.Core.Unity;
using UnityEngine;
using N3 = System.Numerics.Vector3;
using Quat = System.Numerics.Quaternion;

namespace PawAI.Pet.View
{
    /// <summary>
    /// Mặc bộ lông DNA + phong cách lên model 3D (24/12/2026): cần ảnh vùng lông nướng sẵn (Resources/ModelTextures/&lt;file&gt;_Coat, _Mark —
    /// Tools/Blender/coat_masks.py) và khung mắt (Resources/Pets/Lids/&lt;file&gt;.txt). Làm 1 lần lúc dựng bé:
    ///  * bản sao lưới của riêng bé, nắn theo <see cref="MorphLook"/> (mắt, tai, má, mõm, mày, bờm, đuôi), UV3 = toạ độ nghỉ của lưới gốc;
    ///  * số cho shader PawAI/ModelSkin từ <see cref="CoatLook"/> qua <see cref="CoatProps"/> (Tools/PetPreview dùng chung nên ảnh xem trước = game).
    /// Thiếu ảnh vùng / khung mắt / lưới không đọc được thì trả null: ModelDress tô 1 màu + tấm mí rời như trước.
    /// </summary>
    public sealed class CoatDress
    {
        public MorphLook Morph;
        public CoatLook Look;

        /// <summary>Lưới thân của bé (đã mang chiều chải + độ dài sợi) và số lần lặp ảnh sợi: ModelDress mọc lông bay theo đây (<see cref="FurShell"/>).</summary>
        public SkinnedMeshRenderer Body;
        public float FurTile;

        private Texture2D _coat, _mark;
        private Quaternion _eyeRest;
        private Vector3[] _eyeSpots;
        private Transform _head;
        private CoatProps _props;
        private Whiskers _whiskers;
        private EyeLidData.Fit _fit;

        private static readonly Dictionary<string, Texture2D> Cache = new Dictionary<string, Texture2D>();

        public static CoatDress Prepare(GameObject go, string file, PetDna dna, EvolutionStage stage, AdultForm form, PetStyle style, SpeciesModel.Built b)
        {
            Texture2D coat = Map(file, "_Coat"), mark = Map(file, "_Mark");
            EyeLidData data = ModelLids.DataFor(file);
            if (coat == null || mark == null || data == null || data.Eyes.Count != 2) return null;
            Transform head = b.Bone(SpeciesBones.Head), top = b.Mark(SpeciesBones.SocketHeadTop), mouth = b.Mark(SpeciesBones.SocketMouth);
            if (head == null || top == null || mouth == null) return null;
            SkinnedMeshRenderer smr = null;
            foreach (SkinnedMeshRenderer r in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (r.sharedMesh != null && (smr == null || r.sharedMesh.vertexCount > smr.sharedMesh.vertexCount)) smr = r;
            if (smr == null || !smr.sharedMesh.isReadable) return null;
            // file khung mắt đo trong toạ độ model (mét, +Z trước mặt) → thế giới lúc nghỉ
            if (!EyeLidData.TryFit(data.Refs["head"], data.Refs["socket_head_top"], data.Refs["socket_mouth"],
                                   N(b.Mark(SpeciesBones.Head).position), N(top.position), N(mouth.position), out EyeLidData.Fit fit)) return null;
            Transform[] bones = smr.bones;
            Matrix4x4[] bind = smr.sharedMesh.bindposes;
            int hi = System.Array.IndexOf(bones, head);
            if (hi < 0 || bind == null || bind.Length != bones.Length) return null;
            Matrix4x4 toWorld = head.localToWorldMatrix * bind[hi];   // lưới → thế giới lúc nghỉ (mọi xương như nhau vì chưa cử động)

            Mesh mesh = Object.Instantiate(smr.sharedMesh);
            mesh.name = "Coat_" + file;
            Vector3[] v = mesh.vertices, n = mesh.normals;
            BoneWeight[] bw = mesh.boneWeights;
            if (bw == null || bw.Length != v.Length)
            {
                Object.Destroy(mesh);
                return null;
            }
            Quat back = Quat.Inverse(fit.Rotation);
            var pos = new N3[v.Length];
            var nrm = new N3[n != null && n.Length == v.Length ? v.Length : 0];
            for (int i = 0; i < pos.Length; i++)
            {
                pos[i] = N3.Transform((N(toWorld.MultiplyPoint3x4(v[i])) - fit.To) / fit.Scale, back) + fit.From;
                if (nrm.Length > 0) nrm[i] = N3.Transform(N(toWorld.MultiplyVector(n[i]).normalized), back);
            }

            // khung nghỉ + mốc đo trên lưới gốc
            CoatProps.RestFrame rest = CoatProps.RestFrame.Measure(pos, file);
            var uv3 = new List<Vector4>(pos.Length);
            foreach (N3 p in pos)
            {
                System.Numerics.Vector4 r = rest.Of(p);
                uv3.Add(new Vector4(r.X, r.Y, r.Z, r.W));
            }
            MorphAnchors a = Anchors(data, b, fit, back);
            a.FindNose(pos);
            ModelMorph.Zone[] zones = Zones(bw, bones);
            a.FindEars(pos, zones);

            // model làm riêng cho 1 hướng (tên có _Cute / _Cool) đã mang dáng sẵn: nắn thêm nhẹ thôi
            float shape = ModelCatalog.IsStyled(file) ? 0.35f : 1f;
            var d = new CoatDress
            {
                _coat = coat,
                _mark = mark,
                _head = head,
                _eyeRest = Quaternion.Inverse(head.rotation) * new Quaternion(fit.Rotation.X, fit.Rotation.Y, fit.Rotation.Z, fit.Rotation.W),
                Look = CoatLook.For(dna, stage, form, style),
                Morph = MorphLook.For(dna, stage, form, new PetStyle(style.Cute * shape, style.Cool * shape)),
            };
            d._props = CoatProps.For(d.Look, a, rest);
            d._eyeSpots = new Vector3[a.Eyes.Length];
            for (int i = 0; i < d._eyeSpots.Length; i++) d._eyeSpots[i] = head.InverseTransformPoint(U(fit.Point(a.Eyes[i].Center)));
            N3[] raw = d.Morph.EarFold > 0f ? (N3[])pos.Clone() : null;
            ModelMorph.Apply(pos, nrm.Length > 0 ? nrm : null, zones, a, d.Morph);
            if (raw != null) ModelMorph.SmoothFold(raw, pos, nrm.Length > 0 ? nrm : null, mesh.triangles, zones, a, d.Morph);

            // râu mọc trên da đã nắn, trước khi DNA co giãn xương (râu là con của xương đầu nên to nhỏ theo đầu)
            N3 nose = ModelMorph.Point(a.Nose, new ModelMorph.Zone { Head = 1f }, a, d.Morph);
            d._whiskers = Whiskers.Grow(pos, mesh.triangles, a, nose, WhiskerLook.For(stage, form, style));
            d._fit = fit;

            Matrix4x4 toMesh = toWorld.inverse;
            FurCoat fur = nrm.Length > 0 ? Fur(mesh, pos, nrm, bw, bones, a, d.Morph, FurCoat.FluffOf(dna, stage, style)) : null;
            for (int i = 0; i < pos.Length; i++)
            {
                v[i] = toMesh.MultiplyPoint3x4(U(fit.Point(pos[i])));
                if (nrm.Length > 0) n[i] = toMesh.MultiplyVector(U(fit.Direction(nrm[i]))).normalized;
            }
            mesh.vertices = v;
            if (nrm.Length > 0) mesh.normals = n;
            mesh.SetUVs(3, uv3);
            if (fur != null)
            {
                // chiều chải nằm ở TANGENT (được bọc xương cùng pháp tuyến), độ dài sợi (m, bé cỡ gốc) ở UV2
                float metre = fit.Scale / Mathf.Max(1e-4f, go.transform.parent != null ? go.transform.parent.lossyScale.y : 1f);
                var comb = new Vector4[pos.Length];
                var len = new List<Vector2>(pos.Length);
                for (int i = 0; i < comb.Length; i++)
                {
                    Vector3 c = toMesh.MultiplyVector(U(fit.Direction(fur.Comb[i]))).normalized * fur.Comb[i].Length();
                    comb[i] = new Vector4(c.x, c.y, c.z, 1f);
                    len.Add(new Vector2(fur.Length[i] * metre, 0f));
                }
                mesh.tangents = comb;
                mesh.SetUVs(2, len);
                d.Body = smr;
                d.FurTile = fur.Tile;
            }
            mesh.RecalculateBounds();
            Bounds box = smr.localBounds;
            box.Expand(box.size * 0.25f);   // tai dài / đuôi xù ra ngoài hộp cũ: nới để không bị cắt ở mép màn hình
            smr.sharedMesh = mesh;
            smr.localBounds = box;
            b.Meshes.Add(mesh);
            return d;
        }

        /// <summary>Đặt ảnh vùng + mọi số của bé lên vật liệu PawAI/ModelSkin; ghi nhận mắt vẽ bằng shader để avatar chớp mắt / đổi đồng tử.</summary>
        public void Paint(Material m, SpeciesModel.Built b)
        {
            m.SetTexture("_CoatMap", _coat);
            m.SetTexture("_MarkMap", _mark);
            foreach (CoatProps.Item it in _props.Items)
            {
                System.Numerics.Vector4 v = it.Value;
                if (it.IsFloat) m.SetFloat(it.Name, v.X);
                else if (it.IsColor) m.SetColor(it.Name, new Color(v.X, v.Y, v.Z, v.W));
                else m.SetVector(it.Name, new Vector4(v.X, v.Y, v.Z, v.W));
            }
            m.SetFloat("_Close", 0f);
            b.PaintedEyes.Add(m);
            b.EyeLook = new Vector4(Look.Pupil, Look.Iris, Look.Liner, Look.Catchlight);
            b.EyeGlow = Look.EyeGlow;
            b.EyeHead = _head;
            b.EyeRest = _eyeRest;
            b.EyeSpots = _eyeSpots;
            ModelLids.Aim(b);
        }

        /// <summary>Gắn râu vào đầu. Gọi sau khi da đã có vật liệu (ModelDress.Paint thay vật liệu của mọi hình con) và trước khi DNA co giãn xương.</summary>
        public WhiskerView Whisk(SpeciesModel.Built b, int layer) => WhiskerView.Attach(_whiskers, _head, _fit, b, layer);

        private static Texture2D Map(string file, string suffix)
        {
            string key = file + suffix;
            if (Cache.TryGetValue(key, out Texture2D t)) return t;
            t = Resources.Load<Texture2D>(ModelTextures.Folder + key);
            Cache[key] = t;
            return t;
        }

        private static MorphAnchors Anchors(EyeLidData data, SpeciesModel.Built b, EyeLidData.Fit fit, Quat back)
        {
            N3 At(string bone, string or = null)
            {
                Transform t = b.Bone(bone) ?? b.Bone(or) ?? b.Root;
                return N3.Transform((N(t.position) - fit.To) / fit.Scale, back) + fit.From;
            }
            var eyes = new List<MorphAnchors.Eye>();
            foreach (EyeLidData.Eye e in data.Eyes) eyes.Add(new MorphAnchors.Eye { Center = e.Center, Normal = e.Normal, Up = e.Up, A = e.A, B = e.B });
            eyes.Sort((x, y) => x.Center.X.CompareTo(y.Center.X));
            var tail = new List<N3>();
            for (int i = 0; b.Bone("tail_" + i) != null; i++) tail.Add(At("tail_" + i));
            if (b.Bone("socket_tail_tip") != null) tail.Add(At("socket_tail_tip"));
            return new MorphAnchors
            {
                Eyes = eyes.ToArray(),
                Neck = At(SpeciesBones.Neck, SpeciesBones.Head),
                Chest = At(SpeciesBones.Chest, SpeciesBones.Body),
                Ear0 = At("ear_l"), Ear0Tip = At("ear_l_tip", "ear_l"),
                Ear1 = At("ear_r"), Ear1Tip = At("ear_r_tip", "ear_r"),
                Tail = tail.ToArray(),
            };
        }

        private static FurCoat Fur(Mesh mesh, N3[] pos, N3[] nrm, BoneWeight[] bw, Transform[] bones, MorphAnchors a, MorphLook morph, float fluff)
        {
            var idx = new int[4 * bw.Length];
            var w = new float[4 * bw.Length];
            for (int i = 0; i < bw.Length; i++)
            {
                idx[4 * i] = bw[i].boneIndex0; w[4 * i] = bw[i].weight0;
                idx[4 * i + 1] = bw[i].boneIndex1; w[4 * i + 1] = bw[i].weight1;
                idx[4 * i + 2] = bw[i].boneIndex2; w[4 * i + 2] = bw[i].weight2;
                idx[4 * i + 3] = bw[i].boneIndex3; w[4 * i + 3] = bw[i].weight3;
            }
            var names = new string[bones.Length];
            for (int i = 0; i < names.Length; i++) names[i] = bones[i] != null ? bones[i].name : "";
            Vector2[] uv = mesh.uv;
            var uvs = new System.Numerics.Vector2[uv.Length];
            for (int i = 0; i < uvs.Length; i++) uvs[i] = new System.Numerics.Vector2(uv[i].x, uv[i].y);
            return FurCoat.Grow(pos, nrm, uvs, mesh.triangles, idx, w, names, a, morph, fluff);
        }

        private static ModelMorph.Zone[] Zones(BoneWeight[] bw, Transform[] bones)
        {
            var kind = new int[bones.Length];   // 1 đầu, 2 tai trái, 3 tai phải, 4 đuôi
            for (int i = 0; i < bones.Length; i++)
            {
                string s = bones[i] != null ? bones[i].name : "";
                kind[i] = s.StartsWith("ear_l", System.StringComparison.Ordinal) ? 2 : s.StartsWith("ear_r", System.StringComparison.Ordinal) ? 3
                        : s.StartsWith("tail_", System.StringComparison.Ordinal) ? 4 : s == SpeciesBones.Head || s == "jaw" || SoftFlesh.HostOf(s) == SpeciesBones.Head ? 1 : 0;
            }
            var z = new ModelMorph.Zone[bw.Length];
            for (int i = 0; i < z.Length; i++)
            {
                float sum = bw[i].weight0 + bw[i].weight1 + bw[i].weight2 + bw[i].weight3;
                if (sum < 1e-5f) continue;
                Add(ref z[i], kind[bw[i].boneIndex0], bw[i].weight0 / sum);
                Add(ref z[i], kind[bw[i].boneIndex1], bw[i].weight1 / sum);
                Add(ref z[i], kind[bw[i].boneIndex2], bw[i].weight2 / sum);
                Add(ref z[i], kind[bw[i].boneIndex3], bw[i].weight3 / sum);
            }
            return z;
        }

        private static void Add(ref ModelMorph.Zone z, int kind, float w)
        {
            if (kind == 0) return;
            if (kind == 4) z.Tail += w;
            else z.Head += w;
            if (kind == 2) z.Ear0 += w;
            else if (kind == 3) z.Ear1 += w;
        }

        private static N3 N(Vector3 v) => new N3(v.x, v.y, v.z);
        private static Vector3 U(N3 v) => new Vector3(v.X, v.Y, v.Z);
    }
}
