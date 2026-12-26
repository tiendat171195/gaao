using System;
using System.Collections.Generic;
using PawAI.Core;

namespace PawAI.Economy
{
    /// <summary>1 phần quà battle pass: Coin, hoặc `Count` phần 1 món đồ. Biết trước, không bốc thăm.</summary>
    public readonly struct PassReward
    {
        public readonly int Coins;
        public readonly ShopGood Good;
        public readonly int Count;

        private PassReward(int coins, ShopGood good, int count)
        {
            Coins = coins;
            Good = good;
            Count = count;
        }

        public static PassReward Coin(int n) => new PassReward(n, default, 0);
        public static PassReward Of(ShopGood g, int n = 1) => new PassReward(0, g, n);

        public bool IsCoin => Coins > 0;

        /// <summary>false = mốc này không có quà.</summary>
        public bool Any => Coins > 0 || Count > 0;

        public string Text => IsCoin ? Coins + " Coin" : Count + " " + ShopCatalog.Of(Good).Unit + " " + ShopCatalog.Of(Good).Name.ToLowerInvariant();

        /// <summary>Đáng giá bao nhiêu Coin (giá ở quầy), để cân kinh tế.</summary>
        public float Value => IsCoin ? Coins : Count <= 0 ? 0f : Count * ShopCatalog.Of(Good).UnitPrice;
    }

    /// <summary>1 nhiệm vụ có thể ra.</summary>
    public readonly struct PassMissionDef
    {
        public readonly QuestKind Kind;
        public readonly int Target;

        public PassMissionDef(QuestKind kind, int target)
        {
            Kind = kind;
            Target = target;
        }
    }

    /// <summary>
    /// Số liệu battle pass (GDD G92, Docs/ECONOMY.md). Quà không có gì tăng sức mạnh khi đấu, không bốc thăm, không có hạt giống. Đá chọn hệ ở mốc cuối hàng VIP
    /// là món vẫn mua được ở quầy bằng Coin hoặc Ngọc.
    /// </summary>
    public static class PassConfig
    {
        public const int Levels = 30, PointsPerLevel = 100;
        public const int DailyPoints = 20, AllDonePoints = 10, WeeklyPoints = 80;
        public const int DailyCount = 3, WeeklyCount = 5;

        /// <summary>Giá VIP 1 mùa (Ngọc).</summary>
        public const int VipGems = 100;

        /// <summary>Còn từ bấy nhiêu ngày trở xuống thì thẻ mua VIP nhắc rõ là sắp hết mùa.</summary>
        public const int LateDays = 10;

        // ---- mùa (Dat 26/12: "Battle pass theo season, đừng tính theo tháng")

        /// <summary>1 mùa = 5 tuần trọn, mở và khép lúc 6 giờ sáng thứ Hai (GMT+7) nên nhiệm vụ tuần không bị cắt ngang. Người chơi thường xong khoảng ngày 27, còn hơn 1 tuần dư.</summary>
        public const int SeasonDays = 35;

        /// <summary>Ngày mở Mùa 1 (phải là thứ Hai). Mùa sau nối ngay mùa trước. Đổi ngày này trước khi phát hành để người chơi đầu tiên vào đúng Mùa 1; phát hành rồi thì giữ nguyên.</summary>
        public const string SeasonOne = "2026-12-21";

        private static readonly int FirstDay = GameDay.Parse(SeasonOne);

        /// <summary>Số mùa của 1 ngày game (trước ngày mở thì vẫn là Mùa 1).</summary>
        public static int SeasonOf(int day) => day < FirstDay ? 1 : (day - FirstDay) / SeasonDays + 1;

        /// <summary>Ngày mùa này khép = ngày mùa sau mở.</summary>
        public static int SeasonEnd(int season) => FirstDay + season * SeasonDays;

        private static readonly string[] Themes = { "Vương miện vàng", "Đêm đầy sao", "Vườn ngọc", "Hoa anh đào" };

        /// <summary>Chủ đề của mùa (tên + màu nhung trên thẻ), xoay vòng: 0..3.</summary>
        public static int ThemeOf(int season) => (Math.Max(1, season) - 1) % Themes.Length;

        public static string ThemeName(int season) => Themes[ThemeOf(season)];

        private static PassReward C(int n) => PassReward.Coin(n);
        private static PassReward G(ShopGood g, int n = 1) => PassReward.Of(g, n);

        private static readonly Dictionary<int, PassReward> FreeTrack = new Dictionary<int, PassReward>
        {
            [1] = G(ShopGood.Kibble, 3), [3] = C(15), [5] = G(ShopGood.Apple, 2), [7] = C(15), [9] = G(ShopGood.Vitamin), [10] = G(ShopGood.FireworksSmall),
            [12] = G(ShopGood.Milk, 2), [14] = C(20), [16] = G(ShopGood.Fish, 2), [18] = G(ShopGood.EnergyDrink), [20] = G(ShopGood.SkyLantern),
            [22] = C(20), [24] = G(ShopGood.Milk, 2), [26] = G(ShopGood.Vitamin), [28] = G(ShopGood.Pate, 2), [30] = G(ShopGood.FireworksBig),
        };

