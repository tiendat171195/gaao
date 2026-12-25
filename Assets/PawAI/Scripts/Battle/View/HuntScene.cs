using System;
using System.Collections.Generic;
using PawAI.Core;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Garden.Scenery;
using PawAI.Garden.View;
using PawAI.Pet;
using PawAI.Pet.View;
using UnityEngine;

namespace PawAI.Battle.View
{
    /// <summary>Dữ liệu App điền cho 1 lần đi săn: màn nào + chữ trên thẻ kết quả + các nút sau trận.</summary>
    public sealed class HuntOptions
    {
        public int Stage;

        /// <summary>true = kiểu "Vẽ đường săn" (G70, bản thử chương 1); false = kiểu cũ (kéo để chạy).</summary>
        public bool Path;

        /// <summary>Hạt giống của trận; 0 = theo giờ máy (bình thường). Khác 0: công cụ xem trước dựng lại đúng 1 trận.</summary>
        public ulong Seed;

        /// <summary>Mã màn ("1-3"), tên màn, tên vùng (hiện lúc vào trận).</summary>
        public string Code;
        public string Title;
        public string RegionName;

        /// <summary>Hết trận: App trả các dòng cho thẻ kết quả (sao, Coin, mở màn / vùng mới...).</summary>
        public Func<HuntSession, List<string>> Lines;

        /// <summary>Nút "Đánh lại" (rời màn rồi gọi), null = không có.</summary>
        public Action Again;

        /// <summary>Nút "Đánh tiếp" (App quyết theo kết quả: có màn sau đã mở + bé đủ sức). null / nhãn rỗng = không có.</summary>
        public Func<HuntSession, KeyValuePair<string, Action>> Next;
    }

    /// <summary>
    /// Màn Săn quái kiểu mới (màn DỌC, Phase 11.4) — bãi rừng tròn nhìn từ trên xuống, quái kéo vào từ mép theo đợt.
    /// Kéo ngón tay bất kỳ đâu = cần điều khiển cho bé chạy né vùng đỏ; thả tay = bé đứng yên TỰ ĐÁNH quái gần nhất
    /// (luôn tự lao tới cào cận chiến; có hệ thì cào + cách áp sát theo hệ, Dat 13/12). 3 nút chiêu theo hệ mở dần theo tiến hóa: chiêu hệ (Child), thủ hệ (Teen),
    /// Tuyệt chiêu (Adult, cần đầy Nộ). Luật ở HuntSession / HuntSimulation (C# thuần); đây chỉ đọc chạm, chạy hoạt cảnh + tiếng
    /// theo sự kiện, camera nhìn chéo từ trên đi theo bé.
    /// Phase 24: nút Vồ (đòn nặng của loài), né đẹp thì chậm lại 1 nhịp + "PHẢN ĐÒN!", khựng hình khi vồ / chí mạng / phá thế,
    /// chữ "Khắc hệ!" / "Kháng", chuỗi đòn, mục tiêu màn (hái quả, giữ tổ chim, hạ đầu đàn), trùm sang giai đoạn 2.
    /// </summary>
    public sealed partial class HuntScene : MonoBehaviour
    {
        private static readonly Vector3 ArenaPos = new Vector3(300f, 0f, 0f);   // xa vườn, camera không thấy vườn

        private HuntSession _session;
        private HuntOptions _opt;
        private PetService _pets;
        private ILog _log;
        private Action _onExit;
        private Camera _cam;
        private Vector3 _camPos, _camFollow;
        private ArenaScene _scenic;   // cảnh đẹp chương 1–3 (null = bãi khối cũ)
        private ArenaWaterFx _water;  // Hồ Sương: lội nước cạn (null = bãi khô)
        private bool _fogSaved, _fog0;
        private FogMode _fogMode0;
        private float _fogStart0, _fogEnd0;
        private Color _fogColor0, _camBg0;
        private Quaternion _camRot;
        private float _camFov, _shake, _slow, _slowScale = 0.4f, _freeze, _endT = -1f, _introT = 5f, _weakHintT;
        private bool _pounceTaught;

        // đầu ải: tên ải → 3 · 2 · 1 · "ĐÁNH!" — tới lúc đó quái và bé đứng yên, chưa nhận kéo / nút (Dat 16/12)
        private const float TitleSeconds = 1.6f;
        private FightCountdown _count;
        private HuntTutorial _tut;
        private SettingsService _settings;
        private HuntHud _hud;
        private HunterView _hunter;
        private GlowFx _glow;
        private HuntFx _fx;
        private IPointerInput _input;
        // G60 "đánh theo tay": 1 ngón làm hết — kéo chạy, chạm Vồ / đỡ, vuốt lướt né, giữ yên khiên, vẽ ấn ra chiêu (vẽ ở đâu nhắm quái gần đó)
        private DuelGestures _gestures;
        private GestureLayer _layer;
        private RuneCoach _coach;
        private bool _touching, _resultShown, _movedOnce;
        private readonly Dictionary<int, MonsterView> _monsters = new Dictionary<int, MonsterView>();
        private readonly List<HuntEvent> _events = new List<HuntEvent>();
        private readonly List<int> _drop = new List<int>();
        private readonly HashSet<int> _alive = new HashSet<int>();

        public static HuntScene Enter(ServiceLocator s, HuntOptions options, Action onExit)
        {
            if (options == null) throw new ArgumentNullException(nameof(options));
            var scene = new GameObject("PawAI_Hunt").AddComponent<HuntScene>();
            scene.Build(s, options, onExit);
            return scene;
        }

