using System;
using System.Collections.Generic;

namespace PawAI.Battle
{
    /// <summary>
    /// G71 "Vẽ đường săn" bản dồn dập (theo góp ý: quái chết nhanh quá, muốn vẽ nhiều hơn):
    ///  * quái mang ẤN trên đầu: vẽ đúng hình ở đâu cũng được, mọi con mang hình đó vỡ ấn cùng lúc, nổ lây ra xung quanh;
    ///  * hình nào cũng có đòn riêng: V nện, ∧ hất choáng, Z sét nhảy, xoắn ốc gọi lốc, khoanh thì gom như cũ;
    ///  * NHỊP: vẽ liền tay (nhất là đổi hình) thì đòn mạnh dần; * BÃO NÉT: đầy thanh thì vài giây ngón tay thành lưỡi dao, vẽ loạn thoải mái.
    /// </summary>
    public sealed partial class HuntSimulation
    {
        private readonly List<HuntMonster> _breaking = new List<HuntMonster>();
        private HuntHitTag _pathTag;

        /// <summary>Đã phá mấy lớp ấn / nhiều nhất mấy con trong 1 nét / đã vẽ mấy hình.</summary>
        public int SealsBroken { get; private set; }
        public int BestBreak { get; private set; }
        public int ShapesDrawn { get; private set; }

        /// <summary>Trên bãi có mấy con đang chờ hình này (thẻ hình ở đáy màn sáng lên theo).</summary>
        public int Waiting(Shape s)
        {
            if (s == Shape.None) return 0;   // con không mang ấn không phải là đang "chờ"
            int n = 0;
            foreach (HuntMonster m in _monsters)
                if (m.IsAlive && m.Entered && m.Seal == s) n++;
            return n;
        }

        private void GiveSeals(HuntMonster m, Shape[] seals)
        {
            m.Seals.Clear();
            if (seals != null) m.Seals.AddRange(seals);
            m.SealMax = m.Seals.Count;
            m.StormHits = 0;
            m.SealIn = _path.SealShowSeconds;
        }

        private void TickSeals(float dt)
        {
            foreach (HuntMonster m in _monsters)
            {
                if (m.Seals.Count == 0 || m.SealIn <= 0f || !m.IsAlive || !m.Entered || (m.SealIn -= dt) > 0f) continue;
                Emit(HuntEventKind.SealOn, m.Id, m.SealMax, false, m.X, m.Y, (int)m.Seal);
            }
        }

        /// <summary>Trùm tụt máu tới mốc: bật ấn hộ thể, mỗi mốc 1 bộ hình.</summary>
        private void BossSeal(HuntMonster m)
        {
            if (m.SealStage >= _path.BossSealAt.Length || m.Seals.Count > 0 || m.Hp01 > _path.BossSealAt[m.SealStage] || m.StaggerLeft > 0f) return;
            GiveSeals(m, _path.BossSeals[m.SealStage % _path.BossSeals.Length]);
            m.SealStage++;
        }

        private int BreakSeals(Shape s)
        {
            _breaking.Clear();
            if (s == Shape.None) return 0;
            foreach (HuntMonster m in _monsters)
                if (m.IsAlive && m.Entered && m.Seal == s) _breaking.Add(m);
            int n = _breaking.Count;
            foreach (HuntMonster m in _breaking)
                if (m.IsAlive && m.Seal == s) PopSeal(m);
            if (n > BestBreak) BestBreak = n;
            return n;
        }

