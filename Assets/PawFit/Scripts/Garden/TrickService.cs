using System;
using System.Collections.Generic;
using System.Globalization;
using PawFit.Core;
using PawFit.Pet;

namespace PawFit.Garden
{
    /// <summary>Số liệu dạy trò — GDD G28 (chỉnh ở đây, không phải sửa code).</summary>
    public sealed class TrickConfig
    {
        /// <summary>Bé làm đúng bấy nhiêu lần lúc dạy thì thuộc trò.</summary>
        public int RepsToLearn = 5;

        /// <summary>Mỗi ngày dạy được bấy nhiêu lượt (bé cũng cần nghỉ). Lượt bé chưa làm được vẫn tính.</summary>
        public int LessonsPerDay = 12;

        /// <summary>Năng lượng dưới mức này thì bé không học nổi; mỗi lượt dạy tốn bấy nhiêu năng lượng.</summary>
        public float MinEnergy = 10f;
        public float LessonEnergy = 1f;

        /// <summary>
        /// Bạn vuốt đúng chuỗi rồi, bé có làm theo được không: BaseChance + MoodChance × vui / 100, đói (no &lt; HungryBelow)
        /// thì kém tập trung (trừ HungryPenalty). Luôn trong khoảng MinChance..MaxChance.
        /// </summary>
        public float BaseChance = 0.55f;
        public float MoodChance = 0.4f;
        public float HungryBelow = 20f;
        public float HungryPenalty = 0.2f;
        public float MinChance = 0.25f;
        public float MaxChance = 0.95f;

        /// <summary>Bé làm đúng thì được 1 miếng bánh khen: vui thêm bấy nhiêu.</summary>
        public float SuccessMood = 2f;

        /// <summary>Bảo bé làm trò đã thuộc: vui + điểm tình thân, cộng nhiều nhất mỗi PerformGapSeconds (bé vẫn làm mỗi lần bạn bảo).</summary>
        public float PerformGapSeconds = 20f;
        public float PerformMood = 4f;

        /// <summary>Bé tự làm trò (tình thân từ cấp Thương lắm): khi vui từ mức này, thỉnh thoảng (View hỏi mỗi lúc rảnh).</summary>
        public float SpontaneousMood = 70f;
        public float SpontaneousChance = 0.25f;
    }

    /// <summary>Kết quả 1 bước vuốt khi dạy trò.</summary>
    public enum LessonStep { Continue = 0, Wrong = 1, Complete = 2 }

    /// <summary>
    /// Nhận chuỗi vuốt của 1 lượt dạy (C# thuần): vuốt đúng mũi tên kế tiếp thì sáng mũi tên đó; sai thì làm lại từ đầu.
    /// Đủ chuỗi = Complete (View gọi <see cref="TrickService.Teach"/>).
    /// </summary>
    public sealed class TrickLesson
    {
        public TrickLesson(TrickDef def) { Def = def ?? throw new ArgumentNullException(nameof(def)); }

        public TrickDef Def { get; }

        /// <summary>Đã vuốt đúng bấy nhiêu mũi tên đầu.</summary>
        public int Index { get; private set; }

        public int Mistakes { get; private set; }

        public bool IsComplete => Index >= Def.Arrows.Length;

        public LessonStep Feed(TrickArrow arrow)
        {
            if (IsComplete) Index = 0;
            if (Def.Arrows[Index] == arrow)
            {
                Index++;
                return IsComplete ? LessonStep.Complete : LessonStep.Continue;
            }
            Mistakes++;
            Index = Def.Arrows[0] == arrow ? 1 : 0;   // vuốt sai nhưng trùng mũi tên đầu: coi như bắt đầu lại luôn
            return LessonStep.Wrong;
        }

        public void Reset() => Index = 0;
    }

