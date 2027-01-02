using System;
using System.Collections.Generic;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Garden;
using PawAI.Garden.Scenery;
using PawAI.Garden.View;
using UnityEngine;
using NVec2 = System.Numerics.Vector2;
using NVec3 = System.Numerics.Vector3;
using Random = UnityEngine.Random;

namespace PawAI.Walk.View
{
    /// <summary>
    /// Trời của chuyến đi dạo (mốc 4): đúng giờ và đúng thời tiết của vườn (<see cref="DayCycle"/> + <see cref="WeatherService"/>).
    ///  * Sáng sớm: nắng hồng xiên, sương mù mỏng phủ xa. Trưa: nắng trắng ấm, bụi nắng lơ lửng. Chiều: vàng cam, bóng dài.
    ///  * Tối: ánh trăng xanh, trăng + sao trên trời, đèn lồng dọc đường toả quầng ấm, đom đóm quanh bé, dế kêu thay chim.
    ///  * Mưa: hạt mưa quanh camera, vòng nước loang trên đất / mặt suối, đất cỏ sẫm ướt, gió mạnh hơn, tiếng mưa.
    ///  * Tiếng suối to dần khi bé tới gần nước, tiếng bước chân nhẹ (qua cầu / đá thì rõ hơn).
    /// Ánh sáng chuyển mượt (DEV ép giờ cũng không giật). Về vườn thì trả đèn mặt trời + ánh sáng môi trường như cũ.
    /// Toạ độ "local" = trong cảnh đi dạo (con của màn đi dạo); GlowFx dùng toạ độ thế giới.
    /// </summary>
    public sealed class WalkSkyView : MonoBehaviour
    {
        private const float CloudScale = 1f / 46f;
        private const float FogStart = 45f, FogEnd = 300f;
        private const int StarCount = 96, FlyCount = 18;   // sao sáng chạm được; sao li ti + ngân hà + trăng do shader trời vẽ (PawAI/Sky)
        private const float StarDist = 200f;

        private sealed class Fly
        {
            public Vector3 Home, Pos;
            public float Phase, Speed, Radius, Blink;
        }

        private Transform _stage;
        private WalkMap _map;   // null = công viên
        private WalkScene _scene;
        private Camera _cam;
        private GlowFx _fx;
        private DayCycle _cycle;
        private WeatherService _weather;
        private Func<Vector3> _petFeet;

        private Light _sun;
        private bool _saved;
        private Quaternion _sunRot0;
        private Color _sunColor0, _amb0, _equ0, _gnd0;
        private float _sunInt0, _sunShadow0;

        private DayLight _shown, _goal;
        private AtmosphereLook _look;
        private float _sampleIn, _mistGoal;
        private float _rainScale = 1f;   // máy yếu: nửa số hạt mưa (đặt lúc tạo: Unity cấm gọi API trong hàm dựng MonoBehaviour)
        /// <summary>Mặt đất ướt 0..1 (tiếng bước chân).</summary>
        public float Wetness => _wet;

        private float _rain, _wet, _cloud, _gust, _wind, _shadow, _mist, _shafts, _fogEnd = FogEnd, _fogStart = FogStart, _motes, _cloudSpeed;
        private readonly List<int> _drawn = new List<int>();   // các ngôi sao người chơi vừa chạm, nối nhau thành 1 chòm
        private float _drawnT;
        private float _puff, _puffGoal, _puffHold;   // đợt gió do người chơi gọi (chạm cỏ, chạm giữa chốn nhỏ)
        private Vector2 _cloudOffset;
        private Vector3 _windDir = new Vector3(0.8f, 0f, 0.6f);
        private float _emit, _splash, _moteEmit, _rainVol = -1f, _streamVol = -1f, _pondVol = -1f, _leafVol = -1f, _callIn = 12f;
        private WalkTones _tones;

        private readonly Vector3[] _stars = new Vector3[StarCount];
        private readonly float[] _starSize = new float[StarCount], _starPhase = new float[StarCount];
        private readonly List<Fly> _flies = new List<Fly>();
        private readonly List<Vector3> _lamps = new List<Vector3>(), _windows = new List<Vector3>();
        private readonly Light[] _light = new Light[2];   // 2 đèn điểm thật, nhảy theo 2 cột đèn gần bé nhất: ánh ấm hắt lên cỏ, hoa, lưng bé
        private readonly int[] _lightAt = { -1, -1 };
        private readonly float[] _lightK = new float[2];

        /// <summary>0 = ngày .. 1 = đêm hẳn (đang hiển thị).</summary>
        public float Night => _shown != null ? _shown.Night : 0f;

        /// <summary>Độ mưa đang hiển thị 0..1.</summary>
        public float Rain => _rain;

        /// <summary>Vệt nắng xuyên tán cây 0..1 (nắng xiên sáng / chiều, trời quang).</summary>
        public float Shafts => _shafts;

        /// <summary>Số bướm / chuồn chuồn / chim nhỏ nên có lúc này (0 = tối, mưa).</summary>
        public int Butterflies => _look != null ? _look.Butterflies : 0;
        public int Dragonflies => _look != null ? _look.Dragonflies : 0;
        public int Birds => _look != null ? _look.Birds : 0;

