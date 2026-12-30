using System;
using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Tiến hóa + chỉ số + lực chiến (GDD G7, G8).</summary>
    public class EvolutionTests
    {
        private static readonly DateTime T0 = new DateTime(2026, 11, 26, 8, 0, 0, DateTimeKind.Utc);
        private ManualTimeProvider _time;
        private InMemorySaveService _save;
        private EventBus _bus;
        private GameConfig _cfg;
        private PetService _pets;
        private HealthService _health;
        private EvolutionService _evo;

        [SetUp]
        public void SetUp()
        {
            _time = new ManualTimeProvider(T0);
            _save = new InMemorySaveService(new NewtonsoftSerializer());
            _bus = new EventBus();
            _cfg = GameConfig.CreateDefault();
            _cfg.Needs.NewbieHours = 0f;   // tốc độ hao chuẩn (lưới đỡ người mới thử riêng)
            _pets = new PetService(_time, new SeededRandom(21), _save, _bus, _cfg);
            _pets.LoadOrCreate("Kem");
            _pets.Current.Dna.Species = (int)Species.Cat;   // Phase 19: biến thể thường (không hệ cố định) — test luật "lớn theo hướng tập"
            _pets.Current.Dna.Variant = 0;
            _health = new HealthService(_pets, _time, _cfg);
            _evo = new EvolutionService(_pets, _health, _time, _bus, _cfg);
        }

        private void FullCare()
        {
            foreach (NeedType t in new[] { NeedType.Satiety, NeedType.Hygiene, NeedType.Energy, NeedType.Mood })
                _pets.Care(t, 100f);
        }

        /// <summary>Sống `days` ngày, được chăm đủ mỗi `everyHours` giờ. `tap`: bé vào kén thì chạm ngay cho lớn (lễ tiến hóa).</summary>
        private void LiveCaredFor(double days, double everyHours = 6, bool tap = true)
        {
            double left = days * 24;
            while (left > 1e-9)
            {
                double step = Math.Min(everyHours, left);
                left -= step;
                FullCare();
                _time.Advance(TimeSpan.FromHours(step));
                _pets.Tick();
                while (tap && _evo.Evolve()) { }
            }
        }

        private static HiddenGenes Hidden(Personality p = Personality.Shy, uint seed = 1) => new HiddenGenes { Seed = seed, Personality = p };

        private static TrainingVector V(float str, float spd, float care, float shadow) =>
            new TrainingVector { Strength = str, Speed = spd, Care = care, Shadow = shadow };

        [Test]
        public void Stages_FollowGrowthHours_Child1Teen3Adult7()
        {
            var evolved = new List<EvolutionStage>();
            _bus.Subscribe<PetEvolved>(e => evolved.Add(e.To));
            Assert.AreEqual(EvolutionStage.Baby, _evo.Stage);
            LiveCaredFor(0.9);
            Assert.AreEqual(EvolutionStage.Baby, _evo.Stage);
            Assert.AreEqual(0.9 * 24, _evo.GrowthHours, 0.01, "khỏe suốt, không thưởng: giờ lớn = giờ thật");
            LiveCaredFor(0.25);
            Assert.AreEqual(EvolutionStage.Child, _evo.Stage);
            LiveCaredFor(2);
            Assert.AreEqual(EvolutionStage.Teen, _evo.Stage);
            Assert.AreEqual(AdultForm.None, _evo.Form, "chưa tới Adult thì chưa chốt dạng");
            LiveCaredFor(4);
            Assert.AreEqual(EvolutionStage.Adult, _evo.Stage);
            Assert.AreNotEqual(AdultForm.None, _evo.Form);
            CollectionAssert.AreEqual(new[] { EvolutionStage.Child, EvolutionStage.Teen, EvolutionStage.Adult }, evolved);
        }

        [Test]
        public void EnoughGrowth_WaitsInCocoon_UntilTapped()
        {
            var ready = new List<EvolutionStage>();
            int evolved = 0;
            _bus.Subscribe<PetEvolutionReady>(e => ready.Add(e.Next));
            _bus.Subscribe<PetEvolved>(e => evolved++);
            LiveCaredFor(1.2, tap: false);
            Assert.AreEqual(EvolutionStage.Baby, _evo.Stage, "đủ giờ nhưng chưa chạm: bé chờ trong kén");
            Assert.IsTrue(_evo.IsEvolutionPending);
            CollectionAssert.AreEqual(new[] { EvolutionStage.Child }, ready, "báo đúng 1 lần");
            LiveCaredFor(3, tap: false);
            Assert.AreEqual(EvolutionStage.Baby, _evo.Stage, "vắng lâu vẫn chờ, không tự lớn");
            Assert.AreEqual(1, ready.Count);
            Assert.AreEqual(0, evolved);
            Assert.IsTrue(_evo.Evolve());
            Assert.AreEqual(EvolutionStage.Child, _evo.Stage);
            Assert.IsTrue(_evo.IsEvolutionPending, "giờ lớn đã đủ cho Teen: kén lại hiện ngay");
            Assert.IsTrue(_evo.Evolve());
            Assert.AreEqual(EvolutionStage.Teen, _evo.Stage);
            Assert.IsFalse(_evo.IsEvolutionPending);
            Assert.IsFalse(_evo.Evolve(), "không chờ thì chạm không làm gì");
            Assert.AreEqual(2, evolved);
        }

        [Test]
        public void GrowthHours_FollowHealth_TiredHalf_SickNone()
        {
            PetGrowth g = _pets.Current.Growth;
            EvolutionConfig c = _cfg.Evolution;
            Assert.AreEqual(1.0, EvolutionRules.GrowthFactor(HealthStage.Healthy, c));
            Assert.AreEqual(0.5, EvolutionRules.GrowthFactor(HealthStage.Tired, c));
            Assert.AreEqual(0.0, EvolutionRules.GrowthFactor(HealthStage.Sick, c));
            Assert.AreEqual(0.0, EvolutionRules.GrowthFactor(HealthStage.Critical, c));
            PetData pet = _pets.Current;
            pet.Health.Stage = HealthStage.Tired;
            double before = g.GrowthHours;
            EvolutionRules.Step(pet, 2, T0.AddHours(2), _cfg);
            Assert.AreEqual(before + 1.0, g.GrowthHours, 0.01, "Mệt: 2 giờ thật = 1 giờ lớn");
            pet.Health.Stage = HealthStage.Sick;
            before = g.GrowthHours;
            EvolutionRules.Step(pet, 3, T0.AddHours(5), _cfg);
            Assert.AreEqual(before, g.GrowthHours, 1e-6, "Ốm: không lớn");
        }

        [Test]
        public void Bonus_AddsMinutes_DailyCap8Hours_NewDayResets()
        {
            var gained = new List<GrowthGained>();
            _bus.Subscribe<GrowthGained>(e => gained.Add(e));
            Assert.AreEqual(5.0, _evo.AddGrowth(GrowthSource.Feed), 1e-9);
            Assert.AreEqual(25.0, _evo.AddGrowth(GrowthSource.Walk), 1e-9);
            Assert.AreEqual(30.0 / 60.0, _evo.GrowthHours, 1e-6);
            Assert.AreEqual(5.0, gained[0].Minutes, 1e-9);
            double total = 0;
            for (int i = 0; i < 40; i++) total += _evo.AddGrowth(GrowthSource.Learn);   // 40 × 45 phút > trần
            Assert.AreEqual(8 * 60 - 30, total, 1e-6, "trần 8 giờ / ngày");
            Assert.AreEqual(0.0, _evo.BonusHoursLeftToday, 1e-9);
            Assert.IsTrue(gained[gained.Count - 1].CapReached, "báo đủ trần: hôm nay bé lớn đủ rồi");
            Assert.AreEqual(0.0, _evo.AddGrowth(GrowthSource.Feed));
            _time.Advance(TimeSpan.FromDays(1));
            FullCare();
            Assert.AreEqual(5.0, _evo.AddGrowth(GrowthSource.Feed), 1e-9, "sang ngày mới: trần mới");
        }

        [Test]
        public void Bonus_StrokeNeedsGap_AndStrokeToyHaveOwnCaps()
        {
            Assert.AreEqual(3.0, _evo.AddGrowth(GrowthSource.Stroke), 1e-9);
            Assert.AreEqual(0.0, _evo.AddGrowth(GrowthSource.Stroke), "xoa liền tay: chưa đủ 15 giây");
            double stroke = 3.0;
            for (int i = 0; i < 20; i++)
            {
                _time.Advance(TimeSpan.FromSeconds(16));
                stroke += _evo.AddGrowth(GrowthSource.Stroke);
            }
            Assert.AreEqual(_cfg.Evolution.GrowStrokeDailyCapMinutes, stroke, 1e-6, "vuốt ve tối đa 20 phút / ngày");
            double toy = 0;
            for (int i = 0; i < 20; i++) toy += _evo.AddGrowth(GrowthSource.Toy);
            Assert.AreEqual(_cfg.Evolution.GrowToyDailyCapMinutes, toy, 1e-6, "đồ chơi tối đa 20 phút / ngày");
            Assert.AreEqual(20.0, _evo.AddGrowth(GrowthSource.Wish), 1e-9, "việc khác vẫn được");
        }

        [Test]
        public void Bonus_NoneWhileSick()
        {
            _pets.SetNeglectForDebug(80);
            Assert.AreEqual(0.0, _evo.AddGrowth(GrowthSource.Walk));
            Assert.AreEqual(0.0, _evo.GrowthHours, 1e-6);
        }

        [Test]
        public void Bonus_CanTriggerCocoon_AndBestCaseIsAboutThreeQuartersOfBaseDays()
        {
            int ready = 0;
            _bus.Subscribe<PetEvolutionReady>(e => ready++);
            _pets.Current.Growth.GrowthHours = 23.9;
            _evo.AddGrowth(GrowthSource.Bath);
            Assert.AreEqual(1, ready, "giờ thưởng đủ mốc: vào kén ngay");
            // chạm trần mỗi ngày: 24 + 8 = 32 giờ lớn / ngày => Ultimate (360) sau ~11,25 ngày thay vì 15
            Assert.AreEqual(11.25, _cfg.Evolution.UltimateAtDays * 24 / (24 + _cfg.Evolution.BonusGrowthCapHours), 1e-9);
        }

        [Test]
        public void ProgressAndHoursToNext()
        {
            PetGrowth g = _pets.Current.Growth;
            g.GrowthHours = 12;
            Assert.AreEqual(12.0, _evo.HoursToNext, 1e-9);
            Assert.AreEqual(0.5f, _evo.ProgressToNext, 1e-5f);
            g.Stage = EvolutionStage.Child;
            g.GrowthHours = 48;
            Assert.AreEqual(24.0, _evo.HoursToNext, 1e-9, "Teen ở 72 giờ lớn");
            Assert.AreEqual(0.5f, _evo.ProgressToNext, 1e-5f);
            Assert.AreEqual(EvolutionStage.Teen, _evo.NextStage);
        }

        [Test]
        public void UltimateStars_Every96GrowthHours_Max5()
        {
            int stars = 0;
            _bus.Subscribe<PetUltimateStar>(e => stars = e.Stars);
            PetGrowth g = _pets.Current.Growth;
            g.Stage = EvolutionStage.Ultimate;
            g.Form = AdultForm.Fire;
            g.GrowthHours = 400;
            g.UltimateAtGrowthHours = 400;
            _evo.AddGrowthHoursForDebug(95);
            Assert.AreEqual(0, _evo.UltimateStars);
            _evo.AddGrowthHoursForDebug(2);
            Assert.AreEqual(1, _evo.UltimateStars);
            Assert.AreEqual(1, stars);
            _evo.AddGrowthHoursForDebug(96 * 10);
            Assert.AreEqual(5, _evo.UltimateStars, "tối đa 5 sao");
        }

        [Test]
        public void CareScore_IsAverageCareOfRecentHours()
        {
            for (int h = 0; h < 10; h++)
            {
                foreach (NeedType t in new[] { NeedType.Satiety, NeedType.Hygiene, NeedType.Energy, NeedType.Mood })
                    _pets.SetNeedForDebug(t, 50f);
                _time.Advance(TimeSpan.FromHours(1));
                _pets.Tick();
            }
            Assert.That(_evo.CareScore, Is.InRange(46f, 50f), "giữ nhu cầu quanh 50 => CareScore ~ 48");
            LiveCaredFor(2, 3);
            Assert.Greater(_evo.CareScore, 80f, "chăm kỹ 2 ngày => CareScore cao");
        }

        [Test]
        public void DecideForm_FollowsGddRules()
        {
            EvolutionConfig c = _cfg.Evolution;
            HiddenGenes h = Hidden();
            Assert.AreEqual(AdultForm.Fire, EvolutionRules.DecideForm(V(100, 10, 10, 10), h, 75, c), "Sức mạnh trội => Lửa");
            Assert.AreEqual(AdultForm.Water, EvolutionRules.DecideForm(V(10, 100, 10, 10), h, 75, c), "Tốc độ trội => Nước");
            Assert.AreEqual(AdultForm.Light, EvolutionRules.DecideForm(V(10, 10, 100, 10), h, 75, c), "Chăm sóc trội + CareScore >= 70 => Ánh Sáng");
            Assert.AreEqual(AdultForm.Fire, EvolutionRules.DecideForm(V(40, 10, 100, 10), h, 45, c), "Chăm sóc trội nhưng điểm chăm chỉ hơn 40 chút => Ánh Sáng tính ít, hướng thứ 2 thắng");
            Assert.AreEqual(AdultForm.Shadow, EvolutionRules.DecideForm(V(10, 10, 10, 100), h, 75, c), "Bóng tối trội => Bóng Tối");
            Assert.AreEqual(AdultForm.Fire, EvolutionRules.DecideForm(V(100, 10, 10, 10), h, 35, c), "Phase 26: bỏ bê không ép Bóng Tối khi Sức mạnh trội hẳn");
            Assert.AreEqual(AdultForm.Shadow, EvolutionRules.DecideForm(V(30, 10, 10, 25), h, 10, c), "bỏ bê nặng cộng thêm Bóng Tối => thắng sát nút");
            Assert.AreEqual(AdultForm.Steel, EvolutionRules.DecideForm(V(25, 26, 24, 25), h, 75, c), "tập cân bằng => Thép");
            Assert.AreEqual(AdultForm.Steel, EvolutionRules.DecideForm(V(40, 34, 36, 0), h, 80, c), "Phase 26: đều tay 3 hướng (chênh ~15%) vẫn Thép");
            Assert.AreEqual(AdultForm.Steel, EvolutionRules.DecideForm(V(0, 0, 0, 0), h, 75, c));
        }

        [Test]
        public void Personality_TipsCloseCalls()
        {
            EvolutionConfig c = _cfg.Evolution;
            c.SeedNoise = 0f;   // bỏ nhiễu seed để thấy rõ ảnh hưởng tính cách
            Assert.AreEqual(AdultForm.Fire, EvolutionRules.DecideForm(V(50, 50, 5, 5), Hidden(Personality.Fiery), 75, c));
            Assert.AreEqual(AdultForm.Water, EvolutionRules.DecideForm(V(50, 50, 5, 5), Hidden(Personality.Playful), 75, c));
        }

        [Test]
        public void SeedNoise_StaysWithin10Percent_AndIsStablePerPet()
        {
            EvolutionConfig c = _cfg.Evolution;
            for (uint seed = 1; seed < 200; seed++)
            {
                float[] a = EvolutionRules.AxisScores(V(100, 100, 100, 100), Hidden(Personality.Shy, seed), c);
                float[] b = EvolutionRules.AxisScores(V(100, 100, 100, 100), Hidden(Personality.Shy, seed), c);
                CollectionAssert.AreEqual(a, b, "cùng con thú => cùng nhiễu");
                Assert.That(a[0], Is.InRange(90f, 110f));
                Assert.That(a[1], Is.InRange(90f, 110f));
            }
        }

        [Test]
        public void Look_GrowsSmoothly_ThenLocksToForm()
        {
            PetData pet = _pets.Current;
            pet.Growth.Training = V(80, 5, 5, 0);   // nghiêng Lửa
            GrowthLook baby = _evo.Look;
            Assert.AreEqual(0f, baby.Total);
            pet.Growth.Stage = EvolutionStage.Child;
            pet.Growth.GrowthHours = 48;   // giữa Child (1..3 ngày lớn)
            GrowthLook child = _evo.Look;
            Assert.AreEqual(_cfg.Evolution.ChildGrowth * 0.5f, child.Total, 0.01f);
            Assert.AreEqual(child.Fire, child.Water, 1e-4f, "Child lớn đều, chưa nghiêng");
            pet.Growth.Stage = EvolutionStage.Teen;
            pet.Growth.GrowthHours = 6.95 * 24;
            GrowthLook teen = _evo.Look;
            Assert.Greater(teen.Fire, 0.6f, "cuối Teen gần như đã thành dạng đang nghiêng");
            Assert.Less(teen.Water, 0.02f);
            pet.Growth.Stage = EvolutionStage.Adult;
            pet.Growth.Form = AdultForm.Fire;
            Assert.AreEqual(1f, _evo.Look.Fire);
            Assert.AreEqual(1f, _evo.Look.Total);
        }

        [Test]
        public void Training_HasDailyCap_PerAxis()
        {
            float cap = _cfg.Evolution.DailyTrainingCap;
            Assert.AreEqual(20f, _evo.AddTraining(TrainingAxis.Strength, 20f));
            Assert.AreEqual(cap - 20f, _evo.AddTraining(TrainingAxis.Strength, 20f), 1e-4f);
            Assert.AreEqual(0f, _evo.AddTraining(TrainingAxis.Strength, 5f));
            Assert.AreEqual(5f, _evo.AddTraining(TrainingAxis.Speed, 5f), "hướng khác vẫn còn chỗ");
            _pets.AgeForDebug(1);   // sang ngày tuổi mới
            Assert.AreEqual(5f, _evo.AddTraining(TrainingAxis.Strength, 5f));
            Assert.AreEqual(cap + 5f, _evo.Training.Strength, 1e-3f);
        }

        [Test]
        public void Workout_CostsEnergy_RefusedWhenTiredOrSick()
        {
            float energy = _pets.Current.Needs.Energy;
            Assert.AreEqual(WorkoutResult.Ok, _evo.TryWorkout());
            Assert.AreEqual(_cfg.Evolution.WorkoutStrength, _evo.Training.Strength, 1e-4f);
            Assert.AreEqual(energy - _cfg.Evolution.WorkoutEnergyCost, _pets.Current.Needs.Energy, 0.01f);
            _pets.SetNeedForDebug(NeedType.Energy, 10f);
            Assert.AreEqual(WorkoutResult.TooTired, _evo.TryWorkout());
            _pets.SetNeedForDebug(NeedType.Energy, 90f);
            _pets.SetNeglectForDebug(80);
            Assert.AreEqual(WorkoutResult.Sick, _evo.TryWorkout(), "ốm: cấm tập (G3)");
        }

        [Test]
        public void Neglect_PushesTowardShadow()
        {
            _time.Advance(TimeSpan.FromHours(30));   // 80 -> dưới 60 sau 5 giờ => 25 giờ bị bỏ bê
            _pets.Tick();
            Assert.AreEqual(25f * _cfg.Evolution.ShadowPerNeglectHour, _evo.Training.Shadow, 0.3f);
        }

        [Test]
        public void Ultimate_NeedsCareSkillsAndHealth()
        {
            LiveCaredFor(15.2, 3);
            Assert.AreEqual(EvolutionStage.Adult, _evo.Stage, "chưa thuộc chiêu nào => chưa Ultimate");
            Assert.Greater(_evo.CareScore, _cfg.Evolution.UltimateMinCareScore);
            for (int i = 0; i < 4; i++) _evo.LearnSkill();
            Assert.IsTrue(_evo.CanUltimate);
            LiveCaredFor(0.25, 3);
            Assert.AreEqual(EvolutionStage.Ultimate, _evo.Stage);
            Assert.IsTrue(_evo.Look.Ultimate);
        }

        [Test]
        public void Ultimate_BlockedByRecentSickness()
        {
            LiveCaredFor(14, 3);
            for (int i = 0; i < 4; i++) _evo.LearnSkill();
            _pets.Current.Growth.LastIllUtc = _time.UtcNow;   // vừa khỏi bệnh
            LiveCaredFor(1.5, 3);
            Assert.AreEqual(EvolutionStage.Adult, _evo.Stage, "chưa đủ 7 ngày không bệnh");
        }

        [Test]
        public void DnaDrifts_DailyTowardLeaningForm_FromTeen()
        {
            _cfg.Evolution.DnaDriftOn = true;   // Phase 22 mặc định tắt; vẫn giữ logic khi bật
            PetData pet = _pets.Current;
            pet.Dna.FurHue = 40;
            pet.Growth.Training = V(200, 0, 0, 0);   // nghiêng Lửa (màu đích 3)
            int drifted = 0;
            _bus.Subscribe<PetDnaChanged>(e => drifted++);
            LiveCaredFor(2.5);
            Assert.AreEqual(40, pet.Dna.FurHue, "Baby / Child chưa trượt DNA");
            LiveCaredFor(4);
            Assert.Greater(drifted, 0);
            int hue = pet.Dna.FurHue;
            Assert.IsTrue(hue > 40 && hue <= 52, "đi theo hướng gần hơn trên vòng màu (40 -> 64/0 -> 3): " + hue);
            Assert.DoesNotThrow(() => DnaCodec.Encode(pet.Dna), "DNA sau khi trượt vẫn hợp lệ");
        }

        [Test]
        public void DnaStaysFixed_ByDefault()
        {
            PetData pet = _pets.Current;
            pet.Dna.FurHue = 40;
            pet.Growth.Training = V(200, 0, 0, 0);
            LiveCaredFor(12);
            Assert.AreEqual(40, pet.Dna.FurHue, "Phase 22: màu lông DNA không đổi theo hệ");
        }

        [Test]
        public void Stats_FollowG8()
        {
            StatsConfig c = _cfg.Stats;
            PetStats baby = StatsRules.Compute(EvolutionStage.Baby, AdultForm.None, 1f, c);
            Assert.AreEqual(100f, baby.Hp);
            Assert.AreEqual(10f, baby.Atk);
            Assert.AreEqual(5f, baby.Crit);
            Assert.AreEqual(0.25f * 100 + 2 * 10 + 1.5f * 10 + 1.5f * 10 + 10 * 5, baby.Power, 1e-3f);
            PetStats fire = StatsRules.Compute(EvolutionStage.Adult, AdultForm.Fire, 1f, c);
            Assert.AreEqual(10f * 3.2f * 1.25f, fire.Atk, 1e-3f, "Lửa +25% ATK");
            Assert.AreEqual(10f * 3.2f, fire.Def, 1e-3f);
            Assert.AreEqual(15f, StatsRules.Compute(EvolutionStage.Adult, AdultForm.Shadow, 1f, c).Crit, "Bóng Tối +10 Crit");
            Assert.AreEqual(100f * 4.2f * 1.25f, StatsRules.Compute(EvolutionStage.Ultimate, AdultForm.Light, 1f, c).Hp, 1e-2f);
            PetStats sick = StatsRules.Compute(EvolutionStage.Adult, AdultForm.Steel, 0.6f, c);
            Assert.AreEqual(10f * 3.2f * 1.25f * 0.6f, sick.Def, 1e-3f, "ốm -40%");
            Assert.AreEqual(5f, sick.Crit, "bệnh không giảm chí mạng");
        }

        // 30/12/2026 (Dat): điểm tập cộng vào mọi lực chiến, có trần khoảng 20%, không phải càng tập càng mạnh.
        [Test]
        public void Training_RaisesStats_WithDiminishingReturns_AndACap()
        {
            StatsConfig c = _cfg.Stats;
            PetStats At(float trained) => StatsRules.Compute(EvolutionStage.Adult, AdultForm.Fire, 1f, c, 0, trained);
            PetStats none = At(0f), full = At(c.TrainingFull);
            Assert.AreEqual(none.Hp * 1.2f, full.Hp, 1e-2f);
            Assert.AreEqual(none.Atk * 1.2f, full.Atk, 1e-3f);
            Assert.AreEqual(none.Def * 1.2f, full.Def, 1e-3f);
            Assert.AreEqual(none.Spd * 1.2f, full.Spd, 1e-3f);
            Assert.AreEqual(none.Crit, full.Crit, "không cộng chí mạng");
            Assert.AreEqual(full.Power, At(c.TrainingFull * 50f).Power, 1e-3f, "đầy rồi thì tập thêm không mạnh hơn");
            for (int st = 0; st < 5; st++)
                foreach (AdultForm f in EvolutionRules.Forms)
                    Assert.LessOrEqual(StatsRules.Compute((EvolutionStage)st, f, 1f, c, 0, 1e6f).Power / StatsRules.Compute((EvolutionStage)st, f, 1f, c).Power, 1.2f, "lực chiến không cộng quá 20%");
            float last = float.MaxValue;
            for (int p = 100; p <= 600; p += 100)
            {
                float gain = At(p).Power - At(p - 100).Power;
                Assert.Greater(gain, 0f);
                Assert.Less(gain, last, "càng về sau càng chậm");
                last = gain;
            }
            Assert.AreEqual(none.Power, At(-5f).Power);
            Assert.AreEqual(none.Power, At(float.NaN).Power, "file lưu hỏng thì coi như chưa tập");
        }

        [Test]
        public void Training_CountsPlayAndCare_NotNeglect()
        {
            PetGrowth g = _pets.Current.Growth;
            g.Training.Clear();
            float before = _evo.Power;
            g.Training.Shadow = 500f;
            Assert.AreEqual(before, _evo.Power, 1e-3f, "bị bỏ bê không làm bé mạnh lên");
            Assert.AreEqual(0f, _evo.TrainedBonus, 1e-5f);
            Assert.Greater(_evo.AddTraining(TrainingAxis.Care, 10f), 0f);
            float cared = _evo.Power;
            Assert.Greater(cared, before, "chăm");
            Assert.Greater(_evo.AddTraining(TrainingAxis.Strength, 10f), 0f);
            Assert.Greater(_evo.Power, cared, "săn");
            Assert.Less(_evo.TrainedBonus, _cfg.Stats.TrainingMax);
        }

        /// <summary>Khớp nhịp lớn: trần điểm mỗi ngày không cho đầy trước Adult, mà nuôi đều thì đầy trước Ultimate.</summary>
        [Test]
        public void Training_CannotBeFull_BeforeAdult()
        {
            float bestPerDay = 3f * _cfg.Evolution.DailyTrainingCap;
            Assert.Less(bestPerDay * _cfg.Evolution.TeenAtDays, _cfg.Stats.TrainingFull * 0.5f);
            Assert.Greater(bestPerDay * _cfg.Evolution.UltimateAtDays, _cfg.Stats.TrainingFull);
            for (int i = 1; i < 5; i++) Assert.Greater(_cfg.Stats.TrainingNormal[i], _cfg.Stats.TrainingNormal[i - 1]);
            Assert.Less(_cfg.Stats.TrainingNormal[4], _cfg.Stats.TrainingFull);
        }

        [Test]
        public void ServiceStats_UseHealthFactor()
        {
            float power = _evo.Power;
            _pets.SetNeglectForDebug(30);   // Mệt: -30%
            Assert.Less(_evo.Power, power);
            Assert.AreEqual(70f, _evo.Stats.Hp, 1e-3f);
        }

        [Test]
        public void SaveLoad_KeepsGrowth_AndMemorialKeepsForm()
        {
            LiveCaredFor(14.5);
            AdultForm form = _evo.Form;
            _pets.Save();   // game lưu khi tạm dừng / thoát app
            var again = new PetService(_time, new SeededRandom(5), _save, _bus, _cfg);
            again.LoadOrCreate("Khác");
            Assert.AreEqual(EvolutionStage.Adult, again.Current.Growth.Stage);
            Assert.AreEqual(form, again.Current.Growth.Form);
            Assert.Greater(again.Current.Growth.CareHours.Count, 100);
            _pets.SetNeglectForDebug(500);
            Assert.AreEqual(EvolutionStage.Adult, _pets.Memorials[0].Stage);
            Assert.AreEqual(form, _pets.Memorials[0].Form);
        }
    }
}
