using PawFit.Core.Unity;
using PawFit.Pet.View;
using UnityEngine;
using Random = UnityEngine.Random;

namespace PawFit.Battle.View
{
    /// <summary>
    /// Phase 20.4: hiệu ứng chiêu riêng theo loài (màu theo hệ của bên ra đòn) + choáng trông theo kiểu trên người bị dính:
    ///  * Vết vuốt (mèo, hổ): 3 vệt móng cong theo hướng chém, nhát chẵn / lẻ chém ngược nhau, móng tụ sáng trước khi vung.
    ///  * Vồ (mèo, hổ): bụi tung lúc bật, vệt theo thân lúc bay, chạm thì nổ + sóng đất + 2 dấu chân in xuống đất, rung camera.
    ///  * Gầm (hổ, chim hót vang): sóng âm vòng tròn loang từ miệng tới đối thủ, mỗi nhát 1 đợt.
    ///  * Phi lông vũ (chim): mỗi nhát 1 loạt 4 lông xòe quạt bay từ 2 cánh.
    ///  * Nanh độc (rắn): nanh lóe, nọc nhỏ giọt; chạm = 2 vệt nanh khép + nọc bắn tung (Bóng Tối: nọc xanh lục).
    ///  * Quấn siết (rắn): 3 vòng sáng quấn quanh đối thủ, thít dần, mỗi nhát bóp sáng lên, nhát cuối vỡ tung.
    ///  * Ánh mắt (rắn hóa đá, mèo mắt thần): 2 mắt lóe sao rồi bắn luồng sáng tới đối thủ.
    ///  * Quét đuôi (rồng): vòng quét sát đất quanh thân, chạm = sóng đất + bụi.
    ///  * Hào quang: vầng sáng dưới chân + hạt bốc lên, chạm = nổ.
    ///  * Choáng theo kiểu: sao bay (choáng), hóa đá (thân xám đá, đứng im, bụi đá rơi), đóng băng (thân xanh băng, đứng im, tinh thể băng
    ///    xoay quanh, hơi lạnh dưới chân), bị siết (vòng sáng quấn người), chói mắt (quầng trắng quanh đầu + sao trắng quay nhanh).
    /// </summary>
    public sealed partial class SkillFx
    {
        /// <summary>Nọc độc xanh lục (rắn Bóng Tối).</summary>
        private static readonly ElementPalette Toxic = new ElementPalette(new Color(1.3f, 2.8f, 0.9f), new Color(0.35f, 1.6f, 0.25f), new Color(0.1f, 0.7f, 0.15f), 0.55f);
        private static readonly Color Stone = new Color(0.66f, 0.63f, 0.6f);
        private static readonly Color Ice = new Color(1.6f, 2.3f, 2.8f);

        private readonly StunLook[] _stunLook = new StunLook[2];
        private readonly float[] _stunAcc = new float[2];

        /// <summary>Bị choáng kiểu `look` (BattleEvent.Index của Stunned): lóe hiệu ứng mở đầu, nhớ kiểu để vẽ suốt lúc choáng.</summary>
        public void Stunned(int victim, StunLook look)
        {
            _stunLook[victim] = look;
            FighterRig r = Rig(victim);
            float s = r.BodyScale;
            Vector3 head = r.Center + Vector3.up * (0.5f * s);
            switch (look)
            {
                case StunLook.Petrify:   // hóa đá: chớp xám + mảnh đá văng
                    _g.Flash(r.Center, GlowFx.Hdr(Stone, 1.2f), 1.1f * s, 0.2f);
                    _g.Burst(r.Center, Stone, 16, 2.2f, 0.12f * s, 0.6f, GlowFx.Hdr(Stone, 0.5f), 6f, 2f, false, GlowShape.Dot, 0.6f);
                    _g.Ring(new Vector3(r.Center.x, FloorY + 0.03f, r.Center.z), GlowFx.Hdr(Stone, 0.9f), 0.3f, 1.6f * s, 0.4f, true);
                    break;
                case StunLook.Freeze:   // đóng băng: tinh thể băng bùng ra + vòng lạnh dưới chân
                    _g.Flash(r.Center, GlowFx.Hdr(Ice, 0.6f), 1f * s, 0.18f);
                    for (int i = 0; i < 6; i++) _g.Twinkle(r.Center + Jitter(0.45f * s), Ice, 0.6f * s, 0.5f, 60f);
                    _g.Ring(new Vector3(r.Center.x, FloorY + 0.03f, r.Center.z), GlowFx.Hdr(Ice, 0.8f), 0.3f, 1.5f * s, 0.5f, true);
                    break;
                case StunLook.Bind:   // bị siết: vòng sáng thắt lại quanh người
                    _g.Ring(r.Center, GlowFx.Hdr(PalOf(1 - victim).Main, 0.9f), 1.4f * s, 0.5f * s, 0.3f);
                    break;
                case StunLook.Blind:   // chói mắt: chớp trắng thật to trước mặt
                    _g.Flash(head, new Color(3f, 3f, 2.6f), 1.4f * s, 0.25f);
                    _g.Flash(head, GlowFx.Hdr(new Color(3f, 2.6f, 1.4f), 0.6f), 2.2f * s, 0.35f);
                    break;
                default:
                    _g.Twinkle(head, Gold, 0.9f, 0.4f);
                    break;
            }
            Cancel(victim);
        }

