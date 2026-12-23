using System;
using System.Collections.Generic;
using System.Numerics;

namespace PawAI.Garden.Scenery
{
    /// <summary>1 con cá koi trong hồ sen: chỗ đang bơi, hướng đầu, dáng uốn mình. Vẽ ở GardenKoi.</summary>
    public sealed class Koi
    {
        public enum Mode { Cruise = 0, Rest = 1, Rise = 2, Greet = 3, Flee = 4 }

        public Vector2 Pos;

        /// <summary>Hướng đầu (radian, 0 = +Z, π/2 = +X).</summary>
        public float Heading;

        /// <summary>Tốc độ (m/giây), độ sâu dưới mặt nước (m), pha quẫy đuôi (radian), độ uốn mình (radian, dương = cong về phía đang rẽ).</summary>
        public float Speed, Depth, Phase, Bend;

        /// <summary>Dài thân (m), ô màu trong ảnh Koi.png (0..3).</summary>
        public float Length;
        public int Kind;
        public Mode State;

        internal float Until, WantDepth = 0.2f, Wander, WanderIn, NextRise;
        internal Vector2 Goal;
        internal bool Gulped;

        public Vector2 Forward => new Vector2((float)Math.Sin(Heading), (float)Math.Cos(Heading));
    }

    /// <summary>
    /// Đàn cá koi trong hồ sen (23/12, vườn yên bình hơn): lượn chậm quanh hồ theo đàn, lúc đứng im quạt vây, lúc ngoi lên đớp mặt nước (gợn 1 vòng).
    /// Bé ngồi yên bên bờ thì cá tò mò bơi lại gần; bé xuống tắm / quẫy nước thì tản ra xa. Đêm: lặn sâu hơn, bơi chậm.
    /// C# thuần, tất định theo seed: luôn ở trong lòng hồ đủ sâu, tránh đá chìm + gốc sen.
    /// </summary>
    public sealed class KoiPond
    {
        /// <summary>Nước nông hơn mức này thì cá không vào (m).</summary>
        public const float MinWater = 0.3f;

        public const float CruiseSpeed = 0.22f, FleeSpeed = 1.05f;

        /// <summary>Bé đứng yên bao lâu (giây) bên bờ thì cá mới dám lại gần.</summary>
        public const float CalmSeconds = 3f;

        private readonly IPondWater _water;
        private readonly SceneryRng _rnd;
        private readonly List<Koi> _fish = new List<Koi>();
        private readonly List<Vector3> _stones = new List<Vector3>();   // x, z, bán kính vật chìm phải tránh
        private Vector2? _petWas;
        private float _petStill;

        public IReadOnlyList<Koi> Fish => _fish;

        /// <summary>Chỗ cá vừa đớp mặt nước trong bước này (bên vẽ làm gợn tròn).</summary>
        public readonly List<Vector2> Gulps = new List<Vector2>();

        public KoiPond(IPondWater water, IReadOnlyList<SceneryItem> items, int count, int seed = 77)
        {
            _water = water;
            _rnd = new SceneryRng(seed);
            PondShape pond = water.Shape;
            if (items != null)
                foreach (SceneryItem it in items)
                {
                    var q = new Vector2(it.Pos.X, it.Pos.Z);
                    if (!pond.Contains(q)) continue;
                    if (it.Kind == PropKind.Rock) _stones.Add(new Vector3(q.X, q.Y, Math.Max(it.Size.X, it.Size.Z) * 0.5f));
                    else if (it.Kind == PropKind.Lotus) _stones.Add(new Vector3(q.X, q.Y, 0.16f * it.Scale));
                    else if (it.Kind == PropKind.Reeds) _stones.Add(new Vector3(q.X, q.Y, 0.25f * it.Scale));
                }
            for (int i = 0; i < count; i++)
            {
                Vector2 at = pond.Center;
                for (int k = 0; k < 40; k++)
                {
                    float a = _rnd.Range(0f, 6.283f), r = _rnd.Range(0.2f, 0.7f) * pond.Radius0;
                    Vector2 q = pond.Center + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * r;
                    if (Room(q) <= 0f) continue;
                    at = q;
                    break;
                }
                _fish.Add(new Koi
                {
                    Pos = at, Heading = _rnd.Range(0f, 6.283f), Speed = CruiseSpeed, Depth = 0.2f, Phase = _rnd.Range(0f, 6f), Kind = i % 4,
                    Length = _rnd.Range(0.42f, 0.56f), Until = _rnd.Range(3f, 9f), NextRise = _rnd.Range(6f, 30f), WantDepth = _rnd.Range(0.1f, 0.32f),
                });
            }
        }

