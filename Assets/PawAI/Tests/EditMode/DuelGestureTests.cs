using System;
using NUnit.Framework;
using PawAI.Battle;

namespace PawAI.Tests
{
    /// <summary>Gesture trận 1vs1 / Leo tháp (G69): vuốt = né, vẽ 1 trong 4 ấn = ra đòn; chạm, giữ, kéo chậm không ra gì.</summary>
    public class DuelGestureTests
    {
        // camera 45°: "lên" trên màn = hướng chéo (+X, +Y) trên bãi
        private const float D = 0.70710678f;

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

        private static readonly BattleElement[] Kits = { BattleElement.None, BattleElement.Fire, BattleElement.Water, BattleElement.Light, BattleElement.Steel, BattleElement.Shadow };

        private static DuelGestures Duel(BattleElement e)
        {
            DuelGestures g = new DuelGestures();
            g.SetView(D, D);
            var kit = new BattleKit(e, 3);
            g.SetMoves(SkillBook.Loadout(0, SkillBook.Everything, kit));
            return g;
        }

        [Test]
        public void TapHoldAndDrag_DoNothing()
        {
            DuelGestures g = Duel(BattleElement.Fire);
            g.Begin(0.5f, 0.5f, 0f);
            Assert.AreEqual(DuelAction.None, g.ActionOf(g.End(0.505f, 0.5f, 0.1f)), "chạm: bé tự đánh rồi, không ra gì");

            g.Begin(0.5f, 0.5f, 0f);
            Assert.AreEqual(DuelAction.None, g.ActionOf(g.End(0.5f, 0.5f, 1.2f)), "giữ yên không bật khiên");

            g.Begin(0.5f, 0.3f, 0f);
            g.Move(0.5f, 0.45f, 0.5f);
            Assert.AreEqual(DuelAction.None, g.ActionOf(g.End(0.5f, 0.6f, 1.4f)), "kéo chậm không ra gì");
        }

        [Test]
        public void Flick_GoesWhereTheFingerGoes_ThroughTheCamera()
        {
            DuelGestures g = Duel(BattleElement.Fire);
            Assert.AreEqual(DuelGesture.Flick, Line(g, 0.5f, 0.3f, 0.5f, 0.5f, 0.12f), "vuốt lên nhanh");
            Assert.AreEqual(DuelAction.Dodge, g.ActionOf(DuelGesture.Flick));
            Assert.Greater(g.FlickX, 0.5f, "lên trên màn = chéo (+X, +Y) trên bãi");
            Assert.Greater(g.FlickY, 0.5f);
            Assert.AreEqual(DuelGesture.Flick, Line(g, 0.5f, 0.5f, 0.5f, 0.3f, 0.12f), "vuốt xuống = lùi");
            Assert.Less(g.FlickX, -0.5f);
            Assert.Less(g.FlickY, -0.5f);
        }

        [Test]
        public void Cancel_DropsStroke()
        {
            DuelGestures g = Duel(BattleElement.Fire);
            g.Begin(0.5f, 0.5f, 0f);
            g.Move(0.5f, 0.6f, 0.2f);
            g.Cancel();
            Assert.IsFalse(g.Down);
            Assert.AreEqual(DuelGesture.None, g.End(0.5f, 0.7f, 0.3f));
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
        public void Duel_SixShapes_AreDistinct_AndReadEvenWhenDrawnFastAndShaky()
        {
            foreach (BattleElement e in Kits)
            {
                DuelGestures g = Duel(e);
                int seen = 0;
                foreach (SkillInfo k in SkillBook.All)
                {
                    DuelAction act = DuelMoves.ActionOf(k.Id);
                    if (g.ShapeOf(act) == Shape.None) continue;
                    seen++;
                    foreach (float seconds in new[] { 0.35f, 0.7f, 1.1f })
                        foreach (float wobble in new[] { 0f, 0.012f })
                        {
                            Assert.AreEqual(DuelGesture.Rune, Draw(g, k.Shape, 0.5f, 0.45f, 0.25f, seconds, wobble), e + " " + k.Shape + " vẽ " + seconds + "s");
                            Assert.AreEqual(act, g.ActionOf(DuelGesture.Rune), e + " " + k.Shape + " rung " + wobble);
                        }
                }
                Assert.AreEqual(SkillBook.LoadoutSize, seen, e + ": mang đủ 6 chiêu");
            }
        }

        [Test]
        public void Duel_MoveNotCarried_IsNotRecognised()
        {
            DuelGestures g = new DuelGestures();
            g.SetView(D, D);
            g.SetMoves(SkillBook.Bit(SkillId.Slam));   // bé mới nở: chỉ có Vồ
            foreach (SkillInfo k in SkillBook.All)
            {
                if (k.Id == SkillId.Slam) continue;
                DuelGesture got = Draw(g, k.Shape, 0.5f, 0.5f, 0.25f, 0.6f);
                Assert.AreEqual(DuelAction.None, g.ActionOf(k.Shape), k.Name);
                if (got == DuelGesture.Rune) Assert.AreEqual(Shape.V, g.LastRune);
            }
            Assert.AreEqual(DuelGesture.Rune, Draw(g, Shape.V, 0.5f, 0.5f, 0.25f, 0.5f));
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
        public void RuneCoach_RemindsAfterANearMiss_HidesWhenDrawnRight()
        {
            var c = new RuneCoach();
            var runes = new[] { Shape.Z, Shape.V, Shape.Circle, Shape.Star };
            var none = new[] { false, false, false, false };
            Assert.AreEqual(-1, c.Want(runes, none, 0.1f));
            c.Remind(Shape.V);
            Assert.AreEqual(1, c.Want(runes, none, 0.1f), "vẽ gần giống thì nhắc lại ấn đó");
            c.Learn(Shape.V);
            Assert.AreEqual(-1, c.Want(runes, none, 0.1f), "vẽ trúng thì ẩn ngay");
        }
    }
}
