using System.Collections.Generic;
using PawFit.Core.Unity;
using UnityEngine;
using UnityEngine.Rendering;

namespace PawFit.Pet.View
{
    /// <summary>
    /// Dựng thân da liền Phase 20 trong Unity từ <see cref="SculptMesh"/> (C# thuần, Sculptor): 1 SkinnedMeshRenderer bọc cả con
    /// (da co giãn mượt theo xương, không còn các khối ghép rời), xương = Transform đúng tên chuẩn (SpeciesBones) nên mọi chuyển động / giáp /
    /// hiệu ứng tìm xương theo tên vẫn chạy; mắt = khối cầu cứng gắn xương đầu, vẽ bằng shader mắt Gen1 (mống mắt to, đốm sáng long lanh).
    /// Lưới dựng 1 lần cho mỗi (DNA, giai đoạn, hệ) rồi giữ trong bộ nhớ đệm: về vườn / vào trận dựng lại gần như tức thì.
    /// </summary>
    public static class SculptModel
    {
        private const int CacheSize = 6;
        private static readonly List<KeyValuePair<string, SculptMesh>> Cache = new List<KeyValuePair<string, SculptMesh>>();
        private static Mesh _eyeMesh;
        private static Shader _skin, _eye;

        /// <summary>Lưới da liền của 1 con (null = loài chưa có thân da liền, dùng model ghép khối cũ).</summary>
        public static SculptMesh MeshFor(PetDna dna, EvolutionStage stage, AdultForm form)
        {
            if (dna == null || !SpeciesSculpt.Has((Species)dna.Species)) return null;
            string key = DnaCodec.Encode(dna) + "|" + (int)stage + "|" + (int)form;
            for (int i = 0; i < Cache.Count; i++)
                if (Cache[i].Key == key)
                {
                    KeyValuePair<string, SculptMesh> hit = Cache[i];
                    Cache.RemoveAt(i);
                    Cache.Add(hit);   // mới dùng: để cuối (bỏ cái lâu không dùng trước)
                    return hit.Value;
                }
            SculptSpec spec = SpeciesSculpt.For(dna, stage, form);
            if (spec == null) return null;
            SculptMesh mesh = Sculptor.Build(spec);
            Cache.Add(new KeyValuePair<string, SculptMesh>(key, mesh));
            if (Cache.Count > CacheSize) Cache.RemoveAt(0);
            return mesh;
        }

        /// <summary>Dựng thân da liền dưới `parent` (null = loài chưa có thân da liền).</summary>
        public static SpeciesModel.Built TryBuild(PetDna dna, EvolutionStage stage, AdultForm form, Transform parent)
        {
            SculptMesh m = MeshFor(dna, stage, form);
            return m != null ? Build(m, parent) : null;
        }

