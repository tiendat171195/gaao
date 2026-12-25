using System.Collections.Generic;
using PawAI.Core.Unity;
using UnityEngine;
using Random = UnityEngine.Random;

namespace PawAI.Battle.View
{
    /// <summary>
    /// G70 "Vẽ đường săn": phần hình của nét vẽ trên bãi (cùng lớp HuntFx, chỉ là hình):
    ///  * đang vẽ: dải sáng liền 3 lớp nằm trên đất (đốm sao chảy về phía ngón tay), chấm chạy từ bé tới đầu nét, mũi tên ở ngón tay, vòng vàng dưới con sắp bị chém,
    ///    khoanh kín thì vòng phép hiện lên trong vòng; cả bãi tối nhẹ cho nét nổi lên;
    ///  * đang lao: phần đường còn lại cháy dần, dải sáng kéo theo bé, vết cào đọng trên đất;
    ///  * chém / nhát kết / gom đàn / xoáy cào / trọn dãy quả.
    /// Điểm nét và danh sách quái do HuntScene đưa vào mỗi khung hình.
    /// </summary>
    public sealed partial class HuntFx
    {
        /// <summary>Nét đang vẽ (null = không vẽ) + đường bé sẽ chạy + quái trên đường / trong vòng khoanh.</summary>
        public HuntStroke Sketch;
        public HuntRoute Plot;
        public readonly List<HuntMonster> PlotCut = new List<HuntMonster>(), PlotRoped = new List<HuntMonster>();

        private readonly List<Vector3> _line = new List<Vector3>(128);
        private Vector3 _runFrom;
        private bool _running;
        private float _dim, _accInk;

        private readonly List<Vector3> _soft = new List<Vector3>(128);

        /// <summary>Đường ngón tay vừa đi thành đường trơn: bỏ điểm sát nhau, chia đều, xoa góc run tay.</summary>
        private List<Vector3> Smooth(List<Vector3> p)
        {
            _soft.Clear();
            if (p.Count == 0) return _soft;
            const float Step = 0.13f;
            _soft.Add(p[0]);
            float left = Step;
            for (int i = 1; i < p.Count; i++)
            {
                Vector3 a = p[i - 1], d = p[i] - a;
                float len = d.magnitude;
                for (; left <= len && _soft.Count < 400; left += Step) _soft.Add(a + d * (left / len));
                left -= len;
            }
            if ((p[p.Count - 1] - _soft[_soft.Count - 1]).sqrMagnitude > 1e-4f) _soft.Add(p[p.Count - 1]);
            for (int pass = 0; pass < 2; pass++)
            {
                Vector3 was = _soft[0];
                for (int i = 1; i < _soft.Count - 1; i++)
                {
                    Vector3 now = _soft[i];
                    _soft[i] = (was + now * 2f + _soft[i + 1]) * 0.25f;
                    was = now;
                }
            }
            return _soft;
        }

        private void DrawPath(float dt)
        {
            bool sketch = Sketch != null && Sketch.Count > 0 || Sim.Storming;
            _dim = Mathf.MoveTowards(_dim, sketch ? 1f : 0f, Time.unscaledDeltaTime * 7f);
            foreach (HuntMonster m in Sim.Monsters)   // quầng ấm dưới chân: quái nổi lên nền cỏ dù bãi đang tối
            {
                if (!m.IsAlive || !m.Entered || m.Def.Boss) continue;
                Color c = m.SealShown ? ShapeLook.Of(m.Seal) : new Color(1f, 0.36f, 0.26f);
                _g.Draw(new Glow { Pos = Ground(m.X, m.Y), Size = (m.Size + 0.3f) * 2.7f, Color = GlowFx.Hdr(c, m.SealShown ? 0.55f : 0.36f), Shape = GlowShape.Dot, Facing = GlowFacing.Ground, Opacity = 0.5f });
            }
            if (_dim > 0.01f) _g.Veil((Sim.Storming ? 0.6f : 0.3f) * _dim, Sim.Storming ? new Color(0.014f, 0.001f, 0.05f) : new Color(0.004f, 0.005f, 0.03f));   // tối hẳn thì hạt sáng mới rực; pha màu nhạt vào là cả bãi xám như sương
            if (Sim.Walking || Sim.Chasing >= 0) DrawGoal(MovePal);
            if (sketch && !Sim.Storming) DrawSketch(MovePal);
            DrawRun(MovePal, dt);
            DrawTwisters(dt);
            DrawStorm(dt);
            foreach (HuntMonster m in Sim.Monsters)   // vừa bị chém, đang chờ nhát kết: vết cào còn cháy trên người
            {
                if (!m.IsAlive || m.CutLeft <= 0f) continue;
                MonsterView v = _view(m.Id);
                if (v == null) continue;
                Vector3 toCam = Camera.main != null ? -Camera.main.transform.forward : Vector3.up;
                _g.Draw(new Glow
                {
                    Pos = v.Center + toCam * (0.35f + m.Size), Size = 0.75f + m.Size * 0.8f, Color = GlowFx.Hdr(MovePal.Core, 0.6f + 0.25f * Mathf.Sin(_clock * 40f)),
                    Shape = GlowShape.Claw, Angle = (m.Id % 2 == 0 ? 38f : -38f),
                });
            }
        }

