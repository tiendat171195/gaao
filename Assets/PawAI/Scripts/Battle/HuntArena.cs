using System;
using System.Collections.Generic;

namespace PawAI.Battle
{
    public enum ArenaObstacleKind : byte { Rock = 0, Pillar = 1, Mushroom = 2, Stump = 3 }

    /// <summary>Vật cản tròn trong bãi (đá, cột đá đổ, cụm nấm, gốc cây): bé + quái đi bộ không xuyên qua, quái bay qua được.</summary>
    public readonly struct ArenaObstacle
    {
        public readonly float X, Y, Radius;
        public readonly ArenaObstacleKind Kind;

        public ArenaObstacle(float x, float y, float radius, ArenaObstacleKind kind)
        {
            X = x;
            Y = y;
            Radius = radius;
            Kind = kind;
        }
    }

    /// <summary>Doi cát khô giữa nước cạn (Hồ Sương): đứng trên này không bị nước làm chậm.</summary>
    public readonly struct ArenaSandbar
    {
        public readonly float X, Y, Radius;

        public ArenaSandbar(float x, float y, float radius)
        {
            X = x;
            Y = y;
            Radius = radius;
        }
    }

    /// <summary>
    /// Hình bãi săn theo chương (C# thuần, tất định, dùng chung cho trận và cảnh): mép đi được không tròn, vật cản trong bãi,
    /// nước cạn làm chậm. Cảnh (Garden ArenaScenery) đặt đá / nấm / gốc cây đúng chỗ vật cản và vẽ nền theo đúng mép này,
    /// nên chỗ nào trông chặn thì chặn thật.
    ///  * Chương 1 Đồi Cỏ Gió: bãi dẹt theo lối mòn (rộng 2 bên nơi quái vào, hẹp trước / sau), 1 tảng đá lớn, 1 đống đá nhỏ, 1 cột đá đổ.
    ///  * Chương 2 Rừng Nấm: hõm tròn phình ở 2 lối vào, 2 cụm nấm + 1 gốc cây.
    ///  * Chương 3 Hồ Sương: bãi loang 3 thùy, 3 đá nhô; nước cạn làm bé + quái đi bộ chậm lại (<see cref="WaterSpeed"/>), trên doi cát thì không.
    /// Chương khác: bãi tròn trơn như cũ.
    /// Trong bãi luôn chừa: chỗ bé đứng đầu trận, tổ chim giữa bãi, 2 lối quái vào (trục X).
    /// </summary>
    public sealed class HuntArena
    {
        /// <summary>Tốc độ đi bộ trong nước cạn (so với đất khô).</summary>
        public const float WaterSpeed = 0.82f;

        private readonly float[] _amp, _phase;
        private readonly float _sx, _sy, _scale = 1f;
        private readonly List<ArenaObstacle> _obstacles = new List<ArenaObstacle>();
        private readonly List<ArenaSandbar> _bars = new List<ArenaSandbar>();

        public int Region { get; }
        public float Radius { get; }
        public bool Shallow { get; }
        public IReadOnlyList<ArenaObstacle> Obstacles => _obstacles;
        public IReadOnlyList<ArenaSandbar> Sandbars => _bars;
        /// <summary>Mép xa nhất (đạn bay quá mép này + 1,5 m thì mất).</summary>
        public float MaxEdge { get; }
        public float MinEdge { get; }

