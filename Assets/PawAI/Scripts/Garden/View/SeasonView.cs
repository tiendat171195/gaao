using System;
using System.Collections.Generic;
using PawAI.Core.Unity;
using PawAI.Garden.Scenery;
using UnityEngine;
using UnityEngine.Rendering;
using Random = UnityEngine.Random;
using Shapes = PawAI.Garden.Scenery.Shapes;

namespace PawAI.Garden.View
{
    /// <summary>Màu mùa + tuyết phủ cho mọi shader cảnh vật (`_PawAISeason`), vườn và đường dạo dùng chung (G112).</summary>
    public static class SeasonSky
    {
        private static readonly int Id = Shader.PropertyToID("_PawAISeason");

        public static void Push(float spring, float snow) => Shader.SetGlobalVector(Id, new Vector4(spring, 0f, 0f, snow));
    }

    /// <summary>Khóm hoa xuân mọc ven lối: gộp thành ô 12 m, chỉ dựng lưới lúc tới mùa xuân lần đầu, hết mùa thì ẩn.</summary>
    public sealed class SpringBlooms : MonoBehaviour
    {
        private const float Cell = 12f;
        private Func<List<SpringSpot>> _spots;
        private bool _built;

        public static SpringBlooms Create(Transform parent, Func<List<SpringSpot>> spots)
        {
            var go = new GameObject("SpringBlooms");
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<SpringBlooms>();
            v._spots = spots;
            return v;
        }

        public void Show(bool on)
        {
            if (on && !_built) Build();
            if (gameObject.activeSelf != on) gameObject.SetActive(on);
        }

        private void Build()
        {
            _built = true;
            var kinds = new MeshData[SpringGen.Variants];
            var cells = new Dictionary<long, MeshData>();
            foreach (SpringSpot s in _spots())
            {
                long key = ((long)Mathf.FloorToInt(s.At.X / Cell) << 32) ^ (uint)Mathf.FloorToInt(s.At.Z / Cell);
                if (!cells.TryGetValue(key, out MeshData m)) cells[key] = m = new MeshData("Spring");
                MeshData one = kinds[s.Variant] ?? (kinds[s.Variant] = SpringGen.Clump(s.Variant));
                m.Append(one, Shapes.Place(s.At, s.Yaw, s.Scale));
            }
            foreach (MeshData m in cells.Values) SceneryUnity.Spawn(m, transform, "Spring", ShadowCastingMode.Off);
        }

        private void OnDestroy()
        {
            foreach (MeshFilter f in GetComponentsInChildren<MeshFilter>(true)) Destroy(f.sharedMesh);
        }
    }

    /// <summary>
    /// Chim én chao lượn quanh chỗ đang nhìn (ngày xuân không mưa tuyết): vỗ cánh vài nhịp rồi xoè cánh lướt, nghiêng mình khi vòng. Hết giờ thì bay vút lên cao rồi khuất.
    /// </summary>
    public sealed class SwallowsView : MonoBehaviour
    {
        private sealed class Bird
        {
            public Transform T, L, R;
            public float Phase, Wide, High, Speed, Yaw;
            public Vector3 Last;
            public bool Flying;
        }

        private readonly List<Bird> _birds = new List<Bird>();
        private Func<Vector3, float> _ground;
        private Vector3 _mid;
        private float _k, _low;
        private bool _set;

        /// <param name="ground">Độ cao mặt đất (thế giới) dưới 1 điểm.</param>
        public static SwallowsView Create(Transform parent, Func<Vector3, float> ground, int max, float size)
        {
            var go = new GameObject("Swallows");
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<SwallowsView>();
            v._ground = ground;
            for (int i = 0; i < max; i++)
            {
                Transform t = SceneryUnity.Spawn(SpringGen.Swallow(), go.transform, "Swallow", ShadowCastingMode.Off).transform;
                var b = new Bird
                {
                    T = t, Phase = i * 2.4f + Random.value, Wide = 3.8f + i * 0.9f, High = 1.7f + i * 0.6f, Speed = 0.95f - i * 0.1f,
                    L = SceneryUnity.Spawn(SpringGen.SwallowWing(-1), t, "L", ShadowCastingMode.Off).transform,
                    R = SceneryUnity.Spawn(SpringGen.SwallowWing(1), t, "R", ShadowCastingMode.Off).transform,
                };
                b.L.localPosition = new Vector3(-0.03f, 0.018f, 0.03f);
                b.R.localPosition = new Vector3(0.03f, 0.018f, 0.03f);
                t.localScale = Vector3.one * size;
                t.gameObject.SetActive(false);
                v._birds.Add(b);
            }
            return v;
        }

