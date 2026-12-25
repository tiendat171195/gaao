using System;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Luật lúc vắng trước Phase 1 (bé giữ nguyên ngủ / thức, hao + bỏ bê đủ tốc độ): test cũ về giờ / thông báo dùng.</summary>
    internal static class AwayRules
    {
        public static GameConfig Classic(GameConfig c)
        {
            c.Needs.AwaySleeps = false;
            c.Needs.AwayDecayFactor = 1f;
            c.Health.AwayNeglectFactor = 1f;
            return c;
        }
    }

    /// <summary>Soát gameplay Phase 1 (12/12/2026): các lỗi đã sửa không quay lại.</summary>
    public class Phase1AuditTests
    {
        [Test]
        public void ClosedApp_StillCountsGrowth_WhenEvolutionBuiltBeforeLoad()
        {
            var cfg = GameConfig.CreateDefault();
            var time = new ManualTimeProvider(new DateTime(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc));
            var save = new InMemorySaveService(new NewtonsoftSerializer());
            var pets = new PetService(time, new SeededRandom(3), save, new EventBus(), cfg);
            pets.LoadOrCreate("Kem");
            pets.Save();

            time.Advance(TimeSpan.FromHours(10));   // tắt hẳn app 10 giờ (nhu cầu còn khá, bé vẫn lớn)

            // đúng thứ tự trong GameBootstrap: sức khỏe + tiến hóa tạo trước khi nạp file lưu
            var bus = new EventBus();
            var again = new PetService(time, new SeededRandom(4), save, bus, cfg);
            var health = new HealthService(again, time, cfg);
            var evo = new EvolutionService(again, health, time, bus, cfg);
            again.LoadOrCreate("Kem");
            Assert.Greater(evo.GrowthHours, 5.0, "khoảng tắt app phải được cộng giờ lớn");
        }

        [Test]
        public void Away_PetMostlySleeps_ComesBackRested()
        {
            var cfg = GameConfig.CreateDefault();
            var time = new ManualTimeProvider(new DateTime(2026, 12, 1, 8, 0, 0, DateTimeKind.Utc));
            var save = new InMemorySaveService(new NewtonsoftSerializer());
            var pets = new PetService(time, new SeededRandom(3), save, new EventBus(), cfg);
            pets.LoadOrCreate("Kem");
            time.Advance(TimeSpan.FromDays(5));
            pets.TickAway();
            Assert.AreEqual(100f, pets.Current.Needs.Energy, 0.01f, "vắng về: bé ngủ đủ, năng lượng đầy");
            Assert.AreNotEqual(HealthStage.Sick, pets.Current.Health.Stage, "vắng 5 ngày chưa ốm");
            Assert.IsFalse(pets.Current.IsSleeping, "trạng thái thức / ngủ thật không đổi");

            time.Advance(TimeSpan.FromDays(3));   // tổng 8 ngày: ốm
            pets.TickAway();
            Assert.AreEqual(HealthStage.Sick, pets.Current.Health.Stage);
        }

        [Test]
        public void GrowthLook_CarriesRealStage()
        {
            var cfg = GameConfig.CreateDefault();
            GrowthLook look = EvolutionRules.LookOf(EvolutionStage.Child, AdultForm.None, cfg.Evolution);
            Assert.AreEqual((int)EvolutionStage.Child + 1, look.StageHint);
        }

        [Test]
        public void UltimateNeeds_ListsMissingConditions()
        {
            var f = new GardenFixture();
            var cfg = GameConfig.CreateDefault();
            var need = EvolutionRules.UltimateNeeds(f.Pets.Current, f.Time.UtcNow, cfg.Evolution);
            Assert.IsTrue(need.Exists(s => s.Contains("học đủ")), "chưa học chiêu: phải nói còn thiếu chiêu");
            Assert.IsTrue(need.Exists(s => s.Contains("khỏe")), "bé mới nở chưa đủ 7 ngày khỏe");
        }

        [Test]
        public void UltimateNeeds_NoSkillsWhenTrainingGroundHidden()
        {
            var f = new GardenFixture();
            var cfg = GameConfig.CreateDefault();
            cfg.Evolution.UltimateNeedsSkills = false;   // Phase 1 ẩn sân tập (GameBootstrap): không còn chỗ học chiêu
            Assert.IsTrue(EvolutionRules.KnowsEnough(f.Pets.Current, cfg.Evolution));
            var need = EvolutionRules.UltimateNeeds(f.Pets.Current, f.Time.UtcNow, cfg.Evolution);
            Assert.IsFalse(need.Exists(s => s.Contains("sân tập")), "không bảo người chơi ra sân tập đã ẩn");
        }
    }
}