        /// <summary>Đang choáng (Open): vẽ theo kiểu choáng đã nhớ; thân hóa đá / đóng băng thì tô màu + đứng im (SpeciesAvatar).</summary>
        private void StunVisual(int side, FighterRig r, float dt, bool on)
        {
            StunLook look = _stunLook[side];
            var sa = r.Avatar as SpeciesAvatar;
            sa?.SetStatusTint(on && look == StunLook.Petrify ? 1f : 0f, on && look == StunLook.Freeze ? 1f : 0f);
            if (!on)
            {
                if (look != StunLook.Daze && Sim.Fighters[side].Open <= 0f) _stunLook[side] = StunLook.Daze;
                return;
            }
            float s = r.BodyScale;
            Vector3 head = r.Center + Vector3.up * (0.52f * s);
            Vector3 feet = new Vector3(r.transform.position.x, FloorY + 0.03f, r.transform.position.z);
            switch (look)
            {
                case StunLook.Petrify:   // bụi đá rơi lả tả + lớp vỏ đá mờ
                    _g.Draw(new Glow { Pos = r.Center, Size = 1.05f * s, Color = GlowFx.Hdr(Stone, 0.35f), Opacity = 0.35f });
                    for (int n = Rate(ref _stunAcc[side], 14f, dt); n > 0; n--)
                        _g.Emit(new Glow
                        {
                            Pos = r.Center + new Vector3(Random.Range(-0.3f, 0.3f), Random.Range(-0.1f, 0.3f), Random.Range(-0.2f, 0.1f)) * s,
                            Color = Stone, EndColor = GlowFx.Hdr(Stone, 0.6f), Size = Random.Range(0.05f, 0.1f) * s, EndSize = 0.03f, Life = 0.7f, Gravity = 3f, Opacity = 0.7f,
                        });
                    break;
                case StunLook.Freeze:   // tinh thể băng xoay quanh + hơi lạnh dưới chân
                    for (int k = 0; k < 5; k++)
                    {
                        float a = _clock * 1.8f + k * 1.2566f;
                        _g.Draw(new Glow
                        {
                            Pos = r.Center + new Vector3(Mathf.Cos(a) * 0.42f, Mathf.Sin(a * 1.7f) * 0.18f, Mathf.Sin(a) * 0.32f) * s,
                            Size = 0.2f * s, Color = Ice, Shape = GlowShape.Star, Angle = _clock * 40f + k * 30f,
                        });
                    }
                    _g.Draw(new Glow { Pos = feet, Size = 1.1f * s, Color = GlowFx.Hdr(ElementPalette.Water.Main, 0.55f), Shape = GlowShape.Ring, Facing = GlowFacing.Ground, Angle = _clock * 20f, Opacity = 0.3f });
                    for (int n = Rate(ref _stunAcc[side], 8f, dt); n > 0; n--)
                        _g.Emit(new Glow
                        {
                            Pos = feet + new Vector3(Random.Range(-0.4f, 0.4f), 0.05f, Random.Range(-0.3f, 0.3f)) * s, Vel = new Vector3(0f, 0.25f, 0f),
                            Color = GlowFx.Hdr(Ice, 0.4f), EndColor = GlowFx.Hdr(Ice, 0.1f), Size = 0.25f * s, EndSize = 0.4f * s, Life = 0.8f, Opacity = 0.25f,
                        });
                    break;
                case StunLook.Bind:   // 3 vòng sáng quấn người
                {
                    ElementPalette pal = PalOf(1 - side);
                    for (int k = 0; k < 3; k++)
                        _g.Draw(new Glow
                        {
                            Pos = r.Center + Vector3.up * ((k - 1) * 0.15f * s), Size = 0.85f * s * (1f + 0.04f * Mathf.Sin(_clock * 12f + k)),
                            Color = GlowFx.Hdr(pal.Main, 0.8f), Shape = GlowShape.Ring, Facing = GlowFacing.Ground, Angle = _clock * (90f + 30f * k) * (k == 1 ? -1f : 1f),
                            Opacity = pal.Body * 0.4f,
                        });
                    break;
                }
                case StunLook.Blind:   // quầng trắng quanh đầu + sao trắng quay nhanh
                    _g.Draw(new Glow { Pos = head, Size = 0.6f * s * (1f + 0.1f * Mathf.Sin(_clock * 20f)), Color = new Color(1.6f, 1.6f, 1.3f) });
                    for (int k = 0; k < 4; k++)
                    {
                        float a = _clock * 9f + k * 1.5708f;
                        _g.Draw(new Glow
                        {
                            Pos = head + new Vector3(Mathf.Cos(a) * 0.26f, 0.05f, Mathf.Sin(a) * 0.26f) * s, Size = 0.16f * s, Color = new Color(2.6f, 2.6f, 2.2f),
                            Shape = GlowShape.Star, Angle = _clock * 300f,
                        });
                    }
                    break;
                default:   // choáng: 3 ngôi sao quay trên đầu
                    for (int k = 0; k < 3; k++)
                    {
                        float a = _clock * 6f + k * 2.094f;
                        _g.Draw(new Glow
                        {
                            Pos = head + new Vector3(Mathf.Cos(a) * 0.28f, Mathf.Sin(a * 2f) * 0.03f, Mathf.Sin(a) * 0.28f) * s,
                            Size = 0.2f * s, Color = Gold, Shape = GlowShape.Star, Angle = _clock * 200f,
                        });
                    }
                    break;
            }
        }