        /// <summary>1 lớp ấn vỡ. Lớp cuối: nổ vào chính nó + lây ra con đứng sát, choáng; trùm / đầu đàn thì sụp thế, ăn đòn đau.</summary>
        private void PopSeal(HuntMonster m)
        {
            Shape s = m.Seals[0];
            m.Seals.RemoveAt(0);
            m.SealIn = 0f;
            m.StormHits = 0;
            SealsBroken++;
            FillStorm(_path.StormOnSeal);
            bool last = m.Seals.Count == 0;
            Emit(HuntEventKind.SealBreak, m.Id, m.Seals.Count, last, m.X, m.Y, (int)s);
            if (m.Phase == MonsterPhase.Windup) CancelWindup(m, 0.6f);
            if (!last)
            {
                if (m.StaggerLeft <= 0f) Stun(m, 0.35f);
                return;
            }
            float x = m.X, y = m.Y, k = 1f + _path.SealLayer * (m.SealMax - 1);
            _pathTag = HuntHitTag.SealBurst;
            HuntSkillDef burst = PathCut(_path.SealBurst * Melee.PowerMul * k), splash = PathCut(_path.SealSplashPower * Melee.PowerMul);
            DamageMonster(m, burst, burst.Power, 0f, true, 1f, pounce: true);
            foreach (HuntMonster o in _monsters)
                if (o != m && o.IsAlive && o.Entered && o.Seals.Count == 0 && Dist(o.X, o.Y, x, y) <= _path.SealSplash + o.Size)
                    DamageMonster(o, splash, splash.Power, 0f, false, 0.5f, counter: false, pounce: true);
            _pathTag = HuntHitTag.None;
            if (!m.IsAlive) return;
            if (m.HasPoise)
            {
                m.Poise = 0f;
                m.StaggerLeft = m.StunLeft = m.Def.Boss ? _path.BossBreak : _cfg.StaggerSeconds;
                m.Phase = MonsterPhase.Stunned;
                m.HasTelegraph = false;
                m.ExtraZones.Clear();
                m.WindupLeft01 = -1f;
                m.ChargeLeft = 0f;
                Emit(HuntEventKind.Staggered, m.Id, 0f, false, m.X, m.Y, 0);
            }
            else Stun(m, _path.SealStun);
        }

        // ------------------------------------------------------------------ đòn của từng hình

        /// <summary>Lốc xoáy của nét xoắn ốc (null = không có).</summary>
        public sealed class Twister
        {
            public float X, Y, Left, Radius;
            internal float Tick;
        }

        private readonly List<Twister> _twisters = new List<Twister>();
        public IReadOnlyList<Twister> Twisters => _twisters;

        private void ShapeStrike(HuntRoute r)
        {
            switch (r.Shape)
            {
                case Shape.V:   // nện xuống mũi nhọn: đau
                    Blast(r.Tip, Shape.V, _path.SlamRadius, _path.SlamPower, _path.SlamStun);
                    break;
                case Shape.Caret:   // hất tung: nhẹ tay nhưng choáng lâu, cả đám đứng im cho nét sau
                    Blast(r.Tip, Shape.Caret, _path.TossRadius, _path.TossPower, _path.TossStun);
                    break;
                case Shape.Z:
                    Lightning();
                    break;
                case Shape.Spiral:
                {
                    PathPoint c = r.Loop ? new PathPoint(r.CenterX, r.CenterY) : r.Middle;
                    if (_twisters.Count >= 2) _twisters.RemoveAt(0);
                    _twisters.Add(new Twister { X = c.X, Y = c.Y, Left = _path.TwisterSeconds, Radius = _path.TwisterRadius });
                    Emit(HuntEventKind.ShapeHit, -1, _path.TwisterRadius, false, c.X, c.Y, (int)Shape.Spiral);
                    break;
                }
            }
        }

        private void Blast(PathPoint at, Shape look, float radius, float power, float stun)
        {
            Emit(HuntEventKind.ShapeHit, -1, radius, false, at.X, at.Y, (int)look);
            HuntSkillDef s = PathCut(power * Melee.PowerMul);
            foreach (HuntMonster m in _monsters)
            {
                if (!m.IsAlive || !m.Entered || Dist(m.X, m.Y, at.X, at.Y) > radius + m.Size) continue;
                DamageMonster(m, s, s.Power, 0f, true, 0.7f, counter: false, pounce: true);
                if (m.IsAlive && m.StaggerLeft <= 0f && m.Seals.Count == 0) Stun(m, stun * (m.HasPoise ? 0.35f : 1f));
            }
        }

