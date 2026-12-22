using System;

namespace PawAI.Battle
{
    /// <summary>
    /// Leo tháp: đối thủ bị dồn sát viền (22/12/2026, Dat: "thỉnh thoảng boss cứ chạy mà k đánh trả ... nhất là khi tôi dí boss tới gần viền").
    ///  * <b>Phá vây</b> (trùm, tinh anh, đầu đàn — quái lẫn bé nhiễm bóng): bị ép quá <see cref="DuelConfig.CornerPatience"/> giây thì gồng lên,
    ///    vòng đỏ báo trước, lóe vàng là đỡ được, rồi nổ sóng đẩy người chơi ra giữa sân. Lướt ra / đỡ đúng lúc thì không sao.
    ///  * <b>Lách</b> (quái nhỏ): men theo viền chạy vòng ra chỗ trống, không lùi đầu vào viền.
    /// Tất định như mọi đòn khác. Trận 1vs1 không bật (<see cref="DuelFighter.Corner"/> = None) nên không đổi gì.
    /// </summary>
    public sealed partial class DuelSimulation
    {
        /// <summary>Tốc độ bị sóng phá vây đẩy đi (m/s): trượt ra trong ~0,2 giây, không nhảy cóc.</summary>
        private const float ShoveSpeed = 11f;

        /// <summary>Bé bên `side` biết phá vây khi bị dồn góc (trùm + tinh anh bé nhiễm bóng; quái tự đặt theo loại).</summary>
        public void SetCornerBreak(int side) => _f[Side(side)].Corner = DuelCorner.Burst;

        /// <summary>Đang bị ép vào viền: sát mép bãi, đối thủ đứng gần và ở phía trong.</summary>
        public bool Cornered(int side) => Pressed(_f[Side(side)], _f[1 - Side(side)]);

        private bool Pressed(DuelFighter f, DuelFighter o)
        {
            float r = (float)Math.Sqrt(f.X * f.X + f.Y * f.Y);
            if (r < 0.5f || !o.Alive || o.Body.Invisible || WallLeft(f, r) > _cfg.CornerDistance || Edge(f, o) > _cfg.CornerGap) return false;
            return (o.X - f.X) * f.X + (o.Y - f.Y) * f.Y < 0f;
        }

        private float WallLeft(DuelFighter f, float r) => Arena.EdgeAt(f.X, f.Y) - f.Size - r;

        /// <summary>Đếm thời gian bị ép (chạy mỗi bước, kể cả lúc đang ra đòn).</summary>
        private void TickCorner(DuelFighter f, DuelFighter o, float dt)
        {
            if (f.Corner == DuelCorner.None) return;
            f.CornerCd -= dt;
            f.CornerT = Pressed(f, o) ? f.CornerT + dt : Math.Max(0f, f.CornerT - dt * 1.5f);
        }

        private bool WantsBurst(DuelFighter f) =>
            f.Corner == DuelCorner.Burst && f.CornerCd <= 0f && f.CornerT >= _cfg.CornerPatience * (f.Enraged || (f.IsMonster && f.Monster.Enraged) ? 0.7f : 1f);

        private float BurstRadius(DuelFighter f) => f.Size + _cfg.BurstReach;

        // ------------------------------------------------------------------ quái: 1 đòn đập riêng

        /// <summary>Đòn phá vây của quái: đi đúng đường đòn đập (lấy đà, vùng đỏ, đỡ được, phá thế thì mất), nổ thì đẩy bé ra.</summary>
        private MonsterAttackDef BurstOf(DuelFighter f)
        {
            if (f.BurstDef == null)
                f.BurstDef = new MonsterAttackDef
                {
                    Move = MonsterMove.Burst, Range = 2f, Radius = BurstRadius(f), Windup = _cfg.BurstWindup, Recover = 0.35f, Cooldown = 0.5f, Power = _cfg.BurstPower,
                };
            return f.BurstDef;
        }

