using System;

namespace PawAI.Battle
{
    /// <summary>Bước chân của bé giữa 2 chuỗi cào: không / lượn vòng quanh đối thủ / bật lùi rồi lao vào lại.</summary>
    public enum DuelFoot : byte { None = 0, Circle = 1, Hop = 2 }

    /// <summary>
    /// G69 — đánh nhanh (24/12/2026, Dat: "ko làm phần di chuyển nữa. Chỉ giữ cách vuốt để né thôi. Và vẽ hình để ra đòn ... nhịp độ phải nhanh và cuốn").
    /// Người chơi chỉ còn 2 việc: <b>vuốt = lướt né</b>, <b>vẽ hình = ra đòn</b> (Vồ, chiêu hệ, khiên, Tuyệt chiêu). Mọi thứ khác bé tự làm:
    ///  * <b>áp sát</b>: ở xa bao nhiêu cũng tự chạy tới rồi lao vào, vòng qua cột, không tự chạy vào vùng đỏ sắp nổ;
    ///  * <b>chuỗi cào 3 nhịp</b>: 2 nhát nhanh + 1 nhát kết mạnh hơn, rồi lượn sang bên hoặc bật lùi lấy đà lao vào lại;
    ///  * <b>không tự né</b>: đang đứng trong vùng đỏ thì cứ đánh tiếp, né hay không là do người chơi vuốt.
    /// Chiêu nào cũng có lúc gồng (<see cref="DuelConfig.SkillTell"/>) với vùng báo trước, để người bên kia kịp vuốt.
    /// <b>Liên chiêu</b>: vẽ tiếp 1 hình khác trong <see cref="DuelConfig.ChainWindow"/> giây thì đòn sau mạnh hơn, đầy Nộ nhanh hơn.
    /// </summary>
    public sealed partial class DuelSimulation
    {
        /// <summary>Phần của bé trong 1 bước khi không lướt / vồ / choáng: gồng chiêu → cào dở → bước chân → chờ vùng đỏ → lao vào / chạy tới.</summary>
        private void Fight(DuelFighter f, DuelFighter o, float dt)
        {
            Hunter h = f.Body;
            h.MoveX = h.MoveY = 0f;
            if (f.ChainLeft > 0f && (f.ChainLeft -= dt) <= 0f) f.Chain = 0;
            if (f.BeatLeft > 0f && (f.BeatLeft -= dt) <= 0f) f.Beat = 0;
            if (f.CastLeft > 0f)   // đang gồng: đứng yên, hết giờ thì chiêu ra
            {
                f.CastLeft -= dt;
                if (h.Action != HunterAction.Cast) SetAction(h, HunterAction.Cast);
                if (f.CastLeft > 0f) return;
                f.CastLeft = 0f;
                Release(f, o);
                if (h.Action == HunterAction.Dash) return;
                SetAction(h, HunterAction.Idle);
            }
            if (h.Action == HunterAction.Move || h.Action == HunterAction.Cast || (h.Action == HunterAction.Hurt && h.HurtLeft <= 0f)) SetAction(h, HunterAction.Idle);
            bool seen = o.Alive && !o.Body.Invisible;   // đối thủ ẩn mình thì mất dấu
            h.Target = seen ? o.Side : -1;
            if (h.BiteT >= 0f)
            {
                if (Glide(f, 0f, 0f, dt)) PushOutOfPillars(f);   // trên băng: vừa cào vừa trượt
                StepBite(f, o, seen, dt);
                return;
            }
            if (h.HurtLeft > 0f)
            {
                if (Glide(f, 0f, 0f, dt)) PushOutOfPillars(f);
                return;
            }
            if (f.FootLeft > 0f)
            {
                StepFoot(f, o, dt);
                return;
            }
            if (!seen)   // dò tìm: lượn vòng chậm
            {
                Run(f, -h.Y * 0.4f + h.FaceY, h.X * 0.4f - h.FaceX, _cfg.ProwlSpeed, dt);
                return;
            }
            float dx = o.X - h.X, dy = o.Y - h.Y, edge = Edge(f, o);
            HuntMath.Face(h, dx, dy);
            if (h.LungeLeft > 0f)
            {
                h.LungeLeft -= dt;
                float speed = DashSpeed(f) * HazardSpeed(f), step = Math.Min(Math.Max(0f, edge - _h.BiteReach * 0.6f), speed * dt);   // bùn: lao cũng ì
                h.X += h.FaceX * step;
                h.Y += h.FaceY * step;
                Arena.Clamp(ref h.X, ref h.Y, _h.HunterSize);
                PushOutOfPillars(f);
                edge = Edge(f, o);
                if (edge > _h.BiteReach && h.LungeLeft > 0f) return;
                h.LungeLeft = 0f;
                if (_cfg.Hazard == DuelHazard.Ice) Skid(f, h.FaceX * speed, h.FaceY * speed);
            }
            bool threatened = InDanger(f);
            if (!threatened && StandsInHarm(f))   // dưới chân là dung nham / bào tử / cát lún: tự bước ra
            {
                StartFoot(f, o);
                return;
            }
            if (edge > _h.BiteReach)
            {
                if (!threatened && WaitsFor(f, o))   // phía trước là vùng đỏ sắp nổ: lượn chờ, không tự lao vào
                {
                    if (f.FootSide == 0f) f.FootSide = _rng.NextDouble() < 0.5 ? -1f : 1f;
                    Run(f, -dy * f.FootSide, dx * f.FootSide, _cfg.ProwlSpeed, dt, true);
                    return;
                }
                if (h.AttackCd > 0f && edge < 1.2f) return;
                if (edge <= DashRange(f)) Lunge(f, o, edge);
                else Run(f, dx, dy, _cfg.RunSpeed, dt);   // xa quá: chạy tới
                return;
            }
            if (h.AttackCd > 0f)
            {
                if (Glide(f, 0f, 0f, dt)) PushOutOfPillars(f);
                return;
            }
            StartBite(f, o);
        }

