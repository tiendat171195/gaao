using System;
using PawAI.Core;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Pet;
using PawAI.Pet.View;
using UnityEngine;
using UnityEngine.AI;
using NVec2 = System.Numerics.Vector2;

namespace PawAI.Garden.View
{
    /// <summary>
    /// Nối "bộ não" PetBrain + biểu cảm PetExpressionService (C# thuần) với Unity:
    /// đặt đích cho NavMeshAgent, chạy hoạt cảnh của IPetAvatar và hiệu ứng PetMoodFx.
    /// Không chứa luật game — luật nằm ở PetBrain / CareActionService / PetExpressionService.
    /// </summary>
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed partial class PetController : MonoBehaviour
    {
        private static readonly NVec2 NoTarget = new NVec2(float.NaN, float.NaN);

        /// <summary>Ép dùng thú tạm bằng khối (Debug overlay bật / tắt được).</summary>
        public static bool UsePlaceholder { get; set; }

        private PetBrain _brain;
        private CareActionService _care;
        private PetExpressionService _expr;
        private EvolutionService _evo;
        private GardenConfig _cfg;
        private NavMeshAgent _agent;
        private IPetAvatar _avatar;
        private PetMoodFx _fx;
        private Camera _cam;
        private Vector3 _foodPoint, _trainPoint;
        private IDisposable _careSub, _createdSub, _evolvedSub, _dnaSub, _readySub, _growSub;
        private float _growTextFree;
        private int _capToastDay = -1;
        private NVec2 _sentTarget = NoTarget;
        private float _pace, _spinT, _spinSpeed;   // tốc độ đang đi (nhanh dần, chậm dần); tập tính tự xoay bé (HabitSpin)
        private PetActivity _lastActivity = (PetActivity)(-1);
        private AccessoryKind _accessory;
        private bool _dead;

        // ---- tiếng (Phase 8.1): bước chân theo tốc độ, nhai lúc ăn, té nước + sủi bọt lúc tắm, thở lúc ngủ ----
        private float _activityT, _purrT, _strokePath, _strokeAt;
        private Vector3 _strokeLast;
        private PetBodyAudio _steps;

        // ---- vuốt ve + chạm (Phase 8.2) ----
        private bool _stroking;
        private Vector3 _hand;
        private float _heartT, _tapGlow, _lastTapTime = -10f;
        private object _playOwner;
        private Vector3? _benchSeat;
        private Vector3 _benchFront = Vector3.back, _admirePoint;
        private float _benchBack = -0.09f, _benchEdge = 0.39f;   // mặt trước lưng ghế / mép trước mặt ghế tính từ tâm ghế (m)
        private float _admireT;
        private bool _perched;
        private float _benchSide = 1f;   // ngồi ghế: quay dọc theo ghế về bên trái (+1) / phải (-1), chọn ngẫu nhiên mỗi lần lên ghế
        private float _kneadT;           // lên đệm ngủ: nhồi đệm vài giây rồi mới cuộn tròn ngủ
        private bool _kneaded;
        private float _settleFrom, _settleTurn, _bedYaw;   // ngủ trên cỏ: xoay một vòng giẫm cỏ rồi mới nằm (25/12)
        private Vector3 _perchWorld;
        private CapsuleCollider _col;
        private static readonly Vector3 ColCenter = new Vector3(0f, 0.5f, 0.1f);
        private int _tapCount;

        // ---- tắm hồ thật (Phase 21.5): PondBathView cầm thân bé lúc ở dưới nước ----
        private PondBathView _bath;
        private bool _bathHeld;
        private PetDna _dna;

        public IPetAvatar Avatar => _avatar;

        /// <summary>Tắm hồ thật (Phase 21.5) — bảng DEV xem kiểu tắm, độ ướt.</summary>
        public PondBathView Bath => _bath;

        /// <summary>Nối hiệu ứng tắm hồ: gợn sóng trên mặt nước (cảnh vật 3D) + bé kêu lúc tắm.</summary>
        public void SetBathFx(GardenScenery scenery, Action<PetLine> voice)
        {
            if (_bath == null) return;
            _bath.Scenery = scenery;
            _bath.Voice = voice;
        }

        /// <summary>Nối thời tiết chỗ bé đứng (mưa ướt lông, nắng khô lông) — GardenScene gọi sau khi sinh bé.</summary>
        public void SetWeather(Func<Vector3, BathWeather> weather)
        {
            if (_bath != null) _bath.Weather = weather;
        }

        /// <summary>Vừa chạm vào bé và bé nhảy lên mừng (true = cù 3 lần liền). Phase 13: GardenLife gắn để bé nói 1 câu.</summary>
        public Action<bool> Tapped { get; set; }

        /// <summary>Thú đang ốm / nguy kịch (khay đồ ăn đưa bát cháo thay quả táo).</summary>
        public bool IsIll => _expr != null && (_expr.Current.Has(PetCondition.Sick) || _expr.Current.Has(PetCondition.Critical));

        public static PetController Spawn(Vector3 position, PetDna dna, PetBrain brain, CareActionService care,
                                          PetExpressionService expr, EvolutionService evo, GardenLayout layout, GardenConfig cfg,
                                          EventBus bus, Transform parent)
        {
            var go = new GameObject("Pet");
            go.transform.SetParent(parent, false);
            go.transform.SetPositionAndRotation(position, Quaternion.Euler(0f, 180f, 0f));   // nhìn về phía camera
            var col = go.AddComponent<CapsuleCollider>();   // to hơn hình 1 chút cho dễ chạm trúng
            col.direction = 2;
            col.center = ColCenter;
            col.radius = 0.45f;
            col.height = 1.5f;
            var agent = go.AddComponent<NavMeshAgent>();
            agent.radius = 0.3f;
            agent.height = 1f;
            agent.speed = cfg.WalkSpeed;
            agent.acceleration = 14f;
            agent.angularSpeed = 600f;
            agent.stoppingDistance = 0.05f;
            var pc = go.AddComponent<PetController>();
            pc._brain = brain;
            pc._care = care;
            pc._expr = expr;
            pc._evo = evo;
            pc._bus = bus;
            pc._cfg = cfg;
            pc._agent = agent;
            pc._col = col;
            pc._cam = Camera.main;
            GardenZone hut = layout.Get(ZoneType.FoodHut);
            // điểm nhìn khi đòi ăn = khay đồ ăn (cùng chỗ GardenBuilder đặt khay)
            pc._foodPoint = hut != null ? GardenSpots.FoodTray(hut).ToGarden(0.5f) : position;
            GardenZone train = layout.Get(ZoneType.TrainingGround);
            pc._trainPoint = train != null ? GardenSpots.Dummy(train).ToGarden(0.5f) : position;   // nhìn về phía hình nộm
            pc._fx = go.AddComponent<PetMoodFx>();
            pc.InitNeeds(go);   // Phase 24: dấu hiệu nhu cầu (PetController.Needs.cs)
            pc._bath = PondBathView.Attach(go, agent, cfg.BatheSeconds);
            pc.InitTowel();   // 17/12: bộ não chọn kiểu tắm, ngồi chờ lau khăn
            pc.RebuildAvatar(dna);
            // bị từ chối (no rồi, chưa buồn ngủ, ốm không chịu tắm...) thì lắc đầu; lau người thì có khăn
            pc._careSub = bus.Subscribe<CareDone>(e =>
            {
                if (pc._dead || pc._avatar == null) return;
                if (e.Result == CareResult.Refused) pc._avatar.PlayRefuse();
                else if (e.Kind == CareKind.Wipe)
                {
                    pc.WarmWipe();
                    pc._bath?.TowelDry();   // lau khăn: lông khô luôn
                }
            });
            // có thú mới khi con này còn sống (công cụ test "Thú mới") thì dựng lại hình
            pc._createdSub = bus.Subscribe<PetCreated>(e =>
            {
                if (!pc._dead) pc.RebuildAvatar(e.Pet.Dna);
            });
            // tiến hóa: chùm sáng + tiếng chuông (dáng tự đổi mượt theo SetGrowth); DNA trượt: dựng lại hình
            pc._evolvedSub = bus.Subscribe<PetEvolved>(e =>
            {
                if (pc._dead) return;
                pc.ShowReady(evo != null && evo.IsEvolutionPending);   // đủ giờ cho giai đoạn sau nữa thì vòng sáng chờ hiện lại ngay
                if (!pc.InCeremony) pc._ready.Pop(e.Form);   // lễ có hoa sáng riêng; lớn thẳng (bảng DEV) thì 1 chùm sáng ngắn
                Sfx.Play(SoundId.LevelUp, 0.55f);
            });
            // đủ giờ lớn (Phase 23): bé vào kén, chờ bạn chạm vào bé để lớn (lễ tiến hóa)
            pc._readySub = bus.Subscribe<PetEvolutionReady>(e =>
            {
                if (pc._dead) return;
                pc.ShowReady(true);
                GardenUi.Toast(e.Pet.Name + " đủ lớn rồi! Chạm vào bé để xem bé thành " + StageName(e.Next), 4f);
            });
            if (evo != null && evo.IsEvolutionPending) pc.ShowReady(true);
            // giờ lớn thưởng (Phase 23): chữ "+5 phút lớn" bay lên trên đầu bé; chạm trần trong ngày thì báo 1 lần
            pc._growSub = bus.Subscribe<GrowthGained>(e => pc.OnGrowthGained(e));
            pc._dnaSub = bus.Subscribe<PetDnaChanged>(e =>
            {
                if (!pc._dead) pc.RebuildAvatar(e.Pet.Dna);
            });
            return pc;
        }

        private void OnGrowthGained(GrowthGained e)
        {
            if (_dead || !gameObject.activeSelf) return;
            if (e.Minutes > 0.0 && Time.unscaledTime >= _growTextFree)
            {
                FloatingText.Show(transform.position + Vector3.up * 1.1f, GrowthText.Gained(e.Minutes), new Color(1f, 0.84f, 0.3f));
                _growTextFree = Time.unscaledTime + 0.6f;   // nhiều việc cùng lúc: không chồng chữ
            }
            if (e.CapReached && _capToastDay != DateTime.Now.DayOfYear)
            {
                _capToastDay = DateTime.Now.DayOfYear;
                GardenUi.Toast("Hôm nay bé lớn thêm đủ rồi, mai chăm tiếp để bé lớn nhanh nhé!", 3.5f);
            }
        }

        /// <summary>Dựng lại hình thú theo DNA: model theo loài, không có thì dựng bằng khối / thú tạm.</summary>
        public void RebuildAvatar(PetDna dna)
        {
            _bath?.Abort(_avatar);   // đang tắm dở: đưa bé lên bờ trước khi thay hình
            _dna = dna;
            if (_avatar is MonoBehaviour old) Destroy(old);   // OnDestroy của avatar tự xóa phần hình
            _avatar = PetAvatarFactory.Create(gameObject, dna, UsePlaceholder);
            InitManner();   // G109: dáng lúc rảnh theo bộ não
            _fx.Init(_avatar);
            _needFx?.Init(_avatar);
            AccessoryView.Attach(_avatar, _accessory);
            _steps = PetBodyAudio.Attach(gameObject, _avatar, GroundUnder);
            _steps.Muted = () => !enabled || _dead || (_bathHeld && _bath != null && _bath.InWater);   // dưới nước: tiếng bì bõm do PondBathView phát
            _lastActivity = (PetActivity)(-1);
        }

        /// <summary>Đeo / tháo phụ kiện (Phase 5.2). `celebrate` = vừa đổi trong quầy: thú nhảy lên khoe.</summary>
        public void SetAccessory(AccessoryKind kind, bool celebrate = false)
        {
            _accessory = kind;
            if (_dead || _avatar == null) return;
            AccessoryView.Attach(_avatar, kind);
            if (celebrate && kind != AccessoryKind.None && !IsIll) _avatar.PlayHop();
        }

        private void OnDestroy()
        {
            CancelCeremony();   // rời vườn giữa lễ: không để thẻ chúc mừng bị giữ mãi
            if (_towel != null) Destroy(_towel.gameObject);
            if (_warm != null) Destroy(_warm.gameObject);
            if (_blanket != null) Destroy(_blanket.gameObject);
            if (_bake != null) Destroy(_bake);
            _careSub?.Dispose();
            _createdSub?.Dispose();
            _evolvedSub?.Dispose();
            _readySub?.Dispose();
            _growSub?.Dispose();
            _dnaSub?.Dispose();
        }

        /// <summary>Đang ở màn đấu: thú đứng yên trong vườn (bộ não không chạy).</summary>
        public void SetPaused(bool paused)
        {
            if (_dead) return;
            if (paused) _bath?.Abort(_avatar);   // đang tắm dở: lên bờ
            if (paused) EndCompany();
            if (paused) CancelCeremony();
            enabled = !paused;
            if (_agent != null && _agent.isOnNavMesh)
            {
                _agent.isStopped = paused || !_brain.IsMoving;
                if (paused) _agent.ResetPath();
                _sentTarget = NoTarget;
            }
            if (paused) StopLoops();
            if (paused && _avatar != null)
            {
                _avatar.SetMoveSpeed(0f);
                _avatar.SetPose(AvatarPose.Idle);
            }
        }

        /// <summary>
        /// Bạn vừa quay lại sau khi vắng (GDD G107): bỏ hết cảnh đang dở lúc bạn đi (bữa ăn, tắm, chờ khăn, vuốt ve), lông khô, bé có mặt ở `at`; ngủ hay thức theo
        /// dữ liệu bé. false = không dựng lại được (đang làm lễ lớn lên, đã mất).
        /// </summary>
        public bool Restage(Vector3 at)
        {
            if (_dead || InCeremony) return false;
            EndStroke();
            _bath?.Abort(_avatar);
            _bath?.TowelDry();
            EndMeal(0f);
            StopLoops();
            _brain.Reset();
            _lastActivity = (PetActivity)(-1);   // như vừa mở game: đang ngủ thì nằm sẵn, không vươn vai, không xoay vòng
            _kneaded = false;
            _spinT = 0f;
            Vector3 ground = Ground(at);
            if (_agent != null && _agent.isOnNavMesh) _agent.Warp(ground);
            else transform.position = ground;
            _sentTarget = NoTarget;
            if (_avatar != null)
            {
                _avatar.SetMoveSpeed(0f);
                _avatar.SetPose(AvatarPose.Idle);
            }
            return true;
        }

        /// <summary>Thú đã mất: đứng lại, chạy cảnh chia tay rồi tự biến mất (gọi `done` khi xong).</summary>
        public void PlayDeath(Action done)
        {
            _bath?.Abort(_avatar);
            CancelCeremony();
            _dead = true;
            StopLoops();
            if (_agent != null && _agent.isOnNavMesh)
            {
                _agent.isStopped = true;
                _agent.ResetPath();
            }
            _fx.SetFlies(0);
            _fx.SetSleeping(false);
            _fx.SetHealth(0f, false, false);
            if (_blanket != null) _blanket.Motion.TakeOff();
            _needFx?.SetLasting(false, false, false);
            EndCompany();
            PetDeathFx.Play(gameObject, _avatar, done);
        }

        private void Update()
        {
            if (_dead || _brain == null || _avatar == null || !_agent.isOnNavMesh) return;
            float dt = Time.deltaTime;
            // đang ở dưới hồ: bộ não tính đường từ chỗ xuống nước trên bờ (lòng hồ không nằm trên NavMesh)
            _brain.Update(dt, (_bathHeld ? _bath.Anchor : transform.position).ToGround());
            if (StepCompany(dt)) return;   // G116: đang chơi với khách, buổi chơi dẫn bé (PetController.Company.cs)
            UpdateMeal(dt);   // bữa ăn từ từ (PetController.Meal.cs): tới tô, ăn từng miếng, phần thừa
            if (!IsPlaying) _playOwner = null;
            _admireT -= dt;
            // Phase 21.5: tắm hồ thật — PondBathView cầm thân bé (lội xuống / bơi / lội lên), NavMeshAgent đứng chờ trên bờ
            bool held = _bath != null && _bath.Step(dt, _brain.Activity, _avatar, _dna);
            if (_bathHeld && !held) _sentTarget = NoTarget;   // vừa lên bờ: gửi lại đích cho NavMeshAgent
            _bathHeld = held;
            UpdatePerch();

            if (held) { }   // view đang đặt thân bé
            else if (_brain.IsMoving)
            {
                bool down = Floored;   // đang nằm lăn: đứng dậy xong mới đi, không trượt đi trong lúc nằm
                if (down) ((SpeciesAvatar)_avatar).GetUp();
                _agent.isStopped = down;
                float baseSpeed = _brain.Activity == PetActivity.Led ? _cfg.LeadSpeed : (_brain.Run ? _cfg.RunSpeed : _cfg.WalkSpeed);
                if (_brain.Activity == PetActivity.Habit) baseSpeed *= _habitSpeed;   // Phase 20.5: rình mồi đi chậm
                baseSpeed *= _brain.SpeedFactor * NeedGait();   // mệt / ốm đi chậm; buồn / kiệt sức lê bước, vui nhanh nhẹn
                NVec2 t = _brain.Target;
                bool byHand = _brain.Activity == PetActivity.Led || _brain.Activity == PetActivity.Playing;   // theo tay bạn, theo bóng: bám sát ngay
                float left = _brain.Activity == PetActivity.Habit ? 0f : NVec2.Distance(t, transform.position.ToGround());
                _pace = byHand || down ? (down ? 0f : baseSpeed) : GardenPace.Step(_pace, baseSpeed, left, _evo != null ? _evo.Stage : EvolutionStage.Baby, dt);
                _agent.speed = Mathf.Max(0.05f, _pace);
                if (float.IsNaN(_sentTarget.X) || NVec2.Distance(t, _sentTarget) > 0.05f)
                {
                    _agent.SetDestination(t.ToGarden());
                    _sentTarget = t;
                }
            }
            else if (!_agent.isStopped)
            {
                _agent.isStopped = true;
                _agent.ResetPath();
                _sentTarget = NoTarget;
            }
            if (held || !_brain.IsMoving) _pace = 0f;
            _spinT -= dt;

            if (_brain.Activity == PetActivity.Reacting || _brain.Activity == PetActivity.Petted)
                FaceTowards(ReactPoint());
            UpdatePetting(dt);
            UpdateTowel();
            UpdateBlanket(dt);
            StepCeremony(dt);
            if (_brain.Activity == PetActivity.Training) FaceTowards(_trainPoint);
            if (_brain.Activity == PetActivity.Habit && _faceGoal.HasValue && !_brain.IsMoving) FaceTowards(_faceGoal.Value);
            if (_brain.Activity != PetActivity.Habit && (HabitPerch.HasValue || _faceGoal.HasValue || HabitSit || HabitLook.HasValue || HabitBend != 0f || HabitBelly != 0f))   // bị gọi giữa chừng: thôi đậu / thôi quay
            {
                HabitPerch = null;
                HabitBend = 0f;
                HabitBelly = 0f;
                HabitSit = false;
                HabitLook = null;
                _faceGoal = null;
                _habitSpeed = 1f;
            }
            if (_brain.Activity != _lastActivity)
            {
                if (_lastActivity == PetActivity.Sleeping)   // vừa ngủ dậy: vươn vai + ngáp
                {
                    _avatar.PlayHop();
                    PetVoicePlayer.Play(VoiceMood.Sleepy, 0.4f, 0.06f);
                    if (_brain.LastWake == WakeReason.Rested) GardenUi.Toast("Bé ngủ đủ giấc, dậy rồi! Năng lượng đầy ắp", 2.5f);
                }
                if (_brain.Activity == PetActivity.Sleeping && _lastActivity == (PetActivity)(-1) && !InHut) _kneaded = true;   // vừa mở game: bé đã ngủ sẵn ngoài vườn, không xoay vòng lại
                if (_brain.Activity == PetActivity.Sleeping && InHut && !held && GardenBuilder.BedNest.HasValue && BedDistance > BedReach && _agent.isOnNavMesh)
                {
                    // ngủ trong chòi mà đang ở xa chòi (vd vừa mở game): về nằm đúng đệm. Ngủ ngoài vườn (25/12) thì nằm đâu yên đó.
                    _agent.Warp(GardenSpots.BedCushion.ToGarden());
                    _sentTarget = NoTarget;
                }
                if (_brain.Activity == PetActivity.Eating && _mealPhase == MealPhase.Eating) { }   // bữa ăn từ từ tự diễn từng miếng
                else if (_brain.Activity == PetActivity.Eating)
                {
                    _avatar.PlayEat();
                    Sfx.PlayVaried(SoundId.BiteDry, 0.4f);
                }
                else if (_brain.Activity == PetActivity.Bathing && !held)   // vườn phẳng cũ / chưa tới bãi tắm: rũ nước tại chỗ
                {
                    _avatar.PlayBathe();
                    Sfx.Play(SoundId.ShakeWater, 0.55f);
                }
                else if (_brain.Activity == PetActivity.Training) _avatar.PlayTrain(_cfg.WorkoutSeconds);
                else if (_brain.Activity == PetActivity.Resting)   // lên ghế ngồi: thở phào, tim bay
                {
                    PetVoicePlayer.Play(VoiceMood.Content, 0.3f, 0.1f);
                    _fx.Hearts(1);
                }
                OnNeedActivityChanged(_lastActivity, _brain.Activity);
                _lastActivity = _brain.Activity;
                _activityT = 0f;
            }
            ActivitySounds(dt);
            UpdateEating(dt);
            UpdatePaws(dt);
            if (_evo != null)   // lớn lên: dáng theo giai đoạn tiến hóa
            {
                GrowthLook look = _evo.Look;
                _avatar.SetGrowth(look);
                _fx.SetAura(look.Ultimate);
            }
            float v = held ? _bath.Speed : _spinT > 0f ? _spinSpeed : _agent.velocity.magnitude;
            if (_steps != null) _steps.Wet = _bath != null ? _bath.RainOnGround : 0f;   // mưa: bước nào cũng lép nhép chút nước
            NeedDust(held ? 0f : v);
            _avatar.SetMoveSpeed(v);
            bool settling = UpdateSettle(dt, v);
            bool kneading = settling && InHut;
            _avatar.SetPose(_brain.Activity == PetActivity.Sleeping && !settling ? AvatarPose.Sleep
                            : v > 2.4f ? AvatarPose.Run : v > 0.15f ? AvatarPose.Walk : AvatarPose.Idle);
            bool habit = _brain.Activity == PetActivity.Habit && !_dead;
            if (_avatar is SpeciesAvatar held3d)   // dáng giữ lâu chỉ thân có bộ chuyển động riêng mới có
                held3d.SetHeld(sit: _perched && _benchSeat.HasValue && _brain.Activity == PetActivity.Resting || habit && HabitSit ? 1f : 0f,
                               bend: habit ? HabitBend : 0f, belly: habit ? HabitBelly : 0f, knead: kneading ? 1f : 0f);
            if (_avatar is SpeciesAvatar spun) spun.TurnLed = _spinT > 0f;
            UpdateExpression(dt, v);
        }

        /// <summary>
        /// Ngồi / ngủ trên ghế gỗ (Phase 8.4, 25/12): hình bé nhảy lên mặt ghế (bé vẫn đứng ở chỗ trước ghế trên NavMesh), quay dọc theo ghế;
        /// vùng chạm của bé theo lên ghế để vẫn vuốt ve được.
        /// </summary>
        private void UpdatePerch()
        {
            if (_avatar == null) return;
            PetActivity a = _brain.Activity;
            bool onBench = a == PetActivity.Resting || a == PetActivity.Sleeping && _brain.SleepingAt == SleepPlace.Bench;
            if (onBench && _benchSeat.HasValue && !_dead)
            {
                if (!_perched) _benchSide = UnityEngine.Random.value < 0.5f ? 1f : -1f;
                _perched = true;
            }
            else if (a != PetActivity.Petted && a != PetActivity.Reacting) _perched = false;   // được vuốt / chạm trên ghế: vẫn ngồi đó
            Vector3 local = Vector3.zero;
            _perchWorld = Vector3.zero;
            if (HabitPerch.HasValue && a == PetActivity.Habit && !_dead)   // Phase 20.5: chim đậu cành cây
            {
                local = transform.InverseTransformPoint(HabitPerch.Value);
                if (local.magnitude > 4f) local = local.normalized * 4f;
                else _perchWorld = HabitPerch.Value - transform.position;
            }
            else if (_perched && _benchSeat.HasValue)
            {
                // 26/12 (Dat: "ngồi xuyên qua ghế"): chỗ ngồi tính theo khổ người thật của bé — dài hơn mặt ghế thì ngồi dọc theo ghế, lưng và hông
                // không chạm lưng tựa, bàn chân nằm trọn trên mặt ghế; mặt ngoái nhìn ra trước / camera
                SitBox box = _avatar is SpeciesAvatar sized ? sized.SitSize : SitBox.Default;
                if (a == PetActivity.Sleeping) box = SeatFit.Lying(box);
                SeatPose seat = SeatFit.Bench(box, _benchBack, _benchEdge, WalkBench.Half, _benchSide);
                Vector3 on = _benchSeat.Value + Vector3.Cross(Vector3.up, _benchFront) * seat.Side + _benchFront * seat.Ahead;
                if (onBench) FaceTowards(transform.position + Quaternion.Euler(0f, seat.Turn, 0f) * _benchFront);
                local = transform.InverseTransformPoint(on);
                if (local.magnitude > 1.8f) local = local.normalized * 1.8f;   // an toàn: bé bị đẩy xa ghế thì không bay theo
                else _perchWorld = on - transform.position;
            }
            else if (!_dead && !_bathHeld && a == PetActivity.Sleeping && InHut && GardenBuilder.BedNest.HasValue && BedDistance < BedReach)
            {
                // ngủ (15/12): từ trước cửa chòi nhảy qua vách thấp vào nằm giữa lòng đệm trong chòi (bé vẫn đứng trước cửa trên NavMesh).
                // 17/12 (Dat: "bé ngủ chưa nằm lên đệm trong chòi"): bé dừng cách chỗ đứng vài chục cm thì trước đây tia nhảy bị cắt ở 1,8 m
                // nên hình bé nằm lửng lơ trước vách chòi. Nay kéo bé về đúng chỗ đứng trước cửa rồi mới nhảy, và không cắt tia nữa.
                if (BedDistance > 0.35f && _agent != null && _agent.isOnNavMesh && _agent.velocity.sqrMagnitude < 0.04f)
                {
                    _agent.Warp(GardenSpots.BedCushion.ToGarden());
                    _sentTarget = NoTarget;
                }
                Vector3 nest = GardenBuilder.BedNest.Value;
                local = transform.InverseTransformPoint(nest);
                _perchWorld = nest - transform.position;
            }
            if (_avatar is SpeciesAvatar lying) lying.Lean = _perched && _benchSeat.HasValue ? -_benchSide : 0f;   // ngủ ghế: mặt quay ra trước, không úp vào lưng tựa
            _avatar.SetPerch(local);
            if (_col != null) _col.center = ColCenter + local;
        }

        /// <summary>Khoảng cách mặt đất từ bé tới chỗ đứng trước cửa chòi ngủ.</summary>
        private float BedDistance => GroundDistance(GardenSpots.BedCushion.ToGarden());

        /// <summary>Bé ngủ trong khoảng này quanh chỗ đứng trước cửa chòi = ngủ trong chòi (nhảy vào đệm); xa hơn thì được đưa về chòi.</summary>
        private const float BedReach = 1.4f;

        /// <summary>Bé đang ngủ trong chòi (bạn chạm 2 lần vào chòi), khác với tự nằm ngủ ngoài vườn.</summary>
        private bool InHut => _brain.SleepingAt == SleepPlace.Hut;

        /// <summary>
        /// Trước khi nằm ngủ (13/12, 15/12, 25/12), như mèo thật: trong chòi thì đứng trên đệm nhồi 2 chân trước vài giây, xoay người một chút
        /// rồi mới cuộn tròn; trên cỏ thì xoay một vòng giẫm cỏ rồi nằm nghiêng mình về phía bạn; trên ghế nhảy lên là nằm.
        /// Trả về true khi đang nhồi / xoay (chưa nằm ngủ).
        /// </summary>
        private bool UpdateSettle(float dt, float speed)
        {
            if (_brain.Activity != PetActivity.Sleeping || _dead) { _kneaded = false; _kneadT = 0f; return false; }
            Vector3 cam = _cam != null ? _cam.transform.position : transform.position + Vector3.back;
            Vector3 toCam = cam - transform.position;
            toCam.y = 0f;
            if (!InHut)
            {
                if (!_kneaded && speed < 0.15f)
                {
                    _kneaded = true;
                    if (_brain.SleepingAt == SleepPlace.Bench) return false;
                    _kneadT = SettleSeconds;
                    float side = UnityEngine.Random.value < 0.5f ? 1f : -1f;
                    float lie = _brain.SleepingAt == SleepPlace.Porch || toCam.sqrMagnitude < 0.01f
                        ? 180f   // trước cửa chòi: nằm dọc vách
                        : Quaternion.LookRotation(toCam).eulerAngles.y + side * UnityEngine.Random.Range(50f, 85f);   // nằm chếch, thấy cả mặt lẫn lưng
                    _settleFrom = transform.eulerAngles.y;
                    _settleTurn = Mathf.DeltaAngle(_settleFrom, lie);
                    if (Mathf.Abs(_settleTurn) < 150f) _settleTurn -= 360f * (_settleTurn >= 0f ? 1f : -1f);   // xoay đường dài: đủ hơn nửa vòng
                    PetVoicePlayer.Play(VoiceMood.Sleepy, 0.2f, 0.06f);
                }
                if (_kneadT <= 0f) return false;
                _kneadT -= dt;
                transform.rotation = Quaternion.Euler(0f, _settleFrom + _settleTurn * Mathf.SmoothStep(0f, 1f, 1f - _kneadT / SettleSeconds), 0f);
                return _kneadT > 0f;
            }
            if (!_kneaded && speed < 0.15f && BedDistance < BedReach)
            {
                _kneaded = true;
                _kneadT = 2.6f;
                _bedYaw = GardenSpots.BedLieYaw(toCam.ToGround());
                PetVoicePlayer.Play(VoiceMood.Content, 0.2f, 0.1f);   // gừ gừ khe khẽ
            }
            if (_kneadT <= 0f) return false;
            _kneadT -= dt;
            // nhồi xong xoay dần cho đầu hướng ra cửa, chếch với camera, rồi nằm: thấy trọn thân bé trên nệm
            FaceTowards(transform.position + Quaternion.Euler(0f, _bedYaw + 70f * Mathf.Clamp01(_kneadT / 2.6f), 0f) * Vector3.forward);
            return _kneadT > 0f;
        }

        /// <summary>Ngủ trên cỏ: xoay vòng giẫm cỏ bấy nhiêu giây trước khi nằm.</summary>
        private const float SettleSeconds = 2.4f;

        /// <summary>Giữa thân bé đang thấy trên màn hình (ngồi ghế thì ở trên mặt ghế) — để nhận vuốt ve cho đúng chỗ.</summary>
        public Vector3 BodyCenter => transform.position + _perchWorld + Vector3.up * 0.5f;

        /// <summary>Biểu cảm theo nhu cầu: mắt díp, bẩn có ruồi, đói thì nhìn chòi ăn + kêu, ngủ có Zzz.</summary>
        private void UpdateExpression(float dt, float speed)
        {
            if (_expr == null) return;
            ExpressionCue cue = _expr.Update(dt);
            PetExpression e = _expr.Current;
            var look = new AvatarLook
            {
                EyeOpen = e.EyeOpen, Dirt = e.Dirt, Droop = e.Droop, Sick = e.Sickness,
                Wet = _bath != null ? _bath.Wet : 0f, WetLine = _bath != null ? _bath.WetLine : 0f,   // lông ướt sau khi tắm hồ
                RainWet = _bath != null ? _bath.RainWet : 0f,   // lông ướt mưa (từ trên xuống)
            };
            ApplyNeedLook(ref look, dt);   // Phase 24: ủ rũ / lảo đảo / tung tăng / nghiêng vào khúc cua
            _avatar.SetLook(look);
            bool glance = GlanceAtOwner(dt, speed);
            if (e.LookAtFood)
            {
                _avatar.LookAt(_foodPoint);
                if (speed < 0.15f) FaceTowards(_foodPoint);   // đứng yên thì quay cả người về phía chòi ăn
            }
            else if (_stroking) _avatar.LookAt(_hand);   // được vuốt: ngước nhìn theo tay
            else if (_brain.Activity == PetActivity.Habit && HabitLook.HasValue) _avatar.LookAt(HabitLook.Value);   // ngước theo quả pháo / chiếc đèn
            else if (_admireT > 0f) _avatar.LookAt(_admirePoint);   // ngước nhìn đèn lồng / nhìn món ăn vặt
            else if (_brain.Activity == PetActivity.Reacting && _cam != null && _turnedT <= 0f || glance) _avatar.LookAt(_cam.transform.position);
            else if (_cam != null && ((_perched && _brain.Activity == PetActivity.Resting) || (_brain.Activity == PetActivity.Habit && HabitBelly > 0.5f)))
                _avatar.LookAt(_cam.transform.position);   // ngồi ghế / nằm ngửa: ngoái đầu nhìn người chơi
            else _avatar.LookAt(null);
            _fx.SetFlies(e.Flies);
            _fx.SetSleeping(e.Has(PetCondition.Sleeping));
            _fx.SetHealth(e.Sickness, e.Has(PetCondition.Critical), e.Has(PetCondition.Recovering));
            switch (cue)
            {
                case ExpressionCue.Cry:
                    _avatar.PlayCry();
                    _fx.Cry();
                    break;
                case ExpressionCue.Yawn:
                    _avatar.PlayYawn();
                    _fx.Yawn();
                    break;
            }
            UpdateNeeds(dt, cue != ExpressionCue.None);
        }

        /// <summary>Bé đang giẫm lên gì trong vườn (chọn tiếng bước): phiến đá lát, cầu gỗ, cát, đất, vũng nước, cỏ.</summary>
        private static StepGround GroundUnder(Vector3 p)
        {
            bool stone = false;
            foreach (Vector4 s in GardenGround.Stones)
            {
                float dx = s.x - p.x, dz = s.y - p.z;
                if (dx * dx + dz * dz >= s.z * s.z) continue;
                stone = true;
                break;
            }
            return StepGrounds.Garden(GardenGround.Terrain, p.ToGround(), stone);
        }

        /// <summary>Tiếng trong lúc làm việc: nhai tiếp khi đang ăn, sủi nước khi tắm, thở khi ngủ, đấm hình nộm khi tập.</summary>
        private void ActivitySounds(float dt)
        {
            PetActivity a = _brain.Activity;
            _activityT += dt;
            if (a == PetActivity.Eating && _activityT >= 0.4f && _mealPhase != MealPhase.Eating)
            {
                _activityT = 0f;
                Sfx.PlayVaried(SoundId.ChewDry, 0.32f);
                _needFx?.Crumbs(IsIll);
            }
            if (a == PetActivity.Training && _activityT >= 0.45f)
            {
                _activityT = 0f;
                Sfx.PlayVaried(SoundId.HitLight, 0.3f);
            }
            // tắm hồ thật: sủi nước chỉ lúc ở dưới nước (lên bờ chải lông thì tắt); kiểu cũ: suốt lúc tắm
            Sfx.Loop(LoopId.Bath, _bath != null && _bath.Handling ? _bath.InWater : a == PetActivity.Bathing, 0.45f);
            Sfx.Loop(LoopId.Sleep, a == PetActivity.Sleeping, 0.32f);
        }

        /// <summary>Đang được vuốt: lim dim + dụi đầu, tim bay đều, gừ gừ. Vừa được chạm: mắt híp vui 1 chút.</summary>
        private void UpdatePetting(float dt)
        {
            _tapGlow = Mathf.Max(0f, _tapGlow - dt);
            bool asleep = _brain.Activity == PetActivity.Sleeping;
            _avatar.SetPetted(_stroking ? (asleep ? 0.45f : 1f) : (_tapGlow > 0f ? 0.7f : (IsResting ? 0.3f : 0f)));   // ngồi ghế: lim dim thư thái
            // gừ gừ: vuốt một lúc mới gừ rõ dần, thả tay còn gừ thêm vài giây rồi mới tắt; bé nhỏ gừ cao hơn
            _purrT = _stroking ? Mathf.Min(3.2f, _purrT + dt) : Mathf.Max(0f, _purrT - dt);
            bool purr = _purrT > 0.25f && _brain.Activity != PetActivity.Eating;
            Sfx.Loop(LoopId.Purr, purr, (asleep ? 0.3f : 0.55f) * Mathf.Clamp01(0.35f + _purrT / 2.2f), PetVoices.Pitch(PetVoicePlayer.Stage) * PetVoicePlayer.Tone);
            if (!_stroking) return;
            _heartT -= dt;
            if (_heartT > 0f) return;
            _heartT = 0.75f;
            _fx.Hearts(1);
        }

        private static void StopLoops()
        {
            Sfx.Loop(LoopId.Bath, false);
            Sfx.Loop(LoopId.Sleep, false);
            Sfx.Loop(LoopId.Purr, false);
        }

        private void FaceTowards(Vector3 point)
        {
            if (_bathHeld || Floored) return;   // dưới hồ: PondBathView tự quay bé; đang nằm: khoan xoay, không thì bé xoay tròn trên lưng
            Vector3 d = point - transform.position;
            d.y = 0f;
            if (d.sqrMagnitude < 0.01f) return;
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(d), Time.deltaTime * 6f);
        }

