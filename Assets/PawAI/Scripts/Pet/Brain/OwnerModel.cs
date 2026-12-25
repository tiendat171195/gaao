using System;
using System.Collections.Generic;

namespace PawAI.Pet
{
    // Phase 27 · Brain v2 (mốc 1): bé tự học lịch của chủ, nhật ký 7 ngày, chỗ giữ cách chủ dạy đánh, não sơ sinh theo loài.
    // Code quyết định não (học, chọn, đòi, tự đánh); LLM chỉ nói + viết, dựa trên đúng những gì não này nhớ.

    /// <summary>Việc chủ làm mà bé để ý giờ giấc (8 việc, thứ tự = cột trong bảng lịch của chủ).</summary>
    public enum OwnerAct { Visit = 0, Feed = 1, Bath = 2, Cuddle = 3, Play = 4, Hunt = 5, Bedtime = 6, Medicine = 7, Walk = 8 }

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

        /// <summary>Ngày bé đã tính "chờ hụt" cho từng việc (mỗi việc tính 1 lần / ngày).</summary>
        public List<string> MissedDay = new List<string>();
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

        /// <summary>Mốc 5: số câu chủ nói với bé hôm nay.</summary>
        public int Talks;

        /// <summary>Số ngày chủ vắng tính tới hôm nay (bé quen tự lo hơn).</summary>
        public int Neglect;