        /// <summary>Cảnh đang đi qua (tiếng lá, gió, chim đổi theo).</summary>
        public WalkZone Zone { get; set; }

        /// <summary>Sương sớm đọng trên nước 0..1.</summary>
        public float DawnMist => Atmosphere.PondMist(Hour, _rain, _wind);

        public float Wind => Mathf.Clamp01(_wind + 0.5f * _puff);
        public float Gust => Mathf.Clamp01(_gust + _puff);
        public Vector3 WindDirection => _windDir;
        public Light Sun => _sun;

        /// <summary>Giờ đang hiển thị (0..24).</summary>
        public float Hour { get; private set; } = 12f;

        public static WalkSkyView Create(Transform stage, WalkScene scene, Camera cam, DayCycle cycle, WeatherService weather,
                                         Func<Vector3> petFeet, SeasonProps props = null)
        {
            var go = new GameObject("WalkSky");
            go.transform.SetParent(stage, false);
            var v = go.AddComponent<WalkSkyView>();
            v._stage = stage;
            v._map = scene.Map;
            v._scene = scene;
            v._cam = cam;
            v._cycle = cycle;
            v._weather = weather;
            v._petFeet = petFeet;
            v._props = props;
            v._rainScale = WalkWorld.LowEnd ? 0.5f : 1f;
            v._fx = GlowFx.Create(go.transform, 900);   // riêng: mưa + sao không giành chỗ của khoảnh khắc
            foreach (NVec3 l in scene.Lamps) v._lamps.Add(new Vector3(l.X, l.Y, l.Z));
            foreach (NVec3 l in scene.Windows) v._windows.Add(new Vector3(l.X, l.Y, l.Z));
            v._snowFx = new SnowFx(v._fx, v.Floor);
            v._swallows = SwallowsView.Create(go.transform, v.Floor, WalkWorld.LowEnd ? 2 : Atmosphere.MaxSwallows, 1.15f);
            if (v._map != null) v._blooms = SpringBlooms.Create(stage, () => SpringGen.Along(scene.Map, scene.Blockers));
            v.Init();
            return v;
        }

        private void Init()
        {
            foreach (Light l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional) { _sun = l; break; }
            _saved = true;
            if (_sun != null)
            {
                _sunRot0 = _sun.transform.rotation;
                _sunColor0 = _sun.color;
                _sunInt0 = _sun.intensity;
                _sunShadow0 = _sun.shadowStrength;
            }
            _amb0 = RenderSettings.ambientSkyColor;
            _equ0 = RenderSettings.ambientEquatorColor;
            _gnd0 = RenderSettings.ambientGroundColor;

            var rng = new System.Random(4242);
            for (int i = 0; i < StarCount; i++)   // sao rải nửa trên bầu trời, chân trời thưa (sương che)
            {
                float yaw = (float)rng.NextDouble() * Mathf.PI * 2f;
                float el = Mathf.Lerp(5f, 78f, Mathf.Pow((float)rng.NextDouble(), 1.8f)) * Mathf.Deg2Rad;   // dày ở tầm mắt (camera sau lưng bé ít khi ngước cao)
                _stars[i] = new Vector3(Mathf.Cos(yaw) * Mathf.Cos(el), Mathf.Sin(el), Mathf.Sin(yaw) * Mathf.Cos(el));
                float big = (float)rng.NextDouble();
                _starSize[i] = big > 0.9f ? 2.4f : big > 0.6f ? 1.6f : 1.15f;
                _starPhase[i] = (float)rng.NextDouble() * 20f;
            }
            for (int i = 0; i < FlyCount; i++)
                _flies.Add(new Fly
                {
                    Phase = Random.Range(0f, 10f), Speed = Random.Range(0.7f, 1.3f), Radius = Random.Range(0.5f, 1.3f),
                    Blink = Random.Range(1.1f, 2.2f), Home = new Vector3(0f, -1000f, 0f),
                });
            Sample();
            _shown = _goal.Clone();   // vào cảnh: đúng trời ngay
            Snap();
            Apply(_shown);
        }

        /// <summary>Gọi 1 đợt gió lùa qua cỏ cây (0..1): nổi lên nhanh, lặng dần sau vài giây.</summary>
        public void AddGust(float k)
        {
            _puffGoal = Mathf.Max(_puffGoal, Mathf.Clamp01(k));
            _puffHold = 0.9f;
        }

        // ------------------------------------------------------------------ đọc trời

