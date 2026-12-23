using System;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using UnityEngine;
using Random = UnityEngine.Random;

namespace PawAI.Battle.View
{
    /// <summary>
    /// Lớp hiệu ứng thêm của trận Leo tháp (GDD G63; Dat 22/12: "hiệu ứng nhiều"), chồng lên bộ hiệu ứng chung của trận 1vs1. Chỉ chạy khi có sân 3D
    /// (<see cref="TowerArena"/>), trận thường không đổi:
    ///  * trúng đòn: sao va chạm, tia văng theo hướng đòn, bụi loang, mảnh văng của chủ đề, sóng + đèn rọi lên đá, vết nứt khi chí mạng;
    ///  * chiêu: hạt tụ về bé, ấn trên sân ngả màu hệ, sóng màu hệ; Tuyệt chiêu: sân tối đi, 8 cột sáng mọc, máy quay áp vào;
    ///  * né: bóng mờ kéo theo; né chuẩn: sân ngả xanh, 3 bóng tách ra; đỡ đòn: khiên cung vàng, sóng vàng, thân loé vàng;
    ///  * trùm: sang giai đoạn 2 / nổi giận thì cả sân ngả đỏ, lửa bùng; luật bãi: sét gấp khúc, đèn rọi theo màu;
    ///  * hạ gục, ra trận, thắng, thua, lên tầng: các cảnh do DuelSceneArena.cs gọi.
    /// </summary>
    public sealed partial class DuelFx
    {
        private static readonly Color Azure = new Color(0.55f, 1.7f, 2.9f);
        private static readonly Color Crimson = new Color(2.7f, 0.32f, 0.24f);

        private TowerArena _arena;
        private TowerGhosts _ghosts;
        private readonly float[] _ghostT = new float[2], _dashAcc = new float[2], _bigT = new float[2];
        private bool _wasParry;

        /// <summary>Bên nào đang giấu (ra trận: chưa hiện hình) thì không vẽ mắt đỏ, khói, vòng chân.</summary>
        public readonly bool[] Hidden = new bool[2];

        /// <summary>Máy quay giật vào (độ góc mở, âm = áp vào).</summary>
        public Action<float> Kick;

        public void UseArena(TowerArena arena)
        {
            _arena = arena;
            _ghosts = arena != null ? TowerGhosts.Create(_root, arena.Center.y) : null;
        }

        private static Transform BodyOf(Side s) => s.View != null ? s.View.Body : s.Mon != null ? s.Mon.transform : null;

        private static Color GlowOf(Side s) => s.Pal.Main;

        // ================================================================== mỗi frame

        private void ArenaTick(float dt)
        {
            for (int i = 0; i < 2; i++)
            {
                DuelFighter f = Sim.Fighters[i];
                Side s = _sides[i];
                if (!f.Alive || Hidden[i]) continue;
                _bigT[i] -= dt;
                HunterAction act = f.IsMonster ? HunterAction.Idle : f.Body.Action;
                bool roll = act == HunterAction.Roll, dash = act == HunterAction.Dash || (act == HunterAction.Pounce && !f.Body.PounceLanded);
                bool charge = f.IsMonster && f.Monster.Phase == MonsterPhase.Act && f.Monster.Attack != null && f.Monster.Attack.Move == MonsterMove.Charge;
                _ghostT[i] -= dt;
                if (!roll && !dash && !charge) continue;
                Vector3 c = CenterOf(s), fwd = ForwardOf(s);
                Color tone = roll ? Azure : GlowOf(s);
                if (_ghosts != null && _ghostT[i] <= 0f)
                {
                    _ghostT[i] = roll ? 0.055f : 0.075f;
                    _ghosts.Stamp(BodyOf(s), GlowFx.Hdr(tone, roll ? 0.42f : 0.3f), roll ? 0.34f : 0.26f);
                }
                for (int n = MoveFx.Rate(ref _dashAcc[i], 60f, dt); n > 0; n--)   // vệt gió hai bên hông
                {
                    Vector3 p = c + MoveFx.Jitter(0.42f);
                    _g.Emit(new Glow { Pos = p, Vel = -fwd * Random.Range(1.5f, 3.5f), Color = GlowFx.Hdr(tone, 0.7f), EndColor = GlowFx.Hdr(tone, 0.2f), Size = 0.05f, EndSize = 0.01f, Life = 0.24f, Shape = GlowShape.Streak, Facing = GlowFacing.Velocity, Stretch = 9f });
                }
            }
            FoeTick(dt);
            bool parry = Sim.Parryable(_me);
            if (parry && !_wasParry) ParryGlint();
            _wasParry = parry;
        }

        /// <summary>Đòn đối thủ vừa loé vàng: sao vàng trên đầu + vòng vàng khép lại quanh nó — đúng lúc phải chạm.</summary>
        private void ParryGlint()
        {
            Side foe = _sides[1 - _me];
            Vector3 c = CenterOf(foe);
            float h = foe.Mon != null ? foe.Mon.Height * 0.6f : 0.6f, r = ReticleOf(foe);
            MoveFx.CamAxes(out Vector3 u, out Vector3 v, out Vector3 fwd);
            for (int i = 0; i < 3; i++)
                _g.Arc(new ArcGlow
                {
                    Center = c - fwd * (r + 0.25f), U = u, V = v, Radius = r * 1.9f, Grow = -r * 0.85f, From = i * 120f - 62f, To = i * 120f + 62f, Width = 0.1f, Sweep = 0.02f, Life = 0.22f,
                    Color = GlowFx.Hdr(ParryGold, 1.7f), EndColor = GlowFx.Hdr(ParryGold, 0.8f), Opacity = 0.5f, Shape = GlowShape.Streak,
                });
            _g.Emit(new Glow { Pos = c + Vector3.up * h, Color = GlowFx.Hdr(ParryGold, 1.5f), EndColor = ParryGold, Size = 0.4f, EndSize = 2f, Life = 0.24f, Shape = GlowShape.Star, Spin = 200f });
            _arena.Light(c, ParryGold, 5f, 0.35f, 1.2f);
            _arena.Runes(ParryGold, 0.8f, 0.7f, 0.4f);
        }

        // ================================================================== sự kiện

