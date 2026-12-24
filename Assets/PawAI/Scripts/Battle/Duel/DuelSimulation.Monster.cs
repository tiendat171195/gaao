using System;
using System.Collections.Generic;
using PawAI.Core;

namespace PawAI.Battle
{
    /// <summary>
    /// Leo tháp (GDD G53): 1 bên là quái rừng đánh tay đôi với bé. Đúng bộ đòn Săn quái (<see cref="MonsterBook"/>): đi tới / giữ khoảng,
    /// lấy đà có vùng đỏ báo trước rồi cắn / đập đất / bắn / lao húc / nhảy đè / mưa đá; quái nhỏ bị đánh lúc mới lấy đà thì khựng,
    /// trùm + đầu đàn có thế đứng (đầy thì bị phá thế), trùm sang giai đoạn 2 (gầm, mở chiêu riêng) + nổi giận + gọi quái con (chạy tới nổ).
    /// Vùng đỏ là <see cref="DuelStrike"/> chỉ-báo (WarnOnly): View vẽ + bot né như chiêu của bé; đòn thật do quái tự ra đúng lúc.
    /// </summary>
    public sealed partial class DuelSimulation
    {
        private const float LeapTime = 0.42f;

        private readonly List<HuntMonster> _minions = new List<HuntMonster>();
        private readonly Dictionary<MonsterAttackDef, HuntSkillDef> _monsterSkills = new Dictionary<MonsterAttackDef, HuntSkillDef>();
        private int _nextMinion = 1000;

        /// <summary>Quái con của trùm đang trên bãi (View dựng hình theo Spawn / MinionGone).</summary>
        public IReadOnlyList<HuntMonster> Minions => _minions;

        /// <summary>Trận có quái (Leo tháp) không.</summary>
        public bool HasMonster => _f[0].IsMonster || _f[1].IsMonster;

        private DuelFighter CreateMonster(int side, DuelMonsterSpec spec)
        {
            MonsterDef def = MonsterBook.Get(spec.Kind);
            if (spec.Weak != BattleElement.None || spec.Resist != BattleElement.None) def = def.With(spec.Weak, spec.Resist);
            float hp = Math.Max(1f, spec.Stats.Hp * _cfg.HpScale);
            float size = def.Size * (spec.Elite ? _cfg.EliteSize : 1f);
            var kit = new BattleKit(BattleElement.None, 0);
            var f = new DuelFighter
            {
                Side = side,
                Kit = kit,
                Size = size,
                Body = new Hunter
                {
                    Hp = hp, MaxHp = hp, Atk = Math.Max(1f, spec.Stats.Atk), Def = Math.Max(0f, spec.Stats.Def), Spd = Math.Max(1f, spec.Stats.Spd), Crit = 0f,
                },
                Melee = HuntSpecies.Melee(kit),
                PounceDef = HuntSpecies.Pounce(kit),
                Corner = def.Boss || spec.Elite ? DuelCorner.Burst : DuelCorner.Slip,
            };
            f.Monster = new HuntMonster
            {
                Id = side, Kind = spec.Kind, Def = def, Hp = hp, MaxHp = hp, Atk = f.Body.Atk, DefStat = f.Body.Def, Size = size, Elite = spec.Elite,
                Phase = MonsterPhase.Approach, Cooldown = 0.9f, Entered = true, SummonLeft = def.SummonEvery * 0.6f,
                Strafe = (spec.Kind == MonsterKind.Bat ? -1f : 1f),
            };
            return f;
        }

        // ------------------------------------------------------------------ mỗi bước

