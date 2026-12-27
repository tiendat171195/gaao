using System;
using System.Collections.Generic;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Pet;

namespace PawAI.Economy
{
    /// <summary>1 kiểu người chơi để mô phỏng kinh tế (số lần làm mỗi việc trong 1 ngày).</summary>
    public sealed class PlayerProfile
    {
        public string Name;

        /// <summary>Số giờ mở app mỗi ngày (bé hao nhu cầu đủ tốc độ lúc bạn ở đây, còn lại hao một nửa vì bé ngủ nhiều).</summary>
        public float PresentHours;

        /// <summary>Phần nhiệm vụ ngày battle pass làm xong (0..1 của 3 việc) + xác suất xong cả 3 (điểm thưởng thêm) + phần nhiệm vụ tuần làm xong.</summary>
        public float QuestRate, AllDoneRate, WeeklyRate;

        /// <summary>Có mua VIP battle pass không.</summary>
        public bool Vip;

        /// <summary>Điểm battle pass trung bình mỗi ngày.</summary>
        public float PassPointsPerDay => PassConfig.DailyCount * PassConfig.DailyPoints * QuestRate + PassConfig.AllDonePoints * AllDoneRate + PassConfig.WeeklyCount * PassConfig.WeeklyPoints * WeeklyRate / 7f;

        public int DigSpots, Ads, HuntRepeats, Fights;
        public float Wishes;

        /// <summary>Màn thám hiểm mới qua mỗi ngày (thưởng lần đầu), tới khi hết 100 màn.</summary>
        public float NewStagesPerDay;

        /// <summary>Tầng tháp mới qua mỗi ngày (chặn theo giai đoạn của bé), số sao trung bình mỗi tầng, trận 1vs1 thắng mỗi ngày (từ Teen).</summary>
        public float TowerFloorsPerDay, TowerStars = 2f, PvpWins;

        /// <summary>Tỉ lệ chọn món ở khay: hạt, cá, táo, sữa, pate (cộng lại = 1).</summary>
        public float[] FoodMix;

        /// <summary>Bữa thêm ngoài lượng no cần (cho ăn để làm nhiệm vụ "cho ăn 3 lần", lấy lòng bé, món khoái).</summary>
        public float ExtraMeals;

        /// <summary>Gói hạt giống MUA mỗi ngày khi quầy bán hạt (Features.SeedShop). Hạt nhặt khi săn + bé tặng tính riêng từ tỉ lệ rơi thật.</summary>
        public float SeedPacksPerDay;

        /// <summary>Chăm luống được bấy nhiêu phần (0..1): đất khô thì cây gần như đứng lại, vào game 1 lần / ngày thì luống ẩm chừng nửa ngày.</summary>
        public float FarmCare = 1f;

        /// <summary>Thuốc bổ / đồ chơi 1 lần: số lần dùng mỗi ngày.</summary>
        public float VitaminsPerDay, DrinksPerDay, SmallFireworksPerDay, BigFireworksPerDay, LanternsPerDay;

        /// <summary>Ngày bé lớn Child / Teen / Adult / Ultimate (giờ lớn có thưởng: chăm nhiều lớn sớm hơn).</summary>
        public int[] EvolveDays;

        /// <summary>Sắm đồ lâu dài (phụ kiện, trang trí, đồ chơi) khi ví còn dư ≥ giá + khoản này.</summary>
        public int Reserve = 80;

        public static PlayerProfile Casual => new PlayerProfile
        {
            Name = "Chơi ít (1 lần/ngày)", PresentHours = 0.15f, QuestRate = 0.5f, AllDoneRate = 0.1f, WeeklyRate = 0.4f, DigSpots = 1, Ads = 0,
            HuntRepeats = 1, Fights = 1, Wishes = 0.3f, NewStagesPerDay = 0.8f, FoodMix = new[] { 0.8f, 0f, 0.1f, 0.1f, 0f },
            SeedPacksPerDay = 0f, FarmCare = 0.5f, ExtraMeals = 0.2f, TowerFloorsPerDay = 0.4f, TowerStars = 1.7f, EvolveDays = new[] { 1, 3, 7, 15 },
        };

