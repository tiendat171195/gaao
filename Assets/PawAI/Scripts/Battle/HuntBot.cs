using System;
using System.Collections.Generic;
using PawAI.Core;

namespace PawAI.Battle
{
    /// <summary>
    /// Người chơi máy cho Săn quái kiểu mới (C# thuần, Phase 11.3): dùng trong test + đo cân bằng.
    /// Tay nghề 0..1 quyết định: có để ý vùng đỏ không, phản xạ nhanh hay chậm, né đạn, chạy giữ khoảng cách khi đã có đạn hệ,
    /// biết bấm chiêu hệ / thủ hệ / Tuyệt chiêu đúng lúc. Như người thật: kéo cần điều khiển để chạy, thả tay để bé tự đánh.
    /// </summary>
    public sealed class HuntBot
    {
        private readonly float _skill;
        private readonly IRandom _rng;
        private readonly Dictionary<int, float> _react = new Dictionary<int, float>();
        private readonly Dictionary<int, float> _seenAt = new Dictionary<int, float>();
        private readonly Dictionary<int, float> _shotReact = new Dictionary<int, float>();
        private float _kiteT, _sideT;
        private int _side = 1;

        public HuntBot(float skill, ulong seed)
        {
            _skill = Math.Max(0f, Math.Min(1f, skill));
            _rng = new SeededRandom(seed, 77UL);
        }

