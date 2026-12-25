using System.Collections.Generic;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Garden.View;
using PawAI.Pet.View;
using UnityEngine;

namespace PawAI.Battle.View
{
    /// <summary>
    /// Màn Săn quái, phần ngón tay (G70): đọc ngón tay thành nét trên bãi, cho xem trước con nào sắp trúng, nhấc tay thì giao nét cho trận;
    /// chữ / tiếng / rung cho quét, nhát kết, khoanh, trọn dãy quả. Luật ở HuntSimulation.Path.
    /// G74: chạm tại chỗ thì bé chạy tới đó (chạm quái = tới cào nó); phân biệt chạm với vẽ ở <see cref="PathTouch"/>.
    /// G75: lúc bé Tự đánh thì nét bé đang vẽ cũng hiện ra y như ngón tay bạn; chạm vào bãi là lấy lại tay.
    /// </summary>
    public sealed partial class HuntScene
    {
        private static readonly Color CutColor = new Color(1f, 0.89f, 0.48f), RopeColor = new Color(0.7f, 0.95f, 1f), UltColor = new Color(1f, 0.66f, 0.3f),
                                      CoolColor = new Color(0.74f, 0.76f, 0.84f), KittenColor = new Color(1f, 0.62f, 0.82f), FruitColor = new Color(1f, 0.8f, 0.55f);

        private bool _drawing, _wasLoop, _wasSeal;
        private readonly HuntStroke _stroke = new HuntStroke();
        private readonly PathTouch _touch = new PathTouch();
        private readonly CardTouch _card = new CardTouch();   // ngón tay đặt lên lá bùa: chạm / kéo lên = chọn chiêu
        private readonly RuneTrace _trace = new RuneTrace();   // nét sáng của lá bùa đang chọn
        private float _plotAt, _idleT, _finishShown = -1f, _pathHurtT, _wordAt = -9f;
        private int _plotPoints, _plotHits;
        private Vector2 _finger;

        private const string HowToKey = "hunt_path2";   // 2: G74 thêm chạm để chạy, ai xem mẹo cũ rồi vẫn xem lại 1 lần

        /// <summary>Tên việc sẽ xảy ra khi khoanh: 0 xoáy cào, 1 chiêu hệ, 2 Tuyệt chiêu (chưa có thì về xoáy cào).</summary>
        private string LoopName(int move)
        {
            HuntSimulation sim = _session.Sim;
            if (move == 2 && sim.UltimateDef != null) return sim.UltimateDef.Name;
            return move >= 1 && sim.SkillDef != null ? sim.SkillDef.Name : "xoáy cào";
        }