        private void UpdateMonster(DuelFighter f, DuelFighter o, float dt)
        {
            HuntMonster m = f.Monster;
            Hunter b = f.Body;
            if (m.HasPoise)   // thế đứng tụt dần khi lâu không bị đánh
            {
                m.SinceHit += dt;
                if (m.StaggerLeft > 0f) m.StaggerLeft -= dt;
                else if (m.SinceHit >= _h.PoiseDecayAfter) m.Poise = Math.Max(0f, m.Poise - _h.PoiseDecay * dt);
            }
            if (f.StunGuard > 0f) f.StunGuard -= dt;
            if (f.HopCd > 0f) f.HopCd -= dt;
            if (f.JabCd > 0f) f.JabCd -= dt;
            if (f.ChaseCd > 0f) f.ChaseCd -= dt;
            if (m.StaggerLeft > 0f)   // bị phá thế: đứng khựng
            {
                m.Phase = MonsterPhase.Stunned;
                Mirror(f);
                return;
            }
            if (m.RoarLeft > 0f)   // trùm gầm sang giai đoạn 2: đứng yên, không ăn đòn
            {
                m.RoarLeft -= dt;
                b.InvulnLeft = Math.Max(b.InvulnLeft, m.RoarLeft);
                Mirror(f);
                return;
            }
            if (f.StunLeft > 0f)
            {
                f.StunLeft -= dt;
                if (m.Phase == MonsterPhase.Windup || m.Phase == MonsterPhase.Act) CancelAttack(f, 0.3f);
                m.Phase = MonsterPhase.Stunned;
                Mirror(f);
                return;
            }
            if (m.Phase == MonsterPhase.Stunned) m.Phase = MonsterPhase.Approach;
            if (m.SpecialCd > 0f) m.SpecialCd -= dt;
            float slow = f.SlowLeft > 0f ? _h.SlowFactor : 1f;
            float mdt = dt * slow;
            bool hugged = o.Alive && !o.Body.Invisible && Edge(f, o) <= 1f;
            m.Cooldown -= mdt * _cfg.MonsterPace * (hugged ? _cfg.MonsterHugPace : 1f);
            if (m.Def.Boss && m.Def.SummonEvery > 0f && o.Alive)
            {
                m.SummonLeft -= dt;
                if (m.SummonLeft <= 0f)
                {
                    m.SummonLeft = m.Def.SummonEvery * (m.Enraged ? 0.8f : 1f);
                    Summon(f);
                }
            }
            float dx = o.X - b.X, dy = o.Y - b.Y, dist = (float)Math.Sqrt(dx * dx + dy * dy);
            float edge = dist - (f.Size + o.Size);
            bool seen = o.Alive && !o.Body.Invisible;
            f.FarT = seen && edge > 1.6f ? f.FarT + mdt : Math.Max(0f, f.FarT - mdt * 2f);
            float windupScale = m.Enraged ? _h.EnrageWindup : 1f;
            switch (m.Phase)
            {
                case MonsterPhase.Approach:
                {
                    if (seen) HuntMath.Face(b, dx, dy);
                    if (f.HopLeft > 0f)   // đang nhảy lùi lấy đà
                    {
                        f.HopLeft -= mdt;
                        Walk(f, f.HopX, f.HopY, _cfg.HopSpeed, mdt);
                        break;
                    }
                    if (seen && m.Cooldown <= 0f && f.SlipLeft <= 0f && Hops(f, dx, dy, dist, edge)) break;
                    MonsterAttackDef a = null;
                    if (seen && WantsBurst(f))   // bị dồn góc: phá vây trước đã
                    {
                        a = BurstOf(f);
                        f.CornerT = 0f;
                        f.CornerCd = _cfg.CornerEvery;
                    }
                    else if (seen && m.Cooldown <= 0f && f.SlipLeft <= 0f) a = Choose(m, edge);
                    else if (seen && Jabs(f, edge)) a = JabOf(f);   // bị ôm sát giữa 2 đòn lớn: tát trả
                    if (a == null && seen && Chases(f, edge)) a = ChaseOf(f);   // bé chạy vòng mãi: chồm tới
                    if (a != null)
                    {
                        StartWindup(f, o, a, dx, dy, dist, slow);
                        break;
                    }
                    Steer(f, dx, dy, dist, edge, seen, mdt);
                    break;
                }
                case MonsterPhase.Windup:
                {
                    if (!seen)   // bé ẩn mình: quái mất dấu, bỏ đòn
                    {
                        CancelAttack(f, 0.4f);
                        break;
                    }
                    float wu = m.Attack.Windup * windupScale;
                    m.PhaseT += mdt;
                    m.WindupLeft01 = Math.Max(0f, 1f - m.PhaseT / wu);
                    float left = Math.Max(0f, wu - m.PhaseT) / slow;
                    foreach (DuelStrike w in f.Warns) w.Delay = left + f.WarnExtra + 2f * dt;   // hết lấy đà thì bước sau mới ra đòn; cuối bước này đồng hồ vùng đỏ còn trừ 1 nhịp
                    if (m.PhaseT < wu) break;
                    m.WindupLeft01 = -1f;
                    m.Phase = MonsterPhase.Act;
                    m.PhaseT = 0f;
                    m.HitThisAttack = false;
                    Emit(HuntEventKind.Attack, f.Side, o.Side, 0f, false, b.X, b.Y, (int)m.Attack.Move);
                    ActStart(f, o);
                    break;
                }
                case MonsterPhase.Act:
                    Act(f, o, mdt);
                    break;
                case MonsterPhase.Recover:
                    m.PhaseT += mdt * _cfg.MonsterPace;
                    if (m.PhaseT >= m.Attack.Recover)
                    {
                        m.Phase = MonsterPhase.Approach;
                        if (m.Attack == f.JabDef) m.Cooldown = Math.Max(m.Cooldown, 0.3f);   // cái tát không làm đòn lớn chậm lại
                        else   // chiêu riêng hồi lâu (SpecialCd) nhưng xong rồi vẫn đánh đòn thường: trước đây lấy luôn 7 giây của chiêu riêng → trùm đứng không
                            m.Cooldown = (m.Attack == m.Def.Special ? m.Def.Primary.Cooldown : m.Attack.Cooldown) * (m.Enraged ? _h.EnrageCooldown : 1f);
                        f.JabCd = Math.Max(f.JabCd, 0.45f);
                    }
                    break;
            }
            Mirror(f);
        }

