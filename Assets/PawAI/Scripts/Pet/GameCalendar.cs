using System;
using PawAI.Core;

namespace PawAI.Pet
{
    /// <summary>
    /// Lịch ngày game có chốt chặn đồng hồ (C# thuần). Giờ lấy từ ServerClock nên có mạng thì chỉnh giờ máy không ăn thua. Không có mạng:
    ///  * chỉnh tới: sang ngày sớm, nhưng ngày đó coi như đã dùng, chỉnh về không được nhận lần nữa;
    ///  * chỉnh lùi: ngày game đứng yên tới khi đồng hồ đuổi kịp;
    ///  * máy từng chạy sai ngày quá xa (đứng yên từ 2 ngày trở lên): lấy ngày đúng làm mốc mới, quà ngày đó tính là đã nhận. Có giờ máy chủ thì sửa bao nhiêu lần
    ///    cũng được, không mạng thì tối đa <see cref="OfflineRebases"/> lần để khỏi thành cách nhận quà nhiều lần.
    /// </summary>
    public sealed class GameCalendar
    {
        public const int OfflineRebases = 3;

        private readonly PetService _pets;
        private readonly ITimeProvider _time;
        private readonly Func<bool> _trusted;

        /// <param name="trusted">Giờ đang dùng có phải giờ máy chủ không. null = không.</param>
        public GameCalendar(PetService pets, ITimeProvider time, Func<bool> trusted = null)
        {
            _pets = pets ?? throw new ArgumentNullException(nameof(pets));
            _time = time ?? throw new ArgumentNullException(nameof(time));
            _trusted = trusted;
        }

        /// <summary>Hôm nay (số thứ tự ngày game).</summary>
        public int Today => Resolve(GameDay.Of(_time.UtcNow));

        /// <summary>Đổi giờ UTC ra "giờ" có phần ngày là ngày game, đưa vào tham số toLocal của các service đếm lượt theo ngày.</summary>
        public DateTime Clock(DateTime utc) => GameDay.Date(Resolve(GameDay.Of(utc)));

        /// <summary>Còn bao lâu nữa sang ngày mới.</summary>
        public TimeSpan UntilReset => GameDay.StartUtc(Today + 1) - _time.UtcNow;

        /// <summary>Bảng DEV: vừa tua giờ rồi trả về giờ thật thì lấy hôm nay làm mốc lại.</summary>
        public void ResetForDebug()
        {
            if (_pets.Calendar == null) return;
            _pets.Calendar.Day = GameDay.Of(_time.UtcNow);
            _pets.Calendar.Rebased = 0;
        }

        private int Resolve(int raw)
        {
            CalendarData c = _pets.Calendar;
            if (c == null) return raw;
            if (c.Day == 0) c.Day = Math.Max(raw, GameDay.Parse(_pets.Daily?.LastLoginDay));   // file cũ: hôm nay đã nhận quà theo giờ máy thì không nhận lại
            if (raw > c.Day) c.Day = raw;
            else if (raw <= c.Day - 2 && Rebase(c)) c.Day = raw;
            return c.Day;
        }

        private bool Rebase(CalendarData c)
        {
            bool trusted = _trusted != null && _trusted();
            if (!trusted && c.Rebased >= OfflineRebases) return false;
            if (!trusted) c.Rebased++;
            DailyData d = _pets.Daily;
            if (d == null) return true;
            string today = GameDay.Key(GameDay.Of(_time.UtcNow));
            d.LastLoginDay = today;
            d.GiftClaimed = true;
            d.Day = today;
            d.ShownDay = today;
            return true;
        }
    }
}
