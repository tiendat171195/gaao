using System;
using PawAI.Core;

namespace PawAI.Pet
{
    /// <summary>Thú vừa lên giai đoạn mới (Child / Teen / Adult / Ultimate).</summary>
    public readonly struct PetEvolved
    {
        public readonly PetData Pet;
        public readonly EvolutionStage From;
        public readonly EvolutionStage To;
        public readonly AdultForm Form;

        public PetEvolved(PetData pet, EvolutionStage from, EvolutionStage to, AdultForm form)
        {
            Pet = pet;
            From = from;
            To = to;
            Form = form;
        }
    }

    /// <summary>DNA vừa trượt 1 bước về dạng đang nghiêng (màu lông / tỉ lệ đổi nhẹ) — View dựng lại hình.</summary>
    public readonly struct PetDnaChanged
    {
        public readonly PetData Pet;
        public PetDnaChanged(PetData pet) { Pet = pet; }
    }

    public enum WorkoutResult { Ok, NoPet, Sick, TooTired, DailyLimit }

    /// <summary>
    /// Cổng gameplay cho tiến hóa + chỉ số (C# thuần): cộng điểm tập (có giới hạn mỗi ngày), tập sức mạnh ở sân tập,
    /// thuộc chiêu (Phase 3.2), đọc giai đoạn / dạng / CareScore / hình dáng / chỉ số / lực chiến.
    /// Tự gắn vào PetService để chạy mỗi bước thời gian.
    /// </summary>
    public sealed class EvolutionService : IPetStepper
    {
        private readonly PetService _pets;
        private readonly HealthService _health;
        private readonly ITimeProvider _time;
        private readonly EventBus _bus;
        private readonly GameConfig _cfg;

        public EvolutionService(PetService pets, HealthService health, ITimeProvider time, EventBus bus, GameConfig cfg)
        {
            _pets = pets ?? throw new ArgumentNullException(nameof(pets));
            _health = health ?? throw new ArgumentNullException(nameof(health));
            _time = time ?? throw new ArgumentNullException(nameof(time));
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
            _cfg = cfg ?? throw new ArgumentNullException(nameof(cfg));
            _pets.AddStepper(this);
        }

        private PetGrowth Growth => _pets.HasPet ? _pets.Current.Growth : null;

        public EvolutionStage Stage => Growth?.Stage ?? EvolutionStage.Baby;
        public AdultForm Form => Growth?.Form ?? AdultForm.None;
        public AdultForm LeaningForm => _pets.HasPet ? EvolutionRules.Leaning(_pets.Current, _cfg.Evolution) : AdultForm.None;

        /// <summary>Phase 19: DNA của bé (loài + biến thể quyết định cách đánh trong trận). null = chưa có bé.</summary>
        public PetDna Dna => _pets.HasPet ? _pets.Current.Dna : null;
        public float CareScore => EvolutionRules.CareScore(Growth);
        public TrainingVector Training => Growth?.Training;
        public int LearnedSkills => Growth?.LearnedSkills ?? 0;
        public bool CanUltimate => _pets.HasPet && EvolutionRules.CanUltimate(_pets.Current, _time.UtcNow, _cfg.Evolution);

        /// <summary>Hình dáng hiện tại (trọng số blendshape tiến hóa).</summary>
        public GrowthLook Look => _pets.HasPet ? EvolutionRules.Look(_pets.Current, _time.UtcNow, _cfg.Evolution) : new GrowthLook();

        /// <summary>Chỉ số hiện tại (đã nhân hệ số bệnh).</summary>
        public PetStats Stats => StatsRules.Compute(Stage, Form, _pets.HasPet ? _health.StatFactor : 0f, _cfg.Stats);

        public float Power => Stats.Power;

        /// <summary>Cộng điểm tập chủ động (chăm, tập, chạy...). Mỗi hướng tối đa DailyTrainingCap / ngày tuổi. Trả số điểm thật sự cộng.</summary>
        public float AddTraining(TrainingAxis axis, float points)
        {
            PetGrowth g = Growth;
            if (g == null || points <= 0f) return 0f;
            int day = (int)Math.Floor(_pets.Current.AgeDays(_time.UtcNow));
            if (day != g.TrainingDay)
            {
                g.TrainingDay = day;
                g.TrainedToday.Clear();
            }
            float room = Math.Max(0f, _cfg.Evolution.DailyTrainingCap - g.TrainedToday.Get(axis));
            float add = Math.Min(points, room);
            if (add <= 0f) return 0f;
            g.TrainedToday.Add(axis, add);
            g.Training.Add(axis, add);
            return add;
        }