        private HuntArena(int region, float radius)
        {
            Region = region;
            Radius = radius;
            _amp = new float[5];
            _phase = new float[5];
            _sx = _sy = 1f;
            float R = radius / 6f;   // vị trí vật cản tính theo bãi chuẩn R = 6, co giãn theo bán kính cấu hình
            if (region >= 0 && region <= 2) _scale = 1.05f;   // rộng hơn bãi tròn cũ 5%: bù chỗ vật cản chiếm + mép hẹp phía trước / sau (đo bằng bot: trận trùm khó ngang bãi tròn)
            switch (region)
            {
                case 0:
                    _sx = 1.12f;
                    _sy = 0.9f;
                    _amp[3] = 0.035f; _phase[3] = 0.7f;
                    _amp[4] = 0.025f; _phase[4] = 2.1f;
                    _obstacles.Add(new ArenaObstacle(-2.7f * R, 2.7f * R, 0.7f * R, ArenaObstacleKind.Rock));
                    _obstacles.Add(new ArenaObstacle(2.6f * R, 3.2f * R, 0.45f * R, ArenaObstacleKind.Rock));
                    _obstacles.Add(new ArenaObstacle(3.1f * R, -2.4f * R, 0.55f * R, ArenaObstacleKind.Pillar));
                    break;
                case 1:
                    _amp[2] = 0.06f; _phase[2] = (float)Math.PI / 2f;   // phình 2 bên (cos 2a = 1 ở lối vào), thót trước / sau
                    _amp[3] = 0.03f; _phase[3] = 1.3f;
                    _amp[4] = 0.025f; _phase[4] = 0.4f;
                    _obstacles.Add(new ArenaObstacle(-3.2f * R, 2.4f * R, 0.55f * R, ArenaObstacleKind.Mushroom));
                    _obstacles.Add(new ArenaObstacle(3.3f * R, 2.7f * R, 0.5f * R, ArenaObstacleKind.Mushroom));
                    _obstacles.Add(new ArenaObstacle(2.4f * R, -2.9f * R, 0.5f * R, ArenaObstacleKind.Stump));
                    break;
                case 2:
                    Shallow = true;
                    _amp[3] = 0.075f; _phase[3] = 1.0f;   // 3 thùy loang
                    _amp[4] = 0.02f; _phase[4] = 2.6f;
                    _obstacles.Add(new ArenaObstacle(-2.9f * R, 2.6f * R, 0.6f * R, ArenaObstacleKind.Rock));
                    _obstacles.Add(new ArenaObstacle(3.3f * R, 2.3f * R, 0.5f * R, ArenaObstacleKind.Rock));
                    _obstacles.Add(new ArenaObstacle(-2.3f * R, -3.2f * R, 0.4f * R, ArenaObstacleKind.Rock));
                    _bars.Add(new ArenaSandbar(0.2f * R, -2.8f * R, 1.1f * R));   // bé đứng đầu trận trong nước; doi cát là chỗ chạy nhanh
                    _bars.Add(new ArenaSandbar(-3.8f * R, -0.6f * R, 0.95f * R));
                    _bars.Add(new ArenaSandbar(3.6f * R, 0.5f * R, 0.95f * R));
                    break;
            }
            float lo = float.MaxValue, hi = 0f;
            for (int k = 0; k < 180; k++)
            {
                float a = k * (float)Math.PI * 2f / 180f;
                float e = EdgeAngle(a);
                lo = Math.Min(lo, e);
                hi = Math.Max(hi, e);
            }
            MinEdge = lo;
            MaxEdge = hi;
        }

        private static readonly Dictionary<long, HuntArena> Cache = new Dictionary<long, HuntArena>();

        /// <summary>Hình bãi của chương `region` (bán kính chuẩn = HuntConfig.ArenaRadius). Dùng chung, không đổi sau khi tạo.</summary>
        public static HuntArena For(int region, float radius)
        {
            long key = ((long)region << 32) ^ BitConverter.ToInt32(BitConverter.GetBytes(radius), 0);
            lock (Cache)
            {
                if (!Cache.TryGetValue(key, out HuntArena a)) Cache[key] = a = new HuntArena(region, radius);
                return a;
            }
        }

        // ------------------------------------------------------------------ mép bãi

        /// <summary>Bán kính mép đi được theo góc a (rad, 0 = +X = lối quái vào bên phải).</summary>
        public float EdgeAngle(float a)
        {
            float c = (float)Math.Cos(a), s = (float)Math.Sin(a);
            float e = 1f / (float)Math.Sqrt(c * c / (_sx * _sx) + s * s / (_sy * _sy));   // elip (bãi dẹt theo lối mòn)
            for (int k = 2; k < _amp.Length; k++)
                if (_amp[k] != 0f) e += _amp[k] * (float)Math.Sin(k * a + _phase[k]);
            return Radius * _scale * e;
        }

        /// <summary>Bán kính mép theo hướng điểm (x, y).</summary>
        public float EdgeAt(float x, float y) => EdgeAngle((float)Math.Atan2(y, x));

        /// <summary>Thân tròn cỡ `size` ở (x, y) nằm gọn trong mép bãi (chưa xét vật cản).</summary>
        public bool Inside(float x, float y, float size)
        {
            float r = EdgeAt(x, y) - size;
            return x * x + y * y <= r * r;
        }

        /// <summary>Xa hẳn mép bãi (đạn bay mất).</summary>
        public bool Beyond(float x, float y, float margin) => x * x + y * y > (MaxEdge + margin) * (MaxEdge + margin);

        // ------------------------------------------------------------------ vật cản

        /// <summary>Thân tròn cỡ `size` ở (x, y) chạm vật cản.</summary>
        public bool HitsObstacle(float x, float y, float size)
        {
            foreach (ArenaObstacle o in _obstacles)
            {
                float dx = x - o.X, dy = y - o.Y, c = o.Radius + size;
                if (dx * dx + dy * dy < c * c) return true;
            }
            return false;
        }

        /// <summary>
        /// Kéo về trong bãi: ra ngoài mép thì kéo vào theo bán kính; `solid` (đi bộ) thì còn đẩy ra khỏi vật cản (trượt theo vành đá).
        /// </summary>
        public void Clamp(ref float x, ref float y, float size, bool solid = true)
        {
            for (int pass = 0; pass < 3; pass++)
            {
                bool moved = false;
                float r = EdgeAt(x, y) - size, d2 = x * x + y * y;
                if (d2 > r * r)
                {
                    float d = (float)Math.Sqrt(d2);
                    x = x / d * r;
                    y = y / d * r;
                    moved = true;
                }
                if (!solid) return;
                if (PushOut(ref x, ref y, size)) moved = true;
                if (!moved) return;
            }
        }

