using System;
using System.Collections.Generic;
using PawFit.Core;
using PawFit.Core.Audio;
using PawFit.Core.Unity;
using PawFit.Garden.View;
using PawFit.Pet;
using UnityEngine;

namespace PawFit.Battle.View
{
    /// <summary>App điền cho 1 lượt đi dạo: thêm dòng trên thẻ kết quả + nút "Đi tiếp" (null / nhãn rỗng = không có).</summary>
    public sealed class WalkOptions
    {
        public Func<WalkResult, List<string>> Lines;
        public Func<KeyValuePair<string, Action>> Next;
    }

    /// <summary>
    /// Màn Đi dạo (màn DỌC, Phase 12.4) — chơi thư giãn, không quái, không máu: bãi cỏ tròn nhìn chéo từ trên như săn quái.
    /// Kéo ngón tay bất kỳ đâu = cần điều khiển dắt bé đi; đi qua hoa / Coin / quả mọng / hạt là nhặt; đứng yên cạnh ụ đất lấp lánh
    /// thì bé tự đánh hơi rồi đào lên quà; chạm bướm = bé vờn bướm; bạn nhỏ ghé chơi thì dắt bé lại gần để chào.
    /// Hết giờ / bấm "Về nhà": thẻ kết quả. Luật ở WalkSession / WalkSimulation (C# thuần); đây chỉ đọc chạm + chạy hình / tiếng.
    /// </summary>
    public sealed class WalkScene : MonoBehaviour
    {
        private static readonly Vector3 ArenaPos = new Vector3(-300f, 0f, 0f);   // xa vườn + bãi săn quái

        private WalkSession _session;
        private WalkOptions _opt;
        private PetService _pets;
        private ILog _log;
        private Action _onExit;
        private Camera _cam;
        private Vector3 _camPos, _camFollow;
        private Quaternion _camRot;
        private float _camFov, _endT = -1f, _sparkT, _steamT;
        private WalkHud _hud;
        private HunterView _pet;
        private GlowFx _glow;
        private IPointerInput _input;
        private HuntStick _stick;
        private bool _stickOn, _resultShown;
        private readonly Dictionary<int, WalkItemView> _views = new Dictionary<int, WalkItemView>();
        private readonly List<WalkEvent> _events = new List<WalkEvent>();
        private readonly HashSet<int> _alive = new HashSet<int>();
        private readonly List<int> _drop = new List<int>();

