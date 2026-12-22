using System;
using PawAI.Core;

namespace PawAI.Battle
{
    /// <summary>
    /// Bé nhiễm bóng ở Leo tháp (tầng thường, tinh anh, trùm). Đọc trận như <see cref="BotController"/> (thấy vùng chiêu, khiên, tầm chiêu
    /// theo hệ + tay nghề + lối đánh), nhưng có nhịp đánh riêng để luôn đánh trả (22/12/2026, Dat: "thỉnh thoảng boss cứ chạy mà k đánh trả
    /// khiến qua màn khá dễ ... nhất là khi tôi dí boss tới gần viền"). Lúc nào cũng ở 1 trong 4 ý định:
    ///  * <see cref="Mood.Press"/> áp sát, cào từng đợt rồi lách sang bên;
    ///  * <see cref="Mood.Stalk"/> nhảy lùi, đi vòng gườm (nghỉ tay ngắn; bị áp sát lại là đánh ngay);
    ///  * <see cref="Mood.Retreat"/> máu thấp thì lùi 1 nhịp — có hạn giờ, có chỗ lùi mới lùi, lùi xong phải đánh, vẫn tung chiêu khi đang lùi;
    ///  * <see cref="Mood.Break"/> bị dồn sát viền: lướt vòng qua người chơi ra phía trống rồi phản công, hết lượt lướt thì men viền vòng ra.
    /// Mọi hướng chạy đều xét viền bãi + cột: không húc đầu vào viền chạy tại chỗ. Số đo trước / sau: Tools/TowerBalance `play`.
    /// Bot đấu 1vs1 giữ nhịp cũ: cân bằng 5 hệ của 1vs1 đang đo theo nhịp đó.
    /// </summary>
    public sealed class VillainBot : BotController
    {
        /// <summary>Ý định đang theo (test + đo ở Tools/TowerBalance đọc).</summary>
        public enum Mood : byte { Press = 0, Stalk = 1, Retreat = 2, Break = 3 }

        private float _nextThink, _reactAt = -1f;
        private int _threatId = -1;
        private int _strafe = 1;
        private float _strafeUntil;
        private float _mx, _my;
        private float _rollAt = -1f;

        private Mood _mood = Mood.Press;
        private float _moodUntil = -1f;
        private float _now, _struckAt;          // lần cuối ra đòn (cào / lao / vồ / chiêu)
        private float _retreatReady, _breakReady;
        private float _pinned;                   // bị dồn sát viền liên tục bao giây
        private float _strikeFrom = 1f;          // đợt này đứng cách bao xa thì lao vào
        private int _bites, _bitesMax = 4;       // cào mấy nhát rồi lách sang bên 1 nhịp
        private float _sidestepUntil = -1f, _hopUntil = -1f;
        private float _seenX, _seenY;            // chỗ cuối thấy đối thủ (sương mù / đối thủ ẩn mình)
        private bool _seen;

        public VillainBot(float skill, ulong seed, BotStyle style = BotStyle.Balanced) : base(skill, seed, style)
        {
        }

        public Mood Now => _mood;

