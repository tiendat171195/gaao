using System;
using System.Collections.Generic;
using System.Numerics;
using PawAI.Core;
using PawAI.Garden.Scenery;
using PawAI.Pet;

namespace PawAI.Garden
{
    /// <summary>Số liệu lớp phản ứng (GDD G40) — chỉnh ở đây, không phải sửa code.</summary>
    public sealed class InstinctConfig
    {
        /// <summary>Bạn vừa vào vườn: bé ra đón trong bấy nhiêu giây (quá thì thôi).</summary>
        public float GreetWindowSeconds = 90f;

        /// <summary>Vuốt liên tục quá bấy nhiêu lượt (bé bám bạn thì chịu được nhiều hơn) thì bé thấy đủ rồi, bỏ đi chỗ khác.</summary>
        public float StrokeTolerance = 4f, StrokeToleranceClingy = 8f;

        /// <summary>Bạn ở vườn mà không đoái hoài bấy nhiêu phút thì bé thấy bị bỏ rơi (bé thích ở gần bạn thì tới ngồi trước mặt).</summary>
        public float IgnoredMinutes = 5f;

        /// <summary>Mỗi việc tự chọn cách nhau tối thiểu bấy nhiêu phút (không ngóng bữa ăn liên tục, không ra hồ liên tục...).</summary>
        public float GreetCooldown = 20f, WatchCooldown = 4f, WaitFoodCooldown = 12f, PondCooldown = 8f, FarmCooldown = 8f,
                     GroomCooldown = 4f, SulkCooldown = 3f, ShelterCooldown = 6f, NapCooldown = 10f, WaitWalkCooldown = 20f;

        /// <summary>Đứng lại ở chỗ vừa tới bấy nhiêu giây (ngồi nhìn bạn, ngồi chờ ở chòi ăn...).</summary>
        public float SitLinger = 12f;
        public float GreetLinger = 4f, WatchLinger = 7f, WaitFoodLinger = 14f, PondLinger = 8f, FarmLinger = 6f, GroomLinger = 6f,
                     SulkLinger = 10f, ShelterLinger = 20f, WaitWalkLinger = 25f;

        /// <summary>Brain thêm 1: bé đón bạn quay lại trong bấy nhiêu phút (bé ngủ quá lâu thì thôi); dỗi tối đa bấy nhiêu phút rồi tự nguôi.</summary>
        public float WelcomeWindowMinutes = 10f, SulkMinutes = 4f;

        /// <summary>Brain thêm 3: ra chỗ yêu thích cách nhau bấy nhiêu phút, nằm lại đó bấy nhiêu giây.</summary>
        public float FavSpotCooldown = 10f, FavSpotLinger = 16f;

        /// <summary>Phase 26: việc theo hệ bé muốn (rình đêm, phơi nắng, cào hình nộm, đi một vòng canh vườn): cách nhau + đứng lại.</summary>
        public float ProwlCooldown = 10f, SunbatheCooldown = 15f, SparCooldown = 10f, PatrolCooldown = 10f;
        public float ProwlLinger = 8f, SunbatheLinger = 14f, SparLinger = 6f, PatrolLinger = 6f;

        /// <summary>Phase 26: điểm tập tính bé được khi tự làm việc theo hệ / khi thích tắm, mưa, được vuốt, chơi, thắng trận.</summary>
        public float LivedPerDrive = 0.8f, LivedBath = 2.5f, LivedRain = 1f, LivedStroke = 0.3f, LivedPlay = 0.8f, LivedWin = 1f;

        /// <summary>Phase 26: điều bé muốn nổi trội tới mức này thì thỉnh thoảng bé mơ thấy nó (nhật ký luật viết khi không có LLM).</summary>
        public float DreamShare = 0.26f;

        /// <summary>Tâm trạng kéo dài (phút) khi luật tự chọn / khi LLM chọn.</summary>
        public float MindsetMinutes = 25f, MindMindsetMinutes = 40f;

        /// <summary>
        /// Mưa / nắng (WeatherComfort): bé chọn trú hay chơi mưa, râm hay phơi nắng theo bộ não, giữ lựa chọn bấy nhiêu phút rồi nghĩ lại
        /// (ướt sũng thì nghĩ lại ngay 1 lần). Cách nhau (phút) giữa 2 lần tự đi trú / chơi mưa / tìm râm / phơi nắng / chạy nhảy ngoài nắng.
        /// </summary>
        public float WeatherRethinkMinutes = 6f, SunRethinkMinutes = 10f;
        public float RainShelterCooldown = 0.4f, RainPlayCooldown = 0.3f, ShadeCooldown = 0.8f, SunWeatherCooldown = 1f, SunPlayCooldown = 0.6f;
        public float RainShelterLinger = 25f, RainPlayLinger = 6f, ShadeLinger = 30f, SunPlayLinger = 5f;

        /// <summary>Nắng gắt: tỉ lệ bé tự đi theo lựa chọn nắng mỗi lần rảnh (còn lại thì làm việc thường); chơi mưa thì tỉ lệ này.</summary>
        public float SunReflexChance = 0.7f, RainPlayReflexChance = 0.85f;

        /// <summary>Điểm tập tính từ mưa / nắng: tối đa 1 lần mỗi bấy nhiêu phút cho mỗi việc (mưa kéo dài cả giờ không dồn điểm); tìm râm cộng ít.</summary>
        public float LivedWeatherGapMinutes = 30f, LivedShade = 0.4f;

        /// <summary>Hỏi LLM "lúc này thấy sao": tối đa bấy nhiêu lần / ngày, cách nhau tối thiểu bấy nhiêu phút.</summary>
        public int PondersPerDay = 4;
        public float PonderGapMinutes = 45f;

        /// <summary>Bé tự nói 1 câu (bong bóng) cách nhau tối thiểu bấy nhiêu giây.</summary>
        public float LineGapSeconds = 75f;
    }

    /// <summary>Lớp phản ứng chọn việc gì (PetBrain làm theo). Target null + Zone None = đứng tại chỗ.</summary>
    public sealed class InstinctChoice
    {
        public PetDrive Drive;
        public Vector2? Target;
        public ZoneType Zone;
        public bool Run;

        /// <summary>Đi ngủ (ngủ trưa): PetBrain hỏi <see cref="InstinctService.ChooseSleep"/> nằm đâu.</summary>
        public bool Sleep;
        public float Linger;
        public bool LookAtPlayer;
        public IdleAct? Pose;

        /// <summary>Bé kêu lúc bắt đầu việc này (null = im). Phase 27 mốc 4: bé không còn câu viết sẵn trong code.</summary>
        public VoiceMood? Voice;

        /// <summary>Có câu bộ não LLM nghĩ sẵn cho lúc này thì nói kèm (null = chỉ kêu).</summary>
        public MindCue? Cue;

        /// <summary>Đứng lâu thì làm lần lượt các dáng này (chơi mưa: lăn, cào vũng nước, ngước nhìn trời...). null = chỉ Pose.</summary>
        public IdleAct[] Poses;

        /// <summary>Do trời mưa / nắng mà chọn (điểm tập tính tính thưa hơn).</summary>
        public bool Weather;

        /// <summary>Tới nơi thì chơi với hình nộm ở sân sau (PetBrain.DummyPlay): cào móng, có hệ thì có lúc khoe chiêu.</summary>
        public bool Dummy;
    }

    /// <summary>G104: 1 việc não đang muốn làm, đem ra cân nhắc (kèm lý do riêng của bé).</summary>
    public sealed class Yearning
    {
        public PetDrive Drive;
        public string Label;
        public List<ThoughtReason> Why;
        public float Score;
    }

    /// <summary>Bé hỏi LLM tâm trạng lúc này (BrainService gửi đi): các lựa chọn + chuyện vừa xảy ra.</summary>
    public sealed class PonderAsk
    {
        public List<string> Options = new List<string>();
        public string Facts;
    }

    /// <summary>
    /// Lớp phản ứng của bộ não (Phase 22, GDD G40, C# thuần): như thú thật, bé phản ứng ngay theo bản năng + những gì vừa xảy ra
    /// (trí nhớ tạm thời), và lâu dần có thích / ghét riêng + thói quen riêng (trí nhớ dài hạn). Không bao giờ chờ LLM:
    /// LLM (nếu có) chỉ chọn tâm trạng lúc này vài lần / ngày, tâm trạng đó nghiêng việc bé muốn làm.
    /// PetBrain hỏi <see cref="Choose"/> mỗi lần bé rảnh tự quyết; null = làm như thường (đi dạo, tập tính loài, tự chơi bóng).
    /// </summary>
    public sealed class InstinctService : IDisposable
    {
        private readonly PetService _pets;
        private readonly ITimeProvider _time;
        private readonly GardenLayout _layout;
        private readonly IRandom _rng;
        private readonly Func<DateTime, DateTime> _toLocal;
        private readonly InstinctConfig _cfg;
        private readonly List<IDisposable> _subs = new List<IDisposable>();
        private readonly Dictionary<PetDrive, DateTime> _lastDrive = new Dictionary<PetDrive, DateTime>();
        private DateTime _arrivedUtc = DateTime.MinValue;
        private bool _greeted = true;
        private WelcomeKind _welcome;
        private int _welcomeStep;
        private bool _madeUp;
        private DateTime _welcomeUntil, _sulkUntil;
        private DateTime _lastLineUtc = DateTime.MinValue;
        private int _strokes;
        private DateTime _strokeStartUtc;
        private DateTime _ignoredSaidUtc = DateTime.MinValue;
        private DateTime _calledUtc = DateTime.MinValue;
        private DateTime _sitUtc = DateTime.MinValue;
        private RainPick _rainPick;
        private SunPick _sunPick;
        private DateTime _rainPickUtc, _sunPickUtc;
        private bool _soakedRethought, _shelterSaid;
        private readonly Dictionary<PetDrive, DateTime> _livedWeather = new Dictionary<PetDrive, DateTime>();

        public InstinctService(PetService pets, ITimeProvider time, EventBus bus, GardenLayout layout, IRandom rng,
                               Func<DateTime, DateTime> toLocal = null, InstinctConfig cfg = null)
        {
            _pets = pets ?? throw new ArgumentNullException(nameof(pets));
            _time = time ?? throw new ArgumentNullException(nameof(time));
            _layout = layout ?? throw new ArgumentNullException(nameof(layout));
            _rng = rng ?? throw new ArgumentNullException(nameof(rng));
            _toLocal = toLocal ?? (utc => utc.ToLocalTime());
            _cfg = cfg ?? new InstinctConfig();
            if (bus == null) throw new ArgumentNullException(nameof(bus));
            _subs.Add(bus.Subscribe<CareDone>(OnCare));
            _subs.Add(bus.Subscribe<PlayDone>(e => OnPlay(e.Kind)));
            _subs.Add(bus.Subscribe<FruitEaten>(e => OnFood("food:" + (int)e.Kind, CropNames.Of(e.Kind), (int)e.Kind)));
            _subs.Add(bus.Subscribe<DishEaten>(e => OnFood("dish:" + (int)e.Kind, null, 100 + (int)e.Kind)));
            _subs.Add(bus.Subscribe<WishFulfilled>(e => Feel(Stimulus.WishMet, 0.6f, "player")));
            _subs.Add(bus.Subscribe<TrickDone>(e =>
            {
                if (e.Performed) Feel(Stimulus.Trick, e.Success ? 0.4f : 0f, "player");
            }));
            _subs.Add(bus.Subscribe<BattleEnded>(e =>
            {
                Feel(e.Won ? Stimulus.Won : Stimulus.Lost, e.Won ? 0.5f : -0.4f, null);
                if (e.Won) Live(AdultForm.Fire, _cfg.LivedWin);
            }));
            _subs.Add(bus.Subscribe<WeatherChanged>(e =>
            {
                RecallData r = Recall;
                if (r == null) return;
                if (e.RainStarted)
                {
                    float v = 0.6f * r.Quirks.WaterLove - 0.35f;
                    Feel(Stimulus.RainStarted, v, "rain");
                    if (v > 0f) Live(AdultForm.Water, _cfg.LivedRain);   // mê mưa
                }
                else if (e.RainStopped) Feel(Stimulus.RainStopped, 0.1f, null);
            }));
            _subs.Add(bus.Subscribe<PetCreated>(e => Reset()));
            _subs.Add(bus.Subscribe<OwnerTalked>(e => OnTalked(e.Said)));
            _subs.Add(bus.Subscribe<PetDeed>(e => OnDeed(e.Kind)));
        }

        // ------------------------------------------------------------------ vườn 16/12: việc bé tự làm thành nếp

        /// <summary>Việc bé tự làm ghi vào nếp quen nào.</summary>
        public static PetDrive DriveOf(DeedKind k)
        {
            switch (k)
            {
                case DeedKind.HideBush:
                case DeedKind.FoundInBush: return PetDrive.HideBush;
                case DeedKind.WaterCrops:
                case DeedKind.CatchBug: return PetDrive.TendFarm;
                case DeedKind.ToiletSand: return PetDrive.Toilet;
                default: return PetDrive.None;   // đi bậy trên cỏ: không thành nếp tốt
            }
        }

