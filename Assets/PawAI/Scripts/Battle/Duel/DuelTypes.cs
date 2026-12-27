using System;
using System.Collections.Generic;
using PawAI.Pet;

namespace PawAI.Battle
{
    /// <summary>Số liệu riêng của trận 1vs1. Luật đòn (tầm cào, Vồ, Nộ, chuỗi đòn, phản đòn...) đọc từ <see cref="Hunt"/> như Săn quái.</summary>
    public sealed partial class DuelConfig
    {
        /// <summary>Luật đòn chung với Săn quái (tầm cào, Vồ, Nộ...), chỉnh nhanh hơn cho 1vs1 + Leo tháp. Săn quái giữ số của nó.</summary>
        public HuntConfig Hunt = Fast();

        private static HuntConfig Fast() => new HuntConfig
        {
            BiteHitTime = 0.09f, LungeSpeed = 10f,
            RollDistance = 2.5f, RollSeconds = 0.28f, RollRecharge = 1.15f, PerfectWindow = 0.24f,   // vuốt hồi nhanh; lướt đè đúng lúc đòn ra = né chuẩn
            PounceRange = 14f, PounceSpeed = 13f, PounceRecover = 0.1f,   // vẽ Vồ lúc nào cũng tới được đối thủ
            ComboWindow = 3f, RageOnHit = 2.6f, RageOnPerfect = 16f, RageOnDodge = 6f,
        };

        // ---------------------------------------------------------------- G69: đánh nhanh, bé tự di chuyển

        /// <summary>Chuỗi cào 3 nhịp: mỗi nhịp nghỉ bấy nhiêu giây, sức × bấy nhiêu; lơi tay quá BeatWindow giây thì về nhịp đầu. Nhát kết hất lùi FinisherPush mét.</summary>
        public const int Beats = 3;
        public float[] BeatSeconds = { 0.2f, 0.2f, 0.3f };
        public float[] BeatPower = { 0.65f, 0.65f, 1.2f };
        public float BeatWindow = 1.2f, FinisherPush = 0.2f;

        /// <summary>Hiệu ứng hệ của đòn cào chỉ nằm ở nhát kết, mạnh / dễ dính gấp bấy nhiêu (3 nhát đều mang thì Nước làm chậm mãi, Thép choáng liên tục, còn cháy
        /// của Lửa không cộng dồn nên thiệt: đo 24/12 Lửa thắng 6–30%).</summary>
        public float FinisherEffect = 2.2f;

        /// <summary>Chiêu nhiều nhát (mưa sao băng, cột sáng, phân thân): từ nhát thứ 2 mỗi nhát còn bấy nhiêu sức, nhưng trúng DỒN được (miễn thương sau đòn nặng
        /// chỉ tính từ nhát cuối).</summary>
        public float BarrageShare = 0.4f;

        /// <summary>Tự chạy tới đối thủ (m/s), lượn chờ khi phía trước là vùng đỏ nổ trong WaitFor giây tới.</summary>
        public float RunSpeed = 5.6f, ProwlSpeed = 2f, WaitFor = 0.9f;

        /// <summary>Sau nhát kết: HopShare phần lần bật lùi HopBack mét, còn lại lượn sang bên quanh đối thủ.</summary>
        public float HopShare = 0.42f, HopBack = 1.5f, HopBackSeconds = 0.2f, CircleSpeed = 4.4f, CircleSeconds = 0.3f;

        /// <summary>Gồng trước khi chiêu / Tuyệt chiêu ra (giây): đủ để người bên kia thấy vùng báo mà vuốt. Bé đứng yên tối đa CastHold giây.</summary>
        public float SkillTell = 0.5f, UltimateTell = 0.8f, CastHold = 0.35f;

        /// <summary>Cú Vồ bay tối thiểu / tối đa bấy nhiêu giây (kịp thấy mà vuốt).</summary>
        public float PounceMinTime = 0.3f, PounceMaxTime = 0.42f;

        /// <summary>Hồi Vồ / chiêu hệ × bấy nhiêu so với Săn quái, sức Vồ × bấy nhiêu.</summary>
        public float PounceCooldownMul = 0.7f, SkillCooldownMul = 0.72f, PounceMul = 0.7f;

        /// <summary>Liên chiêu: vẽ tiếp 1 hình KHÁC trong ChainWindow giây thì mỗi bậc mạnh thêm ChainPower (tối đa ChainMax bậc) + Nộ.</summary>
        public float ChainWindow = 2.2f, ChainPower = 0.12f, RageOnChain = 4f;
        public int ChainMax = 5;

        /// <summary>Nét Hoàn hảo: các hình khác hồi nhanh thêm bấy nhiêu giây.</summary>
        public float PerfectRefund = 0.5f;