        /// <summary>Ngày đã xong và bé đã "ngẫm" xem hôm đó chủ có chăm không (tính tự lập 1 lần).</summary>
        public bool Judged;
    }

    /// <summary>
    /// Cách chủ đi săn mà bé học được (Phase 27 mốc 3; từ G75 học theo nét vẽ): chủ hay vẽ nét gì, nối mấy con vào 1 nét, có phá ấn không,
    /// có né vùng đỏ không, hay nhắm con nào, nghỉ tay bao lâu. Đủ số trận chủ tự đánh thì mở nút Tự đánh: bé vẽ y như cách chủ đã dạy.
    /// Bản lưu cũ (kiểu kéo để chạy) vẫn đọc được: số trận đã dạy, tài né và kiểu nhắm giữ nguyên, thói quen vẽ học lại từ đầu.
    /// </summary>
    public sealed class HuntStyle
    {
        /// <summary>Loại nét: 0 đường chém, 1 V nện, 2 ∧ hất, 3 Z sét, 4 xoắn ốc, 5 khoanh, 6 vuốt né, 7 chạm để chạy.</summary>
        public const int Kinds = 8;

        /// <summary>Nhắm quái: 0 gần nhất, 1 yếu máu nhất, 2 mạnh nhất (trùm / đầu đàn).</summary>
        public const int Targets = 3;

        /// <summary>Chủ tự chọn vẽ nét gì (đếm, có phai). Hình vẽ để phá ấn đếm riêng ở SealBroke, vì đó là đề bài chứ không phải thói quen.</summary>
        public List<float> Strokes = new List<float>();

        /// <summary>Đường chém của chủ hay bắt đầu từ con nào: gần nhất / yếu máu nhất / mạnh nhất (đếm, có phai).</summary>
        public List<float> Target = new List<float>();

        /// <summary>1 đường chém của chủ xuyên trung bình mấy con (trung bình trượt). -1 = chưa biết.</summary>
        public float Chain = -1f;

        /// <summary>Xong 1 nét, chủ nghỉ tay trung bình mấy giây rồi mới vẽ tiếp (trung bình trượt). -1 = chưa biết.</summary>
        public float Rest = -1f;

        /// <summary>Tay chủ vẽ nhanh cỡ nào: mét bãi mỗi giây (trung bình trượt). -1 = chưa biết.</summary>
        public float Speed = -1f;

        /// <summary>Phong độ gần đây của chủ (có phai): số trận / tổng điểm (thắng = phần máu còn lại quy ra 0,5..1, thua = 0).</summary>
        public float FormFights;
        public float FormScore;

        /// <summary>Quái mang ấn: số lớp ấn đã thấy / chủ vẽ đúng hình phá được (có phai).</summary>
        public float SealSeen;
        public float SealBroke;

        /// <summary>Có ấn trên bãi và còn đủ mực: số lần chủ nhấc tay / số lần nét đó đúng là hình phá ấn (có phai).</summary>
        public float SealAsked;
        public float SealDrawn;

        /// <summary>Chủ né vùng đỏ (đòn báo trước) bao nhiêu lần / thấy bao nhiêu lần (có phai).</summary>
        public float RedSeen;
        public float RedDodged;

        /// <summary>Số trận chủ tự đánh (đủ ngưỡng của loài mới mở Tự đánh).</summary>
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

        /// <summary>Bộ tiếng kêu (chưa có LLM thì bé chỉ kêu): khóa trong SoundBank.</summary>
        public string Voice;

        /// <summary>Mốc 5: nghe 1 lệnh / tên mình bao nhiêu lần thì bé hiểu.</summary>
        public int HearsToLearn = 3;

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
        public const int Acts = 9;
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
            m.MissedDay = BrainRules.Sized(m.MissedDay, Acts, (string)null);
        }

        public static void Fix(HuntStyle h)
        {
            if (h == null) return;
            h.Strokes = Exact(h.Strokes, HuntStyle.Kinds);   // đổi bố cục thì đếm lại từ đầu
            h.Target = Exact(h.Target, HuntStyle.Targets);
            if (float.IsNaN(h.Chain) || h.Chain > 20f) h.Chain = -1f;
            if (float.IsNaN(h.Rest) || h.Rest > 20f) h.Rest = -1f;
            if (float.IsNaN(h.Speed) || h.Speed > 60f) h.Speed = -1f;
            h.FormFights = h.FormFights > 0f && !float.IsInfinity(h.FormFights) ? h.FormFights : 0f;
            h.FormScore = h.FormScore > 0f ? Math.Min(h.FormFights, h.FormScore) : 0f;
            h.SealSeen = Math.Max(0f, h.SealSeen);
            h.SealBroke = Math.Max(0f, Math.Min(h.SealSeen, h.SealBroke));
            h.SealAsked = Math.Max(0f, h.SealAsked);
            h.SealDrawn = Math.Max(0f, Math.Min(h.SealAsked, h.SealDrawn));
            h.RedSeen = Math.Max(0f, h.RedSeen);
            h.RedDodged = Math.Max(0f, Math.Min(h.RedSeen, h.RedDodged));
            h.OwnerFights = Math.Max(0, h.OwnerFights);
            h.AutoFights = Math.Max(0, h.AutoFights);
        }

        private static List<float> Exact(List<float> list, int n)
        {
            if (list == null || list.Count != n) return BrainRules.Sized(null, n, 0f);
            for (int i = 0; i < n; i++)
                if (float.IsNaN(list[i]) || list[i] < 0f) list[i] = 0f;
            return list;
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

        // ------------------------------------------------------------------ mốc 2: chờ, nhắc, tin, tự lập

        /// <summary>Bé nhắc trước giờ quen bấy nhiêu phút (6:30 cho bữa 7:00).</summary>
        public const int RemindBeforeMinutes = 30;

        /// <summary>Quá giờ quen bấy nhiêu phút mà chủ chưa làm thì tính là bé chờ hụt.</summary>
        public const int MissAfterMinutes = 90;

        /// <summary>Tin chủ dưới mức này thì bé không trông chờ (không ra ngóng, không nhắc).</summary>
        public const float ExpectMinTrust = 0.2f;

        /// <summary>Tự lập từ mức này thì bé tự lo, không trông chờ chủ.</summary>
        public const float SelfRelianceNoWait = 0.6f;

        /// <summary>Việc bé có thể chờ / nhắc (ghé vườn thì chủ đang ở đây rồi nên không nhắc).</summary>
        public static readonly OwnerAct[] Expectable = { OwnerAct.Feed, OwnerAct.Bath, OwnerAct.Play, OwnerAct.Bedtime, OwnerAct.Walk };

        /// <summary>Giờ quen (phút trong ngày, giữa ô nửa giờ là :00 / :30) của việc đã thành nếp chắc; -1 = chưa.</summary>
        public static int SureMinute(OwnerModel m, OwnerAct act)
        {
            int bin = UsualBin(m, act, out float s);
            return bin >= 0 && s >= SureAt ? bin * 30 : -1;
        }

        /// <summary>Số phút từ `a` tới `b` trong vòng 24 giờ (âm = đã qua), trong khoảng -720..720.</summary>
        public static int MinutesUntil(int fromMinute, int toMinute)
        {
            int d = ((toMinute - fromMinute) % 1440 + 1440) % 1440;
            return d > 720 ? d - 1440 : d;
        }

        private static int MinuteOf(DateTime local) => local.Hour * 60 + local.Minute;

        /// <summary>Chủ đã làm việc này trong `minutes` phút vừa qua chưa.</summary>
        public static bool DoneWithin(OwnerModel m, OwnerAct act, DateTime nowUtc, double minutes)
        {
            DateTime last = m?.LastUtc != null && (int)act < m.LastUtc.Count ? m.LastUtc[(int)act] : default;
            return last != default && (nowUtc - last).TotalMinutes <= minutes && last <= nowUtc;
        }

        /// <summary>
        /// Bé đang trông chờ chủ làm việc gì (trong khoảng 30 phút trước tới 30 phút sau giờ quen, chủ chưa làm, bé tin chủ,
        /// chưa quen tự lo). null = không chờ gì. Gần giờ nhất thì ưu tiên.
        /// </summary>
        public static OwnerAct? Expecting(BrainData b, DateTime nowUtc, DateTime local)
        {
            if (b?.Owner == null || b.Trust < ExpectMinTrust || b.SelfReliance >= SelfRelianceNoWait) return null;
            int now = MinuteOf(local);
            OwnerAct? best = null;
            int bestGap = int.MaxValue;
            foreach (OwnerAct act in Expectable)
            {
                int at = SureMinute(b.Owner, act);
                if (at < 0) continue;
                int until = MinutesUntil(now, at);
                if (until > RemindBeforeMinutes || until < -RemindBeforeMinutes) continue;
                if (DoneWithin(b.Owner, act, nowUtc, 120)) continue;
                int gap = Math.Abs(until);
                if (gap < bestGap)
                {
                    bestGap = gap;
                    best = act;
                }
            }
            return best;
        }

        /// <summary>Bé có tự nhắc việc này hôm nay chưa; chưa thì đánh dấu đã nhắc và trả true (mỗi việc 1 lần / ngày).</summary>
        public static bool TakeReminder(OwnerModel m, OwnerAct act, string day)
        {
            Fix(m);
            if (m.RemindedDay[(int)act] == day) return false;
            m.RemindedDay[(int)act] = day;
            return true;
        }

        /// <summary>Chủ vừa làm việc đúng lúc bé chờ không (±45 phút quanh giờ quen chắc).</summary>
        public static bool OnTime(OwnerModel m, OwnerAct act, DateTime local)
        {
            int at = SureMinute(m, act);
            return at >= 0 && Math.Abs(MinutesUntil(MinuteOf(local), at)) <= 45;
        }

        /// <summary>
        /// Những việc bé đã chờ hụt hôm nay (quá giờ quen MissAfterMinutes mà chủ không làm từ 60 phút trước giờ quen). Mỗi việc
        /// tính 1 lần / ngày; trả danh sách việc vừa tính.
        /// </summary>
        public static List<OwnerAct> TakeMisses(OwnerModel m, DateTime nowUtc, DateTime local, string day)
        {
            var list = new List<OwnerAct>();
            if (m == null) return list;
            Fix(m);
            int now = MinuteOf(local);
            foreach (OwnerAct act in Expectable)
            {
                if (act == OwnerAct.Walk) continue;   // đi dạo là chuyện thư giãn: bé chờ, nhắc, nhưng không giận khi bạn bận
                int at = SureMinute(m, act);
                if (at < 0 || m.MissedDay[(int)act] == day) continue;
                int since = -MinutesUntil(now, at);   // đã qua giờ quen bao nhiêu phút
                if (since < MissAfterMinutes || since > 600 || at > now) continue;   // chỉ tính giờ quen của chính hôm nay
                if (DoneWithin(m, act, nowUtc, since + 60)) continue;
                m.MissedDay[(int)act] = day;
                m.Missed[(int)act]++;
                list.Add(act);
            }
            return list;
        }

        /// <summary>Đầu câu của mỗi việc trong lời "bé để ý thấy" (gửi LLM).</summary>
        public static string LineStart(OwnerAct act)
        {
            switch (act)
            {
                case OwnerAct.Visit: return "Bạn hay ghé vườn lúc ";
                case OwnerAct.Feed: return "Bạn hay cho bé ăn lúc ";
                case OwnerAct.Bath: return "Bạn hay tắm cho bé lúc ";
                case OwnerAct.Cuddle: return "Bạn hay vuốt ve bé lúc ";
                case OwnerAct.Play: return "Bạn hay chơi với bé lúc ";
                case OwnerAct.Hunt: return "Bạn hay dẫn bé đi săn lúc ";
                case OwnerAct.Bedtime: return "Bạn hay cho bé đi ngủ lúc ";
                case OwnerAct.Walk: return "Bạn hay dẫn bé đi dạo lúc ";
                default: return "Bạn hay cho bé uống thuốc lúc ";
            }
        }

        /// <summary>Thói quen đã chắc của chủ thành lời cho LLM (tối đa 3, chắc nhất trước): "Bạn hay cho bé ăn lúc 7:00".</summary>
        public static List<string> HabitLines(OwnerModel m)
        {
            var found = new List<KeyValuePair<float, string>>();
            if (m?.Bins == null || m.Bins.Count < Acts * Bins) return new List<string>();
            for (int a = 0; a < Acts; a++)
            {
                int bin = UsualBin(m, (OwnerAct)a, out float s);
                if (bin >= 0 && s >= SureAt) found.Add(new KeyValuePair<float, string>(s, LineStart((OwnerAct)a) + BinTime(bin)));
            }
            found.Sort((x, y) => y.Key.CompareTo(x.Key));
            var lines = new List<string>();
            for (int i = 0; i < found.Count && i < 3; i++) lines.Add(found[i].Value);
            return lines;
        }

        /// <summary>Bé tin chủ / tự lập thế nào, thành lời cho LLM (null = bình thường, không nói).</summary>
        public static string TrustLine(BrainData b)
        {
            if (b == null) return null;
            if (b.SelfReliance >= SelfRelianceNoWait) return "Bé quen tự lo, ít trông chờ bạn";
            if (b.Trust >= 0.75f) return "Bé rất tin bạn, tới giờ là biết bạn sẽ tới";
            if (b.Trust < ExpectMinTrust) return "Bé chưa tin bạn lắm, hay phải chờ hụt";
            return null;
        }

        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;

        /// <summary>Đổi độ tin chủ (dương = tin thêm; càng gần 2 đầu càng chậm).</summary>
        public static void AddTrust(BrainData b, float delta)
        {
            if (b == null) return;
            b.Trust = Clamp01(b.Trust + (delta > 0f ? delta * (1f - b.Trust) : delta * (0.3f + b.Trust)));
        }

        /// <summary>Đổi độ tự lập (dương = quen tự lo hơn).</summary>
        public static void AddSelfReliance(BrainData b, float delta)
        {
            if (b == null) return;
            b.SelfReliance = Clamp01(b.SelfReliance + delta);
        }

        /// <summary>Số việc chăm thật chủ làm trong ngày (cho ăn, tắm, vuốt, chơi, cho ngủ, cho thuốc).</summary>
        public static int CareCount(DayLog d)
        {
            if (d?.Acts == null || d.Acts.Count < Acts) return 0;
            return d.Acts[(int)OwnerAct.Feed] + d.Acts[(int)OwnerAct.Bath] + d.Acts[(int)OwnerAct.Cuddle] + d.Acts[(int)OwnerAct.Play]
                   + d.Acts[(int)OwnerAct.Bedtime] + d.Acts[(int)OwnerAct.Medicine];
        }

        /// <summary>
        /// Những ngày đã qua chưa ngẫm: trả số ngày chủ ở vườn mà không chăm gì (bé quen tự lo hơn). Mỗi ngày ngẫm 1 lần.
        /// </summary>
        public static int JudgePastDays(List<DayLog> days, string today)
        {
            int empty = 0;
            if (days == null) return 0;
            foreach (DayLog d in days)
            {
                if (d == null || d.Judged || d.Day == today) continue;
                d.Judged = true;
                if (CareCount(d) == 0) empty++;
            }
            return empty;
        }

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