        private void ReadPath()
        {
            HuntSimulation sim = _session.Sim;
            PointerSample p = _input.Read();
            float now = Time.unscaledTime;
            if (_session.Finished || _hud.ResultShown)
            {
                _touch.Cancel();
                StopDrawing();
                DropCard();
                ClosePick();
                return;
            }
            if (_session.Auto)
            {
                bool taken = p.Phase == PointerPhase.Began && p.Position.y <= Screen.height * 0.9f && (!_hud.IsOverButton(p.Position) || _hud.IsOverStorm(p.Position));
                if (!taken)
                {
                    ClosePick();
                    ShowPilot(now);
                    return;
                }
                _session.TakeBack();   // chạm vào bãi = lấy lại tay, nét của bạn bắt đầu luôn từ cú chạm này
                StopDrawing();
            }
            if (ReadStorm(p))
            {
                DropCard();
                ClosePick();
                return;
            }
            float hgt = Mathf.Max(1f, Screen.height);
            switch (p.Phase)
            {
                case PointerPhase.Began:
                    StopDrawing();
                    _touch.Cancel();
                    DropCard();
                    if (_hud.IsOverButton(p.Position) || p.Position.y > Screen.height * 0.9f) break;
                    int card = System.Array.IndexOf(ShapeLook.All, _hud.ChipAt(p.Position));
                    if (card >= 0)
                    {
                        _card.Begin(card, p.Position.x / hgt, p.Position.y / hgt, now);
                        break;
                    }
                    _touch.Begin(p.Position.x / hgt, p.Position.y / hgt, now);
                    break;
                case PointerPhase.Moved:
                    MoveCard(p.Position, now, hgt);
                    Follow(p.Position, now, hgt);
                    break;
                case PointerPhase.Ended:
                    MoveCard(p.Position, now, hgt);
                    if (_card.Down)
                    {
                        Shape s = ShapeLook.All[_card.Card];
                        CardTouch.Result r = _card.End();
                        DropCard();
                        if (r != CardTouch.Result.Back) PickCard(s);
                        break;
                    }
                    Follow(p.Position, now, hgt);
                    switch (_touch.End())
                    {
                        case PathTouch.Result.Tap:
                            Tapped(p.Position);
                            break;
                        case PathTouch.Result.Stroke:
                            Release(p.Position, now);
                            break;
                    }
                    break;
                default:   // mất ngón tay mà không có tin nhấc tay (cuộc gọi tới, chuyển app): bỏ nét, không để bé đứng ngắm mãi
                    _touch.Cancel();
                    StopDrawing();
                    DropCard();
                    break;
            }
            TickPick(hgt);
            if (_drawing) Preview(now, _touch.Seconds(now));
            else if (sim.Route == null) IdleHint();
        }

        /// <summary>Bé đang tự vẽ: nét chạy ra dần trên bãi, có dấu dưới con sắp trúng như lúc bạn vẽ.</summary>
        private void ShowPilot(float now)
        {
            HuntPilot p = _session.Pilot;
            HuntSimulation sim = _session.Sim;
            if (p == null || !p.Drawing || p.Plan.Count < 2 || sim.Storming)
            {
                StopDrawing();
                return;
            }
            float total = 0f;
            for (int i = 1; i < p.Plan.Count; i++) total += HuntMath.Dist(p.Plan[i - 1].X, p.Plan[i - 1].Y, p.Plan[i].X, p.Plan[i].Y);
            float left = total * p.Drawn01;
            if (_fx.Sketch == null)   // nét mới
            {
                _wasLoop = _wasSeal = false;
                _plotHits = _plotPoints = 0;
            }
            _stroke.Clear();
            PathPoint tip = p.Plan[0];
            _stroke.Add(tip.X, tip.Y, sim.InkReach, sim.Config.Path.StrokeMax);
            for (int i = 1; i < p.Plan.Count && left > 0f; i++)
            {
                PathPoint a = p.Plan[i - 1], b = p.Plan[i];
                float d = HuntMath.Dist(a.X, a.Y, b.X, b.Y), k = d > left ? left / d : 1f;
                tip = new PathPoint(a.X + (b.X - a.X) * k, a.Y + (b.Y - a.Y) * k);
                _stroke.Add(tip.X, tip.Y, sim.InkReach, sim.Config.Path.StrokeMax);
                left -= d;
            }
            if (_cam != null) _finger = _cam.WorldToScreenPoint(ArenaPos + new Vector3(tip.X, 0f, tip.Y));
            Preview(now, 1f);
        }

        /// <summary>Ngón tay đi tiếp: chưa rời chỗ chạm thì đợi, rời rồi thì thành nét vẽ (gồm cả đoạn vừa đi).</summary>
        private void Follow(Vector2 at, float now, float hgt)
        {
            if (!_touch.Down) return;
            if (_touch.Move(at.x / hgt, at.y / hgt, now))
            {
                _drawing = true;
                _wasLoop = _wasSeal = false;
                _plotHits = _plotPoints = 0;
                _stroke.Clear();
                _session.Draw(true);
                _trace.Begin(_touch.StartX, _touch.StartY);
                _layer.Begin(new Vector2(_touch.StartX, _touch.StartY) * hgt);
                foreach (GPoint g in _touch.Held) Extend(new Vector2(g.X, g.Y) * hgt);
            }
            else if (_drawing) Extend(at);
        }

