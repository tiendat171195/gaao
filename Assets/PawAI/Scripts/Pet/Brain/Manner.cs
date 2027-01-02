using System;
using System.Collections.Generic;

namespace PawAI.Pet
{
    /// <summary>Bé đáp lại thế nào khi bạn chạm vào.</summary>
    public enum TapStyle
    {
        Hop = 0,        // nhảy lên mừng
        Nuzzle = 1,     // dụi đầu, lim dim, gừ nhẹ
        BellyUp = 2,    // tin bạn lắm: lăn ngửa phơi bụng
        StepBack = 3,   // giật mình, lùi ra rồi mới ngoái nhìn
        PawBat = 4,     // giơ chân khều tay bạn
        TurnAway = 5,   // quay lưng liếm lông, làm như không quan tâm
        Sniff = 6,      // ngửi ngửi ngón tay bạn
    }

    /// <summary>Bé làm gì khi bạn thôi vuốt.</summary>
    public enum AfterPetStyle
    {
        Hop = 0,        // nhảy lên vui
        AskMore = 1,    // khều tay đòi vuốt tiếp
        GroomSelf = 2,  // ngồi liếm lại lông cho gọn
        WalkOff = 3,    // đủ rồi, đi chỗ khác
        Doze = 4,       // ngáp, lim dim
    }

    /// <summary>
    /// G109 · Dáng điệu riêng của bé, tính thẳng từ bộ não (tính nết đang lớn theo cách nuôi + nét bẩm sinh + bé có quý bạn không). Trước đây bộ não
    /// chỉ chọn bé LÀM GÌ; lớp này quyết bé làm KIỂU GÌ: đi nhanh hay lững thững, có hay quay ra nhìn bạn, chạm vào thì mừng hay né, kêu nhiều hay ít.
    /// Không lưu: não đổi thì dáng điệu đổi theo ngay. C# thuần, View chỉ đọc số.
    /// </summary>
    public sealed class Manner
    {
        /// <summary>Nhân tốc độ bé tự đi (0,76..1,26).</summary>
        public float Pace = 1f;

        /// <summary>Bước nảy, đuôi dựng (0..0,55) / đi thấp người, rón rén (0..0,3): cộng vào dáng theo nhu cầu.</summary>
        public float Bounce, Low;

        /// <summary>Lúc đứng rảnh, phần thời gian bé quay mặt ra nhìn bạn (0..0,7).</summary>
        public float Gaze = 0.2f;

        /// <summary>Nhân thời gian đứng nghỉ giữa 2 việc (bé hiếu động ngắn, bé lười dài).</summary>
        public float Rest = 1f;

        /// <summary>Lúc đi loanh quanh: cơ hội chạy thay vì đi, nhân tầm đi xa.</summary>
        public float RunChance = 0.15f, Roam = 1f;

        /// <summary>Bé hay kêu tới đâu (0,2..1) và giọng lệch bao nhiêu (±3%: tiếng thật kéo nhiều nghe giả).</summary>
        public float Chatty = 0.7f, Pitch = 1f;

        /// <summary>Trọng số từng kiểu đáp lại (theo <see cref="TapStyle"/> / <see cref="AfterPetStyle"/>, tổng = 1).</summary>
        public readonly float[] Taps = new float[MannerRules.TapCount];
        public readonly float[] AfterPets = new float[MannerRules.AfterPetCount];

        /// <summary>Kiểu bé hay làm nhất.</summary>
        public TapStyle Tap => (TapStyle)MannerRules.Top(Taps);
        public AfterPetStyle AfterPet => (AfterPetStyle)MannerRules.Top(AfterPets);

