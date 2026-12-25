using System.Numerics;
using NUnit.Framework;
using PawAI.Garden;

namespace PawAI.Tests
{
    /// <summary>Tiếng theo từng chỗ trên đường đi dạo (23/12): suối, thác, ao theo khoảng cách; lá, gió, chim theo cảnh.</summary>
    public class WalkSoundscapeTests
    {
        private static readonly WalkMap Map = WalkMap.For(WalkRoute.HillsAndStream);

        private static WalkTones On(int edge, float s, float wind = 0.25f, float swell = 0f, float night = 0f, float rain = 0f) =>
            WalkSoundscape.At(Map, Map.Edges[edge].Point(s), WalkZones.At(edge, s), wind, swell, night, rain);

        [Test]
        public void Every_Tone_Stays_In_Range_Along_The_Whole_Route()
        {
            for (int e = 0; e < Map.Edges.Count; e++)
                for (float s = 0f; s < Map.Edges[e].Length; s += 1.5f)
                    foreach (float swell in new[] { 0f, 1f })
                    {
                        WalkTones t = On(e, s, 0.8f, swell, 0f, 0.5f);
                        Assert.That(t.Stream, Is.InRange(0f, 0.6f));
                        Assert.That(t.Pond, Is.InRange(0f, 0.2f));
                        Assert.That(t.Leaves, Is.InRange(0f, 0.6f));
                        Assert.That(t.Wind, Is.InRange(0.4f, 2.3f));
                        Assert.That(t.Birds, Is.InRange(0.3f, 1.3f));
                    }
        }

        [Test]
        public void Water_Gets_Louder_Towards_The_Falls_And_Is_Silent_Up_On_The_Hill()
        {
            WalkNook falls = Map.Nooks[(int)NookAct.Breathe];
            float at = WalkSoundscape.At(Map, falls.At, WalkZone.Falls, 0.2f, 0f, 0f, 0f).Stream;
            WalkTones along = On(1, 40f), start = On(1, 12f), hill = On(4, 3f);
            Assert.Greater(at, 0.45f, "ngồi cạnh thác phải nghe rõ thác");
            Assert.Greater(at, along.Stream, "dọc suối nhỏ hơn ở thác");
            Assert.Greater(along.Stream, start.Stream, "càng xuống suối càng rõ");
            Assert.Less(hill.Stream, 0.1f, "lên đỉnh đồi thác chỉ còn vọng rất xa");
            Assert.Greater(hill.Wind, along.Wind * 1.5f, "đỉnh đồi nhiều gió hơn ven suối");
        }

        [Test]
        public void Birch_Wood_Rustles_More_Than_The_Open_Meadow_And_Gusts_Lift_It()
        {
            WalkTones birch = On(1, 84f), meadow = On(0, 36f), gust = On(1, 84f, 0.25f, 1f);
            Assert.AreEqual(WalkZone.Birch, WalkZones.At(1, 84f));
            Assert.AreEqual(WalkZone.Meadow, WalkZones.At(0, 36f));
            Assert.Greater(birch.Leaves, meadow.Leaves * 2f);
            Assert.Greater(gust.Leaves, birch.Leaves * 1.8f);
            Assert.Greater(gust.Wind, birch.Wind);
        }

        [Test]
        public void Pond_Is_Heard_Only_Near_The_Pond()
        {
            WalkNook boat = Map.Nooks[(int)NookAct.LeafBoat];
            Assert.Greater(WalkSoundscape.At(Map, boat.At, WalkZone.Pond, 0.2f, 0f, 0f, 0f).Pond, 0.12f);
            Assert.AreEqual(0f, On(0, 10f).Pond, 1e-4f);
        }

        [Test]
        public void Far_Calls_Belong_To_The_Woods_And_Stop_At_Night_Or_In_Rain()
        {
            WalkTones pine = On(3, 40f);
            Assert.AreEqual(WalkZone.Pine, WalkZones.At(3, 40f));
            Assert.Greater(pine.Dove, 0.5f);
            Assert.Greater(pine.Pecker, 0.3f);
            Assert.AreEqual(0f, On(3, 40f, night: 1f).Dove);
            Assert.AreEqual(0f, On(3, 40f, rain: 1f).Pecker);
        }
    }
}