        /// <summary>
        /// Trúng đòn: `dir` = hướng đòn bay (từ bên đánh sang bên chịu). Lõi sáng nhỏ + tắt nhanh, còn lại toả ra ngoài: lúc nào cũng phải thấy 2 bé.
        /// Chiêu trúng nhiều nhịp thì lớp lớn (vành, sóng, đèn, bụi) có giờ nghỉ, không chồng lên nhau.
        /// </summary>
        private void Impact(int victim, Vector3 at, Vector3 dir, Color tone, bool heavy, bool crit)
        {
            float k = crit ? 1.3f : heavy ? 1f : 0.7f;
            _g.Emit(new Glow { Pos = at, Color = GlowFx.Hdr(Color.white, 1.8f), EndColor = GlowFx.Hdr(tone, 0.8f), Size = 0.35f * k, EndSize = 1.2f * k, Life = 0.12f, Shape = GlowShape.Star, Angle = Random.Range(0f, 90f), Spin = 120f });
            for (int i = 0; i < (crit ? 13 : heavy ? 8 : 4); i++)
            {
                Vector3 v = (dir * 1.1f + Vector3.up * 0.25f + MoveFx.Jitter(0.75f)).normalized * Random.Range(3.5f, 9.5f) * k;
                _g.Emit(new Glow { Pos = at, Vel = v, Color = i % 3 == 0 ? GlowFx.Hdr(Color.white, 2.2f) : tone, EndColor = GlowFx.Hdr(tone, 0.4f), Size = 0.075f, EndSize = 0.01f, Life = Random.Range(0.18f, 0.36f), Drag = 4f, Gravity = 3f, Shape = GlowShape.Spark, Facing = GlowFacing.Velocity, Stretch = 6f });
            }
            if (!heavy && !crit || victim >= 0 && _bigT[victim] > (crit ? 0.2f : 0f)) return;
            if (victim >= 0) _bigT[victim] = 0.4f;
            _g.Emit(new Glow { Pos = at, Color = GlowFx.Hdr(tone, 0.55f), EndColor = GlowFx.Hdr(tone, 0.12f), Size = 0.6f, EndSize = 2.3f * k, Life = 0.24f, Shape = GlowShape.Shock, Angle = Random.Range(0f, 360f) });
            Vector3 foot = new Vector3(at.x, _root.position.y, at.z);
            _arena.Dust(foot, crit ? 2f : 1.4f, crit ? 11 : 7);
            _arena.Wave(foot, tone, crit ? 5.4f : 3.4f, crit ? 0.55f : 0.42f, crit ? 1.2f : 0.75f, 0.45f);
            _arena.Light(at + Vector3.up * 0.4f, tone, crit ? 6f : 4.4f, 0.32f, crit ? 1.9f : 1.2f);
            _arena.Bits(foot, dir, crit ? 14 : 7, crit ? 1.15f : 0.85f);
            if (!crit) return;
            _arena.Crack(foot, tone, 2f);
            Kick?.Invoke(-1.8f);
        }

