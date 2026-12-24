using PawAI.Core.Unity;
using UnityEngine;

namespace PawAI.Battle.View
{
    /// <summary>
    /// Phần hiệu ứng riêng của Leo tháp trong màn đấu: luật bãi theo chủ đề (bào tử, gió, pha lê, dung nham, lầy, cát lún, đèn, sét),
    /// đối thủ là quái (vùng đỏ lấy đà, nện đất, phá thế) và trùm (gầm sang giai đoạn 2, nổi giận, đổi hệ). Chỉ đọc trận.
    /// </summary>
    public sealed partial class DuelFx
    {
        private static readonly Color Dust = new Color(0.78f, 0.66f, 0.5f);
        private static readonly Color SporeC = new Color(0.9f, 2.2f, 0.6f);
        private static readonly Color LavaC = new Color(2.8f, 0.9f, 0.15f);
        private static readonly Color BogC = new Color(0.35f, 0.75f, 0.3f);
        private static readonly Color SandC = new Color(1.6f, 1.25f, 0.6f);
        private static readonly Color LampC = new Color(2.8f, 2.2f, 1.1f);
        private static readonly Color BoltC = new Color(2.2f, 2.6f, 3.2f);
        private static readonly Color WindC = new Color(2f, 2.4f, 2.4f);
        private static readonly Color CrystalC = new Color(1.2f, 1.6f, 3f);

        private float _hazAcc;

        private static Color HazardColor(DuelHazard h)
        {
            switch (h)
            {
                case DuelHazard.Spores: return SporeC;
                case DuelHazard.Lava: return LavaC;
                case DuelHazard.Swamp: return BogC;
                case DuelHazard.Quicksand: return SandC;
                case DuelHazard.Darkness: return LampC;
                case DuelHazard.Lightning: return BoltC;
                case DuelHazard.Wind: return WindC;
                case DuelHazard.Crystals: return CrystalC;
                default: return Danger;
            }
        }

        // ================================================================== mỗi frame

