using System;
using System.Collections.Generic;

namespace PawAI.Battle
{
    /// <summary>
    /// G70 "Vẽ đường săn" (bản thử, bật bằng <see cref="HuntConfig.Path"/>): vẽ 1 đường trên bãi, bé lao theo và chém mọi con trên đường;
    /// chạy xong thì nhát kết nổ cùng lúc trên cả đám vừa chém. Khoanh kín = gom đàn vào giữa rồi tung chiêu (đầy Nộ: Tuyệt chiêu,
    /// chưa có / đang hồi chiêu: xoáy cào). Vuốt nhanh vào chỗ trống = lướt né. Đang vẽ thì quái chậm lại. Vẽ tốn mực, mực tự đầy.
    /// Không vẽ: bé tự cào con gần nhất như kiểu cũ. Kiểu cũ (Path = null) không chạy dòng nào ở đây.
    /// </summary>
    public sealed partial class HuntSimulation
    {
        private HuntPathConfig _path;
        private float _matchHp = 1f, _matchAtk = 1f;

        /// <summary>Nét đang chờ tới lượt: vẽ nối liền tay được, khỏi đợi bé chạy xong.</summary>
        private sealed class Queued
        {
            public readonly HuntStroke Stroke = new HuntStroke();
            public float Seconds;
            public bool Counted, Strike;   // đã tính nhịp lúc phá ấn; hình này ra đòn (không phải đang hồi)
            public Shape Shape;
        }

        private readonly List<Queued> _queue = new List<Queued>();
        private bool _flowDone, _strike;

        private HuntRoute _route;
        private int _routeAt;        // điểm kế tiếp của đường
        private float _routeDone;    // đã chạy bao nhiêu mét
        private float _runT;
        private int _chain;
        private bool _runPerfect;
        private readonly Dictionary<int, float> _cutAt = new Dictionary<int, float>();   // con quái → mét thứ mấy của đường thì bị chém lần cuối
        private readonly List<int> _marked = new List<int>();
        private readonly List<HuntMonster> _scratch = new List<HuntMonster>();

        private float _finishT = -1f;
        private bool _finishing;
        private float _pullT = -1f;
        private HuntRoute _pullRoute;
        private readonly List<int> _pulled = new List<int>();
        private float _drawT;
        private readonly HashSet<int> _trail = new HashSet<int>();
        private int _trailSize, _trailThisRun, _trailKills;
        private float _trailWait;

        /// <summary>Màn hái quả: hạ thêm mấy con nữa thì dãy quả kế mới mọc (0 = đang có quả).</summary>
        public int TrailNeeds => _path != null && _plan.Goal == HuntGoal.Collect && _pickups.Count == 0 ? Math.Max(0, _trailKills - Kills) : 0;

        private float WaveBreak => _path != null ? _path.WaveBreak : _cfg.WaveBreak;

        /// <summary>Đang săn kiểu vẽ đường.</summary>
        public bool PathMode => _path != null;

        /// <summary>Mực còn (m vẽ được).</summary>
        public float Ink { get; private set; }

        /// <summary>Mực đang có vẽ được nét dài bao nhiêu mét.</summary>
        public float InkReach => _path?.InkReach(Ink) ?? 0f;

        public float Ink01 => _path != null && _path.InkMax > 0f ? Ink / _path.InkMax : 0f;

        /// <summary>Ngón tay đang vẽ (quái chậm lại, bé thủ thế chờ).</summary>
        public bool Drawing { get; private set; }

        /// <summary>Quái đang chạy nhanh bao nhiêu phần vì người chơi đang vẽ (1 = bình thường).</summary>
        public float DrawScaleNow { get; private set; } = 1f;

        /// <summary>Đường đang chạy (null = không) + đã chạy bao nhiêu mét.</summary>
        public HuntRoute Route => _route;

        /// <summary>Đường của lần lao gần nhất (chạy xong vẫn còn, View vẽ vệt chém).</summary>
        public HuntRoute LastRoute { get; private set; }
        public float RouteDone => _routeDone;

