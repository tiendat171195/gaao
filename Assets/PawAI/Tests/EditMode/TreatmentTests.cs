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
    /// <summary>Brain thêm 4: tính nết lớn theo cách bạn đối xử (khen → bạo dạn, mắng → nhút nhát, chơi → hiếu động).</summary>
    public class TreatmentRulesTests
    {
        private static BrainData NewBrain()
        {
            BrainData b = BrainRules.NewBrain(new HiddenGenes { Seed = 11 });
            for (int i = 0; i < BrainRules.TraitCount; i++) b.Traits[i] = 0.5f;
            return b;
        }

        private static string Days(BrainData b, TreatKind t, int days, int perDay, List<string> said)
        {
            for (int d = 0; d < days; d++)
                for (int i = 0; i < perDay; i++)
                {
                    string f = TreatmentRules.Apply(b, t, "2026-12-" + (10 + d).ToString("00"));
                    if (f != null) said.Add(f);
                }
            return said.LastOrDefault();
        }

        [Test]
        public void PraisedOften_GrowsBold_NoticesOnce()
        {
            BrainData b = NewBrain();
            var said = new List<string>();
            Days(b, TreatKind.Praise, 6, 6, said);
            Assert.Greater(BrainRules.Trait(b, TraitKind.Brave), 0.62f, "được khen cả tuần: khá dạn dĩ");
            Assert.AreEqual(1, said.Count, "đổi hẳn 1 mức thì bé nhận ra 1 lần");
            StringAssert.Contains("khá dạn dĩ", said[0]);
            StringAssert.Contains("bạn hay khen bé", said[0]);
            Assert.IsTrue(b.Memories.Exists(m => m.Text.Contains("khá dạn dĩ") && m.Text.Contains("khen mình")));
            Assert.IsTrue(TreatmentRules.Apply(NewBrain(), TreatKind.Praise, "d") == null, "1 câu khen chưa đổi tính");
        }

        [Test]
        public void ScoldedOften_GrowsTimid_LessPlayful_CappedPerDay()
        {
            BrainData b = NewBrain();
            var said = new List<string>();
            TreatmentRules.Apply(b, TreatKind.Scold, "2026-12-10");
            float one = 0.5f - BrainRules.Trait(b, TraitKind.Brave);
            for (int i = 0; i < 50; i++) TreatmentRules.Apply(b, TreatKind.Scold, "2026-12-10");
            Assert.LessOrEqual(0.5f - BrainRules.Trait(b, TraitKind.Brave), BrainRules.MaxDriftPerDay + 1e-4f, "mắng cả ngày cũng chỉ đổi chút ít");
            Assert.Greater(one, 0f);
            Days(b, TreatKind.Scold, 8, 6, said);
            Assert.IsTrue(TreatmentRules.Timid(b), "bị mắng cả tuần: nhút nhát");
            Assert.Less(BrainRules.Trait(b, TraitKind.Playful), 0.5f, "bị mắng thì bớt ham chơi");
            Assert.IsTrue(said.Any(f => f.Contains("rụt rè") && f.Contains("mắng") && f.Contains("hơi sợ")));
        }

        [Test]
        public void PlayedWithOften_GrowsLively_LessLazy()
        {
            BrainData b = NewBrain();
            var said = new List<string>();
            Days(b, TreatKind.Play, 5, 8, said);
            Assert.Greater(BrainRules.Trait(b, TraitKind.Playful), 0.62f);
            Assert.Less(BrainRules.Trait(b, TraitKind.Lazy), 0.45f);
            Assert.IsTrue(said.Any(f => f.Contains("khá ham chơi") && f.Contains("chơi với bé")));
        }

        [Test]
        public void TimidPet_WelcomesShyly_UnlessTrustIsHigh()
        {
            BrainData b = NewBrain();
            b.Traits[(int)TraitKind.Brave] = 0.2f;
            b.Trust = 0.5f;
            Assert.AreEqual(WelcomeKind.Shy, WelcomeRules.Pick(b, 0.3f, 0.2f, 12));
            b.Trust = 0.9f;
            Assert.AreEqual(WelcomeKind.Overjoyed, WelcomeRules.Pick(b, 0.3f, 0.2f, 12));
        }
    }

    public class TreatmentServiceTests
    {
        private GardenFixture _f;
        private BrainService _brain;
        private FakeMind _mind;
        private readonly List<PetLine> _said = new List<PetLine>();

        [SetUp]
        public void SetUp()
        {
            _f = new GardenFixture();
            _brain = new BrainService(_f.Pets, _f.Time, _f.Bus, utc => utc) { Roll = () => 0.99 };
            _mind = new FakeMind();
            _said.Clear();
            _f.Bus.Subscribe<PetAnswered>(e => _said.Add(e.Line));
        }

        private BrainData B => _f.Pets.Brain;

        [Test]
        public void PlayingTogether_PetNoticesItGotLivelier_TellsOwner()
        {
            B.Traits[(int)TraitKind.Playful] = 0.612f;
            B.Traits[(int)TraitKind.Lazy] = 0.35f;
            _f.Pets.SetNeedForDebug(NeedType.Energy, 100f);
            for (int i = 0; i < 4; i++) _f.Bus.Publish(new PlayDone(PlayKind.Fetch));
            Assert.IsNotNull(B.PendingGrowth, "chơi với bạn nhiều: bé thấy mình ham chơi hơn");
            StringAssert.Contains("khá ham chơi", B.PendingGrowth);
            _brain.Mind = _mind;
            _mind.Reply = r => r.Kind == (int)MindKind.Thoughts
                ? new MindReply { Thoughts = Enumerable.Range(0, 8).Select(i => new BrainThought { Cue = 0, Text = "Câu " + i }).ToList() }
                : new MindReply { Answer = "Dạo này mình mê chơi lắm, tại bạn hay chơi với mình đó" };
            _brain.BeginVisit();
            _brain.Update();
            _f.Time.Advance(TimeSpan.FromMinutes(4));
            _brain.Update();
            MindRequest say = _mind.Requests.Last();
            Assert.AreEqual((int)MindKind.Say, say.Kind);
            StringAssert.Contains("bạn hay chơi với bé", say.DayFacts);
            Assert.AreEqual("Dạo này mình mê chơi lắm, tại bạn hay chơi với mình đó", _said.Last().Text);
            Assert.IsNull(B.PendingGrowth, "nói rồi thì thôi");
        }

        [Test]
        public void SelfPlay_DoesNotCountAsOwnerTreatment()
        {
            float lazy = BrainRules.Trait(B, TraitKind.Lazy);
            _f.Bus.Publish(new PlayDone(PlayKind.Butterfly));
            Assert.AreEqual(lazy, BrainRules.Trait(B, TraitKind.Lazy), 1e-6f);
        }

        [Test]
        public void PraiseInChat_MakesPetBolder()
        {
            float brave = BrainRules.Trait(B, TraitKind.Brave);
            for (int d = 0; d < 3; d++)
            {
                _f.Time.UtcNow = GardenFixture.T0.AddDays(d);
                for (int i = 0; i < 4; i++) _brain.Chat(_f.Pets.Current.Name + " ngoan quá, giỏi lắm");
            }
            Assert.Greater(BrainRules.Trait(B, TraitKind.Brave), brave, "bé hiểu lời khen rồi thì được khen nhiều hóa bạo dạn");
        }
    }

    public class TreatmentInstinctTests
    {
        private GardenFixture _f;
        private InstinctService _in;

        [SetUp]
        public void SetUp()
        {
            _f = new GardenFixture();
            _in = new InstinctService(_f.Pets, _f.Time, _f.Bus, _f.Layout, new SeededRandom(3), utc => utc);
            _f.Pets.SetNeedForDebug(NeedType.Satiety, 90f);
            _f.Pets.SetNeedForDebug(NeedType.Energy, 90f);
            _f.Pets.SetNeedForDebug(NeedType.Hygiene, 90f);
            _f.Pets.SetNeedForDebug(NeedType.Mood, 80f);
        }

        private InstinctChoice Called(float brave)
        {
            _f.Pets.Brain.Traits[(int)TraitKind.Brave] = brave;
            _f.Bus.Publish(new OwnerTalked(new OwnerSaid { Understood = true, Intent = ChatIntent.Command, Command = ChatCommand.Come }));
            return _in.Choose(_f.Pos);
        }

        [Test]
        public void Called_BoldPetRunsRightUp_TimidPetComesWarily()
        {
            InstinctChoice bold = Called(0.85f);
            Assert.AreEqual(PetDrive.GreetPlayer, bold.Drive);
            Assert.IsTrue(bold.Run);
            Assert.AreEqual(VoiceMood.Happy, bold.Voice);
            InstinctChoice timid = Called(0.15f);
            Assert.AreEqual(PetDrive.GreetPlayer, timid.Drive);
            Assert.IsFalse(timid.Run, "nhút nhát: đi chậm lại");
            Assert.AreEqual(IdleAct.Sit, timid.Pose);
            Assert.Less(timid.Target.Value.Y, bold.Target.Value.Y, "ngồi cách bạn xa hơn");
        }
    }
}
