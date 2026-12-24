using System.Collections.Generic;
using PawAI.Core.Unity;
using PawAI.Garden.Scenery;
using UnityEngine;
using UnityEngine.Rendering;
using NVec2 = System.Numerics.Vector2;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Vẽ mặt cát <see cref="SandBed"/> (24/12): lưới động dùng shader mặt đất với vân cát riêng (Ground_Sand), nên ăn nắng, bóng, mưa y như đất quanh nó.
    /// Bé cào / lấp / giẫm và cào tre đổi độ cao thật; chỉ chép lại lưới khi cát đổi, tối đa ~25 lần / giây. Chỗ gọi đưa điểm theo thế giới.
    /// </summary>
    public sealed class SandView : MonoBehaviour
    {
        private const float UploadGap = 0.04f;

        private Mesh _mesh;
        private List<Vector3> _pos, _nrm;
        private List<Color> _col;
        private int _shown = -1;
        private float _wait;

        public SandBed Bed { get; private set; }

        public static SandView Create(Transform parent)
        {
            var go = new GameObject("Sand");
            go.transform.SetParent(parent, false);
            SandView v = go.AddComponent<SandView>();
            v.Bed = new SandBed();
            v.Build();
            return v;
        }

        private void Build()
        {
            int n = Bed.Pos.Length;
            _pos = new List<Vector3>(new Vector3[n]);
            _nrm = new List<Vector3>(new Vector3[n]);
            _col = new List<Color>(new Color[n]);
            var tex = Resources.Load<Texture2D>("Garden/Textures/Ground_Sand");
            var uv0 = new Vector2[n];
            var uv1 = new List<Vector4>(n);
            for (int i = 0; i < n; i++)
            {
                uv0[i] = new Vector2(1f, 0f);   // toàn lớp "đất" của shader mặt đất
                uv1.Add(new Vector4(0f, 0f, tex != null ? 0f : 1f, 0.5f));   // thiếu ảnh cát: nhuộm đất thành cát như bãi tắm
            }
            _mesh = new Mesh { name = "SandBed" };
            _mesh.MarkDynamic();
            Copy();
            _mesh.uv = uv0;
            _mesh.SetUVs(1, uv1);
            _mesh.triangles = Bed.Triangles();
            _mesh.bounds = new Bounds(Vector3.zero, new Vector3(SandBed.HalfX * 2f, 0.6f, SandBed.HalfZ * 2f));
            gameObject.AddComponent<MeshFilter>().sharedMesh = _mesh;
            var r = gameObject.AddComponent<MeshRenderer>();
            var mat = new Material(SceneryUnity.Mat(SceneryMat.Terrain)) { name = "Garden_Sand" };
            if (tex != null)
            {
                mat.SetTexture("_DirtTex", tex);
                mat.SetVector("_Tiling", new Vector4(0.4167f, 1.55f, 0.5f, 0.3333f));   // 1 ô ảnh cát = 0,65 m
                mat.SetVector("_Relief", new Vector4(0.9f, 1.5f, 1.6f, 0.5f));
            }
            r.sharedMaterial = mat;
            r.shadowCastingMode = ShadowCastingMode.Off;
            r.receiveShadows = true;
        }

        private void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
            var r = GetComponent<MeshRenderer>();
            if (r != null && r.sharedMaterial != null) Destroy(r.sharedMaterial);
        }

        private void Copy()
        {
            for (int i = 0; i < _pos.Count; i++)
            {
                System.Numerics.Vector3 p = Bed.Pos[i], q = Bed.Nrm[i];
                _pos[i] = new Vector3(p.X, p.Y, p.Z);
                _nrm[i] = new Vector3(q.X, q.Y, q.Z);
                _col[i] = new Color(0.08f, 0.17f, 0.02f, Bed.Dark[i]);
            }
            _mesh.SetVertices(_pos);
            _mesh.SetNormals(_nrm);
            _mesh.SetColors(_col);
            _shown = Bed.Version;
        }

        private void LateUpdate()
        {
            _wait -= Time.deltaTime;
            if (_shown == Bed.Version || _wait > 0f) return;
            _wait = UploadGap;
            Copy();
        }

        // ------------------------------------------------------------------ toạ độ thế giới

        private NVec2 Local(Vector3 world)
        {
            Vector3 p = transform.InverseTransformPoint(world);
            return new NVec2(p.x, p.z);
        }

        /// <summary>Điểm trên bãi (khung bãi) → thế giới, nằm trên mặt cát.</summary>
        public Vector3 World(NVec2 p) => transform.TransformPoint(new Vector3(p.X, Bed.Height(p), p.Y));

        public bool Contains(Vector3 world, float margin = 0f) => Bed.Contains(Local(world), margin);

        public void Scoop(Vector3 at, Vector3 throwDir, float power = 1f)
        {
            Vector3 d = transform.InverseTransformDirection(throwDir);
            Bed.Scoop(Local(at), new NVec2(d.x, d.z), power);
        }

        public void Fill(Vector3 at, float pile, float power = 1f) => Bed.Fill(Local(at), pile, power);

        public void Press(Vector3 at) => Bed.Press(Local(at));
    }
}
