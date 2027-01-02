using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using PawAI.Core;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Garden;
using PawAI.Garden.Scenery;
using PawAI.Garden.View;
using PawAI.Pet;
using PawAI.Pet.View;
using UnityEngine;
using NVec2 = System.Numerics.Vector2;

namespace PawAI.Walk.View
{
    /// <summary>
    /// Màn Dạo cùng bé (làm lại từ đầu, mốc 2): vườn tạm dừng, cảnh tuyến "Đồi Cỏ và Suối" dựng ở chỗ xa vườn. Bé TỰ dẫn đường
    /// (<see cref="WalkRunner"/>, C# thuần), camera theo sau lưng. Người chơi chỉ cần ngắm; muốn thì chạm món lấp lánh để bé ghé ngó,
    /// chạm đúp ra cỏ để bé chạy ra chơi, giữ tay lên bé để vuốt ve, kéo ngang để nhìn quanh, chọn lối ở ngã rẽ (không chọn thì bé tự chọn).
    /// Không thua, không đếm giờ. Về tới cổng vườn (hoặc bấm Về nhà) thì màn mờ, trả chuyến đi cho App ghi vào WalkService.
    /// </summary>
    public sealed partial class WalkStage : MonoBehaviour
    {
        private static readonly Vector3 WorldPos = new Vector3(720f, 0f, 0f);   // xa vườn hơn tầm nhìn (420 m) là đủ. Trước đặt ở 3000 m: số thực 32 bit chỉ còn mịn 0,24 mm mà các lớp lông cách nhau ~0,8 mm, bé đi là lông rung

        private const float TapMove = 22f, TapTime = 0.32f, HoldTime = 0.42f, DoubleTap = 0.38f, DoubleDist = 70f;
        private const float MarkerRange = 24f;

        private ServiceLocator _services;
        private Action<WalkTrip> _onExit;
        private string _petName;
        private WalkRunner _runner;
        private WalkWorld _world;
        private WalkPetView _pet;
        private WalkCamera _rig;
        private WalkHud _hud;
        private Camera _cam;
        private IPointerInput _input;
        private float _dpi = 1f;
        private bool _ready, _leaving, _failed;

        // camera / sương / nhạc của vườn: trả lại khi về
        private Vector3 _camPos0;
        private Quaternion _camRot0;
        private float _fov0, _far0, _near0, _fogStart0, _fogEnd0;
        private bool _fog0, _camSaved;
        private FogMode _fogMode0;
        private Color _fogColor0, _camBg0;

        // chạm
        private bool _down, _dragging, _petting, _onPet;
        private Vector2 _downPos, _lastPos, _lastTapPos;
        private double _downTime, _lastTapTime = -10.0;
        private int _forkShown = -1;
        private readonly int[] _forkSide = new int[2];
        private bool _taughtDouble, _taughtFork, _taughtSpot;
        private readonly HashSet<int> _metCritters = new HashSet<int>();

        // món lấp lánh ở góc nhỏ phía trước
        private readonly Dictionary<int, Transform> _markers = new Dictionary<int, Transform>();
        private GlowFx _glow;
        private WalkRainLeaf _rainLeaf;
        private WalkMomentView _moments;
        private WalkSkyView _sky;

        // Brain (mốc 5): bé chọn chỗ / lối theo tính nết, chỗ thích, bạn quen, dạn dần; câu nói do LLM viết (tối đa 3 câu / chuyến)
        private WalkService _walks;
        private BrainService _brain;
        private WalkConditions _cond;
        private WalkVoice _voice;
        private PetTalkView _talk;
        private IDisposable _answerSub;
        private float _askedAt = -99f;
        private bool _awaiting, _favouriteSeen, _bravedSaid;
        private int _favourite = -1, _startles, _braved;
        private readonly HashSet<int> _greeted = new HashSet<int>();
        private readonly HashSet<int> _askedAhead = new HashSet<int>();
        private System.Random _mindRng;

        // mốc 6: ngồi nghỉ (mọi nút mờ đi, nhạc nhỏ lại, bé hỏi thăm bạn), chụp ảnh (ảnh lên bưu thiếp)
        private string _petId, _photoName, _albumShot;
        private bool _resting, _rested, _restAsk, _chatOpen, _photoBusy, _taughtRest, _taughtStand, _taughtPhoto;
        private float _restSince, _snapAt = -1f;
        private int _photoScore = -1, _photoMoment = -1, _snapScore = -1, _snapMoment = -1;

        /// <summary>Đang ở màn đi dạo (App chặn mở thẻ vườn).</summary>
        public bool Ready => _ready;

        public static WalkStage Enter(ServiceLocator s, Action<WalkTrip> onExit)
        {
            var go = new GameObject("PawAI_Walk");
            go.transform.position = WorldPos;
            var stage = go.AddComponent<WalkStage>();
            stage._services = s;
            stage._onExit = onExit;
            stage.StartCoroutine(stage.Begin());
            return stage;
        }

        /// <summary>Gốc cây, đá, biển, cột đèn dọc đường: báo cho bộ chuyển động để đầu, đuôi bé không thò qua (cảnh đi dạo không có collider).</summary>
        private void RegisterSolids(WalkScene scene)
        {
            const float height = 1.6f;
            var list = new List<Solid>(scene.Blockers.Count);
            foreach (System.Numerics.Vector3 b in scene.Blockers)
            {
                Vector3 at = transform.TransformPoint(new Vector3(b.X, scene.Map.Height(b.X, b.Y) + 0.5f * height, b.Y));
                list.Add(Solid.Post(new System.Numerics.Vector3(at.x, at.y, at.z), b.Z, 0.5f * height));
            }
            foreach (WalkSeat seat in scene.Seats.Values)
                foreach (Solid s in WalkBench.Solids(seat.Spot, seat.Y, seat.Back))
                    list.Add(Solid.Box(Out(transform.TransformPoint(new Vector3(s.Center.X, s.Center.Y, s.Center.Z))), s.Half, s.Rot));
            MotionSolids.Set(list);
        }

        private static System.Numerics.Vector3 Out(Vector3 v) => new System.Numerics.Vector3(v.x, v.y, v.z);

        // ------------------------------------------------------------------ ra cổng

