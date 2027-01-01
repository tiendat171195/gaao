using System;
using System.Collections.Generic;
using System.Text;

namespace PawAI.Pet
{
    /// <summary>
    /// G106 · Bé xưng hô như người nhà (Dat 2/1/2027: "Bé xưng như nào cho thân thương hơn. Bạn tôi nghe chán").
    ///  * Người chơi chọn bé gọi mình là gì (ba, bố, mẹ, anh, chị...): gọi ba / mẹ thì bé xưng "con", gọi anh / chị thì xưng "em".
    ///  * Chưa chọn: bé xưng "con", gọi "ba mẹ" (không đoán người chơi là nam hay nữ).
    ///  * Dữ kiện trong game vẫn viết trung tính "bạn" / "mình"; đổi ở đúng 1 chỗ: lời nhắc gửi LLM và câu LLM viết ra
    ///    (<see cref="Dress"/>). Model nhỏ lỡ viết "bạn" / "mình" thì người chơi vẫn nghe đúng cách xưng hô đã chọn.
    /// </summary>
    public static class Kinship
    {
        public const string Default = "ba mẹ";

        /// <summary>Các cách gọi cho người chơi bấm chọn.</summary>
        public static readonly string[] Choices = { "ba", "bố", "mẹ", "anh", "chị" };

        /// <summary>Gọi bằng lời lúc trò chuyện thì nhận thêm mấy cách này.</summary>
        private static readonly string[] Known = { "ba mẹ", "bố mẹ", "ba", "bố", "mẹ", "má", "anh", "chị", "cô", "chú", "dì", "cậu", "ông", "bà" };

        /// <summary>Cách gọi hợp lệ (viết thường), null nếu lạ.</summary>
        public static string Clean(string call)
        {
            string s = call?.Trim().ToLowerInvariant();
            return s != null && Array.IndexOf(Known, s) >= 0 ? s : null;
        }

        /// <summary>Bé gọi người chơi là gì.</summary>
        public static string CallOf(string call) => Clean(call) ?? Default;

        /// <summary>Bé xưng là gì khi gọi như vậy.</summary>
        public static string SelfOf(string call)
        {
            string s = CallOf(call);
            return s == "anh" || s == "chị" ? "em" : "con";
        }

        /// <summary>Viết hoa chữ đầu (nhãn nút, đầu câu).</summary>
        public static string Title(string s) => string.IsNullOrEmpty(s) ? s : char.ToUpperInvariant(s[0]) + s.Substring(1);

        // "mình" là thân mình / tự mình, không phải bé xưng
        private static readonly HashSet<string> BodyBefore = new HashSet<string>
        {
            "một", "giật", "cựa", "rùng", "cuộn", "lắc", "uốn", "vươn", "nép", "trở", "quay", "thân", "xoay", "nghiêng", "trên", "khắp", "quanh", "tự", "chúng", "tụi", "bọn", "ngả", "đầm", "hết",
        };

        // "bạn" là bạn bè / con vật khác, không phải người chơi
        private static readonly HashSet<string> FriendBefore = new HashSet<string> { "kết", "người", "làm", "đôi", "tình", "các", "những", "mấy", "chúng", "thêm" };
        private static readonly HashSet<string> FriendAfter = new HashSet<string>
        {
            "bè", "thân", "mới", "nhỏ", "cũ", "đồng", "hàng", "bướm", "chim", "mèo", "cún", "chó", "vịt", "cá", "thỏ", "nai", "ếch", "sóc", "đom", "ong", "chuồn", "sâu", "gà", "rùa", "thú",
        };

        /// <summary>Đổi "bạn" → cách gọi, "mình" / "tôi" → cách xưng. "bạn Đạt" (`owner`) → "anh Đạt", riêng ba / mẹ thì bỏ tên. Gọi nhiều lần trên 1 câu vẫn ra y như vậy.</summary>
        public static string Dress(string text, string call, string owner = null)
        {
            if (string.IsNullOrEmpty(text)) return text;
            string you = CallOf(call), me = SelfOf(call);
            List<string> parts = Split(text);
            var sb = new StringBuilder(text.Length + 16);
            string before = null;
            for (int i = 0; i < parts.Count; i++)
            {
                string w = parts[i];
                if (!char.IsLetter(w[0]))
                {
                    sb.Append(w);
                    if (w.Trim().Length > 0) before = null;   // qua dấu câu: chữ trước không còn dính
                    continue;
                }
                string low = w.ToLowerInvariant(), after = i + 2 < parts.Count && parts[i + 1].Trim().Length == 0 ? parts[i + 2] : null;
                string put = null;
                if (low == "mình" || low == "tôi" || low == "tớ") put = before != null && BodyBefore.Contains(before) ? null : me;
                else if (low == "bạn")
                {
                    bool named = owner != null && after == owner;
                    bool friend = before != null && FriendBefore.Contains(before) ||
                                  after != null && (FriendAfter.Contains(after.ToLowerInvariant()) || char.IsUpper(after[0]) && !named);   // "bạn Bông" = bé khác
                    if (!friend) put = you;
                    if (!friend && named && me == "con")
                    {
                        sb.Append(char.IsUpper(w[0]) ? Title(you) : you);
                        i += 2;
                        before = null;
                        continue;
                    }
                }
                sb.Append(put == null ? w : char.IsUpper(w[0]) ? Title(put) : put);
                before = low;
            }
            return sb.ToString();
        }

