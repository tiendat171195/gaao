using System;
using System.Collections.Generic;
using PawAI.Core;

namespace PawAI.Pet
{
    /// <summary>
    /// Điểm tập tính đã sống (Phase 26, Dat 12/12/2026: "tùy tập tính nữa, sống về đêm thì cộng điểm ra bóng tối, ánh sáng ngược lại,
    /// thích tắm thì cộng thêm hệ nước"). Mỗi hệ 1 số, cộng khi bé thật sự sống như vậy (thức đêm, phơi nắng, nghịch nước, tự rình mồi,
    /// sống nề nếp...), mỗi hệ có trần mỗi ngày tuổi. File lưu cũ không có: tạo mới.
    /// </summary>
    public sealed class ElementLedger
    {
        public float Fire, Water, Light, Steel, Shadow;

        /// <summary>Ngày tuổi của <see cref="Today"/> (để giới hạn mỗi ngày).</summary>
        public int Day = -1;

        /// <summary>Điểm đã cộng trong ngày tuổi `Day`, theo thứ tự Lửa, Nước, Ánh sáng, Thép, Bóng tối.</summary>
        public float[] Today = new float[5];

        public float Get(AdultForm f)
        {
            switch (f)
            {
                case AdultForm.Fire: return Fire;
                case AdultForm.Water: return Water;
                case AdultForm.Light: return Light;
                case AdultForm.Steel: return Steel;
                case AdultForm.Shadow: return Shadow;
                default: return 0f;
            }
        }

        public void Add(AdultForm f, float v)
        {
            switch (f)
            {
                case AdultForm.Fire: Fire += v; break;
                case AdultForm.Water: Water += v; break;
                case AdultForm.Light: Light += v; break;
                case AdultForm.Steel: Steel += v; break;
                case AdultForm.Shadow: Shadow += v; break;
            }
        }

        public float Sum => Fire + Water + Light + Steel + Shadow;
    }

    /// <summary>Thang đo hệ đã tách 3 phần (mỗi phần là tỉ lệ 5 hệ, tổng 1) + tổng đã nhân trọng số. Thứ tự = <see cref="ElementScale.Order"/>.</summary>
    public sealed class ElementBreakdown
    {
        public float[] Training = new float[5];
        public float[] Habit = new float[5];
        public float[] Desire = new float[5];
        public float[] Total = new float[5];
        public AdultForm Top = AdultForm.Steel;
    }

    /// <summary>
    /// Thang đo nhiều yếu tố chọn hệ lúc lên Adult (Phase 26, thay cây luật G7):
    /// Tổng = 50% cách tập (4 hướng tập + mức chăm) + 25% tập tính (nét bẩm sinh từ DNA + những gì bé thật sự sống)
    /// + 25% bé muốn (bộ não: nét bẩm sinh + điều bé thích + giấc mơ LLM chọn). Hệ điểm cao nhất thắng.
    /// Không ép hệ nào: bỏ bê chỉ cộng thêm vào Bóng tối; Thép có nguồn riêng (tập đều tay + sống nề nếp) thay mốc 32% cũ.
    /// C# thuần, không trạng thái.
    /// </summary>
    public static class ElementScale
    {
        /// <summary>Thứ tự chỉ số trong mọi mảng 5 hệ (khớp AdultForm - 1).</summary>
        public static readonly AdultForm[] Order = { AdultForm.Fire, AdultForm.Water, AdultForm.Light, AdultForm.Steel, AdultForm.Shadow };

        public static int Index(AdultForm f) => f >= AdultForm.Fire && f <= AdultForm.Shadow ? (int)f - 1 : -1;

        public static AdultForm FormAt(int i) => i >= 0 && i < 5 ? Order[i] : AdultForm.None;

        // ------------------------------------------------------------------ cách tập

