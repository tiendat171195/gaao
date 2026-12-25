using System.Collections.Generic;
using PawAI.Core.Unity;
using UnityEngine;
using Random = UnityEngine.Random;

namespace PawAI.Battle.View
{
    /// <summary>
    /// Giáp thép trên thân (hệ Thép): các tấm thép bóng ôm quanh người thú, bật ra khi đỡ / có giáp / bổ búa,
    /// thu lại khi hết. Gắn vào thân thú nên nhún / lao theo thú.
    /// </summary>
    public sealed class ArmorPlates : MonoBehaviour
    {
        // hướng các tấm (trong khung thân, z âm = phía camera): 1 vòng 6 tấm + 1 tấm giữa ngực + 2 tấm trên lưng
        private static readonly Vector3[] Dirs =
        {
            new Vector3(0f, 0.15f, -1f), new Vector3(0.75f, 0.2f, -0.65f), new Vector3(-0.75f, 0.2f, -0.65f),
            new Vector3(0.45f, 0.75f, -0.5f), new Vector3(-0.45f, 0.75f, -0.5f), new Vector3(0.7f, -0.45f, -0.55f),
            new Vector3(-0.7f, -0.45f, -0.55f), new Vector3(0.35f, 0.95f, 0.15f), new Vector3(-0.35f, 0.95f, 0.15f),
        };

        private readonly List<Transform> _plates = new List<Transform>();
        private float _target, _shown, _pop;
        private Color _plateColor = new Color(0.72f, 0.78f, 0.86f), _rimColor = new Color(0.45f, 0.5f, 0.6f);
        private float _metal = 0.9f, _smooth = 0.85f;

        /// <summary>0 = không có giáp, 1 = giáp đủ.</summary>
        public float Shown => _shown;

        /// <summary>Gắn vào 1 thân bất kỳ (bé đi săn): tâm giáp cao `height` m so với gốc thân.</summary>
        public static ArmorPlates Attach(Transform body, float height)
        {
            Transform root = Prim.Group(body, "ArmorPlates", new Vector3(0f, height, 0f));
            var a = root.gameObject.AddComponent<ArmorPlates>();
            a.Build();
            return a;
        }

        private void Build()
        {
            Material steel = MaterialFactory.Lit(_plateColor, _smooth, _metal);
            Material rim = MaterialFactory.Lit(_rimColor, 0.7f, _metal);
            foreach (Vector3 d in Dirs)
            {
                Vector3 n = d.normalized;
                Transform plate = Prim.Group(transform, "Plate", n * 0.38f);
                plate.localRotation = Quaternion.LookRotation(n);
                Plate(plate, new Vector3(0.22f, 0.18f, 0.035f), steel, 0f);
                Plate(plate, new Vector3(0.25f, 0.06f, 0.03f), rim, -0.006f);   // gờ thép ngang
                plate.localScale = Vector3.zero;
                _plates.Add(plate);
            }
        }

        private static void Plate(Transform parent, Vector3 size, Material m, float z)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(0f, 0f, z);
            go.transform.localScale = size;
            go.GetComponent<Renderer>().sharedMaterial = m;
        }

        public void SetTarget(float v) => _target = Mathf.Clamp01(v);

        /// <summary>Vừa có giáp: các tấm nảy to lên 1 nhịp.</summary>
        public void Pop() => _pop = 1f;

        public Vector3 RandomPlate() => _plates.Count > 0 ? _plates[Random.Range(0, _plates.Count)].position : transform.position;

        public Vector3 PlateAt(int i) => _plates.Count > 0 ? _plates[((i % _plates.Count) + _plates.Count) % _plates.Count].position : transform.position;

        private void Update()
        {
            float dt = Time.deltaTime;
            _shown = Mathf.MoveTowards(_shown, _target, dt * (_target > _shown ? 7f : 3f));
            _pop = Mathf.MoveTowards(_pop, 0f, dt * 4f);
            for (int i = 0; i < _plates.Count; i++)
            {
                float k = Mathf.Clamp01(_shown * 1.4f - i * 0.045f);   // các tấm mọc lần lượt
                float s = k <= 0f ? 0f : (k < 1f ? Mathf.Sin(k * Mathf.PI * 0.6f) / 0.81f : 1f) * (1f + 0.18f * _pop);
                _plates[i].localScale = Vector3.one * s;
                _plates[i].localPosition = Dirs[i].normalized * (0.38f + 0.05f * (1f - k));
            }
        }
    }
}