        private IEnumerator Begin()
        {
            var pets = _services.Get<PetService>();
            _petName = pets.Current?.Name ?? "Bé";
            _petId = pets.Current?.Id;
            _hud = WalkHud.Create(transform, _petName + " · " + WalkCatalog.RouteName((int)WalkRoute.HillsAndStream), GoHome,
                                  () => TakePhoto(), RestNow, OpenReply, Urge, ThrowStick);
            _hud.HomeEnabled(false);
            _hud.SetFade(1f, 0.45f, "");
            HashSet<string> models = WalkWorld.AvailableModels();
            Task<WalkWorld.Prepared> job = Task.Run(() => WalkWorld.Prepare(WalkRoute.HillsAndStream, models));
            float waited = 0f;
            while (!job.IsCompleted || !_hud.Covered)
            {
                waited += Time.unscaledDeltaTime;
                if (waited > 0.7f) _hud.FadeText(_petName + " đang ra cổng vườn...");
                yield return null;
            }
            if (job.IsFaulted || job.Result == null)
            {
                Debug.LogError("[PawAI] Dựng tuyến đi dạo lỗi: " + job.Exception);
                Fail();
                yield break;
            }
            WalkScene scene = job.Result.Scene;
            _world = WalkWorld.Spawn(transform, job.Result);
            job = null;   // phần C# thuần (~80 MB) hết việc: đừng giữ suốt chuyến
            if (_world == null)
            {
                Fail();
                yield break;
            }
            _pet = WalkPetView.Create(transform, pets, _services.TryGet(out EvolutionService evo) ? evo : null);
            RegisterSolids(scene);
            int seed = (int)(DateTime.UtcNow.Ticks & 0x7FFFFFFF);
            EvolutionStage age = pets.Current?.Growth?.Stage ?? EvolutionStage.Baby;
            _runner = new WalkRunner(scene.Map, new WalkRunnerConfig { Seed = seed, Speed = WalkPace.Speed(age) })
            {
                Blocked = p => scene.Blocked(p),
            };
            _mindRng = new System.Random(seed ^ 0x2C1B3C6D);
            // khoảnh khắc hôm nay: theo giờ trên máy, trời trong vườn, tính nết của bé, không lặp chuyến trước
            if (_services.TryGet(out WalkService walks))
            {
                _walks = walks;
                SetupMind(scene.Map);
                try
                {
                    _runner.Plan = walks.PlanMoments(scene.Map, new System.Random(seed ^ 0x5BD1E995));
                }
                catch (Exception e)
                {
                    Debug.LogError("[PawAI] Lên kế hoạch khoảnh khắc đi dạo lỗi: " + e);
                }
            }
            _pet.Snap(_runner);
            _glow = GlowFx.Create(transform, 900);
            _moments = WalkMomentView.Create(transform, _glow, _pet, scene.Map);
            _moments.Picked = k => _hud.Hint(_petName + " nhặt được " + WalkCatalog.KeepsakeName(k) + ", ngậm về làm kỷ niệm", 3.2f);
            BuildMarkers();
            SetupCamera();
            // trời đúng giờ + đúng thời tiết của vườn (mốc 4)
            _sky = WalkSkyView.Create(transform, scene, _cam, _services.TryGet(out DayCycle cycle) ? cycle : null,
                                      _services.TryGet(out WeatherService weather) ? weather : null, () => _pet.Feet);
            _pet.Steps.Ground = _ => StepGrounds.Walk(scene.Map, _runner.Pos);
            BuildNooks(scene);
            BuildExtras(scene, seed);
            _rig = new WalkCamera((x, z) => scene.Map.Height(x, z), p => scene.Blocked(new NVec2(p.x, p.y), 0.12f, false));
            _rig.Orbit.Load(PlayerPrefs.GetString(ViewKey, ""));   // góc máy bạn để lại từ chuyến trước
            _rig.PetHeight = _pet.Height;
            _rig.Snap(_pet.transform.localPosition, ToU(_runner.Facing));
            _hud.Views(_rig.Orbit.View, PickView);
            ApplyCamera();
            _world.Refresh(_cam);
            _input = new LegacyPointerInput();
            _dpi = Screen.dpi > 0 ? Mathf.Max(1f, Screen.dpi / 160f) : 1f;
            Sfx.Music(MusicId.Walk, MusicWalk);   // nhạc riêng: chậm, thư thả
            Sfx.Ambience(true);   // chim / dế / gió theo giờ (WalkSkyView báo đêm ngày)
            PetVoicePlayer.Play(VoiceMood.Happy, 0.45f);
            yield return null;   // 1 khung cho cảnh lên rồi mới tan màn mờ
            _ready = true;
            _hud.HomeEnabled(true);
            _hud.SetFade(0f, 0.9f, null);
            _hud.Hint(_petName + " tự dẫn đường. Bạn cứ ngắm cảnh, thấy gì hay thì chạm thử nhé", 5f);
            ShowWishes(7f);
            _talk = PetTalkView.Create(transform);
            _talk.BindAvatar(_pet.Avatar);
            StartCoroutine(SkyHint());
        }

        /// <summary>1 dòng nhỏ tả trời lúc ra cổng (sau lời chỉ dẫn): mưa, đêm, sương sớm hay nắng chiều.</summary>
        private IEnumerator SkyHint()
        {
            yield return new WaitForSecondsRealtime(6.5f);
            if (_leaving || _sky == null) yield break;
            float h = _sky.Hour;
            string line = _sky.Rain > 0.3f ? "Trời mưa lất phất, " + _petName + " ngậm lá sen che mưa"
                : _sky.Night > 0.6f ? "Trời tối rồi, đèn lồng dọc đường đã sáng, đom đóm bay quanh " + _petName
                : h >= 4.6f && h < 8f ? "Sáng sớm, sương còn giăng mỏng trên đồi"
                : h >= 16.3f && h < 19f ? "Nắng chiều vàng ươm trên đồi cỏ"
                : null;
            if (line != null && _runner != null && _runner.CurrentMoment < 0) _hud.Hint(line, 4f);
        }

        private void Fail()
        {
            _failed = true;
            _hud.FadeText("Chưa ra ngoài được, thử lại sau nhé");
            StartCoroutine(Close(1.6f));
        }

        private void SetupCamera()
        {
            _cam = Camera.main;
            if (_cam == null) return;
            _camSaved = true;
            _camPos0 = _cam.transform.position;
            _camRot0 = _cam.transform.rotation;
            _fov0 = _cam.fieldOfView;
            _far0 = _cam.farClipPlane;
            _near0 = _cam.nearClipPlane;
            _camBg0 = _cam.backgroundColor;
            _fog0 = RenderSettings.fog;
            _fogMode0 = RenderSettings.fogMode;
            _fogStart0 = RenderSettings.fogStartDistance;
            _fogEnd0 = RenderSettings.fogEndDistance;
            _fogColor0 = RenderSettings.fogColor;
            _cam.fieldOfView = WalkCamera.Fov;
            _cam.farClipPlane = 420f;
            _cam.nearClipPlane = 0.1f;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 45f;
            RenderSettings.fogEndDistance = 300f;
        }

        private void RestoreCamera()
        {
            Shader.SetGlobalVector("_PawAINear", Vector4.zero);
            if (!_camSaved) return;
            _camSaved = false;
            RenderSettings.fog = _fog0;
            RenderSettings.fogMode = _fogMode0;
            RenderSettings.fogStartDistance = _fogStart0;
            RenderSettings.fogEndDistance = _fogEnd0;
            RenderSettings.fogColor = _fogColor0;
            if (_cam == null) return;
            _cam.transform.SetPositionAndRotation(_camPos0, _camRot0);
            _cam.fieldOfView = _fov0;
            _cam.farClipPlane = _far0;
            _cam.nearClipPlane = _near0;
            _cam.backgroundColor = _camBg0;
        }

        // ------------------------------------------------------------------ mỗi khung hình

