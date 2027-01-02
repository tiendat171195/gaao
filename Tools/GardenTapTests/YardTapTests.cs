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

        /// <summary>
        /// G116: chạm 2 cánh cổng vườn (đang mở hay đóng) phải mở thẻ đóng / mở cổng. Biển gỗ ra ngoài vườn và hòm thư đứng cạnh đó vẫn nhận chạm của mình:
        /// chỗ nào bị chúng che thì bỏ qua, nhưng phần lớn cánh cổng phải còn chạm được.
        /// </summary>
        [TestCase(true, 0f, 50f, 9f)]
        [TestCase(false, 0f, 50f, 9f)]
        [TestCase(true, 50f, 40f, 9f)]
        [TestCase(false, 50f, 40f, 9f)]
        [TestCase(false, -40f, 50f, 12.5f)]
        public void TapTheGardenGate_AsksToOpenOrClose(bool open, float yaw, float pitch, float dist)
        {
            var go = new GameObject("Root");
            GardenGateView gate = GardenGateView.Create(go.transform);
            try
            {
                gate.Set(open, true);
                int tried = 0, hidden = 0, asked = 0;
                gate.Tapped = () => asked++;
                var bad = new List<string>();
                foreach (Transform leaf in new[] { gate.transform.Find("LeafFront"), gate.transform.Find("LeafBack") })
                    for (float x = 0.12f; x < 0.85f; x += 0.14f)
                        for (float y = 0.2f; y < 0.95f; y += 0.2f)
                            using (var play = new Play(Away, SleepPlace.None, yaw, pitch, dist))
                            {
                                play.LookAt(gate.Center);
                                int sign = 0, mail = 0, was = asked;
                                play.Router.AdventureTapped = () => sign++;
                                play.Router.MailboxTapped = () => mail++;
                                if (!play.OnScreen(leaf.TransformPoint(new Vector3(x, y, 0f)), out Vector2 px)) continue;
                                string what = play.What(px);
                                play.Tap(px);
                                if (sign + mail > 0) { hidden++; continue; }
                                tried++;
                                if (asked != was + 1) bad.Add(leaf.name + " " + x.ToString("0.00") + "," + y.ToString("0.0") + " trúng " + what);
                            }
                TestContext.WriteLine($"{tried} lần chạm trúng cổng, {hidden} điểm bị biển gỗ / hòm thư che");
                CollectionAssert.IsEmpty(bad, string.Join("\n", bad));
                Assert.Greater(tried, 24);
            }
            finally
            {
                UnityEngine.Object.Destroy(go);
            }
        }
    }
}
