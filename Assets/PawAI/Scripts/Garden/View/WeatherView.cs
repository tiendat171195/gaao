using System;
using System.Collections.Generic;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using UnityEngine;
using NVec2 = System.Numerics.Vector2;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Thời tiết trong vườn (Phase 13.3). View chỉ vẽ hình và phát tiếng; luật nằm ở <see cref="WeatherService"/> (C# thuần).
    ///  * Mưa: vệt mưa rơi xiên khắp khung hình, nước bắn thành vòng trên đất và mặt hồ, tiếng mưa rào rào.
    ///    Mưa phùn thưa và nhẹ hạt, mưa rào dày và nặng hạt. Tất cả hạt vẽ chung 1 lần (GlowFx).
    ///  * Vũng nước trên bãi cỏ / lối đi loang to dần khi mưa, khô dần sau khi tạnh (theo <see cref="WeatherService.Wetness"/>).
    ///  * Tạnh mưa ban ngày: cầu vồng 7 màu vắt ngang phía trên vườn, có vài đốm lấp lánh, hiện dần rồi nhạt dần.
    ///    Camera vườn nhìn chếch xuống đất, không thấy bầu trời, nên cầu vồng treo trước camera
    ///    (cầu vồng thật cũng đi theo người nhìn).
    ///  * Vào màn đấu / săn quái (Paused, dùng chung camera): tắt hết.
    /// </summary>
    public sealed class WeatherView : MonoBehaviour
    {
        /// <summary>Chỗ đọng vũng nước (bãi cỏ trống, lối đi; tránh ụ kho báu, khu chức năng).</summary>
        private static readonly Vector2[] PuddleSpots =
        {
            new Vector2(-1.5f, -4.5f), new Vector2(3.6f, -8.8f), new Vector2(7.8f, -6.0f),   // Phase 21: tránh dốc sân sau + gốc bạch dương
            new Vector2(-2.4f, 3.2f), new Vector2(4.3f, 4.2f), new Vector2(-5.4f, -8.8f),
        };

        /// <summary>7 màu cầu vồng từ ngoài vào trong.</summary>
        private static readonly Color[] Bands =
        {
            new Color(1f, 0.25f, 0.25f), new Color(1f, 0.58f, 0.2f), new Color(1f, 0.92f, 0.3f), new Color(0.35f, 0.9f, 0.4f),
            new Color(0.3f, 0.62f, 1f), new Color(0.38f, 0.36f, 0.95f), new Color(0.68f, 0.38f, 0.95f),
        };

        private const int BowSegments = 28;

        private WeatherService _weather;
        private Func<float> _night;
        private Camera _cam;
        private GlowFx _fx;
        private WeatherNow _now;
        private float _sampleIn, _rain, _bow, _wet, _wetGoal, _emit, _splash, _twinkleIn;
        private bool _paused, _ready, _soundOn;
        private readonly List<Transform> _puddles = new List<Transform>();
        private readonly List<float> _puddleSize = new List<float>();

        /// <summary>Trời đang hiện (lấy mẫu mỗi nửa giây).</summary>
        public WeatherNow Now => _now;

        /// <summary>Độ mưa đang hiện 0..1 (đã chuyển mượt).</summary>
        public float Rain => _rain;

        /// <summary>Độ ướt đang hiện 0..1 (vũng nước, đất ướt; khô dần sau mưa).</summary>
        public float Wet => _wet;

        /// <summary>Vào màn đấu / săn quái: tắt mưa, cầu vồng, tiếng mưa. Ra lại thì trời đúng như hiện tại ngay.</summary>
        public bool Paused
        {
            get => _paused;
            set
            {
                if (_paused == value) return;
                _paused = value;
                if (_fx != null) _fx.Clear();
                if (value)
                {
                    SetRainSound(false, 0f);
                    _rain = 0f;
                    _bow = 0f;
                }
                else Snap();
            }
        }

        /// <summary>`night` = độ tối của vườn 0..1 (ban đêm vệt mưa tối bớt cho khỏi sáng chói).</summary>
        public static WeatherView Create(Transform parent, WeatherService weather, Func<float> night)
        {
            var go = new GameObject("Weather");
            go.transform.SetParent(parent, false);
            var v = go.AddComponent<WeatherView>();
            v.Init(weather, night);
            return v;
        }

        private void Init(WeatherService weather, Func<float> night)
        {
            _weather = weather ?? throw new ArgumentNullException(nameof(weather));
            _night = night;
            _fx = GlowFx.Create(transform, 900);
            BuildPuddles();
            _ready = true;
            Snap();
        }

        /// <summary>Vào vườn: đang mưa thì mưa ngay, vũng nước đúng cỡ ngay (không chờ loang dần).</summary>
        private void Snap()
        {
            if (!_ready) return;
            Sample();
            _rain = _now.Raining ? Mathf.Max(0.2f, _now.Rain01) : 0f;
            _bow = _now.Rainbow ? 1f : 0f;
            _wet = _wetGoal;
            UpdatePuddles();
        }

        private void Sample()
        {
            _now = _weather.Now;
            _wetGoal = _weather.WetnessNow;
            _sampleIn = 0.5f;
        }

        private void Update()
        {
            if (!_ready) return;
            float dt = Time.deltaTime;
            if ((_sampleIn -= dt) <= 0f) Sample();
            float rainGoal = !_paused && _now.Raining ? Mathf.Max(0.2f, _now.Rain01) : 0f;
            _rain = Mathf.MoveTowards(_rain, rainGoal, dt / 3f);   // nặng hạt / ngớt dần trong vài giây
            _bow = Mathf.MoveTowards(_bow, !_paused && _now.Rainbow ? 1f : 0f, dt / 4f);
            _wet = Mathf.MoveTowards(_wet, _wetGoal, dt / 25f);    // vũng nước loang / khô dần
            UpdatePuddles();
            if (_paused) return;
            SetRainSound(_rain > 0.01f, 0.12f + 0.33f * _rain);
            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;
            if (_rain > 0.01f) EmitRain(dt);
            if (_bow > 0.01f) DrawRainbow(dt);
        }

        private void SetRainSound(bool on, float volume)
        {
            if (!on && !_soundOn) return;
            _soundOn = on;
            Sfx.Loop(LoopId.Rain, on, volume);
        }

        private void OnDisable() => SetRainSound(false, 0f);

        // ------------------------------------------------------------------ mưa

        private void EmitRain(float dt)
        {
            bool heavy = _now.Day == WeatherKind.Showers;
            float night = _night != null ? Mathf.Clamp01(_night()) : 0f;
            float k = 1f - 0.6f * night;
            var streak = new Color(0.78f * k, 0.84f * k, 0.95f * k, heavy ? 0.6f : 0.45f);
            Transform ct = _cam.transform;
            Vector3 eye = ct.position;
            float speed = heavy ? 10f : 6.5f;
            var fall = new Vector3(heavy ? 1.3f : 0.8f, -speed, heavy ? 0.45f : 0.3f);   // gió thổi xiên

            _emit += (heavy ? 420f : 170f) * _rain * dt;
            for (int n = 0; _emit >= 1f && n < 60; n++)
            {
                _emit -= 1f;
                Vector3 ray = ViewRay(UnityEngine.Random.value, UnityEngine.Random.value);
                float reach = ray.y < -0.01f ? -eye.y / ray.y * 0.97f : 18f;   // không sinh dưới mặt đất
                float d = UnityEngine.Random.Range(2.5f, Mathf.Clamp(reach, 2.6f, 18f));
                Vector3 p = eye + ray * d;
                float floor = Mathf.Max(GardenGround.Height(p), GardenGround.InPond(p) ? GardenGround.WaterLevel : -100f);
                if (p.y < floor + 0.25f) continue;
                float life = Mathf.Clamp((p.y - floor) / speed, 0.08f, 0.65f);   // chạm đất / mặt nước thì tắt
                _fx.Emit(new Glow
                {
                    Pos = p,
                    Vel = fall * UnityEngine.Random.Range(0.9f, 1.1f),
                    Color = streak,
                    EndColor = streak,
                    Size = heavy ? 0.022f : 0.015f,
                    EndSize = heavy ? 0.022f : 0.015f,
                    Life = life,
                    Stretch = heavy ? 22f : 14f,
                    FadeIn = 0.12f,
                    Opacity = 0.25f,
                    Shape = GlowShape.Streak,
                    Facing = GlowFacing.Velocity,
                });
            }

            // nước bắn: vòng nhỏ loang trên đất / vũng nước / mặt hồ
            var ring = new Color(0.72f * k, 0.8f * k, 0.92f * k, heavy ? 0.55f : 0.4f);
            _splash += (heavy ? 48f : 15f) * _rain * dt;
            for (int n = 0; _splash >= 1f && n < 12; n++)
            {
                _splash -= 1f;
                Vector3 ray = ViewRay(UnityEngine.Random.value, UnityEngine.Random.Range(0f, 0.95f));
                if (ray.y > -0.05f) continue;
                Vector3 g = eye + ray * (-(eye.y - GardenGround.Height(eye)) / ray.y);
                // Phase 21: vòng nước bắn nằm trên mặt đất thật / mặt hồ
                g.y = (GardenGround.InPond(g) ? GardenGround.WaterLevel : GardenGround.Height(g)) + 0.03f;
                _fx.Emit(new Glow
                {
                    Pos = g,
                    Color = ring,
                    EndColor = new Color(ring.r, ring.g, ring.b, 0f),
                    Size = 0.04f,
                    EndSize = heavy ? 0.3f : 0.2f,
                    Life = UnityEngine.Random.Range(0.3f, 0.45f),
                    Opacity = 0.2f,
                    Shape = GlowShape.Ring,
                    Facing = GlowFacing.Ground,
                });
            }
        }

        /// <summary>Hướng (thế giới) của tia nhìn qua điểm (u, v) ∈ [0, 1]² trên màn hình.</summary>
        private Vector3 ViewRay(float u, float v)
        {
            Transform ct = _cam.transform;
            float hh = Mathf.Tan(_cam.fieldOfView * 0.5f * Mathf.Deg2Rad), hw = hh * _cam.aspect;
            Vector3 r = ct.forward + ct.right * ((u * 2f - 1f) * hw) + ct.up * ((v * 2f - 1f) * hh);
            return r.normalized;
        }

        // ------------------------------------------------------------------ cầu vồng

        private void DrawRainbow(float dt)
        {
            Transform ct = _cam.transform;
            const float dist = 7f;   // trước mặt đất ở mọi góc camera vườn: không bị đất che
            float hh = dist * Mathf.Tan(_cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
            Vector3 center = ct.position + ct.forward * dist + ct.up * (0.12f * hh);
            float radius = 0.5f * hh, band = 0.02f * hh;
            float fade = _bow * _bow * (3f - 2f * _bow);
            float alpha = 0.3f * fade;
            for (int b = 0; b < Bands.Length; b++)
            {
                float r = radius - b * band;
                for (int i = 0; i < BowSegments; i++)
                {
                    float t0 = i / (float)BowSegments, t1 = (i + 1) / (float)BowSegments, tm = (t0 + t1) * 0.5f;
                    Vector3 p0 = Arc(center, ct, r, t0), p1 = Arc(center, ct, r, t1);
                    float ends = Mathf.Clamp01(Mathf.Min(tm, 1f - tm) / 0.2f);   // 2 chân cầu vồng tan vào sương
                    Color c = Bands[b];
                    c.a = alpha * ends * ends;
                    if (c.a <= 0.003f) continue;
                    _fx.Draw(new Glow
                    {
                        Pos = (p0 + p1) * 0.5f,
                        Axis = (p1 - p0) * 1.143f,   // gối lên nhau đúng phần thon 2 đầu: dải liền, không thành hạt
                        Size = band * 3f,
                        Color = c,
                        Opacity = 0.08f,
                        Shape = GlowShape.Streak,
                        Facing = GlowFacing.Axis,
                    });
                }
            }
            if ((_twinkleIn -= dt) > 0f || fade < 0.6f) return;
            _twinkleIn = UnityEngine.Random.Range(0.25f, 0.6f);
            float at = UnityEngine.Random.Range(0.2f, 0.8f);
            Vector3 spot = Arc(center, ct, radius - band * UnityEngine.Random.Range(0f, Bands.Length - 1f), at);
            _fx.Twinkle(spot, new Color(1f, 1f, 1f, 0.7f * fade), band * 4f, 0.6f, 60f);
        }

        /// <summary>Điểm trên cung tròn mặt quay về camera: t = 0 chân phải, 0,5 đỉnh, 1 chân trái.</summary>
        private static Vector3 Arc(Vector3 center, Transform ct, float r, float t)
        {
            float a = Mathf.PI * t;
            return center + (ct.right * Mathf.Cos(a) + ct.up * Mathf.Sin(a)) * r;
        }

        /// <summary>Đỉnh cầu vồng (thế giới): bé ngước nhìn lên đây.</summary>
        public Vector3 RainbowTop
        {
            get
            {
                Camera cam = _cam != null ? _cam : Camera.main;
                if (cam == null) return transform.position + Vector3.up * 4f;
                Transform ct = cam.transform;
                float hh = 7f * Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
                return ct.position + ct.forward * 7f + ct.up * (0.62f * hh);
            }
        }

        // ------------------------------------------------------------------ vũng nước

        private void BuildPuddles()
        {
            Transform root = Prim.Group(transform, "Puddles");
            var rng = new System.Random(77);
            Color water = Prim.Hex("#5B7A8C"), deep = Prim.Hex("#4C6B7E");
            foreach (Vector2 s in PuddleSpots)
            {
                Transform t = Prim.Group(root, "Puddle", GardenGround.Snap(new Vector3(s.x, 0f, s.y), 0.012f));
                // 2-3 hình bầu dục chồng lên nhau: mép vũng nước không tròn vo
                Prim.Make(PrimitiveType.Cylinder, t, Vector3.zero, new Vector3(1f, 0.004f, 0.78f), water, smoothness: 0.94f);
                Prim.Make(PrimitiveType.Cylinder, t, new Vector3(0.36f, 0.0005f, 0.2f), new Vector3(0.62f, 0.004f, 0.5f), water, smoothness: 0.94f);
                if (rng.NextDouble() < 0.6)
                    Prim.Make(PrimitiveType.Cylinder, t, new Vector3(-0.3f, 0.001f, -0.18f), new Vector3(0.5f, 0.004f, 0.42f), deep, smoothness: 0.95f);
                t.localRotation = Quaternion.Euler(0f, (float)rng.NextDouble() * 180f, 0f);
                t.gameObject.SetActive(false);
                _puddles.Add(t);
                _puddleSize.Add(0.75f + (float)rng.NextDouble() * 0.6f);
            }
        }

        private void UpdatePuddles()
        {
            float w = Mathf.Clamp01(_wet);
            for (int i = 0; i < _puddles.Count; i++)
            {
                // vũng to đọng trước, vũng nhỏ khô trước
                float own = Mathf.Clamp01((w - 0.08f * i) / (1f - 0.08f * i));
                float s = own * own * (3f - 2f * own) * _puddleSize[i];
                Transform t = _puddles[i];
                bool show = s > 0.02f;
                if (t.gameObject.activeSelf != show) t.gameObject.SetActive(show);
                if (show) t.localScale = new Vector3(s, 1f, s);
            }
        }

        /// <summary>Có vũng nước gần điểm này không (bé lội qua thì tóe nước, bước chân lép nhép).</summary>
        public bool PuddleAt(NVec2 ground, float margin = 0.2f)
        {
            for (int i = 0; i < _puddles.Count; i++)
            {
                Transform t = _puddles[i];
                if (!t.gameObject.activeSelf) continue;
                float r = t.localScale.x * 0.5f + margin;
                Vector3 p = t.position;
                float dx = p.x - ground.X, dz = p.z - ground.Y;
                if (dx * dx + dz * dz <= r * r) return true;
            }
            return false;
        }

        /// <summary>Bé lội qua vũng: nước tóe lên quanh chân.</summary>
        public void Splash(Vector3 at)
        {
            if (_fx == null || _paused) return;
            var c = new Color(0.75f, 0.84f, 0.95f, 0.7f);
            _fx.Ring(GardenGround.Snap(at, 0.04f), c, 0.05f, 0.45f, 0.45f, ground: true);
            _fx.Burst(at + Vector3.up * 0.06f, c, 6, 1.6f, 0.05f, 0.35f, gravity: 6f, drag: 1f, opacity: 0.3f);
        }
    }
}