        /// <summary>Sét nhảy từ bé sang con gần nhất, rồi con gần nhất kế tiếp...</summary>
        private void Lightning()
        {
            float x = Hunter.X, y = Hunter.Y;
            Emit(HuntEventKind.ShapeHit, -1, _path.ZapRange, false, x, y, (int)Shape.Z);
            HuntSkillDef s = PathCut(_path.ZapPower * Melee.PowerMul);
            _breaking.Clear();
            for (int i = 0; i < _path.ZapCount; i++)
            {
                HuntMonster next = null;
                float best = i == 0 ? _path.ZapFirst : _path.ZapRange;   // phát đầu với xa hơn: vẽ Z là phải có sét
                foreach (HuntMonster m in _monsters)
                {
                    if (!m.IsAlive || !m.Entered || _breaking.Contains(m)) continue;
                    float d = Dist(m.X, m.Y, x, y);
                    if (d >= best) continue;
                    best = d;
                    next = m;
                }
                if (next == null) break;
                _breaking.Add(next);
                x = next.X;
                y = next.Y;
                Emit(HuntEventKind.Zap, next.Id, 0f, false, x, y, i);
                DamageMonster(next, s, s.Power, 0f, true, 0.6f, counter: false, pounce: true);
                if (next.IsAlive && next.StaggerLeft <= 0f && next.Seals.Count == 0) Stun(next, _path.ZapStun * (next.HasPoise ? 0.35f : 1f));
            }
        }

        private void TickTwisters(float dt)
        {
            for (int i = _twisters.Count - 1; i >= 0; i--)
            {
                Twister t = _twisters[i];
                bool bite = (t.Tick -= dt) <= 0f;
                if (bite) t.Tick += _path.TwisterEvery;
                HuntSkillDef s = bite ? PathCut(_path.TwisterPower * Melee.PowerMul) : null;
                foreach (HuntMonster m in _monsters)
                {
                    if (!m.IsAlive || !m.Entered || m.RoarLeft > 0f) continue;
                    float d = Dist(m.X, m.Y, t.X, t.Y);
                    if (d > t.Radius + m.Size) continue;
                    if (!m.HasPoise && m.PullLeft <= 0f && d > 0.5f)   // cuốn vào giữa, quay quanh tâm lốc
                    {
                        float nx = (t.X - m.X) / d, ny = (t.Y - m.Y) / d, step = Math.Min(d - 0.4f, _path.TwisterPull * dt);
                        m.X += (nx + ny * 0.9f) * step;
                        m.Y += (ny - nx * 0.9f) * step;
                    }
                    if (bite) DamageMonster(m, s, s.Power, 0f, false, 0.25f, counter: false, pounce: !m.HasPoise);
                }
                if ((t.Left -= dt) <= 0f) _twisters.RemoveAt(i);
            }
        }

        // ------------------------------------------------------------------ nhịp vẽ

        /// <summary>Nhịp: vẽ liền tay trúng quái thì lên, vẽ hình khác hình trước lên nhanh gấp đôi, nghỉ tay thì tụt dần, trúng đòn thì tụt mạnh. Mỗi nhịp đòn mạnh thêm FlowStep.</summary>
        public int Flow { get; private set; }
        public int BestFlow { get; private set; }
        public float FlowLeft { get; private set; }
        private Shape _flowShape;

        private float FlowMul => 1f + _path.FlowStep * Flow;

        private void FlowHit(Shape s)
        {
            Flow = Math.Min(_path.FlowMax, Flow + (Flow > 0 && s != Shape.None && s != _flowShape ? 2 : 1));
            if (Flow > BestFlow) BestFlow = Flow;
            _flowShape = s;
            FlowLeft = _path.FlowSeconds;
            Emit(HuntEventKind.Flow, -1, 0f, false, Hunter.X, Hunter.Y, Flow);
        }

        private void FlowBreak()
        {
            if (_path == null || Flow <= 0) return;
            Flow = Math.Max(0, Flow - _path.FlowHurt);
            Emit(HuntEventKind.Flow, -1, -1f, false, Hunter.X, Hunter.Y, Flow);
        }

        private void TickFlow(float dt)
        {
            if (Flow <= 0 || _route != null || Storming) return;
            if ((FlowLeft -= dt) > 0f) return;
            Flow--;
            FlowLeft = _path.FlowFade;
            if (Flow == 0) Emit(HuntEventKind.Flow, -1, 0f, false, Hunter.X, Hunter.Y, 0);
        }

        // ------------------------------------------------------------------ Bão nét

        private float _storm, _stormX, _stormY;
        private readonly HashSet<int> _stormed = new HashSet<int>();

        /// <summary>Thanh Bão nét (0..1): hạ quái, phá ấn thì đầy dần. Đầy rồi thì chạm ngón tay là bung.</summary>
        public float Storm01 => _path != null ? Math.Min(1f, _storm / _path.StormMax) : 0f;
        public bool StormReady => _path != null && !Storming && _storm >= _path.StormMax && Outcome == HuntOutcome.None;
        public bool Storming => StormLeft > 0f;
        public float StormLeft { get; private set; }
        public int StormCuts { get; private set; }
        public int Storms { get; private set; }

