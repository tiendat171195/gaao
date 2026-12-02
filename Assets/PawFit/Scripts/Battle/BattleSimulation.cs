using System;
using System.Collections.Generic;
using PawFit.Core;
using PawFit.Pet;

namespace PawFit.Battle
{
    /// <summary>
    /// Đòn đánh: Quick = cắn (chạm), Heavy = húc (giữ rồi thả, hất tung, bắt được đối thủ đang nhảy), Special / Special2 / Special3 =
    /// chiêu hệ mở lúc Child / Teen / Adult (vẽ hình), Ultimate = Tuyệt chiêu (vẽ hình, cần đầy Nộ), Dive = bổ xuống từ trên cao
    /// (đang nhảy vuốt xuống, phá thế đỡ). Phase 16 thêm Dive / Special2 / Special3 sau 4 đòn cũ (số cũ giữ nguyên).
    /// </summary>
    public enum MoveKind { Quick = 0, Heavy = 1, Special = 2, Ultimate = 3, Dive = 4, Special2 = 5, Special3 = 6 }

    /// <summary>Đòn có tên (combo, Phase 16): nối đúng thứ tự thì đòn cuối mạnh hơn hẳn + chữ to trên màn.</summary>
    public enum Signature
    {
        None = 0,

        /// <summary>Nhảy → bổ xuống trúng → đánh tiếp ngay (cắn / húc).</summary>
        Meteor = 1,

        /// <summary>Né đẹp (né sát lúc đòn tới) → đánh trả ngay: chắc chắn chí mạng.</summary>
        Riposte = 2,

        /// <summary>3 lần cắn trúng liên tiếp: lần thứ 3 mạnh hơn + hất văng.</summary>
        Flurry = 3,

        /// <summary>Húc gồng đủ lực: phá thế đỡ.</summary>
        Crush = 4,
    }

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
        /// ×2,65 => 2 bên ngang sức đấu khoảng 25–30 giây: đủ dài để nối combo, tích Nộ, lật kèo, mà nhịp ra đòn vẫn nhanh
        /// (Phase 16 thêm đòn có tên nên trận nhanh hơn: nâng từ ×2,5).
        /// </summary>
        public float HpScale = 2.65f;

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

        // ---- Phase 16: nhảy, né, bổ xuống, combo có tên ----

        /// <summary>Nhảy (vuốt lên): ở trên không bấy nhiêu giây (đòn dưới đất trượt qua chân); nhảy xong chờ bấy nhiêu giây mới nhảy lại; chạm đất khựng 1 chút.</summary>
        public float JumpSeconds = 0.6f;
        public float JumpCooldownSeconds = 1f;
        public float LandLagSeconds = 0.08f;

        /// <summary>Né sang bên (vuốt ngang): né được mọi đòn trong bấy nhiêu giây (trừ Tuyệt chiêu + chiêu cuốn hút); né xong chờ bấy nhiêu giây.</summary>
        public float DodgeSeconds = 0.32f;
        public float DodgeCooldownSeconds = 0.9f;

        /// <summary>Né đẹp: đòn tới trong bấy nhiêu giây đầu của cú né => đánh trả ngay được, đòn kế ×CounterBoostFactor + chắc chí mạng; kẻ đánh hụt bị hở.</summary>
        public float PerfectDodgeSeconds = 0.18f;
        public float CounterBoostSeconds = 1f;
        public float CounterBoostFactor = 1.5f;
        public float WhiffOpenSeconds = 0.35f;

        /// <summary>Bổ xuống (đang nhảy vuốt xuống): lấy đà rất ngắn, sức ×DivePower, phá thế đỡ.</summary>
        public float DiveWindupSeconds = 0.12f;
        public float DivePower = 1.5f;

        /// <summary>Húc trúng đối thủ đang nhảy: ×AntiAirFactor + kéo xuống đất (khựng KnockDownSeconds giây).</summary>
        public float AntiAirFactor = 1.25f;
        public float KnockDownSeconds = 0.3f;

        /// <summary>Sao băng: bổ xuống trúng rồi đánh tiếp trong bấy nhiêu giây => đòn đó ×MeteorFactor + hất văng.</summary>
        public float MeteorSeconds = 0.8f;
        public float MeteorFactor = 1.6f;

        /// <summary>Liên hoàn trảo: cắn trúng FlurryHits lần liên tiếp => lần cuối ×FlurryFactor + hất văng.</summary>
        public int FlurryHits = 3;
        public float FlurryFactor = 1.3f;

        /// <summary>Bổ núi: húc gồng đủ (hệ số vuốt ≥ CrushQuality) phá thế đỡ.</summary>
        public float CrushQuality = 1.25f;

        // ---- Phase 19: tốc độ có giá trị thật ----

        /// <summary>
        /// Nhanh hơn đối thủ thì hồi chiêu đánh / đỡ / nhảy / né nhanh hơn: hệ số = (SPD mình / SPD đối thủ) ^ SpeedPower, kẹp trong
        /// [SpeedMin, SpeedMax]. 2 bên SPD bằng nhau = 1 (như cũ). 0 = tắt (SPD chỉ quyết định ai ra đòn trước, như trước Phase 19).
        /// </summary>
        public float SpeedPower = 0.4f;
        public float SpeedMin = 0.85f, SpeedMax = 1.18f;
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