        /// <summary>Còn cách chỗ không bơi được bao xa (ước chừng, m): âm = nước quá nông / ngoài hồ / trong đá.</summary>
        public float Room(Vector2 p)
        {
            Vector2 d = p - _water.Shape.Center;
            float r = d.Length();
            float shore = _water.Shape.ShoreRadius((float)Math.Atan2(d.Y, d.X)) - r - 0.22f;
            float room = Math.Min(shore, (_water.DepthAt(p) - MinWater) * 1.4f);
            foreach (Vector3 s in _stones) room = Math.Min(room, Vector2.Distance(p, new Vector2(s.X, s.Y)) - s.Z - 0.1f);
            return room;
        }

        /// <summary>Nước động mạnh ở `at` (bé té nước, quẫy): cá trong bán kính đó giật mình lặn ra xa.</summary>
        public void Startle(Vector2 at, float radius)
        {
            foreach (Koi k in _fish)
            {
                if (Vector2.Distance(k.Pos, at) > radius) continue;
                k.State = Koi.Mode.Flee;
                k.Until = _rnd.Range(1.2f, 2.2f);
                k.Goal = Away(at);
            }
        }

        private Vector2 Away(Vector2 from)
        {
            Vector2 c = _water.Shape.Center, d = c - from;
            d = d.LengthSquared() > 1e-4f ? Vector2.Normalize(d) : Vector2.UnitX;
            float a = _rnd.Range(-0.7f, 0.7f), cs = (float)Math.Cos(a), sn = (float)Math.Sin(a);
            return c + new Vector2(d.X * cs - d.Y * sn, d.X * sn + d.Y * cs) * (_water.Shape.Radius0 * 0.62f);
        }

        /// <param name="pet">Chỗ bé (x, z), null = không có bé.</param>
        /// <param name="night">0 = ngày, 1 = đêm.</param>
        /// <param name="rain">Mưa 0..1: cá hay ngoi lên đớp hơn.</param>
        /// <param name="dry">Bé đang ở trên cầu gỗ giữa mặt nước chứ không bơi: cá không sợ, bé ngồi yên thì cá tụ lại dưới chân cầu.</param>
        public void Step(float dt, Vector2? pet, float night = 0f, float rain = 0f, bool dry = false)
        {
            Gulps.Clear();
            if (dt <= 0f) return;
            dt = Math.Min(dt, 0.1f);
            PondShape pond = _water.Shape;
            bool swim = false, calm = false;
            Vector2 near = default;
            if (pet.HasValue)
            {
                float moved = _petWas.HasValue ? Vector2.Distance(_petWas.Value, pet.Value) / dt : 0f;
                _petStill = moved < 0.12f ? _petStill + dt : 0f;
                swim = !dry && pond.Contains(pet.Value);
                Vector2 d = pet.Value - pond.Center;
                float ang = (float)Math.Atan2(d.Y, d.X), gap = d.Length() - pond.ShoreRadius(ang);
                calm = !swim && gap < 1.1f && _petStill > CalmSeconds;
                if (calm && dry && gap < 0f)   // quanh chân cầu, chếch ra phía giữa ao
                {
                    Vector2 inward = d.LengthSquared() > 1e-4f ? -Vector2.Normalize(d) : Vector2.UnitX;
                    for (float r = 0.75f; r < 2f; r += 0.15f)
                        if (Room(near = pet.Value + inward * r) > 0.12f) break;
                }
                else if (calm)   // chỗ nước đủ sâu gần bé nhất
                    for (float inward = 0.2f; inward < pond.Radius0; inward += 0.1f)
                    {
                        near = pond.ShorePoint(ang, -inward);
                        if (Room(near) > 0.12f) break;
                    }
            }
            else _petStill = 0f;
            _petWas = pet;

            for (int i = 0; i < _fish.Count; i++) StepOne(_fish[i], i, dt, pet, swim, calm, near, night, rain);
        }

