using System;
using System.Collections.Generic;

namespace PawAI.Battle
{
    /// <summary>
    /// G70 "Vẽ đường săn" (bản thử, chương 1): số liệu riêng của kiểu săn vẽ đường. <see cref="HuntConfig.Path"/> = null là kiểu cũ (kéo chạy).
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

        /// <summary>Trùm còn BossSealAt phần máu thì bật ấn hộ thể; phá hết thì sụp BossBreak giây.</summary>
        public float[] BossSealAt = { 0.8f, 0.52f, 0.25f };
        public Shape[][] BossSeals =
        {
            new[] { Shape.V, Shape.Circle, Shape.Caret },
            new[] { Shape.Z, Shape.Caret, Shape.Spiral },
            new[] { Shape.V, Shape.Z, Shape.Circle, Shape.Spiral },
        };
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

        // ---- đòn với xa của quái đàn (chỉ kiểu vẽ đường): bé lướt đi nhanh nên quái cắn sát người thì không bao giờ trúng

        /// <summary>Chất nhờn: nhảy đè vào chỗ bé đang đứng. Dơi: bổ nhào theo đường thẳng. Sát quá thì vẫn cắn như thường.</summary>
        public MonsterAttackDef SlimeLeap = new MonsterAttackDef
            { Move = MonsterMove.Leap, Range = 2.8f, Radius = 0.85f, Windup = 0.62f, Recover = 0.6f, Cooldown = 1.7f, Power = 3f };
        public MonsterAttackDef BatDive = new MonsterAttackDef
            { Move = MonsterMove.Charge, Range = 3.8f, Windup = 0.6f, Recover = 0.55f, Cooldown = 1.9f, Power = 2.4f, ChargeSpeed = 9f };

        private readonly Dictionary<MonsterKind, MonsterDef> _defs = new Dictionary<MonsterKind, MonsterDef>();

        /// <summary>Thông số loài khi săn kiểu này (sách quái gốc giữ nguyên).</summary>
        public MonsterDef DefOf(MonsterDef d)
        {
            MonsterAttackDef reach = d.Kind == MonsterKind.Slime ? SlimeLeap : d.Kind == MonsterKind.Bat ? BatDive : null;
            if (reach == null) return d;
            if (!_defs.TryGetValue(d.Kind, out MonsterDef mine)) _defs[d.Kind] = mine = d.WithReach(reach);
            return mine;
        }

        /// <summary>Nét dài `length` mét tốn bao nhiêu mực.</summary>
        public float InkCost(float length) => length <= InkFull ? length : InkFull + (length - InkFull) * InkCheap;

        /// <summary>`ink` mực vẽ được nét dài nhất bao nhiêu mét (ngược của <see cref="InkCost"/>, tối đa StrokeMax).</summary>
        public float InkReach(float ink) =>
            Math.Min(StrokeMax, ink <= InkFull || InkCheap <= 0f ? ink : InkFull + (ink - InkFull) / InkCheap);

        /// <summary>Bộ số cho 1 lần săn vẽ đường.</summary>
        public static HuntConfig Create() => new HuntConfig { Path = new HuntPathConfig() };