        /// <summary>Đã vẽ mấy đường / quét nhiều nhất mấy con trong 1 đường / mấy lần quét từ SweepFrom con / mấy lần khoanh trúng đàn.</summary>
        public int Strokes { get; private set; }
        public int BestSweep { get; private set; }
        public int LastSweep { get; private set; }
        public int BigSweeps { get; private set; }
        public int Loops { get; private set; }

        /// <summary>Vòng khoanh gần nhất ôm được mấy con.</summary>
        public int LastRoped { get; private set; }

        /// <summary>Con quái phụ đã hạ (không tính sổ tay, hạt giống, nhiệm vụ).</summary>
        public int ExtraKills { get; private set; }
        public int CountedKills => Kills - ExtraKills;

        /// <summary>Khoanh lúc này thì ra gì: 0 xoáy cào, 1 chiêu hệ, 2 Tuyệt chiêu.</summary>
        public int LoopMove => UltimateDef != null && RageFull ? 2 : SkillDef != null && Hunter.SkillCd <= 0f ? 1 : 0;

        private void StartPath()
        {
            _path = _cfg.Path;
            if (_path == null) return;
            float hit = Hunter.Atk / Math.Max(1f, _plan.RefAtk), tank = Hunter.MaxHp / Math.Max(1f, _plan.RefHp * _cfg.HunterHpScale) * (float)Math.Sqrt(Math.Max(1f, Hunter.Def) / Math.Max(1f, _plan.RefDef));
            _matchHp = 1f + _path.MatchHp * Math.Max(0f, hit - 1f);
            _matchAtk = 1f + _path.MatchAtk * Math.Max(0f, tank - 1f);
            Ink = _path.InkMax;
            _waveTimer = _path.StartDelay;
            _pickupTimer = _path.StartDelay + 0.6f;
        }

        // ------------------------------------------------------------------ lệnh của người chơi

        /// <summary>Ngón tay chạm bãi bắt đầu vẽ / nhấc lên (hoặc bỏ nét).</summary>
        public void SetDrawing(bool on)
        {
            if (_path == null || Outcome != HuntOutcome.None) on = false;
            if (on && !Drawing) _drawT = 0f;
            Drawing = on;
        }

        /// <summary>Còn mấy nét đang chờ chạy.</summary>
        public int QueuedStrokes => _queue.Count;

        /// <summary>
        /// Nhấc tay: bé lao theo nét vừa vẽ. seconds = vẽ mất bao lâu (vuốt rất nhanh vào chỗ trống = lướt né). Bé đang bận thì nét chờ tới lượt.
        /// G74: hình đang sẵn sàng (hoặc đúng ấn đang chờ) thì chạy trọn nét, tốn mực cố định; đang hồi thì chỉ còn là 1 đường chém.
        /// false = nét quá ngắn / đường thường mà gần hết mực.
        /// </summary>
        public bool Stroke(HuntStroke s, float seconds)
        {
            Drawing = false;
            if (_path == null || Outcome != HuntOutcome.None || s == null || s.Count < 2 || s.Length < 0.35f || Hunter.Action == HunterAction.Dead) return false;
            if (Storming) return false;
            Shape shape = ShapeOf(s, seconds);
            bool strike = ShapeReady(shape), whole = strike || Waiting(shape) > 0;
            if (!whole && Ink < _path.InkMinCost - 1e-3f) return false;
            int broke = BreakSeals(shape);   // ấn vỡ ngay lúc nhấc tay, không phải đợi bé chạy hết nét
            if (broke > 0) Ink = Math.Min(_path.InkMax, Ink + _path.InkPerSeal * broke);   // trúng ấn: nét này không tốn mực, còn được thêm
            else Ink = Math.Max(0f, Ink - (whole ? _path.ShapeInk : Math.Max(_path.InkMinCost, _path.InkCost(s.InkLength))));
            StopWalk();
            if (strike) _shapeCd[(int)shape] = _path.CooldownOf(shape);
            if (shape != Shape.None && !whole) Emit(HuntEventKind.Cooling, -1, ShapeCooldown(shape), false, s.Middle().X, s.Middle().Y, (int)shape);
            if (whole)
            {
                ShapesDrawn++;
                PathPoint mid = s.Middle();
                Emit(HuntEventKind.Drawn, -1, broke, false, mid.X, mid.Y, (int)shape);
            }
            if (broke > 0) FlowHit(shape);
            while (_queue.Count >= _path.QueueMax) _queue.RemoveAt(_queue.Count - 1);
            var q = new Queued { Seconds = seconds, Counted = broke > 0, Strike = strike, Shape = whole ? shape : Shape.None };
            q.Stroke.CopyFrom(s);
            if (!whole) q.Stroke.Cut();
            _queue.Add(q);
            Strokes++;
            return true;
        }