        private void Build(ServiceLocator s, HuntOptions o, Action onExit)
        {
            if (Application.isMobilePlatform) Screen.orientation = ScreenOrientation.Portrait;   // đi săn kiểu mới: màn dọc như vườn
            _opt = o;
            _pets = s.Get<PetService>();
            _log = s.Get<ILog>();
            _onExit = onExit;
            var adv = s.Get<AdventureService>();
            _path = o.Path && adv.HasPath(o.Stage);
            _session = adv.StartHunt(o.Stage, o.Seed != 0UL ? o.Seed : (ulong)DateTime.UtcNow.Ticks, _path ? HuntPathConfig.Create() : null);
            _session.Events = s.TryGet(out EventBus bus) ? bus : null;   // hết trận báo BattleEnded (nhiệm vụ ngày)
            transform.position = ArenaPos;
            foreach (MonsterKind k in _session.Plan.Kinds) MonsterSculpt.Warm(k, _session.Plan.Region);
            _scenic = ArenaBuilder.BuildClearing(transform, _session.Plan.Region, _session.Sim.Config.ArenaRadius);
            ArenaSolids.Set(ArenaPos, _session.Sim.Arena.Obstacles);   // hình bé không đâm đầu / đuôi xuyên cây, đá
            _hunter = HunterView.Create(transform, _pets, s.Get<EvolutionService>());
            _hunter.Snap(_session.Sim.Hunter);
            _hunter.Steps.Volume = 0.65f;
            _hunter.Steps.Ground = _ => _session.Sim.Arena.WaterAt(_session.Sim.Hunter.X, _session.Sim.Hunter.Y) > 0.5f ? StepGround.Water : StepGround.Grass;
            _glow = GlowFx.Create(transform);
            if (_scenic != null && _scenic.Shallow) _water = ArenaWaterFx.Create(transform, ArenaPos.y + _scenic.WaterY);
            _fx = HuntFx.Create(transform, _glow, _session, _hunter, id => _monsters.TryGetValue(id, out MonsterView v) ? v : null);
            _fx.Shake = Shake;
            _cam = Camera.main;
            if (_cam != null)
            {
                _camPos = _cam.transform.position;
                _camRot = _cam.transform.rotation;
                _camFov = _cam.fieldOfView;
                _cam.fieldOfView = CamFov;
                ApplyFog();
            }
            _hud = HuntHud.Create(transform, _pets.Current.Name, OnQuit, () => Press(0), () => Press(1), () => Press(2), () => Press(3), _path ? null : (Action)OnAuto);
            _hud.SetElement(_session.Sim.Kit.Element);
            // lần đầu đi săn: vài bong bóng Mẹo ngắn, KHÔNG chặn màn (thay thẻ cách chơi cũ). Xong hết mới đánh dấu đã xem — bỏ giữa chừng thì lần sau hiện lại.
            if (s.TryGet(out _settings) && !_settings.HasSeenHowTo(HowToKey))
                _tut = _path ? HuntTutorial.ForPath(LoopName(1)) : new HuntTutorial(_session.Sim.PounceDef.Name, _session.Sim.SkillDef?.Name);
            _input = new LegacyPointerInput();
            _gestures = new DuelGestures();
            _gestures.SetView(0f, 1f);   // camera săn nhìn dọc +Y của bãi: "lên" trên màn = tiến vào bãi
            _gestures.SetRunes(_session.Sim.Kit.Element);
            _coach = new RuneCoach();
            Color runeColor = _path && _session.Sim.Kit.Element == BattleElement.None ? KittenColor : DuelScene.TrailColor(_session.Sim.Kit.Element);
            _layer = GestureLayer.Create(transform);
            _layer.SetColor(runeColor);
            if (_path) _hud.UsePath(_session.Sim.Kit.Element, runeColor);
            _hud.SetSkillRune(0, _gestures.SkillRune, runeColor);
            _hud.SetSkillRune(2, _gestures.UltimateRune, new Color(1f, 0.62f, 0.26f));
            _hud.Big(o.Code + " · " + o.Title, TitleSeconds);
            _count = new FightCountdown(TitleSeconds);
            if (_tut != null || _path) _introT = 0f;   // nhắc nút Vồ / chiêu đã nằm trong các bước Mẹo
            if (_tut == null || (_session.Plan.Goal != HuntGoal.Clear && _session.Plan.Goal != HuntGoal.Boss))
                _hud.Hint(_session.Plan.Goal == HuntGoal.Clear || _session.Plan.Goal == HuntGoal.Boss
                    ? _path ? "Vẽ xuyên qua đàn để chém · vẽ hình trên đầu quái để phá ấn" : "Kéo để chạy · vuốt nhanh = lướt né · vẽ ấn ở chỗ quái = chiêu"
                    : "Mục tiêu: " + _session.Plan.GoalText, 5f);
            UpdateHud();
            Sfx.Music(MusicId.Hunt, 0.36f);
            _log.Info("[PawAI] Đi săn: " + o.Code + " " + o.Title + " · " + _session.Plan.TotalMonsters + " quái · " +
                      HuntSkills.Describe(_session.Sim.Kit));
        }

        private void OnQuit()
        {
            if (_session.Finished) return;
            _session.Quit();
        }

        /// <summary>
        /// Nút Tự đánh (Phase 27 mốc 3): chưa dạy đủ thì nhắc đánh thêm mấy trận; đủ thì bật / tắt cho bé tự đánh theo cách bạn dạy.
        /// </summary>
        private void OnAuto()
        {
            if (_session.Finished || !_count.Done) return;
            if (!_session.CanAuto)
            {
                int left = Mathf.Max(1, _session.FightsToLearn - _session.Taught);
                _hud.Hint("Bé đang học cách bạn đánh. Bạn tự đánh thêm " + left + " trận nữa là bé tự săn được", 2.6f);
                return;
            }
            bool on = !_session.Auto;
            _session.SetAuto(on);
            _hud.Hint(on ? "Bé tự đánh theo cách bạn dạy · kéo hoặc bấm chiêu là lấy lại tay" : "Bạn đánh tiếp nhé", 2f);
        }

        /// <summary>Bấm nút chiêu: chưa mở thì nhắc mở khi lớn tới đâu (Sim cũng báo Locked).</summary>
        private void Press(int slot) => Press(slot, false);

        /// <summary>tap = chạm trên bãi (G60): đúng lúc lóe vàng là đỡ đòn, không thì Vồ.</summary>
        private void Press(int slot, bool tap)
        {
            if (_session.Finished || !_count.Done) return;
            if (slot == 3)
            {
                if (!(tap ? _session.Tap() : _session.Pounce()) && _session.Sim.Hunter.PounceCd <= 0f && _session.Sim.Hunter.Action != HunterAction.Pounce)
                    _hud.Hint("Lại gần quái hơn chút rồi " + _session.Sim.PounceDef.Name.ToLowerInvariant() + "!", 1.4f);
                return;
            }
            bool ok = slot == 0 ? _session.Skill() : slot == 1 ? _session.Defend() : _session.Ultimate();
            if (!ok && slot == 2 && _session.Sim.UltimateDef != null && !_session.Sim.RageFull)
                _hud.Hint("Nộ chưa đầy — đánh trúng, né sát vùng đỏ, hạ quái để tích Nộ", 1.8f);
        }

        // ------------------------------------------------------------------ mỗi frame

        private void Update()
        {
            if (_session == null || _hud.HowToOpen) return;   // đang đọc thẻ cách chơi: chờ
            float dt = Time.deltaTime;
            if (!_count.Done && !_session.Finished && Countdown(dt)) return;
            if (_cine != null && RunCine(dt)) return;   // G72: đang cận mặt, trận đứng yên
            if (_freeze > 0f)   // khựng hình rất ngắn khi vồ trúng / chí mạng / phá thế: đòn có "lực"
            {
                _freeze -= dt;
                dt *= 0.05f;
            }
            else if (_slow > 0f)   // Tuyệt chiêu / né đẹp: chậm lại 1 nhịp cho đã mắt
            {
                _slow -= dt;
                dt *= _slowScale;
            }
            if (_path) ReadPath();
            else
            {
                ReadInput();
                _session.Move(_gestures.MoveX, _gestures.MoveY);
            }
            _session.Update(dt);
            _events.Clear();
            _session.TakeEvents(_events);
            HuntEvent? opener = null;
            foreach (HuntEvent e in _events)
            {
                if (opener == null && OpensCine(e)) opener = e;   // từ đây trở đi giữ lại, phát lúc cảnh xong
                if (opener != null)
                {
                    _held.Add(e);
                    continue;
                }
                OnEvent(e);
                _fx.OnEvent(e);
            }
            if (opener != null)
            {
                CineKind kind = opener.Value.Kind == HuntEventKind.Ultimate ? CineKind.Ultimate : CineKind.Storm;
                int bit = 1 << (int)kind;
                OpenCine(kind, (_cineSeen & bit) != 0, _session.Sim.Kit.Element, kind == CineKind.Storm ? "Bão nét!" : _session.Sim.UltimateDef != null ? _session.Sim.UltimateDef.Name : "Tuyệt chiêu");
                _cineSeen |= bit;
                return;   // hình trên bãi (quái gục, số máu, thắng trận) chờ tới lúc về mới đổi, cùng nhịp với các sự kiện đã giữ
            }
            SyncViews(dt);
            UpdateHud();
            if (_session.Finished && _endT < 0f) _endT = 1.2f;
            if (_endT > 0f && !_resultShown)
            {
                _endT -= Time.deltaTime;
                if (_endT <= 0f) ShowResult();
            }
        }