        /// <summary>Các trục tính nết 0..1 mà mọi số ở trên tính ra từ đó (G111: gửi cho máy người khác để bé hiện đúng nét ở nhà bạn, công viên).</summary>
        public float Energy { get; internal set; } = 0.5f;
        public float Close { get; internal set; } = 0.5f;
        public float Timid { get; internal set; } = 0.5f;
        public float Lazy { get; internal set; } = 0.5f;
        public float Curious { get; internal set; } = 0.5f;
        public float Groomer { get; internal set; } = 0.5f;
        public float Bold { get; internal set; } = 0.5f;
        public float Rival { get; internal set; } = 0.5f;
        public float Trust { get; internal set; } = 0.5f;

        /// <summary>Kiêu: không quấn người mà lại dạn.</summary>
        public float Proud { get; internal set; } = 0.35f;
    }

    public static class MannerRules
    {
        public const int TapCount = 7, AfterPetCount = 5;

        /// <summary>Lúc đứng rảnh: mỗi vòng bấy nhiêu giây bé nhìn bạn một lúc (dài ngắn theo <see cref="Manner.Gaze"/>).</summary>
        public const float GazeCycle = 9f;

        /// <summary>Bé còn nhỏ thì nét riêng còn nhạt, càng lớn càng rõ.</summary>
        private static readonly float[] Contrast = { 1.25f, 1.45f, 1.65f, 1.8f, 1.9f };

        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
        private static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        private static float Over(float v, float from) => Clamp01((v - from) / (1f - from));

        /// <summary>Tính dáng điệu từ não. `stage` = giai đoạn lớn 0..4. Não thiếu thì trả dáng trung bình.</summary>
        public static Manner Of(BrainData b, int stage)
        {
            if (b?.Recall?.Quirks == null)
            {
                var plain = new Manner();
                plain.Taps[0] = plain.AfterPets[0] = 1f;
                return plain;
            }
            float gain = Contrast[Math.Max(0, Math.Min(Contrast.Length - 1, stage))];
            float Sharp(float v) => Clamp01(0.5f + (v - 0.5f) * gain);
            float T(TraitKind k) => BrainRules.Trait(b, k);
            Quirks q = b.Recall.Quirks;
            float fond = Clamp01(0.5f + 0.5f * RecallRules.Affinity(b.Recall, "player")), trust = Clamp01(b.Trust);

            return From(new[]
            {
                Sharp(0.45f * T(TraitKind.Playful) + 0.25f * q.Restless + 0.3f * (1f - T(TraitKind.Lazy))),
                Sharp(0.4f * T(TraitKind.Clingy) + 0.3f * q.Social + 0.3f * fond),
                Sharp(0.65f * (1f - T(TraitKind.Brave)) + 0.35f * q.Wary),
                Sharp(0.65f * T(TraitKind.Lazy) + 0.35f * q.Napper),
                Sharp(T(TraitKind.Curious)), Sharp(q.Groomer), Sharp(T(TraitKind.Brave)), Sharp(T(TraitKind.Competitive)), trust,
            });
        }

        /// <summary>Số trục của <see cref="From"/>: Energy, Close, Timid, Lazy, Curious, Groomer, Bold, Rival, Trust (đúng thứ tự này trong <see cref="PetWays"/>).</summary>
        public const int AxisCount = 9;

        public static float[] Axes(Manner m) => new[] { m.Energy, m.Close, m.Timid, m.Lazy, m.Curious, m.Groomer, m.Bold, m.Rival, m.Trust };

