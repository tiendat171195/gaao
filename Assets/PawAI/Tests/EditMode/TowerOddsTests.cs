using System;
using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Đánh thử bé chuẩn (khỏe, đúng giai đoạn, xoay 5 hệ, tay nghề vừa 0,6) ở các tầng tháp; mỗi tầng chỉ đánh 1 lần rồi nhớ cho các test khác.</summary>
    internal static class TowerReference
    {
        public const int Fights = 40;
        private static readonly Dictionary<int, int> Cache = new Dictionary<int, int>();

        /// <summary>Số trận thắng trong 40 trận ở tầng `floor`. Seed cố định nên lần nào chạy cũng ra đúng số đó.</summary>
        public static int Wins(int floor)
        {
            if (!Cache.TryGetValue(floor, out int w)) Cache[floor] = w = Fight(floor, Fights);
            return w;
        }

        public static int Fight(int floor, int n)
        {
            var stats = new StatsConfig();
            TowerFloor f = TowerBook.Get(floor);
            int w = 0;
            for (int i = 0; i < n; i++)
            {
                BattleElement e = f.Stage == EvolutionStage.Baby ? BattleElement.None : (BattleElement)(i % 5 + 1);
                AdultForm form = f.Stage >= EvolutionStage.Adult ? (AdultForm)(int)e : AdultForm.None;
                HunterStats me = HunterStats.From(StatsRules.Compute(f.Stage, form, 1f, stats));
                ulong seed = (ulong)(floor * 1000 + i + 1);
                TowerFight t = TowerFights.Build(f, me, new BattleKit(e, (int)f.Stage, (int)Species.Cat, 0), TowerService.FoeStatsFor(f, stats), seed);
                var bot = new BotController(0.6f, seed * 3 + 1);
                DuelSimulation s = t.Sim;
                while (!s.IsOver)
                {
                    s.Apply(0, bot.Think(s, 0));
                    s.Apply(1, t.Foe.Think(s, 1));
                    s.Step();
                }
                if (s.Outcome == BattleOutcome.Win0) w++;
            }
            return w;
        }
    }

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

        [Test]
        public void Bosses_GetHarder_WithinAStage()
        {
            for (int n = 20; n <= TowerConfig.Floors; n += 10)
                if (TowerBook.Get(n).Stage == TowerBook.Get(n - 10).Stage)
                    Assert.Less(TowerOdds.Reference(n), TowerOdds.Reference(n - 10), $"trùm tầng {n} khó hơn trùm tầng {n - 10}");
        }
    }
}