        /// <summary>Đầu ải: tên ải → 3 · 2 · 1 → "ĐÁNH!". Trong lúc đếm trận chưa chạy, bé / quái thở tại chỗ. true = còn đang đếm.</summary>
        private bool Countdown(float dt)
        {
            int beat = _count.Tick(dt);
            if (beat > 0)
            {
                _hud.Count(beat, _count.BeatSeconds * 0.95f);
                Sfx.Note(SoundId.CountBeat, beat == 1 ? 2 : 0, 0.5f);
            }
            else if (beat == 0)
            {
                _hud.Big("ĐÁNH!", 0.9f);
                Sfx.Play(SoundId.Fight, 0.5f);
                return false;
            }
            _input.Read();   // bỏ chạm trong lúc đếm
            SyncViews(dt);
            UpdateHud();
            return true;
        }

        /// <summary>Chạm ngoài các nút = cần điều khiển nổi (gốc ở chỗ chạm), nhấc tay = đứng yên.</summary>
        private void ReadInput()
        {
            PointerSample p = _input.Read();
            float h = Mathf.Max(1f, Screen.height);
            float now = Time.unscaledTime;
            if (_session.Finished || _hud.ResultShown)
            {
                if (_touching)
                {
                    _gestures.Cancel();
                    _layer.End();
                }
                _touching = false;
            }
            else
                switch (p.Phase)
                {
                    case PointerPhase.Began:
                        _touching = !_hud.IsOverButton(p.Position) && p.Position.y < Screen.height * 0.86f;
                        if (_touching)
                        {
                            _gestures.Begin(p.Position.x / h, p.Position.y / h, now);
                            _layer.Begin(p.Position);
                        }
                        break;
                    case PointerPhase.Moved:
                        if (_touching)
                        {
                            _gestures.Move(p.Position.x / h, p.Position.y / h, now);
                            _layer.Move(p.Position, _gestures.Drawing);
                        }
                        break;
                    case PointerPhase.Ended:
                        if (_touching)
                        {
                            DuelGesture g = _gestures.End(p.Position.x / h, p.Position.y / h, now);
                            _layer.End();
                            OnGesture(g, p.Position);
                        }
                        _touching = false;
                        break;
                }
            if (_touching && _gestures.Poll(now) == DuelGesture.Hold) OnGesture(DuelGesture.Hold, new Vector2(_gestures.X, _gestures.Y) * h);
            bool moving = _gestures.MoveX != 0f || _gestures.MoveY != 0f;
            _hud.SetStick(_touching && !_gestures.Drawing && moving, new Vector2(_gestures.StartX, _gestures.StartY) * h, new Vector2(_gestures.X, _gestures.Y) * h);
            _layer.Hold(new Vector2(_gestures.StartX, _gestures.StartY) * h, _touching ? _gestures.Hold01 : 0f, _session.Sim.DefendReady);
            if (!_movedOnce && moving) _movedOnce = true;
            if (moving) _tut?.OnMoved();
            Coach();
        }

        /// <summary>Bảng ấn hướng dẫn giữa màn: chiêu hệ / Tuyệt chiêu vừa sẵn sàng mà trận này chưa vẽ trúng lần nào.</summary>
        private void Coach()
        {
            HuntSimulation sim = _session.Sim;
            Shape want = _session.Auto ? Shape.None
                : _coach.Want(sim.SkillReady && sim.SkillDef != null, sim.UltimateReady && sim.UltimateDef != null,
                              _gestures.SkillRune, _gestures.UltimateRune, Time.unscaledDeltaTime, out bool ult0);
            bool ult = want != Shape.None && want == _gestures.UltimateRune && want != _gestures.SkillRune;
            if (want == Shape.None)
            {
                _layer.Guide(Shape.None, null, null);
                return;
            }
            HuntSkillDef def = ult ? sim.UltimateDef : sim.SkillDef;
            _layer.Guide(want, "Vẽ " + ShapeBook.Name(want) + " ở chỗ quái", def != null ? def.Name : "");
        }

        /// <summary>Điểm trên mặt bãi (toạ độ bãi) dưới điểm màn hình: vẽ ấn ở đâu, chiêu nhắm quái gần đó.</summary>
        private bool GroundAt(Vector2 screen, out float x, out float y)
        {
            x = y = 0f;
            if (_cam == null) return false;
            Ray r = _cam.ScreenPointToRay(new Vector3(screen.x, screen.y, 0f));
            if (Mathf.Abs(r.direction.y) < 1e-4f) return false;
            float t = (ArenaPos.y - r.origin.y) / r.direction.y;
            if (t <= 0f) return false;
            Vector3 hit = r.origin + r.direction * t - ArenaPos;
            x = hit.x;
            y = hit.z;
            return true;
        }

