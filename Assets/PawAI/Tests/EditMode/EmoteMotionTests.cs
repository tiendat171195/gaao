using System;
using NUnit.Framework;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>
    /// Phase 24: cử chỉ nói nhu cầu + dáng theo cảm xúc trên bộ chuyển động riêng của loài — không ra NaN, mỗi cử chỉ làm dáng đổi thật,
    /// gãi thì chân sau nhấc lên, ủ rũ thì đầu cúi + đuôi buông, tung tăng thì đầu ngẩng + đuôi dựng, ngủ thì cắt ngang cử chỉ.
    /// </summary>
    public class EmoteMotionTests
    {
        private const float Dt = 1f / 60f;

        private static CreatureMotion Make(Species s = Species.Cat)
        {
            SculptSpec spec = SpeciesSculpt.For(DnaGenerator.Random(new SeededRandom(21), 1, s, 0), EvolutionStage.Adult, AdultForm.Fire);
            CreatureMotion cm = CreatureMotion.Create(spec, SpeciesCatalog.Get(s), 3);
            cm.Scale = spec.Scale;
            return cm;
        }

        private static void Run(CreatureMotion cm, float seconds)
        {
            int n = Math.Max(1, (int)Math.Round(seconds / Dt));
            for (int i = 0; i < n; i++) cm.Update(Dt);
        }

        private static bool Finite(CreatureMotion cm)
        {
            CreatureRig r = cm.Rig;
            for (int i = 0; i < r.Count; i++)
                if (!MotionMath.Finite(r.Local[i]) || !MotionMath.Finite(r.WorldPos[i])) return false;
            return MotionMath.Finite(cm.RootPos) && float.IsFinite(cm.EyeOpen);
        }

        [Test]
        public void EveryEmote_EveryShowcaseSpecies_StaysFinite_AndEnds()
        {
            foreach (Species s in SpeciesForms.ShowcaseSpecies)
            {
                CreatureMotion cm = Make(s);
                foreach (PetEmote e in (PetEmote[])Enum.GetValues(typeof(PetEmote)))
                {
                    if (e == PetEmote.None) continue;
                    cm.PlayEmote(e);
                    Assert.AreEqual(e, cm.CurrentEmote, s + " " + e);
                    Assert.IsTrue(cm.Busy, s + " đang diễn " + e);
                    Run(cm, PetEmotes.Seconds(e) + 0.1f);
                    Assert.IsTrue(Finite(cm), s + " " + e);
                    Assert.AreEqual(PetEmote.None, cm.CurrentEmote, s + " " + e + " phải tự hết");
                }
                cm.Mood = new BodyMood { Slump = 1f, Sway = 1f, Lean = 1f };
                cm.Speed = 1.2f;
                Run(cm, 2f);
                Assert.IsTrue(Finite(cm), s + " ủ rũ + lảo đảo");
                cm.Mood = new BodyMood { Bounce = 1f, Lean = -1f };
                Run(cm, 2f);
                Assert.IsTrue(Finite(cm), s + " tung tăng");
            }
        }

        [Test]
        public void EachEmote_ChangesThePose()
        {
            foreach (PetEmote e in (PetEmote[])Enum.GetValues(typeof(PetEmote)))
            {
                if (e == PetEmote.None) continue;
                CreatureMotion idle = Make(), emo = Make();
                Run(idle, 1f);
                Run(emo, 1f);
                emo.PlayEmote(e);
                float best = 0f;
                for (float t = 0f; t < PetEmotes.Seconds(e) * 0.9f; t += Dt)
                {
                    idle.Update(Dt);
                    emo.Update(Dt);
                    MotionPose a = idle.Last, b = emo.Last;
                    float d = Math.Abs(a.HeadPitch - b.HeadPitch) + Math.Abs(a.HeadYaw - b.HeadYaw) + Math.Abs(a.HeadRoll - b.HeadRoll)
                              + Math.Abs(a.BodyRoll - b.BodyRoll) + Math.Abs(a.Jaw - b.Jaw) + 40f * Math.Abs(a.Sit - b.Sit) + 40f * Math.Abs(a.Lie - b.Lie)
                              + 40f * Math.Abs(a.Crouch - b.Crouch) + 100f * Math.Abs(a.Squash - b.Squash) + Math.Abs(a.Wiggle - b.Wiggle);
                    best = Math.Max(best, d);
                }
                Assert.Greater(best, 8f, e + " phải nhìn ra được");
            }
        }

        [Test]
        public void Scratch_LiftsABackPaw()
        {
            CreatureMotion cm = Make();
            Run(cm, 1f);
            int paw = cm.Rig[SpeciesBones.Foot(SpeciesBones.LegBL)];
            float rest = cm.Rig.WorldPos[paw].Y;
            cm.PlayEmote(PetEmote.Scratch);
            float top = rest;
            for (float t = 0f; t < PetEmotes.Seconds(PetEmote.Scratch); t += Dt)
            {
                cm.Update(Dt);
                top = Math.Max(top, cm.Rig.WorldPos[paw].Y);
            }
            Assert.Greater(top - rest, 0.03f, "gãi thì chân sau nhấc lên");
        }

        [Test]
        public void PawBat_LiftsAFrontPaw_AlternatingSides()
        {
            CreatureMotion cm = Make();
            Run(cm, 1f);
            int fl = cm.Rig[SpeciesBones.Foot(SpeciesBones.LegFL)], fr = cm.Rig[SpeciesBones.Foot(SpeciesBones.LegFR)];
            float restL = cm.Rig.WorldPos[fl].Y, restR = cm.Rig.WorldPos[fr].Y;
            float upL = 0f, upR = 0f;
            for (int k = 0; k < 2; k++)
            {
                cm.PlayEmote(PetEmote.PawBat);
                for (float t = 0f; t < PetEmotes.Seconds(PetEmote.PawBat) + 0.1f; t += Dt)
                {
                    cm.Update(Dt);
                    upL = Math.Max(upL, cm.Rig.WorldPos[fl].Y - restL);
                    upR = Math.Max(upR, cm.Rig.WorldPos[fr].Y - restR);
                }
            }
            Assert.Greater(upL, 0.03f, "khều bằng chân trái");
            Assert.Greater(upR, 0.03f, "lần sau đổi chân phải");
            Assert.IsFalse(PetEmotes.HoldsStill(PetEmote.PawBat), "khều bóng không bắt bé ngồi");
        }

        [Test]
        public void Slump_HeadDown_TailDown_Bounce_HeadUp_TailUp()
        {
            CreatureMotion calm = Make(), sad = Make(), happy = Make();
            sad.Mood = new BodyMood { Slump = 1f };
            happy.Mood = new BodyMood { Bounce = 1f };
            foreach (CreatureMotion c in new[] { calm, sad, happy }) Run(c, 1.5f);
            Assert.Greater(sad.Last.HeadPitch, calm.Last.HeadPitch + 10f, "buồn: đầu cúi");
            Assert.Less(sad.Last.TailLift, calm.Last.TailLift - 10f, "buồn: đuôi buông");
            Assert.Greater(sad.Last.EarBack, calm.Last.EarBack + 0.3f, "buồn: tai cụp");
            Assert.Less(happy.Last.HeadPitch, calm.Last.HeadPitch, "vui: đầu ngẩng");
            Assert.Greater(happy.Last.TailLift, calm.Last.TailLift + 10f, "vui: đuôi dựng");
        }

        [Test]
        public void Sleep_CancelsEmote_AndEyesStayShut()
        {
            CreatureMotion cm = Make();
            cm.PlayEmote(PetEmote.ButtWiggle);
            cm.Sleep = true;
            Run(cm, 0.2f);
            Assert.AreEqual(PetEmote.None, cm.CurrentEmote);
            Run(cm, 3f);
            Assert.Less(cm.EyeOpen, 0.05f);
        }

        [Test]
        public void Emotes_ThatSquint_CloseTheEyes()
        {
            CreatureMotion cm = Make();
            Run(cm, 1f);
            cm.PlayEmote(PetEmote.NodOff);
            float least = 1f;
            for (float t = 0f; t < PetEmotes.Seconds(PetEmote.NodOff); t += Dt)
            {
                cm.Update(Dt);
                least = Math.Min(least, cm.EyeOpen);
            }
            Assert.Less(least, 0.2f, "gà gật thì mắt díp lại");
        }

        [Test]
        public void HoldsStill_OnlyForSittingAndLyingEmotes()
        {
            Assert.IsTrue(PetEmotes.HoldsStill(PetEmote.SadSit));
            Assert.IsTrue(PetEmotes.HoldsStill(PetEmote.Flop));
            Assert.IsTrue(PetEmotes.HoldsStill(PetEmote.Scratch));
            Assert.IsFalse(PetEmotes.HoldsStill(PetEmote.Rumble));
            Assert.IsFalse(PetEmotes.HoldsStill(PetEmote.ShakeOff));
            foreach (PetEmote e in (PetEmote[])Enum.GetValues(typeof(PetEmote)))
                Assert.AreEqual(e != PetEmote.None, PetEmotes.Seconds(e) > 0f, e.ToString());
        }
    }
}
