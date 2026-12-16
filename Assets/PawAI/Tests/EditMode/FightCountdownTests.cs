using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Battle;

namespace PawAI.Tests
{
    /// <summary>Đếm ngược đầu trận (Dat 16/12): giới thiệu xong mới 3 · 2 · 1 · "ĐÁNH!", trận chỉ chạy sau "ĐÁNH!".</summary>
    public class FightCountdownTests
    {
        private static List<int> Run(FightCountdown c, float dt, float seconds)
        {
            var beats = new List<int>();
            for (float t = 0f; t < seconds; t += dt)
            {
                int b = c.Tick(dt);
                if (b >= 0) beats.Add(b);
            }
            return beats;
        }

        [Test]
        public void BeatsInOrderAfterIntro()
        {
            var c = new FightCountdown(2.2f, 0.75f);
            Assert.That(Run(c, 1f / 60f, 6f), Is.EqualTo(new[] { 3, 2, 1, 0 }));
            Assert.That(c.Done, Is.True);
        }

        [Test]
        public void NothingDuringIntroAndNotDone()
        {
            var c = new FightCountdown(2.2f, 0.75f);
            Assert.That(Run(c, 0.1f, 2.1f), Is.Empty);
            Assert.That(c.InIntro, Is.True);
            Assert.That(c.Done, Is.False);
            Assert.That(c.Number, Is.EqualTo(0));
        }

        [Test]
        public void NotDoneUntilAllThreeBeatsPass()
        {
            var c = new FightCountdown(1f, 0.5f);
            c.Tick(1.01f);
            Assert.That(c.Number, Is.EqualTo(3));
            c.Tick(0.5f);
            Assert.That(c.Number, Is.EqualTo(2));
            c.Tick(0.5f);
            Assert.That(c.Number, Is.EqualTo(1));
            Assert.That(c.Done, Is.False);
            Assert.That(c.Tick(0.5f), Is.EqualTo(0));
            Assert.That(c.Done, Is.True);
        }

        [Test]
        public void GoIsReportedOnceOnly()
        {
            var c = new FightCountdown(0.5f, 0.2f);
            Assert.That(Run(c, 0.05f, 3f), Has.Exactly(1).EqualTo(0));
            Assert.That(c.Tick(1f), Is.EqualTo(-1));
        }

        [Test]
        public void BigFrameJumpStillSaysGo()
        {
            var c = new FightCountdown(2.2f);
            Assert.That(c.Tick(10f), Is.EqualTo(0));
            Assert.That(c.Done, Is.True);
        }

        [Test]
        public void SkipGoesStraightToGo()
        {
            var c = new FightCountdown(2.2f);
            c.Skip();
            Assert.That(c.Done, Is.True);
            Assert.That(c.Tick(0f), Is.EqualTo(0));
        }

        [Test]
        public void NoIntroStartsAtThree()
        {
            var c = new FightCountdown(0f, 0.75f);
            Assert.That(c.Tick(0.01f), Is.EqualTo(3));
        }
    }
}