        private void Update()
        {
            if (!_ready || _leaving) return;
            float dt = Time.deltaTime;
            if (_awaiting && Time.unscaledTime - _askedAt > 32f) _awaiting = false;   // câu không về (LLM bận / lỗi): thôi chờ
            ReadInput();
            if (_pet.Floored && WalkPetView.Roams(_runner.Phase)) _pet.GetUp();   // đang nằm lăn mà tới lúc đi tiếp: đứng dậy xong mới đi
            else _runner.Tick(dt);
            foreach (WalkEvent e in _runner.Events) OnEvent(e);
            _runner.Events.Clear();
            if (_leaving) return;
            if (_moments.Active && _runner.CurrentMoment < 0) _moments.End();
            WalkMap map = _runner.Map;
            WalkSeat? seat = null;
            if (_runner.Phase == WalkPhase.Resting && _runner.CurrentSpot != null && _world.Scene.Seats.TryGetValue(_runner.CurrentSpot.Id, out WalkSeat st))
                seat = st;
            UpdateNooks(dt);
            UpdateExtras(dt);
            _pet.Tick(_runner, seat, dt);
            _pet.Steps.Wet = _sky.Wetness;
            if (_rainLeaf == null && _sky.Rain > 0.25f)   // mưa thì bé ngậm lá sen che đầu
                _rainLeaf = WalkRainLeaf.Create(transform, _pet.Avatar.HeadAnchor, _pet.Avatar.HeadRadius, () => _pet.Avatar.MouthPosition, _glow);
            if (_rainLeaf != null) _rainLeaf.Tick(_sky.Rain, dt);
            UpdateFork();
            UpdateMarkers(dt);
            UpdateRest();
            if (_snapAt > 0f && Time.unscaledTime >= _snapAt && !_photoBusy)
            {
                _snapAt = -1f;
                StartCoroutine(Shoot(false, _snapScore, _snapMoment, _snapNook));
            }

            WalkPhase ph = _runner.Phase;
            WalkShot shot = ph == WalkPhase.AtFork ? WalkShot.Fork
                : ph == WalkPhase.Resting ? WalkShot.Rest
                : ph == WalkPhase.AtNook ? WalkShot.Nook
                : ph == WalkPhase.TrailIn || ph == WalkPhase.TrailOut ? WalkShot.Trail
                : ph == WalkPhase.Sniff || (ph == WalkPhase.Linger && _runner.CurrentSpot != null) ? WalkShot.Spot
                : WalkShot.Follow;
            NVec2 la = _runner.LookAt;
            var focus = new Vector3(la.X, map.FootY(la.X, la.Y), la.Y);
            _toFork = _forkShown >= 0 && shot == WalkShot.Follow && (_toFork || _rig.Turned);
            if (_toFork) shot = WalkShot.Fork;   // sắp chọn lối mà máy đang quay từ trước mặt: vòng ra sau cho khớp trái phải
            _rig.PetSpeed = _pet.Speed;
            if (!_runner.Fetching) LeanCamera();   // bé chạy ra nhặt que: máy giữ nguyên hướng mà nhìn theo
            _rig.PetHeight = _pet.Height;
            _rig.Tick(_pet.Stand, ToU(_runner.Facing), shot, focus, dt);
            ApplyCamera();
            if (_runner.Done) Leave();
        }

        private void LateUpdate()
        {
            if (!_ready || _pet == null) return;
            // vườn (đang dừng) vẫn đẩy giá trị chung cho shader mỗi khung hình: đè lại theo cảnh đi dạo
            Vector3 f = _pet.Feet;
            Shader.SetGlobalVector("_PawAIPet", new Vector4(f.x, f.y, f.z, 0.55f));
            Shader.SetGlobalVector("_PawAISee", new Vector4(f.x, f.y + 0.3f, f.z, GardenScenery.SeeRadius));
            Shader.SetGlobalVector("_PawAIRipple", Vector4.zero);
            if (_cam == null) return;
            Vector3 c = _cam.transform.position;
            Shader.SetGlobalVector("_PawAINear", new Vector4(c.x, c.y, c.z, _rig.PartNow));   // cỏ, hoa sát ống kính rẽ sang 2 bên
        }

        private void ApplyCamera()
        {
            if (_cam == null) return;
            Vector3 p = transform.TransformPoint(_rig.Position), l = transform.TransformPoint(_rig.LookPoint);
            _cam.transform.SetPositionAndRotation(p, Quaternion.LookRotation(l - p, Vector3.up));
        }

        // ------------------------------------------------------------------ sự kiện của bé

        private void OnEvent(WalkEvent e)
        {
            IPetAvatar av = _pet.Avatar;
            switch (e.Kind)
            {
                case WalkEventKind.Stop:
                    HideMarker(e.Spot);
                    ThinkAhead(e.Spot);
                    break;
                case WalkEventKind.Inspect:
                    HideMarker(e.Spot);
                    PetVoicePlayer.Play(VoiceMood.Ask, 0.35f);
                    ThinkAhead(e.Spot);
                    break;
                case WalkEventKind.Arrive:
                    React(e.Spot);
                    if (Favourite(e.Spot)) QueueSnap(WalkMind.PhotoScore(-1, false, true), -1, 1.6f);
                    break;
                case WalkEventKind.RestStart:
                {
                    BeginRest();
                    WalkSpot s = SpotOf(e.Spot);
                    if (s != null) _restAsk = Talk(WalkTalk.Rest, (int)s.Kind, 0, false);
                    break;
                }
                case WalkEventKind.RestEnd:
                    EndRest();
                    break;
                case WalkEventKind.Detour:
                    PetVoicePlayer.Play(VoiceMood.Surprise, 0.3f);
                    break;
                case WalkEventKind.NearFork:
                    if (!_taughtFork)
                    {
                        _taughtFork = true;
                        _hud.Hint("Sắp tới ngã rẽ. Chọn lối cho " + _petName + " nhé, không chọn thì bé tự chọn", 4.5f);
                    }
                    break;
                case WalkEventKind.ForkWait:
                    PetVoicePlayer.Play(VoiceMood.Ask, 0.4f);
                    break;
                case WalkEventKind.ForkChosen:
                {
                    WalkFork f = e.Fork >= 0 && e.Fork < _runner.Map.Forks.Count ? _runner.Map.Forks[e.Fork] : null;
                    string label = f != null && e.Branch >= 0 && e.Branch < f.Labels.Length ? f.Labels[e.Branch] : null;
                    if (label != null) _hud.Hint(e.Auto ? _petName + " chọn lối " + label : "Đi lối " + label + " nào", 2.6f);
                    if (e.Auto) av.PlayHop();
                    break;
                }
                case WalkEventKind.Pace:
                    OnPace(e);
                    break;
                case WalkEventKind.Tired:
                    av.PlayYawn();
                    _pet.Fx.Yawn();
                    _hud.Hint(_petName + " hơi mỏi chân rồi. Về nhà lúc nào cũng được nha", 4f);
                    break;
                case WalkEventKind.PetStart:
                    Sfx.Loop(LoopId.Purr, true, 0.5f);
                    break;
                case WalkEventKind.PetEnd:
                    Sfx.Loop(LoopId.Purr, false);
                    _pet.Fx.Hearts(1);
                    break;
                case WalkEventKind.Moment:
                {
                    WalkSpot s = e.Spot >= 0 && e.Spot < _runner.Map.Spots.Count ? _runner.Map.Spots[e.Spot] : null;
                    float left = _runner.LingerLeft;
                    _moments.Begin(e.Value, s, left > 0f ? left : WalkMoments.Linger(e.Value, 0.5));
                    int critter = WalkCatalog.Moment(e.Value).Critter;
                    bool greeted = critter >= 0 && Greet(critter);
                    if (critter >= 0 && !greeted && !_metCritters.Contains(critter))
                        _hud.Hint(_petName + " gặp bạn " + WalkCatalog.CritterName(critter), 2.6f);
                    if (critter >= 0) _metCritters.Add(critter);
                    if (!greeted) Startle(e.Value);
                    if (!greeted && !_askedAhead.Contains(e.Value)) MomentTalk(e.Value, false);
                    QueueSnap(WalkMind.PhotoScore(e.Value, _walks != null && _walks.Seen((WalkMoment)e.Value) == 0), e.Value, 1.3f);
                    break;
                }
                case WalkEventKind.Keepsake:
                    _moments.Keepsake(e.Value);
                    break;
                case WalkEventKind.Home:
                    Leave();
                    break;
                default:
                    if (e.Kind >= WalkEventKind.NookCall) OnNook(e);
                    break;
            }
        }

