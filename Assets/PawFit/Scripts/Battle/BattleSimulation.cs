using System;
using System.Collections.Generic;
using PawFit.Core;

namespace PawFit.Battle
{
    /// <summary>4 chiêu: ngang = Nhanh, lên = Mạnh (hất tung), V = Chiêu riêng, Z = Tuyệt chiêu (Ultimate, cần đầy Nộ).</summary>
    public enum MoveKind { Quick = 0, Heavy = 1, Special = 2, Ultimate = 3 }

    /// <summary>Chỉ số 1 bên khi đấu (lấy từ PetStats ở View / App, Battle không phụ thuộc Pet).</summary>
    public struct FighterStats
    {
        public float Hp, Atk, Def, Spd;

        /// <summary>Tỉ lệ chí mạng (%).</summary>
        public float Crit;

        public FighterStats(float hp, float atk, float def, float spd, float crit)
        {
            Hp = hp;
            Atk = atk;
            Def = def;
            Spd = spd;
            Crit = crit;
        }
    }

    /// <summary>Số liệu trận đấu — GDD G9 (chỉnh ở đây, không phải sửa code).</summary>
    public sealed class BattleConfig
    {
        /// <summary>PvP 90 giây; hết giờ bên còn nhiều %HP hơn thắng.</summary>
        public float DurationSeconds = 90f;

        /// <summary>Mô phỏng theo bước cố định (30 lần / giây) => mọi máy ra cùng kết quả.</summary>
        public float TickSeconds = 1f / 30f;

        /// <summary>
        /// Máu trong trận = HP của thú × hệ số này (chỉ trong trận; chỉ số ở vườn / lực chiến không đổi).
        /// ×2,5 => 2 bên ngang sức đấu khoảng 25–30 giây: đủ dài để nối combo, tích Nộ, lật kèo, mà nhịp ra đòn vẫn nhanh.
        /// </summary>
        public float HpScale = 2.5f;

        /// <summary>Hồi chiêu sau mỗi đòn (tính từ lúc bắt đầu vung đòn).</summary>
        public float CooldownSeconds = 0.6f;

        /// <summary>Vuốt sai thì bị hở (không làm gì được) bấy nhiêu giây.</summary>
        public float WrongSwipeOpenSeconds = 0.5f;

        /// <summary>
        /// Bộ đệm vuốt: vuốt lúc còn bận (hồi chiêu / đang vung đòn / đang hở) mà chỉ còn ≤ bấy nhiêu giây là rảnh
        /// thì giữ lại, rảnh ra là làm ngay (không bị "nuốt" nét). Nét sau thay nét trước.
        /// Vuốt sai lúc đang bận thì bỏ qua (không phạt, không giữ).
        /// </summary>
        public float InputBufferSeconds = 0.35f;

        /// <summary>Thế đỡ (vuốt xuống) kéo dài bấy nhiêu giây; đỡ trong bấy nhiêu giây cuối trước đòn = phản đòn.</summary>
        public float GuardSeconds = 0.45f;
        public float ParryWindowSeconds = 0.2f;

        /// <summary>Đỡ xong phải chờ bấy nhiêu giây mới đỡ tiếp được (không đỡ liên tục). Đỡ không cần chờ hồi chiêu đánh.</summary>
        public float GuardCooldownSeconds = 0.6f;
        public float GuardDamageFactor = 0.2f;

        /// <summary>Phản đòn: gây ATK × hệ số này lên bên tấn công, bên đó bị hở bấy nhiêu giây.</summary>
        public float CounterAtkFactor = 0.8f;
        public float CounterStunSeconds = 1f;

        public float CritMultiplier = 1.5f;

        /// <summary>Chiêu chưa thuộc (Mode Huấn luyện chưa đủ 10 lần) vẫn dùng được nhưng yếu hơn.</summary>
        public float UnlearnedFactor = 0.8f;

        /// <summary>Bên SPD thấp hơn phải chờ bấy nhiêu giây mới được ra đòn đầu (SPD quyết định ai đánh trước).</summary>
        public float FirstMoveDelaySeconds = 0.3f;

        /// <summary>Hệ số damage + thời gian vung đòn (trước khi trúng) của 4 chiêu.</summary>
        public float[] MoveMultiplier = { 1f, 1.6f, 2.2f, 3.2f };
        public float[] WindupSeconds = { 0.15f, 0.35f, 0.45f, 0.7f };

        /// <summary>
        /// Combo: đòn trúng cách đòn trúng trước ≤ bấy nhiêu giây thì nối combo; mỗi bậc +ComboStep damage, tối đa ComboMaxSteps bậc
        /// (đòn 1 ×1, đòn 2 ×1,1 ... từ đòn 5 ×1,4). Bị trúng đòn, bị đỡ, bị phản đòn hoặc để quá giờ thì mất combo.
        /// Phản đòn cũng tính là 1 đòn trúng của combo (đánh tiếp ngay lúc đối thủ đang choáng).
        /// </summary>
        public float ComboWindowSeconds = 1.2f;
        public float ComboStep = 0.1f;
        public int ComboMaxSteps = 4;