        /// <summary>Gesture → thao tác. Nút trên HUD vẫn bấm được như cũ (thay cho vẽ).</summary>
        private void OnGesture(DuelGesture g, Vector2 at)
        {
            if (!_count.Done) return;
            HuntSimulation sim = _session.Sim;
            HuntConfig hc = sim.Config;
            float hgt = Mathf.Max(1f, Screen.height);
            switch (g)
            {
                case DuelGesture.Drag:
                    if (_gestures.LastRune == Shape.None && _gestures.NearRune != Shape.None)   // vẽ gần giống: chỉ lại ấn
                    {
                        _layer.Say(at, "Gần giống " + ShapeBook.Glyph(_gestures.NearRune) + " — vẽ gọn hơn", new Color(0.8f, 0.8f, 0.85f));
                        _coach.Remind(_gestures.NearRune);
                    }
                    return;
                case DuelGesture.Tap:
                    Press(3, true);
                    return;
                case DuelGesture.Hold:
                    Press(1);
                    return;
                case DuelGesture.Flick:
                {
                    bool ok = _session.Roll(_gestures.FlickX, _gestures.FlickY);
                    Vector2 d = at - new Vector2(_gestures.StartX, _gestures.StartY) * hgt;
                    _layer.Flick(at, d, ok);
                    if (!ok)
                    {
                        _layer.Say(at, sim.RollsLeft <= 0 ? "Hết lượt lướt" : "Đang bận", new Color(0.75f, 0.75f, 0.8f));
                        Sfx.Play(SoundId.Wrong, 0.25f, 1.3f);
                    }
                    return;
                }
                case DuelGesture.Rune:
                {
                    bool ult = _gestures.LastSlot == 3;
                    int grade = HandPlay.RuneGrade(_gestures.LastScore, hc);
                    Vector2 c = new Vector2(_gestures.RuneCenterX, _gestures.RuneCenterY) * hgt;
                    bool aimed = GroundAt(c, out float ax, out float ay);
                    bool ok = ult ? (aimed ? _session.Ultimate(grade, ax, ay) : _session.Ultimate(grade))
                                  : (aimed ? _session.Skill(grade, ax, ay) : _session.Skill(grade));
                    HuntSkillDef def = ult ? sim.UltimateDef : sim.SkillDef;
                    string name = def == null ? (ult ? "Mở khi lên Adult" : "Mở khi lên Child")
                        : ok ? def.Name : ult ? "Chưa đủ Nộ" : "Đang hồi chiêu";
                    _layer.RuneHit(c, _gestures.RuneSize * hgt, _gestures.LastRune, grade, name, ok);
                    if (ok) _coach.Cast(_gestures.LastRune);
                    else Sfx.Play(SoundId.Wrong, 0.25f, 1.3f);
                    return;
                }
            }
        }

