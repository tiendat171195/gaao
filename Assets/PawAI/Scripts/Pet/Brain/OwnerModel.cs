using System;
using System.Collections.Generic;

namespace PawAI.Pet
{
    // Phase 27 · Brain v2 (mốc 1): bé tự học lịch của chủ, nhật ký 7 ngày, chỗ giữ cách chủ dạy đánh, não sơ sinh theo loài.
    // Code quyết định não (học, chọn, đòi, tự đánh); LLM chỉ nói + viết, dựa trên đúng những gì não này nhớ.

    /// <summary>Việc chủ làm mà bé để ý giờ giấc (8 việc, thứ tự = cột trong bảng lịch của chủ).</summary>
    public enum OwnerAct { Visit = 0, Feed = 1, Bath = 2, Cuddle = 3, Play = 4, Hunt = 5, Bedtime = 6, Medicine = 7 }

    /// <summary>
    /// Bé tự học lịch của chủ: mỗi việc 48 ô nửa giờ (giờ trên máy). Mỗi lần chủ làm việc đó thì ô đó +1; mọi ô phai dần
    /// (nửa đời ~2,5 ngày) nên chủ đổi giờ thì khoảng 3 ngày sau bé đổi theo (thói quen càng lâu càng chậm đổi). Lâu không ai làm thì bé quen tự lo (SelfReliance).
    /// </summary>
    public sealed class OwnerModel
    {
        /// <summary>[việc × 48 ô] (OwnerAct × nửa giờ trong ngày).</summary>
        public List<float> Bins = new List<float>();

        /// <summary>Lần phai gần nhất (UTC).</summary>
        public DateTime DecayedUtc;

        /// <summary>Lần cuối chủ làm từng việc (UTC; default = chưa bao giờ).</summary>
        public List<DateTime> LastUtc = new List<DateTime>();

        /// <summary>Số lần chủ đến đúng giờ bé chờ / bé chờ mà chủ không đến (theo việc).</summary>
        public List<int> OnTime = new List<int>();
        public List<int> Missed = new List<int>();

        /// <summary>Lần bé tự nhắc trước giờ quen gần nhất (ngày yyyy-MM-dd + việc), để mỗi việc chỉ nhắc 1 lần / ngày.</summary>
        public List<string> RemindedDay = new List<string>();
    }

    /// <summary>1 ngày trong 7 ngày gần nhất bé nhớ rõ (cho nhật ký, lời nói, mong muốn).</summary>
    public sealed class DayLog
    {
        public string Day;

        /// <summary>Số lần mỗi việc chủ làm trong ngày (thứ tự OwnerAct).</summary>
        public List<int> Acts = new List<int>();

        /// <summary>Số lần bé gặp mưa / nắng gắt / ở vườn lúc đêm.</summary>
        public int Rain;
        public int Sun;
        public int Night;

        /// <summary>Số trận săn quái chủ đánh / thắng, số trận bé tự đánh.</summary>
        public int Hunts;
        public int HuntWins;
        public int AutoHunts;

        /// <summary>Bé bị bỏ đói / bẩn / buồn quá mức trong ngày (lần).</summary>
        public int Neglect;
    }

    /// <summary>
    /// Cách chủ dạy bé đánh khi săn quái (mốc 3 ghi vào đây). Bé tự đánh bắt chước đúng cách này; dạy dở thì đánh dở.
    /// Bảng [tình huống × việc] đếm có phai, giống CombatMemory nhưng cho màn săn (joystick + nút chiêu).
    /// </summary>
    public sealed class HuntStyle
    {
        public const int Situations = 6;
        public const int Actions = 7;

        /// <summary>[tình huống × việc] chủ đã chọn (có phai).</summary>
        public List<float> Counts = new List<float>();

        /// <summary>Chủ hay nhắm quái nào: gần nhất / yếu máu nhất / mạnh nhất (đếm).</summary>
        public List<float> Target = new List<float>();

        /// <summary>Khoảng cách chủ hay giữ với quái (trung bình trượt, đơn vị sân).</summary>
        public float Distance = -1f;

        /// <summary>Chủ né vùng đỏ (đòn báo trước) bao nhiêu lần / thấy bao nhiêu lần.</summary>
        public int RedSeen;
        public int RedDodged;