        /// <summary>Quái lách men viền: hướng đi (đơn vị) khi đang lách. false = không lách.</summary>
        private bool Slipping(DuelFighter f, DuelFighter o, float dt, out float dx, out float dy)
        {
            dx = dy = 0f;
            if (f.SlipLeft > 0f) f.SlipLeft -= dt;
            else if (f.Corner == DuelCorner.Slip && f.CornerCd <= 0f && f.CornerT >= _cfg.CornerPatience * 0.6f)
            {
                f.SlipLeft = _cfg.SlipSeconds;
                f.CornerCd = _cfg.CornerEvery * 0.6f;
                f.CornerT = 0f;
                // rẽ về phía đối thủ đang lệch ra xa hơn
                f.SlipSide = f.X * (o.Y - f.Y) - f.Y * (o.X - f.X) > 0f ? -1f : 1f;
            }
            if (f.SlipLeft <= 0f) return false;
            float r = Math.Max(0.1f, (float)Math.Sqrt(f.X * f.X + f.Y * f.Y));
            dx = -f.Y / r * f.SlipSide - f.X / r * 0.35f;
            dy = f.X / r * f.SlipSide - f.Y / r * 0.35f;
            return true;
        }

        /// <summary>
        /// Quái đánh xa / lao húc bị ôm sát lúc tới lượt đánh: có lúc nhảy lùi lấy đà rồi ra đòn xa (không thì đánh gần như thường).
        /// true = vừa bắt đầu nhảy.
        /// </summary>
        private bool Hops(DuelFighter f, float ux0, float uy0, float dist, float edge)
        {
            HuntMonster m = f.Monster;
            MonsterMove p = m.Def.Primary.Move;
            if (f.HopCd > 0f || edge > 1.1f || dist < 1e-3f || (p != MonsterMove.Charge && p != MonsterMove.Ranged)) return false;
            f.HopCd = 1.2f;
            float ux = -ux0 / dist, uy = -uy0 / dist;
            float side = m.Strafe * 0.6f, dx = ux - uy * side, dy = uy + ux * side, d = (float)Math.Sqrt(dx * dx + dy * dy);
            dx /= d;
            dy /= d;
            if (Arena.Chord(f.X, f.Y, dx, dy, f.Size, false) < 1.5f) return false;   // sau lưng hết chỗ
            if (_rng.NextDouble() >= _cfg.HopChance) return false;
            f.HopCd = _cfg.HopEvery;
            f.HopLeft = _cfg.HopSeconds;
            f.HopX = dx;
            f.HopY = dy;
            m.Strafe = -m.Strafe;
            return true;
        }

        /// <summary>Bé ôm sát mà đòn lớn còn lâu mới hồi → tát trả (trùm, đầu đàn, quái đòn chậm; Nhờn / Dơi vốn cắn nhanh rồi).</summary>
        private bool Jabs(DuelFighter f, float edge)
        {
            HuntMonster m = f.Monster;
            if ((!m.HasPoise && m.Def.Primary.Cooldown < 2f) || f.JabCd > 0f || m.Cooldown < 0.35f || edge > 0.7f) return false;
            f.JabCd = _cfg.JabEvery * (m.Enraged ? _h.EnrageCooldown : 1f);
            return true;
        }

        private MonsterAttackDef JabOf(DuelFighter f)
        {
            if (f.JabDef == null)
                f.JabDef = new MonsterAttackDef { Move = MonsterMove.Melee, Range = 0.7f, Windup = _cfg.JabWindup, Recover = 0.22f, Cooldown = 0.3f, Power = _cfg.JabPower };
            return f.JabDef;
        }

        /// <summary>Quái không có đòn xa / lao húc: bé giữ khoảng quá lâu thì chồm tới.</summary>
        private bool Chases(DuelFighter f, float edge)
        {
            MonsterDef d = f.Monster.Def;
            if (f.ChaseCd > 0f || f.FarT < _cfg.ChaseAfter * (f.Monster.Enraged ? 0.7f : 1f) || edge > _cfg.ChaseRange || Reaches(d.Primary) || Reaches(d.Secondary)) return false;
            f.ChaseCd = _cfg.ChaseEvery;
            f.FarT = 0f;
            return true;
        }

        private static bool Reaches(MonsterAttackDef a) => a != null && (a.Move == MonsterMove.Ranged || a.Move == MonsterMove.Charge);

        private MonsterAttackDef ChaseOf(DuelFighter f)
        {
            if (f.ChaseDef == null)
                f.ChaseDef = new MonsterAttackDef
                {
                    Move = MonsterMove.Leap, Range = _cfg.ChaseRange, Radius = f.Size + 0.6f, Windup = _cfg.ChaseWindup, Recover = 0.5f, Cooldown = 0.6f, Power = _cfg.ChasePower,
                };
            return f.ChaseDef;
        }

