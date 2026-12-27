using System;
using System.Collections.Generic;

namespace PawAI.Battle
{
    /// <summary>Hình vẽ chiêu (Phase 16). Mỗi hệ dùng 4 hình (3 chiêu hệ + Tuyệt chiêu), xem <see cref="SkillGestures"/>.</summary>
    public enum Shape
    {
        None = 0, Caret = 1, V = 2, U = 3, W = 4, Z = 5, M = 6, Check = 7, Wave = 8, Circle = 9, Spiral = 10, Triangle = 11, Square = 12,
        Star = 13, Infinity = 14,

        // G96 (săn quái 10 map, 20 chiêu): nét từ đơn giản tới phức tạp
        Heart = 15, Fish = 16, Hourglass = 17, Spring = 18, Crown = 19, Clover = 20, Gem = 21, CatFace = 22,
    }

    /// <summary>Tên, ký hiệu và mẫu nét (điểm trong khung 0..1, y hướng lên) của từng hình vẽ.</summary>
    public static class ShapeBook
    {
        public static string Name(Shape s)
        {
            switch (s)
            {
                case Shape.Caret: return "dấu mũ ∧";
                case Shape.V: return "chữ V";
                case Shape.U: return "chữ U";
                case Shape.W: return "chữ W";
                case Shape.Z: return "chữ Z";
                case Shape.M: return "chữ M";
                case Shape.Check: return "dấu tích ✓";
                case Shape.Wave: return "sóng ~";
                case Shape.Circle: return "vòng tròn";
                case Shape.Spiral: return "xoắn ốc";
                case Shape.Triangle: return "tam giác";
                case Shape.Square: return "hình vuông";
                case Shape.Star: return "ngôi sao";
                case Shape.Infinity: return "số 8 nằm ∞";
                case Shape.Heart: return "trái tim";
                case Shape.Fish: return "con cá";
                case Shape.Hourglass: return "đồng hồ cát";
                case Shape.Spring: return "lò xo";
                case Shape.Crown: return "vương miện";
                case Shape.Clover: return "cỏ bốn lá";
                case Shape.Gem: return "viên ngọc";
                case Shape.CatFace: return "đầu mèo";
                default: return "";
            }
        }

        /// <summary>Ký hiệu ngắn để hiện trên ô chiêu / sổ chiêu.</summary>
        public static string Glyph(Shape s)
        {
            switch (s)
            {
                case Shape.Caret: return "∧";
                case Shape.V: return "V";
                case Shape.U: return "U";
                case Shape.W: return "W";
                case Shape.Z: return "Z";
                case Shape.M: return "M";
                case Shape.Check: return "✓";
                case Shape.Wave: return "~";
                case Shape.Circle: return "○";
                case Shape.Spiral: return "@";
                case Shape.Triangle: return "△";
                case Shape.Square: return "□";
                case Shape.Star: return "☆";
                case Shape.Infinity: return "∞";
                case Shape.Heart: return "♡";
                case Shape.Fish: return "cá";
                case Shape.Hourglass: return "đồng hồ cát";
                case Shape.Spring: return "lò xo";
                case Shape.Crown: return "vương miện";
                case Shape.Clover: return "cỏ 4 lá";
                case Shape.Gem: return "ngọc";
                case Shape.CatFace: return "đầu mèo";
                default: return "";
            }
        }