        public static SpeciesModel.Built Build(SculptMesh m, Transform parent)
        {
            SculptSpec spec = m.Spec;
            var b = new SpeciesModel.Built { External = false, HeadRadius = spec.HeadRadius };

            // ---- xương: Transform rỗng đúng tên, không xoay lúc đứng yên (cha luôn có trước con)
            var bones = new Transform[spec.Bones.Count];
            for (int i = 0; i < spec.Bones.Count; i++)
            {
                SculptBone sb = spec.Bones[i];
                Transform p = sb.Parent >= 0 ? bones[sb.Parent] : parent;
                Vector3 local = U(sb.Pos) - (sb.Parent >= 0 ? U(spec.Bones[sb.Parent].Pos) : Vector3.zero);
                bones[i] = Prim.Group(p, sb.Name, local);
                b.Bones[sb.Name] = bones[i];
                if (sb.Parent < 0) b.Root = bones[i];
            }
            int head = spec.BoneIndex(SpeciesBones.Head);
            if (head >= 0) b.HeadCenter = U(spec.HeadCenter) - U(spec.Bones[head].Pos);
            int leg = spec.BoneIndex(SpeciesBones.LegFL);
            if (leg < 0) leg = spec.BoneIndex(SpeciesBones.LegL);
            if (leg >= 0) b.LegTop = spec.Bones[leg].Pos.Y;

            // ---- lưới da + trọng số bám xương
            int n = m.VertexCount;
            var verts = new List<Vector3>(n);
            var normals = new List<Vector3>(n);
            var colors = new List<Color>(n);
            var uv0 = new List<Vector2>(n);
            var uv1 = new List<Vector2>(n);
            var weights = new BoneWeight[n];
            for (int i = 0; i < n; i++)
            {
                verts.Add(U(m.Positions[i]));
                normals.Add(U(m.Normals[i]));
                System.Numerics.Vector4 c = m.Colors[i], s = m.Surface[i];
                colors.Add(new Color(c.X, c.Y, c.Z, c.W));
                uv0.Add(new Vector2(s.X, s.Y));
                uv1.Add(new Vector2(s.Z, s.W));
                int k = i * 4;
                weights[i] = new BoneWeight
                {
                    boneIndex0 = m.BoneIndex[k], weight0 = m.BoneWeight[k], boneIndex1 = m.BoneIndex[k + 1], weight1 = m.BoneWeight[k + 1],
                    boneIndex2 = m.BoneIndex[k + 2], weight2 = m.BoneWeight[k + 2], boneIndex3 = m.BoneIndex[k + 3], weight3 = m.BoneWeight[k + 3],
                };
            }
            var mesh = new Mesh { name = "Sculpt_" + spec.Name };
            if (n > 65000) mesh.indexFormat = IndexFormat.UInt32;
            mesh.SetVertices(verts);
            mesh.SetNormals(normals);
            mesh.SetColors(colors);
            mesh.SetUVs(0, uv0);
            mesh.SetUVs(1, uv1);
            mesh.SetTriangles(new List<int>(m.Triangles), 0);
            mesh.boneWeights = weights;
            var binds = new Matrix4x4[bones.Length];
            for (int i = 0; i < bones.Length; i++) binds[i] = Matrix4x4.Translate(-U(spec.Bones[i].Pos));   // xương không xoay, cùng tỉ lệ với lưới
            mesh.bindposes = binds;
            mesh.RecalculateBounds();
            b.Meshes.Add(mesh);

            var go = new GameObject("Skin");
            go.transform.SetParent(parent, false);
            var smr = go.AddComponent<SkinnedMeshRenderer>();
            smr.sharedMesh = mesh;
            smr.bones = bones;
            smr.rootBone = b.Root;
            smr.updateWhenOffscreen = false;
            Bounds lb = mesh.bounds;
            lb.Expand(lb.size.magnitude * 0.6f);   // nhảy / dang cánh / quất đuôi vẫn trong khung (không bị cắt khi ra rìa camera)
            smr.localBounds = lb;
            smr.shadowCastingMode = ShadowCastingMode.On;
            Material skin = SkinMaterial();
            smr.sharedMaterial = skin;
            b.Owned.Add(skin);
            b.Tint.Add(skin);
            b.TintBase.Add(Color.white);

            // ---- mắt: khối cầu cứng gắn xương đầu (cùng tên eye_l / eye_r[_2] để chớp mắt / ngủ nhắm mắt)
            foreach (SculptEye e in spec.Eyes)
            {
                if (e.Bone < 0) continue;
                Transform hb = bones[e.Bone];
                string bone = spec.Bones[e.Bone].Name;
                string sfx = bone.StartsWith(SpeciesBones.Head + "_", System.StringComparison.Ordinal) ? bone.Substring(SpeciesBones.Head.Length) : "";
                // xương mắt rỗng (chớp mắt = co trục Y của xương này) + khối cầu mắt là con, mang bán kính
                Transform eyeBone = Prim.Group(hb, (e.Side < 0 ? SpeciesBones.EyeL : SpeciesBones.EyeR) + sfx, U(e.Center) - U(spec.Bones[e.Bone].Pos));
                eyeBone.localRotation = Quaternion.LookRotation(U(e.Forward), U(e.Up));
                var ball = new GameObject("ball");
                ball.transform.SetParent(eyeBone, false);
                ball.transform.localScale = Vector3.one * e.Radius;
                ball.AddComponent<MeshFilter>().sharedMesh = EyeMesh;
                var mr = ball.AddComponent<MeshRenderer>();
                Material em = EyeMaterial(e);
                mr.sharedMaterial = em;
                mr.shadowCastingMode = ShadowCastingMode.Off;
                b.Owned.Add(em);
                if (em.HasProperty("_IrisColor"))   // mắt lóe sáng (Phase 20.4): nhớ màu mống mắt gốc để nhân sáng lúc nhìn hóa đá
                {
                    b.Eyes.Add(em);
                    b.EyeBase.Add(new Color(e.Iris.R, e.Iris.G, e.Iris.B) * (1f + e.Glow * 1.6f));
                }
                b.Bones[eyeBone.name] = eyeBone;
            }
            return b;
        }

