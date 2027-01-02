using System;
using System.Collections.Generic;
using System.Globalization;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Garden
{
    /// <summary>Con số của "Dạo cùng bé" (mọi con số ở 1 chỗ để chỉnh nhịp chơi).</summary>
    public sealed class WalkConfig
    {
        /// <summary>Dưới mức năng lượng này bé lắc đầu, buồn ngủ, chưa đi.</summary>
        public float MinEnergy = 15f;

        /// <summary>Đi dạo là thư giãn: tốn ít sức (theo phút, có trần).</summary>
        public float EnergyPerMinute = 1.2f;
        public float SatietyPerMinute = 0.8f;
        public float MaxEnergyCost = 10f;
        public float MaxSatietyCost = 7f;

        /// <summary>Chuyến đầu trong ngày đi ít nhất từng này phút mới tính phần thưởng lớn + nhiệm vụ ngày.</summary>
        public float CountedMinutes = 2f;

        /// <summary>Bé vui: chuyến đầu trong ngày (đủ lâu) / chuyến sau / chuyến quá ngắn.</summary>
        public float FirstTripMood = 25f;
        public float LaterTripMood = 8f;
        public float ShortTripMood = 3f;

        /// <summary>Mỗi khoảnh khắc trong chuyến làm bé vui thêm (có trần).</summary>
        public float MomentMood = 2f;
        public float MaxMomentMood = 8f;

        /// <summary>Bé vận động nhẹ: điểm lối sống "vận động" mỗi phút.</summary>
        public float MovePerMinute = 0.25f;

        /// <summary>Album giữ tối đa từng này bưu thiếp gần nhất.</summary>
        public int MaxPostcards = 60;

        /// <summary>Chuyến tối đa tính phần thưởng (đi lâu hơn thì vẫn đi, chỉ không cộng thêm).</summary>
        public float MaxMinutes = 30f;
    }

    /// <summary>1 chuyến đi đã xong (màn đi dạo ghi lại, WalkService.Finish cộng vào bé). Không có gì để thua.</summary>
    public sealed class WalkTrip
    {
        public int Route;
        public float Minutes;

        /// <summary>Khoảnh khắc đã gặp trong chuyến (WalkMoment, theo thứ tự).</summary>
        public readonly List<int> Moments = new List<int>();

        /// <summary>Bạn thú đã gặp (WalkCritter, mỗi con 1 lần).</summary>
        public readonly List<int> Critters = new List<int>();

        /// <summary>Góc nhỏ bé đã dừng / có khoảnh khắc / người chơi chạm cho bé ghé (Brain học chỗ bé thích).</summary>
        public readonly List<int> Spots = new List<int>();
        public readonly List<int> MomentSpots = new List<int>();
        public readonly List<int> Inspected = new List<int>();

        /// <summary>Lối đã đi ở các ngã rẽ (fork * 2 + nhánh).</summary>
        public readonly List<int> ForkPicks = new List<int>();

        /// <summary>Chốn nhỏ đã vào (Id trong WalkMap.Nooks, theo thứ tự).</summary>
        public readonly List<int> Nooks = new List<int>();

        /// <summary>Chốn nhỏ trong ảnh lên bưu thiếp (-1 = ảnh chỗ khác, để sổ tự chọn).</summary>
        public int BestNook = -1;

        /// <summary>Bạn tí hon đã tìm ra (WalkPeek, có thể trùng) / điều lạ đã thấy (WalkWonder) / điều muốn ngắm của chuyến (WalkWish) + có làm đủ không.</summary>
        public readonly List<int> Peeks = new List<int>();
        public readonly List<int> Wonders = new List<int>();
        public readonly List<int> Wishes = new List<int>();
        public bool WishesDone;

        /// <summary>Bé giật mình (bạn thú làm bé hết hồn) / dạn dĩ đứng nhìn được mấy lần trong chuyến.</summary>
        public int Startles;
        public int Braved;

        /// <summary>Bé đã ghé chỗ mình thích nhất trên tuyến trong chuyến này.</summary>
        public bool Favourite;

        /// <summary>Kỷ vật bé ngậm về (-1 = không).</summary>
        public int Keepsake = -1;

        /// <summary>Khoảnh khắc đẹp nhất (lên bưu thiếp), -1 = tự chọn.</summary>
        public int BestMoment = -1;

        public string Caption;
        public string Photo;

        /// <summary>Tấm cuối cùng bạn tự bấm chụp trong chuyến (mã trong album ảnh); null = không bấm chụp.</summary>
        public string AlbumPhoto;

        /// <summary>Bạn có cho bé ngồi nghỉ ngắm cảnh trong chuyến không (bưu thiếp kể lại).</summary>
        public bool Rested;

        /// <summary>Giờ trên máy lúc đi + trời (bưu thiếp).</summary>
        public int Hour = -1;
        public int Weather;
        public bool Rain;
    }

    /// <summary>Kết quả về nhà (màn vườn hiện bưu thiếp).</summary>
    public sealed class WalkResult
    {
        public bool Counted;
        public float MoodGained;
        public readonly List<int> NewMoments = new List<int>();
        public readonly List<int> NewCritters = new List<int>();

        /// <summary>Chốn nhỏ lần đầu tìm ra trong chuyến / mọi chốn đã ghé trong chuyến.</summary>
        public readonly List<int> NewNooks = new List<int>();
        public readonly List<int> Nooks = new List<int>();
        public bool NewKeepsake;

        /// <summary>Bạn tí hon lần đầu tìm ra / điều lạ lần đầu thấy / chuyến này được tem.</summary>
        public readonly List<int> NewPeeks = new List<int>();
        public readonly List<int> NewWonders = new List<int>();
        public bool Stamp;
        public WalkPostcard Postcard;

        /// <summary>Khoảnh khắc + bạn thú của chuyến (không trùng), bé có ngồi nghỉ không: để bé viết câu trên bưu thiếp.</summary>
        public readonly List<int> Moments = new List<int>();
        public readonly List<int> Critters = new List<int>();
        public bool Rested;
    }

    /// <summary>
    /// "Dạo cùng bé" (luật, C# thuần): bé đi được không, về nhà thì ghi sổ + bé vui + tình thân + kỷ niệm. Không Coin, không thua,
    /// không giới hạn số chuyến (chỉ chuyến đầu mỗi ngày mới có phần thưởng lớn). Màn chơi nằm ở Garden/View/Walk.
    /// </summary>
    public sealed class WalkService
    {
        private readonly PetService _pets;
        private readonly EvolutionService _evo;
        private readonly HealthService _health;
        private readonly ITimeProvider _time;
        private readonly EventBus _bus;
        private readonly WalkConfig _cfg;
        private readonly Func<DateTime, DateTime> _toLocal;
        private readonly ILog _log;

        public WalkService(PetService pets, EvolutionService evo, HealthService health, ITimeProvider time, EventBus bus,
                           WalkConfig cfg = null, Func<DateTime, DateTime> toLocal = null, ILog log = null)
        {
            _pets = pets ?? throw new ArgumentNullException(nameof(pets));
            _evo = evo;
            _health = health;
            _time = time ?? throw new ArgumentNullException(nameof(time));
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
            _cfg = cfg ?? new WalkConfig();
            _toLocal = toLocal ?? (utc => utc.ToLocalTime());
            _log = log;
        }

        public WalkConfig Config => _cfg;

        /// <summary>Sổ đi dạo của bé (null khi chưa nạp file).</summary>
        public WalkData Data => _pets.Walk;

        /// <summary>Ngày game cho giới hạn thưởng mỗi ngày (GameCalendar.Clock, đổi lúc 6 giờ sáng GMT+7). null = theo toLocal.</summary>
        public Func<DateTime, DateTime> DayClock { get; set; }

        private string Today => (DayClock ?? _toLocal)(_time.UtcNow).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        /// <summary>Hôm nay bé đã có chuyến tính phần thưởng lớn chưa.</summary>
        public bool RewardedToday => Data != null && Data.RewardDay == Today;

        public int TripsToday => Data != null && Data.Day == Today ? Data.TripsToday : 0;

        /// <summary>Bé đi được không. why = lý do ngắn (bong bóng). Không giới hạn số chuyến trong ngày.</summary>
        public bool CanStart(out string why)
        {
            why = null;
            PetData p = _pets.Current;
            if (p == null) why = "không có thú";
            else if (p.IsSleeping) why = "bé đang ngủ";
            else if (_health != null && _health.IsIll) why = "bé đang ốm, khỏi rồi mình đi dạo nhé";
            else if (p.Needs.Energy < _cfg.MinEnergy) why = "bé buồn ngủ quá, cho bé ngủ đã";
            return why == null;
        }

        /// <summary>Thời tiết vườn lúc này (bootstrap nối WeatherService). null = trời quang, không gió.</summary>
        public Func<WeatherNow> Weather { get; set; }

        /// <summary>Hạt giống của ngày (gió hôm nay có hay không).</summary>
        public Func<uint> DaySalt { get; set; }

        /// <summary>Giờ của vườn (bootstrap nối DayCycle.Hour: theo giờ chỉnh thử / tắt ngày đêm). null = giờ đồng hồ.</summary>
        public Func<float> Hour { get; set; }

        /// <summary>Giờ + trời lúc này (khoảnh khắc, bưu thiếp, ánh sáng của màn đi dạo).</summary>
        /// <summary>Mùa lúc này (App gắn, G112). null = không theo mùa.</summary>
        public Func<PawAI.Core.YearSeason?> Season { get; set; }

        public WalkConditions Conditions()
        {
            float hour = Hour != null ? Hour() : (float)_toLocal(_time.UtcNow).TimeOfDay.TotalHours;
            return Weather != null ? WalkConditions.From(hour, Weather(), DaySalt?.Invoke() ?? 0u, Season?.Invoke()) : WalkConditions.Plain(hour);
        }

        /// <summary>Kế hoạch khoảnh khắc cho chuyến sắp đi (giờ, trời, tính nết bé, không lặp chuyến trước).</summary>
        /// <summary>Con số phần Brain (mốc 5).</summary>
        public WalkMindConfig Mind { get; set; } = new WalkMindConfig();

        /// <summary>Tính nết bé lúc này (0..1).</summary>
        public float Trait(TraitKind k) => BrainRules.Trait(_pets.HasPet ? _pets.Brain : null, k);

        /// <summary>Bé muốn dừng ở góc nhỏ này cỡ nào (WalkMind.Interest với tính nết + chỗ bé thích + trời lúc này).</summary>
        public float Interest(WalkSpot spot, WalkConditions c) => WalkMind.Interest(spot, Trait, Data, c, Mind);

        /// <summary>Bé tự chọn lối ở ngã rẽ.</summary>
        public int DecideFork(WalkMap map, WalkFork fork, WalkConditions c, bool tired, Func<int, int> planned, Random rng) =>
            WalkMind.DecideFork(map, fork, Trait, Data, c, tired, planned, rng, Mind);

        /// <summary>Trong người bé lúc này, để chọn nhịp đi (`rain` = đang mưa ngoài đường).</summary>
        public PaceMood PaceNow(bool rain)
        {
            PetData p = _pets.Current;
            if (p == null) return PaceMood.Fine;
            return new PaceMood { Energy = p.Needs.Energy / 100f, Satiety = p.Needs.Satiety / 100f, Mood = p.Needs.Mood / 100f, Rain = rain };
        }

        /// <summary>Bé muốn đi nhanh chậm ra sao lúc này (Brain).</summary>
        public PaceWish ChoosePace(WalkAhead ahead, WalkConditions c, bool rain, Random rng) =>
            WalkPace.Decide(ahead, PaceNow(rain), Trait, s => Interest(s, c), Favourite, k => IsFriend((WalkCritter)k), rng);

        public float LingerScale(WalkSpot spot) => WalkMind.LingerScale(spot, Data, Mind);

        /// <summary>Chỗ bé thích nhất trên tuyến (-1 = chưa có).</summary>
        public int Favourite => WalkMind.Favourite(Data, Mind);

        /// <summary>Bạn thú này đã quen (gặp lại là chạy tới chào).</summary>
        public bool IsFriend(WalkCritter c) => WalkMind.IsFriend(Met(c), Mind);

        /// <summary>Khả năng bé giật mình lúc này (bé dạn / đã quen tiếng động thì thấp).</summary>
        public double StartleChance => WalkMind.StartleChance(Trait(TraitKind.Brave), Data?.Courage ?? 0f);

        /// <summary>Giờ bé hay được dắt đi dạo (-1 = chưa có thói quen).</summary>
        public int UsualHour => WalkMind.UsualHour(Data);

        public WalkMomentPlan PlanMoments(WalkMap map, Random rng) =>
            WalkMoments.Plan(map, Conditions(), t => BrainRules.Trait(_pets.Brain, t), Data?.LastMoments, rng);

        public int Seen(WalkMoment m) => Count(Data?.Moments, (int)m);
        public int Met(WalkCritter c) => Count(Data?.Critters, (int)c);
        public int Kept(WalkKeepsake k) => Count(Data?.Keepsakes, (int)k);

        /// <summary>Đã ghé chốn nhỏ này mấy lần (0 = chưa tìm ra).</summary>
        public int NookVisits(int id) => Count(Data?.Nooks, id);

        /// <summary>Số chốn nhỏ đã tìm ra.</summary>
        public int NooksFound
        {
            get
            {
                int n = 0;
                for (int i = 0; i < NookBook.Count; i++)
                    if (NookVisits(i) > 0) n++;
                return n;
            }
        }

        /// <summary>Bạn chưa kịp trả lời lúc bé rủ: chưa biết chốn nào thì bé tự dẫn vào luôn (để bạn biết có chỗ hay), sau đó tuỳ tính tò mò.</summary>
        public float NookEager(WalkNook nook) => NooksFound == 0 ? 1f : 0.5f * Trait(TraitKind.Curious);

        /// <summary>Số loại kỷ vật đã có (trên WalkCatalog.KeepsakeCount).</summary>
        public int KeepsakeKinds
        {
            get
            {
                int n = 0;
                for (int i = 0; i < WalkCatalog.KeepsakeCount; i++)
                    if (Count(Data?.Keepsakes, i) > 0) n++;
                return n;
            }
        }

        /// <summary>Về nhà: ghi sổ, bé vui, tình thân, kỷ niệm lần đầu, bưu thiếp. Gọi 1 lần cho mỗi chuyến.</summary>
        public WalkResult Finish(WalkTrip trip)
        {
            if (trip == null) throw new ArgumentNullException(nameof(trip));
            var r = new WalkResult();
            WalkData w = Data;
            if (!_pets.HasPet || w == null) return r;   // bé mất giữa đường (không xảy ra trong game thật)

            DateTime now = _time.UtcNow;
            DateTime local = _toLocal(now);
            string today = Today;
            float minutes = Math.Max(0f, Math.Min(trip.Minutes, _cfg.MaxMinutes));

            // đếm chuyến
            if (w.Day != today)
            {
                w.Day = today;
                w.TripsToday = 0;
            }
            w.TripsToday++;
            w.Trips++;
            w.Minutes += minutes;
            r.Counted = minutes >= _cfg.CountedMinutes && w.RewardDay != today;
            if (r.Counted) w.RewardDay = today;

            // kỷ niệm lần đầu đi dạo
            string route = WalkCatalog.RouteName(trip.Route);
            MemoryLog.Record(_pets, _bus, now, MemoryKind.FirstWalk, 0, route, once: true);

            // khoảnh khắc (lần đầu gặp khoảnh khắc hiếm thì thành kỷ niệm)
            var seenThisTrip = new List<int>();
            foreach (int m in trip.Moments)
            {
                if (m < 0 || m >= WalkCatalog.MomentCount || seenThisTrip.Contains(m)) continue;
                seenThisTrip.Add(m);
                if (Count(w.Moments, m) == 0)
                {
                    r.NewMoments.Add(m);
                    if (WalkCatalog.Moment(m).Rare)
                        MemoryLog.Record(_pets, _bus, now, MemoryKind.WalkMoment, m, WalkCatalog.MomentName(m), once: true);
                }
                Bump(w.Moments, m);
            }
            w.LastMoments.Clear();
            w.LastMoments.AddRange(seenThisTrip);

            // bạn thú (lần đầu gặp = bạn mới trong sổ kỷ niệm)
            var metThisTrip = new List<int>();
            foreach (int c in trip.Critters)
            {
                if (c < 0 || c >= WalkCatalog.CritterCount || metThisTrip.Contains(c)) continue;
                metThisTrip.Add(c);
                if (Count(w.Critters, c) == 0)
                {
                    r.NewCritters.Add(c);
                    MemoryLog.Record(_pets, _bus, now, MemoryKind.NewFriend, WalkRules.CritterMemoryValue(c),
                                     "bạn " + WalkCatalog.CritterName(c), once: true);
                }
                Bump(w.Critters, c);
            }

            // chốn nhỏ (lần đầu tìm ra thì vào sổ kỷ niệm)
            var nooksThisTrip = new List<int>();
            foreach (int k in trip.Nooks)
            {
                if (k < 0 || k >= NookBook.Count || nooksThisTrip.Contains(k)) continue;
                nooksThisTrip.Add(k);
                if (w.Nooks == null) w.Nooks = new List<int>();
                if (Count(w.Nooks, k) == 0)
                {
                    r.NewNooks.Add(k);
                    MemoryLog.Record(_pets, _bus, now, MemoryKind.NewLandmark, WalkRules.NookMemoryValue(k), NookBook.Name(k), once: true);
                }
                Bump(w.Nooks, k);
            }

            Extras(w, trip, r);

            // Brain: góc nhỏ bé thích, lối hay đi, quen dần tiếng động, giờ hay đi dạo
            int favBefore = WalkMind.Favourite(w, Mind);
            bool newFav = WalkMind.Learn(w, trip, trip.Hour >= 0 ? trip.Hour : local.Hour, Mind);
            BrainData brain = _pets.Brain;
            if (brain != null)
            {
                if (r.NewWonders.Count > 0) BrainRules.Remember(brain, "Đi dạo với bạn, mình thấy " + WalkExtras.WonderName(r.NewWonders[0]).ToLowerInvariant(), today, 2);
                foreach (int k in r.NewNooks) BrainRules.Remember(brain, "Mình với bạn tìm ra " + NookBook.Scene((NookAct)k), today, 2);
                foreach (int c in metThisTrip)
                    if (Count(w.Critters, c) == Mind.FriendAt)
                        BrainRules.Remember(brain, "Mình với bạn " + WalkCatalog.CritterName(c) + " ở " + route + " thành bạn quen rồi", today, 2);
                if (newFav && favBefore < 0)
                {
                    int favId = WalkMind.Favourite(w, Mind);
                    WalkMap map = WalkMap.For((WalkRoute)trip.Route);
                    WalkSpot fav = favId >= 0 && favId < map.Spots.Count ? map.Spots[favId] : null;
                    if (fav != null) BrainRules.Remember(brain, "Chỗ mình thích nhất khi đi dạo là " + WalkMind.SpotName(fav.Kind), today, 2);
                }
                if (trip.Braved > 0 && trip.Startles == 0 && !w.BravedOnce)
                {
                    w.BravedOnce = true;
                    BrainRules.Remember(brain, "Giờ mình không còn giật mình vì tiếng ếch, tiếng vịt trên đường đi dạo nữa", today, 2);
                }
            }

            // kỷ vật
            int keep = trip.Keepsake >= 0 && trip.Keepsake < WalkCatalog.KeepsakeCount ? trip.Keepsake : -1;
            if (keep >= 0)
            {
                r.NewKeepsake = Count(w.Keepsakes, keep) == 0;
                Bump(w.Keepsakes, keep);
            }

            // bưu thiếp
            int best = trip.BestMoment >= 0 || trip.BestNook >= 0 ? trip.BestMoment : WalkRules.BestMoment(seenThisTrip);
            int place = trip.BestNook >= 0 ? trip.BestNook : trip.BestMoment >= 0 || nooksThisTrip.Count == 0 ? -1 : r.NewNooks.Count > 0 ? r.NewNooks[0] : nooksThisTrip[0];
            var card = new WalkPostcard
            {
                Day = today, Hour = trip.Hour >= 0 ? trip.Hour : local.Hour, Route = trip.Route, Moment = best, Keepsake = keep,
                Caption = trip.Caption, Photo = trip.Photo, Weather = trip.Weather, Rain = trip.Rain, Minutes = minutes, Nook = place,
            };
            w.Postcards.Add(card);
            while (w.Postcards.Count > Math.Max(1, _cfg.MaxPostcards)) w.Postcards.RemoveAt(0);
            r.Postcard = card;
            r.Moments.AddRange(seenThisTrip);
            r.Critters.AddRange(metThisTrip);
            r.Nooks.AddRange(nooksThisTrip);
            r.Rested = trip.Rested;

            // bé: vui, tốn chút sức, vận động nhẹ
            float before = _pets.Current.Needs.Mood;
            float mood = minutes < _cfg.CountedMinutes ? _cfg.ShortTripMood : r.Counted ? _cfg.FirstTripMood : _cfg.LaterTripMood;
            mood += Math.Min(_cfg.MaxMomentMood, (seenThisTrip.Count + nooksThisTrip.Count) * _cfg.MomentMood);
            _pets.Spend(NeedType.Energy, Math.Min(_cfg.MaxEnergyCost, minutes * _cfg.EnergyPerMinute));
            if (_pets.HasPet) _pets.Spend(NeedType.Satiety, Math.Min(_cfg.MaxSatietyCost, minutes * _cfg.SatietyPerMinute));
            if (_pets.HasPet && mood > 0f) _pets.Care(NeedType.Mood, mood);
            if (_pets.HasPet) r.MoodGained = Math.Max(0f, _pets.Current.Needs.Mood - before);
            if (_pets.HasPet && _evo != null) _evo.Live(LifeActivity.Move, minutes * _cfg.MovePerMinute);
            _pets.Save();

            _log?.Info("[PawAI] Đi dạo " + route + ": " + minutes.ToString("0.0", CultureInfo.InvariantCulture) + " phút, " +
                       seenThisTrip.Count + " khoảnh khắc, " + nooksThisTrip.Count + " chốn nhỏ (" + r.NewNooks.Count + " mới), kỷ vật " + (WalkCatalog.KeepsakeName(keep) ?? "không") + (r.Counted ? ", chuyến đầu ngày" : ""));
            if (r.Counted) _bus.Publish(new BondMoment(BondSource.Walk, "đi dạo " + route));
            _bus.Publish(new WalkDone(trip.Route, minutes, seenThisTrip.Count, r.NewMoments.Count, keep, r.Counted, seenThisTrip.ToArray(),
                                      metThisTrip.ToArray(), trip.Startles, trip.Braved, trip.Favourite, nooksThisTrip.ToArray()));
            return r;
        }

        /// <summary>Sổ bạn tí hon, điều lạ, tem.</summary>
        private static void Extras(WalkData w, WalkTrip trip, WalkResult r)
        {
            w.Peeks = w.Peeks ?? new List<int>();
            w.Wonders = w.Wonders ?? new List<int>();
            w.LastWonders = w.LastWonders ?? new List<int>();
            foreach (int k in trip.Peeks)
            {
                if (!WalkExtras.IsPeek(k)) continue;
                if (Count(w.Peeks, k) == 0) r.NewPeeks.Add(k);
                Bump(w.Peeks, k);
            }
            foreach (int k in trip.Wonders)
            {
                if (!WalkExtras.IsWonder(k)) continue;
                if (Count(w.Wonders, k) == 0) r.NewWonders.Add(k);
                Bump(w.Wonders, k);
                w.LastWonders.Remove(k);
                w.LastWonders.Add(k);
            }
            while (w.LastWonders.Count > WalkExtras.Remember) w.LastWonders.RemoveAt(0);
            if (trip.Wishes.Count > 0) w.LastWishes = new List<int>(trip.Wishes);
            if (!trip.WishesDone) return;
            r.Stamp = true;
            w.Stamps++;
        }

        /// <summary>Điều lạ, bạn tí hon, điều muốn ngắm cho chuyến sắp đi. `covers` = gốc cây, tảng đá nấp được (x, z, bán kính).</summary>
        public WalkExtrasPlan PlanExtras(WalkMap map, IReadOnlyList<System.Numerics.Vector3> covers, Random rng) =>
            WalkExtras.Plan(map, covers, Conditions(), Data, rng);

        /// <summary>Tìm ra bạn tí hon này / thấy điều lạ này mấy lần rồi.</summary>
        public int Peeked(int k) => Count(Data?.Peeks, k);
        public int Wondered(int k) => Count(Data?.Wonders, k);

        // ------------------------------------------------------------------ bưu thiếp (mốc 6)

        /// <summary>Chuyện đưa LLM viết câu trên bưu thiếp vừa nhận (null = không có bưu thiếp).</summary>
        public string PostcardFacts(WalkResult r) =>
            r?.Postcard == null ? null : WalkMind.PostcardFacts(r.Postcard, r.Moments, r.Critters, r.Rested, r.Nooks);

        /// <summary>
        /// Câu bé viết (LLM, tới sau vài giây) ghi vào bưu thiếp + lưu. Chỉ ghi 1 lần (bưu thiếp đã có câu thì giữ), bưu thiếp phải
        /// còn trong album. false = câu rỗng / bưu thiếp không còn.
        /// </summary>
        public bool SetCaption(WalkPostcard card, string text)
        {
            WalkData w = Data;
            string clean = WalkMind.CleanCaption(text);
            if (w == null || card == null || clean == null || !string.IsNullOrEmpty(card.Caption) || !w.Postcards.Contains(card)) return false;
            card.Caption = clean;
            _pets.Save();
            return true;
        }

        /// <summary>Tên file ảnh các bưu thiếp còn giữ (lớp Unity xoá ảnh của bưu thiếp đã rơi khỏi album).</summary>
        public HashSet<string> PhotosInUse()
        {
            var set = new HashSet<string>(StringComparer.Ordinal);
            if (Data?.Postcards == null) return set;
            foreach (WalkPostcard c in Data.Postcards)
                if (!string.IsNullOrEmpty(c?.Photo)) set.Add(c.Photo);
            return set;
        }

        /// <summary>Bưu thiếp mới nhất trước (album).</summary>
        public List<WalkPostcard> Album()
        {
            var list = new List<WalkPostcard>();
            if (Data?.Postcards == null) return list;
            for (int i = Data.Postcards.Count - 1; i >= 0; i--)
                if (Data.Postcards[i] != null) list.Add(Data.Postcards[i]);
            return list;
        }

        private static int Count(List<int> list, int i) => list != null && i >= 0 && i < list.Count ? list[i] : 0;

        private static void Bump(List<int> list, int i)
        {
            while (list.Count <= i) list.Add(0);
            list[i]++;
        }
    }

    /// <summary>Luật nhỏ dùng chung (C# thuần, không trạng thái).</summary>
    public static class WalkRules
    {
        /// <summary>Kỷ niệm "kết bạn" của bạn thú đi dạo lưu Value = 100 + bạn thú (tách khỏi bạn nhỏ của bản đi dạo cũ, Value 0..4).</summary>
        public static int CritterMemoryValue(int critter) => 100 + critter;

        /// <summary>Kỷ niệm "tìm thấy" của chốn nhỏ lưu Value = 500 + Id (tách khỏi các nơi của bản đi dạo cũ).</summary>
        public static int NookMemoryValue(int nook) => 500 + nook;

        /// <summary>Khoảnh khắc đẹp nhất để lên bưu thiếp: hiếm trước, rồi khoảnh khắc lớn, rồi khoảnh khắc đầu tiên. -1 = không có.</summary>
        public static int BestMoment(IList<int> moments)
        {
            int best = -1, score = -1;
            foreach (int m in moments)
            {
                if (m < 0 || m >= WalkCatalog.MomentCount) continue;
                WalkMomentDef d = WalkCatalog.Moment(m);
                int s = d.Rare ? 2 : d.Big ? 1 : 0;
                if (s > score)
                {
                    score = s;
                    best = m;
                }
            }
            return best;
        }
    }
}
