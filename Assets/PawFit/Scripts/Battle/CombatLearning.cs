using System;
using System.Collections.Generic;
using PawFit.Core;
using PawFit.Pet;

namespace PawFit.Battle
{
    /// <summary>Số liệu học cách đánh + bé tự đánh — GDD G37 (chỉnh ở đây, không phải sửa code).</summary>
    public sealed class CombatLearnConfig
    {
        /// <summary>Mỗi trận mới, số lần đã đếm nhân hệ số này (trận gần quan trọng hơn trận xa).</summary>
        public float DecayPerFight = 0.9f;

        /// <summary>Mức nền đè lên dữ liệu học (như thêm bấy nhiêu lần chọn theo bản năng): bé chưa thấy nhiều thì chưa bắt chước ngay.</summary>
        public float PriorWeight = 4f;

        /// <summary>
        /// Phản xạ khi tự đánh (giây): bé mới = NoviceReact (ngang hình nộm Thường), học đủ ExpertFights trận thì gần bằng phản xạ của bạn
        /// (chậm hơn bạn 5%, không nhanh hơn MinReact).
        /// </summary>
        public float NoviceReact = 0.3f;
        public float MinReact = 0.2f;
        public float MaxReact = 0.45f;
        public int ExpertFights = 10;

        /// <summary>Tự đánh vuốt kém bạn một chút (hệ số vuốt nhân thêm), trong khoảng Min..Max. Đôi khi vuốt hỏng.</summary>
        public float QualityFactor = 0.97f;
        public float MinQuality = 0.85f;
        public float MaxQuality = 1.1f;
        public float WrongChance = 0.03f;

        /// <summary>
        /// Bé chưa học gì thì thủ khoảng bấy nhiêu phần đòn tới: đỡ / né / nhảy (cộng lại ~0,45 như trước Phase 16.4; học từ bạn thì theo bạn).
        /// </summary>
        public float GuardPrior = 0.36f;
        public float DodgePrior = 0.07f;
        public float JumpPrior = 0.02f;

        /// <summary>Bé chưa học gì thì rảnh tay bấy nhiêu giây mới ra đòn kế (học từ bạn thì theo nhịp của bạn).</summary>
        public float NoviceWait = 0.4f;

        /// <summary>Ngưỡng tình huống: máu mình dưới LowHp, máu đối thủ dưới FoeLowHp, vừa đỡ xong trong AfterGuardSeconds.</summary>
        public float LowHp = 0.35f;
        public float FoeLowHp = 0.3f;
        public float AfterGuardSeconds = 1.2f;
    }

    /// <summary>Tình huống / việc trong trận (dùng chung khi học và khi tự đánh).</summary>
    public static class CombatSituations
    {
        /// <summary>
        /// Đối thủ đang lấy đà 1 đòn đỡ kịp (đòn mạnh / chiêu riêng / tuyệt chiêu). Đòn nhanh lấy đà quá ngắn, không ai phản ứng kịp,
        /// nên không tính là lúc "chọn đỡ hay không".
        /// </summary>
        public static bool Guardable(Fighter foe) => foe.WindingUp && foe.WindupMove != MoveKind.Quick;

        public static CombatSituation Of(Fighter me, Fighter foe, BattleConfig cfg, float sinceGuard, CombatLearnConfig c)
        {
            if (Guardable(foe)) return CombatSituation.FoeWindup;
            if (me.HpPercent < c.LowHp) return CombatSituation.LowHp;
            if (foe.HpPercent < c.FoeLowHp) return CombatSituation.FoeLowHp;
            if (cfg.UltimateNeedsRage && me.Specs[3] != null && me.Rage >= cfg.RageMax - 1e-3f) return CombatSituation.RageFull;
            if (sinceGuard < c.AfterGuardSeconds) return CombatSituation.AfterGuard;
            return CombatSituation.Neutral;
        }

