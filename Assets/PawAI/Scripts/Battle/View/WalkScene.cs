using System;
using System.Collections.Generic;
using PawAI.Core;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Garden.View;
using PawAI.Pet;
using UnityEngine;
using UnityEngine.Rendering;
using PawAI.Pet.View;

namespace PawAI.Battle.View
{
    /// <summary>App điền cho 1 lượt đi dạo: thêm dòng trên thẻ kết quả + nút "Đi tiếp" (null / nhãn rỗng = không có).</summary>
    public sealed class WalkOptions
    {
        public Func<WalkResult, List<string>> Lines;
        public Func<KeyValuePair<string, Action>> Next;
    }

    /// <summary>
    /// Màn Đi dạo (màn DỌC) — Phase 17: nhìn bằng MẮT BÉ đi khám phá 1 vùng đất rộng (bản đồ cố định theo nơi, sương mù tan dần,
    /// 6 điểm mốc mỗi nơi). Kéo lên = đi, kéo ngang = xoay, kéo xuống = lùi; chạm 1 món đồ / bạn nhỏ / chỗ trên đất = bé tự tìm đường
    /// tới (có chấm chỉ đường). Nút "Nhìn bé" lùi camera ra sau lưng để ngắm bé đi. Không quái, không máu.
    /// Luật ở WalkSession / WalkSimulation / WalkMap (C# thuần); đây chỉ đọc chạm + chạy hình / tiếng / camera.
    /// </summary>
    public sealed class WalkScene : MonoBehaviour
    {
        private static readonly Vector3 ArenaPos = new Vector3(-400f, 0f, 0f);   // xa vườn + bãi săn quái + sân đấu

        private WalkSession _session;
        private WalkOptions _opt;
        private PetService _pets;
        private ILog _log;
        private Action _onExit;
        private WalkWorld _world;
        private WalkHud _hud;
        private HunterView _pet;
        private Renderer[] _petRenderers;
        private WalkPaws _paws;
        private GlowFx _glow;
        private IPointerInput _input;
        private HuntStick _stick;
        private float _dpi = 1f;
        private bool _stickOn, _tap, _resultShown, _behind, _petShown = true, _driving;
        private Vector2 _downPos;
        private double _downT;
        private readonly Dictionary<int, WalkItemView> _views = new Dictionary<int, WalkItemView>();
        private readonly List<WalkEvent> _events = new List<WalkEvent>();
        private readonly HashSet<int> _alive = new HashSet<int>();
        private readonly List<int> _drop = new List<int>();

        // camera
        private Camera _cam;
        private Vector3 _camPos0;
        private Quaternion _camRot0;
        private float _fov0, _near0, _far0;
        private CameraClearFlags _clear0;
        private Color _bg0;
        private float _yaw, _pitch = 7f, _eye = 0.6f, _bob, _shake, _blend;

        // ánh sáng + sương (trả lại vườn khi về)
        private Light _sun, _lamp;
        private Color _sunColor0;
        private float _sunIntensity0;
        private bool _fog0;
        private FogMode _fogMode0;
        private Color _fogColor0, _ambSky0, _ambEq0, _ambGround0;
        private float _fogStart0, _fogEnd0;
        private AmbientMode _ambMode0;

        // nhịp hiệu ứng
        private float _endT = -1f, _sparkT, _steamT, _stepT, _pathT, _hintT = 6f, _ambT;
        private int _stepI, _hintLandmark = -1;
        private string _hintSide;