        // ---- Lệnh từ input (chỉ chuyển tiếp sang bộ não) ----

        /// <summary>
        /// Chạm vào bé: bé quay lại nhìn, nhảy lên mừng, mắt híp, tim bay + tiếng kêu vui.
        /// Chạm 3 lần liền = cù: cười khúc khích, lắc mình. Ốm: chỉ được lau, không nhảy.
        /// </summary>
        /// <summary>Tên giai đoạn để hiện cho người chơi.</summary>
        public static string StageName(EvolutionStage s) => s.ToString();

        public void Tap()
        {
            if (InCeremony || TapInCompany()) return;   // đang làm lễ tiến hóa: chạm không làm gì
            if (AskedFirst())   // sắp có hệ: hỏi dùng đá chọn hệ hay để bé tự chọn
            {
                _tapGlow = 1f;
                return;
            }
            if (TryStartCeremony())   // lễ tiến hóa: chạm bé trong kén → hiệu ứng ~10 giây, bé lớn ở giây 8, xong mới hiện thẻ
            {
                _tapGlow = 1f;
                return;
            }
            Sfx.Play(SoundId.PatSoft, 0.5f);   // ngón tay chạm vào lông: bộp thật khẽ
            PetTapResult tap = _brain.OnTapped();
            if (tap == PetTapResult.Nudged)   // đang ngủ: chỉ cựa mình, ư ử (chạm nhầm không làm bé thức)
            {
                _tapGlow = 0.6f;
                PetVoicePlayer.Play(VoiceMood.Sleepy, 0.2f, 0.02f);
                GardenUi.Toast("Bé đang ngủ say · chạm thêm lần nữa để gọi bé dậy", 2.2f);
                return;
            }
            if (_brain.Activity != PetActivity.Reacting || IsIll) return;
            float now = Time.time;
            _tapCount = now - _lastTapTime < 1.2f ? _tapCount + 1 : 1;
            _lastTapTime = now;
            _tapGlow = 0.9f;
            if (_tapCount >= 3)
            {
                _tapCount = 0;
                _avatar.PlayBathe();   // lắc mình cười
                Sfx.Play(SoundId.ShakeFur, 0.45f);
                Sfx.Play(SoundId.Boop, 0.4f);
                _fx.Hearts(3);
                PetVoicePlayer.Play(VoiceMood.Hello, 0.55f, 0.08f);
                Tapped?.Invoke(true);
                return;
            }
            AnswerTap();   // G109: mừng, dụi, lăn ngửa, lùi lại, khều, quay lưng, ngửi: theo nết của bé
            Tapped?.Invoke(false);
        }

