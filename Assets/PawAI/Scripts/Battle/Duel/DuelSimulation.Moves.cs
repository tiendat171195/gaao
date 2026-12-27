using System;
using System.Collections.Generic;

namespace PawAI.Battle
{
    /// <summary>G96: 16 chiêu thêm khi đấu 1vs1 / Leo tháp (bảng số ở <see cref="DuelMoves"/>): bẫy, hồi máu, khiên lá, gầm, lốc, mèo thần... Mỗi chiêu hồi riêng.</summary>
    public sealed partial class DuelSimulation
    {
        private readonly List<DuelTrap> _traps = new List<DuelTrap>();

        /// <summary>Bẫy đang nằm trên sân của cả 2 bên.</summary>
        public IReadOnlyList<DuelTrap> Traps => _traps;

        /// <summary>Lọc bộ chiêu theo Moves của bé: đòn gốc nào không mang thì bỏ, chiêu nào mang thêm thì dựng số. Moves = 0: để nguyên bộ cũ.</summary>
        private void Equip(DuelFighter f)
        {
            if (f.Kit.Moves == 0) return;
            int moves = SkillBook.Trim(SkillBook.Allowed(f.Kit.Moves, f.Kit));
            f.HasPounce = SkillBook.Has(moves, SkillId.Slam);
            if (!SkillBook.Has(moves, SkillId.Element)) f.SkillDef = null;
            if (!SkillBook.Has(moves, SkillId.Guard)) f.DefenseDef = null;
            if (!SkillBook.Has(moves, SkillId.Ultimate)) f.UltimateDef = null;
            var list = new List<DuelMove>();
            foreach (SkillInfo k in SkillBook.All)
            {
                if ((moves & k.Bit) == 0 || !DuelMoves.IsExtra(DuelMoves.ActionOf(k.Id))) continue;
                HuntSkillDef d = DuelMoves.Def(k.Id, f.Kit.Element);
                if (d != null)
                {
                    d.Name = SkillBook.NameOf(k.Id, f.Kit);
                    d.Power *= _cfg.ExtraPower * DuelConfig.At(_cfg.ExtraMul, f.Kit.Element);
                    d.ArmorPierce *= _cfg.ArmorPierceMul;
                    if (k.Elemental) d.StunSeconds *= DuelConfig.At(_cfg.StunMul, f.Kit.Element);
                }
                list.Add(new DuelMove { Info = k, Def = d });
            }
            f.Extras = list.ToArray();
        }

        public DuelMove Extra(int side, DuelAction a)
        {
            SkillId id = DuelMoves.SkillOf(a);
            foreach (DuelMove m in _f[Side(side)].Extras)
                if (m.Info.Id == id) return m;
            return null;
        }

        /// <summary>Chiêu thêm này ra được ngay bây giờ.</summary>
        public bool ExtraReady(int side, DuelAction a)
        {
            DuelFighter f = _f[Side(side)];
            DuelMove m = Extra(side, a);
            return m != null && m.Cd <= 0f && Free(f) && !(m.Info.Id == SkillId.Leaf && f.Body.BuffLeft > 0f);
        }

        /// <summary>Phần hồi chiêu còn lại 0..1 của 1 thao tác (Tuyệt chiêu: phần Nộ còn thiếu).</summary>
        public float Cooldown01(int side, DuelAction a)
        {
            DuelFighter f = _f[Side(side)];
            switch (a)
            {
                case DuelAction.Pounce: return f.Body.Action == HunterAction.Pounce ? 1f : PounceCooldown01(side);
                case DuelAction.Skill: return SkillCooldown01(side);
                case DuelAction.Defend: return f.Body.BuffLeft > 0f && f.Body.Buff == f.DefenseDef ? 1f : DefendCooldown01(side);
                case DuelAction.Ultimate: return 1f - Rage01(side);
                default:
                {
                    DuelMove m = Extra(side, a);
                    return m == null ? 0f : Cd01(m.Cd, m.Info.DuelCooldown);
                }
            }
        }