        /// <summary>Đòn riêng của trùm (giai đoạn 2) khi tới lượt; không thì đòn chính nếu đúng tầm, đòn phụ nếu đòn chính không hợp.</summary>
        private static MonsterAttackDef Choose(HuntMonster m, float edge)
        {
            MonsterAttackDef sp = m.Def.Special;
            if (sp != null && m.BossPhase >= 1 && m.SpecialCd <= 0f && (sp.Move == MonsterMove.Rain || edge <= sp.Range))
            {
                m.SpecialCd = sp.Cooldown * (m.Enraged ? 0.75f : 1f);
                return sp;
            }
            if (Usable(m.Def.Primary, edge)) return m.Def.Primary;
            if (m.Def.Secondary != null && Usable(m.Def.Secondary, edge)) return m.Def.Secondary;
            return null;
        }

        private static bool Usable(MonsterAttackDef a, float edge)
        {
            switch (a.Move)
            {
                case MonsterMove.Melee: return edge <= a.Range + 0.05f;
                case MonsterMove.Smash: return edge <= a.Range + 0.1f;
                case MonsterMove.Ranged: return edge <= a.Range && edge >= 1f;
                case MonsterMove.Burst: return false;   // chỉ ra khi bị dồn góc (WantsBurst)
                default: return edge <= a.Range && edge >= 1.4f;   // lao húc / nhảy đè: cần có đà
            }
        }

        /// <summary>Lấy đà: chốt vùng đỏ (không đổi theo bé nữa) + vùng báo cho View / bot.</summary>
        private void StartWindup(DuelFighter f, DuelFighter o, MonsterAttackDef a, float dx, float dy, float dist, float slow)
        {
            HuntMonster m = f.Monster;
            Hunter b = f.Body;
            m.Attack = a;
            m.Phase = MonsterPhase.Windup;
            m.PhaseT = 0f;
            m.WindupLeft01 = 1f;
            m.ExtraZones.Clear();
            float ux = dist > 1e-4f ? dx / dist : b.FaceX, uy = dist > 1e-4f ? dy / dist : b.FaceY;
            float extra = 0f;
            switch (a.Move)
            {
                case MonsterMove.Melee:
                {
                    float zone = _h.MeleeZone * (m.Def.Boss ? 1.4f : m.Elite ? 1.2f : 1f);
                    float reach = f.Size + zone * 0.55f;
                    m.Telegraph = HuntZone.Circle(b.X + ux * reach, b.Y + uy * reach, zone);
                    break;
                }
                case MonsterMove.Smash:
                    m.Telegraph = HuntZone.Circle(b.X, b.Y, a.Radius * (m.Elite ? 1.15f : 1f));
                    break;
                case MonsterMove.Burst:
                    m.Telegraph = HuntZone.Circle(b.X, b.Y, a.Radius);
                    break;
                case MonsterMove.Ranged:
                    m.Telegraph = HuntZone.Line(b.X, b.Y, ux, uy, a.Range + 1f, a.LowShot ? 1.2f : _h.ShotWidth);
                    break;
                case MonsterMove.Leap:   // nhảy đè: vòng đỏ ngay chỗ bé đứng lúc này
                {
                    float lead = a == f.ChaseDef ? _cfg.ChaseLead * _h.MoveSpeed * o.Speed : 0f;   // chồm đuổi: đón đầu hướng bé đang chạy (đổi hướng / lướt là né được)
                    float lx = o.X + o.Body.MoveX * lead, ly = o.Y + o.Body.MoveY * lead;
                    Arena.Clamp(ref lx, ref ly, f.Size, false);
                    m.Telegraph = HuntZone.Circle(lx, ly, a.Radius);
                    extra = LeapTime;
                    break;
                }
                case MonsterMove.Rain:   // mưa đá / bào tử: 1 vòng ngay chỗ bé + mấy vòng rải quanh
                {
                    m.Telegraph = HuntZone.Circle(o.X, o.Y, a.Radius);
                    for (int i = 1; i < Math.Max(1, a.Zones); i++)
                    {
                        float ang = (float)(_rng.NextDouble() * Math.PI * 2.0), r = a.Radius * 1.2f + (float)_rng.NextDouble() * Math.Max(0.1f, a.Spread - a.Radius);
                        float zx = o.X + (float)Math.Cos(ang) * r, zy = o.Y + (float)Math.Sin(ang) * r;
                        Arena.Clamp(ref zx, ref zy, 0.2f, false);
                        m.ExtraZones.Add(HuntZone.Circle(zx, zy, a.Radius));
                    }
                    break;
                }
                default:   // lao húc: dừng ở mép bãi
                {
                    float len = Math.Max(0.5f, Math.Min(a.Range + 1.5f, Arena.Chord(b.X, b.Y, ux, uy, f.Size * 0.8f, false)));
                    m.Telegraph = HuntZone.Line(b.X, b.Y, ux, uy, len, (f.Size + o.Size) * 1.8f);
                    extra = len / Math.Max(1f, a.ChargeSpeed * (m.Enraged ? _h.EnrageSpeed : 1f));
                    break;
                }
            }
            m.HasTelegraph = true;
            HuntMath.Face(b, ux, uy);
            ClearWarns(f);
            f.WarnExtra = extra;
            float delay = a.Windup * (m.Enraged ? _h.EnrageWindup : 1f) / slow + extra + 2f * _cfg.TickSeconds;
            Warn(f, m.Telegraph, delay);
            foreach (HuntZone z in m.ExtraZones) Warn(f, z, delay);
            Emit(HuntEventKind.Telegraph, f.Side, o.Side, 0f, false, b.X, b.Y, (int)a.Move);
        }

