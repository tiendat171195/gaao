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
    /// Vườn sống động (không khí): đọc thời tiết + giờ (<see cref="Atmosphere.Compute"/>) rồi
    ///  * gió: cây, hoa, cỏ lay mạnh / nhẹ theo trời (nắng hiu hiu, mưa rào gió giật từng đợt chạy qua vườn);
    ///  * mây trôi trên trời + bóng mây lướt trên bãi cỏ, mặt hồ; mây soi bóng dưới hồ;
    ///  * nắng: vệt nắng xuyên tán cây buổi sáng / chiều, bụi phấn lấp lánh trong nắng;
    ///  * mưa: đất / đá / lá ướt sẫm và bóng lên, khô dần sau mưa; mặt hồ lốm đốm giọt mưa; sương dày nhìn không xa;
    ///  * bướm bay quanh hoa (<see cref="GardenButterflies"/>), lá rơi theo gió trôi trên hồ (<see cref="GardenLeaves"/>),
    ///    bé bơi rẽ nước (<see cref="GardenSwimFx"/>).
    /// Máy yếu (mức đồ họa thấp nhất): ít bướm / lá, không vệt nắng.
    /// </summary>
    public sealed class GardenAtmosphere : MonoBehaviour
    {
        private const float CloudScale = 1f / 46f;
        private const int MaxShafts = 8;

        private GardenScenery _scenery;
        private WeatherView _weather;
        private DayNightView _dayNight;
        private Func<PetController> _pet;
        private GardenButterflies _butterflies;
        private GardenLeaves _leaves;
        private readonly WindGusts _gusts = new WindGusts();
        private float _rustleIn;
        private float _nearTrees;
        private GardenSwimFx _swim;
        private GardenWaterfallFx _falls;
        private GardenDragonflies _dragonflies;
        private GardenLotusBloom _lotus;
        private GardenKoi _koi;
        private GardenMist _mist;
        private GardenBirds _birds;
        private GardenDucks _ducks;
        private GardenWildlife _wild;
        private GlowFx _fx;
        private AtmosphereLook _look;
        private float _lookIn, _wind, _gust, _rain, _wet, _cloud, _shadow, _shafts, _motes, _fog = 210f, _cloudSpeed = 2f, _moteIn;
        private Vector2 _cloudOffset;
        private bool _low;

        // vệt nắng
        private readonly List<Shaft> _shaftSpots = new List<Shaft>();
        private QuadBatch _shaftMesh;
        private Material _shaftMat;
        private float _shaftIn;

        private sealed class Shaft
        {
            public Vector3 Top;
            public float Width, Alpha, Ground;
        }

        /// <summary>Đặt false để tắt (bảng DEV); vào lại vườn mới có lại.</summary>
        public static bool Enabled = true;

        public GardenButterflies Butterflies => _butterflies;

        /// <summary>Camera đang lùi xa hơn thường bao nhiêu mét (cảnh mở đầu 17/12): sương lùi ra đúng chừng ấy, toàn cảnh vườn khỏi mờ.</summary>
        public Func<float> FogPush { get; set; }

        private float _fogStart0;
        private bool _fogPushed;

        public static GardenAtmosphere Create(Transform parent, GardenScenery scenery, WeatherView weather, DayNightView dayNight, Func<PetController> pet)
        {
            if (!Enabled || scenery == null) return null;
            var go = new GameObject("Atmosphere");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var a = go.AddComponent<GardenAtmosphere>();
            a.Init(scenery, weather, dayNight, pet);
            return a;
        }

        private void Init(GardenScenery scenery, WeatherView weather, DayNightView dayNight, Func<PetController> pet)
        {
            _scenery = scenery;
            _weather = weather;
            _dayNight = dayNight;
            _pet = pet;
            _low = QualitySettings.GetQualityLevel() <= 0 || SystemInfo.systemMemorySize < 2500;
            Shader.SetGlobalTexture("_PawAICloudTex", AtmosphereTex.CloudShadow);
            _fx = GlowFx.Create(transform, 220);
            _butterflies = GardenButterflies.Create(transform, scenery, () => PetFeet(), _low ? 6 : Atmosphere.SpringButterflies);
            _leaves = GardenLeaves.Create(transform, scenery, _low ? 18 : 56);
            _swim = GardenSwimFx.Create(transform, scenery, pet);
            _falls = GardenWaterfallFx.Create(transform, scenery, _low);   // thác + suối: bụi nước, bọt, hơi nước (16/12)
            _lotus = GardenLotusBloom.Create(transform, scenery);   // sen nở sáng, khép chiều tối (16/12)
            _dragonflies = GardenDragonflies.Create(transform, scenery, () => PetFeet(), _lotus, _low ? 2 : Atmosphere.MaxDragonflies);   // chuồn chuồn trên mặt ao
            _koi = GardenKoi.Create(transform, scenery, () => PetFeet(), _low ? 3 : 5);   // cá koi lượn dưới ao (23/12)
            _mist = GardenMist.Create(transform, scenery);   // khói bếp, sương sớm trên hồ (23/12)
            _birds = GardenBirds.Create(transform, scenery, () => PetFeet(), _low ? 2 : Atmosphere.MaxBirds);   // chim nhỏ đậu rào, nhảy mổ trên cỏ (23/12)
            _ducks = GardenDucks.Create(transform, scenery, () => PetFeet(), _low ? 2 : GardenDucks.MaxChicks);   // vịt mẹ dắt con bơi trên hồ (23/12)
            _wild = GardenWildlife.Create(transform, scenery, () => PetFeet(), _low ? 1 : 2, _low ? 1 : 2);   // thỏ vào gặm cỏ, nai con ngoài rào (23/12)
            _blooms = SpringBlooms.Create(transform, () => scenery.Plan.SpringSpots(_low ? 30 : 54));   // hoa xuân ven lối, chim én, tuyết (G112)
            _swallows = SwallowsView.Create(transform, GardenGround.Height, _low ? 2 : Atmosphere.MaxSwallows, 1f);
            _snowFx = new SnowFx(GlowFx.Create(transform, 820), GardenGround.Height);
            if (!_low) BuildShafts();
            Sample();
            Snap();
        }

        private Vector3? PetFeet()
        {
            PetController p = _pet != null ? _pet() : null;
            return p != null ? p.transform.position : (Vector3?)null;
        }

        private bool Paused => (_weather != null && _weather.Paused) || (_dayNight != null && _dayNight.Paused);

        private void Sample()
        {
            WeatherNow now = _weather != null ? _weather.Now : new WeatherNow { Day = WeatherKind.Sunny, Cloud01 = 0.2f };
            float wet = _weather != null ? _weather.Wet : 0f;
            float night = _dayNight != null ? _dayNight.Night : 0f;
            float pitch = SunPitch();
            if (Paused)   // màn đấu: trời trưa nắng, không mưa
            {
                now = new WeatherNow { Day = WeatherKind.Sunny, Cloud01 = 0.2f };
                wet = 0f;
                night = 0f;
            }
            _look = Atmosphere.Compute(now, wet, night, pitch, _low ? 4 : Atmosphere.MaxButterflies, Paused ? null : _weather != null ? _weather.SeasonNow : null);
            _lookIn = 0.5f;
        }

        private float SunPitch()
        {
            Light sun = _dayNight != null ? _dayNight.Sun : null;
            if (sun == null) return 45f;
            return Mathf.Asin(Mathf.Clamp(-sun.transform.forward.y, -1f, 1f)) * Mathf.Rad2Deg;
        }

        /// <summary>Vào vườn: đúng trời ngay (không chuyển dần).</summary>
        private void Snap()
        {
            _wind = _look.Wind;
            _gust = _look.Gust;
            _rain = _look.Rain;
            _wet = _look.Wet;
            _cloud = _look.Cloud;
            _shadow = _look.CloudShadow;
            _shafts = _look.Shafts;
            _motes = _look.Motes;
            _fog = _look.FogEnd;
            _cloudSpeed = _look.CloudSpeed;
            _spring = _look.Spring;
            _snow = _look.SnowCover;
            _snowing = _look.SnowFall;
        }

        private void Update()
        {
            float dt = Time.deltaTime;
            if ((_lookIn -= dt) <= 0f) Sample();
            AtmosphereLook l = _look;
            float k = 1f - Mathf.Exp(-dt / 4f);   // chuyển dần trong vài giây (gió lên, mây kéo tới)
            _wind = Mathf.Lerp(_wind, l.Wind, k);
            _gust = Mathf.Lerp(_gust, l.Gust, k);
            _rain = Mathf.MoveTowards(_rain, l.Rain, dt / 3f);
            _wet = Mathf.MoveTowards(_wet, l.Wet, dt / 20f);
            _cloud = Mathf.Lerp(_cloud, l.Cloud, k);
            _shadow = Mathf.Lerp(_shadow, l.CloudShadow, k);
            _shafts = Mathf.Lerp(_shafts, l.Shafts, k);
            _motes = Mathf.Lerp(_motes, l.Motes, k);
            _fog = Mathf.Lerp(_fog, l.FogEnd, k);
            _cloudSpeed = Mathf.Lerp(_cloudSpeed, l.CloudSpeed, k);
            if (Paused != _fight)   // vào màn đấu thì bỏ màu mùa ngay, về vườn thì có lại ngay, không chuyển dần trước mắt
            {
                _fight = Paused;
                Sample();
                l = _look;
                _spring = l.Spring;
                _snow = l.SnowCover;
                _snowing = l.SnowFall;
            }
            _spring = Mathf.MoveTowards(_spring, l.Spring, dt / 4f);
            _snow = Mathf.MoveTowards(_snow, l.SnowCover, dt / 12f);
            _snowing = Mathf.MoveTowards(_snowing, l.SnowFall, dt / 4f);
            SeasonSky.Push(_spring, _snow);

            // đợt gió lùa qua vườn (16/12): cây ngả hẳn, lá rơi ào, lá xào xạc to lên
            bool paused0 = Paused;
            _gusts.Step(paused0 ? 0f : dt, _wind, _gust, UnityEngine.Random.value);
            float swell = _gusts.Swell;
            float windNow = WindGusts.WindWith(_wind, swell), gustNow = WindGusts.GustWith(_gust, swell);
            if (_gusts.Started && !paused0) _leaves.Burst(_low ? 3 : 6 + Mathf.RoundToInt(_gust * 6f));
            UpdateRustle(dt, paused0, swell);
            // gió → cảnh vật (GardenScenery đẩy _PawAIWind mỗi khung hình)
            _scenery.Wind = windNow;
            Vector3 wd = _scenery.WindDirection;
            _cloudOffset -= new Vector2(wd.x, wd.z) * (_cloudSpeed * dt);
            if (_cloudOffset.sqrMagnitude > 1e8f) _cloudOffset = Vector2.zero;
            Shader.SetGlobalVector("_PawAIWeather", new Vector4(_rain, _wet, _cloud, gustNow));
            Shader.SetGlobalVector("_PawAICloudShadow", new Vector4(_cloudOffset.x, _cloudOffset.y, CloudScale, _shadow));
            if (_scenery.Clouds != null)   // mây trên trời trôi chậm theo gió (vòng mây bán kính ~230 m)
                _scenery.Clouds.Rotate(0f, _cloudSpeed / 230f * Mathf.Rad2Deg * dt * (wd.x >= 0f ? 1f : -1f), 0f, Space.World);
            bool paused = Paused;
            if (!paused)   // màn đấu / dạo chơi tự đặt sương riêng
            {
                float push = FogPush != null ? Mathf.Max(0f, FogPush()) : 0f;
                RenderSettings.fogEndDistance = _fog + push;
                if (push > 0.01f && !_fogPushed)
                {
                    _fogStart0 = RenderSettings.fogStartDistance;
                    _fogPushed = true;
                }
                if (_fogPushed)
                {
                    RenderSettings.fogStartDistance = _fogStart0 + push;
                    if (push <= 0.01f) _fogPushed = false;
                }
            }
            _butterflies.Step(dt, paused ? 0 : l.Butterflies);
            _leaves.Step(dt, paused ? 0f : l.LeafFall * (_low ? 0.5f : 1f) * (1f + 2.5f * swell), windNow, gustNow);
            SeasonStep(dt, paused);
            _swim.Step(dt);
            _falls.Step(dt, paused, _dayNight != null ? _dayNight.Night : 0f);
            if (_lotus != null) _lotus.Step(_dayNight != null ? _dayNight.Hour : 12f, _rain);
            if (_dragonflies != null) _dragonflies.Step(dt, paused ? 0 : l.Dragonflies);
            if (_koi != null) _koi.Step(dt, _dayNight != null ? _dayNight.Night : 0f, _rain, paused);
            if (_birds != null) _birds.Step(dt, l.Birds, paused);
            if (_ducks != null) _ducks.Step(dt, _dayNight != null ? _dayNight.Night : 0f, paused);
            if (_wild != null) _wild.Step(dt, _dayNight != null ? _dayNight.Hour : 12f, _rain, _dayNight != null ? _dayNight.Night : 0f, paused);
            if (_mist != null) _mist.Step(dt, _dayNight != null ? _dayNight.Hour : 12f, _rain, windNow, paused);
            if (!_low) UpdateShafts(dt, paused);
            if (!paused) EmitMotes(dt);
        }

        private SpringBlooms _blooms;
        private SwallowsView _swallows;
        private SnowFx _snowFx;
        private float _spring, _snow, _snowing;
        private bool _fight;

        /// <summary>Hoa xuân, cánh hoa bay, chim én, tuyết rơi + dấu chân bé (G112).</summary>
        private void SeasonStep(float dt, bool paused)
        {
            _blooms.Show(_spring > 0.5f && !paused);
            _scenery.Season.Show(_weather != null ? _weather.SeasonNow : null);   // chậu quất, người tuyết... theo mùa (G118)
            _leaves.Spring = _look.Spring > 0f;
            _leaves.Drift(dt, paused ? 0f : _look.Petals * (_low ? 0.5f : 1f));
            Camera cam = Camera.main;
            if (cam == null) return;
            Vector3 f = cam.transform.forward, focus = cam.transform.position + f * (f.y < -0.1f ? Mathf.Min(14f, cam.transform.position.y / -f.y * 0.8f) : 9f);
            _swallows.Step(dt, paused ? 0 : _look.Swallows, focus);
            if (paused) return;
            float night = _dayNight != null ? _dayNight.Night : 0f;
            _snowFx.Fall(cam, _scenery.WindDirection * _wind, _snowing, night, dt, _low ? 0.5f : 1f);
            if (PetFeet() is Vector3 feet) _snowFx.Steps(feet, _snow, night);
        }

        /// <summary>Tuyết phủ vườn đang hiện 0..1.</summary>
        public float Snow => _snow;

        /// <summary>Lá rơi trong vườn (bụi cây bật lá khi bé chui vào).</summary>
        public GardenLeaves Leaves => _leaves;

        /// <summary>DEV: cho 1 đợt gió lùa qua vườn ngay.</summary>
        public void GustNow() => _gusts.Trigger();

        /// <summary>Tiếng lá xào xạc: to theo gió + đợt gió + chỗ bé đứng gần cây (cây trong 7 m).</summary>
        private bool _rustling;

        private void UpdateRustle(float dt, bool paused, float swell)
        {
            if ((_rustleIn -= dt) <= 0f)
            {
                _rustleIn = 0.5f;
                Vector3? feet = PetFeet();
                Camera cam = Camera.main;
                Vector3 ear = feet ?? (cam != null ? cam.transform.position + cam.transform.forward * 10f : Vector3.zero);
                float best = 99f;
                foreach (TreeSpot t in _scenery.Trees)
                {
                    float d = Mathf.Sqrt((t.Base.X - ear.x) * (t.Base.X - ear.x) + (t.Base.Z - ear.z) * (t.Base.Z - ear.z)) - t.CanopyRadius;
                    if (d < best) best = d;
                }
                _nearTrees = Mathf.Clamp01(1f - best / 7f);
            }
            if (paused)   // tắt 1 lần rồi thôi: màn đi dạo có tiếng lá riêng
            {
                if (_rustling) Sfx.Loop(LoopId.Leaves, false);
                _rustling = false;
                return;
            }
            float v = WindGusts.RustleVolume(_wind, swell, _nearTrees) * 0.5f;
            _rustling = v > 0.01f;
            Sfx.Loop(LoopId.Leaves, _rustling, v);
        }

        private void OnDisable()
        {
            Sfx.Loop(LoopId.Leaves, false);
            Shader.SetGlobalVector("_PawAIWeather", Vector4.zero);
            SeasonSky.Push(0f, 0f);
            Shader.SetGlobalVector("_PawAICloudShadow", Vector4.zero);
        }

        // ------------------------------------------------------------------ vệt nắng

        /// <summary>Chọn vài cây trong / sát vườn (gần giữa vườn trước) để nắng xiên qua tán.</summary>
        private void BuildShafts()
        {
            Shader shader = Shader.Find("PawAI/SunShaft");
            if (shader == null || !shader.isSupported) return;
            GardenLayout layout = _scenery.Terrain != null ? _scenery.Terrain.Layout : null;
            var trees = new List<TreeSpot>(_scenery.Trees);
            if (trees.Count == 0) return;
            Vector3 mid = layout != null ? new Vector3((layout.Min.X + layout.Max.X) * 0.5f, 0f, (layout.Min.Y + layout.Max.Y) * 0.5f) : Vector3.zero;
            trees.Sort((a, b) => Flat(a.Base, mid).CompareTo(Flat(b.Base, mid)));
            var rng = new System.Random(4242);
            foreach (TreeSpot t in trees)
            {
                if (_shaftSpots.Count >= MaxShafts) break;
                if (t.Kind == TreeKind.Pine) continue;
                int n = t.CanopyRadius > 1.3f ? 2 : 1;
                for (int i = 0; i < n && _shaftSpots.Count < MaxShafts; i++)
                {
                    float a = (float)rng.NextDouble() * 6.283f, r = t.CanopyRadius * (0.15f + 0.35f * (float)rng.NextDouble());
                    var c = new Vector3(t.CanopyCenter.X, t.CanopyCenter.Y, t.CanopyCenter.Z);
                    _shaftSpots.Add(new Shaft
                    {
                        Top = c + new Vector3(Mathf.Cos(a) * r, -t.CanopyRadius * 0.35f, Mathf.Sin(a) * r),
                        Width = Mathf.Clamp(t.CanopyRadius * (0.35f + 0.25f * (float)rng.NextDouble()), 0.35f, 1.3f),
                        Alpha = 0.6f + 0.4f * (float)rng.NextDouble(),
                        Ground = t.Base.Y,
                    });
                }
            }
            if (_shaftSpots.Count == 0) return;
            _shaftMat = new Material(shader) { name = "Garden_SunShaft" };
            _shaftMesh = QuadBatch.Create(transform, "SunShafts", _shaftMat, MaxShafts);
        }

        private static float Flat(System.Numerics.Vector3 a, Vector3 b) => (a.X - b.x) * (a.X - b.x) + (a.Z - b.z) * (a.Z - b.z);

        private void UpdateShafts(float dt, bool paused)
        {
            if (_shaftMesh == null) return;
            float on = paused ? 0f : _shafts;
            Light sun = _dayNight != null ? _dayNight.Sun : null;
            _shaftMat.SetFloat("_Intensity", on * 0.9f);
            if (sun != null) _shaftMat.SetColor("_Color", Color.Lerp(sun.color, Color.white, 0.25f));
            bool show = on > 0.01f && sun != null;
            _shaftMesh.Visible = show;
            if (!show) return;
            if ((_shaftIn -= dt) > 0f) return;
            _shaftIn = 0.2f;   // đổi theo camera / mặt trời (rẻ: ≤ 8 tấm)
            Camera cam = Camera.main;
            if (cam == null) return;
            Vector3 down = sun.transform.forward;   // nắng chiếu theo hướng này
            if (down.y > -0.08f) down = new Vector3(down.x, -0.08f, down.z).normalized;
            _shaftMesh.Begin();
            foreach (Shaft s in _shaftSpots)
            {
                float len = Mathf.Min(9f, (s.Top.y - s.Ground) / -down.y);
                if (len < 0.5f) continue;
                Vector3 a = s.Top, b = s.Top + down * len;
                Vector3 axis = (b - a).normalized;
                Vector3 toCam = (cam.transform.position - (a + b) * 0.5f).normalized;
                Vector3 side = Vector3.Cross(axis, toCam);
                if (side.sqrMagnitude < 1e-4f) continue;
                side.Normalize();
                Vector3 n = Vector3.Cross(side, axis);
                var col = new Color(1f, 1f, 1f, s.Alpha);
                _shaftMesh.Add(b - side * (s.Width * 0.75f), b + side * (s.Width * 0.75f), a + side * (s.Width * 0.5f), a - side * (s.Width * 0.5f),
                               new Rect(0f, 0f, 1f, 1f), col, n);
            }
            _shaftMesh.End();
        }

        // ------------------------------------------------------------------ bụi phấn trong nắng

        private void EmitMotes(float dt)
        {
            if (_motes < 0.05f || _fx == null) return;
            if ((_moteIn -= dt) > 0f) return;
            _moteIn = Mathf.Lerp(0.6f, 0.12f, _motes) * (_low ? 2f : 1f);
            Vector3 c = PetFeet() ?? (Camera.main != null ? Camera.main.transform.position + Camera.main.transform.forward * 10f : Vector3.zero);
            Vector2 r = UnityEngine.Random.insideUnitCircle * 4.5f;
            var at = new Vector3(c.x + r.x, 0f, c.z + r.y);
            at.y = GardenGround.Height(at) + UnityEngine.Random.Range(0.25f, 1.8f);
            Vector3 w = _scenery.WindDirection * (0.15f + _wind * 0.4f);
            var col = new Color(1f, 0.93f, 0.7f, 0.55f);
            _fx.Emit(new Glow
            {
                Pos = at, Vel = w + new Vector3(0f, UnityEngine.Random.Range(-0.03f, 0.05f), 0f), Color = col, EndColor = new Color(1f, 0.9f, 0.6f, 0f),
                Size = UnityEngine.Random.Range(0.012f, 0.022f), EndSize = 0.01f, Life = UnityEngine.Random.Range(2.5f, 4.5f), FadeIn = 0.4f,
                Drag = 0.4f, Opacity = 0.2f, Shape = GlowShape.Dot, Facing = GlowFacing.Camera,
            });
        }
    }

    /// <summary>Ảnh dùng chung cho không khí vườn (dựng 1 lần; có ảnh riêng ở Resources/Garden/Textures/&lt;Tên&gt;.png thì dùng ảnh đó).</summary>
    public static class AtmosphereTex
    {
        private static Texture2D _cloud, _wings, _leaf, _dragonfly;

        private static Texture2D Load(string name) => Resources.Load<Texture2D>("Garden/Textures/" + name);

        public static Texture2D CloudShadow => _cloud != null ? _cloud
            : (_cloud = Load("CloudShadow") ?? SceneryUnity.ToTexture(AtmosphereTextures.CloudShadow(), true, TextureWrapMode.Repeat));

        public static Texture2D Butterflies => _wings != null ? _wings
            : (_wings = Load("ButterflyAtlas") ?? SceneryUnity.ToTexture(AtmosphereTextures.ButterflyAtlas(), true, TextureWrapMode.Clamp));

        public static Texture2D Dragonfly => _dragonfly != null ? _dragonfly
            : (_dragonfly = Load("DragonflyAtlas") ?? SceneryUnity.ToTexture(AtmosphereTextures.DragonflyAtlas(), true, TextureWrapMode.Clamp));

        public static Texture2D Leaf => _leaf != null ? _leaf
            : (_leaf = Load("DriftLeaf") ?? SceneryUnity.ToTexture(AtmosphereTextures.DriftLeaf(), true, TextureWrapMode.Clamp));

        /// <summary>Vật liệu thẻ lá (PawAI/Foliage: màu đỉnh × ảnh, 2 mặt, xuyên sáng, ướt / bóng mây như cả vườn) với ảnh riêng, không lay gió.</summary>
        public static Material Card(string name, Texture2D tex, float cutoff = 0.4f)
        {
            Shader s = Shader.Find("PawAI/Foliage");
            if (s == null || !s.isSupported) return null;
            var m = new Material(s) { name = name };
            m.SetTexture("_LeafTex", tex);
            m.SetFloat("_Cutoff", cutoff);
            m.SetFloat("_WindScale", 0f);
            m.SetFloat("_Flutter", 0f);
            m.SetFloat("_See", 0f);   // bướm, lá rơi bay trước mặt bé vẫn hiện
            m.SetFloat("_Blossom", 0f);
            m.SetFloat("_Thin", 0f);   // cánh chuồn chuồn, lá rơi vốn mảnh: nghiêng vẫn vẽ
            m.SetFloat("_Translucency", 0.55f);
            m.SetFloat("_Wrap", 0.6f);
            return m;
        }
    }

    /// <summary>Lưới tấm động (vẽ lại mỗi khung hình, 1 lô vẽ): bướm, lá rơi, vệt nắng. Tọa độ thế giới.</summary>
    public sealed class QuadBatch
    {
        private readonly Mesh _mesh;
        private readonly MeshRenderer _renderer;
        private readonly List<Vector3> _v = new List<Vector3>();
        private readonly List<Vector3> _n = new List<Vector3>();
        private readonly List<Color> _c = new List<Color>();
        private readonly List<Vector2> _uv = new List<Vector2>();
        private readonly List<int> _t = new List<int>();
        private readonly int _max;

        private QuadBatch(Mesh mesh, MeshRenderer renderer, int max)
        {
            _mesh = mesh;
            _renderer = renderer;
            _max = max;
        }

        public static QuadBatch Create(Transform parent, string name, Material mat, int maxQuads, bool shadows = false)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
            var mesh = new Mesh { name = name };
            mesh.MarkDynamic();
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.sharedMaterial = mat;
            r.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            r.receiveShadows = true;
            return new QuadBatch(mesh, r, maxQuads);
        }

        public bool Visible
        {
            get => _renderer.enabled;
            set => _renderer.enabled = value;
        }

        public int Count => _v.Count / 4;

        /// <summary>Toạ độ các tấm tính trong khung cha (mặc định là toạ độ thế giới, hợp với vườn nằm ở gốc).</summary>
        public QuadBatch Local()
        {
            _renderer.transform.localPosition = Vector3.zero;
            _renderer.transform.localRotation = Quaternion.identity;
            return this;
        }

        public void Begin()
        {
            _v.Clear();
            _n.Clear();
            _c.Clear();
            _uv.Clear();
            _t.Clear();
        }

        /// <summary>Tấm a-b-c-d (ngược chiều kim đồng hồ nhìn từ phía `normal`): a = (uMin, vMin), b = (uMax, vMin), c = (uMax, vMax), d = (uMin, vMax).</summary>
        public void Add(Vector3 a, Vector3 b, Vector3 c, Vector3 d, Rect uv, Color color, Vector3 normal)
        {
            if (Count >= _max) return;
            int i = _v.Count;
            _v.Add(a);
            _v.Add(b);
            _v.Add(c);
            _v.Add(d);
            for (int k = 0; k < 4; k++)
            {
                _n.Add(normal);
                _c.Add(color);
            }
            _uv.Add(new Vector2(uv.xMin, uv.yMin));
            _uv.Add(new Vector2(uv.xMax, uv.yMin));
            _uv.Add(new Vector2(uv.xMax, uv.yMax));
            _uv.Add(new Vector2(uv.xMin, uv.yMax));
            _t.Add(i);
            _t.Add(i + 2);
            _t.Add(i + 1);
            _t.Add(i);
            _t.Add(i + 3);
            _t.Add(i + 2);
        }

        public void End()
        {
            _mesh.Clear();
            if (_v.Count == 0) return;
            _mesh.SetVertices(_v);
            _mesh.SetNormals(_n);
            _mesh.SetColors(_c);
            _mesh.SetUVs(0, _uv);
            _mesh.SetTriangles(_t, 0);
            _mesh.RecalculateBounds();
        }
    }
}
