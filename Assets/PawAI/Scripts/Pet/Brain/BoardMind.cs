using System;
using System.Collections.Generic;
using System.Text;
using PawAI.Core;

namespace PawAI.Pet
{
    // =====================================================================================================================
    // G113 · Cờ ca-rô 3 x 3 (Dat 2/1/2027: "Làm thêm trò tic tac toe khi bé qua vườn nhau, vẽ ô trên đất của vườn. Bé chơi bằng brain ai
    // của mình, tùy bé thông minh hay ko").
    //  * Khôn hay khờ: tính từ não của chính bé (nét bẩm sinh, tò mò, được chủ dạy / chơi cùng nhiều ít, tập trung hay lười, tuổi).
    //  * Khôn = NHÌN RA được nhiều hơn: thấy mình sắp thắng, thấy bạn sắp thắng, biết chỗ đẹp, biết giăng bẫy 2 hướng, biết né bẫy.
    //    Không phải máy tính nước đi hay nhất rồi cố tình đi sai: bé chỉ chọn trong những gì bé nhìn ra.
    //  * Học từ ván thua: quên chặn mà thua thì lần sau nhớ chặn. Bé khôn học nhanh, trần cao hơn.
    //  * Còn phân vân giữa mấy ô hay như nhau thì hỏi bộ não AI trên máy (PlayDate.AskMind), kèm lý do bằng lời của bé.
    // =====================================================================================================================

    /// <summary>5 điều bé biết về cờ. Giữ nguyên số (file lưu + mã gửi máy khác dùng số).</summary>
    public enum BoardSkill { Finish = 0, Block = 1, Place = 2, Trap = 3, Foresee = 4 }

    /// <summary>Vì sao bé chọn ô này.</summary>
    public enum BoardWhy { Finish = 0, Block = 1, Trap = 2, Foresee = 3, Line = 4, Center = 5, Corner = 6, Near = 7, Fav = 8, Whim = 9, Plan = 10 }

    /// <summary>Luật cờ 3 x 3. Ô 0..8 theo hàng, hàng 0 ở xa người xem; 0 = trống, 1 / 2 = dấu của 2 bên.</summary>
    public static class TicTacToe
    {
        public const int Size = 9;

        public static readonly int[][] Lines =
        {
            new[] { 0, 1, 2 }, new[] { 3, 4, 5 }, new[] { 6, 7, 8 }, new[] { 0, 3, 6 }, new[] { 1, 4, 7 }, new[] { 2, 5, 8 }, new[] { 0, 4, 8 }, new[] { 2, 4, 6 },
        };

        /// <summary>Hàng thắng thứ mấy trong <see cref="Lines"/> (-1 = chưa ai thắng).</summary>
        public static int WonLine(int[] c)
        {
            for (int i = 0; i < Lines.Length; i++)
            {
                int[] l = Lines[i];
                if (c[l[0]] != 0 && c[l[0]] == c[l[1]] && c[l[1]] == c[l[2]]) return i;
            }
            return -1;
        }

        public static List<int> Free(int[] c)
        {
            var o = new List<int>();
            for (int i = 0; i < Size; i++)
                if (c[i] == 0) o.Add(i);
            return o;
        }

        /// <summary>Các ô mà bên `me` đi vào là đủ 3 thẳng hàng.</summary>
        public static List<int> Finishing(int[] c, int me)
        {
            var o = new List<int>();
            foreach (int[] l in Lines)
            {
                int mine = 0, gap = -1, gaps = 0;
                foreach (int i in l)
                    if (c[i] == me) mine++;
                    else if (c[i] == 0) { gap = i; gaps++; }
                if (mine == 2 && gaps == 1 && !o.Contains(gap)) o.Add(gap);
            }
            return o;
        }

        /// <summary>Các ô mà bên `me` đi vào thì dọa thắng 2 hướng cùng lúc (bẫy).</summary>
        public static List<int> Forks(int[] c, int me)
        {
            var o = new List<int>();
            foreach (int i in Free(c))
            {
                c[i] = me;
                if (Finishing(c, me).Count >= 2) o.Add(i);
                c[i] = 0;
            }
            return o;
        }