        public static PlayerProfile Normal => new PlayerProfile
        {
            Name = "Người chơi thường (3 lần/ngày)", PresentHours = 0.4f, QuestRate = 0.9f, AllDoneRate = 0.7f, WeeklyRate = 0.9f, DigSpots = 2, Ads = 2,
            HuntRepeats = 3, Fights = 5, Wishes = 2f, NewStagesPerDay = 2f, FoodMix = new[] { 0.5f, 0.15f, 0.1f, 0.15f, 0.1f },
            SeedPacksPerDay = 0.5f, ExtraMeals = 1f, TowerFloorsPerDay = 1.2f, PvpWins = 1f, VitaminsPerDay = 0.5f, DrinksPerDay = 0.3f, SmallFireworksPerDay = 0.3f, LanternsPerDay = 0.25f,
            BigFireworksPerDay = 0.05f, EvolveDays = new[] { 1, 2, 5, 12 },
        };

        public static PlayerProfile Hardcore => new PlayerProfile
        {
            Name = "Cày (6 lần/ngày)", PresentHours = 1.2f, QuestRate = 1f, AllDoneRate = 1f, WeeklyRate = 1f, DigSpots = 2, Ads = 5,
            HuntRepeats = 8, Fights = 12, Wishes = 3f, NewStagesPerDay = 4f, FoodMix = new[] { 0.3f, 0.2f, 0.1f, 0.1f, 0.3f },
            SeedPacksPerDay = 1f, ExtraMeals = 2f, TowerFloorsPerDay = 2.5f, TowerStars = 2.5f, PvpWins = 3f, VitaminsPerDay = 1f, DrinksPerDay = 1f, SmallFireworksPerDay = 0.5f, LanternsPerDay = 0.5f,
            BigFireworksPerDay = 0.2f, EvolveDays = new[] { 1, 2, 5, 11 }, Reserve = 150,
        };

        public static PlayerProfile[] All => new[] { Casual, Normal, Hardcore };
    }

    /// <summary>Kết quả 1 ngày mô phỏng.</summary>
    public sealed class ForecastDay
    {
        public int Day;
        public float Income, Spend, Balance;

        /// <summary>Chỉ tính khoản đều đặn (bỏ thưởng 1 lần: lớn, tình thân, màn / tầng tháp mới, sổ quái, sinh nhật, hướng dẫn).</summary>
        public float DailyIncome;

        /// <summary>Thưởng 1 lần tách theo nguồn: leo tháp (tầng, sao, thử thách, rương), màn thám hiểm mới, sổ tay quái, lớn lên + tình thân + sinh nhật.</summary>
        public float Tower, NewStages, Book, Growth;

        /// <summary>Quà battle pass trong ngày, quy ra Coin (đã nằm trong DailyIncome).</summary>
        public float Pass;

        public float Food, Care, Toys, Seeds, Cosmetics;

        /// <summary>Hạt giống nhặt / được tặng trong ngày, hạt gieo hết trong ngày, phần no của bé do quả vườn lo (0..1).</summary>
        public float SeedsFound, SeedsPlanted, FruitShare;
        public int CosmeticsOwned;
    }

    /// <summary>Tổng kết 1 lần mô phỏng.</summary>
    public sealed class ForecastResult
    {
        public PlayerProfile Profile;
        public readonly List<ForecastDay> Days = new List<ForecastDay>();
        public float MinBalance = float.MaxValue;

        /// <summary>Ngày sắm đủ mọi đồ lâu dài (-1 = chưa đủ trong số ngày mô phỏng).</summary>
        public int AllCosmeticsDay = -1;
        public int CosmeticsTotal;