        /// <summary>Thanh Nộ 0..RageMax: đầy mới ra được Tuyệt chiêu (vuốt Z), ra là dùng hết.</summary>
        public float RageMax = 100f;

        /// <summary>Nộ cộng thêm khi: đánh trúng / bị trúng đòn (cả khi bị phản đòn) / đỡ được / phản đòn.</summary>
        public float RageOnHit = 12f;
        public float RageOnHurt = 8f;
        public float RageOnBlock = 8f;
        public float RageOnCounter = 25f;

        /// <summary>false = Tuyệt chiêu không cần Nộ, thanh Nộ không tích (Mode Huấn luyện: học vuốt Z không phải chờ).</summary>
        public bool UltimateNeedsRage = true;

        /// <summary>Tuyệt chiêu không bị đòn Mạnh / Chiêu riêng cắt ngang (vẫn bị đỡ / phản đòn được).</summary>
        public bool UltimateArmor = true;
    }

    /// <summary>
    /// Queued = nét vuốt được giữ trong bộ đệm (sắp ra đòn); RageFull = thanh Nộ vừa đầy;
    /// RageLow = vuốt Z lúc chưa đầy Nộ (không ra đòn, không bị phạt).
    /// Phase 11 (chiêu theo hệ): Locked = vuốt chiêu chưa mở (bé chưa lớn tới); Burn = bị đốt (Damage = máu mất trong ~0,5 giây);
    /// Healed (Damage = máu hồi); Stunned / Slowed / Armored / Evaded / Reflected / RageDrained = tác dụng của chiêu / thế thủ hệ.
    /// Side của các tác dụng = bên nhận tác dụng (bị đốt, được hồi, có giáp...), riêng Reflected = bên dội lại.
    /// </summary>
    public enum BattleEventKind
    {
        AttackStarted, Hit, Blocked, Countered, Interrupted, WrongSwipe, Guard, KO, TimeUp, Queued, RageFull, RageLow,
        Locked, Burn, Healed, Stunned, Slowed, Armored, Evaded, Reflected, RageDrained,
    }

    /// <summary>Chuyện vừa xảy ra trong trận (View chạy hoạt cảnh theo đây).</summary>
    public struct BattleEvent
    {
        public BattleEventKind Kind;

        /// <summary>Bên gây ra sự kiện (0 hoặc 1). Hit / Blocked: bên tấn công. Countered: bên đỡ phản đòn.</summary>
        public int Side;

        public MoveKind Move;
        public float Damage;
        public bool Crit;
        public float Time;

        /// <summary>Hit / Countered: combo của bên gây ra sau đòn này (1 = đòn đầu, từ 2 là đang nối combo).</summary>
        public int Combo;

        /// <summary>Chiêu nhiều đòn (phun lửa, phân thân...): đây là đòn thứ mấy (0 = đòn đầu).</summary>
        public int Index;
    }

    public enum BattleOutcome { Ongoing, Win0, Win1, Draw }

    /// <summary>Trạng thái 1 bên trong trận.</summary>
    public sealed class Fighter
    {
        public FighterStats Stats;
        public float Hp;

        /// <summary>Bộ chiêu (hệ + giai đoạn, Phase 11) + số liệu 4 chiêu đã tính sẵn (0 Nhanh, 1 Mạnh, 2 V, 3 Z; null = chưa mở) + thế đỡ.</summary>
        public BattleKit Kit;
        public readonly SkillSpec[] Specs = new SkillSpec[4];
        public GuardSpec Guard;

        /// <summary>Chiêu đang ra (từ lúc lấy đà tới đòn cuối). Chiêu nhiều đòn: Channeling = đang ra các đòn sau, còn ChainLeft đòn.</summary>
        public SkillSpec Active;
        public bool Channeling;
        public int ChainLeft, ChainIndex;
        public float ChainTimer;

        /// <summary>Đang bị đốt (còn bao lâu, mất bao nhiêu máu / giây, do bên nào đốt) — đốt không đỡ được.</summary>
        public float BurnLeft, BurnDps, BurnShown, BurnTimer;
        public int BurnBy;

        /// <summary>Đang bị làm chậm (lấy đà + hồi chiêu ×1,25). Đang có giáp: mỗi đòn chỉ mất ArmorFactor sát thương.</summary>
        public float SlowLeft, ArmorLeft, ArmorFactor = 1f;
        public readonly bool[] Learned = new bool[4];
        public float Cooldown;

        /// <summary>Đang bị hở (vuốt sai / bị phản đòn): không ra đòn, không đỡ.</summary>
        public float Open;

        public float GuardLeft;
        public float GuardAge;
        public float GuardCooldown;

        public bool WindingUp;
        public MoveKind WindupMove;
        public float WindupQuality;
        public float WindupLeft;

        /// <summary>Thanh Nộ 0..RageMax (đầy = vuốt Z ra Tuyệt chiêu được).</summary>
        public float Rage;

        /// <summary>Số đòn trúng liên tiếp + còn bao lâu để nối đòn kế (hết giờ = mất combo).</summary>
        public int Combo;
        public float ComboLeft;