        /// <summary>Vũng / hố / đèn của luật bãi + mũi tên gió + ánh pha lê.</summary>
        private void DrawHazards(float dt)
        {
            if (Sim.Hazard == DuelHazard.None) return;
            foreach (DuelPatch p in Sim.Patches)
            {
                Vector3 c = Ground(p.X, p.Y);
                Color col = HazardColor(p.Kind);
                if (!p.Active)   // vùng báo trước: viền nhấp nháy, phủ dần
                {
                    if (_still > 0f) continue;
                    float pulse = 0.7f + 0.3f * Mathf.Sin(_clock * 18f);
                    _g.Draw(new Glow { Pos = c, Size = p.Radius * 2f / 0.74f, Color = GlowFx.Hdr(p.Harmful ? Danger : col, 0.8f * pulse), Shape = GlowShape.Ring, Facing = GlowFacing.Ground, Opacity = 0.35f });
                    _g.Draw(new Glow { Pos = c, Size = p.Radius * 1.6f, Color = GlowFx.Hdr(col, 0.4f), Facing = GlowFacing.Ground, Opacity = 0.15f });
                    continue;
                }
                float fade = p.Fixed ? 1f : Mathf.Clamp01((p.Life - _still) / 0.6f);
                if (fade <= 0f) continue;
                switch (p.Kind)
                {
                    case DuelHazard.Spores:
                        _g.Draw(new Glow { Pos = c, Size = p.Radius * 2.2f, Color = GlowFx.Hdr(SporeC, 0.45f), Shape = GlowShape.Smoke, Facing = GlowFacing.Ground, Angle = _clock * 20f, Opacity = 0.3f * fade });
                        if (Random.value < dt * 14f * fade)
                            _g.Emit(new Glow { Pos = c + new Vector3(Random.Range(-p.Radius, p.Radius) * 0.7f, 0.1f, Random.Range(-p.Radius, p.Radius) * 0.7f), Vel = Vector3.up * Random.Range(0.3f, 0.8f), Color = SporeC, Size = 0.09f, EndSize = 0.02f, Life = 1f, FadeIn = 0.2f, Opacity = 0.6f });
                        break;
                    case DuelHazard.Lava:
                        _g.Draw(new Glow { Pos = c, Size = p.Radius * 2.1f, Color = GlowFx.Hdr(LavaC, 0.7f + 0.15f * Mathf.Sin(_clock * 5f + p.Id)), Facing = GlowFacing.Ground, Opacity = 0.45f * fade });
                        _g.Draw(new Glow { Pos = c, Size = p.Radius * 1.2f, Color = GlowFx.Hdr(new Color(3f, 2f, 0.5f), 0.7f), Shape = GlowShape.Crack, Facing = GlowFacing.Ground, Angle = p.Id * 47f, Opacity = 0.4f * fade });
                        if (Random.value < dt * 8f * fade)
                            _g.Emit(new Glow { Pos = c + new Vector3(Random.Range(-0.5f, 0.5f) * p.Radius, 0.05f, Random.Range(-0.5f, 0.5f) * p.Radius), Vel = Vector3.up * Random.Range(0.6f, 1.4f), Color = LavaC, EndColor = new Color(0.4f, 0.1f, 0.05f), Size = 0.12f, EndSize = 0f, Life = 0.6f, Shape = GlowShape.Flame });
                        break;
                    case DuelHazard.Swamp:
                        _g.Draw(new Glow { Pos = c, Size = p.Radius * 2.15f, Color = GlowFx.Hdr(BogC, 0.35f), Facing = GlowFacing.Ground, Opacity = 0.35f });
                        if (Random.value < dt * 2.5f)
                            _g.Ring(c + new Vector3(Random.Range(-0.6f, 0.6f) * p.Radius, 0f, Random.Range(-0.6f, 0.6f) * p.Radius), GlowFx.Hdr(BogC, 0.6f), 0.05f, 0.35f, 0.7f, true);
                        break;
                    case DuelHazard.Quicksand:
                        _g.Draw(new Glow { Pos = c, Size = p.Radius * 2.2f, Color = GlowFx.Hdr(SandC, 0.45f), Shape = GlowShape.Rune, Facing = GlowFacing.Ground, Angle = _clock * 120f, Opacity = 0.3f * fade });
                        _g.Draw(new Glow { Pos = c, Size = p.Radius * 1.1f, Color = GlowFx.Hdr(new Color(0.5f, 0.35f, 0.15f), 0.6f), Facing = GlowFacing.Ground, Opacity = 0.4f * fade });
                        break;
                    case DuelHazard.Darkness:   // ngọn đèn: quầng vàng ấm + đốm lửa bay
                        _g.Draw(new Glow { Pos = c, Size = p.Radius * 2.3f * (1f + 0.04f * Mathf.Sin(_clock * 3f + p.Id)), Color = GlowFx.Hdr(LampC, 0.5f), Facing = GlowFacing.Ground, Opacity = 0.32f });
                        _g.Draw(new Glow { Pos = W(p.X, p.Y, 1.2f), Size = 0.45f, Color = GlowFx.Hdr(LampC, 0.9f), Opacity = 0.7f });
                        if (Random.value < dt * 3f)
                            _g.Emit(new Glow { Pos = W(p.X, p.Y, 1.2f) + MoveFx.Jitter(0.1f), Vel = Vector3.up * 0.4f, Color = LampC, Size = 0.06f, EndSize = 0f, Life = 0.8f });
                        break;
                }
            }

            switch (Sim.Hazard)
            {
                case DuelHazard.Wind:
                    DrawWind(dt);
                    break;
                case DuelHazard.Crystals:
                    foreach (ArenaObstacle o in Sim.Pillars)
                    {
                        _g.Draw(new Glow { Pos = Ground(o.X, o.Y), Size = o.Radius * 3.2f, Color = GlowFx.Hdr(CrystalC, 0.5f), Facing = GlowFacing.Ground, Opacity = 0.25f });
                        if (Random.value < dt * 1.5f) _g.Twinkle(W(o.X, o.Y, Random.Range(0.4f, 1.4f)) + MoveFx.Jitter(0.15f), GlowFx.Hdr(CrystalC, 0.9f), 0.35f, 0.4f);
                    }
                    break;
                case DuelHazard.Ice:   // hơi lạnh bò sát mặt băng
                    for (int n = MoveFx.Rate(ref _hazAcc, 4f, dt); n > 0; n--)
                    {
                        float a = Random.value * Mathf.PI * 2f, r = Random.Range(0.5f, 4f);
                        _g.Emit(new Glow { Pos = W(Mathf.Cos(a) * r, Mathf.Sin(a) * r, 0.08f), Vel = new Vector3(Random.Range(-0.2f, 0.2f), 0f, Random.Range(-0.2f, 0.2f)), Color = new Color(1.6f, 2f, 2.4f), Size = 0.8f, EndSize = 1.4f, Life = 2f, FadeIn = 0.6f, Shape = GlowShape.Smoke, Facing = GlowFacing.Ground, Opacity = 0.12f });
                    }
                    break;
            }
        }

