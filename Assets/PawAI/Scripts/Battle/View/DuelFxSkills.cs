using System.Collections.Generic;
using PawAI.Core.Unity;
using UnityEngine;

namespace PawAI.Battle.View
{
    /// <summary>
    /// G96: hình của chiêu thêm trong 1vs1 / Leo tháp. Tung chiêu nào thì hình nét của chiêu đó bừng lên trên đầu bé (đối thủ tung gì cũng nhìn ra),
    /// bẫy nằm trên đất bằng chính hình của nó (của đối thủ thì viền đỏ), vòng suối, Bốn Lá, mèo thần đi theo bé. Tất cả qua GlowFx.
    /// </summary>
    public sealed partial class DuelFx
    {
        private readonly Dictionary<Shape, List<GPoint>> _outlines = new Dictionary<Shape, List<GPoint>>();

        private Color ToneOf(Side s, SkillId id, float k)
        {
            SkillInfo i = SkillBook.Get(id);
            Color c = i == null ? Color.white : ShapeLook.Of(i.Shape);
            return GlowFx.Hdr(i != null && i.Elemental ? Color.Lerp(c, s.Pal.Main, 0.55f) : c, k);
        }

        private void Outline(Shape s, Vector3 at, float size, Color c, float width, bool ground, float opacity)
        {
            if (!_outlines.TryGetValue(s, out List<GPoint> p))
            {
                List<GPoint> fit = RunePath.Fitted(s);
                _outlines[s] = p = new List<GPoint>(fit.Count > 7 ? (IEnumerable<GPoint>)RunePath.Even(fit, 22) : fit);
            }
            Camera cam = Camera.main;
            Vector3 u = ground || cam == null ? Vector3.right : cam.transform.right, v = ground ? Vector3.forward : Vector3.up;
            Vector3 At(GPoint g) => at + u * ((g.X - 0.5f) * size) + v * ((g.Y - 0.5f) * size);
            Vector3 a = At(p[0]);
            for (int i = 1; i < p.Count; i++)
            {
                Vector3 b = At(p[i]);
                _g.Draw(new Glow { Pos = (a + b) * 0.5f, Axis = (b - a) * 1.12f, Size = width, Color = c, Shape = GlowShape.Streak, Facing = GlowFacing.Axis, Opacity = opacity });
                a = b;
            }
        }

        /// <summary>Việc của chiêu thêm (vẽ thêm lên trên hiệu ứng chung).</summary>
        private void SkillEvent(DuelEvent e, Side s, DuelFighter f)
        {
            switch (e.Kind)
            {
                case HuntEventKind.ShapeHit:   // hồi sức, suối, bốn lá, mèo thần
                {
                    Vector3 c = CenterOf(s);
                    SkillInfo k = SkillBook.OfShape((Shape)e.Value);
                    if (k == null) return;
                    Color t = ToneOf(s, k.Id, 1.6f);
                    _g.Flash(c, t, 1.5f, 0.16f);
                    _g.Ring(FeetOf(s), t, 0.4f, 3f, 0.42f, true);
                    _g.Burst(c, t, 14, 2.6f, 0.08f, 0.6f, ToneOf(s, k.Id, 0.6f), -0.6f, 1.6f, true);
                    Mark(f.Side, k.Shape);
                    break;
                }
                case HuntEventKind.TrapSet:
                    _g.Ring(Ground(e.X, e.Y), ToneOf(s, (SkillId)e.Value, 1.3f), 0.3f, e.Amount * 1.8f, 0.35f, true);
                    Mark(f.Side, SkillBook.Get((SkillId)e.Value).Shape);
                    break;
                case HuntEventKind.TrapGone:
                {
                    Vector3 c = Ground(e.X, e.Y);
                    Color t = ToneOf(s, (SkillId)e.Value, e.Crit ? 1.7f : 0.6f);
                    _g.Ring(c, t, 0.4f, e.Amount * 2.2f, 0.36f, true);
                    if (!e.Crit) return;
                    _g.Flash(c + Vector3.up * 0.4f, t, e.Amount * 1.6f, 0.16f);
                    for (int i = 0; i < 10; i++)
                    {
                        float a = i / 10f * Mathf.PI * 2f;
                        Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * e.Amount * 0.6f;
                        _g.Beam(c + d * 0.5f, c + d + Vector3.up * Random.Range(0.6f, 1.1f), t, 0.16f, 0.28f);
                    }
                    if ((SkillId)e.Value == SkillId.Mine) s.Moves.Explode(c + Vector3.up * 0.4f, s.Pal, e.Amount * 0.7f, true);
                    Shake?.Invoke(0.06f);
                    break;
                }
                case HuntEventKind.Skill:
                    if (DuelMoves.IsExtra(DuelMoves.ActionOf(f.LastMove))) Mark(f.Side, SkillBook.Get(f.LastMove).Shape);
                    break;
                case HuntEventKind.Defend:
                    if (f.LastMove == SkillId.Leaf) Mark(f.Side, Shape.U);
                    break;
            }
        }

