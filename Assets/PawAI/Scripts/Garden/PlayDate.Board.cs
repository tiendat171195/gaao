using System;
using System.Collections;
using System.Collections.Generic;
using System.Numerics;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Garden
{
    /// <summary>Bàn cờ ca-rô vẽ trên đất (G113): PlayDate đổi số, View vẽ theo. Ô i: cột i % 3 (trái → phải), hàng i / 3 (0 = xa người xem).</summary>
    public sealed class MeetBoard
    {
        public MeetBoard(Vector2 center, float cell)
        {
            Center = center;
            Cell = cell;
        }

        public Vector2 Center { get; }

        /// <summary>Cạnh 1 ô (m), theo cỡ 2 bé.</summary>
        public float Cell { get; }
        public float Half => Cell * 1.5f;

        /// <summary>Cỏ đã cào ra thành đất trống bao nhiêu 0..1; lúc tàn cuộc thì về 0 (cỏ mọc lại).</summary>
        public float Clear;

        /// <summary>4 đường kẻ: 0 / 1 = dọc trái / phải, 2 / 3 = ngang xa / gần; vạch tới đâu 0..1. Chiều vạch: <see cref="LineEnds"/>.</summary>
        public readonly float[] Lines = new float[4];
        internal readonly bool[] Backward = new bool[4];

        /// <summary>Dấu từng ô (0 trống, 1 = X của bé nhà mình, 2 = O của bé nhà bạn), đã vạch tới đâu 0..1.</summary>
        public readonly int[] Marks = new int[TicTacToe.Size];
        public readonly float[] Drawn = new float[TicTacToe.Size];

        /// <summary>Nét gạch hàng thắng (chỉ số trong TicTacToe.Lines, -1 = chưa có), vạch tới đâu.</summary>
        public int Strike = -1;
        public float StrikeAt;
        internal bool StrikeBack;

        /// <summary>Các nét còn rõ bao nhiêu 0..1 (xóa bàn chơi ván mới thì mờ đi).</summary>
        public float Ink = 1f;

        /// <summary>Tăng mỗi khi có gì đổi (View so để biết lúc nào phải vẽ lại).</summary>
        public int Version { get; private set; }

        /// <summary>Vừa đổi số: báo cho View vẽ lại.</summary>
        public void Touch() => Version++;

        public Vector2 CellAt(int i) => Center + new Vector2((i % 3 - 1) * Cell, (1 - i / 3) * Cell);

        /// <summary>2 đầu đường kẻ thứ `k` theo chiều bé vạch (thò ra khỏi ô một chút cho giống vẽ tay).</summary>
        public void LineEnds(int k, out Vector2 from, out Vector2 to)
        {
            float off = (k % 2 == 0 ? -0.5f : 0.5f) * Cell, end = Half * 0.97f;
            from = Center + (k < 2 ? new Vector2(off, -end) : new Vector2(-end, -off));
            to = Center + (k < 2 ? new Vector2(off, end) : new Vector2(end, -off));
            if (!Backward[k]) return;
            Vector2 t = from;
            from = to;
            to = t;
        }

        public bool StrikeEnds(out Vector2 from, out Vector2 to)
        {
            from = to = Center;
            if (Strike < 0) return false;
            int[] l = TicTacToe.Lines[Strike];
            Vector2 a = CellAt(l[StrikeBack ? 2 : 0]), b = CellAt(l[StrikeBack ? 0 : 2]), d = (b - a) / 2f;
            from = a - d * 0.38f;
            to = b + d * 0.38f;
            return true;
        }
    }

    /// <summary>1 bé đang nghĩ nước cờ (View hiện mây suy nghĩ: bàn cờ nhỏ, ô đang ngó, hoặc đang nghĩ chuyện khác).</summary>
    public sealed class MeetIdea
    {
        public int Who;
        public int[] Cells;
        public readonly List<int> Looked = new List<int>();

        /// <summary>Đang ngó ô nào (-1 = chưa / đang lơ đãng), đã quyết chưa.</summary>
        public int Looking = -1;
        public bool Chosen;

        /// <summary>Nhìn ra gì (chỉ có khi đã quyết).</summary>
        public BoardWhy Why;

        /// <summary>Lơ đãng: đang nghĩ tới chuyện này thay vì nghĩ cờ.</summary>
        public ThoughtPic Dream;

        /// <summary>Bộ não AI đang nghĩ thật (3 chấm) / câu AI viết.</summary>
        public bool Busy;
        public string Words;
        public int Version { get; internal set; }
    }

    /// <summary>
    /// G113 · Cờ ca-rô (tic tac toe) trên đất: 2 bé cào cỏ ra một khoảng đất, mỗi bé kẻ 2 đường, rồi thay nhau đi tới ô mình chọn vạch X / O.
    /// Nước đi do <see cref="BoardRules.Think"/> nghĩ từ đầu óc của chính bé đó; bé nhà mình còn phân vân thì hỏi bộ não AI trên máy (<see cref="AskMind"/>).
    /// Xong ván thì bé rút bài học ngay; bé hiếu thắng / hiếu động mà thua thì đòi gỡ.
    /// </summary>
    public sealed partial class PlayDate
    {
        /// <summary>Chờ bộ não AI chọn nước tối đa bấy nhiêu giây, quá thì bé tự quyết.</summary>
        public const float AskSeconds = 7f;

        public const int MaxRounds = 3;

        /// <summary>Tâm bàn cờ lệch khỏi tâm bãi chơi: xích về phía người xem cho khỏi đè lên sân lát đá.</summary>
        public static readonly Vector2 BoardSpot = new Vector2(0f, -0.85f);

        private readonly int[] _wins = new int[2];
        private int _draws;
        private readonly Vector2[] _home = new Vector2[2];

        /// <summary>Bàn cờ đang có trên đất (null = không có).</summary>
        public MeetBoard Board { get; private set; }

        /// <summary>Bé nào đang nghĩ nước cờ gì (null = không ai).</summary>
        public MeetIdea Idea { get; private set; }

        /// <summary>
        /// Nhờ bộ não AI của bé nhà mình chọn 1 trong 2–3 ô: (các ô bằng lời, chuyện lúc này, trả lời: thứ mấy (-1 = không chọn được) + câu bé nghĩ).
        /// Trả false nếu AI đang bận / máy chưa có. null = không có AI.
        /// </summary>
        public Func<List<string>, string, Action<int, string>, bool> AskMind { get; set; }

        /// <summary>Bé nào là bé nhà mình (bộ não AI chỉ nghĩ cho bé này). Ở vườn nhiều máy cùng xem thì có khi bé mình đứng thứ 2.</summary>
        public int Own { get; set; }

        /// <summary>Xong 1 ván (chưa bị bỏ dở).</summary>
        public event Action<BoardGame> BoardPlayed;

        /// <summary>Bé nhà mình vừa làm đúng điều rút ra từ ván thua trước.</summary>
        public event Action LessonUsed;

        /// <summary>Số ván mỗi bé thắng trong buổi này, số ván hòa.</summary>
        public int BoardWins(int who) => _wins[who];
        public int BoardDraws => _draws;

        private BoardMind Mind(int who)
        {
            MeetPet p = this[who];
            return p.Mind ?? (p.Mind = BoardMind.Guess(p.Ways?.Manner, 2));
        }

        /// <summary>Hết trò thì cỏ mọc trùm lại dần.</summary>
        private void TickBoard()
        {
            if (Board == null || Act == MeetAct.Board && !_cut) return;
            Idea = null;
            Board.Clear -= _dt * (_cut || Act != MeetAct.Rest ? 1.1f : 0.35f);
            Board.Ink = Math.Min(Board.Ink, Board.Clear * 2f);
            Board.Touch();
            if (Board.Clear <= 0f) Board = null;
        }

        // ------------------------------------------------------------------ nhiều máy cùng diễn 1 ván (G116)

        private Func<int, bool> _decides;
        private Action<string> _decided;
        private readonly Dictionary<int, string> _heard = new Dictionary<int, string>();   // theo số ván: bên kia đã sang ván sau thì vẫn còn đủ ván này
        private ulong _boardSeed;
        private int _round, _start;
        private readonly List<int> _cells = new List<int>();

        /// <summary>Chờ máy kia báo nước đi tối đa bấy nhiêu giây sau khi bé đã ngó xong, quá thì máy mình tự tính.</summary>
        public const float HearSeconds = 12f;

        /// <summary>
        /// Ván này nhiều máy cùng diễn: `decides(who)` = nước của bé này do máy mình quyết (bé nhà mình, có hỏi bộ não AI), quyết xong gọi `decided` để gửi cho các máy khác.
        /// Nước của bé khác thì chờ <see cref="Hear"/>.
        /// </summary>
        public void Share(Func<int, bool> decides, Action<string> decided)
        {
            _decides = decides;
            _decided = decided;
        }

        /// <summary>Máy khác báo ván đang tới đâu (<see cref="BoardMoves"/>).</summary>
        public void Hear(string moves)
        {
            if (!BoardMoves.TryRead(moves, out int round, out _, out List<int> cells)) return;
            if (_heard.TryGetValue(round, out string old) && old.Length > 2 + cells.Count) return;   // tin tới trễ
            _heard[round] = moves;
        }

        private bool Shared => _decides != null;

        /// <summary>Ô đi kế tiếp theo tin máy khác: -1 = chưa có. Tin khác với ván đang diễn thì dựng lại ván cho khớp trước.</summary>
        private int Told(ref BoardGame g, ref int who)
        {
            if (!_heard.TryGetValue(_round, out string moves) || !BoardMoves.TryRead(moves, out _, out int first, out List<int> cells) || cells.Count <= _cells.Count) return -1;
            bool same = first == _start;
            for (int i = 0; i < _cells.Count && same; i++) same = _cells[i] == cells[i];
            if (!same)
            {
                g = new BoardGame();
                _cells.Clear();
                _start = first;
                Array.Clear(Board.Marks, 0, Board.Marks.Length);
                Array.Clear(Board.Drawn, 0, Board.Drawn.Length);
            }
            while (_cells.Count < cells.Count - 1)   // vào xem giữa ván: các nước cũ hiện sẵn, chỉ diễn nước mới nhất
            {
                int w = (_start + _cells.Count) % 2, c = cells[_cells.Count];
                g.Place(w, c);
                _cells.Add(c);
                Board.Marks[c] = w + 1;
                Board.Drawn[c] = 1f;
            }
            Board.Touch();
            who = (_start + _cells.Count) % 2;
            return cells[_cells.Count];
        }

        private IEnumerator PlayBoard()
        {
            float cell = Math.Max(0.52f, Math.Min(0.74f, 0.5f + 0.15f * (Mine.Reach + Theirs.Reach)));
            if (Board != null && Board.Clear > 0.3f && Board.Lines[0] + Board.Lines[1] + Board.Lines[2] + Board.Lines[3] > 3.99f)   // bàn cũ còn trên đất: xóa dấu, chơi tiếp luôn
            {
                Board.Clear = 1f;
                int left = Mine.Pos.X <= Theirs.Pos.X ? 0 : 1;
                SetHome(left, -1f);
                SetHome(1 - left, 1f);
                yield return BothTo(_home[0], _home[1], 1.35f, 5f);
                Mine.Face = Theirs.Face = Board.Center;
                yield return WipeBoard();
            }
            else
            {
                Board = new MeetBoard(_field + BoardSpot, cell);
                yield return DrawBoard();
            }
            int first = Who(m => 0.6f * m.Bold + 0.4f * m.Rival);
            if (Shared) _boardSeed = _rng.NextUInt();
            int from = 1;
            foreach (int k in _heard.Keys) from = Math.Max(from, Math.Min(MaxRounds, k));   // vào xem lúc đã sang ván sau
            for (int round = from; round <= MaxRounds && !_cut; round++)
            {
                if (round > from) yield return WipeBoard();
                _round = round;
                _start = first;
                _cells.Clear();
                _game = new BoardGame();
                for (int who = first; !_game.Over && !_cut; who = 1 - _mover) yield return Turn(who);
                if (_cut) break;
                BoardGame g = _game;
                Idea = null;
                yield return EndRound(g);
                if (_cut) break;
                if (round == MaxRounds || g.Winner < 0) break;
                int lost = 1 - g.Winner;
                if (Next() > (_own ? 0.9f * Math.Max(_m[lost].Rival, 0.8f * _m[lost].Energy) - 0.15f : 0.3f)) break;   // thua mà còn hăng thì đòi gỡ
                Say = _name[lost] + " không chịu, đòi chơi ván nữa!";
                this[lost].Face = this[g.Winner].Pos;
                Cue(lost, MeetCue.Hop);
                Cue(lost, MeetCue.Call);
                yield return Wait(1.1f);
                first = lost;
            }
            Idea = null;
            if (_cut) yield break;
            Finish(MeetAct.Board, 0.12f, 0.03f);
            yield return Quirks(RitualCue.AfterPlay, _first);
        }

        // ------------------------------------------------------------------ kẻ bàn

        private IEnumerator DrawBoard()
        {
            MeetBoard b = Board;
            int left = Mine.Pos.X <= Theirs.Pos.X ? 0 : 1, right = 1 - left;
            Say = _name[left] + " và " + _name[right] + " rủ nhau chơi cờ ca-rô!";
            SetHome(left, -1f);
            SetHome(right, 1f);
            yield return BothTo(_home[0], _home[1], 1.35f, 6f);
            if (_cut) yield break;
            Mine.Face = Theirs.Face = b.Center;
            Say = "Hai bé cào cỏ ra một khoảng đất.";
            for (float t = 0f, next = 0f; t < 1.7f && !_cut; t += _dt)
            {
                if (t >= next)
                {
                    Cue(0, MeetCue.Dig);
                    Cue(1, MeetCue.Dig);
                    next += 0.85f;
                }
                b.Clear = Math.Min(1f, t / 1.5f);
                b.Touch();
                yield return null;
            }
            b.Clear = 1f;
            // bé bên trái kẻ dọc trái (gần → xa) rồi ngang xa (trái → phải); bé bên phải kẻ dọc phải (xa → gần) rồi ngang gần (phải → trái): không đụng nhau
            Say = _name[left] + " và " + _name[right] + " mỗi bé kẻ hai đường.";
            b.Backward[1] = b.Backward[3] = true;
            yield return TwoLines(left, 0, right, 1);
            yield return TwoLines(left, 2, right, 3);
            if (_cut) yield break;
            SetHome(left, 1f);   // kẻ xong 2 bé đã đổi bên
            SetHome(right, -1f);
            yield return BothTo(_home[0], _home[1], 1.3f, 4f);
            Mine.Face = Theirs.Face = b.Center;
        }

        private void SetHome(int who, float side) => _home[who] = Board.Center + new Vector2(side * (Board.Half + this[who].Reach * 0.9f + 0.2f), 0f);

        private IEnumerator BothTo(Vector2 a, Vector2 b, float pace, float limit)
        {
            for (int i = 0; i < 2; i++)
            {
                this[i].Pose = MeetPose.Stand;
                Walk(i, i == 0 ? a : b, pace);
            }
            for (float t = 0f; t < limit && !_cut && (Mine.Moving || Theirs.Moving); t += _dt)
            {
                for (int i = 0; i < 2; i++)
                    if (Vector2.Distance(this[i].Pos, this[i].Goal) < 0.07f) this[i].Moving = false;
                yield return null;
            }
            Mine.Moving = Theirs.Moving = false;
        }

        private void Walk(int who, Vector2 to, float pace)
        {
            MeetPet p = this[who];
            p.Goal = to;
            p.Speed = p.Walk * pace;
            p.Moving = Vector2.Distance(p.Pos, to) > 0.05f;
            if (p.Moving) p.Face = to;
        }

        /// <summary>2 bé cùng lúc đi dọc 2 đường song song, chân trước kéo tới đâu nét hiện tới đó.</summary>
        private IEnumerator TwoLines(int a, int la, int b, int lb)
        {
            if (_cut) yield break;
            int[] who = { a, b }, line = { la, lb };
            var from = new Vector2[2];
            var to = new Vector2[2];
            var step = new int[2];   // 0 đang ra đầu đường, 1 đang kẻ, 2 xong
            var tick = new float[2];
            for (int i = 0; i < 2; i++)
            {
                Board.LineEnds(line[i], out from[i], out to[i]);
                Vector2 paw = Dir(to[i] - from[i]) * this[who[i]].Reach * 0.5f;
                from[i] -= paw;
                to[i] -= paw;
                Walk(who[i], from[i], 1.5f);
            }
            for (float t = 0f; t < 9f && !_cut && (step[0] < 2 || step[1] < 2); t += _dt)
            {
                for (int i = 0; i < 2; i++)
                {
                    MeetPet p = this[who[i]];
                    if (step[i] == 0 && (Vector2.Distance(p.Pos, from[i]) < 0.1f || t > 3.5f))
                    {
                        step[i] = 1;
                        Walk(who[i], to[i], 1.25f);
                    }
                    else if (step[i] == 1)
                    {
                        Vector2 d = to[i] - from[i];
                        float len = d.Length(), at = Vector2.Dot(p.Pos - from[i], d / len) / len;
                        Board.Lines[line[i]] = Math.Max(Board.Lines[line[i]], Math.Max(0f, Math.Min(1f, at * 1.03f)));
                        Board.Touch();
                        if ((tick[i] -= _dt) <= 0f)
                        {
                            Cue(who[i], MeetCue.Scratch, (int)(t * 3f) & 1);
                            tick[i] = 0.4f;
                        }
                        if (Board.Lines[line[i]] < 0.96f && p.Moving) continue;
                        Board.Lines[line[i]] = 1f;
                        p.Moving = false;
                        step[i] = 2;
                    }
                }
                yield return null;
            }
            if (_cut) yield break;
            Board.Lines[la] = Board.Lines[lb] = 1f;
            Board.Touch();
        }

        /// <summary>Chơi ván nữa: lùa đất lấp các dấu cũ, giữ 4 đường kẻ.</summary>
        private IEnumerator WipeBoard()
        {
            MeetBoard b = Board;
            Say = "Hai bé lùa đất xóa dấu cũ, chơi ván mới.";
            Cue(0, MeetCue.Dig);
            Cue(1, MeetCue.Dig);
            for (float t = 0f; t < 1f && !_cut; t += _dt)
            {
                b.Ink = Math.Max(0f, 1f - t / 0.9f);
                b.Touch();
                yield return null;
            }
            if (_cut) yield break;
            Array.Clear(b.Marks, 0, b.Marks.Length);
            Array.Clear(b.Drawn, 0, b.Drawn.Length);
            b.Strike = -1;
            b.StrikeAt = 0f;
            b.Ink = 1f;
            b.Touch();
        }

        // ------------------------------------------------------------------ 1 nước

        private BoardGame _game;
        private int _mover;

        private IEnumerator Turn(int who)
        {
            BoardGame g = _game;
            int told = Shared ? Told(ref g, ref who) : -1;
            _game = g;
            _mover = who;
            MeetPet p = this[who], other = this[1 - who];
            BoardMind m = Mind(who);
            other.Pose = MeetPose.Stand;
            int me = who + 1, near = _home[who].X < Board.Center.X ? 0 : 2;
            BoardThought t = BoardRules.Think(m, g.Cells, me, near, Shared ? 0f : Tired, Shared ? new SeededRandom(_boardSeed, (ulong)(_round * 16 + g.Moves)) : _rng);
            var idea = new MeetIdea { Who = who, Cells = (int[])g.Cells.Clone(), Dream = t.Dreamy ? DreamOf(_m[who]) : ThoughtPic.None };
            Idea = idea;
            Say = t.Dreamy ? _name[who] + " đang nghĩ đâu đâu..." : _name[who] + (m.Wit > 0.6f ? " nhìn kỹ cả bàn..." : " nhìn bàn cờ...");

            // nhờ bộ não AI chọn giữa mấy ô bé thấy hay như nhau: bé ngồi nghĩ như thường, trả lời kịp thì theo
            int cell = t.Cell;
            BoardWhy why = t.Why;
            bool waiting = false;
            bool mine = !Shared || _decides(who);   // máy mình quyết nước này
            if (who == Own && mine && told < 0 && AskMind != null && t.Options.Count >= 2)
            {
                var labels = new List<string>();
                foreach (BoardOption o in t.Options) labels.Add(BoardRules.Label(o));
                waiting = true;
                if (!AskMind(labels, BoardRules.Facts(g.Cells, me, _name[1]), (pick, words) =>
                    {
                        if (!waiting) return;   // trả lời muộn: bé đã tự quyết
                        waiting = false;
                        idea.Busy = false;
                        idea.Version++;
                        if (pick < 0 || pick >= t.Options.Count) return;
                        cell = t.Options[pick].Cell;
                        why = t.Options[pick].Why;
                        idea.Words = words;
                        idea.Version++;
                    })) waiting = false;
                idea.Busy = waiting;
            }
            float each = t.Seconds / t.Looked.Count;
            for (int i = 0; i < t.Looked.Count && !_cut; i++)
            {
                if (!t.Dreamy) idea.Looking = t.Looked[i];
                idea.Looked.Add(t.Looked[i]);
                idea.Version++;
                p.Face = t.Dreamy ? p.Pos + (p.Pos - Board.Center) + new Vector2(0f, 1.2f) : Board.CellAt(t.Looked[i]);   // lơ đãng: nhìn đi chỗ khác
                yield return Wait(each);
            }
            bool bored = false;
            for (float wait = 0f; waiting && wait < AskSeconds && !_cut; wait += _dt)
            {
                int k = (int)(wait * 1.2f) % t.Options.Count;
                if (idea.Looking != t.Options[k].Cell)
                {
                    idea.Looking = t.Options[k].Cell;
                    p.Face = Board.CellAt(idea.Looking);
                    idea.Version++;
                }
                if (!bored && wait > 2.5f)   // bé kia chờ lâu: hiếu động thì nhấp nhổm, không thì ngáp
                {
                    bored = true;
                    Cue(1 - who, _m[1 - who].Energy > 0.55f ? MeetCue.Hop : MeetCue.Yawn);
                }
                yield return null;
            }
            waiting = false;
            if (_cut) yield break;
            if (Shared && mine && told < 0)
            {
                _cells.Add(cell);
                _decided?.Invoke(BoardMoves.Write(_round, _start, _cells));
                _cells.RemoveAt(_cells.Count - 1);
            }
            else if (Shared)
            {
                for (float wait = 0f; told < 0 && wait < HearSeconds && !_cut; wait += _dt)
                {
                    int w = who;
                    told = Told(ref g, ref w);
                    if (told >= 0 && (w != who || g != _game))   // ván bên kia đã đi xa hơn: diễn lại lượt này theo ván đó
                    {
                        _game = g;
                        _mover = 1 - w;
                        yield break;
                    }
                    if (told < 0) yield return null;
                }
                if (_cut) yield break;
                if (told >= 0 && told != cell)
                {
                    cell = told;
                    why = BoardRules.WhyOf(g.Cells, me, cell);
                }
            }
            idea.Busy = false;
            idea.Chosen = true;
            idea.Looking = cell;
            idea.Why = why;
            idea.Version++;

            bool missWin = false, missBlock = false;
            int w0 = g.MissedWin[who], b0 = g.MissedBlock[who];
            g.Place(who, cell);
            _cells.Add(cell);
            missWin = g.MissedWin[who] > w0;
            missBlock = g.MissedBlock[who] > b0;
            Say = MoveLine(who, why, t.Dreamy, missWin, missBlock, m);
            if (idea.Words != null) yield return Wait(1.1f);   // cho kịp đọc câu bé nghĩ

            // đi tới ô, vạch dấu, rồi quay về chỗ
            Vector2 at = Board.CellAt(cell), back = Dir(_home[who] - at);
            Walk(who, at + back * p.Reach * 0.72f, 1.6f);
            for (float s = 0f; s < 3.5f && !_cut && Vector2.Distance(p.Pos, p.Goal) > 0.07f; s += _dt) yield return null;
            p.Moving = false;
            p.Face = at;
            yield return Wait(0.12f);
            if (_cut) yield break;
            Board.Marks[cell] = me;
            float draw = me == 1 ? 0.62f : 0.75f;
            bool second = false;
            Cue(who, MeetCue.Scratch, 0);
            for (float s = 0f; s < draw && !_cut; s += _dt)
            {
                Board.Drawn[cell] = s / draw;
                Board.Touch();
                if (!second && s >= draw * 0.5f)
                {
                    second = true;
                    Cue(who, MeetCue.Scratch, 1);
                }
                yield return null;
            }
            Board.Drawn[cell] = 1f;
            Board.Touch();
            if (_cut) yield break;
            if (g.Over) yield break;
            if (missBlock || missWin) Cue(1 - who, missBlock ? MeetCue.Wiggle : MeetCue.Sniff);   // bé kia thấy được cơ hội
            Walk(who, _home[who], 1.5f);
            p.Face = _home[who];
            for (float s = 0f; s < 2.5f && !_cut && Vector2.Distance(p.Pos, _home[who]) > 0.3f; s += _dt) yield return null;   // gần về tới chỗ là bé kia bắt đầu nghĩ
            Say = _name[1 - who] + " tới lượt.";
            p.Face = Board.Center;   // đi nốt mấy bước cuối, quay lại nhìn bàn cờ
        }

        private static ThoughtPic DreamOf(Manner m) =>
            m.Energy > 0.62f ? ThoughtPic.Ball : m.Lazy > 0.6f ? ThoughtPic.Sleep : m.Groomer > 0.62f ? ThoughtPic.Groom : m.Curious > 0.6f ? ThoughtPic.Feather : ThoughtPic.Food;

        private string MoveLine(int who, BoardWhy why, bool dreamy, bool missWin, bool missBlock, BoardMind m)
        {
            string me = _name[who], foe = _name[1 - who];
            if (missWin) return me + " sắp thắng mà không nhìn ra, vạch chỗ khác mất rồi!";
            if (missBlock) return me + (dreamy ? " mải nghĩ đâu đâu, quên chặn " + foe + "!" : " quên chặn, " + foe + " mừng thầm!");
            bool learned = m.Fresh >= 0 && (why == BoardWhy.Block && m.Fresh == (int)BoardSkill.Block || why == BoardWhy.Finish && m.Fresh == (int)BoardSkill.Finish ||
                                            why == BoardWhy.Trap && m.Fresh == (int)BoardSkill.Trap || why == BoardWhy.Foresee && m.Fresh == (int)BoardSkill.Foresee);
            if (learned)
            {
                m.Fresh = -1;
                if (who == Own) LessonUsed?.Invoke();
                return why == BoardWhy.Block ? me + " nhớ ván trước quên chặn, lần này chạy tới chặn ngay!"
                     : why == BoardWhy.Finish ? me + " nhớ ván trước bỏ lỡ, lần này nhìn ra liền!"
                     : why == BoardWhy.Trap ? me + " bắt chước chiêu bẫy hai hướng vừa học được!"
                     : me + " nhớ cái bẫy ván trước, né ngay!";
            }
            switch (why)
            {
                case BoardWhy.Finish: return me + " nhìn ra nước thắng, chạy tới liền!";
                case BoardWhy.Block: return me + " thấy " + foe + " sắp thắng, chạy tới chặn!";
                case BoardWhy.Trap: return me + " giăng bẫy hai hướng, " + foe + " chặn sao kịp!";
                case BoardWhy.Foresee: return me + " nghĩ trước mấy nước, né cái bẫy của " + foe + ".";
                case BoardWhy.Plan: return me + " tính trước mấy nước, dồn " + foe + " vào thế bí.";
                case BoardWhy.Line: return me + " vạch nối tiếp nét của mình.";
                case BoardWhy.Center: return me + " chiếm ngay ô giữa.";
                case BoardWhy.Corner: return me + " chọn một góc.";
                case BoardWhy.Near: return me + " vạch luôn ô gần nhất cho khỏe.";
                case BoardWhy.Fav: return me + " vạch vào ô mình thích.";
                default: return dreamy ? me + " mải nghĩ đâu đâu, vạch đại một ô." : me + " thấy ô này hay hay, vạch thử.";
            }
        }

        // ------------------------------------------------------------------ hết ván

        private IEnumerator EndRound(BoardGame g)
        {
            BoardRules.Learn(Mind(0), g, 0);
            BoardRules.Learn(Mind(1), g, 1);
            if (g.Winner < 0)
            {
                _draws++;
                BoardPlayed?.Invoke(g);
                Say = Mind(0).Wit > 0.6f && Mind(1).Wit > 0.6f ? "Hòa! Bé nào cũng khôn, không ai chịu hở." : "Hòa rồi! Hai bé nhìn nhau.";
                yield return BothTo(_home[0], _home[1], 1.3f, 3f);
                LookAtEachOther();
                yield return Wait(0.5f);
                Cue(0, MeetCue.Hop);
                yield return Wait(0.25f);
                Cue(1, MeetCue.Hop);
                yield return Wait(1f);
                yield break;
            }
            int win = g.Winner, lost = 1 - win;
            _wins[win]++;
            BoardPlayed?.Invoke(g);
            MeetPet w = this[win];
            MeetBoard b = Board;
            Say = _name[win] + " đủ ba nét thẳng hàng!";
            // gạch hàng thắng: bé thắng chạy dọc theo, từ đầu gần mình tới đầu kia
            b.Strike = g.Line;
            int[] l = TicTacToe.Lines[g.Line];
            b.StrikeBack = Vector2.Distance(w.Pos, b.CellAt(l[2])) < Vector2.Distance(w.Pos, b.CellAt(l[0]));
            b.StrikeEnds(out Vector2 from, out Vector2 to);
            Vector2 paw = Dir(to - from) * w.Reach * 0.5f;
            Walk(win, from - paw, 1.7f);
            for (float s = 0f; s < 2.5f && !_cut && Vector2.Distance(w.Pos, w.Goal) > 0.12f; s += _dt) yield return null;
            Walk(win, to - paw, 1f);
            w.Speed = Math.Max(w.Walk * 1.8f, w.Run * 0.7f);
            float len = (to - from).Length();
            for (float s = 0f, tick = 0f; s < 3f && !_cut && b.StrikeAt < 0.97f; s += _dt)
            {
                b.StrikeAt = Math.Max(b.StrikeAt, Math.Min(1f, Vector2.Dot(w.Pos + paw - from, Dir(to - from)) / len));
                b.Touch();
                if ((tick -= _dt) <= 0f)
                {
                    Cue(win, MeetCue.Scratch, (int)(s * 5f) & 1);
                    tick = 0.25f;
                }
                yield return null;
            }
            b.StrikeAt = 1f;
            b.Touch();
            w.Moving = false;
            if (_cut) yield break;
            LookAtEachOther();
            Say = _name[win] + " thắng! " + _name[0] + " " + _wins[0] + ", " + _name[1] + " " + _wins[1] + ".";
            Cue(win, MeetCue.Tag);
            yield return Wait(1.1f);
            if (_cut) yield break;
            yield return Boast(win);
            if (_cut) yield break;
            yield return Sulk(lost);
        }
    }
}