        /// <summary>Gió: lúc báo thì mũi tên nhấp nháy giữa bãi theo hướng thổi; lúc thổi thì vệt gió lướt ngang bãi.</summary>
        private void DrawWind(float dt)
        {
            Vector3 dir = new Vector3(Sim.WindDirX, 0f, Sim.WindDirY);
            if (dir.sqrMagnitude < 0.01f) return;
            if (Sim.WindWarnLeft > 0f)
            {
                float pulse = 0.6f + 0.4f * Mathf.Sin(_clock * 14f);
                for (int k = -1; k <= 1; k++)
                {
                    Vector3 side = new Vector3(-dir.z, 0f, dir.x) * (k * 1.6f);
                    Line(_root.position + side - dir * 1.2f + Vector3.up * 0.04f, dir, 2.2f, 0.35f, GlowFx.Hdr(WindC, 0.7f * pulse), 0.35f);
                }
            }
            if (Sim.WindLeft <= 0f) return;
            for (int n = MoveFx.Rate(ref _hazAcc, 26f, dt); n > 0; n--)
            {
                Vector3 side = new Vector3(-dir.z, 0f, dir.x) * Random.Range(-5f, 5f);
                Vector3 from = _root.position + side - dir * 5f + Vector3.up * Random.Range(0.2f, 1.4f);
                _g.Emit(new Glow
                {
                    Pos = from, Vel = dir * Random.Range(7f, 10f), Color = GlowFx.Hdr(WindC, 0.6f), Size = 0.12f, Stretch = 6f, Angle = Mathf.Atan2(dir.z, dir.x) * Mathf.Rad2Deg,
                    Life = 1.1f, Shape = GlowShape.Streak, Opacity = 0.35f,
                });
            }
        }

        /// <summary>Sét / dung nham sắp giáng: vòng màu luật bãi + viền đỏ thu dần.</summary>
        private void HazardWarn(DuelStrike s, float q)
        {
            HuntZone z = s.Zone;
            Vector3 c = Ground(z.X, z.Y);
            Color col = HazardColor(s.Hazard);
            float pulse = 0.75f + 0.25f * Mathf.Sin(_clock * 22f);
            _g.Draw(new Glow { Pos = c, Size = z.Radius * 2.08f / 0.74f, Color = GlowFx.Hdr(Danger, 0.8f * pulse), Shape = GlowShape.Ring, Facing = GlowFacing.Ground, Opacity = 0.3f + 0.35f * q });
            _g.Draw(new Glow { Pos = c, Size = z.Radius * 2f * Mathf.Max(0.1f, q), Color = GlowFx.Hdr(col, 0.6f), Facing = GlowFacing.Ground, Opacity = 0.2f + 0.2f * q });
            if (s.Hazard == DuelHazard.Lightning && q > 0.5f && Random.value < 0.25f)   // mây tích điện phía trên
                _g.Twinkle(c + Vector3.up * Random.Range(3f, 4f) + MoveFx.Jitter(0.4f), GlowFx.Hdr(BoltC, 0.8f), 0.5f, 0.15f);
        }

        /// <summary>Quái đang lấy đà: vùng đỏ đậm dần + viền nhấp nháy (chạy ra là né).</summary>
        private void MonsterWarn(HuntZone z, float q)
        {
            Vector3 c = Ground(z.X, z.Y);
            float pulse = 0.8f + 0.2f * Mathf.Sin(_clock * 20f);
            bool swipe = Sim.SwipeNow(_me);   // G69: lóe vàng = vuốt lúc này là né chuẩn
            Color Danger = swipe ? ParryGold : DuelFx.Danger;
            if (swipe) pulse = 1.2f + 0.3f * Mathf.Sin(_clock * 40f);
            if (z.Shape == ZoneShape.Line)
            {
                Vector3 dir = new Vector3(z.DirX, 0f, z.DirY);
                Line(c, dir, z.Length, z.Width, GlowFx.Hdr(Danger, 0.5f * pulse), 0.25f);
                Line(c, dir, Mathf.Max(0.05f, z.Length * q), z.Width * 0.8f, GlowFx.Hdr(Danger, 0.7f), 0.3f);
                return;
            }
            float r = z.Shape == ZoneShape.Circle ? z.Radius : Mathf.Max(1f, z.Radius * 0.6f);
            _g.Draw(new Glow { Pos = c, Size = r * 2.08f / 0.74f, Color = GlowFx.Hdr(Danger, 0.8f * pulse), Shape = GlowShape.Ring, Facing = GlowFacing.Ground, Opacity = 0.3f + 0.35f * q });
            _g.Draw(new Glow { Pos = c, Size = r * 2f * Mathf.Max(0.1f, q), Color = GlowFx.Hdr(Danger, 0.45f), Facing = GlowFacing.Ground, Opacity = 0.15f + 0.2f * q });
        }