        private void OnEvent(HuntEvent e)
        {
            HuntSimulation sim = _session.Sim;
            MonsterView mv = e.Monster >= 0 && _monsters.TryGetValue(e.Monster, out MonsterView found) ? found : null;
            Vector3 at = mv != null ? mv.Center : ArenaPos + new Vector3(e.X, 0.6f, e.Y);
            _tut?.OnEvent(e.Kind);
            switch (e.Kind)
            {
                case HuntEventKind.WaveStart:
                    bool bossWave = _session.Plan.Boss && e.Value == sim.WaveCount - 1;
                    _hud.Big(bossWave ? "TRÙM XUẤT HIỆN!" : "Đợt " + (e.Value + 1) + "/" + sim.WaveCount, 1.4f);
                    Sfx.Play(bossWave ? SoundId.BossIn : SoundId.WaveIn, bossWave ? 0.65f : 0.5f);
                    if (bossWave) Sfx.Music(MusicId.Boss, 0.38f);
                    break;
                case HuntEventKind.Spawn:
                    EnsureView(sim.Find(e.Monster));
                    break;
                case HuntEventKind.Telegraph:
                    if (mv != null && mv.Monster.Def.Boss) Sfx.Play(SoundId.MonsterRoar, 0.4f, 1.05f);   // trùm lấy đà: tiếng gầm trầm
                    break;
                case HuntEventKind.Attack:
                    if (e.Value == (int)MonsterMove.Smash) Sfx.PlayVaried(SoundId.HitHeavy, 0.45f, 0.08f);
                    break;
                case HuntEventKind.Charge:
                    Sfx.PlayVaried(SoundId.WhooshHeavy, 0.4f, 0.06f);
                    break;
                case HuntEventKind.Hit:
                {
                    mv?.Hit();
                    if (mv != null && UnityEngine.Random.value < (mv.Monster.Def.Boss ? 0.3f : 0.12f)) Sfx.Play(SoundId.MonsterHurt, 0.3f, mv.Monster.Def.Boss ? 0.8f : 1.1f);
                    if (_water != null && (mv == null || mv.Monster.Def.Flying <= 0f) && _session.Sim.Arena.WaterAt(e.X, e.Y) > 0.5f) _water.Splash(at, e.Crit ? 0.35f : 0.22f);
                    var look = (HuntLook)e.Value;
                    bool light = look == HuntLook.Bite || look == HuntLook.Swipe || look == HuntLook.Peck;
                    Sfx.PlayVaried(e.Crit ? SoundId.HitCrit : light ? SoundId.HitLight : SoundId.HitHeavy, look == HuntLook.Bolt ? 0.3f : 0.55f, 0.08f);
                    bool weak = (e.Tag & HuntHitTag.Weak) != 0, resist = (e.Tag & HuntHitTag.Resist) != 0;
                    Color num = e.Crit ? new Color(1f, 0.85f, 0.3f) : weak ? new Color(1f, 0.62f, 0.4f) : resist ? new Color(0.7f, 0.72f, 0.78f) : Color.white;
                    float big = e.Crit || (e.Tag & (HuntHitTag.Open | HuntHitTag.Counter)) != 0 ? 0.25f : weak ? 0.2f : resist ? 0.14f : 0.17f;
                    if ((e.Tag & HuntHitTag.Finisher) != 0)
                    {
                        OnFinisher(e, at);
                        break;
                    }
                    if (_path && PathNumber(e, at, mv, num, big)) break;
                    FxBurst.Popup(transform, at + Vector3.up * 0.4f, Mathf.Max(1, Mathf.RoundToInt(e.Amount)).ToString(), num, big);
                    if ((e.Tag & HuntHitTag.Counter) != 0) FxBurst.Popup(transform, at + Vector3.up * 0.85f, "PHẢN ĐÒN!", new Color(0.65f, 0.95f, 1f), 0.22f);
                    else if ((e.Tag & HuntHitTag.Open) != 0) FxBurst.Popup(transform, at + Vector3.up * 0.85f, "Trúng chỗ hở!", new Color(1f, 0.85f, 0.35f), 0.2f);
                    else if (weak && _weakHintT <= 0f)
                    {
                        FxBurst.Popup(transform, at + Vector3.up * 0.85f, "Khắc hệ!", new Color(1f, 0.7f, 0.35f), 0.18f);
                        _weakHintT = 1.2f;   // không đè chữ liên tục khi đạn hệ bắn đều
                    }
                    else if (resist && _weakHintT <= 0f)
                    {
                        FxBurst.Popup(transform, at + Vector3.up * 0.85f, "Kháng", new Color(0.72f, 0.75f, 0.82f), 0.15f);
                        _weakHintT = 1.2f;
                    }
                    if (e.Crit) Shake(0.04f);
                    if ((e.Tag & (HuntHitTag.Open | HuntHitTag.Counter)) != 0 || (e.Crit && !light && look != HuntLook.Bolt)) _freeze = Mathf.Max(_freeze, 0.06f);
                    break;
                }
                case HuntEventKind.Pounce:
                    _hunter.OnPounce();
                    Sfx.PlayVaried(SoundId.Pounce, 0.55f, 0.08f);
                    if (UnityEngine.Random.value < 0.4f) PetVoicePlayer.Play(VoiceMood.Attack, 0.45f);
                    _pounceTaught = true;
                    break;
                case HuntEventKind.Roll:
                    Sfx.Play(SoundId.Dash, 0.45f);
                    break;
                case HuntEventKind.PerfectDodge:   // G60: né chuẩn — quái chậm hẳn lại (Witch Time), đòn kế phản đòn mạnh
                    _slow = Mathf.Max(_slow, 0.35f);
                    _slowScale = 0.3f;
                    _hud.Big("NÉ CHUẨN!", 0.8f);
                    Sfx.Play(SoundId.Counter, 0.5f);
                    Shake(0.03f);
                    break;
                case HuntEventKind.Parry:   // G60: chạm đúng lúc lóe vàng — đòn bị hủy, quái choáng
                    _freeze = Mathf.Max(_freeze, 0.12f);
                    _hud.Big("ĐỠ!", 0.8f);
                    Sfx.Play(SoundId.Guard, 0.55f, 1.1f);
                    Sfx.Play(SoundId.Counter, 0.4f, 0.9f);
                    Shake(0.06f);
                    break;
                case HuntEventKind.Rune:
                    if (e.Value >= 2) Sfx.Play(SoundId.DrawOk, 0.45f);
                    break;
                case HuntEventKind.CounterReady:   // né đẹp: chậm lại 1 nhịp cho bé phản đòn
                    _slow = Mathf.Max(_slow, 0.28f);
                    _slowScale = 0.35f;
                    FxBurst.Popup(transform, _hunter.Center + Vector3.up * 0.9f, "Né đẹp! Phản đòn!", new Color(0.65f, 0.95f, 1f), 0.2f);
                    Sfx.Play(SoundId.Sparkle, 0.45f);
                    break;
                case HuntEventKind.Combo:
                    if (_path) break;   // chữ "QUÉT x5!" đã đủ to, số chuỗi vẫn hiện bên phải
                    if (e.Value > 0)
                    {
                        _hud.Big("Chuỗi " + e.Value + "!", 0.8f);
                        Sfx.Note(SoundId.Star, e.Value / 5, 0.45f);
                    }
                    else _hud.Hint("Bị trúng đòn: mất chuỗi " + Mathf.RoundToInt(e.Amount) + " nhát", 1.4f);
                    break;
                case HuntEventKind.Staggered:
                {
                    HuntMonster st = sim.Find(e.Monster);
                    _hud.Big("PHÁ THẾ!", 1.1f);
                    _hud.Hint((st != null ? st.Def.Name : "Quái") + " choáng váng — " + (_path ? "vẽ xuyên qua nó" : "bấm " + sim.PounceDef.Name) + " ngay!", 2f);
                    Sfx.Play(SoundId.Anvil, 0.5f, 0.8f);
                    _freeze = Mathf.Max(_freeze, 0.1f);
                    Shake(0.1f);
                    break;
                }
                case HuntEventKind.BossPhase:
                {
                    HuntMonster bp = sim.Find(e.Monster);
                    _hud.Big((bp != null ? bp.Def.Name : "Trùm") + " gầm lên!", 1.5f);
                    if (bp != null && bp.Def.Special != null)
                        _hud.Hint(bp.Def.Special.Move == MonsterMove.Leap ? "Coi chừng cú nhảy đè — chạy khỏi vòng đỏ!" : "Coi chừng mưa đòn — nhiều vòng đỏ cùng lúc!", 2.4f);
                    Sfx.Play(SoundId.MonsterRoar, 0.7f, 0.85f);
                    Shake(0.14f);
                    break;
                }
                case HuntEventKind.Slam:
                    Sfx.PlayVaried(SoundId.Boom, 0.45f, 0.1f);
                    Shake(e.Value == (int)MonsterMove.Leap ? 0.12f : 0.05f);
                    break;
                case HuntEventKind.Collected:
                    Sfx.Note(SoundId.Star, e.Value - 1, 0.45f);
                    FxBurst.Popup(transform, ArenaPos + new Vector3(e.X, 0.9f, e.Y), "+1 quả (" + e.Value + "/" + Mathf.RoundToInt(e.Amount) + ")", new Color(1f, 0.9f, 0.4f), 0.18f);
                    break;
                case HuntEventKind.PickupSpawn:
                    Sfx.Play(SoundId.PlantPop, 0.3f);
                    break;
                case HuntEventKind.WardHurt:
                    Sfx.PlayVaried(SoundId.HitLight, 0.35f, 0.1f);
                    if (sim.WardHp01 < 0.35f) _hud.Hint("Tổ chim sắp vỡ — chặn quái lại!", 1.5f);
                    break;
                case HuntEventKind.WardBroken:
                    _hud.Big("Tổ chim bị phá...", 1.5f);
                    break;
                case HuntEventKind.Kill:
                    Sfx.Play(SoundId.MonsterPop, 0.5f);
                    if (mv != null && (mv.Monster.Def.Boss || mv.Monster.Elite))
                    {
                        Punch(mv.Monster.Def.Boss ? 1f : 0.6f);
                        _slow = Mathf.Max(_slow, mv.Monster.Def.Boss ? 0.6f : 0.25f);
                        _slowScale = 0.3f;
                    }
                    break;
                case HuntEventKind.Interrupted:
                    if (!_path || PathWord()) FxBurst.Popup(transform, at + Vector3.up * 0.4f, "Cắt đòn!", new Color(0.7f, 0.9f, 1f), 0.16f);
                    break;
                case HuntEventKind.Drop:   // quái rơi hạt giống cho vườn rau (Phase 10.3): túi hạt bật lên rồi bay vào bé
                {
                    Vector3 seedAt = ArenaPos + new Vector3(e.X, 0.3f, e.Y);
                    SeedPickup.Spawn(transform, seedAt, () => _hunter.Center);
                    FxBurst.Popup(transform, seedAt + Vector3.up * 0.55f, "+" + Mathf.RoundToInt(e.Amount) + " hạt " + CropNames.Of((CropKind)e.Value),
                                  new Color(0.75f, 1f, 0.55f), 0.18f);
                    Sfx.Play(SoundId.Sparkle, 0.4f);
                    break;
                }
                case HuntEventKind.PetHurt:
                    _hunter.OnHurt();
                    if (UnityEngine.Random.value < 0.45f) PetVoicePlayer.Play(VoiceMood.Hurt, 0.42f);
                    if (_session.Sim.Arena.WaterAt(_session.Sim.Hunter.X, _session.Sim.Hunter.Y) > 0.5f) _water?.Splash(_hunter.transform.position, 0.3f);
                    Sfx.PlayVaried(SoundId.HitHeavy, 0.6f, 0.05f);
                    FxBurst.Popup(transform, _hunter.Center + Vector3.up * 0.5f, "-" + Mathf.RoundToInt(e.Amount), new Color(1f, 0.4f, 0.35f), 0.2f);
                    Shake(0.06f);
                    if (_path) PathHurt();
                    else if (!_movedOnce) _hud.Hint("Thấy vùng đỏ dưới chân thì kéo để chạy ra!", 2.5f);
                    break;
                case HuntEventKind.Dodged:
                    Sfx.Play(SoundId.Dash, 0.42f);
                    FxBurst.Popup(transform, _hunter.Center + Vector3.up * 0.5f, "NÉ!", new Color(0.6f, 0.95f, 1f), 0.18f);
                    break;
                case HuntEventKind.Shielded:
                    Sfx.PlayVaried(SoundId.Block, 0.45f, 0.08f);
                    break;
                case HuntEventKind.Healed:
                    if (e.Amount >= 1.5f) Sfx.Play(SoundId.Heal, 0.35f);
                    FxBurst.Popup(transform, _hunter.Center + Vector3.up * 0.6f, "+" + Mathf.Max(1, Mathf.RoundToInt(e.Amount)), new Color(0.45f, 1f, 0.55f), 0.18f);
                    break;
                case HuntEventKind.Bite:
                    _hunter.OnBite((HuntLook)e.Value);
                    break;
                case HuntEventKind.Lunge:
                    Sfx.PlayVaried(SoundId.Pounce, 0.3f, 0.1f);
                    break;
                case HuntEventKind.Bolt:
                    _hunter.OnCast(false);
                    Sfx.PlayVaried(SoundId.Swish, 0.18f, 0.12f);
                    break;
                case HuntEventKind.Skill:
                    _hunter.OnCast(true);
                    if (sim.SkillDef != null) FxBurst.Popup(transform, _hunter.Center + Vector3.up * 0.8f, sim.SkillDef.Name + "!", new Color(0.75f, 0.9f, 1f), 0.2f);
                    PlayCast((HuntLook)e.Value);
                    break;
                case HuntEventKind.Defend:
                    if (sim.DefenseDef != null) FxBurst.Popup(transform, _hunter.Center + Vector3.up * 0.8f, sim.DefenseDef.Name + "!", new Color(0.7f, 0.95f, 1f), 0.2f);
                    Sfx.Play(SoundId.Guard, 0.5f);
                    break;
                case HuntEventKind.Ultimate:
                    _hunter.OnUltimate();
                    PlayCast((HuntLook)e.Value);   // tên chiêu + tiếng tụ lực đã có trong hoạt cảnh cận mặt (G72)
                    Shake(0.08f);
                    break;
                case HuntEventKind.Locked:
                    _hud.Hint(e.Value == 0 ? "Chiêu riêng mở khi bé lên Child — chăm bé lớn nhé!"
                            : e.Value == 1 ? "Thủ hệ mở khi bé tiến hóa vào hệ (Adult) — chăm bé lớn nhé!"
                            : "Tuyệt chiêu mở khi bé lên Adult — chăm bé lớn nhé!", 2f);
                    Sfx.Play(SoundId.Wrong, 0.3f, 1.3f);
                    break;
                case HuntEventKind.Summon:
                    HuntMonster boss = sim.Find(e.Monster);
                    if (boss != null) _hud.Hint(boss.Def.Name + " gọi thêm quái!", 1.6f);
                    Sfx.Play(SoundId.Boing, 0.45f, 0.9f);
                    break;
                case HuntEventKind.Enrage:
                    HuntMonster angry = sim.Find(e.Monster);
                    if (angry != null) _hud.Big(angry.Def.Name + " nổi giận!", 1.4f);
                    Sfx.Play(SoundId.MonsterRoar, 0.6f, 0.95f);
                    break;
                case HuntEventKind.RageFull:
                    if (sim.UltimateDef != null && _path) _hud.Hint("Đầy Nộ! Khoanh tròn quanh đàn quái để tung " + sim.UltimateDef.Name, 2.2f);
                    else if (sim.UltimateDef != null) _hud.Hint("Đầy Nộ! Vẽ " + ShapeBook.Name(_gestures.UltimateRune) + " (hoặc bấm nút) để tung " + sim.UltimateDef.Name, 2.2f);
                    Sfx.Play(SoundId.RageFull, 0.4f);
                    break;
                case HuntEventKind.Won:
                    _winT = 0f;
                    _slow = Mathf.Max(_slow, 0.7f);   // con cuối ngã chậm lại, máy tiến về phía bé
                    _slowScale = 0.35f;
                    _hunter.OnWin();
                    _hud.Big("THẮNG!", 1.5f);
                    Sfx.Music(MusicId.None);
                    Sfx.Play(SoundId.Win, 0.7f);
                    break;
                case HuntEventKind.Lost:
                    _hunter.OnDead();
                    _hud.Big("Bé kiệt sức rồi...", 1.5f);
                    Sfx.Music(MusicId.None);
                    Sfx.Play(SoundId.Lose, 0.7f);
                    break;
                default:
                    if (_path) OnPathEvent(e, at, mv);
                    break;
            }
        }

