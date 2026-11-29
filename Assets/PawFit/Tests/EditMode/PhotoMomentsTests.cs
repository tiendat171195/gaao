using NUnit.Framework;
using PawFit.Garden;
using PawFit.Pet;

namespace PawFit.Tests
{
    /// <summary>Những lúc chụp ảnh bé (Phase 15.4): mốc lớn vào hàng chờ, không trùng, bé mất thì thôi, chú thích dễ hiểu.</summary>
    public class PhotoMomentsTests
    {
        [Test]
        public void Milestones_Queued_Deduped_Capped()
        {
            var f = new GardenFixture();
            var photos = new PhotoMoments(f.Pets, f.Bus);
            Assert.IsNull(photos.Peek());
            photos.EnsureFirst(0);
            Assert.AreEqual("Ảnh đầu tiên", photos.Peek().Caption, "bé có từ trước bản này: chụp ảnh đầu tiên");
            photos.Done(photos.Peek());
            photos.EnsureFirst(3);
            Assert.IsNull(photos.Peek(), "đã có ảnh: thôi");
            PetData p = f.Pets.Current;
            f.Bus.Publish(new PetEvolved(p, EvolutionStage.Baby, EvolutionStage.Child, AdultForm.None));
            f.Bus.Publish(new PetEvolved(p, EvolutionStage.Baby, EvolutionStage.Child, AdultForm.None));
            Assert.AreEqual(1, photos.Count, "cùng 1 mốc: 1 ảnh");
            Assert.AreEqual("Lên Child", photos.Peek().Caption);
            f.Bus.Publish(new PetBirthday(30, 0));
            f.Bus.Publish(new BondLevelUp(2, 0));
            f.Bus.Publish(new BondLevelUp(3, 0));
            Assert.AreEqual(PhotoMoments.MaxQueue, photos.Count, "lâu không vào vườn: giữ những lúc gần nhất");
            Assert.AreEqual("Sinh nhật 30 ngày", photos.Peek().Caption);
            f.Bus.Publish(new PetDied(p, null, null));
            Assert.IsNull(photos.Peek(), "bé mất: thôi chụp");
        }

        [Test]
        public void Captions()
        {
            Assert.AreEqual("Ngày chào đời", PhotoMoments.Caption("no"));
            Assert.AreEqual("Lên Ultimate", PhotoMoments.Caption("len-4"));
            Assert.AreEqual("Chân dung", PhotoMoments.Caption("chan-dung"));
            StringAssert.StartsWith("Thân hơn: ", PhotoMoments.Caption("than-1"));
            Assert.AreEqual("Ảnh chụp", PhotoMoments.Caption("xyz"));
        }
    }
}
