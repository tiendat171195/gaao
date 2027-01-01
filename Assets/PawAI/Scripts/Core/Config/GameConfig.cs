using System;

namespace PawAI.Core
{
    /// <summary>
    /// Mọi con số cân bằng game ở 1 chỗ. Hiện lấy giá trị mặc định trong code;
    /// sau này đọc từ file JSON để chỉnh số mà không phải sửa code.
    /// </summary>
    public sealed class GameConfig
    {
        public NeedsConfig Needs = new NeedsConfig();
        public HealthConfig Health = new HealthConfig();
        public EvolutionConfig Evolution = new EvolutionConfig();
        public StatsConfig Stats = new StatsConfig();
        public EconomyConfig Economy = new EconomyConfig();
        public RankConfig Rank = new RankConfig();
        public MatchmakingConfig Matchmaking = new MatchmakingConfig();
        public PerksConfig Perks = new PerksConfig();
        public BondConfig Bond = new BondConfig();

        public static GameConfig CreateDefault() => new GameConfig();
    }

    /// <summary>
    /// Tình thân giữa bạn và bé (Phase 12.1) — GDD G27. Chăm bé mỗi ngày thì thân dần; mỗi cấp mở 1 điều mới
    /// (bé ra chào, bé tặng quà, bé an tâm nên hao chậm hơn, bé tự làm trò...). Không đổi chỉ số trận (PvP công bằng).
    /// </summary>
    public sealed class BondConfig
    {
        /// <summary>Điểm cần cho từng cấp: Mới quen / Quen thuộc / Thân thiết / Gắn bó / Thương lắm / Tri kỷ.</summary>
        public float[] LevelAt = { 0f, 30f, 90f, 180f, 320f, 500f };

        /// <summary>Lên cấp được bấy nhiêu Coin (mỗi cấp 1 lần).</summary>
        public int[] LevelCoins = { 0, 10, 20, 30, 40, 60 };

        /// <summary>Mỗi ngày nhận tối đa bấy nhiêu điểm: chăm đều mỗi ngày quý hơn cày 1 ngày.</summary>
        public float DailyCap = 45f;

        /// <summary>Mỗi loại việc cộng tối đa bấy nhiêu điểm 1 ngày: làm đủ thứ việc cho bé mới nhanh thân.</summary>
        public float SourceDailyCap = 15f;

        /// <summary>
        /// Điểm mỗi lần, theo thứ tự BondSource: cho ăn, tắm, vuốt ve, cho ngủ, lau người (lúc ốm), chơi đồ chơi, ăn quả vườn,
        /// món khoái, làm trò, thuộc trò mới, đi dạo, bé ra chào, ngồi ghế nghỉ, tập ở sân tập, hiểu ý bé (Phase 13.1), ăn món bạn nấu (13.4).
        /// </summary>
        public float[] Points = { 3f, 3f, 2f, 2f, 3f, 3f, 2f, 5f, 2f, 8f, 6f, 5f, 1f, 1f, 4f, 4f };

        /// <summary>Vuốt ve / chơi liên tục: 2 lần được cộng cách nhau ít nhất bấy nhiêu giây.</summary>
        public float PetGapSeconds = 15f;
        public float PlayGapSeconds = 8f;

        /// <summary>Cả ngày không chăm bé: mất bấy nhiêu điểm mỗi ngày (tính tối đa MaxMissedDays ngày). Không bao giờ tụt cấp.</summary>
        public float MissedDayPenalty = 4f;
        public int MaxMissedDays = 3;

        // ---- mở theo cấp ----
        /// <summary>Từ cấp này, mỗi ngày lần đầu vào vườn bé chạy ra chào bạn (vui + điểm).</summary>
        public int GreetLevel = 1;
        public float GreetMood = 8f;

        /// <summary>Từ cấp này, mỗi ngày bé mang 1 món quà nhỏ tặng bạn: ít Coin, đôi khi kèm hạt giống. Tri kỷ: quà gấp đôi.</summary>
        public int GiftLevel = 2;
        public int GiftCoinsMin = 3;
        public int GiftCoinsMax = 6;
        public float GiftSeedChance = 0.15f;
        public int DoubleGiftLevel = 5;

