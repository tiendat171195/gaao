using System;
using System.Collections.Generic;
using PawFit.Core;
using PawFit.Pet;

namespace PawFit.Garden
{
    /// <summary>Số liệu sổ kỷ niệm + sinh nhật — GDD G29 (chỉnh ở đây, không phải sửa code).</summary>
    public sealed class MemoryConfig
    {
        /// <summary>Mốc sinh nhật (số ngày tuổi) + quà mừng (Coin) của từng mốc.</summary>
        public int[] BirthdayDays = { 7, 14, 30, 50, 100, 200, 365 };
        public int[] BirthdayCoins = { 20, 30, 50, 50, 100, 150, 300 };

        /// <summary>Sinh nhật bé vui hẳn lên.</summary>
        public float BirthdayMood = 15f;
    }

    /// <summary>Hôm nay là sinh nhật bé (tròn `Days` ngày tuổi). Coins = quà mừng đã cộng vào ví.</summary>
    public readonly struct PetBirthday
    {
        public readonly int Days;
        public readonly int Coins;

        public PetBirthday(int days, int coins)
        {
            Days = days;
            Coins = coins;
        }
    }

    /// <summary>
    /// Sổ kỷ niệm của bé (Phase 12.3, C# thuần): tự ghi những lần đầu tiên (bữa ăn, lần tắm, vuốt ve, ru ngủ, chơi đồ chơi,
    /// quả vườn đầu tiên), lúc lên cấp tình thân, lớn lên, phát hiện món khoái, thuộc trò, khỏi ốm, thắng trận đầu, sinh nhật.
    /// Đi dạo tự ghi kỷ niệm riêng (bạn mới, hoa mới, nơi mới) qua <see cref="MemoryLog.Record"/>.
    /// Sinh nhật (tròn 1 tuần, 2 tuần, 1 tháng...): quà Coin + bé vui. Bé mất thì sổ theo bé lên bia mộ.
    /// </summary>
    public sealed class MemoryService : IDisposable
    {
        private readonly PetService _pets;
        private readonly ITimeProvider _time;
        private readonly EventBus _bus;
        private readonly ICoinWallet _wallet;
        private readonly MemoryConfig _cfg;
        private readonly ILog _log;
        private readonly List<IDisposable> _subs = new List<IDisposable>();
        private bool _checking;

        public MemoryService(PetService pets, ITimeProvider time, EventBus bus, ICoinWallet wallet = null, MemoryConfig cfg = null, ILog log = null)
        {
            _pets = pets ?? throw new ArgumentNullException(nameof(pets));
            _time = time ?? throw new ArgumentNullException(nameof(time));
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
            _wallet = wallet;
            _cfg = cfg ?? new MemoryConfig();
            _log = log;
            _subs.Add(bus.Subscribe<CareDone>(OnCare));
            _subs.Add(bus.Subscribe<PlayDone>(e =>
            {
                ToyKind toy = BondService.ToyOf(e.Kind);
                if (toy != ToyKind.None && !MemoryLog.Has(_pets.Bond, MemoryKind.FirstPlay)) Record(MemoryKind.FirstPlay, (int)toy);
            }));
            _subs.Add(bus.Subscribe<FruitEaten>(e =>
            {
                if (!MemoryLog.Has(_pets.Bond, MemoryKind.FirstFruit)) Record(MemoryKind.FirstFruit, (int)e.Kind);
            }));
            _subs.Add(bus.Subscribe<DishEaten>(e =>   // Phase 13.4: món đầu tiên bạn nấu cho bé
            {
                if (!MemoryLog.Has(_pets.Bond, MemoryKind.FirstDish)) Record(MemoryKind.FirstDish, (int)e.Kind);
            }));
            _subs.Add(bus.Subscribe<FavoriteFound>(e =>
            {
                // món khoái lộ ra ngay lần đầu ăn quả / chơi đồ chơi: ghi "lần đầu" trước cho sổ đọc xuôi
                if (e.Kind == FavoriteKind.Fruit && !MemoryLog.Has(_pets.Bond, MemoryKind.FirstFruit)) Record(MemoryKind.FirstFruit, e.Value);
                if (e.Kind == FavoriteKind.Toy && !MemoryLog.Has(_pets.Bond, MemoryKind.FirstPlay)) Record(MemoryKind.FirstPlay, e.Value);
                if (e.Kind == FavoriteKind.Dish && !MemoryLog.Has(_pets.Bond, MemoryKind.FirstDish)) Record(MemoryKind.FirstDish, e.Value);
                Record(e.Kind == FavoriteKind.Fruit ? MemoryKind.FavoriteFruit : e.Kind == FavoriteKind.Toy ? MemoryKind.FavoriteToy : MemoryKind.FavoriteDish,
                       e.Value, null, true);
            }));
            _subs.Add(bus.Subscribe<BondLevelUp>(e => Record(MemoryKind.BondLevel, e.Level, null, true)));
            _subs.Add(bus.Subscribe<TrickLearned>(e => Record(MemoryKind.TrickLearned, (int)e.Kind, null, true)));
            _subs.Add(bus.Subscribe<PetEvolved>(e =>
                Record(MemoryKind.Evolved, (int)e.To, e.To >= EvolutionStage.Adult ? FormName(e.Form) : null, true)));
            _subs.Add(bus.Subscribe<PetHealthChanged>(e =>
            {
                if (e.Change == HealthChange.Cured) Record(MemoryKind.Recovered);
            }));
            _subs.Add(bus.Subscribe<BattleEnded>(e =>
            {
                if (e.Won && e.Mode != 0 && !MemoryLog.Has(_pets.Bond, MemoryKind.FirstWin)) Record(MemoryKind.FirstWin);
            }));
            _subs.Add(bus.Subscribe<PetNeedsChanged>(e => CheckBirthday()));
            _subs.Add(bus.Subscribe<PetLoaded>(e => CheckBirthday()));
        }