        /// <summary>Tập tính vườn ứng với nếp nào (HabitService hỏi: quen làm giờ này chưa).</summary>
        public static PetDrive DriveOf(HabitKind k)
        {
            switch (k)
            {
                case HabitKind.HideBush: return PetDrive.HideBush;
                case HabitKind.WaterCrops:
                case HabitKind.CatchBug:
                case HabitKind.SowSeeds:
                case HabitKind.HarvestCrops: return PetDrive.TendFarm;
                default: return PetDrive.None;
            }
        }

        /// <summary>Bé đã quen làm tập tính này vào lúc này chưa (0..1, nếp mạnh nhất trong các mốc đang đúng).</summary>
        public float HabitPull(HabitKind k)
        {
            PetDrive d = DriveOf(k);
            RecallData r = Recall;
            PetData p = _pets.Current;
            if (d == PetDrive.None || r == null || p == null) return 0f;
            DateTime now = _time.UtcNow;
            float best = 0f;
            foreach (HabitCue cue in RecallRules.CuesNow(Context(p, now), r, now)) best = Math.Max(best, RecallRules.HabitStrength(r, cue, d));
            return best;
        }

        /// <summary>
        /// Bé vừa tự làm 1 việc trong vườn: nhớ thành nếp (giờ này hay làm việc này), cảm giác (vui / ngượng), nhật ký, sống theo hệ
        /// (trốn bụi = Bóng tối, tưới rau = Nước, bắt sâu = Lửa, tự ra góc cát = Thép nề nếp).
        /// </summary>
        private void OnDeed(DeedKind k)
        {
            RecallData r = Recall;
            PetData p = _pets.Current;
            if (r == null || p == null) return;
            DateTime now = _time.UtcNow;
            PetDrive d = DriveOf(k);
            if (d != PetDrive.None)
                foreach (HabitCue cue in RecallRules.CuesNow(Context(p, now), r, now))
                {
                    if (cue == HabitCue.PlayerHere && k != DeedKind.FoundInBush) continue;
                    Practice(r, cue, d, now, k == DeedKind.FoundInBush ? 1f : 0.7f);
                }
            switch (k)
            {
                case DeedKind.HideBush:
                    Feel(Stimulus.SelfPlayed, 0.3f, "spot:bush");
                    Live(AdultForm.Shadow, _cfg.LivedPerDrive * 0.5f);
                    Jot("Mình chui vào bụi cây trốn, chẳng ai thấy mình hết");
                    break;
                case DeedKind.FoundInBush:
                    Feel(Stimulus.Played, 0.55f, "player");
                    RecallRules.Learn(r, "spot:bush", 0.4f, Today);
                    Live(AdultForm.Shadow, _cfg.LivedPerDrive * 0.5f);
                    Attention(now);
                    Jot("Mình trốn trong bụi mà bạn tìm ra liền, trốn tìm vui ghê");
                    break;
                case DeedKind.WaterCrops:
                    Feel(Stimulus.SelfPlayed, 0.35f, "spot:" + (int)PetSpot.Farm);
                    Live(AdultForm.Water, _cfg.LivedPerDrive * 0.6f);
                    Jot("Mình ngậm lá sen ra ao múc nước tưới rau giúp bạn");
                    break;
                case DeedKind.CatchBug:
                    Feel(Stimulus.SelfPlayed, 0.35f, "spot:" + (int)PetSpot.Farm);
                    Live(AdultForm.Fire, _cfg.LivedPerDrive * 0.5f);
                    Jot("Mình bắt được con sâu đang gặm lá rau");
                    break;
                case DeedKind.ToiletSand:
                    Live(AdultForm.Steel, _cfg.LivedPerDrive * 0.4f);
                    if (Chance(0.4)) Jot("Mình tự ra góc cát đi vệ sinh rồi cào cát lấp lại");
                    break;
                case DeedKind.ToiletGrass:
                    RecallRules.Perceive(r, Stimulus.SelfPlayed, -0.1f, now);
                    break;
            }
        }


        public InstinctConfig Config => _cfg;

        /// <summary>Bé "nói" 1 lần (câu LLM hoặc chỉ kêu): App nối vào BrainService.Voice. null = im.</summary>
        public Action<PetLine> Speak { get; set; }

        /// <summary>Câu bộ não LLM nghĩ sẵn cho 1 lúc (App nối BrainService.TakeThought). null / hết câu = bé chỉ kêu.</summary>
        public Func<MindCue, string> Thought { get; set; }

        /// <summary>Đang mưa không (App nối WeatherService.Now.Raining).</summary>
        public Func<bool> Raining { get; set; }

        /// <summary>
        /// Phase 27: bé đang trông chờ chủ làm gì (BrainService.Expecting: quanh giờ quen đã chắc, bé tin chủ, chưa quen tự lo).
        /// Bé ra chỗ đó ngồi chờ từ trước. null = không nối.
        /// </summary>
        public Func<OwnerAct?> Expecting { get; set; }

        /// <summary>Dạo cùng bé mốc 5: bạn dẫn bé đi dạo được lúc này không (đủ sức, đã mở). Không thì bé không ra cổng chờ.</summary>
        public Func<bool> CanWalk { get; set; }

        /// <summary>Mưa to cỡ nào 0..1 (WeatherService.Now.Rain01). null = mưa thì coi là mưa rào.</summary>
        public Func<float> RainAmount { get; set; }

        /// <summary>Nắng gắt cỡ nào 0..1 (WeatherService.SunHeatNow). null = không tính nắng.</summary>
        public Func<float> SunHeat { get; set; }

        /// <summary>Cây trong vườn (trú mưa / nằm râm dưới tán). null = chỉ có nhà ngủ.</summary>
        public Func<IReadOnlyList<TreeSpot>> Trees { get; set; }

        /// <summary>Lông bé đang ướt 0..1 (View nối PetWetness.Any). null = khô.</summary>
        public Func<float> FurWet { get; set; }

        /// <summary>Bé đang chọn gì khi mưa / khi nắng gắt (bảng DEV, test).</summary>
        public RainPick RainMood => _rainPick;
        public SunPick SunMood => _sunPick;

        /// <summary>Vườn có ghế gỗ không (bé thích ngủ trưa trên ghế thì ra ghế).</summary>
        public Func<bool> HasBench { get; set; }

        /// <summary>Bé đang ở vườn (đang hiện trên màn hình): mới tính "bạn bỏ rơi bé".</summary>
        public Func<bool> InGarden { get; set; }

        /// <summary>Có bộ não LLM để hỏi tâm trạng không (App nối BrainService.MindReady). null / false = luật tự chọn.</summary>
        public Func<bool> MindAvailable { get; set; }

        /// <summary>Phase 26: cộng điểm tập tính đã sống theo hệ (App nối EvolutionService.AddLived). null = không ghi.</summary>
        public Action<AdultForm, float> Lived { get; set; }

        /// <summary>Brain thêm 1: bé đón bạn kiểu gì lần ghé này (BrainService chọn theo độ tin + bạn vắng bao lâu).</summary>
        public Func<WelcomeKind> Welcome { get; set; }

        /// <summary>Nhờ LLM viết 1 câu bé tự nói về chuyện lúc này (false = không có LLM / bận: bé chỉ kêu).</summary>
        public Func<string, VoiceMood, bool> SayMoment { get; set; }

        /// <summary>Bé đang đón bạn kiểu gì (test + bảng DEV).</summary>
        public WelcomeKind WelcomeNow => _welcome;

        private void Live(AdultForm f, float points)
        {
            if (points > 0f) Lived?.Invoke(f, points);
        }

        /// <summary>Trí nhớ của bé hiện tại (null = chưa có thú).</summary>
        public RecallData Recall
        {
            get
            {
                PetData p = _pets.Current;
                if (p == null) return null;
                if (p.Brain == null) p.Brain = BrainRules.NewBrain(p.Hidden, PetService.SpeciesOf(p));
                RecallData r = p.Brain.Recall ?? (p.Brain.Recall = new RecallData());
                if (!r.Quirks.Set) r.Quirks = RecallRules.Seed(p.Hidden?.Seed ?? 1U, p.Hidden?.Personality ?? Personality.Calm);
                return r;
            }
        }

        private Manner _manner;
        private DateTime _mannerUtc;

        /// <summary>G109: dáng điệu riêng của bé lúc này (tính lại mỗi 2 giây: não đổi thì đổi theo). null = chưa có thú.</summary>
        public Manner Manner
        {
            get
            {
                if (_pets.Current == null) return _manner = null;
                DateTime now = _time.UtcNow;
                if (_manner != null && Math.Abs((now - _mannerUtc).TotalSeconds) < 2) return _manner;
                _mannerUtc = now;
                if (Recall == null) return null;
                return _manner = MannerRules.Of(_pets.Brain, (int)(_pets.Current.Growth?.Stage ?? EvolutionStage.Baby));
            }
        }

        /// <summary>Não vừa đổi hẳn (bé mới, bảng DEV): tính lại dáng điệu ngay.</summary>
        public void RefreshManner() => _manner = null;

        /// <summary>G109: bé vừa gặp 1 lúc có thể thành nết riêng (RitualService nghe).</summary>
        public Action<RitualCue> Moment { get; set; }

        /// <summary>Tâm trạng đang có hiệu lực (null = chưa có / hết hạn).</summary>
        public Mindset CurrentMindset
        {
            get
            {
                Mindset m = Recall?.Mindset;
                return m != null && _time.UtcNow < m.UntilUtc ? m : null;
            }
        }

        /// <summary>Việc gần nhất lớp phản ứng chọn (bảng DEV / test).</summary>
        public PetDrive LastDrive { get; private set; }

        private DateTime _waitWalkUntil;

        /// <summary>Dạo cùng bé mốc 5: bé đang ra cổng / ngồi ở cổng chờ đi dạo (bạn chạm bé là đi luôn).</summary>
        public bool WaitingForWalk => LastDrive == PetDrive.WaitWalk && _time.UtcNow < _waitWalkUntil;

        private DateTime LocalNow => _toLocal(_time.UtcNow);
        private string Today => BrainRules.DayKey(LocalNow);

        public void Reset()
        {
            _manner = null;
            _lastDrive.Clear();
            _arrivedUtc = DateTime.MinValue;
            _greeted = true;
            _welcome = WelcomeKind.None;
            _strokes = 0;
            LastDrive = PetDrive.None;
            _resolved = PetDrive.None;
        }

        // ------------------------------------------------------------------ cảm nhận

        /// <summary>Bạn vừa vào vườn (mở game / quay lại app): bé muốn ra đón (nếu tin bạn).</summary>
        public void BeginVisit()
        {
            RecallData r = Recall;
            if (r == null) return;
            DateTime now = _time.UtcNow;
            Daily(r, now);
            _arrivedUtc = now;
            _greeted = false;
            _welcome = Welcome?.Invoke() ?? WelcomeKind.None;
            _welcomeStep = 0;
            _madeUp = false;
            _welcomeUntil = now.AddMinutes(_cfg.WelcomeWindowMinutes);
            _sulkUntil = now.AddMinutes(_cfg.SulkMinutes);
            if (_welcome != WelcomeKind.None) _greeted = true;   // cách đón riêng thay cho chào thường
            float trust = RecallRules.Affinity(r, "player");
            RecallRules.Perceive(r, Stimulus.PlayerArrived, 0.3f + 0.5f * trust, now);
            Practice(r, RecallRules.CueOfHour(LocalNow.Hour), PetDrive.GreetPlayer, now, 0.6f);   // giờ bạn hay ghé: bé ngóng sẵn
            Attention(now);
        }

        /// <summary>PetBrain báo điều bạn vừa làm với bé (chạm lúc ngủ, gọi, bế, đánh thức).</summary>
        public void Sense(Stimulus s)
        {
            RecallData r = Recall;
            if (r == null) return;
            DateTime now = _time.UtcNow;
            Quirks q = r.Quirks;
            switch (s)
            {
                case Stimulus.WokenByPlayer:
                    Feel(Stimulus.WokenByPlayer, -0.45f - 0.3f * q.Napper, "act:wake");
                    Jot("Đang ngủ ngon thì bị đánh thức, mình hơi dỗi");
                    RecallRules.Learn(r, "player", -0.15f, Today);
                    break;
                case Stimulus.Nudged: Feel(Stimulus.Nudged, -0.1f, null); break;
                case Stimulus.Carried: Feel(Stimulus.Carried, 0.5f * q.Social - 0.35f * q.Wary, "act:carry"); break;
                case Stimulus.Called:
                    RecallRules.Perceive(r, Stimulus.Called, 0.2f, now);
                    break;
                default: Feel(s, 0f, null); break;
            }
            Attention(now);
        }

