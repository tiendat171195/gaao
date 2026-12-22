using System;
using System.Collections.Generic;
using PawAI.Battle;
using PawAI.Core;

/// <summary>
/// Người chơi giả kiểu "dí" (22/12/2026, Dat: "lúc tôi chơi thỉnh thoảng boss cứ chạy mà k đánh trả ... nhất là khi tôi dí boss tới gần viền"):
/// luôn kéo tới sát đối thủ rồi buông tay cho bé tự cào, Vồ / ra chiêu khi hồi xong (chậm hơn bot: phải vẽ ấn), né vùng đỏ theo `dodge`,
/// không bao giờ bỏ chạy vì máu thấp. `Pin` = cố đứng phía tâm sân để đẩy đối thủ ra viền.
/// </summary>
sealed class Rusher : IDuelController
{
    private readonly SeededRandom _r;
    private readonly float _dodge;
    private readonly bool _pin;
    private readonly Dictionary<int, float> _seen = new Dictionary<int, float>();
    private float _nextAct, _mx, _my;

    /// <summary>0 = dí; 1 = đứng yên mặc bé tự cào, hồi chiêu là bấm; 2 = thả diều: giữ cách xa ~3 m, chỉ ra chiêu / vồ rồi chạy.</summary>
    public int Style;

    public Rusher(ulong seed, float dodge, bool pin)
    {
        _r = new SeededRandom(seed, 7UL);
        _dodge = dodge;
        _pin = pin;
    }

    public DuelCommand Think(DuelSimulation sim, int side)
    {
        DuelFighter me = sim.Fighters[side], foe = sim.Opponent(side);
        if (sim.IsOver || !me.Alive) return default;
        float now = sim.Time, dx = foe.X - me.X, dy = foe.Y - me.Y, d = MathF.Max(1e-3f, MathF.Sqrt(dx * dx + dy * dy)), gap = sim.Gap;
        foreach (DuelStrike s in sim.Strikes)   // vùng đỏ dưới chân: thấy hay không, phản xạ 0,25–0,5 giây rồi chạy ra / lướt
        {
            if (s.Owner == side || s.Done || s.Zone.Distance(me.X, me.Y) > 0.5f) continue;
            if (!_seen.TryGetValue(s.Id, out float at)) _seen[s.Id] = at = _r.NextDouble() < _dodge ? now + 0.25f + 0.25f * (float)_r.NextDouble() : float.MaxValue;
            if (now < at) continue;
            float ax = me.X - s.Zone.X, ay = me.Y - s.Zone.Y;
            if (s.Zone.Shape == ZoneShape.Line)
            {
                float side1 = -ax * s.Zone.DirY + ay * s.Zone.DirX >= 0f ? 1f : -1f;
                ax = -s.Zone.DirY * side1;
                ay = s.Zone.DirX * side1;
            }
            if (MathF.Abs(ax) + MathF.Abs(ay) < 1e-3f) ax = 1f;
            return s.Delay < 0.3f && sim.RollReady(side) ? DuelCommand.Roll(ax, ay) : DuelCommand.Move(ax, ay);
        }
        if (now >= _nextAct)
        {
            _nextAct = now + 0.2f + 0.3f * (float)_r.NextDouble();
            if (sim.UltimateReady(side) && gap < 2.5f) return DuelCommand.Drawn(DuelAction.Ultimate, 1);
            if (sim.SkillReady(side) && gap < 3f && _r.NextDouble() < 0.4) return DuelCommand.Drawn(DuelAction.Skill, 1);
            if (sim.DefendReady(side) && me.Hp01 < 0.7f && _r.NextDouble() < 0.5) return DuelCommand.Do(DuelAction.Defend);
            if (sim.PounceReady(side) && _r.NextDouble() < 0.6) return DuelCommand.Do(DuelAction.Pounce);
        }
        if (Style == 1) return default;
        if (Style == 2 && gap < 2.6f)   // chạy xa ra, sát viền thì vòng theo viền
        {
            float r = MathF.Sqrt(me.X * me.X + me.Y * me.Y), ax = -dx / d, ay = -dy / d;
            if (r > sim.Config.ArenaRadius - 1.3f)
            {
                float turn = -ax * me.Y + ay * me.X >= 0f ? 1f : -1f;
                ax = -me.Y / r * turn - me.X / r * 0.3f;
                ay = me.X / r * turn - me.Y / r * 0.3f;
            }
            return DuelCommand.Move(ax, ay);
        }
        if (Style == 2) return default;
        float want = _pin ? 0.35f : 1.2f;
        _mx = _my = 0f;
        if (gap > want || foe.Body.Invisible)
        {
            float tx = foe.X, ty = foe.Y;
            if (_pin)   // đứng giữa đối thủ và tâm sân
            {
                float r = MathF.Max(0.1f, MathF.Sqrt(foe.X * foe.X + foe.Y * foe.Y));
                tx -= foe.X / r * 0.7f;
                ty -= foe.Y / r * 0.7f;
            }
            float ux = tx - me.X, uy = ty - me.Y;
            _mx = ux;
            _my = uy;
        }
        return DuelCommand.Move(_mx, _my);
    }
}