        /// <summary>Chiêu riêng theo loài (null = kiểu chiêu cũ).</summary>
        private static Act MakeSpeciesAct(SkillLook look)
        {
            switch (look)
            {
                case SkillLook.ClawSlash: return new ClawSlashAct();
                case SkillLook.PounceImpact: return new PounceAct();
                case SkillLook.Roar: return new RoarAct();
                case SkillLook.FeatherVolley: return new FeatherAct();
                case SkillLook.VenomFang: return new FangAct();
                case SkillLook.Constrict: return new ConstrictAct();
                case SkillLook.Gaze: return new GazeAct();
                case SkillLook.TailSweep: return new TailSweepAct();
                case SkillLook.Aura: return new AuraAct();
                default: return null;
            }
        }

        // ================================================================== chiêu theo loài

        /// <summary>Vết vuốt: móng tụ sáng, vung theo vòng cung, mỗi nhát 3 vệt móng cong (nhát chẵn / lẻ chém ngược nhau).</summary>
        private sealed class ClawSlashAct : Act
        {
            private float _acc, _acc2;

            private Vector3 Paw => Me.Center + new Vector3(0.34f * F, -0.06f, 0f) * Me.BodyScale;

            public override Vector3 Origin() => Paw;

            public override void Tick(float dt)
            {
                if (Landed) return;
                float p = P;
                if (p < 0.85f) Gather(Paw, Pal, 30f, 0.35f, dt, ref _acc);
                if (p > 0.6f)   // móng vung: vệt cong theo đường cào
                    for (int n = Rate(ref _acc2, 60f, dt); n > 0; n--)
                    {
                        float a = Mathf.Lerp(1.3f, -0.9f, Mathf.Clamp01((p - 0.6f) / 0.4f)) + n * 0.04f;
                        Vector3 c = Me.Center + new Vector3(0.3f * F, 0.05f, 0f) * Me.BodyScale;
                        G.Emit(new Glow
                        {
                            Pos = c + (_right * (Mathf.Cos(a) * 0.32f * F) + _up * (Mathf.Sin(a) * 0.32f)) * Me.BodyScale,
                            Color = GlowFx.Hdr(Pal.Main, 0.8f), EndColor = GlowFx.Hdr(Pal.Edge, 0.2f), Size = 0.12f, EndSize = 0f, Life = 0.16f, Opacity = Pal.Body * 0.5f,
                        });
                    }
            }