        private void OnCare(CareDone e)
        {
            RecallData r = Recall;
            PetData p = _pets.Current;
            if (r == null || p == null || e.Result != CareResult.Ok) return;
            DateTime now = _time.UtcNow;
            HabitCue hour = RecallRules.CueOfHour(LocalNow.Hour);
            Quirks q = r.Quirks;
            switch (e.Kind)
            {
                case CareKind.Feed:
                    bool onTime = RecallRules.HabitStrength(r, hour, PetDrive.WaitFood) >= RecallRules.HabitNoteAt;
                    r.LastMealUtc = now;
                    Feel(Stimulus.Fed, 0.6f, "player");
                    MakeUp();
                    if (onTime) Jot("Đúng giờ là có cơm, bạn nhớ giờ ăn của mình ghê");
                    RecallRules.Learn(r, "spot:" + (int)PetSpot.FoodHut, 0.5f, Today);
                    Practice(r, hour, PetDrive.WaitFood, now);   // bạn hay cho ăn giờ này: tới giờ là bé ngóng
                    Attention(now);
                    break;
                case CareKind.Bathe:
                {
                    r.LastBathUtc = now;
                    float v = 1.2f * q.WaterLove - 0.45f + (p.Needs.Hygiene < 40f ? 0.15f : 0f);
                    Feel(Stimulus.Bathed, v, "act:bath");
                    if (v > 0.2f) Jot("Được tắm mát, mình nghịch nước vui lắm");
                    else if (v < -0.2f) Jot("Bị tắm... mình sợ nước muốn khóc luôn");
                    RecallRules.Learn(r, "spot:" + (int)PetSpot.Pond, v, Today);
                    if (v > 0.1f) Practice(r, hour, PetDrive.VisitPond, now, v);
                    if (v > 0.1f) Live(AdultForm.Water, _cfg.LivedBath * Math.Min(1f, v));   // thích tắm: nghiêng hệ Nước
                    Attention(now);
                    break;
                }
                case CareKind.Pet:
                case CareKind.Wipe:
                    OnStroke(r, now);
                    break;
                case CareKind.Towel:   // tắm xong được bạn lau khô (17/12): ấm áp, thương bạn thêm, lần sau dạn nước hơn chút
                    OnStroke(r, now);
                    RecallRules.Learn(r, "spot:" + (int)PetSpot.Pond, 0.12f, Today);
                    Jot("Tắm xong bạn lấy khăn lau khô cho mình, ấm ơi là ấm");
                    break;
                case CareKind.Sleep:
                    Feel(Stimulus.Napped, 0.2f, null);
                    if (r.LastMealUtc != default && (now - r.LastMealUtc).TotalMinutes < 30)
                        Practice(r, HabitCue.AfterMeal, PetDrive.Nap, now, 0.8f);   // ăn no là ngủ (nếp riêng của từng bé)
                    Practice(r, hour, PetDrive.Nap, now, 0.5f);
                    break;
                case CareKind.Wake:
                    Moment?.Invoke(RitualCue.AfterWake);
                    break;
                default:
                    Attention(now);
                    break;
            }
        }

        private void OnStroke(RecallData r, DateTime now)
        {
            if ((now - _strokeStartUtc).TotalSeconds > 25) { _strokes = 0; _strokeStartUtc = now; }
            _strokes++;
            float clingy = Trait(TraitKind.Clingy);
            float tolerance = _cfg.StrokeTolerance + _cfg.StrokeToleranceClingy * clingy * (0.5f + r.Quirks.Social);
            float v = _strokes > tolerance ? -0.5f : 0.35f + 0.4f * clingy;
            Feel(Stimulus.Petted, v, "act:pet");
            if (v > 0f && _strokes == 3) Jot("Được bạn vuốt ve, mình sướng tít mắt");
            if (v > 0f) MakeUp();
            if (v > 0f) RecallRules.Learn(r, "player", 0.5f, Today);
            if (v > 0f) Live(AdultForm.Light, _cfg.LivedStroke);   // quấn bạn, thích được vuốt
            Attention(now);
        }

        private void OnPlay(PlayKind k)
        {
            RecallData r = Recall;
            if (r == null) return;
            DateTime now = _time.UtcNow;
            bool self = k == PlayKind.SelfPlay || k == PlayKind.Butterfly;
            r.LastPlayUtc = now;
            Feel(self ? Stimulus.SelfPlayed : Stimulus.Played, 0.35f + 0.4f * Trait(TraitKind.Playful), self ? null : "player");
            RecallRules.Learn(r, "toy:" + (int)k, 0.3f + 0.5f * Trait(TraitKind.Playful), Today);
            int fav = FavoriteRules.FavoriteToy(r);
            if (fav >= 0 && fav != r.FavToy)   // Brain thêm 3: bé nhận ra mình mê trò này nhất
            {
                r.FavToy = fav;
                Jot("Mình mê " + FavoriteRules.ToyName(fav) + " nhất");
                BrainData b = _pets.Current?.Brain;
                if (b != null) BrainRules.Remember(b, "Mình mê " + FavoriteRules.ToyName(fav) + " nhất", Today, 2);
                SayMoment?.Invoke(FavoriteRules.ToyFacts(fav), VoiceMood.Happy);
            }
            Live(AdultForm.Fire, _cfg.LivedPlay * (self ? 0.6f : 1f));   // hiếu động, mê vờn
            if (!self)
            {
                Jot("Chơi với bạn vui quá trời");
                Practice(r, RecallRules.CueOfHour(LocalNow.Hour), PetDrive.WatchPlayer, now, 0.6f);   // hay được chơi giờ này: ra ngóng bạn
                Attention(now);
            }
        }

        private void OnFood(string key, string name, int value)
        {
            RecallData r = Recall;
            PetData p = _pets.Current;
            if (r == null || p == null) return;
            DateTime now = _time.UtcNow;
            r.LastMealUtc = now;
            float taste = RecallRules.Taste(p.Hidden?.Seed ?? 1U, key);
            Association before = RecallRules.Bond(r, key);
            float was = before?.Affinity ?? 0f;
            int seen = before?.Count ?? 0;
            Feel(taste > 0.45f ? Stimulus.FedFavorite : Stimulus.Ate, taste, key, value);
            RecallRules.Learn(r, "player", 0.25f + 0.25f * Math.Max(0f, taste), Today);
            Attention(now);
            if (name != null && taste > 0.45f) Jot("Được ăn " + name.ToLowerInvariant() + ", ngon ơi là ngon");
            else if (name != null && taste < -0.15f) Jot("Phải ăn " + name.ToLowerInvariant() + ", không hợp khẩu vị mình lắm");
            if (name == null || seen < 2) return;   // ăn vài lần mới biết mình mê hay chê
            if (was > 0.4f) Voice(null, VoiceMood.Happy);   // món mình mê: kêu vui
            else if (was < -0.15f) Voice(null, VoiceMood.Grumble);   // lại món mình chê: cằn nhằn
        }

        /// <summary>Ghi 1 điều vừa xảy ra + bé học cảm giác với `key` (null = chỉ nhớ tạm).</summary>
        private void Feel(Stimulus s, float valence, string key, int value = -1)
        {
            RecallData r = Recall;
            if (r == null) return;
            DateTime now = _time.UtcNow;
            RecallRules.Perceive(r, s, valence, now, value);
            if (key != null)
            {
                Association a = RecallRules.Learn(r, key, valence, Today);
                NoteBond(a);
            }
            if (valence >= 0.3f && _hasPos) LearnPlace(r, s, valence);   // Brain thêm 3: chỗ bé hay vui thành chỗ yêu thích
            RitualCue? moment = MomentCue(s, valence);
            if (moment.HasValue) Moment?.Invoke(moment.Value);
            Felt?.Invoke(s, valence, RecallRules.Bond(r, key));   // G104: bé nghĩ gì về việc vừa xảy ra
        }

        // ------------------------------------------------------------------ Brain thêm 3: chỗ + trò yêu thích

        private Vector2 _petPos;
        private bool _hasPos;

        private static RitualCue? MomentCue(Stimulus s, float valence)
        {
            switch (s)
            {
                case Stimulus.Fed: case Stimulus.Ate: case Stimulus.FedFavorite: return RitualCue.AfterMeal;
                case Stimulus.Petted: return valence > 0f ? RitualCue.AfterPet : (RitualCue?)null;
                case Stimulus.Bathed: return RitualCue.AfterBath;
                case Stimulus.Played: return RitualCue.AfterPlay;
                case Stimulus.RainStarted: return RitualCue.Rain;
                case Stimulus.Won: return RitualCue.Won;
                default: return null;
            }
        }

        private static string MomentOf(Stimulus s)
        {
            switch (s)
            {
                case Stimulus.Petted: return "được bạn vuốt ve";
                case Stimulus.Played: return "chơi với bạn";
                case Stimulus.SelfPlayed: return "tự chơi vui ơi là vui";
                case Stimulus.FedFavorite: return "được ăn món khoái";
                case Stimulus.Called: return "được bạn khen";
                default: return null;
            }
        }

        private void LearnPlace(RecallData r, Stimulus s, float joy)
        {
            if (s == Stimulus.Ate || s == Stimulus.Fed) joy *= 0.4f;   // ăn thì luôn ở chòi ăn: tính ít
            PlaceMemory chosen = FavoriteRules.Learn(r, _petPos, Math.Min(1f, joy), MomentOf(s), Today);
            if (chosen == null) return;
            string place = PlaceName(chosen);
            Jot("Mình chọn " + place + " làm chỗ yêu thích của mình");
            BrainData b = _pets.Current?.Brain;
            if (b != null) BrainRules.Remember(b, "Mình chọn " + place + " làm chỗ yêu thích", Today, 2);
        }

        /// <summary>Tên chỗ yêu thích cho dễ hiểu (theo khu gần, gốc cây, bãi cỏ).</summary>
        public string PlaceName(PlaceMemory m)
        {
            var at = new Vector2(m.X, m.Y);
            int zone = 0;
            float best = 3f;
            foreach (GardenZone z in _layout.Zones)
            {
                float d = Vector2.Distance(z.UsePoint, at);
                if (d < best && FavoriteZone(z.Type)) { best = d; zone = (int)z.Type; }
            }
            TreeSpot tree = WeatherComfort.NearestTree(at, Trees?.Invoke());
            bool under = tree != null && Vector2.Distance(new Vector2(tree.Base.X, tree.Base.Z), at) < tree.TrunkRadius + 2.2f;
            return FavoriteRules.PlaceName(zone, under);
        }

        private static bool FavoriteZone(ZoneType t) =>
            t == ZoneType.FoodHut || t == ZoneType.Pond || t == ZoneType.Bed || t == ZoneType.Bench || t == ZoneType.Farm ||
            t == ZoneType.TrainingGround && Features.TrainingGround;

        /// <summary>Chỗ yêu thích hiện tại (null = chưa có).</summary>
        public PlaceMemory FavoritePlace => FavoriteRules.Favorite(Recall);

        /// <summary>Trò bé mê nhất (PlayKind), -1 = chưa có.</summary>
        public int FavoriteToy => FavoriteRules.FavoriteToy(Recall);

        /// <summary>Bé thích gì (cho LLM biết khi viết lời bé): chỗ yêu thích, trò mê nhất.</summary>
        public List<string> FavoriteLikes()
        {
            var likes = new List<string>();
            PlaceMemory m = FavoritePlace;
            if (m != null) likes.Add(PlaceName(m));
            string toy = FavoriteRules.ToyName(FavoriteToy);
            if (toy != null) likes.Add(toy);
            return likes;
        }

        private InstinctChoice FavSpotChoice(RecallData r, bool usual)
        {
            PlaceMemory m = FavoriteRules.Favorite(r);
            if (m == null) return null;
            string place = PlaceName(m);
            if (r.FavSpotToldDay != Today && SayMoment != null && SayMoment(FavoriteRules.SpotFacts(place, m.Moment), VoiceMood.Content))
                r.FavSpotToldDay = Today;   // mỗi ngày nói 1 lần vì sao thích chỗ này (LLM viết)
            else if (Chance(0.5)) Jot("Mình ra " + place + " nằm, chỗ ruột của mình");
            return new InstinctChoice
            {
                Drive = PetDrive.FavSpot, Target = _layout.Clamp(Near(new Vector2(m.X, m.Y), 0.4f), 0.6f), Linger = _cfg.FavSpotLinger,
                Pose = Chance(0.5) ? IdleAct.RollOver : IdleAct.Sit,
                Voice = usual && Chance(0.4) ? VoiceMood.Content : (VoiceMood?)null,
            };
        }

        /// <summary>Lặp lại 1 nếp (xem RecallRules.Practice); đủ mạnh thì bé ghi thành ký ức + nói ra 1 lần.</summary>
        private bool Practice(RecallData r, HabitCue cue, PetDrive d, DateTime now, float weight = 1f)
        {
            if (!RecallRules.Practice(r, cue, d, now, Today, weight)) return false;
            NoteHabit(RecallRules.HabitOf(r, cue, d));
            return true;
        }

        private void Attention(DateTime now)
        {
            RecallData r = Recall;
            if (r != null) r.LastAttentionUtc = now;
        }

        // ------------------------------------------------------------------ chọn việc

