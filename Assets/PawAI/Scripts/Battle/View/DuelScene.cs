using System;
using System.Collections.Generic;
using PawAI.Core;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Garden.Scenery;
using PawAI.Garden.View;
using PawAI.Pet;
using UnityEngine;

namespace PawAI.Battle.View
{
    /// <summary>Dữ liệu App điền cho 1 trận 1vs1: trận (đã dựng, có bên điều khiển đối thủ), đối thủ trông thế nào, dòng kết quả.</summary>
    public sealed class DuelOptions
    {
        /// <summary>Trận: chạy trên máy (đối thủ = BotController) hoặc qua máy chủ (đối thủ = RemoteController theo lệnh máy chủ).</summary>
        public DuelSession Session;

        /// <summary>Lệnh của mình (gesture đổ vào đây).</summary>
        public LocalController Local;

        /// <summary>Tên bé đối thủ, biệt danh người chơi, dòng phụ (vd "Silver · Elo 1180").</summary>
        public string FoeName;
        public string FoePlayer;
        public string FoeTitle;

        public PetDna FoeDna;
        public GrowthLook FoeLook;
        public AccessoryKind FoeAccessory;

        /// <summary>Hết trận: App ghi Elo / Coin và trả phần thưởng cho thẻ kết quả.</summary>
        public Func<DuelSession, DuelReward> Reward;

        /// <summary>Đấu tập với bot: không tính Elo, nhiệm vụ ngày tính như đấu hình nộm.</summary>
        public bool Practice;

        /// <summary>Nút "Đấu trận nữa" trên thẻ kết quả (null = không có). Gọi sau khi đã rời màn trận.</summary>
        public Action Again;

        /// <summary>Chữ trên 2 nút thẻ kết quả (null = "Về vườn" / "Đấu trận nữa"); Back gọi sau khi rời màn trận (vd mở lại bản đồ tháp).</summary>
        public string BackLabel, AgainLabel;
        public Action Back;

        /// <summary>Leo tháp: tầng đang đánh (bãi theo chủ đề, luật bãi, đối thủ là quái / bé nhiễm bóng). null = 1vs1 thường.</summary>
        public TowerFloor Tower;

        /// <summary>Không tốn sức (Leo tháp: thua đánh lại miễn phí).</summary>
        public bool Free;

        /// <summary>Leo tháp: <see cref="Again"/> là đi lên tầng kế (bé chạy vào cổng rồi mới sang trận sau).</summary>
        public bool AgainClimbs;
    }

    /// <summary>
    /// Màn đấu 1vs1 (màn DỌC): cùng bộ đòn Săn quái (đứng yên tự cào, Vồ, chiêu hệ, khiên hệ, Tuyệt chiêu), khác camera + cách điều khiển.
    ///  * Camera nghiêng ~45°: nhìn chéo từ sau-trái bé mình, bé mình ở góc trái dưới, đối thủ ở góc phải trên; xoay chậm theo trục
    ///    bé → đối thủ, kéo xa / gần theo khoảng cách 2 bé, rung khi trúng đòn mạnh.
    ///  * Không nút chiêu: giữ + kéo = chạy, thả = tự cào, chạm = Vồ, vuốt tới = chiêu hệ, vuốt lùi = khiên, vẽ vòng = Tuyệt chiêu
    ///    (<see cref="DuelGestures"/>, C# thuần). Vệt sáng màu hệ theo ngón tay, gesture nhận đúng thì bung biểu tượng chiêu.
    /// Luật ở <see cref="DuelSession"/> / <see cref="DuelSimulation"/>; đây chỉ đọc chạm, chạy hoạt cảnh + tiếng theo sự kiện.
    /// </summary>
    public sealed partial class DuelScene : MonoBehaviour
    {
        private static readonly Vector3 ArenaPos = new Vector3(300f, 0f, 0f);   // xa vườn, camera không thấy vườn

        // camera: nghiêng xuống CamPitch, lệch CamTurn so với trục bé → đối thủ (đối thủ lệch phải-trên khung hình)
        private const float CamFov = 46f, CamPitch = 40f;
        private const float CamTurn = TowerDuelCam.FightTurn;   // sân tháp đặt cổng thẳng trước mặt máy quay theo góc này

        private DuelOptions _opt;
        private DuelSession _session;
        private LocalController _local;
        private PetService _pets;
        private EventBus _bus;
        private ILog _log;
        private Action _onExit;
        private Camera _cam;
        private Vector3 _camPos;
        private Quaternion _camRot;
        private float _camFov;
        private Vector2 _axis = new Vector2(0.70710678f, 0.70710678f);
        private Vector3 _focus;
        private float _dist = 11f;
        private ArenaScene _scenic;
        private bool _fogSaved, _fog0;
        private FogMode _fogMode0;
        private float _fogStart0, _fogEnd0;
        private Color _fogColor0, _camBg0;
        private float _shake, _slow, _freeze, _endT = -1f, _waitHintT;
        private bool _resultShown, _paid, _firstMove;
        private DuelHud _hud;
        private readonly HunterView[] _views = new HunterView[2];
        private MonsterView _mon;   // Leo tháp: đối thủ là quái (bên đó không có HunterView)
        private readonly Dictionary<int, MonsterView> _minions = new Dictionary<int, MonsterView>();
        private readonly List<int> _minionGone = new List<int>();
        private bool _hazardHinted;
        private GlowFx _glow;
        private DuelFx _fx;
        private IPointerInput _input;
        private DuelGestures _gestures;
        private GestureLayer _layer;
        private RuneCoach _coach;
        private int _coachDodge;
        private Color _trailColor;
        private bool _touching;
        private readonly List<DuelEvent> _events = new List<DuelEvent>();

        // lần đầu đấu: các dòng cách đánh chờ hiện (mỗi dòng HowToSeconds giây, dòng đầu sau màn VS)
        private const float HowToFirstDelay = 2.6f, HowToSeconds = 3.4f;
        private readonly Queue<string> _howToQueue = new Queue<string>();
        private float _howToT;

