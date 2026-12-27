using System;
using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Battle;

namespace PawAI.Tests
{
    /// <summary>Ra chiêu bằng lá bùa (Dat 25/12): chạm / kéo lên = chọn, nét sáng để lần theo, vẽ tự do vẫn như cũ.</summary>
    public class CardCastTests
    {
        private static readonly Shape[] All = { Shape.V, Shape.Caret, Shape.Z, Shape.Circle, Shape.Spiral, Shape.Star, Shape.Triangle, Shape.Infinity };

        /// <summary>Kéo ngón tay qua các điểm; trả kết quả, stroke = lá bùa có buông ra thành nét vẽ không.</summary>
        private static CardTouch.Result Pull(out bool stroke, params (float x, float y)[] to)
        {
            var c = new CardTouch();
            c.Begin(2, 0.28f, 0.1f, 0f);
            stroke = false;
            float x = 0.28f, y = 0.1f;
            foreach ((float x, float y) p in to)
            {
                for (int i = 1; i <= 12 && !stroke; i++) stroke = c.Move(x + (p.x - x) * i / 12f, y + (p.y - y) * i / 12f);
                x = p.x;
                y = p.y;
            }
            return c.End();
        }

        [Test]
        public void TapOrPullUp_PicksTheCard()
        {
            Assert.AreEqual(CardTouch.Result.Tap, Pull(out _, (0.281f, 0.101f)), "chạm tại chỗ");
            Assert.AreEqual(CardTouch.Result.Tap, Pull(out _, (0.295f, 0.115f)), "tay trượt nhẹ vẫn là chạm");
            Assert.AreEqual(CardTouch.Result.Lift, Pull(out bool s, (0.28f, 0.3f)), "kéo thẳng lên");
            Assert.IsFalse(s);
            Assert.AreEqual(CardTouch.Result.Lift, Pull(out s, (0.29f, 0.18f), (0.33f, 0.28f), (0.4f, 0.36f)), "kéo lên hơi vòng tay");
            Assert.IsFalse(s);
        }

        [Test]
        public void PullUpThenBack_ChangesMind() => Assert.AreEqual(CardTouch.Result.Back, Pull(out _, (0.28f, 0.25f), (0.281f, 0.12f)));

        [Test]
        public void SwipesAndDrawings_ThatStartOnACard_AreNotPulls()
        {
            Pull(out bool stroke, (0.45f, 0.11f));
            Assert.IsTrue(stroke, "vuốt ngang = né / đường chạy");
            Pull(out stroke, (0.28f, 0.02f));
            Assert.IsTrue(stroke, "vuốt xuống");
            Pull(out stroke, (0.35f, 0.26f), (0.42f, 0.1f));
            Assert.IsTrue(stroke, "vẽ ∧ từ trên lá bùa");
        }

        /// <summary>Hình nào vẽ từ trên lá bùa cũng được trả lại đủ điểm để đọc như thường.</summary>
        [Test]
        public void EveryShape_DrawnFromACard_IsHandedBackWhole()
        {
            foreach (Shape s in All)
            {
                var c = new CardTouch();
                GPoint[] p = RunePath.Even(RunePath.Fitted(s), 60);
                float x = 0.28f - p[0].X * 0.2f, y = 0.12f - p[0].Y * 0.2f;
                var g = new List<GPoint>();
                c.Begin(0, x + p[0].X * 0.2f, y + p[0].Y * 0.2f, 0f);
                for (int i = 1; i < p.Length; i++)
                {
                    float fx = x + p[i].X * 0.2f, fy = y + p[i].Y * 0.2f;
                    if (c.Move(fx, fy)) g.AddRange(c.Held);
                    else if (!c.Down) g.Add(new GPoint(fx, fy));
                }
                Assert.IsFalse(c.Down, s + " phải thành nét vẽ");
                Assert.AreEqual(s, GestureMatcher.Best(g, All, out float score), s.ToString());
                Assert.Greater(score, 0.85f, s.ToString());
            }
        }

