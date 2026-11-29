using System;
using System.Collections.Generic;
using PawFit.Core;
using PawFit.Pet;

namespace PawFit.Garden
{
    /// <summary>1 việc bé có thể mong nhất hôm nay (WishService.DayOptions dựng, DayIntents xếp hạng, bộ não AI chọn).</summary>
    public sealed class IntentOption
    {
        /// <summary>WishKind.</summary>
        public int Kind;

        /// <summary>Quả / đồ chơi / món / trò cụ thể (-1 = loại nào cũng được).</summary>
        public int Value = -1;

        /// <summary>"đi dạo", "ăn dâu tây", "chơi bóng cao su"...</summary>
        public string Label;

        /// <summary>Đúng món / đồ chơi bé khoái (bé biết, kể cả khi bạn chưa phát hiện ra).</summary>
        public bool Favorite;

        /// <summary>Điểm luật chấm (cao = hợp bé hơn).</summary>
        public float Score;
    }

    /// <summary>
    /// Luật chọn điều bé mong nhất hôm nay (Phase 14.5, C# thuần): chấm từng việc theo tính cách gene × tính nết đã đổi theo cách nuôi ×
    /// thói quen hai bạn hay làm × trời hôm nay × món / đồ khoái, hôm qua mong rồi thì hôm nay đổi. Không có bộ não AI thì lấy việc
    /// điểm cao nhất; có thì AI chọn trong mấy việc điểm cao nhất (không bao giờ chọn việc không làm được).
    /// </summary>
    public static class DayIntents
    {
        /// <summary>Đưa cho bộ não AI tối đa bấy nhiêu lựa chọn (model nhỏ chọn trong danh sách ngắn thì chắc hơn).</summary>
        public const int MaxOptions = 5;

        public const string DoneLine = "Đúng điều mình mong cả ngày luôn!";

        /// <summary>Xếp hạng (điểm cao lên đầu), giữ tối đa MaxOptions việc. Cùng seed (bé + ngày) thì ra đúng như cũ.</summary>
        public static List<IntentOption> Rank(List<IntentOption> options, BrainData b, Personality personality, bool rainy, int yesterdayKind, ulong seed)
        {
            var ranked = new List<IntentOption>();
            if (options == null) return ranked;
            var rng = new SeededRandom(seed, 41UL);
            foreach (IntentOption o in options)
            {
                if (o == null || o.Kind < 0 || o.Kind > (int)WishKind.Dish || string.IsNullOrEmpty(o.Label)) continue;
                o.Score = Score(o, b, personality, rainy, yesterdayKind) * (0.85f + 0.3f * (float)rng.NextDouble());   // mỗi ngày một khác chút
                ranked.Add(o);
            }
            ranked.Sort((x, y) => y.Score.CompareTo(x.Score));
            if (ranked.Count > MaxOptions) ranked.RemoveRange(MaxOptions, ranked.Count - MaxOptions);
            return ranked;
        }

