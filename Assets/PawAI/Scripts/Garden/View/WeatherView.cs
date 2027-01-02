using System;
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
    ///  * Tạnh mưa ban ngày: cầu vồng 7 màu bắc qua bờ sau ao sen, có vài đốm lấp lánh, hiện dần rồi nhạt dần. Đứng yên 1 chỗ 1 cỡ trong vườn,
    ///    zoom / xoay máy quay không làm nó đổi (<see cref="GardenRainbow"/>).
    ///  * Vào màn đấu / săn quái (Paused, dùng chung camera): tắt hết.
    /// </summary>
    public sealed class WeatherView : MonoBehaviour
    {
        private WeatherService _weather;
        private Func<float> _night;
        private Camera _cam;
        private GlowFx _fx;
        private WeatherNow _now;
        private float _sampleIn, _rain, _bow, _wet, _wetGoal, _emit, _splash;
        private bool _paused, _ready, _soundOn;
        private readonly GardenRainbow _rainbow = new GardenRainbow();
        private GardenPuddles _puddles;

        /// <summary>Trời đang hiện (lấy mẫu mỗi nửa giây).</summary>
        public WeatherNow Now => _now;

        /// <summary>Mùa máy chủ định (G112).</summary>
        public PawAI.Core.YearSeason? SeasonNow => _weather?.SeasonNow;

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
            _puddles = GardenPuddles.Create(transform);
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
            _puddles.Step(_wet);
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
            _puddles.Step(_wet);
            if (_paused) return;
            SetRainSound(_rain > 0.01f, 0.12f + 0.33f * _rain);
            if (_cam == null) _cam = Camera.main;
            if (_cam == null) return;
            if (_rain > 0.01f) EmitRain(dt);
            if (_bow > 0.01f) _rainbow.Draw(_fx, _bow, _cam.transform.position, dt);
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

        /// <summary>Đỉnh cầu vồng (thế giới): bé ngước nhìn lên đây.</summary>
        public Vector3 RainbowTop => _rainbow.Top;

        // ------------------------------------------------------------------ vũng nước

        /// <summary>Có vũng nước gần điểm này không (bé lội qua thì tóe nước, bước chân lép nhép).</summary>
        public bool PuddleAt(NVec2 ground, float margin = 0.2f) => _puddles != null && _puddles.At(ground, margin);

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