        private void Sample()
        {
            _sampleIn = 0.5f;
            float hour = _cycle != null ? _cycle.Hour : (float)DateTime.Now.TimeOfDay.TotalHours;
            Hour = hour;
            DayCycleConfig cfg = _cycle != null ? _cycle.Config : new DayCycleConfig();
            DayLight light = DayCycle.Sample(hour, cfg);
            WeatherNow now = _weather != null ? _weather.Now : new WeatherNow { Day = WeatherKind.Sunny, Cloud01 = 0.2f };
            _goal = WeatherService.Shade(light, now);
            _season = _weather?.SeasonNow;
            // ngoài đồng đêm hơi sáng hơn vườn một chút: bé + đường mòn vẫn rõ dưới trăng
            float lift = 1f + 0.22f * _goal.Night;
            _goal.AmbientSky = Mul(_goal.AmbientSky, lift);
            _goal.AmbientEquator = Mul(_goal.AmbientEquator, lift);
            _goal.AmbientGround = Mul(_goal.AmbientGround, lift);
            _look = Atmosphere.Compute(now, _weather != null ? _weather.WetnessNow : 0f, _goal.Night, _goal.SunPitch, WalkLife.MaxButterflies, _season);
            // sương sớm: dày nhất lúc rạng đông, tan dần khi nắng lên
            _mistGoal = Smooth(4.6f, 6f, hour) * (1f - Smooth(7f, 9f, hour));
        }

        private void Snap()
        {
            _rain = _look.Rain;
            _wet = _look.Wet;
            _cloud = _look.Cloud;
            _gust = _look.Gust;
            _wind = _look.Wind;
            _shadow = _look.CloudShadow;
            _motes = _look.Motes;
            _shafts = _look.Shafts;
            _cloudSpeed = _look.CloudSpeed;
            _mist = _mistGoal;
            _spring = _look.Spring;
            _snow = _look.SnowCover;
            _snowing = _look.SnowFall;
            ComputeFog(out _fogStart, out _fogEnd);
            RenderSettings.fogStartDistance = _fogStart;
            RenderSettings.fogEndDistance = _fogEnd;
        }

        private void ComputeFog(out float start, out float end)
        {
            // lên cao (đỉnh đồi, mỏm đá) thì đứng trên lớp sương: nhìn thoáng ra xa, sương nằm dưới thung lũng (WalkAir vẽ)
            float mist = _mist * (_cam != null ? 1f - 0.8f * Smooth(5f, 8.5f, _cam.transform.position.y) : 1f);
            float thick = Mathf.Max(mist * 0.75f, Mathf.Max(_rain * 0.8f, _snowing * 0.6f));
            end = FogEnd * (_look != null ? _look.FogEnd / 210f : 1f) * (1f - 0.5f * mist) * Mathf.Lerp(1f, 0.85f, Night);
            start = Mathf.Lerp(FogStart, 10f, thick);
            end = Mathf.Max(end, start + 40f);
        }

        // ------------------------------------------------------------------ mỗi khung hình

        private void Update()
        {
            float dt = Time.deltaTime;
            if ((_sampleIn -= dt) <= 0f) Sample();
            float k = 1f - Mathf.Exp(-dt / 1.2f);
            _shown.MoveToward(_goal, k);
            Apply(_shown);
            float kw = 1f - Mathf.Exp(-dt / 4f);   // mưa, gió, mây đổi chậm
            _rain = Mathf.MoveTowards(_rain, _look.Rain, dt / 3f);
            _wet = Mathf.MoveTowards(_wet, _look.Wet, dt / 20f);
            _cloud = Mathf.Lerp(_cloud, _look.Cloud, kw);
            _gust = Mathf.Lerp(_gust, _look.Gust, kw);
            _wind = Mathf.Lerp(_wind, _look.Wind, kw);
            _shadow = Mathf.Lerp(_shadow, _look.CloudShadow, kw);
            _motes = Mathf.Lerp(_motes, _look.Motes, kw);
            _shafts = Mathf.Lerp(_shafts, _look.Shafts, kw);
            _cloudSpeed = Mathf.Lerp(_cloudSpeed, _look.CloudSpeed, kw);
            _mist = Mathf.Lerp(_mist, _mistGoal, kw);
            _spring = Mathf.MoveTowards(_spring, _look.Spring, dt / 4f);
            _snow = Mathf.MoveTowards(_snow, _look.SnowCover, dt / 12f);
            _snowing = Mathf.MoveTowards(_snowing, _look.SnowFall, dt / 4f);
            ComputeFog(out float fs, out float fe);
            _fogStart = Mathf.Lerp(_fogStart, fs, kw);
            _fogEnd = Mathf.Lerp(_fogEnd, fe, kw);

            _puffHold -= dt;
            if (_puffHold <= 0f) _puffGoal = 0f;
            _puff = Mathf.MoveTowards(_puff, _puffGoal, dt / (_puffGoal > _puff ? 0.55f : 2.8f));

            float t = Time.time;
            _windDir = new Vector3(Mathf.Cos(0.6f + Mathf.Sin(t * 0.03f) * 0.4f), 0f, Mathf.Sin(0.6f + Mathf.Sin(t * 0.03f) * 0.4f));
            _cloudOffset -= new Vector2(_windDir.x, _windDir.z) * (_cloudSpeed * dt);
            if (_cloudOffset.sqrMagnitude > 1e8f) _cloudOffset = Vector2.zero;

            Sfx.Night(_shown.Night, _shown.Birds * Mathf.Lerp(1f, _tones.Birds, 0.8f));
            if (_cam == null) return;
            if (_rain > 0.01f) EmitRain(dt);
            SeasonStep(dt);
            DrawSky(t);
            DrawLamps(dt);
            UpdateFlies(dt, t);
            EmitMotes(dt);
            Sounds(dt);
        }

