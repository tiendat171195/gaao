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
    /// Màn Săn quái (màn DỌC, Phase 11.4; từ G75 chỉ còn 1 cách chơi là "Vẽ đường săn"): bãi rừng tròn nhìn chéo từ trên xuống, quái kéo vào
    /// từ mép theo đợt. Vẽ đường / vẽ hình / khoanh / vuốt / chạm đọc ở HuntScene.Path; ấn + Bão nét ở HuntScene.Shapes; cận mặt ở HuntScene.Cine.
    /// Luật ở HuntSession / HuntSimulation (C# thuần); đây chỉ chạy hoạt cảnh + tiếng theo sự kiện, camera đi theo bé và đàn quái.
    /// Phase 24: né đẹp thì chậm lại 1 nhịp, khựng hình khi chí mạng / phá thế, chuỗi đòn, mục tiêu màn (giữ tổ chim, hạ đầu đàn),
    /// trùm sang giai đoạn 2. Nút Tự đánh: bé vẽ theo cách bạn dạy, chạm vào bãi là lấy lại tay.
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
        private float _camFov, _shake, _slow, _slowScale = 0.4f, _freeze, _endT = -1f;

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
        private GestureLayer _layer;   // chữ nhỏ cạnh ngón tay ("Hết mực")
        private bool _resultShown;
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
            _session = adv.StartHunt(o.Stage, o.Seed != 0UL ? o.Seed : (ulong)DateTime.UtcNow.Ticks);
            _session.Events = s.TryGet(out EventBus bus) ? bus : null;   // hết trận báo BattleEnded (nhiệm vụ ngày)
            transform.position = ArenaPos;
            foreach (MonsterKind k in _session.Plan.Kinds) MonsterSculpt.Warm(k, _session.Plan.Map.Kin);
            _scenic = ArenaBuilder.BuildClearing(transform, _session.Plan.Map, _session.Sim.Config.ArenaRadius);
            ArenaSolids.Set(ArenaPos, _session.Sim.Arena.Obstacles);   // hình bé không đâm đầu / đuôi xuyên cây, đá
            _hunter = HunterView.Create(transform, _pets, s.Get<EvolutionService>());
            _hunter.Snap(_session.Sim.Hunter);
            _hunter.Steps.Volume = 0.65f;
            _hunter.Steps.Ground = _ => StepOn(_session.Plan.Map.Land, _session.Sim.Arena.WaterAt(_session.Sim.Hunter.X, _session.Sim.Hunter.Y) > 0.5f);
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
                DayNightView.FightHour(_session.Plan.Map.Hour);
                ApplyFog();
            }
            Color line = _session.Sim.Kit.Element == BattleElement.None ? KittenColor : DuelScene.TrailColor(_session.Sim.Kit.Element);
            _hud = HuntHud.Create(transform, _pets.Current.Name, line, OnQuit, OnAuto, Cards(out Shape fresh), fresh);
            _hud.SetElement(_session.Sim.Kit.Element);
            // lần đầu đi săn: vài bong bóng Mẹo ngắn, KHÔNG chặn màn (thay thẻ cách chơi cũ). Xong hết mới đánh dấu đã xem — bỏ giữa chừng thì lần sau hiện lại.
            if (s.TryGet(out _settings) && !_settings.HasSeenHowTo(HowToKey))
                _tut = new HuntTutorial();
            _input = new LegacyPointerInput();
            _layer = GestureLayer.Create(transform);
            _layer.SetColor(line);
            _layer.ShortTail();
            _hud.Big(o.Code + " · " + o.Title, TitleSeconds);
            _count = new FightCountdown(TitleSeconds);
            SkillInfo lesson = fresh != Shape.None ? _session.Plan.Lesson : null;
            if (lesson != null) _hud.Hint("Ấn mới: " + ShapeLook.Say(lesson.Shape) + ". Thắng màn này là bé học được " + lesson.Name + "!", 6f);
            else if (_tut == null || (_session.Plan.Goal != HuntGoal.Clear && _session.Plan.Goal != HuntGoal.Boss))
                _hud.Hint(_session.Plan.Goal == HuntGoal.Clear || _session.Plan.Goal == HuntGoal.Boss
                    ? "Vẽ xuyên qua đàn để chém · vẽ hình trên đầu quái để phá ấn"
                    : "Mục tiêu: " + _session.Plan.GoalText, 5f);
            UpdateHud();
            Sfx.Music(MusicId.Hunt, 0.36f);
            _log.Info("[PawAI] Đi săn: " + o.Code + " " + o.Title + " · " + _session.Plan.TotalMonsters + " quái · " +
                      HuntSkills.Describe(_session.Sim.Kit));
        }

        /// <summary>Tiếng bước chân theo nền của map: Hồ Băng không có nước để lội, băng kêu như đá, ụ tuyết êm như cát.</summary>
        private static StepGround StepOn(HuntLand land, bool water)
        {
            switch (land)
            {
                case HuntLand.Volcano:
                case HuntLand.Crystal:
                case HuntLand.Stars: return StepGround.Stone;
                case HuntLand.Ice: return water ? StepGround.Stone : StepGround.Sand;
                default: return water ? StepGround.Water : StepGround.Grass;
            }
        }

        /// <summary>Tên con quái: trùm mang tên riêng của map.</summary>
        private string NameOf(HuntMonster m) => m.Def.Boss && m.Kind == _session.Plan.BossKind ? _session.Plan.Map.BossName : m.Def.Name;

        /// <summary>Lá bùa ở đáy màn: mọi chiêu bé đã học + hình mới của màn dạy chiêu (nếu bé chưa biết).</summary>
        private List<Shape> Cards(out Shape fresh)
        {
            HuntSimulation sim = _session.Sim;
            fresh = Shape.None;
            var cards = new List<Shape>();
            foreach (Shape s in ShapeLook.All)
            {
                if (sim.Knows(s)) cards.Add(s);
                else if (_session.Plan.Lesson != null && _session.Plan.Lesson.Shape == s) cards.Add(fresh = s);
            }
            return cards;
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
            _touch.Cancel();
            StopDrawing();
            _session.SetAuto(on);
            _hud.Hint(on ? "Bé tự vẽ theo cách bạn dạy · chạm vào bãi là lấy lại tay" : "Bạn đánh tiếp nhé", 2f);
        }

        // ------------------------------------------------------------------ mỗi frame

        private void Update()
        {
            if (_session == null) return;
            float dt = Time.deltaTime;
            if (!_count.Done && !_session.Finished && Countdown(dt)) return;
            if (_cine != null && RunCine(dt)) return;   // G72: đang cận mặt, trận đứng yên
            if (_freeze > 0f)   // khựng hình rất ngắn khi chém / chí mạng / phá thế: đòn có "lực"
            {
                _freeze -= dt;
                dt *= 0.05f;
            }
            else if (_slow > 0f)   // Tuyệt chiêu / né đẹp: chậm lại 1 nhịp cho đã mắt
            {
                _slow -= dt;
                dt *= _slowScale;
            }
            ReadPath();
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

        /// <summary>Điểm trên mặt bãi (toạ độ bãi) dưới điểm màn hình: ngón tay vẽ tới đâu, nét nằm tới đó.</summary>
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
                    float big = e.Crit || (e.Tag & HuntHitTag.Counter) != 0 ? 0.25f : weak ? 0.2f : resist ? 0.14f : 0.17f;
                    if ((e.Tag & HuntHitTag.Finisher) != 0)
                    {
                        OnFinisher(e, at);
                        break;
                    }
                    PathNumber(e, at, mv, num, big);
                    break;
                }
                case HuntEventKind.PerfectDodge:   // G60: né chuẩn — quái chậm hẳn lại (Witch Time), đòn kế phản đòn mạnh
                    _slow = Mathf.Max(_slow, 0.35f);
                    _slowScale = 0.3f;
                    _hud.Big("NÉ CHUẨN!", 0.8f);
                    Sfx.Play(SoundId.Counter, 0.5f);
                    Shake(0.03f);
                    break;
                case HuntEventKind.CounterReady:   // né đẹp: chậm lại 1 nhịp cho bé phản đòn (chữ "NÉ!" đã hiện ở Dodged, 1 cú né 1 nhãn thôi)
                    _slow = Mathf.Max(_slow, 0.28f);
                    _slowScale = 0.35f;
                    Sfx.Play(SoundId.Sparkle, 0.45f);
                    break;
                case HuntEventKind.Staggered:
                {
                    HuntMonster st = sim.Find(e.Monster);
                    _hud.Big("PHÁ THẾ!", 1.1f);
                    _hud.Hint((st != null ? NameOf(st) : "Quái") + " choáng váng — " + "vẽ xuyên qua nó ngay!", 2f);
                    Sfx.Play(SoundId.Anvil, 0.5f, 0.8f);
                    _freeze = Mathf.Max(_freeze, 0.1f);
                    Shake(0.1f);
                    break;
                }
                case HuntEventKind.BossPhase:
                {
                    HuntMonster bp = sim.Find(e.Monster);
                    _hud.Big((bp != null ? NameOf(bp) : "Trùm") + " gầm lên!", 1.5f);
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
                    if (PathWord()) FxBurst.Popup(transform, at + Vector3.up * 0.4f, "Cắt đòn!", new Color(0.7f, 0.9f, 1f), 0.16f);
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
                    PathHurt();
                    break;
                case HuntEventKind.Dodged:
                    Sfx.Play(SoundId.Dash, 0.42f);
                    FxBurst.Popup(transform, _hunter.Center + Vector3.up * 0.5f, "NÉ!", new Color(0.6f, 0.95f, 1f), 0.24f);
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
                    if (sim.SkillDef != null) FxBurst.Popup(transform, _hunter.Center + Vector3.up * 1.3f, sim.SkillDef.Name + "!", new Color(0.75f, 0.9f, 1f), 0.2f);
                    PlayCast((HuntLook)e.Value);
                    break;
                case HuntEventKind.Defend:
                    if (sim.Hunter.Buff != null) FxBurst.Popup(transform, _hunter.Center + Vector3.up * 1.3f, sim.Hunter.Buff.Name + "!", new Color(0.7f, 0.95f, 1f), 0.2f);
                    Sfx.Play(SoundId.Guard, 0.5f);
                    break;
                case HuntEventKind.Ultimate:
                    _hunter.OnUltimate();
                    PlayCast((HuntLook)e.Value);   // tên chiêu + tiếng tụ lực đã có trong hoạt cảnh cận mặt (G72)
                    Shake(0.08f);
                    break;
                case HuntEventKind.Summon:
                    HuntMonster boss = sim.Find(e.Monster);
                    if (boss != null) _hud.Hint(NameOf(boss) + " gọi thêm quái!", 1.6f);
                    Sfx.Play(SoundId.Boing, 0.45f, 0.9f);
                    break;
                case HuntEventKind.Enrage:
                    HuntMonster angry = sim.Find(e.Monster);
                    if (angry != null) _hud.Big(NameOf(angry) + " nổi giận!", 1.4f);
                    Sfx.Play(SoundId.MonsterRoar, 0.6f, 0.95f);
                    break;
                case HuntEventKind.RageFull:
                    if (sim.UltimateDef != null) _hud.Hint("Đầy Nộ! Vẽ ngôi sao để tung " + sim.UltimateDef.Name, 2.2f);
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
                    OnPathEvent(e, at, mv);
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
            v = MonsterView.Create(transform, m, _session.Plan.Map.Kin);
            _monsters[m.Id] = v;
            return v;
        }

        private void SyncViews(float dt)
        {
            HuntSimulation sim = _session.Sim;
            _hunter.Aiming = sim.Drawing;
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
            string bossName = boss == null ? null : boss.Def.Boss ? NameOf(boss) + (boss.BossPhase > 0 ? " · giai đoạn 2" : "") : boss.Def.Name + " đầu đàn";
            _hud.SetBoss(bossName, boss != null ? boss.Hp01 : 0f, boss != null ? boss.Poise / Mathf.Max(1f, sim.Config.PoiseMax) : 0f, boss != null && boss.StaggerLeft > 0f);
            PathHud();
            AutoHud();
            _hud.SetCombo(h.Combo);
            GoalHud();
            if (!_count.Done && !_session.Finished) return;   // đang đếm ngược: Mẹo / nhắc nút đợi tới lúc "ĐÁNH!"
            UpdateTutorial();
        }

        /// <summary>Nút Tự đánh + nhắc lúc chủ vừa lấy lại tay.</summary>
        private void AutoHud()
        {
            _hud.SetAuto(_session.CanAuto, _session.Auto, _session.Taught, _session.FightsToLearn);
            if (!_session.TookBack) return;
            _session.TookBack = false;
            _hud.Hint("Bạn đánh tiếp, bé xem và học thêm", 1.4f);
        }

        private void GoalHud()
        {
            HuntSimulation sim = _session.Sim;
            switch (_session.Plan.Goal)
            {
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

        // nhìn chéo từ khá cao: nét vẽ trên đất ít bị dẹt, quái đứng sau không bị che, vẫn thấy cây và đồi phía xa
        private const float CamFov = 48f, CamPitch = 44f, CamDistance = 19.5f;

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
            if (_scenic.Land == HuntLand.None) return;
            // cảnh riêng: chân trời cùng màu sương để vách, biển mây, biển sao không lộ đường cắt với trời
            for (int i = 0; i < SkyVars.Length; i++) _sky0[i] = Shader.GetGlobalVector(SkyVars[i]);
            _skySaved = true;
            Color amb = RenderSettings.ambientSkyColor, top = Color.Lerp(new Color(amb.r * 0.62f, amb.g * 0.78f, amb.b * 0.98f), fog, 0.45f);   // như DayLight.SkyTop
            Shader.SetGlobalColor(SkyVars[0], fog);
            Shader.SetGlobalColor(SkyVars[1], top);
            Shader.SetGlobalColor(SkyVars[2], Color.Lerp(fog, top, 0.55f));
        }

        private static readonly string[] SkyVars = { "_PawAISkyHorizon", "_PawAISkyTop", "_PawAISkyColor" };
        private readonly Vector4[] _sky0 = new Vector4[3];
        private bool _skySaved;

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
            if (!_skySaved) return;
            _skySaved = false;
            for (int i = 0; i < SkyVars.Length; i++) Shader.SetGlobalVector(SkyVars[i], _sky0[i]);
        }

        private void OnDestroy()
        {
            _stage?.Dispose();
            RestoreFog();
            PawAI.Pet.MotionSolids.Clear();
        }

        /// <summary>Máy muốn nhìn vào đâu trên bãi (góc chơi).</summary>
        private Vector3 WantFocus()
        {
            Hunter h = _session.Sim.Hunter;
            if (_hold > 0f) return new Vector3(h.X, 0f, Mathf.Clamp(h.Y, -1.5f, 1.5f));
            Vector3 want = PathFocus();
            float limit = _session.Sim.Config.ArenaRadius * 0.45f;   // không trôi quá xa tâm: vẫn thấy quái ở phía bên kia
            // màn dọc: bề cao đã thấy gần trọn bãi nên chỉ trôi ngang là chính (tới sát mép bãi vẫn còn chỗ quanh bé)
            want.x = Mathf.Clamp(Mathf.Clamp(want.x, h.X - 2.3f, h.X + 2.3f), -limit * 1.4f, limit * 1.4f);
            want.z = Mathf.Clamp(want.z, -limit * 0.45f, limit * 0.45f);
            return want;
        }

        /// <summary>Camera chéo đi theo bé + đàn quái, rung khi đòn mạnh.</summary>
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
            _camFollow = Vector3.Lerp(_camFollow, want, 1f - Mathf.Exp(-dt * 4.5f));
            float aspect = Mathf.Max(0.3f, _cam.aspect);
            float dist = 1f + Mathf.Clamp(0.56f / aspect - 1f, 0f, 0.6f);   // màn càng hẹp thì lùi xa hơn chút
            _shake = Mathf.Max(0f, _shake - dt * 1.8f);
            Vector3 jitter = _shake > 0f && !_drawing ? new Vector3(UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(-1f, 1f), 0f) * _shake * 0.3f : Vector3.zero;
            if (_winT >= 0f) _winT += dt;
            _punch = Mathf.MoveTowards(_punch, 0f, dt * (_drawing ? 12f : 3f));
            float home = CineHome();
            dist *= Mathf.Lerp(0.42f, 1f, home) * (1f - 0.1f * _punch * _punch);
            Vector3 focus = Vector3.Lerp(_hunter.transform.position + Vector3.up * 0.4f, ArenaPos + _camFollow + new Vector3(0f, 0.3f, 0.9f), home);
            float pitch = Mathf.Lerp(24f, CamPitch, home) * Mathf.Deg2Rad;
            Vector3 eye = focus + new Vector3(0f, Mathf.Sin(pitch), -Mathf.Cos(pitch)) * (CamDistance * dist) + jitter;   // màn dọc: thấy ~8 m bề ngang quanh bé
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
            PathLines(lines);
            if (_session.UnlockedThisFight) lines.Add("Bé đã học đủ cách bạn đánh, lần sau bấm Tự đánh được rồi!");
            else if (_session.TaughtThisFight && !_session.CanAuto)
                lines.Add("Bé học thêm 1 trận cách bạn đánh (" + _session.Taught + "/" + _session.FightsToLearn + ")");
            if (_session.Sim.Hunter.MaxCombo >= 5) lines.Add("Chuỗi dài nhất: " + _session.Sim.Hunter.MaxCombo + " nhát");
            if (_session.Plan.Goal == HuntGoal.Protect) lines.Add("Tổ chim còn " + Mathf.RoundToInt(_session.Sim.WardHp01 * 100f) + "%");
            lines.Add("Hạ " + _session.Sim.Kills + "/" + _session.Plan.TotalMonsters + " quái");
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
