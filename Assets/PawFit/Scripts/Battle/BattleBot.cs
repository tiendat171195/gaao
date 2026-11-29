using System;
using PawFit.Core;

namespace PawFit.Battle
{
    /// <summary>3 mức Bot = 3 hình nộm ở sân tập (GDD G11).</summary>
    public enum BotLevel { Easy = 0, Normal = 1, Hard = 2 }

    /// <summary>Lối đánh của người chơi ảo (PvP giả lập): Cân bằng / Hăng (đánh dồn, ít đỡ) / Thủ (hay đỡ, canh phản đòn) / Kỹ thuật (hay ra chiêu riêng).</summary>
    public enum BotStyle { Balanced = 0, Aggressive = 1, Defensive = 2, Technical = 3 }

    /// <summary>Số liệu Bot theo mức (chỉ số mảng = BotLevel).</summary>
    public sealed class BotConfig
    {
        /// <summary>Thấy đối thủ vung đòn thì bao lâu mới phản ứng (giây).</summary>
        public float[] ReactionSeconds = { 0.45f, 0.3f, 0.16f };

        /// <summary>Xác suất chịu đỡ khi thấy đòn tới.</summary>
        public float[] GuardChance = { 0.15f, 0.4f, 0.7f };

        /// <summary>Nghỉ bao lâu giữa 2 đòn (khoảng ngẫu nhiên, giây). Không nhanh hơn hồi chiêu được.</summary>
        public float[] AttackGapMin = { 1f, 0.6f, 0.3f };
        public float[] AttackGapMax = { 2f, 1.2f, 0.7f };

        /// <summary>Hệ số vuốt của Bot (khoảng ngẫu nhiên).</summary>
        public float[] QualityMin = { 0.75f, 0.85f, 0.95f };
        public float[] QualityMax = { 0.95f, 1.1f, 1.25f };

        /// <summary>Xác suất Bot vuốt sai (bị hở 0,5 giây).</summary>
        public float[] WrongChance = { 0.1f, 0.05f, 0.02f };

        /// <summary>Trọng số chọn chiêu Nhanh / Mạnh / Riêng. Tuyệt chiêu không chọn theo trọng số mà theo Nộ (UltimateChance).</summary>
        public float[][] MoveWeights =
        {
            new[] { 0.75f, 0.25f, 0f },
            new[] { 0.55f, 0.3f, 0.15f },
            new[] { 0.45f, 0.3f, 0.17f },
        };

        /// <summary>Thanh Nộ đầy thì mỗi lần ra đòn có bấy nhiêu xác suất dùng Tuyệt chiêu (Dễ: không biết dùng).</summary>
        public float[] UltimateChance = { 0f, 0.4f, 0.8f };

        /// <summary>Có canh đỡ sát đòn để phản đòn không (mặc định chỉ mức Khó). Biết canh thì né cũng né sát đòn (né đẹp).</summary>
        public bool[] AimParry = { false, false, true };

        // ---- Phase 16: né, nhảy, bổ xuống, đòn có tên (mức Dễ = hình nộm sân tập: không né / nhảy) ----

        /// <summary>Khi chịu thủ (GuardChance): bấy nhiêu phần né sang bên / nhảy lên thay vì đỡ. Đòn không né / nhảy qua được thì đỡ.</summary>
        public float[] DodgeShare = { 0f, 0.25f, 0.35f };
        public float[] JumpShare = { 0f, 0.12f, 0.15f };

        /// <summary>Đã nhảy thì bổ xuống không (xác suất).</summary>
        public float[] DiveChance = { 0.3f, 0.7f, 0.95f };

        /// <summary>Mỗi lần ra đòn: bấy nhiêu xác suất nhảy vào rồi bổ xuống (phá thế đỡ) thay vì đánh thường.</summary>
        public float[] JumpInChance = { 0f, 0.06f, 0.12f };

        /// <summary>Thấy đối thủ nhảy lên: húc đón (đòn húc bắt được trên không) — xác suất.</summary>
        public float[] AntiAirChance = { 0f, 0.35f, 0.7f };

        /// <summary>Vừa né đẹp / vừa bổ xuống trúng: đánh tiếp ngay để ra Phản công / Sao băng — xác suất.</summary>
        public float[] PunishChance = { 0.1f, 0.5f, 0.9f };