        /// <summary>
        /// Việc của 1 thao tác (Phase 16): chạm = cắn, giữ = húc, vẽ hình ô 0..2 = chiêu hệ, ô 3 = Tuyệt chiêu, vuốt xuống = đỡ
        /// (đang nhảy thì vuốt xuống = bổ xuống, tính như đòn mạnh), vuốt ngang = né, vuốt lên = nhảy (Phase 16.4 học riêng).
        /// Kiểu vuốt đời cũ (ngang / lên / V / Z) vẫn hiểu.
        /// </summary>
        public static CombatAction ActionOf(SwipeResult s, bool airborne = false)
        {
            switch (s.Kind)
            {
                case SwipeKind.Horizontal:
                case SwipeKind.Tap: return airborne ? CombatAction.Heavy : CombatAction.Quick;
                case SwipeKind.Up:
                case SwipeKind.Hold: return CombatAction.Heavy;
                case SwipeKind.V: return CombatAction.Special;
                case SwipeKind.Z: return CombatAction.Ultimate;
                case SwipeKind.Skill: return s.Direction == 3 ? CombatAction.Ultimate : s.Direction >= 0 && s.Direction <= 2 ? CombatAction.Special : CombatAction.Wait;
                case SwipeKind.Down: return airborne ? CombatAction.Heavy : CombatAction.Guard;
                case SwipeKind.Dodge: return CombatAction.Dodge;
                case SwipeKind.Jump: return CombatAction.Jump;
                default: return CombatAction.Wait;
            }
        }

        /// <summary>
        /// Thao tác để làm 1 việc (bé tự đánh): chạm / giữ / vẽ hình ô `specialSlot` / vẽ hình Tuyệt chiêu / vuốt xuống đỡ /
        /// vuốt ngang né (hướng `dir`) / vuốt lên nhảy.
        /// </summary>
        public static SwipeResult InputOf(CombatAction a, int specialSlot, float quality, int dir = 1)
        {
            switch (a)
            {
                case CombatAction.Quick: return new SwipeResult { Kind = SwipeKind.Tap, Quality = quality };
                case CombatAction.Heavy: return new SwipeResult { Kind = SwipeKind.Hold, Quality = quality };
                case CombatAction.Special: return new SwipeResult { Kind = SwipeKind.Skill, Quality = quality, Direction = Clamp(specialSlot, 0, 2) };
                case CombatAction.Ultimate: return new SwipeResult { Kind = SwipeKind.Skill, Quality = quality, Direction = 3 };
                case CombatAction.Guard: return new SwipeResult { Kind = SwipeKind.Down, Quality = 1f };
                case CombatAction.Dodge: return new SwipeResult { Kind = SwipeKind.Dodge, Quality = 1f, Direction = dir < 0 ? -1 : 1 };
                case CombatAction.Jump: return new SwipeResult { Kind = SwipeKind.Jump, Quality = 1f };
                default: return SwipeResult.Wrong("chờ");
            }
        }

        /// <summary>Có chiêu hệ nào đã mở không (ô 0 / 1 / 2 = mở lúc Child / Teen / Adult).</summary>
        public static bool HasSpecial(Fighter f) =>
            f.Specs[(int)MoveKind.Special] != null || f.Specs[(int)MoveKind.Special2] != null || f.Specs[(int)MoveKind.Special3] != null;

        internal static int Clamp(int v, int lo, int hi) => v < lo ? lo : v > hi ? hi : v;

        internal static void Add(CombatMemory m, CombatSituation s, CombatAction a, float amount = 1f)
        {
            int i = (int)s * CombatMemory.Actions + (int)a;
            if (m?.Counts == null || i >= m.Counts.Count) return;
            m.Counts[i] += amount;
            m.Samples++;
        }

        internal static float Ema(float old, float v, float k) => old + (v - old) * k;

        internal static float Clamp(float v, float lo, float hi) => v < lo ? lo : v > hi ? hi : v;
    }

    /// <summary>
    /// Bé quan sát bạn điều khiển (Phase 14.2): mỗi lần bạn thao tác, bé ghi "lúc đó là tình huống gì, bạn làm gì";
    /// đối thủ vung đòn mà bạn không làm gì thì ghi "chờ". Học thêm phản xạ thủ, nhịp ra đòn, độ vuốt đẹp, có hay canh phản đòn không.
    /// Phase 16.4: ghi riêng né / nhảy, bạn có hay né sát đòn (né đẹp) không, nhảy xong có hay bổ xuống không.
    /// Bé tự đánh thì không học (chỉ học từ bạn).
    /// </summary>
    public sealed class CombatRecorder
    {
        private readonly CombatMemory _m;
        private readonly int _side;
        private readonly CombatLearnConfig _c;
        private bool _watching, _acted;
        private float _windupStart, _windupTotal;
        private float _freeSince = -1f, _lastGuardAt = -99f;
        private readonly int _startSamples;