        public override DuelCommand Think(DuelSimulation sim, int side)
        {
            DuelFighter me = sim.Fighters[side], them = sim.Opponent(side);
            if (sim.IsOver || !me.Alive) return default;
            float now = sim.Time, dt = Math.Max(0f, now - _now);
            _now = now;
            Watch(sim, side, now);
            float dx = them.X - me.X, dy = them.Y - me.Y, dist = (float)Math.Sqrt(dx * dx + dy * dy);
            float ux = dist > 1e-4f ? dx / dist : me.Body.FaceX, uy = dist > 1e-4f ? dy / dist : me.Body.FaceY;
            float edge = sim.Gap, behind = Room(sim, me, -ux, -uy);
            bool pinned = behind < 0.7f && edge < 1.3f;   // sau lưng là viền, trước mặt là đối thủ
            _pinned = pinned ? _pinned + dt : Math.Max(0f, _pinned - dt * 2f);

            // 1) đang đứng trong vùng chiêu sắp nổ / đạn bay tới: chạy ra (tay nghề: có thấy không, phản xạ nhanh hay chậm)
            if (Threat(sim, side, out float fx, out float fy, out int id, out float timeLeft))
            {
                if (id != _threatId)
                {
                    _threatId = id;
                    bool notice = _rng.NextDouble() < 0.35 + 0.6 * _skill;
                    _reactAt = notice ? now + 0.05f + (float)_rng.NextDouble() * 0.45f * (1f - _skill) : float.MaxValue;
                    // G60: có lướt né không, lướt lúc đòn còn bao giây (bot giỏi lướt sát giờ = né chuẩn)
                    _rollAt = notice && _rng.NextDouble() < 0.15 + 0.7 * _skill ? 0.04f + (float)_rng.NextDouble() * 0.4f * (1f - _skill) : -1f;
                }
                if (now >= _reactAt)
                {
                    Escape(sim, me, ref fx, ref fy);
                    if (_rollAt > 0f && timeLeft <= _rollAt && sim.RollReady(side))
                    {
                        _rollAt = -1f;
                        return DuelCommand.Roll(fx, fy);
                    }
                    // không kịp chạy ra: bật khiên (bot giỏi), không thì cứ chạy
                    if (timeLeft < 0.18f && sim.DefendReady(side) && _rng.NextDouble() < _skill * GuardLove(me))
                        return DuelCommand.Do(DuelAction.Defend, fx, fy);
                    return DuelCommand.Move(fx, fy);
                }
            }
            else _threatId = -1;

            // G60 đỡ đòn: đối thủ Vồ tới / quái lóe vàng — bot giỏi hay đỡ được
            if (sim.Parryable(side) && _rng.NextDouble() < 0.08 * _skill)
                return Act(DuelAction.Pounce);

            // bị dồn góc đủ lâu: lướt vòng qua đối thủ ra phía trống rồi phản công (không đợi nhịp nghĩ)
            bool burst = me.Corner == DuelCorner.Burst && me.CornerCd <= 0f;   // trùm: để dành đòn phá vây, không lướt trốn
            if (pinned && !burst && _pinned > 0.35f + 0.9f * (1f - _skill) && now >= _breakReady && sim.RollReady(side) && WayOut(sim, me, ux, uy, 1.6f, out float ox, out float oy))
            {
                _breakReady = now + 2.2f + 2.6f * (1f - _skill) + (float)_rng.NextDouble();
                _pinned = 0f;
                Press(sim, me, them, now);
                _nextThink = now + 0.05f;
                return DuelCommand.Roll(ox, oy);
            }

            if (now < _nextThink) return DuelCommand.Move(_mx, _my);
            _nextThink = now + 0.08f + (float)_rng.NextDouble() * (0.28f - 0.2f * _skill);

            // sương mù / đối thủ ẩn mình: mất dấu — đi tới chỗ cuối cùng thấy, không ra chiêu bừa
            if (sim.FogHides(side) || them.Body.Invisible)
            {
                Search(sim, me, now);
                return DuelCommand.Move(_mx, _my);
            }
            _seen = true;
            _seenX = them.X;
            _seenY = them.Y;

            // 2) khiên hệ: theo hệ + tình hình
            if (sim.DefendReady(side) && WantsGuard(sim, me, them, edge))
                return Act(DuelAction.Defend);

            Decide(sim, me, them, now, edge, behind);

            // vừa né đẹp: bot giỏi tranh thủ phản đòn bằng Vồ
            if (me.Body.CounterReady && sim.PounceReady(side) && _rng.NextDouble() < _skill)
                return Act(DuelAction.Pounce);

            // 3) Tuyệt chiêu: đầy Nộ + đối thủ trong tầm (bot giỏi chờ đối thủ không đang ẩn / đang lướt)
            float reach = edge + sim.Config.Hunt.HunterSize * 2f;
            if (sim.UltimateReady(side) && InRange(me.UltimateDef, reach) && !them.Body.Invulnerable)
                return Act(DuelAction.Ultimate);

            // lâu chưa ra đòn thì nóng ruột: chiêu + vồ dễ ra hơn
            float idle = now - _struckAt, urge = Math.Max(0f, Math.Min(1f, (idle - 0.8f) / Patience));

            // 4) chiêu hệ đúng tầm (Kỹ thuật hay dùng hơn)
            if (sim.SkillReady(side) && InRange(me.SkillDef, reach) &&
                _rng.NextDouble() < Math.Max((_style == BotStyle.Technical ? 0.85 : 0.55) * (0.5 + 0.5 * _skill), urge * 0.9))
                return Act(DuelAction.Skill);

            // 5) Vồ: đối thủ đang hở thì vồ ngay; không thì theo độ hăng
            if (sim.PounceReady(side) && _mood != Mood.Retreat &&
                (sim.IsOpen(them) || _rng.NextDouble() < Math.Max(0.12f + 0.35f * Aggression(me, them), urge * 0.7f)))
                return Act(DuelAction.Pounce);

            Position(sim, me, them, ux, uy, edge, behind, now);
            return DuelCommand.Move(_mx, _my);
        }

