using System;
using System.Collections.Generic;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Battle
{
    /// <summary>Loại nét chủ vẽ ở Săn quái. Số khớp <see cref="HuntStyle.Strokes"/>.</summary>
    public enum HuntGesture { Slash = 0, V = 1, Caret = 2, Z = 3, Spiral = 4, Circle = 5, Flick = 6, Tap = 7 }

    /// <summary>
    /// Bé nhìn chủ đánh (Phase 27 mốc 3, G75 học theo nét vẽ): mỗi nét ghi loại nét, xuyên mấy con, bắt đầu từ con nào, nghỉ tay bao lâu;
    /// ấn trên đầu quái chủ có phá không; vùng đỏ chủ có né không. Ghi thẳng vào HuntStyle của bé.
    /// </summary>
    public sealed class HuntRecorder
    {
        private readonly HuntStyle _h;
        private readonly Dictionary<int, bool> _red = new Dictionary<int, bool>();   // quái id → bé đang trong vùng đỏ lúc báo đòn
        private readonly List<HuntMonster> _hits = new List<HuntMonster>();
        private float _idle;
        private bool _started, _drawnBefore;

        public HuntRecorder(HuntStyle style)
        {
            _h = style;
        }

        /// <summary>Đã ghi mấy nét.</summary>
        public int Samples { get; private set; }

        private bool Start()
        {
            if (_h == null) return false;
            if (!_started)
            {
                _started = true;
                HuntLearn.NewFight(_h);   // chủ bắt đầu dạy trận này: số cũ phai bớt (trận bé tự đánh từ đầu thì không phai)
            }
            return true;
        }

        /// <summary>Gọi mỗi bước mô phỏng (trước Step).</summary>
        public void Observe(HuntSimulation sim, float dt)
        {
            if (sim.Outcome != HuntOutcome.None || sim.Hunter.Action == HunterAction.Dead || !Start()) return;
            TrackRed(sim);
            if (!sim.Drawing && !sim.Storming && !sim.Hunter.OnPath && !sim.Walking && sim.QueuedStrokes == 0 && AnyMonster(sim)) _idle += dt;
        }

        /// <summary>Chủ sắp nhấc tay, `r` = đường bé sẽ chạy (gọi trước Sim.Stroke, lúc ấn chưa vỡ).</summary>
        public void Stroked(HuntSimulation sim, HuntRoute r)
        {
            if (r == null || !Start()) return;
            Samples++;
            if (_drawnBefore) HuntLearn.NoteRest(_h, _idle);
            _drawnBefore = true;
            _idle = 0f;
            sim.Hits(r, _hits);
            HuntGesture g = Of(r);
            if (r.Shape == Shape.None || sim.Waiting(r.Shape) == 0) HuntLearn.Count(_h, (int)g);   // hình vẽ để phá ấn là đề bài, không phải thói quen
            if (g != HuntGesture.Slash || _hits.Count == 0) return;
            HuntLearn.NoteChain(_h, _hits.Count);
            HuntLearn.CountTarget(_h, TargetOf(sim, _hits[0]));
        }

        /// <summary>Chủ chạm bãi cho bé chạy.</summary>
        public void Tapped()
        {
            if (Start()) HuntLearn.Count(_h, (int)HuntGesture.Tap);
        }

        /// <summary>Việc vừa xảy ra lúc chủ đang đánh.</summary>
        public void Saw(HuntEvent e)
        {
            if (!Start()) return;
            if (e.Kind == HuntEventKind.SealOn) _h.SealSeen += Math.Max(1f, e.Amount);
            else if (e.Kind == HuntEventKind.SealBreak) _h.SealBroke = Math.Min(_h.SealSeen, _h.SealBroke + 1f);
        }

        public static HuntGesture Of(HuntRoute r)
        {
            if (r.Flick) return HuntGesture.Flick;
            if (r.Loop) return HuntGesture.Circle;
            switch (r.Shape)
            {
                case Shape.V: return HuntGesture.V;
                case Shape.Caret: return HuntGesture.Caret;
                case Shape.Z: return HuntGesture.Z;
                case Shape.Spiral: return HuntGesture.Spiral;
                case Shape.Circle: return HuntGesture.Circle;
                default: return HuntGesture.Slash;
            }
        }

        private static bool AnyMonster(HuntSimulation sim)
        {
            foreach (HuntMonster m in sim.Monsters)
                if (m.IsAlive && m.Entered) return true;
            return false;
        }

        /// <summary>Con đầu tiên của đường chém là con gần nhất (0), con yếu máu nhất (1) hay con mạnh nhất bãi (2).</summary>
        private static int TargetOf(HuntSimulation sim, HuntMonster first)
        {
            Hunter h = sim.Hunter;
            if (first.Def.Boss || first.Elite) return 2;
            HuntMonster near = null;
            float bd = float.MaxValue, weak = 1f;
            foreach (HuntMonster m in sim.Monsters)
            {
                if (!m.IsAlive || !m.Entered) continue;
                float d = HuntMath.Dist(h.X, h.Y, m.X, m.Y);
                weak = Math.Min(weak, m.Hp01);
                if (d >= bd) continue;
                bd = d;
                near = m;
            }
            return first != near && first.Hp01 < 0.6f && first.Hp01 <= weak + 0.05f ? 1 : 0;
        }

        private static bool Inside(HuntSimulation sim, HuntMonster m) =>
            m.Telegraph.Distance(sim.Hunter.X, sim.Hunter.Y) - sim.Config.HunterSize <= 0f;

        /// <summary>Vùng đỏ trùm lên bé lúc quái báo đòn = 1 lần "thấy"; tới lúc đòn nổ mà bé đã ra ngoài = 1 lần "né".</summary>
        private void TrackRed(HuntSimulation sim)
        {
            foreach (HuntMonster m in sim.Monsters)
            {
                bool windup = m.IsAlive && m.HasTelegraph && m.Phase == MonsterPhase.Windup;
                if (windup)
                {
                    if (!_red.ContainsKey(m.Id) && Inside(sim, m))
                    {
                        _red[m.Id] = true;
                        _h.RedSeen += 1f;
                    }
                    continue;
                }
                if (!_red.Remove(m.Id)) continue;
                if (!m.IsAlive) _h.RedSeen = Math.Max(0f, _h.RedSeen - 1f);   // quái gục trước khi đòn nổ: không tính
                else if (!Inside(sim, m) || sim.Hunter.OnPath) _h.RedDodged += 1f;
            }
        }
    }

    /// <summary>
    /// Bé tự đánh (nút Tự đánh, Phase 27 mốc 3): vẽ theo đúng cách chủ đã dạy trong HuntStyle. Chủ hay khoanh thì bé khoanh, chủ hay phá ấn thì bé phá,
    /// chủ né vùng đỏ thì bé né (không né thì bé cũng đứng chịu), chủ nối nhiều con thì bé nối nhiều. Dạy càng nhiều trận, chủ thắng càng nhiều thì tay bé càng khéo.
    /// </summary>
    public sealed class HuntPilot
    {
        private readonly HuntPathBot _bot;

        public HuntPilot(HuntStyle style, ulong seed)
        {
            OwnerRules.Fix(style);
            _bot = new HuntPathBot(HandOf(style), seed ^ 0xA0705EEDUL);
        }

        /// <summary>Bàn tay của bé theo thói quen đã học.</summary>
        public static HuntHand HandOf(HuntStyle h)
        {
            // tay khéo tới đâu: dạy nhiều trận thì quen tay, chủ thắng nhiều thì bé học được cách thắng
            float fights = h?.OwnerFights ?? 0, skill = 0.05f + 0.2f * Math.Min(1f, fights / 20f) + 0.35f * ((h?.OwnerWins ?? 0) + 1f) / (fights + 4f);
            HuntHand hand = HuntHand.Of(skill);
            if (h == null) return hand;
            // chủ lao theo nét vốn đã thoát chừng 1/3 vùng đỏ dù không để ý: phần hơn mới là né thật
            hand.Dodge = Clamp((HuntLearn.RedShare(h) - 0.35f) / 0.6f, 0.04f, 0.95f);
            // 1 ấn treo trên đầu quái qua vài nét mới phá: phá được 9/10 ấn nghĩa là mỗi lần nhấc tay để ý chừng 1/2
            hand.Seal = Clamp(1f - (float)Math.Pow(1f - Math.Min(0.99f, HuntLearn.SealShare(h)), 1.0 / 3.0), 0.05f, 0.95f);
            hand.Loop = Clamp(HuntLearn.StrokeShare(h, (int)HuntGesture.Circle) * 3.5f, 0.05f, 0.95f);
            float free = 0f;
            for (int k = 0; k < hand.Shapes.Length; k++) free += hand.Shapes[k] = HuntLearn.StrokeShare(h, (int)HuntGesture.V + k);
            hand.Free = Clamp(free * 1.8f, 0.02f, 0.9f);
            hand.Roam = Clamp(HuntLearn.StrokeShare(h, (int)HuntGesture.Tap) * 1.2f - 0.12f, 0f, 0.7f);
            hand.Weak = HuntLearn.TargetShare(h, 1);
            hand.Strong = HuntLearn.TargetShare(h, 2);
            if (h.Chain > 0f) hand.Chain = Math.Max(2, Math.Min(8, (int)Math.Round(h.Chain) + 1));
            if (h.Rest >= 0f) hand.Rest = Clamp(h.Rest, 0.15f, 2.5f);
            return hand;
        }

        private static float Clamp(float v, float lo, float hi) => Math.Max(lo, Math.Min(hi, v));

        public HuntHand Hand => _bot.Hand;

        /// <summary>Bé đang vẽ dở (màn chơi hiện nét chạy theo): nét định vẽ + đã vẽ được mấy phần.</summary>
        public bool Drawing => _bot.Drawing;
        public IReadOnlyList<PathPoint> Plan => _bot.Plan;
        public float Drawn01 => _bot.Drawn01;

        public void Act(HuntSimulation sim, float dt) => _bot.Act(sim, dt);

        /// <summary>Chủ lấy lại tay: bỏ nét đang vẽ dở.</summary>
        public void Drop(HuntSimulation sim) => _bot.Drop(sim);

        /// <summary>Bé tự đánh trọn 1 màn (test / đo).</summary>
        public static HuntOutcome Play(HuntSimulation sim, HuntPilot pilot) => HuntPathBot.Play(sim, pilot._bot, out _);
    }
}
