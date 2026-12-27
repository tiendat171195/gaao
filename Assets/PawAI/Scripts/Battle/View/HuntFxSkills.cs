using System.Collections.Generic;
using PawAI.Core.Unity;
using UnityEngine;
using Random = UnityEngine.Random;

namespace PawAI.Battle.View
{
    /// <summary>
    /// G96: hình của các chiêu học thêm (khiên lá, cào liên hoàn, hồi sức, bẫy, tiếng gầm, suối hồi, mưa, bốn lá, ngưng đọng, linh miêu).
    /// Bẫy và mèo thần vẽ chính hình người chơi vừa vẽ, bằng nét sáng: nhìn là biết chiêu nào. Tất cả qua GlowFx, không tạo vật thể.
    /// </summary>
    public sealed partial class HuntFx
    {
        private readonly Dictionary<Shape, List<GPoint>> _outlines = new Dictionary<Shape, List<GPoint>>();
        private float _accOasis, _accMight, _accFrost, _accPaw;
        private bool _pawSide;

        /// <summary>Màu của chiêu: chiêu hệ thì ngả theo hệ của bé.</summary>
        private Color SkillTone(Shape s, float k)
        {
            SkillInfo i = SkillBook.OfShape(s);
            return i != null && i.Elemental && _el != BattleElement.None ? GlowFx.Hdr(Color.Lerp(ShapeLook.Of(s), _pal.Main, 0.55f), k) : Tone(s, k);
        }

        /// <summary>Vẽ hình `s` bằng nét sáng, bề ngang `size` m: nằm trên đất hoặc dựng trước máy.</summary>
        private void Outline(Shape s, Vector3 at, float size, Color c, float width, bool ground, float turn = 0f, float opacity = 0f)
        {
            if (!_outlines.TryGetValue(s, out List<GPoint> p)) _outlines[s] = p = RunePath.Fitted(s).Count > 7 ? new List<GPoint>(RunePath.Even(RunePath.Fitted(s), 22)) : new List<GPoint>(RunePath.Fitted(s));
            Vector3 u = ground ? Vector3.right : CamRight, v = ground ? Vector3.forward : Vector3.up;
            float cs = Mathf.Cos(turn), sn = Mathf.Sin(turn);
            Vector3 At(GPoint g)
            {
                float x = (g.X - 0.5f) * size, y = (g.Y - 0.5f) * size;
                return at + u * (x * cs - y * sn) + v * (x * sn + y * cs);
            }
            Vector3 a = At(p[0]);
            for (int i = 1; i < p.Count; i++)
            {
                Vector3 b = At(p[i]);
                _g.Draw(new Glow { Pos = (a + b) * 0.5f, Axis = (b - a) * 1.12f, Size = width, Color = c, Shape = GlowShape.Streak, Facing = GlowFacing.Axis, Opacity = opacity });
                a = b;
            }
        }

        // ------------------------------------------------------------------ lúc ra chiêu

