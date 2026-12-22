using System;
using PawAI.Core;

namespace PawAI.Battle
{
    /// <summary>
    /// Nguồn điều khiển 1 bé trong trận 1vs1. Trận (<see cref="DuelSimulation"/>) không biết ai điều khiển: người trên máy
    /// (<see cref="LocalController"/>), bot (<see cref="BotController"/>) hay người ở máy khác qua máy chủ (<see cref="RemoteController"/>).
    /// </summary>
    public interface IDuelController
    {
        /// <summary>Lệnh cho bên `side` ở bước sắp chạy (gọi đúng 1 lần mỗi bước, trước <see cref="DuelSimulation.Step"/>).</summary>
        DuelCommand Think(DuelSimulation sim, int side);
    }

    /// <summary>
    /// Người chơi trên máy này: View đẩy hướng chạy + thao tác (từ gesture) vào đây. Thao tác bấm lúc bé đang bận / đang hồi được giữ
    /// <see cref="BufferSeconds"/> giây rồi tự ra khi rảnh (như bộ đệm vuốt G9d); chiêu chưa mở thì gửi ngay để trận báo "khóa".
    /// </summary>
    public sealed class LocalController : IDuelController
    {
        public float BufferSeconds = 0.25f;

        private float _mx, _my;
        private DuelAction _pending;
        private float _pendingAt = -1f;

        /// <summary>Hướng chạy hiện tại (0, 0 = đứng yên tự đánh).</summary>
        public void SetMove(float x, float y)
        {
            _mx = x;
            _my = y;
        }

        private int _pendingGrade = -1;
        private float _px, _py;

        /// <summary>Thao tác vừa nhận từ gesture (thay thao tác cũ chưa ra). `grade` = hạng nét vẽ ấn (-1 = không vẽ);
        /// lướt né: (x, y) = hướng lướt trên bãi.</summary>
        public void Press(DuelAction action, float now, int grade = -1, float x = 0f, float y = 0f)
        {
            _pending = action;
            _pendingAt = now;
            _pendingGrade = grade;
            _px = x;
            _py = y;
        }

        public DuelAction Pending => _pending;

        public DuelCommand Think(DuelSimulation sim, int side)
        {
            DuelAction act = DuelAction.None;
            if (_pending != DuelAction.None)
            {
                if (sim.Time - _pendingAt > BufferSeconds + 1e-4f) _pending = DuelAction.None;   // quá hạn: bỏ
                else if (Usable(sim, side, _pending))
                {
                    act = _pending;
                    _pending = DuelAction.None;
                }
            }
            if (act == DuelAction.Dodge) return DuelCommand.Roll(_px, _py);
            if ((act == DuelAction.Skill || act == DuelAction.Ultimate) && _pendingGrade >= 0) return DuelCommand.Drawn(act, _pendingGrade, _mx, _my);
            return DuelCommand.Move(_mx, _my, act);
        }

        /// <summary>Ra được ngay (hoặc chưa mở: gửi để trận báo khóa).</summary>
        public static bool Usable(DuelSimulation sim, int side, DuelAction a)
        {
            DuelFighter f = sim.Fighters[side];
            switch (a)
            {
                case DuelAction.Pounce: return sim.PounceReady(side) || sim.Parryable(side);
                case DuelAction.Dodge: return sim.RollReady(side);
                case DuelAction.Skill: return f.SkillDef == null || sim.SkillReady(side);
                case DuelAction.Defend: return f.DefenseDef == null || sim.DefendReady(side);
                case DuelAction.Ultimate: return f.UltimateDef == null || sim.UltimateReady(side);
                default: return true;
            }
        }
    }

    /// <summary>
    /// Bot 1vs1 (đấu với máy, người chơi ảo ở máy chủ). Đọc trận như người chơi thấy trên màn hình, ra lệnh qua đúng cổng lệnh
    /// (không ăn gian). Cách đánh theo:
    ///  * <b>hệ</b> của bé: Lửa dồn ép + bật vòng lửa khi áp sát; Nước giữ khoảng, khiên nước khi máu thấp; Ánh Sáng canh né rồi phản đòn,
    ///    lá chắn khi đối thủ bắn / lao vào; Thép đứng đỡ đòn bằng giáp rồi búa; Bóng Tối lướt ẩn mình, đánh lén;
    ///  * <b>chỉ số</b>: SPD hơn đối thủ thì hay áp sát + vồ, ATK hơn thì tham đánh, DEF / máu kém thì lùi sớm hơn;
    ///  * <b>lối đánh</b> của người chơi ảo (Hăng / Thủ / Kỹ thuật / Cân bằng) + <b>tay nghề</b> 0..1: thấy vùng chiêu có né không, phản xạ
    ///    nhanh hay chậm, biết bật khiên đúng lúc, dùng chiêu đúng tầm.
    /// Bé nhiễm bóng ở Leo tháp dùng nhịp đánh riêng: <see cref="VillainBot"/> (dùng lại phần đọc trận ở đây).
    /// </summary>
    public class BotController : IDuelController
    {
        protected readonly float _skill;
        protected readonly BotStyle _style;
        protected readonly IRandom _rng;
        private float _nextThink, _reactAt = -1f;
        private int _threatId = -1;
        private int _strafe = 1;
        private float _strafeT;
        private float _mx, _my;
        private float _rollAt = -1f;

