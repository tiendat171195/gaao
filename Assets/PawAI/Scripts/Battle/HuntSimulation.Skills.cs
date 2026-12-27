using System;
using System.Collections.Generic;

namespace PawAI.Battle
{
    /// <summary>
    /// G96: 20 chiêu vẽ khi săn quái (<see cref="SkillBook"/>). Vẽ hình của chiêu đã học thì ra đòn; hình chưa học vẫn vẽ để phá ấn được
    /// (màn dạy chiêu mới là vậy). Khiên và hồi máu giờ là do người chơi vẽ, không tự bật nữa.
    /// </summary>
    public sealed partial class HuntSimulation
    {
        /// <summary>Bộ chiêu bé dùng được trong lần săn này (bit theo <see cref="SkillId"/>).</summary>
        public int Skills { get; private set; }

        /// <summary>Các hình (bit) của bộ chiêu đó: đọc nét tay chỉ so với chúng + hình đang chờ trên đầu quái.</summary>
        public int KnownShapes { get; private set; }

        /// <summary>Đã học chiêu của hình này.</summary>
        public bool Knows(Shape s) => s != Shape.None && (KnownShapes & HuntGlyph.Bit(s)) != 0;

        /// <summary>Đã tung chiêu mấy lần (không tính nét chỉ phá ấn), theo SkillId.</summary>
        public int[] CastCount { get; } = new int[SkillBook.Count + 1];

        private void LearnSkills()
        {
            Skills = SkillBook.Allowed(Kit.Moves != 0 ? Kit.Moves : SkillBook.Everything, Kit) | SkillBook.Bit(SkillId.Slam);
            KnownShapes = SkillBook.Shapes(Skills);
        }

        // ------------------------------------------------------------------ bẫy, suối, mèo thần

        /// <summary>1 bẫy đang chờ quái giẫm vào.</summary>
        public sealed class Trap
        {
            public int Id;
            public SkillId Skill;
            public float X, Y, Radius, Left, Arm;
            public bool Alive = true;
        }

        /// <summary>Vòng suối hồi máu / mèo thần đang chạy quanh (null = không có).</summary>
        public sealed class Helper
        {
            public float X, Y, Radius, Left;
            internal float Tick;
        }

        private readonly List<Trap> _traps = new List<Trap>();
        public IReadOnlyList<Trap> Traps => _traps;
        public Helper Oasis { get; private set; }
        public Helper Spirit { get; private set; }

        /// <summary>Bốn Lá: đòn đang mạnh hơn còn bao giây. Ngưng Đọng: cả bãi đứng im còn bao giây.</summary>
        public float MightLeft { get; private set; }
        public float FreezeLeft { get; private set; }

        private float MightMul => MightLeft > 0f ? _path.MightPower : 1f;

        /// <summary>Quái chạy nhanh bao nhiêu phần lúc Ngưng Đọng (trùm chỉ chậm lại).</summary>
        private float FreezeScale(HuntMonster m) => FreezeLeft <= 0f || !m.IsAlive ? 1f : m.HasPoise ? _path.FreezeBoss : 0f;

        /// <summary>Đòn mang hệ của bé, sức `power` (đã tính nhịp vẽ).</summary>
        private HuntSkillDef Infused(HuntLook look, HuntSkillForm form, float power, float radius) =>
            SkillBook.Infuse(new HuntSkillDef { Look = look, Form = form, Power = power * FlowMul, Radius = radius }, Kit.Element);

        /// <summary>Đòn không hệ: cào / nổ thường.</summary>
        private HuntSkillDef Plain(HuntLook look, HuntSkillForm form, float power, float radius) =>
            new HuntSkillDef { Look = look, Form = form, Power = power * Melee.PowerMul * FlowMul, Radius = radius, Element = Melee.Element };

        /// <summary>Vẽ xong hình của 1 chiêu đã học, sẵn sàng: ra đòn ở giữa nét. (V, ∧ ra ở mũi nhọn, vòng tròn gom: xử riêng ở chỗ chạy theo nét.)</summary>
        private void SkillStrike(HuntRoute r)
        {
            SkillInfo k = SkillBook.OfShape(r.Shape);
            if (k != null) SkillStrike(k, r.Loop ? new PathPoint(r.CenterX, r.CenterY) : r.Middle, r.Tip);
        }

