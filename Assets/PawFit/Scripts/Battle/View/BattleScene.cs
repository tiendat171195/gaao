using System;
using System.Collections.Generic;
using PawFit.Core;
using PawFit.Core.Audio;
using PawFit.Core.Unity;
using PawFit.Garden.View;
using PawFit.Pet;
using PawFit.Pet.View;
using UnityEngine;

namespace PawFit.Battle.View
{
    /// <summary>
    /// Dữ liệu 1 trận với đối thủ cho trước để màn đấu dựng (App điền): PvP (từ kết quả ghép trận) hoặc Thám hiểm (sinh vật hoang).
    /// Gồm đối thủ trong trận + thú của họ trông thế nào, và hàm App gọi lúc hết trận để tính Elo / sao / Coin
    /// rồi trả về các dòng chữ cho thẻ kết quả.
    /// </summary>
    public sealed class RankedMatchView
    {
        /// <summary>Ranked (PvP) hoặc Adventure (Thám hiểm, Phase 7.2).</summary>
        public BattleMode Mode = BattleMode.Ranked;

        /// <summary>Sân đấu: -1 = đấu trường thường; 0..4 = vùng Thám hiểm (đồi cỏ, rừng nấm, hồ sương, núi lửa, hang pha lê).</summary>
        public int Theme = -1;

        /// <summary>Cỡ thú đối thủ (trùm Thám hiểm to hơn).</summary>
        public float OpponentScale = 1f;

        /// <summary>Thẻ kết quả có thêm nút này (vd "Đánh lại"): rời màn đấu rồi gọi Again.</summary>
        public string AgainLabel;
        public Action Again;

        public RankedOpponent Opponent;
        public ulong Seed;

        /// <summary>Trận qua máy chủ riêng: nhịp trận máy chủ gửi về (null = người chơi ảo chạy ngay trên máy).</summary>
        public IMatchFeed Feed;

        /// <summary>Tên thú đối thủ, biệt danh người chơi, dòng phụ (vd "Silver · Elo 1180").</summary>
        public string PetName;
        public string PlayerName;
        public string Title;

        public PetDna Dna;
        public GrowthLook Look;
        public AccessoryKind Accessory;

        /// <summary>Hết trận: App ghi Elo / Coin và trả các dòng thêm cho thẻ kết quả (vd "Elo 1000 → 1016 (+16)").</summary>
        public Func<BattleResult, List<string>> OnResult;
    }

    /// <summary>
    /// Màn đấu (màn NGANG): đấu trường dựng bằng code, thú của người chơi (bên trái) vs hình nộm (bên phải),
    /// hoặc vs thú của người chơi khác / người chơi ảo khi đấu PvP (Ranked).
    /// Đọc nét vuốt -> SwipeRecognizer -> BattleSession (C# thuần); sự kiện trận -> hoạt cảnh + hiệu ứng.
    /// Không chứa luật đấu.
    /// </summary>
    public sealed class BattleScene : MonoBehaviour
    {
        private static readonly Vector3 ArenaPos = new Vector3(300f, 0f, 0f);   // xa vườn, camera không thấy vườn
        private static readonly string[] LevelNames = { "Hình nộm Dễ", "Hình nộm Thường", "Hình nộm Khó" };

        private BattleSession _session;
        private PetService _pets;
        private EvolutionService _evo;
        private ILog _log;
        private Action _onExit;
        private Camera _cam;
        private Vector3 _camPos;
        private Quaternion _camRot;
        private float _camFov;
        private FighterRig _player, _dummy;
        private PetMoodFx _playerFx;
        private BattleHud _hud;
        private IPointerInput _input;
        private SwipeRecognizer _recognizer;
        private readonly List<SwipePoint> _stroke = new List<SwipePoint>();
        private bool _stroking;
        private float _dpi = 1f;
        private float _endT = -1f;
        private readonly List<BattleEvent> _events = new List<BattleEvent>();
        private readonly List<SessionNote> _notes = new List<SessionNote>();
        private RankedMatchView _match;
        private string _lastFail;

        // ---- bộ não của bé (Phase 14): học cách bạn đánh + Bé tự đánh theo chiến thuật bé tự nghĩ ----
        private IPlanSource _planner;
        private bool _autoShown, _planEnded;
        private BattlePlan _plan;
        private static readonly Color ShoutColor = new Color(1f, 0.93f, 0.6f);

        // ---- cảm giác đánh (chỉ là hình): khựng hình, chậm lại, rung camera — tính theo giờ thật ----
        private float _stopLeft, _slowLeft, _shake;
        private Vector3 _camBase;

        // ---- hiệu ứng chiêu theo hệ (Phase 11.2): hạt sáng + Bloom, khép ống kính khi tung Tuyệt chiêu ----
        private const float BaseFov = 38f;
        private GlowFx _glow;
        private SkillFx _skillFx;
        private float _fovHold, _fovK;

        public static BattleScene Enter(ServiceLocator s, BattleMode mode, BotLevel level, Action onExit)
        {
            var scene = new GameObject("PawFit_Battle").AddComponent<BattleScene>();
            scene.Build(s, mode, level, onExit, null);
            return scene;
        }

        /// <summary>Vào trận PvP 90 giây với đối thủ đã ghép (người thật sau này / người chơi ảo bây giờ).</summary>
        public static BattleScene EnterRanked(ServiceLocator s, RankedMatchView match, Action onExit)
        {
            if (match == null) throw new ArgumentNullException(nameof(match));
            var scene = new GameObject("PawFit_Battle").AddComponent<BattleScene>();
            scene.Build(s, match.Mode, BotLevel.Normal, onExit, match);
            return scene;
        }

