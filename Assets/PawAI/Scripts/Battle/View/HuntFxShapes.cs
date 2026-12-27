using System.Collections.Generic;
using PawAI.Core.Unity;
using UnityEngine;
using Random = UnityEngine.Random;

namespace PawAI.Battle.View
{
    /// <summary>
    /// G71 "Vẽ đường săn" bản dồn dập, phần hình: ấn vỡ, V nện nứt đất, ∧ hất cột gió, Z sét nhảy từ con này sang con kia, @ lốc xoáy,
    /// Bão nét (ngón tay thành lưỡi dao, hết bão thì cả bãi bị xẻ chéo). Mỗi hình 1 màu như huy hiệu trên đầu quái.
    /// </summary>
    public sealed partial class HuntFx
    {
        private static readonly Color StormHot = new Color(3.2f, 2.9f, 2.2f), StormGlow = new Color(2.2f, 1.1f, 2.6f);
        private static readonly Color[] StormHues = { new Color(2.8f, 0.5f, 1.5f), new Color(1.2f, 0.55f, 3f), new Color(0.35f, 1.8f, 3f), new Color(3f, 1.6f, 0.4f) };   // hồng, tím, lam, vàng
        private Vector3 _zapFrom;
        private int _hue;
        private float _accStorm, _accSlash;
        private Vector3? _stormAt;
        private float _accTwist;

        /// <summary>Màu hiệu ứng của hình (tím của lốc đậm hơn huy hiệu: cộng sáng lên nền cỏ mà nhạt thì ra xám).</summary>
        private static Color Tone(Shape s, float k) => GlowFx.Hdr(s == Shape.Spiral ? new Color(0.62f, 0.24f, 1f) : ShapeLook.Of(s), k);