        /// <summary>
        /// Phase 22: ghi 1 việc nuôi (1 bữa ăn = 1, 1 lượt chơi = 1, 100 m đi dạo = 1, 1 buổi tập = 1) — ăn nhiều thì mập,
        /// tập nhiều thì săn chắc, nuôi càng nhiều thì càng lớn. Không giới hạn theo ngày (khác điểm tập).
        /// </summary>
        public void Live(LifeActivity activity, float units)
        {
            PetGrowth g = Growth;
            if (g == null) return;
            if (g.Life == null) g.Life = new Lifestyle();
            LifestyleRules.Add(g.Life, activity, units);
        }

        /// <summary>Dáng thân hiện tại do cách nuôi.</summary>
        public BodyLook Body => LifestyleRules.Body(Growth?.Life);

        /// <summary>Còn tập được hướng này hôm nay không.</summary>
        public bool HasRoomToday(TrainingAxis axis)
        {
            PetGrowth g = Growth;
            if (g == null) return false;
            int day = (int)Math.Floor(_pets.Current.AgeDays(_time.UtcNow));
            return day != g.TrainingDay || g.TrainedToday.Get(axis) < _cfg.Evolution.DailyTrainingCap - 1e-3f;
        }

        /// <summary>
        /// Tập sức mạnh ở sân tập (đấm hình nộm): ốm thì không tập (G3), quá mệt thì từ chối, hết giới hạn ngày thì từ chối.
        /// Tập tốn năng lượng + no bụng.
        /// </summary>
        public WorkoutResult TryWorkout()
        {
            if (!_pets.HasPet) return WorkoutResult.NoPet;
            _pets.Tick();
            if (!_pets.HasPet) return WorkoutResult.NoPet;
            if (!_health.CanTrain) return WorkoutResult.Sick;
            EvolutionConfig c = _cfg.Evolution;
            if (_pets.Current.Needs.Energy < c.WorkoutMinEnergy) return WorkoutResult.TooTired;
            if (!HasRoomToday(TrainingAxis.Strength)) return WorkoutResult.DailyLimit;
            AddTraining(TrainingAxis.Strength, c.WorkoutStrength);
            Live(LifeActivity.Train, 1f);
            _pets.Spend(NeedType.Energy, c.WorkoutEnergyCost);
            _pets.Spend(NeedType.Satiety, c.WorkoutSatietyCost);
            return WorkoutResult.Ok;
        }

        /// <summary>4 chiêu đầu (cắn, húc, chiêu hệ 1, Tuyệt chiêu): thuộc đủ 4 = 1 điều kiện lên Ultimate (như cũ).</summary>
        public const int SkillCount = 4;

        /// <summary>Mọi đòn học được ở sân tập (Phase 16): + bổ xuống, chiêu hệ 2 (Teen), chiêu hệ 3 (Adult). Số = MoveKind.</summary>
        public const int AllSkillCount = 7;

        /// <summary>Số lần đã ra đúng đòn `skill` ở sân tập (số = MoveKind: 0 cắn, 1 húc, 2 chiêu hệ 1, 3 Tuyệt chiêu, 4 bổ xuống, 5 / 6 chiêu hệ 2 / 3).</summary>
        public int SkillProgress(int skill)
        {
            PetGrowth g = Growth;
            return g?.SkillProgress != null && skill >= 0 && skill < g.SkillProgress.Length ? g.SkillProgress[skill] : 0;
        }

        public bool IsLearned(int skill) => SkillProgress(skill) >= _cfg.Evolution.PracticeToLearn;

        /// <summary>Cờ thuộc từng đòn (đưa vào BattleSimulation: đòn chưa thuộc yếu hơn).</summary>
        public bool[] LearnedMask()
        {
            var m = new bool[AllSkillCount];
            for (int i = 0; i < AllSkillCount; i++) m[i] = IsLearned(i);
            return m;
        }