        /// <summary>
        /// 17/12 (Dat: tiếng khi chạm bé "nghe không tự nhiên"): mèo thật không phải chạm lần nào cũng "mrrp!" y hệt —
        /// phần nhiều kêu vui ngắn, có lúc chỉ "mrr" khe khẽ trong cổ, có lúc chỉ híp mắt không kêu; chạm dồn dập thì ít kêu hơn.
        /// </summary>
        private void TapVoice()
        {
            float r = UnityEngine.Random.value + (_tapCount >= 2 ? 0.2f : 0f) + 0.7f * (0.7f - (Ways?.Chatty ?? 0.7f));   // bé ít nói thì hay im
            if (r < 0.55f) PetVoicePlayer.Play(VoiceMood.Happy, 0.45f, 0.05f);
            else if (r < 0.85f) PetVoicePlayer.Play(VoiceMood.Content, 0.38f, 0.05f);
        }

        /// <summary>Bắt đầu xoa trên người bé (vuốt ve): bé đứng yên tận hưởng.</summary>
        public void BeginStroke()
        {
            if (_stroking || InCeremony) return;
            _stroking = true;
            _turnedT = 0f;
            _heartT = 0.2f;
            _strokePath = 0.1f;
            _strokeLast = Vector3.zero;
            _brain.BeginPetting();
        }

