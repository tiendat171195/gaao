using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading.Tasks;
using PawAI.Core.Unity;
using PawAI.Garden.Scenery;
using PawAI.Garden.View;
using UnityEngine;
using UnityEngine.Rendering;
using NVec3 = System.Numerics.Vector3;
using NVec4 = System.Numerics.Vector4;

namespace PawAI.Battle.View
{
    /// <summary>
    /// Sân đấu 3D của trận Leo tháp (GDD G63; Dat 22/12: "Cảnh trong trận leo tháp cũng phải đẹp và hiệu ứng nhiều"): lưới từ <see cref="TowerArenaScenery"/>
    /// theo nhóm tầng, đèn + trời + sương mượn của vườn (<see cref="TowerRig"/>), trả lại khi xong.
    ///  * Lưới dựng ở luồng nền ngay lúc bấm Đánh / xem thẻ kết quả (<see cref="Prepare"/>), vào trận chỉ còn đẩy lên máy vẽ.
    ///  * "Đèn" của hiệu ứng là số trong shader, không phải đèn thật: 1 sóng sáng chạy trên mặt sân (<see cref="Wave"/>), 1 đèn điểm rẻ (<see cref="Light"/>),
    ///    ấn giữa sân bừng theo màu hệ (<see cref="Runes"/>), cả sân tối + nhuộm màu (<see cref="Mood"/>), trùm nổi giận / thua (<see cref="Rage"/>, <see cref="Gloom"/>).
    ///  * Vật cao nằm giữa máy quay và sân tự lún xuống để không che bé.
    /// Hạt, tia, pháo hoa ở TowerArenaFx.cs; sân 1vs1 (sới hội làng, không phải tầng tháp) ở TowerArenaCourt.cs. Chỉ là hình, không đọc / ghi luật trận.
    /// </summary>
    public sealed partial class TowerArena : MonoBehaviour
    {
        /// <summary>Tầm nhìn xa (m): trời vẽ cách máy 118 m.</summary>
        private const float Far = 170f;

        /// <summary>Sóng / đèn / ấn rọi lên đá sáng tối đa bao nhiêu (HDR). Quá mức này thì Bloom phủ trắng cả sân, không còn thấy bé.</summary>
        private const float WaveTop = 2.2f, SpotTop = 1.5f, RuneTop = 1.5f;

        private static readonly NVec3 MoteBox = new NVec3(17f, 7f, 17f);
        private static readonly NVec4 RageHue = new NVec4(1f, 0.2f, 0.14f, 1f), GloomHue = new NVec4(0.5f, 0.62f, 1f, 1f);

        private sealed class Built
        {
            public TowerArenaScene Scene;
            public MeshData Sky, Heaven;
        }

        /// <summary>1 trong 8 cung vật cảnh quanh sân, hoặc cổng lên tầng (`Also` = màng sáng trong cổng).</summary>
        private sealed class Sector
        {
            public MeshRenderer View, Also;
            public Vector3 Dir;
            public float Down;
            public bool Away;
        }

        /// <summary>Sóng sáng (bán kính From → To) hoặc đèn điểm (bán kính To). Age &lt; 0 = chưa tới lượt.</summary>
        private struct Pulse
        {
            public Vector3 At;
            public Color Color;
            public float From, To, Width, Power, Life, Age;

            public float T => Mathf.Clamp01(Age / Life);
            public float Radius => Mathf.Lerp(From, To, 1f - (1f - T) * (1f - T));
        }

        private static Task<Built> _ahead;
        private static string _aheadKey;

        private Camera _cam;
        private TowerRig _rig;
        private GlowFx _g;
        private int _theme;
        private bool _low;
        private TowerArenaLook _look;
        private TowerAir _base;
        private Transform _sky, _spin;
        private float _spinYaw, _spinAngle, _clock, _calm = 1f;
        private readonly Sector[] _sectors = new Sector[TowerArenaScene.SectorCount];
        private Sector _gate;
        private readonly List<Material> _mats = new List<Material>();
        private readonly List<GameObject> _built = new List<GameObject>();
        private Material _door, _runes, _cards;
        private readonly List<Pulse> _waves = new List<Pulse>(), _spots = new List<Pulse>();