        /// <summary>Đẩy thân tròn ra khỏi vật cản (không xét mép bãi). Trả về true nếu có đẩy.</summary>
        public bool PushOut(ref float x, ref float y, float size)
        {
            bool moved = false;
            foreach (ArenaObstacle o in _obstacles)
            {
                float dx = x - o.X, dy = y - o.Y, c = o.Radius + size, od2 = dx * dx + dy * dy;
                if (od2 >= c * c) continue;
                float od = (float)Math.Sqrt(od2);
                if (od < 1e-4f)
                {
                    dx = x >= 0f ? 1f : -1f;   // đứng đúng tâm đá: đẩy theo trục X (tất định)
                    dy = 0f;
                    od = 1f;
                }
                x = o.X + dx / od * c;
                y = o.Y + dy / od * c;
                moved = true;
            }
            return moved;
        }

        /// <summary>
        /// Đi bộ từ (x, y) theo hướng (dx, dy) (đơn vị): đá chắn phía trước thì bẻ hướng đi vòng theo vành đá. `prefer` (±1) chọn bên
        /// khi đá nằm ngay chính giữa đường (giữ cố định cho mỗi con để không lắc qua lắc lại).
        /// </summary>
        public void Avoid(float x, float y, float size, ref float dx, ref float dy, float prefer, float look = 1.4f)
        {
            if (_obstacles.Count == 0) return;
            float bestT = float.MaxValue;
            float tx = 0f, ty = 0f, w = 0f;
            foreach (ArenaObstacle o in _obstacles)
            {
                float vx = o.X - x, vy = o.Y - y;
                float c = o.Radius + size + 0.08f;
                float t = vx * dx + vy * dy;   // khoảng cách dọc đường đi tới ngang tâm đá
                if (t < -0.05f || t > look + c) continue;
                float ex = vx - t * dx, ey = vy - t * dy, e = (float)Math.Sqrt(ex * ex + ey * ey);
                if (e >= c || t >= bestT) continue;
                bestT = t;
                float cross = dx * vy - dy * vx;   // > 0: đá lệch bên trái đường → vòng sang phải
                float side = Math.Abs(cross) < 0.05f * c ? prefer : (cross > 0f ? -1f : 1f);
                float vl = (float)Math.Sqrt(vx * vx + vy * vy);
                if (vl < 1e-4f) continue;
                // hướng tiếp tuyến với vành đá về phía đã chọn
                tx = -vy / vl * side;
                ty = vx / vl * side;
                if (tx * dx + ty * dy < 0f)
                {
                    tx = -tx;
                    ty = -ty;
                }
                w = Clamp01((c - e) / c * 1.4f + 0.25f) * Clamp01(1.2f - Math.Max(0f, t - c) / look);
            }
            if (w <= 0f) return;
            float nx = dx * (1f - w) + tx * w, ny = dy * (1f - w) + ty * w;
            float nl = (float)Math.Sqrt(nx * nx + ny * ny);
            if (nl < 1e-4f) return;
            dx = nx / nl;
            dy = ny / nl;
        }

        /// <summary>Đi từ (x, y) theo hướng đơn vị (ux, uy) thì còn bao xa tới mép bãi hoặc vật cản (`solid`). Đường lao / tia báo trước.</summary>
        public float Chord(float x, float y, float ux, float uy, float size = 0f, bool solid = true)
        {
            const float step = 0.05f;
            float limit = MaxEdge * 2f + 2f, t = 0f;
            while (t < limit)
            {
                float px = x + ux * (t + step), py = y + uy * (t + step);
                if (!Inside(px, py, size) || (solid && HitsObstacle(px, py, size))) break;
                t += step;
            }
            return t;
        }

        // ------------------------------------------------------------------ nước

        /// <summary>Đứng ở (x, y) có lội nước không (Hồ Sương: mọi chỗ trừ doi cát).</summary>
        public float WaterAt(float x, float y)
        {
            if (!Shallow) return 0f;
            float dry = 0f;
            foreach (ArenaSandbar b in _bars)
            {
                float d = (float)Math.Sqrt((x - b.X) * (x - b.X) + (y - b.Y) * (y - b.Y));
                dry = Math.Max(dry, Clamp01((b.Radius - d) / 0.3f + 0.5f));
            }
            return 1f - dry;
        }

        /// <summary>Hệ số tốc độ đi bộ ở (x, y): 1 trên đất / doi cát, <see cref="WaterSpeed"/> trong nước cạn.</summary>
        public float SpeedAt(float x, float y) => 1f - (1f - WaterSpeed) * WaterAt(x, y);

        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }
}
