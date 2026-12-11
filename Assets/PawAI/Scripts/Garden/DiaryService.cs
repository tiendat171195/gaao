using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Garden
{
    /// <summary>Bé vừa viết xong 1 trang nhật ký (sang ngày mới).</summary>
    public readonly struct DiaryWritten
    {
        public readonly DiaryEntry Entry;
        public DiaryWritten(DiaryEntry entry) { Entry = entry; }
    }

    /// <summary>
    /// Nhật ký của bé (Phase 13.2, C# thuần): trong ngày đếm những việc hai bạn làm cùng nhau (ăn, tắm, vuốt ve, ru ngủ, chơi,
    /// quả / món khoái, đi dạo + bạn mới, trò mới, hiểu ý bé, quà, kho báu, lên cấp tình thân, sinh nhật, trời mưa / cầu vồng);
    /// sang ngày thì bé viết 1 trang bằng giọng của mình, kết theo tính cách. Vắng mấy ngày thì có trang "bé chờ bạn".
    /// Giữ 30 trang gần nhất. Ngày tính theo giờ trên máy.
    /// </summary>
    public sealed class DiaryService : IDisposable
    {
        public const int MaxPages = 30;

        private static readonly string[] Endings =
        {
            "Một ngày thật yên bình.", "Mai {n} sẽ còn mạnh hơn nữa!", "Mai mình chơi tiếp nha!", "{n} thích ở cạnh bạn lắm...",
            "Hừm, hôm nay cũng tạm được đó.", "Giờ {n} đi ngủ đây, khò khò...", "Không biết mai có gì mới nhỉ?",
            "Hôm nay {n} vui... hay buồn nhỉ? Vui chứ!",
        };

        private readonly PetService _pets;
        private readonly ITimeProvider _time;
        private readonly EventBus _bus;
        private readonly Func<DateTime, DateTime> _toLocal;
        private readonly ILog _log;
        private readonly List<IDisposable> _subs = new List<IDisposable>();
        private DateTime _lastCuddleUtc = DateTime.MinValue;

        public DiaryService(PetService pets, ITimeProvider time, EventBus bus, Func<DateTime, DateTime> toLocal = null, ILog log = null)
        {
            _pets = pets ?? throw new ArgumentNullException(nameof(pets));
            _time = time ?? throw new ArgumentNullException(nameof(time));
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
            _toLocal = toLocal ?? (utc => utc.ToLocalTime());
            _log = log;
            _subs.Add(bus.Subscribe<CareDone>(OnCare));
            _subs.Add(bus.Subscribe<PlayDone>(e =>
            {
                if (BondService.ToyOf(e.Kind) != ToyKind.None) Count(d => d.Plays++);
            }));
            _subs.Add(bus.Subscribe<FruitEaten>(e => Count(d =>
            {
                d.Fruits++;
                if (e.Kind == BondRules.FavoriteFruit(_pets.Current?.Hidden)) d.FavoriteFruit = true;
            })));
            _subs.Add(bus.Subscribe<DishEaten>(e => Count(d =>
            {
                d.Dishes++;
                d.Dish = DishBook.Name(e.Kind);
                if (e.Kind == BondRules.FavoriteDish(_pets.Current?.Hidden)) d.FavoriteDish = true;
            })));
            _subs.Add(bus.Subscribe<WalkDone>(e => Count(d =>
            {
                d.Walks++;
                if (!d.Places.Contains(e.Place)) d.Places.Add(e.Place);
            })));
            _subs.Add(bus.Subscribe<TrickDone>(e =>
            {
                if (e.Performed) Count(d => d.Tricks++);
            }));
            _subs.Add(bus.Subscribe<TrickLearned>(e => Count(d =>
            {
                if (!d.Learned.Contains((int)e.Kind)) d.Learned.Add((int)e.Kind);
            })));
            _subs.Add(bus.Subscribe<WishFulfilled>(e => Count(d => d.Wishes++)));
            _subs.Add(bus.Subscribe<BondGiftOpened>(e => Count(d => d.Gifts++)));
            _subs.Add(bus.Subscribe<PetGreeted>(e => Count(d => d.Greeted = true)));
            _subs.Add(bus.Subscribe<TreasureDug>(e => Count(d => d.Treasures++)));
            _subs.Add(bus.Subscribe<BondLevelUp>(e => Count(d => d.LevelUp = Math.Max(d.LevelUp, e.Level))));
            _subs.Add(bus.Subscribe<PetBirthday>(e => Count(d => d.Birthday = e.Days)));
            _subs.Add(bus.Subscribe<MemoryAdded>(e =>
            {
                if (e.Entry.Kind == MemoryKind.NewFriend && !string.IsNullOrEmpty(e.Entry.Extra))
                    Count(d =>
                    {
                        if (!d.Friends.Contains(e.Entry.Extra)) d.Friends.Add(e.Entry.Extra);
                    });
                if (e.Entry.Kind == MemoryKind.NewLandmark && !string.IsNullOrEmpty(e.Entry.Extra))
                    Count(d =>
                    {
                        string extra = e.Entry.Extra;
                        int at = extra.IndexOf(" ở ", StringComparison.Ordinal);   // "Cối xay gió ở Đồi Cỏ Gió" -> "Cối xay gió"
                        string name = at > 0 ? extra.Substring(0, at) : extra;
                        if (!d.Landmarks.Contains(name)) d.Landmarks.Add(name);
                    });
            }));
            _subs.Add(bus.Subscribe<WeatherChanged>(e => Count(d =>
            {
                if (e.Now.Raining) d.Rain = true;
                if (e.Now.Rainbow) d.Rainbow = true;
            }, false)));
            _subs.Add(bus.Subscribe<BattleEnded>(e =>
            {
                if (e.Won && e.Mode != 0) Count(d => d.Wins++);
            }));
        }

        /// <summary>Thời tiết của 1 ngày ("yyyy-MM-dd" → "Mưa phùn"...), App gắn WeatherService. null = không ghi trời.</summary>
        public Func<string, string> WeatherOf { get; set; }

        /// <summary>Phase 22: cảm xúc bé tự ghi trong 1 ngày (App nối InstinctService.FeelingsOf). null = trang chỉ kể việc.</summary>
        public Func<string, List<string>> FeelingsOf { get; set; }

        private BondData Bond => _pets.Bond;

        private string DayKey(DateTime utc) => _toLocal(utc).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        public string Today => DayKey(_time.UtcNow);

        /// <summary>Các trang đã viết, cũ trước mới sau.</summary>
        public IReadOnlyList<DiaryEntry> Entries
        {
            get
            {
                EnsureToday();
                BondData b = Bond;
                return b?.Diary != null ? (IReadOnlyList<DiaryEntry>)b.Diary : Array.Empty<DiaryEntry>();
            }
        }

        public DiaryEntry Latest
        {
            get
            {
                IReadOnlyList<DiaryEntry> e = Entries;
                return e.Count > 0 ? e[e.Count - 1] : null;
            }
        }

        /// <summary>Có trang mới bạn chưa đọc không (vào vườn thì mở thẻ "Nhật ký hôm qua").</summary>
        public bool HasUnread
        {
            get
            {
                DiaryEntry last = Latest;
                return last != null && Bond.DiaryReadDay != last.Day;
            }
        }

        public void MarkRead()
        {
            DiaryEntry last = Latest;
            if (last == null || Bond.DiaryReadDay == last.Day) return;
            Bond.DiaryReadDay = last.Day;
            _pets.Save();
        }

        /// <summary>Tiêu đề ngày của 1 trang: "Thứ năm 26/11".</summary>
        public static string DayTitle(string day)
        {
            if (!DateTime.TryParseExact(day, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime d)) return day;
            string[] names = { "Chủ nhật", "Thứ hai", "Thứ ba", "Thứ tư", "Thứ năm", "Thứ sáu", "Thứ bảy" };
            return names[(int)d.DayOfWeek] + " " + d.ToString("dd/MM", CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// Bé viết 1 trang cho ngày `d` (giọng của bé, gọi tên mình). Không làm gì cùng nhau thì là trang "bé chờ bạn".
        /// </summary>
        public static string Compose(DiaryDay d, string name, Personality personality, string weather, List<string> feelings = null)
        {
            string n = string.IsNullOrEmpty(name) ? "Bé" : name;
            var s = new StringBuilder();
            if (!string.IsNullOrEmpty(weather))
            {
                string w = weather.ToLowerInvariant();
                s.Append(w.StartsWith("mưa", StringComparison.Ordinal) ? "Hôm nay " + w + "." : "Trời " + w + ".");
                if (d.Rainbow) s.Append(" Sau mưa có cầu vồng đẹp lắm!");
                s.Append(' ');
            }
            if (d.Birthday > 0) s.Append("Hôm nay ").Append(n).Append(" tròn ").Append(MemoryLog.AgeText(d.Birthday)).Append("! ");
            bool any = d.Feeds + d.Baths + d.Cuddles + d.Sleeps + d.Plays + d.Fruits + d.Dishes + d.Walks + d.Tricks + d.Wishes + d.Gifts +
                       d.Treasures + d.Wins + d.Learned.Count > 0 || d.Greeted || d.LevelUp > 0;
            if (!any)
            {
                AppendFeelings(s, feelings);
                s.Append("Hôm nay bạn bận nên chỉ ghé một chút. ").Append(n).Append(" vẫn chờ bạn chơi cùng...");
                return s.ToString().Trim();
            }
            if (d.Greeted) s.Append("Bạn vừa tới là ").Append(n).Append(" chạy ra chào liền. ");
            if (d.Feeds > 0)
            {
                s.Append("Bạn cho ").Append(n).Append(" ăn ").Append(d.Feeds).Append(" bữa");
                if (d.FavoriteDish) s.Append(", có cả ").Append(d.Dish ?? "món").Append(" — món ").Append(n).Append(" mê nhất!");
                else if (d.FavoriteFruit) s.Append(", có cả loại quả ").Append(n).Append(" mê nhất!");
                else if (d.Dishes > 0) s.Append(", còn nấu ").Append(d.Dish ?? "món ngon").Append(" cho ").Append(n).Append(" nữa.");
                else s.Append('.');
                s.Append(' ');
            }
            var care = new List<string>();
            if (d.Baths > 0) care.Add("được tắm thơm tho");
            if (d.Cuddles >= 3) care.Add("được vuốt ve thật nhiều");
            else if (d.Cuddles > 0) care.Add("được bạn vuốt ve");
            if (d.Sleeps > 0) care.Add("được bạn ru ngủ");
            if (care.Count > 0) s.Append(n).Append(' ').Append(Join(care)).Append(". ");
            if (d.Plays > 0) s.Append("Hai bạn chơi đùa vui ơi là vui. ");
            if (d.Walks > 0)
            {
                var places = new List<string>();
                foreach (int p in d.Places) places.Add(WalkPlaces.Def(p).Name);
                s.Append("Hai bạn đi dạo ").Append(places.Count > 0 ? "ở " + Join(places) : "");
                if (d.Friends.Count > 0) s.Append(", ").Append(n).Append(" kết bạn với ").Append(Join(d.Friends));
                if (d.Landmarks.Count > 0) s.Append(", tìm thấy ").Append(Join(d.Landmarks));
                s.Append(". ");
            }
            if (d.Learned.Count > 0)
            {
                var tricks = new List<string>();
                foreach (int t in d.Learned) tricks.Add(TrickBook.Name((TrickKind)t));
                s.Append(n).Append(" học được trò ").Append(Join(tricks)).Append("! ");
            }
            else if (d.Tricks > 0) s.Append(n).Append(" làm trò cho bạn xem. ");
            if (d.Wishes > 0)
                s.Append("Bạn hiểu ý ").Append(n).Append(' ').Append(d.Wishes).Append(" lần")
                 .Append(d.Wishes >= 3 ? ", như đọc được suy nghĩ của " + n + " vậy! " : ". ");
            if (d.Gifts > 0) s.Append(n).Append(" tặng bạn một món quà nhỏ. ");
            if (d.Treasures > 0) s.Append(n).Append(" đào được kho báu. ");
            if (d.LevelUp > 0) s.Append("Hai bạn đã thành ").Append(BondRules.Title(d.LevelUp)).Append("! ");
            if (d.Wins > 0) s.Append(n).Append(" còn thắng ").Append(d.Wins == 1 ? "một trận" : d.Wins + " trận").Append(" nữa! ");
            AppendFeelings(s, feelings);   // Phase 22: bé kể mình thấy thế nào (lớp phản ứng ghi trong ngày)
            int i = (int)personality;
            s.Append(Endings[i >= 0 && i < Endings.Length ? i : 0].Replace("{n}", n));
            return s.ToString().Trim();
        }

        /// <summary>Cảm xúc bé tự ghi trong ngày ("Bị tắm... mình sợ nước muốn khóc luôn"): mỗi điều 1 câu, tối đa 4 điều.</summary>
        private static void AppendFeelings(StringBuilder s, List<string> feelings)
        {
            if (feelings == null) return;
            int n = 0;
            foreach (string f in feelings)
            {
                if (string.IsNullOrWhiteSpace(f) || n >= 4) continue;
                string t = f.Trim();
                t = char.ToUpperInvariant(t[0]) + t.Substring(1);
                char last = t[t.Length - 1];
                if (last != '.' && last != '!' && last != '?' && last != '…') t += ".";
                s.Append(t).Append(' ');
                n++;
            }
        }

        /// <summary>Trang cho những ngày bạn vắng mặt.</summary>
        public static string ComposeMissed(int days, string name)
        {
            string n = string.IsNullOrEmpty(name) ? "Bé" : name;
            return (days >= 3 ? "Mấy hôm nay" : "Hôm qua") + " bạn không ghé. " + n + " ngồi chờ ở cổng vườn mãi... Bạn về nhanh nha.";
        }

        /// <summary>
        /// Bộ não LLM viết lại trang của ngày `day` bằng lời của bé (Phase 14: bé "ngẫm lại" cuối ngày). Trả false nếu không có trang đó.
        /// </summary>
        public bool Rewrite(string day, string text)
        {
            BondData b = Bond;
            if (b?.Diary == null || string.IsNullOrWhiteSpace(text)) return false;
            for (int i = b.Diary.Count - 1; i >= 0; i--)
            {
                if (b.Diary[i] == null || b.Diary[i].Day != day) continue;
                b.Diary[i].Text = text;
                _pets.Save();
                return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ bảng DEV

        /// <summary>Bảng DEV: coi như hôm nay đã hết — bé viết trang cho hôm nay ngay (để xem thẻ nhật ký).</summary>
        public DiaryEntry WriteNowForDebug()
        {
            BondData b = Bond;
            if (b == null) return null;
            EnsureToday();
            DiaryEntry e = Write(b, b.DiaryToday);
            b.DiaryToday = new DiaryDay { Day = Today };
            _pets.Save();
            _bus.Publish(new DiaryWritten(e));
            return e;
        }

        public void Dispose()
        {
            foreach (IDisposable s in _subs) s.Dispose();
            _subs.Clear();
        }

        // ------------------------------------------------------------------

        private void OnCare(CareDone e)
        {
            if (e.Result != CareResult.Ok) return;
            switch (e.Kind)
            {
                case CareKind.Feed: Count(d => d.Feeds++); break;
                case CareKind.Bathe: Count(d => d.Baths++); break;
                case CareKind.Sleep: Count(d => d.Sleeps++); break;
                case CareKind.Pet:   // vuốt liên tục: 1 lần mỗi 4 giây
                    DateTime now = _time.UtcNow;
                    if ((now - _lastCuddleUtc).TotalSeconds < 4.0) return;
                    _lastCuddleUtc = now;
                    Count(d => d.Cuddles++);
                    break;
            }
        }

        private void Count(Action<DiaryDay> change, bool save = true)
        {
            BondData b = Bond;
            if (b == null) return;
            EnsureToday();
            change(b.DiaryToday);
            if (save) _pets.Save();
        }

        /// <summary>Sang ngày mới: viết trang cho ngày cũ (+ trang "bé chờ bạn" nếu vắng nhiều ngày), mở trang đếm hôm nay.</summary>
        private void EnsureToday()
        {
            BondData b = Bond;
            if (b == null) return;
            string today = Today;
            if (b.DiaryToday == null)
            {
                b.DiaryToday = new DiaryDay { Day = today };
                return;
            }
            if (b.DiaryToday.Day == today) return;
            DiaryEntry written = Write(b, b.DiaryToday);
            int gap = DaysBetween(b.DiaryToday.Day, today);
            if (gap >= 2)   // vắng trọn ít nhất 1 ngày
            {
                written = new DiaryEntry { Day = DayKey(_time.UtcNow.AddDays(-1)), Text = ComposeMissed(gap - 1, _pets.Current?.Name) };
                Add(b, written);
            }
            b.DiaryToday = new DiaryDay { Day = today };
            _pets.Save();
            _log?.Info("[PawAI] Nhật ký " + written.Day + ": " + written.Text);
            _bus.Publish(new DiaryWritten(written));
        }

        private DiaryEntry Write(BondData b, DiaryDay d)
        {
            PetData p = _pets.Current;
            var e = new DiaryEntry
            {
                Day = d.Day,
                Text = Compose(d, p?.Name, p?.Hidden?.Personality ?? Personality.Calm, WeatherOf?.Invoke(d.Day), FeelingsOf?.Invoke(d.Day)),
            };
            Add(b, e);
            return e;
        }

        private static void Add(BondData b, DiaryEntry e)
        {
            if (b.Diary == null) b.Diary = new List<DiaryEntry>();
            b.Diary.RemoveAll(x => x.Day == e.Day);   // 1 ngày 1 trang
            b.Diary.Add(e);
            while (b.Diary.Count > MaxPages) b.Diary.RemoveAt(0);
        }

        private static string Join(List<string> parts)
        {
            if (parts.Count == 0) return "";
            if (parts.Count == 1) return parts[0];
            return string.Join(", ", parts.GetRange(0, parts.Count - 1)) + " và " + parts[parts.Count - 1];
        }

        private static int DaysBetween(string from, string to)
        {
            if (!DateTime.TryParseExact(from, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime a)) return 1;
            if (!DateTime.TryParseExact(to, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime b)) return 1;
            return (int)Math.Round((b - a).TotalDays);
        }
    }
}