        /// <summary>
        /// Bé rảnh tự quyết: lớp phản ứng có muốn làm gì không. Phản xạ trước (đón bạn, cáu khi bị đánh thức, vuốt quá tay thì bỏ đi,
        /// mưa thì trú), rồi chấm điểm theo thói quen + tâm trạng + nét riêng. null = để PetBrain làm như thường.
        /// </summary>
        public InstinctChoice Choose(Vector2 petPos)
        {
            RecallData r = Recall;
            PetData p = _pets.Current;
            if (r == null || p == null || p.IsSleeping) return null;
            _petPos = petPos;
            _hasPos = true;
            DateTime now = _time.UtcNow;
            Daily(r, now);
            RenewMindset(r, now);
            InstinctChoice c = Reflex(r, p, petPos, now) ?? Resolved(r, p, petPos, now) ?? Habitual(r, p, petPos, now);
            if (c == null) return null;
            Followed?.Invoke(c);   // trước khi ghi nếp: lý do tính từ não lúc bé quyết
            _lastDrive[c.Drive] = now;
            LastDrive = c.Drive;
            if (c.Drive == PetDrive.WaitWalk) _waitWalkUntil = now.AddSeconds(c.Linger + 30f);   // đường ra cổng + ngồi chờ
            AdultForm lived = ElementOf(c.Drive);
            if (lived != AdultForm.None && !c.Weather) Live(lived, _cfg.LivedPerDrive);   // bé tự sống theo hệ đó
            else if (lived != AdultForm.None && (!_livedWeather.TryGetValue(c.Drive, out DateTime lw) || (now - lw).TotalMinutes >= _cfg.LivedWeatherGapMinutes))
            {
                _livedWeather[c.Drive] = now;   // mưa / nắng kéo dài: điểm tập tính tính thưa, không dồn
                Live(lived, c.Drive == PetDrive.Shade ? _cfg.LivedShade : c.Drive == PetDrive.RainPlay ? _cfg.LivedRain : _cfg.LivedPerDrive);
            }
            // bé tự làm lúc này: nếp mạnh thêm chút (thói quen tự nuôi lớn, nên mỗi bé dần khác nhau)
            foreach (HabitCue cue in RecallRules.CuesNow(Context(p, now), r, now))
            {
                if (cue == HabitCue.PlayerHere && c.Drive != PetDrive.GreetPlayer) continue;
                Practice(r, cue, c.Drive, now, 0.4f);
            }
            if (c.Voice.HasValue) Voice(c.Cue, c.Voice.Value);
            return c;
        }

        /// <summary>
        /// Mốc 5: chủ nói với bé. Bé đã hiểu "lại đây" (hoặc nhận ra tên mình khi được gọi) thì lượt tới chạy lại chỗ chủ;
        /// lời khen / thương / mắng thành cảm giác (bé nhớ chủ nói với mình thế nào).
        /// </summary>
        private void OnTalked(OwnerSaid s)
        {
            if (s.Understood && s.Intent == ChatIntent.Command && s.Command == ChatCommand.Come || s.CalledPet && s.KnowsName && s.Intent == ChatIntent.Talk)
                _calledUtc = _time.UtcNow;
            if (s.Understood && s.Intent == ChatIntent.Command && s.Command == ChatCommand.Sit)
            {
                _sitUtc = _time.UtcNow;   // "ngồi xuống": bé ngồi ngay tại chỗ, nhìn bạn
                _calledUtc = DateTime.MinValue;
            }
            if (!s.Understood) return;
            if (s.Intent == ChatIntent.Praise || s.Intent == ChatIntent.Love)
            {
                Feel(Stimulus.Called, 0.5f, "player");
                MakeUp();
            }
            else if (s.Intent == ChatIntent.Scold) Feel(Stimulus.Called, -0.4f, "player");
        }

        private InstinctChoice Reflex(RecallData r, PetData p, Vector2 petPos, DateTime now)
        {
            Quirks q = r.Quirks;
            // -1) Brain thêm 1: bạn vừa quay lại sau khi vắng lâu (bé dỗi thì gọi cũng không thèm lại)
            InstinctChoice welcome = WelcomeChoice(petPos, now);
            if (welcome != null) return welcome;
            // 0) chủ gọi (bé đã hiểu): chạy lại
            if ((now - _calledUtc).TotalSeconds < 30)
            {
                _calledUtc = DateTime.MinValue;
                BrainData brain = p.Brain;   // Brain thêm 4: bé bạo dạn chạy ào tới sát bạn, bé nhút nhát lại gần dè dặt, ngồi cách xa
                if (TreatmentRules.Timid(brain)) return Front(petPos, PetDrive.GreetPlayer, 2.8f, _cfg.GreetLinger, IdleAct.Sit, false, VoiceMood.Surprise);
                if (TreatmentRules.Bold(brain)) return Front(petPos, PetDrive.GreetPlayer, 1.0f, _cfg.GreetLinger, IdleAct.TailFlick, true, VoiceMood.Happy);
                return Front(petPos, PetDrive.GreetPlayer, 1.6f, _cfg.GreetLinger, IdleAct.TailFlick, true, null);
            }
            // 0b) chủ bảo "ngồi xuống" (bé đã hiểu): ngồi ngay tại chỗ, nhìn bạn một lúc
            if ((now - _sitUtc).TotalSeconds < 30)
            {
                _sitUtc = DateTime.MinValue;
                return new InstinctChoice
                {
                    Drive = PetDrive.WatchPlayer, Target = petPos, Linger = _cfg.SitLinger, LookAtPlayer = true, Pose = IdleAct.Sit,
                    Poses = new[] { IdleAct.Sit, IdleAct.TailFlick, IdleAct.Sit },
                };
            }
            // 1) vuốt quá tay / vừa bị đánh thức mà khó chịu: bỏ ra chỗ khác ngồi liếm lông
            DateTime? woke = RecallRules.Last(r, Stimulus.WokenByPlayer);
            bool grumpyWake = woke.HasValue && (now - woke.Value).TotalSeconds < 90 && Ready(PetDrive.Sulk, _cfg.SulkCooldown, now);
            bool overPetted = _strokes > 0 && (now - _strokeStartUtc).TotalSeconds < 40 && RecentValence(r, Stimulus.Petted, now) < -0.2f &&
                              Ready(PetDrive.Sulk, _cfg.SulkCooldown, now);
            if (grumpyWake || overPetted)
            {
                _strokes = 0;
                if (overPetted) Jot("Bạn vuốt hơi nhiều, mình phải lánh đi một chút");
                return Away(petPos, PetDrive.Sulk, _cfg.SulkLinger, IdleAct.Groom,
                            VoiceMood.Grumble);   // bị đánh thức / vuốt quá nhiều: gừ cằn nhằn
            }
            // 2) mưa: bộ não chọn trú hay ra chơi (WeatherComfort); chọn trú thì vào trú trước cả việc ra đón bạn
            bool raining = Raining?.Invoke() ?? false;
            if (!raining) ResetRain();
            RainPick rain = raining ? RainMoodNow(r, p, now) : RainPick.None;
            if (rain == RainPick.Shelter && Ready(PetDrive.Shelter, _cfg.RainShelterCooldown, now))
            {
                InstinctChoice shelter = ShelterChoice(q, petPos);
                if (shelter != null) return shelter;
            }
            // 3) bạn vừa tới: ra đón (tin bạn thì chạy ra, chưa tin thì đứng xa nhìn)
            if (!_greeted && (now - _arrivedUtc).TotalSeconds < _cfg.GreetWindowSeconds)
            {
                _greeted = true;
                float trust = RecallRules.Affinity(r, "player");
                if (trust < -0.2f || q.Wary > 0.75f && trust < 0.2f)
                {
                    Jot("Bạn tới, mình đứng xa nhìn một chút đã");
                    return Front(petPos, PetDrive.WatchPlayer, 4.5f, _cfg.WatchLinger, IdleAct.Sit, false, null);
                }
                bool eager = trust > 0.35f || q.Social > 0.6f;
                Jot(eager ? "Bạn vừa tới là mình chạy ra đón liền" : "Bạn tới rồi, mình ra chào một cái");
                return Front(petPos, PetDrive.GreetPlayer, 1.8f, _cfg.GreetLinger, IdleAct.TailFlick, eager, null);
            }
            // 3b) sắp tới giờ quen của bạn (bé đã chắc + tin bạn): ra chỗ đó ngồi chờ từ trước, nhìn bạn (lời nhắc do BrainService nói)
            OwnerAct? want = Expecting?.Invoke();
            if (want.HasValue)
            {
                InstinctChoice wait = ExpectChoice(want.Value, petPos, now);
                if (wait != null) return wait;
            }
            // 4) bạn ở đây mà lâu rồi không đoái hoài: bé thích gần bạn thì tới ngồi trước mặt ngóng
            bool here = InGarden?.Invoke() ?? true;
            if (here && r.LastAttentionUtc != default && (now - r.LastAttentionUtc).TotalMinutes > _cfg.IgnoredMinutes &&
                (now - _ignoredSaidUtc).TotalMinutes > _cfg.IgnoredMinutes)
            {
                _ignoredSaidUtc = now;
                RecallRules.Perceive(r, Stimulus.Ignored, -0.15f - 0.2f * q.Social, now);
                Felt?.Invoke(Stimulus.Ignored, -0.15f - 0.2f * q.Social, null);   // bé thích gần người thấy tủi, bé độc lập thì thôi
                if (q.Social > 0.5f) Jot("Bạn bận quá, mình ngồi chờ hoài");
                if (q.Social + Trait(TraitKind.Clingy) * 0.5f > 0.55f && Ready(PetDrive.WatchPlayer, _cfg.WatchCooldown, now))
                    return Front(petPos, PetDrive.WatchPlayer, 2.2f, _cfg.WatchLinger, IdleAct.Sit, false, VoiceMood.Ask);
            }
            // 5) chơi dưới mưa / nắng gắt: tìm râm, phơi nắng, chạy nhảy ngoài nắng (theo bộ não)
            if (rain == RainPick.PlayInRain && Ready(PetDrive.RainPlay, _cfg.RainPlayCooldown, now) && Chance(_cfg.RainPlayReflexChance))
                return RainPlayChoice(petPos);
            if (!raining) return SunReflex(r, p, petPos, now);
            return null;
        }

        // ------------------------------------------------------------------ ngủ ở đâu (Dat 25/12)

        /// <summary>Cỏ phẳng / cây / đồ đạc thật của vườn (GardenScene đặt khi dựng xong). null = chỉ biết bố cục khu.</summary>
        public SleepGround Ground { get; set; }

        private SleepGround _plainGround;
        private SleepGround Lawn => Ground ?? (_plainGround ?? (_plainGround = new SleepGround(_layout)));

        /// <summary>Chỗ đứng trước ghế gỗ. null = chưa có ghế.</summary>
        public Func<Vector2?> BenchStand { get; set; }

        private DateTime _rainedOutUtc = DateTime.MinValue;

        /// <summary>
        /// Bé buồn ngủ thì nằm đâu: trời (mưa tìm chỗ che, nắng gắt tìm bóng râm), độ mệt (mệt lả thì nằm gần), nét riêng (mê ghế / mê cỏ),
        /// chỗ yêu thích, và chỗ quen ngủ ngon ("nap:*" trong trí nhớ dài hạn). Không bao giờ trả về chòi.
        /// </summary>
        public SleepSpot ChooseSleep(Vector2 petPos)
        {
            SleepSpot s = PickSleep(petPos);
            if (s.Place != SleepPlace.None && Chance(0.5)) Jot("Mình nằm ngủ một giấc " + SleepSpots.Where(s.Place));
            return s;
        }

        private SleepSpot PickSleep(Vector2 petPos)
        {
            RecallData r = Recall;
            PetData p = _pets.Current;
            if (p == null) return default;
            HealthStage h = p.Health != null ? p.Health.Stage : HealthStage.Healthy;
            PlaceMemory fav = FavoriteRules.Favorite(r);
            var m = new SleepMind
            {
                PetPos = petPos, Energy = p.Needs.Energy,
                Raining = Raining?.Invoke() ?? false, SunHeat = SunHeat?.Invoke() ?? 0f,
                Ill = HealthRules.IsIll(h),
                BenchLover = r?.Quirks != null && r.Quirks.NapSpot == 1,
                Bench = BenchStand?.Invoke(),
                Favorite = fav != null ? new Vector2(fav.X, fav.Y) : (Vector2?)null,
                Liking = place => RecallRules.Affinity(r, NapKey(place)),
            };
            return SleepSpots.Choose(m, Lawn, _rng);
        }

        public static string NapKey(SleepPlace place) => "nap:" + (int)place;

        /// <summary>Đang ngủ ngoài trời: mưa ướt thì trả chỗ khô để ngủ tiếp (mỗi cơn mưa tối đa 1 lần / 5 phút, không chạy đi chạy lại). null = cứ ngủ.</summary>
        public SleepSpot? SleepDisturbed(SleepSpot now)
        {
            if (!SleepSpots.RainedOut(now.Place, now.At, Raining?.Invoke() ?? false, Lawn)) return null;
            DateTime t = _time.UtcNow;
            if ((t - _rainedOutUtc).TotalMinutes < 5) return null;
            SleepSpot dry = PickSleep(now.At);
            if (dry.Place == SleepPlace.None) return null;
            _rainedOutUtc = t;
            RecallData r = Recall;
            if (r != null) NoteBond(RecallRules.Learn(r, NapKey(now.Place), -0.4f, Today));   // bị ướt: lần sau ngại chỗ này hơn chút
            Jot("Đang ngủ thì mưa rơi ướt lông, mình chạy vào chỗ khô ngủ tiếp");
            return dry;
        }