        public float AvgDailyIncome(int from, int to) => Avg(from, to, d => d.DailyIncome);
        public float AvgSpendNoCosmetics(int from, int to) => Avg(from, to, d => d.Spend - d.Cosmetics);
        public float AvgFood(int from, int to) => Avg(from, to, d => d.Food);
        public float AvgIncome(int from, int to) => Avg(from, to, d => d.Income);
        public float AvgSeedsFound(int from, int to) => Avg(from, to, d => d.SeedsFound);
        public float AvgFruitShare(int from, int to) => Avg(from, to, d => d.FruitShare);
        public float AvgTower(int from, int to) => Avg(from, to, d => d.Tower);

        /// <summary>Tổng thưởng 1 lần cả kỳ theo nguồn: tháp, màn mới, sổ quái, lớn lên + tình thân + sinh nhật.</summary>
        public (float tower, float stages, float book, float growth) OneTimeTotals()
        {
            float t = 0f, s = 0f, b = 0f, g = 0f;
            foreach (ForecastDay d in Days)
            {
                t += d.Tower;
                s += d.NewStages;
                b += d.Book;
                g += d.Growth;
            }
            return (t, s, b, g);
        }

        private float Avg(int from, int to, Func<ForecastDay, float> f)
        {
            float s = 0f;
            int n = 0;
            foreach (ForecastDay d in Days)
                if (d.Day >= from && d.Day <= to)
                {
                    s += f(d);
                    n++;
                }
            return n == 0 ? 0f : s / n;
        }
    }

    /// <summary>
    /// Mô phỏng kinh tế theo ngày (18/12, Docs/ECONOMY.md): thu (điểm danh, quà battle pass, đào kho báu, quà bé tặng, mong muốn, quảng cáo,
    /// đấu hình nộm, thắng 1vs1, săn lại màn cũ + thưởng 1 lần, leo tháp) và chi (tiền ăn theo lượng no bé hao thật, thuốc bổ, đồ chơi
    /// 1 lần, hạt giống, đồ lâu dài) của 1 kiểu người chơi, đọc thẳng số liệu config. Khoản của tính năng đang tắt trong
    /// <see cref="Features"/> thì không tính. Test giữ tỉ lệ thu / chi trong khung; Tools/EconomyBalance in bảng.
    /// </summary>
    public static class EconomyForecast
    {
        private const int Stages = SkillBook.StagesPerMap * SkillBook.Maps;

        /// <summary>Ví dư trên mức này (và không còn đồ lâu dài để sắm) thì mỗi ngày tiêu thêm 1 phần khoản dư cho pháo hoa / đèn trời, món ngon.</summary>
        private const float SplurgeAbove = 500f, SplurgeRate = 0.1f;