        /// <summary>Số hàng đi qua ô `i` mà bên `me` đã có 1 dấu, còn lại trống (đi vào thì thành 2).</summary>
        public static int OpenLines(int[] c, int me, int i)
        {
            int n = 0;
            foreach (int[] l in Lines)
            {
                if (Array.IndexOf(l, i) < 0) continue;
                int mine = 0, other = 0;
                foreach (int k in l)
                    if (c[k] == me) mine++;
                    else if (c[k] != 0) other++;
                if (mine == 1 && other == 0) n++;
            }
            return n;
        }

        private static readonly sbyte[] Known = new sbyte[19683];   // 3^9 thế cờ, tính 1 lần rồi nhớ (giá trị + 2, 0 = chưa tính)

        /// <summary>Thế cờ này đánh đúng hết nước thì bên sắp đi được gì: 1 thắng, 0 hòa, -1 thua.</summary>
        public static int Value(int[] c, int me)
        {
            int key = 0;
            foreach (int v in c) key = key * 3 + (v == 0 ? 0 : v == me ? 1 : 2);
            if (Known[key] != 0) return Known[key] - 2;
            int best;
            if (WonLine(c) >= 0) best = -1;   // bên kia vừa đi xong mà có hàng: bên này thua
            else
            {
                best = -2;
                for (int i = 0; i < Size && best < 1; i++)
                {
                    if (c[i] != 0) continue;
                    c[i] = me;
                    best = Math.Max(best, -Value(c, 3 - me));
                    c[i] = 0;
                }
                if (best == -2) best = 0;
            }
            Known[key] = (sbyte)(best + 2);
            return best;
        }

        /// <summary>Các ô không làm mình thiệt (nếu hai bên đều đánh đúng từ đây).</summary>
        public static List<int> Best(int[] c, int me)
        {
            int want = Value(c, me);
            var o = new List<int>();
            foreach (int i in Free(c))
            {
                c[i] = me;
                if (-Value(c, 3 - me) == want) o.Add(i);
                c[i] = 0;
            }
            return o;
        }
    }

    /// <summary>1 ván: bàn cờ + những gì mỗi bé bỏ lỡ (để rút bài học lúc hết ván). Bé 0 đi dấu 1, bé 1 đi dấu 2.</summary>
    public sealed class BoardGame
    {
        public readonly int[] Cells = new int[TicTacToe.Size];
        public readonly int[] MissedWin = new int[2], MissedBlock = new int[2];

        /// <summary>Có lần dọa thắng 2 hướng cùng lúc.</summary>
        public readonly bool[] Trapped = new bool[2];
        public int Moves { get; private set; }

        /// <summary>Bé thắng (-1 = chưa ai thắng / hòa) và hàng thắng.</summary>
        public int Winner { get; private set; } = -1;
        public int Line { get; private set; } = -1;
        public bool Over => Winner >= 0 || Moves == TicTacToe.Size;

        public void Place(int who, int cell)
        {
            if (Over) throw new InvalidOperationException("ván đã xong");
            if (cell < 0 || cell >= TicTacToe.Size || Cells[cell] != 0) throw new ArgumentException("ô " + cell + " không đi được", nameof(cell));
            int me = who + 1;
            List<int> win = TicTacToe.Finishing(Cells, me), danger = TicTacToe.Finishing(Cells, 3 - me);
            if (win.Count > 0 && !win.Contains(cell)) MissedWin[who]++;
            else if (win.Count == 0 && danger.Count > 0 && !danger.Contains(cell)) MissedBlock[who]++;
            Cells[cell] = me;
            Moves++;
            if (TicTacToe.Finishing(Cells, me).Count >= 2) Trapped[who] = true;
            Line = TicTacToe.WonLine(Cells);
            if (Line >= 0) Winner = who;
        }
    }

    /// <summary>Phần chơi cờ trong trí nhớ của bé (nằm trong BrainData, mất theo bé).</summary>
    public sealed class BoardMemory
    {
        /// <summary>Đã học thêm bao nhiêu ở mỗi điều (theo <see cref="BoardSkill"/>), cộng lên vốn khôn sẵn có.</summary>
        public List<float> Lessons = new List<float>();

        /// <summary>Hôm nay đã học bao nhiêu (có trần: ngủ dậy mới học thêm được), nhờ AI chọn nước mấy lần.</summary>
        public string Day;
        public float LearnedToday;
        public int AsksToday;