        private void LateUpdate()
        {
            // vườn đang dừng vẫn đẩy các giá trị chung này trong Update: đè lại theo trời của chuyến đi
            Shader.SetGlobalVector("_PawAIWeather", new Vector4(_rain, _wet, _cloud, Gust));
            Shader.SetGlobalVector("_PawAIWind", new Vector4(_windDir.x, 0f, _windDir.z, Wind));
            Shader.SetGlobalVector("_PawAICloudShadow", new Vector4(_cloudOffset.x, _cloudOffset.y, CloudScale, _shadow));
            SeasonSky.Push(_spring, _snow);
            RenderSettings.fogStartDistance = _fogStart;
            RenderSettings.fogEndDistance = _fogEnd;
        }

        private void Apply(DayLight l)
        {
            if (_sun != null)
            {
                _sun.transform.rotation = Quaternion.Euler(l.SunPitch, l.SunYaw, 0f);
                _sun.color = C(l.SunColor);
                _sun.intensity = l.SunIntensity;
                _sun.shadowStrength = l.ShadowStrength;
            }
            RenderSettings.ambientSkyColor = C(l.AmbientSky);
            RenderSettings.ambientEquatorColor = C(l.AmbientEquator);
            RenderSettings.ambientGroundColor = C(l.AmbientGround);
            Color fog = C(l.Fog);
            if (_mist > 0.01f) fog = Color.Lerp(fog, new Color(0.93f, 0.9f, 0.92f), 0.35f * _mist * (1f - l.Night));   // sương sớm trắng sữa
            RenderSettings.fogColor = fog;
            if (_cam != null) _cam.backgroundColor = fog;
            Color top = C(l.SkyTop);
            Shader.SetGlobalColor("_PawAISkyHorizon", fog);
            Shader.SetGlobalColor("_PawAISkyTop", top);
            Shader.SetGlobalColor("_PawAISkyColor", Color.Lerp(fog, top, 0.55f));
            Shader.SetGlobalColor("_PawAICloudTint", C(l.CloudTint));
            Shader.SetGlobalFloat("_PawAINight", l.Night);
            SceneryUnity.NightSky(l.Night, _sun);
        }

        // ------------------------------------------------------------------ mưa

        private void EmitRain(float dt)
        {
            bool heavy = _look != null && _rain > 0.7f;
            float k = 1f - 0.6f * Night;
            var streak = new Color(0.78f * k, 0.84f * k, 0.95f * k, heavy ? 0.6f : 0.45f);
            Vector3 eye = _cam.transform.position;
            float speed = heavy ? 10f : 6.5f;
            Vector3 fall = new Vector3(_windDir.x * (heavy ? 1.4f : 0.8f), -speed, _windDir.z * (heavy ? 1.4f : 0.8f));
            _emit += (heavy ? 420f : 190f) * _rain * dt * _rainScale;
            for (int n = 0; _emit >= 1f && n < 60; n++)
            {
                _emit -= 1f;
                Vector3 ray = ViewRay(Random.value, Random.value);
                Vector3 p = eye + ray * Random.Range(2.5f, 16f);
                float floor = Floor(p);
                if (p.y < floor + 0.25f) continue;
                float life = Mathf.Clamp((p.y - floor) / speed, 0.08f, 0.65f);   // chạm đất / mặt nước thì tắt
                _fx.Emit(new Glow
                {
                    Pos = p, Vel = fall * Random.Range(0.9f, 1.1f), Color = streak, EndColor = streak,
                    Size = heavy ? 0.022f : 0.015f, EndSize = heavy ? 0.022f : 0.015f, Life = life,
                    Stretch = heavy ? 22f : 14f, FadeIn = 0.12f, Opacity = 0.25f, Shape = GlowShape.Streak, Facing = GlowFacing.Velocity,
                });
            }
            // nước bắn: vòng nhỏ loang trên đất / mặt suối, quanh chỗ camera nhìn
            var ring = new Color(0.72f * k, 0.8f * k, 0.92f * k, heavy ? 0.55f : 0.4f);
            _splash += (heavy ? 48f : 18f) * _rain * dt * _rainScale;
            for (int n = 0; _splash >= 1f && n < 12; n++)
            {
                _splash -= 1f;
                Vector3 ray = ViewRay(Random.value, Random.Range(0f, 0.9f));
                if (ray.y > -0.05f) continue;
                Vector3 g = eye + ray * ((Floor(eye) - eye.y) / ray.y);
                g.y = Floor(g) + 0.03f;
                _fx.Emit(new Glow
                {
                    Pos = g, Color = ring, EndColor = new Color(ring.r, ring.g, ring.b, 0f), Size = 0.04f, EndSize = heavy ? 0.3f : 0.2f,
                    Life = Random.Range(0.3f, 0.45f), Opacity = 0.2f, Shape = GlowShape.Ring, Facing = GlowFacing.Ground,
                });
            }
        }