        private void Build(ServiceLocator s, BattleMode mode, BotLevel level, Action onExit, RankedMatchView match)
        {
            if (Application.isMobilePlatform) Screen.orientation = ScreenOrientation.LandscapeLeft;   // đấu: màn ngang
            _pets = s.Get<PetService>();
            _evo = s.Get<EvolutionService>();
            _log = s.Get<ILog>();
            _onExit = onExit;
            _match = match;
            if (match != null)   // PvP: Elo do App (mạng giả lập) / máy chủ tính sau trận; Thám hiểm: sao + Coin do AdventureService
                _session = match.Feed != null ? new BattleSession(_pets, _evo, match.Opponent, match.Feed)
                                              : new BattleSession(_pets, _evo, match.Opponent, match.Seed,
                                                                  match.Mode == BattleMode.Adventure ? BattleMode.Adventure : BattleMode.Ranked);
            else
            {
                ICoinWallet wallet = s.TryGet(out ICoinWallet w) ? w : null;   // thắng Bot có Coin (Phase 5.1)
                _session = new BattleSession(mode, level, _pets, _evo, (ulong)DateTime.UtcNow.Ticks, wallet: wallet);
            }
            _session.Events = s.TryGet(out EventBus bus) ? bus : null;   // hết trận báo BattleEnded (nhiệm vụ ngày)
            transform.position = ArenaPos;
            BuildArena(match != null ? match.Theme : -1);

            // thú của người chơi (bên trái, nhìn sang phải + hơi về camera)
            Transform p = Prim.Group(transform, "Player", new Vector3(-1.3f, 0f, 0f));
            Transform pBody = Prim.Group(p, "Body");
            var host = new GameObject("Pet");
            host.transform.SetParent(pBody, false);
            host.transform.localRotation = Quaternion.Euler(0f, 65f, 0f);
            IPetAvatar avatar = PetAvatarFactory.Create(host, _pets.Current.Dna, PetController.UsePlaceholder);
            avatar.SetGrowth(_evo.Look);
            AccessoryView.Attach(avatar, _pets.Cosmetics?.Equipped ?? AccessoryKind.None);   // ra trận vẫn đeo phụ kiện
            _playerFx = host.AddComponent<PetMoodFx>();
            _playerFx.Init(avatar);
            _player = p.gameObject.AddComponent<FighterRig>();
            _player.Init(pBody, 1f, avatar);

            if (match != null) BuildOpponentPet(match);
            else
            {
                // hình nộm (bên phải, nhìn sang trái)
                Transform d = Prim.Group(transform, "Dummy", new Vector3(1.3f, 0f, 0f));
                Transform dBody = DummyBuilder.Build(d, level, out Transform[] arms);
                dBody.localRotation = Quaternion.Euler(0f, -25f, 0f);
                _dummy = d.gameObject.AddComponent<FighterRig>();
                _dummy.Init(dBody, -1f, null, arms);
            }

            _cam = Camera.main;
            if (_cam != null)
            {
                _camPos = _cam.transform.position;
                _camRot = _cam.transform.rotation;
                _camFov = _cam.fieldOfView;
                _cam.fieldOfView = BaseFov;
                Vector3 eye = ArenaPos + new Vector3(0f, 1.25f, -5f);
                _cam.transform.SetPositionAndRotation(eye, Quaternion.LookRotation(ArenaPos + new Vector3(0f, 0.75f, 0f) - eye));
                _camBase = eye;
            }
            bool training = mode == BattleMode.Training;
            string rightName = match != null ? match.PetName + " · " + match.Title : training ? "Hình nộm tập" : LevelNames[(int)level];
            _hud = BattleHud.Create(transform, training, _pets.Current.Name, rightName, OnButton);
            _glow = GlowFx.Create(transform);
            _skillFx = SkillFx.Create(transform, _glow, _session, _player, _dummy, ArenaPos.y);
            _skillFx.Shake = Shake;
            // Phase 15.3: bỏ hàng ô chiêu ở góc dưới (bạn thấy không cần): chiêu vừa ra hiện tên trên đầu bé, Nộ đầy thì bé rực sáng + nhắc vuốt Z
            _input = new LegacyPointerInput();
            _dpi = Screen.dpi > 0 ? Mathf.Max(1f, Screen.dpi / 160f) : 1f;
            _recognizer = new SwipeRecognizer(new SwipeConfig(), _dpi);
            if (training) _hud.Hint("Vuốt theo bóng mờ để học chiêu. Vuốt xuống để đỡ.", 3f);
            else if (match == null) _hud.Hint("Đánh trúng liên tục để nối combo · đầy Nộ thì vuốt Z", 3f);
            AttachBrain(s, mode, level, match);
            if (match != null)
            {
                _hud.Big(_pets.Current.Name + "   VS   " + match.PetName, 2.2f);
                _hud.Hint(match.Mode == BattleMode.Adventure ? match.PlayerName + " · " + match.Title + " · thắng còn nhiều máu = nhiều sao"
                                                             : "Đối thủ: " + match.PlayerName + " · " + match.Title, 3f);
            }
            Sfx.Music(MusicId.Battle, 0.36f);   // nhạc trận + cồng mở trận (Phase 8.1)
            Sfx.Play(SoundId.Fight, 0.55f);
            _log.Info("[PawFit] Vào trận: " + mode + (match != null ? " · gặp " + match.PlayerName : training ? "" : " · " + level));
        }