        /// <summary>Từ cấp này bé an tâm: cả 4 nhu cầu hao chậm hơn PerkCut. Tri kỷ (SoulLevel): chậm hơn SoulCut.</summary>
        public int PerkLevel = 3;
        public float PerkCut = 0.05f;
        public int SoulLevel = 5;
        public float SoulCut = 0.1f;

        /// <summary>Từ cấp này, lúc vui bé tự làm trò đã thuộc cho bạn xem.</summary>
        public int SpontaneousTrickLevel = 4;

        // ---- món khoái (theo tính cách) ----
        /// <summary>Ăn đúng quả khoái / chơi đúng đồ chơi khoái: vui thêm bấy nhiêu.</summary>
        public float FavoriteFruitMood = 10f;
        public float FavoriteToyMood = 3f;

        // ---- bé nuôi từ trước Phase 12 ----
        /// <summary>Bé cũ chưa có tình thân: mỗi ngày tuổi được bấy nhiêu điểm × CareScore / 100, tối đa tới cấp BackfillMaxLevel.</summary>
        public float BackfillPerDay = 15f;
        public int BackfillMaxLevel = 3;
    }

    /// <summary>
    /// Tác dụng của đồ đã mua (Phase 8.4) — GDD G20. "Cắt" = nhu cầu hao chậm đi bấy nhiêu phần (0,15 = chậm 15%).
    /// Chỉ đổi chuyện chăm sóc trong vườn, KHÔNG đổi chỉ số trận (PvP công bằng). Áp dụng cả lúc tắt app (tính bù) và lúc hẹn thông báo.
    /// </summary>
    public sealed class PerksConfig
    {
        // ---- đồ trang trí: có trong vườn là có tác dụng ----
        /// <summary>Ghế gỗ: bé hay ra ghế ngồi nghỉ => năng lượng (lúc thức) hao chậm hơn.</summary>
        public float BenchEnergyCut = 0.15f;

        /// <summary>Vòm hoa: hoa thơm, bướm bay quanh vườn => vui hao chậm hơn.</summary>
        public float FlowerArchMoodCut = 0.15f;

        /// <summary>Dây đèn lồng: ánh đèn ấm, bé ngủ ngon => ngủ hồi năng lượng nhanh hơn bấy nhiêu phần.</summary>
        public float LanternsSleepBoost = 0.25f;

        // ---- phụ kiện: chỉ món đang đeo ----
        /// <summary>Nơ: bé thấy mình xinh => vui hao chậm hơn.</summary>
        public float BowMoodCut = 0.1f;

        /// <summary>Mũ len: ấm đầu => năng lượng hao chậm hơn.</summary>
        public float BeanieEnergyCut = 0.1f;

        /// <summary>Khăn quàng: ấm bụng => no hao chậm hơn.</summary>
        public float ScarfSatietyCut = 0.1f;

        /// <summary>Vương miện: cả 4 nhu cầu hao chậm hơn 1 chút.</summary>
        public float CrownAllCut = 0.05f;

        /// <summary>Nhiều món cộng dồn thì mỗi nhu cầu cắt tối đa bấy nhiêu.</summary>
        public float MaxCut = 0.4f;
    }

    /// <summary>4 nhu cầu ẩn (thang 0–100), giảm theo giờ thực — GDD mục G1, G2.</summary>
    public sealed class NeedsConfig
    {
        /// <summary>No bụng giảm mỗi giờ (~25 giờ từ đầy tới cạn).</summary>
        public float SatietyDecayPerHour = 4f;

        /// <summary>Sạch sẽ giảm mỗi giờ (~33 giờ).</summary>
        public float HygieneDecayPerHour = 3f;

        /// <summary>Năng lượng giảm mỗi giờ khi thức.</summary>
        public float EnergyDecayPerHour = 4f;

        /// <summary>Năng lượng hồi mỗi giờ khi ngủ.</summary>
        public float EnergyRegenPerHour = 15f;

        /// <summary>Vui vẻ giảm mỗi giờ.</summary>
        public float MoodDecayPerHour = 3.5f;