        /// <summary>Ra chiêu ngay tại (x, y), không qua nét vẽ (test, cảnh mẫu). false = chưa học / đang hồi / chưa đầy Nộ.</summary>
        public bool Use(SkillId id, float x, float y)
        {
            SkillInfo k = SkillBook.Get(id);
            if (k == null || k.Id == SkillId.Gather || Outcome != HuntOutcome.None || Hunter.Action == HunterAction.Dead || !ShapeReady(k.Shape)) return false;
            _shapeCd[(int)k.Shape] = _path.CooldownOf(k.Shape);
            SkillStrike(k, new PathPoint(x, y), new PathPoint(x, y));
            return true;
        }

        private void SkillStrike(SkillInfo k, PathPoint c, PathPoint tip)
        {
            CastCount[(int)k.Id]++;
            Hunter h = Hunter;
            switch (k.Id)
            {
                case SkillId.Slam:
                    Blast(tip, Shape.V, _path.SlamRadius, _path.SlamPower, _path.SlamStun);
                    return;
                case SkillId.Toss:
                    Blast(tip, Shape.Caret, _path.TossRadius, _path.TossPower, _path.TossStun);
                    return;
                case SkillId.Bolt:
                    Lightning();
                    return;
                case SkillId.Twister:
                    if (_twisters.Count >= 2) _twisters.RemoveAt(0);
                    _twisters.Add(new Twister { X = c.X, Y = c.Y, Left = _path.TwisterSeconds, Radius = _path.TwisterRadius });
                    break;
                case SkillId.Leaf:
                    Raise(SkillBook.LeafGuard());
                    break;
                case SkillId.Guard:
                    if (DefenseDef != null) Raise(DefenseDef);
                    break;
                case SkillId.Mend:
                    Heal(_path.MendShare * h.MaxHp);
                    SetAction(HunterAction.Cast);
                    break;
                case SkillId.Flurry:
                {
                    HuntSkillDef s = Plain(HuntLook.Swipe, HuntSkillForm.AtTargets, _path.FlurryPower, _path.FlurryRadius);
                    for (int i = 0; i < _path.FlurryHits; i++) AddStrike(s, HuntZone.Circle(c.X, c.Y, s.Radius), 0.05f + i * 0.13f, i);
                    SetAction(HunterAction.Cast);
                    break;
                }
                case SkillId.Roar:
                {
                    HuntSkillDef s = Plain(HuntLook.Shockwave, HuntSkillForm.AroundSelf, _path.RoarPower, _path.RoarRadius);
                    s.Knockback = _path.RoarPush;
                    s.StunSeconds = _path.RoarStun;
                    AddStrike(s, HuntZone.Circle(h.X, h.Y, s.Radius), 0.12f, 0);
                    SetAction(HunterAction.Cast);
                    break;
                }
                case SkillId.Thorns:   // 3 góc tam giác, mỗi góc 1 bẫy
                    for (int i = 0; i < 3; i++)
                    {
                        double a = Math.PI * 0.5 + i * Math.PI * 2.0 / 3.0;
                        PlaceTrap(SkillId.Thorns, c.X + (float)Math.Cos(a) * _path.ThornsSpread, c.Y + (float)Math.Sin(a) * _path.ThornsSpread, _path.ThornsRadius);
                    }
                    break;
                case SkillId.Net:
                    PlaceTrap(SkillId.Net, c.X, c.Y, _path.NetRadius);
                    break;
                case SkillId.Mine:
                    PlaceTrap(SkillId.Mine, c.X, c.Y, _path.MineRadius);
                    break;
                case SkillId.Element:
                    if (SkillDef != null) Cast(Boosted(SkillDef), HuntEventKind.Skill, c.X, c.Y);
                    return;
                case SkillId.Ultimate:
                    h.Rage = 0f;
                    if (UltimateDef != null) Cast(Boosted(UltimateDef), HuntEventKind.Ultimate, c.X, c.Y);
                    return;
                case SkillId.Oasis:
                    Oasis = new Helper { X = c.X, Y = c.Y, Radius = _path.OasisRadius, Left = _path.OasisSeconds };
                    break;
                case SkillId.Rain:
                {
                    HuntSkillDef s = Infused(SkillBook.FallLook(Kit.Element), HuntSkillForm.AtTargets, _path.RainPower, _path.RainRadius);
                    List<HuntMonster> prey = NearestList(c.X, c.Y, _path.RainCount);
                    for (int i = 0; i < _path.RainCount; i++)
                    {
                        float x, y;
                        if (prey.Count > 0)
                        {
                            HuntMonster m = prey[i % prey.Count];
                            float off = i < prey.Count ? 0f : 0.7f;
                            x = m.X + ((float)_rng.NextDouble() - 0.5f) * 2f * off;
                            y = m.Y + ((float)_rng.NextDouble() - 0.5f) * 2f * off;
                        }
                        else
                        {
                            x = c.X + ((float)_rng.NextDouble() - 0.5f) * 3f;
                            y = c.Y + ((float)_rng.NextDouble() - 0.5f) * 3f;
                        }
                        AddStrike(s, HuntZone.Circle(x, y, s.Radius), 0.35f + i * 0.12f, i);
                    }
                    SetAction(HunterAction.Cast);
                    break;
                }
                case SkillId.Might:
                    MightLeft = _path.MightSeconds;
                    SetAction(HunterAction.Cast);
                    break;
                case SkillId.Freeze:
                    FreezeLeft = _path.FreezeSeconds;
                    foreach (HuntMonster m in _monsters)
                        if (m.IsAlive && m.Phase == MonsterPhase.Windup && !m.HasPoise) CancelWindup(m, 0.6f);
                    SetAction(HunterAction.Cast);
                    break;
                case SkillId.Spirit:
                    Spirit = new Helper { X = c.X, Y = c.Y, Radius = _path.SpiritRadius, Left = _path.SpiritSeconds };
                    SetAction(HunterAction.Cast);
                    break;
            }
            Emit(HuntEventKind.ShapeHit, -1, RadiusOf(k.Id), false, c.X, c.Y, (int)k.Shape);
        }