        // đầu trận: màn VS chạy hết rồi 3 · 2 · 1 · "ĐÁNH!" — tới lúc đó 2 bên đứng yên, chưa nhận chạm (Dat 16/12)
        private FightCountdown _count;

        public static DuelScene Enter(ServiceLocator s, DuelOptions options, Action onExit)
        {
            if (options?.Session == null || options.Local == null) throw new ArgumentNullException(nameof(options));
            var scene = new GameObject("PawAI_Duel").AddComponent<DuelScene>();
            scene.Build(s, options, onExit);
            return scene;
        }

        private const string ControlsHint = "Vuốt = lướt né · chạm lúc lóe vàng = đỡ · vẽ ấn = chiêu";

        private int Me => _session.MySide;
        private int Foe => _session.FoeSide;
        private DuelSimulation Sim => _session.Sim;

        private void Build(ServiceLocator s, DuelOptions o, Action onExit)
        {
            if (Application.isMobilePlatform) Screen.orientation = ScreenOrientation.Portrait;
            _opt = o;
            _session = o.Session;
            _local = o.Local;
            _pets = s.Get<PetService>();
            _bus = s.TryGet(out EventBus bus) ? bus : null;
            _log = s.Get<ILog>();
            _onExit = onExit;
            transform.position = ArenaPos;
            TowerFloor tw = o.Tower;
            _cam = Camera.main;
            if (_cam != null)
            {
                _camPos = _cam.transform.position;
                _camRot = _cam.transform.rotation;
                _camFov = _cam.fieldOfView;
            }
            _glow = GlowFx.Create(transform);
            _arena = tw != null ? TowerArena.Create(transform, _cam, tw, Sim, Me, _glow) : TowerArena.CreateCourt(transform, _cam, Sim, Me, _glow);   // Leo tháp: sân 3D theo nhóm tầng (G63); 1vs1: sới hội làng
            if (_arena == null)
            {
                _scenic = tw != null ? ArenaBuilder.BuildClearing(transform, tw.Theme.Arena, Sim.Config.ArenaRadius, false)
                                     : ArenaBuilder.BuildClearing(transform, Sim.Config.ArenaRegion, Sim.Config.ArenaRadius);
                if (tw != null) DuelTowerProps.Build(transform, Sim);
            }
            ArenaSolids.Set(transform.position, Sim.Pillars);
            _views[Me] = HunterView.Create(transform, _pets, s.Get<EvolutionService>());
            DuelFighter foeF = Sim.Fighters[Foe];
            if (foeF.IsMonster) _mon = MonsterView.Create(transform, foeF.Monster, Mathf.Clamp(tw != null ? tw.Theme.Arena : 0, 0, 4));
            else
            {
                _views[Foe] = HunterView.Create(transform, o.FoeDna, o.FoeLook, o.FoeAccessory);
                if (tw != null) VillainLook.Apply(_views[Foe], tw.Boss);
            }
            for (int i = 0; i < 2; i++) _views[i]?.Snap(Sim.Fighters[i].Body);
            _fx = DuelFx.Create(transform, _glow, _session, _views[0], _views[1], _mon, tw != null && !foeF.IsMonster, tw != null && tw.Boss);
            _fx.Shake = Shake;
            if (_cam != null)
            {
                _cam.fieldOfView = CamFov;
                if (_arena == null) ApplyFog();
            }
            DuelFighter me = Sim.Fighters[Me], foe = Sim.Fighters[Foe];
            _axis = new Vector2(foe.X - me.X, foe.Y - me.Y).normalized;
            _focus = Mid();
            _trailColor = TrailColor(me.Kit.Element);
            string foeSub = (o.FoePlayer ?? "") + (string.IsNullOrEmpty(o.FoeTitle) ? "" : " · " + o.FoeTitle);
            _hud = DuelHud.Create(transform, _pets.Current.Name, o.FoeName ?? "Đối thủ", foeSub, OnQuit);
            _hud.SetElements(me.Kit.Element, foe.Kit.Element);
            string foeLine = foe.IsMonster ? ("Quái · " + ElementSkills.StageName(foe.Kit.Stage) + (tw != null && tw.Boss ? " · Trùm" : foe.Monster.Elite ? " · Đầu đàn" : ""))
                                           : KitLine(foe.Kit);
            int match = foe.IsMonster ? HuntElements.Match(me.Kit.Element, foe.Monster.Def) : DuelElements.Match(me.Kit.Element, foe.Kit.Element);
            _hud.SetMatchup(match, foe.IsMonster);
            if (o.Practice) _hud.Tag("ĐẤU TẬP");
            if (tw != null) _hud.Tag(TowerTag(tw));
            if (_arena != null)
            {
                _hud.UseGlass(tw, Sim.Poise01(Foe) >= 0f, tw != null && tw.Boss ? new[] { Sim.Config.Hunt.PhaseTwoBelow, Sim.Config.Hunt.EnrageBelow } : new float[0]);
                _hud.ShowIntro(tw, o.Practice ? "ĐẤU TẬP" : "ĐẤU HẠNG", _pets.Current.Name, me.Kit.Element, KitLine(me.Kit), o.FoeName ?? "Đối thủ", foe.Kit.Element, tw == null && !string.IsNullOrEmpty(foeSub) ? foeSub + "\n" + foeLine : foeLine, match);
                StageIntro();
            }
            else
                _hud.ShowVs(_pets.Current.Name, me.Kit.Element, KitLine(me.Kit), o.FoeName ?? "Đối thủ", foe.Kit.Element,
                            (string.IsNullOrEmpty(o.FoePlayer) ? "" : o.FoePlayer + " · ") + foeLine,
                            tw != null && tw.Boss && tw.Theme.Boss != null ? tw.Theme.Boss.Title : ArenaLobby.MatchLine(me.Kit.Element, foe.Kit.Element));
            // lần đầu: từng dòng cách đánh hiện lần lượt trong bong bóng gợi ý, trận vẫn chạy (không dùng thẻ chặn màn)
            if (s.TryGet(out SettingsService settings) && !settings.HasSeenHowTo("duel"))
            {
                settings.MarkHowToSeen("duel");
                foreach (BattleUi.HowToRow r in DuelHud.Rows()) _howToQueue.Enqueue(r.Head + ": " + r.Text);
                _howToT = HowToFirstDelay;
            }
            else if (_arena == null) _hud.Hint(ControlsHint, 3.5f);   // sân 3D: nhắc lúc đếm 3 · 2 · 1, khỏi che màn giới thiệu
            _input = new LegacyPointerInput();
            _gestures = new DuelGestures();
            _gestures.SetRunes(me.Kit.Element);
            _layer = GestureLayer.Create(transform);
            _layer.SetColor(_trailColor);
            _coach = new RuneCoach();
            _hud.SetChipRune(1, _gestures.SkillRune, _trailColor);
            _hud.SetChipRune(3, _gestures.UltimateRune, new Color(1f, 0.62f, 0.26f));
            UpdateHud();
            _count = new FightCountdown(DuelHud.VsSeconds);
            Sfx.Music(MusicId.Battle, 0.36f);
            _log.Info("[PawAI] Vào trận 1vs1" + (_session.Networked ? " (máy chủ)" : "") + ": " + HuntSkills.Describe(me.Kit) + " vs " + HuntSkills.Describe(foe.Kit));
        }