        // ------------------------------------------------------------------ ý định

        /// <summary>Chịu được bao lâu không ra đòn (bot giỏi / đang giận: ngắn).</summary>
        private float Patience => 0.7f + 0.9f * (1f - _skill);

        /// <summary>Đếm đòn mình vừa ra ở bước trước.</summary>
        private void Watch(DuelSimulation sim, int side, float now)
        {
            foreach (DuelEvent e in sim.Events)
            {
                if (e.Side != side) continue;
                switch (e.Kind)
                {
                    case HuntEventKind.Bite:
                        _bites++;
                        _struckAt = now;
                        break;
                    case HuntEventKind.Lunge:
                    case HuntEventKind.Pounce:
                    case HuntEventKind.Skill:
                    case HuntEventKind.Ultimate:
                        _struckAt = now;
                        break;
                }
            }
        }

        private void Press(DuelSimulation sim, DuelFighter me, DuelFighter them, float now)
        {
            float a = Aggression(me, them);
            _mood = Mood.Press;
            _moodUntil = now + 1.8f + 2.4f * a + 1.6f * _skill + (float)_rng.NextDouble() * 1.4f;
            _strikeFrom = 0.5f + (float)_rng.NextDouble() * (0.6f + 1.1f * a);
            _bites = 0;
            _bitesMax = Flurry();
        }

        /// <summary>1 đợt cào mấy nhát (bot giỏi cào dồn hơn).</summary>
        private int Flurry() => 2 + (int)(_skill * 4f * (float)_rng.NextDouble() + _skill * 1.5f);