        /// <summary>Nhấc tay sau khi vẽ: giao nét cho trận.</summary>
        private void Release(Vector2 at, float now)
        {
            float length = _stroke.Length;
            if (_trace.Tried && _session.Sim.Plot(_stroke, _touch.Seconds(now)).Seen == Shape.None)   // đang lần theo mà nhấc tay sớm: cho vẽ lại, không tốn mực
            {
                _trace.Release();
                StopDrawing();
                _layer.Say(at, "Chưa hết nét, vẽ lại nhé", new Color(0.95f, 0.9f, 0.75f));
                return;
            }
            bool ok = _session.Stroke(_stroke, _touch.Seconds(now));
            _trace.Release();
            StopDrawing();
            if (ok)
            {
                _idleT = 0f;
                return;
            }
            if (length < 0.35f) return;
            _layer.Say(at, "Hết mực, chờ chút!", new Color(1f, 0.6f, 0.55f));
            _hud.InkDry();
            Sfx.Play(SoundId.Wrong, 0.25f, 1.3f);
        }

        /// <summary>Chạm tại chỗ: trúng quái thì bé tới cào con đó, còn lại thì bé chạy tới đó.</summary>
        private void Tapped(Vector2 at)
        {
            HuntMonster m = MonsterAt(at);
            if (!GroundAt(at, out float x, out float y) || !_session.MoveTo(x, y, m != null ? m.Id : -1)) return;
            _idleT = 0f;
        }

        /// <summary>Con quái ngay dưới ngón tay (đo trên màn hình, cả thân chứ không chỉ chỗ chân đứng); null = chạm vào đất.</summary>
        private HuntMonster MonsterAt(Vector2 at)
        {
            HuntMonster hit = null;
            float best = 1f;
            foreach (KeyValuePair<int, MonsterView> kv in _monsters)
            {
                MonsterView v = kv.Value;
                if (v == null || !v.Monster.IsAlive || !v.Monster.Entered) continue;
                Vector3 c = _cam.WorldToScreenPoint(v.Center);
                if (c.z <= 0f) continue;
                float body = Mathf.Abs(_cam.WorldToScreenPoint(v.Center + _cam.transform.up * (v.Monster.Size + 0.12f)).y - c.y);
                float d = Vector2.Distance(at, new Vector2(c.x, c.y)) / Mathf.Max(body, Screen.height * 0.016f);
                if (d >= best) continue;
                best = d;
                hit = v.Monster;
            }
            return hit;
        }

        /// <summary>
        /// Ngón tay tới đâu, nét dài tới đó (kéo ra ngoài bãi thì nét đi dọc mép). Quá mực vẫn ghi: vẽ ra hình thì dùng trọn nét,
        /// không ra hình thì bé chỉ chạy tới chỗ hết mực (phần quá vẽ mờ đỏ). Hình thì đọc theo đúng chỗ ngón tay trên màn.
        /// </summary>
        private void Extend(Vector2 screen)
        {
            _finger = screen;
            _layer.Move(screen);
            float hgt = Mathf.Max(1f, Screen.height);
            _stroke.See(screen.x / hgt, screen.y / hgt);
            _trace.Move(screen.x / hgt, screen.y / hgt);
            _stroke.Aim(_trace.Shape, _trace.Done);
            if (!GroundAt(screen, out float x, out float y)) return;
            HuntSimulation sim = _session.Sim;
            sim.Arena.Clamp(ref x, ref y, sim.Config.HunterSize);
            _stroke.Add(x, y, sim.InkReach, sim.Config.Path.StrokeMax);
        }

