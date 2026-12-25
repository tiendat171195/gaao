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
            var t = new HuntTutorial("Cầu lửa");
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
            var t = new HuntTutorial(null);
            int changes = 0;
            for (int i = 0; i < 2000 && !t.Done; i++)
            {
                if (t.Changed) { changes++; t.AckChanged(); }
                t.Tick(0.05f);
            }
            Assert.IsTrue(t.Done, "không làm gì vẫn tự qua hết");
            Assert.AreEqual(5, changes, "5 mẹo, mỗi mẹo hiện 1 lần");
        }

        [Test]
        public void Tutorial_TextsAreShort()
        {
            var t = new HuntTutorial("Phun Lửa Rồng");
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
        public void Water_NotFarAboveOtherElements_InChapters2And3()
        {
            float water = HpLeft(BattleElement.Water);
            float best = 0f;
            foreach (BattleElement e in new[] { BattleElement.Fire, BattleElement.Light, BattleElement.Steel, BattleElement.Shadow })
                best = Math.Max(best, HpLeft(e));
            TestContext.WriteLine("Nước " + water.ToString("0.00") + " · hệ khác cao nhất " + best.ToString("0.00"));
            Assert.LessOrEqual(water, best + 0.05f);   // trước khi chỉnh: Nước 0,82 · hệ khác cao nhất 0,74
        }

        /// <summary>Máu còn lại trung bình (0..1, thua = 0) ở 2-6, 3-4, 3-6 với bot tay nghề khá, đúng như Tools/HuntBalance.</summary>
        private static float HpLeft(BattleElement element)
        {
            var cfg = GameConfig.CreateDefault();
            var adv = new AdventureConfig();
            int[][] stages = { new[] { 1, 6 }, new[] { 2, 4 }, new[] { 2, 6 } };
            const int runs = 8;
            float sum = 0f;
            int n = 0;
            foreach (int[] rs in stages)
            {
                int r = rs[0], num = rs[1];
                EvolutionStage stage = adv.ChapterStages[r][num - 1];
                int ps = (int)stage;
                AdultForm form = ps >= 3 ? (AdultForm)(int)element : AdultForm.None;
                PetStats pet = StatsRules.Compute(stage, form, 1f, cfg.Stats);
                var kit = new BattleKit(element, ps, (int)Species.Cat, 0);
                PetStats m = StatsRules.Compute(stage, AdultForm.None, 1f, cfg.Stats);
                float f = adv.StageFactors[num - 1];
                m.Hp *= f; m.Atk *= f; m.Def *= f; m.Spd *= f;
                HuntPlan plan = HuntPlan.Create(r, num, num == 6, m);
                for (int i = 0; i < runs; i++)
                {
                    var sim = new HuntSimulation(plan, HunterStats.From(pet), (ulong)(1000 + i * 7919 + num * 31 + r * 101), null, kit);
                    if (HuntPathBot.Play(sim, new HuntPathBot(0.5f, (ulong)(77 + i)), out _) == HuntOutcome.Won) sum += sim.ScoreHp01;
                    n++;
                }
            }
            return sum / n;
        }
    }
}