        /// <summary>
        /// Gắn bộ não của bé vào trận: bé xem bạn đánh để học (mọi trận trừ Huấn luyện). Trận cho bé tự đánh (đấu hình nộm)
        /// thì có nút "Bé tự đánh"; chiến thuật luật tính dùng ngay, AI trên máy nghĩ xong giữa trận thì bé hô + đổi cách đánh.
        /// </summary>
        private void AttachBrain(ServiceLocator s, BattleMode mode, BotLevel level, RankedMatchView match)
        {
            if (!_pets.HasPet || mode == BattleMode.Training) return;   // sân tập: bạn vuốt theo bóng mờ, không phải cách bạn đánh thật
            BrainData brain = _pets.Brain;
            if (brain == null) return;
            var foe = new MindFoe
            {
                Name = match != null ? match.PetName : LevelNames[(int)level],
                Element = match != null ? (int)match.Opponent.Kit.Element : 0,
                Kind = match == null ? "bot" : match.Mode == BattleMode.Adventure ? "monster" : "player",
                Level = match == null ? (int)level : FoeLevel(),
            };
            if (_session.AutoAllowed)
            {
                _planner = s.TryGet(out IPlanSource planner) ? planner : null;
                _plan = _planner != null ? _planner.StartPlan(foe, OnBetterPlan) : BrainRules.LocalPlan(brain, foe);
            }
            DateTime local = (s.TryGet(out ITimeProvider time) ? time.UtcNow : DateTime.UtcNow).ToLocalTime();
            _session.AttachBrain(brain.Combat, _plan, brain.Traits, foe.Name, foe.Element, BrainRules.DayKey(local));
            if (_session.Auto == null) return;
            _hud.ShowAuto(ToggleAuto);
            _hud.SetAuto(false, _plan?.Tactic);
        }

        /// <summary>Đối thủ yếu hơn (0) / ngang (1) / mạnh hơn (2) so với bé (máu × lực đánh).</summary>
        private int FoeLevel()
        {
            float Score(FighterStats f) => Mathf.Max(1f, f.Hp) * Mathf.Max(1f, f.Atk + 0.5f * f.Def);
            float r = Score(_session.Sim.Fighters[BattleSession.BotSide].Stats) / Score(_session.Sim.Fighters[BattleSession.PlayerSide].Stats);
            return r < 0.85f ? 0 : r > 1.15f ? 2 : 1;
        }

        private void ToggleAuto()
        {
            if (_session.IsOver) return;
            _session.AutoOn = !_session.AutoOn;
            _autoShown = _session.AutoOn;
            _hud.SetAuto(_autoShown, null);
            if (!_autoShown)
            {
                _hud.Hint("Bạn điều khiển lại rồi", 1.4f);
                return;
            }
            _hud.Hint(_pets.Current.Name + " tự đánh theo cách đã học từ bạn · vuốt bất kỳ để giành lại", 2.6f);
            Shout(_plan?.Shout);
        }

        /// <summary>AI trên máy nghĩ xong chiến thuật giữa trận: bé hô câu mới + đổi cách đánh.</summary>
        private void OnBetterPlan(BattlePlan plan)
        {
            if (this == null || _session == null || _session.IsOver || plan == null) return;
            _plan = plan;
            _session.UsePlan(plan);
            _hud.SetAuto(_session.AutoOn, plan.Tactic);
            Shout(plan.Shout);
            if (_session.AutoOn) _hud.Hint(_pets.Current.Name + " nghĩ ra cách đánh mới!", 1.8f);
        }

        private void Shout(string text)
        {
            if (string.IsNullOrEmpty(text) || _player == null) return;
            FxBurst.Popup(transform, _player.Center + Vector3.up * 0.95f, "\u201C" + text + "\u201D", ShoutColor, 0.17f);
        }

        /// <summary>Hết trận / rời màn: thôi chờ chiến thuật (AI đang nghĩ thì dừng cho đỡ tốn pin).</summary>
        private void EndPlan()
        {
            if (_planEnded) return;
            _planEnded = true;
            _planner?.EndPlan();
        }

        /// <summary>Thú của đối thủ (bên phải, nhìn sang trái): dựng từ DNA + dáng tiến hóa + phụ kiện của họ.</summary>
        private void BuildOpponentPet(RankedMatchView match)
        {
            Transform d = Prim.Group(transform, "Opponent", new Vector3(1.3f, 0f, 0f));
            Transform dBody = Prim.Group(d, "Body");
            dBody.localScale = Vector3.one * Mathf.Clamp(match.OpponentScale, 0.5f, 2f);   // trùm Thám hiểm to hơn
            var host = new GameObject("Pet");
            host.transform.SetParent(dBody, false);
            host.transform.localRotation = Quaternion.Euler(0f, -65f, 0f);   // đối xứng với thú mình (65°)
            IPetAvatar avatar = PetAvatarFactory.Create(host, match.Dna, PetController.UsePlaceholder);
            avatar.SetGrowth(match.Look);
            AccessoryView.Attach(avatar, match.Accessory);
            _dummy = d.gameObject.AddComponent<FighterRig>();
            _dummy.Init(dBody, -1f, avatar);
        }