        private float _runeFull = 1f, _runeRest = 0.1f, _runeT, _runeLife = 1f, _runePower, _runeTint, _doorNow = 0.15f, _doorTo = 0.15f, _flare, _flash;
        private Color _runeColor = Color.white;
        private NVec4 _moodHue = NVec4.One;
        private float _moodDim, _moodTint, _moodLeft, _moodK, _rage, _rageTo, _gloom, _gloomTo, _fight, _fightTo;

        /// <summary>Nhóm tầng 0..9 (sân 1vs1: <see cref="DuelCourt.Theme"/>).</summary>
        public int Theme => _theme;

        /// <summary>Máy yếu: bớt hạt, bỏ bóng đổ.</summary>
        public bool Low => _low;

        /// <summary>Tâm sân, chân cổng lên tầng, hướng từ sân ra cổng (toạ độ cảnh).</summary>
        public Vector3 Center => transform.position;
        public Vector3 GateAt { get; private set; }
        public Vector3 GateDir { get; private set; }

        /// <summary>Màu sáng riêng của chủ đề (HDR): ấn giữa sân, cổng.</summary>
        public Color Glow { get; private set; }

        /// <summary>1 trong 8 nút thoi trên mặt sân (chỗ cột sáng mọc lên).</summary>
        public Vector3 Node(int k)
        {
            float a = Mathf.Atan2(GateDir.z, GateDir.x) + (k + 0.5f) / 8f * 2f * Mathf.PI;
            return Center + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 3.55f;
        }

        // ------------------------------------------------------------------ dựng

        private static TowerArenaSpec SpecOf(TowerFloor f, DuelSimulation sim, int me)
        {
            var s = new TowerArenaSpec { Theme = f.Theme.Index, Floor = f.Number, Boss = f.Boss, Radius = sim.Config.ArenaRadius, GateAngle = TowerDuelCam.GateAngle(sim, me) };
            foreach (ArenaObstacle o in sim.Pillars) s.Pillars.Add(new NVec3(o.X, o.Y, o.Radius));
            foreach (DuelPatch p in sim.Patches)
                if (p.Fixed) (p.Kind == DuelHazard.Swamp ? s.Pools : s.Lamps).Add(new NVec3(p.X, p.Y, p.Radius));
            return s;
        }

        private static string KeyOf(TowerArenaSpec s)
        {
            var b = new StringBuilder();
            void Add(float v) => b.Append(v.ToString("0.000", CultureInfo.InvariantCulture)).Append(' ');
            Add(s.Theme);
            Add(s.Floor);
            Add(s.Boss ? 1f : 0f);
            Add(s.Radius);
            Add(s.GateAngle);   // màu cờ hội tô sau khi dựng nên không tính vào đây
            foreach (List<NVec3> l in new[] { s.Pillars, s.Pools, s.Lamps })
            {
                b.Append('|');
                foreach (NVec3 v in l)
                {
                    Add(v.X);
                    Add(v.Y);
                    Add(v.Z);
                }
            }
            return b.ToString();
        }

        private static Built Make(TowerArenaSpec spec) => spec.IsCourt
            ? new Built { Scene = TowerArenaScenery.Build(spec), Sky = TowerArenaScenery.CourtSky(), Heaven = TowerArenaScenery.CourtHeaven((CourtLight)spec.Floor) }
            : new Built { Scene = TowerArenaScenery.Build(spec), Sky = TowerArenaScenery.Sky(spec.Theme), Heaven = TowerArenaScenery.Heaven(spec.Theme) };

        /// <summary>Dựng lưới sân + quái của tầng ở luồng nền (gọi lúc bấm Đánh, lúc hiện thẻ kết quả). `sim` = trận mẫu của tầng: chỉ đọc chỗ đứng + đồ của luật bãi.</summary>
        public static void Prepare(TowerFloor f, DuelSimulation sim)
        {
            MonsterSculpt.Warm(f);
            if (f == null || sim == null || !TowerMats.Ready) return;
            Ahead(SpecOf(f, sim, 0));
        }