    /// <summary>Đổi 1 cú vuốt trên màn hình ra mũi tên (dx sang phải, dy lên trên, đơn vị điểm ảnh).</summary>
    public static class TrickGestures
    {
        /// <summary>Ngắn hơn minLength: không tính. Hướng nghiêng quá (2 trục gần bằng nhau): không tính.</summary>
        public static TrickArrow? Classify(float dx, float dy, float minLength, float maxSkew = 0.85f)
        {
            float ax = Math.Abs(dx), ay = Math.Abs(dy);
            if (ax * ax + ay * ay < minLength * minLength) return null;
            float major = Math.Max(ax, ay), minor = Math.Min(ax, ay);
            if (major <= 0f || minor / major > maxSkew) return null;
            if (ax >= ay) return dx >= 0f ? TrickArrow.Right : TrickArrow.Left;
            return dy >= 0f ? TrickArrow.Up : TrickArrow.Down;
        }
    }

    /// <summary>Kết quả 1 lượt dạy / 1 lần bảo bé làm trò.</summary>
    public struct TrickAttempt
    {
        /// <summary>Bé không chịu học / không làm (đang ngủ, ốm, mệt, hết lượt hôm nay, chưa đủ thân...). Why = lý do.</summary>
        public bool Refused;
        public string Why;

        /// <summary>Bé làm được (lúc dạy) / bé làm trò (lúc bảo).</summary>
        public bool Success;

        /// <summary>Vừa thuộc trò ở lượt này.</summary>
        public bool Learned;

        /// <summary>Số lần đúng sau lượt này (lúc dạy).</summary>
        public int Reps;

        /// <summary>Lần này có được cộng vui + điểm (lúc bảo làm: cách lần trước đủ lâu).</summary>
        public bool Rewarded;
    }

    /// <summary>Vừa dạy / bảo bé làm 1 trò (View chạy hoạt cảnh; nhiệm vụ ngày đếm).</summary>
    public readonly struct TrickDone
    {
        public readonly TrickKind Kind;
        public readonly bool Performed;
        public readonly bool Success;
        public readonly bool Learned;

        public TrickDone(TrickKind kind, bool performed, bool success, bool learned)
        {
            Kind = kind;
            Performed = performed;
            Success = success;
            Learned = learned;
        }
    }

    /// <summary>Bé vừa thuộc 1 trò mới (View chúc mừng; sổ kỷ niệm ghi lại).</summary>
    public readonly struct TrickLearned
    {
        public readonly TrickKind Kind;
        public readonly int Count;

        public TrickLearned(TrickKind kind, int count)
        {
            Kind = kind;
            Count = count;
        }
    }

    /// <summary>
    /// Dạy bé làm trò (Phase 12.2, C# thuần). Mỗi trò = 1 chuỗi vuốt (vd Ngồi ↓↓↓). Bạn vuốt đúng chuỗi thì bé thử làm theo:
    /// bé vui / no thì dễ làm được; đúng đủ RepsToLearn lần là thuộc. Trò khó hơn cần thân hơn mới chịu học.
    /// Thuộc rồi thì bảo bé làm lúc nào cũng được (vui + tình thân). Thuộc đủ 4 trò cũng đủ điều kiện lên Ultimate
    /// (thay cho 4 chiêu đấu — đường cho người không thích đánh nhau).
    /// </summary>
    public sealed class TrickService
    {
        private readonly PetService _pets;
        private readonly HealthService _health;
        private readonly ITimeProvider _time;
        private readonly EventBus _bus;
        private readonly IRandom _rng;
        private readonly TrickConfig _cfg;
        private readonly Func<DateTime, DateTime> _toLocal;
        private readonly ILog _log;
        private DateTime _lastPerformUtc = DateTime.MinValue;

        public TrickService(PetService pets, HealthService health, ITimeProvider time, EventBus bus, IRandom rng, TrickConfig cfg = null,
                            Func<DateTime, DateTime> toLocal = null, ILog log = null)
        {
            _pets = pets ?? throw new ArgumentNullException(nameof(pets));
            _health = health ?? throw new ArgumentNullException(nameof(health));
            _time = time ?? throw new ArgumentNullException(nameof(time));
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
            _rng = rng ?? throw new ArgumentNullException(nameof(rng));
            _cfg = cfg ?? new TrickConfig();
            _toLocal = toLocal ?? (utc => utc.ToLocalTime());
            _log = log;
        }

        public TrickConfig Config => _cfg;

        private BondData Bond => _pets.Bond;

        public int BondLevel => BondRules.Level(Bond, _pets.Config.Bond);

        public bool IsUnlocked(TrickKind kind) => BondLevel >= TrickBook.Def(kind).BondLevel;