        /// <summary>Đường bé sẽ chạy nếu nhấc tay ngay lúc này (View vẽ thử; máy chơi dùng để chọn nét).</summary>
        public HuntRoute Plot(HuntStroke s, float seconds)
        {
            float x = Hunter.X, y = Hunter.Y;   // bé đang chạy dở: nét mới nối từ cuối nét trước
            if (_queue.Count > 0)
            {
                HuntStroke last = _queue[_queue.Count - 1].Stroke;
                x = last[last.Count - 1].X;
                y = last[last.Count - 1].Y;
            }
            else if (_route != null)
            {
                x = _route.Points[_route.Points.Count - 1].X;
                y = _route.Points[_route.Points.Count - 1].Y;
            }
            Shape shape = ShapeOf(s, seconds);
            bool strike = ShapeReady(shape), whole = strike || Waiting(shape) > 0;
            HuntRoute r = PlotFrom(s, seconds, x, y, whole ? shape : Shape.None, whole);
            r.Seen = shape;
            r.Strike = strike;
            return r;
        }

        private bool Quick(HuntStroke s, float seconds) => seconds <= _path.FlickSeconds && s.Straight01 >= _path.FlickStraight;

        private Shape ShapeOf(HuntStroke s, float seconds) => Quick(s, seconds) ? Shape.None : s.Read(_path, Wanted);

        /// <summary>Bé đang đứng trong vùng đỏ của con nào đó sắp ra đòn.</summary>
        private bool Threatened()
        {
            foreach (HuntMonster m in _monsters)
                if (m.IsAlive && m.Phase == MonsterPhase.Windup && m.HasTelegraph && InDanger(m)) return true;
            return false;
        }

        private HuntRoute PlotFrom(HuntStroke s, float seconds, float x, float y, Shape shape, bool whole)
        {
            HuntRoute r = HuntRoute.Build(s, x, y, Arena, _cfg.HunterSize, _path, false, shape, whole);
            if (shape != Shape.None || !Quick(s, seconds)) return r;
            if (!Threatened())
            {
                Hits(r, _scratch);
                if (_scratch.Count > 0 || Fruits(r) > 0) return r;
            }
            return HuntRoute.Build(s, x, y, Arena, _cfg.HunterSize, _path, true);
        }

        /// <summary>Quái nằm trên đường (theo chỗ đứng lúc này), mỗi con 1 lần, đúng thứ tự gặp.</summary>
        public void Hits(HuntRoute r, List<HuntMonster> into)
        {
            into.Clear();
            for (int i = 1; i < r.Points.Count; i++)
                foreach (HuntMonster m in _monsters)
                    if (m.IsAlive && m.Entered && !into.Contains(m) && Dist(m.X, m.Y, r.Points[i].X, r.Points[i].Y) <= SlashRange(m)) into.Add(m);
        }

        /// <summary>Quái nằm trong vòng khoanh.</summary>
        public void Roped(HuntRoute r, List<HuntMonster> into)
        {
            into.Clear();
            if (!r.Loop) return;
            foreach (HuntMonster m in _monsters)
                if (m.IsAlive && m.Entered && r.Inside(m.X, m.Y, m.Size)) into.Add(m);
        }