        /// <summary>
        /// Ô chiêu (cắn, húc, chiêu hệ, Tuyệt chiêu, đỡ). Từ Phase 15.3 trận thật không hiện nữa; giữ để màn đấu mới (Phase 16) dùng lại
        /// ở chỗ khác (vd sổ chiêu).
        /// </summary>
        internal static List<SkillChip> SkillChips(BattleKit kit)
        {
            bool elementless = kit.Element == BattleElement.None;
            return new List<SkillChip>
            {
                new SkillChip { Glyph = "←→", Name = "Cắn" },
                new SkillChip { Glyph = "↑", Name = "Húc" },
                new SkillChip
                {
                    Glyph = "V", Name = kit.HasSpecial ? ElementSkills.Special(kit.Element, kit.SpecialLevel).Name : "Chiêu hệ",
                    Locked = !kit.HasSpecial, Unlock = "mở khi lên Child",
                },
                new SkillChip
                {
                    Glyph = "Z", Name = kit.HasUltimate ? ElementSkills.Ultimate(kit.Element, kit.UltimateLevel).Name : "Tuyệt chiêu",
                    Locked = !kit.HasUltimate, Unlock = "mở khi lên Adult",
                },
                new SkillChip { Glyph = "↓", Name = elementless || kit.ElementGuard ? ElementSkills.Guard(kit.Element, kit.ElementGuard).Name : "Đỡ (thủ hệ: Teen)" },
            };
        }

        /// <summary>Sân đấu theo vùng (dựng ở ArenaBuilder, màn Săn quái dùng chung).</summary>
        private void BuildArena(int theme) => ArenaBuilder.Build(transform, theme);

        private void OnButton()
        {
            if (_session.IsOver) return;
            _session.Quit(_notes);   // huấn luyện: xong buổi; đấu: bỏ cuộc (thua)
        }

        private void Update()
        {
            if (_session == null) return;
            // xóa TRƯỚC khi đọc nét vuốt: sự kiện của chính nét vừa vuốt (ra đòn / đỡ / vuốt sai) phải được vẽ ngay frame này
            _events.Clear();
            _notes.Clear();
            UpdateJuice();
            ReadSwipes();
            _session.Advance(Time.deltaTime, _events, _notes);
            foreach (BattleEvent e in _events) Show(e);
            foreach (SessionNote n in _notes) Show(n);

            BattleSimulation sim = _session.Sim;
            BattleConfig cfg = sim.Config;
            Fighter me = sim.Fighters[BattleSession.PlayerSide], foe = sim.Fighters[BattleSession.BotSide];
            _hud.SetHp(me.HpPercent, foe.HpPercent);
            _hud.SetTime(sim.TimeLeft / cfg.DurationSeconds);
            if (cfg.UltimateNeedsRage)
            {
                _hud.SetRage(me.Rage / cfg.RageMax, foe.Rage / cfg.RageMax);
                bool myUlt = sim.UltimateReady(BattleSession.PlayerSide) && sim.IsUnlocked(BattleSession.PlayerSide, MoveKind.Ultimate);
                _player.SetRageAura(myUlt);
                _dummy.SetRageAura(sim.UltimateReady(BattleSession.BotSide) && sim.IsUnlocked(BattleSession.BotSide, MoveKind.Ultimate));
                _hud.SetUltimateReady(myUlt);
            }
            _glow.TimeScale = _skillFx.TimeScale = _session.TimeScale;
            _hud.SetReady(1f - Mathf.Clamp01(sim.AttackReadyIn(BattleSession.PlayerSide) / Mathf.Max(0.01f, cfg.CooldownSeconds)));
            _player.Speed = _dummy.Speed = _session.TimeScale;
            if (_session.Mode == BattleMode.Training)
                _hud.SetLesson(_session.Lesson, _session.LessonProgress, _pets.Config.Evolution.PracticeToLearn, _session.SlowMo);
            if (_session.SlowMo) _hud.Hint("Hình nộm sắp đánh — vuốt XUỐNG để đỡ!", 0.3f);
            if (_session.WaitingForServer) _hud.Hint("Chờ đối thủ vào trận...", 0.3f);   // PvP qua máy chủ: đối thủ chưa vào màn đấu
            if (_autoShown && !_session.AutoOn)   // bạn vuốt giữa lúc bé tự đánh: bạn giành lại quyền điều khiển
            {
                _autoShown = false;
                _hud.SetAuto(false, null);
                if (!_session.IsOver) _hud.Hint("Bạn điều khiển lại rồi", 1.4f);
            }
            _player.Avatar?.LookAt(_dummy.Center);
            _player.Avatar?.SetMoveSpeed(0f);
            _dummy.Avatar?.LookAt(_player.Center);   // PvP: thú đối thủ cũng nhìn sang mình
            _dummy.Avatar?.SetMoveSpeed(0f);

            if (_session.IsOver && _endT < 0f)
            {
                _endT = 0f;
                EndPlan();
            }
            if (_endT >= 0f && !_hud.ResultShown)
            {
                _endT += Time.deltaTime;
                if (_endT > 1.3f) ShowResult();
            }
        }

