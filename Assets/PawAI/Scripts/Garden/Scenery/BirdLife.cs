using System;
using System.Collections.Generic;
using System.Numerics;
using PawAI.Core;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    /// <summary>1 con chim nhỏ trong vườn. Đứng: Pos = chỗ bàn chân; bay: Pos = giữa thân.</summary>
    public sealed class GardenBird
    {
        public enum Mode { Gone = 0, Fly = 1, Ground = 2, Perch = 3 }

        public Vector3 Pos;

        /// <summary>Hướng đầu (radian quanh trục đứng, 0 = +Z, π/2 = +X) và độ chúc (radian, dương = chúc đầu xuống).</summary>
        public float Heading, Pitch;

        /// <summary>Góc cánh khi bay (radian, dương = giơ lên). `Fold` 1 = cánh khép sát thân (lướt giữa 2 nhịp đập).</summary>
        public float Flap, Fold;

        public BirdKind Kind;
        public Mode State = Mode.Gone;

        public bool Standing => State == Mode.Ground || State == Mode.Perch;

        // đang bay
        internal Vector3 From, Mid, To;
        internal float Way, Seconds;
        internal Mode Landing;
        internal bool Scared;

        // đang đứng
        internal enum Act { Look, Peck, Hop }
        internal Act Doing;
        internal float ActTime, ActFor, Stay, Turn, Phase, Wait;
        internal Vector3 HopFrom, HopTo;
        internal int Pecks;
    }

    /// <summary>
    /// Mấy con chim nhỏ ghé vườn ban ngày trời không mưa (23/12, C# thuần, tất định theo hạt giống): đậu cọc rào, nóc nhà chim, đèn đá, lan can cầu;
    /// sà xuống cỏ nhảy lò cò, mổ mổ, hay xuống cạnh con khác. Bé lại gần thì giật mình bay vụt ra chỗ xa, kéo cả con đứng cạnh.
    /// Chiều tối / mưa thì bay khỏi vườn, sáng ra lại tới.
    /// </summary>
    public sealed class BirdFlock
    {
        public const float FleeNear = 1.7f, PerchFlee = 1.1f, HopLength = 0.13f;

        private readonly GardenTerrain _terrain;
        private readonly SceneryPlan _plan;
        private readonly SceneryRng _rnd;
        private readonly List<GardenBird> _birds = new List<GardenBird>();
        private readonly List<Vector3> _ground = new List<Vector3>();
        private readonly List<Vector3> _perches = new List<Vector3>();
        private readonly List<Solid> _solids = new List<Solid>();
        private bool _started;
        private Vector2? _petWas;
        private float _petSpeed;

        /// <summary>Khối to phải bay vòng qua, không xuyên: hộp mặt bằng + đỉnh (độ cao thế giới).</summary>
        private readonly struct Solid
        {
            public readonly Vector2 Min, Max;
            public readonly float Top;

            public Solid(Vector2 min, Vector2 max, float top)
            {
                Min = min;
                Max = max;
                Top = top;
            }

            public bool Has(Vector3 p) => p.Y < Top && p.X > Min.X && p.X < Max.X && p.Z > Min.Y && p.Z < Max.Y;
        }

        public IReadOnlyList<GardenBird> Birds => _birds;
        public IReadOnlyList<Vector3> GroundSpots => _ground;
        public IReadOnlyList<Vector3> PerchSpots => _perches;

        /// <summary>Chỗ chim vừa giật mình bay lên trong bước này (bên vẽ phát tiếng vỗ cánh).</summary>
        public readonly List<Vector3> Startled = new List<Vector3>();

        public BirdFlock(GardenTerrain terrain, SceneryPlan plan, int count, int seed = 31)
        {
            _terrain = terrain;
            _plan = plan;
            _rnd = new SceneryRng(seed);
            for (float x = -8.8f; x <= 8.8f; x += 0.8f)
            for (float z = -12.2f; z <= 13.2f; z += 0.8f)
            {
                var q = new Vector2(x + _rnd.Range(-0.3f, 0.3f), z + _rnd.Range(-0.3f, 0.3f));
                if (Open(q)) _ground.Add(On(q));
            }
            foreach (SceneryItem it in plan.Items)
                if (it.Kind == PropKind.FencePost && it.Inside) _perches.Add(it.Pos + new Vector3(0f, 0.915f, 0f));
            foreach (DressingSpot d in GardenSpots.Dressing)
                if (d.Slot == "Garden_BirdHouse" || d.Slot == "Garden_StoneLantern") _perches.Add(On(d.At) + new Vector3(0f, d.Height, 0f));
            foreach (float along in new[] { -0.75f, 0.2f, 0.85f })
            for (int s = -1; s <= 1; s += 2)
                _perches.Add(new Vector3(GardenSpots.Bridge.X + along, terrain.BridgeBase + GardenSpots.BridgeDeck(along) + 0.505f, GardenSpots.Bridge.Y + s * (GardenSpots.BridgeWidth * 0.5f - 0.005f)));
            if (plan.HousePos != default)   // nhà gỗ: hộp như SceneryPlan.Covered, thêm mái chìa
                _solids.Add(new Solid(new Vector2(plan.HousePos.X - 1.65f, plan.HousePos.Z - 1.6f), new Vector2(plan.HousePos.X + 1.9f, plan.HousePos.Z + 1.6f), plan.HousePos.Y + 3.3f));
            AddSolid(GardenSpots.BedCenter, 1.2f, 2.2f);
            AddSolid(GardenSpots.Decor(DecorKind.Windmill), 1f, 4f);
            GardenZone shop = terrain.Layout.Get(ZoneType.Shop);
            if (shop != null) AddSolid(shop.Center, 1.4f, 2.6f);
            for (int i = 0; i < count; i++) _birds.Add(new GardenBird { Kind = (BirdKind)(i % 3), Phase = _rnd.Range(0f, 6f), Wait = _rnd.Range(1f, 6f) + i * 3f });
        }

        private void AddSolid(Vector2 at, float half, float height) => _solids.Add(new Solid(at - new Vector2(half), at + new Vector2(half), _terrain.HeightAt(at) + height));

        private Vector3 On(Vector2 q) => new Vector3(q.X, _terrain.HeightAt(q), q.Y);

        private static Vector2 Flat(Vector3 p) => new Vector2(p.X, p.Z);

        /// <summary>Chỗ đất trống chim đứng được: trong vườn, khô, thoai thoải, không dưới gầm đồ vật / trong bụi / trên cầu / trong khu có đồ.</summary>
        public bool Open(Vector2 q)
        {
            GardenTerrain t = _terrain;
            if (!t.Layout.Contains(q, 0.6f) || t.WaterSurface(q, out _) || t.InStream(q, out _) || t.Pond.Contains(q)) return false;
            if (GardenTerrain.OnBridge(q, 0.3f) || t.SlopeDeg(q) > 20f || _plan.Covered(q)) return false;
            foreach (GardenZone z in t.Layout.Zones)
                if (z.Type != ZoneType.Pond && Vector2.Distance(q, z.Center) < z.Radius * (z.Type == ZoneType.TrainingGround ? 0.95f : 1.05f)) return false;
            for (DecorKind d = DecorKind.Lanterns; d <= DecorKind.FlowerArch; d++)
                if (Vector2.Distance(q, GardenSpots.Decor(d)) < 1.3f) return false;
            foreach (DressingSpot s in GardenSpots.Dressing)
                if (s.Contains(q, 0.18f)) return false;
            foreach (SceneryItem it in _plan.Items)
            {
                float r = it.Kind == PropKind.Bush ? it.Scale * 0.6f + 0.2f : it.Block > 0f ? it.Block + 0.2f : 0f;
                if (r > 0f && Vector2.DistanceSquared(q, new Vector2(it.Pos.X, it.Pos.Z)) < r * r) return false;
            }
            return true;
        }

        /// <param name="pet">Chỗ bé (x, z); null = không có.</param>
        /// <param name="wanted">Số chim nên có trong vườn lúc này.</param>
        public void Step(float dt, Vector2? pet, int wanted)
        {
            Startled.Clear();
            if (dt <= 0f) return;
            dt = Math.Min(dt, 0.1f);
            _petSpeed = pet.HasValue && _petWas.HasValue ? Lerp(_petSpeed, Math.Min(6f, Vector2.Distance(pet.Value, _petWas.Value) / dt), Math.Min(1f, dt * 6f)) : 0f;
            _petWas = pet;
            if (!_started)   // vừa vào vườn: chim đã ở sẵn đó
            {
                _started = true;
                for (int i = 0; i < Math.Min(wanted, _birds.Count); i++)
                    if (Pick(_birds[i], pet, _rnd.Chance(0.65f), out Vector3 at, out GardenBird.Mode mode)) Settle(_birds[i], at, mode);
            }
            for (int i = 0; i < _birds.Count; i++)
            {
                GardenBird b = _birds[i];
                b.Phase += dt;
                bool allowed = i < wanted;
                switch (b.State)
                {
                    case GardenBird.Mode.Gone:
                        if (allowed && (b.Wait -= dt) <= 0f) Enter(b, pet);
                        break;
                    case GardenBird.Mode.Fly:
                        // đang bay mà bé chạy tới đúng chỗ định đáp: ngoặt sang chỗ khác
                        if (b.Landing != GardenBird.Mode.Gone && pet.HasValue && Vector2.Distance(Flat(b.To), pet.Value) < FleeNear + 0.6f) Go(b, pet, false, b.Scared);
                        StepFlight(b, dt);
                        break;
                    default:
                        if (Near(b, pet)) Scare(b, pet);
                        else if (!allowed) Leave(b);
                        else StepStanding(b, dt, pet);
                        break;
                }
            }
        }

        private bool Near(GardenBird b, Vector2? pet)
        {
            if (!pet.HasValue) return false;
            float d = Vector2.Distance(Flat(b.Pos), pet.Value);
            return d < (b.State == GardenBird.Mode.Perch ? PerchFlee : FleeNear + 0.25f * Math.Min(4f, _petSpeed));
        }

        /// <summary>Giật mình: bay vụt ra xa bé, con đứng sát bên cũng bay theo.</summary>
        private void Scare(GardenBird b, Vector2? pet)
        {
            Vector2 at = Flat(b.Pos);
            foreach (GardenBird o in _birds)
            {
                if (!o.Standing || (o != b && Vector2.Distance(Flat(o.Pos), at) > 1.6f)) continue;
                Startled.Add(o.Pos);
                Go(o, pet, false, true);
            }
        }

        /// <summary>Bay tới 1 chỗ mới (thử vài chỗ cho tới khi đường bay không vướng nhà / sườn dốc); không còn chỗ thì bay khỏi vườn.</summary>
        private void Go(GardenBird b, Vector2? pet, bool ground, bool scared)
        {
            for (int k = 0; k < 8; k++)
                if (Pick(b, pet, k < 5 ? ground : !ground, out Vector3 to, out GardenBird.Mode mode) && Launch(b, to, mode, scared)) return;
            Leave(b);
        }

        private void Settle(GardenBird b, Vector3 at, GardenBird.Mode mode)
        {
            b.State = mode;
            b.Pos = at;
            b.Heading = b.Turn = _rnd.Range(-3.14f, 3.14f);
            b.Pitch = b.Flap = 0f;
            b.Stay = mode == GardenBird.Mode.Ground ? _rnd.Range(9f, 24f) : _rnd.Range(7f, 18f);
            StartAct(b, GardenBird.Act.Look, null);
        }

        private void Enter(GardenBird b, Vector2? pet)
        {
            b.Wait = 2f;
            if (!Pick(b, pet, _rnd.Chance(0.4f), out Vector3 at, out GardenBird.Mode mode)) return;
            float a = _rnd.Range(0f, 6.283f);
            b.Pos = at + new Vector3((float)Math.Cos(a) * 13f, 6.5f, (float)Math.Sin(a) * 13f);
            b.Heading = (float)Math.Atan2(-Math.Cos(a), -Math.Sin(a));
            if (!Launch(b, at, mode, false)) b.State = GardenBird.Mode.Gone;   // vướng nhà: lát nữa bay vào từ hướng khác
        }

        private void Leave(GardenBird b)
        {
            for (int k = 0; k < 6; k++)
            {
                float a = _rnd.Range(0f, 6.283f);
                if (Launch(b, b.Pos + new Vector3((float)Math.Cos(a) * 15f, 7f, (float)Math.Sin(a) * 15f), GardenBird.Mode.Gone, false)) return;
            }
        }

        /// <summary>Chọn chỗ đáp: xa bé, không trùng con khác; đáp xuống cỏ thì hay đáp cạnh con đang đứng.</summary>
        private bool Pick(GardenBird b, Vector2? pet, bool ground, out Vector3 at, out GardenBird.Mode mode)
        {
            mode = ground ? GardenBird.Mode.Ground : GardenBird.Mode.Perch;
            List<Vector3> from = ground ? _ground : _perches;
            at = default;
            if (from.Count == 0) return false;
            for (int k = 0; k < 24; k++)
            {
                Vector3 p = from[_rnd.Int(from.Count)];
                if (ground && k < 8 && _rnd.Chance(0.6f))
                    foreach (GardenBird o in _birds)
                    {
                        if (o == b || o.State != GardenBird.Mode.Ground) continue;
                        float a = _rnd.Range(0f, 6.283f), r = _rnd.Range(0.4f, 0.85f);
                        Vector2 q = Flat(o.Pos) + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * r;
                        if (Open(q)) p = On(q);
                        break;
                    }
                if (pet.HasValue && Vector2.Distance(Flat(p), pet.Value) < 3.4f) continue;
                if (b.Standing && Vector3.Distance(p, b.Pos) < 1.2f) continue;
                bool taken = false;
                foreach (GardenBird o in _birds)
                    if (o != b && o.State != GardenBird.Mode.Gone && Vector3.Distance(o.State == GardenBird.Mode.Fly ? o.To : o.Pos, p) < 0.34f) taken = true;
                if (taken) continue;
                at = p;
                return true;
            }
            return false;
        }

        /// <summary>Cất cánh. false = vồng cao mấy cũng còn vướng (vẫn đã đặt đường bay cao nhất, nơi gọi nên thử chỗ khác).</summary>
        private bool Launch(GardenBird b, Vector3 to, GardenBird.Mode landing, bool scared)
        {
            Vector3 lift = new Vector3(0f, BirdGen.BodyHeight, 0f);
            b.Pos = b.From = b.Standing ? b.Pos + lift : b.Pos;   // gốc đổi từ bàn chân sang giữa thân
            b.To = landing == GardenBird.Mode.Gone ? to : to + lift;
            b.Landing = landing;
            b.State = GardenBird.Mode.Fly;
            b.Scared = scared;
            float dist = Vector3.Distance(b.From, b.To), up = (scared ? 0.9f : 0.45f) + dist * 0.16f;
            bool clear = false;
            for (int k = 0; k < 4 && !clear; k++, up += 1.6f)   // vướng nhà / cối xay / quầy / sườn dốc: bay vồng cao hơn
            {
                b.Mid = (b.From + b.To) * 0.5f + new Vector3(0f, up, 0f);
                clear = !Blocked(b);
            }
            b.Seconds = Math.Max(0.45f, Length(b) / (scared ? 4.6f : 3.1f));
            b.Way = 0f;
            return clear;
        }

        private bool Blocked(GardenBird b)
        {
            for (int i = 1; i < 24; i++)
            {
                Vector3 p = Curve(b, i / 24f);
                if (i > 2 && i < 22 && p.Y < _terrain.HeightAt(p.X, p.Z) + 0.16f) return true;
                foreach (Solid s in _solids)
                    if (s.Has(p)) return true;
            }
            return false;
        }

        private static float Length(GardenBird b)
        {
            float len = 0f;
            Vector3 was = b.From;
            for (int i = 1; i <= 12; i++)
            {
                Vector3 p = Curve(b, i / 12f);
                len += Vector3.Distance(p, was);
                was = p;
            }
            return len;
        }

        private static Vector3 Curve(GardenBird b, float t) => Vector3.Lerp(Vector3.Lerp(b.From, b.Mid, t), Vector3.Lerp(b.Mid, b.To, t), t);

        private void StepFlight(GardenBird b, float dt)
        {
            b.Way = Math.Min(1f, b.Way + dt / b.Seconds);
            // vụt lên nhanh, tới nơi thì chậm lại
            float t = b.Way, e = b.Landing == GardenBird.Mode.Gone ? t : t + 0.16f * (float)Math.Sin(t * Pi) * (1f - t);
            Vector3 p = Curve(b, e), v = Curve(b, Math.Min(1f, e + 0.02f)) - Curve(b, Math.Max(0f, e - 0.02f));
            b.Pos = p;
            float flat = Flat(v).Length();
            if (flat > 1e-5f) b.Heading = Approach(b.Heading, (float)Math.Atan2(v.X, v.Z), dt * 14f);
            float brake = b.Landing == GardenBird.Mode.Gone ? 0f : Smooth(0.82f, 0.98f, t);   // sắp đáp: ngửa người, quạt cánh dày
            float climb = (float)Math.Atan2(v.Y, Math.Max(1e-4f, flat));
            float pitch = Lerp(-climb * 0.75f, -0.75f, brake);
            b.Pitch += (pitch - b.Pitch) * Math.Min(1f, dt * 12f);
            // bay nhấp nhô: vỗ mấy nhịp rồi khép cánh lướt; lên cao, hoảng hoặc sắp đáp thì vỗ liên tục
            bool glide = !b.Scared && brake <= 0f && climb < 0.12f && Frac(b.Phase * 1.35f) > 0.66f;
            b.Fold += ((glide ? 1f : 0f) - b.Fold) * Math.Min(1f, dt * 22f);
            b.Flap = (0.15f + 0.95f * (float)Math.Sin(b.Phase * (b.Scared || brake > 0f ? 62f : 46f))) * (1f - b.Fold);
            if (b.Way < 1f) return;
            if (b.Landing == GardenBird.Mode.Gone)
            {
                b.State = GardenBird.Mode.Gone;
                b.Wait = _rnd.Range(4f, 18f);
                return;
            }
            float heading = b.Heading;
            Settle(b, b.To - new Vector3(0f, BirdGen.BodyHeight, 0f), b.Landing);
            b.Heading = b.Turn = heading;
        }

        private void StartAct(GardenBird b, GardenBird.Act act, Vector2? pet)
        {
            b.Doing = act;
            b.ActTime = 0f;
            switch (act)
            {
                case GardenBird.Act.Look:
                    b.ActFor = _rnd.Range(0.35f, 1.5f);
                    b.Turn = b.Heading + _rnd.Range(-1.3f, 1.3f);
                    if (pet.HasValue && _rnd.Chance(0.3f))   // liếc bé
                    {
                        Vector2 d = pet.Value - Flat(b.Pos);
                        b.Turn = (float)Math.Atan2(d.X, d.Y);
                    }
                    break;
                case GardenBird.Act.Peck:
                    b.Pecks = 1 + _rnd.Int(4);
                    b.ActFor = b.Pecks * 0.27f;
                    break;
                default:
                    b.ActFor = 0.17f;
                    b.HopFrom = b.HopTo = b.Pos;
                    for (int k = 0; k < 5; k++)
                    {
                        float a = b.Heading + _rnd.Range(-0.5f, 0.5f) * (1f + k * 1.5f);
                        Vector2 q = Flat(b.Pos) + new Vector2((float)Math.Sin(a), (float)Math.Cos(a)) * (HopLength * _rnd.Range(0.7f, 1.25f));
                        if (!Open(q) || !Open((Flat(b.Pos) + q) * 0.5f) || Crowded(b, q)) continue;   // cả nửa đường nhảy cũng phải trống
                        b.HopTo = On(q);
                        b.Turn = a;
                        break;
                    }
                    break;
            }
        }

        private bool Crowded(GardenBird b, Vector2 q)
        {
            foreach (GardenBird o in _birds)
                if (o != b && o.State == GardenBird.Mode.Ground && Vector2.Distance(Flat(o.Pos), q) < 0.26f) return true;
            return false;
        }

        private void StepStanding(GardenBird b, float dt, Vector2? pet)
        {
            b.Stay -= dt;
            b.ActTime += dt;
            b.Heading = Approach(b.Heading, b.Turn, dt * 11f);   // chim xoay đầu người từng nhịp gọn, không lờ đờ
            float t = Clamp01(b.ActTime / b.ActFor);
            if (b.Doing == GardenBird.Act.Peck)
            {
                float s = (float)Math.Sin(t * b.Pecks * Pi);
                b.Pitch = 0.95f * s * s;
            }
            else b.Pitch += (0f - b.Pitch) * Math.Min(1f, dt * 14f);
            if (b.Doing == GardenBird.Act.Hop) b.Pos = Vector3.Lerp(b.HopFrom, b.HopTo, t) + new Vector3(0f, 0.034f * 4f * t * (1f - t) * (b.HopTo != b.HopFrom ? 1f : 0f), 0f);
            if (t < 1f) return;
            if (b.Doing == GardenBird.Act.Hop) b.Pos = b.HopTo;
            if (b.Stay <= 0f)
            {
                Go(b, pet, _rnd.Chance(b.State == GardenBird.Mode.Ground ? 0.35f : 0.75f), false);
                return;
            }
            float r = _rnd.Next();
            if (b.State == GardenBird.Mode.Perch) StartAct(b, r < 0.86f ? GardenBird.Act.Look : GardenBird.Act.Peck, pet);   // trên cao: ngó nghiêng, thỉnh thoảng cúi rỉa
            else StartAct(b, r < 0.5f ? GardenBird.Act.Hop : r < 0.78f ? GardenBird.Act.Peck : GardenBird.Act.Look, pet);
        }

        private static float Frac(float x) => x - (float)Math.Floor(x);

        private static float Approach(float from, float to, float step)
        {
            float d = (float)Math.IEEERemainder(to - from, 2f * Pi);
            return from + Math.Max(-step, Math.Min(step, d));
        }
    }
}