        /// <summary>Nhãn góc màn Leo tháp: "TẦNG 10 · TRÙM", "TẦNG 7 · THỬ THÁCH"...</summary>
        public static string TowerTag(TowerFloor f) =>
            "TẦNG " + f.Number + (f.Boss ? " · TRÙM" : f.Elite ? " · TINH ANH" : f.Kind == TowerFloorKind.Trial ? " · THỬ THÁCH" : "");

        private Vector3 CenterOf(int side) =>
            _views[side] != null ? _views[side].Center : _mon != null ? _mon.Center : transform.position;

        public static string KitLine(BattleKit k) =>
            (k.HasSpecies ? k.SpeciesDef.Name + " · " : "") + ElementSkills.ElementName(k.Element) + " · " + ElementSkills.StageName(k.Stage);

        internal static Color TrailColor(BattleElement e)
        {
            switch (e)
            {
                case BattleElement.Fire: return new Color(1f, 0.55f, 0.2f, 1f);
                case BattleElement.Water: return new Color(0.35f, 0.75f, 1f, 1f);
                case BattleElement.Light: return new Color(1f, 0.92f, 0.45f, 1f);
                case BattleElement.Steel: return new Color(0.78f, 0.86f, 1f, 1f);
                case BattleElement.Shadow: return new Color(0.75f, 0.45f, 1f, 1f);
                default: return new Color(1f, 1f, 1f, 0.9f);
            }
        }

        /// <summary>Bỏ cuộc cần bấm 2 lần (lần 1 nút đổi thành "Chắc chưa?" 2,5 giây) — chạm nhầm không mất trận.</summary>
        private void OnQuit()
        {
            if (_session == null || _session.Finished) return;
            if (!_hud.ConfirmQuit()) return;
            _session.Quit();
        }

        // ------------------------------------------------------------------ mỗi frame

        private void Update()
        {
            if (_session == null) return;
            if (_hud.HowToOpen && !_session.Networked) return;   // đang đọc thẻ cách chơi (trận trên máy): chờ
            float dt = Time.deltaTime;
            if (!_count.Done && !_session.Finished && Countdown(dt)) return;
            float view = dt;
            if (_freeze > 0f)
            {
                _freeze -= dt;
                view *= 0.2f;
            }
            else if (_slow > 0f)
            {
                _slow -= dt;
                view *= 0.5f;
            }
            ReadInput();
            _events.Clear();
            // trận qua máy chủ chạy theo đồng hồ thật (khựng hình chỉ là hoạt cảnh); trận trên máy chậm lại cùng hoạt cảnh
            _session.Advance(_session.Networked ? dt : view, _events);
            foreach (DuelEvent e in _events)
            {
                OnEvent(e);
                _fx.OnEvent(e);
            }
            if (_opt.Tower != null) FoePose();
            bool over = _session.Finished, fog = !over && Sim.FogHides(Me);   // Hồ Sương Mù: đối thủ ở xa bị sương che
            for (int i = 0; i < 2; i++)
            {
                DuelFighter f = Sim.Fighters[i];
                if (_views[i] == null) continue;
                _views[i].Resting = over;
                _views[i].Tick(f.Body, view);
                if (i == Foe) _views[i].SetHidden((!over && f.Body.Invisible) || fog || _foeGone);   // đối thủ ẩn mình: mình mất dấu
            }
            if (_mon != null)
            {
                _mon.Resting = over;
                _mon.Tick(view);
                bool show = (!fog || !Sim.Fighters[Foe].Alive) && !_mon.Gone && !_foeGone;   // chết xong thì dọn, không để xác bẹp trên sân
                if (_mon.gameObject.activeSelf != show) _mon.gameObject.SetActive(show);
            }
            TickMinions(view);
            if (_arena != null) EndTick(dt);
            if (_session == null) return;   // vừa rời sân
            if (_opt.Tower != null && Sim.Time > 4f) HazardHint();
            if (_arena != null || _opt.Tower != null) LastSeconds();
            if (_howToQueue.Count > 0 && !_session.Finished && (_howToT -= dt) <= 0f)
            {
                _howToT = HowToSeconds;
                _hud.Hint(_howToQueue.Dequeue(), HowToSeconds - 0.2f);
            }
            _glow.TimeScale = 1f;
            UpdateHud();
            if (_session.Networked && _session.Feed != null && !_session.Feed.Started && !_session.Finished && (_waitHintT -= dt) <= 0f)
            {
                _waitHintT = 1f;
                _hud.Hint("Chờ đối thủ vào trận...", 1.2f);
            }
            if (_session.Finished) _layer.Guide(Shape.None, null, null);   // trận xong thì cất bảng ấn mẫu
            if (_session.Finished && _endT < 0f)
            {
                _endT = _arena == null ? 1.4f : _session.Won ? 2.2f : 1.6f;   // sân 3D: xem cổng mở rồi mới hiện thẻ
                Pay();
            }
            if (_endT > 0f && !_resultShown && (_endT -= Time.deltaTime) <= 0f) ShowResult();
        }