        private void DrawSketch(ElementPalette pal)
        {
            bool whole = Plot != null && Plot.Whole;   // ra hình: chạy trọn nét, hết mực cũng không sao
            int ink = whole ? Sketch.Count : Sketch.InkCount;
            Color tone = whole ? GlowFx.Hdr(ShapeLook.Of(Plot.Seen), 1.5f) : pal.Main;   // đọc ra hình thì nét ngả màu hình đó: nhấc tay là biết ra gì
            Color main = whole ? Color.Lerp(pal.Main, tone, 0.75f) : pal.Main, core = whole ? Color.Lerp(pal.Core, tone, 0.55f) : pal.Core;
            float pulse = 0.9f + 0.1f * Mathf.Sin(_clock * 14f);
            _line.Clear();
            for (int i = ink - 1; i < Sketch.Count; i++) _line.Add(Ground(Sketch[i].X, Sketch[i].Y));
            if (ink < Sketch.Count) _g.DrawBand(Smooth(_line), 0.24f, GlowFx.Hdr(Danger, 0.6f), 0.3f);   // quá mực: đoạn này bé không chạy tới
            Vector3 tip = _line[_line.Count - 1];
            _line.Clear();
            for (int i = 0; i < ink; i++) _line.Add(Ground(Sketch[i].X, Sketch[i].Y));
            List<Vector3> way = Smooth(_line);
            _g.DrawBand(way, 1.25f, GlowFx.Hdr(main, 0.3f * pulse), 0.24f);
            _g.DrawBand(way, 0.52f, GlowFx.Hdr(main, 1.05f * pulse), 0.5f);
            _g.DrawBand(way, 0.2f, core, 0.25f);
            for (float k = Mathf.Repeat(_clock * 9f, 11f); k < way.Count - 1; k += 11f)   // đốm sáng chảy dọc nét về phía ngón tay
                _g.Draw(new Glow { Pos = way[(int)k] + Vector3.up * 0.02f, Size = 0.34f, Color = GlowFx.Hdr(core, 0.8f), Shape = GlowShape.Star, Facing = GlowFacing.Ground, Angle = _clock * 90f + k * 20f });

            // chấm chạy từ bé tới đầu nét
            Vector3 pet = Ground(Sim.Hunter.X, Sim.Hunter.Y), first = _line[0], to = first - pet;
            float dist = to.magnitude;
            if (dist > 0.7f)
            {
                int n = Mathf.Clamp(Mathf.CeilToInt(dist / 0.42f), 2, 24);
                for (int i = 0; i < n; i++)
                {
                    float k = (i + Mathf.Repeat(_clock * 2.4f, 1f)) / n;
                    _g.Draw(new Glow { Pos = pet + to * k, Size = 0.17f, Color = GlowFx.Hdr(core, 0.75f), Shape = GlowShape.Dot, Facing = GlowFacing.Ground, Opacity = 0.2f });
                }
            }
            _g.Draw(new Glow { Pos = first, Size = 0.5f, Color = GlowFx.Hdr(core, 0.8f), Shape = GlowShape.Ring, Facing = GlowFacing.Ground });

            // mũi tên ở ngón tay
            Vector3 dir = to;
            for (int i = _line.Count - 2; i >= 0; i--)
                if ((tip - _line[i]).sqrMagnitude > 0.12f)
                {
                    dir = tip - _line[i];
                    break;
                }
            if (dir.sqrMagnitude > 1e-4f)
            {
                dir.Normalize();
                Vector3 side = new Vector3(dir.z, 0f, -dir.x), nose = tip + dir * 0.34f;
                for (int s = -1; s <= 1; s += 2)   // 2 cánh hất ra sau, cong nhẹ như đuôi nét cọ
                {
                    _line.Clear();
                    for (int i = 0; i <= 6; i++) _line.Add(nose - dir * (0.1f * i) + side * (s * 0.012f * i * i));
                    _g.DrawBand(_line, 0.3f, GlowFx.Hdr(main, 1.1f), 0.45f);
                    _g.DrawBand(_line, 0.13f, core, 0.2f);
                }
            }
            _g.Draw(new Glow { Pos = tip + Vector3.up * 0.05f, Size = 0.75f * pulse, Color = GlowFx.Hdr(core, 0.8f), Shape = GlowShape.Star, Angle = _clock * 120f });
            if (Random.value < Time.unscaledDeltaTime * 40f)
                _g.Emit(new Glow
                {
                    Pos = tip + Jitter(0.12f), Vel = Vector3.up * Random.Range(0.6f, 1.6f) + Jitter(0.5f), Color = core, EndColor = GlowFx.Hdr(main, 0.4f), Size = 0.08f, EndSize = 0f,
                    Life = 0.45f, Drag = 2f,
                });

            if (Plot == null) return;
            if (Plot.Loop)
            {
                Vector3 c = Ground(Plot.CenterX, Plot.CenterY);
                float r = Plot.Radius;
                _g.Draw(new Glow { Pos = c, Size = r * 2.3f, Color = GlowFx.Hdr(main, 0.32f * pulse), Shape = GlowShape.Dot, Facing = GlowFacing.Ground, Opacity = 0.25f });
                _g.Draw(new Glow { Pos = c + Vector3.up * 0.01f, Size = r * 2.2f, Color = GlowFx.Hdr(core, 0.55f), Shape = GlowShape.Rune, Facing = GlowFacing.Ground, Angle = _clock * 70f });
                foreach (HuntMonster m in PlotRoped)
                    if (m.IsAlive) Marked(m, core, true);
            }
            foreach (HuntMonster m in PlotCut)
                if (m.IsAlive && !(Plot.Loop && PlotRoped.Contains(m))) Marked(m, Gold, false);
        }