            public override void Impact(FxContact kind, int index, bool crit)
            {
                Landed = true;
                if (kind != FxContact.Hit)
                {
                    Fx.GenericImpact(Side, Look, kind, crit, Pal);
                    Finish(index);
                    return;
                }
                Vector3 at = Fx.ContactPoint(Side, kind);
                float sgn = index % 2 == 0 ? 1f : -1f;
                Vector3 dir = (_right * (0.62f * F * sgn) - _up * 0.78f).normalized;
                Vector3 across = Vector3.Cross(_fwd, dir).normalized;
                float w = crit ? 0.14f : 0.1f;
                Color core = crit ? Gold : Pal.Core;
                for (int k = -1; k <= 1; k++)
                {
                    Vector3 o = across * (0.13f * k);
                    Vector3 a0 = at - dir * 0.45f + o, m = at + o + across * 0.06f, a1 = at + dir * 0.45f + o;
                    G.Beam(a0, m, Pal.Main, w, 0.26f);
                    G.Beam(m, a1, Pal.Main, w, 0.26f);
                    G.Beam(a0, m, core, w * 0.35f, 0.2f);
                    G.Beam(m, a1, core, w * 0.35f, 0.2f);
                }
                G.Flash(at, GlowFx.Hdr(Pal.Main, 0.6f), 0.45f, 0.1f);
                G.Burst(at, Pal.Core, crit ? 14 : 9, 4f, 0.05f, 0.3f, Pal.Edge, 5f, 1.5f, true);
                if (crit) G.Twinkle(at, Gold, 1.1f, 0.3f);
                Finish(index);
            }
        }

        /// <summary>Vồ: bụi tung lúc bật nhảy, vệt theo thân lúc bay, chạm = nổ + sóng đất + 2 dấu chân, rung camera.</summary>
        private sealed class PounceAct : Act
        {
            private float _acc;
            private bool _launched;

            public override Vector3 Origin() => Me.Center;

            public override void Tick(float dt)
            {
                if (Landed) return;
                float p = P;
                if (!_launched && p > 0.68f)
                {
                    _launched = true;
                    Fx.Dust(Fx.Feet(Me), 10, 1.2f);
                }
                if (p > 0.7f)
                    for (int n = Rate(ref _acc, 50f, dt); n > 0; n--)
                        G.Emit(new Glow
                        {
                            Pos = Me.Center + Jitter(0.15f), Color = GlowFx.Hdr(Pal.Main, 0.6f), EndColor = GlowFx.Hdr(Pal.Edge, 0.2f), Size = 0.22f, EndSize = 0f, Life = 0.22f,
                            Opacity = Pal.Body * 0.6f,
                        });
            }

            public override void Impact(FxContact kind, int index, bool crit)
            {
                Landed = true;
                if (kind != FxContact.Hit)
                {
                    Fx.GenericImpact(Side, Look, kind, crit, Pal);
                    Finish(index);
                    return;
                }
                Vector3 at = Fx.ContactPoint(Side, kind), ground = Fx.Feet(Foe);
                Fx.Explode(at, Pal, crit ? 1.35f : 1.15f, true);
                G.Ring(ground, GlowFx.Hdr(Pal.Main, 0.8f), 0.2f, 2.4f, 0.5f, true);
                for (int k = -1; k <= 1; k += 2)   // 2 dấu chân vồ in xuống đất
                    G.Emit(new Glow
                    {
                        Pos = ground + _right * (0.16f * k), Color = GlowFx.Hdr(Pal.Core, 0.9f), EndColor = GlowFx.Hdr(Pal.Edge, 0.1f), Size = 0.26f, EndSize = 0.3f, Life = 0.8f,
                        Facing = GlowFacing.Ground, Opacity = 0.2f,
                    });
                Fx.Dust(ground, 14, 1.6f);
                Fx.Shake?.Invoke(crit ? 0.16f : 0.11f);
                Finish(index);
            }
        }

