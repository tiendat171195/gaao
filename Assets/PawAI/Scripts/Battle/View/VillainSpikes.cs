using System;
using System.Collections.Generic;
using PawAI.Core.Unity;
using PawAI.Pet;
using UnityEngine;
using UnityEngine.Rendering;
using NVec3 = System.Numerics.Vector3;
using NVec4 = System.Numerics.Vector4;

namespace PawAI.Battle.View
{
    /// <summary>
    /// Gai bóng mọc dọc sống lưng của bé nhiễm bóng (Leo tháp): chỗ mọc đo từ chính lưới của model (<see cref="SpineThorns"/>), mỗi gai bám xương dưới chân nó
    /// nên cong / nhún / lao theo thân. Cả hàng gai là 1 lưới, 1 lần vẽ. Lúc thường thở nhẹ; <see cref="Raise"/> = 1 thì dựng đứng, dài ra, ngọn cháy sáng
    /// (gồng phá vây, gầm nổi điên); <see cref="Gone"/> = bóng tối rời người, gai rụng từ đuôi lên. Model không đo được thì không có gai.
    /// </summary>
    public sealed class VillainSpikes : MonoBehaviour
    {
        private struct Thorn
        {
            public Transform T;
            public Quaternion Rest, Up;
            public float Size, Along;
            public bool Ridge;
        }

        private static readonly int GlowId = Shader.PropertyToID("_GlowScale"), PulseId = Shader.PropertyToID("_GlowPulse");
        private static readonly Vector3 TipAt = new Vector3(0f, 1f, -0.32f);

        /// <summary>0 = lúc thường, 1 = dựng đứng.</summary>
        public float Raise;

        /// <summary>Bóng tối đã rời bé (bị hạ).</summary>
        public bool Gone;

        private Thorn[] _all = new Thorn[0];
        private Mesh _mesh;
        private Material _mat;
        private Color _tip;
        private float _clock, _raised, _left = 1f;

