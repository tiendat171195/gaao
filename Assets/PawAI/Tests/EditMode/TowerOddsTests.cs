using System;
using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Leo tháp (G53): nhãn Dễ / Vừa sức / Khó / Rất khó + lực chiến đề nghị trên thẻ tầng khớp tỉ lệ thắng thật.</summary>
    public class TowerOddsTests
    {
        [SetUp]
        public void SetUp() => TowerBook.Rebuild();

        [Test]
        public void Rates_StayCloseToRealFights()
        {
            const string fix = "đổi số của tháp / luật trận thì chạy `Tools/TowerBalance rates` rồi dán bảng mới vào TowerOdds.Rates";
            var off = new List<string>();
            float sum = 0f;
            for (int n = 1; n <= TowerConfig.Floors; n++)
            {
                float real = TowerReference.Wins(n) / (float)TowerReference.Fights, d = real - TowerOdds.Reference(n);
                sum += d;
                if (Math.Abs(d) > 0.27f) off.Add($"tầng {n}: bảng {TowerOdds.Reference(n):0.00}, đánh thử {real:0.00}");
            }
            Assert.IsEmpty(off, fix + " — " + string.Join("; ", off));
            Assert.Less(Math.Abs(sum / TowerConfig.Floors), 0.05f, "cả tháp lệch chung 1 phía: " + fix);
        }

        [Test]
        public void RecommendedPower_IsWhereAFloorBecomesFair()
        {
            for (int n = 1; n <= TowerConfig.Floors; n++)
            {
                float need = TowerOdds.RecommendedRatio(n);
                Assert.LessOrEqual((int)TowerOdds.Difficulty(TowerOdds.Chance(n, need)), (int)AdventureDifficulty.Fair, $"tầng {n}: đủ mức đề nghị");
                Assert.GreaterOrEqual((int)TowerOdds.Difficulty(TowerOdds.Chance(n, need * 0.98f)), (int)AdventureDifficulty.Hard, $"tầng {n}: thiếu mức đề nghị");
                Assert.IsTrue(need > 0.8f && need < 1.15f, $"tầng {n}: đề nghị quanh lực chiến bé cùng giai đoạn, không vọt ({need:0.00})");
            }
        }

        [Test]
        public void OneStageUp_IsEasy_OneStageDown_IsVeryHard()
        {
            var c = new StatsConfig();
            float Power(int stage) => StatsRules.Compute((EvolutionStage)stage, AdultForm.None, 1f, c).Power;
            for (int n = 1; n <= TowerConfig.Floors; n++)
            {
                int st = (int)TowerBook.Get(n).Stage;
                if (st < 4) Assert.AreEqual(AdventureDifficulty.Easy, TowerOdds.Difficulty(TowerOdds.Chance(n, Power(st + 1) / Power(st))), $"tầng {n}, bé hơn 1 giai đoạn");
                if (st > 0) Assert.AreEqual(AdventureDifficulty.VeryHard, TowerOdds.Difficulty(TowerOdds.Chance(n, Power(st - 1) / Power(st))), $"tầng {n}, bé kém 1 giai đoạn");
            }
            Assert.AreEqual(0f, TowerOdds.Chance(1, 0f), "không có bé / lực chiến 0");
        }

        /// <summary>30/12: tập đầy thì tháp dễ hơn hẳn, chưa tập thì khó hơn, và bé tập đầy ở tầng cuối vẫn phải đánh.</summary>
        [Test]
        public void TrainedPet_WinsMore()
        {
            var c = new StatsConfig();
            int none = 0, full = 0, n = 0;
            foreach (int floor in new[] { 35, 45, 65, 75, 95, 99 })
                for (int i = 0; i < 20; i++, n++)
                {
                    if (TowerReference.Play(floor, i, TowerReference.Skill, null, 0f).Outcome == BattleOutcome.Win0) none++;
                    if (TowerReference.Play(floor, i, TowerReference.Skill, null, c.TrainingFull).Outcome == BattleOutcome.Win0) full++;
                }
            TestContext.WriteLine($"chưa tập {none}/{n}, tập đầy {full}/{n}");
            Assert.Greater(full, none + n / 4);
            Assert.Less(full, n, "tay chơi vẫn quyết định");
        }

        [Test]
        public void Bosses_GetHarder_WithinAStage()
        {
            for (int n = 20; n <= TowerConfig.Floors; n += 10)
                if (TowerBook.Get(n).Stage == TowerBook.Get(n - 10).Stage)
                    Assert.IsTrue(TowerOdds.Reference(n) < TowerOdds.Reference(n - 10) || TowerOdds.Reference(n) > 0.95f, $"trùm tầng {n} khó hơn trùm tầng {n - 10}");
        }
    }
}