        /// <summary>
        /// Phần cách tập (chưa chuẩn hóa): Sức mạnh → Lửa, Tốc độ → Nước, Chăm sóc → Ánh sáng (nhân cổng mức chăm: điểm chăm ≤ 40 không
        /// tính, ≥ 70 tính đủ), Bóng tối → Bóng tối, Thép = hướng yếu nhất trong 3 hướng chủ động × SteelBalanceFactor (tập đều tay).
        /// Điểm chăm dưới 40 cộng thêm vào Bóng tối (không ép). Đã gồm tính cách (+15%) và nhiễu seed (±10%) như cũ.
        /// </summary>
        public static float[] TrainingRaw(TrainingVector v, HiddenGenes hidden, float careScore, EvolutionConfig c)
        {
            var raw = new float[5];
            if (v == null) return raw;
            float[] s = EvolutionRules.AxisScores(v, hidden, c);
            float span = Math.Max(1f, c.LightMinCareScore - c.ShadowMaxCareScore);
            float gate = Clamp01((careScore - c.ShadowMaxCareScore) / span);
            raw[0] = s[0];
            raw[1] = s[1];
            raw[2] = s[2] * gate;
            raw[3] = Math.Min(s[0], Math.Min(s[1], s[2])) * c.SteelBalanceFactor;
            raw[4] = s[3];
            if (careScore < c.ShadowMaxCareScore)
            {
                float sum = s[0] + s[1] + s[2] + s[3];
                raw[4] += (c.ShadowMaxCareScore - careScore) / Math.Max(1f, c.ShadowMaxCareScore) * sum * c.NeglectShadowShare;
            }
            return raw;
        }

        // ------------------------------------------------------------------ tập tính

        /// <summary>
        /// Nét bẩm sinh (từ DNA: seed + tính cách, không đổi) nghiêng về hệ nào, tổng 1: hiếu động → Lửa, mê nước → Nước,
        /// dậy sớm + thích gần bạn → Ánh sáng, thích nếp quen → Thép, cú đêm + dè dặt → Bóng tối.
        /// </summary>
        public static float[] Innate(Quirks q)
        {
            var v = new float[5];
            if (q == null || !q.Set) { for (int i = 0; i < 5; i++) v[i] = 0.2f; return v; }
            v[0] = 0.15f + q.Restless;
            v[1] = 0.15f + q.WaterLove;
            v[2] = 0.15f + 0.5f * (1f - q.Chronotype) + 0.5f * q.Social;
            v[3] = 0.15f + q.Routine;
            v[4] = 0.15f + 0.5f * q.Chronotype + 0.5f * q.Wary;
            return Normalize(v);
        }

        /// <summary>Nét bẩm sinh của bé (gieo lại từ DNA nếu bộ não chưa có).</summary>
        public static Quirks QuirksOf(PetData pet)
        {
            Quirks q = pet?.Brain?.Recall?.Quirks;
            if (q != null && q.Set) return q;
            return RecallRules.Seed(pet?.Hidden?.Seed ?? 1U, pet?.Hidden?.Personality ?? Personality.Calm);
        }

        /// <summary>Phần tập tính (chưa chuẩn hóa): nét bẩm sinh (InnatePriorPoints điểm) + điểm đã sống + nếp quen đã thành (→ Thép).</summary>
        public static float[] HabitRaw(PetData pet, EvolutionConfig c)
        {
            var raw = new float[5];
            float[] innate = Innate(QuirksOf(pet));
            ElementLedger led = pet?.Growth?.Lived;
            for (int i = 0; i < 5; i++) raw[i] = innate[i] * c.InnatePriorPoints + (led != null ? Math.Max(0f, led.Get(Order[i])) : 0f);
            List<OwnHabit> habits = pet?.Brain?.Recall?.Habits;
            if (habits != null)
            {
                float routine = 0f;
                foreach (OwnHabit h in habits)
                    if (h != null && h.Strength >= 0.15f) routine += h.Strength;
                raw[3] += routine * c.RoutineSteelPoints;
            }
            return raw;
        }

