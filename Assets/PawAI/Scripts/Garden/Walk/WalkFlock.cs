using System;
using System.Collections.Generic;
using System.Numerics;
using PawAI.Garden.Scenery;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden
{
    /// <summary>Ao sen trên đường đi dạo, nhìn như 1 mặt nước nuôi được cá koi + vịt (dùng chung đường bơi với hồ trong vườn).</summary>
    public sealed class WalkPondWater : IPondWater
    {
        private readonly WalkMap _map;

        public PondShape Shape { get; }
        public float Level => _map.PondLevel;

        public WalkPondWater(WalkMap map)
        {
            _map = map;
            Shape = new PondShape(map.PondCenter, map.PondRadius / 1.18f, map.PondLevel, 0.8f, 0f);   // mép lượn nằm gọn trong ao tròn
        }

        public float DepthAt(Vector2 p) => _map.Water(p.X, p.Y, out float surface) ? Math.Max(0f, surface - _map.Height(p.X, p.Y)) : 0f;

        /// <summary>Thứ phải bơi vòng qua: lá súng, khóm sen; `pier` = cả gầm cầu gỗ (vịt chui không lọt, cá thì lọt).</summary>
        public List<SceneryItem> Things(IReadOnlyList<SceneryItem> items, bool pier)
        {
            var o = new List<SceneryItem>();
            foreach (SceneryItem it in items)
                if (it.Kind == PropKind.LilyPad) o.Add(it);
            for (int i = 0; i < WalkNookProps.LotusCount; i++)
            {
                Vector2 q = WalkNookProps.LotusAt(_map, i);
                o.Add(new SceneryItem { Kind = PropKind.Lotus, Pos = new Vector3(q.X, Level, q.Y), Scale = 1.2f });
            }
            if (!pier) return o;
            foreach (WalkDeck d in _map.Decks)
            {
                int n = Math.Max(1, (int)(Vector2.Distance(d.A, d.B) / 0.4f));
                for (int i = 0; i <= n; i++)
                {
                    Vector2 q = Vector2.Lerp(d.A, d.B, i / (float)n);
                    o.Add(new SceneryItem { Kind = PropKind.Rock, Pos = new Vector3(q.X, Level, q.Y), Size = new Vector3(d.Width + 0.1f, 0.5f, d.Width + 0.1f), Scale = 1f });
                }
            }
            return o;
        }
    }

    /// <summary>1 con chim nhỏ kiếm ăn trên đường mòn (hình = BirdGen: đứng / bay).</summary>
    public sealed class RoadBird
    {
        public BirdKind Kind;
        public Vector3 Pos;

        /// <summary>Hướng đầu (radian quanh trục đứng, 0 = +Z), độ chúc đầu, góc cánh (dương = giơ lên), cánh khép 0..1.</summary>
        public float Heading, Pitch, Flap, Fold;

        public bool Flying, Gone;

        internal enum Act { Look, Peck, Hop }
        internal Act Doing;
        internal float Time, For, Phase, Turn, Wait = -1f, Air;
        internal int Pecks;
        internal Vector3 From, To, Vel, Want;
    }

    /// <summary>
    /// 1 đàn chim nhỏ đang mổ hạt giữa đường (23/12, đi dạo thật hơn): nhảy lò cò, mổ mổ, ngó nghiêng; bé tới gần thì con sát nhất giật mình bay lên,
    /// kéo cả đàn vụt lên theo, lượn chéo qua tầm mắt rồi mất hút sau tán cây. C# thuần, tất định theo seed.
    /// </summary>
    public sealed class WalkFlock
    {
        /// <summary>Bé cách con gần nhất chừng này (m) thì cả đàn bay lên.</summary>
        public const float ShyOf = 2.6f;

        /// <summary>Bay chừng này giây là đi khỏi hẳn.</summary>
        public const float AirSeconds = 6.5f;

        private const float Room = 0.2f, HopLength = 0.13f, Spread = 0.75f;

        private readonly Func<float, float, float> _ground;
        private readonly SceneryRng _rnd;
        private readonly List<RoadBird> _birds = new List<RoadBird>();
        private Vector2 _mid, _way;

        public IReadOnlyList<RoadBird> Birds => _birds;

        /// <summary>Giữa đàn lúc còn dưới đất.</summary>
        public Vector2 Center => _mid;

        public bool Flushed { get; private set; }

        /// <summary>Bay đi hết rồi.</summary>
        public bool Done { get; private set; }

        /// <param name="ground">Độ cao mặt đất theo (x, z).</param>
        /// <param name="way">Hướng đường mòn ở đó (đàn bay chếch theo hướng này để bạn nhìn thấy).</param>
        public WalkFlock(Func<float, float, float> ground, Vector2 center, Vector2 way, int count, int seed)
        {
            _ground = ground;
            _rnd = new SceneryRng(seed);
            _mid = center;
            _way = way.LengthSquared() > 1e-6f ? Vector2.Normalize(way) : Vector2.UnitY;
            BirdKind kind = (BirdKind)_rnd.Int(3);
            for (int i = 0; i < count; i++)
            {
                Vector2 q = center;
                for (int k = 0; k < 12; k++)
                {
                    q = center + _rnd.InDisc() * Spread;
                    if (!Crowded(null, q)) break;
                }
                var b = new RoadBird { Kind = _rnd.Chance(0.8f) ? kind : (BirdKind)_rnd.Int(3), Pos = On(q), Heading = _rnd.Range(0f, 6.283f), Phase = _rnd.Range(0f, 6f) };
                b.Turn = b.Heading;
                b.For = _rnd.Range(0.2f, 1.2f);
                _birds.Add(b);
            }
        }

        /// <summary>Đàn thả thẳng lên trời từ `from` (vút lên từ ruộng, từ tán cây ở chốn nhỏ), bay về hướng `way`.</summary>
        public static WalkFlock Release(Func<float, float, float> ground, Vector3 from, Vector2 way, int count, int seed)
        {
            var f = new WalkFlock(ground, new Vector2(from.X, from.Z), way, count, seed);
            foreach (RoadBird b in f._birds) b.Pos = from + (b.Pos - f.On(f._mid)) * 1.6f;
            f.Flush(f._mid - f._way * 3f);
            return f;
        }

        private Vector3 On(Vector2 p) => new Vector3(p.X, _ground(p.X, p.Y), p.Y);

        private bool Crowded(RoadBird me, Vector2 q)
        {
            foreach (RoadBird o in _birds)
                if (o != me && Vector2.Distance(new Vector2(o.Pos.X, o.Pos.Z), q) < Room) return true;
            return false;
        }

        /// <summary>Cả đàn bay lên, tránh xa `from`: con gần nhất trước, mấy con sau chậm hơn chút xíu.</summary>
        public void Flush(Vector2 from)
        {
            if (Flushed) return;
            Flushed = true;
            var side = new Vector2(_way.Y, -_way.X);
            float lean = Vector2.Dot(_mid - from, side) >= 0f ? 1f : -1f;
            foreach (RoadBird b in _birds)
            {
                Vector2 q = new Vector2(b.Pos.X, b.Pos.Z);
                b.Wait = 0.02f + 0.11f * Vector2.Distance(q, from) * _rnd.Range(0.5f, 1.2f);
                Vector2 to = Vector2.Normalize(_way + side * (lean * _rnd.Range(0.35f, 0.95f)));
                b.Want = new Vector3(to.X, 0f, to.Y);
            }
        }

        /// <returns>true ở đúng khung hình đàn giật mình bay lên.</returns>
        public bool Step(float dt, Vector2 pet)
        {
            if (dt <= 0f || Done) return false;
            dt = Math.Min(dt, 0.1f);
            bool startled = false;
            if (!Flushed)
                foreach (RoadBird b in _birds)
                    if (Vector2.Distance(new Vector2(b.Pos.X, b.Pos.Z), pet) < ShyOf)
                    {
                        Flush(pet);
                        startled = true;
                        break;
                    }
            bool left = false;
            foreach (RoadBird b in _birds)
            {
                if (b.Gone) continue;
                left = true;
                if (b.Wait >= 0f && !b.Flying && (b.Wait -= dt) <= 0f) TakeOff(b);
                if (b.Flying) Fly(b, dt);
                else Forage(b, dt);
            }
            Done = !left;
            return startled;
        }

        private void TakeOff(RoadBird b)
        {
            b.Flying = true;
            b.Air = 0f;
            b.Pos.Y += BirdGen.BodyHeight;
            b.Vel = b.Want * 1.4f + new Vector3(_rnd.Range(-0.4f, 0.4f), _rnd.Range(2.1f, 2.7f), _rnd.Range(-0.4f, 0.4f));
        }

        /// <summary>Bay: bật thẳng lên, chuyển dần sang lướt chéo; đập nhanh vài nhịp rồi khép cánh lướt 1 nhịp như chim sẻ thật.</summary>
        private void Fly(RoadBird b, float dt)
        {
            b.Air += dt;
            b.Phase += dt;
            float speed = 1.6f + 3.6f * Smooth(0f, 1.6f, b.Air), high = _ground(b.Pos.X, b.Pos.Z) + 5.2f;
            float climb = b.Pos.Y < high ? 1.9f : 0.5f;
            var want = new Vector3(b.Want.X * speed, climb + 0.5f * (float)Math.Sin(b.Phase * 3.1f), b.Want.Z * speed);
            b.Vel += (want - b.Vel) * Math.Min(1f, dt * 2.2f);
            b.Pos += b.Vel * dt;
            float flat = (float)Math.Sqrt(b.Vel.X * b.Vel.X + b.Vel.Z * b.Vel.Z);
            b.Heading = Turn(b.Heading, (float)Math.Atan2(b.Vel.X, b.Vel.Z), dt * 7f);
            b.Pitch += (-(float)Math.Atan2(b.Vel.Y, Math.Max(0.4f, flat)) * 0.75f - b.Pitch) * Math.Min(1f, dt * 8f);
            bool glide = b.Air > 1.3f && b.Phase % 0.85f > 0.6f;
            b.Fold += ((glide ? 1f : 0f) - b.Fold) * Math.Min(1f, dt * 20f);
            b.Flap = (0.15f + 0.95f * (float)Math.Sin(b.Phase * (b.Air < 1.2f ? 60f : 46f))) * (1f - b.Fold);
            if (b.Air > AirSeconds) b.Gone = true;
        }

        private void Forage(RoadBird b, float dt)
        {
            b.Time += dt;
            float u = Clamp01(b.Time / b.For);
            b.Heading = Turn(b.Heading, b.Turn, dt * 9f);
            float pitch = 0f;
            if (b.Doing == RoadBird.Act.Peck) pitch = 0.95f * (float)Math.Pow(Math.Abs(Math.Sin(b.Time / b.For * b.Pecks * Pi)), 1.6);
            else if (b.Doing == RoadBird.Act.Hop)
            {
                Vector3 p = Vector3.Lerp(b.From, b.To, u);
                p.Y += 0.035f * (float)Math.Sin(u * Pi);
                b.Pos = p;
            }
            b.Pitch += (pitch - b.Pitch) * Math.Min(1f, dt * 30f);
            if (b.Time < b.For) return;
            b.Time = 0f;
            float r = _rnd.Next();
            if (r < 0.42f)
            {
                b.Doing = RoadBird.Act.Peck;
                b.Pecks = 1 + _rnd.Int(4);
                b.For = b.Pecks * 0.27f;
            }
            else if (r < 0.8f)
            {
                b.Doing = RoadBird.Act.Hop;
                b.For = 0.16f;
                b.From = b.To = b.Pos;
                var at = new Vector2(b.Pos.X, b.Pos.Z);
                for (int k = 0; k < 8; k++)
                {
                    float a = b.Heading + _rnd.Range(-1.3f, 1.3f) + (k > 3 ? Pi : 0f);
                    Vector2 q = at + new Vector2((float)Math.Sin(a), (float)Math.Cos(a)) * (HopLength * _rnd.Range(0.7f, 1.25f));
                    if (Vector2.Distance(q, _mid) > Spread + 0.25f || Crowded(b, q)) continue;
                    b.To = On(q);
                    b.Turn = a;
                    break;
                }
            }
            else
            {
                b.Doing = RoadBird.Act.Look;
                b.For = _rnd.Range(0.35f, 1.3f);
                b.Turn = b.Heading + _rnd.Range(-0.9f, 0.9f);
            }
        }

        private static float Turn(float from, float to, float k)
        {
            float d = (to - from) % (2f * Pi);
            if (d > Pi) d -= 2f * Pi;
            if (d < -Pi) d += 2f * Pi;
            return from + d * Math.Min(1f, k);
        }

        /// <summary>
        /// Chỗ có chim trên 1 đoạn đường (quãng đường s): không sát 2 đầu đoạn, không trùng góc nhỏ, chốn nhỏ, chỗ qua suối. Trống nếu đoạn ngắn / kín chỗ.
        /// </summary>
        public static List<float> PlacesOn(WalkMap map, int edge, float from, SceneryRng rnd)
        {
            var o = new List<float>();
            WalkEdge e = map.Edges[edge];
            int want = e.Length < 40f ? 0 : e.Length < 90f ? 1 : 2;
            for (int i = 0; i < want; i++)
            {
                float a = Math.Max(from + 15f, e.Length * i / want + 9f), b = e.Length * (i + 1) / want - 9f;
                for (int k = 0; k < 24 && a < b; k++)
                {
                    float s = rnd.Range(a, b);
                    if (!Free(map, edge, s)) continue;
                    o.Add(s);
                    break;
                }
            }
            return o;
        }

        private static bool Free(WalkMap map, int edge, float s)
        {
            foreach (WalkSpot p in map.Spots)
                if (p.Edge == edge && Math.Abs(p.S - s) < 4.5f) return false;
            foreach (WalkNook k in map.Nooks)
                if (k.Edge == edge && Math.Abs(k.S - s) < 6.5f) return false;
            return !map.OnCrossing(map.Edges[edge].Point(s));
        }
    }

    /// <summary>Đàn cò trắng lượn trên hồ thung lũng, nhìn từ mỏm đá mây và đỉnh đồi: đội hình chữ V nối nhau theo 1 vòng dài, cánh vỗ chậm rồi lướt.</summary>
    public static class WalkEgrets
    {
        public const int Count = 7;

        /// <summary>1 vòng lượn hết bao lâu (giây).</summary>
        public const float Lap = 27f;

        private static Vector3 Path(float t)
        {
            float a = t / Lap * 2f * Pi;
            Vector2 q = WalkValley.At(WalkValley.LakeU + 3f + 12f * (float)Math.Sin(a), 24f * (float)Math.Cos(a));
            return new Vector3(q.X, WalkValley.LakeLevel + 5.7f + 1.5f * (float)Math.Sin(a * 2f + 0.7f), q.Y);
        }

        /// <param name="flap">Góc cánh (radian, dương = giơ lên): vỗ mấy nhịp rồi dang ra lướt.</param>
        public static Vector3 At(int i, float t, out float heading, out float roll, out float flap)
        {
            int row = (i + 1) / 2, side = i % 2 == 0 ? 1 : -1;
            float lag = t - row * 0.34f;
            Vector3 p = Path(lag), ahead = Path(lag + 0.1f), d = Vector3.Normalize(ahead - p), far = Vector3.Normalize(Path(lag + 0.9f) - Path(lag + 0.8f));
            heading = (float)Math.Atan2(d.X, d.Z);
            float bend = (float)Math.Atan2(far.X, far.Z) - heading;
            if (bend > Pi) bend -= 2f * Pi;
            if (bend < -Pi) bend += 2f * Pi;
            roll = Math.Max(-0.5f, Math.Min(0.5f, -bend * 1.6f));
            var right = new Vector3(d.Z, 0f, -d.X);
            float beat = lag * 1.55f + i * 0.21f, rest = Smooth(0.15f, 0.5f, (float)Math.Sin(lag * 0.62f + i * 0.35f));
            flap = Lerp(0.08f + 0.52f * (float)Math.Sin(beat * 2f * Pi), 0.12f, rest);
            return p + right * (side * row * 1.15f) + new Vector3(0f, 0.1f * (float)Math.Sin(t * 0.9f + i * 1.7f), 0f);
        }
    }
}