        /// <summary>Số trận chủ tự đánh từ đầu tới cuối (đủ ngưỡng mới mở Auto).</summary>
        public int OwnerFights;
        public int OwnerWins;
        public int AutoFights;
        public int AutoWins;
    }

    /// <summary>Não sơ sinh + cách học riêng của 1 loài (Mèo có trước; loài sau thêm dòng mới).</summary>
    public sealed class SpeciesMind
    {
        public Species Species;

        /// <summary>Cộng thêm vào 7 tính nết khởi đầu (thứ tự TraitKind).</summary>
        public float[] TraitBias;

        /// <summary>Nửa đời thói quen (giờ): nhỏ = quên giờ cũ nhanh, đổi theo chủ nhanh.</summary>
        public float HabitHalfLifeHours;

        /// <summary>Tin chủ lúc mới nở (0..1) và tốc độ tin thêm.</summary>
        public float StartTrust;
        public float TrustRate;

        /// <summary>Tự lập sẵn (mèo vốn tự lo được).</summary>
        public float StartSelfReliance;

        /// <summary>Số trận chủ phải tự đánh để bé học đủ cách đánh (mở Auto).</summary>
        public int FightsToLearn;

        /// <summary>Bộ tiếng kêu (chưa có LLM thì bé chỉ kêu): khóa trong SoundSynth.</summary>
        public string Voice;

        private static readonly SpeciesMind Cat = new SpeciesMind
        {
            Species = Species.Cat,
            // ham chơi, dạn dĩ, bám bạn, ham ăn, hiếu thắng, tò mò, lười: mèo tò mò, lười, không quá bám, ham ăn.
            TraitBias = new[] { 0.02f, 0f, -0.08f, 0.06f, 0f, 0.08f, 0.06f },
            HabitHalfLifeHours = 60f,
            StartTrust = 0.3f,
            TrustRate = 1f,
            StartSelfReliance = 0.25f,
            FightsToLearn = 10,
            Voice = "cat",
        };

        private static readonly SpeciesMind Generic = new SpeciesMind
        {
            Species = Species.Cat,
            TraitBias = new float[7],
            HabitHalfLifeHours = 60f,
            StartTrust = 0.35f,
            TrustRate = 1f,
            StartSelfReliance = 0.15f,
            FightsToLearn = 10,
            Voice = "cat",
        };

        /// <summary>Não sơ sinh của loài (loài chưa có bộ riêng thì dùng bộ chung, giữ đúng loài).</summary>
        public static SpeciesMind For(Species s)
        {
            if (s == Species.Cat) return Cat;
            return new SpeciesMind
            {
                Species = s, TraitBias = Generic.TraitBias, HabitHalfLifeHours = Generic.HabitHalfLifeHours,
                StartTrust = Generic.StartTrust, TrustRate = Generic.TrustRate, StartSelfReliance = Generic.StartSelfReliance,
                FightsToLearn = Generic.FightsToLearn, Voice = Generic.Voice,
            };
        }
    }

    /// <summary>Luật lịch của chủ + nhật ký 7 ngày (C# thuần, không ngẫu nhiên).</summary>
    public static class OwnerRules
    {
        public const int Acts = 8;
        public const int Bins = 48;
        public const int MaxDays = 7;

        /// <summary>Ô dưới mức này coi như đã quên (xóa về 0 cho file gọn).</summary>
        public const float ForgetBelow = 0.02f;

        /// <summary>Thói quen "chắc chắn" khi ô quanh giờ đó đạt mức này (≈ 3 ngày liền đúng giờ).</summary>
        public const float SureAt = 2.5f;

        public static void Fix(OwnerModel m)
        {
            if (m == null) return;
            m.Bins = BrainRules.Sized(m.Bins, Acts * Bins, 0f);
            m.LastUtc = BrainRules.Sized(m.LastUtc, Acts, default(DateTime));
            m.OnTime = BrainRules.Sized(m.OnTime, Acts, 0);
            m.Missed = BrainRules.Sized(m.Missed, Acts, 0);
            m.RemindedDay = BrainRules.Sized(m.RemindedDay, Acts, (string)null);
        }

        public static void Fix(HuntStyle h)
        {
            if (h == null) return;
            h.Counts = BrainRules.Sized(h.Counts, HuntStyle.Situations * HuntStyle.Actions, 0f);
            h.Target = BrainRules.Sized(h.Target, 3, 0f);
        }