        /// <summary>Đang xoa ở điểm `handWorld` (trên người bé), vừa xoa thêm `passes` lượt (mỗi lượt cộng vui).</summary>
        public void StrokeAt(Vector3 handWorld, int passes)
        {
            if (!_stroking) return;
            _hand = handWorld;
            StrokeSound(handWorld);
            for (int i = 0; i < passes; i++) _brain.Stroke();
            TowelStroke(handWorld, passes);   // bé còn ướt: xoa = lau khăn cho khô
        }

        /// <summary>Tay lướt trên lông: mỗi quãng vuốt 1 tiếng sột soạt êm, vuốt nhanh thì to và gấp hơn; đứng tay thì im.</summary>
        private void StrokeSound(Vector3 hand)
        {
            if (_strokeLast != Vector3.zero) _strokePath += Mathf.Min(0.2f, Vector3.Distance(hand, _strokeLast));
            _strokeLast = hand;
            float now = Time.unscaledTime, since = now - _strokeAt;
            if (_strokePath < 0.13f || since < 0.24f) return;
            float speed = Mathf.Clamp01(_strokePath / Mathf.Max(0.05f, Mathf.Min(1f, since)) / 1.2f);
            _strokePath = 0f;
            _strokeAt = now;
            Sfx.Play(SoundId.StrokeFur, Mathf.Lerp(0.3f, 0.6f, speed), Mathf.Lerp(0.9f, 1.12f, speed));
        }