        /// <summary>Câu người chơi gõ: "mình / tôi" là người chơi, "bạn" là bé (ngược với câu của bé) → viết lại theo kiểu trung tính của lời nhắc.</summary>
        public static string FromOwner(string text)
        {
            if (string.IsNullOrEmpty(text)) return text;
            var sb = new StringBuilder(text.Length + 8);
            string before = null;
            foreach (string w in Split(text))
            {
                string low = w.ToLowerInvariant(), put = null;
                if (low == "mình" || low == "tôi" || low == "tớ" || low == "tui") put = before != null && BodyBefore.Contains(before) ? null : "bạn";
                else if (low == "bạn" && (before == null || !FriendBefore.Contains(before))) put = "bé";
                sb.Append(put == null ? w : char.IsUpper(w[0]) ? Title(put) : put);
                if (char.IsLetter(w[0])) before = low;
            }
            return sb.ToString();
        }

        /// <summary>Đổi cách gọi: điều bé đã nhớ dùng cách gọi cũ thì trả về chữ trung tính "bạn".</summary>
        public static string Undress(string text, string call)
        {
            string old = CallOf(call);
            if (string.IsNullOrEmpty(text)) return text;
            string s = " " + text + " ";
            foreach (string end in new[] { " ", ",", ".", "!", "?", ";" })
                s = s.Replace(" " + old + end, " bạn" + end).Replace(" " + Title(old) + end, " Bạn" + end);
            return s.Substring(1, s.Length - 2);
        }

        /// <summary>Chữ / khoảng giữa các chữ, xen nhau.</summary>
        private static List<string> Split(string s)
        {
            var list = new List<string>();
            int from = 0;
            for (int i = 1; i <= s.Length; i++)
                if (i == s.Length || char.IsLetter(s[i]) != char.IsLetter(s[i - 1]))
                {
                    list.Add(s.Substring(from, i - from));
                    from = i;
                }
            return list;
        }

        // ---- nghe người chơi tự xưng lúc trò chuyện ----

        private static readonly string[] Tell = { "gọi mình là", "gọi tui là", "gọi tôi là", "gọi tớ là", "kêu mình là", "gọi là", "kêu là", "gọi", "kêu" };
        private static readonly string[] Ends = { "đi", "nha", "nhé", "nè", "nghe", "con", "em", "bé", "thôi", "cơ", "chứ", "ạ", "đó" };
        private static readonly string[] Self = { "đây", "nè", "về", "thương", "yêu", "nhớ", "cưng" };

        /// <summary>
        /// Người chơi dặn bé gọi mình là gì ("gọi mẹ đi", "gọi mình là ba nhé"); `hint` = mới tự xưng ("mẹ về rồi nè", "thương ba không"), chỉ
        /// dùng khi chưa chọn. `words` = câu viết thường đã bỏ dấu câu, có khoảng trắng 2 đầu. null = không nói gì về chuyện này.
        /// </summary>
        public static string Heard(string words, out bool hint)
        {
            hint = false;
            if (string.IsNullOrEmpty(words)) return null;
            foreach (string t in Tell)
            {
                int at = words.IndexOf(" " + t + " ", StringComparison.Ordinal);
                if (at < 0) continue;
                string rest = words.Substring(at + t.Length + 1);
                foreach (string k in Known)
                {
                    if (!rest.StartsWith(" " + k + " ", StringComparison.Ordinal)) continue;
                    string tail = rest.Substring(k.Length + 1).Trim();
                    bool sure = t.EndsWith(" là", StringComparison.Ordinal);
                    if (tail.Length == 0 || sure || Array.IndexOf(Ends, tail.Split(' ')[0]) >= 0) return k;
                }
            }
            hint = true;
            foreach (string k in Choices)
            {
                foreach (string s in Self)
                    if (words.Contains(" " + k + " " + s + " ")) return k;
                if (words.Contains(" với " + k + " ") || words.Contains(" của " + k + " ") || words.Contains(" thương " + k + " ")) return k;
            }
            hint = false;
            return null;
        }
    }
}