        /// <summary>Nét vuốt đang giữ trong bộ đệm (rảnh ra là làm) + còn giữ bao lâu.</summary>
        public bool HasBuffered;
        public SwipeResult Buffered;
        public float BufferLeft;

        public float HpPercent => Stats.Hp > 0 ? Math.Max(0f, Hp) / Stats.Hp : 0f;
        public bool CanAct => Open <= 0f && !WindingUp && !Channeling && Hp > 0f;

        /// <summary>Đang ra chiêu (lấy đà hoặc đang ra các đòn sau của chiêu nhiều đòn).</summary>
        public bool Attacking => WindingUp || Channeling;
    }

    /// <summary>
    /// Mô phỏng trận đấu (C# thuần, có seed => chạy lại ra đúng kết quả; máy chủ PvP chạy đúng code này):
    /// vuốt -> vung đòn -> trúng / bị đỡ / bị phản đòn; hồi chiêu 0,6s; vuốt lúc còn bận thì giữ lại (bộ đệm 0,35s);
    /// vuốt sai hở 0,5s; trúng liên tiếp thành combo (+10% mỗi bậc); Tuyệt chiêu cần đầy Nộ; hết 90 giây so %HP.
    /// Damage = ATK × sức chiêu × hệ số vuốt × hệ số combo × 100 / (100 + DEF); chí mạng ×1.5 (G9).
    /// Phase 11: mỗi bên mang 1 <see cref="BattleKit"/> (hệ + giai đoạn): chiêu V / Z mở theo tiến hóa, chiêu V / Z / thế đỡ
    /// mang tác dụng của hệ (đốt, làm chậm, choáng, giáp, hồi máu, hút máu, xuyên giáp, nhiều đòn...). Không truyền bộ chiêu
    /// thì dùng <see cref="BattleKit.Classic"/> = đúng luật cũ.
    /// </summary>
    public sealed class BattleSimulation
    {
        /// <summary>Bị làm chậm: lấy đà + hồi chiêu dài hơn bấy nhiêu lần.</summary>
        public const float SlowFactor = 1.25f;

        /// <summary>Bị hất văng: phải chờ thêm ít nhất bấy nhiêu giây mới ra đòn được.</summary>
        public const float KnockbackDelay = 0.35f;

        /// <summary>Báo máu mất vì bị đốt mỗi bấy nhiêu giây (gộp lại cho đỡ rối chữ).</summary>
        public const float BurnReportSeconds = 0.5f;

        private readonly BattleConfig _cfg;
        private readonly IRandom _rng;
        private readonly int _tieFirst;

        /// <param name="tieFirst">
        /// 2 bên SPD bằng nhau mà đòn trúng cùng 1 bước thì bên này tính trước. Mặc định bên 0.
        /// PvP qua máy chủ: máy nào cũng đứng bên 0 trên màn hình của mình, nên máy của bên 1 (theo máy chủ) đặt 1
        /// để thứ tự tính giống hệt máy chủ.
        /// </param>
        /// <param name="kitA">Bộ chiêu bên 0 / bên 1 (Phase 11). null = <see cref="BattleKit.Classic"/> (luật cũ, không hệ, mở hết).</param>
        public BattleSimulation(FighterStats a, FighterStats b, BattleConfig cfg = null, ulong seed = 1,
                                bool[] learnedA = null, bool[] learnedB = null, int tieFirst = 0,
                                BattleKit? kitA = null, BattleKit? kitB = null)
        {
            _cfg = cfg ?? new BattleConfig();
            _rng = new SeededRandom(seed, 91UL);
            _tieFirst = tieFirst == 1 ? 1 : 0;
            Fighters = new[]
            {
                NewFighter(a, learnedA, kitA ?? BattleKit.Classic, _cfg),
                NewFighter(b, learnedB, kitB ?? BattleKit.Classic, _cfg),
            };
            // SPD quyết định ai đánh trước: bên chậm hơn chờ 1 chút mới được ra đòn đầu
            if (a.Spd > b.Spd) Fighters[1].Cooldown = _cfg.FirstMoveDelaySeconds;
            else if (b.Spd > a.Spd) Fighters[0].Cooldown = _cfg.FirstMoveDelaySeconds;
        }

        public BattleConfig Config => _cfg;
        public Fighter[] Fighters { get; }
        public float Time { get; private set; }
        public float TimeLeft => Math.Max(0f, _cfg.DurationSeconds - Time);
        public BattleOutcome Outcome { get; private set; } = BattleOutcome.Ongoing;
        public bool IsOver => Outcome != BattleOutcome.Ongoing;

        public BattleKit KitOf(int side) => Fighters[side].Kit;

        /// <summary>Số liệu chiêu `move` của bên này (null = chưa mở).</summary>
        public SkillSpec SpecOf(int side, MoveKind move) => Fighters[side].Specs[(int)move];