        public MemoryConfig Config => _cfg;

        /// <summary>Sổ kỷ niệm của bé đang sống, cũ trước mới sau (rỗng nếu không có thú).</summary>
        public IReadOnlyList<MemoryEntry> Entries
        {
            get
            {
                BondData b = _pets.Bond;
                return b?.Memories != null ? (IReadOnlyList<MemoryEntry>)b.Memories : Array.Empty<MemoryEntry>();
            }
        }

        public int Count => Entries.Count;

        /// <summary>Câu của 1 dòng kỷ niệm (tên bé đang sống).</summary>
        public string Text(MemoryEntry e) => MemoryLog.Text(e, _pets.Current?.Name);

        /// <summary>Mốc sinh nhật kế tiếp (số ngày tuổi) + còn bao nhiêu ngày. Hết mốc: -1.</summary>
        public int NextBirthday(out double daysLeft)
        {
            daysLeft = 0;
            PetData p = _pets.Current;
            if (p == null) return -1;
            double age = p.AgeDays(_time.UtcNow);
            foreach (int d in _cfg.BirthdayDays)
            {
                if (d <= age) continue;
                daysLeft = d - age;
                return d;
            }
            return -1;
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
                case CareKind.Feed: Record(MemoryKind.FirstFeed, 0, null, true); break;
                case CareKind.Bathe: Record(MemoryKind.FirstBath, 0, null, true); break;
                case CareKind.Pet: Record(MemoryKind.FirstCuddle, 0, null, true); break;
                case CareKind.Sleep: Record(MemoryKind.FirstSleep, 0, null, true); break;
            }
        }

        private MemoryEntry Record(MemoryKind kind, int value = 0, string extra = null, bool once = false)
        {
            MemoryEntry e = MemoryLog.Record(_pets, _bus, _time.UtcNow, kind, value, extra, once);
            if (e != null) _log?.Info("[PawFit] Kỷ niệm mới: " + Text(e));
            return e;
        }

        /// <summary>
        /// Qua mốc sinh nhật: ghi kỷ niệm (đúng ngày tròn tuổi). Qua nhiều mốc 1 lúc (tắt app lâu, bé nuôi từ trước Phase 12)
        /// thì chỉ mừng + tặng quà mốc gần nhất, các mốc cũ chỉ ghi vào sổ.
        /// </summary>
        private void CheckBirthday()
        {
            PetData p = _pets.Current;
            BondData b = _pets.Bond;
            if (p == null || b == null || _checking) return;
            double age = p.AgeDays(_time.UtcNow);
            int last = -1;
            for (int i = 0; i < _cfg.BirthdayDays.Length; i++)
                if (_cfg.BirthdayDays[i] <= age && _cfg.BirthdayDays[i] > b.BirthdayDays) last = i;
            if (last < 0) return;
            _checking = true;   // Care() bên dưới lại phát PetNeedsChanged
            try
            {
                MemoryEntry newest = null;
                for (int i = 0; i <= last; i++)
                {
                    int days = _cfg.BirthdayDays[i];
                    if (days <= b.BirthdayDays) continue;
                    newest = MemoryLog.Add(b, MemoryKind.Birthday, p.BornAtUtc.AddDays(days), days);
                }
                int d = _cfg.BirthdayDays[last];
                b.BirthdayDays = d;
                int coins = last < _cfg.BirthdayCoins.Length ? _cfg.BirthdayCoins[last] : 0;
                if (coins > 0) _wallet?.Add(coins, "sinh nhật bé");
                _pets.Care(NeedType.Mood, _cfg.BirthdayMood);
                _pets.Save();
                _log?.Info("[PawFit] Sinh nhật '" + p.Name + "': tròn " + MemoryLog.AgeText(d));
                if (newest != null) _bus.Publish(new MemoryAdded(newest));
                _bus.Publish(new PetBirthday(d, coins));
            }
            finally
            {
                _checking = false;
            }
        }

        private static string FormName(AdultForm f)
        {
            switch (f)
            {
                case AdultForm.Fire: return "Lửa";
                case AdultForm.Water: return "Nước";
                case AdultForm.Light: return "Ánh Sáng";
                case AdultForm.Steel: return "Thép";
                case AdultForm.Shadow: return "Bóng Tối";
                default: return null;
            }
        }
    }
}