        /// <summary>Điểm 1 việc (chưa tính phần ngẫu nhiên của ngày).</summary>
        public static float Score(IntentOption o, BrainData b, Personality personality, bool rainy, int yesterdayKind)
        {
            var k = (WishKind)o.Kind;
            float T(TraitKind t) => BrainRules.Trait(b, t);
            float s = WishService.Taste(personality, k);
            switch (k)
            {
                case WishKind.Fruit:
                case WishKind.Dish: s *= 0.6f + T(TraitKind.Greedy); break;
                case WishKind.Toy: s *= 0.6f + T(TraitKind.Playful); break;
                case WishKind.Walk: s *= 0.4f + 0.6f * T(TraitKind.Curious) + 0.4f * T(TraitKind.Brave) + 0.3f * (1f - T(TraitKind.Lazy)); break;
                case WishKind.Treasure: s *= 0.5f + 0.7f * T(TraitKind.Curious) + 0.2f * T(TraitKind.Brave); break;
                case WishKind.Cuddle: s *= 0.6f + T(TraitKind.Clingy); break;
                case WishKind.Nap: s *= 0.35f + T(TraitKind.Lazy); break;
                case WishKind.Trick: s *= 0.5f + 0.5f * T(TraitKind.Competitive) + 0.3f * T(TraitKind.Playful); break;
                default: s *= 0.6f; break;   // tắm: ít khi là điều mong nhất cả ngày
            }
            ActivityKind? top = BrainRules.TopActivity(b);   // việc hai bạn hay làm cùng nhau: bé quen, hay mong
            if (top.HasValue && Habit(top.Value, k)) s *= 1.3f;
            if (o.Favorite) s *= 1.4f;
            if (rainy)
            {
                if (k == WishKind.Walk || k == WishKind.Treasure) s *= 0.5f;
                if (k == WishKind.Cuddle || k == WishKind.Nap || k == WishKind.Dish) s *= 1.3f;
            }
            else if (k == WishKind.Walk) s *= 1.15f;
            if (yesterdayKind == o.Kind) s *= 0.6f;   // hôm qua mong rồi: hôm nay đổi
            return Math.Max(0.001f, s);
        }

        private static bool Habit(ActivityKind a, WishKind k)
        {
            switch (a)
            {
                case ActivityKind.Feed: return k == WishKind.Fruit || k == WishKind.Dish;
                case ActivityKind.Cook: return k == WishKind.Dish;
                case ActivityKind.Bath: return k == WishKind.Bath;
                case ActivityKind.Cuddle: return k == WishKind.Cuddle;
                case ActivityKind.Play: return k == WishKind.Toy;
                case ActivityKind.Walk: return k == WishKind.Walk;
                case ActivityKind.Trick: return k == WishKind.Trick;
                default: return false;
            }
        }

        /// <summary>Câu báo điều mong nhất: "Hôm nay mình muốn đi dạo!".</summary>
        public static string Opening(string label) => "Hôm nay mình muốn " + label + "!";

        /// <summary>Câu mẫu bé nói vì sao (không có bộ não AI / AI viết hỏng).</summary>
        public static string Reason(WishKind k, bool rainy)
        {
            switch (k)
            {
                case WishKind.Walk: return rainy ? "Tạnh mưa là mình đi liền nha!" : "Trời đẹp ghê, đi với mình nha!";
                case WishKind.Toy: return "Chơi với mình thật đã nha!";
                case WishKind.Fruit: return "Mình thèm ghê luôn á!";
                case WishKind.Dish: return "Bạn nấu cho mình nha!";
                case WishKind.Cuddle: return rainy ? "Trời mưa, xoa xoa mình cho ấm nha!" : "Xoa xoa mình nhiều nhiều nha!";
                case WishKind.Bath: return "Cho mình thơm tho nha!";
                case WishKind.Nap: return rainy ? "Mưa rơi tí tách, ngủ ngon ghê..." : "Cho mình ngủ nướng xíu nha...";
                case WishKind.Trick: return "Xem mình diễn nha!";
                default: return "Chắc chắn vườn có kho báu đó!";
            }
        }

        /// <summary>Điều bé nhớ khi được chiều đúng hôm bé mong.</summary>
        public static string Memory(string label) => "Hôm mình mong " + label + ", bạn chiều mình liền";

        /// <summary>Seed theo bé + ngày (cố định trong ngày, không đổi khi mở lại game).</summary>
        public static ulong Seed(uint petSeed, string day)
        {
            ulong h = 1469598103934665603UL;   // FNV-1a (string.GetHashCode mỗi lần chạy một khác)
            if (day != null)
                foreach (char c in day)
                {
                    h ^= c;
                    h *= 1099511628211UL;
                }
            return h ^ ((ulong)petSeed * 0x9E3779B97F4A7C15UL);
        }
    }
}
