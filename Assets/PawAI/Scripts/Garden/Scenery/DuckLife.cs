using System;
using System.Collections.Generic;
using System.Numerics;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    /// <summary>1 con vịt trên hồ sen. Pos = chỗ thân nổi trên mặt nước. Vẽ ở GardenDucks.</summary>
    public sealed class Duck
    {
        public Vector2 Pos;

        /// <summary>Hướng đầu (radian, 0 = +Z, π/2 = +X), tốc độ (m/giây).</summary>
        public float Heading, Speed;

        /// <summary>Chúc đầu xuống nước (radian, dương = chúi mỏ), nghiêng người khi rẽ, nhấp nhô theo sóng (m).</summary>
        public float Pitch, Roll, Lift;

        /// <summary>Đầu ngoảnh sang bên (radian, dương = sang phải), cổ gập (radian, dương = cúi mỏ xuống).</summary>
        public float Look, Neck;

        /// <summary>true = vịt mẹ.</summary>
        public bool Mother;

        internal float Phase, Bold, Dip = -1f, DipIn, LookTo, LookIn;
        internal Vector2 Slot;
        internal bool Late;

        public Vector2 Forward => new Vector2((float)Math.Sin(Heading), (float)Math.Cos(Heading));
    }

    /// <summary>
    /// Vịt mẹ dắt đàn vịt con dạo quanh hồ sen (23/12, vườn yên bình hơn): vịt mẹ thong thả bơi từ chỗ thoáng này sang chỗ thoáng khác, vịt con nối đuôi theo
    /// đúng đường mẹ vừa đi, con nào tụt lại thì cuống quýt đuổi theo. Lúc dừng: mẹ chúc đầu mò rong, đàn con túm tụm quanh mẹ.
    /// Bé xuống tắm hay sà lại gần thì cả nhà dạt sang phía bên kia hồ. Đêm: nằm im bên bụi sen.
    /// C# thuần, tất định theo seed: luôn nổi trong lòng hồ, tránh đá nhô, sen, lau, lá súng.
    /// </summary>
    public sealed class DuckFamily
    {
        public enum Mode { Swim = 0, Rest = 1, Dabble = 2, Flee = 3, Sleep = 4 }

        public const float CruiseSpeed = 0.17f, FleeSpeed = 0.55f, HurrySpeed = 0.5f;

        /// <summary>Khoảng trống quanh thân cần có: vịt mẹ dài 41 cm, vịt con 15 cm.</summary>
        public const float MotherRoom = 0.13f, ChickRoom = 0.05f;

        /// <summary>Bé lại gần chừng này (m) là cả nhà dạt ra.</summary>
        public const float ShyOf = 1.15f;

        private const float TrailStep = 0.05f, DipSeconds = 3.4f;
        private const int TrailLength = 60;

        private readonly IPondWater _water;
        private readonly SceneryRng _rnd;
        private readonly List<Duck> _ducks = new List<Duck>();
        private readonly List<Vector3> _things = new List<Vector3>();   // x, z, bán kính vật nổi / nhô phải tránh
        private readonly List<Vector2> _open = new List<Vector2>();     // chỗ thoáng cho vịt mẹ ghé
        private readonly Vector2[] _trail = new Vector2[TrailLength];   // đường mẹ vừa đi, mới nhất trước
        private readonly List<Vector2> _route = new List<Vector2>();    // các chặng còn lại
        private float _left;
        private Vector2 _bed;
        private bool _settled;

        /// <summary>Con 0 = vịt mẹ, còn lại là vịt con theo thứ tự nối đuôi.</summary>
        public IReadOnlyList<Duck> Ducks => _ducks;

        public Mode State { get; private set; } = Mode.Rest;

        /// <summary>Chỗ mỏ vừa chạm nước trong bước này (bên vẽ làm gợn tròn).</summary>
        public readonly List<Vector2> Dips = new List<Vector2>();

        /// <summary>Các chỗ thoáng vịt mẹ ghé qua (test xem).</summary>
        public IReadOnlyList<Vector2> OpenSpots => _open;

        public DuckFamily(IPondWater water, IReadOnlyList<SceneryItem> items, int chicks, int seed = 51)
        {
            _water = water;
            _rnd = new SceneryRng(seed);
            PondShape pond = water.Shape;
            if (items != null)
                foreach (SceneryItem it in items)
                {
                    var q = new Vector2(it.Pos.X, it.Pos.Z);
                    if (Vector2.Distance(q, pond.Center) > pond.Radius0 + 1f) continue;
                    if (it.Kind == PropKind.Rock && it.Pos.Y + it.Size.Y > water.Level - 0.09f) _things.Add(new Vector3(q.X, q.Y, Math.Max(it.Size.X, it.Size.Z) * 0.5f));
                    else if (it.Kind == PropKind.Lotus) _things.Add(new Vector3(q.X, q.Y, 0.26f * it.Scale));
                    else if (it.Kind == PropKind.Reeds) _things.Add(new Vector3(q.X, q.Y, 0.28f * it.Scale));
                    else if (it.Kind == PropKind.LilyPad) _things.Add(new Vector3(q.X, q.Y, it.Scale * 0.92f));
                }
            for (float x = -pond.Radius0; x <= pond.Radius0; x += 0.2f)
            for (float z = -pond.Radius0; z <= pond.Radius0; z += 0.2f)
            {
                Vector2 q = pond.Center + new Vector2(x, z);
                if (Room(q) > MotherRoom + 0.05f) _open.Add(q);
            }
            KeepConnected();
            _bed = Quietest();
            Vector2 at = _open.Count > 0 ? _open[_rnd.Int(_open.Count)] : pond.Center;
            _ducks.Add(new Duck { Mother = true, Pos = at, Heading = _rnd.Range(0f, 6.283f), DipIn = 2f, Bold = 1f });
            for (int i = 0; i < _trail.Length; i++) _trail[i] = at - _ducks[0].Forward * (i * TrailStep * 0.5f);
            for (int i = 0; i < chicks; i++)
            {
                var c = new Duck { Phase = _rnd.Range(0f, 6f), Bold = _rnd.Range(0.82f, 1.2f), DipIn = _rnd.Range(3f, 9f), Heading = _ducks[0].Heading };
                c.Pos = c.Slot = Nest(i, at);
                _ducks.Add(c);
            }
            _left = _rnd.Range(3f, 6f);
        }

        /// <summary>Còn cách bờ / nước quá nông / vật nổi gần nhất bao xa (m); âm = không nổi được ở đó.</summary>
        public float Room(Vector2 p)
        {
            Vector2 d = p - _water.Shape.Center;
            float room = Math.Min(_water.Shape.ShoreRadius((float)Math.Atan2(d.Y, d.X)) - d.Length() - 0.1f, (_water.DepthAt(p) - 0.14f) * 1.2f);
            foreach (Vector3 s in _things) room = Math.Min(room, Vector2.Distance(p, new Vector2(s.X, s.Y)) - s.Z);
            return room;
        }

        /// <summary>Đi thẳng từ a tới b có vướng gì không (chừa `room` hai bên).</summary>
        private bool Clear(Vector2 a, Vector2 b, float room)
        {
            int n = Math.Max(1, (int)(Vector2.Distance(a, b) / 0.08f));
            for (int i = 0; i <= n; i++)
                if (Room(Vector2.Lerp(a, b, i / (float)n)) < room) return false;
            return true;
        }

        /// <summary>Chỉ giữ vùng nước thoáng to nhất nối liền nhau: vịt không chọn chỗ bị sen, đá quây kín.</summary>
        private void KeepConnected()
        {
            var best = new List<Vector2>();
            var left = new List<Vector2>(_open);
            while (left.Count > best.Count)
            {
                var part = new List<Vector2> { left[left.Count - 1] };
                left.RemoveAt(left.Count - 1);
                for (int i = 0; i < part.Count; i++)
                    for (int k = left.Count - 1; k >= 0; k--)
                        if (Vector2.Distance(part[i], left[k]) < 0.3f)
                        {
                            part.Add(left[k]);
                            left.RemoveAt(k);
                        }
                if (part.Count > best.Count) best = part;
            }
            _open.Clear();
            _open.AddRange(best);
        }

        /// <summary>Chỗ ngủ: gần bụi sen / lau nhất mà vẫn thoáng.</summary>
        private Vector2 Quietest()
        {
            Vector2 best = _water.Shape.Center;
            float near = float.MaxValue;
            foreach (Vector2 q in _open)
            {
                float r = Room(q);
                if (r < near) { near = r; best = q; }
            }
            return best;
        }

        /// <summary>Chỗ vịt con thứ i túm tụm quanh mẹ đang đứng ở `mother`.</summary>
        private Vector2 Nest(int i, Vector2 mother)
        {
            Vector2 best = mother;
            float room = -1f;
            for (int k = 0; k < 9; k++)
            {
                float a = i * 2.2f + k * 0.7f + _rnd.Range(-0.3f, 0.3f), r = _rnd.Range(0.27f, 0.4f);
                Vector2 q = mother + new Vector2((float)Math.Sin(a), (float)Math.Cos(a)) * r;
                float free = Math.Min(Room(q) - ChickRoom, 0.12f);
                for (int j = 1; j < _ducks.Count; j++)
                    if (j != i + 1) free = Math.Min(free, Vector2.Distance(_ducks[j].Slot, q) - 0.17f);
                if (free <= room) continue;
                room = free;
                best = q;
                if (free > 0.08f) break;
            }
            return best;
        }

        /// <param name="pet">Chỗ bé (x, z), null = không có bé.</param>
        /// <param name="night">0 = ngày, 1 = đêm.</param>
        /// <param name="dry">Bé đang ở trên cầu gỗ giữa mặt nước chứ không bơi.</param>
        public void Step(float dt, Vector2? pet, float night = 0f, bool dry = false)
        {
            Dips.Clear();
            if (dt <= 0f || _ducks.Count == 0) return;
            dt = Math.Min(dt, 0.1f);
            Duck m = _ducks[0];
            _left -= dt;
            float gap = pet.HasValue ? Vector2.Distance(pet.Value, m.Pos) : 99f;
            foreach (Duck d in _ducks)
                if (pet.HasValue) gap = Math.Min(gap, Vector2.Distance(pet.Value, d.Pos) + (d.Mother ? 0f : 0.15f));
            bool crowd = pet.HasValue && (gap < ShyOf || (!dry && _water.Shape.Contains(pet.Value) && gap < ShyOf + 0.7f));
            if (crowd && (State != Mode.Flee || _left <= 0f)) Flee(pet.Value);
            else if (State == Mode.Flee && !crowd && (_route.Count == 0 || _left <= -2f)) Rest(_rnd.Range(3f, 7f));
            else if (State != Mode.Flee && night > 0.6f && State != Mode.Sleep) Head(_bed, Mode.Sleep);
            else if (State == Mode.Sleep && night < 0.4f) Wander();
            else if (State == Mode.Swim && _route.Count == 0) { if (_rnd.Chance(0.55f)) Dabble(); else Rest(_rnd.Range(5f, 12f)); }
            else if ((State == Mode.Rest || State == Mode.Dabble) && _left <= 0f && m.Dip < 0f) Wander();

            if (State == Mode.Sleep && _route.Count == 0 && !_settled) { _settled = true; Gather(); }   // tới chỗ ngủ: đàn con rúc quanh mẹ
            StepMother(m, dt, pet);
            for (int i = 1; i < _ducks.Count; i++) StepChick(_ducks[i], i, dt);
            Spread(dt);
            if (pet.HasValue) Dodge(pet.Value, dt);
            foreach (Duck d in _ducks) Face(d, dt, pet);
        }

        private void Rest(float seconds)
        {
            State = Mode.Rest;
            _left = seconds;
            Gather();
        }

        private void Dabble()
        {
            State = Mode.Dabble;
            _left = _rnd.Range(7f, 13f);
            _ducks[0].DipIn = 0.8f;
            Gather();
        }

        private void Gather()
        {
            for (int i = 1; i < _ducks.Count; i++) _ducks[i].Slot = Nest(i - 1, _ducks[0].Pos + _ducks[0].Forward * 0.05f);
        }

        private void Wander()
        {
            State = Mode.Swim;
            _left = 30f;
            for (int k = 0; k < 12 && _open.Count > 0; k++)
            {
                Vector2 to = _open[_rnd.Int(_open.Count)];
                if (Vector2.Distance(to, _ducks[0].Pos) > 0.9f && Route(to)) return;
            }
            Rest(4f);
        }

        private void Head(Vector2 to, Mode mode)
        {
            State = mode;
            _left = 30f;
            _settled = false;
            if (!Route(to)) _route.Clear();
        }

        /// <summary>Dạt sang chỗ thoáng xa bé nhất (bơi được tới mà không băng qua mặt bé).</summary>
        private void Flee(Vector2 pet)
        {
            State = Mode.Flee;
            _left = 2.5f;
            Vector2 me = _ducks[0].Pos, best = me;
            float score = -99f;
            foreach (Vector2 q in _open)
            {
                float s = Vector2.Distance(q, pet) - 0.25f * Vector2.Distance(q, me) - (Segment(pet, me, q) < 0.8f ? 1.2f : 0f);
                if (s > score) { score = s; best = q; }
            }
            Route(best);
        }

        private static float Segment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 d = b - a;
            float t = d.LengthSquared() > 1e-6f ? Clamp01(Vector2.Dot(p - a, d) / d.LengthSquared()) : 0f;
            return Vector2.Distance(p, a + d * t);
        }

        /// <summary>Tìm đường qua các chỗ thoáng (loang trên lưới 20 cm rồi rút gọn những đoạn đi thẳng được).</summary>
        private bool Route(Vector2 to)
        {
            _route.Clear();
            Vector2 from = _ducks[0].Pos;
            if (Clear(from, to, MotherRoom)) { _route.Add(to); return true; }
            int n = _open.Count, start = -1, goal = -1;
            float ds = float.MaxValue, dg = float.MaxValue;
            for (int i = 0; i < n; i++)
            {
                float a = Vector2.Distance(_open[i], from), b = Vector2.Distance(_open[i], to);
                if (a < ds) { ds = a; start = i; }
                if (b < dg) { dg = b; goal = i; }
            }
            if (start < 0 || goal < 0) return false;
            var prev = new int[n];
            for (int i = 0; i < n; i++) prev[i] = -2;
            var queue = new Queue<int>();
            queue.Enqueue(start);
            prev[start] = -1;
            while (queue.Count > 0 && prev[goal] == -2)
            {
                int c = queue.Dequeue();
                for (int i = 0; i < n; i++)
                    if (prev[i] == -2 && Vector2.Distance(_open[i], _open[c]) < 0.3f)
                    {
                        prev[i] = c;
                        queue.Enqueue(i);
                    }
            }
            if (prev[goal] == -2) return false;
            var path = new List<Vector2>();
            for (int i = goal; i >= 0; i = prev[i]) path.Insert(0, _open[i]);
            Vector2 at = from;
            for (int i = 0; i < path.Count;)
            {
                int far = i;
                while (far + 1 < path.Count && Clear(at, path[far + 1], MotherRoom)) far++;
                at = path[far];
                _route.Add(at);
                i = far + 1;
            }
            return _route.Count > 0;
        }

        private void StepMother(Duck m, float dt, Vector2? pet)
        {
            m.Phase += dt;
            float speed = 0f, turn = 0.9f, want = m.Heading;
            if (_route.Count > 0 && m.Dip < 0f)
            {
                Vector2 to = _route[0] - m.Pos;
                float far = to.Length();
                if (far < (_route.Count > 1 ? 0.22f : 0.09f)) _route.RemoveAt(0);
                if (far > 1e-4f) want = (float)Math.Atan2(to.X, to.Y);
                bool flee = State == Mode.Flee;
                speed = flee ? FleeSpeed : CruiseSpeed;
                turn = flee ? 3.2f : 1.15f;
                float off = Math.Abs(Wrap(want - m.Heading));
                speed *= off > 1.1f ? 0.2f : 1f - 0.5f * off;   // quay đầu xong mới bơi thẳng
                if (_route.Count <= 1) speed *= Math.Min(1f, 0.3f + far * 2.2f);
            }
            else if (State == Mode.Rest && pet.HasValue && Vector2.Distance(pet.Value, m.Pos) < 3.2f)   // nghỉ mà bé ở gần: ngoái nhìn bé
            {
                Vector2 d = pet.Value - m.Pos;
                want = (float)Math.Atan2(d.X, d.Y);
                turn = 0.35f;
            }
            else if (State != Mode.Sleep) want = m.Heading + 0.12f * (float)Math.Sin(m.Phase * 0.4f);   // trôi nhẹ
            Turn(m, want, turn, dt);
            m.Speed += (speed - m.Speed) * Math.Min(1f, dt * (State == Mode.Flee ? 5f : 1.6f));
            Glide(m, MotherRoom * 0.55f, dt);

            // mò rong: chúc cả người xuống, đuôi chổng lên rồi trở dậy
            if (m.Dip >= 0f)
            {
                m.Dip += dt / DipSeconds;
                if (m.Dip >= 1f || State == Mode.Flee) { m.Dip = -1f; m.DipIn = _rnd.Range(1.2f, 2.8f); }
            }
            else if (State == Mode.Dabble && (m.DipIn -= dt) <= 0f && _left > 0f)
            {
                m.Dip = 0f;
                Dips.Add(m.Pos + m.Forward * 0.17f);
            }
            float dip = m.Dip >= 0f ? Smooth(0f, 0.18f, m.Dip) * Smooth(1f, 0.8f, m.Dip) : 0f;
            Pose(m, dip * 1.12f + (dip > 0.01f ? 0.07f * (float)Math.Sin(m.Phase * 7f) * dip : 0f), 0.006f, dt);

            if (Vector2.Distance(_trail[0], m.Pos) > TrailStep)
            {
                for (int i = _trail.Length - 1; i > 0; i--) _trail[i] = _trail[i - 1];
                _trail[0] = m.Pos;
            }
        }

        private void StepChick(Duck c, int index, float dt)
        {
            c.Phase += dt * (1f + 0.15f * c.Bold);
            bool follow = _route.Count > 0 && State != Mode.Rest && State != Mode.Dabble;
            Vector2 to;
            if (follow)   // nối đuôi mẹ theo đúng đường mẹ vừa đi, hơi so le hai bên
            {
                int k = Math.Min(_trail.Length - 2, (int)((0.3f + 0.19f * (index - 1)) / TrailStep));
                Vector2 d = _trail[k] - _trail[k + 1];
                d = d.LengthSquared() > 1e-8f ? Vector2.Normalize(d) : c.Forward;
                Vector2 side = new Vector2(d.Y, -d.X) * (0.035f * (index % 2 == 0 ? 1f : -1f));
                to = Room(_trail[k] + side) > ChickRoom ? _trail[k] + side : _trail[k];
                c.Slot = to;
            }
            else to = c.Slot;
            Vector2 gap = to - c.Pos;
            float far = gap.Length();
            // tụt lại xa thì cuống quýt đuổi theo, tới gần thì thôi
            if (far > 0.24f) c.Late = true;
            else if (far < 0.07f) c.Late = false;
            float speed = far < 0.045f ? 0f : (follow ? Math.Max(_ducks[0].Speed * 1.02f, 0.05f) : 0.09f) + (c.Late ? HurrySpeed * c.Bold * Math.Min(1f, far * 1.6f) : 0f);
            if (State == Mode.Flee) speed = Math.Max(speed, far > 0.1f ? FleeSpeed * 1.15f : 0f);
            float want = far > 0.05f ? (float)Math.Atan2(gap.X, gap.Y) : c.Heading + 0.5f * (float)Math.Sin(c.Phase * 0.7f) * dt;
            if (far <= 0.05f && State != Mode.Sleep)   // đứng chỗ: loay hoay, thỉnh thoảng nhúng mỏ
            {
                want = c.Heading + 0.9f * (float)Math.Sin(c.Phase * 0.55f + index);
                if (c.Dip < 0f && (c.DipIn -= dt) <= 0f)
                {
                    c.Dip = 0f;
                    c.DipIn = _rnd.Range(4f, 10f);
                    Dips.Add(c.Pos + c.Forward * 0.07f);
                }
            }
            if (c.Dip >= 0f && (c.Dip += dt / 1.1f) >= 1f) c.Dip = -1f;
            Turn(c, want, far > 0.05f ? 4.5f : 0.7f, dt);
            float off = Math.Abs(Wrap(want - c.Heading));
            c.Speed += (speed * (off > 1.2f ? 0.25f : 1f) - c.Speed) * Math.Min(1f, dt * 5f);
            Glide(c, 0f, dt);
            float dip = c.Dip >= 0f ? (float)Math.Sin(c.Dip * Pi) : 0f;
            Pose(c, dip * 0.5f, c.Late ? 0.007f : 0.004f, dt);
        }

        private void Turn(Duck d, float want, float rate, float dt)
        {
            float off = Wrap(want - d.Heading), step = Math.Max(-rate * dt, Math.Min(rate * dt, off * Math.Min(1f, dt * 4f)));
            d.Heading = Wrap(d.Heading + step);
            d.Roll += (Math.Max(-0.12f, Math.Min(0.12f, -step / dt * 0.06f)) - d.Roll) * Math.Min(1f, dt * 3f);
        }

        /// <summary>Lướt tới trước; sắp chạm bờ / đá thì trượt về phía thoáng hơn.</summary>
        private void Glide(Duck d, float room, float dt)
        {
            Vector2 next = d.Pos + d.Forward * (d.Speed * dt);
            float now = Room(d.Pos);
            if (Room(next) < room && Room(next) < now)
            {
                const float e = 0.03f;
                var slope = new Vector2(Room(d.Pos + new Vector2(e, 0f)) - Room(d.Pos - new Vector2(e, 0f)), Room(d.Pos + new Vector2(0f, e)) - Room(d.Pos - new Vector2(0f, e)));
                Vector2 away = slope.LengthSquared() > 1e-10f ? Vector2.Normalize(slope) : Vector2.Zero, f = d.Forward;
                f -= away * Math.Min(0f, Vector2.Dot(f, away));   // bỏ phần đâm vào vật
                next = d.Pos + f * (d.Speed * dt) + away * (0.05f * dt);
                if (Room(next) < Math.Min(room, now)) next = d.Pos + away * (0.05f * dt);
            }
            d.Pos = next;
        }

        private static void Pose(Duck d, float pitch, float bob, float dt)
        {
            float row = (float)Math.Sin(d.Phase * (d.Mother ? 5.2f : 9f)) * Math.Min(1f, d.Speed / CruiseSpeed);   // mỗi nhịp chân chèo thân gật nhẹ
            d.Pitch += (pitch + row * (d.Mother ? 0.012f : 0.03f) - d.Pitch) * Math.Min(1f, dt * 8f);
            d.Lift = bob * (float)Math.Sin(d.Phase * 1.7f) + bob * 0.4f * (float)Math.Sin(d.Phase * 2.9f + 1f);
        }

        /// <summary>Đầu: ngó nghiêng; bé ở gần thì nhìn theo bé; ngủ thì rụt cổ, mỏ tựa ngực.</summary>
        private void Face(Duck d, float dt, Vector2? pet)
        {
            bool asleep = State == Mode.Sleep && _route.Count == 0;
            if ((d.LookIn -= dt) <= 0f)
            {
                d.LookIn = _rnd.Range(1.4f, 4.5f);
                float far = d.Speed > 0.08f ? 0.3f : 0.85f;
                d.LookTo = _rnd.Chance(0.35f) ? 0f : _rnd.Range(-far, far);
            }
            float want = asleep ? 0f : d.LookTo;
            if (!asleep && pet.HasValue && Vector2.Distance(pet.Value, d.Pos) < 2.6f)
            {
                Vector2 v = pet.Value - d.Pos;
                float a = Wrap((float)Math.Atan2(v.X, v.Y) - d.Heading);
                if (Math.Abs(a) < 2.2f) want = Math.Max(-1f, Math.Min(1f, a));
            }
            d.Look += (want - d.Look) * Math.Min(1f, dt * 3.5f);
            float neck = asleep ? -0.3f : 0.09f * (float)Math.Sin(d.Phase * (d.Mother ? 5.2f : 9f)) * Math.Min(1f, d.Speed / CruiseSpeed);   // bơi: đầu gật theo nhịp chân
            if (d.Dip >= 0f) neck += d.Mother ? -0.25f : 0.35f * (float)Math.Sin(d.Dip * Pi);
            d.Neck += (neck - d.Neck) * Math.Min(1f, dt * 6f);
        }

        /// <summary>Vịt không nằm chồng lên nhau: con con dạt ra khỏi mẹ và khỏi con bên cạnh.</summary>
        private void Spread(float dt)
        {
            for (int i = 1; i < _ducks.Count; i++)
                for (int j = 0; j < i; j++)
                {
                    Duck a = _ducks[i], b = _ducks[j];
                    Vector2 d = a.Pos - b.Pos;
                    // mẹ là khối dài: đo theo thân (kéo điểm gần nhất dọc sống lưng)
                    if (b.Mother)
                    {
                        float along = Math.Max(-0.12f, Math.Min(0.1f, Vector2.Dot(d, b.Forward)));
                        d = a.Pos - (b.Pos + b.Forward * along);
                    }
                    float min = b.Mother ? 0.155f : 0.125f, r = d.Length();
                    if (r >= min) continue;
                    Vector2 n = r > 1e-4f ? d / r : new Vector2((float)Math.Sin(i), (float)Math.Cos(i));
                    Vector2 push = n * Math.Min(min - r, 0.7f * dt);
                    if (Room(a.Pos + push) > 0f) a.Pos += push;
                    else if (!b.Mother && Room(b.Pos - push) > 0f) b.Pos -= push;
                }
        }

        /// <summary>Bé bơi sát tới nơi: từng con lách sang bên, không bị bé bơi xuyên qua.</summary>
        private void Dodge(Vector2 pet, float dt)
        {
            const float body = 0.52f;
            foreach (Duck d in _ducks)
            {
                Vector2 away = d.Pos - pet;
                float r = away.Length();
                if (r >= body) continue;
                Vector2 n = r > 1e-3f ? away / r : d.Forward, side = new Vector2(n.Y, -n.X);
                float step = Math.Min(body - r, 1.1f * dt), keep = Math.Min(Room(d.Pos), d.Mother ? MotherRoom * 0.55f : 0f);
                // hướng thoáng nhất trong 5 hướng ra xa bé
                Vector2 best = d.Pos;
                float score = -99f;
                for (int k = -2; k <= 2; k++)
                {
                    Vector2 dir = Vector2.Normalize(n + side * (k * 0.8f)), q = d.Pos + dir * step;
                    float room = Room(q);
                    if (room < keep) continue;
                    float v = Vector2.Distance(q, pet) + 0.15f * Math.Min(0.3f, room);
                    if (v > score) { score = v; best = q; }
                }
                d.Pos = best;
            }
        }

        private static float Wrap(float a)
        {
            const float two = 2f * Pi;
            a %= two;
            return a > Pi ? a - two : a < -Pi ? a + two : a;
        }
    }
}
