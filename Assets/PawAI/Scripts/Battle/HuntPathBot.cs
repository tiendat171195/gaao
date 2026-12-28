using System;
using System.Collections.Generic;
using PawAI.Core;

namespace PawAI.Battle
{
    /// <summary>Thói quen của 1 bàn tay vẽ: máy chơi đo cân bằng lấy theo tay nghề, bé tự đánh lấy theo cách chủ đã dạy (<see cref="HuntPilot"/>).</summary>
    public sealed class HuntHand
    {
        /// <summary>Tay nghề 0..1: vẽ nhanh, vẽ chuẩn, phản xạ.</summary>
        public float Skill;

        /// <summary>Xác suất: để ý vùng đỏ mà né / vẽ đúng hình phá ấn / khoanh khi thấy đàn đông / vẽ hình dù không ai mang ấn / chạm chạy vòng rồi mới vẽ tiếp.</summary>
        public float Dodge, Seal, Loop, Free, Roam;

        /// <summary>Hay vẽ hình nào khi được tự chọn: V, ∧, Z, xoắn ốc.</summary>
        public float[] Shapes = { 0.4f, 0.2f, 0.2f, 0.2f };

        /// <summary>1 đường chém nối nhiều nhất mấy con; bắt đầu từ con yếu máu nhất / mạnh nhất với xác suất bấy nhiêu (còn lại: con gần nhất).</summary>
        public int Chain;
        public float Weak, Strong;

        /// <summary>Vẽ nhanh bao nhiêu mét bãi mỗi giây. 0 = theo tay nghề (6–12). Đo người nắn nót thì đặt chậm hơn; vuốt né không tính.</summary>
        public float Pace;

        /// <summary>Nghỉ tay giữa 2 nét (giây). -1 = theo tay nghề.</summary>
        public float Rest = -1f;

        public static HuntHand Of(float skill)
        {
            float k = Math.Max(0f, Math.Min(1f, skill));
            return new HuntHand
            {
                Skill = k, Dodge = 0.25f + 0.65f * k, Seal = 0.55f + 0.4f * k, Loop = 0.3f + 0.45f * k, Free = 0.15f + 0.3f * k,
                Chain = 2 + (int)Math.Round(5f * k),
            };
        }
    }

    /// <summary>
    /// Người chơi máy của Săn quái (G70, C# thuần): test, đo cân bằng, và là bàn tay của bé lúc Tự đánh (G75). Tay nghề 0..1 quyết định để ý vùng đỏ, phản xạ, tay vẽ nhanh /
    /// chuẩn, biết nối nhiều con vào 1 nét và khoanh đàn. Vẽ mất thời gian thật như ngón tay người (≈ 6–12 m bãi mỗi giây).
    /// G74: cạn mực thì chạm để chạy (ra khỏi vùng đỏ, tới gần đàn kế).
    /// </summary>
    public sealed class HuntPathBot
    {
        private readonly float _skill;
        private readonly IRandom _rng;
        private readonly HuntStroke _stroke = new HuntStroke();
        private readonly List<PathPoint> _plan = new List<PathPoint>();
        private readonly Dictionary<int, float> _react = new Dictionary<int, float>();
        private readonly Dictionary<int, float> _seen = new Dictionary<int, float>();
        private float _think, _drawLeft, _drawTime, _tapT;
        private bool _drawing;

        public HuntPathBot(float skill, ulong seed) : this(HuntHand.Of(skill), seed) { }

        public HuntPathBot(HuntHand hand, ulong seed)
        {
            Hand = hand;
            _skill = hand.Skill;
            _rng = new SeededRandom(seed, 78UL);
            _think = 0.5f;
        }

        public HuntHand Hand { get; }

        /// <summary>Đang vẽ dở 1 nét; đã vẽ được mấy phần của <see cref="Plan"/>.</summary>
        public bool Drawing => _drawing;
        public float Drawn01 => _drawing && _drawTime > 0f ? Math.Max(0f, Math.Min(1f, 1f - _drawLeft / _drawTime)) : 0f;

        /// <summary>Bỏ nét đang vẽ (chủ lấy lại tay).</summary>
        public void Drop(HuntSimulation sim)
        {
            if (_drawing) sim.SetDrawing(false);
            _drawing = _stormOn = false;
        }

