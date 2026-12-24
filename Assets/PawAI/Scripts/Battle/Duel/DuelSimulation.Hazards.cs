using System;
using System.Collections.Generic;

namespace PawAI.Battle
{
    /// <summary>Số liệu luật bãi Leo tháp (mỗi chủ đề 1 luật nhẹ — đủ khác cảm giác, không lấn át tay nghề).</summary>
    public sealed class DuelHazardConfig
    {
        /// <summary>Rừng Nấm: đám bào tử (báo trước rồi tỏa) — đứng trong bị chậm + trúng độc nhẹ.</summary>
        public float SporeEvery = 7f, SporeWarn = 1f, SporeLife = 4f, SporeRadius = 1f, SporeHurt = 0.012f, SporeSpeed = 0.75f;

        /// <summary>Hồ Sương Mù: chỉ thấy đối thủ trong bấy nhiêu m (View che, bot mất dấu).</summary>
        public float FogSight = 3.4f;

        /// <summary>Đồi Cỏ Gió: cứ ~WindEvery giây báo gió rồi thổi WindSeconds giây, đẩy cả 2 bên + lệch đạn.</summary>
        public float WindEvery = 9f, WindWarn = 1.2f, WindSeconds = 2.5f, WindSpeed = 1.5f, WindShot = 0.8f;

        /// <summary>Hang Pha Lê: cột pha lê chặn đường, đạn dội lại.</summary>
        public float PillarRadius = 0.45f;

        /// <summary>Núi Lửa: vũng dung nham rơi vào chỗ 1 bên đứng (báo trước), trúng thì bỏng, vũng còn cháy 1 lúc.</summary>
        public float LavaEvery = 6f, LavaWarn = 1.3f, LavaLife = 5f, LavaRadius = 0.95f, LavaHit = 0.05f, LavaBurn = 0.015f;

        /// <summary>Đầm Lầy Độc: bãi bùn cố định làm chậm.</summary>
        public float SwampSpeed = 0.6f;

        /// <summary>Đồng Tuyết: mặt băng trơn — đổi hướng / dừng mất đà (độ bám mỗi giây).</summary>
        public float IceGrip = 3f;

        /// <summary>Băng: hết cú lao / lướt còn giữ bấy nhiêu phần trớn.</summary>
        public float IceSkid = 0.45f;

        /// <summary>Sa Mạc Cát: hố cát lún (báo trước) hút vào tâm + chậm.</summary>
        public float SandEvery = 8f, SandWarn = 1f, SandLife = 4.5f, SandRadius = 1.1f, SandPull = 0.8f, SandSpeed = 0.65f;

        /// <summary>Thành Cổ Bóng Tối: đứng trong quầng đèn thì đánh mạnh hơn.</summary>
        public float LampRadius = 1.35f, LampBonus = 1.15f;

        /// <summary>Đỉnh Tháp Sấm: sét đánh vào chỗ cả 2 bên đứng (báo trước) — mất phần máu + choáng ngắn.</summary>
        public float BoltEvery = 7f, BoltWarn = 1.1f, BoltRadius = 0.9f, BoltHit = 0.06f, BoltStun = 0.4f;

        /// <summary>Vùng gây hại / bùn tính máu mỗi bấy nhiêu giây.</summary>
        public float TickEvery = 0.5f;
    }

    /// <summary>1 vùng luật bãi trên sàn: đám bào tử, vũng dung nham, bãi bùn, hố cát lún, quầng đèn. Warn &gt; 0 = đang báo trước.</summary>
    public sealed class DuelPatch
    {
        public int Id;
        public DuelHazard Kind;
        public float X, Y, Radius;

        /// <summary>Còn bao lâu nữa mới có tác dụng (vùng báo trước).</summary>
        public float Warn;

        /// <summary>Còn bao lâu (&lt; 0 = cố định cả trận).</summary>
        public float Life = -1f;

        public bool Active => Warn <= 0f;
        public bool Fixed => Life < 0f;

        /// <summary>Đứng trong là thiệt (bot né): bào tử, dung nham, cát lún.</summary>
        public bool Harmful => Kind == DuelHazard.Spores || Kind == DuelHazard.Lava || Kind == DuelHazard.Quicksand;

        public bool Contains(float x, float y, float pad = 0f)
        {
            float dx = x - X, dy = y - Y, r = Radius + pad;
            return dx * dx + dy * dy <= r * r;
        }
    }

