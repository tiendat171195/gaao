using System;
using System.Globalization;

namespace PawAI.Core
{
    /// <summary>
    /// Ngày của game (Dat 26/12: "1 ngày reset lúc 6h am gmt+7"): ngày mới bắt đầu lúc 6 giờ sáng giờ Việt Nam, giống nhau cho mọi máy dù máy đặt múi giờ nào.
    /// Dời giờ UTC đi 1 tiếng là ra ngày game (6:00 GMT+7 = 23:00 UTC hôm trước).
    /// Dùng cho mọi thứ "mỗi ngày 1 lần" có thưởng. Trời sáng / tối, nhật ký, thói quen của bé vẫn theo giờ trên máy.
    /// </summary>
    public static class GameDay
    {
        public const int ResetHour = 6, UtcOffset = 7;

        private static readonly DateTime Epoch = new DateTime(2020, 1, 1);   // thứ Tư

        /// <summary>Giờ game: phần ngày của kết quả là ngày game.</summary>
        public static DateTime Shift(DateTime utc) => utc.AddHours(UtcOffset - ResetHour);

        /// <summary>Số thứ tự ngày game.</summary>
        public static int Of(DateTime utc) => (int)Math.Floor((Shift(utc) - Epoch).TotalDays);

        public static DateTime Date(int day) => Epoch.AddDays(day);

        /// <summary>Lúc ngày game này bắt đầu (UTC).</summary>
        public static DateTime StartUtc(int day) => DateTime.SpecifyKind(Date(day).AddHours(ResetHour - UtcOffset), DateTimeKind.Utc);

        public static string Key(int day) => Date(day).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        /// <summary>Ngày game của khóa "yyyy-MM-dd"; -1 = khóa trống hoặc hỏng.</summary>
        public static int Parse(string key) =>
            DateTime.TryParseExact(key, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime d) ? (int)(d - Epoch).TotalDays : -1;

        /// <summary>Tuần tính từ thứ Hai: ngày thứ Hai của tuần chứa ngày này.</summary>
        public static int WeekStart(int day) => day - ((int)Date(day).DayOfWeek + 6) % 7;

        /// <summary>Mùa = tháng dương lịch, vd 202612.</summary>
        public static int Month(int day)
        {
            DateTime d = Date(day);
            return d.Year * 100 + d.Month;
        }

        /// <summary>Ngày đầu tiên của tháng sau.</summary>
        public static int NextMonthStart(int day)
        {
            DateTime d = Date(day);
            return (int)(new DateTime(d.Year, d.Month, 1).AddMonths(1) - Epoch).TotalDays;
        }
    }

    /// <summary>Lịch game trong file lưu: ngày xa nhất đã tới (đồng hồ chỉnh lùi thì ngày game đứng yên) + số lần đã sửa lại khi máy từng chạy sai ngày.</summary>
    public sealed class CalendarData
    {
        public int Day;
        public int Rebased;
    }
}
