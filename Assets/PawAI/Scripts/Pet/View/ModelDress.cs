using System.Collections.Generic;
using PawAI.Core.Unity;
using UnityEngine;

namespace PawAI.Pet.View
{
    /// <summary>
    /// Model 3D theo tiến hóa (Phase 22): nạp đúng file của (loài, giai đoạn, hệ) theo <see cref="ModelCatalog"/>, rồi "mặc" DNA + cách nuôi lên:
    ///  * bộ lông + mắt + dáng mặt / tai / đuôi theo DNA và phong cách ngầu / dễ thương (<see cref="CoatDress"/>: hoa văn, bụng sáng, chân / tai sẫm,
    ///    tam thể, Xiêm...); model chưa nướng ảnh vùng lông thì chỉ tô 1 màu lông như trước;
    ///  * cỡ đầu, độ dài chân theo DNA (cố định cả đời); độ mập / săn chắc theo cách nuôi — bằng xương, lưới co giãn theo;
    ///  * bộ xương đọc ra <see cref="SculptSpec"/> để CreatureMotion (đi, chạy, nhảy, cào...) chạy như thân da liền.
    /// Model cần xương đúng tên chuẩn (SpeciesBones, như bộ xương thân da liền của loài); xương có xoay lúc nghỉ cũng được.
    /// </summary>
    public static class ModelDress
    {
        /// <summary>Loài chưa có model nào thì mượn model Mèo cùng giai đoạn (chỉ để test lúc chưa làm đủ model).</summary>
        public static bool BorrowCatWhenMissing = true;

        private static Shader _skin;

        /// <summary>Tìm prefab model cho (loài, giai đoạn, hệ, phong cách); null = cả loài lẫn Mèo đều chưa có model nào.</summary>
        public static GameObject Find(Species species, EvolutionStage stage, AdultForm form, out string file, PetStyle style = default)
        {
            foreach (string n in ModelCatalog.Candidates(species, stage, form, style))
            {
                GameObject go = Resources.Load<GameObject>(SpeciesModel.ExternalFolder + n);
                if (go == null) continue;
                file = n;
                return go;
            }
            if (BorrowCatWhenMissing && species != Species.Cat) return Find(Species.Cat, stage, form, out file, style);
            file = null;
            return null;
        }

        /// <summary>Nạp + mặc DNA. null = chưa có model (hoặc model thiếu xương đầu).</summary>
        public static SpeciesModel.Built Load(PetDna dna, SpeciesBlueprint bp, EvolutionStage stage, AdultForm form, BodyLook body, Transform parent,
                                              PetStyle style = default)
        {
            if (dna == null) return null;
            GameObject prefab = Find((Species)dna.Species, stage, form, out string file, style);
            if (prefab == null) return null;
            GameObject go = Object.Instantiate(prefab, parent);
            go.name = "Model_" + file;
            ModelTextures.Fill(go, file);   // ảnh lông của model (Unity có khi không gắn ảnh nhúng FBX → mèo trắng trơn)
            EvolutionStage fileStage = ModelCatalog.StageOf(file, stage);
            go.transform.localScale *= ModelCatalog.Rescale(stage, fileStage);   // vd Child dùng model Baby: to lên theo giai đoạn
            var b = new SpeciesModel.Built { External = true, File = file };
            Collect(go.transform, b.Bones);
            b.Root = b.Bone(SpeciesBones.Root) ?? go.transform;
            if (b.Bone(SpeciesBones.Head) == null)
            {
                Object.Destroy(go);
                return null;
            }
            bool formModel = form != AdultForm.None && ModelCatalog.FormOf(file) == form;
            // lông gốc luôn từ DNA: bản vẽ Adult+ đã pha 88% màu dạng vào ô Main, dùng nó thì mọi bé cùng hệ trùng màu,
            // rồi còn bị ngả thêm 30%/40% về màu hệ. Lấy màu lông lúc chưa có hệ (Teen) rồi mới ngả (Dat: DNA + 30%/40% màu hệ).
            string dnaFur = stage >= EvolutionStage.Adult ? BlueprintBuilder.For(dna, EvolutionStage.Teen, AdultForm.None).Color(ColorSlot.Main)
                                                         : bp?.Color(ColorSlot.Main);
            CoatDress coat = CoatDress.Prepare(go, file, dna, stage, form, style, b);   // lúc xương còn dáng gốc, trước khi DNA co giãn xương
            Color fur = Paint(go, file, dnaFur, formModel, stage, form, b, coat);
            if (coat?.Body != null) b.Fur = FurShell.Attach(coat.Body, coat.FurTile, b);   // sau khi da đã có đủ màu: lông chép số từ da
            if (coat != null) b.Whiskers = coat.Whisk(b, go.layer);
            if (coat == null) ModelLids.Attach(b, file, fur);   // không có bộ lông DNA: mắt vẽ sẵn trong ảnh, chớp bằng tấm mí rời
            b.FaceRest = HeadAim.FaceRest(ModelLids.DataFor(file));   // Dat 17/12: model Teen+ gen sẵn đầu ngoái trái — đo từ 2 mắt để bù
            Shape(b, body, parent, ModelCatalog.ExtraGirth(stage, fileStage), coat?.Morph ?? MorphLook.For(dna, stage, form, style));
            Head(b, parent);
            return b;
        }

