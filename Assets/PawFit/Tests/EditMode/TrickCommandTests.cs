using NUnit.Framework;
using PawFit.Garden;
using PawFit.Pet;

namespace PawFit.Tests
{
    /// <summary>Ra lệnh trò bằng vuốt trong vườn (Phase 15.2): khớp đủ chuỗi là làm, chuỗi lạ thì bé ngơ ngác, trò chưa thuộc thì nói rõ.</summary>
    public class TrickCommandTests
    {
        [Test]
        public void FullSequence_Matches_PrefixWaits()
        {
            var cmd = new TrickCommand(new[] { TrickKind.Sit, TrickKind.Spin });
            Assert.AreEqual(CommandStep.Waiting, cmd.Feed(TrickArrow.Left), "← là đầu của Xoay vòng");
            Assert.AreEqual(CommandStep.Waiting, cmd.Feed(TrickArrow.Up));
            Assert.AreEqual("← ↑", cmd.Text());
            Assert.AreEqual(CommandStep.Match, cmd.Feed(TrickArrow.Right));
            Assert.AreEqual(TrickKind.Spin, cmd.Matched);
        }

        [Test]
        public void UnknownOrNotLearned()
        {
            var cmd = new TrickCommand(new[] { TrickKind.Sit });
            Assert.AreEqual(CommandStep.Unknown, cmd.Feed(TrickArrow.Right), "chỉ thuộc Ngồi (↓↓↓): → là lệnh lạ");
            cmd = new TrickCommand(new[] { TrickKind.Sit });
            cmd.Feed(TrickArrow.Left);   // ← ↑ → = Xoay vòng, bé chưa thuộc
            Assert.AreEqual(CommandStep.Unknown, cmd.Feed(TrickArrow.Up), "chưa thuộc trò nào bắt đầu bằng ← ↑");
            cmd = new TrickCommand(new TrickKind[0]);
            cmd.Feed(TrickArrow.Down);
            cmd.Feed(TrickArrow.Down);
            Assert.AreEqual(CommandStep.NotLearned, cmd.Feed(TrickArrow.Down), "↓↓↓ = Ngồi nhưng bé chưa thuộc: nói rõ");
            Assert.AreEqual(TrickKind.Sit, cmd.Matched);
        }

        [Test]
        public void NoTrickIsPrefixOfAnother()
        {
            foreach (TrickDef a in TrickBook.All)
                foreach (TrickDef b in TrickBook.All)
                {
                    if (a == b || a.Arrows.Length > b.Arrows.Length) continue;
                    bool prefix = true;
                    for (int i = 0; i < a.Arrows.Length; i++)
                        if (a.Arrows[i] != b.Arrows[i]) prefix = false;
                    Assert.IsFalse(prefix, a.Name + " là đầu chuỗi của " + b.Name + ": lệnh sẽ làm nhầm trò");
                }
        }
    }
}