        /// <param name="focus">Giữa vùng lượn (thế giới).</param>
        public void Step(float dt, int count, Vector3 focus)
        {
            _k = Mathf.MoveTowards(_k, count > 0 ? 1f : 0f, dt / 3f);
            if (!_set || (focus - _mid).sqrMagnitude > 40f * 40f)
            {
                _mid = focus;
                _low = _ground(focus);
                _set = true;
            }
            float follow = 1f - Mathf.Exp(-dt * 0.9f);
            _mid = Vector3.Lerp(_mid, focus, follow);
            _low = Mathf.Lerp(_low, _ground(_mid), follow);
            for (int i = 0; i < _birds.Count; i++)
            {
                Bird b = _birds[i];
                bool on = _k > 0.01f && i < Mathf.Max(count, _k < 1f ? _birds.Count : 0);
                if (b.T.gameObject.activeSelf != on)
                {
                    b.T.gameObject.SetActive(on);
                    b.Flying = false;
                }
                if (!on) continue;
                float t = Time.time * b.Speed + b.Phase;
                // hình số 8 méo: lúc sà thấp, lúc vút lên
                var p = new Vector3(_mid.x + b.Wide * Mathf.Sin(t) + 1.2f * Mathf.Sin(t * 2.3f), 0f, _mid.z + b.Wide * 0.8f * Mathf.Sin(t * 1.53f + 1f));
                p.y = _low + b.High + 0.8f * Mathf.Sin(t * 1.9f) + (1f - _k) * (1f - _k) * 14f;
                Vector3 v = !b.Flying || dt <= 0f ? new Vector3(Mathf.Cos(t), 0f, Mathf.Cos(t * 1.53f + 1f)) : (p - b.Last) / dt;
                float yaw = Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg, turn = !b.Flying || dt <= 0f ? 0f : Mathf.DeltaAngle(b.Yaw, yaw) / dt;
                float pitch = -Mathf.Atan2(v.y, new Vector2(v.x, v.z).magnitude) * Mathf.Rad2Deg;
                b.Yaw = yaw;
                b.Last = p;
                b.Flying = true;
                b.T.position = p;
                b.T.rotation = Quaternion.Euler(Mathf.Clamp(pitch, -40f, 40f), yaw, Mathf.Clamp(-turn * 0.45f, -55f, 55f));
                float flap = Mathf.Clamp01(Mathf.Sin(Time.time * 1.7f + b.Phase * 3f) * 2f + 0.6f), wing = 8f + flap * 42f * Mathf.Sin(Time.time * 34f + b.Phase);
                b.L.localRotation = Quaternion.Euler(0f, 0f, -wing);
                b.R.localRotation = Quaternion.Euler(0f, 0f, wing);
            }
        }

        private void OnDestroy()
        {
            foreach (MeshFilter f in GetComponentsInChildren<MeshFilter>(true)) Destroy(f.sharedMesh);
        }
    }

    /// <summary>Tuyết rơi (hạt tròn trắng lững lờ, gần thì to) + dấu chân bé in trên tuyết. Vườn và đường dạo dùng chung.</summary>
    public sealed class SnowFx
    {
        private readonly GlowFx _fx;
        private readonly Func<Vector3, float> _ground;
        private float _emit;
        private Vector3 _foot;
        private bool _left, _walked;

        public SnowFx(GlowFx fx, Func<Vector3, float> ground)
        {
            _fx = fx;
            _ground = ground;
        }