    /// <summary>
    /// Luật bãi Leo tháp (GDD G53): mỗi chủ đề 1 luật, tất định theo seed (rng riêng <c>_hz</c> — không đụng nhịp rng trận).
    /// Vùng báo trước dùng chung cách đọc với đòn quái: Strike Kind = Hazard, Owner = -1 (trúng cả 2 bên) — bot + View đọc như vùng đỏ.
    /// </summary>
    public sealed partial class DuelSimulation
    {
        private readonly List<DuelPatch> _patches = new List<DuelPatch>();
        private readonly List<ArenaObstacle> _pillars = new List<ArenaObstacle>();
        private float _hazardT;
        private float _windT;
        private DuelHazardConfig Hz => _cfg.Hazards;

        public DuelHazard Hazard => _cfg.Hazard;
        public IReadOnlyList<DuelPatch> Patches => _patches;
        public IReadOnlyList<ArenaObstacle> Pillars => _pillars;

        /// <summary>Gió: hướng (đơn vị) + đang báo (giây còn lại trước khi thổi) + đang thổi (giây còn lại).</summary>
        public float WindDirX { get; private set; }
        public float WindDirY { get; private set; }
        public float WindWarnLeft { get; private set; }
        public float WindLeft { get; private set; }

        /// <summary>Sương mù: bên `viewer` không thấy đối thủ (xa quá tầm nhìn).</summary>
        public bool FogHides(int viewer)
        {
            if (_cfg.Hazard != DuelHazard.Fog) return false;
            DuelFighter a = _f[Side(viewer)], b = _f[1 - Side(viewer)];
            return HuntMath.Dist(a.X, a.Y, b.X, b.Y) > Hz.FogSight;
        }

        private void InitHazards()
        {
            _hazardT = 3f + (float)_hz.NextDouble() * 1.5f;   // luật bãi đầu tiên sau vài giây (cho người chơi nhìn bãi đã)
            _windT = 4f;
            switch (_cfg.Hazard)
            {
                case DuelHazard.Crystals:   // 4 cột lệch khỏi đường chéo 2 bé đứng đầu trận
                    _pillars.Add(new ArenaObstacle(0f, 2.2f, Hz.PillarRadius, ArenaObstacleKind.Pillar));
                    _pillars.Add(new ArenaObstacle(0f, -2.2f, Hz.PillarRadius, ArenaObstacleKind.Pillar));
                    _pillars.Add(new ArenaObstacle(3.2f, 0f, Hz.PillarRadius, ArenaObstacleKind.Pillar));
                    _pillars.Add(new ArenaObstacle(-3.2f, 0f, Hz.PillarRadius, ArenaObstacleKind.Pillar));
                    break;
                case DuelHazard.Swamp:
                    AddPatch(DuelHazard.Swamp, -1.3f, 1.3f, 1.2f, 0f, -1f);
                    AddPatch(DuelHazard.Swamp, 1.3f, -1.3f, 1.2f, 0f, -1f);
                    AddPatch(DuelHazard.Swamp, 0f, 0f, 0.8f, 0f, -1f);
                    break;
                case DuelHazard.Darkness:
                    AddPatch(DuelHazard.Darkness, -1.45f, 1.45f, Hz.LampRadius, 0f, -1f);
                    AddPatch(DuelHazard.Darkness, 1.45f, -1.45f, Hz.LampRadius, 0f, -1f);
                    break;
            }
        }

        private DuelPatch AddPatch(DuelHazard kind, float x, float y, float radius, float warn, float life)
        {
            Arena.Clamp(ref x, ref y, radius * 0.5f, false);
            var p = new DuelPatch { Id = _nextId++, Kind = kind, X = x, Y = y, Radius = radius, Warn = warn, Life = life };
            _patches.Add(p);
            return p;
        }

        private float NextHazard(float every) => every * (0.85f + 0.3f * (float)_hz.NextDouble());

        /// <summary>Chỗ rơi quanh 1 bên đang đứng (lệch ngẫu nhiên tới `spread` m).</summary>
        private void AimNear(DuelFighter f, float spread, out float x, out float y)
        {
            double a = _hz.NextDouble() * Math.PI * 2.0, r = _hz.NextDouble() * spread;
            x = f.X + (float)(Math.Cos(a) * r);
            y = f.Y + (float)(Math.Sin(a) * r);
        }