        public int Games, Wins, Losses;

        /// <summary>Bài học nhớ nhất từ ván thua gần đây (BoardSkill, -1 = không có): lần tới làm được thì bé "nhớ ra".</summary>
        public int LastLesson = -1;
    }

    /// <summary>1 ô bé đang cân nhắc + vì sao.</summary>
    public struct BoardOption
    {
        public int Cell;
        public BoardWhy Why;
        public float Score;
    }

    /// <summary>Bé nghĩ xong 1 nước.</summary>
    public sealed class BoardThought
    {
        public int Cell;
        public BoardWhy Why;

        /// <summary>Các ô bé ngó qua theo thứ tự, ô chọn đứng cuối.</summary>
        public readonly List<int> Looked = new List<int>();

        /// <summary>2–3 ô bé thấy hay như nhau: có bộ não AI thì để AI chọn. Rỗng = bé đã chắc.</summary>
        public readonly List<BoardOption> Options = new List<BoardOption>();

        /// <summary>Đang lơ đãng nghĩ chuyện khác.</summary>
        public bool Dreamy;

        public float Seconds;
    }

    /// <summary>
    /// Đầu óc chơi cờ của 1 bé: khôn cỡ nào + 5 điều đã biết. Bé nhà mình tính từ bộ não; bé bạn đọc từ mã ngắn đi kèm thẻ bé; hàng xóm của game
    /// tính từ mã DNA; không biết gì (máy chủ bản cũ) thì đoán theo tính nết và tuổi.
    /// </summary>
    public sealed class BoardMind
    {
        private const char Version = '1', Zero = 'A';
        private const int Steps = 20, Count = 5;
        public const int CodeLength = 3 + Count;

        private readonly float[] _skill = new float[Count];

        private BoardMind(Manner manner, float wit, int fav)
        {
            Manner = manner ?? MannerRules.From(new[] { 0.5f, 0.5f, 0.4f, 0.5f, 0.5f, 0.5f, 0.5f, 0.5f, 0.5f });
            Wit = Clamp01(wit);
            Fav = ((fav % TicTacToe.Size) + TicTacToe.Size) % TicTacToe.Size;
        }

        /// <summary>Khôn 0..1.</summary>
        public float Wit { get; }

        /// <summary>Ô bé thích bẩm sinh.</summary>
        public int Fav { get; }
        public Manner Manner { get; }

        /// <summary>Bài học từ ván thua trước còn in trong đầu (BoardSkill, -1 = không).</summary>
        public int Fresh { get; set; } = -1;

        public float this[BoardSkill s] => _skill[(int)s];

        // ---- khôn từ đâu ra ----

        private static readonly float[] Grown = { 0.5f, 0.68f, 0.84f, 0.95f, 1f };

        private static float Age(int stage) => Grown[Math.Max(0, Math.Min(Grown.Length - 1, stage))];

        /// <summary>
        /// Bé khôn cỡ nào (0..1): sáng dạ bẩm sinh 34%, được chủ dạy và chơi cùng 32%, tò mò 22%, biết tập trung 12%; rồi nhân theo tuổi.
        /// 2 bé cùng tuổi vẫn chênh nhau nhiều; bé nhỏ sáng dạ hơn được bé lớn khờ.
        /// </summary>
        public static float WitOf(BrainData b, uint seed, int stage)
        {
            if (b == null) return 0.4f * Age(stage);
            float born = Born(seed), calm = 1f - 0.6f * BrainRules.Trait(b, TraitKind.Lazy) - 0.4f * (b.Recall?.Quirks?.Restless ?? 0.5f);
            float raw = 0.34f * born + 0.32f * Taught(b) + 0.22f * BrainRules.Trait(b, TraitKind.Curious) + 0.12f * calm;
            return Clamp01(0.5f + (raw - 0.45f) * 1.5f) * Age(stage);
        }

        /// <summary>Sáng dạ bẩm sinh 0..1 (gieo từ gene, cả đời không đổi).</summary>
        public static float Born(uint seed) => Hash(seed, 7919u) % 1001u / 1000f;

