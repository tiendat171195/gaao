using System.Collections.Generic;
using System.Text;

namespace PawAI.Pet
{
    /// <summary>
    /// 1 ván cờ ca-rô viết gọn để gửi giữa các máy (G116): số ván, bé đi trước (0 / 1), rồi các ô đã đi theo thứ tự. "1" + "0" + "408" = ván 1, bé thứ nhất đi trước, đã đi 4, 0, 8.
    /// Gửi cả ván chứ không chỉ nước cuối, nên máy vào sau hoặc lỡ tin vẫn theo kịp.
    /// </summary>
    public static class BoardMoves
    {
        public const int MaxRound = 9;

        public static string Write(int round, int first, IReadOnlyList<int> cells)
        {
            var sb = new StringBuilder(2 + cells.Count);
            sb.Append((char)('0' + round)).Append((char)('0' + first));
            foreach (int c in cells) sb.Append((char)('0' + c));
            return sb.ToString();
        }

        /// <summary>Đúng khuôn và là 1 ván đi được (không ô nào 2 lần, không đi tiếp sau khi đã có bé thắng).</summary>
        public static bool TryRead(string s, out int round, out int first, out List<int> cells)
        {
            round = first = 0;
            cells = null;
            if (s == null || s.Length < 2 || s.Length > 2 + TicTacToe.Size) return false;
            round = s[0] - '0';
            first = s[1] - '0';
            if (round < 1 || round > MaxRound || first < 0 || first > 1) return false;
            var list = new List<int>();
            var g = new BoardGame();
            for (int i = 2; i < s.Length; i++)
            {
                int c = s[i] - '0';
                if (c < 0 || c >= TicTacToe.Size || g.Over || g.Cells[c] != 0) return false;
                g.Place((first + list.Count) % 2, c);
                list.Add(c);
            }
            cells = list;
            return true;
        }

        public static bool Valid(string s) => TryRead(s, out _, out _, out _);
    }
}