        public static WalkScene Enter(ServiceLocator s, WalkSession session, WalkOptions options, Action onExit)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));
            var scene = new GameObject("PawAI_Walk").AddComponent<WalkScene>();
            scene.Build(s, session, options ?? new WalkOptions(), onExit);
            return scene;
        }

        private void Build(ServiceLocator s, WalkSession session, WalkOptions o, Action onExit)
        {
            if (Application.isMobilePlatform) Screen.orientation = ScreenOrientation.Portrait;
            _session = session;
            _opt = o;
            _pets = s.Get<PetService>();
            _log = s.Get<ILog>();
            _onExit = onExit;
            WalkSimulation sim = session.Sim;
            transform.position = ArenaPos;
            _world = WalkWorld.Build(transform, sim.Map);
            _pet = HunterView.Create(transform, _pets, s.Get<EvolutionService>());
            _pet.Snap(sim.PetX, sim.PetY, sim.FaceX, sim.FaceY);
            _petRenderers = _pet.GetComponentsInChildren<Renderer>(true);
            _glow = GlowFx.Create(transform);
            _yaw = sim.Yaw * Mathf.Rad2Deg;

            _cam = Camera.main;
            if (_cam != null)
            {
                Transform ct = _cam.transform;
                _camPos0 = ct.position;
                _camRot0 = ct.rotation;
                _fov0 = _cam.fieldOfView;
                _near0 = _cam.nearClipPlane;
                _far0 = _cam.farClipPlane;
                _clear0 = _cam.clearFlags;
                _bg0 = _cam.backgroundColor;
                _cam.nearClipPlane = 0.05f;   // 2 chân bé ở sát camera
                _cam.farClipPlane = 60f;
                _paws = WalkPaws.Create(ct, _pets.Current?.Dna);
            }
            ApplyLook(_world.Look);

            WalkPlaceDef def = sim.Def;
            _hud = WalkHud.Create(transform, _pets.Current.Name + " · " + def.Name, OnHome, ToggleView, OpenMap);
            _hud.InitMap(sim.Map, _world.Look);
            _hud.SetView(true);
            if (s.TryGet(out SettingsService howSettings) && !howSettings.HasSeenHowTo("walk"))   // lần đầu đi dạo: thẻ cách chơi
            {
                howSettings.MarkHowToSeen("walk");
                _hud.ShowHowTo("Đi dạo cùng bé", BattleUi.WalkRows());
            }
            _input = new LegacyPointerInput();
            _dpi = Screen.dpi > 0 ? Mathf.Max(1f, Screen.dpi / 160f) : 1f;
            _stick = new HuntStick(_dpi, 80f, 0.12f);
            int found = sim.LandmarksFound;
            _hud.Big(def.Name, 2f);
            _hud.Hint(found == 0 ? "Kéo lên để đi, kéo ngang để xoay · chạm vào món đồ hay mặt đất để bé tự đi tới"
                                 : "Đã khám phá " + Percent(sim.Explored01) + "% · còn " + (WalkLandmarks.PerPlace - found) + " điểm mốc chưa tìm thấy", 5f);
            Sfx.Music(MusicId.Garden, 0.35f);
            Sfx.Ambience(!_world.Look.Cave);
            _log.Info("[PawAI] Đi dạo " + def.Name + " (mắt bé): khám phá " + Percent(sim.Explored01) + "%, điểm mốc " + found + "/" + WalkLandmarks.PerPlace +
                      (sim.FriendComing ? " · " + def.Friend + " đang ở nhà" : ""));
        }

        private static int Percent(float f) => Mathf.FloorToInt(f * 100f + 1e-3f);

        // ------------------------------------------------------------------ ánh sáng + sương theo nơi

        private void ApplyLook(WalkLook k)
        {
            foreach (Light l in FindObjectsByType<Light>(FindObjectsSortMode.None))
                if (l.type == LightType.Directional)
                {
                    _sun = l;
                    break;
                }
            if (_sun != null)
            {
                _sunColor0 = _sun.color;
                _sunIntensity0 = _sun.intensity;
                _sun.color = k.Sun;
                _sun.intensity = k.SunIntensity;
            }
            _fog0 = RenderSettings.fog;
            _fogMode0 = RenderSettings.fogMode;
            _fogColor0 = RenderSettings.fogColor;
            _fogStart0 = RenderSettings.fogStartDistance;
            _fogEnd0 = RenderSettings.fogEndDistance;
            _ambMode0 = RenderSettings.ambientMode;
            _ambSky0 = RenderSettings.ambientSkyColor;
            _ambEq0 = RenderSettings.ambientEquatorColor;
            _ambGround0 = RenderSettings.ambientGroundColor;
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = k.Fog;
            RenderSettings.fogStartDistance = k.FogStart;
            RenderSettings.fogEndDistance = k.FogEnd;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = k.AmbSky;
            RenderSettings.ambientEquatorColor = k.AmbEq;
            RenderSettings.ambientGroundColor = k.AmbGround;
            if (_cam != null)
            {
                _cam.clearFlags = CameraClearFlags.SolidColor;
                _cam.backgroundColor = k.Fog;
            }
            if (!k.Cave || _cam == null) return;
            _lamp = new GameObject("CaveLamp").AddComponent<Light>();   // hang tối: đèn nhỏ đi theo bé soi đường
            _lamp.transform.SetParent(_cam.transform, false);
            _lamp.transform.localPosition = new Vector3(0f, 0.3f, 0.4f);
            _lamp.type = LightType.Point;
            _lamp.range = 11f;
            _lamp.intensity = 2.4f;
            _lamp.color = new Color(0.78f, 0.86f, 1f);
            _lamp.shadows = LightShadows.None;
        }

        private void RestoreLook()
        {
            if (_sun != null)
            {
                _sun.color = _sunColor0;
                _sun.intensity = _sunIntensity0;
            }
            RenderSettings.fog = _fog0;
            RenderSettings.fogMode = _fogMode0;
            RenderSettings.fogColor = _fogColor0;
            RenderSettings.fogStartDistance = _fogStart0;
            RenderSettings.fogEndDistance = _fogEnd0;
            RenderSettings.ambientMode = _ambMode0;
            RenderSettings.ambientSkyColor = _ambSky0;
            RenderSettings.ambientEquatorColor = _ambEq0;
            RenderSettings.ambientGroundColor = _ambGround0;
            if (_lamp != null) Destroy(_lamp.gameObject);
        }

        // ------------------------------------------------------------------ nút

        private void OnHome()
        {
            if (_session.Finished) return;
            _session.Finish();
        }

        private void ToggleView()
        {
            _behind = !_behind;
            _hud.SetView(!_behind);
            _hud.Hint(_behind ? "Đang nhìn bé từ sau lưng" : "Nhìn bằng mắt bé", 1.4f);
        }

        private void OpenMap()
        {
            if (_session.Finished) return;
            WalkSimulation sim = _session.Sim;
            _stick.Up();
            _stickOn = false;
            StopDrive();
            string summary = "Khám phá " + Percent(sim.Explored01) + "% · điểm mốc " + sim.LandmarksFound + "/" + WalkLandmarks.PerPlace +
                             (sim.FriendComing ? " · " + sim.Def.Friend + " đang ở nhà" : "");
            _hud.ShowBigMap(sim, summary, i =>
            {
                WalkLandmark lm = sim.Map.Landmarks[i];
                _hud.CloseBigMap();
                if (_session.GoTo(lm.X, lm.Y))
                {
                    _hud.Hint("Bé đang đi tới " + lm.Name + "...", 2.5f);
                    _pathT = 0f;
                }
                else _hud.Hint("Chưa tìm được đường tới " + lm.Name, 2f);
            }, _hud.CloseBigMap);
        }

        // ------------------------------------------------------------------ mỗi frame

        private void Update()
        {
            if (_session == null || _hud.HowToOpen) return;   // đang đọc thẻ cách chơi: chờ
            float dt = Time.deltaTime;
            ReadInput();
            if (!_hud.MapOpen) _session.Update(dt);   // xem bản đồ to: tạm dừng, không mất giờ
            _events.Clear();
            _session.TakeEvents(_events);
            foreach (WalkEvent e in _events) OnEvent(e);
            WalkSimulation sim = _session.Sim;
            SyncViews(dt);
            Ambient(dt);
            Footsteps(dt);
            Hints(dt);
            _hud.SetTime(sim.TimeLeft / Mathf.Max(1f, sim.Config.Duration));
            WalkLoot l = sim.Loot;
            _hud.SetLoot("Hoa " + l.FlowerTotal + " · " + l.Coins + " Coin · " + l.SeedTotal + " hạt" + (l.Berries > 0 ? " · " + l.Berries + " quả mọng" : "") +
                         (l.FriendMet ? " · đã gặp " + sim.Def.Friend : ""));
            _hud.SetExplore("Khám phá " + Percent(sim.Explored01) + "% · điểm mốc " + sim.LandmarksFound + "/" + WalkLandmarks.PerPlace);
            _hud.UpdateMap(sim, _yaw);
            _hud.SetCompass(_yaw, sim);
            if (_session.Finished && _endT < 0f) _endT = 1f;
            if (_endT > 0f && !_resultShown)
            {
                _endT -= Time.deltaTime;
                if (_endT <= 0f) ShowResult();
            }
        }

        private void ReadInput()
        {
            PointerSample p = _input.Read();
            if (_session.Finished || _hud.ResultShown || _hud.MapOpen)
            {
                _stick.Up();
                _stickOn = false;
                StopDrive();
            }
            else
                switch (p.Phase)
                {
                    case PointerPhase.Began:
                        _stickOn = !_hud.IsOverButton(p.Position) && p.Position.y < Screen.height * 0.9f;
                        if (!_stickOn) break;
                        _stick.Down(p.Position.x, p.Position.y);
                        _tap = true;
                        _downPos = p.Position;
                        _downT = p.Time;
                        break;
                    case PointerPhase.Moved:
                        if (!_stickOn) break;
                        _stick.Drag(p.Position.x, p.Position.y);
                        if ((p.Position - _downPos).magnitude > 18f * _dpi) _tap = false;
                        break;
                    case PointerPhase.Ended:
                        if (!_stickOn) break;
                        if (_tap && p.Time - _downT < 0.35) Tap(p.Position);
                        _stick.Up();
                        _stickOn = false;
                        StopDrive();
                        break;
                }
            if (_stickOn && !_tap)   // kéo: lên = đi, ngang = xoay (xoay êm ở giữa, gắt dần ra mép), xuống = lùi
            {
                float x = _stick.X, y = _stick.Y;
                float turn = Mathf.Sign(x) * Mathf.Pow(Mathf.Abs(x), 1.5f);
                _session.Drive(y, turn);
                _driving = true;
            }
            _hud.SetStick(_stick.Active && !_tap, new Vector2(_stick.BaseX, _stick.BaseY), new Vector2(_stick.KnobX, _stick.KnobY));
        }

        private void StopDrive()
        {
            if (!_driving) return;
            _driving = false;
            _session.Drive(0f, 0f);
        }

        /// <summary>Chạm nhẹ: trúng món đồ / bướm / bạn nhỏ thì bé tự đi tới đó; không thì đi tới chỗ trên mặt đất.</summary>
        private void Tap(Vector2 screen)
        {
            if (_cam == null) return;
            WalkSimulation sim = _session.Sim;
            int best = 0;
            float bestD = 110f * _dpi;
            foreach (WalkItem it in sim.Items)
            {
                if (!it.Alive) continue;
                float h = it.Kind == WalkItemKind.Butterfly ? 0.8f : it.Kind == WalkItemKind.Friend ? 0.4f : 0.25f;
                Vector3 sp = _cam.WorldToScreenPoint(ArenaPos + new Vector3(it.X, h, it.Y));
                if (sp.z < 0.3f) continue;
                float d = (new Vector2(sp.x, sp.y) - screen).magnitude;
                if (d < bestD)
                {
                    bestD = d;
                    best = it.Id;
                }
            }
            if (best != 0 && _session.GoToItem(best))
            {
                WalkItem it = sim.Find(best);
                Mark(new Vector3(it.X, 0f, it.Y), new Color(1f, 0.9f, 0.5f));
                return;
            }
            Ray ray = _cam.ScreenPointToRay(new Vector3(screen.x, screen.y, 0f));
            if (!new Plane(Vector3.up, ArenaPos).Raycast(ray, out float t) || t > 55f)
            {
                _hud.Hint("Chạm xuống mặt đất chỗ muốn tới nhé", 1.6f);
                return;
            }
            Vector3 hit = ray.GetPoint(t) - ArenaPos;
            if (_session.GoTo(hit.x, hit.z)) Mark(new Vector3(hit.x, 0f, hit.z), new Color(0.6f, 0.95f, 1f));
            else _hud.Hint("Chỗ đó bé không tới được", 1.6f);
        }

        /// <summary>Vòng sáng ở chỗ vừa chạm + chấm chỉ đường hiện ngay.</summary>
        private void Mark(Vector3 local, Color c)
        {
            _glow.Ring(ArenaPos + local + Vector3.up * 0.06f, GlowFx.Hdr(c, 1.4f), 0.15f, 0.8f, 0.55f, true);
            Sfx.Play(SoundId.Pop, 0.25f, 1.3f);
            _pathT = 0f;
        }

        // ------------------------------------------------------------------ sự kiện -> hình + tiếng

        private void OnEvent(WalkEvent e)
        {
            WalkSimulation sim = _session.Sim;
            Vector3 at = transform.position + new Vector3(e.X, 0.4f, e.Y);
            WalkItemView v = _views.TryGetValue(e.Item, out WalkItemView found) ? found : null;
            switch (e.Kind)
            {
                case WalkEventKind.Picked:
                    v?.Collect(Mouth);
                    switch (e.ItemKind)
                    {
                        case WalkItemKind.Flower:
                            Popup(at, WalkPlaces.FlowerName(e.Value), WalkItemView.FlowerColors[Mathf.Clamp(e.Value, 0, 9)]);
                            Sfx.PlayVaried(SoundId.Chime, 0.35f, 0.08f);
                            _glow.Burst(at, GlowFx.Hdr(new Color(1f, 0.9f, 0.6f), 1.2f), 8, 1.4f, 0.12f, 0.5f);
                            break;
                        case WalkItemKind.Coin:
                            Popup(at, "+" + e.Value + " Coin", new Color(1f, 0.85f, 0.3f));
                            Sfx.PlayVaried(SoundId.CoinGain, 0.4f, 0.06f);
                            _glow.Burst(at, GlowFx.Hdr(new Color(1f, 0.8f, 0.3f), 1.4f), 10, 1.8f, 0.1f, 0.45f);
                            break;
                        case WalkItemKind.Berry:
                            Popup(at, "quả mọng ngon!", new Color(1f, 0.5f, 0.55f));
                            Sfx.PlayVaried(SoundId.Munch, 0.45f);
                            _pet.Sniff();
                            break;
                        default:
                            Popup(at, "+1 hạt " + CropNames.Of((CropKind)e.Value), new Color(0.6f, 0.95f, 0.5f));
                            Sfx.PlayVaried(SoundId.Pop, 0.4f);
                            break;
                    }
                    break;
                case WalkEventKind.SniffStart:
                    _pet.Sniff();
                    Sfx.PlayVaried(SoundId.Dig, 0.3f);
                    _hud.Hint("Bé đang đánh hơi... đứng yên chút nhé", 1.4f);
                    break;
                case WalkEventKind.Dug:
                    v?.Collect(Mouth);
                    Sfx.Play(SoundId.Dig, 0.5f);
                    Sfx.Play(SoundId.Treasure, 0.45f);
                    _glow.Burst(at, GlowFx.Hdr(new Color(1f, 0.85f, 0.45f), 1.6f), 16, 2.2f, 0.12f, 0.6f, gravity: 2f);
                    Popup(at, e.Seed ? "Đào được hạt " + CropNames.Of((CropKind)e.Value) + "!" : "Đào được " + e.Value + " Coin!", new Color(1f, 0.9f, 0.5f));
                    Cheer(1);
                    break;
                case WalkEventKind.FriendArrived:
                    _hud.Hint("Ơ kìa, " + sim.Def.Friend + "! Chạm vào bạn để bé chạy tới chào", 3f);
                    Sfx.Play(SoundId.Chime, 0.4f, 1.2f);
                    break;
                case WalkEventKind.FriendMet:
                    Cheer(3);
                    _hud.Big("Chào " + sim.Def.Friend + "!", 1.6f);
                    _hud.Hint(sim.Def.Friend + " đi dạo cùng bé một đoạn", 2.5f);
                    Popup(at + Vector3.up * 0.5f, "♥ +" + sim.Config.FriendCoins + " Coin", new Color(1f, 0.6f, 0.7f));
                    PetVoicePlayer.Play(VoiceMood.Hello, 0.5f);
                    _glow.Burst(at + Vector3.up * 0.4f, GlowFx.Hdr(new Color(1f, 0.55f, 0.7f), 1.3f), 14, 1.6f, 0.14f, 0.7f);
                    break;
                case WalkEventKind.FriendLeft:
                    _hud.Hint(sim.Def.Friend + " về nhà rồi, hẹn gặp lại!", 2.2f);
                    break;
                case WalkEventKind.Butterfly:
                    v?.Leave(true);
                    Cheer(1);
                    PetVoicePlayer.Play(VoiceMood.Happy, 0.35f, 0.1f);
                    _glow.Burst(at + Vector3.up * 0.4f, GlowFx.Hdr(new Color(0.8f, 0.9f, 1f), 1.2f), 8, 1.2f, 0.1f, 0.6f);
                    break;
                case WalkEventKind.Landmark:
                {
                    WalkLandmark lm = sim.Map.Landmarks[Mathf.Clamp(e.Value, 0, sim.Map.Landmarks.Count - 1)];
                    _hud.Big("Tìm thấy: " + lm.Name + "!", 2.6f);
                    string blurb = lm.Def.Blurb;
                    _hud.Hint((blurb.Length > 0 ? char.ToUpper(blurb[0]) + blurb.Substring(1) : "") + " · +" + sim.Config.LandmarkReward(sim.Place) + " Coin", 3.5f);
                    Sfx.Play(SoundId.Treasure, 0.5f);
                    Sfx.Play(SoundId.Chime, 0.4f, 1.3f);
                    Vector3 top = transform.position + new Vector3(lm.X, 1.6f, lm.Y);
                    _glow.Burst(top, GlowFx.Hdr(new Color(1f, 0.85f, 0.4f), 1.8f), 26, 3f, 0.16f, 1.1f);
                    _glow.Ring(transform.position + new Vector3(lm.X, 0.08f, lm.Y), GlowFx.Hdr(new Color(1f, 0.9f, 0.5f), 1.5f), 0.5f, lm.Reach, 0.9f, true);
                    Cheer(2);
                    break;
                }
                case WalkEventKind.Milestone:
                {
                    bool all = e.Value >= sim.Config.Milestones.Length - 1;
                    int pct = Mathf.RoundToInt(sim.Config.Milestones[Mathf.Clamp(e.Value, 0, sim.Config.Milestones.Length - 1)] * 100f);
                    int coins = e.Value < sim.Config.MilestoneCoins.Length ? sim.Config.MilestoneCoins[e.Value] : 0;
                    _hud.Big(all ? "Khám phá hết " + sim.Def.Name + "!" : "Khám phá " + pct + "% " + sim.Def.Name + "!", 2.6f);
                    _hud.Hint("+" + coins + " Coin", 2f);
                    Sfx.Play(SoundId.Win, 0.4f);
                    Cheer(all ? 4 : 2);
                    break;
                }
                case WalkEventKind.Bump:
                    _shake = 1f;
                    Sfx.Play(SoundId.Boing, 0.22f, 0.7f);
                    _glow.Burst(transform.position + new Vector3(e.X, 0.3f, e.Y), new Color(0.75f, 0.7f, 0.6f, 1f) * 0.6f, 6, 0.8f, 0.08f, 0.4f, gravity: 1.5f);
                    break;
                case WalkEventKind.TimeUp:
                    _hud.Big("Bé thấm mệt rồi, về nhà thôi!", 2f);
                    break;
            }
        }

        private Vector3 Mouth() => _behind ? _pet.Center : _cam != null ? _cam.transform.position + _cam.transform.forward * 0.35f + Vector3.down * 0.15f : _pet.Center;

        private void Cheer(int hearts)
        {
            if (_behind || _cam == null)
            {
                _pet.Cheer(hearts);
                return;
            }
            _paws?.Cheer();   // nhìn bằng mắt bé: giơ 2 chân lên + tim bay lên trước mặt (tim của hình bé sẽ bay ngay trong camera)
            Popup(_cam.transform.position + _cam.transform.forward * 1.2f + Vector3.down * 0.3f, hearts > 2 ? "♥ ♥ ♥" : "♥", new Color(1f, 0.55f, 0.65f));
        }

        private void Popup(Vector3 at, string text, Color color) => FxBurst.Popup(transform, at + Vector3.up * 0.4f, text, color, 0.26f);

        private void SyncViews(float dt)
        {
            WalkSimulation sim = _session.Sim;
            _pet.TickWalk(sim.PetX, sim.PetY, sim.FaceX, sim.FaceY, dt);
            _alive.Clear();
            foreach (WalkItem it in sim.Items)
            {
                if (!it.Alive) continue;
                _alive.Add(it.Id);
                if (!_views.TryGetValue(it.Id, out WalkItemView v) || v == null)
                {
                    v = WalkItemView.Create(transform, it, sim.Place);
                    _views[it.Id] = v;
                }
                v.Sync(it, dt);
            }
            _drop.Clear();
            foreach (KeyValuePair<int, WalkItemView> kv in _views)
            {
                WalkItemView v = kv.Value;
                if (v == null)
                {
                    _drop.Add(kv.Key);
                    continue;
                }
                if (!_alive.Contains(kv.Key) && !v.Leaving) v.Leave(false);   // đã biến mất khỏi bản đồ mà không có việc riêng
                if (!v.Done) continue;
                Destroy(v.gameObject);
                _drop.Add(kv.Key);
            }
            foreach (int id in _drop) _views.Remove(id);

            // chấm chỉ đường khi bé đang tự đi
            if (sim.AutoWalking && (_pathT -= dt) <= 0f)
            {
                _pathT = 0.45f;
                IReadOnlyList<float> path = sim.Path;
                float px = sim.PetX, py = sim.PetY;
                int dots = 0;
                for (int i = sim.PathIndex * 2; i + 1 < path.Count && dots < 14; i += 2)
                {
                    float x = path[i], y = path[i + 1], len = WalkMap.Dist(px, py, x, y);
                    for (float s = 1.2f; s < len && dots < 14; s += 1.2f, dots++)
                        _glow.Twinkle(transform.position + new Vector3(px + (x - px) * s / len, 0.08f, py + (y - py) * s / len),
                                      GlowFx.Hdr(new Color(0.65f, 0.95f, 1f), 1.2f), 0.1f, 0.5f, 0f);
                    px = x;
                    py = y;
                }
                _glow.Twinkle(transform.position + new Vector3(px, 0.1f, py), GlowFx.Hdr(new Color(1f, 0.95f, 0.6f), 1.5f), 0.22f, 0.5f);
            }
        }

        /// <summary>Lấp lánh ụ đất đánh hơi, hơi nước suối nóng, mạch nước phun, bông bồ công anh bay, đom đóm, bụi sáng trong hang.</summary>
        private void Ambient(float dt)
        {
            WalkSimulation sim = _session.Sim;
            Vector3 root = transform.position;
            if ((_sparkT -= dt) <= 0f)
            {
                _sparkT = 0.3f;
                foreach (WalkItem it in sim.Items)
                    if (it.Alive && it.Kind == WalkItemKind.Sniff && WalkMap.Dist(it.X, it.Y, sim.PetX, sim.PetY) < 22f)
                        _glow.Twinkle(root + new Vector3(it.X + UnityEngine.Random.Range(-0.25f, 0.25f), 0.25f, it.Y + UnityEngine.Random.Range(-0.2f, 0.2f)),
                                      GlowFx.Hdr(new Color(1f, 0.9f, 0.5f), 1.5f), 0.22f, 0.5f);
                if (_world.Look.Cave)   // bụi sáng lơ lửng quanh bé
                {
                    Vector2 r = UnityEngine.Random.insideUnitCircle * 9f;
                    _glow.Twinkle(root + new Vector3(sim.PetX + r.x, UnityEngine.Random.Range(0.3f, 2.2f), sim.PetY + r.y),
                                  GlowFx.Hdr(new Color(0.55f, 0.95f, 1f), 1.3f), 0.12f, 0.9f, 40f);
                }
            }
            if ((_ambT -= dt) <= 0f)
            {
                _ambT = 0.16f;
                foreach (WalkLandmark lm in sim.Map.Landmarks)
                {
                    if (WalkMap.Dist(lm.X, lm.Y, sim.PetX, sim.PetY) > 26f) continue;
                    Vector3 c = root + new Vector3(lm.X, 0f, lm.Y);
                    switch (lm.Kind)
                    {
                        case WalkLandmarkKind.DandelionHill:   // bông bồ công anh bay theo gió
                            _glow.Burst(c + new Vector3(UnityEngine.Random.Range(-2.5f, 2.5f), 0.5f, UnityEngine.Random.Range(-2.5f, 2.5f)), new Color(1f, 1f, 0.97f) * 0.9f,
                                        1, 0.35f, 0.06f, 3f, gravity: -0.12f);
                            break;
                        case WalkLandmarkKind.FairyRing:
                        case WalkLandmarkKind.FireflyNest:
                        {
                            Vector2 r = UnityEngine.Random.insideUnitCircle * 2.2f;
                            _glow.Twinkle(c + new Vector3(r.x, UnityEngine.Random.Range(0.3f, 1.6f), r.y),
                                          GlowFx.Hdr(lm.Kind == WalkLandmarkKind.FairyRing ? new Color(1f, 0.85f, 1f) : new Color(0.6f, 1f, 0.9f), 1.6f), 0.14f, 0.8f, 60f);
                            break;
                        }
                    }
                }
            }
            if ((_steamT -= dt) <= 0f)
            {
                _steamT = 0.14f;
                foreach (WalkWater w in sim.Map.Waters)   // suối nóng bốc hơi
                {
                    if (w.Kind != WalkWaterKind.HotPool || WalkMap.Dist(w.X, w.Y, sim.PetX, sim.PetY) > 28f) continue;
                    Vector2 r = UnityEngine.Random.insideUnitCircle * w.R * 0.8f;
                    _glow.Burst(root + new Vector3(w.X + r.x, 0.1f, w.Y + r.y), new Color(0.85f, 0.88f, 0.9f) * 0.35f, 1, 0.25f, 0.9f, 2.2f,
                                new Color(0f, 0f, 0f, 0f), -0.35f, 1.2f, opacity: 0.35f);
                }
                if (_world.GeyserBurst)
                    _glow.Burst(_world.GeyserTop + new Vector3(UnityEngine.Random.Range(-0.3f, 0.3f), 0f, UnityEngine.Random.Range(-0.3f, 0.3f)),
                                new Color(0.9f, 0.95f, 1f) * 0.5f, 2, 0.6f, 1.1f, 1.6f, new Color(0f, 0f, 0f, 0f), -0.6f, 1f, opacity: 0.45f);
            }
            if (_world.GeyserStarted && WalkMap.Dist(_world.GeyserTop.x - root.x, _world.GeyserTop.z - root.z, sim.PetX, sim.PetY) < 30f)
                Sfx.Play(SoundId.Splash, 0.45f, 0.8f);
        }

        /// <summary>Tiếng bước chân theo nhịp đi (trên cầu gỗ thì cao hơn chút).</summary>
        private void Footsteps(float dt)
        {
            WalkSimulation sim = _session.Sim;
            float walk01 = Mathf.Clamp01(sim.Speed / Mathf.Max(0.1f, sim.Config.MoveSpeed));
            if (walk01 < 0.08f)
            {
                _stepT = 0.05f;
                return;
            }
            if ((_stepT -= dt) > 0f) return;
            _stepT = 0.3f / Mathf.Max(0.35f, walk01);
            _stepI = (_stepI + 1) % 3;
            Sfx.Play(_stepI == 0 ? SoundId.Step0 : _stepI == 1 ? SoundId.Step1 : SoundId.Step2, _behind ? 0.14f : 0.22f,
                     (sim.OnBridge ? 1.25f : 1f) * UnityEngine.Random.Range(0.94f, 1.06f));
        }

        /// <summary>Gợi ý hướng: có điểm mốc lạ gần đây thì nói nó ở phía nào (đổi phía mới nói lại).</summary>
        private void Hints(float dt)
        {
            WalkSimulation sim = _session.Sim;
            if ((_hintT -= dt) > 0f || _hud.HintShowing) return;
            _hintT = 2f;
            int i = sim.NearestUnknown(sim.Config.HintRange, out float dist, out float bearing);
            if (i < 0)
            {
                _hintLandmark = -1;
                return;
            }
            float deg = bearing * Mathf.Rad2Deg;
            string side = Mathf.Abs(deg) < 35f ? "Phía trước" : Mathf.Abs(deg) > 135f ? "Phía sau lưng" : deg > 0f ? "Bên phải" : "Bên trái";
            if (i == _hintLandmark && side == _hintSide) return;
            _hintLandmark = i;
            _hintSide = side;
            _hud.Hint(side + " có gì đó lạ lạ... (" + Mathf.RoundToInt(dist) + " m)", 2.6f);
            _hintT = 7f;
        }

        // ------------------------------------------------------------------ camera mắt bé / sau lưng

        private void LateUpdate()
        {
            if (_cam == null || _session == null) return;
            float dt = Time.deltaTime;
            WalkSimulation sim = _session.Sim;
            float walk01 = Mathf.Clamp01(sim.Speed / Mathf.Max(0.1f, sim.Config.MoveSpeed));
            _yaw = Mathf.LerpAngle(_yaw, sim.Yaw * Mathf.Rad2Deg, 1f - Mathf.Exp(-dt * 12f));
            float pitchGoal = sim.Sniffing != 0 ? 32f : 7f;
            _pitch = Mathf.Lerp(_pitch, pitchGoal, 1f - Mathf.Exp(-dt * 5f));
            if (walk01 > 0.05f) _bob += dt * (5f + 6f * walk01);
            float headTop = _pet.Avatar != null ? _pet.Avatar.HeadTop.y - _pet.transform.position.y : 0.7f;
            _eye = Mathf.Lerp(_eye, Mathf.Clamp(headTop * 0.85f, 0.4f, 1.25f), 1f - Mathf.Exp(-dt * 3f));
            _shake = Mathf.Max(0f, _shake - dt * 3f);
            _blend = Mathf.MoveTowards(_blend, _behind ? 1f : 0f, dt / 0.35f);
            float b = _blend * _blend * (3f - 2f * _blend);

            Quaternion yawRot = Quaternion.Euler(0f, _yaw, 0f);
            Vector3 fwd = yawRot * Vector3.forward, basePos = _pet.transform.position;
            Vector3 eyePos = basePos + Vector3.up * (_eye + Mathf.Sin(_bob * 2f) * 0.022f * walk01) + fwd * 0.12f;
            if (_shake > 0f) eyePos += new Vector3(UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(-1f, 1f)) * 0.02f * _shake;
            Quaternion eyeRot = Quaternion.Euler(_pitch + Mathf.Sin(_bob * 2f) * 0.7f * walk01, _yaw, Mathf.Sin(_bob) * 1.4f * walk01);
            Vector3 target = basePos + Vector3.up * (_eye + 0.15f);
            Vector3 behindPos = target - fwd * 2.5f + Vector3.up * 0.95f;
            Quaternion behindRot = Quaternion.LookRotation(target + fwd * 1.6f - behindPos);
            _cam.transform.SetPositionAndRotation(Vector3.Lerp(eyePos, behindPos, b), Quaternion.Slerp(eyeRot, behindRot, b));
            _cam.fieldOfView = Mathf.Lerp(74f, 58f, b);

            bool showPet = b > 0.35f;
            if (showPet != _petShown)
            {
                _petShown = showPet;
                foreach (Renderer r in _petRenderers)
                    if (r != null) r.enabled = showPet;
            }
            if (_paws != null)
            {
                _paws.SetVisible(b < 0.5f);
                _paws.Tick(_bob, walk01, sim.Sniffing != 0, dt);
            }
        }

        // ------------------------------------------------------------------ về nhà

        private void ShowResult()
        {
            if (_resultShown) return;
            _resultShown = true;
            _behind = true;   // về nhà: lùi camera ra ngắm bé
            WalkResult r = _session.Result;
            var lines = new List<string>();
            if (r != null) lines.AddRange(r.Lines());
            if (_opt.Lines != null && r != null) lines.AddRange(_opt.Lines(r));
            if (r != null && r.Found == 0) lines.Insert(0, "Lần này bé chỉ dạo ngắm cảnh thôi");
            var buttons = new List<KeyValuePair<string, Action>> { new KeyValuePair<string, Action>("Về vườn", Exit) };
            if (_opt.Next != null)
            {
                KeyValuePair<string, Action> next = _opt.Next();
                if (!string.IsNullOrEmpty(next.Key) && next.Value != null)
                {
                    Action go = next.Value;
                    buttons.Add(new KeyValuePair<string, Action>(next.Key, () =>
                    {
                        Exit();
                        go();
                    }));
                }
            }
            _pet.Cheer(2);
            Sfx.Play(SoundId.Win, 0.45f);
            _hud.ShowResult("Đi dạo vui quá!", string.Join("\n", lines), buttons);
        }

        private void Exit()
        {
            if (_paws != null) Destroy(_paws.gameObject);
            RestoreLook();
            if (_cam != null)
            {
                _cam.transform.SetPositionAndRotation(_camPos0, _camRot0);
                _cam.fieldOfView = _fov0;
                _cam.nearClipPlane = _near0;
                _cam.farClipPlane = _far0;
                _cam.clearFlags = _clear0;
                _cam.backgroundColor = _bg0;
            }
            Sfx.Ambience(true);
            if (Application.isMobilePlatform) Screen.orientation = ScreenOrientation.Portrait;
            _pets.Save();
            Action done = _onExit;
            _onExit = null;
            Destroy(gameObject);
            done?.Invoke();
        }
    }
}