        /// <summary>Mỗi lần húc: bấy nhiêu xác suất gồng đủ lực (Bổ núi, phá thế đỡ).</summary>
        public float[] CrushChance = { 0f, 0.1f, 0.25f };

        /// <summary>
        /// Cấu hình cho 1 người chơi ảo (PvP giả lập): tay nghề 0..1 nội suy giữa Dễ (0) / Thường (0.5) / Khó (1),
        /// rồi chỉnh theo lối đánh. Mọi ô theo mức đều cùng giá trị nên dùng với BotLevel nào cũng được.
        /// </summary>
        public static BotConfig Persona(float skill, BotStyle style)
        {
            var d = new BotConfig();
            float k = skill < 0f ? 0f : (skill > 1f ? 1f : skill);
            float P(float[] a) => k < 0.5f ? a[0] + (a[1] - a[0]) * (k * 2f) : a[1] + (a[2] - a[1]) * ((k - 0.5f) * 2f);
            float react = P(d.ReactionSeconds), guard = P(d.GuardChance), gapMin = P(d.AttackGapMin), gapMax = P(d.AttackGapMax);
            float qMin = P(d.QualityMin), qMax = P(d.QualityMax), wrong = P(d.WrongChance), ult = P(d.UltimateChance);
            float dodge = P(d.DodgeShare), jump = P(d.JumpShare), dive = P(d.DiveChance), jumpIn = P(d.JumpInChance);
            float antiAir = P(d.AntiAirChance), punish = P(d.PunishChance), crush = P(d.CrushChance);
            var w = new float[3];
            for (int i = 0; i < 3; i++) w[i] = P(new[] { d.MoveWeights[0][i], d.MoveWeights[1][i], d.MoveWeights[2][i] });
            bool aim = k > 0.6f;
            switch (style)
            {
                case BotStyle.Aggressive:   // đánh dồn, ít đỡ, hay đánh mạnh, hay nhảy vào bổ xuống, đầy Nộ là xả
                    gapMin *= 0.75f;
                    gapMax *= 0.75f;
                    guard *= 0.6f;
                    w[1] += 0.15f;
                    ult = Math.Min(1f, ult + 0.1f);
                    jumpIn += 0.06f * k;
                    crush += 0.15f * k;
                    break;
                case BotStyle.Defensive:    // đánh thưa, hay đỡ / né, sớm biết canh phản đòn, hay đánh trả
                    gapMin *= 1.3f;
                    gapMax *= 1.3f;
                    guard = Math.Min(0.9f, guard * 1.35f);
                    aim = k > 0.35f;
                    dodge += 0.1f * k;
                    antiAir += 0.1f * k;
                    punish += 0.1f;
                    break;
                case BotStyle.Technical:    // hay ra chiêu riêng / Tuyệt chiêu, vuốt đẹp hơn, né đẹp + nối đòn có tên
                    w[2] += 0.12f;
                    if (k > 0.3f) ult = Math.Min(1f, ult + 0.15f);
                    qMin += 0.05f;
                    qMax += 0.05f;
                    dodge += 0.05f * k;
                    jumpIn += 0.03f * k;
                    punish += 0.1f;
                    break;
            }
            float Cap(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
            float[] Same(float v) => new[] { v, v, v };
            if (dodge + jump > 0.9f) dodge = 0.9f - jump;
            return new BotConfig
            {
                ReactionSeconds = Same(react),
                GuardChance = Same(guard),
                AttackGapMin = Same(gapMin),
                AttackGapMax = Same(gapMax),
                QualityMin = Same(qMin),
                QualityMax = Same(qMax),
                WrongChance = Same(wrong),
                MoveWeights = new[] { w, w, w },
                UltimateChance = Same(ult),
                AimParry = new[] { aim, aim, aim },
                DodgeShare = Same(Cap(dodge)),
                JumpShare = Same(Cap(jump)),
                DiveChance = Same(Cap(dive)),
                JumpInChance = Same(Cap(jumpIn)),
                AntiAirChance = Same(Cap(antiAir)),
                PunishChance = Same(Cap(punish)),
                CrushChance = Same(Cap(crush)),
            };
        }
    }