        /// <summary>Ngủ đủ giấc rồi tự dậy: chỗ này ngủ ngon, lần sau thích hơn (lâu dần thành chỗ ngủ quen của riêng bé).</summary>
        public void SleptWell(SleepPlace place)
        {
            RecallData r = Recall;
            if (r == null || place == SleepPlace.None || place == SleepPlace.Hut) return;   // chòi do bạn bảo vào, không phải bé chọn
            NoteBond(RecallRules.Learn(r, NapKey(place), 0.5f, Today));
        }

        // ------------------------------------------------------------------ tắm (17/12)

        /// <summary>
        /// Bộ não lúc sắp tắm (cho <see cref="BathMood"/> chọn kiểu tắm / cảm giác / cách làm khô): nét riêng, tính nết, tâm trạng, cảm giác với
        /// cái hồ, sức, độ sạch, trời lạnh (mưa, đêm, sáng sớm) / nắng gắt. `commanded` = bạn bảo bé đi tắm. Bụi cây + lần tắm trước do bên gọi điền.
        /// </summary>
        public BathMind BathMindNow(bool commanded)
        {
            PetData p = _pets.Current;
            RecallData r = Recall;
            if (p == null) return default;
            Quirks q = r?.Quirks ?? new Quirks();
            DateTime now = _time.UtcNow;
            DateTime local = LocalNow;
            float hour = local.Hour + local.Minute / 60f;
            bool raining = Raining?.Invoke() ?? false;
            float chill = hour < 5.5f || hour >= 20f ? 0.6f : hour < 8f ? 0.35f : hour >= 18f ? 0.2f : 0f;   // đêm / sáng sớm nước lạnh
            if (raining) chill += 0.5f * (RainAmount?.Invoke() ?? 1f);
            return new BathMind
            {
                Species = (Species)p.Dna.Species,
                Mindset = r != null && r.Mindset != null && now < r.Mindset.UntilUtc ? r.Mindset.Kind : MindsetKind.Cozy,
                WaterLove = q.WaterLove, Groomer = q.Groomer, Social = q.Social,
                Brave = Trait(TraitKind.Brave), Playful = Trait(TraitKind.Playful), Curious = Trait(TraitKind.Curious),
                Lazy = Trait(TraitKind.Lazy), Clingy = Trait(TraitKind.Clingy),
                PondFeeling = r != null ? RecallRules.Affinity(r, "spot:" + (int)PetSpot.Pond) : 0f,
                Energy = p.Needs.Energy, Hygiene = p.Needs.Hygiene,
                Chill = Math.Min(1f, chill),
                SunHeat = raining ? 0f : SunHeat?.Invoke() ?? 0f,
                Raining = raining,
                Commanded = commanded,
            };
        }

        // ------------------------------------------------------------------ mưa / nắng

        /// <summary>Bộ não lúc này (cho WeatherComfort chọn).</summary>
        private WeatherMind MindNow(RecallData r, PetData p, DateTime now)
        {
            Quirks q = r.Quirks ?? new Quirks();
            float[] want = r.Desire != null && r.Desire.Count == 5 ? r.Desire.ToArray() : null;
            float Pull(AdultForm f) => ElementDesire.Pull(want, ElementScale.Index(f));
            HealthStage h = p.Health != null ? p.Health.Stage : HealthStage.Healthy;
            return new WeatherMind
            {
                Personality = p.Hidden?.Personality ?? Personality.Calm,
                Mindset = r.Mindset != null && now < r.Mindset.UntilUtc ? r.Mindset.Kind : MindsetKind.Cozy,
                WaterLove = q.WaterLove, Restless = q.Restless, Napper = q.Napper, Chronotype = q.Chronotype, Groomer = q.Groomer,
                Playful = Trait(TraitKind.Playful), Lazy = Trait(TraitKind.Lazy), Curious = Trait(TraitKind.Curious), Brave = Trait(TraitKind.Brave),
                RainFeeling = RecallRules.Affinity(r, "rain"),
                WaterPull = Pull(AdultForm.Water), LightPull = Pull(AdultForm.Light), ShadowPull = Pull(AdultForm.Shadow),
                Energy = p.Needs.Energy, Hygiene = p.Needs.Hygiene,
                Sick = h == HealthStage.Sick || h == HealthStage.Critical,
                FurWet = FurWet?.Invoke() ?? 0f,
            };
        }

        private void ResetRain()
        {
            _rainPick = RainPick.None;
            _soakedRethought = false;
            _shelterSaid = false;
        }

        /// <summary>Đang mưa: giữ lựa chọn trú / chơi trong 1 lúc (không đổi ý liên tục), hết hạn hoặc vừa ướt sũng thì nghĩ lại.</summary>
        private RainPick RainMoodNow(RecallData r, PetData p, DateTime now)
        {
            float wet = FurWet?.Invoke() ?? 0f;
            bool soaked = _rainPick == RainPick.PlayInRain && wet > 0.85f && !_soakedRethought;
            if (_rainPick != RainPick.None && !soaked && (now - _rainPickUtc).TotalMinutes < _cfg.WeatherRethinkMinutes) return _rainPick;
            if (soaked) _soakedRethought = true;
            RainPick before = _rainPick;
            float amount = RainAmount?.Invoke() ?? 1f;
            _rainPick = WeatherComfort.PickRain(MindNow(r, p, now), amount, _rng.NextDouble());
            _rainPickUtc = now;
            if (_rainPick == RainPick.PlayInRain && before != RainPick.PlayInRain)
            {
                Association a = RecallRules.Learn(r, "rain", 0.35f, Today);   // chơi mưa vui: lần sau càng mê mưa
                NoteBond(a);
                Jot("Mưa mát ơi là mát, mình chạy ra chơi ướt hết cả lông");
            }
            else if (_rainPick == RainPick.Shelter && before == RainPick.PlayInRain) Jot("Chơi mưa ướt sũng rồi, mình chạy vào trú cho ấm");
            return _rainPick;
        }

        /// <summary>Trú mưa: bé ghét ướt (hoặc nhà gần hơn) thì vào nhà ngủ; còn lại chạy vào gốc cây gần nhất.</summary>
        private InstinctChoice ShelterChoice(Quirks q, Vector2 petPos)
        {
            GardenZone bed = _layout.Get(ZoneType.Bed);
            TreeSpot tree = WeatherComfort.NearestTree(petPos, Trees?.Invoke());
            float dHouse = bed != null ? Vector2.Distance(bed.UsePoint, petPos) : float.MaxValue;
            float dTree = tree != null ? Vector2.Distance(new Vector2(tree.Base.X, tree.Base.Z), petPos) : float.MaxValue;
            bool underTree = tree != null && (bed == null || q.WaterLove >= 0.3f && dTree + 2.5f < dHouse);
            if (bed == null && tree == null) return null;
            Vector2 to = underTree ? _layout.Clamp(WeatherComfort.UnderTree(tree, petPos), 0.6f) : Near(GardenSpots.BedShelter, 0.2f);   // 13/12: đệm ở ngoài trời, trú dưới mái hiên chòi
            VoiceMood? voice = null;
            if (!_shelterSaid)
            {
                _shelterSaid = true;
                Jot(underTree ? "Trời mưa, mình chạy vào gốc cây trú" : "Trời mưa, mình phải chạy vào nhà trú");
                if (Chance(0.6)) voice = VoiceMood.Surprise;
            }
            bool wet = (FurWet?.Invoke() ?? 0f) > 0.3f;
            return new InstinctChoice
            {
                Drive = PetDrive.Shelter, Target = to, Run = true, Linger = _cfg.RainShelterLinger, Pose = wet ? IdleAct.Groom : IdleAct.Sit,
                Poses = wet ? new[] { IdleAct.Groom, IdleAct.Sit, IdleAct.Groom } : new[] { IdleAct.Sit, IdleAct.ScanAround, IdleAct.CoilRest },
                Voice = voice, Cue = MindCue.Rain, Weather = true,
            };
        }

        /// <summary>Chơi dưới mưa: chạy ra chỗ trống giữa trời, lăn lộn, cào vũng nước, ngước nhìn mưa.</summary>
        private InstinctChoice RainPlayChoice(Vector2 petPos)
        {
            Vector2 to = WeatherComfort.OpenSpot(Candidates(petPos, 2f, 5f, 10), petPos, Trees?.Invoke(), _layout.Get(ZoneType.Bed)?.UsePoint);
            return new InstinctChoice
            {
                Drive = PetDrive.RainPlay, Target = to, Run = true, Linger = _cfg.RainPlayLinger, Pose = IdleAct.RollOver,
                Poses = new[] { IdleAct.RollOver, IdleAct.Dig, IdleAct.ScanAround, IdleAct.TailFlick },
                Voice = Chance(0.25) ? VoiceMood.Happy : (VoiceMood?)null, Cue = MindCue.Rain, Weather = true,
            };
        }

        /// <summary>Nắng gắt (giữa trưa trời quang): tìm bóng cây nằm, nằm phơi nắng, hoặc chạy nhảy ngoài nắng — giữ lựa chọn 1 lúc.</summary>
        private InstinctChoice SunReflex(RecallData r, PetData p, Vector2 petPos, DateTime now)
        {
            float heat = SunHeat?.Invoke() ?? 0f;
            if (heat < WeatherComfort.HotSun)
            {
                _sunPick = SunPick.None;
                return null;
            }
            if (_sunPick == SunPick.None || (now - _sunPickUtc).TotalMinutes >= _cfg.SunRethinkMinutes)
            {
                SunPick before = _sunPick;
                _sunPick = WeatherComfort.PickSun(MindNow(r, p, now), heat, _rng.NextDouble());
                _sunPickUtc = now;
                if (_sunPick != before)
                    Jot(_sunPick == SunPick.Shade ? "Nắng gắt quá, mình vào bóng cây nằm cho mát" :
                        _sunPick == SunPick.Sunbathe ? "Nắng ấm ơi là ấm, mình nằm phơi nắng" : "Nắng đẹp quá, mình chạy nhảy khắp vườn");
            }
            if (!Chance(_cfg.SunReflexChance)) return null;
            IReadOnlyList<TreeSpot> trees = Trees?.Invoke();
            Vector2? house = _layout.Get(ZoneType.Bed)?.UsePoint;
            bool wet = (FurWet?.Invoke() ?? 0f) > 0.25f;
            switch (_sunPick)
            {
                case SunPick.Shade:
                {
                    if (!Ready(PetDrive.Shade, _cfg.ShadeCooldown, now)) return null;
                    TreeSpot tree = WeatherComfort.NearestTree(petPos, trees);
                    Vector2? to = tree != null ? _layout.Clamp(WeatherComfort.UnderTree(tree, petPos), 0.6f) : house.HasValue ? Near(house.Value, 0.4f) : (Vector2?)null;
                    if (!to.HasValue) return null;
                    return new InstinctChoice
                    {
                        Drive = PetDrive.Shade, Target = to, Linger = _cfg.ShadeLinger, Pose = IdleAct.Sunbathe,
                        Poses = new[] { IdleAct.Sunbathe, IdleAct.CoilRest, IdleAct.Groom }, Weather = true,
                        Voice = Chance(0.3) ? VoiceMood.Content : (VoiceMood?)null,
                    };
                }
                case SunPick.Sunbathe:
                {
                    if (!Ready(PetDrive.Sunbathe, _cfg.SunWeatherCooldown, now)) return null;
                    Vector2 to = WeatherComfort.OpenSpot(Candidates(petPos, 1f, 3.5f, 8), petPos, trees, house);
                    return new InstinctChoice
                    {
                        Drive = PetDrive.Sunbathe, Target = to, Linger = _cfg.SunbatheLinger, Pose = IdleAct.Sunbathe,
                        Poses = new[] { IdleAct.Sunbathe, IdleAct.Stretch, IdleAct.Sunbathe }, Weather = true,
                        Voice = Chance(0.3) ? VoiceMood.Content : (VoiceMood?)null,
                    };
                }
                case SunPick.PlayInSun:
                {
                    if (!Ready(PetDrive.SunPlay, _cfg.SunPlayCooldown, now)) return null;
                    Vector2 to = WeatherComfort.OpenSpot(Candidates(petPos, 2.5f, 5f, 8), petPos, trees, house);
                    return new InstinctChoice
                    {
                        Drive = PetDrive.SunPlay, Target = to, Run = true, Linger = _cfg.SunPlayLinger, Pose = IdleAct.RollOver,
                        Poses = new[] { IdleAct.RollOver, IdleAct.Stretch, IdleAct.TailFlick }, Weather = true,
                        Voice = Chance(0.2) ? VoiceMood.Happy : (VoiceMood?)null,
                    };
                }
            }
            return null;
        }

        /// <summary>Vài chỗ thử quanh bé (cách `min`..`max` m), trong vườn.</summary>
        private List<Vector2> Candidates(Vector2 from, float min, float max, int n)
        {
            var list = new List<Vector2>(n);
            for (int i = 0; i < n; i++)
            {
                double a = _rng.NextDouble() * Math.PI * 2.0;
                float d = min + (float)_rng.NextDouble() * (max - min);
                list.Add(_layout.Clamp(from + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * d, 1f));
            }
            return list;
        }