        /// <summary>Được chủ dạy, chơi cùng, trò chuyện nhiều ít 0..1 (tăng nhanh lúc đầu, chậm dần).</summary>
        public static float Taught(BrainData b)
        {
            float n = 0f;
            void Add(ActivityKind k, float each)
            {
                if (b.Activities != null && (int)k < b.Activities.Count) n += each * Math.Max(0, b.Activities[(int)k]);
            }
            Add(ActivityKind.Play, 1f);
            Add(ActivityKind.Walk, 2f);
            Add(ActivityKind.Trick, 2f);
            Add(ActivityKind.Wish, 0.6f);
            Add(ActivityKind.Train, 0.5f);
            if (b.Heard != null)
                foreach (HeardWord w in b.Heard)
                    if (w != null) n += 0.5f * Math.Min(20, Math.Max(0, w.Count));
            return n / (n + 60f);
        }

        private static float Start(BoardSkill s, float wit)
        {
            switch (s)
            {
                case BoardSkill.Finish: return Clamp01(0.3f + 0.75f * wit);
                case BoardSkill.Block: return Clamp01(0.08f + 0.88f * wit);
                case BoardSkill.Place: return Clamp01(0.05f + 0.95f * wit);
                case BoardSkill.Trap: return Clamp01(1.25f * wit - 0.4f);
                default: return Clamp01(1.3f * wit - 0.5f);
            }
        }

        /// <summary>Học giỏi tới đâu là hết mức: điều dễ thì bé nào cũng khá lên được, giăng bẫy / né bẫy thì phải khôn.</summary>
        public static float Cap(BoardSkill s, float wit) => s <= BoardSkill.Place ? Clamp01(0.62f + 0.45f * wit) : Clamp01(0.12f + wit);

        private void Fill(IList<float> lessons)
        {
            for (int i = 0; i < Count; i++)
            {
                float start = Start((BoardSkill)i, Wit), extra = lessons != null && i < lessons.Count ? Math.Max(0f, lessons[i]) : 0f;
                _skill[i] = Math.Max(start, Math.Min(Cap((BoardSkill)i, Wit), start + extra));
            }
        }

        /// <summary>Học thêm 1 chút (trong buổi chơi này).</summary>
        public void Learn(BoardSkill s, float by) => _skill[(int)s] = Math.Max(_skill[(int)s], Math.Min(Cap(s, Wit), _skill[(int)s] + Math.Max(0f, by)));

        // ---- bé nào thì lấy từ đâu ----

        /// <summary>Bé có bộ não này. `seed` = gene ẩn.</summary>
        public static BoardMind Of(BrainData b, uint seed, int stage)
        {
            if (b == null) return null;
            var m = new BoardMind(MannerRules.Of(b, stage), WitOf(b, seed, stage), (int)(Hash(seed, 31u) % 9u));
            m.Fill(b.Board?.Lessons);
            m.Fresh = b.Board?.LastLesson ?? -1;
            return m;
        }

        /// <summary>Hàng xóm của game: khôn khờ cố định theo DNA, trải đều từ khờ tới sáng dạ; lớn lên thì khôn hơn.</summary>
        public static BoardMind Neighbour(string dna, Manner manner, int stage)
        {
            uint h = 2166136261u;
            foreach (char ch in dna ?? "") h = (h ^ ch) * 16777619u;
            float raw = Hash(h, 97u) % 1001u / 1000f;
            var m = new BoardMind(manner, (0.08f + 0.92f * raw) * Age(stage), (int)(Hash(h, 31u) % 9u));
            m.Fill(null);
            return m;
        }

        /// <summary>Không có mã (máy chủ bản cũ): đoán theo tính nết + tuổi.</summary>
        public static BoardMind Guess(Manner manner, int stage)
        {
            float wit = manner == null ? 0.5f : 0.3f + 0.45f * manner.Curious + 0.15f * (1f - manner.Lazy);
            var m = new BoardMind(manner, wit * Age(stage), 4);
            m.Fill(null);
            return m;
        }

        /// <summary>Khôn khờ tự đặt (test, bảng DEV, ảnh xem thử).</summary>
        public static BoardMind Make(float wit, Manner manner = null, int fav = 4)
        {
            var m = new BoardMind(manner, wit, fav);
            m.Fill(null);
            return m;
        }