        public BotController(float skill, ulong seed, BotStyle style = BotStyle.Balanced)
        {
            _skill = Math.Max(0f, Math.Min(1f, skill));
            _style = style;
            _rng = new SeededRandom(seed, 91UL);
        }

        public float Skill => _skill;
        public BotStyle Style => _style;

        /// <summary>Bot giỏi hay dở theo mức hình nộm cũ (Dễ / Thường / Khó).</summary>
        public static float SkillFor(BotLevel level) => level == BotLevel.Easy ? 0.2f : level == BotLevel.Hard ? 0.85f : 0.5f;

        public virtual DuelCommand Think(DuelSimulation sim, int side)
        {
            DuelFighter me = sim.Fighters[side], them = sim.Opponent(side);
            if (sim.IsOver || !me.Alive) return default;
            float now = sim.Time;
            float dx = them.X - me.X, dy = them.Y - me.Y, dist = (float)Math.Sqrt(dx * dx + dy * dy);
            float ux = dist > 1e-4f ? dx / dist : me.Body.FaceX, uy = dist > 1e-4f ? dy / dist : me.Body.FaceY;
            float edge = sim.Gap;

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

            if (now < _nextThink) return DuelCommand.Move(_mx, _my);
            _nextThink = now + 0.08f + (float)_rng.NextDouble() * (0.28f - 0.2f * _skill);

            // sương mù: mất dấu đối thủ — lần mò về giữa bãi, không ra chiêu bừa (Leo tháp, Hồ Sương Mù)
            if (sim.FogHides(side))
            {
                double a = _rng.NextDouble() * Math.PI * 2.0;
                Set(-me.X * 0.3f + (float)Math.Cos(a) * 0.5f, -me.Y * 0.3f + (float)Math.Sin(a) * 0.5f);
                _nextThink = now + 0.35f;
                return DuelCommand.Move(_mx, _my);
            }

            // 2) khiên hệ: theo hệ + tình hình
            if (sim.DefendReady(side) && WantsGuard(sim, me, them, edge))
                return Act(DuelAction.Defend);

            // máu thấp, chưa có khiên: chỉ lo chạy (trừ khi đối thủ đang hở)
            bool fleeing = Fleeing(sim, me, them);
            if (fleeing && !sim.IsOpen(them))
            {
                Position(sim, me, them, ux, uy, edge);
                return DuelCommand.Move(_mx, _my);
            }

            // bot vụng: lơ đãng, chạy lung tung 1 lúc
            if (_rng.NextDouble() < (1f - _skill) * 0.3f)
            {
                double a = _rng.NextDouble() * Math.PI * 2.0;
                Set((float)Math.Cos(a) * 0.7f, (float)Math.Sin(a) * 0.7f);
                _nextThink = now + 0.3f + (float)_rng.NextDouble() * 0.4f;
                return DuelCommand.Move(_mx, _my);
            }

            // vừa né đẹp: bot giỏi tranh thủ phản đòn bằng Vồ
            if (me.Body.CounterReady && sim.PounceReady(side) && _rng.NextDouble() < _skill)
                return Act(DuelAction.Pounce);

            // 3) Tuyệt chiêu: đầy Nộ + đối thủ trong tầm (bot giỏi chờ đối thủ không đang ẩn / đang lướt)
            if (sim.UltimateReady(side) && InRange(me.UltimateDef, edge + sim.Config.Hunt.HunterSize * 2f) && !them.Body.Invulnerable)
                return Act(DuelAction.Ultimate);

            // 4) chiêu hệ đúng tầm (Kỹ thuật hay dùng hơn)
            if (sim.SkillReady(side) && InRange(me.SkillDef, edge + sim.Config.Hunt.HunterSize * 2f) && !them.Body.Invisible &&
                _rng.NextDouble() < (_style == BotStyle.Technical ? 0.85 : 0.55) * (0.5 + 0.5 * _skill))
                return Act(DuelAction.Skill);

            // 5) Vồ: đối thủ đang hở thì vồ ngay; không thì theo độ hăng
            if (sim.PounceReady(side) && (sim.IsOpen(them) || _rng.NextDouble() < 0.12 + 0.35 * Aggression(me, them)))
                return Act(DuelAction.Pounce);

            Position(sim, me, them, ux, uy, edge);
            return DuelCommand.Move(_mx, _my);
        }