        private void ArenaEvent(DuelEvent e)
        {
            if (e.Side < 0)
            {
                ArenaHazard(e);
                return;
            }
            int side = e.Side == 1 ? 1 : 0;
            Side s = _sides[side], other = _sides[1 - side];
            DuelFighter f = Sim.Fighters[side];
            Vector3 c = CenterOf(s), feet = FeetOf(s), toOther = CenterOf(other) - c;
            toOther.y = 0f;
            toOther = toOther.sqrMagnitude > 0.01f ? toOther.normalized : ForwardOf(s);
            Color tone = GlowOf(s);
            switch (e.Kind)
            {
                case HuntEventKind.Hit:
                {
                    var look = (HuntLook)e.Value;
                    bool light = !f.IsMonster && (look == HuntLook.Bite || look == HuntLook.Swipe || look == HuntLook.Peck);
                    Vector3 at = e.Target < 0 ? W(e.X, e.Y, 0.5f) : CenterOf(_sides[e.Target == 1 ? 1 : 0]);
                    bool open = (e.Tag & (HuntHitTag.Open | HuntHitTag.Counter)) != 0;
                    Color hot = f.IsMonster ? Crimson : open ? Gold : s.Pal.Core;
                    int victim = e.Target < 0 ? -1 : e.Target == 1 ? 1 : 0;
                    if ((e.Crit || open) && victim >= 0 && _bigT[victim] <= 0.2f) _ghosts?.Stamp(BodyOf(_sides[victim]), GlowFx.Hdr(Color.white, 0.6f), 0.13f);
                    Impact(victim, at - toOther * 0.2f, toOther, hot, !light || open, e.Crit);
                    if (e.Crit || open) _arena.Cheer(0.8f);
                    break;
                }
                case HuntEventKind.PetHurt:
                    if (e.Value != 1) break;
                    _arena.Light(c, Crimson, 5f, 0.35f, 1.1f);
                    if (side == _me) _g.Veil(0.18f, new Color(0.35f, 0f, 0.02f));
                    break;
                case HuntEventKind.Skill:
                    Gather(c, tone, s.Pal.Core, 16, 1.7f);
                    _arena.Runes(tone, 0.8f, 0.9f, 1f);
                    _arena.Wave(feet, tone, 5.5f, 0.6f, 1f, 0.6f);
                    _arena.Light(c, tone, 6f, 0.55f, 1.4f);
                    _arena.Bits(feet, Vector3.zero, 5, 0.7f);
                    if (side == _me) Kick?.Invoke(-1.5f);
                    break;
                case HuntEventKind.Ultimate:
                    Gather(c, tone, s.Pal.Core, 34, 3.4f);
                    _arena.Mood(tone, 0.72f, 0.62f, 1.15f);
                    _arena.Runes(tone, 1f, 2.4f, 2f);
                    _arena.Wave(feet, tone, 12f, 1f, 1.7f, 1.1f);
                    _arena.Wave(feet, s.Pal.Core, 9f, 0.9f, 1f, 0.5f, 0.22f);
                    _arena.Light(c + Vector3.up * 0.5f, tone, 9f, 1f, 2.2f);
                    _arena.Pillars(GlowFx.Hdr(tone, 0.9f), 4.6f, 0.75f, 0.045f);
                    _arena.Flare(1.2f);
                    _arena.Dust(feet, 2.4f, 16);
                    Rising(feet, tone, 18);
                    _arena.Cheer(1.2f);
                    Kick?.Invoke(-6f);
                    break;
                case HuntEventKind.Defend:
                    _arena.Wave(feet, tone, 3.2f, 0.45f, 0.8f, 0.5f);
                    _arena.Light(c, tone, 4.6f, 0.6f, 1.2f);
                    _arena.Runes(tone, 0.7f, 0.5f, 0.8f);
                    Rising(feet, tone, 8);
                    break;
                case HuntEventKind.Shielded:
                    ShieldArc(c, toOther, tone, 1.05f, 0.3f);
                    _arena.Light(c, tone, 4f, 0.25f, 1f);
                    break;
                case HuntEventKind.Roll:
                    _ghostT[side] = 0f;
                    _arena.Dust(feet, 0.9f, 6);
                    _arena.Bits(feet, -ForwardOf(s), 4, 0.6f);
                    break;
                case HuntEventKind.PerfectDodge:
                    PerfectDodgeFx(s, side == _me, feet, c);
                    _arena.Cheer(0.9f);
                    break;
                case HuntEventKind.Dodged:
                    _ghosts?.Stamp(BodyOf(s), GlowFx.Hdr(Azure, 0.5f), 0.4f, default, -toOther * 1.2f);
                    break;
                case HuntEventKind.Parry:
                    ParryFx(s, c, feet, toOther);
                    _arena.Cheer();
                    break;
                case HuntEventKind.Staggered:   // phá thế
                    _arena.Wave(feet, Gold, 7f, 0.7f, 1.4f, 0.7f);
                    _arena.Light(c, Gold, 7f, 0.6f, 2f);
                    _arena.Crack(feet, Gold, 3f, 1.6f);
                    _arena.Bits(feet, Vector3.zero, 16, 1.2f);
                    _arena.Dust(feet, 2.2f, 14);
                    Kick?.Invoke(-3f);
                    break;
                case HuntEventKind.BossPhase:
                    RageFx(feet, c, 0.75f, 13f, true);
                    break;
                case HuntEventKind.Enrage:
                    RageFx(feet, c, 1f, 9f, false);
                    break;
                case HuntEventKind.Shift:   // đổi hệ (đọc màu hệ mới)
                {
                    Color n = ElementPalette.Of((BattleElement)e.Value).Main;
                    _arena.Mood(n, 0.5f, 0.6f, 0.9f);
                    _arena.Runes(n, 1f, 1.8f, 2.4f);
                    _arena.Wave(feet, n, 11f, 0.9f, 1.4f, 0.9f);
                    _arena.Pillars(n, 3.6f, 0.7f, 0.04f, 2);
                    break;
                }
                case HuntEventKind.Summon:
                    _arena.Wave(feet, ElementPalette.Shadow.Edge, 6f, 0.7f, 1.1f, 0.6f);
                    _arena.Runes(ElementPalette.Shadow.Edge, 0.9f, 1f, 1f);
                    break;
                case HuntEventKind.Spawn:
                    _arena.Pillar(Ground(e.X, e.Y), ElementPalette.Shadow.Edge, 2.4f, 0.6f, 0.5f);
                    break;
                case HuntEventKind.Telegraph:
                    if (e.Value == (int)MonsterMove.Burst) BraceStart(feet, c);
                    break;
                case HuntEventKind.Slam:
                {
                    Vector3 at = Ground(e.X, e.Y);
                    float r = Mathf.Max(0.8f, e.Amount);
                    if (e.Value == (int)MonsterMove.Burst)
                    {
                        BurstFx(at, r);
                        break;
                    }
                    bool leap = e.Value == (int)MonsterMove.Leap;
                    _arena.Wave(at, Crimson, r * 2.4f, 0.45f, leap ? 1.4f : 0.8f, 0.45f);
                    _arena.Light(at + Vector3.up * 0.5f, Crimson, 5f, 0.3f, leap ? 1.7f : 1f);
                    _arena.Bits(at, Vector3.zero, leap ? 16 : 6, leap ? 1.2f : 0.8f);
                    _arena.Dust(at, r * 1.2f, leap ? 16 : 8);
                    if (leap) _arena.Crack(at, Crimson, r * 2.2f, 1.4f);
                    break;
                }
                case HuntEventKind.Attack:
                    if (e.Value != (int)MonsterMove.Smash) break;
                    _arena.Bits(Ground(e.X, e.Y), toOther, 7);
                    _arena.Wave(Ground(e.X, e.Y), Crimson, 3f, 0.4f, 0.7f, 0.4f);
                    break;
                case HuntEventKind.Strike:
                    _arena.Light(W(e.X, e.Y, 0.6f), tone, 5f, 0.35f, 1.5f);
                    _arena.Wave(Ground(e.X, e.Y), tone, Mathf.Max(2f, e.Amount * 2f), 0.45f, 0.9f, 0.45f);
                    _arena.Bits(Ground(e.X, e.Y), Vector3.zero, 9);
                    break;
                case HuntEventKind.Healed:
                    _arena.Light(c, ElementPalette.Heal.Main, 4f, 0.6f, 1f);
                    _arena.Wave(feet, ElementPalette.Heal.Main, 2.6f, 0.6f, 0.6f, 0.5f);
                    break;
                case HuntEventKind.RageFull:
                    if (side != _me) break;
                    _arena.Light(c, ElementPalette.Rage.Main, 6f, 0.8f, 1.5f);
                    _arena.Wave(feet, ElementPalette.Rage.Main, 5f, 0.7f, 1f, 0.6f);
                    _arena.Runes(ElementPalette.Rage.Main, 0.7f, 0.7f, 1.2f);
                    Rising(feet, ElementPalette.Rage.Main, 14);
                    break;
                case HuntEventKind.Kill:
                    if (e.Target >= 0) KnockOut(e.Target == 1 ? 1 : 0);
                    break;
            }
        }

        /// <summary>Chiêu chờ rơi vừa nổ xuống (DuelFx.DrawStrikes gọi): đá sáng màu hệ, mảnh văng theo cỡ vùng.</summary>
        private void ArenaBlast(DuelStrike s)
        {
            HuntZone z = s.Zone;
            Color tone = GlowOf(_sides[s.Owner]);
            bool ult = s.Skill != null && s.Skill == Sim.Fighters[s.Owner].UltimateDef;
            var dir = new Vector3(z.DirX, 0f, z.DirY);
            Vector3 at = Ground(z.X, z.Y) + (z.Shape == ZoneShape.Line ? dir * (z.Length * 0.5f) : Vector3.zero);
            float r = z.Shape == ZoneShape.Line ? z.Length * 0.6f : Mathf.Max(1f, z.Radius);
            _arena.Wave(at, tone, r * (ult ? 3f : 2.2f), ult ? 0.7f : 0.5f, ult ? 1.7f : 1.1f, ult ? 0.8f : 0.5f);
            _arena.Light(at + Vector3.up * 0.6f, tone, r * 1.6f + 3f, ult ? 0.6f : 0.4f, ult ? 2.4f : 1.6f);
            _arena.Bits(at, Vector3.zero, ult ? 22 : 10, ult ? 1.35f : 1f);
            _arena.Dust(at, r * 0.9f, ult ? 18 : 10);
            if (!ult) return;
            _arena.Crack(at, tone, r * 2.1f, 1.8f);
            _arena.Flash(0.15f);
            Kick?.Invoke(-2.5f);
        }