    /// <summary>
    /// Bot đấu (C# thuần, có seed): dùng đúng cổng Submit như người chơi nên không ăn gian.
    /// Mức càng cao: phản ứng nhanh hơn, hay thủ hơn (đỡ / né / nhảy tùy đòn tới; mức Khó canh sát đòn để phản đòn / né đẹp),
    /// đánh dồn hơn, vuốt đẹp hơn, biết húc đón đối thủ đang nhảy, nhảy vào bổ xuống phá thế đỡ, nối Phản công / Sao băng,
    /// dùng đủ chiêu hệ đã mở + Tuyệt chiêu khi đầy Nộ (Phase 16).
    /// </summary>
    public sealed class BattleBot
    {
        private readonly int _side;
        private readonly int _lv;
        private readonly BotConfig _cfg;
        private readonly IRandom _rng;
        private float _attackIn;
        private float _defendIn = -1f, _antiAirIn = -1f;
        private SwipeKind _defense;
        private bool _sawWindup, _sawJump, _sawWindow, _punish, _diveArmed;

        public BattleBot(int side, BotLevel level, ulong seed, BotConfig cfg = null)
        {
            _side = side;
            _lv = (int)level;
            _cfg = cfg ?? new BotConfig();
            _rng = new SeededRandom(seed, 13UL + (ulong)side);
            _attackIn = Gap();
        }

        public BotLevel Level => (BotLevel)_lv;

        /// <summary>Gọi mỗi bước mô phỏng (trước Tick). Trả nét vuốt Bot muốn làm, hoặc null.</summary>
        public SwipeResult? Think(BattleSimulation sim)
        {
            if (sim.IsOver) return null;
            BattleConfig c = sim.Config;
            float dt = c.TickSeconds;
            Fighter me = sim.Fighters[_side], foe = sim.Fighters[1 - _side];

            // thấy đối thủ bắt đầu vung đòn: có thủ không, thủ kiểu gì (đỡ / né / nhảy), lúc nào (đang trên không thì lo bổ xuống)
            if (foe.WindingUp && !_sawWindup)
            {
                _sawWindup = true;
                if (!me.Airborne) PlanDefense(c, foe);
            }
            if (!foe.WindingUp) _sawWindup = false;

            // thấy đối thủ nhảy lên: húc đón (húc bắt được trên không, kéo xuống đất)
            if (foe.Airborne && !foe.WindingUp && !_sawJump)
            {
                _sawJump = true;
                if (Roll(_cfg.AntiAirChance)) _antiAirIn = _cfg.ReactionSeconds[_lv];
            }
            if (!foe.Airborne)
            {
                _sawJump = false;
                _antiAirIn = -1f;
            }

            // vừa né đẹp / vừa bổ xuống trúng: quyết 1 lần có đánh tiếp ngay không (Phản công / Sao băng)
            bool window = me.CounterLeft > 0f || me.MeteorLeft > 0f;
            if (window && !_sawWindow) _punish = Roll(_cfg.PunishChance);
            _sawWindow = window;

            if (_defendIn >= 0f)
            {
                _defendIn -= dt;
                if (_defendIn > 0f) return null;   // đang canh thủ thì không ra đòn
                _defendIn = -1f;
                return Defend(me);
            }

            if (me.Airborne)   // đang trên không: bổ xuống khi đòn của đối thủ đã qua (hoặc sắp chạm đất)
            {
                if (!_diveArmed || me.WindingUp || !me.CanAct || me.Cooldown > 0f) return null;
                if (foe.Attacking && me.AirLeft > c.DiveWindupSeconds + 2f * dt) return null;
                _diveArmed = false;
                return new SwipeResult { Kind = SwipeKind.Down, Quality = Quality() };
            }
            _diveArmed = false;

            _attackIn -= dt;
            if (!me.CanAct || me.Cooldown > 0f || me.LandLag > 0f) return null;

            if (window && _punish)   // đánh trả ngay: húc (Sao băng chỉ nối bằng cắn / húc)
            {
                _punish = false;
                _attackIn = Gap();
                return new SwipeResult { Kind = SwipeKind.Hold, Quality = Quality() };
            }

            if (_antiAirIn >= 0f)
            {
                _antiAirIn -= dt;
                if (_antiAirIn <= 0f)
                {
                    _antiAirIn = -1f;
                    SkillSpec heavy = me.Specs[(int)MoveKind.Heavy];
                    if (heavy != null && foe.AirLeft > heavy.Windup * 0.8f)
                    {
                        _attackIn = Gap();
                        return new SwipeResult { Kind = SwipeKind.Hold, Quality = Quality() };
                    }
                }
            }

            if (_attackIn > 0f) return null;
            _attackIn = Gap();
            if (Roll(_cfg.WrongChance)) return SwipeResult.Wrong("bot vuốt sai");
            if (me.JumpCooldown <= 0f && Roll(_cfg.JumpInChance))   // nhảy vào rồi bổ xuống (phá thế đỡ)
            {
                _diveArmed = true;
                return new SwipeResult { Kind = SwipeKind.Jump, Quality = 1f };
            }
            return Attack(sim, me);
        }

