using System;
using System.Collections.Generic;

namespace PawAI.Core
{
    /// <summary>Mùa của trời đất trong game (G112), máy chủ quyết định cho mọi người chơi. Khác "mùa xếp hạng" và "mùa Thẻ". Chỉ thêm vào cuối, máy chủ gửi theo số.</summary>
    public enum YearSeason { Spring = 0, Summer = 1, Autumn = 2, Winter = 3 }

    /// <summary>1 dòng trong lịch mùa: từ lúc này trở đi là mùa này.</summary>
    public sealed class SeasonStep
    {
        /// <summary>YearSeason.</summary>
        public int Season;

        /// <summary>Lúc bắt đầu (mili giây UTC).</summary>
        public long FromMs;
    }

    /// <summary>Mùa vừa đổi (máy chủ đổi lịch, hoặc tới ngày đã hẹn).</summary>
    public readonly struct SeasonChanged
    {
        public readonly YearSeason Season;
        public SeasonChanged(YearSeason season) { Season = season; }
    }

    /// <summary>Đọc lịch mùa (C# thuần, máy chủ và máy chơi dùng chung).</summary>
    public static class SeasonCalendar
    {
        public const int Count = 4, MaxSteps = 32;

        /// <summary>Chưa có lịch, hoặc trước dòng đầu tiên: mùa xuân.</summary>
        public const YearSeason Default = YearSeason.Spring;

        public static bool IsSeason(int s) => s >= 0 && s < Count;

        public static string Name(YearSeason s)
        {
            switch (s)
            {
                case YearSeason.Summer: return "Mùa hè";
                case YearSeason.Autumn: return "Mùa thu";
                case YearSeason.Winter: return "Mùa đông";
                default: return "Mùa xuân";
            }
        }

        /// <summary>Cảnh riêng của mùa này đã dựng xong chưa. Chưa xong thì vườn và đường dạo giữ cảnh thường, chỉ trời đổi theo mùa.</summary>
        public static bool Dressed(YearSeason s) => s == YearSeason.Spring;

        public static long Ms(DateTime utc) => (long)(utc - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalMilliseconds;

        /// <summary>Mùa ở lúc `utc` theo lịch.</summary>
        public static YearSeason At(IReadOnlyList<SeasonStep> steps, DateTime utc)
        {
            if (steps == null) return Default;
            long now = Ms(utc), best = long.MinValue;
            YearSeason season = Default;
            foreach (SeasonStep s in steps)
            {
                if (s == null || !IsSeason(s.Season) || s.FromMs > now || s.FromMs < best) continue;
                best = s.FromMs;
                season = (YearSeason)s.Season;
            }
            return season;
        }

        /// <summary>Lịch dùng được: bỏ dòng hỏng và mùa mà bản game này chưa biết, xếp cũ trước, trùng giờ thì giữ dòng sau, tối đa MaxSteps dòng mới nhất.</summary>
        public static List<SeasonStep> Clean(IEnumerable<SeasonStep> steps)
        {
            var list = new List<SeasonStep>();
            if (steps == null) return list;
            foreach (SeasonStep s in steps)
            {
                if (s == null || !IsSeason(s.Season)) continue;
                list.RemoveAll(x => x.FromMs == s.FromMs);
                list.Add(new SeasonStep { Season = s.Season, FromMs = s.FromMs });
            }
            list.Sort((a, b) => a.FromMs.CompareTo(b.FromMs));
            if (list.Count > MaxSteps) list.RemoveRange(0, list.Count - MaxSteps);
            return list;
        }
    }

    /// <summary>
    /// Mùa trong game lúc này (G112, Dat: "Mùa trong game do server quy định, ảnh hưởng cả vườn và đi dạo"). Máy chủ gửi cả lịch nên mất mạng vẫn đổi mùa đúng ngày đã hẹn;
    /// lịch nhận lần cuối nằm trong file tài khoản (OnlineService). Chưa bao giờ nối được máy chủ thì là mùa xuân.
    /// </summary>
    public sealed class SeasonService
    {
        private readonly ITimeProvider _time;
        private readonly EventBus _bus;
        private List<SeasonStep> _steps = new List<SeasonStep>();
        private YearSeason _last;
        private YearSeason? _forced;

        public SeasonService(ITimeProvider time, EventBus bus = null)
        {
            _time = time ?? throw new ArgumentNullException(nameof(time));
            _bus = bus;
            _last = Now;
        }

        public IReadOnlyList<SeasonStep> Steps => _steps;

        public YearSeason Now => At(_time.UtcNow);

        public YearSeason At(DateTime utc) => _forced ?? SeasonCalendar.At(_steps, utc);

        /// <summary>Bảng DEV: ép mùa. null = theo máy chủ.</summary>
        public YearSeason? ForcedForDebug
        {
            get => _forced;
            set
            {
                _forced = value;
                Update();
            }
        }

        /// <summary>Lịch từ máy chủ (hoặc từ file tài khoản lúc mở game). Trả true nếu khác lịch đang giữ.</summary>
        public bool Receive(IEnumerable<SeasonStep> steps)
        {
            if (steps == null) return false;
            List<SeasonStep> next = SeasonCalendar.Clean(steps);
            bool same = next.Count == _steps.Count;
            for (int i = 0; same && i < next.Count; i++) same = next[i].Season == _steps[i].Season && next[i].FromMs == _steps[i].FromMs;
            _steps = next;
            Update();
            return !same;
        }

        /// <summary>Gọi đều đặn: tới ngày đổi mùa thì báo.</summary>
        public void Update()
        {
            YearSeason now = Now;
            if (now == _last) return;
            _last = now;
            _bus?.Publish(new SeasonChanged(now));
        }
    }
}
