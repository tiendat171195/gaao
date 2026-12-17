using System;
using NUnit.Framework;
using PawAI.Battle;

namespace PawAI.Tests
{
    /// <summary>Gesture trận (G60): kéo = chạy, chạm = Vồ / đỡ, vuốt = lướt né, giữ yên = khiên, vẽ ấn = chiêu.</summary>
    public class DuelGestureTests
    {
        // camera 45°: "lên" trên màn = hướng chéo (+X, +Y) trên bãi
        private const float D = 0.70710678f;

        private static DuelGestures Make()
        {
            var g = new DuelGestures();
            g.SetView(D, D);
            g.SetRunes(Shape.V, Shape.Z);
            return g;
        }

        private static DuelGesture Line(DuelGestures g, float x0, float y0, float x1, float y1, float seconds, int steps = 8)
        {
            g.Begin(x0, y0, 0f);
            for (int i = 1; i < steps; i++)
            {
                float k = i / (float)steps;
                g.Move(x0 + (x1 - x0) * k, y0 + (y1 - y0) * k, seconds * k);
            }
            return g.End(x1, y1, seconds);
        }

        /// <summary>Vẽ đúng mẫu ấn (khung size, giữa (cx, cy)) trong seconds giây.</summary>
        private static DuelGesture Draw(DuelGestures g, Shape s, float cx, float cy, float size, float seconds, float wobble = 0f)
        {
            GPoint[] p = RunePath.Even(RunePath.Fitted(s), 40);
            var rnd = new Random(7);
            float W(float v) => v + (wobble > 0f ? ((float)rnd.NextDouble() - 0.5f) * wobble : 0f);
            g.Begin(cx + (p[0].X - 0.5f) * size, cy + (p[0].Y - 0.5f) * size, 0f);
            for (int i = 1; i < p.Length - 1; i++)
                g.Move(W(cx + (p[i].X - 0.5f) * size), W(cy + (p[i].Y - 0.5f) * size), seconds * i / (p.Length - 1));
            GPoint e = p[p.Length - 1];
            return g.End(cx + (e.X - 0.5f) * size, cy + (e.Y - 0.5f) * size, seconds);
        }

        [Test]
        public void QuickTouch_IsTap_Pounce()
        {
            DuelGestures g = Make();
            g.Begin(0.5f, 0.5f, 0f);
            Assert.AreEqual(DuelGesture.Tap, g.End(0.505f, 0.5f, 0.1f));
            Assert.AreEqual(DuelAction.Pounce, g.ActionOf(DuelGesture.Tap));
        }

        [Test]
        public void FastFlick_IsDodge_TowardFlickOnGround()
        {
            DuelGestures g = Make();
            Assert.AreEqual(DuelGesture.Flick, Line(g, 0.5f, 0.3f, 0.5f, 0.5f, 0.12f), "vuốt lên nhanh");
            Assert.AreEqual(DuelAction.Dodge, g.ActionOf(DuelGesture.Flick));
            Assert.Greater(g.FlickX, 0.5f, "lên trên màn = chéo (+X, +Y) trên bãi");
            Assert.Greater(g.FlickY, 0.5f);

            Assert.AreEqual(DuelGesture.Flick, Line(g, 0.5f, 0.5f, 0.5f, 0.3f, 0.12f), "vuốt xuống = lùi");
            Assert.Less(g.FlickX, -0.5f);
            Assert.Less(g.FlickY, -0.5f);
        }

        [Test]
        public void SlowDrag_IsOnlyRunning_AndMovesWhileHeld()
        {
            DuelGestures g = Make();
            g.Begin(0.5f, 0.3f, 0f);
            g.Move(0.5f, 0.45f, 0.4f);
            Assert.Greater(g.MoveX, 0.5f, "kéo lên = chạy chéo tới");
            Assert.Greater(g.MoveY, 0.5f);
            Assert.AreEqual(DuelGesture.Drag, g.End(0.5f, 0.6f, 0.9f));
            Assert.AreEqual(0f, g.MoveX, 1e-5f, "thả tay = đứng yên, tự cào");
            Assert.AreEqual(DuelAction.None, g.ActionOf(DuelGesture.Drag));
        }

        [Test]
        public void HoldingStill_RaisesShieldOnce_WhileHeld()
        {
            DuelGestures g = Make();
            g.Begin(0.5f, 0.5f, 0f);
            Assert.AreEqual(DuelGesture.None, g.Poll(0.2f));
            Assert.Greater(g.Hold01, 0.3f);
            Assert.AreEqual(DuelGesture.Hold, g.Poll(0.5f), "giữ yên đủ lâu = khiên ngay lúc đang giữ");
            Assert.AreEqual(DuelGesture.None, g.Poll(0.8f), "chỉ 1 lần mỗi lần giữ");
            Assert.AreEqual(DuelAction.Defend, g.ActionOf(DuelGesture.Hold));
            Assert.AreEqual(DuelGesture.None, g.End(0.5f, 0.5f, 1f), "nhấc tay sau khi đã bật khiên không ra gì thêm");
        }

