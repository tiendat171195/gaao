using System.Collections.Generic;
using PawAI.Core.Unity;
using UnityEngine;
using UnityEngine.Rendering;

namespace PawAI.Pet.View
{
    /// <summary>
    /// Dựng model thú theo loài (Phase 19) từ bản vẽ kỹ thuật <see cref="SpeciesBlueprint"/>:
    ///  * mỗi xương 1 Transform ĐÚNG TÊN chuẩn (<see cref="SpeciesBones"/>), không xoay lúc đứng yên;
    ///  * bộ phận khối cứng gộp lại: mỗi xương × mỗi vật liệu 1 mesh (thú ~100 bộ phận còn ~50 mesh nhỏ, điện thoại chạy nhẹ);
    ///  * hoặc nạp model ngoài (làm bằng tool gen 3D) ở Resources/Pets/Species/&lt;Loài&gt;_&lt;biến thể&gt; (hay &lt;Loài&gt;):
    ///    chỉ cần có các Transform đúng tên xương chuẩn là chuyển động / đòn / giáp / hiệu ứng tự chạy (Docs/SPECIES_SPEC.md).
    /// Quy ước: mét, +Y lên, +Z hướng mặt, gốc "root" trên mặt đất dưới giữa thân.
    /// </summary>
    public static class SpeciesModel
    {
        public const string ExternalFolder = "Pets/Species/";

        /// <summary>Kết quả dựng: gốc, bảng xương theo tên, vật liệu riêng của con này (tô bẩn / nhợt khi ốm), hiệu ứng (lửa, sao...).</summary>
        public sealed class Built
        {
            public Transform Root;
            public bool External;

            /// <summary>Tên file model 3D (null = thân dựng bằng code).</summary>
            public string File;
            public readonly Dictionary<string, Transform> Bones = new Dictionary<string, Transform>();
            public readonly List<Material> Tint = new List<Material>();
            public readonly List<Color> TintBase = new List<Color>();
            public readonly List<Material> Owned = new List<Material>();
            public readonly List<Transform> Fx = new List<Transform>();
            public readonly List<Mesh> Meshes = new List<Mesh>();

            /// <summary>Lớp lông bay của model 3D (<see cref="FurShell"/>); null = model không mọc lông.</summary>
            public FurShell Fur;

            /// <summary>Râu vẽ bằng code (<see cref="WhiskerView"/>); null = model không mọc râu.</summary>
            public WhiskerView Whiskers;

            /// <summary>Bán kính sọ (m, theo bản vẽ) + tâm sọ local theo xương đầu — gắn phụ kiện vừa đầu.</summary>
            public float HeadRadius = 0.2f;
            public Vector3 HeadCenter;

            /// <summary>Phase 20 (thân da liền): độ cao khớp vai / hông lúc đứng (m, cỡ gốc); &lt; 0 = lấy theo bản vẽ.</summary>
            public float LegTop = -1f;

            /// <summary>Phase 20.4: vật liệu mắt + màu mống mắt gốc (mắt lóe sáng khi nhìn hóa đá / mắt thần).</summary>
            public readonly List<Material> Eyes = new List<Material>();
            public readonly List<Color> EyeBase = new List<Color>();

            /// <summary>Mí mắt của model 3D Hunyuan (mắt vẽ trong texture): renderer + vật liệu PawAI/ModelLid, tắt khi mở mắt.</summary>
            public readonly List<Renderer> Lids = new List<Renderer>();
            public readonly List<Material> LidMats = new List<Material>();

            /// <summary>Model 3D có bộ lông DNA: vật liệu ModelSkin tự vẽ mắt (<see cref="CoatDress"/>) — chớp mắt bằng _Close, đồng tử bằng _EyeLook.x.</summary>
            public readonly List<Material> PaintedEyes = new List<Material>();

            /// <summary>Đồng tử, mống mắt, kẻ mắt, đốm sáng lúc bình thường + độ tự sáng của mống mắt.</summary>
            public Vector4 EyeLook;
            public float EyeGlow;

            /// <summary>Quay từ toạ độ nghỉ của lưới sang xương đầu: nhân với hướng xương đầu lúc này ra _EyeTurn (bóng mắt theo góc nhìn).</summary>
            public Quaternion EyeRest = Quaternion.identity;
            public Transform EyeHead;

            /// <summary>Tâm 2 mắt tính theo xương đầu (hoạt cảnh cận mặt: máy nhắm vào đây, tia lóe ở đây).</summary>
            public Vector3[] EyeSpots;

            /// <summary>Model 3D: hướng mặt lúc nghỉ đo từ 2 mắt (<see cref="HeadAim"/>) — chuyển động xoay bù cho bé nhìn thẳng.</summary>
            public System.Numerics.Quaternion FaceRest = System.Numerics.Quaternion.Identity;

            public Transform Bone(string name) => name != null && Bones.TryGetValue(name, out Transform t) ? t : null;