        private static Material SkinMaterial()
        {
            if (_skin == null) _skin = Shader.Find("PawFit/CreatureSkin");
            Material m = _skin != null ? new Material(_skin) : new Material(MaterialFactory.Lit(Color.white, 0.2f));
            m.name = "CreatureSkin";
            if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
            return m;
        }

        private static Material EyeMaterial(SculptEye e)
        {
            if (_eye == null) _eye = Shader.Find("PawFit/Gen1Eye");
            var iris = new Color(e.Iris.R, e.Iris.G, e.Iris.B);
            if (_eye == null)
            {
                var lit = new Material(MaterialFactory.Lit(iris * 0.35f, 0.92f)) { name = "Eye" };
                return lit;
            }
            var m = new Material(_eye) { name = "Eye" };
            m.SetColor("_IrisColor", iris * (1f + e.Glow * 1.6f));   // mắt phát sáng (bóng tối / ánh sáng): mống mắt HDR, Bloom tỏa sáng
            m.SetFloat("_Side", e.Side);
            m.SetVector("_PupilSize", new Vector4(e.PupilX, e.PupilY, 0f, 0f));
            m.SetFloat("_Highlight", 2f);
            return m;
        }

        /// <summary>Khối cầu bán kính 1, UV = toạ độ mắt nhìn thẳng (x phải, y lên, −1..1) đúng như shader mắt Gen1 cần.</summary>
        private static Mesh EyeMesh
        {
            get
            {
                if (_eyeMesh != null) return _eyeMesh;
                const int lon = 20, lat = 14;
                var v = new List<Vector3>();
                var uv = new List<Vector2>();
                var t = new List<int>();
                for (int j = 0; j <= lat; j++)
                {
                    float a = Mathf.PI * j / lat, y = Mathf.Cos(a), r = Mathf.Sin(a);
                    for (int i = 0; i <= lon; i++)
                    {
                        float bb = 2f * Mathf.PI * i / lon;
                        var p = new Vector3(Mathf.Cos(bb) * r, y, Mathf.Sin(bb) * r);
                        // trục nhìn = +Z cục bộ (2 cực ở trước / sau); UV chiếu phẳng theo mặt trước nên không có đường nối
                        var q = new Vector3(p.x, p.z, -p.y);
                        v.Add(q);
                        uv.Add(new Vector2(q.x, q.y));
                    }
                }
                for (int j = 0; j < lat; j++)
                    for (int i = 0; i < lon; i++)
                    {
                        int a = j * (lon + 1) + i, c = a + lon + 1;
                        Tri(v, t, a, c, a + 1);
                        Tri(v, t, a + 1, c, c + 1);
                    }
                _eyeMesh = new Mesh { name = "SculptEye" };
                _eyeMesh.SetVertices(v);
                _eyeMesh.SetNormals(v);
                _eyeMesh.SetUVs(0, uv);
                _eyeMesh.SetTriangles(t, 0);
                _eyeMesh.RecalculateBounds();
                return _eyeMesh;
            }
        }

        /// <summary>Thêm tam giác, tự đảo chiều để mặt trước quay ra ngoài (Unity: (b−a)×(c−a) cùng chiều pháp tuyến ngoài).</summary>
        private static void Tri(List<Vector3> v, List<int> t, int a, int b, int c)
        {
            Vector3 face = Vector3.Cross(v[b] - v[a], v[c] - v[a]);
            if (Vector3.Dot(face, v[a] + v[b] + v[c]) < 0f)
            {
                int s = b;
                b = c;
                c = s;
            }
            t.Add(a);
            t.Add(b);
            t.Add(c);
        }

        private static Vector3 U(System.Numerics.Vector3 v) => new Vector3(v.X, v.Y, v.Z);
    }
}