        /// <summary>Gầm / hót vang: sóng âm vòng tròn loang từ miệng tới đối thủ, đòn nhiều nhát thì sóng liên tục suốt lúc giữ.</summary>
        private sealed class RoarAct : Act
        {
            private float _release, _acc, _wave;

            public override void Begin() => _release = SkillLooks.ReleaseOf(Look);

            public override void Tick(float dt)
            {
                Vector3 mouth = Me.Mouth;
                if (P < _release)
                {
                    Gather(mouth, Pal, 25f, 0.3f, dt, ref _acc);
                    return;
                }
                if (EndIn >= 0f) return;
                if ((_wave -= dt) > 0f) return;
                _wave = 0.085f;
                Vector3 to = Foe.Center - mouth;
                float travel = Mathf.Max(0.12f, (1f - _release) * Windup);
                G.Emit(new Glow
                {
                    Pos = mouth, Vel = to / travel, Color = GlowFx.Hdr(Pal.Main, 0.9f), EndColor = GlowFx.Hdr(Pal.Edge, 0.2f), Size = 0.25f, EndSize = 1.1f * Foe.BodyScale,
                    Life = travel * 1.15f, Shape = GlowShape.Ring, Opacity = Pal.Body * 0.35f,
                });
            }

            public override void Impact(FxContact kind, int index, bool crit)
            {
                Landed = true;
                Vector3 at = Fx.ContactPoint(Side, kind);
                if (kind == FxContact.Hit)
                {
                    G.Ring(at, Pal.Main, 0.3f, 1.6f, 0.3f);
                    G.Flash(at, GlowFx.Hdr(Pal.Core, 0.7f), 0.55f, 0.12f);
                    G.Burst(at, Pal.Core, 8, 4f, 0.05f, 0.3f, Pal.Edge, 5f, 1.5f, true);
                    if (crit) G.Twinkle(at, Gold, 1f, 0.3f);
                }
                else Fx.GenericImpact(Side, Look, kind, crit, Pal);
                Finish(index);
            }
        }

        /// <summary>Phi lông vũ: 2 cánh tụ sáng, mỗi nhát 1 loạt 4 lông xòe quạt bay tới đúng lúc chạm.</summary>
        private sealed class FeatherAct : Act
        {
            private float _release, _accL, _accR;
            private int _volleys;

            public override void Begin() => _release = SkillLooks.ReleaseOf(Look);

            public override Vector3 Origin() => Me.Center;

            public override void Tick(float dt)
            {
                float s = Me.BodyScale;
                if (P < _release)
                {
                    Gather(Me.Center - _right * (0.3f * s) + Vector3.up * (0.1f * s), Pal, 18f, 0.3f, dt, ref _accL);
                    Gather(Me.Center + _right * (0.3f * s) + Vector3.up * (0.1f * s), Pal, 18f, 0.3f, dt, ref _accR);
                    return;
                }
                float t0 = _release * Windup;
                while (_volleys < Hits && T >= t0 + _volleys * Mathf.Max(0.05f, Gap)) Volley(_volleys++);
            }

            private void Volley(int i)
            {
                float travel = Mathf.Max(0.1f, (1f - _release) * Windup), s = Me.BodyScale;
                for (int k = 0; k < 4; k++)
                {
                    float side = k < 2 ? -1f : 1f;
                    Vector3 from = Me.Center + (_right * (0.28f * side) + Vector3.up * (0.12f + 0.04f * k)) * s;
                    Vector3 aim = Foe.Center + _up * ((k - 1.5f) * 0.14f) + _right * (0.06f * side) + Jitter(0.04f);
                    Vector3 vel = (aim - from) / travel;
                    G.Emit(new Glow
                    {
                        Pos = from, Vel = vel, Color = Pal.Main, EndColor = Pal.Core, Size = 0.11f, EndSize = 0.09f, Life = travel, Stretch = 3.5f,
                        Shape = GlowShape.Streak, Facing = GlowFacing.Velocity, Opacity = Pal.Body * 0.5f,
                    });
                    G.Emit(new Glow { Pos = from, Vel = vel, Color = Pal.Core, EndColor = Pal.Core, Size = 0.05f, EndSize = 0.04f, Life = travel, Stretch = 4f, Shape = GlowShape.Streak, Facing = GlowFacing.Velocity });
                }
            }

