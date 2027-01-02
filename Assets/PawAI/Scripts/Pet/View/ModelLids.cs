using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using N3 = System.Numerics.Vector3;

namespace PawAI.Pet.View
{
    /// <summary>
    /// Mí mắt cho model 3D Hunyuan (mắt vẽ sẵn trong texture nên không tự nhắm được): nạp tấm mí nướng sẵn (<see cref="EyeLidData"/>,
    /// Resources/Pets/Lids/&lt;model&gt;.txt), dựng lưới mỗi mắt gắn vào xương đầu (lúc model còn ở dáng gốc, trước khi DNA co giãn xương),
    /// vật liệu PawAI/ModelLid tô màu lông DNA như ModelSkin. Mỗi frame chỉ đặt độ nhắm; mở mắt thì tắt hẳn renderer (không tốn vẽ).
    /// </summary>
    public static class ModelLids
    {
        private static readonly Dictionary<string, EyeLidData> Cache = new Dictionary<string, EyeLidData>();
        private static readonly int CloseId = Shader.PropertyToID("_Close");
        private static readonly int TurnId = Shader.PropertyToID("_EyeTurn");
        private static readonly int GazeId = Shader.PropertyToID("_EyeGaze");
        private static readonly int LidsId = Shader.PropertyToID("_EyeLids");
        private static Shader _shader;

        /// <summary>Đọc (có nhớ đệm) dữ liệu mí của model; null = model này chưa có mí hoặc file hỏng (đã báo log).</summary>
        public static EyeLidData DataFor(string file)
        {
            if (string.IsNullOrEmpty(file)) return null;
            if (Cache.TryGetValue(file, out EyeLidData d)) return d;
            TextAsset ta = Resources.Load<TextAsset>(EyeLidData.Folder + file);
            d = null;
            if (ta != null)
            {
                d = EyeLidData.Parse(ta.text, out string error);
                if (d == null) Debug.LogWarning("[PawAI] mí mắt " + file + " hỏng: " + error);
            }
            Cache[file] = d;
            return d;
        }

        /// <summary>Gắn mí vào model vừa nạp (gọi trước khi co giãn xương theo DNA). false = không có mí (mèo vẫn chạy, chỉ không chớp).</summary>
        public static bool Attach(SpeciesModel.Built b, string file, Color fur)
        {
            EyeLidData data = DataFor(file);
            if (data == null) return false;
            Transform head = b.Bone(SpeciesBones.Head), top = b.Mark(SpeciesBones.SocketHeadTop), mouth = b.Mark(SpeciesBones.SocketMouth);
            if (head == null || top == null || mouth == null) return false;
            if (!EyeLidData.TryFit(data.Refs["head"], data.Refs["socket_head_top"], data.Refs["socket_mouth"],
                                   N(b.Mark(SpeciesBones.Head).position), N(top.position), N(mouth.position), out EyeLidData.Fit fit)) return false;
            if (_shader == null) _shader = Shader.Find("PawAI/ModelLid");
            if (_shader == null) return false;
            Transform bone = b.Bone(data.Bone) ?? head;
            for (int e = 0; e < data.Eyes.Count; e++)
            {
                EyeLidData.Eye eye = data.Eyes[e];
                int n = eye.Positions.Count;
                var verts = new List<Vector3>(n);
                var norms = new List<Vector3>(n);
                var cols = new List<Color>(n);
                var uv = new List<Vector2>(n);
                for (int i = 0; i < n; i++)
                {
                    verts.Add(bone.InverseTransformPoint(U(fit.Point(eye.Positions[i]))));
                    norms.Add(bone.InverseTransformDirection(U(fit.Direction(eye.Normals[i]))));
                    N3 c = eye.Colors[i];
                    cols.Add(new Color(c.X, c.Y, c.Z, 1f));   // sRGB như file; shader tự đổi sang linear
                    uv.Add(new Vector2(eye.Lid[i].X, eye.Lid[i].Y));
                }
                var mesh = new Mesh { name = "EyeLid_" + file + "_" + e };
                mesh.SetVertices(verts);
                mesh.SetNormals(norms);
                mesh.SetColors(cols);
                mesh.SetUVs(0, uv);
                mesh.SetTriangles(eye.Triangles, 0);
                mesh.RecalculateBounds();
                b.Meshes.Add(mesh);

                var go = new GameObject("EyeLid" + e);
                go.transform.SetParent(bone, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.shadowCastingMode = ShadowCastingMode.Off;
                var m = new Material(_shader) { name = "ModelLid" };
                m.SetColor("_FurColor", fur);
                m.SetFloat(CloseId, 0f);
                r.sharedMaterial = m;
                r.enabled = false;
                b.Owned.Add(m);
                b.Tint.Add(m);   // ốm nhợt, bẩn, ướt, lóe sáng tiến hóa theo lông
                b.TintBase.Add(Color.white);
                b.Lids.Add(r);
                b.LidMats.Add(m);
            }
            return b.Lids.Count > 0;
        }

        /// <summary>Đặt độ nhắm (0 = mở, 1 = nhắm) cho mọi mí; mở thì tắt renderer.</summary>
        public static void Apply(SpeciesModel.Built b, float close, ref float shown)
        {
            if (b == null || b.Lids.Count + b.PaintedEyes.Count == 0) return;
            close = Mathf.Clamp01(close);
            if (Mathf.Abs(close - shown) < 0.004f) return;
            shown = close;
            bool on = close > EyeLidData.MinClose;
            foreach (Material m in b.PaintedEyes)   // mắt vẽ bằng shader (bộ lông DNA): mí khép ngay trong shader
                if (m != null) m.SetFloat(CloseId, on ? close : 0f);
            for (int i = 0; i < b.Lids.Count; i++)
            {
                if (b.Lids[i] == null) continue;
                if (b.Lids[i].enabled != on) b.Lids[i].enabled = on;
                if (on) b.LidMats[i].SetFloat(CloseId, close);
            }
        }

        /// <summary>Báo hướng đầu cho mắt vẽ bằng shader: giác mạc phản chiếu và mống mắt trượt đúng theo góc nhìn. Gọi mỗi khung, sau khi xương đã đặt.</summary>
        public static void Aim(SpeciesModel.Built b)
        {
            if (b == null || b.EyeHead == null || b.PaintedEyes.Count == 0) return;
            Quaternion q = b.EyeHead.rotation * b.EyeRest;
            var v = new Vector4(q.x, q.y, q.z, q.w);
            foreach (Material m in b.PaintedEyes)
                if (m != null) m.SetVector(TurnId, v);
        }

        /// <summary>Đưa ánh nhìn (<see cref="EyeGaze"/>) vào mắt vẽ bằng shader: 2 mống mắt lệch theo chỗ đang nhìn, mí trên dưới theo tâm trạng; `mouth` = miệng há 0..1 (lòng miệng).</summary>
        public static void Look(SpeciesModel.Built b, EyeGaze g, float mouth = 0f)
        {
            if (b == null || g == null || b.PaintedEyes.Count == 0) return;
            System.Numerics.Vector2 l = g.Offset(0), r = g.Offset(1);
            var gaze = new Vector4(l.X, l.Y, r.X, r.Y);
            var lids = new Vector4(g.UpperLid, g.LowerLid, mouth, 0f);
            foreach (Material m in b.PaintedEyes)
            {
                if (m == null) continue;
                m.SetVector(GazeId, gaze);
                m.SetVector(LidsId, lids);
            }
        }

        private static N3 N(Vector3 v) => new N3(v.x, v.y, v.z);
        private static Vector3 U(N3 v) => new Vector3(v.X, v.Y, v.Z);
    }
}
