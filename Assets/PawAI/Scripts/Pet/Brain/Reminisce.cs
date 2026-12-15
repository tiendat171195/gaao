using System;
using System.Collections.Generic;
using System.Globalization;

namespace PawAI.Pet
{
    /// <summary>
    /// Brain thêm 2: bé tự kể chuyện cũ (chọn 1 ký ức hợp lúc này: trời mưa thì nhớ chuyện mưa...) và sáng ra kể giấc mơ đêm qua
    /// (giấc mơ bộ não LLM chọn khi ngẫm lại ngày). Ở đây chỉ chọn chuyện + viết "chuyện lúc này" cho LLM; câu bé nói do LLM viết.
    /// </summary>
    public static class ReminisceRules
    {
        /// <summary>Kể chuyện cũ cách nhau ít nhất bấy nhiêu phút, mỗi ngày tối đa bấy nhiêu lần.</summary>
        public const double GapMinutes = 50;
        public const int PerDay = 3;

        /// <summary>1 chuyện đã kể thì bấy nhiêu ngày sau mới kể lại.</summary>
        public const int RetellDays = 4;
        public const int MaxRetold = 10;

        /// <summary>Kể giấc mơ: buổi sáng (giờ trên máy) và trong bấy nhiêu giờ sau khi mơ.</summary>
        public const int MorningFrom = 5, MorningTo = 12;
        public const double DreamFreshHours = 20;

        /// <summary>Chỉ nhớ những chuyện từ hôm qua trở về trước (chuyện hôm nay chưa thành "chuyện cũ").</summary>
        public const int MinAgeDays = 1;

        public static int DaysBetween(string from, string to)
        {
            if (DateTime.TryParse(from, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime a) &&
                DateTime.TryParse(to, CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime b))
                return (int)Math.Round((b - a).TotalDays);
            return -1;
        }

        /// <summary>Từ khóa chuyện khớp lúc này (mưa / nắng / đêm / sáng).</summary>
        public static string[] HintsOf(bool raining, bool sunny, int hour)
        {
            var h = new List<string>();
            if (raining) { h.Add("mưa"); h.Add("ướt"); }
            if (sunny) h.Add("nắng");
            if (hour >= 19 || hour < 5) { h.Add("đêm"); h.Add("tối"); h.Add("ngủ"); }
            else if (hour < 10) h.Add("sáng");
            return h.ToArray();
        }

        /// <summary>
        /// Chọn 1 ký ức đáng kể lúc này: cũ từ hôm qua trở về trước, chưa kể gần đây; khớp lúc này (mưa nhớ chuyện mưa) được ưu tiên,
        /// rồi tới chuyện quan trọng. `roll` 0..1 để chọn ngẫu nhiên có trọng số. null = chẳng có chuyện gì để kể.
        /// </summary>
        public static BrainMemory Pick(BrainData b, string today, string[] hints, double roll)
        {
            if (b?.Memories == null || b.Memories.Count == 0) return null;
            var pool = new List<KeyValuePair<BrainMemory, double>>();
            double total = 0;
            foreach (BrainMemory m in b.Memories)
            {
                if (m == null || string.IsNullOrEmpty(m.Text)) continue;
                int age = DaysBetween(m.Day, today);
                if (age < MinAgeDays) continue;
                if (RecentlyTold(b, m.Text, today)) continue;
                double w = 1 + m.Weight;
                if (hints != null)
                    foreach (string k in hints)
                        if (m.Text.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0) { w *= 4; break; }
                if (age > 30) w *= 0.6;   // chuyện quá xa mờ dần
                pool.Add(new KeyValuePair<BrainMemory, double>(m, w));
                total += w;
            }
            if (pool.Count == 0) return null;
            double x = Math.Max(0, Math.Min(0.999999, roll)) * total;
            foreach (KeyValuePair<BrainMemory, double> e in pool)
            {
                if (x < e.Value) return e.Key;
                x -= e.Value;
            }
            return pool[pool.Count - 1].Key;
        }

        public static bool RecentlyTold(BrainData b, string text, string today)
        {
            if (b?.Retold == null) return false;
            foreach (ToldStory t in b.Retold)
                if (t != null && string.Equals(t.Text, text, StringComparison.OrdinalIgnoreCase))
                {
                    int d = DaysBetween(t.Day, today);
                    return d >= 0 && d < RetellDays;
                }
            return false;
        }

        public static void MarkTold(BrainData b, string text, string today)
        {
            if (b == null || string.IsNullOrEmpty(text)) return;
            if (b.Retold == null) b.Retold = new List<ToldStory>();
            b.Retold.RemoveAll(t => t == null || string.Equals(t.Text, text, StringComparison.OrdinalIgnoreCase));
            b.Retold.Add(new ToldStory { Day = today, Text = text });
            while (b.Retold.Count > MaxRetold) b.Retold.RemoveAt(0);
        }

        public static string AgoText(int days) =>
            days <= 1 ? "hôm qua" : days == 2 ? "hôm kia" : days < 7 ? days + " hôm trước" : days < 14 ? "tuần trước" : "lâu rồi";

        /// <summary>"Chuyện lúc này" cho LLM: bé chợt nhớ lại chuyện cũ.</summary>
        public static string Facts(BrainMemory m, string today, string[] hints)
        {
            if (m == null) return null;
            int age = DaysBetween(m.Day, today);
            string why = "";
            if (hints != null)
                foreach (string k in hints)
                    if (m.Text.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0) { why = " (lúc này làm bé nhớ tới)"; break; }
            return "Bé chợt nhớ lại chuyện " + AgoText(age) + why + ": " + m.Text + ". Bé kể lại cho bạn nghe, như đang nhớ lại.";
        }

        /// <summary>Sáng ra kể giấc mơ đêm qua: đúng buổi sáng, giấc mơ còn mới, chưa kể.</summary>
        public static bool DreamToTell(BrainData b, DateTime nowUtc, int localHour)
        {
            if (b == null || b.DreamPending < 0 || b.DreamPending >= ElementDesire.DreamImages.Length) return false;
            if (localHour < MorningFrom || localHour >= MorningTo) return false;
            return (nowUtc - b.DreamUtc).TotalHours <= DreamFreshHours;
        }

        public static string DreamFacts(int dream) =>
            dream < 0 || dream >= ElementDesire.DreamImages.Length ? null
                : "Sáng nay bé mới ngủ dậy, đêm qua bé mơ thấy " + ElementDesire.DreamImages[dream] + ". Bé hào hứng kể giấc mơ cho bạn nghe.";
    }
}