        /// <summary>Con nào trên đường, vòng đã kín chưa: sáng dấu dưới chân + số cạnh ngón tay + tiếng "tinh" cao dần.</summary>
        private void Preview(float now, float seconds)
        {
            HuntSimulation sim = _session.Sim;
            if (_fx.Plot == null || (_stroke.Count != _plotPoints && now - _plotAt > 0.03f) || now - _plotAt > 0.12f)
            {
                _plotAt = now;
                _plotPoints = _stroke.Count;
                _fx.Sketch = _stroke;
                HuntRoute r = _stroke.Count >= 2 ? sim.Plot(_stroke, seconds) : null;
                _fx.Plot = r;
                _fx.PlotCut.Clear();
                _fx.PlotRoped.Clear();
                if (r != null && !r.Flick)
                {
                    sim.Hits(r, _fx.PlotCut);
                    if (r.Strike) sim.Roped(r, _fx.PlotRoped);
                }
            }
            int cut = _fx.PlotCut.Count, roped = _fx.PlotRoped.Count;
            int fruits = _fx.Plot != null && sim.Pickups.Count > 0 ? sim.Fruits(_fx.Plot) : 0;
            bool loop = _fx.Plot != null && _fx.Plot.Loop && roped > 0;
            if (cut + fruits > _plotHits) Sfx.Note(SoundId.Note, cut + fruits - 1, 0.4f);
            _plotHits = cut + fruits;
            if (loop && !_wasLoop) Sfx.Play(SoundId.DrawOk, 0.45f);
            _wasLoop = loop;
            int move = sim.LoopMove;
            Shape shape = _fx.Plot != null ? _fx.Plot.Seen : Shape.None;
            bool strike = _fx.Plot != null && _fx.Plot.Strike;
            _layer.Tone(shape != Shape.None ? ShapeLook.Of(shape) : (Color?)null);   // đuôi sáng ngả màu hình vừa đọc ra
            int seals = shape != Shape.None ? sim.Waiting(shape) : 0;
            if (seals > 0 && !_wasSeal) Sfx.Play(SoundId.Sparkle, 0.45f);
            _wasSeal = seals > 0;
            if (seals > 0) _hud.DrawTag(_finger, "PHÁ " + seals + " ẤN!", ShapeLook.Of(shape));   // nhấc tay lúc này là ấn vỡ
            else if (shape != Shape.None && !strike) _hud.DrawTag(_finger, ShapeLook.Word(shape) + " còn hồi " + Mathf.CeilToInt(sim.ShapeCooldown(shape)) + "s", CoolColor);
            else if (shape != Shape.None && !loop) _hud.DrawTag(_finger, ShapeLook.Word(shape) + (cut > 0 ? " x" + cut : ""), ShapeLook.Of(shape));
            else if (loop) _hud.DrawTag(_finger, "GOM " + roped + (move == 2 ? "!!" : move == 1 ? "!" : ""), move == 2 ? UltColor : RopeColor);
            else _hud.DrawTag(_finger, cut > 0 && fruits > 0 ? "x" + cut + " · " + fruits + " quả" : fruits > 0 ? fruits + " quả" : cut > 0 ? "x" + cut : null, fruits > cut ? FruitColor : CutColor);
        }

        // ------------------------------------------------------------------ chọn chiêu bằng lá bùa (Dat 25/12)

        /// <summary>Ngón tay đang ở trên lá bùa: kéo lên thì lá bùa đi theo; hóa ra đang vẽ thì buông lá bùa, nét tính từ chỗ đặt tay.</summary>
        private void MoveCard(Vector2 at, float now, float hgt)
        {
            if (!_card.Down) return;
            Shape s = ShapeLook.All[_card.Card];
            if (!_card.Move(at.x / hgt, at.y / hgt))
            {
                if (_card.Lifting) _hud.DragChip(s, new Vector2(_card.DX, _card.DY) * hgt);
                return;
            }
            _hud.DropChip();
            IReadOnlyList<GPoint> held = _card.Held;
            _touch.Begin(held[0].X, held[0].Y, _card.StartTime);
            for (int i = 1; i < held.Count; i++) Follow(new Vector2(held[i].X, held[i].Y) * hgt, now, hgt);
        }