        /// <summary>Dáng điệu từ các trục tính nết.</summary>
        public static Manner From(float[] axes)
        {
            if (axes == null || axes.Length != AxisCount) throw new ArgumentException("cần " + AxisCount + " trục", nameof(axes));
            var m = new Manner();
            float energy = m.Energy = Clamp01(axes[0]), close = m.Close = Clamp01(axes[1]), timid = m.Timid = Clamp01(axes[2]), lazy = m.Lazy = Clamp01(axes[3]),
                  curious = m.Curious = Clamp01(axes[4]), groomer = m.Groomer = Clamp01(axes[5]), bold = m.Bold = Clamp01(axes[6]), rival = m.Rival = Clamp01(axes[7]),
                  trust = m.Trust = Clamp01(axes[8]);
            float proud = m.Proud = (1f - close) * (0.35f + 0.65f * bold);

            m.Pace = Lerp(0.76f, 1.26f, energy);
            m.Bounce = 0.55f * Over(0.7f * energy + 0.3f * bold, 0.45f);
            m.Low = 0.3f * Over(timid, 0.6f);
            m.Gaze = Lerp(0.05f, 0.7f, close);
            m.Rest = Lerp(0.65f, 1.7f, 0.6f * lazy + 0.4f * (1f - energy));
            m.RunChance = Lerp(0.02f, 0.45f, energy);
            m.Roam = Lerp(0.6f, 1.35f, 0.6f * curious + 0.4f * (1f - timid));
            m.Chatty = Lerp(0.2f, 1f, 0.5f * close + 0.3f * energy + 0.2f * (1f - timid));
            m.Pitch = Lerp(0.97f, 1.03f, 0.5f + 0.5f * (timid - bold));

            m.Taps[(int)TapStyle.Hop] = 0.25f + 0.6f * energy * (0.4f + 0.6f * close);
            m.Taps[(int)TapStyle.Nuzzle] = 0.15f + 0.95f * close * (1f - 0.55f * energy);
            m.Taps[(int)TapStyle.BellyUp] = close * (0.3f + 0.7f * lazy) * (1f - timid) * (0.4f + 0.6f * trust) * 1.3f;
            m.Taps[(int)TapStyle.StepBack] = timid * (1.15f - 0.55f * close - 0.45f * trust);
            m.Taps[(int)TapStyle.PawBat] = energy * (0.35f + 0.65f * rival) * bold * 1.15f;
            m.Taps[(int)TapStyle.TurnAway] = proud * (0.55f + 0.55f * groomer) * (1f - 0.5f * timid);
            m.Taps[(int)TapStyle.Sniff] = 0.95f * curious * (1f - 0.5f * close) * (1f - 0.4f * energy);
            Peak(m.Taps);

            m.AfterPets[(int)AfterPetStyle.Hop] = 0.25f + 0.65f * energy * (0.4f + 0.6f * close);
            m.AfterPets[(int)AfterPetStyle.AskMore] = 1.05f * close * (0.55f + 0.45f * (1f - lazy));
            m.AfterPets[(int)AfterPetStyle.GroomSelf] = groomer * (0.95f - 0.45f * close);
            m.AfterPets[(int)AfterPetStyle.WalkOff] = (1f - close) * (0.45f + 0.5f * Math.Max(timid, energy));
            m.AfterPets[(int)AfterPetStyle.Doze] = lazy * (0.95f - 0.5f * energy);
            Peak(m.AfterPets);
            return m;
        }

        /// <summary>Nâng kiểu trội lên hẳn (mũ 3) rồi chia cho tổng = 1: phần lớn lần bé làm đúng nết của mình, thỉnh thoảng đổi cho đỡ máy móc.</summary>
        private static void Peak(float[] w)
        {
            float sum = 0f;
            for (int i = 0; i < w.Length; i++)
            {
                float v = Math.Max(0f, w[i]);
                w[i] = v * v * v;
                sum += w[i];
            }
            for (int i = 0; i < w.Length; i++) w[i] = sum > 1e-6f ? w[i] / sum : i == 0 ? 1f : 0f;
        }

        internal static int Top(float[] w)
        {
            int best = 0;
            for (int i = 1; i < w.Length; i++)
                if (w[i] > w[best]) best = i;
            return best;
        }

        private static int Roll(float[] w, double roll)
        {
            double at = Math.Max(0.0, Math.Min(0.999999, roll));
            for (int i = 0; i < w.Length; i++)
                if ((at -= w[i]) < 0.0) return i;
            return Top(w);
        }

