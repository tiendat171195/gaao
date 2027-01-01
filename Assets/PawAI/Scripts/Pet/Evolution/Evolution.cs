using System;
using System.Collections.Generic;
using PawAI.Core;

namespace PawAI.Pet
{
    /// <summary>
    /// Giai đoạn tiến hóa (Phase 23: theo giờ lớn — mốc gốc Baby → Child D1 → Teen D3 → Adult D7 → Ultimate D15 nếu đủ điều kiện;
    /// chăm tốt thì nhanh hơn, tối đa ~1/3).
    /// </summary>
    public enum EvolutionStage { Baby = 0, Child = 1, Teen = 2, Adult = 3, Ultimate = 4 }

    /// <summary>5 dạng Adult của bộ Gen 1. None = chưa tới Adult.</summary>
    public enum AdultForm { None = 0, Fire = 1, Water = 2, Light = 3, Steel = 4, Shadow = 5 }

    /// <summary>4 hướng tập (TrainingVector).</summary>
    public enum TrainingAxis { Strength = 0, Speed = 1, Care = 2, Shadow = 3 }

    /// <summary>Ready = đủ giờ lớn, bé vào kén chờ bạn chạm (lễ tiến hóa). UltimateStar = vừa thêm 1 sao Ultimate.</summary>
    public enum EvolutionChange { None, Evolved, DnaDrifted, Ready, UltimateStar }

    /// <summary>Điểm tập 4 hướng.</summary>
    public sealed class TrainingVector
    {
        public float Strength;
        public float Speed;
        public float Care;
        public float Shadow;

        public float Get(TrainingAxis a)
        {
            switch (a)
            {
                case TrainingAxis.Strength: return Strength;
                case TrainingAxis.Speed: return Speed;
                case TrainingAxis.Care: return Care;
                default: return Shadow;
            }
        }

        public void Add(TrainingAxis a, float v)
        {
            switch (a)
            {
                case TrainingAxis.Strength: Strength += v; break;
                case TrainingAxis.Speed: Speed += v; break;
                case TrainingAxis.Care: Care += v; break;
                default: Shadow += v; break;
            }
        }

        public float Sum => Strength + Speed + Care + Shadow;

        /// <summary>Điểm tập thật (săn, chơi, chăm): tính vào lực chiến. Bóng tối là do bé bị bỏ bê nên không tính.</summary>
        public float Trained => Math.Max(0f, Strength) + Math.Max(0f, Speed) + Math.Max(0f, Care);

        public void Clear() => Strength = Speed = Care = Shadow = 0f;

        public override string ToString() =>
            "Sức mạnh " + Strength.ToString("0") + " · Tốc độ " + Speed.ToString("0") + " · Chăm sóc " + Care.ToString("0") +
            " · Bóng tối " + Shadow.ToString("0");
    }

    /// <summary>Dữ liệu lớn lên của 1 con thú (lưu trong file).</summary>
    public sealed class PetGrowth
    {
        public EvolutionStage Stage = EvolutionStage.Baby;

        /// <summary>Dạng Adult đã chốt lúc lên Adult (None khi chưa tới).</summary>
        public AdultForm Form = AdultForm.None;

        /// <summary>Hệ do người chơi chọn bằng đá (GDD G89), không phải theo thang đo.</summary>
        public bool FormByStone;

        public TrainingVector Training = new TrainingVector();

        /// <summary>Điểm tập chủ động trong ngày tuổi `TrainingDay` (để giới hạn mỗi ngày).</summary>
        public TrainingVector TrainedToday = new TrainingVector();
        public int TrainingDay;

        /// <summary>Mức chăm sóc từng giờ (0..100) của tối đa 168 giờ gần nhất => CareScore.</summary>
        public List<float> CareHours = new List<float>();
        public double PartialCare;
        public double PartialHours;

        /// <summary>Số chiêu đã thuộc (0..4) — tính lại từ SkillProgress mỗi khi tập.</summary>
        public int LearnedSkills;

        /// <summary>
        /// Số lần ra đúng từng đòn ở sân tập (số = MoveKind): 0 cắn, 1 húc, 2 chiêu hệ 1, 3 Tuyệt chiêu; Phase 16 thêm 4 bổ xuống,
        /// 5 chiêu hệ 2, 6 chiêu hệ 3 (file lưu cũ 4 ô: EvolutionService tự nới).
        /// </summary>
        public int[] SkillProgress = new int[7];

        /// <summary>
        /// Phase 16.3: độ thuần thục từng đòn vẽ hình (0..1, số = MoveKind: 2 / 5 / 6 chiêu hệ, 3 Tuyệt chiêu) — trung bình trượt của độ đẹp
        /// mỗi lần bạn tự vẽ ra chiêu trong trận (bé tự đánh không tính). File cũ không có: EvolutionService tự tạo.
        /// </summary>
        public float[] SkillMastery = new float[7];

