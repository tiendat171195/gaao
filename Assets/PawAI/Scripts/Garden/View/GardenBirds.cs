using System;
using System.Collections.Generic;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Garden.Scenery;
using UnityEngine;
using UnityEngine.Rendering;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Chim nhỏ ghé vườn (23/12): sẻ nâu, oanh ngực cam, bạc má xanh. Đường bay, nhảy, mổ = <see cref="BirdFlock"/> (C# thuần, có test);
    /// ở đây chỉ dựng hình: đứng = 1 lưới (cánh xếp), bay = thân + 2 cánh đập. Có bóng đổ nên thấy rõ con chim đang ở trên cao hay sát cỏ.
    /// </summary>
    public sealed class GardenBirds : MonoBehaviour
    {
        private readonly List<BirdBody> _bodies = new List<BirdBody>();
        private BirdFlock _flock;
        private Func<Vector3?> _pet;

        public BirdFlock Flock => _flock;

        public static GardenBirds Create(Transform parent, GardenScenery scenery, Func<Vector3?> pet, int count)
        {
            if (scenery == null || scenery.Terrain == null || scenery.Plan == null || count <= 0) return null;
            var go = new GameObject("Birds");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var g = go.AddComponent<GardenBirds>();
            g._pet = pet;
            // lông mịn: cùng shader cảnh vật nhưng vân bề mặt nhạt hẳn (vân đá / gỗ làm bụng trắng lấm tấm)
            Material feather = BirdBody.Feather();
            g._flock = new BirdFlock(scenery.Terrain, scenery.Plan, count);
            foreach (GardenBird b in g._flock.Birds) g._bodies.Add(new BirdBody(b.Kind, go.transform, feather));
            return g;
        }

        /// <param name="wanted">Số chim nên có lúc này (0 = tối / mưa: bay đi).</param>
        public void Step(float dt, int wanted, bool paused)
        {
            Vector3? pet = _pet != null ? _pet() : null;
            if (!paused) _flock.Step(dt, pet.HasValue ? new System.Numerics.Vector2(pet.Value.x, pet.Value.z) : (System.Numerics.Vector2?)null, wanted);
            if (!paused && _flock.Startled.Count > 0) Sfx.PlayVaried(SoundId.Flutter, 0.32f, 0.12f);
            for (int i = 0; i < _bodies.Count; i++)
            {
                GardenBird b = _flock.Birds[i];
                if (paused || b.State == GardenBird.Mode.Gone) _bodies[i].Hide();
                else _bodies[i].Show(new Vector3(b.Pos.X, b.Pos.Y, b.Pos.Z), b.Heading, b.Pitch, b.Standing, b.Flap, b.Fold);
            }
        }
    }

    /// <summary>Hình 1 con chim nhỏ (vườn + đi dạo dùng chung): đứng = 1 lưới cánh xếp, bay = thân + 2 cánh đập.</summary>
    public sealed class BirdBody
    {
        private readonly Transform _root, _wingL, _wingR;
        private readonly GameObject _stand, _fly;

        public readonly BirdKind Kind;

        public BirdBody(BirdKind kind, Transform parent, Material feather)
        {
            Kind = kind;
            _root = Prim.Group(parent, "Bird_" + kind);
            _stand = Part(BirdGen.Standing(kind), _root, "Stand", feather);
            _fly = Prim.Group(_root, "Fly").gameObject;
            Part(BirdGen.Flying(kind), _fly.transform, "Body", feather);
            _wingR = Wing(kind, 1, _fly.transform, feather);
            _wingL = Wing(kind, -1, _fly.transform, feather);
            _root.gameObject.SetActive(false);
        }

        /// <summary>Lông mịn: cùng shader cảnh vật nhưng vân bề mặt nhạt hẳn (vân đá / gỗ làm bụng trắng lấm tấm).</summary>
        public static Material Feather()
        {
            var m = new Material(SceneryUnity.Mat(SceneryMat.Solid)) { name = "Garden_Birds" };
            m.SetFloat("_Detail", 0.2f);
            m.SetFloat("_DetailScale", 3f);
            m.SetFloat("_Relief", 0.002f);
            return m;
        }

        private static GameObject Part(MeshData mesh, Transform parent, string name, Material mat)
        {
            GameObject go = SceneryUnity.Spawn(mesh, parent, name, ShadowCastingMode.On);
            go.GetComponent<MeshRenderer>().sharedMaterial = mat;
            return go;
        }

        /// <summary>Cánh mở gắn ở vai (side = 1 phải, −1 trái).</summary>
        private static Transform Wing(BirdKind kind, int side, Transform fly, Material mat)
        {
            Transform w = Part(BirdGen.Wing(kind, side), fly, side > 0 ? "WingR" : "WingL", mat).transform;
            w.localPosition = new Vector3(BirdGen.Shoulder.X * side, BirdGen.Shoulder.Y, BirdGen.Shoulder.Z);
            return w;
        }

        public void Hide()
        {
            if (_root.gameObject.activeSelf) _root.gameObject.SetActive(false);
        }

        /// <param name="heading">Hướng đầu, độ chúc đầu, góc cánh: radian (xem <see cref="GardenBird"/>).</param>
        public void Show(Vector3 at, float heading, float pitch, bool standing, float flap, float fold)
        {
            if (!_root.gameObject.activeSelf) _root.gameObject.SetActive(true);
            if (_stand.activeSelf != standing) _stand.SetActive(standing);
            if (_fly.activeSelf == standing) _fly.SetActive(!standing);
            _root.localPosition = at;
            _root.localRotation = Quaternion.Euler(pitch * Mathf.Rad2Deg, heading * Mathf.Rad2Deg, 0f);
            if (standing) return;
            // khép cánh lướt: cánh ngả ra sau, ép sát thân
            float up = flap * Mathf.Rad2Deg, back = fold * 68f;
            _wingR.localRotation = Quaternion.Euler(0f, back, up);
            _wingL.localRotation = Quaternion.Euler(0f, -back, -up);
        }
    }
}
