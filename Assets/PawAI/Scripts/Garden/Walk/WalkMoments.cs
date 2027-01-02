using System;
using System.Collections.Generic;
using PawAI.Pet;

namespace PawAI.Garden
{
    /// <summary>Trời + giờ lúc đi dạo (chọn khoảnh khắc, bưu thiếp). Màn chơi + WalkService dựng từ giờ trên máy và thời tiết vườn.</summary>
    public struct WalkConditions
    {
        public WalkTime Time;
        public float Hour;
        public bool Sunny, Windy, Rain, Clear, AfterRain;

        /// <summary>Có tuyết (đang rơi, hoặc còn phủ rõ trên đất) / tuyết đang rơi (G112).</summary>
        public bool Snow, Snowing;

        /// <summary>Mùa máy chủ định. null = không theo mùa.</summary>
        public PawAI.Core.YearSeason? Season;

        public bool Spring => Season == PawAI.Core.YearSeason.Spring;
        public bool Dark => Time == WalkTime.Night || Time == WalkTime.Evening;

        /// <summary>Thời tiết của vườn hôm nay (WeatherKind, ghi lên bưu thiếp).</summary>
        public int Weather;

        public static WalkConditions Plain(float hour) => new WalkConditions
        {
            Time = WalkCatalog.TimeOf(hour), Hour = hour, Sunny = WalkCatalog.TimeOf(hour) == WalkTime.Day, Clear = true,
        };

        /// <summary>
        /// Từ giờ + thời tiết vườn. Gió: ngày nhiều mây luôn có gió, ngày khác thì tùy hạt giống của ngày (khoảng 1/3 số ngày),
        /// mưa thì không tính gió (bồ công anh, lá rơi chỉ có lúc khô ráo).
        /// </summary>
        public static WalkConditions From(float hour, WeatherNow w, uint daySalt, PawAI.Core.YearSeason? season = null)
        {
            WalkTime t = WalkCatalog.TimeOf(hour);
            bool light = t == WalkTime.Dawn || t == WalkTime.Day || t == WalkTime.Sunset;
            return new WalkConditions
            {
                Time = t,
                Hour = hour,
                Rain = w.Raining,
                Snow = w.Snowing || w.Snow01 > 0.35f,
                Snowing = w.Snowing,
                Season = season,
                AfterRain = w.Rainbow && !w.Raining,
                Sunny = !w.Raining && light && w.Day == WeatherKind.Sunny,
                Windy = !w.Raining && (w.Day == WeatherKind.Cloudy || daySalt % 3u == 1u),
                Clear = !w.Raining && w.Cloud01 < 0.55f && (w.Day == WeatherKind.Sunny || w.Day == WeatherKind.Cloudy),
                Weather = (int)w.Day,
            };
        }
    }

    /// <summary>
    /// Kế hoạch khoảnh khắc của 1 chuyến: 2–4 khoảnh khắc chọn trước theo giờ, trời, tính nết bé, không lặp chuyến trước. Bé chỉ gặp
    /// khoảnh khắc ở góc nhỏ hợp với nó (bướm ở đồng hoa, cá ở bờ suối...), nên lối rẽ nào cũng có chuyện riêng.
    /// </summary>
    public sealed class WalkMomentPlan
    {
        /// <summary>Khoảnh khắc định gặp (WalkMoment), cái quan trọng hơn đứng trước.</summary>
        public readonly List<int> Planned = new List<int>();

        /// <summary>Mọi khoảnh khắc hợp trời / giờ hôm nay (chạm thêm góc nhỏ thì có thể gặp ngoài kế hoạch).</summary>
        public readonly List<int> Eligible = new List<int>();

        public WalkConditions Conditions;
    }

    /// <summary>Luật khoảnh khắc (C# thuần, tất định theo Random truyền vào).</summary>
    public static class WalkMoments
    {
        /// <summary>Khoảnh khắc hiếm có khoảng 1 lần trong chừng này chuyến (khi trời / giờ hợp).</summary>
        public const int RareEvery = 8;

        /// <summary>Tối đa khoảnh khắc 1 chuyến (kể cả do người chơi chạm thêm).</summary>
        public const int MaxPerTrip = 5;

        /// <summary>Góc nhỏ nào hợp khoảnh khắc nào.</summary>
        public static bool Fits(WalkMoment m, WalkSpotKind k)
        {
            switch (m)
            {
                case WalkMoment.SniffFlower: return k == WalkSpotKind.Flowers || k == WalkSpotKind.Wildflowers;
                case WalkMoment.ChaseButterfly: return k == WalkSpotKind.Butterflies || k == WalkSpotKind.Meadow || k == WalkSpotKind.Wildflowers;
                case WalkMoment.Dandelion: return k == WalkSpotKind.Dandelions || k == WalkSpotKind.Meadow;
                case WalkMoment.WatchFish: return k == WalkSpotKind.StreamBank || k == WalkSpotKind.SteppingStones || k == WalkSpotKind.Bridge || k == WalkSpotKind.Pond;
                case WalkMoment.DrinkStream: return k == WalkSpotKind.StreamDrink || k == WalkSpotKind.StreamBank || k == WalkSpotKind.Pond;
                case WalkMoment.RollInGrass: return k == WalkSpotKind.Meadow || k == WalkSpotKind.Clearing || k == WalkSpotKind.TallGrass;
                case WalkMoment.ClawTree: return k == WalkSpotKind.PineTrunk;
                case WalkMoment.DuckParade: return k == WalkSpotKind.Pond || k == WalkSpotKind.StreamBank || k == WalkSpotKind.Reeds;
                case WalkMoment.RabbitFollow: return k == WalkSpotKind.TallGrass || k == WalkSpotKind.Wildflowers || k == WalkSpotKind.Meadow || k == WalkSpotKind.Flowers;
                case WalkMoment.SquirrelPinecone: return k == WalkSpotKind.Pinecones || k == WalkSpotKind.PineTrunk;
                case WalkMoment.FrogJump: return k == WalkSpotKind.Reeds || k == WalkSpotKind.Pond || k == WalkSpotKind.StreamBank || k == WalkSpotKind.SteppingStones;
                case WalkMoment.PounceLeaf: return k == WalkSpotKind.Willow || k == WalkSpotKind.Clearing || k == WalkSpotKind.Mushrooms;
                case WalkMoment.PounceFirefly: return k == WalkSpotKind.Reeds || k == WalkSpotKind.Meadow || k == WalkSpotKind.Clearing || k == WalkSpotKind.Pond || k == WalkSpotKind.Willow;
                case WalkMoment.RainShelter: return k == WalkSpotKind.Willow || k == WalkSpotKind.PineTrunk || k == WalkSpotKind.BigRock;
                case WalkMoment.ShootingStar: return k == WalkSpotKind.Bench || k == WalkSpotKind.Clearing || k == WalkSpotKind.BigRock;
                case WalkMoment.Rainbow: return k == WalkSpotKind.Bench || k == WalkSpotKind.Meadow || k == WalkSpotKind.Bridge || k == WalkSpotKind.Clearing;
                case WalkMoment.Deer: return k == WalkSpotKind.Clearing || k == WalkSpotKind.Mushrooms;
                default: return false;
            }
        }