        private readonly Shape[] _mark = new Shape[2];
        private readonly float[] _markT = new float[2];

        private void Mark(int side, Shape s)
        {
            _mark[side] = s;
            _markT[side] = 0.9f;
        }

        private void DrawSkills(int side, float dt)
        {
            Side s = _sides[side];
            DuelFighter f = Sim.Fighters[side];
            Vector3 feet = FeetOf(s), up = Vector3.up;
            if (_markT[side] > 0f)   // hình nét vừa tung, nổi trên đầu
            {
                _markT[side] -= dt;
                float k = Mathf.Clamp01(_markT[side] / 0.35f), grow = 1f - Mathf.Clamp01((_markT[side] - 0.72f) / 0.18f);
                Outline(_mark[side], CenterOf(s) + up * (1f + 0.35f * (0.9f - _markT[side])), 0.7f * (0.5f + 0.5f * grow), ToneOf(s, SkillBook.OfShape(_mark[side])?.Id ?? SkillId.Slam, 1.9f * k), 0.09f, false, 0.25f * k);
            }
            if (f.OasisLeft > 0f && _still <= 0f)
            {
                float k = Mathf.Clamp01(f.OasisLeft / 0.5f);
                Vector3 c = Ground(f.OasisX, f.OasisY);
                for (int i = 0; i < 3; i++)
                {
                    float w = Mathf.Repeat(_clock * 0.55f + i / 3f, 1f);
                    _g.Draw(new Glow { Pos = c, Size = Sim.Config.OasisRadius * 2.7f * w, Color = ToneOf(s, SkillId.Oasis, k * (1f - w)), Shape = GlowShape.Ring, Facing = GlowFacing.Ground, Opacity = 0.2f });
                }
            }
            if (f.MightLeft > 0f && _still <= 0f)
                _g.Draw(new Glow { Pos = feet + up * 0.03f, Size = 1.9f, Color = ToneOf(s, SkillId.Might, Mathf.Clamp01(f.MightLeft / 0.6f)), Shape = GlowShape.Rune, Facing = GlowFacing.Ground, Angle = _clock * 90f, Opacity = 0.2f });
            if (f.SpiritLeft > 0f && _still <= 0f)
            {
                float k = Mathf.Clamp01(f.SpiritLeft / 0.4f), a = _clock * 2.6f;
                Vector3 at = feet + new Vector3(Mathf.Cos(a) * 0.9f, 1.1f + 0.1f * Mathf.Sin(_clock * 7f), Mathf.Sin(a) * 0.9f);
                _g.Draw(new Glow { Pos = at, Size = 1.4f, Color = ToneOf(s, SkillId.Spirit, 0.4f * k), Shape = GlowShape.Dot, Opacity = 0.3f * k });
                Outline(Shape.CatFace, at, 0.85f, ToneOf(s, SkillId.Spirit, 1.9f * k), 0.09f, false, 0.3f);
            }
        }

        private void DrawTraps()
        {
            if (_still > 0f) return;
            foreach (DuelTrap t in Sim.Traps)
            {
                Side s = _sides[t.Owner];
                Vector3 c = Ground(t.X, t.Y) + Vector3.up * 0.02f;
                float arm = 1f - Mathf.Clamp01(t.Arm / Sim.Config.TrapArm), beat = 0.8f + 0.2f * Mathf.Sin(_clock * 5f + t.Id), fade = t.Left < 1.5f ? 0.55f + 0.45f * Mathf.Sin(_clock * 12f) : 1f;
                Outline(SkillBook.Get(t.Skill).Shape, c, t.Radius * 1.3f, ToneOf(s, t.Skill, 1.5f * beat * fade * (0.35f + 0.65f * arm)), 0.1f, true, 0.35f);
                _g.Draw(new Glow
                {
                    Pos = c, Size = t.Radius * 2f / 0.74f * (0.5f + 0.5f * arm), Color = (t.Owner == _me ? ToneOf(s, t.Skill, 0.7f) : Danger * 0.8f) * beat * fade,
                    Shape = GlowShape.Ring, Facing = GlowFacing.Ground, Opacity = 0.2f,
                });
            }
        }
    }
}