        private void ArenaHazard(DuelEvent e)
        {
            if (e.Kind != HuntEventKind.Hazard) return;
            var kind = (DuelHazard)e.Value;
            Vector3 at = Ground(e.X, e.Y);
            Color tone = HazardColor(kind);
            switch (kind)
            {
                case DuelHazard.Lightning:
                    _arena.Bolt(at + new Vector3(Random.Range(-1.4f, 1.4f), 8f, Random.Range(-1.4f, 1.4f)), at, BoltC, 0.3f, 0.26f);
                    _arena.Flash(1f);
                    _arena.Light(at + Vector3.up * 0.8f, BoltC, 9f, 0.4f, 2.4f);
                    _arena.Wave(at, BoltC, Mathf.Max(3f, e.Amount * 3.2f), 0.45f, 1.5f, 0.5f);
                    _arena.Crack(at, BoltC, e.Amount * 2.2f, 1.5f);
                    _arena.Bits(at, Vector3.zero, 14, 1.2f);
                    break;
                case DuelHazard.Lava:
                    _arena.Light(at + Vector3.up * 0.5f, tone, 6f, 0.7f, 1.8f);
                    _arena.Wave(at, tone, e.Amount * 2.6f, 0.6f, 1.1f, 0.6f);
                    _arena.Bits(at, Vector3.zero, 14, 1.25f);
                    _arena.Flare(0.5f);
                    break;
                case DuelHazard.Spores:
                case DuelHazard.Quicksand:
                    _arena.Light(at + Vector3.up * 0.5f, tone, 4f, 0.6f, 1f);
                    _arena.Bits(at, Vector3.zero, 9);
                    break;
                case DuelHazard.Wind:
                {
                    var dir = new Vector3(e.X, 0f, e.Y);
                    for (int i = 0; i < 5; i++) _arena.Bits(_root.position + MoveFx.Jitter(3.5f) - dir * 2f, dir * 2.6f, 4, 1.3f);
                    break;
                }
                case DuelHazard.Crystals:
                    _arena.Light(W(e.X, e.Y, 0.6f), tone, 4f, 0.3f, 1.2f);
                    break;
            }
        }

        // ================================================================== từng cảnh

        /// <summary>Hạt sáng bị hút về `c`.</summary>
        private void Gather(Vector3 c, Color tone, Color core, int n, float r)
        {
            for (int i = 0; i < n; i++)
            {
                Vector3 off = GlowFx.RandomDirection() * (r * Random.Range(0.7f, 1.2f));
                off.y = Mathf.Abs(off.y) * 0.8f;
                float life = Random.Range(0.2f, 0.36f);
                _g.Emit(new Glow { Pos = c + off, Vel = -off / life, Color = GlowFx.Hdr(tone, 0.8f), EndColor = core, Size = 0.09f, EndSize = 0.03f, Life = life, Shape = GlowShape.Streak, Facing = GlowFacing.Velocity, Stretch = 6f, FadeIn = 0.3f });
            }
        }

        /// <summary>Hạt sáng bốc lên quanh chân.</summary>
        private void Rising(Vector3 feet, Color tone, int n)
        {
            for (int i = 0; i < n; i++)
            {
                float a = Random.value * 2f * Mathf.PI, r = Random.Range(0.4f, 1.3f);
                _g.Emit(new Glow { Pos = feet + new Vector3(Mathf.Cos(a) * r, 0.05f, Mathf.Sin(a) * r), Vel = Vector3.up * Random.Range(1.6f, 4.4f), Color = tone, EndColor = GlowFx.Hdr(tone, 0.4f), Size = 0.1f, EndSize = 0.015f, Life = Random.Range(0.5f, 1f), Drag = 1.2f, Shape = i % 4 == 0 ? GlowShape.Star : GlowShape.Dot });
            }
        }

        /// <summary>Mặt khiên cong giữa `c` và hướng `dir`.</summary>
        private void ShieldArc(Vector3 c, Vector3 dir, Color tone, float radius, float life)
        {
            Vector3 side = new Vector3(-dir.z, 0f, dir.x);
            for (int k = 0; k < 3; k++)
                _g.Arc(new ArcGlow { Center = c + Vector3.up * (k * 0.3f - 0.28f), U = dir, V = side, Radius = radius * (1f - 0.1f * Mathf.Abs(k - 1)), From = -62f + k * 6f, To = 62f - k * 6f, Width = 0.34f, Sweep = 0.05f, Life = life, Color = tone, EndColor = GlowFx.Hdr(tone, 0.5f), Grow = 0.18f, Opacity = 0.1f });
            Vector3 at = c + dir * radius;
            _g.Flash(at, GlowFx.Hdr(tone, 0.8f), 0.6f, 0.1f);
            for (int i = 0; i < 9; i++)
                _g.Emit(new Glow { Pos = at + MoveFx.Jitter(0.3f), Vel = (dir * 0.7f + MoveFx.Jitter(1f)).normalized * Random.Range(2.5f, 6f), Color = tone, EndColor = GlowFx.Hdr(tone, 0.4f), Size = 0.06f, EndSize = 0.01f, Life = 0.32f, Drag = 3.5f, Gravity = 5f, Shape = GlowShape.Spark, Facing = GlowFacing.Velocity, Stretch = 5f });
        }

        /// <summary>Đỡ trúng lúc loé vàng: khiên cung, tia bắn 2 phía, sóng vàng chạy hết sân.</summary>
        private void ParryFx(Side s, Vector3 c, Vector3 feet, Vector3 dir)
        {
            ShieldArc(c, dir, ParryGold, 1.15f, 0.42f);
            Vector3 mid = c + dir * 1f;
            _g.Emit(new Glow { Pos = mid, Color = GlowFx.Hdr(Color.white, 2.2f), EndColor = GlowFx.Hdr(ParryGold, 0.7f), Size = 0.6f, EndSize = 2.7f, Life = 0.18f, Shape = GlowShape.Star, Angle = 20f, Spin = 90f });
            for (int i = 0; i < 26; i++)
            {
                Vector3 across = new Vector3(-dir.z, 0f, dir.x) * (i % 2 == 0 ? 1f : -1f);
                Vector3 v = (across * Random.Range(0.5f, 1.4f) + Vector3.up * Random.Range(0f, 1f) + dir * Random.Range(-0.3f, 0.7f)).normalized * Random.Range(4f, 11f);
                _g.Emit(new Glow { Pos = mid, Vel = v, Color = ParryGold, EndColor = new Color(1.6f, 0.6f, 0.1f), Size = 0.085f, EndSize = 0.01f, Life = Random.Range(0.25f, 0.55f), Drag = 3.2f, Gravity = 6f, Shape = GlowShape.Spark, Facing = GlowFacing.Velocity, Stretch = 6f });
            }
            _arena.Wave(feet, ParryGold, 9f, 0.75f, 1.8f, 0.8f);
            _arena.Light(mid, ParryGold, 7.5f, 0.55f, 2.6f);
            _arena.Runes(ParryGold, 0.95f, 1.5f, 0.9f);
            _arena.Dust(feet, 1.8f, 12);
            _ghosts?.Stamp(BodyOf(s), GlowFx.Hdr(ParryGold, 0.75f), 0.4f, default, default, 0.22f);
            Kick?.Invoke(-3.5f);
        }