        /// <summary>Đòn trượt trong bấy nhiêu giây sau khi lướt mới tính là "né đẹp".</summary>
        public float DodgeCredit = 0.7f;

        /// <summary>Quái hồi đòn, nghỉ sau đòn nhanh hơn × bấy nhiêu.</summary>
        public float MonsterPace = 1.6f;

        /// <summary>Quái thường vừa bị cắt đòn / choáng xong thì lì bấy nhiêu giây: đòn kế chắc chắn ra được (G69).</summary>
        public float MonsterGrit = 2.4f;

        public static float Beat(float[] a, int beat) => a[Math.Max(0, Math.Min(a.Length - 1, beat))];

        public float TickSeconds => Hunt.TickSeconds;

        /// <summary>Thời lượng trận (giây). Hết giờ: bên còn nhiều % máu hơn thắng (trừ khi có <see cref="TimeoutLoser"/>).</summary>
        public float DurationSeconds = 75f;

        /// <summary>Hết giờ thì bên này thua dù còn nhiều máu hơn; -1 = so % máu như 1vs1. Leo tháp đặt 0: chạy vòng câu giờ không qua tầng được.</summary>
        public int TimeoutLoser = -1;

        /// <summary>Máu trong trận = HP chỉ số × bấy nhiêu (trận 1-1 cần dài vừa đủ để thấy chiêu, né, phản đòn).</summary>
        public float HpScale = 5f;

        /// <summary>Máu CẢ 2 bên × thêm theo tuổi bé lớn hơn (Baby..Ultimate): Baby ít chiêu nên đánh lâu, từ Adult có Tuyệt chiêu nên gục nhanh — kéo mọi tuổi về
        /// cùng tầm 30 giây. Nhân đều 2 bên nên không đổi ai thắng ai.</summary>
        public float[] StageHp = { 0.78f, 0.88f, 0.88f, 1.1f, 1.1f };

        /// <summary>Bãi tròn trơn (chương 4: không vật cản, không nước) + bán kính.</summary>
        public int ArenaRegion = 3;
        public float ArenaRadius = 5.2f;

        /// <summary>Lúc vào trận 2 bé đứng cách nhau bấy nhiêu mét.</summary>
        public float StartGap = 4.6f;

        /// <summary>Trúng đòn nặng (sức ≥ HeavyPower, Vồ, phản đòn): khựng lâu hơn + miễn thương ngắn để không bị dồn chết 1 lúc.</summary>
        public float HeavyPower = 1.8f;
        public float HeavyHurtTime = 0.32f;
        public float InvulnAfterHeavy = 0.35f;
        public float HurtTime = 0.05f;

        /// <summary>Choáng tối đa 1 lần (đòn nhiều nhịp không khóa chết đối thủ).</summary>
        public float MaxStun = 1.0f;

        /// <summary>Nộ khi bị trúng đòn (× phần đòn). Săn quái cho 8 / lần vì quái đánh thưa; 1vs1 trúng liên tục nên ít hơn.</summary>
        public float RageOnHurt = 3.5f;

        /// <summary>
        /// Khắc hệ giữa 2 bé (vòng 5 hệ: Nước › Lửa › Thép › Ánh Sáng › Bóng Tối › Nước). Nhẹ hơn khắc quái: cặp khắc thắng ~53–66%
        /// (×1,15 / ×0,87 cũ ra 92–100%: ghép trúng hệ khắc là thua chắc).
        /// </summary>
        public float WeakMultiplier = 1.08f;
        public float ResistMultiplier = 0.93f;

        /// <summary>Vồ trúng bé đang hở (choáng / đang tung chiêu) ăn × bấy nhiêu.</summary>
        public float OpenBonus = 1.4f;

        /// <summary>SPD hơn đối thủ thì tự đánh nhanh hơn (mũ 0,3, kẹp 0,8..1,25) và chạy nhanh hơn chút (mũ 0,12).</summary>
        public float CadenceMin = 0.8f, CadenceMax = 1.25f;

        /// <summary>Bị làm chậm: chạy chậm như Săn quái (HuntConfig.SlowFactor), đòn thường hồi lâu hơn × bấy nhiêu.</summary>
        public float SlowAttackMul = 1.15f;

        /// <summary>Sát thương theo thời gian (cháy / độc / chảy máu) trừ máu mỗi bấy nhiêu giây.</summary>
        public float DotEvery = 0.5f;