        /// <summary>Thả tay sau khi vuốt: bé nhảy lên vui, tim bay, kêu "mi!".</summary>
        public void EndStroke()
        {
            if (!_stroking) return;
            _stroking = false;
            _brain.EndPetting();
            EndTowelStroke();
            if (_brain.Activity == PetActivity.Sleeping || IsIll) return;
            AnswerStrokeEnd();   // G109: đòi vuốt tiếp, liếm lại lông, bỏ đi, lim dim... theo nết của bé
        }

        /// <summary>Bảo bé chạy tới đó. false = bé đang ngủ (không nghe; chạm vào bé 2 lần hoặc kéo bé để gọi dậy).</summary>
        public bool MoveTo(Vector3 ground) => !InCeremony && _brain.CommandMoveTo(ground.ToGround(), transform.position.ToGround());
        public void BeginLead(Vector3 ground) { if (!InCeremony) _brain.BeginLead(ground.ToGround()); }
        public void LeadTo(Vector3 ground) { if (!InCeremony) _brain.Lead(ground.ToGround()); }
        public void EndLead(Vector3 ground) => _brain.EndLead(ground.ToGround(), transform.position.ToGround());
        /// <summary>Bảo bé ra 1 khu (chòi ăn, ghế...). false = bé đang ngủ.</summary>
        public bool GoToZone(ZoneType zone) => !InCeremony && _brain.CommandUseZone(zone, transform.position.ToGround());
        /// <summary>Chạm 2 lần vào 1 chỗ: bé tới đó, chỗ đó là hồ / chòi ngủ / sân tập / chòi ăn / ghế thì làm việc ở đó. false = bé đang ngủ
        /// (trừ chòi ngủ: bé đang ngủ ngoài vườn vẫn dậy đi vào chòi ngủ tiếp).</summary>
        public bool GoTo(Vector3 ground, out ZoneType zone)
        {
            zone = ZoneType.None;
            return !InCeremony && _brain.CommandGoTo(ground.ToGround(), transform.position.ToGround(), out zone);
        }
        /// <summary>Khu bé dùng được ở chỗ này (None = bãi cỏ).</summary>
        public ZoneType ZoneAt(Vector3 ground) => _brain.ZoneAtTap(ground.ToGround());