        private void SkillBurst(Shape s, Vector3 c, float r)
        {
            Vector3 up = Vector3.up, pet = _hunter.Center;
            switch (s)
            {
                case Shape.U:   // lá cuộn quanh mình
                    _g.Ring(pet, Tone(s, 1.4f), 0.4f, 2.2f, 0.35f);
                    for (int i = 0; i < 18; i++)
                    {
                        float a = i / 18f * Mathf.PI * 2f;
                        Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                        _g.Emit(new Glow { Pos = pet + d * 0.5f - up * 0.2f, Vel = new Vector3(-d.z, 0f, d.x) * 2.4f + up * Random.Range(0.4f, 1.4f), Size = 0.26f, EndSize = 0.12f, Life = 0.9f, Drag = 1.6f, Color = Tone(s, 1.3f), EndColor = Tone(s, 0.5f), Shape = GlowShape.Petal, Angle = Random.Range(0f, 360f), Spin = 260f, Opacity = 0.5f });
                    }
                    break;
                case Shape.W:   // 4 nhát chéo nối nhau
                    for (int i = 0; i < 4; i++)
                    {
                        float a = (i % 2 == 0 ? 58f : 122f) * Mathf.Deg2Rad;
                        Vector3 d = (CamRight * Mathf.Cos(a) + up * Mathf.Sin(a)) * 1.1f, at = c + CamRight * ((i - 1.5f) * 0.62f) + up * 0.7f;
                        _g.Beam(at - d, at + d, new Color(3.2f, 3f, 2.9f), 0.13f, 0.2f + 0.07f * i);
                        _g.Beam(at - d, at + d, Tone(s, 1.6f), 0.46f, 0.26f + 0.07f * i);
                    }
                    _g.Ring(c, Tone(s, 1.3f), 0.5f, r * 2f, 0.35f, true);
                    break;
                case Shape.Heart:   // tim bay lên
                    _g.Flash(pet, Tone(s, 1.1f), 1.8f, 0.2f);
                    for (int i = 0; i < 12; i++)
                        _g.Emit(new Glow { Pos = pet + new Vector3(Random.Range(-0.5f, 0.5f), Random.Range(-0.3f, 0.3f), Random.Range(-0.3f, 0.3f)), Vel = up * Random.Range(1.1f, 2.2f), Size = Random.Range(0.18f, 0.36f), EndSize = 0.05f, Life = Random.Range(0.7f, 1.2f), FadeIn = 0.15f, Color = Tone(s, 1.6f), EndColor = Tone(s, 0.6f), Shape = GlowShape.Heart, Opacity = 0.35f });
                    break;
                case Shape.M:   // sóng gầm dội ra 3 lớp
                    c = Ground(Sim.Hunter.X, Sim.Hunter.Y);
                    _g.Flash(pet, Tone(s, 1.5f), 2f, 0.14f);
                    for (int i = 0; i < 3; i++)
                    {
                        _g.Ring(c, Tone(s, 1.7f - 0.3f * i), 0.4f, r * (1.5f + 0.4f * i), 0.28f + 0.09f * i, true);
                        _g.Ring(pet, Tone(s, 1.2f - 0.2f * i), 0.3f, 1.4f + 0.8f * i, 0.24f + 0.08f * i);
                    }
                    _g.Burst(c + up * 0.1f, Dust, 16, 5.5f, 0.3f, 0.5f, Dust * 0.5f, -0.2f, 3f, opacity: 0.45f);
                    break;
                case Shape.Spring:
                    _g.Ring(c, SkillTone(s, 1.5f), 0.3f, r * 2.2f, 0.5f, true);
                    _g.Burst(c + up * 0.1f, SkillTone(s, 1.8f), 18, 4f, 0.09f, 0.7f, SkillTone(s, 0.7f), 7f, 0.8f, opacity: 0.3f);
                    break;
                case Shape.Crown:   // vương miện mọc trên trời rồi mưa rơi
                    for (int i = 0; i < 10; i++) _g.Twinkle(c + up * 3.2f + Jitter(1.2f), SkillTone(s, 2f), Random.Range(0.4f, 0.8f), Random.Range(0.4f, 0.8f));
                    _g.Ring(c + up * 3f, SkillTone(s, 1.6f), 0.4f, 3.4f, 0.5f, true);
                    break;
                case Shape.Clover:
                    _g.Ring(pet, Tone(s, 1.6f), 0.3f, 3f, 0.45f);
                    _g.Emit(new Glow { Pos = pet - up * 0.35f, Size = 1f, EndSize = 3.4f, Life = 0.7f, Color = Tone(s, 1.3f), EndColor = Tone(s, 0.3f), Shape = GlowShape.Rune, Facing = GlowFacing.Ground, Spin = 200f, Opacity = 0.2f });
                    break;
                case Shape.Gem:   // sóng lạnh quét cả bãi
                    _g.Flash(pet, Tone(s, 1.6f), 3f, 0.2f);
                    for (int i = 0; i < 3; i++) _g.Ring(Ground(Sim.Hunter.X, Sim.Hunter.Y), Tone(s, 1.5f - 0.3f * i), 0.5f, 9f + 3f * i, 0.5f + 0.12f * i, true);
                    break;
                case Shape.CatFace:
                    _g.Flash(c + up, SkillTone(s, 1.6f), 2.4f, 0.2f);
                    _g.Ring(c, SkillTone(s, 1.6f), 0.4f, 3.6f, 0.5f, true);
                    _g.Burst(c + up * 0.8f, SkillTone(s, 2f), 22, 4f, 0.1f, 0.7f, SkillTone(s, 0.8f), -0.6f, 1.6f, true);
                    break;
                case Shape.Triangle:
                case Shape.Square:
                case Shape.Hourglass:
                    _g.Ring(c, SkillTone(s, 1.4f), 0.3f, r * 1.8f, 0.35f, true);
                    break;
            }
        }

