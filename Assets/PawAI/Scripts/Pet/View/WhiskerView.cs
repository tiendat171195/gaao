using UnityEngine;
using N3 = System.Numerics.Vector3;
using Quat = System.Numerics.Quaternion;

namespace PawAI.Pet.View
{
    /// <summary>
    /// Râu của 1 bé (02/01/2027): 1 lưới nhỏ (<see cref="Whiskers"/>, ~430 đỉnh) gắn cứng vào xương đầu, vẽ bằng PawAI/ModelWhisker; ngọn râu đung đưa theo
    /// <see cref="WhiskerSway"/>. Khung cục bộ của lưới = hệ trục lúc nghỉ của model nên số đo râu dùng thẳng, không phải đổi.
    /// Số mỗi khung đặt qua MaterialPropertyBlock: chỗ khác thay vật liệu của bé (nhiễm bóng, lễ tiến hoá) cũng không ảnh hưởng.
    /// </summary>
    public sealed class WhiskerView
    {
        private static readonly int SwayLId = Shader.PropertyToID("_SwayL"), SwayRId = Shader.PropertyToID("_SwayR"), FloorId = Shader.PropertyToID("_Floor");
        private static Shader _shader;

        private readonly Transform _t;
        private readonly MeshRenderer _mr;
        private readonly WhiskerSway _sway;
        private readonly MaterialPropertyBlock _mpb = new MaterialPropertyBlock();

        private WhiskerView(Transform t, MeshRenderer mr, WhiskerSway sway)
        {
            _t = t;
            _mr = mr;
            _sway = sway;
        }

        /// <summary>Gắn râu vào đầu lúc bé còn ở dáng nghỉ. `fit` = hệ trục của râu → thế giới. null = thiếu shader / không có râu.</summary>
        public static WhiskerView Attach(Whiskers w, Transform head, EyeLidData.Fit fit, SpeciesModel.Built b, int layer)
        {
            if (w == null || head == null) return null;
            if (_shader == null) _shader = Shader.Find("PawAI/ModelWhisker");
            if (_shader == null) return null;
            int n = w.Pos.Length;
            var v = new Vector3[n];
            var d = new Vector3[n];
            var u = new Vector2[n];
            var wide = new System.Collections.Generic.List<Vector2>(n);
            var tag = new System.Collections.Generic.List<Vector4>(n);
            for (int i = 0; i < n; i++)
            {
                v[i] = U(w.Pos[i]);
                d[i] = U(w.Dir[i]);
                u[i] = new Vector2(w.U[i].X, w.U[i].Y);
                wide.Add(new Vector2(w.Width[i], 0f));
                tag.Add(new Vector4(w.Tag[i].X, w.Tag[i].Y, w.Tag[i].Z, w.Tag[i].W));
            }
            var mesh = new Mesh { name = "Whiskers", vertices = v, normals = d, uv = u, triangles = w.Tris };
            mesh.SetUVs(2, wide);
            mesh.SetUVs(3, tag);
            mesh.RecalculateBounds();
            Bounds box = mesh.bounds;
            box.Expand(w.Reach * 0.7f);   // râu cong theo gió / quán tính
            mesh.bounds = box;
            b.Meshes.Add(mesh);

            var go = new GameObject("whiskers") { layer = layer };
            Transform t = go.transform;
            t.SetPositionAndRotation(U(fit.Point(N3.Zero)), new Quaternion(fit.Rotation.X, fit.Rotation.Y, fit.Rotation.Z, fit.Rotation.W));
            t.localScale = Vector3.one * fit.Scale;
            t.SetParent(head, true);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            var m = new Material(_shader) { name = "ModelWhisker" };
            mr.sharedMaterial = m;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            b.Owned.Add(m);
            b.Tint.Add(m);          // bẩn, nhợt, hoá đá, đóng băng: đổi cùng da
            b.TintBase.Add(Color.white);
            return new WhiskerView(t, mr, new WhiskerSway(w.TipL, w.TipR, w.Up, w.Fwd, w.Reach, n + (int)(w.Reach * 1e4f)));
        }

        /// <summary>Mỗi khung, sau khi đầu đã đặt xong. `ground` = độ cao mặt đất dưới chân bé (râu không chui xuống đất).</summary>
        public void Tick(float mood, float ground, float dt)
        {
            if (_mr == null) return;
            Vector3 p = _t.position;
            Quaternion q = _t.rotation;
            _sway.Mood = mood;
            _sway.Step(new Quat(q.x, q.y, q.z, q.w), new N3(p.x, p.y, p.z), _t.lossyScale.y, dt);
            N3 l = _sway.Left, r = _sway.Right;
            _mpb.SetVector(SwayLId, new Vector4(l.X, l.Y, l.Z, 0f));
            _mpb.SetVector(SwayRId, new Vector4(r.X, r.Y, r.Z, 0f));
            _mpb.SetFloat(FloorId, ground);
            _mr.SetPropertyBlock(_mpb);
        }

        private static Vector3 U(N3 v) => new Vector3(v.X, v.Y, v.Z);
    }
}
