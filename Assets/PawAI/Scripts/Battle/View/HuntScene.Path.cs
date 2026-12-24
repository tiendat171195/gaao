using System.Collections.Generic;
using PawAI.Core.Audio;
using PawAI.Core.Unity;
using PawAI.Garden.View;
using PawAI.Pet.View;
using UnityEngine;

namespace PawAI.Battle.View
{
    /// <summary>
    /// Kiểu "Vẽ đường săn" (G70, bản thử chương 1) của màn Săn quái: đọc ngón tay thành nét trên bãi, cho xem trước con nào sắp trúng,
    /// nhấc tay thì giao nét cho trận; chữ / tiếng / rung cho quét, nhát kết, khoanh, trọn dãy quả. Luật ở HuntSimulation.Path.
    /// </summary>
    public sealed partial class HuntScene
    {
        // nhìn từ cao hơn kiểu cũ: nét vẽ trên đất ít bị dẹt, quái đứng sau không bị che
        private const float PathPitch = 44f, PathDistance = 19.5f;
        private static readonly Color CutColor = new Color(1f, 0.89f, 0.48f), RopeColor = new Color(0.7f, 0.95f, 1f), UltColor = new Color(1f, 0.66f, 0.3f),
                                      KittenColor = new Color(1f, 0.62f, 0.82f), FruitColor = new Color(1f, 0.8f, 0.55f);

        private bool _path, _drawing, _wasLoop, _wasSeal;
        private readonly HuntStroke _stroke = new HuntStroke();
        private float _drawAt, _plotAt, _idleT, _finishShown = -1f, _pathHurtT, _wordAt = -9f;
        private int _plotPoints, _plotHits;
        private Vector2 _finger;

