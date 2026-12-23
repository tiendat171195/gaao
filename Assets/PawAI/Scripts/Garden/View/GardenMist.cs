using System.Collections.Generic;
using PawAI.Garden.Scenery;
using UnityEngine;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Khói bếp + sương sớm (23/12, vườn yên bình hơn): sáng, trưa, chiều nhà gỗ lên bếp, khói mỏng bay lên từ ống khói rồi xuôi theo gió;
    /// tờ mờ sáng mặt hồ phủ mấy lớp sương trôi chậm, nắng lên thì tan. Giờ giấc = <see cref="Atmosphere.ChimneySmoke"/> / <see cref="Atmosphere.PondMist"/>.
    /// Cả khói lẫn sương 1 lô vẽ, tối đa ~20 tấm.
    /// </summary>
    public sealed class GardenMist : MonoBehaviour
    {
        private const int MaxPuffs = 16;
        private const float PuffLife = 9f;

        private sealed class Puff
        {
            public Vector3 Pos;
            public float Age, Seed, Size;
        }

        private readonly List<Puff> _puffs = new List<Puff>();
        private GardenScenery _scenery;
        private QuadBatch _mesh;
        private Vector3? _chimney;
        private float _nextPuff, _smoke, _mist;
        private bool _started;
        private int _count;

        public static GardenMist Create(Transform parent, GardenScenery scenery)
        {
            if (scenery == null || scenery.Terrain == null) return null;
            Shader shader = Shader.Find("PawAI/Mist");
            if (shader == null || !shader.isSupported) return null;
            var mat = new Material(shader) { name = "Garden_Mist" };
            mat.SetTexture("_NoiseTex", SceneryUnity.WaterNoise);
            var go = new GameObject("Mist");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var m = go.AddComponent<GardenMist>();
            m._scenery = scenery;
            Vector3? top = scenery.House != null ? scenery.HouseAnchor("Anchor_Chimney") : null;
            if (top.HasValue) m._chimney = scenery.House.TransformPoint(top.Value);
            m._mesh = QuadBatch.Create(go.transform, "MistMesh", mat, MaxPuffs + 4);
            return m;
        }

        public void Step(float dt, float hour, float rain, float wind, bool paused)
        {
            if (_mesh == null) return;
            float k = _started ? 1f - Mathf.Exp(-dt / 5f) : 1f;
            _smoke = Mathf.Lerp(_smoke, Atmosphere.ChimneySmoke(hour, rain), k);
            _mist = Mathf.Lerp(_mist, Atmosphere.PondMist(hour, rain, wind), k);
            if (!_started)   // vào vườn đúng giờ bếp: khói đã bay sẵn
            {
                _started = true;
                for (int i = 0; i < 90; i++) StepPuffs(0.1f, wind);
            }
            StepPuffs(dt, wind);
            Camera cam = Camera.main;
            bool show = !paused && cam != null && (_mist > 0.01f || _puffs.Count > 0);
            _mesh.Visible = show;
            if (!show) return;
            _mesh.Begin();
            if (_mist > 0.01f) DrawMist();
            DrawPuffs(cam.transform);
            _mesh.End();
        }

        private void StepPuffs(float dt, float wind)
        {
            for (int i = _puffs.Count - 1; i >= 0; i--)
            {
                Puff p = _puffs[i];
                p.Age += dt;
                if (p.Age >= PuffLife) { _puffs.RemoveAt(i); continue; }
                float t = p.Age / PuffLife;
                // mới ra khỏi ống: bốc thẳng, lên cao thì chậm dần và ngả theo gió
                Vector3 v = _scenery.WindDirection * ((0.05f + 0.55f * wind) * Mathf.Min(1f, 0.25f + t * 1.6f));
                v.y = Mathf.Lerp(0.42f, 0.13f, t);
                v.x += Mathf.Sin(p.Age * 1.1f + p.Seed * 20f) * 0.05f;
                v.z += Mathf.Cos(p.Age * 0.9f + p.Seed * 13f) * 0.04f;
                p.Pos += v * dt;
            }
            if (!_chimney.HasValue || _smoke < 0.03f) return;
            _nextPuff -= dt;
            if (_nextPuff > 0f || _puffs.Count >= MaxPuffs) return;
            _nextPuff = PuffLife / MaxPuffs * Mathf.Lerp(2.2f, 1.05f, _smoke);
            float seed = Mathf.Repeat(_count++ * 0.618f, 1f);
            _puffs.Add(new Puff { Pos = _chimney.Value + new Vector3(0f, 0.05f, 0f), Seed = seed, Size = 0.85f + 0.3f * Mathf.Repeat(seed * 7f, 1f) });
        }

        private void DrawPuffs(Transform cam)
        {
            foreach (Puff p in _puffs)
            {
                float t = p.Age / PuffLife, half = Mathf.Lerp(0.13f, 0.85f, Mathf.Pow(t, 0.8f)) * p.Size;
                float a = Mathf.Clamp01(p.Age / 0.7f) * Mathf.Pow(1f - t, 1.4f) * 0.62f * Mathf.Lerp(0.55f, 1f, _smoke);
                float roll = p.Seed * 6.283f + p.Age * (p.Seed - 0.5f) * 0.25f;
                Vector3 r = (cam.right * Mathf.Cos(roll) + cam.up * Mathf.Sin(roll)) * half, u = (cam.up * Mathf.Cos(roll) - cam.right * Mathf.Sin(roll)) * half;
                _mesh.Add(p.Pos - r - u, p.Pos + r - u, p.Pos + r + u, p.Pos - r + u, new Rect(0f, 0f, 1f, 1f), new Color(0.93f, 0.94f, 0.97f, a), new Vector3(p.Seed, 0f, 0f));
            }
        }

        private void DrawMist()
        {
            var c = new Vector3(_scenery.Terrain.Pond.Center.X, _scenery.Terrain.WaterLevel, _scenery.Terrain.Pond.Center.Y);
            float r0 = _scenery.Terrain.Pond.Radius0;
            // lớp thấp ôm trong lòng hồ (không cắt vào bờ), lớp cao loang rộng và mỏng hơn
            for (int i = 0; i < 3; i++)
            {
                float half = r0 * (1.02f + 0.3f * i), y = 0.12f + 0.26f * i, a = _mist * (0.27f - 0.07f * i);
                Vector3 m = c + new Vector3(0f, y, 0f), x = new Vector3(half, 0f, 0f), z = new Vector3(0f, 0f, half);
                _mesh.Add(m - x - z, m + x - z, m + x + z, m - x + z, new Rect(0f, 0f, 1f, 1f), new Color(0.96f, 0.98f, 1f, a), new Vector3(i * 0.37f, 1f, 0f));
            }
        }
    }
}