        // ------------------------------------------------------------------ màu

        private static Color Paint(GameObject go, string file, string furHex, bool formModel, EvolutionStage stage, AdultForm form, SpeciesModel.Built b, CoatDress coat)
        {
            if (_skin == null) _skin = Shader.Find("PawAI/ModelSkin");
            Color fur = !string.IsNullOrEmpty(furHex) && PetColorUtil.TryHex(furHex, out Color c) ? c : Color.white;
            // lông DNA ngả một phần về màu hệ (Adult 30%, Ultimate 40%) để mèo xanh lên Lửa vẫn hài hoà mà vẫn nhận ra màu gốc
            float mix = ModelCatalog.ElementFurMix(stage, form);
            if (mix > 0f && PetColorUtil.TryHex(BlueprintBuilder.GlowOf(form, "#FFFFFF"), out Color elem))
                fur = Color.Lerp(fur, elem, mix);
            if (_skin == null) return fur;
            // 18/12 (bản Android: bé Teen trắng trơn): shader da chỉ tô màu DNA lên vùng lông kem của ảnh; vật liệu nhập từ FBX mà không có ảnh
            // (hoặc chỉ là ảnh trắng mặc định) thì ảnh = trắng, không có vùng lông nào → bé trắng trơn. Luôn ưu tiên ảnh lông riêng của model.
            Texture own = ModelTextures.For(file);
            foreach (Renderer r in go.GetComponentsInChildren<Renderer>(true))
            {
                Material[] mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    Material src = mats[i];
                    var m = new Material(_skin) { name = "ModelSkin" };
                    Texture tex = own != null ? own : ModelTextures.BaseMapOf(src);
                    if (tex != null) m.SetTexture("_BaseMap", tex);
                    else Debug.LogWarning("[PawAI] Model thú " + file + " không có ảnh lông (thiếu Resources/" + ModelTextures.PathFor(file) + "): bé sẽ trắng trơn");
                    m.SetColor("_FurColor", fur);
                    m.SetFloat("_TintAmount", 1f);   // model gốc lông nhạt: tô hết phần lông, phần có màu hệ (bão hoà) tự giữ
                    m.SetFloat("_GlowFromTex", formModel && form != AdultForm.Steel ? 1.6f : 0f);   // vệt lửa, trăng nước, vân vàng, trăng tím phát sáng; thép thì không
                    coat?.Paint(m, b);
                    mats[i] = m;
                    b.Owned.Add(m);
                    b.Tint.Add(m);
                    b.TintBase.Add(Color.white);
                }
                r.sharedMaterials = mats;
                if (r is SkinnedMeshRenderer smr) smr.updateWhenOffscreen = false;
            }
            return fur;
        }

        // ------------------------------------------------------------------ dáng: DNA (cố định) + cách nuôi

        private static readonly string[] Girth = { SpeciesBones.Body, "waist", SpeciesBones.Chest };
        private static readonly string[] Legs = { SpeciesBones.LegFL, SpeciesBones.LegFR, SpeciesBones.LegBL, SpeciesBones.LegBR };