        /// <summary>
        /// Cộng điểm tập tính đã sống (hệ `f`), có trần LivedDailyCap mỗi hệ / ngày tuổi. Trả số điểm thật sự cộng.
        /// </summary>
        public static float AddLived(PetData pet, AdultForm f, float points, DateTime nowUtc, EvolutionConfig c)
        {
            int i = Index(f);
            if (pet?.Growth == null || i < 0 || points <= 0f || float.IsNaN(points)) return 0f;
            if (pet.Growth.Stage >= EvolutionStage.Adult) return 0f;   // đã chốt hệ: thôi ghi
            ElementLedger led = pet.Growth.Lived ?? (pet.Growth.Lived = new ElementLedger());
            if (led.Today == null || led.Today.Length != 5) led.Today = new float[5];
            int day = (int)Math.Floor(pet.AgeDays(nowUtc));
            if (day != led.Day)
            {
                led.Day = day;
                Array.Clear(led.Today, 0, 5);
            }
            float add = Math.Min(points, Math.Max(0f, c.LivedDailyCap - led.Today[i]));
            if (add <= 0f) return 0f;
            led.Today[i] += add;
            led.Add(f, add);
            return add;
        }

        // ------------------------------------------------------------------ tổng

        /// <summary>Tách đủ 3 phần + tổng của bé lúc này.</summary>
        public static ElementBreakdown Breakdown(PetData pet, EvolutionConfig c)
        {
            var b = new ElementBreakdown();
            if (pet?.Growth == null) return b;
            float care = EvolutionRules.CareScore(pet.Growth);
            b.Training = Normalize(TrainingRaw(pet.Growth.Training, pet.Hidden, care, c));
            b.Habit = Normalize(HabitRaw(pet, c));
            b.Desire = Normalize(ElementDesire.Of(pet));
            float tw = Math.Max(0f, c.TrainingWeight), hw = Math.Max(0f, c.HabitWeight), dw = Math.Max(0f, c.DesireWeight);
            float wsum = tw + hw + dw;
            if (wsum <= 1e-6f) { tw = 1f; wsum = 1f; }
            for (int i = 0; i < 5; i++) b.Total[i] = (tw * b.Training[i] + hw * b.Habit[i] + dw * b.Desire[i]) / wsum;
            b.Top = Pick(b.Total, b.Desire);
            return b;
        }

        /// <summary>Hệ điểm cao nhất; hòa thì theo điều bé muốn hơn.</summary>
        public static AdultForm Pick(float[] total, float[] tie)
        {
            int best = 0;
            for (int i = 1; i < 5; i++)
            {
                float d = total[i] - total[best];
                if (d > 1e-5f || Math.Abs(d) <= 1e-5f && tie != null && tie[i] > tie[best]) best = i;
            }
            return Order[best];
        }

        public static AdultForm Decide(PetData pet, EvolutionConfig c) => Breakdown(pet, c).Top;

        // ------------------------------------------------------------------ tiện ích

        /// <summary>Chia cho tổng (tổng ≈ 0 thì chia đều 0,2).</summary>
        public static float[] Normalize(float[] v)
        {
            var o = new float[5];
            float sum = 0f;
            for (int i = 0; i < 5 && v != null && i < v.Length; i++) sum += Math.Max(0f, Fix(v[i]));
            for (int i = 0; i < 5; i++) o[i] = sum > 1e-6f ? Math.Max(0f, Fix(v[i])) / sum : 0.2f;
            return o;
        }

        private static float Fix(float v) => float.IsNaN(v) || float.IsInfinity(v) ? 0f : v;

        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;

        /// <summary>Đặc điểm 1 hệ (câu ngắn hiện lúc bé lên Adult — không giải thích vì sao, chỉ nêu hệ đó ra sao).</summary>
        public static string Traits(AdultForm f)
        {
            switch (f)
            {
                case AdultForm.Fire: return "Hệ Lửa: hăng hái, đòn mạnh, càng đánh càng nóng";
                case AdultForm.Water: return "Hệ Nước: mềm mại, lanh lẹ, né giỏi, mê nước";
                case AdultForm.Light: return "Hệ Ánh Sáng: ấm áp, che chở, tỏa sáng khi bạn ở gần";
                case AdultForm.Steel: return "Hệ Thép: vững chãi, nề nếp, khiên cứng, phản đòn chắc";
                case AdultForm.Shadow: return "Hệ Bóng Tối: lặng lẽ, rình giỏi, đòn bất ngờ, sống về đêm";
                default: return null;
            }
        }
    }