        /// <summary>Đổi ý định: đang lùi / gườm mà bị áp sát thì đánh lại; đánh đủ lâu thì nghỉ 1 nhịp; máu thấp thì lùi ngắn nếu còn chỗ.</summary>
        private void Decide(DuelSimulation sim, DuelFighter me, DuelFighter them, float now, float edge, float behind)
        {
            bool idleTooLong = now - _struckAt > 0.8f + Patience;
            switch (_mood)
            {
                case Mood.Retreat:   // hết giờ / hết chỗ / đối thủ thôi đuổi / đối thủ hở: quay lại đánh
                    if (now >= _moodUntil || behind < 0.9f || edge > 3f || sim.IsOpen(them)) Press(sim, me, them, now);
                    return;
                case Mood.Stalk:   // bị áp sát lại là đánh ngay, không lùi tiếp
                    if (now >= _moodUntil || (edge < 0.75f && now >= _hopUntil) || idleTooLong || sim.IsOpen(them)) Press(sim, me, them, now);
                    return;
                case Mood.Break:
                    if (now >= _moodUntil || behind > 1.6f) Press(sim, me, them, now);
                    return;
            }
            if (_moodUntil < 0f) Press(sim, me, them, now);
            if (Shaken(sim, me, them) && now >= _retreatReady && behind > 1.6f && edge < 1.6f && !sim.IsOpen(them))
            {
                _mood = Mood.Retreat;
                _moodUntil = now + 0.55f + (float)_rng.NextDouble() * 0.45f + (_style == BotStyle.Defensive ? 0.3f : 0f);
                _retreatReady = _moodUntil + 3.5f + (float)_rng.NextDouble() * 2.5f + (_style == BotStyle.Aggressive ? 2f : 0f);
                return;
            }
            if (behind < 0.7f && edge < 1.3f && _pinned > 0.5f + 0.8f * (1f - _skill) && now >= _breakReady && edge > 0.15f)   // hết lượt lướt: đi vòng men viền ra
            {
                _mood = Mood.Break;
                _moodUntil = now + 0.5f + (float)_rng.NextDouble() * 0.3f;
                _breakReady = _moodUntil + 2f + (float)_rng.NextDouble() * 1.5f;
                return;
            }
            if (now < _moodUntil) return;
            if (idleTooLong || (edge < 0.75f && behind < 1.4f))   // chưa đánh được nhát nào / đang giằng co mà sau lưng hết chỗ: đánh tiếp
            {
                Press(sim, me, them, now);
                return;
            }
            // đánh đủ 1 đợt: nhảy lùi rồi đi vòng gườm, xong lại lao vào (như mèo đánh nhau thật)
            _mood = Mood.Stalk;
            _hopUntil = edge < 0.9f ? now + 0.22f + 0.12f * (float)_rng.NextDouble() : now;
            _moodUntil = _hopUntil + (0.3f + 0.8f * (1f - _skill)) * (0.7f + 0.6f * (float)_rng.NextDouble()) * (1.3f - 0.6f * Aggression(me, them)) * (me.Enraged ? 0.5f : 1f);
        }

        /// <summary>Máu thấp hơn hẳn + chưa có khiên: muốn lùi 1 nhịp (đối thủ đánh càng đau càng sợ sớm). Trùm nổi giận thì không lùi.</summary>
        private bool Shaken(DuelSimulation sim, DuelFighter me, DuelFighter them)
        {
            if (me.Enraged) return false;
            float risk = them.Body.Atk / Math.Max(1f, me.Body.Def + 1f);
            float below = 0.22f + 0.12f * Math.Min(2f, risk) + (_style == BotStyle.Defensive ? 0.08f : 0f);
            return me.Hp01 < below && me.Hp01 < them.Hp01 && me.Body.BuffLeft <= 0f && !sim.DefendReady(me.Side);
        }

        // ------------------------------------------------------------------ đứng chỗ nào