        /// <summary>
        /// Chỉnh cân bằng riêng cho 1vs1 theo hệ (chỉ số mảng = BattleElement: None, Lửa, Nước, Sáng, Thép, Bóng). Bộ đòn vẫn là của PvE,
        /// nhưng có đòn mạnh khi đánh đám quái lại quá mạnh / yếu khi 2 bé đánh nhau (khiên nước hồi máu, xuyên giáp...). Số PvE không đổi.
        /// <para>MeleeMul / SkillMul / GuardCooldownMul: Child + Teen. Bé người chơi chỉ có hệ từ Adult (G58) nên mấy số này giờ chỉ còn bé nhiễm bóng
        /// trong tháp (tầng 6–45) dùng tới; bot ngang tay: 39–61% mỗi hệ.</para>
        /// <para>AdultMeleeMul / UltimateStageMeleeMul / BigSkillMul / UltimateMul / AdultGuardCooldownMul / StunMul: từ Adult, theo CHỈ SỐ THẬT (bonus theo dạng) và
        /// theo NGƯỜI chơi. Dò lại hết 24/12/2026 cho luật G69 (bé tự chạy + tự cào 3 nhịp, chỉ vuốt và vẽ) bằng `Tools/DuelBalance -- tune`:
        /// hai người ngang tay (vuốt né 30 / 60 / 90 %, hoặc không bao giờ vuốt) mỗi hệ thắng 41–58 %, hệ khắc thắng 53–66 %; người quên hình khiên 35–59 %
        /// (thấp nhất là Bóng Tối, sống nhờ ẩn mình). Hai bot hay né đánh nhau: Nước còn ~31 %.</para>
        /// </summary>
        /// <remarks>Đo thẳng trên sức chiêu hiện tại của Săn quái: đổi sức chiêu bên đó thì phải dò lại (hoặc chia ngược ở đây).</remarks>
        public float[] MeleeMul = { 1f, 1.15f, 1.35f, 0.86f, 0.99f, 0.85f };
        public float[] SkillMul = { 1f, 2.51f, 2.39f, 1.2f, 2.03f, 0.9f };

        /// <summary>Tự cào từ Adult chỉnh riêng: từ Adult bé được cộng chỉ số theo dạng (Lửa ATK, Nước SPD, Sáng HP, Thép DEF, Bóng chí mạng) nên hệ số khác
        /// Child / Teen; lên Ultimate thì giáp Thép + hồi máu của Nước / Sáng mạnh thêm nên lại khác Adult.</summary>
        public float[] AdultMeleeMul = { 1f, 1.54f, 0.6f, 1.09f, 0.81f, 2.04f };
        public float[] UltimateStageMeleeMul = { 1f, 1.91f, 0.57f, 0.81f, 0.69f, 2.34f };

        /// <summary>Chiêu hệ cấp 2 (từ Adult: đòn khác hẳn cấp 1 — vd Lửa phun lửa thay cầu lửa) chỉnh riêng.</summary>
        public float[] BigSkillMul = { 1f, 1.31f, 3.15f, 1.15f, 0.82f, 1.06f };
        /// <remarks>Đo thẳng trên sức chiêu hiện tại của Săn quái: đổi sức chiêu bên đó thì phải đo lại (hoặc chia ngược ở đây).</remarks>
        public float[] UltimateMul = { 1f, 1.1f, 5.33f, 1.34f, 1.72f, 2.47f };

        /// <summary>Máu chiêu hồi (sóng thần hồi % máu) × bấy nhiêu, làm chậm của chiêu × bấy nhiêu.</summary>
        public float SkillHealMul = 0.4f;
        public float SkillSlowMul = 1f;

        /// <summary>Choáng của chiêu hệ + Tuyệt chiêu × bấy nhiêu (1vs1 không có đám quái chia bớt: Sáng choáng trọn 1 giây mỗi chiêu là ăn trọn mấy nhát cào).</summary>
        public float[] StunMul = { 1f, 1f, 1f, 0.35f, 1f, 1f };

        /// <summary>Khiên hệ: phần máu khiên nước + máu hồi × bấy nhiêu; hồi chiêu khiên × bấy nhiêu; giảm đòn còn (1 - (1 - DamageTaken) × GuardCut).</summary>
        public float[] ShieldMul = { 1f, 1f, 0.28f, 1f, 1f, 1f };
        public float[] GuardCooldownMul = { 1.5f, 1.6f, 1.4f, 1.5f, 1.3f, 1.7f };

        /// <summary>Hồi khiên từ Adult chỉnh riêng (Adult có Tuyệt chiêu + chiêu cấp 2: khiên mạnh ở Teen có thể quá mạnh ở Adult, vd ẩn mình của Bóng).</summary>
        public float[] AdultGuardCooldownMul = { 1.5f, 2.1f, 1.6f, 1.6f, 1.43f, 2.1f };
        public float[] GuardCut = { 1f, 0.98f, 1f, 0.61f, 0.55f, 1f };