        /// <summary>Tiếng tung chiêu theo hệ: lửa phừng / nước bõm / tia sáng vút / thép vù / bóng tối lướt.</summary>
        private static void PlayCast(HuntLook look)
        {
            SoundId id;
            switch (look)
            {
                case HuntLook.Fireball:
                case HuntLook.FireBreath:
                case HuntLook.Meteor:
                    id = SoundId.FireRoar;
                    break;
                case HuntLook.Bubble:
                case HuntLook.WaterJet:
                case HuntLook.Tsunami:
                    id = SoundId.WaterHit;
                    break;
                case HuntLook.Ray:
                case HuntLook.Pillar:
                case HuntLook.Judgement:
                    id = SoundId.LightHit;
                    break;
                case HuntLook.Claw:
                case HuntLook.Clones:
                case HuntLook.BlackHole:
                    id = SoundId.DarkWhoosh;
                    break;
                default:
                    id = SoundId.WhooshHeavy;
                    break;
            }
            Sfx.PlayVaried(id, 0.5f, 0.06f);
        }

        private MonsterView EnsureView(HuntMonster m)
        {
            if (m == null) return null;
            if (_monsters.TryGetValue(m.Id, out MonsterView v) && v != null) return v;
            v = MonsterView.Create(transform, m, _session.Plan.Region);
            _monsters[m.Id] = v;
            return v;
        }

        private void SyncViews(float dt)
        {
            HuntSimulation sim = _session.Sim;
            _hunter.Aiming = _path && sim.Drawing;
            _hunter.Tick(sim.Hunter, dt);
            _alive.Clear();
            foreach (HuntMonster m in sim.Monsters)
            {
                _alive.Add(m.Id);
                EnsureView(m);
            }
            TickTossed(dt);
            _drop.Clear();
            foreach (KeyValuePair<int, MonsterView> kv in _monsters)
            {
                MonsterView v = kv.Value;
                if (v == null)
                {
                    _drop.Add(kv.Key);
                    continue;
                }
                if (!_alive.Contains(kv.Key) || !v.Monster.IsAlive) v.Die();   // quái đã biến mất khỏi trận: chạy nốt cảnh chết
                v.Tick(dt);
                if (v.Gone)
                {
                    Destroy(v.gameObject);
                    _drop.Add(kv.Key);
                }
            }
            foreach (int id in _drop) _monsters.Remove(id);
            if (_water != null)   // lội nước: bé + quái đi bộ (quái bay thì không)
            {
                HuntArena arena = sim.Arena;   // trên doi cát khô thì không lội
                _water.Wade(-1, _hunter.transform.position, 0.2f, dt, arena.WaterAt(sim.Hunter.X, sim.Hunter.Y) > 0.5f);
                foreach (KeyValuePair<int, MonsterView> kv in _monsters)
                    if (kv.Value != null && kv.Value.Monster.IsAlive && kv.Value.Monster.Def.Flying <= 0f)
                        _water.Wade(kv.Key, kv.Value.transform.position, Mathf.Clamp(kv.Value.Monster.Def.Size, 0.15f, 0.8f), dt,
                                    arena.WaterAt(kv.Value.Monster.X, kv.Value.Monster.Y) > 0.5f);
                _water.EndFrame();
            }
            _glow.TimeScale = 1f;
        }