        private void DropCard()
        {
            _card.Cancel();
            _hud.DropChip();
        }

        /// <summary>Chạm lá bùa hoặc kéo nó lên: mở nét sáng của hình đó. Còn hồi lâu thì lá bùa lắc và nói còn mấy giây.</summary>
        private void PickCard(Shape s)
        {
            HuntSimulation sim = _session.Sim;
            float wait = sim.ShapeReady(s) || sim.Waiting(s) > 0 ? 0f : sim.ShapeCooldown(s);
            if (!RuneTrace.CanOpen(wait) && s != _trace.Shape)
            {
                _hud.ShapeWait(s);
                _hud.Hint(ShapeLook.Word(s) + " còn hồi " + Mathf.CeilToInt(wait) + " giây", 1.6f);
                Sfx.Play(SoundId.Wrong, 0.25f, 1.3f);
                return;
            }
            Sfx.Play(SoundId.UiTap, 0.4f);
            if (!_trace.Pick(s))
            {
                ClosePick();
                return;
            }
            _hud.Pick(s);
            _hud.Hint(null, 0f);
            _layer.OpenTrace(s, ShapeLook.Of(s), _hud.ChipCenter(s), "Vẽ theo nét sáng: " + ShapeLook.Word(s));
            _idleT = 0f;
            _traceFresh = true;
        }

        private bool _traceFresh;

        private void ClosePick()
        {
            if (!_trace.On && !_layer.TraceOpen) return;
            _trace.Close();
            _layer.CloseTrace();
            _hud.Pick(Shape.None);
        }

        /// <summary>Nét sáng nằm ngay trên đám quái đáng đánh nhất, trôi theo chúng cho tới khi bạn đặt tay vào vẽ.</summary>
        private void TickPick(float hgt)
        {
            if (_trace.Tick(Time.unscaledDeltaTime)) ClosePick();
            if (!_trace.On) return;
            const float Size = 0.19f;
            Vector2 at = TraceSpot(_trace.Shape, Size * hgt) / hgt;
            float half = Screen.width / hgt * 0.5f;
            at = new Vector2(Mathf.Clamp(at.x, Size * 0.6f, 2f * half - Size * 0.6f), Mathf.Clamp(at.y, 0.36f, 0.72f));
            if (!_traceFresh) at = Vector2.Lerp(new Vector2(_trace.CX, _trace.CY), at, 1f - Mathf.Exp(-5f * Time.unscaledDeltaTime));
            _traceFresh = false;
            _trace.Place(at.x, at.y, Size);
            _layer.SetTrace(new Vector2(_trace.CX, _trace.CY) * hgt, _trace.Size * hgt, _trace.Progress, _trace.Reverse);
        }

        /// <summary>Tâm nét sáng (điểm ảnh) để vẽ theo là trúng: con đang chờ hình này (không có thì con nào cũng được) có nhiều con khác quanh nó nhất.
        /// V và ∧ ra đòn ở mũi nhọn nên mũi nhọn nằm đúng đám quái.</summary>
        private Vector2 TraceSpot(Shape s, float size)
        {
            HuntMonster best = null;
            float score = float.MinValue;
            HuntSimulation sim = _session.Sim;
            bool wanted = sim.Waiting(s) > 0;
            foreach (HuntMonster m in sim.Monsters)
            {
                if (!m.IsAlive || !m.Entered || wanted && m.Seal != s) continue;
                float v = -0.15f * HuntMath.Dist(m.X, m.Y, sim.Hunter.X, sim.Hunter.Y);
                foreach (HuntMonster o in sim.Monsters)
                    if (o.IsAlive && o.Entered && HuntMath.Dist(m.X, m.Y, o.X, o.Y) < 2f) v += 1f;
                if (v <= score) continue;
                score = v;
                best = m;
            }
            Vector3 world = ArenaPos + (best != null ? new Vector3(best.X, 0f, best.Y) : new Vector3(sim.Hunter.X, 0f, sim.Hunter.Y));
            Vector2 at = _cam != null ? (Vector2)_cam.WorldToScreenPoint(world) : new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
            if (s == Shape.V) at.y += size * 0.45f;
            else if (s == Shape.Caret) at.y -= size * 0.45f;
            return at;
        }