        // ------------------------------------------------------------------ chuỗi cào 3 nhịp

        private void StartBite(DuelFighter f, DuelFighter o)
        {
            Hunter h = f.Body;
            float slow = f.SlowLeft > 0f ? _cfg.SlowAttackMul : 1f;
            h.AttackCd = DuelConfig.Beat(_cfg.BeatSeconds, f.Beat) * f.Cadence * f.Melee.CooldownMul * slow + (f.Melee.Hits - 1) * 0.08f;
            h.BiteT = 0f;
            h.BiteHitsLeft = Math.Max(1, f.Melee.Hits);
            SetAction(h, HunterAction.Bite);
            Emit(HuntEventKind.Bite, f.Side, o.Side, f.Beat, false, h.X, h.Y, (int)f.Melee.Look);
        }

        private void StepBite(DuelFighter f, DuelFighter o, bool seen, float dt)
        {
            Hunter h = f.Body;
            h.BiteT += dt;
            if (h.BiteT < _h.BiteHitTime) return;
            h.BiteHitsLeft--;
            bool last = f.Beat >= DuelConfig.Beats - 1;
            if (seen && Edge(f, o) <= _h.BiteReach + 0.3f) MeleeHit(f, o, DuelConfig.Beat(_cfg.BeatPower, f.Beat), last && h.BiteHitsLeft <= 0);
            HitMinionsNear(f, h.X + h.FaceX * (f.Size + _h.BiteReach * 0.5f), h.Y + h.FaceY * (f.Size + _h.BiteReach * 0.5f), _h.BiteReach);
            if (h.BiteHitsLeft > 0 && h.BiteT >= 0f)
            {
                h.BiteT = Math.Max(0f, _h.BiteHitTime - 0.08f);
                return;
            }
            h.BiteT = -1f;
            if (h.Action == HunterAction.Bite) SetAction(h, HunterAction.Idle);
            f.Beat = last ? 0 : f.Beat + 1;
            f.BeatLeft = _cfg.BeatWindow;
            if (last && f.Alive && o.Alive && !InDanger(f)) StartFoot(f, o);
        }

        // ------------------------------------------------------------------ bước chân

