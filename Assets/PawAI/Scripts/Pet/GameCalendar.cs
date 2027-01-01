using System;
using PawAI.Core;

namespace PawAI.Pet
{
    /// <summary>
    /// Lịch ngày game có chốt chặn đồng hồ (C# thuần). Giờ lấy từ ServerClock nên có mạng thì chỉnh giờ máy không ăn thua. Không có mạng:
    ///  * chỉnh tới: sang ngày sớm, nhưng ngày đó coi như đã dùng, chỉnh về không được nhận lần nữa;
    ///  * chỉnh lùi: ngày game đứng yên tới khi đồng hồ đuổi kịp;
    ///  * máy từng chạy sai ngày quá xa (đứng yên từ 2 ngày trở lên): lấy ngày đúng làm mốc mới, quà ngày đó tính là đã nhận. Không mạng thì sửa tối đa
    ///    <see cref="OfflineRebases"/> lần. Có giờ máy chủ thì sửa bao nhiêu lần cũng được, nhưng đã mở lố mấy ngày thì ngày game đứng yên chờ ngày thật đuổi kịp
    ///    bấy nhiêu ngày (02/01, GDD G102): không thì tắt mạng, chỉnh tới từng ngày lấy quà rồi bật mạng lại là nhận được mãi.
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
            _pets.Calendar.Anchor = 0;
            _pets.Calendar.Used = 0;
        }

        private int Resolve(int raw)
        {
            CalendarData c = _pets.Calendar;
            if (c == null) return raw;
            if (c.Day == 0) c.Day = Math.Max(raw, GameDay.Parse(_pets.Daily?.LastLoginDay));   // file cũ: hôm nay đã nhận quà theo giờ máy thì không nhận lại
            bool trusted = _trusted != null && _trusted();
            bool fresh = trusted && (c.Anchor == 0 || raw < c.Anchor);   // lần đầu có giờ máy chủ: không biết trước đó đã mở lố chưa nên bỏ qua
            int paid = c.Anchor + c.Used;   // có giờ máy chủ: số ngày đã mở tính từ mốc phải kịp tới đây mới mở ngày kế
            if (!trusted)
            {
                if (raw > c.Day) Open(c, raw);
                else if (raw <= c.Day - 2 && c.Rebased < OfflineRebases)
                {
                    c.Rebased++;
                    Rebase(c, raw);
                }
            }
            else if (raw > c.Day && (fresh || raw > paid)) Open(c, raw);
            else
            {
                int day = fresh ? raw : Math.Max(raw, paid + 1);   // +1 = chính ngày mốc mới này cũng mở lại các lượt trong ngày
                if (raw <= c.Day - 2 && day < c.Day || !fresh && c.Day < paid) Rebase(c, day);
            }
            if (fresh || trusted && raw >= c.Anchor + c.Used)
            {
                c.Anchor = raw;
                c.Used = 0;
            }
            return c.Day;
        }

        private static void Open(CalendarData c, int day)
        {
            c.Day = day;
            c.Used++;
        }

        private void Rebase(CalendarData c, int day)
        {
            Open(c, day);
            DailyData d = _pets.Daily;
            if (d == null) return;
            string key = GameDay.Key(day);
            d.LastLoginDay = key;
            d.GiftClaimed = true;
            d.Day = key;
            d.ShownDay = key;
        }
    }
}