        /// <summary>Mã ngắn đi kèm thẻ bé: chỉ có mức khôn, 5 điều đã biết, ô ưa thích. Không có lời nói hay ký ức.</summary>
        public string Write()
        {
            var sb = new StringBuilder(CodeLength).Append(Version).Append(Letter(Wit));
            foreach (float s in _skill) sb.Append(Letter(s));
            return sb.Append((char)('0' + Fav)).ToString();
        }

        /// <summary>Đọc mã từ mạng. Thiếu, sai, lạ = null, không bao giờ ném lỗi.</summary>
        public static BoardMind Read(string code, Manner manner)
        {
            if (code == null || code.Length != CodeLength || code[0] != Version) return null;
            int fav = code[CodeLength - 1] - '0';
            if (fav < 0 || fav >= TicTacToe.Size) return null;
            for (int i = 1; i <= 1 + Count; i++)
                if (code[i] < Zero || code[i] > Zero + Steps) return null;
            var m = new BoardMind(manner, (code[1] - Zero) / (float)Steps, fav);
            for (int i = 0; i < Count; i++) m._skill[i] = (code[2 + i] - Zero) / (float)Steps;
            return m;
        }

        /// <summary>Máy chủ: chỉ cho qua mã đúng khuôn.</summary>
        public static string Clean(string code) => Read(code, null)?.Write();

        private static char Letter(float v) => (char)(Zero + (int)Math.Round(Clamp01(v) * Steps));

        private static float Clamp01(float v) => float.IsNaN(v) || v < 0f ? 0f : v > 1f ? 1f : v;

        private static uint Hash(uint seed, uint salt)
        {
            uint h = seed * 2654435761u ^ salt * 40503u;
            h ^= h >> 15;
            h *= 2246822519u;
            h ^= h >> 13;
            h *= 3266489917u;
            return h ^ (h >> 16);
        }

        public override string ToString() =>
            string.Format(System.Globalization.CultureInfo.InvariantCulture, "khôn {0:0.00} · ăn {1:0.00} · chặn {2:0.00} · chỗ đẹp {3:0.00} · bẫy {4:0.00} · né bẫy {5:0.00}",
                          Wit, _skill[0], _skill[1], _skill[2], _skill[3], _skill[4]);
    }

    /// <summary>Bé nghĩ 1 nước, rút bài học, kể lại cho bộ não AI (C# thuần, test được).</summary>
    public static class BoardRules
    {
        /// <summary>Mỗi ngày học tối đa bấy nhiêu (cộng cả 5 điều): chơi liền chục ván cũng không thành cao thủ trong 1 buổi.</summary>
        public const float LearnPerDay = 0.45f;

        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;

        /// <summary>Bé này hay lơ đãng cỡ nào lúc đang nghĩ: khờ, lười hoặc hiếu động quá, mệt thì dễ lơ đãng.</summary>
        public static float DreamChance(BoardMind m, float tired)
        {
            float dull = 1f - m.Wit;
            return Math.Min(0.5f, 0.42f * dull * (float)Math.Sqrt(dull) * (0.6f + 0.4f * Math.Max(m.Manner.Lazy, m.Manner.Energy)) + 0.12f * tired * dull);
        }