        /// <summary>Đứng chỗ nào: lùi khi máu thấp mà khiên chưa có; không thì áp sát cho bé tự cào (lượn ngang cho khó đoán).</summary>
        private void Position(DuelSimulation sim, DuelFighter me, DuelFighter them, float ux, float uy, float edge)
        {
            _strafeT -= 0.15f;
            if (_strafeT <= 0f)
            {
                _strafe = _rng.NextDouble() < 0.5 ? -1 : 1;
                _strafeT = 1f + (float)_rng.NextDouble() * 2f;
            }
            float sx = -uy * _strafe, sy = ux * _strafe;
            float want = WantedGap(sim, me, them);
            if (edge > want + 0.25f)   // tới gần
            {
                Set(ux * 0.9f + sx * 0.25f, uy * 0.9f + sy * 0.25f);
            }
            else if (edge < want - 0.6f)   // lùi ra (vừa lùi vừa lượn)
            {
                Set(-ux * 0.8f + sx * 0.5f, -uy * 0.8f + sy * 0.5f);
            }
            else Set(0f, 0f);   // trong tầm: đứng yên tự đánh
        }

        private bool Fleeing(DuelSimulation sim, DuelFighter me, DuelFighter them)
        {
            float risk = them.Body.Atk / Math.Max(1f, me.Body.Def + 1f);   // đối thủ đánh đau cỡ nào so với mình
            float retreatBelow = 0.22f + 0.12f * Math.Min(2f, risk) + (_style == BotStyle.Defensive ? 0.08f : 0f);
            return me.Hp01 < retreatBelow && me.Hp01 < them.Hp01 && me.Body.BuffLeft <= 0f && !sim.DefendReady(me.Side);
        }

        private DuelCommand Act(DuelAction a) => DuelCommand.Do(a, _mx, _my);

        private void Set(float x, float y)
        {
            _mx = x;
            _my = y;
        }

        /// <summary>Độ hăng 0..1: lối đánh + hệ + SPD / ATK so với đối thủ.</summary>
        protected float Aggression(DuelFighter me, DuelFighter them)
        {
            float a = _style == BotStyle.Aggressive ? 0.75f : _style == BotStyle.Defensive ? 0.3f : 0.5f;
            if (me.Kit.Element == BattleElement.Fire || me.Kit.Element == BattleElement.Shadow) a += 0.12f;
            if (me.Kit.Element == BattleElement.Water) a -= 0.1f;
            a += (me.Body.Spd / Math.Max(1f, them.Body.Spd) - 1f) * 0.8f;
            a += (me.Body.Atk / Math.Max(1f, them.Body.Def + 1f) - 1f) * 0.25f;
            return Math.Max(0f, Math.Min(1f, a));
        }

        /// <summary>Muốn đứng cách đối thủ bao xa (mép tới mép).</summary>
        private float WantedGap(DuelSimulation sim, DuelFighter me, DuelFighter them)
        {
            HuntConfig h = sim.Config.Hunt;
            if (Fleeing(sim, me, them)) return 3.2f;   // máu thấp, chưa có khiên: chạy lòng vòng chờ hồi chiêu
            return h.BiteReach * 0.8f + (1f - Aggression(me, them)) * 0.9f;
        }

        /// <summary>Hệ này thích bật khiên cỡ nào (khi bị dồn, khi chiêu sắp trúng).</summary>
        protected static float GuardLove(DuelFighter me)
        {
            switch (me.Kit.Element)
            {
                case BattleElement.Steel: return 1f;
                case BattleElement.Light: return 0.9f;
                case BattleElement.Shadow: return 0.95f;
                case BattleElement.Water: return 0.7f;
                default: return 0.6f;
            }
        }

        protected bool WantsGuard(DuelSimulation sim, DuelFighter me, DuelFighter them, float edge)
        {
            float close = sim.Config.Hunt.BiteReach + 0.4f;
            bool themBusy = them.Body.Action == HunterAction.Bite || them.Body.Action == HunterAction.Lunge || them.Body.Action == HunterAction.Pounce;
            bool themCasting = them.Body.Action == HunterAction.Cast && them.Body.ActionT < 0.2f;
            float r = (float)_rng.NextDouble();
            switch (me.Kit.Element)
            {
                case BattleElement.Fire: return edge < close && r < 0.5f + 0.4f * _skill;   // vòng lửa khi áp sát
                case BattleElement.Water: return me.Hp01 < 0.6f && r < 0.4f + 0.5f * _skill;   // khiên nước + hồi máu
                case BattleElement.Light: return (themCasting || (themBusy && edge < close)) && r < 0.35f + 0.6f * _skill;   // lá chắn: chặn đạn / dội đòn
                case BattleElement.Steel: return (themBusy && edge < close || themCasting) && r < 0.35f + 0.6f * _skill;   // giáp thép đứng chịu đòn
                case BattleElement.Shadow: return (themCasting || me.Hp01 < 0.4f) && r < 0.3f + 0.6f * _skill;   // ẩn mình né + đánh lén
                default: return me.Hp01 < 0.4f && r < 0.5f;
            }
        }