        private string HowToKey => _path ? "hunt_path" : "hunt";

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
                StopDrawing();
                return;
            }
            if (ReadStorm(p)) return;
            switch (p.Phase)
            {
                case PointerPhase.Began:
                    StopDrawing();
                    if (_hud.IsOverButton(p.Position) || p.Position.y > Screen.height * 0.9f) break;
                    if (sim.Ink < sim.Config.Path.InkMinCost)
                    {
                        _layer.Say(p.Position, "Hết mực, chờ chút!", new Color(1f, 0.6f, 0.55f));
                        _hud.InkDry();
                        Sfx.Play(SoundId.Wrong, 0.25f, 1.3f);
                        break;
                    }
                    _drawing = true;
                    _drawAt = now;
                    _wasLoop = _wasSeal = false;
                    _plotHits = _plotPoints = 0;
                    _stroke.Clear();
                    _session.Draw(true);
                    Extend(p.Position);
                    break;
                case PointerPhase.Moved:
                    if (_drawing) Extend(p.Position);
                    break;
                case PointerPhase.Ended:
                    if (!_drawing) break;
                    Extend(p.Position);
                    float length = _stroke.Length;
                    bool ok = _session.Stroke(_stroke, now - _drawAt);
                    StopDrawing();
                    if (ok) _idleT = 0f;
                    else if (length < 0.35f) _layer.Say(p.Position, "Vẽ một đường nhé!", new Color(0.85f, 0.85f, 0.9f));
                    break;
                default:   // mất ngón tay mà không có tin nhấc tay (cuộc gọi tới, chuyển app): bỏ nét, không để bé đứng ngắm mãi
                    StopDrawing();
                    break;
            }
            if (_drawing) Preview(now);
            else if (sim.Route == null) IdleHint();
        }

        /// <summary>Ngón tay tới đâu, nét dài tới đó (kéo ra ngoài bãi thì nét đi dọc mép, không phí mực).</summary>
        private void Extend(Vector2 screen)
        {
            _finger = screen;
            if (!GroundAt(screen, out float x, out float y)) return;
            HuntSimulation sim = _session.Sim;
            sim.Arena.Clamp(ref x, ref y, sim.Config.HunterSize);
            bool dry = _stroke.Dry;
            _stroke.Add(x, y, sim.InkReach, sim.Config.Path.StrokeMax);
            if (_stroke.Dry && !dry)
            {
                _hud.InkDry();
                Sfx.Play(SoundId.Pop, 0.25f, 0.8f);
            }
        }

        /// <summary>Con nào trên đường, vòng đã kín chưa: sáng dấu dưới chân + số cạnh ngón tay + tiếng "tinh" cao dần.</summary>
        private void Preview(float now)
        {
            HuntSimulation sim = _session.Sim;
            if (_fx.Plot == null || (_stroke.Count != _plotPoints && now - _plotAt > 0.03f) || now - _plotAt > 0.12f)
            {
                _plotAt = now;
                _plotPoints = _stroke.Count;
                _fx.Sketch = _stroke;
                HuntRoute r = _stroke.Count >= 2 ? sim.Plot(_stroke, now - _drawAt) : null;
                _fx.Plot = r;
                _fx.PlotCut.Clear();
                _fx.PlotRoped.Clear();
                if (r != null && !r.Flick)
                {
                    sim.Hits(r, _fx.PlotCut);
                    sim.Roped(r, _fx.PlotRoped);
                }
            }
            int cut = _fx.PlotCut.Count, roped = _fx.PlotRoped.Count;
            int fruits = _fx.Plot != null && sim.Pickups.Count > 0 ? sim.Fruits(_fx.Plot) : 0;
            bool loop = _fx.Plot != null && _fx.Plot.Loop && roped > 0;
            if (cut + fruits > _plotHits) Sfx.Play(SoundId.Chime, 0.22f, 1f + 0.12f * Mathf.Min(8, cut + fruits));
            _plotHits = cut + fruits;
            if (loop && !_wasLoop) Sfx.Play(SoundId.Counter, 0.35f, 1.3f);
            _wasLoop = loop;
            int move = sim.LoopMove;
            Shape shape = _fx.Plot != null ? _fx.Plot.Shape : Shape.None;
            int seals = shape != Shape.None ? sim.Waiting(shape) : 0;
            if (seals > 0 && !_wasSeal) Sfx.Play(SoundId.Counter, 0.35f, 1.5f);
            _wasSeal = seals > 0;
            if (seals > 0) _hud.DrawTag(_finger, "PHÁ " + seals + " ẤN!", ShapeLook.Of(shape));   // nhấc tay lúc này là ấn vỡ
            else if (shape != Shape.None && !loop) _hud.DrawTag(_finger, ShapeLook.Word(shape) + (cut > 0 ? " x" + cut : ""), ShapeLook.Of(shape));
            else if (loop) _hud.DrawTag(_finger, "GOM " + roped + (move == 2 ? "!!" : move == 1 ? "!" : ""), move == 2 ? UltColor : RopeColor);
            else _hud.DrawTag(_finger, cut > 0 && fruits > 0 ? "x" + cut + " · " + fruits + " quả" : fruits > 0 ? fruits + " quả" : cut > 0 ? "x" + cut : null, fruits > cut ? FruitColor : CutColor);
        }

        private void StopDrawing()
        {
            if (!_drawing && _fx.Sketch == null) return;
            _drawing = false;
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
            if (near < 2 || _tut != null)
            {
                _idleT = 0f;
                return;
            }
            if ((_idleT += Time.deltaTime) < 4.5f) return;
            _idleT = -5f;
            _hud.Hint("Vẽ xuyên qua đàn quái, hoặc vẽ hình trên đầu chúng!", 2.4f);
        }

        private void PathHurt()
        {
            if (_pathHurtT > 0f) return;
            _pathHurtT = 9f;
            _hud.Hint("Thấy vùng đỏ dưới chân: vẽ ra ngoài hoặc vuốt nhanh để né!", 2.2f);
        }

        private void PathHud()
        {
            HuntSimulation sim = _session.Sim;
            Hunter h = sim.Hunter;
            _pathHurtT -= Time.deltaTime;
            float left = sim.Ink - (_drawing ? sim.Config.Path.InkCost(_stroke.Length) : 0f);
            _hud.SetInk(Mathf.Clamp01(left / Mathf.Max(0.1f, sim.Config.Path.InkMax)), sim.Ink < sim.Config.Path.InkMinCost || _stroke.Dry && _drawing);
            int move = sim.LoopMove;
            float fill = move > 0 ? 1f : sim.UltimateDef != null ? h.Rage / Mathf.Max(1f, sim.Config.RageMax) : sim.SkillDef != null ? 1f - sim.SkillCooldown01 : 1f;
            _hud.SetLoop(fill, move > 0, move == 2);
            SyncSeals();
        }

        // ------------------------------------------------------------------ sự kiện

        private void OnPathEvent(HuntEvent e, Vector3 at, MonsterView mv)
        {
            HuntSimulation sim = _session.Sim;
            switch (e.Kind)
            {
                case HuntEventKind.PathRun:
                    Sfx.PlayVaried(e.Value == 1 ? SoundId.WhooshQuick : SoundId.WhooshHeavy, 0.42f, 0.08f);
                    break;
                case HuntEventKind.Slash:   // mỗi con 1 nhịp khựng rất ngắn: nghe / thấy từng nhát
                    Sfx.Play(SoundId.HitLight, 0.42f, 0.95f + 0.07f * Mathf.Min(9, e.Value));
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
                    _hud.ShapeDone(Shape.Circle);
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
                    Sfx.Play(SoundId.Treasure, 0.45f);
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

        /// <summary>Số của đòn thường: đang lao thì cất số của quái nhỏ (nhát kết hiện số to liền sau đó). true = đã lo xong.</summary>
        private bool PathNumber(HuntEvent e, Vector3 at, MonsterView mv, Color color, float size)
        {
            if (SealedHit(e, at)) return true;
            if ((e.Tag & HuntHitTag.Storm) != 0 && _session.Sim.StormCuts % 3 != 0) return true;   // trong bão: 3 nhát 1 số cho đỡ rối
            bool counter = (e.Tag & HuntHitTag.Counter) != 0;
            if (counter && PathWord()) FxBurst.Popup(transform, at + Vector3.up * 0.95f, "PHẢN ĐÒN!", new Color(0.65f, 0.95f, 1f), 0.26f);
            if (_session.Sim.Route != null && !counter && mv != null && !mv.Monster.HasPoise) return true;
            FxBurst.Popup(transform, at + Vector3.up * 0.4f, Mathf.Max(1, Mathf.RoundToInt(e.Amount)).ToString(), color, Mathf.Max(0.21f, size));
            if (e.Crit) Shake(0.04f);
            if (counter) _freeze = Mathf.Max(_freeze, 0.05f);
            return true;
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
