using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace PawAI.Pet
{
    /// <summary>Trạng thái LLM trên máy: chưa có model / đang nạp / sẵn sàng / lỗi / tắt.</summary>
    public enum LocalLlmState { Missing = 0, Loading = 1, Ready = 2, Failed = 3, Off = 4 }

    /// <summary>1 lần nhờ LLM trên máy viết chữ (lời nhắc hệ thống cố định nằm ở bộ chạy, để model giữ sẵn trong bộ nhớ đệm).</summary>
    public sealed class LlmCall
    {
        public string User;

        /// <summary>Ngữ pháp GBNF của llama.cpp ép model nhỏ trả đúng khuôn (null = viết tự do).</summary>
        public string Grammar;

        public int MaxTokens = 160;
        public float Temperature = 0.7f;
    }

    /// <summary>
    /// LLM nhỏ chạy ngay trên điện thoại (Phase 14.3). Bộ chạy thật dùng plugin LLMUnity (llama.cpp), nằm ở assembly
    /// PawAI.Mind.Llama, chỉ biên dịch khi có define PAWAI_LLM (cài plugin rồi mới bật), tự đăng ký qua <see cref="LocalLlmRegistry"/>.
    /// Mọi callback chạy trên luồng chính.
    /// </summary>
    public interface ILocalLlm
    {
        LocalLlmState State { get; }
        string Error { get; }

        /// <summary>Nạp model (file .gguf đã có trên máy). Đang nạp / đã nạp thì thôi.</summary>
        void Load(string modelPath, string systemPrompt);

        /// <summary>Viết chữ. `done(null)` nếu lỗi / bị hủy / chưa sẵn sàng.</summary>
        void Generate(LlmCall call, Action<string> done);

        /// <summary>Hủy lần viết đang chạy.</summary>
        void Cancel();

        /// <summary>Giải phóng model khỏi bộ nhớ.</summary>
        void Unload();
    }

    /// <summary>Bộ chạy LLM trên máy tự đăng ký vào đây (null = chưa cài plugin → bé dùng bộ não cục bộ).</summary>
    public static class LocalLlmRegistry
    {
        public static Func<ILocalLlm> Factory { get; set; }

        public static ILocalLlm Create() => Factory?.Invoke();
    }

    /// <summary>1 model tải về được (file GGUF).</summary>
    public sealed class LocalModelInfo
    {
        public string Id;
        public string Name;
        public string File;
        public string Url;

        /// <summary>Cỡ ước lượng (chỉ để hiện trước khi tải; cỡ thật lấy từ máy chủ lúc tải).</summary>
        public long ApproxBytes;

        /// <summary>Máy có ít RAM hơn bấy nhiêu MB thì không nên bật (chậm, dễ bị tắt app).</summary>
        public int MinRamMb;

        /// <summary>Đường link xem giấy phép (kiểm tra trước khi phát hành).</summary>
        public string License;

        /// <summary>Đường link đã kiểm tra (lấy từ danh sách model có sẵn của LLMUnity) hay chưa.</summary>
        public bool Verified;
    }

    /// <summary>Danh mục model nhỏ cho điện thoại. Model mặc định = model nhỏ nhất trong danh sách "Tiny" của LLMUnity v3.0.3.</summary>
    public static class LocalModels
    {
        public static readonly LocalModelInfo[] Catalog =
        {
            new LocalModelInfo
            {
                Id = "qwen3.5-0.8b", Name = "Qwen 3.5 0.8B", File = "Qwen3.5-0.8B-Q4_K_M.gguf",
                Url = "https://huggingface.co/unsloth/Qwen3.5-0.8B-GGUF/resolve/main/Qwen3.5-0.8B-Q4_K_M.gguf",
                ApproxBytes = 550L * 1024 * 1024, MinRamMb = 3500, License = "https://huggingface.co/unsloth/Qwen3.5-0.8B-GGUF", Verified = true,
            },
            new LocalModelInfo
            {
                Id = "qwen2.5-0.5b", Name = "Qwen 2.5 0.5B (nhẹ hơn)", File = "qwen2.5-0.5b-instruct-q4_k_m.gguf",
                Url = "https://huggingface.co/Qwen/Qwen2.5-0.5B-Instruct-GGUF/resolve/main/qwen2.5-0.5b-instruct-q4_k_m.gguf",
                ApproxBytes = 400L * 1024 * 1024, MinRamMb = 3000, License = "https://huggingface.co/Qwen/Qwen2.5-0.5B-Instruct-GGUF", Verified = false,
            },
        };

        public static LocalModelInfo Default => Catalog[0];

        /// <summary>
        /// Game tự chọn model theo RAM máy (người chơi không chọn): đủ RAM cho model mặc định thì dùng nó, thiếu thì lấy model nhẹ nhất
        /// vừa máy, không model nào vừa thì trả model nhẹ nhất (MindHost thấy thiếu RAM nên không tải, bé chỉ kêu).
        /// Không đọc được RAM (0) thì dùng mặc định.
        /// </summary>
        public static LocalModelInfo ForRam(int ramMb)
        {
            if (ramMb <= 0 || ramMb >= Default.MinRamMb) return Default;
            LocalModelInfo best = null, lightest = null;
            foreach (LocalModelInfo m in Catalog)
            {
                if (lightest == null || m.MinRamMb < lightest.MinRamMb) lightest = m;
                if (ramMb >= m.MinRamMb && (best == null || m.MinRamMb > best.MinRamMb)) best = m;
            }
            return best ?? lightest;
        }

        public static LocalModelInfo Find(string id)
        {
            foreach (LocalModelInfo m in Catalog)
                if (m.Id == id) return m;
            return Default;
        }

        /// <summary>4 byte đầu của file GGUF là "GGUF" (kiểm tra file tải về không phải trang lỗi / file hỏng).</summary>
        public static bool LooksLikeGguf(byte[] head) => head != null && head.Length >= 4 && head[0] == 'G' && head[1] == 'G' && head[2] == 'U' && head[3] == 'F';

        /// <summary>"550 MB", "1,2 GB".</summary>
        public static string Size(long bytes)
        {
            double mb = bytes / (1024.0 * 1024.0);
            return mb >= 1000 ? (mb / 1024.0).ToString("0.0", CultureInfo.InvariantCulture).Replace('.', ',') + " GB"
                              : Math.Round(mb).ToString(CultureInfo.InvariantCulture) + " MB";
        }
    }

    /// <summary>
    /// Lời nhắc tiếng Việt + ngữ pháp GBNF cho LLM nhỏ trên máy, và cách đọc câu trả lời (C# thuần, test được).
    /// Model nhỏ (dưới 1 tỉ tham số) làm tốt việc ngắn, rõ khuôn: mỗi lần chỉ nhờ 1 việc nhỏ, ép khuôn bằng ngữ pháp,
    /// rồi lọc kỹ (bỏ câu tiếng Anh, câu lộ "AI", câu quá dài) — câu nào hỏng thì bỏ, lúc đó bé chỉ kêu.
    /// </summary>
    /// <summary>
    /// Mốc 7: ngân sách ngữ cảnh của LLM nhỏ trên máy. Lời nhắc hệ thống + lời nhắc + câu trả lời phải vừa <see cref="ContextTokens"/>,
    /// kể cả khi bé già, nhớ đầy, chat dài nhất (test MindBudgetTests kiểm). Ước lượng token thiên về dư (tiếng Việt có dấu tốn token).
    /// </summary>
    public static class MindBudget
    {
        public const int ContextTokens = 2048;

        /// <summary>Số ký tự trung bình 1 token (ước lượng thấp cho chắc; trên máy thật bảng DEV ghi số đo được).</summary>
        public const float CharsPerToken = 2.5f;

        public static int EstimateTokens(string s) => string.IsNullOrEmpty(s) ? 0 : (int)Math.Ceiling(s.Length / CharsPerToken);

        public static int Estimate(LlmCall call) => call == null ? 0 : EstimateTokens(MindPrompts.System) + EstimateTokens(call.User) + call.MaxTokens;
    }

    public static class MindPrompts
    {
        /// <summary>Lời nhắc hệ thống (cố định: model giữ sẵn trong bộ nhớ đệm, mỗi lần nhờ chỉ tính thêm phần mới).</summary>
        public const string System =
            "Bạn là bộ não của một chú thú cưng ảo dễ thương trong trò chơi PawAI. Luôn viết tiếng Việt có dấu, câu ngắn, " +
            "vui vẻ, ấm áp, hợp với trẻ em. Bé nói với người nuôi bé như con cái trong nhà, xưng hô đúng như lời nhắc dặn. " +
            "Không nói về đời thực, không nhắc tới AI, máy tính hay trò chơi, không dùng tiếng Anh, không dùng biểu tượng cảm xúc. " +
            "Chỉ kể những việc có trong hồ sơ, không bịa thêm.";

        private static readonly string[] CueNames =
        {
            "lúc rảnh rỗi trong vườn", "khi được bạn chạm vào", "khi vừa được ăn", "khi vừa được tắm", "khi đang chơi đồ chơi",
            "khi chạy ra chào bạn", "khi bạn làm đúng điều bé mong", "khi trời mưa", "lúc buổi tối", "lúc sáng sớm",
            "khi bạn vừa nấu món ăn", "khi tặng quà cho bạn", "khi vừa làm trò", "khi vừa thắng trận", "khi vừa thua trận",
            "khi sắp tới giờ bạn hay cho ăn (bé tự nhắc)", "khi sắp tới giờ bạn hay tắm cho (bé tự nhắc)",
            "khi sắp tới giờ bạn hay chơi cùng (bé tự nhắc)", "khi sắp tới giờ bạn hay cho đi ngủ (bé tự nhắc)",
            "khi bạn quay lại sau mấy ngày đi vắng", "khi sắp tới giờ bạn hay dẫn đi dạo (bé tự nhắc)",
        };

        private static readonly string[] BondNames = { "Mới quen", "Quen thuộc", "Thân thiết", "Gắn bó", "Thương lắm", "Tri kỷ" };

        /// <summary>Số câu tối đa mỗi lần nhờ nghĩ câu nói (model nhỏ viết danh sách dài dễ lạc đề).</summary>
        public const int ThoughtsPerCall = 8;

        /// <summary>Hồ sơ bé (đầu mọi lời nhắc).</summary>
        /// <summary>
        /// Hồ sơ bé đầu mỗi lời nhắc (giữ y nguyên giữa các lần để llama.cpp dùng lại phần đã đọc). `brief` (chat, xin mong muốn:
        /// cần trả lời nhanh) = hồ sơ gọn: tự giới thiệu ngắn, 3 thói quen, 3 ký ức gần nhất (mốc 7: lời nhắc dài = bé trả lời chậm trên máy).
        /// </summary>
        public static string PetCard(MindPet p, bool brief = false)
        {
            int likes = brief ? BriefLikes : MindRules.MaxLikes, habits = brief ? BriefHabits : MindRules.MaxHabits, memories = brief ? BriefMemories : 6;
            var sb = new StringBuilder();
            sb.Append("HỒ SƠ BÉ\nTên: ").Append(p.Name).Append('\n');
            sb.Append("Tính cách: ").Append(PersonalityNames.Of((Personality)Math.Max(0, Math.Min(7, p.Personality)))).Append('\n');
            var brain = new BrainData { Traits = p.Traits != null ? new List<float>(p.Traits) : new List<float>() };
            BrainRules.Fix(brain);
            sb.Append("Tính nết: ").Append(BrainRules.Describe(brain, 4)).Append('\n');
            sb.Append("Lớn khôn: ").Append(ThoughtRules.StageLine(p.Stage)).Append('\n');   // G104: bé nhỏ nói như bé nhỏ
            sb.Append("Tuổi: ").Append(p.AgeDays.ToString("0", CultureInfo.InvariantCulture)).Append(" ngày · Thân với bạn: ")
              .Append(BondNames[Math.Max(0, Math.Min(BondNames.Length - 1, p.BondLevel))]).Append('\n');
            if (!string.IsNullOrEmpty(p.Owner)) sb.Append("Tên của bạn (người chủ): ").Append(p.Owner).Append('\n');
            if (!string.IsNullOrEmpty(p.Summary)) sb.Append("Bé tự giới thiệu: ").Append(brief ? BrainRules.Clean(p.Summary, BriefSummaryChars) : p.Summary).Append('\n');
            if (p.Likes != null && p.Likes.Count > 0) sb.Append("Bé thích: ").Append(string.Join(", ", p.Likes.GetRange(0, Math.Min(likes, p.Likes.Count)))).Append('\n');
            if (p.Habits != null && p.Habits.Count > 0) sb.Append("Bé để ý thấy: ").Append(string.Join("; ", p.Habits.GetRange(0, Math.Min(habits, p.Habits.Count)))).Append('\n');
            if (p.Memories != null && p.Memories.Count > 0)
            {
                int from = Math.Max(0, p.Memories.Count - memories);   // lời nhắc ngắn: model nhỏ đọc nhanh hơn
                sb.Append("Bé nhớ: ").Append(string.Join("; ", p.Memories.GetRange(from, p.Memories.Count - from))).Append('\n');
            }
            return sb.ToString();
        }

        // ---- nhật ký ----

        public static LlmCall Diary(MindRequest r) => new LlmCall
        {
            User = PetCard(r.Pet) + "\nHÔM NAY (" + (r.DayTitle ?? r.Day) + (string.IsNullOrEmpty(r.Weather) ? "" : ", trời " + r.Weather.ToLowerInvariant()) +
                   "):\n" + r.DayFacts + "\n\nViết trang nhật ký hôm nay của " + r.Pet.Name + " từ những việc trên, 3 đến 5 câu ngắn, bằng giọng của " + r.Pet.Name +
                   ", xưng \"mình\", gọi \"bạn\". Giọng " + Voice(r.Pet.Personality) + ". Kể bé thấy thế nào với từng việc (vui, thích, dỗi, sợ...), " +
                   "dễ thương như thú cưng viết nhật ký, chỉ kể những việc trên.",
            Grammar = "root ::= [^\\n]+",
            MaxTokens = 180,
            Temperature = 0.75f,
        };

        /// <summary>Phase 22: giọng viết nhật ký theo tính cách bẩm sinh (để mỗi bé viết một kiểu, dễ thương).</summary>
        public static string Voice(int personality)
        {
            switch ((Personality)Math.Max(0, Math.Min(7, personality)))
            {
                case Personality.Fiery: return "hăng hái, nói to, hay dùng dấu chấm than";
                case Personality.Playful: return "nghịch ngợm, hay cười hihi";
                case Personality.Shy: return "rụt rè, nói nhỏ nhẹ, hay ngập ngừng";
                case Personality.Proud: return "kiêu kiêu, làm như không quan tâm nhưng thật ra rất thương bạn";
                case Personality.Lazy: return "lười biếng, chậm rãi, hay ngáp oáp";
                case Personality.Curious: return "tò mò, hay tự hỏi tại sao ta";
                case Personality.Moody: return "lúc vui lúc dỗi, đổi ý liên tục";
                default: return "hiền lành, nhẹ nhàng, ấm áp";
            }
        }

        // ---- tự giới thiệu + điều muốn nhớ ----

        public static LlmCall Self(MindRequest r, string diary)
        {
            bool dream = AsksDream(r.Pet);
            string user = PetCard(r.Pet) + "\nNHẬT KÝ HÔM NAY: " + (diary ?? r.DayFacts) + "\n\nViết 1 câu " + r.Pet.Name +
                          " tự giới thiệu mình (dưới 30 chữ, có tính nết và điều bé thích), rồi 2 điều " + r.Pet.Name +
                          " muốn nhớ về hôm nay hoặc về bạn (mỗi điều dưới 15 chữ).";
            string grammar = "root ::= \"Tự giới thiệu: \" line \"\\nNhớ: \" line \"\\nNhớ: \" line";
            if (dream)   // Phase 26: bé tự chọn giấc mơ hợp điều bé thích (góp phần nhỏ vào hệ bé sẽ thành)
            {
                user += " Cuối cùng chọn đêm nay " + r.Pet.Name + " mơ thấy gì, hợp với điều bé thích và đã trải qua (ghi 1 số): " + DreamList() + ".";
                grammar += " \"\\nMơ thấy: \" [1-5]";
            }
            return new LlmCall
            {
                User = user,
                Grammar = grammar + "\nline ::= [^\\n]+",
                MaxTokens = dream ? 130 : 120,
                Temperature = 0.6f,
            };
        }

        /// <summary>Phase 26: chỉ hỏi giấc mơ khi bé chưa lên Adult (hệ chưa chốt).</summary>
        public static bool AsksDream(MindPet p) => p != null && p.Stage < (int)EvolutionStage.Adult;

        private static string DreamList()
        {
            var parts = new List<string>();
            for (int i = 0; i < ElementDesire.DreamImages.Length; i++) parts.Add((i + 1) + " " + ElementDesire.DreamImages[i]);
            return string.Join(", ", parts);
        }

        /// <summary>Đọc "Mơ thấy: n" (1..5) → 0..4; không có / sai → -1.</summary>
        public static int ParseDream(string text)
        {
            if (string.IsNullOrEmpty(text)) return -1;
            foreach (string raw in text.Split('\n'))
            {
                string line = raw.Trim();
                if (!line.StartsWith("Mơ thấy:", StringComparison.OrdinalIgnoreCase)) continue;
                string v = line.Substring("Mơ thấy:".Length).Trim();
                if (v.Length > 0 && v[0] >= '1' && v[0] <= '5') return v[0] - '1';
            }
            return -1;
        }

        /// <summary>Đọc "Tự giới thiệu: ...\nNhớ: ...\nNhớ: ...".</summary>
        public static void ParseSelf(string text, string name, out string summary, List<string> memories)
        {
            summary = null;
            if (string.IsNullOrEmpty(text)) return;
            foreach (string raw in text.Split('\n'))
            {
                string line = raw.Trim();
                if (line.StartsWith("Tự giới thiệu:", StringComparison.OrdinalIgnoreCase))
                {
                    string s = Line(line.Substring("Tự giới thiệu:".Length), name, BrainRules.MaxSummaryChars);
                    if (s != null) summary = s;
                }
                else if (line.StartsWith("Nhớ:", StringComparison.OrdinalIgnoreCase))
                {
                    string m = Line(line.Substring("Nhớ:".Length), name, BrainRules.MaxMemoryChars);
                    if (m != null && memories.Count < MindRules.MaxNewMemories) memories.Add(m);
                }
            }
        }

        // ---- câu nói nghĩ sẵn ----

        public static LlmCall Thoughts(MindPet pet, IList<int> cues, string weather)
        {
            var sb = new StringBuilder(PetCard(pet));
            if (!string.IsNullOrEmpty(weather)) sb.Append("Trời hôm nay: ").Append(weather.ToLowerInvariant()).Append('\n');
            string p0 = pet.Stage == (int)EvolutionStage.Baby ? "1 đến 4" : pet.Stage == (int)EvolutionStage.Child ? "2 đến 7" : "3 đến 8";
            sb.Append("\nViết 1 câu cảm thán ngắn ").Append(pet.Name).Append(" tự nói (").Append(p0).Append(" chữ, xưng \"mình\" hoặc tên, gọi \"bạn\", khác nhau, đúng tính nết; không kể chuyện, không dấu hai chấm, không ngoặc kép) cho từng lúc:\n");
            for (int i = 0; i < cues.Count; i++) sb.Append(i + 1).Append(". ").Append(CueName(cues[i])).Append('\n');
            var g = new StringBuilder("root ::= ");
            for (int i = 0; i < cues.Count; i++) g.Append(i == 0 ? "" : " \"\\n\" ").Append('"').Append(i + 1).Append(". \" line");
            g.Append('\n').Append(ThoughtRules.LineGrammar(pet.Stage));
            return new LlmCall { User = sb.ToString(), Grammar = g.ToString(), MaxTokens = 18 * cues.Count + 16, Temperature = 0.8f };
        }

        /// <summary>Đọc "1. ...\n2. ..." thành câu nói theo lúc (câu hỏng thì bỏ).</summary>
        public static List<BrainThought> ParseThoughts(string text, IList<int> cues, string name)
        {
            var list = new List<BrainThought>();
            if (string.IsNullOrEmpty(text)) return list;
            foreach (string raw in text.Split('\n'))
            {
                string line = raw.Trim();
                int dot = line.IndexOf(". ", StringComparison.Ordinal);
                if (dot <= 0 || !int.TryParse(line.Substring(0, dot), NumberStyles.Integer, CultureInfo.InvariantCulture, out int n)) continue;
                if (n < 1 || n > cues.Count) continue;
                string t = BrainRules.CleanThought(Line(line.Substring(dot + 2), name, BrainRules.MaxThoughtChars * 2));
                if (t != null) list.Add(new BrainThought { Cue = cues[n - 1], Text = t });
            }
            return list;
        }

        public static string CueName(int cue) => cue >= 0 && cue < CueNames.Length ? CueNames[cue] : CueNames[0];

        // ---- chiến thuật ----

        /// <summary>4 chiến thuật cho model nhỏ chọn (chọn 1 chữ cái thì chắc chắn hơn tự nghĩ ra số).</summary>
        public static readonly string[] Tactics =
        {
            "đỡ đòn của nó rồi phản công", "lao vào đánh dồn", "giữ tuyệt chiêu để kết liễu", "đánh chắc từng đòn",
        };

        private static readonly string[] TacticLines =
        {
            "Đỡ đòn của nó rồi phản công!", "Lao vào đánh dồn!", "Giữ tuyệt chiêu cho đòn kết liễu!", "Đánh chắc từng đòn!",
        };

        public static LlmCall Plan(MindRequest r, BattlePlan hint)
        {
            var sb = new StringBuilder(PetCard(r.Pet));
            MindFoe f = r.Foe ?? new MindFoe();
            sb.Append("\nSẮP ĐẤU với ").Append(string.IsNullOrEmpty(f.Name) ? "đối thủ" : f.Name)
              .Append(f.Level <= 0 ? " (yếu hơn bé)" : f.Level >= 2 ? " (mạnh hơn bé)" : " (ngang sức bé)").Append('\n');
            if (!string.IsNullOrEmpty(r.Style)) sb.Append("Bé đã học từ bạn: ").Append(r.Style).Append('\n');
            if (r.Fights != null && r.Fights.Count > 0)
                sb.Append("Các trận gần đây: ").Append(string.Join("; ", r.Fights.GetRange(Math.Max(0, r.Fights.Count - 3), Math.Min(3, r.Fights.Count)))).Append('\n');
            sb.Append("Chọn 1 chiến thuật:");
            for (int i = 0; i < Tactics.Length; i++) sb.Append(' ').Append((char)('A' + i)).Append(" = ").Append(Tactics[i]).Append(i < Tactics.Length - 1 ? ";" : ".");
            sb.Append(" Gợi ý: ").Append((char)('A' + TacticOf(hint))).Append(".\nRồi viết 1 câu hô ngắn của ").Append(r.Pet.Name).Append(" trước trận.");
            return new LlmCall
            {
                User = sb.ToString(),
                Grammar = "root ::= \"Chiến thuật: \" [ABCD] \"\\nCâu hô: \" line\nline ::= [^\\n]+",
                MaxTokens = 40,
                Temperature = 0.6f,
            };
        }

        /// <summary>Chiến thuật luật tính gần với chữ cái nào (để gợi ý cho model).</summary>
        public static int TacticOf(BattlePlan p)
        {
            if (p == null) return 3;
            if (p.Guard >= 0.6f) return 0;
            if (p.Aggression >= 0.65f) return 1;
            if (p.HoldUltimate) return 2;
            return 3;
        }

        /// <summary>
        /// Đọc "Chiến thuật: X\nCâu hô: ..." → chiến thuật (nghiêng 60% về mẫu X, giữ 40% luật tính từ những gì bé đã học).
        /// null nếu không đọc được.
        /// </summary>
        public static BattlePlan ParsePlan(string text, BattlePlan local, string name)
        {
            if (string.IsNullOrEmpty(text)) return null;
            int letter = -1;
            string shout = null;
            foreach (string raw in text.Split('\n'))
            {
                string line = raw.Trim();
                if (line.StartsWith("Chiến thuật:", StringComparison.OrdinalIgnoreCase))
                {
                    string v = line.Substring("Chiến thuật:".Length).Trim();
                    if (v.Length > 0 && v[0] >= 'A' && v[0] <= 'D') letter = v[0] - 'A';
                }
                else if (line.StartsWith("Câu hô:", StringComparison.OrdinalIgnoreCase)) shout = Line(line.Substring("Câu hô:".Length), name, MindRules.MaxShoutChars);
            }
            if (letter < 0) return null;
            BattlePlan b = local ?? new BattlePlan();
            float aggr, guard, special;
            bool hold;
            switch (letter)
            {
                case 0: aggr = 0.35f; guard = 0.85f; special = 0.3f; hold = false; break;
                case 1: aggr = 0.85f; guard = 0.3f; special = 0.35f; hold = false; break;
                case 2: aggr = 0.55f; guard = 0.55f; special = 0.25f; hold = true; break;
                default: aggr = 0.45f; guard = 0.6f; special = 0.3f; hold = false; break;
            }
            return new BattlePlan
            {
                Aggression = 0.4f * b.Aggression + 0.6f * aggr,
                Guard = 0.4f * b.Guard + 0.6f * guard,
                Special = 0.4f * b.Special + 0.6f * special,
                HoldUltimate = hold || (letter == 3 && b.HoldUltimate),
                Parry = b.Parry || letter == 0,
                Tactic = TacticLines[letter],
                Shout = shout ?? b.Shout,
                FromMind = true,
            };
        }

        // ---- điều mong nhất hôm nay (Phase 14.5) ----

        /// <summary>Chọn 1 trong các việc làm được hôm nay (luật đã xếp hợp bé nhất lên đầu) + 1 câu bé nói vì sao.</summary>
        public static LlmCall Intent(MindRequest r)
        {
            var sb = new StringBuilder(PetCard(r.Pet));
            if (!string.IsNullOrEmpty(r.Weather)) sb.Append("Trời hôm nay: ").Append(r.Weather.ToLowerInvariant()).Append('\n');
            if (!string.IsNullOrEmpty(r.DayFacts)) sb.Append(r.DayFacts).Append('\n');
            int n = Math.Max(1, Math.Min(MindRules.MaxOptions, r.Options?.Count ?? 0));
            sb.Append("\nHôm nay ").Append(r.Pet.Name).Append(" muốn làm gì nhất cùng bạn? Chọn 1 việc hợp tính nết của bé:\n");
            for (int i = 0; i < n && r.Options != null && i < r.Options.Count; i++) sb.Append(i + 1).Append(". ").Append(r.Options[i]).Append('\n');
            sb.Append("Rồi viết ").Append(Short(r.Pet, 15)).Append(' ').Append(r.Pet.Name).Append(" nói với bạn vì sao, xưng \"mình\", gọi \"bạn\".");
            return new LlmCall
            {
                User = sb.ToString(),
                Grammar = "root ::= \"Chọn: \" [1-" + n + "] \"\\nVì: \" line\n" + ThoughtRules.LineGrammar(r.Pet.Stage),
                MaxTokens = 48,
                Temperature = 0.7f,
            };
        }

        /// <summary>
        /// Phase 22 (G40): lúc này bé đang thấy sao + muốn gì nhất (luật đưa vài tâm trạng hợp lúc này, kèm chuyện vừa xảy ra).
        /// Trả lời ngắn để đỡ tốn pin: 1 số + 1 câu bé nói.
        /// </summary>
        public static LlmCall Ponder(MindRequest r)
        {
            var sb = new StringBuilder(PetCard(r.Pet));
            if (!string.IsNullOrEmpty(r.Weather)) sb.Append("Trời lúc này: ").Append(r.Weather.ToLowerInvariant()).Append('\n');
            if (!string.IsNullOrEmpty(r.DayFacts)) sb.Append(r.DayFacts).Append('\n');
            int n = Math.Max(1, Math.Min(MindRules.MaxOptions, r.Options?.Count ?? 0));
            sb.Append("\nLúc này ").Append(r.Pet.Name).Append(" thấy thế nào? Chọn 1 điều đúng nhất với bé:\n");
            for (int i = 0; i < n && r.Options != null && i < r.Options.Count; i++) sb.Append(i + 1).Append(". ").Append(r.Options[i]).Append('\n');
            sb.Append("Rồi viết ").Append(Short(r.Pet, 15)).Append(' ').Append(r.Pet.Name).Append(" nói với bạn lúc này, xưng \"mình\", gọi \"bạn\".");
            return new LlmCall
            {
                User = sb.ToString(),
                Grammar = "root ::= \"Chọn: \" [1-" + n + "] \"\\nVì: \" line\n" + ThoughtRules.LineGrammar(r.Pet.Stage),
                MaxTokens = 40,
                Temperature = 0.8f,
            };
        }

        // ---- trò chuyện với chủ (mốc 5) ----

        /// <summary>
        /// Bé trả lời 1 câu chủ vừa gõ: đưa hồ sơ bé + bé hiểu được gì (luật đọc) + vài dòng chat trước. Bé sơ sinh chưa hiểu hết
        /// thì trả lời ngây ngô kiểu thú con. Không huấn luyện lại model: mỗi bé nói khác vì não mỗi bé khác.
        /// </summary>
        public static LlmCall Chat(MindRequest r)
        {
            var sb = new StringBuilder(PetCard(r.Pet, true));
            if (!string.IsNullOrEmpty(r.Weather)) sb.Append("Trời lúc này: ").Append(r.Weather.ToLowerInvariant()).Append('\n');
            if (r.Talk != null && r.Talk.Count > 0)
            {
                sb.Append("\nVỪA NÓI CHUYỆN:\n");
                for (int i = Math.Max(0, r.Talk.Count - ChatTalkLines); i < r.Talk.Count; i++) sb.Append(BrainRules.Clean(r.Talk[i], ChatTalkChars)).Append('\n');
            }
            sb.Append("\nBạn vừa nói: \"").Append(r.Said).Append("\"\n");
            if (!string.IsNullOrEmpty(r.DayFacts)) sb.Append(BrainRules.Clean(r.DayFacts, ChatGistChars)).Append('\n');
            sb.Append("\nViết ").Append(Short(r.Pet, 18)).Append(' ').Append(r.Pet.Name).Append(" trả lời bạn, xưng \"mình\", gọi \"bạn\", giọng ")
              .Append(Voice(r.Pet.Personality)).Append(". Bé là thú cưng: chưa hiểu thì ngây ngô hỏi lại, không giảng giải, không hứa điều bé không làm được.");
            return new LlmCall { User = sb.ToString(), Grammar = OneLine(r.Pet), MaxTokens = 44, Temperature = 0.85f };
        }

        /// <summary>
        /// Mốc 6: bé vừa nảy ra 1 mong muốn (não chọn), nói với chủ bằng lời của bé + lý do bé tự hiểu (thói quen của chủ, trời,
        /// tính nết). Không có câu mẫu: chưa có LLM thì bé chỉ kêu + đám mây hình điều bé mong.
        /// </summary>
        public static LlmCall Wish(MindRequest r)
        {
            var sb = new StringBuilder(PetCard(r.Pet, true));
            if (!string.IsNullOrEmpty(r.Weather)) sb.Append("Trời lúc này: ").Append(r.Weather.ToLowerInvariant()).Append('\n');
            sb.Append("\nBé đang rất muốn ").Append(r.Said).Append('.');
            if (!string.IsNullOrEmpty(r.DayFacts)) sb.Append(" Vì ").Append(r.DayFacts).Append('.');
            sb.Append("\n\nViết ").Append(Short(r.Pet, 16)).Append(' ').Append(r.Pet.Name).Append(" nũng nịu xin bạn điều đó, xưng \"mình\", gọi \"bạn\", giọng ")
              .Append(Voice(r.Pet.Personality)).Append(". Có thể kể lý do theo cách nghĩ của bé. Không ra lệnh, không giảng giải.");
            return new LlmCall { User = sb.ToString(), Grammar = OneLine(r.Pet), MaxTokens = 40, Temperature = 0.85f };
        }

        /// <summary>
        /// Bé tự nói 1 câu về chuyện lúc này (đón chủ quay lại, kể chuyện cũ, kể giấc mơ, ra chỗ yêu thích...): não chọn lúc + chuyện,
        /// LLM chỉ viết lời. Hồ sơ gọn cho nhanh (mốc 7).
        /// </summary>
        public static LlmCall Say(MindRequest r)
        {
            var sb = new StringBuilder(PetCard(r.Pet, true));
            if (!string.IsNullOrEmpty(r.Weather)) sb.Append("Trời lúc này: ").Append(r.Weather.ToLowerInvariant()).Append('\n');
            sb.Append("\nCHUYỆN LÚC NÀY: ").Append(BrainRules.Clean(r.DayFacts, SayFactsChars)).Append('\n');
            sb.Append("\nViết ").Append(Short(r.Pet, 18)).Append(' ').Append(r.Pet.Name).Append(" tự nói với bạn lúc này, xưng \"mình\", gọi \"bạn\", gọi \"bạn\", giọng ")
              .Append(Voice(r.Pet.Personality)).Append(". Đúng cảm xúc trong chuyện trên, chỉ kể chuyện trên, không bịa thêm, không giảng giải.");
            return new LlmCall { User = sb.ToString(), Grammar = OneLine(r.Pet), MaxTokens = 44, Temperature = 0.85f };
        }

        /// <summary>
        /// G104: điều bé nghĩ thầm lúc này (mây suy nghĩ). Não đã biết bé muốn gì + vì sao (`DayFacts`), model chỉ nói ra bằng giọng của bé.
        /// Lời nhắc không có câu ví dụ: model nhỏ hay chép lại y nguyên, mọi bé sẽ nói giống nhau.
        /// </summary>
        public static LlmCall Think(MindRequest r)
        {
            var sb = new StringBuilder(PetCard(r.Pet, true));
            if (!string.IsNullOrEmpty(r.Weather)) sb.Append("Trời lúc này: ").Append(r.Weather.ToLowerInvariant()).Append('\n');
            sb.Append("\nTRONG ĐẦU BÉ: ").Append(BrainRules.Clean(r.DayFacts, ThinkFactsChars)).Append('\n');
            sb.Append("\nViết ").Append(Short(r.Pet, 20)).Append(' ').Append(r.Pet.Name).Append(" nghĩ thầm, xưng \"mình\", gọi \"bạn\", giọng ")
              .Append(Voice(r.Pet.Personality)).Append(". Nói ra cảm xúc và lý do riêng của bé, không chép lại dòng trên, không bịa thêm.");
            return new LlmCall { User = sb.ToString(), Grammar = OneLine(r.Pet), MaxTokens = Room(r.Pet), Temperature = 0.85f };
        }

        /// <summary>
        /// G104: bé phân vân giữa 2–3 việc não đang muốn làm (kèm lý do riêng từng việc). Model chọn 1 số (ngữ pháp chỉ cho số trong danh sách)
        /// + nói bé nghĩ gì, rồi bé đi làm đúng việc đó.
        /// </summary>
        public static LlmCall Decide(MindRequest r)
        {
            var sb = new StringBuilder(PetCard(r.Pet, true));
            if (!string.IsNullOrEmpty(r.Weather)) sb.Append("Trời lúc này: ").Append(r.Weather.ToLowerInvariant()).Append('\n');
            if (!string.IsNullOrEmpty(r.DayFacts)) sb.Append(BrainRules.Clean(r.DayFacts, ThinkFactsChars)).Append('\n');
            int n = Math.Max(1, Math.Min(MindRules.MaxDecideOptions, r.Options?.Count ?? 0));
            sb.Append(r.Ritual ? "\nBé sắp có thêm 1 nết riêng, hễ tới lúc là làm:\n" : r.Board ? "\nTới lượt bé, bé đang phân vân giữa mấy ô:\n" : "\nBé đang phân vân giữa mấy việc:\n");
            for (int i = 0; i < n && r.Options != null && i < r.Options.Count; i++) sb.Append(i + 1).Append(". ").Append(r.Options[i]).Append('\n');
            sb.Append(r.Board ? "Chọn 1 ô bé thấy dễ thắng nhất" : (r.Ritual ? "Chọn 1 nết" : "Chọn 1 việc") + " hợp tính nết và chuyện của bé nhất").Append(". Rồi viết ").Append(Short(r.Pet, 16)).Append(' ').Append(r.Pet.Name)
              .Append(r.Ritual ? " kể vì sao mình thích làm vậy" : r.Board ? " nghĩ thầm vì sao chọn ô đó" : " nghĩ thầm vì sao chọn việc đó").Append(", xưng \"mình\", gọi \"bạn\", giọng ").Append(Voice(r.Pet.Personality)).Append('.');
            return new LlmCall
            {
                User = sb.ToString(),
                Grammar = "root ::= \"Chọn: \" [1-" + n + "] \"\\nVì: \" line\n" + ThoughtRules.LineGrammar(r.Pet.Stage),
                MaxTokens = Room(r.Pet) + 6,
                Temperature = 0.8f,
            };
        }

        /// <summary>G104: câu dài vừa sức giai đoạn (`cap` = trần của loại câu đó).</summary>
        private static string Short(MindPet p, int cap) =>
            p.Stage == (int)EvolutionStage.Baby ? "vài chữ bập bẹ (nhiều nhất " + ThoughtRules.MaxWords(p.Stage) + " chữ)"
                                                : "1 câu ngắn (dưới " + Math.Min(cap, ThoughtRules.MaxWords(p.Stage)) + " chữ)";

        /// <summary>Chừa đủ token cho câu dài nhất của giai đoạn (1 chữ tiếng Việt khoảng 2,4 token), bé nhỏ nói ngắn nên nghĩ xong nhanh hơn.</summary>
        private static int Room(MindPet p) => 16 + (int)Math.Ceiling(2.4 * ThoughtRules.MaxWords(p.Stage));

        private static string OneLine(MindPet p) => "root ::= line\n" + ThoughtRules.LineGrammar(p.Stage);

        public const int ThinkFactsChars = 340;

        /// <summary>Chuyện lúc này đưa cho LLM tối đa bấy nhiêu ký tự (đủ 1 ký ức / 1 giấc mơ + cảm xúc).</summary>
        public const int SayFactsChars = 260;

        /// <summary>Làm sạch câu bé trả lời (null nếu hỏng / lạc tiếng / lộ \"là máy\").</summary>
        public static string ParseAnswer(string text, string name)
        {
            string s = Line(text, name, MindRules.MaxAnswerChars * 2);
            if (s == null || s.Length > MindRules.MaxAnswerChars) return null;
            if (s.IndexOf(':') >= 0 || s.IndexOf('"') >= 0 || s.IndexOf('\u201C') >= 0 || s.IndexOf('\u201D') >= 0) return null;   // kể lại hội thoại
            string low = " " + s.ToLowerInvariant() + " ";
            foreach (char p in ",.!?") low = low.Replace(p, ' ');
            if (low.Contains(" tôi ")) return null;   // bé xưng "mình"
            return s.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries).Length > MaxAnswerWords ? null : s;
        }

        /// <summary>Hồ sơ gọn cho chat / xin mong muốn (mốc 7).</summary>
        public const int BriefLikes = 4, BriefHabits = 3, BriefMemories = 3, BriefSummaryChars = 160;

        /// <summary>Chat: chỉ đưa bấy nhiêu dòng gần nhất, mỗi dòng cắt bấy nhiêu ký tự (đủ nhớ mạch chuyện, lời nhắc vẫn ngắn).</summary>
        public const int ChatTalkLines = 6, ChatTalkChars = 100, ChatGistChars = 200;

        /// <summary>Câu trả lời chat: tối đa bấy nhiêu chữ (dài hơn câu tự nói một chút, vẫn vừa bong bóng).</summary>
        public const int MaxAnswerWords = 20;

        /// <summary>Đọc "Chọn: 2\nVì: ..." → chọn việc thứ mấy (từ 0; -1 nếu không đọc được) + câu bé nói (null nếu hỏng).</summary>
        public static int ParseIntent(string text, int count, string name, out string reason)
        {
            reason = null;
            if (string.IsNullOrEmpty(text)) return -1;
            int choice = -1;
            foreach (string raw in text.Split('\n'))
            {
                string line = raw.Trim();
                if (line.StartsWith("Chọn:", StringComparison.OrdinalIgnoreCase))
                {
                    string v = line.Substring("Chọn:".Length).Trim();
                    if (v.Length > 0 && v[0] >= '1' && v[0] <= '9' && v[0] - '1' < count) choice = v[0] - '1';
                }
                else if (line.StartsWith("Vì:", StringComparison.OrdinalIgnoreCase)) reason = Line(line.Substring("Vì:".Length), name, MindRules.MaxReasonChars);
            }
            if (choice < 0) reason = null;
            return choice;
        }

        // ---- lọc câu ----

        /// <summary>Câu lộ chuyện "là máy" (bé là thú cưng, không phải trợ lý) — "ai" / "trò chơi" là tiếng Việt thường nên không chặn.</summary>
        private static readonly string[] Leaks = { "trợ lý", "mô hình", "ngôn ngữ", "chatbot", "máy tính", "game", "pawai", "http", "openai", "qwen" };

        private static readonly string[] English = { " the ", " you ", " and ", " is ", " are ", " my ", " what " };

        /// <summary>Có dấu tiếng Việt (model nhỏ đôi khi lạc sang tiếng Anh / tiếng Trung).</summary>
        public static bool LooksVietnamese(string s)
        {
            if (string.IsNullOrEmpty(s)) return false;
            const string marks = "àáảãạăằắẳẵặâầấẩẫậèéẻẽẹêềếểễệìíỉĩịòóỏõọôồốổỗộơờớởỡợùúủũụưừứửữựỳýỷỹỵđ";
            int vn = 0, han = 0;
            foreach (char c in s.ToLowerInvariant())
            {
                if (marks.IndexOf(c) >= 0) vn++;
                if (c >= '\u2E80' && c <= '\u9FFF') han++;   // chữ Hán / Nhật / Hàn
            }
            if (han > 0) return false;
            string padded = " " + s.ToLowerInvariant() + " ";
            int en = 0;
            foreach (string w in English)
                if (padded.Contains(w)) en++;
            return vn > 0 && en < 2;
        }

        /// <summary>Làm sạch 1 câu của model: bỏ ngoặc kép, bỏ "Tên:" ở đầu, bỏ câu tiếng nước ngoài / lộ "AI", cắt độ dài.</summary>
        public static string Line(string text, string name, int max)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            string s = text.Trim();
            if (!string.IsNullOrEmpty(name) && s.StartsWith(name + ":", StringComparison.OrdinalIgnoreCase)) s = s.Substring(name.Length + 1);
            s = s.Trim().Trim('"', '“', '”', '\'', '-', '*', ' ');
            if (!LooksVietnamese(s)) return null;
            string low = " " + s.ToLowerInvariant() + " ";
            foreach (string w in Leaks)
                if (low.Contains(w)) return null;
            return BrainRules.Clean(s, max);
        }

        /// <summary>Làm sạch trang nhật ký: tối đa 6 câu, đúng tiếng Việt.</summary>
        public static string CleanDiary(string text, string name)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            string s = text.Replace('\n', ' ').Trim().Trim('"', '“', '”');
            if (!string.IsNullOrEmpty(name) && s.StartsWith(name + ":", StringComparison.OrdinalIgnoreCase)) s = s.Substring(name.Length + 1).Trim();
            if (!LooksVietnamese(s)) return null;
            string low = " " + s.ToLowerInvariant() + " ";
            foreach (string w in Leaks)
                if (low.Contains(w)) return null;
            int count = 0;
            for (int i = 0; i < s.Length; i++)   // giữ tối đa 6 câu
            {
                if (s[i] != '.' && s[i] != '!' && s[i] != '?') continue;
                if (++count >= 6)
                {
                    s = s.Substring(0, i + 1);
                    break;
                }
            }
            return s.Length < 20 ? null : BrainRules.Clean(s, MindRules.MaxDiaryChars);
        }
    }

    /// <summary>
    /// Bộ não LLM chạy trên máy (Phase 14.3): biến 1 yêu cầu của BrainService thành vài lần nhờ LLM nhỏ viết ngắn, nối tiếp nhau
    /// (ngẫm lại = nhật ký → tự giới thiệu + điều nhớ → câu nói; nghĩ câu nói = vài lượt 8 câu; chiến thuật = chọn A–D + câu hô).
    /// Mỗi bước lỗi thì bước đó dùng phần của bộ não cục bộ, không làm hỏng cả yêu cầu.
    /// </summary>
    public sealed class LocalMindLink : IMindLink
    {
        private readonly ILocalLlm _llm;
        private int _job;
        private MindRequest _waitReq;
        private Action<MindReply, string> _waitDone;
        private double _waited;

        public LocalMindLink(ILocalLlm llm) { _llm = llm ?? throw new ArgumentNullException(nameof(llm)); }

        /// <summary>Bạn tắt bộ não AI ở hòm thư thì false.</summary>
        public bool Enabled { get; set; } = true;

        /// <summary>Có model trên máy + máy đủ RAM (App gắn). null = coi như có.</summary>
        public Func<bool> CanLoad { get; set; }

        /// <summary>Nhờ nạp model (App gắn): model chỉ nạp khi có việc, lâu không dùng thì App giải phóng cho nhẹ máy.</summary>
        public Action Wake { get; set; }

        /// <summary>Đợi nạp model tối đa bấy nhiêu giây.</summary>
        public double LoadWaitSeconds { get; set; } = 130.0;   // dài hơn hạn nạp của LLMUnity (120 giây), máy chậm vẫn kịp

        /// <summary>Mỗi lần nhờ chỉ viết tối đa bấy nhiêu lượt câu nói (mỗi lượt ThoughtsPerCall câu): điện thoại đỡ nóng, đỡ tốn pin.</summary>
        public int MaxThoughtBatches { get; set; } = 2;

        /// <summary>Hỏi được không: bật + có model (chưa nạp cũng được, có việc thì tự nạp) + model không lỗi.</summary>
        public bool Available => Enabled && (CanLoad?.Invoke() ?? true) && _llm.State != LocalLlmState.Failed && _llm.State != LocalLlmState.Off;

        /// <summary>Đang chờ model nạp xong để làm việc.</summary>
        public bool Waiting => _waitDone != null;

        /// <summary>Model nhỏ trên điện thoại viết chậm (nạp model + ngẫm lại cả ngày mất 1–3 phút trên máy tầm trung).</summary>
        public float TimeoutSeconds => 300f;

        /// <summary>Đang có yêu cầu chạy dở.</summary>
        public bool Busy { get; private set; }

        public ILocalLlm Llm => _llm;

        public void Cancel()
        {
            _job++;
            if (Busy) _llm.Cancel();
            Busy = false;
            _waitReq = null;
            _waitDone = null;
        }

        public void Think(MindRequest request, Action<MindReply, string> done)
        {
            if (!Available || request?.Pet == null)
            {
                done?.Invoke(null, "offline");
                return;
            }
            if (Busy || Waiting) Cancel();
            if (_llm.State != LocalLlmState.Ready)   // model chưa nạp: nhờ nạp, nạp xong (Tick) mới làm
            {
                _waitReq = request;
                _waitDone = done;
                _waited = 0;
                Wake?.Invoke();
                return;
            }
            Start(request, done);
        }

        /// <summary>Gọi đều đặn (App gọi mỗi frame): model nạp xong thì làm việc đang chờ; nạp lỗi / quá lâu thì báo lỗi.</summary>
        public void Tick(double seconds)
        {
            if (_waitDone == null) return;
            _waited += seconds;
            Action<MindReply, string> done = _waitDone;
            if (_llm.State == LocalLlmState.Ready)
            {
                MindRequest req = _waitReq;
                _waitReq = null;
                _waitDone = null;
                Start(req, done);
                return;
            }
            if (_llm.State != LocalLlmState.Failed && _llm.State != LocalLlmState.Off && _waited < LoadWaitSeconds) return;
            _waitReq = null;
            _waitDone = null;
            done(null, "error");
        }

        private void Start(MindRequest request, Action<MindReply, string> done)
        {
            int job = ++_job;
            Busy = true;
            var reply = new MindReply { Model = "on-device" };
            void Finish(MindReply r, string error)
            {
                if (job != _job) return;   // đã hủy
                Busy = false;
                done?.Invoke(r, error);
            }
            switch ((MindKind)request.Kind)
            {
                case MindKind.Reflect: Reflect(request, reply, job, Finish); break;
                case MindKind.Thoughts: ThoughtsChain(request, reply, 0, job, () => Finish(reply.Thoughts.Count > 0 ? reply : null, "empty")); break;
                case MindKind.Intent: Intent(request, job, Finish); break;
                case MindKind.Ponder: Intent(request, job, Finish); break;   // Phase 22: chọn tâm trạng lúc này (cùng kiểu "Chọn: n / Vì: ...")
                case MindKind.Chat: Chat(request, MindPrompts.Chat(request), job, Finish); break;
                case MindKind.Wish: Chat(request, MindPrompts.Wish(request), job, Finish); break;
                case MindKind.Say: Chat(request, MindPrompts.Say(request), job, Finish); break;
                case MindKind.Think: Chat(request, MindPrompts.Think(request), job, Finish); break;
                case MindKind.Decide: Intent(request, job, Finish); break;
                default: Plan(request, job, Finish); break;
            }
        }

        /// <summary>Mọi lần nhờ LLM đều qua đây: lời nhắc và câu viết ra đổi sang cách xưng hô của nhà này (G106).</summary>
        private void Ask(MindPet pet, LlmCall call, Action<string> done)
        {
            call.User = Kinship.Dress(call.User, pet.Call, pet.Owner);
            _llm.Generate(call, text => done(Kinship.Dress(text, pet.Call, pet.Owner)));
        }

        private void Reflect(MindRequest r, MindReply reply, int job, Action<MindReply, string> finish)
        {
            Ask(r.Pet, MindPrompts.Diary(r), diaryText =>
            {
                if (job != _job) return;
                reply.Diary = MindPrompts.CleanDiary(diaryText, r.Pet.Name);
                Ask(r.Pet, MindPrompts.Self(r, reply.Diary), selfText =>
                {
                    if (job != _job) return;
                    MindPrompts.ParseSelf(selfText, r.Pet.Name, out string summary, reply.Memories);
                    reply.Summary = summary;
                    if (MindPrompts.AsksDream(r.Pet)) reply.Dream = MindPrompts.ParseDream(selfText);
                    ThoughtsChain(r, reply, 0, job, () => finish(reply.Diary != null || reply.Summary != null ? reply : null, "empty"));
                });
            });
        }

        /// <summary>Nghĩ câu nói theo từng lượt ThoughtsPerCall câu (lượt lỗi thì bỏ qua, sang lượt sau).</summary>
        private void ThoughtsChain(MindRequest r, MindReply reply, int from, int job, Action finish)
        {
            List<int> cues = r.Cues ?? new List<int>();
            if (from >= cues.Count || from >= MaxThoughtBatches * MindPrompts.ThoughtsPerCall || reply.Thoughts.Count >= BrainRules.MaxThoughts)
            {
                finish();
                return;
            }
            List<int> batch = cues.GetRange(from, Math.Min(MindPrompts.ThoughtsPerCall, cues.Count - from));
            Ask(r.Pet, MindPrompts.Thoughts(r.Pet, batch, r.Weather), text =>
            {
                if (job != _job) return;
                reply.Thoughts.AddRange(MindPrompts.ParseThoughts(text, batch, r.Pet.Name));
                ThoughtsChain(r, reply, from + batch.Count, job, finish);
            });
        }

        private void Intent(MindRequest r, int job, Action<MindReply, string> finish)
        {
            int count = r.Options?.Count ?? 0;
            if (count < 2)
            {
                finish(null, "empty");
                return;
            }
            Ask(r.Pet, r.Kind == (int)MindKind.Decide ? MindPrompts.Decide(r) : r.Kind == (int)MindKind.Ponder ? MindPrompts.Ponder(r) : MindPrompts.Intent(r), text =>
            {
                if (job != _job) return;
                int choice = MindPrompts.ParseIntent(text, count, r.Pet.Name, out string reason);
                reason = ThoughtRules.Fit(reason, r.Pet.Stage);   // câu dài hơn sức bé: bỏ câu, vẫn giữ lựa chọn
                finish(choice >= 0 ? new MindReply { Choice = choice, Reason = reason, Model = "on-device" } : null, "empty");
            });
        }

        private void Chat(MindRequest r, LlmCall call, int job, Action<MindReply, string> finish)
        {
            Ask(r.Pet, call, text =>
            {
                if (job != _job) return;
                string answer = ThoughtRules.Fit(MindPrompts.ParseAnswer(text, r.Pet.Name), r.Pet.Stage);
                finish(answer != null ? new MindReply { Answer = answer, Model = "on-device" } : null, "empty");
            });
        }

        private void Plan(MindRequest r, int job, Action<MindReply, string> finish)
        {
            BattlePlan local = r.Hint;
            if (local == null)
            {
                var brain = new BrainData { Traits = r.Pet.Traits != null ? new List<float>(r.Pet.Traits) : new List<float>() };
                BrainRules.Fix(brain);
                local = BrainRules.LocalPlan(brain, r.Foe);
            }
            Ask(r.Pet, MindPrompts.Plan(r, local), text =>
            {
                if (job != _job) return;
                BattlePlan plan = MindPrompts.ParsePlan(text, local, r.Pet.Name);
                finish(plan != null ? new MindReply { Plan = plan, Model = "on-device" } : null, "empty");
            });
        }
    }
}
