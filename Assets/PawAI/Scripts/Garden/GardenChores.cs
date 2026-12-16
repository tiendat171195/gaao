using System;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Garden
{
    public sealed class ChoreConfig
    {
        /// <summary>Luống khô chờ bấy nhiêu giây thì bé (chưa quen) mới để ý ra tưới; bé quen tưới giờ này thì ra ngay.</summary>
        public float DryNoticeSeconds = 150f;

        /// <summary>Tưới xong (hoặc vừa bắt sâu) nghỉ bấy nhiêu giây mới làm việc vườn tiếp.</summary>
        public float WaterGapSeconds = 90f;
        public float BugGapSeconds = 45f;

        /// <summary>Có sâu thì bé để ý sau bấy nhiêu giây (bạn chạm bắt trước cũng được).</summary>
        public float BugNoticeSeconds = 20f;

        /// <summary>Bé mệt / đói dưới mức này thì không làm việc vườn (vệ sinh thì vẫn đi).</summary>
        public float MinEnergy = 18f;
        public float MinSatiety = 15f;

        /// <summary>Đã ra hồ uống (hoặc bị gọi đi giữa chừng) thì bấy nhiêu giây sau mới nhận việc đi uống nữa.</summary>
        public float DrinkGapSeconds = 45f;
    }

    /// <summary>
    /// Việc bé tự làm trong vườn (16/12, Dat): đi vệ sinh khi buồn (gấp nhất), khát thì ra hồ uống nước, bắt sâu đang gặm rau, ngậm lá sen ra ao múc nước tưới luống khô.
    /// Bé quen làm việc vườn vào giờ này (nếp quen trong bộ não) thì để ý sớm hơn. HabitService hỏi qua `Next` mỗi lần bé rảnh tự quyết việc.
    /// Thuần C#, không Unity.
    /// </summary>
    public sealed class GardenChores
    {
        private readonly FarmService _farm;
        private readonly PetService _pets;
        private readonly ChoreConfig _cfg;
        private float _dryFor, _bugFor, _waterGap, _bugGap, _pestRoll, _drinkGap;
        private readonly Random _rng = new Random();

        public GardenChores(FarmService farm, PetService pets, ChoreConfig cfg = null)
        {
            _farm = farm;
            _pets = pets;
            _cfg = cfg ?? new ChoreConfig();
        }

        public ChoreConfig Config => _cfg;

        /// <summary>Bé quen làm tập tính này giờ này chưa (0..1). Bootstrap gắn InstinctService.HabitPull.</summary>
        public Func<HabitKind, float> Learned { get; set; }

        /// <summary>Bé đang buồn đi vệ sinh (ToiletService). null = chưa có.</summary>
        public Func<bool> NeedsToilet { get; set; }

        /// <summary>Bé đang khát (MealService.Thirsty, Dat 16/12): ra bờ hồ uống nước. null = chưa có.</summary>
        public Func<bool> NeedsDrink { get; set; }

        /// <summary>Trời đang mưa: mưa tưới hộ rồi, không ra ao múc nước.</summary>
        public Func<bool> Raining { get; set; }

        /// <summary>Số ngẫu nhiên 0..1 cho sâu bò tới (test gắn số cố định).</summary>
        public Func<double> Roll { get; set; }

        /// <summary>Đang ở vườn (sâu chỉ bò tới lúc bạn mở vườn, đi săn / tắt app thì không).</summary>
        public Func<bool> InGarden { get; set; }

        /// <summary>Cứ bấy nhiêu giây lại xem có sâu bò tới không.</summary>
        public const float PestRollSeconds = 60f;

        public void Tick(float dt)
        {
            if (dt <= 0f) return;
            _waterGap = Math.Max(0f, _waterGap - dt);
            _bugGap = Math.Max(0f, _bugGap - dt);
            _drinkGap = Math.Max(0f, _drinkGap - dt);
            _dryFor = _farm != null && _farm.DryPlot() >= 0 ? _dryFor + dt : 0f;
            _bugFor = _farm != null && _farm.PestPlot >= 0 ? _bugFor + dt : 0f;
            if (_farm == null || !(InGarden?.Invoke() ?? true)) return;
            _pestRoll += dt;
            if (_pestRoll < PestRollSeconds) return;
            if (!(Raining?.Invoke() ?? false)) _farm.RollPests(_pestRoll / 3600.0, Roll ?? _rng.NextDouble);   // mưa: sâu trốn
            _pestRoll = 0f;
        }

        /// <summary>Việc nên làm ngay (None = không có). Trả về việc nào là coi như bé đã nhận việc đó (đặt giãn cách).</summary>
        public HabitKind Next()
        {
            if (_pets == null || !_pets.HasPet) return HabitKind.None;
            PetData p = _pets.Current;
            if (p.IsSleeping) return HabitKind.None;
            if (NeedsToilet?.Invoke() ?? false) return HabitKind.Toilet;
            if (_drinkGap <= 0f && (NeedsDrink?.Invoke() ?? false))   // khát: đi uống trước việc vườn (ốm cũng vẫn uống)
            {
                _drinkGap = _cfg.DrinkGapSeconds;
                return HabitKind.Drink;
            }
            if (_farm == null || HealthRules.IsIll(p.Health.Stage) || p.Needs.Energy < _cfg.MinEnergy || p.Needs.Satiety < _cfg.MinSatiety) return HabitKind.None;
            if (_bugGap <= 0f && _bugFor >= _cfg.BugNoticeSeconds * (1f - 0.8f * Pull(HabitKind.CatchBug)))
            {
                _bugGap = _cfg.BugGapSeconds;
                return HabitKind.CatchBug;
            }
            if (!(Raining?.Invoke() ?? false) && _waterGap <= 0f && _dryFor >= _cfg.DryNoticeSeconds * (1f - 0.9f * Pull(HabitKind.WaterCrops)))
            {
                _waterGap = _cfg.WaterGapSeconds;
                return HabitKind.WaterCrops;
            }
            return HabitKind.None;
        }

        /// <summary>Bạn bảo bé đi tưới / bé vừa làm xong: nghỉ giãn cách như vừa tự làm.</summary>
        public void Did(HabitKind k)
        {
            if (k == HabitKind.WaterCrops) _waterGap = _cfg.WaterGapSeconds;
            else if (k == HabitKind.CatchBug) _bugGap = _cfg.BugGapSeconds;
            else if (k == HabitKind.Drink) _drinkGap = _cfg.DrinkGapSeconds;
        }

        private float Pull(HabitKind k) => Math.Max(0f, Math.Min(1f, Learned?.Invoke(k) ?? 0f));
    }
}