        private float RadiusOf(SkillId id)
        {
            switch (id)
            {
                case SkillId.Twister: return _path.TwisterRadius;
                case SkillId.Flurry: return _path.FlurryRadius;
                case SkillId.Roar: return _path.RoarRadius;
                case SkillId.Net: return _path.NetRadius;
                case SkillId.Mine: return _path.MineRadius;
                case SkillId.Oasis: return _path.OasisRadius;
                case SkillId.Rain: return 2.6f;
                case SkillId.Freeze: return _cfg.ArenaRadius;
                default: return 1.4f;
            }
        }

        /// <summary>Chiêu hệ / Tuyệt chiêu mạnh theo nhịp vẽ (sách chiêu giữ nguyên).</summary>
        private HuntSkillDef Boosted(HuntSkillDef s)
        {
            HuntSkillDef b = s.Copy();
            b.Power *= FlowMul;
            return b;
        }

        private void Raise(HuntDefenseDef d)
        {
            Hunter h = Hunter;
            h.Buff = d;
            h.BuffLeft = d.Seconds;
            h.Shield = d.ShieldFrac * h.MaxHp;
            h.AuraT = 0f;
            if (d.HealFrac > 0f) Heal(d.HealFrac * h.MaxHp);
            if (d.Invisible)   // ẩn mình: quái mất dấu, thôi lấy đà
            {
                h.NextCrit = true;
                foreach (HuntMonster m in _monsters)
                    if (m.IsAlive && m.Phase == MonsterPhase.Windup) CancelWindup(m, 0.4f);
            }
            Emit(HuntEventKind.Defend, -1, 0f, false, h.X, h.Y, (int)(d == DefenseDef ? Kit.Element : BattleElement.None));
        }

        private void PlaceTrap(SkillId id, float x, float y, float radius)
        {
            ClampToArena(ref x, ref y, 0.3f, false);
            int same = 0;
            for (int i = _traps.Count - 1; i >= 0; i--)
                if (_traps[i].Skill == id && ++same >= (id == SkillId.Thorns ? 6 : 2)) _traps.RemoveAt(i);
            var t = new Trap { Id = _nextId++, Skill = id, X = x, Y = y, Radius = radius, Left = _path.TrapSeconds, Arm = 0.25f };
            _traps.Add(t);
            Emit(HuntEventKind.TrapSet, -1, radius, false, x, y, (int)id);
        }