        /// <summary>Quái cách tâm ≤ bấy nhiêu mét thì gom được vào 1 vòng khoanh.</summary>
        private const float Ring = 1.45f;

        private float Rnd => (float)_rng.NextDouble();

        public void Act(HuntSimulation sim, float dt)
        {
            Hunter h = sim.Hunter;
            if (sim.Outcome != HuntOutcome.None || h.Action == HunterAction.Dead) return;
            if (sim.StormReady)
            {
                _drawing = false;
                sim.StartStorm();
            }
            if (sim.Storming)
            {
                if (StormFinger(sim, dt, out float fx, out float fy)) sim.StormMove(fx, fy);
                return;
            }
            if (_drawing)
            {
                if ((_drawLeft -= dt) > 0f) return;
                _drawing = false;
                _stroke.Clear();
                foreach (PathPoint p in _plan) _stroke.Add(p.X, p.Y, sim.InkReach, sim.Config.Path.StrokeMax);
                sim.Stroke(_stroke, _drawTime);
                Rest();
                return;
            }
            float seconds = 0f;
            if (TapOnly || !Think(sim, dt, out seconds))
            {
                if (Tap(sim, dt, out PathPoint to)) sim.MoveTo(to.X, to.Y);
                return;
            }
            _drawing = true;
            _drawTime = _drawLeft = seconds;
            sim.SetDrawing(true);
        }

        /// <summary>Nét vừa nghĩ ra (toạ độ bãi). Công cụ xem trước cho ngón tay giả đi theo nét này.</summary>
        public IReadOnlyList<PathPoint> Plan => _plan;

        private int _stormAim = -1;
        private float _fx, _fy;
        private bool _stormOn;

        /// <summary>Bão nét: ngón tay lia từ con này sang con khác. true = có chỗ mới.</summary>
        public bool StormFinger(HuntSimulation sim, float dt, out float x, out float y)
        {
            if (!_stormOn || sim.StormCuts == 0 && _stormAim < 0)
            {
                _fx = sim.Hunter.X;
                _fy = sim.Hunter.Y;
                _stormOn = true;
            }
            HuntMonster aim = null, far = null;
            float best = -1f;
            foreach (HuntMonster m in sim.Monsters)
            {
                if (!m.IsAlive || !m.Entered) continue;
                if (m.Id == _stormAim) aim = m;
                float d = Rnd * 3f + 2f - Math.Abs(HuntMath.Dist(m.X, m.Y, _fx, _fy) - 2f);   // con cách 1 quãng tay lia
                if (d <= best && far != null) continue;
                best = d;
                far = m;
            }
            if (aim == null || HuntMath.Dist(aim.X, aim.Y, _fx, _fy) < 0.3f) aim = far;
            x = _fx;
            y = _fy;
            if (sim.StormLeft <= dt * 1.5f) _stormOn = false;
            if (aim == null) return false;
            _stormAim = aim.Id;
            float step = (7f + 9f * _skill) * dt, dx = aim.X - _fx, dy = aim.Y - _fy, l = Math.Max(1e-3f, (float)Math.Sqrt(dx * dx + dy * dy));
            float over = Math.Min(step, l + 0.4f);
            _fx = x = _fx + dx / l * over;
            _fy = y = _fy + dy / l * over;
            return true;
        }

        /// <summary>Vẽ xong 1 nét: nghỉ tay, tay yếu nghỉ lâu hơn.</summary>
        public void Rest()
        {
            _think = Hand.Rest >= 0f ? 0.1f + Hand.Rest * (0.5f + Rnd) : 0.25f + (1.5f - 1.25f * _skill) * (0.4f + Rnd * 0.9f);
            _roam = Hand.Roam > 0f && Rnd < Hand.Roam;
        }

        private bool _roam;

