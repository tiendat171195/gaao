using System;
using System.Collections.Generic;
using System.Numerics;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Garden
{
    /// <summary>
    /// Thân 1 bé trong công viên hoặc vườn có khách (G108, G116, C# thuần): đang đi đâu, đang chơi chỗ nào, hay đang chơi với bé khác. Màn hình chỉ vẽ theo <see cref="Pos"/>, <see cref="Up"/>,
    /// <see cref="Face"/>, <see cref="Anim"/>.
    /// </summary>
    public sealed class ParkBody
    {
        private List<Vector2> _route;
        private int _leg;
        private bool _run;
        private int _spot = -1, _seat;
        private float _hopFrom, _hop = 1f;
        private Vector2 _hopAt;
        private readonly WalkGrid _grid;

        /// <param name="grid">Đi theo mặt bằng nào (mặc định: công viên).</param>
        public ParkBody(Vector2 at, float walk, float run, WalkGrid grid = null)
        {
            _grid = grid ?? ParkMap.Grid;
            Pos = at;
            Face = at + new Vector2(0f, 1f);
            WalkSpeed = walk;
            RunSpeed = run;
        }

        /// <summary>G111: nét của bé theo thẻ trên máy chủ (máy nào cũng đọc ra như nhau). null = bé đi dáng chung.</summary>
        public PetWays Ways { get; set; }

        /// <summary>G116: đầu óc chơi cờ của bé (null = đoán theo nét).</summary>
        public BoardMind Mind { get; set; }

        public float WalkSpeed { get; }
        public float RunSpeed { get; }

        /// <summary>Từ tâm bé tới mũi (màn hình đo trên hình thật).</summary>
        public float Reach { get; set; } = 0.4f;

        public Vector2 Pos { get; internal set; }

        /// <summary>Cao hơn mặt đất (bạt nhún, cầu trượt).</summary>
        public float Up { get; private set; }
        public Vector2 Face { get; internal set; }
        public ParkAnim Anim { get; internal set; }
        public float Speed { get; private set; }

        /// <summary>Đang chơi ở chỗ nào (-1 = không, hoặc còn đang đi tới).</summary>
        public int Spot => _route == null && Meet == null ? _spot : -1;
        public float SpotTime { get; private set; }

        /// <summary>Đang chơi với bé khác.</summary>
        public ParkMeet Meet { get; internal set; }
        public bool Moving => _route != null;

        /// <summary>Đích cuối đang đi tới (đứng yên = chỗ đang đứng).</summary>
        public Vector2 Goal => _route != null ? _route[_route.Count - 1] : Pos;

        /// <summary>Đang đứng rảnh thì quay mặt về điểm này.</summary>
        public void TurnTo(Vector2 at)
        {
            if (_route == null && _spot < 0 && Meet == null && Vector2.Distance(at, Pos) > 0.05f) Face = at;
        }

        /// <summary>Bé này có nơi khác dẫn đi (bé thật trong vườn nhà): chép chỗ đứng + hướng nhìn.</summary>
        public void Follow(Vector2 at, Vector2 face)
        {
            if (Meet != null) return;
            _route = null;
            _spot = -1;
            Pos = at;
            Face = face;
            Anim = ParkAnim.Stand;
        }

        public void WalkTo(Vector2 to, bool run)
        {
            Leave();
            Go(to, run);
        }

        public void TakeSpot(int spot, int seat)
        {
            Leave();
            _seat = seat;
            Go(ParkSpots.Entry(spot, seat), Vector2.Distance(Pos, ParkPlan.Spots[spot]) > 6f);
            _spot = spot;
        }

        /// <summary>Tới thẳng chỗ chơi, khỏi đi (vào công viên thì bé kia đã chơi sẵn ở đó).</summary>
        public void BeAtSpot(int spot, int seat, float since)
        {
            Leave();
            _spot = spot;
            _seat = seat;
            SpotTime = since;
            _hop = 1f;
            ParkPose p = ParkSpots.At(spot, seat, since);
            Pos = p.At;
            Up = p.Up;
        }

        public void Snap(Vector2 at)
        {
            Leave();
            _route = null;
            Pos = at;
            Up = 0f;
            _hop = 1f;
        }

        private void Leave()
        {
            Meet?.End();
            if (Up > 0.02f)   // đang ở trên cao: nhảy xuống chỗ trống gần nhất rồi mới đi
            {
                _hopFrom = Up;
                _hopAt = _grid.Stand(Pos);
                _hop = 0f;
            }
            _spot = -1;
            SpotTime = 0f;
            _route = null;
        }

        private void Go(Vector2 to, bool run)
        {
            _route = _grid.Route(_hop < 1f ? _hopAt : Pos, to);
            _leg = 0;
            _run = run;
        }

        /// <summary>Đứng yên tại chỗ.</summary>
        internal void Halt()
        {
            _route = null;
            _spot = -1;
        }

        public void Tick(float dt, List<ParkBeat> beats)
        {
            Vector2 was = Pos;
            if (_hop < 1f)
            {
                _hop = Math.Min(1f, _hop + dt / 0.35f);
                Pos = Vector2.Lerp(Pos, _hopAt, Math.Min(1f, dt * 9f));
                Up = _hopFrom * (1f - _hop) * (1f + 1.2f * _hop);
                Anim = ParkAnim.Air;
                if (_hop >= 1f) Up = 0f;
                return;
            }
            if (_route != null)
            {
                float left = (_run ? RunSpeed : WalkSpeed) * dt;
                while (left > 0f && _route != null)
                {
                    Vector2 d = _route[_leg] - Pos;
                    float l = d.Length();
                    if (l > 1e-3f) Face = Pos + d / l * 2f;
                    if (l > left)
                    {
                        Pos += d / l * left;
                        break;
                    }
                    Pos = _route[_leg];
                    left -= l;
                    if (++_leg >= _route.Count) _route = null;
                }
                Anim = _route == null ? ParkAnim.Stand : _run ? ParkAnim.Run : ParkAnim.Walk;
            }
            else if (_spot >= 0)
            {
                float t = SpotTime;
                SpotTime += dt;
                ParkPose p = ParkSpots.At(_spot, _seat, SpotTime);
                float ease = Math.Min(1f, SpotTime / 0.45f);   // bước vào chỗ chơi: lướt từ chỗ đứng lên
                Pos = ease >= 1f ? p.At : Vector2.Lerp(Pos, p.At, ease);
                Up = ease >= 1f ? p.Up : Up + (p.Up - Up) * ease;
                Face = p.Face;
                Anim = p.Anim;
                if (beats != null) ParkSpots.Beats(_spot, _seat, t, SpotTime, beats);
            }
            else if (Meet == null) Anim = ParkAnim.Stand;
            Speed = dt > 1e-5f ? Vector2.Distance(was, Pos) / dt : 0f;
        }
    }

    /// <summary>
    /// 2 bé chơi chung 1 lượt (G108, G116): cùng chạy ra bãi cỏ rồi chơi đúng trò đã rủ bằng <see cref="PlayDate"/>. Chạy theo bước cố định từ cùng 1 số ngẫu nhiên nên
    /// máy 2 người chơi và người đứng xem đều thấy cùng diễn biến (ai tóm được ai, ai lăn ra thua).
    /// </summary>
    public sealed class ParkMeet
    {
        private const float Step = 1f / 30f;

        private readonly MeetPet _a, _b;
        private readonly PlayDate _date;
        private readonly Vector2 _field;
        private float _acc, _gather;
        private readonly List<ParkBeat> _none = new List<ParkBeat>();

        /// <param name="place">Ở đâu (mặc định: công viên): bãi số `ground` lấy theo nơi đó.</param>
        public ParkMeet(ParkBody a, ParkBody b, string nameA, string nameB, MeetAct act, int ground, int bond, int seed, MeetPlace place = null)
        {
            A = a ?? throw new ArgumentNullException(nameof(a));
            B = b ?? throw new ArgumentNullException(nameof(b));
            Act = act;
            Vector2[] grounds = (place ?? MeetPlace.Park).Grounds;
            _field = grounds[Math.Max(0, Math.Min(grounds.Length - 1, ground))];
            _a = new MeetPet { Walk = a.WalkSpeed, Run = a.RunSpeed, Ways = a.Ways, Mind = a.Mind };
            _b = new MeetPet { Walk = b.WalkSpeed, Run = b.RunSpeed, Ways = b.Ways, Mind = b.Mind };
            _date = new PlayDate(_a, _b, nameA, nameB, bond, new SeededRandom((ulong)(uint)seed), act, _field);
            _date.Finished += x => Played |= x == act;
            Vector2 side = new Vector2(1.5f, 0.3f);
            bool flip = a.Pos.X > b.Pos.X;
            a.WalkTo(_field + (flip ? side : -side), true);
            b.WalkTo(_field - (flip ? side : -side), true);
            a.Meet = b.Meet = this;
            Say = nameA + " và " + nameB + " rủ nhau ra bãi cỏ";
        }

        public ParkBody A { get; }
        public ParkBody B { get; }
        public MeetAct Act { get; }

        /// <summary>Kịch bản buổi chơi (bàn cờ, ý nghĩ, bộ não AI nối vào đây).</summary>
        public PlayDate Date => _date;
        public bool Gathering { get; private set; } = true;

        /// <summary>Đã chơi trọn trò (bé còn ngại, không cho liếm / nằm cạnh thì không tính).</summary>
        public bool Played { get; private set; }
        public bool Over { get; private set; }
        public string Say { get; private set; }
        public MeetPet PetOf(ParkBody b) => b == A ? _a : _b;
        public bool TryBeat(out MeetBeat beat) => _date.TryBeat(out beat);

        public void Update(float dt)
        {
            if (Over) return;
            if (Gathering)
            {
                _gather += dt;
                A.Tick(dt, _none);
                B.Tick(dt, _none);
                if ((A.Moving || B.Moving) && _gather < 20f)
                {
                    if (!A.Moving) A.Face = B.Pos;
                    if (!B.Moving) B.Face = A.Pos;
                    return;
                }
                Gathering = false;
                _a.Pos = A.Pos;
                _b.Pos = B.Pos;
                _a.Reach = A.Reach;
                _b.Reach = B.Reach;
                _a.Half = A.Reach * 0.4f;
                _b.Half = B.Reach * 0.4f;
                A.Halt();
                B.Halt();
            }
            _acc += Math.Min(0.25f, dt);
            while (_acc >= Step && !_date.Over)
            {
                _acc -= Step;
                _date.Update(Step);
                Walk(_a);
                Walk(_b);
                Vector2 apart = _date.Apart() * 0.33f;
                _a.Pos += apart;
                _b.Pos -= apart;
            }
            Say = _date.Say;
            Show(A, _a);
            Show(B, _b);
            if (_date.Over) End();
        }

        private static void Walk(MeetPet m)
        {
            if (!m.Moving) return;
            Vector2 d = m.Goal - m.Pos;
            float l = d.Length(), by = Math.Min(m.Speed, l * 7f) * Step;
            if (l > 0.02f) m.Pos += d / l * Math.Min(l, by);
        }

        private static void Show(ParkBody b, MeetPet m)
        {
            b.Pos = m.Pos;
            b.Face = m.Moving && Vector2.Distance(m.Goal, m.Pos) > 0.55f ? m.Goal : m.Face;
            b.Anim = m.Pose == MeetPose.Lie ? ParkAnim.Lie : m.Pose == MeetPose.Sit ? ParkAnim.Sit : m.Pose == MeetPose.Belly ? ParkAnim.Belly : m.Pose == MeetPose.Crouch ? ParkAnim.Crouch
                : !m.Moving ? ParkAnim.Stand : m.Speed > (m.Walk + m.Run) * 0.45f ? ParkAnim.Run : ParkAnim.Walk;
        }

        /// <summary>Xong, hoặc 1 bé bỏ đi giữa chừng.</summary>
        public void End()
        {
            if (Over) return;
            Over = true;
            if (A.Meet == this) Free(A);
            if (B.Meet == this) Free(B);
        }

        private static void Free(ParkBody b)
        {
            b.Meet = null;
            b.Halt();
            b.Anim = ParkAnim.Stand;
        }
    }
}