        /// <summary>Lần gần nhất đang ốm (Ultimate cần 7 ngày không bệnh).</summary>
        public DateTime? LastIllUtc;

        /// <summary>DNA đã trượt về dạng đang nghiêng tới hết ngày tuổi này.</summary>
        public int DriftedDay;

        /// <summary>Phase 22: cách nuôi (ăn, vận động, tập) quyết định độ mập / săn chắc / cỡ thân. File lưu cũ không có: tạo mới.</summary>
        public Lifestyle Life = new Lifestyle();

        /// <summary>Phase 26: điểm tập tính bé đã sống theo từng hệ (thức đêm, phơi nắng, mê nước...). File lưu cũ không có: null = chưa có điểm.</summary>
        public ElementLedger Lived;

        /// <summary>
        /// Phase 23: giờ lớn = giờ thật theo sức khỏe (Khỏe ×1, Mệt ×0,5, Ốm 0) + giờ thưởng. Quyết định lúc lên giai đoạn.
        /// File lưu bản cũ (trước bản 12): PetService đặt = số giờ tuổi.
        /// </summary>
        public double GrowthHours;

        /// <summary>Giờ thưởng đã cộng trong ngày `BonusDay` (yyyy-MM-dd theo giờ trên máy), có trần mỗi ngày.</summary>
        public double BonusHoursToday;
        public string BonusDay;

        /// <summary>Phút thưởng từ vuốt ve / đồ chơi hôm nay (mỗi loại có trần riêng).</summary>
        public double StrokeMinutesToday;
        public double ToyMinutesToday;

        /// <summary>Phút thưởng từ hình nộm / đấu tập hôm nay (trần riêng).</summary>
        public double TrainingMinutesToday;

        /// <summary>
        /// Số sao ĐÃ trả giờ lớn của từng tầng tháp (phần tử i = tầng i + 1) / từng màn săn (GDD G102). Ghi theo bé: bé mới đánh lại từ đầu thì được lại.
        /// null = bé mới, hoặc file cũ: sao đang có coi như đã trả (<see cref="EvolutionService.AddStarGrowth"/>).
        /// </summary>
        public List<int> TowerStarsPaid;
        public List<int> HuntStarsPaid;

        /// <summary>Lần tắm gần nhất ĐƯỢC cộng giờ lớn (lưu lại: tắt mở game không tắm lại lấy thưởng được). File lưu cũ / bé mới: null = lần tắm tới được cộng.</summary>
        public DateTime? LastBathGrowthUtc;

        /// <summary>Giấc ngủ gần nhất ĐƯỢC cộng giờ lớn (như <see cref="LastBathGrowthUtc"/>).</summary>
        public DateTime? LastSleepGrowthUtc;

        /// <summary>Đủ giờ lớn lên giai đoạn sau, bé đang chờ trong kén sáng tới khi bạn chạm (lễ tiến hóa).</summary>
        public bool EvolutionPending;

        /// <summary>Giờ lớn lúc lên Ultimate (âm = chưa lên). Sao Ultimate tính từ đây.</summary>
        public double UltimateAtGrowthHours = -1;

        /// <summary>Số sao Ultimate đã có (0..5, chỉ là hình).</summary>
        public int UltimateStars;

        /// <summary>Số quả bổ (bí ngô, cây 7 ngày) bé đã ăn: mỗi quả tăng hẳn Máu + Công 1 bậc, tối đa StatsConfig.TonicMax quả (25/12).</summary>
        public int Tonic;
    }

    /// <summary>Hình dáng theo giai đoạn: trọng số blendshape 5 dạng Adult (tổng = mức lớn) + Ultimate.</summary>
    public struct GrowthLook
    {
        public float Fire, Water, Light, Steel, Shadow;
        public bool Ultimate;

        /// <summary>Phase 22: dáng do cách nuôi (0 = gầy / chưa săn chắc). Size = hệ số cỡ thân, 0 = chưa biết (coi như 1).</summary>
        public float Fat, Fit, Size;

        /// <summary>
        /// Giai đoạn thật + 1 (0 = không rõ, đọc theo độ lớn tổng như trước). Đầu Child độ lớn tổng = 0 và đầu Teen = 0,35, dưới
        /// ngưỡng đọc của view, nên không có số này thì chạm kén xong bé vẫn mang hình giai đoạn cũ thêm vài giờ.
        /// </summary>
        public int StageHint;

        /// <summary>Phong cách hình ảnh theo cách nuôi: dễ thương (chăm sóc) / ngầu (chiến đấu), 0..1 mỗi hướng (24/12/2026).</summary>
        public PetStyle Style;

        public BodyLook Body => new BodyLook { Fat = Fat, Fit = Fit, Size = Size > 0f ? Size : 1f };

        public void SetBody(BodyLook b)
        {
            Fat = b.Fat;
            Fit = b.Fit;
            Size = b.Size;
        }

