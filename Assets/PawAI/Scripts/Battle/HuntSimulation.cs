using System;
using System.Collections.Generic;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Battle
{
    public enum HuntOutcome { None = 0, Won = 1, Lost = 2 }

    /// <summary>Bé đang làm gì: đứng (tự đánh) / chạy / lao tới cắn / cắn / tung chiêu / lướt chém / bị trúng đòn / gục.</summary>
    public enum HunterAction { Idle = 0, Move = 1, Lunge = 2, Bite = 3, Cast = 4, Dash = 5, Hurt = 6, Dead = 7, Pounce = 8, Roll = 9, Path = 10 }

    /// <summary>Đòn của bé trúng kiểu gì (View hiện chữ / màu riêng): khắc hệ, bị kháng, phản đòn sau né đẹp, vồ trúng quái đang hở, trùm đang bị phá thế.</summary>
    [Flags]
    public enum HuntHitTag { None = 0, Weak = 1, Resist = 2, Counter = 4, Open = 8, Stagger = 16, Finisher = 32, Sealed = 64, SealBurst = 128, Storm = 256 }

    /// <summary>Quái đang làm gì: đi tới / lấy đà (vùng đỏ dưới đất) / ra đòn / nghỉ sau đòn (lao húc xong thì choáng) / bị choáng / đang chết / đã biến mất.</summary>
    public enum MonsterPhase { Approach = 0, Windup = 1, Act = 2, Recover = 3, Stunned = 4, Dying = 5, Gone = 6 }

    public enum HuntEventKind
    {
        WaveStart, Spawn,

        /// <summary>Quái bắt đầu lấy đà: vùng đỏ ở <see cref="HuntMonster.Telegraph"/>. Value = MonsterMove.</summary>
        Telegraph,

        /// <summary>Quái ra đòn (cắn / đập đất / lao húc); Value = MonsterMove.</summary>
        Attack,
        Interrupted, Hit, Kill, PetHurt,

        /// <summary>Đòn quái trượt mà bé đứng sát vùng đỏ (né đẹp); Value = MonsterMove (-1 = đạn).</summary>
        Dodged,

        /// <summary>Khiên / giáp đỡ bớt đòn (Amount = phần đỡ được), lá chắn sáng chặn đạn.</summary>
        Shielded,

        /// <summary>Bé tự cắn / tự lao tới / tự bắn đạn hệ.</summary>
        Bite, Lunge, Bolt,

        /// <summary>Bé tung chiêu hệ / bật thế thủ / tung Tuyệt chiêu; Value = HuntLook (thủ: BattleElement).</summary>
        Skill, Defend, Ultimate,

        /// <summary>Chiêu của bé nổ / rơi xuống đất ở (X, Y), bán kính Amount; Value = HuntLook.</summary>
        Strike,

        /// <summary>Đạn bay ra (Value = id đạn) / đạn hết (trúng / ra khỏi bãi).</summary>
        Shot, ShotGone,
        Charge, Summon, Enrage, RageFull,

        /// <summary>Quái đang cháy mất máu (Amount) / bị choáng / bé được hồi máu (Amount).</summary>
        Burn, Stunned, Healed,

        /// <summary>Bấm nút chiêu chưa mở (bé chưa lớn tới); Value = 0 chiêu hệ, 1 thủ, 2 Tuyệt chiêu.</summary>
        Locked,
        Won, Lost,

        /// <summary>Quái vừa hạ rơi hạt giống (Phase 10.3, HuntSession thêm vào): Value = CropKind, Amount = số hạt, (X, Y) = chỗ rơi.</summary>
        Drop,

        // ---------------------------------------------------------------- Phase 24

        /// <summary>Bé bật nút Vồ: nhảy tới quái Monster; Value = HuntLook của đòn vồ (theo loài). Đáp xuống thì có Hit / Strike.</summary>
        Pounce,

        /// <summary>Chuỗi đòn: Value = số nhát khi vừa đạt mốc (10, 20...), 0 = mất chuỗi (bị trúng đòn); Amount = chuỗi trước khi mất.</summary>
        Combo,

        /// <summary>Né đẹp: đòn kế là Phản đòn (chắc chí mạng). Value = MonsterMove đã né (-1 = đạn).</summary>
        CounterReady,

        /// <summary>Trùm / đầu đàn bị phá thế (thanh thế đứng đầy): khựng, ăn đòn đau hơn.</summary>
        Staggered,

        /// <summary>Trùm sang giai đoạn 2 (Value = 1): gầm lên, mở chiêu riêng.</summary>
        BossPhase,

        /// <summary>Trùm nhảy đè / mưa đá rơi xuống ở (X, Y), bán kính Amount; Value = MonsterMove.</summary>
        Slam,

        /// <summary>Quả sáng hiện ra (Value = id quả) / bé hái được quả (Value = số đã hái, Amount = số cần hái).</summary>
        PickupSpawn, Collected,

        /// <summary>Tổ chim bị đánh (Amount = máu mất) / tổ bị phá (thua).</summary>
        WardHurt, WardBroken,

        // ---------------------------------------------------------------- Leo tháp (G53, trận 1vs1)

        /// <summary>Quái con của trùm biến mất (nổ / bị hạ / hết giờ); Value = id quái con. (Quái con hiện ra: Spawn, Value = id.)</summary>
        MinionGone,

        /// <summary>Luật bãi: vùng bãi vừa nổ / gió nổi / sét đánh...; Value = DuelHazard, Amount = bán kính, (X, Y) = chỗ.</summary>
        Hazard,

        /// <summary>Boss bé nhiễm bóng đổi hệ (Chúa Tể Bóng Đêm); Value = BattleElement mới.</summary>
        Shift,

        // ---------------------------------------------------------------- G60 đánh theo tay

        /// <summary>Bé lướt né (X, Y = chỗ bắt đầu); Value = số lần lướt còn lại.</summary>
        Roll,

        /// <summary>Né chuẩn: đòn tới đúng lúc vừa lướt. Săn quái: quái chậm lại; 1vs1: đối thủ hở. Target = bên / quái đã ra đòn.</summary>
        PerfectDodge,

        /// <summary>Đỡ đòn: chạm đúng lúc vùng đỏ lóe vàng, đòn bị hủy + quái choáng. Target = quái / đối thủ bị đỡ.</summary>
        Parry,

        /// <summary>Vẽ ấn chiêu: Value = 2 Hoàn hảo, 1 thường, 0 Tạm (đi cùng Skill / Ultimate cùng bước).</summary>
        Rune,

        /// <summary>G69 (1vs1 + Leo tháp) liên chiêu: vẽ tiếp 1 hình khác; Value = nối được mấy hình (2..), Amount = đòn này mạnh gấp mấy.</summary>
        Chain,

        // ---------------------------------------------------------------- G70 vẽ đường săn

        /// <summary>Bé bắt đầu lao theo đường vừa vẽ; Value = 1 vuốt né, 0 đường thường; Amount = dài bao nhiêu mét.</summary>
        PathRun,

        /// <summary>Lao ngang chém trúng quái Monster (đi cùng Hit): Value = nhát thứ mấy trong nét này.</summary>
        Slash,

        /// <summary>Chạy xong 1 đường chém được từ 2 con: Value = số con; nhát kết nổ sau FinishDelay giây.</summary>
        Sweep,

        /// <summary>Khoanh kín: Value = 0 xoáy cào, 1 chiêu hệ, 2 Tuyệt chiêu; (X, Y) tâm, Amount bán kính vòng (ôm mấy con: Sim.LastRoped).</summary>
        Loop,

        /// <summary>Hái trọn dãy quả trong 1 nét: đầy mực.</summary>
        Trail,

        // ---------------------------------------------------------------- G71 vẽ hình phá ấn, nhịp vẽ, Bão nét

        /// <summary>Ấn vừa hiện trên đầu quái (Value = Shape lớp ngoài, Amount = số lớp).</summary>
        SealOn,

        /// <summary>Vẽ đúng hình, 1 lớp ấn vỡ: Value = Shape vừa vỡ, Amount = còn mấy lớp, Crit = lớp cuối.</summary>
        SealBreak,

        /// <summary>Nét vừa vẽ là 1 hình: Value = Shape, Amount = vỡ mấy ấn, (X, Y) = giữa nét.</summary>
        Drawn,

        /// <summary>Đòn của hình (V nện, ∧ hất, Z sét, @ lốc) nổ ở (X, Y): Value = Shape, Amount = bán kính.</summary>
        ShapeHit,

        /// <summary>Sét nhảy tới quái Monster: Value = thứ mấy.</summary>
        Zap,

        /// <summary>Nhịp vẽ đổi: Value = nhịp mới (0 = mất nhịp), Amount &lt; 0 = tụt vì trúng đòn.</summary>
        Flow,

        /// <summary>Bão nét: đầy thanh / bắt đầu / 1 nhát trong bão (Monster, Value = nhát thứ mấy) / hết bão nổ cả đám (Value = tổng nhát).</summary>
        StormReady, StormStart, StormCut, StormEnd,

        // ---------------------------------------------------------------- G74 chạm để chạy, hồi chiêu của hình

        /// <summary>Chạm bãi: bé chạy tới (X, Y); Monster ≥ 0 = chạm vào con quái đó, chạy tới đánh nó.</summary>
        MoveTo,

        /// <summary>Vẽ ra hình mà hình đó đang hồi (và không phá được ấn nào): Value = Shape, Amount = còn mấy giây.</summary>
        Cooling,
    }

    /// <summary>1 việc vừa xảy ra trong bước mô phỏng (View chạy hoạt cảnh + tiếng theo).</summary>
    public struct HuntEvent
    {
        public HuntEventKind Kind;

        /// <summary>Id quái liên quan (-1 = không có).</summary>
        public int Monster;

        /// <summary>Sát thương (Hit / PetHurt / Burn), máu hồi (Healed), bán kính (Strike).</summary>
        public float Amount;

        public bool Crit;

        /// <summary>Chỗ xảy ra trên bãi (m).</summary>
        public float X, Y;

        /// <summary>Số kèm theo: đợt quái (WaveStart), kiểu đòn (Telegraph / Attack), id đạn (Shot / ShotGone), kiểu chiêu (Skill / Strike).</summary>
        public int Value;

        /// <summary>Hit: khắc hệ / kháng / phản đòn / vồ quái hở / trùm bị phá thế. Burn: Value = DotKind (lửa / độc / chảy máu / băng).</summary>
        public HuntHitTag Tag;
    }

    /// <summary>1 con quái trong trận.</summary>
    public sealed class HuntMonster
    {
        public int Id;
        public MonsterKind Kind;
        public MonsterDef Def;
        public float X, Y;
        public float FaceX = -1f, FaceY;
        public float Hp, MaxHp, Atk, DefStat;
        public MonsterPhase Phase;
        public float PhaseT;
        public float Cooldown;
        public float StunLeft;

        /// <summary>Đòn đang lấy đà / đang ra.</summary>
        public MonsterAttackDef Attack;

        /// <summary>Vùng đỏ của đòn đang lấy đà (có khi HasTelegraph).</summary>
        public HuntZone Telegraph;
        public bool HasTelegraph;

        public bool Enraged;

        /// <summary>Nửa bề ngang thân (m): = Def.Size, quái đầu đàn to hơn.</summary>
        public float Size;

        /// <summary>Quái đầu đàn (to, trâu, có thế đứng) / quái cướp tổ (nhắm vào tổ chim).</summary>
        public bool Elite, Raider;

        /// <summary>Thế đứng (trùm, đầu đàn): đầy thì bị phá thế, khựng StaggerLeft giây.</summary>
        public float Poise, StaggerLeft;
        internal float SinceHit;

        /// <summary>Trùm: 0 = giai đoạn 1, 1 = giai đoạn 2 (mở chiêu riêng); đang gầm (không bị đánh) bao lâu nữa; hồi chiêu riêng.</summary>
        public int BossPhase;
        public float RoarLeft;
        internal float SpecialCd;

        /// <summary>Đang dính sát thương theo thời gian loại gì (View tô màu: lửa / độc / chảy máu).</summary>
        public DotKind DotKind;

        /// <summary>Mưa đá / bào tử: các vòng đỏ thêm (ngoài Telegraph).</summary>
        public readonly List<HuntZone> ExtraZones = new List<HuntZone>();

        public float LeapFromX, LeapFromY, LeapT;

        /// <summary>G70: vừa bị chém ngang, đứng khựng chờ nhát kết còn bao giây; con thêm cho đông (không tính sổ tay).</summary>
        public float CutLeft { get; internal set; }
        public bool Extra;
        internal float FledAt = -1f;

        /// <summary>G71: các lớp ấn còn lại (lớp ngoài trước), lúc đầu có mấy lớp. Còn ấn thì đòn thường gần như không xi nhê.</summary>
        public readonly List<Shape> Seals = new List<Shape>();
        public int SealMax { get; internal set; }

        /// <summary>Ấn hiện lên khi quái đã vào hẳn trong bãi (vẽ sớm hơn thì chưa ăn): người chơi luôn thấy cả đàn nổ ấn chứ không nổ ngoài mép màn.</summary>
        public bool SealShown => Seals.Count > 0 && SealIn <= 0f;
        public Shape Seal => SealShown ? Seals[0] : Shape.None;
        internal int SealStage, StormHits;
        public float SealIn;   // còn bao lâu thì ấn hiện
        internal float StormCd;

        public bool HasPoise => Def.Boss || Elite;

        /// <summary>Quái do trùm gọi ra (Owner = id trùm).</summary>
        public int Owner = -1;

        public float SummonLeft;
        public int ShotsLeft;
        public float ShotT;
        public float ChargeLeft;
        public bool HitThisAttack;
        internal bool WardHit;
        public bool Entered;

        /// <summary>Đang cháy (giây còn lại, máu mất mỗi giây), đang bị chậm, đang bị hố đen hút.</summary>
        public float BurnLeft, BurnDps;
        internal float BurnTick;
        public float SlowLeft;
        internal float PullX, PullY, PullLeft, PullSpeed;
        internal float Strafe = 1f;

        public bool IsAlive => Phase != MonsterPhase.Dying && Phase != MonsterPhase.Gone;
        public float Hp01 => MaxHp > 0f ? Math.Max(0f, Hp) / MaxHp : 0f;
        public bool Flying => Def.Flying > 0f;

        /// <summary>Đang lấy đà: còn bao nhiêu phần (1 → 0) nữa thì ra đòn (View vẽ vùng đỏ đậm dần). -1 nếu không lấy đà.</summary>
        public float WindupLeft01 { get; internal set; } = -1f;

        /// <summary>Lao húc xong đang choáng (dễ đánh).</summary>
        public bool Dizzy => Phase == MonsterPhase.Recover && Attack != null && (Attack.Move == MonsterMove.Charge || Attack.Move == MonsterMove.Leap);
    }

    /// <summary>Viên đạn: của quái (bào tử nấm, sóng đất, mảnh pha lê) bay về phía bé, hoặc của bé (đạn hệ, cầu lửa, bóng nước, đinh thép).</summary>
    public sealed class HuntProjectile
    {
        public int Id;

        /// <summary>Id quái bắn; -1 = đạn của bé.</summary>
        public int Owner;
        public MonsterKind OwnerKind;
        public bool FromHunter;
        public HuntLook Look;
        public float X, Y, VX, VY, Radius;
        public float Power, Atk;
        public float RangeLeft;
        public int PierceLeft;
        public bool Low;
        public bool Alive = true;

        /// <summary>Đạn của quái cướp tổ: trúng tổ chim.</summary>
        public bool AtWard;

        /// <summary>Đạn của bé: chiêu sinh ra nó (tác dụng + bán kính nổ).</summary>
        public HuntSkillDef Skill;

        internal readonly HashSet<int> Hit = new HashSet<int>();
        internal bool NearMiss;
        internal float TargetX, TargetY;
        internal bool Explodes;
    }

    /// <summary>Chiêu của bé sẽ rơi xuống sau 1 lúc (cột sáng, búa thép, thiên thạch, phân thân, phun lửa từng nhịp): View vẽ vùng vàng báo trước.</summary>
    public sealed class HuntStrike
    {
        public HuntZone Zone;
        public float Delay;
        public HuntSkillDef Skill;
        public HuntLook Look;
        public int Index;
        public bool Done;
    }

    /// <summary>Bé khi đi săn.</summary>
    public sealed class Hunter
    {
        public float X, Y;
        public float FaceX, FaceY = 1f;
        public float Hp, MaxHp, Atk, Def, Spd, Crit;
        public HunterAction Action;
        public float ActionT;
        public int Target = -1;

        /// <summary>Cần điều khiển (-1..1): độ dài &lt; StillBelow = đứng yên (tự đánh).</summary>
        public float MoveX, MoveY;

        public float AttackCd, SkillCd, DefendCd;
        public float Rage;
        public float HurtLeft, InvulnLeft;

        /// <summary>Thế thủ hệ đang bật (null = không), còn bao lâu; khiên nước còn bao nhiêu máu.</summary>
        public HuntDefenseDef Buff;
        public float BuffLeft, Shield;
        internal float AuraT;

        /// <summary>Giáp (pháo đài thép): nhận đòn × ArmorFactor trong ArmorLeft giây.</summary>
        public float ArmorLeft, ArmorFactor = 1f;

        /// <summary>Ẩn mình xong: đòn kế chắc chắn chí mạng.</summary>
        public bool NextCrit;

        internal float DashLeft, DashDirX, DashDirY;
        internal HuntSkillDef DashSkill;
        internal readonly HashSet<int> DashHits = new HashSet<int>();
        internal float LungeLeft;
        internal float BiteT = -1f;
        internal int BiteHitsLeft;

        /// <summary>Chuỗi đòn hiện tại / còn bao giây thì đứt / dài nhất trận này.</summary>
        public int Combo;
        public float ComboLeft;
        public int MaxCombo;

        /// <summary>Né đẹp xong: còn bao giây để Phản đòn.</summary>
        public float CounterLeft;

        /// <summary>Nút Vồ: hồi chiêu; đang bay tới quái nào, từ đâu tới đâu.</summary>
        public float PounceCd;
        public int PounceTarget = -1;
        public float PounceFromX, PounceFromY, PounceToX, PounceToY, PounceT, PounceDur;
        public bool PounceLanded;

        /// <summary>G60 lướt né: còn bao giây lướt, đã lướt bao lâu, hướng; đã dùng mấy lần lướt + bao giây nữa hồi 1 lần; cú lướt này đã né chuẩn chưa.</summary>
        public float RollLeft, RollT, RollDirX, RollDirY;
        public int RollSpent;
        public float RollRecharge;
        public bool RollPerfect;

        /// <summary>Phản đòn kế ăn × bấy nhiêu (0 = ×CounterBonus thường; né chuẩn / đỡ đòn thì cao hơn).</summary>
        public float CounterPower;

        /// <summary>Chạm hụt đỡ đòn: còn bao giây chưa đỡ được.</summary>
        public float ParryLock;

        public bool Rolling => Action == HunterAction.Roll && RollLeft > 0f;

        /// <summary>G70: đang lao theo đường vẽ.</summary>
        public bool OnPath => Action == HunterAction.Path;

        public bool CounterReady => CounterLeft > 0f;

        public float Hp01 => MaxHp > 0f ? Math.Max(0f, Hp) / MaxHp : 0f;
        public bool Invisible => Buff != null && Buff.Invisible && BuffLeft > 0f;
        public bool Dashing => Action == HunterAction.Dash;

        /// <summary>Không bị đánh trúng: đang lướt chém, vừa bị trúng đòn, đang ẩn mình.</summary>
        public bool Invulnerable => Action == HunterAction.Dash || Action == HunterAction.Path || (Action == HunterAction.Roll && RollLeft > 0f) || (Action == HunterAction.Pounce && !PounceLanded) || InvulnLeft > 0f || Invisible;
    }

    /// <summary>Quả sáng ở màn hái quả (Phase 24): chạm vào là hái.</summary>
    public sealed class HuntPickup
    {
        public int Id;
        public float X, Y;
        public bool Alive = true;
    }

    /// <summary>
    /// Mô phỏng 1 trận Săn quái kiểu mới (C# thuần, Phase 11.3), bước cố định + seed => cùng lệnh thì cùng kết quả.
    /// Bãi rừng tròn nhìn từ trên xuống, quái đi vào từ mép theo từng đợt. Khác hẳn trận 1-1 PvP:
    ///  * kéo cần điều khiển = bé chạy (né vùng đỏ); thả tay = bé đứng yên TỰ ĐÁNH quái gần nhất
    ///    (Baby: tự lao tới cắn; từ Child: tự bắn đạn hệ, quái sát bên thì cắn);
    ///  * nút chiêu hệ (Child+, cấp 2 từ Adult), nút thủ hệ (Teen+), nút Tuyệt chiêu (Adult+, cần đầy Nộ) — theo hệ của bé;
    ///  * quái lấy đà thì vẽ vùng đỏ dưới đất (vòng / vệt), hết lúc lấy đà mà bé còn trong vùng thì trúng đòn.
    /// Hết các đợt quái = thắng; bé hết máu = thua.
    /// </summary>
    public sealed partial class HuntSimulation
    {
        private enum WaveState { Waiting, Spawning, Fighting, Done }

        private readonly HuntConfig _cfg;
        private readonly HuntPlan _plan;
        private readonly IRandom _rng;
        private readonly List<HuntMonster> _monsters = new List<HuntMonster>();
        private readonly List<HuntProjectile> _shots = new List<HuntProjectile>();
        private readonly List<HuntStrike> _strikes = new List<HuntStrike>();
        private readonly List<HuntPickup> _pickups = new List<HuntPickup>();
        private float _pickupTimer;
        private readonly List<HuntEvent> _events = new List<HuntEvent>();
        private readonly List<HuntEvent> _carry = new List<HuntEvent>();   // việc do lệnh bấm nút giữa 2 bước: đưa vào bước kế
        private bool _stepping;
        private readonly float _cadence;
        private int _nextId = 1;
        private int _wave = -1;
        private WaveState _waveState = WaveState.Waiting;
        private float _waveTimer;
        private int _spawnIdx;
        private float _spawnTimer;

        /// <summary>Chỉnh bộ chiêu theo hệ cho riêng chế độ săn (HuntConfig.GuardShieldMul...). Def là bản mới mỗi lần gọi HuntSkills nên sửa tại chỗ được.</summary>
        private void TuneForHunt()
        {
            BattleElement e = Kit.Element;
            if (SkillDef != null)
            {
                if (Kit.SpecialLevel >= 2) SkillDef.Power *= HuntConfig.At(_cfg.BigSkillPowerMul, e);
                SkillDef.SlowSeconds *= HuntConfig.At(_cfg.SkillSlowMul, e);
            }
            if (UltimateDef != null)
            {
                UltimateDef.Heal *= HuntConfig.At(_cfg.UltimateHealMul, e);
                UltimateDef.Radius *= HuntConfig.At(_cfg.UltimateRadiusMul, e);
            }
            if (DefenseDef != null)
            {
                DefenseDef.ShieldFrac *= HuntConfig.At(_cfg.GuardShieldMul, e);
                DefenseDef.HealFrac *= HuntConfig.At(_cfg.GuardHealMul, e);
            }
        }

        public HuntSimulation(HuntPlan plan, HunterStats stats, ulong seed, HuntConfig cfg = null, BattleKit? kit = null)
        {
            _plan = plan ?? throw new ArgumentNullException(nameof(plan));
            _cfg = cfg ?? new HuntConfig();
            Arena = HuntArena.For(_plan.Region, _cfg.ArenaRadius);
            _rng = new SeededRandom(seed, 21UL);
            Kit = kit ?? new BattleKit(BattleElement.None, 0);
            SkillDef = HuntSkills.Special(Kit);
            DefenseDef = HuntSkills.Defense(Kit);
            UltimateDef = HuntSkills.Ultimate(Kit);
            foreach (HuntSkillDef d in new[] { SkillDef, UltimateDef })
                if (d != null) d.Element = Kit.Element;   // khắc hệ (Phase 24)
            TuneForHunt();
            Melee = HuntSpecies.Melee(Kit);
            PounceDef = HuntSpecies.Pounce(Kit);
            float hp = Math.Max(1f, stats.Hp * _cfg.HunterHpScale);
            Hunter = new Hunter
            {
                X = 0f, Y = -0.5f, Hp = hp, MaxHp = hp, Atk = Math.Max(1f, stats.Atk), Def = Math.Max(0f, stats.Def),
                Spd = Math.Max(1f, stats.Spd), Crit = Math.Max(0f, stats.Crit),
            };
            // SPD cao hơn quái chuẩn của vùng thì tự đánh nhanh hơn chút (và ngược lại), có giới hạn
            float ratio = _plan.RefSpd > 0f ? (float)Math.Pow(_plan.RefSpd / Hunter.Spd, 0.3) : 1f;
            _cadence = Clamp(ratio, 0.75f, 1.3f);
            _waveTimer = _cfg.StartDelay;
            if (_plan.Goal == HuntGoal.Protect)   // tổ chim giữa bãi, bé đứng ngay trước tổ
            {
                HasWard = true;
                WardMaxHp = WardHp = Math.Max(1f, _plan.RefHp * _cfg.WardHp);
                WardY = 0.4f;
                Hunter.Y = -0.9f;
            }
            _pickupTimer = _cfg.StartDelay + 0.5f;
            StartPath();
        }

        public HuntConfig Config => _cfg;
        public HuntPlan Plan => _plan;
        /// <summary>Hình bãi của chương này: mép đi được, vật cản, nước cạn (cảnh vẽ đúng theo đây).</summary>
        public HuntArena Arena { get; }
        public Hunter Hunter { get; }
        public IReadOnlyList<HuntMonster> Monsters => _monsters;
        public IReadOnlyList<HuntProjectile> Projectiles => _shots;

        /// <summary>Chiêu của bé đang chờ rơi xuống (View vẽ vùng vàng).</summary>
        public IReadOnlyList<HuntStrike> Strikes => _strikes;

        /// <summary>Việc xảy ra ở bước vừa chạy (xóa đầu mỗi bước).</summary>
        public IReadOnlyList<HuntEvent> Events => _events;

        /// <summary>Bộ chiêu của bé (hệ + giai đoạn): quyết định đạn tự bắn + 3 nút chiêu.</summary>
        public BattleKit Kit { get; }

        /// <summary>Đòn tự đánh sát bên + nút Vồ theo loài của bé (Phase 24).</summary>
        public HuntMeleeDef Melee { get; }
        public HuntPounceDef PounceDef { get; }

        /// <summary>Màn giữ tổ: có tổ chim, máu tổ, chỗ tổ.</summary>
        public bool HasWard { get; }
        public float WardHp { get; private set; }
        public float WardMaxHp { get; }
        public float WardX { get; }
        public float WardY { get; }
        public float WardHp01 => WardMaxHp > 0f ? Math.Max(0f, WardHp) / WardMaxHp : 0f;
        private bool WardAlive => HasWard && WardHp > 0f;

        /// <summary>Màn hái quả: quả đang có trên bãi, số quả đã hái.</summary>
        public IReadOnlyList<HuntPickup> Pickups => _pickups;
        public int Collected { get; private set; }

        /// <summary>Số lần phản đòn sau né đẹp (điểm Tốc độ thêm).</summary>
        public int Counters { get; private set; }

        /// <summary>%HP tính sao: màn giữ tổ lấy trung bình máu bé + máu tổ.</summary>
        public float ScoreHp01 => HasWard ? (Hunter.Hp01 + WardHp01) * 0.5f : Hunter.Hp01;

        /// <summary>Nút Vồ dùng được: hết hồi + đang rảnh + có quái trong tầm.</summary>
        public bool PounceReady => Hunter.PounceCd <= 0f && Free && Hunter.Action != HunterAction.Pounce && PounceTargetFor() != null;
        public float PounceCooldown01 => PounceDef.Cooldown > 0f ? Math.Max(0f, Hunter.PounceCd) / PounceDef.Cooldown : 0f;

        /// <summary>Quái đang "hở" (choáng, vừa lao húc xong, bị phá thế, quái nhỏ sắp gục): vồ vào ăn ×OpenBonus.</summary>
        public bool IsOpen(HuntMonster m) =>
            m != null && m.IsAlive && m.Entered &&
            (m.Phase == MonsterPhase.Stunned || m.Dizzy || m.StaggerLeft > 0f || (!m.Def.Boss && !m.Elite && m.Hp01 <= _cfg.OpenBelow));

        /// <summary>
        /// Chiêu hệ, thế thủ, Tuyệt chiêu (null = chưa mở). Đòn thường (tự đánh) luôn cận chiến ở mọi dạng: <see cref="Melee"/>;
        /// đạn hệ tự bắn từ Child đã bỏ (Dat 13/12: "mèo mà đánh xa trong PvE nghe không đúng", chỉ chiêu mới được đánh xa).
        /// </summary>
        public HuntSkillDef SkillDef { get; }
        public HuntDefenseDef DefenseDef { get; }
        public HuntSkillDef UltimateDef { get; }

        public float Time { get; private set; }
        public HuntOutcome Outcome { get; private set; }
        public int Kills { get; private set; }

        /// <summary>Số con đã hạ theo loại quái (chỉ số = MonsterKind) — sổ tay quái rừng (Phase 10.3).</summary>
        public int[] KillsByKind { get; } = new int[Enum.GetValues(typeof(MonsterKind)).Length];

        /// <summary>Số lần né sát vùng đỏ / đạn (điểm Tốc độ).</summary>
        public int Dodges { get; private set; }

        /// <summary>Số lần bị trúng đòn.</summary>
        public int Hurts { get; private set; }

        /// <summary>Đợt quái hiện tại (0..), -1 = chưa bắt đầu.</summary>
        public int Wave => _wave;
        public int WaveCount => _plan.Waves.Count;

        public bool RageFull => Hunter.Rage >= _cfg.RageMax - 1e-3f;

        /// <summary>Nút chiêu: đã mở + hết hồi chiêu (thủ: không đang bật; Tuyệt chiêu: đầy Nộ).</summary>
        public bool SkillReady => SkillDef != null && Hunter.SkillCd <= 0f && Free;
        public bool DefendReady => DefenseDef != null && Hunter.DefendCd <= 0f && Hunter.BuffLeft <= 0f && Hunter.Action != HunterAction.Dead;
        public bool UltimateReady => UltimateDef != null && RageFull && Free;

        /// <summary>Hồi chiêu còn bao nhiêu phần (1 = vừa dùng, 0 = dùng được).</summary>
        public float SkillCooldown01 => SkillDef != null && SkillDef.Cooldown > 0f ? Math.Max(0f, Hunter.SkillCd) / SkillCooldownFull : 0f;

        /// <summary>Chiêu hệ hồi trọn mất bao lâu (kiểu vẽ đường hồi lâu hơn, G74).</summary>
        private float SkillCooldownFull => SkillDef.Cooldown * (_path != null ? _path.SkillCooldownMul : 1f);
        public float DefendCooldown01 => DefenseDef != null && DefenseDef.Cooldown > 0f ? Math.Max(0f, Hunter.DefendCd) / DefenseDef.Cooldown : 0f;

        private bool Free => Hunter.Action != HunterAction.Dead && Hunter.Action != HunterAction.Dash && !(Hunter.Action == HunterAction.Pounce && !Hunter.PounceLanded) &&
                             Outcome == HuntOutcome.None;

        public int AliveCount
        {
            get
            {
                int n = 0;
                foreach (HuntMonster m in _monsters)
                    if (m.IsAlive) n++;
                return n;
            }
        }

        public HuntMonster Find(int id)
        {
            foreach (HuntMonster m in _monsters)
                if (m.Id == id) return m;
            return null;
        }

        // ------------------------------------------------------------------ lệnh của người chơi

        /// <summary>Cần điều khiển (View gọi mỗi frame): (0, 0) = đứng yên tự đánh. Dài hơn 1 thì tự thu về 1.</summary>
        public void SetMove(float x, float y)
        {
            float m = (float)Math.Sqrt(x * x + y * y);
            if (m > 1f)
            {
                x /= m;
                y /= m;
            }
            Hunter.MoveX = x;
            Hunter.MoveY = y;
        }

        /// <summary>Nút chiêu hệ. false = chưa mở (báo Locked) / đang hồi chiêu / đang bận.
        /// `rune` = hạng nét vẽ ấn (G60: 2 Hoàn hảo, 1 thường, 0 Tạm; -1 = bấm nút / tự đánh, không có nét vẽ).</summary>
        public bool Skill(int rune = -1) => Skill(rune, false, 0f, 0f);

        /// <summary>Vẽ ấn ở Săn quái (G60): chiêu nhắm quái gần chỗ vẽ nhất (aimX, aimY trên bãi), không phải quái gần bé nhất.</summary>
        public bool Skill(int rune, float aimX, float aimY) => Skill(rune, true, aimX, aimY);

        private bool Skill(int rune, bool aim, float aimX, float aimY)
        {
            if (Outcome != HuntOutcome.None) return false;
            if (SkillDef == null)
            {
                Emit(HuntEventKind.Locked, -1, 0f, false, Hunter.X, Hunter.Y, 0);
                return false;
            }
            if (!SkillReady) return false;
            Hunter.SkillCd = SkillCooldownFull;
            Aim(aim, aimX, aimY);
            Cast(Rune(SkillDef, rune), HuntEventKind.Skill);
            _aim = false;
            return true;
        }

        /// <summary>Nút thủ hệ. false = chưa mở / đang hồi.</summary>
        public bool Defend()
        {
            if (Outcome != HuntOutcome.None) return false;
            if (DefenseDef == null)
            {
                Emit(HuntEventKind.Locked, -1, 0f, false, Hunter.X, Hunter.Y, 1);
                return false;
            }
            if (!DefendReady) return false;
            Hunter h = Hunter;
            HuntDefenseDef d = DefenseDef;
            h.Buff = d;
            h.BuffLeft = d.Seconds;
            h.DefendCd = d.Cooldown;
            h.Shield = d.ShieldFrac * h.MaxHp;
            h.AuraT = 0f;
            if (d.HealFrac > 0f) Heal(d.HealFrac * h.MaxHp);
            if (d.Invisible)   // ẩn mình: quái mất dấu, thôi lấy đà
            {
                h.NextCrit = true;
                foreach (HuntMonster m in _monsters)
                    if (m.IsAlive && m.Phase == MonsterPhase.Windup) CancelWindup(m, 0.4f);
            }
            Emit(HuntEventKind.Defend, -1, 0f, false, h.X, h.Y, (int)Kit.Element);
            return true;
        }

        /// <summary>Nút Tuyệt chiêu (Nộ phải đầy). false = chưa mở / chưa đầy Nộ.</summary>
        public bool Ultimate(int rune = -1) => Ultimate(rune, false, 0f, 0f);

        public bool Ultimate(int rune, float aimX, float aimY) => Ultimate(rune, true, aimX, aimY);

        private bool Ultimate(int rune, bool aim, float aimX, float aimY)
        {
            if (Outcome != HuntOutcome.None) return false;
            if (UltimateDef == null)
            {
                Emit(HuntEventKind.Locked, -1, 0f, false, Hunter.X, Hunter.Y, 2);
                return false;
            }
            if (!UltimateReady) return false;
            Hunter.Rage = 0f;
            Aim(aim, aimX, aimY);
            Cast(Rune(UltimateDef, rune), HuntEventKind.Ultimate);
            _aim = false;
            return true;
        }

        private bool _aim;
        private float _aimX, _aimY;

        private void Aim(bool on, float x, float y)
        {
            _aim = on;
            _aimX = x;
            _aimY = y;
        }

        private HuntSkillDef Rune(HuntSkillDef s, int rune)
        {
            if (rune < 0) return s;
            Emit(HuntEventKind.Rune, -1, 0f, false, Hunter.X, Hunter.Y, rune);
            return HandPlay.Scaled(s, HandPlay.RunePower(rune, _cfg));
        }

        // ------------------------------------------------------------------ G60: lướt né, né chuẩn, đỡ đòn

        /// <summary>Né chuẩn xong: quái chậm lại còn bao giây (Witch Time).</summary>
        public float WitchLeft { get; private set; }

        public int RollsLeft => HandPlay.RollsLeft(Hunter, _cfg);
        public float RollRecharge01 => HandPlay.Recharge01(Hunter, _cfg);
        public int PerfectDodges { get; private set; }
        public int Parries { get; private set; }

        /// <summary>Vuốt nhanh: lướt né theo hướng (x, y) trên bãi. false = hết lần lướt / đang bận.</summary>
        public bool Roll(float x, float y)
        {
            if (Outcome != HuntOutcome.None) return false;
            Hunter h = Hunter;
            float fx = h.X, fy = h.Y;
            if (!HandPlay.StartRoll(h, x, y, _cfg)) return false;
            Emit(HuntEventKind.Roll, -1, 0f, false, fx, fy, RollsLeft);
            return true;
        }

        /// <summary>Người chơi chạm màn (G60): có quái lóe vàng trong tầm thì đỡ đòn, không thì Vồ. (Bot / Tự đánh gọi thẳng <see cref="Pounce"/>.)</summary>
        public bool Tap() => Outcome == HuntOutcome.None && (TryParry() || Pounce());

        /// <summary>Quái đang lóe vàng (chạm lúc này là đỡ được) và đứng trong tầm đỡ.</summary>
        public bool Parryable(HuntMonster m)
        {
            if (m == null || !m.IsAlive || !m.Entered || !HandPlay.ParryFlash(m, _cfg)) return false;
            return Dist(m.X, m.Y, Hunter.X, Hunter.Y) - m.Size - _cfg.HunterSize <= _cfg.ParryReach;
        }

        /// <summary>Chạm: có quái lóe vàng trong tầm thì đỡ đòn. Chạm hụt lúc có quái đang lấy đà = khóa đỡ chút (không spam).</summary>
        private bool TryParry()
        {
            Hunter h = Hunter;
            if (h.Action == HunterAction.Dead || h.ParryLock > 0f) return false;
            HuntMonster best = null;
            bool winding = false;
            foreach (HuntMonster m in _monsters)
            {
                if (!m.IsAlive || m.Phase != MonsterPhase.Windup) continue;
                winding = true;
                if (Parryable(m) && (best == null || m.WindupLeft01 < best.WindupLeft01)) best = m;
            }
            if (best == null)
            {
                if (winding) h.ParryLock = _cfg.ParryLock;
                return false;
            }
            CancelWindup(best, 1f);
            Stun(best, _cfg.ParryStun * (best.HasPoise ? 0.5f : 1f));
            h.InvulnLeft = Math.Max(h.InvulnLeft, 0.3f);
            HandPlay.ArmCounter(h, _cfg, _cfg.ParryCounter);
            Face(h, best.X - h.X, best.Y - h.Y);
            Parries++;
            Dodges++;
            AddRage(_cfg.RageOnParry);
            Emit(HuntEventKind.Parry, best.Id, 0f, false, h.X, h.Y, 0);
            return true;
        }

        /// <summary>Đòn quái tới lúc bé đang lướt: vừa lướt = né chuẩn, lướt lâu rồi = né thường.</summary>
        private void RollEvade(HuntMonster attacker, int move)
        {
            Hunter h = Hunter;
            if (HandPlay.JustRolled(h, _cfg))
            {
                h.RollPerfect = true;
                PerfectDodges++;
                WitchLeft = _cfg.WitchSeconds;
                HandPlay.ArmCounter(h, _cfg, _cfg.PerfectCounter);
                AddRage(_cfg.RageOnPerfect);
                Emit(HuntEventKind.PerfectDodge, attacker != null ? attacker.Id : -1, 0f, false, h.X, h.Y, move);
                Dodges++;
                return;
            }
            if (!h.RollPerfect) Dodged(attacker != null ? attacker.Id : -1, move);
        }

        /// <summary>
        /// Nút Vồ (đòn mạnh riêng của loài, mở từ Baby): nhảy tới quái hở gần nhất trong tầm (không có thì quái gần nhất), lúc bay không bị trúng đòn.
        /// false = đang hồi / đang bận / không có quái trong tầm.
        /// </summary>
        public bool Pounce()
        {
            if (Outcome != HuntOutcome.None || !PounceReady) return false;
            HuntMonster t = PounceTargetFor();
            Hunter h = Hunter;
            float dx = t.X - h.X, dy = t.Y - h.Y, d = (float)Math.Sqrt(dx * dx + dy * dy);
            float ux = d > 1e-4f ? dx / d : h.FaceX, uy = d > 1e-4f ? dy / d : h.FaceY;
            float stop = Math.Max(0f, d - (t.Size + _cfg.HunterSize * 0.8f));
            h.PounceCd = PounceDef.Cooldown;
            h.PounceTarget = t.Id;
            h.PounceFromX = h.X;
            h.PounceFromY = h.Y;
            h.PounceToX = h.X + ux * stop;
            h.PounceToY = h.Y + uy * stop;
            ClampToArena(ref h.PounceToX, ref h.PounceToY, _cfg.HunterSize);
            h.PounceDur = Clamp(stop / _cfg.PounceSpeed, 0.12f, 0.34f);
            h.PounceT = 0f;
            h.PounceLanded = false;
            h.BiteT = -1f;
            h.LungeLeft = 0f;
            Face(h, dx, dy);
            SetAction(HunterAction.Pounce);
            Emit(HuntEventKind.Pounce, t.Id, 0f, false, h.X, h.Y, (int)PounceDef.Look);
            return true;
        }

        /// <summary>Quái sẽ bị vồ: quái hở gần nhất trong tầm, không có thì quái gần nhất trong tầm.</summary>
        private HuntMonster PounceTargetFor()
        {
            Hunter h = Hunter;
            float range = _cfg.PounceRange + PounceDef.ExtraRange;
            HuntMonster best = null, open = null;
            float bd = float.MaxValue, od = float.MaxValue;
            foreach (HuntMonster m in _monsters)
            {
                if (!m.IsAlive || !m.Entered) continue;
                float d = Dist(m.X, m.Y, h.X, h.Y) - m.Size - _cfg.HunterSize;
                if (d > range) continue;
                if (d < bd)
                {
                    bd = d;
                    best = m;
                }
                if (IsOpen(m) && d < od)
                {
                    od = d;
                    open = m;
                }
            }
            return open ?? best;
        }

        // ------------------------------------------------------------------ mỗi bước

        public void Step()
        {
            if (Outcome != HuntOutcome.None) return;
            _events.Clear();
            _events.AddRange(_carry);   // việc của lệnh vừa bấm (tung chiêu, chiêu chưa mở...) để View thấy cùng bước này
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
            Time += dt;
            UpdateWaves(dt);
            if (Outcome != HuntOutcome.None) return;
            UpdatePickups(dt);
            if (Outcome != HuntOutcome.None) return;
            UpdateHunter(dt);
            UpdateStrikes(dt);
            float mdt = dt;   // G60 né chuẩn: quái + đạn quái chậm lại (bé vẫn nhanh)
            if (WitchLeft > 0f)
            {
                WitchLeft = Math.Max(0f, WitchLeft - dt);
                mdt = dt * _cfg.WitchScale;
            }
            if (_path != null) mdt *= PathTick(dt);
            UpdateShots(dt, mdt);
            for (int i = 0; i < _monsters.Count; i++) UpdateMonster(_monsters[i], mdt);   // trùm gọi quái thì danh sách dài thêm: chạy luôn
            Separate();
            _monsters.RemoveAll(m => m.Phase == MonsterPhase.Gone);
            _shots.RemoveAll(s => !s.Alive);
            _strikes.RemoveAll(s => s.Done);
            if (Outcome == HuntOutcome.None && Time >= _cfg.MaxSeconds) Lose();
        }

        // ------------------------------------------------------------------ đợt quái

        private void UpdateWaves(float dt)
        {
            switch (_waveState)
            {
                case WaveState.Waiting:
                    _waveTimer -= dt;
                    if (_waveTimer > 0f) return;
                    _wave++;
                    _spawnIdx = 0;
                    _spawnTimer = 0f;
                    _waveState = WaveState.Spawning;
                    Emit(HuntEventKind.WaveStart, -1, 0f, false, 0f, 0f, _wave);
                    break;
                case WaveState.Spawning:
                    List<HuntSpawn> spawns = _plan.Waves[_wave].Spawns;
                    _spawnTimer -= dt;
                    while (_spawnIdx < spawns.Count && _spawnTimer <= 0f)
                    {
                        if (_path != null && AliveCount >= _path.MaxAlive) return;   // bãi đang chật: con kế đợi ngoài mép
                        HuntSpawn s = spawns[_spawnIdx++];
                        HuntMonster nm = Spawn(s.Kind, s.Side, -1, null, s.Elite);
                        nm.Raider = s.Raider && HasWard;
                        if (_path != null) Place(nm, s);
                        if (_spawnIdx < spawns.Count) _spawnTimer += spawns[_spawnIdx].Delay;
                    }
                    if (_spawnIdx >= spawns.Count) _waveState = WaveState.Fighting;
                    break;
                case WaveState.Fighting:
                    if (_plan.Goal == HuntGoal.Collect)   // hái quả: quái kéo tới mãi (vòng lại các đợt) cho tới khi hái đủ
                    {
                        if (AliveCount > (_path != null ? _path.CollectRefill : _cfg.CollectRefill)) return;
                        _wave = (_wave + 1) % _plan.Waves.Count - 1;
                        _waveState = WaveState.Waiting;
                        _waveTimer = WaveBreak;
                        return;
                    }
                    if (AliveCount > (_path != null && _wave < _plan.Waves.Count - 1 ? _path.NextWaveAt : 0)) return;
                    if (_wave >= _plan.Waves.Count - 1)
                    {
                        _waveState = WaveState.Done;
                        Outcome = HuntOutcome.Won;
                        Emit(HuntEventKind.Won, -1, 0f, false, Hunter.X, Hunter.Y, 0);
                        return;
                    }
                    _waveState = WaveState.Waiting;
                    _waveTimer = WaveBreak;
                    break;
            }
        }

        /// <summary>Quái đi vào từ mép bãi phía `side` (+1 phải, -1 trái), lệch lên / xuống ngẫu nhiên. near = trùm gọi ra cạnh mình.</summary>
        private HuntMonster Spawn(MonsterKind kind, int side, int owner, HuntMonster near, bool elite = false)
        {
            MonsterDef def = MonsterBook.Get(kind);
            float hp = Math.Max(1f, _plan.RefHp * def.Hp * (elite ? _cfg.EliteHp : 1f));
            float size = def.Size * (elite ? _cfg.EliteSize : 1f);
            float x, y;
            bool entered = false;
            if (near != null)
            {
                float a = (float)(_rng.NextDouble() * Math.PI * 2.0);
                x = near.X + (float)Math.Cos(a) * (near.Size + size + 0.4f);
                y = near.Y + (float)Math.Sin(a) * (near.Size + size + 0.4f);
                ClampToArena(ref x, ref y, size, def.Flying <= 0f);
                entered = true;
            }
            else
            {
                float baseAngle = side >= 0 ? 0f : (float)Math.PI;
                float a = baseAngle + (float)((_rng.NextDouble() * 2.0 - 1.0) * 1.2);
                float r = Arena.EdgeAngle(a) + 0.6f + size;
                x = (float)Math.Cos(a) * r;
                y = (float)Math.Sin(a) * r;
            }
            var m = new HuntMonster
            {
                Id = _nextId++, Kind = kind, Def = def, X = x, Y = y, Hp = hp, MaxHp = hp,
                Atk = Math.Max(1f, _plan.RefAtk * def.Atk * (elite ? _cfg.EliteAtk : 1f)), DefStat = Math.Max(0f, _plan.RefDef * def.Def),
                Size = size, Elite = elite,
                Phase = MonsterPhase.Approach, Cooldown = 0.6f + (float)_rng.NextDouble() * 0.7f, Owner = owner,
                SummonLeft = def.SummonEvery * 0.6f, Entered = entered, Strafe = _rng.NextDouble() < 0.5 ? 1f : -1f,
            };
            Face(m, Hunter.X - m.X, Hunter.Y - m.Y);
            _monsters.Add(m);
            Emit(HuntEventKind.Spawn, m.Id, 0f, false, m.X, m.Y, 0);
            return m;
        }

        // ------------------------------------------------------------------ màn hái quả (Phase 24)

        private void UpdatePickups(float dt)
        {
            if (_plan.Goal != HuntGoal.Collect || _wave < 0) return;
            if (_path != null)
            {
                UpdateTrail(dt);
                return;
            }
            Hunter h = Hunter;
            foreach (HuntPickup p in _pickups)
            {
                if (!p.Alive || Dist(p.X, p.Y, h.X, h.Y) > _cfg.PickupReach) continue;
                p.Alive = false;
                Collected++;
                Heal(_cfg.PickupHeal * h.MaxHp);
                Emit(HuntEventKind.Collected, p.Id, _plan.GoalCount, false, p.X, p.Y, Collected);
                if (Collected >= _plan.GoalCount)
                {
                    Win();
                    return;
                }
            }
            _pickups.RemoveAll(p => !p.Alive);
            if (_pickups.Count + Collected >= _plan.GoalCount || _pickups.Count >= _cfg.PickupsAtOnce) return;
            _pickupTimer -= dt;
            if (_pickupTimer > 0f) return;
            _pickupTimer = _cfg.PickupEvery;
            // quả hiện ở chỗ trống, không sát bé (phải chạy tới hái)
            float x = 0f, y = 0f;
            for (int tries = 0; tries < 8; tries++)
            {
                float a = (float)(_rng.NextDouble() * Math.PI * 2.0), r = 1.2f + (float)_rng.NextDouble() * (Arena.MinEdge - 2f);
                x = (float)Math.Cos(a) * r;
                y = (float)Math.Sin(a) * r;
                ClampToArena(ref x, ref y, 0.45f);   // không mọc trong đá / nấm
                if (Dist(x, y, h.X, h.Y) >= 2.6f) break;
            }
            var pk = new HuntPickup { Id = _nextId++, X = x, Y = y };
            _pickups.Add(pk);
            Emit(HuntEventKind.PickupSpawn, -1, 0f, false, x, y, pk.Id);
        }

        private void Win()
        {
            if (Outcome != HuntOutcome.None) return;
            _waveState = WaveState.Done;
            Outcome = HuntOutcome.Won;
            Emit(HuntEventKind.Won, -1, 0f, false, Hunter.X, Hunter.Y, 0);
        }

        // ------------------------------------------------------------------ bé

        private void UpdateHunter(float dt)
        {
            Hunter h = Hunter;
            if (h.Action == HunterAction.Dead) return;
            h.ActionT += dt;
            h.AttackCd -= dt;
            h.SkillCd -= dt;
            h.DefendCd -= dt;
            h.HurtLeft -= dt;
            h.InvulnLeft -= dt;
            h.PounceCd -= dt;
            if (h.CounterLeft > 0f) h.CounterLeft -= dt;
            if (h.ComboLeft > 0f && (h.ComboLeft -= dt) <= 0f) h.Combo = 0;   // lâu không trúng: chuỗi tự hết (không báo mất)
            if (h.ArmorLeft > 0f && (h.ArmorLeft -= dt) <= 0f) h.ArmorFactor = 1f;
            if (h.BuffLeft > 0f)
            {
                h.BuffLeft -= dt;
                if (h.Buff != null && h.Buff.AuraRadius > 0f && (h.AuraT -= dt) <= 0f)   // vòng lửa: đốt quái quanh mình
                {
                    h.AuraT = h.Buff.AuraEvery;
                    var aura = new HuntSkillDef { Look = HuntLook.Fireball, Power = h.Buff.AuraPower, BurnSeconds = h.Buff.AuraBurn, BurnPower = 0.15f, Element = BattleElement.Fire };
                    foreach (HuntMonster m in _monsters)
                        if (m.IsAlive && m.Entered && Dist(m.X, m.Y, h.X, h.Y) <= h.Buff.AuraRadius + m.Size)
                            DamageMonster(m, aura, aura.Power, 0f, false, 0.4f, counter: false);
                }
                if (h.BuffLeft <= 0f)
                {
                    h.Buff = null;
                    h.Shield = 0f;
                }
            }

            HandPlay.Recharge(h, dt, _cfg);
            if (h.Action == HunterAction.Roll)   // G60 lướt né: lao đi, không bị trúng đòn
            {
                HandPlay.StepRoll(h, dt, _cfg);
                ClampToArena(ref h.X, ref h.Y, _cfg.HunterSize);
                return;
            }

            if (_path != null && StepPath(dt)) return;   // G70: đang lao theo đường vẽ / gom đàn / đứng ngắm

            if (h.Action == HunterAction.Pounce)   // vồ: bay tới quái (không bị trúng đòn), đáp xuống thì ra đòn, khựng chút rồi thôi
            {
                UpdatePounce(dt);
                return;
            }

            if (h.Action == HunterAction.Dash)   // lướt chém (vuốt bóng): không bị đánh trúng, chém mọi quái trên đường
            {
                float step = Math.Min(h.DashLeft, h.DashSkill.Speed * dt);
                h.X += h.DashDirX * step;
                h.Y += h.DashDirY * step;
                h.DashLeft -= step;
                ClampToArena(ref h.X, ref h.Y, _cfg.HunterSize);
                foreach (HuntMonster m in _monsters)
                    if (m.IsAlive && m.Entered && !h.DashHits.Contains(m.Id) && Dist(m.X, m.Y, h.X, h.Y) <= m.Size + h.DashSkill.Width * 0.5f + _cfg.HunterSize)
                    {
                        h.DashHits.Add(m.Id);
                        DamageMonster(m, h.DashSkill, h.DashSkill.Power, h.DashSkill.CritBonus, true, 1f);
                    }
                if (h.DashLeft <= 1e-3f) SetAction(HunterAction.Idle);
                return;
            }

            float mx = h.MoveX, my = h.MoveY;
            float stick = (float)Math.Sqrt(mx * mx + my * my);
            bool moving = stick >= _cfg.StillBelow;
            if (moving)   // chạy theo cần điều khiển (thôi lao tới / cắn dở)
            {
                float speed = _cfg.MoveSpeed * (h.Buff != null ? h.Buff.MoveBoost : 1f) * Math.Min(1f, stick) * Arena.SpeedAt(h.X, h.Y);
                h.X += mx / stick * speed * dt;
                h.Y += my / stick * speed * dt;
                ClampToArena(ref h.X, ref h.Y, _cfg.HunterSize);
                h.FaceX = mx / stick;
                h.FaceY = my / stick;
                if (h.Action != HunterAction.Cast || h.ActionT > 0.2f) SetAction(HunterAction.Move);
                h.BiteT = -1f;
                h.LungeLeft = 0f;
                return;
            }
            if (h.Action == HunterAction.Move || (h.Action == HunterAction.Cast && h.ActionT > 0.25f) || (h.Action == HunterAction.Hurt && h.HurtLeft <= 0f))
                SetAction(HunterAction.Idle);
            if (h.HurtLeft > 0f || h.Action == HunterAction.Cast) return;

            // đứng yên: tự đánh quái gần nhất
            HuntMonster t = Prey() ?? Nearest(h.X, h.Y, float.MaxValue);
            h.Target = t != null ? t.Id : -1;
            if (h.BiteT >= 0f)   // đang cắn / cào / mổ (đòn nhanh của loài): trúng sau BiteHitTime, nhiều nhát thì cách nhau chút
            {
                h.BiteT += dt;
                if (h.BiteT >= _cfg.BiteHitTime)
                {
                    h.BiteHitsLeft--;
                    if (t != null && Edge(t) <= _cfg.BiteReach + 0.3f) MeleeHit(t);
                    if (h.BiteHitsLeft > 0) h.BiteT = _cfg.BiteHitTime - 0.1f;
                    else
                    {
                        h.BiteT = -1f;
                        SetAction(HunterAction.Idle);
                    }
                }
                return;
            }
            if (t == null) return;
            Face(h, t.X - h.X, t.Y - h.Y);
            float edge = Edge(t);
            if (h.LungeLeft > 0f)   // lao tới quái (chạy / lướt sóng / vệt chớp / húc thép theo hệ)
            {
                h.LungeLeft -= dt;
                float step = Math.Min(Math.Max(0f, edge - _cfg.BiteReach * 0.6f), DashSpeed * dt);
                h.X += h.FaceX * step;
                h.Y += h.FaceY * step;
                ClampToArena(ref h.X, ref h.Y, _cfg.HunterSize);
                edge = Edge(t);
                if (edge > _cfg.BiteReach && h.LungeLeft > 0f) return;
                h.LungeLeft = 0f;
            }
            if (h.AttackCd > 0f) return;
            if (edge <= _cfg.BiteReach)   // sát bên: cào / cắn (đòn thường luôn cận chiến, Dat 13/12)
            {
                h.AttackCd = _cfg.BiteCooldown * _cadence * Melee.CooldownMul + (Melee.Hits - 1) * 0.1f;
                h.BiteT = 0f;
                h.BiteHitsLeft = Math.Max(1, Melee.Hits);
                SetAction(HunterAction.Bite);
                Emit(HuntEventKind.Bite, t.Id, 0f, false, h.X, h.Y, (int)Melee.Look);
                return;
            }
            if (edge <= DashRange)   // quái trong tầm áp sát: tự lao tới (Bóng tối: tan vào bóng, hiện ngay sau lưng quái)
            {
                float fromX = h.X, fromY = h.Y;
                if (Melee.Dash == HuntDash.Blink && edge > _cfg.BlinkMin)   // ở sát rồi thì chỉ nhích tới như thường
                {
                    float reach = t.Size + _cfg.HunterSize + _cfg.BiteReach * 0.5f;
                    float nx = t.X + h.FaceX * reach, ny = t.Y + h.FaceY * reach;   // đi xuyên qua, hiện phía sau quái
                    ClampToArena(ref nx, ref ny, _cfg.HunterSize);
                    if (Dist(nx, ny, t.X, t.Y) - (t.Size + _cfg.HunterSize) > _cfg.BiteReach)   // sau lưng là vách: hiện phía trước
                    {
                        nx = t.X - h.FaceX * reach;
                        ny = t.Y - h.FaceY * reach;
                        ClampToArena(ref nx, ref ny, _cfg.HunterSize);
                    }
                    h.X = nx;
                    h.Y = ny;
                    Face(h, t.X - h.X, t.Y - h.Y);
                    h.AttackCd = 0.12f;   // hiện ra rồi mới cào
                    Emit(HuntEventKind.Lunge, t.Id, 0f, false, fromX, fromY, (int)Melee.Dash);
                    return;
                }
                h.LungeLeft = Math.Max(_cfg.LungeMaxTime, (DashRange + 0.5f) / DashSpeed);
                SetAction(HunterAction.Lunge);
                Emit(HuntEventKind.Lunge, t.Id, 0f, false, fromX, fromY, (int)Melee.Dash);
            }
        }

        /// <summary>Tầm tự áp sát + tốc độ lao của đòn thường (theo hệ; Baby / chưa có hệ theo HuntConfig).</summary>
        private float DashRange => _path != null && _stay > 0f && _chase < 0 ? _path.StayReach   // vừa chạm để đứng đây: đừng tự lao đi (G74)
            : Math.Max(_path != null ? _path.AutoRange : 0f, Melee.DashRange > 0f ? Melee.DashRange : _cfg.LungeRange);
        private float DashSpeed => Melee.DashSpeed > 0f ? Melee.DashSpeed : _cfg.LungeSpeed;

        /// <summary>1 nhát đòn thường trúng quái sát bên: sức chia đều theo số nhát, thêm hiệu ứng hệ (đốt / chậm / tóe sóng / xuyên giáp / hút máu).</summary>
        private void MeleeHit(HuntMonster t)
        {
            Hunter h = Hunter;
            HuntMeleeDef md = Melee;
            var bite = new HuntSkillDef
            {
                Look = md.Look, Element = md.Element, Power = _cfg.BitePower * md.PowerMul * (_path != null ? _path.AutoPower : 1f), BurnSeconds = md.BurnSeconds, BurnPower = md.BurnPower,
                SlowSeconds = md.SlowSeconds, ArmorPierce = md.ArmorPierce,
            };
            float share = 1f / Math.Max(1, md.Hits);
            float tx = t.X, ty = t.Y;
            float dealt = DamageMonster(t, bite, bite.Power * share, md.CritBonus, true, share, interruptEarly: true);
            if (t.IsAlive && md.DotChance > 0f && _rng.NextDouble() < md.DotChance)
                ApplyDot(t, md.Dot, Damage(_cfg.BitePower * md.PowerMul, h.Atk, t.DefStat) * md.DotPerSecond, md.DotSeconds);
            if (t.IsAlive && md.StunChance > 0f && t.StaggerLeft <= 0f && _rng.NextDouble() < md.StunChance)
                Stun(t, t.Def.Boss || t.Elite ? md.StunSeconds * 0.5f : md.StunSeconds);
            if (md.SplashRadius > 0f)   // Nước: tóe sóng trúng thêm quái đứng sát con bị cào (không làm chậm)
            {
                var splash = new HuntSkillDef { Look = md.Look, Element = md.Element, Power = bite.Power };
                foreach (HuntMonster o in _monsters)
                    if (o != t && o.IsAlive && o.Entered && Dist(o.X, o.Y, tx, ty) <= md.SplashRadius + o.Size)
                        dealt += DamageMonster(o, splash, splash.Power * share * md.SplashShare, 0f, false, share * md.SplashShare, counter: false);
            }
            if (md.LifeSteal > 0f && dealt > 0f) Heal(dealt * md.LifeSteal);
        }

        private void UpdatePounce(float dt)
        {
            Hunter h = Hunter;
            h.PounceT += dt;
            if (!h.PounceLanded)
            {
                float k = Math.Min(1f, h.PounceT / Math.Max(0.01f, h.PounceDur));
                h.X = h.PounceFromX + (h.PounceToX - h.PounceFromX) * k;
                h.Y = h.PounceFromY + (h.PounceToY - h.PounceFromY) * k;
                if (k < 1f) return;
                h.PounceLanded = true;
                h.PounceT = 0f;
                PounceLand();
                return;
            }
            if (h.PounceT >= _cfg.PounceRecover) SetAction(HunterAction.Idle);
        }

        /// <summary>Vồ đáp xuống: trúng con bị vồ (hoặc cả đám quanh chỗ đáp), quái hở ăn ×OpenBonus.</summary>
        private void PounceLand()
        {
            Hunter h = Hunter;
            HuntPounceDef d = PounceDef;
            var s = new HuntSkillDef { Look = d.Look, Power = d.Power, CritBonus = d.CritBonus };
            HuntMonster target = Find(h.PounceTarget);
            if (d.Radius > 0f)
            {
                float cx = h.X + h.FaceX * 0.4f, cy = h.Y + h.FaceY * 0.4f;
                Emit(HuntEventKind.Strike, -1, d.Radius, false, cx, cy, (int)d.Look);
                foreach (HuntMonster m in _monsters)
                    if (m.IsAlive && m.Entered && Dist(m.X, m.Y, cx, cy) <= d.Radius + m.Size)
                        PounceHit(m, s, d, m == target ? 1f : 0.7f);
            }
            else if (target != null && target.IsAlive && Edge(target) <= _cfg.BiteReach + 0.5f)
                PounceHit(target, s, d, 1f);
        }

        private void PounceHit(HuntMonster m, HuntSkillDef s, HuntPounceDef d, float share)
        {
            Hunter h = Hunter;
            bool open = IsOpen(m);
            DamageMonster(m, s, s.Power * share * (open ? _cfg.OpenBonus : 1f), s.CritBonus, true, share, pounce: true, open: open);
            if (!m.IsAlive) return;
            if (d.Knockback > 0f) Push(m, m.X - h.X, m.Y - h.Y, d.Knockback * (m.Def.Boss ? 0.3f : 1f));
            if (d.StunChance > 0f && _rng.NextDouble() < d.StunChance && m.StaggerLeft <= 0f) Stun(m, m.Def.Boss || m.Elite ? d.StunSeconds * 0.5f : d.StunSeconds);
            if (d.DotChance > 0f && _rng.NextDouble() < d.DotChance)
                ApplyDot(m, d.Dot, Damage(d.Power, h.Atk, m.DefStat) * d.DotPerSecond, d.DotSeconds);
        }

        /// <summary>Sát thương theo thời gian theo loài: lửa / độc / chảy máu = mất máu mỗi 0,5 giây; băng = chậm.</summary>
        private void ApplyDot(HuntMonster m, DotKind kind, float dps, float seconds)
        {
            if (!m.IsAlive || seconds <= 0f) return;
            if (kind == DotKind.Frost)
            {
                m.SlowLeft = Math.Max(m.SlowLeft, seconds);
                return;
            }
            m.BurnLeft = Math.Max(m.BurnLeft, seconds);
            m.BurnDps = Math.Max(m.BurnDps, dps);
            m.DotKind = kind;
        }

        private void SetAction(HunterAction a)
        {
            if (Hunter.Action == a) return;
            Hunter.Action = a;
            Hunter.ActionT = 0f;
        }

        /// <summary>Tung chiêu (chiêu hệ / Tuyệt chiêu) vào quái gần nhất (không có quái thì theo hướng đang nhìn).</summary>
        private void Cast(HuntSkillDef s, HuntEventKind kind)
        {
            Hunter h = Hunter;
            float ox = _aim ? _aimX : h.X, oy = _aim ? _aimY : h.Y;   // vẽ ấn ở Săn quái: nhắm quái gần chỗ vẽ
            HuntMonster t = Nearest(ox, oy, float.MaxValue);
            float dx = t != null ? t.X - h.X : h.FaceX, dy = t != null ? t.Y - h.Y : h.FaceY;
            Face(h, dx, dy);
            h.BiteT = -1f;
            h.LungeLeft = 0f;
            Emit(kind, t != null ? t.Id : -1, 0f, false, h.X, h.Y, (int)s.Look);
            switch (s.Form)
            {
                case HuntSkillForm.Projectile:
                    for (int i = 0; i < Math.Max(1, s.Count); i++)
                    {
                        float off = s.Count > 1 ? (i - (s.Count - 1) * 0.5f) * s.Spread * (float)Math.PI / 180f : 0f;
                        float c = (float)Math.Cos(off), sn = (float)Math.Sin(off);
                        FireProjectile(s, h.FaceX * c - h.FaceY * sn, h.FaceX * sn + h.FaceY * c, s.Power, s.Radius > 0.5f,
                                       t != null ? t.X : h.X + h.FaceX * 6f, t != null ? t.Y : h.Y + h.FaceY * 6f);
                    }
                    break;
                case HuntSkillForm.Line:
                    AddStrike(s, HuntZone.Line(h.X, h.Y, h.FaceX, h.FaceY, s.Length, s.Width), s.Delay, 0);
                    break;
                case HuntSkillForm.Cone:
                    for (int i = 0; i < Math.Max(1, s.Count); i++)
                        AddStrike(s, HuntZone.Cone(h.X, h.Y, h.FaceX, h.FaceY, s.Radius, s.HalfAngle), s.Delay + i * s.Gap, i);
                    break;
                case HuntSkillForm.AtTargets:
                {
                    List<HuntMonster> targets = NearestList(ox, oy, s.Count);
                    for (int i = 0; i < targets.Count; i++)
                        AddStrike(s, HuntZone.Circle(targets[i].X, targets[i].Y, s.Radius), s.Delay + i * s.Gap, i);
                    for (int i = targets.Count; i < Math.Min(s.Count, 4); i++)   // ít quái hơn số chỗ rơi: rơi quanh bé
                    {
                        float a = (float)(_rng.NextDouble() * Math.PI * 2.0), r = 1.5f + (float)_rng.NextDouble() * 1.5f;
                        float x = h.X + (float)Math.Cos(a) * r, y = h.Y + (float)Math.Sin(a) * r;
                        ClampToArena(ref x, ref y, 0.3f, false);
                        AddStrike(s, HuntZone.Circle(x, y, s.Radius), s.Delay + i * s.Gap, i);
                    }
                    break;
                }
                case HuntSkillForm.AroundSelf:
                    AddStrike(s, HuntZone.Circle(h.X, h.Y, s.Radius), s.Delay, 0);
                    if (s.ArmorSeconds > 0f)
                    {
                        h.ArmorLeft = Math.Max(h.ArmorLeft, s.ArmorSeconds);
                        h.ArmorFactor = Math.Min(h.ArmorFactor, s.ArmorFactor);
                    }
                    break;
                case HuntSkillForm.Dash:
                    h.DashSkill = s;
                    h.DashLeft = s.Length;
                    h.DashDirX = h.FaceX;
                    h.DashDirY = h.FaceY;
                    h.DashHits.Clear();
                    SetAction(HunterAction.Dash);
                    return;
                case HuntSkillForm.Vortex:   // hố đen ở chỗ quái đông nhất: hút vào rồi nổ
                {
                    HuntMonster c = Densest() ?? t;
                    float cx = c != null ? c.X : h.X + h.FaceX * 2.5f, cy = c != null ? c.Y : h.Y + h.FaceY * 2.5f;
                    foreach (HuntMonster m in _monsters)
                    {
                        if (!m.IsAlive || !m.Entered || Dist(m.X, m.Y, cx, cy) > s.Length) continue;
                        m.PullX = cx;
                        m.PullY = cy;
                        m.PullLeft = s.PullSeconds;
                        m.PullSpeed = m.Def.Boss ? 0.8f : 2.6f;
                        if (m.Phase == MonsterPhase.Windup) CancelWindup(m, 0.5f);
                    }
                    AddStrike(s, HuntZone.Circle(cx, cy, s.Radius), s.PullSeconds, 0);
                    break;
                }
            }
            SetAction(HunterAction.Cast);
        }

        private void AddStrike(HuntSkillDef s, HuntZone z, float delay, int index) =>
            _strikes.Add(new HuntStrike { Zone = z, Delay = Math.Max(0f, delay), Skill = s, Look = s.Look, Index = index });

        private void FireProjectile(HuntSkillDef s, float dx, float dy, float power, bool explodes, float tx, float ty)
        {
            Hunter h = Hunter;
            float m = (float)Math.Sqrt(dx * dx + dy * dy);
            if (m < 1e-4f)
            {
                dx = h.FaceX;
                dy = h.FaceY;
                m = 1f;
            }
            var p = new HuntProjectile
            {
                Id = _nextId++, Owner = -1, FromHunter = true, Look = s.Look, Skill = s,
                X = h.X + dx / m * 0.35f, Y = h.Y + dy / m * 0.35f, VX = dx / m * s.Speed, VY = dy / m * s.Speed,
                Radius = s.Look == HuntLook.Bolt ? s.Radius : Math.Min(s.Radius, 0.35f), Power = power, Atk = h.Atk,
                RangeLeft = _cfg.ArenaRadius * 2.2f, PierceLeft = s.Pierce, Explodes = explodes, TargetX = tx, TargetY = ty,
            };
            _shots.Add(p);
            Emit(HuntEventKind.Shot, -1, 0f, false, p.X, p.Y, p.Id);
        }

        private void UpdateStrikes(float dt)
        {
            foreach (HuntStrike s in _strikes)
            {
                if (s.Done) continue;
                s.Delay -= dt;
                if (s.Delay > 0f) continue;
                s.Done = true;
                ResolveZone(s.Skill, s.Zone, s.Index);
            }
        }

        /// <summary>Chiêu nổ / rơi xuống: trúng mọi quái chạm vùng, kèm đốt / chậm / choáng / đẩy lùi / hồi máu / hút máu.</summary>
        private void ResolveZone(HuntSkillDef s, HuntZone z, int index)
        {
            Hunter h = Hunter;
            float cx = z.Shape == ZoneShape.Circle ? z.X : z.X + z.DirX * (z.Shape == ZoneShape.Line ? z.Length : z.Radius) * 0.5f;
            float cy = z.Shape == ZoneShape.Circle ? z.Y : z.Y + z.DirY * (z.Shape == ZoneShape.Line ? z.Length : z.Radius) * 0.5f;
            Emit(HuntEventKind.Strike, -1, z.Shape == ZoneShape.Circle ? z.Radius : z.Shape == ZoneShape.Line ? z.Length : z.Radius, false, cx, cy, (int)s.Look);
            float dealt = 0f;
            float share = s.Form == HuntSkillForm.Cone && s.Count > 1 ? 1f / s.Count : 1f;
            foreach (HuntMonster m in _monsters)
            {
                if (!m.IsAlive || !m.Entered || !z.Touches(m.X, m.Y, m.Size)) continue;
                dealt += DamageMonster(m, s, s.Power, s.CritBonus, true, share);
                if (s.Knockback > 0f && m.IsAlive)   // vòng: đẩy ra xa tâm; vệt (vòi rồng): đẩy dọc theo tia
                {
                    float kx = z.Shape == ZoneShape.Line ? z.DirX : m.X - z.X, ky = z.Shape == ZoneShape.Line ? z.DirY : m.Y - z.Y;
                    Push(m, kx, ky, s.Knockback * (m.Def.Boss ? 0.35f : 1f));
                }
            }
            if (s.Heal > 0f && index == 0) Heal(s.Heal * h.MaxHp);
            if (s.LifeSteal > 0f && dealt > 0f) Heal(dealt * s.LifeSteal);
        }

        private void UpdateShots(float hdt, float mdt)
        {
            Hunter h = Hunter;
            foreach (HuntProjectile p in _shots)
            {
                if (!p.Alive) continue;
                float dt = p.FromHunter ? hdt : mdt;
                float step = (float)Math.Sqrt(p.VX * p.VX + p.VY * p.VY) * dt;
                p.X += p.VX * dt;
                p.Y += p.VY * dt;
                p.RangeLeft -= step;
                if (p.FromHunter)
                {
                    // cầu lửa / bóng nước: nổ khi chạm quái đầu tiên hoặc tới chỗ quái lúc bắn
                    bool reached = p.Explodes && (p.TargetX - p.X) * p.VX + (p.TargetY - p.Y) * p.VY <= 0f;
                    foreach (HuntMonster m in _monsters)
                    {
                        if (!m.IsAlive || !m.Entered || p.Hit.Contains(m.Id)) continue;
                        if (Dist(m.X, m.Y, p.X, p.Y) > m.Size + p.Radius) continue;
                        if (p.Explodes)
                        {
                            reached = true;
                            break;
                        }
                        p.Hit.Add(m.Id);
                        DamageMonster(m, p.Skill, p.Power, p.Skill.CritBonus, true, p.Look == HuntLook.Bolt ? 0.5f : 1f);
                        if (p.PierceLeft-- <= 0)
                        {
                            Gone(p);
                            break;
                        }
                    }
                    if (p.Alive && reached)
                    {
                        ResolveZone(p.Skill, HuntZone.Circle(p.X, p.Y, p.Skill.Radius), 0);
                        Gone(p);
                    }
                }
                else if (!p.Low && Arena.HitsObstacle(p.X, p.Y, p.Radius * 0.5f))   // đạn quái đập vào đá / nấm / gốc cây: nấp sau vật cản được
                {
                    Gone(p);
                    continue;
                }
                else if (h.Action != HunterAction.Dead)
                {
                    if (p.AtWard && WardAlive && Dist(WardX, WardY, p.X, p.Y) <= p.Radius + _cfg.WardSize)
                    {
                        HurtWard(p.Power, p.Atk, Find(p.Owner));
                        Gone(p);
                        continue;
                    }
                    float d = Dist(h.X, h.Y, p.X, p.Y);
                    if (d <= p.Radius + _cfg.HunterSize * 0.8f)
                    {
                        if (h.Buff != null && h.BuffLeft > 0f && h.Buff.BlockShots)   // lá chắn sáng chặn đạn
                        {
                            Emit(HuntEventKind.Shielded, p.Owner, 0f, false, p.X, p.Y, -1);
                            Gone(p);
                            continue;
                        }
                        if (!h.Invulnerable)
                        {
                            HurtHunter(p.Power, p.Atk, Find(p.Owner), true);
                            Gone(p);
                            continue;
                        }
                        if (h.Rolling && !p.NearMiss)   // lướt xuyên qua đạn
                        {
                            p.NearMiss = true;
                            RollEvade(Find(p.Owner), -1);
                        }
                    }
                    else if (!p.NearMiss && d <= _cfg.DodgeNear && (h.X - p.X) * p.VX + (h.Y - p.Y) * p.VY < 0f)   // đạn sượt qua: né
                    {
                        p.NearMiss = true;
                        Dodged(p.Owner, -1);
                    }
                }
                if (p.Alive && (p.RangeLeft <= 0f || Arena.Beyond(p.X, p.Y, 1.5f))) Gone(p);
            }
        }

        private void Gone(HuntProjectile p)
        {
            p.Alive = false;
            Emit(HuntEventKind.ShotGone, p.Owner, 0f, false, p.X, p.Y, p.Id);
        }

        private void AddRage(float amount)
        {
            if (UltimateDef == null) return;   // chưa mở Tuyệt chiêu (chưa lên Adult): Nộ chưa dùng tới
            Hunter h = Hunter;
            if (_path != null) amount *= _path.RageShare;
            bool was = RageFull;
            h.Rage = Math.Min(_cfg.RageMax, h.Rage + amount);
            if (!was && RageFull) Emit(HuntEventKind.RageFull, -1, 0f, false, h.X, h.Y, 0);
        }

        private void Heal(float amount)
        {
            Hunter h = Hunter;
            if (amount <= 0f || h.Action == HunterAction.Dead) return;
            float before = h.Hp;
            h.Hp = Math.Min(h.MaxHp, h.Hp + amount);
            if (h.Hp > before) Emit(HuntEventKind.Healed, -1, h.Hp - before, false, h.X, h.Y, 0);
        }

        /// <summary>
        /// Gây sát thương cho quái; `share` chia nhỏ cho đòn nhiều nhịp / đạn tự bắn (Nộ, thế đứng cũng chia). Trả máu đã mất.
        /// Phase 24: khắc hệ, chuỗi đòn, phản đòn sau né đẹp (counter = đòn này được dùng phản đòn), vồ (pounce, open = quái đang hở), thế đứng trùm.
        /// </summary>
        private float DamageMonster(HuntMonster m, HuntSkillDef s, float power, float critBonus, bool canCrit, float share, bool interruptEarly = false,
                                    bool counter = true, bool pounce = false, bool open = false)
        {
            Hunter h = Hunter;
            if (m.RoarLeft > 0f) return 0f;   // trùm đang gầm sang giai đoạn 2: không ăn đòn
            HuntHitTag tag = _pathTag;
            bool sealed_ = m.Seals.Count > 0 && (_pathTag & HuntHitTag.SealBurst) == 0;
            if (sealed_) tag |= HuntHitTag.Sealed;
            bool counterHit = counter && h.CounterLeft > 0f;
            if (counterHit)
            {
                h.CounterLeft = 0f;
                Counters++;
                tag |= HuntHitTag.Counter;
            }
            int match = HuntElements.Match(s.Element, m.Def);
            if (match > 0) tag |= HuntHitTag.Weak;
            else if (match < 0) tag |= HuntHitTag.Resist;
            if (open) tag |= HuntHitTag.Open;
            if (_finishing) tag |= HuntHitTag.Finisher;
            if (m.StaggerLeft > 0f) tag |= HuntHitTag.Stagger;
            bool crit = counterHit || (canCrit && (h.NextCrit || _rng.NextDouble() * 100.0 < h.Crit + critBonus));
            if (crit) h.NextCrit = false;
            float def = m.DefStat * (1f - Clamp(s.ArmorPierce, 0f, 1f));
            float mul = (crit ? _cfg.CritMultiplier : 1f) * HuntElements.Factor(s.Element, m.Def, _cfg) * (counterHit ? HandPlay.CounterMul(h, _cfg) : 1f) *
                        (m.StaggerLeft > 0f ? _cfg.StaggerBonus : 1f) * (1f + Math.Min(_cfg.ComboMax, h.Combo * _cfg.ComboStep));
            float dmg = Damage(power, h.Atk, def) * mul * Vary();
            if (sealed_) dmg *= _path.SealArmor;
            m.Hp -= dmg;
            m.SinceHit = 0f;
            AddRage(_cfg.RageOnHit * share);
            AddCombo();
            Emit(HuntEventKind.Hit, m.Id, dmg, crit, m.X, m.Y, (int)s.Look, tag);
            if (m.Hp <= 0f)
            {
                Kill(m);
                return dmg;
            }
            if (s.BurnSeconds > 0f) ApplyDot(m, DotKind.Fire, Damage(s.BurnPower, h.Atk, m.DefStat), s.BurnSeconds);
            if (s.SlowSeconds > 0f) m.SlowLeft = Math.Max(m.SlowLeft, s.SlowSeconds);
            if (s.StunSeconds > 0f && m.StaggerLeft <= 0f) Stun(m, m.Def.Boss || m.Elite ? s.StunSeconds * 0.5f : s.StunSeconds);
            // quái nhỏ bị cắn lúc mới lấy đà thì khựng, mất đòn; chiêu mạnh (≥ 1,8) / vồ / phản đòn thì lúc nào cũng cắt được
            if (m.Phase == MonsterPhase.Windup && m.Def.Interruptible && !m.Elite &&
                ((interruptEarly && m.WindupLeft01 > _cfg.InterruptBefore) || power * share >= 1.8f || pounce || counterHit))
            {
                CancelWindup(m, _cfg.InterruptCooldown);
                Emit(HuntEventKind.Interrupted, m.Id, 0f, false, m.X, m.Y, 0);
            }
            if (m.HasPoise && m.StaggerLeft <= 0f)   // thế đứng: đầy thì bị phá thế
            {
                float gain = (sealed_ ? 0.25f : 1f) * power * share * _cfg.PoisePerPower * (match > 0 ? 1.5f : 1f) * (counterHit ? 2f : 1f) * (pounce ? 2f : 1f);
                m.Poise += gain;
                if (m.Poise >= _cfg.PoiseMax)
                {
                    m.Poise = 0f;
                    m.StaggerLeft = _cfg.StaggerSeconds;
                    if (m.Phase == MonsterPhase.Act) m.ChargeLeft = 0f;
                    m.ExtraZones.Clear();
                    m.HasTelegraph = false;
                    m.Phase = MonsterPhase.Stunned;
                    m.StunLeft = _cfg.StaggerSeconds;
                    m.WindupLeft01 = -1f;
                    AddRage(_cfg.RageOnComboMilestone);
                    Emit(HuntEventKind.Staggered, m.Id, 0f, false, m.X, m.Y, 0);
                }
            }
            if (m.Def.Boss && m.BossPhase == 0 && m.Def.Special != null && m.Hp01 <= _cfg.PhaseTwoBelow)   // trùm sang giai đoạn 2
            {
                m.BossPhase = 1;
                m.RoarLeft = _cfg.BossRoarSeconds;
                m.SpecialCd = _cfg.BossRoarSeconds + 0.6f;
                if (m.StaggerLeft <= 0f && m.Phase != MonsterPhase.Stunned)
                {
                    CancelWindup(m, _cfg.BossRoarSeconds);
                    m.ExtraZones.Clear();
                }
                Emit(HuntEventKind.BossPhase, m.Id, 0f, false, m.X, m.Y, 1);
                if (m.Def.SummonEvery > 0f) m.SummonLeft = Math.Min(m.SummonLeft, _cfg.BossRoarSeconds);
            }
            if (_path != null && m.Def.Boss) BossSeal(m);
            if (m.Def.Boss && !m.Enraged && m.Hp01 <= _cfg.EnrageBelow)
            {
                m.Enraged = true;
                Emit(HuntEventKind.Enrage, m.Id, 0f, false, m.X, m.Y, 0);
            }
            return dmg;
        }

        /// <summary>Thêm 1 nhát vào chuỗi đòn; mỗi mốc ComboMilestone nhát thì báo + thêm Nộ.</summary>
        private void AddCombo()
        {
            Hunter h = Hunter;
            h.Combo = h.ComboLeft > 0f ? h.Combo + 1 : 1;
            h.ComboLeft = _cfg.ComboWindow;
            if (h.Combo > h.MaxCombo) h.MaxCombo = h.Combo;
            if (_cfg.ComboMilestone > 0 && h.Combo % _cfg.ComboMilestone == 0)
            {
                AddRage(_cfg.RageOnComboMilestone);
                Emit(HuntEventKind.Combo, -1, h.Combo, false, h.X, h.Y, h.Combo);
            }
        }

        private void Kill(HuntMonster m)
        {
            m.Hp = 0f;
            m.Phase = MonsterPhase.Dying;
            m.PhaseT = 0f;
            m.WindupLeft01 = -1f;
            m.HasTelegraph = false;
            Kills++;
            if (m.Extra) ExtraKills++;
            else KillsByKind[(int)m.Kind]++;
            m.Seals.Clear();
            if (_path != null)
            {
                Ink = Math.Min(_path.InkMax, Ink + _path.InkOnKill);
                FillStorm(_path.StormOnKill);
            }
            AddRage(_cfg.RageOnKill);
            Emit(HuntEventKind.Kill, m.Id, 0f, false, m.X, m.Y, 0);
        }

        private void Stun(HuntMonster m, float seconds)
        {
            if (!m.IsAlive) return;
            bool fresh = m.Phase != MonsterPhase.Stunned;
            if (m.Phase == MonsterPhase.Windup) m.HasTelegraph = false;
            m.Phase = MonsterPhase.Stunned;
            m.StunLeft = Math.Max(m.StunLeft, seconds);
            m.WindupLeft01 = -1f;
            m.ChargeLeft = 0f;
            if (fresh) Emit(HuntEventKind.Stunned, m.Id, 0f, false, m.X, m.Y, 0);
        }

        private void CancelWindup(HuntMonster m, float cooldown)
        {
            m.Phase = MonsterPhase.Approach;
            m.WindupLeft01 = -1f;
            m.HasTelegraph = false;
            m.Cooldown = Math.Max(m.Cooldown, cooldown);
        }

        private void Dodged(int monsterId, int move)
        {
            if (HandPlay.JustRolled(Hunter, _cfg))   // vừa lướt khỏi vùng đỏ đúng lúc đòn ra = né chuẩn
            {
                RollEvade(Find(monsterId), move);
                return;
            }
            Dodges++;
            AddRage(_cfg.RageOnDodge);
            Emit(HuntEventKind.Dodged, monsterId, 0f, false, Hunter.X, Hunter.Y, move);
            if (Hunter.Action == HunterAction.Dead) return;
            bool fresh = Hunter.CounterLeft <= 0f;
            HandPlay.ArmCounter(Hunter, _cfg, 0f);   // né đẹp: đòn kế là phản đòn
            if (fresh) Emit(HuntEventKind.CounterReady, monsterId, 0f, false, Hunter.X, Hunter.Y, move);
        }

        /// <summary>Bé bị đánh: thế thủ / giáp giảm đòn, khiên nước đỡ trước, lá chắn sáng dội lại; sau đó miễn thương 1 lúc.</summary>
        private void HurtHunter(float power, float atk, HuntMonster attacker, bool ranged)
        {
            Hunter h = Hunter;
            if (Outcome != HuntOutcome.None) return;
            if (h.Invulnerable)
            {
                int how = ranged ? -1 : attacker != null && attacker.Attack != null ? (int)attacker.Attack.Move : -1;
                if (h.Rolling) RollEvade(attacker, how);
                else if (h.OnPath) PathEvade(attacker, how);
                return;
            }
            if (_path != null && DefendReady) Defend();   // G70: không có nút khiên, thủ hệ tự bật khi sắp dính đòn
            int id = attacker != null ? attacker.Id : -1;
            float dmg = Damage(power, atk, h.Def) * Vary();
            float taken = (h.Buff != null && h.BuffLeft > 0f ? h.Buff.DamageTaken : 1f) * h.ArmorFactor;
            float blocked = dmg * (1f - taken);
            dmg *= taken;
            if (h.Shield > 0f)   // màn nước đỡ trước
            {
                float soak = Math.Min(h.Shield, dmg);
                h.Shield -= soak;
                dmg -= soak;
                blocked += soak;
            }
            if (blocked > 0.01f) Emit(HuntEventKind.Shielded, id, blocked, false, h.X, h.Y, 0);
            if (!ranged && attacker != null && attacker.IsAlive && h.Buff != null && h.BuffLeft > 0f && h.Buff.Reflect > 0f)   // lá chắn sáng dội lại
            {
                var refl = new HuntSkillDef { Look = HuntLook.Ray, Power = 0f };
                float back = (dmg + blocked) * h.Buff.Reflect;
                attacker.Hp -= back;
                Emit(HuntEventKind.Hit, attacker.Id, back, false, attacker.X, attacker.Y, (int)refl.Look);
                if (attacker.Hp <= 0f) Kill(attacker);
            }
            Hurts++;
            h.InvulnLeft = _cfg.InvulnAfterHurt;
            if (dmg <= 0.01f) return;
            h.CounterLeft = 0f;
            if (h.Combo > 0)   // trúng đòn: mất chuỗi
            {
                int was = h.Combo;
                h.Combo = 0;
                h.ComboLeft = 0f;
                if (was >= 5) Emit(HuntEventKind.Combo, -1, was, false, h.X, h.Y, 0);
            }
            h.Hp -= dmg;
            h.HurtLeft = _cfg.HurtTime;
            h.BiteT = -1f;
            h.LungeLeft = 0f;
            AddRage(_cfg.RageOnHurt);
            Emit(HuntEventKind.PetHurt, id, dmg, false, h.X, h.Y, 0);
            FlowBreak();
            if (h.Action != HunterAction.Cast) SetAction(HunterAction.Hurt);
            if (h.Hp <= 0f) Lose();
        }

        /// <summary>Tổ chim bị quái đánh; hết máu = thua.</summary>
        private void HurtWard(float power, float atk, HuntMonster attacker)
        {
            if (!WardAlive || Outcome != HuntOutcome.None) return;
            // tổ chim không lớn theo bé: quái mạnh lên theo bé (G71 MatchHp / MatchAtk) thì tổ vẫn chịu như ở mức chuẩn của màn
            float dmg = Damage(power, atk / _matchAtk, _plan.RefDef * _cfg.WardDef) * Vary() / _matchHp;
            WardHp -= dmg;
            Emit(HuntEventKind.WardHurt, attacker != null ? attacker.Id : -1, dmg, false, WardX, WardY, 0);
            if (WardHp > 0f) return;
            WardHp = 0f;
            Emit(HuntEventKind.WardBroken, -1, 0f, false, WardX, WardY, 0);
            Lose();
        }

        private void Lose()
        {
            Hunter.Hp = Math.Max(0f, Hunter.Hp);
            Hunter.Action = HunterAction.Dead;
            Outcome = HuntOutcome.Lost;
            Emit(HuntEventKind.Lost, -1, 0f, false, Hunter.X, Hunter.Y, 0);
        }

        // ------------------------------------------------------------------ quái

        private void UpdateMonster(HuntMonster m, float dt)
        {
            if (m.Phase == MonsterPhase.Gone) return;
            if (m.Phase == MonsterPhase.Dying)
            {
                m.PhaseT += dt;
                if (m.PhaseT >= 0.6f) m.Phase = MonsterPhase.Gone;
                return;
            }
            Hunter h = Hunter;
            if (m.BurnLeft > 0f)   // đang cháy: mất máu mỗi 0,5 giây
            {
                m.BurnLeft -= dt;
                m.BurnTick -= dt;
                if (m.BurnTick <= 0f)
                {
                    m.BurnTick = 0.5f;
                    float d = m.BurnDps * 0.5f;
                    m.Hp -= d;
                    Emit(HuntEventKind.Burn, m.Id, d, false, m.X, m.Y, (int)m.DotKind);
                    if (m.Hp <= 0f)
                    {
                        Kill(m);
                        return;
                    }
                }
                if (m.BurnLeft <= 0f) m.BurnDps = 0f;
            }
            if (m.HasPoise)   // thế đứng tụt dần khi lâu không bị đánh
            {
                m.SinceHit += dt;
                if (m.StaggerLeft > 0f) m.StaggerLeft -= dt;
                else if (m.SinceHit >= _cfg.PoiseDecayAfter) m.Poise = Math.Max(0f, m.Poise - _cfg.PoiseDecay * dt);
            }
            if (m.RoarLeft > 0f)   // trùm gầm: đứng yên
            {
                m.RoarLeft -= dt;
                return;
            }
            if (m.CutLeft > 0f)   // G70: vừa bị chém ngang, khựng chờ nhát kết
            {
                m.CutLeft -= dt;
                return;
            }
            if (m.SpecialCd > 0f) m.SpecialCd -= dt;
            float slow = m.SlowLeft > 0f ? _cfg.SlowFactor : 1f;
            if (m.SlowLeft > 0f) m.SlowLeft -= dt;
            float mdt = dt * slow;
            if (m.PullLeft > 0f)   // hố đen hút vào giữa
            {
                m.PullLeft -= dt;
                float px = m.PullX - m.X, py = m.PullY - m.Y, pd = (float)Math.Sqrt(px * px + py * py);
                if (pd > 0.05f)
                {
                    float step = Math.Min(pd, m.PullSpeed * dt);
                    m.X += px / pd * step;
                    m.Y += py / pd * step;
                }
                return;
            }
            if (m.Phase == MonsterPhase.Stunned)
            {
                m.StunLeft -= dt;
                if (m.StunLeft <= 0f) m.Phase = MonsterPhase.Approach;
                return;
            }
            m.Cooldown -= mdt;
            if (m.Def.Boss && m.Def.SummonEvery > 0f && m.Entered)
            {
                m.SummonLeft -= dt;
                if (m.SummonLeft <= 0f)
                {
                    m.SummonLeft = m.Def.SummonEvery * (m.Enraged ? 0.8f : 1f);
                    SummonFor(m);
                }
            }
            // quái cướp tổ nhắm vào tổ chim (tổ còn), còn lại nhắm vào bé
            bool atWard = m.Raider && WardAlive;
            float tx = atWard ? WardX : h.X, ty = atWard ? WardY : h.Y, tsize = atWard ? _cfg.WardSize : _cfg.HunterSize;
            float dx = tx - m.X, dy = ty - m.Y;
            float dist = (float)Math.Sqrt(dx * dx + dy * dy);
            float edge = dist - (tsize + m.Size);
            bool seen = atWard || (!h.Invisible && h.Action != HunterAction.Dead);
            float windupScale = m.Enraged ? _cfg.EnrageWindup : 1f;
            switch (m.Phase)
            {
                case MonsterPhase.Approach:
                {
                    if (seen) Face(m, dx, dy);
                    if (!m.Entered)   // đi từ ngoài mép vào bãi
                    {
                        Walk(m, -m.X, -m.Y, m.Def.Speed * 1.3f, mdt);
                        if (Arena.Inside(m.X, m.Y, m.Size)) m.Entered = true;
                        break;
                    }
                    MonsterAttackDef a = seen && m.Cooldown <= 0f && WindupRoom(m) ? Choose(m, edge) : null;
                    if (a != null && a.Move == MonsterMove.Ranged && !a.LowShot && dist > 1e-3f && Arena.Chord(m.X, m.Y, dx / dist, dy / dist, 0.1f) < dist - tsize)
                        a = null;   // đá chắn đường bắn: đi vòng tìm chỗ bắn (bé nấp sau đá thì an toàn một lúc)
                    if (a != null)
                    {
                        StartWindup(m, a, dx, dy, dist, tx, ty);
                        break;
                    }
                    Steer(m, dx, dy, dist, edge, seen, mdt);
                    break;
                }
                case MonsterPhase.Windup:
                {
                    if (!seen && !m.Raider)
                    {
                        CancelWindup(m, 0.4f);
                        break;
                    }
                    float wu = m.Attack.Windup * windupScale;
                    m.PhaseT += mdt;
                    m.WindupLeft01 = Math.Max(0f, 1f - m.PhaseT / wu);
                    if (m.PhaseT < wu) break;
                    m.WindupLeft01 = -1f;
                    m.Phase = MonsterPhase.Act;
                    m.PhaseT = 0f;
                    m.HitThisAttack = false;
                    m.WardHit = false;
                    Emit(HuntEventKind.Attack, m.Id, 0f, false, m.X, m.Y, (int)m.Attack.Move);
                    ActStart(m);
                    break;
                }
                case MonsterPhase.Act:
                    Act(m, mdt);
                    break;
                case MonsterPhase.Recover:
                    m.PhaseT += mdt;
                    if (m.PhaseT >= m.Attack.Recover)
                    {
                        m.Phase = MonsterPhase.Approach;
                        // chiêu riêng hồi lâu (SpecialCd) nhưng xong rồi vẫn đánh đòn thường: trước đây lấy luôn 5–7,5 giây hồi của chiêu riêng nên trùm đứng im chờ
                        m.Cooldown = (m.Attack == m.Def.Special ? m.Def.Primary.Cooldown : m.Attack.Cooldown) * (m.Enraged ? _cfg.EnrageCooldown : 1f);
                    }
                    break;
            }
        }

        /// <summary>Đòn chính nếu dùng được ở khoảng này, không thì đòn phụ (bé đứng quá gần / quá xa).</summary>
        private MonsterAttackDef Choose(HuntMonster m, float edge)
        {
            MonsterAttackDef sp = m.Def.Special;
            if (sp != null && m.BossPhase >= 1 && m.SpecialCd <= 0f && !m.Raider && (sp.Move == MonsterMove.Rain || edge <= sp.Range))
            {
                m.SpecialCd = sp.Cooldown * (m.Enraged ? _cfg.EnrageCooldown : 1f);
                return sp;
            }
            if (Usable(m.Def.Primary, edge)) return m.Def.Primary;
            if (m.Def.Secondary != null && Usable(m.Def.Secondary, edge)) return m.Def.Secondary;
            return null;
        }

        private static bool Usable(MonsterAttackDef a, float edge)
        {
            switch (a.Move)
            {
                case MonsterMove.Melee: return edge <= a.Range + 0.05f;
                case MonsterMove.Smash: return edge <= a.Range + 0.1f;
                case MonsterMove.Ranged: return edge <= a.Range && edge >= 1f;
                default: return edge <= a.Range && edge >= 1.4f;   // lao húc: cần có đà
            }
        }

        /// <summary>Bắt đầu lấy đà: chốt vùng đỏ (không đổi theo bé nữa) để người chơi kịp chạy ra.</summary>
        private void StartWindup(HuntMonster m, MonsterAttackDef a, float dx, float dy, float dist, float tx, float ty)
        {
            m.Attack = a;
            m.Phase = MonsterPhase.Windup;
            m.PhaseT = 0f;
            m.WindupLeft01 = 1f;
            float ux = dist > 1e-4f ? dx / dist : m.FaceX, uy = dist > 1e-4f ? dy / dist : m.FaceY;
            switch (a.Move)
            {
                case MonsterMove.Melee:
                {
                    float zone = _cfg.MeleeZone * (m.Def.Boss ? 1.4f : 1f);
                    float reach = m.Size + zone * 0.55f;
                    m.Telegraph = HuntZone.Circle(m.X + ux * reach, m.Y + uy * reach, zone);
                    break;
                }
                case MonsterMove.Smash:
                    m.Telegraph = HuntZone.Circle(m.X, m.Y, a.Radius);
                    break;
                case MonsterMove.Ranged:
                    m.Telegraph = HuntZone.Line(m.X, m.Y, ux, uy, a.Range + 1f, a.LowShot ? 1.2f : _cfg.ShotWidth);
                    break;
                case MonsterMove.Leap:   // nhảy đè: vòng đỏ ngay chỗ bé đứng lúc này
                {
                    float lx = tx, ly = ty;
                    ClampToArena(ref lx, ref ly, m.Size);
                    m.Telegraph = HuntZone.Circle(lx, ly, a.Radius);
                    break;
                }
                case MonsterMove.Rain:   // mưa đá / bào tử: 1 vòng ngay chỗ bé + mấy vòng rải quanh
                {
                    m.Telegraph = HuntZone.Circle(tx, ty, a.Radius);
                    m.ExtraZones.Clear();
                    for (int i = 1; i < Math.Max(1, a.Zones); i++)
                    {
                        float ang = (float)(_rng.NextDouble() * Math.PI * 2.0), r = a.Radius * 1.2f + (float)_rng.NextDouble() * Math.Max(0.1f, a.Spread - a.Radius);
                        float zx = tx + (float)Math.Cos(ang) * r, zy = ty + (float)Math.Sin(ang) * r;
                        ClampToArena(ref zx, ref zy, 0.2f, false);
                        m.ExtraZones.Add(HuntZone.Circle(zx, zy, a.Radius));
                    }
                    break;
                }
                default:
                {
                    // lao húc dừng ở mép bãi hoặc tảng đá đầu tiên trên đường (vạch đỏ ngắn lại đúng chỗ đó)
                    float len = Math.Max(0.5f, Math.Min(a.Range + 1.5f, Arena.Chord(m.X, m.Y, ux, uy, m.Size * 0.8f, !m.Flying)));
                    m.Telegraph = HuntZone.Line(m.X, m.Y, ux, uy, len, (m.Size + _cfg.HunterSize) * 1.8f);
                    break;
                }
            }
            m.HasTelegraph = true;
            Emit(HuntEventKind.Telegraph, m.Id, 0f, false, m.X, m.Y, (int)a.Move);
        }

        private void ActStart(HuntMonster m)
        {
            MonsterAttackDef a = m.Attack;
            Hunter h = Hunter;
            if (_path != null) PathEscape(m, (int)a.Move);
            switch (a.Move)
            {
                case MonsterMove.Melee:
                case MonsterMove.Smash:   // trúng nếu bé còn trong vùng đỏ lúc này (tổ chim trong vùng cũng bị đánh)
                {
                    m.HasTelegraph = false;
                    if (m.Telegraph.Touches(h.X, h.Y, _cfg.HunterSize * 0.6f)) HurtHunter(a.Power, m.Atk, m, false);
                    else if (m.Telegraph.Distance(h.X, h.Y) <= _cfg.DodgeNear) Dodged(m.Id, (int)a.Move);
                    if (WardAlive && m.Telegraph.Touches(WardX, WardY, _cfg.WardSize)) HurtWard(a.Power, m.Atk, m);
                    break;
                }
                case MonsterMove.Leap:
                    m.LeapFromX = m.X;
                    m.LeapFromY = m.Y;
                    m.LeapT = 0f;
                    break;
                case MonsterMove.Rain:   // mọi vòng rơi xuống cùng lúc: trúng bé 1 lần nếu bé đứng trong vòng nào
                {
                    m.HasTelegraph = false;
                    bool hit = m.Telegraph.Touches(h.X, h.Y, _cfg.HunterSize * 0.6f);
                    float near = m.Telegraph.Distance(h.X, h.Y);
                    Emit(HuntEventKind.Slam, m.Id, m.Telegraph.Radius, false, m.Telegraph.X, m.Telegraph.Y, (int)a.Move);
                    foreach (HuntZone z in m.ExtraZones)
                    {
                        hit |= z.Touches(h.X, h.Y, _cfg.HunterSize * 0.6f);
                        near = Math.Min(near, z.Distance(h.X, h.Y));
                        Emit(HuntEventKind.Slam, m.Id, z.Radius, false, z.X, z.Y, (int)a.Move);
                    }
                    m.ExtraZones.Clear();
                    if (hit) HurtHunter(a.Power, m.Atk, m, false);
                    else if (near <= _cfg.DodgeNear) Dodged(m.Id, (int)a.Move);
                    break;
                }
                case MonsterMove.Ranged:
                    m.ShotsLeft = Math.Max(1, a.Shots);
                    m.ShotT = 0f;
                    break;
                default:
                    m.ChargeLeft = m.Telegraph.Length;
                    Emit(HuntEventKind.Charge, m.Id, 0f, false, m.X, m.Y, 0);
                    break;
            }
        }

        private void Act(HuntMonster m, float dt)
        {
            MonsterAttackDef a = m.Attack;
            Hunter h = Hunter;
            switch (a.Move)
            {
                case MonsterMove.Ranged:   // bắn dọc vệt đỏ (trùm bắn tỏa vài viên)
                    m.ShotT -= dt;
                    if (m.ShotT <= 0f && m.ShotsLeft > 0)
                    {
                        int k = Math.Max(1, a.Shots) - m.ShotsLeft;
                        m.ShotsLeft--;
                        m.ShotT = a.ShotGap;
                        float off = a.Shots > 1 ? (k - (a.Shots - 1) * 0.5f) * 0.22f : 0f;
                        float c = (float)Math.Cos(off), s = (float)Math.Sin(off);
                        float vx = m.Telegraph.DirX * c - m.Telegraph.DirY * s, vy = m.Telegraph.DirX * s + m.Telegraph.DirY * c;
                        var p = new HuntProjectile
                        {
                            Id = _nextId++, Owner = m.Id, OwnerKind = m.Kind, X = m.X + vx * m.Size, Y = m.Y + vy * m.Size,
                            VX = vx * a.ShotSpeed, VY = vy * a.ShotSpeed, Radius = a.LowShot ? 0.55f : _cfg.ShotRadius,
                            Power = a.Power, Atk = m.Atk, RangeLeft = a.Range + 2f, Low = a.LowShot, AtWard = m.Raider,
                        };
                        _shots.Add(p);
                        Emit(HuntEventKind.Shot, m.Id, 0f, false, p.X, p.Y, p.Id);
                    }
                    if (m.ShotsLeft <= 0)
                    {
                        m.HasTelegraph = false;
                        m.Phase = MonsterPhase.Recover;
                        m.PhaseT = 0f;
                    }
                    break;
                case MonsterMove.Leap:   // nhảy vọt tới vòng đỏ rồi đè xuống
                {
                    const float LeapTime = 0.42f;
                    m.LeapT += dt;
                    float k = Math.Min(1f, m.LeapT / LeapTime);
                    m.X = m.LeapFromX + (m.Telegraph.X - m.LeapFromX) * k;
                    m.Y = m.LeapFromY + (m.Telegraph.Y - m.LeapFromY) * k;
                    if (k < 1f) break;
                    m.HasTelegraph = false;
                    Emit(HuntEventKind.Slam, m.Id, m.Telegraph.Radius, false, m.X, m.Y, (int)a.Move);
                    if (m.Telegraph.Touches(h.X, h.Y, _cfg.HunterSize * 0.6f)) HurtHunter(a.Power, m.Atk, m, false);
                    else if (m.Telegraph.Distance(h.X, h.Y) <= _cfg.DodgeNear) Dodged(m.Id, (int)a.Move);
                    m.Phase = MonsterPhase.Recover;   // đáp xuống: khựng 1 lúc (hở để vồ)
                    m.PhaseT = 0f;
                    break;
                }
                case MonsterMove.Charge:   // lao dọc vệt đỏ, trúng bé 1 lần
                {
                    float step = Math.Min(m.ChargeLeft, a.ChargeSpeed * (m.Enraged ? _cfg.EnrageSpeed : 1f) * dt);
                    m.X += m.Telegraph.DirX * step;
                    m.Y += m.Telegraph.DirY * step;
                    m.ChargeLeft -= step;
                    if (!m.HitThisAttack && Dist(m.X, m.Y, h.X, h.Y) <= m.Size + _cfg.HunterSize * 0.8f && (!h.Invulnerable || h.Rolling || h.OnPath))
                    {
                        m.HitThisAttack = true;
                        HurtHunter(a.Power, m.Atk, m, false);
                    }
                    if (!m.WardHit && WardAlive && Dist(m.X, m.Y, WardX, WardY) <= m.Size + _cfg.WardSize)
                    {
                        m.WardHit = true;
                        HurtWard(a.Power, m.Atk, m);
                    }
                    bool rock = !m.Flying && Arena.HitsObstacle(m.X, m.Y, m.Size * 0.8f);
                    bool outside = !Arena.Inside(m.X, m.Y, m.Size) || rock;   // húc vào đá: dừng, choáng lâu hơn
                    if (m.ChargeLeft <= 1e-3f || outside)
                    {
                        ClampToArena(ref m.X, ref m.Y, m.Size, !m.Flying);
                        if (!m.HitThisAttack && m.Telegraph.Distance(h.X, h.Y) <= _cfg.DodgeNear) Dodged(m.Id, (int)a.Move);
                        m.HasTelegraph = false;
                        m.Phase = MonsterPhase.Recover;   // lao xong: choáng (dễ đánh)
                        m.PhaseT = rock ? -0.7f : 0f;
                    }
                    break;
                }
                default:
                    m.Phase = MonsterPhase.Recover;
                    m.PhaseT = 0f;
                    break;
            }
        }

        /// <summary>Đi tới bé (cắn / đập đất / lao húc) hoặc giữ khoảng cách để bắn; dơi bay lượn zíc zắc; bé ẩn mình thì lang thang.</summary>
        private void Steer(HuntMonster m, float dx, float dy, float dist, float edge, bool seen, float dt)
        {
            float speed = m.Def.Speed * (m.Enraged ? _cfg.EnrageSpeed : 1f);
            if (!seen)   // mất dấu bé: đi vòng vòng chậm
            {
                Walk(m, -dy * m.Strafe, dx * m.Strafe, speed * 0.4f, dt);
                return;
            }
            float ux = dist > 1e-4f ? dx / dist : 0f, uy = dist > 1e-4f ? dy / dist : 0f;
            if (m.Def.KeepDistance > 0f)   // quái bắn: giữ khoảng cách, đi ngang chút cho khó đoán
            {
                float want = m.Def.KeepDistance;
                if (dist > want + 0.4f) Walk(m, ux, uy, speed, dt);
                else if (dist < want - 0.6f) Walk(m, -ux, -uy, speed, dt);
                else Walk(m, -uy * m.Strafe, ux * m.Strafe, speed * 0.4f, dt);
                return;
            }
            MonsterAttackDef p = m.Def.Primary;
            float stop = p.Move == MonsterMove.Charge ? p.Range * 0.85f : p.Move == MonsterMove.Smash ? p.Range * 0.7f : p.Range * 0.6f;
            if (edge <= stop && !(p.Move == MonsterMove.Charge && edge < 1.4f)) return;   // đủ gần: đứng chờ ra đòn
            if (m.Flying)   // dơi: lượn zíc zắc
            {
                float w = (float)Math.Sin(Time * 5f + m.Id) * 0.7f;
                Walk(m, ux - uy * w, uy + ux * w, speed, dt);
                return;
            }
            Walk(m, ux, uy, speed, dt);
        }

        /// <summary>Đi bộ: quái đi đất vòng qua đá / nấm và lội nước chậm hơn; quái bay bay thẳng qua.</summary>
        private void Walk(HuntMonster m, float dx, float dy, float speed, float dt)
        {
            float d = (float)Math.Sqrt(dx * dx + dy * dy);
            if (d < 1e-5f) return;
            dx /= d;
            dy /= d;
            if (_path != null) speed *= _path.MonsterSpeed;
            if (!m.Flying)
            {
                Arena.Avoid(m.X, m.Y, m.Size, ref dx, ref dy, m.Strafe);
                speed *= Arena.SpeedAt(m.X, m.Y);
            }
            m.X += dx * speed * dt;
            m.Y += dy * speed * dt;
            if (m.Entered) ClampToArena(ref m.X, ref m.Y, m.Size, !m.Flying);
            else if (!m.Flying) Arena.PushOut(ref m.X, ref m.Y, m.Size);
        }

        private void SummonFor(HuntMonster boss)
        {
            int alive = 0;
            foreach (HuntMonster m in _monsters)
                if (m.IsAlive && m.Owner == boss.Id) alive++;
            int n = Math.Min(boss.Def.SummonCount, boss.Def.SummonCap - alive);
            if (n <= 0) return;
            for (int i = 0; i < n; i++)
            {
                HuntMonster nm = Spawn(boss.Def.Summon, 1, boss.Id, boss);
                if (_path != null) Thin(nm);
            }
            Emit(HuntEventKind.Summon, boss.Id, 0f, false, boss.X, boss.Y, n);
        }

        /// <summary>Quái không đứng chồng lên nhau, không đè lên bé (bé không bị đẩy: người chơi giữ quyền chạy).</summary>
        private void Separate()
        {
            Hunter h = Hunter;
            for (int i = 0; i < _monsters.Count; i++)
            {
                HuntMonster a = _monsters[i];
                if (!a.IsAlive || !a.Entered) continue;
                for (int j = i + 1; j < _monsters.Count; j++)
                {
                    HuntMonster b = _monsters[j];
                    if (!b.IsAlive || !b.Entered || a.Flying != b.Flying) continue;
                    float dx = b.X - a.X, dy = b.Y - a.Y, d = (float)Math.Sqrt(dx * dx + dy * dy);
                    float min = a.Size + b.Size;
                    if (d >= min) continue;
                    if (d < 1e-4f)
                    {
                        dx = 1f;
                        dy = 0f;
                        d = 1f;
                    }
                    float push = (min - d) * 0.5f;
                    float wa = a.Def.Boss ? 0.2f : 1f, wb = b.Def.Boss ? 0.2f : 1f;
                    if (a.Phase != MonsterPhase.Act)
                    {
                        a.X -= dx / d * push * wa;
                        a.Y -= dy / d * push * wa;
                    }
                    if (b.Phase != MonsterPhase.Act)
                    {
                        b.X += dx / d * push * wb;
                        b.Y += dy / d * push * wb;
                    }
                }
                if (a.Flying || a.Phase == MonsterPhase.Act) continue;
                if (WardAlive)   // không đứng đè lên tổ chim
                {
                    float wx = a.X - WardX, wy = a.Y - WardY, wd = (float)Math.Sqrt(wx * wx + wy * wy), wmin = a.Size + _cfg.WardSize;
                    if (wd < wmin && wd > 1e-4f)
                    {
                        a.X = WardX + wx / wd * wmin;
                        a.Y = WardY + wy / wd * wmin;
                    }
                }
                if (h.Dashing || h.OnPath || h.Action == HunterAction.Pounce) continue;   // bé lướt chém / đang vồ thì xuyên qua quái
                float hx = a.X - h.X, hy = a.Y - h.Y, hd = (float)Math.Sqrt(hx * hx + hy * hy);
                float hmin = a.Size + _cfg.HunterSize;
                if (hd < hmin && hd > 1e-4f)
                {
                    a.X = h.X + hx / hd * hmin;
                    a.Y = h.Y + hy / hd * hmin;
                }
                ClampToArena(ref a.X, ref a.Y, a.Size);
            }
        }

        private void Push(HuntMonster m, float dx, float dy, float distance)
        {
            float d = (float)Math.Sqrt(dx * dx + dy * dy);
            if (d < 1e-4f)
            {
                dx = 1f;
                dy = 0f;
                d = 1f;
            }
            m.X += dx / d * distance;
            m.Y += dy / d * distance;
            ClampToArena(ref m.X, ref m.Y, m.Size, !m.Flying);
            if (m.Phase == MonsterPhase.Windup) CancelWindup(m, 0.5f);
        }

        // ------------------------------------------------------------------ dụng cụ

        private float Edge(HuntMonster m) => Dist(m.X, m.Y, Hunter.X, Hunter.Y) - (m.Size + _cfg.HunterSize);

        private HuntMonster Nearest(float x, float y, float maxDist)
        {
            HuntMonster best = null;
            float bd = maxDist;
            foreach (HuntMonster m in _monsters)
            {
                if (!m.IsAlive || !m.Entered) continue;
                float d = Dist(m.X, m.Y, x, y) - m.Size;
                if (d < bd)
                {
                    bd = d;
                    best = m;
                }
            }
            return best;
        }

        private List<HuntMonster> NearestList(float x, float y, int count)
        {
            var list = new List<HuntMonster>();
            foreach (HuntMonster m in _monsters)
                if (m.IsAlive && m.Entered) list.Add(m);
            list.Sort((a, b) => Dist(a.X, a.Y, x, y).CompareTo(Dist(b.X, b.Y, x, y)));
            if (list.Count > count) list.RemoveRange(count, list.Count - count);
            return list;
        }

        /// <summary>Quái có nhiều quái khác quanh nó nhất (hố đen đặt ở đây).</summary>
        private HuntMonster Densest()
        {
            HuntMonster best = null;
            int bn = -1;
            foreach (HuntMonster a in _monsters)
            {
                if (!a.IsAlive || !a.Entered) continue;
                int n = 0;
                foreach (HuntMonster b in _monsters)
                    if (b.IsAlive && b.Entered && Dist(a.X, a.Y, b.X, b.Y) <= 2.2f) n++;
                if (n > bn || (n == bn && a.Def.Boss))
                {
                    bn = n;
                    best = a;
                }
            }
            return best;
        }

        /// <summary>Kéo về trong bãi (mép theo hình chương); `solid` = đi bộ trên đất, còn bị đá / nấm / gốc cây chặn.</summary>
        private void ClampToArena(ref float x, ref float y, float size, bool solid = true) => Arena.Clamp(ref x, ref y, size, solid);

        private static void Face(HuntMonster m, float dx, float dy)
        {
            float d = (float)Math.Sqrt(dx * dx + dy * dy);
            if (d < 1e-4f) return;
            m.FaceX = dx / d;
            m.FaceY = dy / d;
        }

        private static void Face(Hunter h, float dx, float dy) => HuntMath.Face(h, dx, dy);

        private static float Dist(float ax, float ay, float bx, float by) => HuntMath.Dist(ax, ay, bx, by);

        private static float Damage(float power, float atk, float def) => HuntMath.Damage(power, atk, def);

        private float Vary() => HuntMath.Vary(_rng.NextDouble());

        private static float Clamp(float v, float lo, float hi) => HuntMath.Clamp(v, lo, hi);

        private void Emit(HuntEventKind kind, int monster, float amount, bool crit, float x, float y, int value, HuntHitTag tag = HuntHitTag.None) =>
            (_stepping ? _events : _carry).Add(new HuntEvent { Kind = kind, Monster = monster, Amount = amount, Crit = crit, X = x, Y = y, Value = value, Tag = tag });
    }
}