        /// <param name="splurge">false = người chơi để dành: chỉ mua đồ ăn + thuốc bổ, không pháo hoa, không đèn trời (xem ví phình tới đâu, bao lâu đủ mua đá).</param>
        public static ForecastResult Run(PlayerProfile p, int days = 30, GameConfig cfg = null, DailyConfig daily = null,
                                         AdventureConfig adv = null, FarmConfig farm = null, bool splurge = true, HuntLootConfig loot = null)
        {
            cfg = cfg ?? GameConfig.CreateDefault();
            daily = daily ?? new DailyConfig();
            adv = adv ?? new AdventureConfig();
            farm = farm ?? new FarmConfig();
            loot = loot ?? new HuntLootConfig();
            EconomyConfig e = cfg.Economy;
            var r = new ForecastResult { Profile = p };

            // đồ lâu dài: rẻ trước đắt sau
            var wish = new List<int>();
            if (Features.Shop && Features.DurableGoods)
            {
                wish.AddRange(e.AccessoryPrices);
                wish.AddRange(e.DecorPrices);
                wish.AddRange(e.ToyPrices);
            }
            wish.Sort();
            foreach (int w in wish) r.CosmeticsTotal += w;
            int owned = 0;

            float balance = e.StartCoins;
            float stageDone = 0f, floorDone = 0f, kills = 0f;
            int bondLevel = 0;
            int[] bondDays = { 0, 1, 3, 7, 11 };   // ngày lên từng cấp tình thân khi chăm đủ mỗi ngày (PACING_PROPOSAL)
            float digSpot = DigCoins(daily);
            float giftDay = (cfg.Bond.GiftCoinsMin + cfg.Bond.GiftCoinsMax) * 0.5f;
            float seedStock = 0f;   // hạt trong túi: 7 hạt tặng lúc mở vườn, rồi nhặt dần
            foreach (int n in farm.StarterSeeds) seedStock += n;
            float seedsPerHunt = SeedsPerHunt(loot), bedSeeds = SeedsTheBedsTake(farm) * p.FarmCare, seedSat = SatietyPerSeed(farm), packSeeds = 0f;
            foreach (CropDef c in farm.Crops) packSeeds += (float)c.PackSeeds / farm.Crops.Length;
            var birthdays = new MemoryConfig();
            for (int day = 0; day < days; day++)
            {
                var d = new ForecastDay { Day = day };
                // ---- thu đều đặn
                float inc = daily.StreakCoins[day % daily.StreakCoins.Length];
                if (Features.BattlePass)   // quà battle pass: Coin + đồ tính theo giá quầy (có đồ thì đỡ phải mua). Đá chọn hệ là món riêng, không tính
                {
                    int from = PassConfig.LevelOf((int)(p.PassPointsPerDay * (day % PassConfig.SeasonDays))), to = PassConfig.LevelOf((int)(p.PassPointsPerDay * (day % PassConfig.SeasonDays + 1)));
                    for (int lv = from + 1; lv <= to; lv++)
                    {
                        d.Pass += PassConfig.Reward(lv, false).Value;
                        if (p.Vip && lv < PassConfig.Levels) d.Pass += PassConfig.Reward(lv, true).Value;
                    }
                    inc += d.Pass;
                }
                inc += Math.Min(p.DigSpots, daily.DigSpotsPerDay) * digSpot;
                if (day >= 1) inc += giftDay;   // quà bé tặng từ cấp Thân thiết (~D1)
                inc += p.Wishes * new WishConfig().Coins;
                if (Features.Shop && Features.ShopAds) inc += Math.Min(p.Ads, e.MaxAdsPerDay) * e.AdCoins;
                EvolutionStage stage = StageAt(p, day);
                if (Features.Pvp && stage >= EvolutionStage.Teen) inc += p.PvpWins * e.PvpWinCoins;
                inc += p.HuntRepeats * RepeatCoins(adv, stageDone);
                d.DailyIncome = inc;
                // ---- thưởng 1 lần
                if (day == 0) d.Growth += 60;   // xong hướng dẫn (TutorialConfig.RewardCoins)
                for (int i = 0; i < p.EvolveDays.Length && i < e.EvolveCoins.Length; i++)
                    if (p.EvolveDays[i] == day)
                    {
                        d.Growth += e.EvolveCoins[i];
                        if (i == 3 && !Features.DurableGoods) d.Growth += e.UltimateGiftCoins;   // thay vương miện
                    }
                for (int i = 1; i < bondDays.Length && i < cfg.Bond.LevelCoins.Length; i++)
                    if (bondDays[i] == day && bondLevel < i)
                    {
                        d.Growth += cfg.Bond.LevelCoins[i];
                        bondLevel = i;
                    }
                float before = stageDone, hunts = p.HuntRepeats;
                stageDone = Math.Min(TopStage(stage), stageDone + p.NewStagesPerDay);
                for (int s = (int)Math.Ceiling(before); s < stageDone; s++) d.NewStages += FirstClearCoins(adv, s);
                hunts += stageDone - before;
                float killsBefore = kills;
                kills += hunts * KillsPerHunt;
                d.Book = BookCoins(adv, killsBefore, kills);
                for (int i = 0; i < birthdays.BirthdayDays.Length; i++)
                    if (birthdays.BirthdayDays[i] == day) d.Growth += birthdays.BirthdayCoins[i];
                if (Features.Tower)
                {
                    float floorBefore = floorDone;
                    floorDone = Math.Min(TopFloor(stage), floorDone + p.TowerFloorsPerDay);
                    for (int f = (int)Math.Floor(floorBefore) + 1; f <= floorDone; f++) d.Tower += FloorCoins(f, p.TowerStars);
                }
                d.Income = inc + d.Tower + d.NewStages + d.Book + d.Growth;
                balance += d.Income;

                // ---- chi: tiền ăn theo lượng no bé hao thật trong ngày
                float hours = 24f;
                float decay = cfg.Needs.SatietyDecayPerHour * (day < 3 ? cfg.Needs.NewbieDecayFactor : 1f);
                float need = decay * (p.PresentHours + (hours - p.PresentHours) * cfg.Needs.AwayDecayFactor) + p.Fights * 6f;
                float hungry = need, packs = Features.SeedShop ? Math.Min(p.SeedPacksPerDay, bedSeeds / Math.Max(1f, packSeeds)) : 0f;
                d.SeedsFound = hunts * seedsPerHunt + (day >= 1 ? cfg.Bond.GiftSeedChance : 0f);
                if (p.EvolveDays[1] == day) d.SeedsFound += e.TeenBlueberrySeeds;
                seedStock += d.SeedsFound + packs * packSeeds;
                d.SeedsPlanted = Math.Min(seedStock, bedSeeds);   // có nhiều hạt cũng phải chờ luống trống
                seedStock -= d.SeedsPlanted;
                need = Math.Max(0f, need - d.SeedsPlanted * seedSat);   // quả vườn ăn thay bớt bữa khay
                d.FruitShare = hungry <= 0f ? 0f : 1f - need / hungry;
                (float satPerMeal, float pricePerMeal) = MealMix(p.FoodMix);
                d.Food = (need / satPerMeal + p.ExtraMeals) * pricePerMeal;
                d.Seeds = packs * AvgSeedPack(farm);
                d.Care = p.VitaminsPerDay * ShopCatalog.Of(ShopGood.Vitamin).UnitPrice + p.DrinksPerDay * ShopCatalog.Of(ShopGood.EnergyDrink).UnitPrice;
                d.Toys = p.SmallFireworksPerDay * ShopCatalog.Of(ShopGood.FireworksSmall).Price
                         + p.BigFireworksPerDay * ShopCatalog.Of(ShopGood.FireworksBig).Price
                         + p.LanternsPerDay * ShopCatalog.Of(ShopGood.SkyLantern).Price;
                balance -= d.Food + d.Seeds + d.Care;
                // ---- sắm đồ lâu dài khi dư (ưu tiên trước đồ chơi 1 lần)
                while (owned < wish.Count && balance >= wish[owned] + p.Reserve)
                {
                    balance -= wish[owned];
                    d.Cosmetics += wish[owned];
                    owned++;
                }
                // đồ chơi 1 lần là khoản "thích thì mua": ví mỏng thì bỏ
                if (!splurge || balance < d.Toys + p.Reserve) d.Toys = 0f;
                if (splurge && owned == wish.Count) d.Toys += Math.Max(0f, balance - d.Toys - SplurgeAbove) * SplurgeRate;
                balance -= d.Toys;
                d.Spend = d.Food + d.Seeds + d.Care + d.Toys + d.Cosmetics;
                if (wish.Count > 0 && owned == wish.Count && r.AllCosmeticsDay < 0) r.AllCosmeticsDay = day;
                d.CosmeticsOwned = owned;
                d.Balance = balance;
                r.MinBalance = Math.Min(r.MinBalance, balance);
                r.Days.Add(d);
            }
            return r;
        }