        /// <summary>Bạn vừa nhảy: 1 = chờ thấy bé lên không, 2 = đang trên không (đáp mà chưa bổ xuống = "nhảy không bổ").</summary>
        private int _jump;

        /// <summary>Bắt đầu 1 trận: số đã đếm từ các trận trước nhẹ đi 1 bậc.</summary>
        public CombatRecorder(CombatMemory memory, int side, CombatLearnConfig cfg = null)
        {
            _m = memory ?? throw new ArgumentNullException(nameof(memory));
            _side = side;
            _c = cfg ?? new CombatLearnConfig();
            if (_m.Counts != null)
                for (int i = 0; i < _m.Counts.Count; i++) _m.Counts[i] *= _c.DecayPerFight;
            _startSamples = _m.Samples;
        }

        /// <summary>Trận này bé đã ghi bao nhiêu quyết định của bạn.</summary>
        public int Observed => _m.Samples - _startSamples;

        /// <summary>Bé vừa tự đánh 1 lúc (không quan sát): bỏ dở đòn đối thủ đang theo dõi.</summary>
        public void Skip()
        {
            _watching = false;
            _jump = 0;
        }

        /// <summary>Mỗi bước mô phỏng: theo dõi đối thủ vung đòn (hết đòn mà bạn chưa làm gì thì ghi "chờ") + bạn nhảy xong có bổ xuống không.</summary>
        public void Step(BattleSimulation sim)
        {
            Fighter me = sim.Fighters[_side], foe = sim.Fighters[1 - _side];
            bool free = me.CanAct && me.Cooldown <= 0f;   // rảnh tay: từ lúc này tới lúc bạn ra đòn là "nhịp chờ" của bạn
            if (!free) _freeSince = -1f;
            else if (_freeSince < 0f) _freeSince = sim.Time;
            if (CombatSituations.Guardable(foe) && !_watching)
            {
                _watching = true;
                _acted = false;
                _windupStart = sim.Time;
                _windupTotal = foe.WindupLeft;
            }
            else if (!foe.WindingUp && _watching)
            {
                _watching = false;
                if (!_acted) CombatSituations.Add(_m, CombatSituation.FoeWindup, CombatAction.Wait);
            }
            if (_jump == 1 && me.Airborne) _jump = 2;
            else if (_jump == 2 && !me.Airborne)   // đáp xuống mà không bổ (bị húc kéo xuống thì không tính: bạn chưa kịp chọn)
            {
                _jump = 0;
                if (me.LandLag <= sim.Config.LandLagSeconds + 0.01f) _m.JumpDive = CombatSituations.Ema(_m.JumpDive, 0f, 0.15f);
            }
        }