        private void OnShapeEvent(HuntEvent e, Vector3 at)
        {
            switch (e.Kind)
            {
                case HuntEventKind.SealBreak:
                {
                    var s = (Shape)e.Value;
                    MonsterView v = _view(e.Monster);
                    Vector3 head = v != null ? v.transform.position + Vector3.up * (v.Height + 0.35f + v.Monster.Def.Flying) : at + Vector3.up * 0.6f;
                    _g.Flash(head, Tone(s, 1.3f), 1.1f, 0.12f);
                    _g.Ring(head, Tone(s, 1.6f), 0.3f, e.Crit ? 2.2f : 1.4f, 0.28f);
                    for (int i = 0; i < (e.Crit ? 9 : 5); i++)   // mảnh ấn văng ra
                        _g.Emit(new Glow
                        {
                            Pos = head, Vel = Jitter(4.2f) + Vector3.up * Random.Range(0.5f, 3f), Size = Random.Range(0.16f, 0.3f), EndSize = 0.04f, Life = Random.Range(0.35f, 0.6f),
                            Color = Tone(s, 2f), EndColor = Tone(s, 0.8f), Shape = GlowShape.Shard, Angle = Random.Range(0f, 360f), Spin = Random.Range(-500f, 500f), Gravity = 7f, Drag = 1.2f, Opacity = 0.3f,
                        });
                    if (!e.Crit) break;
                    _g.Ring(Ground(e.X, e.Y), Tone(s, 1.3f), 0.4f, Sim.Config.Path.SealSplash * 2.2f, 0.32f, true);
                    _g.Beam(at - Vector3.up * 0.4f, at + Vector3.up * 2.2f, Tone(s, 1.4f), 0.5f, 0.22f);
                    break;
                }
                case HuntEventKind.ShapeHit:
                    ShapeBurst((Shape)e.Value, Ground(e.X, e.Y), Mathf.Max(0.8f, e.Amount));
                    break;
                case HuntEventKind.TrapGone:
                    TrapBurst(e);
                    break;
                case HuntEventKind.Zap:
                    Bolt(_zapFrom, at);
                    _zapFrom = at;
                    break;
                case HuntEventKind.StormStart:
                {
                    Vector3 c = Ground(e.X, e.Y), pet = _hunter.Center;
                    _g.Flash(pet, StormHot, 2.6f, 0.2f);
                    for (int i = 0; i < 3; i++) _g.Ring(c, i == 1 ? StormHot : StormGlow, 0.5f, 9f + 3f * i, 0.45f + 0.12f * i, true);
                    _g.Burst(pet, StormHot, 34, 9f, 0.09f, 0.6f, StormGlow, 0f, 1.4f, true);
                    break;
                }
                case HuntEventKind.StormCut:   // mỗi nhát 1 vệt chéo khác góc
                {
                    float a = Random.Range(-70f, 70f);
                    Vector3 d = (CamRight * Mathf.Cos(a * Mathf.Deg2Rad) + Vector3.up * Mathf.Sin(a * Mathf.Deg2Rad)) * Random.Range(1.3f, 2.1f);
                    Color c = StormHues[_hue = (_hue + 1) % StormHues.Length];
                    _g.Beam(at - d, at + d, StormHot, 0.11f, 0.16f, 0.02f);
                    _g.Beam(at - d, at + d, c, 0.5f, 0.26f, 0.05f);
                    _g.Arc(new ArcGlow { Center = at, U = CamRight, V = Vector3.up, Radius = Random.Range(0.75f, 1.05f), From = a - 80f, To = a + 80f, Width = 0.42f, Sweep = 0.07f, Life = 0.24f, Color = StormHot, EndColor = c, Grow = 0.5f });
                    _g.Emit(new Glow { Pos = at, Size = 1.1f, EndSize = 0.2f, Life = 0.2f, Color = c, EndColor = GlowFx.Hdr(c, 0.4f), Shape = GlowShape.Star, Angle = a, Spin = 160f });
                    _g.Burst(at, c, 5, 6.5f, 0.06f, 0.35f, GlowFx.Hdr(c, 0.5f), 3f, 1.4f, true);
                    break;
                }
                case HuntEventKind.StormEnd:
                {
                    Vector3 c = Ground(e.X, e.Y) + Vector3.up * 0.5f;
                    for (int i = 0; i < 9; i++)   // cả bãi bị xẻ chéo nhiều nhát cùng lúc
                    {
                        float a = (i * 41f + Random.Range(-12f, 12f)) * Mathf.Deg2Rad;
                        Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), off = new Vector3(-d.z, 0f, d.x) * Random.Range(-2.6f, 2.6f);
                        _g.Beam(c + off - d * 7f, c + off + d * 7f, StormHot, 0.14f, 0.3f + 0.03f * i);
                        _g.Beam(c + off - d * 7f, c + off + d * 7f, StormHues[i % StormHues.Length], 0.6f, 0.45f + 0.04f * i);
                    }
                    _g.Flash(c, StormHot, 3f, 0.16f);
                    for (int i = 0; i < StormHues.Length; i++) _g.Ring(Ground(e.X, e.Y) + Vector3.up * 0.15f, GlowFx.Hdr(StormHues[i], 0.8f), 0.5f, 8f + 3f * i, 0.4f + 0.1f * i, true);
                    for (int i = 0; i < 46; i++)   // cả bãi vỡ ra thành sao màu
                    {
                        Vector2 p = Random.insideUnitCircle * 5f;
                        Color hue = StormHues[i % StormHues.Length];
                        _g.Emit(new Glow { Pos = c + new Vector3(p.x, 0f, p.y), Vel = new Vector3(p.x, Random.Range(3f, 8f), p.y), Size = Random.Range(0.14f, 0.34f), EndSize = 0.03f, Life = Random.Range(0.5f, 1.1f), Gravity = 5f, Drag = 1f, Color = hue, EndColor = GlowFx.Hdr(hue, 0.4f), Shape = GlowShape.Star, Angle = Random.Range(0f, 90f), Spin = Random.Range(-220f, 220f) });
                    }
                    _g.Burst(c, StormHot, 30, 8f, 0.09f, 0.7f, StormGlow, 4f, 1.2f, true);
                    break;
                }
            }
        }