        /// <summary>Mẫu nét của hình (điểm trong khung 0..1, y hướng lên, theo thứ tự vẽ). Bóng mờ ở sân tập vẽ theo đây.</summary>
        public static List<GPoint> Template(Shape s)
        {
            var p = new List<GPoint>();
            switch (s)
            {
                case Shape.Caret: Add(p, 0f, 0f, 0.5f, 1f, 1f, 0f); break;
                case Shape.V: Add(p, 0f, 1f, 0.5f, 0f, 1f, 1f); break;
                case Shape.U:
                    p.Add(new GPoint(0f, 1f));
                    for (int i = 0; i <= 16; i++)   // nửa vòng tròn đáy
                    {
                        double a = Math.PI + Math.PI * i / 16.0;
                        p.Add(new GPoint(0.5f + 0.5f * (float)Math.Cos(a), 0.5f + 0.5f * (float)Math.Sin(a)));
                    }
                    p.Add(new GPoint(1f, 1f));
                    break;
                case Shape.W: Add(p, 0f, 1f, 0.25f, 0f, 0.5f, 0.75f, 0.75f, 0f, 1f, 1f); break;
                case Shape.Z: Add(p, 0f, 1f, 1f, 1f, 0f, 0f, 1f, 0f); break;
                case Shape.M: Add(p, 0f, 0f, 0f, 1f, 0.5f, 0.35f, 1f, 1f, 1f, 0f); break;
                case Shape.Check: Add(p, 0f, 0.55f, 0.32f, 0f, 1f, 1f); break;
                case Shape.Wave:
                    for (int i = 0; i <= 32; i++)
                    {
                        float x = i / 32f;
                        p.Add(new GPoint(x, 0.5f + 0.35f * (float)Math.Sin(2.0 * Math.PI * 1.5 * x)));
                    }
                    break;
                case Shape.Circle:
                    for (int i = 0; i <= 36; i++)   // bắt đầu ở đỉnh, đi theo chiều kim đồng hồ
                    {
                        double a = Math.PI / 2.0 - 2.0 * Math.PI * i / 36.0;
                        p.Add(new GPoint(0.5f + 0.5f * (float)Math.Cos(a), 0.5f + 0.5f * (float)Math.Sin(a)));
                    }
                    break;
                case Shape.Spiral:
                    for (int i = 0; i <= 64; i++)   // 2 vòng xoáy vào trong, theo chiều kim đồng hồ
                    {
                        double t = i / 64.0;
                        double a = Math.PI / 2.0 - 4.0 * Math.PI * t;
                        double r = 0.5 - 0.42 * t;
                        p.Add(new GPoint(0.5f + (float)(r * Math.Cos(a)), 0.5f + (float)(r * Math.Sin(a))));
                    }
                    break;
                case Shape.Triangle: Add(p, 0.5f, 1f, 1f, 0f, 0f, 0f, 0.5f, 1f); break;
                case Shape.Square: Add(p, 0f, 1f, 1f, 1f, 1f, 0f, 0f, 0f, 0f, 1f); break;
                case Shape.Star:
                    for (int i = 0; i <= 5; i++)   // ngôi sao 5 cánh 1 nét: đỉnh trên cùng, mỗi bước bỏ qua 1 đỉnh
                    {
                        double a = Math.PI / 2.0 - i * 4.0 * Math.PI / 5.0;
                        p.Add(new GPoint(0.5f + 0.5f * (float)Math.Cos(a), 0.5f + 0.5f * (float)Math.Sin(a)));
                    }
                    break;
                case Shape.Infinity:
                    for (int i = 0; i <= 48; i++)
                    {
                        double t = 2.0 * Math.PI * i / 48.0;
                        p.Add(new GPoint(0.5f + 0.5f * (float)Math.Sin(t), 0.5f + 0.25f * (float)Math.Sin(2.0 * t)));
                    }
                    break;
                case Shape.Heart:   // từ chỗ lõm trên cùng, vòng sang phải, xuống mũi, lên lại bên trái
                    for (int i = 0; i <= 48; i++)
                    {
                        double t = 2.0 * Math.PI * i / 48.0, sn = Math.Sin(t);
                        p.Add(new GPoint(0.5f + (float)(sn * sn * sn) * 0.5f, 0.5625f + (float)(13.0 * Math.Cos(t) - 5.0 * Math.Cos(2.0 * t) - 2.0 * Math.Cos(3.0 * t) - Math.Cos(4.0 * t)) / 30f));
                    }
                    break;
                case Shape.Fish:   // từ đuôi trên, vòng quanh thân, ra đuôi dưới
                    Add(p, 1f, 0.98f, 0.74f, 0.5f);
                    for (int i = 0; i <= 28; i++)
                    {
                        double a = -(40.0 + 280.0 * i / 28.0) * Math.PI / 180.0;
                        p.Add(new GPoint(0.36f + 0.36f * (float)Math.Cos(a), 0.5f + 0.36f * (float)Math.Sin(a)));
                    }
                    Add(p, 0.74f, 0.5f, 1f, 0.02f);
                    break;
                case Shape.Hourglass: Add(p, 0f, 1f, 1f, 1f, 0f, 0f, 1f, 0f, 0f, 1f); break;
                case Shape.Spring:   // 3 vòng nối nhau đi sang phải
                    for (int i = 0; i <= 72; i++)
                    {
                        double t = i / 72.0, a = 2.0 * Math.PI * 3.0 * t;
                        p.Add(new GPoint(0.14f + 0.72f * (float)t - 0.14f * (float)Math.Sin(a), 0.5f - 0.3f * (float)Math.Cos(a)));
                    }
                    break;
                case Shape.Crown: Add(p, 0f, 0.05f, 0f, 0.86f, 0.27f, 0.42f, 0.5f, 0.95f, 0.73f, 0.42f, 1f, 0.86f, 1f, 0.05f, 0f, 0.05f); break;
                case Shape.Clover:   // 4 cánh 1 nét, cánh nào cũng qua giữa
                    for (int i = 0; i <= 72; i++)
                    {
                        double a = 2.0 * Math.PI * i / 72.0, r = Math.Cos(2.0 * a);
                        p.Add(new GPoint(0.5f + 0.5f * (float)(r * Math.Cos(a)), 0.5f + 0.5f * (float)(r * Math.Sin(a))));
                    }
                    break;
                case Shape.Gem: Add(p, 0f, 0.62f, 0.25f, 1f, 0.75f, 1f, 1f, 0.62f, 0.5f, 0f, 0f, 0.62f, 1f, 0.62f); break;
                case Shape.CatFace:   // tai trái, trán, tai phải, vòng cằm
                    Add(p, 0.04f, 0.46f, 0.1f, 1f, 0.36f, 0.76f, 0.64f, 0.76f, 0.9f, 1f, 0.96f, 0.46f);
                    for (int i = 1; i <= 16; i++)
                    {
                        double a = -Math.PI * i / 16.0;
                        p.Add(new GPoint(0.5f + 0.46f * (float)Math.Cos(a), 0.46f + 0.46f * (float)Math.Sin(a)));
                    }
                    break;
            }
            return p;
        }

