using System;
using System.Collections.Generic;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Economy;
using PawAI.Garden;
using PawAI.Pet;

namespace PawAI.Server
{
    /// <summary>
    /// Trần Coin mỗi ngày của từng nguồn (GDD G105), tính từ đúng bảng số của game nên chỉnh thưởng trong game thì trần tự theo. Ngày ở đây là ngày THẬT của
    /// máy chủ: vặn đồng hồ điện thoại không có thêm ngày. Nguồn có mốc 1 lần (sao, rương, tình thân, lên giai đoạn...) không nằm ở đây: tính đúng theo mốc.
    /// </summary>
    public static class CoinLimits
    {
        /// <summary>Săn lại màn đã đủ sao: mỗi lần 1 Coin, mỗi lần tốn năng lượng. Mức này cao hơn nhiều so với người chơi cả ngày.</summary>
        public const int HuntRepeats = 100;

        /// <summary>Nguồn máy chủ chưa biết tên (game mới hơn máy chủ). Thấy nhiều ở bảng audits thì cập nhật máy chủ.</summary>
        public const int Other = 30;

        public static Dictionary<string, int> PerDay(GameConfig cfg)
        {
            EconomyConfig e = cfg.Economy;
            var daily = new DailyConfig();
            var wish = new WishConfig();
            int checkin = 0, bot = 0;
            foreach (int c in daily.StreakCoins) checkin = Math.Max(checkin, c);
            foreach (int c in e.BotWinCoins) bot = Math.Max(bot, c);
            return new Dictionary<string, int>
            {
                [CoinReasons.CheckIn] = checkin,
                [CoinReasons.Dig] = daily.DigSpotsPerDay * daily.DigCoinsMax,
                [CoinReasons.Wish] = wish.PerDay * wish.Coins,
                [CoinReasons.Gift] = cfg.Bond.GiftCoinsMax * 2 + 10,
                [CoinReasons.Pvp] = e.PvpPaidWinsPerDay * e.PvpWinCoins,
                [CoinReasons.Bot] = bot * 10,
                [CoinReasons.Ad] = Features.ShopAds ? e.MaxAdsPerDay * e.AdCoins : 0,
                [CoinReasons.Hunt] = HuntRepeats,
                [CoinReasons.Dev] = 0,
                [CoinReasons.Other] = Other,
            };
        }
    }

    /// <summary>Coin thưởng 1 lần của các mốc mới đạt (so 2 lần gửi), tính bằng đúng bảng số của game.</summary>
    public static class MarkCoins
    {
        /// <summary>Tổng theo nguồn khi bé đi từ `a` tới `b`. Làm tròn từng lần trả nên cộng dư nửa Coin mỗi sao, không bao giờ tính thiếu.</summary>
        public static Dictionary<string, int> Between(PetMarks a, PetMarks b, GameConfig cfg)
        {
            var d = new Dictionary<string, int>();
            if (b == null) return d;
            a = a ?? new PetMarks { BirthdayDays = 0 };
            d[CoinReasons.Hunt] = Hunt(a.Hunt, b.Hunt);
            d[CoinReasons.Monsters] = Monsters(a.Monsters, b.Monsters);
            d[CoinReasons.Tower] = Tower(a, b);
            int bond = 0;
            int[] lv = cfg.Bond.LevelCoins;
            for (int i = Math.Max(0, a.Bond) + 1; i <= b.Bond && i < lv.Length; i++) bond += lv[i];
            d[CoinReasons.Bond] = bond;
            int birthday = 0;
            var mem = new MemoryConfig();
            for (int i = 0; i < mem.BirthdayDays.Length; i++)
                if (mem.BirthdayDays[i] > a.BirthdayDays && mem.BirthdayDays[i] <= b.BirthdayDays) birthday += mem.BirthdayCoins[i];
            d[CoinReasons.Birthday] = birthday;
            d[CoinReasons.Evolve] = Evolve((int)a.Stage, (int)b.Stage, cfg.Economy);
            int stars = Math.Min(cfg.Evolution.UltimateMaxStars, b.UltimateStars) - Math.Max(0, a.UltimateStars);
            d[CoinReasons.Star] = Math.Max(0, stars) * cfg.Economy.UltimateStarCoins;
            return d;
        }

