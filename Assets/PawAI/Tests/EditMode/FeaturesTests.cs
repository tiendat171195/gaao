using NUnit.Framework;
using PawAI.Core;

namespace PawAI.Tests
{
    /// <summary>Công tắc tính năng của bản phát hành (Phase 1, Dat 11/12/2026): tính năng gác lại mặc định tắt; đi dạo, PvP 1vs1, leo tháp bật.</summary>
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
            Assert.IsTrue(Features.Pvp, "PvP / đấu 1vs1 (Dat 16/12: bật trong giao diện game, cổng đấu trường hiện trong vườn)");
            Assert.IsTrue(Features.Tower, "leo tháp (G53, Dat 16/12: bật cùng đấu trường)");
            Assert.IsFalse(Features.Tricks, "dạy trò");
            Assert.IsFalse(Features.Kitchen, "bếp");
            Assert.IsTrue(Features.Shop, "quầy hàng (Dat 18/12: làm lại, thức ăn mua bằng Coin)");
            Assert.IsFalse(Features.DurableGoods, "phụ kiện, trang trí, đồ chơi vườn (Dat 18/12: làm lại quầy, không giữ các phần trước đó)");
            Assert.IsFalse(Features.ShopAds, "nút xem quảng cáo ở quầy");
            Assert.IsFalse(Features.SeedShop, "mua hạt ở vườn rau (Dat 11/12: ẩn luôn)");
            Assert.IsFalse(Features.Book, "sổ tay đầy đủ (giữ Tình thân + Nhật ký)");
            Assert.IsTrue(Features.BattlePass, "battle pass (Dat 26/12)");
            Assert.IsFalse(Features.Memorial, "khu tưởng niệm / bia mộ (Dat 13/12: tạm ẩn)");
            Assert.IsTrue(Features.TrainingGround, "sân tập + đấu trường (Dat 16/12: bật lại, gộp ở sân sau)");
            Assert.IsTrue(Features.FlowerArch, "vòm hồng (Dat 23/12: bật lại, dời ra lối dạo ven hồ)");
            Assert.IsTrue(Features.Friends, "bạn bè (G103)");
            Assert.IsTrue(Features.Park, "công viên (G105)");
            Assert.IsTrue(Features.IsPhase1);
            Assert.AreEqual(0, Features.DeferredOn);
        }

        [Test]
        public void PvpAndTower_NotCountedAsDeferred()
        {
            Features.Reset();
            Features.Pvp = false;
            Features.Tower = false;
            Features.TrainingGround = false;
            Features.Shop = false;
            Assert.IsTrue(Features.IsPhase1, "tắt PvP / tháp / sân tập / quầy không đổi nhóm gác lại");
            Assert.AreEqual(0, Features.DeferredOn);
        }

        [Test]
        public void EnableAll_TurnsDeferredBackOn()
        {
            Features.EnableAll();
            Assert.IsFalse(Features.IsPhase1);
            Assert.AreEqual(7, Features.DeferredOn, "đi dạo, PvP, leo tháp, sân tập, quầy hàng, battle pass không còn tính là gác lại");
            Features.Kitchen = false;
            Assert.AreEqual(6, Features.DeferredOn);
            Assert.IsFalse(Features.IsPhase1, "còn 6 tính năng bật");
        }
    }
}