        private InstinctChoice Habitual(RecallData r, PetData p, Vector2 petPos, DateTime now)
        {
            DriveContext ctx = Context(p, now);
            List<DriveScore> scores = RecallRules.Score(r, ctx, Traits(), now);
            for (int i = scores.Count - 1; i >= 0; i--)
                if (scores[i].Drive != PetDrive.None && !Ready(scores[i].Drive, Cooldown(scores[i].Drive), now)) scores.RemoveAt(i);
            PetDrive d = RecallRules.Pick(scores, _rng.NextDouble());
            if (d == PetDrive.None) return null;
            float habitNow = 0f;
            foreach (HabitCue cue in RecallRules.CuesNow(ctx, r, now)) habitNow = Math.Max(habitNow, RecallRules.HabitStrength(r, cue, d));
            return Act(r, d, petPos, habitNow >= RecallRules.HabitNoteAt);   // việc quen: bé hay nói ra
        }

        // ------------------------------------------------------------------ G104: cân nhắc + vì sao

        private PetDrive _resolved = PetDrive.None;
        private DateTime _resolvedUntil;

        /// <summary>Bé vừa tự chọn 1 việc (mây suy nghĩ hiện vì sao).</summary>
        public Action<InstinctChoice> Followed { get; set; }

        /// <summary>Bé vừa cảm thấy điều gì (việc, dễ chịu cỡ nào, cảm giác đã học với nó).</summary>
        public Action<Stimulus, float, Association> Felt { get; set; }

        /// <summary>Những gì trong não liên quan tới việc bé đang muốn (để giải thích vì sao).</summary>
        public ThoughtContext Thinking()
        {
            RecallData r = Recall;
            PetData p = _pets.Current;
            if (r == null || p == null) return null;
            DateTime now = _time.UtcNow;
            PlaceMemory fav = FavoriteRules.Favorite(r);
            return new ThoughtContext
            {
                Recall = r, Now = Context(p, now), Traits = p.Brain.Traits, Utc = now, Expecting = Expecting?.Invoke(),
                FavPlace = fav != null ? PlaceName(fav) : null, FavMoment = fav?.Moment,
            };
        }

        /// <summary>
        /// 2–3 việc não muốn làm nhất lúc này, kèm vì sao (bộ não AI chọn 1, xem <see cref="Resolve"/>). Rỗng khi bé không thật sự rảnh để
        /// phân vân: đang mưa, nắng gắt, chờ bạn đúng giờ quen, đang đón bạn. Dỗi không đem ra cân nhắc.
        /// </summary>
        public List<Yearning> Weigh(int count)
        {
            var res = new List<Yearning>();
            RecallData r = Recall;
            PetData p = _pets.Current;
            if (r == null || p == null || p.IsSleeping || count < 2 || _welcome != WelcomeKind.None) return res;
            if ((Raining?.Invoke() ?? false) || (SunHeat?.Invoke() ?? 0f) >= 0.55f || (Expecting?.Invoke()).HasValue) return res;
            DateTime now = _time.UtcNow;
            ThoughtContext c = Thinking();
            foreach (DriveScore s in RecallRules.Score(r, c.Now, Traits(), now))
            {
                if (s.Drive == PetDrive.None || s.Drive == PetDrive.Sulk || s.Score < 0.03f || !Ready(s.Drive, Cooldown(s.Drive), now) || !CanAct(s.Drive)) continue;
                string label = ThoughtRules.LabelOf(s.Drive, c.FavPlace);
                if (label == null) continue;
                // việc trong não mạnh nhất vẫn đứng đầu, việc ngang ngang nhau thì mỗi lúc mỗi khác
                res.Add(new Yearning { Drive = s.Drive, Label = label, Why = ThoughtRules.Explain(s.Drive, c), Score = s.Score * (0.75f + 0.5f * (float)_rng.NextDouble()) });
            }
            res.Sort((a, b) => b.Score.CompareTo(a.Score));
            if (res.Count > count) res.RemoveRange(count, res.Count - count);
            if (res.Count < 2) res.Clear();
            return res;
        }

        /// <summary>Vườn có chỗ cho việc này không (chưa có cây gần / chưa mở sân tập thì đừng hứa).</summary>
        private bool CanAct(PetDrive d)
        {
            switch (d)
            {
                case PetDrive.WaitFood: return _layout.Get(ZoneType.FoodHut) != null;
                case PetDrive.VisitPond: return _layout.Get(ZoneType.Pond) != null;
                case PetDrive.VisitFarm: return _layout.Get(ZoneType.Farm) != null;
                case PetDrive.Spar: return Features.TrainingGround && _layout.Get(ZoneType.TrainingGround) != null;
                default: return true;
            }
        }

        /// <summary>Bộ não AI đã chọn: lượt rảnh tới bé làm đúng việc này (còn hiệu lực 2 phút).</summary>
        public void Resolve(PetDrive d)
        {
            _resolved = d;
            _resolvedUntil = _time.UtcNow.AddMinutes(2);
        }

        /// <summary>Việc bộ não AI đã chọn mà bé chưa kịp làm (None = không có).</summary>
        public PetDrive Pending => _time.UtcNow < _resolvedUntil ? _resolved : PetDrive.None;

        private InstinctChoice Resolved(RecallData r, PetData p, Vector2 petPos, DateTime now)
        {
            PetDrive d = Pending;
            _resolved = PetDrive.None;
            if (d == PetDrive.None || !Ready(d, Cooldown(d), now)) return null;
            return Act(r, d, petPos, false);
        }

        /// <summary>Bé làm việc `d` thế nào (đi đâu, dáng gì, kêu không). null = vườn lúc này không có chỗ cho việc đó.</summary>
        private InstinctChoice Act(RecallData r, PetDrive d, Vector2 petPos, bool usual)
        {
            switch (d)
            {
                case PetDrive.Nap:
                    return new InstinctChoice
                    {
                        Drive = d, Sleep = true,   // 25/12: nằm đâu do ChooseSleep (cỏ, bóng cây, ghế gỗ), không tự vào chòi
                        Voice = usual && Chance(0.4) ? VoiceMood.Sleepy : (VoiceMood?)null,
                    };
                case PetDrive.WaitFood:
                {
                    GardenZone hut = _layout.Get(ZoneType.FoodHut);
                    if (hut == null) return null;
                    return new InstinctChoice
                    {
                        Drive = d, Target = Near(hut.UsePoint, 0.4f), Run = usual, Linger = _cfg.WaitFoodLinger, LookAtPlayer = true, Pose = IdleAct.Sit,
                        Voice = usual || Chance(0.4) ? VoiceMood.Ask : (VoiceMood?)null,
                    };
                }
                case PetDrive.VisitPond:
                {
                    GardenZone pond = _layout.Get(ZoneType.Pond);
                    if (pond == null) return null;
                    return new InstinctChoice
                    {
                        Drive = d, Target = Near(pond.UsePoint, 0.6f), Linger = _cfg.PondLinger, Pose = IdleAct.Sniff,
                        Voice = usual && Chance(0.4) ? VoiceMood.Talk : (VoiceMood?)null,
                    };
                }
                case PetDrive.VisitFarm:
                {
                    GardenZone farm = _layout.Get(ZoneType.Farm);
                    if (farm == null) return null;
                    return new InstinctChoice { Drive = d, Target = Near(farm.UsePoint, 1f), Linger = _cfg.FarmLinger, Pose = IdleAct.Sniff };
                }
                case PetDrive.Groom:
                    return new InstinctChoice { Drive = d, Linger = _cfg.GroomLinger, Pose = IdleAct.Groom };
                case PetDrive.FavSpot:
                    return FavSpotChoice(r, usual);
                case PetDrive.WatchPlayer:
                    return Front(petPos, d, 2.4f, _cfg.WatchLinger, IdleAct.Sit, false, usual && Chance(0.3) ? VoiceMood.Content : (VoiceMood?)null);
                case PetDrive.Sulk:
                    return Away(petPos, d, _cfg.SulkLinger, IdleAct.Groom, null);
                case PetDrive.Prowl:   // Bóng tối: lặng lẽ vào góc vườn rình
                    if (Chance(0.5)) Jot(usual ? "Tối nào mình cũng đi rình một vòng" : "Trời tối rồi, mình lặng lẽ đi rình trong vườn");
                    return Away(petPos, d, _cfg.ProwlLinger, Chance(0.5) ? IdleAct.Sniff : IdleAct.ScanAround,
                                usual && Chance(0.3) ? VoiceMood.Content : (VoiceMood?)null);
                case PetDrive.Sunbathe:   // Ánh sáng: nằm phơi nắng
                    if (Chance(0.5)) Jot("Nằm phơi nắng ấm ơi là ấm");
                    return new InstinctChoice
                    {
                        Drive = d, Target = Near(petPos, 1.5f), Linger = _cfg.SunbatheLinger, Pose = IdleAct.Sunbathe,
                        Voice = usual && Chance(0.3) ? VoiceMood.Content : (VoiceMood?)null,
                    };
                case PetDrive.Spar:   // Lửa: tự ra chơi với hình nộm ở sân sau (không tính điểm Sức mạnh như khi bạn bảo ra)
                {
                    GardenZone train = _layout.Get(ZoneType.TrainingGround);
                    if (train == null || !Features.TrainingGround)   // Phase 1 ẩn sân tập: chạy tới gốc cây gần nhất cào móng
                    {
                        TreeSpot tree = WeatherComfort.NearestTree(petPos, Trees?.Invoke());
                        if (tree == null) return null;
                        var trunk = new Vector2(tree.Base.X, tree.Base.Z);
                        if (Vector2.Distance(trunk, petPos) > 9f) return null;
                        Vector2 dir = petPos - trunk;
                        dir = dir.LengthSquared() > 1e-4f ? Vector2.Normalize(dir) : new Vector2(0f, -1f);
                        if (Chance(0.5)) Jot("Mình cào gốc cây cho móng thêm sắc");
                        return new InstinctChoice
                        {
                            Drive = d, Target = _layout.Clamp(trunk + dir * (tree.TrunkRadius + 0.35f), 0.6f), Run = true, Linger = _cfg.SparLinger,
                            Pose = IdleAct.ClawTree, Voice = usual && Chance(0.3) ? VoiceMood.Happy : (VoiceMood?)null,
                        };
                    }
                    if (Chance(0.5)) Jot("Mình ra cào hình nộm cho móng thêm sắc");
                    return new InstinctChoice
                    {
                        Drive = d, Target = GardenSpots.DummyStand(train), Run = true, Linger = _cfg.SparLinger, Pose = IdleAct.ClawTree, Dummy = true,
                        Voice = usual && Chance(0.3) ? VoiceMood.Happy : (VoiceMood?)null,
                    };
                }
                case PetDrive.Patrol:   // Thép: đi một vòng các chỗ quen rồi ngồi canh
                {
                    ZoneType[] spots = Features.TrainingGround ? new[] { ZoneType.Bed, ZoneType.FoodHut, ZoneType.Pond, ZoneType.TrainingGround }
                                                               : new[] { ZoneType.Bed, ZoneType.FoodHut, ZoneType.Pond };
                    GardenZone z = _layout.Get(spots[_rng.Next(spots.Length)]);
                    if (z == null) return null;
                    if (Chance(0.4)) Jot("Mình đi một vòng xem mọi chỗ vẫn ổn");
                    return new InstinctChoice
                    {
                        Drive = d, Target = Near(z.UsePoint, 1f), Linger = _cfg.PatrolLinger, Pose = Chance(0.5) ? IdleAct.Sit : IdleAct.ScanAround,
                        Voice = usual && Chance(0.3) ? VoiceMood.Talk : (VoiceMood?)null,
                    };
                }
            }
            return null;
        }

        /// <summary>Phase 26: việc tự làm ứng với hệ nào (None = không theo hệ nào).</summary>
        public static AdultForm ElementOf(PetDrive d)
        {
            switch (d)
            {
                case PetDrive.VisitPond: return AdultForm.Water;
                case PetDrive.Prowl: return AdultForm.Shadow;
                case PetDrive.Sunbathe: return AdultForm.Light;
                case PetDrive.Spar: return AdultForm.Fire;
                case PetDrive.Patrol: return AdultForm.Steel;
                case PetDrive.RainPlay: return AdultForm.Water;    // mê chơi mưa
                case PetDrive.Shade: return AdultForm.Shadow;      // ưa bóng râm (cộng ít, xem LivedShade)
                case PetDrive.SunPlay: return AdultForm.Light;     // mê chạy nhảy ngoài nắng
                default: return AdultForm.None;
            }
        }

        private float Cooldown(PetDrive d)
        {
            switch (d)
            {
                case PetDrive.GreetPlayer: return _cfg.GreetCooldown;
                case PetDrive.WatchPlayer: return _cfg.WatchCooldown;
                case PetDrive.WaitFood: return _cfg.WaitFoodCooldown;
                case PetDrive.VisitPond: return _cfg.PondCooldown;
                case PetDrive.VisitFarm: return _cfg.FarmCooldown;
                case PetDrive.Groom: return _cfg.GroomCooldown;
                case PetDrive.Sulk: return _cfg.SulkCooldown;
                case PetDrive.Shelter: return _cfg.ShelterCooldown;
                case PetDrive.Nap: return _cfg.NapCooldown;
                case PetDrive.Prowl: return _cfg.ProwlCooldown;
                case PetDrive.Sunbathe: return _cfg.SunbatheCooldown;
                case PetDrive.Spar: return _cfg.SparCooldown;
                case PetDrive.Patrol: return _cfg.PatrolCooldown;
                case PetDrive.RainPlay: return _cfg.RainPlayCooldown;
                case PetDrive.Shade: return _cfg.ShadeCooldown;
                case PetDrive.SunPlay: return _cfg.SunPlayCooldown;
                case PetDrive.FavSpot: return _cfg.FavSpotCooldown;
                case PetDrive.WaitWalk: return _cfg.WaitWalkCooldown;
                default: return 0f;
            }
        }