        /// <summary>Hết 1 chuỗi cào: lượn sang bên hoặc bật lùi (rồi tự lao vào lại). Chọn phía trống, tránh vùng hại, ưu tiên quầng đèn.</summary>
        private void StartFoot(DuelFighter f, DuelFighter o)
        {
            Hunter h = f.Body;
            float dx = o.X - h.X, dy = o.Y - h.Y, d = Math.Max(1e-3f, (float)Math.Sqrt(dx * dx + dy * dy)), ux = dx / d, uy = dy / d;
            bool harm = StandsInHarm(f);
            bool hop = _rng.NextDouble() < _cfg.HopShare;
            float best = float.MinValue, bx = 0f, by = 0f;
            bool bestHop = false;
            for (int k = 0; k < 4; k++)
            {
                bool back = k >= 2;
                float side = k % 2 == 0 ? 1f : -1f;
                float x = back ? -ux - uy * side * 0.7f : -uy * side, y = back ? -uy + ux * side * 0.7f : ux * side;
                float m = (float)Math.Sqrt(x * x + y * y);
                x /= m;
                y /= m;
                float reach = back ? _cfg.HopBack : _cfg.CircleSpeed * _cfg.CircleSeconds;
                float score = (back == hop ? 1f : 0f) + (float)_rng.NextDouble() * 0.8f + SpotScore(f, h.X + x * reach, h.Y + y * reach) + (harm && back ? 0.5f : 0f);
                if (Arena.Chord(h.X, h.Y, x, y, f.Size, false) < reach) score -= 2f;
                if (score <= best) continue;
                best = score;
                bx = x;
                by = y;
                bestHop = back;
                f.FootSide = side;
            }
            f.Foot = bestHop ? DuelFoot.Hop : DuelFoot.Circle;
            f.FootX = bx;
            f.FootY = by;
            f.FootLeft = bestHop ? _cfg.HopBackSeconds : _cfg.CircleSeconds;
            h.LungeLeft = 0f;
            h.AttackCd = Math.Min(h.AttackCd, f.FootLeft);
        }

        private void StepFoot(DuelFighter f, DuelFighter o, float dt)
        {
            Hunter h = f.Body;
            f.FootLeft -= dt;
            float dx = o.X - h.X, dy = o.Y - h.Y, d = Math.Max(1e-3f, (float)Math.Sqrt(dx * dx + dy * dy));
            if (f.Foot == DuelFoot.Hop) Run(f, f.FootX, f.FootY, _cfg.HopBack / _cfg.HopBackSeconds, dt, true);
            else
            {
                // lượn quanh đối thủ, giữ đúng tầm cào để lượn xong là cào tiếp
                float want = Pair(f, o) * 2f + _h.BiteReach * 0.75f, pull = HuntMath.Clamp((d - want) * 2f, -0.8f, 0.8f);
                Run(f, -dy / d * f.FootSide + dx / d * pull, dx / d * f.FootSide + dy / d * pull, _cfg.CircleSpeed, dt, true);
            }
            HuntMath.Face(h, o.X - h.X, o.Y - h.Y);
            if (f.FootLeft > 0f) return;
            f.FootLeft = 0f;
            f.Foot = DuelFoot.None;
            SetAction(h, HunterAction.Idle);
        }

        /// <summary>Chỗ này đứng tốt không: trong vùng hại / bùn thì trừ, trong quầng đèn thì cộng.</summary>
        private float SpotScore(DuelFighter f, float x, float y)
        {
            float s = 0f;
            foreach (DuelPatch p in _patches)
            {
                if (!p.Contains(x, y, f.Size * 0.5f)) continue;
                if (p.Harmful) s -= 3f;
                else if (p.Kind == DuelHazard.Swamp) s -= 0.5f;
                else if (p.Kind == DuelHazard.Darkness) s += 0.9f;
            }
            return HitsPillar(x, y, f.Size) ? s - 2f : s;
        }