        private void StopDrawing()
        {
            if (!_drawing && _fx.Sketch == null) return;
            _drawing = false;
            _layer.End();
            _session.Draw(false);
            _fx.Sketch = null;
            _fx.Plot = null;
            _fx.PlotCut.Clear();
            _fx.PlotRoped.Clear();
            _hud.DrawTag(Vector2.zero, null, Color.white);
        }

        /// <summary>
        /// Chỗ camera ngắm: giữa bé và đàn quái (con nào ra ngoài khung thì ngón tay không vẽ tới được); đang lao thì ngắm trước về cuối đường.
        /// </summary>
        private Vector3 PathFocus()
        {
            HuntSimulation sim = _session.Sim;
            if (sim.Storming) return _camFollow;   // Bão nét: máy đứng yên cho ngón tay lia
            Hunter h = sim.Hunter;
            float x = h.X, y = h.Y;
            HuntRoute r = sim.Route;
            if (r != null)
            {
                PathPoint end = r.Points[r.Points.Count - 1];
                x = (x + end.X) * 0.5f;
                y = (y + end.Y) * 0.5f;
            }
            else if (sim.Walking)   // đang chạy tới chỗ vừa chạm
            {
                x = (x + sim.WalkGoal.X) * 0.5f;
                y = (y + sim.WalkGoal.Y) * 0.5f;
            }
            float mx = 0f, my = 0f;
            int n = 0;
            foreach (HuntMonster m in sim.Monsters)
            {
                if (!m.IsAlive || !m.Entered) continue;
                int w = m.Seals.Count > 0 ? 3 : 1;   // con mang ấn đáng nhìn hơn
                mx += m.X * w;
                my += m.Y * w;
                n += w;
            }
            if (n == 0) return new Vector3(x, 0f, y);
            float k = Mathf.Min(0.6f, 0.2f + 0.1f * n);
            return new Vector3(Mathf.Lerp(x, mx / n, k), 0f, Mathf.Lerp(y, my / n, k));
        }

        /// <summary>Lâu không vẽ mà quái đang đông: nhắc 1 câu.</summary>
        private void IdleHint()
        {
            int near = 0;
            foreach (HuntMonster m in _session.Sim.Monsters)
                if (m.IsAlive && m.Entered) near++;
            if (near < 2 || _tut != null || _trace.On)
            {
                _idleT = 0f;
                return;
            }
            if ((_idleT += Time.deltaTime) < 4.5f) return;
            _idleT = -5f;
            _hud.Hint(_session.Sim.Moves == 0 && _session.Sim.Strokes > 0 ? "Chạm vào bãi: bé chạy tới đó!" : "Vẽ xuyên qua đàn quái, hoặc chạm 1 lá bùa rồi vẽ theo nét sáng!", 2.4f);
        }

        private void PathHurt()
        {
            if (_pathHurtT > 0f) return;
            _pathHurtT = 9f;
            _hud.Hint("Vùng đỏ dưới chân: vuốt nhanh để né, hoặc chạm chỗ khác để chạy ra!", 2.2f);
        }

