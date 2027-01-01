using System;
using System.Collections.Generic;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Pet;

namespace PawAI.Economy
{
    /// <summary>
    /// Battle pass (GDD G92, C# thuần). Dat 26/12: "Làm phần battle pass (có free và vip)... Battle pass có nhiệm vụ kiếm điểm".
    ///  * Mùa đánh số 1, 2, 3..., mỗi mùa 5 tuần, đổi lúc 6 giờ sáng thứ Hai (GMT+7), không theo tháng (PassConfig.SeasonOf). 30 mốc, mỗi mốc 100 điểm.
    ///  * Điểm chỉ từ nhiệm vụ: 3 nhiệm vụ ngày + thưởng xong cả 3, 5 nhiệm vụ tuần (đổi 6 giờ sáng thứ Hai). Xong là tự cộng.
    ///  * VIP mua bằng Ngọc cho đúng 1 mùa, không tự gia hạn; mua muộn vẫn nhận được quà các mốc đã qua.
    ///  * Hết mùa: quà đã đạt mà chưa nhận tự vào túi, có thư kể rõ. Bé mất không ảnh hưởng gì.
    /// </summary>
    public sealed class PassService : IDisposable
    {
        private readonly PetService _pets;
        private readonly GameCalendar _calendar;
        private readonly ITimeProvider _time;
        private readonly EventBus _bus;
        private readonly ICoinWallet _coins;
        private readonly ShopService _shop;
        private readonly IGemWallet _gems;
        private readonly NoticeService _notices;
        private readonly ILog _log;
        private readonly List<IDisposable> _subs = new List<IDisposable>();
        private DateTime _lastCuddleUtc = DateTime.MinValue;
        private bool _rolling;

        /// <summary>Việc này hôm nay làm được không (chưa có đồ chơi, không có luống rau, tính năng đang gác...). null = được hết.</summary>
        public Func<QuestKind, bool> CanDo { get; set; }

        public PassService(PetService pets, GameCalendar calendar, ITimeProvider time, EventBus bus, ICoinWallet coins, ShopService shop, IGemWallet gems,
                           NoticeService notices, ILog log = null)
        {
            _pets = pets ?? throw new ArgumentNullException(nameof(pets));
            _calendar = calendar ?? throw new ArgumentNullException(nameof(calendar));
            _time = time ?? throw new ArgumentNullException(nameof(time));
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
            _coins = coins;
            _shop = shop;
            _gems = gems;
            _notices = notices;
            _log = log ?? NullLog.Instance;
            _subs.Add(bus.Subscribe<CareDone>(OnCare));
            _subs.Add(bus.Subscribe<WishFulfilled>(e => Count(QuestKind.Wish, 1)));
            _subs.Add(bus.Subscribe<OwnerTalked>(e => Count(QuestKind.Talk, 1)));
            _subs.Add(bus.Subscribe<PlayDone>(e =>
            {
                if (e.Kind == PlayKind.Fetch || e.Kind == PlayKind.Pounce || e.Kind == PlayKind.BubblePop) Count(QuestKind.Play, 1);   // bé tự chơi một mình thì không tính
            }));
            _subs.Add(bus.Subscribe<MonstersHunted>(e => Count(QuestKind.Hunt, e.Count)));
            _subs.Add(bus.Subscribe<BattleEnded>(e =>
            {
                if ((e.Mode == 1 || e.Mode == 2) && !e.Left) Count(QuestKind.Fight, 1);   // thua vẫn tính, tự bỏ cuộc thì không
            }));
            _subs.Add(bus.Subscribe<WalkDone>(e =>
            {
                if (e.Minutes >= WalkMinutes) Count(QuestKind.Walk, 1);
            }));
            _subs.Add(bus.Subscribe<TreasureDug>(e => Count(QuestKind.Dig, 1)));
            _subs.Add(bus.Subscribe<PhotoKept>(e => Count(QuestKind.Photo, 1)));
            _subs.Add(bus.Subscribe<CropWatered>(e => Count(QuestKind.Water, 1)));
        }

        /// <summary>Chuyến dạo ngắn hơn thì không tính.</summary>
        public const float WalkMinutes = 2f;

        private const float CuddleGapSeconds = 4f;

        // ------------------------------------------------------------------ đang ở đâu

        /// <summary>Mùa đang chạy. null khi chưa nạp game.</summary>
        public PassSeason Season
        {
            get
            {
                Refresh();
                return Now();
            }
        }

