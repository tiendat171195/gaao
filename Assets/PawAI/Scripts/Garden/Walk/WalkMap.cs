using System;
using System.Collections.Generic;
using System.Numerics;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden
{
    /// <summary>Loại "góc nhỏ" trên tuyến (chỗ bé có thể dừng lại theo ý mình; mốc 3 gắn khoảnh khắc theo loại).</summary>
    public enum WalkSpotKind : byte
    {
        Flowers = 0, Butterflies = 1, Dandelions = 2, Meadow = 3, StreamBank = 4, StreamDrink = 5, Reeds = 6, SteppingStones = 7,
        TallGrass = 8, BigRock = 9, Bridge = 10, PineTrunk = 11, Mushrooms = 12, Pinecones = 13, Clearing = 14, Bench = 15,
        Willow = 16, Wildflowers = 17, Pond = 18,
    }

    /// <summary>Ngã ba, cổng vườn, đỉnh đồi... (đầu / cuối các đoạn đường mòn).</summary>
    public sealed class WalkNode
    {
        public int Id;
        public string Name;
        public Vector2 At;
    }

    /// <summary>1 đoạn đường mòn từ nút này tới nút kia (đường cong mịn, đo theo mét).</summary>
    public sealed class WalkEdge
    {
        public int Id, From, To;
        public string Name;
        public List<Vector2> Points;
        public float[] Cum;
        public float Length;

        public Vector2 Point(float s, out Vector2 dir)
        {
            s = Clamp(s, 0f, Length);
            int lo = 0, hi = Cum.Length - 1;
            while (hi - lo > 1)
            {
                int mid = (lo + hi) / 2;
                if (Cum[mid] <= s) lo = mid;
                else hi = mid;
            }
            Vector2 a = Points[lo], b = Points[hi];
            float seg = Cum[hi] - Cum[lo];
            dir = seg > 1e-5f ? (b - a) / seg : Vector2.UnitY;
            return seg > 1e-5f ? a + (b - a) * ((s - Cum[lo]) / seg) : a;
        }

        public Vector2 Point(float s) => Point(s, out _);
    }

    /// <summary>Ngã rẽ: nút có 2 đường đi tiếp, mỗi đường 1 nhãn trên mũi tên ("Ven suối" / "Đồi cỏ gió").</summary>
    public sealed class WalkFork
    {
        public int Id, Node;
        public int[] Edges;
        public string[] Labels;
    }

    /// <summary>1 góc nhỏ: bé đứng ở `At` (ven đường), nhìn / nghịch thứ ở `Look`. Rest = có ghế / chỗ ngắm cảnh để "Ngồi nghỉ".</summary>
    public sealed class WalkSpot
    {
        public int Id, Edge;
        public WalkSpotKind Kind;
        public float S;
        public Vector2 At, Look;
        public bool Rest;

        /// <summary>Chỗ bé dừng chân: chính là At, riêng ghế thì đứng trước ghế rồi nhảy lên (ghế là vật cứng, không đi vào giữa ghế).</summary>
        public Vector2 Stand => Rest ? WalkBench.World(this, new Vector2(0f, WalkBench.Step)) : At;
    }

    /// <summary>Chỗ qua suối: cầu gỗ vồng hoặc hàng đá bước (bé đi trên mặt cầu / mặt đá, không lội).</summary>
    public sealed class WalkCrossing
    {
        public Vector2 A, B;
        public bool Bridge;
        public float Width;
    }

    /// <summary>
    /// Bản đồ 1 tuyến đi dạo (C# thuần, tất định): đường mòn theo đồ thị (cổng vườn → ngã rẽ → ... → cổng vườn), góc nhỏ, suối, ao,
    /// chỗ qua suối, độ cao mặt đất. Tuyến đầu "Đồi Cỏ và Suối" (GDD G51): đồng cỏ hoa → ngã rẽ 1 (ven suối qua đá bước / đồi cỏ gió
    /// qua cầu gỗ) → bìa rừng thông → đỉnh đồi có ghế (nhìn xuống thấy vườn nhà) → ngã rẽ 2 (dốc về vườn / vòng qua ao) → cổng vườn.
    /// Toạ độ: cổng vườn ở gốc, +Z = hướng bắt đầu đi (bắc), vườn nhà ở phía −Z.
    /// 23/12 (Dat: "mang tính khám phá chữa lành"): đường mòn hẹp lại, đi sát bờ suối + bờ ao hơn; rẽ ra 8 "chốn nhỏ" ẩn, vách đá + thác ở nguồn suối
    /// (WalkNooks.cs).
    /// </summary>
    public sealed partial class WalkMap
    {
        public const float StreamSpan = 12f;

        public WalkRoute Route;
        public string Name;
        public readonly List<WalkNode> Nodes = new List<WalkNode>();
        public readonly List<WalkEdge> Edges = new List<WalkEdge>();
        public readonly List<WalkFork> Forks = new List<WalkFork>();
        public readonly List<WalkSpot> Spots = new List<WalkSpot>();
        public readonly List<WalkCrossing> Crossings = new List<WalkCrossing>();
        public int Gate, Start;

        /// <summary>Lòng suối (đường cong từ nguồn tới hạ lưu), mực nước + nửa bề rộng theo từng điểm.</summary>
        public List<Vector2> Stream;
        public float[] StreamCum, StreamLevel, StreamHalf;

        public Vector2 PondCenter;
        public float PondRadius, PondLevel;

        /// <summary>Vùng có đường mòn (để dựng mặt đất mịn, rải cỏ).</summary>
        public Vector2 Min, Max;

        private Grid _path, _stream;

        // ------------------------------------------------------------------ tuyến

        private static WalkMap _hills;

        /// <summary>Bản đồ của tuyến (dựng 1 lần rồi giữ).</summary>
        public static WalkMap For(WalkRoute route)
        {
            lock (typeof(WalkMap))
            {
                return _hills ?? (_hills = HillsAndStream());
            }
        }

        private static Vector2 V(float x, float z) => new Vector2(x, z);

        private static WalkMap HillsAndStream()
        {
            var m = new WalkMap { Route = WalkRoute.HillsAndStream, Name = WalkCatalog.RouteName((int)WalkRoute.HillsAndStream) };
            m.Node("Cổng vườn", V(0f, 0f));          // 0
            m.Node("Ngã rẽ đồng cỏ", V(2f, 62f));    // 1
            m.Node("Bìa rừng thông", V(0f, 110f));   // 2
            m.Node("Đỉnh đồi", V(-72f, 72f));        // 3
            m.Node("Ngã rẽ đỉnh đồi", V(-66f, 60f)); // 4
            m.Gate = 0;

            m.Edge(0, 1, "Đồng cỏ hoa", V(0f, 0f), V(-3f, 12f), V(3f, 25f), V(-2f, 38f), V(3f, 50f), V(2f, 62f));
            m.Edge(1, 2, "Ven suối", V(2f, 62f), V(-6f, 72f), V(-14f, 81f), V(-22f, 85.6f), V(-31f, 88f), V(-38f, 87.2f), V(-43f, 85.7f), V(-45.6f, 86f),
                   V(-46f, 87.6f), V(-46f, 90f), V(-46f, 92.4f), V(-44.8f, 94.4f), V(-39.5f, 96.6f), V(-28f, 99f), V(-14f, 104f), V(0f, 110f));
            m.Edge(1, 2, "Đồi cỏ gió", V(2f, 62f), V(14f, 66f), V(26f, 70f), V(34f, 75f), V(32f, 81f), V(26.5f, 83.5f), V(25.5f, 92.5f),
                   V(18f, 99f), V(8f, 105f), V(0f, 110f));
            m.Edge(2, 3, "Bìa rừng thông", V(0f, 110f), V(-12f, 117f), V(-28f, 121f), V(-44f, 118f), V(-57f, 113.5f), V(-70f, 108.5f),
                   V(-80f, 98.5f), V(-79.5f, 86f), V(-72f, 72f));
            m.Edge(3, 4, "Đỉnh đồi", V(-72f, 72f), V(-70f, 66f), V(-66f, 60f));
            m.Edge(4, 0, "Dốc về vườn", V(-66f, 60f), V(-54f, 47f), V(-40f, 33f), V(-26f, 20f), V(-13f, 9f), V(0f, 0f));
            m.Edge(4, 0, "Vòng qua ao", V(-66f, 60f), V(-73f, 47f), V(-71f, 35f), V(-67f, 25f), V(-60f, 17.6f), V(-48f, 14f), V(-35f, 11f),
                   V(-20f, 6f), V(0f, 0f));
            m.Start = 0;

            m.Fork(1, new[] { 1, 2 }, new[] { "Ven suối", "Đồi cỏ gió" });
            m.Fork(4, new[] { 5, 6 }, new[] { "Dốc về vườn", "Vòng qua ao" });

            m.Stream = CatmullRom(new[]
            {
                V(-62f, 96f), V(-54f, 92f), V(-46f, 90f), V(-36f, 92f), V(-24f, 90f), V(-10f, 88f), V(4f, 91f), V(18f, 89f), V(26f, 88f),
                V(36f, 90f), V(50f, 87f), V(70f, 84f), V(95f, 82f), V(130f, 80f), V(170f, 79f),
            }, 10);
            m.PondCenter = V(-58f, 27f);
            m.PondRadius = 6f;
            m.Crossings.Add(new WalkCrossing { A = V(-46f, 87.2f), B = V(-46f, 92.8f), Bridge = false, Width = 1.2f });
            m.Crossings.Add(new WalkCrossing { A = V(26.5f, 83.5f), B = V(25.5f, 92.5f), Bridge = true, Width = 1.7f });

            // góc nhỏ: bé đứng ở At (sát mép đường), nhìn Look
            m.Spot(0, WalkSpotKind.Flowers, V(2.6f, 10f), V(4.6f, 11f));
            m.Spot(0, WalkSpotKind.Butterflies, V(1.6f, 30f), V(5f, 31.5f));
            m.Spot(0, WalkSpotKind.Dandelions, V(-1.4f, 46f), V(-4.4f, 47f));
            m.Spot(1, WalkSpotKind.StreamBank, V(-22.6f, 87.2f), V(-23f, 90f));
            m.Spot(1, WalkSpotKind.StreamDrink, V(-31.4f, 89.6f), V(-31.8f, 91.6f));
            m.Spot(1, WalkSpotKind.Reeds, V(-39.6f, 88.9f), V(-41f, 90.2f));
            m.Spot(1, WalkSpotKind.SteppingStones, V(-41f, 97f), V(-44.6f, 92.4f));
            m.Spot(2, WalkSpotKind.TallGrass, V(19f, 69.4f), V(21f, 72.5f));
            m.Spot(2, WalkSpotKind.BigRock, V(27f, 72.2f), V(26f, 74.8f));
            m.Spot(2, WalkSpotKind.Bridge, V(26f, 88.2f), V(31f, 89f));
            m.Spot(2, WalkSpotKind.Wildflowers, V(12.6f, 103.6f), V(14.8f, 101.5f));
            m.Spot(3, WalkSpotKind.PineTrunk, V(-12f, 118.6f), V(-11.4f, 121f));
            m.Spot(3, WalkSpotKind.Mushrooms, V(-28f, 122.6f), V(-29.2f, 124.6f));
            m.Spot(3, WalkSpotKind.Pinecones, V(-49.8f, 116.4f), V(-51f, 119f));
            m.Spot(3, WalkSpotKind.Clearing, V(-81.8f, 92.6f), V(-86f, 94f));
            m.Spot(3, WalkSpotKind.Willow, V(-79.6f, 82f), V(-82.2f, 81.2f));
            m.Spot(4, WalkSpotKind.Bench, V(-69.4f, 69.3f), V(-58f, 58f), true);   // ghế đứng lùi khỏi đường gần 1 m, đường không chạy qua ghế (26/12)
            m.Spot(5, WalkSpotKind.Wildflowers, V(-45.6f, 40.4f), V(-43.6f, 42.6f));
            m.Spot(5, WalkSpotKind.Meadow, V(-19.4f, 15.6f), V(-17f, 18f));
            m.Spot(6, WalkSpotKind.Pond, V(-63.2f, 21.8f), V(-59.8f, 25f));
            m.Spot(6, WalkSpotKind.Bench, V(-51.9f, 16.7f), V(-56f, 23f), true);
            m.Spot(6, WalkSpotKind.Flowers, V(-34.6f, 12.6f), V(-33f, 15f));

            m.AddNooks();
            m.Finish();
            return m;
        }

        // ------------------------------------------------------------------ dựng

        private void Node(string name, Vector2 at) => Nodes.Add(new WalkNode { Id = Nodes.Count, Name = name, At = at });

        private void Edge(int from, int to, string name, params Vector2[] ctrl)
        {
            List<Vector2> pts = CatmullRom(ctrl, 8);
            var cum = new float[pts.Count];
            for (int i = 1; i < pts.Count; i++) cum[i] = cum[i - 1] + Vector2.Distance(pts[i - 1], pts[i]);
            Edges.Add(new WalkEdge { Id = Edges.Count, From = from, To = to, Name = name, Points = pts, Cum = cum, Length = cum[cum.Length - 1] });
        }

        private void Fork(int node, int[] edges, string[] labels) =>
            Forks.Add(new WalkFork { Id = Forks.Count, Node = node, Edges = edges, Labels = labels });

        private void Spot(int edge, WalkSpotKind kind, Vector2 at, Vector2 look, bool rest = false)
        {
            PolylineDistance(Edges[edge].Points, at, out float s);
            Vector2 p = Edges[edge].Point(s), off = at - p;   // bé đứng sát mép đường (≤ 1,8 m), góc nhìn dời theo
            if (off.Length() > 1.8f)
            {
                Vector2 snapped = p + Vector2.Normalize(off) * 1.8f;
                look += snapped - at;
                at = snapped;
            }
            Spots.Add(new WalkSpot { Id = Spots.Count, Edge = edge, Kind = kind, At = at, Look = look, S = s, Rest = rest });
        }

        private void Finish()
        {
            Spots.Sort((a, b) => a.Edge != b.Edge ? a.Edge.CompareTo(b.Edge) : a.S.CompareTo(b.S));
            for (int i = 0; i < Spots.Count; i++) Spots[i].Id = i;
            Min = new Vector2(float.MaxValue);
            Max = new Vector2(float.MinValue);
            _path = new Grid(8f);
            foreach (WalkEdge e in Edges)
                for (int i = 0; i + 1 < e.Points.Count; i++)
                {
                    _path.Add(e.Points[i], e.Points[i + 1], e.Id, e.Cum[i]);
                    Min = Vector2.Min(Min, e.Points[i]);
                    Max = Vector2.Max(Max, e.Points[i]);
                }
            // suối: mực nước giảm dần về hạ lưu (không chảy ngược lên), nửa bề rộng 1,15 → 1,7 m
            int n = Stream.Count;
            StreamCum = new float[n];
            StreamLevel = new float[n];
            StreamHalf = new float[n];
            _stream = new Grid(8f);
            for (int i = 1; i < n; i++) StreamCum[i] = StreamCum[i - 1] + Vector2.Distance(Stream[i - 1], Stream[i]);
            float level = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                float a = StreamCum[i];
                level = Math.Min(level, Raw(Stream[i].X, Stream[i].Y) - 0.32f);
                StreamLevel[i] = level;
                StreamHalf[i] = Lerp(1.15f, 1.9f, Smooth(6f, 1.6f, a)) + 0.55f * Smooth(60f, 150f, a) + 0.18f * (Fbm(a * 0.08f, 3f, 2, 7411) - 0.5f);   // 23/12: nguồn = vũng nước rộng dưới chân thác
                if (i + 1 < n) _stream.Add(Stream[i], Stream[i + 1], 0, StreamCum[i]);
            }
            for (int pass = 0; pass < 3; pass++)   // làm mượt mực nước (vẫn không tăng)
                for (int i = 1; i + 1 < n; i++)
                    StreamLevel[i] = Math.Min(StreamLevel[i - 1], (StreamLevel[i - 1] + StreamLevel[i] + StreamLevel[i + 1]) / 3f);
            PondLevel = Raw(PondCenter.X, PondCenter.Y) - 0.28f;
            FinishNooks();
        }

        // ------------------------------------------------------------------ đồ thị

        public WalkNode GateNode => Nodes[Gate];

        public WalkFork ForkAt(int node)
        {
            foreach (WalkFork f in Forks)
                if (f.Node == node) return f;
            return null;
        }

        /// <summary>Đoạn đầu tiên ra khỏi cổng vườn.</summary>
        public int NextEdgeFromGate()
        {
            foreach (WalkEdge e in Edges)
                if (e.From == Gate) return e.Id;
            return 0;
        }

        /// <summary>Đoạn đi tiếp khi tới nút `node` mà nút đó không phải ngã rẽ (−1 = hết đường, tức cổng vườn).</summary>
        public int NextEdge(int node)
        {
            if (node == Gate) return -1;
            foreach (WalkEdge e in Edges)
                if (e.From == node) return e.Id;
            return -1;
        }

        /// <summary>Quãng đường còn lại tới cổng vườn kể từ (edge, s), mỗi ngã rẽ lấy nhánh ngắn hơn / dài hơn.</summary>
        public float RemainingLength(int edge, float s, bool longest)
        {
            float total = Edges[edge].Length - s;
            int node = Edges[edge].To, guard = 0;
            while (node != Gate && guard++ < 32)
            {
                WalkFork f = ForkAt(node);
                int next;
                if (f != null)
                {
                    next = f.Edges[0];
                    foreach (int e in f.Edges)
                        if (longest ? Edges[e].Length > Edges[next].Length : Edges[e].Length < Edges[next].Length) next = e;
                }
                else next = NextEdge(node);
                if (next < 0) break;
                total += Edges[next].Length;
                node = Edges[next].To;
            }
            return total;
        }

        /// <summary>Số góc nhỏ còn ở phía trước (tính trung bình qua các ngã rẽ chưa chọn).</summary>
        public float SpotsAhead(int edge, float s)
        {
            float n = 0f;
            foreach (WalkSpot p in Spots)
                if (p.Edge == edge && p.S > s) n++;
            return n + SpotsFrom(Edges[edge].To, 0);
        }

        private float SpotsFrom(int node, int depth)
        {
            if (node == Gate || depth > 16) return 0f;
            WalkFork f = ForkAt(node);
            if (f != null)
            {
                float sum = 0f;
                foreach (int e in f.Edges) sum += CountOn(e) + SpotsFrom(Edges[e].To, depth + 1);
                return sum / f.Edges.Length;
            }
            int next = NextEdge(node);
            return next < 0 ? 0f : CountOn(next) + SpotsFrom(Edges[next].To, depth + 1);
        }

        private int CountOn(int edge)
        {
            int n = 0;
            foreach (WalkSpot p in Spots)
                if (p.Edge == edge) n++;
            return n;
        }

        // ------------------------------------------------------------------ khoảng cách

        /// <summary>Khoảng cách tới đường mòn gần nhất (tìm trong `max` m; xa hơn trả `max`).</summary>
        public float PathDistance(float x, float z, float max, out int edge, out float s) => _path.Nearest(new Vector2(x, z), max, out edge, out s);

        public float PathDistance(float x, float z, float max = 30f) => _path.Nearest(new Vector2(x, z), max, out _, out _);

        /// <summary>Khoảng cách tới tim suối + quãng dọc suối (tìm trong `max` m).</summary>
        public float StreamDistance(float x, float z, float max, out float along) => _stream.Nearest(new Vector2(x, z), max, out _, out along);

        private int StreamIndex(float along)
        {
            int lo = 0, hi = StreamCum.Length - 1;
            while (hi - lo > 1)
            {
                int mid = (lo + hi) / 2;
                if (StreamCum[mid] <= along) lo = mid;
                else hi = mid;
            }
            return lo;
        }

        private float StreamSample(float[] values, float along)
        {
            int i = StreamIndex(along);
            int j = Math.Min(i + 1, values.Length - 1);
            float seg = StreamCum[j] - StreamCum[i];
            float t = seg > 1e-5f ? Clamp01((along - StreamCum[i]) / seg) : 0f;
            return Lerp(values[i], values[j], t);
        }

        public float StreamLevelAt(float along) => StreamSample(StreamLevel, along);
        public float StreamHalfAt(float along) => StreamSample(StreamHalf, along);

        /// <summary>Mép nước thật của suối ở (x, z): lượn lồi lõm quanh bề rộng trung bình, không thẳng như kẻ thước.</summary>
        public float StreamEdge(float x, float z, float along) =>
            StreamHalfAt(along) + (0.34f * (Fbm(x * 0.42f + 13f, z * 0.42f, 2, 7417) - 0.5f) + 0.3f * (Fbm(x * 1.15f, z * 1.15f + 7f, 2, 7419) - 0.5f)) * Smooth(3f, 7f, along);

        /// <summary>Khoảng cách từ tâm ao tới mép nước theo hướng (x, z): bờ lượn tự nhiên, chỗ nào cũng rộng ít nhất <see cref="PondRadius"/>.</summary>
        public float PondEdge(float x, float z)
        {
            float dx = x - PondCenter.X, dz = z - PondCenter.Y, d = (float)Math.Sqrt(dx * dx + dz * dz);
            if (d < 1e-3f) return PondRadius;
            dx /= d;
            dz /= d;
            return PondRadius + PondBay * Clamp01(1.5f * (Fbm(dx * 1.5f + 21f, dz * 1.5f + 4f, 2, 7421) - 0.28f)) + 0.14f * Fbm(dx * 5f + 2f, dz * 5f, 2, 7423);
        }

        /// <summary>Bờ ao ăn ra ngoài nhiều nhất chừng này (m), chưa kể lượn nhỏ.</summary>
        public const float PondBay = 0.75f;

        // ------------------------------------------------------------------ độ cao

        private static float Bump(float x, float z, float cx, float cz, float r)
        {
            float dx = x - cx, dz = z - cz;
            return (float)Math.Exp(-2.0 * (dx * dx + dz * dz) / (r * r));
        }

        /// <summary>Độ cao gốc (chưa khoét suối / ao): đồng cỏ nhấp nhô, đồi tây (đỉnh đồi), gò cỏ đông, sườn rừng thông bắc, đồi xa bao quanh.</summary>
        public float Raw(float x, float z)
        {
            float gate = Smooth(4f, 26f, (float)Math.Sqrt(x * x + (z + 8f) * (z + 8f)));   // vườn nhà + cổng: phẳng
            float h = (Fbm(x * 0.025f + 3f, z * 0.025f - 1f, 3, 7001) - 0.5f) * 2.6f * gate;
            h += 8f * Bump(x, z, -76f, 74f, 38f);   // đồi tây (đỉnh đồi có ghế)
            h += 3.6f * Bump(x, z, 43f, 71f, 17f);    // gò cỏ đông (đồi cỏ hồng, cây cô đơn trên đỉnh)
            h += 3.6f * Smooth(112f, 150f, z) * (0.8f + 0.4f * Fbm(x * 0.03f, 4f, 2, 7003));   // sườn rừng thông
            float bx = Math.Max(Math.Max(-100f - x, x - 62f), 0f), bz = Math.Max(Math.Max(-30f - z, z - 140f), 0f);
            float outside = (float)Math.Sqrt(bx * bx + bz * bz);
            h += Smooth(6f, 90f, outside) * (7f + 11f * Fbm(x * 0.011f + 5f, z * 0.011f, 3, 7005));   // đồi xa bao quanh thung lũng
            return x < -92f ? WalkValley.Shape(x, z, h) : h;   // hồ + sườn ruộng bậc thang trước mỏm đá mây
        }

        /// <summary>Độ cao mặt đất (đã khoét lòng suối + bờ, lòng ao, đắp vách thác).</summary>
        public float Height(float x, float z)
        {
            float h = Raw(x, z);
            float ds = StreamDistance(x, z, StreamSpan, out float along);
            if (ds < StreamSpan)
            {
                float yw = StreamLevelAt(along), hw = StreamEdge(x, z, along);
                float target = ds < hw ? yw - 0.47f * (float)Math.Pow(1f - (ds / hw) * (ds / hw), 1.5) : yw + 0.07f * Smooth(0f, 0.3f, ds - hw) + (ds - hw) * 0.16f;   // bờ thoải dần xuống nước, không có bậc
                h = Lerp(h, target, Smooth(hw + 7f, hw + 1.2f, ds));
            }
            float dp = Vector2.Distance(new Vector2(x, z), PondCenter);
            if (dp < PondRadius + 8f + PondBay)
            {
                float r = PondEdge(x, z);
                float target = dp < r ? PondLevel - 0.81f * (float)Math.Pow(1f - (dp / r) * (dp / r), 1.25) : PondLevel + 0.08f * Smooth(0f, 0.3f, dp - r) + (dp - r) * 0.14f;
                h = Lerp(h, target, Smooth(r + 8f, r + 1.2f, dp));
            }
            return Flatten(x, z, h + Cliff(x, z) + Shoulder(x, z, ds < StreamSpan ? ds - StreamHalfAt(along) : 99f, dp - PondRadius));
        }

        /// <summary>
        /// Gờ cỏ 2 bên đường mòn (23/12): đường nhiều chân đi nên lõm xuống, hai bên nhô 6–18 cm rồi thoải dần ra đồng. Sát nước, cổng vườn, chốn nhỏ thì không có gờ.
        /// </summary>
        private float Shoulder(float x, float z, float toStream, float toPond)
        {
            if (_path == null || z < 1f) return 0f;
            float d = PathDistance(x, z, 6.5f, out int edge, out float s);
            if (edge < 0 || d > 6.5f) return 0f;
            float half = PathHalf(edge, s), up = Smooth(half + 0.02f, half + 0.75f, d) * Smooth(6.5f, 2.2f, d);
            if (up <= 0f) return 0f;
            float gap = 9f;   // cách cầu, bậc đá, cầu ao: sát đó đất bằng
            var q = new Vector2(x, z);
            foreach (WalkCrossing c in Crossings) gap = Math.Min(gap, SegmentDistance(q, c.A, c.B, out _) - c.Width * 0.5f);
            foreach (WalkDeck k in Decks) gap = Math.Min(gap, SegmentDistance(q, k.A, k.B, out _) - k.Width * 0.5f);
            return (0.06f + 0.24f * Smooth(0.32f, 0.72f, Fbm(x * 0.13f + 11f, z * 0.13f, 2, 7011))) * up * Smooth(0.6f, 2.6f, Math.Min(toStream, toPond)) * Smooth(1f, 7f, z) * Smooth(0.2f, 1.6f, gap);
        }

        /// <summary>Có nước ở (x, z) không (suối / ao); `surface` = mặt nước.</summary>
        public bool Water(float x, float z, out float surface)
        {
            surface = -100f;
            float ds = StreamDistance(x, z, 3f, out float along);
            if (ds < 3f && ds < StreamEdge(x, z, along))
            {
                surface = StreamLevelAt(along);
                return Height(x, z) < surface;
            }
            if (Vector2.Distance(new Vector2(x, z), PondCenter) < PondEdge(x, z))
            {
                surface = PondLevel;
                return Height(x, z) < surface;
            }
            return false;
        }

        /// <summary>Chỗ chân bé đặt: mặt đất, mặt cầu (vồng lên giữa suối) hoặc mặt đá bước.</summary>
        public float FootY(float x, float z)
        {
            float h = Height(x, z);
            var p = new Vector2(x, z);
            foreach (WalkCrossing c in Crossings)
            {
                float d = SegmentDistance(p, c.A, c.B, out float t);
                if (d > c.Width * 0.5f + 0.15f) continue;
                if (c.Bridge) h = Math.Max(h, BridgeDeck(c, t));
                else
                {
                    StreamDistance(x, z, 4f, out float along);
                    h = Math.Max(h, StreamLevelAt(along) + 0.07f);
                }
            }
            foreach (WalkDeck d in Decks)
                if (SegmentDistance(p, d.A, d.B, out _) < d.Width * 0.5f + 0.1f) h = Math.Max(h, d.Y);
            return h;
        }

        /// <summary>Mặt cầu ở vị trí t (0 = đầu A, 1 = đầu B): vồng lên giữa suối.</summary>
        public float BridgeDeck(WalkCrossing c, float t)
        {
            float ya = Height(c.A.X, c.A.Y), yb = Height(c.B.X, c.B.Y);
            return Lerp(ya, yb, t) + 0.12f + 0.42f * (float)Math.Sin(Clamp01(t) * Pi);
        }

        /// <summary>Đi thẳng từ a tới b có lội nước không (bé không tự xuống nước, trừ chỗ qua suối).</summary>
        public bool CrossesWater(Vector2 a, Vector2 b, float step = 0.5f)
        {
            float len = Vector2.Distance(a, b);
            int n = Math.Max(1, (int)(len / step));
            for (int i = 1; i <= n; i++)
            {
                Vector2 q = Vector2.Lerp(a, b, i / (float)n);
                if (OnCrossing(q)) continue;
                if (Water(q.X, q.Y, out _)) return true;
            }
            return false;
        }

        public bool OnCrossing(Vector2 q) => OnPlank(q, out _);

        /// <summary>Đang ở trên chỗ qua nước: `wood` = ván gỗ (cầu, sàn gỗ), không thì là đá bước.</summary>
        public bool OnPlank(Vector2 q, out bool wood)
        {
            wood = true;
            foreach (WalkDeck d in Decks)
                if (SegmentDistance(q, d.A, d.B, out _) < d.Width * 0.5f + 0.1f) return true;
            foreach (WalkCrossing c in Crossings)
                if (SegmentDistance(q, c.A, c.B, out _) < c.Width * 0.5f + 0.2f)
                {
                    wood = c.Bridge;
                    return true;
                }
            return false;
        }

        // ------------------------------------------------------------------ lưới tìm đoạn gần nhất

        private sealed class Grid
        {
            private readonly float _cell;
            private readonly List<(Vector2 a, Vector2 b, int id, float cum)> _segs = new List<(Vector2, Vector2, int, float)>();
            private readonly Dictionary<long, List<int>> _cells = new Dictionary<long, List<int>>();

            public Grid(float cell) => _cell = cell;

            private static long Key(int x, int z) => ((long)x << 32) ^ (uint)z;

            public void Add(Vector2 a, Vector2 b, int id, float cum)
            {
                int k = _segs.Count;
                _segs.Add((a, b, id, cum));
                int x0 = (int)Math.Floor(Math.Min(a.X, b.X) / _cell), x1 = (int)Math.Floor(Math.Max(a.X, b.X) / _cell);
                int z0 = (int)Math.Floor(Math.Min(a.Y, b.Y) / _cell), z1 = (int)Math.Floor(Math.Max(a.Y, b.Y) / _cell);
                for (int x = x0; x <= x1; x++)
                    for (int z = z0; z <= z1; z++)
                    {
                        long key = Key(x, z);
                        if (!_cells.TryGetValue(key, out List<int> list)) _cells[key] = list = new List<int>();
                        list.Add(k);
                    }
            }

            public float Nearest(Vector2 p, float max, out int id, out float along)
            {
                id = -1;
                along = 0f;
                float best = max;
                int r = (int)Math.Ceiling(max / _cell);
                int cx = (int)Math.Floor(p.X / _cell), cz = (int)Math.Floor(p.Y / _cell);
                for (int x = cx - r; x <= cx + r; x++)
                    for (int z = cz - r; z <= cz + r; z++)
                    {
                        if (!_cells.TryGetValue(Key(x, z), out List<int> list)) continue;
                        foreach (int k in list)
                        {
                            (Vector2 a, Vector2 b, int sid, float cum) = _segs[k];
                            float d = SegmentDistance(p, a, b, out float t);
                            if (d >= best) continue;
                            best = d;
                            id = sid;
                            along = cum + Vector2.Distance(a, b) * t;
                        }
                    }
                return best;
            }
        }
    }
}