        private static void Add(List<GPoint> p, params float[] xy)
        {
            for (int i = 0; i + 1 < xy.Length; i += 2) p.Add(new GPoint(xy[i], xy[i + 1]));
        }
    }

    /// <summary>Hình vẽ của từng chiêu theo hệ (ô 0..2 = chiêu hệ Child / Teen / Adult, ô 3 = Tuyệt chiêu).</summary>
    public static class SkillGestures
    {
        private static readonly Shape[][] Table =
        {
            new[] { Shape.V, Shape.Circle, Shape.W, Shape.Z },                     // không hệ (chỉ ô 0 = V, ô 3 = Z như luật cũ)
            new[] { Shape.Caret, Shape.Spiral, Shape.W, Shape.Star },               // Lửa: Cầu lửa, Lốc lửa, Phun lửa, Thiên thạch
            new[] { Shape.U, Shape.Circle, Shape.Wave, Shape.Infinity },            // Nước: Bóng nước, Xoáy nước, Vòi rồng nước, Sóng thần
            new[] { Shape.Check, Shape.Triangle, Shape.Z, Shape.Star },             // Ánh Sáng: Tia sáng, Lăng kính, Cột sáng, Phán quyết
            new[] { Shape.V, Shape.Square, Shape.Z, Shape.M },                      // Thép: Đinh thép, Khiên xoay, Búa thép, Pháo đài
            new[] { Shape.V, Shape.Spiral, Shape.W, Shape.Circle },                 // Bóng Tối: Vuốt bóng, Lốc bóng tối, Phân thân, Hố đen
        };