        /// <summary>Thả đồ ăn trúng thú. Trả true nếu thú chịu ăn.</summary>
        public bool TryFeed()
        {
            NoteMeal();
            if (_care.Feed() != CareResult.Ok)
            {
                PetVoicePlayer.Play(VoiceMood.Refuse, 0.45f);   // lắc đầu "hông ăn đâu"
                return false;
            }
            _brain.OnFed();
            return true;
        }

        public Vector3 MouthPosition => _avatar.MouthPosition;

        // ---- chơi đồ chơi (Phase 8.3): ToyPlayground điều khiển, luật ở PlayService ----

        public bool IsPlaying => _brain.Activity == PetActivity.Playing;
        public bool SelfPlaying => _brain.SelfPlaying;

        /// <summary>
        /// Chạy theo đồ chơi ở `ground` (gọi liên tục khi đồ chơi di chuyển). `owner` = ai đang cho bé chơi
        /// (null = đồ chơi / bộ não; DecorLife = đuổi bướm) để 2 bên không giành nhau điều khiển bé.
        /// </summary>
        public void PlayTo(Vector3 ground, bool selfPlay = false, object owner = null, bool run = true)
        {
            _playOwner = owner;
            _brain.Play(ground.ToGround(), selfPlay, run);
        }

        /// <summary>Ai đang cho bé chơi (xem PlayTo). null khi bé không chơi hoặc đồ chơi / bộ não cho chơi.</summary>
        public object PlayOwner => IsPlaying ? _playOwner : null;