        /// <summary>"Chăm đủ" = cả 4 nhu cầu >= ngưỡng này cùng lúc. Chăm đủ thì đồng hồ bỏ bê về 0 (GDD G2).</summary>
        public float FullCareThreshold = 60f;

        /// <summary>Giá trị 4 nhu cầu lúc thú mới nở.</summary>
        public float StartValue = 80f;

        /// <summary>Lưới đỡ người mới (Phase 23): bé dưới bấy nhiêu giờ tuổi thì nhu cầu hao chậm còn NewbieDecayFactor (hồi khi ngủ không đổi).</summary>
        public float NewbieHours = 72f;
        public float NewbieDecayFactor = 0.75f;

        /// <summary>
        /// Lúc bạn vắng (tắt app / ẩn app, tính bù khi mở lại): bé tự sống theo nếp riêng, phần lớn là ngủ (Dat 12/12/2026: "Tắt app
        /// thì mèo có hành vi riêng, đa số là ngủ để khi người dùng mở app lại thì bé khỏe khoắn"). Năng lượng hồi như đang ngủ;
        /// no bụng / sạch / vui hao còn bấy nhiêu phần (ngủ thì đốt ít, ít bẩn).
        /// </summary>
        public float AwayDecayFactor = 0.5f;

        /// <summary>Lúc bạn vắng bé ngủ (năng lượng hồi). false = giữ nguyên ngủ / thức như lúc rời app (luật cũ trước Phase 1).</summary>
        public bool AwaySleeps = true;
    }

    /// <summary>Bệnh / chết / trứng — GDD mục G2 (bỏ bê), G3 (bệnh), G4 (chữa), G5 (chết + trứng).</summary>
    public sealed class HealthConfig
    {
        // ---- G3: bỏ bê liên tục bao nhiêu giờ thì sang giai đoạn nào ----
        public float TiredAfterHours = 24f;
        public float SickAfterHours = 72f;
        public float CriticalAfterHours = 120f;
        public float DeathAfterHours = 168f;

        /// <summary>
        /// Lúc bạn vắng bé ngủ phần lớn thời gian nên đồng hồ bỏ bê chạy chậm còn bấy nhiêu phần: vắng ~6,5 ngày mới ốm (trước ~3,5),
        /// ~14 ngày mới nguy hiểm tính mạng (trước ~7). Đang chơi trong app thì vẫn đủ 1.
        /// </summary>
        public float AwayNeglectFactor = 0.5f;

        /// <summary>Hệ số chỉ số khi Mệt / Ốm / Nguy kịch (-30% / -40% / -60%). Dùng ở Phase 2.2.</summary>
        public float TiredStatFactor = 0.7f;
        public float SickStatFactor = 0.6f;
        public float CriticalStatFactor = 0.4f;

        // ---- G4: chữa ----
        /// <summary>Ốm / Nguy kịch hồi phục đủ bấy nhiêu giờ thì khỏi.</summary>
        public float SickRecoveryHours = 24f;
        public float CriticalRecoveryHours = 48f;

        /// <summary>Cháo + chăn + lau người xong trong vòng bấy nhiêu giờ thì tính là 1 lượt chăm kỹ.</summary>
        public float CarefulRoundWindowHours = 12f;

        /// <summary>Mỗi lượt chăm kỹ (hoặc thuốc + chăm thường) giữ cho thú hồi phục tiếp trong bấy nhiêu giờ.</summary>
        public float CareCoverHours = 12f;

        /// <summary>Đang hồi phục mà quá bấy nhiêu giờ không ai chăm thì tái phát.</summary>
        public float RelapseAfterHours = 24f;

        // ---- G5: trứng ----
        /// <summary>Thú mất bấy nhiêu giờ sau thì trứng mới nở được.</summary>
        public float EggAfterDeathHours = 24f;

        /// <summary>Lưới đỡ (Phase 23): bé mất lúc bạn vắng (tính bù lúc mở lại) thì trứng nở được ngay, không chờ EggAfterDeathHours.</summary>
        public bool EggReadyOnReturn = true;

