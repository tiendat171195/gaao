using System;
using System.Collections.Generic;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Garden
{
    /// <summary>Số liệu bộ não — GDD G36 (chỉnh ở đây, không phải sửa code).</summary>
    public sealed class BrainConfig
    {
        /// <summary>Mỗi ngày máy hỏi bộ não LLM tối đa bấy nhiêu lần (máy chủ còn giới hạn riêng mỗi tài khoản).</summary>
        public int CallsPerDay = 14;

        /// <summary>Brain thêm 2: mỗi bấy nhiêu giây xét 1 lần có kể chuyện không, xác suất mỗi lần, chờ bạn tới bao lâu mới kể.</summary>
        public float StoryCheckSeconds = 60f;
        public double StoryChance = 0.15;
        public double StoryAfterVisitMinutes = 3;
        public double StoryAfterWelcomeMinutes = 10;

        /// <summary>Trong đó tối đa bấy nhiêu lần là hỏi chiến thuật trận (quá thì bé tự tính chiến thuật).</summary>
        public int PlansPerDay = 8;

        /// <summary>Câu nghĩ sẵn cũ hơn bấy nhiêu giờ (hoặc còn ít hơn MinThoughts câu) thì nghĩ lại.</summary>
        public float ThoughtsHours = 6f;
        public int MinThoughts = 6;

        /// <summary>Số câu mỗi lần nghĩ, theo thứ tự MindCue (rảnh, được chạm, ăn, tắm, chơi, chào, hiểu ý, mưa, tối, sáng, nấu, quà, trò, thắng, thua, 4 lúc tự nhắc, bạn về sau mấy ngày vắng).</summary>
        public int[] CuePlan = { 6, 4, 3, 2, 3, 2, 2, 2, 2, 2, 2, 1, 2, 2, 2, 2, 1, 1, 1, 1, 1 };

        /// <summary>Phase 27: chủ đến đúng giờ bé chờ thì tin thêm / bé chờ hụt thì bớt tin / chăm bất kỳ việc gì thì tin thêm chút.</summary>
        public float TrustOnTime = 0.04f, TrustMissed = -0.05f, TrustCare = 0.006f;

        /// <summary>Phase 27: mỗi ngày chủ vắng bé tự lập thêm (tối đa 4 ngày / lần), mỗi lần được chăm bé bớt tự lập.</summary>
        public float SelfReliancePerDayAway = 0.06f, SelfRelianceCare = -0.012f, SelfRelianceEmptyDay = 0.03f;

        /// <summary>
        /// Hỏi mà chưa có trả lời sau bấy nhiêu giây thì thôi (bé dùng bộ não cục bộ; LLM trên máy được chờ lâu hơn theo
        /// IMindLink.TimeoutSeconds). Lỗi thì chờ RetryMinutes mới hỏi lại.
        /// </summary>
        public float TimeoutSeconds = 30f;
        public float RetryMinutes = 10f;

        /// <summary>Vắng từ bấy nhiêu giờ thì bé nhớ bạn (bám bạn hơn, rụt rè hơn một chút) + nhớ chuyện bạn đi vắng.</summary>
        public float MissYouHours = 30f;

        /// <summary>Vuốt ve liên tục: bấy nhiêu giây mới tính 1 lần (đếm thói quen + đổi tính nết).</summary>
        public float CuddleGapSeconds = 20f;

        // ---- tính nết đổi theo việc (cộng dồn, mỗi tính tối đa BrainRules.MaxDriftPerDay 1 ngày) ----
        public float PlayPlayful = 0.006f;
        public float WalkCurious = 0.01f, WalkBrave = 0.004f, WalkLazy = -0.004f;
        public float CuddleClingy = 0.004f;
        public float FeedGreedy = 0.002f, FruitGreedy = 0.002f, DishGreedy = 0.003f, DishClingy = 0.002f;
        public float SleepLazy = 0.002f;
        public float WorkoutLazy = -0.004f, WorkoutCompetitive = 0.002f;
        public float TrickCompetitive = 0.002f, TrickPlayful = 0.002f;
        public float WinCompetitive = 0.006f, WinBrave = 0.005f, LoseBrave = -0.003f, LoseCompetitive = 0.002f;
        public float HuntBrave = 0.004f;
        public float WishClingy = 0.004f;
        public float MissClingy = 0.008f, MissBrave = -0.004f;

        /// <summary>Điều mong nhất hôm nay (Phase 14.5): được chiều thì bé bám bạn hơn chút + vui thêm.</summary>
        public float IntentClingy = 0.004f;
        public float IntentMood = 6f;

        /// <summary>Mong được vuốt ve: vuốt bấy nhiêu lượt (như mong muốn vuốt ve) thì tính là đã chiều bé.</summary>
        public int IntentCuddles = 6;

        /// <summary>Câu báo điều mong nhất chờ được nói tối đa bấy nhiêu phút (bé đang ngủ / bạn đang mở thẻ khác); câu chào thì 2 phút.</summary>
        public float IntentLineMinutes = 30f;
        public float VisitLineMinutes = 2f;

        /// <summary>Phase 22: hỏi LLM tâm trạng lúc này chỉ khi hôm nay còn hơn bấy nhiêu lượt (giữ lượt cho ngẫm lại / nghĩ câu nói / chiến thuật).</summary>
        public int PonderReserve = 5;

        /// <summary>Câu lớp phản ứng nói (đón bạn, ngóng bữa ăn...) chờ được nói tối đa bấy nhiêu phút.</summary>
        public float VoiceLineMinutes = 1.5f;

        /// <summary>Mốc 5: số câu LLM trả lời chat mỗi ngày (lượt riêng); lời khen / thương / mắng chỉ đổi não bấy nhiêu câu đầu mỗi ngày.</summary>
        public int ChatsPerDay = 40;
        public int TalksThatCount = 6;
        public float PraiseTrust = 0.01f, LoveClingy = 0.003f, ScoldTrust = -0.006f, TalkTrust = 0.002f;

        /// <summary>Mốc 6: bé nảy ra mong muốn thì nhờ LLM viết câu xin (ăn vào lượt chat), chỉ khi còn hơn bấy nhiêu lượt chat.</summary>
        public int WishLineReserve = 10;

        /// <summary>G104: bé tự nghĩ thành chữ / tự cân nhắc bằng bộ não AI tối đa bấy nhiêu lần mỗi ngày (lượt riêng); chạm mây thì tính vào lượt chat.</summary>
        public int ThinksPerDay = 10;
        public int DecidesPerDay = 8;

        /// <summary>G113: số nước cờ ca-rô nhờ bộ não AI chọn mỗi ngày (lượt riêng). Hết lượt thì bé tự chọn bằng não như thường.</summary>
        public int BoardAsksPerDay = 14;
    }

    /// <summary>
    /// G104: bộ não AI bắt đầu / thôi viết 1 việc bé sắp nói ra (View hiện chấm "đang nghĩ" đúng lúc AI chạy thật). Việc ngầm (ngẫm lại ngày,
    /// nghĩ sẵn câu nói) không báo.
    /// </summary>
    public readonly struct MindWorking
    {
        public readonly MindKind Kind;
        public readonly bool On;
        public MindWorking(MindKind kind, bool on) { Kind = kind; On = on; }
    }

    /// <summary>Mốc 5: chủ vừa nói 1 câu với bé (luật đã đọc + bé hiểu tới đâu). Lớp phản ứng dùng để bé chạy lại khi được gọi.</summary>
    public readonly struct OwnerTalked
    {
        public readonly OwnerSaid Said;
        public OwnerTalked(OwnerSaid said) { Said = said; }
    }

    /// <summary>Mốc 5: bé trả lời chủ bằng câu LLM viết (tới sau vài giây, View hiện ngay, không xếp hàng).</summary>
    public readonly struct PetAnswered
    {
        public readonly PetLine Line;
        public PetAnswered(PetLine line) { Line = line; }
    }

    /// <summary>Bộ não vừa được bộ não LLM cập nhật (View hiện "bé vừa ngẫm lại hôm qua"...). Kind = MindKind.</summary>
    public readonly struct BrainUpdated
    {
        public readonly MindKind Kind;
        public BrainUpdated(MindKind kind) { Kind = kind; }
    }

    /// <summary>
    /// Phase 27: sắp tới giờ quen của chủ, bé tự nhắc (vd 6:30 trước bữa 7:00). Line = câu bé nói (bộ não LLM nghĩ sẵn theo tính
    /// nết); null = chưa có câu (chưa có LLM / hết câu): View cho bé kêu + nhìn về chỗ đó thay lời.
    /// </summary>
    public readonly struct PetExpects
    {
        public readonly OwnerAct Act;
        public readonly string Line;
        public PetExpects(OwnerAct act, string line) { Act = act; Line = line; }
    }

    /// <summary>
    /// Bộ não riêng của bé (Phase 14.1, C# thuần):
    ///  * nhìn bạn chăm bé để biết thói quen của bạn (giờ hay ghé, giờ hay cho ăn, việc hay làm) và đổi tính nết từ từ
    ///    (hay chơi thì ham chơi hơn, hay đi dạo thì tò mò hơn, thắng trận thì hiếu thắng hơn, vắng lâu thì bé bám bạn hơn...);
    ///  * đã tải LLM nhỏ về máy (hòm thư ▸ Bộ não AI): sang ngày bé "ngẫm lại" (viết lại trang nhật ký bằng lời của mình,
    ///    tự giới thiệu lại, nhớ thêm vài điều), nghĩ sẵn câu nói cho từng lúc, nghĩ chiến thuật trong lúc bé tự đánh;
    ///  * chưa có model: bé vẫn học thói quen + đổi tính nết, chỉ kêu (không nói chữ), chiến thuật luật tính (<see cref="BrainRules.LocalPlan"/>).
    /// Giới hạn số lần nhờ LLM mỗi ngày (đỡ tốn pin). App gọi <see cref="Update"/> mỗi giây khi đang ở vườn.
    /// </summary>
    public sealed class BrainService : IPlanSource, IDisposable
    {
        private readonly PetService _pets;
        private readonly ITimeProvider _time;
        private readonly EventBus _bus;
        private readonly Func<DateTime, DateTime> _toLocal;
        private readonly BrainConfig _cfg;
        private readonly ILog _log;
        private readonly List<IDisposable> _subs = new List<IDisposable>();
        private DateTime _lastCuddleUtc = DateTime.MinValue;
        private DateTime _sentUtc, _retryUtc = DateTime.MinValue;
        private readonly System.Diagnostics.Stopwatch _clock = new System.Diagnostics.Stopwatch();
        private readonly MindStat[] _stats = new MindStat[(int)MindKind.Decide + 1];
        private bool _inFlight;
        private int _ticket;
        private DiaryEntry _reflectEntry;
        private int _plansDay = -1, _plansToday;
        private Action<BattlePlan> _planDone;
        private MindFoe _planFoe;
        private MindKind _sentKind;
        private List<IntentOption> _intentOptions;
        private readonly List<KeyValuePair<PetLine, DateTime>> _lines = new List<KeyValuePair<PetLine, DateTime>>();
        private int _cuddles;
        private DateTime _ownerTickUtc;
        private string _envKey;
        private VoiceMood _chatMood;
        private DateTime _wishAsked;
        private VoiceMood _sayMood;
        private Func<bool> _sayFits;
        private Action<string> _sayDone;
        private Action<MindReply> _thinkDone;   // G104: nghĩ thầm / phân vân đang chờ AI (gọi đúng 1 lần, null = không có câu)
        private MindKind? _shown;               // việc đang báo MindWorking

        public BrainService(PetService pets, ITimeProvider time, EventBus bus, Func<DateTime, DateTime> toLocal = null, BrainConfig cfg = null,
                            ILog log = null)
        {
            _pets = pets ?? throw new ArgumentNullException(nameof(pets));
            _time = time ?? throw new ArgumentNullException(nameof(time));
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
            _toLocal = toLocal ?? (utc => utc.ToLocalTime());
            _cfg = cfg ?? new BrainConfig();
            _log = log;
            _subs.Add(bus.Subscribe<CareDone>(OnCare));
            _subs.Add(bus.Subscribe<PlayDone>(e =>
            {
                Owner(OwnerAct.Play);
                bool self = e.Kind == PlayKind.SelfPlay || e.Kind == PlayKind.Butterfly;
                if (self) Learn(ActivityKind.Play, (TraitKind.Playful, _cfg.PlayPlayful));
                else
                {
                    Learn(ActivityKind.Play);
                    Treat(TreatKind.Play);   // Brain thêm 4: bạn hay chơi với bé thì bé hiếu động
                }
                ToyKind toy = ToyOf(e.Kind);
                if (toy != ToyKind.None) IntentHit(WishKind.Toy, (int)toy);   // bé tự chơi một mình thì không tính là bạn chiều bé
            }));
            _subs.Add(bus.Subscribe<WalkDone>(e =>
            {
                Learn(ActivityKind.Walk, (TraitKind.Curious, _cfg.WalkCurious), (TraitKind.Brave, _cfg.WalkBrave), (TraitKind.Lazy, _cfg.WalkLazy));
                if (e.Braved > 0 && e.Startles == 0) Learn(null, (TraitKind.Brave, _cfg.WalkBrave));   // không giật mình nữa: dạn thêm chút
                if (e.Minutes >= 1f) Owner(OwnerAct.Walk);
                IntentHit(WishKind.Walk, -1);
            }));
            _subs.Add(bus.Subscribe<TrickDone>(e =>
            {
                if (!e.Performed || !e.Success) return;
                Learn(ActivityKind.Trick, (TraitKind.Competitive, _cfg.TrickCompetitive), (TraitKind.Playful, _cfg.TrickPlayful));
                IntentHit(WishKind.Trick, (int)e.Kind);
            }));
            _subs.Add(bus.Subscribe<FruitEaten>(e =>
            {
                Learn(null, (TraitKind.Greedy, _cfg.FruitGreedy));
                IntentHit(WishKind.Fruit, (int)e.Kind);
            }));
            _subs.Add(bus.Subscribe<DishEaten>(e =>
            {
                Learn(null, (TraitKind.Greedy, _cfg.DishGreedy), (TraitKind.Clingy, _cfg.DishClingy));
                IntentHit(WishKind.Dish, (int)e.Kind);
            }));
            _subs.Add(bus.Subscribe<DishCooked>(e => Learn(ActivityKind.Cook)));
            _subs.Add(bus.Subscribe<WishFulfilled>(e =>
            {
                Learn(ActivityKind.Wish, (TraitKind.Clingy, _cfg.WishClingy));
                WishMind.Learn(Data, e.Kind, true);   // mốc 6: chủ chiều → bé đòi việc này tiếp
                IntentHit(e.Kind, e.Value);
            }));
            _subs.Add(bus.Subscribe<WishChanged>(OnWish));
            _subs.Add(bus.Subscribe<TreasureDug>(e => IntentHit(WishKind.Treasure, -1)));
            _subs.Add(bus.Subscribe<MonstersHunted>(e =>
            {
                if (e.Count > 0) Learn(ActivityKind.Fight, (TraitKind.Brave, _cfg.HuntBrave));
            }));
            _subs.Add(bus.Subscribe<BattleEnded>(e =>
            {
                if (e.Mode == 0) return;   // Huấn luyện với hình nộm: không tính là đấu trận
                if (e.Won) Learn(ActivityKind.Fight, (TraitKind.Competitive, _cfg.WinCompetitive), (TraitKind.Brave, _cfg.WinBrave));
                else Learn(ActivityKind.Fight, (TraitKind.Brave, _cfg.LoseBrave), (TraitKind.Competitive, _cfg.LoseCompetitive));
            }));
            _subs.Add(bus.Subscribe<HuntFinished>(Hunted));   // mốc 3: thắng lẫn thua, chủ dạy hay bé tự đánh
            _subs.Add(bus.Subscribe<DiaryWritten>(OnDiary));
            _subs.Add(bus.Subscribe<PetCreated>(e => Reset()));
        }

        public BrainConfig Config => _cfg;

        /// <summary>Đường nối tới bộ não LLM (App gắn LocalMindLink: LLM nhỏ trên máy). null = như chưa có model.</summary>
        public IMindLink Mind { get; set; }

        /// <summary>Nhật ký để bé viết lại trang bằng lời của mình (App gắn).</summary>
        public DiaryService Diary { get; set; }

        // ---- dữ liệu từ các phần khác (App gắn; null = không có) ----
        public Func<int> Stage { get; set; }
        public Func<int> Element { get; set; }
        public Func<int> BondLevel { get; set; }

        /// <summary>Món khoái / đồ chơi khoái bạn đã phát hiện (để bé nhắc tới).</summary>
        public Func<List<string>> Likes { get; set; }

        /// <summary>Trời của 1 ngày ("yyyy-MM-dd" → "Mưa phùn").</summary>
        public Func<string, string> WeatherOf { get; set; }

        /// <summary>Những việc bé có thể mong nhất hôm nay (Phase 14.5, App gắn WishService.DayOptions). null = không có tính năng này.</summary>
        public Func<List<IntentOption>> IntentOptions { get; set; }

        /// <summary>Hôm nay có mưa không (bé chọn việc hợp trời).</summary>
        public Func<bool> RainyDay { get; set; }

        /// <summary>Phase 27: lúc này đang mưa / nắng gắt không (bé ghi vào nhật ký 7 ngày, mỗi giờ 1 lần).</summary>
        public Func<bool> RainingNow { get; set; }
        public Func<bool> SunnyNow { get; set; }

        /// <summary>Mốc 6: điều bé đang mong (App gắn WishService.Current) để câu xin của LLM chỉ nói khi bé vẫn còn mong.</summary>
        public Func<WishState> WishNow { get; set; }

        /// <summary>
        /// Mốc 6: não quyết bé hay đòi loại mong muốn nào lúc này (WishService nhân vào trọng số): tính nết hiện tại × thói quen của
        /// chủ quanh giờ này × chủ hay chiều / hay để hụt × trời.
        /// </summary>
        /// <summary>Mốc 7: bé nghĩ mỗi loại việc mất bao lâu trên máy này (đo thật, chỉ trong phiên chơi; bảng DEV hiện).</summary>
        public MindStat StatOf(MindKind k)
        {
            int i = (int)k;
            return i >= 0 && i < _stats.Length ? _stats[i] : null;
        }

        private void Measure(MindKind k, long ms, bool ok)
        {
            int i = (int)k;
            if (i < 0 || i >= _stats.Length) return;
            MindStat st = _stats[i] ?? (_stats[i] = new MindStat());
            st.Calls++;
            if (!ok) st.Fails++;
            st.LastMs = ms;
            st.TotalMs += ms;
            if (ms > st.MaxMs) st.MaxMs = ms;
        }

        public float WishTaste(WishKind k) =>
            WishMind.Taste(Data, k, LocalNow, RainingNow?.Invoke() ?? false, SunnyNow?.Invoke() ?? false);

        /// <summary>
        /// Điều bé mong nhất hôm nay, đã chọn xong và bạn chưa chiều bé (WishService + PlayService nghiêng theo). null = không có.
        /// </summary>
        public DayIntent TodayIntent
        {
            get
            {
                DayIntent it = ChosenToday;
                return it != null && !it.Done ? it : null;
            }
        }

        /// <summary>Điều bé mong nhất hôm nay đã chọn xong (kể cả đã được chiều) — sổ tay hiện. null = hôm nay chưa có.</summary>
        public DayIntent ChosenToday
        {
            get
            {
                DayIntent it = Data?.Intent;
                return it != null && it.Day == Today && !it.Pending && it.Kind >= 0 ? it : null;
            }
        }

        public BrainData Data => _pets.Brain;

        /// <summary>Đang chờ bộ não LLM trả lời.</summary>
        public bool Thinking => _inFlight;

        /// <summary>Có trang nhật ký đang chờ bé viết lại bằng lời của mình (thẻ nhật ký chờ 1 lúc cho kịp).</summary>
        public bool ReflectPending => _reflectEntry != null && MindReady;

        /// <summary>Bộ não LLM có nhờ được bây giờ không (có model + còn lượt hôm nay).</summary>
        public bool MindReady => Mind != null && Mind.Available && CallsLeft > 0;

        public int CallsLeft
        {
            get
            {
                BrainData b = Data;
                if (b == null) return 0;
                return b.MindDay == Today ? Math.Max(0, _cfg.CallsPerDay - b.MindCallsToday) : _cfg.CallsPerDay;
            }
        }

        /// <summary>Lỗi gần nhất của bộ não LLM (bảng DEV xem). null = chưa lỗi.</summary>
        public string LastError { get; private set; }

        /// <summary>Model đã trả lời gần nhất (bảng DEV xem).</summary>
        public string LastModel { get; private set; }

        private DateTime LocalNow => _toLocal(_time.UtcNow);

        private string Today => BrainRules.DayKey(LocalNow);

        // ------------------------------------------------------------------ thói quen + tính nết

        /// <summary>
        /// Bạn vừa vào vườn (mở game / quay lại app): bé đếm giờ bạn hay ghé. Vắng lâu thì bé nhớ bạn. Trả số giờ bạn đã vắng.
        /// </summary>
        public double BeginVisit()
        {
            BrainData b = Data;
            if (b == null) return 0;
            DateTime local = LocalNow;
            bool usual = AtUsualHour;   // tính trước khi đếm lần ghé này
            bool firstVisit = b.LastVisitUtc == default;
            double gone = GoneHours(b);   // tính trước khi đếm lần ghé này
            double away = BrainRules.RecordVisit(b, _time.UtcNow, local);
            if (firstVisit || away >= 1.5) Owner(OwnerAct.Visit, false);
            if (away >= 24.0)   // chủ vắng cả ngày: bé quen tự lo hơn
            {
                int daysAway = Math.Min(4, (int)(away / 24.0));
                OwnerRules.AddSelfReliance(b, _cfg.SelfReliancePerDayAway * daysAway);
                OwnerRules.Today(b.Days, Today).Neglect += daysAway;
            }
            CheckMisses(b);
            // Brain thêm 1: vắng lâu thì não chọn cách đón (mừng quýnh / dỗi / rụt rè); lớp phản ứng làm dáng điệu, LLM viết lời đón
            RecallData rc = b.Recall;
            Welcome = WelcomeRules.Pick(b, rc != null ? RecallRules.Affinity(rc, "player") : 0f, rc?.Quirks?.Wary ?? 0.5f, gone);
            WelcomeAwayHours = gone;
            bool welcomed = Welcome != WelcomeKind.None && AskSay(WelcomeRules.Facts(Welcome, gone), WelcomeRules.MoodOf(Welcome));
            // không có LLM viết lời đón: câu LLM viết sẵn (vắng lâu mà vẫn mừng thì câu "nhớ bạn", đúng giờ quen thì câu chào), không có thì bé chỉ kêu
            if (!welcomed && Welcome == WelcomeKind.Overjoyed) Say(Line(gone >= _cfg.MissYouHours ? MindCue.Missed : MindCue.Greeted, VoiceMood.Happy), _cfg.VisitLineMinutes);
            else if (!welcomed && Welcome == WelcomeKind.None && usual && away >= 1.0) Say(Line(MindCue.Greeted, VoiceMood.Hello), _cfg.VisitLineMinutes);
            else if (!welcomed && Welcome != WelcomeKind.None && Welcome != WelcomeKind.Overjoyed) Say(PetLine.Sound(WelcomeRules.MoodOf(Welcome)), _cfg.VisitLineMinutes);   // dỗi thì càu nhàu, rụt rè thì kêu khẽ
            if (gone >= _cfg.MissYouHours)
            {
                string day = Today;
                BrainRules.Nudge(b, TraitKind.Clingy, _cfg.MissClingy, day);
                BrainRules.Nudge(b, TraitKind.Brave, _cfg.MissBrave, day);
                BrainRules.Remember(b, WelcomeRules.Memory(Welcome, gone), day, 2);
            }
            _pets.Save();
            return away;
        }

        /// <summary>Sổ "lúc bạn vắng" còn mới (bạn quay lại chưa quá 3 giờ): bạn hỏi "lúc vắng con làm gì" thì bé trả lời được, không hỏi thì thôi. null = không có.</summary>
        private AwayLog AwayNow
        {
            get
            {
                AwayLog a = _pets.Current?.Away;
                if (a == null || a.Hours * 60 < 5 || AwayStory.Facts(a) == null) return null;
                double since = (_time.UtcNow - a.BackUtc).TotalHours;
                return since >= 0 && since < 3 ? a : null;
            }
        }

        /// <summary>Brain thêm 1: lần ghé này bé đón bạn kiểu gì (lớp phản ứng đọc), bạn đã vắng bao nhiêu giờ.</summary>
        public WelcomeKind Welcome { get; private set; }
        public double WelcomeAwayHours { get; private set; }

        /// <summary>Bạn vắng bao lâu kể từ lần cuối bé thấy bạn (rời app, chạm bé, hay lần ghé trước).</summary>
        private double GoneHours(BrainData b)
        {
            DateTime last = b.LastVisitUtc;
            if (b.LastSeenUtc > last) last = b.LastSeenUtc;
            if (b.Recall != null && b.Recall.LastAttentionUtc > last) last = b.Recall.LastAttentionUtc;
            return last == default ? 0 : Math.Max(0, (_time.UtcNow - last).TotalHours);
        }

        /// <summary>Bạn rời vườn (ẩn / thoát app): bé nhớ lúc bạn đi để lần sau biết bạn vắng bao lâu.</summary>
        public void Leave()
        {
            BrainData b = Data;
            if (b == null) return;
            b.LastSeenUtc = _time.UtcNow;
            _pets.Save();
        }

        /// <summary>
        /// Câu bé muốn nói với bạn lúc rảnh (GardenLife hiện bong bóng, lần lượt từng câu): chào khi bạn tới đúng giờ quen / sau khi vắng lâu,
        /// báo điều mong nhất hôm nay, mừng khi được chiều. Câu quá hạn (bé ngủ / bạn mở thẻ khác quá lâu) thì bỏ, không nói muộn.
        /// null = không có câu nào.
        /// </summary>
        public PetLine? TakeLine()
        {
            DateTime now = _time.UtcNow;
            while (_lines.Count > 0)
            {
                KeyValuePair<PetLine, DateTime> e = _lines[0];
                _lines.RemoveAt(0);
                if (now <= e.Value) return e.Key;
            }
            return null;
        }

        /// <summary>
        /// Lớp phản ứng (InstinctService) cho bé "nói" 1 lần (chờ tối đa VoiceLineMinutes): câu (của LLM) được lọc lại, không có câu
        /// thì bé chỉ kêu.
        /// </summary>
        public void Voice(PetLine line) =>
            Say(line.Spoken ? PetLine.Words(BrainRules.Clean(line.Text, BrainRules.MaxThoughtChars), line.Mood) : line, _cfg.VoiceLineMinutes);

        /// <summary>Câu bộ não LLM nghĩ sẵn cho lúc `cue` (dùng rồi bỏ), hết câu thì bé chỉ kêu theo `mood`.</summary>
        public PetLine Line(MindCue? cue, VoiceMood mood) => PetLine.Words(cue.HasValue ? TakeThought(cue.Value) : null, mood);

        // ------------------------------------------------------------------ chủ trò chuyện với bé (mốc 5)

        /// <summary>Đang chờ LLM viết câu trả lời chat.</summary>
        public bool Answering => _inFlight && _sentKind == MindKind.Chat;

        /// <summary>Còn lượt LLM trả lời chat hôm nay không.</summary>
        public int ChatsLeft
        {
            get
            {
                BrainData b = Data;
                if (b == null) return 0;
                return b.ChatDay == Today ? Math.Max(0, _cfg.ChatsPerDay - b.ChatsToday) : _cfg.ChatsPerDay;
            }
        }

        /// <summary>
        /// Chủ gõ 1 câu cho bé. Luật đọc ý chính + đếm bé đã nghe bao nhiêu lần (bé sơ sinh chưa hiểu, nghe đủ thì hiểu tên mình, tên
        /// chủ, vài lệnh), ghi vào đoạn chat + não (khen / thương thì tin chủ hơn, bé nhớ tên chủ). Trả tiếng kêu bé phản ứng ngay;
        /// có LLM thì vài giây sau bé nói câu trả lời (<see cref="PetAnswered"/>). null = câu rỗng / chưa có bé.
        /// </summary>
        public PetLine? Chat(string text)
        {
            BrainData b = Data;
            PetData p = _pets.Current;
            OwnerSaid said = ChatRules.Read(text, p?.Name);
            if (b == null || p == null || said.Text == null) return null;
            DateTime now = _time.UtcNow;
            string today = Today;
            ChatRules.Add(b, new ChatLine { Owner = true, Text = said.Text, Utc = now });
            if (p.IsSleeping)   // đang ngủ: không nghe được, chỉ ư ử
            {
                var zz = PetLine.Sound(VoiceMood.Sleepy);
                ChatRules.Add(b, new ChatLine { Mood = (int)zz.Mood, Utc = now });
                _pets.Save();
                return zz;
            }
            said = ChatRules.Hear(b, said);
            DayLog day = OwnerRules.Today(b.Days, today);
            day.Talks++;
            if (day.Talks <= _cfg.TalksThatCount) Feel(b, said, today);
            if (said.Intent == ChatIntent.Introduce && said.OwnerName != null) b.OwnerName = said.OwnerName;
            if (said.OwnerCall != null && (!said.CallHint || b.OwnerCall == null)) SetOwnerCall(said.OwnerCall);
            string memory = ChatRules.MemoryOf(said, BrainRules.Clean(p.Name, MindRules.MaxNameChars));
            if (memory != null) BrainRules.Remember(b, memory, today, 3);
            VoiceMood mood = ChatRules.MoodOf(said);
            _bus.Publish(new OwnerTalked(said));
            bool asked = AskChat(b, said, mood);
            PetLine now1 = PetLine.Sound(mood);
            if (!asked) ChatRules.Add(b, new ChatLine { Mood = (int)mood, Utc = now });   // có LLM thì câu trả lời mới vào đoạn chat
            _pets.Save();
            return now1;
        }

        /// <summary>Lời khen / thương / mắng / trò chuyện đổi não 1 chút (chỉ vài câu đầu mỗi ngày, không "cày" được).</summary>
        private void Feel(BrainData b, OwnerSaid s, string today)
        {
            SpeciesMind sm = SpeciesMind.For((Species)b.Species);
            switch (s.Intent)
            {
                case ChatIntent.Praise when s.Understood:
                    OwnerRules.AddTrust(b, _cfg.PraiseTrust * sm.TrustRate);
                    Treat(TreatKind.Praise);   // Brain thêm 4: khen nhiều thì bé bạo dạn
                    break;
                case ChatIntent.Love when s.Understood:
                    OwnerRules.AddTrust(b, _cfg.PraiseTrust * sm.TrustRate);
                    BrainRules.Nudge(b, TraitKind.Clingy, _cfg.LoveClingy, today);
                    Treat(TreatKind.Praise);
                    break;
                case ChatIntent.Scold when s.Understood:
                    OwnerRules.AddTrust(b, _cfg.ScoldTrust);
                    Treat(TreatKind.Scold);   // mắng nhiều thì bé nhút nhát
                    break;
                default:
                    OwnerRules.AddTrust(b, _cfg.TalkTrust * sm.TrustRate);   // được trò chuyện: bé quen chủ hơn chút
                    break;
            }
        }

        // ------------------------------------------------------------------ mong muốn từ não (mốc 6)

        private void OnWish(WishChanged e)
        {
            BrainData b = Data;
            if (b == null) return;
            if (e.Expired && e.Old != null)
            {
                WishMind.Learn(b, e.Old.Kind, false);   // chủ để bé chờ hụt → bé bớt đòi việc này, quen tự lo
                _pets.Save();
                return;
            }
            if (e.Wish != null) AskWish(b, e.Wish);
        }

        /// <summary>Có LLM thì nhờ viết câu bé xin điều vừa mong (kèm lý do não thấy). Đang bận nghĩ việc khác thì thôi, bé chỉ kêu.</summary>
        private void AskWish(BrainData b, WishState w)
        {
            if (Mind == null || !Mind.Available || _inFlight || ChatsLeft <= _cfg.WishLineReserve) return;
            MindPet pet = Sketch();
            if (pet == null) return;
            bool rain = RainingNow?.Invoke() ?? false, sun = SunnyNow?.Invoke() ?? false;
            var req = new MindRequest
            {
                Kind = (int)MindKind.Wish,
                Pet = pet,
                Said = BrainRules.Clean(WishService.Label(w.Kind, w.Value), MindRules.MaxOptionChars),
                DayFacts = BrainRules.Clean(WishMind.Why(b, w.Kind, LocalNow, rain, sun), MindRules.MaxFactsChars),
                Weather = BrainRules.Clean(WeatherOf?.Invoke(Today), 40),
            };
            _wishAsked = w.StartUtc;
            Send(req, MindKind.Wish);
        }

        /// <summary>
        /// Bé tự nói 1 câu về chuyện lúc này (não đã chọn lúc + chuyện; `facts` kể thẳng cho LLM). Không có LLM / đang bận / sắp hết lượt
        /// (chừa cho chủ chat) thì false: bé chỉ kêu. `stillFits` kiểm lại lúc LLM viết xong (chuyện đã qua thì im).
        /// </summary>
        public bool AskSay(string facts, VoiceMood mood, Func<bool> stillFits = null) => SendSay(facts, mood, stillFits, null);

        /// <summary>
        /// Như <see cref="AskSay"/> nhưng câu LLM viết không thành lời nói: trả về `done` (vd câu bé viết lên bưu thiếp đi dạo).
        /// Không có LLM / đang bận / sắp hết lượt thì false (bên gọi thử lại sau hoặc dùng hình thay chữ).
        /// </summary>
        public bool AskWrite(string facts, Action<string> done, Func<bool> stillFits = null) =>
            done != null && SendSay(facts, VoiceMood.Happy, stillFits, done);

        /// <summary>Ghi câu bé vừa tự nói vào đoạn chat (để bạn mở khung trò chuyện trả lời tiếp, vd câu bé hỏi thăm lúc ngồi nghỉ).</summary>
        public void NoteSaid(PetLine line)
        {
            BrainData b = Data;
            if (b == null || string.IsNullOrWhiteSpace(line.Text)) return;
            ChatRules.Add(b, new ChatLine { Text = line.Text, Mood = (int)line.Mood, Utc = _time.UtcNow });
            _pets.Save();
        }

        private bool SendSay(string facts, VoiceMood mood, Func<bool> stillFits, Action<string> done)
        {
            BrainData b = Data;
            if (b == null || string.IsNullOrWhiteSpace(facts) || Mind == null || !Mind.Available || _inFlight || ChatsLeft <= _cfg.WishLineReserve) return false;
            MindPet pet = Sketch();
            if (pet == null) return false;
            var req = new MindRequest
            {
                Kind = (int)MindKind.Say,
                Pet = pet,
                DayFacts = BrainRules.Clean(facts, MindPrompts.SayFactsChars),
                Weather = BrainRules.Clean(WeatherOf?.Invoke(Today), 40),
            };
            _sayMood = mood;
            _sayFits = stillFits;
            _sayDone = done;
            int ticket = _ticket;
            Send(req, MindKind.Say);
            return _ticket != ticket;
        }

        // ------------------------------------------------------------------ Brain thêm 2: bé tự kể chuyện cũ + giấc mơ

        private readonly Random _storyRand = new Random();
        private DateTime _storyCheckUtc;

        /// <summary>Số ngẫu nhiên 0..1 (test gán cố định).</summary>
        public Func<double> Roll { get; set; }

        private double NextRoll() => Roll != null ? Roll() : _storyRand.NextDouble();

        /// <summary>
        /// Mỗi phút 1 lần: sáng ra có giấc mơ chưa kể thì bé kể; không thì thỉnh thoảng (cách nhau ≥ GapMinutes, ≤ PerDay lần/ngày)
        /// bé chợt nhớ 1 chuyện cũ hợp lúc này và kể. Bé đang ngủ / bạn vừa tới (bé đang đón) thì thôi. true = đã nhờ LLM viết.
        /// </summary>
        private bool StoryTick(BrainData b, DateTime now)
        {
            if (_storyCheckUtc != default && now >= _storyCheckUtc && (now - _storyCheckUtc).TotalSeconds < _cfg.StoryCheckSeconds) return false;
            _storyCheckUtc = now;
            PetData p = _pets.Current;
            if (p == null || p.IsSleeping || b.LastVisitUtc == default) return false;
            double inVisit = (now - b.LastVisitUtc).TotalMinutes;
            if (inVisit < (Welcome != WelcomeKind.None ? _cfg.StoryAfterWelcomeMinutes : _cfg.StoryAfterVisitMinutes)) return false;
            int hour = LocalNow.Hour;
            string today = Today;
            if (ReminisceRules.DreamToTell(b, now, hour))
            {
                int dream = b.DreamPending;
                if (AskSay(ReminisceRules.DreamFacts(dream), VoiceMood.Happy, () => !(_pets.Current?.IsSleeping ?? true)))
                {
                    b.DreamPending = -1;
                    _pets.Save();
                    return true;
                }
                return false;   // đang bận / hết lượt: lát nữa kể
            }
            if (!string.IsNullOrEmpty(b.PendingGrowth))   // Brain thêm 4: bé nhận ra mình đã đổi khác
            {
                if (!AskSay(b.PendingGrowth, VoiceMood.Talk, () => !(_pets.Current?.IsSleeping ?? true))) return false;
                b.PendingGrowth = null;
                _pets.Save();
                return true;
            }
            if (b.StoryDay != today) { b.StoryDay = today; b.StoriesToday = 0; }
            if (b.StoriesToday >= ReminisceRules.PerDay || (now - b.LastStoryUtc).TotalMinutes < ReminisceRules.GapMinutes) return false;
            if (NextRoll() >= _cfg.StoryChance) return false;
            string[] hints = ReminisceRules.HintsOf(RainingNow?.Invoke() ?? false, SunnyNow?.Invoke() ?? false, hour);
            BrainMemory m = ReminisceRules.Pick(b, today, hints, NextRoll());
            if (m == null) return false;
            if (!AskSay(ReminisceRules.Facts(m, today, hints), VoiceMood.Talk, () => !(_pets.Current?.IsSleeping ?? true))) return false;
            ReminisceRules.MarkTold(b, m.Text, today);
            b.StoriesToday++;
            b.LastStoryUtc = now;
            _pets.Save();
            return true;
        }

        // ------------------------------------------------------------------ G104: mây suy nghĩ (ThoughtService nhờ)

        /// <summary>Hôm nay bé còn tự nghĩ thành chữ / tự cân nhắc được mấy lần.</summary>
        public int ThinksLeft => LeftOf(Data?.ThinksToday ?? 0, _cfg.ThinksPerDay);
        public int DecidesLeft => LeftOf(Data?.DecidesToday ?? 0, _cfg.DecidesPerDay);

        private int LeftOf(int used, int perDay)
        {
            BrainData b = Data;
            if (b == null) return 0;
            return b.ThinkDay == Today ? Math.Max(0, perDay - used) : perDay;
        }

        /// <summary>Bộ não AI rảnh để nghĩ 1 chuyện ngay lúc này không.</summary>
        public bool CanThink => Data != null && Mind != null && Mind.Available && !_inFlight && _planDone == null;

        /// <summary>
        /// Bé nghĩ thầm về chuyện lúc này, AI viết thành chữ. `tapped` = bạn vừa chạm mây để nghe (tính vào lượt chat, việc nghĩ ngầm phải nhường).
        /// `free` = câu đầu tiên của giai đoạn (không tính lượt). `done` gọi đúng 1 lần: câu, hoặc null (lỗi / bị ngắt). false = chưa nhờ được.
        /// </summary>
        public bool AskThink(string facts, Action<string> done, bool tapped = false, bool free = false)
        {
            BrainData b = Data;
            if (b == null || done == null || string.IsNullOrWhiteSpace(facts) || Mind == null || !Mind.Available) return false;
            if (tapped ? ChatsLeft <= 0 : !free && ThinksLeft <= 0) return false;
            if (_inFlight && (!tapped || !MakeRoom(b))) return false;
            MindPet pet = Sketch();
            if (pet == null) return false;
            var req = new MindRequest
            {
                Kind = (int)MindKind.Think, Pet = pet, DayFacts = BrainRules.Clean(facts, MindPrompts.ThinkFactsChars),
                Weather = BrainRules.Clean(WeatherOf?.Invoke(Today), 40),
            };
            if (!MindRules.Valid(req, out _)) return false;
            if (tapped) CountChat(b);
            else if (!free) CountThought(b, MindKind.Think);
            _thinkDone = r => done(r?.Answer);
            Send(req, MindKind.Think);
            return true;
        }

        /// <summary>
        /// Bé phân vân giữa 2–3 việc não đang muốn làm: AI chọn việc thứ mấy + bé nghĩ gì. `done` gọi đúng 1 lần (-1 = không chọn được).
        /// </summary>
        public bool AskDecide(List<string> options, string facts, Action<int, string> done, bool ritual = false)
        {
            BrainData b = Data;
            if (b == null || done == null || options == null || options.Count < 2 || !CanThink || !ritual && DecidesLeft <= 0) return false;
            MindPet pet = Sketch();
            if (pet == null) return false;
            var req = new MindRequest
            {
                Kind = (int)MindKind.Decide, Ritual = ritual, Pet = pet, DayFacts = BrainRules.Clean(facts, MindPrompts.ThinkFactsChars),
                Weather = BrainRules.Clean(WeatherOf?.Invoke(Today), 40),
            };
            foreach (string o in options)
                if (req.Options.Count < MindRules.MaxDecideOptions) req.Options.Add(BrainRules.Clean(o, MindRules.MaxDecideChars - 1));
            if (!MindRules.Valid(req, out _)) return false;
            if (!ritual) CountThought(b, MindKind.Decide);   // nết riêng: cả đời bé chỉ vài lần, không tính lượt
            _thinkDone = r => done(r != null && r.Choice >= 0 && r.Choice < req.Options.Count ? r.Choice : -1, r?.Reason);
            Send(req, MindKind.Decide);
            return true;
        }

        /// <summary>
        /// G113 · Bé đang chơi cờ ca-rô, phân vân giữa 2–3 ô não thấy hay như nhau: AI chọn ô thứ mấy + bé nghĩ gì. `done` gọi đúng 1 lần
        /// (-1 = không chọn được). false = AI đang bận / hết lượt hôm nay: bé tự chọn bằng não.
        /// </summary>
        public bool AskBoard(List<string> options, string facts, Action<int, string> done)
        {
            BrainData b = Data;
            if (b == null || done == null || options == null || options.Count < 2 || !CanThink) return false;
            BoardRules.Fix(b);
            BoardRules.NewDay(b.Board, Today);
            if (b.Board.AsksToday >= _cfg.BoardAsksPerDay) return false;
            MindPet pet = Sketch();
            if (pet == null) return false;
            var req = new MindRequest { Kind = (int)MindKind.Decide, Board = true, Pet = pet, DayFacts = BrainRules.Clean(facts, MindPrompts.ThinkFactsChars) };
            foreach (string o in options)
                if (req.Options.Count < MindRules.MaxDecideOptions) req.Options.Add(BrainRules.Clean(o, MindRules.MaxDecideChars - 1));
            if (!MindRules.Valid(req, out _)) return false;
            b.Board.AsksToday++;
            _thinkDone = r => done(r != null && r.Choice >= 0 && r.Choice < req.Options.Count ? r.Choice : -1, r?.Reason);
            Send(req, MindKind.Decide);
            return true;
        }

        /// <summary>G113 · Xong 1 ván cờ ca-rô: bé nhớ thắng thua, rút bài học vào não (có trần mỗi ngày).</summary>
        /// <param name="side">Bé mình chơi bên nào (0 / 1).</param>
        public void KeepBoard(BoardGame g, float wit, int side = 0)
        {
            BrainData b = Data;
            if (b == null || g == null) return;
            BoardRules.Keep(b, g, side, wit, Today);
            _pets.Save();
        }

        /// <summary>G113 · Hết buổi chơi: nhớ thành 1 chuyện để lúc trò chuyện kể lại.</summary>
        public void RememberBoard(string foe, int won, int lost, int drawn)
        {
            BrainData b = Data;
            if (b == null || won + lost + drawn <= 0) return;
            BrainRules.Remember(b, BoardRules.MemoryLine(foe, won, lost, drawn), Today, 2);
            _pets.Save();
        }

        /// <summary>G113 · "Bài học còn in trong đầu" đã dùng được: thôi nhắc.</summary>
        public void UsedLesson()
        {
            BrainData b = Data;
            if (b?.Board == null || b.Board.LastLesson < 0) return;
            b.Board.LastLesson = -1;
            _pets.Save();
        }

        private void CountThought(BrainData b, MindKind kind)
        {
            string today = Today;
            if (b.ThinkDay != today)
            {
                b.ThinkDay = today;
                b.ThinksToday = b.DecidesToday = 0;
            }
            if (kind == MindKind.Decide)
            {
                b.DecidesToday++;
                b.LastDecideUtc = _time.UtcNow;
            }
            else
            {
                b.ThinksToday++;
                b.LastThinkUtc = _time.UtcNow;
            }
        }

        private void CountChat(BrainData b)
        {
            string today = Today;
            if (b.ChatDay != today)
            {
                b.ChatDay = today;
                b.ChatsToday = 0;
            }
            b.ChatsToday++;
        }

        /// <summary>Việc nghĩ thầm / phân vân xong, hỏng hoặc bị ngắt: trả lời người nhờ đúng 1 lần.</summary>
        private void FinishThink(MindReply r)
        {
            Action<MindReply> done = _thinkDone;
            _thinkDone = null;
            done?.Invoke(r);
        }

        /// <summary>Việc nào chạy xong bé sẽ nói / nghĩ ra ngay trước mặt bạn.</summary>
        private static bool Shows(MindKind k) =>
            k == MindKind.Chat || k == MindKind.Wish || k == MindKind.Say || k == MindKind.Ponder || k == MindKind.Think || k == MindKind.Decide;

        private void Working(MindKind kind, bool on)
        {
            if (on)
            {
                Working(kind, false);
                if (!Shows(kind)) return;
                _shown = kind;
                _bus.Publish(new MindWorking(kind, true));
                return;
            }
            if (!_shown.HasValue) return;
            MindKind was = _shown.Value;
            _shown = null;
            _bus.Publish(new MindWorking(was, false));
        }

        /// <summary>
        /// Bạn đang chờ bé (chat, chạm mây): việc nghĩ ngầm nhường chỗ. false = đang nghĩ chiến thuật / đang trả lời bạn, không ngắt được.
        /// </summary>
        private bool MakeRoom(BrainData b)
        {
            if (!_inFlight) return true;
            if (_sentKind == MindKind.Plan || _sentKind == MindKind.Chat) return false;
            _inFlight = false;   // ngẫm lại / nghĩ câu / tâm trạng: để sau
            _ticket++;
            Mind.Cancel();
            Working(_sentKind, false);
            if (_sentKind == MindKind.Ponder) PonderDone?.Invoke(-1, null);
            if (_sentKind == MindKind.Reflect && b.ReflectTries > 0) b.ReflectTries--;   // không tính lần thử bị ngắt
            FinishThink(null);
            return true;
        }

        /// <summary>Nhờ LLM viết câu bé trả lời (đang nghĩ việc ngầm thì nhường, đang nghĩ chiến thuật / chat khác thì thôi).</summary>
        private bool AskChat(BrainData b, OwnerSaid said, VoiceMood mood)
        {
            if (Mind == null || !Mind.Available || ChatsLeft <= 0) return false;
            if (!MakeRoom(b)) return false;
            MindPet pet = Sketch();
            if (pet == null) return false;
            var req = new MindRequest
            {
                Kind = (int)MindKind.Chat,
                Pet = pet,
                Said = Kinship.FromOwner(said.Text),   // "mình" của người chơi không phải "mình" của bé (G106)
                DayFacts = BrainRules.Clean(ChatRules.Gist(said, b.OwnerName) + (AwayNow != null ? " " + AwayStory.Facts(AwayNow, 2) : ""), MindRules.MaxFactsChars),
                Weather = BrainRules.Clean(WeatherOf?.Invoke(Today), 40),
            };
            List<string> talk = ChatRules.Recent(b, MindRules.MaxTalkLines + 1, pet.Name, b.OwnerName);
            if (talk.Count > 0) talk.RemoveAt(talk.Count - 1);   // câu vừa gõ đã ở Said
            foreach (string t in talk) req.Talk.Add(BrainRules.Clean(t.StartsWith(pet.Name + ":", StringComparison.Ordinal) ? t : "Bạn:" + Kinship.FromOwner(t.Substring(t.IndexOf(':') + 1)), MindRules.MaxTalkChars));
            _chatMood = mood;
            int ticket = _ticket;
            Send(req, MindKind.Chat);
            return _ticket != ticket;   // đã gửi (trả lời / lỗi có thể về ngay trong lượt này, tự ghi vào đoạn chat)
        }

        /// <summary>
        /// Phase 22 (G40): lớp phản ứng hỏi "tới lúc nhờ LLM chọn tâm trạng chưa" (null = chưa) + nhận kết quả
        /// (choice từ 0, -1 = lỗi / không hỏi được → lớp phản ứng tự chọn ngay). Không nối thì bé chỉ dùng luật.
        /// </summary>
        public Func<PonderAsk> PonderSource { get; set; }
        public Action<int, string> PonderDone { get; set; }

        private void Say(PetLine line, float minutes)
        {
            if (_lines.Count >= 4) _lines.RemoveAt(0);
            _lines.Add(new KeyValuePair<PetLine, DateTime>(line, _time.UtcNow.AddMinutes(minutes)));
        }

        /// <summary>Giờ bạn hay ghé vườn (-1 = bé chưa nhận ra).</summary>
        public int UsualVisitHour => BrainRules.UsualHour(Data?.VisitHours, out _);

        /// <summary>Bây giờ có đúng giờ bạn hay ghé không (±1 giờ): bé ngóng bạn từ trước.</summary>
        public bool AtUsualHour
        {
            get
            {
                int h = UsualVisitHour;
                if (h < 0) return false;
                int now = LocalNow.Hour;
                int d = Math.Abs(now - h);
                return Math.Min(d, 24 - d) <= 1;
            }
        }

        private void OnCare(CareDone e)
        {
            if (e.Result != CareResult.Ok) return;
            switch (e.Kind)
            {
                case CareKind.Feed:
                {
                    BrainData b = Data;
                    if (b != null) b.FeedHours[LocalNow.Hour]++;
                    Owner(OwnerAct.Feed);
                    Learn(ActivityKind.Feed, (TraitKind.Greedy, _cfg.FeedGreedy));
                    break;
                }
                case CareKind.Bathe:
                    Owner(OwnerAct.Bath);
                    Learn(ActivityKind.Bath);
                    IntentHit(WishKind.Bath, -1);
                    break;
                case CareKind.Sleep:
                    Owner(OwnerAct.Bedtime);
                    Learn(null, (TraitKind.Lazy, _cfg.SleepLazy));
                    IntentHit(WishKind.Nap, -1);
                    break;
                case CareKind.Workout: Learn(ActivityKind.Train, (TraitKind.Lazy, _cfg.WorkoutLazy), (TraitKind.Competitive, _cfg.WorkoutCompetitive)); break;
                case CareKind.Pet:   // vuốt liên tục: 1 lần mỗi CuddleGapSeconds
                    if (TodayIntent?.Kind == (int)WishKind.Cuddle && ++_cuddles >= _cfg.IntentCuddles) IntentHit(WishKind.Cuddle, -1);
                    DateTime now = _time.UtcNow;
                    if ((now - _lastCuddleUtc).TotalSeconds < _cfg.CuddleGapSeconds) return;
                    _lastCuddleUtc = now;
                    Owner(OwnerAct.Cuddle);
                    Learn(ActivityKind.Cuddle, (TraitKind.Clingy, _cfg.CuddleClingy));
                    break;
            }
        }

        // ------------------------------------------------------------------ Phase 27: lịch của chủ, chờ, nhắc, tin, tự lập

        private float HalfLife => SpeciesMind.For((Species)(Data?.Species ?? 0)).HabitHalfLifeHours;

        /// <summary>
        /// Chủ vừa làm 1 việc với bé: bé ghi vào lịch của chủ + nhật ký 7 ngày. Đúng lúc bé đang chờ thì bé tin chủ hơn; được chăm
        /// thì bé bớt tự lo (`care` = việc chăm thật, không tính lần ghé vườn).
        /// </summary>
        private void Owner(OwnerAct act, bool care = true)
        {
            BrainData b = Data;
            if (b == null) return;
            DateTime now = _time.UtcNow, local = LocalNow;
            bool onTime = OwnerRules.OnTime(b.Owner, act, local);
            if (!OwnerRules.Observe(b.Owner, act, now, local, HalfLife)) return;
            OwnerRules.Today(b.Days, Today).Acts[(int)act]++;
            SpeciesMind sm = SpeciesMind.For((Species)b.Species);
            if (onTime)
            {
                b.Owner.OnTime[(int)act]++;
                OwnerRules.AddTrust(b, _cfg.TrustOnTime * sm.TrustRate);
            }
            else if (care) OwnerRules.AddTrust(b, _cfg.TrustCare * sm.TrustRate);
            if (care) OwnerRules.AddSelfReliance(b, _cfg.SelfRelianceCare);
        }

        private void Hunted(HuntFinished e)
        {
            BrainData b = Data;
            if (b == null) return;
            if (!e.Auto) Owner(OwnerAct.Hunt, false);
            DayLog d = OwnerRules.Today(b.Days, Today);
            d.Hunts++;
            if (e.Won) d.HuntWins++;
            if (e.Auto) d.AutoHunts++;
            if (e.Unlocked) BrainRules.Remember(b, "Bạn dạy mình đi săn đủ rồi, giờ mình tự săn được theo cách của bạn", Today, 3);
            if (e.Auto && e.Won && b.Hunt != null && b.Hunt.AutoWins == 1)
                BrainRules.Remember(b, "Lần đầu mình tự săn thắng, đánh y như bạn dạy", Today, 3);
            _pets.Save();
        }

        /// <summary>Bé đã chờ hụt việc quen hôm nay (chủ không tới): bớt tin, nhớ lại chuyện đó.</summary>
        private void CheckMisses(BrainData b)
        {
            foreach (OwnerAct act in OwnerRules.TakeMisses(b.Owner, _time.UtcNow, LocalNow, Today))
            {
                OwnerRules.AddTrust(b, _cfg.TrustMissed);
                if (act == OwnerAct.Feed) BrainRules.Remember(b, "Tới giờ ăn mà chờ mãi không thấy bạn", Today, 2);
            }
        }

        /// <summary>
        /// Bé đang trông chờ chủ làm gì (30 phút trước tới 30 phút sau giờ quen đã chắc). null = không chờ. Lớp phản ứng dùng để
        /// bé ra chòi ăn / ra hồ / ra ngồi chờ / về ổ ngủ từ trước.
        /// </summary>
        public OwnerAct? Expecting => Data == null ? null : OwnerRules.Expecting(Data, _time.UtcNow, LocalNow);

        /// <summary>Lời nhắc trước giờ quen: lúc nói theo việc.</summary>
        public static MindCue RemindCue(OwnerAct act)
        {
            switch (act)
            {
                case OwnerAct.Bath: return MindCue.RemindBath;
                case OwnerAct.Play: return MindCue.RemindPlay;
                case OwnerAct.Bedtime: return MindCue.RemindBed;
                case OwnerAct.Walk: return MindCue.RemindWalk;
                default: return MindCue.RemindFeed;
            }
        }

        /// <summary>
        /// Mỗi phút: bé tự nhắc trước giờ quen (câu do bộ não LLM nghĩ sẵn theo tính nết; không có câu thì chỉ kêu, View nghe
        /// <see cref="PetExpects"/>), tính chờ hụt, ghi trời vào nhật ký 7 ngày.
        /// </summary>
        private void OwnerTick(BrainData b, DateTime now)
        {
            if (_ownerTickUtc != default && now >= _ownerTickUtc && (now - _ownerTickUtc).TotalSeconds < 60) return;
            _ownerTickUtc = now;
            DateTime local = LocalNow;
            string day = Today;
            CheckMisses(b);
            int empty = OwnerRules.JudgePastDays(b.Days, day);   // hôm qua chủ ở vườn mà chẳng chăm gì: bé quen tự lo hơn
            if (empty > 0) OwnerRules.AddSelfReliance(b, _cfg.SelfRelianceEmptyDay * empty);
            OwnerAct? want = OwnerRules.Expecting(b, now, local);
            if (want.HasValue && OwnerRules.TakeReminder(b.Owner, want.Value, day))
            {
                string line = TakeThought(RemindCue(want.Value));
                Say(PetLine.Words(line, VoiceMood.Ask), _cfg.VoiceLineMinutes);   // không có câu LLM thì bé kêu "meo?" đòi
                _bus.Publish(new PetExpects(want.Value, line));
            }
            string env = day + "#" + local.Hour;
            if (_envKey != env)
            {
                _envKey = env;
                DayLog d = OwnerRules.Today(b.Days, day);
                if (RainingNow?.Invoke() ?? false) d.Rain++;
                else if (SunnyNow?.Invoke() ?? false) d.Sun++;
                if (local.Hour >= 21 || local.Hour < 5) d.Night++;
            }
        }

        /// <summary>Brain thêm 4: tính nết lớn theo cách bạn đối xử; đổi hẳn sang mức mới thì bé sẽ nói ra (LLM viết, lúc rảnh).</summary>
        private void Treat(TreatKind t)
        {
            BrainData b = Data;
            if (b == null) return;
            string facts = TreatmentRules.Apply(b, t, Today);
            if (facts != null) b.PendingGrowth = facts;
            _pets.Save();
        }

        /// <summary>Bé vừa cùng bạn làm 1 việc: đếm thói quen + đổi tính nết.</summary>
        private void Learn(ActivityKind? activity, params (TraitKind kind, float delta)[] drift)
        {
            BrainData b = Data;
            if (b == null) return;
            if (activity.HasValue) BrainRules.Count(b, activity.Value);
            string day = Today;
            foreach ((TraitKind kind, float delta) in drift) BrainRules.Nudge(b, kind, delta, day);
            _pets.Save();
        }

        private void Reset()
        {
            _intentOptions = null;
            _lines.Clear();
            _cuddles = 0;
            _reflectEntry = null;
            if (_inFlight) Mind?.Cancel();
            _inFlight = false;
            _ticket++;
            Working(_sentKind, false);
            FinishThink(null);
            FinishPlan(null);
        }

        // ------------------------------------------------------------------ bộ não LLM

        private void OnDiary(DiaryWritten e)
        {
            if (e.Entry == null || string.IsNullOrEmpty(e.Entry.Day)) return;
            BrainData b = Data;
            if (b == null || b.ReflectDay == e.Entry.Day) return;
            _reflectEntry = e.Entry;   // Update sẽ hỏi bộ não LLM (nếu có mạng) để bé viết lại trang này
        }

        /// <summary>
        /// Trang mới nhất chưa được AI viết lại (app bị tắt lúc AI đang viết, thường gặp vì viết lâu): thử lại, tối đa 2 lần / trang
        /// để model lỗi không hỏi mãi.
        /// </summary>
        private void RearmReflect(BrainData b)
        {
            DiaryEntry latest = Diary?.Latest;
            if (latest == null || string.IsNullOrEmpty(latest.Day) || b.ReflectDay == latest.Day) return;
            if (b.ReflectTryDay == latest.Day && b.ReflectTries >= 2) return;
            _reflectEntry = latest;
        }

        /// <summary>Gọi đều đặn (mỗi giây) khi đang ở vườn: đến lúc thì hỏi bộ não LLM (ngẫm lại / nghĩ câu nói).</summary>
        public void Update()
        {
            BrainData b = Data;
            if (b == null) return;
            DateTime now = _time.UtcNow;
            OwnerTick(b, now);
            if (NeedsDay(b)) StartDay(b, now);   // sang ngày mới: bé chọn điều mong nhất hôm nay (luật ngay, hoặc nhờ AI chọn)
            if (_inFlight)
            {
                if ((now - _sentUtc).TotalSeconds < Math.Max(_cfg.TimeoutSeconds, Mind?.TimeoutSeconds ?? 0f)) return;
                _inFlight = false;   // quá lâu: thôi, lần sau hỏi lại
                _ticket++;
                Mind?.Cancel();
                Working(_sentKind, false);
                Fail("timeout");
                FinishThink(null);
                if (_sentKind == MindKind.Ponder) PonderDone?.Invoke(-1, null);
            }
            if (_planDone != null || now < _retryUtc) return;
            if (!MindReady)
            {
                if (_reflectEntry != null && (Mind == null || !Mind.Available || CallsLeft <= 0)) _reflectEntry = null;   // không hỏi được: giữ trang luật viết
                return;
            }
            if (_reflectEntry == null) RearmReflect(b);
            if (_reflectEntry != null)
            {
                if (b.ReflectTryDay != _reflectEntry.Day)
                {
                    b.ReflectTryDay = _reflectEntry.Day;
                    b.ReflectTries = 0;
                }
                b.ReflectTries++;
                Send(ReflectRequest(_reflectEntry), MindKind.Reflect);
                return;
            }
            bool stale = b.Thoughts.Count < _cfg.MinThoughts || (now - b.ThoughtsUtc).TotalHours >= _cfg.ThoughtsHours;
            if (stale)
            {
                Send(ThoughtsRequest(), MindKind.Thoughts);
                return;
            }
            if (StoryTick(b, now)) return;   // Brain thêm 2: thỉnh thoảng bé tự kể chuyện cũ / sáng ra kể giấc mơ
            if (PonderSource != null && CallsLeft > _cfg.PonderReserve)   // Phase 22: lúc này bé thấy sao (lớp phản ứng quyết khi nào hỏi)
            {
                PonderAsk ask = PonderSource();
                if (ask != null) Send(PonderRequest(ask), MindKind.Ponder);
            }
        }

        private MindRequest PonderRequest(PonderAsk ask)
        {
            MindPet pet = Sketch();
            if (pet == null || ask.Options == null || ask.Options.Count < 2) return null;
            var req = new MindRequest
            {
                Kind = (int)MindKind.Ponder,
                Pet = pet,
                Day = Today,
                Weather = BrainRules.Clean(WeatherOf?.Invoke(Today), 40),
                DayFacts = BrainRules.Clean(ask.Facts, MindRules.MaxFactsChars),
            };
            foreach (string o in ask.Options)
            {
                string c = BrainRules.Clean(o, MindRules.MaxOptionChars);
                if (c != null && req.Options.Count < MindRules.MaxOptions) req.Options.Add(c);
            }
            return req.Options.Count >= 2 ? req : null;
        }

        /// <summary>
        /// Lấy 1 câu nghĩ sẵn cho lúc `cue` (dùng rồi bỏ đi, không lặp). null = hết câu cho lúc đó (bé chỉ kêu).
        /// </summary>
        public string TakeThought(MindCue cue)
        {
            BrainData b = Data;
            if (b?.Thoughts == null) return null;
            for (int i = 0; i < b.Thoughts.Count; i++)
            {
                if (b.Thoughts[i].Cue != (int)cue) continue;
                string t = BrainRules.CleanThought(b.Thoughts[i].Text);   // câu cũ đã lưu trước bản lọc mới cũng qua lọc
                b.Thoughts.RemoveAt(i);
                if (t == null) { i--; continue; }
                return Kinship.Dress(t, b.OwnerCall);   // câu lưu từ bản trước còn "bạn", "mình" (G106)
            }
            return null;
        }

        /// <summary>Lúc nói của ChatterService → lúc của câu nghĩ sẵn (rảnh rỗi lúc mưa / tối / sáng sớm thì dùng câu cho lúc đó).</summary>
        public static MindCue? CueOf(ChatterCue c, bool raining, int hour)
        {
            switch (c)
            {
                case ChatterCue.Idle:
                    if (raining) return MindCue.Rain;
                    if (hour >= 20 || hour < 5) return MindCue.Night;
                    if (hour < 10) return MindCue.Morning;
                    return MindCue.Idle;
                case ChatterCue.Tapped: return MindCue.Tapped;
                case ChatterCue.Fed: return MindCue.Fed;
                case ChatterCue.Bathed: return MindCue.Bathed;
                case ChatterCue.Played: return MindCue.Played;
                case ChatterCue.Greeted: return MindCue.Greeted;
                case ChatterCue.WishDone: return MindCue.WishDone;
                case ChatterCue.Cooked: return MindCue.Cooked;
                case ChatterCue.Gift: return MindCue.Gift;
                case ChatterCue.Trick: return MindCue.Trick;
                default: return null;
            }
        }

        /// <summary>
        /// Xin chiến thuật cho trận sắp đấu: có mạng + còn lượt thì hỏi bộ não LLM, không thì luật tính ngay.
        /// `done` luôn được gọi đúng 1 lần (gọi <see cref="ResolvePlanNow"/> khi hết giờ chờ để lấy chiến thuật luật tính).
        /// </summary>
        public void RequestPlan(MindFoe foe, Action<BattlePlan> done)
        {
            BrainData b = Data;
            FinishPlan(null);   // yêu cầu cũ còn treo: trả luật tính cho nó
            if (b == null)
            {
                done?.Invoke(new BattlePlan());
                return;
            }
            int day = LocalNow.DayOfYear;
            if (_plansDay != day)
            {
                _plansDay = day;
                _plansToday = 0;
            }
            _planDone = done;
            _planFoe = foe;
            if (!MindReady || _inFlight || _plansToday >= _cfg.PlansPerDay || _time.UtcNow < _retryUtc)
            {
                FinishPlan(null);
                return;
            }
            _plansToday++;
            Send(PlanRequest(foe), MindKind.Plan);
        }

        /// <summary>Hết giờ chờ chiến thuật: dùng luật tính ngay (trả lời LLM tới muộn thì bỏ).</summary>
        public void ResolvePlanNow() => FinishPlan(null);

        /// <summary>
        /// Trận bé tự đánh bắt đầu (<see cref="IPlanSource"/>): trả chiến thuật luật tính dùng ngay; có bộ não LLM thì nhờ nghĩ thêm,
        /// nghĩ xong (trước <see cref="EndPlan"/>) thì gọi `better` 1 lần. LLM lỗi / quá giờ thì thôi, trận cứ đánh theo luật tính.
        /// </summary>
        public BattlePlan StartPlan(MindFoe foe, Action<BattlePlan> better)
        {
            BattlePlan now = null;
            bool sync = true;
            RequestPlan(foe, p =>
            {
                if (sync) now = p;   // không nhờ được LLM: luật tính trả ngay trong lúc gọi
                else if (p != null && p.FromMind) better?.Invoke(p);
            });
            sync = false;
            return now ?? BrainRules.LocalPlan(Data, foe);
        }

        /// <summary>Ẩn app: thôi việc LLM đang làm (không tính là lỗi, không phải chờ lại). Quay lại app thì Update nhờ lại từ đầu.</summary>
        public void Interrupt()
        {
            if (!_inFlight) return;
            _inFlight = false;
            _ticket++;
            Mind?.Cancel();
            Working(_sentKind, false);
            FinishThink(null);
            if (_sentKind == MindKind.Plan) FinishPlan(null);
            if (_sentKind == MindKind.Ponder) PonderDone?.Invoke(-1, null);
        }

        /// <summary>Hết trận: thôi chờ chiến thuật; LLM đang nghĩ chiến thuật thì dừng (việc khác như ngẫm lại thì để chạy tiếp).</summary>
        public void EndPlan()
        {
            if (_planDone == null) return;
            _planDone = null;
            if (!_inFlight || _sentKind != MindKind.Plan) return;
            _inFlight = false;
            _ticket++;
            Mind?.Cancel();
        }

        /// <summary>Có đang chờ chiến thuật không.</summary>
        public bool PlanPending => _planDone != null;

        private void FinishPlan(BattlePlan fromMind)
        {
            if (_planDone == null) return;
            Action<BattlePlan> done = _planDone;
            _planDone = null;
            BattlePlan plan = fromMind ?? BrainRules.LocalPlan(Data, _planFoe);
            BrainData b = Data;
            if (b != null)
            {
                b.Plan = plan.Clone();
                _pets.Save();
            }
            done?.Invoke(plan);
        }

        // ---- gửi + nhận ----

        private void Send(MindRequest req, MindKind kind)
        {
            BrainData b = Data;
            if (b == null || req == null || !MindRules.Valid(req, out _))
            {
                if (kind == MindKind.Plan) FinishPlan(null);
                if (kind == MindKind.Intent) DecideLocally();
                if (kind == MindKind.Ponder) PonderDone?.Invoke(-1, null);
                if (kind == MindKind.Think || kind == MindKind.Decide) FinishThink(null);
                return;
            }
            string today = Today;
            if (kind == MindKind.Chat || kind == MindKind.Wish || kind == MindKind.Say) CountChat(b);   // chat có lượt riêng: chủ nói chuyện không làm bé hết lượt ngẫm lại
            else if (kind != MindKind.Think && kind != MindKind.Decide)   // mây suy nghĩ cũng có lượt riêng (CountThought)
            {
                if (b.MindDay != today)
                {
                    b.MindDay = today;
                    b.MindCallsToday = 0;
                }
                b.MindCallsToday++;
            }
            b.MindCallsTotal++;
            _pets.Save();
            _inFlight = true;
            _sentKind = kind;
            _sentUtc = _time.UtcNow;
            _clock.Restart();
            int ticket = ++_ticket;
            string petId = _pets.Current?.Id;
            Working(kind, true);
            Mind.Think(req, (reply, error) =>
            {
                if (ticket != _ticket || _pets.Current?.Id != petId) return;   // quá hạn / đã có thú mới: bỏ
                _inFlight = false;
                MindReply clean = MindRules.Sanitize(reply, kind);
                Measure(kind, _clock.ElapsedMilliseconds, clean != null);
                Working(kind, false);
                if (kind == MindKind.Think || kind == MindKind.Decide)   // mây suy nghĩ: hỏng thì mây chỉ có hình, không phải chờ lại việc ngầm
                {
                    LastError = clean == null ? error ?? "empty" : null;
                    if (clean != null) LastModel = clean.Model;
                    FinishThink(clean);
                    _pets.Save();
                    return;
                }
                if (clean == null && (kind == MindKind.Wish || kind == MindKind.Say))   // không viết được: bé đã kêu / có đám mây rồi
                {
                    LastError = error ?? "empty";
                    return;
                }
                if (clean == null && kind == MindKind.Chat)   // không trả lời được: bé đã kêu rồi, không phải chờ lại việc ngầm
                {
                    LastError = error ?? "empty";
                    ChatRules.Add(Data, new ChatLine { Mood = (int)_chatMood, Utc = _time.UtcNow });
                    _pets.Save();
                    return;
                }
                if (clean == null)
                {
                    Fail(error ?? "empty");
                    if (kind == MindKind.Reflect) _reflectEntry = null;   // giữ trang luật viết
                    if (kind == MindKind.Plan) FinishPlan(null);
                    if (kind == MindKind.Intent) DecideLocally();
                    if (kind == MindKind.Ponder) PonderDone?.Invoke(-1, null);
                    return;
                }
                LastError = null;
                LastModel = clean.Model;
                Apply(kind, clean, req);
            });
        }

        private void Fail(string error)
        {
            LastError = error;
            _retryUtc = _time.UtcNow.AddMinutes(_cfg.RetryMinutes);
            _log?.Warn("[PawAI] Bộ não LLM chưa trả lời được (" + error + "): bé dùng bộ não cục bộ");
            if (_planDone != null) FinishPlan(null);
        }

        private void Apply(MindKind kind, MindReply r, MindRequest req)
        {
            BrainData b = Data;
            if (b == null) return;
            string today = Today;
            switch (kind)
            {
                case MindKind.Reflect:
                    if (r.Diary != null) Diary?.Rewrite(req.Day, r.Diary);
                    if (r.Summary != null) b.SelfSummary = r.Summary;
                    foreach (string m in r.Memories) BrainRules.Remember(b, m, req.Day, 2);
                    for (int i = 0; i < r.Nudges.Count && i < BrainRules.TraitCount; i++)
                        if (Math.Abs(r.Nudges[i]) > 1e-4f) BrainRules.Nudge(b, (TraitKind)i, r.Nudges[i], today);
                    b.ReflectDay = req.Day;
                    if (r.Thoughts.Count > 0) SetThoughts(b, r.Thoughts);
                    Dream(b, r.Dream);
                    _reflectEntry = null;
                    _log?.Info("[PawAI] Bé ngẫm lại ngày " + req.Day + " bằng bộ não LLM");
                    break;
                case MindKind.Thoughts:
                    SetThoughts(b, r.Thoughts);
                    break;
                case MindKind.Plan:
                    FinishPlan(r.Plan);
                    break;
                case MindKind.Intent:   // bộ não AI chọn việc thứ mấy (luật đã kiểm danh sách: việc nào cũng làm được)
                {
                    List<IntentOption> opts = _intentOptions;
                    DayIntent pending = b.Intent;
                    if (opts == null || pending == null || !pending.Pending) return;
                    if (r.Choice < 0 || r.Choice >= opts.Count) DecideLocally();
                    else SetIntent(b, opts[r.Choice], r.Reason, true);
                    return;   // SetIntent đã lưu + báo
                }
                case MindKind.Ponder:   // Phase 22: LLM chọn tâm trạng lúc này (lớp phản ứng lưu + nghiêng việc bé làm)
                    PonderDone?.Invoke(r.Choice, r.Reason);
                    break;
                case MindKind.Wish:   // mốc 6: bé xin điều bé mong (chỉ nói khi bé vẫn còn mong điều đó)
                {
                    WishState now = WishNow?.Invoke();
                    if (now == null || now.StartUtc != _wishAsked) return;
                    _bus.Publish(new PetAnswered(PetLine.Words(r.Answer, VoiceMood.Ask)));
                    return;
                }
                case MindKind.Say:   // bé tự nói về chuyện lúc này (chỉ nói khi chuyện đó vẫn còn đúng)
                {
                    Func<bool> fits = _sayFits;
                    Action<string> done = _sayDone;
                    _sayFits = null;
                    _sayDone = null;
                    if (fits != null && !fits()) return;
                    if (done != null) done(r.Answer);
                    else _bus.Publish(new PetAnswered(PetLine.Words(r.Answer, _sayMood)));
                    return;
                }
                case MindKind.Chat:   // mốc 5: bé trả lời chủ
                {
                    PetLine line = PetLine.Words(r.Answer, _chatMood);
                    ChatRules.Add(b, new ChatLine { Text = r.Answer, Mood = (int)_chatMood, Utc = _time.UtcNow });
                    _pets.Save();
                    _bus.Publish(new PetAnswered(line));
                    return;
                }
            }
            _pets.Save();
            _bus.Publish(new BrainUpdated(kind));
        }

        /// <summary>
        /// Phase 26: bộ não LLM chọn giấc mơ khi ngẫm lại ngày (bé chưa lên Adult) → đẩy nhẹ điều bé muốn về hệ đó + bé ghi vào nhật ký
        /// (mỗi ngày 1 giấc mơ). Không nêu tên hệ: người chơi chỉ thấy bé mơ gì.
        /// </summary>
        private void Dream(BrainData b, int dream)
        {
            PetData p = _pets.Current;
            if (dream < 0 || p?.Growth == null || p.Growth.Stage >= EvolutionStage.Adult || b.Recall == null) return;
            if (!ElementDesire.Dream(b.Recall, p.Hidden?.Personality ?? Personality.Calm, dream)) return;
            b.DreamPending = dream;   // Brain thêm 2: sáng ra bé kể giấc mơ cho bạn
            b.DreamUtc = _time.UtcNow;
            string today = Today;
            List<string> felt = RecallRules.FeelingsOf(b.Recall, today);
            bool dreamt = false;
            if (felt != null)
                foreach (string f in felt)
                    if (f != null && f.StartsWith("Đêm qua mình mơ", StringComparison.Ordinal)) dreamt = true;
            if (!dreamt) RecallRules.Jot(b.Recall, today, ElementDesire.DreamLine(dream));
        }

        // ---- điều mong nhất hôm nay (Phase 14.5) ----

        private bool NeedsDay(BrainData b)
        {
            if (IntentOptions == null || _pets.Current == null) return false;
            DayIntent it = b.Intent;
            if (it == null || it.Day != Today) return true;
            return it.Pending && !(_inFlight && _sentKind == MindKind.Intent);   // đang chờ AI mà không còn hỏi (quá giờ / ẩn app / mở lại game)
        }

        /// <summary>
        /// Bé chọn điều mong nhất hôm nay: luật xếp hạng những việc làm được hôm nay; có bộ não AI rảnh thì AI chọn trong mấy việc
        /// điểm cao nhất + nói vì sao (chờ trả lời: chưa nghiêng mong muốn), không thì lấy việc điểm cao nhất ngay.
        /// </summary>
        private void StartDay(BrainData b, DateTime now)
        {
            string today = Today;
            DayIntent next = Carry(b.Intent, today);
            PetData p = _pets.Current;
            List<IntentOption> ranked = DayIntents.Rank(IntentOptions?.Invoke(), b, p.Hidden?.Personality ?? Personality.Calm,
                                                        RainyDay?.Invoke() ?? false, next.PrevKind, DayIntents.Seed(p.Hidden?.Seed ?? 0U, today));
            _intentOptions = ranked;
            if (ranked.Count == 0)   // hôm nay chẳng có gì để mong (vd giỏ trống, chưa có đồ chơi...): thôi
            {
                b.Intent = next;
                _pets.Save();
                return;
            }
            if (ranked.Count >= 2 && !_inFlight && _planDone == null && now >= _retryUtc && MindReady)
            {
                IntentOption first = ranked[0];
                next.Kind = first.Kind;
                next.Value = first.Value;
                next.Label = first.Label;
                next.Pending = true;
                b.Intent = next;
                Send(IntentRequest(ranked, next), MindKind.Intent);
                return;
            }
            b.Intent = next;
            SetIntent(b, ranked[0], null, false);
        }

        /// <summary>Bộ não AI không chọn được (lỗi / quá giờ): lấy việc điểm cao nhất của luật.</summary>
        private void DecideLocally()
        {
            BrainData b = Data;
            if (b?.Intent == null || !b.Intent.Pending) return;
            if (_intentOptions == null || _intentOptions.Count == 0)
            {
                b.Intent.Pending = false;
                b.Intent.Kind = -1;
                _pets.Save();
                return;
            }
            SetIntent(b, _intentOptions[0], null, false);
        }

        private void SetIntent(BrainData b, IntentOption o, string reason, bool fromMind)
        {
            DayIntent it = Carry(b.Intent, Today);
            it.Kind = o.Kind;
            it.Value = o.Value;
            it.Label = o.Label;
            it.FromMind = fromMind;
            it.Reason = reason ?? DayIntents.Reason((WishKind)o.Kind, RainyDay?.Invoke() ?? false);
            b.Intent = it;
            _intentOptions = null;
            _cuddles = 0;
            // bộ não LLM chọn thì bé nói vì sao (câu LLM); luật chọn thì im: đám mây mong muốn đầu ngày nghiêng theo điều này
            if (fromMind && !string.IsNullOrWhiteSpace(reason)) Say(PetLine.Words(reason, VoiceMood.Ask), _cfg.IntentLineMinutes);
            _pets.Save();
            _log?.Info("[PawAI] Hôm nay bé muốn " + o.Label + (fromMind ? " (bộ não AI chọn)" : ""));
            _bus.Publish(new BrainUpdated(MindKind.Intent));
        }

        /// <summary>Ý định mới cho `today`, mang theo chuyện hôm qua (hôm qua mong gì, có được chiều không).</summary>
        private static DayIntent Carry(DayIntent old, string today)
        {
            var d = new DayIntent { Day = today };
            if (old == null) return d;
            if (old.Day != today)
            {
                d.PrevKind = old.Kind;
                d.PrevLabel = old.Label;
                d.PrevDone = old.Done;
            }
            else
            {
                d.PrevKind = old.PrevKind;
                d.PrevLabel = old.PrevLabel;
                d.PrevDone = old.PrevDone;
            }
            return d;
        }

        /// <summary>Bạn vừa làm 1 việc cho bé: đúng điều bé mong nhất hôm nay thì bé nhớ, vui thêm, bám bạn hơn chút.</summary>
        private void IntentHit(WishKind kind, int value)
        {
            BrainData b = Data;
            DayIntent it = TodayIntent;
            if (b == null || it == null || it.Kind != (int)kind) return;
            if (it.Value >= 0 && value != it.Value) return;   // thèm đúng quả / món / đồ chơi / trò đó
            it.Done = true;
            string day = Today;
            BrainRules.Remember(b, DayIntents.Memory(it.Label), day, 1);
            BrainRules.Nudge(b, TraitKind.Clingy, _cfg.IntentClingy, day);
            if (_pets.HasPet && _cfg.IntentMood > 0f) _pets.Care(NeedType.Mood, _cfg.IntentMood);
            Say(Line(MindCue.WishDone, VoiceMood.Happy), _cfg.VisitLineMinutes);
            _pets.Save();
            _log?.Info("[PawAI] Bạn chiều bé đúng điều bé mong nhất hôm nay: " + it.Label);
            _bus.Publish(new BrainUpdated(MindKind.Intent));
        }

        private static ToyKind ToyOf(PlayKind k)
        {
            switch (k)
            {
                case PlayKind.Fetch: return ToyKind.Ball;
                case PlayKind.Pounce: return ToyKind.Feather;
                case PlayKind.BubblePop: return ToyKind.Bubbles;
                default: return ToyKind.None;
            }
        }

        private void SetThoughts(BrainData b, List<BrainThought> thoughts)
        {
            b.Thoughts = new List<BrainThought>(thoughts);
            b.ThoughtsUtc = _time.UtcNow;
        }

        // ---- dựng yêu cầu ----

        /// <summary>Hồ sơ bé gửi kèm mọi lần hỏi (chỉ dữ liệu trong game).</summary>
        /// <summary>G106: bé gọi người chơi là gì ("ba mẹ" khi chưa chọn).</summary>
        public string OwnerCall => Kinship.CallOf(Data?.OwnerCall);

        /// <summary>Người chơi chọn cách gọi (thẻ hỏi, Cài đặt) hoặc dặn bé lúc trò chuyện. Câu nghĩ sẵn theo cách cũ thì bỏ, bé nghĩ lại.</summary>
        public void SetOwnerCall(string call)
        {
            BrainData b = Data;
            string c = Kinship.Clean(call);
            if (b == null || c == null) return;
            b.CallAsked = true;
            if (b.OwnerCall != c)
            {
                b.SelfSummary = Kinship.Undress(b.SelfSummary, b.OwnerCall);
                foreach (BrainMemory m in b.Memories) m.Text = Kinship.Undress(m.Text, b.OwnerCall);
                b.Thoughts.Clear();
                b.OwnerCall = c;
            }
            _pets.Save();
        }

        /// <summary>Chưa hỏi người chơi bao giờ: App hỏi 1 lần.</summary>
        public bool ShouldAskCall => Data != null && Data.OwnerCall == null && !Data.CallAsked;

        /// <summary>Đã hỏi (chọn hay đóng thẻ đều tính), không hỏi lại.</summary>
        public void CallAsked()
        {
            if (Data == null) return;
            Data.CallAsked = true;
            _pets.Save();
        }

        public MindPet Sketch()
        {
            PetData p = _pets.Current;
            BrainData b = Data;
            if (p == null || b == null) return null;
            var s = new MindPet
            {
                Name = BrainRules.Clean(p.Name, MindRules.MaxNameChars) ?? "Bé",
                Personality = (int)(p.Hidden?.Personality ?? Personality.Calm),
                Stage = Stage?.Invoke() ?? 0,
                Element = Element?.Invoke() ?? 0,
                AgeDays = (float)Math.Round(p.AgeDays(_time.UtcNow), 1),
                BondLevel = BondLevel?.Invoke() ?? 0,
                Traits = new List<float>(b.Traits),
                Summary = BrainRules.Clean(b.SelfSummary, BrainRules.MaxSummaryChars),
                Habits = BrainRules.HabitLines(b),
                Owner = ChatRules.CleanName(b.OwnerName),
                Call = b.OwnerCall,
            };
            for (int i = 0; i < s.Traits.Count; i++) s.Traits[i] = (float)Math.Round(s.Traits[i], 2);
            foreach (BrainMemory m in b.Memories)
                if (!string.IsNullOrEmpty(m.Text)) s.Memories.Add(m.Text);
            List<string> likes = Likes?.Invoke();
            if (likes != null)
                foreach (string l in likes)
                    if (s.Likes.Count < MindRules.MaxLikes && !string.IsNullOrEmpty(l)) s.Likes.Add(BrainRules.Clean(l, 60));
            // Phase 22: thói quen riêng của bé (đã thành nếp) cũng cho LLM biết, tối đa 3 cái mạnh nhất
            if (b.Recall?.Habits != null)
            {
                var own = new List<OwnHabit>(b.Recall.Habits);
                own.Sort((x, y) => y.Strength.CompareTo(x.Strength));
                int keep = Math.Max(0, MindRules.MaxHabits - 3);
                if (s.Habits.Count > keep) s.Habits.RemoveRange(keep, s.Habits.Count - keep);
                foreach (OwnHabit h in own)
                {
                    if (h.Strength < RecallRules.HabitNoteAt || s.Habits.Count >= MindRules.MaxHabits) break;
                    string line = BrainRules.Clean(InstinctService.HabitLine(h), 120);
                    if (line != null && !s.Habits.Contains(line)) s.Habits.Add(line);
                }
            }
            s.Habits.InsertRange(0, RitualRules.Lines(b));   // G109: nết riêng đứng đầu (hồ sơ gọn lúc chat vẫn có)
            if (s.Habits.Count > MindRules.MaxHabits) s.Habits.RemoveRange(MindRules.MaxHabits, s.Habits.Count - MindRules.MaxHabits);
            return s;
        }

        /// <summary>
        /// Cần câu nói cho những lúc nào: xếp xen kẽ (mỗi lúc 1 câu, rồi lúc nào cần nhiều thì thêm vòng sau) để LLM trên máy
        /// chỉ kịp viết vài lượt đầu thì lúc nào cũng đã có câu.
        /// </summary>
        private List<int> CueList()
        {
            var cues = new List<int>();
            int rounds = 0;
            foreach (int n in _cfg.CuePlan) rounds = Math.Max(rounds, n);
            for (int k = 0; k < rounds; k++)
                for (int c = 0; c < _cfg.CuePlan.Length && c < MindRules.CueCount; c++)
                    if (k < _cfg.CuePlan[c] && cues.Count < BrainRules.MaxThoughts && CueLive(c) && HabitLive(c)) cues.Add(c);
            return cues;
        }

        /// <summary>Câu tự nhắc chỉ xin LLM viết khi bé đã chắc thói quen đó của bạn (chưa biết giờ thì không có gì để nhắc).</summary>
        private bool HabitLive(int cue)
        {
            OwnerAct act;
            switch ((MindCue)cue)
            {
                case MindCue.RemindFeed: act = OwnerAct.Feed; break;
                case MindCue.RemindBath: act = OwnerAct.Bath; break;
                case MindCue.RemindPlay: act = OwnerAct.Play; break;
                case MindCue.RemindBed: act = OwnerAct.Bedtime; break;
                case MindCue.RemindWalk: act = OwnerAct.Walk; break;
                default: return true;
            }
            return Data != null && OwnerRules.SureMinute(Data.Owner, act) >= 0;
        }

        /// <summary>Lúc bé có thể gặp trong bản này: không xin LLM viết câu cho nấu món / làm trò khi đã gác, thắng / thua chưa có lối nói.</summary>
        private static bool CueLive(int cue)
        {
            switch ((MindCue)cue)
            {
                case MindCue.Cooked: return Features.Kitchen;
                case MindCue.Trick: return Features.Tricks;
                case MindCue.Win:
                case MindCue.Lose: return false;   // chưa có chỗ nào nói câu thắng / thua (CueOf không ánh xạ)
                default: return true;
            }
        }

        private MindRequest ReflectRequest(DiaryEntry e)
        {
            MindPet pet = Sketch();
            if (pet == null) return null;
            return new MindRequest
            {
                Kind = (int)MindKind.Reflect,
                Pet = pet,
                Day = e.Day,
                DayTitle = DiaryService.DayTitle(e.Day),
                Weather = BrainRules.Clean(WeatherOf?.Invoke(e.Day), 40),
                DayFacts = BrainRules.Clean(WithChat(e.Facts ?? e.Text, e.Day), MindRules.MaxFactsChars),
                Cues = CueList(),
            };
        }

        /// <summary>Mốc 5: chủ nói gì với bé hôm đó (vài câu gần nhất) cũng vào trang ngẫm lại, để bé nhớ điều chủ kể.</summary>
        private string WithChat(string facts, string day)
        {
            BrainData b = Data;
            if (b?.Chat == null || string.IsNullOrEmpty(day)) return facts;
            var said = new List<string>();
            for (int i = b.Chat.Count - 1; i >= 0 && said.Count < 3; i--)
            {
                ChatLine c = b.Chat[i];
                if (c.Owner && c.Text != null && BrainRules.DayKey(_toLocal(c.Utc)) == day) said.Insert(0, "«" + c.Text + "»");
            }
            if (said.Count == 0) return facts;
            string extra = " Bạn nói với mình: " + string.Join("; ", said) + ".";
            return (facts ?? "").Length + extra.Length <= MindRules.MaxFactsChars ? (facts ?? "") + extra : facts;
        }

        private MindRequest ThoughtsRequest()
        {
            MindPet pet = Sketch();
            return pet == null ? null : new MindRequest { Kind = (int)MindKind.Thoughts, Pet = pet, Cues = CueList(), Weather = BrainRules.Clean(WeatherOf?.Invoke(Today), 40) };
        }

        private MindRequest PlanRequest(MindFoe foe)
        {
            MindPet pet = Sketch();
            if (pet == null) return null;
            CombatMemory m = Data.Combat;
            var req = new MindRequest
            {
                Kind = (int)MindKind.Plan,
                Pet = pet,
                Foe = foe != null ? new MindFoe { Name = BrainRules.Clean(foe.Name, 40), Element = foe.Element, Kind = foe.Kind, Level = foe.Level } : new MindFoe(),
                Style = BrainRules.Clean(BrainRules.StyleLine(m), MindRules.MaxStyleChars),
                Hint = BrainRules.LocalPlan(Data, foe),
            };
            for (int i = Math.Max(0, m.Recent.Count - MindRules.MaxFightLines); i < m.Recent.Count; i++)
                req.Fights.Add(BrainRules.Clean(BrainRules.FightLine(m.Recent[i]), MindRules.MaxFightChars));
            return req;
        }

        private MindRequest IntentRequest(List<IntentOption> ranked, DayIntent today)
        {
            MindPet pet = Sketch();
            if (pet == null) return null;
            var req = new MindRequest
            {
                Kind = (int)MindKind.Intent,
                Pet = pet,
                Day = Today,
                Weather = BrainRules.Clean(WeatherOf?.Invoke(Today), 40),
            };
            if (!string.IsNullOrEmpty(today.PrevLabel))
                req.DayFacts = "Hôm qua bé mong " + today.PrevLabel + (today.PrevDone ? ", bạn đã chiều bé." : ", bạn chưa kịp chiều bé.");
            foreach (IntentOption o in ranked) req.Options.Add(BrainRules.Clean(o.Label, MindRules.MaxOptionChars));
            return req;
        }

        // ------------------------------------------------------------------ bảng DEV

        /// <summary>Bảng DEV: bé chọn lại điều mong nhất hôm nay ngay (nhờ AI nếu có).</summary>
        public void PlanDayNowForDebug()
        {
            BrainData b = Data;
            if (b == null) return;
            if (b.Intent != null) b.Intent.Day = "dev";   // coi như hôm qua: chọn lại, nhớ điều vừa chọn là "hôm qua"
            _retryUtc = DateTime.MinValue;
            Update();
        }

        /// <summary>Bảng DEV: ngẫm lại trang nhật ký mới nhất ngay (bỏ qua giờ chờ sau lỗi).</summary>
        public bool ReflectNowForDebug()
        {
            DiaryEntry latest = Diary?.Latest;
            if (latest == null) return false;
            _reflectEntry = latest;
            _retryUtc = DateTime.MinValue;
            Update();
            return true;
        }

        /// <summary>Bảng DEV: nghĩ lại câu nói ngay.</summary>
        public void ThinkNowForDebug()
        {
            BrainData b = Data;
            if (b == null) return;
            b.ThoughtsUtc = default;
            _retryUtc = DateTime.MinValue;
            Update();
        }

        public void Dispose()
        {
            foreach (IDisposable s in _subs) s.Dispose();
            _subs.Clear();
        }
    }

    /// <summary>Mốc 7: số đo bé nghĩ bằng LLM trên máy thật (mỗi loại việc).</summary>
    public sealed class MindStat
    {
        public int Calls, Fails;
        public long LastMs, MaxMs, TotalMs;
        public long AvgMs => Calls == 0 ? 0 : TotalMs / Calls;
    }
}