            public override void Impact(FxContact kind, int index, bool crit)
            {
                Landed = true;
                Vector3 at = Fx.ContactPoint(Side, kind);
                if (kind == FxContact.Hit)
                {
                    G.Flash(at, GlowFx.Hdr(Pal.Main, 0.55f), 0.4f, 0.1f);
                    G.Burst(at, Pal.Core, crit ? 12 : 7, 3.5f, 0.05f, 0.3f, Pal.Edge, 5f, 1.5f, true);
                    if (crit) G.Twinkle(at, Gold, 1f, 0.3f);
                }
                else Fx.GenericImpact(Side, Look, kind, crit, Pal);
                Finish(index);
            }
        }

        /// <summary>Nanh độc: nanh lóe, nọc nhỏ giọt; chạm = 2 vệt nanh khép + nọc bắn tung (Bóng Tối: nọc xanh lục).</summary>
        private sealed class FangAct : Act
        {
            private float _acc;

            private ElementPalette Venom => Fx.KitOf(Side).Element == BattleElement.Shadow ? Toxic : Pal;

            public override void Tick(float dt)
            {
                if (Landed) return;
                Vector3 mouth = Me.Mouth;
                if (P > 0.3f && Random.value < dt * 10f) G.Twinkle(mouth + _right * (0.05f * F) + Jitter(0.03f), Pal.Core, 0.25f, 0.18f);
                ElementPalette v = Venom;
                for (int n = Rate(ref _acc, 12f, dt); n > 0; n--)
                    G.Emit(new Glow { Pos = mouth + Jitter(0.04f), Color = v.Main, EndColor = v.Edge, Size = 0.06f, EndSize = 0.03f, Life = 0.45f, Gravity = 4f, Opacity = 0.4f });
            }

            public override void Impact(FxContact kind, int index, bool crit)
            {
                Landed = true;
                if (kind != FxContact.Hit)
                {
                    Fx.GenericImpact(Side, Look, kind, crit, Pal);
                    Finish(index);
                    return;
                }
                Vector3 at = Fx.ContactPoint(Side, kind);
                ElementPalette v = Venom;
                Color tint = crit ? Gold : Pal.Core;
                for (int k = -1; k <= 1; k += 2)   // 2 nanh cắm xuống, khép vào nhau
                {
                    Vector3 top = at + _right * (0.1f * k) + _up * 0.24f, tip = at + _right * (0.04f * k) - _up * 0.06f;
                    G.Beam(top, tip, GlowFx.Hdr(tint, 0.95f), 0.09f, 0.18f);
                    G.Beam(top, tip, Pal.Main, 0.16f, 0.22f);
                }
                G.Flash(at, GlowFx.Hdr(v.Main, 0.6f), 0.5f, 0.12f);
                G.Burst(at, v.Main, crit ? 16 : 11, 2.8f, 0.09f, 0.5f, v.Edge, 5f, 2f, false, GlowShape.Dot, 0.4f);
                G.Burst(at, v.Core, 6, 4f, 0.04f, 0.3f, v.Edge, 5f, 1.5f, true);
                Finish(index);
            }
        }

        /// <summary>Quấn siết: 3 vòng sáng quấn quanh đối thủ thít dần; mỗi nhát bóp sáng lên, nhát cuối vỡ tung.</summary>
        private sealed class ConstrictAct : Act
        {
            private float _squeeze;

            public override Vector3 Origin() => Foe.Center;