        // ------------------------------------------------------------------ bé nhiễm bóng: gồng rồi nổ

        /// <summary>Bé (trùm / tinh anh) đang gồng phá vây hoặc vừa bắt đầu gồng: đứng yên, bỏ qua phần còn lại của bước.</summary>
        private bool UpdateBurst(DuelFighter f, DuelFighter o, float dt)
        {
            Hunter h = f.Body;
            if (f.BurstLeft <= 0f)
            {
                if (!WantsBurst(f) || h.Action == HunterAction.Pounce || h.Action == HunterAction.Dash || h.Action == HunterAction.Roll) return false;
                f.BurstLeft = _cfg.BurstWindup;
                f.CornerT = 0f;
                f.CornerCd = _cfg.CornerEvery;
                HuntZone z = HuntZone.Circle(h.X, h.Y, BurstRadius(f));
                Warn(f, z, f.BurstLeft);
                Emit(HuntEventKind.Telegraph, f.Side, o.Side, 0f, false, h.X, h.Y, (int)MonsterMove.Burst);
            }
            h.BiteT = -1f;
            h.LungeLeft = 0f;
            h.MoveX = h.MoveY = 0f;
            f.VelX = f.VelY = 0f;
            if (h.Action != HunterAction.Cast) SetAction(h, HunterAction.Cast);
            HuntMath.Face(h, o.X - h.X, o.Y - h.Y);
            f.BurstLeft -= dt;
            foreach (DuelStrike w in f.Warns)
            {
                w.Delay = Math.Max(0f, f.BurstLeft) + dt;
                w.Zone = HuntZone.Circle(h.X, h.Y, w.Zone.Radius);
            }
            if (f.BurstLeft > 0f) return true;
            f.BurstLeft = 0f;
            ClearWarns(f);
            Explode(f, o, HuntZone.Circle(h.X, h.Y, BurstRadius(f)), BurstOf(f));
            SetAction(h, HunterAction.Idle);
            h.AttackCd = 0f;
            return true;
        }

        /// <summary>Choáng / bị đỡ giữa lúc gồng: mất đòn phá vây.</summary>
        private void CancelBurst(DuelFighter f)
        {
            if (f.BurstLeft <= 0f) return;
            f.BurstLeft = 0f;
            ClearWarns(f, true);
            if (f.Body.Action == HunterAction.Cast) SetAction(f.Body, HunterAction.Hurt);
        }

        /// <summary>Sóng phá vây nổ: trúng thì mất máu + bị đẩy ra xa (về phía giữa sân); lướt kịp / đứng ngoài thì né được.</summary>
        private void Explode(DuelFighter f, DuelFighter o, HuntZone z, MonsterAttackDef a)
        {
            Emit(HuntEventKind.Slam, f.Side, -1, z.Radius, false, z.X, z.Y, (int)MonsterMove.Burst);
            bool safe = o.Body.Invulnerable;
            ZoneHit(f, o, z, a, DuelHit.Zone);
            if (safe || !o.Alive || !z.Touches(o.X, o.Y, o.Size * 0.6f)) return;
            Shove(o, o.X - f.X, o.Y - f.Y, _cfg.BurstPush);
        }

        /// <summary>Đẩy trượt đi `distance` mét (dùng đường hút của hố đen: chạy dần, kẹp trong bãi).</summary>
        private void Shove(DuelFighter o, float dx, float dy, float distance)
        {
            float d = (float)Math.Sqrt(dx * dx + dy * dy);
            if (d < 1e-4f)
            {
                dx = -o.X;
                dy = -o.Y;
                d = Math.Max(1e-4f, (float)Math.Sqrt(dx * dx + dy * dy));
            }
            o.PullX = o.X + dx / d * distance;
            o.PullY = o.Y + dy / d * distance;
            o.PullSpeed = ShoveSpeed;
            o.PullLeft = distance / ShoveSpeed;
            o.Body.BiteT = -1f;
            o.Body.LungeLeft = 0f;
            o.Body.HurtLeft = Math.Max(o.Body.HurtLeft, _cfg.HeavyHurtTime);
        }
    }
}