        /// <summary>Chương nào có kiểu vẽ đường (bản thử: chỉ chương 1).</summary>
        public static bool Has(int region) => region == 0;
    }

    /// <summary>
    /// Kịch bản quái cho kiểu vẽ đường: cùng màn, cùng mục tiêu, cùng loài với <see cref="HuntPlan.Create"/> nhưng quái kéo tới theo ĐỘI HÌNH
    /// (hàng dọc, cánh cung, vòng vây) để có hình mà vẽ. Con nào dư ra so với bản cũ là quái phụ (<see cref="HuntSpawn.Extra"/>):
    /// không tính sổ tay, hạt giống, nhiệm vụ, nên phần thưởng 2 kiểu bằng nhau.
    /// </summary>
    public static class HuntPathPlans
    {
        private const float Right = 0f, Left = (float)Math.PI;

        public static HuntPlan Create(int region, int number, bool boss, PawAI.Pet.PetStats reference)
        {
            HuntPlan old = HuntPlan.Create(region, number, boss, reference);
            if (!HuntPathConfig.Has(region)) return old;
            var budget = new Dictionary<MonsterKind, int>();
            foreach (HuntWave w in old.Waves)
                foreach (HuntSpawn s in w.Spawns)
                    budget[s.Kind] = (budget.TryGetValue(s.Kind, out int n) ? n : 0) + 1;
            old.Waves.Clear();
            Build(old);
            foreach (HuntWave w in old.Waves)
                for (int i = 0; i < w.Spawns.Count; i++)
                {
                    HuntSpawn s = w.Spawns[i];
                    int left = budget.TryGetValue(s.Kind, out int b) ? b : 0;
                    s.Extra = left <= 0;
                    budget[s.Kind] = left - 1;
                    w.Spawns[i] = s;
                }
            return old;
        }

        private static void Build(HuntPlan p)
        {
            const MonsterKind Slime = MonsterKind.Slime, Bat = MonsterKind.Bat;
            const Shape V = Shape.V, Hat = Shape.Caret, Bolt = Shape.Z, Round = Shape.Circle, Curl = Shape.Spiral;
            switch (p.Number)
            {
                case 1:   // hàng dọc, cánh cung để kéo nét dài; làm quen ấn V rồi ∧
                    p.PathAtk = 0.78f;   // màn đầu tiên: cho tay mới dễ thở
                    p.Waves.Add(Wave(Column(Slime, 6, Right, 0f), Column(Slime, 5, Left, 0.6f)));
                    p.Waves.Add(Wave(Seal(Bow(Slime, 4, Right, 0.8f, 0f), V), Bow(Slime, 8, Left, 1.7f, 0.8f)));
                    p.Waves.Add(Wave(Column(Slime, 6, Right + 0.35f, 0f), Seal(Bow(Slime, 4, Left, 0.9f, 0.5f), Hat), Column(Slime, 4, Left - 0.4f, 0.8f)));
                    p.Waves.Add(Wave(Ring(Slime, Slime, 12, 0f), Seal(Bow(Slime, 3, Right, 0.7f, 1f), V)));
                    p.Waves.Add(Wave(Seal(Bow(Slime, 4, Left, 0.8f, 0f), V), Seal(Bow(Slime, 4, Right, 0.8f, 0.2f), Hat), Bow(Slime, 8, Right, 1.8f, 1.2f)));
                    p.Waves.Add(Wave(Seal(Bow(Slime, 3, Left, 0.6f, 0f), V, Hat), Seal(Bow(Slime, 3, Right, 0.6f, 0.2f), Hat, V), Column(Slime, 6, Left + 0.5f, 1f), Column(Slime, 6, Right - 0.5f, 0.6f)));
                    break;
                case 2:   // dơi lượn nhanh, vòng vây; ấn tròn + ấn V
                    p.PathAtk = 0.84f;
                    p.Waves.Add(Wave(Bow(Bat, 8, Right, 1.6f, 0f), Column(Slime, 5, Left, 0.6f)));
                    p.Waves.Add(Wave(Seal(Ring(Slime, Slime, 5, 0f), Round), Column(Bat, 5, Left + 0.4f, 0.8f), Column(Bat, 5, Right - 0.4f, 0.8f)));
                    p.Waves.Add(Wave(Ring(Slime, Bat, 11, 0f), Seal(Bow(Bat, 4, Left, 0.9f, 1.2f), V)));
                    p.Waves.Add(Wave(Seal(Bow(Slime, 4, Right, 0.7f, 0f), Round), Seal(Bow(Bat, 4, Left, 0.8f, 0.4f), V), Column(Slime, 6, Left - 0.5f, 1f)));
                    p.Waves.Add(Wave(Bow(Bat, 9, Left, 1.8f, 0f), Seal(Column(Slime, 4, Right, 0.6f), Hat)));
                    p.Waves.Add(Wave(Seal(Ring(Bat, Slime, 6, 0f), Round, V), Column(Bat, 6, Right + 0.5f, 1.2f), Column(Slime, 5, Left - 0.5f, 0.8f)));
                    break;
                case 3:   // hái quả giữa đàn: từng tốp kéo tới mãi; ấn Z
                    p.GoalCount = 20;
                    p.Waves.Add(Wave(Column(Slime, 7, Right, 0f), Seal(Bow(Bat, 3, Left, 0.7f, 0.8f), Bolt)));
                    p.Waves.Add(Wave(Bow(Bat, 7, Left, 1.6f, 0f), Seal(Bow(Slime, 3, Right, 0.6f, 0.6f), Bolt)));
                    p.Waves.Add(Wave(Bow(Slime, 8, Right - 0.4f, 1.7f, 0f), Seal(Bow(Slime, 3, Left, 0.6f, 0.6f), V)));
                    p.Waves.Add(Wave(Column(Bat, 6, Right + 0.4f, 0f), Seal(Bow(Slime, 3, Left, 0.7f, 0.4f), Round, Bolt)));
                    break;
                case 4:   // (bé Child: đàn cắn nhẹ hơn 1 chút vì có nhiều con mang ấn cùng lúc) đầu đàn đeo 3 lớp ấn + vệ sĩ
                    p.PathAtk = 0.72f;
                    p.Waves.Add(Wave(Column(Slime, 6, Right, 0f), Seal(Bow(Bat, 4, Left, 0.8f, 0.5f), Hat), Column(Bat, 5, Left + 0.6f, 0.6f)));
                    p.Waves.Add(Wave(Ring(Bat, Slime, 11, 0f), Seal(Bow(Slime, 4, Right, 0.8f, 1f), Bolt)));
                    p.Waves.Add(Wave(Seal(Column(Bat, 4, Right - 0.5f, 0f), Round), Seal(Column(Slime, 4, Left + 0.3f, 0.3f), Hat), Bow(Slime, 8, Left, 1.7f, 1f)));
                    p.Waves.Add(Wave(Seal(Bow(Slime, 4, Right, 0.8f, 0f), Bolt, Hat), Bow(Bat, 9, Left, 1.8f, 0.6f)));
                    p.Waves.Add(Wave(Seal(Elite(Slime, Right), Hat, Bolt, Round), Bow(Slime, 7, Right, 1.4f, 0.4f), Seal(Bow(Bat, 4, Left, 0.9f, 1.5f), Bolt), Bow(Bat, 6, Left, 1.7f, 1.5f)));
                    break;
                case 5:   // giữ tổ: quái cướp tổ mang ấn, không phá kịp thì tổ bị cắn; thêm ấn xoắn
                    p.PathAtk = 0.75f;
                    p.Waves.Add(Wave(Raid(Column(Slime, 6, Right, 0f), 2), Seal(Raid(Bow(Bat, 4, Left, 0.8f, 0.8f), 2), Hat)));
                    p.Waves.Add(Wave(Seal(Raid(Bow(Slime, 4, Left, 0.8f, 0f), 2), Curl), Bow(Bat, 8, Right, 1.6f, 0.8f)));
                    p.Waves.Add(Wave(Raid(Ring(Slime, Bat, 11, 0f), 3), Seal(Bow(Bat, 4, Right, 0.8f, 1.2f), V)));
                    p.Waves.Add(Wave(Seal(Raid(Column(Bat, 4, Right, 0f), 2), Bolt), Raid(Column(Slime, 6, Left - 0.3f, 0.5f), 3), Bow(Bat, 5, Right, 1.6f, 1f)));
                    p.Waves.Add(Wave(Seal(Raid(Column(Slime, 4, Right - 0.4f, 0f), 2), Curl, Bolt), Seal(Raid(Column(Bat, 4, Left, 0.5f), 2), Hat), Bow(Bat, 8, Left, 1.8f, 1.2f)));
                    break;
                default:   // trùm: 2 đàn trước, rồi trùm + 2 cánh; trùm tự bật ấn hộ thể 3 lần
                    p.PathAtk = 0.56f;
                    p.Waves.Add(Wave(Bow(Slime, 7, Right, 1.6f, 0f), Seal(Bow(Bat, 4, Left, 0.8f, 0.6f), V)));
                    p.Waves.Add(Wave(Column(Bat, 6, Left, 0f), Seal(Bow(Slime, 4, Right, 0.8f, 0.5f), Bolt), Column(Slime, 5, Right + 0.6f, 0.6f)));
                    p.Waves.Add(Wave(One(MonsterKind.KingSlime, Right, 0f), Bow(Slime, 6, Left, 1.5f, 1.2f), Seal(Bow(Bat, 4, Left + 0.7f, 0.7f, 1.5f), Hat)));
                    break;
            }
        }

        /// <summary>Cả nhóm mang ấn (nhiều hình = nhiều lớp, vẽ lần lượt).</summary>
        private static List<HuntSpawn> Seal(List<HuntSpawn> g, params Shape[] seals)
        {
            for (int i = 0; i < g.Count; i++)
            {
                HuntSpawn s = g[i];
                s.Seals = seals;
                g[i] = s;
            }
            return g;
        }

        private static HuntWave Wave(params List<HuntSpawn>[] groups)
        {
            var w = new HuntWave();
            foreach (List<HuntSpawn> g in groups) w.Spawns.AddRange(g);
            return w;
        }

        private static List<HuntSpawn> One(MonsterKind kind, float angle, float delay) =>
            new List<HuntSpawn> { new HuntSpawn { Kind = kind, Placed = true, Angle = angle, Side = Math.Cos(angle) >= 0 ? 1 : -1, Delay = delay } };

        private static List<HuntSpawn> Elite(MonsterKind kind, float angle)
        {
            List<HuntSpawn> one = One(kind, angle, 0f);
            HuntSpawn s = one[0];
            s.Elite = true;
            one[0] = s;
            return one;
        }

        /// <summary>Hàng dọc: con sau nối đuôi con trước.</summary>
        private static List<HuntSpawn> Column(MonsterKind kind, int n, float angle, float delay)
        {
            var g = new List<HuntSpawn>();
            for (int i = 0; i < n; i++)
                g.Add(new HuntSpawn { Kind = kind, Placed = true, Angle = angle, Back = i * 0.85f, Side = Math.Cos(angle) >= 0 ? 1 : -1, Delay = i == 0 ? delay : 0f });
            return g;
        }

        /// <summary>Cánh cung: dàn ngang trong góc `spread` (rad) quanh hướng `angle`.</summary>
        private static List<HuntSpawn> Bow(MonsterKind kind, int n, float angle, float spread, float delay)
        {
            var g = new List<HuntSpawn>();
            for (int i = 0; i < n; i++)
            {
                float a = angle + (n > 1 ? (i / (float)(n - 1) - 0.5f) * spread : 0f);
                g.Add(new HuntSpawn { Kind = kind, Placed = true, Angle = a, Side = Math.Cos(angle) >= 0 ? 1 : -1, Delay = i == 0 ? delay : 0f });
            }
            return g;
        }

        /// <summary>Vòng vây: 2 loài xen kẽ khắp vòng (chừa phía trước mặt camera và lưng đồi).</summary>
        private static List<HuntSpawn> Ring(MonsterKind a, MonsterKind b, int n, float delay)
        {
            var g = new List<HuntSpawn>();
            int right = (n + 1) / 2;
            for (int i = 0; i < n; i++)
            {
                bool r = i < right;
                int k = r ? i : i - right, m = r ? right : n - right;
                float t = m > 1 ? k / (float)(m - 1) * 2f - 1f : 0f;
                g.Add(new HuntSpawn { Kind = i % 2 == 0 ? a : b, Placed = true, Angle = (r ? Right : Left) + t * 1.2f, Side = r ? 1 : -1, Delay = i == 0 ? delay : 0f });
            }
            return g;
        }

        /// <summary>Mỗi `every` con thì 1 con là quái cướp tổ.</summary>
        private static List<HuntSpawn> Raid(List<HuntSpawn> g, int every)
        {
            for (int i = 0; i < g.Count; i += every)
            {
                HuntSpawn s = g[i];
                s.Raider = true;
                g[i] = s;
            }
            return g;
        }
    }
}