        private static void Ahead(TowerArenaSpec spec)
        {
            string key = KeyOf(spec);
            if (_ahead != null && key == _aheadKey) return;
            _aheadKey = key;
            _ahead = Task.Run(() => Make(spec));
        }

        /// <summary>Lấy lưới đã dựng trước (đúng đề bài), không có thì dựng ngay.</summary>
        private static Built Take(TowerArenaSpec spec)
        {
            Task<Built> job = _aheadKey == KeyOf(spec) ? _ahead : null;
            _ahead = null;
            _aheadKey = null;
            try
            {
                if (job != null) return job.Result;
            }
            catch (AggregateException e)
            {
                Debug.LogWarning("[PawAI] Dựng trước sân tháp lỗi, dựng lại: " + e.InnerException);
            }
            return Make(spec);
        }

        /// <summary>Dựng sân; thiếu shader / lỗi → null (DuelScene dùng bãi cũ).</summary>
        public static TowerArena Create(Transform parent, Camera cam, TowerFloor f, DuelSimulation sim, int me, GlowFx glow) => Create(parent, cam, SpecOf(f, sim, me), glow);

        private static TowerArena Create(Transform parent, Camera cam, TowerArenaSpec spec, GlowFx glow)
        {
            if (cam == null || !TowerMats.Ready) return null;
            var go = new GameObject("TowerArena");
            go.transform.SetParent(parent, false);
            var a = go.AddComponent<TowerArena>();
            a._g = glow;
            try
            {
                a.Build(cam, spec);
                return a;
            }
            catch (Exception e)
            {
                Debug.LogError("[PawAI] Dựng sân tháp lỗi, trận dùng bãi cũ. " + e);
                a.Release();
                Destroy(go);
                return null;
            }
        }

        private void Build(Camera cam, TowerArenaSpec spec)
        {
            Built made = Take(spec);
            TowerArenaScene s = made.Scene;
            s.Dye(spec.FlagMine, spec.FlagFoe);
            _cam = cam;
            _court = spec.IsCourt;
            _theme = _court ? DuelCourt.Theme : Mathf.Clamp(spec.Theme, 0, TowerArenaLook.Count - 1);
            _low = TowerMats.LowEnd;
            _look = _court ? DuelCourt.Look((CourtLight)spec.Floor) : TowerArenaLook.Of(_theme);
            _calm = _look.Fight * _look.Fight;   // đá sáng màu thì cùng 1 đèn đã chói hơn
            _base = AirOf(_look, spec.GateAngle);
            GateAt = Center + TowerMats.V(s.GatePos);
            GateDir = new Vector3(Mathf.Cos(s.GateAngle), 0f, Mathf.Sin(s.GateAngle));
            Glow = TowerMats.Hdr(_look.GlowA, _look.PowerA);
            _rig = new TowerRig(cam);
            GlowFx.Tone(0.86f, 0.6f, Center.y, 1.5f);
            cam.nearClipPlane = 0.3f;
            cam.farClipPlane = Far;

            // trời đi theo máy quay, quay mặt trước về phía cổng
            _sky = new GameObject("Sky").transform;
            _sky.SetParent(transform, false);
            _sky.rotation = Quaternion.LookRotation(GateDir);
            Add(made.Sky, _sky, _ => SceneryUnity.CloudMat);
            Material heaven = Own(TowerMats.Flow(3));
            heaven.SetFloat("_Fogless", 1f);
            Add(made.Heaven, _sky, _ => heaven);

            Material stone = Own(TowerMats.Stone(false));
            Material Solid(SceneryMat k) => k == SceneryMat.Solid ? stone : SceneryUnity.Mat(k);
            ShadowCastingMode cast = _low ? ShadowCastingMode.Off : ShadowCastingMode.On;
            Add(s.Ground, transform, Solid, ShadowCastingMode.Off, true);
            Add(s.Low, transform, Solid, cast, true);
            Add(s.Plants, transform, Solid, ShadowCastingMode.Off, true);
            Add(s.Far, transform, Solid, ShadowCastingMode.Off, true);
            _gate = new Sector { View = Add(s.Gate, transform, Solid, cast, true), Dir = GateDir };
            for (int i = 0; i < _sectors.Length; i++)
            {
                float a = (i + 0.5f) / _sectors.Length * 2f * Mathf.PI;
                MeshRenderer r = Add(s.Sectors[i], transform, Solid, cast, true);
                if (r != null) _sectors[i] = new Sector { View = r, Dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) };
            }
            MeshRenderer spin = Add(s.Spin, transform, Solid, cast, true);
            if (spin != null)
            {
                _spin = spin.transform;
                _spin.localPosition = TowerMats.V(s.SpinPos);
                _spinYaw = s.SpinYaw;
            }
            if (_court) BuildCourt(s, Solid, cast);