        private static Fighter NewFighter(FighterStats s, bool[] learned, BattleKit kit, BattleConfig cfg)
        {
            s.Hp *= cfg.HpScale > 0f ? cfg.HpScale : 1f;   // máu trong trận (Stats.Hp cũng đổi theo => %HP đúng)
            var f = new Fighter { Stats = s, Hp = s.Hp, Kit = kit };
            for (int i = 0; i < 4; i++) f.Learned[i] = learned == null || (i < learned.Length && learned[i]);
            f.Specs[0] = Basic(cfg, MoveKind.Quick, "Cắn");
            f.Specs[1] = Basic(cfg, MoveKind.Heavy, "Húc");
            if (kit.Element == BattleElement.None)   // không hệ: chiêu V / Z theo số trong BattleConfig (luật cũ)
            {
                f.Specs[2] = kit.HasSpecial ? Basic(cfg, MoveKind.Special, "Chiêu riêng") : null;
                f.Specs[3] = kit.HasUltimate ? Basic(cfg, MoveKind.Ultimate, "Tuyệt chiêu") : null;
            }
            else
            {
                f.Specs[2] = ElementSkills.Special(kit.Element, kit.SpecialLevel);
                f.Specs[3] = ElementSkills.Ultimate(kit.Element, kit.UltimateLevel);
            }
            f.Guard = ElementSkills.Guard(kit.Element, kit.ElementGuard);
            if (!kit.ElementGuard)   // thế đỡ thường theo BattleConfig
            {
                f.Guard.Seconds = cfg.GuardSeconds;
                f.Guard.ParryWindow = cfg.ParryWindowSeconds;
                f.Guard.BlockFactor = cfg.GuardDamageFactor;
            }
            return f;
        }

        private static SkillSpec Basic(BattleConfig cfg, MoveKind m, string name) =>
            new SkillSpec { Name = name, Windup = cfg.WindupSeconds[(int)m], Power = cfg.MoveMultiplier[(int)m] };

        public static MoveKind? MoveOf(SwipeKind k)
        {
            switch (k)
            {
                case SwipeKind.Horizontal: return MoveKind.Quick;
                case SwipeKind.Up: return MoveKind.Heavy;
                case SwipeKind.V: return MoveKind.Special;
                case SwipeKind.Z: return MoveKind.Ultimate;
                default: return null;
            }
        }

        /// <summary>Chiêu này của bên này đã mở chưa (bé đủ lớn chưa).</summary>
        public bool IsUnlocked(int side, MoveKind move) => Fighters[side].Specs[(int)move] != null;

        /// <summary>
        /// 1 bên vuốt. Trả true nếu được nhận: làm ngay, hoặc giữ trong bộ đệm nếu chỉ còn bận ≤ InputBufferSeconds.
        /// Vuốt sai lúc rảnh => hở 0,5 giây. Vuốt xuống => đỡ. Vuốt chiêu chưa mở => không nhận (báo Locked, không phạt).
        /// Vuốt Z lúc chưa đầy Nộ => không nhận (báo RageLow). Còn lại => vung đòn.
        /// </summary>
        public bool Submit(int side, SwipeResult swipe, List<BattleEvent> events = null)
        {
            if (IsOver || side < 0 || side > 1) return false;
            Fighter f = Fighters[side];
            if (f.Hp <= 0f) return false;
            if (!swipe.IsValid)
            {
                if (!f.CanAct || f.Cooldown > 0f) return false;   // đang bận (cả lúc hồi chiêu): vuốt sai không tính (không phạt, không giữ)
                f.Open = _cfg.WrongSwipeOpenSeconds;
                f.HasBuffered = false;
                Emit(events, BattleEventKind.WrongSwipe, side, MoveKind.Quick, 0f, false);
                return true;
            }
            MoveKind? asked = MoveOf(swipe.Kind);
            if (asked.HasValue && !IsUnlocked(side, asked.Value))
            {
                Emit(events, BattleEventKind.Locked, side, asked.Value, 0f, false);
                return false;
            }
            if (swipe.Kind == SwipeKind.Z && !UltimateReady(side))
            {
                Emit(events, BattleEventKind.RageLow, side, MoveKind.Ultimate, 0f, false);
                return false;
            }
            if (TryStart(side, swipe, events)) return true;
            if (BusyLeft(f, swipe.Kind == SwipeKind.Down) > _cfg.InputBufferSeconds + 1e-4f) return false;   // còn bận lâu: bỏ qua
            f.HasBuffered = true;   // sắp rảnh: giữ lại, nét sau thay nét trước
            f.Buffered = swipe;
            f.BufferLeft = _cfg.InputBufferSeconds + _cfg.TickSeconds;
            Emit(events, BattleEventKind.Queued, side, asked ?? MoveKind.Quick, 0f, false);
            return true;
        }

        /// <summary>Thanh Nộ của bên này đủ để ra Tuyệt chiêu chưa (Mode Huấn luyện: luôn đủ).</summary>
        public bool UltimateReady(int side) => !_cfg.UltimateNeedsRage || Fighters[side].Rage >= _cfg.RageMax - 1e-3f;

