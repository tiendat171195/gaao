using System;
using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Battle;

namespace PawAI.Tests
{
    /// <summary>
    /// G74 nhận hình vẽ tay: đo bằng nét của ngón tay giả (<see cref="HandDrawn"/>: run, méo, nghiêng, góc bo tròn, móc ở 2 đầu, vẽ xuôi ngược),
    /// không phải bằng hình mẫu. Người chơi góp ý "thỉnh thoảng detect sai": bộ nhận cũ chỉ đúng 7–70% với nét kiểu này.
    /// </summary>
    public class HuntGlyphTests
    {
        private const float Min = 0.07f * 2400f;   // GlyphMin trên màn cao 2400
        private const int N = 300;

        /// <summary>every = máy yếu đọc ngón tay thưa hơn (2 = 30 lần / giây).</summary>
        private static float Right(Shape s, float sloppy, int want, int every = 1)
        {
            var hand = new HandDrawn(11);
            int right = 0;
            for (int i = 0; i < N; i++)
            {
                List<GPoint> p = hand.Draw(s, sloppy);
                if (every > 1)
                {
                    var thin = new List<GPoint>();
                    for (int k = 0; k < p.Count; k++)
                        if (k % every == 0 || k == p.Count - 1) thin.Add(p[k]);
                    p = thin;
                }
                if (HuntGlyph.Read(p, Min, want) == s) right++;
            }
            return right * 100f / N;
        }

        [Test]
        public void SloppyFinger_IsStillUnderstood([Values(Shape.V, Shape.Caret, Shape.Z, Shape.Circle, Shape.Spiral)] Shape s)
        {
            Assert.GreaterOrEqual(Right(s, 0.3f, 0), 99f, "vẽ cẩn thận");
            Assert.GreaterOrEqual(Right(s, 1f, 0), 92f, "vẽ ẩu, chưa có ấn nào chờ");
            Assert.GreaterOrEqual(Right(s, 1f, HuntGlyph.Bit(s)), 96f, "vẽ ẩu, đang có quái chờ hình này");
            Assert.GreaterOrEqual(Right(s, 1f, HuntGlyph.Bit(s), 2), 95f, "máy chỉ chạy 30 hình / giây");
        }

        [Test]
        public void OtherSealWaiting_DoesNotStealTheShape([Values(Shape.V, Shape.Caret, Shape.Z, Shape.Circle, Shape.Spiral)] Shape s,
                                                          [Values(Shape.V, Shape.Caret, Shape.Z, Shape.Circle, Shape.Spiral)] Shape other)
        {
            Assert.GreaterOrEqual(Right(s, 1f, HuntGlyph.Bit(s) | HuntGlyph.Bit(other)), 95f);
        }

        [Test]
        public void PlainSlashes_AreNeverShapes([Values(HandDrawn.Plain.Slash, HandDrawn.Plain.Arc, HandDrawn.Plain.Chain)] HandDrawn.Plain kind)
        {
            var hand = new HandDrawn(5);
            int all = 0, wrong = 0;
            foreach (Shape w in new[] { Shape.None, Shape.V, Shape.Caret, Shape.Z, Shape.Circle, Shape.Spiral })
                for (int i = 0; i < N; i++, all++)
                    if (HuntGlyph.Read(hand.Draw(kind, 1f), Min, w == Shape.None ? 0 : HuntGlyph.Bit(w)) != Shape.None) wrong++;
            Assert.LessOrEqual(wrong * 100f / all, 2f);
        }

        [Test]
        public void TinyOrEmpty_IsNothing()
        {
            Assert.AreEqual(Shape.None, HuntGlyph.Read(new List<GPoint>(), Min));
            Assert.AreEqual(Shape.None, HuntGlyph.Read(new List<GPoint> { new GPoint(3f, 3f), new GPoint(3f, 3f), new GPoint(3f, 3f) }, Min));
            var v = new List<GPoint>();
            for (int i = 0; i <= 10; i++) v.Add(new GPoint(100f + i * 4f, 100f + Math.Abs(i - 5) * 8f));
            Assert.AreEqual(Shape.None, HuntGlyph.Read(v, Min), "quẹt nhỏ xíu không phải hình");
        }

        [Test]
        public void StrokeReadsTheScreen_NotTheSlantedGround()
        {
            var c = new HuntPathConfig();
            var hand = new HandDrawn(3);
            int right = 0;
            for (int i = 0; i < 100; i++)
            {
                var s = new HuntStroke();
                foreach (GPoint p in hand.Draw(Shape.Z, 1f))
                {
                    s.See(p.X / 2400f, p.Y / 2400f);
                    PathPoint g = HandDrawn.Ground(p);
                    s.Add(Math.Max(-5.5f, Math.Min(5.5f, g.X)), Math.Max(-5.5f, Math.Min(5.5f, g.Y)), 3f, c.StrokeMax);   // mép bãi cắt bớt, mực chỉ đủ 3 m
                }
                if (s.Read(c, HuntGlyph.Bit(Shape.Z)) == Shape.Z) right++;
            }
            Assert.GreaterOrEqual(right, 95);
        }
    }
}