        public float Get(AdultForm f)
        {
            switch (f)
            {
                case AdultForm.Fire: return Fire;
                case AdultForm.Water: return Water;
                case AdultForm.Light: return Light;
                case AdultForm.Steel: return Steel;
                case AdultForm.Shadow: return Shadow;
                default: return 0f;
            }
        }

        public void Set(AdultForm f, float v)
        {
            switch (f)
            {
                case AdultForm.Fire: Fire = v; break;
                case AdultForm.Water: Water = v; break;
                case AdultForm.Light: Light = v; break;
                case AdultForm.Steel: Steel = v; break;
                case AdultForm.Shadow: Shadow = v; break;
            }
        }

        public float Total => Fire + Water + Light + Steel + Shadow;
    }

    /// <summary>Bước tính thêm cho mỗi khoảng thời gian (PetService gọi sau nhu cầu + sức khỏe). Dùng cho tiến hóa.</summary>
    public interface IPetStepper
    {
        void Step(PetData pet, double hours, DateTime endUtc);
    }

    /// <summary>
    /// Luật tiến hóa (C# thuần, không trạng thái) — GDD G7:
    /// giai đoạn theo tuổi; CareScore 7 ngày; dạng Adult theo hướng tập trội (+ tính cách, seed);
    /// từ Teen dáng + DNA trượt dần về dạng đang nghiêng; Ultimate khi đủ điều kiện.
    /// </summary>
    public static class EvolutionRules
    {
        public static readonly AdultForm[] Forms = { AdultForm.Fire, AdultForm.Water, AdultForm.Light, AdultForm.Steel, AdultForm.Shadow };

        /// <summary>Giai đoạn theo số ngày lớn (= giờ lớn / 24), chưa xét điều kiện Ultimate.</summary>
        public static EvolutionStage StageByGrowth(double growthDays, EvolutionConfig c) =>
            growthDays >= c.AdultAtDays ? EvolutionStage.Adult
            : growthDays >= c.TeenAtDays ? EvolutionStage.Teen
            : growthDays >= c.ChildAtDays ? EvolutionStage.Child
            : EvolutionStage.Baby;

        /// <summary>Số ngày lớn (giờ lớn / 24).</summary>
        public static double GrowthDays(PetGrowth g) => g == null ? 0.0 : g.GrowthHours / 24.0;

        /// <summary>Giờ lớn cần để tới giai đoạn `stage` (Baby = 0).</summary>
        public static double HoursFor(EvolutionStage stage, EvolutionConfig c)
        {
            switch (stage)
            {
                case EvolutionStage.Child: return c.ChildAtDays * 24.0;
                case EvolutionStage.Teen: return c.TeenAtDays * 24.0;
                case EvolutionStage.Adult: return c.AdultAtDays * 24.0;
                case EvolutionStage.Ultimate: return c.UltimateAtDays * 24.0;
                default: return 0.0;
            }
        }

        /// <summary>1 giờ thật được tính bấy nhiêu giờ lớn theo sức khỏe: Khỏe 1, Mệt 0,5, Ốm / Nguy kịch / Mất 0.</summary>
        public static double GrowthFactor(HealthStage h, EvolutionConfig c)
        {
            switch (h)
            {
                case HealthStage.Healthy: return 1.0;
                case HealthStage.Tired: return c.TiredGrowthFactor;
                default: return 0.0;
            }
        }

        /// <summary>Giai đoạn kế tiếp (Ultimate thì không còn).</summary>
        public static EvolutionStage? NextStage(EvolutionStage s) =>
            s >= EvolutionStage.Ultimate ? (EvolutionStage?)null : (EvolutionStage)((int)s + 1);

        /// <summary>Còn bao nhiêu giờ lớn nữa tới giai đoạn kế (0 = đủ giờ; Ultimate còn cần điều kiện khác). Ultimate rồi: 0.</summary>
        public static double HoursToNext(PetGrowth g, EvolutionConfig c)
        {
            EvolutionStage? next = g == null ? EvolutionStage.Child : NextStage(g.Stage);
            if (next == null) return 0.0;
            return Math.Max(0.0, HoursFor(next.Value, c) - (g?.GrowthHours ?? 0.0));
        }

        /// <summary>Vòng lớn trên chip tên: đã đi được bao nhiêu phần đường từ giai đoạn này tới giai đoạn sau (0..1). Ultimate: 1.</summary>
        public static float ProgressToNext(PetGrowth g, EvolutionConfig c)
        {
            if (g == null) return 0f;
            EvolutionStage? next = NextStage(g.Stage);
            if (next == null) return 1f;
            double from = HoursFor(g.Stage, c), to = HoursFor(next.Value, c);
            return Clamp01((float)((g.GrowthHours - from) / Math.Max(0.01, to - from)));
        }