        /// <summary>Xuyên giáp của đòn hệ × bấy nhiêu (xuyên giáp đánh bé có DEF ngang ATK quá đau).</summary>
        public float ArmorPierceMul = 0.5f;

        // ---------------------------------------------------------------- Leo tháp (G53): quái + boss + luật bãi

        /// <summary>Đòn hệ trúng quái sợ hệ đó × MonsterWeak, quái kháng × MonsterResist (Săn quái ×1,35 / ×0,7: 1vs1 nhẹ hơn chút).</summary>
        public float MonsterWeak = 1.25f;
        public float MonsterResist = 0.8f;

        /// <summary>Quái đầu đàn (tầng tinh anh): thân to hơn bấy nhiêu lần.</summary>
        public float EliteSize = 1.25f;

        /// <summary>Quái trùm gọi quái con: tối đa bấy nhiêu con cùng lúc. Quái con chạy tới sát bé rồi nổ (vùng đỏ nhỏ), sống tối đa MinionLife giây.</summary>
        public int MinionCap = 2;
        public float MinionLife = 9f;
        public float MinionWindup = 0.75f;
        public float MinionRadius = 0.85f;
        public float MinionPower = 2.2f;

        /// <summary>Boss bé nhiễm bóng: còn ≤ PhaseTwoBelow máu thì gầm (miễn thương RoarSeconds giây), ATK × PhaseTwoAtk;
        /// ≤ EnrageBelow thì nổi giận: chạy nhanh × EnrageSpeed, hồi chiêu × EnrageCooldown.</summary>
        public float BossPhaseTwoAtk = 1.1f;
        public float BossEnrageSpeed = 1.12f;
        public float BossEnrageCooldown = 0.7f;
        public float BossRoarSeconds = 1.1f;

        /// <summary>Boss bé nhiễm bóng hồi máu (khiên nước, hút máu) × bấy nhiêu.</summary>
        public float BossHealMul = 0.6f;

        /// <summary>Luật bãi đang bật (Leo tháp). None = bãi trơn như trận 1vs1.</summary>
        public DuelHazard Hazard = DuelHazard.None;
        public DuelHazardConfig Hazards = new DuelHazardConfig();

        /// <summary>
        /// Leo tháp — đối thủ bị dồn sát viền (cách mép ≤ CornerDistance, bé đứng phía trong cách ≤ CornerGap) quá CornerPatience giây: trùm / tinh anh /
        /// đầu đàn gồng BurstWindup giây rồi nổ sóng bán kính thân + BurstReach, trúng thì ăn đòn sức BurstPower + bị đẩy BurstPush mét; mỗi CornerEvery
        /// giây 1 lần. Quái nhỏ thì lách men viền SlipSeconds giây.
        /// </summary>
        public float CornerDistance = 0.6f, CornerGap = 1.2f, CornerPatience = 1.6f, CornerEvery = 7f;
        public float BurstWindup = 0.8f, BurstReach = 1.35f, BurstPower = 1.6f, BurstPush = 2.4f;
        public float SlipSeconds = 0.55f, SlipSpeed = 3f;

        /// <summary>Quái bị bé ôm sát (mép ≤ 1 m) thì hồi đòn nhanh hơn × bấy nhiêu: đứng ôm cào không được yên lâu.</summary>
        public float MonsterHugPace = 1.35f;

        /// <summary>
        /// Trùm quái / đầu đàn đánh tay đôi (Săn quái không đổi): thế đứng dày × MonsterPoise, bị phá thế khựng MonsterStagger giây; choáng xong thì
        /// StunGuard giây sau mới choáng được nữa; đang lấy đà thì gồng cứng — Vồ / chiêu không cắt được, chỉ đỡ đúng lúc lóe vàng hoặc phá thế.
        /// (Trước đó trùm quái đứng khựng ~45% trận: người chơi cứ Vồ là trùm mất đòn.)
        /// </summary>
        public float MonsterPoise = 1.6f, MonsterStagger = 2f, StunGuard = 2.6f;

        /// <summary>
        /// Trùm quái / đầu đàn bị ôm sát giữa 2 đòn lớn thì tát trả 1 cái nhanh (vòng đỏ nhỏ, lóe vàng đỡ được): sức JabPower, lấy đà JabWindup giây,
        /// cách nhau ≥ JabEvery giây (nổi giận nhanh hơn). Trước đó quái đứng chịu cào suốt lúc hồi đòn.
        /// </summary>
        public float JabPower = 1.7f, JabWindup = 0.45f, JabEvery = 1.5f;