        private static EvolutionStage StageAt(PlayerProfile p, int day)
        {
            int s = 0;
            for (int i = 0; i < p.EvolveDays.Length; i++)
                if (day >= p.EvolveDays[i]) s = i + 1;
            return (EvolutionStage)s;
        }

        /// <summary>Đi săn được tới màn mấy: bé chưa có hệ thì dừng ở cuối map 3 (G96).</summary>
        public static int TopStage(EvolutionStage stage) => stage >= EvolutionStage.Adult ? Stages : SkillBook.StagesPerMap * (SkillBook.ElementMap - 1);

        /// <summary>Tầng tháp cao nhất hợp với giai đoạn của bé (đối thủ mạnh theo giai đoạn, bé chưa lớn thì kẹt lại).</summary>
        public static int TopFloor(EvolutionStage stage)
        {
            int[] starts = TowerBook.Config.StageStarts;
            int next = (int)stage + 1;
            return next < starts.Length ? starts[next] - 1 : TowerConfig.Floors;
        }

        /// <summary>Coin lần đầu qua 1 tầng tháp với `stars` sao trung bình (kể cả sao bù sau), nửa số thử thách đạt, rương trùm + rương sao.</summary>
        public static float FloorCoins(int floor, float stars)
        {
            TowerConfig c = TowerBook.Config;
            TowerFloor f = TowerBook.Get(floor);
            float coins = f.Coins * (1f + (stars - 1f) * c.NewStarCoins);
            if (f.Kind == TowerFloorKind.Trial) coins += 0.5f * c.TrialCoins * f.Coins;
            if (f.Boss)
            {
                coins += c.BossChest + c.BossChestPerBlock * f.Block;
                if (stars * TowerConfig.BlockSize >= c.StarChestNeed) coins += c.StarChest + c.StarChestPerBlock * f.Block;
            }
            return coins;
        }