        /// <summary>G74 chạm để chạy: vòng sáng ở chỗ sắp tới (chạm quái thì vòng bám dưới chân nó) + chấm dẫn đường.</summary>
        private void DrawGoal(ElementPalette pal)
        {
            HuntMonster prey = null;
            foreach (HuntMonster m in Sim.Monsters)
                if (m.Id == Sim.Chasing && m.IsAlive) prey = m;
            if (prey == null && !Sim.Walking) return;
            Vector3 at = prey != null ? Ground(prey.X, prey.Y) : Ground(Sim.WalkGoal.X, Sim.WalkGoal.Y);
            Color c = prey != null ? Gold : pal.Core;
            float beat = Mathf.Repeat(_clock * 1.8f, 1f), size = prey != null ? (prey.Size + 0.4f) * 2.6f : 1.15f;
            _g.Draw(new Glow { Pos = at, Size = size * (1.55f - 0.55f * beat), Color = GlowFx.Hdr(prey != null ? c : pal.Main, 0.75f * beat), Shape = GlowShape.Ring, Facing = GlowFacing.Ground, Opacity = 0.2f });   // vòng siết vào chỗ sắp tới
            if (prey != null) _g.Draw(new Glow { Pos = at, Size = size, Color = GlowFx.Hdr(c, 0.8f), Shape = GlowShape.Ring, Facing = GlowFacing.Ground, Angle = _clock * 80f, Opacity = 0.25f });
            else Paw(at, GlowFx.Hdr(c, 0.75f), 1f);
            Vector3 pet = Ground(Sim.Hunter.X, Sim.Hunter.Y), to = at - pet;
            int n = Mathf.Clamp(Mathf.FloorToInt(to.magnitude / 0.6f), 0, 18);
            for (int i = 1; i < n; i++)
                _g.Draw(new Glow { Pos = pet + to * ((i + Mathf.Repeat(_clock * 3f, 1f)) / (n + 1f)), Size = 0.13f, Color = GlowFx.Hdr(c, 0.6f), Shape = GlowShape.Dot, Facing = GlowFacing.Ground, Opacity = 0.2f });
        }

