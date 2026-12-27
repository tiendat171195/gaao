using System;
using System.Collections.Generic;
using PawAI.Core.Unity;
using PawAI.Garden.Scenery;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using NVec2 = System.Numerics.Vector2;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Ngày / đêm trong vườn (Phase 10.1) — chỉ là hình + tiếng, luật giờ giấc nằm ở <see cref="DayCycle"/> (C# thuần):
    ///  * nắng đổi theo giờ máy: sáng sớm cam hồng chiếu xiên, trưa trắng ấm, chiều tà vàng cam bóng đổ dài, chạng vạng tím,
    ///    đêm ánh trăng xanh; ánh sáng môi trường + sương + màu nền đổi theo, đêm bớt rực màu một chút;
    ///  * đêm: đom đóm lập lòe quanh hồ / gốc cây / ổ ngủ (thỉnh thoảng 1 con bay tới chỗ bé, bé ngước nhìn),
    ///    sao lấp lánh soi trên mặt hồ (shader PawAI/Water, 13/12), đèn nấm cạnh ổ + đèn lồng chòi ăn tự sáng, dế kêu thay chim, cú mèo xa xa;
    ///  * vào màn đấu / săn quái (Paused, dùng chung đèn + camera): ánh sáng trưa cho dễ nhìn; về vườn thì đúng giờ ngay.
    /// Bảng DEV ép giờ thì trời chuyển mượt trong khoảng 2 giây.
    /// </summary>
    public sealed class DayNightView : MonoBehaviour
    {
        private const int FireflyCount = 26;
        private static readonly Color FlyLight = new Color(0.86f, 1f, 0.3f);

        private sealed class Firefly
        {
            public Vector3 Home, Pos;
            public float Phase, Speed, Radius, BlinkRate;
        }

        private sealed class Lamp
        {
            public Renderer[] Parts;
            public Material[] Day, Glow;
            public Light Light;
            public float Intensity;
            public bool Lit;
        }

        private DayCycle _cycle;
        private Light _sun;
        private Camera _cam;
        private ColorAdjustments _color;
        private Func<PetController> _pet;
        private DayLight _shown, _goal, _applied;
        private float _sampleIn, _visitIn = 25f, _visitLeft;
        private int _visitor = -1;
        private bool _paused, _admired;
        private GlowFx _fliesFx;
        private bool _cabin;
        private Vector3 _spill, _wallLamp;
        private readonly List<Firefly> _flies = new List<Firefly>();
        private readonly List<Lamp> _lamps = new List<Lamp>();
        private Func<WeatherNow> _weather;

        /// <summary>
        /// Thời tiết bây giờ (Phase 13.3, App / vườn gắn): có mây / mưa thì nắng yếu, bóng nhạt, trời ngả xám, chim im
        /// (<see cref="WeatherService.Shade"/>). Gắn xong là đổi ngay, không chuyển dần. null = trời luôn quang.
        /// </summary>
        public Func<WeatherNow> Weather
        {
            get => _weather;
            set
            {
                _weather = value;
                if (_cycle == null || _paused) return;
                _goal = Goal();
                _shown = _goal.Clone();
                Apply(_shown);
            }
        }

        /// <summary>Đèn mặt trời của vườn (vệt nắng, bóng mây đọc hướng nắng).</summary>
        public Light Sun => _sun;

        /// <summary>0 = ngày, 1 = đêm hẳn (giá trị đang hiển thị, đã chuyển mượt). Đèn lồng trang trí đọc giá trị này.</summary>
        public float Night => _paused || _shown == null ? 0f : _shown.Night;

        /// <summary>Giờ trong ngày 0..24 (sen nở / khép theo giờ). Màn đấu: 12 giờ trưa.</summary>
        public float Hour => _paused || _goal == null ? 12f : _goal.Hour;

        private static DayNightView _live;

        /// <summary>
        /// G96: map săn quái có giờ riêng (hoàng hôn, nửa đêm...). Chỉ khi vườn đang nghỉ (<see cref="Paused"/>); mượn 6 phần ánh sáng của giờ đó, còn lại giữ
        /// sáng trưa để vẫn nhìn rõ quái. hour &lt; 0 = sáng trưa như cũ. Về vườn thì tự trả lại đúng giờ.
        /// </summary>
        public static void FightHour(float hour)
        {
            DayNightView v = _live;
            if (v == null || !v._paused || v._cycle == null) return;
            v._goal = DayCycle.Sample(v._cycle.Config.FixedHour, v._cycle.Config);
            if (hour >= 0f) v._goal.MoveToward(DayCycle.Sample(hour, v._cycle.Config), 0.6f);
            v._shown = v._goal.Clone();
            v.Apply(v._shown);
        }

        /// <summary>Vào màn đấu / săn quái: ánh sáng trưa (dễ nhìn), tắt đom đóm / đèn; ra lại thì về đúng giờ ngay, không chuyển dần.</summary>
        public bool Paused
        {
            get => _paused;
            set
            {
                if (_paused == value || _cycle == null) return;
                _paused = value;
                _goal = value ? DayCycle.Sample(_cycle.Config.FixedHour, _cycle.Config) : Goal();   // về vườn: đúng giờ + đúng trời ngay
                _shown = _goal.Clone();
                Apply(_shown);
                UpdateNightBits(0f);
            }
        }

        public void Init(DayCycle cycle, Light sun, Camera cam, ColorAdjustments color, GardenLayout layout, GardenBuildResult built,
                         Func<PetController> pet)
        {
            _cycle = cycle ?? throw new ArgumentNullException(nameof(cycle));
            _live = this;
            _sun = sun;
            _cam = cam;
            _color = color;
            _pet = pet;
            BuildFireflies(layout);
            if (built != null)
            {
                if (built.Scenery != null && built.Scenery.CabinModel)   // model nhà gỗ: cửa sổ + đèn tường
                {
                    Transform h = built.Scenery.House;
                    _cabin = true;
                    _wallLamp = h.TransformPoint(V(DressingGen.CabinWallLamp));
                    _spill = h.TransformPoint(V(DressingGen.CabinWindow)) + h.right * 0.75f;
                    _spill.y = GardenGround.Height(_spill) + 0.05f;
                }
                var warm = new Color(1f, 0.76f, 0.46f);
                bool night = GlowModel(built.NightLamp, new Vector3(0.215f, 0.7f, 0f), warm, 3.6f, 1.3f);   // đèn bão cạnh ổ ngủ
                bool hut = GlowModel(built.HutLamp, Vector3.zero, warm, 4.2f, 1.2f);                          // đèn treo cửa nhà: soi khay đồ ăn
                GlowModel(built.StoneLamp, new Vector3(0f, 0.68f, 0f), new Color(1f, 0.72f, 0.42f), 3.8f, 1.1f);   // đèn đá bên hồ
                if (built.NightLamp != null && !night)   // bản khối: đèn nấm mũ hồng ấm + chấm trắng tự sáng
                {
                    var parts = new List<Renderer>();
                    var glow = new List<Material>();
                    foreach (Transform c in built.NightLamp)
                    {
                        Renderer r = c.GetComponent<Renderer>();
                        if (r == null || c.name == "Stem") continue;
                        parts.Add(r);
                        glow.Add(MaterialFactory.Glow(c.name == "Cap" ? new Color(1.9f, 0.78f, 0.62f) : new Color(1.8f, 1.8f, 1.6f)));
                    }
                    AddLamp(built.NightLamp, parts, glow, new Vector3(0f, 0.65f, 0f), new Color(1f, 0.74f, 0.62f), 3.4f, 1.3f);
                }
                if (built.HutLamp != null && !hut)   // bản khối: đèn lồng nhỏ
                {
                    Transform core = built.HutLamp.Find("Core");
                    Renderer r = core != null ? core.GetComponent<Renderer>() : null;
                    if (r != null)
                        AddLamp(built.HutLamp, new List<Renderer> { r }, new List<Material> { MaterialFactory.Glow(new Color(2f, 1.5f, 0.7f)) },
                                Vector3.zero, new Color(1f, 0.8f, 0.5f), 4.2f, 1.2f);
                }
            }
            _goal = cycle.Light;
            _shown = _goal.Clone();   // vào vườn: đúng giờ ngay
            Apply(_shown);
            UpdateNightBits(0f);
        }

        private void Update()
        {
            if (_cycle == null) return;
            float dt = Time.deltaTime;
            if (!_paused)
            {
                _sampleIn -= dt;
                if (_sampleIn <= 0f)
                {
                    _sampleIn = 0.5f;
                    _goal = Goal();
                }
                _shown.MoveToward(_goal, 1f - Mathf.Exp(-dt / 0.7f));
                if (_applied == null || Changed(_applied, _shown)) Apply(_shown);   // trời đứng yên thì không ghi lại mỗi frame
                Sfx.Night(_shown.Night, _shown.Birds);
            }
            UpdateNightBits(dt);
        }

        // ------------------------------------------------------------------ ánh sáng

        /// <summary>Ánh sáng theo giờ, phủ mây / mưa lên nếu có thời tiết.</summary>
        private DayLight Goal()
        {
            DayLight l = _cycle.Light;
            if (_dusk && l.Night < 0.8f)   // giữ nguyên giờ (sen, chim không đổi nếp), chỉ mượn ánh sáng chập tối
            {
                l = l.Clone();
                l.MoveToward(DayCycle.Sample(DuskHour, _cycle.Config), 0.96f);
            }
            return _weather != null ? WeatherService.Shade(l, _weather()) : l;
        }

        /// <summary>Giờ mượn ánh sáng khi trời tạm sẩm: tối đủ thấy sao, còn xanh chứ chưa đen.</summary>
        private const float DuskHour = 20.5f;

        private bool _dusk;

        /// <summary>
        /// Trời tạm sẩm xuống như chập tối (26/12: đốt pháo hoa / thả đèn ban ngày thì pháo chìm trong nền trời sáng), tắt thì sáng lại.
        /// Chuyển mượt ~2 giây. Trời vốn đã tối thì không đổi gì.
        /// </summary>
        public bool Dusk
        {
            get => _dusk;
            set
            {
                if (_dusk == value) return;
                _dusk = value;
                _sampleIn = 0f;
            }
        }

        private static bool Changed(DayLight a, DayLight b) =>
            Mathf.Abs(a.SunIntensity - b.SunIntensity) > 0.002f || Mathf.Abs(a.SunYaw - b.SunYaw) > 0.05f ||
            Mathf.Abs(a.SunPitch - b.SunPitch) > 0.05f || Mathf.Abs(a.Night - b.Night) > 0.002f ||
            Rgb.Distance(a.Fog, b.Fog) > 0.002f || Rgb.Distance(a.AmbientSky, b.AmbientSky) > 0.002f ||
            Rgb.Distance(a.SunColor, b.SunColor) > 0.002f || Rgb.Distance(a.AmbientEquator, b.AmbientEquator) > 0.002f ||
            Rgb.Distance(a.AmbientGround, b.AmbientGround) > 0.002f;

        private void Apply(DayLight l)
        {
            _applied = l.Clone();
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
            RenderSettings.fogColor = C(l.Fog);
            if (_cam != null) _cam.backgroundColor = C(l.Fog);
            if (_color != null) _color.saturation.value = Mathf.Lerp(8f, -4f, l.Night);   // đêm: màu dịu như dưới trăng
            // Phase 21: vòm trời (đỉnh xanh đậm hơn chân trời), mặt nước phản chiếu trời, mây nhuộm nắng, kính / đèn sáng khi tối
            Color fog = C(l.Fog);
            Color top = C(l.SkyTop);
            Shader.SetGlobalColor("_PawAISkyHorizon", fog);
            Shader.SetGlobalColor("_PawAISkyTop", top);
            Shader.SetGlobalColor("_PawAISkyColor", Color.Lerp(fog, top, 0.55f));
            Shader.SetGlobalColor("_PawAICloudTint", C(l.CloudTint));
            Shader.SetGlobalFloat("_PawAINight", l.Night);
            SceneryUnity.NightSky(l.Night, _sun);
        }

        private static Color C(Rgb c) => new Color(c.R, c.G, c.B);

        private static Vector3 V(System.Numerics.Vector3 v) => new Vector3(v.X, v.Y, v.Z);

        /// <summary>Đom đóm, sao trên hồ, đèn tự sáng: hiện dần theo độ tối (ban ngày ẩn hẳn, không tốn gì).</summary>
        private void UpdateNightBits(float dt)
        {
            float night = Night;
            float fade = Smooth(0.15f, 0.65f, night);
            UpdateFireflies(fade, dt);
            float lampFade = Smooth(0.25f, 0.6f, night);
            foreach (Lamp l in _lamps) SetLamp(l, lampFade);
            CabinLights(lampFade);
        }

        /// <summary>Nhà lên đèn: vệt sáng từ cửa sổ hắt xuống cỏ, đèn tường cạnh cửa (kính sáng do shader, xem DressingGen.CabinGlass).</summary>
        private void CabinLights(float fade)
        {
            if (!_cabin || fade < 0.01f) return;
            var warm = new Color(1f, 0.7f, 0.38f);
            float k = fade * (0.95f + 0.05f * Mathf.Sin(Time.time * 2.7f));
            _fliesFx.Draw(new Glow { Pos = _spill, Size = 2.1f, Color = GlowFx.Hdr(warm, 0.2f * k), Shape = GlowShape.Dot, Facing = GlowFacing.Ground });
            _fliesFx.Draw(new Glow { Pos = _wallLamp, Size = 0.26f, Color = GlowFx.Hdr(warm, 1.5f * k), Shape = GlowShape.Dot });
            _fliesFx.Draw(new Glow { Pos = _wallLamp, Size = 0.62f, Color = GlowFx.Hdr(warm, 0.3f * k), Shape = GlowShape.Dot });
        }

        private static float Smooth(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }

        // ------------------------------------------------------------------ đom đóm

        private void BuildFireflies(GardenLayout layout)
        {
            _fliesFx = GlowFx.Create(transform, FireflyCount * 3 + 8);   // 23/12: chấm sáng + quầng mềm + vệt sáng hắt xuống cỏ, cả đàn 1 lượt vẽ (trước là 16 quả cầu tí hon)
            var rng = new System.Random(31);
            var homes = new List<Vector3>();
            GardenZone pond = layout.Get(ZoneType.Pond);
            if (pond != null)   // quanh hồ nhiều nhất
                for (int i = 0; i < 10; i++)
                {
                    float a = i * Mathf.PI * 2f / 10f + 0.3f;
                    homes.Add(pond.Center.ToWorld() + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * (pond.Radius + (i % 2 == 0 ? 0.8f : -0.7f)));
                }
            foreach (ZoneType z in new[] { ZoneType.Memorial, ZoneType.Memorial, ZoneType.FoodHut, ZoneType.Bed, ZoneType.Bed,
                                           ZoneType.TrainingGround, ZoneType.TrainingGround, ZoneType.Adventure })
            {
                GardenZone zone = layout.Get(z);
                if (zone != null) homes.Add(zone.Center.ToWorld() + new Vector3(Rand(rng, -2.2f, 2.2f), 0f, Rand(rng, -2.2f, 2.2f)));
            }
            while (homes.Count < FireflyCount)   // còn lại: rải trên bãi cỏ
            {
                var p = new NVec2(Rand(rng, layout.Min.X + 1.5f, layout.Max.X - 1.5f), Rand(rng, layout.Min.Y + 1.5f, layout.Max.Y - 1.5f));
                homes.Add(p.ToWorld());
            }
            for (int i = 0; i < FireflyCount; i++)
            {
                Vector3 home = homes[i];
                home.y = Mathf.Max(GardenGround.Height(home), GardenGround.WaterLevel) + Rand(rng, 0.35f, 1.5f);   // Phase 21: bay trên mặt đất / mặt hồ thật
                var f = new Firefly
                {
                    Home = home, Pos = home, Phase = Rand(rng, 0f, 10f), Speed = Rand(rng, 0.7f, 1.3f),
                    Radius = Rand(rng, 0.6f, 1.4f), BlinkRate = Rand(rng, 1.1f, 2.2f),
                };
                _flies.Add(f);
            }
        }

        private static float Rand(System.Random rng, float a, float b) => a + (float)rng.NextDouble() * (b - a);

        private void UpdateFireflies(float fade, float dt)
        {
            bool show = fade > 0.01f && !_paused;
            if (!show)
            {
                _visitor = -1;
                return;
            }
            float t = Time.time;
            UpdateVisit(fade, dt);
            for (int i = 0; i < _flies.Count; i++)
            {
                Firefly f = _flies[i];
                Vector3 goal;
                if (i == _visitor && _pet() != null)   // bay tới lượn quanh đầu bé
                {
                    Vector3 head = _pet().transform.position + Vector3.up * 1.05f;
                    goal = head + new Vector3(Mathf.Sin(t * 1.7f) * 0.35f, Mathf.Sin(t * 2.3f) * 0.12f, Mathf.Cos(t * 1.7f) * 0.35f);
                    f.Pos = Vector3.MoveTowards(f.Pos, goal, dt * 1.6f);
                    if (!_admired && Vector3.Distance(f.Pos, head) < 0.6f)
                    {
                        _admired = true;
                        PetController pet = _pet();
                        if (pet.IsFree && UnityEngine.Random.value < 0.5f) pet.Admire(f.Pos);   // không phải lần nào cũng nhảy lên (đêm cho yên)
                    }
                }
                else
                {
                    float s = f.Speed;
                    goal = f.Home + new Vector3(Mathf.Sin(t * 0.31f * s + f.Phase) * f.Radius,
                                                Mathf.Sin(t * 0.7f * s + f.Phase * 2f) * 0.25f,
                                                Mathf.Cos(t * 0.23f * s + f.Phase * 3f) * f.Radius);
                    f.Pos = Vector3.MoveTowards(f.Pos, goal, dt * 1.2f);
                }
                // lập lòe: phần lớn thời gian mờ, thỉnh thoảng lóe sáng
                float blink = Mathf.Pow(Mathf.Max(0f, Mathf.Sin(t * f.BlinkRate + f.Phase)), 3f);
                float k = fade * (0.16f + 0.84f * blink);
                _fliesFx.Draw(new Glow { Pos = f.Pos, Size = 0.1f + 0.05f * blink, Color = GlowFx.Hdr(FlyLight, 2.6f * k), Shape = GlowShape.Dot });
                _fliesFx.Draw(new Glow { Pos = f.Pos, Size = 0.75f, Color = GlowFx.Hdr(FlyLight, 0.2f * k), Shape = GlowShape.Dot });
                float floor = Mathf.Max(GardenGround.Height(f.Pos), GardenGround.WaterLevel), up = f.Pos.y - floor;
                if (up < 1.1f)   // bay thấp: cỏ / mặt hồ bên dưới hắt sáng
                    _fliesFx.Draw(new Glow { Pos = new Vector3(f.Pos.x, floor + 0.05f, f.Pos.z), Size = 1.2f + up * 0.6f, Color = GlowFx.Hdr(FlyLight, 0.17f * k * (1.1f - up)), Shape = GlowShape.Dot, Facing = GlowFacing.Ground });
            }
        }

        /// <summary>Đêm hẳn: cứ 20–40 giây 1 con đom đóm bay tới lượn quanh đầu bé ~8 giây, bé rảnh thì ngước nhìn.</summary>
        private void UpdateVisit(float fade, float dt)
        {
            PetController pet = _pet();
            if (_visitor >= 0)
            {
                _visitLeft -= dt;
                if (_visitLeft <= 0f || pet == null) _visitor = -1;
                return;
            }
            if (pet == null || fade < 0.9f) return;
            _visitIn -= dt;
            if (_visitIn > 0f) return;
            _visitIn = UnityEngine.Random.Range(20f, 40f);
            _visitor = UnityEngine.Random.Range(0, _flies.Count);
            _visitLeft = 8f;
            _admired = false;
        }

        // ------------------------------------------------------------------ đèn tự sáng (nấm cạnh ổ, đèn lồng chòi ăn)

        /// <summary>Đèn là model có phần "Glow" (bóng thủy tinh / ô giấy): tối thì phần đó tự sáng màu lửa ấm + đèn điểm. false = không có phần đó.</summary>
        private bool GlowModel(Transform lamp, Vector3 at, Color light, float range, float intensity)
        {
            Transform part = PropModels.FindPart(lamp, "Glow");
            if (part == null) return false;
            var parts = new List<Renderer>(part.GetComponentsInChildren<Renderer>(true));
            if (parts.Count == 0) return false;
            var glow = new List<Material>();
            for (int i = 0; i < parts.Count; i++) glow.Add(MaterialFactory.Glow(new Color(1.75f, 1.12f, 0.5f)));
            AddLamp(lamp, parts, glow, at, light, range, intensity);
            return true;
        }

        private void AddLamp(Transform root, List<Renderer> parts, List<Material> glow, Vector3 lightOffset, Color color, float range, float intensity)
        {
            var lamp = new Lamp
            {
                Parts = parts.ToArray(),
                Day = new Material[parts.Count],
                Glow = glow.ToArray(),
                Intensity = intensity,
            };
            for (int i = 0; i < parts.Count; i++) lamp.Day[i] = parts[i].sharedMaterial;
            var lg = new GameObject("Light");
            lg.transform.SetParent(root, false);
            lg.transform.localPosition = lightOffset;
            lamp.Light = lg.AddComponent<Light>();
            lamp.Light.type = LightType.Point;
            lamp.Light.color = color;
            lamp.Light.range = range;
            lamp.Light.shadows = LightShadows.None;
            lamp.Light.intensity = 0f;
            lamp.Light.enabled = false;
            _lamps.Add(lamp);
        }

        /// <summary>Tối dần thì đèn điểm sáng dần; đủ tối thì "bật đèn" (đổi sang vật liệu tự sáng), sáng ra thì tắt.</summary>
        private static void SetLamp(Lamp l, float fade)
        {
            float k = l.Intensity * fade * (0.94f + 0.06f * Mathf.Sin(Time.time * 3.1f));   // ánh đèn hơi lung linh
            l.Light.intensity = k;
            l.Light.enabled = k > 0.02f;
            bool lit = l.Lit ? fade > 0.25f : fade > 0.35f;   // ngưỡng lệch nhau: không nhấp nháy khi ở sát ngưỡng
            if (lit == l.Lit) return;
            l.Lit = lit;
            for (int i = 0; i < l.Parts.Length; i++)
                if (l.Parts[i] != null) l.Parts[i].sharedMaterial = lit ? l.Glow[i] : l.Day[i];
        }
    }
}