        /// <summary>
        /// Quái chỉ biết đánh gần (Nhờn, Dơi, Đá Rêu...): bé đứng xa quá ChaseAfter giây thì chồm một phát tới chỗ bé (nhảy đè, vòng đỏ báo trước),
        /// cách nhau ≥ ChaseEvery giây. Trước đó cứ chạy vòng cho hết giờ là thắng.
        /// </summary>
        public float ChaseAfter = 2f, ChaseEvery = 4.5f, ChaseRange = 6.5f, ChaseWindup = 0.7f, ChasePower = 2.6f, ChaseLead = 0.75f;

        /// <summary>Quái lao húc / quái bắn bị ôm sát: HopChance phần lần tới lượt đánh thì nhảy lùi HopSeconds giây (tốc độ HopSpeed) lấy đà rồi ra đòn xa.</summary>
        public float HopChance = 0.5f, HopSeconds = 0.34f, HopSpeed = 6.5f, HopEvery = 4.5f;

        public static float At(float[] a, BattleElement e) => a != null && (int)e >= 0 && (int)e < a.Length ? a[(int)e] : 1f;
    }

    /// <summary>
    /// Luật bãi của Leo tháp (GDD G53): mỗi chủ đề tháp 1 luật nhẹ, tác dụng lên CẢ 2 bên (dụ đối thủ vào vùng nguy hiểm cũng được).
    /// Chạy trong trận (tất định theo seed), có vùng báo trước như chiêu.
    /// </summary>
    public enum DuelHazard
    {
        None = 0,
        /// <summary>Rừng Nấm: nấm độc mọc lên rồi nổ bào tử — trúng thì chậm + trúng độc nhẹ.</summary>
        Spores = 1,
        /// <summary>Hồ Sương Mù: sương dày, vùng đỏ ở xa mờ đi (bot khó thấy chiêu từ xa hơn).</summary>
        Fog = 2,
        /// <summary>Đồi Cỏ Gió: từng cơn gió (báo trước bằng mũi tên) đẩy lệch cả 2 bé.</summary>
        Wind = 3,
        /// <summary>Hang Pha Lê: cột pha lê giữa bãi — chặn đường đi, đạn chạm cột thì bật lại.</summary>
        Crystals = 4,
        /// <summary>Núi Lửa: dung nham trào lên thành vũng, đứng trong vũng thì bị đốt.</summary>
        Lava = 5,
        /// <summary>Đầm Lầy Độc: vũng lầy cố định, lội qua thì chạy chậm.</summary>
        Swamp = 6,
        /// <summary>Đồng Tuyết: mặt băng trơn — chạy có đà, khó dừng, khó đổi hướng.</summary>
        Ice = 7,
        /// <summary>Sa Mạc Cát: hố cát lún mở ra (báo trước), hút ai đứng gần vào giữa.</summary>
        Quicksand = 8,
        /// <summary>Thành Cổ Bóng Tối: bãi tối, chỉ có vài ngọn đèn — đứng trong ánh đèn đánh mạnh hơn.</summary>
        Darkness = 9,
        /// <summary>Đỉnh Tháp Sấm: sét đánh xuống chỗ 2 bé đang đứng (báo trước), trúng thì mất máu + choáng ngắn.</summary>
        Lightning = 10,
    }

    /// <summary>Thao tác 1 bên gửi trong 1 bước: 4 đòn gốc (Vồ / chiêu hệ / khiên / Tuyệt chiêu), vuốt = lướt né, hoặc chiêu thêm (16 + SkillId, <see cref="DuelMoves"/>).</summary>
    public enum DuelAction : byte { None = 0, Pounce = 1, Skill = 2, Defend = 3, Ultimate = 4, Dodge = 5 }

    /// <summary>
    /// Lệnh điều khiển 1 bé trong trận 1vs1 (gọn để gửi qua mạng): thao tác + hạng nét vẽ; lướt né kèm hướng lượng tử hóa -100..100.
    /// Bé tự di chuyển (G69) nên không còn hướng chạy. Cùng chuỗi lệnh ở cùng bước => mọi máy ra cùng 1 trận.
    /// </summary>
    public struct DuelCommand : IEquatable<DuelCommand>
    {
        public const int Scale = 100;

        public sbyte MoveX, MoveY;
        public DuelAction Action;

        /// <summary>Hạng nét vẽ (<see cref="HandPlay.GradeByte"/>: 0 = không vẽ, 1 Tạm, 2 thường, 3 Hoàn hảo). MoveX / MoveY chỉ dùng cho hướng lướt né.</summary>
        public byte Grade;

        /// <summary>Lệnh vẽ hình ra đòn kèm hạng nét vẽ (0 Tạm, 1 thường, 2 Hoàn hảo).</summary>
        public static DuelCommand Drawn(DuelAction action, int grade) =>
            new DuelCommand { Action = action, Grade = (byte)HandPlay.GradeByte(Math.Max(0, Math.Min(2, grade))) };

