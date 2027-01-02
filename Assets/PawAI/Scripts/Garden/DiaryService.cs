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
    /// quả / món khoái, đi dạo + bạn mới, trò mới, hiểu ý bé, quà, kho báu, lên cấp tình thân, sinh nhật, trời mưa / cầu vồng, chủ
    /// nói chuyện, đi săn). Mốc 6: sang ngày bé có 1 trang tranh vẽ những việc đó; chữ trên trang chỉ do bộ não LLM viết bằng giọng
    /// của bé (ngẫm lại cuối ngày). Vắng mấy ngày thì có trang tranh "bé ngồi chờ bạn".
    /// Giữ 30 trang gần nhất. Ngày tính theo giờ trên máy.
    /// </summary>
    public sealed class DiaryService : IDisposable
    {
        public const int MaxPages = 30;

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
                if (!d.Places.Contains(e.Route)) d.Places.Add(e.Route);
                if (e.Keepsake >= 0 && !d.Keepsakes.Contains(e.Keepsake)) d.Keepsakes.Add(e.Keepsake);
                if (d.Moments == null) d.Moments = new List<int>();
                if (e.MomentList != null)
                    foreach (int m in e.MomentList)
                        if (!d.Moments.Contains(m) && d.Moments.Count < 6) d.Moments.Add(m);
                if (e.Braved > 0 && e.Startles == 0) d.Braved = true;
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
                if ((e.Entry.Kind == MemoryKind.WalkMoment || e.Entry.Kind == MemoryKind.NewLandmark) && !string.IsNullOrEmpty(e.Entry.Extra))
                    Count(d =>
                    {
                        string what = e.Entry.Kind == MemoryKind.NewLandmark ? "tìm ra " + e.Entry.Extra : e.Entry.Extra;   // "tìm ra Miếu mèo đá" / "ngắm sao băng"
                        if (!d.Landmarks.Contains(what)) d.Landmarks.Add(what);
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
            _subs.Add(bus.Subscribe<OwnerTalked>(e => Count(d => d.Talks++)));   // mốc 6: chủ nói chuyện với bé
            _subs.Add(bus.Subscribe<HuntFinished>(e => Count(d => d.Hunts++)));   // thắng đã đếm ở BattleEnded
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
        /// Mốc 6: bé chưa biết viết (chưa có bộ não LLM) thì trang nhật ký là tranh vẽ: mỗi việc trong ngày 1 hình (vẽ tối đa 3 lần),
        /// trời, bạn mới, chủ nói chuyện, đi săn. Không có chữ do code viết sẵn.
        /// </summary>
        public static List<DiaryStamp> Stamps(DiaryDay d, string weather)
        {
            var list = new List<DiaryStamp>();
            void Add(DiaryMark m, int n)
            {
                if (n > 0) list.Add(new DiaryStamp { Mark = (int)m, Count = Math.Min(3, n) });
            }
            string w = (weather ?? "").ToLowerInvariant();
            Add(DiaryMark.Rain, d.Rain || w.StartsWith("mưa", StringComparison.Ordinal) ? 1 : 0);
            Add(DiaryMark.Sun, !d.Rain && w.Contains("nắng") ? 1 : 0);
            Add(DiaryMark.Rainbow, d.Rainbow ? 1 : 0);
            Add(DiaryMark.Birthday, d.Birthday > 0 ? 1 : 0);
            Add(DiaryMark.Waited, Together(d) ? 0 : 1);   // bạn bận: bé vẽ cái đồng hồ, ngồi chờ
            Add(DiaryMark.Greeted, d.Greeted ? 1 : 0);
            Add(DiaryMark.Fed, d.Feeds);
            Add(DiaryMark.Fruit, d.Fruits);
            Add(DiaryMark.Dish, d.Dishes);
            Add(DiaryMark.Bath, d.Baths);
            Add(DiaryMark.Cuddle, d.Cuddles);
            Add(DiaryMark.Sleep, d.Sleeps);
            Add(DiaryMark.Play, d.Plays);
            Add(DiaryMark.Talk, d.Talks);
            Add(DiaryMark.Walk, d.Walks);
            Add(DiaryMark.Friend, d.Friends.Count);
            Add(DiaryMark.Trick, d.Tricks);
            Add(DiaryMark.Learned, d.Learned.Count);
            Add(DiaryMark.Wish, d.Wishes);
            Add(DiaryMark.Gift, d.Gifts);
            Add(DiaryMark.Treasure, d.Treasures);
            Add(DiaryMark.Hunt, d.Hunts);
            Add(DiaryMark.Win, d.Wins);
            Add(DiaryMark.LevelUp, d.LevelUp > 0 ? 1 : 0);
            return list;
        }

        /// <summary>Hôm đó hai bạn có làm gì cùng nhau không.</summary>
        public static bool Together(DiaryDay d) =>
            d.Feeds + d.Baths + d.Cuddles + d.Sleeps + d.Plays + d.Fruits + d.Dishes + d.Walks + d.Tricks + d.Wishes + d.Gifts + d.Treasures + d.Wins +
            d.Talks + d.Hunts + d.Learned.Count > 0 || d.Greeted || d.LevelUp > 0;

        /// <summary>
        /// Mốc 6: việc trong ngày kể thẳng, chỉ để bộ não LLM viết thành trang nhật ký bằng giọng của bé (người chơi không thấy dòng này).
        /// </summary>
        public static string Facts(DiaryDay d, string weather, List<string> feelings = null)
        {
            var f = new List<string>();
            if (!string.IsNullOrEmpty(weather)) f.Add("trời " + weather.ToLowerInvariant());
            if (d.Rainbow) f.Add("có cầu vồng");
            if (d.Birthday > 0) f.Add("sinh nhật " + MemoryLog.AgeText(d.Birthday));
            if (!Together(d)) f.Add("bạn bận, không chơi cùng bé");
            if (!string.IsNullOrEmpty(d.Alone)) f.Add("lúc bạn vắng bé tự " + d.Alone);
            if (d.Greeted) f.Add("bé ra đón bạn");
            if (d.Feeds > 0) f.Add("được ăn " + d.Feeds + " bữa" + (d.FavoriteDish ? " (có món khoái " + (d.Dish ?? "") + ")" : d.FavoriteFruit ? " (có quả khoái)" : ""));
            if (d.Dishes > 0 && !d.FavoriteDish) f.Add("bạn nấu " + (d.Dish ?? "món ngon"));
            if (d.Baths > 0) f.Add("được tắm");
            if (d.Cuddles > 0) f.Add("được vuốt ve " + d.Cuddles + " lần");
            if (d.Sleeps > 0) f.Add("được ru ngủ");
            if (d.Plays > 0) f.Add("chơi đồ chơi " + d.Plays + " lần");
            if (d.Talks > 0) f.Add("bạn nói chuyện với bé " + d.Talks + " câu");
            if (d.Walks > 0)
            {
                var places = new List<string>();
                foreach (int p in d.Places) places.Add(WalkCatalog.RouteName(p));
                f.Add("đi dạo" + (places.Count > 0 ? " ở " + Join(places) : ""));
                var seen = new List<string>();
                if (d.Moments != null)
                    foreach (int m in d.Moments)
                    {
                        string n = WalkCatalog.MomentName(m);
                        if (!d.Landmarks.Contains(n) && seen.Count < 3) seen.Add(n);
                    }
                if (seen.Count > 0) f.Add("trên đường " + Join(seen));
                if (d.Braved) f.Add("không còn giật mình vì tiếng ếch, tiếng vịt nữa");
            }
            if (d.Friends.Count > 0) f.Add("kết bạn với " + Join(d.Friends));
            if (d.Landmarks.Count > 0) f.Add("lần đầu " + Join(d.Landmarks));
            if (d.Keepsakes.Count > 0)
            {
                var keeps = new List<string>();
                foreach (int k in d.Keepsakes) keeps.Add(WalkCatalog.KeepsakeName(k) ?? "kỷ vật");
                f.Add("mang về " + Join(keeps));
            }
            if (d.Learned.Count > 0)
            {
                var tricks = new List<string>();
                foreach (int t in d.Learned) tricks.Add(TrickBook.Name((TrickKind)t));
                f.Add("học được trò " + Join(tricks));
            }
            else if (d.Tricks > 0) f.Add("làm trò cho bạn xem");
            if (d.Wishes > 0) f.Add("bạn hiểu ý bé " + d.Wishes + " lần");
            if (d.Gifts > 0) f.Add("bé tặng bạn quà");
            if (d.Treasures > 0) f.Add("đào được kho báu");
            if (d.Hunts > 0) f.Add("đi săn " + d.Hunts + " trận");
            if (d.Wins > 0) f.Add("thắng " + d.Wins + " trận");
            if (d.LevelUp > 0) f.Add("hai bạn thành " + BondRules.Title(d.LevelUp));
            string facts = string.Join("; ", f) + ".";
            if (feelings != null)
            {
                var felt = new List<string>();
                foreach (string x in feelings)
                    if (!string.IsNullOrWhiteSpace(x) && felt.Count < 4) felt.Add(x.Trim().TrimEnd('.', '!', '…'));
                if (felt.Count > 0) facts += " Bé thấy: " + string.Join("; ", felt) + ".";
            }
            return facts;
        }

        /// <summary>Ngày đó bé thấy thế nào (mặt bé vẽ ở góc trang): không chơi cùng thì buồn, nhiều việc vui thì vui.</summary>
        public static VoiceMood MoodOf(DiaryDay d)
        {
            if (!Together(d)) return VoiceMood.Sad;
            int fun = d.Plays + d.Walks + d.Wishes + d.Gifts + d.Treasures + d.Wins + d.Learned.Count + (d.Birthday > 0 ? 2 : 0) + (d.LevelUp > 0 ? 2 : 0);
            int care = d.Feeds + d.Baths + d.Cuddles + d.Sleeps;
            return fun >= 3 ? VoiceMood.Happy : care + fun >= 3 ? VoiceMood.Content : VoiceMood.Hello;
        }

        /// <summary>Trang cho những ngày bạn vắng mặt: tranh bé ngồi chờ (mỗi ngày vắng 1 cái đồng hồ, tối đa 3).</summary>
        public static DiaryEntry Missed(string day, int days, AwayLog away = null) => new DiaryEntry
        {
            Day = day,
            Stamps = new List<DiaryStamp> { new DiaryStamp { Mark = (int)DiaryMark.Waited, Count = Math.Max(1, Math.Min(3, days)) } },
            Facts = "bạn vắng " + days + " ngày; " + (away != null && away.Hours >= 20 && AwayStory.Did(away, 3).Count > 0
                        ? "bé tự " + AwayStory.Join(AwayStory.Did(away, 3)) + ", vẫn nhớ bạn." : "bé ngồi chờ bạn ở cổng vườn."),
            Mood = (int)VoiceMood.Sad,
        };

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

        /// <summary>Bạn vừa quay lại sau khi vắng từ 2 giờ: trang hôm nay ghi bé đã tự làm gì.</summary>
        public void CameBack(AwayLog log)
        {
            if (log == null || log.Hours < 2) return;
            string did = AwayStory.Join(AwayStory.Did(log, 3));
            if (did.Length > 0) Count(d => d.Alone = did);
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
                written = Missed(DayKey(_time.UtcNow.AddDays(-1)), gap - 1, _pets.Current?.Away);
                Add(b, written);
            }
            b.DiaryToday = new DiaryDay { Day = today };
            _pets.Save();
            _log?.Info("[PawAI] Nhật ký " + written.Day + ": " + written.Facts);
            _bus.Publish(new DiaryWritten(written));
        }

        private DiaryEntry Write(BondData b, DiaryDay d)
        {
            string weather = WeatherOf?.Invoke(d.Day);
            var e = new DiaryEntry   // chữ để bộ não LLM viết (BrainService ngẫm lại cuối ngày); chưa có thì là trang tranh vẽ
            {
                Day = d.Day,
                Stamps = Stamps(d, weather),
                Facts = Facts(d, weather, FeelingsOf?.Invoke(d.Day)),
                Mood = (int)MoodOf(d),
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