        private void UpdateHud()
        {
            HuntSimulation sim = _session.Sim;
            Hunter h = sim.Hunter;
            _hud.SetHp(h.Hp01);
            _hud.SetWave(sim.Wave, sim.WaveCount, _session.Plan.Boss);
            HuntMonster boss = null;
            foreach (HuntMonster m in sim.Monsters)
                if (m.IsAlive && (m.Def.Boss || (m.Elite && (boss == null || !boss.Def.Boss)))) boss = m;   // trùm trước, không có thì quái đầu đàn
            string bossName = boss == null ? null : boss.Def.Boss ? boss.Def.Name + (boss.BossPhase > 0 ? " · giai đoạn 2" : "") : boss.Def.Name + " đầu đàn";
            _hud.SetBoss(bossName, boss != null ? boss.Hp01 : 0f, boss != null ? boss.Poise / Mathf.Max(1f, sim.Config.PoiseMax) : 0f, boss != null && boss.StaggerLeft > 0f);
            if (_path) PathHud();
            else SkillHud();
            _hud.SetCombo(h.Combo);
            _weakHintT -= Time.deltaTime;
            GoalHud();
            if (!_count.Done && !_session.Finished) return;   // đang đếm ngược: Mẹo / nhắc nút đợi tới lúc "ĐÁNH!"
            UpdateTutorial();
            if (_introT > 0f && (_introT -= Time.deltaTime) <= 0f && !_session.Finished)
            {
                if (!_pounceTaught) _hud.Hint("Nút " + sim.PounceDef.Name + ": đòn nặng của bé — sáng vàng là quái đang hở, vồ ngay!", 3.2f);
                else if (sim.SkillDef != null) _hud.Hint("Nút " + sim.SkillDef.Name + ": chiêu hệ, có hồi chiêu — dùng khi quái đông", 3f);
            }
        }

        /// <summary>4 nút chiêu, vạch lướt, nút Tự đánh (kiểu cũ).</summary>
        private void SkillHud()
        {
            HuntSimulation sim = _session.Sim;
            Hunter h = sim.Hunter;
            _hud.SetSkill(0, sim.SkillDef != null ? sim.SkillDef.Name : "Chiêu riêng", sim.SkillDef == null, "mở khi lên Child", sim.SkillCooldown01, sim.SkillReady);
            _hud.SetSkill(1, sim.DefenseDef != null ? sim.DefenseDef.Name : "Thủ hệ", sim.DefenseDef == null, "mở khi lên Adult",
                          h.BuffLeft > 0f ? 1f : sim.DefendCooldown01, sim.DefendReady);
            _hud.SetSkill(2, sim.UltimateDef != null ? sim.UltimateDef.Name : "Tuyệt chiêu", sim.UltimateDef == null, "mở khi lên Adult",
                          sim.UltimateDef != null && !sim.RageFull ? 1f - h.Rage / Mathf.Max(1f, sim.Config.RageMax) : 0f, sim.UltimateReady);
            _hud.SetRage(h.Rage / Mathf.Max(1f, sim.Config.RageMax), sim.RageFull && sim.UltimateDef != null && !_session.Finished);
            _hud.SetSkill(3, sim.PounceDef.Name, false, "", h.Action == HunterAction.Pounce ? 1f : sim.PounceCooldown01, sim.PounceReady);
            bool open = false;
            if (sim.PounceReady)
                foreach (HuntMonster m in sim.Monsters)
                    if (sim.IsOpen(m) && (m.X - h.X) * (m.X - h.X) + (m.Y - h.Y) * (m.Y - h.Y) < (sim.Config.PounceRange + 1.2f) * (sim.Config.PounceRange + 1.2f))
                        open = true;
            _hud.SetOpen(open);
            bool parry = false;
            foreach (HuntMonster m in sim.Monsters)
                if (sim.Parryable(m)) parry = true;
            _hud.SetParry(parry);
            _hud.SetRolls(sim.RollsLeft, sim.Config.RollCharges, sim.RollRecharge01);
            _hud.SetAuto(_session.CanAuto, _session.Auto, _session.Taught, _session.FightsToLearn);
            if (_session.TookBack)
            {
                _session.TookBack = false;
                _hud.Hint("Bạn đánh tiếp, bé xem và học thêm", 1.4f);
            }
        }

        private void GoalHud()
        {
            HuntSimulation sim = _session.Sim;
            switch (_session.Plan.Goal)
            {
                case HuntGoal.Collect:
                    _hud.SetGoal("Quả sáng " + sim.Collected + "/" + _session.Plan.GoalCount);
                    break;
                case HuntGoal.Protect:
                    _hud.SetGoal("Tổ chim", sim.WardHp01);
                    break;
                case HuntGoal.Elite:
                    _hud.SetGoal(_session.Plan.GoalText);
                    break;
                default:
                    _hud.SetGoal(null);
                    break;
            }
        }

        /// <summary>Bong bóng Mẹo lần đầu: đổi câu khi sang bước; hết trận thì cất. Xong hết bước = đánh dấu đã xem.</summary>
        private void UpdateTutorial()
        {
            if (_tut == null) return;
            if (_session.Finished) _tut.Skip();
            else _tut.Tick(Time.deltaTime);
            if (!_tut.Changed) return;
            _tut.AckChanged();
            _hud.Tip(_tut.Text);
            if (!_tut.Done) return;
            if (!_session.Finished) _settings?.MarkHowToSeen(HowToKey);
            _tut = null;
        }

        private void Shake(float amount) => _shake = Mathf.Max(_shake, amount);

        // camera nghiêng thấp (~30°) nhìn từ phía trước bãi: thấy bé + quái rõ dáng, phía sau là cây, đồi, rừng xa (thay vì nhìn thẳng từ trên xuống)
        private const float CamFov = 48f, CamPitch = 31f, CamDistance = 19f;

        /// <summary>Sương theo vùng (Rừng Nấm tím, Hồ Sương trắng, Đồi Cỏ trong): nhớ sương của vườn để trả lại khi về.</summary>
        private void ApplyFog()
        {
            _fogSaved = true;
            _fog0 = RenderSettings.fog;
            _fogMode0 = RenderSettings.fogMode;
            _fogStart0 = RenderSettings.fogStartDistance;
            _fogEnd0 = RenderSettings.fogEndDistance;
            _fogColor0 = RenderSettings.fogColor;
            _camBg0 = _cam.backgroundColor;
            if (_scenic == null) return;
            System.Numerics.Vector4 t = _scenic.FogTint;
            Color fog = Color.Lerp(_fogColor0, new Color(t.X, t.Y, t.Z), _scenic.FogMix);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = _scenic.FogStart;
            RenderSettings.fogEndDistance = _scenic.FogEnd;
            RenderSettings.fogColor = fog;
            _cam.backgroundColor = fog;
        }