        /// <summary>Dấu bàn chân mèo in trên đất.</summary>
        private void Paw(Vector3 at, Color c, float k)
        {
            _g.Draw(new Glow { Pos = at + new Vector3(0f, 0.01f, -0.1f * k), Size = 0.46f * k, Color = c, Shape = GlowShape.Dot, Facing = GlowFacing.Ground, Opacity = 0.45f });
            for (int i = 0; i < 4; i++)
            {
                float a = (147f - 38f * i) * Mathf.Deg2Rad;
                _g.Draw(new Glow { Pos = at + new Vector3(Mathf.Cos(a) * 0.34f * k, 0.01f, Mathf.Sin(a) * 0.36f * k - 0.06f * k), Size = 0.22f * k, Color = c, Shape = GlowShape.Dot, Facing = GlowFacing.Ground, Opacity = 0.45f });
            }
        }

        /// <summary>Dấu dưới chân con sắp ăn đòn; trong vòng khoanh thì có thêm tia đứng.</summary>
        private void Marked(HuntMonster m, Color c, bool roped)
        {
            Vector3 at = Ground(m.X, m.Y);
            float size = (m.Size + 0.32f) * 2.5f * (1f + 0.07f * Mathf.Sin(_clock * 16f + m.Id));
            _g.Draw(new Glow { Pos = at, Size = size, Color = GlowFx.Hdr(c, 0.95f), Shape = GlowShape.Ring, Facing = GlowFacing.Ground, Angle = _clock * 90f, Opacity = 0.2f });
            _g.Draw(new Glow { Pos = at, Size = size * 0.8f, Color = GlowFx.Hdr(c, 0.3f), Shape = GlowShape.Dot, Facing = GlowFacing.Ground, Opacity = 0.2f });
            MonsterView v = _view(m.Id);
            if (roped || v == null || m.SealShown) return;   // còn ấn: huy hiệu đã ở trên đầu
            Vector3 head = v.transform.position + Vector3.up * (v.Height + 0.42f + m.Def.Flying + 0.05f * Mathf.Sin(_clock * 9f));
            _g.Draw(new Glow { Pos = head, Axis = new Vector3(0.18f, 0.24f, 0f), Size = 0.1f, Color = c, Shape = GlowShape.Streak, Facing = GlowFacing.Axis });
            _g.Draw(new Glow { Pos = head, Axis = new Vector3(-0.18f, 0.24f, 0f), Size = 0.1f, Color = c, Shape = GlowShape.Streak, Facing = GlowFacing.Axis });
        }

        /// <summary>Đang lao: phần đường phía trước + dải sáng sau lưng + vết cào đọng trên đất.</summary>
        private void DrawRun(ElementPalette pal, float dt)
        {
            HuntRoute r = Sim.Route;
            bool on = r != null || Sim.Storming;
            Vector3 now = W(Sim.Hunter.X, Sim.Hunter.Y, 0.3f);
            if (r != null)
            {
                _line.Clear();
                _line.Add(Ground(Sim.Hunter.X, Sim.Hunter.Y));
                float len = 0f;
                for (int i = 1; i < r.Points.Count; i++)
                {
                    len += Vector2.Distance(new Vector2(r.Points[i - 1].X, r.Points[i - 1].Y), new Vector2(r.Points[i].X, r.Points[i].Y));
                    if (len > Sim.RouteDone) _line.Add(Ground(r.Points[i].X, r.Points[i].Y));
                }
                List<Vector3> ahead = Smooth(_line);
                _g.DrawBand(ahead, 0.46f, GlowFx.Hdr(pal.Main, 0.6f), 0.3f);
                _g.DrawBand(ahead, 0.15f, GlowFx.Hdr(pal.Core, 0.8f), 0.1f);
            }
            if (!_running)
            {
                if (!on) return;
                _running = true;
                _runFrom = now;
                return;
            }
            Vector3 step = now - _runFrom;
            if (step.sqrMagnitude > 0.0025f)
            {
                Ribbon(_runFrom, now, pal);
                _runFrom = now;
            }
            if (!on) _running = false;
            for (int n = Rate(ref _accInk, 80f, dt); n > 0; n--)
                _g.Emit(new Glow
                {
                    Pos = now + Jitter(0.28f), Vel = -step.normalized * Random.Range(0.5f, 2f) + Vector3.up * Random.Range(0.2f, 1.2f), Color = pal.Core, EndColor = GlowFx.Hdr(pal.Main, 0.4f),
                    Size = 0.09f, EndSize = 0.01f, Life = Random.Range(0.25f, 0.5f), Drag = 2f, Gravity = _el == BattleElement.Water ? 5f : -0.6f,
                });
        }