        /// <summary>Gom điểm chạm thành nét vuốt; nhấc tay thì nhận dạng rồi gửi vào trận.</summary>
        private void ReadSwipes()
        {
            if (_session.IsOver) return;
            PointerSample s = _input.Read();
            switch (s.Phase)
            {
                case PointerPhase.Began:
                    _stroking = !_hud.IsOverButton(s.Position);
                    _stroke.Clear();
                    if (_stroking) _stroke.Add(new SwipePoint(s.Position.x, s.Position.y, s.Time));
                    break;
                case PointerPhase.Moved:
                    if (!_stroking) break;
                    _stroke.Add(new SwipePoint(s.Position.x, s.Position.y, s.Time));
                    _hud.TrailAt(s.Position);
                    break;
                case PointerPhase.Ended:
                    if (!_stroking) break;
                    _stroking = false;
                    _stroke.Add(new SwipePoint(s.Position.x, s.Position.y, s.Time));
                    if (StrokeLength() < 25f * _dpi) break;   // chạm nhẹ: không tính là vuốt sai
                    OnStroke(_recognizer.Recognize(_stroke));
                    break;
            }
        }

        /// <summary>
        /// 1 nét vuốt xong: quá ngắn / quá chậm thì chỉ nhắc (không phạt); còn lại gửi vào trận.
        /// Vết vuốt đổi màu ngay: vàng = nhận chiêu, đỏ = vuốt sai, xám = không tính / đang bận.
        /// </summary>
        private void OnStroke(SwipeResult r)
        {
            if (!r.IsValid && r.Fail != SwipeFail.Unclear && _session.Mode != BattleMode.Training)
            {
                _hud.TintTrail(StrokeTint.Ignored);
                _hud.Hint(r.Fail == SwipeFail.TooShort ? "Vuốt dài hơn chút nhé" : "Vuốt nhanh, dứt khoát hơn nhé", 1.2f);
                return;
            }
            _lastFail = r.Reason;
            bool ok = _session.PlayerSwipe(r, _events, _notes);
            _hud.TintTrail(!r.IsValid ? StrokeTint.Wrong : ok ? StrokeTint.Ok : StrokeTint.Ignored);
            if (ok && r.IsValid && _session.Networked) _player.Anticipate();   // qua máy chủ: nhún ngay trong lúc chờ máy chủ chốt
        }

        private float StrokeLength()
        {
            float len = 0f;
            for (int i = 1; i < _stroke.Count; i++)
                len += Mathf.Sqrt((_stroke[i].X - _stroke[i - 1].X) * (_stroke[i].X - _stroke[i - 1].X) +
                                  (_stroke[i].Y - _stroke[i - 1].Y) * (_stroke[i].Y - _stroke[i - 1].Y));
            return len;
        }

        private FighterRig Rig(int side) => side == BattleSession.PlayerSide ? _player : _dummy;

        /// <summary>Khựng hình (gần như dừng) bấy nhiêu giây thật — cảm giác đòn có lực.</summary>
        private void HitStop(float seconds) => _stopLeft = Mathf.Max(_stopLeft, seconds);

        private void SlowMo(float seconds) => _slowLeft = Mathf.Max(_slowLeft, seconds);

        private void Shake(float amount) => _shake = Mathf.Max(_shake, amount);

        /// <summary>Chạy bằng giờ thật nên vẫn chạy trong lúc khựng hình. Trận + hoạt cảnh chạy theo Time.timeScale.</summary>
        private void UpdateJuice()
        {
            float dt = Time.unscaledDeltaTime;
            if (_stopLeft > 0f)
            {
                _stopLeft -= dt;
                Time.timeScale = 0.03f;
            }
            else if (_slowLeft > 0f)
            {
                _slowLeft -= dt;
                Time.timeScale = 0.3f;
            }
            else Time.timeScale = 1f;
            if (_cam == null) return;
            _fovHold = Mathf.Max(0f, _fovHold - dt);   // Tuyệt chiêu: ống kính khép lại trong lúc tụ lực rồi mở ra khi nổ
            _fovK = Mathf.MoveTowards(_fovK, _fovHold > 0f ? 1f : 0f, dt * (_fovHold > 0f ? 2.2f : 3.5f));
            _cam.fieldOfView = Mathf.Lerp(BaseFov, BaseFov - 4.5f, Smooth01(_fovK));
            _shake = Mathf.MoveTowards(_shake, 0f, dt * 0.5f);
            Vector3 offset = _shake > 0f ? new Vector3(UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(-1f, 1f), 0f) * _shake
                                         : Vector3.zero;
            _cam.transform.position = _camBase + _cam.transform.rotation * offset;
        }

        private static readonly Color Gold = new Color(1f, 0.85f, 0.3f);
        private static readonly Color GuardBlue = new Color(0.55f, 0.8f, 1f);
        private static readonly Color HealGreen = new Color(0.45f, 1f, 0.55f);
        private static readonly Color WaterBlue = new Color(0.45f, 0.75f, 1f);
        private static readonly Color SteelGrey = new Color(0.78f, 0.84f, 0.92f);
        private static readonly Color ShadowPurple = new Color(0.72f, 0.5f, 1f);

        private static float Smooth01(float t) => t * t * (3f - 2f * t);

        private static Color ComboColor(int n) =>
            n >= 5 ? new Color(1f, 0.35f, 0.25f) : n == 4 ? new Color(1f, 0.55f, 0.2f) : n == 3 ? Gold : new Color(1f, 0.95f, 0.7f);

