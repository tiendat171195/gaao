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
    /// Người chơi trên máy này: View đẩy thao tác vào đây — hình vừa vẽ (Vồ / chiêu / khiên / Tuyệt chiêu + hạng nét) hoặc cú vuốt (lướt né).
    /// Vẽ lúc bé đang bận / sắp hồi xong thì giữ <see cref="BufferSeconds"/> giây rồi tự ra khi rảnh; chiêu chưa mở thì gửi ngay để trận báo "khóa".
    /// Vuốt né và hình vẽ có 2 bộ đệm riêng: né xong là hình vừa vẽ ra luôn.
    /// </summary>
    public sealed class LocalController : IDuelController
    {
        public float BufferSeconds = 0.6f, DodgeBufferSeconds = 0.25f;

        private DuelAction _pending;
        private float _pendingAt = -1f, _rollAt = -1f;
        private int _pendingGrade = -1;
        private float _px, _py;
        private bool _roll;

        /// <summary>Thao tác vừa nhận từ gesture (thay thao tác cùng loại chưa ra). `grade` = hạng nét vẽ (-1 = không vẽ); lướt né: (x, y) = hướng lướt trên bãi.</summary>
        public void Press(DuelAction action, float now, int grade = -1, float x = 0f, float y = 0f)
        {
            if (action == DuelAction.Dodge)
            {
                _roll = true;
                _rollAt = now;
                _px = x;
                _py = y;
                return;
            }
            _pending = action;
            _pendingAt = now;
            _pendingGrade = grade;
        }

        /// <summary>Hình đã vẽ, đang chờ bé rảnh để ra (None = không có).</summary>
        public DuelAction Pending => _pending;

        public DuelCommand Think(DuelSimulation sim, int side)
        {
            if (_roll)
            {
                if (sim.Time - _rollAt > DodgeBufferSeconds + 1e-4f) _roll = false;
                else if (Usable(sim, side, DuelAction.Dodge))
                {
                    _roll = false;
                    return DuelCommand.Roll(_px, _py);
                }
            }
            if (_pending == DuelAction.None) return default;
            if (sim.Time - _pendingAt > BufferSeconds + 1e-4f) _pending = DuelAction.None;   // quá hạn: bỏ
            else if (Usable(sim, side, _pending))
            {
                DuelAction act = _pending;
                _pending = DuelAction.None;
                return _pendingGrade >= 0 ? DuelCommand.Drawn(act, _pendingGrade) : DuelCommand.Do(act);
            }
            return default;
        }

        /// <summary>Ra được ngay (hoặc chưa mở: gửi để trận báo khóa).</summary>
        public static bool Usable(DuelSimulation sim, int side, DuelAction a)
        {
            DuelFighter f = sim.Fighters[side];
            switch (a)
            {
                case DuelAction.Pounce: return !f.HasPounce || sim.PounceReady(side);
                case DuelAction.Dodge: return sim.RollReady(side);
                case DuelAction.Skill: return f.SkillDef == null || sim.SkillReady(side);
                case DuelAction.Defend: return f.DefenseDef == null || sim.DefendReady(side);
                case DuelAction.Ultimate: return f.UltimateDef == null || sim.UltimateReady(side);
                default: return sim.Extra(side, a) == null || sim.ExtraReady(side, a);
            }
        }
    }

    /// <summary>
    /// Bot 1vs1 (đấu với máy, người chơi ảo ở máy chủ, bé nhiễm bóng ở tháp). Làm đúng 2 việc như người chơi (G69): vuốt né vùng đỏ sắp nổ
    /// và vẽ hình ra đòn, qua đúng cổng lệnh (không ăn gian); bước chân + cào là bé tự làm. Cách đánh theo:
    ///  * <b>tay nghề</b> 0..1: thấy vùng chiêu hay không, vuốt sát giờ (né chuẩn) hay vuốt bừa, vẽ 1 hình mất bao lâu, nét đẹp hay xấu;
    ///  * <b>hệ</b> của bé: Lửa bật vòng lửa khi áp sát; Nước khiên khi máu thấp; Ánh Sáng / Thép canh lúc đối thủ ra đòn; Bóng Tối ẩn mình né chiêu;
    ///  * <b>chỉ số</b> + <b>lối đánh</b> của người chơi ảo (Hăng / Thủ / Kỹ thuật / Cân bằng): hay Vồ hay để dành.
    /// </summary>
    public class BotController : IDuelController
    {
        protected readonly float _skill;
        protected readonly BotStyle _style;
        protected readonly IRandom _rng;
        private float _nextAct = -1f;
        private int _threatId = -1;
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

        public DuelCommand Think(DuelSimulation sim, int side)
        {
            DuelFighter me = sim.Fighters[side], them = sim.Opponent(side);
            if (sim.IsOver || !me.Alive) return default;
            float now = sim.Time;
            if (Threat(sim, side, out float fx, out float fy, out int id, out float timeLeft))
            {
                if (id != _threatId)   // vùng mới: có thấy không, định vuốt lúc đòn còn bao giây (giỏi = sát giờ, vụng = vuốt sớm)
                {
                    _threatId = id;
                    _rollAt = _rng.NextDouble() < 0.12 + 0.72 * _skill ? 0.08f + (float)_rng.NextDouble() * (0.1f + 0.7f * (1f - _skill)) : -1f;
                }
                if (_rollAt > 0f && timeLeft <= _rollAt)
                {
                    if (sim.RollReady(side))
                    {
                        _rollAt = -1f;
                        return DuelCommand.Roll(fx, fy);
                    }
                    if (timeLeft < 0.25f && sim.DefendReady(side))   // hết lượt lướt: bot giỏi kịp bật khiên
                    {
                        _rollAt = -1f;
                        if (_rng.NextDouble() < _skill * GuardLove(me)) return Draw(DuelAction.Defend, now);
                    }
                }
            }
            else _threatId = -1;

            if (_nextAct < 0f) _nextAct = now + 0.25f + (float)_rng.NextDouble() * (0.9f - 0.5f * _skill);
            if (now < _nextAct) return default;
            DuelAction a = Choose(sim, me, them, side);
            if (a != DuelAction.None) return Draw(a, now);
            _nextAct = now + 0.1f + (float)_rng.NextDouble() * 0.12f;
            return default;
        }

        /// <summary>Vẽ hình nào bây giờ (None = chưa cần / chưa hồi).</summary>
        private DuelAction Choose(DuelSimulation sim, DuelFighter me, DuelFighter them, int side)
        {
            float edge = sim.Gap, reach = edge + sim.Config.Hunt.HunterSize * 2f;
            if (me.Body.CounterReady && sim.PounceReady(side) && _rng.NextDouble() < 0.3 + 0.7 * _skill) return DuelAction.Pounce;   // vừa né đẹp: Vồ trả đòn
            if (sim.UltimateReady(side) && InRange(me.UltimateDef, reach) && !them.Body.Invulnerable) return DuelAction.Ultimate;
            if (sim.DefendReady(side) && WantsGuard(sim, me, them, edge)) return DuelAction.Defend;
            if (sim.SkillReady(side) && InRange(me.SkillDef, reach) && !them.Body.Invisible &&
                _rng.NextDouble() < (_style == BotStyle.Technical ? 0.95 : 0.75) * (0.55 + 0.45 * _skill)) return DuelAction.Skill;
            if (me.Extras.Length > 0)
            {
                DuelAction extra = ChooseExtra(sim, me, them, side, edge, reach);
                if (extra != DuelAction.None) return extra;
            }
            if (sim.PounceReady(side) && (sim.IsOpen(them) || _rng.NextDouble() < 0.3 + 0.5 * Aggression(me, them))) return DuelAction.Pounce;
            return DuelAction.None;
        }

        /// <summary>Chiêu thêm (G96): xét từ 1 chiêu ngẫu nhiên trong bộ, cái nào đang hợp thì dùng.</summary>
        private DuelAction ChooseExtra(DuelSimulation sim, DuelFighter me, DuelFighter them, int side, float edge, float reach)
        {
            int n = me.Extras.Length, from = _rng.Next(n);
            for (int i = 0; i < n; i++)
            {
                DuelMove m = me.Extras[(from + i) % n];
                DuelAction a = DuelMoves.ActionOf(m.Info.Id);
                if (!sim.ExtraReady(side, a) || !Fits(m, me, them, edge, reach)) continue;
                if (_rng.NextDouble() < 0.75 * (0.55 + 0.45 * _skill)) return a;
            }
            return DuelAction.None;
        }

        private static bool Fits(DuelMove m, DuelFighter me, DuelFighter them, float edge, float reach)
        {
            bool themCasting = them.Body.Action == HunterAction.Cast && them.Body.ActionT < 0.3f;
            switch (m.Info.Id)
            {
                case SkillId.Leaf: return themCasting || me.Hp01 < 0.5f && edge < 1.5f;
                case SkillId.Mend: return me.Hp01 < 0.75f;
                case SkillId.Oasis: return me.Hp01 < 0.7f;
                case SkillId.Might: return edge < 2.5f;
                case SkillId.Spirit: return true;
                default:
                    if (them.Body.Invisible) return false;
                    return DuelMoves.IsTrap(m.Info.Id) ? edge < 1.6f : InRange(m.Def, reach);
            }
        }

        /// <summary>Vẽ xong 1 hình: nét đẹp hay xấu theo tay nghề, rồi mất 1 lúc mới vẽ được hình kế.</summary>
        private DuelCommand Draw(DuelAction a, float now)
        {
            _nextAct = now + (0.5f + 0.55f * (1f - _skill) + (float)_rng.NextDouble() * 0.45f) * Tempo;
            double r = _rng.NextDouble();
            return DuelCommand.Drawn(a, r < 0.1 + 0.6 * _skill ? 2 : r > 0.75 + 0.25 * _skill ? 0 : 1);
        }

        /// <summary>Thời gian nghỉ giữa 2 hình × bấy nhiêu.</summary>
        protected virtual float Tempo => 1f;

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

        /// <summary>Vùng chiêu / đạn của đối thủ sắp trúng mình: hướng vuốt ra + id + còn bao lâu.</summary>
        protected static bool Threat(DuelSimulation sim, int side, out float fx, out float fy, out int id, out float timeLeft)
        {
            fx = fy = 0f;
            id = -1;
            timeLeft = float.MaxValue;
            DuelFighter me = sim.Fighters[side];
            float pad = me.Size;
            for (int i = 0; i < sim.Strikes.Count; i++)
            {
                DuelStrike s = sim.Strikes[i];
                if (s.Owner == side || s.Done || s.Delay >= timeLeft) continue;
                if (s.Zone.Distance(me.X, me.Y) > pad) continue;
                timeLeft = s.Delay;
                id = s.Cast;
                Away(s.Zone, me.X, me.Y, out fx, out fy);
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