        /// <summary>Tính bù thời gian vắng mặt theo từng bước bấy nhiêu giờ (đủ mịn để biết đúng lúc nhu cầu tụt).</summary>
        public float SimulationStepHours = 0.25f;
    }

    /// <summary>Tiến hóa — GDD mục G7. Điểm tập (TrainingVector) có 4 hướng: Sức mạnh / Tốc độ / Chăm sóc / Bóng tối.</summary>
    public sealed class EvolutionConfig
    {
        // ---- giai đoạn theo GIỜ LỚN (Phase 23, tính bằng ngày lớn = giờ lớn / 24) ----
        // Giờ lớn = giờ thật (Khỏe ×1, Mệt ×TiredGrowthFactor, Ốm / Nguy kịch ×0) + giờ thưởng khi chăm / chơi (bảng dưới).
        // Không chăm thêm gì, bé khỏe suốt: Child D1, Teen D3, Adult D7, Ultimate D15. Chăm hết sức nhanh nhất ~1/3.
        public float ChildAtDays = 1f;
        public float TeenAtDays = 3f;
        public float AdultAtDays = 7f;
        public float UltimateAtDays = 15f;

        /// <summary>Bé Mệt thì giờ thật chỉ tính bấy nhiêu phần giờ lớn (Ốm / Nguy kịch: 0).</summary>
        public float TiredGrowthFactor = 0.5f;

        /// <summary>Mỗi ngày (theo giờ trên máy) được cộng tối đa bấy nhiêu giờ thưởng.</summary>
        public float BonusGrowthCapHours = 8f;

        // ---- giờ thưởng (phút lớn) cho từng việc — PACING_PROPOSAL mục 3 ----
        public float GrowFeedMinutes = 5f;
        /// <summary>Ăn quả vườn / món nấu được thêm (cộng với lần cho ăn): quả 5 + 5 = 10 phút, món 5 + 10 = 15 phút.</summary>
        public float GrowFruitExtraMinutes = 5f;
        public float GrowDishExtraMinutes = 10f;
        /// <summary>Tắm: lâu không tắm mới được cộng, tức cách lần tắm ĐƯỢC CỘNG trước ít nhất GrowBathGapHours giờ (Dat 31/12, GDD G101).
        /// 20 giờ = bé sạch 100 tụt tới lúc trông thấy bẩn (sạch dưới 40, hao 3 / giờ), nên tắm mỗi ngày 1 lần vẫn đủ thưởng.</summary>
        public float GrowBathMinutes = 15f;
        public float GrowBathGapHours = 20f;
        /// <summary>Ngủ: cách giấc ĐƯỢC CỘNG trước ít nhất GrowSleepGapHours giờ, không thì cho ngủ rồi gọi dậy liên tục là đầy trần cả ngày
        /// (Dat 02/01 "Chặn luôn", GDD G101). 6 giờ: ngủ trưa và ngủ đêm vẫn đủ thưởng.</summary>
        public float GrowSleepMinutes = 15f;
        public float GrowSleepGapHours = 6f;
        /// <summary>Vuốt ve: mỗi lần xoa cách lần được thưởng trước ≥ GrowStrokeGapSeconds giây thì +3 phút, tối đa 20 phút / ngày.</summary>
        public float GrowStrokeMinutes = 3f;
        public float GrowStrokeGapSeconds = 15f;
        public float GrowStrokeDailyCapMinutes = 20f;
        /// <summary>Chơi đồ chơi: mỗi lượt +3 phút, tối đa 20 phút / ngày.</summary>
        public float GrowToyMinutes = 3f;
        public float GrowToyDailyCapMinutes = 20f;
        public float GrowWishMinutes = 20f;
        public float GrowWalkMinutes = 25f;
        /// <summary>Leo tháp và săn: giờ lớn trả theo từng sao (sao 1, 2, 3), mỗi sao của mỗi tầng / màn chỉ 1 lần cho mỗi bé (Dat 02/01, GDD G102).
        /// Đánh lại được thêm sao thì nhận phần của sao mới. Đủ 3 sao 1 màn săn = 35 phút, bằng thắng lần đầu trước đây (25 + 10).</summary>
        public float[] GrowTowerStarMinutes = { 10f, 10f, 10f };
        public float[] GrowHuntStarMinutes = { 15f, 10f, 10f };
        /// <summary>Tập với hình nộm / THẮNG 1 trận đấu tập với Bot, cộng lại tối đa GrowTrainingDailyCapMinutes mỗi ngày.</summary>
        public float GrowTrainingMinutes = 20f;
        public float GrowTrainingDailyCapMinutes = 60f;
        /// <summary>Thuộc 1 chiêu / 1 trò mới.</summary>
        public float GrowLearnMinutes = 45f;
        public float GrowQuestMinutes = 15f;
        /// <summary>Xong hướng dẫn người mới (1 lần).</summary>
        public float GrowTutorialMinutes = 60f;

