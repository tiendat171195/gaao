using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace PawAI.Pet
{
    /// <summary>Chủ nói gì với bé (đọc bằng luật, không cần LLM).</summary>
    public enum ChatIntent { Talk = 0, Greet = 1, Praise = 2, Love = 3, Scold = 4, Question = 5, Command = 6, Introduce = 7, Bye = 8,

        /// <summary>Chủ kêu giống tiếng của bé ("meo meo", "gâu gâu"...): bé tò mò kêu lại.</summary>
        Mimic = 9 }

    /// <summary>Lệnh đơn giản bé học được dần (nghe đủ số lần thì hiểu).</summary>
    public enum ChatCommand { None = 0, Come = 1, Eat = 2, Sleep = 3, Play = 4, Bath = 5, Sit = 6 }

    /// <summary>1 dòng trò chuyện chủ ↔ bé (lưu trên máy, tối đa ChatRules.MaxChat dòng). Bé chỉ kêu thì Text = null, Mood = tiếng kêu.</summary>
    public sealed class ChatLine
    {
        public bool Owner;
        public string Text;
        public int Mood;
        public DateTime Utc;
    }

    /// <summary>Bé đã nghe 1 "từ" (tên bé, lời khen, lệnh...) bao nhiêu lần.</summary>
    public sealed class HeardWord
    {
        public string Key;
        public int Count;
    }

    /// <summary>Luật đọc 1 câu chủ gõ: ý chính, lệnh, có gọi tên bé không, chủ có tự giới thiệu tên không.</summary>
    public struct OwnerSaid
    {
        public string Text;
        public ChatIntent Intent;
        public ChatCommand Command;
        public bool CalledPet;
        public string OwnerName;

        /// <summary>G106: người chơi dặn bé gọi mình là gì; CallHint = mới tự xưng như vậy (chỉ nghe theo khi chưa chọn).</summary>
        public string OwnerCall;
        public bool CallHint;

        /// <summary>Bé đã hiểu ý chính chưa (nghe đủ số lần) + đã nhận ra tên mình chưa.</summary>
        public bool Understood;
        public bool KnowsName;

        /// <summary>Lần này bé vừa hiểu thêm điều mới (tên mình / 1 lệnh / lời khen).</summary>
        public string JustLearned;
    }

    /// <summary>
    /// Trò chuyện chủ ↔ bé (Phase 27 mốc 5). Luật chỉ đọc ý chính (chào, khen, thương, mắng, hỏi, lệnh, tự giới thiệu) và đếm bé đã nghe
    /// mỗi điều bao nhiêu lần: bé sơ sinh chưa hiểu gì (nghiêng đầu "meo?"), nghe đủ lần thì hiểu tên mình, tên chủ, vài lệnh.
    /// Câu bé trả lời do LLM viết (đưa não + đoạn chat gần nhất vào lời nhắc, không huấn luyện lại model); không có LLM thì bé chỉ kêu.
    /// </summary>
    public static class ChatRules
    {
        public const int MaxChat = 12;
        public const int MaxHeard = 32;
        public const int MaxSaidChars = 120;
        public const int MaxNameChars = 16;

        /// <summary>Lời khen / thương / mắng là giọng điệu: bé hiểu nhanh hơn chữ (nghe bấy nhiêu lần).</summary>
        public const int ToneToLearn = 2;

        private static readonly string[] Greets = { "chào", "chao", "hello", "hi", "alo", "ê", "hế lô" };
        private static readonly string[] Byes = { "tạm biệt", "tam biet", "bye", "bai bai", "ngủ ngon", "ngu ngon", "mai gặp", "đi đây", "đi nha" };
        private static readonly string[] Loves = { "thương", "thuong", "yêu", "yeu", "love", "quý" };
        private static readonly string[] Praises = { "ngoan", "giỏi", "gioi", "dễ thương", "de thuong", "đáng yêu", "xinh", "tuyệt", "cute", "hay quá", "đỉnh", "good" };
        private static readonly string[] Scolds = { "hư", "không được", "khong duoc", "xấu tính", "hông được", "cấm", "bad" };
        private static readonly string[] Comes = { "lại đây", "lai day", "qua đây", "qua day", "đến đây", "den day", "tới đây", "toi day", "ra đây", "ra day", "về đây" };
        private static readonly string[] Sits = { "ngồi xuống", "ngoi xuong", "ngồi im", "ngoi im", "ngồi yên", "ngoi yen", "ngồi đi", "ngồi ngoan", "ngồi", "sit" };
        private static readonly string[] Mimics = { "meo meo", "meo", "meow", "meo meo meo", "gâu gâu", "gâu", "gau gau", "gừ gừ", "ăng ẳng", "chít chít", "chit chit",
                                                    "cục cục", "cuc cuc", "cục tác", "chíp chíp", "chip chip", "kíu kíu", "xì xì", "grào", "grào grào" };
        private static readonly string[] Eats = { "ăn", "đói", "doi bung", "măm" };
        private static readonly string[] Sleeps = { "ngủ", "đi ngủ", "di ngu" };
        private static readonly string[] Plays = { "chơi", "choi" };
        private static readonly string[] Baths = { "tắm", "tam rua" };
        private static readonly string[] Asks = { "không", "khong", "chưa", "chua", "gì", "sao", "nào", "hả", "ha", "à", "chứ" };
        private static readonly string[] NameIntros = { "tên là ", "ten la ", "tên mình là ", "ten minh la ", "gọi mình là ", "goi minh la ", "mình tên ", "minh ten ",
                                                        "tớ tên ", "to ten ", "tôi tên ", "toi ten ", "gọi tớ là ", "goi to la ", "tên tớ là ", "ten to la " };
        private static readonly string[] NameStops = { "nhé", "nha", "nhe", "đó", "do", "nè", "ne", "ạ", "a", "nhá", "đấy", "day", "và", "va", "của", "cua", "còn", "con" };

        /// <summary>Đọc câu chủ gõ. Không cần biết bé hiểu chưa (xem <see cref="Hear"/>).</summary>
        public static OwnerSaid Read(string text, string petName)
        {
            var s = new OwnerSaid { Text = Clean(text) };
            if (s.Text == null) return s;
            string low = Words(s.Text.ToLowerInvariant());
            string fold = Fold(low);
            string pet = string.IsNullOrWhiteSpace(petName) ? null : Words(petName.ToLowerInvariant());
            s.CalledPet = pet != null && pet.Trim().Length > 0 && (low.Contains(pet) || fold.Contains(Fold(pet)));
            s.OwnerCall = Kinship.Heard(low, out s.CallHint);
            s.OwnerName = s.OwnerCall != null && !s.CallHint ? null : NameAfter(s.Text, low, fold);   // "gọi mình là ba" không phải tên "Ba"
            bool question = s.Text.TrimEnd().EndsWith("?", StringComparison.Ordinal) || EndsWithAny(low, Asks);
            s.Command = Any(low, fold, Comes) ? ChatCommand.Come
                      : Any(low, fold, Sits) ? ChatCommand.Sit
                      : Any(low, null, Baths) ? ChatCommand.Bath
                      : Any(low, null, Sleeps) && !Any(low, fold, Byes) ? ChatCommand.Sleep
                      : Any(low, null, Eats) ? ChatCommand.Eat
                      : Any(low, fold, Plays) ? ChatCommand.Play
                      : ChatCommand.None;
            if (s.OwnerName != null) s.Intent = ChatIntent.Introduce;
            else if (s.Command == ChatCommand.Come) s.Intent = ChatIntent.Command;
            else if (Any(low, null, Scolds)) s.Intent = ChatIntent.Scold;
            else if (Any(low, fold, Loves)) s.Intent = ChatIntent.Love;
            else if (Any(low, fold, Praises)) s.Intent = ChatIntent.Praise;
            else if (Any(low, fold, Byes)) s.Intent = ChatIntent.Bye;
            else if (s.Command != ChatCommand.None) s.Intent = ChatIntent.Command;
            else if (Any(low, null, Mimics)) s.Intent = ChatIntent.Mimic;   // chỉ khớp đúng chữ gõ (không lẫn "con mèo" với "meo")
            else if (Any(low, fold, Greets)) s.Intent = ChatIntent.Greet;
            else if (question) s.Intent = ChatIntent.Question;
            else s.Intent = ChatIntent.Talk;
            return s;
        }

        /// <summary>Khóa "từ" bé học cho ý chính của câu (null = câu thường, bé chỉ nghe giọng).</summary>
        public static string KeyOf(OwnerSaid s)
        {
            switch (s.Intent)
            {
                case ChatIntent.Command: return "cmd:" + s.Command;
                case ChatIntent.Praise:
                case ChatIntent.Love:
                case ChatIntent.Scold:
                case ChatIntent.Greet:
                case ChatIntent.Bye:
                case ChatIntent.Mimic: return "tone:" + s.Intent;
                case ChatIntent.Introduce: return "owner";
                default: return null;
            }
        }

        /// <summary>Số lần phải nghe 1 điều thì bé mới hiểu.</summary>
        public static int ToLearn(string key, SpeciesMind sm) =>
            key != null && key.StartsWith("tone:", StringComparison.Ordinal) ? ToneToLearn : Math.Max(1, sm?.HearsToLearn ?? 3);

        /// <summary>
        /// Bé nghe câu này: đếm thêm (tên bé + ý chính), rồi cho biết bé hiểu chưa. Chủ tự giới thiệu thì bé nhớ tên chủ ngay
        /// (tên chủ là điều bé muốn biết nhất), nhưng phải nghe vài lần bé mới nhận ra "lời gọi" (lệnh).
        /// </summary>
        public static OwnerSaid Hear(BrainData b, OwnerSaid s)
        {
            if (b == null || s.Text == null) return s;
            Fix(b);
            SpeciesMind sm = SpeciesMind.For((Species)b.Species);
            if (s.CalledPet)
            {
                int n = Count(b, "name", 1);
                s.KnowsName = n >= ToLearn("name", sm);
                if (n == ToLearn("name", sm)) s.JustLearned = "name";
            }
            else s.KnowsName = Count(b, "name", 0) >= ToLearn("name", sm);
            string key = KeyOf(s);
            if (key == null)
            {
                s.Understood = false;
                return s;
            }
            int heard = Count(b, key, 1);
            int need = ToLearn(key, sm);
            s.Understood = s.Intent == ChatIntent.Introduce || heard >= need;
            if (heard == need && s.JustLearned == null && s.Intent != ChatIntent.Introduce) s.JustLearned = key;
            return s;
        }

        /// <summary>Bé đã nghe 1 điều bao nhiêu lần (add &gt; 0 thì đếm thêm). Danh sách đầy thì bỏ điều ít nghe nhất.</summary>
        public static int Count(BrainData b, string key, int add)
        {
            HeardWord w = b.Heard.Find(h => h.Key == key);
            if (w == null)
            {
                if (add <= 0) return 0;
                if (b.Heard.Count >= MaxHeard)
                {
                    int min = 0;
                    for (int i = 1; i < b.Heard.Count; i++)
                        if (b.Heard[i].Count < b.Heard[min].Count) min = i;
                    b.Heard.RemoveAt(min);
                }
                w = new HeardWord { Key = key };
                b.Heard.Add(w);
            }
            w.Count = Math.Min(9999, w.Count + Math.Max(0, add));
            return w.Count;
        }

        /// <summary>Bé kêu thế nào khi nghe câu này (lúc không có LLM, và là tiếng đi kèm câu LLM).</summary>
        public static VoiceMood MoodOf(OwnerSaid s)
        {
            switch (s.Intent)
            {
                case ChatIntent.Introduce:
                case ChatIntent.Greet: return VoiceMood.Hello;
                case ChatIntent.Bye: return s.Understood ? VoiceMood.Sad : VoiceMood.Talk;
                case ChatIntent.Praise: return s.Understood ? VoiceMood.Happy : VoiceMood.Talk;
                case ChatIntent.Love: return s.Understood ? VoiceMood.Content : VoiceMood.Talk;
                case ChatIntent.Scold: return s.Understood ? VoiceMood.Sad : VoiceMood.Ask;
                case ChatIntent.Question: return VoiceMood.Ask;
                case ChatIntent.Mimic: return s.Understood ? VoiceMood.Happy : VoiceMood.Hello;   // bé kêu đáp lại
                case ChatIntent.Command:
                    if (!s.Understood) return VoiceMood.Ask;   // chưa hiểu lệnh: nghiêng đầu "meo?"
                    switch (s.Command)
                    {
                        case ChatCommand.Come: return VoiceMood.Hello;
                        case ChatCommand.Eat: return VoiceMood.Ask;
                        case ChatCommand.Sleep: return VoiceMood.Sleepy;
                        case ChatCommand.Bath: return VoiceMood.Grumble;
                        case ChatCommand.Sit: return VoiceMood.Content;
                        default: return VoiceMood.Happy;
                    }
                default: return s.CalledPet && s.KnowsName ? VoiceMood.Hello : VoiceMood.Talk;
            }
        }

        /// <summary>Bé hiểu được gì trong câu (đưa cho LLM để câu trả lời đúng mức bé hiểu, bé sơ sinh không hiểu hết).</summary>
        public static string Gist(OwnerSaid s, string ownerName)
        {
            var sb = new StringBuilder();
            if (s.CalledPet) sb.Append(s.KnowsName ? "Bé nghe bạn gọi tên mình. " : "Bé chưa nhận ra tên mình. ");
            if (s.OwnerCall != null && !s.CallHint) sb.Append("Bé vừa được dặn gọi là bạn, bé thích lắm. ");
            else if (s.Intent == ChatIntent.Introduce) sb.Append("Bạn vừa cho bé biết tên bạn là ").Append(s.OwnerName).Append(". ");
            else if (KeyOf(s) == null) sb.Append("Bé chỉ hiểu đại khái qua giọng bạn. ");
            else if (!s.Understood) sb.Append("Bé chưa hiểu lời này, chỉ thấy bạn đang nói với mình. ");
            else sb.Append("Bé hiểu: ").Append(Meaning(s)).Append(". ");
            if (!string.IsNullOrEmpty(ownerName) && s.Intent != ChatIntent.Introduce) sb.Append("Bé biết tên bạn là ").Append(ownerName).Append('.');
            return sb.ToString().Trim();
        }

        private static string Meaning(OwnerSaid s)
        {
            switch (s.Intent)
            {
                case ChatIntent.Greet: return "bạn chào bé";
                case ChatIntent.Bye: return "bạn sắp đi";
                case ChatIntent.Praise: return "bạn khen bé";
                case ChatIntent.Love: return "bạn thương bé";
                case ChatIntent.Scold: return "bạn không vui với bé";
                case ChatIntent.Mimic: return "bạn kêu giống tiếng của bé";
                case ChatIntent.Command:
                    switch (s.Command)
                    {
                        case ChatCommand.Come: return "bạn gọi bé lại gần";
                        case ChatCommand.Eat: return "bạn nói chuyện ăn uống";
                        case ChatCommand.Sleep: return "bạn bảo bé đi ngủ";
                        case ChatCommand.Play: return "bạn rủ bé chơi";
                        case ChatCommand.Bath: return "bạn nhắc chuyện tắm";
                        case ChatCommand.Sit: return "bạn bảo bé ngồi xuống";
                    }
                    break;
            }
            return "bạn nói chuyện với bé";
        }

        /// <summary>Điều bé muốn nhớ khi vừa hiểu thêm (null = không có gì mới).</summary>
        public static string MemoryOf(OwnerSaid s, string petName)
        {
            if (s.Intent == ChatIntent.Introduce && s.OwnerName != null) return "Bạn của mình tên là " + s.OwnerName;
            switch (s.JustLearned)
            {
                case null: return null;
                case "name": return "Mình đã nhận ra tên mình là " + petName;
                case "tone:Praise": return "Mình hiểu khi bạn khen mình ngoan";
                case "tone:Love": return "Mình hiểu là bạn thương mình";
                case "tone:Scold": return "Mình hiểu khi bạn không vui";
                case "cmd:Come": return "Mình hiểu khi bạn gọi mình lại gần";
                case "cmd:Eat": return "Mình hiểu khi bạn nói tới chuyện ăn";
                case "cmd:Sleep": return "Mình hiểu khi bạn bảo đi ngủ";
                case "cmd:Play": return "Mình hiểu khi bạn rủ chơi";
                case "cmd:Bath": return "Mình hiểu khi bạn nhắc đi tắm";
                case "cmd:Sit": return "Mình hiểu khi bạn bảo ngồi xuống";
                case "tone:Mimic": return "Bạn biết kêu giống tiếng của mình";
                default: return null;
            }
        }

        /// <summary>Gần hết chỗ gõ (còn bấy nhiêu ký tự thì dòng đếm đổi màu nhắc).</summary>
        public const int LeftWarnAt = 20;

        /// <summary>Còn gõ được bao nhiêu ký tự (ô chat giới hạn MaxSaidChars).</summary>
        public static int Left(string typed) => Math.Max(0, MaxSaidChars - (typed?.Length ?? 0));

        /// <summary>Dòng đếm dưới ô chat: "Còn 87 ký tự".</summary>
        public static string LeftText(string typed) => "Còn " + Left(typed) + " ký tự";

        /// <summary>Tiếng kêu của loài, chủ bắt chước được (gợi ý trong ô chat).</summary>
        public static string SoundOf(Species species)
        {
            switch (species)
            {
                case Species.Dog: return "Gâu gâu";
                case Species.Tiger:
                case Species.Bear: return "Gừ gừ";
                case Species.Fox: return "Ăng ẳng";
                case Species.Rabbit: return "Chít chít";
                case Species.Chicken: return "Cục cục";
                case Species.Sparrow: return "Chíp chíp";
                case Species.Eagle: return "Kíu kíu";
                case Species.Snake: return "Xì xì";
                case Species.Dragon: return "Grào grào";
                default: return "Meo meo";
            }
        }

        /// <summary>Tên để gọi bé: tên ngắn thì gọi cả tên, tên dài thì gọi chữ đầu ("Bánh Bao Béo" → "Bánh").</summary>
        public static string CallName(string petName)
        {
            string n = Clean(petName);
            if (n == null) return null;
            if (n.Length <= 8) return n;
            int sp = n.IndexOf(' ');
            return sp > 0 ? n.Substring(0, sp) : n.Substring(0, 8);
        }

        /// <summary>
        /// Gợi ý có sẵn trong ô chat (chạm là gửi như gõ, bé học y như vậy): gọi tên bé, "Lại đây", "Ngồi xuống", tiếng kêu của loài,
        /// lời khen, rủ chơi. Bé nghe đủ lần thì hiểu từng câu.
        /// </summary>
        public static List<string> Suggestions(string petName, Species species)
        {
            var list = new List<string>();
            string call = CallName(petName);
            if (call != null) list.Add(call + " ơi");
            list.Add("Lại đây");
            list.Add("Ngồi xuống");
            list.Add(SoundOf(species));
            list.Add("Ngoan quá");
            list.Add("Chơi nhé");
            return list;
        }

        /// <summary>Thêm 1 dòng vào đoạn chat (giữ MaxChat dòng gần nhất).</summary>
        public static void Add(BrainData b, ChatLine line)
        {
            if (b == null || line == null) return;
            Fix(b);
            b.Chat.Add(line);
            while (b.Chat.Count > MaxChat) b.Chat.RemoveAt(0);
        }

        /// <summary>n dòng chat gần nhất dạng "Bạn: ..." / "Kem: ..." (bé chỉ kêu thì "Kem: (kêu meo)").</summary>
        public static List<string> Recent(BrainData b, int n, string petName, string ownerName = null)   // G106: lời nhắc gọi "Bạn:" rồi đổi theo cách gọi
        {
            var list = new List<string>();
            if (b?.Chat == null) return list;
            for (int i = Math.Max(0, b.Chat.Count - n); i < b.Chat.Count; i++)
            {
                ChatLine c = b.Chat[i];
                string who = c.Owner ? (string.IsNullOrEmpty(ownerName) ? "Bạn" : ownerName) : petName;
                list.Add(who + ": " + (c.Text ?? "(kêu " + PetVoices.Glyph((VoiceMood)c.Mood) + ")"));
            }
            return list;
        }

        public static void Fix(BrainData b)
        {
            if (b == null) return;
            if (b.Chat == null) b.Chat = new List<ChatLine>();
            if (b.Heard == null) b.Heard = new List<HeardWord>();
            b.Chat.RemoveAll(c => c == null);
            b.Heard.RemoveAll(h => h == null || string.IsNullOrEmpty(h.Key));
            while (b.Chat.Count > MaxChat) b.Chat.RemoveAt(0);
            while (b.Heard.Count > MaxHeard) b.Heard.RemoveAt(0);
            foreach (ChatLine c in b.Chat) c.Text = Clean(c.Text);
            if (b.OwnerName != null) b.OwnerName = CleanName(b.OwnerName);
            b.OwnerCall = Kinship.Clean(b.OwnerCall);
        }

        /// <summary>Câu chủ gõ: 1 dòng, bỏ ký tự điều khiển, tối đa MaxSaidChars.</summary>
        public static string Clean(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return null;
            var sb = new StringBuilder(text.Length);
            foreach (char c in text)
            {
                if (c == '\n' || c == '\r' || c == '\t') sb.Append(' ');
                else if (!char.IsControl(c)) sb.Append(c);
            }
            string s = sb.ToString().Trim();
            while (s.Contains("  ")) s = s.Replace("  ", " ");
            if (s.Length == 0) return null;
            return s.Length > MaxSaidChars ? s.Substring(0, MaxSaidChars).TrimEnd() : s;
        }

        /// <summary>Tên chủ: 1-2 chữ cái, viết hoa đầu mỗi chữ, tối đa MaxNameChars.</summary>
        public static string CleanName(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return null;
            var parts = new List<string>();
            foreach (string w in name.Split(' '))
            {
                string t = w.Trim();
                if (t.Length == 0) continue;
                bool ok = true;
                foreach (char c in t)
                    if (!char.IsLetter(c)) ok = false;
                if (!ok) break;
                parts.Add(char.ToUpperInvariant(t[0]) + t.Substring(1).ToLowerInvariant());
                if (parts.Count == 2) break;
            }
            if (parts.Count == 0) return null;
            string s = string.Join(" ", parts);
            return s.Length > MaxNameChars ? null : s;
        }

        // ---- đọc chữ ----

        /// <summary>Bỏ dấu câu, thành " chữ chữ chữ " (có khoảng trắng 2 đầu để khớp cả từ).</summary>
        private static string Words(string low)
        {
            var sb = new StringBuilder(low.Length + 2).Append(' ');
            foreach (char c in low) sb.Append(char.IsLetterOrDigit(c) ? c : ' ');
            sb.Append(' ');
            string s = sb.ToString();
            while (s.Contains("  ")) s = s.Replace("  ", " ");
            return s;
        }

        /// <summary>Bỏ dấu tiếng Việt, giữ nguyên độ dài (mỗi chữ cái ra đúng 1 chữ cái).</summary>
        public static string Fold(string s)
        {
            if (s == null) return null;
            var sb = new StringBuilder(s.Length);
            foreach (char c in s)
            {
                if (c == 'đ') { sb.Append('d'); continue; }
                if (c == 'Đ') { sb.Append('D'); continue; }
                string d = c.ToString().Normalize(NormalizationForm.FormD);
                char k = c;
                foreach (char x in d)
                    if (CharUnicodeInfo.GetUnicodeCategory(x) != UnicodeCategory.NonSpacingMark)
                    {
                        k = x;
                        break;
                    }
                sb.Append(k);
            }
            return sb.ToString();
        }

        /// <summary>Có cụm nào trong list đứng thành từ riêng không (fold != null thì khớp cả khi gõ không dấu).</summary>
        private static bool Any(string low, string fold, string[] list)
        {
            foreach (string w in list)
            {
                string k = " " + w + " ";
                if (low.Contains(k)) return true;
                if (fold != null && fold.Contains(" " + Fold(w) + " ") && Fold(w) == w) return true;   // chỉ khớp không dấu với cụm vốn viết không dấu
            }
            return false;
        }

        private static bool EndsWithAny(string low, string[] list)
        {
            string t = low.TrimEnd();
            foreach (string w in list)
                if (t.EndsWith(" " + w, StringComparison.Ordinal)) return true;
            return false;
        }

        /// <summary>"mình tên là An nhé" → "An". Lấy chữ ở câu gốc (giữ dấu, viết hoa đầu).</summary>
        private static string NameAfter(string text, string low, string fold)
        {
            string src = Words(text);
            foreach (string intro in NameIntros)
            {
                bool plain = Fold(intro) == intro;
                int at = (plain ? fold : low).IndexOf(" " + intro, StringComparison.Ordinal);
                if (at < 0) continue;
                string rest = src.Substring(Math.Min(src.Length, at + 1 + intro.Length)).Trim();
                var parts = new List<string>();
                foreach (string w in rest.Split(' '))
                {
                    if (w.Length == 0) continue;
                    string lw = w.ToLowerInvariant();
                    if (Array.IndexOf(NameStops, lw) >= 0 || Array.IndexOf(NameStops, Fold(lw)) >= 0) break;
                    parts.Add(w);
                    if (parts.Count == 2) break;
                }
                string name = CleanName(string.Join(" ", parts));
                if (name != null) return name;
            }
            return null;
        }
    }
}
