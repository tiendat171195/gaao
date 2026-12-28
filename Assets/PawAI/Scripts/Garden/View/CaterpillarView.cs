using System.Collections.Generic;
using PawAI.Garden.Scenery;
using UnityEngine;
using NVec3 = System.Numerics.Vector3;

namespace PawAI.Garden.View
{
    /// <summary>Hình con sâu trên luống rau (28/12): 1 lưới duy nhất từ <see cref="CaterpillarGen"/>, uốn từng khung hình theo nhịp bò.</summary>
    public sealed class CaterpillarView : MonoBehaviour
    {
        private static MeshData _rest;

        private readonly List<NVec3> _p = new List<NVec3>(), _n = new List<NVec3>();
        private readonly List<Vector3> _pos = new List<Vector3>(), _nrm = new List<Vector3>();
        private Mesh _mesh;
        private Vector3 _vel, _spin;
        private float _flung = -1f;

        public static CaterpillarView Create(Transform parent)
        {
            if (_rest == null) _rest = CaterpillarGen.Build();
            var go = new GameObject("Pest");
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<CaterpillarView>();
            v._mesh = SceneryUnity.ToMesh(_rest, out Material[] mats);
            v._mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = v._mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = mats;
            v.Pose(0.4f, 0f, 0f);
            return v;
        }

        /// <summary>`arch` 0..1 cong lưng, `wave` pha uốn ngang (radian), `nod` gật đầu (độ).</summary>
        public void Pose(float arch, float wave, float nod)
        {
            CaterpillarGen.Pose(_rest.Pos, _rest.Nrm, arch, wave, nod, _p, _n);
            _pos.Clear();
            _nrm.Clear();
            for (int i = 0; i < _p.Count; i++)
            {
                _pos.Add(new Vector3(_p[i].X, _p[i].Y, _p[i].Z));
                _nrm.Add(new Vector3(_n[i].X, _n[i].Y, _n[i].Z));
            }
            _mesh.SetVertices(_pos);
            _mesh.SetNormals(_nrm);
            _mesh.RecalculateBounds();
        }

        /// <summary>Bị bé vồ trúng: 1 con y hệt văng khỏi luống, lộn vài vòng rồi biến mất trong cỏ.</summary>
        public void Fling(Transform parent, Vector3 toward)
        {
            CaterpillarView c = Create(parent);
            c.transform.SetPositionAndRotation(transform.position, transform.rotation);
            c.transform.localScale = transform.lossyScale;
            c._vel = toward * 1.5f + Vector3.up * 2.7f;
            c._spin = new Vector3(120f, 90f, -560f);
            c._flung = 0f;
        }

        private void Update()
        {
            if (_flung < 0f) return;
            float dt = Time.deltaTime;
            _flung += dt;
            _vel.y -= 7.5f * dt;
            transform.position += _vel * dt;
            transform.Rotate(_spin * dt, Space.Self);
            Pose(0.9f, _flung * 30f, 0f);   // quẫy trên không
            if (_flung > 0.55f) transform.localScale *= Mathf.Exp(-dt * 9f);
            if (_flung > 1f) Destroy(gameObject);
        }

        private void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
        }
    }
}
