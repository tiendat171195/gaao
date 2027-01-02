using System;
using System.Collections.Generic;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Garden
{
    /// <summary>Số liệu nết riêng (GDD G109) — chỉnh ở đây, không phải sửa code.</summary>
    public sealed class RitualConfig
    {
        /// <summary>Cùng 1 lúc (vd vuốt nhiều lượt liền) chỉ đếm 1 lần trong bấy nhiêu phút; làm nết xong bấy nhiêu phút sau mới làm lại.</summary>
        public double CountGapMinutes = 10, RepeatMinutes = 8;

        /// <summary>Lỡ lúc (bé đang bận) quá bấy nhiêu giây thì thôi. Tắm xong còn lắc nước, lau khăn nên chờ lâu hơn.</summary>
        public double WaitSeconds = 90, BathWaitSeconds = 240;

        /// <summary>Vào vườn bấy nhiêu giây mới nghĩ ra nết mới; AI chưa trả lời được thì bấy nhiêu giây sau hỏi lại.</summary>
        public double SettleSeconds = 30, RetrySeconds = 120;
    }

    /// <summary>
    /// G109 · Nết riêng chạy trong vườn (C# thuần): nghe những lúc bé trải qua (<see cref="InstinctService.Moment"/>), tới lúc có nết thì chờ bé rảnh rồi
    /// bảo View làm cử chỉ; đủ tuổi + sống đủ thì đưa 3 nết hợp bé cho bộ não AI chọn 1. Máy chưa có bộ não AI: chờ lâu gấp đôi rồi luật tự chọn.
    /// App gọi <see cref="Tick"/> mỗi giây khi ở vườn.
    /// </summary>
    public sealed class RitualService : IDisposable
    {
        private readonly PetService _pets;
        private readonly ITimeProvider _time;
        private readonly BrainService _brain;
        private readonly InstinctService _mind;
        private readonly ThoughtService _thoughts;
        private readonly RitualConfig _cfg;
        private readonly Func<DateTime, DateTime> _toLocal;
        private readonly IDisposable _sub;
        private readonly Dictionary<int, DateTime> _counted = new Dictionary<int, DateTime>(), _done = new Dictionary<int, DateTime>();
        private Ritual _pending;
        private DateTime _pendingUtc, _startUtc, _askUtc = DateTime.MinValue;
        private bool _asking;

        public RitualService(PetService pets, ITimeProvider time, EventBus bus, BrainService brain, InstinctService mind, ThoughtService thoughts,
                             Func<DateTime, DateTime> toLocal = null, RitualConfig cfg = null)
        {
            _pets = pets ?? throw new ArgumentNullException(nameof(pets));
            _time = time ?? throw new ArgumentNullException(nameof(time));
            _brain = brain ?? throw new ArgumentNullException(nameof(brain));
            _mind = mind ?? throw new ArgumentNullException(nameof(mind));
            _thoughts = thoughts ?? throw new ArgumentNullException(nameof(thoughts));
            _toLocal = toLocal ?? (utc => utc.ToLocalTime());
            _cfg = cfg ?? new RitualConfig();
            _startUtc = time.UtcNow;
            _mind.Moment = OnMoment;
            _sub = bus.Subscribe<PetCreated>(e => Reset());
        }

        /// <summary>View làm cử chỉ của nết (true = bé đã làm). null = không có View.</summary>
        public Func<RitualAct, bool> Perform { get; set; }

        /// <summary>Bé đang rảnh tay rảnh chân không (App nối PetBrain.AtLeisure). null = coi như rảnh.</summary>
        public Func<bool> AtLeisure { get; set; }

        /// <summary>Đang hướng dẫn người mới / không ở vườn. null = không bận.</summary>
        public Func<bool> Hushed { get; set; }

        /// <summary>Nết đang chờ bé rảnh để làm (test / bảng DEV).</summary>
        public Ritual Waiting => _pending;

        private BrainData Data => _pets.Brain;
        private int Stage => (int)(_pets.Current?.Growth?.Stage ?? EvolutionStage.Baby);
        private string Today => BrainRules.DayKey(_toLocal(_time.UtcNow));

        private void Reset()
        {
            _counted.Clear();
            _done.Clear();
            _pending = null;
            _asking = false;
        }

        private bool Within(Dictionary<int, DateTime> at, int cue, double minutes) =>
            at.TryGetValue(cue, out DateTime t) && Math.Abs((_time.UtcNow - t).TotalMinutes) < minutes;

        private void OnMoment(RitualCue cue)
        {
            BrainData b = Data;
            if (b == null) return;
            int c = (int)cue;
            if (!Within(_counted, c, _cfg.CountGapMinutes))
            {
                _counted[c] = _time.UtcNow;
                RitualRules.Live(b, cue);
            }
            Ritual r = RitualRules.Of(b, cue);
            if (r == null || Within(_done, c, _cfg.RepeatMinutes)) return;
            _pending = r;
            _pendingUtc = _time.UtcNow;
        }

        /// <summary>Bạn vừa tới vườn (App báo lúc mở game / quay lại app: lúc đó lớp phản ứng đã chào trước khi có dịch vụ này).</summary>
        public void Arrived() => OnMoment(RitualCue.Arrive);

        /// <summary>Mỗi giây khi ở vườn.</summary>
        public void Tick()
        {
            if (_pets.Current == null || (Hushed?.Invoke() ?? false)) return;
            if (_pending != null)
            {
                double wait = (_time.UtcNow - _pendingUtc).TotalSeconds;
                if (wait < 0 || wait > (_pending.Cue == (int)RitualCue.AfterBath ? _cfg.BathWaitSeconds : _cfg.WaitSeconds)) _pending = null;
            }
            if (_pets.Current.IsSleeping || !(AtLeisure?.Invoke() ?? true)) return;
            if (_pending != null)
            {
                if (Perform == null || !Perform((RitualAct)_pending.Act)) return;
                _done[_pending.Cue] = _time.UtcNow;
                _pending = null;
                return;
            }
            Grow(false);
        }

        /// <summary>Tới tuổi có thêm nết: AI chọn 1 trong 3. `now` = bảng DEV, khỏi chờ đủ điều kiện.</summary>
        private bool Grow(bool now)
        {
            BrainData b = Data;
            DateTime utc = _time.UtcNow;
            if (b == null || _asking || _thoughts.Busy || _thoughts.Now != null) return false;
            if (!now && (!RitualRules.Due(b, Stage, Today) || (utc - _startUtc).TotalSeconds < _cfg.SettleSeconds || (utc - _askUtc).TotalSeconds < _cfg.RetrySeconds)) return false;
            List<Ritual> options = RitualRules.Candidates(b, Stage, _pets.Current.Hidden?.Seed ?? 1U);
            if (options.Count == 0) return false;
            bool ai = _brain.Mind != null && _brain.Mind.Available;
            if (!ai || options.Count < 2)
            {
                if (!now && b.RitualLived < RitualRules.LivedToGrow * 2) return false;   // chờ bộ não AI tải xong thêm một thời gian
                Adopt(options[0], null, null);
                return true;
            }
            if (!_brain.CanThink) return false;   // AI đang bận việc khác: lượt sau
            _askUtc = utc;
            _asking = true;
            var t = new PetThought { Key = "ritual", Mood = VoiceMood.Happy, Facts = "Bé sắp có một nết riêng của mình." };
            var lines = new List<string>();
            foreach (Ritual r in options)
            {
                lines.Add(RitualRules.Label(r));
                ThoughtPic p = PicOf((RitualCue)r.Cue);
                if (!t.Options.Contains(p)) t.Options.Add(p);
            }
            if (t.Options.Count < options.Count)   // trùng hình thì mây chỉ hiện 1 hình "đang nghĩ"
            {
                t.Pics.Add(t.Options[0]);
                t.Options.Clear();
            }
            _thoughts.Tell(t, true);
            PetData whose = _pets.Current;
            bool sent = _brain.AskDecide(lines, RitualRules.Facts(b), (pick, why) =>
            {
                _asking = false;
                if (_pets.Current != whose || pick < 0)   // AI bị ngắt / viết hỏng: lần sau hỏi lại, nết đi theo bé cả đời nên không chọn bừa
                {
                    _thoughts.Close(t);
                    return;
                }
                if (t.Options.Count > 0) t.Pick = pick;
                Adopt(options[pick], why, t);
            }, true);
            if (sent) return true;
            _asking = false;
            _thoughts.Close(t);
            return false;
        }

        private void Adopt(Ritual r, string why, PetThought t)
        {
            BrainData b = Data;
            if (b == null) return;
            RitualRules.Adopt(b, r, why, Today);
            _pets.Save();
            if (t != null)
            {
                t.Pics = new List<ThoughtPic> { PicOf((RitualCue)r.Cue), ThoughtPic.Love };
                t.Facts = "Bé vừa có nết riêng: " + RitualRules.Label(r) + ".";
                t.Words = why;
                if (why != null) _mind.Note(why);
                if (_thoughts.Now == t) _thoughts.Tell(t, false);
            }
            _pending = r;   // làm thử luôn cho bạn thấy
            _pendingUtc = _time.UtcNow;
        }

        public static ThoughtPic PicOf(RitualCue c)
        {
            switch (c)
            {
                case RitualCue.Arrive: return ThoughtPic.Owner;
                case RitualCue.AfterMeal: return ThoughtPic.Food;
                case RitualCue.AfterPet: return ThoughtPic.Love;
                case RitualCue.AfterBath: return ThoughtPic.Bath;
                case RitualCue.AfterPlay: return ThoughtPic.Ball;
                case RitualCue.AfterWake: return ThoughtPic.Sleep;
                case RitualCue.Rain: return ThoughtPic.Rain;
                default: return ThoughtPic.Won;
            }
        }

        /// <summary>Bảng DEV: có thêm 1 nết ngay (hết chỗ thì bỏ nết cũ nhất). false = đang bận nghĩ / chưa có gì để chọn.</summary>
        public bool GrowNowForDebug()
        {
            BrainData b = Data;
            if (b == null) return false;
            for (int c = 0; c < RitualRules.CueCount; c++) b.RitualSeen[c] = Math.Max(b.RitualSeen[c], RitualRules.SeenToHold);
            if (b.Rituals.Count >= RitualRules.Max) b.Rituals.RemoveAt(0);
            return Grow(true);
        }

        /// <summary>Bảng DEV: làm lại nết thứ `i` ngay.</summary>
        public void ShowForDebug(int i)
        {
            BrainData b = Data;
            if (b == null || i < 0 || i >= b.Rituals.Count) return;
            _pending = b.Rituals[i];
            _pendingUtc = _time.UtcNow;
        }

        public void Dispose()
        {
            _sub.Dispose();
            _mind.Moment = null;
        }
    }
}
