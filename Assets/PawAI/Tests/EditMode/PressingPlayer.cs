using System;
using System.Collections.Generic;
using PawAI.Battle;
using PawAI.Core;

namespace PawAI.Tests
{
    /// <summary>Kiểu đánh của người chơi giả: dí sát / đứng yên mặc bé tự cào / thả diều (giữ cách xa, ra chiêu rồi chạy).</summary>
    public enum PressStyle { Press = 0, StandStill = 1, Kite = 2 }

    /// <summary>
    /// Người chơi giả kiểu "dí" (22/12/2026, Dat: "lúc tôi chơi thỉnh thoảng boss cứ chạy mà k đánh trả ... nhất là khi tôi dí boss tới gần viền"):
    /// luôn kéo tới sát đối thủ rồi buông tay cho bé tự cào, Vồ / ra chiêu khi hồi xong (chậm hơn bot: phải vẽ ấn), né vùng đỏ theo `dodge`,
    /// không bao giờ bỏ chạy vì máu thấp như BotController. Dùng chung cho test và Tools (TowerBalance, DuelBalance, UiPreview).
    /// </summary>
    public sealed class PressingPlayer : IDuelController
    {
        private readonly SeededRandom _r;
        private readonly float _dodge;
        private readonly bool _pin;
        private readonly Dictionary<int, float> _seen = new Dictionary<int, float>();
        private float _nextAct;

        public PressStyle Style;

        /// <summary>Thói quen người mới: quên nút khiên / không bao giờ lướt (chỉ đi bộ ra khỏi vùng đỏ).</summary>
        public bool NoGuard, NoRoll;

        /// <param name="dodge">Tỉ lệ nhận ra vùng đỏ dưới chân mà né (0..1).</param>
        /// <param name="pin">Cố đứng phía tâm sân để đẩy đối thủ ra viền.</param>
        public PressingPlayer(ulong seed, float dodge = 0.6f, bool pin = false)
        {
            _r = new SeededRandom(seed, 7UL);
            _dodge = dodge;
            _pin = pin;
        }

        public DuelCommand Think(DuelSimulation sim, int side)
        {
            DuelFighter me = sim.Fighters[side], foe = sim.Opponent(side);
            if (sim.IsOver || !me.Alive) return default;
            float now = sim.Time, dx = foe.X - me.X, dy = foe.Y - me.Y, d = Math.Max(1e-3f, Len(dx, dy)), gap = sim.Gap;
            foreach (DuelStrike s in sim.Strikes)   // vùng đỏ dưới chân: thấy hay không, phản xạ 0,25–0,5 giây rồi chạy ra / lướt
            {
                if (s.Owner == side || s.Done || s.Zone.Distance(me.X, me.Y) > 0.5f) continue;
                if (!_seen.TryGetValue(s.Id, out float at)) _seen[s.Id] = at = _r.NextDouble() < _dodge ? now + 0.25f + 0.25f * (float)_r.NextDouble() : float.MaxValue;
                if (now < at) continue;
                float ax = me.X - s.Zone.X, ay = me.Y - s.Zone.Y;
                if (s.Zone.Shape == ZoneShape.Line)
                {
                    float turn = -ax * s.Zone.DirY + ay * s.Zone.DirX >= 0f ? 1f : -1f;
                    ax = -s.Zone.DirY * turn;
                    ay = s.Zone.DirX * turn;
                }
                if (Math.Abs(ax) + Math.Abs(ay) < 1e-3f) ax = 1f;
                return !NoRoll && s.Delay < 0.3f && sim.RollReady(side) ? DuelCommand.Roll(ax, ay) : DuelCommand.Move(ax, ay);
            }
            if (now >= _nextAct)
            {
                _nextAct = now + 0.2f + 0.3f * (float)_r.NextDouble();
                if (sim.UltimateReady(side) && gap < 2.5f) return DuelCommand.Drawn(DuelAction.Ultimate, 1);
                if (sim.SkillReady(side) && gap < 3f && _r.NextDouble() < 0.4) return DuelCommand.Drawn(DuelAction.Skill, 1);
                if (!NoGuard && sim.DefendReady(side) && me.Hp01 < 0.7f && _r.NextDouble() < 0.5) return DuelCommand.Do(DuelAction.Defend);
                if (sim.PounceReady(side) && _r.NextDouble() < 0.6) return DuelCommand.Do(DuelAction.Pounce);
            }
            if (Style == PressStyle.StandStill) return default;
            if (Style == PressStyle.Kite)
            {
                if (gap >= 2.6f) return default;
                float r = Len(me.X, me.Y), ax = -dx / d, ay = -dy / d;
                if (r > sim.Config.ArenaRadius - 1.3f)   // chạy xa ra, sát viền thì vòng theo viền
                {
                    float turn = -ax * me.Y + ay * me.X >= 0f ? 1f : -1f;
                    ax = -me.Y / r * turn - me.X / r * 0.3f;
                    ay = me.X / r * turn - me.Y / r * 0.3f;
                }
                return DuelCommand.Move(ax, ay);
            }
            if (gap <= (_pin ? 0.35f : 1.2f) && !foe.Body.Invisible) return DuelCommand.Move(0f, 0f);
            float tx = foe.X, ty = foe.Y;
            if (_pin)   // đứng giữa đối thủ và tâm sân
            {
                float r = Math.Max(0.1f, Len(foe.X, foe.Y));
                tx -= foe.X / r * 0.7f;
                ty -= foe.Y / r * 0.7f;
            }
            return DuelCommand.Move(tx - me.X, ty - me.Y);
        }

        private static float Len(float x, float y) => (float)Math.Sqrt(x * x + y * y);
    }
}