            public override void Tick(float dt)
            {
                float p = P;
                _squeeze = Mathf.MoveTowards(_squeeze, 0f, dt * 4f);
                if (p < 0.25f || EndIn >= 0f && EndIn < 0.06f) return;
                float grow = Mathf.Clamp01((p - 0.25f) / 0.5f), s = Foe.BodyScale;
                float radius = Mathf.Lerp(0.75f, 0.42f, Smooth(Mathf.Clamp01((p - 0.35f) / 0.65f))) * s * (1f - 0.12f * _squeeze);
                for (int k = 0; k < 3; k++)
                    G.Draw(new Glow
                    {
                        Pos = Foe.Center + Vector3.up * ((k - 1) * 0.16f * s), Size = radius * 2f, Color = GlowFx.Hdr(Pal.Main, (0.5f + 0.6f * _squeeze) * grow),
                        Shape = GlowShape.Ring, Facing = GlowFacing.Ground, Angle = Fx._clock * (120f + 40f * k) * (k == 1 ? -1f : 1f), Opacity = Pal.Body * 0.4f * grow,
                    });
            }

            public override void Impact(FxContact kind, int index, bool crit)
            {
                Landed = true;
                _squeeze = 1f;
                if (kind == FxContact.Hit)
                {
                    G.Flash(Foe.Center, GlowFx.Hdr(Pal.Core, 0.6f), 0.6f, 0.12f);
                    G.Burst(Foe.Center, Pal.Core, crit ? 14 : 10, 3.5f, 0.05f, 0.3f, Pal.Edge, 4f, 1.5f, true);
                    if (index >= Hits - 1) G.Ring(Foe.Center, Pal.Main, 0.5f, 1.8f, 0.35f);
                    if (crit) G.Twinkle(Foe.Center, Gold, 1f, 0.3f);
                }
                else Fx.GenericImpact(Side, Look, kind, crit, Pal);
                Finish(index, 0.35f);
            }
        }

        /// <summary>Ánh mắt: 2 mắt lóe sao rồi bắn luồng sáng tới đối thủ.</summary>
        private sealed class GazeAct : Act
        {
            private float _release, _acc;

            public override void Begin() => _release = SkillLooks.ReleaseOf(Look);

            private Vector3 Eyes => Me.Mouth + Vector3.up * (0.12f * Me.BodyScale);

            public override Vector3 Origin() => Eyes;

            public override void Tick(float dt)
            {
                float p = P, s = Me.BodyScale;
                Vector3 e = Eyes;
                float glow = Mathf.Clamp01(p / _release);
                if (EndIn < 0f || EndIn > 0.08f)
                    for (int k = -1; k <= 1; k += 2)
                        G.Draw(new Glow { Pos = e + _right * (0.06f * k * s), Size = (0.08f + 0.18f * glow) * s, Color = GlowFx.Hdr(Pal.Core, 0.5f + glow), Shape = GlowShape.Star, Angle = Fx._clock * 90f });
                if (p < _release)
                {
                    Gather(e, Pal, 30f, 0.4f, dt, ref _acc);
                    return;
                }
                if (EndIn >= 0f) return;
                float q = Mathf.Clamp01((p - _release) / (1f - _release));
                Vector3 tip = Vector3.Lerp(e, Foe.Center, Mathf.Max(0.05f, q));
                G.Draw(new Glow { Pos = (e + tip) * 0.5f, Axis = tip - e, Size = 0.22f * s, Color = GlowFx.Hdr(Pal.Main, 0.8f), Shape = GlowShape.Streak, Facing = GlowFacing.Axis, Opacity = Pal.Body * 0.4f });
                G.Draw(new Glow { Pos = (e + tip) * 0.5f, Axis = tip - e, Size = 0.07f * s, Color = Pal.Core, Shape = GlowShape.Streak, Facing = GlowFacing.Axis });
            }

            public override void Impact(FxContact kind, int index, bool crit)
            {
                Landed = true;
                Vector3 at = Fx.ContactPoint(Side, kind);
                if (kind == FxContact.Hit)
                {
                    G.Ring(at, Pal.Core, 0.2f, 1.3f, 0.3f);
                    G.Flash(at, GlowFx.Hdr(Pal.Core, 0.8f), 0.7f, 0.14f);
                    for (int i = 0; i < 3; i++) G.Twinkle(at + Jitter(0.25f), Pal.Core, 0.5f, 0.35f);
                    if (crit) G.Twinkle(at, Gold, 1.1f, 0.3f);
                }
                else Fx.GenericImpact(Side, Look, kind, crit, Pal);
                Finish(index, 0.25f);
            }
        }

