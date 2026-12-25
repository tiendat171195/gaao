using System;
using System.Collections.Generic;

namespace PawAI.Battle
{
    /// <summary>
    /// "Vẽ đường săn" (G70, từ G75 là cách chơi duy nhất của Săn quái): số liệu của nét vẽ, mực, hình, ấn, đàn quái.
    /// Vẽ 1 đường = bé lao theo, chém mọi con trên đường, xong đường thì nhát kết nổ cùng lúc; khoanh kín = gom đàn rồi tung chiêu;
    /// vuốt nhanh vào chỗ trống = lướt né. Không vẽ thì bé tự cào con gần nhất.
    /// </summary>
    public sealed class HuntPathConfig
    {
        // ---- mực (đường vẽ được dài bao nhiêu)

        /// <summary>Mực đầy (m) / mỗi giây đầy lại bao nhiêu (lúc không vẽ, không chạy) / 1 nét tốn ít nhất bao nhiêu / quái gục trả lại bao nhiêu.</summary>
        public float InkMax = 12f;
        public float InkRegen = 2.7f;

        /// <summary>Lúc bé đang chạy theo nét thì mực đầy lại bằng bấy nhiêu phần (vẽ nối liền tay được).</summary>
        public float InkRunShare = 0.6f;
        public float InkMinCost = 1.4f;

        /// <summary>
        /// Nét dài rẻ dần: InkFull mét đầu tốn 1 mực mỗi mét, phần sau chỉ tốn InkCheap. Nhờ vậy khoanh 1 vòng quanh đàn (≈ 10 m) không bị cạn
        /// mực giữa chừng, và 1 nét dài qua cả đàn lợi hơn nhiều nét vụn. StrokeMax = dài nhất 1 nét.
        /// </summary>
        public float InkFull = 4f;
        public float InkCheap = 0.5f;
        public float StrokeMax = 14f;
        public float InkOnKill = 0.35f;
        public float InkOnPerfect = 4f;

        /// <summary>Khoanh trúng từ LoopInkFrom con: mỗi con trong vòng trả lại bấy nhiêu mực (vòng to tốn nhiều mực nên phải bõ).</summary>
        public int LoopInkFrom = 3;
        public float InkPerRoped = 0.6f;

        /// <summary>G74: vẽ ra hình (đang sẵn sàng, hoặc đúng ấn trên đầu quái) thì tốn mực cố định, vẽ to nhỏ gì cũng vậy, hết mực vẫn vẽ được: hình đã có hồi riêng.</summary>
        public float ShapeInk = 1.4f;

        // ---- lúc đang vẽ: quái chậm lại cho kịp ngắm

        public float DrawScale = 0.25f;

        /// <summary>Chậm trọn bấy nhiêu giây đầu của nét, rồi trong DrawFade giây sau quái nhanh dần về như thường (không vẽ mãi để ngưng giờ được).</summary>
        public float DrawSeconds = 1.1f;
        public float DrawFade = 0.7f;

        // ---- chạy theo đường

        public float RunSpeed = 17f;

        /// <summary>Chém trúng khi thân quái cách đường chạy ≤ bấy nhiêu (m, ngoài bề ngang thân bé).</summary>
        public float SlashReach = 0.28f;
        public float SlashPower = 1.3f;

        /// <summary>Nhát thứ n trong cùng nét mạnh thêm ChainStep mỗi nhát, tối đa ChainMax lần.</summary>
        public float ChainStep = 0.12f;
        public float ChainMax = 1.8f;

        /// <summary>Cùng con quái, đường vòng lại phải đi thêm bấy nhiêu mét (+ bề ngang con quái) mới chém được nhát nữa.</summary>
        public float RehitDistance = 1.2f;

        /// <summary>Quái bị chém khựng lại chờ nhát kết. Đứng yên thêm bấy nhiêu giây sau khi chạy xong thì nhát kết nổ (từ FinishFrom con trở lên).</summary>
        public float CutFreeze = 0.45f;
        public float FinishDelay = 0.16f;
        public int FinishFrom = 2;
        public float FinishPower = 0.7f;
        public float FinishStep = 0.18f;
        public float FinishMax = 2.2f;
        public float RageOnSweep = 2f;

        /// <summary>Chạy xong còn bấy nhiêu giây chưa bị trúng đòn.</summary>
        public float SafeAfter = 0.12f;

        /// <summary>Không vẽ: bé tự lao tới cào con trong bấy nhiêu mét (xa hơn kiểu cũ, để lúc người chơi ngắm trận vẫn có đòn).</summary>
        public float AutoRange = 4.5f;