        private static void Shape(SpeciesModel.Built b, BodyLook body, Transform space, float extraGirth, MorphLook morph)
        {
            // đầu to / nhỏ (DNA; dễ thương to thêm)
            Transform head = b.Bone(SpeciesBones.Head);
            if (head != null) head.localScale *= morph.Head;

            // chân dài / ngắn (DNA; dễ thương lùn hơn, ngầu cao hơn): kéo dài các đốt chân, rồi nâng thân để bàn chân vẫn chạm đất
            float legK = morph.Leg;
            float footBefore = LowestFoot(b, space);
            foreach (string leg in Legs)
            {
                Transform t = b.Bone(leg);
                if (t == null) continue;
                foreach (Transform c in t.GetComponentsInChildren<Transform>(true))
                    if (c != t && c.name.StartsWith(leg, System.StringComparison.Ordinal)) c.localPosition *= legK;
            }
            float footAfter = LowestFoot(b, space);
            Transform lift = b.Bone(SpeciesBones.Body);
            if (lift != null && !float.IsNaN(footBefore) && !float.IsNaN(footAfter))
                lift.position += space.TransformVector(new Vector3(0f, footBefore - footAfter, 0f));

            // mập (DNA + ăn nhiều, ít vận động) / săn chắc (tập nhiều): nở ngang thân, ngực nở hơn khi săn chắc; cổ, đầu, đuôi giữ nguyên
            float girth = morph.Girth * (1f + 0.22f * body.Fat - 0.05f * body.Fit + extraGirth);
            float chest = girth * (1f + 0.08f * body.Fit) * morph.Chest;
            Vector3 parentAbs = Vector3.one;
            foreach (string g in Girth)
            {
                Transform t = b.Bone(g);
                if (t == null) continue;
                float k = g == SpeciesBones.Chest ? chest : girth;
                var abs = new Vector3(k, 1f + 0.03f * body.Fat, k);   // cỡ theo trục model (X ngang, Y lên, Z dọc thân)
                t.localScale = Vector3.Scale(t.localScale, ToLocal(RestRot(t, space), Div(abs, parentAbs)));
                parentAbs = abs;
                foreach (Transform c in t)
                {
                    if (System.Array.IndexOf(Girth, c.name) >= 0) continue;
                    if (System.Array.IndexOf(Legs, c.name) >= 0 || SoftFlesh.Is(c.name)) continue;   // chân, thịt mềm mập theo thân; cổ / đuôi / điểm gắn thì giữ nguyên
                    c.localScale = Vector3.Scale(c.localScale, ToLocal(RestRot(c, space), Div(Vector3.one, abs)));
                }
            }
        }

        private static Quaternion RestRot(Transform t, Transform space) => Quaternion.Inverse(space.rotation) * t.rotation;

        /// <summary>Cỡ theo trục model → cỡ theo trục riêng của xương (xương Blender thường xoay sẵn, gần vuông góc với trục model).</summary>
        private static Vector3 ToLocal(Quaternion rest, Vector3 model)
        {
            var r = new Vector3();
            for (int j = 0; j < 3; j++)
            {
                Vector3 v = rest * (j == 0 ? Vector3.right : j == 1 ? Vector3.up : Vector3.forward);
                float ax = Mathf.Abs(v.x), ay = Mathf.Abs(v.y), az = Mathf.Abs(v.z);
                r[j] = ax >= ay && ax >= az ? model.x : ay >= az ? model.y : model.z;
            }
            return r;
        }

        private static float LowestFoot(SpeciesModel.Built b, Transform space)
        {
            float y = float.NaN;
            foreach (string leg in Legs)
            {
                Transform f = b.Bone(SpeciesBones.Foot(leg));
                if (f == null) continue;
                float v = space.InverseTransformPoint(f.position).y;
                y = float.IsNaN(y) ? v : Mathf.Min(y, v);
            }
            return y;
        }

        private static Vector3 Div(Vector3 a, Vector3 b) => new Vector3(a.x / b.x, a.y / b.y, a.z / b.z);

        /// <summary>Tâm + bán kính sọ (gắn phụ kiện vừa đầu): ước theo khoảng đầu → chóp đầu, hoặc đầu → mõm.</summary>
        private static void Head(SpeciesModel.Built b, Transform space)
        {
            Transform head = b.Bone(SpeciesBones.Head);
            Transform top = b.Bone(SpeciesBones.SocketHeadTop);
            Transform mouth = b.Bone(SpeciesBones.SocketMouth);
            float r = 0.08f;
            Vector3 center = Vector3.zero;
            if (top != null)
            {
                Vector3 d = head.InverseTransformPoint(top.position);
                r = Mathf.Max(0.03f, d.magnitude * 0.75f);
                center = d * 0.35f;
            }
            else if (mouth != null) r = Mathf.Max(0.03f, head.InverseTransformPoint(mouth.position).magnitude * 0.8f);
            b.HeadRadius = r;
            b.HeadCenter = center;
            Transform leg = b.Bone(SpeciesBones.LegFL);
            if (leg != null) b.LegTop = space.InverseTransformPoint(leg.position).y;
        }

        // ------------------------------------------------------------------ bộ xương cho CreatureMotion

        /// <summary>
        /// Đọc cây xương (từ "root", cha trước con) thành SculptSpec: vị trí khớp trong toạ độ model (`space`).
        /// `restRot` = hướng lúc nghỉ của từng xương so với `space` (model xuất từ Blender thường có xương xoay sẵn).
        /// </summary>
        public static SculptSpec Rig(SpeciesModel.Built b, Transform space, out Transform[] bones, out Quaternion[] restRot)
        {
            var spec = new SculptSpec { Name = "Model" };
            var list = new List<Transform>();
            var rots = new List<Quaternion>();
            void Walk(Transform t, string parent)
            {
                spec.AddBone(t.name, parent, N(space.InverseTransformPoint(t.position)));
                list.Add(t);
                rots.Add(Quaternion.Inverse(space.rotation) * t.rotation);
                foreach (Transform c in t)
                    if (!c.name.StartsWith(HeadRig.Mark, System.StringComparison.Ordinal) && b.Bones.TryGetValue(c.name, out Transform same) && same == c) Walk(c, t.name);
            }
            if (b.Root != null) Walk(b.Root, null);
            Transform head = b.Bone(SpeciesBones.Head);
            if (head != null)
            {
                spec.HeadCenter = N(space.InverseTransformPoint(head.TransformPoint(b.HeadCenter)));
                spec.HeadRadius = b.HeadRadius;
            }
            bones = list.ToArray();
            restRot = rots.ToArray();
            return spec;
        }