        private void ShapeBurst(Shape s, Vector3 c, float r)
        {
            Vector3 up = Vector3.up;
            switch (s)
            {
                case Shape.V:   // giáng từ trên xuống: cột sáng, đất nứt, bụi
                    _g.Beam(c + up * 6f, c, Tone(s, 1.6f), 1.1f, 0.2f);
                    _g.Beam(c + up * 6f, c, new Color(3.2f, 3f, 2.6f), 0.36f, 0.16f);
                    _g.Flash(c + up * 0.4f, Tone(s, 1.5f), r * 1.6f, 0.14f);
                    _g.Emit(new Glow { Pos = c + up * 0.02f, Size = r * 2.1f, EndSize = r * 2.3f, Life = 1f, Color = Tone(s, 1.3f), EndColor = Tone(s, 0.25f), Shape = GlowShape.Crack, Facing = GlowFacing.Ground, Angle = Random.Range(0f, 360f), Opacity = 0.35f });
                    _g.Ring(c, Tone(s, 1.6f), 0.4f, r * 2.3f, 0.32f, true);
                    _g.Burst(c + up * 0.1f, Dust, 12, 4.5f, 0.3f, 0.5f, Dust * 0.5f, -0.3f, 3f, opacity: 0.45f);
                    _g.Burst(c + up * 0.2f, Tone(s, 2.2f), 14, 7f, 0.08f, 0.45f, Tone(s, 1f), 9f, 1f, true);
                    break;
                case Shape.Caret:   // cột gió thốc từ đất lên
                    _g.Ring(c, Tone(s, 1.5f), 0.4f, r * 2.2f, 0.3f, true);
                    _g.Emit(new Glow { Pos = c + up * 0.02f, Size = r * 1.7f, EndSize = r * 2f, Life = 0.6f, Color = Tone(s, 0.7f), EndColor = Tone(s, 0.2f), Shape = GlowShape.Shock, Facing = GlowFacing.Ground, Spin = 200f, Opacity = 0.2f });
                    for (int i = 0; i < 16; i++)
                    {
                        Vector2 p = Random.insideUnitCircle * r;
                        _g.Emit(new Glow
                        {
                            Pos = c + new Vector3(p.x, Random.Range(0f, 0.3f), p.y), Vel = up * Random.Range(6f, 11f), Size = Random.Range(0.1f, 0.2f), EndSize = 0.02f, Stretch = 5f, Life = Random.Range(0.25f, 0.5f), Drag = 2.5f,
                            Color = Tone(s, 2f), EndColor = Tone(s, 0.8f), Shape = GlowShape.Streak, Facing = GlowFacing.Velocity,
                        });
                    }
                    break;
                case Shape.Z:
                    _zapFrom = _hunter.Center;
                    _g.Flash(_zapFrom, Tone(s, 1.6f), 1.8f, 0.14f);
                    _g.Ring(c, Tone(s, 1.6f), 0.3f, 2.6f, 0.26f, true);
                    break;
                case Shape.Spiral:
                    _g.Ring(c, Tone(s, 1.5f), r * 2.4f, 0.6f, 0.4f, true);
                    _g.Flash(c + up * 0.6f, Tone(s, 1.2f), 1.6f, 0.16f);
                    break;
                default:
                    SkillBurst(s, c, r);
                    break;
            }
        }

        /// <summary>1 nhánh sét gãy khúc từ a tới b.</summary>
        private void Bolt(Vector3 a, Vector3 b)
        {
            Vector3 d = b - a, side = Vector3.Cross(d, Vector3.up).normalized;
            float len = d.magnitude;
            if (len < 0.05f) return;
            int n = Mathf.Clamp(Mathf.CeilToInt(len / 0.45f), 3, 9);
            Vector3 p = a;
            for (int i = 1; i <= n; i++)
            {
                float k = i / (float)n, amp = i == n ? 0f : 0.24f;
                Vector3 q = a + d * k + side * Random.Range(-amp, amp) + Vector3.up * (Random.Range(-amp, amp) + 0.35f * Mathf.Sin(k * Mathf.PI));
                _g.Beam(p, q, new Color(3.4f, 3.3f, 2.8f), 0.12f, 0.2f);
                _g.Beam(p, q, Tone(Shape.Z, 1.7f), 0.42f, 0.3f);
                p = q;
            }
            _g.Flash(b, Tone(Shape.Z, 1.4f), 1.2f, 0.12f);
            _g.Emit(new Glow { Pos = b, Size = 1.3f, EndSize = 1.5f, Life = 0.22f, Color = Tone(Shape.Z, 2f), EndColor = Tone(Shape.Z, 0.7f), Shape = GlowShape.Bolt, Angle = Random.Range(0f, 360f) });
            _g.Burst(b, Tone(Shape.Z, 2.4f), 7, 5.5f, 0.05f, 0.3f, Tone(Shape.Z, 1f), 5f, 1.2f, true);
        }