        /// <summary>Nghĩ 1 nhịp lúc tay đang rảnh: true = có nét mới trong <see cref="Plan"/>, vẽ mất `seconds` giây.</summary>
        public bool Think(HuntSimulation sim, float dt, out float seconds)
        {
            Hunter h = sim.Hunter;
            seconds = 0f;
            _think -= dt;
            HuntMonster threat = Threat(sim);
            if (threat != null && sim.Ink >= sim.Config.Path.InkMinCost && !h.OnPath && !sim.Walking)
            {
                Escape(sim, threat);
                seconds = 0.1f + 0.1f * (1f - _skill);
                return true;
            }
            if (_think > 0f || h.OnPath && _skill < 0.6f || sim.QueuedStrokes > 0) return false;
            _thrifty = sim.Ink < 2.5f + 2f * _skill;   // cạn mực: chỉ còn vẽ hình (tốn ít mực)
            if (!Choose(sim)) return false;
            float len = 0f;
            for (int i = 1; i < _plan.Count; i++) len += HuntMath.Dist(_plan[i - 1].X, _plan[i - 1].Y, _plan[i].X, _plan[i].Y);
            seconds = 0.12f + len / (Hand.Pace > 0f ? Hand.Pace : 6f + 6f * _skill);
            return _plan.Count >= 2;
        }

        private HuntMonster Threat(HuntSimulation sim)
        {
            HuntMonster best = null;
            float urgent = float.MaxValue;
            foreach (HuntMonster m in sim.Monsters)
            {
                if (!m.IsAlive || !m.HasTelegraph || m.Phase != MonsterPhase.Windup)
                {
                    _react.Remove(m.Id);
                    continue;
                }
                if (!_react.TryGetValue(m.Id, out float delay))
                {
                    delay = Rnd < Hand.Dodge ? 0.15f + (0.15f + Rnd * 0.35f) * (1f - _skill) : -1f;
                    _react[m.Id] = delay;
                    _seen[m.Id] = sim.Time;
                }
                if (delay < 0f || sim.Time - _seen[m.Id] < delay) continue;
                float near = m.Telegraph.Distance(sim.Hunter.X, sim.Hunter.Y);
                foreach (HuntZone z in m.ExtraZones) near = Math.Min(near, z.Distance(sim.Hunter.X, sim.Hunter.Y));
                if (near > sim.Config.HunterSize * 0.6f + 0.05f) continue;
                float left = HandPlay.WindupLeftSeconds(m);
                if (left < urgent)
                {
                    urgent = left;
                    best = m;
                }
            }
            return best;
        }

        /// <summary>Vuốt ra khỏi vùng đỏ: thử 12 hướng, chọn hướng ra được, chém thêm được con nào thì hơn.</summary>
        private void Escape(HuntSimulation sim, HuntMonster t)
        {
            Hunter h = sim.Hunter;
            float best = float.MinValue, bx = 1f, by = 0f;
            for (int i = 0; i < 12; i++)
            {
                float a = i / 12f * (float)Math.PI * 2f + Rnd * 0.3f, dx = (float)Math.Cos(a), dy = (float)Math.Sin(a);
                float x = h.X + dx * 2.6f, y = h.Y + dy * 2.6f;
                sim.Arena.Clamp(ref x, ref y, sim.Config.HunterSize);
                float score = HuntMath.Dist(x, y, h.X, h.Y) * 0.4f + Rnd * 0.5f * (1f - _skill);
                foreach (HuntMonster m in sim.Monsters)
                    if (m.IsAlive && m.HasTelegraph && m.Telegraph.Touches(x, y, sim.Config.HunterSize * 0.6f)) score -= 4f;
                foreach (HuntZone z in t.ExtraZones)
                    if (z.Touches(x, y, sim.Config.HunterSize * 0.6f)) score -= 4f;
                if (score <= best) continue;
                best = score;
                bx = dx;
                by = dy;
            }
            _plan.Clear();
            _plan.Add(new PathPoint(h.X, h.Y));
            _plan.Add(new PathPoint(h.X + bx * 2.6f, h.Y + by * 2.6f));
        }

        private bool _thrifty;

        /// <summary>Chỉ chạm để chạy, không vẽ nét nào (đo: chạy vòng vòng thì không qua được màn).</summary>
        public bool TapOnly;

