using NUnit.Framework;
using PawAI.Core;

namespace PawAI.Tests
{
    /// <summary>Công tắc tính năng của bản phát hành (Phase 1, Dat 11/12/2026): 5 tính năng gác lại mặc định tắt.</summary>
    public class FeaturesTests
    {
        [TearDown]
        public void ResetFeatures() => Features.Reset();

        [Test]
        public void Phase1_Defaults_AllDeferredOff()
        {
            Features.EnableAll();
            Features.Reset();
            Assert.IsTrue(Features.Walks, "đi dạo (Dat 15/12: làm lại thành tính năng chính, bật mặc định)");
            Assert.IsFalse(Features.Pvp, "PvP / đấu 1vs1: mặc định tắt, bật ở bảng DEV");
            Assert.IsFalse(Features.Tower, "leo tháp (G53): mặc định tắt");
            Assert.IsFalse(Features.Tricks, "dạy trò");
            Assert.IsFalse(Features.Kitchen, "bếp");
            Assert.IsFalse(Features.Shop, "quầy hàng + phụ kiện");
            Assert.IsFalse(Features.SeedShop, "mua hạt ở vườn rau (Dat 11/12: ẩn luôn)");
            Assert.IsFalse(Features.Book, "sổ tay đầy đủ (giữ Tình thân + Nhật ký)");
            Assert.IsFalse(Features.Quests, "nhiệm vụ ngày (Dat 12/12: tạm ẩn)");
            Assert.IsFalse(Features.Memorial, "khu tưởng niệm / bia mộ (Dat 13/12: tạm ẩn)");
            Assert.IsFalse(Features.TrainingGround, "sân tập hình nộm (Dat 13/12: ẩn, phase sau làm)");
            Assert.IsTrue(Features.IsPhase1);
            Assert.AreEqual(0, Features.DeferredOn);
        }

        [Test]
        public void EnableAll_TurnsDeferredBackOn()
        {
            Features.EnableAll();
            Assert.IsFalse(Features.IsPhase1);
            Assert.AreEqual(10, Features.DeferredOn, "đi dạo không còn tính là gác lại");
            Features.Kitchen = false;
            Assert.AreEqual(9, Features.DeferredOn);
            Assert.IsFalse(Features.IsPhase1, "còn 9 tính năng bật");
        }
    }
}