            /// <summary>Mốc ghép file mí mắt vào model (đầu, chóp đầu, mõm) ở chỗ gốc trong file FBX: khớp thật có thể đã dời lúc nhập (HeadRig).</summary>
            public Transform Mark(string name) => Bone(HeadRig.Mark + name) ?? Bone(name);
        }

        private static MeshShape _capsule, _cylinder;

        /// <summary>Viên thuốc bán kính 0,5, cao 2, tâm ở giữa (như capsule của Unity) — Size = (đường kính, dài, đường kính) chia y cho 2.</summary>
        private static MeshShape Capsule => _capsule ?? (_capsule = MakeCapsule(12, 9));

        /// <summary>Trụ bán kính 0,5, cao 1, tâm ở giữa.</summary>
        private static MeshShape Cylinder => _cylinder ?? (_cylinder = Shift(MeshShapes.Cylinder, new Vector3(0f, -0.5f, 0f)));

        /// <summary>Có model ngoài cho bản vẽ này không (ưu tiên đúng biến thể, rồi tới cả loài).</summary>
        public static GameObject FindExternal(SpeciesBlueprint bp)
        {
            if (bp == null) return null;
            string id = bp.Species.ToString();
            GameObject go = Resources.Load<GameObject>(ExternalFolder + id + "_" + bp.VariantIndex);
            if (go == null) go = Resources.Load<GameObject>(ExternalFolder + id);
            return go;
        }

        /// <summary>Nạp model ngoài (null = không có): xương tìm theo tên chuẩn trong cây Transform của model.</summary>
        public static Built LoadExternal(SpeciesBlueprint bp, Transform parent)
        {
            GameObject prefab = FindExternal(bp);
            if (prefab == null) return null;
            GameObject go = Object.Instantiate(prefab, parent);
            go.name = "Model_" + prefab.name;
            ModelTextures.Fill(go, prefab.name);
            var b = new Built { External = true };
            Collect(go.transform, b.Bones);
            b.Root = b.Bone(SpeciesBones.Root) ?? go.transform;
            if (b.Bone(SpeciesBones.Head) == null)   // thiếu xương đầu = không chạy được chuyển động nào: bỏ, dùng model dựng từ bản vẽ
            {
                Object.Destroy(go);
                return null;
            }
            PartSpec skull = bp.Parts.Find(p => p.Name == SpeciesBones.Head + "_skull");
            if (skull != null)
            {
                b.HeadRadius = skull.Size.X * 0.5f;
                b.HeadCenter = U(skull.Pos);
            }
            return b;
        }