        /// <summary>Quanh quái: sao choáng lúc bị phá thế, tia đỏ lúc nổi giận, sóng gầm lúc sang giai đoạn 2, vạch thế đứng.</summary>
        private void DrawMonster(DuelFighter f, Side s, float dt)
        {
            HuntMonster m = f.Monster;
            if (m == null || s.Mon == null) return;
            Vector3 c = CenterOf(s), feet = FeetOf(s) + Vector3.up * 0.03f;
            if (m.StaggerLeft > 0f && _still <= 0f && Random.value < dt * 8f)
                _g.Twinkle(c + Vector3.up * (s.Mon.Height * 0.5f) + MoveFx.Jitter(0.3f), Gold, 0.45f, 0.3f);
            if (m.StunLeft > 0f && _still <= 0f && Random.value < dt * 6f)
                _g.Twinkle(c + Vector3.up * 0.4f + MoveFx.Jitter(0.2f), Gold, 0.4f, 0.3f);
            if ((m.Enraged || f.Enraged) && Random.value < dt * 12f)
                _g.Emit(new Glow { Pos = c + MoveFx.Jitter(m.Size), Vel = Vector3.up * 1.4f, Color = new Color(2.6f, 0.4f, 0.25f), Size = 0.14f, EndSize = 0f, Life = 0.5f });
            float roar = Mathf.Max(m.RoarLeft, f.RoarLeft);
            if (roar > 0f && _still <= 0f)
                _g.Draw(new Glow { Pos = feet, Size = 3.5f * (1f - roar / Mathf.Max(0.1f, Sim.Config.BossRoarSeconds)) + 0.6f, Color = new Color(2.6f, 0.3f, 0.3f), Shape = GlowShape.Ring, Facing = GlowFacing.Ground, Opacity = 0.45f });
            if (f.Boss != DuelBossKind.None || m.Elite)   // vòng đỏ dưới chân trùm / đầu đàn
                _g.Draw(new Glow { Pos = feet, Size = m.Size * 3.2f, Color = GlowFx.Hdr(Danger, 0.5f), Shape = GlowShape.Ring, Facing = GlowFacing.Ground, Angle = _clock * 25f, Opacity = 0.18f });
        }

        // ================================================================== sự kiện