        /// <summary>Chỉnh nhát chém theo hệ (None, Fire, Water, Light, Steel, Shadow): Nước cào nhẹ tay lại gặp chất nhờn kháng nước ở chương 1.</summary>
        public float[] ElementMul = { 1f, 1f, 1.4f, 1f, 1f, 1.1f };

        // ---- vuốt né

        /// <summary>
        /// Nét vẽ xong trong FlickSeconds giây, gần thẳng = lướt né theo hướng vuốt (dài FlickMin..FlickMax mét) khi không trúng con nào, hoặc khi
        /// bé đang đứng trong vùng đỏ (lúc đó vuốt là để thoát thân, có quẹt ngang con quái cũng vẫn là né).
        /// </summary>
        public float FlickSeconds = 0.34f;
        public float FlickStraight = 0.85f;
        public float FlickMin = 2f;
        public float FlickMax = 3.2f;

        /// <summary>Né chuẩn: đòn tới trong PerfectRun giây đầu của cú chạy, hoặc đang đứng trong vùng đỏ mà chạy ra khi đòn còn ≤ PerfectLeave giây.</summary>
        public float PerfectRun = 0.25f;
        public float PerfectLeave = 0.55f;
        public float WitchSeconds = 1.1f;

        // ---- khoanh tròn

        public float LoopMinLength = 3f;
        public float LoopMinArea = 0.75f;

        /// <summary>2 đầu vòng cách nhau ≤ LoopClose mét (hoặc ≤ LoopCloseShare chiều dài) là coi như kín; tròn ≥ LoopRound mới tính (1 = tròn đều).</summary>
        public float LoopClose = 0.7f;
        public float LoopCloseShare = 0.16f;
        public float LoopRound = 0.42f;

        /// <summary>Gom đàn vào tâm vòng trong PullSeconds giây rồi mới tung chiêu. Trùm / đầu đàn chỉ bị kéo nhẹ.</summary>
        public float PullSeconds = 0.26f;

        /// <summary>Chưa có chiêu hệ / đang hồi: bé xoáy cào cả đàn.</summary>
        public float WhirlPower = 1.9f;
        public float WhirlStep = 0.1f;
        public float WhirlMax = 1.7f;
        public float WhirlStun = 0.7f;

        // ---- G71 đọc hình (G74: HuntGlyph)

        /// <summary>Nét ngắn hơn thì không phải hình: GlyphMin tính bằng bề cao màn hình (điểm ngón tay), ShapeMinLength bằng mét bãi (test, máy chơi). ViewSquash = bề dọc bãi nhìn trên màn hình.</summary>
        public float GlyphMin = 0.07f;
        public float ShapeMinLength = 1.8f;
        public float ViewSquash = 0.7f;

        /// <summary>Vẽ nối: tối đa mấy nét chờ bé chạy.</summary>
        public int QueueMax = 3;

        // ---- G71 ấn

        /// <summary>Còn ấn: đòn thường chỉ ăn bấy nhiêu phần. Vỡ lớp cuối: nổ SealBurst (mỗi lớp thêm SealLayer), lây SealSplashPower trong SealSplash mét, choáng SealStun giây.</summary>
        public float SealArmor = 0.12f;

        /// <summary>Quái vào bãi bấy nhiêu giây thì ấn mới hiện (lúc đó mới phá được).</summary>
        public float SealShowSeconds = 1f;
        public float SealBurst = 3f;
        public float SealLayer = 0.35f;
        public float SealSplash = 1.5f;
        public float SealSplashPower = 1f;
        public float SealStun = 1.1f;
        public float InkPerSeal = 0.8f;

        /// <summary>Trùm còn BossSealAt phần máu thì bật ấn hộ thể; phá hết thì sụp BossBreak giây. Mỗi trùm 1 bộ hình riêng (<see cref="BossSealsOf"/>).</summary>
        public float[] BossSealAt = { 0.8f, 0.52f, 0.25f };

        private static readonly Shape[][] SlimeKingSeals =
        {
            new[] { Shape.V, Shape.Circle, Shape.Caret },
            new[] { Shape.Z, Shape.Caret, Shape.Spiral },
            new[] { Shape.V, Shape.Z, Shape.Circle, Shape.Spiral },
        };
        private static readonly Shape[][] MushroomKingSeals =   // hay gom, hay xoáy: bào tử bay vòng
        {
            new[] { Shape.Circle, Shape.Z, Shape.Spiral },
            new[] { Shape.Spiral, Shape.V, Shape.Circle, Shape.Caret },
            new[] { Shape.Z, Shape.Spiral, Shape.V, Shape.Circle },
        };
        private static readonly Shape[][] StoneSeals =   // đá thì phải nện: mỗi lần bật đều có V
        {
            new[] { Shape.V, Shape.Z, Shape.V },
            new[] { Shape.Caret, Shape.V, Shape.Spiral, Shape.Z },
            new[] { Shape.V, Shape.Circle, Shape.Caret, Shape.Z, Shape.V },
        };