        public bool Knows(TrickKind kind) => BondRules.Knows(Bond, kind);

        public int Reps(TrickKind kind) => Math.Min(_cfg.RepsToLearn, BondRules.TrickReps(Bond, kind));

        public int LearnedCount => BondRules.TrickCount(Bond);

        /// <summary>Thuộc đủ trò để lên Ultimate chưa (thay cho 4 chiêu đấu).</summary>
        public bool EnoughForUltimate => LearnedCount >= _pets.Config.Evolution.UltimateTricksNeeded;

        /// <summary>Các trò đã thuộc (theo thứ tự trong TrickBook).</summary>
        public List<TrickKind> Known
        {
            get
            {
                var list = new List<TrickKind>();
                foreach (TrickDef d in TrickBook.All)
                    if (Knows(d.Kind)) list.Add(d.Kind);
                return list;
            }
        }

        public int LessonsLeftToday
        {
            get
            {
                BondData b = Bond;
                if (b == null) return 0;
                return b.LessonDay == Today ? Math.Max(0, _cfg.LessonsPerDay - b.LessonsToday) : _cfg.LessonsPerDay;
            }
        }

        /// <summary>Dạy được trò này bây giờ không (không được thì `why` = lý do để nhắc người chơi).</summary>
        public bool CanTeach(TrickKind kind, out string why)
        {
            why = null;
            PetData p = _pets.Current;
            if (p == null) why = "không có thú";
            else if (Knows(kind)) why = "bé thuộc trò này rồi";
            else if (!IsUnlocked(kind)) why = "thân hơn nữa (" + BondRules.Title(TrickBook.Def(kind).BondLevel) + ") bé mới chịu học trò này";
            else if (p.IsSleeping) why = "bé đang ngủ";
            else if (_health.IsIll) why = "bé đang ốm, chữa khỏi rồi học nhé";
            else if (p.Needs.Energy < _cfg.MinEnergy) why = "bé mệt rồi, cho bé ngủ đã";
            else if (LessonsLeftToday <= 0) why = "hôm nay bé học đủ rồi, mai học tiếp nhé";
            return why == null;
        }

        /// <summary>Tỉ lệ bé làm theo được ở lượt dạy tới (vui / no ảnh hưởng).</summary>
        public float SuccessChance
        {
            get
            {
                PetData p = _pets.Current;
                if (p == null) return 0f;
                float c = _cfg.BaseChance + _cfg.MoodChance * p.Needs.Mood / 100f;
                if (p.Needs.Satiety < _cfg.HungryBelow) c -= _cfg.HungryPenalty;
                return Math.Max(_cfg.MinChance, Math.Min(_cfg.MaxChance, c));
            }
        }

        /// <summary>
        /// 1 lượt dạy: View gọi khi bạn đã vuốt đúng cả chuỗi của trò. Tốn 1 lượt + chút năng lượng; bé làm được thì
        /// +1 lần đúng, được bánh khen (vui) + điểm tình thân; đủ lần thì thuộc trò.
        /// </summary>
        public TrickAttempt Teach(TrickKind kind)
        {
            if (!CanTeach(kind, out string why)) return new TrickAttempt { Refused = true, Why = why };
            BondData b = Bond;
            string today = Today;
            if (b.LessonDay != today)
            {
                b.LessonDay = today;
                b.LessonsToday = 0;
            }
            b.LessonsToday++;
            bool ok = _rng.NextDouble() < SuccessChance;
            _pets.Spend(NeedType.Energy, _cfg.LessonEnergy);
            var r = new TrickAttempt { Success = ok, Reps = Reps(kind) };
            if (ok && _pets.HasPet)
            {
                while (b.TrickReps.Count <= (int)kind) b.TrickReps.Add(0);
                b.TrickReps[(int)kind]++;
                r.Reps = Reps(kind);
                _pets.Care(NeedType.Mood, _cfg.SuccessMood);
                _bus.Publish(new BondMoment(BondSource.Trick, "học trò " + TrickBook.Name(kind)));
                if (b.TrickReps[(int)kind] >= _cfg.RepsToLearn)
                {
                    b.TrickMask |= 1 << (int)kind;
                    r.Learned = true;
                    _log?.Info("[PawFit] Bé thuộc trò " + TrickBook.Name(kind) + " (" + LearnedCount + " trò)");
                    _bus.Publish(new BondMoment(BondSource.TrickLearned, "thuộc trò " + TrickBook.Name(kind)));
                    _bus.Publish(new TrickLearned(kind, LearnedCount));
                }
            }
            _pets.Save();
            _bus.Publish(new TrickDone(kind, false, ok, r.Learned));
            return r;
        }