        /// <summary>1 khúc dải sáng sau lưng bé (tan trong 1/3 giây) + vết cháy trên đất (lâu hơn).</summary>
        private void Ribbon(Vector3 a, Vector3 b, ElementPalette pal)
        {
            Vector3 d = b - a, mid = (a + b) * 0.5f;
            _g.Emit(new Glow
            {
                Pos = mid, Axis = d * 1.6f, Size = 0.72f, EndSize = 0.1f, Life = 0.34f, Color = GlowFx.Hdr(pal.Main, 0.85f), EndColor = GlowFx.Hdr(pal.Edge, 0.4f),
                Shape = GlowShape.Streak, Facing = GlowFacing.Axis, Opacity = pal.Body * 0.4f,
            });
            _g.Emit(new Glow { Pos = mid, Axis = d * 1.6f, Size = 0.2f, EndSize = 0.02f, Life = 0.24f, Color = pal.Core, EndColor = pal.Main, Shape = GlowShape.Streak, Facing = GlowFacing.Axis });
            float ang = Mathf.Atan2(d.z, d.x) * Mathf.Rad2Deg, len = d.magnitude * 1.5f;
            Vector3 side = new Vector3(d.z, 0f, -d.x).normalized;
            for (int i = -1; i <= 1; i++)
                _g.Emit(new Glow
                {
                    Pos = new Vector3(mid.x, _root.position.y + 0.02f, mid.z) + side * (i * 0.13f), Size = 0.1f, EndSize = 0.05f, Stretch = len / 0.1f, Angle = ang, Life = i == 0 ? 0.95f : 0.75f,
                    Color = GlowFx.Hdr(pal.Main, 0.7f), EndColor = GlowFx.Hdr(pal.Edge, 0.25f), Shape = GlowShape.Streak, Facing = GlowFacing.Ground, Opacity = 0.3f,
                });
        }

        // ================================================================== sự kiện