            Material water = Own(new Material(SceneryUnity.Mat(SceneryMat.Water)) { name = "Tower_Water" });
            water.SetColor("_ShallowColor", Prim.Hex(_look.WaterShallow));
            water.SetColor("_DeepColor", Prim.Hex(_look.WaterDeep));
            water.SetColor("_FoamColor", Prim.Hex(_look.WaterFoam));
            water.SetFloat("_WaveStrength", _look.WaterWave);
            Add(s.Water, transform, _ => water);
            Material flow = Own(TowerMats.Flow(s.FlowKind == TowerFlowKind.Clouds ? 1 : 0));
            TowerMats.Colors(flow, TowerArenaLook.Linear(_look.FlowA, _look.FlowPower), TowerArenaLook.Linear(_look.FlowB), TowerArenaLook.Linear(_look.FlowC));
            flow.SetFloat("_Scale", _look.FlowScale);
            flow.SetFloat("_Speed", _look.FlowSpeed);
            Add(s.Flow, transform, _ => flow);
            _door = Own(TowerMats.Flow(2, _doorNow));
            TowerMats.Colors(_door, TowerArenaLook.Linear(_look.GlowA, _look.PowerA * 1.1f), TowerArenaLook.Linear(_look.GlowA, 0.55f), TowerArenaLook.Linear(_look.SkyTop, 0.8f));
            _gate.Also = Add(s.GateDoor, transform, _ => _door);
            _runes = Own(TowerMats.Flow(4, _runeRest));
            _runes.SetVector("_ColA", Vector4.zero);
            Add(s.Runes, transform, _ => _runes);
            Material falls = Own(TowerMats.Flow(5));
            TowerSpire.FallColors(_theme, out NVec4 hot, out NVec4 mid, out NVec4 dark);
            TowerMats.Colors(falls, hot, mid, dark);
            Add(s.Falls, transform, _ => falls);
            _cards = Own(TowerMats.Flow(3));
            _cards.SetFloat("_SinkFrom", spec.Radius + 0.4f);
            Add(s.Cards, transform, _ => _cards);

            NVec3 at = TowerMats.N(Center + GateDir * 2f + Vector3.up * 2.2f);
            MoteLayer[] layers = _court ? DuelCourt.MotesOf((CourtLight)spec.Floor) : TowerMotes.Of(_theme);
            for (int i = 0; i < layers.Length; i++)
            {
                Material m = Own(TowerMats.Motes());
                TowerMats.SetMotes(m, layers[i], at, MoteBox, 5f, 1f);
                MeshRenderer r = TowerMats.SpawnMotes(transform, m, _low ? 110 : 260, 3 + i);
                if (r != null) _built.Add(r.gameObject);
            }
            BuildFx(s);
        }

        private Material Own(Material m)
        {
            _mats.Add(m);
            return m;
        }

        private MeshRenderer Add(MeshData d, Transform at, Func<SceneryMat, Material> mat, ShadowCastingMode shadows = ShadowCastingMode.Off, bool lit = false)
        {
            if (d == null || d.IsEmpty) return null;
            MeshRenderer r = TowerMats.Spawn(d, at, d.Name, mat, shadows);
            if (r == null) return null;
            r.receiveShadows = lit;
            _built.Add(r.gameObject);
            return r;
        }

