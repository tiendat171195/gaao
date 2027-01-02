using System;
using System.Collections.Generic;

namespace PawAI.Pet
{
    /// <summary>Lúc bé làm nết riêng. Lưu file theo số: chỉ thêm ở cuối.</summary>
    public enum RitualCue { Arrive = 0, AfterMeal = 1, AfterPet = 2, AfterBath = 3, AfterPlay = 4, AfterWake = 5, Rain = 6, Won = 7 }

    /// <summary>Cử chỉ của nết riêng. Lưu file theo số: chỉ thêm ở cuối.</summary>
    public enum RitualAct
    {
        Spin = 0, Bow = 1, Jump = 2, WashFace = 3, PawWave = 4, Roll = 5, Stretch = 6, TailWiggle = 7, Gaze = 8, LookAround = 9, Sing = 10, Shake = 11,
    }

    /// <summary>1 nết riêng của bé: cứ tới lúc đó là làm cử chỉ đó.</summary>
    public sealed class Ritual
    {
        public int Cue, Act, Stage;
        public string Day;

        /// <summary>Bé nói vì sao mình có nết này (bộ não AI viết). null = chưa có AI lúc bé chọn.</summary>
        public string Why;
    }

    /// <summary>
    /// G109 · Nết riêng: mỗi giai đoạn lớn bé tự có thêm 1 nết (ví dụ "ăn xong là xoay một vòng"). Luật đưa ra 3 nết hợp với những gì bé hay được
    /// trải qua + tính nết, bộ não AI chọn 1 và nói vì sao; từ đó tới lúc là bé làm, giữ suốt đời bé. 8 lúc × 12 cử chỉ, tối đa 5 nết: gần như không
    /// có 2 bé giống nhau. Bạn tự phát hiện (không có màn liệt kê), hỏi lúc trò chuyện thì bé biết mình có nết gì.
    /// </summary>
    public static class RitualRules
    {
        public const int CueCount = 8, ActCount = 12, Max = 5;

        /// <summary>Một lúc phải gặp ít nhất bấy nhiêu lần mới thành nết được; từ nết trước phải sống thêm bấy nhiêu lúc như vậy.</summary>
        public const int SeenToHold = 2, LivedToGrow = 6;

        private static readonly string[] CueWords =
            { "thấy bạn tới", "ăn xong", "được bạn vuốt ve xong", "tắm xong", "chơi với bạn xong", "ngủ dậy", "trời đổ mưa", "vừa thắng trận" };

        private static readonly string[] ActWords =
        {
            "xoay một vòng", "cúi chào một cái", "nhảy cẫng lên", "rửa mặt", "giơ chân vẫy vẫy", "lăn ngửa ra", "vươn vai thật dài", "lắc mông",
            "ngồi nhìn bạn một lúc", "ngó quanh canh chừng", "kêu mấy tiếng như hát", "lắc mình một cái",
        };

        public static string Label(int cue, int act) =>
            cue >= 0 && cue < CueCount && act >= 0 && act < ActCount ? CueWords[cue] + " là " + ActWords[act] : null;

        /// <summary>Chỉ cử chỉ ("giơ chân vẫy vẫy"), để kể chuyện 2 bé đang chơi với nhau.</summary>
        public static string ActWord(int act) => act >= 0 && act < ActCount ? ActWords[act] : null;

        public static string Label(Ritual r) => r == null ? null : Label(r.Cue, r.Act);

        public static void Fix(BrainData b)
        {
            if (b.Rituals == null) b.Rituals = new List<Ritual>();
            b.Rituals.RemoveAll(r => r == null || r.Cue < 0 || r.Cue >= CueCount || r.Act < 0 || r.Act >= ActCount);
            while (b.Rituals.Count > Max) b.Rituals.RemoveAt(b.Rituals.Count - 1);
            b.RitualSeen = BrainRules.Sized(b.RitualSeen, CueCount, 0);
        }

        public static Ritual Of(BrainData b, RitualCue cue)
        {
            if (b?.Rituals == null) return null;
            foreach (Ritual r in b.Rituals)
                if (r.Cue == (int)cue) return r;
            return null;
        }

        /// <summary>Bé vừa gặp 1 lúc như vậy (đếm để biết đời bé hay có gì).</summary>
        public static void Live(BrainData b, RitualCue cue)
        {
            if (b == null) return;
            Fix(b);
            b.RitualSeen[(int)cue]++;
            b.RitualLived++;
        }

        /// <summary>Tới lúc bé có thêm nết chưa: còn chỗ của giai đoạn này, đã sống đủ, mỗi ngày nhiều nhất 1 nết.</summary>
        public static bool Due(BrainData b, int stage, string day) =>
            b?.Rituals != null && b.Rituals.Count < Math.Min(Max, Math.Max(0, stage) + 1) && b.RitualLived >= LivedToGrow && b.RitualDay != day;

