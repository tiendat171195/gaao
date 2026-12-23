using System;
using System.Collections.Generic;
using System.Numerics;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    /// <summary>
    /// Sen nở theo giờ (Dat 16/12: "sen nở theo ngày"): như sen thật, bông hé từ tờ mờ sáng, nở xòe hẳn lúc sáng,
    /// đầu giờ chiều khép dần, chiều tối khép lại thành nụ, đêm khép. Mưa thì bông khép bớt.
    /// </summary>
    public static class LotusBloom
    {
        /// <summary>Số mức nở dựng sẵn lưới (0 = khép .. Steps - 1 = nở xòe).</summary>
        public const int Steps = 6;

        /// <param name="hour">Giờ trong ngày 0..24.</param>
        /// <param name="rain">Mưa 0..1.</param>
        /// <returns>0 = khép thành nụ .. 1 = nở xòe.</returns>
        public static float Openness(float hour, float rain = 0f)
        {
            hour = ((hour % 24f) + 24f) % 24f;
            float opening = Smooth(5.3f, 8.8f, hour);
            float closing = 1f - Smooth(13.8f, 17.6f, hour);
            float o = Math.Min(opening, closing);
            return Clamp01(o * (1f - 0.45f * Clamp01(rain)));
        }

        /// <summary>Mức lưới dựng sẵn gần nhất với độ nở `open`.</summary>
        public static int Step(float open) => (int)Math.Round(Clamp01(open) * (Steps - 1));

        /// <summary>Độ nở của mức lưới `step`.</summary>
        public static float OpenOf(int step) => Clamp01(step / (float)(Steps - 1));
    }

    /// <summary>Chỗ bé vọc nước: bé đứng ở Stand (bờ khô), thò chân khều mặt nước ở Water.</summary>
    public sealed class WaterSpot
    {
        public Vector2 Stand, Water;

        /// <summary>true = bờ suối, false = bờ ao sen.</summary>
        public bool Stream;

        /// <summary>Độ cao mặt nước chỗ Water.</summary>
        public float Surface;

        /// <summary>Bờ suối lội được (16/12 tối): bước xuống ở WadeIn, lội tới WadeTo, lên bờ ở WadeOut (<see cref="WaterPlay.WadePath"/>).</summary>
        public bool CanWade;
        public Vector2 WadeIn, WadeTo, WadeOut;
    }

    /// <summary>
    /// Chỗ bé ra vọc nước (Dat 16/12: "bé có thể vọc nước ở cả dòng suối lẫn ao sen"): dọc 2 bờ suối (trừ ngay thác) + quanh bờ ao,
    /// ưu tiên cạnh khóm sen. Chỗ đứng phải là bờ khô, không quá dốc, không vướng đá / cây, và mặt nước thấp hơn chân bé không quá 35 cm
    /// (thò chân với tới). C# thuần, có test.
    /// </summary>
    public static class WaterPlay
    {
        public const float Reach = 0.35f;

        public static List<WaterSpot> Spots(GardenTerrain t, IReadOnlyList<SceneryItem> items)
        {
            var o = new List<WaterSpot>();
            if (t == null) return o;
            // bờ suối
            float len = t.StreamLength;
            for (float a = 0.8f; a < len - 0.3f; a += 0.6f)
            {
                if (Math.Abs(a - t.CascadeAlong) < 0.7f) continue;   // ngay mép thác: dốc + nước xiết
                Vector2 p = PolylinePoint(t.Stream, a, out Vector2 dir);
                if (t.Pond.Contains(p) || t.Pond.Contains(PolylinePoint(t.Stream, Math.Min(len, a + 0.5f), out _))) continue;   // cửa suối: tính là bờ ao
                var n = new Vector2(-dir.Y, dir.X);
                if (n.LengthSquared() < 1e-6f) continue;
                n = Vector2.Normalize(n);
                float half = t.StreamHalf(a);
                for (int side = -1; side <= 1; side += 2)
                {
                    Vector2 stand = p + n * (side * (half + 0.3f));
                    Vector2 water = p + n * (side * half * 0.62f);   // mép nước gần bờ: chân bé với tới (~0,4 m)
                    if (!t.InStream(water, out float surface)) continue;
                    if (Ok(t, items, stand, surface)) o.Add(new WaterSpot { Stand = stand, Water = water, Stream = true, Surface = surface });
                }
            }
            // bờ ao: cạnh từng khóm sen + vài chỗ đều quanh ao
            var angles = new List<float>();
            if (items != null)
                foreach (SceneryItem it in items)
                    if (it.Kind == PropKind.Lotus)
                    {
                        Vector2 d = new Vector2(it.Pos.X, it.Pos.Z) - t.Pond.Center;
                        if (d.LengthSquared() > 1e-4f) angles.Add((float)Math.Atan2(d.Y, d.X));
                    }
            for (int k = 0; k < 8; k++) angles.Add(k * 2f * (float)Math.PI / 8f + 0.2f);
            foreach (float ang in angles)
            {
                Vector2 stand = t.Pond.ShorePoint(ang, 0.26f);
                Vector2 water = t.Pond.ShorePoint(ang, -0.14f);
                if (!t.Pond.Contains(water)) continue;
                bool near = false;
                foreach (WaterSpot s in o)
                    if (!s.Stream && Vector2.Distance(s.Stand, stand) < 0.6f) { near = true; break; }
                if (near) continue;
                if (Ok(t, items, stand, t.WaterLevel)) o.Add(new WaterSpot { Stand = stand, Water = water, Stream = false, Surface = t.WaterLevel });
            }
            foreach (WaterSpot s in o)
                if (s.Stream && WadePath(t, s, items, out Vector2 wi, out Vector2 wt, out Vector2 wo))
                {
                    s.CanWade = true;
                    s.WadeIn = wi;
                    s.WadeTo = wt;
                    s.WadeOut = wo;
                }
            return o;
        }

        /// <summary>Đoạn suối bé lội dọc theo (m).</summary>
        public const float WadeLength = 1.3f;

        /// <summary>
        /// Lội suối (Dat 16/12 tối: "suối thì bé chưa đi lên chơi được"): từ chỗ vọc nước bờ suối `s`, bé bước xuống giữa dòng ở `enter`,
        /// lội xuôi (hoặc ngược) dòng ~1,3 m tới `end`, rồi lên bờ khô ở `exit` rũ nước. Tránh mép thác (dốc + xiết) và cửa suối (đã là hồ),
        /// lòng suối dọc đoạn lội không dốc quá. false = chỗ này không lội được (vd bờ ao, sát thác).
        /// </summary>
        public static bool WadePath(GardenTerrain t, WaterSpot s, IReadOnlyList<SceneryItem> items, out Vector2 enter, out Vector2 end, out Vector2 exit)
        {
            enter = end = exit = default;
            if (t == null || s == null || !s.Stream) return false;
            float len = t.StreamLength;
            PolylineDistance(t.Stream, s.Water, out float at);
            for (int pass = 0; pass < 2; pass++)
            {
                float to = at + (pass == 0 ? WadeLength : -WadeLength);   // ưu tiên lội xuôi dòng
                if (to < 0.5f || to > len - 0.2f) continue;
                if (!WadeOk(t, Math.Min(at, to), Math.Max(at, to))) continue;
                enter = PolylinePoint(t.Stream, at, out _);
                end = PolylinePoint(t.Stream, to, out Vector2 dir);
                var n = new Vector2(-dir.Y, dir.X);
                if (n.LengthSquared() < 1e-6f) continue;
                n = Vector2.Normalize(n);
                float half = t.StreamHalf(to);
                // lên bờ cùng phía với chỗ vừa vọc (bé quen đường), không được thì bờ bên kia
                float sideOfSpot = Vector2.Dot(s.Stand - enter, n) >= 0f ? 1f : -1f;
                foreach (float side in new[] { sideOfSpot, -sideOfSpot })
                {
                    Vector2 q = end + n * (side * (half + 0.35f));
                    if (!t.InStream(end, out float surface)) break;
                    if (Ok(t, items, q, surface)) { exit = q; return true; }
                }
            }
            return false;
        }

        private static bool WadeOk(GardenTerrain t, float a0, float a1)
        {
            float prev = float.NaN;
            for (float a = a0; a <= a1 + 1e-3f; a += 0.1f)
            {
                if (Math.Abs(a - t.CascadeAlong) < 0.75f) return false;   // mép thác
                Vector2 p = PolylinePoint(t.Stream, a, out _);
                if (t.Pond.Contains(p)) return false;                     // cửa suối: đã là hồ
                if (!t.InStream(p, out _)) return false;
                if (GardenTerrain.OnBridge(p, 0.3f)) return false;        // gầm cầu gỗ: thấp, bé không chui
                float h = t.HeightAt(p);
                if (!float.IsNaN(prev) && Math.Abs(h - prev) > 0.06f) return false;   // bậc đá / dốc gắt trong lòng suối
                prev = h;
            }
            return true;
        }

        private static bool Ok(GardenTerrain t, IReadOnlyList<SceneryItem> items, Vector2 stand, float surface)
        {
            if (!t.Layout.Contains(stand, 0.4f)) return false;
            if (t.WaterSurface(stand, out _)) return false;
            if (GardenTerrain.OnBridge(stand, 0.35f)) return false;       // chân cầu
            float h = t.HeightAt(stand);
            if (h - surface > Reach || h - surface < -0.05f) return false;
            if (t.SlopeDeg(stand) > 24f) return false;
            if (items != null)
                foreach (SceneryItem it in items)
                {
                    if (it.Block <= 0f) continue;
                    if (Vector2.Distance(stand, new Vector2(it.Pos.X, it.Pos.Z)) < it.Block + 0.3f) return false;
                }
            return true;
        }

        /// <summary>
        /// Chọn 1 chỗ vọc nước gần bé: `roll` 0..1 chọn suối (&lt; 0,5) hay ao (không có loại đó thì lấy loại kia), `jitter` 0..1 xáo thứ tự
        /// (chỗ gần hơn dễ được chọn hơn, không phải lúc nào cũng chỗ gần nhất). null = không có chỗ nào.
        /// </summary>
        public static WaterSpot Pick(IReadOnlyList<WaterSpot> spots, Vector2 from, double roll, double jitter)
        {
            if (spots == null || spots.Count == 0) return null;
            bool wantStream = roll < 0.5;
            bool any = false;
            foreach (WaterSpot s in spots)
                if (s.Stream == wantStream) { any = true; break; }
            if (!any) wantStream = !wantStream;
            WaterSpot best = null;
            float bestScore = float.MaxValue;
            int salt = (int)(jitter * 9973.0);
            for (int i = 0; i < spots.Count; i++)
            {
                WaterSpot s = spots[i];
                if (s.Stream != wantStream) continue;
                float score = Vector2.Distance(from, s.Stand) + Rand(i, salt, 613) * 4f;
                if (score < bestScore)
                {
                    bestScore = score;
                    best = s;
                }
            }
            return best;
        }
    }

    /// <summary>
    /// Đường bay 1 con chuồn chuồn trên mặt ao (Dat 16/12: "có chuồn chuồn bay trên mặt hồ"), C# thuần: đứng khựng giữa không
    /// (cánh rung), rồi vụt thẳng sang chỗ khác thật nhanh, thỉnh thoảng sà xuống chấm đuôi xuống mặt nước (gợn tròn), đậu lên nụ sen /
    /// ngọn cỏ nến xòe cánh phẳng. Bé tới gần thì vụt đi. Hết giờ (tối / mưa) thì bay cao đi mất.
    /// </summary>
    public sealed class DragonflyFlight
    {
        public enum Mode { Hover = 0, Dart = 1, Dip = 2, Perched = 3, Leaving = 4, Gone = 5 }

        public Vector3 Pos;

        /// <summary>Hướng đầu (radian quanh trục đứng, 0 = +Z, π/2 = +X).</summary>
        public float Heading;

        /// <summary>Chúc đầu / ngóc đầu (radian, dương = chúc xuống).</summary>
        public float Pitch;

        /// <summary>Cánh: -1..1 nhịp rung (đậu thì 0: xòe phẳng đứng yên).</summary>
        public float Wing;

        public Mode State = Mode.Gone;

        /// <summary>Khung hình vừa chấm đuôi xuống nước (bên vẽ làm gợn tròn ở Pos).</summary>
        public bool Dipped { get; private set; }

        /// <summary>Chỗ đậu đang tới / đang đậu (-1 = không).</summary>
        public int Perch { get; private set; } = -1;

        private readonly Random _rng;
        private readonly Vector2 _center;
        private readonly float _radius, _level;
        private Vector3 _goal;
        private float _timer, _buzz, _drift, _speed;
        private bool _diving;

        /// <param name="center">Tâm ao (x, z).</param>
        /// <param name="radius">Bán kính vùng bay quanh tâm ao.</param>
        /// <param name="level">Độ cao mặt nước.</param>
        public DragonflyFlight(int seed, Vector2 center, float radius, float level)
        {
            _rng = new Random(seed);
            _center = center;
            _radius = Math.Max(0.5f, radius);
            _level = level;
            _buzz = (float)_rng.NextDouble() * 6.28f;
            _drift = (float)_rng.NextDouble() * 6.28f;
        }

        private float R(float a, float b) => a + (b - a) * (float)_rng.NextDouble();

        private Vector3 PointOverWater()
        {
            float a = R(0f, 6.2832f), r = _radius * (float)Math.Sqrt(R(0.05f, 1f));
            return new Vector3(_center.X + (float)Math.Cos(a) * r, _level + R(0.18f, 0.65f), _center.Y + (float)Math.Sin(a) * r);
        }

        /// <param name="perches">Chỗ đậu (đỉnh nụ sen, ngọn cỏ nến...).</param>
        /// <param name="pet">Chỗ bé (null = không có).</param>
        /// <param name="allowed">Đang giờ chuồn chuồn (ban ngày, không mưa).</param>
        public void Step(float dt, IReadOnlyList<Vector3> perches, Vector3? pet, bool allowed)
        {
            Dipped = false;
            if (dt <= 0f) return;
            dt = Math.Min(dt, 0.1f);
            if (!allowed && State != Mode.Gone && State != Mode.Leaving)
            {
                State = Mode.Leaving;
                Perch = -1;
                float a = R(0f, 6.2832f);
                _goal = Pos + new Vector3((float)Math.Cos(a) * 7f, 6f, (float)Math.Sin(a) * 7f);
                _speed = 2.6f;
            }
            if (allowed && State == Mode.Gone) Enter();
            if (State == Mode.Gone) return;

            bool startled = pet.HasValue && Flat(pet.Value - Pos) < 0.85f && Pos.Y - pet.Value.Y < 1.1f;
            switch (State)
            {
                case Mode.Perched:
                    Wing = 0f;
                    Pitch = Approach(Pitch, 0f, dt * 3f);
                    _timer -= dt;
                    if (_timer <= 0f || startled) StartDart(PointOverWater(), startled ? 3.2f : R(2.1f, 2.8f));
                    return;
                case Mode.Hover:
                    Buzz(dt);
                    _drift += dt * 3.1f;
                    // khựng giữa không: chỉ chao rất nhẹ quanh chỗ dừng
                    Pos = Vector3.Lerp(Pos, _goal + new Vector3((float)Math.Sin(_drift) * 0.012f, (float)Math.Sin(_drift * 1.7f) * 0.01f, (float)Math.Cos(_drift * 1.3f) * 0.012f), Math.Min(1f, dt * 6f));
                    Pitch = Approach(Pitch, 0f, dt * 3f);
                    _timer -= dt;
                    if (startled) StartDart(PointOverWater(), 3.2f);
                    else if (_timer <= 0f) Decide(perches);
                    return;
                case Mode.Dip:
                    Buzz(dt);
                    if (_diving)
                    {
                        Move(_goal, 1.1f, dt);
                        if (Vector3.Distance(Pos, _goal) < 0.01f)
                        {
                            _diving = false;
                            Dipped = true;   // chấm đuôi xuống nước
                            _goal = Pos + new Vector3(0f, R(0.2f, 0.4f), 0f);
                        }
                    }
                    else
                    {
                        Move(_goal, 1.4f, dt);
                        if (Vector3.Distance(Pos, _goal) < 0.02f) Hover();
                    }
                    return;
                case Mode.Dart:
                case Mode.Leaving:
                    Buzz(dt);
                    Move(_goal, _speed, dt);
                    if (State == Mode.Leaving)
                    {
                        if (Pos.Y > _goal.Y - 0.4f) State = Mode.Gone;
                        return;
                    }
                    if (Vector3.Distance(Pos, _goal) < 0.03f)
                    {
                        if (Perch >= 0 && perches != null && Perch < perches.Count)
                        {
                            State = Mode.Perched;
                            Pos = _goal;
                            _timer = R(3f, 9f);
                        }
                        else
                        {
                            Perch = -1;
                            Hover();
                        }
                    }
                    return;
            }
        }

        private void Enter()
        {
            float a = R(0f, 6.2832f);
            Pos = new Vector3(_center.X + (float)Math.Cos(a) * (_radius + 3f), _level + 2.2f, _center.Y + (float)Math.Sin(a) * (_radius + 3f));
            Heading = (float)Math.Atan2(_center.X - Pos.X, _center.Y - Pos.Z);
            StartDart(PointOverWater(), 2.4f);
        }

        private void Decide(IReadOnlyList<Vector3> perches)
        {
            double r = _rng.NextDouble();
            if (r < 0.18)
            {
                State = Mode.Dip;
                _diving = true;
                _goal = new Vector3(Pos.X + R(-0.15f, 0.15f), _level + 0.012f, Pos.Z + R(-0.15f, 0.15f));
                if (Flat(new Vector3(_goal.X - _center.X, 0f, _goal.Z - _center.Y)) > _radius) _goal = new Vector3(_center.X, _level + 0.012f, _center.Y);
                return;
            }
            if (r < 0.36 && perches != null && perches.Count > 0)
            {
                int i = _rng.Next(perches.Count);
                Vector3 p = perches[i];
                if (Flat(new Vector3(p.X - _center.X, 0f, p.Z - _center.Y)) < _radius + 1f)
                {
                    StartDart(p, R(1.6f, 2.2f));
                    Perch = i;
                    return;
                }
            }
            // vụt sang chỗ mới (không quá xa: chuồn chuồn hay lượn quanh 1 khoảng)
            Vector3 g = PointOverWater();
            Vector3 d = g - Pos;
            if (Flat(d) > 2.6f) g = Pos + d * (2.6f / Flat(d));
            g.Y = Clamp(g.Y, _level + 0.15f, _level + 0.7f);
            if (Flat(new Vector3(g.X - _center.X, 0f, g.Z - _center.Y)) > _radius) g = PointOverWater();
            StartDart(g, R(2f, 3f));
        }

        private void StartDart(Vector3 goal, float speed)
        {
            State = Mode.Dart;
            Perch = -1;
            _goal = goal;
            _speed = speed;
        }

        private void Hover()
        {
            State = Mode.Hover;
            _goal = Pos;
            _timer = R(0.5f, 2.2f);
        }

        private void Buzz(float dt)
        {
            _buzz += dt * 6.2832f * 28f;   // cánh rung ~28 lần / giây (vẽ ra thành vệt mờ)
            Wing = (float)Math.Sin(_buzz);
        }

        /// <summary>Lao thẳng tới `goal` (tăng tốc nhanh, phanh gấp lúc tới), quay đầu theo hướng bay.</summary>
        private void Move(Vector3 goal, float speed, float dt)
        {
            Vector3 to = goal - Pos;
            float dist = to.Length();
            if (dist < 1e-4f) return;
            float step = Math.Min(dist, speed * Math.Min(1f, 0.25f + dist * 2.5f) * dt);
            Pos += to / dist * step;
            if (Flat(to) > 0.02f)
            {
                float h = (float)Math.Atan2(to.X, to.Z);
                Heading = AngleTo(Heading, h, Math.Min(1f, dt * 14f));
            }
            Pitch = Approach(Pitch, Clamp(-to.Y / Math.Max(0.05f, dist), -0.5f, 0.5f) * 0.6f, dt * 6f);
            if (Pos.Y < _level + 0.008f) Pos.Y = _level + 0.008f;
        }

        private static float Flat(Vector3 v) => (float)Math.Sqrt(v.X * v.X + v.Z * v.Z);

        private static float Approach(float a, float b, float step) => a < b ? Math.Min(b, a + step) : Math.Max(b, a - step);

        private static float AngleTo(float a, float b, float t)
        {
            float d = b - a;
            while (d > Math.PI) d -= 2f * (float)Math.PI;
            while (d < -Math.PI) d += 2f * (float)Math.PI;
            return a + d * t;
        }
    }
}
