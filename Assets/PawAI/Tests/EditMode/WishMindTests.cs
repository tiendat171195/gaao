using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Mốc 6: bé mong gì là do não (tính nết × thói quen của chủ × điều đã học × trời), không phải bảng cố định.</summary>
    public class WishMindTests
    {
        private static readonly DateTime T0 = new DateTime(2026, 12, 1, 0, 0, 0, DateTimeKind.Utc);

        private static BrainData NewBrain(Personality p = Personality.Calm) => BrainRules.NewBrain(new HiddenGenes { Seed = 5, Personality = p });

        [Test]
        public void Learn_OwnerAnswers_PetAsksMore_OwnerIgnores_PetAsksLess()
        {
            BrainData b = NewBrain();
            Assert.AreEqual(0.5f, WishMind.Answered(b, WishKind.Toy), 1e-4f, "chưa biết gì: nửa nọ nửa kia");
            for (int i = 0; i < 5; i++) WishMind.Learn(b, WishKind.Toy, true);
            for (int i = 0; i < 5; i++) WishMind.Learn(b, WishKind.Cuddle, false);
            Assert.Greater(WishMind.Answered(b, WishKind.Toy), 0.7f, "chủ hay chiều chơi");
            Assert.Less(WishMind.Answered(b, WishKind.Cuddle), 0.3f, "chủ hay để bé chờ hụt vuốt ve");
            DateTime noon = T0.AddHours(12);
            float toy = WishMind.Taste(b, WishKind.Toy, noon, false, false) / WishMind.FromTraits(b, WishKind.Toy);
            float cuddle = WishMind.Taste(b, WishKind.Cuddle, noon, false, false) / WishMind.FromTraits(b, WishKind.Cuddle);
            Assert.Greater(toy, 2f * cuddle, "điều chủ hay chiều thì bé đòi nhiều hơn hẳn");
        }

        [Test]
        public void Learn_OldLessonsFade_PetChangesWithOwner()
        {
            BrainData b = NewBrain();
            for (int i = 0; i < 6; i++) WishMind.Learn(b, WishKind.Toy, false);
            Assert.Less(WishMind.Answered(b, WishKind.Toy), 0.3f);
            for (int i = 0; i < 20; i++) WishMind.Learn(b, WishKind.Toy, true);
            Assert.Greater(WishMind.Answered(b, WishKind.Toy), 0.7f, "chủ đổi cách nuôi thì bé đổi theo, chuyện cũ phai");
        }

        [Test]
        public void Habit_OwnerPlaysAtEight_PetWantsToPlayAroundEight()
        {
            BrainData b = NewBrain();
            float half = SpeciesMind.For(Species.Cat).HabitHalfLifeHours;
            for (int d = 0; d < 4; d++)
            {
                DateTime local = T0.AddDays(d).AddHours(20);
                OwnerRules.Observe(b.Owner, OwnerAct.Play, local, local, half);
            }
            DateTime eight = T0.AddDays(4).AddHours(20), morning = T0.AddDays(4).AddHours(9);
            Assert.AreEqual(WishMind.HabitBoost, WishMind.FromHabit(b, WishKind.Toy, eight), 0.01f, "giờ chủ hay chơi: đòi gấp đôi");
            Assert.AreEqual(1f, WishMind.FromHabit(b, WishKind.Toy, morning), 0.01f, "giờ khác: như thường");
            Assert.AreEqual(1f, WishMind.FromHabit(b, WishKind.Walk, eight), 0.01f, "đi dạo không gắn thói quen chơi ở nhà");
            StringAssert.Contains("giờ này bạn hay chơi với bé", WishMind.Why(b, WishKind.Toy, eight, false, false));
            Assert.IsNull(WishMind.Why(NewBrain(), WishKind.Treasure, morning, false, false), "không có lý do rõ thì không bịa");
        }

        [Test]
        public void Weather_RainCozy_SunOut()
        {
            Assert.Greater(WishMind.FromWeather(WishKind.Cuddle, true, false), 1f);
            Assert.Greater(WishMind.FromWeather(WishKind.Nap, true, false), 1f);
            Assert.Less(WishMind.FromWeather(WishKind.Walk, true, false), 1f, "mưa thì ngại ra ngoài");
            Assert.Greater(WishMind.FromWeather(WishKind.Walk, false, true), 1f, "nắng đẹp thì muốn ra ngoài");
            Assert.AreEqual(1f, WishMind.FromWeather(WishKind.Fruit, true, false));
            StringAssert.Contains("trời đang mưa", WishMind.Why(NewBrain(), WishKind.Cuddle, T0, true, false));
        }

        [Test]
        public void Traits_PlayfulPetWantsToys_LazyPetWantsNaps()
        {
            BrainData playful = NewBrain(Personality.Playful);
            Assert.Greater(WishMind.FromTraits(playful, WishKind.Toy), WishMind.FromTraits(playful, WishKind.Nap));
            Assert.AreEqual(1f, WishMind.Taste(null, WishKind.Toy, T0, false, false), "không có não: như cũ");
        }

        [Test]
        public void Brain_SavedWithWishLessons_OldSavesFixed()
        {
            BrainData b = NewBrain();
            b.WishDone = null;
            b.WishMissed = new List<float> { 1f };
            BrainRules.Fix(b);
            Assert.AreEqual(WishMind.Kinds, b.WishDone.Count);
            Assert.AreEqual(WishMind.Kinds, b.WishMissed.Count);
            Assert.AreEqual(1f, b.WishMissed[0]);
        }

        [Test]
        public void MindRules_WishLine_NeedsWhatPetWants()
        {
            var pet = new MindPet { Name = "Kem", Stage = 1, Traits = Enumerable.Repeat(0.5f, BrainRules.TraitCount).ToList() };
            Assert.IsTrue(MindRules.Valid(new MindRequest { Kind = (int)MindKind.Wish, Pet = pet, Said = "được chơi bóng" }, out _));
            Assert.IsFalse(MindRules.Valid(new MindRequest { Kind = (int)MindKind.Wish, Pet = pet }, out _), "phải biết bé muốn gì");
            LlmCall call = MindPrompts.Wish(new MindRequest { Kind = (int)MindKind.Wish, Pet = pet, Said = "được chơi bóng", DayFacts = "trời đang nắng đẹp", Weather = "Nắng" });
            StringAssert.Contains("Bé đang rất muốn được chơi bóng. Vì trời đang nắng đẹp.", call.User);
            StringAssert.Contains("Kem", call.User);
        }
    }

    /// <summary>Mốc 6: WishService hỏi não, não học chủ chiều / để hụt, có LLM thì bé tự xin bằng lời của mình.</summary>
    public class WishBrainServiceTests
    {
        private GardenFixture _f;
        private BrainService _brain;
        private FakeMind _mind;
        private WishState _now;
        private readonly List<PetLine> _lines = new List<PetLine>();

        [SetUp]
        public void SetUp()
        {
            _f = new GardenFixture();
            _mind = new FakeMind();
            _brain = new BrainService(_f.Pets, _f.Time, _f.Bus, utc => utc) { WishNow = () => _now };
            _lines.Clear();
            _f.Bus.Subscribe<PetAnswered>(e => _lines.Add(e.Line));
        }

        private BrainData B => _f.Pets.Brain;

        private WishState NewWish(WishKind k)
        {
            _now = new WishState { Kind = k, StartUtc = _f.Time.UtcNow, ExpireUtc = _f.Time.UtcNow.AddMinutes(30) };
            _f.Bus.Publish(new WishChanged(_now, false));
            return _now;
        }

        [Test]
        public void MissedWish_PetLearnsOwnerIgnored_DoneWish_PetLearnsOwnerAnswered()
        {
            WishState w = NewWish(WishKind.Cuddle);
            _now = null;
            _f.Bus.Publish(new WishChanged(null, true, w));
            Assert.Less(WishMind.Answered(B, WishKind.Cuddle), 0.5f, "hết hạn mà chủ chưa chiều");
            _f.Bus.Publish(new WishFulfilled(WishKind.Toy, 0, 0, 1));
            Assert.Greater(WishMind.Answered(B, WishKind.Toy), 0.5f);
            Assert.AreNotEqual(_brain.WishTaste(WishKind.Toy), _brain.WishTaste(WishKind.Cuddle));
        }

        [Test]
        public void NewWish_WithLlm_PetAsksInOwnWords()
        {
            _brain.Mind = _mind;
            _mind.Reply = r => new MindReply { Answer = "Bạn ơi, chơi bóng với mình nha" };
            NewWish(WishKind.Toy);
            MindRequest req = _mind.Requests.Single();
            Assert.AreEqual((int)MindKind.Wish, req.Kind);
            Assert.IsFalse(string.IsNullOrEmpty(req.Said));
            Assert.AreEqual(1, _lines.Count);
            Assert.AreEqual("Bạn ơi, chơi bóng với mình nha", _lines[0].Text);
            Assert.AreEqual(1, _brain.StatOf(MindKind.Wish).Calls, "bảng DEV đếm + đo thời gian bé nghĩ");
            Assert.IsNull(_brain.StatOf(MindKind.Plan), "chưa nghĩ loại này");
        }

        [Test]
        public void NoLlm_NoWords_PetOnlyShowsCloud()
        {
            NewWish(WishKind.Toy);
            Assert.AreEqual(0, _lines.Count, "không có LLM thì không có câu mẫu, bé chỉ kêu + hiện mây mong muốn");
            _brain.Mind = new FakeMind { Available = false };
            NewWish(WishKind.Fruit);
            Assert.AreEqual(0, _lines.Count);
        }

        [Test]
        public void LateAnswer_WishAlreadyGone_PetStaysQuiet()
        {
            _brain.Mind = _mind;   // giữ lại, trả lời sau
            NewWish(WishKind.Toy);
            _now = null;           // chủ đã chiều / hết hạn
            _mind.Held.Single()(new MindReply { Answer = "Chơi với mình đi" }, null);
            Assert.AreEqual(0, _lines.Count, "mong muốn đã qua thì không xin nữa");
        }
    }
}
