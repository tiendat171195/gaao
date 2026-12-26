using System.Collections.Generic;
using PawAI.Garden.Scenery;
using UnityEngine;
using NVec3 = System.Numerics.Vector3;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Chăn đắp lúc bé ốm nằm ngủ (27/12, Dat: "Đổi luôn cái chăn"): chăn chần bông phủ theo dáng nằm, do <see cref="BlanketMotion"/> tính; ở đây chỉ đưa lưới lên
    /// màn hình với shader PawAI/Towel. Bé nằm yên thì chăn chỉ phập phồng theo xương thân, 2 khung hình mới ghi lưới 1 lần.
    /// </summary>
    public sealed class BlanketView : MonoBehaviour
    {
        public readonly BlanketMotion Motion = new BlanketMotion();

        private readonly List<NVec3> _anchors = new List<NVec3>();
        private Transform _pet;
        private Transform[] _bones;
        private Mesh _mesh;
        private MeshRenderer _cloth;
        private Material[] _mats;
        private float _tiled, _skipped;

        public static BlanketView Create(Transform parent)
        {
            var go = new GameObject("SickBlanket");
            go.transform.SetParent(parent, false);
            var b = go.AddComponent<BlanketView>();
            b._mats = TowelView.Materials(TowelGen.Blanket);
            b._mesh = SceneryUnity.ToMesh(b.Motion.Sheet.Mesh, out Material[] plain);
            b._mesh.MarkDynamic();
            b._cloth = TowelView.Layer(go.transform, "Cloth", b._mesh, b._mats ?? plain);
            b._cloth.enabled = false;
            return b;
        }

        /// <summary>Đắp lên bé `pet` (Motion.Body đã đo). `bones` = xương ngực, eo, hông: chăn thở theo, bé trở mình thì chăn rủ lại.</summary>
        public void Lay(Transform pet, Transform[] bones, bool snug)
        {
            _pet = pet;
            _bones = bones;
            Motion.Lay(snug);
        }

        private void LateUpdate()
        {
            if (_pet == null || !_pet.gameObject.activeInHierarchy || !Motion.Showing)
            {
                _cloth.enabled = false;
                return;
            }
            _skipped += Time.deltaTime;
            if (Motion.Still && _cloth.enabled && (Time.frameCount & 1) == 1) return;   // chăn nằm yên: ghi lưới cách khung
            _anchors.Clear();
            foreach (Transform b in _bones)
            {
                if (b == null) continue;
                Vector3 p = _pet.InverseTransformPoint(b.position);
                _anchors.Add(new NVec3(p.x, p.y, p.z));
            }
            bool on = Motion.Update(_skipped, _anchors);
            _skipped = 0f;
            _cloth.enabled = on;
            if (!on) return;
            if (_mats != null && Mathf.Abs(Motion.Scale - _tiled) > 0.02f) TowelView.Tile(_mats, TowelGen.Blanket, _tiled = Motion.Scale);
            transform.SetPositionAndRotation(_pet.position, _pet.rotation);
            transform.localScale = _pet.lossyScale;
            TowelView.Upload(_mesh, Motion.Sheet.Mesh);
        }

        private void OnDestroy()
        {
            if (_mesh != null) Destroy(_mesh);
            if (_mats == null) return;
            foreach (Material m in _mats) Destroy(m);
        }
    }
}