        public static Shape[][] BossSealsOf(MonsterKind boss)
        {
            switch (boss)
            {
                case MonsterKind.MushroomKing: return MushroomKingSeals;
                case MonsterKind.StoneGolem:
                case MonsterKind.CrystalGolem: return StoneSeals;
                default: return SlimeKingSeals;
            }
        }

        public float BossBreak = 3f;

        // ---- G71 đòn của hình

        public float SlamRadius = 1.6f, SlamPower = 1.5f, SlamStun = 0.4f;
        public float TossRadius = 2f, TossPower = 0.7f, TossStun = 1.5f;
        public int ZapCount = 6;
        public float ZapFirst = 5.5f, ZapRange = 3.4f, ZapPower = 1.1f, ZapStun = 0.3f;
        public float TwisterSeconds = 2.8f, TwisterRadius = 2.3f, TwisterEvery = 0.4f, TwisterPower = 0.45f, TwisterPull = 3.2f;

        // ---- G74 hồi chiêu: mỗi hình có hồi riêng (giây). Đang hồi vẫn vẽ để PHÁ ẤN được, chỉ là không ra đòn của hình.

        public float SlamCooldown = 4f, TossCooldown = 6f, ZapCooldown = 6f, TwisterCooldown = 11f, GatherCooldown = 4.5f;

        /// <summary>Chiêu hệ hồi lâu gấp bấy nhiêu lần sách chiêu; Nộ đầy chậm còn bấy nhiêu phần (Tuyệt chiêu là để dành, không phải bấm liên tục).</summary>
        public float SkillCooldownMul = 2f;
        public float RageShare = 0.28f;

        public float CooldownOf(Shape s)
        {
            switch (s)
            {
                case Shape.V: return SlamCooldown;
                case Shape.Caret: return TossCooldown;
                case Shape.Z: return ZapCooldown;
                case Shape.Spiral: return TwisterCooldown;
                case Shape.Circle: return GatherCooldown;
                default: return 0f;
            }
        }

        // ---- G74 chạm để chạy

        /// <summary>
        /// Chạm bãi: bé chạy tới đó (m/s), không tốn mực, vẫn có thể trúng đòn. Tới nơi thì giữ chỗ StaySeconds giây: chỉ cào con sát trong StayReach mét,
        /// không tự lao đi. Chạm quái: chạy tới đánh đúng con đó tới khi nó gục.
        /// </summary>
        public float WalkSpeed = 6.8f;
        public float StaySeconds = 1.6f;
        public float StayReach = 0.9f;

        // ---- G71 nhịp vẽ

        public int FlowMax = 12;
        public float FlowStep = 0.045f;

        /// <summary>Bé trúng đòn thì tụt bấy nhiêu nhịp.</summary>
        public int FlowHurt = 4;
        public float FlowSeconds = 2.2f;
        public float FlowFade = 0.5f;

        // ---- G71 Bão nét

        public float StormMax = 100f, StormOnKill = 1.1f, StormOnSeal = 2f, StormOnCut = 0.3f;
        public float StormSeconds = 4.5f, StormScale = 0.3f, StormReach = 0.25f, StormGap = 0.16f, StormPower = 0.8f, StormBlast = 1.8f;
        public int StormSealHits = 3;

        // ---- đàn quái (đông, ập tới dồn dập)

        /// <summary>Bé tự cào nhẹ tay hơn kiểu cũ: đánh chính là bằng nét vẽ.</summary>
        public float AutoPower = 0.6f;

        /// <summary>Trên bãi cùng lúc tối đa bấy nhiêu con (đủ đông, máy yếu vẫn chạy nổi).</summary>
        public int MaxAlive = 14;

        /// <summary>
        /// Bé khoẻ hơn mức chuẩn của màn bao nhiêu thì đàn quái trâu / cắn đau theo bấy nhiêu phần (0 = không, 1 = theo kịp hẳn): bé Adult
        /// quay lại chương 1 vẫn phải vẽ, mà nuôi bé khoẻ vẫn lợi. Bé yếu hơn mức chuẩn thì quái không yếu đi.
        /// </summary>
        public float MatchHp = 0.8f;
        public float MatchAtk = 0.7f;

        public float SwarmHp = 2.2f;
        public float SwarmAtk = 1.6f;
        public float BossHp = 1.4f;
        public float EliteHp = 1.5f;
        public float BossAtk = 1.1f;
        public float MonsterSpeed = 1.7f;

