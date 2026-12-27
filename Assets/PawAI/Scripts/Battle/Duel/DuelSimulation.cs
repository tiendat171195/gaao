using System;
using System.Collections.Generic;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Battle
{
    /// <summary>
    /// Mô phỏng 1 trận đấu 1vs1 (C# thuần, máy chủ biên dịch chung). Dùng đúng bộ đòn của Săn quái (Dat: "đòn đánh, thủ, skill khi pve
    /// sẽ dùng cho pvp luôn, góc nhìn thể hiện khác thôi"), nhịp riêng nhanh hơn (G69):
    ///  * bé tự chạy tới + cào theo chuỗi (<see cref="HuntSpecies.Melee"/>: hiệu ứng + cách áp sát theo hệ), người chơi không điều khiển bước chân;
    ///  * Vồ (đòn mạnh của loài), chiêu hệ (cấp 1 từ Child, cấp 2 từ Adult), khiên hệ (Teen), Tuyệt chiêu (Adult, cần đầy Nộ)
    ///    — đúng <see cref="HuntSkills"/>, mở theo giai đoạn y PvE;
    ///  * chiêu đánh xa / rơi xuống có vùng báo trước: đối thủ vuốt lướt né được, vuốt đúng lúc thì đòn kế là phản đòn.
    /// Bước cố định + seed: cùng chuỗi lệnh (<see cref="DuelCommand"/>) thì cùng kết quả tới từng bit => chạy lockstep qua máy chủ.
    /// Ai điều khiển bên nào (người trên máy, bot, người ở máy khác) là việc của <see cref="IDuelController"/>, không phải của trận.
    /// </summary>
    public sealed partial class DuelSimulation
    {
        private readonly DuelConfig _cfg;
        private readonly HuntConfig _h;
        private readonly IRandom _rng;
        private readonly DuelFighter[] _f = new DuelFighter[2];
        private readonly List<DuelShot> _shots = new List<DuelShot>();
        private readonly List<DuelStrike> _strikes = new List<DuelStrike>();
        private readonly List<DuelEvent> _events = new List<DuelEvent>();
        private readonly List<DuelEvent> _carry = new List<DuelEvent>();
        private readonly bool[] _dashHit = new bool[2];
        private bool _stepping;
        private int _nextId = 1;
        private readonly IRandom _hz;

        public DuelSimulation(HunterStats a, HunterStats b, BattleKit kitA, BattleKit kitB, ulong seed, DuelConfig cfg = null) : this(seed, cfg)
        {
            _f[0] = Create(0, a, kitA);
            _f[1] = Create(1, b, kitB);
            Begin();
        }

        /// <summary>Leo tháp: bé (bên 0) đấu 1 con quái (bên 1) — quái tự ra đòn theo bộ đòn MonsterBook (vùng đỏ báo trước), không cần bên điều khiển.</summary>
        public DuelSimulation(HunterStats a, BattleKit kitA, DuelMonsterSpec foe, ulong seed, DuelConfig cfg = null) : this(seed, cfg)
        {
            _f[0] = Create(0, a, kitA);
            _f[1] = CreateMonster(1, foe);
            Begin();
        }

        private DuelSimulation(ulong seed, DuelConfig cfg)
        {
            _cfg = cfg ?? new DuelConfig();
            _h = _cfg.Hunt;
            Seed = seed;
            _rng = new SeededRandom(seed, 31UL);
            _hz = new SeededRandom(seed, 47UL);
            Arena = HuntArena.For(_cfg.ArenaRegion, _cfg.ArenaRadius);
        }

        private void Begin()
        {
            float half = _cfg.StartGap * 0.5f * 0.70710678f;   // đứng chéo nhau (camera 45°: bé mình góc trái dưới, đối thủ góc phải trên)
            Place(_f[0], -half, -half);
            Place(_f[1], half, half);
            float long01 = _cfg.StageHp[Math.Max(0, Math.Min(_cfg.StageHp.Length - 1, Math.Max(_f[0].Kit.Stage, _f[1].Kit.Stage)))];
            if (_f[0].Extras.Length + _f[1].Extras.Length > 0) long01 *= _cfg.LoadoutHp;
            foreach (DuelFighter f in _f) f.Body.Hp = f.Body.MaxHp *= long01;
            for (int side = 0; side < 2; side++)
            {
                DuelFighter me = _f[side], them = _f[1 - side];
                float ratio = (float)Math.Pow(them.Body.Spd / me.Body.Spd, 0.3);
                me.Cadence = HuntMath.Clamp(ratio, _cfg.CadenceMin, _cfg.CadenceMax);
                me.Speed = HuntMath.Clamp((float)Math.Pow(me.Body.Spd / them.Body.Spd, 0.12), 0.9f, 1.1f);
            }
            SyncMonsters();
            InitHazards();
        }

        public DuelConfig Config => _cfg;
        public ulong Seed { get; }
        public HuntArena Arena { get; }
        public IReadOnlyList<DuelFighter> Fighters => _f;
        public IReadOnlyList<DuelShot> Shots => _shots;
        public IReadOnlyList<DuelStrike> Strikes => _strikes;

        /// <summary>Việc xảy ra ở bước vừa chạy (xóa đầu mỗi bước).</summary>
        public IReadOnlyList<DuelEvent> Events => _events;

        /// <summary>Số bước đã chạy, thời gian trận (giây), còn bao giây.</summary>
        public int Ticks { get; private set; }
        public float Time { get; private set; }
        public float TimeLeft => Math.Max(0f, _cfg.DurationSeconds - Time);

        public BattleOutcome Outcome { get; private set; } = BattleOutcome.Ongoing;
        public bool IsOver => Outcome != BattleOutcome.Ongoing;

        /// <summary>Vì sao hết trận: ko / time / left (null khi chưa hết).</summary>
        public string Reason { get; private set; }

        public DuelFighter Opponent(int side) => _f[1 - Side(side)];

        // ------------------------------------------------------------------ trạng thái nút (View + bot đọc)

        public bool RageFull(int side) => _f[Side(side)].Body.Rage >= _h.RageMax - 1e-3f;
        public bool SkillReady(int side) => _f[Side(side)].SkillDef != null && _f[Side(side)].Body.SkillCd <= 0f && Free(_f[Side(side)]);
        public bool DefendReady(int side)
        {
            DuelFighter f = _f[Side(side)];
            return f.DefenseDef != null && f.Body.DefendCd <= 0f && f.Body.BuffLeft <= 0f && f.Alive && !f.Stunned && f.RoarLeft <= 0f && !IsOver;
        }
        public bool UltimateReady(int side) => _f[Side(side)].UltimateDef != null && RageFull(side) && Free(_f[Side(side)]);
        public bool PounceReady(int side)
        {
            DuelFighter f = _f[Side(side)], o = _f[1 - Side(side)];
            return f.HasPounce && f.Body.PounceCd <= 0f && Free(f) && f.Body.Action != HunterAction.Pounce && o.Alive && !o.Body.Invisible &&
                   Edge(f, o) <= _h.PounceRange + f.PounceDef.ExtraRange;
        }

        /// <summary>Hình `a` vẽ bây giờ thì mấy giây nữa ra được (0 = ngay; vô cùng = chưa mở / chưa đầy Nộ / mất dấu đối thủ).</summary>
        public float ReadyIn(int side, DuelAction a)
        {
            DuelFighter f = _f[Side(side)], o = _f[1 - Side(side)];
            Hunter h = f.Body;
            if (!f.Alive || IsOver) return float.MaxValue;
            float busy = Math.Max(f.StunLeft, Math.Max(f.CastLeft, h.Action == HunterAction.Roll ? h.RollLeft : 0f));
            switch (a)
            {
                case DuelAction.Pounce: return !f.HasPounce || o.Body.Invisible ? float.MaxValue : Math.Max(busy, h.PounceCd);
                case DuelAction.Skill: return f.SkillDef == null ? float.MaxValue : Math.Max(busy, h.SkillCd);
                case DuelAction.Defend: return f.DefenseDef == null ? float.MaxValue : Math.Max(f.StunLeft, Math.Max(h.DefendCd, h.BuffLeft));
                case DuelAction.Ultimate: return f.UltimateDef == null || !RageFull(f.Side) ? float.MaxValue : busy;
                case DuelAction.Dodge: return RollReady(f.Side) ? 0f : float.MaxValue;
                default:
                {
                    DuelMove m = Extra(f.Side, a);
                    return m == null ? float.MaxValue : Math.Max(busy, Math.Max(m.Cd, m.Info.Id == SkillId.Leaf ? h.BuffLeft : 0f));
                }
            }
        }

        public float SkillCooldown01(int side) => Cd01(_f[Side(side)].Body.SkillCd, _f[Side(side)].SkillDef?.Cooldown ?? 0f);
        public float DefendCooldown01(int side) => Cd01(_f[Side(side)].Body.DefendCd, _f[Side(side)].DefenseDef?.Cooldown ?? 0f);
        public float PounceCooldown01(int side) => Cd01(_f[Side(side)].Body.PounceCd, _f[Side(side)].PounceDef.Cooldown);
        public float Rage01(int side) => _f[Side(side)].Body.Rage / _h.RageMax;

        /// <summary>Khoảng cách mép tới mép giữa 2 bé.</summary>
        public float Gap => Edge(_f[0], _f[1]);

        // ------------------------------------------------------------------ lệnh

        /// <summary>
        /// Áp lệnh của bên `side` (G69: chỉ còn vuốt = lướt né theo hướng X / Y, và 4 hình vẽ = Vồ / chiêu hệ / khiên / Tuyệt chiêu kèm hạng nét vẽ).
        /// Trả false nếu thao tác không làm được (chưa mở = báo Locked, đang hồi, đang bận, chưa đầy Nộ).
        /// </summary>
        public bool Apply(int side, DuelCommand cmd)
        {
            if (IsOver || side < 0 || side > 1) return false;
            DuelFighter f = _f[side];
            if (f.IsMonster) return true;   // quái tự ra đòn
            if (cmd.Action == DuelAction.None) return true;
            if (cmd.Action == DuelAction.Dodge) return Roll(f, cmd.X, cmd.Y);
            float chain = ChainPower(f, cmd.Action);
            bool done;
            switch (cmd.Action)
            {
                case DuelAction.Pounce: done = Pounce(f, cmd.RuneGrade, chain); break;
                case DuelAction.Skill: done = Skill(f, cmd.RuneGrade, chain); break;
                case DuelAction.Defend: done = Defend(f, cmd.RuneGrade, chain); break;
                case DuelAction.Ultimate: done = Ultimate(f, cmd.RuneGrade, chain); break;
                default: done = ExtraMove(f, cmd.Action, cmd.RuneGrade, chain); break;
            }
            if (done && !DuelMoves.IsExtra(cmd.Action)) f.LastMove = DuelMoves.SkillOf(cmd.Action);
            if (done) Link(f, cmd.Action, cmd.RuneGrade);
            return done;
        }

        /// <summary>Bỏ cuộc / mất kết nối: bên `side` thua ngay.</summary>
        public void Forfeit(int side)
        {
            if (IsOver || side < 0 || side > 1) return;
            Finish(side == 0 ? BattleOutcome.Win1 : BattleOutcome.Win0, "left");
        }

        private bool Skill(DuelFighter f, int rune, float chain)
        {
            if (f.SkillDef == null) return Locked(f, 0);
            if (!SkillReady(f.Side)) return false;
            f.Body.SkillCd = f.SkillDef.Cooldown * BossCooldown(f);
            Cast(f, HandPlay.Scaled(f.SkillDef, Rune(f, rune) * chain), HuntEventKind.Skill);
            return true;
        }

        private bool Ultimate(DuelFighter f, int rune, float chain)
        {
            if (f.UltimateDef == null) return Locked(f, 2);
            if (!UltimateReady(f.Side)) return false;
            f.Body.Rage = 0f;
            Cast(f, HandPlay.Scaled(f.UltimateDef, Rune(f, rune) * chain), HuntEventKind.Ultimate);
            return true;
        }

        /// <summary>G60 vẽ ấn: nét đẹp đòn mạnh hơn, nét tạm yếu hơn (-1 = không vẽ: giữ nguyên).</summary>
        private float Rune(DuelFighter f, int rune)
        {
            if (rune < 0) return 1f;
            Emit(HuntEventKind.Rune, f.Side, -1, 0f, false, f.X, f.Y, rune);
            return HandPlay.RunePower(rune, _h);
        }

        // ------------------------------------------------------------------ G60: lướt né, né chuẩn

        public int RollsLeft(int side) => HandPlay.RollsLeft(_f[Side(side)].Body, _h);
        public float RollRecharge01(int side) => HandPlay.Recharge01(_f[Side(side)].Body, _h);
        public bool RollReady(int side) => !_f[Side(side)].Stunned && !_f[Side(side)].IsMonster && HandPlay.CanRoll(_f[Side(side)].Body, _h) && !IsOver;

        private bool Roll(DuelFighter f, float x, float y)
        {
            if (!RollReady(f.Side) || f.RoarLeft > 0f || f.BurstLeft > 0f) return false;
            float fx = f.X, fy = f.Y;
            if (!HandPlay.StartRoll(f.Body, x, y, _h)) return false;
            f.FootLeft = 0f;
            f.RollAgo = 0f;
            f.RollFromX = fx;
            f.RollFromY = fy;
            if (f.PendingWarn != null)   // lướt giữa lúc gồng: chiêu vẫn ra, nhưng ngắm lại từ chỗ mới
            {
                f.PendingWarn.Cancelled = f.PendingWarn.Done = true;
                f.PendingWarn = null;
            }
            Emit(HuntEventKind.Roll, f.Side, -1, 0f, false, fx, fy, RollsLeft(f.Side));
            return true;
        }

        /// <summary>Quái có thế đứng (trùm, đầu đàn): đã bị đánh dồn bao nhiêu 0..1 (đầy = phá thế). −1 = bên này không có thế đứng.</summary>
        public float Poise01(int side)
        {
            HuntMonster m = _f[Side(side)].Monster;
            return m == null || !m.HasPoise ? -1f : Math.Min(1f, m.Poise / (_h.PoiseMax * _cfg.MonsterPoise));
        }

        /// <summary>Quái đang bị phá thế: còn khựng bao nhiêu phần 1..0.</summary>
        public float Dazed01(int side)
        {
            HuntMonster m = _f[Side(side)].Monster;
            return m == null || m.StaggerLeft <= 0f ? 0f : Math.Min(1f, m.StaggerLeft / _cfg.MonsterStagger);
        }

        /// <summary>Đòn tới lúc `o` đang lướt: vừa lướt = né chuẩn (đối thủ hở, quái chậm lại), lướt lâu rồi = né thường.</summary>
        private void RollEvade(DuelFighter o, DuelFighter from)
        {
            Hunter h = o.Body;
            if (HandPlay.JustRolled(h, _h))
            {
                h.RollPerfect = true;
                o.Perfects++;
                o.Dodges++;
                from.ExposedLeft = Math.Max(from.ExposedLeft, _h.ExposeSeconds);
                if (from.IsMonster) from.SlowLeft = Math.Max(from.SlowLeft, _h.WitchSeconds);
                HandPlay.ArmCounter(h, _h, _h.PerfectCounter);
                h.PounceCd = 0f;   // né chuẩn xong là vẽ Vồ trả đòn được ngay
                AddRage(o, _h.RageOnPerfect);
                Emit(HuntEventKind.PerfectDodge, o.Side, from.Side, 0f, false, h.X, h.Y, -1);
                return;
            }
            if (!h.RollPerfect) Dodged(o, from);
        }

        private bool Defend(DuelFighter f, int rune, float chain)
        {
            if (f.DefenseDef == null) return Locked(f, 1);
            if (!DefendReady(f.Side)) return false;
            Hunter h = f.Body;
            HuntDefenseDef d = f.DefenseDef;
            h.Buff = d;
            h.BuffLeft = d.Seconds * Rune(f, rune) * chain;   // vẽ đẹp / nối liên chiêu: khiên lâu hơn
            h.DefendCd = d.Cooldown * BossCooldown(f);
            h.Shield = d.ShieldFrac * h.MaxHp;
            h.AuraT = 0f;
            f.UsedGuard = true;
            if (d.HealFrac > 0f) Heal(f, d.HealFrac * h.MaxHp);
            if (d.Invisible) h.NextCrit = true;   // ẩn mình: đối thủ mất dấu, đòn kế chí mạng
            Emit(HuntEventKind.Defend, f.Side, -1, 0f, false, h.X, h.Y, (int)f.Kit.Element);
            return true;
        }

        private bool Pounce(DuelFighter f, int rune, float chain)
        {
            if (!f.HasPounce) return Locked(f, 3);
            if (!PounceReady(f.Side)) return false;
            DuelFighter o = _f[1 - f.Side];
            Hunter h = f.Body;
            float dx = o.X - h.X, dy = o.Y - h.Y, d = (float)Math.Sqrt(dx * dx + dy * dy);
            float ux = d > 1e-4f ? dx / d : h.FaceX, uy = d > 1e-4f ? dy / d : h.FaceY;
            float stop = Math.Max(0f, d - Pair(f, o) * 1.8f);
            h.PounceCd = f.PounceDef.Cooldown;
            f.PouncePower = Rune(f, rune) * chain;
            f.FootLeft = 0f;
            h.PounceTarget = o.Side;
            h.PounceFromX = h.X;
            h.PounceFromY = h.Y;
            h.PounceToX = h.X + ux * stop;
            h.PounceToY = h.Y + uy * stop;
            Arena.Clamp(ref h.PounceToX, ref h.PounceToY, _h.HunterSize);
            h.PounceDur = HuntMath.Clamp(stop / _h.PounceSpeed, _cfg.PounceMinTime, _cfg.PounceMaxTime);
            h.PounceT = 0f;
            h.PounceLanded = false;
            h.BiteT = -1f;
            h.LungeLeft = 0f;
            HuntMath.Face(h, dx, dy);
            SetAction(h, HunterAction.Pounce);
            Emit(HuntEventKind.Pounce, f.Side, o.Side, 0f, false, h.X, h.Y, (int)f.PounceDef.Look);
            return true;
        }

        private bool Locked(DuelFighter f, int which)
        {
            Emit(HuntEventKind.Locked, f.Side, -1, 0f, false, f.X, f.Y, which);
            return false;
        }

        // ------------------------------------------------------------------ mỗi bước

        public void Step()
        {
            if (IsOver) return;
            _events.Clear();
            _events.AddRange(_carry);
            _carry.Clear();
            _stepping = true;
            try
            {
                Tick();
            }
            finally
            {
                _stepping = false;
            }
        }

        private void Tick()
        {
            float dt = _cfg.TickSeconds;
            Ticks++;
            Time += dt;
            int first = Ticks & 1;   // đổi lượt mỗi bước: không bên nào luôn được đi trước
            UpdateFighter(_f[first], _f[1 - first], dt);
            UpdateFighter(_f[1 - first], _f[first], dt);
            UpdateMinions(dt);
            UpdateHazards(dt);
            UpdateStrikes(dt);
            UpdateTraps(dt);
            UpdateShots(dt);
            Separate();
            if (_pillars.Count > 0) foreach (DuelFighter f in _f) PushOutOfPillars(f);   // tách nhau xong đừng lấn vào cột
            SyncMonsters();
            _strikes.RemoveAll(s => s.Done);
            _shots.RemoveAll(p => !p.Alive);
            CheckEnd();
        }

        private void CheckEnd()
        {
            if (IsOver) return;
            bool dead0 = !_f[0].Alive, dead1 = !_f[1].Alive;
            if (dead0 || dead1)
            {
                Finish(dead0 && dead1 ? BattleOutcome.Draw : dead0 ? BattleOutcome.Win1 : BattleOutcome.Win0, "ko");
                return;
            }
            if (Time < _cfg.DurationSeconds - 1e-4f) return;
            if (_cfg.TimeoutLoser >= 0)
            {
                Finish(_cfg.TimeoutLoser == 0 ? BattleOutcome.Win1 : BattleOutcome.Win0, "time");
                return;
            }
            float a = _f[0].Hp01, b = _f[1].Hp01;
            Finish(Math.Abs(a - b) < 1e-4f ? BattleOutcome.Draw : a > b ? BattleOutcome.Win0 : BattleOutcome.Win1, "time");
        }

        private void Finish(BattleOutcome outcome, string reason)
        {
            Outcome = outcome;
            Reason = reason;
            ClearMinions();
            Separate(true);   // gục giữa lúc đối thủ đang lướt / vồ ngang qua: đừng nằm chồng lên nhau ở cảnh kết
            int winner = outcome == BattleOutcome.Win0 ? 0 : outcome == BattleOutcome.Win1 ? 1 : -1;
            Emit(outcome == BattleOutcome.Draw ? HuntEventKind.Lost : HuntEventKind.Won, winner, -1, 0f, false, 0f, 0f, (int)outcome);
        }

        private void UpdateFighter(DuelFighter f, DuelFighter o, float dt)
        {
            Hunter h = f.Body;
            if (h.Action == HunterAction.Dead) return;
            h.ActionT += dt;
            h.AttackCd -= dt;
            h.SkillCd -= dt;
            h.DefendCd -= dt;
            h.HurtLeft -= dt;
            h.InvulnLeft -= dt;
            h.PounceCd -= dt;
            f.RollAgo += dt;
            if (h.CounterLeft > 0f) h.CounterLeft -= dt;
            if (h.ComboLeft > 0f && (h.ComboLeft -= dt) <= 0f) h.Combo = 0;
            if (h.ArmorLeft > 0f && (h.ArmorLeft -= dt) <= 0f) h.ArmorFactor = 1f;
            if (f.SlowLeft > 0f) f.SlowLeft -= dt;
            if (f.ExposedLeft > 0f) f.ExposedLeft -= dt;
            HandPlay.Recharge(h, dt, _h);
            TickMoves(f, o, dt);
            UpdateDot(f, dt);
            if (!f.Alive) return;
            TickCorner(f, o, dt);
            if (h.BuffLeft > 0f)
            {
                h.BuffLeft -= dt;
                if (h.Buff != null && h.Buff.AuraRadius > 0f && (h.AuraT -= dt) <= 0f)   // vòng lửa: đốt đối thủ đứng gần
                {
                    h.AuraT = h.Buff.AuraEvery;
                    if (o.Alive && HuntMath.Dist(o.X, o.Y, h.X, h.Y) <= h.Buff.AuraRadius + o.Size)
                    {
                        var aura = new HuntSkillDef { Look = HuntLook.Fireball, Power = h.Buff.AuraPower, BurnSeconds = h.Buff.AuraBurn, BurnPower = 0.15f, Element = BattleElement.Fire };
                        Strike(f, o, aura, aura.Power, 0f, false, 0.4f, DuelHit.Zone);
                    }
                }
                if (h.BuffLeft <= 0f)
                {
                    h.Buff = null;
                    h.Shield = 0f;
                }
            }
            if (f.PullLeft > 0f)   // bị hố đen hút về tâm
            {
                f.PullLeft -= dt;
                float px = f.PullX - h.X, py = f.PullY - h.Y, pd = (float)Math.Sqrt(px * px + py * py);
                if (pd > 0.05f)
                {
                    float step = Math.Min(pd, f.PullSpeed * dt);
                    h.X += px / pd * step;
                    h.Y += py / pd * step;
                    Arena.Clamp(ref h.X, ref h.Y, _h.HunterSize);
                }
            }
            if (f.IsMonster)   // quái: bộ đòn MonsterBook (DuelSimulation.Monster.cs)
            {
                UpdateMonster(f, o, dt);
                return;
            }
            if (UpdateBoss(f, dt)) return;   // boss bé nhiễm bóng đang gầm sang giai đoạn mới
            if (f.StunLeft > 0f)   // choáng: không làm gì được
            {
                f.StunLeft -= dt;
                h.BiteT = -1f;
                h.LungeLeft = 0f;
                if (h.Action == HunterAction.Dash || h.Action == HunterAction.Pounce || h.Action == HunterAction.Roll) SetAction(h, HunterAction.Hurt);
                h.RollLeft = 0f;
                return;
            }
            if (UpdateBurst(f, o, dt)) return;   // trùm / tinh anh bị dồn góc: gồng phá vây
            if (h.Action == HunterAction.Roll)   // G60 lướt né
            {
                float rx = h.X, ry = h.Y;
                HandPlay.StepRoll(h, dt, _h);
                if (_cfg.Hazard == DuelHazard.Ice) Skid(f, (h.X - rx) / dt, (h.Y - ry) / dt);
                Arena.Clamp(ref h.X, ref h.Y, _h.HunterSize);
                PushOutOfPillars(f);
                return;
            }
            if (h.Action == HunterAction.Pounce)
            {
                UpdatePounce(f, o, dt);
                return;
            }
            if (h.Action == HunterAction.Dash)   // lướt chém: không bị trúng đòn, chém đối thủ 1 lần trên đường
            {
                HuntSkillDef ds = h.DashSkill;
                float step = Math.Min(h.DashLeft, ds.Speed * dt);
                h.X += h.DashDirX * step;
                h.Y += h.DashDirY * step;
                h.DashLeft -= step;
                Arena.Clamp(ref h.X, ref h.Y, _h.HunterSize);
                if (!_dashHit[f.Side] && o.Alive && HuntMath.Dist(o.X, o.Y, h.X, h.Y) <= Pair(f, o) * 2f + ds.Width * 0.5f)
                {
                    _dashHit[f.Side] = true;
                    float dealt = Strike(f, o, ds, ds.Power, ds.CritBonus, true, 1f, DuelHit.Zone);
                    if (ds.LifeSteal > 0f && dealt > 0f) Heal(f, dealt * ds.LifeSteal);
                }
                if (h.DashLeft <= 1e-3f) SetAction(h, HunterAction.Idle);
                return;
            }

            Fight(f, o, dt);   // còn lại bé tự đánh (DuelSimulation.Auto.cs)
        }

        private float DashRange(DuelFighter f) => f.Melee.DashRange > 0f ? f.Melee.DashRange : _h.LungeRange;
        private float DashSpeed(DuelFighter f) => f.Melee.DashSpeed > 0f ? f.Melee.DashSpeed : _h.LungeSpeed;

        private void UpdateDot(DuelFighter f, float dt)
        {
            if (f.DotLeft <= 0f) return;
            f.DotLeft -= dt;
            f.DotT -= dt;
            if (f.DotT > 0f) return;
            f.DotT = _cfg.DotEvery;
            float dmg = f.DotDps * _cfg.DotEvery;
            f.Body.Hp -= dmg;
            _f[1 - f.Side].Dealt += dmg;
            Emit(HuntEventKind.Burn, f.Side, -1, dmg, false, f.X, f.Y, (int)f.Dot);
            if (f.Body.Hp <= 0f) Die(f);
        }

        /// <summary>1 nhát đòn thường trúng: sức chia theo số nhát + hiệu ứng hệ (đốt / chậm / tóe / xuyên giáp / choáng / hút máu).</summary>
        /// <remarks>`beat` = sức theo nhịp trong chuỗi cào; `finisher` = nhát kết: hất lùi chút.</remarks>
        private bool _finisher, _barrage;   // nhát đang tính là nhát kết của chuỗi 3 / là 1 nhát giữa loạt đòn

        private void MeleeHit(DuelFighter f, DuelFighter o, float beat, bool finisher)
        {
            HuntMeleeDef md = f.Melee;
            var bite = new HuntSkillDef
            {
                Look = md.Look, Element = md.Element, Power = _h.BitePower * md.PowerMul, BurnSeconds = finisher ? md.BurnSeconds : 0f, BurnPower = md.BurnPower * _cfg.FinisherEffect,
                SlowSeconds = finisher ? md.SlowSeconds : 0f, ArmorPierce = md.ArmorPierce,
            };
            float share = 1f / Math.Max(1, md.Hits);
            _finisher = finisher;
            float dealt = Strike(f, o, bite, bite.Power * share * beat, md.CritBonus, true, share, DuelHit.Melee);
            _finisher = false;
            if (dealt <= 0f) return;
            if (md.LifeSteal > 0f) Heal(f, dealt * md.LifeSteal);
            if (!finisher || !o.Alive) return;   // hiệu ứng hệ (cháy / chậm / độc / choáng) chỉ ở nhát kết, nhưng dễ dính hơn
            if (!o.IsMonster) Push(o, o.X - f.X, o.Y - f.Y, _cfg.FinisherPush);
            if (md.DotChance > 0f && _rng.NextDouble() < md.DotChance * _cfg.FinisherEffect)
                ApplyDot(o, md.Dot, HuntMath.Damage(_h.BitePower * md.PowerMul, f.Body.Atk, o.Body.Def) * md.DotPerSecond, md.DotSeconds);
            if (md.StunChance > 0f && _rng.NextDouble() < md.StunChance * _cfg.FinisherEffect) Stun(o, md.StunSeconds);
        }

        private void UpdatePounce(DuelFighter f, DuelFighter o, float dt)
        {
            Hunter h = f.Body;
            h.PounceT += dt;
            if (!h.PounceLanded)
            {
                float k = Math.Min(1f, h.PounceT / Math.Max(0.01f, h.PounceDur));
                h.X = h.PounceFromX + (h.PounceToX - h.PounceFromX) * k;
                h.Y = h.PounceFromY + (h.PounceToY - h.PounceFromY) * k;
                if (k < 1f) return;
                h.PounceLanded = true;
                h.PounceT = 0f;
                PounceLand(f, o);
                return;
            }
            if (h.PounceT >= _h.PounceRecover) SetAction(h, HunterAction.Idle);
        }

        private void PounceLand(DuelFighter f, DuelFighter o)
        {
            Hunter h = f.Body;
            HuntPounceDef d = f.PounceDef;
            var s = new HuntSkillDef { Look = d.Look, Power = d.Power * f.PouncePower, CritBonus = d.CritBonus };
            bool hit;
            if (d.Radius > 0f)
            {
                float cx = h.X + h.FaceX * 0.4f, cy = h.Y + h.FaceY * 0.4f;
                Emit(HuntEventKind.Strike, f.Side, -1, d.Radius, false, cx, cy, (int)d.Look);
                hit = o.Alive && HuntMath.Dist(o.X, o.Y, cx, cy) <= d.Radius + o.Size;
                HitMinionsNear(f, cx, cy, d.Radius);
            }
            else
            {
                hit = o.Alive && Edge(f, o) <= _h.BiteReach + 0.5f;
                HitMinionsNear(f, h.X, h.Y, _h.BiteReach + 0.6f);
            }
            if (!hit)
            {
                if (o.Alive && HandPlay.JustRolled(o.Body, _h) && HuntMath.Dist(o.RollFromX, o.RollFromY, h.X, h.Y) <= Pair(f, o) * 2f + _h.BiteReach + 0.5f) RollEvade(o, f);
                return;
            }
            bool open = IsOpen(o);
            float dealt = Strike(f, o, s, s.Power * (open ? _cfg.OpenBonus : 1f), s.CritBonus, true, 1f, DuelHit.Pounce, open);
            if (dealt <= 0f || !o.Alive) return;
            if (d.Knockback > 0f) Push(o, o.X - h.X, o.Y - h.Y, d.Knockback);
            if (d.StunChance > 0f && _rng.NextDouble() < d.StunChance) Stun(o, d.StunSeconds);
            if (d.DotChance > 0f && _rng.NextDouble() < d.DotChance)
                ApplyDot(o, d.Dot, HuntMath.Damage(d.Power, h.Atk, o.Body.Def) * d.DotPerSecond, d.DotSeconds);
        }

        /// <summary>Đối thủ đang "hở": choáng, hoặc đang đứng tung chiêu. Quái: choáng / bị phá thế / vừa lao húc, nhảy đè xong.</summary>
        public bool IsOpen(DuelFighter o)
        {
            if (!o.Alive) return false;
            if (o.ExposedLeft > 0f) return true;   // G60: vừa bị né chuẩn / bị đỡ
            if (o.IsMonster) return o.Stunned || o.Monster.StaggerLeft > 0f || o.Monster.Phase == MonsterPhase.Stunned || o.Monster.Dizzy;
            return o.Stunned || o.CastLeft > 0f;
        }

        // ------------------------------------------------------------------ chiêu

        /// <summary>Tung chiêu hệ / Tuyệt chiêu về phía đối thủ (đối thủ ẩn mình: theo hướng đang nhìn).</summary>
        private void Cast(DuelFighter f, HuntSkillDef s, HuntEventKind kind)
        {
            Hunter h = f.Body;
            DuelFighter o = _f[1 - f.Side];
            bool seen = o.Alive && !o.Body.Invisible;
            float tx = seen ? o.X : h.X + h.FaceX * 4f, ty = seen ? o.Y : h.Y + h.FaceY * 4f;
            HuntMath.Face(h, tx - h.X, ty - h.Y);
            h.BiteT = -1f;
            h.LungeLeft = 0f;
            f.FootLeft = 0f;
            f.Casts++;
            float tell = kind == HuntEventKind.Ultimate ? _cfg.UltimateTell : _cfg.SkillTell;
            float wait = Math.Max(0f, tell - s.Delay);   // vùng báo trước hiện ngay, nhát đầu rơi sau ít nhất `tell` giây
            Emit(kind, f.Side, o.Side, tell, false, h.X, h.Y, (int)s.Look);
            f.CastLeft = Math.Min(tell, _cfg.CastHold);
            switch (s.Form)
            {
                case HuntSkillForm.Projectile:   // gồng xong mới bắn
                    Charge(f, s, Math.Min(6f, HuntMath.Dist(tx, ty, h.X, h.Y) + 1.2f), Math.Max(0.7f, s.Radius), tell);
                    break;
                case HuntSkillForm.Line:
                    AddStrike(f, s, HuntZone.Line(h.X, h.Y, h.FaceX, h.FaceY, s.Length, s.Width), s.Delay + wait, 0);
                    break;
                case HuntSkillForm.Cone:
                    for (int i = 0; i < Math.Max(1, s.Count); i++)
                        AddStrike(f, s, HuntZone.Cone(h.X, h.Y, h.FaceX, h.FaceY, s.Radius, s.HalfAngle), s.Delay + wait + i * s.Gap, i);
                    break;
                case HuntSkillForm.AtTargets:   // rơi xuống chỗ đối thủ đang đứng, các nhát sau rơi quanh đó (chạy là né được)
                {
                    int n = Math.Min(Math.Max(1, s.Count), 6);
                    for (int i = 0; i < n; i++)
                    {
                        float x = tx, y = ty;
                        if (i > 0)
                        {
                            float a = (float)(_rng.NextDouble() * Math.PI * 2.0), r = s.Radius * (0.4f + (float)_rng.NextDouble() * 0.65f);   // loạt đòn rơi chụm: đứng yên là ăn trọn, vuốt ra là thoát
                            x += (float)Math.Cos(a) * r;
                            y += (float)Math.Sin(a) * r;
                            Arena.Clamp(ref x, ref y, 0.3f, false);
                        }
                        AddStrike(f, s, HuntZone.Circle(x, y, s.Radius), s.Delay + wait + i * s.Gap, i);
                    }
                    break;
                }
                case HuntSkillForm.AroundSelf:
                    AddStrike(f, s, HuntZone.Circle(h.X, h.Y, s.Radius), s.Delay + wait, 0);
                    if (s.ArmorSeconds > 0f)
                    {
                        h.ArmorLeft = Math.Max(h.ArmorLeft, s.ArmorSeconds);
                        h.ArmorFactor = Math.Min(h.ArmorFactor, s.ArmorFactor);
                    }
                    break;
                case HuntSkillForm.Dash:
                    Charge(f, s, s.Length, s.Width + _h.HunterSize * 2f, tell);
                    break;
                case HuntSkillForm.Vortex:   // hố đen dưới chân đối thủ: hút vào rồi nổ
                {
                    if (seen && HuntMath.Dist(o.X, o.Y, tx, ty) <= s.Length && !o.Body.Invulnerable)
                    {
                        o.PullX = tx;
                        o.PullY = ty;
                        o.PullLeft = s.PullSeconds;
                        o.PullSpeed = 1.6f;
                    }
                    AddStrike(f, s, HuntZone.Circle(tx, ty, s.Radius), s.PullSeconds, 0);
                    break;
                }
            }
            SetAction(h, HunterAction.Cast);
        }

        private void AddStrike(DuelFighter f, HuntSkillDef s, HuntZone z, float delay, int index) =>
            _strikes.Add(new DuelStrike { Id = _nextId++, Owner = f.Side, Zone = z, Delay = Math.Max(0f, delay), Total = Math.Max(0f, delay), Skill = s, Look = s.Look, Index = index });

        private void Fire(DuelFighter f, HuntSkillDef s, float dx, float dy, bool explodes, float tx, float ty)
        {
            Hunter h = f.Body;
            float m = (float)Math.Sqrt(dx * dx + dy * dy);
            if (m < 1e-4f)
            {
                dx = h.FaceX;
                dy = h.FaceY;
                m = 1f;
            }
            var p = new DuelShot
            {
                Id = _nextId++, Owner = f.Side, Look = s.Look, Skill = s,
                X = h.X + dx / m * 0.35f, Y = h.Y + dy / m * 0.35f, VX = dx / m * s.Speed, VY = dy / m * s.Speed,
                Radius = Math.Min(s.Radius, 0.35f), Power = s.Power, RangeLeft = _cfg.ArenaRadius * 2.4f, PierceLeft = s.Pierce,
                Explodes = explodes, TargetX = tx, TargetY = ty,
            };
            _shots.Add(p);
            Emit(HuntEventKind.Shot, f.Side, -1, 0f, false, p.X, p.Y, p.Id);
        }

        private void UpdateStrikes(float dt)
        {
            for (int i = 0; i < _strikes.Count; i++)
            {
                DuelStrike s = _strikes[i];
                if (s.Done) continue;
                s.Delay -= dt;
                if (s.Delay > 0f) continue;
                s.Done = true;
                if (s.WarnOnly || s.Cancelled) continue;   // vùng báo đòn quái: quái tự ra đòn
                if (s.Kind == DuelStrikeKind.Hazard)
                {
                    ResolveHazard(s);
                    continue;
                }
                Resolve(_f[s.Owner], s.Skill, s.Zone, s.Index);
            }
        }

        /// <summary>Chiêu nổ / rơi xuống: trúng nếu đối thủ chạm vùng; đứng sát mép mà thoát = né đẹp (đòn kế là phản đòn).</summary>
        private void Resolve(DuelFighter f, HuntSkillDef s, HuntZone z, int index)
        {
            DuelFighter o = _f[1 - f.Side];
            float cx = z.Shape == ZoneShape.Circle ? z.X : z.X + z.DirX * (z.Shape == ZoneShape.Line ? z.Length : z.Radius) * 0.5f;
            float cy = z.Shape == ZoneShape.Circle ? z.Y : z.Y + z.DirY * (z.Shape == ZoneShape.Line ? z.Length : z.Radius) * 0.5f;
            Emit(HuntEventKind.Strike, f.Side, -1, z.Shape == ZoneShape.Line ? z.Length : z.Radius, false, cx, cy, (int)s.Look);
            int blows = s.Form == HuntSkillForm.Cone ? Math.Max(1, s.Count) : s.Form == HuntSkillForm.AtTargets ? Math.Min(Math.Max(1, s.Count), 6) : 1;
            float share = s.Form == HuntSkillForm.Cone ? 1f / blows : index > 0 ? _cfg.BarrageShare : 1f;   // phần Nộ + khựng của nhát này
            float power = s.Power * (s.Form == HuntSkillForm.Cone ? 1f : share);   // sức ghi trong sách chiêu của phun lửa đã là sức 1 nhát
            float dealt = 0f;
            if (o.Alive)
            {
                float d = z.Distance(o.X, o.Y) - o.Size;
                if (d <= 0f)
                {
                    _barrage = index < blows - 1;
                    dealt = Strike(f, o, s, power, s.CritBonus, true, share, DuelHit.Zone);
                    _barrage = false;
                    if (dealt > 0f && s.Knockback > 0f && o.Alive)
                    {
                        float kx = z.Shape == ZoneShape.Line ? z.DirX : o.X - z.X, ky = z.Shape == ZoneShape.Line ? z.DirY : o.Y - z.Y;
                        Push(o, kx, ky, s.Knockback);
                    }
                }
                else if (index == 0 && Escaped(o, z, d)) Dodged(o, f);
            }
            HitMinions(f, z);
            if (s.Heal > 0f && index == 0) Heal(f, s.Heal * f.Body.MaxHp);
            if (s.LifeSteal > 0f && dealt > 0f) Heal(f, dealt * s.LifeSteal);
        }

        private void UpdateShots(float dt)
        {
            foreach (DuelShot p in _shots)
            {
                if (!p.Alive) continue;
                float step = (float)Math.Sqrt(p.VX * p.VX + p.VY * p.VY) * dt;
                p.X += p.VX * dt;
                p.Y += p.VY * dt;
                p.RangeLeft -= step;
                BounceOffPillars(p);
                DuelFighter f = _f[p.Owner], o = _f[1 - p.Owner];
                if (!f.IsMonster && ShotHitsMinion(f, p))
                {
                    if (p.PierceLeft-- <= 0)
                    {
                        Gone(p);
                        continue;
                    }
                }
                bool reached = p.Explodes && (p.TargetX - p.X) * p.VX + (p.TargetY - p.Y) * p.VY <= 0f;
                if (o.Alive && !p.Hit)
                {
                    float d = HuntMath.Dist(o.X, o.Y, p.X, p.Y);
                    if (d <= p.Radius + o.Size * 0.8f)
                    {
                        Hunter t = o.Body;
                        if (t.Buff != null && t.BuffLeft > 0f && t.Buff.BlockShots)   // lá chắn sáng chặn đạn
                        {
                            Emit(HuntEventKind.Shielded, o.Side, f.Side, 0f, false, p.X, p.Y, -1);
                            Gone(p);
                            continue;
                        }
                        if (t.Rolling && !p.NearMiss)   // lướt xuyên qua đạn
                        {
                            p.NearMiss = true;
                            RollEvade(o, f);
                        }
                        else if (!t.Invulnerable)
                        {
                            if (p.Explodes) reached = true;
                            else
                            {
                                p.Hit = true;
                                Strike(f, o, p.Skill, p.Power, p.Skill.CritBonus, true, 1f, DuelHit.Shot);
                                Gone(p);
                                continue;
                            }
                        }
                    }
                    else if (!p.NearMiss && ((d <= _h.DodgeNear && (o.X - p.X) * p.VX + (o.Y - p.Y) * p.VY < 0f && (!o.Body.Invulnerable || o.Body.Rolling)) ||
                                             (HandPlay.JustRolled(o.Body, _h) && HuntMath.Dist(p.X, p.Y, o.RollFromX, o.RollFromY) <= p.Radius + o.Size)))
                    {
                        p.NearMiss = true;
                        Dodged(o, f);
                    }
                }
                if (reached)
                {
                    Resolve(f, p.Skill, HuntZone.Circle(p.X, p.Y, p.Skill.Radius), 1);   // nổ: index 1 => không tính né 2 lần
                    Gone(p);
                    continue;
                }
                if (p.RangeLeft <= 0f || Arena.Beyond(p.X, p.Y, 1.5f)) Gone(p);
            }
        }

        private void Gone(DuelShot p)
        {
            p.Alive = false;
            Emit(HuntEventKind.ShotGone, p.Owner, -1, 0f, false, p.X, p.Y, p.Id);
        }

        // ------------------------------------------------------------------ trúng đòn

        private enum DuelHit { Melee, Pounce, Zone, Shot }

        /// <summary>
        /// `f` đánh trúng `o`: khắc hệ, chí mạng, phản đòn, chuỗi đòn bên đánh; thế thủ / giáp / khiên nước / lá chắn sáng (dội đòn cận chiến)
        /// bên chịu; rồi đốt / chậm / choáng. Trả máu `o` đã mất (0 = không trúng: đối thủ đang lướt / vồ / ẩn mình / miễn thương).
        /// </summary>
        private float Strike(DuelFighter f, DuelFighter o, HuntSkillDef s, float power, float critBonus, bool canCrit, float share, DuelHit kind, bool open = false)
        {
            Hunter a = f.Body, t = o.Body;
            if (!o.Alive || IsOver) return 0f;
            if (t.Invulnerable)
            {
                if (t.Rolling && (kind != DuelHit.Melee || f.IsMonster)) RollEvade(o, f);   // nhát tự cào không tính: vuốt bừa giữa lúc cào nhau không thành né chuẩn
                return 0f;
            }
            HuntHitTag tag = HuntHitTag.None;
            bool counter = a.CounterLeft > 0f;
            if (counter)
            {
                a.CounterLeft = 0f;
                f.Counters++;
                tag |= HuntHitTag.Counter;
            }
            int match = o.IsMonster ? HuntElements.Match(s.Element, o.Monster.Def) : DuelElements.Match(s.Element, o.Kit.Element);
            if (match > 0) tag |= HuntHitTag.Weak;
            else if (match < 0) tag |= HuntHitTag.Resist;
            if (open) tag |= HuntHitTag.Open;
            bool staggered = o.IsMonster && o.Monster.StaggerLeft > 0f;
            if (staggered) tag |= HuntHitTag.Stagger;
            if (_finisher) tag |= HuntHitTag.Finisher;
            bool crit = counter || (canCrit && (a.NextCrit || _rng.NextDouble() * 100.0 < a.Crit + critBonus));
            if (crit) a.NextCrit = false;
            float def = t.Def * (1f - HuntMath.Clamp(s.ArmorPierce, 0f, 1f));
            float element = o.IsMonster ? (match > 0 ? _cfg.MonsterWeak : match < 0 ? _cfg.MonsterResist : 1f) : DuelElements.Factor(s.Element, o.Kit.Element, _cfg);
            float mul = (crit ? _h.CritMultiplier : 1f) * element * (counter ? HandPlay.CounterMul(a, _h) : 1f) *
                        (1f + Math.Min(_h.ComboMax, a.Combo * _h.ComboStep)) * (staggered ? _h.StaggerBonus : 1f) * LightBonus(f) * MightMul(f);
            float dmg = HuntMath.Damage(power, a.Atk, def) * mul * HuntMath.Vary(_rng.NextDouble());

            // bên chịu: thế thủ / giáp giảm đòn, khiên nước đỡ trước
            float taken = (t.Buff != null && t.BuffLeft > 0f ? t.Buff.DamageTaken : 1f) * t.ArmorFactor;
            float blocked = dmg * (1f - taken);
            dmg *= taken;
            if (t.Shield > 0f)
            {
                float soak = Math.Min(t.Shield, dmg);
                t.Shield -= soak;
                dmg -= soak;
                blocked += soak;
            }
            if (blocked > 0.01f) Emit(HuntEventKind.Shielded, o.Side, f.Side, blocked, false, t.X, t.Y, 0);
            bool melee = kind == DuelHit.Melee || kind == DuelHit.Pounce;
            if (melee && t.Buff != null && t.BuffLeft > 0f && t.Buff.Reflect > 0f)   // lá chắn sáng dội lại đòn cận chiến
            {
                float back = (dmg + blocked) * t.Buff.Reflect;
                a.Hp -= back;
                o.Dealt += back;
                Emit(HuntEventKind.Hit, o.Side, f.Side, back, false, a.X, a.Y, (int)HuntLook.Ray);
                if (a.Hp <= 0f) Die(f);
            }

            if (!f.IsMonster)
            {
                AddRage(f, _h.RageOnHit * share);
                AddCombo(f);
            }
            f.Hits++;
            Emit(HuntEventKind.Hit, f.Side, o.Side, dmg, crit, t.X, t.Y, (int)s.Look, tag);
            if (dmg <= 0.01f) return 0f;
            f.Dealt += dmg;
            o.Hurts++;
            t.CounterLeft = 0f;
            t.Hp -= dmg;
            AddRage(o, _cfg.RageOnHurt * Math.Max(0.4f, share));
            if (o.IsMonster)   // quái: không khựng như bé — bị cắt đòn / phá thế / sang giai đoạn trùm
            {
                Emit(HuntEventKind.PetHurt, o.Side, f.Side, dmg, crit, t.X, t.Y, 0);
                if (t.Hp <= 0f)
                {
                    Die(o);
                    return dmg;
                }
                if (s.BurnSeconds > 0f) ApplyDot(o, DotKind.Fire, HuntMath.Damage(s.BurnPower, a.Atk, t.Def), s.BurnSeconds);
                if (s.SlowSeconds > 0f) o.SlowLeft = Math.Max(o.SlowLeft, s.SlowSeconds);
                if (s.StunSeconds > 0f) Stun(o, s.StunSeconds);
                MonsterHurt(f, o, power, share, kind == DuelHit.Pounce, kind == DuelHit.Melee, counter, match);
                return dmg;
            }
            BossHurt(o);
            // nhát tự cào của bé luôn là đòn nhẹ: không thì nhích MeleeMul 1% qua ngưỡng HeavyPower là mỗi nhát đều làm khựng + cắt đòn (khóa chết đối thủ)
            bool scratch = kind == DuelHit.Melee && !f.IsMonster;
            bool heavy = (power >= _cfg.HeavyPower && !scratch) || kind == DuelHit.Pounce || counter;
            if (heavy && t.Combo > 0)   // cào qua cào lại không làm mất chuỗi, chỉ đòn nặng mới cắt
            {
                int was = t.Combo;
                t.Combo = 0;
                t.ComboLeft = 0f;
                if (was >= 5) Emit(HuntEventKind.Combo, o.Side, -1, was, false, t.X, t.Y, 0);
            }
            t.HurtLeft = Math.Max(t.HurtLeft, heavy ? _cfg.HeavyHurtTime : _cfg.HurtTime);
            if (heavy)   // đòn nặng: mất nhát cào đang vung + miễn thương ngắn; đòn nhẹ chỉ khựng chút (2 bé cào nhau thì cả 2 cùng trúng)
            {
                if (!_barrage) t.InvulnLeft = _cfg.InvulnAfterHeavy;   // giữa loạt đòn thì chưa: không thì mưa sao băng 6 viên chỉ viên đầu ăn máu
                t.BiteT = -1f;
                t.LungeLeft = 0f;
            }
            Emit(HuntEventKind.PetHurt, o.Side, f.Side, dmg, crit, t.X, t.Y, heavy ? 1 : 0);
            if (heavy && t.Action != HunterAction.Cast && t.Action != HunterAction.Dash && t.Action != HunterAction.Pounce) SetAction(t, HunterAction.Hurt);
            if (t.Hp <= 0f)
            {
                Die(o);
                return dmg;
            }
            if (s.BurnSeconds > 0f) ApplyDot(o, DotKind.Fire, HuntMath.Damage(s.BurnPower, a.Atk, t.Def), s.BurnSeconds);
            if (s.SlowSeconds > 0f) o.SlowLeft = Math.Max(o.SlowLeft, s.SlowSeconds);
            if (s.StunSeconds > 0f) Stun(o, s.StunSeconds);
            return dmg;
        }

        private void ApplyDot(DuelFighter o, DotKind kind, float dps, float seconds)
        {
            if (!o.Alive || seconds <= 0f) return;
            if (kind == DotKind.Frost)
            {
                o.SlowLeft = Math.Max(o.SlowLeft, seconds);
                return;
            }
            if (o.DotLeft <= 0f) o.DotT = _cfg.DotEvery;
            o.DotLeft = Math.Max(o.DotLeft, seconds);
            o.DotDps = Math.Max(o.DotDps, dps);
            o.Dot = kind;
        }

        /// <summary>`parried` = bị đỡ đòn: lúc nào cũng choáng.</summary>
        private void Stun(DuelFighter o, float seconds, bool parried = false)
        {
            if (!o.Alive || seconds <= 0f) return;
            if (o.IsMonster)
            {
                if (o.Monster.StaggerLeft > 0f || o.Monster.RoarLeft > 0f) return;
                if (o.Monster.HasPoise)
                {
                    if (!parried && (o.StunGuard > 0f || o.Monster.Phase == MonsterPhase.Windup)) return;   // đang gồng / vừa choáng xong
                    seconds *= 0.5f;   // trùm / đầu đàn choáng nửa thời gian (như Săn quái)
                    o.StunGuard = seconds + _cfg.StunGuard;
                }
                else
                {
                    if (!parried && o.StunGuard > 0f) return;   // vừa bị cắt đòn / choáng xong thì lì: bé vẽ chiêu dồn dập mà quái cứ choáng nối choáng thì chẳng đánh được phát nào
                    o.StunGuard = Math.Min(_cfg.MaxStun, seconds) + _cfg.MonsterGrit;
                }
            }
            bool fresh = o.StunLeft <= 0f;
            CancelBurst(o);
            o.StunLeft = Math.Max(o.StunLeft, Math.Min(_cfg.MaxStun, seconds));
            if (fresh) Emit(HuntEventKind.Stunned, o.Side, -1, o.StunLeft, false, o.X, o.Y, 0);
        }

        private void Push(DuelFighter o, float dx, float dy, float distance)
        {
            float d = (float)Math.Sqrt(dx * dx + dy * dy);
            if (d < 1e-4f || o.Body.Action == HunterAction.Pounce || o.Body.Action == HunterAction.Dash) return;
            if (o.IsMonster && o.Monster.HasPoise && o.Monster.Phase == MonsterPhase.Windup) return;   // trùm đang gồng: không xê dịch, không mất đòn
            o.Body.X += dx / d * distance;
            o.Body.Y += dy / d * distance;
            Arena.Clamp(ref o.Body.X, ref o.Body.Y, o.Size);
            if (o.IsMonster && o.Monster.Phase == MonsterPhase.Windup && o.StunGuard <= 0f) CancelAttack(o, 0.5f);   // bị hất văng: mất đòn đang lấy đà
        }

        /// <summary>
        /// Thoát vùng `z` lúc nó nổ có đáng công không: đứng sát mép, hoặc vừa vuốt từ trong vùng ra (lướt xa mấy cũng tính — vuốt đúng lúc mà không được gì thì hụt hẫng).
        /// </summary>
        private bool Escaped(DuelFighter o, HuntZone z, float distance)
        {
            if (!o.Alive || (o.Body.Invulnerable && !o.Body.Rolling)) return false;
            return distance <= _h.DodgeNear || (HandPlay.JustRolled(o.Body, _h) && z.Touches(o.RollFromX, o.RollFromY, o.Size * 0.6f));
        }

        private void Dodged(DuelFighter o, DuelFighter from)
        {
            if (o.IsMonster) return;   // quái không "né đẹp"
            if (HandPlay.JustRolled(o.Body, _h))   // vừa lướt khỏi vùng đỏ đúng lúc đòn ra = né chuẩn
            {
                RollEvade(o, from);
                return;
            }
            if (o.RollAgo > _cfg.DodgeCredit) return;   // bé tự lượn ra khỏi vùng: không phải người chơi né
            o.Dodges++;
            AddRage(o, _h.RageOnDodge);
            Emit(HuntEventKind.Dodged, o.Side, from.Side, 0f, false, o.X, o.Y, -1);
            bool fresh = o.Body.CounterLeft <= 0f;
            HandPlay.ArmCounter(o.Body, _h, 0f);
            if (fresh) Emit(HuntEventKind.CounterReady, o.Side, from.Side, 0f, false, o.X, o.Y, -1);
        }

        private void AddRage(DuelFighter f, float amount)
        {
            if (f.UltimateDef == null || !f.Alive) return;   // chưa mở Tuyệt chiêu: Nộ chưa dùng tới
            bool was = RageFull(f.Side);
            f.Body.Rage = Math.Min(_h.RageMax, f.Body.Rage + amount);
            if (!was && RageFull(f.Side)) Emit(HuntEventKind.RageFull, f.Side, -1, 0f, false, f.X, f.Y, 0);
        }

        private void AddCombo(DuelFighter f)
        {
            Hunter h = f.Body;
            h.Combo = h.ComboLeft > 0f ? h.Combo + 1 : 1;
            h.ComboLeft = _h.ComboWindow;
            if (h.Combo > h.MaxCombo) h.MaxCombo = h.Combo;
            if (_h.ComboMilestone > 0 && h.Combo % _h.ComboMilestone == 0)
            {
                AddRage(f, _h.RageOnComboMilestone);
                Emit(HuntEventKind.Combo, f.Side, -1, h.Combo, false, h.X, h.Y, h.Combo);
            }
        }

        private void Heal(DuelFighter f, float amount)
        {
            Hunter h = f.Body;
            if (amount <= 0f || !f.Alive) return;
            if (f.Boss != DuelBossKind.None) amount *= _cfg.BossHealMul;   // boss trâu sẵn: hồi theo % máu tối đa thì hồi quá nhiều
            float before = h.Hp;
            h.Hp = Math.Min(h.MaxHp, h.Hp + amount);
            if (h.Hp > before) Emit(HuntEventKind.Healed, f.Side, -1, h.Hp - before, false, h.X, h.Y, 0);
        }

        private void Die(DuelFighter f)
        {
            if (f.Body.Action == HunterAction.Dead) return;
            f.Body.Hp = 0f;
            f.Body.BiteT = -1f;
            f.Body.LungeLeft = 0f;
            SetAction(f.Body, HunterAction.Dead);
            Emit(HuntEventKind.Kill, 1 - f.Side, f.Side, 0f, false, f.X, f.Y, 0);
        }

        /// <summary>
        /// 2 bé không đứng chồng lên nhau (trừ lúc chém lướt qua / vồ trên không, quái đang lao húc / nhảy đè). Quái to bị đẩy ít hơn; bé đang lướt né thì tự vòng qua
        /// thân bên kia chứ không xuyên và cũng không húc bên kia văng đi.
        /// </summary>
        private void Separate(bool end = false)
        {
            Hunter a = _f[0].Body, b = _f[1].Body;
            if (!end && (!_f[0].Alive || !_f[1].Alive || (Airborne(a) && !a.Rolling) || (Airborne(b) && !b.Rolling) || MonsterAirborne(_f[0]) || MonsterAirborne(_f[1]))) return;
            float dx = b.X - a.X, dy = b.Y - a.Y, d = (float)Math.Sqrt(dx * dx + dy * dy), min = Pair(_f[0], _f[1]) * 2f;
            if (d >= min) return;
            if (d < 1e-4f)
            {
                dx = 1f;
                dy = 1f;
                d = 1.41421356f;
                min += d;   // trùng khít: vẫn phải tách đủ 1 thân
            }
            float wa = Heft(_f[0]), wb = Heft(_f[1]);
            if (a.Rolling != b.Rolling)
            {
                wa = a.Rolling ? 1e-3f : 1f;
                wb = b.Rolling ? 1e-3f : 1f;
            }
            float push = (min - d) * 0.5f;
            if (wa != wb)   // quái to (trùm) đứng vững hơn: bé bị đẩy ra nhiều hơn
            {
                float sum = wa + wb;
                a.X -= dx / d * (min - d) * (wb / sum);
                a.Y -= dy / d * (min - d) * (wb / sum);
                b.X += dx / d * (min - d) * (wa / sum);
                b.Y += dy / d * (min - d) * (wa / sum);
            }
            else
            {
                a.X -= dx / d * push;
                a.Y -= dy / d * push;
                b.X += dx / d * push;
                b.Y += dy / d * push;
            }
            Arena.Clamp(ref a.X, ref a.Y, _f[0].Size);
            Arena.Clamp(ref b.X, ref b.Y, _f[1].Size);
            dx = b.X - a.X;
            dy = b.Y - a.Y;
            d = (float)Math.Sqrt(dx * dx + dy * dy);
            if (d >= min - 0.02f) return;
            // 1 bên kẹt sát mép bãi: bên đứng gần tâm hơn nhường nốt chỗ còn thiếu
            bool inner = a.X * a.X + a.Y * a.Y <= b.X * b.X + b.Y * b.Y;
            Hunter m = inner ? a : b, q = inner ? b : a;
            float ux = m.X - q.X, uy = m.Y - q.Y;
            if (d < 1e-3f)
            {
                ux = -q.X;
                uy = -q.Y;
            }
            float l = Math.Max(1e-3f, (float)Math.Sqrt(ux * ux + uy * uy));
            min = Pair(_f[0], _f[1]) * 2f;
            m.X = q.X + ux / l * min;
            m.Y = q.Y + uy / l * min;
            Arena.Clamp(ref m.X, ref m.Y, _f[inner ? 0 : 1].Size);
        }

        private static bool Airborne(Hunter h) => h.Action == HunterAction.Dash || h.Rolling || (h.Action == HunterAction.Pounce && !h.PounceLanded);

        // ------------------------------------------------------------------ tiện ích

        private DuelFighter Create(int side, HunterStats s, BattleKit kit)
        {
            float hp = Math.Max(1f, s.Hp * _cfg.HpScale);
            var f = new DuelFighter
            {
                Side = side,
                Kit = kit,
                Size = _h.HunterSize,
                Body = new Hunter
                {
                    Hp = hp, MaxHp = hp, Atk = Math.Max(1f, s.Atk), Def = Math.Max(0f, s.Def), Spd = Math.Max(1f, s.Spd), Crit = Math.Max(0f, s.Crit),
                },
                SkillDef = HuntSkills.Special(kit),
                DefenseDef = HuntSkills.Defense(kit),
                UltimateDef = HuntSkills.Ultimate(kit),
                Melee = HuntSpecies.Melee(kit),
                PounceDef = HuntSpecies.Pounce(kit),
            };
            if (f.SkillDef != null) f.SkillDef.Element = kit.Element;
            if (f.UltimateDef != null) f.UltimateDef.Element = kit.Element;
            Tune(f);
            Equip(f);
            return f;
        }

        /// <summary>Áp hệ số cân bằng 1vs1 lên bản sao bộ chiêu của bé này (HuntSkills / HuntSpecies trả đối tượng mới mỗi lần: PvE không đổi).</summary>
        private void Tune(DuelFighter f)
        {
            BattleElement e = f.Kit.Element;
            bool grown = f.Kit.Stage >= (int)EvolutionStage.Adult;
            f.Melee.PowerMul *= DuelConfig.At(f.Kit.Stage >= (int)EvolutionStage.Ultimate ? _cfg.UltimateStageMeleeMul : grown ? _cfg.AdultMeleeMul : _cfg.MeleeMul, e);
            f.Melee.ArmorPierce *= _cfg.ArmorPierceMul;
            f.PounceDef.Power *= _cfg.PounceMul;
            f.PounceDef.Cooldown *= _cfg.PounceCooldownMul;
            if (f.SkillDef != null)
            {
                f.SkillDef.Cooldown *= _cfg.SkillCooldownMul;
                f.SkillDef.Power *= DuelConfig.At(f.Kit.SpecialLevel >= 2 ? _cfg.BigSkillMul : _cfg.SkillMul, e);
                f.SkillDef.ArmorPierce *= _cfg.ArmorPierceMul;
            }
            foreach (HuntSkillDef d in new[] { f.SkillDef, f.UltimateDef })
            {
                if (d == null) continue;
                d.Heal *= _cfg.SkillHealMul;
                d.SlowSeconds *= _cfg.SkillSlowMul;
                d.StunSeconds *= DuelConfig.At(_cfg.StunMul, e);
            }
            if (f.UltimateDef != null)
            {
                f.UltimateDef.Power *= DuelConfig.At(_cfg.UltimateMul, e);
                f.UltimateDef.ArmorPierce *= _cfg.ArmorPierceMul;
            }
            HuntDefenseDef g = f.DefenseDef;
            if (g == null) return;
            g.ShieldFrac *= DuelConfig.At(_cfg.ShieldMul, e);
            g.HealFrac *= DuelConfig.At(_cfg.ShieldMul, e);
            g.Cooldown *= DuelConfig.At(grown ? _cfg.AdultGuardCooldownMul : _cfg.GuardCooldownMul, e);
            g.DamageTaken = 1f - (1f - g.DamageTaken) * DuelConfig.At(_cfg.GuardCut, e);
        }

        private void Place(DuelFighter f, float x, float y)
        {
            f.Body.X = x;
            f.Body.Y = y;
            DuelFighter o = f.Side == 0 ? null : _f[0];
            float fx = o != null ? o.X - x : -x, fy = o != null ? o.Y - y : -y;
            HuntMath.Face(f.Body, fx, fy);
            if (o != null) HuntMath.Face(o.Body, x - o.X, y - o.Y);
        }

        private bool Free(DuelFighter f)
        {
            Hunter h = f.Body;
            return f.Alive && !f.Stunned && f.RoarLeft <= 0f && f.BurstLeft <= 0f && h.Action != HunterAction.Dash && h.Action != HunterAction.Roll && f.Pending == null &&
                   !(h.Action == HunterAction.Pounce && !h.PounceLanded) && !IsOver;
        }

        private float Edge(DuelFighter a, DuelFighter b) => HuntMath.Dist(a.X, a.Y, b.X, b.Y) - Pair(a, b) * 2f;

        /// <summary>Nửa tổng bề ngang 2 bên (2 bé: đúng HunterSize).</summary>
        private static float Pair(DuelFighter a, DuelFighter b) => (a.Size + b.Size) * 0.5f;

        /// <summary>Độ "nặng" khi 2 bên đè lên nhau: bé 1, quái thường 1, đầu đàn 2, trùm 4.</summary>
        private static float Heft(DuelFighter f) => !f.IsMonster ? 1f : f.Monster.Def.Boss ? 4f : f.Monster.Elite ? 2f : 1f;

        private static void SetAction(Hunter h, HunterAction a)
        {
            if (h.Action == a) return;
            h.Action = a;
            h.ActionT = 0f;
        }

        private static int Side(int side) => side == 1 ? 1 : 0;

        private static float Cd01(float left, float total) => total > 0f ? Math.Max(0f, left) / total : 0f;

        private void Emit(HuntEventKind kind, int side, int target, float amount, bool crit, float x, float y, int value, HuntHitTag tag = HuntHitTag.None) =>
            (_stepping ? _events : _carry).Add(new DuelEvent
            {
                Kind = kind, Side = side, Target = target, Amount = amount, Crit = crit, X = x, Y = y, Value = value, Tag = tag,
            });
    }
}