        /// <summary>Quái hạ được mỗi lần săn (trung bình 1 màn) và số loài thường / trùm có trong 10 map.</summary>
        private const float KillsPerHunt = 30f;   // 27/12: 9 con ở màn 1-1, hơn 60 con ở map 10, đa số lần săn ở khoảng giữa
        private const int CommonKinds = 4, BossKinds = 3;

        /// <summary>Thưởng sổ tay quái rừng khi tổng số quái hạ được đi từ `from` tới `to` (chia đều các loài, trùm ~1 / 12 số con).</summary>
        public static float BookCoins(AdventureConfig a, float from, float to)
        {
            float sum = 0f;
            for (int i = 0; i < a.BookMilestones.Length; i++)
                if (from / CommonKinds < a.BookMilestones[i] && to / CommonKinds >= a.BookMilestones[i]) sum += CommonKinds * a.BookCoins[i];
            for (int i = 0; i < a.BossBookMilestones.Length; i++)
                if (from / 12f / BossKinds < a.BossBookMilestones[i] && to / 12f / BossKinds >= a.BossBookMilestones[i]) sum += BossKinds * a.BossBookCoins[i];
            return sum;
        }

        /// <summary>Coin trung bình 1 điểm đào (phần lớn Coin, đôi khi bánh / nước kèm ít Coin).</summary>
        public static float DigCoins(DailyConfig c)
        {
            float coinChance = Math.Max(0f, 1f - c.DigTreatChance - c.DigEnergyChance);
            return coinChance * (c.DigCoinsMin + c.DigCoinsMax) * 0.5f + (1f - coinChance) * c.DigSideCoins;
        }

        /// <summary>Thưởng lần đầu qua màn thứ `index` (0..99): sao 1 đủ, 2 sao sau thêm NewStarCoinFactor mỗi sao; màn 10 mỗi map là trùm.</summary>
        public static float FirstClearCoins(AdventureConfig a, int index)
        {
            float c = a.CoinsBase + a.CoinsPerStage * index;
            if (index % SkillBook.StagesPerMap == SkillBook.StagesPerMap - 1) c *= a.BossCoinFactor;
            return c * (1f + 2f * a.NewStarCoinFactor);
        }

        /// <summary>Đánh lại 1 màn đã qua (màn khó nhất đã mở).</summary>
        public static float RepeatCoins(AdventureConfig a, float stagesDone)
        {
            int top = Math.Max(0, (int)stagesDone - 1);
            return Math.Max(1f, (a.CoinsBase + a.CoinsPerStage * top) * a.RepeatCoinFactor);
        }

