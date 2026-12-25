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
    /// <summary>Tiếng của thân bé (G73): bộ chuyển động báo đúng lúc chân chạm đất, bật, đáp, nằm; mặt đất nào ra tiếng đó.</summary>
    public class BodySoundTests
    {
        private const float Dt = 1f / 60f;

        private static CreatureMotion Cat()
        {
            SculptSpec spec = SpeciesSculpt.For(DnaGenerator.Random(new SeededRandom(21), 1, Species.Cat, 0), EvolutionStage.Adult, AdultForm.Fire);
            return CreatureMotion.Create(spec, SpeciesCatalog.Get(Species.Cat), 5);
        }

        private static List<(float t, BodyTouch touch)> Listen(CreatureMotion cm, float seconds, Action<float> before = null)
        {
            var heard = new List<(float, BodyTouch)>();
            for (int i = 0; i < (int)(seconds / Dt); i++)
            {
                before?.Invoke(i * Dt);
                cm.Update(Dt);
                foreach (BodyTouch t in cm.Touches) heard.Add((i * Dt, t));
            }
            return heard;
        }

        private static List<(float t, BodyTouch touch)> Walk(float speed, float seconds)
        {
            CreatureMotion cm = Cat();
            float z = 0f;
            Listen(cm, 0.5f, _ => cm.Place(Vector3.Zero, 0f));
            cm.Speed = speed;
            return Listen(cm, seconds, _ => cm.Place(new Vector3(0f, 0f, z += speed * Dt), 0f));
        }

        [Test]
        public void Walking_FourPawsTakeTurns_FasterMeansMoreSteps()
        {
            List<BodyTouch> slow = Walk(1f, 4f).Select(x => x.touch).Where(t => t.Kind == BodyTouchKind.Step).ToList();
            List<BodyTouch> fast = Walk(3f, 4f).Select(x => x.touch).Where(t => t.Kind == BodyTouchKind.Step).ToList();
            Assert.Greater(slow.Count, 12, "đi 4 giây phải nghe bước");
            Assert.Greater(fast.Count, slow.Count, "chạy thì bước dồn hơn");
            Assert.Greater(fast.Average(t => t.Force), slow.Average(t => t.Force), "chạy thì bước nặng hơn");
            int[] perPaw = Enumerable.Range(0, 4).Select(p => slow.Count(t => t.Paw == p)).ToArray();
            Assert.LessOrEqual(perPaw.Max() - perPaw.Min(), 2, "4 chân chia đều nhịp: " + string.Join(",", perPaw));
        }

        [Test]
        public void StandingStill_IsSilent()
        {
            CreatureMotion cm = Cat();
            Listen(cm, 1f, _ => cm.Place(Vector3.Zero, 0f));
            Assert.LessOrEqual(Listen(cm, 4f, _ => cm.Place(Vector3.Zero, 0f)).Count, 1, "đứng yên không có tiếng bước");
        }

        [Test]
        public void Hop_JumpsThenLands_LieDownThenRise()
        {
            CreatureMotion cm = Cat();
            Listen(cm, 0.6f, _ => cm.Place(Vector3.Zero, 0f));
            cm.PlayHop();
            var hop = Listen(cm, 1.6f, _ => cm.Place(Vector3.Zero, 0f));
            float up = hop.First(x => x.touch.Kind == BodyTouchKind.Jump).t, down = hop.First(x => x.touch.Kind == BodyTouchKind.Land).t;
            Assert.Less(up, down, "bật rồi mới đáp");
            Assert.AreEqual(1, hop.Count(x => x.touch.Kind == BodyTouchKind.Land), "1 cú nhảy 1 tiếng đáp");
            cm.Sleep = true;
            Assert.AreEqual(1, Listen(cm, 4f, _ => cm.Place(Vector3.Zero, 0f)).Count(x => x.touch.Kind == BodyTouchKind.Lie), "nằm xuống 1 tiếng");
            cm.Sleep = false;
            Assert.AreEqual(1, Listen(cm, 4f, _ => cm.Place(Vector3.Zero, 0f)).Count(x => x.touch.Kind == BodyTouchKind.Rise), "trở dậy 1 tiếng");
        }

        [Test]
        public void Garden_GroundsSoundLikeTheirMaterial()
        {
            var t = new GardenTerrain(GardenLayout.CreateDefault());
            var heard = new HashSet<StepGround>();
            for (float x = -12f; x <= 12f; x += 0.4f)
                for (float z = -12f; z <= 12f; z += 0.4f)
                {
                    var p = new Vector2(x, z);
                    StepGround g = StepGrounds.Garden(t, p);
                    heard.Add(g);
                    if (GardenTerrain.OnBridge(p)) Assert.AreEqual(StepGround.Wood, g);
                    else if (t.WaterDepth(p) > 0.02f) Assert.AreEqual(StepGround.Water, g);
                }
            CollectionAssert.IsSubsetOf(new[] { StepGround.Grass, StepGround.Water, StepGround.Dirt }, heard);
            Vector2 lawn = default;
            for (float x = -8f; x <= 8f && lawn == default; x += 0.5f)
                if (StepGrounds.Garden(t, new Vector2(x, 2f)) == StepGround.Grass) lawn = new Vector2(x, 2f);
            Assert.AreEqual(StepGround.Stone, StepGrounds.Garden(t, lawn, true), "phiến đá lát trên cỏ");
            Assert.AreEqual(StepGround.Grass, StepGrounds.Garden(null, lawn));
        }

        [Test]
        public void Walk_BridgeIsWood_SteppingStonesAreStone_ForestIsLeaves()
        {
            WalkMap map = WalkMap.For(WalkRoute.HillsAndStream);
            foreach (WalkCrossing c in map.Crossings)
                Assert.AreEqual(c.Bridge ? StepGround.Wood : StepGround.Stone, StepGrounds.Walk(map, (c.A + c.B) * 0.5f));
            var heard = new HashSet<StepGround>();
            for (int e = 0; e < map.Edges.Count; e++)
                for (float s = 0f; s < map.Edges[e].Length; s += 1.5f) heard.Add(StepGrounds.Walk(map, map.Edges[e].Point(s)));
            Assert.IsTrue(heard.Contains(StepGround.Leaves), "vào rừng nghe lá khô");
            Assert.GreaterOrEqual(heard.Count, 4, "đi 1 vòng nghe nhiều mặt đất: " + string.Join(",", heard));
        }
    }
}