        public static Shape Of(BattleElement e, int slot)
        {
            int i = (int)e;
            if (i < 0 || i >= Table.Length || slot < 0 || slot > 3) return Shape.None;
            return Table[i][slot];
        }

        /// <summary>
        /// Hình cần vẽ của ô chiêu theo hệ của bé: bé chưa có hệ thì chiêu riêng (ô 0) = V, Tuyệt chiêu (ô 3) = Z như luật cũ,
        /// không có ô 1 / 2 (None).
        /// </summary>
        public static Shape Drawn(BattleElement e, int slot) =>
            e == BattleElement.None ? (slot == 0 ? Shape.V : slot == 3 ? Shape.Z : Shape.None) : Of(e, slot);

        /// <summary>1vs1 / Leo tháp (G69): ấn của đòn Vồ — chữ Z (3 nhát cào), hệ nào cũng vậy để nhớ 1 lần dùng mãi.</summary>
        public static Shape PounceRune(BattleElement e) => Shape.Z;

        /// <summary>1vs1 / Leo tháp (G69): ấn Tuyệt chiêu — như sổ chiêu; bé chưa có hệ thì ngôi sao (chữ Z đã là Vồ).</summary>
        public static Shape UltimateRune(BattleElement e) => e == BattleElement.None ? Shape.Star : Drawn(e, 3);

        /// <summary>1vs1 / Leo tháp (G69): ấn khiên hệ — vòng tròn ôm lấy bé; Bóng Tối đã dùng vòng tròn cho Hố đen nên vẽ tam giác.</summary>
        public static Shape GuardRune(BattleElement e) => Drawn(e, 3) == Shape.Circle || Drawn(e, 0) == Shape.Circle ? Shape.Triangle : Shape.Circle;

        /// <summary>Hình mà 1 thao tác đã nhận ra (vẽ hình theo hệ / V / Z đời cũ); None = không phải hình vẽ.</summary>
        public static Shape ShapeOf(SwipeResult r, BattleElement e)
        {
            switch (r.Kind)
            {
                case SwipeKind.Skill: return Of(e, r.Direction);
                case SwipeKind.V: return Shape.V;
                case SwipeKind.Z: return Shape.Z;
                default: return Shape.None;
            }
        }

        /// <summary>Ô chiêu của hình này trong hệ (-1 = hệ này không có hình đó).</summary>
        public static int SlotOf(BattleElement e, Shape s)
        {
            for (int slot = 0; slot < 4; slot++)
                if (Of(e, slot) == s) return slot;
            return -1;
        }
    }

    /// <summary>1 điểm 2 chiều (C# thuần, không phụ thuộc Unity).</summary>
    public readonly struct GPoint
    {
        public readonly float X, Y;

        public GPoint(float x, float y)
        {
            X = x;
            Y = y;
        }
    }

    /// <summary>
    /// So nét vẽ với mẫu hình (kiểu "$1 recognizer"): chia đều nét thành N điểm, thu về khung vuông giữ tỉ lệ, đưa tâm về gốc,
    /// đo khoảng cách trung bình tới mẫu (thử cả chiều vẽ ngược). Không xoay (V khác ∧). Điểm 1 = giống hệt, 0 = khác hẳn.
    /// Hình kín (tròn, tam giác, vuông, sao, ∞) bắt đầu vẽ ở đâu cũng được; xoắn ốc / ∞ xoay chiều nào cũng được, sóng lên hay xuống trước cũng được.
    /// </summary>
    public static class GestureMatcher
    {
        public const int N = 48;

        /// <summary>Hình kín: thử bấy nhiêu điểm bắt đầu khác nhau dọc theo hình.</summary>
        public const int ClosedStarts = 12;

        private static readonly Dictionary<Shape, GPoint[][]> Cache = new Dictionary<Shape, GPoint[][]>();

        /// <summary>Hình kín (điểm đầu = điểm cuối): người vẽ bắt đầu ở đâu cũng được.</summary>
        public static bool Closed(Shape s) =>
            s == Shape.Circle || s == Shape.Triangle || s == Shape.Square || s == Shape.Star || s == Shape.Infinity ||
            s == Shape.Heart || s == Shape.Hourglass || s == Shape.Crown || s == Shape.Clover || s == Shape.CatFace;