        private void Warn(DuelFighter f, HuntZone z, float delay)
        {
            var s = new DuelStrike { Id = _nextId++, Owner = f.Side, Kind = DuelStrikeKind.Monster, WarnOnly = true, Zone = z, Delay = delay, Total = delay };
            _strikes.Add(s);
            f.Warns.Add(s);
        }

        private static void ClearWarns(DuelFighter f, bool cancelled = false)
        {
            foreach (DuelStrike s in f.Warns)
            {
                if (cancelled && !s.Done) s.Cancelled = true;
                s.Done = true;
            }
            f.Warns.Clear();
            f.WarnExtra = 0f;
        }

        /// <summary>Cắt ngang đòn đang lấy đà / đang ra (khựng, choáng, phá thế, gầm): vùng đỏ tắt, nghỉ `cooldown` giây.</summary>
        private void CancelAttack(DuelFighter f, float cooldown)
        {
            HuntMonster m = f.Monster;
            if (m == null) return;
            if (m.Phase == MonsterPhase.Windup || m.Phase == MonsterPhase.Act) m.Phase = MonsterPhase.Approach;
            m.Cooldown = Math.Max(m.Cooldown, cooldown);
            m.HasTelegraph = false;
            m.ExtraZones.Clear();
            m.WindupLeft01 = -1f;
            m.ChargeLeft = 0f;
            m.ShotsLeft = 0;
            ClearWarns(f, true);
        }

        private void ActStart(DuelFighter f, DuelFighter o)
        {
            f.Braced = false;
            HuntMonster m = f.Monster;
            MonsterAttackDef a = m.Attack;
            Hunter b = f.Body;
            switch (a.Move)
            {
                case MonsterMove.Melee:
                case MonsterMove.Smash:   // trúng nếu bé còn trong vùng đỏ lúc này
                {
                    m.HasTelegraph = false;
                    if (a.Move == MonsterMove.Smash) Emit(HuntEventKind.Slam, f.Side, -1, m.Telegraph.Radius, false, m.Telegraph.X, m.Telegraph.Y, (int)a.Move);
                    ZoneHit(f, o, m.Telegraph, a, a.Move == MonsterMove.Melee ? DuelHit.Melee : DuelHit.Zone);
                    ToRecover(f);
                    break;
                }
                case MonsterMove.Burst:   // phá vây: nổ sóng đẩy bé ra
                    m.HasTelegraph = false;
                    Explode(f, o, m.Telegraph, a);
                    ToRecover(f);
                    break;
                case MonsterMove.Leap:
                    m.LeapFromX = b.X;
                    m.LeapFromY = b.Y;
                    m.LeapT = 0f;
                    break;
                case MonsterMove.Rain:   // mọi vòng rơi cùng lúc: trúng bé 1 lần nếu bé đứng trong vòng nào
                {
                    m.HasTelegraph = false;
                    bool hit = o.Alive && m.Telegraph.Touches(o.X, o.Y, o.Size * 0.6f), slip = Escaped(o, m.Telegraph, m.Telegraph.Distance(o.X, o.Y));
                    Emit(HuntEventKind.Slam, f.Side, -1, m.Telegraph.Radius, false, m.Telegraph.X, m.Telegraph.Y, (int)a.Move);
                    foreach (HuntZone z in m.ExtraZones)
                    {
                        hit |= o.Alive && z.Touches(o.X, o.Y, o.Size * 0.6f);
                        slip |= Escaped(o, z, z.Distance(o.X, o.Y));
                        Emit(HuntEventKind.Slam, f.Side, -1, z.Radius, false, z.X, z.Y, (int)a.Move);
                    }
                    m.ExtraZones.Clear();
                    if (hit) Strike(f, o, SkillOf(a), a.Power, 0f, false, 1f, DuelHit.Zone);
                    else if (slip) Dodged(o, f);
                    ToRecover(f);
                    break;
                }
                case MonsterMove.Ranged:
                    m.ShotsLeft = Math.Max(1, a.Shots);
                    m.ShotT = 0f;
                    break;
                default:
                    m.ChargeLeft = m.Telegraph.Length;
                    Emit(HuntEventKind.Charge, f.Side, o.Side, 0f, false, b.X, b.Y, 0);
                    break;
            }
        }

        private void ZoneHit(DuelFighter f, DuelFighter o, HuntZone z, MonsterAttackDef a, DuelHit kind)
        {
            if (!o.Alive) return;
            if (z.Touches(o.X, o.Y, o.Size * 0.6f)) Strike(f, o, SkillOf(a), a.Power, 0f, false, 1f, kind);
            else if (Escaped(o, z, z.Distance(o.X, o.Y))) Dodged(o, f);
        }