        /// <summary>Lệnh lướt né theo hướng (x, y) trên bãi.</summary>
        public static DuelCommand Roll(float x, float y)
        {
            float m = (float)Math.Sqrt(x * x + y * y);
            if (m > 1f)
            {
                x /= m;
                y /= m;
            }
            return new DuelCommand { MoveX = Q(x), MoveY = Q(y), Action = DuelAction.Dodge };
        }

        /// <summary>Hạng nét vẽ (0 Tạm, 1 thường, 2 Hoàn hảo); -1 = không vẽ.</summary>
        public int RuneGrade => Grade == 0 ? -1 : HandPlay.GradeOf(Grade);

        /// <summary>Lệnh ra đòn không kèm nét vẽ (test, công cụ): sức như nét thường.</summary>
        public static DuelCommand Do(DuelAction action) => new DuelCommand { Action = action };

        public float X => MoveX / (float)Scale;
        public float Y => MoveY / (float)Scale;

        /// <summary>Gói vào 1 số nguyên (mạng): bit 0–7 X + 128, 8–15 Y + 128, 16–23 thao tác, 24–30 hạng nét vẽ (G60).</summary>
        public int Pack() => (MoveX + 128) | ((MoveY + 128) << 8) | ((int)Action << 16) | ((Grade & 0x7F) << 24);

        /// <summary>Giải gói; số hỏng (thao tác lạ, ngoài khoảng) thì thành lệnh an toàn.</summary>
        public static DuelCommand Unpack(int v)
        {
            int x = (v & 0xFF) - 128, y = ((v >> 8) & 0xFF) - 128, a = (v >> 16) & 0xFF, g = (v >> 24) & 0x7F;
            DuelAction act = DuelMoves.Valid(a) ? (DuelAction)a : DuelAction.None;
            if (act != DuelAction.Dodge) x = y = 0;
            return new DuelCommand
            {
                MoveX = (sbyte)Math.Max(-Scale, Math.Min(Scale, x)),
                MoveY = (sbyte)Math.Max(-Scale, Math.Min(Scale, y)),
                Action = act,
                Grade = (byte)(act != DuelAction.None && act != DuelAction.Dodge ? Math.Min(3, g) : 0),
            };
        }

        public bool Equals(DuelCommand o) => MoveX == o.MoveX && MoveY == o.MoveY && Action == o.Action && Grade == o.Grade;
        public override bool Equals(object obj) => obj is DuelCommand o && Equals(o);
        public override int GetHashCode() => Pack();
        public override string ToString() => Action + (Action == DuelAction.Dodge ? " (" + MoveX + "," + MoveY + ")" : "");

        private static sbyte Q(float v) => (sbyte)Math.Max(-Scale, Math.Min(Scale, (int)Math.Round(v * Scale)));
    }

    /// <summary>1 việc vừa xảy ra trong bước mô phỏng 1vs1 (View chạy hoạt cảnh + tiếng theo). Dùng chung kiểu việc với Săn quái.</summary>
    public struct DuelEvent
    {
        public HuntEventKind Kind;

        /// <summary>Bên làm (tung chiêu, cào, vồ) hoặc bên chịu (PetHurt, Burn, Stunned, Healed, Shielded).</summary>
        public int Side;

        /// <summary>Bên bị đánh (Hit), -1 = không có.</summary>
        public int Target;

        public float Amount;
        public bool Crit;
        public float X, Y;
        public int Value;
        public HuntHitTag Tag;
    }

    /// <summary>Khắc hệ giữa 2 bé: vòng 5 hệ Nước › Lửa › Thép › Ánh Sáng › Bóng Tối › Nước. Không hệ thì không khắc.</summary>
    public static class DuelElements
    {
        public static BattleElement Beats(BattleElement e)
        {
            switch (e)
            {
                case BattleElement.Water: return BattleElement.Fire;
                case BattleElement.Fire: return BattleElement.Steel;
                case BattleElement.Steel: return BattleElement.Light;
                case BattleElement.Light: return BattleElement.Shadow;
                case BattleElement.Shadow: return BattleElement.Water;
                default: return BattleElement.None;
            }
        }

        /// <summary>+1 = đòn hệ `attack` khắc bé hệ `defender`, -1 = bị kháng, 0 = thường.</summary>
        public static int Match(BattleElement attack, BattleElement defender)
        {
            if (attack == BattleElement.None || defender == BattleElement.None) return 0;
            if (Beats(attack) == defender) return 1;
            return Beats(defender) == attack ? -1 : 0;
        }

        public static float Factor(BattleElement attack, BattleElement defender, DuelConfig cfg)
        {
            int m = Match(attack, defender);
            return m > 0 ? cfg.WeakMultiplier : m < 0 ? cfg.ResistMultiplier : 1f;
        }
    }

