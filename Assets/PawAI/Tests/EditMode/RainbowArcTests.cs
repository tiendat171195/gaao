using System;
using System.Numerics;
using NUnit.Framework;
using PawAI.Garden;
using PawAI.Garden.Scenery;

namespace PawAI.Tests
{
    /// <summary>Cầu vồng đứng yên trong vườn (27/12). Phần vẽ với nhiều mức zoom: Tools/GardenTapTests/RainbowTests.cs.</summary>
    public class RainbowArcTests
    {
        [Test]
        public void Spans_ThePond_InsideTheGarden()
        {
            GardenLayout l = GardenLayout.CreateDefault();
            foreach (float t in new[] { 0f, 1f })
            {
                Vector3 leg = RainbowArc.At(t, 0f, 0f);
                Assert.Greater(leg.X, l.Min.X);
                Assert.Less(leg.X, l.Max.X, "chân không ra ngoài rào");
                Assert.AreEqual(0f, leg.Y, 1e-3f, "chân đứng ngang mặt hồ");
            }
            Assert.Less(RainbowArc.At(1f, 0f, 0f).X, GardenSpots.PondCenter.X - 2.5f, "chân trái ở bờ trái");
            Assert.Greater(RainbowArc.At(0f, 0f, 0f).X, GardenSpots.PondCenter.X + 1.5f);
            Assert.Less(Vector2.Distance(RainbowArc.Foot, GardenSpots.PondCenter), 1f, "bắc ngang giữa hồ");
            Assert.IsFalse(GardenSpots.ArchPost(new Vector2(RainbowArc.At(1f, 0f, 0f).X, RainbowArc.Foot.Y)), "không cắm vào cột vòm hồng");
        }

        [Test]
        public void Top_IsTheHighestPoint()
        {
            float top = RainbowArc.Top(0f).Y;
            Assert.Greater(top, 2f);
            for (int i = 0; i <= 20; i++) Assert.LessOrEqual(RainbowArc.At(i / 20f, 0.5f, 0f).Y, top + 1e-4f);
        }

        [Test]
        public void Legs_AndEdges_FadeOut_MiddleIsFull()
        {
            Assert.AreEqual(0f, RainbowArc.Strength(0f, 0.5f), 1e-4f);
            Assert.AreEqual(0f, RainbowArc.Strength(1f, 0.5f), 1e-4f);
            Assert.AreEqual(0f, RainbowArc.Strength(0.5f, 0f), 1e-4f);
            Assert.AreEqual(0f, RainbowArc.Strength(0.5f, 1f), 1e-4f);
            Assert.AreEqual(1f, RainbowArc.Strength(0.5f, 0.5f), 1e-4f);
        }

        [Test]
        public void Zoom_DoesNotChangeBrightness_ExceptRightAtTheLens()
        {
            for (float d = 3f; d < 40f; d += 1f) Assert.AreEqual(1f, RainbowArc.Near(d), 1e-4f);
            Assert.AreEqual(0f, RainbowArc.Near(1f), 1e-4f);
        }

        [Test]
        public void Red_Outside_Violet_Inside()
        {
            Vector3 red = RainbowArc.Hue(0f), violet = RainbowArc.Hue(1f), green = RainbowArc.Hue(0.5f);
            Assert.Greater(red.X, red.Z * 2f);
            Assert.Greater(violet.Z, violet.Y * 2f);
            Assert.Greater(green.Y, Math.Max(green.X, green.Z));
        }
    }
}