        public void StopPlay() => _brain.EndPlay();

        /// <summary>
        /// Bơi ra vớt quả bóng đang nổi trên hồ (bé phải đứng gần bãi tắm). `done(true)` = đã ngậm về nhả trên cỏ.
        /// false = không bơi được (vườn phẳng cũ, xa bãi tắm, đang ốm / lễ tiến hóa...).
        /// </summary>
        public bool SwimFetch(BallView ball, Action<bool> done) =>
            !_dead && _avatar != null && _bath != null && !InCeremony && !IsIll && _bath.BeginFetch(ball, _avatar, _dna, done);

        /// <summary>Đang bơi ra vớt bóng.</summary>
        public bool SwimFetching => _bath != null && _bath.Fetching;

        /// <summary>Vồ / nhảy đớp: nhảy lên + tiếng "vụt".</summary>
        public void Pounce()
        {
            _avatar.PlayHop();
            Sfx.PlayVaried(SoundId.Pounce, 0.45f);
        }

        /// <summary>Chơi trúng: tim bay + kêu vui.</summary>
        public void Cheer(int hearts)
        {
            _fx.Hearts(hearts);
            _tapGlow = 0.6f;
            PetVoicePlayer.Play(VoiceMood.Happy, 0.45f, 0.12f);
        }

        /// <summary>Không chịu (mệt / ốm...): lắc đầu.</summary>
        public void Refuse()
        {
            _avatar.PlayRefuse();
            PetVoicePlayer.Play(VoiceMood.Refuse, 0.4f);
        }

        /// <summary>Bé đứng lại nhìn bạn chờ lệnh trò (Phase 15.2) trong `seconds` giây. false = bé đang ngủ / ốm / đã mất.</summary>
        public bool Attend(float seconds) => !_dead && _avatar != null && !IsIll && _brain.Perform(seconds);

        // ---- tình thân + trò (Phase 12) ----

        /// <summary>
        /// Bé làm 1 trò: đứng lại quay mặt về phía bạn, làm trò (ngồi / xoay / nhảy / lăn / cúi chào / nhảy múa),
        /// xong thì tim bay. `hearts` = số tim (0 = bé làm hỏng, ngơ ngác). false = bé đang ngủ / đã mất.
        /// </summary>
        public bool PerformTrick(TrickKind kind, int hearts = 2)
        {
            if (_dead || _avatar == null) return false;
            float seconds = TrickMotion.Seconds(kind);
            if (!_brain.Perform(seconds + 0.4f)) return false;
            _avatar.PlayTrick(kind);
            if (kind == TrickKind.Jump || kind == TrickKind.Spin) Sfx.PlayVaried(SoundId.Pounce, 0.4f);
            StartCoroutine(AfterTrick(seconds, hearts));
            return true;
        }

        private System.Collections.IEnumerator AfterTrick(float seconds, int hearts)
        {
            yield return new WaitForSeconds(seconds * 0.85f);
            if (_dead) yield break;
            if (hearts > 0)
            {
                _fx.Hearts(hearts);
                PetVoicePlayer.Play(VoiceMood.Happy, 0.5f, 0.1f);
            }
            else
            {
                _avatar.PlayRefuse();   // làm hỏng: lắc đầu ngơ ngác
                PetVoicePlayer.Play(VoiceMood.Refuse, 0.4f);
            }
        }

        /// <summary>Bé thử làm nhưng chưa hiểu (lúc dạy): nghiêng đầu ngơ ngác, lắc đầu.</summary>
        public bool Puzzled()
        {
            if (_dead || _avatar == null || !_brain.Perform(1.2f)) return false;
            _avatar.PlayRefuse();
            PetVoicePlayer.Play(VoiceMood.Refuse, 0.4f);
            return true;
        }

        /// <summary>Bé mừng rỡ (ra chào bạn, mở quà, lên cấp tình thân, sinh nhật): nhảy cẫng lên, tim bay, kêu vui.</summary>
        public void Celebrate(int hearts = 3)
        {
            if (_dead || _avatar == null) return;
            _brain.Perform(1.2f);
            _avatar.PlayHop();
            _avatar.PlayCry();
            _fx.Hearts(hearts);
            PetVoicePlayer.Play(VoiceMood.Happy, 0.6f, 0.1f);
        }