        /// <summary>Hình giống nhất trong `candidates` + điểm giống (0..1).</summary>
        public static Shape Best(IList<GPoint> stroke, IEnumerable<Shape> candidates, out float score)
        {
            score = 0f;
            Shape best = Shape.None;
            GPoint[] s = Normalize(stroke);
            if (s == null) return Shape.None;
            foreach (Shape c in candidates)
            {
                if (c == Shape.None) continue;
                float d = float.MaxValue;
                foreach (GPoint[] t in TemplatesOf(c)) d = Math.Min(d, Math.Min(Distance(s, t, false), Distance(s, t, true)));
                float sc = 1f - d / (0.5f * (float)Math.Sqrt(2.0));
                if (sc > score)
                {
                    score = sc;
                    best = c;
                }
            }
            return best;
        }

        /// <summary>Các bản mẫu của 1 hình: bản gốc (+ bản lật cho hình xoay 2 chiều), hình kín thêm các điểm bắt đầu khác.</summary>
        private static GPoint[][] TemplatesOf(Shape s)
        {
            lock (Cache)
            {
                if (Cache.TryGetValue(s, out GPoint[][] all)) return all;
                List<GPoint> raw = ShapeBook.Template(s);
                var bases = new List<GPoint[]> { Normalize(raw) };
                if (s == Shape.Spiral || s == Shape.Infinity || s == Shape.Fish || s == Shape.Spring || s == Shape.Clover) bases.Add(Normalize(Mirror(raw, true)));   // xoay ngược chiều
                if (s == Shape.Wave) bases.Add(Normalize(Mirror(raw, false)));   // xuống trước rồi lên
                var list = new List<GPoint[]>();
                foreach (GPoint[] b in bases)
                {
                    if (b == null) continue;
                    if (!Closed(s))
                    {
                        list.Add(b);
                        continue;
                    }
                    for (int k = 0; k < ClosedStarts; k++) list.Add(Shift(b, k * (N - 1) / ClosedStarts));
                }
                all = list.ToArray();
                Cache[s] = all;
                return all;
            }
        }

        private static List<GPoint> Mirror(List<GPoint> pts, bool flipX)
        {
            var m = new List<GPoint>(pts.Count);
            foreach (GPoint q in pts) m.Add(flipX ? new GPoint(1f - q.X, q.Y) : new GPoint(q.X, 1f - q.Y));
            return m;
        }

        /// <summary>Hình kín đã chia N điểm (điểm 0 trùng điểm N-1): bắt đầu từ điểm `k`.</summary>
        private static GPoint[] Shift(GPoint[] t, int k)
        {
            if (k == 0) return t;
            var r = new GPoint[N];
            for (int i = 0; i < N - 1; i++) r[i] = t[(i + k) % (N - 1)];
            r[N - 1] = r[0];
            return r;
        }

        private static float Distance(GPoint[] a, GPoint[] b, bool reverse)
        {
            float sum = 0f;
            for (int i = 0; i < N; i++)
            {
                GPoint q = b[reverse ? N - 1 - i : i];
                float dx = a[i].X - q.X, dy = a[i].Y - q.Y;
                sum += (float)Math.Sqrt(dx * dx + dy * dy);
            }
            return sum / N;
        }