        /// <summary>Đang Bão nét: vòng phép lớn quay dưới đất, sao màu cuộn quanh bãi, vệt gió chém vụt qua. Bãi tối hẳn nên màu nổi lên hết.</summary>
        private void DrawStorm(float dt)
        {
            if (!Sim.Storming)
            {
                _stormAt = null;
                return;
            }
            float real = Time.unscaledDeltaTime;
            Vector3 c = Vector3.Lerp(_stormAt ?? _hunter.transform.position, _hunter.transform.position, 1f - Mathf.Exp(-real * 2.5f));   // bé vụt qua vụt lại, vòng phép chỉ trôi theo từ từ
            _stormAt = c;
            float beat = 0.85f + 0.15f * Mathf.Sin(_clock * 14f);
            _g.Draw(new Glow { Pos = c + Vector3.up * 0.12f, Size = 8f, Color = GlowFx.Hdr(StormHues[1], 0.17f * beat), Shape = GlowShape.Rune, Facing = GlowFacing.Ground, Angle = _clock * 40f });
            _g.Draw(new Glow { Pos = c + Vector3.up * 0.13f, Size = 3.6f, Color = GlowFx.Hdr(StormHues[0], 0.16f * beat), Shape = GlowShape.Rune, Facing = GlowFacing.Ground, Angle = -_clock * 65f });
            for (int n = Rate(ref _accStorm, 60f, real); n > 0; n--)
            {
                float a = Random.value * Mathf.PI * 2f, r = Random.Range(1.2f, 6f);
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                Color hue = StormHues[Random.Range(0, StormHues.Length)];
                _g.Emit(new Glow
                {
                    Pos = c + d * r + Vector3.up * Random.Range(0f, 1.4f), Vel = new Vector3(d.z, 0f, -d.x) * Random.Range(3f, 6f) - d * 1.2f + Vector3.up * Random.Range(0.6f, 2.4f), Size = Random.Range(0.18f, 0.46f), EndSize = 0.05f,
                    Life = Random.Range(0.5f, 0.9f), FadeIn = 0.15f, Color = GlowFx.Hdr(hue, 1.3f), EndColor = GlowFx.Hdr(hue, 0.6f), Shape = Random.value < 0.6f ? GlowShape.Star : GlowShape.Dot, Spin = 180f,
                });
            }
            for (int n = Rate(ref _accSlash, 7f, real); n > 0; n--)
            {
                float a = Random.Range(-35f, 35f) * Mathf.Deg2Rad;
                Vector3 d = (CamRight * Mathf.Cos(a) + Vector3.up * Mathf.Sin(a)) * 5.5f, at = c + new Vector3(Random.Range(-1.5f, 1.5f), Random.Range(0.3f, 1.8f), Random.Range(-3f, 3f));
                _g.Beam(at - d, at + d, GlowFx.Hdr(StormHues[Random.Range(0, StormHues.Length)], 0.8f), 0.24f, 0.3f, 0.02f);
            }
        }

        /// <summary>Mỗi khung hình: các cơn lốc đang quay.</summary>
        private void DrawTwisters(float dt)
        {
            if (Sim.Twisters.Count == 0) return;
            foreach (HuntSimulation.Twister t in Sim.Twisters)
            {
                float k = Mathf.Clamp01(t.Left / 0.4f) * Mathf.Clamp01((Sim.Config.Path.TwisterSeconds - t.Left) / 0.25f + 0.15f);
                Vector3 c = Ground(t.X, t.Y);
                _g.Draw(new Glow { Pos = c + Vector3.up * 0.02f, Size = t.Radius * 2f * k, Color = SkillTone(Shape.Spiral, 1.1f * k), Shape = GlowShape.Shock, Facing = GlowFacing.Ground, Angle = _clock * 260f, Opacity = 0.45f });
                for (int i = 0; i < 6; i++)   // phễu: dưới nhỏ trên to, mỗi tầng 1 vệt cong quay lệch nhau
                {
                    float h = 0.15f + i * 0.42f, r = (0.35f + 0.24f * i) * k, from = _clock * (900f - 60f * i) + i * 75f;
                    Vector3 at = c + new Vector3(Mathf.Sin(_clock * 5f + i * 0.6f) * 0.1f * i, h, Mathf.Cos(_clock * 4f + i * 0.6f) * 0.08f * i);
                    for (int s = 0; s < 2; s++)
                        _g.DrawArc(new ArcGlow
                        {
                            Center = at, U = Vector3.right, V = Vector3.forward, Radius = r, From = from + 180f * s, To = from + 180f * s + 140f, Width = 0.5f,
                            Color = SkillTone(Shape.Spiral, 2.1f * k), EndColor = SkillTone(Shape.Spiral, 0.9f * k), Opacity = 0.55f,
                        });
                }
                for (int n = Rate(ref _accTwist, 46f, dt); n > 0; n--)
                {
                    float a = Random.value * Mathf.PI * 2f, r = t.Radius * Random.Range(0.5f, 1f);
                    Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), swirl = new Vector3(d.z, 0f, -d.x);
                    _g.Emit(new Glow
                    {
                        Pos = c + d * r + Vector3.up * 0.15f, Vel = swirl * 5f - d * 3f + Vector3.up * Random.Range(1.5f, 4.5f), Size = 0.11f, EndSize = 0.02f, Stretch = 3.5f, Life = 0.4f,
                        Color = SkillTone(Shape.Spiral, 2f), EndColor = SkillTone(Shape.Spiral, 0.7f), Shape = GlowShape.Streak, Facing = GlowFacing.Velocity,
                    });
                }
            }
        }
    }
}