        private void ToRecover(DuelFighter f)
        {
            HuntMonster m = f.Monster;
            m.HasTelegraph = false;
            m.Phase = MonsterPhase.Recover;
            m.PhaseT = 0f;
            ClearWarns(f);
        }

        private void Act(DuelFighter f, DuelFighter o, float dt)
        {
            HuntMonster m = f.Monster;
            MonsterAttackDef a = m.Attack;
            Hunter b = f.Body;
            switch (a.Move)
            {
                case MonsterMove.Ranged:   // bắn dọc vệt đỏ (trùm bắn tỏa vài viên)
                    m.ShotT -= dt;
                    if (m.ShotT <= 0f && m.ShotsLeft > 0)
                    {
                        int k = Math.Max(1, a.Shots) - m.ShotsLeft;
                        m.ShotsLeft--;
                        m.ShotT = a.ShotGap;
                        float off = a.Shots > 1 ? (k - (a.Shots - 1) * 0.5f) * 0.22f : 0f;
                        float c = (float)Math.Cos(off), sn = (float)Math.Sin(off);
                        float vx = m.Telegraph.DirX * c - m.Telegraph.DirY * sn, vy = m.Telegraph.DirX * sn + m.Telegraph.DirY * c;
                        var p = new DuelShot
                        {
                            Id = _nextId++, Owner = f.Side, Look = HuntLook.Bolt, Skill = SkillOf(a),
                            X = b.X + vx * f.Size, Y = b.Y + vy * f.Size, VX = vx * a.ShotSpeed, VY = vy * a.ShotSpeed,
                            Radius = a.LowShot ? 0.55f : _h.ShotRadius, Power = a.Power, RangeLeft = a.Range + 2f,
                        };
                        _shots.Add(p);
                        Emit(HuntEventKind.Shot, f.Side, -1, 0f, false, p.X, p.Y, p.Id);
                    }
                    if (m.ShotsLeft <= 0) ToRecover(f);
                    break;
                case MonsterMove.Leap:   // nhảy vọt tới vòng đỏ rồi đè xuống
                {
                    m.LeapT += dt;
                    float k = Math.Min(1f, m.LeapT / LeapTime);
                    b.X = m.LeapFromX + (m.Telegraph.X - m.LeapFromX) * k;
                    b.Y = m.LeapFromY + (m.Telegraph.Y - m.LeapFromY) * k;
                    if (k < 1f) break;
                    Emit(HuntEventKind.Slam, f.Side, -1, m.Telegraph.Radius, false, b.X, b.Y, (int)a.Move);
                    ZoneHit(f, o, m.Telegraph, a, DuelHit.Zone);
                    ToRecover(f);   // đáp xuống: khựng 1 lúc (hở để vồ)
                    break;
                }
                case MonsterMove.Charge:   // lao dọc vệt đỏ, trúng bé 1 lần
                {
                    float step = Math.Min(m.ChargeLeft, a.ChargeSpeed * (m.Enraged ? _h.EnrageSpeed : 1f) * dt);
                    b.X += m.Telegraph.DirX * step;
                    b.Y += m.Telegraph.DirY * step;
                    m.ChargeLeft -= step;
                    if (!m.HitThisAttack && o.Alive && HuntMath.Dist(b.X, b.Y, o.X, o.Y) <= f.Size + o.Size * 0.8f && (!o.Body.Invulnerable || o.Body.Rolling))
                    {
                        m.HitThisAttack = true;
                        Strike(f, o, SkillOf(a), a.Power, 0f, false, 1f, DuelHit.Melee);
                    }
                    bool outside = !Arena.Inside(b.X, b.Y, f.Size) || HitsPillar(b.X, b.Y, f.Size * 0.8f);
                    if (m.ChargeLeft <= 1e-3f || outside)
                    {
                        Arena.Clamp(ref b.X, ref b.Y, f.Size, false);
                        if (!m.HitThisAttack && Escaped(o, m.Telegraph, m.Telegraph.Distance(o.X, o.Y))) Dodged(o, f);
                        ToRecover(f);   // lao xong: choáng (dễ đánh)
                        if (outside) m.PhaseT = -0.5f;   // húc vào mép / cột pha lê: choáng lâu hơn
                    }
                    break;
                }
                default:
                    ToRecover(f);
                    break;
            }
        }