        private void Position(DuelSimulation sim, DuelFighter me, DuelFighter them, float ux, float uy, float edge, float behind, float now)
        {
            if (now >= _strafeUntil)
            {
                _strafe = _rng.NextDouble() < 0.5 ? -1 : 1;
                _strafeUntil = now + 0.8f + (float)_rng.NextDouble() * 1.6f;
            }
            if (Room(sim, me, -uy * _strafe, ux * _strafe) < 0.8f)   // phía đang lượn là viền: lượn phía kia
            {
                _strafe = -_strafe;
                _strafeUntil = now + 1.2f;
            }
            float sx = -uy * _strafe, sy = ux * _strafe;
            HuntConfig h = sim.Config.Hunt;
            switch (_mood)
            {
                case Mood.Retreat:   // vừa lùi vừa lượn; gần viền thì lượn nhiều hơn lùi
                {
                    float back = Math.Min(1f, behind / 2f);
                    Go(sim, me, -ux * back + sx * (1.1f - 0.6f * back), -uy * back + sy * (1.1f - 0.6f * back), 1f);
                    return;
                }
                case Mood.Break:   // men viền vòng ra chỗ trống
                    if (WayOut(sim, me, ux, uy, 0.9f, out float ox, out float oy)) Set(ox, oy);
                    else Set(0f, 0f);
                    return;
                case Mood.Stalk:   // đi vòng quanh, chậm rãi, giữ khoảng vừa tầm lao
                {
                    if (now < _hopUntil && behind > 0.6f)
                    {
                        Go(sim, me, -ux + sx * 0.35f, -uy + sy * 0.35f, 1f);
                        return;
                    }
                    float want = 1.9f, pull = Math.Max(-1f, Math.Min(1f, (edge - want) / 0.8f));
                    if (pull < 0f && behind < 0.9f) pull = 0f;   // sau lưng là viền: không lùi thêm
                    Go(sim, me, sx + ux * pull, sy + uy * pull, 0.62f);
                    return;
                }
            }
            if (now < _sidestepUntil)   // cào vài nhát rồi lách sang bên 1 nhịp (vẫn sát đối thủ)
            {
                Go(sim, me, sx + ux * 0.25f, sy + uy * 0.25f, 0.8f);
                return;
            }
            if (edge <= h.BiteReach && _bites >= _bitesMax)
            {
                _bites = 0;
                _bitesMax = Flurry();
                _sidestepUntil = now + 0.14f + 0.85f * (1f - _skill) * (0.6f + 0.8f * (float)_rng.NextDouble());
                Go(sim, me, sx + ux * 0.25f, sy + uy * 0.25f, 0.8f);
                return;
            }
            float stop = Math.Max(h.BiteReach * 0.9f, Math.Min(_strikeFrom, Lunge(sim, me) - 0.3f));
            if (edge > stop) Go(sim, me, ux * 0.92f + sx * 0.3f, uy * 0.92f + sy * 0.3f, 1f);   // tới gần, hơi lượn cho khó đoán
            else Set(0f, 0f);   // trong tầm: đứng yên tự lao tới cào
        }

        private static float Lunge(DuelSimulation sim, DuelFighter me) => me.Melee.DashRange > 0f ? me.Melee.DashRange : sim.Config.Hunt.LungeRange;

        /// <summary>Mất dấu đối thủ: tới chỗ cuối cùng thấy, tới nơi rồi thì đi vòng tìm quanh giữa bãi.</summary>
        private void Search(DuelSimulation sim, DuelFighter me, float now)
        {
            float tx = _seenX - me.X, ty = _seenY - me.Y, d = (float)Math.Sqrt(tx * tx + ty * ty);
            if (_seen && d > 0.6f)
            {
                Go(sim, me, tx / d, ty / d, 0.85f);
                _nextThink = now + 0.15f;
                return;
            }
            _seen = false;
            double a = _rng.NextDouble() * Math.PI * 2.0;
            Go(sim, me, -me.X * 0.3f + (float)Math.Cos(a) * 0.6f, -me.Y * 0.3f + (float)Math.Sin(a) * 0.6f, 0.7f);
            _nextThink = now + 0.35f;
        }

        private DuelCommand Act(DuelAction a) => DuelCommand.Do(a, _mx, _my);

        private void Set(float x, float y)
        {
            _mx = x;
            _my = y;
        }

        /// <summary>Đi theo hướng (x, y), tốc độ 0..1. Sắp chạm viền thì trượt dọc theo viền thay vì húc vào chạy tại chỗ.</summary>
        private void Go(DuelSimulation sim, DuelFighter me, float x, float y, float speed)
        {
            float m = (float)Math.Sqrt(x * x + y * y);
            if (m < 1e-4f)
            {
                Set(0f, 0f);
                return;
            }
            x /= m;
            y /= m;
            Slide(sim, me, ref x, ref y);
            Set(x * speed, y * speed);
        }

