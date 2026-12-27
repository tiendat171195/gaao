using System;
using System.Collections.Generic;
using PawAI.Battle;
using PawAI.Core;

namespace PawAI.Tests
{
    /// <summary>Kiểu đánh của người chơi giả: chơi đủ (vuốt né + vẽ hình) / buông tay mặc bé tự cào / vẽ liên tục mà không né.</summary>
    public enum PressStyle { Press = 0, HandsOff = 1, Mash = 2 }

    /// <summary>
    /// Người chơi giả (G69: chỉ có vuốt và vẽ hình): vẽ hình nào hồi xong thì vẽ, chậm hơn bot (vẽ 1 hình mất 0,5–0,9 giây), vuốt né vùng đỏ
    /// dưới chân theo tỉ lệ `dodge`. Dùng chung cho test và Tools (TowerBalance, DuelBalance, UiPreview).
    /// </summary>
    public sealed class PressingPlayer : IDuelController
    {
        private readonly SeededRandom _r;
        private readonly float _dodge;
        private readonly Dictionary<int, float> _seen = new Dictionary<int, float>();
        private float _nextAct = 0.5f;

        public PressStyle Style;

        /// <summary>Thói quen người mới: quên hình khiên / không bao giờ vuốt.</summary>
        public bool NoGuard, NoRoll;

        /// <param name="dodge">Tỉ lệ nhận ra vùng đỏ dưới chân mà vuốt né (0..1).</param>
        public PressingPlayer(ulong seed, float dodge = 0.6f)
        {
            _r = new SeededRandom(seed, 7UL);
            _dodge = dodge;
        }

        public DuelCommand Think(DuelSimulation sim, int side)
        {
            DuelFighter me = sim.Fighters[side], foe = sim.Opponent(side);
            if (sim.IsOver || !me.Alive || Style == PressStyle.HandsOff) return default;
            float now = sim.Time;
            if (!NoRoll && Style != PressStyle.Mash)
                foreach (DuelStrike s in sim.Strikes)   // vùng đỏ dưới chân: thấy hay không, vuốt lúc đòn còn 0,1–0,45 giây
                {
                    if (s.Owner == side || s.Done || !s.Zone.Touches(me.X, me.Y, me.Size)) continue;
                    if (!_seen.TryGetValue(s.Cast, out float at)) _seen[s.Cast] = at = _r.NextDouble() < _dodge ? 0.1f + 0.35f * (float)_r.NextDouble() : -1f;
                    if (s.Delay > at || !sim.RollReady(side)) continue;
                    float ax = me.X - s.Zone.X, ay = me.Y - s.Zone.Y;
                    if (s.Zone.Shape != ZoneShape.Circle)
                    {
                        float turn = -ax * s.Zone.DirY + ay * s.Zone.DirX >= 0f ? 1f : -1f;
                        ax = -s.Zone.DirY * turn;
                        ay = s.Zone.DirX * turn;
                    }
                    if (Math.Abs(ax) + Math.Abs(ay) < 1e-3f) ax = 1f;
                    return DuelCommand.Roll(ax, ay);
                }
            if (now < _nextAct) return default;
            _nextAct = now + 0.5f + 0.4f * (float)_r.NextDouble();
            if (sim.UltimateReady(side)) return Draw(DuelAction.Ultimate);
            if (!NoGuard && sim.DefendReady(side) && me.Hp01 < 0.75f) return Draw(DuelAction.Defend);
            if (sim.SkillReady(side) && !foe.Body.Invisible) return Draw(DuelAction.Skill);
            foreach (DuelMove m in me.Extras)   // G96: chiêu thêm cứ hồi xong là vẽ (hồi máu đợi mất máu đã)
            {
                DuelAction a = DuelMoves.ActionOf(m.Info.Id);
                if (sim.ExtraReady(side, a) && (m.Info.Type != SkillType.Heal || me.Hp01 < 0.7f)) return Draw(a);
            }
            if (sim.PounceReady(side)) return Draw(DuelAction.Pounce);
            _nextAct = now + 0.15f;
            return default;
        }

        private DuelCommand Draw(DuelAction a)
        {
            double r = _r.NextDouble();
            return DuelCommand.Drawn(a, r < 0.4 ? 2 : r > 0.85 ? 0 : 1);
        }
    }
}