        /// <summary>Đi tới bé (cắn / đập đất / lao húc) hoặc giữ khoảng cách để bắn; dơi lượn zíc zắc; bé ẩn mình thì lang thang.</summary>
        private void Steer(DuelFighter f, float dx, float dy, float dist, float edge, bool seen, float dt)
        {
            HuntMonster m = f.Monster;
            float speed = m.Def.Speed * f.Speed * (m.Enraged ? _h.EnrageSpeed : 1f) * HazardSpeed(f);
            if (!seen)
            {
                Walk(f, -dy * m.Strafe, dx * m.Strafe, speed * 0.4f, dt);
                return;
            }
            if (Slipping(f, _f[1 - f.Side], dt, out float sx, out float sy))   // quái nhỏ bị dồn sát viền: lách men viền ra chỗ trống
            {
                Walk(f, sx, sy, Math.Max(_cfg.SlipSpeed, speed * 1.5f), dt);
                return;
            }
            float ux = dist > 1e-4f ? dx / dist : 0f, uy = dist > 1e-4f ? dy / dist : 0f;
            if (m.Def.KeepDistance > 0f)   // quái bắn: giữ khoảng cách, đi ngang cho khó đoán
            {
                float want = m.Def.KeepDistance;
                if (dist > want + 0.4f)
                {
                    Walk(f, ux, uy, speed, dt);
                    return;
                }
                bool wall = WallLeft(f, (float)Math.Sqrt(f.X * f.X + f.Y * f.Y)) < 0.35f && f.X * ux + f.Y * uy < 0f;   // sau lưng là viền
                if (edge < 0.9f && m.Def.Secondary != null && (wall || m.Cooldown < 0.5f))   // bị áp sát: quay lại đánh gần, không quay lưng chạy
                {
                    // vuốt của bé (0,55 m) dài hơn miệng nấm (0,4 m): nhích vào, không đứng im chịu cào ngoài tầm cắn của mình
                    if (edge > m.Def.Secondary.Range) Walk(f, ux, uy, Math.Max(1.6f, speed), dt);
                    return;
                }
                if (dist < want - 0.6f && !wall) Walk(f, -ux, -uy, speed, dt);
                else Walk(f, -uy * m.Strafe, ux * m.Strafe, speed * (wall ? 1f : 0.4f), dt);
                return;
            }
            MonsterAttackDef p = m.Def.Primary;
            float stop = p.Move == MonsterMove.Charge ? p.Range * 0.85f : p.Move == MonsterMove.Smash ? p.Range * 0.7f : p.Range * 0.6f;
            if (edge <= stop && !(p.Move == MonsterMove.Charge && edge < 1.4f)) return;   // đủ gần: đứng chờ ra đòn
            if (m.Flying)
            {
                float w = (float)Math.Sin(Time * 5f + f.Side) * 0.7f;
                Walk(f, ux - uy * w, uy + ux * w, speed, dt);
                return;
            }
            Walk(f, ux, uy, speed, dt);
        }

        private void Walk(DuelFighter f, float dx, float dy, float speed, float dt)
        {
            float d = (float)Math.Sqrt(dx * dx + dy * dy);
            if (d < 1e-5f) return;
            Hunter b = f.Body;
            b.X += dx / d * speed * dt;
            b.Y += dy / d * speed * dt;
            Arena.Clamp(ref b.X, ref b.Y, f.Size, false);
            if (!f.Monster.Flying) PushOutOfPillars(f);
        }

        private HuntSkillDef SkillOf(MonsterAttackDef a)
        {
            if (_monsterSkills.TryGetValue(a, out HuntSkillDef s)) return s;
            s = new HuntSkillDef
            {
                Name = "", Look = a.Move == MonsterMove.Ranged ? HuntLook.Bolt : a.Move == MonsterMove.Melee ? HuntLook.Bite : HuntLook.Shockwave,
                Power = a.Power, Element = BattleElement.None,
            };
            _monsterSkills[a] = s;
            return s;
        }

        /// <summary>Trạng thái thân cho bot / View đọc chung với bé: lấy đà = đang tung chiêu, ra đòn = bận, khựng = trúng đòn.</summary>
        private static void Mirror(DuelFighter f)
        {
            Hunter b = f.Body;
            if (b.Action == HunterAction.Dead) return;
            switch (f.Monster.Phase)
            {
                case MonsterPhase.Windup: SetAction(b, HunterAction.Cast); break;
                case MonsterPhase.Act: SetAction(b, HunterAction.Bite); break;
                case MonsterPhase.Stunned: SetAction(b, HunterAction.Hurt); break;
                default: SetAction(b, HunterAction.Idle); break;
            }
        }

        private static bool MonsterAirborne(DuelFighter f) =>
            f.IsMonster && f.Monster.Phase == MonsterPhase.Act && f.Monster.Attack != null &&
            (f.Monster.Attack.Move == MonsterMove.Leap || f.Monster.Attack.Move == MonsterMove.Charge);

        /// <summary>Chép vị trí / máu / hướng từ thân sang trạng thái quái (View đọc HuntMonster như Săn quái).</summary>
        private void SyncMonsters()
        {
            foreach (DuelFighter f in _f)
            {
                if (f == null || !f.IsMonster) continue;
                HuntMonster m = f.Monster;
                Hunter b = f.Body;
                m.X = b.X;
                m.Y = b.Y;
                m.Hp = b.Hp;
                m.MaxHp = b.MaxHp;
                m.FaceX = b.FaceX;
                m.FaceY = b.FaceY;
                m.SlowLeft = f.SlowLeft;
                m.DotKind = f.Dot;
                if (!f.Alive && m.Phase != MonsterPhase.Dying && m.Phase != MonsterPhase.Gone)
                {
                    m.Phase = MonsterPhase.Dying;
                    m.PhaseT = 0f;
                    CancelAttack(f, 0f);
                    m.Phase = MonsterPhase.Dying;
                }
            }
        }

        // ------------------------------------------------------------------ quái bị đánh