        public int Points => Season?.Points ?? 0;
        public int Level => PassConfig.LevelOf(Points);
        public bool Vip => Season?.Vip ?? false;

        /// <summary>Số mùa đang chạy (1, 2, 3...).</summary>
        public int Number => PassConfig.SeasonOf(_calendar.Today) + (_pets.Pass?.DebugSeasons ?? 0);

        public string SeasonName => Name(Number);

        public static string Name(int id) => "Battle pass mùa " + id;

        private int EndDay => PassConfig.SeasonEnd(PassConfig.SeasonOf(_calendar.Today));

        /// <summary>Số ngày game còn lại của mùa, tính cả hôm nay.</summary>
        public int DaysLeft => EndDay - _calendar.Today;

        /// <summary>Lúc mùa kết thúc (UTC).</summary>
        public DateTime EndsUtc => GameDay.StartUtc(EndDay);

        public TimeSpan UntilDaily => _calendar.UntilReset;
        public TimeSpan UntilWeekly => GameDay.StartUtc(GameDay.WeekStart(_calendar.Today) + 7) - _time.UtcNow;

        public IReadOnlyList<PassMission> Daily
        {
            get
            {
                Refresh();
                return _pets.Pass != null ? (IReadOnlyList<PassMission>)_pets.Pass.Daily : Array.Empty<PassMission>();
            }
        }

        public IReadOnlyList<PassMission> Weekly
        {
            get
            {
                Refresh();
                return _pets.Pass != null ? (IReadOnlyList<PassMission>)_pets.Pass.Weekly : Array.Empty<PassMission>();
            }
        }

        public bool AllDailyDone => Daily.Count > 0 && _pets.Pass.AllDone;

        // ------------------------------------------------------------------ nhận quà

        public bool Claimed(int level, bool vip)
        {
            PassSeason s = Season;
            return s != null && (vip ? s.Paid : s.Free).Contains(level);
        }

        public bool CanClaim(int level, bool vip) => CanClaim(Season, level, vip);

        private static bool CanClaim(PassSeason s, int level, bool vip) =>
            s != null && level >= 1 && level <= PassConfig.LevelOf(s.Points) && (!vip || s.Vip) && PassConfig.Reward(level, vip).Any && !(vip ? s.Paid : s.Free).Contains(level);

        /// <summary>Số phần quà đang chờ bấm nhận.</summary>
        public int Waiting
        {
            get
            {
                PassSeason s = Season;
                int n = 0;
                for (int i = 1; i <= PassConfig.Levels; i++)
                {
                    if (CanClaim(s, i, false)) n++;
                    if (CanClaim(s, i, true)) n++;
                }
                return n;
            }
        }

        /// <summary>Nhận 1 phần quà. false = chưa tới mốc / chưa có VIP / đã nhận.</summary>
        public bool Claim(int level, bool vip, out PassReward reward)
        {
            reward = default;
            PassSeason s = Season;
            if (!CanClaim(s, level, vip)) return false;
            reward = PassConfig.Reward(level, vip);
            _pets.SaveTogether(() => Give(s, level, vip));
            _bus.Publish(new PassChanged());
            return true;
        }

        /// <summary>Nhận hết quà đang chờ, đã gộp theo món.</summary>
        public List<PassReward> ClaimAll()
        {
            List<PassReward> got = null;
            _pets.SaveTogether(() => got = Collect(Season));
            if (got.Count > 0) _bus.Publish(new PassChanged());
            return got;
        }

        private List<PassReward> Collect(PassSeason s)
        {
            var got = new List<PassReward>();
            for (int i = 1; i <= PassConfig.Levels; i++)
                for (int v = 0; v < 2; v++)
                {
                    if (!CanClaim(s, i, v == 1)) continue;
                    Give(s, i, v == 1);
                    Merge(got, PassConfig.Reward(i, v == 1));
                }
            return got;
        }

        private static void Merge(List<PassReward> list, PassReward r)
        {
            int k = list.FindIndex(x => x.IsCoin ? r.IsCoin : !r.IsCoin && x.Good == r.Good);
            if (k < 0) list.Add(r);
            else list[k] = r.IsCoin ? PassReward.Coin(list[k].Coins + r.Coins) : PassReward.Of(r.Good, list[k].Count + r.Count);
        }