        [Test]
        public void DrawingSkillRune_IsSkill_UltimateRune_IsUltimate()
        {
            DuelGestures g = Make();
            Assert.AreEqual(DuelGesture.Rune, Draw(g, Shape.V, 0.5f, 0.5f, 0.25f, 0.6f));
            Assert.AreEqual(Shape.V, g.LastRune);
            Assert.AreEqual(DuelAction.Skill, g.ActionOf(DuelGesture.Rune));
            Assert.Greater(g.LastScore, 0.85f, "vẽ đúng mẫu = điểm cao");
            Assert.AreEqual(0.5f, g.RuneCenterX, 0.05f);

            Assert.AreEqual(DuelGesture.Rune, Draw(g, Shape.Z, 0.4f, 0.6f, 0.25f, 0.7f));
            Assert.AreEqual(Shape.Z, g.LastRune);
            Assert.AreEqual(DuelAction.Ultimate, g.ActionOf(DuelGesture.Rune));
        }

        [Test]
        public void ElementRunes_ComeFromSkillGestures()
        {
            DuelGestures g = Make();
            g.SetRunes(BattleElement.Fire);
            Assert.AreEqual(SkillGestures.Drawn(BattleElement.Fire, 0), g.SkillRune);
            Assert.AreEqual(SkillGestures.Drawn(BattleElement.Fire, 3), g.UltimateRune);
            Assert.AreNotEqual(g.SkillRune, g.UltimateRune);
        }

        [Test]
        public void ForeignShape_IsNotACast()
        {
            DuelGestures g = Make();
            Assert.AreNotEqual(DuelGesture.Rune, Draw(g, Shape.Circle, 0.5f, 0.5f, 0.25f, 0.8f), "hình không phải ấn của bé thì không ra chiêu");
            Assert.AreEqual(DuelAction.None, g.ActionOf(DuelGesture.Drag));
        }

        [Test]
        public void Cancel_DropsStroke()
        {
            DuelGestures g = Make();
            g.Begin(0.5f, 0.5f, 0f);
            g.Move(0.5f, 0.6f, 0.2f);
            g.Cancel();
            Assert.IsFalse(g.Down);
            Assert.AreEqual(0f, g.MoveX, 1e-5f);
        }

        [Test]
        public void RunePath_FittedIsCentred_EvenSpaced_AndHasCorners()
        {
            var p = RunePath.Fitted(Shape.V);
            float minX = 1f, maxX = 0f;
            foreach (GPoint q in p)
            {
                minX = Math.Min(minX, q.X);
                maxX = Math.Max(maxX, q.X);
            }
            Assert.AreEqual(0.5f, (minX + maxX) * 0.5f, 0.02f);
            GPoint[] e = RunePath.Even(p, 21);
            Assert.AreEqual(21, e.Length);
            Assert.AreEqual(1, RunePath.Corners(p).Count, "chữ V có 1 góc gãy");
            Assert.AreEqual(2, RunePath.Corners(RunePath.Fitted(Shape.Z)).Count, "chữ Z có 2 góc gãy");
        }

        [Test]
        public void RuneCoach_ShowsReadyRune_ThenStopsAfterCasts()
        {
            var c = new RuneCoach();
            Assert.AreEqual(Shape.V, c.Want(true, false, Shape.V, Shape.Z, 0.1f, out bool ult));
            Assert.IsFalse(ult);
            Assert.AreEqual(Shape.Z, c.Want(true, true, Shape.V, Shape.Z, 0.1f, out ult), "Tuyệt chiêu đầy thì chỉ Tuyệt chiêu trước");
            Assert.IsTrue(ult);
            c.Cast(Shape.Z);
            c.Cast(Shape.V);
            Assert.AreEqual(Shape.None, c.Want(false, false, Shape.V, Shape.Z, 0.1f, out ult), "vẽ trúng thì ẩn ngay");
            Assert.AreEqual(Shape.None, c.Want(true, true, Shape.V, Shape.Z, 0.1f, out ult), "đã vẽ trúng trong trận thì lần sau không hiện nữa");
            c.Remind(Shape.V);
            Assert.AreEqual(Shape.V, c.Want(true, true, Shape.V, Shape.Z, 0.1f, out ult), "vẽ gần giống thì nhắc lại");
        }
    }
}