        /// <summary>Chạy 1 bước theo hướng (dx, dy): vòng qua cột, trượt trên băng, chậm trong bùn. `face` = vẫn nhìn đối thủ.</summary>
        private void Run(DuelFighter f, float dx, float dy, float speed, float dt, bool face = false)
        {
            Hunter h = f.Body;
            float d = (float)Math.Sqrt(dx * dx + dy * dy);
            if (d < 1e-4f) return;
            dx /= d;
            dy /= d;
            foreach (ArenaObstacle p in _pillars)   // cột chắn ngang đường: lách sang phía đang lệch
            {
                float px = p.X - h.X, py = p.Y - h.Y, along = px * dx + py * dy, across = px * -dy + py * dx, need = p.Radius + f.Size + 0.1f;
                if (along < 0f || along > 1.6f || Math.Abs(across) > need) continue;
                float turn = across > 0f ? -1f : 1f;
                dx += -dy * turn * 1.3f;
                dy += dx * turn * 1.3f;
                float m = Math.Max(1e-4f, (float)Math.Sqrt(dx * dx + dy * dy));
                dx /= m;
                dy /= m;
            }
            speed *= f.Speed * (h.Buff != null ? h.Buff.MoveBoost : 1f) * (f.SlowLeft > 0f ? _h.SlowFactor : 1f) * HazardSpeed(f) * (f.Enraged ? _cfg.BossEnrageSpeed : 1f);
            if (!Glide(f, dx * speed, dy * speed, dt))
            {
                h.X += dx * speed * dt;
                h.Y += dy * speed * dt;
            }
            Arena.Clamp(ref h.X, ref h.Y, _h.HunterSize);
            PushOutOfPillars(f);
            h.MoveX = dx;
            h.MoveY = dy;
            if (!face) HuntMath.Face(h, dx, dy);
            SetAction(h, HunterAction.Move);
        }

        /// <summary>Băng trơn: hết cú lao / cú lướt còn trớn 1 phần, trượt quá chỗ định dừng.</summary>
        private void Skid(DuelFighter f, float vx, float vy)
        {
            f.VelX = vx * Hz.IceSkid;
            f.VelY = vy * Hz.IceSkid;
        }

        /// <summary>Lao vào cào theo kiểu của hệ (Bóng Tối: tan vào bóng, hiện sau lưng đối thủ).</summary>
        private void Lunge(DuelFighter f, DuelFighter o, float edge)
        {
            Hunter h = f.Body;
            float fromX = h.X, fromY = h.Y;
            if (f.Melee.Dash == HuntDash.Blink && edge > _h.BlinkMin)
            {
                float reach = Pair(f, o) * 2f + _h.BiteReach * 0.5f;
                float nx = o.X + h.FaceX * reach, ny = o.Y + h.FaceY * reach;
                Arena.Clamp(ref nx, ref ny, _h.HunterSize);
                if (HuntMath.Dist(nx, ny, o.X, o.Y) - Pair(f, o) * 2f > _h.BiteReach)
                {
                    nx = o.X - h.FaceX * reach;
                    ny = o.Y - h.FaceY * reach;
                    Arena.Clamp(ref nx, ref ny, _h.HunterSize);
                }
                h.X = nx;
                h.Y = ny;
                PushOutOfPillars(f);
                HuntMath.Face(h, o.X - h.X, o.Y - h.Y);
                h.AttackCd = 0.12f;
                Emit(HuntEventKind.Lunge, f.Side, o.Side, 0f, false, fromX, fromY, (int)f.Melee.Dash);
                return;
            }
            h.LungeLeft = Math.Max(0.12f, (DashRange(f) + 0.5f) / DashSpeed(f));
            h.AttackCd = 0f;
            SetAction(h, HunterAction.Lunge);
            Emit(HuntEventKind.Lunge, f.Side, o.Side, 0f, false, fromX, fromY, (int)f.Melee.Dash);
        }

        // ------------------------------------------------------------------ đọc vùng đỏ

        private bool Hostile(DuelStrike s, DuelFighter f) => s.Owner != f.Side && !s.Done && !s.Cancelled;

        /// <summary>Đang đứng trong vùng đỏ sắp nổ (người chơi phải vuốt, bé không tự ra).</summary>
        private bool InDanger(DuelFighter f)
        {
            foreach (DuelStrike s in _strikes)
                if (Hostile(s, f) && s.Zone.Touches(f.X, f.Y, f.Size)) return true;
            return false;
        }