        /// <summary>Số sao Ultimate nên có theo giờ lớn tích được sau khi lên Ultimate (0..UltimateMaxStars).</summary>
        public static int StarsByGrowth(PetGrowth g, EvolutionConfig c)
        {
            if (g == null || g.Stage != EvolutionStage.Ultimate || g.UltimateAtGrowthHours < 0 || c.UltimateStarHours <= 0f) return 0;
            int n = (int)Math.Floor((g.GrowthHours - g.UltimateAtGrowthHours) / c.UltimateStarHours + 1e-9);
            return Math.Max(0, Math.Min(c.UltimateMaxStars, n));
        }

        /// <summary>Đủ giờ lớn (và điều kiện, với Ultimate) để lên giai đoạn kế chưa.</summary>
        public static bool ReadyForNext(PetData pet, DateTime now, EvolutionConfig c)
        {
            PetGrowth g = pet?.Growth;
            if (g == null) return false;
            if (g.Stage < EvolutionStage.Adult) return StageByGrowth(GrowthDays(g), c) > g.Stage;
            return g.Stage == EvolutionStage.Adult && CanUltimate(pet, now, c);
        }

        /// <summary>
        /// Lên 1 giai đoạn (lễ tiến hóa xong, hoặc lớn ngay khi EvolveOnTap = false): Adult thì chốt dạng theo hướng tập,
        /// Ultimate thì ghi giờ lớn để tính sao. Bỏ cờ chờ. Trả false nếu đã Ultimate.
        /// `chosen` = hệ người chơi chọn bằng đá, chỉ có nghĩa ở lần lên Adult; None = theo thang đo như thường.
        /// </summary>
        public static bool Advance(PetData pet, EvolutionConfig c, AdultForm chosen = AdultForm.None)
        {
            PetGrowth g = pet?.Growth;
            if (g == null || g.Stage >= EvolutionStage.Ultimate) return false;
            g.Stage = (EvolutionStage)((int)g.Stage + 1);
            if (g.Stage == EvolutionStage.Adult)
            {
                g.FormByStone = chosen != AdultForm.None;
                g.Form = g.FormByStone ? chosen : FormFor(pet, c);
            }
            if (g.Stage == EvolutionStage.Ultimate)
            {
                g.UltimateAtGrowthHours = g.GrowthHours;
                g.UltimateStars = 0;
            }
            g.EvolutionPending = false;
            return true;
        }

        /// <summary>CareScore 0..100 = trung bình mức chăm sóc các giờ gần nhất (chưa đủ 1 giờ thì lấy giờ đang tính dở).</summary>
        public static float CareScore(PetGrowth g)
        {
            if (g == null) return 0f;
            double sum = 0;
            int n = 0;
            foreach (float h in g.CareHours)
            {
                sum += h;
                n++;
            }
            if (g.PartialHours > 1e-6)
            {
                double partial = g.PartialCare / g.PartialHours;
                double w = Math.Min(1.0, g.PartialHours);
                return (float)((sum + partial * w) / (n + w));
            }
            return n == 0 ? 100f : (float)(sum / n);
        }

        /// <summary>Điểm 4 hướng sau khi cộng tính cách (+15% hướng hợp tính) và nhiễu theo seed (±10%).</summary>
        public static float[] AxisScores(TrainingVector v, HiddenGenes hidden, EvolutionConfig c)
        {
            var s = new[] { v.Strength, v.Speed, v.Care, v.Shadow };
            uint seed = hidden != null ? hidden.Seed : 0u;
            var rng = new SeededRandom(seed, 77UL);
            for (int i = 0; i < 4; i++)
                s[i] *= 1f + (float)(rng.NextDouble() * 2.0 - 1.0) * c.SeedNoise;
            if (hidden != null)
            {
                float b = c.PersonalityBonus;
                switch (hidden.Personality)
                {
                    case Personality.Fiery: s[0] *= 1f + b; break;
                    case Personality.Playful: s[1] *= 1f + b; break;
                    case Personality.Calm: s[2] *= 1f + b; break;
                    case Personality.Moody: s[3] *= 1f + b; break;
                    case Personality.Proud: s[0] *= 1f + b * 0.6f; s[1] *= 1f + b * 0.4f; break;
                    case Personality.Curious: s[1] *= 1f + b * 0.6f; s[2] *= 1f + b * 0.4f; break;
                    case Personality.Shy: s[2] *= 1f + b * 0.6f; s[3] *= 1f + b * 0.4f; break;
                    case Personality.Lazy: s[3] *= 1f + b * 0.6f; s[2] *= 1f + b * 0.4f; break;
                }
            }
            return s;
        }

        /// <summary>
        /// Hệ chỉ theo phần cách tập (Phase 26, phần 50% của thang đo <see cref="ElementScale"/>): Sức mạnh → Lửa, Tốc độ → Nước,
        /// Chăm sóc → Ánh sáng (điểm chăm phải trên 40, đủ ở 70), tập đều cả 3 hướng → Thép, Bóng tối (+ điểm chăm dưới 40) → Bóng tối.
        /// Không ép hệ nào: bỏ bê chỉ cộng thêm vào Bóng tối. Chưa tập gì → Thép.
        /// </summary>
        public static AdultForm DecideForm(TrainingVector v, HiddenGenes hidden, float careScore, EvolutionConfig c)
        {
            float[] raw = ElementScale.TrainingRaw(v, hidden, careScore, c);
            float sum = 0f;
            foreach (float x in raw) sum += x;
            if (sum <= 1e-4f) return AdultForm.Steel;
            return ElementScale.Pick(raw, null);
        }

