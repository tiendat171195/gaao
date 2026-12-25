using System;

namespace PawAI.Battle
{
    /// <summary>
    /// G74 "Vẽ đường săn": chạm 1 chỗ trên bãi thì bé chạy tới đó (không tốn mực, vẫn có thể trúng đòn), chạm quái thì chạy tới đánh đúng con đó;
    /// và hồi chiêu riêng của từng hình. Vẽ nét mới thì thôi chạy.
    /// </summary>
    public sealed partial class HuntSimulation
    {
        private HuntRoute _walk;
        private int _walkAt, _chase = -1;
        private bool _go;
        private float _goX, _goY, _walkV, _stay;
        private readonly float[] _shapeCd = new float[16];   // theo Shape

        /// <summary>Bé đang (hoặc sắp) chạy tới chỗ vừa chạm + chỗ đó ở đâu.</summary>
        public bool Walking => _go;
        public PathPoint WalkGoal => new PathPoint(_goX, _goY);

        /// <summary>Con quái người chơi vừa chạm vào (-1 = không): bé bám theo đánh con này.</summary>
        public int Chasing => _chase;

        /// <summary>Đã chạm để chạy mấy lần.</summary>
        public int Moves { get; private set; }

        /// <summary>Chạm bãi ở (x, y): bé chạy tới. monster ≥ 0 = chạm vào con quái đó.</summary>
        public bool MoveTo(float x, float y, int monster = -1)
        {
            if (_path == null || Outcome != HuntOutcome.None || Storming || Hunter.Action == HunterAction.Dead) return false;
            HuntMonster m = monster >= 0 ? Find(monster) : null;
            _chase = m != null && m.IsAlive ? m.Id : -1;
            if (_chase >= 0)
            {
                x = m.X;
                y = m.Y;
            }
            Arena.Clamp(ref x, ref y, _cfg.HunterSize);
            _go = true;
            _goX = x;
            _goY = y;
            _walk = null;
            _stay = 0f;
            Moves++;
            if (_route == null)
            {
                _runPerfect = false;
                foreach (HuntMonster o in _monsters)   // chạy bộ ra khỏi vùng đỏ kịp cũng là né (né chuẩn thì phải vuốt)
                    if (o.IsAlive && o.Phase == MonsterPhase.Windup && o.HasTelegraph && InDanger(o)) o.FledAt = 99f;
            }
            Emit(HuntEventKind.MoveTo, _chase, 0f, false, x, y, 0);
            return true;
        }

        private void StopWalk()
        {
            _go = false;
            _walk = null;
            _walkV = 0f;
            _chase = -1;
            _stay = 0f;
        }

        /// <summary>Đang chạy bộ: true = bước này lo xong. Tới nơi thì giữ chỗ 1 lúc.</summary>
        private bool StepWalk(float dt)
        {
            if (_stay > 0f) _stay -= dt;
            Hunter h = Hunter;
            HuntMonster prey = _chase >= 0 ? Find(_chase) : null;
            if (_chase >= 0 && (prey == null || !prey.IsAlive))
            {
                _chase = -1;
                _go = false;
            }
            else if (prey != null)
            {
                float edge = Edge(prey);
                if (edge <= Math.Min(_cfg.LungeRange, DashRange) * (_go ? 0.8f : 1.1f)) _go = false;   // đủ gần: để đòn thường tự lao tới cào
                else if (!_go || HuntMath.Dist(prey.X, prey.Y, _goX, _goY) > 0.6f)   // con mồi đi chỗ khác: chạy theo
                {
                    _go = true;
                    _goX = prey.X;
                    _goY = prey.Y;
                    _walk = null;
                }
            }
            if (!_go)
            {
                _walk = null;
                _walkV = 0f;
                return false;
            }
            if (h.Action == HunterAction.Cast && h.ActionT < 0.2f) return true;   // vừa tung chiêu: hết dáng rồi mới chạy
            if (_walk == null)
            {
                _walk = HuntRoute.To(h.X, h.Y, _goX, _goY, Arena, _cfg.HunterSize);
                _walkAt = 1;
            }
            h.BiteT = -1f;
            h.LungeLeft = 0f;
            PathPoint end = _walk.Points[_walk.Points.Count - 1];
            float rest = Dist(h.X, h.Y, end.X, end.Y);
            float top = _path.WalkSpeed * (h.Buff != null ? h.Buff.MoveBoost : 1f) * Arena.SpeedAt(h.X, h.Y) * (h.HurtLeft > 0f ? 0.45f : 1f);
            _walkV = Math.Min(Math.Min(top, _walkV + 55f * dt), 2.6f + rest * 9f);   // bật đi trong ~0,12 giây, tới nơi thì hãm lại
            float left = _walkV * dt;
            while (left > 1e-4f && _walkAt < _walk.Points.Count)
            {
                float dx = _walk.Points[_walkAt].X - h.X, dy = _walk.Points[_walkAt].Y - h.Y, d = (float)Math.Sqrt(dx * dx + dy * dy), step = Math.Min(left, d);
                if (d > 1e-4f)
                {
                    h.X += dx / d * step;
                    h.Y += dy / d * step;
                    if (d > 0.03f) Face(h, dx, dy);
                }
                left -= Math.Max(step, 1e-4f);
                if (d - step <= 1e-3f) _walkAt++;
            }
            ClampToArena(ref h.X, ref h.Y, _cfg.HunterSize);
            SetAction(HunterAction.Move);
            if (_walkAt < _walk.Points.Count) return true;
            _go = false;
            _walk = null;
            _walkV = 0f;
            _stay = _path.StaySeconds;
            SetAction(HunterAction.Idle);
            return true;
        }

        /// <summary>Đòn thường nhắm con nào: con vừa được chạm trước, rồi mới tới con gần nhất.</summary>
        private HuntMonster Prey()
        {
            if (_chase < 0) return null;
            HuntMonster m = Find(_chase);
            return m != null && m.IsAlive && m.Entered ? m : null;
        }

        // ------------------------------------------------------------------ hồi chiêu của hình

        /// <summary>Hình này còn hồi bao nhiêu giây (0 = vẽ là ra đòn). Đang hồi vẫn vẽ để phá ấn được.</summary>
        public float ShapeCooldown(Shape s) => _path == null ? 0f : Math.Max(0f, _shapeCd[(int)s]);

        public float ShapeCooldown01(Shape s)
        {
            float full = _path != null ? _path.CooldownOf(s) : 0f;
            return full > 0f ? Math.Min(1f, ShapeCooldown(s) / full) : 0f;
        }

        /// <summary>Vẽ hình này lúc này có ra đòn không (vòng tròn: đầy Nộ thì lúc nào cũng ra Tuyệt chiêu).</summary>
        public bool ShapeReady(Shape s) => s != Shape.None && (ShapeCooldown(s) <= 0f || s == Shape.Circle && LoopMove == 2);

        /// <summary>Các hình đang chờ trên đầu quái (bit = <see cref="HuntGlyph.Bit"/>): đọc nét tay thì nghiêng về chúng.</summary>
        public int Wanted
        {
            get
            {
                int want = 0;
                foreach (HuntMonster m in _monsters)
                    if (m.IsAlive && m.Entered && m.Seal != Shape.None) want |= HuntGlyph.Bit(m.Seal);
                return want;
            }
        }

        private void TickShapeCooldowns(float dt)
        {
            for (int i = 0; i < _shapeCd.Length; i++)
                if (_shapeCd[i] > 0f) _shapeCd[i] -= dt;
        }
    }
}