        private bool StandsInHarm(DuelFighter f)
        {
            if (Lifted(f)) return false;
            foreach (DuelPatch p in _patches)
                if (p.Harmful && p.Active && p.Contains(f.X, f.Y)) return true;
            return false;
        }

        /// <summary>Chỗ sắp lao tới (sát đối thủ) nằm trong vùng đỏ nổ trong <see cref="DuelConfig.WaitFor"/> giây tới.</summary>
        private bool WaitsFor(DuelFighter f, DuelFighter o)
        {
            float dx = f.X - o.X, dy = f.Y - o.Y, d = Math.Max(1e-3f, (float)Math.Sqrt(dx * dx + dy * dy)), near = Pair(f, o) * 2f + _h.BiteReach * 0.5f;
            float x = o.X + dx / d * near, y = o.Y + dy / d * near;
            foreach (DuelStrike s in _strikes)
                if (Hostile(s, f) && s.Delay <= _cfg.WaitFor && s.Zone.Touches(x, y, f.Size)) return true;
            return false;
        }

        /// <summary>
        /// Đòn sắp trúng bên `side`: còn mấy giây, cả đoạn báo trước dài bao nhiêu (vùng đỏ dưới chân, đạn đang bay tới, đối thủ đang Vồ tới).
        /// Màn hình vẽ vòng canh né khép dần theo số này.
        /// </summary>
        public bool Incoming(int side, out float left, out float total)
        {
            left = float.MaxValue;
            total = 0f;
            DuelFighter f = _f[Side(side)], o = _f[1 - Side(side)];
            if (!f.Alive || IsOver) return false;
            foreach (DuelStrike s in _strikes)
            {
                if (!Hostile(s, f) || s.Delay >= left || !s.Zone.Touches(f.X, f.Y, f.Size)) continue;
                left = Math.Max(0f, s.Delay);
                total = s.Total;
            }
            foreach (DuelShot p in _shots)
            {
                if (p.Owner == f.Side || !p.Alive) continue;
                float rx = f.X - p.X, ry = f.Y - p.Y, v2 = p.VX * p.VX + p.VY * p.VY;
                if (v2 < 1e-4f) continue;
                float t = (rx * p.VX + ry * p.VY) / v2;
                if (t < 0f || t > 1f || t >= left) continue;
                float cx = rx - p.VX * t, cy = ry - p.VY * t, r = p.Radius + f.Size;
                if (cx * cx + cy * cy > r * r) continue;
                left = t;
                total = 0.6f;
            }
            Hunter b = o.Body;
            if (o.Alive && b.Action == HunterAction.Pounce && !b.PounceLanded && b.PounceTarget == f.Side && b.PounceDur - b.PounceT < left)
            {
                left = Math.Max(0f, b.PounceDur - b.PounceT);
                total = b.PounceDur;
            }
            total = Math.Max(total, left == float.MaxValue ? 0f : left);   // quái bị làm chậm giữa lúc lấy đà: còn lâu hơn dự tính
            return left < float.MaxValue;
        }

        /// <summary>Vuốt đúng lúc này là né chuẩn (tính theo bước trận: đòn nổ ở bước nào thì cú lướt đã chạy tới bước đó).</summary>
        public bool SwipeNow(int side)
        {
            if (!RollReady(side) || !Incoming(side, out float left, out _)) return false;
            float dt = _cfg.TickSeconds;
            return (float)Math.Ceiling(left / dt - 1e-3f) * dt <= _h.PerfectWindow + 1e-4f;
        }

        // ------------------------------------------------------------------ gồng chiêu

        /// <summary>Đạn / cú lướt chém ra sau khi gồng: trong lúc gồng có vệt đỏ báo trước.</summary>
        private void Charge(DuelFighter f, HuntSkillDef s, float length, float width, float tell)
        {
            Hunter h = f.Body;
            f.Pending = s;
            f.CastLeft = tell;
            HuntZone z = HuntZone.Line(h.X, h.Y, h.FaceX, h.FaceY, length, width);
            f.PendingWarn = new DuelStrike { Id = _nextId++, Owner = f.Side, Zone = z, Delay = tell, Total = tell, Skill = s, Look = s.Look, WarnOnly = true };
            _strikes.Add(f.PendingWarn);
        }

