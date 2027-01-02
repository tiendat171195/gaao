using System;
using System.Collections.Generic;
using System.Numerics;
using PawAI.Pet;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden
{
    /// <summary>Nhịp của 1 chuyến (chỉnh ở đây): bé tự đi chậm rãi, dừng 6–8 lần, ngã rẽ chờ người chơi một chút rồi tự chọn.</summary>
    public sealed class WalkRunnerConfig
    {
        public int Seed = 1;

        /// <summary>Tốc độ đi thường (m/s). Màn chơi đặt theo tuổi (WalkPace.Speed); nhanh chậm từng lúc do bé chọn (WalkRunner.Pace).</summary>
        public float Speed = 1.25f;

        /// <summary>Bé tự dừng ngắm khoảng từng này lần mỗi chuyến (cả lần người chơi chạm).</summary>
        public int StopsMin = 6, StopsMax = 8;

        /// <summary>Bé tự dừng ở góc nhỏ (giây).</summary>
        public float PauseMin = 6f, PauseMax = 12f;

        /// <summary>Người chơi chạm 1 góc nhỏ: bé chạy tới xem lâu hơn chút.</summary>
        public float InspectMin = 9f, InspectMax = 14f;

        /// <summary>Chạm 1 góc nhỏ cách bé tối đa từng này mét (thẳng).</summary>
        public float InspectRange = 26f;

        /// <summary>Ngã rẽ: bé đứng nhìn 2 lối chờ người chơi chừng này giây rồi tự chọn.</summary>
        public float ForkWait = 7f;

        /// <summary>Báo "sắp tới ngã rẽ" (hiện mũi tên) khi còn từng này mét.</summary>
        public float ForkNotice = 22f;

        /// <summary>Chạm đúp ra cỏ: bé rẽ ra tối đa từng này mét tính từ đường mòn, ngó nghiêng rồi quay lại.</summary>
        public float DetourMax = 14f;
        public float DetourLinger = 5f;

        /// <summary>Ngồi nghỉ ở ghế tối đa (giây), rồi bé tự đứng dậy đi tiếp.</summary>
        public float RestMax = 90f;

        /// <summary>Nút "Ngồi nghỉ" hiện khi ghế cách bé (dọc đường) trong từng này mét.</summary>
        public float RestRange = 9f;

        /// <summary>Đi lâu quá thì bé ngáp (gợi ý về nhà, không ép).</summary>
        public float TiredAt = 600f;

        /// <summary>Khoảnh khắc có kỷ vật: khả năng bé ngậm về (chuyến chưa có kỷ vật). Khoảnh khắc hiếm luôn có.</summary>
        public float KeepChance = 0.45f;

        /// <summary>Chốn nhỏ (23/12): mỗi chuyến bé dừng lại rủ tối đa từng này lần, vào nhiều nhất từng này chỗ.</summary>
        public int NookCalls = 3, NookMax = 2;

        /// <summary>Bé đứng đánh hơi, ngoái nhìn chờ bạn (giây); 2 lần rủ cách nhau ít nhất (giây).</summary>
        public float NookWait = 8f, NookGap = 35f;

        /// <summary>Khả năng rủ vào chỗ mới thứ 2 trong chuyến / rủ quay lại chỗ quen khi không còn chỗ mới.</summary>
        public float NookSecond = 0.75f, NookAgain = 0.45f;

        /// <summary>Chạm lối vào khi bé cách lối đó (dọc đường) trong từng này mét.</summary>
        public float NookRange = 12f;

        /// <summary>Ở chốn nhỏ: ở lại ít nhất / thôi chạm bấy lâu thì đi tiếp / việc còn dở cũng chỉ đợi tới chừng này (giây).</summary>
        public float NookLeast = 14f, NookQuiet = 24f, NookIdle = 75f;

        /// <summary>1 lần ghé chốn nhỏ thay cho từng này lần dừng ngắm dọc đường (chuyến vẫn 4–8 phút).</summary>
        public int NookStops = 3;
    }

    public enum WalkPhase
    {
        /// <summary>Đi trên đường mòn.</summary>
        Walking,
        /// <summary>Rời đường đi tới 1 chỗ (góc nhỏ / chỗ người chơi chạm / ghế).</summary>
        Approach,
        /// <summary>Đứng ngắm (góc nhỏ, chỗ chạm đúp).</summary>
        Linger,
        /// <summary>Quay lại đường mòn.</summary>
        Return,
        /// <summary>Đứng ở ngã rẽ nhìn 2 lối.</summary>
        AtFork,
        /// <summary>Ngồi nghỉ ở ghế.</summary>
        Resting,
        /// <summary>Về tới cổng vườn / người chơi bấm Về nhà.</summary>
        Home,
        /// <summary>Đứng ở lối rẽ vào chốn nhỏ, đánh hơi, ngoái nhìn bạn.</summary>
        Sniff,
        /// <summary>Đi theo lối cỏ rạp vào chốn nhỏ.</summary>
        TrailIn,
        /// <summary>Ngồi ở chốn nhỏ.</summary>
        AtNook,
        /// <summary>Đi ra lại đường mòn.</summary>
        TrailOut,
    }

    /// <summary>Đang ngắm vì sao (màn chơi chọn động tác, camera).</summary>
    public enum WalkLinger { Spot, Inspect, Detour, Rest, Nook }

    public enum WalkEventKind
    {
        /// <summary>Bé tự dừng ở 1 góc nhỏ (Spot).</summary>
        Stop,
        /// <summary>Người chơi chạm góc nhỏ, bé chạy tới (Spot).</summary>
        Inspect,
        /// <summary>Bé tới nơi, bắt đầu ngắm (Spot, -1 khi là chỗ chạm đúp).</summary>
        Arrive,
        /// <summary>Bé ngắm xong, quay lại đường.</summary>
        Leave,
        /// <summary>Sắp tới ngã rẽ (Fork): hiện 2 mũi tên.</summary>
        NearFork,
        /// <summary>Tới ngã rẽ mà chưa ai chọn: bé đứng nhìn 2 lối (Fork).</summary>
        ForkWait,
        /// <summary>Đã chọn lối (Fork, Branch = vị trí trong fork.Edges, Auto = bé tự chọn).</summary>
        ForkChosen,
        /// <summary>Bé rẽ ra cỏ theo chỗ chạm đúp.</summary>
        Detour,
        RestStart,
        RestEnd,
        /// <summary>Bước lên cầu / đá bước qua suối.</summary>
        EnterCrossing,
        /// <summary>Đi lâu, bé ngáp (gợi ý về nhà).</summary>
        Tired,
        Home,
        /// <summary>Người chơi giữ tay xoa bé / thả tay.</summary>
        PetStart,
        PetEnd,
        /// <summary>Gặp 1 khoảnh khắc ở góc nhỏ (Spot, Value = WalkMoment). Bé nán lại lâu hơn.</summary>
        Moment,
        /// <summary>Bé nhặt kỷ vật (Spot, Value = WalkKeepsake).</summary>
        Keepsake,
        /// <summary>Bé đổi nhịp đi (Value = WalkGait, Branch = WalkWhy): xem <see cref="WalkRunner.Mood"/>.</summary>
        Pace,
        /// <summary>Bé dừng lại đánh hơi, rủ vào chốn nhỏ (Value = Id chốn nhỏ, như mọi sự kiện Nook…).</summary>
        NookCall,
        /// <summary>Bạn không theo, bé đi tiếp.</summary>
        NookPass,
        /// <summary>Rẽ vào lối cỏ (Auto = bé tò mò tự rẽ).</summary>
        NookEnter,
        /// <summary>Tới chốn nhỏ (Auto = lần đầu tiên tìm ra).</summary>
        NookArrive,
        /// <summary>Đứng dậy đi ra.</summary>
        NookLeave,
        /// <summary>Đã ra lại đường mòn.</summary>
        NookBack,
    }

    public struct WalkEvent
    {
        public WalkEventKind Kind;
        public int Spot, Fork, Branch;
        public bool Auto;

        /// <summary>Khoảnh khắc / kỷ vật của sự kiện Moment / Keepsake.</summary>
        public int Value;

        public override string ToString() => $"{Kind} spot={Spot} fork={Fork} branch={Branch} auto={Auto} value={Value}";
    }

    /// <summary>
    /// 1 chuyến đi dạo (C# thuần, chạy theo Tick, cùng seed thì y hệt): bé tự đi theo đường mòn, tự dừng ở các góc nhỏ (khoảng 6–8 lần),
    /// đứng ở ngã rẽ chờ người chơi chọn rồi tự chọn, người chơi chạm góc nhỏ thì bé chạy tới xem, chạm đúp ra cỏ thì bé rẽ ra ngó rồi
    /// quay lại, ngồi nghỉ ở ghế, giữ tay để xoa bé. Không có cách nào thua; Về nhà lúc nào cũng được.
    /// Màn chơi (Garden/View/Walk) đọc Pos/Facing/Phase để dựng bé + camera và lấy Events để phát động tác, âm thanh.
    /// </summary>
    public sealed partial class WalkRunner
    {
        public readonly WalkMap Map;
        public readonly WalkRunnerConfig Config;
        private readonly Random _rng;

        /// <summary>Bé chọn lối ở ngã rẽ (Brain, mốc 5). Trả vị trí trong fork.Edges; null / ngoài khoảng = ngẫu nhiên.</summary>
        public Func<WalkFork, int> DecideFork;

        /// <summary>Bé thích góc nhỏ này cỡ nào (1 = bình thường; tính nết + Brain). Nhân vào xác suất tự dừng.</summary>
        public Func<WalkSpot, float> Interest;

        /// <summary>Chỗ có vật cản (gốc cây, tảng đá) mà bé không đi xuyên qua khi rẽ ra cỏ.</summary>
        public Func<Vector2, bool> Blocked;

        /// <summary>Bé nán lại góc nhỏ này lâu gấp mấy lần (Brain: chỗ bé thích thì ngồi lâu hơn). null = 1.</summary>
        public Func<WalkSpot, float> LingerScale;

        /// <summary>Bé muốn đi nhanh chậm ra sao lúc này (Brain, WalkPace.Decide). null = đi đều.</summary>
        public Func<WalkAhead, PaceWish> Pace;

        /// <summary>Nhịp đang đi + vì sao.</summary>
        public PaceWish Mood { get; private set; } = new PaceWish { Gait = WalkGait.Walk };

        public WalkPhase Phase { get; private set; }
        public WalkLinger LingerKind { get; private set; }

        /// <summary>Đoạn đường đang đi + quãng đã đi trên đoạn (m).</summary>
        public int Edge { get; private set; }
        public float S { get; private set; }

        /// <summary>Vị trí (x, z) + hướng mặt bé + chỗ bé đang nhìn (để quay đầu).</summary>
        public Vector2 Pos { get; private set; }
        public Vector2 Facing { get; private set; } = new Vector2(0f, 1f);
        public Vector2 LookAt { get; private set; }

        /// <summary>Tốc độ lúc này (m/s, cho hoạt ảnh đi / đứng).</summary>
        public float Speed { get; private set; }

        public float Elapsed { get; private set; }
        public int Stops { get; private set; }
        public int TargetStops { get; }
        public bool Held { get; private set; }

        /// <summary>Đi lâu rồi, bé đã ngáp (Brain chọn lối ngắn hơn ở ngã rẽ).</summary>
        public bool IsTired => _tired;
        public bool Done => Phase == WalkPhase.Home;

        /// <summary>Bé đã ghé góc nhỏ nào (Id), theo thứ tự.</summary>
        public readonly List<int> Visited = new List<int>();

        /// <summary>Đoạn đường đã đi qua (Id), theo thứ tự.</summary>
        public readonly List<int> Route = new List<int>();

        /// <summary>Lối người chơi tự chọn / bé tự chọn ở mỗi ngã rẽ.</summary>
        public int PlayerChoices { get; private set; }
        public int AutoChoices { get; private set; }

        /// <summary>Sự kiện mới (màn chơi đọc rồi xoá).</summary>
        public readonly List<WalkEvent> Events = new List<WalkEvent>();

        /// <summary>Góc nhỏ đang ngắm (null khi không).</summary>
        public WalkSpot CurrentSpot { get; private set; }

        /// <summary>Ngã rẽ sắp tới chưa chọn lối (null khi không có) → màn chơi hiện 2 mũi tên.</summary>
        public WalkFork UpcomingFork { get; private set; }

        /// <summary>Lối đã chọn trước cho ngã rẽ sắp tới (-1 = chưa).</summary>
        public int PendingBranch { get; private set; } = -1;

        /// <summary>Kế hoạch khoảnh khắc (WalkMoments.Plan), đặt trước nhịp đầu. null = chuyến chỉ có góc nhỏ.</summary>
        public WalkMomentPlan Plan { get; set; }

        /// <summary>Khoảnh khắc đã gặp (theo thứ tự) / bạn thú đã gặp / kỷ vật bé ngậm (-1 = chưa có).</summary>
        public readonly List<int> Moments = new List<int>();
        public readonly List<int> Critters = new List<int>();

        /// <summary>Góc nhỏ có khoảnh khắc (cùng thứ tự với Moments) + góc nhỏ người chơi chạm cho bé ghé (Brain học chỗ thích).</summary>
        public readonly List<int> MomentSpots = new List<int>();
        public readonly List<int> Inspected = new List<int>();

        /// <summary>Lối đã đi ở từng ngã rẽ: fork * 2 + nhánh (Brain nhớ lối quen).</summary>
        public readonly List<int> ForkPicks = new List<int>();
        public int Keepsake { get; private set; } = -1;

        /// <summary>Khoảnh khắc đang diễn ra (lúc bé nán lại ở góc nhỏ), -1 = không có.</summary>
        public int CurrentMoment { get; private set; } = -1;

        private float _timer, _lingerFor, _weavePhase, _speedJitter = 1f, _jitterTimer;
        private float _returnS;
        private Vector2 _target;
        private readonly List<Vector2> _way = new List<Vector2>();   // các góc ghế phải vòng qua trước khi tới đích
        private int _noticedFork = -1;
        private bool _tired, _onCrossing;
        private float _sinceStop = 999f;
        private readonly Random _paceRng;
        private float _v, _paceLeft = 3.5f;   // ra khỏi cổng đi thường mấy bước đã
        private int _drawn = -1;              // góc nhỏ bé đang chạy tới: chắc chắn dừng

        public WalkRunner(WalkMap map, WalkRunnerConfig cfg = null)
        {
            Map = map ?? throw new ArgumentNullException(nameof(map));
            Config = cfg ?? new WalkRunnerConfig();
            _rng = new Random(Config.Seed);
            _paceRng = new Random(Config.Seed ^ 0x2B7E);
            TargetStops = _rng.Next(Config.StopsMin, Config.StopsMax + 1);
            _weavePhase = (float)_rng.NextDouble() * 6.28f;
            Edge = Map.NextEdgeFromGate();
            Route.Add(Edge);
            S = 0f;
            Pos = PathPos(S, out Vector2 dir);
            Facing = dir;
            LookAt = Pos + dir * 4f;
            Phase = WalkPhase.Walking;
        }

        private WalkEdge E => Map.Edges[Edge];

        // ------------------------------------------------------------------ đường mòn

        /// <summary>Điểm trên đường mòn ở quãng s của đoạn đang đi, lệch nhẹ sang 2 bên cho tự nhiên (thẳng tắp lúc qua suối).</summary>
        public Vector2 PathPos(float s, out Vector2 dir)
        {
            Vector2 p = E.Point(s, out dir);
            float weave = 0.22f * (float)Math.Sin(s * 0.09f + _weavePhase) + 0.1f * (float)Math.Sin(s * 0.23f + _weavePhase * 2.1f);
            weave *= CrossingCalm(p) * Smooth(0f, 3f, s) * Smooth(0f, 3f, E.Length - s);   // thẳng lại ở 2 đầu: sang đoạn kế không bị giật ngang
            Vector2 along = E.Point(Math.Min(E.Length, s + 0.7f), out _) - E.Point(Math.Max(0f, s - 0.7f), out _);   // hướng lấy trung bình: qua khúc gãy không bị giật
            along = along.LengthSquared() > 1e-6f ? Vector2.Normalize(along) : dir;
            return p + new Vector2(-along.Y, along.X) * weave;
        }

        private float CrossingCalm(Vector2 p)
        {
            float calm = 1f;
            foreach (WalkCrossing c in Map.Crossings)
                calm = Math.Min(calm, Smooth(0.8f, 3f, SegmentDistance(p, c.A, c.B, out _)));
            return calm;
        }

        /// <summary>Quãng đường còn lại tới cổng (theo lối dài nhất chưa chọn): thanh tiến trình nhẹ trên HUD.</summary>
        public float Remaining => Map.RemainingLength(Edge, S, true);

        /// <summary>Còn nán lại / ngồi nghỉ bao lâu nữa (giây). 0 khi không dừng.</summary>
        public float LingerLeft => Phase == WalkPhase.Linger || Phase == WalkPhase.Resting ? Math.Max(0f, _lingerFor - _timer) : 0f;

        /// <summary>Ghế gần bé (dọc đường, trong RestRange) để hiện nút Ngồi nghỉ; null khi không có.</summary>
        public WalkSpot NearRest
        {
            get
            {
                if (Phase != WalkPhase.Walking && Phase != WalkPhase.Linger) return null;
                foreach (WalkSpot p in Map.Spots)
                    if (p.Rest && p.Edge == Edge && Math.Abs(p.S - S) < Config.RestRange) return p;
                return null;
            }
        }

        // ------------------------------------------------------------------ người chơi

        /// <summary>Chạm 1 góc nhỏ: bé chạy tới xem (đang đi / đang ngắm chỗ khác). Trả false nếu xa quá / không đi tới được.</summary>
        public bool Inspect(int spotId)
        {
            if (spotId < 0 || spotId >= Map.Spots.Count || Held) return false;
            if (Phase != WalkPhase.Walking && Phase != WalkPhase.Linger && Phase != WalkPhase.Return && Phase != WalkPhase.Sniff) return false;
            WalkSpot spot = Map.Spots[spotId];
            if (spot.Edge != Edge || CurrentSpot == spot) return false;
            if (Vector2.Distance(Pos, spot.Stand) > Config.InspectRange) return false;
            if (Map.CrossesWater(Pos, spot.Stand)) return false;
            PassNook();   // đang rủ vào chốn nhỏ mà bạn chạm chỗ khác
            bool fresh = !Visited.Contains(spot.Id);
            if (fresh)
            {
                Visited.Add(spot.Id);
                Stops++;
            }
            CurrentSpot = spot;
            // quay lại đường ở chỗ xa hơn (không lùi lại đoạn đã đi)
            _returnS = Math.Max(S, spot.S);
            if (!Inspected.Contains(spot.Id)) Inspected.Add(spot.Id);
            BeginApproach(spot.Stand, WalkLinger.Inspect, Scaled(spot, Lerp(Config.InspectMin, Config.InspectMax, (float)_rng.NextDouble())));
            Emit(WalkEventKind.Inspect, spot.Id);
            return true;
        }

        /// <summary>Chạm đúp ra cỏ: bé rẽ ra ngó (tối đa DetourMax m tính từ đường, không lội nước, không xuyên vật cản) rồi quay lại.</summary>
        public bool GoTo(Vector2 where) => GoTo(where, false);

        /// <summary>Bạn ném que tới `where`: bé chạy vụt ra nhặt rồi quay lại đường. `Fetching` = đang chạy ra nhặt / mang về.</summary>
        public bool Fetch(Vector2 where) => GoTo(where, true);
        public bool Fetching { get; private set; }

        /// <summary>Chỗ bé đang đi tới (Approach).</summary>
        public Vector2 Target => _target;

        private const float FetchPace = 2.1f;   // gấp mấy lần đi thường

        private bool GoTo(Vector2 where, bool fetch)
        {
            if (Held || (Phase != WalkPhase.Walking && Phase != WalkPhase.Linger && Phase != WalkPhase.Return && Phase != WalkPhase.Sniff)) return false;
            Vector2 from = Pos, to = where;
            float len = Vector2.Distance(from, to);
            if (len < 1.2f) return false;
            Vector2 dir = (to - from) / len;
            Vector2 last = from;
            for (float d = 0.5f; d <= len + 0.01f; d += 0.5f)
            {
                Vector2 q = from + dir * Math.Min(d, len);
                if (PolylineDistance(E.Points, q, out _) > Config.DetourMax) break;   // tính từ đoạn đang đi: chạm liên tục cũng không trôi sang lối khác
                if (!Map.OnCrossing(q) && Map.Water(q.X, q.Y, out _)) break;
                if (Blocked != null && Blocked(q)) break;
                last = q;
            }
            // dừng trước chỗ vướng một chút
            if (Vector2.Distance(from, last) < 1.2f) return false;
            if (last != to) last -= dir * Math.Min(0.6f, Vector2.Distance(from, last) - 1f);
            PassNook();
            CurrentSpot = null;
            PolylineDistance(E.Points, last, out float s);
            _returnS = Math.Max(S, Math.Min(s, S + Config.DetourMax));
            BeginApproach(last, WalkLinger.Detour, fetch ? 1.3f : Config.DetourLinger + (float)_rng.NextDouble() * 2f);
            Fetching = fetch;
            if (!fetch) Emit(WalkEventKind.Detour);
            return true;
        }

        /// <summary>Chọn lối ở ngã rẽ (đang đứng ở ngã rẽ, hoặc chọn trước khi tới). branch = vị trí trong fork.Edges.</summary>
        public bool Choose(int branch)
        {
            WalkFork f = Phase == WalkPhase.AtFork ? Map.ForkAt(E.To) : UpcomingFork;
            if (f == null || branch < 0 || branch >= f.Edges.Length) return false;
            PlayerChoices++;
            if (Phase == WalkPhase.AtFork) TakeBranch(f, branch, false);
            else
            {
                PendingBranch = branch;
                UpcomingFork = null;
                Emit(WalkEventKind.ForkChosen, fork: f.Id, branch: branch);
            }
            return true;
        }

        /// <summary>Ngồi nghỉ ở ghế gần đó (bé đi tới ghế rồi ngồi, tối đa RestMax giây).</summary>
        public bool Rest()
        {
            WalkSpot bench = NearRest;
            if (bench == null || Held) return false;
            CurrentSpot = bench;
            if (!Visited.Contains(bench.Id))
            {
                Visited.Add(bench.Id);
                Stops++;
            }
            _returnS = Math.Max(S, bench.S);
            BeginApproach(bench.Stand, WalkLinger.Rest, Config.RestMax);
            return true;
        }

        /// <summary>Đứng dậy đi tiếp (đang ngồi nghỉ / đang ngắm).</summary>
        public void StandUp()
        {
            if (Phase == WalkPhase.Resting || Phase == WalkPhase.Linger) EndLinger();
            else LeaveNook();
        }

        /// <summary>Đang ngồi nghỉ mà bạn còn bận (vd đang trò chuyện với bé): ngồi thêm, chưa tự đứng dậy.</summary>
        public void Stay()
        {
            if (Phase == WalkPhase.Resting) _timer = Math.Min(_timer, Math.Max(0f, _lingerFor - 10f));
        }

        /// <summary>Đang tới ghế để ngồi nghỉ / đang ngồi nghỉ.</summary>
        public bool RestingOrGoing => Phase == WalkPhase.Resting || (Phase == WalkPhase.Approach && LingerKind == WalkLinger.Rest);

        /// <summary>Giữ tay xoa bé: bé đứng yên (mọi thứ chờ), thả tay thì đi tiếp.</summary>
        public void Hold(bool on)
        {
            if (on == Held || Done) return;
            Held = on;
            Emit(on ? WalkEventKind.PetStart : WalkEventKind.PetEnd);
        }

        /// <summary>Về nhà (lúc nào cũng được).</summary>
        public void GoHome()
        {
            if (Done) return;
            Held = false;
            Phase = WalkPhase.Home;
            Speed = 0f;
            Emit(WalkEventKind.Home);
        }

        // ------------------------------------------------------------------ nhịp

        public void Tick(float dt)
        {
            if (Done || dt <= 0f) return;
            dt = Math.Min(dt, 0.25f);
            Elapsed += dt;
            if (!_tired && Elapsed >= Config.TiredAt)
            {
                _tired = true;
                Emit(WalkEventKind.Tired);
            }
            if (Held)
            {
                Speed = _v = 0f;
                return;
            }
            _sinceStop += dt;
            _sinceNook += dt;
            _jitterTimer -= dt;
            if (_jitterTimer <= 0f)
            {
                _jitterTimer = 3f + (float)_rng.NextDouble() * 4f;
                _speedJitter = 0.92f + (float)_rng.NextDouble() * 0.16f;
            }
            switch (Phase)
            {
                case WalkPhase.Walking: TickWalk(dt); break;
                case WalkPhase.Approach: TickMove(dt, _target, 0.85f, ArriveAtTarget); break;
                case WalkPhase.Return: TickMove(dt, PathPos(_returnS, out _), 0.9f, BackOnPath); break;
                case WalkPhase.Linger:
                case WalkPhase.Resting:
                    Speed = 0f;
                    _v = 0f;
                    _timer += dt;
                    if (_timer >= _lingerFor) EndLinger();
                    break;
                case WalkPhase.AtFork:
                    Speed = _v = 0f;
                    _timer += dt;
                    WalkFork f = Map.ForkAt(E.To);
                    // nhìn qua lại 2 lối
                    int look = (int)(_timer / 1.8f) % f.Edges.Length;
                    LookAt = Map.Edges[f.Edges[look]].Point(Math.Min(8f, Map.Edges[f.Edges[look]].Length));
                    if (_timer >= Config.ForkWait) TakeBranch(f, AutoBranch(f), true);
                    break;
                case WalkPhase.Sniff: TickSniff(dt); break;
                case WalkPhase.TrailIn: TickTrail(dt, true); break;
                case WalkPhase.AtNook: TickNook(dt); break;
                case WalkPhase.TrailOut: TickTrail(dt, false); break;
            }
        }

        // ------------------------------------------------------------------ nhịp đi theo ý bé

        /// <summary>Phía trước có gì đáng để bé đi nhanh lên.</summary>
        public WalkAhead LookAhead()
        {
            var a = new WalkAhead { SpotIn = float.MaxValue, NookIn = float.MaxValue, Critter = -1, HomeIn = Remaining, Tired = _tired, Last = Mood.Gait };
            foreach (WalkSpot p in Map.Spots)
            {
                if (p.Edge != Edge || p.S <= S + 1.2f || p.S - S >= a.SpotIn || Visited.Contains(p.Id)) continue;
                a.Spot = p;
                a.SpotIn = p.S - S;
            }
            if (a.Spot != null)
            {
                int m = PeekMoment(a.Spot);
                a.Lively = m >= 0;
                if (m >= 0) a.Critter = WalkCatalog.Moment(m).Critter;
                a.WantsStop = a.Lively || (Stops + Nooks.Count * Config.NookStops < TargetStops && _sinceStop > 14f);
            }
            a.NookIn = FreshNookIn();
            return a;
        }

        private void TickPace(float dt)
        {
            if (Pace == null || (_paceLeft -= dt) > 0f) return;
            PaceWish w = Pace(LookAhead());
            Take(w, w.Gait != Mood.Gait || w.Why != Mood.Why);
        }

        private void Take(PaceWish w, bool tell)
        {
            Mood = w;
            _paceLeft = Math.Max(2f, w.Seconds);
            WalkAhead a = LookAhead();
            _drawn = WalkPace.Heads(w.Why) && w.Why != WalkWhy.Nook && a.Spot != null ? a.Spot.Id : -1;
            if (tell) Events.Add(new WalkEvent { Kind = WalkEventKind.Pace, Spot = _drawn, Fork = -1, Branch = (int)w.Why, Value = (int)w.Gait });
        }

        /// <summary>Bạn giục bé đi nhanh lên (nút trên màn). Trả nhịp bé chọn: còn sức thì chạy, mệt thì lắc đầu.</summary>
        public PaceWish Urge(PaceMood m, Func<TraitKind, float> trait)
        {
            PaceWish w = WalkPace.Urge(m, trait, _tired, _paceRng);
            if (Phase == WalkPhase.Resting || Phase == WalkPhase.Linger) StandUp();
            Take(w, true);
            return w;
        }

        /// <summary>Đuổi tới tốc độ muốn có, có đà; `left` = còn bao xa tới chỗ phải dừng.</summary>
        private float Ease(float goal, float dt, float left = float.MaxValue)
        {
            if (left < 50f) goal = Math.Min(goal, (float)Math.Sqrt(2f * WalkPace.SlowDown * Math.Max(0f, left)) + 0.35f);
            float step = (goal > _v ? WalkPace.SpeedUp : WalkPace.SlowDown) * dt;
            _v = Math.Abs(goal - _v) <= step ? goal : _v + Math.Sign(goal - _v) * step;
            return _v;
        }

        /// <summary>Nhanh gấp mấy lần đi thường; trên cầu, đá bước qua suối thì đi cẩn thận.</summary>
        private float GaitFactor()
        {
            float f = WalkPace.Factor(Mood.Gait);
            return f > 1f ? Lerp(1f, f, CrossingCalm(Pos)) : f;
        }

        private float SlopeFactor(Vector2 p, Vector2 dir)
        {
            Vector2 q = p + dir;
            float rise = Map.FootY(q.X, q.Y) - Map.FootY(p.X, p.Y);
            return rise > 0f ? 1f - 0.3f * Clamp01(rise / 0.3f) : 1f + 0.08f * Clamp01(-rise / 0.3f);
        }

        private void TickWalk(float dt)
        {
            Vector2 dir0;
            PathPos(S, out dir0);
            TickPace(dt);
            float v = Config.Speed * GaitFactor() * _speedJitter * SlopeFactor(Pos, dir0);
            // chậm lại khi tới gần ngã rẽ chưa chọn
            WalkFork ahead = Map.ForkAt(E.To);
            if (ahead != null && PendingBranch < 0) v = Math.Min(v, Lerp(0.6f * Config.Speed, Math.Max(v, Config.Speed), Smooth(0f, 8f, E.Length - S)));
            v = Ease(v, dt);
            Speed = v;
            float prev = S;
            S += v * dt;

            // sắp tới ngã rẽ
            if (ahead != null && PendingBranch < 0 && E.Length - S < Config.ForkNotice && _noticedFork != ahead.Id)
            {
                _noticedFork = ahead.Id;
                UpcomingFork = ahead;
                Emit(WalkEventKind.NearFork, fork: ahead.Id);
            }

            if (CallNook(prev)) return;

            // góc nhỏ phía trước: tự dừng?
            foreach (WalkSpot p in Map.Spots)
            {
                if (p.Edge != Edge || p.S <= prev + 1.2f || p.S > S + 1.2f || Visited.Contains(p.Id)) continue;
                if (WantsToStop(p))
                {
                    Visited.Add(p.Id);
                    Stops++;
                    CurrentSpot = p;
                    _returnS = Math.Max(S, p.S);
                    BeginApproach(p.Stand, WalkLinger.Spot, Scaled(p, Lerp(Config.PauseMin, Config.PauseMax, (float)_rng.NextDouble())));
                    Emit(WalkEventKind.Stop, p.Id);
                    return;
                }
            }

            if (S >= E.Length)
            {
                float over = S - E.Length;
                int node = E.To;
                if (node == Map.Gate)
                {
                    S = E.Length;
                    Pos = PathPos(S, out _);
                    GoHome();
                    return;
                }
                WalkFork f = Map.ForkAt(node);
                if (f != null)
                {
                    if (PendingBranch >= 0)
                    {
                        int b = PendingBranch;
                        TakeBranch(f, b, false, quiet: true);
                        S = Math.Min(over, E.Length);
                    }
                    else
                    {
                        S = E.Length;
                        Phase = WalkPhase.AtFork;
                        _timer = 0f;
                        UpcomingFork = f;
                        Speed = 0f;
                        Emit(WalkEventKind.ForkWait, fork: f.Id);
                    }
                }
                else
                {
                    int next = Map.NextEdge(node);
                    if (next < 0)
                    {
                        GoHome();
                        return;
                    }
                    Edge = next;
                    Route.Add(next);
                    S = Math.Min(over, E.Length);
                }
            }
            Pos = PathPos(S, out Vector2 dir);
            Facing = dir;
            LookAt = Pos + dir * 4f;
            bool crossing = Map.OnCrossing(Pos);
            if (crossing && !_onCrossing) Emit(WalkEventKind.EnterCrossing);
            _onCrossing = crossing;
        }

        private bool WantsToStop(WalkSpot p)
        {
            if (p.Id == _drawn) return true;
            if (p.Rest && Interest == null) return false;   // ghế: chờ người chơi bấm Ngồi nghỉ (Brain có thể cho bé tự ngồi)
            float ahead = Math.Max(1f, Map.SpotsAhead(Edge, p.S - 0.01f));
            float chance = Clamp((TargetStops - Stops - Nooks.Count * Config.NookStops) / ahead, 0.08f, 1f);
            if (_sinceStop < 12f) chance *= 0.45f;
            if (Interest != null) chance *= Math.Max(0f, Interest(p));
            if (p.Rest) chance *= 0.5f;
            if (!p.Rest && _sinceStop >= 8f && PlannedFits(p.Kind) >= 0) chance = Math.Max(chance, 0.9f);   // có khoảnh khắc chờ ở đây
            return _rng.NextDouble() < chance;
        }

        private float Scaled(WalkSpot p, float linger)
        {
            if (LingerScale == null || p == null) return linger;
            float k = LingerScale(p);
            return float.IsNaN(k) ? linger : linger * Clamp(k, 0.5f, 2f);
        }

        /// <summary>Khoảnh khắc trong kế hoạch còn chờ ở góc nhỏ kiểu này (-1 = không có): màn chơi nhờ bé nghĩ câu trước khi tới.</summary>
        public int PeekMoment(WalkSpot spot) => spot == null || spot.Rest ? -1 : PlannedFits(spot.Kind);

        /// <summary>Số chuyện hay đang chờ ở lối bắt đầu bằng đoạn `edge`: khoảnh khắc trong kế hoạch + chốn nhỏ chưa tìm ra (Brain chọn lối).</summary>
        public int PlannedOn(int edge) => PlannedDown(edge) + FreshOn(edge);

        private void BeginApproach(Vector2 target, WalkLinger kind, float linger)
        {
            _target = target;
            Fetching = false;
            LingerKind = kind;
            _lingerFor = linger;
            _drawn = -1;
            FindWay(target);
            if (kind == WalkLinger.Spot || kind == WalkLinger.Inspect || kind == WalkLinger.Detour) _paceLeft = Math.Min(_paceLeft, 1.5f);   // xem xong thì nghĩ lại nhịp mới
            Phase = WalkPhase.Approach;
        }

        /// <summary>Lối đi vòng quanh ghế gỗ khi đường thẳng tới đích cắt qua ghế.</summary>
        private void FindWay(Vector2 target)
        {
            _way.Clear();
            foreach (WalkSpot p in Map.Spots)
                if (p.Rest && Vector2.DistanceSquared(p.At, Pos) < 900f) _way.AddRange(WalkBench.Around(p, Pos, target));
        }

        private void TickMove(float dt, Vector2 target, float pace, Action arrived)
        {
            while (_way.Count > 0 && Vector2.DistanceSquared(Pos, _way[0]) < 0.0064f) _way.RemoveAt(0);
            bool turning = _way.Count > 0;   // còn góc ghế phải vòng qua
            if (turning)
            {
                target = _way[0];
                arrived = null;
            }
            Vector2 d = target - Pos;
            float dist = d.Length();
            float v = pace;
            if (Phase == WalkPhase.Approach) v = Math.Max(v, 0.9f * GaitFactor());   // đang chạy tới thì chạy luôn tới nơi
            if (LingerKind == WalkLinger.Inspect && Phase == WalkPhase.Approach) v = Math.Max(v, 1.35f);
            if (Fetching) v = Phase == WalkPhase.Approach ? FetchPace : 1.5f;
            Vector2 dir = dist > 1e-4f ? d / dist : Facing;
            float sp = Ease(Config.Speed * v * _speedJitter * SlopeFactor(Pos, dir), dt, Phase == WalkPhase.Approach && !turning ? dist : float.MaxValue);
            if (dist <= sp * dt || dist < 0.05f)   // bước bằng đúng tốc độ thật: không vọt qua đích rồi lắc qua lại
            {
                Pos = target;
                if (turning)
                {
                    _way.RemoveAt(0);
                    Speed = sp;
                    return;
                }
                Speed = Phase == WalkPhase.Return ? sp : 0f;   // về lại đường thì đi tiếp luôn, không khựng 1 khung hình
                arrived();
                return;
            }
            Speed = sp;
            Pos += dir * Speed * dt;
            Facing = dir;
            LookAt = Pos + dir * 4f;
        }

        private void ArriveAtTarget()
        {
            _timer = 0f;
            if (LingerKind == WalkLinger.Nook)
            {
                StartTrail(Nook, false);
                return;
            }
            if (LingerKind == WalkLinger.Rest)
            {
                Phase = WalkPhase.Resting;
                Emit(WalkEventKind.RestStart, CurrentSpot?.Id ?? -1);
            }
            else
            {
                Phase = WalkPhase.Linger;
                Emit(WalkEventKind.Arrive, CurrentSpot?.Id ?? -1);
            }
            if (CurrentSpot != null)
            {
                LookAt = CurrentSpot.Look;
                Vector2 f = CurrentSpot.Look - Pos;
                if (f.LengthSquared() > 0.01f) Facing = Vector2.Normalize(f);
            }
            else
            {
                // chỗ chạm đúp: ngó ra xa thêm chút
                LookAt = Pos + Facing * 5f;
            }
            if (CurrentSpot != null) TryMoment(CurrentSpot, LingerKind == WalkLinger.Inspect || LingerKind == WalkLinger.Rest);
        }

        // ------------------------------------------------------------------ khoảnh khắc

        /// <summary>Khoảnh khắc trong kế hoạch chưa gặp mà hợp góc nhỏ kiểu này (-1 = không có).</summary>
        private int PlannedFits(WalkSpotKind k)
        {
            if (Plan == null || Moments.Count >= WalkMoments.MaxPerTrip) return -1;
            foreach (int m in Plan.Planned)
                if (!Moments.Contains(m) && WalkMoments.Fits(WalkCatalog.Moment(m).Kind, k)) return m;
            return -1;
        }

        /// <summary>
        /// Tới góc nhỏ: gặp khoảnh khắc trong kế hoạch nếu hợp; người chơi chạm (hoặc ngồi nghỉ) thì có thể gặp thêm khoảnh khắc ngoài
        /// kế hoạch (hợp trời / giờ hôm nay) — chạm là có quà nhỏ.
        /// </summary>
        private void TryMoment(WalkSpot spot, bool extra)
        {
            int m = PlannedFits(spot.Kind);
            if (m < 0 && extra && Plan != null && Moments.Count < WalkMoments.MaxPerTrip)
            {
                var pool = new List<int>();
                foreach (int e in Plan.Eligible)
                    if (!Moments.Contains(e) && !WalkCatalog.Moment(e).Rare && WalkMoments.Fits(WalkCatalog.Moment(e).Kind, spot.Kind)) pool.Add(e);
                if (pool.Count > 0) m = pool[_rng.Next(pool.Count)];
            }
            if (m < 0) return;
            WalkMomentDef d = WalkCatalog.Moment(m);
            Moments.Add(m);
            MomentSpots.Add(spot.Id);
            CurrentMoment = m;
            if (d.Critter >= 0 && !Critters.Contains(d.Critter)) Critters.Add(d.Critter);
            if (Phase == WalkPhase.Linger) _lingerFor = Math.Max(_lingerFor, WalkMoments.Linger(m, _rng.NextDouble()));
            Events.Add(new WalkEvent { Kind = WalkEventKind.Moment, Spot = spot.Id, Fork = -1, Branch = -1, Value = m });
            if (Keepsake < 0 && d.Keepsakes.Length > 0 && (d.Rare || _rng.NextDouble() < Config.KeepChance))
            {
                Keepsake = (int)d.Keepsakes[_rng.Next(d.Keepsakes.Length)];
                Events.Add(new WalkEvent { Kind = WalkEventKind.Keepsake, Spot = spot.Id, Fork = -1, Branch = -1, Value = Keepsake });
            }
        }

        /// <summary>Số khoảnh khắc trong kế hoạch chưa gặp có góc nhỏ hợp ở lối này (tới ngã rẽ / cổng kế tiếp).</summary>
        private int PlannedDown(int edge)
        {
            if (Plan == null) return 0;
            int n = 0, guard = 0;
            var counted = new List<int>();
            while (edge >= 0 && guard++ < 16)
            {
                foreach (WalkSpot p in Map.Spots)
                {
                    if (p.Edge != edge) continue;
                    foreach (int m in Plan.Planned)
                        if (!Moments.Contains(m) && !counted.Contains(m) && WalkMoments.Fits(WalkCatalog.Moment(m).Kind, p.Kind))
                        {
                            counted.Add(m);
                            n++;
                        }
                }
                int node = Map.Edges[edge].To;
                if (node == Map.Gate || Map.ForkAt(node) != null) break;
                edge = Map.NextEdge(node);
            }
            return n;
        }

        private void EndLinger()
        {
            CurrentMoment = -1;
            Emit(Phase == WalkPhase.Resting ? WalkEventKind.RestEnd : WalkEventKind.Leave, CurrentSpot?.Id ?? -1);
            Phase = WalkPhase.Return;
            _sinceStop = 0f;
            _returnS = Math.Min(_returnS, E.Length);
            // lối vào chốn nhỏ nằm ngay giữa chỗ rời đường và chỗ quay lại: quay lại sớm hơn chút để còn đi ngang lối đó
            foreach (WalkNook k in Map.Nooks)
                if (k.Edge == Edge && k.S > S && k.S <= _returnS && _returnS - k.S < 4f) _returnS = Math.Max(S, k.S - 0.4f);
            FindWay(PathPos(_returnS, out _));
        }

        private void BackOnPath()
        {
            CurrentSpot = null;
            Fetching = false;
            S = _returnS;
            Phase = WalkPhase.Walking;
        }

        private int AutoBranch(WalkFork f)
        {
            if (DecideFork != null)
            {
                int b = DecideFork(f);
                if (b >= 0 && b < f.Edges.Length) return b;
            }
            if (Plan != null)
            {
                // bé tự chọn thì nghiêng về lối còn chuyện hay đang chờ (mỗi khoảnh khắc chờ ở lối đó nặng thêm 1,5)
                var w = new double[f.Edges.Length];
                double sum = 0;
                for (int i = 0; i < w.Length; i++) sum += w[i] = 1.0 + 1.5 * PlannedOn(f.Edges[i]);
                double r = _rng.NextDouble() * sum;
                for (int i = 0; i < w.Length; i++)
                    if ((r -= w[i]) <= 0) return i;
                return w.Length - 1;
            }
            return _rng.Next(f.Edges.Length);
        }

        private void TakeBranch(WalkFork f, int branch, bool auto, bool quiet = false)
        {
            if (auto) AutoChoices++;
            ForkPicks.Add(f.Id * 2 + branch);
            Edge = f.Edges[branch];
            Route.Add(Edge);
            S = 0f;
            PendingBranch = -1;
            UpcomingFork = null;
            Phase = WalkPhase.Walking;
            if (!quiet) Emit(WalkEventKind.ForkChosen, fork: f.Id, branch: branch, auto: auto);
        }

        private void Emit(WalkEventKind kind, int spot = -1, int fork = -1, int branch = -1, bool auto = false) =>
            Events.Add(new WalkEvent { Kind = kind, Spot = spot, Fork = fork, Branch = branch, Auto = auto });

        // ------------------------------------------------------------------ kết quả

        /// <summary>Ghi chuyến đi cho WalkService.Finish: phút, khoảnh khắc, bạn thú, kỷ vật, giờ + trời lúc đi.</summary>
        public WalkTrip ToTrip()
        {
            var t = new WalkTrip { Route = (int)Map.Route, Minutes = Elapsed / 60f, Keepsake = Keepsake };
            t.Moments.AddRange(Moments);
            t.Critters.AddRange(Critters);
            t.Spots.AddRange(Visited);
            t.MomentSpots.AddRange(MomentSpots);
            t.Inspected.AddRange(Inspected);
            t.ForkPicks.AddRange(ForkPicks);
            t.Nooks.AddRange(Nooks);
            if (Plan != null)
            {
                t.Hour = (int)Math.Floor(Plan.Conditions.Hour);
                t.Weather = Plan.Conditions.Weather;
                t.Rain = Plan.Conditions.Rain;
            }
            return t;
        }
    }
}