        /// <summary>
        /// Bé nghĩ 1 nước. `me` = dấu của bé (1 / 2), `near` = cột gần chỗ bé ngồi (0 trái, 2 phải), `tired` 0..1.
        /// Thứ tự nhìn: mình sắp thắng → bạn sắp thắng → giăng bẫy → né nước thua → ô bé ưng. Mỗi bước bé có thể không nhìn ra.
        /// </summary>
        public static BoardThought Think(BoardMind m, int[] cells, int me, int near, float tired, IRandom rng)
        {
            if (m == null) throw new ArgumentNullException(nameof(m));
            var t = new BoardThought();
            Manner w = m.Manner;
            float Next() => (float)rng.NextDouble();
            List<int> free = TicTacToe.Free(cells), win = TicTacToe.Finishing(cells, me), danger = TicTacToe.Finishing(cells, 3 - me);
            t.Dreamy = Next() < DreamChance(m, tired);
            float sharp = t.Dreamy ? 0.35f : 1f, care = 1.15f - 0.4f * w.Groomer + 0.25f * w.Energy;   // kỹ tính thì ít sót, nhấp nhổm thì hay sót
            bool Sees(BoardSkill s, float slip) => Next() < sharp * (1f - Clamp01((1f - m[s]) * slip));

            bool seesWin = Sees(BoardSkill.Finish, care * (0.85f + 0.4f * w.Timid));                 // bé nhát lo thủ, hay bỏ lỡ lúc thắng
            bool seesDanger = Sees(BoardSkill.Block, care * (0.8f + 0.6f * w.Rival * w.Bold));       // bé hiếu thắng lo ăn, hay quên chặn
            float deepCare = Math.Max(1f, care);   // tính xa là chuyện khôn hay không, kỹ tính mà chưa biết thì cũng không tự nghĩ ra
            bool seesTrap = Sees(BoardSkill.Trap, deepCare), foresees = Sees(BoardSkill.Foresee, deepCare);
            if (win.Count > 0 && seesWin) return Sure(t, win[rng.Next(win.Count)], BoardWhy.Finish, 0.55f + 0.25f * w.Lazy);
            if (danger.Count > 0 && seesDanger) return Sure(t, danger[rng.Next(danger.Count)], BoardWhy.Block, 0.9f * Pace(w));
            List<int> forks = TicTacToe.Forks(cells, me);
            if (forks.Count > 0 && seesTrap) return Sure(t, forks[rng.Next(forks.Count)], BoardWhy.Trap, 1.7f * Pace(w));

            BoardWhy deep = BoardWhy.Whim;   // Whim = không có gì phải tính xa
            List<int> pool = free;
            if (foresees && free.Count < TicTacToe.Size)
            {
                List<int> safe = TicTacToe.Best(cells, me);
                if (safe.Count * 2 <= free.Count) deep = TicTacToe.Value(cells, me) > 0 ? BoardWhy.Plan : BoardWhy.Foresee;
                pool = safe;
            }
            float place = m[BoardSkill.Place];
            var all = new List<BoardOption>();
            foreach (int c in pool)
            {
                int open = TicTacToe.OpenLines(cells, me, c), far = Math.Abs(c % 3 - near);
                bool mid = c == 4, corner = c % 2 == 0 && !mid;
                float knows = place * ((mid ? 1.5f : corner ? 0.9f : 0f) + 0.7f * open);
                float lazy = 0.55f * w.Lazy * (1f - 0.5f * far), whim = (1f - place) * 1.2f * Next() + 0.45f * w.Curious * Next(), fav = c == m.Fav ? 0.45f : 0f, pride = mid ? 0.35f * w.Proud : 0f;
                BoardWhy why = deep != BoardWhy.Whim ? deep
                             : knows > lazy && knows > whim && knows > 0.3f ? (open > 0 ? BoardWhy.Line : mid ? BoardWhy.Center : corner ? BoardWhy.Corner : BoardWhy.Whim)
                             : fav > lazy ? BoardWhy.Fav : lazy > whim ? BoardWhy.Near : BoardWhy.Whim;
                all.Add(new BoardOption { Cell = c, Why = why, Score = knows + lazy + whim + fav + pride });
            }
            all.Sort((a, b) => a.Score != b.Score ? b.Score.CompareTo(a.Score) : a.Cell.CompareTo(b.Cell));
            int n = 1;
            while (n < 3 && n < all.Count && all[n].Score > all[0].Score - 0.4f) n++;
            float pick = Next() * (n == 1 ? 1f : n == 2 ? 1.5f : 1.8f);   // ô ưng nhất được chọn nhiều hơn
            BoardOption chosen = all[pick < 1f ? 0 : pick < 1.5f ? 1 : 2];
            t.Cell = chosen.Cell;
            t.Why = chosen.Why;
            if (!t.Dreamy && n > 1) for (int i = 0; i < n; i++) t.Options.Add(all[i]);
            int glance = t.Dreamy ? 0 : Math.Min(all.Count - 1, m.Wit > 0.6f ? 2 : m.Wit > 0.25f ? 1 : 0);   // bé khôn ngó nhiều ô trước khi chọn
            for (int i = 0; i < all.Count && t.Looked.Count < glance; i++)
                if (all[i].Cell != t.Cell) t.Looked.Add(all[i].Cell);
            t.Looked.Add(t.Cell);
            t.Seconds = Math.Max(0.6f, Math.Min(3.6f, (t.Dreamy ? 1.2f + 1.6f * w.Lazy : 0.7f + 0.6f * t.Looked.Count) * Pace(w)));
            return t;
        }