        private void Show(BattleEvent e)
        {
            FighterRig self = Rig(e.Side), other = Rig(1 - e.Side);
            bool mine = e.Side == BattleSession.PlayerSide;
            switch (e.Kind)
            {
                case BattleEventKind.AttackStarted:   // thấy chuyển động ngay lúc vuốt xong
                {
                    SkillSpec spec = _session.Sim.SpecOf(e.Side, e.Move);
                    bool special = e.Move == MoveKind.Special || e.Move == MoveKind.Special2 || e.Move == MoveKind.Special3;
                    float windup = spec != null ? spec.Windup : _session.Sim.Config.WindupSeconds[Mathf.Min((int)e.Move, 3)];
                    if (_session.Sim.Fighters[e.Side].SlowLeft > 0f) windup *= BattleSimulation.SlowFactor;   // bị làm chậm: lấy đà lâu hơn
                    _skillFx.Started(e.Side, e.Move, windup, out AttackStyle style, out float hold, out float release);
                    self.Attack(e.Move, windup, style, hold, release);
                    if (mine) _hud.FlashSkill((int)e.Move);
                    Sfx.PlayVaried(e.Move == MoveKind.Quick ? SoundId.WhooshQuick : e.Move == MoveKind.Heavy || e.Move == MoveKind.Dive ? SoundId.WhooshHeavy
                                 : special ? SoundId.WhooshSpecial : SoundId.UltCharge, mine ? 0.55f : 0.4f, 0.06f);
                    if (special)   // tên chiêu theo hệ: "Cầu lửa!", "Lốc lửa!", "Phun lửa!"...
                        FxBurst.Popup(transform, self.Center + Vector3.up * 0.75f, (spec != null ? spec.Name : "Chiêu riêng") + "!",
                                      new Color(0.75f, 0.9f, 1f), 0.2f);
                    else if (e.Move == MoveKind.Ultimate)   // Tuyệt chiêu: chữ to, tối màn, khép ống kính, chậm lại 1 nhịp
                    {
                        _hud.Big((mine ? "" : "Đối thủ: ") + (spec != null ? spec.Name.ToUpperInvariant() : "TUYỆT CHIÊU") + "!", 1f);
                        _hud.Dim(windup + 0.2f);
                        _fovHold = windup;
                        SlowMo(0.3f);
                        Shake(0.04f);
                    }
                    break;
                }
                case BattleEventKind.Hit when e.Index > 0:   // đòn sau của chiêu nhiều đòn (phun lửa, phân thân...): nhẹ tay, không khựng / rung lại
                    other.Flinch(0.35f);
                    Sfx.PlayVaried(SoundId.HitLight, 0.45f, 0.1f);
                    _skillFx.Contact(e.Side, FxContact.Hit, e.Index, e.Crit);
                    if (e.Crit) FxBurst.Popup(transform, other.Center + Vector3.up * 0.6f, "Chí mạng!", new Color(1f, 0.8f, 0.2f), 0.14f);
                    break;
                case BattleEventKind.Hit:
                    self.Strike(e.Move != MoveKind.Quick);
                    Sfx.PlayVaried(e.Crit || e.Move == MoveKind.Ultimate ? SoundId.HitCrit : e.Move == MoveKind.Quick ? SoundId.HitLight : SoundId.HitHeavy,
                                   e.Move == MoveKind.Quick ? 0.65f : 0.85f, 0.08f);
                    if (e.Combo >= 2)
                        Sfx.Play(e.Combo == 2 ? SoundId.Combo2 : e.Combo == 3 ? SoundId.Combo3 : e.Combo == 4 ? SoundId.Combo4 : SoundId.Combo5, 0.4f);
                    other.Flinch(e.Move == MoveKind.Quick ? 0.5f : e.Move == MoveKind.Ultimate ? 1.5f : 1f);
                    HitStop(e.Crit || e.Move == MoveKind.Ultimate ? 0.1f : e.Move == MoveKind.Quick ? 0.035f : 0.07f);
                    if (e.Crit || e.Move == MoveKind.Ultimate) Shake(e.Move == MoveKind.Ultimate ? 0.14f : 0.07f);
                    _skillFx.Contact(e.Side, FxContact.Hit, e.Index, e.Crit);
                    _fovHold = 0f;
                    if (e.Crit) FxBurst.Popup(transform, other.Center + Vector3.up * 0.6f, "Chí mạng!", new Color(1f, 0.8f, 0.2f));
                    if (e.Combo >= 2)
                    {
                        _hud.Combo(e.Side, e.Combo);
                        FxBurst.Popup(transform, other.Center + Vector3.up * 0.4f, "x" + e.Combo, ComboColor(e.Combo),
                                      0.16f + 0.02f * Mathf.Min(e.Combo, 5));
                    }
                    break;
                case BattleEventKind.Blocked:
                    self.Strike(false);
                    Sfx.PlayVaried(SoundId.Block, 0.6f);
                    _skillFx.Contact(e.Side, FxContact.Blocked, e.Index, false);
                    _fovHold = 0f;
                    if (e.Index == 0) FxBurst.Popup(transform, other.Center + Vector3.up * 0.6f, "Đỡ!", GuardBlue, 0.18f);
                    break;
                case BattleEventKind.Countered:
                    self.Strike(true);
                    Sfx.Play(SoundId.Counter, 0.75f);
                    _skillFx.Contact(1 - e.Side, FxContact.Parried, 0, false);
                    _fovHold = 0f;
                    other.CancelAttack();   // đòn đâm vào thế đỡ: thôi lao, bị hất lùi
                    other.Flinch(1.3f);
                    other.Dizzy();
                    FxBurst.Popup(transform, self.Center + Vector3.up * 0.7f, "Phản đòn!", Gold, 0.3f);
                    if (e.Combo >= 2) _hud.Combo(e.Side, e.Combo);
                    HitStop(0.12f);
                    Shake(0.09f);
                    break;
                case BattleEventKind.Interrupted:
                    self.CancelAttack();
                    _skillFx.Cancel(e.Side);
                    Sfx.PlayVaried(SoundId.Wrong, 0.35f);
                    self.Dizzy();
                    FxBurst.Popup(transform, self.Center + Vector3.up * 0.7f, "Bị cắt đòn!", new Color(1f, 0.6f, 0.5f), 0.18f);
                    break;
                case BattleEventKind.WrongSwipe:
                    self.Dizzy();
                    Sfx.Play(SoundId.Wrong, mine ? 0.5f : 0.3f);
                    FxBurst.Popup(transform, self.Center + Vector3.up * 0.7f, "Vuốt sai!", new Color(1f, 0.45f, 0.4f));
                    if (mine)
                        _hud.Hint("Vuốt sai" + (string.IsNullOrEmpty(_lastFail) ? "" : " (" + _lastFail + ")") +
                                  " — hở 0,5 giây. Vuốt thẳng, hoặc V / Z rõ góc", 1.8f);
                    break;
                case BattleEventKind.Guard:
                    self.Guard();
                    _skillFx.Guarded(e.Side);
                    if (mine) _hud.FlashSkill(4);
                    Sfx.PlayVaried(SoundId.Guard, 0.45f);
                    break;
                case BattleEventKind.KO:
                    other.Knockout();
                    _skillFx.Knockout(1 - e.Side);
                    Sfx.Play(SoundId.KO, 0.85f);
                    self.Cheer();
                    HitStop(0.15f);
                    SlowMo(1f);   // hạ gục: chậm lại 1 giây cho thấy rõ
                    Shake(0.15f);
                    break;
                case BattleEventKind.RageFull:
                    if (!_session.Sim.IsUnlocked(e.Side, MoveKind.Ultimate)) break;   // chưa lên Adult: Nộ chưa dùng được, không báo
                    _glow.Burst(self.Center, new Color(3.2f, 1.5f, 0.35f), 14, 2f, 0.12f, 0.5f, new Color(1.8f, 0.5f, 0.1f), -1f, 2f);
                    _glow.Ring(self.Center, new Color(3.2f, 1.5f, 0.35f), 0.4f, 1.6f, 0.35f);
                    if (mine) Sfx.Play(SoundId.RageFull, 0.5f);
                    if (mine) _hud.Hint("Nộ đầy! Vuốt Z để ra " + _session.Sim.SpecOf(e.Side, MoveKind.Ultimate).Name, 2f);
                    break;
                case BattleEventKind.Locked:   // vuốt chiêu bé chưa lớn tới: không phạt, chỉ nhắc
                    if (!mine) break;
                    Sfx.Play(SoundId.Wrong, 0.3f, 1.3f);
                    _hud.Hint(e.Move == MoveKind.Ultimate ? "Tuyệt chiêu (Z) mở khi bé lên Adult — chăm bé lớn nhé!"
                                                          : "Chiêu hệ (V) mở khi bé lên Child — chăm bé lớn nhé!", 2f);
                    break;
                case BattleEventKind.Burn:   // đang cháy: lửa bùng lên mỗi 0,5 giây (lửa liếm quanh người vẽ liên tục ở SkillFx)
                    _skillFx.BurnTick(e.Side);
                    break;
                case BattleEventKind.Healed:
                    _skillFx.Healed(e.Side);
                    FxBurst.Popup(transform, self.Center + Vector3.up * 0.85f, "+" + Mathf.Max(1, Mathf.RoundToInt(e.Damage)), HealGreen, 0.16f);
                    break;
                case BattleEventKind.Stunned:
                    self.CancelAttack();
                    self.Dizzy();
                    _skillFx.Stunned(e.Side);
                    FxBurst.Popup(transform, self.Center + Vector3.up * 0.9f, "Choáng!", Gold, 0.2f);
                    break;
                case BattleEventKind.Slowed:
                    FxBurst.Popup(transform, self.Center + Vector3.up * 0.9f, "Bị chậm!", WaterBlue, 0.16f);
                    break;
                case BattleEventKind.Armored:
                    _skillFx.Armored(e.Side);
                    FxBurst.Popup(transform, self.Center + Vector3.up * 0.9f, "Giáp thép!", SteelGrey, 0.16f);
                    break;
                case BattleEventKind.Evaded:
                    _skillFx.Evaded(e.Side);
                    FxBurst.Popup(transform, self.Center + Vector3.up * 0.95f, "Né!", ShadowPurple, 0.2f);
                    break;
                case BattleEventKind.Reflected:
                    _skillFx.Reflected(e.Side);
                    FxBurst.Popup(transform, other.Center + Vector3.up * 0.8f, "Dội lại!", Gold, 0.16f);
                    break;
                case BattleEventKind.RageDrained:
                    _skillFx.Drained(e.Side);
                    FxBurst.Popup(transform, self.Center + Vector3.up * 0.9f, "Mất Nộ!", ShadowPurple, 0.18f);
                    if (mine) _hud.FlashRage(BattleSession.PlayerSide);
                    break;
                // Phase 16 (màn ngang cũ chỉ hiện chữ; màn dọc 3D ở 16.2 có hoạt cảnh nhảy / né thật)
                case BattleEventKind.Jumped:
                    FxBurst.Popup(transform, self.Center + Vector3.up * 0.8f, "Nhảy!", new Color(0.8f, 0.95f, 1f), 0.16f);
                    break;
                case BattleEventKind.Dodged:
                    FxBurst.Popup(transform, self.Center + Vector3.up * 0.8f, "Né!", new Color(0.8f, 0.95f, 1f), 0.16f);
                    break;
                case BattleEventKind.Missed:
                    _skillFx.Cancel(e.Side);
                    FxBurst.Popup(transform, other.Center + Vector3.up * 0.7f, "Trượt!", new Color(0.85f, 0.85f, 0.85f), 0.18f);
                    break;
                case BattleEventKind.PerfectDodge:
                    Sfx.Play(SoundId.Counter, 0.5f, 1.2f);
                    FxBurst.Popup(transform, self.Center + Vector3.up * 0.95f, "Né đẹp!", Gold, 0.24f);
                    break;
                case BattleEventKind.GuardBroken:
                    Shake(0.06f);
                    FxBurst.Popup(transform, other.Center + Vector3.up * 0.8f, "Phá thế đỡ!", new Color(1f, 0.55f, 0.35f), 0.2f);
                    break;
                case BattleEventKind.Named:
                    _hud.Big((mine ? "" : "Đối thủ: ") + ElementSkills.SignatureName(e.Signature).ToUpperInvariant() + "!", 0.8f);
                    break;
                case BattleEventKind.RageLow:
                    if (!mine) break;
                    Sfx.Play(SoundId.Wrong, 0.3f, 1.3f);
                    _hud.FlashRage(BattleSession.PlayerSide);
                    _hud.Hint("Nộ chưa đầy — đánh trúng, đỡ, phản đòn để tích Nộ", 1.6f);
                    break;
            }
        }

