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
    /// <summary>Dữ liệu App điền cho 1 lần đi săn: màn nào + chữ trên thẻ kết quả + các nút sau trận.</summary>
    public sealed class HuntOptions
    {
        public int Stage;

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
    /// (Baby tự lao tới cắn, từ Child tự bắn đạn hệ). 3 nút chiêu theo hệ mở dần theo tiến hóa: chiêu hệ (Child), thủ hệ (Teen),
    /// Tuyệt chiêu (Adult, cần đầy Nộ). Luật ở HuntSession / HuntSimulation (C# thuần); đây chỉ đọc chạm, chạy hoạt cảnh + tiếng
    /// theo sự kiện, camera nhìn chéo từ trên đi theo bé.
    /// </summary>
    public sealed class HuntScene : MonoBehaviour
    {
        private static readonly Vector3 ArenaPos = new Vector3(300f, 0f, 0f);   // xa vườn, camera không thấy vườn

        private HuntSession _session;
        private HuntOptions _opt;
        private PetService _pets;
        private ILog _log;
        private Action _onExit;
        private Camera _cam;
        private Vector3 _camPos, _camFollow;
        private Quaternion _camRot;
        private float _camFov, _shake, _slow, _endT = -1f, _introT = 5f;
        private HuntHud _hud;
        private HunterView _hunter;
        private GlowFx _glow;
        private HuntFx _fx;
        private IPointerInput _input;
        private HuntStick _stick;
        private bool _stickOn, _resultShown, _movedOnce;
        private readonly Dictionary<int, MonsterView> _monsters = new Dictionary<int, MonsterView>();
        private readonly List<HuntEvent> _events = new List<HuntEvent>();
        private readonly List<int> _drop = new List<int>();
        private readonly HashSet<int> _alive = new HashSet<int>();

        public static HuntScene Enter(ServiceLocator s, HuntOptions options, Action onExit)
        {
            if (options == null) throw new ArgumentNullException(nameof(options));
            var scene = new GameObject("PawFit_Hunt").AddComponent<HuntScene>();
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
            _session = adv.StartHunt(o.Stage, (ulong)DateTime.UtcNow.Ticks);
            _session.Events = s.TryGet(out EventBus bus) ? bus : null;   // hết trận báo BattleEnded (nhiệm vụ ngày)
            transform.position = ArenaPos;
            ArenaBuilder.BuildClearing(transform, _session.Plan.Region, _session.Sim.Config.ArenaRadius);
            _hunter = HunterView.Create(transform, _pets, s.Get<EvolutionService>());
            _hunter.Snap(_session.Sim.Hunter);
            _glow = GlowFx.Create(transform);
            _fx = HuntFx.Create(transform, _glow, _session, _hunter, id => _monsters.TryGetValue(id, out MonsterView v) ? v : null);
            _fx.Shake = Shake;
            _cam = Camera.main;
            if (_cam != null)
            {
                _camPos = _cam.transform.position;
                _camRot = _cam.transform.rotation;
                _camFov = _cam.fieldOfView;
                _cam.fieldOfView = 50f;
            }
            _hud = HuntHud.Create(transform, _pets.Current.Name, OnQuit, () => Press(0), () => Press(1), () => Press(2));
            _hud.SetElement(_session.Sim.Kit.Element);
            if (s.TryGet(out SettingsService howSettings) && !howSettings.HasSeenHowTo("hunt"))   // lần đầu đi săn: thẻ cách chơi
            {
                howSettings.MarkHowToSeen("hunt");
                _hud.ShowHowTo("Săn quái", BattleUi.HuntRows());
            }
            _input = new LegacyPointerInput();
            float dpi = Screen.dpi > 0 ? Mathf.Max(1f, Screen.dpi / 160f) : 1f;
            _stick = new HuntStick(dpi);
            _hud.Big(o.Code + " · " + o.Title, 2f);
            _hud.Hint("Kéo để chạy né vùng đỏ · thả tay là bé tự đánh", 5f);
            UpdateHud();
            Sfx.Music(MusicId.Battle, 0.36f);
            Sfx.Play(SoundId.Fight, 0.5f);
            _log.Info("[PawFit] Đi săn: " + o.Code + " " + o.Title + " · " + _session.Plan.TotalMonsters + " quái · " +
                      HuntSkills.Describe(_session.Sim.Kit));
        }

        private void OnQuit()
        {
            if (_session.Finished) return;
            _session.Quit();
        }

        /// <summary>Bấm nút chiêu: chưa mở thì nhắc mở khi lớn tới đâu (Sim cũng báo Locked).</summary>
        private void Press(int slot)
        {
            if (_session.Finished) return;
            bool ok = slot == 0 ? _session.Skill() : slot == 1 ? _session.Defend() : _session.Ultimate();
            if (!ok && slot == 2 && _session.Sim.UltimateDef != null && !_session.Sim.RageFull)
                _hud.Hint("Nộ chưa đầy — đánh trúng, né sát vùng đỏ, hạ quái để tích Nộ", 1.8f);
        }

        // ------------------------------------------------------------------ mỗi frame

        private void Update()
        {
            if (_session == null || _hud.HowToOpen) return;   // đang đọc thẻ cách chơi: chờ
            float dt = Time.deltaTime;
            if (_slow > 0f)   // Tuyệt chiêu: chậm lại 1 nhịp cho đã mắt
            {
                _slow -= dt;
                dt *= 0.4f;
            }
            ReadInput();
            _session.Move(_stick.X, _stick.Y);
            _session.Update(dt);
            _events.Clear();
            _session.TakeEvents(_events);
            foreach (HuntEvent e in _events)
            {
                OnEvent(e);
                _fx.OnEvent(e);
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

        /// <summary>Chạm ngoài các nút = cần điều khiển nổi (gốc ở chỗ chạm), nhấc tay = đứng yên.</summary>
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
            if (!_movedOnce && (_stick.X != 0f || _stick.Y != 0f)) _movedOnce = true;
        }

        // ------------------------------------------------------------------ sự kiện -> tiếng + HUD (hình ở HuntFx)

        private void OnEvent(HuntEvent e)
        {
            HuntSimulation sim = _session.Sim;
            MonsterView mv = e.Monster >= 0 && _monsters.TryGetValue(e.Monster, out MonsterView found) ? found : null;
            Vector3 at = mv != null ? mv.Center : ArenaPos + new Vector3(e.X, 0.6f, e.Y);
            switch (e.Kind)
            {
                case HuntEventKind.WaveStart:
                    bool bossWave = _session.Plan.Boss && e.Value == sim.WaveCount - 1;
                    _hud.Big(bossWave ? "TRÙM XUẤT HIỆN!" : "Đợt " + (e.Value + 1) + "/" + sim.WaveCount, 1.4f);
                    Sfx.Play(bossWave ? SoundId.RageFull : SoundId.Chime, bossWave ? 0.45f : 0.3f, bossWave ? 0.8f : 1f);
                    break;
                case HuntEventKind.Spawn:
                    EnsureView(sim.Find(e.Monster));
                    break;
                case HuntEventKind.Telegraph:
                    if (mv != null && mv.Monster.Def.Boss) Sfx.Play(SoundId.WhooshHeavy, 0.35f, 0.7f);   // trùm lấy đà: tiếng gầm trầm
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
                    var look = (HuntLook)e.Value;
                    Sfx.PlayVaried(e.Crit ? SoundId.HitCrit : look == HuntLook.Bite ? SoundId.HitLight : SoundId.HitHeavy, look == HuntLook.Bolt ? 0.3f : 0.55f, 0.08f);
                    FxBurst.Popup(transform, at + Vector3.up * 0.4f, Mathf.Max(1, Mathf.RoundToInt(e.Amount)).ToString(),
                                  e.Crit ? new Color(1f, 0.85f, 0.3f) : Color.white, e.Crit ? 0.24f : 0.17f);
                    if (e.Crit) Shake(0.04f);
                    break;
                }
                case HuntEventKind.Kill:
                    Sfx.PlayVaried(SoundId.Pop, 0.5f, 0.1f);
                    break;
                case HuntEventKind.Interrupted:
                    FxBurst.Popup(transform, at + Vector3.up * 0.4f, "Cắt đòn!", new Color(0.7f, 0.9f, 1f), 0.16f);
                    break;
                case HuntEventKind.Drop:   // quái rơi hạt giống cho vườn rau (Phase 10.3): túi hạt bật lên rồi bay vào bé
                {
                    Vector3 seedAt = ArenaPos + new Vector3(e.X, 0.3f, e.Y);
                    SeedPickup.Spawn(transform, seedAt, () => _hunter.Center);
                    FxBurst.Popup(transform, seedAt + Vector3.up * 0.55f, "+" + Mathf.RoundToInt(e.Amount) + " hạt " + CropNames.Of((CropKind)e.Value),
                                  new Color(0.75f, 1f, 0.55f), 0.18f);
                    Sfx.Play(SoundId.CoinGain, 0.35f, 1.2f);
                    break;
                }
                case HuntEventKind.PetHurt:
                    _hunter.OnHurt();
                    Sfx.PlayVaried(SoundId.HitHeavy, 0.6f, 0.05f);
                    FxBurst.Popup(transform, _hunter.Center + Vector3.up * 0.5f, "-" + Mathf.RoundToInt(e.Amount), new Color(1f, 0.4f, 0.35f), 0.2f);
                    Shake(0.06f);
                    if (!_movedOnce) _hud.Hint("Thấy vùng đỏ dưới chân thì kéo để chạy ra!", 2.5f);
                    break;
                case HuntEventKind.Dodged:
                    Sfx.PlayVaried(SoundId.Swish, 0.35f, 0.1f);
                    FxBurst.Popup(transform, _hunter.Center + Vector3.up * 0.5f, "NÉ!", new Color(0.6f, 0.95f, 1f), 0.18f);
                    break;
                case HuntEventKind.Shielded:
                    Sfx.PlayVaried(SoundId.Block, 0.45f, 0.08f);
                    break;
                case HuntEventKind.Healed:
                    FxBurst.Popup(transform, _hunter.Center + Vector3.up * 0.6f, "+" + Mathf.Max(1, Mathf.RoundToInt(e.Amount)), new Color(0.45f, 1f, 0.55f), 0.18f);
                    break;
                case HuntEventKind.Bite:
                    _hunter.OnBite();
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
                    _hud.Big(sim.UltimateDef != null ? sim.UltimateDef.Name.ToUpperInvariant() + "!" : "TUYỆT CHIÊU!", 1.2f);
                    Sfx.Play(SoundId.UltCharge, 0.55f);
                    PlayCast((HuntLook)e.Value);
                    _slow = 0.35f;
                    Shake(0.08f);
                    break;
                case HuntEventKind.Locked:
                    _hud.Hint(e.Value == 0 ? "Chiêu hệ mở khi bé lên Child — chăm bé lớn nhé!"
                            : e.Value == 1 ? "Thủ hệ mở khi bé lên Teen — chăm bé lớn nhé!"
                            : "Tuyệt chiêu mở khi bé lên Adult — chăm bé lớn nhé!", 2f);
                    Sfx.Play(SoundId.Wrong, 0.3f, 1.3f);
                    break;
                case HuntEventKind.Summon:
                    HuntMonster boss = sim.Find(e.Monster);
                    if (boss != null) _hud.Hint(boss.Def.Name + " gọi thêm quái!", 1.6f);
                    Sfx.Play(SoundId.Boing, 0.4f, 0.8f);
                    break;
                case HuntEventKind.Enrage:
                    HuntMonster angry = sim.Find(e.Monster);
                    if (angry != null) _hud.Big(angry.Def.Name + " nổi giận!", 1.4f);
                    Sfx.Play(SoundId.RageFull, 0.45f, 0.75f);
                    break;
                case HuntEventKind.RageFull:
                    if (sim.UltimateDef != null) _hud.Hint("Đầy Nộ! Bấm nút " + sim.UltimateDef.Name, 2f);
                    Sfx.Play(SoundId.RageFull, 0.4f);
                    break;
                case HuntEventKind.Won:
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
                    id = SoundId.Splash;
                    break;
                case HuntLook.Ray:
                case HuntLook.Pillar:
                case HuntLook.Judgement:
                    id = SoundId.Zap;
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
            _hunter.Tick(sim.Hunter, dt);
            _alive.Clear();
            foreach (HuntMonster m in sim.Monsters)
            {
                _alive.Add(m.Id);
                EnsureView(m);
            }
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
                if (m.Def.Boss && m.IsAlive) boss = m;
            _hud.SetBoss(boss != null ? boss.Def.Name : null, boss != null ? boss.Hp01 : 0f);
            _hud.SetSkill(0, sim.SkillDef != null ? sim.SkillDef.Name : "Chiêu hệ", sim.SkillDef == null, "mở khi lên Child", sim.SkillCooldown01, sim.SkillReady);
            _hud.SetSkill(1, sim.DefenseDef != null ? sim.DefenseDef.Name : "Thủ hệ", sim.DefenseDef == null, "mở khi lên Teen",
                          h.BuffLeft > 0f ? 1f : sim.DefendCooldown01, sim.DefendReady);
            _hud.SetSkill(2, sim.UltimateDef != null ? sim.UltimateDef.Name : "Tuyệt chiêu", sim.UltimateDef == null, "mở khi lên Adult",
                          sim.UltimateDef != null && !sim.RageFull ? 1f - h.Rage / Mathf.Max(1f, sim.Config.RageMax) : 0f, sim.UltimateReady);
            _hud.SetRage(h.Rage / Mathf.Max(1f, sim.Config.RageMax), sim.RageFull && sim.UltimateDef != null && !_session.Finished);
            if (_introT > 0f && (_introT -= Time.deltaTime) <= 0f && sim.SkillDef != null && !_session.Finished)
                _hud.Hint("Nút " + sim.SkillDef.Name + ": chiêu hệ, có hồi chiêu — dùng khi quái đông", 3f);
        }

        private void Shake(float amount) => _shake = Mathf.Max(_shake, amount);

        /// <summary>Camera nhìn chéo từ trên xuống đi theo bé (giữ phần lớn bãi trong khung), rung khi đòn mạnh.</summary>
        private void LateUpdate()
        {
            if (_cam == null || _session == null) return;
            float dt = Time.deltaTime;
            Hunter h = _session.Sim.Hunter;
            Vector3 want = new Vector3(h.X, 0f, h.Y);
            float limit = _session.Sim.Config.ArenaRadius * 0.45f;   // không trôi quá xa tâm: vẫn thấy quái ở phía bên kia
            if (want.magnitude > limit) want = want.normalized * limit;
            _camFollow = Vector3.Lerp(_camFollow, want, 1f - Mathf.Exp(-dt * 3.5f));
            float aspect = Mathf.Max(0.3f, _cam.aspect);
            float dist = 1f + Mathf.Clamp(0.56f / aspect - 1f, 0f, 0.6f);   // màn càng hẹp thì lùi xa hơn chút
            _shake = Mathf.Max(0f, _shake - dt * 1.8f);
            Vector3 jitter = _shake > 0f ? new Vector3(UnityEngine.Random.Range(-1f, 1f), UnityEngine.Random.Range(-1f, 1f), 0f) * _shake * 0.3f : Vector3.zero;
            Vector3 focus = ArenaPos + _camFollow + new Vector3(0f, 0f, 0.6f);
            Vector3 eye = focus + new Vector3(0f, 14f, -8.8f) * dist + jitter;   // màn dọc: thấy ~8 m bề ngang quanh bé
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
            if (_session.SpeedGained > 0.01f) lines.Add("+" + _session.SpeedGained.ToString("0.#") + " Tốc độ (né sát " + _session.Sim.Dodges + " lần)");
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