        /// <summary>Mode Huấn luyện: vuốt đúng chiêu 1 lần. Trả true nếu lần này làm thú thuộc chiêu.</summary>
        public bool PracticeSkill(int skill)
        {
            PetGrowth g = Growth;
            if (g == null || skill < 0 || skill >= AllSkillCount) return false;
            Grow(g);
            bool was = IsLearned(skill);
            if (!was) g.SkillProgress[skill]++;
            RecountSkills(g);
            return !was && IsLearned(skill);
        }

        /// <summary>CHỈ cho công cụ test: thuộc ngay chiêu chưa thuộc đầu tiên.</summary>
        public void LearnSkill()
        {
            PetGrowth g = Growth;
            if (g == null) return;
            Grow(g);
            for (int i = 0; i < AllSkillCount; i++)
                if (!IsLearned(i))
                {
                    g.SkillProgress[i] = _cfg.Evolution.PracticeToLearn;
                    break;
                }
            RecountSkills(g);
        }

        /// <summary>Đòn vẽ hình (có độ thuần thục): chiêu hệ 1 / 2 / 3 + Tuyệt chiêu (số MoveKind 2, 5, 6, 3).</summary>
        public static bool IsDrawn(int skill) => skill == 2 || skill == 3 || skill == 5 || skill == 6;

        /// <summary>Độ thuần thục 0..1 của đòn vẽ hình `skill` (Phase 16.3).</summary>
        public float Mastery(int skill)
        {
            PetGrowth g = Growth;
            return g?.SkillMastery != null && skill >= 0 && skill < g.SkillMastery.Length ? MasteryRules.Clamp01(g.SkillMastery[skill]) : 0f;
        }

        /// <summary>Sao thuần thục 0..3 (đã thuộc mới có sao).</summary>
        public int MasteryStars(int skill) => IsDrawn(skill) ? MasteryRules.Stars(Mastery(skill), IsLearned(skill)) : 0;

        /// <summary>Bạn vừa vẽ ra đòn vẽ hình `skill` với hệ số vẽ `quality` (0,85..1,3): độ thuần thục nhích về phía đó. Đòn khác bỏ qua.</summary>
        public void TrainMastery(int skill, float quality)
        {
            PetGrowth g = Growth;
            if (g == null || !IsDrawn(skill)) return;
            Grow(g);
            g.SkillMastery[skill] = MasteryRules.Step(g.SkillMastery[skill], quality);
        }

        /// <summary>File lưu cũ chỉ có 4 ô (hoặc chưa có độ thuần thục): nới ra đủ AllSkillCount, giữ số cũ.</summary>
        private static void Grow(PetGrowth g)
        {
            if (g.SkillProgress == null || g.SkillProgress.Length < AllSkillCount)
            {
                var a = new int[AllSkillCount];
                if (g.SkillProgress != null) Array.Copy(g.SkillProgress, a, Math.Min(g.SkillProgress.Length, AllSkillCount));
                g.SkillProgress = a;
            }
            if (g.SkillMastery == null || g.SkillMastery.Length < AllSkillCount)
            {
                var m = new float[AllSkillCount];
                if (g.SkillMastery != null) Array.Copy(g.SkillMastery, m, Math.Min(g.SkillMastery.Length, AllSkillCount));
                g.SkillMastery = m;
            }
        }

        private void RecountSkills(PetGrowth g)
        {
            int n = 0;
            for (int i = 0; i < SkillCount; i++)
                if (g.SkillProgress[i] >= _cfg.Evolution.PracticeToLearn) n++;
            g.LearnedSkills = n;
        }

        void IPetStepper.Step(PetData pet, double hours, DateTime endUtc)
        {
            EvolutionStage before = pet.Growth.Stage;
            EvolutionChange change = EvolutionRules.Step(pet, hours, endUtc, _cfg);
            if (change == EvolutionChange.Evolved)
                _bus.Publish(new PetEvolved(pet, before, pet.Growth.Stage, pet.Growth.Form));
            else if (change == EvolutionChange.DnaDrifted)
                _bus.Publish(new PetDnaChanged(pet));
        }
    }
}