        public static string TextOf(IReadOnlyList<PassReward> list)
        {
            var parts = new List<string>();
            foreach (PassReward r in list) parts.Add(r.Text);
            return string.Join(", ", parts);
        }

        private void Give(PassSeason s, int level, bool vip)
        {
            (vip ? s.Paid : s.Free).Add(level);
            PassReward r = PassConfig.Reward(level, vip);
            if (r.IsCoin) _coins?.Add(r.Coins, "battle pass mốc " + level);
            else _shop?.Deliver(r.Good, r.Count);
        }

        // ------------------------------------------------------------------ VIP

        /// <summary>Mua VIP cho mùa này bằng Ngọc. false = đã có, thiếu Ngọc, hoặc chưa lưu được (không trừ gì).</summary>
        public bool BuyVip()
        {
            PassSeason s = Season;
            if (s == null || s.Vip || _gems == null) return false;
            if (!_gems.TrySpend(PassConfig.VipGems, "VIP " + Name(s.Id), () => { s.Vip = true; _pets.Book.Gem(TradeBook.GemVip(s.Id)); },
                                () => { s.Vip = false; _pets.Book.Gem(TradeBook.GemVip(s.Id), -1); })) return false;
            _log.Info("[PawAI] Mua VIP " + Name(s.Id));
            _notices?.Post("vip" + s.Id, "Đã mở VIP " + Name(s.Id).ToLowerInvariant(),
                           "Đã dùng " + PassConfig.VipGems + " Ngọc. VIP có tới 6 giờ sáng " + EndText() + " rồi tự hết, không tự gia hạn, không trừ thêm gì.\nQuà VIP của những mốc bạn đã qua nhận được ngay.");
            _bus.Publish(new PassChanged());
            return true;
        }

        /// <summary>Ngày mùa kết thúc: "25/1".</summary>
        public string EndText()
        {
            DateTime d = GameDay.Date(EndDay);
            return d.Day + "/" + d.Month;
        }

        // ------------------------------------------------------------------ nhiệm vụ

        private void OnCare(CareDone e)
        {
            if (e.Result != CareResult.Ok) return;
            switch (e.Kind)
            {
                case CareKind.Feed: Count(QuestKind.Feed, 1); break;
                case CareKind.Bathe: Count(QuestKind.Bathe, 1); break;
                case CareKind.Workout: Count(QuestKind.Workout, 1); break;
                case CareKind.Pet:
                    DateTime now = _time.UtcNow;
                    if (now >= _lastCuddleUtc && (now - _lastCuddleUtc).TotalSeconds < CuddleGapSeconds) return;   // vuốt dồn dập chỉ tính 1
                    _lastCuddleUtc = now;
                    Count(QuestKind.Cuddle, 1);
                    break;
            }
        }

        private void Count(QuestKind kind, int n)
        {
            if (!Features.BattlePass || n <= 0) return;
            Refresh();
            PassData d = _pets.Pass;
            if (d == null || !d.Daily.Exists(m => m.Kind == kind && !m.Done) && !d.Weekly.Exists(m => m.Kind == kind && !m.Done)) return;
            var won = new List<PassPointsWon>();
            bool changed = false, daily = false;
            _pets.SaveTogether(() =>
            {
                foreach (PassMission m in d.Daily)
                    if (Step(m, kind, n, ref changed, won)) daily = true;
                if (daily && !d.AllDone && d.Daily.TrueForAll(m => m.Done))
                {
                    d.AllDone = true;
                    won.Add(AddPoints("Xong cả " + d.Daily.Count + " nhiệm vụ hôm nay", PassConfig.AllDonePoints));
                }
                foreach (PassMission m in d.Weekly) Step(m, kind, n, ref changed, won);
            });
            if (!changed) return;
            _bus.Publish(new PassChanged());
            foreach (PassPointsWon w in won) _bus.Publish(w);
            if (daily) _bus.Publish(new QuestCompleted(kind));
        }

        private bool Step(PassMission m, QuestKind kind, int n, ref bool changed, List<PassPointsWon> won)
        {
            if (m.Kind != kind || m.Done) return false;
            m.Progress = Math.Min(m.Target, m.Progress + n);
            changed = true;
            if (!m.Done) return false;
            won.Add(AddPoints(PassConfig.MissionText(m.Kind, m.Target), m.Points));
            return true;
        }