        /// <summary>Bạn vừa thao tác 1 lần (gọi trước khi trận nhận thao tác đó, để biết đúng tình huống lúc bạn quyết định).</summary>
        public void Swiped(BattleSimulation sim, SwipeResult s)
        {
            if (!s.IsValid) return;
            Fighter me = sim.Fighters[_side], foe = sim.Fighters[1 - _side];
            float now = sim.Time;
            if (me.Airborne && (s.Kind == SwipeKind.Down || s.Kind == SwipeKind.Tap || s.Kind == SwipeKind.Hold))   // bổ xuống: thuộc về lần nhảy
            {
                if (_jump > 0) _m.JumpDive = CombatSituations.Ema(_m.JumpDive, 1f, 0.15f);
                _jump = 0;
                return;
            }
            CombatAction a = CombatSituations.ActionOf(s, me.Airborne);
            if (a == CombatAction.Wait) return;
            if (a == CombatAction.Jump) _jump = 1;
            if (a != CombatAction.Dodge && a != CombatAction.Jump)
                _m.Quality = CombatSituations.Ema(_m.Quality, CombatSituations.Clamp(s.Quality, 0.7f, 1.3f), 0.1f);
            bool defense = a == CombatAction.Guard || a == CombatAction.Dodge || a == CombatAction.Jump;
            if (_watching && !_acted)
            {
                _acted = true;
                CombatSituations.Add(_m, CombatSituation.FoeWindup, a);
                if (!defense) return;
                float react = now - _windupStart;
                _m.React = CombatSituations.Ema(_m.React, CombatSituations.Clamp(react, 0.05f, 1.5f), 0.15f);
                float before = _windupTotal - react;   // thủ trước lúc đòn tới bao lâu
                if (a == CombatAction.Guard)
                    _m.ParryAim = CombatSituations.Ema(_m.ParryAim, _windupTotal > 0f && before <= sim.Config.ParryWindowSeconds * 1.5f ? 1f : 0f, 0.12f);
                else if (a == CombatAction.Dodge)
                    _m.DodgeAim = CombatSituations.Ema(_m.DodgeAim, _windupTotal > 0f && before <= sim.Config.PerfectDodgeSeconds * 1.3f ? 1f : 0f, 0.12f);
                _lastGuardAt = now;
                return;
            }
            if (a == CombatAction.Guard || a == CombatAction.Dodge)   // đỡ / né lúc không có đòn nào tới: không học
            {
                _lastGuardAt = now;
                return;
            }
            CombatSituations.Add(_m, CombatSituations.Of(me, foe, sim.Config, now - _lastGuardAt, _c), a);
            if (a == CombatAction.Jump) return;   // nhảy vào: không tính vào nhịp ra đòn
            float wait = me.CanAct && me.Cooldown <= 0f && _freeSince >= 0f ? now - _freeSince : 0f;   // vuốt lúc đang bận (giữ trong bộ đệm) = không chờ
            _m.Gap = CombatSituations.Ema(_m.Gap, CombatSituations.Clamp(wait, 0f, 2.5f), 0.1f);
            _freeSince = -1f;
        }
    }

    /// <summary>
    /// Đếm chuyện trong 1 trận của bên `side` (để bé nhớ trận: trúng bao nhiêu đòn, dính bao nhiêu, đỡ, phản đòn, tuyệt chiêu;
    /// Phase 16.4: né / nhảy qua được, né đẹp, đòn có tên).
    /// </summary>
    public sealed class FightTally
    {
        private readonly int _side;

        public FightTally(int side) { _side = side; }

        public int Hits, Taken, Guards, Parries, Ultimates, Dodges, PerfectDodges, Named;

        public void Count(BattleEvent e)
        {
            switch (e.Kind)
            {
                case BattleEventKind.Hit:
                    if (e.Side == _side) Hits++;
                    else Taken++;
                    break;
                case BattleEventKind.Blocked:
                    if (e.Side != _side) Guards++;   // đối thủ đánh, mình đỡ được
                    break;
                case BattleEventKind.Countered:
                    if (e.Side == _side)
                    {
                        Guards++;
                        Parries++;
                    }
                    break;
                case BattleEventKind.AttackStarted:
                    if (e.Side == _side && e.Move == MoveKind.Ultimate) Ultimates++;
                    break;
                case BattleEventKind.Missed:
                    if (e.Side != _side) Dodges++;   // đòn đối thủ trượt vì mình né sang bên / nhảy qua
                    break;
                case BattleEventKind.PerfectDodge:
                    if (e.Side == _side) PerfectDodges++;
                    break;
                case BattleEventKind.Named:
                    if (e.Side == _side) Named++;
                    break;
            }
        }

        /// <summary>Ghi trận vào trí nhớ của bé (tối đa BrainRules.MaxFights trận gần nhất).</summary>
        public FightLog Write(CombatMemory m, string day, int mode, string foe, int foeElement, bool won, bool auto, float hpLeft)
        {
            var log = new FightLog
            {
                Day = day, Mode = mode, Foe = foe, FoeElement = foeElement, Won = won, Auto = auto, HpLeft = hpLeft,
                Hits = Hits, Taken = Taken, Guards = Guards, Parries = Parries, Ultimates = Ultimates,
                Dodges = Dodges, PerfectDodges = PerfectDodges, Named = Named,
            };
            if (m == null) return log;
            if (auto)
            {
                m.AutoFights++;
                if (won) m.AutoWins++;
            }
            else
            {
                m.Fights++;
                if (won) m.Wins++;
            }
            if (m.Recent == null) m.Recent = new List<FightLog>();
            m.Recent.Add(log);
            while (m.Recent.Count > BrainRules.MaxFights) m.Recent.RemoveAt(0);
            return log;
        }
    }