        /// <summary>`amount` = tuyết rơi 0..1, `scale` = bớt hạt cho máy yếu.</summary>
        public void Fall(Camera cam, Vector3 wind, float amount, float night, float dt, float scale = 1f)
        {
            if (amount <= 0.01f || cam == null) return;
            Transform ct = cam.transform;
            float hh = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad), hw = hh * cam.aspect, dim = 1f - 0.45f * night;
            _emit += 120f * amount * scale * dt;
            for (int n = 0; _emit >= 1f && n < 40; n++)
            {
                _emit -= 1f;
                float far = Mathf.Lerp(1.6f, 15f, Mathf.Sqrt(Random.value));
                Vector3 p = ct.position + (ct.forward + ct.right * (Random.Range(-1.15f, 1.15f) * hw) + ct.up * (Random.Range(-0.7f, 1.35f) * hh)) * far;
                float down = Random.Range(0.55f, 1.05f), high = p.y - _ground(p);
                if (high < 0.3f) continue;
                Vector2 r = Random.insideUnitCircle * 0.28f;
                var c = new Color(0.97f * dim, 0.98f * dim, 1f * dim, 0.92f);
                _fx.Emit(new Glow
                {
                    Pos = p, Vel = new Vector3(wind.x * 0.5f + r.x, -down, wind.z * 0.5f + r.y), Color = c, EndColor = c, Size = Random.Range(0.024f, 0.05f) * (far > 7f ? 1.5f : 1f), EndSize = 0.02f,
                    Life = Mathf.Min(high / down, 5.5f), FadeIn = 0.12f, Opacity = 0.85f, Shape = GlowShape.Dot, Facing = GlowFacing.Camera,
                });
            }
        }

        /// <summary>Bé đi trên tuyết: cứ vài bước in 1 dấu lõm, giữ ~15 giây rồi mờ. `cover` = tuyết phủ 0..1.</summary>
        public void Steps(Vector3 feet, float cover, float night)
        {
            if (cover < 0.35f)
            {
                _walked = false;
                return;
            }
            Vector3 d = feet - _foot;
            d.y = 0f;
            float far = d.magnitude;
            if (!_walked || far > 2f)
            {
                _foot = feet;
                _walked = true;
                return;
            }
            if (far < 0.19f) return;
            _foot = feet;
            _left = !_left;
            Vector3 way = d / far, side = new Vector3(way.z, 0f, -way.x) * (_left ? -0.065f : 0.065f);
            Vector3 at = feet + side;
            at.y = Mathf.Max(feet.y, _ground(at)) + 0.025f;
            float k = 1f - 0.6f * night;
            _fx.Emit(new Glow
            {
                Pos = at, Color = new Color(0.4f * k, 0.48f * k, 0.66f * k, 0.55f * cover), EndColor = new Color(0.5f * k, 0.56f * k, 0.7f * k, 0f), Size = 0.1f, EndSize = 0.11f, Life = 15f,
                Opacity = 1f, Shape = GlowShape.Dot, Facing = GlowFacing.Ground,
            });
        }

        /// <summary>Tuyết văng lên (chạm tay xuống tuyết, cầu tuyết vỡ).</summary>
        public static void Puff(GlowFx fx, Vector3 at, int count, float speed = 1.4f)
        {
            for (int i = 0; i < count; i++)
            {
                Vector3 d = Random.insideUnitSphere;
                fx.Emit(new Glow
                {
                    Pos = at + d * 0.06f, Vel = new Vector3(d.x * speed * 0.7f, Random.Range(0.4f, 1f) * speed, d.z * speed * 0.7f), Gravity = 3.2f, Drag = 0.8f, Color = new Color(0.97f, 0.98f, 1f, 0.95f),
                    EndColor = new Color(0.95f, 0.97f, 1f, 0f), Size = Random.Range(0.03f, 0.075f), EndSize = 0.03f, Life = Random.Range(0.6f, 1.1f), Opacity = 0.9f, Shape = GlowShape.Dot,
                });
            }
        }
    }
}
