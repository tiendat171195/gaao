using System;
using System.Collections.Generic;
using System.Numerics;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    public enum WildKind : byte { Rabbit = 0, Deer = 1 }

    /// <summary>1 con thú rừng ghé vườn. Vẽ ở GardenWildlife (model + shader khớp mềm).</summary>
    public sealed class WildAnimal
    {
        public enum Mode { Gone = 0, Come = 1, Graze = 2, Alert = 3, Leave = 4, Flee = 5 }

        public WildKind Kind;
        public Mode State;
        public Vector2 Pos;

        /// <summary>Hướng đầu (radian, 0 = +Z, π/2 = +X), tốc độ (m/giây).</summary>
        public float Heading, Speed;

        /// <summary>Nai: pha bước chân (radian, 2π = xong 1 vòng bốn chân), sải 0 = đứng yên .. 1 = phóng chạy.</summary>
        public float Gait, Stride;

        /// <summary>Thỏ: độ cao khỏi mặt đất (m), chúi thân khi bật / đáp (radian, dương = chúi đầu).</summary>
        public float Hop, Pitch;

        /// <summary>0 = ngẩng đầu .. 1 = cúi gặm cỏ. Thỏ: Crouch 0 = ngồi thẳng nghe ngóng .. 1 = chụm bốn chân.</summary>
        public float Graze, Crouch;

        /// <summary>Đầu ngoảnh sang bên (radian, dương = phải).</summary>
        public float Look;

        /// <summary>To nhỏ từng con.</summary>
        public float Scale = 1f;

        internal readonly List<Vector2> Route = new List<Vector2>(), Way = new List<Vector2>();
        internal Vector2 Spot, HopFrom, HopTo;
        internal float Wait, Stay, ActFor, LookTo, HopT = -1f, HopFor, Rest, HopHigh, FaceTo, Rethink;
        internal int Act;
        internal bool Dodging;   // đang chạy: đoạn này mới chỉ là né sang bên, tới nơi phải tìm lối về tiếp

        public Vector2 Forward => new Vector2((float)Math.Sin(Heading), (float)Math.Cos(Heading));
    }

    /// <summary>
    /// Thú rừng ghé vườn (23/12, vườn yên bình hơn): thỏ chui dưới rào vào bãi cỏ gặm vài phút rồi về bụi ngoài rào; sáng sớm và xế chiều nai con ra
    /// đồng cỏ ngoài rào. Đang ăn thì chốc chốc ngẩng lên ngó, dịch vài bước; bé lại gần thì đứng im nhìn, gần nữa thì chạy biến vào rừng.
    /// Đêm và lúc mưa không có con nào. C# thuần, tất định theo seed; lối đi luôn tránh nước, đá, gốc cây, bụi, đồ vật; nai không vào trong rào.
    /// </summary>
    public sealed class WildVisitors
    {
        public const float RabbitShy = 1.9f, RabbitAlert = 3.3f, DeerShy = 3f, DeerAlert = 6.5f;
        public const float DeerWalk = 0.5f, DeerRun = 3.2f, HopFar = 0.3f, LeapFar = 0.62f;

        private readonly GardenTerrain _terrain;
        private readonly SceneryPlan _plan;
        private readonly SceneryRng _rnd;
        private readonly List<WildAnimal> _all = new List<WildAnimal>();
        private readonly List<Vector3> _blocks = new List<Vector3>();   // x, z, bán kính gốc cây / đá / bụi / cọc rào
        private readonly List<Vector3> _crowns = new List<Vector3>();   // tán cây: x, z, bán kính
        private readonly List<Vector2> _lawn = new List<Vector2>(), _meadow = new List<Vector2>(), _woods = new List<Vector2>();
        private readonly List<Vector3> _burrows = new List<Vector3>();   // bụi ngoài rào: x, z, bán kính
        private bool _started;

        public IReadOnlyList<WildAnimal> Animals => _all;

        /// <summary>Chỗ ăn cỏ trong vườn (thỏ) / ngoài rào (cả hai) / bìa rừng nai đi ra (test xem).</summary>
        public IReadOnlyList<Vector2> LawnSpots => _lawn;
        public IReadOnlyList<Vector2> MeadowSpots => _meadow;
        public IReadOnlyList<Vector2> WoodSpots => _woods;
        public IReadOnlyList<Vector3> Burrows => _burrows;

        /// <summary>Số thỏ / nai nên có theo giờ: thỏ ban ngày, đông hơn lúc sớm và xế chiều; nai chỉ ra lúc sớm và xế chiều. Mưa, đêm: không.</summary>
        public static (int rabbits, int deer) Wanted(float hour, float rain, float night)
        {
            if (rain > 0.02f || night > 0.45f) return (0, 0);
            bool cool = (hour > 5.2f && hour < 9.2f) || (hour > 15.8f && hour < 18.8f);
            return hour < 5.2f || hour > 18.8f ? (0, 0) : (cool ? 2 : 1, cool ? 2 : 0);
        }

        public WildVisitors(GardenTerrain terrain, SceneryPlan plan, int rabbits, int deer, int seed = 61)
        {
            _terrain = terrain;
            _plan = plan;
            _rnd = new SceneryRng(seed);
            foreach (SceneryItem it in plan.Items)
            {
                var q = new Vector2(it.Pos.X, it.Pos.Z);
                if (!it.Inside && plan.OutsideBy(q) > 22f) continue;
                float r = it.Kind == PropKind.Bush ? it.Scale * 0.6f
                        : it.Kind == PropKind.Rock ? Math.Max(it.Size.X, it.Size.Z) * 0.45f
                        : it.Kind == PropKind.Tree ? (it.Model != null ? it.Model.TrunkRadius : 0.2f) + 0.12f
                        : it.Kind == PropKind.FarTree ? 0.2f * it.Scale + 0.1f
                        : it.Kind == PropKind.FencePost ? 0.07f
                        : it.Kind == PropKind.House ? 0f : it.Block;
                if (r > 0f) _blocks.Add(new Vector3(q.X, q.Y, r));
                if (it.Kind == PropKind.Tree) _crowns.Add(new Vector3(q.X, q.Y, it.Model != null ? it.Model.CanopyRadius : 1.7f * it.Scale));
                else if (it.Kind == PropKind.FarTree) _crowns.Add(new Vector3(q.X, q.Y, (it.Tree == TreeKind.Pine ? 1.1f : 1.6f) * it.Scale));
                if (it.Kind == PropKind.Bush && !it.Inside && !plan.FrontCorridor(q) && plan.OutsideBy(q) > 1.2f && plan.OutsideBy(q) < 11f) _burrows.Add(new Vector3(q.X, q.Y, r));
            }
            GardenLayout l = terrain.Layout;
            for (float x = l.Min.X - 20f; x <= l.Max.X + 20f; x += 1.3f)
            for (float z = l.Min.Y; z <= l.Max.Y + 20f; z += 1.3f)
            {
                Vector2 q = new Vector2(x, z) + new Vector2(_rnd.Range(-0.45f, 0.45f), _rnd.Range(-0.45f, 0.45f));
                float out_ = plan.OutsideBy(q);
                if (l.Contains(q, 0.6f)) { if (InView(q) && plan.OpenGround(q) && Passable(q, 0.25f, false)) _lawn.Add(q); }
                else if (out_ > 0.9f && out_ < 6.5f) { if (terrain.SlopeDeg(q) < 15f && terrain.Woods(q.X, q.Y) < 0.35f && InView(q) && Passable(q, 0.55f, true)) _meadow.Add(q); }
                else if (out_ > 7.5f && out_ < 17f && terrain.Woods(q.X, q.Y) > 0.4f && Passable(q, 0.5f, true)) _woods.Add(q);
            }
            for (int i = 0; i < rabbits; i++) _all.Add(new WildAnimal { Kind = WildKind.Rabbit, Wait = _rnd.Range(4f, 14f) + i * 20f, Crouch = 1f, Scale = i == 0 ? 1.2f : 0.98f });
            for (int i = 0; i < deer; i++) _all.Add(new WildAnimal { Kind = WildKind.Deer, Wait = _rnd.Range(5f, 15f) + i * 8f, Scale = i == 0 ? 1f : 0.9f });
        }

        // ------------------------------------------------------------------ lối đi

        /// <summary>Máy quay mặc định nhìn từ phía trước vườn (−Z) chếch xuống: chỗ đứng không bị tán cây nào che.</summary>
        public bool InView(Vector2 q)
        {
            foreach (Vector3 c in _crowns)
            {
                float dz = q.Y - c.Y;
                if (dz > -c.Z * 0.8f && dz < 4.5f + c.Z && Math.Abs(q.X - c.X) < c.Z + 0.25f) return false;
            }
            return true;
        }

        /// <summary>Đứng / đi qua được chỗ này không (chừa `room` quanh thân).</summary>
        public bool Passable(Vector2 q, float room, bool deer)
        {
            foreach (Vector3 b in _blocks)
            {
                float r = b.Z + room, dx = q.X - b.X, dz = q.Y - b.Y;
                if (dx * dx + dz * dz < r * r) return false;
            }
            GardenTerrain t = _terrain;
            bool inside = t.Layout.Contains(q);
            if (deer && t.Layout.Contains(q, -0.75f)) return false;
            if (_plan.FrontCorridor(q)) return false;   // trước vườn: máy quay hay đứng ngay trên đó
            if (inside)
            {
                foreach (GardenZone z in t.Layout.Zones)
                    if (z.Type != ZoneType.Pond && Vector2.Distance(q, z.Center) < z.Radius * 0.95f) return false;
                foreach (DressingSpot s in GardenSpots.Dressing)
                    if (s.Contains(q, 0.1f)) return false;
                for (Core.DecorKind d = Core.DecorKind.Lanterns; d < Core.DecorKind.FlowerArch; d++)
                    if (Vector2.Distance(q, GardenSpots.Decor(d)) < 1f) return false;
                if (GardenSpots.ArchPost(q, 0.08f + room * 0.5f)) return false;   // vòm hồng: chỉ vướng 2 chân, thỏ chui qua giữa được
                if (Vector2.Distance(q, GardenSpots.BedCenter) < 1.3f) return false;
                Vector3 h = _plan.HousePos;
                if (h != default && Math.Abs(q.X - h.X) < 1.9f && Math.Abs(q.Y - h.Z) < 1.6f) return false;
            }
            if (t.WaterSurface(q, out _) || t.InStream(q, out _) || t.Pond.Contains(q) || GardenTerrain.OnBridge(q, 0.25f)) return false;
            return t.SlopeDeg(q) < (deer ? 24f : 32f);
        }

        private bool Clear(Vector2 a, Vector2 b, float room, bool deer)
        {
            int n = Math.Max(1, (int)Math.Ceiling(Vector2.Distance(a, b) / 0.22f));
            for (int i = 0; i <= n; i++)
                if (!Passable(Vector2.Lerp(a, b, i / (float)n), room, deer)) return false;
            return true;
        }

        /// <summary>Đường từ a tới b: đi thẳng, không được thì vòng qua 1 chỗ ở giữa.</summary>
        private bool Path(Vector2 a, Vector2 b, bool deer, List<Vector2> into, Vector2? shun = null)
        {
            float room = deer ? 0.32f : 0.1f;
            into.Clear();
            Vector2 d = b - a;
            float len = d.Length();
            if (len < 0.01f) { into.Add(b); return true; }
            var side = new Vector2(d.Y, -d.X) / len;
            for (int k = 0; k < 9; k++)
            {
                if (k == 0)
                {
                    if (!Far(a, b, shun) || !Clear(a, b, room, deer)) continue;
                    into.Add(b);
                    return true;
                }
                Vector2 mid = a + d * _rnd.Range(0.25f, 0.75f) + side * _rnd.Range(-0.5f, 0.5f) * Math.Min(9f, len);
                if (!Far(a, mid, shun) || !Passable(mid, room, deer) || !Clear(a, mid, room, deer) || !Clear(mid, b, room, deer)) continue;
                into.Add(mid);
                into.Add(b);
                return true;
            }
            return false;
        }

        /// <summary>Đoạn a → b không đâm về phía bé.</summary>
        private static bool Far(Vector2 a, Vector2 b, Vector2? shun)
        {
            if (!shun.HasValue) return true;
            Vector2 d = b - a, v = shun.Value - a;
            float t = d.LengthSquared() > 1e-6f ? Clamp01(Vector2.Dot(v, d) / d.LengthSquared()) : 0f;
            return Vector2.Distance(shun.Value, a + d * t) > Math.Min(1.5f, v.Length() * 0.9f);
        }

        /// <summary>Chọn chỗ ăn + nơi xuất phát + lối đi (Way: từ nhà tới chỗ ăn).</summary>
        private bool Choose(WildAnimal a, Vector2? pet, out Vector2 home)
        {
            bool deer = a.Kind == WildKind.Deer;
            home = default;
            for (int k = 0; k < 12; k++)
            {
                List<Vector2> spots = deer || (_lawn.Count == 0 && _meadow.Count > 0) || (_meadow.Count > 0 && _rnd.Chance(0.25f)) ? _meadow : _lawn;
                if (spots.Count == 0) return false;
                Vector2 spot = spots[_rnd.Int(spots.Count)];
                if (pet.HasValue && Vector2.Distance(spot, pet.Value) < (deer ? DeerAlert : RabbitAlert) + 0.8f) continue;
                bool taken = false;
                foreach (WildAnimal o in _all) taken |= o != a && o.State != WildAnimal.Mode.Gone && Vector2.Distance(o.Spot, spot) < (deer ? 1.6f : 0.9f);
                if (taken) continue;
                if (deer && Mate(a) is WildAnimal m && Vector2.Distance(m.Spot, spot) > 5f && _rnd.Chance(0.8f)) continue;   // nai hay đi cùng nhau
                if (!Home(spot, deer, null, out home, out Vector2 door) || !Path(door, spot, deer, a.Way)) continue;
                a.Way.Insert(0, door);
                a.Spot = spot;
                return true;
            }
            return false;
        }

        private WildAnimal Mate(WildAnimal a)
        {
            foreach (WildAnimal o in _all)
                if (o != a && o.Kind == a.Kind && o.State != WildAnimal.Mode.Gone) return o;
            return null;
        }

        /// <summary>Nơi ẩn gần `from`: thỏ = bụi ngoài rào (home = giữa bụi, door = mép bụi phía `from`), nai = giữa lùm cây.</summary>
        private bool Home(Vector2 from, bool deer, Vector2? shun, out Vector2 home, out Vector2 door)
        {
            home = door = default;
            float best = float.MaxValue;
            for (int k = 0; k < 10; k++)
            {
                if (deer)
                {
                    if (_woods.Count == 0) return false;
                    Vector2 q = _woods[_rnd.Int(_woods.Count)];
                    float d = Score(from, q, shun) + _rnd.Range(0f, 4f);
                    if (d < best) { best = d; home = door = q; }
                }
                else
                {
                    if (_burrows.Count == 0) return false;
                    Vector3 b = _burrows[_rnd.Int(_burrows.Count)];
                    var c = new Vector2(b.X, b.Y);
                    float d = Score(from, c, shun) + _rnd.Range(0f, 4f);
                    if (d >= best) continue;
                    best = d;
                    home = c;
                    door = c + Vector2.Normalize(from - c) * (b.Z + 0.18f);
                }
            }
            return best < 30f;
        }

        private static float Score(Vector2 from, Vector2 to, Vector2? shun)
        {
            float d = Vector2.Distance(from, to);
            if (!shun.HasValue) return d;
            Vector2 away = from - shun.Value, go = to - from;
            float dot = away.LengthSquared() > 1e-4f && go.LengthSquared() > 1e-4f ? Vector2.Dot(Vector2.Normalize(away), Vector2.Normalize(go)) : 1f;
            return d + 9f * (1f - dot);
        }

        // ------------------------------------------------------------------ từng bước

        /// <param name="pet">Chỗ bé (x, z); null = không có.</param>
        public void Step(float dt, Vector2? pet, int rabbits, int deer)
        {
            if (dt <= 0f) return;
            dt = Math.Min(dt, 0.1f);
            int nr = 0, nd = 0;
            foreach (WildAnimal a in _all)
            {
                bool allowed = a.Kind == WildKind.Rabbit ? nr++ < rabbits : nd++ < deer;
                if (!_started && allowed && Choose(a, pet, out _))   // vừa vào vườn: thú đã ở sẵn đó
                {
                    a.Pos = a.Spot;
                    a.Heading = _rnd.Range(0f, 6.283f);
                    Settle(a);
                }
                float shy = a.Kind == WildKind.Rabbit ? RabbitShy : DeerShy, alert = a.Kind == WildKind.Rabbit ? RabbitAlert : DeerAlert;
                float gap = pet.HasValue ? Vector2.Distance(pet.Value, a.Pos) : 99f;
                switch (a.State)
                {
                    case WildAnimal.Mode.Gone:
                        if (allowed && (a.Wait -= dt) <= 0f) Enter(a, pet);
                        continue;
                    case WildAnimal.Mode.Come:
                        if (gap < shy) Flee(a, pet);
                        else if (gap < alert) a.State = WildAnimal.Mode.Alert;
                        else if (a.Route.Count == 0 && a.HopT < 0f) Settle(a);
                        break;
                    case WildAnimal.Mode.Graze:
                        a.Stay -= dt;
                        if (gap < shy) Flee(a, pet);
                        else if (gap < alert) a.State = WildAnimal.Mode.Alert;
                        else if ((!allowed || a.Stay <= 0f) && a.HopT < 0f) Leave(a);
                        else Eat(a, dt);
                        break;
                    case WildAnimal.Mode.Alert:
                        a.Stay -= dt;
                        if (gap < shy) Flee(a, pet);
                        else if (gap > alert + 0.7f)
                        {
                            a.State = a.Way.Count > 0 && a.Route.Count > 0 && Vector2.Distance(a.Pos, a.Spot) > 1.8f ? WildAnimal.Mode.Come : WildAnimal.Mode.Graze;
                            a.ActFor = 0.5f;
                            a.Act = 1;
                        }
                        break;
                    case WildAnimal.Mode.Leave:
                        if (gap < shy) Flee(a, pet);
                        else if (a.Route.Count == 0 && a.HopT < 0f) Vanish(a, 1f);
                        break;
                    case WildAnimal.Mode.Flee:
                        a.Rethink -= dt;
                        if (a.Route.Count == 0 && a.HopT < 0f)
                        {
                            if (a.Dodging) Flee(a, pet);
                            else Vanish(a, 1.6f);
                        }
                        else if (a.Rethink <= 0f && gap < shy && a.Route.Count > 0 && !Far(a.Pos, a.Route[0], pet)) Flee(a, pet);   // bé vừa chắn ngang lối
                        break;
                }
                if (a.State == WildAnimal.Mode.Gone) continue;
                if (a.Kind == WildKind.Rabbit) StepRabbit(a, dt); else StepDeer(a, dt);
                Face(a, dt, pet, gap);
            }
            _started = true;
        }

        private void Enter(WildAnimal a, Vector2? pet)
        {
            if (!Choose(a, pet, out Vector2 home))
            {
                a.Wait = 6f;
                return;
            }
            a.State = WildAnimal.Mode.Come;
            a.Pos = home;
            a.Route.Clear();
            a.Route.AddRange(a.Way);
            Vector2 d = a.Route[0] - home;
            if (d.LengthSquared() < 1e-4f && a.Route.Count > 1) d = a.Route[1] - home;
            a.Heading = (float)Math.Atan2(d.X, d.Y);
            a.Speed = a.Stride = a.Hop = a.Look = a.Graze = 0f;
            a.HopT = -1f;
            a.Rest = 0f;
            a.Crouch = 1f;
        }

        private void Settle(WildAnimal a)
        {
            a.State = WildAnimal.Mode.Graze;
            a.Route.Clear();
            a.Stay = a.Kind == WildKind.Rabbit ? _rnd.Range(45f, 120f) : _rnd.Range(70f, 160f);
            a.Act = 0;
            a.ActFor = _rnd.Range(1f, 4f);
        }

        private void Vanish(WildAnimal a, float longer)
        {
            a.State = WildAnimal.Mode.Gone;
            a.Wait = longer * (a.Kind == WildKind.Rabbit ? _rnd.Range(20f, 60f) : _rnd.Range(35f, 100f));
        }

        /// <summary>Về theo đúng lối đã tới.</summary>
        private void Leave(WildAnimal a)
        {
            a.State = WildAnimal.Mode.Leave;
            a.Route.Clear();
            Back(a);
        }

        private static void Back(WildAnimal a)
        {
            for (int i = a.Way.Count - 1; i >= 0; i--) a.Route.Add(a.Way[i]);
        }

        /// <summary>Chạy biến: tới nơi ẩn không phải băng qua chỗ bé; chưa có lối thì né ra xa bé đã rồi tìm tiếp; cùng đường mới quay lại lối cũ.</summary>
        private void Flee(WildAnimal a, Vector2? pet)
        {
            a.State = WildAnimal.Mode.Flee;
            a.Rest = 0f;
            a.Rethink = 0.35f;
            a.Dodging = false;
            bool deer = a.Kind == WildKind.Deer;
            for (int k = 0; k < 6; k++)
                if (Home(a.Pos, deer, pet, out Vector2 home, out Vector2 door) && Path(a.Pos, door, deer, a.Route, pet))
                {
                    if (home != door) a.Route.Add(home);
                    return;
                }
            if (pet.HasValue && Dodge(a, pet.Value, deer)) return;
            a.Route.Clear();
            Back(a);
        }

        /// <summary>
        /// Né (23/12: trước là quay về lối cũ, 6% số lần đâm thẳng vào bé đang chắn lối): chạy vòng qua 1 chỗ trống rồi về nơi ẩn;
        /// chưa thấy đường về thì cứ chạy tới chỗ trống xa bé nhất, tới đó tìm tiếp.
        /// </summary>
        private bool Dodge(WildAnimal a, Vector2 pet, bool deer)
        {
            Vector2 away = a.Pos - pet, go = default;
            float gap = away.Length(), ahead = (float)Math.Atan2(away.X, away.Y), best = 0f;
            int plans = 0;
            for (int k = 0; k < 32; k++)
            {
                bool tight = k >= 18;   // cùng đường: lách khe hẹp, bước ngắn cũng được
                if (tight && best > 0f) break;
                float ang = ahead + _rnd.Range(-2f, 2f), far = _rnd.Range(tight ? 0.6f : 1.1f, deer ? 5f : 3.2f);
                Vector2 to = a.Pos + new Vector2((float)Math.Sin(ang), (float)Math.Cos(ang)) * far;
                float d = Vector2.Distance(to, pet);
                if (d < gap + (tight ? 0f : 0.3f) || !Far(a.Pos, to, pet) || !WayOut(a.Pos, to, tight ? 0.02f : deer ? 0.32f : 0.1f, deer)) continue;
                if (plans < 5)
                {
                    plans++;
                    if (Home(to, deer, pet, out Vector2 home, out Vector2 door) && Path(to, door, deer, a.Route, pet))
                    {
                        a.Route.Insert(0, to);
                        if (home != door) a.Route.Add(home);
                        return true;
                    }
                }
                if (d <= best) continue;
                best = d;
                go = to;
            }
            if (best <= 0f) return false;
            a.Route.Clear();
            a.Route.Add(go);
            a.Dodging = true;
            return true;
        }

        /// <summary>Như <see cref="Clear"/> nhưng nửa mét đầu không xét: đang đứng sát vật cản vẫn bước ra được.</summary>
        private bool WayOut(Vector2 a, Vector2 b, float room, bool deer)
        {
            float len = Vector2.Distance(a, b);
            for (float s = 0.5f; s < len; s += 0.22f)
                if (!Passable(Vector2.Lerp(a, b, s / len), room, deer)) return false;
            return Passable(b, room, deer);
        }

        /// <summary>Đang ăn: cúi gặm → ngẩng ngó → dịch vài bước → gặm tiếp.</summary>
        private void Eat(WildAnimal a, float dt)
        {
            if (a.Route.Count > 0 || a.HopT >= 0f) return;   // đang dịch chỗ
            if ((a.ActFor -= dt) > 0f) return;
            bool deer = a.Kind == WildKind.Deer;
            int next = a.Act == 0 ? 1 : _rnd.Chance(deer ? 0.35f : 0.55f) ? 2 : 0;
            if (next == 2)
            {
                next = 0;
                for (int k = 0; k < 6; k++)
                {
                    float ang = a.Heading + _rnd.Range(-1.3f, 1.3f), far = deer ? _rnd.Range(0.9f, 2.2f) : _rnd.Range(0.35f, 1.3f);
                    Vector2 to = a.Pos + new Vector2((float)Math.Sin(ang), (float)Math.Cos(ang)) * far;
                    if (Vector2.Distance(to, a.Spot) > (deer ? 3.2f : 2f) || !InView(to) || !Clear(a.Pos, to, deer ? 0.4f : 0.16f, deer) || !Clear(to, a.Spot, deer ? 0.32f : 0.1f, deer)) continue;
                    a.Route.Add(to);
                    break;
                }
            }
            a.Act = next;
            a.ActFor = next == 1 ? (deer ? _rnd.Range(1.8f, 4.5f) : _rnd.Range(0.9f, 2.6f)) : deer ? _rnd.Range(5f, 11f) : _rnd.Range(2f, 5.5f);
            if (next == 1) a.LookTo = _rnd.Range(-0.9f, 0.9f);
        }

        private void StepDeer(WildAnimal a, float dt)
        {
            bool run = a.State == WildAnimal.Mode.Flee;
            float want = 0f, face = a.Heading;
            if (a.Route.Count > 0 && a.State != WildAnimal.Mode.Alert && a.Graze < 0.35f)
            {
                Vector2 to = a.Route[0] - a.Pos;
                float far = to.Length();
                if (far < (a.Route.Count > 1 ? 0.45f : 0.12f)) a.Route.RemoveAt(0);
                if (far > 1e-3f) face = (float)Math.Atan2(to.X, to.Y);
                float off = Math.Abs(Wrap(face - a.Heading));
                want = (run ? DeerRun : DeerWalk) * (off > 1.2f ? (run ? 0.35f : 0.12f) : 1f - 0.4f * off);
                if (a.Route.Count <= 1 && !run) want *= Math.Min(1f, 0.3f + far * 1.6f);
            }
            a.Speed += (want - a.Speed) * Math.Min(1f, dt * (run ? 4f : 2.2f));
            if (want == 0f && a.Speed < 0.02f) a.Speed = 0f;
            float rate = run ? 4f : 1.1f, step = Wrap(face - a.Heading);
            a.Heading = Wrap(a.Heading + Math.Max(-rate * dt, Math.Min(rate * dt, step * Math.Min(1f, dt * 5f))));
            Vector2 next = a.Pos + a.Forward * (a.Speed * dt);
            if (!Blocked(a.Pos, next, 0.12f)) a.Pos = next;
            a.Gait += 2f * Pi * a.Speed * dt / Lerp(0.62f, 1.9f, Clamp01((a.Speed - DeerWalk) / (DeerRun - DeerWalk)));   // sải bước dài dần khi chạy: chân không trượt
            a.Stride += ((a.Speed > 0.03f ? Lerp(0.5f, 1f, Clamp01((a.Speed - DeerWalk) / (DeerRun - DeerWalk))) * Clamp01(a.Speed / 0.3f) : 0f) - a.Stride) * Math.Min(1f, dt * 6f);
            bool eat = a.State == WildAnimal.Mode.Graze && a.Act == 0 && a.Route.Count == 0;
            a.Graze += ((eat ? 1f : 0f) - a.Graze) * Math.Min(1f, dt * (run ? 6f : 1.8f));
        }

        /// <summary>Sắp húc vào gốc cây / đá (khi ngoặt gấp) thì đứng lại, xoay người xong mới đi tiếp.</summary>
        private bool Blocked(Vector2 from, Vector2 to, float room)
        {
            foreach (Vector3 b in _blocks)
            {
                var c = new Vector2(b.X, b.Y);
                float d = Vector2.Distance(to, c);
                if (d < b.Z + room && d < Vector2.Distance(from, c)) return true;
            }
            return false;
        }

        private void StepRabbit(WildAnimal a, float dt)
        {
            bool run = a.State == WildAnimal.Mode.Flee;
            bool moving = a.Route.Count > 0 && a.State != WildAnimal.Mode.Alert;
            if (a.HopT < 0f && moving && (a.Rest -= dt) <= 0f)
            {
                Vector2 d = a.Route[0] - a.Pos;
                float far = d.Length();
                if (far < 0.05f) a.Route.RemoveAt(0);
                else
                {
                    float len = Math.Min(far, (run ? LeapFar : HopFar) * _rnd.Range(0.85f, 1.1f));
                    a.HopFrom = a.Pos;
                    a.HopTo = a.Pos + d / far * len;
                    a.FaceTo = (float)Math.Atan2(d.X, d.Y);
                    a.HopT = 0f;
                    a.HopFor = run ? 0.24f : 0.3f;
                    bool rail = Rail(a.HopFrom) || Rail(a.HopTo);   // chui dưới thanh rào: bật thấp
                    a.HopHigh = rail ? 0.015f : (run ? 0.13f : 0.07f) * Math.Min(1f, len / 0.25f);
                }
            }
            if (a.HopT >= 0f)
            {
                a.HopT = Math.Min(1f, a.HopT + dt / a.HopFor);
                float t = a.HopT;
                a.Pos = Vector2.Lerp(a.HopFrom, a.HopTo, t);
                a.Hop = 4f * t * (1f - t) * a.HopHigh;
                a.Pitch = (float)Math.Cos(t * Pi) * -(run ? 0.34f : 0.2f);   // bật: ngóc đầu, đáp: chúi đầu
                a.Heading = Wrap(a.Heading + Wrap(a.FaceTo - a.Heading) * Math.Min(1f, dt * 14f));
                a.Speed = Vector2.Distance(a.HopFrom, a.HopTo) / a.HopFor;
                if (t >= 1f)
                {
                    a.HopT = -1f;
                    a.Hop = 0f;
                    a.Rest = run ? 0.02f : _rnd.Range(0.06f, 0.4f);
                }
            }
            else
            {
                a.Speed = 0f;
                a.Pitch += (0f - a.Pitch) * Math.Min(1f, dt * 12f);
            }
            bool alert = a.State == WildAnimal.Mode.Alert, eat = a.State == WildAnimal.Mode.Graze && a.Act == 0 && !moving;
            float crouch = alert ? 0f : a.State == WildAnimal.Mode.Graze && a.Act == 1 && !moving ? 0.35f : 1f;
            a.Crouch += (crouch - a.Crouch) * Math.Min(1f, dt * 7f);
            a.Graze += ((eat ? 1f : 0f) - a.Graze) * Math.Min(1f, dt * 6f);
        }

        /// <summary>Đang ở ngay dưới đường rào.</summary>
        private bool Rail(Vector2 q) => _terrain.Layout.Contains(q, -0.35f) && !_terrain.Layout.Contains(q, 0.35f);

        private void Face(WildAnimal a, float dt, Vector2? pet, float gap)
        {
            float want = 0f;
            if (pet.HasValue && a.State == WildAnimal.Mode.Alert)
            {
                Vector2 v = pet.Value - a.Pos;
                float off = Wrap((float)Math.Atan2(v.X, v.Y) - a.Heading);
                want = Math.Max(-1.2f, Math.Min(1.2f, off));
                if (Math.Abs(off) > 1.2f && a.HopT < 0f) a.Heading = Wrap(a.Heading + Math.Sign(off) * Math.Min(Math.Abs(off) - 1.1f, dt * 1.4f));   // ở hẳn phía sau: xoay người lại
            }
            else if (a.State == WildAnimal.Mode.Graze && a.Act == 1) want = a.LookTo;
            a.Look += (want - a.Look) * Math.Min(1f, dt * (a.State == WildAnimal.Mode.Alert ? 7f : 3f));
        }

        private static float Wrap(float a)
        {
            const float two = 2f * Pi;
            a %= two;
            return a > Pi ? a - two : a < -Pi ? a + two : a;
        }
    }
}