        /// <summary>Bảng màu của chủ đề → trời + đèn. Góc nắng tính theo hướng cổng (bảng màu viết cho cổng ở 38°) nên nhìn từ máy quay lúc nào cũng như nhau.</summary>
        private static TowerAir AirOf(TowerArenaLook l, float gate)
        {
            NVec4 C(string hex, float power = 1f) => TowerArenaLook.Linear(hex, power);
            return new TowerAir
            {
                Sun = C(l.Sun, l.SunPower), SunDir = TowerMats.N(Quaternion.Euler(l.SunPitch, l.SunYaw + 38f - gate * Mathf.Rad2Deg, 0f) * Vector3.forward), Shadow = l.Shadow, AmbSky = C(l.AmbSky), AmbSide = C(l.AmbSide),
                AmbGround = C(l.AmbGround), Fog = C(l.Fog), FogStart = l.FogStart, FogEnd = l.FogEnd, SkyTop = C(l.SkyTop), SkyLow = C(l.SkyLow), Cloud = C(l.Cloud), Night = l.Night,
                Wind = l.Wind, GlowA = C(l.GlowA, l.PowerA), GlowB = C(l.GlowB, l.PowerB), Mist = C(l.Mist), MistRange = new NVec3(l.MistTop, l.MistDepth, l.MistMax),
            };
        }

        /// <summary>Thân 2 bé chịu được bao nhiêu sáng chồng lên trước khi cháy trắng (<see cref="GlowFx.Protect"/>): nền sa mạc, tuyết vốn đã sáng nên chịu ít hơn.</summary>
        public float GlowRoom => 0.8f + 2.6f * _look.Fight;

        /// <summary>Trả đèn, trời, sương, máy quay NGAY (bản đồ tháp / vườn mở liền sau đó sẽ nhớ trạng thái lúc này).</summary>
        public void Release()
        {
            if (_rig == null) return;   // đã trả: sân của tầng kế có thể đang dùng rồi
            GlowFx.Tone();
            _rig.Restore();
            _rig = null;
        }

        private void OnDestroy()
        {
            Release();
            FreeCourt();
            foreach (GameObject g in _built) TowerMats.FreeMeshes(g);
            foreach (Material m in _mats)
                if (m != null) Destroy(m);
        }

        // ------------------------------------------------------------------ lệnh từ trận

        /// <summary>Sóng sáng chạy trên mặt sân từ `at`, bán kính tới `to` trong `life` giây. Nhiều sóng cùng lúc: sóng mạnh nhất rọi lên đá, còn lại vẽ vòng.</summary>
        public void Wave(Vector3 at, Color hdr, float to, float life, float power = 1f, float width = 0.7f, float delay = 0f, float from = 0.3f)
        {
            if (_waves.Count > 7) _waves.RemoveAt(0);
            _waves.Add(new Pulse { At = at, Color = hdr, From = from, To = to, Width = width, Power = power, Life = Mathf.Max(0.05f, life), Age = -delay });
        }

        /// <summary>Đèn điểm chớp lên đá quanh `at` rồi tắt dần (mạnh nhất thì được rọi).</summary>
        public void Light(Vector3 at, Color hdr, float radius, float life, float power = 1f)
        {
            if (_spots.Count > 7) _spots.RemoveAt(0);
            _spots.Add(new Pulse { At = at, Color = hdr, To = radius, Power = power, Life = Mathf.Max(0.05f, life) });
        }

        /// <summary>Ấn trên mặt sân bừng lên `power` lần, ngả sang màu `hdr` (tint 0..1), dịu dần trong `life` giây.</summary>
        public void Runes(Color hdr, float tint, float power, float life)
        {
            float now = RuneK;
            if (now * _runePower > power * 1.05f) return;   // đang bừng mạnh hơn
            _runeColor = hdr;
            _runeTint = tint;
            _runePower = power;
            _runeLife = Mathf.Max(0.05f, life);
            _runeT = _runeLife;
        }