        /// <summary>Né chuẩn: thời gian như chậm lại — sân ngả xanh, vòng đồng hồ dưới chân, 3 bóng tách ra 3 phía.</summary>
        private void PerfectDodgeFx(Side s, bool mine, Vector3 feet, Vector3 c)
        {
            if (mine) _arena.Mood(Azure, 0.55f, 0.6f, 0.5f);
            _arena.Wave(feet, Azure, 9f, 0.95f, 1.3f, 0.9f);
            _arena.Runes(Azure, 0.95f, 1.4f, 1f);
            _arena.Light(c, Azure, 6f, 0.6f, 1.6f);
            _g.Emit(new Glow { Pos = feet + Vector3.up * 0.05f, Color = Azure, EndColor = GlowFx.Hdr(Azure, 0.4f), Size = 1f, EndSize = 4.4f, Life = 0.7f, Shape = GlowShape.Rune, Facing = GlowFacing.Ground, Spin = -160f });
            Vector3 fwd = ForwardOf(s), side = new Vector3(fwd.z, 0f, -fwd.x);
            if (_ghosts != null)
                for (int k = -1; k <= 1; k++)
                    _ghosts.Stamp(BodyOf(s), GlowFx.Hdr(Azure, k == 0 ? 0.7f : 0.5f), 0.65f, side * (k * 0.35f), side * (k * 1.5f) - fwd * 0.6f, 0.12f);
            Rising(feet, Azure, 12);
            if (mine) Kick?.Invoke(-2.5f);
        }

        /// <summary>Trùm gầm (giai đoạn 2) / nổi giận: sân ngả đỏ tới hết trận, lửa bùng, đá quanh sân bật tung.</summary>
        private void RageFx(Vector3 feet, Vector3 c, float level, float reach, bool phase)
        {
            _arena.Rage(level);
            _arena.Flare(1.6f);
            _arena.Wave(feet, Crimson, reach, 1f, 1.9f, 1.2f);
            _arena.Wave(feet, Crimson, reach * 0.8f, 1f, 1.1f, 0.6f, 0.25f);
            _arena.Runes(Crimson, 1f, 2.2f, 2f);
            _arena.Light(c, Crimson, 9f, 0.9f, 2.2f);
            _arena.Flash(0.2f);
            _arena.Dust(feet, 3f, 20);
            Rising(feet, Crimson, 20);
            if (phase)
            {
                _arena.Pillars(GlowFx.Hdr(Crimson, 0.8f), 4.2f, 0.8f, 0.05f);
                for (int k = 0; k < 8; k += 2) _arena.Bits(_arena.Node(k), Vector3.zero, 5, 1.2f);
            }
            Kick?.Invoke(4f);
        }

        /// <summary>Hạ gục: chớp trắng, tia toả tròn, vết nứt lớn; bé nhiễm bóng thì bóng tối bốc khỏi người, quái thì tan thành mảnh sáng.</summary>
        private void KnockOut(int loser)
        {
            Side s = _sides[loser];
            Vector3 c = CenterOf(s), feet = FeetOf(s);
            Color tone = loser == _me ? new Color(0.9f, 1.1f, 1.7f) : Gold;
            _g.Emit(new Glow { Pos = c, Color = GlowFx.Hdr(Color.white, 2.2f), EndColor = GlowFx.Hdr(tone, 0.6f), Size = 0.8f, EndSize = 3.6f, Life = 0.26f, Shape = GlowShape.Star, Angle = 15f, Spin = 60f });
            _g.Emit(new Glow { Pos = c, Color = GlowFx.Hdr(tone, 0.55f), EndColor = GlowFx.Hdr(tone, 0.08f), Size = 0.8f, EndSize = 5f, Life = 0.5f, Shape = GlowShape.Shock });
            for (int i = 0; i < 22; i++)
            {
                float a = (i + Random.value * 0.5f) / 22f * 2f * Mathf.PI;
                Vector3 d = new Vector3(Mathf.Cos(a), Random.Range(-0.1f, 0.5f), Mathf.Sin(a));
                _g.Emit(new Glow { Pos = c, Vel = d * Random.Range(6f, 12f), Color = GlowFx.Hdr(Color.white, 2f), EndColor = tone, Size = 0.1f, EndSize = 0.01f, Life = Random.Range(0.35f, 0.6f), Drag = 3.4f, Shape = GlowShape.Streak, Facing = GlowFacing.Velocity, Stretch = 8f });
            }
            _arena.Wave(feet, tone, 11f, 0.95f, 1.6f, 1f);
            _arena.Light(c, tone, 8f, 0.7f, 2.4f);
            _arena.Crack(feet, tone, 3.6f, 2.2f);
            _arena.Bits(feet, Vector3.zero, 22, 1.3f);
            _arena.Dust(feet, 2.8f, 18);
            _arena.Flash(0.2f);
            _arena.Cheer(1.3f);
            _arena.Drum(1.3f);
            Kick?.Invoke(-5f);
            if (loser == _me) return;
            _arena.Calm();
            float h = s.Mon != null ? s.Mon.Height : 1f;
            if (s.Villain)   // bóng tối rời khỏi bé
            {
                for (int i = 0; i < 26; i++)
                    _g.Emit(new Glow { Pos = c + MoveFx.Jitter(0.45f), Vel = new Vector3(Random.Range(-0.8f, 0.8f), Random.Range(1.4f, 4.2f), Random.Range(-0.8f, 0.8f)), Color = new Color(0.42f, 0.12f, 0.72f), EndColor = new Color(0.06f, 0.02f, 0.1f), Size = 0.4f, EndSize = 1.1f, Life = Random.Range(0.8f, 1.5f), Drag = 1.1f, Shape = GlowShape.Smoke, Angle = Random.Range(0f, 360f), Spin = Random.Range(-90f, 90f), Opacity = 0.6f });
                _g.Beam(feet, feet + Vector3.up * 5f, GlowFx.Hdr(ElementPalette.Shadow.Main, 0.9f), 1.4f, 0.8f, 0.2f);
            }
            for (int i = 0; i < 24; i++)   // mảnh sáng bốc lên rồi tan
                _g.Emit(new Glow { Pos = feet + new Vector3(Random.Range(-0.45f, 0.45f), Random.Range(0.1f, h), Random.Range(-0.45f, 0.45f)), Vel = MoveFx.Jitter(1.2f) + Vector3.up * Random.Range(0.8f, 2.6f), Color = i % 2 == 0 ? Gold : s.Pal.Core, EndColor = GlowFx.Hdr(s.Pal.Main, 0.5f), Size = 0.16f, EndSize = 0.03f, Life = Random.Range(0.8f, 1.5f), Drag = 1f, Gravity = -0.6f, Shape = GlowShape.Shard, Angle = Random.Range(0f, 360f), Spin = Random.Range(-300f, 300f), FadeIn = 0.1f });
        }