        public void Act(HuntSimulation sim, float dt)
        {
            Hunter h = sim.Hunter;
            if (h.Action == HunterAction.Dead || sim.Outcome != HuntOutcome.None)
            {
                sim.SetMove(0f, 0f);
                return;
            }
            HuntConfig c = sim.Config;
            _kiteT -= dt;
            _sideT -= dt;
            float mx = 0f, my = 0f;

            // 1) vùng đỏ sắp nổ dưới chân: chạy ra (tay nghề quyết định có để ý không + phản xạ nhanh hay chậm)
            HuntMonster threat = null;
            float urgent = float.MaxValue;
            foreach (HuntMonster m in sim.Monsters)
            {
                bool live = m.IsAlive && m.HasTelegraph && (m.Phase == MonsterPhase.Windup || m.Phase == MonsterPhase.Act);
                if (!live)
                {
                    _react.Remove(m.Id);
                    continue;
                }
                if (!_react.TryGetValue(m.Id, out float delay))
                {
                    delay = _rng.NextDouble() < 0.45 + 0.52 * _skill ? 0.08f + (float)_rng.NextDouble() * 0.5f * (1f - _skill) : -1f;
                    _react[m.Id] = delay;
                    _seenAt[m.Id] = sim.Time;
                }
                if (delay < 0f || sim.Time - _seenAt[m.Id] < delay) continue;
                if (m.Telegraph.Distance(h.X, h.Y) - c.HunterSize > 0.3f) continue;
                float left = m.Phase == MonsterPhase.Windup ? m.WindupLeft01 * m.Attack.Windup : 0f;
                if (left < urgent)
                {
                    urgent = left;
                    threat = m;
                }
            }

            // 2) đạn bay tới: bước sang ngang
            HuntProjectile shot = null;
            float shotT = float.MaxValue;
            foreach (HuntProjectile p in sim.Projectiles)
            {
                if (p.FromHunter || !p.Alive) continue;
                float rx = h.X - p.X, ry = h.Y - p.Y, v2 = p.VX * p.VX + p.VY * p.VY;
                if (v2 < 1e-4f) continue;
                float t = (rx * p.VX + ry * p.VY) / v2;
                if (t < 0f) continue;
                float cx = rx - p.VX * t, cy = ry - p.VY * t;
                if (cx * cx + cy * cy > (p.Radius + c.HunterSize + 0.2f) * (p.Radius + c.HunterSize + 0.2f)) continue;
                if (!_shotReact.TryGetValue(p.Id, out float rd))
                {
                    rd = _rng.NextDouble() < 0.35 + 0.6 * _skill ? 0.25f + 0.55f * _skill : -1f;
                    _shotReact[p.Id] = rd;
                }
                if (rd < 0f || t > rd) continue;
                if (t < shotT)
                {
                    shotT = t;
                    shot = p;
                }
            }

            HuntMonster near = Nearest(sim, out float edge);
            HuntMonster raider = sim.HasWard ? NearestRaider(sim) : null;
            HuntPickup berry = NearestPickup(sim);
            if (threat != null)
            {
                Escape(threat.Telegraph, h, sim, out mx, out my);
                float need = (c.HunterSize + 0.1f - threat.Telegraph.Distance(h.X, h.Y)) / c.MoveSpeed;
                if (need > urgent + 0.05f && sim.DefendReady && _rng.NextDouble() < _skill) sim.Defend();   // không kịp chạy: bật thủ
            }
            else if (shot != null)
            {
                float n = (float)Math.Sqrt(shot.VX * shot.VX + shot.VY * shot.VY);
                float px = -shot.VY / n, py = shot.VX / n;
                float side = (h.X - shot.X) * px + (h.Y - shot.Y) * py >= 0f ? 1f : -1f;
                mx = px * side;
                my = py * side;
            }
            else if (raider != null && _rng.NextDouble() < 0.3 + 0.7 * _skill)   // 3a) màn giữ tổ: chặn quái đang phá tổ
            {
                float re = Dist(h.X, h.Y, raider.X, raider.Y) - raider.Size - c.HunterSize;
                if (re > c.LungeRange * 0.8f) Toward(h, raider.X, raider.Y, out mx, out my);
            }
            else if (berry != null && (near == null || edge > 1.2f || _skill > 0.6f))   // 3b) màn hái quả: chạy tới hái khi không bị kẹp
                Toward(h, berry.X, berry.Y, out mx, out my);
            else if (near != null)   // 3) chỗ đứng để bé tự đánh
            {
                bool melee = near.Def.KeepDistance <= 0f && near.Def.Primary.Move != MonsterMove.Ranged;
                if (sim.BoltDef == null)   // Baby: tới gần cho bé tự lao tới cắn
                {
                    if (edge > c.LungeRange * 0.85f) Toward(h, near.X, near.Y, out mx, out my);
                }
                else if (melee && edge < 0.7f && (_kiteT > 0f || _rng.NextDouble() < 0.03 + 0.12 * _skill))   // có đạn hệ: lùi ra cho khỏi bị cắn
                {
                    if (_kiteT <= 0f) _kiteT = 0.35f + 0.3f * _skill;
                    Toward(h, near.X, near.Y, out mx, out my);
                    mx = -mx;
                    my = -my;
                }
                else if (edge > c.BoltRange - 0.5f) Toward(h, near.X, near.Y, out mx, out my);
            }
            if (mx != 0f || my != 0f) AwayFromEdge(h, sim.Arena, c, ref mx, ref my);

            // 4) chiêu: Tuyệt chiêu khi đông quái / có trùm; chiêu hệ khi có quái trong tầm; thủ khi máu thấp mà quái đang ở gần
            bool boss = false;
            foreach (HuntMonster m in sim.Monsters)
                if (m.IsAlive && m.Def.Boss) boss = true;
            if (sim.PounceReady && threat == null)   // Vồ: tay giỏi chờ quái hở (choáng / sau đòn / gục), tay yếu bấm bừa
            {
                HuntMonster open = null;
                foreach (HuntMonster m in sim.Monsters)
                    if (m.IsAlive && m.Entered && sim.IsOpen(m) && Dist(h.X, h.Y, m.X, m.Y) - m.Size < c.PounceRange) open = m;
                if (open != null ? _rng.NextDouble() < 0.05 + 0.4 * _skill : near != null && edge < c.PounceRange && _rng.NextDouble() < 0.02 * (1f - _skill))
                    sim.Pounce();
            }
            if (sim.UltimateReady && (sim.AliveCount >= 2 || boss) && _rng.NextDouble() < 0.1 + 0.4 * _skill) sim.Ultimate();
            else if (sim.SkillReady && near != null && edge < 5f && _rng.NextDouble() < 0.04 + 0.2 * _skill) sim.Skill();
            if (sim.DefendReady && near != null && edge < 2f && h.Hp01 < 0.5f && _rng.NextDouble() < 0.02 + 0.1 * _skill) sim.Defend();
            sim.SetMove(mx, my);
        }