        /// <summary>Quyết cách thủ trước đòn đang tới: né (trừ Tuyệt chiêu / chiêu cuốn hút), nhảy (đòn không bắt được trên không), đỡ (trừ đòn phá thế đỡ).</summary>
        private void PlanDefense(BattleConfig c, Fighter foe)
        {
            _defendIn = -1f;
            if (!Roll(_cfg.GuardChance)) return;
            float left = foe.WindupLeft, react = _cfg.ReactionSeconds[_lv];
            bool aim = _cfg.AimParry[_lv];
            MoveKind m = foe.WindupMove;
            SkillSpec spec = foe.Active;
            bool dodgeable = m != MoveKind.Ultimate && (spec == null || !spec.Undodgeable);
            bool jumpable = !BattleSimulation.HitsAir(m, spec);
            bool breaks = (spec != null && spec.GuardBreak) || (m == MoveKind.Heavy && foe.WindupQuality >= c.CrushQuality - 1e-4f);
            float dodgeShare = At(_cfg.DodgeShare), jumpShare = At(_cfg.JumpShare);
            float dodge = dodgeable ? dodgeShare : 0f, jump = jumpable ? jumpShare : 0f;
            float guard = Math.Max(0f, 1f - dodgeShare - jumpShare);
            if (breaks) guard *= aim ? 0f : 0.3f;   // biết đòn phá thế đỡ thì không đỡ
            if (dodge + jump + guard <= 1e-6f) guard = 1f;
            double r = _rng.NextDouble() * (dodge + jump + guard);
            SwipeKind kind = r < dodge ? SwipeKind.Dodge : r < dodge + jump ? SwipeKind.Jump : SwipeKind.Down;
            float lead;   // thủ trước lúc đòn tới bao lâu
            switch (kind)
            {
                case SwipeKind.Dodge:
                    lead = aim ? c.PerfectDodgeSeconds * 0.5f : c.DodgeSeconds * 0.6f;
                    break;
                case SwipeKind.Jump:
                    lead = c.JumpSeconds * 0.6f;
                    break;
                default:   // biết canh thì đỡ sát đòn để phản đòn; còn lại đỡ ngay khi kịp phản ứng
                    lead = aim ? c.ParryWindowSeconds * 0.5f : left;
                    break;
            }
            float t = Math.Max(react, left - lead);
            if (t >= left) return;   // không kịp
            _defendIn = t;
            _defense = kind;
            _diveArmed = kind == SwipeKind.Jump && Roll(_cfg.DiveChance);
        }

        /// <summary>Tới lúc thủ: làm cách đã chọn; không được (đang chờ né / nhảy lại) thì đỡ.</summary>
        private SwipeResult? Defend(Fighter me)
        {
            if (!me.CanAct || me.Airborne) return null;
            if (_defense == SwipeKind.Dodge && me.DodgeCooldown <= 0f)
                return new SwipeResult { Kind = SwipeKind.Dodge, Quality = 1f, Direction = _rng.NextDouble() < 0.5 ? -1 : 1 };
            if (_defense == SwipeKind.Jump && me.JumpCooldown <= 0f && me.LandLag <= 0f)
                return new SwipeResult { Kind = SwipeKind.Jump, Quality = 1f };
            _diveArmed = false;
            if (me.GuardCooldown <= 0f && me.LandLag <= 0f) return new SwipeResult { Kind = SwipeKind.Down, Quality = 1f };
            return null;
        }