        /// <summary>Đủ giờ lớn thì bé chờ trong kén sáng tới khi bạn chạm (lễ tiến hóa). false = lớn ngay (như trước Phase 23).</summary>
        public bool EvolveOnTap = true;

        /// <summary>Sao Ultimate (chỉ là hình, không tăng chỉ số): sau khi lên Ultimate, mỗi bấy nhiêu giờ lớn thêm 1 sao, tối đa UltimateMaxStars.</summary>
        public float UltimateStarHours = 96f;
        public int UltimateMaxStars = 5;

        // ---- CareScore: trung bình mức chăm sóc của 7 ngày gần nhất (0..100) ----
        public int CareWindowHours = 168;

        /// <summary>Giờ đang ốm chỉ tính bấy nhiêu phần điểm chăm.</summary>
        public float SickCareFactor = 0.5f;

        // ---- chọn dạng Adult ----
        public float LightMinCareScore = 70f;
        public float ShadowMaxCareScore = 40f;

        /// <summary>Cũ (trước Phase 26): hướng tập cao nhất chiếm không quá tỉ lệ này => Thép. Không còn dùng (Thép có nguồn riêng bên dưới).</summary>
        public float BalancedTopShare = 0.32f;

        // ---- Phase 26: thang đo hệ nhiều yếu tố (ElementScale) — Dat 12/12/2026 ----
        /// <summary>Trọng số 3 phần: cách tập (4 hướng + mức chăm), tập tính (bẩm sinh + đã sống), điều bé muốn (bộ não).</summary>
        public float TrainingWeight = 0.5f;
        public float HabitWeight = 0.25f;
        public float DesireWeight = 0.25f;

        /// <summary>Thép từ cách tập = hướng yếu nhất trong Sức mạnh / Tốc độ / Chăm sóc × bấy nhiêu (tập đều tay cả 3 thì Thép thắng).</summary>
        public float SteelBalanceFactor = 1.4f;

        /// <summary>Điểm chăm dưới ShadowMaxCareScore: cộng thêm vào Bóng tối tới bấy nhiêu phần tổng điểm tập (lúc điểm chăm = 0). Không ép.</summary>
        public float NeglectShadowShare = 0.5f;

        /// <summary>Nét bẩm sinh (DNA) tính như bấy nhiêu điểm tập tính chia theo 5 hệ.</summary>
        public float InnatePriorPoints = 20f;

        /// <summary>Mỗi 1,0 sức mạnh nếp quen riêng (thói quen ≥ 0,15) = bấy nhiêu điểm tập tính Thép (sống nề nếp).</summary>
        public float RoutineSteelPoints = 6f;

        /// <summary>Điểm tập tính đã sống: trần mỗi hệ / ngày tuổi.</summary>
        public float LivedDailyCap = 12f;

        /// <summary>Bé thức (bạn đang mở app) lúc đêm 21h–5h: Bóng tối / giờ. Thức ban ngày 7h–17h: Ánh sáng / giờ.</summary>
        public float NightShadowPerHour = 1.5f;
        public float DayLightPerHour = 0.6f;

        /// <summary>Nhiễu theo seed: mỗi hướng ×(1 ± 0.1). Tính cách: hướng hợp tính +15%. Tổng nhiễu 10–20% (G7).</summary>
        public float SeedNoise = 0.1f;
        public float PersonalityBonus = 0.15f;