        /// <summary>Lần theo nét sáng của `s`; part = lần tới đâu rồi nhấc tay, wobble = tay run (so với khung).</summary>
        private static RuneTrace Follow(Shape s, float part = 1f, float wobble = 0f, bool back = false, int steps = 40)
        {
            var t = new RuneTrace();
            Assert.IsTrue(t.Pick(s));
            t.Place(0.3f, 0.5f, 0.2f);
            List<GPoint> path = RunePath.Fitted(s);
            var rnd = new Random(5);
            for (int i = 0; i <= steps; i++)
            {
                float k = part * i / steps;
                GPoint p = RunePath.At(path, back ? 1f - k : k);
                float x = 0.3f + (p.X - 0.5f + ((float)rnd.NextDouble() - 0.5f) * wobble) * 0.2f, y = 0.5f + (p.Y - 0.5f + ((float)rnd.NextDouble() - 0.5f) * wobble) * 0.2f;
                if (i == 0) t.Begin(x, y);
                else t.Move(x, y);
            }
            return t;
        }

        [Test]
        public void TracingTheGuide_CountsAsThatShape()
        {
            foreach (Shape s in All)
            {
                Assert.IsTrue(Follow(s).Done, s + " vẽ đúng");
                Assert.IsTrue(Follow(s, 1f, 0.12f).Done, s + " tay run");
                Assert.IsTrue(Follow(s, 1f, 0f, true).Done, s + " vẽ ngược từ cuối nét");
                Assert.IsTrue(Follow(s, 1f, 0f, false, 14).Done, s + " vẽ nhanh, ít điểm");
            }
        }

        [Test]
        public void HalfATrace_IsTriedNotDone()
        {
            foreach (Shape s in All)
            {
                RuneTrace t = Follow(s, 0.6f);
                Assert.IsFalse(t.Done, s.ToString());
                Assert.IsTrue(t.Tried, s.ToString());
            }
        }

        [Test]
        public void DrawingAnotherShape_DoesNotTrace()
        {
            var t = new RuneTrace();
            t.Pick(Shape.V);
            t.Place(0.3f, 0.5f, 0.2f);
            GPoint[] p = RunePath.Even(RunePath.Fitted(Shape.Circle), 40);
            t.Begin(0.3f + (p[0].X - 0.5f) * 0.2f, 0.5f + (p[0].Y - 0.5f) * 0.2f);
            foreach (GPoint q in p) t.Move(0.3f + (q.X - 0.5f) * 0.2f, 0.5f + (q.Y - 0.5f) * 0.2f);
            Assert.IsFalse(t.Done);
        }

        [Test]
        public void Guide_ClosesByItself_ButNotWhileDrawing_AndTogglesOnSecondTap()
        {
            var t = new RuneTrace();
            t.Pick(Shape.Z);
            Assert.IsFalse(t.Tick(RuneTrace.Seconds * 0.9f));
            t.Begin(0.3f, 0.5f);
            Assert.IsFalse(t.Tick(20f), "đang đặt tay thì không đếm giờ");
            t.Release();
            Assert.IsTrue(t.On);
            Assert.IsTrue(t.Tick(RuneTrace.Seconds + 0.1f), "không đụng tới thì tự tắt");
            Assert.IsFalse(t.On);

            Assert.IsTrue(t.Pick(Shape.Z));
            Assert.IsTrue(t.Pick(Shape.V), "chọn lá khác thì đổi nét");
            Assert.AreEqual(Shape.V, t.Shape);
            Assert.IsFalse(t.Pick(Shape.V), "chạm lại lá đang chọn = thôi");
            Assert.IsFalse(t.On);
        }

        [Test]
        public void Cooldown_OpensOnlyWhenItWillBeReadyInTime()
        {
            Assert.IsTrue(RuneTrace.CanOpen(0f));
            Assert.IsTrue(RuneTrace.CanOpen(1f), "vẽ xong là vừa hồi");
            Assert.IsFalse(RuneTrace.CanOpen(4f));
            Assert.IsFalse(RuneTrace.CanOpen(float.MaxValue), "chưa đủ Nộ");
        }