        /// <summary>Ra đòn: đầy Nộ có thể xả Tuyệt chiêu; còn lại chọn cắn (chạm) / húc (giữ) / chiêu hệ đã mở (vẽ hình) theo trọng số.</summary>
        private SwipeResult Attack(BattleSimulation sim, Fighter me)
        {
            BattleConfig c = sim.Config;
            float q = Quality();
            // đầy Nộ (trận thật) thì có xác suất xả Tuyệt chiêu; Huấn luyện không tích Nộ nên hình nộm không dùng
            // chiêu chưa mở (bé còn nhỏ, Phase 11) thì không dùng
            if (c.UltimateNeedsRage && me.Specs[(int)MoveKind.Ultimate] != null && me.Rage >= c.RageMax - 1e-3f && _cfg.UltimateChance != null &&
                _rng.NextDouble() < _cfg.UltimateChance[Math.Min(_lv, _cfg.UltimateChance.Length - 1)])
                return new SwipeResult { Kind = SwipeKind.Skill, Quality = q, Direction = 3 };
            float[] w = _cfg.MoveWeights[_lv];
            int specials = 0;
            for (int slot = 0; slot < 3; slot++)
                if (me.Specs[(int)SlotMove(slot)] != null) specials++;
            float wq = w.Length > 0 ? Math.Max(0f, w[0]) : 1f, wh = w.Length > 1 ? Math.Max(0f, w[1]) : 0f;
            float ws = specials > 0 && w.Length > 2 ? Math.Max(0f, w[2]) : 0f;
            double r = _rng.NextDouble() * Math.Max(1e-6f, wq + wh + ws);
            if (r < wq || wq + wh + ws <= 1e-6f) return new SwipeResult { Kind = SwipeKind.Tap, Quality = q };
            if (r < wq + wh)
            {
                if (Roll(_cfg.CrushChance)) q = Math.Max(q, c.CrushQuality + 0.02f);   // gồng đủ lực: Bổ núi
                return new SwipeResult { Kind = SwipeKind.Hold, Quality = q };
            }
            int pick = _rng.Next(specials);   // chiêu hệ đã mở (Child / Teen / Adult), mỗi chiêu 1 hình vẽ
            for (int slot = 0; slot < 3; slot++)
            {
                if (me.Specs[(int)SlotMove(slot)] == null) continue;
                if (pick-- == 0) return new SwipeResult { Kind = SwipeKind.Skill, Quality = q, Direction = slot };
            }
            return new SwipeResult { Kind = SwipeKind.Tap, Quality = q };
        }

        /// <summary>Ô chiêu vẽ hình 0 / 1 / 2 = chiêu hệ mở lúc Child / Teen / Adult.</summary>
        private static MoveKind SlotMove(int slot) => slot == 0 ? MoveKind.Special : slot == 1 ? MoveKind.Special2 : MoveKind.Special3;

        private bool Roll(float[] chance) => chance != null && chance.Length > 0 && _rng.NextDouble() < chance[Math.Min(_lv, chance.Length - 1)];

        private float At(float[] a) => a != null && a.Length > 0 ? a[Math.Min(_lv, a.Length - 1)] : 0f;

        private float Quality() => Lerp(_cfg.QualityMin[_lv], _cfg.QualityMax[_lv], (float)_rng.NextDouble());

        private float Gap() => Lerp(_cfg.AttackGapMin[_lv], _cfg.AttackGapMax[_lv], (float)_rng.NextDouble());

        private static float Lerp(float a, float b, float t) => a + (b - a) * t;

        /// <summary>Đấu Bot với Bot tới hết trận (để test cân bằng). Trả kết quả.</summary>
        public static BattleOutcome Simulate(BattleSimulation sim, BattleBot a, BattleBot b)
        {
            while (!sim.IsOver)
            {
                SwipeResult? sa = a.Think(sim);
                if (sa.HasValue) sim.Submit(a._side, sa.Value);
                SwipeResult? sb = b.Think(sim);
                if (sb.HasValue) sim.Submit(b._side, sb.Value);
                sim.Tick();
            }
            return sim.Outcome;
        }
    }
}