        private void TrapBurst(HuntEvent e)
        {
            var id = (SkillId)e.Value;
            Shape s = SkillBook.Get(id).Shape;
            Vector3 c = Ground(e.X, e.Y);
            if (!e.Crit)   // hết giờ: tan nhẹ
            {
                _g.Ring(c, SkillTone(s, 0.6f), e.Amount * 2f, 0.4f, 0.4f, true);
                return;
            }
            Color t = SkillTone(s, 1.6f);
            float r = id == SkillId.Thorns ? Sim.Config.Path.ThornsBurst : e.Amount;
            _g.Flash(c + Vector3.up * 0.4f, t, r * 1.5f, 0.16f);
            _g.Ring(c, t, 0.4f, r * 2.3f, 0.34f, true);
            if (id == SkillId.Net)   // lưới chụp xuống
            {
                for (int i = -2; i <= 2; i++)
                {
                    float o = i * r * 0.42f;
                    _g.Beam(c + new Vector3(-r, 0.5f, o), c + new Vector3(r, 0.5f, o), t, 0.12f, 0.6f);
                    _g.Beam(c + new Vector3(o, 0.5f, -r), c + new Vector3(o, 0.5f, r), t, 0.12f, 0.6f);
                }
                return;
            }
            if (id == SkillId.Mine)
            {
                Explode(c + Vector3.up * 0.4f, _el == BattleElement.None ? ElementPalette.Plain : _pal, r * 0.7f, true);
                _g.Beam(c, c + Vector3.up * 4f, t, 0.9f, 0.25f);
            }
            for (int i = 0; i < 10; i++)
            {
                float a = i / 10f * Mathf.PI * 2f;
                Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r * 0.6f;
                _g.Beam(c + d * 0.6f, c + d + Vector3.up * Random.Range(0.6f, 1.1f), t, 0.16f, 0.26f);   // gai đâm lên
            }
            _g.Burst(c + Vector3.up * 0.2f, SkillTone(s, 2.2f), 12, 6f, 0.07f, 0.4f, t, 8f, 1f, true);
        }

        // ------------------------------------------------------------------ mỗi khung hình