        /// <summary>Sự kiện luật bãi (Side −1).</summary>
        private void HazardEvent(DuelEvent e)
        {
            var kind = (DuelHazard)e.Value;
            Vector3 c = Ground(e.X, e.Y);
            if (e.Kind == HuntEventKind.Telegraph)
            {
                if (kind != DuelHazard.Wind) _g.Flash(c + Vector3.up * 0.2f, GlowFx.Hdr(HazardColor(kind), 0.6f), 0.6f, 0.12f);
                return;
            }
            if (e.Kind != HuntEventKind.Hazard) return;
            switch (kind)
            {
                case DuelHazard.Lightning:
                    _g.Beam(c + Vector3.up * 6f, c, GlowFx.Hdr(BoltC, 1f), 0.35f, 0.18f, 0.12f);
                    _g.Flash(c + Vector3.up * 0.3f, GlowFx.Hdr(BoltC, 1f), 2f, 0.15f);
                    _g.Burst(c + Vector3.up * 0.2f, BoltC, 14, 4.5f, 0.05f, 0.3f, new Color(0.6f, 0.8f, 2f), 3f, 2f, true, GlowShape.Spark);
                    _g.Ring(c, GlowFx.Hdr(BoltC, 0.8f), 0.2f, e.Amount * 2.6f, 0.3f, true);
                    Shake?.Invoke(0.1f);
                    break;
                case DuelHazard.Lava:
                    _g.Ring(c, GlowFx.Hdr(LavaC, 0.8f), 0.2f, e.Amount * 2.5f, 0.4f, true);
                    _g.Burst(c + Vector3.up * 0.15f, LavaC, 18, 4f, 0.12f, 0.7f, new Color(0.5f, 0.1f, 0.05f), -6f, 1.2f, false, GlowShape.Flame);
                    Shake?.Invoke(0.06f);
                    break;
                case DuelHazard.Spores:
                    _g.Burst(c + Vector3.up * 0.3f, SporeC, 16, 2.2f, 0.3f, 0.9f, GlowFx.Hdr(SporeC, 0.3f), 0.3f, 2.5f, false, GlowShape.Smoke, 0.45f);
                    break;
                case DuelHazard.Quicksand:
                    _g.Burst(c + Vector3.up * 0.1f, Dust, 14, 2.5f, 0.3f, 0.6f, Dust * 0.5f, -0.2f, 2.5f, opacity: 0.5f);
                    break;
                case DuelHazard.Wind:   // cơn gió bắt đầu thổi: bụi tung theo hướng gió
                {
                    var dir = new Vector3(e.X, 0f, e.Y);
                    for (int i = 0; i < 14; i++)
                        _g.Emit(new Glow { Pos = _root.position + MoveFx.Jitter(3f) + Vector3.up * 0.2f, Vel = dir * Random.Range(3f, 6f) + Vector3.up * 0.3f, Color = Dust, Size = 0.35f, EndSize = 0.8f, Life = 0.9f, Shape = GlowShape.Smoke, Opacity = 0.35f });
                    break;
                }
                case DuelHazard.Crystals:   // đạn bật khỏi cột pha lê
                    _g.Twinkle(W(e.X, e.Y, 0.55f), GlowFx.Hdr(CrystalC, 1f), 0.9f, 0.3f);
                    _g.Burst(W(e.X, e.Y, 0.55f), CrystalC, 8, 3f, 0.04f, 0.25f, null, 0f, 3f, true, GlowShape.Shard);
                    break;
            }
        }

        /// <summary>Trùm (bé phản diện hay quái): gầm sang giai đoạn 2, nổi giận, đổi hệ. true = đã xử lý.</summary>
        private bool BossEvent(DuelEvent e, Side s, DuelFighter f)
        {
            Vector3 c = CenterOf(s), feet = FeetOf(s) + Vector3.up * 0.05f;
            switch (e.Kind)
            {
                case HuntEventKind.BossPhase:
                    _g.Ring(feet, new Color(2.6f, 0.3f, 0.3f), 0.4f, 4.5f, 0.6f, true);
                    _g.Flash(c, new Color(2.6f, 0.4f, 0.4f), 2.2f, 0.2f);
                    _g.Burst(c, GlowFx.Hdr(ElementPalette.Shadow.Main, 0.8f), 22, 3f, 0.25f, 0.7f, null, -0.3f, 2f, opacity: 0.5f);
                    Shake?.Invoke(0.18f);
                    return true;
                case HuntEventKind.Enrage:
                    _g.Ring(c, new Color(2.6f, 0.4f, 0.2f), 0.5f, 3f, 0.4f);
                    _g.Burst(c, new Color(2.8f, 0.5f, 0.2f), 18, 3.5f, 0.06f, 0.4f, new Color(1f, 0.15f, 0.05f), 0f, 2f, true);
                    Shake?.Invoke(0.1f);
                    return true;
                case HuntEventKind.Shift:   // Chúa Tể Bóng Đêm đổi hệ: bộ hiệu ứng đổi theo hệ mới
                {
                    var el = (BattleElement)e.Value;
                    s.Pal = ElementPalette.Of(el);
                    s.Moves = new MoveFx(_g, f.Kit.HasSpecies ? f.Kit.Species : -1, el) { FloorY = _root.position.y };
                    s.Moves.Shake = a => Shake?.Invoke(a);
                    _g.Ring(feet, s.Pal.Main, 0.3f, 3.5f, 0.5f, true);
                    _g.Burst(c, s.Pal.Core, 20, 3f, 0.1f, 0.5f, s.Pal.Edge, 0f, 2f);
                    _g.Flash(c, GlowFx.Hdr(s.Pal.Core, 0.8f), 1.8f, 0.18f);
                    return true;
                }
            }
            return false;
        }

