using System;
using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Garden;
using PawAI.Garden.Scenery;
using PawAI.Garden.View;
using PawAI.Core;
using PawAI.Core.Unity;
using PawAI.Pet;
using UnityEngine;
using NVec2 = System.Numerics.Vector2;

namespace GardenTapTests
{
    /// <summary>
    /// Dat 26/12: cổng thi đấu "dễ click", hình nộm là chỗ bé chơi. Chạm khắp cổng phải mở đấu trường, chạm hình nộm phải gọi bé ra,
    /// chạm nền sân trước cổng vẫn là đi tới đó, bé đứng trước cổng thì chạm trúng bé.
    /// </summary>
    public partial class SleepTapTests
    {
        private static readonly GardenZone Yard = GardenLayout.CreateDefault().Get(ZoneType.TrainingGround);
        private static readonly NVec2 GateAt = Yard.Center + GardenSpots.ArenaGateOffset, DummyAt = GardenSpots.Dummy(Yard);
        private static readonly NVec2 Away = new NVec2(4.2f, 0.5f);

        /// <summary>Điểm trên cổng: 2 cột, xà, huy hiệu, lòng cổng (màn sáng), 2 chậu lửa.</summary>
        private static IEnumerable<Vector3> GatePoints()
        {
            Vector3 o = GateAt.ToGarden();
            for (float x = -1.7f; x <= 1.71f; x += 0.34f)
                for (float y = 0.3f; y <= 3.2f; y += 0.35f) yield return o + new Vector3(x, y, 0f);
            yield return o + new Vector3(0f, 3.9f, 0f);
            foreach (float s in new[] { -1f, 1f }) yield return (GateAt + new NVec2(s * GateGen.BowlX, GateGen.BowlZ)).ToGarden() + Vector3.up * 0.8f;
        }

        private static void Count(Play play, out Func<int> arena, out Func<int> dummy)
        {
            int a = 0, d = 0;
            play.Router.ArenaTapped = () => a++;
            play.Router.DummyTapped = () => d++;
            arena = () => a;
            dummy = () => d;
        }

        [TestCase(0f, 50f, 12.5f)]
        [TestCase(0f, 35f, 9f)]
        [TestCase(0f, 60f, 15f)]
        [TestCase(-40f, 45f, 11f)]
        [TestCase(40f, 45f, 11f)]
        public void TapAnywhereOnTheGate_OpensTheArena(float yaw, float pitch, float dist)
        {
            int tried = 0, hidden = 0;
            var bad = new List<string>();
            foreach (Vector3 p in GatePoints())
                using (var play = new Play(Away, SleepPlace.None, yaw, pitch, dist))
                {
                    play.LookAt(GateAt.ToGarden() + Vector3.up);
                    Count(play, out Func<int> arena, out Func<int> dummy);
                    if (!play.OnScreen(p, out Vector2 px)) continue;
                    string what = play.What(px);
                    play.Tap(px);
                    if (dummy() > 0) { hidden++; continue; }   // góc nghiêng: hình nộm đứng che 1 góc cổng thật
                    tried++;
                    if (arena() != 1) bad.Add(V(p - GateAt.ToGarden()) + " trúng " + what);
                }
            TestContext.WriteLine($"{tried} lần chạm cổng, {hidden} điểm bị hình nộm che");
            Assert.Greater(tried, 60);
            Assert.Less(hidden, 14);
            CollectionAssert.IsEmpty(bad, bad.Count + "/" + tried + "\n" + string.Join("\n", bad.GetRange(0, Math.Min(12, bad.Count))));
        }

        [TestCase(0f, 50f, 12.5f)]
        [TestCase(-40f, 45f, 11f)]
        [TestCase(40f, 45f, 11f)]
        public void TapDummy_SendsThePetToPlay_NotToTheArena(float yaw, float pitch, float dist)
        {
            foreach (float y in new[] { 0.35f, 0.7f, 1.05f, 1.3f })
                using (var play = new Play(Away, SleepPlace.None, yaw, pitch, dist))
                {
                    play.LookAt(DummyAt.ToGarden());
                    Count(play, out Func<int> arena, out Func<int> dummy);
                    int plays = 0;
                    play.Pet.Brain.DummyPlay = () =>
                    {
                        plays++;
                        return HabitService.DummyPlay(new PawAI.Battle.BattleKit(PawAI.Battle.BattleElement.None, 2), 0.0, 0.0);
                    };
                    Assert.IsTrue(play.OnScreen(DummyAt.ToGarden() + Vector3.up * y, out Vector2 px));
                    play.Tap(px);
                    Assert.AreEqual(1, dummy(), "cao " + y + " trúng " + play.What(px));
                    Assert.AreEqual(0, arena(), "chạm hình nộm không mở đấu trường");
                    for (int i = 0; i < 30 && plays == 0; i++) play.Step(1f);
                    Assert.AreEqual(1, plays, "bé phải ra tới nơi và chơi");
                    Assert.Less(NVec2.Distance(play.Pet.transform.position.ToGround(), DummyAt), GardenSpots.DummyReach);
                }
        }

        [Test]
        public void TapGroundOrPetInTheYard_DoesNotOpenTheArena()
        {
            foreach (NVec2 off in new[] { new NVec2(1.2f, 0.2f), new NVec2(0.4f, -1.2f), new NVec2(1.9f, -0.6f) })
                using (var play = new Play(Away, SleepPlace.None))
                {
                    play.LookAt(Yard.Center.ToGarden());
                    Count(play, out Func<int> arena, out Func<int> dummy);
                    NVec2 to = Yard.Center + off;
                    play.OnScreen(to.ToGarden(), out Vector2 px);
                    play.Tap(px);
                    Assert.AreEqual(0, arena() + dummy(), "nền sân " + off + " trúng " + play.What(px));
                    for (int i = 0; i < 20; i++) play.Step(0.5f);
                    Assert.Less(NVec2.Distance(play.Pet.transform.position.ToGround(), to), 1.5f, "bé đi tới đúng chỗ chạm");
                }
            foreach (NVec2 at in new[] { GateAt + new NVec2(0f, -1f), GateAt + new NVec2(0.8f, -1.6f) })
                using (var play = new Play(at, SleepPlace.None))
                {
                    play.LookAt(Yard.Center.ToGarden());
                    Count(play, out Func<int> arena, out _);
                    play.OnScreen(play.Pet.BodyCenter, out Vector2 px);
                    play.Tap(px);
                    Assert.AreEqual(1, play.Pet.Taps, "bé đứng trước cổng: chạm trúng bé");
                    Assert.AreEqual(0, arena());
                }
        }
    }
}