        /// <summary>Cùng lúc tối đa mấy con lấy đà (đông mà không loạn; trùm không tính).</summary>
        public int MaxWindups = 6;

        /// <summary>Còn ≤ bấy nhiêu con thì đợt sau kéo tới luôn, nghỉ WaveBreak giây.</summary>
        public int NextWaveAt = 5;
        public float WaveBreak = 0.2f;
        public float StartDelay = 0.3f;

        // ---- màn hái quả: quả mọc theo dãy

        public int TrailCount = 4;
        public float TrailGap = 1.15f;
        public float TrailEvery = 0.5f;

        /// <summary>G74: dãy quả kế chỉ mọc sau khi hạ thêm TrailKills con (hoặc quá TrailWait giây): giờ chạm là chạy nhặt được, phải vừa đánh vừa hái.</summary>
        public int TrailKills = 5;
        public float TrailWait = 12f;
        public float FruitHeal = 0.015f;
        public int CollectRefill = 2;

        // ---- điểm tập (vẫn trong trần mỗi lần săn của HuntConfig)

        /// <summary>Quét ≥ SweepFrom con trong 1 nét: thêm bấy nhiêu điểm Sức mạnh mỗi nét.</summary>
        public int SweepFrom = 5;
        public float SweepStrength = 0.2f;

        // ---- đòn với xa của quái đàn : bé lướt đi nhanh nên quái cắn sát người thì không bao giờ trúng

        /// <summary>Chất nhờn: nhảy đè vào chỗ bé đang đứng. Dơi: bổ nhào theo đường thẳng. Sát quá thì vẫn cắn như thường.</summary>
        public MonsterAttackDef SlimeLeap = new MonsterAttackDef
            { Move = MonsterMove.Leap, Range = 2.8f, Radius = 0.85f, Windup = 0.62f, Recover = 0.6f, Cooldown = 1.7f, Power = 3f };
        public MonsterAttackDef BatDive = new MonsterAttackDef
            { Move = MonsterMove.Charge, Range = 3.8f, Windup = 0.6f, Recover = 0.55f, Cooldown = 1.9f, Power = 2.4f, ChargeSpeed = 9f };

        /// <summary>Đá Rêu: cuộn tròn lăn tới theo đường thẳng (đứng gần thì đập đất như thường). Máu bớt lại vì giờ đi cả bầy.</summary>
        public MonsterAttackDef GolemRoll = new MonsterAttackDef
            { Move = MonsterMove.Charge, Range = 4.2f, Windup = 0.9f, Recover = 1f, Cooldown = 2.8f, Power = 3.4f, ChargeSpeed = 6.5f };
        public float GolemHp = 0.5f;

        /// <summary>Người Đá Sương thủ dày sẵn rồi: bớt máu cho trận trùm khỏi lê thê.</summary>
        public float StoneHp = 0.82f;

        private readonly Dictionary<MonsterKind, MonsterDef> _defs = new Dictionary<MonsterKind, MonsterDef>();

        /// <summary>Thông số loài khi săn kiểu này (sách quái gốc giữ nguyên).</summary>
        public MonsterDef DefOf(MonsterDef d)
        {
            MonsterAttackDef reach = d.Kind == MonsterKind.Slime ? SlimeLeap : d.Kind == MonsterKind.Bat ? BatDive : d.Kind == MonsterKind.Golem ? GolemRoll : null;
            if (reach == null) return d;
            if (!_defs.TryGetValue(d.Kind, out MonsterDef mine)) _defs[d.Kind] = mine = d.WithReach(reach);
            return mine;
        }

        /// <summary>Máu 1 con khi đi cả đàn (so với sách quái).</summary>
        public float HpOf(HuntMonster m) =>
            (m.Def.Boss ? BossHp : m.Elite ? EliteHp : SwarmHp) * (m.Kind == MonsterKind.Golem && !m.Elite ? GolemHp : m.Kind == MonsterKind.StoneGolem ? StoneHp : 1f);

        /// <summary>Nét dài `length` mét tốn bao nhiêu mực.</summary>
        public float InkCost(float length) => length <= InkFull ? length : InkFull + (length - InkFull) * InkCheap;

        /// <summary>`ink` mực vẽ được nét dài nhất bao nhiêu mét (ngược của <see cref="InkCost"/>, tối đa StrokeMax).</summary>
        public float InkReach(float ink) =>
            Math.Min(StrokeMax, ink <= InkFull || InkCheap <= 0f ? ink : InkFull + (ink - InkFull) / InkCheap);
    }
}