        private PawAI.Core.YearSeason? _season;
        private SnowFx _snowFx;
        private SwallowsView _swallows;
        private SpringBlooms _blooms;
        private SeasonProps _props;   // đồ bày theo mùa dọc đường (G118)
        private float _spring, _snow, _snowing;

        /// <summary>Mùa máy chủ định (G112). null = không theo mùa.</summary>
        public PawAI.Core.YearSeason? Season => _season;

        /// <summary>Tuyết phủ / đang rơi 0..1, mùa xuân đang hiện 0..1, cánh hoa bay (cánh / giây).</summary>
        public float Snow => _snow;
        public float Snowing => _snowing;
        public float Spring => _spring;
        public float Petals => _look != null ? _look.Petals : 0f;

        private void SeasonStep(float dt)
        {
            if (_blooms != null) _blooms.Show(_spring > 0.5f);
            if (_props != null) _props.Show(_season);
            Vector3 f = Vector3.ProjectOnPlane(_cam.transform.forward, Vector3.up).normalized;
            _swallows.Step(dt, _look.Swallows, _cam.transform.position + f * 12f);
            _snowFx.Fall(_cam, _windDir * _wind, _snowing, Night, dt, _rainScale);
            if (_petFeet != null) _snowFx.Steps(_petFeet(), _snow, Night);
        }

        private void OnDisable()
        {
            if (_blooms != null) _blooms.Show(false);
        }

        /// <summary>Mặt đất / mặt nước (thế giới) dưới điểm p.</summary>
        private float Floor(Vector3 world)
        {
            Vector3 l = _stage.InverseTransformPoint(world);
            float y = _scene.TopAt(l.x, l.z);
            return _stage.TransformPoint(new Vector3(l.x, y, l.z)).y;
        }

        private Vector3 ViewRay(float u, float v)
        {
            Transform ct = _cam.transform;
            float hh = Mathf.Tan(_cam.fieldOfView * 0.5f * Mathf.Deg2Rad), hw = hh * _cam.aspect;
            return (ct.forward + ct.right * ((u * 2f - 1f) * hw) + ct.up * ((v * 2f - 1f) * hh)).normalized;
        }

        // ------------------------------------------------------------------ trăng, sao

        private void DrawSky(float t)
        {
            float clear = (1f - Smooth(0.55f, 0.95f, _cloud)) * (1f - _rain) * (1f - _snowing);
            float fade = Smooth(0.35f, 0.85f, Night) * clear;
            if (fade <= 0.01f) return;
            Vector3 eye = _cam.transform.position;
            Vector3 look = _cam.transform.forward;
            DrawConstellation(eye, fade, t);
            for (int i = 0; i < StarCount; i++)
            {
                if (Vector3.Dot(_stars[i], look) < 0.7f) continue;   // ngoài khung hình
                float tw = 0.55f + 0.45f * Mathf.Sin(t * (1.3f + (i % 7) * 0.35f) + _starPhase[i]);
                float low = Smooth(0.05f, 0.16f, _stars[i].y);   // sát chân trời mờ trong sương
                float a = fade * low * tw;
                if (a < 0.03f) continue;
                bool big = _starSize[i] > 2f;
                _fx.Draw(new Glow
                {
                    Pos = eye + _stars[i] * StarDist, Size = _starSize[i] * (big ? 1.1f : 0.8f),
                    Color = new Color(0.9f, 0.93f, 1.15f, a) * (big ? 1.5f : 1f), Shape = big ? GlowShape.Star : GlowShape.Dot,
                    Angle = big ? t * 8f + i * 40f : 0f,
                });
            }
        }

        /// <summary>
        /// Chạm 1 ngôi sao trên trời đêm: ngôi gần hướng `dir` nhất sáng bừng, nối với ngôi vừa chạm trước đó thành chòm sao riêng của người chơi (tan sau ~16 giây).
        /// `high` = sao ở thấp 0 .. cao 1. false = ban ngày, mây mưa, hoặc chỗ đó không có sao.
        /// </summary>
        public bool TouchStar(Vector3 dir, out Vector3 at, out float high)
        {
            at = default;
            high = 0f;
            if (_cam == null || Night < 0.6f || _rain > 0.2f || _cloud > 0.85f) return false;
            int best = -1;
            float close = Mathf.Cos(12f * Mathf.Deg2Rad);
            for (int i = 0; i < StarCount; i++)
            {
                float d = Vector3.Dot(dir.normalized, _stars[i]);
                if (d <= close || _stars[i].y < 0.09f || (_drawn.Count > 0 && _drawn[_drawn.Count - 1] == i)) continue;
                close = d;
                best = i;
            }
            if (best < 0) return false;
            if (_drawnT > 16f) _drawn.Clear();
            if (_drawn.Count >= 9) _drawn.RemoveAt(0);
            _drawn.Add(best);
            _drawnT = 0f;
            at = _cam.transform.position + _stars[best] * StarDist;
            high = Mathf.Clamp01((_stars[best].y - 0.1f) / 0.75f);
            _fx.Twinkle(at, new Color(1.3f, 1.35f, 1.7f, 1f), 11f, 0.9f, 60f);
            return true;
        }