        /// <summary>Chạm để chạy: đang trong vùng đỏ mà hết mực thì chạy ra; hết mực / vắng quái thì tới gần đàn kế.</summary>
        public bool Tap(HuntSimulation sim, float dt, out PathPoint to)
        {
            to = default;
            Hunter h = sim.Hunter;
            if ((_tapT -= dt) > 0f || h.OnPath || sim.Walking || sim.QueuedStrokes > 0) return false;
            float x = h.X, y = h.Y;
            HuntMonster threat = Threat(sim);
            if (threat != null)
            {
                Escape(sim, threat);
                x = _plan[1].X;
                y = _plan[1].Y;
            }
            else
            {
                if (!TapOnly && !_roam && sim.Ink >= 2.5f + 2f * _skill) return false;
                float best = float.MaxValue;
                foreach (HuntMonster m in sim.Monsters)
                    if (m.IsAlive && m.Entered) Near(m.X, m.Y, 1.8f);
                if (best == float.MaxValue || best < 2.6f) return false;

                void Near(float px, float py, float keep)
                {
                    float d = HuntMath.Dist(px, py, h.X, h.Y);
                    if (d >= best || d < 0.4f) return;
                    best = d;
                    float k = Math.Max(0f, d - keep) / d;
                    x = h.X + (px - h.X) * k;
                    y = h.Y + (py - h.Y) * k;
                }
            }
            _tapT = 0.35f + (0.9f - 0.5f * _skill) * Rnd;
            _roam = false;
            to = new PathPoint(x, y);
            return true;
        }

        private bool Choose(HuntSimulation sim)
        {
            Hunter h = sim.Hunter;
            HuntConfig c = sim.Config;
            _plan.Clear();
            float jitter = 0.05f + 0.35f * (1f - _skill);
            var alive = new List<HuntMonster>();
            foreach (HuntMonster m in sim.Monsters)
                if (m.IsAlive && m.Entered) alive.Add(m);

            if (Care(sim, alive, jitter)) return true;
            if (Seals(sim, alive, jitter)) return true;
            if (_thrifty && !sim.ShapeReady(Shape.Circle)) return false;

            // khoanh: chỗ đông nhất (tay giỏi hay thấy hơn)
            float hx = 0f, hy = 0f, hub = -1f;   // hub = bán kính con ở tâm (-1 = chưa có chỗ đáng khoanh)
            int most = 0;
            foreach (HuntMonster b in alive)   // bị vây: khoanh ngay quanh mình
                if (HuntMath.Dist(h.X, h.Y, b.X, b.Y) <= Ring) most++;
            if (most > 0)
            {
                hx = h.X;
                hy = h.Y;
                hub = 0f;
            }
            foreach (HuntMonster a in alive)
            {
                int n = 0;
                foreach (HuntMonster b in alive)
                    if (HuntMath.Dist(a.X, a.Y, b.X, b.Y) <= Ring) n++;
                if (n > most)
                {
                    most = n;
                    hub = a.Size;
                    hx = a.X;
                    hy = a.Y;
                }
            }
            if (hub >= 0f && most >= 3 && sim.ShapeReady(Shape.Circle) && Rnd < Hand.Loop)
            {
                float r = Math.Max(0.9f, hub + 0.7f);
                foreach (HuntMonster b in alive)
                {
                    float d = HuntMath.Dist(hx, hy, b.X, b.Y);
                    if (d <= Ring) r = Math.Max(r, d + 0.35f);
                }
                if (r * 6.6f <= sim.Config.Path.StrokeMax)
                {
                    float a0 = (float)Math.Atan2(h.Y - hy, h.X - hx);
                    float ox = (Rnd - 0.5f) * jitter, oy = (Rnd - 0.5f) * jitter;
                    for (int i = 0; i <= 20; i++)
                    {
                        float a = a0 + i / 20f * 6.4f;
                        _plan.Add(new PathPoint(hx + ox + (float)Math.Cos(a) * r, hy + oy + (float)Math.Sin(a) * r));
                    }
                    return true;
                }
            }

            if (_thrifty) return false;

            if (alive.Count == 0) return false;

            // nối quái: con cướp tổ trước, rồi con gần nhất kế tiếp, tới khi hết mực (tay yếu nối ít con)
            float x = h.X, y = h.Y, ink = sim.InkReach;
            int max = Hand.Chain;
            _plan.Add(new PathPoint(x, y));
            HuntMonster single = null, lead = Lead(alive);
            for (int k = 0; k < max && alive.Count > 0; k++)
            {
                HuntMonster next = null;
                float bd = float.MaxValue;
                foreach (HuntMonster m in alive)
                {
                    float d = HuntMath.Dist(m.X, m.Y, x, y) - (m.Raider ? 2.5f : 0f);
                    if (d < bd)
                    {
                        bd = d;
                        next = m;
                    }
                }
                if (k == 0 && lead != null) next = lead;
                float real = HuntMath.Dist(next.X, next.Y, x, y);
                if (k > 0 && real > 3.2f) break;
                alive.Remove(next);
                single = k == 0 ? next : null;
                x = next.X + (Rnd - 0.5f) * 2f * jitter;
                y = next.Y + (Rnd - 0.5f) * 2f * jitter;
                _plan.Add(new PathPoint(x, y));
                ink -= real;
                if (ink < 1.5f) break;
            }
            // kéo dài qua con cuối; còn 1 con to thì vẽ qua lại
            PathPoint p1 = _plan[_plan.Count - 1], p0 = _plan[_plan.Count - 2];
            float ex = p1.X - p0.X, ey = p1.Y - p0.Y, el = Math.Max(0.01f, (float)Math.Sqrt(ex * ex + ey * ey));
            float over = single != null && single.HasPoise ? single.Size + 1.1f : 0.7f;
            _plan.Add(new PathPoint(p1.X + ex / el * over, p1.Y + ey / el * over));
            if (single != null && single.HasPoise && Rnd < 0.3f + 0.7f * _skill)
                _plan.Add(new PathPoint(p1.X - ex / el * over + ey / el * 0.5f, p1.Y - ey / el * over - ex / el * 0.5f));
            return true;
        }