        private void RestoreFog()
        {
            if (!_fogSaved) return;
            _fogSaved = false;
            RenderSettings.fog = _fog0;
            RenderSettings.fogMode = _fogMode0;
            RenderSettings.fogStartDistance = _fogStart0;
            RenderSettings.fogEndDistance = _fogEnd0;
            RenderSettings.fogColor = _fogColor0;
            if (_cam != null) _cam.backgroundColor = _camBg0;
        }

        private void OnDestroy()
        {
            _stage?.Dispose();
            RestoreFog();
            PawAI.Pet.MotionSolids.Clear();
        }

        /// <summary>Camera nghiêng thấp đi theo bé (giữ phần lớn bãi trong khung), rung khi đòn mạnh.</summary>
        /// <summary>Máy muốn nhìn vào đâu trên bãi (góc chơi).</summary>
        private Vector3 WantFocus()
        {
            Hunter h = _session.Sim.Hunter;
            if (_hold > 0f) return new Vector3(h.X, 0f, Mathf.Clamp(h.Y, -1.5f, 1.5f));
            Vector3 want = _path ? PathFocus() : new Vector3(h.X, 0f, h.Y);
            float limit = _session.Sim.Config.ArenaRadius * 0.45f;   // không trôi quá xa tâm: vẫn thấy quái ở phía bên kia
            if (_path)   // màn dọc: bề cao đã thấy gần trọn bãi nên chỉ trôi ngang là chính (tới sát mép bãi vẫn còn chỗ quanh bé)
            {
                want.x = Mathf.Clamp(Mathf.Clamp(want.x, h.X - 2.3f, h.X + 2.3f), -limit * 1.4f, limit * 1.4f);
                want.z = Mathf.Clamp(want.z, -limit * 0.45f, limit * 0.45f);
            }
            else if (want.magnitude > limit) want = want.normalized * limit;
            return want;
        }

        private void LateUpdate()
        {
            if (_cam == null || _session == null) return;
            float dt = Time.deltaTime;
            if (_cine != null && _cine.Frozen)
            {
                _stage.Shoot(dt);
                return;
            }
            _hold = Mathf.Max(0f, _hold - Time.unscaledDeltaTime);
            Vector3 want = WantFocus();
            if (_drawing) want = _camFollow;   // đang vẽ: camera đứng yên cho nét không trôi khỏi ngón tay
            _camFollow = Vector3.Lerp(_camFollow, want, 1f - Mathf.Exp(-dt * (_path ? 4.5f : 3.5f)));
            float aspect = Mathf.Max(0.3f, _cam.aspect);
            float dist = 1f + Mathf.Clamp(0.56f / aspect - 1f, 0f, 0.6f);   // màn càng hẹp thì lùi xa hơn chút
            _shake = Mathf.Max(0f, _shake - dt * 1.8f);
            Vector3 jitter = _shake > 0f && !_drawing ? new Vector3(UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(-1f, 1f), 0f) * _shake * 0.3f : Vector3.zero;
            if (_winT >= 0f) _winT += dt;
            _punch = Mathf.MoveTowards(_punch, 0f, dt * (_drawing ? 12f : 3f));
            float home = CineHome();
            dist *= Mathf.Lerp(0.42f, 1f, home) * (1f - 0.1f * _punch * _punch);
            Vector3 focus = Vector3.Lerp(_hunter.transform.position + Vector3.up * 0.4f, ArenaPos + _camFollow + new Vector3(0f, 0.3f, 0.9f), home);
            float pitch = Mathf.Lerp(24f, _path ? PathPitch : CamPitch, home) * Mathf.Deg2Rad;
            Vector3 eye = focus + new Vector3(0f, Mathf.Sin(pitch), -Mathf.Cos(pitch)) * ((_path ? PathDistance : CamDistance) * dist) + jitter;   // màn dọc: thấy ~8 m bề ngang quanh bé
            _cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(focus - eye));
        }

        // ------------------------------------------------------------------ hết trận

        private void ShowResult()
        {
            if (_resultShown) return;
            _resultShown = true;
            var lines = new List<string>();
            if (_opt.Lines != null) lines.AddRange(_opt.Lines(_session));
            if (_session.StrengthGained > 0.01f) lines.Add("+" + _session.StrengthGained.ToString("0.#") + " Sức mạnh");
            if (_session.SpeedGained > 0.01f) lines.Add("+" + _session.SpeedGained.ToString("0.#") + " Tốc độ (né sát " + _session.Sim.Dodges + " lần, phản đòn " + _session.Sim.Counters + " lần)");
            if (_path) PathLines(lines);
            if (_session.UnlockedThisFight) lines.Add("Bé đã học đủ cách bạn đánh, lần sau bấm Tự đánh được rồi!");
            else if (_session.TaughtThisFight && !_session.CanAuto)
                lines.Add("Bé học thêm 1 trận cách bạn đánh (" + _session.Taught + "/" + _session.FightsToLearn + ")");
            if (_session.Sim.Hunter.MaxCombo >= 5) lines.Add("Chuỗi dài nhất: " + _session.Sim.Hunter.MaxCombo + " nhát");
            if (_session.Plan.Goal == HuntGoal.Collect) lines.Add("Hái " + _session.Sim.Collected + "/" + _session.Plan.GoalCount + " quả sáng");
            if (_session.Plan.Goal == HuntGoal.Protect) lines.Add("Tổ chim còn " + Mathf.RoundToInt(_session.Sim.WardHp01 * 100f) + "%");
            lines.Add(_session.Plan.Goal == HuntGoal.Collect ? "Hạ " + _session.Sim.Kills + " quái"   // màn hái quả: quái ra liên tục
                                                             : "Hạ " + _session.Sim.Kills + "/" + _session.Plan.TotalMonsters + " quái");
            var buttons = new List<KeyValuePair<string, Action>> { new KeyValuePair<string, Action>("Về vườn", Exit) };
            Action again = _opt.Again;
            if (again != null) buttons.Add(new KeyValuePair<string, Action>("Đánh lại", () =>
            {
                Exit();
                again();
            }));
            if (_opt.Next != null)
            {
                KeyValuePair<string, Action> next = _opt.Next(_session);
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
            _hud.ShowResult(_session.Won ? "Thắng!" : "Thua", string.Join("\n", lines), buttons);
        }

        private void Exit()
        {
            _stage?.Hide();
            if (_cam != null)
            {
                _cam.transform.SetPositionAndRotation(_camPos, _camRot);
                _cam.fieldOfView = _camFov;
            }
            RestoreFog();
            if (Application.isMobilePlatform) Screen.orientation = ScreenOrientation.Portrait;
            _pets.Save();
            Action done = _onExit;
            _onExit = null;
            Destroy(gameObject);
            done?.Invoke();
        }
    }
}