        /// <summary>Chia đều N điểm theo quãng đường, thu vào khung 1 × 1 giữ tỉ lệ, tâm về gốc. null nếu nét quá ngắn.</summary>
        public static GPoint[] Normalize(IList<GPoint> pts)
        {
            if (pts == null || pts.Count < 2) return null;
            float length = 0f;
            for (int i = 1; i < pts.Count; i++) length += Dist(pts[i - 1], pts[i]);
            if (length <= 1e-5f) return null;
            var res = new GPoint[N];
            float step = length / (N - 1), acc = 0f;
            res[0] = pts[0];
            int k = 1;
            GPoint prev = pts[0];
            for (int i = 1; i < pts.Count && k < N; i++)
            {
                GPoint cur = pts[i];
                float d = Dist(prev, cur);
                while (acc + d >= step && k < N && d > 0f)
                {
                    float t = (step - acc) / d;
                    var q = new GPoint(prev.X + t * (cur.X - prev.X), prev.Y + t * (cur.Y - prev.Y));
                    res[k++] = q;
                    d -= step - acc;
                    prev = q;
                    acc = 0f;
                }
                acc += d;
                prev = cur;
            }
            while (k < N) res[k++] = pts[pts.Count - 1];
            float minX = float.MaxValue, minY = float.MaxValue, maxX = float.MinValue, maxY = float.MinValue, cx = 0f, cy = 0f;
            foreach (GPoint q in res)
            {
                minX = Math.Min(minX, q.X);
                maxX = Math.Max(maxX, q.X);
                minY = Math.Min(minY, q.Y);
                maxY = Math.Max(maxY, q.Y);
            }
            float size = Math.Max(1e-5f, Math.Max(maxX - minX, maxY - minY));
            for (int i = 0; i < N; i++)
            {
                res[i] = new GPoint((res[i].X - minX) / size, (res[i].Y - minY) / size);
                cx += res[i].X;
                cy += res[i].Y;
            }
            cx /= N;
            cy /= N;
            for (int i = 0; i < N; i++) res[i] = new GPoint(res[i].X - cx, res[i].Y - cy);
            return res;
        }

        private static float Dist(GPoint a, GPoint b)
        {
            float dx = a.X - b.X, dy = a.Y - b.Y;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }
    }

    /// <summary>Số liệu nhận thao tác khi đấu (Phase 16, trận màn dọc) — chỉnh ở đây, không phải sửa code.</summary>
    public sealed class TouchConfig
    {
        /// <summary>Đi dưới bấy nhiêu điểm ảnh (ở 160 dpi) là chạm tại chỗ (chạm / giữ), từ đây trở lên là vuốt / vẽ.</summary>
        public float MoveMinPx = 40f;

        /// <summary>Chạm tại chỗ lâu từ bấy nhiêu giây = giữ rồi thả (húc); giữ tới HoldFullSeconds = gồng đủ lực.</summary>
        public float HoldMinSeconds = 0.28f;
        public float HoldFullSeconds = 0.9f;
        public float HoldQualityMin = 0.85f, HoldQualityMax = 1.3f;

        /// <summary>Nét thẳng (đầu-cuối / quãng đường ≥ bấy nhiêu) = vuốt (lên / xuống / ngang). Thẳng vừa vừa thì thử xem có phải hình vẽ không.</summary>
        public float StraightMin = 0.86f;
        public float SureStraight = 0.95f;

        /// <summary>Vẽ hình: giống mẫu từ bấy nhiêu điểm thì nhận (nét gần thẳng thì đòi giống hơn).</summary>
        public float ShapeMinScore = 0.76f;
        public float ShapeMinScoreNearStraight = 0.84f;

        /// <summary>Vuốt / vẽ lâu hơn bấy nhiêu giây là quá chậm.</summary>
        public float MaxDurationSeconds = 2f;
    }

    /// <summary>
    /// Đổi 1 lần chạm (điểm + thời gian) thành thao tác trận (Phase 16, C# thuần): chạm = cắn, giữ rồi thả = húc (gồng càng lâu càng mạnh),
    /// vuốt lên = nhảy, vuốt xuống = đỡ / bổ xuống, vuốt ngang = né, vẽ hình = chiêu theo hệ của bé (chỉ so với 4 hình của hệ đó
    /// nên ít nhầm). Bé chưa có hệ: vẽ V / Z như luật cũ.
    /// </summary>
    public sealed class TouchRecognizer
    {
        private readonly TouchConfig _cfg;
        private readonly float _dpi;
        private readonly List<GPoint> _pts = new List<GPoint>();

        public TouchRecognizer(TouchConfig cfg = null, float dpiScale = 1f)
        {
            _cfg = cfg ?? new TouchConfig();
            _dpi = Math.Max(0.5f, dpiScale);
        }