        /// <summary>
        /// Số đo da thật của bé (24/12) sau khi đã mặc DNA + cách nuôi: bụng cách đất bao nhiêu, đầu to cỡ nào, đuôi dày cỡ nào — để nằm chạm đất,
        /// đầu và đuôi không chìm / không xuyên. Bọc da bằng CPU 1 lần lúc dựng, lấy 1/3 số đỉnh là đủ (sai số dưới 1 cm). null = lưới không đọc được.
        /// </summary>
        public static BodyFit Measure(SpeciesModel.Built b, Transform space)
        {
            SkinnedMeshRenderer smr = null;
            if (b?.Root == null) return null;
            foreach (SkinnedMeshRenderer r in space.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (r.sharedMesh != null && (smr == null || r.sharedMesh.vertexCount > smr.sharedMesh.vertexCount)) smr = r;
            if (smr == null || !smr.sharedMesh.isReadable) return null;
            Transform[] bones = smr.bones;
            Matrix4x4[] bind = smr.sharedMesh.bindposes;
            Vector3[] v = smr.sharedMesh.vertices;
            BoneWeight[] bw = smr.sharedMesh.boneWeights;
            if (bones == null || bind == null || bind.Length != bones.Length || bw == null || bw.Length != v.Length) return null;
            var skin = new Matrix4x4[bones.Length];
            var names = new string[bones.Length];
            Matrix4x4 inv = space.worldToLocalMatrix;
            for (int i = 0; i < bones.Length; i++)
            {
                skin[i] = bones[i] != null ? inv * bones[i].localToWorldMatrix * bind[i] : Matrix4x4.identity;
                names[i] = bones[i] != null ? bones[i].name : "";
            }
            const int every = 3;
            int n = (v.Length + every - 1) / every;
            var pos = new System.Numerics.Vector3[n];
            var idx = new int[4 * n];
            var w = new float[4 * n];
            for (int k = 0; k < n; k++)
            {
                BoneWeight q = bw[k * every];
                Vector3 p = v[k * every];
                Vector3 s = skin[q.boneIndex0].MultiplyPoint3x4(p) * q.weight0 + skin[q.boneIndex1].MultiplyPoint3x4(p) * q.weight1
                          + skin[q.boneIndex2].MultiplyPoint3x4(p) * q.weight2 + skin[q.boneIndex3].MultiplyPoint3x4(p) * q.weight3;
                pos[k] = N(s);
                idx[4 * k] = q.boneIndex0; w[4 * k] = q.weight0;
                idx[4 * k + 1] = q.boneIndex1; w[4 * k + 1] = q.weight1;
                idx[4 * k + 2] = q.boneIndex2; w[4 * k + 2] = q.weight2;
                idx[4 * k + 3] = q.boneIndex3; w[4 * k + 3] = q.weight3;
            }
            var tail = new List<System.Numerics.Vector3>();
            for (int i = 0; b.Bone(SpeciesBones.TailN(i)) != null; i++) tail.Add(N(space.InverseTransformPoint(b.Bone(SpeciesBones.TailN(i)).position)));
            Transform tip = b.Bone(SpeciesBones.SocketTailTip);
            if (tip != null) tail.Add(N(space.InverseTransformPoint(tip.position)));
            return BodyFit.Measure(pos, idx, w, names, tail);
        }

        private static System.Numerics.Vector3 N(Vector3 v) => new System.Numerics.Vector3(v.x, v.y, v.z);

        /// <summary>Gom Transform theo tên (gặp trước giữ trước) — chỉ những tên có ý nghĩa với game (xương chuẩn, mắt, điểm gắn).</summary>
        private static void Collect(Transform t, Dictionary<string, Transform> bones)
        {
            if (!bones.ContainsKey(t.name) && IsBone(t)) bones[t.name] = t;
            foreach (Transform c in t) Collect(c, bones);
        }

        private static bool IsBone(Transform t) => t.GetComponent<Renderer>() == null;
    }

    internal static class PetColorUtil
    {
        public static bool TryHex(string hex, out Color c) => ColorUtility.TryParseHtmlString(hex, out c);
    }
}