        /// <summary>Quét đuôi: vòng quét sát đất quanh thân; chạm = sóng đất + bụi + tia lửa, rung nhẹ.</summary>
        private sealed class TailSweepAct : Act
        {
            private float _acc;

            public override Vector3 Origin() => Me.Center;

            public override void Tick(float dt)
            {
                if (Landed) return;
                float p = P;
                if (p < 0.55f) return;
                float a = Mathf.Lerp(-1.2f, 1.6f, Mathf.Clamp01((p - 0.55f) / 0.45f)) * Mathf.PI;
                Vector3 feet = Fx.Feet(Me);
                float r = 0.6f * Me.BodyScale;
                for (int n = Rate(ref _acc, 80f, dt); n > 0; n--)
                {
                    float b = a - n * 0.05f;
                    G.Emit(new Glow
                    {
                        Pos = feet + new Vector3(Mathf.Cos(b) * r, 0.08f, Mathf.Sin(b) * r * 0.7f), Color = GlowFx.Hdr(Pal.Main, 0.8f), EndColor = GlowFx.Hdr(Pal.Edge, 0.2f),
                        Size = 0.2f, EndSize = 0f, Life = 0.25f, Opacity = Pal.Body * 0.5f,
                    });
                }
            }

            public override void Impact(FxContact kind, int index, bool crit)
            {
                Landed = true;
                if (kind != FxContact.Hit)
                {
                    Fx.GenericImpact(Side, Look, kind, crit, Pal);
                    Finish(index);
                    return;
                }
                Vector3 g = Fx.Feet(Foe), at = Fx.ContactPoint(Side, kind);
                G.Ring(g, GlowFx.Hdr(Pal.Main, 0.9f), 0.3f, 1.8f, 0.35f, true);
                Fx.Dust(g, 12, 1.4f);
                G.Burst(new Vector3(at.x, g.y + 0.15f, at.z), Pal.Core, crit ? 14 : 10, 4.5f, 0.05f, 0.35f, Pal.Edge, 5f, 1.3f, true);
                if (crit) G.Twinkle(at, Gold, 1f, 0.3f);
                Fx.Shake?.Invoke(0.08f);
                Finish(index);
            }
        }

        /// <summary>Hào quang: vầng sáng dưới chân + hạt bốc lên quanh thân, sáng dần; chạm = nổ.</summary>
        private sealed class AuraAct : Act
        {
            private float _acc;

            public override Vector3 Origin() => Me.Center;

            public override void Tick(float dt)
            {
                if (EndIn >= 0f) return;
                float p = P, s = Me.BodyScale;
                Vector3 feet = Fx.Feet(Me);
                G.Draw(new Glow { Pos = feet, Size = (0.9f + 0.5f * p) * s, Color = GlowFx.Hdr(Pal.Main, 0.5f + 0.5f * p), Shape = GlowShape.Ring, Facing = GlowFacing.Ground, Angle = Fx._clock * 60f });
                G.Draw(new Glow { Pos = Me.Center, Size = (0.9f + 0.4f * p) * s, Color = GlowFx.Hdr(Pal.Edge, 0.25f + 0.3f * p), Opacity = Pal.Body * 0.25f });
                for (int n = Rate(ref _acc, 30f + 40f * p, dt); n > 0; n--)
                {
                    float a = Random.Range(0f, Mathf.PI * 2f);
                    G.Emit(new Glow
                    {
                        Pos = feet + new Vector3(Mathf.Cos(a) * 0.45f, 0.05f, Mathf.Sin(a) * 0.35f) * s, Vel = new Vector3(0f, Random.Range(1.2f, 2.2f), 0f),
                        Color = Pal.Core, EndColor = Pal.Main, Size = 0.09f, EndSize = 0f, Life = 0.6f, FadeIn = 0.2f,
                    });
                }
            }

            public override void Impact(FxContact kind, int index, bool crit)
            {
                Landed = true;
                Vector3 at = Fx.ContactPoint(Side, kind);
                if (kind == FxContact.Hit) Fx.Explode(at, Pal, crit ? 1.4f : 1.2f, true);
                else Fx.GenericImpact(Side, Look, kind, crit, Pal);
                Fx.Shake?.Invoke(0.1f);
                Finish(index);
            }
        }
    }
}
