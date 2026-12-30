using System;
using System.Collections.Generic;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Battle
{
    /// <summary>Kết quả 1 trận tháp sau khi ghi tiến độ: sao, Coin (tách từng khoản cho thẻ kết quả), rương, danh hiệu.</summary>
    public sealed class TowerResult
    {
        public int Floor;
        public bool Won;

        /// <summary>Sao trận này (0..3) / tốt nhất của tầng sau trận / số sao mới thêm.</summary>
        public int Stars, BestStars, NewStars;
        public bool FirstClear;

        /// <summary>Tổng Coin đã cộng vào ví (= các khoản dưới cộng lại).</summary>
        public int Coins;
        public int FloorCoins, TrialCoins, BossChest, StarChest;

        /// <summary>Tầng thử thách: trận này đạt điều kiện / lần đầu đạt.</summary>
        public bool TrialMet, TrialNew;

        /// <summary>Đánh lại tầng đã đủ sao: hôm nay hết lượt có thưởng.</summary>
        public bool RepeatCapped;

        /// <summary>Vừa hạ boss lần đầu: danh hiệu mới + mở chủ đề kế (-1 = không).</summary>
        public string Title;
        public int UnlockedBlock = -1;

        /// <summary>Tầng kế tiếp đánh được (nút "Tầng tiếp"), -1 = không có.</summary>
        public int Next = -1;
    }

    /// <summary>
    /// Leo tháp (GDD G53, C# thuần): tiến độ 100 tầng (sao, thử thách, rương khối, danh hiệu), điều kiện vào trận, chỉ số đối thủ, thưởng.
    /// Tầng 1 luôn mở; tầng sau mở khi tầng trước đã thắng. Thua đánh lại thoải mái, không tốn năng lượng; Coin chủ yếu ở lần đầu qua tầng,
    /// sao mới, thử thách và rương. Đánh lại tầng đã đủ sao chỉ được ít Coin, tối đa RepeatPerDay lần mỗi ngày.
    /// </summary>
    public sealed class TowerService
    {
        private readonly PetService _pets;
        private readonly EvolutionService _evo;
        private readonly HealthService _health;
        private readonly ICoinWallet _wallet;
        private readonly ITimeProvider _time;
        private readonly EventBus _bus;
        private readonly Func<DateTime, DateTime> _toLocal;

        public TowerService(PetService pets, EvolutionService evo, HealthService health, ICoinWallet wallet = null, ITimeProvider time = null,
                            EventBus bus = null, Func<DateTime, DateTime> toLocal = null)
        {
            _pets = pets ?? throw new ArgumentNullException(nameof(pets));
            _evo = evo ?? throw new ArgumentNullException(nameof(evo));
            _health = health;
            _wallet = wallet;
            _time = time ?? new SystemTimeProvider();
            _bus = bus;
            _toLocal = toLocal ?? (utc => utc.ToLocalTime());
        }

        public TowerConfig Config => TowerBook.Config;

        private TowerData Data => _pets.Tower;

        // ------------------------------------------------------------------ tiến độ

        public int StarsOf(int floor)
        {
            TowerData d = Data;
            return d != null && floor >= 1 && floor <= d.Stars.Count ? Math.Max(0, Math.Min(3, d.Stars[floor - 1])) : 0;
        }

        public bool Cleared(int floor) => StarsOf(floor) > 0;

        public bool TrialDone(int floor)
        {
            TowerData d = Data;
            return d != null && floor >= 1 && floor <= d.Trials.Count && d.Trials[floor - 1] > 0;
        }

        /// <summary>Tầng 1 luôn mở; tầng sau mở khi tầng trước đã thắng.</summary>
        public bool IsUnlocked(int floor) => floor >= 1 && floor <= TowerConfig.Floors && (floor == 1 || Cleared(floor - 1));

        /// <summary>Tầng cao nhất đã qua (0 = chưa qua tầng nào).</summary>
        public int Highest
        {
            get
            {
                int h = 0;
                for (int n = 1; n <= TowerConfig.Floors && Cleared(n); n++) h = n;
                return h;
            }
        }

        /// <summary>Tầng nên đánh tiếp: tầng đã mở đầu tiên chưa qua; qua hết thì tầng 100.</summary>
        public int NextFloor => Math.Min(TowerConfig.Floors, Highest + 1);

        public int TotalStars
        {
            get
            {
                int s = 0;
                for (int n = 1; n <= TowerConfig.Floors; n++) s += StarsOf(n);
                return s;
            }
        }

        public int BlockStars(int block)
        {
            int s = 0;
            for (int k = 1; k <= TowerConfig.BlockSize; k++) s += StarsOf(block * TowerConfig.BlockSize + k);
            return s;
        }

        public bool BossChestTaken(int block) => (ChestBits(block) & 1) != 0;
        public bool StarChestTaken(int block) => (ChestBits(block) & 2) != 0;

        private int ChestBits(int block)
        {
            TowerData d = Data;
            return d != null && block >= 0 && block < d.Chests.Count ? d.Chests[block] : 0;
        }

        public int BossChestCoins(int block) => Config.BossChest + Config.BossChestPerBlock * block;
        public int StarChestCoins(int block) => Config.StarChest + Config.StarChestPerBlock * block;

        /// <summary>Danh hiệu khi hạ boss khối này.</summary>
        public static string TitleName(int block) =>
            block >= 0 && block < TowerBook.Themes.Count ? "Kẻ chinh phục " + TowerBook.Themes[block].Name : null;

        /// <summary>Danh hiệu đang đeo (null = chưa có).</summary>
        public string Title
        {
            get
            {
                TowerData d = Data;
                return d != null && d.Title >= 0 && BossChestTaken(d.Title) ? TitleName(d.Title) : null;
            }
        }

        /// <summary>Đổi danh hiệu đang đeo (chỉ khối đã hạ boss).</summary>
        public bool SetTitle(int block)
        {
            TowerData d = Data;
            if (d == null || !BossChestTaken(block)) return false;
            d.Title = block;
            _pets.Save();
            return true;
        }

        /// <summary>Hôm nay còn bao nhiêu lần đánh lại có thưởng.</summary>
        public int RepeatsLeftToday
        {
            get
            {
                TowerData d = Data;
                if (d == null) return 0;
                return d.RepeatDay == Today ? Math.Max(0, Config.RepeatPerDay - d.RepeatCount) : Config.RepeatPerDay;
            }
        }

        private int Today => (int)(_toLocal(_time.UtcNow).Date - new DateTime(2000, 1, 1)).TotalDays;

        // ------------------------------------------------------------------ vào trận

        /// <summary>Đánh được tầng này không: đã mở + bé khỏe, thức (tháp không tốn năng lượng).</summary>
        public bool CanStart(int floor, out string reason)
        {
            reason = null;
            if (floor < 1 || floor > TowerConfig.Floors) reason = "không có tầng này";
            else if (!IsUnlocked(floor)) reason = "chưa mở: thắng tầng " + (floor - 1) + " đã";
            else if (_health != null && !BattleSession.CanStart(_pets, _health, out string why)) reason = _pets.HasPet ? "bé " + why : "chưa có bé";
            else if (!_pets.HasPet) reason = "chưa có bé";
            return reason == null;
        }

        /// <summary>Chỉ số chuẩn của đối thủ tầng này (trước hệ số riêng của quái / boss): thú chuẩn của giai đoạn tầng × hệ số tầng.</summary>
        public PetStats FoeStats(int floor) => FoeStatsFor(TowerBook.Get(floor), _pets.Config.Stats);

        /// <summary>Chỉ số chuẩn của đối thủ tầng `f` (tĩnh: Tools/TowerBalance dùng chung).</summary>
        public static PetStats FoeStatsFor(TowerFloor f, StatsConfig c)
        {
            // không cộng chỉ số dạng hệ (dạng Nước +SPD, Lửa +ATK làm vài tầng khó vọt) — hệ chỉ đổi bộ chiêu
            // 30/12: bé mình có điểm tập cộng vào chỉ số nên đối thủ cũng mạnh như bé được nuôi vừa phải (StatsConfig.TrainingNormal)
            PetStats p = StatsRules.Normal(f.Stage, AdultForm.None, c);
            p.Hp *= f.StatFactor * f.HpFactor;   // tốc độ không nhân: SPD đổi nhịp đánh, làm trận nhạy quá (đo bằng Tools/TowerBalance)
            p.Atk *= f.StatFactor;
            p.Def *= f.StatFactor;
            p.Power = StatsRules.Power(p, c);
            return p;
        }

        /// <summary>Bộ chiêu bé mang vào tháp: 6 chiêu đã chọn (App nối AdventureService.DuelKit). null = bộ gốc theo tuổi.</summary>
        public Func<BattleKit> MyKit { get; set; }

        /// <summary>Dựng trận tầng `floor` với bé hiện tại (chỉ số + bộ chiêu theo hệ / giai đoạn / loài).</summary>
        public TowerFight BuildFight(int floor, ulong seed, DuelConfig cfg = null) =>
            TowerFights.Build(TowerBook.Get(floor), HunterStats.From(_evo.Stats), MyKit?.Invoke() ?? BattleSession.KitOf(_evo), FoeStats(floor), seed, cfg,
                              TowerBook.Config, Features.AllSpecies);

        /// <summary>Lực chiến của bé khỏe mạnh, nuôi vừa phải, đúng giai đoạn của tầng, cùng dạng hệ với bé hiện tại (dạng hệ không làm nhãn nhảy).</summary>
        private float StandardPower(TowerFloor f) => StatsRules.Normal(f.Stage, _evo.Form, _pets.Config.Stats).Power;

        /// <summary>Lực chiến đề nghị (thẻ tầng): đủ mức này thì tầng ít nhất là "Vừa sức" với bé (<see cref="TowerOdds"/>).</summary>
        public float RecommendedPower(int floor) => StandardPower(TowerBook.Get(floor)) * TowerOdds.RecommendedRatio(floor);

        /// <summary>Cửa thắng ước tính của bé hiện tại ở tầng (0..1), tay nghề người chơi vừa phải.</summary>
        public float WinChance(int floor) => TowerOdds.Chance(floor, _evo.Stats.Power / StandardPower(TowerBook.Get(floor)));

        /// <summary>Độ khó so với bé hiện tại: theo cửa thắng đo được, không chỉ so lực chiến (trùm và tầng khắc hệ khó hơn số trên giấy).</summary>
        public AdventureDifficulty DifficultyOf(int floor) => TowerOdds.Difficulty(WinChance(floor));

        // ------------------------------------------------------------------ hết trận

        /// <summary>Sao: thắng = 1, còn ≥ TwoStarHp máu thêm 1, thắng trong TimeTarget giây thêm 1.</summary>
        public static int StarsFor(TowerFloor f, bool won, float hpLeft01, float seconds, TowerConfig c = null)
        {
            if (!won) return 0;
            c = c ?? TowerBook.Config;
            return 1 + (TowerGoals.Met(f, TowerGoalKind.KeepHp, hpLeft01, seconds, false, c) ? 1 : 0) + (TowerGoals.Met(f, TowerGoalKind.Fast, hpLeft01, seconds, false, c) ? 1 : 0);
        }

        public static bool TrialMet(TowerFloor f, bool won, float hpLeft01, float seconds, bool usedGuard, TowerConfig c = null)
        {
            if (!won || f.Trial == TowerTrial.None) return false;
            c = c ?? TowerBook.Config;
            switch (f.Trial)
            {
                case TowerTrial.Fast: return seconds <= c.TrialFastSeconds + 1e-3f;
                case TowerTrial.KeepHp: return hpLeft01 >= c.TrialKeepHp - 1e-4f;
                case TowerTrial.NoGuard: return !usedGuard;
                default: return false;
            }
        }

        /// <summary>Ghi kết quả 1 trận: sao, Coin (lần đầu / sao mới / thử thách / đánh lại), rương boss + danh hiệu, rương sao; lưu file.</summary>
        public TowerResult Complete(int floor, bool won, float hpLeft01, float seconds, bool usedGuard)
        {
            if (floor < 1 || floor > TowerConfig.Floors) throw new ArgumentOutOfRangeException(nameof(floor));
            TowerData d = Data ?? throw new InvalidOperationException("Chưa nạp file lưu");
            TowerConfig c = Config;
            TowerFloor f = TowerBook.Get(floor);
            int before = StarsOf(floor);
            int stars = StarsFor(f, won, hpLeft01, seconds, c);
            var r = new TowerResult { Floor = floor, Won = won, Stars = stars, BestStars = Math.Max(before, stars) };
            if (!won)
            {
                d.Losses++;
                _pets.Save();
                r.Next = -1;
                return r;
            }
            d.Wins++;
            while (d.Stars.Count < floor) d.Stars.Add(0);
            d.Stars[floor - 1] = r.BestStars;
            r.NewStars = Math.Max(0, stars - before);
            r.FirstClear = before == 0;

            float coins = 0f;
            if (r.FirstClear) coins += f.Coins;
            int extra = r.FirstClear ? Math.Max(0, stars - 1) : r.NewStars;
            coins += extra * c.NewStarCoins * f.Coins;
            if (r.NewStars == 0)   // đánh lại: ít Coin, có giới hạn mỗi ngày
            {
                int today = Today;
                if (d.RepeatDay != today)
                {
                    d.RepeatDay = today;
                    d.RepeatCount = 0;
                }
                if (d.RepeatCount < c.RepeatPerDay)
                {
                    d.RepeatCount++;
                    coins = 1 + floor / Math.Max(1, c.RepeatPer);
                }
                else
                {
                    coins = 0f;
                    r.RepeatCapped = true;
                }
            }
            r.FloorCoins = (int)Math.Round(coins);

            r.TrialMet = TrialMet(f, won, hpLeft01, seconds, usedGuard, c);
            if (r.TrialMet && !TrialDone(floor))
            {
                while (d.Trials.Count < floor) d.Trials.Add(0);
                d.Trials[floor - 1] = 1;
                r.TrialNew = true;
                r.TrialCoins = (int)Math.Round(c.TrialCoins * f.Coins);
            }

            int block = f.Block;
            while (d.Chests.Count <= block) d.Chests.Add(0);
            if (f.Boss && !BossChestTaken(block))
            {
                d.Chests[block] |= 1;
                r.BossChest = BossChestCoins(block);
                r.Title = TitleName(block);
                if (d.Title < block) d.Title = block;   // đeo luôn danh hiệu mới nhất
                if (block + 1 < TowerBook.Themes.Count) r.UnlockedBlock = block + 1;
            }
            if (!StarChestTaken(block) && BlockStars(block) >= c.StarChestNeed)
            {
                d.Chests[block] |= 2;
                r.StarChest = StarChestCoins(block);
            }

            r.Coins = r.FloorCoins + r.TrialCoins + r.BossChest + r.StarChest;
            if (_wallet != null && r.Coins > 0) _wallet.Add(r.Coins, "leo tháp " + f.Code);
            else if (_wallet == null)
            {
                r.Coins = 0;
                r.FloorCoins = r.TrialCoins = r.BossChest = r.StarChest = 0;
            }
            r.Next = floor < TowerConfig.Floors ? floor + 1 : -1;
            _pets.Save();
            _bus?.Publish(new TowerWon(floor, stars, r.NewStars, r.FirstClear));
            return r;
        }

        /// <summary>Công cụ test (bảng DEV): qua sẵn `floors` tầng đầu (mỗi tầng `stars` sao), 0 = xóa tiến độ.</summary>
        public void SetAllForDebug(int floors, int stars = 1)
        {
            TowerData d = Data;
            if (d == null) return;
            d.Stars.Clear();
            d.Trials.Clear();
            d.Chests.Clear();
            d.Title = -1;
            for (int n = 1; n <= Math.Min(TowerConfig.Floors, floors); n++) d.Stars.Add(Math.Max(1, Math.Min(3, stars)));
            _pets.Save();
        }
    }
}
