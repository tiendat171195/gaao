using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Pet;

namespace PawAI.Tests
{
    public class NeedSignalTests
    {
        private sealed class Rig
        {
            public readonly NeedSignalConfig Cfg = new NeedSignalConfig();
            public readonly PetNeedSignals Sig;
            public readonly PetNeeds Needs = new PetNeeds { Satiety = 80f, Hygiene = 80f, Energy = 80f, Mood = 60f };
            public bool Sleeping, Free = true, Ill;

            public Rig(uint seed = 5) => Sig = new PetNeedSignals(Cfg, new SeededRandom(seed));

            public List<(float t, NeedSignal s)> Run(float seconds, float dt = 0.05f)
            {
                var list = new List<(float, NeedSignal)>();
                for (float t = 0f; t < seconds; t += dt)
                {
                    NeedSignal s = Sig.Update(dt, Needs, Sleeping, Free, Ill);
                    if (!s.IsNone) list.Add((t, s));
                }
                return list;
            }
        }

        [Test]
        public void WellCaredPet_SaysNothing_WalksNormally()
        {
            var r = new Rig();
            Assert.IsEmpty(r.Run(90f));
            NeedBody b = r.Sig.Body;
            Assert.AreEqual(0f, b.Slump);
            Assert.AreEqual(0f, b.Sway);
            Assert.AreEqual(0f, b.Bounce);
            Assert.AreEqual(1f, b.GaitFactor);
            Assert.IsFalse(b.Tears || b.Stink || b.MudPrints);
        }

        [Test]
        public void Hungry_RumblesThenLicksLips_Alternating()
        {
            var r = new Rig();
            r.Needs.Satiety = 20f;
            List<(float t, NeedSignal s)> got = r.Run(60f);
            Assert.GreaterOrEqual(got.Count, 3);
            Assert.That(got.All(x => x.s.Need == NeedKind.Hunger));
            Assert.AreEqual(r.Cfg.FirstDelaySeconds, got[0].t, 0.1f, "lần đầu nói sau FirstDelaySeconds");
            Assert.AreEqual(PetEmote.Rumble, got[0].s.Emote);
            Assert.AreEqual(PetEmote.LickLips, got[1].s.Emote);
            Assert.AreEqual(PetEmote.Rumble, got[2].s.Emote);
        }

        [Test]
        public void Sad_SighsAndSitsDown_WithBrokenHeart_AndDrags()
        {
            var r = new Rig();
            r.Needs.Mood = 20f;
            List<(float t, NeedSignal s)> got = r.Run(60f);
            Assert.GreaterOrEqual(got.Count, 2);
            Assert.That(got.All(x => x.s.Need == NeedKind.Sad && x.s.Bubble == NeedBubble.BrokenHeart));
            CollectionAssert.IsSubsetOf(new[] { PetEmote.Sigh, PetEmote.SadSit }, got.Select(x => x.s.Emote).ToArray());
            NeedBody b = r.Sig.Body;
            Assert.Greater(b.Slump, 0.35f);
            Assert.GreaterOrEqual(b.Droop, 0.4f);
            Assert.Less(b.GaitFactor, 0.85f);
            Assert.AreEqual(0f, b.Bounce, "buồn thì không tung tăng");
        }

        [Test]
        public void VerySad_ShowsTears_MildlySad_DoesNot()
        {
            var r = new Rig();
            r.Needs.Mood = 30f;
            r.Run(1f);
            Assert.IsFalse(r.Sig.Body.Tears);
            r.Needs.Mood = 5f;
            r.Run(1f);
            Assert.IsTrue(r.Sig.Body.Tears);
        }

        [Test]
        public void Tired_NodsOff_WithMoon_FlopsOnlyWhenExhausted()
        {
            var r = new Rig();
            r.Needs.Energy = 24f;   // hơi mệt
            List<(float t, NeedSignal s)> mild = r.Run(90f);
            Assert.GreaterOrEqual(mild.Count, 2);
            Assert.That(mild.All(x => x.s.Need == NeedKind.Tired && x.s.Bubble == NeedBubble.Moon && x.s.Emote == PetEmote.NodOff));

            var r2 = new Rig();
            r2.Needs.Energy = 3f;   // kiệt sức
            List<(float t, NeedSignal s)> hard = r2.Run(90f);
            Assert.That(hard.Any(x => x.s.Emote == PetEmote.Flop), "kiệt sức thì có lúc nằm phịch");
            Assert.That(hard.All(x => x.s.Urgent));
            Assert.Greater(r2.Sig.Body.Sway, r.Sig.Body.Sway, "càng mệt càng lảo đảo");
            Assert.Greater(r2.Sig.Body.Slump, 0.5f);
        }

        [Test]
        public void Dirty_ScratchesAndShakes_WithDroplet_Stinks_MudPrintsWhenFilthy()
        {
            var r = new Rig();
            r.Needs.Hygiene = 25f;
            List<(float t, NeedSignal s)> got = r.Run(60f);
            Assert.GreaterOrEqual(got.Count, 2);
            Assert.That(got.All(x => x.s.Need == NeedKind.Dirty && x.s.Bubble == NeedBubble.Droplet));
            CollectionAssert.IsSubsetOf(new[] { PetEmote.Scratch, PetEmote.ShakeOff }, got.Select(x => x.s.Emote).ToArray());
            Assert.IsTrue(r.Sig.Body.Stink);
            Assert.IsFalse(r.Sig.Body.MudPrints);
            r.Needs.Hygiene = 5f;
            r.Run(0.1f);
            Assert.IsTrue(r.Sig.Body.MudPrints);
            Assert.AreEqual(1f, r.Sig.Body.GaitFactor, "dơ không làm bé đi chậm");
        }