        private DuelFighter RandomSide() => _f[_hz.NextDouble() < 0.5 ? 0 : 1];

        private void UpdateHazards(float dt)
        {
            if (_cfg.Hazard == DuelHazard.None || IsOver) return;
            for (int i = _patches.Count - 1; i >= 0; i--)
            {
                DuelPatch p = _patches[i];
                if (p.Warn > 0f && (p.Warn -= dt) <= 0f)
                    Emit(HuntEventKind.Hazard, -1, -1, p.Radius, false, p.X, p.Y, (int)p.Kind);
                if (!p.Fixed && p.Active && (p.Life -= dt) <= 0f) _patches.RemoveAt(i);
            }
            foreach (DuelFighter f in _f) PatchEffects(f, dt);
            UpdateWind(dt);

            if ((_hazardT -= dt) > 0f) return;
            switch (_cfg.Hazard)
            {
                case DuelHazard.Spores:
                {
                    _hazardT = NextHazard(Hz.SporeEvery);
                    AimNear(RandomSide(), 1.2f, out float x, out float y);
                    AddPatch(DuelHazard.Spores, x, y, Hz.SporeRadius, Hz.SporeWarn, Hz.SporeLife);
                    double a = _hz.NextDouble() * Math.PI * 2.0, r = 1f + _hz.NextDouble() * 2.5;
                    AddPatch(DuelHazard.Spores, (float)(Math.Cos(a) * r), (float)(Math.Sin(a) * r), Hz.SporeRadius, Hz.SporeWarn, Hz.SporeLife);
                    break;
                }
                case DuelHazard.Lava:
                {
                    _hazardT = NextHazard(Hz.LavaEvery);
                    DuelFighter f = RandomSide();
                    HazardStrike(DuelHazard.Lava, f.X, f.Y, Hz.LavaRadius, Hz.LavaWarn);
                    break;
                }
                case DuelHazard.Quicksand:
                {
                    _hazardT = NextHazard(Hz.SandEvery);
                    AimNear(RandomSide(), 0.8f, out float x, out float y);
                    AddPatch(DuelHazard.Quicksand, x, y, Hz.SandRadius, Hz.SandWarn, Hz.SandLife);
                    break;
                }
                case DuelHazard.Lightning:
                    _hazardT = NextHazard(Hz.BoltEvery);
                    foreach (DuelFighter f in _f)
                        if (f.Alive) HazardStrike(DuelHazard.Lightning, f.X, f.Y, Hz.BoltRadius, Hz.BoltWarn);
                    break;
                default:
                    _hazardT = 999f;
                    break;
            }
        }

        private void HazardStrike(DuelHazard kind, float x, float y, float radius, float warn)
        {
            Arena.Clamp(ref x, ref y, radius * 0.4f, false);
            HuntZone z = HuntZone.Circle(x, y, radius);
            _strikes.Add(new DuelStrike { Id = _nextId++, Owner = -1, Kind = DuelStrikeKind.Hazard, Hazard = kind, Zone = z, Delay = warn, Total = warn, Index = 0 });
            Emit(HuntEventKind.Telegraph, -1, -1, radius, false, x, y, (int)kind);
        }

        /// <summary>Vùng báo trước của luật bãi rơi xuống: trúng ai đứng trong (cả 2 bên).</summary>
        private void ResolveHazard(DuelStrike s)
        {
            Emit(HuntEventKind.Hazard, -1, -1, s.Zone.Radius, false, s.Zone.X, s.Zone.Y, (int)s.Hazard);
            foreach (DuelFighter f in _f)
            {
                if (!f.Alive || Lifted(f) || s.Zone.Distance(f.X, f.Y) - f.Size > 0f) continue;
                if (s.Hazard == DuelHazard.Lightning)
                {
                    if (HazardHurt(f, Hz.BoltHit, s.Hazard) > 0f) Stun(f, Hz.BoltStun);
                }
                else HazardHurt(f, Hz.LavaHit, s.Hazard);
            }
            if (s.Hazard == DuelHazard.Lava) AddPatch(DuelHazard.Lava, s.Zone.X, s.Zone.Y, s.Zone.Radius, 0f, Hz.LavaLife);
        }