        public TouchConfig Config => _cfg;

        /// <summary>Tỉ lệ điểm ảnh so với màn 160 dpi (khoảng cách trong TouchConfig nhân với số này).</summary>
        public float DpiScale => _dpi;

        public SwipeResult Recognize(IList<SwipePoint> stroke, BattleElement element)
        {
            if (stroke == null || stroke.Count == 0) return SwipeResult.Wrong("không có nét", SwipeFail.TooShort);
            SwipePoint first = stroke[0], last = stroke[stroke.Count - 1];
            double seconds = Math.Max(0.0, last.T - first.T);
            float length = 0f, far = 0f;
            for (int i = 1; i < stroke.Count; i++)
            {
                length += Dist(stroke[i - 1], stroke[i]);
                far = Math.Max(far, Dist(first, stroke[i]));
            }
            if (far < _cfg.MoveMinPx * _dpi)   // chạm tại chỗ: chạm hoặc giữ
            {
                if (seconds < _cfg.HoldMinSeconds) return new SwipeResult { Kind = SwipeKind.Tap, Quality = 1f };
                float k = (float)Clamp01((seconds - _cfg.HoldMinSeconds) / Math.Max(0.05, _cfg.HoldFullSeconds - _cfg.HoldMinSeconds));
                return new SwipeResult { Kind = SwipeKind.Hold, Quality = _cfg.HoldQualityMin + (_cfg.HoldQualityMax - _cfg.HoldQualityMin) * k };
            }
            if (seconds > _cfg.MaxDurationSeconds) return SwipeResult.Wrong("vuốt chậm quá", SwipeFail.TooSlow);
            float dx = last.X - first.X, dy = last.Y - first.Y;
            float straight = length > 1e-3f ? (float)Math.Sqrt(dx * dx + dy * dy) / length : 0f;
            float speed = (float)(length / Math.Max(0.05, seconds)) / _dpi;
            float quality = 0.85f + 0.35f * (float)Clamp01((speed - 300.0) / 1500.0);
            if (straight >= _cfg.SureStraight) return Straight(dx, dy, quality);
            // nét cong / gãy: thử xem là hình vẽ nào của hệ
            _pts.Clear();
            foreach (SwipePoint p in stroke) _pts.Add(new GPoint(p.X, p.Y));
            var shapes = new List<Shape>();
            if (element == BattleElement.None)
            {
                shapes.Add(Shape.V);
                shapes.Add(Shape.Z);
            }
            else
                for (int slot = 0; slot < 4; slot++) shapes.Add(SkillGestures.Of(element, slot));
            Shape best = GestureMatcher.Best(_pts, shapes, out float score);
            float need = straight >= _cfg.StraightMin ? _cfg.ShapeMinScoreNearStraight : _cfg.ShapeMinScore;
            if (best != Shape.None && score >= need)
            {
                float q = 0.85f + 0.45f * (float)Clamp01((score - need) / Math.Max(0.01, 1.0 - need));
                if (element == BattleElement.None)
                    return new SwipeResult { Kind = best == Shape.V ? SwipeKind.V : SwipeKind.Z, Quality = q };
                return new SwipeResult { Kind = SwipeKind.Skill, Direction = SkillGestures.SlotOf(element, best), Quality = q };
            }
            if (straight >= _cfg.StraightMin) return Straight(dx, dy, quality);
            return SwipeResult.Wrong("hình chưa rõ");
        }

        private static SwipeResult Straight(float dx, float dy, float quality)
        {
            if (Math.Abs(dx) > Math.Abs(dy))
                return new SwipeResult { Kind = SwipeKind.Dodge, Direction = dx >= 0f ? 1 : -1, Quality = quality };
            return new SwipeResult { Kind = dy > 0f ? SwipeKind.Jump : SwipeKind.Down, Quality = quality };
        }

        private static float Dist(SwipePoint a, SwipePoint b)
        {
            float dx = a.X - b.X, dy = a.Y - b.Y;
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        private static double Clamp01(double v) => v < 0.0 ? 0.0 : v > 1.0 ? 1.0 : v;
    }
}