        private static AdultForm FormOf(TrainingAxis a)
        {
            switch (a)
            {
                case TrainingAxis.Strength: return AdultForm.Fire;
                case TrainingAxis.Speed: return AdultForm.Water;
                case TrainingAxis.Care: return AdultForm.Light;
                default: return AdultForm.Shadow;
            }
        }

        /// <summary>Thuộc đủ chiêu (đấu) hoặc đủ trò (chăm) để lên Ultimate.</summary>
        public static bool KnowsEnough(PetData pet, EvolutionConfig c) =>
            !c.UltimateNeedsSkills || pet.Growth.LearnedSkills >= c.UltimateSkillsNeeded || BondRules.TrickCount(pet.Bond) >= c.UltimateTricksNeeded;

        /// <summary>
        /// Các điều kiện Ultimate (ngoài số ngày) bé còn thiếu, ghi ngắn để hiện trên chip tên / thẻ lên Adult; rỗng = đủ hết.
        /// Phase 1 ẩn sổ tay + mẹo nên đây là chỗ duy nhất người chơi biết cần gì (soát Phase 1, 12/12/2026).
        /// </summary>
        public static List<string> UltimateNeeds(PetData pet, DateTime now, EvolutionConfig c)
        {
            var need = new List<string>();
            PetGrowth g = pet?.Growth;
            if (g == null) return need;
            if (!KnowsEnough(pet, c))
                need.Add("học đủ " + c.UltimateSkillsNeeded + " chiêu (" + Math.Min(g.LearnedSkills, c.UltimateSkillsNeeded) + "/" +
                         c.UltimateSkillsNeeded + ")");
            float care = CareScore(g);
            if (care < c.UltimateMinCareScore) need.Add("chăm đều tay 7 ngày (điểm chăm " + (int)care + "/" + (int)c.UltimateMinCareScore + ")");
            double healthyDays = g.LastIllUtc.HasValue ? (now - g.LastIllUtc.Value).TotalDays : pet.AgeDays(now);
            if (healthyDays < c.UltimateHealthyDays) need.Add("khỏe " + (int)c.UltimateHealthyDays + " ngày liền không ốm");
            return need;
        }

        /// <summary>Dạng đang nghiêng về (đã chốt thì là dạng đã chốt).</summary>
        public static AdultForm Leaning(PetData pet, EvolutionConfig c) =>
            pet.Growth.Form != AdultForm.None ? pet.Growth.Form : FormFor(pet, c);

        /// <summary>
        /// Dạng Adult (hệ) của bé — LUÔN do tiến hóa quyết định, không do màu DNA. Phase 26: thang đo nhiều yếu tố
        /// (<see cref="ElementScale"/>): 50% cách tập + 25% tập tính (bẩm sinh + đã sống) + 25% điều bé muốn (bộ não).
        /// Loài + hệ = 1 dạng riêng có tên, dáng, bộ chiêu riêng (<see cref="SpeciesForms"/>), vd mèo hệ Lửa thành Mèo Hỏa Ngục.
        /// </summary>
        public static AdultForm FormFor(PetData pet, EvolutionConfig c) => ElementScale.Decide(pet, c);

        /// <summary>
        /// Đủ điều kiện Ultimate (G7): đủ giờ lớn (mốc gốc 15 ngày), CareScore ≥ 80, 7 ngày không bệnh, và thuộc đủ 4 chiêu đấu
        /// HOẶC thuộc đủ 4 trò (Phase 12.2: đường cho người thích chăm bé, không thích đánh nhau).
        /// </summary>
        public static bool CanUltimate(PetData pet, DateTime now, EvolutionConfig c)
        {
            PetGrowth g = pet.Growth;
            if (g.Stage != EvolutionStage.Adult || GrowthDays(g) < c.UltimateAtDays - 1e-9) return false;
            if (CareScore(g) < c.UltimateMinCareScore || !KnowsEnough(pet, c)) return false;
            double healthyDays = g.LastIllUtc.HasValue ? (now - g.LastIllUtc.Value).TotalDays : pet.AgeDays(now);
            return healthyDays >= c.UltimateHealthyDays;
        }

