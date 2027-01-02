using System;
using System.Collections.Generic;
using System.Numerics;
using PawAI.Core;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    /// <summary>Không khí vườn lúc này (C# thuần): gió, mây, mưa, ướt, sương, vệt nắng, bướm, lá rơi. View chỉ đọc số này để vẽ.</summary>
    public sealed class AtmosphereLook
    {
        /// <summary>Sức gió 0..1 (shader: cỏ, lá, hoa lay mạnh / nhẹ).</summary>
        public float Wind;

        /// <summary>Đợt gió giật chạy qua vườn 0..1 (thấy cỏ rạp từng đợt).</summary>
        public float Gust;

        /// <summary>Mưa 0..1 (gợn mưa trên hồ / suối).</summary>
        public float Rain;

        /// <summary>Bề mặt ướt 0..1 (đất, đá, gỗ, lá sẫm màu + bóng lên; khô dần sau mưa).</summary>
        public float Wet;

        /// <summary>Mây che 0..1 (mảng bóng mây trên đất rộng / hẹp).</summary>
        public float Cloud;

        /// <summary>Độ đậm bóng mây trôi trên đất 0..0,6 (đêm / trời u ám hẳn thì gần 0: nắng đã yếu sẵn).</summary>
        public float CloudShadow;

        /// <summary>Mây trôi (m / giây).</summary>
        public float CloudSpeed;

        /// <summary>Sương xa (m): mưa thì sương dày, nhìn không xa.</summary>
        public float FogEnd;

        /// <summary>Vệt nắng xuyên tán cây 0..1 (sáng sớm / chiều tà trời quang rõ nhất, trưa nhạt, đêm / mưa tắt).</summary>
        public float Shafts;

        /// <summary>Bụi phấn hoa lấp lánh trong nắng 0..1.</summary>
        public float Motes;

        /// <summary>Số chuồn chuồn lượn trên mặt ao (16/12): ban ngày trời không mưa; trời u ám hẳn chỉ còn 1 con.</summary>
        public int Dragonflies;

        /// <summary>Số bướm đang bay (0 = ban đêm / mưa: bướm trốn đi).</summary>
        public int Butterflies;

        /// <summary>Số chim nhỏ ghé vườn (23/12): ban ngày trời không mưa; tối / mưa thì bay về tổ.</summary>
        public int Birds;

        /// <summary>Lá rơi (chiếc / giây cả vườn).</summary>
        public float LeafFall;

        /// <summary>Tuyết đang rơi 0..1 / tuyết phủ mặt đất, mái nhà, tán cây 0..1 (G112).</summary>
        public float SnowFall, SnowCover;

        /// <summary>Mùa xuân 0..1: cỏ non, cây trổ hoa, hoa nhỏ rải trong cỏ (shader `_PawAISeason`).</summary>
        public float Spring;

        /// <summary>Cánh hoa bay ngang khung hình (cánh / giây): chỉ mùa xuân lúc không mưa.</summary>
        public float Petals;

        /// <summary>Số chim én lượn (ban ngày mùa xuân, không mưa tuyết).</summary>
        public int Swallows;
    }

    /// <summary>
    /// Tính không khí vườn theo thời tiết + giờ (vườn sống động, C# thuần, tất định — không random, test được).
    /// Trời nắng: gió hiu hiu, vài đám mây trôi in bóng trên cỏ, vệt nắng sáng sớm / chiều tà, bướm bay quanh hoa.
    /// Nhiều mây: bóng mây to hơn, gió lên. Mưa phùn / mưa rào: gió mạnh + giật, mặt đất ướt sẫm + bóng, sương dày, bướm trốn.
    /// </summary>
    public static class Atmosphere
    {
        public const int MaxButterflies = 8;

        /// <param name="wetness">Độ ướt của vườn (WeatherService.WetnessNow: mưa ướt dần, tạnh khô dần).</param>
        /// <param name="night">0 = ngày .. 1 = đêm hẳn.</param>
        /// <param name="sunPitch">Độ cao mặt trời (độ): thấp = nắng xiên (vệt nắng rõ).</param>
        /// <summary>Chuồn chuồn tối đa trên mặt ao.</summary>
        public const int MaxDragonflies = 3;

        /// <summary>Chim nhỏ tối đa trong vườn.</summary>
        public const int MaxBirds = 4;

        /// <summary>Mùa xuân bướm đông gấp rưỡi.</summary>
        public const int SpringButterflies = MaxButterflies * 3 / 2;

        public const int MaxSwallows = 3;

        /// <param name="season">Mùa máy chủ định (G112). null = không theo mùa (màn đấu, công cụ).</param>
        public static AtmosphereLook Compute(WeatherNow w, float wetness, float night, float sunPitch, int maxButterflies = MaxButterflies, YearSeason? season = null)
        {
            float rain = w.Raining ? Clamp01(Math.Max(0.2f, w.Rain01)) : 0f;
            float cloud = Clamp01(w.Cloud01);
            night = Clamp01(night);
            float day = 1f - Smooth(0.2f, 0.7f, night);
            bool showers = w.Day == WeatherKind.Showers;

            var a = new AtmosphereLook();
            float baseWind = w.Day == WeatherKind.Showers ? 0.5f : w.Day == WeatherKind.Drizzle ? 0.42f : w.Day == WeatherKind.Cloudy ? 0.4f : 0.3f;
            a.Wind = Clamp01((baseWind + 0.12f * cloud + 0.3f * rain) * (1f - 0.3f * night));
            a.Gust = Clamp01(0.15f + 0.25f * cloud + rain * (showers ? 0.6f : 0.3f));
            a.Rain = rain;
            a.Wet = Clamp01(Math.Max(wetness, rain * 0.6f));
            a.Cloud = cloud;
            // bóng mây rõ nhất khi trời nửa nắng nửa mây; u ám / mưa thì nắng đã yếu, bóng mây nhạt; đêm tắt
            a.CloudShadow = day * Lerp(0.42f, 0.12f, Smooth(0.7f, 1f, Math.Max(cloud, rain)));
            a.CloudSpeed = 1.2f + 3.5f * a.Wind;
            a.FogEnd = Lerp(210f, 115f, Math.Max(rain, Smooth(0.75f, 1f, cloud) * 0.3f));
            // vệt nắng: nắng xiên (25–45°) rõ nhất, trưa (≥ 65°) còn chút. Mặt trời thấp hơn nữa thì vệt nắng gần nằm ngang,
            // camera nhìn từ trên xuống chỉ thấy 1 dải mờ vắt qua vườn: tắt dần (22/12)
            float slant = Smooth(14f, 25f, sunPitch) * (1f - 0.65f * Smooth(45f, 68f, sunPitch));
            float clear = 1f - Smooth(0.35f, 0.8f, cloud);
            a.Shafts = Clamp01(day * clear * slant * (1f - rain) * (w.Rainbow ? 1.2f : 1f));
            a.Motes = Clamp01(day * (1f - rain) * (0.35f + 0.65f * a.Shafts));
            bool butterflyTime = !w.Raining && day > 0.5f && rain <= 0f;
            a.Butterflies = butterflyTime ? (int)Math.Round(Lerp(maxButterflies, maxButterflies * 0.5f, cloud)) : 0;
            a.LeafFall = 0.12f + a.Wind * 0.5f + a.Gust * 0.5f;
            a.Dragonflies = butterflyTime && day > 0.7f ? (cloud > 0.85f ? 1 : MaxDragonflies) : 0;
            a.Birds = butterflyTime ? (cloud > 0.85f ? MaxBirds / 2 : MaxBirds) : 0;
            a.SnowCover = Clamp01(w.Snow01);
            if (w.Snowing || a.SnowCover > 0.05f)
            {
                // trời tuyết: gió lặng, bướm chuồn chuồn trốn, chim còn vài con, nhìn không xa; tuyết tan thì đất hơi ướt
                a.SnowFall = w.Snowing ? 1f : 0f;
                a.Wind *= 0.6f;
                a.Gust *= 0.5f;
                a.FogEnd = w.Snowing ? 135f : a.FogEnd;
                a.Butterflies = a.Dragonflies = 0;
                a.Birds = Math.Min(a.Birds, MaxBirds / 2);
                a.Motes = 0f;
                a.LeafFall *= 0.3f;
                if (!w.Snowing) a.Wet = Math.Max(a.Wet, 0.5f * (1f - a.SnowCover));
            }
            if (season == YearSeason.Spring)
            {
                a.Spring = 1f;
                a.Petals = (1f - rain) * (a.SnowFall > 0f ? 0.6f : 1.6f + 2.4f * a.Wind) * (1f - 0.35f * night);
                a.LeafFall *= 1.4f;
                a.Butterflies = a.Butterflies * 3 / 2;
                a.Motes = Clamp01(a.Motes * 1.3f);
                a.Swallows = butterflyTime && a.SnowCover < 0.3f ? MaxSwallows : 0;
            }
            return a;
        }

        /// <summary>Khói bếp nhà gỗ 0..1 theo giờ (23/12): sáng nấu ăn, trưa thoáng qua, chiều tối đỏ lửa nhất; mưa thì khói thưa.</summary>
        public static float ChimneySmoke(float hour, float rain = 0f)
        {
            float k = Math.Max(Window(hour, 5.4f, 6.3f, 7.8f, 9f), Math.Max(0.6f * Window(hour, 10.6f, 11.2f, 12.2f, 12.9f), Window(hour, 16.3f, 17.2f, 19.4f, 20.8f)));
            return Clamp01(k * (1f - 0.6f * Clamp01(rain)));
        }

        /// <summary>Sương trên mặt hồ 0..1 theo giờ: dày lúc tờ mờ sáng, nắng lên thì tan; mưa hoặc gió to thì không đọng được.</summary>
        public static float PondMist(float hour, float rain = 0f, float wind = 0.3f) =>
            Clamp01(Window(hour, 3.8f, 5.3f, 6.9f, 8.7f) * (1f - Clamp01(rain * 1.5f)) * (1f - 0.6f * Smooth(0.45f, 0.9f, wind)));

        /// <summary>0 ngoài khoảng, lên dần a→b, giữ 1 tới c, xuống dần tới d.</summary>
        private static float Window(float h, float a, float b, float c, float d) => Smooth(a, b, h) * (1f - Smooth(c, d, h));
    }

    /// <summary>
    /// Đường bay 1 con bướm (C# thuần): bay lượn chập chờn (vỗ cánh nhanh, nhấp nhô theo nhịp cánh, lạng sang 2 bên) tới 1 khóm hoa,
    /// đậu lại phơi cánh vài giây (cánh khép mở chậm), rồi bay sang khóm khác; bé chạy tới gần thì giật mình bay vụt lên.
    /// Hết giờ bướm (tối / mưa) thì bay cao lên rồi biến mất; có lại thì bay vào từ trên cao.
    /// </summary>
    public sealed class ButterflyFlight
    {
        public enum Mode { Flying = 0, Perched = 1, Leaving = 2, Gone = 3 }

        public Vector3 Pos;
        public Vector3 Vel;

        /// <summary>Hướng đầu (radian quanh trục đứng, 0 = +Z, π/2 = +X).</summary>
        public float Heading;

        /// <summary>Cánh: 0 = xòe phẳng, 1 = khép dựng đứng.</summary>
        public float Wing;

        public Mode State = Mode.Gone;

        /// <summary>Khóm hoa đang tới / đang đậu (-1 = bay lang thang).</summary>
        public int Target { get; private set; } = -1;

        private readonly Random _rng;
        private readonly Vector2 _min, _max;
        private readonly float _ground;
        private Vector3 _goal;
        private float _timer, _flap, _wob, _speed;

        /// <summary>`min` / `max` = vùng bay (mặt phẳng XZ, trong rào vườn), `ground` = độ cao mặt đất ở đó (vườn = 0).</summary>
        public ButterflyFlight(int seed, Vector2 min, Vector2 max, float ground = 0f)
        {
            _ground = ground;
            _rng = new Random(seed);
            _min = min;
            _max = max;
            _flap = (float)_rng.NextDouble() * 6.28f;
            _wob = (float)_rng.NextDouble() * 6.28f;
            _speed = 0.75f + (float)_rng.NextDouble() * 0.45f;
        }

        private float R(float a, float b) => a + (b - a) * (float)_rng.NextDouble();

        /// <param name="flowers">Đỉnh các khóm hoa (chỗ đậu).</param>
        /// <param name="pet">Chỗ bé (null = không có bé): bé tới gần chỗ bướm đậu thì bướm bay vụt đi.</param>
        /// <param name="allowed">Đang giờ bướm (ban ngày, không mưa).</param>
        public void Step(float dt, IReadOnlyList<Vector3> flowers, Vector3? pet, bool allowed)
        {
            if (dt <= 0f) return;
            dt = Math.Min(dt, 0.1f);
            if (!allowed && (State == Mode.Flying || State == Mode.Perched))
            {
                State = Mode.Leaving;
                Target = -1;
                float a = R(0f, 6.283f);
                _goal = Pos + new Vector3((float)Math.Cos(a) * 6f, 7f, (float)Math.Sin(a) * 6f);
            }
            if (allowed && State == Mode.Gone) Enter(flowers);
            switch (State)
            {
                case Mode.Gone:
                    return;
                case Mode.Perched:
                    _timer -= dt;
                    _flap += dt * 6.283f * 0.35f;
                    Wing = 0.55f + 0.4f * (float)Math.Sin(_flap);
                    Vel = Vector3.Zero;
                    bool startled = pet.HasValue && Flat(pet.Value - Pos) < 0.75f;
                    if (_timer <= 0f || startled) TakeOff(flowers, startled);
                    return;
            }

            // bay: vỗ cánh nhanh, thân nhấp nhô theo nhịp cánh, lạng 2 bên
            _flap += dt * 6.283f * (State == Mode.Leaving ? 10f : 8f);
            _wob += dt * 2.3f;
            Wing = 0.5f + 0.5f * (float)Math.Sin(_flap);
            Vector3 to = _goal - Pos;
            float flat = Flat(to);
            Vector3 dir = to.Length() > 1e-4f ? Vector3.Normalize(to) : Vector3.Zero;
            var side = new Vector3(-dir.Z, 0f, dir.X);
            if (side.LengthSquared() > 1e-6f) side = Vector3.Normalize(side);
            float arrive = State == Mode.Flying && Target >= 0 ? Clamp01(flat / 0.6f) : 1f;   // gần hoa thì bớt lạng, sà xuống
            Vector3 want = dir * _speed * (0.35f + 0.65f * arrive) * (State == Mode.Leaving ? 1.6f : 1f)
                         + side * ((float)Math.Sin(_wob * 1.7f) * 0.55f * arrive)
                         + new Vector3(0f, (float)Math.Cos(_flap) * 0.45f * arrive, 0f);
            Vel = Vector3.Lerp(Vel, want, Math.Min(1f, dt * 4f));
            Pos += Vel * dt;
            if (Vel.X * Vel.X + Vel.Z * Vel.Z > 0.0025f)
            {
                float h = (float)Math.Atan2(Vel.X, Vel.Z);
                Heading = AngleLerp(Heading, h, Math.Min(1f, dt * 8f));
            }
            if (State == Mode.Leaving)
            {
                if (Pos.Y > _goal.Y - 0.5f) State = Mode.Gone;
                return;
            }
            // giữ trong vườn
            if (Pos.X < _min.X || Pos.X > _max.X || Pos.Z < _min.Y || Pos.Z > _max.Y)
            {
                Pos.X = Clamp(Pos.X, _min.X, _max.X);
                Pos.Z = Clamp(Pos.Z, _min.Y, _max.Y);
                if (Target < 0) Wander();
            }
            if (Target >= 0 && (Target >= flowers.Count))
            {
                Target = -1;
                Wander();
            }
            if (Target >= 0 && to.Length() < 0.07f)
            {
                State = Mode.Perched;
                Pos = _goal;
                Vel = Vector3.Zero;
                _timer = R(1.8f, 5.5f);
                _flap = 0f;
                return;
            }
            if (Target < 0 && flat < 0.25f)
            {
                if (flowers != null && flowers.Count > 0 && _rng.NextDouble() < 0.7) PickFlower(flowers, -1);
                else Wander();
            }
            // bay bổng lên trên khi còn xa hoa (vòng cung), sà xuống lúc tới gần
            if (Target >= 0)
            {
                float lift = Math.Min(0.9f, flat * 0.3f);
                if (Pos.Y < _goal.Y + lift - 0.15f) Vel.Y += dt * 1.2f;
            }
        }

        private static float Flat(Vector3 v) => (float)Math.Sqrt(v.X * v.X + v.Z * v.Z);

        private static float AngleLerp(float a, float b, float t)
        {
            float d = b - a;
            while (d > Math.PI) d -= 2f * (float)Math.PI;
            while (d < -Math.PI) d += 2f * (float)Math.PI;
            return a + d * t;
        }

        /// <summary>Bay vào vườn từ trên cao.</summary>
        private void Enter(IReadOnlyList<Vector3> flowers)
        {
            State = Mode.Flying;
            Pos = new Vector3(R(_min.X, _max.X), _ground + 3.5f, R(_min.Y, _max.Y));
            Vel = new Vector3(0f, -0.3f, 0f);
            if (flowers != null && flowers.Count > 0) PickFlower(flowers, -1);
            else Wander();
        }

        private void TakeOff(IReadOnlyList<Vector3> flowers, bool startled)
        {
            State = Mode.Flying;
            int last = Target;
            Vel = new Vector3(R(-0.4f, 0.4f), startled ? 1.6f : 0.6f, R(-0.4f, 0.4f));
            if (flowers != null && flowers.Count > 1 && _rng.NextDouble() < 0.8) PickFlower(flowers, last, startled ? 2.5f : 0f);
            else Wander();
        }

        /// <summary>Chọn khóm hoa tiếp theo: ưu tiên khóm gần (≤ 5 m), không lặp lại khóm vừa đậu; giật mình thì chọn khóm xa hơn `minDist`.</summary>
        private void PickFlower(IReadOnlyList<Vector3> flowers, int avoid, float minDist = 0f)
        {
            int best = -1;
            for (int tries = 0; tries < 12; tries++)
            {
                int i = _rng.Next(flowers.Count);
                if (i == avoid && flowers.Count > 1) continue;
                float d = Flat(flowers[i] - Pos);
                if (d < minDist) continue;
                if (!Inside(flowers[i])) continue;
                best = i;
                if (d < 5f) break;
            }
            if (best < 0)
            {
                Wander();
                return;
            }
            Target = best;
            _goal = flowers[best] + new Vector3(0f, 0.03f, 0f);
        }

        private bool Inside(Vector3 p) => p.X >= _min.X && p.X <= _max.X && p.Z >= _min.Y && p.Z <= _max.Y;

        /// <summary>Bay lang thang tới 1 điểm trên bãi cỏ.</summary>
        private void Wander()
        {
            Target = -1;
            _goal = new Vector3(R(_min.X, _max.X), _ground + R(0.5f, 1.4f), R(_min.Y, _max.Y));
        }
    }

    /// <summary>
    /// Vệt sóng sau lưng bé đang bơi (C# thuần): bé đi tới đâu để lại vài điểm gợn sóng nhạt dần sau lưng (shader nước vẽ vòng sóng
    /// ở từng điểm), loang ra phía sau như con vật bơi thật.
    /// </summary>
    public sealed class WakeTrail
    {
        public const int Count = 3;

        /// <summary>Khoảng cách 2 điểm vệt sóng (m).</summary>
        public float Spacing = 0.3f;

        /// <summary>Mỗi điểm nhạt hẳn sau chừng này giây.</summary>
        public float Life = 2.2f;

        private readonly Vector3[] _pos = new Vector3[Count];
        private readonly float[] _str = new float[Count];
        private Vector3 _last;
        private bool _has;

        /// <param name="head">Chỗ bé (gợn sóng chính).</param>
        /// <param name="strength">Độ gợn chính 0..1 (0 = bé không ở dưới nước).</param>
        public void Step(float dt, Vector3 head, float strength)
        {
            for (int i = 0; i < Count; i++) _str[i] = Math.Max(0f, _str[i] - dt / Life);
            if (strength <= 0.05f)
            {
                _has = false;
                return;
            }
            if (!_has)
            {
                _last = head;
                _has = true;
                return;
            }
            var d = new Vector2(head.X - _last.X, head.Z - _last.Z);
            if (d.Length() < Spacing) return;
            for (int i = Count - 1; i > 0; i--)
            {
                _pos[i] = _pos[i - 1];
                _str[i] = _str[i - 1];
            }
            _pos[0] = _last;
            _str[0] = Math.Min(1f, strength) * 0.85f;
            _last = head;
        }

        /// <summary>Điểm vệt sóng thứ i: (x, y, z, độ gợn).</summary>
        public Vector4 Get(int i) => i < 0 || i >= Count ? Vector4.Zero : new Vector4(_pos[i], _str[i]);

        public void Clear()
        {
            for (int i = 0; i < Count; i++) _str[i] = 0f;
            _has = false;
        }
    }

    /// <summary>1 chiếc lá / cánh hoa bay theo gió (C# thuần).</summary>
    public struct DriftLeaf
    {
        public enum Mode { Falling = 0, Floating = 1, Resting = 2, Dead = 3 }

        public Vector3 Pos, Vel;

        /// <summary>Góc lật (độ): lá vừa rơi vừa lộn.</summary>
        public float Tumble, TumbleSpeed, Yaw;

        public float Age, Life;
        public Mode State;
        public int Seed;
    }

    /// <summary>
    /// Lá rơi theo gió (C# thuần): rơi chậm, lắc lư, bị gió thổi dạt đi; chạm đất thì nằm lại rồi mờ dần, rơi xuống hồ / suối thì nổi
    /// trên mặt nước, trôi theo gió + dòng chảy, dập dềnh theo sóng.
    /// </summary>
    public static class LeafPhysics
    {
        /// <param name="wind">Gió (m / giây, mặt phẳng ngang).</param>
        /// <param name="groundY">Độ cao mặt đất dưới lá.</param>
        /// <param name="waterY">Mặt nước dưới lá (null = không có nước).</param>
        /// <param name="flow">Dòng chảy ở đó (suối; hồ = 0).</param>
        public static void Step(ref DriftLeaf l, float dt, Vector3 wind, float groundY, float? waterY, Vector3 flow, float time)
        {
            if (l.State == DriftLeaf.Mode.Dead || dt <= 0f) return;
            dt = Math.Min(dt, 0.1f);
            l.Age += dt;
            if (l.Age >= l.Life)
            {
                l.State = DriftLeaf.Mode.Dead;
                return;
            }
            float phase = l.Seed * 0.37f;
            switch (l.State)
            {
                case DriftLeaf.Mode.Falling:
                {
                    // rơi chậm (lá như cánh diều) + lắc lư sang 2 bên + gió đẩy
                    float sway = (float)Math.Sin(time * 2.6f + phase) * 0.55f;
                    var target = new Vector3(wind.X + sway, -0.55f - 0.25f * (float)Math.Abs(Math.Cos(time * 2.6f + phase)), wind.Z + sway * 0.6f);
                    l.Vel = Vector3.Lerp(l.Vel, target, Math.Min(1f, dt * 2.5f));
                    l.Pos += l.Vel * dt;
                    l.Tumble += l.TumbleSpeed * dt;
                    l.Yaw += l.TumbleSpeed * 0.3f * dt;
                    if (waterY.HasValue && waterY.Value >= groundY && l.Pos.Y <= waterY.Value + 0.01f)
                    {
                        l.State = DriftLeaf.Mode.Floating;
                        l.Pos.Y = waterY.Value + 0.01f;
                        l.Vel = new Vector3(l.Vel.X * 0.3f, 0f, l.Vel.Z * 0.3f);
                        l.Life = Math.Max(l.Life, l.Age + 14f);   // nổi trôi lâu hơn
                    }
                    else if (l.Pos.Y <= groundY + 0.01f)
                    {
                        l.State = DriftLeaf.Mode.Resting;
                        l.Pos.Y = groundY + 0.01f;
                        l.Vel = Vector3.Zero;
                        l.Life = Math.Min(l.Life, l.Age + 6f);
                    }
                    break;
                }
                case DriftLeaf.Mode.Floating:
                {
                    var drift = new Vector3(wind.X * 0.12f + flow.X, 0f, wind.Z * 0.12f + flow.Z);
                    l.Vel = Vector3.Lerp(l.Vel, drift, Math.Min(1f, dt * 0.8f));
                    l.Pos += l.Vel * dt;
                    float wy = waterY ?? l.Pos.Y;
                    l.Pos.Y = wy + 0.01f + (float)Math.Sin(time * 1.6f + phase) * 0.006f;
                    l.Tumble = Lerp(l.Tumble, 0f, Math.Min(1f, dt * 3f));   // nằm phẳng trên mặt nước
                    l.Yaw += (float)Math.Sin(time * 0.4f + phase) * 8f * dt;
                    if (!waterY.HasValue || groundY > wy)   // trôi dạt vào bờ
                    {
                        l.State = DriftLeaf.Mode.Resting;
                        l.Life = Math.Min(l.Life, l.Age + 4f);
                    }
                    break;
                }
                case DriftLeaf.Mode.Resting:
                    l.Tumble = Lerp(l.Tumble, 0f, Math.Min(1f, dt * 4f));
                    break;
            }
        }

        /// <summary>Độ hiện 0..1 (mới rơi hiện dần, gần hết đời mờ dần).</summary>
        public static float Fade(in DriftLeaf l) => l.State == DriftLeaf.Mode.Dead ? 0f : Clamp01(l.Age / 0.4f) * Clamp01((l.Life - l.Age) / 1.5f);
    }
}