        private float RuneK
        {
            get
            {
                float k = Mathf.Clamp01(_runeT / _runeLife);
                return k * k * (3f - 2f * k);
            }
        }

        /// <summary>Đang đánh: sân sáng màu tối bớt cho 2 bé + hiệu ứng nổi lên; ra trận / thắng thì sáng đủ.</summary>
        public void Battle(bool on) => _fightTo = on ? 1f : 0f;

        /// <summary>Ấn giữa sân sáng lên hẳn (đầu trận sân còn "ngủ").</summary>
        public void Ignite() => _runeRest = _runeFull;

        /// <summary>Cả sân tối đi `dim` và ngả màu `hdr` trong `hold` giây (Tuyệt chiêu, né chuẩn).</summary>
        public void Mood(Color hdr, float dim, float tint, float hold)
        {
            if (_moodLeft > 0f && dim + tint < _moodDim + _moodTint) return;
            _moodHue = Hue(hdr);
            _moodDim = dim;
            _moodTint = tint;
            _moodLeft = hold;
        }

        /// <summary>Trùm sang giai đoạn 2 / nổi giận: sân ngả đỏ tới hết trận (0..1).</summary>
        public void Rage(float amount) => _rageTo = Mathf.Max(_rageTo, amount);

        /// <summary>Bé thua: sân nguội đi, đèn dịu (0..1).</summary>
        public void Gloom(float amount)
        {
            _gloomTo = amount;
            _rageTo = 0f;
            _runeRest = _runeFull * Mathf.Lerp(1f, 0.25f, amount);
        }

        /// <summary>Hết giận (trùm gục).</summary>
        public void Calm() => _rageTo = 0f;

        /// <summary>Trời chớp loé (sét, chiêu lớn).</summary>
        public void Flash(float amount) => _flash = Mathf.Max(_flash, amount);

        /// <summary>Lửa, đèn quanh sân bùng lên rồi dịu lại.</summary>
        public void Flare(float amount = 1f) => _flare = Mathf.Max(_flare, amount);

        /// <summary>Cổng lên tầng mở sáng (thắng).</summary>
        public void OpenGate() => _doorTo = 1.25f;

        // ------------------------------------------------------------------ mỗi khung hình

        /// <summary>DuelScene gọi cuối LateUpdate, sau khi đặt máy quay (vườn đang nghỉ nhưng vẫn ghi biến gió / trời mỗi khung hình).</summary>
        public void Frame(float dt)
        {
            if (_rig == null || _cam == null) return;
            _clock += dt;
            Transform eye = _cam.transform;
            Vector3 look = eye.forward;
            bool sky = look.y > -0.52f;   // góc đánh nhìn xuống sâu: trời ngoài khung, khỏi vẽ
            if (_sky.gameObject.activeSelf != sky) _sky.gameObject.SetActive(sky);
            if (sky) _sky.position = eye.position;
            look.y = 0f;
            TickSectors(look.sqrMagnitude > 1e-4f ? look.normalized : GateDir, dt);
            if (_spin != null)
            {
                _spinAngle = Mathf.Repeat(_spinAngle + dt * 42f * (0.5f + _look.Wind), 360f);
                _spin.localRotation = Quaternion.Euler(0f, _spinYaw, 0f) * Quaternion.Euler(0f, 0f, _spinAngle);
            }
            if (_court) TickCourt(dt);
            TickFx(dt);
            TickAir(dt);
            TickWaves(dt);
        }

        /// <summary>Cung (và cổng) nằm phía máy quay thì lún xuống rồi chỉ còn đổ bóng; ra khỏi tầm che thì mọc lại. Lửa + quầng sáng tắt theo cung của nó.</summary>
        private void TickSectors(Vector3 look, float dt)
        {
            bool moved = false;
            foreach (Sector s in _sectors) moved |= Sink(s, look, dt);
            Sink(_gate, look, dt);
            if (!moved) return;
            float D(int i) => _sectors[i]?.Down ?? 0f;
            _cards.SetVector("_SinkA", new Vector4(D(0), D(1), D(2), D(3)));
            _cards.SetVector("_SinkB", new Vector4(D(4), D(5), D(6), D(7)));
        }