        /// <summary>
        /// Dáng tiến hóa chỉ từ giai đoạn + dạng (không có điểm tập): dựng hình thú đối thủ PvP, chân dung bé đã mất trên bia mộ.
        /// Child lớn đều, Teen nghiêng về dạng sắp thành, Adult / Ultimate đủ dạng.
        /// </summary>
        public static GrowthLook LookOf(EvolutionStage stage, AdultForm form, EvolutionConfig c)
        {
            var look = new GrowthLook { StageHint = (int)stage + 1, Style = PetStyleRules.OfStage(stage) };
            switch (stage)
            {
                case EvolutionStage.Child:
                    foreach (AdultForm f in Forms) look.Set(f, c.ChildGrowth * 0.5f / Forms.Length);
                    break;
                case EvolutionStage.Teen:
                    float total = (c.ChildGrowth + c.TeenGrowth) * 0.5f;
                    foreach (AdultForm f in Forms) look.Set(f, f == form ? total * 0.6f : total * 0.1f);
                    break;
                case EvolutionStage.Adult:
                case EvolutionStage.Ultimate:
                    if (form != AdultForm.None) look.Set(form, 1f);
                    look.Ultimate = stage == EvolutionStage.Ultimate;
                    break;
            }
            return look;
        }

        /// <summary>
        /// Hình dáng theo giờ lớn: Baby = gốc; Child lớn đều (trung bình 5 dạng); Teen nghiêng dần về dạng đang nghiêng;
        /// Adult / Ultimate = đúng dạng đã chốt.
        /// </summary>
        public static GrowthLook Look(PetData pet, DateTime now, EvolutionConfig c)
        {
            var look = new GrowthLook();
            PetGrowth g = pet.Growth;
            look.StageHint = (int)g.Stage + 1;
            look.SetBody(LifestyleRules.Body(g.Life));
            look.Style = PetStyleRules.Of(g);
            double age = GrowthDays(g);
            if (g.Stage >= EvolutionStage.Adult && g.Form != AdultForm.None)
            {
                look.Set(g.Form, 1f);
                look.Ultimate = g.Stage == EvolutionStage.Ultimate;
                return look;
            }
            if (g.Stage == EvolutionStage.Teen)
            {
                float t = Clamp01((float)((age - c.TeenAtDays) / Math.Max(0.01, c.AdultAtDays - c.TeenAtDays)));
                float total = c.ChildGrowth + (c.TeenGrowth - c.ChildGrowth) * t;
                AdultForm lean = Leaning(pet, c);
                foreach (AdultForm f in Forms)
                    look.Set(f, f == lean ? total * (0.2f + 0.8f * t) : total * 0.2f * (1f - t));
                return look;
            }
            if (g.Stage == EvolutionStage.Child)
            {
                float t = Clamp01((float)((age - c.ChildAtDays) / Math.Max(0.01, c.TeenAtDays - c.ChildAtDays)));
                float each = c.ChildGrowth * t / Forms.Length;
                foreach (AdultForm f in Forms) look.Set(f, each);
            }
            return look;
        }

        /// <summary>
        /// 1 bước thời gian: ghi mức chăm sóc, cộng Bóng tối khi bị bỏ bê / ốm, cộng giờ lớn theo sức khỏe, lên giai đoạn khi đủ
        /// giờ lớn (EvolveOnTap: vào kén chờ bạn chạm — Ready), thêm sao Ultimate, trượt DNA mỗi ngày từ Teen.
        /// Trả về thay đổi lớn nhất.
        /// </summary>
        public static EvolutionChange Step(PetData pet, double hours, DateTime endUtc, GameConfig cfg)
        {
            if (pet?.Growth == null || hours <= 0) return EvolutionChange.None;
            EvolutionConfig c = cfg.Evolution;
            PetGrowth g = pet.Growth;
            bool ill = pet.Health != null && HealthRules.IsIll(pet.Health.Stage);
            if (ill) g.LastIllUtc = endUtc;
            if (g.Life == null) g.Life = new Lifestyle();
            LifestyleRules.Decay(g.Life, hours);

            // mức chăm sóc của bước này: trung bình 4 nhu cầu (ốm thì chỉ tính nửa)
            PetNeeds n = pet.Needs;
            double q = (n.Satiety + n.Hygiene + n.Energy + n.Mood) / 4.0 * (ill ? c.SickCareFactor : 1.0);
            g.PartialCare += q * hours;
            g.PartialHours += hours;
            while (g.PartialHours >= 1.0 - 1e-9)
            {
                double avg = g.PartialCare / g.PartialHours;
                g.CareHours.Add((float)avg);
                g.PartialCare = Math.Max(0.0, g.PartialCare - avg);
                g.PartialHours = Math.Max(0.0, g.PartialHours - 1.0);
                if (g.PartialHours < 1e-9) g.PartialCare = 0;
            }
            int extra = g.CareHours.Count - c.CareWindowHours;
            if (extra > 0) g.CareHours.RemoveRange(0, extra);

            // bỏ bê / ốm => nghiêng về Bóng tối (không giới hạn theo ngày, nhưng chậm)
            if (!n.AllAtLeast(cfg.Needs.FullCareThreshold)) g.Training.Shadow += (float)(hours * c.ShadowPerNeglectHour);
            if (ill) g.Training.Shadow += (float)(hours * c.ShadowPerSickHour);

            // giờ lớn: giờ thật theo sức khỏe (đang chờ lễ tiến hóa vẫn tích tiếp)
            if (pet.Health != null) g.GrowthHours += hours * GrowthFactor(pet.Health.Stage, c);

            EvolutionChange change = CheckGrowth(pet, endUtc, c);
            double age = pet.AgeDays(endUtc);

            // DNA trượt dần về dạng đang nghiêng: từ ngày tuổi Teen, mỗi ngày 1 bước
            int day = (int)Math.Floor(age);
            if (c.DnaDriftOn && change == EvolutionChange.None && g.Stage >= EvolutionStage.Teen && day > g.DriftedDay && day >= (int)c.TeenAtDays)
            {
                g.DriftedDay = day;
                if (DriftDna(pet.Dna, Leaning(pet, c), day, c)) change = EvolutionChange.DnaDrifted;
            }
            return change;
        }