        /// <summary>
        /// Đầu trận: VS → 3 · 2 · 1 → "ĐÁNH!". Trong lúc đếm trận chưa chạy (trận qua máy chủ: chưa báo sẵn sàng, máy chủ chờ),
        /// 2 bé thở / đứng thủ thế tại chỗ. true = còn đang đếm (frame này không chạy trận).
        /// </summary>
        private bool Countdown(float dt)
        {
            int beat = _count.Tick(dt);
            if (_arena != null) IntroTick(dt);
            if (beat > 0)
            {
                _hud.Count(beat, _count.BeatSeconds * 0.95f);
                if (Court) Sfx.Play(SoundId.Drum, 0.6f, beat == 1 ? 1.12f : 1f);
                else Sfx.Play(SoundId.Chime, 0.35f, beat == 1 ? 1.25f : 1f);
                if (_arena != null)
                {
                    _fx.Beat(beat);
                    _arena.Drum(1f + 0.2f * (3 - beat));
                    if (beat == 3 && _howToQueue.Count == 0) _hud.Hint(ControlsHint, 3f);
                }
            }
            else if (beat == 0)
            {
                _hud.Big("ĐÁNH!", 0.9f);
                Sfx.Play(SoundId.Fight, 0.55f);
                if (_arena != null)
                {
                    IntroOver();
                    _fx.Begin();
                    if (Court) Sfx.Play(SoundId.Drum, 0.7f, 0.82f);
                }
                return false;
            }
            for (int i = 0; i < 2; i++)
                if (_views[i] != null) _views[i].Tick(Sim.Fighters[i].Body, dt);
            _mon?.Tick(dt);
            UpdateHud();
            return true;
        }

        /// <summary>
        /// Ngón tay → gesture → lệnh (G60): kéo = hướng chạy, giữ yên = khiên (ngay lúc giữ), nhấc tay = chạm / vuốt / ấn.
        /// Vệt sáng theo ngón, vòng giữ yên, bảng ấn hướng dẫn (lúc chiêu vừa sẵn sàng / vừa vẽ gần giống), cần điều khiển.
        /// </summary>
        private void ReadInput()
        {
            PointerSample p = _input.Read();
            float h = Mathf.Max(1f, Screen.height);
            float now = Time.unscaledTime;
            Vector3 fwd = CamGroundForward();
            _gestures.SetView(fwd.x, fwd.z);
            if (_session.Finished || _hud.ResultShown || (_hud.HowToOpen && !_session.Networked))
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
                        _touching = !_hud.IsOverUi(p.Position);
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
            _local.SetMove(_gestures.MoveX, _gestures.MoveY);
            if (_gestures.MoveX != 0f || _gestures.MoveY != 0f) _firstMove = true;
            bool stick = _touching && !_gestures.Drawing && (_gestures.MoveX != 0f || _gestures.MoveY != 0f);
            _hud.SetStick(stick, new Vector2(_gestures.StartX, _gestures.StartY) * h, new Vector2(_gestures.X, _gestures.Y) * h);
            _layer.Hold(new Vector2(_gestures.StartX, _gestures.StartY) * h, _touching ? _gestures.Hold01 : 0f, Sim.DefendReady(Me));
            Coach();
        }

        /// <summary>Bảng ấn hướng dẫn: chiêu hệ / Tuyệt chiêu vừa sẵn sàng mà trận này chưa vẽ trúng lần nào thì hiện ấn cần vẽ.</summary>
        private void Coach()
        {
            DuelFighter me = Sim.Fighters[Me];
            Shape want = _coach.Want(Sim.SkillReady(Me) && me.SkillDef != null, Sim.UltimateReady(Me) && me.UltimateDef != null,
                                     _gestures.SkillRune, _gestures.UltimateRune, Time.unscaledDeltaTime, out bool ult);
            if (want == Shape.None)
            {
                _layer.Guide(Shape.None, null, null);
                return;
            }
            HuntSkillDef def = ult ? me.UltimateDef : me.SkillDef;
            _layer.Guide(want, "Vẽ " + ShapeBook.Name(want), def != null ? def.Name : "");
        }