        /// <summary>Bỏ phần hướng chạy đâm ra ngoài viền (càng sát càng bỏ nhiều).</summary>
        private static void Slide(DuelSimulation sim, DuelFighter me, ref float x, ref float y)
        {
            float r = (float)Math.Sqrt(me.X * me.X + me.Y * me.Y);
            if (r < 0.5f) return;
            float nx = me.X / r, ny = me.Y / r, outward = x * nx + y * ny;
            float left = sim.Arena.EdgeAt(me.X, me.Y) - me.Size - r;
            if (outward <= 0f || left > 0.6f) return;
            float cut = outward * (1f - Math.Max(0f, left) / 0.6f) * 1.15f;
            x -= nx * cut;
            y -= ny * cut;
            float m = (float)Math.Sqrt(x * x + y * y);
            if (m < 0.2f)   // chạy thẳng góc vào viền: rẽ sang bên
            {
                x = -ny;
                y = nx;
                return;
            }
            x /= m;
            y /= m;
        }

        /// <summary>Còn bao nhiêu mét trống theo hướng đơn vị (dx, dy) tới viền bãi / cột pha lê.</summary>
        private static float Room(DuelSimulation sim, DuelFighter me, float dx, float dy)
        {
            // giao của tia với đường tròn viền tại hướng đang đứng (bãi 1vs1 tròn; bãi méo thì gần đúng)
            float R = sim.Arena.EdgeAt(me.X, me.Y) - me.Size;
            float b = me.X * dx + me.Y * dy, c = me.X * me.X + me.Y * me.Y - R * R;
            float room = Math.Max(0f, -b + (float)Math.Sqrt(Math.Max(0f, b * b - c)));
            foreach (ArenaObstacle p in sim.Pillars)
            {
                float px = p.X - me.X, py = p.Y - me.Y, along = px * dx + py * dy;
                if (along <= 0f || along > room) continue;
                float off = Math.Abs(px * dy - py * dx);
                if (off < p.Radius + me.Size * 0.8f) room = Math.Max(0f, along - p.Radius - me.Size * 0.8f);
            }
            return room;
        }

        /// <summary>Đường thoát khi bị dồn góc: lách qua 2 bên đối thủ, bên nào trống hơn. false = 2 bên đều kẹt.</summary>
        private bool WayOut(DuelSimulation sim, DuelFighter me, float ux, float uy, float need, out float ox, out float oy)
        {
            ox = oy = 0f;
            float best = need;
            for (int k = 0; k < 6; k++)
            {
                float ang = (k < 2 ? 58f : k < 4 ? 78f : 98f) * (float)Math.PI / 180f * (k % 2 == 0 ? _strafe : -_strafe);
                float c = (float)Math.Cos(ang), s = (float)Math.Sin(ang), dx = ux * c - uy * s, dy = ux * s + uy * c;
                float room = Math.Min(2.6f, Room(sim, me, dx, dy)) - (k / 2) * 0.12f;
                if (room <= best) continue;
                best = room;
                ox = dx;
                oy = dy;
            }
            return best > need;
        }

        /// <summary>Hướng né bị viền chặn thì xoay dần sang bên cho tới khi còn chỗ chạy.</summary>
        private static void Escape(DuelSimulation sim, DuelFighter me, ref float fx, ref float fy)
        {
            float m = (float)Math.Sqrt(fx * fx + fy * fy);
            if (m < 1e-4f) return;
            float x = fx / m, y = fy / m, best = -1f, bx = x, by = y;
            for (int k = 0; k < 7; k++)
            {
                float ang = ((k + 1) / 2) * 35f * (k % 2 == 0 ? 1f : -1f) * (float)Math.PI / 180f;
                float c = (float)Math.Cos(ang), s = (float)Math.Sin(ang), dx = x * c - y * s, dy = x * s + y * c;
                float score = Math.Min(1.4f, Room(sim, me, dx, dy)) * (0.35f + 0.65f * c);
                if (score <= best + 0.02f) continue;
                best = score;
                bx = dx;
                by = dy;
            }
            fx = bx;
            fy = by;
        }
    }
}
