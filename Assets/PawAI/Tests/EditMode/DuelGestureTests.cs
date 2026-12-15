using System;
using NUnit.Framework;
using PawAI.Battle;

namespace PawAI.Tests
{
    /// <summary>Gesture trận 1vs1: kéo = chạy, chạm = Vồ, vuốt tới = chiêu hệ, vuốt lùi = khiên, vẽ vòng = Tuyệt chiêu.</summary>
    public class DuelGestureTests
    {
        // camera 45°: "lên" trên màn = hướng chéo (+X, +Y) trên bãi, đối thủ đứng ở hướng đó
        private const float D = 0.70710678f;

        private static DuelGestures Make()
        {
            var g = new DuelGestures();
            g.SetView(D, D);
            return g;
        }

        private static DuelGesture Stroke(DuelGestures g, float x0, float y0, float x1, float y1, float seconds, int steps = 8)
        {
            g.Begin(x0, y0, 0f);
            for (int i = 1; i < steps; i++)
            {
                float k = i / (float)steps;
                g.Move(x0 + (x1 - x0) * k, y0 + (y1 - y0) * k, seconds * k);
            }
            return g.End(x1, y1, seconds, D, D);
        }

        [Test]
        public void Tap_IsPounce()
        {
            DuelGestures g = Make();
            Assert.AreEqual(DuelGesture.Tap, Stroke(g, 0.5f, 0.5f, 0.505f, 0.5f, 0.1f, 2));
            Assert.AreEqual(DuelAction.Pounce, DuelGestures.ActionOf(DuelGesture.Tap));
        }

        [Test]
        public void FastSwipeUp_TowardOpponent_IsSkill_Down_IsGuard()
        {
            DuelGestures g = Make();
            Assert.AreEqual(DuelGesture.FlickForward, Stroke(g, 0.5f, 0.3f, 0.52f, 0.5f, 0.12f));
            Assert.AreEqual(DuelGesture.FlickBack, Stroke(g, 0.5f, 0.5f, 0.48f, 0.3f, 0.12f));
            Assert.AreEqual(DuelAction.Skill, DuelGestures.ActionOf(DuelGesture.FlickForward));
            Assert.AreEqual(DuelAction.Defend, DuelGestures.ActionOf(DuelGesture.FlickBack));
        }

        [Test]
        public void SlowDrag_IsRunOnly_StickFollowsCameraView()
        {
            DuelGestures g = Make();
            g.Begin(0.5f, 0.5f, 0f);
            g.Move(0.5f, 0.51f, 0.1f);
            Assert.AreEqual(0f, g.MoveX, 1e-6f, "trong vùng chết: đứng yên");
            g.Move(0.5f, 0.7f, 0.5f);   // kéo lên hết cỡ
            Assert.AreEqual(D, g.MoveX, 1e-3f, "kéo lên = đi theo hướng camera nhìn (chéo)");
            Assert.AreEqual(D, g.MoveY, 1e-3f);
            g.Move(0.7f, 0.5f, 0.8f);   // kéo sang phải
            Assert.Greater(g.MoveX, 0f);
            Assert.Less(g.MoveY, 0f, "phải màn = chéo xuống trên bãi");
            Assert.AreEqual(DuelGesture.Drag, g.End(0.7f, 0.5f, 1.2f, D, D));
            Assert.AreEqual(0f, g.MoveX);
            Assert.AreEqual(DuelAction.None, DuelGestures.ActionOf(DuelGesture.Drag));
        }

        [Test]
        public void Circle_IsUltimate_AndStopsRunningWhileDrawing()
        {
            DuelGestures g = Make();
            g.Begin(0.6f, 0.5f, 0f);
            bool stopped = false;
            for (int i = 1; i <= 36; i++)
            {
                double a = i / 36.0 * Math.PI * 2.0 * 1.05;
                g.Move(0.5f + 0.1f * (float)Math.Cos(a), 0.5f + 0.1f * (float)Math.Sin(a), i * 0.02f);
                if (g.Drawing && g.MoveX == 0f && g.MoveY == 0f) stopped = true;
            }
            Assert.IsTrue(stopped, "đang vẽ vòng: bé đứng lại");
            Assert.AreEqual(1f, g.Circle01, 1e-3f);
            Assert.AreEqual(DuelGesture.Circle, g.End(0.6f, 0.5f, 0.75f, D, D));
            Assert.AreEqual(DuelAction.Ultimate, DuelGestures.ActionOf(DuelGesture.Circle));
        }

        [Test]
        public void HalfCircle_IsNotUltimate()
        {
            DuelGestures g = Make();
            g.Begin(0.6f, 0.5f, 0f);
            for (int i = 1; i <= 18; i++)
            {
                double a = i / 36.0 * Math.PI * 2.0;
                g.Move(0.5f + 0.1f * (float)Math.Cos(a), 0.5f + 0.1f * (float)Math.Sin(a), i * 0.05f);
            }
            Assert.AreNotEqual(DuelGesture.Circle, g.End(0.4f, 0.5f, 0.95f, D, D));
        }

        [Test]
        public void SlowLongSwipe_IsDragNotSkill()
        {
            DuelGestures g = Make();
            Assert.AreEqual(DuelGesture.Drag, Stroke(g, 0.5f, 0.3f, 0.5f, 0.5f, 0.9f));
        }

        [Test]
        public void FlickDirection_ComparedToOpponentDirection_NotScreenUp()
        {
            // đối thủ đang ở sau lưng (hướng ngược camera): vuốt lên màn = vuốt lùi
            DuelGestures g = Make();
            g.Begin(0.5f, 0.3f, 0f);
            g.Move(0.5f, 0.4f, 0.06f);
            Assert.AreEqual(DuelGesture.FlickBack, g.End(0.5f, 0.5f, 0.12f, -D, -D));
        }

        [Test]
        public void Cancel_StopsRunning_NoGesture()
        {
            DuelGestures g = Make();
            g.Begin(0.5f, 0.5f, 0f);
            g.Move(0.5f, 0.7f, 0.3f);
            g.Cancel();
            Assert.IsFalse(g.Down);
            Assert.AreEqual(0f, g.MoveY);
            Assert.AreEqual(DuelGesture.None, g.End(0.5f, 0.7f, 0.4f, D, D));
        }
    }
}