    /// <summary>Đạn của 1 bé trong trận 1vs1 (cầu lửa, bóng nước, gai thép).</summary>
    public sealed class DuelShot
    {
        public int Id;
        public int Owner;
        public HuntLook Look;
        public HuntSkillDef Skill;
        public float X, Y, VX, VY, Radius, Power, RangeLeft;
        public float TargetX, TargetY;
        public bool Explodes;
        public int PierceLeft;
        public bool Alive = true;
        internal bool Hit, NearMiss;
    }

    /// <summary>Vùng chờ rơi của ai: chiêu của bé / đòn quái (vùng đỏ báo trước, quái tự ra đòn) / luật bãi (Owner = -1, trúng cả 2 bên).</summary>
    public enum DuelStrikeKind : byte { Skill = 0, Monster = 1, Hazard = 2 }

    /// <summary>Chiêu đang chờ rơi xuống (View vẽ vùng báo trước màu hệ của bên tung).</summary>
    public sealed class DuelStrike
    {
        public int Id;

        /// <summary>Bên tung (0 / 1); -1 = luật bãi.</summary>
        public int Owner;
        public DuelStrikeKind Kind;

        /// <summary>Chỉ để báo trước (đòn quái: quái tự ra đòn đúng lúc; bot + View đọc vùng này). Hết giờ thì tắt, không tự gây đòn.</summary>
        public bool WarnOnly;

        /// <summary>Đòn quái bị cắt ngang (khựng / phá thế): vùng tắt, không nổ.</summary>
        public bool Cancelled;

        public DuelHazard Hazard;
        public HuntZone Zone;
        public float Delay;
        public HuntSkillDef Skill;
        public HuntLook Look;
        public int Index;

        /// <summary>Số chung của mọi nhát trong cùng 1 lần tung chiêu (người chơi thấy 1 mối nguy, không phải 6).</summary>
        public int Cast => Id - Index;
        public bool Done;

        /// <summary>Cả đoạn báo trước dài bao giây (vòng canh né khép dần theo Delay / Total).</summary>
        public float Total;
    }

    /// <summary>Đối thủ là quái (Leo tháp): loại quái + chỉ số trong trận (máu = Hp × HpScale như bé) + đầu đàn.</summary>
    public struct DuelMonsterSpec
    {
        public MonsterKind Kind;
        public HunterStats Stats;
        public bool Elite;

        /// <summary>Hệ nó sợ / kháng trong trận này; cả hai None = theo sách quái.</summary>
        public BattleElement Weak, Resist;
    }

    /// <summary>Boss bé nhiễm bóng (Leo tháp): 2 giai đoạn + nổi giận; Shifter = đổi hệ mỗi khi mất 1/5 máu (Chúa Tể Bóng Đêm).</summary>
    public enum DuelBossKind : byte { None = 0, Villain = 1, Shifter = 2 }

    /// <summary>Bị dồn sát viền thì làm gì (chỉ Leo tháp): không gì / quái nhỏ lách ra / trùm, tinh anh nổ sóng phá vây.</summary>
    public enum DuelCorner : byte { None = 0, Slip = 1, Burst = 2 }

    /// <summary>1 bé trong trận 1vs1: thân + vị trí dùng lại <see cref="Hunter"/> của Săn quái, cùng bộ chiêu theo loài × hệ × giai đoạn.</summary>
    public sealed class DuelFighter
    {
        public int Side;
        public Hunter Body;
        public BattleKit Kit;

        /// <summary>Nửa bề ngang thân (m): bé = HunterSize, quái theo MonsterDef (đầu đàn to hơn).</summary>
        public float Size;

        /// <summary>Đối thủ là quái (Leo tháp): trạng thái đòn quái (lấy đà / ra đòn / nghỉ, vùng đỏ, thế đứng, giai đoạn trùm). null = bé.</summary>
        public HuntMonster Monster;
        public bool IsMonster => Monster != null;

        /// <summary>Boss bé nhiễm bóng: loại boss, giai đoạn (0 → 1 → 2 nổi giận), đang gầm (miễn thương), bậc đổi hệ đã qua.</summary>
        public DuelBossKind Boss;
        public int BossPhase;
        public bool Enraged;
        public int ShiftStep;

        /// <summary>Boss đang gầm sang giai đoạn 2: đứng yên, không ăn đòn.</summary>
        public float RoarLeft;

        /// <summary>Bị dồn sát viền: cách thoát, đã bị ép bao giây, đang gồng phá vây còn bao giây (&gt; 0 = đang gồng).</summary>
        public DuelCorner Corner;
        public float CornerT, BurstLeft;
        internal float CornerCd, SlipLeft, SlipSide;