        /// <summary>Gesture → thao tác: đưa vào hàng chờ (đệm 0,25 s) + báo ngay trên màn (tên chiêu / chưa mở / đang hồi / chưa đủ Nộ).</summary>
        private void OnGesture(DuelGesture g, Vector2 at)
        {
            if (g == DuelGesture.Drag && _gestures.LastRune == Shape.None && _gestures.NearRune != Shape.None)   // vẽ gần giống: chỉ lại ấn
            {
                _layer.Say(at, "Gần giống " + ShapeBook.Glyph(_gestures.NearRune) + " — vẽ gọn hơn", new Color(0.8f, 0.8f, 0.85f));
                _coach.Remind(_gestures.NearRune);
                return;
            }
            DuelAction act = _gestures.ActionOf(g);
            if (act == DuelAction.None) return;
            DuelFighter me = Sim.Fighters[Me];
            HuntConfig hc = Sim.Config.Hunt;
            int slot = act == DuelAction.Pounce ? 0 : act == DuelAction.Skill ? 1 : act == DuelAction.Defend ? 2 : act == DuelAction.Ultimate ? 3 : 4;
            string name;
            bool ok;
            int grade = -1;
            switch (act)
            {
                case DuelAction.Skill:
                    name = me.SkillDef == null ? "Mở khi lên Child" : !Sim.SkillReady(Me) ? "Đang hồi chiêu" : me.SkillDef.Name;
                    ok = me.SkillDef != null && Sim.SkillReady(Me);
                    grade = HandPlay.RuneGrade(_gestures.LastScore, hc);
                    break;
                case DuelAction.Defend:
                    name = me.DefenseDef == null ? "Mở khi lên Adult" : !Sim.DefendReady(Me) ? "Khiên đang hồi" : me.DefenseDef.Name;
                    ok = me.DefenseDef != null && Sim.DefendReady(Me);
                    break;
                case DuelAction.Ultimate:
                    name = me.UltimateDef == null ? "Mở khi lên Adult" : !Sim.RageFull(Me) ? "Chưa đủ Nộ" : me.UltimateDef.Name;
                    ok = me.UltimateDef != null && Sim.UltimateReady(Me);
                    grade = HandPlay.RuneGrade(_gestures.LastScore, hc);
                    break;
                case DuelAction.Dodge:
                    name = Sim.RollReady(Me) ? "" : "Hết lượt lướt";
                    ok = Sim.RollReady(Me);
                    break;
                default:
                    bool coming = Sim.Incoming(Me, out float left, out _), locked = me.Body.ParryLock > 0f, parry = coming && left <= hc.ParryWindow && !locked;
                    ok = parry || Sim.PounceReady(Me);
                    name = parry ? "ĐỠ!" : ok ? me.PounceDef.Name : coming ? "Sớm quá!"   // chưa lóe vàng đã chạm (hoặc đang bị khóa đỡ vì chạm sớm)
                         : Sim.PounceCooldown01(Me) > 0f ? "Đang lấy sức" : Sim.Gap > hc.PounceRange + me.PounceDef.ExtraRange ? "Lại gần hơn" : me.PounceDef.Name;
                    break;
            }
            _local.Press(act, Sim.Time, grade, _gestures.FlickX, _gestures.FlickY);   // chưa ra được ngay thì đệm 0,25 s (vừa hồi xong là ra)
            if (act == DuelAction.Dodge)
            {
                Vector2 d = new Vector2(at.x, at.y) - new Vector2(_gestures.StartX, _gestures.StartY) * Mathf.Max(1f, Screen.height);
                _layer.Flick(at, d, ok);
                if (!ok) _layer.Say(at, name, new Color(0.75f, 0.75f, 0.8f));
            }
            else if (g == DuelGesture.Rune)
            {
                float hgt = Mathf.Max(1f, Screen.height);
                _layer.RuneHit(new Vector2(_gestures.RuneCenterX, _gestures.RuneCenterY) * hgt, _gestures.RuneSize * hgt, _gestures.LastRune, grade, name, ok);
                if (ok) _coach.Cast(_gestures.LastRune);
            }
            else _hud.PopGesture(at, slot, name, ok);
            if (!ok) Sfx.Play(SoundId.Wrong, 0.25f, 1.3f);
        }

        // ------------------------------------------------------------------ sự kiện -> tiếng + HUD (hình ở DuelFx)