        // ------------------------------------------------------------------ Brain (mốc 5)

        private void SetupMind(WalkMap map)
        {
            _brain = _services.TryGet(out BrainService brain) ? brain : null;
            _cond = _walks.Conditions();
            _voice = new WalkVoice(_walks.Mind.MaxLines);
            _favourite = _walks.Favourite;
            WalkConditions cond = _cond;
            _runner.Interest = s => _walks.Interest(s, cond);
            _runner.DecideFork = f => _walks.DecideFork(map, f, cond, _runner.IsTired, _runner.PlannedOn, _mindRng);
            _runner.LingerScale = _walks.LingerScale;
            _runner.Pace = a => _walks.ChoosePace(a, cond, _sky != null && _sky.Rain > 0.25f, _mindRng);
            if (_services.TryGet(out EventBus bus))
                _answerSub = bus.Subscribe<PetAnswered>(a =>
                {
                    if (!_awaiting || _leaving || _talk == null) return;
                    _awaiting = false;
                    _talk.Voice(a.Line, 3.8f);
                    if (_restAsk && a.Line.Spoken && _runner != null && _runner.RestingOrGoing)   // bé hỏi thăm lúc ngồi nghỉ: bạn trả lời được
                    {
                        _brain?.NoteSaid(a.Line);
                        _hud.ReplyButton(true);
                    }
                    _restAsk = false;
                });
        }

        // ------------------------------------------------------------------ nhịp đi theo ý bé (25/12)

        private const float PaceSay = 14f, PaceSame = 70f;
        private readonly Dictionary<int, float> _paceSaid = new Dictionary<int, float>();
        private float _paceAt = -99f;

        /// <summary>Bé vừa đổi nhịp: co cẳng chạy thì kêu + nhún lấy đà, và 1 dòng nhỏ cho biết bé đang muốn gì (thưa thôi, không lặp lại hoài).</summary>
        private void OnPace(WalkEvent e)
        {
            var w = new PaceWish { Gait = (WalkGait)e.Value, Why = (WalkWhy)e.Branch };
            bool asked = w.Why == WalkWhy.Urged || w.Why == WalkWhy.NotNow;
            float now = Time.unscaledTime;
            if (w.Gait == WalkGait.Dash)
            {
                _pet.Avatar.PlayHop();
                PetVoicePlayer.Play(w.Why == WalkWhy.Friend ? VoiceMood.Hello : VoiceMood.Happy, 0.4f);
            }
            if (!asked)
            {
                if (now - _paceAt < PaceSay || _hud.Hinting || _runner.CurrentMoment >= 0) return;
                if (_paceSaid.TryGetValue(e.Branch, out float last) && now - last < PaceSame) return;
            }
            string line = WalkPace.Line(w, _petName, _mindRng != null ? _mindRng.Next(8) : 0);
            if (line == null) return;
            _paceAt = now;
            _paceSaid[e.Branch] = now;
            _hud.Hint(line, 2.8f);
        }

        /// <summary>Nút "Giục bé": còn sức thì bé chạy một đoạn, mệt thì lắc đầu.</summary>
        private void Urge()
        {
            if (!_ready || _leaving || _walks == null) return;
            PaceWish w = _runner.Urge(_walks.PaceNow(_sky.Rain > 0.25f), _walks.Trait);
            if (w.Why == WalkWhy.NotNow) PetVoicePlayer.Play(VoiceMood.Sleepy, 0.4f);
        }

        // ------------------------------------------------------------------ góc máy (25/12)

        private bool _toFork;
        private const string ViewKey = "PawAI.Walk.View2";   // 2/1: góc mặc định làm lại, góc nhớ từ bản cũ thôi dùng

        /// <summary>Bấm 1 góc sẵn (bấm lại đúng góc đang chọn = bỏ phần đã tự chỉnh).</summary>
        private void PickView(WalkView v)
        {
            if (_rig == null || !_ready) return;
            _rig.Orbit.Pick(v);
            SaveView();
            if (!_rig.Telling) return;
            _hud.CloseViews();
            _hud.Hint("Bé đi tiếp là máy qua góc " + WalkOrbit.Name(v).ToLowerInvariant(), 2.6f);
        }

        private void SaveView()
        {
            PlayerPrefs.SetString(ViewKey, _rig.Orbit.Save());
            _hud.ViewIs(_rig.Orbit.View);
        }

        private WalkSpot SpotOf(int id) => _runner != null && id >= 0 && id < _runner.Map.Spots.Count ? _runner.Map.Spots[id] : null;

        /// <summary>Bé sắp tới chỗ có khoảnh khắc đáng nói (hiếm / lần đầu): nhờ LLM nghĩ câu từ lúc này để tới nơi là nói được.</summary>
        private void ThinkAhead(int spot)
        {
            WalkSpot s = SpotOf(spot);
            if (s == null || _walks == null) return;
            int m = _runner.PeekMoment(s);
            if (m < 0 || _askedAhead.Contains(m)) return;
            if (MomentTalk(m, true)) _askedAhead.Add(m);
        }

        /// <summary>Khoảnh khắc hiếm / lần đầu gặp: bé nói 1 câu (LLM). Trả true nếu đã nhờ nghĩ câu.</summary>
        private bool MomentTalk(int m, bool ahead)
        {
            if (_walks == null || m < 0) return false;
            bool fresh = _walks.Seen((WalkMoment)m) == 0;
            if (WalkCatalog.Moment(m).Rare && fresh) return Talk(WalkTalk.Rare, m, 0, ahead);
            if (fresh) return Talk(WalkTalk.FirstMoment, m, 0, ahead);
            return false;
        }

        /// <summary>Gặp lại bạn thú quen (đã gặp ≥ 3 lần): bé chạy tới chào, tim bay, nói 1 câu.</summary>
        private bool Greet(int critter)
        {
            if (_walks == null || _greeted.Contains(critter) || !_walks.IsFriend((WalkCritter)critter)) return false;
            _greeted.Add(critter);
            _pet.Avatar.PlayHop();
            _pet.Fx.Hearts(2);
            _hud.Hint(_petName + " chạy tới chào bạn " + WalkCatalog.CritterName(critter) + " quen", 2.8f);
            if (!Talk(WalkTalk.Friend, critter, _walks.Met((WalkCritter)critter) + 1, false)) PetVoicePlayer.Play(VoiceMood.Hello, 0.45f);
            return true;
        }