        /// <summary>Còn bao lâu nữa thì bên này ra đòn được (0 = ngay). View vẽ vạch hồi chiêu theo đây.</summary>
        public float AttackReadyIn(int side) => BusyLeft(Fighters[side], false);

        /// <summary>Còn bận bao lâu nữa mới đánh được (guard = false) / đỡ được (guard = true).</summary>
        private static float BusyLeft(Fighter f, bool guard)
        {
            float busy = Math.Max(f.Open, f.WindingUp ? Math.Max(0f, f.WindupLeft) : 0f);
            if (f.Channeling && f.Active != null) busy = Math.Max(busy, Math.Max(0f, f.ChainTimer) + Math.Max(0, f.ChainLeft - 1) * f.Active.HitGap);
            return Math.Max(busy, guard ? f.GuardCooldown : f.Cooldown);
        }

        /// <summary>Làm ngay 1 nét vuốt hợp lệ nếu đang rảnh. Trả false nếu còn bận.</summary>
        private bool TryStart(int side, SwipeResult swipe, List<BattleEvent> events)
        {
            Fighter f = Fighters[side];
            if (!f.CanAct) return false;
            if (swipe.Kind == SwipeKind.Down)   // đỡ: được cả khi đang hồi chiêu đánh, chỉ không được lúc đang vung đòn
            {
                if (f.GuardCooldown > 0f) return false;
                f.GuardLeft = f.Guard.Seconds;
                f.GuardAge = 0f;
                f.GuardCooldown = Math.Max(_cfg.GuardCooldownSeconds, f.Guard.Seconds + 0.1f);
                f.HasBuffered = false;
                Emit(events, BattleEventKind.Guard, side, MoveKind.Quick, 0f, false);
                return true;
            }
            if (f.Cooldown > 0f) return false;   // vừa ra đòn: chưa đánh tiếp được
            MoveKind move = MoveOf(swipe.Kind).Value;
            SkillSpec spec = f.Specs[(int)move];
            if (spec == null) return false;
            if (move == MoveKind.Ultimate)
            {
                if (!UltimateReady(side)) return false;
                if (_cfg.UltimateNeedsRage) f.Rage = 0f;   // ra Tuyệt chiêu là dùng hết Nộ
            }
            float slow = f.SlowLeft > 0f ? SlowFactor : 1f;
            f.WindingUp = true;
            f.Channeling = false;
            f.Active = spec;
            f.WindupMove = move;
            f.WindupQuality = Math.Max(0.7f, Math.Min(1.3f, swipe.Quality));
            f.WindupLeft = spec.Windup * slow;
            // chiêu nhiều đòn (phun lửa...): hồi chiêu phủ hết các đòn sau
            f.Cooldown = Math.Max(_cfg.CooldownSeconds, spec.Hits > 1 ? spec.Duration + 0.1f : 0f) * slow;
            f.GuardLeft = 0f;
            f.HasBuffered = false;
            Emit(events, BattleEventKind.AttackStarted, side, move, 0f, false);
            return true;
        }

        /// <summary>Chạy 1 bước cố định. Sự kiện trong bước được thêm vào `events`.</summary>
        public void Tick(List<BattleEvent> events = null)
        {
            if (IsOver) return;
            float dt = _cfg.TickSeconds;
            // nét đang giữ: thử lại ngay trước bước, như thể người chơi vừa vuốt (mỗi bên chỉ đổi trạng thái của mình => thứ tự không ảnh hưởng)
            for (int side = 0; side < 2; side++)
            {
                Fighter f = Fighters[side];
                if (!f.HasBuffered || TryStart(side, f.Buffered, events)) continue;
                if ((f.BufferLeft -= dt) <= 0f) f.HasBuffered = false;
            }
            Time += dt;
            foreach (Fighter f in Fighters)
            {
                f.Cooldown = Math.Max(0f, f.Cooldown - dt);
                f.GuardCooldown = Math.Max(0f, f.GuardCooldown - dt);
                f.Open = Math.Max(0f, f.Open - dt);
                f.SlowLeft = Math.Max(0f, f.SlowLeft - dt);
                if (f.ArmorLeft > 0f && (f.ArmorLeft -= dt) <= 0f) f.ArmorFactor = 1f;
                if (f.GuardLeft > 0f)
                {
                    f.GuardLeft = Math.Max(0f, f.GuardLeft - dt);
                    f.GuardAge += dt;
                }
                if (f.ComboLeft > 0f && (f.ComboLeft -= dt) <= 0f) BreakCombo(f);   // quá giờ nối đòn
                if (f.Channeling && f.Open > 0f) f.Channeling = false;   // bị choáng: thôi các đòn sau
            }
            // đòn trúng cùng lúc: bên SPD cao hơn tính trước (có thể hạ gục trước khi đòn kia kịp trúng)
            float s0 = Fighters[0].Stats.Spd, s1 = Fighters[1].Stats.Spd;
            int first = s1 > s0 ? 1 : s0 > s1 ? 0 : _tieFirst;
            Burns(dt, first, events);
            if (IsOver) return;
            for (int k = 0; k < 2 && !IsOver; k++)
            {
                int side = k == 0 ? first : 1 - first;
                Fighter f = Fighters[side];
                if (f.WindingUp)
                {
                    f.WindupLeft -= dt;
                    if (f.WindupLeft <= 0f) Land(side, events);
                }
                else if (f.Channeling)
                {
                    f.ChainTimer -= dt;
                    if (f.ChainTimer <= 0f) Land(side, events);
                }
            }
            if (!IsOver && Time >= _cfg.DurationSeconds - 1e-4f)
            {
                float p0 = Fighters[0].HpPercent, p1 = Fighters[1].HpPercent;
                Outcome = Math.Abs(p0 - p1) < 1e-4f ? BattleOutcome.Draw : (p0 > p1 ? BattleOutcome.Win0 : BattleOutcome.Win1);
                Emit(events, BattleEventKind.TimeUp, p0 >= p1 ? 0 : 1, MoveKind.Quick, 0f, false);
            }
        }