        /// <summary>
        /// Xét lên giai đoạn sau khi giờ lớn tăng (bước thời gian hoặc giờ thưởng): đủ giờ thì vào kén chờ (Ready) hoặc lớn ngay
        /// (Evolved, khi EvolveOnTap = false; lên từng bậc, tắt app lâu vẫn qua đủ các bậc ở các bước sau); Ultimate thì xét sao mới.
        /// </summary>
        public static EvolutionChange CheckGrowth(PetData pet, DateTime now, EvolutionConfig c)
        {
            PetGrowth g = pet?.Growth;
            if (g == null) return EvolutionChange.None;
            if (g.Stage == EvolutionStage.Ultimate)
            {
                int stars = StarsByGrowth(g, c);
                if (stars <= g.UltimateStars) return EvolutionChange.None;
                g.UltimateStars = stars;
                return EvolutionChange.UltimateStar;
            }
            if (g.EvolutionPending || !ReadyForNext(pet, now, c)) return EvolutionChange.None;
            if (c.EvolveOnTap)
            {
                g.EvolutionPending = true;
                return EvolutionChange.Ready;
            }
            Advance(pet, c);
            return EvolutionChange.Evolved;
        }

        // gene đích của 5 dạng (Gen 1): màu lông + tỉ lệ thân
        private struct FormGenes
        {
            public int Hue, Sat, Val, Belly, Paws, Head, Chubby, Legs;
        }

        private static FormGenes Target(AdultForm f)
        {
            switch (f)
            {
                case AdultForm.Fire: return new FormGenes { Hue = 3, Sat = 6, Val = 6, Belly = 2, Paws = 3, Head = 7, Chubby = 7, Legs = 8 };
                case AdultForm.Water: return new FormGenes { Hue = 36, Sat = 5, Val = 6, Belly = 3, Paws = 1, Head = 8, Chubby = 10, Legs = 5 };
                case AdultForm.Light: return new FormGenes { Hue = 9, Sat = 4, Val = 7, Belly = 3, Paws = 0, Head = 7, Chubby = 6, Legs = 10 };
                case AdultForm.Steel: return new FormGenes { Hue = 38, Sat = 1, Val = 4, Belly = 1, Paws = 2, Head = 9, Chubby = 12, Legs = 6 };
                default: return new FormGenes { Hue = 48, Sat = 4, Val = 2, Belly = 1, Paws = 3, Head = 5, Chubby = 5, Legs = 11 };
            }
        }

        /// <summary>1 bước trượt DNA về dạng `form` (màu lông + 1 gene tỉ lệ luân phiên theo ngày). Trả true nếu có đổi.</summary>
        public static bool DriftDna(PetDna dna, AdultForm form, int day, EvolutionConfig c)
        {
            if (dna == null || form == AdultForm.None) return false;
            FormGenes t = Target(form);
            bool changed = false;
            int hue = StepHue(dna.FurHue, t.Hue, c.DriftHueStep);
            changed |= hue != dna.FurHue;
            dna.FurHue = hue;
            changed |= StepToward(ref dna.FurSat, t.Sat);
            changed |= StepToward(ref dna.FurVal, t.Val);
            changed |= StepToward(ref dna.BellyTone, t.Belly);
            changed |= StepToward(ref dna.PawsDark, t.Paws);
            switch (((day % 3) + 3) % 3)
            {
                case 0: changed |= StepToward(ref dna.HeadSize, t.Head); break;
                case 1: changed |= StepToward(ref dna.Chubby, t.Chubby); break;
                default: changed |= StepToward(ref dna.LegLength, t.Legs); break;
            }
            return changed;
        }

        private static bool StepToward(ref int gene, int target)
        {
            if (gene == target) return false;
            gene += gene < target ? 1 : -1;
            return true;
        }