        /// <summary>Hướng chạy ra khỏi vùng đỏ gần nhất: vòng → ra xa tâm; vệt / quạt → ngang ra 1 bên (bên đang đứng lệch).</summary>
        private void Escape(HuntZone z, Hunter h, HuntSimulation sim, out float mx, out float my)
        {
            if (z.Shape == ZoneShape.Circle)
            {
                float dx = h.X - z.X, dy = h.Y - z.Y, d = (float)Math.Sqrt(dx * dx + dy * dy);
                if (d < 0.05f)
                {
                    dx = -h.FaceY;
                    dy = h.FaceX;
                    d = 1f;
                }
                mx = dx / d;
                my = dy / d;
            }
            else
            {
                float nx = -z.DirY, ny = z.DirX;
                float s = (h.X - z.X) * nx + (h.Y - z.Y) * ny;
                if (Math.Abs(s) < 0.08f)
                {
                    if (_sideT <= 0f)
                    {
                        _side = _rng.NextDouble() < 0.5 ? 1 : -1;
                        _sideT = 0.6f;
                    }
                    s = _side;
                }
                mx = nx * Math.Sign(s);
                my = ny * Math.Sign(s);
            }
            // mép bãi chặn đường: đổi sang hướng vào trong
            float fx = h.X + mx * 0.8f, fy = h.Y + my * 0.8f;
            if (!sim.Arena.Inside(fx, fy, sim.Config.HunterSize + 0.3f))
            {
                if (z.Shape == ZoneShape.Circle)
                {
                    float tx = -my, ty = mx;   // chạy vòng theo mép
                    if (tx * -h.X + ty * -h.Y < 0f)
                    {
                        tx = -tx;
                        ty = -ty;
                    }
                    mx = tx;
                    my = ty;
                }
                else
                {
                    mx = -mx;
                    my = -my;
                }
            }
        }

        private static void Toward(Hunter h, float x, float y, out float mx, out float my)
        {
            float dx = x - h.X, dy = y - h.Y, d = (float)Math.Sqrt(dx * dx + dy * dy);
            mx = d > 1e-4f ? dx / d : 0f;
            my = d > 1e-4f ? dy / d : 0f;
        }

        /// <summary>Đang chạy ra sát mép bãi thì bẻ hướng vào trong.</summary>
        /// <summary>Đang chạy ra sát mép bãi thì bẻ hướng vào trong; đá / nấm chắn trước mặt thì đi vòng.</summary>
        private static void AwayFromEdge(Hunter h, HuntArena arena, HuntConfig c, ref float mx, ref float my)
        {
            float r = arena.EdgeAt(h.X, h.Y) - c.HunterSize;
            float d = (float)Math.Sqrt(h.X * h.X + h.Y * h.Y);
            if (d >= r - 0.8f && d > 1e-4f)
            {
                float ox = h.X / d, oy = h.Y / d;
                float outward = mx * ox + my * oy;
                if (outward > 0f)
                {
                    mx -= ox * outward * 1.2f;
                    my -= oy * outward * 1.2f;
                }
            }
            float l = (float)Math.Sqrt(mx * mx + my * my);
            if (l < 1e-4f) return;
            float ux = mx / l, uy = my / l;
            arena.Avoid(h.X, h.Y, c.HunterSize, ref ux, ref uy, 1f, 1f);
            mx = ux * l;
            my = uy * l;
        }

        private static float Dist(float ax, float ay, float bx, float by) => (float)Math.Sqrt((ax - bx) * (ax - bx) + (ay - by) * (ay - by));

        private static HuntMonster NearestRaider(HuntSimulation sim)
        {
            HuntMonster best = null;
            float bd = float.MaxValue;
            foreach (HuntMonster m in sim.Monsters)
            {
                if (!m.IsAlive || !m.Entered || !m.Raider) continue;
                float d = Dist(m.X, m.Y, sim.WardX, sim.WardY);
                if (d < bd)
                {
                    bd = d;
                    best = m;
                }
            }
            return best;
        }

        private static HuntPickup NearestPickup(HuntSimulation sim)
        {
            HuntPickup best = null;
            float bd = float.MaxValue;
            foreach (HuntPickup p in sim.Pickups)
            {
                if (!p.Alive) continue;
                float d = Dist(p.X, p.Y, sim.Hunter.X, sim.Hunter.Y);
                if (d < bd)
                {
                    bd = d;
                    best = p;
                }
            }
            return best;
        }

        private static HuntMonster Nearest(HuntSimulation sim, out float edge)
        {
            Hunter h = sim.Hunter;
            HuntMonster best = null;
            edge = float.MaxValue;
            foreach (HuntMonster m in sim.Monsters)
            {
                if (!m.IsAlive || !m.Entered) continue;
                float dx = m.X - h.X, dy = m.Y - h.Y;
                float e = (float)Math.Sqrt(dx * dx + dy * dy) - m.Size - sim.Config.HunterSize;
                if (e < edge)
                {
                    edge = e;
                    best = m;
                }
            }
            return best;
        }

        /// <summary>Đánh trọn 1 màn bằng bot (test / đo cân bằng): trả kết quả + %HP còn lại.</summary>
        public static HuntOutcome Play(HuntSimulation sim, HuntBot bot, out float hpLeft01)
        {
            float dt = sim.Config.TickSeconds;
            while (sim.Outcome == HuntOutcome.None)
            {
                bot.Act(sim, dt);
                sim.Step();
            }
            hpLeft01 = sim.Hunter.Hp01;
            return sim.Outcome;
        }
    }
}
