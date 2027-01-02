using System;
using System.Collections.Generic;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Garden
{
    /// <summary>Số liệu mây suy nghĩ (GDD G104) — chỉnh ở đây, không phải sửa code.</summary>
    public sealed class ThoughtConfig
    {
        /// <summary>2 mây cách nhau tối thiểu bấy nhiêu giây; cùng 1 điều thì bấy nhiêu phút sau mới nghĩ lại.</summary>
        public double GapSeconds = 35, SameMinutes = 6;

        /// <summary>Việc bạn vừa làm với bé: được chen sớm hơn (bé phản ứng đúng lúc).</summary>
        public double FeltGapSeconds = 12;

        /// <summary>Bé tự nghĩ thành chữ / tự cân nhắc cách nhau tối thiểu bấy nhiêu phút (đỡ tốn pin), lý do phải đủ mạnh.</summary>
        public double ThinkGapMinutes = 5, DecideGapMinutes = 9;
        public float WorthWords = 0.35f;

        /// <summary>Vào vườn bấy nhiêu giây mới bắt đầu phân vân (bé đón bạn trước).</summary>
        public double SettleSeconds = 45;

        /// <summary>Câu đầu tiên của giai đoạn hỏng thì bấy nhiêu giây sau thử lại, mỗi lần mở game thử tối đa bấy nhiêu lần.</summary>
        public double FirstRetrySeconds = 60;

        /// <summary>Bạn quay lại sau khi vắng: chờ bấy nhiêu giây (bé chào trước) rồi mây mới kể chuyện lúc vắng; quá bấy nhiêu giây thì thôi.</summary>
        public double AwayDelaySeconds = 6, AwayFreshSeconds = 240;
        public int FirstTries = 3;
    }

    /// <summary>
    /// Mây suy nghĩ đổi: Thought = điều bé đang nghĩ (null = thôi nghĩ). Busy = bộ não AI đang chạy thật cho điều này (View hiện chấm "đang nghĩ").
    /// </summary>
    public readonly struct ThoughtChanged
    {
        public readonly PetThought Thought;
        public readonly bool Busy;
        public ThoughtChanged(PetThought thought, bool busy) { Thought = thought; Busy = busy; }
    }

    /// <summary>Chạm mây thì sao: không có gì / bé nghĩ tiếp (chữ hoặc thêm hình) / mở ô trò chuyện để bạn trả lời bé.</summary>
    public enum ThoughtTap { None, Peek, Talk }

    /// <summary>
    /// G104 · Cho bạn thấy bé đang nghĩ gì (C# thuần):
    ///  * bé tự chọn 1 việc → mây hiện "vì sao → muốn gì" lấy từ não của chính bé (<see cref="ThoughtRules.Explain"/>);
    ///  * bạn vừa làm gì với bé → mây hiện bé thấy thế nào;
    ///  * có bộ não AI: lúc rảnh bé phân vân giữa 2–3 việc não đang muốn, AI chọn 1 + nói vì sao, rồi bé đi làm đúng việc đó; điều đáng nói thì
    ///    AI viết thành chữ; chạm mây để nghe bé nghĩ tiếp, chạm nữa để trả lời bé;
    ///  * lần đầu có bộ não AI và mỗi lần lên giai đoạn: bé nói câu đầu tiên của giai đoạn, giữ trong nhật ký.
    /// Bé không bao giờ đứng chờ AI: trong lúc AI nghĩ bé vẫn sống như thường. App gọi <see cref="Tick"/> mỗi giây khi ở vườn.
    /// </summary>
    public sealed class ThoughtService : IDisposable
    {
        private readonly PetService _pets;
        private readonly ITimeProvider _time;
        private readonly EventBus _bus;
        private readonly BrainService _brain;
        private readonly InstinctService _mind;
        private readonly ThoughtConfig _cfg;
        private readonly Func<DateTime, DateTime> _toLocal;
        private readonly List<IDisposable> _subs = new List<IDisposable>();
        private readonly Dictionary<string, DateTime> _seen = new Dictionary<string, DateTime>();
        private readonly Random _rand = new Random();
        private DateTime _shownUtc = DateTime.MinValue, _startUtc, _firstUtc = DateTime.MinValue;
        private int _firstTries;
        private PetDrive _chosen = PetDrive.None;

        public ThoughtService(PetService pets, ITimeProvider time, EventBus bus, BrainService brain, InstinctService mind,
                              Func<DateTime, DateTime> toLocal = null, ThoughtConfig cfg = null)
        {
            _pets = pets ?? throw new ArgumentNullException(nameof(pets));
            _time = time ?? throw new ArgumentNullException(nameof(time));
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
            _brain = brain ?? throw new ArgumentNullException(nameof(brain));
            _mind = mind ?? throw new ArgumentNullException(nameof(mind));
            _toLocal = toLocal ?? (utc => utc.ToLocalTime());
            _cfg = cfg ?? new ThoughtConfig();
            _startUtc = time.UtcNow;
            _mind.Followed = OnFollowed;
            _mind.Felt = OnFelt;
            _subs.Add(bus.Subscribe<MindWorking>(OnWorking));
            _subs.Add(bus.Subscribe<PetCreated>(e => Reset()));
            _subs.Add(bus.Subscribe<PetEvolved>(e => { _firstTries = 0; _firstUtc = DateTime.MinValue; }));
        }

        public ThoughtConfig Config => _cfg;

        /// <summary>Bé đang rảnh tay rảnh chân không (App nối PetBrain.AtLeisure): lúc này mới phân vân. null = coi như rảnh.</summary>
        public Func<bool> AtLeisure { get; set; }

        /// <summary>Bộ não vừa quyết: bảo bé đi làm luôn (App nối PetBrain.Hurry).</summary>
        public Action Hurry { get; set; }

        /// <summary>Đang hướng dẫn người mới / không ở vườn: bé chưa phô suy nghĩ. null = không bận.</summary>
        public Func<bool> Hushed { get; set; }

        /// <summary>Điều bé đang nghĩ (null = không có mây).</summary>
        public PetThought Now { get; private set; }

        /// <summary>Bộ não AI đang chạy cho điều này.</summary>
        public bool Busy { get; private set; }

        private bool Quiet => _pets.Current == null || _pets.Current.IsSleeping || (Hushed?.Invoke() ?? false);

        private int Stage => (int)(_pets.Current?.Growth?.Stage ?? EvolutionStage.Baby);

        private string Today => BrainRules.DayKey(_toLocal(_time.UtcNow));

        private void Reset()
        {
            _seen.Clear();
            _chosen = PetDrive.None;
            _firstTries = 0;
            _firstUtc = DateTime.MinValue;
            _away = null;
            Show(null, false);
        }

        private void Show(PetThought t, bool busy)
        {
            Now = t;
            Busy = t != null && busy;
            if (t != null)
            {
                _shownUtc = _time.UtcNow;
                if (t.Key != null) _seen[t.Key] = _shownUtc;
            }
            _bus.Publish(new ThoughtChanged(t, Busy));
        }

        /// <summary>View: mây đã tan (hết giờ / bé nói câu khác / bé ngủ).</summary>
        public void Faded(PetThought t)
        {
            if (t == null || t != Now || Busy) return;
            Now = null;
        }

        private bool Fresh(string key, double gapSeconds)
        {
            DateTime now = _time.UtcNow;
            if (Busy || (now - _shownUtc).TotalSeconds < gapSeconds) return false;
            return !_seen.TryGetValue(key, out DateTime at) || (now - at).TotalMinutes >= _cfg.SameMinutes;
        }

        // ------------------------------------------------------------------ bé tự chọn việc

        private PetThought Want(PetDrive d, List<ThoughtReason> why, string favPlace) => new PetThought
        {
            Key = "drive:" + d, Pics = ThoughtRules.Chain(d, why, Stage), Facts = ThoughtRules.Facts(d, why, favPlace),
            Mood = d == PetDrive.Sulk ? VoiceMood.Grumble : VoiceMood.Talk,
        };

        private void OnFollowed(InstinctChoice c)
        {
            if (Quiet) return;
            if (c.Drive == _chosen)   // việc vừa phân vân xong: mây đã nói rồi
            {
                _chosen = PetDrive.None;
                return;
            }
            string key = "drive:" + c.Drive;
            if (!Fresh(key, _cfg.GapSeconds)) return;
            ThoughtContext ctx = _mind.Thinking();
            if (ctx == null) return;
            List<ThoughtReason> why = ThoughtRules.Explain(c.Drive, ctx);
            PetThought t = Want(c.Drive, why, ctx.FavPlace);
            if (t.Pics.Count == 0) return;
            Present(t, why[0].Weight >= _cfg.WorthWords);
        }

        private void OnFelt(Stimulus s, float valence, Association bond)
        {
            if (Quiet) return;
            PetThought t = ThoughtRules.Feel(s, valence, bond, Stage);
            if (t == null || !Fresh(t.Key, _cfg.FeltGapSeconds)) return;
            Present(t, true);
        }

        /// <summary>Hiện mây hình ngay; đáng nói + còn lượt thì nhờ AI viết thành chữ, viết xong mây có thêm câu.</summary>
        private void Present(PetThought t, bool worthWords)
        {
            BrainData b = _brain.Data;
            bool ask = worthWords && t.Facts != null && b != null && _brain.CanThink && _brain.ThinksLeft > 0 &&
                       (_time.UtcNow - b.LastThinkUtc).TotalMinutes >= _cfg.ThinkGapMinutes;
            Show(t, ask);
            if (ask && !_brain.AskThink(t.Facts, w => Spoken(t, w))) Show(t, false);
        }

        /// <summary>AI viết xong (null = hỏng / bị ngắt: mây chỉ còn hình).</summary>
        private void Spoken(PetThought t, string words)
        {
            if (Now != t) return;   // bé đã nghĩ sang chuyện khác
            if (words != null)
            {
                t.Words = words;
                _mind.Note(words);
            }
            if (Quiet) Show(null, false);
            else Show(t, false);
        }

        // ------------------------------------------------------------------ phân vân + câu đầu tiên

        /// <summary>Mỗi giây khi ở vườn.</summary>
        public void Tick()
        {
            if (TellAway()) return;
            if (Quiet || Busy || !_brain.CanThink || !(AtLeisure?.Invoke() ?? true)) return;
            if (FirstWords()) return;
            DateTime now = _time.UtcNow;
            BrainData b = _brain.Data;
            int options = ThoughtRules.OptionCount(Stage);
            if (options < 2 || _brain.DecidesLeft <= 0 || (now - _startUtc).TotalSeconds < _cfg.SettleSeconds) return;
            if ((now - b.LastDecideUtc).TotalMinutes < _cfg.DecideGapMinutes || (now - _shownUtc).TotalSeconds < _cfg.GapSeconds) return;
            Ponder(options);
        }

        private AwayLog _away;
        private DateTime _awayUtc;

        /// <summary>Bạn vừa quay lại: vài giây sau mây kể lúc vắng bé đã làm gì (hình từ sổ thật; có AI thì AI viết thành lời). Bé đang ngủ thì dậy mới kể.</summary>
        public void CameBack(AwayLog log)
        {
            _away = log;
            _awayUtc = _time.UtcNow;
        }

        private bool TellAway()
        {
            if (_away == null) return false;
            double since = (_time.UtcNow - _awayUtc).TotalSeconds;
            if (since > _cfg.AwayFreshSeconds || since < 0) _away = null;
            if (_away == null || since < _cfg.AwayDelaySeconds || Quiet || Busy || Now != null) return false;
            var t = new PetThought { Key = "away", Pics = AwayStory.Pics(_away, ThoughtRules.PicCount(Stage)), Facts = AwayStory.Facts(_away), Mood = VoiceMood.Talk };
            _away = null;
            if (t.Pics.Count == 0 || t.Facts == null) return false;
            Present(t, true);
            return true;
        }

        /// <summary>Bé phân vân: hình các việc đang muốn hiện cạnh nhau, AI chọn 1 rồi bé đi làm. false = chẳng có gì để phân vân.</summary>
        private bool Ponder(int options)
        {
            List<Yearning> wants = _mind.Weigh(options);
            if (wants.Count < 2) return false;
            string fav = _mind.Thinking()?.FavPlace;
            var t = new PetThought { Key = "ponder", Mood = VoiceMood.Talk };
            var lines = new List<string>();
            foreach (Yearning y in wants)
            {
                t.Options.Add(ThoughtRules.PicOf(y.Drive));
                lines.Add(y.Label + " (vì " + y.Why[0].Text + ")");
            }
            Show(t, true);
            bool sent = _brain.AskDecide(lines, _mind.RecentFacts(), (pick, reason) =>
            {
                if (_pets.Current == null || _pets.Current.IsSleeping)
                {
                    if (Now == t) Show(null, false);
                    return;
                }
                int i = pick >= 0 ? pick : 0;   // AI không chọn được: theo việc não muốn nhất (không có chữ)
                Yearning y = wants[i];
                t.Pick = i;
                t.Facts = ThoughtRules.Facts(y.Drive, y.Why, fav);
                t.Pics = ThoughtRules.Chain(y.Drive, y.Why, Stage);
                t.Words = pick >= 0 ? reason : null;
                if (t.Words != null) _mind.Note(t.Words);
                _seen["drive:" + y.Drive] = _time.UtcNow;
                _chosen = y.Drive;
                _mind.Resolve(y.Drive);
                if (Now == t) Show(t, false);
                Hurry?.Invoke();
            });
            if (!sent && Now == t) Show(null, false);
            return sent;
        }

        /// <summary>Lần đầu có bộ não AI, hoặc vừa lên giai đoạn: câu nói đầu tiên của giai đoạn đó.</summary>
        private bool FirstWords()
        {
            BrainData b = _brain.Data;
            int stage = Stage;
            DateTime now = _time.UtcNow;
            if (b == null || ThoughtRules.SayingOf(b, stage) != null || _firstTries >= _cfg.FirstTries || (now - _firstUtc).TotalSeconds < _cfg.FirstRetrySeconds) return false;
            _firstTries++;
            _firstUtc = now;
            BrainMemory m = ReminisceRules.Pick(b, Today, null, _rand.NextDouble());
            var t = new PetThought { Key = "first", First = true, Mood = VoiceMood.Hello, Facts = ThoughtRules.FirstFacts(b, stage, m) };
            t.Pics.Add(ThoughtPic.Owner);
            if (ThoughtRules.PicCount(stage) > 1) t.Pics.Add(ThoughtPic.Love);
            Show(t, true);
            string day = Today;
            float age = (float)(_pets.Current?.AgeDays(now) ?? 0);
            bool sent = _brain.AskThink(t.Facts, w =>
            {
                if (w != null && ThoughtRules.KeepSaying(b, stage, w, day, age)) _pets.Save();
                if (w == null && Now == t) Show(null, false);
                else Spoken(t, w);
            }, free: true);
            if (!sent && Now == t) Show(null, false);
            return sent;
        }

        // ------------------------------------------------------------------ bé đang nghĩ câu để nói với bạn

        /// <summary>AI đang viết câu trả lời chat / lời đón / chuyện cũ / tâm trạng: mây "đang nghĩ"; viết xong thì nhường bong bóng nói.</summary>
        private void OnWorking(MindWorking e)
        {
            if (e.Kind == MindKind.Think || e.Kind == MindKind.Decide || e.Kind == MindKind.Wish) return;   // tự lo; mong muốn đã có đám mây riêng
            if (!e.On)
            {
                if (Now != null && Now.Key == "work:" + e.Kind) Show(null, false);
                return;
            }
            if (Quiet || Busy) return;
            var t = new PetThought { Key = "work:" + e.Kind };
            if (e.Kind == MindKind.Chat) t.Pics.Add(ThoughtPic.Chat);
            else if (e.Kind == MindKind.Say) t.Pics.Add(ThoughtPic.Memory);
            Show(t, true);
        }

        // ------------------------------------------------------------------ chạm mây

        private static string[] HintsOf(PetThought t)
        {
            var h = new List<string>();
            void Of(ThoughtPic p)
            {
                switch (p)
                {
                    case ThoughtPic.Rain: h.Add("mưa"); break;
                    case ThoughtPic.Pond:
                    case ThoughtPic.Bath: h.Add("tắm"); h.Add("nước"); h.Add("hồ"); break;
                    case ThoughtPic.Food: h.Add("ăn"); break;
                    case ThoughtPic.Ball: h.Add("chơi"); break;
                    case ThoughtPic.Night: h.Add("đêm"); h.Add("tối"); break;
                    case ThoughtPic.Sleep: h.Add("ngủ"); break;
                    case ThoughtPic.Spot: h.Add("chỗ yêu thích"); break;
                    case ThoughtPic.Won: h.Add("săn"); h.Add("thắng"); break;
                    case ThoughtPic.Owner: h.Add("bạn"); break;
                }
            }
            foreach (ThoughtPic p in t.Pics) Of(p);
            return h.ToArray();
        }

        /// <summary>
        /// Bạn chạm mây: chưa có chữ thì AI nói ra điều bé đang nghĩ; có chữ rồi thì bé nghĩ tiếp (bé lớn nối với 1 chuyện cũ); nghe xong chạm nữa
        /// thì mở ô trò chuyện để trả lời bé. Chưa có AI: chạm lần đầu mây hiện thêm vì sao.
        /// </summary>
        public ThoughtTap Tap()
        {
            PetThought t = Now;
            if (t == null || Busy || Quiet || t.Key.StartsWith("work:", StringComparison.Ordinal)) return ThoughtTap.None;
            if (t.Words != null && t.Depth >= 1)
            {
                _brain.NoteSaid(PetLine.Words(t.Words, t.Mood));
                Show(null, false);
                return ThoughtTap.Talk;
            }
            bool deeper = t.Words != null;
            string facts = deeper ? ThoughtRules.DeeperFacts(t, ReminisceRules.Pick(_brain.Data, Today, HintsOf(t), _rand.NextDouble()), Stage) : t.Facts;
            string before = t.Words;
            if (facts != null && _brain.AskThink(facts, w =>
                {
                    if (w != null && deeper) t.Depth++;
                    Spoken(t, w ?? before);
                }, tapped: true))
            {
                if (_brain.Thinking && Now == t) Show(t, true);
                return ThoughtTap.Peek;
            }
            if (deeper || t.Depth > 0) return ThoughtTap.None;
            t.Depth++;   // chưa có AI: hé thêm vì sao (bé nhỏ cũng hiện đủ hình)
            if (t.Key.StartsWith("drive:", StringComparison.Ordinal) && Enum.TryParse(t.Key.Substring(6), out PetDrive d))
                t.Pics = ThoughtRules.Chain(d, ThoughtRules.Explain(d, _mind.Thinking()), (int)EvolutionStage.Adult);
            Show(t, false);
            return ThoughtTap.Peek;
        }

        // ------------------------------------------------------------------ bảng DEV

        /// <summary>Bảng DEV: nghĩ ngay về việc não muốn nhất lúc này (nhờ AI viết nếu có).</summary>
        public bool ThinkNowForDebug()
        {
            if (Busy || _pets.Current == null || _pets.Current.IsSleeping) return false;
            ThoughtContext ctx = _mind.Thinking();
            DriveScore best = default;
            foreach (DriveScore s in RecallRules.Score(ctx.Recall, ctx.Now, ToArray(ctx.Traits), ctx.Utc))
                if (s.Drive != PetDrive.None && s.Score > best.Score && ThoughtRules.PicOf(s.Drive) != ThoughtPic.None) best = s;
            if (best.Drive == PetDrive.None) return false;
            PetThought t = Want(best.Drive, ThoughtRules.Explain(best.Drive, ctx), ctx.FavPlace);
            if (_brain.Data != null) _brain.Data.LastThinkUtc = default;
            Present(t, true);
            return true;
        }

        /// <summary>Bảng DEV: phân vân ngay. false = chưa có AI / hết lượt / lúc này chẳng có gì để phân vân.</summary>
        public bool PonderNowForDebug() => !Busy && !(_pets.Current?.IsSleeping ?? true) && Ponder(3);

        /// <summary>Bảng DEV: quên câu đầu tiên của giai đoạn này để xem bé nói lại.</summary>
        public void ForgetFirstForDebug()
        {
            int stage = Stage;
            _brain.Data?.Sayings.RemoveAll(s => s.Stage == stage);
            _firstTries = 0;
            _firstUtc = DateTime.MinValue;
        }

        private static float[] ToArray(IList<float> l)
        {
            var a = new float[l.Count];
            l.CopyTo(a, 0);
            return a;
        }

        public void Dispose()
        {
            foreach (IDisposable s in _subs) s.Dispose();
            _subs.Clear();
            _mind.Followed = null;
            _mind.Felt = null;
        }
    }
}