        /// <summary>Chủ hay nhắm con yếu máu / con mạnh nhất trước thì bé cũng vậy. null = con gần nhất.</summary>
        private HuntMonster Lead(List<HuntMonster> alive)
        {
            if (Hand.Weak + Hand.Strong <= 0f) return null;
            float r = Rnd;
            if (r >= Hand.Weak + Hand.Strong) return null;
            HuntMonster best = null;
            float top = float.MinValue;
            foreach (HuntMonster m in alive)
            {
                float v = r < Hand.Weak ? -m.Hp01 : (m.Def.Boss ? 1000f : m.Elite ? 500f : 0f) + m.MaxHp * 0.01f;
                if (v <= top) continue;
                top = v;
                best = m;
            }
            return best;
        }

        /// <summary>
        /// Có con mang ấn: vẽ đúng hình của nhóm đông nhất, đặt hình ngay chỗ nhóm đó đứng. Tay yếu hay bỏ qua, có lúc vẽ hỏng.
        /// Không có ấn thì lâu lâu đổi hình cho lên nhịp.
        /// </summary>
        private bool Seals(HuntSimulation sim, List<HuntMonster> alive, float jitter)
        {
            HuntMonster lead = null;
            int most = 0;
            foreach (HuntMonster m in alive)
            {
                if (m.Seal == Shape.None) continue;
                int n = sim.Waiting(m.Seal) + (m.Raider ? 2 : 0) + (m.HasPoise ? 2 : 0);
                if (n <= most) continue;
                most = n;
                lead = m;
            }
            Shape s;
            if (lead != null && Rnd < Hand.Seal) s = lead.Seal;
            else if (alive.Count >= 3 && Rnd < Hand.Free)
            {
                lead = alive[(int)(Rnd * 0.999f * alive.Count)];
                s = Pick(sim);
                if (s == Shape.None) return false;
            }
            else return false;
            float cx = 0f, cy = 0f;
            int c = 0;
            foreach (HuntMonster m in alive)
                if (HuntMath.Dist(m.X, m.Y, lead.X, lead.Y) <= 1.8f)
                {
                    cx += m.X;
                    cy += m.Y;
                    c++;
                }
            Draw(s, cx / c, cy / c, (s == Shape.Spiral ? 1.05f : 1.15f) + 0.35f * Rnd, sim.Config.Path.ViewSquash, jitter * 0.55f);
            return true;
        }

        private static readonly Shape[] FreeShapes = { Shape.V, Shape.Caret, Shape.Z, Shape.Spiral };
        private readonly List<Shape> _pick = new List<Shape>();
        private readonly List<float> _odds = new List<float>();

