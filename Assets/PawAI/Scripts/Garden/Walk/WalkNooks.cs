using System;
using System.Collections.Generic;
using System.Numerics;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden
{
    /// <summary>Việc nhỏ làm được ở chốn nhỏ (không điểm số, không thua, thôi chạm là bé tự đi tiếp).</summary>
    public enum NookAct : byte { Swing = 0, Breathe = 1, Chimes = 2, Lamps = 3, Glow = 4, Cairn = 5, LeafBoat = 6, Petals = 7 }

    /// <summary>
    /// "Chốn nhỏ": 1 chỗ ẩn cách đường mòn 6–15 m, đi vào bằng lối cỏ rạp bé đánh hơi ra (23/12, Dat: "mang tính khám phá chữa lành").
    /// `Trail` = lối vào từ mép đường tới chỗ bé ngồi (`At`); `Look` = cảnh ở đó.
    /// </summary>
    public sealed class WalkNook
    {
        public int Id, Edge;
        public string Name;
        public NookAct Act;

        /// <summary>Chỗ rẽ trên đường mòn (m dọc đoạn `Edge`).</summary>
        public float S;

        public List<Vector2> Trail;
        public float[] Cum;
        public float Length;
        public Vector2 At, Look;

        public Vector2 Point(float s, out Vector2 dir)
        {
            s = Clamp(s, 0f, Length);
            int i = 0;
            while (i + 2 < Cum.Length && Cum[i + 1] <= s) i++;
            Vector2 a = Trail[i], b = Trail[i + 1];
            float seg = Cum[i + 1] - Cum[i];
            dir = seg > 1e-5f ? (b - a) / seg : Vector2.UnitY;
            return a + (b - a) * (seg > 1e-5f ? (s - Cum[i]) / seg : 0f);
        }
    }

    /// <summary>Sàn gỗ phẳng bé đi lên được (cầu ao sen): từ A tới B, mặt sàn ở độ cao Y.</summary>
    public sealed class WalkDeck
    {
        public Vector2 A, B;
        public float Width, Y;
    }

    public sealed partial class WalkMap
    {
        public readonly List<WalkNook> Nooks = new List<WalkNook>();
        public readonly List<WalkDeck> Decks = new List<WalkDeck>();

        /// <summary>Chân thác ở nguồn suối + hướng nước đổ ra; vách đá cao `CliffHeight` nằm phía sau.</summary>
        public Vector2 FallsFoot, FallsOut;
        public const float CliffHeight = 2.4f;

        /// <summary>Mặt nước lạch trên đỉnh vách, ngay trước khi tràn xuống thác.</summary>
        public float FallsTop { get; private set; }

        /// <summary>Cây sồi già ở đồng cỏ (xích đu treo dưới cành), cây cô đơn trên gò cỏ hồng (chuông gió).</summary>
        public Vector2 OldOak, LoneTree;

        private Grid _trail;

        private void AddNooks()
        {
            FallsFoot = V(-62.9f, 96.4f);
            FallsOut = Vector2.Normalize(V(8f, -4f));
            OldOak = V(13.4f, 52.6f);
            LoneTree = V(45.4f, 70.6f);
            // thứ tự = Id lưu trong sổ: chỉ thêm vào cuối
            Nook(0, "Xích đu gốc sồi", NookAct.Swing, V(12.4f, 48f), V(3f, 50f), V(6.6f, 51.6f), V(10.2f, 51.3f));
            Nook(1, "Thác thì thầm", NookAct.Breathe, V(-63.4f, 96.6f), V(-45.9f, 93.1f), V(-50f, 95.4f), V(-55f, 97.8f), V(-58.8f, 97.3f));
            Nook(2, "Cây cô đơn", NookAct.Chimes, V(47.4f, 69f), V(33.6f, 74.4f), V(38.6f, 71.4f), V(43.6f, 70.2f));
            Nook(3, "Miếu mèo đá", NookAct.Lamps, V(-22.4f, 132.4f), V(-20.4f, 120f), V(-18.8f, 124.6f), V(-21.4f, 129.4f));
            Nook(3, "Gốc cây rỗng", NookAct.Glow, V(-73.4f, 120.2f), V(-62.4f, 111.4f), V(-66.2f, 115f), V(-70.7f, 118f));
            Nook(3, "Mỏm đá mây", NookAct.Cairn, V(-86f, 71f), V(-74.4f, 75.4f), V(-78f, 73.6f), V(-81.6f, 72.6f));
            Nook(6, "Cầu ao sen", NookAct.LeafBoat, V(-57f, 27f), V(-69.4f, 30.4f), V(-66.4f, 28.8f), V(-64.2f, 28.1f), V(-60.8f, 27.6f));
            Nook(5, "Giàn hoa tím", NookAct.Petals, V(-24.2f, 38.6f), V(-33f, 26.4f), V(-30.6f, 30.4f), V(-26.6f, 34.8f));
            Decks.Add(new WalkDeck { A = V(-64.8f, 28.2f), B = V(-60.4f, 27.55f), Width = 1.3f });
        }

        /// <summary>Thêm 1 chốn nhỏ: `ctrl` = chỗ rẽ gần đường mòn (tự kéo vào đúng tim đường) → ... → chỗ bé ngồi.</summary>
        private void Nook(int edge, string name, NookAct act, Vector2 look, params Vector2[] ctrl)
        {
            PolylineDistance(Edges[edge].Points, ctrl[0], out float s);
            ctrl[0] = Edges[edge].Point(s);
            List<Vector2> pts = CatmullRom(ctrl, 8);
            var cum = new float[pts.Count];
            for (int i = 1; i < pts.Count; i++) cum[i] = cum[i - 1] + Vector2.Distance(pts[i - 1], pts[i]);
            Nooks.Add(new WalkNook { Id = Nooks.Count, Edge = edge, Name = name, Act = act, S = s, Trail = pts, Cum = cum, Length = cum[cum.Length - 1], At = ctrl[ctrl.Length - 1], Look = look });
        }

        /// <summary>Phần gọi trong Finish() sau khi có mực nước: lưới tìm lối nhỏ, độ cao sàn gỗ.</summary>
        private void FinishNooks()
        {
            _trail = new Grid(8f);
            foreach (WalkNook k in Nooks)
                for (int i = 0; i + 1 < k.Trail.Count; i++) _trail.Add(k.Trail[i], k.Trail[i + 1], k.Id, k.Cum[i]);
            foreach (WalkDeck d in Decks) d.Y = PondLevel + 0.3f;
            Vector2 lip = FallsFoot - FallsOut * 0.7f;
            FallsTop = Height(lip.X, lip.Y) + 0.1f;
        }

        /// <summary>Khoảng cách tới lối nhỏ gần nhất (tìm trong `max` m; xa hơn trả `max`), `nook` = chốn nhỏ nào, `s` = m dọc lối tính từ mép đường.</summary>
        public float TrailDistance(float x, float z, float max, out int nook, out float s) => _trail.Nearest(new Vector2(x, z), max, out nook, out s);

        public float TrailDistance(float x, float z, float max = 12f) => _trail.Nearest(new Vector2(x, z), max, out _, out _);

        /// <summary>Nửa bề rộng đường mòn ở (đoạn, mét): lối hẹp vừa 1 người 1 bé, loe ra ở cổng, ngã rẽ, đầu cầu, đỉnh đồi.</summary>
        public float PathHalf(int edge, float s)
        {
            WalkEdge e = Edges[edge];
            float w = edge == 4 ? 0.72f : edge == 0 || edge == 5 ? 0.52f : 0.47f;
            float end = Math.Min(s, e.Length - s);
            return w + 0.34f * Smooth(4.5f, 0.5f, end);
        }

        /// <summary>Phần đất đắp thêm thành vách đá sau thác (0 ở ngoài): dốc đứng phía trước, thoai thoải 3 phía còn lại.</summary>
        public float Cliff(float x, float z)
        {
            var p = new Vector2(x, z) - FallsFoot;
            float d = (p + FallsOut * 4f).Length();
            if (d > 9.5f) return 0f;
            float front = Smooth(0.5f, -0.45f, Vector2.Dot(p, FallsOut) + 0.35f * (float)Math.Sin(x * 1.7f + z * 2.3f));
            float h = CliffHeight * front * Smooth(9.5f, 4.4f, d) * (0.92f + 0.16f * Fbm(x * 0.7f, z * 0.7f, 2, 7421));
            float lane = Math.Abs(Vector2.Dot(p, new Vector2(-FallsOut.Y, FallsOut.X)));   // lạch nước trên mặt vách
            return h - 0.2f * front * Smooth(0.95f, 0.45f, lane) * Smooth(4.6f, 3.4f, d);
        }
    }
}