        private PassPointsWon AddPoints(string what, int points)
        {
            PassSeason s = Now();
            int before = PassConfig.LevelOf(s.Points);
            s.Points = Math.Min(PassConfig.Levels * PassConfig.PointsPerLevel, s.Points + points);
            int level = PassConfig.LevelOf(s.Points);
            _log.Info("[PawAI] Battle pass +" + points + " (" + what + ") · " + s.Points + " điểm, mốc " + level);
            return new PassPointsWon(what, points, level, level > before);
        }

        /// <summary>Đổi nhiệm vụ ngày `index` sang việc khác (mỗi ngày 1 lượt, cho người không thích đánh nhau hoặc hôm nay không tiện).</summary>
        public bool CanSwap(int index) => index >= 0 && index < Daily.Count && !_pets.Pass.Swapped && !Daily[index].Done && SwapPool().Count > 0;

        public bool Swap(int index)
        {
            if (!CanSwap(index)) return false;
            PassData d = _pets.Pass;
            List<PassMissionDef> pool = SwapPool();
            d.Daily[index] = New(pool[Rng(d.Day, 31UL).Next(pool.Count)], PassConfig.DailyPoints);
            d.Swapped = true;
            _pets.Save();
            _bus.Publish(new PassChanged());
            return true;
        }

        private List<PassMissionDef> SwapPool()
        {
            var pool = new List<PassMissionDef>(PassConfig.Care);
            pool.AddRange(PassConfig.Explore);
            pool.RemoveAll(x => !Doable(x.Kind) || _pets.Pass.Daily.Exists(m => m.Kind == x.Kind));
            return pool;
        }

        // ------------------------------------------------------------------ sang ngày / tuần / mùa

        private PassSeason Now()
        {
            PassData d = _pets.Pass;
            int id = Number;
            return d?.Seasons.Find(s => s.Id == id);
        }

        /// <summary>Sang ngày / tuần / mùa mới thì làm mới. Gọi bao nhiêu lần cũng được.</summary>
        public void Refresh()
        {
            PassData d = _pets.Pass;
            if (d == null || _rolling || !Features.BattlePass) return;
            int today = _calendar.Today, week = GameDay.WeekStart(today), id = Number;
            if (d.Seasons.Exists(s => s.Id > MonthId)) _pets.SaveTogether(() => FromMonths(d, id));
            PassSeason now = Now();
            if (now != null && !now.Closed && d.Day == today && d.Week == week) return;
            _rolling = true;
            try
            {
                _pets.SaveTogether(() =>
                {
                    if (now == null || now.Closed) Turn(d, now, id);
                    if (d.Day != today)
                    {
                        var daily = new List<PassMission>
                        {
                            New(Pick(PassConfig.Care, d.Daily, today, 11UL), PassConfig.DailyPoints), New(Pick(PassConfig.Active, d.Daily, today, 13UL), PassConfig.DailyPoints),
                            New(Pick(PassConfig.Explore, d.Daily, today, 17UL), PassConfig.DailyPoints),
                        };
                        d.Daily = daily;
                        d.AllDone = d.Swapped = false;
                        d.Day = today;
                    }
                    if (d.Week != week)
                    {
                        var weekly = new List<PassMission>();
                        for (int i = 0; i < PassConfig.WeeklyCount - 1; i++) weekly.Add(New(Pick(PassConfig.WeeklyCalm, weekly, week, 41UL + (ulong)i), PassConfig.WeeklyPoints));
                        weekly.Add(New(Pick(PassConfig.WeeklyActive, d.Weekly, week, 53UL), PassConfig.WeeklyPoints));
                        d.Weekly = weekly;
                        d.Week = week;
                    }
                });
            }
            finally { _rolling = false; }
            _bus.Publish(new PassChanged());
        }

        /// <summary>Mùa tính theo tháng có Id kiểu 202612.</summary>
        private const int MonthId = 10000;