        /// <summary>
        /// Đốt: mất máu đều theo thời gian (không đỡ được), báo gộp mỗi 0,5 giây; cháy hết máu = thua bên đốt.
        /// Tính theo cùng thứ tự với đòn trúng (`first`) để máy chủ và máy đảo bên khớp nhau cả khi 2 bên cùng cháy hết máu 1 lúc.
        /// </summary>
        private void Burns(float dt, int first, List<BattleEvent> events)
        {
            for (int k = 0; k < 2 && !IsOver; k++)
            {
                int side = k == 0 ? first : 1 - first;
                Fighter f = Fighters[side];
                if (f.BurnLeft <= 0f) continue;
                float d = f.BurnDps * Math.Min(dt, f.BurnLeft);
                f.BurnLeft = Math.Max(0f, f.BurnLeft - dt);
                f.Hp -= d;
                f.BurnShown += d;
                f.BurnTimer -= dt;
                if (f.BurnTimer <= 0f || f.BurnLeft <= 0f || f.Hp <= 0f)
                {
                    Emit(events, BattleEventKind.Burn, side, MoveKind.Special, f.BurnShown, false);
                    f.BurnShown = 0f;
                    f.BurnTimer = BurnReportSeconds;
                }
                if (f.BurnLeft <= 0f) f.BurnDps = 0f;
                CheckKo(f.BurnBy, events);
            }
        }

        /// <summary>Tính damage 1 đòn (không chí mạng, chưa nhân giáp) — public để test + hiện số ở Mode Huấn luyện.</summary>
        public float BaseDamage(int attacker, MoveKind move, float quality)
        {
            SkillSpec spec = Fighters[attacker].Specs[(int)move] ?? Basic(_cfg, move, "");
            return HitDamage(attacker, spec, move, quality);
        }

        private float HitDamage(int attacker, SkillSpec spec, MoveKind move, float quality)
        {
            Fighter a = Fighters[attacker], d = Fighters[1 - attacker];
            float learn = a.Learned[(int)move] ? 1f : _cfg.UnlearnedFactor;
            float def = Math.Max(0f, d.Stats.Def) * (1f - Clamp01(spec.Pierce));
            return a.Stats.Atk * spec.Power * quality * learn * 100f / (100f + def);
        }

        /// <summary>Hệ số damage theo combo: đòn thứ n của combo được +ComboStep × (n − 1), tối đa ComboMaxSteps bậc.</summary>
        public float ComboFactor(int combo) => 1f + _cfg.ComboStep * Math.Min(Math.Max(0, combo - 1), Math.Max(0, _cfg.ComboMaxSteps));