        /// <summary>true = vừa nhích.</summary>
        private bool Sink(Sector s, Vector3 look, float dt)
        {
            if (s == null || s.View == null) return false;
            float front = -Vector3.Dot(s.Dir, look);
            s.Away = front > (s.Away ? 0.24f : 0.36f);
            float to = s.Away ? 1f : 0f;
            if (_clock < 0.1f) s.Down = to;   // khung hình đầu: đặt ngay
            else if (Mathf.Approximately(s.Down, to)) return false;
            else s.Down = Mathf.MoveTowards(s.Down, to, dt * 3.2f);
            bool gone = s.Down >= 1f;
            var at = new Vector3(0f, gone ? 0f : -6f * s.Down * s.Down, 0f);
            s.View.transform.localPosition = at;
            if (_low) s.View.enabled = !gone;
            else s.View.shadowCastingMode = gone ? ShadowCastingMode.ShadowsOnly : ShadowCastingMode.On;
            if (s.Also == null) return true;
            s.Also.transform.localPosition = at;
            s.Also.enabled = !gone;
            return true;
        }

        /// <summary>Chỗ này thuộc cung đang lún (không phun tàn lửa vào mặt máy quay).</summary>
        private bool Hidden(Vector3 at) => _sectors[TowerArenaScene.SectorOf(at.x - Center.x, at.z - Center.z)]?.Away == true;

        private void TickAir(float dt)
        {
            _moodLeft -= dt;
            _moodK = Mathf.MoveTowards(_moodK, _moodLeft > 0f ? 1f : 0f, dt * (_moodLeft > 0f ? 9f : 2.8f));
            _rage = Mathf.MoveTowards(_rage, _rageTo, dt * 1.4f);
            _gloom = Mathf.MoveTowards(_gloom, _gloomTo, dt * 0.9f);
            _fight = Mathf.MoveTowards(_fight, _fightTo, dt * 1.3f);
            _flash = Mathf.MoveTowards(_flash, 0f, dt * 4.5f);
            _flare = Mathf.MoveTowards(_flare, 0f, dt * 1.1f);
            _doorNow = Mathf.MoveTowards(_doorNow, _doorTo, dt * 1.5f);
            _runeT = Mathf.Max(0f, _runeT - dt);

            TowerAir a = _base;
            float tint = _moodTint * _moodK, dark = (1f - 0.68f * _moodDim * _moodK) * (1f - 0.4f * _gloom) * Mathf.Lerp(1f, _look.Fight, _fight);
            NVec4 Lit(NVec4 c, float k) => Dye(Dye(Dye(c, RageHue, 0.42f * _rage * k), GloomHue, 0.5f * _gloom * k), _moodHue, 0.6f * tint * k) * dark;
            a.Sun = Lit(a.Sun, 1f);
            a.AmbSky = Lit(a.AmbSky, 1f);
            a.AmbSide = Lit(a.AmbSide, 1f);
            a.AmbGround = Lit(a.AmbGround, 1f);
            a.Fog = Lit(a.Fog, 1.2f);
            a.SkyTop = Lit(a.SkyTop, 1f);
            a.SkyLow = Lit(a.SkyLow, 1.1f);
            a.Cloud = Lit(a.Cloud, 1f);
            a.GlowA = Dye(Dye(a.GlowA, RageHue, 0.7f * _rage), _moodHue, 0.75f * tint) * ((1f + 0.7f * tint) * (1f - 0.45f * _gloom));
            a.GlowB = Dye(Dye(a.GlowB, RageHue, 0.4f * _rage), _moodHue, 0.55f * tint) * ((1f + 0.4f * tint) * (1f - 0.45f * _gloom));
            if (_flash > 0.01f) a.GlowB += new NVec4(1.5f, 1.9f, 2.6f, 0f) * _flash;   // chớp hắt lên mặt đá, trong biển mây
            _rig.Apply(a, _flash * 0.7f);

            float rune = RuneK;
            float burst = _runePower * rune;
            _runes.SetFloat("_Level", Mathf.Max(0f, _runeRest * (0.94f + 0.06f * Mathf.Sin(_clock * 2.1f)) + burst / (1f + burst / RuneTop)));
            float dye = Mathf.Max(_runeTint * rune, 0.7f * _rage * (1f - _runeTint * rune));
            Color c = _runeTint * rune >= 0.7f * _rage ? _runeColor : new Color(2.6f, 0.4f, 0.28f);
            _runes.SetVector("_ColA", new Vector4(c.r, c.g, c.b, dye));
            _door.SetFloat("_Level", _doorNow * (0.95f + 0.05f * Mathf.Sin(_clock * 3f)));
            _cards.SetFloat("_Level", (1f + 0.75f * _flare) * (1f - 0.35f * _gloom));
        }

