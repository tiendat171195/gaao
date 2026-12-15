using System;
using System.Collections.Generic;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Battle
{
    /// <summary>Tình huống trong 1 lần săn (dùng chung khi bé học chủ và khi bé tự đánh). Số khớp HuntStyle.</summary>
    public enum HuntSituation { Calm = 0, Near = 1, Red = 2, Shot = 3, Hurt = 4, Crowd = 5 }

    /// <summary>Việc chủ làm (4 việc chạy + 4 nút). Số khớp HuntStyle.</summary>
    public enum HuntMove { Stand = 0, Approach = 1, Retreat = 2, Sidestep = 3, Skill = 4, Defend = 5, Ultimate = 6, Pounce = 7 }

    /// <summary>Đọc tình huống từ trận đang chạy (C# thuần).</summary>
    public static class HuntSituations
    {
        /// <summary>Quái cách bé (mép tới mép) dưới mức này là "gần".</summary>
        public const float NearEdge = 4f;

        /// <summary>Máu bé dưới mức này là "máu thấp".</summary>
        public const float LowHp = 0.4f;

        public static HuntSituation Of(HuntSimulation sim, out HuntMonster nearest, out float edge)
        {
            nearest = Nearest(sim, out edge);
            if (RedUnder(sim) != null) return HuntSituation.Red;
            if (ShotAt(sim, 1f) != null) return HuntSituation.Shot;
            if (nearest == null || edge > NearEdge) return HuntSituation.Calm;
            if (sim.Hunter.Hp01 < LowHp) return HuntSituation.Hurt;
            if (sim.AliveCount >= 3 || Boss(sim) != null) return HuntSituation.Crowd;
            return HuntSituation.Near;
        }

        /// <summary>Quái đang báo đòn mà vùng đỏ trùm lên chỗ bé đứng (null = không có).</summary>
        public static HuntMonster RedUnder(HuntSimulation sim)
        {
            Hunter h = sim.Hunter;
            HuntMonster best = null;
            float left = float.MaxValue;
            foreach (HuntMonster m in sim.Monsters)
            {
                if (!Live(m) || !Inside(sim, m)) continue;
                float l = m.Phase == MonsterPhase.Windup ? Math.Max(0f, m.WindupLeft01) * (m.Attack?.Windup ?? 0f) : 0f;
                if (l < left)
                {
                    left = l;
                    best = m;
                }
            }
            return best;
        }

        public static bool Live(HuntMonster m) => m.IsAlive && m.HasTelegraph && (m.Phase == MonsterPhase.Windup || m.Phase == MonsterPhase.Act);

        public static bool Inside(HuntSimulation sim, HuntMonster m) =>
            m.Telegraph.Distance(sim.Hunter.X, sim.Hunter.Y) - sim.Config.HunterSize <= 0f;

        /// <summary>Đạn quái sẽ trúng bé trong `within` giây tới (null = không có).</summary>
        public static HuntProjectile ShotAt(HuntSimulation sim, float within)
        {
            Hunter h = sim.Hunter;
            float size = sim.Config.HunterSize;
            HuntProjectile best = null;
            float bestT = within;
            foreach (HuntProjectile p in sim.Projectiles)
            {
                if (p.FromHunter || !p.Alive) continue;
                float rx = h.X - p.X, ry = h.Y - p.Y, v2 = p.VX * p.VX + p.VY * p.VY;
                if (v2 < 1e-4f) continue;
                float t = (rx * p.VX + ry * p.VY) / v2;
                if (t < 0f || t > bestT) continue;
                float cx = rx - p.VX * t, cy = ry - p.VY * t;
                float r = p.Radius + size + 0.2f;
                if (cx * cx + cy * cy > r * r) continue;
                bestT = t;
                best = p;
            }
            return best;
        }

        public static HuntMonster Nearest(HuntSimulation sim, out float edge)
        {
            Hunter h = sim.Hunter;
            HuntMonster best = null;
            edge = float.MaxValue;
            foreach (HuntMonster m in sim.Monsters)
            {
                if (!m.IsAlive || !m.Entered) continue;
                float e = Dist(h.X, h.Y, m.X, m.Y) - m.Size - sim.Config.HunterSize;
                if (e < edge)
                {
                    edge = e;
                    best = m;
                }
            }
            return best;
        }

        public static HuntMonster Boss(HuntSimulation sim)
        {
            foreach (HuntMonster m in sim.Monsters)
                if (m.IsAlive && m.Entered && (m.Def.Boss || m.Elite)) return m;
            return null;
        }

        /// <summary>Quái yếu máu nhất / mạnh nhất (trùm, đầu đàn, nhiều máu nhất) đang trong bãi.</summary>
        public static HuntMonster Pick(HuntSimulation sim, int target, HuntMonster nearest)
        {
            if (target == 0) return nearest;
            HuntMonster best = null;
            float score = float.MinValue;
            foreach (HuntMonster m in sim.Monsters)
            {
                if (!m.IsAlive || !m.Entered) continue;
                float s = target == 1 ? -m.Hp01 : (m.Def.Boss ? 1000f : m.Elite ? 500f : 0f) + m.MaxHp * 0.01f;
                if (s > score)
                {
                    score = s;
                    best = m;
                }
            }
            return best ?? nearest;
        }

        public static float Edge(HuntSimulation sim, HuntMonster m) =>
            Dist(sim.Hunter.X, sim.Hunter.Y, m.X, m.Y) - m.Size - sim.Config.HunterSize;

        public static float Dist(float ax, float ay, float bx, float by) => (float)Math.Sqrt((ax - bx) * (ax - bx) + (ay - by) * (ay - by));

        /// <summary>Nút `button` (0 chiêu hệ, 1 thủ hệ, 2 Tuyệt chiêu, 3 Vồ) bấm được ngay không.</summary>
        public static bool Ready(HuntSimulation sim, int button)
        {
            switch (button)
            {
                case 0: return sim.SkillReady;
                case 1: return sim.DefendReady;
                case 2: return sim.UltimateReady;
                default: return sim.PounceReady;
            }
        }
    }

    /// <summary>
    /// Bé nhìn chủ đánh (Phase 27 mốc 3): mỗi 0,25 giây ghi tình huống + việc chủ làm (đứng / xông / lùi / chạy ngang),
    /// nút chủ bấm trong lúc nút sẵn sàng, quái chủ nhắm, khoảng cách chủ giữ, vùng đỏ chủ có né không. Ghi thẳng vào HuntStyle của bé.
    /// </summary>
    public sealed class HuntRecorder
    {
        public const float SampleSeconds = 0.25f;
        private const float Deadzone = 0.2f;

        private readonly HuntStyle _h;
        private readonly Dictionary<int, bool> _red = new Dictionary<int, bool>();   // quái id → bé đang trong vùng đỏ lúc báo đòn
        private float _acc, _targetT;
        private int _pressed;
        private bool _started;

        public HuntRecorder(HuntStyle style)
        {
            _h = style;
        }

        /// <summary>Đã ghi ít nhất 1 nhịp.</summary>
        public int Samples { get; private set; }

        /// <summary>Chủ vừa bấm nút (0 chiêu hệ, 1 thủ hệ, 2 Tuyệt chiêu, 3 Vồ) và nút ăn.</summary>
        public void Pressed(int button)
        {
            if (button >= 0 && button < HuntStyle.Buttons) _pressed |= 1 << button;
        }

        /// <summary>Gọi mỗi bước mô phỏng (trước Step), mx/my = cần điều khiển của chủ.</summary>
        public void Observe(HuntSimulation sim, float mx, float my, float dt)
        {
            if (_h == null || sim.Outcome != HuntOutcome.None || sim.Hunter.Action == HunterAction.Dead) return;
            if (!_started)
            {
                _started = true;
                HuntLearn.NewFight(_h);   // chủ bắt đầu dạy trận này: số cũ phai bớt (trận bé tự đánh từ đầu thì không phai)
            }
            TrackRed(sim);
            _acc += dt;
            _targetT -= dt;
            if (_acc < SampleSeconds) return;
            _acc -= SampleSeconds;
            Samples++;
            HuntSituation sit = HuntSituations.Of(sim, out HuntMonster near, out float edge);
            int s = (int)sit;
            for (int b = 0; b < HuntStyle.Buttons; b++)
            {
                bool pressed = (_pressed & (1 << b)) != 0;
                if (pressed || HuntSituations.Ready(sim, b)) HuntLearn.CountReady(_h, s, b);
                if (pressed) HuntLearn.Count(_h, s, HuntStyle.FirstButton + b);
            }
            _pressed = 0;
            if (near == null) return;   // chưa có quái: chạy loanh quanh không nói lên cách đánh
            Hunter h = sim.Hunter;
            float len = (float)Math.Sqrt(mx * mx + my * my);
            if (len < Deadzone)
            {
                HuntLearn.Count(_h, s, (int)HuntMove.Stand);
                if (sit != HuntSituation.Calm) HuntLearn.NoteDistance(_h, edge);
                return;
            }
            float tx = near.X - h.X, ty = near.Y - h.Y, tl = (float)Math.Sqrt(tx * tx + ty * ty);
            float dot = tl > 1e-4f ? (mx * tx + my * ty) / (len * tl) : 0f;
            if (dot > 0.5f)
            {
                HuntLearn.Count(_h, s, (int)HuntMove.Approach);
                NoteTarget(sim, mx / len, my / len, near);
            }
            else if (dot < -0.5f) HuntLearn.Count(_h, s, (int)HuntMove.Retreat);
            else HuntLearn.Count(_h, s, (int)HuntMove.Sidestep);
        }

        /// <summary>Chủ đang chạy về phía con nào: con gần nhất / con yếu máu nhất / con mạnh nhất (mỗi 0,5 giây ghi 1 lần).</summary>
        private void NoteTarget(HuntSimulation sim, float ux, float uy, HuntMonster near)
        {
            if (_targetT > 0f) return;
            Hunter h = sim.Hunter;
            HuntMonster aimed = null;
            float best = 0.85f;
            foreach (HuntMonster m in sim.Monsters)
            {
                if (!m.IsAlive || !m.Entered) continue;
                float dx = m.X - h.X, dy = m.Y - h.Y, d = (float)Math.Sqrt(dx * dx + dy * dy);
                if (d < 1e-3f) continue;
                float c = (ux * dx + uy * dy) / d;
                if (c > best)
                {
                    best = c;
                    aimed = m;
                }
            }
            if (aimed == null) return;
            _targetT = 0.5f;
            if (aimed == near && HuntSituations.Pick(sim, 1, near) != aimed && HuntSituations.Pick(sim, 2, near) != aimed)
                HuntLearn.CountTarget(_h, 0);
            else if (aimed == HuntSituations.Pick(sim, 2, near) && aimed != near) HuntLearn.CountTarget(_h, 2);
            else if (aimed == HuntSituations.Pick(sim, 1, near) && aimed != near) HuntLearn.CountTarget(_h, 1);
            else HuntLearn.CountTarget(_h, 0);
        }

        /// <summary>Vùng đỏ trùm lên bé lúc quái báo đòn = 1 lần "thấy"; tới lúc đòn nổ mà bé đã ra ngoài = 1 lần "né".</summary>
        private void TrackRed(HuntSimulation sim)
        {
            foreach (HuntMonster m in sim.Monsters)
            {
                bool windup = m.IsAlive && m.HasTelegraph && m.Phase == MonsterPhase.Windup;
                if (windup)
                {
                    if (!_red.ContainsKey(m.Id) && HuntSituations.Inside(sim, m))
                    {
                        _red[m.Id] = true;
                        _h.RedSeen += 1f;
                    }
                    continue;
                }
                if (!_red.Remove(m.Id)) continue;
                if (!m.IsAlive) _h.RedSeen = Math.Max(0f, _h.RedSeen - 1f);   // quái gục trước khi đòn nổ: không tính
                else if (!HuntSituations.Inside(sim, m)) _h.RedDodged += 1f;
            }
        }
    }

    /// <summary>
    /// Bé tự đánh (nút Auto, Phase 27 mốc 3): làm theo đúng cách chủ đã dạy trong HuntStyle, không phải AI của game.
    /// Chủ hay xông vào thì bé xông, chủ hay lùi thì bé lùi, chủ hay né vùng đỏ thì bé né (không né thì bé cũng đứng chịu),
    /// chủ hay để dành Tuyệt chiêu thì bé để dành. Dạy càng nhiều trận phản xạ càng nhanh.
    /// </summary>
    public sealed class HuntPilot
    {
        private const float DecideSeconds = 0.4f;

        private readonly HuntStyle _h;
        private readonly IRandom _rng;
        private readonly Dictionary<int, float> _redPlan = new Dictionary<int, float>();   // quái id → giây phản ứng (-1 = không né)
        private readonly Dictionary<int, float> _redSeenAt = new Dictionary<int, float>();
        private float _decideT, _buttonT, _sideT;
        private int _side = 1;
        private HuntMove _move = HuntMove.Stand;
        private HuntMonster _target;

        public HuntPilot(HuntStyle style, ulong seed)
        {
            _h = style ?? new HuntStyle();
            OwnerRules.Fix(_h);
            _rng = new SeededRandom(seed ^ 0xA0705EEDUL, 41UL);
        }

        /// <summary>Phản xạ (giây): bé mới học = 0,45, dạy 20 trận trở lên = 0,15.</summary>
        public float React => 0.45f - 0.3f * Math.Min(1f, _h.OwnerFights / 20f);

        /// <summary>Việc bé đang làm (cho test / View).</summary>
        public HuntMove Doing => _move;

        public void Act(HuntSimulation sim, float dt)
        {
            Hunter h = sim.Hunter;
            if (h.Action == HunterAction.Dead || sim.Outcome != HuntOutcome.None)
            {
                sim.SetMove(0f, 0f);
                return;
            }
            HuntConfig c = sim.Config;
            _sideT -= dt;
            HuntSituation sit = HuntSituations.Of(sim, out HuntMonster near, out float edge);
            float mx = 0f, my = 0f;

            HuntMonster threat = Threat(sim);
            HuntProjectile shot = sit == HuntSituation.Shot ? HuntSituations.ShotAt(sim, 1f) : null;
            if ((_decideT -= dt) <= 0f || (_target != null && !_target.IsAlive))
            {
                _decideT = DecideSeconds + React * 0.5f;
                _move = PickMove((int)sit);
                _target = _move == HuntMove.Approach ? HuntSituations.Pick(sim, PickTarget(), near) : near;
            }

            if (threat != null) Escape(threat.Telegraph, sim, out mx, out my);
            else if (shot != null && _move != HuntMove.Stand)
            {
                float n = (float)Math.Sqrt(shot.VX * shot.VX + shot.VY * shot.VY);
                float px = -shot.VY / n, py = shot.VX / n;
                float side = (h.X - shot.X) * px + (h.Y - shot.Y) * py >= 0f ? 1f : -1f;
                mx = px * side;
                my = py * side;
            }
            else if (Goal(sim, near, edge, out float gx, out float gy) && !Busy(h, sit))   // mục tiêu màn: hái quả / chặn quái phá tổ
                Toward(h, gx, gy, out mx, out my);
            else if (near != null && !Busy(h, sit))
            {
                float reach = sim.Melee.DashRange > 0f ? sim.Melee.DashRange : c.LungeRange;
                float standoff = _h.Distance < 0f ? reach * 0.85f : Math.Max(0.2f, Math.Min(reach * 0.85f, _h.Distance));
                HuntMonster t = _target != null && _target.IsAlive ? _target : near;
                float te = HuntSituations.Edge(sim, t);
                switch (_move)
                {
                    case HuntMove.Approach:   // chạy tới con định nhắm, vào tầm thì đứng cho bé tự lao tới cào
                        if (te > reach * 0.85f) Toward(h, t.X, t.Y, out mx, out my);
                        break;
                    case HuntMove.Retreat:   // lùi ra ngay ngoài tầm quái
                        if (edge < reach * 1.2f) Toward(h, 2f * h.X - near.X, 2f * h.Y - near.Y, out mx, out my);
                        break;
                    case HuntMove.Sidestep:
                    {
                        float dx = near.X - h.X, dy = near.Y - h.Y, d = Math.Max(1e-3f, (float)Math.Sqrt(dx * dx + dy * dy));
                        if (_sideT <= 0f)
                        {
                            _side = _rng.NextDouble() < 0.5 ? 1 : -1;
                            _sideT = 1.2f;
                        }
                        mx = -dy / d * _side;
                        my = dx / d * _side;
                        break;
                    }
                    default:   // đứng cho bé tự cào: giữ khoảng cách quen của chủ
                        if (te > standoff + 0.4f) Toward(h, t.X, t.Y, out mx, out my);
                        break;
                }
            }
            if (mx != 0f || my != 0f) HuntBot.AwayFromEdge(h, sim.Arena, c, ref mx, ref my);
            sim.SetMove(mx, my);
            Buttons(sim, (int)sit, dt);
        }

        /// <summary>
        /// Bé hiểu mục tiêu màn như chủ: màn hái quả thì rảnh tay (không bị quái kẹp sát) là chạy đi hái,
        /// màn giữ tổ thì quái nào đang phá tổ mà còn xa thì chạy tới chặn.
        /// </summary>
        private bool Goal(HuntSimulation sim, HuntMonster near, float edge, out float x, out float y)
        {
            x = y = 0f;
            Hunter h = sim.Hunter;
            if (sim.HasWard)
            {
                HuntMonster raider = null;
                float bd = float.MaxValue;
                foreach (HuntMonster m in sim.Monsters)
                {
                    if (!m.IsAlive || !m.Entered || !m.Raider) continue;
                    float d = HuntSituations.Dist(m.X, m.Y, sim.WardX, sim.WardY);
                    if (d < bd)
                    {
                        bd = d;
                        raider = m;
                    }
                }
                float reach = sim.Melee.DashRange > 0f ? sim.Melee.DashRange : sim.Config.LungeRange;
                if (raider != null && HuntSituations.Edge(sim, raider) > reach * 0.8f)
                {
                    x = raider.X;
                    y = raider.Y;
                    return true;
                }
            }
            if (near != null && edge < 1.2f) return false;
            HuntPickup best = null;
            float pd = float.MaxValue;
            foreach (HuntPickup p in sim.Pickups)
            {
                if (!p.Alive) continue;
                float d = HuntSituations.Dist(p.X, p.Y, h.X, h.Y);
                if (d < pd)
                {
                    pd = d;
                    best = p;
                }
            }
            if (best == null) return false;
            x = best.X;
            y = best.Y;
            return true;
        }

        /// <summary>Đang cắn / lao tới dở thì không chạy (chạy là hủy đòn), trừ khi máu thấp mà chủ hay lùi.</summary>
        private bool Busy(Hunter h, HuntSituation sit)
        {
            bool striking = h.BiteT >= 0f || h.LungeLeft > 0f || h.Action == HunterAction.Bite;
            return striking && !(sit == HuntSituation.Hurt && _move == HuntMove.Retreat);
        }

        /// <summary>Vùng đỏ dưới chân mà bé (theo cách chủ dạy) sẽ né, đã qua phản xạ.</summary>
        private HuntMonster Threat(HuntSimulation sim)
        {
            HuntMonster best = null;
            float left = float.MaxValue;
            foreach (HuntMonster m in sim.Monsters)
            {
                if (!HuntSituations.Live(m))
                {
                    _redPlan.Remove(m.Id);
                    _redSeenAt.Remove(m.Id);
                    continue;
                }
                if (!_redPlan.TryGetValue(m.Id, out float delay))
                {
                    if (!HuntSituations.Inside(sim, m)) continue;
                    delay = _rng.NextDouble() < HuntLearn.RedShare(_h) ? React * (0.6f + 0.8f * (float)_rng.NextDouble()) : -1f;
                    _redPlan[m.Id] = delay;
                    _redSeenAt[m.Id] = sim.Time;
                }
                if (delay < 0f || sim.Time - _redSeenAt[m.Id] < delay) continue;
                if (m.Telegraph.Distance(sim.Hunter.X, sim.Hunter.Y) - sim.Config.HunterSize > 0.3f) continue;
                float l = m.Phase == MonsterPhase.Windup ? Math.Max(0f, m.WindupLeft01) * (m.Attack?.Windup ?? 0f) : 0f;
                if (l < left)
                {
                    left = l;
                    best = m;
                }
            }
            return best;
        }

        /// <summary>Mỗi 0,25 giây: nút nào sẵn sàng thì bấm với đúng tỉ lệ chủ hay bấm ở tình huống này.</summary>
        private void Buttons(HuntSimulation sim, int s, float dt)
        {
            if ((_buttonT -= dt) > 0f) return;
            _buttonT = HuntRecorder.SampleSeconds;
            for (int b = 0; b < HuntStyle.Buttons; b++)
            {
                if (!HuntSituations.Ready(sim, b)) continue;
                if (_rng.NextDouble() >= HuntLearn.ButtonRate(_h, s, b)) continue;
                switch (b)
                {
                    case 0: sim.Skill(); break;
                    case 1: sim.Defend(); break;
                    case 2: sim.Ultimate(); break;
                    default: sim.Pounce(); break;
                }
            }
        }

        private HuntMove PickMove(int s)
        {
            double r = _rng.NextDouble();
            for (int a = 0; a < HuntStyle.FirstButton; a++)
            {
                r -= HuntLearn.MoveShare(_h, s, a);
                if (r < 0) return (HuntMove)a;
            }
            return HuntMove.Stand;
        }

        private int PickTarget()
        {
            double r = _rng.NextDouble();
            float total = 0f;
            for (int t = 0; t < HuntStyle.Targets; t++) total += HuntLearn.TargetShare(_h, t);
            for (int t = 0; t < HuntStyle.Targets; t++)
            {
                r -= HuntLearn.TargetShare(_h, t) / total;
                if (r < 0) return t;
            }
            return 0;
        }

        private void Escape(HuntZone z, HuntSimulation sim, out float mx, out float my)
        {
            Hunter h = sim.Hunter;
            if (z.Shape == ZoneShape.Circle)
            {
                float dx = h.X - z.X, dy = h.Y - z.Y, d = (float)Math.Sqrt(dx * dx + dy * dy);
                if (d < 0.05f)
                {
                    dx = -h.FaceY;
                    dy = h.FaceX;
                    d = 1f;
                }
                mx = dx / d;
                my = dy / d;
            }
            else
            {
                float nx = -z.DirY, ny = z.DirX;
                float s = (h.X - z.X) * nx + (h.Y - z.Y) * ny;
                if (Math.Abs(s) < 0.08f)
                {
                    if (_sideT <= 0f)
                    {
                        _side = _rng.NextDouble() < 0.5 ? 1 : -1;
                        _sideT = 0.6f;
                    }
                    s = _side;
                }
                mx = nx * Math.Sign(s);
                my = ny * Math.Sign(s);
            }
            if (!sim.Arena.Inside(h.X + mx * 0.8f, h.Y + my * 0.8f, sim.Config.HunterSize + 0.3f))
            {
                float tx = -my, ty = mx;   // mép bãi chặn: chạy vòng vào trong
                if (tx * -h.X + ty * -h.Y < 0f)
                {
                    tx = -tx;
                    ty = -ty;
                }
                mx = tx;
                my = ty;
            }
        }

        private static void Toward(Hunter h, float x, float y, out float mx, out float my)
        {
            float dx = x - h.X, dy = y - h.Y, d = (float)Math.Sqrt(dx * dx + dy * dy);
            mx = d > 1e-4f ? dx / d : 0f;
            my = d > 1e-4f ? dy / d : 0f;
        }

        /// <summary>Đánh trọn 1 màn bằng bé tự đánh (test / đo): trả kết quả.</summary>
        public static HuntOutcome Play(HuntSimulation sim, HuntPilot pilot)
        {
            float dt = sim.Config.TickSeconds;
            while (sim.Outcome == HuntOutcome.None)
            {
                pilot.Act(sim, dt);
                sim.Step();
            }
            return sim.Outcome;
        }
    }
}