        /// <summary>Sau khi quái mất máu: quái nhỏ bị cắt đòn, thế đứng (phá thế), trùm sang giai đoạn 2, nổi giận.</summary>
        private void MonsterHurt(DuelFighter f, DuelFighter o, float power, float share, bool pounce, bool melee, bool counter, int match)
        {
            HuntMonster m = o.Monster;
            m.SinceHit = 0f;
            if (m.Phase == MonsterPhase.Windup && m.Def.Interruptible && !m.Elite && o.StunGuard <= 0f &&
                ((melee && !o.Braced && m.WindupLeft01 > _h.InterruptBefore) || power * share >= 1.8f || pounce || counter))
            {
                // bị cào cắt 1 lần thì lần lấy đà sau gồng lên: cào thường không cắt nữa (đứng yên tự cào không khóa chết quái)
                o.Braced = melee && !pounce && !counter && power * share < 1.8f;
                CancelAttack(o, _h.InterruptCooldown);
                o.StunGuard = _cfg.MonsterGrit;
                Emit(HuntEventKind.Interrupted, o.Side, f.Side, 0f, false, o.X, o.Y, 0);
            }
            if (m.HasPoise && m.StaggerLeft <= 0f && m.RoarLeft <= 0f)
            {
                m.Poise += power * share * _h.PoisePerPower * (match > 0 ? 1.5f : 1f) * (counter ? 2f : 1f) * (pounce ? 2f : 1f);
                if (m.Poise >= _h.PoiseMax * _cfg.MonsterPoise)
                {
                    m.Poise = 0f;
                    CancelAttack(o, 0f);
                    m.StaggerLeft = _cfg.MonsterStagger;
                    m.Phase = MonsterPhase.Stunned;
                    AddRage(f, _h.RageOnComboMilestone);
                    Emit(HuntEventKind.Staggered, o.Side, f.Side, 0f, false, o.X, o.Y, 0);
                }
            }
            if (m.Def.Boss && m.BossPhase == 0 && m.Def.Special != null && o.Hp01 <= _h.PhaseTwoBelow)   // trùm sang giai đoạn 2
            {
                m.BossPhase = 1;
                m.RoarLeft = _h.BossRoarSeconds;
                m.SpecialCd = _h.BossRoarSeconds + 0.6f;
                if (m.StaggerLeft <= 0f) CancelAttack(o, _h.BossRoarSeconds);
                o.Body.InvulnLeft = Math.Max(o.Body.InvulnLeft, m.RoarLeft);
                if (m.Def.SummonEvery > 0f) m.SummonLeft = Math.Min(m.SummonLeft, _h.BossRoarSeconds);
                Emit(HuntEventKind.BossPhase, o.Side, -1, 0f, false, o.X, o.Y, 1);
            }
            if ((m.Def.Boss || m.Elite) && !m.Enraged && o.Hp01 <= _h.EnrageBelow)
            {
                m.Enraged = true;
                Emit(HuntEventKind.Enrage, o.Side, -1, 0f, false, o.X, o.Y, 0);
            }
        }

        // ------------------------------------------------------------------ quái con của trùm

        private void Summon(DuelFighter boss)
        {
            int n = Math.Min(boss.Monster.Def.SummonCount, Math.Max(0, _cfg.MinionCap - _minions.Count));
            if (n <= 0) return;
            Hunter b = boss.Body;
            MonsterDef def = MonsterBook.Get(boss.Monster.Def.Summon);
            for (int i = 0; i < n; i++)
            {
                float a = (float)(_rng.NextDouble() * Math.PI * 2.0);
                float x = b.X + (float)Math.Cos(a) * (boss.Size + def.Size + 0.3f), y = b.Y + (float)Math.Sin(a) * (boss.Size + def.Size + 0.3f);
                Arena.Clamp(ref x, ref y, def.Size, false);
                var m = new HuntMonster
                {
                    Id = _nextMinion++, Kind = def.Kind, Def = def, X = x, Y = y, Hp = 1f, MaxHp = 1f, Atk = b.Atk, Size = def.Size,
                    Phase = MonsterPhase.Approach, Entered = true, Owner = boss.Side, SummonLeft = _cfg.MinionLife,
                    Strafe = _rng.NextDouble() < 0.5 ? 1f : -1f,
                };
                _minions.Add(m);
                Emit(HuntEventKind.Spawn, boss.Side, -1, 0f, false, x, y, m.Id);
            }
            Emit(HuntEventKind.Summon, boss.Side, -1, 0f, false, b.X, b.Y, n);
        }