        private void StepOne(Koi k, int index, float dt, Vector2? pet, bool swim, bool calm, Vector2 near, float night, float rain)
        {
            PondShape pond = _water.Shape;
            k.Until -= dt;
            k.NextRise -= dt * (1f + 1.5f * rain) * (1f - 0.7f * night);
            // đổi ý
            if (swim && k.State != Koi.Mode.Flee && Vector2.Distance(pet.Value, k.Pos) < 1.7f)
            {
                k.State = Koi.Mode.Flee;
                k.Until = _rnd.Range(1.4f, 2.6f);
                k.Goal = Away(pet.Value);
            }
            else if (calm && k.State != Koi.Mode.Flee && k.State != Koi.Mode.Rise && k.State != Koi.Mode.Greet)
            {
                k.State = Koi.Mode.Greet;
                k.Until = _rnd.Range(9f, 16f);
            }
            else if (k.State == Koi.Mode.Greet && !calm) Cruise(k);
            else if (k.NextRise <= 0f && (k.State == Koi.Mode.Cruise || k.State == Koi.Mode.Greet || k.State == Koi.Mode.Rest))
            {
                k.State = Koi.Mode.Rise;
                k.Until = 2.6f;
                k.Gulped = false;
                k.NextRise = _rnd.Range(14f, 34f);
            }
            else if (k.Until <= 0f)
            {
                if (k.State == Koi.Mode.Cruise && _rnd.Chance(0.35f + 0.3f * night))
                {
                    k.State = Koi.Mode.Rest;
                    k.Until = _rnd.Range(2f, 6f);
                }
                else Cruise(k);
            }

            // muốn đi hướng nào, nhanh chừng nào
            float speed = CruiseSpeed * (1f - 0.45f * night), turn = 1.1f, depth = k.WantDepth + 0.14f * night;
            k.WanderIn -= dt;
            if (k.WanderIn <= 0f)
            {
                k.WanderIn = _rnd.Range(1.2f, 3.2f);
                k.Wander = _rnd.Range(-0.75f, 0.75f);
            }
            Vector2 f = k.Forward, want = f + new Vector2(f.Y, -f.X) * k.Wander;
            switch (k.State)
            {
                case Koi.Mode.Rest: speed *= 0.18f; break;
                case Koi.Mode.Rise:
                    speed *= 0.55f;
                    depth = k.Until > 0.9f ? 0.015f : k.WantDepth;
                    if (!k.Gulped && k.Depth < 0.04f)
                    {
                        k.Gulped = true;
                        Gulps.Add(k.Pos + f * (k.Length * 0.45f));
                    }
                    break;
                case Koi.Mode.Greet:
                {
                    // mỗi con 1 chỗ quanh điểm gần bé: đầu hướng vào bé, không chen nhau
                    float a = index * 1.9f + (float)Math.Sin(k.Phase * 0.03f) * 0.5f;
                    Vector2 spot = near + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * (0.22f + 0.16f * (index % 3));
                    Vector2 d = spot - k.Pos;
                    float far = d.Length();
                    want = far > 0.3f || !pet.HasValue ? d : pet.Value - k.Pos;
                    speed = far > 0.3f ? 0.34f : 0.05f;
                    depth = 0.07f;
                    turn = 1.8f;
                    break;
                }
                case Koi.Mode.Flee:
                    want = k.Goal - k.Pos;
                    speed = FleeSpeed * Math.Max(0.35f, Math.Min(1f, k.Until / 1.2f));
                    depth = 0.42f;
                    turn = 5.5f;
                    break;
            }
            want = want.LengthSquared() > 1e-6f ? Vector2.Normalize(want) : f;
            // giữ khoảng cách với cá khác, bơi hơi theo đàn
            Vector2 push = default, flock = default;
            foreach (Koi o in _fish)
            {
                if (o == k) continue;
                Vector2 d = k.Pos - o.Pos;
                float r = d.Length();
                if (r < 0.42f && r > 1e-3f) push += d / r * (0.42f - r) * 4f;
                else if (r < 1.3f) flock += o.Forward;
            }
            want += push;
            if (k.State == Koi.Mode.Cruise && flock.LengthSquared() > 1e-4f) want += Vector2.Normalize(flock) * 0.3f;
            // sắp chạm bờ / đá: lượn về phía còn thoáng hơn
            float ahead = Room(k.Pos + f * 0.45f), here = Room(k.Pos);
            if (ahead < 0.3f || here < 0.12f)
            {
                Vector2 left = new Vector2(f.X * 0.64f - f.Y * 0.77f, f.X * 0.77f + f.Y * 0.64f), right = new Vector2(f.X * 0.64f + f.Y * 0.77f, -f.X * 0.77f + f.Y * 0.64f);
                Vector2 open = Room(k.Pos + left * 0.5f) > Room(k.Pos + right * 0.5f) ? left : right;
                Vector2 mid = pond.Center - k.Pos;
                mid = mid.LengthSquared() > 1e-4f ? Vector2.Normalize(mid) : f;
                float need = Clamp01((0.3f - Math.Min(ahead, here + 0.18f)) / 0.3f);
                want = Vector2.Lerp(want, open * 0.7f + mid * 0.6f, 0.35f + 0.65f * need);
                turn = Math.Max(turn, 2.4f + 2f * need);
                if (k.State != Koi.Mode.Flee) speed *= 1f - 0.45f * need;
            }
            float target = (float)Math.Atan2(want.X, want.Y), off = Wrap(target - k.Heading);
            float step = Math.Max(-turn * dt, Math.Min(turn * dt, off * Math.Min(1f, dt * 3.5f)));
            k.Heading = Wrap(k.Heading + step);
            k.Bend += (Math.Max(-0.9f, Math.Min(0.9f, step / dt * 0.45f)) - k.Bend) * Math.Min(1f, dt * 4f);
            k.Speed += (speed - k.Speed) * Math.Min(1f, dt * (k.State == Koi.Mode.Flee ? 6f : 1.4f));
            k.Phase += dt * (2.2f + k.Speed * 13f);

            Vector2 next = k.Pos + k.Forward * (k.Speed * dt);
            if (Room(next) < 0f && Room(next) < here)   // không bao giờ bơi lên bờ / xuyên đá: trượt về phía thoáng
            {
                Vector2 mid = pond.Center - k.Pos;
                next = mid.LengthSquared() > 1e-4f ? k.Pos + Vector2.Normalize(mid) * (k.Speed * dt) : k.Pos;
                if (Room(next) < Math.Min(0f, here)) next = k.Pos;
            }
            k.Pos = next;
            float bottom = Math.Max(0.06f, _water.DepthAt(k.Pos) - 0.14f);
            k.Depth += (Math.Min(depth, bottom) - k.Depth) * Math.Min(1f, dt * (k.State == Koi.Mode.Flee ? 3f : 1.3f));
        }

        private void Cruise(Koi k)
        {
            k.State = Koi.Mode.Cruise;
            k.Until = _rnd.Range(5f, 14f);
            k.WantDepth = _rnd.Range(0.08f, 0.32f);
        }

        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;

        private static float Wrap(float a)
        {
            const float two = 6.2831853f;
            a %= two;
            if (a > two * 0.5f) a -= two;
            if (a < -two * 0.5f) a += two;
            return a;
        }
    }
}