        private void FillStorm(float v)
        {
            if (_path == null || Storming || _storm >= _path.StormMax) return;
            _storm += v;
            if (_storm < _path.StormMax) return;
            _storm = _path.StormMax;
            Emit(HuntEventKind.StormReady, -1, 0f, false, Hunter.X, Hunter.Y, 0);
        }

        /// <summary>Bung Bão nét: ngón tay đi tới đâu bé chém tới đó, không tốn mực, không bị trúng đòn.</summary>
        public bool StartStorm()
        {
            if (!StormReady || Hunter.Action == HunterAction.Dead) return false;
            if (_finishT >= 0f) Finish();
            _storm = 0f;
            StormLeft = _path.StormSeconds;
            StormCuts = 0;
            Storms++;
            _stormed.Clear();
            _route = null;
            _pullT = -1f;
            _queue.Clear();
            StopWalk();
            Drawing = false;
            _runPerfect = true;
            Hunter.BiteT = -1f;
            Hunter.LungeLeft = 0f;
            _stormX = Hunter.X;
            _stormY = Hunter.Y;
            SetAction(HunterAction.Path);
            foreach (HuntMonster m in _monsters) m.StormCd = 0f;
            Emit(HuntEventKind.StormStart, -1, StormLeft, false, Hunter.X, Hunter.Y, 0);
            return true;
        }

        /// <summary>Ngón tay tới (x, y) trong lúc bão: bé lướt theo, chém mọi con trên đoạn vừa quét.</summary>
        public void StormMove(float x, float y)
        {
            if (!Storming || Outcome != HuntOutcome.None) return;
            Arena.Clamp(ref x, ref y, _cfg.HunterSize);
            float dx = x - _stormX, dy = y - _stormY, d = (float)Math.Sqrt(dx * dx + dy * dy);
            if (d < 0.06f) return;
            int n = Math.Max(1, (int)Math.Ceiling(d / 0.35f));
            for (int i = 1; i <= n; i++)
            {
                Hunter.X = _stormX + dx * i / n;
                Hunter.Y = _stormY + dy * i / n;
                foreach (HuntMonster m in _monsters)
                    if (m.IsAlive && m.Entered && m.StormCd <= 0f && Dist(m.X, m.Y, Hunter.X, Hunter.Y) <= SlashRange(m) + _path.StormReach) StormCut(m);
            }
            Face(Hunter, dx, dy);
            _stormX = x;
            _stormY = y;
            PickFruits();
        }

        private void StormCut(HuntMonster m)
        {
            m.StormCd = _path.StormGap;
            StormCuts++;
            _stormed.Add(m.Id);
            if (m.Seals.Count > 0 && ++m.StormHits >= _path.StormSealHits) PopSeal(m);
            if (!m.IsAlive) return;
            Emit(HuntEventKind.StormCut, m.Id, 0f, false, m.X, m.Y, StormCuts);
            HuntSkillDef s = PathCut(_path.StormPower * Melee.PowerMul);
            _pathTag = HuntHitTag.Storm;
            DamageMonster(m, s, s.Power, 0f, true, 0.3f, counter: false, pounce: true);
            _pathTag = HuntHitTag.None;
        }

        private void TickStorm(float dt)
        {
            foreach (HuntMonster m in _monsters) m.StormCd -= dt;
            if ((StormLeft -= dt) > 0f) return;
            StormLeft = 0f;
            Emit(HuntEventKind.StormEnd, -1, 0f, false, Hunter.X, Hunter.Y, StormCuts);   // hết bão: mọi con vừa bị chém nổ cùng lúc
            HuntSkillDef s = PathCut(_path.StormBlast * Melee.PowerMul);
            _pathTag = HuntHitTag.Storm | HuntHitTag.Finisher;
            foreach (HuntMonster m in _monsters)
                if (m.IsAlive && _stormed.Contains(m.Id)) DamageMonster(m, s, s.Power, 0f, true, 0.5f, counter: false, pounce: true);
            _pathTag = HuntHitTag.None;
            Hunter.InvulnLeft = Math.Max(Hunter.InvulnLeft, 0.4f);
            SetAction(HunterAction.Idle);
        }
    }
}