        /// <summary>File lưu còn mùa theo tháng: tháng đang chơi thành mùa hiện tại, giữ nguyên điểm, VIP, quà đã nhận. Tháng cũ hơn thì trả nốt quà rồi bỏ.</summary>
        private void FromMonths(PassData d, int id)
        {
            List<PassSeason> old = d.Seasons.FindAll(s => s.Id > MonthId);
            old.Sort((a, b) => b.Id.CompareTo(a.Id));
            d.Seasons.RemoveAll(s => s.Id > MonthId);
            foreach (PassSeason s in old)
            {
                foreach (string key in new[] { "end", "open", "vip" }) _notices?.Delete("g:" + key + s.Id);   // thư cũ ghi "tháng 12"
                if (!s.Closed && !d.Seasons.Exists(x => x.Id == id))
                {
                    s.Id = id;
                    d.Seasons.Add(s);
                    if (s.Points > 0 || s.Vip)
                        _notices?.Post("season" + id, "Battle pass chuyển sang tính theo mùa",
                                       "Điểm, quà đã nhận" + (s.Vip ? " và VIP" : "") + " của bạn giữ nguyên. Mùa " + id + " kéo dài tới 6 giờ sáng " + EndText() + ".");
                }
                else if (!s.Closed) Collect(s);
            }
        }

        /// <summary>Khép các mùa đã qua (quà chưa nhận tự vào túi) rồi mở mùa `id`.</summary>
        private void Turn(PassData d, PassSeason now, int id)
        {
            foreach (PassSeason s in d.Seasons)
            {
                if (s.Id >= id || s.Closed) continue;
                int level = PassConfig.LevelOf(s.Points);
                List<PassReward> left = Collect(s);
                s.Closed = true;
                if (s.Points > 0)
                    _notices?.Post("end" + s.Id, Name(s.Id) + " đã khép lại",
                                   "Bạn đi tới mốc " + level + "/" + PassConfig.Levels + (s.Vip ? ", có VIP" : "") + ".\n" +
                                   (left.Count > 0 ? "Quà bạn chưa bấm nhận đã tự vào túi: " + TextOf(left) + "." : "Bạn đã nhận đủ quà của mùa."));
            }
            bool returning = d.Seasons.Count > 0;
            if (now == null) d.Seasons.Add(new PassSeason { Id = id });
            else now.Closed = false;   // máy từng chạy sai ngày làm khép sớm: mở lại, điểm + VIP còn nguyên
            if (now == null && returning)
                _notices?.Post("open" + id, Name(id) + " đã mở", PassConfig.Levels + " mốc quà mới, tới 6 giờ sáng " + EndText() + ". Làm nhiệm vụ ngày và nhiệm vụ tuần để lên mốc.");
            while (d.Seasons.Count > 6) d.Seasons.RemoveAt(d.Seasons.FindIndex(s => s.Id != id));
        }

        private PassMissionDef Pick(PassMissionDef[] from, List<PassMission> avoid, int day, ulong stream)
        {
            var pool = new List<PassMissionDef>(from);
            pool.RemoveAll(x => !Doable(x.Kind));
            if (pool.Count == 0) return from[0];
            var fresh = pool.FindAll(x => !avoid.Exists(m => m.Kind == x.Kind));   // tránh ra lại việc của hôm qua
            if (fresh.Count > 0) pool = fresh;
            return pool[Rng(day, stream).Next(pool.Count)];
        }

        private bool Doable(QuestKind k) => CanDo == null || CanDo(k);

        private SeededRandom Rng(int day, ulong stream) => new SeededRandom(((ulong)(uint)day * 2654435761UL) ^ (_pets.Daily?.Salt ?? 0U), stream);

        private static PassMission New(PassMissionDef d, int points) => new PassMission { Kind = d.Kind, Target = d.Target, Points = points };

        // ------------------------------------------------------------------ bảng DEV

        public void AddPointsForDebug(int points)
        {
            if (Season == null) return;
            PassPointsWon w = AddPoints("DEV", points);
            _pets.Save();
            _bus.Publish(new PassChanged());
            _bus.Publish(w);
        }

        /// <summary>Làm xong 1 nhiệm vụ còn dở (ngày trước, tuần sau).</summary>
        public bool FinishOneForDebug()
        {
            foreach (IReadOnlyList<PassMission> list in new[] { Daily, Weekly })
                foreach (PassMission m in list)
                    if (!m.Done)
                    {
                        Count(m.Kind, m.Target);
                        return true;
                    }
            return false;
        }

        /// <summary>Nhảy sang mùa sau (thử khép mùa, quà tự vào túi, thư báo).</summary>
        public void NextSeasonForDebug()
        {
            PassSeason s = Season;
            if (s == null) return;
            _pets.Pass.DebugSeasons++;
            Refresh();
        }

        public void Dispose()
        {
            foreach (IDisposable s in _subs) s.Dispose();
            _subs.Clear();
        }
    }
}