        public static bool SkyFits(WalkSky s, WalkConditions c)
        {
            switch (s)
            {
                case WalkSky.Sunny: return c.Sunny;
                case WalkSky.Windy: return c.Windy;
                case WalkSky.Rain: return c.Rain;
                case WalkSky.Clear: return c.Clear;
                case WalkSky.AfterRain: return c.AfterRain;
                default: return true;
            }
        }

        /// <summary>Khoảnh khắc này có thể có trên tuyến hôm nay không (giờ, trời, có góc nhỏ hợp).</summary>
        public static bool Possible(WalkMap map, int m, WalkConditions c)
        {
            WalkMomentDef d = WalkCatalog.Moment(m);
            if (!WalkCatalog.FitsTime(d, c.Time) || !SkyFits(d.Sky, c)) return false;
            foreach (WalkSpot p in map.Spots)
                if (Fits(d.Kind, p.Kind)) return true;
            return false;
        }

        /// <summary>
        /// Chọn khoảnh khắc cho chuyến: 2–4 cái (35% 2, 45% 3, 20% 4), nặng theo tính nết (tính hợp ≥ 0,5 thì dễ ra hơn), khoảnh khắc lớn
        /// dễ ra hơn chút, không lặp khoảnh khắc chuyến trước (trừ khi không còn gì khác). Khoảnh khắc hiếm hợp trời thì 1/RareEvery
        /// chuyến có 1 cái, đứng đầu kế hoạch.
        /// </summary>
        public static WalkMomentPlan Plan(WalkMap map, WalkConditions c, Func<TraitKind, float> trait, IList<int> last, Random rng)
        {
            if (map == null) throw new ArgumentNullException(nameof(map));
            rng = rng ?? new Random(1);
            var plan = new WalkMomentPlan { Conditions = c };
            var common = new List<int>();
            var rare = new List<int>();
            for (int m = 0; m < WalkCatalog.MomentCount; m++)
            {
                if (!Possible(map, m, c)) continue;
                plan.Eligible.Add(m);
                if (WalkCatalog.Moment(m).Rare) rare.Add(m);
                else common.Add(m);
            }

            double roll = rng.NextDouble();
            int want = roll < 0.35 ? 2 : roll < 0.8 ? 3 : 4;

            if (rare.Count > 0 && rng.NextDouble() < 1.0 / RareEvery)
            {
                int r = rare[rng.Next(rare.Count)];
                plan.Planned.Add(r);
            }

            // không lặp chuyến trước (còn đủ thì bỏ hẳn)
            var pool = new List<int>();
            foreach (int m in common)
                if (last == null || !last.Contains(m)) pool.Add(m);
            if (pool.Count < want - plan.Planned.Count) pool = new List<int>(common);

            while (plan.Planned.Count < want && pool.Count > 0)
            {
                double sum = 0;
                var w = new double[pool.Count];
                for (int i = 0; i < pool.Count; i++)
                {
                    w[i] = Weight(pool[i], trait);
                    sum += w[i];
                }
                double pick = rng.NextDouble() * sum;
                int k = 0;
                for (; k < pool.Count - 1; k++)
                {
                    pick -= w[k];
                    if (pick <= 0) break;
                }
                plan.Planned.Add(pool[k]);
                pool.RemoveAt(k);
            }
            return plan;
        }

        /// <summary>Độ "hợp" của khoảnh khắc với bé: 1 + đậm tính nết hợp (0..1) × 2, khoảnh khắc lớn ×1,25.</summary>
        public static double Weight(int m, Func<TraitKind, float> trait)
        {
            WalkMomentDef d = WalkCatalog.Moment(m);
            double w = 1.0;
            if (trait != null && d.Traits.Length > 0)
            {
                float best = 0f;
                foreach (TraitKind t in d.Traits) best = Math.Max(best, trait(t));
                w += Math.Max(0f, best - 0.35f) * 3.0;
            }
            if (d.Big) w *= 1.25;
            return w;
        }

        /// <summary>Thời gian bé nán lại với khoảnh khắc (giây): lớn 12–16, nhỏ 8–11.</summary>
        public static float Linger(int m, double r)
        {
            WalkMomentDef d = WalkCatalog.Moment(m);
            return d.Big ? 12f + (float)r * 4f : 8f + (float)r * 3f;
        }
    }
}