        private void OnEvent(DuelEvent e)
        {
            if (e.Side < 0)   // luật bãi
            {
                HazardEvent(e);
                return;
            }
            bool mine = e.Side == Me;
            int sideIdx = e.Side == 1 ? 1 : 0;
            HunterView v = _views[sideIdx];
            DuelFighter f = Sim.Fighters[sideIdx];
            Vector3 vc = CenterOf(sideIdx);
            if (TowerEvent(e, f, mine, vc)) return;
            switch (e.Kind)
            {
                case HuntEventKind.Hit:
                {
                    int victim = e.Target == 1 ? 1 : 0;
                    Vector3 at = e.Target < 0 ? transform.position + new Vector3(e.X, 0.5f, e.Y) : CenterOf(victim);
                    if (e.Target >= 0 && victim == Foe) _mon?.Hit();
                    var look = (HuntLook)e.Value;
                    bool light = look == HuntLook.Bite || look == HuntLook.Swipe || look == HuntLook.Peck;
                    Sfx.PlayVaried(e.Crit ? SoundId.HitCrit : light ? SoundId.HitLight : SoundId.HitHeavy, 0.5f, 0.08f);
                    Color num = victim == Me ? new Color(1f, 0.45f, 0.4f) : e.Crit ? new Color(1f, 0.85f, 0.3f) : Color.white;
                    if (_hud.Numbers != null) _hud.Numbers.Damage(victim, at + Vector3.up * 0.5f, e.Amount, e.Crit, victim == Me);
                    else FxBurst.Popup(transform, at + Vector3.up * 0.4f, Mathf.Max(1, Mathf.RoundToInt(e.Amount)).ToString(), num, e.Crit ? 0.25f : 0.17f);
                    if ((e.Tag & HuntHitTag.Counter) != 0) Say(at + Vector3.up * 0.85f, "PHẢN ĐÒN!", new Color(0.65f, 0.95f, 1f), 0.22f, 1.2f);
                    else if ((e.Tag & HuntHitTag.Open) != 0) Say(at + Vector3.up * 0.85f, "Trúng chỗ hở!", new Color(1f, 0.85f, 0.35f), 0.2f, 1.2f);
                    else if ((e.Tag & HuntHitTag.Weak) != 0 && !light) Say(at + Vector3.up * 0.85f, "Khắc hệ!", new Color(1f, 0.7f, 0.35f), 0.18f, 2.2f);
                    if (e.Crit) Shake(0.04f);
                    if ((e.Tag & (HuntHitTag.Open | HuntHitTag.Counter)) != 0) _freeze = Mathf.Max(_freeze, 0.06f);
                    break;
                }
                case HuntEventKind.PetHurt:
                    v?.OnHurt();
                    if (mine) Shake(e.Value == 1 ? 0.07f : 0.03f);
                    if (mine && _arena != null) _hud.HurtFlash(e.Value == 1 ? 1f : 0.45f);
                    if (mine && !_firstMove && e.Value == 1) _hud.Hint("Thấy vùng đỏ dưới chân thì giữ + kéo để chạy ra!", 2.5f);
                    break;
                case HuntEventKind.Bite:
                    v?.OnBite((HuntLook)e.Value);
                    break;
                case HuntEventKind.Lunge:
                    Sfx.PlayVaried(SoundId.Pounce, 0.25f, 0.1f);
                    break;
                case HuntEventKind.Pounce:
                    v?.OnPounce();
                    Sfx.PlayVaried(SoundId.Pounce, 0.55f, 0.08f);
                    break;
                case HuntEventKind.Shot:
                    v?.OnCast(false);
                    break;
                case HuntEventKind.Skill:
                    v?.OnCast(true);
                    if (f.SkillDef != null && !(mine && _arena != null))   // sân 3D: nét vẽ vừa xong đã hiện tên chiêu của mình
                        Say(vc + Vector3.up * 0.8f, f.SkillDef.Name + "!", mine ? new Color(0.75f, 0.9f, 1f) : new Color(1f, 0.7f, 0.6f), 0.2f);
                    DuelFx.PlayCast((HuntLook)e.Value);
                    break;
                case HuntEventKind.Ultimate:
                    v?.OnUltimate();
                    _hud.Big(f.UltimateDef != null ? f.UltimateDef.Name.ToUpperInvariant() + "!" : "TUYỆT CHIÊU!", 1.2f);
                    Sfx.Play(SoundId.UltCharge, 0.55f);
                    DuelFx.PlayCast((HuntLook)e.Value);
                    _slow = 0.35f;
                    Shake(0.08f);
                    break;
                case HuntEventKind.Defend:
                    if (f.DefenseDef != null) Say(vc + Vector3.up * 0.8f, f.DefenseDef.Name + "!", new Color(0.7f, 0.95f, 1f), 0.2f);
                    Sfx.Play(SoundId.Guard, 0.5f);
                    break;
                case HuntEventKind.Shielded:
                    Sfx.PlayVaried(SoundId.Block, 0.45f, 0.08f);
                    break;
                case HuntEventKind.Dodged:
                    Sfx.PlayVaried(SoundId.Swish, 0.35f, 0.1f);
                    Say(vc + Vector3.up * 0.5f, "NÉ!", new Color(0.6f, 0.95f, 1f), 0.18f);
                    break;
                case HuntEventKind.Roll:
                    Sfx.PlayVaried(SoundId.WhooshQuick, mine ? 0.4f : 0.25f, 0.1f);
                    break;
                case HuntEventKind.PerfectDodge:   // G60: lướt sát giờ đòn trúng
                    Sfx.Play(SoundId.Counter, 0.45f, 1.25f);
                    if (mine)
                    {
                        _hud.Big("NÉ CHUẨN!", 0.8f);
                        _slow = Mathf.Max(_slow, 0.45f);
                        Shake(0.03f);
                        if (_coachDodge < 2 && _coachDodge++ >= 0) _hud.Hint("Đối thủ đang hở — đánh ngay!", 1.4f);
                    }
                    else Say(vc + Vector3.up * 0.9f, "Né chuẩn!", new Color(0.65f, 0.95f, 1f), 0.2f);
                    break;
                case HuntEventKind.Parry:   // G60: chạm đúng lúc lóe vàng
                    Sfx.Play(SoundId.Guard, 0.55f, 1.1f);
                    Sfx.Play(SoundId.Counter, 0.4f, 0.9f);
                    _freeze = Mathf.Max(_freeze, 0.12f);
                    Shake(0.06f);
                    if (mine) _hud.Big("ĐỠ!", 0.8f);
                    else Say(vc + Vector3.up * 0.9f, "Bị đỡ đòn!", new Color(1f, 0.85f, 0.35f), 0.2f);
                    break;
                case HuntEventKind.Rune:
                    if (mine && e.Value >= 2) Sfx.Play(SoundId.Chime, 0.4f, 1.5f);
                    break;
                case HuntEventKind.CounterReady:
                    if (!mine) break;
                    _slow = Mathf.Max(_slow, 0.25f);
                    _hud.Numbers?.Drop("NÉ!");   // 1 cú né 1 nhãn thôi
                    Say(vc + Vector3.up * 0.9f, "Né đẹp! Phản đòn!", new Color(0.65f, 0.95f, 1f), 0.2f);
                    Sfx.Play(SoundId.Chime, 0.35f, 1.4f);
                    break;
                case HuntEventKind.Combo:
                    if (mine && _arena != null) _hud.Combo(e.Value);   // sân 3D: số chuỗi đứng bên phải, khỏi che giữa màn
                    else if (mine && e.Value > 0 && e.Value % 5 == 0) _hud.Big("Chuỗi " + e.Value + "!", 0.8f);
                    break;
                case HuntEventKind.Healed:
                    if (_hud.Numbers != null) _hud.Numbers.Heal(sideIdx, vc + Vector3.up * 0.6f, e.Amount, f.Body.MaxHp);
                    else Say(vc + Vector3.up * 0.6f, "+" + Mathf.Max(1, Mathf.RoundToInt(e.Amount)), new Color(0.45f, 1f, 0.55f), 0.18f);
                    break;
                case HuntEventKind.Stunned:
                    Say(vc + Vector3.up * 0.7f, "Choáng!", new Color(1f, 0.9f, 0.4f), 0.17f, 1.6f);
                    break;
                case HuntEventKind.RageFull:
                    if (!mine) break;
                    if (f.UltimateDef != null) _hud.Hint("Đầy Nộ! Vẽ " + ShapeBook.Name(_gestures.UltimateRune) + " để tung " + f.UltimateDef.Name, 2.2f);
                    Sfx.Play(SoundId.RageFull, 0.4f);
                    break;
                case HuntEventKind.Locked:
                    if (!mine) break;
                    _hud.Hint(e.Value == 0 ? "Chiêu riêng mở khi bé lên Child — chăm bé lớn nhé!"
                            : e.Value == 1 ? "Khiên hệ mở khi bé tiến hóa vào hệ (Adult) — chăm bé lớn nhé!"
                            : "Tuyệt chiêu mở khi bé lên Adult — chăm bé lớn nhé!", 2f);
                    break;
                case HuntEventKind.Kill:
                {
                    if (e.Target < 0) break;   // quái con bị hạ (MinionGone lo)
                    int dead = e.Target == 1 ? 1 : 0;
                    Sfx.Play(SoundId.Boom, 0.5f, 0.8f);
                    if (_views[dead] != null) _views[dead].OnDead();
                    else _mon?.Die();
                    _slow = 0.6f;
                    break;
                }
                case HuntEventKind.Won:
                case HuntEventKind.Lost:
                    break;
            }
        }