        /// <summary>`pet` = khung của hình thú (mặt trước +Z, chân ở gốc). null = model này không đo được lưng.</summary>
        public static VillainSpikes Attach(Transform pet, bool boss)
        {
            SkinnedMeshRenderer skin = null;
            foreach (SkinnedMeshRenderer s in pet.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (s.sharedMesh != null && s.sharedMesh.isReadable && s.bones != null && (skin == null || s.sharedMesh.vertexCount > skin.sharedMesh.vertexCount)) skin = s;
            if (skin == null) return null;
            BoneWeight[] weights = skin.sharedMesh.boneWeights;
            Transform[] bones = skin.bones;
            var baked = new Mesh { name = "SpineProbe" };
            var verts = new List<Vector3>();
            skin.BakeMesh(baked, true);   // đã nhân cỡ: đỉnh thế giới = vị trí + xoay × đỉnh
            baked.GetVertices(verts);
            Destroy(baked);
            if (verts.Count == 0 || weights == null || weights.Length != verts.Count) return null;
            var torso = new bool[bones.Length];
            for (int i = 0; i < bones.Length; i++) torso[i] = bones[i] != null && IsTorso(PawAI.Pet.SoftFlesh.HostOf(bones[i].name) ?? bones[i].name);
            Vector3 at = skin.transform.position;
            Quaternion turn = skin.transform.rotation;
            var pts = new NVec3[verts.Count];
            for (int i = 0; i < pts.Length; i++)
            {
                Vector3 p = pet.InverseTransformPoint(at + turn * verts[i]);
                pts[i] = new NVec3(p.x, p.y, p.z);
            }
            List<SpineThorn> list = SpineThorns.Find(pts, skin.sharedMesh.triangles, i => weights[i].boneIndex0 < torso.Length && torso[weights[i].boneIndex0], boss ? 7 : 5, boss ? 6 : 4);
            if (list.Count == 0) return null;

            var go = new GameObject("ShadowThorns");
            go.transform.SetParent(pet, false);
            var v = go.AddComponent<VillainSpikes>();
            v._tip = boss ? new Color(1f, 0.05f, 0.09f) : new Color(0.5f, 0.09f, 1f);
            v.Grow(pet, list, bones, weights, boss);
            return v;
        }

        private static bool IsTorso(string bone) => bone == SpeciesBones.Body || bone == SpeciesBones.Chest || bone == "waist" || bone == SpeciesBones.Shell
                                                    || bone.StartsWith(SpeciesBones.Spine, StringComparison.Ordinal);

        private void Grow(Transform pet, List<SpineThorn> list, Transform[] bones, BoneWeight[] weights, bool boss)
        {
            var pos = new List<NVec3>();
            var nrm = new List<NVec3>();
            var col = new List<NVec4>();
            var surf = new List<NVec4>();
            var tris = new List<int>();
            SpineThorns.Blade(new NVec3(_tip.r, _tip.g, _tip.b), pos, nrm, col, surf, tris);
            int one = pos.Count, n = one * list.Count;
            var verts = new List<Vector3>(n);
            var normals = new List<Vector3>(n);
            var colors = new List<Color>(n);
            var uv0 = new List<Vector2>(n);
            var uv1 = new List<Vector2>(n);
            var index = new List<int>(tris.Count * list.Count);
            var skin = new BoneWeight[n];
            var hold = new Transform[list.Count];
            var binds = new Matrix4x4[list.Count];
            _all = new Thorn[list.Count];
            for (int k = 0; k < list.Count; k++)
            {
                SpineThorn s = list[k];
                Transform bone = bones[weights[s.Vertex].boneIndex0];
                Transform t = Prim.Group(bone, "Thorn");
                var dir = new Vector3(s.Dir.X, s.Dir.Y, s.Dir.Z);
                t.position = pet.TransformPoint(new Vector3(s.Root.X, s.Root.Y, s.Root.Z));
                Vector3 head = Vector3.ProjectOnPlane(Vector3.forward, dir).normalized;
                Quaternion rest = pet.rotation * Quaternion.LookRotation(head, dir), up = pet.rotation * Quaternion.AngleAxis(24f, Vector3.right) * Quaternion.LookRotation(head, dir);
                Quaternion toBone = Quaternion.Inverse(bone.rotation);
                float unit = Mathf.Abs(pet.lossyScale.y) / Mathf.Max(1e-5f, Mathf.Abs(bone.lossyScale.y));   // xương từ Blender có thể mang tỉ lệ 100 lần
                _all[k] = new Thorn { T = t, Rest = toBone * rest, Up = toBone * up, Size = s.Length * unit, Along = s.Along, Ridge = s.Ridge };
                hold[k] = t;
                binds[k] = Matrix4x4.Translate(Vector3.zero);
                for (int i = 0; i < one; i++)
                {
                    skin[verts.Count] = new BoneWeight { boneIndex0 = k, weight0 = 1f };
                    verts.Add(new Vector3(pos[i].X, pos[i].Y, pos[i].Z));
                    normals.Add(new Vector3(nrm[i].X, nrm[i].Y, nrm[i].Z));
                    colors.Add(new Color(col[i].X, col[i].Y, col[i].Z, col[i].W));
                    uv0.Add(new Vector2(surf[i].X, surf[i].Y));
                    uv1.Add(new Vector2(surf[i].Z, surf[i].W));
                }
                foreach (int i in tris) index.Add(i + k * one);
            }
            _mesh = new Mesh { name = "ShadowThorns" };
            _mesh.SetVertices(verts);
            _mesh.SetNormals(normals);
            _mesh.SetColors(colors);
            _mesh.SetUVs(0, uv0);
            _mesh.SetUVs(1, uv1);
            _mesh.SetTriangles(index, 0);
            _mesh.boneWeights = skin;
            _mesh.bindposes = binds;
            _mesh.RecalculateBounds();
            Shader sh = Shader.Find("PawAI/CreatureSkin");
            _mat = sh != null ? new Material(sh) { name = "ShadowThorns" } : new Material(MaterialFactory.Lit(new Color(0.18f, 0.08f, 0.26f), 0.6f));
            if (_mat.HasProperty("_GlowPulse")) _mat.SetFloat(PulseId, 0.8f);
            var r = gameObject.AddComponent<SkinnedMeshRenderer>();
            r.sharedMesh = _mesh;
            r.bones = hold;
            r.updateWhenOffscreen = false;
            r.localBounds = new Bounds(new Vector3(0f, 0.6f, 0f), new Vector3(2.4f, 2.4f, 2.8f));   // theo khung thú: đủ rộng cho mọi dáng nhảy / lộn
            r.shadowCastingMode = ShadowCastingMode.On;
            r.sharedMaterial = _mat;
            Pose();
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            _clock += dt;
            _raised = Mathf.MoveTowards(_raised, Mathf.Clamp01(Raise), dt * (Raise > _raised ? 6f : 1.8f));
            _left = Mathf.MoveTowards(_left, Gone ? 0f : 1f, dt * 1.5f);
            Pose();
        }

        private void Pose()
        {
            for (int i = 0; i < _all.Length; i++)
            {
                Thorn s = _all[i];
                if (s.T == null) continue;   // model đã đổi (lớn lên): gai cũ rụng theo xương cũ
                float wave = 1f + 0.04f * Mathf.Sin(_clock * 2.6f - s.Along * 5f) + 0.05f * _raised * Mathf.Sin(_clock * 31f + s.Along * 9f);   // dựng lên thì rung bần bật
                float k = Mathf.Clamp01(_left * 1.8f - (1f - s.Along) * 0.8f);
                s.T.localScale = Vector3.one * Mathf.Max(1e-4f, s.Size * wave * k * (1f + 0.45f * _raised));
                s.T.localRotation = Quaternion.Slerp(s.Rest, s.Up, _raised);
            }
            if (_mat != null && _mat.HasProperty("_GlowScale"))
            {
                Color c = MatColor.Get(_mat);   // bản đồ tháp tô đen bóng tầng khóa: ngọn gai cũng tắt theo
                _mat.SetFloat(GlowId, (2.4f + 4.6f * _raised) * Mathf.Clamp01(Mathf.Max(c.r, Mathf.Max(c.g, c.b))));
            }
        }

        /// <summary>Đốm sáng ở ngọn gai giữa lưng (gọi mỗi khung hình cùng mắt đỏ + khói).</summary>
        public void Draw(GlowFx g, float scale)
        {
            if (_left < 0.5f) return;
            Color c = new Color(_tip.r * 2.2f, _tip.g * 2.2f, _tip.b * 2.2f);
            for (int i = 0; i < _all.Length; i++)
                if (_all[i].Ridge && _all[i].T != null)
                    g.Draw(new Glow { Pos = _all[i].T.TransformPoint(TipAt), Size = (0.14f + 0.2f * _raised) * scale, Color = c, Opacity = 0.35f + 0.5f * _raised });
        }

        private void OnDestroy()
        {
            foreach (Thorn s in _all)
                if (s.T != null) Destroy(s.T.gameObject);
            if (_mesh != null) Destroy(_mesh);
            if (_mat != null) Destroy(_mat);
        }
    }
}