        /// <summary>Đường này hái được mấy quả sáng.</summary>
        public int Fruits(HuntRoute r)
        {
            int n = 0;
            foreach (HuntPickup p in _pickups)
            {
                if (!p.Alive) continue;
                foreach (PathPoint q in r.Points)
                    if (Dist(p.X, p.Y, q.X, q.Y) <= _cfg.PickupReach)
                    {
                        n++;
                        break;
                    }
            }
            return n;
        }

        private float SlashRange(HuntMonster m) => m.Size + _cfg.HunterSize + _path.SlashReach;

        // ------------------------------------------------------------------ mỗi bước

        /// <summary>Mực, đồng hồ vẽ, nhát kết. Trả quái chạy nhanh mấy phần (đang vẽ thì chậm).</summary>
        private float PathTick(float dt)
        {
            TickShapeCooldowns(dt);
            TickSeals(dt);
            TickFlow(dt);
            TickTwisters(dt);
            if (Storming)
            {
                TickStorm(dt);
                Ink = _path.InkMax;
                return _path.StormScale;
            }
            if (Drawing)
            {
                _drawT += dt;
                float k = Clamp((_drawT - _path.DrawSeconds) / Math.Max(0.01f, _path.DrawFade), 0f, 1f);
                DrawScaleNow = _path.DrawScale + (1f - _path.DrawScale) * k;
            }
            else
            {
                DrawScaleNow = 1f;
                Ink = Math.Min(_path.InkMax, Ink + _path.InkRegen * (_route != null ? _path.InkRunShare : 1f) * dt);
            }
            if (_finishT >= 0f && (_finishT -= dt) < 0f) Finish();
            // né chuẩn (WitchLeft) đã làm chậm rồi thì không nhân chồng
            return WitchLeft > 0f ? Math.Min(1f, DrawScaleNow / _cfg.WitchScale) : DrawScaleNow;
        }

        /// <summary>true = bước này bé làm việc của nét vẽ (lao, gom đàn, đứng ngắm), khỏi tự đánh.</summary>
        private bool StepPath(float dt)
        {
            Hunter h = Hunter;
            if (Storming)
            {
                if (h.Action != HunterAction.Path) SetAction(HunterAction.Path);
                return true;
            }
            if (_pullT >= 0f)   // vừa khoanh xong: đàn đang bị gom vào giữa
            {
                if ((_pullT -= dt) < 0f) LoopStrike();
                return true;
            }
            if (_route != null)
            {
                StepRun(dt);
                return true;
            }
            if (h.Action == HunterAction.Dash || h.Action == HunterAction.Pounce || h.Action == HunterAction.Roll) return false;   // chiêu lướt bóng đang chạy: nét chờ
            if (_queue.Count > 0)
            {
                Queued q = _queue[0];
                _queue.RemoveAt(0);
                _flowDone = q.Counted;
                _strike = q.Strike;
                StartRun(PlotFrom(q.Stroke, q.Seconds, h.X, h.Y, q.Shape, q.Shape != Shape.None));
                return true;
            }
            if (StepWalk(dt)) return true;   // G74: đang chạy tới chỗ vừa chạm (vừa chạy vừa vẽ nét kế được)
            if (!Drawing) return false;
            if (h.HurtLeft <= 0f && h.Action != HunterAction.Cast) SetAction(HunterAction.Idle);   // người chơi đang ngắm: bé đứng thủ thế
            h.BiteT = -1f;
            h.LungeLeft = 0f;
            return h.Action != HunterAction.Cast;
        }

