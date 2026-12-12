using System;
using System.Numerics;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>
    /// Dat 12/12 (lượt 3): vờn bóng mềm (chân giơ / hạ êm, chạm bóng giữa cử chỉ, không giật), bơi ra vớt bóng dưới hồ
    /// (chỗ xuống nước trên bãi cát, chỗ nhả bóng khô ráo trên cỏ, bước bơi tăng tốc êm và không vượt đích).
    /// </summary>
    public class PlaytestRound3Tests
    {
        private const float Dt = 1f / 60f;

        private static CreatureMotion MakeCat()
        {
            SculptSpec spec = SpeciesSculpt.For(DnaGenerator.Random(new SeededRandom(7), 1, Species.Cat, 0), EvolutionStage.Adult, AdultForm.Fire);
            CreatureMotion cm = CreatureMotion.Create(spec, SpeciesCatalog.Get(Species.Cat), 3);
            cm.Scale = spec.Scale;
            return cm;
        }

        [Test]
        public void PawBat_IsSmooth_AndTouchesDownAtContact()
        {
            CreatureMotion cm = MakeCat();
            for (int i = 0; i < 60; i++) cm.Update(Dt);
            int fl = cm.Rig[SpeciesBones.Foot(SpeciesBones.LegFL)], fr = cm.Rig[SpeciesBones.Foot(SpeciesBones.LegFR)];
            cm.PlayEmote(PetEmote.PawBat);
            float seconds = PetEmotes.Seconds(PetEmote.PawBat);
            Vector3 lastL = cm.Rig.WorldPos[fl], lastR = cm.Rig.WorldPos[fr];
            float maxStep = 0f, top = 0f, atContact = 0f, restL = lastL.Y, restR = lastR.Y;
            int n = (int)(seconds / Dt);
            for (int i = 0; i < n; i++)
            {
                cm.Update(Dt);
                Vector3 l = cm.Rig.WorldPos[fl], r = cm.Rig.WorldPos[fr];
                maxStep = Math.Max(maxStep, Math.Max(Vector3.Distance(l, lastL), Vector3.Distance(r, lastR)));
                float up = Math.Max(l.Y - restL, r.Y - restR);
                top = Math.Max(top, up);
                if (Math.Abs((i + 1) * Dt - seconds * PetEmotes.PawBatContact) < Dt * 0.6f) atContact = up;
                lastL = l;
                lastR = r;
            }
            Assert.Greater(top, 0.03f, "chân trước có giơ lên");
            Assert.Less(maxStep, 0.03f, "chân di chuyển êm (bản cũ nhảy 4,2 cm/frame)");
            Assert.Less(atContact, top * 0.6f, "lúc chạm bóng chân đã vỗ xuống");
            Assert.That(seconds, Is.GreaterThanOrEqualTo(0.7f), "vờn chậm rãi, không giật cục");
        }

        private static GardenTerrain Terrain() => new GardenTerrain(GardenLayout.CreateDefault());

        [Test]
        public void Fetch_EntryIsOnTheBeach_DropPointIsDryGrass()
        {
            GardenTerrain t = Terrain();
            Vector2 entry = PondFetchRules.Entry(t.Pond), drop = PondFetchRules.DropPoint(t.Pond);
            Assert.AreEqual(0f, t.WaterDepth(entry), 1e-5f, "chỗ đứng xuống nước còn trên bờ");
            Assert.AreEqual(0f, t.WaterDepth(drop), 1e-5f, "nhả bóng trên cạn");
            Assert.Less(Math.Abs(t.HeightAt(drop) - t.HeightAt(drop + (drop - t.Pond.Center) / (drop - t.Pond.Center).Length() * 0.3f)), 0.05f,
                        "chỗ nhả bóng gần như phẳng (bóng không lăn ngược xuống hồ)");
            Assert.IsTrue(PondFetchRules.NeedsSwim(t, t.Pond.Center), "bóng giữa hồ thì phải bơi");
            Assert.IsFalse(PondFetchRules.NeedsSwim(t, drop), "bóng trên cỏ thì không");
        }

        [Test]
        public void Fetch_StepEasesIn_NeverOvershoots_AndArrives()
        {
            var from = new Vector2(0f, 0f);
            var to = new Vector2(2f, 0f);
            Vector2 p = from;
            float warm = 0f, last = 0f;
            bool arrived = false;
            int frames = 0;
            while (!arrived && frames < 2000)
            {
                Vector2 q = PondFetchRules.Step(p, to, PondFetchRules.SwimOut, warm, Dt, out arrived);
                float v = Vector2.Distance(p, q) / Dt;
                if (frames == 0) Assert.Less(v, PondFetchRules.SwimOut * 0.2f, "khởi đầu êm");
                Assert.LessOrEqual(q.X, to.X + 1e-5f, "không vượt đích");
                Assert.Less(Math.Abs(v - last), 0.2f, "tốc độ đổi êm");
                last = v;
                p = q;
                warm += Dt;
                frames++;
            }
            Assert.IsTrue(arrived, "tới nơi");
            Assert.Less(frames * Dt, 2f / PondFetchRules.SwimOut + 2f, "không lề mề quá");
        }

        [Test]
        public void Fetch_ReachGrowsWithBody()
        {
            Assert.Less(PondFetchRules.Reach(0.3f), PondFetchRules.Reach(0.9f));
            Assert.That(PondFetchRules.Reach(0.55f), Is.InRange(0.2f, 0.45f));
        }
    }
}