        /// <summary>Bay / nhảy trên không: không dính vùng dưới sàn.</summary>
        private bool Lifted(DuelFighter f) => (f.IsMonster && f.Monster.Def.Flying > 0f) || Airborne(f.Body) || MonsterAirborne(f);

        /// <summary>Luật bãi làm mất máu (theo phần máu tối đa, xuyên giáp — công bằng cho cả bé lẫn quái trâu).</summary>
        private float HazardHurt(DuelFighter f, float frac, DuelHazard kind)
        {
            Hunter h = f.Body;
            if (!f.Alive || h.Invulnerable || IsOver || frac <= 0f) return 0f;
            float dmg = frac * h.MaxHp;
            h.Hp -= dmg;
            Emit(HuntEventKind.PetHurt, f.Side, -1, dmg, false, h.X, h.Y, 0, HuntHitTag.None);
            if (h.Hp <= 0f) Die(f);
            return dmg;
        }

        /// <summary>Đứng trong vùng: bào tử (chậm + độc), dung nham (bỏng), cát lún (hút vào tâm).</summary>
        private void PatchEffects(DuelFighter f, float dt)
        {
            if (!f.Alive || _patches.Count == 0) return;
            bool tick = (f.HazardTick -= dt) <= 0f;
            if (tick) f.HazardTick = Hz.TickEvery;
            if (Lifted(f)) return;
            foreach (DuelPatch p in _patches)
            {
                if (!p.Active || !p.Contains(f.X, f.Y)) continue;
                switch (p.Kind)
                {
                    case DuelHazard.Spores:
                        f.SlowLeft = Math.Max(f.SlowLeft, 0.3f);
                        if (tick) HazardHurt(f, Hz.SporeHurt, p.Kind);
                        break;
                    case DuelHazard.Lava:
                        if (tick) HazardHurt(f, Hz.LavaBurn, p.Kind);
                        break;
                    case DuelHazard.Quicksand:
                    {
                        float dx = p.X - f.X, dy = p.Y - f.Y, d = (float)Math.Sqrt(dx * dx + dy * dy);
                        if (d > 0.08f)
                        {
                            float step = Math.Min(d, Hz.SandPull / Heft(f) * dt);
                            f.Body.X += dx / d * step;
                            f.Body.Y += dy / d * step;
                        }
                        break;
                    }
                }
            }
        }

        /// <summary>Gió: báo trước (hướng) → thổi đẩy cả 2 bên (quái to đẩy ít) + lệch đạn.</summary>
        private void UpdateWind(float dt)
        {
            if (_cfg.Hazard != DuelHazard.Wind) return;
            if (WindLeft > 0f)
            {
                WindLeft -= dt;
                foreach (DuelFighter f in _f)
                {
                    if (!f.Alive || Lifted(f)) continue;
                    float step = Hz.WindSpeed / Heft(f) * dt;
                    f.Body.X += WindDirX * step;
                    f.Body.Y += WindDirY * step;
                    Arena.Clamp(ref f.Body.X, ref f.Body.Y, f.Size);
                    PushOutOfPillars(f);
                }
                foreach (DuelShot p in _shots)
                {
                    p.VX += WindDirX * Hz.WindShot * dt;
                    p.VY += WindDirY * Hz.WindShot * dt;
                }
                return;
            }
            if (WindWarnLeft > 0f)
            {
                if ((WindWarnLeft -= dt) <= 0f)
                {
                    WindLeft = Hz.WindSeconds;
                    Emit(HuntEventKind.Hazard, -1, -1, Hz.WindSpeed, false, WindDirX, WindDirY, (int)DuelHazard.Wind);
                }
                return;
            }
            if ((_windT -= dt) > 0f) return;
            _windT = NextHazard(Hz.WindEvery);
            double a = _hz.NextDouble() * Math.PI * 2.0;
            WindDirX = (float)Math.Cos(a);
            WindDirY = (float)Math.Sin(a);
            WindWarnLeft = Hz.WindWarn;
            Emit(HuntEventKind.Telegraph, -1, -1, Hz.WindWarn, false, WindDirX, WindDirY, (int)DuelHazard.Wind);
        }

        /// <summary>Tốc độ chạy × bấy nhiêu ở chỗ bên `f` đứng (bùn, cát lún, bào tử nặng chân).</summary>
        private float HazardSpeed(DuelFighter f) => Lifted(f) ? 1f : HazardSpeedAt(f.X, f.Y);

