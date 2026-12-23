using System.Collections.Generic;
using PawAI.Core.Unity;
using PawAI.Garden.Scenery;
using UnityEngine;
using UnityEngine.Rendering;
using NVec2 = System.Numerics.Vector2;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Vũng nước mưa đọng trên lối đất: loang to dần khi mưa, khô dần sau khi tạnh. Tách khỏi <see cref="WeatherView"/> 23/12:
    /// bản cũ là 2–3 đĩa dẹt chồng lên nhau nằm trên cỏ, mép cắt gọn; giờ là lưới <see cref="TrinketGen.Puddle"/> mép tan dần nằm trong lòng lối mòn
    /// (<see cref="TrinketGen.PuddleSpots"/>), soi trời, có vòng giọt mưa, đá lát nhô lên khỏi mặt nước.
    /// </summary>
    public sealed class GardenPuddles : MonoBehaviour
    {
        private readonly List<Transform> _all = new List<Transform>();
        private readonly List<float> _size = new List<float>();

        public static GardenPuddles Create(Transform parent)
        {
            var go = new GameObject("Puddles");
            go.transform.SetParent(parent, false);
            var p = go.AddComponent<GardenPuddles>();
            if (GardenGround.Terrain == null) return p;
            int seed = 401;
            foreach (System.Numerics.Vector4 s in TrinketGen.PuddleSpots(GardenGround.Terrain))
            {
                Transform t = Prim.Group(go.transform, "Puddle", GardenGround.Snap(new Vector3(s.X, 0f, s.Y), 0.016f));
                GameObject water = SceneryUnity.Spawn(TrinketGen.Puddle(seed++), t, "Water", ShadowCastingMode.Off);
                if (water != null) water.GetComponent<MeshRenderer>().sharedMaterial = SceneryUnity.PuddleMat;
                t.localRotation = Quaternion.Euler(0f, s.Z, 0f);
                t.gameObject.SetActive(false);
                p._all.Add(t);
                p._size.Add(s.W);
            }
            return p;
        }

        /// <summary>Cỡ vũng theo độ ướt 0..1: vũng to đọng trước, vũng nhỏ khô trước.</summary>
        public void Step(float wet)
        {
            float w = Mathf.Clamp01(wet);
            for (int i = 0; i < _all.Count; i++)
            {
                float own = Mathf.Clamp01((w - 0.08f * i) / (1f - 0.08f * i));
                float s = own * own * (3f - 2f * own) * _size[i];
                Transform t = _all[i];
                bool show = s > 0.02f;
                if (t.gameObject.activeSelf != show) t.gameObject.SetActive(show);
                if (show) t.localScale = new Vector3(s, 1f, s);
            }
        }

        /// <summary>Có vũng nước gần điểm này không (bé lội qua thì tóe nước, bước chân lép nhép).</summary>
        public bool At(NVec2 ground, float margin)
        {
            foreach (Transform t in _all)
            {
                if (!t.gameObject.activeSelf) continue;
                float r = t.localScale.x * 0.5f + margin;
                Vector3 p = t.position;
                float dx = p.x - ground.X, dz = p.z - ground.Y;
                if (dx * dx + dz * dz <= r * r) return true;
            }
            return false;
        }
    }
}