        /// <summary>Dựng model từ bản vẽ: xương = Transform rỗng, bộ phận gộp theo (xương, vật liệu).</summary>
        public static Built Build(SpeciesBlueprint bp, Transform parent)
        {
            var b = new Built();
            foreach (BoneSpec bone in bp.Bones)
            {
                Transform p = bone.Parent != null ? b.Bone(bone.Parent) : null;
                Transform t = Prim.Group(p != null ? p : parent, bone.Name, U(bone.Pos));
                b.Bones[bone.Name] = t;
                if (bone.Parent == null) b.Root = t;
            }
            var mats = new Dictionary<string, Material>();
            var groups = new Dictionary<string, Group>();
            var order = new List<string>();
            foreach (PartSpec part in bp.Parts)
            {
                Transform bone = b.Bone(part.Bone);
                if (bone == null) continue;
                string hex = bp.Color(part.Color);
                string mkey = hex + (part.Glow ? "*" : "") + (int)part.Color;
                if (!mats.TryGetValue(mkey, out Material mat))
                {
                    mat = MaterialFor(part, hex, b);
                    mats[mkey] = mat;
                }
                string gkey = part.Bone + "|" + mkey + (part.Fx ? "|fx" : "");
                if (!groups.TryGetValue(gkey, out Group g))
                {
                    g = new Group { Bone = bone, Mat = mat, Fx = part.Fx, Shadows = !part.Glow && !part.Fx, Name = part.Bone + (part.Fx ? "_fx" : "") + "_" + part.Color };
                    groups[gkey] = g;
                    order.Add(gkey);
                }
                Add(g, part);
                if (part.Name == SpeciesBones.Head + "_skull")
                {
                    b.HeadRadius = part.Size.X * 0.5f;
                    b.HeadCenter = U(part.Pos);
                }
            }
            foreach (string key in order)
            {
                Group g = groups[key];
                var mesh = new Mesh { name = "Species_" + g.Name };
                if (g.V.Count > 65000) mesh.indexFormat = IndexFormat.UInt32;
                mesh.SetVertices(g.V);
                mesh.SetNormals(g.N);
                mesh.SetTriangles(g.T, 0);
                mesh.RecalculateBounds();
                b.Meshes.Add(mesh);
                var go = new GameObject(g.Name);
                go.transform.SetParent(g.Bone, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterial = g.Mat;
                mr.shadowCastingMode = g.Shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
                if (g.Fx) b.Fx.Add(go.transform);
            }
            return b;
        }

        /// <summary>Vật liệu 1 ô màu: lông chính / phụ = vật liệu riêng của con này (tô bẩn / nhợt được), phát sáng = Glow (HDR), còn lại dùng chung.</summary>
        private static Material MaterialFor(PartSpec part, string hex, Built b)
        {
            Color c = Prim.Hex(hex);
            if (part.Glow) return MaterialFactory.Glow(c * 2.2f);
            float smooth = 0.2f, metal = 0f;
            switch (part.Color)
            {
                case ColorSlot.Eye: smooth = 0.85f; break;
                case ColorSlot.Pupil: smooth = 0.92f; break;
                case ColorSlot.White: smooth = 0.9f; break;
                case ColorSlot.Nose: case ColorSlot.Tongue: smooth = 0.6f; break;
                case ColorSlot.Horn: case ColorSlot.Claw: case ColorSlot.Beak: case ColorSlot.Shell: smooth = 0.5f; break;
            }
            if (part.Color == ColorSlot.Horn && hex == "#B8C2CC")   // giáp thép: ánh kim
            {
                smooth = 0.7f;
                metal = 0.7f;
            }
            if (part.Color == ColorSlot.Main || part.Color == ColorSlot.Second)
            {
                var m = new Material(MaterialFactory.Lit(c, smooth)) { name = "Species_" + part.Color };
                b.Owned.Add(m);
                b.Tint.Add(m);
                b.TintBase.Add(c);
                return m;
            }
            return MaterialFactory.Lit(c, smooth, metal);
        }

        // ------------------------------------------------------------------ gộp mesh

        private sealed class Group
        {
            public Transform Bone;
            public Material Mat;
            public bool Fx, Shadows;
            public string Name;
            public readonly List<Vector3> V = new List<Vector3>();
            public readonly List<Vector3> N = new List<Vector3>();
            public readonly List<int> T = new List<int>();
        }

        private static void Add(Group g, PartSpec p)
        {
            MeshShape shape;
            Vector3 s = U(p.Size);
            switch (p.Shape)
            {
                case PartShape.Capsule:
                    shape = Capsule;
                    s.y *= 0.5f;
                    break;
                case PartShape.Cylinder:
                case PartShape.Disc:
                    shape = Cylinder;
                    break;
                case PartShape.Cone: shape = MeshShapes.Cone; break;
                case PartShape.Box: shape = MeshShapes.Box; break;
                default: shape = MeshShapes.Sphere; break;
            }
            s = new Vector3(Mathf.Max(s.x, 1e-4f), Mathf.Max(s.y, 1e-4f), Mathf.Max(s.z, 1e-4f));
            Quaternion r = Quaternion.Euler(p.Euler.X, p.Euler.Y, p.Euler.Z);
            Vector3 pos = U(p.Pos);
            int k = g.V.Count;
            for (int i = 0; i < shape.V.Length; i++)
            {
                g.V.Add(pos + r * Vector3.Scale(shape.V[i], s));
                Vector3 n = shape.N[i];
                g.N.Add((r * new Vector3(n.x / s.x, n.y / s.y, n.z / s.z)).normalized);
            }
            for (int i = 0; i < shape.T.Length; i++) g.T.Add(k + shape.T[i]);
        }

        private static MeshShape MakeCapsule(int lon, int lat)
        {
            var v = new List<Vector3>();
            var n = new List<Vector3>();
            var t = new List<int>();
            for (int j = 0; j <= lat; j++)   // lat lẻ: không có vòng ở đúng xích đạo => tách 2 nửa cầu gọn
            {
                float a = Mathf.PI * j / lat, y = Mathf.Cos(a), r = Mathf.Sin(a);
                for (int i = 0; i <= lon; i++)
                {
                    float b = 2f * Mathf.PI * i / lon;
                    var d = new Vector3(Mathf.Cos(b) * r, y, Mathf.Sin(b) * r);
                    v.Add(d * 0.5f + new Vector3(0f, y > 0f ? 0.5f : -0.5f, 0f));
                    n.Add(d);
                }
            }
            for (int j = 0; j < lat; j++)
                for (int i = 0; i < lon; i++)
                {
                    int a = j * (lon + 1) + i, c = a + lon + 1;
                    t.Add(a);
                    t.Add(a + 1);
                    t.Add(c);
                    t.Add(a + 1);
                    t.Add(c + 1);
                    t.Add(c);
                }
            return new MeshShape(v.ToArray(), n.ToArray(), t.ToArray());
        }

        private static MeshShape Shift(MeshShape s, Vector3 d)
        {
            var v = new Vector3[s.V.Length];
            for (int i = 0; i < v.Length; i++) v[i] = s.V[i] + d;
            return new MeshShape(v, s.N, s.T);
        }

        private static void Collect(Transform t, Dictionary<string, Transform> into)
        {
            if (!into.ContainsKey(t.name)) into[t.name] = t;
            for (int i = 0; i < t.childCount; i++) Collect(t.GetChild(i), into);
        }

        /// <summary>System.Numerics (bản vẽ, quy ước Unity) -> UnityEngine.</summary>
        public static Vector3 U(System.Numerics.Vector3 v) => new Vector3(v.X, v.Y, v.Z);
    }
}