        /// <summary>1 đòn của chiêu đang ra trúng tới nơi (đòn đầu khi hết lấy đà, các đòn sau khi đang ra chiêu nhiều đòn).</summary>
        private void Land(int side, List<BattleEvent> events)
        {
            Fighter a = Fighters[side], d = Fighters[1 - side];
            SkillSpec spec = a.Active ?? a.Specs[(int)a.WindupMove];
            MoveKind move = a.WindupMove;
            bool firstHit = a.WindingUp;
            int index = firstHit ? 0 : a.ChainIndex;
            if (firstHit)
            {
                a.WindingUp = false;
                if (spec.Hits > 1)   // chiêu nhiều đòn: còn các đòn sau, cách nhau HitGap
                {
                    a.Channeling = true;
                    a.ChainLeft = spec.Hits - 1;
                    a.ChainIndex = 1;
                    a.ChainTimer = spec.HitGap;
                }
            }
            else
            {
                a.ChainLeft--;
                a.ChainIndex++;
                if (a.ChainLeft <= 0) a.Channeling = false;
                else a.ChainTimer += spec.HitGap;
            }
            float rageShare = 1f / Math.Max(1, spec.Hits);
            GuardSpec g = d.Guard;
            if (d.GuardLeft > 0f && d.Open <= 0f)
            {
                BreakCombo(a);   // bị đỡ / bị phản đòn: mất combo
                bool parry = d.GuardAge <= g.ParryWindow + 1e-4f && !spec.Unparryable;
                if (parry)   // đỡ đúng lúc => phản đòn
                {
                    bool evade = g.EvadeCounter;   // ẩn mình: né hẳn, đòn phản chắc chắn chí mạng
                    float counter = d.Stats.Atk * _cfg.CounterAtkFactor * 100f / (100f + Math.Max(0f, a.Stats.Def)) * (evade ? _cfg.CritMultiplier : 1f);
                    a.Hp -= counter;
                    a.Open = _cfg.CounterStunSeconds;
                    a.Channeling = false;   // bị phản đòn: thôi các đòn sau
                    a.HasBuffered = false;   // bị choáng: bỏ nét đang giữ
                    d.GuardLeft = 0f;
                    int chain = NextCombo(d);   // phản đòn = 1 đòn trúng => đánh tiếp ngay là nối combo
                    if (evade)
                    {
                        d.BurnLeft = 0f;   // ẩn vào bóng tối: lửa đang cháy trên người tắt luôn
                        d.BurnDps = 0f;
                        Emit(events, BattleEventKind.Evaded, 1 - side, move, 0f, false);
                    }
                    Emit(events, BattleEventKind.Countered, 1 - side, move, counter, evade, chain);
                    GuardEffects(1 - side, spec, move, a.WindupQuality, true, events);
                    AddRage(1 - side, _cfg.RageOnCounter, events);
                    AddRage(side, _cfg.RageOnHurt, events);
                    CheckKo(1 - side, events);
                    return;
                }
                float raw = HitDamage(side, spec, move, a.WindupQuality);
                float blocked = raw * g.BlockFactor * d.ArmorFactor;
                d.Hp -= blocked;
                Emit(events, BattleEventKind.Blocked, side, move, blocked, false, 0, index);
                GuardEffects(1 - side, spec, move, a.WindupQuality, false, events);
                AddRage(1 - side, _cfg.RageOnBlock * rageShare, events);
                CheckKo(side, events);
                CheckKo(1 - side, events);
                return;
            }
            bool crit = _rng.NextDouble() * 100.0 < a.Stats.Crit + spec.CritBonus;
            int combo = firstHit ? NextCombo(a) : KeepCombo(a);   // các đòn sau của chiêu nhiều đòn không đẩy combo lên thêm
            float baseHit = HitDamage(side, spec, move, a.WindupQuality);
            float dmg = baseHit * ComboFactor(combo) * (crit ? _cfg.CritMultiplier : 1f) * d.ArmorFactor;
            d.Hp -= dmg;
            BreakCombo(d);   // bị trúng đòn: mất combo
            Emit(events, BattleEventKind.Hit, side, move, dmg, crit, combo, index);
            AddRage(side, _cfg.RageOnHit * rageShare, events);
            AddRage(1 - side, _cfg.RageOnHurt * rageShare, events);
            HitEffects(side, spec, move, baseHit, dmg, events);
            bool armored = (_cfg.UltimateArmor && d.Attacking && d.WindupMove == MoveKind.Ultimate) || (d.Attacking && d.Active != null && d.Active.SuperArmor);
            if ((move != MoveKind.Quick || spec.Knockback) && d.Attacking && !armored)   // đòn mạnh hất tung => cắt đòn đang vung của đối thủ
            {
                d.WindingUp = false;
                d.Channeling = false;
                Emit(events, BattleEventKind.Interrupted, 1 - side, d.WindupMove, 0f, false);
            }
            if (spec.Knockback) d.Cooldown = Math.Max(d.Cooldown, KnockbackDelay);
            CheckKo(side, events);
        }

        /// <summary>Tác dụng kèm theo khi chiêu trúng: đốt, làm chậm, choáng, hồi máu, hút máu, giáp, hút Nộ.</summary>
        private void HitEffects(int side, SkillSpec spec, MoveKind move, float baseHit, float dealt, List<BattleEvent> events)
        {
            Fighter a = Fighters[side], d = Fighters[1 - side];
            if (spec.BurnSeconds > 0f) Ignite(1 - side, side, spec.BurnSeconds, baseHit * spec.BurnPerSecond, events);
            if (spec.SlowSeconds > 0f)
            {
                bool fresh = d.SlowLeft <= 0f;
                d.SlowLeft = Math.Max(d.SlowLeft, spec.SlowSeconds);
                if (fresh) Emit(events, BattleEventKind.Slowed, 1 - side, move, 0f, false);
            }
            if (spec.StunSeconds > 0f && d.Hp > 0f)
            {
                d.Open = Math.Max(d.Open, spec.StunSeconds);
                d.WindingUp = false;
                d.Channeling = false;
                d.HasBuffered = false;
                d.GuardLeft = 0f;
                Emit(events, BattleEventKind.Stunned, 1 - side, move, 0f, false);
            }
            if (spec.Heal > 0f) Heal(side, a.Stats.Hp * spec.Heal, events);
            if (spec.LifeSteal > 0f) Heal(side, dealt * spec.LifeSteal, events);
            if (spec.ArmorSeconds > 0f) Armor(side, spec.ArmorSeconds, spec.ArmorFactor, move, events);
            if (spec.DrainRage && d.Rage > 0f)
            {
                d.Rage = 0f;
                Emit(events, BattleEventKind.RageDrained, 1 - side, move, 0f, false);
            }
        }