        private void UpdateHud()
        {
            DuelFighter me = Sim.Fighters[Me], foe = Sim.Fighters[Foe];
            _hud.SetHp(me.Hp01, foe.Hp01);
            _hud.SetHpText(Mathf.CeilToInt(Mathf.Max(0f, me.Body.Hp)), Mathf.RoundToInt(me.Body.MaxHp),
                           Mathf.CeilToInt(Mathf.Max(0f, foe.Body.Hp)), Mathf.RoundToInt(foe.Body.MaxHp));
            float poise = Sim.Poise01(Foe), dazed = Sim.Dazed01(Foe);
            _hud.SetRage(Sim.Rage01(Me), poise < 0f ? Sim.Rage01(Foe) : dazed > 0f ? dazed : poise, Sim.RageFull(Me) && me.UltimateDef != null && !_session.Finished);
            if (_arena != null)
            {
                _hud.SetFoeState(FoeMoodNow(foe, dazed), dazed);
                _hud.SetGoals(me.Hp01, Sim.Time, me.UsedGuard);
            }
            _hud.SetTime(Sim.TimeLeft);
            Hunter h = me.Body;
            _hud.SetChip(0, me.PounceDef.Name, false, "", h.Action == HunterAction.Pounce ? 1f : Sim.PounceCooldown01(Me), Sim.PounceReady(Me));
            _hud.SetChip(1, me.SkillDef != null ? me.SkillDef.Name : "Chiêu riêng", me.SkillDef == null, "mở khi lên Child", Sim.SkillCooldown01(Me), Sim.SkillReady(Me));
            _hud.SetChip(2, me.DefenseDef != null ? me.DefenseDef.Name : "Khiên hệ", me.DefenseDef == null, "mở khi lên Adult",
                         h.BuffLeft > 0f ? 1f : Sim.DefendCooldown01(Me), Sim.DefendReady(Me));
            _hud.SetChip(3, me.UltimateDef != null ? me.UltimateDef.Name : "Tuyệt chiêu", me.UltimateDef == null, "mở khi lên Adult",
                         me.UltimateDef != null && !Sim.RageFull(Me) ? 1f - Sim.Rage01(Me) : 0f, Sim.UltimateReady(Me));
            // G60: ô "Lướt né" (vuốt) với 2 vạch lượt; ô cào sáng vàng "ĐỠ!" khi đòn địch đang lóe.
            _hud.SetChip(4, "Lướt né", false, "", h.Action == HunterAction.Roll ? 1f : 0f, Sim.RollReady(Me));
            _hud.SetRolls(Sim.RollsLeft(Me), Sim.Config.Hunt.RollCharges, Sim.RollRecharge01(Me));
            _hud.SetParry(Sim.Parryable(Me));
        }

        private void Shake(float amount) => _shake = Mathf.Max(_shake, amount);

        /// <summary>Chữ nổi ngoài sân. Sân tháp vẽ trên HUD (viền rõ, không đè nhau; `rest` giây mới lặp lại chữ cũ), trận thường như trước.</summary>
        private void Say(Vector3 at, string text, Color c, float height, float rest = 0f)
        {
            if (_hud.Numbers != null) _hud.Numbers.Say(at + Vector3.up * 0.35f, text, c, 0.56f + (height - 0.16f) * 3.5f, rest);
            else FxBurst.Popup(transform, at, text, c, height);
        }

        // ------------------------------------------------------------------ camera 45°

        private Vector3 Mid()
        {
            DuelFighter me = Sim.Fighters[Me], foe = Sim.Fighters[Foe];
            return new Vector3((me.X + foe.X) * 0.5f, 0f, (me.Y + foe.Y) * 0.5f);
        }

        /// <summary>Hướng nhìn của camera trên mặt đất = trục bé → đối thủ xoay trái CamTurn độ (đối thủ lệch sang phải khung).</summary>
        private Vector3 CamGroundForward()
        {
            float a = CamTurn * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            return new Vector3(_axis.x * c - _axis.y * s, 0f, _axis.x * s + _axis.y * c);
        }

        private void LateUpdate()
        {
            if (_cam == null || _session == null) return;
            float dt = Time.deltaTime;
            DuelFighter me = Sim.Fighters[Me], foe = Sim.Fighters[Foe];
            Vector2 want = new Vector2(foe.X - me.X, foe.Y - me.Y);
            if (want.magnitude > 1.2f)   // 2 bé sát nhau / đè lên nhau thì giữ hướng cũ (không lật camera)
            {
                want.Normalize();
                if (Vector2.Dot(want, _axis) < -0.2f) want = (want + new Vector2(-_axis.y, _axis.x) * 0.5f).normalized;   // vòng ra sau nhau: xoay dần, không giật
                _axis = Vector2.Lerp(_axis, want, 1f - Mathf.Exp(-dt * 1.6f)).normalized;
            }
            _focus = Vector3.Lerp(_focus, Mid(), 1f - Mathf.Exp(-dt * 4f));
            float gap = new Vector2(foe.X - me.X, foe.Y - me.Y).magnitude;
            float aspect = Mathf.Max(0.3f, _cam.aspect);
            float wantDist = Mathf.Clamp(8.5f + gap * 1.15f, 9f, 16f) * (1f + Mathf.Clamp(0.56f / aspect - 1f, 0f, 0.5f));
            _dist = Mathf.Lerp(_dist, wantDist, 1f - Mathf.Exp(-dt * 2f));
            _shake = Mathf.Max(0f, _shake - dt * 1.8f);
            Vector3 jitter = _shake > 0f ? new Vector3(UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(-1f, 1f)) * _shake * 0.3f : Vector3.zero;
            if (_arena != null)
            {
                ArenaCamera(gap, jitter, dt);
                return;
            }
            Vector3 fwd = CamGroundForward();
            float pitch = CamPitch * Mathf.Deg2Rad;
            Vector3 focus = ArenaPos + _focus + Vector3.up * 0.4f;
            Vector3 eye = focus - fwd * (Mathf.Cos(pitch) * _dist) + Vector3.up * (Mathf.Sin(pitch) * _dist) + jitter;
            _cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(focus - eye));
        }

        // ------------------------------------------------------------------ sương theo vùng (như Săn quái)