        /// <summary>Đi tối đa `step` nấc trên vòng màu 64 nấc theo hướng gần hơn.</summary>
        private static int StepHue(int hue, int target, int step)
        {
            int diff = ((target - hue) % 64 + 64) % 64;   // 0..63
            if (diff == 0) return hue;
            int move = diff <= 32 ? Math.Min(step, diff) : -Math.Min(step, 64 - diff);
            return ((hue + move) % 64 + 64) % 64;
        }

        private static float Clamp01(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
    }

    /// <summary>Chỉ số chiến đấu (G8).</summary>
    public struct PetStats
    {
        public float Hp, Atk, Def, Spd;

        /// <summary>Tỉ lệ chí mạng (%).</summary>
        public float Crit;

        public float Power;

        public override string ToString() =>
            "HP " + Hp.ToString("0") + " · ATK " + Atk.ToString("0") + " · DEF " + Def.ToString("0") + " · SPD " + Spd.ToString("0") +
            " · Crit " + Crit.ToString("0") + "% · Lực chiến " + Power.ToString("0");
    }

    /// <summary>Tính chỉ số + lực chiến (C# thuần) — G8.</summary>
    public static class StatsRules
    {
        /// <param name="tonic">Số quả bổ bé đã ăn (PetGrowth.Tonic): mỗi quả +TonicStep Máu và Công, có trần.</param>
        /// <param name="trained">Điểm tập của bé (TrainingVector.Trained): cộng tối đa TrainingMax vào Máu, Công, Thủ, Tốc độ.</param>
        public static PetStats Compute(EvolutionStage stage, AdultForm form, float healthFactor, StatsConfig c, int tonic = 0, float trained = 0f)
        {
            int si = Math.Max(0, Math.Min(c.StageMultiplier.Length - 1, (int)stage));
            float k = c.StageMultiplier[si];
            var s = new PetStats { Hp = c.BaseHp * k, Atk = c.BaseAtk * k, Def = c.BaseDef * k, Spd = c.BaseSpd * k, Crit = c.BaseCrit };
            if (stage >= EvolutionStage.Adult)
            {
                switch (form)
                {
                    case AdultForm.Fire: s.Atk *= 1f + c.FormBonus; break;
                    case AdultForm.Water: s.Spd *= 1f + c.FormBonus; break;
                    case AdultForm.Light: s.Hp *= 1f + c.FormBonus; break;
                    case AdultForm.Steel: s.Def *= 1f + c.FormBonus; break;
                    case AdultForm.Shadow: s.Crit += c.ShadowCritBonus; break;
                }
            }
            float boost = TonicBoost(tonic, c);
            s.Hp *= boost;
            s.Atk *= boost;
            // bệnh: -30 / -40 / -60% (HealthService.StatFactor)
            float all = healthFactor * TrainingBoost(trained, c);
            s.Hp *= all;
            s.Atk *= all;
            s.Def *= all;
            s.Spd *= all;
            s.Power = Power(s, c);
            return s;
        }

        public static float TonicBoost(int tonic, StatsConfig c) => 1f + c.TonicStep * Math.Max(0, Math.Min(c.TonicMax, tonic));

        /// <summary>Hệ số do điểm tập: 1 … 1 + TrainingMax, tăng nhanh lúc đầu rồi chậm dần, đầy ở TrainingFull điểm.</summary>
        public static float TrainingBoost(float trained, StatsConfig c)
        {
            if (!(trained > 0f)) return 1f;   // cả NaN từ file lưu hỏng
            return 1f + c.TrainingMax * (float)Math.Sqrt(Math.Min(1f, trained / c.TrainingFull));
        }

        /// <summary>Bé khỏe được nuôi vừa phải ở giai đoạn đó (chưa ăn bí ngô): mốc để cân Leo tháp.</summary>
        public static PetStats Normal(EvolutionStage stage, AdultForm form, StatsConfig c) =>
            Compute(stage, form, 1f, c, 0, c.TrainingNormal[Math.Max(0, Math.Min(c.TrainingNormal.Length - 1, (int)stage))]);

        /// <summary>Chỉ số cao nhất 1 bé có thể có ở giai đoạn đó (mọi dạng hệ, đủ bí ngô, tập đầy): máy chủ dùng để chặn vé gian lận.</summary>
        public static PetStats Ceiling(EvolutionStage stage, StatsConfig c)
        {
            PetStats s = Compute(stage, AdultForm.None, 1f, c, c.TonicMax, c.TrainingFull);
            float form = 1f + c.FormBonus;
            s.Hp *= form;
            s.Atk *= form;
            s.Def *= form;
            s.Spd *= form;
            s.Crit += c.ShadowCritBonus;
            s.Power = Power(s, c);
            return s;
        }

        /// <summary>Lực chiến = 0.25·HP + 2·ATK + 1.5·DEF + 1.5·SPD + 10·Crit%.</summary>
        public static float Power(PetStats s, StatsConfig c) =>
            c.PowerHp * s.Hp + c.PowerAtk * s.Atk + c.PowerDef * s.Def + c.PowerSpd * s.Spd + c.PowerCrit * s.Crit;
    }
}