        /// <summary>Quái con chạy tới sát bé, lấy đà (vòng đỏ nhỏ) rồi nổ. Bị đòn của bé chạm vào là tan; trùm chết thì tan hết.</summary>
        private void UpdateMinions(float dt)
        {
            for (int i = _minions.Count - 1; i >= 0; i--)
            {
                HuntMonster m = _minions[i];
                DuelFighter boss = _f[m.Owner], o = _f[1 - m.Owner];
                if (!boss.Alive || !o.Alive)
                {
                    RemoveMinion(i);
                    continue;
                }
                m.SummonLeft -= dt;
                if (m.SummonLeft <= 0f && m.Phase != MonsterPhase.Windup)
                {
                    RemoveMinion(i);
                    continue;
                }
                float dx = o.X - m.X, dy = o.Y - m.Y, d = (float)Math.Sqrt(dx * dx + dy * dy);
                if (m.Phase == MonsterPhase.Windup)
                {
                    m.PhaseT += dt;
                    m.WindupLeft01 = Math.Max(0f, 1f - m.PhaseT / _cfg.MinionWindup);
                    if (m.PhaseT < _cfg.MinionWindup) continue;
                    Emit(HuntEventKind.Slam, boss.Side, -1, m.Telegraph.Radius, false, m.X, m.Y, (int)MonsterMove.Smash);
                    if (m.Telegraph.Touches(o.X, o.Y, o.Size * 0.6f))
                        Strike(boss, o, MinionSkill, _cfg.MinionPower, 0f, false, 0.5f, DuelHit.Zone);
                    else if (Escaped(o, m.Telegraph, m.Telegraph.Distance(o.X, o.Y))) Dodged(o, boss);
                    RemoveMinion(i);
                    continue;
                }
                if (d > 1e-4f)
                {
                    m.FaceX = dx / d;
                    m.FaceY = dy / d;
                }
                if (d - (m.Size + o.Size) <= 0.35f && !o.Body.Invisible)
                {
                    m.Phase = MonsterPhase.Windup;
                    m.PhaseT = 0f;
                    m.WindupLeft01 = 1f;
                    m.Telegraph = HuntZone.Circle(m.X, m.Y, _cfg.MinionRadius);
                    m.HasTelegraph = true;
                    _strikes.Add(new DuelStrike
                    {
                        Id = _nextId++, Owner = boss.Side, Kind = DuelStrikeKind.Monster, WarnOnly = true, Zone = m.Telegraph, Delay = _cfg.MinionWindup, Total = _cfg.MinionWindup,
                    });
                    Emit(HuntEventKind.Telegraph, boss.Side, o.Side, 0f, false, m.X, m.Y, (int)MonsterMove.Smash);
                    continue;
                }
                float speed = m.Def.Speed * 1.15f * HazardSpeedAt(m.X, m.Y);
                float wob = m.Flying ? (float)Math.Sin(Time * 5f + m.Id) * 0.6f : 0f;
                float ux = d > 1e-4f ? dx / d : 0f, uy = d > 1e-4f ? dy / d : 0f;
                float mx = ux - uy * wob, my = uy + ux * wob, mm = (float)Math.Sqrt(mx * mx + my * my);
                if (mm > 1e-4f)
                {
                    m.X += mx / mm * speed * dt;
                    m.Y += my / mm * speed * dt;
                }
                Arena.Clamp(ref m.X, ref m.Y, m.Size, false);
            }
        }

        private HuntSkillDef _minionSkill;
        private HuntSkillDef MinionSkill => _minionSkill ?? (_minionSkill = new HuntSkillDef { Name = "", Look = HuntLook.Shockwave, Power = _cfg.MinionPower });

        private void RemoveMinion(int i)
        {
            HuntMonster m = _minions[i];
            m.Phase = MonsterPhase.Dying;
            _minions.RemoveAt(i);
            Emit(HuntEventKind.MinionGone, m.Owner, -1, 0f, false, m.X, m.Y, m.Id);
        }

        private void ClearMinions()
        {
            for (int i = _minions.Count - 1; i >= 0; i--) RemoveMinion(i);
        }

        /// <summary>Chiêu (vùng) của bé chạm quái con nào thì quái con đó tan.</summary>
        private void HitMinions(DuelFighter f, HuntZone z)
        {
            if (f.IsMonster || _minions.Count == 0) return;
            for (int i = _minions.Count - 1; i >= 0; i--)
                if (_minions[i].Owner != f.Side && z.Touches(_minions[i].X, _minions[i].Y, _minions[i].Size)) KillMinion(f, i);
        }

        private void HitMinionsNear(DuelFighter f, float x, float y, float r)
        {
            if (f.IsMonster || _minions.Count == 0) return;
            for (int i = _minions.Count - 1; i >= 0; i--)
            {
                HuntMonster m = _minions[i];
                if (m.Owner != f.Side && HuntMath.Dist(m.X, m.Y, x, y) <= r + m.Size) KillMinion(f, i);
            }
        }

        private bool ShotHitsMinion(DuelFighter f, DuelShot p)
        {
            for (int i = _minions.Count - 1; i >= 0; i--)
            {
                HuntMonster m = _minions[i];
                if (m.Owner == f.Side || HuntMath.Dist(m.X, m.Y, p.X, p.Y) > p.Radius + m.Size) continue;
                KillMinion(f, i);
                return true;
            }
            return false;
        }

        private void KillMinion(DuelFighter f, int i)
        {
            HuntMonster m = _minions[i];
            Emit(HuntEventKind.Hit, f.Side, -1, 1f, false, m.X, m.Y, (int)HuntLook.Bite);
            AddRage(f, _h.RageOnKill * 0.5f);
            RemoveMinion(i);
        }
    }
}