        private bool Ready(PetDrive d, float minutes, DateTime now) =>
            !_lastDrive.TryGetValue(d, out DateTime t) || (now - t).TotalMinutes >= minutes;

        /// <summary>Ra phía trước (phía camera = phía bạn) cách chỗ đứng `meters`, đứng nhìn bạn.</summary>
        /// <summary>Bé chờ việc quen của bạn: bữa ăn thì ra chòi ăn, tắm thì ra hồ, chơi thì ra trước mặt bạn ngồi chờ.</summary>
        private InstinctChoice ExpectChoice(OwnerAct act, Vector2 petPos, DateTime now)
        {
            switch (act)
            {
                case OwnerAct.Feed:
                {
                    GardenZone hut = _layout.Get(ZoneType.FoodHut);
                    if (hut == null || !Ready(PetDrive.WaitFood, _cfg.WaitFoodCooldown, now)) return null;
                    Jot("Sắp tới giờ ăn, mình ra chòi ăn chờ bạn");
                    return new InstinctChoice
                    {
                        Drive = PetDrive.WaitFood, Target = Near(hut.UsePoint, 0.4f), Run = true, Linger = _cfg.WaitFoodLinger,
                        LookAtPlayer = true, Pose = IdleAct.Sit,
                    };
                }
                case OwnerAct.Bath:
                {
                    GardenZone pond = _layout.Get(ZoneType.Pond);
                    if (pond == null || !Ready(PetDrive.VisitPond, _cfg.PondCooldown, now)) return null;
                    return new InstinctChoice
                    {
                        Drive = PetDrive.VisitPond, Target = Near(pond.UsePoint, 0.6f), Linger = _cfg.PondLinger, LookAtPlayer = true, Pose = IdleAct.Sit,
                    };
                }
                case OwnerAct.Play:
                    if (!(InGarden?.Invoke() ?? true) || !Ready(PetDrive.WatchPlayer, _cfg.WatchCooldown, now)) return null;
                    return Front(petPos, PetDrive.WatchPlayer, 2f, _cfg.WatchLinger, IdleAct.TailFlick, true, null);
                case OwnerAct.Walk:
                {
                    GardenZone gate = _layout.Get(ZoneType.Adventure);
                    if (gate == null || !(InGarden?.Invoke() ?? true) || !(CanWalk?.Invoke() ?? false) || !Ready(PetDrive.WaitWalk, _cfg.WaitWalkCooldown, now))
                        return null;
                    Jot("Sắp tới giờ đi dạo, mình ra cổng ngồi chờ bạn");
                    return new InstinctChoice
                    {
                        Drive = PetDrive.WaitWalk, Target = Near(gate.UsePoint, 0.3f), Run = true, Linger = _cfg.WaitWalkLinger,
                        LookAtPlayer = true, Pose = IdleAct.Sit,
                    };
                }
                default:
                    return null;
            }
        }

        // ------------------------------------------------------------------ đón bạn quay lại (Brain thêm 1)

        /// <summary>Bạn dỗ bé (vuốt, cho ăn, khen, nói thương) lúc bé đang dỗi: lượt tới bé hết dỗi.</summary>
        private void MakeUp()
        {
            if (_welcome == WelcomeKind.Sulk) _madeUp = true;
        }

        /// <summary>
        /// Mừng quýnh: chạy ào ra, lăn ra, vẫy đuôi quanh bạn. Dỗi: bỏ ra xa ngồi quay lưng liếm lông (không nhìn bạn) tới khi bạn dỗ
        /// hoặc dỗi chán. Rụt rè: đứng xa nhìn, nhích lại gần, rồi mới tới chào. Lời đón do LLM viết (BrainService), ở đây chỉ dáng + tiếng kêu.
        /// </summary>
        private InstinctChoice WelcomeChoice(Vector2 petPos, DateTime now)
        {
            if (_welcome == WelcomeKind.None) return null;
            if (now > _welcomeUntil && !(_welcome == WelcomeKind.Sulk && _welcomeStep > 0))
            {
                _welcome = WelcomeKind.None;   // bé ngủ suốt lúc bạn mới về: thôi
                return null;
            }
            switch (_welcome)
            {
                case WelcomeKind.Overjoyed:
                {
                    _welcome = WelcomeKind.None;
                    Jot("Bạn về rồi, mình mừng quýnh chạy ào ra đón");
                    InstinctChoice c = Front(petPos, PetDrive.GreetPlayer, 1.0f, _cfg.GreetLinger * 2f, IdleAct.TailFlick, true, VoiceMood.Happy);
                    c.Poses = new[] { IdleAct.RollOver, IdleAct.TailFlick, IdleAct.Stretch, IdleAct.TailFlick };
                    return c;
                }
                case WelcomeKind.Sulk:
                {
                    if (_madeUp || now >= _sulkUntil)
                    {
                        _welcome = WelcomeKind.None;
                        Jot(_madeUp ? "Bạn dỗ mãi, mình mới chịu hết dỗi" : "Dỗi chán rồi, mình lại gần bạn");
                        if (_madeUp) SayMoment?.Invoke(WelcomeRules.MadeUpFacts(), VoiceMood.Happy);
                        return Front(petPos, PetDrive.GreetPlayer, 1.3f, _cfg.GreetLinger, IdleAct.TailFlick, _madeUp, _madeUp ? VoiceMood.Happy : VoiceMood.Hello);
                    }
                    bool first = _welcomeStep++ == 0;
                    if (first) Jot("Bạn đi lâu quá, mình dỗi không thèm nhìn");
                    return Away(petPos, PetDrive.Sulk, _cfg.SulkLinger, IdleAct.Groom, first ? VoiceMood.Grumble : (VoiceMood?)null);
                }
                case WelcomeKind.Shy:
                {
                    int step = _welcomeStep++;
                    if (step >= 2)
                    {
                        _welcome = WelcomeKind.None;
                        Jot("Mình rụt rè mãi mới dám lại gần bạn");
                        return Front(petPos, PetDrive.GreetPlayer, 1.4f, _cfg.GreetLinger, IdleAct.TailFlick, false, VoiceMood.Hello);
                    }
                    return Front(petPos, PetDrive.WatchPlayer, step == 0 ? 4.5f : 2.6f, _cfg.WatchLinger, IdleAct.Sit, false,
                                 step == 0 ? VoiceMood.Surprise : (VoiceMood?)null);
                }
            }
            _welcome = WelcomeKind.None;
            return null;
        }

        private InstinctChoice Front(Vector2 petPos, PetDrive d, float meters, float linger, IdleAct pose, bool run, VoiceMood? voice)
        {
            Vector2 to = _layout.Clamp(petPos + new Vector2((float)(_rng.NextDouble() - 0.5) * 1.2f, -meters), 1f);
            return new InstinctChoice { Drive = d, Target = to, Run = run, Linger = linger, LookAtPlayer = true, Pose = pose, Voice = voice };
        }

        /// <summary>Bỏ ra xa bạn (vào sâu trong vườn) rồi ngồi quay lưng làm việc riêng.</summary>
        private InstinctChoice Away(Vector2 petPos, PetDrive d, float linger, IdleAct pose, VoiceMood? voice)
        {
            float side = _rng.NextDouble() < 0.5 ? -1f : 1f;
            Vector2 to = _layout.Clamp(petPos + new Vector2(side * (1.5f + (float)_rng.NextDouble() * 2f), 3.5f + (float)_rng.NextDouble() * 2f), 1f);
            return new InstinctChoice { Drive = d, Target = to, Linger = linger, Pose = pose, Voice = voice };
        }

        private Vector2 Near(Vector2 p, float jitter) =>
            _layout.Clamp(p + new Vector2((float)(_rng.NextDouble() - 0.5) * 2f * jitter, (float)(_rng.NextDouble() - 0.5) * 2f * jitter), 0.6f);

        private bool Chance(double p) => _rng.NextDouble() < p;

        private static float RecentValence(RecallData r, Stimulus k, DateTime now)
        {
            for (int i = r.Recent.Count - 1; i >= 0; i--)
                if (r.Recent[i].Kind == k) return (now - r.Recent[i].Utc).TotalMinutes < 2 ? r.Recent[i].Valence : 0f;
            return 0f;
        }

        private DriveContext Context(PetData p, DateTime now)
        {
            RecallData r = p.Brain?.Recall;
            float Since(DateTime t) => t == default ? -1f : (float)(now - t).TotalMinutes;
            return new DriveContext
            {
                Satiety = p.Needs.Satiety, Energy = p.Needs.Energy, Hygiene = p.Needs.Hygiene, Mood = p.Needs.Mood,
                Hour = LocalNow.Hour,
                Raining = Raining?.Invoke() ?? false,
                HasBench = HasBench?.Invoke() ?? false,
                SinceMealMin = r != null ? Since(r.LastMealUtc) : -1f,
                SinceBathMin = r != null ? Since(r.LastBathUtc) : -1f,
                SincePlayMin = r != null ? Since(r.LastPlayUtc) : -1f,
            };
        }

        private float[] Traits()
        {
            BrainData b = _pets.Current?.Brain;
            return b?.Traits != null ? b.Traits.ToArray() : null;
        }

        private float Trait(TraitKind k)
        {
            BrainData b = _pets.Current?.Brain;
            return b != null ? BrainRules.Trait(b, k) : 0.5f;
        }

        // ------------------------------------------------------------------ tâm trạng (LLM chọn hoặc luật chọn)

        /// <summary>Hết hạn tâm trạng mà không có LLM (hoặc chưa tới lượt hỏi): luật chọn tâm trạng hợp nhất lúc này.</summary>
        private void RenewMindset(RecallData r, DateTime now)
        {
            if (now < r.Mindset.UntilUtc) return;
            if ((MindAvailable?.Invoke() ?? false) && PonderDue(r, now) && (now - r.Mindset.UntilUtc).TotalMinutes < 10) return;   // chờ LLM tối đa 10 phút
            PetData p = _pets.Current;
            List<MindsetKind> ranked = RecallRules.RankMindsets(r, Context(p, now), Traits(), now, _rng.NextDouble());
            SetMindset(r, ranked[0], null, false, now);
        }

        private void SetMindset(RecallData r, MindsetKind k, string line, bool fromMind, DateTime now)
        {
            bool changed = r.Mindset.Kind != k;
            r.Mindset.Kind = k;
            r.Mindset.FromMind = fromMind;
            r.Mindset.Line = line;
            r.Mindset.UntilUtc = now.AddMinutes(fromMind ? _cfg.MindMindsetMinutes : _cfg.MindsetMinutes);
            if (line != null)
            {
                Say(PetLine.Words(line, MoodOf(k)));   // câu bộ não LLM viết khi chọn tâm trạng
                Jot(line);
            }
            else if (changed && Chance(0.35)) Voice(null, MoodOf(k));
        }

        /// <summary>Tâm trạng → tiếng kêu (luật chọn tâm trạng thì bé chỉ kêu, không có câu viết sẵn).</summary>
        public static VoiceMood MoodOf(MindsetKind k)
        {
            switch (k)
            {
                case MindsetKind.Cuddly: return VoiceMood.Content;
                case MindsetKind.Curious: return VoiceMood.Surprise;
                case MindsetKind.Sleepy: return VoiceMood.Sleepy;
                case MindsetKind.Playful: return VoiceMood.Happy;
                case MindsetKind.Grumpy: return VoiceMood.Grumble;
                case MindsetKind.Hungry: return VoiceMood.Ask;
                default: return VoiceMood.Talk;
            }
        }

        private bool PonderDue(RecallData r, DateTime now)
        {
            string today = Today;
            if (r.PonderDay != today)
            {
                r.PonderDay = today;
                r.PondersToday = 0;
            }
            return r.PondersToday < _cfg.PondersPerDay && (now - r.LastPonderUtc).TotalMinutes >= _cfg.PonderGapMinutes;
        }

        /// <summary>
        /// BrainService hỏi: tới lúc nhờ LLM chọn tâm trạng chưa? Có thì trả các lựa chọn (luật xếp, hợp nhất trước) + chuyện vừa xảy ra.
        /// null = chưa tới lúc (đã hỏi đủ hôm nay / vừa hỏi / tâm trạng còn hạn / bé đang ngủ).
        /// </summary>
        public PonderAsk PonderRequest()
        {
            RecallData r = Recall;
            PetData p = _pets.Current;
            if (r == null || p == null || p.IsSleeping) return null;
            DateTime now = _time.UtcNow;
            if ((r.Mindset.UntilUtc - now).TotalMinutes > 3 || !PonderDue(r, now)) return null;
            _ponderOptions = RecallRules.RankMindsets(r, Context(p, now), Traits(), now, _rng.NextDouble());
            if (_ponderOptions.Count > 4) _ponderOptions.RemoveRange(4, _ponderOptions.Count - 4);
            if (_ponderOptions.Count < 2) _ponderOptions.Add(_ponderOptions[0] == MindsetKind.Cozy ? MindsetKind.Curious : MindsetKind.Cozy);
            r.PondersToday++;
            r.LastPonderUtc = now;
            var ask = new PonderAsk { Facts = RecentFacts(r, p, now) };
            foreach (MindsetKind k in _ponderOptions) ask.Options.Add(RecallRules.MindsetOption(k));
            return ask;
        }