        /// <summary>Nhìn từ ngoài vào thì nước `cell` là nước gì (bé trên máy khác đã quyết, máy mình chỉ biết ô).</summary>
        public static BoardWhy WhyOf(int[] cells, int me, int cell) =>
            TicTacToe.Finishing(cells, me).Contains(cell) ? BoardWhy.Finish : TicTacToe.Finishing(cells, 3 - me).Contains(cell) ? BoardWhy.Block : TicTacToe.Forks(cells, me).Contains(cell) ? BoardWhy.Trap
            : TicTacToe.OpenLines(cells, me, cell) > 0 ? BoardWhy.Line : cell == 4 ? BoardWhy.Center : cell % 2 == 0 ? BoardWhy.Corner : BoardWhy.Whim;

        private static float Pace(Manner w) => 0.8f + 0.5f * w.Groomer + 0.3f * w.Lazy - 0.4f * w.Energy;

        private static BoardThought Sure(BoardThought t, int cell, BoardWhy why, float seconds)
        {
            t.Dreamy = false;   // nhìn ra được thì không phải lơ đãng
            t.Cell = cell;
            t.Why = why;
            t.Looked.Add(cell);
            t.Seconds = Math.Max(0.5f, Math.Min(2.8f, seconds));
            return t;
        }

        // ---- học ----

        /// <summary>Hết ván, bé `who` rút ra gì: 5 số học thêm (chưa nhân độ khôn) + bài học chính (-1 = không có).</summary>
        public static float[] Study(BoardGame g, int who, out int main)
        {
            var o = new float[5];
            bool lost = g.Winner == 1 - who, won = g.Winner == who;
            o[(int)BoardSkill.Place] += 0.02f;
            if (g.MissedWin[who] > 0) o[(int)BoardSkill.Finish] += 0.1f;
            if (g.MissedBlock[who] > 0) o[(int)BoardSkill.Block] += lost ? 0.14f : 0.05f;   // thua mới thấm
            if (lost && g.Trapped[1 - who])
            {
                o[(int)BoardSkill.Foresee] += 0.12f;
                o[(int)BoardSkill.Trap] += 0.08f;   // bắt chước chiêu của bạn
            }
            if (won && g.Trapped[who]) o[(int)BoardSkill.Trap] += 0.05f;
            if (lost && g.Cells[4] == 2 - who) o[(int)BoardSkill.Place] += 0.05f;   // bạn giữ ô giữa mà thắng
            main = -1;
            float top = 0.06f;
            for (int i = 0; i < o.Length; i++)
                if (o[i] > top)
                {
                    top = o[i];
                    main = i;
                }
            return o;
        }

        private static float Quick(float wit) => 0.55f + 0.9f * wit;

        /// <summary>Học ngay trong buổi chơi (cả bé nhà mình lẫn bé bạn).</summary>
        public static void Learn(BoardMind m, BoardGame g, int who)
        {
            float[] gain = Study(g, who, out int main);
            for (int i = 0; i < gain.Length; i++) m.Learn((BoardSkill)i, gain[i] * Quick(m.Wit));
            if (main >= 0) m.Fresh = main;
        }

        /// <summary>Ghi vào bộ não của bé (lưu lâu dài, có trần mỗi ngày).</summary>
        public static void Keep(BrainData b, BoardGame g, int who, float wit, string today)
        {
            if (b == null || g == null) return;
            Fix(b);
            BoardMemory m = b.Board;
            NewDay(m, today);
            m.Games++;
            if (g.Winner == who) m.Wins++;
            else if (g.Winner == 1 - who) m.Losses++;
            float[] gain = Study(g, who, out int main);
            for (int i = 0; i < gain.Length; i++)
            {
                float by = Math.Min(gain[i] * Quick(wit), LearnPerDay - m.LearnedToday);
                if (by <= 0f) continue;
                m.Lessons[i] = Math.Min(1f, m.Lessons[i] + by);
                m.LearnedToday += by;
            }
            if (main >= 0) m.LastLesson = main;
        }