        private void StartRun(HuntRoute r)
        {
            if (r.Points.Count < 2) return;
            if (_finishT >= 0f) Finish();   // vẽ liền tay: nhát kết của đường trước nổ luôn, không bị mất
            Hunter h = Hunter;
            _route = LastRoute = r;
            _routeAt = 1;
            _routeDone = 0f;
            _runT = 0f;
            _chain = 0;
            _runPerfect = false;
            _cutAt.Clear();
            _marked.Clear();
            _trailThisRun = 0;
            _tipDone = !_strike || r.Shape != Shape.V && r.Shape != Shape.Caret;
            h.BiteT = -1f;
            h.LungeLeft = 0f;
            foreach (HuntMonster m in _monsters)   // đang đứng trong vùng đỏ con nào mà chạy ra: nhớ lại để tính né
                m.FledAt = m.IsAlive && m.Phase == MonsterPhase.Windup && m.HasTelegraph && InDanger(m) ? HandPlay.WindupLeftSeconds(m) : -1f;
            SetAction(HunterAction.Path);
            h.ActionT = 0f;
            Emit(HuntEventKind.PathRun, -1, r.Length, false, h.X, h.Y, r.Flick ? 1 : 0);
        }

        private bool InDanger(HuntMonster m)
        {
            float s = _cfg.HunterSize * 0.6f;
            if (m.Telegraph.Touches(Hunter.X, Hunter.Y, s)) return true;
            foreach (HuntZone z in m.ExtraZones)
                if (z.Touches(Hunter.X, Hunter.Y, s)) return true;
            return false;
        }

        private void StepRun(float dt)
        {
            Hunter h = Hunter;
            _runT += dt;
            float left = _path.RunSpeed * dt;
            IReadOnlyList<PathPoint> p = _route.Points;
            while (left > 1e-4f && _routeAt < p.Count)
            {
                float dx = p[_routeAt].X - h.X, dy = p[_routeAt].Y - h.Y, d = (float)Math.Sqrt(dx * dx + dy * dy);
                float step = Math.Min(left, Math.Min(d, 0.25f));
                if (d > 1e-4f)
                {
                    h.X += dx / d * step;
                    h.Y += dy / d * step;
                    if (d > 0.03f) Face(h, dx, dy);
                }
                left -= Math.Max(step, 1e-4f);
                _routeDone += step;
                if (d - step <= 1e-3f) _routeAt++;
                for (int i = 0; i < _monsters.Count; i++) TrySlash(_monsters[i]);
                PickFruits();
                if (Outcome != HuntOutcome.None) return;
                if (!_tipDone && Dist(h.X, h.Y, _route.Tip.X, _route.Tip.Y) <= 0.4f)   // tới mũi nhọn của V / ∧: nện / hất ngay tại đó
                {
                    _tipDone = true;
                    ShapeStrike(_route);
                }
            }
            if (_routeAt >= p.Count) EndRun();
        }

        private void TrySlash(HuntMonster m)
        {
            if (!m.IsAlive || !m.Entered || Dist(m.X, m.Y, Hunter.X, Hunter.Y) > SlashRange(m)) return;
            if (_cutAt.TryGetValue(m.Id, out float at) && _routeDone - at < _path.RehitDistance + m.Size * 2f) return;
            _cutAt[m.Id] = _routeDone;
            if (!_marked.Contains(m.Id)) _marked.Add(m.Id);
            _chain++;
            Emit(HuntEventKind.Slash, m.Id, 0f, false, m.X, m.Y, _chain);
            float k = Math.Min(_path.ChainMax, 1f + _path.ChainStep * (_chain - 1));
            HuntSkillDef s = PathCut(_path.SlashPower * Melee.PowerMul * k);
            DamageMonster(m, s, s.Power, Melee.CritBonus, true, 1f, pounce: true, open: false);
            if (m.IsAlive && !m.Def.Boss && m.RoarLeft <= 0f) m.CutLeft = Math.Max(m.CutLeft, _path.CutFreeze * (m.Elite ? 0.35f : 1f));
        }

        /// <summary>Nhát chém mang nguyên tố + tác dụng của đòn thường (đốt, chậm, xuyên giáp) theo hệ của bé.</summary>
        private HuntSkillDef PathCut(float power) => new HuntSkillDef
        {
            Look = Melee.Look, Element = Melee.Element, Power = power * HuntConfig.At(_path.ElementMul, Kit.Element) * FlowMul, BurnSeconds = Melee.BurnSeconds, BurnPower = Melee.BurnPower,
            SlowSeconds = Melee.SlowSeconds, ArmorPierce = Melee.ArmorPierce,
        };