        // ---- Ultimate ----
        public float UltimateMinCareScore = 80f;
        public int UltimateSkillsNeeded = 4;

        /// <summary>Lên Ultimate có đòi thuộc chiêu (hoặc trò) không. Phase 1 ẩn sân tập (Features.TrainingGround) thì GameBootstrap tắt.</summary>
        public bool UltimateNeedsSkills = true;

        /// <summary>Đường cho người không thích đánh nhau (Phase 12.2): thuộc bấy nhiêu trò cũng thay được 4 chiêu.</summary>
        public int UltimateTricksNeeded = 4;

        /// <summary>Mode Huấn luyện: vuốt đúng chiêu bấy nhiêu lần thì thuộc chiêu đó (GDD).</summary>
        public int PracticeToLearn = 10;
        public float UltimateHealthyDays = 7f;

        // ---- nguồn điểm tập ----
        /// <summary>Mỗi hướng tập chủ động (chăm, tập, chạy) cộng tối đa bấy nhiêu điểm 1 ngày.</summary>
        public float DailyTrainingCap = 30f;
        public float ShadowPerNeglectHour = 0.4f;
        public float ShadowPerSickHour = 1f;
        public float CareFeed = 2f;
        public float CareBathe = 3f;
        public float CarePet = 0.5f;
        public float CareWipe = 1f;
        public float CareSleep = 1f;
        public float WorkoutStrength = 6f;
        public float WorkoutEnergyCost = 8f;
        public float WorkoutSatietyCost = 5f;
        public float WorkoutMinEnergy = 20f;
        public float SpeedPerMeterLed = 0.08f;

        // ---- hình dáng theo giai đoạn (tổng trọng số blendshape tiến hóa) ----
        public float ChildGrowth = 0.35f;
        public float TeenGrowth = 0.75f;
        public float UltimateScale = 1.08f;

        // ---- DNA trượt dần về dạng đang nghiêng (từ Teen, mỗi ngày 1 bước) ----
        // Phase 22: tắt — DNA gốc (màu lông, màu mắt, xương) cố định; màu hệ chỉ được tô thêm khi vẽ model Adult/Ultimate.
        public bool DnaDriftOn = false;
        public int DriftHueStep = 3;
    }

    /// <summary>Chỉ số + lực chiến — GDD mục G8.</summary>
    public sealed class StatsConfig
    {
        public float BaseHp = 100f;
        public float BaseAtk = 10f;
        public float BaseDef = 10f;
        public float BaseSpd = 10f;

        /// <summary>Tỉ lệ chí mạng gốc (%).</summary>
        public float BaseCrit = 5f;

        /// <summary>Hệ số theo giai đoạn: Baby / Child / Teen / Adult / Ultimate.</summary>
        public float[] StageMultiplier = { 1f, 1.5f, 2.2f, 3.2f, 4.2f };

        /// <summary>Dạng Adult: Lửa +25% ATK, Nước +25% SPD, Ánh Sáng +25% HP, Thép +25% DEF, Bóng Tối +10 điểm Crit.</summary>
        public float FormBonus = 0.25f;
        public float ShadowCritBonus = 10f;

        /// <summary>25/12 (Dat: "cây 7 ngày cho tác dụng về chỉ số"): mỗi quả bí ngô bé ăn tăng hẳn Máu + Công 1%, cộng tối đa 10 quả (+10%, chưa bằng nửa
        /// thưởng dạng Adult) nên người chăm vườn được lợi mà trận đấu vẫn do tay chơi quyết định.</summary>
        public float TonicStep = 0.01f;
        public int TonicMax = 10;

        /// <summary>30/12 (Dat: "có cộng chỉ số phụ này vào mọi lực chiến… có giới hạn trần, ko phải càng tập càng mạnh. Chỉ chiếm tối đa khoảng 20% thôi"):
        /// điểm tập (Sức mạnh + Tốc độ + Chăm sóc) cộng tối đa bấy nhiêu phần vào Máu, Công, Thủ, Tốc độ. Lúc đầu tăng nhanh, càng về sau càng chậm
        /// (căn bậc hai), tới TrainingFull điểm thì đầy, tập thêm không mạnh hơn nữa.</summary>
        public float TrainingMax = 0.2f;
        public float TrainingFull = 600f;