        /// <summary>Thế thủ hệ (Teen trở lên) khi đỡ / phản đòn được: đốt kẻ tấn công, hồi máu, dội sát thương, giáp.</summary>
        private void GuardEffects(int defender, SkillSpec spec, MoveKind move, float quality, bool parry, List<BattleEvent> events)
        {
            Fighter d = Fighters[defender];
            GuardSpec g = d.Guard;
            int attacker = 1 - defender;
            if (g.BurnAttackerSeconds > 0f)
            {
                float hit = d.Stats.Atk * 100f / (100f + Math.Max(0f, Fighters[attacker].Stats.Def));
                Ignite(attacker, defender, g.BurnAttackerSeconds, hit * g.BurnPerSecond, events);
            }
            if (g.HealOnBlock > 0f) Heal(defender, d.Stats.Hp * g.HealOnBlock * (parry ? 2f : 1f), events);
            if (g.Reflect > 0f && !parry)
            {
                float back = HitDamage(attacker, spec, move, quality) * g.Reflect;
                Fighters[attacker].Hp -= back;
                Emit(events, BattleEventKind.Reflected, defender, move, back, false);
            }
            if (g.ArmorAfterSeconds > 0f) Armor(defender, g.ArmorAfterSeconds, g.ArmorAfterFactor, move, events);
        }

        private void Ignite(int victim, int by, float seconds, float dps, List<BattleEvent> events)
        {
            Fighter f = Fighters[victim];
            if (f.Hp <= 0f || dps <= 0f) return;
            if (f.BurnLeft <= 0f) f.BurnTimer = BurnReportSeconds;
            f.BurnLeft = Math.Max(f.BurnLeft, seconds);   // đốt lại: kéo dài, không cộng dồn
            f.BurnDps = Math.Max(f.BurnDps, dps);
            f.BurnBy = by;
        }

        private void Heal(int side, float amount, List<BattleEvent> events)
        {
            Fighter f = Fighters[side];
            if (amount <= 0f || f.Hp <= 0f) return;
            float before = f.Hp;
            f.Hp = Math.Min(f.Stats.Hp, f.Hp + amount);
            if (f.Hp > before) Emit(events, BattleEventKind.Healed, side, MoveKind.Quick, f.Hp - before, false);
        }

        private void Armor(int side, float seconds, float factor, MoveKind move, List<BattleEvent> events)
        {
            Fighter f = Fighters[side];
            f.ArmorLeft = Math.Max(f.ArmorLeft, seconds);
            f.ArmorFactor = Math.Min(f.ArmorFactor, Clamp01(factor));
            Emit(events, BattleEventKind.Armored, side, move, 0f, false);
        }

        /// <summary>Thêm 1 đòn vào combo của `f` (hoặc bắt đầu combo mới nếu đã quá giờ). Trả số đòn của combo.</summary>
        private int NextCombo(Fighter f)
        {
            f.Combo = f.ComboLeft > 0f ? f.Combo + 1 : 1;
            f.ComboLeft = _cfg.ComboWindowSeconds;
            return f.Combo;
        }

        /// <summary>Đòn sau của chiêu nhiều đòn: giữ combo hiện tại (không tăng), chỉ gia hạn thời gian nối đòn.</summary>
        private int KeepCombo(Fighter f)
        {
            if (f.Combo <= 0) f.Combo = 1;
            f.ComboLeft = _cfg.ComboWindowSeconds;
            return f.Combo;
        }

        private static void BreakCombo(Fighter f)
        {
            f.Combo = 0;
            f.ComboLeft = 0f;
        }

        private void AddRage(int side, float amount, List<BattleEvent> events)
        {
            if (!_cfg.UltimateNeedsRage || amount <= 0f) return;
            Fighter f = Fighters[side];
            bool wasFull = f.Rage >= _cfg.RageMax - 1e-3f;
            f.Rage = Math.Min(_cfg.RageMax, f.Rage + amount);
            if (!wasFull && f.Rage >= _cfg.RageMax - 1e-3f) Emit(events, BattleEventKind.RageFull, side, MoveKind.Ultimate, 0f, false);
        }

        private void CheckKo(int winner, List<BattleEvent> events)
        {
            if (IsOver) return;
            Fighter loser = Fighters[1 - winner];
            if (loser.Hp > 0f) return;
            loser.Hp = 0f;
            Outcome = winner == 0 ? BattleOutcome.Win0 : BattleOutcome.Win1;
            Emit(events, BattleEventKind.KO, winner, MoveKind.Quick, 0f, false);
        }

        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;

        private void Emit(List<BattleEvent> events, BattleEventKind kind, int side, MoveKind move, float dmg, bool crit, int combo = 0, int index = 0)
        {
            events?.Add(new BattleEvent { Kind = kind, Side = side, Move = move, Damage = dmg, Crit = crit, Time = Time, Combo = combo, Index = index });
        }
    }
}