        /// <summary>Tiếng ếch / vịt / quả thông rơi: bé nhút nhát giật mình, gặp nhiều lần thì quen dần (lần đầu không giật mình thì khoe).</summary>
        private void Startle(int m)
        {
            if (_walks == null || !WalkMind.Startling(m)) return;
            double chance = _walks.StartleChance;
            if (_mindRng.NextDouble() < chance)
            {
                _startles++;
                _pet.Avatar.PlayHop();
                PetVoicePlayer.Play(VoiceMood.Surprise, 0.5f);
                _hud.Hint(_petName + " giật mình một cái, rồi lại tò mò nhìn theo", 2.6f);
                Talk(WalkTalk.Startled, m, 0, false);
                return;
            }
            // bé từng nhút nhát (chưa quen thì hay giật mình) mà lần này đứng nhìn được: dạn hơn rồi
            if (WalkMind.StartleChance(_walks.Trait(TraitKind.Brave), 0f) < 0.25) return;
            _braved++;
            if (_bravedSaid || _startles > 0 || (_walks.Data?.BravedOnce ?? false)) return;
            _bravedSaid = true;
            _hud.Hint(_petName + " không còn giật mình nữa, dạn hơn rồi", 2.8f);
            Talk(WalkTalk.Braved, m, 0, false);
        }

        /// <summary>Tới chỗ bé thích nhất trên tuyến: tim bay, nán lâu hơn (LingerScale), nói 1 câu.</summary>
        private bool Favourite(int spot)
        {
            if (spot < 0 || spot != _favourite || _favouriteSeen) return false;
            _favouriteSeen = true;
            _pet.Fx.Hearts(2);
            WalkSpot s = SpotOf(spot);
            _hud.Hint("Chỗ " + _petName + " thích nhất trên đường đây", 2.8f);
            if (s != null) Talk(WalkTalk.Favourite, (int)s.Kind, 0, false);
            return true;
        }

        /// <summary>
        /// Bé nói 1 câu về chuyện não vừa chọn: còn lượt (tối đa 3 câu / chuyến, dùng chung lượt nói trong ngày) thì nhờ LLM viết,
        /// câu về trễ quá 25 giây hoặc đã về nhà thì bỏ. Không có LLM / hết lượt: bé chỉ kêu + dấu nhỏ trên đầu. Trả true nếu đã nhờ LLM.
        /// </summary>
        private bool Talk(WalkTalk why, int value, int count, bool ahead)
        {
            VoiceMood mood = WalkMind.MoodOf(why);
            bool asked = false;
            if (_brain != null && !_awaiting && _voice != null && _voice.Take(why, value))
            {
                float at = Time.unscaledTime;
                string facts = WalkMind.Facts(why, value, count, _cond);
                asked = _brain.AskSay(facts, mood, () => !_leaving && Time.unscaledTime - at < (ahead ? 30f : 25f));
                if (asked)
                {
                    _awaiting = true;
                    _askedAt = at;
                }
                else _voice.Refund();
            }
            if (!asked && !ahead && _talk != null) _talk.Voice(PetLine.Sound(mood));
            return asked;
        }

        /// <summary>Tới góc nhỏ / chỗ chạm đúp: bé ngó theo kiểu của chỗ đó.</summary>
        private void React(int spotId)
        {
            if (_runner.CurrentMoment >= 0) return;   // có khoảnh khắc: WalkMomentView diễn thay
            IPetAvatar av = _pet.Avatar;
            WalkSpot s = spotId >= 0 && spotId < _runner.Map.Spots.Count ? _runner.Map.Spots[spotId] : null;
            if (s == null)
            {
                av.PlayEat();   // chỗ chạm đúp: cúi xuống đánh hơi cỏ
                return;
            }
            switch (s.Kind)
            {
                case WalkSpotKind.Butterflies:
                case WalkSpotKind.Dandelions:
                    av.PlayEmote(PetEmote.PawBat);
                    break;
                case WalkSpotKind.Meadow:
                case WalkSpotKind.Clearing:
                case WalkSpotKind.Bridge:
                case WalkSpotKind.Bench:
                    av.PlayEmote(PetEmote.Content);
                    PetVoicePlayer.Play(VoiceMood.Content, 0.35f);
                    break;
                case WalkSpotKind.TallGrass:
                    av.PlayEmote(PetEmote.ButtWiggle);
                    break;
                default:
                    av.PlayEat();
                    break;
            }
        }

        // ------------------------------------------------------------------ chạm

        private void ReadInput()
        {
            PointerSample s = _input.Read();
            if (s.Count > 0 || s.Phase == PointerPhase.Began || Mathf.Abs(s.Scroll) > 0.01f) _hud.Wake();
            if (s.OrbitHeld) _rig.Drag(s.OrbitDelta.x / _dpi, s.OrbitDelta.y / _dpi);
            if (Mathf.Abs(s.Scroll) > 0.01f && !Ui.OverUi(s.Position))
            {
                _rig.Pinch(Mathf.Pow(1.12f, Mathf.Clamp(s.Scroll, -4f, 4f)));
                SaveView();
            }
            if (TwoFingers(s)) return;
            switch (s.Phase)
            {
                case PointerPhase.Began:
                    if (Ui.OverUi(s.Position)) return;
                    _down = true;
                    _dragging = false;
                    _downPos = _lastPos = s.Position;
                    _downTime = s.Time;
                    _onPet = OnPet(s.Position);
                    _grab = !_onPet && _runner.Phase == WalkPhase.AtNook && _nooks.Current != null && _nooks.Current.Grabs(s.Position);
                    break;
                case PointerPhase.Moved:
                    if (!_down) return;
                    if (!_dragging && !_petting && (s.Position - _downPos).magnitude > TapMove * _dpi) _dragging = true;
                    if (_dragging && _grab)   // đang vuốt chuông, nấm, mặt nước, cánh hoa ở chốn nhỏ
                    {
                        _nooks.Current?.Drag(_lastPos, s.Position);
                        _runner.TouchNook();
                    }
                    else if (_dragging)
                    {
                        Vector2 d = (s.Position - _lastPos) / _dpi;
                        _rig.Drag(d.x, d.y);
                    }
                    else if (_onPet && !_petting && s.Time - _downTime > HoldTime) StartPetting();
                    _lastPos = s.Position;
                    break;
                case PointerPhase.Ended:
                    if (!_down) return;
                    _down = false;
                    if (_grab) _nooks.Current?.Release();
                    _grab = false;
                    if (_petting)
                    {
                        _petting = false;
                        _runner.Hold(false);
                        return;
                    }
                    if (_dragging) SaveView();   // góc bạn vừa xoay: giữ luôn, nhớ cho chuyến sau
                    if (_dragging || s.Time - _downTime > TapTime) return;
                    if (_hud.CloseViews()) return;   // đang mở bảng góc máy: chạm ra ngoài là đóng
                    Tap(s.Position, s.Time);
                    break;
                default:
                    if (_down && _onPet && !_petting && !_dragging && Time.unscaledTimeAsDouble - _downTime > HoldTime) StartPetting();
                    break;
            }
        }

        private bool _two, _twoWait;
        private Vector2 _twoMid;
        private float _twoGap;