    /// <summary>
    /// Bé tự đánh (Phase 14.2, chế độ Tự đánh): chọn việc theo những gì đã học từ bạn (lúc nào bạn thủ, thủ kiểu gì, ra đòn gì, nhịp nhanh hay chậm),
    /// chiến thuật trận (bộ não LLM lập trước trận, hoặc luật tính) và tính nết (lười thì đánh thưa, hiếu thắng thì hay đánh mạnh).
    /// Phase 16.4: thủ đúng kiểu bạn hay thủ (đỡ / né / nhảy; xem bạn đủ nhiều thì biết đòn nào không né / nhảy / đỡ được), canh né đẹp như bạn,
    /// nhảy xong bổ xuống nếu bạn hay làm vậy, nhảy vào tấn công, nối Phản công / Sao băng, chọn trong 3 chiêu hệ đã mở.
    /// Phản xạ + độ vuốt tốt dần theo số trận đã học nhưng không nhanh hơn bạn — tự điều khiển vẫn giỏi hơn.
    /// Dùng đúng cổng Submit như người chơi (không ăn gian), có seed nên chạy lại ra đúng như cũ.
    /// </summary>
    public sealed class AutoPilot
    {
        /// <summary>Mức nền theo tình huống (thứ tự CombatAction 0..7: chờ, cắn, húc, chiêu hệ, tuyệt chiêu, đỡ, né, nhảy). Đỡ / né chỉ dùng khi có đòn tới.</summary>
        private static readonly float[][] Prior =
        {
            new[] { 0.08f, 0.5f, 0.28f, 0.14f, 0f, 0f, 0f, 0.04f },     // Neutral
            new[] { 0.3f, 0.4f, 0.15f, 0.15f, 0f, 0f, 0f, 0f },         // FoeWindup (đánh trả thay vì thủ)
            new[] { 0.2f, 0.4f, 0.2f, 0.15f, 0.35f, 0f, 0f, 0.02f },    // LowHp
            new[] { 0.05f, 0.4f, 0.3f, 0.15f, 0.5f, 0f, 0f, 0.03f },    // FoeLowHp
            new[] { 0.05f, 0.25f, 0.15f, 0.1f, 0.55f, 0f, 0f, 0.02f },  // RageFull
            new[] { 0.05f, 0.4f, 0.4f, 0.2f, 0f, 0f, 0f, 0.04f },       // AfterGuard
        };

        private readonly int _side;
        private readonly CombatMemory _m;
        private BattlePlan _plan;
        private readonly CombatLearnConfig _c;
        private readonly IRandom _rng;
        private readonly float _react, _quality, _experience, _lazy, _brave, _comp;
        private float _freeFor, _nextWait, _defendIn = -1f, _lastGuardAt = -99f;
        private CombatAction _defense = CombatAction.Guard;
        private bool _sawWindup, _sawWindow, _punish, _diveArmed;
        private readonly float[] _w = new float[CombatMemory.Actions];

        public AutoPilot(int side, CombatMemory memory, BattlePlan plan, IList<float> traits, ulong seed, CombatLearnConfig cfg = null)
        {
            _side = side;
            _m = memory ?? new CombatMemory();
            _plan = plan ?? new BattlePlan();
            _c = cfg ?? new CombatLearnConfig();
            _rng = new SeededRandom(seed, 29UL + (ulong)side);
            float T(TraitKind k) => traits != null && (int)k < traits.Count ? traits[(int)k] : 0.5f;
            _lazy = T(TraitKind.Lazy);
            _brave = T(TraitKind.Brave);
            _comp = T(TraitKind.Competitive);
            _experience = Math.Min(1f, (_m.Fights + _m.AutoFights * 0.5f) / Math.Max(1, _c.ExpertFights));
            float learned = Math.Max(_c.MinReact, _m.React * 1.05f);
            _react = CombatSituations.Clamp(_c.NoviceReact + (learned - _c.NoviceReact) * _experience, _c.MinReact, _c.MaxReact);
            _quality = CombatSituations.Clamp(_m.Quality * _c.QualityFactor, _c.MinQuality, _c.MaxQuality);
            _nextWait = Gap();
        }