        /// <summary>
        /// Phase 16: Jumped / Landed (Index 1 = bổ xuống tới đất, 2 = bị húc kéo xuống) / Dodged (Dir = hướng né) = bên đó nhảy / chạm đất / né.
        /// Missed = đòn của bên Side trượt (Index 0 = bị né, 1 = bị nhảy qua). PerfectDodge = bên Side né đẹp (đánh trả ngay được).
        /// GuardBroken = đòn của bên Side phá thế đỡ. Named = bên Side vừa ra đòn có tên (Signature).
        /// </summary>
        Jumped, Landed, Dodged, Missed, PerfectDodge, GuardBroken, Named,

        /// <summary>
        /// Phase 19 (đòn theo loài): Afflicted = bên Side vừa dính độc / chảy máu / băng giá (Index = DotKind);
        /// Dot = bên Side mất máu vì độc / chảy máu / băng giá (Damage = máu mất trong ~0,5 giây, Index = DotKind).
        /// Missed Index 2 = đòn của bên Side trượt vì đối thủ (chim) bay vút lên né.
        /// </summary>
        Afflicted, Dot,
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

        /// <summary>Dodged: hướng né (+1 phải, -1 trái). Named: đòn có tên nào.</summary>
        public int Dir;
        public Signature Signature;
    }

    public enum BattleOutcome { Ongoing, Win0, Win1, Draw }

    /// <summary>Trạng thái 1 bên trong trận.</summary>
    public sealed class Fighter
    {
        public FighterStats Stats;
        public float Hp;

        /// <summary>Bộ chiêu (hệ + giai đoạn, Phase 11) + số liệu từng đòn đã tính sẵn (theo MoveKind; null = chưa mở) + thế đỡ.</summary>
        public BattleKit Kit;
        public readonly SkillSpec[] Specs = new SkillSpec[BattleSimulation.MoveCount];
        public GuardSpec Guard;

        /// <summary>Chiêu đang ra (từ lúc lấy đà tới đòn cuối). Chiêu nhiều đòn: Channeling = đang ra các đòn sau, còn ChainLeft đòn.</summary>
        public SkillSpec Active;
        public bool Channeling;
        public int ChainLeft, ChainIndex;
        public float ChainTimer;

        /// <summary>Đang bị đốt (còn bao lâu, mất bao nhiêu máu / giây, do bên nào đốt) — đốt không đỡ được.</summary>
        public float BurnLeft, BurnDps, BurnShown, BurnTimer;
        public int BurnBy;

        /// <summary>Phase 19: đặc trưng đánh của loài (null = không theo loài: luật cũ).</summary>
        public CombatTraits Traits;

        /// <summary>Phase 19: độc / chảy máu / băng giá do đòn của loài (tách khỏi đốt của hệ Lửa; cũng không đỡ được).</summary>
        public float DotLeft, DotDps, DotShown, DotTimer;
        public int DotBy;
        public DotKind DotKind;

        /// <summary>Đang bị làm chậm (lấy đà + hồi chiêu ×1,25). Đang có giáp: mỗi đòn chỉ mất ArmorFactor sát thương.</summary>
        public float SlowLeft, ArmorLeft, ArmorFactor = 1f;
        public readonly bool[] Learned = new bool[BattleSimulation.MoveCount];
        public float Cooldown;

        /// <summary>Phase 16: đang ở trên không (còn bao lâu chạm đất) + chờ nhảy lại + khựng lúc chạm đất.</summary>
        public float AirLeft, JumpCooldown, LandLag;

        /// <summary>Đang né sang bên (còn bao lâu, đã né được bao lâu, hướng) + chờ né lại.</summary>
        public float DodgeLeft, DodgeAge, DodgeCooldown;
        public int DodgeDir;

        /// <summary>Vừa né đẹp: còn bao lâu để đánh trả (Phản công). Vừa bổ xuống trúng: còn bao lâu để nối Sao băng. Số lần cắn trúng liên tiếp.</summary>
        public float CounterLeft, MeteorLeft;
        public int QuickChain;

        public bool Airborne => AirLeft > 0f;
        public bool Dodging => DodgeLeft > 0f;

        /// <summary>Phase 19: nhanh hơn đối thủ bao nhiêu lần (hồi chiêu / né / nhảy lại chia cho số này). 1 = ngang nhau.</summary>
        public float Haste = 1f;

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
        /// <summary>Số loại đòn (MoveKind): 4 đòn cũ + bổ xuống + 2 chiêu hệ mới (Phase 16).</summary>
        public const int MoveCount = 7;

        /// <summary>Bị làm chậm: lấy đà + hồi chiêu dài hơn bấy nhiêu lần.</summary>
        public const float SlowFactor = 1.25f;

        /// <summary>Bị hất văng: phải chờ thêm ít nhất bấy nhiêu giây mới ra đòn được.</summary>
        public const float KnockbackDelay = 0.35f;

        /// <summary>Báo máu mất vì bị đốt mỗi bấy nhiêu giây (gộp lại cho đỡ rối chữ).</summary>
        public const float BurnReportSeconds = 0.5f;

        /// <summary>Phase 19: đòn nhanh nhiều nhát (mổ liên hoàn, cào 2 chân, 3 đầu cùng mổ): các nhát cách nhau bấy nhiêu giây.</summary>
        public const float QuickHitGap = 0.07f;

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
            // SPD quyết định ai đánh trước (đã nhân hệ số loài): bên chậm hơn chờ 1 chút mới được ra đòn đầu
            float spd0 = Fighters[0].Stats.Spd, spd1 = Fighters[1].Stats.Spd;
            if (spd0 > spd1) Fighters[1].Cooldown = _cfg.FirstMoveDelaySeconds;
            else if (spd1 > spd0) Fighters[0].Cooldown = _cfg.FirstMoveDelaySeconds;
            Fighters[0].Haste = HasteOf(spd0, spd1);
            Fighters[1].Haste = HasteOf(spd1, spd0);
        }

        /// <summary>Phase 19: hệ số nhanh của bên có SPD `mine` khi đấu bên SPD `theirs`.</summary>
        private float HasteOf(float mine, float theirs)
        {
            if (_cfg.SpeedPower <= 0f || mine <= 0f || theirs <= 0f) return 1f;
            float k = (float)Math.Pow(mine / theirs, _cfg.SpeedPower);
            return Math.Max(_cfg.SpeedMin, Math.Min(_cfg.SpeedMax, k));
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
            SpeciesDef def = kit.SpeciesDef;
            if (def != null)   // Phase 19: hệ số chỉ số của loài (máy gửi chỉ số gốc; máy chủ và 2 máy cùng nhân ở đây nên luôn khớp)
            {
                s.Hp *= def.Stats.Hp;
                s.Atk *= def.Stats.Atk;
                s.Def *= def.Stats.Def;
                s.Spd *= def.Stats.Spd;
            }
            s.Hp *= cfg.HpScale > 0f ? cfg.HpScale : 1f;   // máu trong trận (Stats.Hp cũng đổi theo => %HP đúng)
            var f = new Fighter { Stats = s, Hp = s.Hp, Kit = kit, Traits = def != null ? SpeciesCatalog.CombatOf(def.Id, kit.Variant) : null };
            for (int i = 0; i < MoveCount; i++) f.Learned[i] = learned == null || (i < learned.Length && learned[i]);
            f.Specs[0] = Basic(cfg, MoveKind.Quick, def?.QuickName ?? "Cắn");
            f.Specs[1] = Basic(cfg, MoveKind.Heavy, def?.HeavyName ?? "Húc");
            f.Specs[(int)MoveKind.Dive] = new SkillSpec
            {
                Name = def?.DiveName ?? "Bổ xuống", Windup = cfg.DiveWindupSeconds, Power = cfg.DivePower, GuardBreak = true, Unparryable = true,
            };
            if (f.Traits != null) SpeciesMoves(f, f.Traits);
            if (kit.Element == BattleElement.None)   // không hệ: chiêu V / Z theo số trong BattleConfig (luật cũ), không có chiêu hệ 2 / 3
            {
                f.Specs[2] = kit.HasSpecial ? Basic(cfg, MoveKind.Special, "Chiêu riêng") : null;
                f.Specs[3] = kit.HasUltimate ? Basic(cfg, MoveKind.Ultimate, "Tuyệt chiêu") : null;
            }
            else   // Phase 16: 3 chiêu hệ mở lúc Child / Teen / Adult, mỗi chiêu 1 hình vẽ riêng (SkillGestures). Phase 20: bộ chiêu riêng của dạng Loài × Hệ
            {
                f.Specs[2] = kit.HasSpecial ? FormSkills.Special(kit, 0) : null;
                f.Specs[(int)MoveKind.Special2] = kit.HasSpecial2 ? FormSkills.Special(kit, 1) : null;
                f.Specs[(int)MoveKind.Special3] = kit.HasSpecial3 ? FormSkills.Special(kit, 2) : null;
                f.Specs[3] = FormSkills.Ultimate(kit, kit.UltimateLevel);
            }
            f.Guard = FormSkills.Guard(kit, kit.ElementGuard);
            if (!kit.ElementGuard)   // thế đỡ thường theo BattleConfig
            {
                f.Guard.Seconds = cfg.GuardSeconds;
                f.Guard.ParryWindow = cfg.ParryWindowSeconds;
                f.Guard.BlockFactor = cfg.GuardDamageFactor;
            }
            return f;
        }

        /// <summary>Phase 19: đòn cơ bản theo loài — đòn nhanh nhiều nhát (tổng sức theo loài), đòn mạnh / bổ xuống mạnh hơn theo loài.</summary>
        private static void SpeciesMoves(Fighter f, CombatTraits t)
        {
            SkillSpec quick = f.Specs[(int)MoveKind.Quick];
            int hits = Math.Max(1, Math.Min(4, t.QuickHits));
            quick.Power *= Math.Max(0.1f, t.QuickTotal) / hits;
            quick.Hits = hits;
            quick.HitGap = hits > 1 ? QuickHitGap : 0f;
            f.Specs[(int)MoveKind.Heavy].Power *= Math.Max(0.1f, t.HeavyMul);
            f.Specs[(int)MoveKind.Dive].Power *= Math.Max(0.1f, t.DiveMul);
        }

        /// <summary>Đòn theo số trong BattleConfig (4 ô cũ). Chiêu hệ 2 / 3 dùng số của chiêu riêng, bổ xuống dùng số của húc (chỉ khi tính thử).</summary>
        private static SkillSpec Basic(BattleConfig cfg, MoveKind m, string name)
        {
            int i = m == MoveKind.Special2 || m == MoveKind.Special3 ? (int)MoveKind.Special : m == MoveKind.Dive ? (int)MoveKind.Heavy : (int)m;
            i = Math.Max(0, Math.Min(i, Math.Min(cfg.WindupSeconds.Length, cfg.MoveMultiplier.Length) - 1));
            return new SkillSpec { Name = name, Windup = cfg.WindupSeconds[i], Power = cfg.MoveMultiplier[i] };
        }

        /// <summary>Đòn của 1 kiểu vuốt khi đứng dưới đất (null = không phải đòn đánh: đỡ / nhảy / né / vuốt sai). Skill: xem MoveOf(SwipeResult).</summary>
        public static MoveKind? MoveOf(SwipeKind k)
        {
            switch (k)
            {
                case SwipeKind.Horizontal:
                case SwipeKind.Tap: return MoveKind.Quick;
                case SwipeKind.Up:
                case SwipeKind.Hold: return MoveKind.Heavy;
                case SwipeKind.V: return MoveKind.Special;
                case SwipeKind.Z: return MoveKind.Ultimate;
                default: return null;
            }
        }

        /// <summary>Đòn của 1 thao tác khi đứng dưới đất (vẽ hình: theo ô chiêu trong Direction).</summary>
        public static MoveKind? MoveOf(SwipeResult s)
        {
            if (s.Kind != SwipeKind.Skill) return MoveOf(s.Kind);
            switch (s.Direction)
            {
                case 0: return MoveKind.Special;
                case 1: return MoveKind.Special2;
                case 2: return MoveKind.Special3;
                case 3: return MoveKind.Ultimate;
                default: return null;
            }
        }

        /// <summary>
        /// Thao tác này của bên này ra đòn gì lúc này: đang nhảy thì chạm / giữ / vuốt xuống = bổ xuống, chiêu vẽ hình phải chờ chạm đất.
        /// null = không phải đòn đánh (đỡ, nhảy, né) hoặc không ra được.
        /// </summary>
        public MoveKind? MoveFor(int side, SwipeResult s)
        {
            Fighter f = Fighters[side];
            if (f.Airborne)
            {
                MoveKind? ground = MoveOf(s);
                if (s.Kind == SwipeKind.Down || ground == MoveKind.Quick || ground == MoveKind.Heavy) return MoveKind.Dive;
                return ground;   // chiêu vẽ hình: chạm đất mới ra (bộ đệm giữ lại nếu sắp chạm đất)
            }
            return MoveOf(s);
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
            MoveKind? asked = MoveFor(side, swipe);
            if (asked.HasValue && !IsUnlocked(side, asked.Value))
            {
                Emit(events, BattleEventKind.Locked, side, asked.Value, 0f, false);
                return false;
            }
            if (asked == MoveKind.Ultimate && !UltimateReady(side))
            {
                Emit(events, BattleEventKind.RageLow, side, MoveKind.Ultimate, 0f, false);
                return false;
            }
            if (TryStart(side, swipe, events)) return true;
            if (BusyFor(f, swipe) > _cfg.InputBufferSeconds + 1e-4f) return false;   // còn bận lâu: bỏ qua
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

        /// <summary>Còn bận bao lâu nữa mới làm được thao tác này (để giữ trong bộ đệm nếu sắp rảnh).</summary>
        private float BusyFor(Fighter f, SwipeResult s)
        {
            switch (s.Kind)
            {
                case SwipeKind.Jump: return Math.Max(BusyLeft(f, true), Math.Max(f.JumpCooldown, Math.Max(f.LandLag, f.AirLeft)));
                case SwipeKind.Dodge: return Math.Max(BusyLeft(f, true), Math.Max(f.DodgeCooldown, f.AirLeft));
                case SwipeKind.Down when !f.Airborne: return Math.Max(BusyLeft(f, true), f.LandLag);
            }
            if (f.Airborne && MoveFor(Array.IndexOf(Fighters, f), s) != MoveKind.Dive) return Math.Max(BusyLeft(f, false), f.AirLeft + f.LandLag);
            return Math.Max(BusyLeft(f, false), f.LandLag);
        }

        /// <summary>Làm ngay 1 nét vuốt hợp lệ nếu đang rảnh. Trả false nếu còn bận.</summary>
        private bool TryStart(int side, SwipeResult swipe, List<BattleEvent> events)
        {
            Fighter f = Fighters[side];
            if (!f.CanAct) return false;
            switch (swipe.Kind)
            {
                case SwipeKind.Jump:   // nhảy (Phase 16): được cả lúc đang hồi chiêu đánh; không được lúc vung đòn / đang ở trên không
                    if (f.Airborne || f.JumpCooldown > 0f || f.LandLag > 0f) return false;
                    f.AirLeft = _cfg.JumpSeconds * Math.Max(0.3f, f.Traits?.AirTime ?? 1f);   // thỏ / chim ở trên không lâu hơn
                    f.JumpCooldown = _cfg.JumpCooldownSeconds / f.Haste;
                    f.GuardLeft = 0f;
                    f.DodgeLeft = 0f;
                    f.HasBuffered = false;
                    Emit(events, BattleEventKind.Jumped, side, MoveKind.Quick, 0f, false);
                    return true;
                case SwipeKind.Dodge:   // né sang bên: được cả lúc đang hồi chiêu đánh (né rồi đánh trả)
                    if (f.Airborne || f.DodgeCooldown > 0f) return false;
                    f.DodgeLeft = _cfg.DodgeSeconds;
                    f.DodgeAge = 0f;
                    f.DodgeDir = swipe.Direction < 0 ? -1 : 1;
                    f.DodgeCooldown = _cfg.DodgeCooldownSeconds * Math.Max(0.3f, f.Traits?.DodgeCooldown ?? 1f) / f.Haste;   // mèo / cáo né lại nhanh, rùa chậm
                    f.GuardLeft = 0f;
                    f.HasBuffered = false;
                    Emit(events, BattleEventKind.Dodged, side, MoveKind.Quick, 0f, false, 0, 0, f.DodgeDir);
                    return true;
                case SwipeKind.Down when !f.Airborne:   // đỡ: được cả khi đang hồi chiêu đánh, chỉ không được lúc đang vung đòn
                    if (f.GuardCooldown > 0f || f.LandLag > 0f) return false;
                    f.GuardLeft = f.Guard.Seconds;
                    f.GuardAge = 0f;
                    f.GuardCooldown = Math.Max(f.Guard.Seconds + 0.05f, Math.Max(_cfg.GuardCooldownSeconds, f.Guard.Seconds + 0.1f) / f.Haste);
                    f.HasBuffered = false;
                    Emit(events, BattleEventKind.Guard, side, MoveKind.Quick, 0f, false);
                    return true;
            }
            if (f.Cooldown > 0f || f.LandLag > 0f) return false;   // vừa ra đòn / vừa chạm đất: chưa đánh tiếp được
            MoveKind? asked = MoveFor(side, swipe);
            if (!asked.HasValue) return false;
            MoveKind move = asked.Value;
            if (f.Airborne && move != MoveKind.Dive) return false;   // chiêu vẽ hình: chạm đất mới ra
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
            f.Cooldown = Math.Max(_cfg.CooldownSeconds, spec.Hits > 1 ? spec.Duration + 0.1f : 0f) * slow / f.Haste;   // nhanh hơn đối thủ: ra đòn dày hơn
            if (move == MoveKind.Dive) f.AirLeft = Math.Max(f.AirLeft, f.WindupLeft + _cfg.TickSeconds);   // ở trên không tới lúc bổ xuống
            // đánh trả / nối Sao băng bắt đầu kịp lúc thì giữ cơ hội tới lúc đòn trúng (đòn lấy đà lâu cũng không mất)
            float until = f.WindupLeft + 2f * _cfg.TickSeconds;
            if (f.CounterLeft > 0f) f.CounterLeft = Math.Max(f.CounterLeft, until);
            if (f.MeteorLeft > 0f && (move == MoveKind.Quick || move == MoveKind.Heavy)) f.MeteorLeft = Math.Max(f.MeteorLeft, until);
            f.GuardLeft = 0f;
            f.DodgeLeft = 0f;   // ra đòn thì thôi né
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
                f.JumpCooldown = Math.Max(0f, f.JumpCooldown - dt);
                f.DodgeCooldown = Math.Max(0f, f.DodgeCooldown - dt);
                f.LandLag = Math.Max(0f, f.LandLag - dt);
                f.CounterLeft = Math.Max(0f, f.CounterLeft - dt);
                f.MeteorLeft = Math.Max(0f, f.MeteorLeft - dt);
                if (f.DodgeLeft > 0f)
                {
                    f.DodgeLeft = Math.Max(0f, f.DodgeLeft - dt);
                    f.DodgeAge += dt;
                }
                if (f.ArmorLeft > 0f && (f.ArmorLeft -= dt) <= 0f) f.ArmorFactor = 1f;
                if (f.GuardLeft > 0f)
                {
                    f.GuardLeft = Math.Max(0f, f.GuardLeft - dt);
                    f.GuardAge += dt;
                }
                if (f.ComboLeft > 0f && (f.ComboLeft -= dt) <= 0f) BreakCombo(f);   // quá giờ nối đòn
                if (f.Channeling && f.Open > 0f) f.Channeling = false;   // bị choáng: thôi các đòn sau
            }
            for (int side = 0; side < 2; side++)   // ở trên không: hết giờ thì chạm đất (đang bổ xuống: tới lúc trúng mới chạm đất)
            {
                Fighter f = Fighters[side];
                if (f.AirLeft <= 0f) continue;
                f.AirLeft -= dt;
                if (f.AirLeft > 0f) continue;
                if (f.WindingUp && f.WindupMove == MoveKind.Dive)
                {
                    f.AirLeft = dt;
                    continue;
                }
                f.AirLeft = 0f;
                f.LandLag = _cfg.LandLagSeconds;
                Emit(events, BattleEventKind.Landed, side, MoveKind.Quick, 0f, false);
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
                if (f.BurnLeft > 0f)
                {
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
                if (IsOver || f.DotLeft <= 0f) continue;
                // Phase 19: độc / chảy máu / băng giá của loài — như đốt: mất máu đều, báo gộp mỗi 0,5 giây
                float dd = f.DotDps * Math.Min(dt, f.DotLeft);
                f.DotLeft = Math.Max(0f, f.DotLeft - dt);
                f.Hp -= dd;
                f.DotShown += dd;
                f.DotTimer -= dt;
                if (f.DotTimer <= 0f || f.DotLeft <= 0f || f.Hp <= 0f)
                {
                    Emit(events, BattleEventKind.Dot, side, MoveKind.Quick, f.DotShown, false, 0, (int)f.DotKind);
                    f.DotShown = 0f;
                    f.DotTimer = BurnReportSeconds;
                }
                if (f.DotLeft <= 0f) f.DotDps = 0f;
                CheckKo(f.DotBy, events);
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
            if (move == MoveKind.Dive && firstHit)   // bổ xuống tới đất
            {
                a.AirLeft = 0f;
                a.LandLag = _cfg.LandLagSeconds;
                Emit(events, BattleEventKind.Landed, side, move, 0f, false, 0, 1);
            }
            if (Evades(side, spec, move, events)) return;   // bị né / bị nhảy qua (Phase 16)
            float rageShare = 1f / Math.Max(1, spec.Hits);
            GuardSpec g = d.Guard;
            Signature sig = Signature.None;
            bool crush = move == MoveKind.Heavy && a.WindupQuality >= _cfg.CrushQuality - 1e-4f;
            bool broken = d.GuardLeft > 0f && d.Open <= 0f && (spec.GuardBreak || crush);
            if (broken)   // bổ xuống / húc gồng đủ lực: phá thế đỡ, trúng đủ sát thương
            {
                d.GuardLeft = 0f;
                Emit(events, BattleEventKind.GuardBroken, side, move, 0f, false);
                if (crush) sig = Signature.Crush;
            }
            if (!broken && d.GuardLeft > 0f && d.Open <= 0f)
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
                        d.BurnLeft = 0f;   // ẩn vào bóng tối: lửa đang cháy trên người tắt luôn (độc / chảy máu cũng hết)
                        d.BurnDps = 0f;
                        d.DotLeft = 0f;
                        d.DotDps = 0f;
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
                float blocked = raw * g.BlockFactor * d.ArmorFactor * Math.Max(0f, d.Traits?.GuardTaken ?? 1f);   // Phase 19: mai / da dày chặn tốt hơn
                d.Hp -= blocked;
                Emit(events, BattleEventKind.Blocked, side, move, blocked, false, 0, index);
                GuardEffects(1 - side, spec, move, a.WindupQuality, false, events);
                if (d.Traits != null && d.Traits.GuardReflect > 0f)   // Phase 19: mai gai dội lại 1 phần đòn đã chặn
                {
                    float back = raw * (1f - g.BlockFactor) * d.Traits.GuardReflect;
                    a.Hp -= back;
                    Emit(events, BattleEventKind.Reflected, 1 - side, move, back, false);
                }
                AddRage(1 - side, _cfg.RageOnBlock * rageShare, events);
                CheckKo(side, events);
                CheckKo(1 - side, events);
                return;
            }
            bool crit = _rng.NextDouble() * 100.0 < a.Stats.Crit + spec.CritBonus;
            int combo = firstHit ? NextCombo(a) : KeepCombo(a);   // các đòn sau của chiêu nhiều đòn không đẩy combo lên thêm
            float bonus = 1f;
            bool knock = spec.Knockback;
            if (firstHit)   // đòn có tên (Phase 16)
            {
                if (a.CounterLeft > 0f)   // Phản công: né đẹp rồi đánh trả
                {
                    bonus *= _cfg.CounterBoostFactor;
                    crit = true;
                    a.CounterLeft = 0f;
                    sig = Signature.Riposte;
                }
                else if (a.MeteorLeft > 0f && (move == MoveKind.Quick || move == MoveKind.Heavy))   // Sao băng: bổ xuống rồi đánh tiếp ngay
                {
                    bonus *= _cfg.MeteorFactor;
                    a.MeteorLeft = 0f;
                    knock = true;
                    sig = Signature.Meteor;
                }
                if (move == MoveKind.Quick)   // Liên hoàn trảo: cắn trúng liên tiếp
                {
                    if (++a.QuickChain >= Math.Max(2, _cfg.FlurryHits))
                    {
                        a.QuickChain = 0;
                        bonus *= _cfg.FlurryFactor;
                        knock = true;
                        if (sig == Signature.None) sig = Signature.Flurry;
                    }
                }
                else a.QuickChain = 0;
            }
            bool antiAir = d.Airborne && move == MoveKind.Heavy;   // húc trúng đối thủ đang nhảy
            if (antiAir) bonus *= _cfg.AntiAirFactor;
            float baseHit = HitDamage(side, spec, move, a.WindupQuality);
            float dmg = baseHit * ComboFactor(combo) * (crit ? _cfg.CritMultiplier : 1f) * d.ArmorFactor * bonus;
            d.Hp -= dmg;
            BreakCombo(d);   // bị trúng đòn: mất combo
            Emit(events, BattleEventKind.Hit, side, move, dmg, crit, combo, index);
            if (sig != Signature.None) Emit(events, BattleEventKind.Named, side, move, dmg, crit, combo, index, 0, sig);
            AddRage(side, _cfg.RageOnHit * rageShare, events);
            AddRage(1 - side, _cfg.RageOnHurt * rageShare, events);
            HitEffects(side, spec, move, baseHit, dmg, events);
            SpeciesEffects(side, move, baseHit, spec.Hits, events);
            if (antiAir)   // kéo xuống đất
            {
                d.AirLeft = 0f;
                d.LandLag = Math.Max(d.LandLag, _cfg.KnockDownSeconds);
                Emit(events, BattleEventKind.Landed, 1 - side, move, 0f, false, 0, 2);
            }
            if (move == MoveKind.Dive && firstHit) a.MeteorLeft = _cfg.MeteorSeconds;   // đánh tiếp ngay = Sao băng
            bool armored = (_cfg.UltimateArmor && d.Attacking && d.WindupMove == MoveKind.Ultimate) || (d.Attacking && d.Active != null && d.Active.SuperArmor);
            if ((move != MoveKind.Quick || knock) && d.Attacking && !armored)   // đòn mạnh hất tung => cắt đòn đang vung của đối thủ
            {
                d.WindingUp = false;
                d.Channeling = false;
                Emit(events, BattleEventKind.Interrupted, 1 - side, d.WindupMove, 0f, false);
            }
            if (knock) d.Cooldown = Math.Max(d.Cooldown, KnockbackDelay);
            CheckKo(side, events);
        }

        /// <summary>Đòn chạm tới mà đối thủ đang né sang bên / đang ở trên không (đòn không bắt được trên không): trượt. Né đẹp: được đánh trả.</summary>
        private bool Evades(int side, SkillSpec spec, MoveKind move, List<BattleEvent> events)
        {
            Fighter a = Fighters[side], d = Fighters[1 - side];
            int how;
            if (d.Dodging && move != MoveKind.Ultimate && !spec.Undodgeable) how = 0;
            else if (d.Airborne && !HitsAir(move, spec)) how = 1;
            else if (FlyEvade(d, move, spec)) how = 2;   // Phase 19: chim đang bay vút lên tránh đòn nhanh dưới đất
            else return false;
            a.Channeling = false;   // trượt: thôi các đòn sau
            a.ChainLeft = 0;
            BreakCombo(a);
            Emit(events, BattleEventKind.Missed, side, move, 0f, false, 0, how);
            if (how == 0 && d.DodgeAge <= _cfg.PerfectDodgeSeconds + 1e-4f)
            {
                d.CounterLeft = _cfg.CounterBoostSeconds;
                d.Cooldown = 0f;   // né đẹp: đánh trả được ngay
                a.Open = Math.Max(a.Open, _cfg.WhiffOpenSeconds);
                a.HasBuffered = false;
                Emit(events, BattleEventKind.PerfectDodge, 1 - side, move, 0f, false);
            }
            return true;
        }

        /// <summary>Phase 19: chim (rảnh tay, không bị choáng) có FlyEvade phần trăm bay vút lên tránh đòn nhanh dưới đất.</summary>
        private bool FlyEvade(Fighter d, MoveKind move, SkillSpec spec) =>
            d.Traits != null && d.Traits.FlyEvade > 0f && move == MoveKind.Quick && !spec.HitsAir && !d.Attacking && d.Open <= 0f &&
            _rng.NextDouble() < d.Traits.FlyEvade;

        /// <summary>Đòn bắt được đối thủ đang nhảy: húc (hất lên), Tuyệt chiêu, bổ xuống, chiêu có HitsAir (tia sáng, lốc xoáy...).</summary>
        public static bool HitsAir(MoveKind move, SkillSpec spec) =>
            move == MoveKind.Heavy || move == MoveKind.Ultimate || move == MoveKind.Dive || (spec != null && spec.HitsAir);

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
            if (spec.StunSeconds > 0f) Stun(1 - side, spec.StunSeconds, move, events, spec.StunAs);
            if (spec.AfflictSeconds > 0f && spec.AfflictPerSecond > 0f)   // Phase 20: nanh độc, vuốt băng, vuốt xé chảy máu
                Afflict(1 - side, side, spec.AfflictKind, spec.AfflictSeconds, baseHit * spec.AfflictPerSecond, move, events);
            if (spec.Heal > 0f) Heal(side, a.Stats.Hp * spec.Heal / Math.Max(1, spec.Hits), events);   // Heal = tổng cả chiêu (chiêu nhiều đòn chia đều)
            if (spec.LifeSteal > 0f) Heal(side, dealt * spec.LifeSteal, events);
            if (spec.ArmorSeconds > 0f) Armor(side, spec.ArmorSeconds, spec.ArmorFactor, move, events);
            if (spec.DrainRage && d.Rage > 0f)
            {
                d.Rage = 0f;
                Emit(events, BattleEventKind.RageDrained, 1 - side, move, 0f, false);
            }
        }

        /// <summary>
        /// Phase 19: tác dụng theo loài khi đòn nhanh / đòn mạnh trúng: độc (rắn), chảy máu (mèo / hổ cào, đại bàng móc), băng giá,
        /// choáng (gấu đập, rắn siết, chó húc vai). Tỉ lệ lấy từ <see cref="CombatTraits"/>; tung xúc xắc bằng RNG của trận nên mọi máy khớp nhau.
        /// </summary>
        private void SpeciesEffects(int side, MoveKind move, float baseHit, int hits, List<BattleEvent> events)
        {
            CombatTraits t = Fighters[side].Traits;
            if (t == null || Fighters[1 - side].Hp <= 0f || (move != MoveKind.Quick && move != MoveKind.Heavy)) return;
            float chance = move == MoveKind.Quick ? t.QuickDotChance : t.HeavyDotChance;
            if (chance > 0f && _rng.NextDouble() < chance)
                Afflict(1 - side, side, t.Dot, t.DotSeconds, baseHit * Math.Max(1, hits) * t.DotPerSecond, move, events);
            if (move == MoveKind.Heavy && t.HeavyStunChance > 0f && _rng.NextDouble() < t.HeavyStunChance) Stun(1 - side, t.StunSeconds, move, events);
        }

        /// <summary>
        /// Choáng: không làm gì được `seconds` giây, đòn đang vung / thế đỡ / nét đang giữ bị bỏ.
        /// Phase 20: `look` = choáng trông ra sao (hóa đá, đóng băng, bị siết, chói mắt), gửi trong BattleEvent.Index.
        /// </summary>
        private void Stun(int victim, float seconds, MoveKind move, List<BattleEvent> events, StunLook look = StunLook.Daze)
        {
            Fighter d = Fighters[victim];
            if (d.Hp <= 0f || seconds <= 0f) return;
            d.Open = Math.Max(d.Open, seconds);
            d.WindingUp = false;
            d.Channeling = false;
            d.HasBuffered = false;
            d.GuardLeft = 0f;
            Emit(events, BattleEventKind.Stunned, victim, move, 0f, false, 0, (int)look);
        }

        /// <summary>Độc / chảy máu / băng giá (băng giá: kèm làm chậm); lửa của loài = đốt như hệ Lửa. Dính lại: kéo dài, không cộng dồn.</summary>
        private void Afflict(int victim, int by, DotKind kind, float seconds, float dps, MoveKind move, List<BattleEvent> events)
        {
            if (kind == DotKind.Fire)
            {
                Ignite(victim, by, seconds, dps, events);
                return;
            }
            Fighter f = Fighters[victim];
            if (f.Hp <= 0f || dps <= 0f || seconds <= 0f) return;
            bool fresh = f.DotLeft <= 0f || f.DotKind != kind;
            if (fresh)
            {
                if (f.DotShown > 0f) Emit(events, BattleEventKind.Dot, victim, MoveKind.Quick, f.DotShown, false, 0, (int)f.DotKind);
                f.DotShown = 0f;
                f.DotDps = 0f;
                f.DotLeft = 0f;
                f.DotTimer = BurnReportSeconds;
            }
            f.DotKind = kind;
            f.DotLeft = Math.Max(f.DotLeft, seconds);
            f.DotDps = Math.Max(f.DotDps, dps);
            f.DotBy = by;
            if (kind == DotKind.Frost)
            {
                bool slowFresh = f.SlowLeft <= 0f;
                f.SlowLeft = Math.Max(f.SlowLeft, seconds);
                if (slowFresh) Emit(events, BattleEventKind.Slowed, victim, move, 0f, false);
            }
            if (fresh) Emit(events, BattleEventKind.Afflicted, victim, move, 0f, false, 0, (int)kind);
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
            f.QuickChain = 0;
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

        private void Emit(List<BattleEvent> events, BattleEventKind kind, int side, MoveKind move, float dmg, bool crit, int combo = 0, int index = 0,
                          int dir = 0, Signature sig = Signature.None)
        {
            events?.Add(new BattleEvent
            {
                Kind = kind, Side = side, Move = move, Damage = dmg, Crit = crit, Time = Time, Combo = combo, Index = index, Dir = dir, Signature = sig,
            });
        }
    }
}