    /// <summary>
    /// Điều bé muốn (Phase 26, phần não góp vào hệ): 5 số (tổng 1) lưu trong trí nhớ của bé. Gieo từ DNA (tính cách + nét bẩm sinh),
    /// mỗi ngày trôi dần về những gì bé thích (cảm giác đã học, tính nết, nếp quen), và bộ não LLM đẩy nhẹ bằng giấc mơ khi ngẫm lại ngày.
    /// Người chơi không thấy số: chỉ thấy qua tập tính (bé hay làm gì) và nhật ký (bé mơ thấy gì).
    /// </summary>
    public static class ElementDesire
    {
        /// <summary>Mỗi ngày trôi bấy nhiêu phần về đích.</summary>
        public const float DailyBlend = 0.15f;

        /// <summary>Giấc mơ LLM chọn đẩy hệ đó thêm bấy nhiêu (rồi chuẩn hóa lại).</summary>
        public const float DreamNudge = 0.06f;

        /// <summary>Hình ảnh giấc mơ (không nêu tên hệ), thứ tự Lửa, Nước, Ánh sáng, Thép, Bóng tối.</summary>
        public static readonly string[] DreamImages =
        {
            "ngọn lửa bập bùng", "dòng nước mát lành", "nắng sớm ấm áp", "tảng đá vững chãi", "màn đêm tĩnh lặng",
        };

        /// <summary>Điều bé muốn lúc này (tổng 1). Chưa có thì gieo từ DNA (không ghi vào bé).</summary>
        public static float[] Of(PetData pet)
        {
            RecallData r = pet?.Brain?.Recall;
            if (r?.Desire != null && r.Desire.Count == 5) return ElementScale.Normalize(r.Desire.ToArray());
            return Seed(pet?.Hidden?.Personality ?? Personality.Calm, ElementScale.QuirksOf(pet));
        }

        /// <summary>Gieo từ tính cách bẩm sinh + nét bẩm sinh.</summary>
        public static float[] Seed(Personality p, Quirks q)
        {
            float[] v = ElementScale.Innate(q);
            float[] t = OfPersonality(p);
            for (int i = 0; i < 5; i++) v[i] = 0.5f * v[i] + 0.5f * t[i];
            return ElementScale.Normalize(v);
        }

        private static float[] OfPersonality(Personality p)
        {
            var v = new float[] { 0.1f, 0.1f, 0.1f, 0.1f, 0.1f };
            switch (p)
            {
                case Personality.Fiery: v[0] += 0.5f; break;
                case Personality.Playful: v[1] += 0.5f; break;
                case Personality.Calm: v[2] += 0.3f; v[3] += 0.2f; break;
                case Personality.Shy: v[4] += 0.3f; v[1] += 0.2f; break;
                case Personality.Proud: v[3] += 0.3f; v[0] += 0.2f; break;
                case Personality.Lazy: v[3] += 0.25f; v[2] += 0.25f; break;
                case Personality.Curious: v[1] += 0.25f; v[4] += 0.25f; break;
                case Personality.Moody: v[4] += 0.5f; break;
            }
            return ElementScale.Normalize(v);
        }

        /// <summary>Điều bé muốn đang được lưu (tạo từ DNA nếu chưa có).</summary>
        public static List<float> Ensure(RecallData r, Personality p)
        {
            if (r == null) return null;
            if (r.Desire == null || r.Desire.Count != 5) r.Desire = new List<float>(Seed(p, r.Quirks));
            return r.Desire;
        }

