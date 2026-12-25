using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace PawAI.Garden
{
    /// <summary>
    /// Điều ước ghi lên đèn trời (26/12, Dat: "Thả đèn trời thì cho ghi điều ước"), C# thuần: làm sạch chữ người chơi gõ, ngắt dòng và chọn cỡ chữ
    /// cho vừa mặt đèn. Điều ước chỉ nằm trên chiếc đèn đang bay: không lưu file, không gửi máy chủ, không đưa vào bộ nhớ / LLM của bé.
    /// </summary>
    public static class WishRules
    {
        /// <summary>Dài nhất bao nhiêu ký tự (đủ 1 câu, chữ trên đèn vẫn đọc được trên màn điện thoại).</summary>
        public const int MaxChars = 50;

        public const int MaxLines = 5;

        /// <summary>Chữ to nhất / nhỏ nhất so với bề ngang mặt giấy.</summary>
        public const float MaxSize = 0.22f, MinSize = 0.13f;

        /// <summary>Bề rộng từng chữ ASCII 32..126 của phông tiêu đề (Grandstander), tính theo cỡ chữ. Chữ có dấu tiếng Việt rộng bằng chữ gốc.</summary>
        private static readonly float[] Advance =
        {
            0.31f, 0.35f, 0.38f, 0.76f, 0.51f, 0.69f, 0.7f, 0.23f, 0.34f, 0.33f, 0.48f, 0.53f, 0.33f, 0.46f, 0.32f, 0.48f, 0.54f, 0.4f, 0.5f, 0.52f, 0.55f, 0.57f, 0.58f, 0.51f,
            0.62f, 0.53f, 0.28f, 0.3f, 0.4f, 0.53f, 0.4f, 0.52f, 0.96f, 0.59f, 0.59f, 0.57f, 0.6f, 0.48f, 0.47f, 0.64f, 0.55f, 0.29f, 0.59f, 0.55f, 0.48f, 0.74f, 0.64f, 0.68f,
            0.51f, 0.65f, 0.55f, 0.58f, 0.52f, 0.61f, 0.59f, 0.67f, 0.62f, 0.53f, 0.52f, 0.37f, 0.36f, 0.31f, 0.52f, 0.77f, 0.33f, 0.65f, 0.6f, 0.51f, 0.6f, 0.56f, 0.45f, 0.62f,
            0.56f, 0.3f, 0.35f, 0.58f, 0.32f, 0.93f, 0.67f, 0.58f, 0.61f, 0.6f, 0.43f, 0.49f, 0.48f, 0.59f, 0.5f, 0.76f, 0.57f, 0.54f, 0.54f, 0.33f, 0.24f, 0.31f, 0.53f,
        };

        /// <summary>Gộp dấu, bỏ xuống dòng / ký tự lạ / emoji (phông của game không có hình đó), cắt còn <see cref="MaxChars"/>. Rỗng = thả đèn trơn.</summary>
        public static string Clean(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return "";
            string s = raw;
            try
            {
                s = s.Normalize(NormalizationForm.FormC);
            }
            catch (Exception)
            {
                // chuỗi hỏng / nền tảng không hỗ trợ: dùng nguyên chuỗi
            }
            var sb = new StringBuilder(s.Length);
            bool space = false;
            foreach (char ch in s)
            {
                if (char.IsWhiteSpace(ch) || char.IsControl(ch))
                {
                    space = sb.Length > 0;
                    continue;
                }
                UnicodeCategory c = char.GetUnicodeCategory(ch);
                if (char.IsSurrogate(ch) || ch == '\uFE0F' || ch == '\u200D' || c == UnicodeCategory.OtherSymbol || c == UnicodeCategory.PrivateUse || c == UnicodeCategory.OtherNotAssigned || c == UnicodeCategory.Format) continue;
                if (space) sb.Append(' ');
                space = false;
                sb.Append(ch);
            }
            string t = sb.ToString();
            return t.Length > MaxChars ? t.Substring(0, MaxChars).TrimEnd() : t;
        }

        /// <summary>Còn gõ được mấy chữ.</summary>
        public static int Left(string typed) => Math.Max(0, MaxChars - (typed ?? "").Length);

        /// <summary>Bề ngang 1 dòng tính theo cỡ chữ (1 = bằng cỡ chữ).</summary>
        public static float Width(string line)
        {
            float w = 0f;
            if (string.IsNullOrEmpty(line)) return w;
            foreach (char raw in line.Normalize(NormalizationForm.FormD))
            {
                if (char.GetUnicodeCategory(raw) == UnicodeCategory.NonSpacingMark) continue;
                char ch = raw == 'đ' ? 'd' : raw == 'Đ' ? 'D' : raw;
                w += ch >= 32 && ch < 127 ? Advance[ch - 32] : ch == '…' ? 0.77f : ch > 0x2E7F ? 1f : 0.65f;
            }
            return w;
        }

        /// <summary>
        /// Ngắt điều ước thành các dòng cho mặt giấy rộng 1, cao `tall` (cùng đơn vị) và cỡ chữ `size`: thử từ chữ to nhất xuống tới khi vừa.
        /// Chữ dài hơn 1 dòng thì cắt giữa chữ.
        /// </summary>
        public static List<string> Layout(string wish, float tall, out float size)
        {
            var lines = new List<string>();
            size = MaxSize;
            if (string.IsNullOrEmpty(wish)) return lines;
            for (size = MaxSize; ; size -= 0.01f)
            {
                bool cut = Wrap(wish, 1f / size, lines);
                bool last = size <= MinSize + 1e-4f;
                if ((!cut && lines.Count <= MaxLines && lines.Count * size * LineHeight <= tall) || last) break;
            }
            return lines;
        }

        /// <summary>Khoảng cách 2 dòng so với cỡ chữ (dấu tiếng Việt chồng 2 tầng không chạm dòng trên).</summary>
        public const float LineHeight = 1.18f;

        /// <summary>Ngắt theo khoảng trắng; trả true nếu có chữ phải cắt đôi.</summary>
        private static bool Wrap(string s, float max, List<string> lines)
        {
            lines.Clear();
            bool cut = false;
            string cur = "";
            foreach (string part in s.Split(' '))
            {
                string word = part;
                while (Width(word) > max && word.Length > 1)
                {
                    if (cur.Length > 0)
                    {
                        lines.Add(cur);
                        cur = "";
                    }
                    int n = word.Length - 1;
                    while (n > 1 && Width(word.Substring(0, n)) > max) n--;
                    lines.Add(word.Substring(0, n));
                    word = word.Substring(n);
                    cut = true;
                }
                string both = cur.Length == 0 ? word : cur + " " + word;
                if (Width(both) <= max) cur = both;
                else
                {
                    lines.Add(cur);
                    cur = word;
                }
            }
            if (cur.Length > 0) lines.Add(cur);
            return cut;
        }
    }
}