        /// <summary>Quái giẫm vào: gai nổ quanh nó, lưới trói cả đám đứng trong lưới, bẫy hệ nổ to.</summary>
        private void Spring(Trap t)
        {
            t.Alive = false;
            Emit(HuntEventKind.TrapGone, -1, t.Radius, true, t.X, t.Y, (int)t.Skill);
            float reach = t.Skill == SkillId.Thorns ? _path.ThornsBurst : t.Radius;
            HuntSkillDef s = t.Skill == SkillId.Mine ? Infused(SkillBook.FallLook(Kit.Element), HuntSkillForm.AroundSelf, _path.MinePower, reach)
                           : Plain(HuntLook.Shockwave, HuntSkillForm.AroundSelf, t.Skill == SkillId.Net ? _path.NetPower : _path.ThornsPower, reach);
            if (t.Skill == SkillId.Thorns) s.SlowSeconds = 2f;
            float dealt = 0f;
            foreach (HuntMonster m in _monsters)
            {
                if (!m.IsAlive || !m.Entered || Dist(m.X, m.Y, t.X, t.Y) > reach + m.Size) continue;
                dealt += DamageMonster(m, s, s.Power, s.CritBonus, true, 0.7f, counter: false, heavy: true);
                if (t.Skill == SkillId.Net && m.IsAlive && m.StaggerLeft <= 0f) Stun(m, _path.NetSeconds * (m.HasPoise ? 0.35f : 1f));
            }
            if (s.LifeSteal > 0f && dealt > 0f) Heal(dealt * s.LifeSteal);
        }

        private void TickSkills(float dt)
        {
            if (MightLeft > 0f) MightLeft = Math.Max(0f, MightLeft - dt);
            if (FreezeLeft > 0f) FreezeLeft = Math.Max(0f, FreezeLeft - dt);
            for (int i = 0; i < _traps.Count; i++)
            {
                Trap t = _traps[i];
                if (!t.Alive) continue;
                if ((t.Left -= dt) <= 0f)
                {
                    t.Alive = false;
                    Emit(HuntEventKind.TrapGone, -1, t.Radius, false, t.X, t.Y, (int)t.Skill);
                    continue;
                }
                if (t.Arm > 0f)
                {
                    t.Arm -= dt;
                    continue;
                }
                float touch = t.Skill == SkillId.Thorns ? t.Radius : t.Radius * 0.6f;   // lưới, bẫy hệ: đợi quái vào hẳn giữa mới sập
                foreach (HuntMonster m in _monsters)
                    if (m.IsAlive && m.Entered && Dist(m.X, m.Y, t.X, t.Y) <= touch + m.Size)
                    {
                        Spring(t);
                        break;
                    }
            }
            _traps.RemoveAll(t => !t.Alive);
            if (Oasis != null)
            {
                if ((Oasis.Left -= dt) <= 0f) Oasis = null;
                else if ((Oasis.Tick -= dt) <= 0f)
                {
                    Oasis.Tick += 0.5f;
                    if (Dist(Hunter.X, Hunter.Y, Oasis.X, Oasis.Y) <= Oasis.Radius + _cfg.HunterSize) Heal(_path.OasisShare * 0.5f * Hunter.MaxHp);
                    foreach (HuntMonster m in _monsters)
                        if (m.IsAlive && m.Entered && Dist(m.X, m.Y, Oasis.X, Oasis.Y) <= Oasis.Radius + m.Size) m.SlowLeft = Math.Max(m.SlowLeft, 0.8f);
                }
            }
            if (Spirit != null)
            {
                if ((Spirit.Left -= dt) <= 0f)
                {
                    Spirit = null;
                    return;
                }
                HuntMonster prey = Nearest(Spirit.X, Spirit.Y, float.MaxValue);
                if (prey != null)   // mèo thần chạy theo con gần nhất
                {
                    float dx = prey.X - Spirit.X, dy = prey.Y - Spirit.Y, d = Math.Max(1e-3f, (float)Math.Sqrt(dx * dx + dy * dy)), step = Math.Min(d, 9f * dt);
                    Spirit.X += dx / d * step;
                    Spirit.Y += dy / d * step;
                }
                if ((Spirit.Tick -= dt) > 0f || prey == null || Dist(prey.X, prey.Y, Spirit.X, Spirit.Y) > Spirit.Radius) return;
                Spirit.Tick = _path.SpiritEvery;
                HuntSkillDef s = Infused(HuntLook.Swipe, HuntSkillForm.AtTargets, _path.SpiritPower, Spirit.Radius);
                Emit(HuntEventKind.Strike, -1, Spirit.Radius, false, Spirit.X, Spirit.Y, (int)HuntLook.Swipe);
                foreach (HuntMonster m in _monsters)
                    if (m.IsAlive && m.Entered && Dist(m.X, m.Y, Spirit.X, Spirit.Y) <= Spirit.Radius + m.Size)
                        DamageMonster(m, s, s.Power, s.CritBonus, true, 0.6f, counter: false, heavy: true);
            }
        }
    }
}