        // ================================================================== ra trận / thắng / thua (DuelSceneArena gọi)

        /// <summary>Bé bên `side` đáp xuống sân: cột sáng màu hệ, vành bụi, sóng.</summary>
        public void LandHero(int side)
        {
            Side s = _sides[side];
            Vector3 feet = FeetOf(s);
            feet.y = _root.position.y;
            Color tone = GlowOf(s);
            _arena.Pillar(feet, s.Pal.Core, 6.5f, 0.6f, 1.1f);
            _g.Flash(feet + Vector3.up * 0.3f, GlowFx.Hdr(s.Pal.Core, 0.55f), 1.8f, 0.18f);
            _arena.Wave(feet, tone, 6f, 0.7f, 1.4f, 0.7f);
            _arena.Light(feet + Vector3.up * 0.8f, tone, 6f, 0.7f, 1.8f);
            _arena.Dust(feet, 2f, 14);
            _arena.Bits(feet, Vector3.zero, 10);
            Rising(feet, tone, 12);
            Shake?.Invoke(0.06f);
            Sfx.Play(SoundId.HitHeavy, 0.35f, 0.9f);
        }

        /// <summary>Đối thủ sắp hiện: khói bóng xoáy vào chỗ đứng (gọi mỗi khung hình, k 0..1).</summary>
        public void Brew(float k, float dt, ref float acc)
        {
            Side s = _sides[1 - _me];
            Vector3 feet = FeetOf(s);
            feet.y = _root.position.y;
            float big = s.Boss ? 1.7f : 1f;
            _g.Draw(new Glow { Pos = feet + Vector3.up * 0.04f, Size = (1f + 2f * k) * big, Color = GlowFx.Hdr(s.Boss ? Crimson : ElementPalette.Shadow.Edge, 0.35f + 0.7f * k), Shape = GlowShape.Rune, Facing = GlowFacing.Ground, Angle = _clock * 160f });
            for (int n = MoveFx.Rate(ref acc, 60f, dt); n > 0; n--)
            {
                float a = Random.value * 2f * Mathf.PI, r = Random.Range(1.1f, 2.2f) * big;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                _g.Emit(new Glow { Pos = feet + d * r + Vector3.up * Random.Range(0.1f, 0.5f), Vel = -d * (r / 0.5f) + new Vector3(-d.z, 0f, d.x) * 2.4f + Vector3.up * Random.Range(0.3f, 1.5f), Color = new Color(0.34f, 0.1f, 0.58f), EndColor = new Color(0.05f, 0.02f, 0.09f), Size = 0.55f * big, EndSize = 0.2f, Life = 0.5f, Shape = GlowShape.Smoke, Angle = Random.Range(0f, 360f), Spin = 200f, Opacity = 0.6f, FadeIn = 0.3f });
            }
        }

        /// <summary>Đối thủ hiện hình: bóng nổ tung, sóng đỏ (trùm: rung sân, lửa bùng, cột đỏ).</summary>
        public void Appear()
        {
            Side s = _sides[1 - _me];
            Vector3 c = CenterOf(s), feet = FeetOf(s);
            feet.y = _root.position.y;
            bool boss = s.Boss;
            _thornT = 1.1f;   // hiện hình với gai dựng đứng, rồi xếp xuống
            Color tone = boss ? Crimson : s.Mon != null ? _arena.Glow : ElementPalette.Shadow.Edge;
            for (int i = 0; i < (boss ? 30 : 18); i++)
            {
                Vector3 d = GlowFx.RandomDirection();
                d.y = Mathf.Abs(d.y);
                _g.Emit(new Glow { Pos = c, Vel = d * Random.Range(2f, boss ? 7f : 4.5f), Color = new Color(0.4f, 0.12f, 0.66f), EndColor = new Color(0.05f, 0.02f, 0.09f), Size = 0.5f, EndSize = boss ? 1.7f : 1.1f, Life = Random.Range(0.5f, 0.9f), Drag = 3f, Shape = GlowShape.Smoke, Angle = Random.Range(0f, 360f), Spin = 60f, Opacity = 0.55f });
            }
            _g.Burst(c, tone, boss ? 24 : 12, 6f, 0.07f, 0.5f, GlowFx.Hdr(tone, 0.4f), 3f, 2.5f, true);
            _g.Flash(c, GlowFx.Hdr(tone, 0.6f), boss ? 3f : 1.8f, 0.18f);
            _arena.Wave(feet, tone, boss ? 12f : 6f, boss ? 1f : 0.7f, boss ? 1.9f : 1.2f, boss ? 1.1f : 0.6f);
            _arena.Light(c, tone, boss ? 9f : 6f, 0.7f, boss ? 2.3f : 1.5f);
            _arena.Dust(feet, boss ? 3f : 1.8f, boss ? 20 : 12);
            _arena.Bits(feet, Vector3.zero, boss ? 18 : 8, boss ? 1.25f : 0.9f);
            if (boss)
            {
                _arena.Crack(feet, Crimson, 3.6f, 2.4f);
                _arena.Flare(1.4f);
                _arena.Runes(Crimson, 1f, 1.6f, 1.3f);
                _arena.Pillars(GlowFx.Hdr(Crimson, 0.7f), 3.6f, 0.7f, 0.03f, 2);
            }
            Shake?.Invoke(boss ? 0.22f : 0.06f);
            Sfx.Play(boss ? SoundId.Boom : SoundId.DarkWhoosh, boss ? 0.6f : 0.45f, boss ? 0.7f : 1f);
            if (boss) Sfx.Play(SoundId.Rumble, 0.6f);
        }