        /// <summary>2 ngón: chụm / xoè = xa gần, cùng kéo = xoay. Nhấc bớt 1 ngón thì chờ nhấc hết mới nhận chạm mới (khỏi giật góc máy).</summary>
        private bool TwoFingers(PointerSample s)
        {
            if (s.Count >= 2)
            {
                Vector2 mid = (s.Position + s.Second) * 0.5f;
                float gap = Mathf.Max(20f * _dpi, (s.Position - s.Second).magnitude);
                if (!_two)
                {
                    if (Ui.OverUi(s.Position) || Ui.OverUi(s.Second)) return false;
                    _two = _twoWait = true;
                    if (_petting) _runner.Hold(false);
                    if (_grab) _nooks.Current?.Release();
                    _down = _dragging = _petting = _grab = false;
                }
                else
                {
                    _rig.Pinch(gap / _twoGap);
                    _rig.Drag((mid.x - _twoMid.x) / _dpi, (mid.y - _twoMid.y) / _dpi);
                }
                _twoMid = mid;
                _twoGap = gap;
                return true;
            }
            if (_two)
            {
                _two = false;
                SaveView();
            }
            if (!_twoWait) return false;
            if (s.Count > 0 && s.Phase != PointerPhase.Began) return true;
            _twoWait = false;
            return false;
        }

        private void StartPetting()
        {
            _petting = true;
            _runner.Hold(true);
            Did(WalkWish.Cuddle);
        }

        private void Tap(Vector2 screen, double time)
        {
            bool twice = time - _lastTapTime < DoubleTap && (screen - _lastTapPos).magnitude < DoubleDist * _dpi;
            _lastTapTime = twice ? -10.0 : time;
            _lastTapPos = screen;
            if (_runner.Phase == WalkPhase.Resting && !_onPet)   // ngồi nghỉ: chạm màn hình là đứng dậy đi tiếp (đang mở khung chat thì đóng chat, chạm sao thì nối sao)
            {
                if (!_chatOpen && _sky.Night > 0.6f && Poke(screen) == Touched.Star) return;
                if (_chatOpen && GardenUi.IsOpen) GardenUi.Close();
                else _runner.StandUp();
                return;
            }
            if (_runner.Phase == WalkPhase.AtNook)
            {
                TapNook(screen);
                return;
            }
            if (_runner.Phase != WalkPhase.TrailIn && TapExtras(screen)) return;   // trước cả bé: bạn tí hon đi sát chân bé
            if (_runner.Phase == WalkPhase.TrailIn) _hud.Calm(false);   // chạm lúc đang luồn cỏ: gọi nút ra lại (muốn về nhà chẳng hạn)
            if (_onPet)
            {
                if (_runner.Phase == WalkPhase.Sniff && _runner.Nook != null) Follow(_runner.Nook.Id);   // bé đang rủ: chạm bé là đi thôi
                else PetTap();
                return;
            }
            int spot = SpotAt(screen);
            if (spot >= 0)
            {
                if (_runner.Inspect(spot))
                {
                    HideMarker(spot);
                    Did(WalkWish.Spots);
                }
                return;
            }
            int nook = NookAt(screen);
            if (nook >= 0)
            {
                Follow(nook);
                return;
            }
            if (!twice)
            {
                Touched touched = Poke(screen);
                if (!_taughtDouble && touched == Touched.Grass && ++_pokes >= 3)
                {
                    _taughtDouble = true;
                    _hud.Hint("Chạm đúp ra cỏ để " + _petName + " chạy ra đó chơi", 3f);
                }
                return;
            }
            if (Pick(screen, out NVec2 at) && !_runner.GoTo(at)) _hud.Hint("Chỗ đó xa quá hoặc có nước, bé không ra được", 2.2f);
        }

        private void PetTap()
        {
            _pet.Avatar.PlayHop();
            _pet.Fx.Hearts(1);
            PetVoicePlayer.Play(VoiceMood.Happy, 0.4f);
        }

        /// <summary>Điểm chạm có trúng bé không (vòng quanh thân, tối thiểu ~1 cm trên màn).</summary>
        private bool OnPet(Vector2 screen)
        {
            if (_cam == null || _pet == null) return false;
            Vector3 c = _cam.WorldToScreenPoint(_pet.Center);
            if (c.z <= 0f) return false;
            Vector3 e = _cam.WorldToScreenPoint(_pet.Center + _cam.transform.right * 0.5f);
            float r = Mathf.Max(60f * _dpi, (e - c).magnitude * 1.1f);
            return (new Vector2(c.x, c.y) - screen).magnitude < r;
        }

        /// <summary>Góc nhỏ có dấu lấp lánh gần điểm chạm nhất (trong ~1,6 cm), -1 = không có.</summary>
        private int SpotAt(Vector2 screen)
        {
            if (_cam == null) return -1;
            int best = -1;
            float bestD = 100f * _dpi;
            foreach (KeyValuePair<int, Transform> kv in _markers)
            {
                if (!kv.Value.gameObject.activeSelf) continue;
                Vector3 p = _cam.WorldToScreenPoint(kv.Value.position);
                if (p.z <= 0f) continue;
                float d = (new Vector2(p.x, p.y) - screen).magnitude;
                if (d < bestD)
                {
                    bestD = d;
                    best = kv.Key;
                }
            }
            return best;
        }

