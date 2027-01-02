using System;
using System.Collections.Generic;
using System.Numerics;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Garden
{
    /// <summary>1 bé đang ở trong vườn lúc có khách.</summary>
    public sealed class CastPet
    {
        public int N;
        public string Name;
        public ParkBody Body;

        /// <summary>Bé chủ vườn.</summary>
        public bool Host;

        /// <summary>Bé này do nơi khác đi đứng (bé thật đang sống trong vườn nhà mình): lúc rảnh chỗ đứng chép từ ngoài vào, lúc chơi thì theo <see cref="ParkMeet"/>.</summary>
        public bool Led;
    }

    /// <summary>1 lượt 2 bé chơi với nhau, như máy chủ báo.</summary>
    public struct CastPlay
    {
        public int A, B, Act, Ground, Bond, Seed;
        public Vector2 From, With;

        /// <summary>Ván cờ đang dở tới đâu (BoardMoves), null = mới bắt đầu.</summary>
        public string Moves;
    }

    /// <summary>
    /// Các bé trong vườn lúc có khách (G116, C# thuần): thân từng bé, từng cặp đang chơi, bàn cờ trên đất. Ai tới, ai đi, ai chơi với ai do phiên vườn (ParkSession) báo vào;
    /// màn hình chỉ vẽ theo. Dùng chung cho máy khách và máy chủ nhà nên 2 bên thấy giống nhau.
    /// </summary>
    public sealed class YardCast
    {
        private readonly WalkGrid _grid;
        private readonly SortedDictionary<int, CastPet> _pets = new SortedDictionary<int, CastPet>();
        private readonly List<ParkMeet> _meets = new List<ParkMeet>();
        private readonly Dictionary<ParkMeet, CastPlay> _plays = new Dictionary<ParkMeet, CastPlay>();
        private MeetBoard _old;   // bàn cờ vừa tàn: cỏ mọc trùm lại dần

        public YardCast(WalkGrid grid)
        {
            _grid = grid ?? throw new ArgumentNullException(nameof(grid));
        }

        public IReadOnlyCollection<CastPet> Pets => _pets.Values;
        public IReadOnlyList<ParkMeet> Meets => _meets;
        public CastPet Find(int n) => _pets.TryGetValue(n, out CastPet p) ? p : null;
        public WalkGrid Grid => _grid;

        /// <summary>Bé này do máy mình điều khiển: nước cờ của bé do máy mình quyết.</summary>
        public Func<int, bool> Mine { get; set; }

        /// <summary>Máy mình vừa quyết 1 nước cờ (lượt chơi, cả ván từ đầu).</summary>
        public Action<CastPlay, string> Decided { get; set; }

        public event Action<ParkMeet, CastPlay> Began, Ended;

        /// <summary>Cử chỉ của bé số n.</summary>
        public event Action<int, MeetBeat> Beat;

        /// <summary>Bàn cờ đang có trên đất (null = không có). Mỗi lúc chỉ 1 trận nên chỉ có 1 bàn.</summary>
        public MeetBoard Board
        {
            get
            {
                foreach (ParkMeet m in _meets)
                    if (m.Date.Board != null) return m.Date.Board;
                return _old;
            }
        }

        /// <summary>Lượt chơi đang có bàn cờ.</summary>
        public ParkMeet BoardMeet => _meets.Find(m => m.Date.Board != null);

        public CastPet Add(int n, string name, Vector2 at, float walk, float run, PetWays ways, BoardMind mind, bool host)
        {
            Remove(n);
            var p = new CastPet { N = n, Name = name ?? "Bé", Host = host, Body = new ParkBody(at, walk, run, _grid) { Ways = ways, Mind = mind } };
            _pets[n] = p;
            return p;
        }

        public void Remove(int n)
        {
            if (!_pets.TryGetValue(n, out CastPet p)) return;
            p.Body.Meet?.End();
            Sweep();
            _pets.Remove(n);
        }

        public void Clear()
        {
            foreach (ParkMeet m in _meets.ToArray()) m.End();
            Sweep();
            _pets.Clear();
            _old = null;
        }

        /// <summary>2 bé bắt đầu chơi. false = thiếu 1 bé, hoặc lượt này đang diễn rồi.</summary>
        public bool Begin(CastPlay i)
        {
            CastPet a = Find(i.A), b = Find(i.B);
            if (a == null || b == null || a == b) return false;
            foreach (CastPlay p in _plays.Values)
                if (p.Seed == i.Seed && p.A == i.A) return false;
            a.Body.Meet?.End();
            b.Body.Meet?.End();
            Sweep();
            if (!a.Led && Vector2.Distance(a.Body.Pos, i.From) > 6f) a.Body.Snap(_grid.Stand(i.From));   // mạng trễ lâu: kéo về gần đúng chỗ
            if (!b.Led && Vector2.Distance(b.Body.Pos, i.With) > 6f) b.Body.Snap(_grid.Stand(i.With));
            _old = null;
            var m = new ParkMeet(a.Body, b.Body, a.Name, b.Name, (MeetAct)i.Act, i.Ground, i.Bond, i.Seed, MeetPlace.Yard);
            if (i.Act == YardPlan.Board)
            {
                m.Date.Share(who => Mine != null && Decides(i, who), moves => Decided?.Invoke(i, moves));
                if (i.Moves != null) m.Date.Hear(i.Moves);
            }
            _meets.Add(m);
            _plays[m] = i;
            Began?.Invoke(m, i);
            return true;
        }

        /// <summary>Nước của bé `who` do máy mình quyết: bé mình, hoặc bé máy điều khiển đang chơi với bé mình (không máy nào khác giữ bé đó).</summary>
        private bool Decides(CastPlay i, int who)
        {
            int n = who == 0 ? i.A : i.B, other = who == 0 ? i.B : i.A;
            return Mine(n) || (Auto != null && Auto(n) && (Mine(other) || Auto(other)));
        }

        /// <summary>Bé này không có người cầm máy (hàng xóm, bé chủ nhà lúc chủ vắng).</summary>
        public Func<int, bool> Auto { get; set; }

        public void End(int a, int b, int seed)
        {
            foreach (ParkMeet m in _meets)
                if (_plays[m].A == a && _plays[m].B == b && _plays[m].Seed == seed) m.End();
            Sweep();
        }

        public void Heard(int seed, string moves)
        {
            foreach (ParkMeet m in _meets)
                if (_plays[m].Seed == seed) m.Date.Hear(moves);
        }

        public bool TryPlay(ParkMeet m, out CastPlay play) => _plays.TryGetValue(m, out play);

        private void Sweep()
        {
            for (int i = _meets.Count - 1; i >= 0; i--)
            {
                ParkMeet m = _meets[i];
                if (!m.Over) continue;
                _meets.RemoveAt(i);
                CastPlay p = _plays[m];
                _plays.Remove(m);
                if (m.Date.Board != null) _old = m.Date.Board;
                Ended?.Invoke(m, p);
            }
        }

        public void Tick(float dt)
        {
            foreach (ParkMeet m in _meets)
            {
                m.Update(dt);
                CastPlay p = _plays[m];
                while (m.TryBeat(out MeetBeat b)) Beat?.Invoke(b.Who == 0 ? p.A : p.B, b);
            }
            Sweep();
            foreach (CastPet p in _pets.Values)
                if (p.Body.Meet == null && !p.Led) p.Body.Tick(dt, null);
            if (_old == null) return;
            _old.Clear -= dt * 0.6f;
            _old.Ink = Math.Min(_old.Ink, _old.Clear * 2f);
            _old.Touch();
            if (_old.Clear <= 0f) _old = null;
        }
    }
}
