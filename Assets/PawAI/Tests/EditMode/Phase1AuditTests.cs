using System;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Tests
{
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
            Assert.IsTrue(need.Exists(s => s.Contains("sân tập")), "chưa học chiêu: phải nói học ở sân tập");
            Assert.IsTrue(need.Exists(s => s.Contains("khỏe")), "bé mới nở chưa đủ 7 ngày khỏe");
        }
    }
}
