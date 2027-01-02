using System;
using System.Numerics;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Garden
{
    /// <summary>Thú đang làm gì trong vườn.</summary>
    /// <summary>Petted = đang được vuốt ve (Phase 8.2). Playing = đang chơi đồ chơi: chạy theo bóng / lông vũ / bong bóng (Phase 8.3).</summary>
    /// <summary>Bé đang làm gì. Resting (Phase 8.4) = ngồi nghỉ trên ghế gỗ.</summary>
    public enum PetActivity { Idle, Wander, MoveTo, Led, GoingToZone, Eating, Bathing, Reacting, Sleeping, Training, Petted, Playing, Resting, Habit }

    /// <summary>
    /// Bé đang dở việc gì bạn nhờ (27/12): hướng dẫn đầu game chờ bé xong hẳn mới sang bước sau. Việc bé tự làm lúc rảnh (đi lang thang, tập tính...) là Free.
    /// Going = đang tới chỗ bạn bảo; MealLeft = bỏ dở bữa, tô còn đồ ăn; TowelWait = tắm xong ngồi chờ bạn lau; Drying = tự làm khô lông sau tắm.
    /// </summary>
    public enum PetDoing { Free, Going, Eating, MealLeft, Bathing, TowelWait, Drying, Petted, Asleep, Chore }

    /// <summary>Bé vừa thức dậy vì sao: ngủ đủ giấc (View cho vươn vai + báo "dậy rồi"), bạn gọi dậy, hay đang chợp mắt ban ngày thì thấy bạn về.</summary>
    public enum WakeReason { None = 0, Rested = 1, Player = 2, OwnerBack = 3 }

    /// <summary>Chạm vào bé thì ra sao. Đang ngủ: lần đầu chỉ cựa mình (Nudged), chạm thêm trong vài giây mới dậy (Woke).</summary>
    public enum PetTapResult { None = 0, Nudged = 1, Woke = 2, Reacted = 3, Wiped = 4 }

    /// <summary>
    /// "Bộ não" của thú trong vườn (C# thuần): nhận lệnh người chơi + tự quyết khi rảnh
    /// (đi lang thang, đói thì tới chòi ăn chờ, buồn ngủ thì tự tìm chỗ nằm ngủ trong vườn; ốm thì đi chậm, không chạy, hay nằm nghỉ).
    /// Vào chòi ngủ chỉ khi người chơi chạm 2 lần vào chòi (Dat 25/12).
    /// View chỉ đọc Activity / Target / Run / SpeedFactor để điều khiển NavMeshAgent và chạy hiệu ứng.
    /// </summary>
    public sealed class PetBrain
    {
        private readonly GardenLayout _layout;
        private readonly GardenConfig _cfg;
        private readonly IRandom _rng;
        private readonly PetService _pets;
        private readonly CareActionService _care;
        private float _timer, _habitT;
        private float _playerHold;
        private float _moveTimeout;
        private ZoneType _zoneGoal;
        private Vector2 _lastLedPos;
        private bool _hasLedPos;
        private float _ledMeters;
        private float _bedtimeSnooze;
        private float _asleepFor;
        private float _nudgeLeft;
        private SleepSpot _sleepGoal;   // đang đi tới chỗ này để ngủ (None = không)
        private bool _resumeSleep;      // đang đổi chỗ giữa giấc: tới nơi ngủ tiếp, không tính là giấc mới
        private bool _liesAwake;        // còn tỉnh, bị bạn bắt vào chòi nằm
        private float _feelT;
        private bool _rouse;            // bạn vừa về lúc bé đang chợp mắt: ngủ thêm vài giây cho bạn thấy rồi tự dậy

        public PetBrain(GardenLayout layout, GardenConfig cfg, IRandom rng, PetService pets, CareActionService care)
        {
            _layout = layout ?? throw new ArgumentNullException(nameof(layout));
            _cfg = cfg ?? throw new ArgumentNullException(nameof(cfg));
            _rng = rng ?? throw new ArgumentNullException(nameof(rng));
            _pets = pets ?? throw new ArgumentNullException(nameof(pets));
            _care = care ?? throw new ArgumentNullException(nameof(care));
            Activity = PetActivity.Idle;
            _timer = 1f;
        }

        public PetActivity Activity { get; private set; }

        /// <summary>Bé đang dở việc gì bạn nhờ (phần bộ não biết; bữa ăn, khăn lau do PetController biết thêm).</summary>
        public PetDoing Doing
        {
            get
            {
                switch (Activity)
                {
                    case PetActivity.Sleeping: return PetDoing.Asleep;
                    case PetActivity.Eating: return PetDoing.Eating;
                    case PetActivity.Bathing: return PetDoing.Bathing;
                    case PetActivity.Petted: return PetDoing.Petted;
                    case PetActivity.Reacting: return _followed == null ? PetDoing.Petted : PetDoing.Free;   // bé tự đứng nhìn bạn: không tính
                    case PetActivity.Led:
                    case PetActivity.Training: return PetDoing.Going;
                    case PetActivity.MoveTo: return _followed == null ? PetDoing.Going : PetDoing.Free;   // bé tự chọn chỗ đi: không tính
                    case PetActivity.GoingToZone: return _zoneByPlayer ? PetDoing.Going : PetDoing.Free;
                    case PetActivity.Habit: return Habit != null && Habit == _drying ? PetDoing.Drying : PetDoing.Free;
                    default: return PetDoing.Free;
                }
            }
        }

        private HabitPlan _drying;   // tập tính làm khô lông ngay sau lần tắm vừa rồi

        /// <summary>Lần thức dậy gần nhất là vì sao (đọc khi Activity vừa đổi khỏi Sleeping).</summary>
        public WakeReason LastWake { get; private set; }

        private bool Asleep => _pets.HasPet && _pets.Current.IsSleeping;

        /// <summary>Bé đang ngủ ở đâu (None = đang thức).</summary>
        public SleepPlace SleepingAt => Asleep ? _pets.Current.SleepPlace : SleepPlace.None;

        /// <summary>Bé đang trên đường tới chỗ ngủ nào (None = không phải đi ngủ).</summary>
        public SleepPlace SleepGoal => Activity == PetActivity.GoingToZone ? (_zoneGoal == ZoneType.Bed ? SleepPlace.Hut : _sleepGoal.Place) : SleepPlace.None;

        /// <summary>
        /// Bộ não chọn chỗ ngủ (InstinctService.ChooseSleep: trời, độ mệt, nét riêng, thói quen). null / None = nằm ngay tại chỗ.
        /// Không bao giờ trả Hut: vào chòi chỉ do người chơi.
        /// </summary>
        public Func<Vector2, SleepSpot> ChooseSleep { get; set; }

        /// <summary>Đang ngủ ngoài trời, hỏi có phải đổi chỗ không (mưa ướt): trả chỗ mới, null = cứ ngủ.</summary>
        public Func<SleepSpot, SleepSpot?> SleepDisturbed { get; set; }

        /// <summary>Ngủ đủ giấc ở chỗ này rồi tự dậy (bộ não nhớ chỗ ngủ ngon).</summary>
        public Action<SleepPlace> SleptWell { get; set; }

        /// <summary>Đích đang đi tới (tọa độ mặt đất).</summary>
        public Vector2 Target { get; private set; }

        public bool Run { get; private set; }

        public ZoneType ZoneGoal => _zoneGoal;

        /// <summary>Hệ số tốc độ: bé càng nhỏ càng chậm × sức khỏe (mệt / ốm / nguy kịch đi chậm hơn).</summary>
        public float SpeedFactor => Math.Max(_cfg.SlowestSpeed, AgeFactor * HealthFactor);

        private float AgeFactor
        {
            get
            {
                float[] by = _cfg.AgeSpeed;
                if (by == null || by.Length == 0 || !_pets.HasPet) return 1f;
                return by[Math.Min((int)_pets.Current.Growth.Stage, by.Length - 1)];
            }
        }

        private float HealthFactor
        {
            get
            {
                switch (Stage)
                {
                    case HealthStage.Tired: return _cfg.TiredSpeedFactor;
                    case HealthStage.Sick: return _cfg.SickSpeedFactor;
                    case HealthStage.Critical: return _cfg.CriticalSpeedFactor;
                    default: return 1f;
                }
            }
        }

        private HealthStage Stage => _pets.HasPet ? _pets.Current.Health.Stage : HealthStage.Dead;
        private bool Ill => HealthRules.IsIll(Stage);

        /// <summary>Có thú mới (nở từ trứng / thú mới): quên hết việc đang làm của con cũ.</summary>
        public void Reset()
        {
            Activity = PetActivity.Idle;
            _timer = 1f;
            _playerHold = 0f;
            _moveTimeout = 0f;
            _zoneGoal = ZoneType.None;
            _bedtimeSnooze = 0f;
            _asleepFor = 0f;
            _nudgeLeft = 0f;
            _sleepGoal = default;
            _resumeSleep = false;
            _liesAwake = false;
            _rouse = false;
            LastWake = WakeReason.None;
            Run = false;
            _followed = null;
            _lingering = false;
        }

        /// <summary>Bạn vừa quay lại lúc bé đang chợp mắt ban ngày (GDD G107): vài giây nữa bé tự dậy ra chơi với bạn.</summary>
        public void Rouse() => _rouse = true;

        /// <summary>Thú có đang cần di chuyển tới Target không.</summary>
        public bool IsMoving =>
            Activity == PetActivity.Wander || Activity == PetActivity.MoveTo ||
            Activity == PetActivity.Led || Activity == PetActivity.GoingToZone || Activity == PetActivity.Playing ||
            Activity == PetActivity.Habit && _habitMoving;

        // ---- Phase 20.5: tập tính vườn theo loài + khoe kỹ năng ----
        private bool _habitMoving;

        /// <summary>Luật tập tính (HabitService.Pick): bé rảnh tự quyết việc thì hỏi có làm tập tính của loài / khoe kỹ năng không (null = không).</summary>
        public Func<double, HabitPlan> WantsHabit { get; set; }

        /// <summary>Tập tính đang làm (Activity == Habit), View điều khiển mục tiêu + dáng + hiệu ứng.</summary>
        public HabitPlan Habit { get; private set; }

        /// <summary>
        /// Bộ não chọn lần tắm này (17/12): kiểu tắm, cảm giác lúc chạm nước, cách làm khô (<see cref="BathMood"/>). Tham số = bạn bảo bé đi tắm.
        /// null = kiểu quen của loài.
        /// </summary>
        public Func<bool, BathChoice> ChooseBath { get; set; }

        /// <summary>Lần tắm đang / vừa tắm (lần sau bộ não đọc để đổi kiểu, không lặp).</summary>
        public BathChoice Bath { get; private set; }

        /// <summary>Đã tắm lần nào từ lúc mở vườn (có <see cref="Bath"/> để so).</summary>
        public bool HasBathed { get; private set; }

        private bool _zoneByPlayer;

        /// <summary>Bắt đầu 1 tập tính (luật chọn hoặc bảng DEV). Đang ngủ / không có thú: false.</summary>
        public bool BeginHabit(HabitPlan plan, Vector2 petPos)
        {
            if (plan == null || !_pets.HasPet || _pets.Current.IsSleeping) return false;
            Activity = PetActivity.Habit;
            Habit = plan;
            _timer = plan.Seconds;
            _habitT = 0f;
            _habitMoving = false;
            Target = petPos;
            Run = false;
            return true;
        }

        /// <summary>Trong lúc làm tập tính: đi / chạy tới điểm này (bướm, gốc cây, chỗ nắng, điểm trên vòng bay...).</summary>
        public void HabitMove(Vector2 target, bool run)
        {
            if (Activity != PetActivity.Habit) return;
            Target = _layout.Clamp(target, 0.6f);
            Run = run && !Ill;
            _habitMoving = true;
        }

        /// <summary>Trong lúc làm tập tính: đứng lại tại chỗ (vồ, cào cây, phơi nắng, khoe kỹ năng).</summary>
        public void HabitHold() => _habitMoving = false;

        // ---- Phase 22 (G40): lớp phản ứng của bộ não (trí nhớ tạm thời, thói quen riêng) ----
        private InstinctChoice _followed;
        private PetActivity _followedAct;

        /// <summary>
        /// Lớp phản ứng (InstinctService.Choose): bé rảnh tự quyết thì hỏi trước (sau đói / buồn ngủ / ốm / mệt, trước tập tính loài).
        /// null = làm như thường. Không bao giờ chờ LLM.
        /// </summary>
        public Func<Vector2, InstinctChoice> Instinct { get; set; }

        /// <summary>Báo cho lớp phản ứng điều bạn vừa làm với bé (gọi, bế, chạm lúc ngủ, đánh thức).</summary>
        public Action<Stimulus> Sense { get; set; }

        /// <summary>Việc bé đang tự làm theo lớp phản ứng (null = không có): View đọc Pose để cho bé ngồi / liếm lông khi tới nơi.</summary>
        public InstinctChoice Choice => _followed;

        /// <summary>Đã tới nơi và đang đứng lại theo lớp phản ứng (View cho làm dáng Choice.Pose).</summary>
        public bool Lingering => _followed != null && _lingering &&
                                 (Activity == PetActivity.Idle || Activity == PetActivity.Reacting);

        private bool _lingering;

        private bool Follow(InstinctChoice c, Vector2 petPos)
        {
            if (c == null) return false;
            if (c.Sleep) GoSleep(petPos);   // ngủ trưa: nằm đâu do ChooseSleep
            else if (c.Zone != ZoneType.None)
            {
                GoUse(c.Zone, petPos);
                if (Activity != PetActivity.GoingToZone) return false;
            }
            else if (c.Target.HasValue && Vector2.Distance(petPos, c.Target.Value) > _cfg.ArriveDistance)
                StartMove(PetActivity.MoveTo, _layout.Clamp(c.Target.Value, 0.6f), c.Run, petPos);
            else
            {
                Linger(c);
                _followed = c;
                _followedAct = Activity;
                return true;
            }
            _followed = c;
            _lingering = false;
            _followedAct = Activity;
            return true;
        }

        /// <summary>Tới nơi (hoặc đứng tại chỗ): đứng lại Linger giây, nhìn bạn nếu cần.</summary>
        private void Linger(InstinctChoice c)
        {
            float t = Math.Max(1f, c.Linger);
            if (c.LookAtPlayer)
            {
                Activity = PetActivity.Reacting;   // View cho bé quay ra nhìn bạn
                _timer = t;
                Run = false;
            }
            else SetIdle(t);
            _lingering = true;
            _followedAct = Activity;
        }

        /// <summary>Xong tập tính (View báo xong sớm / hết giờ).</summary>
        public void EndHabit()
        {
            if (Activity != PetActivity.Habit) return;
            Habit = null;
            _habitMoving = false;
            SetIdle(RandomIdle());
        }

        /// <summary>Đang tự chơi bóng (bé tự quyết lúc rảnh), khác với người chơi ném bóng cho bé.</summary>
        public bool SelfPlaying { get; private set; }

        /// <summary>
        /// Có bóng trong vườn thì View đặt hàm này (trả vị trí bóng). Bé rảnh + chán + còn khỏe thì thỉnh thoảng tự chạy tới đẩy bóng chơi.
        /// `WantsSelfPlay(roll)` = luật của PlayService.
        /// </summary>
        public Func<Vector2?> BallPosition { get; set; }
        public Func<double, bool> WantsSelfPlay { get; set; }

        /// <summary>
        /// Ghế gỗ trong vườn (Phase 8.4, View đặt khi dựng ghế): chỗ đứng trước ghế (tới đây rồi nhảy lên ngồi) + tâm ghế.
        /// null = chưa có ghế. Có ghế thì bé hơi mệt hay tự ra ghế ngồi nghỉ; chạm ghế / thả bé lên ghế = bé ra ngồi.
        /// </summary>
        public Vector2? BenchStand { get; set; }
        public Vector2? BenchCenter { get; set; }

        /// <summary>
        /// Đang là giờ đi ngủ không (Phase 10.1, View nối vào DayCycle.IsBedtime). Giờ đi ngủ: bé buồn ngủ sớm hơn
        /// (NightSleepyBelowEnergy) và đã ngủ thì ngủ một mạch tới sáng, không tự dậy khi đủ năng lượng.
        /// Bạn đánh thức bé thì bé thức thêm NightWakeSnoozeSeconds giây rồi mới buồn ngủ lại.
        /// </summary>
        public Func<bool> Bedtime { get; set; }

        private bool IsBedtime => Bedtime != null && Bedtime();

        /// <summary>Năng lượng dưới mức này thì bé tự tìm chỗ nằm ngủ (đêm cao hơn ngày).</summary>
        public float SleepyThreshold =>
            IsBedtime && _bedtimeSnooze <= 0f ? Math.Max(_cfg.SleepyBelowEnergy, _cfg.NightSleepyBelowEnergy) : _cfg.SleepyBelowEnergy;

        // ------------------------------------------------------------------
        // Lệnh từ người chơi
        // ------------------------------------------------------------------

        /// <summary>
        /// Chạm xuống đất: thú chạy tới đó. Bé đang ngủ thì không nghe (chạm nhầm không làm bé thức — muốn gọi dậy thì chạm vào bé
        /// hoặc kéo bé đi). Trả false nếu bé đang ngủ.
        /// </summary>
        public bool CommandMoveTo(Vector2 point, Vector2 petPos)
        {
            if (Asleep) return false;
            StartMove(PetActivity.MoveTo, _layout.Clamp(point, 0.6f), true, petPos);
            _playerHold = _cfg.PlayerHoldSeconds;
            Sense?.Invoke(Stimulus.Called);
            return true;
        }

        /// <summary>Bắt đầu kéo thú: thú chạy theo ngón tay.</summary>
        public void BeginLead(Vector2 point)
        {
            WakeIfSleeping();
            Sense?.Invoke(Stimulus.Carried);
            _hasLedPos = false;
            Activity = PetActivity.Led;
            Target = _layout.Clamp(point, 0.6f);
            Run = true;
            _playerHold = _cfg.PlayerHoldSeconds;
        }

        public void Lead(Vector2 point)
        {
            if (Activity == PetActivity.Led) Target = _layout.Clamp(point, 0.6f);
        }

        /// <summary>Thả tay khi đang kéo: thả vào hồ = đi tắm, vào ổ = đi ngủ, cạnh hình nộm = ra chơi với nó, chỗ khác = đứng đó.</summary>
        public void EndLead(Vector2 dropPoint, Vector2 petPos)
        {
            if (Activity != PetActivity.Led) return;
            FlushRun();
            ZoneType zone = _layout.ZoneAt(dropPoint);
            if (zone == ZoneType.None && BenchCenter.HasValue && Vector2.Distance(dropPoint, BenchCenter.Value) < _cfg.BenchDropRadius)
                zone = ZoneType.Bench;   // thả lên ghế gỗ: bé ngồi nghỉ (Phase 8.4)
            if (zone == ZoneType.TrainingGround && !NearDummy(dropPoint)) zone = ZoneType.None;   // sân sau: chỉ quanh hình nộm mới là chơi với nó
            if (zone == ZoneType.Pond || zone == ZoneType.Bed || zone == ZoneType.TrainingGround || zone == ZoneType.Bench) GoUse(zone, petPos, true);
            else StartMove(PetActivity.MoveTo, _layout.Clamp(dropPoint, 0.6f), false, petPos);
            _playerHold = _cfg.PlayerHoldSeconds;
        }

        /// <summary>
        /// Chạm 2 lần vào 1 chỗ (Dat, bản chạy thử 12/12, thay cho kéo bé): bé tới đó; chỗ đó là khu thì làm việc của khu
        /// (hồ: tắm, chòi ngủ: vào ngủ, hình nộm: cào móng / khoe chiêu, chòi ăn: ra ăn, ghế gỗ: ngồi nghỉ). Bé đang ngủ thì không nghe (false), như chạm đất;
        /// trừ chòi ngủ: bé đang ngủ ngoài vườn thì lồm cồm dậy vào chòi ngủ tiếp (Dat 25/12: "gõ 2 lần vào chòi ngủ thì mới ép vào chòi ngủ").
        /// Trả khu bé sẽ dùng qua `zone` (None = chỉ đi tới đó).
        /// </summary>
        public bool CommandGoTo(Vector2 point, Vector2 petPos, out ZoneType zone)
        {
            zone = ZoneAtTap(point);
            if (Asleep) return zone == ZoneType.Bed && MoveIntoHut(petPos);
            if (Activity == PetActivity.Led) FlushRun();
            if (zone != ZoneType.None) GoUse(zone, petPos, true);
            else StartMove(PetActivity.MoveTo, _layout.Clamp(point, 0.6f), true, petPos);
            _playerHold = _cfg.PlayerHoldSeconds;
            Sense?.Invoke(Stimulus.Called);
            return true;
        }

        /// <summary>Khu bé dùng được ở chỗ chạm (None = bãi cỏ): hồ, ổ, hình nộm, chòi ăn, ghế gỗ.</summary>
        public ZoneType ZoneAtTap(Vector2 point)
        {
            ZoneType zone = _layout.ZoneAt(point);
            GardenZone bed = _layout.Get(ZoneType.Bed);
            if (zone == ZoneType.None && bed != null && Vector2.Distance(point, bed.UsePoint) < 0.75f) return ZoneType.Bed;   // chạm đệm ngủ trước chòi
            if (zone == ZoneType.None && BenchCenter.HasValue && Vector2.Distance(point, BenchCenter.Value) < _cfg.BenchDropRadius) return ZoneType.Bench;
            if (zone == ZoneType.TrainingGround && !NearDummy(point)) return ZoneType.None;   // sân sau: xa hình nộm (trước cổng) thì chỉ đi tới đó
            return zone == ZoneType.Pond || zone == ZoneType.Bed || zone == ZoneType.TrainingGround || zone == ZoneType.FoodHut ? zone : ZoneType.None;
        }

        private bool NearDummy(Vector2 p)
        {
            GardenZone yard = _layout.Get(ZoneType.TrainingGround);
            return Features.TrainingGround && yard != null && Vector2.Distance(p, GardenSpots.Dummy(yard)) <= GardenSpots.DummyReach;
        }

        /// <summary>Đi tới 1 khu và dùng nó (hồ: tắm, ổ: ngủ, chòi ăn: đứng chờ). Bé đang ngủ thì không nghe (false), như chạm đất.</summary>
        public bool CommandUseZone(ZoneType zone, Vector2 petPos)
        {
            if (Asleep) return zone == ZoneType.Bed && MoveIntoHut(petPos);
            GoUse(zone, petPos, true);
            _playerHold = _cfg.PlayerHoldSeconds;
            return true;
        }

        /// <summary>Đang ngủ ngoài vườn, bạn bảo vào chòi: dậy đi vào rồi ngủ tiếp giấc đó. Đang ở trong chòi rồi: false (cứ ngủ).</summary>
        private bool MoveIntoHut(Vector2 petPos)
        {
            if (SleepingAt == SleepPlace.Hut) return false;
            _care.Stir();
            LastWake = WakeReason.None;   // không phải bị đánh thức: không dỗi, không báo "ngủ đủ giấc"
            Sense?.Invoke(Stimulus.Nudged);
            GoUse(ZoneType.Bed, petPos, true);
            _resumeSleep = true;
            _playerHold = _cfg.PlayerHoldSeconds;
            return true;
        }

        /// <summary>
        /// Chạm vào thú: đang thức thì phản ứng (vuốt ve). Đang ngủ: lần đầu chỉ cựa mình, chạm thêm trong WakeTapWindowSeconds giây
        /// mới dậy (chạm nhầm không làm bé thức). Thú ốm: lau người, không đánh thức.
        /// </summary>
        public PetTapResult OnTapped()
        {
            if (!_pets.HasPet) return PetTapResult.None;
            if (Ill)
            {
                _care.Pet();   // = lau người
                if (_pets.Current.IsSleeping) return PetTapResult.Wiped;
                Activity = PetActivity.Reacting;
                _timer = _cfg.ReactSeconds;
                _playerHold = Math.Max(_playerHold, 2f);
                return PetTapResult.Wiped;
            }
            if (_pets.Current.IsSleeping)
            {
                if (_nudgeLeft <= 0f)
                {
                    _nudgeLeft = _cfg.WakeTapWindowSeconds;
                    Sense?.Invoke(Stimulus.Nudged);
                    return PetTapResult.Nudged;
                }
                WakeIfSleeping();
                SetIdle(1.5f);
                return PetTapResult.Woke;
            }
            _care.Pet();
            Activity = PetActivity.Reacting;
            _timer = _cfg.ReactSeconds;
            _playerHold = Math.Max(_playerHold, 2f);
            return PetTapResult.Reacted;
        }

        /// <summary>Bắt đầu được vuốt ve: đứng yên tận hưởng. Đang ngủ thì vẫn ngủ (vuốt nhẹ không đánh thức).</summary>
        public void BeginPetting()
        {
            if (!_pets.HasPet || _pets.Current.IsSleeping) return;
            Activity = PetActivity.Petted;
            _timer = 30f;   // an toàn: View quên báo thả tay thì tự thôi
            Run = false;
            _playerHold = Math.Max(_playerHold, 3f);
        }

        /// <summary>1 lượt xoa trên người thú (mỗi lượt cộng vui, có thời gian chờ ở CareActionService).</summary>
        public void Stroke()
        {
            if (!_pets.HasPet) return;
            _care.Stroke();
            if (Activity == PetActivity.Petted) _timer = Math.Max(_timer, 5f);
        }

        /// <summary>Bạn lau khăn cho bé khô hẳn lông (17/12): 1 lần chăm sóc (vui, tình thân, bộ não nhớ).</summary>
        public void TowelDried()
        {
            if (_pets.HasPet) _care.TowelDry();
        }

        /// <summary>Thả tay sau khi vuốt: vui vẻ phản ứng 1 chút rồi làm việc khác.</summary>
        public void EndPetting()
        {
            if (Activity != PetActivity.Petted) return;
            Activity = PetActivity.Reacting;
            _timer = _cfg.ReactSeconds;
            _playerHold = Math.Max(_playerHold, 2f);
        }

        /// <summary>
        /// Chơi đồ chơi: chạy theo `target` (View gọi liên tục khi bóng / lông vũ / bong bóng di chuyển).
        /// View thôi gọi quá 4 giây thì bé tự thôi chơi.
        /// </summary>
        public void Play(Vector2 target, bool selfPlay = false, bool run = true)
        {
            if (!_pets.HasPet || _pets.Current.IsSleeping) return;
            Activity = PetActivity.Playing;
            SelfPlaying = selfPlay;
            Target = _layout.Clamp(target, 0.6f);
            Run = run && !Ill;   // run = false: rón rén bước tới (vờn bóng ở gần)
            _timer = Math.Max(_timer, 4f);
            if (!selfPlay) _playerHold = Math.Max(_playerHold, 4f);
        }

        /// <summary>Thôi chơi (bé nhặt bóng về rồi / người chơi thả lông vũ): vui vẻ phản ứng 1 chút.</summary>
        public void EndPlay()
        {
            if (Activity != PetActivity.Playing) return;
            SelfPlaying = false;
            Activity = PetActivity.Reacting;
            _timer = _cfg.ReactSeconds;
        }

        /// <summary>
        /// Đứng yên tại chỗ nhìn bạn `seconds` giây (làm trò, ra chào bạn — Phase 12). Đang ngủ / không có thú: false.
        /// </summary>
        public bool Perform(float seconds)
        {
            if (!_pets.HasPet || _pets.Current.IsSleeping) return false;
            Activity = PetActivity.Reacting;
            _timer = Math.Max(_cfg.ReactSeconds, seconds);
            _playerHold = Math.Max(_playerHold, seconds + 1f);
            return true;
        }

        /// <summary>Đã cho ăn thành công: đứng ăn 1 lúc.</summary>
        public void OnFed() => OnFed(_cfg.EatSeconds);

        /// <summary>Bữa ăn từ từ (Dat 16/12): đứng ăn trọn `seconds` giây (bạn gọi / dắt đi thì thôi ăn, phần thừa còn trong tô).</summary>
        public void OnFed(float seconds)
        {
            Activity = PetActivity.Eating;
            _timer = Math.Max(0.5f, seconds);
            _playerHold = Math.Max(_playerHold, Math.Min(seconds, 3f));
        }

        // ------------------------------------------------------------------
        // Mỗi frame
        // ------------------------------------------------------------------

        public void Update(float dt, Vector2 petPos)
        {
            if (!_pets.HasPet) return;
            if (Activity != PetActivity.Habit && Habit != null)   // bị bạn gọi / cho ăn / dắt đi giữa chừng: thôi tập tính
            {
                Habit = null;
                _habitMoving = false;
            }
            _playerHold = Math.Max(0f, _playerHold - dt);
            _bedtimeSnooze = Math.Max(0f, _bedtimeSnooze - dt);
            _nudgeLeft = Math.Max(0f, _nudgeLeft - dt);
            if (_followed != null && Activity != _followedAct)   // bạn gọi / cho ăn / bế giữa chừng: thôi việc tự chọn
            {
                _followed = null;
                _lingering = false;
            }
            PetData pet = _pets.Current;
            if (pet.IsSleeping && Activity != PetActivity.Sleeping)   // vd vừa mở game: bé đang ngủ trong file lưu
            {
                if (pet.SleepPlace == SleepPlace.None) pet.SleepPlace = SleepPlace.Grass;   // bảng DEV "Cho ngủ": ngủ ngay tại chỗ
                EnterSleep();
            }

            switch (Activity)
            {
                case PetActivity.Sleeping:
                    _asleepFor += dt;
                    if (!pet.IsSleeping) SetIdle(1f);
                    else if (_rouse && _asleepFor >= _cfg.WakeGraceSeconds)
                    {
                        _rouse = false;
                        if (IsBedtime) _bedtimeSnooze = _cfg.NightWakeSnoozeSeconds;
                        _care.Wake();
                        LastWake = WakeReason.OwnerBack;
                        SetIdle(1f);
                    }
                    else if (pet.Needs.Energy >= _cfg.WakeAboveEnergy && !IsBedtime   // đêm: ngủ một mạch tới sáng
                             && _asleepFor >= (_liesAwake ? _cfg.ForcedRestSeconds : _cfg.WakeGraceSeconds))   // vừa mở game: ngủ thêm chút cho bạn thấy rồi mới dậy
                    {
                        SleepPlace slept = pet.SleepPlace;
                        _care.Wake();
                        LastWake = _liesAwake ? WakeReason.None : WakeReason.Rested;
                        if (!_liesAwake) SleptWell?.Invoke(slept);
                        SetIdle(1f);
                    }
                    else if (pet.SleepPlace != SleepPlace.Hut && SleepDisturbed != null && (_feelT += dt) >= _cfg.SleepFeelSeconds)
                    {
                        _feelT = 0f;
                        SleepSpot? dry = SleepDisturbed(new SleepSpot(pet.SleepPlace, petPos));
                        if (dry.HasValue && Vector2.Distance(dry.Value.At, petPos) > _cfg.ArriveDistance)   // mưa ướt: dậy chạy vào chỗ khô, ngủ tiếp giấc này
                        {
                            _care.Stir();
                            LastWake = WakeReason.None;
                            GoLie(dry.Value, petPos, true, true);
                        }
                    }
                    break;

                case PetActivity.Bathing:   // tắm xong: bộ não đã chọn chui bụi cọ người / ra nắng phơi thì đi luôn (17/12)
                    _timer -= dt;
                    if (_timer <= 0f && !AfterBath(petPos)) SetIdle(RandomIdle());
                    break;

                case PetActivity.Eating:
                case PetActivity.Reacting:
                case PetActivity.Training:
                case PetActivity.Petted:
                    _timer -= dt;
                    if (_timer <= 0f) SetIdle(RandomIdle());
                    break;

                case PetActivity.Resting:
                    _timer -= dt;
                    if (_timer > 0f) break;
                    var bench = new SleepSpot(SleepPlace.Bench, petPos);
                    if (pet.Needs.Energy < SleepyThreshold && SleepDisturbed?.Invoke(bench) == null) Lie(bench, false);   // ngồi ghế mà buồn ngủ: ngủ gật luôn trên ghế
                    else SetIdle(RandomIdle());
                    break;

                case PetActivity.MoveTo:
                case PetActivity.Wander:
                    _moveTimeout -= dt;
                    if (Arrived(petPos) || _moveTimeout <= 0f)
                    {
                        if (_followed != null && !_lingering && Activity == PetActivity.MoveTo)   // tới nơi bé tự chọn: đứng lại
                        {
                            if (_followed.Dummy && PlayDummy()) _followed = null;   // tự ra hình nộm chơi: không tính điểm tập
                            else Linger(_followed);
                        }
                        else SetIdle(RandomIdle());
                    }
                    break;

                case PetActivity.GoingToZone:
                    _moveTimeout -= dt;
                    if (_sleepGoal.Place != SleepPlace.None)
                    {
                        if (Vector2.Distance(petPos, Target) <= _cfg.LieDistance || _moveTimeout <= 0f) ArriveToSleep(petPos);
                    }
                    else if (Arrived(petPos) || _moveTimeout <= 0f) UseZone(_zoneGoal, petPos);
                    break;

                case PetActivity.Playing:   // View cập nhật Target theo đồ chơi; thôi cập nhật thì tự thôi chơi
                    _timer -= dt;
                    if (_timer <= 0f)
                    {
                        SelfPlaying = false;
                        SetIdle(RandomIdle());
                    }
                    break;

                case PetActivity.Habit:   // tập tính vườn: View điều khiển; hết giờ thì thôi
                    // đếm theo Habit.Seconds hiện tại (16/12 tối): View có thể nới giờ lúc bắt đầu (uống nước, lội suối dài hơn mặc định)
                    _habitT += dt;
                    if (_habitT >= (Habit != null ? Habit.Seconds : _timer)) EndHabit();
                    break;

                case PetActivity.Led:   // View cập nhật Target theo ngón tay; chạy theo tay = tập Tốc độ
                    if (_hasLedPos) _ledMeters += Vector2.Distance(petPos, _lastLedPos);
                    _lastLedPos = petPos;
                    _hasLedPos = true;
                    if (_ledMeters >= 1f) FlushRun();
                    break;

                default:     // Idle
                    _timer -= dt;
                    if (_timer <= 0f && _playerHold <= 0f) Decide(petPos);
                    break;
            }
        }

        /// <summary>G104: bộ não vừa quyết xong việc muốn làm: đang đứng chơi không / lang thang thì đi làm luôn, khỏi đứng chờ hết giờ nghỉ.</summary>
        public void Hurry()
        {
            if (Activity == PetActivity.Idle && !_lingering) _timer = Math.Min(_timer, 0.2f);
            else if (Activity == PetActivity.Wander) SetIdle(0.2f);
        }

        /// <summary>Bé đang rảnh: đứng chơi không hoặc đi lang thang, không ai nhờ gì, không ốm (lúc này mới phân vân nên làm gì).</summary>
        public bool AtLeisure => _pets.HasPet && !Asleep && !Ill && _playerHold <= 0f && (Activity == PetActivity.Idle && !_lingering || Activity == PetActivity.Wander);

        private void Decide(Vector2 petPos)
        {
            _followed = null;
            _lingering = false;
            PetNeeds n = _pets.Current.Needs;
            if (n.Energy < SleepyThreshold)   // đêm buồn ngủ sớm hơn (Phase 10.1)
            {
                GoSleep(petPos);
                return;
            }
            if (n.Satiety < _cfg.HungryBelowSatiety)
            {
                GardenZone hut = _layout.Get(ZoneType.FoodHut);
                if (hut != null && Vector2.Distance(petPos, hut.UsePoint) > 1.2f) GoUse(ZoneType.FoodHut, petPos);
                else SetIdle(RandomIdle() * 1.5f);   // đói: đứng chờ ở chòi ăn (nhìn chòi + kêu)
                return;
            }
            if (Ill)   // ốm: không lang thang, mệt chút là tìm chỗ gần nằm nghỉ
            {
                float rest = Stage == HealthStage.Critical ? _cfg.CriticalRestBelowEnergy : _cfg.SickRestBelowEnergy;
                if (n.Energy < rest) GoSleep(petPos);
                else SetIdle(RandomIdle() * 2f);
                return;
            }
            if (BenchStand.HasValue && n.Energy < _cfg.BenchRestBelowEnergy && _rng.NextDouble() < _cfg.BenchRestChance)
            {
                GoUse(ZoneType.Bench, petPos);   // hơi mệt: ra ghế gỗ ngồi nghỉ (Phase 8.4)
                return;
            }
            if (Stage == HealthStage.Tired && _rng.NextDouble() < 0.5)   // mệt: lười đi hơn
            {
                SetIdle(RandomIdle() * 1.5f);
                return;
            }
            if (Instinct != null && Follow(Instinct(petPos), petPos)) return;   // Phase 22: phản xạ, thói quen riêng, tâm trạng
            HabitPlan habit = WantsHabit?.Invoke(_rng.NextDouble());   // Phase 20.5: tập tính của loài (đuổi bướm, bay quanh cây...) / khoe kỹ năng
            if (habit != null && BeginHabit(habit, petPos)) return;
            Vector2? ball = BallPosition?.Invoke();   // rảnh + chán: tự chạy tới đẩy bóng chơi (Phase 8.3)
            if (ball.HasValue && WantsSelfPlay != null && WantsSelfPlay(_rng.NextDouble()))
            {
                Play(ball.Value, true);
                _timer = 10f;
                return;
            }
            StartMove(PetActivity.Wander, RandomWanderPoint(petPos), _rng.NextDouble() < (Manner?.Invoke()?.RunChance ?? 0.15f), petPos);
        }

        // ---- ngủ ở đâu cũng được (Dat 25/12) ----

        /// <summary>Bé tự buồn ngủ: hỏi bộ não chỗ nào, không có thì nằm ngay đây.</summary>
        private void GoSleep(Vector2 petPos)
        {
            SleepSpot s = ChooseSleep != null ? ChooseSleep(petPos) : default;
            if (s.Place == SleepPlace.None || s.Place == SleepPlace.Hut) s = new SleepSpot(SleepPlace.Grass, petPos);
            GoLie(s, petPos, false, false);
        }

        /// <summary>Bảng DEV: cho bé đi ngủ ở đúng loại chỗ này (hỏi bộ não tới khi ra chỗ đó, tối đa 200 lần). false = vườn lúc này không có chỗ như vậy.</summary>
        public bool SleepForDebug(SleepPlace place, Vector2 petPos)
        {
            for (int i = 0; i < 200 && _pets.HasPet; i++)
            {
                SleepSpot s = place == SleepPlace.Bench && BenchStand.HasValue ? new SleepSpot(place, BenchStand.Value) : ChooseSleep != null ? ChooseSleep(petPos) : default;
                if (s.Place != place) continue;
                _care.Stir();
                LastWake = WakeReason.None;
                GoLie(s, petPos, false, false);
                return true;
            }
            return false;
        }

        private void GoLie(SleepSpot s, Vector2 petPos, bool resume, bool run)
        {
            _zoneGoal = ZoneType.None;
            _zoneByPlayer = false;
            StartMove(PetActivity.GoingToZone, _layout.Clamp(s.At, 0.6f), run, petPos);   // thường thì đi thong thả
            _sleepGoal = s;
            _resumeSleep = resume;
            if (Vector2.Distance(petPos, Target) <= _cfg.LieDistance) ArriveToSleep(petPos);
        }

        /// <summary>Tới chỗ ngủ. Kẹt đường không tới được ghế / gốc cây: nằm luôn chỗ đang đứng.</summary>
        private void ArriveToSleep(Vector2 petPos)
        {
            SleepPlace place = Vector2.Distance(petPos, _sleepGoal.At) <= 1f ? _sleepGoal.Place : SleepPlace.Grass;
            Lie(new SleepSpot(place, petPos), false);
        }

        private void Lie(SleepSpot s, bool forced)
        {
            float energy = _pets.Current.Needs.Energy;
            bool resume = _resumeSleep;
            _sleepGoal = default;
            _resumeSleep = false;
            if (_care.Sleep(s.Place, s.At, forced, resume) == CareResult.Ok)
            {
                EnterSleep();
                _liesAwake = forced && !resume && !Ill && energy >= _cfg.NotSleepyAboveEnergy;
            }
            else SetIdle(RandomIdle());
        }

        /// <summary>
        /// Bé ra tới hình nộm thì làm gì (GardenHabits chọn: cào móng, hoặc khoe chiêu của mình khi đã có hệ). null / trả null = cào tại chỗ kiểu cũ (test).
        /// </summary>
        public Func<HabitPlan> DummyPlay { get; set; }

        private bool PlayDummy()
        {
            HabitPlan plan = DummyPlay?.Invoke();
            return plan != null && BeginHabit(plan, Target);
        }

        private void UseZone(ZoneType zone, Vector2 petPos)
        {
            switch (zone)
            {
                case ZoneType.Pond:
                    if (_care.Bathe() == CareResult.Ok)
                    {
                        Species sp = (Species)_pets.Current.Dna.Species;
                        Bath = ChooseBath != null ? ChooseBath(_zoneByPlayer) : BathChoice.Plain(sp);   // bộ não chọn tắm kiểu gì lần này
                        HasBathed = true;
                        Activity = PetActivity.Bathing;
                        _timer = BathMood.Seconds(Bath, _cfg.BatheSeconds);
                    }
                    else SetIdle(RandomIdle());   // ốm: lắc đầu không chịu xuống nước
                    break;
                case ZoneType.Bed:
                    Lie(new SleepSpot(SleepPlace.Hut, petPos), _zoneByPlayer);
                    break;
                case ZoneType.Bench:   // ghế gỗ: nhảy lên ngồi nghỉ (Phase 8.4)
                    if (_care.RestOnBench() == CareResult.Ok)
                    {
                        Activity = PetActivity.Resting;
                        _timer = _cfg.BenchRestSeconds;
                    }
                    else SetIdle(RandomIdle());
                    break;
                case ZoneType.TrainingGround:   // chơi với hình nộm: Sức mạnh
                    if (_care.Workout() == CareResult.Ok)
                    {
                        if (PlayDummy()) break;
                        Activity = PetActivity.Training;
                        _timer = _cfg.WorkoutSeconds;
                    }
                    else SetIdle(RandomIdle());
                    break;
                default:
                    SetIdle(RandomIdle());
                    break;
            }
            _zoneGoal = ZoneType.None;
        }

        /// <summary>Tắm xong (hết giờ, không bị gọi giữa chừng): làm khô kiểu bộ não đã chọn — chui bụi cọ người / ra nắng nằm phơi. false = đứng chải lông như thường.</summary>
        private bool AfterBath(Vector2 petPos)
        {
            switch (Bath.Dry)
            {
                case BathDry.Bush:
                    return BeginHabit(_drying = new HabitPlan { Kind = HabitKind.BushDry, Seconds = BathMood.BushDrySeconds, Voice = VoiceMood.Content }, petPos);
                case BathDry.Sun:
                    return BeginHabit(_drying = new HabitPlan { Kind = HabitKind.Sunbathe, Seconds = BathMood.SunDrySeconds, Voice = VoiceMood.Content }, petPos);
                default:
                    return false;
            }
        }

        private void GoUse(ZoneType zone, Vector2 petPos, bool byPlayer = false)
        {
            _zoneByPlayer = byPlayer;   // bạn bảo bé đi (tắm: bạn đang ở đây, bé có thể ngồi chờ bạn lau khăn)
            GardenZone at = _layout.Get(zone);
            Vector2? use = zone == ZoneType.Bench ? BenchStand : zone == ZoneType.TrainingGround && at != null ? GardenSpots.DummyStand(at) : at?.UsePoint;
            if (!use.HasValue)
            {
                SetIdle(RandomIdle());
                return;
            }
            _zoneGoal = zone;
            StartMove(PetActivity.GoingToZone, use.Value, zone != ZoneType.Bed && zone != ZoneType.Bench, petPos);   // về ổ / ra ghế: đi thong thả
        }

        private void StartMove(PetActivity activity, Vector2 target, bool run, Vector2 petPos)
        {
            _followed = null;   // Follow đặt lại sau khi gọi
            _lingering = false;
            _sleepGoal = default;   // GoLie / MoveIntoHut đặt lại sau khi gọi
            _resumeSleep = false;
            Activity = activity;
            Target = target;
            Run = run && !Ill;   // ốm thì không chạy
            float speed = (run ? _cfg.RunSpeed : _cfg.WalkSpeed) * SpeedFactor;
            _moveTimeout = Vector2.Distance(petPos, target) / speed * 2f + _cfg.MoveTimeoutExtraSeconds;
        }

        private void SetIdle(float seconds)
        {
            Activity = PetActivity.Idle;
            _timer = seconds;
            Run = false;
        }

        private void FlushRun()
        {
            if (_ledMeters > 0f) _care.Run(_ledMeters);
            _ledMeters = 0f;
        }

        private void WakeIfSleeping()
        {
            if (!_pets.Current.IsSleeping) return;
            _care.Wake();
            LastWake = WakeReason.Player;
            Sense?.Invoke(Stimulus.WokenByPlayer);
            if (IsBedtime) _bedtimeSnooze = _cfg.NightWakeSnoozeSeconds;   // bạn gọi bé dậy giữa đêm: thức chơi thêm 1 lúc
        }

        private void EnterSleep()
        {
            Activity = PetActivity.Sleeping;
            _liesAwake = false;
            _feelT = 0f;
            _asleepFor = 0f;
            _nudgeLeft = 0f;
            Run = false;
        }

        private bool Arrived(Vector2 petPos) => Vector2.Distance(petPos, Target) <= _cfg.ArriveDistance;

        private float RandomIdle() => (_cfg.IdleMinSeconds + (float)_rng.NextDouble() * (_cfg.IdleMaxSeconds - _cfg.IdleMinSeconds)) * (Manner?.Invoke()?.Rest ?? 1f);

        /// <summary>G109: dáng điệu riêng của bé (InstinctService.Manner): đứng nghỉ lâu hay mau, hay chạy, đi xa. null = bé trung bình.</summary>
        public Func<Manner> Manner { get; set; }

        /// <summary>G109: bé đáp lại cái chạm bằng cách đi ra chỗ khác (lùi lại nhìn / bỏ đi), nhường ngay khi bạn gọi.</summary>
        public bool React(InstinctChoice c, Vector2 petPos)
        {
            if (!_pets.HasPet || Asleep || Ill || c == null) return false;
            _playerHold = 0f;
            return Follow(c, petPos);
        }

        /// <summary>Điểm lang thang ngẫu nhiên: trong vườn, không rơi vào giữa các khu.</summary>
        private Vector2 RandomWanderPoint(Vector2 from)
        {
            for (int i = 0; i < 10; i++)
            {
                double a = _rng.NextDouble() * Math.PI * 2.0;
                float d = 1.5f + (float)_rng.NextDouble() * (_cfg.WanderRadius * (Manner?.Invoke()?.Roam ?? 1f) - 1.5f);
                var p = _layout.Clamp(from + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * d, 1f);
                if (_layout.ZoneAt(p) == ZoneType.None) return p;
            }
            return _layout.PetSpawn;
        }
    }
}