        private List<MindsetKind> _ponderOptions;

        /// <summary>LLM trả lời (choice từ 0; -1 = lỗi / không chọn được → luật chọn ngay, bé không phải chờ).</summary>
        public void PonderDone(int choice, string reason)
        {
            RecallData r = Recall;
            List<MindsetKind> opts = _ponderOptions;
            _ponderOptions = null;
            if (r == null) return;
            DateTime now = _time.UtcNow;
            if (opts == null || choice < 0 || choice >= opts.Count)
            {
                r.Mindset.UntilUtc = DateTime.MinValue;
                RenewMindsetLocal(r, now);
                return;
            }
            SetMindset(r, opts[choice], reason, true, now);
        }

        private void RenewMindsetLocal(RecallData r, DateTime now)
        {
            PetData p = _pets.Current;
            if (p == null) return;
            List<MindsetKind> ranked = RecallRules.RankMindsets(r, Context(p, now), Traits(), now, _rng.NextDouble());
            SetMindset(r, ranked[0], null, false, now);
        }

        /// <summary>Kể chuyện vừa xảy ra cho LLM (ngắn, chỉ vài sự kiện còn nóng nhất).</summary>
        private string RecentFacts(RecallData r, PetData p, DateTime now)
        {
            var parts = new List<string>();
            for (int i = r.Recent.Count - 1; i >= 0 && parts.Count < 4; i--)
            {
                RecallEvent e = r.Recent[i];
                if (RecallRules.Fresh(e, now) < 0.15f) continue;
                string s = FactOf(e);
                if (s != null && !parts.Contains(s)) parts.Add(s);
            }
            string needs = p.Needs.Satiety < 40f ? "bụng đói" : p.Needs.Energy < 35f ? "người mệt" : p.Needs.Hygiene < 30f ? "lông bẩn" : null;
            string text = parts.Count > 0 ? "Vừa nãy: " + string.Join("; ", parts) + "." : null;
            if (needs != null) text = (text != null ? text + " " : "") + "Bé đang " + needs + ".";
            return BrainRules.Clean(text, 200);
        }

        /// <summary>G104: chuyện vừa xảy ra (cho bộ não AI lúc bé phân vân). null = chẳng có gì.</summary>
        public string RecentFacts()
        {
            RecallData r = Recall;
            return r == null ? null : RecentFacts(r, _pets.Current, _time.UtcNow);
        }

        private static string FactOf(RecallEvent e)
        {
            switch (e.Kind)
            {
                case Stimulus.PlayerArrived: return "bạn vừa tới vườn";
                case Stimulus.Fed: case Stimulus.Ate: return e.Valence < 0f ? "được ăn món không thích" : "được bạn cho ăn";
                case Stimulus.FedFavorite: return "được ăn món khoái";
                case Stimulus.Bathed: return e.Valence < 0f ? "bị tắm (bé ghét nước)" : "được tắm mát";
                case Stimulus.Petted: return e.Valence < 0f ? "bị vuốt quá tay" : "được bạn vuốt ve";
                case Stimulus.Played: return "chơi với bạn";
                case Stimulus.SelfPlayed: return "tự chơi một mình";
                case Stimulus.WokenByPlayer: return "bị đánh thức giữa giấc";
                case Stimulus.Carried: return e.Valence < 0f ? "bị bế đi (bé không thích)" : "được bạn bế";
                case Stimulus.Ignored: return "bạn lâu không để ý tới bé";
                case Stimulus.RainStarted: return "trời đổ mưa";
                case Stimulus.Won: return "vừa thắng trận";
                case Stimulus.Lost: return "vừa thua trận";
                case Stimulus.WishMet: return "được bạn chiều";
                case Stimulus.Napped: return "vừa ngủ dậy";
                default: return null;
            }
        }

        // ------------------------------------------------------------------ mỗi ngày

        private void Daily(RecallData r, DateTime now)
        {
            int days = RecallRules.Consolidate(r, Today, now);
            if (days <= 0) return;
            FavoriteRules.Decay(r, days);   // Brain thêm 3: lâu không vui ở đâu thì chỗ đó nhạt dần
            // Phase 26: điều bé muốn trôi dần về những gì bé thích; muốn rõ một hệ thì thỉnh thoảng mơ thấy nó (nhật ký)
            PetData p = _pets.Current;
            Personality pers = p?.Hidden?.Personality ?? Personality.Calm;
            ElementDesire.Daily(r, p?.Brain?.Traits, pers, days);
            int top = ElementDesire.Top(r.Desire, out float share);
            if (top >= 0 && share >= _cfg.DreamShare && Chance(0.5)) Jot(ElementDesire.DreamLine(top));
            _pets.Save();
        }

        // ------------------------------------------------------------------ ký ức + lời nói

        /// <summary>Cảm giác đã chắc (gặp nhiều lần + rõ thích / ghét): thành 1 dòng ký ức cho bộ não LLM đọc + bé nói ra 1 lần.</summary>
        private void NoteBond(Association a)
        {
            if (a == null || a.Noted || a.Count < 4 || Math.Abs(a.Affinity) < RecallRules.BondNoteAt) return;
            string line = BondLine(a);
            if (line == null) return;
            a.Noted = true;
            BrainData b = _pets.Current?.Brain;
            if (b != null) BrainRules.Remember(b, line, Today, 1);
            Jot(line);
        }

        private static string BondLine(Association a)
        {
            bool like = a.Affinity > 0f;
            string k = a.Key;
            if (k == "player") return like ? "Mình tin bạn, ở cạnh bạn thấy yên tâm" : "Mình còn hơi sợ bạn";
            if (k == "act:bath") return like ? "Mình mê tắm, thích nghịch nước lắm" : "Mình sợ tắm lắm";
            if (k == "act:pet") return like ? "Mình thích được bạn vuốt ve" : "Mình không thích bị vuốt nhiều";
            if (k == "act:carry") return like ? "Mình thích được bạn bế" : "Mình không thích bị bế đi";
            if (k == "act:wake") return like ? null : "Mình ghét bị đánh thức giữa giấc";
            if (k == "rain") return like ? "Mình thích trời mưa" : "Mình sợ mưa";
            if (k.StartsWith("food:", StringComparison.Ordinal) && int.TryParse(k.Substring(5), out int f))
                return (like ? "Mình mê " : "Mình không thích ") + CropNames.Of((CropKind)f).ToLowerInvariant();
            if (k == "spot:" + (int)PetSpot.Pond) return like ? "Mình thích ra hồ nước" : null;
            if (k == NapKey(SleepPlace.Grass)) return like ? "Mình thích nằm ngủ ngoài bãi cỏ" : "Ngủ ngoài bãi cỏ hay bị mưa ướt, mình ngại lắm";
            if (k == NapKey(SleepPlace.Tree)) return like ? "Mình thích ngủ dưới bóng cây" : null;
            if (k == NapKey(SleepPlace.Bench)) return like ? "Mình thích cuộn tròn ngủ trên ghế gỗ" : null;
            return null;
        }

        /// <summary>Thói quen đã thành nếp: ghi thành ký ức (LLM biết) + bé nói ra 1 lần.</summary>
        private void NoteHabit(OwnHabit h)
        {
            if (h == null || h.Noted || h.Strength < RecallRules.HabitNoteAt) return;
            string line = HabitLine(h);
            if (line == null) return;
            h.Noted = true;
            BrainData b = _pets.Current?.Brain;
            if (b != null) BrainRules.Remember(b, line, Today, 1);
            Jot(line);
        }

        public static string HabitLine(OwnHabit h)
        {
            string when;
            switch (h.Cue)
            {
                case HabitCue.Dawn: when = "sáng sớm"; break;
                case HabitCue.Midday: when = "buổi trưa"; break;
                case HabitCue.Afternoon: when = "buổi chiều"; break;
                case HabitCue.Evening: when = "buổi tối"; break;
                case HabitCue.Night: when = "đêm khuya"; break;
                case HabitCue.AfterMeal: when = "ăn xong"; break;
                case HabitCue.AfterBath: when = "tắm xong"; break;
                case HabitCue.AfterPlay: when = "chơi xong"; break;
                case HabitCue.PlayerHere: when = "bạn tới"; break;
                default: when = "trời mưa"; break;
            }
            switch (h.Drive)
            {
                case PetDrive.Nap: return "Mình quen ngủ một giấc lúc " + when;
                case PetDrive.WaitFood: return "Cứ " + when + " là mình ra chòi ăn ngóng bạn";
                case PetDrive.GreetPlayer: return "Mình hay ngóng bạn lúc " + when;
                case PetDrive.WatchPlayer: return "Mình hay ra ngồi cạnh bạn lúc " + when;
                case PetDrive.VisitPond: return "Mình hay ra hồ lúc " + when;
                case PetDrive.VisitFarm: return "Mình hay ra vườn rau lúc " + when;
                case PetDrive.Groom: return "Mình hay liếm lông lúc " + when;
                case PetDrive.Prowl: return "Mình hay đi rình trong vườn lúc " + when;
                case PetDrive.Sunbathe: return "Mình hay nằm phơi nắng lúc " + when;
                case PetDrive.Spar: return (Features.TrainingGround ? "Mình hay ra cào hình nộm lúc " : "Mình hay cào gốc cây mài móng lúc ") + when;
                case PetDrive.Patrol: return "Mình hay đi một vòng canh vườn lúc " + when;
                case PetDrive.RainPlay: return "Cứ " + when + " là mình chạy ra chơi";
                case PetDrive.Shelter: return "Cứ " + when + " là mình chạy vào trú";
                case PetDrive.Shade: return "Mình hay nằm bóng cây lúc " + when;
                case PetDrive.SunPlay: return "Mình hay chạy nhảy ngoài nắng lúc " + when;
                case PetDrive.FavSpot: return "Mình hay ra chỗ yêu thích lúc " + when;
                case PetDrive.HideBush: return "Mình hay chui bụi cây trốn tìm lúc " + when;
                case PetDrive.TendFarm: return "Mình hay ra chăm vườn rau lúc " + when;
                case PetDrive.Toilet: return "Mình quen ra góc cát đi vệ sinh lúc " + when;
                default: return null;
            }
        }

        /// <summary>Ghi 1 cảm xúc đáng nhớ hôm nay (nhật ký kể lại). Trả true để dùng được trong biểu thức.</summary>
        private bool Jot(string text)
        {
            RecallRules.Jot(Recall, Today, text);
            return true;
        }

        /// <summary>G104: điều bé vừa nghĩ thành chữ cũng vào nhật ký tối nay.</summary>
        public void Note(string thought) => Jot(thought);

        /// <summary>Cảm xúc bé đã ghi trong ngày `day` (nhật ký dùng: luật viết thêm vào trang, LLM viết lại cho dễ thương).</summary>
        public List<string> FeelingsOf(string day) => RecallRules.FeelingsOf(Recall, day);

        /// <summary>Bé kêu (có câu bộ não LLM nghĩ sẵn cho lúc `cue` thì nói câu đó).</summary>
        private void Voice(MindCue? cue, VoiceMood mood)
        {
            if (Speak == null || !LineFree()) return;
            string text = cue.HasValue ? Thought?.Invoke(cue.Value) : null;
            Speak(PetLine.Words(text, mood));
        }

        private void Say(PetLine line)
        {
            if (Speak == null || !LineFree()) return;
            Speak(line);
        }

        private bool LineFree()
        {
            DateTime now = _time.UtcNow;
            if ((now - _lastLineUtc).TotalSeconds < _cfg.LineGapSeconds) return false;
            _lastLineUtc = now;
            return true;
        }

        /// <summary>Bảng DEV: tâm trạng + thói quen + cảm giác hiện tại (1 dòng mỗi thứ).</summary>
        public List<string> Describe()
        {
            var lines = new List<string>();
            RecallData r = Recall;
            if (r == null) return lines;
            Mindset m = CurrentMindset;
            lines.Add("Tâm trạng: " + (m != null ? m.Kind + (m.FromMind ? " (AI)" : "") : "—"));
            foreach (OwnHabit h in r.Habits)
                if (h.Strength >= 0.15f) lines.Add("Nếp: " + h.Cue + " → " + h.Drive + " " + h.Strength.ToString("0.00"));
            foreach (Association a in r.Bonds)
                if (Math.Abs(a.Affinity) >= 0.2f) lines.Add("Cảm giác: " + a.Key + " " + a.Affinity.ToString("+0.00;-0.00"));
            return lines;
        }

        public void Dispose()
        {
            foreach (IDisposable s in _subs) s.Dispose();
            _subs.Clear();
        }
    }
}
