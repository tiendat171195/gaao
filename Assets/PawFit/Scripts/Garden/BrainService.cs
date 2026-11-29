using System;
using System.Collections.Generic;
using PawFit.Core;
using PawFit.Pet;

namespace PawFit.Garden
{
    /// <summary>Số liệu bộ não — GDD G36 (chỉnh ở đây, không phải sửa code).</summary>
    public sealed class BrainConfig
    {
        /// <summary>Mỗi ngày máy hỏi bộ não LLM tối đa bấy nhiêu lần (máy chủ còn giới hạn riêng mỗi tài khoản).</summary>
        public int CallsPerDay = 14;

        /// <summary>Trong đó tối đa bấy nhiêu lần là hỏi chiến thuật trận (quá thì bé tự tính chiến thuật).</summary>
        public int PlansPerDay = 8;

        /// <summary>Câu nghĩ sẵn cũ hơn bấy nhiêu giờ (hoặc còn ít hơn MinThoughts câu) thì nghĩ lại.</summary>
        public float ThoughtsHours = 6f;
        public int MinThoughts = 6;

        /// <summary>Số câu mỗi lần nghĩ, theo thứ tự MindCue (rảnh, được chạm, ăn, tắm, chơi, chào, hiểu ý, mưa, tối, sáng, nấu, quà, trò, thắng, thua).</summary>
        public int[] CuePlan = { 6, 4, 3, 2, 3, 2, 2, 2, 2, 2, 2, 1, 2, 2, 2 };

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
    }

    /// <summary>Bộ não vừa được bộ não LLM cập nhật (View hiện "bé vừa ngẫm lại hôm qua"...). Kind = MindKind.</summary>
    public readonly struct BrainUpdated
    {
        public readonly MindKind Kind;
        public BrainUpdated(MindKind kind) { Kind = kind; }
    }