        private static readonly PassReward[] VipTrack =
        {
            C(40), G(ShopGood.Fish, 2), G(ShopGood.Vitamin, 2), C(20), G(ShopGood.FireworksSmall), G(ShopGood.Pate, 2), G(ShopGood.EnergyDrink), C(20), G(ShopGood.Milk, 3), G(ShopGood.FireworksBig),
            G(ShopGood.Apple, 3), C(30), G(ShopGood.Vitamin, 2), G(ShopGood.Fish, 3), G(ShopGood.SkyLantern, 2), C(30), G(ShopGood.EnergyDrink, 2), G(ShopGood.Pate, 3), G(ShopGood.Milk, 3), G(ShopGood.FireworksBig),
            C(40), G(ShopGood.Vitamin, 2), G(ShopGood.Fish, 3), G(ShopGood.EnergyDrink, 2), G(ShopGood.SkyLantern, 2), C(50), G(ShopGood.Pate, 3), G(ShopGood.FireworksSmall, 2), C(70), G(ShopGood.StoneAny),
        };

        /// <summary>Quà ở mốc `level` (1..30).</summary>
        public static PassReward Reward(int level, bool vip)
        {
            if (level < 1 || level > Levels) return default;
            if (vip) return VipTrack[level - 1];
            return FreeTrack.TryGetValue(level, out PassReward r) ? r : default;
        }

        public static int LevelOf(int points) => Math.Min(Levels, Math.Max(0, points) / PointsPerLevel);

        // ---- nhiệm vụ ngày: 1 việc chăm + 1 việc vận động + 1 việc trong vườn / ra ngoài
        public static readonly PassMissionDef[] Care =
        {
            new PassMissionDef(QuestKind.Feed, 2), new PassMissionDef(QuestKind.Bathe, 1), new PassMissionDef(QuestKind.Cuddle, 5),
            new PassMissionDef(QuestKind.Wish, 1), new PassMissionDef(QuestKind.Talk, 3),
        };

        public static readonly PassMissionDef[] Active =
        {
            new PassMissionDef(QuestKind.Workout, 1), new PassMissionDef(QuestKind.Play, 3), new PassMissionDef(QuestKind.Hunt, 8), new PassMissionDef(QuestKind.Fight, 1),
        };

        public static readonly PassMissionDef[] Explore =
        {
            new PassMissionDef(QuestKind.Walk, 1), new PassMissionDef(QuestKind.Dig, 2), new PassMissionDef(QuestKind.Photo, 1), new PassMissionDef(QuestKind.Water, 2),
        };

        // ---- nhiệm vụ tuần: 4 việc nhẹ nhàng + 1 việc vận động
        public static readonly PassMissionDef[] WeeklyCalm =
        {
            new PassMissionDef(QuestKind.Feed, 10), new PassMissionDef(QuestKind.Cuddle, 20), new PassMissionDef(QuestKind.Bathe, 3), new PassMissionDef(QuestKind.Wish, 5),
            new PassMissionDef(QuestKind.Walk, 3), new PassMissionDef(QuestKind.Dig, 6), new PassMissionDef(QuestKind.Photo, 3), new PassMissionDef(QuestKind.Talk, 10),
        };

        public static readonly PassMissionDef[] WeeklyActive =
        {
            new PassMissionDef(QuestKind.Workout, 4), new PassMissionDef(QuestKind.Play, 10), new PassMissionDef(QuestKind.Hunt, 30), new PassMissionDef(QuestKind.Fight, 4),
        };

        public static string MissionText(QuestKind kind, int n)
        {
            switch (kind)
            {
                case QuestKind.Feed: return "Cho bé ăn " + n + " lần";
                case QuestKind.Bathe: return "Tắm cho bé " + n + " lần";
                case QuestKind.Cuddle: return "Vuốt ve bé " + n + " lần";
                case QuestKind.Wish: return "Làm đúng điều bé mong " + n + " lần";
                case QuestKind.Talk: return "Trò chuyện với bé " + n + " câu";
                case QuestKind.Workout: return "Cho bé chơi với hình nộm " + n + " lần";
                case QuestKind.Play: return "Chơi bóng với bé " + n + " lần";
                case QuestKind.Hunt: return "Hạ " + n + " quái khi đi săn";
                case QuestKind.Fight: return "Đấu 1vs1 hoặc leo tháp " + n + " trận";
                case QuestKind.Walk: return "Dẫn bé đi dạo " + n + " lần";
                case QuestKind.Dig: return "Đào " + n + " kho báu trong vườn";
                case QuestKind.Photo: return "Chụp " + n + " tấm ảnh vào album";
                case QuestKind.Water: return "Tưới " + n + " luống rau";
                default: return kind + " " + n;
            }
        }

        /// <summary>Tổng giá trị quà (Coin theo giá quầy) khi tới mốc `level`.</summary>
        public static float ValueUpTo(int level, bool vip)
        {
            float v = 0f;
            for (int i = 1; i <= level; i++) v += Reward(i, vip).Value;
            return v;
        }
    }
}