        private void Release(DuelFighter f, DuelFighter o)
        {
            HuntSkillDef s = f.Pending;
            if (s == null) return;
            f.Pending = null;
            Hunter h = f.Body;
            if (f.PendingWarn == null && o.Alive && !o.Body.Invisible) HuntMath.Face(h, o.X - h.X, o.Y - h.Y);   // vừa lướt giữa lúc gồng: ngắm lại
            f.PendingWarn = null;
            if (s.Form == HuntSkillForm.Dash)
            {
                h.DashSkill = s;
                h.DashLeft = s.Length;
                h.DashDirX = h.FaceX;
                h.DashDirY = h.FaceY;
                _dashHit[f.Side] = false;
                SetAction(h, HunterAction.Dash);
                return;
            }
            float tx = h.X + h.FaceX * 4f, ty = h.Y + h.FaceY * 4f;
            if (o.Alive && !o.Body.Invisible)   // đạn nổ ở tầm đối thủ đang đứng, vẫn bay đúng hướng đã báo
            {
                float d = HuntMath.Dist(o.X, o.Y, h.X, h.Y);
                tx = h.X + h.FaceX * d;
                ty = h.Y + h.FaceY * d;
            }
            for (int i = 0; i < Math.Max(1, s.Count); i++)
            {
                float off = s.Count > 1 ? (i - (s.Count - 1) * 0.5f) * s.Spread * (float)Math.PI / 180f : 0f;
                float c = (float)Math.Cos(off), sn = (float)Math.Sin(off);
                Fire(f, s, h.FaceX * c - h.FaceY * sn, h.FaceX * sn + h.FaceY * c, s.Radius > 0.5f, tx, ty);
            }
        }

        // ------------------------------------------------------------------ liên chiêu

        /// <summary>Sức của hình đang vẽ × bấy nhiêu nhờ liên chiêu (tính cả hình này).</summary>
        private float ChainPower(DuelFighter f, DuelAction a) => 1f + _cfg.ChainPower * (Linked(f, a) - 1);

        private int Linked(DuelFighter f, DuelAction a) => f.ChainLeft > 0f && f.ChainLast != a ? Math.Min(_cfg.ChainMax, f.Chain + 1) : 1;

        /// <summary>Vẽ ra đòn xong: nối chuỗi nếu khác hình trước; nét Hoàn hảo làm các hình khác hồi nhanh hơn.</summary>
        private void Link(DuelFighter f, DuelAction a, int grade)
        {
            Hunter h = f.Body;
            f.Chain = Linked(f, a);
            f.ChainLeft = _cfg.ChainWindow;
            f.ChainLast = a;
            f.BestChain = Math.Max(f.BestChain, f.Chain);
            if (grade >= 2)
            {
                if (a != DuelAction.Pounce) h.PounceCd = Math.Max(0f, h.PounceCd - _cfg.PerfectRefund);
                if (a != DuelAction.Skill) h.SkillCd = Math.Max(0f, h.SkillCd - _cfg.PerfectRefund);
                if (a != DuelAction.Defend) h.DefendCd = Math.Max(0f, h.DefendCd - _cfg.PerfectRefund);
                foreach (DuelMove m in f.Extras)
                    if (DuelMoves.ActionOf(m.Info.Id) != a) m.Cd = Math.Max(0f, m.Cd - _cfg.PerfectRefund);
            }
            if (f.Chain < 2) return;
            if (a != DuelAction.Ultimate) AddRage(f, _cfg.RageOnChain * (f.Chain - 1));
            Emit(HuntEventKind.Chain, f.Side, -1, ChainPowerNow(f), false, h.X, h.Y, f.Chain);
        }

        private float ChainPowerNow(DuelFighter f) => 1f + _cfg.ChainPower * (f.Chain - 1);
    }
}