        public static int StarAt(List<int> l, int i) => l != null && i < l.Count ? Math.Max(0, Math.Min(3, l[i])) : 0;

        private static int Hunt(List<int> a, List<int> b)
        {
            var cfg = new AdventureConfig();
            double sum = 0;
            for (int i = 0; b != null && i < b.Count && i < SkillBook.StagesPerMap * HuntMaps.Count; i++)
            {
                int c = cfg.CoinsAt(i);
                for (int s = StarAt(a, i); s < StarAt(b, i); s++) sum += (s == 0 ? c : c * cfg.NewStarCoinFactor) + 0.5;
            }
            return (int)Math.Ceiling(sum);
        }

        private static int Monsters(List<int> a, List<int> b)
        {
            var cfg = new AdventureConfig();
            int sum = 0;
            for (int i = 0; b != null && i < b.Count && i < AdventureService.BookKinds.Count; i++)
            {
                int[] c = MonsterBook.Get(AdventureService.BookKinds[i]).Boss ? cfg.BossBookCoins : cfg.BookCoins;
                for (int k = a.Count > i ? Math.Max(0, a[i]) : 0; k < b[i] && k < c.Length; k++) sum += c[k];
            }
            return sum;
        }

        private static int Tower(PetMarks a, PetMarks b)
        {
            TowerConfig cfg = TowerBook.Config;
            double sum = 0;
            for (int i = 0; i < TowerConfig.Floors; i++)
            {
                int c = TowerBook.Get(i + 1).Coins;
                for (int s = StarAt(a.Tower, i); s < StarAt(b.Tower, i); s++) sum += (s == 0 ? c : c * cfg.NewStarCoins) + 0.5;
                if (StarAt(b.Trials, i) > 0 && StarAt(a.Trials, i) == 0 && StarAt(b.Tower, i) > 0) sum += c * cfg.TrialCoins + 0.5;
            }
            for (int k = 0; k < TowerConfig.Floors / TowerConfig.BlockSize; k++)
            {
                int got = Chest(b.Chests, k) & ~Chest(a.Chests, k), stars = 0;
                for (int i = 0; i < TowerConfig.BlockSize; i++) stars += StarAt(b.Tower, k * TowerConfig.BlockSize + i);
                if ((got & 1) != 0 && StarAt(b.Tower, (k + 1) * TowerConfig.BlockSize - 1) > 0) sum += cfg.BossChest + cfg.BossChestPerBlock * k;
                if ((got & 2) != 0 && stars >= cfg.StarChestNeed) sum += cfg.StarChest + cfg.StarChestPerBlock * k;
            }
            return (int)Math.Ceiling(sum);
        }

        private static int Chest(List<int> l, int i) => l != null && i < l.Count ? l[i] : 0;

        private static int Evolve(int from, int to, EconomyConfig e)
        {
            int sum = 0, decor = 0;
            foreach (int p in e.DecorPrices) decor = Math.Max(decor, p);
            for (int s = Math.Max(0, from) + 1; s <= to && s <= (int)EvolutionStage.Ultimate; s++)
            {
                if (s - 1 < e.EvolveCoins.Length) sum += e.EvolveCoins[s - 1];
                if (s == (int)EvolutionStage.Adult) sum += decor;   // đã có món trang trí đó thì quà đổi ra Coin
                if (s == (int)EvolutionStage.Ultimate) sum += Math.Max(e.UltimateGiftCoins, Features.DurableGoods ? e.AccessoryPrices[e.AccessoryPrices.Length - 1] : 0);
            }
            return sum;
        }
    }
}