        private void EndRun()
        {
            Hunter h = Hunter;
            HuntRoute r = _route;
            _route = null;
            h.InvulnLeft = Math.Max(h.InvulnLeft, _path.SafeAfter);
            h.AttackCd = Math.Max(h.AttackCd, 0.12f);
            SetAction(HunterAction.Idle);
            if (!_tipDone || _strike && (r.Shape == Shape.Z || r.Shape == Shape.Spiral)) ShapeStrike(r);
            _tipDone = true;
            if (_marked.Count >= _path.FinishFrom)
            {
                _finishT = _path.FinishDelay;
                LastSweep = _marked.Count;
                if (_marked.Count > BestSweep) BestSweep = _marked.Count;
                if (_marked.Count >= _path.SweepFrom) BigSweeps++;
                AddRage(_path.RageOnSweep * _marked.Count);
                Emit(HuntEventKind.Sweep, -1, _path.FinishDelay, false, h.X, h.Y, _marked.Count);
            }
            else
                foreach (int id in _marked)   // chém lẻ 1 con: không có nhát kết, khựng ngắn thôi
                {
                    HuntMonster m = Find(id);
                    if (m != null) m.CutLeft = Math.Min(m.CutLeft, 0.25f);
                }
            if (_trailSize > 1 && _trailThisRun >= _trailSize)
            {
                Ink = _path.InkMax;
                Emit(HuntEventKind.Trail, -1, 0f, false, h.X, h.Y, _trailThisRun);
            }
            int roped = _strike && r.Shape == Shape.Circle ? Rope(r) : 0;
            if (_strike && r.Shape == Shape.Circle && roped == 0) _shapeCd[(int)Shape.Circle] = 0f;   // khoanh hụt: không phải hồi
            if (_marked.Count + roped > 0)
            {
                FillStorm(_path.StormOnCut * (_marked.Count + roped));
                if (!_flowDone) FlowHit(r.Shape);
            }
        }

        private bool _tipDone = true;

        /// <summary>Nhát kết: cả đám vừa bị chém nổ cùng lúc, quét càng đông mỗi con ăn càng đau.</summary>
        private void Finish()
        {
            _finishT = -1f;
            int n = _marked.Count;
            float k = Math.Min(_path.FinishMax, 1f + _path.FinishStep * (n - 1));
            HuntSkillDef s = PathCut(_path.FinishPower * Melee.PowerMul * k);
            _finishing = true;
            foreach (int id in _marked)
            {
                HuntMonster m = Find(id);
                if (m == null || !m.IsAlive) continue;
                m.CutLeft = 0f;
                DamageMonster(m, s, s.Power, 0f, true, 1f, pounce: true);
            }
            _finishing = false;
        }

        // ------------------------------------------------------------------ khoanh tròn

        private int Rope(HuntRoute r)
        {
            Roped(r, _scratch);
            if (_scratch.Count == 0) return 0;   // khoanh hụt: không phí chiêu
            Loops++;
            _pulled.Clear();
            foreach (HuntMonster m in _scratch)
            {
                _pulled.Add(m.Id);
                float d = Dist(m.X, m.Y, r.CenterX, r.CenterY);
                m.PullX = r.CenterX;
                m.PullY = r.CenterY;
                m.PullLeft = _path.PullSeconds;
                m.PullSpeed = d / Math.Max(0.05f, _path.PullSeconds) * (m.Def.Boss ? 0.1f : m.Elite ? 0.4f : 1f);
                m.CutLeft = 0f;
                if (m.Phase == MonsterPhase.Windup && !m.HasPoise) CancelWindup(m, 0.6f);
            }
            _pullRoute = r;
            _pullT = _path.PullSeconds;
            LastRoped = _pulled.Count;
            if (_pulled.Count >= _path.LoopInkFrom) Ink = Math.Min(_path.InkMax, Ink + _path.InkPerRoped * _pulled.Count);
            Emit(HuntEventKind.Loop, -1, r.Radius, false, r.CenterX, r.CenterY, LoopMove);
            return _pulled.Count;
        }