        /// <summary>Tự chọn 1 chiêu đang sẵn: 4 hình đời đầu theo thói quen, chiêu học thêm từ G96 thì đều nhau (chiêu hồi, khiên có lúc riêng: <see cref="Care"/>). None = không có gì sẵn.</summary>
        private Shape Pick(HuntSimulation sim)
        {
            _pick.Clear();
            _odds.Clear();
            float sum = 0f, common = 0f;
            foreach (float w in Hand.Shapes) common += w;
            common = Math.Max(0.12f, common / Hand.Shapes.Length);
            foreach (SkillInfo k in SkillBook.All)
            {
                if (k.Type == SkillType.Heal || k.Type == SkillType.Guard || k.Shape == Shape.Circle || !sim.ShapeReady(k.Shape)) continue;
                int i = Array.IndexOf(FreeShapes, k.Shape);
                float w = i >= 0 ? Hand.Shapes[i] : common;
                _pick.Add(k.Shape);
                _odds.Add(w);
                sum += w;
            }
            float r = Rnd * sum;
            for (int i = 0; i < _pick.Count; i++)
                if ((r -= _odds[i]) < 0f) return _pick[i];
            return _pick.Count > 0 ? _pick[_pick.Count - 1] : Shape.None;
        }

        /// <summary>Lo thân trước: yếu máu thì vẽ hình hồi, bị vây thì bật khiên, đầy Nộ thì Tuyệt chiêu. Tay yếu hay quên.</summary>
        private bool Care(HuntSimulation sim, List<HuntMonster> alive, float jitter)
        {
            if (alive.Count == 0 || Rnd > 0.25f + 0.65f * _skill) return false;
            Hunter h = sim.Hunter;
            Shape s = Shape.None;
            float x = h.X, y = h.Y;
            int near = 0;
            foreach (HuntMonster m in alive)
                if (HuntMath.Dist(m.X, m.Y, x, y) <= 2.6f) near++;
            if (h.Hp01 < 0.6f) s = sim.ShapeReady(Shape.Heart) ? Shape.Heart : sim.ShapeReady(Shape.Spring) ? Shape.Spring : Shape.None;
            if (s == Shape.None && h.BuffLeft <= 0f && near >= 3) s = sim.ShapeReady(Shape.Infinity) ? Shape.Infinity : sim.ShapeReady(Shape.U) ? Shape.U : Shape.None;
            if (s == Shape.None && sim.ShapeReady(Shape.Star) && alive.Count >= 4)
            {
                s = Shape.Star;
                HuntMonster to = alive[(int)(Rnd * 0.999f * alive.Count)];
                x = to.X;
                y = to.Y;
            }
            if (s == Shape.None) return false;
            Draw(s, x, y, 1.15f, sim.Config.Path.ViewSquash, jitter * 0.55f);
            return true;
        }

        /// <summary>Hình `s` cỡ `r` (nửa bề ngang, m) quanh (cx, cy): kéo giãn bề dọc cho đúng dáng khi nhìn từ máy.</summary>
        private void Draw(Shape s, float cx, float cy, float r, float squash, float jitter)
        {
            _plan.Clear();
            float dx = 0f, dy = 0f;
            foreach (GPoint p in Dense(ShapeBook.Template(s)))
            {
                dx += (Rnd - 0.5f) * jitter * 0.7f - dx * 0.25f;   // tay run: lệch dần chứ không giật từng điểm
                dy += (Rnd - 0.5f) * jitter * 0.7f - dy * 0.25f;
                _plan.Add(new PathPoint(cx + (p.X - 0.5f) * 2f * r + dx, cy + (p.Y - 0.5f) * 2f * r / squash * 0.8f + dy));
            }
        }

        /// <summary>Thêm điểm vào giữa các đỉnh (chữ V chỉ có 3 đỉnh).</summary>
        private static List<GPoint> Dense(List<GPoint> t)
        {
            var d = new List<GPoint> { t[0] };
            for (int i = 1; i < t.Count; i++)
            {
                float x = t[i].X - t[i - 1].X, y = t[i].Y - t[i - 1].Y;
                int n = Math.Max(1, (int)(Math.Sqrt(x * x + y * y) / 0.12));
                for (int k = 1; k <= n; k++) d.Add(new GPoint(t[i - 1].X + x * k / n, t[i - 1].Y + y * k / n));
            }
            return d;
        }

        /// <summary>Đánh trọn 1 màn.</summary>
        public static HuntOutcome Play(HuntSimulation sim, HuntPathBot bot, out float hpLeft01)
        {
            float dt = sim.Config.TickSeconds;
            while (sim.Outcome == HuntOutcome.None)
            {
                bot?.Act(sim, dt);
                sim.Step();
            }
            hpLeft01 = sim.Hunter.Hp01;
            return sim.Outcome;
        }
    }
}
