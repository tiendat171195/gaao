using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Battle;

namespace PawAI.Tests
{
    /// <summary>G72 — kịch bản hoạt cảnh cận mặt của Săn quái.</summary>
    public class HuntCineTests
    {
        private static readonly CueKind[] AllCues = { CueKind.Open, CueKind.Glint, CueKind.Act, CueKind.Burst, CueKind.Release, CueKind.End };

        private static List<CueKind> Play(HuntCine c, float dt, float seconds)
        {
            var cues = new List<CueKind>();
            for (float t = 0f; t < seconds; t += dt) c.Tick(dt, cues);
            return cues;
        }

        [Test]
        public void EveryCue_ComesOnce_InOrder([Values] CineKind kind, [Values(true, false)] bool brief, [Values(1f / 120f, 1f / 30f, 0.05f, 5f)] float dt)
        {
            var c = new HuntCine(kind, brief);
            CollectionAssert.AreEqual(AllCues, Play(c, dt, 6f));
            Assert.IsTrue(c.Done);
            Assert.IsFalse(c.Frozen);
        }

        [Test]
        public void Brief_IsShorter_AndBothStayShortEnoughForAFight([Values] CineKind kind)
        {
            var full = new HuntCine(kind, false);
            var brief = new HuntCine(kind, true);
            Assert.Less(brief.Release, full.Release * 0.6f);
            Assert.LessOrEqual(full.Release, 1.2f, "đứng hình quá lâu là đứt nhịp (góp ý G74)");
            Assert.LessOrEqual(brief.Release, 0.6f);
            foreach (HuntCine c in new[] { full, brief })
            {
                Assert.Less(c.Cut, c.BurstAt);
                Assert.Less(c.BurstAt, c.End - 0.4f, "tên chiêu phải kịp đọc");
                Assert.Less(c.Release, c.End);
            }
        }

        [Test]
        public void Skip_OnlyAfterAMoment_JumpsToTheBlast_NeverLosesIt([Values] CineKind kind)
        {
            var c = new HuntCine(kind, false);
            var cues = new List<CueKind>();
            c.Tick(0.1f, cues);
            Assert.IsFalse(c.Skip(), "vừa mở cảnh, tay còn đang vẽ dở");
            c.Tick(0.1f, cues);
            Assert.IsTrue(c.Skip());
            Assert.IsFalse(c.Frozen);
            Assert.IsFalse(c.Skip(), "đã về bãi thì không còn gì để bỏ qua");
            cues.Clear();
            for (int i = 0; i < 60; i++) c.Tick(1f / 30f, cues);
            CollectionAssert.AreEqual(new[] { CueKind.Release, CueKind.End }, cues, "chiêu vẫn nổ đúng 1 lần");
        }

        [Test]
        public void Levels_StayInRange_AndEndClean([Values] CineKind kind, [Values(true, false)] bool brief)
        {
            var c = new HuntCine(kind, brief);
            var cues = new List<CueKind>();
            float home = 0f;
            while (!c.Done)
            {
                c.Tick(1f / 60f, cues);
                foreach (float v in new[] { c.Bars, c.Home, c.Flash, c.Title, c.Burst01, c.Glint01 })
                {
                    Assert.GreaterOrEqual(v, 0f);
                    Assert.LessOrEqual(v, 1.0001f);
                }
                Assert.GreaterOrEqual(c.Home, home, "máy về góc chơi 1 chiều, không giật lui");
                home = c.Home;
                CineView w = c.View;
                Assert.That(w.Wide, Is.InRange(1.5f, 9f));
                Assert.That(w.Fov, Is.InRange(25f, 60f));
            }
            Assert.AreEqual(1f, c.Home, 1e-3f);
            Assert.AreEqual(0f, c.Bars, 1e-3f);
            Assert.AreEqual(0f, c.Flash, 1e-3f);
            Assert.AreEqual(0f, c.Title, 1e-3f);
        }

        [Test]
        public void Camera_GlidesWithinAShot_JumpsOnlyAtTheCut([Values] CineKind kind)
        {
            var c = new HuntCine(kind, false);
            var cues = new List<CueKind>();
            CineView was = c.View;
            bool eyes = c.OnEyes;
            while (c.Frozen)
            {
                c.Tick(1f / 60f, cues);
                CineView now = c.View;
                if (eyes == c.OnEyes) Assert.Less(System.Math.Abs(now.Around - was.Around), 7f, "giây " + c.Time);
                was = now;
                eyes = c.OnEyes;
            }
            Assert.Less(was.Wide, 3.2f, "sát lúc nổ máy đã lao vào mặt bé");
        }
    }
}