        private void PathHud()
        {
            HuntSimulation sim = _session.Sim;
            Hunter h = sim.Hunter;
            _pathHurtT -= Time.deltaTime;
            bool whole = _drawing && _fx.Plot != null && _fx.Plot.Whole;
            float left = sim.Ink - (!_drawing ? 0f : whole ? sim.Config.Path.ShapeInk : sim.Config.Path.InkCost(_stroke.InkLength));
            _hud.SetInk(Mathf.Clamp01(left / Mathf.Max(0.1f, sim.Config.Path.InkMax)), sim.Ink < sim.Config.Path.InkMinCost || _drawing && !whole && _stroke.Dry);
            int move = sim.LoopMove;
            float fill = move > 0 ? 1f : sim.UltimateDef != null ? h.Rage / Mathf.Max(1f, sim.Config.RageMax) : sim.SkillDef != null ? 1f - sim.SkillCooldown01 : 1f;
            _hud.SetLoop(fill, move > 0, move == 2, sim.SkillDef != null ? h.SkillCd : 0f);
            foreach (Shape s in ShapeLook.All) _hud.SetCooldown(s, sim.ShapeReady(s) ? 0f : sim.ShapeCooldown(s), sim.ShapeCooldown01(s));
            SyncSeals();
        }

        // ------------------------------------------------------------------ sự kiện

        private void OnPathEvent(HuntEvent e, Vector3 at, MonsterView mv)
        {
            HuntSimulation sim = _session.Sim;
            switch (e.Kind)
            {
                case HuntEventKind.MoveTo:
                    Sfx.Play(e.Monster >= 0 ? SoundId.WhooshQuick : SoundId.UiTap, 0.4f, e.Monster >= 0 ? 1.1f : 1.25f);
                    break;
                case HuntEventKind.Cooling:   // đọc đúng hình rồi, chỉ là chưa hồi xong: nói rõ để khỏi tưởng nhận nhầm
                    FxBurst.Popup(transform, at + Vector3.up * 0.8f, ShapeLook.Word((Shape)e.Value) + " còn hồi " + Mathf.CeilToInt(e.Amount) + "s", CoolColor, 0.24f);
                    _hud.ShapeWait((Shape)e.Value);
                    Sfx.Play(SoundId.Block, 0.3f, 1.25f);
                    break;
                case HuntEventKind.PathRun:
                    Sfx.Play(e.Value == 1 ? SoundId.Dash : SoundId.WhooshHeavy, 0.48f);
                    break;
                case HuntEventKind.Slash:   // mỗi con 1 nhịp khựng rất ngắn: nghe / thấy từng nhát
                    Sfx.Play(SoundId.Claw, 0.46f, 0.95f + 0.025f * Mathf.Min(9, e.Value)); Sfx.Note(SoundId.Note, e.Value - 1, 0.24f);
                    _freeze = Mathf.Max(_freeze, 0.022f);
                    Shake(0.02f);
                    break;
                case HuntEventKind.Sweep:
                {
                    int n = e.Value;
                    if (n >= 3) _hud.Big((n >= 6 ? "QUÉT SẠCH x" : "QUÉT x") + n + "!", 0.8f);
                    Sfx.Play(n >= 6 ? SoundId.Combo5 : n >= 5 ? SoundId.Combo4 : n >= 3 ? SoundId.Combo3 : SoundId.Combo2, 0.45f);
                    if (n >= 3)
                    {
                        if (n >= 5) Punch(0.5f + 0.08f * Mathf.Min(6, n - 4));
                        _slow = Mathf.Max(_slow, Mathf.Min(0.28f, 0.1f + 0.03f * n));   // nín 1 nhịp trước nhát kết
                        _slowScale = 0.5f;
                    }
                    break;
                }
                case HuntEventKind.Loop:
                {
                    int n = sim.LastRoped;
                    if (e.Value < 2 && n >= 2) _hud.Big("GOM x" + n + "!", 0.8f);
                    Sfx.PlayVaried(SoundId.DarkWhoosh, 0.45f, 0.06f);
                    break;
                }
                case HuntEventKind.Strike:
                    if (e.Monster >= 0 || (HuntLook)e.Value != sim.Melee.Look) break;   // xoáy cào
                    _hunter.OnCast(true);
                    Sfx.PlayVaried(SoundId.WhooshSpecial, 0.5f, 0.06f);
                    _freeze = Mathf.Max(_freeze, 0.07f);
                    Shake(0.09f);
                    break;
                case HuntEventKind.Trail:
                    _hud.Big("TRỌN DÃY! Đầy mực", 1f);
                    Sfx.Play(SoundId.Success, 0.5f);
                    break;
                default:
                    OnShapeEvent(e, at, mv);
                    break;
            }
        }