        /// <summary>Ấn giữa sân thức dậy: màu của chủ đề chạy từ tâm ra, mảnh chủ đề bốc lên ở 8 nút.</summary>
        public void Wake()
        {
            Vector3 c = _root.position;
            _arena.Ignite();
            _arena.Wave(c, _arena.Glow, 9f, 1f, 1.3f, 1f);
            _arena.Runes(_arena.Glow, 0.4f, 1.2f, 1f);
            for (int k = 0; k < 8; k++) _arena.Bits(_arena.Node(k), Vector3.zero, 3, 0.8f);
            Sfx.Play(SoundId.Chime, 0.25f, 0.7f);
        }

        /// <summary>1 nhịp đếm 3 · 2 · 1: ấn sáng dần từ giữa ra, sóng vàng mạnh dần, cột sáng ở nút.</summary>
        public void Beat(int n)
        {
            float k = 1f - (n - 1) / 3f;   // 3 → 0,33; 2 → 0,67; 1 → 1
            Vector3 c = _root.position;
            _arena.Wave(c, Gold, 6.5f, 0.6f, 0.6f + 0.6f * k, 0.6f);
            _arena.Runes(Gold, 0.55f, 0.4f + 0.7f * k, 0.6f);
            _arena.Light(c + Vector3.up * 1.2f, Gold, 7f, 0.5f, 0.5f + 0.5f * k);
            for (int i = 3 - n; i < 8; i += 3) _arena.Pillar(_arena.Node(i), GlowFx.Hdr(Gold, 0.55f), 2.2f + 1.2f * k, 0.5f, 0.42f);
        }

        /// <summary>"ĐÁNH!": sóng vàng chạy hết sân, 8 cột bật, lửa bùng.</summary>
        public void Begin()
        {
            Vector3 c = _root.position;
            _arena.Ignite();
            _arena.Wave(c, Gold, 14f, 1f, 1.9f, 1.2f);
            _arena.Runes(Gold, 0.8f, 1.6f, 1f);
            _arena.Light(c + Vector3.up, Gold, 9f, 0.6f, 2f);
            _arena.Pillars(GlowFx.Hdr(Gold, 0.6f), 3.6f, 0.55f, 0f);
            _arena.Flare(0.9f);
            _arena.Dust(c, 3f, 18);
            Kick?.Invoke(-4.5f);
        }

        /// <summary>Đối thủ thua tan thành bụi sáng: thân loé vàng bốc lên, khói bóng tản ra, mảnh sao bay cao (rồi chảy vào cổng ở <see cref="Victory"/>).</summary>
        public void Dissolve()
        {
            Side s = _sides[1 - _me];
            Vector3 c = CenterOf(s), feet = FeetOf(s);
            _ghosts?.Stamp(BodyOf(s), GlowFx.Hdr(Gold, 0.5f), 0.75f, default, Vector3.up * 0.9f, 0.3f);
            for (int i = 0; i < 9; i++)
                _g.Emit(new Glow { Pos = c + MoveFx.Jitter(0.4f), Vel = MoveFx.Jitter(0.9f) + Vector3.up * 0.7f, Color = new Color(0.3f, 0.16f, 0.5f), EndColor = new Color(0.08f, 0.04f, 0.14f), Size = 0.5f, EndSize = 1.3f, Life = Random.Range(0.55f, 0.9f), Drag = 1.6f, Shape = GlowShape.Smoke, Angle = Random.Range(0f, 360f), Spin = Random.Range(-70f, 70f), Opacity = 0.5f });
            for (int i = 0; i < 26; i++)
                _g.Emit(new Glow { Pos = c + MoveFx.Jitter(0.5f), Vel = MoveFx.Jitter(0.8f) + Vector3.up * Random.Range(0.8f, 2.6f), Color = Gold, EndColor = GlowFx.Hdr(s.Pal.Main, 0.5f), Size = 0.14f, EndSize = 0.03f, Life = Random.Range(0.6f, 1.2f), Drag = 1.2f, Gravity = -0.5f, Shape = i % 3 == 0 ? GlowShape.Star : GlowShape.Dot, Spin = 160f, FadeIn = 0.1f });
            _arena.Light(c, Gold, 4.5f, 0.6f, 1f);
        }

        /// <summary>Bé vừa đáp xuống trước cổng: vành bụi, sóng vàng, ấn vàng nở dưới chân.</summary>
        public void LandPodium()
        {
            Vector3 feet = FeetOf(_sides[_me]);
            feet.y = _root.position.y;
            _arena.Dust(feet, 1.8f, 14);
            _arena.Wave(feet, Gold, 6f, 0.7f, 1.1f, 0.6f);
            _arena.Bits(feet, Vector3.zero, 10);
            _g.Emit(new Glow { Pos = feet + Vector3.up * 0.05f, Color = GlowFx.Hdr(Gold, 1.1f), EndColor = GlowFx.Hdr(Gold, 0.3f), Size = 0.6f, EndSize = 3.4f, Life = 0.5f, Shape = GlowShape.Rune, Facing = GlowFacing.Ground, Spin = 90f });
            Shake?.Invoke(0.05f);
            Sfx.Play(SoundId.HitHeavy, 0.3f, 1.1f);
        }

        /// <summary>Thắng: dòng sáng từ chỗ đối thủ bay vào cổng, cổng mở, sóng vàng dội ngược lại, pháo hoa, giấy màu.</summary>
        public void Victory(bool boss)
        {
            Side me = _sides[_me], foe = _sides[1 - _me];
            Vector3 door = _arena.GateAt + Vector3.up * 1.35f, from = FeetOf(foe) + Vector3.up * 0.5f;
            _arena.Stream(from, door, Gold, 22, 0.8f, 0.5f);
            _arena.After(1.2f, () =>
            {
                _arena.OpenGate();
                _arena.Flash(0.55f);
                _arena.Flare(1.5f);
                _arena.Wave(new Vector3(_arena.GateAt.x, _root.position.y, _arena.GateAt.z), Gold, 17f, 1.3f, 1.9f, 1.4f);
                _arena.Light(door - _arena.GateDir, Gold, 10f, 1.6f, 2.4f);
                _arena.Runes(Gold, 0.75f, 1.5f, 2.6f);
                _g.Flash(door, GlowFx.Hdr(Gold, 0.9f), 5f, 0.35f);
                _g.Burst(door, Gold, 34, 7f, 0.1f, 0.9f, new Color(1.6f, 0.8f, 0.2f), 2f, 2f, true);
                Sfx.Play(SoundId.Treasure, 0.5f);
            });
            _arena.After(1.4f, () =>
            {
                Vector3 feet = FeetOf(me);
                _arena.Pillar(feet, GlowFx.Hdr(Gold, 0.7f), 7f, 1.2f, 1.2f);
                Rising(feet, Gold, 20);
                _arena.Confetti(CenterOf(me) + Vector3.up * 2.4f, 70, 2.4f);
            });
            int n = boss ? 9 : 5;
            for (int i = 0; i < n; i++) _arena.Firework(1.5f + i * 0.34f, i);
        }