        public bool CanPerform(TrickKind kind, out string why)
        {
            why = null;
            PetData p = _pets.Current;
            if (p == null) why = "không có thú";
            else if (!Knows(kind)) why = "bé chưa thuộc trò này";
            else if (p.IsSleeping) why = "bé đang ngủ";
            else if (_health.IsIll) why = "bé đang ốm";
            return why == null;
        }

        /// <summary>Bảo bé làm 1 trò đã thuộc. Lần nào bé cũng làm; cách lần được thưởng trước đủ lâu thì vui + tình thân.</summary>
        public TrickAttempt Perform(TrickKind kind)
        {
            if (!CanPerform(kind, out string why)) return new TrickAttempt { Refused = true, Why = why };
            var r = new TrickAttempt { Success = true, Reps = Reps(kind) };
            DateTime now = _time.UtcNow;
            if ((now - _lastPerformUtc).TotalSeconds >= _cfg.PerformGapSeconds)
            {
                _lastPerformUtc = now;
                r.Rewarded = true;
                _pets.Care(NeedType.Mood, _cfg.PerformMood);
                _bus.Publish(new BondMoment(BondSource.Trick, "làm trò " + TrickBook.Name(kind)));
            }
            _bus.Publish(new TrickDone(kind, true, true, false));
            return r;
        }

        /// <summary>
        /// Bé tự làm trò cho bạn xem (tình thân từ cấp Thương lắm, bé đang vui): View hỏi lúc bé rảnh, `roll` 0..1 ngẫu nhiên.
        /// Trả trò bé muốn làm, hoặc null.
        /// </summary>
        public TrickKind? Spontaneous(double roll)
        {
            PetData p = _pets.Current;
            if (p == null || p.IsSleeping || _health.IsIll) return null;
            if (BondLevel < _pets.Config.Bond.SpontaneousTrickLevel || p.Needs.Mood < _cfg.SpontaneousMood) return null;
            if (roll >= _cfg.SpontaneousChance) return null;
            List<TrickKind> known = Known;
            if (known.Count == 0) return null;
            int i = Math.Min(known.Count - 1, (int)(roll / _cfg.SpontaneousChance * known.Count));
            return known[i];
        }

        /// <summary>Dòng mô tả trò cho sổ tay: tên, chuỗi vuốt, tiến độ / đã thuộc / cần thân tới đâu.</summary>
        public string Describe(TrickKind kind)
        {
            TrickDef d = TrickBook.Def(kind);
            string arrows = TrickBook.ArrowsText(d);
            if (Knows(kind)) return d.Name + " " + arrows + " · đã thuộc";
            if (!IsUnlocked(kind)) return d.Name + " · cần " + BondRules.Title(d.BondLevel);
            return d.Name + " " + arrows + " · " + Reps(kind) + "/" + _cfg.RepsToLearn;
        }

        // ------------------------------------------------------------------ bảng DEV

        /// <summary>Bảng DEV: bé thuộc ngay mọi trò đã mở (thử lên Ultimate bằng trò).</summary>
        public void LearnAllForDebug()
        {
            BondData b = Bond;
            if (b == null) return;
            foreach (TrickDef d in TrickBook.All)
            {
                if (!IsUnlocked(d.Kind) || Knows(d.Kind)) continue;
                while (b.TrickReps.Count <= (int)d.Kind) b.TrickReps.Add(0);
                b.TrickReps[(int)d.Kind] = _cfg.RepsToLearn;
                b.TrickMask |= 1 << (int)d.Kind;
                _bus.Publish(new TrickLearned(d.Kind, LearnedCount));
            }
            _pets.Save();
        }

        private string Today => _toLocal(_time.UtcNow).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
    }
}