        private float HazardSpeedAt(float x, float y)
        {
            float k = 1f;
            foreach (DuelPatch p in _patches)
            {
                if (!p.Active || !p.Contains(x, y)) continue;
                if (p.Kind == DuelHazard.Swamp) k = Math.Min(k, Hz.SwampSpeed);
                else if (p.Kind == DuelHazard.Quicksand) k = Math.Min(k, Hz.SandSpeed);
                else if (p.Kind == DuelHazard.Spores) k = Math.Min(k, Hz.SporeSpeed);
            }
            return k;
        }

        /// <summary>Băng trơn: vận tốc đuổi dần theo hướng kéo (buông tay vẫn trượt). false = không phải bãi băng, đi như thường.</summary>
        private bool Glide(DuelFighter f, float vx, float vy, float dt)
        {
            if (_cfg.Hazard != DuelHazard.Ice || f.IsMonster) return false;
            float k = Math.Min(1f, Hz.IceGrip * dt);
            f.VelX += (vx - f.VelX) * k;
            f.VelY += (vy - f.VelY) * k;
            if (vx == 0f && vy == 0f && f.VelX * f.VelX + f.VelY * f.VelY < 0.01f)
            {
                f.VelX = f.VelY = 0f;
                return false;
            }
            Hunter h = f.Body;
            h.X += f.VelX * dt;
            h.Y += f.VelY * dt;
            float x = h.X, y = h.Y;
            Arena.Clamp(ref h.X, ref h.Y, f.Size);
            if (x != h.X || y != h.Y)   // đâm mép bãi: mất đà
            {
                f.VelX *= 0.3f;
                f.VelY *= 0.3f;
            }
            return true;
        }

        private void PushOutOfPillars(DuelFighter f)
        {
            if (_pillars.Count == 0 || (Lifted(f) && !f.Body.Rolling)) return;   // lướt sát đất: vẫn bị cột chặn
            Hunter h = f.Body;
            foreach (ArenaObstacle p in _pillars)
            {
                float dx = h.X - p.X, dy = h.Y - p.Y, d = (float)Math.Sqrt(dx * dx + dy * dy), min = p.Radius + f.Size * 0.8f;
                if (d >= min) continue;
                if (d < 1e-4f)
                {
                    dx = 1f;
                    dy = 0f;
                    d = 1f;
                }
                h.X = p.X + dx / d * min;
                h.Y = p.Y + dy / d * min;
                f.VelX = f.VelY = 0f;
            }
        }

        /// <summary>Đạn chạm cột pha lê: dội lại theo pháp tuyến.</summary>
        private void BounceOffPillars(DuelShot s)
        {
            foreach (ArenaObstacle p in _pillars)
            {
                float dx = s.X - p.X, dy = s.Y - p.Y, d = (float)Math.Sqrt(dx * dx + dy * dy), min = p.Radius + s.Radius;
                if (d >= min || d < 1e-4f) continue;
                float nx = dx / d, ny = dy / d, dot = s.VX * nx + s.VY * ny;
                if (dot >= 0f) continue;
                s.VX -= 2f * dot * nx;
                s.VY -= 2f * dot * ny;
                s.X = p.X + nx * min;
                s.Y = p.Y + ny * min;
                Emit(HuntEventKind.Hazard, -1, -1, 0f, false, s.X, s.Y, (int)DuelHazard.Crystals);
            }
        }

        private bool HitsPillar(float x, float y, float size)
        {
            foreach (ArenaObstacle p in _pillars)
            {
                float dx = x - p.X, dy = y - p.Y, c = p.Radius + size;
                if (dx * dx + dy * dy < c * c) return true;
            }
            return false;
        }

        /// <summary>Đòn của bên `side` × bấy nhiêu nhờ quầng đèn (View hiện "đang trong ánh đèn").</summary>
        public float LightBonusOf(int side) => LightBonus(_f[Side(side)]);

        /// <summary>Thành Cổ Bóng Tối: đứng trong quầng đèn thì đòn mạnh hơn.</summary>
        private float LightBonus(DuelFighter f)
        {
            if (_cfg.Hazard != DuelHazard.Darkness) return 1f;
            foreach (DuelPatch p in _patches)
                if (p.Kind == DuelHazard.Darkness && p.Contains(f.X, f.Y)) return Hz.LampBonus;
            return 1f;
        }
    }
}