        /// <summary>Phản xạ (giây) + hệ số vuốt bé đang dùng (bảng DEV / HUD xem).</summary>
        public float React => _react;
        public float Quality => _quality;
        public BattlePlan Plan => _plan;

        /// <summary>Đổi chiến thuật giữa trận (bộ não LLM nghĩ xong lúc trận đang đánh). Phản xạ + độ vuốt giữ nguyên.</summary>
        public void SetPlan(BattlePlan plan)
        {
            if (plan != null) _plan = plan;
        }

        /// <summary>Việc bé vừa chọn (HUD hiện chữ nhỏ "bé đỡ!", "bé xả tuyệt chiêu!"). Wait = chưa làm gì.</summary>
        public CombatAction LastAction { get; private set; }

        /// <summary>Gọi mỗi bước mô phỏng (trước Tick). Trả thao tác bé muốn làm, hoặc null.</summary>
        public SwipeResult? Think(BattleSimulation sim)
        {
            if (sim.IsOver) return null;
            BattleConfig c = sim.Config;
            float dt = c.TickSeconds;
            Fighter me = sim.Fighters[_side], foe = sim.Fighters[1 - _side];

            // đối thủ bắt đầu vung đòn thủ kịp: thủ không (theo bạn hay thủ cỡ nào + chiến thuật + dạn dĩ), thủ kiểu gì, lúc nào
            if (CombatSituations.Guardable(foe) && !_sawWindup)
            {
                _sawWindup = true;
                if (!me.Airborne) PlanDefense(c, foe);
            }
            if (!foe.WindingUp) _sawWindup = false;

            // vừa né đẹp / vừa bổ xuống trúng: đánh tiếp ngay (Phản công / Sao băng) — bé xem bạn đánh càng nhiều càng hay nhớ
            bool window = me.CounterLeft > 0f || me.MeteorLeft > 0f;
            if (window && !_sawWindow) _punish = _rng.NextDouble() < 0.3 + 0.6 * _experience;
            _sawWindow = window;

            if (_defendIn >= 0f)
            {
                _defendIn -= dt;
                if (_defendIn > 0f) return null;   // đang canh thủ thì không ra đòn
                _defendIn = -1f;
                return Defend(sim, me);
            }

            if (me.Airborne)   // đang trên không: bổ xuống khi đòn của đối thủ đã qua (hoặc sắp chạm đất)
            {
                if (!_diveArmed || me.WindingUp || !me.CanAct || me.Cooldown > 0f) return null;
                if (foe.Attacking && me.AirLeft > c.DiveWindupSeconds + 2f * dt) return null;
                _diveArmed = false;
                LastAction = CombatAction.Heavy;
                return new SwipeResult { Kind = SwipeKind.Down, Quality = _quality };
            }
            _diveArmed = false;

            if (!me.CanAct || me.Cooldown > 0f || me.LandLag > 0f)   // đang bận: đếm lại từ lúc rảnh tay
            {
                _freeFor = 0f;
                return null;
            }
            if (window && _punish)
            {
                _punish = false;
                _freeFor = 0f;
                _nextWait = Gap();
                LastAction = CombatAction.Heavy;
                return CombatSituations.InputOf(CombatAction.Heavy, 0, _quality);
            }
            _freeFor += dt;
            if (_freeFor < _nextWait) return null;
            _freeFor = 0f;
            _nextWait = Gap();
            CombatAction a = Pick(sim, me, foe);
            LastAction = a;
            if (a == CombatAction.Wait) return null;
            if (a == CombatAction.Jump)   // nhảy vào: thường để bổ xuống phá thế đỡ
            {
                _diveArmed = _rng.NextDouble() < Math.Max(0.4f, _m.JumpDive);
                return CombatSituations.InputOf(CombatAction.Jump, 0, 1f);
            }
            if (_rng.NextDouble() < _c.WrongChance) return SwipeResult.Wrong("bé vuốt hỏng");
            float q = _quality * (0.95f + 0.1f * (float)_rng.NextDouble());
            return CombatSituations.InputOf(a, a == CombatAction.Special ? PickSpecial(me) : 0, q);
        }