        private void OnPathEvent(HuntEvent e, Vector3 at)
        {
            ElementPalette pal = MovePal;
            Vector3 f = _hunter.Forward, pet = _hunter.Center;
            switch (e.Kind)
            {
                case HuntEventKind.MoveTo:   // lóe 1 cái ở chỗ vừa chạm
                {
                    Vector3 c = Ground(e.X, e.Y);
                    Color tone = e.Monster >= 0 ? Gold : pal.Core;
                    _g.Ring(c, tone, 0.2f, 1.7f, 0.3f, true);
                    _g.Burst(c + Vector3.up * 0.1f, tone, 6, 2.2f, 0.05f, 0.3f, pal.Main, 3f, 1.5f, true);
                    break;
                }
                case HuntEventKind.PathRun:
                {
                    Vector3 from = W(e.X, e.Y, 0.35f);
                    _runFrom = from;
                    _running = true;
                    _g.Ring(Ground(e.X, e.Y), pal.Main, 0.4f, 2.4f, 0.26f, true);
                    _g.Burst(Ground(e.X, e.Y) + Vector3.up * 0.1f, Dust, 8, 2.4f, 0.26f, 0.4f, Dust * 0.5f, -0.2f, 3f, opacity: 0.45f);
                    if (e.Value == 1) _g.Burst(from, new Color(2f, 2.4f, 2.8f), 10, 4f, 0.05f, 0.25f, null, 0f, 2f, true);
                    else _g.Flash(from, GlowFx.Hdr(pal.Core, 0.6f), 1f, 0.1f);
                    break;
                }
                case HuntEventKind.Slash:   // lưỡi sáng mảnh xuyên qua con quái theo hướng lao
                {
                    float tilt = e.Value % 2 == 0 ? 0.3f : -0.3f, long01 = Mathf.Min(1f, e.Value / 6f);
                    Vector3 d = (f + Vector3.up * tilt).normalized * (1.15f + 0.45f * long01);
                    _g.Beam(at - d, at + d, new Color(3.2f, 3.2f, 3.2f), 0.13f, 0.16f);
                    _g.Beam(at - d * 0.9f, at + d * 0.9f, pal.Main, 0.42f, 0.2f);
                    _g.Burst(at, pal.Core, 6, 5f, 0.05f, 0.26f, pal.Main, 3f, 1.5f, true);
                    break;
                }
                case HuntEventKind.Sweep:   // chạy xong: cả đường vừa chém lóe trắng rồi tới nhát kết
                {
                    HuntRoute r = Sim.LastRoute;
                    if (r == null) break;
                    float k = Mathf.Clamp01((e.Value - 1) / 5f);
                    Vector3 a = W(r.Points[0].X, r.Points[0].Y, 0.32f);
                    for (int i = 1; i < r.Points.Count; i++)
                    {
                        Vector3 b = W(r.Points[i].X, r.Points[i].Y, 0.32f);
                        if ((b - a).sqrMagnitude < 0.16f && i < r.Points.Count - 1) continue;
                        Vector3 grow = (b - a) * 0.17f;
                        _g.Beam(a - grow, b + grow, Color.Lerp(pal.Core, new Color(3f, 3f, 3f), 0.5f), 0.16f + 0.16f * k, 0.2f + 0.08f * k);
                        a = b;
                    }
                    _g.Twinkle(_hunter.Mouth + Vector3.up * 0.1f, Gold, 0.9f + 0.5f * k, 0.3f);
                    _g.Ring(Ground(e.X, e.Y), GlowFx.Hdr(Gold, 0.8f), 0.3f, 1.8f + k, 0.3f, true);
                    break;
                }
                case HuntEventKind.Loop:   // vòng siết lại, đàn bị hút vào giữa
                {
                    Vector3 c = Ground(e.X, e.Y);
                    float r = Mathf.Max(0.9f, e.Amount), t = Sim.Config.Path.PullSeconds;
                    ElementPalette p = e.Value == 2 ? ElementPalette.Rage : pal;
                    _g.Emit(new Glow { Pos = c, Size = r * 2.6f, EndSize = 0.5f, Life = t * 1.25f, Color = p.Core, EndColor = p.Main, Shape = GlowShape.Ring, Facing = GlowFacing.Ground, Opacity = 0.3f });
                    _g.Emit(new Glow { Pos = c + Vector3.up * 0.01f, Size = r * 2.4f, EndSize = r * 1.5f, Life = t * 2.4f, Color = GlowFx.Hdr(p.Main, 0.9f), EndColor = GlowFx.Hdr(p.Edge, 0.4f), Shape = GlowShape.Rune, Facing = GlowFacing.Ground, Spin = 420f, Opacity = 0.2f });
                    int n = 22;
                    for (int i = 0; i < n; i++)
                    {
                        float a = i / (float)n * Mathf.PI * 2f;
                        Vector3 d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)), swirl = new Vector3(-d.z, 0f, d.x);
                        _g.Emit(new Glow
                        {
                            Pos = c + d * r + Vector3.up * Random.Range(0.1f, 0.6f), Vel = (-d * r + swirl * (r * 0.6f)) / t, Size = 0.12f, EndSize = 0.05f, Stretch = 4f, Life = t,
                            Color = p.Core, EndColor = p.Main, Shape = GlowShape.Streak, Facing = GlowFacing.Velocity,
                        });
                    }
                    break;
                }
                case HuntEventKind.Trail:   // hái trọn dãy bằng 1 nét
                    _g.Flash(pet, Berry.Core, 1.6f, 0.16f);
                    _g.Ring(Ground(e.X, e.Y), Berry.Core, 0.4f, 3.6f, 0.45f, true);
                    _g.Burst(pet, Berry.Core, 22, 4f, 0.08f, 0.7f, Berry.Main, 5f, 1.2f);
                    for (int i = 0; i < 8; i++) _g.Twinkle(pet + Jitter(0.9f), Gold, Random.Range(0.3f, 0.6f), Random.Range(0.3f, 0.6f));
                    break;
                default:
                    OnShapeEvent(e, at);
                    break;
            }
        }

        /// <summary>Nhát kết nổ trên 1 con: 2 nhát chéo thành X, vòng nổ màu hệ, tia văng.</summary>
        private void FinisherFx(Vector3 at, bool crit, bool storm)
        {
            ElementPalette pal = MovePal;
            if (storm)   // hết Bão nét: cả bãi đã có vệt xẻ chéo, mỗi con chỉ nổ gọn
            {
                _g.Ring(at, StormGlow, 0.3f, 1.8f, 0.26f);
                _g.Burst(at, StormHot, 10, 6f, 0.07f, 0.45f, StormGlow, 6f, 1.2f, true);
                _g.Twinkle(at + Vector3.up * 0.2f, Gold, 0.9f, 0.35f);
                return;
            }
            Vector3 right = CamRight, up = Vector3.up;
            Color hot = crit ? Gold : pal.Core;
            float k = Mathf.Clamp01((Sim.LastSweep - 1) / 6f), big = 1.35f + 0.55f * k;
            float thin = 1f - 0.45f * k;   // nhiều con nổ một lúc thì mỗi con sáng bớt, khỏi trắng xoá cả màn
            for (int s = -1; s <= 1; s += 2)
            {
                Vector3 d = (right * s + up * 0.85f).normalized * big;
                _g.Beam(at - d, at + d, GlowFx.Hdr(new Color(3.4f, 3.2f, 3f), thin), 0.2f, 0.24f);
                _g.Beam(at - d, at + d, GlowFx.Hdr(pal.Main, 1.1f * thin), 0.72f, 0.32f);
            }
            _g.Flash(at, GlowFx.Hdr(hot, 0.75f * thin), 1.5f + 0.5f * k, 0.13f);
            _g.Ring(at, pal.Main, 0.3f, 2.4f + k, 0.3f);
            _g.Ring(Ground(at.x - _root.position.x, at.z - _root.position.z), GlowFx.Hdr(pal.Edge, 0.9f), 0.4f, 3f + k, 0.42f, true);
            _g.Burst(at, hot, 16, 6.5f, 0.075f, 0.45f, pal.Main, 6f, 1.2f, true);
            for (int i = 0; i < 4; i++)   // sao nhỏ văng lên rồi tắt: nhát kết thấy rõ dù cả đám nổ cùng lúc
                _g.Emit(new Glow
                {
                    Pos = at + Jitter(0.2f), Vel = Jitter(2.6f) + up * Random.Range(1.5f, 3.4f), Size = Random.Range(0.26f, 0.42f), EndSize = 0.04f, Life = Random.Range(0.4f, 0.7f),
                    Color = i % 2 == 0 ? Gold : pal.Core, EndColor = pal.Main, Shape = GlowShape.Star, Angle = Random.Range(0f, 90f), Spin = Random.Range(-220f, 220f), Drag = 2.2f, Gravity = 4f,
                });
            ElementSpark(at, 6);
        }

        /// <summary>Xoáy cào: 3 vệt vuốt quét trọn vòng quanh đàn vừa gom.</summary>
        private void WhirlFx(Vector3 c, float r)
        {
            ElementPalette pal = MovePal;
            for (int i = 0; i < 3; i++)
            {
                float from = i * 120f + Random.Range(-20f, 20f), rad = Mathf.Max(0.8f, r) * (0.75f + 0.22f * i);
                Vector3 at = c + Vector3.up * (0.2f + 0.25f * i);
                _g.Arc(new ArcGlow
                {
                    Center = at, U = Vector3.right, V = Vector3.forward, Radius = rad, From = from, To = from + 330f, Width = 0.6f, Sweep = 0.17f + 0.03f * i, Life = 0.44f + 0.04f * i,
                    Color = pal.Main, EndColor = GlowFx.Hdr(pal.Edge, 0.4f), Opacity = pal.Body * 0.4f, Grow = 0.25f,
                });
                _g.Arc(new ArcGlow
                {
                    Center = at, U = Vector3.right, V = Vector3.forward, Radius = rad + 0.08f, From = from, To = from + 330f, Width = 0.2f, Sweep = 0.16f + 0.03f * i, Life = 0.34f + 0.04f * i,
                    Color = new Color(3f, 3f, 3f), EndColor = pal.Core, Grow = 0.25f,
                });
            }
        }
    }
}