        /// <summary>Điểm tập của bé được nuôi vừa phải ở giữa mỗi giai đoạn (Baby … Ultimate): đối thủ Leo tháp và lực chiến đề nghị tính theo mức này.</summary>
        public float[] TrainingNormal = { 10f, 40f, 100f, 220f, 400f };

        // Lực chiến = 0.25·HP + 2·ATK + 1.5·DEF + 1.5·SPD + 10·Crit%
        public float PowerHp = 0.25f;
        public float PowerAtk = 2f;
        public float PowerDef = 1.5f;
        public float PowerSpd = 1.5f;
        public float PowerCrit = 10f;
    }

    /// <summary>Kinh tế — GDD mục G11 (Phase 5.1). Không nạp tiền; giá thuốc nằm ở <see cref="HealthConfig"/> (60 / 150).</summary>
    public sealed class EconomyConfig
    {
        public int StartCoins = 200;

        /// <summary>Thưởng mỗi lần lớn (Phase 23): Coin khi lên Child / Teen / Adult / Ultimate (quà kèm: xem GrowthService).</summary>
        public int[] EvolveCoins = { 20, 40, 70, 150 };

        /// <summary>Lên Teen được bấy nhiêu hạt việt quất.</summary>
        public int TeenBlueberrySeeds = 2;

        /// <summary>Lên Ultimate lúc phụ kiện đang gác (Features.DurableGoods tắt): tặng bấy nhiêu Coin thay cho vương miện.</summary>
        public int UltimateGiftCoins = 80;

        /// <summary>Mỗi sao Ultimate mới được bấy nhiêu Coin.</summary>
        public int UltimateStarCoins = 50;

        /// <summary>Ví giữ tối đa bấy nhiêu Coin (chặn tràn số).</summary>
        public int MaxCoins = 999999;

        // ---- quảng cáo tự nguyện ----
        public int MaxAdsPerDay = 5;
        public int AdCoins = 10;
        public float AdEnergy = 20f;

        /// <summary>Năng lượng từ mức này trở lên thì không cho xem quảng cáo lấy năng lượng (tránh phí lượt).</summary>
        public float AdEnergyFullAbove = 90f;

        /// <summary>Quảng cáo giả lập (MockAdService) dài bấy nhiêu giây.</summary>
        public float MockAdSeconds = 3f;

        // ---- quầy hàng làm lại (18/12): giá từng món ở ShopCatalog (Core/Economy/ShopGoods.cs), luật dùng ở đây ----
        /// <summary>
        /// Gói quà chào mừng trong túi đồ lúc mới có túi (người mới / file cũ bản &lt; 16): cặp (ShopGood, số phần).
        /// 6 bát hạt + 2 chén sữa + 2 quả táo + 1 vitamin = đủ ăn ~2 ngày đầu trong lúc chưa quen quầy hàng.
        /// </summary>
        public int[] WelcomeBag = { (int)ShopGood.Kibble, 6, (int)ShopGood.Milk, 2, (int)ShopGood.Apple, 2, (int)ShopGood.Vitamin, 1 };

        /// <summary>
        /// Bát cứu đói (lưới đỡ, tránh "hết tiền → bé đói → ốm → chết"): bé đói dưới mức này, túi hết đồ bé ăn được, ví không đủ mua
        /// gói rẻ nhất → khay vẫn đưa 1 bát hạt miễn phí, mỗi ngày tối đa RationsPerDay bát.
        /// </summary>
        public float RationBelow = 35f;
        public int RationsPerDay = 2;

        /// <summary>Vitamin: +năng lượng, +vui, hết Mệt (đồng hồ bỏ bê về 0 nếu đang Mệt). Mỗi ngày 1 viên có tác dụng.</summary>
        public float VitaminEnergy = 15f;
        public float VitaminMood = 10f;

        /// <summary>Nước tăng lực: +năng lượng.</summary>
        public float EnergyDrinkEnergy = 35f;