        private void DrawSkills(float dt)
        {
            HuntPathConfig pc = Sim.Config.Path;
            foreach (HuntSimulation.Trap t in Sim.Traps)
            {
                Shape s = SkillBook.Get(t.Skill).Shape;
                Vector3 c = Ground(t.X, t.Y) + Vector3.up * 0.04f;
                float show = Mathf.Clamp01((pc.TrapSeconds - t.Left) / 0.25f) * (t.Left < 2f ? 0.55f + 0.45f * Mathf.Sin(_clock * 12f) : 1f), beat = 0.8f + 0.2f * Mathf.Sin(_clock * 4f + t.Id);
                float size = t.Skill == SkillId.Thorns ? 0.95f : t.Radius * 1.25f;
                _g.Draw(new Glow { Pos = c, Size = t.Radius * 2.6f, Color = SkillTone(s, 0.4f * show), Shape = GlowShape.Dot, Facing = GlowFacing.Ground, Opacity = 0.3f * show });
                Outline(s, c + Vector3.up * 0.02f, size, SkillTone(s, 1.5f * show * beat), 0.1f, true, 0f, 0.35f);
                if (t.Skill == SkillId.Thorns)   // mấy cái gai nhú lên
                    for (int i = 0; i < 4; i++)
                    {
                        float a = i / 4f * Mathf.PI * 2f + t.Id;
                        Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * 0.2f;
                        _g.Draw(new Glow { Pos = c + d + Vector3.up * 0.16f, Axis = Vector3.up * 0.42f + d * 0.5f, Size = 0.12f, Color = SkillTone(s, 1.1f * show), Shape = GlowShape.Shard, Facing = GlowFacing.Axis, Opacity = 0.6f });
                    }
                else _g.Draw(new Glow { Pos = c, Size = t.Radius * 2f / 0.74f, Color = SkillTone(s, 0.5f * show * beat), Shape = GlowShape.Ring, Facing = GlowFacing.Ground, Opacity = 0.15f });
            }
            if (Sim.Oasis != null)
            {
                HuntSimulation.Helper o = Sim.Oasis;
                float k = Mathf.Clamp01(o.Left / 0.5f) * Mathf.Clamp01((pc.OasisSeconds - o.Left) / 0.3f);
                Vector3 c = Ground(o.X, o.Y) + Vector3.up * 0.03f;
                _g.Draw(new Glow { Pos = c, Size = o.Radius * 2.2f, Color = SkillTone(Shape.Spring, 0.55f * k), Shape = GlowShape.Dot, Facing = GlowFacing.Ground, Opacity = 0.45f * k });
                for (int i = 0; i < 3; i++)   // gợn sóng lan ra
                {
                    float w = Mathf.Repeat(_clock * 0.55f + i / 3f, 1f);
                    _g.Draw(new Glow { Pos = c + Vector3.up * 0.01f, Size = o.Radius * 2.7f * w, Color = SkillTone(Shape.Spring, 1f * k * (1f - w)), Shape = GlowShape.Ring, Facing = GlowFacing.Ground, Opacity = 0.2f });
                }
                for (int n = Rate(ref _accOasis, 16f, dt); n > 0; n--)
                {
                    Vector2 p = Random.insideUnitCircle * o.Radius;
                    bool heart = Random.value < 0.35f;
                    _g.Emit(new Glow { Pos = c + new Vector3(p.x, 0.05f, p.y), Vel = Vector3.up * Random.Range(0.7f, 1.6f), Size = heart ? 0.22f : 0.12f, EndSize = 0.03f, Life = 0.9f, FadeIn = 0.2f, Color = SkillTone(Shape.Spring, 1.6f), EndColor = SkillTone(Shape.Spring, 0.6f), Shape = heart ? GlowShape.Heart : GlowShape.Dot, Opacity = 0.2f });
                }
            }
            if (Sim.MightLeft > 0f)
            {
                float k = Mathf.Clamp01(Sim.MightLeft / 0.6f);
                _g.Draw(new Glow { Pos = _hunter.transform.position + Vector3.up * 0.04f, Size = 1.9f, Color = Tone(Shape.Clover, 1f * k), Shape = GlowShape.Rune, Facing = GlowFacing.Ground, Angle = _clock * 90f, Opacity = 0.2f });
                for (int n = Rate(ref _accMight, 14f, dt); n > 0; n--)
                    _g.Emit(new Glow { Pos = _hunter.transform.position + new Vector3(Random.Range(-0.4f, 0.4f), 0.05f, Random.Range(-0.4f, 0.4f)), Vel = Vector3.up * Random.Range(1.2f, 2.2f), Size = 0.2f, EndSize = 0.04f, Life = 0.6f, Color = Tone(Shape.Clover, 1.7f), EndColor = Tone(Shape.Clover, 0.6f), Shape = GlowShape.Petal, Angle = Random.Range(0f, 360f), Spin = 200f, Opacity = 0.25f });
            }
            if (Sim.FreezeLeft > 0f)
            {
                float k = Mathf.Clamp01(Sim.FreezeLeft / 0.4f);
                foreach (HuntMonster m in Sim.Monsters)   // mỗi con 1 viên ngọc lạnh bọc ngoài
                {
                    if (!m.IsAlive || !m.Entered) continue;
                    Vector3 at = W(m.X, m.Y, m.Size + m.Def.Flying);
                    Outline(Shape.Gem, at, m.Size * 2.9f, Tone(Shape.Gem, 1.1f * k), 0.07f, false, 0f, 0.15f);
                    _g.Draw(new Glow { Pos = at, Size = m.Size * 3f, Color = Tone(Shape.Gem, 0.3f * k), Shape = GlowShape.Dot, Opacity = 0.25f * k });
                }
                for (int n = Rate(ref _accFrost, 24f, dt); n > 0; n--)
                {
                    Vector2 p = Random.insideUnitCircle * 5f;
                    _g.Emit(new Glow { Pos = W(p.x, p.y, Random.Range(0.4f, 2.2f)), Vel = Vector3.down * 0.3f, Size = 0.16f, EndSize = 0.05f, Life = 0.8f, FadeIn = 0.3f, Color = Tone(Shape.Gem, 1.6f), EndColor = Tone(Shape.Gem, 0.6f), Shape = GlowShape.Star, Spin = 60f });
                }
            }
            if (Sim.Spirit != null)   // mặt mèo sáng lơ lửng chạy theo quái, để lại dấu chân
            {
                HuntSimulation.Helper o = Sim.Spirit;
                float k = Mathf.Clamp01(o.Left / 0.4f) * Mathf.Clamp01((pc.SpiritSeconds - o.Left) / 0.3f + 0.2f);
                Vector3 at = W(o.X, o.Y, 1.05f + 0.12f * Mathf.Sin(_clock * 7f));
                _g.Draw(new Glow { Pos = at, Size = 2.1f, Color = SkillTone(Shape.CatFace, 0.45f * k), Shape = GlowShape.Dot, Opacity = 0.35f * k });
                Outline(Shape.CatFace, at, 1.35f, SkillTone(Shape.CatFace, 2f * k), 0.13f, false, 0.06f * Mathf.Sin(_clock * 9f), 0.3f);
                for (int side = -1; side <= 1; side += 2)   // 2 mắt sáng
                    _g.Draw(new Glow { Pos = at + CamRight * (0.24f * side) - Vector3.up * 0.08f, Size = 0.26f, Color = new Color(3f, 3f, 2.6f) * k, Shape = GlowShape.Star });
                for (int n = Rate(ref _accPaw, 7f, dt); n > 0; n--)
                {
                    _pawSide = !_pawSide;
                    _g.Emit(new Glow { Pos = Ground(o.X, o.Y) + new Vector3(_pawSide ? 0.16f : -0.16f, 0.03f, 0f), Size = 0.42f, EndSize = 0.42f, Life = 0.9f, Color = SkillTone(Shape.CatFace, 1.2f), EndColor = SkillTone(Shape.CatFace, 0.2f), Shape = GlowShape.Paw, Facing = GlowFacing.Ground, Opacity = 0.3f });
                }
            }
        }
    }
}