        /// <summary>Cử chỉ này hợp bé tới đâu (theo dáng điệu).</summary>
        private static float Fit(RitualAct a, Manner m, float greedy)
        {
            switch (a)
            {
                case RitualAct.Spin: return 0.3f + 0.9f * m.Energy;
                case RitualAct.Bow: return 0.35f + 0.5f * m.Close * (1f - m.Energy);
                case RitualAct.Jump: return 0.2f + 0.9f * m.Energy * (1f - m.Lazy);
                case RitualAct.WashFace: return 0.2f + 0.9f * m.Groomer;
                case RitualAct.PawWave: return 0.25f + 0.7f * m.Close;
                case RitualAct.Roll: return 0.1f + 0.9f * m.Close * (1f - m.Timid);
                case RitualAct.Stretch: return 0.25f + 0.8f * m.Lazy;
                case RitualAct.TailWiggle: return 0.25f + 0.5f * m.Energy + 0.3f * greedy;
                case RitualAct.Gaze: return 0.2f + 0.5f * m.Close + 0.5f * m.Timid;
                case RitualAct.LookAround: return 0.15f + 0.9f * m.Timid;
                case RitualAct.Sing: return 0.2f + 0.8f * m.Chatty * m.Chatty;
                default: return 0.3f + 0.5f * m.Proud;
            }
        }

        /// <summary>
        /// Tối đa `count` nết hợp bé nhất lúc này, hợp nhất đứng đầu: lúc bé hay gặp × cử chỉ hợp nết × chút riêng theo seed. Không trùng lúc / cử chỉ đã
        /// có; 3 lựa chọn cũng khác cử chỉ nhau (và khác lúc nếu đời bé đủ đa dạng).
        /// </summary>
        public static List<Ritual> Candidates(BrainData b, int stage, uint seed, int count = 3)
        {
            var picks = new List<Ritual>();
            if (b == null) return picks;
            Fix(b);
            Manner m = MannerRules.Of(b, stage);
            float greedy = BrainRules.Trait(b, TraitKind.Greedy);
            bool usedAct(int a) => b.Rituals.Exists(r => r.Act == a) || picks.Exists(r => r.Act == a);
            int kinds = 0;
            for (int c = 0; c < CueCount; c++)
                if (b.RitualSeen[c] >= SeenToHold && Of(b, (RitualCue)c) == null) kinds++;
            while (picks.Count < count)
            {
                Ritual best = null;
                float top = 0f;
                for (int c = 0; c < CueCount; c++)
                {
                    if (b.RitualSeen[c] < SeenToHold || Of(b, (RitualCue)c) != null) continue;
                    int sameCue = picks.FindAll(r => r.Cue == c).Count;
                    if (sameCue > 0 && kinds > picks.Count) continue;
                    float often = 0.55f + 0.45f * Math.Min(1f, (float)Math.Log(1 + b.RitualSeen[c]) / 3f);
                    for (int a = 0; a < ActCount; a++)
                    {
                        if (usedAct(a)) continue;
                        float s = often * Fit((RitualAct)a, m, greedy) * (0.7f + 0.6f * Hash(seed, c * 31 + a));
                        if (s <= top) continue;
                        top = s;
                        best = new Ritual { Cue = c, Act = a, Stage = stage };
                    }
                }
                if (best == null) break;
                picks.Add(best);
            }
            return picks;
        }

        private static float Hash(uint seed, int salt)
        {
            uint h = (seed ^ 0x51ED270Bu) * 2654435761u + (uint)salt * 40503u;
            h ^= h >> 13;
            h *= 0x5BD1E995u;
            h ^= h >> 15;
            return (h & 0xFFFF) / 65535f;
        }

        /// <summary>Bé nhận nết này. `why` = câu bộ não AI viết (có thể null).</summary>
        public static void Adopt(BrainData b, Ritual r, string why, string day)
        {
            Fix(b);
            r.Why = BrainRules.Clean(why, BrainRules.MaxThoughtChars * 2);
            r.Day = day;
            b.Rituals.Add(r);
            b.RitualDay = day;
            b.RitualLived = 0;
            Fix(b);
            BrainRules.Remember(b, "Mình có nết riêng: " + Label(r), day, 3);
        }

        /// <summary>"Chuyện lúc này" đưa cho bộ não AI khi bé chọn nết.</summary>
        public static string Facts(BrainData b)
        {
            if (b?.Rituals == null || b.Rituals.Count == 0) return "Bé chưa có nết riêng nào, đây là nết đầu tiên.";
            return "Bé đã có nết: " + Label(b.Rituals[b.Rituals.Count - 1]) + ".";
        }

        /// <summary>Nết của bé cho hồ sơ gửi bộ não AI (mới nhất trước): bạn hỏi "sao con hay làm vậy" thì bé biết.</summary>
        public static List<string> Lines(BrainData b, int count = 2)
        {
            var l = new List<string>();
            for (int i = (b?.Rituals?.Count ?? 0) - 1; i >= 0 && l.Count < count; i--) l.Add("nết riêng của bé: " + Label(b.Rituals[i]));
            return l;
        }
    }
}