        private void LoopStrike()
        {
            HuntRoute r = _pullRoute;
            _pullT = -1f;
            _pullRoute = null;
            Hunter h = Hunter;
            int move = LoopMove;
            if (move == 2 && Ultimate(-1, r.CenterX, r.CenterY)) return;
            if (move >= 1 && Skill(-1, r.CenterX, r.CenterY)) return;
            // xoáy cào: bé cuộn vào giữa, cào cả đàn vừa gom
            float k = Math.Min(_path.WhirlMax, 1f + _path.WhirlStep * (_pulled.Count - 1));
            HuntSkillDef s = PathCut(_path.WhirlPower * Melee.PowerMul * k);
            Emit(HuntEventKind.Strike, -1, Math.Max(1f, r.Radius), false, r.CenterX, r.CenterY, (int)Melee.Look);
            foreach (int id in _pulled)
            {
                HuntMonster m = Find(id);
                if (m == null || !m.IsAlive) continue;
                DamageMonster(m, s, s.Power, 0f, true, 1f, pounce: true);
                if (m.IsAlive && m.StaggerLeft <= 0f) Stun(m, _path.WhirlStun * (m.HasPoise ? 0.4f : 1f));
            }
            Face(h, r.CenterX - h.X, r.CenterY - h.Y);
            SetAction(HunterAction.Cast);
        }

        // ------------------------------------------------------------------ né

        /// <summary>Đòn / đạn chạm bé lúc đang lao theo đường: không trúng; vừa bắt đầu chạy = né chuẩn.</summary>
        private void PathEvade(HuntMonster attacker, int move)
        {
            if (_runPerfect) return;
            if (_runT <= _path.PerfectRun + 1e-4f) PerfectPath(attacker, move);
        }

        /// <summary>Quái ra đòn: lúc nãy bé đứng trong vùng đỏ rồi chạy ra — chạy sát giờ = né chuẩn, chạy sớm = né thường.</summary>
        private void PathEscape(HuntMonster m, int move)
        {
            float left = m.FledAt;
            m.FledAt = -1f;
            if (left < 0f || InDanger(m) || _runPerfect) return;
            if (left <= _path.PerfectLeave) PerfectPath(m, move);
            else Dodged(m.Id, move);
        }

        private void PerfectPath(HuntMonster attacker, int move)
        {
            Hunter h = Hunter;
            _runPerfect = true;
            PerfectDodges++;
            Dodges++;
            WitchLeft = _path.WitchSeconds;
            HandPlay.ArmCounter(h, _cfg, _cfg.PerfectCounter);
            AddRage(_cfg.RageOnPerfect);
            Ink = Math.Min(_path.InkMax, Ink + _path.InkOnPerfect);
            Emit(HuntEventKind.PerfectDodge, attacker != null ? attacker.Id : -1, 0f, false, h.X, h.Y, move);
        }

        // ------------------------------------------------------------------ đàn quái

        /// <summary>Quái vừa ra: đứng vào đội hình, chỉnh máu / công theo kiểu đàn.</summary>
        private void Place(HuntMonster m, HuntSpawn s)
        {
            if (s.Placed)
            {
                float r = Arena.EdgeAngle(s.Angle) + 0.2f + m.Size + s.Back;
                m.X = (float)Math.Cos(s.Angle) * r;
                m.Y = (float)Math.Sin(s.Angle) * r;
                Face(m, -m.X, -m.Y);
            }
            m.Extra = s.Extra;
            Thin(m);
            GiveSeals(m, s.Seals);
        }

        /// <summary>Máu / công của quái đàn (con trùm gọi ra cũng vậy).</summary>
        private void Thin(HuntMonster m)
        {
            m.Def = _path.DefOf(m.Def);
            float hp = m.Def.Boss ? _path.BossHp : m.Elite ? _path.EliteHp : _path.SwarmHp;
            m.Hp = m.MaxHp = Math.Max(1f, m.MaxHp * hp * _matchHp);
            m.Atk = Math.Max(1f, m.Atk * (m.Def.Boss ? _path.BossAtk : _path.SwarmAtk) * _plan.PathAtk * _matchAtk);
        }