        public static TapStyle PickTap(Manner m, double roll) => m == null ? TapStyle.Hop : (TapStyle)Roll(m.Taps, roll);

        public static AfterPetStyle PickAfterPet(Manner m, double roll) => m == null ? AfterPetStyle.Hop : (AfterPetStyle)Roll(m.AfterPets, roll);

        /// <summary>Đứng rảnh tới giây `clock`: bé có đang quay ra nhìn bạn không (từng lúc một, không nhìn chằm chằm).</summary>
        public static bool Glancing(Manner m, float clock)
        {
            if (m == null) return false;
            float t = clock % GazeCycle;
            return t > GazeCycle * (1f - m.Gaze);
        }

        /// <summary>Dáng lúc rảnh của mèo: bé nào hay làm dáng nào. Loài khác giữ bộ dáng của loài.</summary>
        private static readonly IdleAct[] CatIdles =
            { IdleAct.Groom, IdleAct.Stretch, IdleAct.TailFlick, IdleAct.RollOver, IdleAct.Sniff, IdleAct.ScanAround, IdleAct.Sit };

        public static float IdleWeight(Manner m, IdleAct a)
        {
            switch (a)
            {
                case IdleAct.Groom: return 0.15f + 1.1f * m.Groomer;
                case IdleAct.Stretch: return 0.2f + 0.8f * m.Lazy;
                case IdleAct.TailFlick: return 0.25f + 0.6f * m.Energy;
                case IdleAct.RollOver: return (0.1f + 0.9f * m.Close) * (1f - 0.8f * m.Timid);
                case IdleAct.Sniff: return 0.1f + 1.1f * m.Curious;
                case IdleAct.ScanAround: return 0.1f + 1.1f * m.Timid;
                case IdleAct.Sit: return 0.2f + 0.7f * m.Proud;
                default: return 0.5f;
            }
        }

        /// <summary>Chọn dáng lúc rảnh. null = để thân bé tự chọn như cũ.</summary>
        public static IdleAct? PickIdle(Manner m, Species species, double roll)
        {
            if (m == null || species != Species.Cat) return null;
            var w = new float[CatIdles.Length];
            for (int i = 0; i < w.Length; i++)
            {
                float v = IdleWeight(m, CatIdles[i]);
                w[i] = v * v;
            }
            float sum = 0f;
            foreach (float v in w) sum += v;
            for (int i = 0; i < w.Length; i++) w[i] /= sum;
            return CatIdles[Roll(w, roll)];
        }

        private static readonly string[] TapWords =
            { "nhảy lên mừng", "dụi đầu vào tay", "lăn ngửa phơi bụng", "giật mình lùi ra", "giơ chân khều tay", "quay lưng liếm lông", "ngửi ngửi ngón tay" };
        private static readonly string[] AfterPetWords = { "nhảy lên vui", "đòi vuốt tiếp", "ngồi liếm lại lông", "bỏ đi chỗ khác", "ngáp lim dim" };

        public static string Word(TapStyle s) => TapWords[(int)s];
        public static string Word(AfterPetStyle s) => AfterPetWords[(int)s];

        /// <summary>1 dòng cho bảng DEV / test.</summary>
        public static string Describe(Manner m)
        {
            var parts = new List<string>
            {
                m.Pace > 1.1f ? "đi thoăn thoắt" : m.Pace < 0.92f ? "đi lững thững" : "đi vừa vừa",
                m.Gaze > 0.45f ? "hay nhìn bạn" : m.Gaze < 0.22f ? "ít nhìn bạn" : "thỉnh thoảng nhìn bạn",
                "chạm: " + Word(m.Tap), "thôi vuốt: " + Word(m.AfterPet),
                m.Chatty > 0.7f ? "nói nhiều" : m.Chatty < 0.45f ? "ít kêu" : "kêu vừa",
            };
            return string.Join(" · ", parts);
        }
    }
}
