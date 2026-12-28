using System;
using NUnit.Framework;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Hướng dẫn lần đầu vào Săn quái (bong bóng Mẹo, không chặn màn) + cân bằng hệ Nước ở chương 2–3.</summary>
    public class HuntTutorialTests
    {
        [Test]
        public void Tutorial_WaitsForTheRightThing_AndKeepsEachTipLongEnough()
        {
            var t = new HuntTutorial();
            Assert.AreEqual(HuntTutorial.Step.Go, t.Current);
            Assert.IsTrue(t.Changed);
            StringAssert.Contains("Chạm", t.Text);
            t.OnEvent(HuntEventKind.Sweep);   // sai bước: chưa tính
            t.Tick(HuntTutorial.MinSeconds);
            Assert.AreEqual(HuntTutorial.Step.Go, t.Current);
            t.Tick(0.1f);
            t.OnEvent(HuntEventKind.MoveTo);
            t.Tick(0.1f);
            Assert.AreEqual(HuntTutorial.Step.Cut, t.Current);
            t.OnEvent(HuntEventKind.Sweep);
            t.Tick(HuntTutorial.MinSeconds - 0.1f);
            Assert.AreEqual(HuntTutorial.Step.Cut, t.Current, "giữ đủ lâu để kịp đọc");
            t.Skip();
            Assert.IsTrue(t.Done);
            Assert.IsNull(t.Text);
        }

        [Test]
        public void Tutorial_NeverGetsStuck()
        {
            var t = new HuntTutorial();
            int changes = 0;
            for (int i = 0; i < 2000 && !t.Done; i++)
            {
                if (t.Changed) { changes++; t.AckChanged(); }
                t.Tick(0.05f);
            }
            Assert.IsTrue(t.Done, "không làm gì vẫn tự qua hết");
            Assert.AreEqual(4, changes, "4 mẹo, mỗi mẹo hiện 1 lần");
        }

        [Test]
        public void Tutorial_TextsAreShort()
        {
            var t = new HuntTutorial();
            while (!t.Done)
            {
                Assert.LessOrEqual(t.Text.Length, 60, t.Text);
                t.Tick(HuntTutorial.MaxSeconds);
            }
        }

        /// <summary>
        /// Hệ Nước từng quá mạnh ở chương 2–3 (khiên + hồi máu Màn nước, Sóng thần hồi 15% phủ gần hết bãi): thắng Elite / trùm còn ~90% máu
        /// trong khi hệ khác 50–75%. Sau khi chỉnh, máu còn lại của Nước không được vượt hệ mạnh nhất còn lại quá nhiều.
        /// </summary>
        [Test]
        public void Water_NotFarAboveOtherElements_AcrossMaps4To7()
        {
            float water = HpLeft(BattleElement.Water);
            float best = 0f;
            foreach (BattleElement e in new[] { BattleElement.Fire, BattleElement.Light, BattleElement.Steel, BattleElement.Shadow })
                best = Math.Max(best, HpLeft(e));
            TestContext.WriteLine("Nước " + water.ToString("0.00") + " · hệ khác cao nhất " + best.ToString("0.00"));
            Assert.LessOrEqual(water, best + 0.05f);   // trước khi chỉnh: Nước 0,82 · hệ khác cao nhất 0,74
        }

        /// <summary>Máu còn lại trung bình (0..1, thua = 0) ở vài màn map 4 đến 7 với bot tay nghề khá, đúng như Tools/HuntBalance.
        /// 29/12: tay 0,5 lên 0,7 vì từ map 2 quái hết chậm lúc vẽ, tay 0,5 giờ thua nhiều trận nên số đo không còn nói về hệ nữa.</summary>
        private static float HpLeft(BattleElement element)
        {
            int[] stages = { 39, 46, 52, 59, 62 };   // 4-10, 5-7, 6-3, 6-10, 7-3: có map sợ nước (heo, đá) lẫn map kháng nước (chất nhờn)
            const int runs = 10;
            float sum = 0f;
            int n = 0;
            foreach (int at in stages)
            {
                HuntPlan plan = HuntRig.Stage(at, element, out HunterStats pet, out BattleKit kit);
                for (int i = 0; i < runs; i++)
                {
                    var sim = new HuntSimulation(plan, pet, (ulong)(1000 + i * 7919 + at * 31), null, kit);
                    if (HuntPathBot.Play(sim, new HuntPathBot(0.7f, (ulong)(77 + i)), out _) == HuntOutcome.Won) sum += sim.ScoreHp01;
                    n++;
                }
            }
            return sum / n;
        }
    }
}