        /// <summary>Sự kiện riêng của quái (đòn quái, quái con). Trả false để phần chung vẽ tiếp (trúng đòn, bị thương, hạ gục...).</summary>
        private bool MonsterEvent(DuelEvent e, Side s, DuelFighter f)
        {
            Vector3 at = W(e.X, e.Y, 0.5f);
            switch (e.Kind)
            {
                case HuntEventKind.Telegraph:
                    _g.Flash(at + Vector3.up * 0.3f, GlowFx.Hdr(Danger, 0.8f), 0.5f, 0.1f);
                    return true;
                case HuntEventKind.Attack:
                    if (e.Value == (int)MonsterMove.Smash) _g.Burst(Ground(e.X, e.Y) + Vector3.up * 0.1f, Dust, 8, 2.5f, 0.25f, 0.45f, Dust * 0.5f, -0.1f, 2.5f, opacity: 0.45f);
                    else if (e.Value == (int)MonsterMove.Melee && f.Monster != null && s.Mon != null)
                    {
                        Vector3 d = CenterOf(_sides[1 - (e.Side == 1 ? 1 : 0)]) - CenterOf(s);
                        d.y = 0f;
                        MonsterSwing(s, f.Monster.Kind, d.sqrMagnitude > 0.01f ? d.normalized : ForwardOf(s));
                    }
                    return true;
                case HuntEventKind.Slam:
                {
                    if (e.Value == (int)MonsterMove.Burst && _arena != null) return true;   // sóng phá vây: BurstFx vẽ
                    Vector3 c = Ground(e.X, e.Y);
                    _g.Ring(c, GlowFx.Hdr(Danger, 0.8f), 0.2f, Mathf.Max(0.6f, e.Amount) * 2.4f, 0.35f, true);
                    _g.Burst(c + Vector3.up * 0.15f, Dust, e.Value == (int)MonsterMove.Leap ? 22 : 10, 3.5f, 0.3f, 0.55f, Dust * 0.5f, -0.1f, 2.5f, opacity: 0.5f);
                    if (e.Value == (int)MonsterMove.Rain) _g.Beam(c + Vector3.up * 4f, c, GlowFx.Hdr(Danger, 0.6f), 0.25f, 0.15f);
                    Shake?.Invoke(e.Value == (int)MonsterMove.Leap ? 0.12f : 0.05f);
                    return true;
                }
                case HuntEventKind.Charge:
                    _g.Burst(W(e.X, e.Y, 0.1f), Dust, 10, 2f, 0.3f, 0.5f, null, -0.3f, 3f, opacity: 0.5f);
                    return true;
                case HuntEventKind.Shot:   // quái phun đạn: đạn do DrawShots vẽ theo bên quái
                    _g.Flash(CenterOf(s), GlowFx.Hdr(Danger, 0.5f), 0.4f, 0.08f);
                    return true;
                case HuntEventKind.Interrupted:
                    _g.Burst(CenterOf(s), new Color(2.4f, 2.4f, 2.4f), 8, 3f, 0.04f, 0.25f, null, 0f, 3f, true);
                    return true;
                case HuntEventKind.Staggered:
                    _g.Ring(CenterOf(s), Gold, 0.4f, 2.2f, 0.35f);
                    _g.Burst(CenterOf(s), Gold, 14, 3f, 0.05f, 0.4f, null, 0f, 3f, true, GlowShape.Star);
                    Shake?.Invoke(0.1f);
                    return true;
                case HuntEventKind.Summon:
                    _g.Burst(CenterOf(s), GlowFx.Hdr(ElementPalette.Shadow.Main, 0.7f), 16, 2f, 0.3f, 0.5f, null, -0.5f, 2.5f, opacity: 0.5f);
                    return true;
                case HuntEventKind.Spawn:
                    _g.Burst(Ground(e.X, e.Y) + Vector3.up * 0.2f, GlowFx.Hdr(ElementPalette.Shadow.Main, 0.7f), 12, 1.6f, 0.3f, 0.5f, null, -0.3f, 2.5f, opacity: 0.5f);
                    return true;
                case HuntEventKind.MinionGone:
                    _g.Burst(W(e.X, e.Y, 0.4f), new Color(1.4f, 1.3f, 1.5f), 10, 2f, 0.2f, 0.5f, null, -0.3f, 3f, opacity: 0.4f);
                    return true;
                case HuntEventKind.Hit:   // quái cắn / húc trúng bé
                    _g.Burst(at, new Color(2.6f, 0.6f, 0.4f), e.Crit ? 12 : 7, 3.5f, 0.05f, 0.3f, Danger, 4f, 1.5f, true);
                    if (e.Crit) _g.Twinkle(at + Vector3.up * 0.15f, Gold, 0.9f, 0.3f);
                    return true;
            }
            return false;
        }
    }
}