        /// <summary>
        /// Thấy đòn tới: thủ theo tỉ lệ bạn hay đỡ / né / nhảy. Bé đã xem bạn đánh khá nhiều (từ nửa số trận "thành thạo") thì biết
        /// không né Tuyệt chiêu / chiêu cuốn hút, không nhảy tránh đòn bắt được trên không, không đỡ đòn phá thế đỡ. Canh sát đòn nếu bạn hay vậy.
        /// </summary>
        private void PlanDefense(BattleConfig c, Fighter foe)
        {
            _defendIn = -1f;
            float guard = BrainRules.Share(_m, CombatSituation.FoeWindup, CombatAction.Guard, _c.GuardPrior, _c.PriorWeight);
            float dodge = BrainRules.Share(_m, CombatSituation.FoeWindup, CombatAction.Dodge, _c.DodgePrior, _c.PriorWeight);
            float jump = BrainRules.Share(_m, CombatSituation.FoeWindup, CombatAction.Jump, _c.JumpPrior, _c.PriorWeight);
            // theo thói quen của bạn là chính (đếm được ít hơn ý định vì có lần bạn muốn thủ mà không kịp); chiến thuật + dạn dĩ chỉnh nhẹ
            float p = Math.Min(0.95f, (guard + dodge + jump) * 1.2f + (_plan.Guard - 0.5f) * 0.3f) * (1.1f - 0.2f * _brave);
            if (_rng.NextDouble() >= p) return;
            MoveKind m = foe.WindupMove;
            SkillSpec spec = foe.Active;
            bool wise = _experience >= 0.5f;
            bool dodgeable = m != MoveKind.Ultimate && (spec == null || !spec.Undodgeable);
            bool jumpable = !BattleSimulation.HitsAir(m, spec);
            bool breaks = (spec != null && spec.GuardBreak) || (m == MoveKind.Heavy && foe.WindupQuality >= c.CrushQuality - 1e-4f);
            float wg = breaks && wise ? 0f : guard, wd = dodgeable || !wise ? dodge : 0f, wj = jumpable || !wise ? jump : 0f;
            if (wg + wd + wj <= 1e-6f) wg = 1f;
            double r = _rng.NextDouble() * (wg + wd + wj);
            CombatAction kind = r < wd ? CombatAction.Dodge : r < wd + wj ? CombatAction.Jump : CombatAction.Guard;
            float left = foe.WindupLeft, lead;
            switch (kind)
            {
                case CombatAction.Dodge:   // hay né đẹp như bạn thì né sát đòn
                    lead = _m.DodgeAim >= 0.5f && _experience >= 0.3f ? c.PerfectDodgeSeconds * 0.5f : c.DodgeSeconds * 0.6f;
                    break;
                case CombatAction.Jump:
                    lead = c.JumpSeconds * 0.6f;
                    break;
                default:   // canh đỡ sát để phản đòn (chiến thuật hoặc thói quen của bạn), còn lại đỡ ngay khi kịp phản ứng
                    lead = (_plan.Parry || _m.ParryAim >= 0.5f) && _experience >= 0.3f ? c.ParryWindowSeconds * 0.5f : left;
                    break;
            }
            float t = Math.Max(_react, left - lead);
            if (t >= left) return;   // không kịp
            _defendIn = t;
            _defense = kind;
            _diveArmed = kind == CombatAction.Jump && _rng.NextDouble() < _m.JumpDive;
        }

        /// <summary>Tới lúc thủ: làm cách đã chọn; không được (đang chờ né / nhảy lại) thì đỡ.</summary>
        private SwipeResult? Defend(BattleSimulation sim, Fighter me)
        {
            if (!me.CanAct || me.Airborne) return null;
            _lastGuardAt = sim.Time;
            if (_defense == CombatAction.Dodge && me.DodgeCooldown <= 0f)
            {
                LastAction = CombatAction.Dodge;
                return CombatSituations.InputOf(CombatAction.Dodge, 0, 1f, _rng.NextDouble() < 0.5 ? -1 : 1);
            }
            if (_defense == CombatAction.Jump && me.JumpCooldown <= 0f && me.LandLag <= 0f)
            {
                LastAction = CombatAction.Jump;
                return CombatSituations.InputOf(CombatAction.Jump, 0, 1f);
            }
            _diveArmed = false;
            if (me.GuardCooldown > 0f || me.LandLag > 0f) return null;
            LastAction = CombatAction.Guard;
            return CombatSituations.InputOf(CombatAction.Guard, 0, 1f);
        }