        private static DuelGesture Draw(DuelGestures g, Shape s, float seconds, float squash = 1f)
        {
            GPoint[] p = RunePath.Even(RunePath.Fitted(s), 40);
            g.Begin(0.3f + (p[0].X - 0.5f) * 0.2f, 0.5f + (p[0].Y - 0.5f) * 0.2f * squash, 0f);
            for (int i = 1; i < p.Length - 1; i++) g.Move(0.3f + (p[i].X - 0.5f) * 0.2f, 0.5f + (p[i].Y - 0.5f) * 0.2f * squash, seconds * i / 39f);
            return g.End(0.3f + (p[39].X - 0.5f) * 0.2f, 0.5f + (p[39].Y - 0.5f) * 0.2f * squash, seconds);
        }

        [Test]
        public void Duel_SlowTrace_StillCasts_FreeDrawingUnchanged()
        {
            var g = new DuelGestures();
            g.SetMoves(SkillBook.Loadout(0, SkillBook.Everything, new BattleKit(BattleElement.Fire, 3)));
            Shape skill = g.ShapeOf(DuelAction.Skill), guard = g.ShapeOf(DuelAction.Defend), pounce = g.ShapeOf(DuelAction.Pounce);
            Assert.AreNotEqual(DuelGesture.Rune, Draw(g, skill, 4f), "vẽ tự do quá chậm: như cũ, không ra đòn");
            g.Picked = skill;
            Assert.AreEqual(DuelGesture.Rune, Draw(g, skill, 4f), "đang theo nét sáng: vẽ chậm vẫn ra");
            Assert.AreEqual(DuelAction.Skill, g.ActionOf(DuelGesture.Rune));
            Assert.GreaterOrEqual(HandPlay.RuneGrade(g.LastScore, new HuntConfig()), 1);

            Assert.AreEqual(DuelGesture.Rune, Draw(g, guard, 0.8f), "chọn lá này mà vẽ rõ hình khác thì ra hình khác");
            Assert.AreEqual(DuelAction.Defend, g.ActionOf(DuelGesture.Rune));

            g.Picked = Shape.None;
            Assert.AreEqual(DuelGesture.Rune, Draw(g, pounce, 0.8f), "không chọn lá nào vẫn vẽ được ngay");
            Assert.AreEqual(DuelAction.Pounce, g.ActionOf(DuelGesture.Rune));
        }

        [Test]
        public void Duel_SwipeStillDodges_WhileAGuideIsOpen()
        {
            var g = new DuelGestures();
            g.SetView(0f, 1f);
            g.SetMoves(SkillBook.Everything);
            g.Picked = g.ShapeOf(DuelAction.Skill);
            g.Begin(0.3f, 0.5f, 0f);
            for (int i = 1; i < 6; i++) g.Move(0.3f + 0.02f * i, 0.5f, 0.02f * i);
            Assert.AreEqual(DuelGesture.Flick, g.End(0.42f, 0.5f, 0.12f));
        }

        [Test]
        public void Hunt_TracedStroke_IsReadAsThePickedShape()
        {
            var path = new HuntPathConfig();
            var s = new HuntStroke();
            for (int i = 0; i < 20; i++)
            {
                s.Add(i * 0.2f, 0f);
                s.See(0.2f + i * 0.01f, 0.5f);
            }
            Assert.AreEqual(Shape.None, s.Read(path), "nét thẳng: đường chạy");
            s.Aim(Shape.V, true);
            Assert.AreEqual(Shape.V, s.Read(path));
            var copy = new HuntStroke();
            copy.CopyFrom(s);
            Assert.AreEqual(Shape.V, copy.Read(path));
            s.Clear();
            Assert.AreEqual(Shape.None, s.Picked, "nét mới không dính lá bùa cũ");
        }
    }
}
