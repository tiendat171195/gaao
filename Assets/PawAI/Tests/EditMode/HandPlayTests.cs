using NUnit.Framework;
using PawAI.Battle;

namespace PawAI.Tests
{
    /// <summary>G60 "đánh theo tay" của trận 1vs1 / Leo tháp: hạng nét vẽ ấn, gói lệnh gửi qua mạng. (Lướt né, né chuẩn: DuelSimulationTests; Săn quái: HuntPathTests.)</summary>
    public class HandPlayTests
    {
        [Test]
        public void RuneGrade_ScalesSkillPower()
        {
            HuntConfig c = new HuntConfig();
            Assert.AreEqual(2, HandPlay.RuneGrade(0.95f, c));
            Assert.AreEqual(1, HandPlay.RuneGrade(0.85f, c));
            Assert.AreEqual(0, HandPlay.RuneGrade(0.75f, c));
            Assert.Greater(HandPlay.RunePower(2, c), 1f);
            Assert.AreEqual(1f, HandPlay.RunePower(1, c), 1e-5f);
            Assert.Less(HandPlay.RunePower(0, c), 1f);
            for (int g = 0; g <= 2; g++) Assert.AreEqual(g, HandPlay.GradeOf(HandPlay.GradeByte(g)));
        }

        [Test]
        public void DuelCommand_PacksDodgeDirectionAndRuneGrade()
        {
            DuelCommand r = DuelCommand.Roll(-0.6f, 0.8f);
            DuelCommand r2 = DuelCommand.Unpack(r.Pack());
            Assert.AreEqual(DuelAction.Dodge, r2.Action);
            Assert.AreEqual(-0.6f, r2.X, 0.011f);
            Assert.AreEqual(0.8f, r2.Y, 0.011f);
            Assert.AreEqual(-1, r2.RuneGrade, "lướt không có hạng nét vẽ");

            for (int g = 0; g <= 2; g++)
            {
                DuelCommand d = DuelCommand.Unpack(DuelCommand.Drawn(DuelAction.Ultimate, g).Pack());
                Assert.AreEqual(DuelAction.Ultimate, d.Action);
                Assert.AreEqual(g, d.RuneGrade);
            }
            Assert.AreEqual(-1, DuelCommand.Unpack(DuelCommand.Do(DuelAction.Skill).Pack()).RuneGrade, "bot / nút = không vẽ");
        }
    }
}