        protected static bool InRange(HuntSkillDef s, float centerDist)
        {
            if (s == null) return false;
            switch (s.Form)
            {
                case HuntSkillForm.Line: return centerDist <= s.Length * 0.9f;
                case HuntSkillForm.Cone: return centerDist <= s.Radius * 0.85f;
                case HuntSkillForm.AroundSelf: return centerDist <= s.Radius * 0.8f;
                case HuntSkillForm.Dash: return centerDist <= s.Length * 0.9f;
                case HuntSkillForm.Vortex: return centerDist <= 6f;
                case HuntSkillForm.AtTargets: return centerDist <= 6.5f;
                default: return centerDist <= 6f;   // đạn
            }
        }

        /// <summary>Vùng chiêu / đạn của đối thủ sắp trúng mình: hướng chạy ra + id + còn bao lâu.</summary>
        protected static bool Threat(DuelSimulation sim, int side, out float fx, out float fy, out int id, out float timeLeft)
        {
            fx = fy = 0f;
            id = -1;
            timeLeft = float.MaxValue;
            DuelFighter me = sim.Fighters[side];
            float pad = sim.Config.Hunt.HunterSize + 0.25f;
            for (int i = 0; i < sim.Strikes.Count; i++)
            {
                DuelStrike s = sim.Strikes[i];
                if (s.Owner == side || s.Done || s.Delay >= timeLeft) continue;
                if (s.Zone.Distance(me.X, me.Y) > pad) continue;
                timeLeft = s.Delay;
                id = s.Id;
                Away(s.Zone, me.X, me.Y, out fx, out fy);
            }
            foreach (DuelPatch z in sim.Patches)   // luật bãi: bào tử / dung nham / cát lún đang hoặc sắp có tác dụng dưới chân
            {
                if (!z.Harmful || z.Warn >= timeLeft || z.Warn > 1.2f || !z.Contains(me.X, me.Y, pad)) continue;
                timeLeft = Math.Max(0f, z.Warn);
                id = z.Id;
                Away(HuntZone.Circle(z.X, z.Y, z.Radius), me.X, me.Y, out fx, out fy);
            }
            foreach (DuelShot p in sim.Shots)
            {
                if (p.Owner == side || !p.Alive) continue;
                float rx = me.X - p.X, ry = me.Y - p.Y, v2 = p.VX * p.VX + p.VY * p.VY;
                if (v2 < 1e-4f) continue;
                float t = (rx * p.VX + ry * p.VY) / v2;
                if (t < 0f || t > 1.2f || t >= timeLeft) continue;
                float cx = rx - p.VX * t, cy = ry - p.VY * t;
                float r = p.Radius + pad + (p.Explodes ? p.Skill.Radius * 0.6f : 0f);
                if (cx * cx + cy * cy > r * r) continue;
                timeLeft = t;
                id = p.Id;
                float v = (float)Math.Sqrt(v2);
                float side1 = cx * -p.VY + cy * p.VX >= 0f ? 1f : -1f;   // bước sang ngang, phía đang lệch sẵn
                fx = -p.VY / v * side1;
                fy = p.VX / v * side1;
            }
            return id >= 0;
        }

        private static void Away(HuntZone z, float x, float y, out float fx, out float fy)
        {
            if (z.Shape == ZoneShape.Line)
            {
                float px = x - z.X, py = y - z.Y;
                float across = -px * z.DirY + py * z.DirX;
                float s = across >= 0f ? 1f : -1f;
                fx = -z.DirY * s;
                fy = z.DirX * s;
                return;
            }
            float dx = x - z.X, dy = y - z.Y, d = (float)Math.Sqrt(dx * dx + dy * dy);
            if (d < 1e-3f)
            {
                dx = z.Shape == ZoneShape.Cone ? -z.DirY : 1f;
                dy = z.Shape == ZoneShape.Cone ? z.DirX : 0f;
                d = 1f;
            }
            fx = dx / d;
            fy = dy / d;
            if (z.Shape == ZoneShape.Cone)   // quạt: chạy chéo ra 2 bên thay vì chạy dọc theo quạt
            {
                float s = -dx * z.DirY + dy * z.DirX >= 0f ? 1f : -1f;
                fx = fx * 0.4f - z.DirY * s;
                fy = fy * 0.4f + z.DirX * s;
            }
        }
    }
}