        private void DrawConstellation(Vector3 eye, float fade, float t)
        {
            if (_drawn.Count == 0) return;
            _drawnT += Time.deltaTime;
            float a = fade * Smooth(18f, 13f, _drawnT);
            if (a <= 0.01f)
            {
                if (_drawnT > 18f) _drawn.Clear();
                return;
            }
            for (int i = 0; i < _drawn.Count; i++)
            {
                Vector3 p = eye + _stars[_drawn[i]] * StarDist;
                _fx.Draw(new Glow { Pos = p, Size = 5.2f, Color = new Color(1.2f, 1.25f, 1.6f, 0.9f * a), Shape = GlowShape.Star, Angle = t * 12f + i * 30f });
                _fx.Draw(new Glow { Pos = p, Size = 9f, Color = new Color(0.5f, 0.6f, 1f, 0.35f * a), Shape = GlowShape.Dot });
                if (i == 0) continue;
                Vector3 q = eye + _stars[_drawn[i - 1]] * StarDist, d = p - q;
                float grow = i == _drawn.Count - 1 ? Smooth(0f, 0.5f, _drawnT) : 1f;   // nét mới kéo dần ra từ ngôi trước
                _fx.Draw(new Glow { Pos = q + d * (0.5f * grow), Axis = d * Mathf.Max(0.02f, grow), Size = 0.75f, Color = new Color(0.75f, 0.85f, 1.3f, 0.5f * a), Shape = GlowShape.Streak, Facing = GlowFacing.Axis });
            }
        }

        // ------------------------------------------------------------------ đèn lồng

        private void DrawLamps(float dt)
        {
            float fade = Smooth(0.22f, 0.6f, Night);
            LightLamps(fade, dt);
            if (fade <= 0.01f || _lamps.Count == 0) return;
            Vector3 eye = _stage.InverseTransformPoint(_cam.transform.position);
            DrawVillage(eye, fade);
            for (int i = 0; i < _lamps.Count; i++)
            {
                Vector3 l = _lamps[i];
                float d = (l - eye).sqrMagnitude;
                if (d > 75f * 75f) continue;
                float near = 1f - Smooth(45f, 75f, Mathf.Sqrt(d));
                Vector3 w = _stage.TransformPoint(l);
                w += (_cam.transform.position - w).normalized * 0.3f;   // ra trước khung lồng đèn: ô kính sáng ấm, không bị nan gỗ che
                _fx.Draw(new Glow { Pos = w, Size = 1.1f, Color = new Color(1.1f, 0.72f, 0.32f, 0.42f * fade * near * Flicker(i)), Shape = GlowShape.Dot });
                _fx.Draw(new Glow { Pos = w, Size = 0.34f, Color = new Color(2f, 1.25f, 0.5f, 0.8f * fade * near), Shape = GlowShape.Dot });
            }
        }

        /// <summary>Xóm nhà dưới thung lũng lúc tối (nhìn từ mỏm đá mây): cửa sổ tỏa sáng vàng, vệt sáng in xuống mặt hồ rung theo gợn nước.</summary>
        private void DrawVillage(Vector3 eye, float fade)
        {
            for (int i = 0; i < _windows.Count; i++)
            {
                Vector3 l = _windows[i], flat = new Vector3(l.x - eye.x, 0f, l.z - eye.z);
                float d = flat.magnitude;
                if (d > 90f || d < 1f) continue;
                float near = fade * (1f - Smooth(66f, 90f, d)), up = eye.y - WalkValley.LakeLevel, high = l.y - WalkValley.LakeLevel;
                Vector3 toEye = (eye - l).normalized;
                _fx.Draw(new Glow { Pos = _stage.TransformPoint(l + toEye * 0.6f), Size = 3.4f, Color = new Color(1.1f, 0.6f, 0.2f, 0.34f * near * Flicker(i)), Shape = GlowShape.Dot });
                if (up < 1f || high < 0.1f) continue;
                // đốm sáng nằm trên mặt nước nối nhau về phía mình: nhìn xiên thành vệt dài, gợn nước làm từng đốm lay ngang
                Vector3 dir = flat / d, side = new Vector3(-dir.z, 0f, dir.x), hit = eye + dir * (d * up / (up + high));
                for (int k = 0; k < 9; k++)
                {
                    float sway = 0.035f * (k + 1) * Mathf.Sin(Time.time * (1.5f + 0.13f * k) + i * 1.7f + k * 2.1f);
                    Vector3 c = hit - dir * (0.5f + k * 0.95f) + side * sway;
                    c.y = WalkValley.LakeLevel + 0.06f;
                    if (WalkValley.LakeAt(c.x, c.z) > 0.94f) continue;
                    float wave = 0.72f + 0.28f * Mathf.Sin(Time.time * 2.6f + k * 1.9f + i);
                    _fx.Draw(new Glow
                    {
                        Pos = _stage.TransformPoint(c), Size = 1.15f + 0.09f * k, Shape = GlowShape.Dot, Facing = GlowFacing.Ground,
                        Color = new Color(1.7f, 0.66f, 0.13f, (0.6f - 0.055f * k) * near * wave),
                    });
                }
            }
        }