        private bool ExtraMove(DuelFighter f, DuelAction a, int rune, float chain)
        {
            DuelMove m = Extra(f.Side, a);
            if (m == null) return Locked(f, 3);
            if (!ExtraReady(f.Side, a)) return false;
            m.Cd = m.Info.DuelCooldown * BossCooldown(f);
            float k = Rune(f, rune) * chain;
            Hunter h = f.Body;
            DuelFighter o = _f[1 - f.Side];
            SkillId id = m.Info.Id;
            f.LastMove = id;
            if (DuelMoves.IsTrap(id))
            {
                float dx = o.X - h.X, dy = o.Y - h.Y, d = Math.Max(1e-3f, (float)Math.Sqrt(dx * dx + dy * dy));
                float reach = Math.Min(Math.Max(0f, d - 0.35f), 1.7f);   // chặn ngay trước mặt đối thủ: nó phải bước qua
                float x = h.X + dx / d * reach, y = h.Y + dy / d * reach;
                Arena.Clamp(ref x, ref y, 0.4f);
                for (int i = _traps.Count - 1; i >= 0; i--)
                    if (_traps[i].Owner == f.Side && _traps[i].Skill == id) _traps.RemoveAt(i);   // mỗi loại 1 bẫy
                f.TrapPower[(int)id] = k;
                _traps.Add(new DuelTrap { Id = _nextId++, Owner = f.Side, Skill = id, X = x, Y = y, Radius = m.Def.Radius * 0.62f, Left = _cfg.TrapLife, Arm = _cfg.TrapArm });
                Emit(HuntEventKind.TrapSet, f.Side, -1, m.Def.Radius, false, x, y, (int)id);
                Gesture(f, o);
                return true;
            }
            switch (id)
            {
                case SkillId.Leaf:
                {
                    HuntDefenseDef g = SkillBook.LeafGuard();
                    h.Buff = g;
                    g.DamageTaken = _cfg.LeafTaken;
                    h.BuffLeft = _cfg.LeafSeconds * k;
                    h.Shield = _cfg.LeafShield * h.MaxHp;
                    h.AuraT = 0f;
                    f.UsedGuard = true;
                    Emit(HuntEventKind.Defend, f.Side, -1, 0f, false, h.X, h.Y, 0);
                    return true;
                }
                case SkillId.Mend:
                    Heal(f, _cfg.MendShare * h.MaxHp * k);
                    break;
                case SkillId.Oasis:
                    f.OasisX = h.X;
                    f.OasisY = h.Y;
                    f.OasisLeft = _cfg.OasisSeconds * k;
                    f.OasisT = 0.5f;
                    break;
                case SkillId.Might:
                    f.MightLeft = _cfg.MightSeconds * k;
                    break;
                case SkillId.Spirit:
                    f.SpiritLeft = _cfg.SpiritSeconds * k;
                    f.SpiritT = 0.35f;
                    break;
                default:
                    Cast(f, HandPlay.Scaled(m.Def, k), HuntEventKind.Skill);
                    return true;
            }
            Emit(HuntEventKind.ShapeHit, f.Side, -1, 1.6f, false, h.X, h.Y, (int)m.Info.Shape);
            Gesture(f, o);
            return true;
        }

        /// <summary>Dáng gọi chiêu ngắn (chiêu không có đoạn gồng).</summary>
        private void Gesture(DuelFighter f, DuelFighter o)
        {
            Hunter h = f.Body;
            HuntMath.Face(h, o.X - h.X, o.Y - h.Y);
            h.BiteT = -1f;
            h.LungeLeft = 0f;
            f.FootLeft = 0f;
            f.Casts++;
            f.CastLeft = Math.Max(f.CastLeft, 0.18f);
            SetAction(h, HunterAction.Cast);
        }

        private float MightMul(DuelFighter f) => f.MightLeft > 0f ? _cfg.MightPower : 1f;

        private void TickMoves(DuelFighter f, DuelFighter o, float dt)
        {
            foreach (DuelMove m in f.Extras)
                if (m.Cd > 0f) m.Cd -= dt;
            if (f.MightLeft > 0f) f.MightLeft -= dt;
            if (f.OasisLeft > 0f)
            {
                f.OasisLeft -= dt;
                if ((f.OasisT -= dt) <= 0f)
                {
                    f.OasisT += 0.5f;
                    if (HuntMath.Dist(f.X, f.Y, f.OasisX, f.OasisY) <= _cfg.OasisRadius + f.Size) Heal(f, _cfg.OasisShare * f.Body.MaxHp * 0.5f / _cfg.OasisSeconds);
                }
            }
            if (f.SpiritLeft > 0f)
            {
                f.SpiritLeft -= dt;
                if ((f.SpiritT -= dt) <= 0f && o.Alive && !o.Body.Invisible)
                {
                    f.SpiritT += _cfg.SpiritEvery;
                    DuelMove m = Extra(f.Side, DuelMoves.ActionOf(SkillId.Spirit));
                    if (m != null) AddStrike(f, m.Def, HuntZone.Circle(o.X, o.Y, m.Def.Radius), _cfg.SpiritTell, 0);   // có vùng báo như mọi đòn: vuốt là né được
                }
            }
        }

        private void UpdateTraps(float dt)
        {
            for (int i = 0; i < _traps.Count; i++)
            {
                DuelTrap t = _traps[i];
                DuelFighter f = _f[t.Owner], o = _f[1 - t.Owner];
                if ((t.Left -= dt) <= 0f)
                {
                    t.Alive = false;
                    Emit(HuntEventKind.TrapGone, t.Owner, -1, t.Radius, false, t.X, t.Y, (int)t.Skill);
                    continue;
                }
                if (t.Arm > 0f)
                {
                    t.Arm -= dt;
                    continue;
                }
                if (!o.Alive || HuntMath.Dist(o.X, o.Y, t.X, t.Y) > t.Radius + o.Size) continue;
                if (o.Body.Rolling || Airborne(o.Body)) continue;   // lướt / nhảy qua thì bẫy không sập
                t.Alive = false;
                DuelMove m = Extra(t.Owner, DuelMoves.ActionOf(t.Skill));
                if (m == null) continue;
                Emit(HuntEventKind.TrapGone, t.Owner, o.Side, m.Def.Radius, true, t.X, t.Y, (int)t.Skill);
                HuntSkillDef s = HandPlay.Scaled(m.Def, f.TrapPower[(int)t.Skill]);
                float dealt = Strike(f, o, s, s.Power, s.CritBonus, true, 1f, DuelHit.Zone);
                if (s.LifeSteal > 0f && dealt > 0f) Heal(f, dealt * s.LifeSteal);
                HitMinionsNear(f, t.X, t.Y, m.Def.Radius);
            }
            _traps.RemoveAll(t => !t.Alive);
        }
    }
}