        /// <summary>Tới lượt từng nhịp sáng: mạnh nhất đưa vào shader đá, sóng còn lại vẽ vòng sáng thường.</summary>
        private void TickWaves(float dt)
        {
            int w = Tick(_waves, dt, out float wk), s = Tick(_spots, dt, out float sk);
            for (int i = 0; i < _waves.Count; i++)
            {
                Pulse p = _waves[i];
                if (i == w || p.Age < 0f || _g == null) continue;
                _g.Draw(new Glow { Pos = p.At + Vector3.up * 0.04f, Size = p.Radius * 2f / 0.74f, Color = GlowFx.Hdr(Soft(p.Color, Strength(p), WaveTop), 0.35f), Shape = GlowShape.Ring, Facing = GlowFacing.Ground });
            }
            if (w >= 0) TowerRig.Wave(_waves[w].At, _waves[w].Radius, 1f, Soft(_waves[w].Color, wk, WaveTop * _calm), _waves[w].Width);
            else TowerRig.Wave(Vector3.zero, 0f, 0f, Color.black, 1f);
            if (s >= 0) TowerRig.Spot(_spots[s].At, _spots[s].To, Soft(_spots[s].Color, sk, SpotTop * _calm));
            else TowerRig.Spot(Vector3.zero, 0f, Color.black);
        }

        private static float Strength(in Pulse p) => p.Power * (1f - p.T * p.T);

        /// <summary>Nén độ sáng: giữ sắc của `c`, kênh lớn nhất tiến dần tới `top` chứ không vượt (chiêu lớn vẫn sáng hơn chiêu nhỏ).</summary>
        private static Color Soft(Color c, float k, float top)
        {
            float m = Mathf.Max(c.r, Mathf.Max(c.g, c.b)) * k;
            return GlowFx.Hdr(c, k / (1f + Mathf.Max(0f, m) / top));
        }

        private static int Tick(List<Pulse> l, float dt, out float best)
        {
            int at = -1;
            best = 0.02f;
            for (int i = l.Count - 1; i >= 0; i--)
            {
                Pulse p = l[i];
                p.Age += dt;
                if (p.Age >= p.Life)
                {
                    l.RemoveAt(i);
                    if (at > i) at--;
                    continue;
                }
                l[i] = p;
                if (p.Age < 0f || Strength(p) <= best) continue;
                best = Strength(p);
                at = i;
            }
            return at;
        }

        /// <summary>Sắc của 1 màu HDR: thành phần lớn nhất = 1.</summary>
        private static NVec4 Hue(Color c)
        {
            float m = Mathf.Max(0.001f, Mathf.Max(c.r, Mathf.Max(c.g, c.b)));
            return new NVec4(c.r / m, c.g / m, c.b / m, 1f);
        }

        /// <summary>Ngả `c` sang sắc `hue` mà giữ độ sáng.</summary>
        private static NVec4 Dye(NVec4 c, NVec4 hue, float k)
        {
            float lum = Mathf.Max(c.X, Mathf.Max(c.Y, c.Z));
            NVec4 to = hue * lum;
            to.W = c.W;
            return NVec4.Lerp(c, to, Mathf.Clamp01(k));
        }
    }
}