        // ---- đồ trang trí (Phase 8.4): DecorLife điều khiển ----

        public bool IsResting => _brain.Activity == PetActivity.Resting;

        /// <summary>Đang ngủ ở đâu (None = đang thức).</summary>
        public SleepPlace SleepingAt => _brain.SleepingAt;

        /// <summary>Đang ngủ (sai khiến bé đi đâu là đánh thức bé: việc vặt như tưới cây thì đừng gọi bé dậy).</summary>
        public bool IsSleeping => _brain.Activity == PetActivity.Sleeping;

        /// <summary>Bé đang rảnh (đứng / đi lang thang, không ngủ, không ốm): bướm ở vòm hoa rủ bé chơi được.</summary>
        public bool IsFree => !_dead && !IsIll && (_brain.Activity == PetActivity.Idle || _brain.Activity == PetActivity.Wander);

        /// <summary>Bé đang đi tới gần `ground` (trong vòng `tolerance` mét) không.</summary>
        public bool IsGoingTo(Vector3 ground, float tolerance) =>
            _brain.IsMoving && NVec2.Distance(_brain.Target, ground.ToGround()) <= tolerance;

        /// <summary>Chỗ ghế gỗ: tâm mặt ghế (thế giới) + hướng ghế nhìn ra; `back` / `edge` = mặt trước lưng tựa / mép trước mặt ghế tính từ tâm (m).</summary>
        public void SetBench(Vector3 seat, Vector3 front, float back, float edge)
        {
            _benchBack = back;
            _benchEdge = edge;
            _benchSeat = seat;
            _benchFront = front;
        }

        /// <summary>Bé ăn món ăn vặt (túi bánh cối xay gió): đĩa bánh đặt xuống cạnh `food`, bé tới gặm từng cái (bữa ăn từ từ), tim bay.</summary>
        public void EatSnack(Vector3 food)
        {
            if (_dead) return;
            Vector3 toPet = transform.position - food;
            toPet.y = 0f;
            Vector3 at = food + (toPet.sqrMagnitude > 1e-4f ? toPet.normalized : Vector3.back) * 0.45f;
            ServeMeal(FoodKind.Snack, at);
            _fx.Hearts(2);
        }

        /// <summary>Ngước nhìn 1 thứ đẹp (đèn lồng lấp lánh): quay đầu nhìn, nhảy lên, 1 tim. Đang ngủ thì thôi.</summary>
        public void Admire(Vector3 point)
        {
            if (_dead || _brain.Activity == PetActivity.Sleeping) return;
            _admirePoint = point;
            _admireT = 1.8f;
            _avatar.PlayHop();
            _fx.Hearts(1);
            PetVoicePlayer.Play(VoiceMood.Happy, 0.35f, 0.1f);
        }

        /// <summary>Có bóng trong vườn: bé rảnh + chán thì tự tới đẩy bóng chơi (luật `wantsSelfPlay` của PlayService).</summary>
        public void SetSelfPlay(Func<NVec2?> ballRest, Func<double, bool> wantsSelfPlay)
        {
            _brain.BallPosition = ballRest;
            _brain.WantsSelfPlay = wantsSelfPlay;
        }

        // ------------------------------------------------------------------ Phase 20.5: tập tính vườn theo loài

        private float _habitSpeed = 1f;
        private Vector3? _faceGoal;

        /// <summary>Luật tập tính (HabitService) — bé rảnh tự quyết việc thì hỏi.</summary>
        public void SetWantsHabit(Func<double, HabitPlan> wants) => _brain.WantsHabit = wants;

        /// <summary>Bé ra tới hình nộm thì làm gì (GardenHabits: cào móng / khoe chiêu).</summary>
        public void SetDummyPlay(Func<HabitPlan> play) => _brain.DummyPlay = play;

        /// <summary>Tập tính đang làm (null = không).</summary>
        public HabitPlan Habit => _brain.Activity == PetActivity.Habit ? _brain.Habit : null;

        /// <summary>Bảng DEV: làm tập tính / khoe kỹ năng ngay.</summary>
        public bool BeginHabit(HabitPlan plan) => !_dead && plan != null && _brain.BeginHabit(plan, transform.position.ToGround());

        /// <summary>Trong lúc làm tập tính: đi / chạy tới điểm này, tốc độ nhân `speed` (rình mồi đi chậm).</summary>
        public void HabitMove(Vector3 ground, bool run, float speed = 1f)
        {
            _habitSpeed = Mathf.Clamp(speed, 0.2f, 2f);
            _faceGoal = null;
            _brain.HabitMove(ground.ToGround(), run);
        }

        /// <summary>Trong lúc làm tập tính: đứng lại (quay mặt về `face` nếu có).</summary>
        public void HabitHold(Vector3? face = null)
        {
            _brain.HabitHold();
            _faceGoal = face;
        }

        /// <summary>
        /// Trong lúc làm tập tính: khung hình này tự xoay `turn` độ/giây và đi tới `speed` m/giây theo hướng mặt (đuổi đuôi: 1 vòng tròn liền), không qua
        /// tìm đường. Vẫn bị NavMesh giữ lại ở mép vườn, gốc cây.
        /// </summary>
        public void HabitSpin(float turn, float speed, float dt)
        {
            HabitHold();
            _spinT = 0.12f;
            _spinSpeed = speed;
            if (!_agent.isOnNavMesh) return;
            transform.rotation = Quaternion.Euler(0f, transform.eulerAngles.y + turn * dt, 0f);
            _agent.Move(transform.forward * (speed * dt));
        }

        /// <summary>Đang nằm lăn hay đang bò dậy.</summary>
        public bool Floored => _avatar is SpeciesAvatar a && a.Floored;

        public void EndHabit()
        {
            _faceGoal = null;
            HabitPerch = null;
            HabitBend = 0f;
            HabitBelly = 0f;
            HabitSit = false;
            HabitLook = null;
            _habitSpeed = 1f;
            _brain.EndHabit();
        }

        /// <summary>Tập tính: uốn cong người (độ, + = cong sang trái; đuổi đuôi). Hết tập tính tự về 0.</summary>
        public float HabitBend { get; set; }

        /// <summary>Tập tính: nằm ngửa phơi bụng 0..1. Hết tập tính tự về 0.</summary>
        public float HabitBelly { get; set; }

        /// <summary>Tập tính: ngồi gọn (giữ tới khi tắt). Hết tập tính tự tắt.</summary>
        public bool HabitSit { get; set; }

        /// <summary>Tập tính: mắt + đầu dõi theo điểm này (thế giới). null = nhìn tự nhiên.</summary>
        public Vector3? HabitLook { get; set; }

        /// <summary>Tập tính đậu lên cao (chim đậu cành): điểm thế giới hình bé ngồi lên (bé vẫn đứng dưới gốc trên NavMesh). null = thôi.</summary>
        public Vector3? HabitPerch { get; set; }

        /// <summary>Khoảng cách mặt đất tới điểm (bỏ độ cao).</summary>
        public float GroundDistance(Vector3 point)
        {
            Vector3 d = point - transform.position;
            d.y = 0f;
            return d.magnitude;
        }
    }
}