        private static float Flicker(int i) => 0.92f + 0.08f * Mathf.Sin(Time.time * 7f + i * 2.3f) * Mathf.Sin(Time.time * 3.1f + i);

        /// <summary>
        /// 23/12: trước là vòng sáng vẽ phẳng trên đất, chỗ dốc bị đất cắt thành vệt vàng. Giờ 2 đèn điểm rọi 2 cột đèn gần chỗ bé sắp tới nhất
        /// (máy yếu: 1); đổi cột thì tắt dần ở cột cũ rồi mới sáng dần ở cột mới, không chớp.
        /// </summary>
        private void LightLamps(float fade, float dt)
        {
            int used = WalkWorld.LowEnd ? 1 : 2, first = -1, second = -1;
            if (fade > 0.01f && _petFeet != null)
            {
                Vector3 at = _stage.InverseTransformPoint(_petFeet() + Vector3.ProjectOnPlane(_cam.transform.forward, Vector3.up).normalized * 3.5f);
                float d1 = 30f * 30f, d2 = 30f * 30f;
                for (int i = 0; i < _lamps.Count; i++)
                {
                    float d = (_lamps[i] - at).sqrMagnitude;
                    if (d < d1) { d2 = d1; second = first; d1 = d; first = i; }
                    else if (d < d2) { d2 = d; second = i; }
                }
            }
            if (used < 2) second = -1;
            for (int s = 0; s < used; s++)
            {
                int other = used > 1 ? _lightAt[1 - s] : -1;
                bool keep = _lightAt[s] >= 0 && (_lightAt[s] == first || _lightAt[s] == second);
                _lightK[s] = Mathf.MoveTowards(_lightK[s], keep ? 1f : 0f, dt / 0.9f);
                if (!keep && _lightK[s] <= 0f) _lightAt[s] = first >= 0 && first != other ? first : second >= 0 && second != other ? second : -1;
                float power = _lightAt[s] >= 0 ? 2.1f * fade * _lightK[s] * Flicker(_lightAt[s]) : 0f;
                if (_light[s] == null)
                {
                    if (power <= 0.02f) continue;
                    var go = new GameObject("LampLight");
                    go.transform.SetParent(transform, false);
                    Light l = go.AddComponent<Light>();
                    l.type = LightType.Point;
                    l.color = new Color(1f, 0.72f, 0.4f);
                    l.range = 6.5f;
                    l.shadows = LightShadows.None;
                    _light[s] = l;
                }
                _light[s].intensity = power;
                _light[s].enabled = power > 0.02f;
                if (_lightAt[s] >= 0) _light[s].transform.position = _stage.TransformPoint(_lamps[_lightAt[s]]);
            }
        }

        // ------------------------------------------------------------------ đom đóm quanh bé