        private CombatAction Pick(BattleSimulation sim, Fighter me, Fighter foe)
        {
            CombatSituation s = CombatSituations.Of(me, foe, sim.Config, sim.Time - _lastGuardAt, _c);
            float aggr = _plan.Aggression;
            for (int a = 0; a < CombatMemory.Actions; a++) _w[a] = BrainRules.Share(_m, s, (CombatAction)a, Prior[(int)s][a], _c.PriorWeight);
            _w[(int)CombatAction.Guard] = _w[(int)CombatAction.Dodge] = 0f;   // đỡ / né chỉ khi có đòn tới (PlanDefense)
            _w[0] *= (1.5f - aggr) * (0.8f + 0.5f * _lazy);              // lười / ít hăng: hay chờ
            _w[2] *= (0.7f + 0.6f * aggr) * (0.8f + 0.4f * _comp);       // hăng / hiếu thắng: hay đánh mạnh
            _w[3] *= 0.5f + _plan.Special;
            _w[(int)CombatAction.Jump] *= 0.6f + 0.8f * aggr;             // hăng: hay nhảy vào bổ xuống
            if (_plan.HoldUltimate && s == CombatSituation.RageFull && foe.HpPercent > 0.4f && me.HpPercent > _c.LowHp) _w[4] *= 0.15f;
            if (!CombatSituations.HasSpecial(me)) _w[3] = 0f;              // chiêu chưa mở (bé còn nhỏ)
            if (me.Specs[3] == null || !sim.UltimateReady(_side)) _w[4] = 0f;
            if (me.JumpCooldown > 0f || s == CombatSituation.FoeWindup) _w[(int)CombatAction.Jump] = 0f;   // nhảy lúc đòn đang tới là thủ (PlanDefense lo)
            float total = 0f;
            for (int a = 0; a < CombatMemory.Actions; a++) total += Math.Max(0f, _w[a]);
            if (total <= 1e-6f) return CombatAction.Quick;
            double r = _rng.NextDouble() * total;
            for (int a = 0; a < CombatMemory.Actions; a++)
            {
                r -= Math.Max(0f, _w[a]);
                if (r < 0) return (CombatAction)a;
            }
            return CombatAction.Quick;
        }

        /// <summary>Chiêu hệ nào (ô 0..2) trong những chiêu đã mở: chiêu mở sau (mạnh hơn) hay được chọn hơn 1 chút.</summary>
        private int PickSpecial(Fighter me)
        {
            float total = 0f;
            for (int slot = 0; slot < 3; slot++)
                if (me.Specs[(int)SlotMove(slot)] != null) total += 1f + 0.25f * slot;
            if (total <= 0f) return 0;
            double r = _rng.NextDouble() * total;
            for (int slot = 0; slot < 3; slot++)
            {
                if (me.Specs[(int)SlotMove(slot)] == null) continue;
                r -= 1f + 0.25f * slot;
                if (r < 0) return slot;
            }
            return 0;
        }

        private static MoveKind SlotMove(int slot) => slot == 0 ? MoveKind.Special : slot == 1 ? MoveKind.Special2 : MoveKind.Special3;

        /// <summary>Rảnh tay bao lâu thì ra đòn kế: nhịp chờ của bạn (bé học dần) × hăng hái theo chiến thuật × lười.</summary>
        private float Gap()
        {
            float learned = _c.NoviceWait + (_m.Gap - _c.NoviceWait) * _experience;
            float g = learned * (1.4f - 0.8f * _plan.Aggression) * (0.85f + 0.3f * _lazy) * (0.7f + 0.6f * (float)_rng.NextDouble());
            return CombatSituations.Clamp(g, 0f, 2.5f);
        }
    }
}
