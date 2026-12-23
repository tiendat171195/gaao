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
        private sealed class Body
        {
            public Transform Root, WingL, WingR;
            public GameObject Stand, Fly;
        }

        private readonly List<Body> _bodies = new List<Body>();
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
            Material feather = Feather;
            g._flock = new BirdFlock(scenery.Terrain, scenery.Plan, count);
            foreach (GardenBird b in g._flock.Birds)
            {
                var body = new Body { Root = Prim.Group(go.transform, "Bird_" + b.Kind) };
                body.Stand = Part(BirdGen.Standing(b.Kind), body.Root, "Stand", feather);
                body.Fly = Prim.Group(body.Root, "Fly").gameObject;
                Part(BirdGen.Flying(b.Kind), body.Fly.transform, "Body", feather);
                body.WingR = Wing(b.Kind, 1, body.Fly.transform, feather);
                body.WingL = Wing(b.Kind, -1, body.Fly.transform, feather);
                body.Root.gameObject.SetActive(false);
                g._bodies.Add(body);
            }
            return g;
        }

        private static Material Feather
        {
            get
            {
                var m = new Material(SceneryUnity.Mat(SceneryMat.Solid)) { name = "Garden_Birds" };
                m.SetFloat("_Detail", 0.2f);
                m.SetFloat("_DetailScale", 3f);
                m.SetFloat("_Relief", 0.002f);
                return m;
            }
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

        /// <param name="wanted">Số chim nên có lúc này (0 = tối / mưa: bay đi).</param>
        public void Step(float dt, int wanted, bool paused)
        {
            Vector3? pet = _pet != null ? _pet() : null;
            if (!paused) _flock.Step(dt, pet.HasValue ? new System.Numerics.Vector2(pet.Value.x, pet.Value.z) : (System.Numerics.Vector2?)null, wanted);
            if (!paused && _flock.Startled.Count > 0) Sfx.PlayVaried(SoundId.Flutter, 0.32f, 0.12f);
            for (int i = 0; i < _bodies.Count; i++)
            {
                GardenBird b = _flock.Birds[i];
                Body o = _bodies[i];
                bool show = !paused && b.State != GardenBird.Mode.Gone;
                if (o.Root.gameObject.activeSelf != show) o.Root.gameObject.SetActive(show);
                if (!show) continue;
                bool standing = b.Standing;
                if (o.Stand.activeSelf != standing) o.Stand.SetActive(standing);
                if (o.Fly.activeSelf == standing) o.Fly.SetActive(!standing);
                o.Root.localPosition = new Vector3(b.Pos.X, b.Pos.Y, b.Pos.Z);
                o.Root.localRotation = Quaternion.Euler(b.Pitch * Mathf.Rad2Deg, b.Heading * Mathf.Rad2Deg, 0f);
                if (standing) continue;
                // khép cánh lướt: cánh ngả ra sau, ép sát thân
                float up = b.Flap * Mathf.Rad2Deg, back = b.Fold * 68f;
                o.WingR.localRotation = Quaternion.Euler(0f, back, up);
                o.WingL.localRotation = Quaternion.Euler(0f, -back, -up);
            }
        }
    }
}
