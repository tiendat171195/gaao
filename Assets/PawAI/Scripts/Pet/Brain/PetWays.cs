using System;
using System.Collections.Generic;
using System.Text;

namespace PawAI.Pet
{
    /// <summary>
    /// G111 · Nét của 1 bé gói gọn để mang sang nhà bạn và công viên: 9 trục tính nết (<see cref="MannerRules.Axes"/>, mỗi trục 21 nấc) + các nết riêng
    /// (lúc nào, cử chỉ gì). Máy chủ chuyển mã này cho máy người khác nên họ thấy đúng bé đó cư xử thế nào. Chỉ có bấy nhiêu: không có lời bé nói, ký ức,
    /// câu chuyện hay giờ giấc của chủ.
    /// </summary>
    public sealed class PetWays
    {
        private const char Version = '1', AxisZero = 'A', ActZero = 'a';
        private const int Steps = 20;
        public const int MaxLength = 1 + MannerRules.AxisCount + RitualRules.Max * 2;

        private readonly int[] _acts = new int[RitualRules.CueCount];

        private PetWays(float[] axes)
        {
            Manner = MannerRules.From(axes);
            for (int i = 0; i < _acts.Length; i++) _acts[i] = -1;
        }

        public Manner Manner { get; }

        /// <summary>Cử chỉ riêng bé làm ở lúc này (-1 = không có).</summary>
        public int ActAt(RitualCue cue) => _acts[(int)cue];

        /// <summary>1 cử chỉ riêng để khoe với bé khác. -1 = bé chưa có nết riêng.</summary>
        public int AnyAct
        {
            get
            {
                foreach (int a in _acts)
                    if (a >= 0) return a;
                return -1;
            }
        }

        /// <summary>Nét lúc này của bé có bộ não này. null = chưa có não.</summary>
        public static PetWays Of(BrainData b, int stage)
        {
            if (b?.Recall?.Quirks == null) return null;
            var w = new PetWays(MannerRules.Axes(MannerRules.Of(b, stage)));
            if (b.Rituals != null)
                foreach (Ritual r in b.Rituals)
                    if (r != null && r.Cue >= 0 && r.Cue < RitualRules.CueCount && r.Act >= 0 && r.Act < RitualRules.ActCount) w._acts[r.Cue] = r.Act;
            return Read(w.Write());   // máy mình cũng dùng bản đã làm tròn: 2 máy tính ra y hệt nhau
        }

        public string Write()
        {
            var sb = new StringBuilder(MaxLength).Append(Version);
            foreach (float v in MannerRules.Axes(Manner)) sb.Append((char)(AxisZero + (int)Math.Round(v * Steps)));
            int n = 0;
            for (int c = 0; c < _acts.Length && n < RitualRules.Max; c++)
            {
                if (_acts[c] < 0) continue;
                sb.Append((char)('0' + c)).Append((char)(ActZero + _acts[c]));
                n++;
            }
            return sb.ToString();
        }

        /// <summary>Đọc mã từ mạng. Thiếu, sai, lạ = null (bé đó đi dáng chung), không bao giờ ném lỗi.</summary>
        public static PetWays Read(string code)
        {
            int head = 1 + MannerRules.AxisCount;
            if (code == null || code.Length < head || code.Length > MaxLength || code[0] != Version || (code.Length - head) % 2 != 0) return null;
            var axes = new float[MannerRules.AxisCount];
            for (int i = 0; i < axes.Length; i++)
            {
                int v = code[1 + i] - AxisZero;
                if (v < 0 || v > Steps) return null;
                axes[i] = v / (float)Steps;
            }
            var w = new PetWays(axes);
            for (int i = head; i < code.Length; i += 2)
            {
                int cue = code[i] - '0', act = code[i + 1] - ActZero;
                if (cue < 0 || cue >= RitualRules.CueCount || act < 0 || act >= RitualRules.ActCount) return null;
                w._acts[cue] = act;
            }
            return w;
        }

        /// <summary>Máy chủ: chỉ cho qua mã đúng khuôn.</summary>
        public static string Clean(string code) => Read(code)?.Write();

        /// <summary>Bé hàng xóm của game không có não thật: nét cố định theo mã DNA của bé đó, nên máy nào cũng thấy như nhau. Mỗi bé hẳn một kiểu.</summary>
        public static PetWays Neighbour(string dna, int stage)
        {
            uint h = 2166136261u;
            foreach (char ch in dna ?? "") h = (h ^ ch) * 16777619u;
            float Roll()
            {
                h ^= h << 13;
                h ^= h >> 17;
                h ^= h << 5;
                float v = (h >> 8) % 1000u / 999f * 2f - 1f;
                return 0.5f + 0.45f * Math.Sign(v) * (float)Math.Sqrt(Math.Abs(v));   // dồn về 2 đầu: ít bé lưng chừng
            }
            if (h == 0) h = 1;
            float energy = Roll(), close = Roll(), timid = Roll();
            var w = new PetWays(new[] { energy, close, timid, 0.8f * (1f - energy) + 0.2f * Roll(), Roll(), Roll(), 0.8f * (1f - timid) + 0.2f * Roll(), Roll(), 0.6f });
            for (int i = Math.Min(3, Math.Max(0, stage) + 1); i > 0; i--)
                w._acts[(int)(Roll() * 7.99f)] = (int)(Roll() * 11.99f);
            return Read(w.Write());
        }

        /// <summary>Bảng DEV: bé trái tính hẳn với bé này, để đứng cạnh nhau mà so.</summary>
        public static PetWays Opposite(PetWays w)
        {
            float[] a = MannerRules.Axes(w.Manner);
            for (int i = 0; i < a.Length; i++) a[i] = a[i] >= 0.5f ? 0.1f : 0.9f;
            var o = new PetWays(a);
            for (int c = 0; c < RitualRules.CueCount; c++)
                if (w._acts[c] >= 0) o._acts[c] = (w._acts[c] + 5) % RitualRules.ActCount;
            return Read(o.Write());
        }

        // ------------------------------------------------------------------ chơi với bé khác

        /// <summary>Bé thích trò này tới đâu (1 = bình thường). `act` = số của MeetAct: 1 rượt đuổi, 2 đánh đùa, 3 liếm lông, 4 nằm cạnh, 5 nhảy nhót, 6 hát đối, 8 cờ ca-rô.</summary>
        public static float Like(Manner m, int act)
        {
            if (m == null) return 1f;
            float v;
            switch (act)
            {
                case 1: v = 0.7f * m.Energy + 0.3f * m.Curious; break;
                case 2: v = 0.55f * m.Rival + 0.45f * m.Bold; break;
                case 3: v = 0.6f * m.Groomer + 0.4f * m.Close; break;
                case 4: v = 0.65f * m.Lazy + 0.35f * m.Close; break;
                case 5: v = 0.55f * m.Energy + 0.45f * m.Close; break;
                case 6: v = (m.Chatty - 0.2f) / 0.8f; break;
                case 8: v = 0.55f * m.Curious + 0.25f * m.Rival + 0.2f * (1f - m.Energy); break;   // tò mò, hiếu thắng, ngồi yên được
                default: return 1f;
            }
            return 0.25f + 3f * v * v;
        }
    }
}