        /// <summary>
        /// Đích hôm nay: nét bẩm sinh + cảm giác đã học (mê tắm / mưa / hồ → Nước; thích bạn vuốt, bế → Ánh sáng; mê đồ chơi, thắng trận
        /// → Lửa; ghét bị đánh thức, dè dặt → Bóng tối; nhiều nếp quen → Thép; nếp lúc tối / đêm → Bóng tối, sáng / trưa → Ánh sáng)
        /// + tính nết (dạn + hiếu thắng → Lửa, ham chơi → Nước, bám bạn → Ánh sáng, lười → Thép, tò mò → Bóng tối).
        /// </summary>
        public static float[] Target(RecallData r, IList<float> traits, Personality p)
        {
            float[] v = Seed(p, r?.Quirks);
            for (int i = 0; i < 5; i++) v[i] *= 1.5f;
            float T(TraitKind k) => traits != null && (int)k < traits.Count ? traits[(int)k] : 0.5f;
            v[0] += 0.5f * (T(TraitKind.Brave) + T(TraitKind.Competitive)) - 0.5f;
            v[1] += T(TraitKind.Playful) - 0.5f;
            v[2] += T(TraitKind.Clingy) - 0.5f;
            v[3] += T(TraitKind.Lazy) - 0.5f;
            v[4] += T(TraitKind.Curious) - 0.5f;
            if (r != null)
            {
                float A(string key) => RecallRules.Affinity(r, key);
                v[1] += Math.Max(0f, A("act:bath")) + Math.Max(0f, A("rain")) + Math.Max(0f, A("spot:" + (int)PetSpot.Pond));
                v[2] += Math.Max(0f, A("act:pet")) + Math.Max(0f, A("act:carry")) + 0.5f * Math.Max(0f, A("player"));
                float toys = 0f;
                foreach (Association a in r.Bonds)
                    if (a?.Key != null && a.Key.StartsWith("toy:", StringComparison.Ordinal)) toys = Math.Max(toys, a.Affinity);
                v[0] += Math.Max(0f, toys);
                v[4] += Math.Max(0f, -A("act:wake")) + Math.Max(0f, -A("player")) * 0.5f;
                if (r.Habits != null)
                    foreach (OwnHabit h in r.Habits)
                    {
                        if (h == null || h.Strength < 0.15f) continue;
                        v[3] += 0.6f * h.Strength;
                        if (h.Cue == HabitCue.Evening || h.Cue == HabitCue.Night) v[4] += 0.5f * h.Strength;
                        else if (h.Cue == HabitCue.Dawn || h.Cue == HabitCue.Midday) v[2] += 0.5f * h.Strength;
                    }
            }
            return ElementScale.Normalize(v);
        }

        /// <summary>Qua `days` ngày: trôi dần về đích (DailyBlend mỗi ngày).</summary>
        public static void Daily(RecallData r, IList<float> traits, Personality p, int days)
        {
            if (r == null || days <= 0) return;
            List<float> d = Ensure(r, p);
            float[] t = Target(r, traits, p);
            float keep = (float)Math.Pow(1.0 - DailyBlend, Math.Min(days, 30));
            for (int i = 0; i < 5; i++) d[i] = keep * d[i] + (1f - keep) * t[i];
            float[] n = ElementScale.Normalize(d.ToArray());
            for (int i = 0; i < 5; i++) d[i] = n[i];
        }

        /// <summary>Giấc mơ (LLM chọn 0..4): đẩy nhẹ hệ đó.</summary>
        public static bool Dream(RecallData r, Personality p, int element)
        {
            if (r == null || element < 0 || element > 4) return false;
            List<float> d = Ensure(r, p);
            d[element] += DreamNudge;
            float[] n = ElementScale.Normalize(d.ToArray());
            for (int i = 0; i < 5; i++) d[i] = n[i];
            return true;
        }

        /// <summary>Hệ bé muốn nhất + mức nổi trội (tỉ lệ của hệ đó, 0,2 = chưa rõ).</summary>
        public static int Top(IList<float> d, out float share)
        {
            share = 0.2f;
            if (d == null || d.Count != 5) return -1;
            int best = 0;
            for (int i = 1; i < 5; i++) if (d[i] > d[best]) best = i;
            share = d[best];
            return best;
        }

        /// <summary>Câu nhật ký về giấc mơ (luật viết khi không có LLM, hoặc ghi lại giấc mơ LLM chọn).</summary>
        public static string DreamLine(int element) =>
            element < 0 || element > 4 ? null : "Đêm qua mình mơ thấy " + DreamImages[element];

        /// <summary>Mức kéo của 1 hệ lên việc bé tự làm: 0 khi ngang các hệ khác (0,2), 1 khi hệ đó chiếm từ 50% trở lên.</summary>
        public static float Pull(IList<float> d, int element)
        {
            if (d == null || d.Count != 5 || element < 0 || element > 4) return 0f;
            float v = (d[element] - 0.2f) / 0.3f;
            return v < 0f ? 0f : v > 1f ? 1f : v;
        }
    }
}
