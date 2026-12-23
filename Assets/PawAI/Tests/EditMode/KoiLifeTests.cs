using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using PawAI.Garden;
using PawAI.Garden.Scenery;

namespace PawAI.Tests
{
    /// <summary>
    /// Đàn cá koi trong hồ sen (23/12): luôn ở trong lòng hồ đủ sâu, không xuyên đá, bơi êm (không quay phắt); bé ngồi yên bên bờ thì lại gần,
    /// bé xuống tắm / té nước thì tản ra; lâu lâu ngoi lên đớp mặt nước.
    /// </summary>
    public class KoiLifeTests
    {
        private static GardenTerrain _terrain;
        private static List<SceneryItem> _items;

        private static KoiPond Make(int count = 5, int seed = 77)
        {
            if (_terrain == null)
            {
                _terrain = new GardenTerrain(GardenLayout.CreateDefault());
                _items = SceneryPlan.Build(_terrain).Items;
            }
            return new KoiPond(_terrain, _items, count, seed);
        }

        [Test]
        public void Koi_StayInDeepWater_ClearOfRocks_AndTurnGently()
        {
            foreach (int seed in new[] { 77, 5, 901 })
            {
                KoiPond p = Make(5, seed);
                Vector2 bath = _terrain.Pond.BeachPoint(-1.2f), shore = _terrain.Pond.BeachPoint(0.4f);
                var heading = new float[p.Fish.Count];
                for (int i = 0; i < heading.Length; i++) heading[i] = p.Fish[i].Heading;
                const float dt = 1f / 30f;
                for (int step = 0; step < 30 * 240; step++)
                {
                    float t = step * dt;
                    // 4 phút: bé đi xa, ra ngồi bờ hồ, xuống tắm, lại đi
                    Vector2? pet = t < 60f ? (Vector2?)null : t < 120f ? shore : t < 170f ? bath + new Vector2((float)Math.Sin(t), 0f) * 0.4f : new Vector2(0f, -3f);
                    p.Step(dt, pet, t > 200f ? 1f : 0f, t > 100f && t < 140f ? 1f : 0f);
                    for (int i = 0; i < p.Fish.Count; i++)
                    {
                        Koi k = p.Fish[i];
                        Assert.IsTrue(_terrain.Pond.Contains(k.Pos), "con " + i + " ra khỏi hồ lúc " + t);
                        Assert.Greater(p.Room(k.Pos), -0.08f, "con " + i + " chui vào đá / chỗ cạn lúc " + t + " ở " + k.Pos);
                        Assert.That(k.Depth, Is.InRange(0f, _terrain.WaterDepth(k.Pos)), "nằm giữa mặt nước và đáy");
                        float turn = Math.Abs((float)Math.IEEERemainder(k.Heading - heading[i], 2 * Math.PI)) / dt;
                        Assert.Less(turn, 6f, "quay phắt đầu");
                        Assert.LessOrEqual(k.Speed, KoiPond.FleeSpeed + 0.01f);
                        heading[i] = k.Heading;
                    }
                }
            }
        }

        [Test]
        public void Koi_ComeToCalmPet_AndScatterWhenItSwims()
        {
            KoiPond p = Make();
            Vector2 shore = _terrain.Pond.BeachPoint(0.4f);
            float before = Nearest(p, shore, out _);
            for (int i = 0; i < 30 * 25; i++) p.Step(1f / 30f, shore);
            Nearest(p, shore, out float mean);
            Assert.Less(mean, 2.6f, "cả đàn kéo lại gần chỗ bé ngồi (lúc đầu con gần nhất cách " + before.ToString("0.0") + " m)");
            Vector2 bath = _terrain.Pond.BeachPoint(-1.3f);
            for (int i = 0; i < 30 * 4; i++) p.Step(1f / 30f, bath);
            Assert.Greater(Nearest(p, bath, out _), 0.9f, "bé xuống tắm: cá tản ra");
        }

        [Test]
        public void Koi_Gulp_NowAndThen_MoreInTheRain()
        {
            int Count(float rain)
            {
                KoiPond p = Make();
                int n = 0;
                for (int i = 0; i < 30 * 180; i++)
                {
                    p.Step(1f / 30f, null, 0f, rain);
                    foreach (Vector2 g in p.Gulps)
                    {
                        n++;
                        Assert.IsTrue(_terrain.WaterSurface(g, out _) || _terrain.Pond.Contains(g), "gợn nằm trên mặt nước");
                    }
                }
                return n;
            }
            int dry = Count(0f), wet = Count(1f);
            Assert.That(dry, Is.InRange(8, 70), "3 phút 5 con đớp vài chục lần");
            Assert.Greater(wet, dry, "mưa: ngoi lên nhiều hơn");
        }

        [Test]
        public void Koi_Splash_StartlesOnlyNearbyFish_AndIsDeterministic()
        {
            KoiPond a = Make(), b = Make();
            for (int i = 0; i < 300; i++)
            {
                a.Step(1f / 30f, null);
                b.Step(1f / 30f, null);
            }
            for (int i = 0; i < a.Fish.Count; i++) Assert.Less(Vector2.Distance(a.Fish[i].Pos, b.Fish[i].Pos), 1e-5f);
            Koi target = a.Fish[0];
            a.Startle(target.Pos, 0.5f);
            Assert.AreEqual(Koi.Mode.Flee, target.State);
            foreach (Koi k in a.Fish)
                if (Vector2.Distance(k.Pos, target.Pos) > 0.5f) Assert.AreNotEqual(Koi.Mode.Flee, k.State, "cá ở xa không giật mình");
        }

        private static float Nearest(KoiPond p, Vector2 at, out float mean)
        {
            float best = float.MaxValue;
            mean = 0f;
            foreach (Koi k in p.Fish)
            {
                float d = Vector2.Distance(k.Pos, at);
                best = Math.Min(best, d);
                mean += d / p.Fish.Count;
            }
            return best;
        }
    }
}