        public static WalkScene Enter(ServiceLocator s, WalkSession session, WalkOptions options, Action onExit)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));
            var scene = new GameObject("PawFit_Walk").AddComponent<WalkScene>();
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
            WalkScenery.Build(transform, sim.Place, sim.Config.ArenaRadius);
            _pet = HunterView.Create(transform, _pets, s.Get<EvolutionService>());
            _pet.Snap(sim.PetX, sim.PetY, sim.FaceX, sim.FaceY);
            _glow = GlowFx.Create(transform);
            _cam = Camera.main;
            if (_cam != null)
            {
                _camPos = _cam.transform.position;
                _camRot = _cam.transform.rotation;
                _camFov = _cam.fieldOfView;
                _cam.fieldOfView = 50f;
            }
            WalkPlaceDef def = sim.Def;
            _hud = WalkHud.Create(transform, _pets.Current.Name + " · " + def.Name, OnHome);
            _input = new LegacyPointerInput();
            float dpi = Screen.dpi > 0 ? Mathf.Max(1f, Screen.dpi / 160f) : 1f;
            _stick = new HuntStick(dpi);
            _hud.Big(def.Name, 2f);
            _hud.Hint("Kéo để dắt bé đi dạo · đứng yên cạnh ụ đất lấp lánh để bé đánh hơi", 5f);
            Sfx.Music(MusicId.Garden, 0.4f);
            Sfx.Ambience(true);
            _log.Info("[PawFit] Đi dạo " + def.Name + (sim.FriendComing ? " · hôm nay " + def.Friend + " sẽ ghé" : ""));
        }

        private void OnHome()
        {
            if (_session.Finished) return;
            _session.Finish();
        }

        // ------------------------------------------------------------------ mỗi frame

        private void Update()
        {
            if (_session == null) return;
            float dt = Time.deltaTime;
            ReadInput();
            _session.Move(_stick.X, _stick.Y);
            _session.Update(dt);
            _events.Clear();
            _session.TakeEvents(_events);
            foreach (WalkEvent e in _events) OnEvent(e);
            SyncViews(dt);
            Ambient(dt);
            WalkSimulation sim = _session.Sim;
            _hud.SetTime(sim.TimeLeft / Mathf.Max(1f, sim.Config.Duration));
            WalkLoot l = sim.Loot;
            _hud.SetLoot("Hoa " + l.FlowerTotal + " · " + l.Coins + " Coin · " + l.SeedTotal + " hạt" + (l.Berries > 0 ? " · " + l.Berries + " quả mọng" : "") +
                         (l.FriendMet ? " · đã gặp " + sim.Def.Friend : ""));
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
            if (_session.Finished || _hud.ResultShown)
            {
                _stick.Up();
                _stickOn = false;
            }
            else
                switch (p.Phase)
                {
                    case PointerPhase.Began:
                        _stickOn = !_hud.IsOverButton(p.Position) && p.Position.y < Screen.height * 0.86f;
                        if (_stickOn) _stick.Down(p.Position.x, p.Position.y);
                        break;
                    case PointerPhase.Moved:
                        if (_stickOn) _stick.Drag(p.Position.x, p.Position.y);
                        break;
                    case PointerPhase.Ended:
                        _stick.Up();
                        _stickOn = false;
                        break;
                }
            _hud.SetStick(_stick.Active, new Vector2(_stick.BaseX, _stick.BaseY), new Vector2(_stick.KnobX, _stick.KnobY));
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
                    v?.Collect(() => _pet.Center);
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
                    v?.Collect(() => _pet.Center);
                    Sfx.Play(SoundId.Dig, 0.5f);
                    Sfx.Play(SoundId.Treasure, 0.45f);
                    _glow.Burst(at, GlowFx.Hdr(new Color(1f, 0.85f, 0.45f), 1.6f), 16, 2.2f, 0.12f, 0.6f, gravity: 2f);
                    Popup(at, e.Seed ? "Đào được hạt " + CropNames.Of((CropKind)e.Value) + "!" : "Đào được " + e.Value + " Coin!", new Color(1f, 0.9f, 0.5f));
                    _pet.Cheer(1);
                    break;
                case WalkEventKind.FriendArrived:
                    _hud.Hint(sim.Def.Friend + " ghé chơi kìa! Dắt bé lại gần để chào", 3f);
                    Sfx.Play(SoundId.Chime, 0.4f, 1.2f);
                    break;
                case WalkEventKind.FriendMet:
                    _pet.Cheer(3);
                    _hud.Big("Chào " + sim.Def.Friend + "!", 1.6f);
                    Popup(at + Vector3.up * 0.5f, "♥ +" + sim.Config.FriendCoins + " Coin", new Color(1f, 0.6f, 0.7f));
                    Sfx.PlayVaried(SoundId.Giggle, 0.5f);
                    _glow.Burst(at + Vector3.up * 0.4f, GlowFx.Hdr(new Color(1f, 0.55f, 0.7f), 1.3f), 14, 1.6f, 0.14f, 0.7f);
                    break;
                case WalkEventKind.FriendLeft:
                    v?.Leave(false);
                    break;
                case WalkEventKind.Butterfly:
                    v?.Leave(true);
                    _pet.Cheer(1);
                    Sfx.PlayVaried(SoundId.Happy, 0.35f, 0.1f);
                    _glow.Burst(at + Vector3.up * 0.4f, GlowFx.Hdr(new Color(0.8f, 0.9f, 1f), 1.2f), 8, 1.2f, 0.1f, 0.6f);
                    break;
                case WalkEventKind.TimeUp:
                    _hud.Big("Bé thấm mệt rồi, về nhà thôi!", 2f);
                    break;
            }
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
                if (!_alive.Contains(kv.Key) && !v.Leaving) v.Leave(false);   // đã biến mất khỏi bãi mà không có việc riêng
                if (!v.Done) continue;
                Destroy(v.gameObject);
                _drop.Add(kv.Key);
            }
            foreach (int id in _drop) _views.Remove(id);
        }

        /// <summary>Ụ đất đánh hơi lấp lánh; suối nước nóng bốc hơi; hang pha lê có bụi sáng bay lơ lửng.</summary>
        private void Ambient(float dt)
        {
            WalkSimulation sim = _session.Sim;
            if ((_sparkT -= dt) <= 0f)
            {
                _sparkT = 0.3f;
                foreach (WalkItem it in sim.Items)
                    if (it.Alive && it.Kind == WalkItemKind.Sniff)
                        _glow.Twinkle(transform.position + new Vector3(it.X + UnityEngine.Random.Range(-0.25f, 0.25f), 0.25f, it.Y + UnityEngine.Random.Range(-0.2f, 0.2f)),
                                      GlowFx.Hdr(new Color(1f, 0.9f, 0.5f), 1.5f), 0.22f, 0.5f);
                if (sim.Place == 4)
                {
                    Vector2 r = UnityEngine.Random.insideUnitCircle * sim.Config.ArenaRadius;
                    _glow.Twinkle(transform.position + new Vector3(r.x, UnityEngine.Random.Range(0.4f, 1.6f), r.y),
                                  GlowFx.Hdr(new Color(0.55f, 0.95f, 1f), 1.3f), 0.18f, 0.9f, 40f);
                }
            }
            if (sim.Place == 3 && (_steamT -= dt) <= 0f)
            {
                _steamT = 0.12f;
                Vector3 p = transform.position + WalkScenery.SteamSpot(UnityEngine.Random.Range(0, 3), sim.Config.ArenaRadius) +
                            new Vector3(UnityEngine.Random.Range(-0.8f, 0.8f), 0f, UnityEngine.Random.Range(-0.6f, 0.6f));
                _glow.Burst(p, new Color(0.85f, 0.88f, 0.9f) * 0.35f, 1, 0.25f, 0.9f, 2.2f, new Color(0f, 0f, 0f, 0f), -0.35f, 1.2f, opacity: 0.35f);
            }
        }

        /// <summary>Camera nhìn chéo từ trên xuống đi theo bé (như săn quái).</summary>
        private void LateUpdate()
        {
            if (_cam == null || _session == null) return;
            float dt = Time.deltaTime;
            WalkSimulation sim = _session.Sim;
            Vector3 want = new Vector3(sim.PetX, 0f, sim.PetY);
            float limit = sim.Config.ArenaRadius * 0.45f;
            if (want.magnitude > limit) want = want.normalized * limit;
            _camFollow = Vector3.Lerp(_camFollow, want, 1f - Mathf.Exp(-dt * 3.5f));
            float aspect = Mathf.Max(0.3f, _cam.aspect);
            float dist = 1f + Mathf.Clamp(0.56f / aspect - 1f, 0f, 0.6f);
            Vector3 focus = ArenaPos + _camFollow + new Vector3(0f, 0f, 0.6f);
            Vector3 eye = focus + new Vector3(0f, 14f, -8.8f) * dist;
            _cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(focus - eye));
        }

        // ------------------------------------------------------------------ về nhà

        private void ShowResult()
        {
            if (_resultShown) return;
            _resultShown = true;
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
            if (_cam != null)
            {
                _cam.transform.SetPositionAndRotation(_camPos, _camRot);
                _cam.fieldOfView = _camFov;
            }
            if (Application.isMobilePlatform) Screen.orientation = ScreenOrientation.Portrait;
            _pets.Save();
            Action done = _onExit;
            _onExit = null;
            Destroy(gameObject);
            done?.Invoke();
        }
    }
}
