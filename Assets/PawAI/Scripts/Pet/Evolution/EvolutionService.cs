using System;
using System.Collections.Generic;
using System.Globalization;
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

    /// <summary>Phase 23: đủ giờ lớn, bé vào kén sáng chờ bạn chạm để bắt đầu lễ lên giai đoạn `Next`.</summary>
    public readonly struct PetEvolutionReady
    {
        public readonly PetData Pet;
        public readonly EvolutionStage Next;

        public PetEvolutionReady(PetData pet, EvolutionStage next)
        {
            Pet = pet;
            Next = next;
        }
    }

    /// <summary>Phase 23: bé Ultimate vừa thêm 1 sao (★1..★5, chỉ là hình).</summary>
    public readonly struct PetUltimateStar
    {
        public readonly PetData Pet;
        public readonly int Stars;

        public PetUltimateStar(PetData pet, int stars)
        {
            Pet = pet;
            Stars = stars;
        }
    }

    /// <summary>Việc được thưởng giờ lớn (PACING_PROPOSAL mục 3).</summary>
    public enum GrowthSource
    {
        Feed = 0, Fruit = 1, Dish = 2, Bath = 3, Sleep = 4, Stroke = 5, Toy = 6, Wish = 7, Walk = 8, HuntStar = 9, TowerStar = 10,
        Training = 11, Learn = 12, Quest = 13, Tutorial = 14,
    }

    /// <summary>Vừa được cộng giờ thưởng: View hiện chữ nổi "+15 phút lớn"; CapReached = hôm nay đã đủ trần.</summary>
    public readonly struct GrowthGained
    {
        public readonly GrowthSource Source;
        public readonly double Minutes;
        public readonly bool CapReached;

        public GrowthGained(GrowthSource source, double minutes, bool capReached)
        {
            Source = source;
            Minutes = minutes;
            CapReached = capReached;
        }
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
        private readonly Func<DateTime, DateTime> _toLocal;
        private DateTime _lastStrokeGrowthUtc = DateTime.MinValue;

        /// <param name="toLocal">Đổi giờ UTC ra giờ trên máy để tính "ngày" của trần giờ thưởng (mặc định ToLocalTime).</param>
        public EvolutionService(PetService pets, HealthService health, ITimeProvider time, EventBus bus, GameConfig cfg,
                                Func<DateTime, DateTime> toLocal = null)
        {
            _toLocal = toLocal ?? (utc => utc.ToLocalTime());
            _pets = pets ?? throw new ArgumentNullException(nameof(pets));
            _health = health ?? throw new ArgumentNullException(nameof(health));
            _time = time ?? throw new ArgumentNullException(nameof(time));
            _bus = bus ?? throw new ArgumentNullException(nameof(bus));
            _cfg = cfg ?? throw new ArgumentNullException(nameof(cfg));
            _pets.AddStepper(this);
        }

        /// <summary>Ngày game cho giới hạn thưởng mỗi ngày (GameCalendar.Clock, đổi lúc 6 giờ sáng GMT+7). null = theo toLocal.</summary>
        public Func<DateTime, DateTime> DayClock { get; set; }

        private PetGrowth Growth => _pets.HasPet ? _pets.Current.Growth : null;

        public EvolutionStage Stage => Growth?.Stage ?? EvolutionStage.Baby;
        public AdultForm Form => Growth?.Form ?? AdultForm.None;
        public AdultForm LeaningForm => _pets.HasPet ? EvolutionRules.Leaning(_pets.Current, _cfg.Evolution) : AdultForm.None;

        /// <summary>Phase 26 (bảng DEV): thang đo hệ tách 3 phần (cách tập / tập tính / bé muốn) + tổng. null = chưa có bé.</summary>
        public ElementBreakdown ElementBreakdown => _pets.HasPet ? ElementScale.Breakdown(_pets.Current, _cfg.Evolution) : null;

        /// <summary>Phase 19: DNA của bé (loài + biến thể quyết định cách đánh trong trận). null = chưa có bé.</summary>
        public PetDna Dna => _pets.HasPet ? _pets.Current.Dna : null;
        public float CareScore => EvolutionRules.CareScore(Growth);
        public TrainingVector Training => Growth?.Training;
        public int LearnedSkills => Growth?.LearnedSkills ?? 0;
        public bool CanUltimate => _pets.HasPet && EvolutionRules.CanUltimate(_pets.Current, _time.UtcNow, _cfg.Evolution);

        // ------------------------------------------------------------------ giờ lớn (Phase 23)

        /// <summary>Tổng giờ lớn của bé.</summary>
        public double GrowthHours => Growth?.GrowthHours ?? 0.0;

        /// <summary>Bé đang chờ trong kén sáng (đủ giờ lớn): chạm để bắt đầu lễ tiến hóa (<see cref="Evolve"/>).</summary>
        public bool IsEvolutionPending => Growth?.EvolutionPending ?? false;

        /// <summary>Giai đoạn kế tiếp (null nếu đã Ultimate).</summary>
        public EvolutionStage? NextStage => _pets.HasPet ? EvolutionRules.NextStage(Stage) : null;

        /// <summary>Còn bao nhiêu giờ lớn nữa tới giai đoạn kế (0 = đủ giờ).</summary>
        public double HoursToNext => EvolutionRules.HoursToNext(Growth, _cfg.Evolution);

        /// <summary>Điều kiện Ultimate còn thiếu (ngoài số ngày); rỗng = đủ hoặc không phải Adult.</summary>
        public List<string> UltimateNeeds => _pets.HasPet && Stage == EvolutionStage.Adult
            ? EvolutionRules.UltimateNeeds(_pets.Current, _time.UtcNow, _cfg.Evolution) : new List<string>();

        /// <summary>Vòng lớn: phần đường từ giai đoạn này tới giai đoạn sau (0..1).</summary>
        public float ProgressToNext => EvolutionRules.ProgressToNext(Growth, _cfg.Evolution);

        /// <summary>Sao Ultimate (0..5, chỉ là hình).</summary>
        public int UltimateStars => Growth?.UltimateStars ?? 0;

        /// <summary>Giờ thưởng còn nhận được hôm nay.</summary>
        public double BonusHoursLeftToday
        {
            get
            {
                PetGrowth g = Growth;
                if (g == null) return 0.0;
                RollBonusDay(g);
                return Math.Max(0.0, _cfg.Evolution.BonusGrowthCapHours - g.BonusHoursToday);
            }
        }

        /// <summary>Còn bao nhiêu giờ nữa tắm mới lại được cộng giờ lớn (0 = lần tắm tới được cộng). Đếm từ lần tắm được cộng gần nhất,
        /// không phải lần tắm gần nhất: tắm thêm giữa chừng (bé đòi, bé bẩn) không làm mất phần thưởng ngày mai.</summary>
        public double BathGrowthHoursLeft => WaitLeft(Growth?.LastBathGrowthUtc, _cfg.Evolution.GrowBathGapHours);

        /// <summary>Còn bao nhiêu giờ nữa bé ngủ mới lại được cộng giờ lớn (0 = giấc tới được cộng). Đếm từ giấc được cộng gần nhất.</summary>
        public double SleepGrowthHoursLeft => WaitLeft(Growth?.LastSleepGrowthUtc, _cfg.Evolution.GrowSleepGapHours);

        private double WaitLeft(DateTime? last, double gapHours) =>
            last == null ? 0.0 : Math.Min(gapHours, Math.Max(0.0, gapHours - (_time.UtcNow - last.Value).TotalHours));

        /// <summary>Số phút thưởng mặc định của 1 việc (theo EvolutionConfig).</summary>
        public double MinutesFor(GrowthSource source)
        {
            EvolutionConfig c = _cfg.Evolution;
            switch (source)
            {
                case GrowthSource.Feed: return c.GrowFeedMinutes;
                case GrowthSource.Fruit: return c.GrowFruitExtraMinutes;
                case GrowthSource.Dish: return c.GrowDishExtraMinutes;
                case GrowthSource.Bath: return c.GrowBathMinutes;
                case GrowthSource.Sleep: return c.GrowSleepMinutes;
                case GrowthSource.Stroke: return c.GrowStrokeMinutes;
                case GrowthSource.Toy: return c.GrowToyMinutes;
                case GrowthSource.Wish: return c.GrowWishMinutes;
                case GrowthSource.Walk: return c.GrowWalkMinutes;
                case GrowthSource.Training: return c.GrowTrainingMinutes;
                case GrowthSource.Learn: return c.GrowLearnMinutes;
                case GrowthSource.Quest: return c.GrowQuestMinutes;
                case GrowthSource.Tutorial: return c.GrowTutorialMinutes;
                default: return 0.0;   // sao tháp / sao săn: AddStarGrowth
            }
        }

        // ------------------------------------------------------------------ giờ lớn theo sao (GDD G102)

        /// <summary>
        /// Thắng tầng tháp / màn săn `index` (từ 0) được `stars` sao: trả giờ lớn cho những sao CHƯA trả, mỗi sao 1 lần cho mỗi bé.
        /// `before` = số sao tốt nhất trước trận (file cũ: coi như đã trả rồi). Hôm nay không còn đủ chỗ trong trần 8 giờ thì sao đó để dành, hôm khác thắng lại sẽ nhận.
        /// Trả số phút thật sự cộng.
        /// </summary>
        public double AddStarGrowth(bool tower, int index, int stars, int before)
        {
            PetGrowth g = Growth;
            if (g == null || index < 0 || stars <= 0) return 0.0;
            List<int> paid = StarsPaid(g, tower);
            if (paid == null)
            {
                paid = new List<int>((tower ? _pets.Tower?.Stars : _pets.Adventure?.Stars) ?? new List<int>());
                while (paid.Count <= index) paid.Add(0);
                paid[index] = before;   // danh sách sao đã ghi cả trận vừa xong
                if (tower) g.TowerStarsPaid = paid;
                else g.HuntStarsPaid = paid;
            }
            while (paid.Count <= index) paid.Add(0);
            int from = paid[index], to = from;
            double room = BonusHoursLeftToday * 60.0, sum = 0.0;
            while (to < Math.Min(3, stars) && sum + StarMinutes(tower, to) <= room + 1e-6) sum += StarMinutes(tower, to++);
            if (to == from)
            {
                if (from < Math.Min(3, stars)) _bus.Publish(new GrowthGained(tower ? GrowthSource.TowerStar : GrowthSource.HuntStar, 0.0, true));
                return 0.0;
            }
            paid[index] = to;   // ghi trước: AddGrowth lưu file trong cùng lần đó
            double got = AddGrowth(tower ? GrowthSource.TowerStar : GrowthSource.HuntStar, sum);
            if (got <= 0.0) paid[index] = from;   // bé ốm: để dành
            return got;
        }

        /// <summary>Tầng / màn này còn bao nhiêu phút lớn chưa nhận (đủ 3 sao thì lấy hết).</summary>
        public double StarGrowthLeft(bool tower, int index)
        {
            PetGrowth g = Growth;
            if (g == null) return 0.0;
            List<int> paid = StarsPaid(g, tower) ?? (tower ? _pets.Tower?.Stars : _pets.Adventure?.Stars);
            double left = 0.0;
            for (int k = paid != null && index < paid.Count ? paid[index] : 0; k < 3; k++) left += StarMinutes(tower, k);
            return left;
        }

        private static List<int> StarsPaid(PetGrowth g, bool tower) => tower ? g.TowerStarsPaid : g.HuntStarsPaid;

        private double StarMinutes(bool tower, int star) => (tower ? _cfg.Evolution.GrowTowerStarMinutes : _cfg.Evolution.GrowHuntStarMinutes)[star];

        /// <summary>
        /// Cộng giờ thưởng cho 1 việc (số phút theo bảng EvolutionConfig). Bé ốm / không có bé: 0. Có trần mỗi ngày (8 giờ),
        /// vuốt ve / đồ chơi có trần riêng (20 phút / ngày), tập 60 phút / ngày, vuốt ve cách nhau ≥ 15 giây mới tính, tắm cách lần được cộng trước ≥ 20 giờ, ngủ ≥ 6 giờ.
        /// Đủ giờ thì bé vào kén chờ lớn.
        /// Trả số phút thật sự cộng.
        /// </summary>
        public double AddGrowth(GrowthSource source) => AddGrowth(source, MinutesFor(source));

        /// <summary>Như <see cref="AddGrowth(GrowthSource)"/> nhưng tự cho số phút (vd thử / sự kiện đặc biệt).</summary>
        public double AddGrowth(GrowthSource source, double minutes)
        {
            PetGrowth g = Growth;
            if (g == null || minutes <= 0) return 0.0;
            _pets.Tick();
            if (!_pets.HasPet) return 0.0;
            PetData pet = _pets.Current;
            if (HealthRules.IsIll(pet.Health.Stage)) return 0.0;   // bé ốm không được giờ thưởng
            EvolutionConfig c = _cfg.Evolution;
            RollBonusDay(g);
            DateTime now = _time.UtcNow;
            if (source == GrowthSource.Stroke)
            {
                if ((now - _lastStrokeGrowthUtc).TotalSeconds < c.GrowStrokeGapSeconds) return 0.0;
                minutes = Math.Min(minutes, Math.Max(0.0, c.GrowStrokeDailyCapMinutes - g.StrokeMinutesToday));
            }
            else if (source == GrowthSource.Toy)
                minutes = Math.Min(minutes, Math.Max(0.0, c.GrowToyDailyCapMinutes - g.ToyMinutesToday));
            else if (source == GrowthSource.Training)
                minutes = Math.Min(minutes, Math.Max(0.0, c.GrowTrainingDailyCapMinutes - g.TrainingMinutesToday));
            else if (source == GrowthSource.Bath)
            {
                if (g.LastBathGrowthUtc > now) g.LastBathGrowthUtc = now;   // giờ máy vừa bị chỉnh lùi: chờ nhiều nhất 1 khoảng, không kẹt mãi
                if (BathGrowthHoursLeft > 0.0) return 0.0;   // mới tắm: bé vẫn sạch, vẫn vui, chỉ không cộng giờ lớn (không hiện chữ)
            }
            else if (source == GrowthSource.Sleep)
            {
                if (g.LastSleepGrowthUtc > now) g.LastSleepGrowthUtc = now;
                if (SleepGrowthHoursLeft > 0.0) return 0.0;   // ngủ rồi gọi dậy liên tục: bé vẫn ngủ, vẫn hồi sức, chỉ không cộng giờ lớn
            }
            double room = Math.Max(0.0, c.BonusGrowthCapHours * 60.0 - g.BonusHoursToday * 60.0);
            double add = Math.Min(minutes, room);
            bool capped = room - add <= 1e-6;
            if (add <= 1e-6)
            {
                if (capped && room <= 1e-6) _bus.Publish(new GrowthGained(source, 0.0, true));   // "Hôm nay bé lớn đủ rồi, mai lớn tiếp!"
                return 0.0;
            }
            if (source == GrowthSource.Stroke)
            {
                _lastStrokeGrowthUtc = now;
                g.StrokeMinutesToday += add;
            }
            else if (source == GrowthSource.Toy) g.ToyMinutesToday += add;
            else if (source == GrowthSource.Training) g.TrainingMinutesToday += add;
            else if (source == GrowthSource.Bath) g.LastBathGrowthUtc = now;
            else if (source == GrowthSource.Sleep) g.LastSleepGrowthUtc = now;
            g.BonusHoursToday += add / 60.0;
            g.GrowthHours += add / 60.0;
            _bus.Publish(new GrowthGained(source, add, capped));
            Publish(pet, Stage, EvolutionRules.CheckGrowth(pet, now, c));
            _pets.Save();
            return add;
        }

        // ------------------------------------------------------------------ đá chọn hệ (GDD G89)

        /// <summary>Bé Teen đủ giờ lớn, sắp lên Adult nên sắp có hệ: hỏi người chơi trước khi làm lễ. Không trả lời thì bé cứ chờ, không mất gì.</summary>
        public bool AsksElement => Features.ElementStone && IsEvolutionPending && Stage == EvolutionStage.Teen;

        /// <summary>Số đá của 1 hệ trong túi.</summary>
        public int StonesOf(AdultForm form) => ElementStones.Count(_pets.Bag, form);

        /// <summary>Hệ đã chọn cho lần lên Adult sắp tới (chỉ nhớ trong lúc làm lễ, chưa trừ đá). None = để bé tự chọn.</summary>
        public AdultForm Chosen { get; private set; }

        /// <summary>Hệ bé sẽ thành ở lần lớn tới (màu của lễ tiến hóa): hệ đã chọn bằng đá, không thì hệ đang nghiêng.</summary>
        public AdultForm NextElement => Chosen != AdultForm.None ? Chosen : LeaningForm;

        /// <summary>Chọn hệ bằng viên đá của đúng hệ đó. Đá chỉ bị trừ đúng lúc bé lớn (<see cref="Evolve"/>). false = không phải lúc chọn hoặc hết đá.</summary>
        public bool ChooseElement(AdultForm form)
        {
            if (!AsksElement || Array.IndexOf(EvolutionRules.Forms, form) < 0 || StonesOf(form) <= 0) return false;
            Chosen = form;
            return true;
        }

        /// <summary>Thôi chọn: bé tự thành hệ theo cách nuôi (luật cũ).</summary>
        public void ClearChoice() => Chosen = AdultForm.None;

        /// <summary>
        /// Lễ tiến hóa xong (bạn chạm vào kén): bé lên giai đoạn kế. Không có bé / không đang chờ thì false.
        /// Đã chọn hệ bằng đá: trừ đá và chốt hệ trong CÙNG 1 lần lưu, nên tắt app lúc nào cũng không mất đá oan.
        /// </summary>
        public bool Evolve()
        {
            if (!_pets.HasPet || !IsEvolutionPending) return false;
            PetData pet = _pets.Current;
            EvolutionStage before = pet.Growth.Stage;
            AdultForm chosen = before == EvolutionStage.Teen ? Chosen : AdultForm.None;
            Chosen = AdultForm.None;
            if (chosen != AdultForm.None && StonesOf(chosen) <= 0) return false;   // đá vừa hết (không nên xảy ra): thôi lễ, hỏi lại
            if (!EvolutionRules.Advance(pet, _cfg.Evolution, chosen)) return false;
            if (chosen != AdultForm.None)
            {
                BagData b = _pets.Bag;
                b.Counts[(int)ElementStones.Of(chosen)]--;
                b.Used++;
                _pets.Book.Good(ElementStones.Of(chosen), GoodFlow.Use, 1);
            }
            _pets.Save();
            if (chosen != AdultForm.None) _bus.Publish(new BagChanged(ElementStones.Of(chosen), StonesOf(chosen), -1));
            _bus.Publish(new PetEvolved(pet, before, pet.Growth.Stage, pet.Growth.Form));
            Publish(pet, pet.Growth.Stage, EvolutionRules.CheckGrowth(pet, _time.UtcNow, _cfg.Evolution));   // tắt app lâu: có thể đủ giờ cho bậc sau
            return true;
        }

        /// <summary>CHỈ cho công cụ test: cộng thẳng giờ lớn (không tính trần), rồi xét lên giai đoạn.</summary>
        public void AddGrowthHoursForDebug(double hours)
        {
            PetGrowth g = Growth;
            if (g == null || hours <= 0) return;
            g.GrowthHours += hours;
            Publish(_pets.Current, g.Stage, EvolutionRules.CheckGrowth(_pets.Current, _time.UtcNow, _cfg.Evolution));
            _pets.Save();
        }

        private void RollBonusDay(PetGrowth g)
        {
            string today = (DayClock ?? _toLocal)(_time.UtcNow).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
            if (g.BonusDay == today) return;
            g.BonusDay = today;
            g.BonusHoursToday = 0.0;
            g.StrokeMinutesToday = 0.0;
            g.ToyMinutesToday = 0.0;
            g.TrainingMinutesToday = 0.0;
        }

        private void Publish(PetData pet, EvolutionStage before, EvolutionChange change)
        {
            switch (change)
            {
                case EvolutionChange.Evolved:
                    _bus.Publish(new PetEvolved(pet, before, pet.Growth.Stage, pet.Growth.Form));
                    break;
                case EvolutionChange.Ready:
                    EvolutionStage? next = EvolutionRules.NextStage(pet.Growth.Stage);
                    if (next != null) _bus.Publish(new PetEvolutionReady(pet, next.Value));
                    break;
                case EvolutionChange.UltimateStar:
                    _bus.Publish(new PetUltimateStar(pet, pet.Growth.UltimateStars));
                    break;
                case EvolutionChange.DnaDrifted:
                    _bus.Publish(new PetDnaChanged(pet));
                    break;
            }
        }

        /// <summary>Hình dáng hiện tại (trọng số blendshape tiến hóa).</summary>
        public GrowthLook Look => _pets.HasPet ? EvolutionRules.Look(_pets.Current, _time.UtcNow, _cfg.Evolution) : new GrowthLook();

        /// <summary>Chỉ số hiện tại (đã nhân hệ số bệnh).</summary>
        public PetStats Stats => StatsRules.Compute(Stage, Form, _pets.HasPet ? _health.StatFactor : 0f, _cfg.Stats, Growth?.Tonic ?? 0, Growth?.Training?.Trained ?? 0f);

        /// <summary>Điểm tập đang cộng bao nhiêu phần vào chỉ số (0 … StatsConfig.TrainingMax).</summary>
        public float TrainedBonus => StatsRules.TrainingBoost(Growth?.Training?.Trained ?? 0f, _cfg.Stats) - 1f;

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
        /// Bé chơi với hình nộm (cào móng, khoe chiêu) = tập sức mạnh: ốm thì không tập (G3), quá mệt thì từ chối, hết giới hạn ngày thì từ chối.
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
            bool learned = !was && IsLearned(skill);
            if (learned) AddGrowth(GrowthSource.Learn);   // thuộc chiêu mới: +45 phút lớn
            return learned;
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

        /// <summary>
        /// Phase 26: bé thức lúc đêm (bạn đang mở app, không tính bù lúc tắt app) cộng điểm tập tính Bóng tối, thức ban ngày cộng Ánh sáng.
        /// </summary>
        private void LiveDayNight(PetData pet, double hours, DateTime endUtc)
        {
            if (pet?.Growth == null || pet.IsSleeping || hours <= 0) return;
            if ((_time.UtcNow - endUtc).TotalMinutes > 2.0) return;   // đoạn tính bù khi tắt app
            EvolutionConfig c = _cfg.Evolution;
            int h = _toLocal(endUtc).Hour;
            if (h >= 21 || h < 5) ElementScale.AddLived(pet, AdultForm.Shadow, (float)(hours * c.NightShadowPerHour), endUtc, c);
            else if (h >= 7 && h < 17) ElementScale.AddLived(pet, AdultForm.Light, (float)(hours * c.DayLightPerHour), endUtc, c);
        }

        /// <summary>Phase 26: cộng điểm tập tính đã sống cho bé hiện tại (InstinctService gọi khi bé thật sự sống như vậy).</summary>
        public void AddLived(AdultForm element, float points)
        {
            if (_pets.HasPet) ElementScale.AddLived(_pets.Current, element, points, _time.UtcNow, _cfg.Evolution);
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
            LiveDayNight(pet, hours, endUtc);
            EvolutionStage before = pet.Growth.Stage;
            Publish(pet, before, EvolutionRules.Step(pet, hours, endUtc, _cfg));
        }
    }
}