        /// <summary>Năng lượng từ mức này trở lên thì không cho uống nước tăng lực / vitamin (phí).</summary>
        public float CareFullAbove = 92f;

        /// <summary>Đồ chơi 1 lần: vui thêm theo cách bé xem (ngắm say mê / núp ló đầu ngó / sợ trốn hẳn). Đèn trời: luôn ngắm.</summary>
        public float ShowAdmireMood = 22f;
        public float ShowPeekMood = 10f;
        public float ShowHideMood = -4f;

        // ---- phần thưởng ----
        /// <summary>Thắng hình nộm Dễ / Thường / Khó được bấy nhiêu Coin.</summary>
        public int[] BotWinCoins = { 2, 4, 6 };

        /// <summary>Thắng PvP (Phase 4.2).</summary>
        public int PvpWinCoins = 14;

        /// <summary>Mỗi ngày chỉ bấy nhiêu trận thắng đầu có Coin (GDD G102): không thì mua nước tăng lực đánh tiếp là lãi Coin mãi. Elo vẫn tính mọi trận.</summary>
        public int PvpPaidWinsPerDay = 5;

        // ---- đồ trang trí / phụ kiện (Phase 5.2), chỉ để đẹp ----
        /// <summary>Giá phụ kiện theo thứ tự AccessoryKind: Nơ, Mũ len, Khăn quàng, Vương miện.</summary>
        public int[] AccessoryPrices = { 120, 180, 150, 380 };   // 18/12 ×1,5 (Docs/ECONOMY.md)

        /// <summary>Giá trang trí vườn theo thứ tự DecorKind: Đèn lồng, Ghế gỗ, Cối xay gió, Vòm hoa.</summary>
        public int[] DecorPrices = { 220, 180, 450, 300 };

        /// <summary>Giá đồ chơi theo thứ tự ToyKind: Bóng, Cần lông vũ, Máy bong bóng (Phase 8.3).</summary>
        public int[] ToyPrices = { 90, 140, 200 };
    }

    /// <summary>Rank Elo + bậc + mùa giải — GDD mục G10 (Phase 4.3).</summary>
    public sealed class RankConfig
    {
        public int StartElo = 1000;
        public int K = 32;

        /// <summary>Bronze &lt; 1100 ≤ Silver &lt; 1300 ≤ Gold &lt; 1500 ≤ Diamond &lt; 1700 ≤ Master.</summary>
        public int SilverAt = 1100;
        public int GoldAt = 1300;
        public int DiamondAt = 1500;
        public int MasterAt = 1700;

        public int SeasonDays = 30;

        /// <summary>Phase 23 (Docs/PACING_PROPOSAL.md): đấu trường PvP mở khi bé lên giai đoạn này (0 Baby … 2 Teen). Trước đó chỉ đấu hình nộm.</summary>
        public int PvpMinStage = 2;

        /// <summary>Mùa 1 bắt đầu lúc này (UTC); mùa n bắt đầu sau đó (n - 1) × 30 ngày.</summary>
        public DateTime SeasonEpochUtc = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);

        /// <summary>Hết mùa: Elo mới = 1000 + (Elo - 1000) × 0.5 (reset mềm).</summary>
        public float SoftResetFactor = 0.5f;
    }

    /// <summary>Ghép trận PvP — GDD mục 1 + G10 (Phase 4.2).</summary>
    public sealed class MatchmakingConfig
    {
        /// <summary>Lúc đầu: chênh Elo tối đa ±100 và lực chiến tối đa ±10%.</summary>
        public int EloWindow = 100;
        public float PowerWindow = 0.10f;

        /// <summary>Tìm bấy nhiêu giây chưa có trận thì nới khoảng (tôi tự đặt: ±200 Elo, ±20% lực chiến).</summary>
        public float WidenAfterSeconds = 30f;
        public int WidenedEloWindow = 200;
        public float WidenedPowerWindow = 0.20f;

        /// <summary>Tìm bấy nhiêu giây vẫn chưa có thì gợi ý đấu Bot (vẫn tìm tiếp).</summary>
        public float SuggestBotAfterSeconds = 60f;
    }
}
