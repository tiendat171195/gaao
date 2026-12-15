using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Brain thêm 1: bạn vắng lâu quay lại, bé mừng quýnh / dỗi / rụt rè theo độ tin; lời đón do LLM viết, không có thì chỉ kêu.</summary>
    public class WelcomeRulesTests
    {
        private static BrainData Brain(float trust, float clingy = 0.5f, float alone = 0f)
        {
            BrainData b = BrainRules.NewBrain(new HiddenGenes { Seed = 4 });
            b.Trust = trust;
            b.SelfReliance = alone;
            b.Traits[(int)TraitKind.Clingy] = clingy;
            return b;
        }

        [Test]
        public void ShortBreak_NormalHello()
        {
            Assert.AreEqual(WelcomeKind.None, WelcomeRules.Pick(Brain(0.9f), 0.5f, 0.2f, 3));
            Assert.IsNull(WelcomeRules.Facts(WelcomeKind.None, 3));
        }

        [Test]
        public void TrustedOwner_Overjoyed_EvenAfterLongTrip()
        {
            Assert.AreEqual(WelcomeKind.Overjoyed, WelcomeRules.Pick(Brain(0.6f), 0.4f, 0.2f, 12));
            Assert.AreEqual(WelcomeKind.Overjoyed, WelcomeRules.Pick(Brain(0.9f, 1f), 0.6f, 0.2f, 24 * 4), "rất tin bạn: đi lâu mấy cũng mừng quýnh");
        }

        [Test]
        public void MiddleTrust_LongAbsence_ClingyPetSulks_SelfReliantPetDoesNot()
        {
            Assert.AreEqual(WelcomeKind.Sulk, WelcomeRules.Pick(Brain(0.5f, 0.9f), 0.3f, 0.2f, 24 * 3));
            Assert.AreEqual(WelcomeKind.Overjoyed, WelcomeRules.Pick(Brain(0.5f, 0.9f, 1f), 0.3f, 0.2f, 24 * 3), "bé quen tự lo: không tủi");
            Assert.AreEqual(WelcomeKind.Overjoyed, WelcomeRules.Pick(Brain(0.5f, 0.9f), 0.3f, 0.2f, 20), "chưa vắng qua 1 ngày: chưa dỗi");
            Assert.Greater(WelcomeRules.Hurt(Brain(0.5f, 0.9f), 24 * 3), WelcomeRules.Hurt(Brain(0.5f, 0.1f), 24 * 3), "bé bám bạn tủi hơn");
        }

        [Test]
        public void LowTrust_OrWaryPet_Shy()
        {
            Assert.AreEqual(WelcomeKind.Shy, WelcomeRules.Pick(Brain(0.1f), 0.2f, 0.2f, 10));
            Assert.AreEqual(WelcomeKind.Shy, WelcomeRules.Pick(Brain(0.6f), -0.5f, 0.2f, 10), "đang giận bạn");
            Assert.AreEqual(WelcomeKind.Shy, WelcomeRules.Pick(Brain(0.4f), 0.2f, 0.9f, 10), "bé dè dặt mà chưa tin lắm");
        }

        [Test]
        public void Facts_ForLlm_NoCannedSpeech()
        {
            StringAssert.Contains("sau 3 ngày vắng nhà", WelcomeRules.Facts(WelcomeKind.Sulk, 72));
            StringAssert.Contains("dỗi", WelcomeRules.Facts(WelcomeKind.Sulk, 72));
            StringAssert.Contains("gần nửa ngày", WelcomeRules.Facts(WelcomeKind.Shy, 10));
            Assert.AreEqual(VoiceMood.Grumble, WelcomeRules.MoodOf(WelcomeKind.Sulk));
            Assert.AreEqual(VoiceMood.Happy, WelcomeRules.MoodOf(WelcomeKind.Overjoyed));
        }

        [Test]
        public void MindRules_SayNeedsTheMoment_PromptHasIt()
        {
            var pet = new MindPet { Name = "Kem", Stage = 1, Traits = Enumerable.Repeat(0.5f, BrainRules.TraitCount).ToList() };
            Assert.IsFalse(MindRules.Valid(new MindRequest { Kind = (int)MindKind.Say, Pet = pet }, out _), "phải có chuyện lúc này");
            var ok = new MindRequest { Kind = (int)MindKind.Say, Pet = pet, DayFacts = WelcomeRules.Facts(WelcomeKind.Overjoyed, 30) };
            Assert.IsTrue(MindRules.Valid(ok, out _));
            StringAssert.Contains("CHUYỆN LÚC NÀY: Bạn vừa quay lại sau 1 ngày vắng nhà", MindPrompts.Say(ok).User);
            Assert.LessOrEqual(MindBudget.Estimate(MindPrompts.Say(ok)), 1200);
        }
    }

    /// <summary>BrainService chọn cách đón + nhờ LLM viết lời đón; lớp phản ứng làm dáng điệu.</summary>
    public class WelcomeServiceTests
    {
        private GardenFixture _f;
        private BrainService _brain;
        private InstinctService _in;
        private FakeMind _mind;
        private readonly List<PetLine> _lines = new List<PetLine>();

        [SetUp]
        public void SetUp()
        {
            _f = new GardenFixture();
            _mind = new FakeMind { Reply = r => new MindReply { Answer = "Bạn về rồi, mình nhớ bạn quá trời" } };
            _brain = new BrainService(_f.Pets, _f.Time, _f.Bus, utc => utc);
            _in = new InstinctService(_f.Pets, _f.Time, _f.Bus, _f.Layout, new SeededRandom(5), utc => utc)
            {
                Welcome = () => _brain.Welcome,
                SayMoment = (facts, mood) => _brain.AskSay(facts, mood),
            };
            _lines.Clear();
            _f.Bus.Subscribe<PetAnswered>(e => _lines.Add(e.Line));
            _f.Pets.SetNeedForDebug(NeedType.Satiety, 90f);
            _f.Pets.SetNeedForDebug(NeedType.Energy, 90f);
            _f.Pets.SetNeedForDebug(NeedType.Hygiene, 90f);
            _f.Pets.SetNeedForDebug(NeedType.Mood, 80f);
            _in.Config.LineGapSeconds = 0f;
        }

        private BrainData B => _f.Pets.Brain;

        /// <summary>Lần ghé đầu, rồi bạn rời đi `hours` giờ rồi quay lại.</summary>
        private void ComeBackAfter(double hours)
        {
            _brain.BeginVisit();
            _in.BeginVisit();
            _brain.Leave();
            _f.Time.Advance(TimeSpan.FromHours(hours));
            _brain.BeginVisit();
            _in.BeginVisit();
        }

        [Test]
        public void TrustedPet_Overjoyed_RunsToOwner_LlmWritesWelcome()
        {
            _brain.Mind = _mind;
            B.Trust = 0.9f;
            ComeBackAfter(30);
            Assert.AreEqual(WelcomeKind.Overjoyed, _brain.Welcome);
            MindRequest req = _mind.Requests.Last();
            Assert.AreEqual((int)MindKind.Say, req.Kind);
            StringAssert.Contains("mừng quýnh", req.DayFacts);
            Assert.AreEqual("Bạn về rồi, mình nhớ bạn quá trời", _lines.Last().Text);
            InstinctChoice c = _in.Choose(_f.Pos);
            Assert.AreEqual(PetDrive.GreetPlayer, c.Drive);
            Assert.IsTrue(c.Run, "chạy ào ra");
            Assert.IsNotNull(c.Poses, "lăn ra, vẫy đuôi quanh bạn");
        }

        [Test]
        public void SulkingPet_TurnsAway_UntilOwnerComfortsIt()
        {
            B.Trust = 0.5f;
            B.SelfReliance = 0f;
            B.Traits[(int)TraitKind.Clingy] = 0.95f;
            ComeBackAfter(72);
            Assert.AreEqual(WelcomeKind.Sulk, _in.WelcomeNow);
            Assert.AreEqual(0, _lines.Count, "không có LLM: không có câu mẫu");
            PetLine? grr = _brain.TakeLine();
            Assert.IsTrue(grr.HasValue && grr.Value.Text == null && grr.Value.Mood == VoiceMood.Grumble, "chỉ càu nhàu, không chữ");
            InstinctChoice c = _in.Choose(_f.Pos);
            Assert.AreEqual(PetDrive.Sulk, c.Drive);
            Assert.IsFalse(c.LookAtPlayer, "quay lưng không thèm nhìn");
            Assert.AreEqual(VoiceMood.Grumble, c.Voice);
            Assert.AreEqual(PetDrive.Sulk, _in.Choose(_f.Pos).Drive, "vẫn dỗi");
            _brain.Mind = _mind;
            _f.Pets.SetNeedForDebug(NeedType.Satiety, 40f);
            Assert.AreEqual(CareResult.Ok, _f.Care.Feed());
            InstinctChoice made = _in.Choose(_f.Pos);
            Assert.AreEqual(PetDrive.GreetPlayer, made.Drive, "bạn dỗ: bé hết dỗi lại gần");
            Assert.AreEqual(VoiceMood.Happy, made.Voice);
            StringAssert.Contains("bạn vừa dỗ bé", _mind.Requests.Last().DayFacts);
            Assert.AreEqual(WelcomeKind.None, _in.WelcomeNow);
        }

        [Test]
        public void SulkingPet_ForgivesByItself_AfterAWhile()
        {
            B.Trust = 0.5f;
            B.Traits[(int)TraitKind.Clingy] = 0.95f;
            ComeBackAfter(72);
            Assert.AreEqual(PetDrive.Sulk, _in.Choose(_f.Pos).Drive);
            _f.Time.Advance(TimeSpan.FromMinutes(_in.Config.SulkMinutes + 1));
            Assert.AreEqual(PetDrive.GreetPlayer, _in.Choose(_f.Pos).Drive, "dỗi chán rồi tự lại gần");
        }

        [Test]
        public void ShyPet_WatchesFromAfar_ThenComesCloserStepByStep()
        {
            B.Trust = 0.1f;
            ComeBackAfter(12);
            Assert.AreEqual(WelcomeKind.Shy, _in.WelcomeNow);
            InstinctChoice far = _in.Choose(_f.Pos), nearer = _in.Choose(_f.Pos), hello = _in.Choose(_f.Pos);
            Assert.AreEqual(PetDrive.WatchPlayer, far.Drive);
            Assert.AreEqual(PetDrive.WatchPlayer, nearer.Drive);
            Assert.Greater(nearer.Target.Value.Y, far.Target.Value.Y, "nhích lại gần bạn (phía camera)");
            Assert.AreEqual(PetDrive.GreetPlayer, hello.Drive);
        }

        [Test]
        public void ShortBreak_NoSpecialWelcome_AppTimeCountsFromLeaving()
        {
            B.Trust = 0.9f;
            _brain.BeginVisit();
            _f.Time.Advance(TimeSpan.FromHours(10));   // chơi liền 10 giờ rồi mới ẩn app
            _brain.Leave();
            _f.Time.Advance(TimeSpan.FromHours(2));
            _brain.BeginVisit();
            Assert.AreEqual(WelcomeKind.None, _brain.Welcome, "vắng tính từ lúc bạn rời app, không phải lúc mở");
        }
    }
}