        private void ApplyFog()
        {
            _fogSaved = true;
            _fog0 = RenderSettings.fog;
            _fogMode0 = RenderSettings.fogMode;
            _fogStart0 = RenderSettings.fogStartDistance;
            _fogEnd0 = RenderSettings.fogEndDistance;
            _fogColor0 = RenderSettings.fogColor;
            _camBg0 = _cam.backgroundColor;
            if (_opt.Tower != null)
            {
                TowerFog(_opt.Tower.Theme);
                return;
            }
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
            RestoreFog();
            PawAI.Pet.MotionSolids.Clear();
        }

        // ------------------------------------------------------------------ hết trận

        /// <summary>Đấu tốn sức như trận PvP cũ (trừ 1 lần lúc hết trận) + báo nhiệm vụ ngày.</summary>
        private void Pay()
        {
            if (_paid) return;
            _paid = true;
            bool won = _session.Won;
            if (won) _views[Me]?.OnWin();
            if (_arena != null) StageEnd(won);
            _hud.Numbers?.Fade();
            bool late = _opt.Tower != null && _session.Reason == "time";
            if (!won || _arena == null || !BossFloor) _hud.Big(won ? "THẮNG!" : late ? "HẾT GIỜ!" : _session.MyOutcome == BattleOutcome.Draw ? "HÒA" : "THUA", 1.6f);
            Sfx.Music(MusicId.None);
            Sfx.Play(won ? SoundId.Win : SoundId.Lose, 0.7f);
            if (_pets.HasPet && !_opt.Free)
            {
                var c = new BattleSessionConfig();
                _pets.Spend(NeedType.Energy, c.FightEnergyCost);
                _pets.Spend(NeedType.Satiety, c.FightSatietyCost);
            }
            _bus?.Publish(new BattleEnded((int)(_opt.Practice || _opt.Tower != null ? BattleMode.BotFight : BattleMode.Ranked), won));
            _log.Info("[PawAI] Hết trận 1vs1: " + _session.MyOutcome + " (" + _session.Reason + ")" + (_session.HpFixes > 0 ? " · sửa máu " + _session.HpFixes : ""));
        }

        private void ShowResult()
        {
            if (_resultShown) return;
            _resultShown = true;
            DuelReward reward = _opt.Reward != null ? _opt.Reward(_session) : null;
            DuelFighter me = Sim.Fighters[Me], foe = Sim.Fighters[Foe];
            string how = _session.Reason == "left" ? (_session.Won ? "Đối thủ đã rời trận" : "Bỏ cuộc")
                       : _session.Reason == "time" ? (_opt.Tower != null ? "Hết giờ mà chưa hạ được " + (_opt.FoeName ?? "đối thủ") : "Hết giờ: so máu còn lại")
                       : _session.Won ? (_opt.Tower != null ? "Vượt " + _opt.Tower.Code + "!" : "Hạ gục " + (_opt.FoeName ?? "đối thủ") + "!") : _session.MyOutcome == BattleOutcome.Draw ? "Ngang tài ngang sức" : "Bé bị hạ gục";
            string title = _session.Won ? "Thắng!" : _session.MyOutcome == BattleOutcome.Draw ? "Hòa" : "Thua";
            var stats = new[]
            {
                new DuelHud.Stat(UiIcon.Sword, "Sát thương", Mathf.RoundToInt(me.Dealt).ToString(), Mathf.RoundToInt(foe.Dealt).ToString()),
                new DuelHud.Stat(UiIcon.Paw, "Đòn trúng", me.Hits.ToString(), foe.Hits.ToString()),
                new DuelHud.Stat(UiIcon.Bolt, "Né", me.Dodges.ToString(), foe.Dodges.ToString()),
                new DuelHud.Stat(UiIcon.Heart, "Máu còn", DuelHud.Percent(me.Hp01) + "%", DuelHud.Percent(foe.Hp01) + "%"),
            };
            Action back = _opt.Back;
            var buttons = new List<KeyValuePair<string, Action>>
            {
                new KeyValuePair<string, Action>(_opt.BackLabel ?? "Về vườn", () => Leave(false, back)),
            };
            if (_opt.Again != null)
            {
                Action again = _opt.Again;
                bool up = _opt.AgainClimbs;
                buttons.Add(new KeyValuePair<string, Action>(_opt.AgainLabel ?? (_opt.Practice ? "Đấu tập tiếp" : "Đấu trận nữa"), () => Leave(up, again)));
            }
            if (_arena != null)
            {
                List<KeyValuePair<string, bool>> goals = null;
                if (_opt.Tower != null)   // đúng công thức tính sao (TowerGoals)
                {
                    goals = new List<KeyValuePair<string, bool>> { new KeyValuePair<string, bool>("Vượt tầng", true) };
                    foreach (TowerGoal g in TowerGoals.Of(_opt.Tower)) goals.Add(new KeyValuePair<string, bool>(g.Text, TowerGoals.Met(_opt.Tower, g.Kind, me.Hp01, Sim.Time, me.UsedGuard)));
                }
                _hud.ShowSheet(title, how, reward, stats, buttons, _session.Won, _opt.AgainClimbs, foe.Hp01, goals, Drawn);
            }
            else _hud.ShowDuelResult(title, how, reward, stats, buttons);
        }

        private void Exit()
        {
            if (!_session.Finished) _session.Quit();
            if (_arena != null) _arena.Release();   // trả đèn + trời + máy quay trước khi bản đồ tháp / trận sau mở
            if (_cam != null)
            {
                _cam.transform.SetPositionAndRotation(_camPos, _camRot);
                _cam.fieldOfView = _camFov;
            }
            RestoreFog();
            foreach (MonsterView mv in _minions.Values)
                if (mv != null) Destroy(mv.gameObject);
            _minions.Clear();
            if (Application.isMobilePlatform) Screen.orientation = ScreenOrientation.Portrait;
            _pets.Save();
            Action done = _onExit;
            _onExit = null;
            _session = null;   // Update / LateUpdate còn chạy nốt khung hình này: đừng đụng máy quay đã trả lại
            Destroy(gameObject);
            done?.Invoke();
        }
    }
}