        /// <summary>Thắng ở sân 1vs1 (sới hội làng): trống dồn 3 tiếng, thú nhỏ reo, giấy màu tung từ 2 cột cổng, pháo hoa trên mái.</summary>
        public void CourtVictory()
        {
            Side me = _sides[_me];
            for (int i = 0; i < 3; i++)
            {
                int n = i;
                _arena.After(0.72f + 0.23f * i, () =>
                {
                    _arena.Drum(1f + 0.2f * n);
                    Sfx.Play(SoundId.Drum, 0.5f, 1f + 0.07f * n);
                });
            }
            _arena.After(1.4f, () =>
            {
                Vector3 feet = FeetOf(me), across = new Vector3(-_arena.GateDir.z, 0f, _arena.GateDir.x);
                feet.y = _root.position.y;
                _arena.Cheer(1.4f);
                _arena.Wave(feet, Gold, 11f, 1.1f, 1.2f, 0.9f);
                _arena.Runes(Gold, 0.75f, 1.2f, 2.4f);
                for (int k = -1; k <= 1; k += 2)
                {
                    Vector3 at = _arena.GateAt + across * (k * 1.5f) + Vector3.up * 2.4f;
                    _arena.Confetti(at, 40, 0.9f);
                    _g.Burst(at, Gold, 16, 5f, 0.09f, 0.8f, new Color(1.6f, 0.8f, 0.2f), 2f, 2.5f, true);
                }
                Rising(feet, Gold, 16);
                _arena.Confetti(CenterOf(me) + Vector3.up * 2.4f, 60, 2.4f);
                Sfx.Play(SoundId.Treasure, 0.45f);
            });
            for (int i = 0; i < 6; i++) _arena.Firework(1.6f + i * 0.32f, i);
        }

        /// <summary>Đang đứng ăn mừng: bụi vàng rơi quanh bé, giấy màu thưa dần (gọi mỗi khung hình, `t` giây sau khi thắng).</summary>
        public void Celebrate(float t, float dt, ref float acc)
        {
            Vector3 c = CenterOf(_sides[_me]);
            for (int n = MoveFx.Rate(ref acc, t < 5f ? 16f : 6f, dt); n > 0; n--)
            {
                Vector3 p = c + new Vector3(Random.Range(-2.4f, 2.4f), Random.Range(1f, 2.6f), Random.Range(-2.4f, 2.4f));
                if (Random.value < 0.4f) _arena.Confetti(p, 1, 0.3f);
                else _g.Emit(new Glow { Pos = p, Vel = Vector3.down * Random.Range(0.2f, 0.6f), Color = Gold, EndColor = new Color(1.4f, 0.8f, 0.2f), Size = 0.05f, EndSize = 0.14f, Life = 1.1f, FadeIn = 0.4f, Shape = GlowShape.Star, Spin = 80f });
            }
            Vector3 feet = FeetOf(_sides[_me]) + Vector3.up * 0.05f;
            _g.Draw(new Glow { Pos = feet, Size = 2.5f + 0.1f * Mathf.Sin(_clock * 3f), Color = GlowFx.Hdr(Gold, 0.55f), Shape = GlowShape.Rune, Facing = GlowFacing.Ground, Angle = _clock * 24f });
        }

        /// <summary>Đang nằm thua: tro rơi chậm, 1 vệt sáng dịu rọi xuống bé (gọi mỗi khung hình).</summary>
        public void Mourn(float t, float dt, ref float acc)
        {
            Vector3 c = CenterOf(_sides[_me]), feet = FeetOf(_sides[_me]);
            for (int n = MoveFx.Rate(ref acc, 14f, dt); n > 0; n--)
                _g.Emit(new Glow { Pos = c + new Vector3(Random.Range(-3f, 3f), Random.Range(0.6f, 3f), Random.Range(-3f, 3f)), Vel = new Vector3(Random.Range(-0.2f, 0.2f), -0.35f, Random.Range(-0.2f, 0.2f)), Color = new Color(0.55f, 0.7f, 1.1f), EndColor = new Color(0.2f, 0.28f, 0.5f), Size = 0.06f, EndSize = 0.03f, Life = 2f, FadeIn = 0.4f, Spin = 40f });
            float k = Mathf.Clamp01(t - 0.4f);
            _g.Draw(new Glow { Pos = feet + Vector3.up * 2.2f, Axis = Vector3.up * 4.4f, Size = 1.7f, Color = new Color(0.5f, 0.66f, 1.05f) * (0.3f * k), Shape = GlowShape.Streak, Facing = GlowFacing.Axis });
            _arena.Light(c + Vector3.up * 1.2f, new Color(0.55f, 0.7f, 1.1f), 3.6f, 0.12f, 1.5f * k);
        }

        /// <summary>Chạy vào cổng (lên tầng): hạt sáng bị hút vào cổng.</summary>
        public void Rush(float k, float dt, ref float acc)
        {
            Vector3 door = _arena.GateAt + Vector3.up * 1.35f;
            _g.Draw(new Glow { Pos = door, Size = 2f + 7f * k * k, Color = GlowFx.Hdr(Gold, 0.35f + 1f * k) });
            for (int n = MoveFx.Rate(ref acc, 40f + 120f * k, dt); n > 0; n--)
            {
                Vector3 p = door - _arena.GateDir * Random.Range(1f, 5f) + MoveFx.Jitter(2.2f);
                _g.Emit(new Glow { Pos = p, Vel = (door - p) * 2.6f, Color = Gold, EndColor = GlowFx.Hdr(Color.white, 1.6f), Size = 0.09f, Life = 0.38f, Shape = GlowShape.Streak, Facing = GlowFacing.Velocity, Stretch = 7f, FadeIn = 0.2f });
            }
        }
    }
}