        /// <summary>No / Coin của 1 gói hạt trung bình (gieo hết, mỗi hạt ra Yield quả).</summary>
        public static float FruitSatietyPerCoin(FarmConfig f)
        {
            float sat = 0f, coin = 0f;
            foreach (CropDef c in f.Crops)
            {
                sat += c.PackSeeds * c.Yield * c.Satiety;
                coin += c.PackPrice;
            }
            return coin <= 0f ? 0f : sat / coin;
        }

        /// <summary>Hạt nhặt được mỗi lần săn, trung bình: từng con quái thường quay 1 lần tới khi đủ MaxDrops, cộng trùm (1 trong 10 màn).</summary>
        public static float SeedsPerHunt(HuntLootConfig c)
        {
            int n = (int)Math.Round(KillsPerHunt);
            double sum = 0.0;
            var q = new double[c.MaxDrops + 1];
            q[0] = 1.0;
            for (int i = 0; i < n; i++)
            {
                var next = new double[c.MaxDrops + 1];
                for (int k = 0; k <= c.MaxDrops; k++)
                {
                    double hit = k < c.MaxDrops ? c.DropChance : 0.0;
                    next[k] += q[k] * (1.0 - hit);
                    if (k < c.MaxDrops) next[k + 1] += q[k] * hit;
                }
                q = next;
            }
            for (int k = 1; k <= c.MaxDrops; k++) sum += k * q[k];
            return (float)sum + c.BossDropChance * c.BossSeeds / 10f;
        }

        /// <summary>Số hạt 3 luống gieo hết mỗi ngày (chăm đều, trồng đủ 4 loại 1 / 3 / 5 / 7 ngày).</summary>
        public static float SeedsTheBedsTake(FarmConfig f)
        {
            float days = 0f;
            foreach (CropDef c in f.Crops) days += c.GrowHours / 24f;
            return days <= 0f ? 0f : f.PlotCount * f.Crops.Length / days;
        }

        /// <summary>1 hạt gieo xuống ra bao nhiêu điểm no (trung bình 4 loại).</summary>
        public static float SatietyPerSeed(FarmConfig f)
        {
            float s = 0f;
            foreach (CropDef c in f.Crops) s += c.Yield * c.Satiety;
            return f.Crops.Length == 0 ? 0f : s / f.Crops.Length;
        }

        /// <summary>Gói hạt gieo được mỗi ngày: 3 luống, cây 1 / 3 / 5 / 7 ngày thì có nhiều hạt cũng phải chờ luống trống (25/12).</summary>
        public static float PacksTheBedsTake(FarmConfig f)
        {
            float bedDays = 0f;   // số ngày-luống để trồng hết 1 gói (trung bình các loại)
            foreach (CropDef c in f.Crops) bedDays += c.PackSeeds * c.GrowHours / 24f;
            return bedDays <= 0f ? 0f : f.PlotCount * f.Crops.Length / bedDays;
        }

        public static float AvgSeedPack(FarmConfig f)
        {
            float s = 0f;
            foreach (CropDef c in f.Crops) s += c.PackPrice;
            return f.Crops.Length == 0 ? 0f : s / f.Crops.Length;
        }

        /// <summary>No trung bình 1 bữa + giá 1 bữa theo tỉ lệ chọn món (khay: hạt, cá, táo, sữa, pate).</summary>
        public static (float satiety, float price) MealMix(float[] mix)
        {
            FoodKind[] tray = FoodBook.Tray;
            float sat = 0f, price = 0f, w = 0f;
            for (int i = 0; i < tray.Length && mix != null && i < mix.Length; i++)
            {
                FoodDef f = FoodBook.Of(tray[i]);
                sat += mix[i] * f.Satiety;
                price += mix[i] * ShopCatalog.Of(f.Good.Value).UnitPrice;
                w += mix[i];
            }
            if (w <= 0f) return (FoodBook.Of(FoodKind.Kibble).Satiety, ShopCatalog.Of(ShopGood.Kibble).UnitPrice);
            return (sat / w, price / w);
        }
    }
}