        [Test]
        public void EachNeed_HasItsOwnEmotesAndBubble()
        {
            var kinds = new[] { NeedKind.Hunger, NeedKind.Sad, NeedKind.Tired, NeedKind.Dirty };
            var seen = new HashSet<PetEmote>();
            foreach (NeedKind k in kinds)
                foreach (PetEmote e in PetNeedSignals.EmotesOf(k))
                    Assert.IsTrue(seen.Add(e), $"{e} dùng cho 2 nhu cầu");
            var bubbles = new[] { NeedKind.Sad, NeedKind.Tired, NeedKind.Dirty }.Select(PetNeedSignals.BubbleOf).ToList();
            Assert.AreEqual(3, bubbles.Distinct().Count());
            Assert.That(bubbles.All(b => b != NeedBubble.None));
        }

        [Test]
        public void LowerNeed_SpeaksMoreOften()
        {
            var mild = new Rig();
            mild.Needs.Hygiene = 36f;
            int few = mild.Run(180f).Count;
            var bad = new Rig();
            bad.Needs.Hygiene = 2f;
            int many = bad.Run(180f).Count;
            Assert.Greater(many, few + 5, $"bẩn nặng ({many}) phải nói dày hơn bẩn nhẹ ({few})");
        }

        [Test]
        public void TwoNeeds_BothSpeak_WorseFirst_NeverTooClose()
        {
            var r = new Rig();
            r.Needs.Satiety = 30f;   // đói nhẹ
            r.Needs.Mood = 4f;       // buồn nặng
            List<(float t, NeedSignal s)> got = r.Run(120f);
            Assert.AreEqual(NeedKind.Sad, got[0].s.Need, "nhu cầu thiếu nặng hơn nói trước");
            Assert.That(got.Any(x => x.s.Need == NeedKind.Hunger), "nhu cầu nhẹ hơn vẫn có lượt");
            for (int i = 1; i < got.Count; i++)
                Assert.GreaterOrEqual(got[i].t - got[i - 1].t, r.Cfg.MinGapSeconds - 0.06f);
        }

        [Test]
        public void Sleeping_SaysNothing_AndRestartsAfterWaking()
        {
            var r = new Rig();
            r.Needs.Hygiene = 10f;
            r.Sleeping = true;
            Assert.IsEmpty(r.Run(60f));
            Assert.AreEqual(0f, r.Sig.Body.Slump);
            r.Sleeping = false;
            List<(float t, NeedSignal s)> got = r.Run(10f);
            Assert.IsNotEmpty(got);
            Assert.AreEqual(r.Cfg.FirstDelaySeconds, got[0].t, 0.1f);
        }

        [Test]
        public void Busy_HoldsSignal_UntilFree()
        {
            var r = new Rig();
            r.Needs.Satiety = 10f;
            r.Free = false;
            Assert.IsEmpty(r.Run(30f));
            r.Free = true;
            List<(float t, NeedSignal s)> got = r.Run(1f);
            Assert.AreEqual(1, got.Count, "rảnh ra là nói ngay");
            Assert.Less(got[0].t, 0.1f);
        }

        [Test]
        public void GettingWorse_ShortensWait()
        {
            var r = new Rig();
            r.Needs.Mood = 34f;
            r.Run(r.Cfg.FirstDelaySeconds + 0.2f);   // nói lần đầu, chờ lần sau ~16 giây
            r.Needs.Mood = 1f;
            List<(float t, NeedSignal s)> got = r.Run(r.Cfg.FastIntervalSeconds * (1f + r.Cfg.IntervalJitter) + 0.3f);
            Assert.IsNotEmpty(got, "buồn hẳn đi thì không phải đợi hết nhịp cũ");
        }

        [Test]
        public void Ill_SpeaksLessOften()
        {
            var well = new Rig(9);
            well.Needs.Energy = 5f;
            int a = well.Run(200f).Count;
            var ill = new Rig(9) { Ill = true };
            ill.Needs.Energy = 5f;
            int b = ill.Run(200f).Count;
            Assert.Less(b, a);
        }

        [Test]
        public void Happy_Bounces_WalksFaster_AndHums()
        {
            var r = new Rig();
            r.Needs.Satiety = r.Needs.Hygiene = r.Needs.Energy = 90f;
            r.Needs.Mood = 95f;
            List<(float t, NeedSignal s)> got = r.Run(60f);
            Assert.Greater(r.Sig.Body.Bounce, 0.4f);
            Assert.Greater(r.Sig.Body.GaitFactor, 1f);
            Assert.That(got.Any(x => x.s.Need == NeedKind.Happy));
            Assert.That(got.All(x => x.s.Emote == PetEmote.None));

            r.Ill = true;
            r.Run(0.1f);
            Assert.AreEqual(0f, r.Sig.Body.Bounce, "ốm thì không tung tăng");
        }

        [Test]
        public void Lack_IsZeroAtThreshold_OneAtEmpty()
        {
            Assert.AreEqual(0f, PetNeedSignals.Lack(35f, 35f));
            Assert.AreEqual(0f, PetNeedSignals.Lack(80f, 35f));
            Assert.AreEqual(1f, PetNeedSignals.Lack(0f, 35f), 1e-5f);
            Assert.AreEqual(0.5f, PetNeedSignals.Lack(17.5f, 35f), 1e-5f);
        }
    }
}