        /// <summary>Tia từ camera qua điểm chạm cắt mặt đất (dò theo bước rồi chia đôi). Toạ độ trong cảnh.</summary>
        private bool Pick(Vector2 screen, out NVec2 at)
        {
            at = default;
            if (_cam == null) return false;
            Ray ray = _cam.ScreenPointToRay(screen);
            Vector3 o = transform.InverseTransformPoint(ray.origin), d = ray.direction;
            WalkMap m = _runner.Map;
            float prev = 0f;
            for (float t = 0.5f; t < 60f; t += 0.4f)
            {
                Vector3 p = o + d * t;
                if (p.y > m.Height(p.x, p.z)) {
                    prev = t;
                    continue;
                }
                float lo = prev, hi = t;
                for (int i = 0; i < 8; i++)
                {
                    float mid = (lo + hi) * 0.5f;
                    Vector3 q = o + d * mid;
                    if (q.y > m.Height(q.x, q.z)) lo = mid;
                    else hi = mid;
                }
                Vector3 hit = o + d * hi;
                at = new NVec2(hit.x, hit.z);
                return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ ngã rẽ

        private void UpdateFork()
        {
            WalkFork f = _runner.UpcomingFork;
            int id = f != null && !_runner.Held && !_runner.InNook && _runner.Phase != WalkPhase.Sniff ? f.Id : -1;
            if (id == _forkShown) return;
            _forkShown = id;
            if (id < 0)
            {
                _hud.Fork(false);
                return;
            }
            // lối nào bên trái / phải tính theo hướng bé đang đi (máy đang ở góc khác thì tự vòng ra sau lưng bé)
            WalkMap m = _runner.Map;
            NVec2 node = m.Nodes[f.Node].At;
            float h = _rig.Travel * Mathf.Deg2Rad;
            var right = new Vector2(Mathf.Cos(h), -Mathf.Sin(h));
            float Side(int b)
            {
                WalkEdge e = m.Edges[f.Edges[b]];
                NVec2 p = e.Point(Mathf.Min(10f, e.Length)) - node;
                return Vector2.Dot(new Vector2(p.X, p.Y), right);
            }
            bool swap = f.Edges.Length > 1 && Side(0) > Side(1);
            _forkSide[0] = swap ? 1 : 0;
            _forkSide[1] = swap ? 0 : 1;
            _hud.Fork(true, f.Labels[_forkSide[0]], f.Labels[Mathf.Min(_forkSide[1], f.Labels.Length - 1)], side =>
            {
                if (_runner.Choose(_forkSide[side])) Sfx.Play(SoundId.UiTap, 0.4f);
            }, Fresh(0), Fresh(1));
            bool Fresh(int side) => _forkSide[side] < f.Edges.Length && _runner.FreshOn(f.Edges[_forkSide[side]]) > 0;
        }

        // ------------------------------------------------------------------ dấu lấp lánh ở góc nhỏ

        private void BuildMarkers()
        {
            Transform root = Prim.Group(transform, "Markers");
            WalkMap m = _runner.Map;
            foreach (WalkSpot s in m.Spots)
            {
                if (s.Rest) continue;   // ghế: mốc 6 có nút Ngồi nghỉ riêng
                NVec2 at = NVec2.Lerp(s.At, s.Look, 0.7f);
                Transform t = Prim.Group(root, "Spot" + s.Id, new Vector3(at.X, m.FootY(at.X, at.Y) + 0.7f, at.Y));
                t.gameObject.SetActive(false);
                _markers[s.Id] = t;
            }
        }

        private void HideMarker(int spot)
        {
            if (_markers.TryGetValue(spot, out Transform t)) t.gameObject.SetActive(false);
        }

        private void UpdateMarkers(float dt)
        {
            bool roaming = _runner.Phase == WalkPhase.Walking;
            NVec2 p = _runner.Pos;
            float time = Time.time;
            foreach (KeyValuePair<int, Transform> kv in _markers)
            {
                WalkSpot s = _runner.Map.Spots[kv.Key];
                bool show = roaming && !_runner.Visited.Contains(s.Id) && NVec2.Distance(p, s.At) < MarkerRange && s.Edge == _runner.Edge && s.S > _runner.S;
                Transform t = kv.Value;
                if (t.gameObject.activeSelf != show) t.gameObject.SetActive(show);
                if (!show) continue;
                if (!_taughtSpot)
                {
                    _taughtSpot = true;
                    _hud.Hint("Chạm chỗ lấp lánh để " + _petName + " ghé ngó", 3.2f);
                }
                if (_glow == null) continue;
                // đốm sáng ấm nhấp nhô + sao 4 cánh xoay chậm, thỉnh thoảng toé 1 sao nhỏ
                float k = time * 2.2f + kv.Key;
                Vector3 at = t.position + Vector3.up * (Mathf.Sin(k) * 0.08f);
                float pulse = 0.85f + 0.2f * Mathf.Sin(k * 1.7f);
                _glow.Draw(new Glow { Pos = at, Color = new Color(1f, 0.86f, 0.45f, 0.55f), Size = 0.55f * pulse, Shape = GlowShape.Dot });
                _glow.Draw(new Glow { Pos = at, Color = GlowFx.Hdr(new Color(1f, 0.95f, 0.7f, 1f), 1.6f), Size = 0.32f * pulse, Shape = GlowShape.Star, Angle = time * 40f + kv.Key * 13f });
                if (UnityEngine.Random.value < dt * 1.2f)
                    _glow.Twinkle(at + GlowFx.RandomDirection() * 0.25f, new Color(1f, 0.92f, 0.6f, 1f), 0.16f, 0.6f);
            }
        }

        // ------------------------------------------------------------------ ngồi nghỉ (mốc 6)

        private void UpdateRest()
        {
            bool near = !_resting && !_joining && _runner.NearRest != null && _runner.UpcomingFork == null && !_runner.Held && _runner.CurrentMoment < 0;
            _hud.RestButton(near);
            if (near && !_taughtRest)
            {
                _taughtRest = true;
                _hud.Hint("Có chỗ ngồi kìa. Bấm Ngồi nghỉ để cùng " + _petName + " ngắm cảnh", 3.6f);
            }
            if (_runner.Phase != WalkPhase.Resting) return;
            if (_chatOpen && GardenUi.IsOpen) _runner.Stay();   // đang trò chuyện với bé: ngồi thêm
            if (!_taughtStand && Time.unscaledTime - _restSince > 6f)
            {
                _taughtStand = true;
                _hud.Hint("Chạm màn hình khi muốn đi tiếp", 3f);
            }
        }

        /// <summary>Bấm Ngồi nghỉ: bé đi tới ghế / chỗ ngắm cảnh gần đó rồi ngồi.</summary>
        private void RestNow()
        {
            if (!_ready || _leaving || _resting || !_runner.Rest()) return;
            _resting = true;
            _hud.RestButton(false);
            Sfx.Play(SoundId.UiTap, 0.4f);
            _hud.Hint(_petName + " ra chỗ ngồi nghỉ cùng bạn", 2.6f);
        }

        /// <summary>Bé ngồi xuống: mọi nút mờ đi, nhạc rút còn tiếng đệm nhẹ. Ảnh ngắm cảnh lên bưu thiếp nếu chuyến chưa có ảnh đẹp hơn.</summary>
        private void BeginRest()
        {
            _resting = true;
            _rested = true;
            _restSince = Time.unscaledTime;
            _hud.Calm(true);
            _hud.RestButton(false);
            Sfx.Music(MusicId.Walk, 0.1f);
            QueueSnap(2, -1, 3.2f);
            Did(WalkWish.Rest);
        }

        private void EndRest()
        {
            _resting = false;
            _restAsk = false;
            _hud.Calm(false);
            _hud.ReplyButton(false);
            Sfx.Music(MusicId.Walk, MusicWalk);
            if (_chatOpen && GardenUi.IsOpen) GardenUi.Close();
            _chatOpen = false;
        }

        /// <summary>Bé hỏi thăm lúc ngồi nghỉ: mở khung trò chuyện có sẵn (câu bé hỏi đã nằm trong đoạn chat). Trả lời hay không cũng được.</summary>
        private void OpenReply()
        {
            if (_brain == null || _leaving || !_services.TryGet(out PetService pets) || !pets.HasPet) return;
            _hud.ReplyButton(false);
            _chatOpen = true;
            string name = _petName;
            BrainService brain = _brain;
            GardenUi.OpenChat(name,
                () => ChatRules.Recent(brain.Data, 4, name, brain.Data?.OwnerName),
                () => brain.Answering,
                text =>
                {
                    PetLine? line = brain.Chat(text);
                    if (line.HasValue) _talk?.Voice(line.Value, 2.6f);
                    if (brain.Answering)
                    {
                        _awaiting = true;
                        _askedAt = Time.unscaledTime;
                    }
                },
                ChatRules.Suggestions(name, PetService.SpeciesOf(pets.Current)));
        }

        // ------------------------------------------------------------------ chụp ảnh (mốc 6)

        /// <summary>Bấm Chụp ảnh: tách, chớp trắng, ảnh nét vào album trong game (và thư viện ảnh của máy nếu Cài đặt đang bật), ảnh nhỏ hiện ở góc. Ảnh bạn chụp sau cùng lên bưu thiếp.</summary>
        private void TakePhoto()
        {
            if (!_ready || _leaving || _photoBusy || _cam == null) return;
            Sfx.Play(SoundId.Shutter, 0.7f);
            _hud.Flash();
            Did(WalkWish.Photo);
            _snapAt = -1f;
            StartCoroutine(Shoot(true, WalkMind.ManualPhoto, _runner.CurrentMoment, _runner.Phase == WalkPhase.AtNook && _runner.Nook != null ? _runner.Nook.Id : -1));
        }

        /// <summary>Hẹn tự chụp 1 ảnh sau `delay` giây (camera kịp vòng sang cạnh bé) nếu ảnh này đáng hơn ảnh đang có.</summary>
        private void QueueSnap(int score, int moment, float delay, int nook = -1)
        {
            if (score <= 0 || score <= _photoScore || (_snapAt > 0f && score <= _snapScore)) return;
            _snapScore = score;
            _snapMoment = moment;
            _snapNook = nook;
            _snapAt = Time.unscaledTime + delay;
        }

        private IEnumerator Shoot(bool manual, int score, int moment, int nook)
        {
            _photoBusy = true;
            byte[] jpg = null;
            Texture2D tex = null;
            bool kept = true;
            if (manual)
            {
                kept = false;
                yield return KeepInAlbum(() => kept = true);
            }
            yield return WalkPhoto.Capture(_cam, (b, t) =>
            {
                jpg = b;
                tex = t;
            });
            string name = jpg != null && (manual || score > _photoScore) ? WalkPhotoStore.Save(_petId, jpg) : null;
            if (name == null)
            {
                if (tex != null) Destroy(tex);
                while (!kept) yield return null;
                _photoBusy = false;
                yield break;
            }
            if (_photoName != null) WalkPhotoStore.Delete(_petId, _photoName);   // mỗi chuyến giữ 1 ảnh
            _photoName = name;
            _photoScore = score;
            _photoMoment = moment;
            _photoNook = nook;
            if (manual) _hud.ShowSnap(tex);
            else Destroy(tex);
            while (!kept) yield return null;   // ảnh nét còn đang nén: chưa cho chụp tiếp để khỏi giữ nhiều tấm thô trong RAM
            _photoBusy = false;
        }

        /// <summary>Ảnh nét vào album; Cài đặt bật thì thêm 1 bản ra thư viện ảnh của máy. Máy không cho lưu ra ngoài thì ảnh vẫn nằm trong album.</summary>
        private IEnumerator KeepInAlbum(Action done)
        {
            if (AlbumCamera.Instance == null || !_services.TryGet(out AlbumService album))
            {
                done();
                yield break;
            }
            bool gallery = !_services.TryGet(out SettingsService settings) || settings.WalkPhotosToGallery;
            AlbumPhoto draft = album.Draft(AlbumSource.Walk);
            byte[] raw = null;
            int w = 0, h = 0;
            yield return WalkPhoto.CaptureFull(_cam, gallery, (b, x, y) =>
            {
                raw = b;
                w = x;
                h = y;
            });
            if (raw == null)
            {
                done();
                Saved(false, null);
                yield break;
            }
            AlbumCamera.Instance.Keep(raw, w, h, draft, true, gallery, (ok, full) =>
            {
                if (ok) _albumShot = draft.Id;
                done();
                if (gallery && full != null) PhotoGallery.Save(full, PhotoGallery.NewName(), r => Saved(ok, r));
                else Saved(ok, null);
            });
        }

        /// <summary>Nói rõ ảnh đã cất ở đâu, hoặc vì sao chưa. gallery = null: không lưu ra ngoài (Cài đặt đang tắt).</summary>
        private void Saved(bool album, GalleryResult? gallery)
        {
            if (this == null || _hud == null || _leaving) return;
            bool first = !_taughtPhoto;
            if (album) _taughtPhoto = true;
            string card = first ? ". Tấm cuối cùng sẽ lên bưu thiếp" : "";
            if (!album) _hud.Hint(gallery == GalleryResult.Saved ? "Đã lưu vào thư viện ảnh, chưa cất được vào album" : "Chưa lưu được ảnh, máy còn chỗ trống không?", 3.5f);
            else if (gallery == null) _hud.Hint("Đã cất vào album" + card, first ? 4f : 1.8f);
            else if (gallery == GalleryResult.Saved) _hud.Hint("Đã cất vào album và thư viện ảnh" + card, first ? 4f : 1.8f);
            else if (gallery == GalleryResult.Denied) _hud.Hint("Đã cất vào album. Máy chưa cho PawAI lưu ra thư viện ảnh, bật quyền trong Cài đặt của máy nếu cần", 4.5f);
            else _hud.Hint("Đã cất vào album, chưa lưu được ra thư viện ảnh", 3f);
        }

        // ------------------------------------------------------------------ về nhà

        private void GoHome()
        {
            if (!_ready || _leaving) return;
            _runner.GoHome();
        }

        private void Leave()
        {
            if (_leaving) return;
            _leaving = true;
            _hud.HomeEnabled(false);
            _hud.Fork(false);
            _hud.RestButton(false);
            _hud.ReplyButton(false);
            if (_chatOpen && GardenUi.IsOpen) GardenUi.Close();
            _chatOpen = false;
            _moments?.End();
            _hud.Join(null);
            LeaveNook();
            if (_petting) _runner.Hold(false);
            Sfx.Loop(LoopId.Purr, false);
            StartCoroutine(Close(0f));
        }

        private IEnumerator Close(float delay)
        {
            if (delay > 0f) yield return new WaitForSecondsRealtime(delay);
            _hud.SetFade(1f, 0.7f, _failed ? null : "Về tới vườn rồi");
            while (!_hud.Covered) yield return null;
            WalkTrip trip = _failed || _runner == null ? null : _runner.ToTrip();
            if (trip != null)
            {
                trip.Startles = _startles;
                trip.Braved = _braved;
                trip.Favourite = _favouriteSeen;
                trip.Rested = _rested;
                trip.Photo = _photoName;
                trip.AlbumPhoto = _albumShot;
                FillExtras(trip);
                if (_photoName != null && _photoMoment >= 0) trip.BestMoment = _photoMoment;   // bưu thiếp kể đúng khoảnh khắc trong ảnh
                if (_photoName != null) trip.BestNook = _photoNook;
            }
            else if (_photoName != null) WalkPhotoStore.Delete(_petId, _photoName);   // chuyến không ghi: bỏ ảnh
            _answerSub?.Dispose();
            _answerSub = null;
            _sky?.Restore();
            RestoreCamera();
            WalkFadeOut.Begin(0.8f);   // vườn hiện lại dần, không bật cái rụp
            Action<WalkTrip> done = _onExit;
            _onExit = null;
            Destroy(gameObject);
            done?.Invoke(trip);
        }

        private void OnDestroy()
        {
            MotionSolids.Clear();
            _answerSub?.Dispose();
            _answerSub = null;
            RestoreCamera();
            if (_onExit != null)   // bị huỷ giữa chừng (tắt game...): vẫn trả về vườn
            {
                Action<WalkTrip> done = _onExit;
                _onExit = null;
                done(null);
            }
        }

        private static Vector2 ToU(NVec2 v) => new Vector2(v.X, v.Y);
    }
}