        /// <summary>1 chữ nổi ("Cắt đòn!", "PHẢN ĐÒN!") mỗi 0,7 giây: 1 nét trúng 5 con thì không đè 5 chữ lên nhau.</summary>
        private bool PathWord()
        {
            if (Time.unscaledTime - _wordAt < 0.7f) return false;
            _wordAt = Time.unscaledTime;
            return true;
        }

        /// <summary>Số của đòn thường: đang lao thì cất số của quái nhỏ (nhát kết hiện số to liền sau đó).</summary>
        private void PathNumber(HuntEvent e, Vector3 at, MonsterView mv, Color color, float size)
        {
            if (SealedHit(e, at)) return;
            if ((e.Tag & HuntHitTag.Storm) != 0 && _session.Sim.StormCuts % 3 != 0) return;   // trong bão: 3 nhát 1 số cho đỡ rối
            bool counter = (e.Tag & HuntHitTag.Counter) != 0;
            if (counter && PathWord()) FxBurst.Popup(transform, at + Vector3.up * 0.95f, "PHẢN ĐÒN!", new Color(0.65f, 0.95f, 1f), 0.26f);
            if (_session.Sim.Route != null && !counter && mv != null && !mv.Monster.HasPoise) return;
            FxBurst.Popup(transform, at + Vector3.up * 0.4f, Mathf.Max(1, Mathf.RoundToInt(e.Amount)).ToString(), color, Mathf.Max(0.21f, size));
            if (e.Crit) Shake(0.04f);
            if (counter) _freeze = Mathf.Max(_freeze, 0.05f);
        }

        /// <summary>Nhát kết: số to, cả đám nổ cùng lúc nên tiếng / khựng / rung chỉ 1 lần.</summary>
        private void OnFinisher(HuntEvent e, Vector3 at)
        {
            FxBurst.Popup(transform, at + Vector3.up * 0.45f, Mathf.Max(1, Mathf.RoundToInt(e.Amount)).ToString(), e.Crit ? new Color(1f, 0.72f, 0.25f) : CutColor, 0.34f);
            if (_finishShown == Time.unscaledTime) return;
            _finishShown = Time.unscaledTime;
            int n = Mathf.Clamp(_session.Sim.LastSweep, 2, 8);
            _freeze = Mathf.Max(_freeze, 0.045f + 0.012f * n);
            Shake(0.04f + 0.018f * n);
            Sfx.PlayVaried(SoundId.HitCrit, 0.6f, 0.05f);
            if (n >= 4) Sfx.PlayVaried(SoundId.Boom, 0.4f, 0.08f);
        }

        /// <summary>Dòng của thẻ kết quả.</summary>
        private void PathLines(List<string> lines)
        {
            HuntSimulation sim = _session.Sim;
            if (sim.BestSweep >= 2) lines.Add("Nét đẹp nhất: quét " + sim.BestSweep + " con" + (sim.BigSweeps > 1 ? " · " + sim.BigSweeps + " lần quét từ " + sim.Config.Path.SweepFrom + " con" : ""));
            if (sim.SealsBroken > 0) lines.Add("Phá " + sim.SealsBroken + " ấn" + (sim.BestBreak > 1 ? ", nhiều nhất " + sim.BestBreak + " con 1 nét" : ""));
            if (sim.BestFlow >= 3 || sim.Storms > 0) lines.Add("Nhịp cao nhất x" + sim.BestFlow + (sim.Storms > 0 ? " · " + sim.Storms + " lần Bão nét" : ""));
        }
    }
}