        public static void Fix(List<DayLog> days)
        {
            if (days == null) return;
            days.RemoveAll(d => d == null || string.IsNullOrEmpty(d.Day));
            foreach (DayLog d in days) d.Acts = BrainRules.Sized(d.Acts, Acts, 0);
            while (days.Count > MaxDays) days.RemoveAt(0);
        }

        public static int BinOf(DateTime local) => local.Hour * 2 + (local.Minute >= 30 ? 1 : 0);

        /// <summary>Phai mọi ô theo thời gian trôi (nửa đời theo loài).</summary>
        public static void Decay(OwnerModel m, DateTime nowUtc, float halfLifeHours)
        {
            Fix(m);
            if (m.DecayedUtc == default || nowUtc <= m.DecayedUtc)
            {
                if (m.DecayedUtc == default) m.DecayedUtc = nowUtc;
                return;
            }
            double hours = (nowUtc - m.DecayedUtc).TotalHours;
            float k = (float)Math.Pow(0.5, hours / Math.Max(1f, halfLifeHours));
            for (int i = 0; i < m.Bins.Count; i++)
            {
                float v = m.Bins[i] * k;
                m.Bins[i] = v < ForgetBelow ? 0f : v;
            }
            m.DecayedUtc = nowUtc;
        }

        /// <summary>
        /// Chủ vừa làm 1 việc. Cùng việc cách lần trước dưới 20 phút thì coi là cùng 1 lần (cho ăn 3 món liền không tính 3 lần).
        /// Trả true nếu được tính.
        /// </summary>
        public static bool Observe(OwnerModel m, OwnerAct act, DateTime nowUtc, DateTime local, float halfLifeHours)
        {
            if (m == null) return false;
            Decay(m, nowUtc, halfLifeHours);
            int a = (int)act;
            DateTime last = m.LastUtc[a];
            if (last != default && (nowUtc - last).TotalMinutes < 20) return false;
            m.LastUtc[a] = nowUtc;
            int bin = BinOf(local);
            m.Bins[a * Bins + bin] += 1f;
            m.Bins[a * Bins + (bin + 1) % Bins] += 0.25f;   // giờ giấc không đúng phút: lan nhẹ sang 2 ô bên
            m.Bins[a * Bins + (bin + Bins - 1) % Bins] += 0.25f;
            return true;
        }

        /// <summary>Mức quen của 1 việc quanh 1 ô (ô đó + 2 ô bên).</summary>
        public static float Around(OwnerModel m, OwnerAct act, int bin)
        {
            if (m?.Bins == null || m.Bins.Count < Acts * Bins) return 0f;
            int a = (int)act * Bins;
            return m.Bins[a + bin] + 0.5f * (m.Bins[a + (bin + 1) % Bins] + m.Bins[a + (bin + Bins - 1) % Bins]);
        }

        /// <summary>
        /// Giờ quen nhất của 1 việc (ô nửa giờ, -1 = chưa có thói quen). `strength` = mức quen ở ô đó (≥ SureAt là chắc).
        /// </summary>
        public static int UsualBin(OwnerModel m, OwnerAct act, out float strength)
        {
            strength = 0f;
            int best = -1;
            for (int b = 0; b < Bins; b++)
            {
                float s = Around(m, act, b);
                if (s > strength + 1e-4f)
                {
                    strength = s;
                    best = b;
                }
            }
            return strength >= 0.5f ? best : -1;
        }

        /// <summary>Lời giờ của ô nửa giờ: 13 -> "6:30".</summary>
        public static string BinTime(int bin) => bin < 0 ? "" : (bin / 2) + ":" + (bin % 2 == 0 ? "00" : "30");

        /// <summary>Ngày hôm nay trong nhật ký 7 ngày (tạo mới nếu sang ngày, bỏ ngày cũ nhất).</summary>
        public static DayLog Today(List<DayLog> days, string day)
        {
            if (days == null) return null;
            if (days.Count > 0 && days[days.Count - 1].Day == day) return days[days.Count - 1];
            var d = new DayLog { Day = day };
            d.Acts = BrainRules.Sized(d.Acts, Acts, 0);
            days.Add(d);
            while (days.Count > MaxDays) days.RemoveAt(0);
            return d;
        }
    }
}