        private void Show(SessionNote n)
        {
            switch (n.Kind)
            {
                case SessionNoteKind.Practiced:
                    FxBurst.Spark(transform, _player.Center + Vector3.up * 0.5f, new Color(1f, 0.9f, 0.5f), 5, 1.2f);
                    break;
                case SessionNoteKind.Learned:
                    _hud.Big("Thuộc chiêu " + BattleHud.SkillNames[n.Skill] + "!", 2.2f);
                    _playerFx.Evolve(false);   // quầng sáng + tiếng chuông
                    if (n.Skill == 3) _hud.Hint("Đấu thật: thanh Nộ đầy mới ra được Tuyệt chiêu", 3f);
                    break;
                case SessionNoteKind.AllLearned:
                    _hud.Hint("Đã thuộc cả 4 chiêu!", 3f);
                    break;
                case SessionNoteKind.Retry:
                    _hud.Hint("Vuốt lại nhé" + (string.IsNullOrEmpty(n.Text) ? "" : " (" + n.Text + ")"), 1.2f);
                    break;
                case SessionNoteKind.GuardHint:
                    _hud.Hint("Hình nộm sắp đánh — vuốt XUỐNG để đỡ!", 1.5f);
                    break;
            }
        }

        private void ShowResult()
        {
            BattleResult r = _session.Result;
            Sfx.Music(MusicId.None);   // tắt nhạc trận, phát nhạc thắng / thua
            Sfx.Play(_session.Mode == BattleMode.Training || r.PlayerWon ? SoundId.Win : SoundId.Lose, 0.7f);
            string title = _session.Mode == BattleMode.Training ? "Xong buổi tập"
                         : r.PlayerWon ? "Thắng!" : r.Outcome == BattleOutcome.Draw ? "Hòa" : "Thua";
            var lines = new List<string>();
            if (r.Learned.Count > 0)
            {
                var names = new List<string>();
                foreach (int k in r.Learned) names.Add(BattleHud.SkillNames[k]);
                lines.Add("Thuộc chiêu: " + string.Join(", ", names));
            }
            if (r.Gained.Strength > 0.01f) lines.Add("+" + r.Gained.Strength.ToString("0.#") + " Sức mạnh");
            if (r.Gained.Speed > 0.01f) lines.Add("+" + r.Gained.Speed.ToString("0.#") + " Tốc độ");
            if (r.Coins > 0) lines.Add("+" + r.Coins + " Coin" + (r.Auto ? " (bé tự đánh: một nửa)" : ""));
            else if (r.Auto) lines.Add(_pets.Current.Name + " tự đánh trận này");
            if (!r.Auto && _session.Learned > 0) lines.Add(_pets.Current.Name + " xem bạn đánh và học thêm " + _session.Learned + " nước đi");
            if (_match?.OnResult != null) lines.AddRange(_match.OnResult(r));   // PvP: Elo / bậc / Coin do App tính
            if (lines.Count == 0) lines.Add("Hôm nay tập đủ rồi, mai tập tiếp nhé");
            Action again = _match?.Again;
            if (again != null && !string.IsNullOrEmpty(_match.AgainLabel))   // Thám hiểm: "Đánh lại" = rời màn đấu rồi vào lại
                _hud.ShowResult(title, string.Join("\n", lines), Exit, _match.AgainLabel, () =>
                {
                    Exit();
                    again();
                });
            else _hud.ShowResult(title, string.Join("\n", lines), Exit);
        }

        private void OnDestroy()
        {
            Time.timeScale = 1f;   // rời màn đấu bằng đường nào cũng trả tốc độ game về bình thường
            EndPlan();
        }

        private void Exit()
        {
            Time.timeScale = 1f;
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