    /// <summary>
    /// Bộ não riêng của bé (Phase 14.1, C# thuần):
    ///  * nhìn bạn chăm bé để biết thói quen của bạn (giờ hay ghé, giờ hay cho ăn, việc hay làm) và đổi tính nết từ từ
    ///    (hay chơi thì ham chơi hơn, hay đi dạo thì tò mò hơn, thắng trận thì hiếu thắng hơn, vắng lâu thì bé bám bạn hơn...);
    ///  * đã tải LLM nhỏ về máy (hòm thư ▸ Bộ não AI): sang ngày bé "ngẫm lại" (viết lại trang nhật ký bằng lời của mình,
    ///    tự giới thiệu lại, nhớ thêm vài điều), nghĩ sẵn câu nói cho từng lúc, nghĩ chiến thuật trong lúc bé tự đánh;
    ///  * chưa có model: bé vẫn học thói quen + đổi tính nết, nói câu mẫu, chiến thuật luật tính (<see cref="BrainRules.LocalPlan"/>).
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
        private bool _inFlight;
        private int _ticket;
        private DiaryEntry _reflectEntry;
        private int _plansDay = -1, _plansToday;
        private Action<BattlePlan> _planDone;
        private MindFoe _planFoe;
        private MindKind _sentKind;
        private string _visitLine;
        private DateTime _visitUtc;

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
            _subs.Add(bus.Subscribe<PlayDone>(e => Learn(ActivityKind.Play, (TraitKind.Playful, _cfg.PlayPlayful))));
            _subs.Add(bus.Subscribe<WalkDone>(e => Learn(ActivityKind.Walk, (TraitKind.Curious, _cfg.WalkCurious), (TraitKind.Brave, _cfg.WalkBrave),
                                                         (TraitKind.Lazy, _cfg.WalkLazy))));
            _subs.Add(bus.Subscribe<TrickDone>(e =>
            {
                if (e.Performed && e.Success) Learn(ActivityKind.Trick, (TraitKind.Competitive, _cfg.TrickCompetitive), (TraitKind.Playful, _cfg.TrickPlayful));
            }));
            _subs.Add(bus.Subscribe<FruitEaten>(e => Learn(null, (TraitKind.Greedy, _cfg.FruitGreedy))));
            _subs.Add(bus.Subscribe<DishEaten>(e => Learn(null, (TraitKind.Greedy, _cfg.DishGreedy), (TraitKind.Clingy, _cfg.DishClingy))));
            _subs.Add(bus.Subscribe<DishCooked>(e => Learn(ActivityKind.Cook)));
            _subs.Add(bus.Subscribe<WishFulfilled>(e => Learn(ActivityKind.Wish, (TraitKind.Clingy, _cfg.WishClingy))));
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
            double away = BrainRules.RecordVisit(b, _time.UtcNow, local);
            string name = _pets.Current?.Name ?? "Bé";
            _visitLine = away >= _cfg.MissYouHours ? "Bạn về rồi! " + name + " nhớ bạn lắm luôn!"
                       : usual && away >= 1.0 ? "Đúng giờ bạn hay ghé! " + name + " ngóng bạn từ nãy đó"
                       : null;
            _visitUtc = _time.UtcNow;
            if (away >= _cfg.MissYouHours)
            {
                string day = Today;
                BrainRules.Nudge(b, TraitKind.Clingy, _cfg.MissClingy, day);
                BrainRules.Nudge(b, TraitKind.Brave, _cfg.MissBrave, day);
                int days = Math.Max(1, (int)Math.Round(away / 24.0));
                BrainRules.Remember(b, "Bạn đi vắng " + days + " ngày, mình nhớ bạn lắm", day, 2);
            }
            _pets.Save();
            return away;
        }

        /// <summary>
        /// Câu bé nói lúc bạn vừa vào vườn (đúng giờ bạn hay ghé / vắng lâu), lấy 1 lần. null = không có gì đặc biệt
        /// (hoặc đã quá 2 phút: bé đang ngủ / bạn đang mở thẻ khác thì thôi, không chào muộn).
        /// </summary>
        public string TakeVisitLine()
        {
            string line = _visitLine;
            _visitLine = null;
            return line != null && (_time.UtcNow - _visitUtc).TotalMinutes <= 2.0 ? line : null;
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
                    Learn(ActivityKind.Feed, (TraitKind.Greedy, _cfg.FeedGreedy));
                    break;
                }
                case CareKind.Bathe: Learn(ActivityKind.Bath); break;
                case CareKind.Sleep: Learn(null, (TraitKind.Lazy, _cfg.SleepLazy)); break;
                case CareKind.Workout: Learn(ActivityKind.Train, (TraitKind.Lazy, _cfg.WorkoutLazy), (TraitKind.Competitive, _cfg.WorkoutCompetitive)); break;
                case CareKind.Pet:   // vuốt liên tục: 1 lần mỗi CuddleGapSeconds
                    DateTime now = _time.UtcNow;
                    if ((now - _lastCuddleUtc).TotalSeconds < _cfg.CuddleGapSeconds) return;
                    _lastCuddleUtc = now;
                    Learn(ActivityKind.Cuddle, (TraitKind.Clingy, _cfg.CuddleClingy));
                    break;
            }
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
            _reflectEntry = null;
            if (_inFlight) Mind?.Cancel();
            _inFlight = false;
            _ticket++;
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

        /// <summary>Gọi đều đặn (mỗi giây) khi đang ở vườn: đến lúc thì hỏi bộ não LLM (ngẫm lại / nghĩ câu nói).</summary>
        public void Update()
        {
            BrainData b = Data;
            if (b == null) return;
            DateTime now = _time.UtcNow;
            if (_inFlight)
            {
                if ((now - _sentUtc).TotalSeconds < Math.Max(_cfg.TimeoutSeconds, Mind?.TimeoutSeconds ?? 0f)) return;
                _inFlight = false;   // quá lâu: thôi, lần sau hỏi lại
                _ticket++;
                Mind?.Cancel();
                Fail("timeout");
            }
            if (_planDone != null || now < _retryUtc) return;
            if (!MindReady)
            {
                if (_reflectEntry != null && (Mind == null || !Mind.Available || CallsLeft <= 0)) _reflectEntry = null;   // không hỏi được: giữ trang luật viết
                return;
            }
            if (_reflectEntry != null)
            {
                Send(ReflectRequest(_reflectEntry), MindKind.Reflect);
                return;
            }
            bool stale = b.Thoughts.Count < _cfg.MinThoughts || (now - b.ThoughtsUtc).TotalHours >= _cfg.ThoughtsHours;
            if (stale) Send(ThoughtsRequest(), MindKind.Thoughts);
        }

        /// <summary>
        /// Lấy 1 câu nghĩ sẵn cho lúc `cue` (dùng rồi bỏ đi, không lặp). null = hết câu cho lúc đó (ChatterService dùng câu mẫu).
        /// </summary>
        public string TakeThought(MindCue cue)
        {
            BrainData b = Data;
            if (b?.Thoughts == null) return null;
            for (int i = 0; i < b.Thoughts.Count; i++)
            {
                if (b.Thoughts[i].Cue != (int)cue) continue;
                string t = b.Thoughts[i].Text;
                b.Thoughts.RemoveAt(i);
                return t;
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
            if (_sentKind == MindKind.Plan) FinishPlan(null);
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
            if (b == null || req == null)
            {
                if (kind == MindKind.Plan) FinishPlan(null);
                return;
            }
            string today = Today;
            if (b.MindDay != today)
            {
                b.MindDay = today;
                b.MindCallsToday = 0;
            }
            b.MindCallsToday++;
            b.MindCallsTotal++;
            _pets.Save();
            _inFlight = true;
            _sentKind = kind;
            _sentUtc = _time.UtcNow;
            int ticket = ++_ticket;
            string petId = _pets.Current?.Id;
            Mind.Think(req, (reply, error) =>
            {
                if (ticket != _ticket || _pets.Current?.Id != petId) return;   // quá hạn / đã có thú mới: bỏ
                _inFlight = false;
                MindReply clean = MindRules.Sanitize(reply, kind);
                if (clean == null)
                {
                    Fail(error ?? "empty");
                    if (kind == MindKind.Reflect) _reflectEntry = null;   // giữ trang luật viết
                    if (kind == MindKind.Plan) FinishPlan(null);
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
            _log?.Warn("[PawFit] Bộ não LLM chưa trả lời được (" + error + "): bé dùng bộ não cục bộ");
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
                    _reflectEntry = null;
                    _log?.Info("[PawFit] Bé ngẫm lại ngày " + req.Day + " bằng bộ não LLM");
                    break;
                case MindKind.Thoughts:
                    SetThoughts(b, r.Thoughts);
                    break;
                case MindKind.Plan:
                    FinishPlan(r.Plan);
                    break;
            }
            _pets.Save();
            _bus.Publish(new BrainUpdated(kind));
        }

        private void SetThoughts(BrainData b, List<BrainThought> thoughts)
        {
            b.Thoughts = new List<BrainThought>(thoughts);
            b.ThoughtsUtc = _time.UtcNow;
        }

        // ---- dựng yêu cầu ----

        /// <summary>Hồ sơ bé gửi kèm mọi lần hỏi (chỉ dữ liệu trong game).</summary>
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
            };
            for (int i = 0; i < s.Traits.Count; i++) s.Traits[i] = (float)Math.Round(s.Traits[i], 2);
            foreach (BrainMemory m in b.Memories)
                if (!string.IsNullOrEmpty(m.Text)) s.Memories.Add(m.Text);
            List<string> likes = Likes?.Invoke();
            if (likes != null)
                foreach (string l in likes)
                    if (s.Likes.Count < MindRules.MaxLikes && !string.IsNullOrEmpty(l)) s.Likes.Add(BrainRules.Clean(l, 60));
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
                    if (k < _cfg.CuePlan[c] && cues.Count < BrainRules.MaxThoughts) cues.Add(c);
            return cues;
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
                DayFacts = BrainRules.Clean(e.Text, MindRules.MaxFactsChars),
                Cues = CueList(),
            };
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

        // ------------------------------------------------------------------ bảng DEV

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
}
