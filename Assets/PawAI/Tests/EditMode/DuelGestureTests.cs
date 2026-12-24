using System;
using NUnit.Framework;
using PawAI.Battle;

namespace PawAI.Tests
{
    /// <summary>Gesture Săn quái (G60: kéo = chạy, chạm = Vồ / đỡ, vuốt = lướt né, giữ yên = khiên, vẽ ấn = chiêu) và trận 1vs1 / Leo tháp (G69: chỉ vuốt né + vẽ 4 ấn).</summary>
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

        // ------------------------------------------------------------------ G69: 1vs1 / Leo tháp

        private static readonly BattleElement[] Kits = { BattleElement.None, BattleElement.Fire, BattleElement.Water, BattleElement.Light, BattleElement.Steel, BattleElement.Shadow };

        private static DuelGestures Duel(BattleElement e)
        {
            DuelGestures g = DuelGestures.ForDuel();
            g.SetView(D, D);
            g.SetRunes(e);
            return g;
        }

        [Test]
        public void Duel_TapHoldAndDrag_DoNothing()
        {
            DuelGestures g = Duel(BattleElement.Fire);
            g.Begin(0.5f, 0.5f, 0f);
            Assert.AreEqual(DuelAction.None, g.ActionOf(g.End(0.505f, 0.5f, 0.1f)), "chạm: bé tự đánh rồi, không ra gì");

            g.Begin(0.5f, 0.5f, 0f);
            Assert.AreEqual(DuelGesture.None, g.Poll(0.8f), "giữ yên không bật khiên");
            Assert.AreEqual(0f, g.Hold01, 1e-5f, "không vẽ vòng giữ tay");
            Assert.AreEqual(DuelAction.None, g.ActionOf(g.End(0.5f, 0.5f, 1.2f)));

            g.Begin(0.5f, 0.3f, 0f);
            g.Move(0.5f, 0.45f, 0.5f);
            Assert.AreEqual(0f, Math.Abs(g.MoveX) + Math.Abs(g.MoveY), 1e-5f, "kéo không điều khiển bé chạy");
            Assert.AreEqual(DuelAction.None, g.ActionOf(g.End(0.5f, 0.6f, 1.4f)), "kéo chậm không ra gì");
        }

        [Test]
        public void Duel_SwipeAnyDirection_IsADodge_NeverARune()
        {
            foreach (BattleElement e in Kits)
                for (int k = 0; k < 16; k++)
                {
                    DuelGestures g = Duel(e);
                    double a = k * Math.PI / 8.0;
                    float x = (float)Math.Cos(a) * 0.18f, y = (float)Math.Sin(a) * 0.18f;
                    Assert.AreEqual(DuelGesture.Flick, Line(g, 0.5f, 0.5f, 0.5f + x, 0.5f + y, 0.14f), e + " hướng " + k * 22.5f);
                    Assert.AreEqual(DuelAction.Dodge, g.ActionOf(DuelGesture.Flick));
                    Assert.AreEqual(1f, (float)Math.Sqrt(g.FlickX * g.FlickX + g.FlickY * g.FlickY), 1e-3f);
                }
        }

        [Test]
        public void Duel_FourShapes_AreDistinct_AndReadEvenWhenDrawnFastAndShaky()
        {
            foreach (BattleElement e in Kits)
            {
                DuelGestures g = Duel(e);
                Shape[] shapes = { g.PounceRune, g.SkillRune, g.GuardRune, g.UltimateRune };
                DuelAction[] acts = { DuelAction.Pounce, DuelAction.Skill, DuelAction.Defend, DuelAction.Ultimate };
                for (int i = 0; i < 4; i++)
                {
                    for (int j = i + 1; j < 4; j++) Assert.AreNotEqual(shapes[i], shapes[j], e + ": 4 ấn phải khác nhau");
                    foreach (float seconds in new[] { 0.3f, 0.6f, 1.1f })
                        foreach (float wobble in new[] { 0f, 0.02f })
                        {
                            Assert.AreEqual(DuelGesture.Rune, Draw(g, shapes[i], 0.5f, 0.45f, 0.25f, seconds, wobble), e + " " + shapes[i] + " vẽ " + seconds + "s");
                            Assert.AreEqual(acts[i], g.ActionOf(DuelGesture.Rune), e + " " + shapes[i] + " rung " + wobble);
                        }
                }
            }
        }

        [Test]
        public void Duel_LockedMove_IsNotRecognised()
        {
            DuelGestures g = Duel(BattleElement.Fire);
            Shape skill = g.SkillRune;
            g.Lock(true, true, true);   // Baby: chỉ có Vồ
            Draw(g, skill, 0.5f, 0.5f, 0.25f, 0.5f);
            Assert.AreNotEqual(DuelAction.Skill, g.ActionOf(skill), "chưa mở thì vẽ không ra chiêu");
            Assert.AreEqual(DuelGesture.Rune, Draw(g, g.PounceRune, 0.5f, 0.5f, 0.25f, 0.5f));
            Assert.AreEqual(DuelAction.Pounce, g.ActionOf(DuelGesture.Rune));
        }

        [Test]
        public void DuelCoach_ShowsEachShapeOnce_InOrder_AndHidesWhenLearnt()
        {
            var c = new RuneCoach();
            var runes = new[] { Shape.Z, Shape.V, Shape.Circle, Shape.Star };
            var ready = new[] { true, true, false, false };
            Assert.AreEqual(0, c.Want(runes, ready, 0.1f));
            c.Learn(Shape.Z);
            Assert.AreEqual(1, c.Want(runes, ready, 0.1f), "thuộc hình đầu thì tới hình kế");
            for (int i = 0; i < 40; i++) c.Want(runes, ready, 0.1f);
            Assert.AreEqual(-1, c.Want(runes, ready, 0.1f), "mỗi hình chỉ tự hiện 1 lần mỗi trận, không che màn mãi");

            var known = new RuneCoach();
            known.Know(Shape.Z);
            known.Know(Shape.V);
            Assert.AreEqual(-1, known.Want(runes, ready, 0.1f), "đã thuộc từ trận trước thì không hiện");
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