        public static void NewDay(BoardMemory m, string today)
        {
            if (m.Day == today) return;
            m.Day = today;
            m.LearnedToday = 0f;
            m.AsksToday = 0;
        }

        public static void Fix(BrainData b)
        {
            if (b.Board == null) b.Board = new BoardMemory();
            b.Board.Lessons = BrainRules.Sized(b.Board.Lessons, 5, 0f);
            for (int i = 0; i < 5; i++)
                if (float.IsNaN(b.Board.Lessons[i]) || b.Board.Lessons[i] < 0f) b.Board.Lessons[i] = 0f;
            if (b.Board.LastLesson < -1 || b.Board.LastLesson > 4) b.Board.LastLesson = -1;
        }

        // ---- kể cho bộ não AI ----

        private static readonly string[] CellNames =
            { "góc trên bên trái", "cạnh trên", "góc trên bên phải", "cạnh trái", "ô chính giữa", "cạnh phải", "góc dưới bên trái", "cạnh dưới", "góc dưới bên phải" };

        public static string CellName(int cell) => CellNames[Math.Max(0, Math.Min(8, cell))];

        /// <summary>1 lựa chọn đưa bộ não AI: ô nào + bé thấy gì ở ô đó.</summary>
        public static string Label(BoardOption o)
        {
            string why;
            switch (o.Why)
            {
                case BoardWhy.Foresee: why = "không bị bạn kia giăng bẫy"; break;
                case BoardWhy.Plan: why = "tính trước thì dồn được bạn kia"; break;
                case BoardWhy.Line: why = "nối tiếp nét mình đã vạch"; break;
                case BoardWhy.Center: why = "nối được nhiều hướng nhất"; break;
                case BoardWhy.Corner: why = "từ góc nối được ba hướng"; break;
                case BoardWhy.Near: why = "gần ngay chỗ mình ngồi"; break;
                case BoardWhy.Fav: why = "ô mình thích xưa giờ"; break;
                default: why = "nhìn hay hay, vạch thử xem"; break;
            }
            return "vạch vào " + CellName(o.Cell) + ", " + why;
        }

        /// <summary>"Chuyện lúc này" gửi kèm khi nhờ AI chọn ô.</summary>
        public static string Facts(int[] cells, int me, string foe)
        {
            int mine = 0, theirs = 0;
            foreach (int c in cells)
                if (c == me) mine++;
                else if (c != 0) theirs++;
            return "Bé đang chơi cờ ca-rô vẽ trên đất với " + foe + ", ai có ba nét thẳng hàng trước là thắng. Bé đã vạch " + mine + " nét, " + foe + " " + theirs + " nét.";
        }

        private static readonly string[] LessonFacts =
        {
            "Bé tiếc vì lúc nãy sắp thắng mà không nhìn ra.", "Bé thua vì quên chặn lúc bạn kia sắp đủ ba nét.", "Bé thấy giữ được ô giữa thì dễ thắng hơn.",
            "Bé học được chiêu giăng bẫy hai hướng của bạn kia.", "Bé thua vì mắc bẫy hai hướng, chặn bên này thì hở bên kia.",
        };

        /// <summary>"Chuyện lúc này" để AI nói 1 câu lúc hết ván.</summary>
        public static string EndFacts(BoardGame g, int who, string foe)
        {
            Study(g, who, out int main);
            string s = g.Winner < 0 ? "Bé vừa chơi cờ ca-rô hòa với " + foe + "." : g.Winner == who ? "Bé vừa thắng " + foe + " ván cờ ca-rô." : "Bé vừa thua " + foe + " ván cờ ca-rô.";
            if (g.Winner == who && g.Trapped[who]) return s + " Bé giăng bẫy hai hướng nên " + foe + " chặn không kịp.";
            return main >= 0 && g.Winner != who ? s + " " + LessonFacts[main] : s;
        }

        /// <summary>1 dòng ký ức sau buổi chơi (bé nhớ để lúc trò chuyện kể lại).</summary>
        public static string MemoryLine(string foe, int won, int lost, int drawn) =>
            "Mình chơi cờ ca-rô vẽ trên đất với " + foe + ", thắng " + won + " ván, thua " + lost + " ván" + (drawn > 0 ? ", hòa " + drawn + " ván" : "") + ".";
    }
}
