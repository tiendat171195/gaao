using System;
using System.Collections.Generic;
using System.Numerics;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden
{
    // Khám phá (23/12, Dat: "thú vị hơn, mang tính khám phá chữa lành"): đi ngang lối cỏ rạp, bé dừng lại đánh hơi, ngoái nhìn bạn.
    // Bạn chạm thì cùng bé rẽ vào chốn nhỏ (Sniff → TrailIn → AtNook → TrailOut), không chạm thì bé đi tiếp. Không điểm, không đếm giờ, bỏ lỡ thì hôm khác vẫn còn.
    public sealed partial class WalkRunner
    {
        /// <summary>Đã ghé chốn nhỏ này mấy lần ở các chuyến trước (sổ đi dạo). null = bé không tự rủ (bạn vẫn chạm lối vào được).</summary>
        public Func<int, int> NookVisits;

        /// <summary>Bạn không trả lời lúc bé rủ: khả năng bé tò mò tự rẽ vào luôn (0..1; tính nết). null = 0.</summary>
        public Func<WalkNook, float> Eager;

        /// <summary>Chốn nhỏ bé đang rủ / đang vào / đang ngồi / đang ra (null = không).</summary>
        public WalkNook Nook { get; private set; }

        /// <summary>Chốn nhỏ đã vào trong chuyến, theo thứ tự (Id).</summary>
        public readonly List<int> Nooks = new List<int>();

        /// <summary>Số lần bé đã dừng lại rủ trong chuyến.</summary>
        public int Calls { get; private set; }

        /// <summary>Việc ở chốn nhỏ còn dở (xích đu còn đu, đèn đang thắp): bé chưa đứng dậy. Màn chơi đặt mỗi khung hình.</summary>
        public bool NookBusy { get; set; }

        /// <summary>Đang rẽ vào / ngồi ở / đi ra khỏi chốn nhỏ (camera, HUD, ngã rẽ tạm ẩn).</summary>
        public bool InNook => Phase == WalkPhase.TrailIn || Phase == WalkPhase.AtNook || Phase == WalkPhase.TrailOut;

        private float _trailS, _sinceNook = 999f, _nookSpent;
        private Vector2 _trailFrom;

        private int VisitsOf(int id) => (NookVisits != null ? Math.Max(0, NookVisits(id)) : 0) + (Nooks.Contains(id) ? 1 : 0);

        /// <summary>Chốn nhỏ gần bé (dọc đoạn đường, trong NookRange) mà đã biết hoặc đang được rủ: màn chơi hiện dấu ở lối vào. null = không có.</summary>
        public WalkNook NearNook
        {
            get
            {
                if (Phase == WalkPhase.Sniff) return Nook;
                if (Phase != WalkPhase.Walking && Phase != WalkPhase.Linger && Phase != WalkPhase.Return) return null;
                foreach (WalkNook k in Map.Nooks)
                    if (k.Edge == Edge && Math.Abs(k.S - S) < Config.NookRange && !Nooks.Contains(k.Id) && VisitsOf(k.Id) > 0) return k;
                return null;
            }
        }

        // ------------------------------------------------------------------ người chơi

        /// <summary>Rẽ vào chốn nhỏ: trả lời lúc bé rủ, hoặc chạm lối vào khi đang đi ngang. false = xa quá / đang bận / vướng nước.</summary>
        public bool EnterNook(int id)
        {
            if (Held || id < 0 || id >= Map.Nooks.Count) return false;
            WalkNook k = Map.Nooks[id];
            if (Phase == WalkPhase.Sniff && Nook == k)
            {
                StartTrail(k, false);
                return true;
            }
            if (Phase != WalkPhase.Walking && Phase != WalkPhase.Linger && Phase != WalkPhase.Return && Phase != WalkPhase.Sniff) return false;
            if (k.Edge != Edge || Math.Abs(k.S - S) > Config.NookRange) return false;
            Vector2 mouth = PathPos(k.S, out _);
            if (Map.CrossesWater(Pos, mouth)) return false;
            if (Phase == WalkPhase.Linger) CurrentMoment = -1;
            CurrentSpot = null;
            Nook = k;
            BeginApproach(mouth, WalkLinger.Nook, 0f);
            return true;
        }

        /// <summary>Rời chốn nhỏ, đi ra đường mòn (nút "Đi tiếp", hoặc bé ngồi lâu mà bạn không làm gì nữa).</summary>
        public bool LeaveNook()
        {
            if (Phase != WalkPhase.AtNook) return false;
            Phase = WalkPhase.TrailOut;
            EmitNook(WalkEventKind.NookLeave);
            return true;
        }

        /// <summary>Bạn vừa chạm / vuốt ở chốn nhỏ: bé ngồi thêm.</summary>
        public void TouchNook()
        {
            if (Phase == WalkPhase.AtNook) _timer = 0f;
        }

        /// <summary>Lúc bé rủ mà bạn muốn đi tiếp (chạm chỗ khác trên đường).</summary>
        public void PassNook()
        {
            if (Phase != WalkPhase.Sniff) return;
            EmitNook(WalkEventKind.NookPass);
            Nook = null;
            _sinceNook = 0f;
            Phase = WalkPhase.Walking;
        }

        // ------------------------------------------------------------------ nhịp

        private void EmitNook(WalkEventKind kind, bool auto = false) => Events.Add(new WalkEvent { Kind = kind, Spot = -1, Fork = -1, Branch = -1, Auto = auto, Value = Nook.Id });

        /// <summary>Đi ngang lối rẽ: bé có dừng lại đánh hơi không.</summary>
        private bool CallNook(float prev)
        {
            if (NookVisits == null) return false;
            foreach (WalkNook k in Map.Nooks)
            {
                if (k.Edge != Edge || k.S <= prev || k.S > S || Nooks.Contains(k.Id) || !WantsNook(k)) continue;
                S = k.S;
                Pos = PathPos(S, out _);
                Speed = 0f;
                Nook = k;
                Calls++;
                _timer = 0f;
                Phase = WalkPhase.Sniff;
                LookAt = k.Point(2.5f, out _);
                Vector2 d = LookAt - Pos;
                if (d.LengthSquared() > 1e-4f) Facing = Vector2.Normalize(d);
                EmitNook(WalkEventKind.NookCall);
                return true;
            }
            return false;
        }

        private bool WantsNook(WalkNook k)
        {
            if (Calls >= Config.NookCalls || Nooks.Count >= Config.NookMax || _sinceNook < Config.NookGap) return false;
            if (VisitsOf(k.Id) == 0) return Nooks.Count == 0 || _rng.NextDouble() < Config.NookSecond;   // chỗ mới: chưa vào đâu trong chuyến thì chắc chắn rủ
            return Nooks.Count == 0 && !FreshAhead() && _rng.NextDouble() < Config.NookAgain;            // chỗ quen: chỉ khi phía trước không còn chỗ mới
        }

        /// <summary>Phía trước (mọi lối còn đi được) còn chốn nhỏ chưa biết không.</summary>
        public bool FreshAhead()
        {
            var open = new Queue<int>();
            var seen = new HashSet<int> { Edge };
            open.Enqueue(Edge);
            while (open.Count > 0)
            {
                int e = open.Dequeue();
                foreach (WalkNook k in Map.Nooks)
                    if (k.Edge == e && (e != Edge || k.S > S) && VisitsOf(k.Id) == 0) return true;
                int node = Map.Edges[e].To;
                if (node == Map.Gate) continue;
                foreach (WalkEdge n in Map.Edges)
                    if (n.From == node && seen.Add(n.Id)) open.Enqueue(n.Id);
            }
            return false;
        }

        /// <summary>Số chốn nhỏ chưa tìm ra trên lối bắt đầu bằng đoạn `edge` (tới ngã rẽ / cổng kế tiếp).</summary>
        public int FreshOn(int edge)
        {
            if (NookVisits == null) return 0;
            int n = 0, guard = 0;
            while (edge >= 0 && guard++ < 16)
            {
                foreach (WalkNook k in Map.Nooks)
                    if (k.Edge == edge && VisitsOf(k.Id) == 0) n++;
                int node = Map.Edges[edge].To;
                if (node == Map.Gate || Map.ForkAt(node) != null) break;
                edge = Map.NextEdge(node);
            }
            return n;
        }

        /// <summary>Còn bao xa tới lối vào 1 chốn nhỏ chưa biết mà bé sẽ dừng lại rủ (∞ = không có).</summary>
        private float FreshNookIn()
        {
            float near = float.MaxValue;
            if (NookVisits == null || Calls >= Config.NookCalls || Nooks.Count > 0 || _sinceNook < Config.NookGap - 8f) return near;
            foreach (WalkNook k in Map.Nooks)
                if (k.Edge == Edge && k.S > S && VisitsOf(k.Id) == 0) near = Math.Min(near, k.S - S);
            return near;
        }

        private void TickSniff(float dt)
        {
            Speed = _v = 0f;
            _timer += dt;
            if (_timer < Config.NookWait) return;
            float eager = Eager != null ? Clamp01(Eager(Nook)) : 0f;
            if (eager > 0f && _rng.NextDouble() < eager) StartTrail(Nook, true);
            else PassNook();
        }

        private void StartTrail(WalkNook k, bool auto)
        {
            Nook = k;
            S = k.S;
            CurrentSpot = null;
            _trailS = 0f;
            _trailFrom = Pos;
            Phase = WalkPhase.TrailIn;
            EmitNook(WalkEventKind.NookEnter, auto);
        }

        /// <summary>Vị trí trên lối cỏ: lượn nhẹ, 2 đầu khớp chỗ bé đang đứng trên đường mòn và chỗ ngồi.</summary>
        private Vector2 TrailPos(float s, Vector2 mouth, out Vector2 dir)
        {
            Vector2 p = Nook.Point(s, out dir);
            float ends = Smooth(0f, 1.6f, s) * Smooth(0f, 1.6f, Nook.Length - s);
            p += new Vector2(-dir.Y, dir.X) * (0.07f * (float)Math.Sin(s * 1.1f + _weavePhase) * ends);
            return Vector2.Lerp(mouth, p, Smooth(0f, 1.8f, s));
        }

        private void TickTrail(float dt, bool inward)
        {
            Vector2 mouth = inward ? _trailFrom : PathPos(Nook.S, out _), was = Pos;
            Nook.Point(_trailS, out Vector2 along);
            float v = Ease(Config.Speed * _speedJitter * (inward ? 0.82f : 0.95f) * SlopeFactor(Pos, inward ? along : -along), dt, inward ? Nook.Length - _trailS : float.MaxValue);
            _trailS = Clamp(_trailS + (inward ? v : -v) * dt, 0f, Nook.Length);
            Pos = TrailPos(_trailS, mouth, out Vector2 dir);
            Speed = v;
            Vector2 step = Pos - was;
            Facing = step.LengthSquared() > 1e-7f ? Vector2.Normalize(step) : inward ? dir : -dir;
            LookAt = inward ? Vector2.Lerp(Pos + Facing * 4f, Nook.Look, Smooth(Nook.Length - 4f, Nook.Length, _trailS)) : Pos + Facing * 4f;
            if (inward && _trailS >= Nook.Length) ArriveNook();
            else if (!inward && _trailS <= 0f) BackFromNook();
        }

        private void ArriveNook()
        {
            bool first = VisitsOf(Nook.Id) == 0;
            Phase = WalkPhase.AtNook;
            Speed = 0f;
            Pos = Nook.Stand;
            _timer = _nookSpent = 0f;
            NookBusy = false;
            if (!Nooks.Contains(Nook.Id)) Nooks.Add(Nook.Id);
            LookAt = Nook.Look;
            Vector2 d = Nook.Look - Pos;
            if (d.LengthSquared() > 1e-4f) Facing = Vector2.Normalize(d);
            EmitNook(WalkEventKind.NookArrive, first);
        }

        private void TickNook(float dt)
        {
            Speed = 0f;
            _timer += dt;
            _nookSpent += dt;
            // bạn thôi chạm một lúc thì bé đứng dậy; việc đang dở thì đợi, nhưng không đợi mãi (bạn để máy đó đi đâu)
            if (_nookSpent >= Config.NookLeast && (_timer >= Config.NookQuiet && !NookBusy || _timer >= Config.NookIdle)) LeaveNook();
        }

        private void BackFromNook()
        {
            EmitNook(WalkEventKind.NookBack);
            S = Nook.S;
            Pos = PathPos(S, out Vector2 dir);
            Facing = dir;
            LookAt = Pos + dir * 4f;
            Nook = null;
            _sinceNook = 0f;
            _sinceStop = 0f;
            Phase = WalkPhase.Walking;
        }
    }
}