        /// <summary>Đông quái nhưng cùng lúc chỉ MaxWindups con lấy đà (trùm, quái cướp tổ không phải chờ).</summary>
        private bool WindupRoom(HuntMonster me)
        {
            if (_path == null || me.Def.Boss) return true;
            int n = 0;
            foreach (HuntMonster m in _monsters)
                if (m != me && m.IsAlive && !m.Def.Boss && m.Raider == me.Raider && m.Phase == MonsterPhase.Windup) n++;
            return n < _path.MaxWindups;
        }

        // ------------------------------------------------------------------ dãy quả sáng

        private void PickFruits()
        {
            if (_plan.Goal != HuntGoal.Collect) return;
            Hunter h = Hunter;
            foreach (HuntPickup p in _pickups)
            {
                if (!p.Alive || Dist(p.X, p.Y, h.X, h.Y) > _cfg.PickupReach) continue;
                p.Alive = false;
                Collected++;
                if (_trail.Contains(p.Id)) _trailThisRun++;
                Heal(_path.FruitHeal * h.MaxHp);
                Emit(HuntEventKind.Collected, p.Id, _plan.GoalCount, false, p.X, p.Y, Collected);
                if (Collected < _plan.GoalCount) continue;
                Win();
                return;
            }
        }

        private void UpdateTrail(float dt)
        {
            if (_route == null) PickFruits();   // đang chạy theo đường thì đã nhặt từng bước nhỏ
            if (Outcome != HuntOutcome.None) return;
            _pickups.RemoveAll(p => !p.Alive);
            if (_pickups.Count > 0 || Collected >= _plan.GoalCount || _route != null) return;
            _pickupTimer -= dt;
            _trailWait -= dt;
            if (_pickupTimer > 0f || Kills < _trailKills && _trailWait > 0f) return;
            _pickupTimer = _path.TrailEvery;
            _trailKills = Kills + _path.TrailKills;
            _trailWait = _path.TrailWait;
            int n = Math.Min(_path.TrailCount, _plan.GoalCount - Collected);
            _trail.Clear();
            _trailSize = n;
            Hunter h = Hunter;
            // cung quả cong nhẹ, đầu gần nhất cách bé vài bước; thử vài chỗ tới khi cả dãy nằm gọn trong bãi, không vướng đá
            var x = new float[n];
            var y = new float[n];
            for (int tries = 0; tries < 24; tries++)
            {
                float a = (float)(_rng.NextDouble() * Math.PI * 2.0), rad = 1.2f + (float)_rng.NextDouble() * (Arena.MinEdge - 2.2f);
                float cx = (float)Math.Cos(a) * rad, cy = (float)Math.Sin(a) * rad;
                float dir = (float)(_rng.NextDouble() * Math.PI * 2.0), bend = ((float)_rng.NextDouble() - 0.5f) * 0.9f;
                bool ok = true;
                for (int i = 0; i < n; i++)
                {
                    x[i] = cx;
                    y[i] = cy;
                    ok &= Arena.Inside(cx, cy, 0.7f) && !Arena.HitsObstacle(cx, cy, 0.5f) && Dist(cx, cy, h.X, h.Y) >= 1.6f;
                    cx += (float)Math.Cos(dir) * _path.TrailGap;
                    cy += (float)Math.Sin(dir) * _path.TrailGap;
                    dir += bend;
                }
                if (ok) break;
            }
            for (int i = 0; i < n; i++)
            {
                ClampToArena(ref x[i], ref y[i], 0.45f);
                var pk = new HuntPickup { Id = _nextId++, X = x[i], Y = y[i] };
                _pickups.Add(pk);
                _trail.Add(pk.Id);
                Emit(HuntEventKind.PickupSpawn, -1, 0f, false, pk.X, pk.Y, pk.Id);
            }
        }
    }
}
