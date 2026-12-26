using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Garden
{
    /// <summary>Số liệu điểm danh / điểm đào — GDD G16, G92 (chỉnh ở đây, không phải sửa code).</summary>
    public sealed class DailyConfig
    {
        /// <summary>
        /// Quà mở game ngày 1..7 của chuỗi (sang ngày 8 quay lại ngày 1). Phase 23: lỡ ngày thì không về ngày 1, mỗi ngày lỡ lùi
        /// StreakStepBackPerMissedDay bậc (0 = về ngày 1 như cũ). Ngày 7 = 40 Coin (26/12).
        /// 18/12 (Docs/ECONOMY.md): hạ từ 20…150 xuống 10…60 — thức ăn giờ phải mua, nhưng thu cũ dư gấp ~3 lần chi.
        /// </summary>
        public int[] StreakCoins = { 8, 10, 12, 14, 16, 20, 40 };
        public int StreakStepBackPerMissedDay = 1;

        /// <summary>Mỗi ngày có bấy nhiêu điểm đào kho báu trong vườn; thú phải đứng cách điểm đào ≤ DigReach mét mới đào được.</summary>
        public int DigSpotsPerDay = 2;
        public float DigReach = 1.6f;

        /// <summary>Đào được: phần lớn là Coin; đôi khi là bánh (no + vui) hoặc nước tăng lực (năng lượng), kèm ít Coin.</summary>
        public int DigCoinsMin = 4;
        public int DigCoinsMax = 7;
        public float DigTreatChance = 0.15f;
        public float DigEnergyChance = 0.15f;
        public float DigTreatSatiety = 15f;
        public float DigTreatMood = 15f;
        public float DigEnergy = 15f;
        public int DigSideCoins = 2;

        /// <summary>
        /// Cối xay gió (Phase 8.4): mỗi ngày xay 1 túi bánh để ở chân cối, bé ăn được no + vui bấy nhiêu.
        /// Bé đang no quá mức WindmillFullAbove thì để dành (không ăn phí).
        /// </summary>
        public float WindmillSatiety = 20f;
        public float WindmillMood = 10f;
        public float WindmillFullAbove = 90f;
    }

    public enum DigPrize { Coins = 0, Treat = 1, Energy = 2 }

    /// <summary>Bé vừa đào được 1 kho báu (mong muốn "đào kho báu", nhật ký nghe sự kiện này).</summary>
    public readonly struct TreasureDug
    {
        public readonly DigPrize Prize;
        public TreasureDug(DigPrize prize) { Prize = prize; }
    }

    /// <summary>Kết quả đào 1 điểm kho báu.</summary>
    public struct DigResult
    {
        public bool Ok;

        /// <summary>Vì sao chưa đào được (Ok = false).</summary>
        public string Reason;

        public DigPrize Prize;
        public int Coins;
    }

    /// <summary>Điểm danh / điểm đào vừa đổi (View cập nhật ụ đất kho báu).</summary>
    public readonly struct DailyChanged
    {
    }

    /// <summary>
    /// Việc mỗi ngày (Phase 7.3, C# thuần):
    ///  * Điểm danh theo chuỗi ngày liên tiếp (ngày 7 nhiều nhất). Dat 26/12: bảng điểm danh tự mở lần vào game đầu tiên trong ngày, không còn nằm ở hòm thư.
    ///  * Vài điểm đào kho báu trong vườn (đổi chỗ mỗi ngày): dắt bé tới đào được Coin / bánh / nước tăng lực.
    /// Nhiệm vụ nằm ở battle pass (PawAI.Economy.PassService). Ngày đổi lúc 6 giờ sáng GMT+7 (<see cref="GameDay"/>). Điểm đào + phần thưởng đào cố định theo
    /// (ngày, người chơi): mở lại game không đổi được.
    /// </summary>
    public sealed class DailyService
    {
        private readonly PetService _pets;
        private readonly ITimeProvider _time;
        private readonly EventBus _bus;
        private readonly ICoinWallet _wallet;
        private readonly GardenLayout _layout;
        private readonly DailyConfig _cfg;
        private readonly Func<DateTime, DateTime> _toLocal;
        private readonly ILog _log;
        private readonly List<Vector2> _spots = new List<Vector2>();
        private string _spotsDay;

        /// <param name="toLocal">Đổi giờ UTC ra giờ để tính "ngày" (mặc định ngày game, <see cref="GameDay.Shift"/>; bản thật dùng GameCalendar.Clock).</param>
        public DailyService(PetService pets, ITimeProvider time, EventBus bus, ICoinWallet wallet, GardenLayout layout,
                            DailyConfig cfg = null, Func<DateTime, DateTime> toLocal = null, ILog log = null)
        {
            _pets = pets ?? throw new ArgumentNullException(nameof(pets));
            _time = time ?? throw new ArgumentNullException(nameof(time));
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
            _wallet = wallet;
            _layout = layout ?? throw new ArgumentNullException(nameof(layout));
            _cfg = cfg ?? new DailyConfig();
            _toLocal = toLocal ?? GameDay.Shift;
            _log = log;
        }

        public DailyConfig Config => _cfg;

        private DailyData Data => _pets.Daily;

        public string Today => DayKey(_time.UtcNow);

        // ------------------------------------------------------------------ quà mở game theo chuỗi ngày

        /// <summary>Đang ở ngày thứ mấy của chuỗi mở game liên tiếp (1..).</summary>
        public int Streak
        {
            get
            {
                EnsureToday();
                return Data?.Streak ?? 0;
            }
        }

        /// <summary>Ngày trong vòng 7 ngày quà (1..7).</summary>
        public int GiftDay => Streak <= 0 ? 1 : (Streak - 1) % Math.Max(1, _cfg.StreakCoins.Length) + 1;

        public int GiftCoins => _cfg.StreakCoins.Length == 0 ? 0 : _cfg.StreakCoins[GiftDay - 1];

        public bool GiftReady
        {
            get
            {
                EnsureToday();
                DailyData d = Data;
                return d != null && !d.GiftClaimed && GiftCoins > 0;
            }
        }

        /// <summary>
        /// Bảng điểm danh nên tự mở lúc này không: quà hôm nay chưa nhận và hôm nay chưa tự mở lần nào. Mở rồi thì gọi <see cref="MarkShown"/>;
        /// đóng mà chưa nhận thì cả ngày vẫn nhận được ở battle pass ▸ Điểm danh.
        /// </summary>
        public bool ShouldShow => GiftReady && Data.ShownDay != Today;

        public void MarkShown()
        {
            if (Data == null || Data.ShownDay == Today) return;
            Data.ShownDay = Today;
            _pets.Save();
        }

        /// <summary>Nhận quà hôm nay. Trả số Coin nhận (0 nếu đã nhận rồi).</summary>
        public int ClaimGift()
        {
            if (!GiftReady) return 0;
            int coins = GiftCoins;
            int day = GiftDay;
            _pets.SaveTogether(() =>
            {
                Data.GiftClaimed = true;
                _wallet?.Add(coins, "điểm danh ngày " + day);
            });
            _bus.Publish(new DailyChanged());
            return coins;
        }

        // ------------------------------------------------------------------ cối xay gió (Phase 8.4)

        /// <summary>Hôm nay cối xay gió còn túi bánh (phải có cối xay gió trong vườn).</summary>
        public bool WindmillReady
        {
            get
            {
                CosmeticsData c = _pets.Cosmetics;
                return Data != null && c != null && c.Decor != null && c.Decor.Contains(DecorKind.Windmill) && Data.WindmillDay != Today;
            }
        }

        /// <summary>Bé ăn túi bánh của cối xay gió: no + vui, mỗi ngày 1 túi. Không được thì `why` = lý do (để nhắc người chơi).</summary>
        public bool TakeWindmillTreat(out string why)
        {
            why = null;
            if (!_pets.HasPet) why = "không có thú";
            else if (!WindmillReady) why = "hôm nay bé ăn bánh rồi, mai cối xay gió lại xay túi mới";
            else if (_pets.Current.Needs.Satiety > _cfg.WindmillFullAbove) why = "bé đang no căng, để dành bánh lát nữa nhé";
            if (why != null) return false;
            Data.WindmillDay = Today;
            _pets.Care(NeedType.Satiety, _cfg.WindmillSatiety);
            if (_pets.HasPet) _pets.Care(NeedType.Mood, _cfg.WindmillMood);
            _pets.Save();
            _log?.Info("[PawAI] Bé ăn túi bánh cối xay gió");
            _bus.Publish(new DailyChanged());
            return true;
        }

        // ------------------------------------------------------------------ điểm đào kho báu

        /// <summary>Điểm đào của hôm nay (cả điểm đã đào; xem <see cref="IsDug"/>).</summary>
        public IReadOnlyList<Vector2> DigSpots
        {
            get
            {
                EnsureToday();
                return _spots;
            }
        }

        public bool IsDug(int index)
        {
            EnsureToday();
            DailyData d = Data;
            return d != null && d.Dug.Contains(index);
        }

        public int DigsLeft
        {
            get
            {
                int n = 0;
                for (int i = 0; i < DigSpots.Count; i++)
                    if (!IsDug(i)) n++;
                return n;
            }
        }

        /// <summary>Bé (đang đứng ở `petPos`) đào điểm `index`. Phải đứng đủ gần, còn thức, chưa đào điểm đó hôm nay.</summary>
        public DigResult Dig(int index, Vector2 petPos)
        {
            EnsureToday();
            if (index < 0 || index >= _spots.Count) return Fail("không có kho báu ở đây");
            if (IsDug(index)) return Fail("đã đào rồi");
            if (!_pets.HasPet) return Fail("không có thú");
            if (_pets.Current.IsSleeping) return Fail("bé đang ngủ");
            if (Vector2.Distance(petPos, _spots[index]) > _cfg.DigReach) return Fail("bé đứng xa quá");
            Data.Dug.Add(index);
            var rng = new SeededRandom(Hash(Today) ^ Data.Salt ^ (0x9E37U * (uint)(index + 1)), 23UL);
            double roll = rng.NextDouble();
            var r = new DigResult { Ok = true };
            if (roll < _cfg.DigTreatChance)
            {
                r.Prize = DigPrize.Treat;
                r.Coins = _cfg.DigSideCoins;
                _pets.Care(NeedType.Satiety, _cfg.DigTreatSatiety);
                _pets.Care(NeedType.Mood, _cfg.DigTreatMood);
            }
            else if (roll < _cfg.DigTreatChance + _cfg.DigEnergyChance)
            {
                r.Prize = DigPrize.Energy;
                r.Coins = _cfg.DigSideCoins;
                _pets.Care(NeedType.Energy, _cfg.DigEnergy);
            }
            else
            {
                r.Prize = DigPrize.Coins;
                r.Coins = rng.Range(_cfg.DigCoinsMin, _cfg.DigCoinsMax + 1);
            }
            if (r.Coins > 0) _wallet?.Add(r.Coins, "đào kho báu");
            Changed();
            _bus.Publish(new TreasureDug(r.Prize));
            return r;
        }

        // ------------------------------------------------------------------ công cụ test (bảng DEV)

        /// <summary>Coi như hôm qua mới mở game (để thử sang ngày mới: chuỗi +1, bảng điểm danh tự mở lại, điểm đào mới, túi bánh cối xay gió mới).</summary>
        public void StartNewDayForDebug()
        {
            DailyData d = Data;
            if (d == null) return;
            string yesterday = GameDay.Key(GameDay.Parse(Today) - 1);
            d.Day = yesterday;
            d.LastLoginDay = yesterday;
            d.ShownDay = null;
            if (d.WindmillDay != null) d.WindmillDay = yesterday;   // túi bánh hôm nay đã ăn: coi như ăn hôm qua
            _spotsDay = null;
            EnsureToday();
        }

        // ------------------------------------------------------------------

        private void Changed()
        {
            _pets.Save();
            _bus.Publish(new DailyChanged());
        }

        private static DigResult Fail(string reason) => new DigResult { Ok = false, Reason = reason };

        /// <summary>Sang ngày mới (hoặc lần đầu): cập nhật chuỗi mở game, ra điểm đào mới.</summary>
        private void EnsureToday()
        {
            DailyData d = Data;
            if (d == null) return;
            string today = DayKey(_time.UtcNow);
            bool changed = false;
            if (d.Salt == 0)
            {
                d.Salt = (uint)Guid.NewGuid().GetHashCode() | 1U;   // riêng mỗi người chơi; khác 0
                changed = true;
            }
            if (d.LastLoginDay != today)
            {
                d.Streak = NextStreak(d.Streak, d.LastLoginDay, today, _cfg.StreakStepBackPerMissedDay);
                d.LastLoginDay = today;
                d.GiftClaimed = false;
                changed = true;
            }
            if (d.Day != today)
            {
                d.Day = today;
                d.Dug.Clear();
                changed = true;
            }
            if (_spotsDay != today)
            {
                _spotsDay = today;
                RollSpots(today, d.Salt);
            }
            if (!changed) return;
            _pets.Save();
            _bus.Publish(new DailyChanged());
        }

        private void RollSpots(string day, uint salt)
        {
            _spots.Clear();
            var pool = new List<Vector2>(_layout.DigSpots);
            var rng = new SeededRandom(Hash(day) ^ salt, 17UL);
            for (int i = 0; i < _cfg.DigSpotsPerDay && pool.Count > 0; i++)
            {
                int k = rng.Next(pool.Count);
                _spots.Add(pool[k]);
                pool.RemoveAt(k);
            }
        }

        /// <summary>
        /// Chuỗi ngày hôm nay: mở liên tiếp thì +1; lỡ N ngày thì lùi N × stepBack bậc so với chuỗi cũ (ít nhất 1); stepBack = 0
        /// hoặc chưa mở bao giờ thì về 1.
        /// </summary>
        public static int NextStreak(int streak, string lastDay, string today, int stepBack)
        {
            if (string.IsNullOrEmpty(lastDay) || streak <= 0) return 1;
            if (!DateTime.TryParseExact(lastDay, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime last) ||
                !DateTime.TryParseExact(today, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime now)) return 1;
            int gap = (int)Math.Round((now - last).TotalDays);
            if (gap <= 0) return streak;
            if (gap == 1) return streak + 1;
            if (stepBack <= 0) return 1;
            return Math.Max(1, streak - (gap - 1) * stepBack);
        }

        private string DayKey(DateTime utc) => _toLocal(utc).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);

        /// <summary>FNV-1a 32 bit (cố định trên mọi máy, khác string.GetHashCode).</summary>
        private static uint Hash(string s)
        {
            uint h = 2166136261U;
            foreach (char c in s)
            {
                h ^= c;
                h *= 16777619U;
            }
            return h;
        }
    }
}