        private void UpdateFlies(float dt, float t)
        {
            float fade = Smooth(0.3f, 0.7f, Night) * (1f - _rain);
            if (fade <= 0.01f || _petFeet == null) return;
            Vector3 pet = _stage.InverseTransformPoint(_petFeet());
            for (int i = 0; i < _flies.Count; i++)
            {
                Fly f = _flies[i];
                if ((f.Home - pet).sqrMagnitude > 24f * 24f)   // bé đi xa rồi: đom đóm mới hiện ra quanh chỗ bé sắp tới
                {
                    float a = Random.Range(0f, Mathf.PI * 2f), r = Random.Range(5f, 18f);
                    float x = pet.x + Mathf.Cos(a) * r, z = pet.z + Mathf.Sin(a) * r;
                    float y = _scene.TopAt(x, z) + Random.Range(0.4f, 1.6f);
                    f.Home = new Vector3(x, y, z);
                    f.Pos = f.Home;
                }
                float sp = f.Speed;
                Vector3 goal = f.Home + new Vector3(Mathf.Sin(t * 0.31f * sp + f.Phase) * f.Radius,
                                                    Mathf.Sin(t * 0.7f * sp + f.Phase * 2f) * 0.25f,
                                                    Mathf.Cos(t * 0.23f * sp + f.Phase * 3f) * f.Radius);
                f.Pos = Vector3.MoveTowards(f.Pos, goal, dt * 1.2f);
                float blink = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * f.Blink + f.Phase)), 3f);
                float a2 = fade * (0.15f + 0.85f * blink);
                if (a2 < 0.04f) continue;
                Vector3 w = _stage.TransformPoint(f.Pos);
                _fx.Draw(new Glow { Pos = w, Size = 0.32f, Color = new Color(0.7f, 0.9f, 0.2f, 0.35f * a2), Shape = GlowShape.Dot });
                _fx.Draw(new Glow { Pos = w, Size = 0.07f, Color = new Color(1.6f, 1.9f, 0.5f, a2), Shape = GlowShape.Dot });
            }
        }

        // ------------------------------------------------------------------ bụi nắng

        private void EmitMotes(float dt)
        {
            if (_motes <= 0.05f || _petFeet == null) return;
            _moteEmit += 5f * _motes * dt;
            Vector3 pet = _petFeet();
            Color c = Color.Lerp(new Color(1f, 0.95f, 0.8f), C(_shown.SunColor), 0.4f);
            c.a = 0.4f * _motes;
            for (int n = 0; _moteEmit >= 1f && n < 4; n++)
            {
                _moteEmit -= 1f;
                var p = pet + new Vector3(Random.Range(-4f, 4f), Random.Range(0.3f, 2.4f), Random.Range(-4f, 4f));
                _fx.Emit(new Glow
                {
                    Pos = p, Vel = _windDir * Random.Range(0.08f, 0.25f) + Vector3.up * Random.Range(-0.03f, 0.06f),
                    Color = c, EndColor = new Color(c.r, c.g, c.b, 0f), Size = Random.Range(0.025f, 0.05f), EndSize = 0.03f,
                    Life = Random.Range(3f, 5f), FadeIn = 0.4f, Shape = GlowShape.Dot,
                });
            }
        }

        // ------------------------------------------------------------------ tiếng

        private void Sounds(float dt)
        {
            Loop(LoopId.Rain, ref _rainVol, _rain > 0.01f ? 0.12f + 0.33f * _rain : 0f);
            if (_petFeet == null) return;
            Vector3 pet = _stage.InverseTransformPoint(_petFeet());
            // tiếng của từng chỗ: suối, thác, ao theo khoảng cách; lá, gió, chim theo cảnh (WalkSoundscape). Sang cảnh khác thì đổi dần trong ~2 giây
            WalkTones to = _map == null ? WalkSoundscape.Park(new NVec2(pet.x, pet.z), Wind, _puff, Night, _rain)
                : WalkSoundscape.At(_map, new NVec2(pet.x, pet.z), Zone, Wind, _puff, Night, _rain);
            float ease = _tones.Wind <= 0f ? 1f : 1f - Mathf.Exp(-dt * 1.4f);
            _tones.Stream = to.Stream;
            _tones.Pond = to.Pond;
            _tones.Leaves = Mathf.Lerp(_tones.Leaves, to.Leaves, ease);
            _tones.Wind = Mathf.Lerp(_tones.Wind, to.Wind, ease);
            _tones.Birds = Mathf.Lerp(_tones.Birds, to.Birds, ease);
            Loop(LoopId.Stream, ref _streamVol, _tones.Stream);
            Loop(LoopId.Pond, ref _pondVol, _tones.Pond);
            Loop(LoopId.Leaves, ref _leafVol, _tones.Leaves);
            Sfx.WindScale(_tones.Wind);
            if ((_callIn -= dt) <= 0f)   // lâu lâu có tiếng cu gáy, gõ kiến vọng từ xa
            {
                _callIn = Random.Range(13f, 34f);
                float pan = Random.Range(-0.75f, 0.75f), roll = Random.value * Mathf.Max(1f, to.Dove + to.Pecker);
                if (roll < to.Dove) Sfx.Play(SoundId.Dove, Random.Range(0.09f, 0.16f), Random.Range(0.94f, 1.05f), pan);
                else if (roll < to.Dove + to.Pecker) Sfx.Play(SoundId.Pecker, Random.Range(0.08f, 0.14f), Random.Range(0.92f, 1.08f), pan);
            }
        }

        /// <summary>Đổi độ to tiếng lặp khi khác hẳn lần trước (khỏi ghi mỗi khung hình).</summary>
        private static void Loop(LoopId id, ref float shown, float v)
        {
            if (Mathf.Abs(v - shown) <= 0.012f && (v <= 0.01f) == (shown <= 0.01f)) return;
            shown = v;
            Sfx.Loop(id, v > 0.01f, v);
        }

        // ------------------------------------------------------------------ về vườn

        /// <summary>Tắt tiếng riêng của chuyến đi (mưa, suối) và trả đèn mặt trời + ánh sáng môi trường cho vườn.</summary>
        public void Restore()
        {
            if (!_saved) return;
            _saved = false;
            Sfx.Loop(LoopId.Rain, false);
            Sfx.Loop(LoopId.Pond, false);
            Sfx.Loop(LoopId.Stream, false);
            Sfx.Loop(LoopId.Leaves, false);
            Sfx.WindScale(1f);
            if (_sun != null)
            {
                _sun.transform.rotation = _sunRot0;
                _sun.color = _sunColor0;
                _sun.intensity = _sunInt0;
                _sun.shadowStrength = _sunShadow0;
            }
            RenderSettings.ambientSkyColor = _amb0;
            RenderSettings.ambientEquatorColor = _equ0;
            RenderSettings.ambientGroundColor = _gnd0;
        }

        private void OnDestroy() => Restore();

        private static Color C(Rgb c) => new Color(c.R, c.G, c.B);
        private static Rgb Mul(Rgb c, float k) => new Rgb(Mathf.Min(1f, c.R * k), Mathf.Min(1f, c.G * k), Mathf.Min(1f, c.B * k));

        private static float Smooth(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }
    }
}