        /// <summary>Quái: đang nhảy lùi lấy đà còn bao giây (View vẽ cú nhảy), hướng nhảy, bao lâu nữa mới nhảy lại; còn miễn choáng bao giây.</summary>
        public float HopLeft;
        internal float HopX, HopY, HopCd, StunGuard, JabCd;
        internal MonsterAttackDef JabDef, ChaseDef;
        internal float FarT, ChaseCd;
        internal MonsterAttackDef BurstDef;

        /// <summary>Đã bật khiên hệ lần nào chưa (thử thách "không dùng khiên").</summary>
        public bool UsedGuard;

        /// <summary>Đà chạy trên băng (luật bãi Đồng Tuyết).</summary>
        public float VelX, VelY;

        /// <summary>Quái: các vùng báo đòn đang lấy đà (cắt ngang thì tắt hết) + phần thời gian thêm sau lúc ra đòn (nhảy đè / lao húc).</summary>
        internal readonly List<DuelStrike> Warns = new List<DuelStrike>();
        internal float WarnExtra;
        /// <summary>Quái vừa bị cào cắt đòn: lần lấy đà kế không bị cào thường cắt nữa (vồ / phản đòn / chiêu mạnh vẫn cắt).</summary>
        internal bool Braced;
        /// <summary>Nhịp tính máu khi đứng trong vùng luật bãi.</summary>
        internal float HazardTick;

        public HuntMeleeDef Melee;
        public HuntPounceDef PounceDef;
        public HuntSkillDef SkillDef;
        public HuntDefenseDef DefenseDef;
        public HuntSkillDef UltimateDef;

        /// <summary>G96: có mang Vồ (chữ V) không; các chiêu thêm; chiêu vừa ra (View nói tên).</summary>
        public bool HasPounce = true;
        public DuelMove[] Extras = Array.Empty<DuelMove>();
        public SkillId LastMove;

        /// <summary>Chiêu đang chạy: Bốn Lá, vòng suối (chỗ đặt), mèo thần còn bao giây.</summary>
        public float MightLeft, OasisLeft, OasisX, OasisY, SpiritLeft;
        internal float OasisT, SpiritT;
        internal readonly float[] TrapPower = new float[SkillBook.Count + 1];

        /// <summary>Hồi đòn thường × bấy nhiêu (SPD so với đối thủ), tốc độ chạy × bấy nhiêu.</summary>
        public float Cadence = 1f, Speed = 1f;

        /// <summary>Hiệu ứng đang dính: cháy / độc / chảy máu (máu mất mỗi giây), chậm, choáng, bị hút về tâm hố đen.</summary>
        public float DotLeft, DotDps, DotT;
        public DotKind Dot;
        public float SlowLeft, StunLeft;
        public float PullLeft, PullX, PullY, PullSpeed;

        /// <summary>G69: nhịp cào kế tiếp trong chuỗi 0..2 (2 = nhát kết).</summary>
        public int Beat;
        internal float BeatLeft;

        /// <summary>G69: bước chân tự động đang đi (lượn / bật lùi), còn bao giây.</summary>
        public DuelFoot Foot;
        public float FootLeft;
        internal float FootX, FootY;

        /// <summary>Lượn về bên nào (-1 / 1): HunterView nghiêng người theo.</summary>
        public float FootSide;

        /// <summary>G69: đang gồng chiêu còn bao giây; đạn / cú lướt chém đợi gồng xong mới ra.</summary>
        public float CastLeft;
        internal HuntSkillDef Pending;
        internal DuelStrike PendingWarn;

        /// <summary>G69 liên chiêu: đang nối mấy hình, còn bao giây để nối tiếp, hình vừa vẽ, chuỗi dài nhất trận.</summary>
        public int Chain, BestChain;
        public float ChainLeft;
        public DuelAction ChainLast;

        /// <summary>Lần lướt gần nhất cách đây bao giây; sức cú Vồ đang bay (nét vẽ × liên chiêu).</summary>
        internal float PouncePower = 1f, RollFromX, RollFromY;

        /// <summary>Lần vuốt né gần nhất cách đây mấy giây.</summary>
        public float RollAgo = 99f;

        /// <summary>Thống kê (thẻ kết quả, đo cân bằng, bot).</summary>
        public float Dealt;
        public int Hits, Hurts, Dodges, Counters, Casts;

        /// <summary>G60: né chuẩn được bao lần; bị né chuẩn xong đang hở bao giây (ăn đòn ×OpenBonus khi bị Vồ).</summary>
        public int Perfects;
        public float ExposedLeft;

        public bool Alive => Body.Action != HunterAction.Dead;
        public bool Stunned => StunLeft > 0f;
        public float Hp01 => Body.Hp01;
        public float X => Body.X;
        public float Y => Body.Y;
    }
}
