using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Leo tháp (G53): độ khó tăng đều — chỉ số / tay nghề không tụt trong 1 giai đoạn, boss là bậc nhảy, bé chuẩn qua được tầng đầu, khó ở đỉnh.</summary>
    public class TowerCurveTests
    {
        [SetUp]
        public void SetUp() => TowerBook.Rebuild();

        private static float Strength(TowerFloor f) => f.StatFactor * f.StatFactor * f.HpFactor;   // công × thủ × máu (đúng hướng, đủ để so)

        [Test]
        public void WithinAStage_NormalFloorsNeverGetEasier()
        {
            var last = new Dictionary<EvolutionStage, TowerFloor>();
            foreach (TowerFloor f in TowerBook.Floors)
            {
                if (f.Kind != TowerFloorKind.Normal || f.CounterPick) continue;
                if (last.TryGetValue(f.Stage, out TowerFloor p) && p.InBlock <= f.InBlock)
                {
                    Assert.GreaterOrEqual(f.StatFactor, p.StatFactor - 1e-4f, $"tầng {f.Number} dễ hơn tầng {p.Number}");
                    Assert.GreaterOrEqual(f.BotSkill, p.BotSkill - 1e-4f, $"bot tầng {f.Number} kém hơn tầng {p.Number}");
                }
                last[f.Stage] = f;
            }
        }

        [Test]
        public void BotSkill_RisesAcrossStages_BossesAboveTheirBlock()
        {
            for (int b = 0; b < 10; b++)
            {
                TowerFloor boss = TowerBook.Get(b * 10 + 10);
                for (int k = 1; k <= 9; k++)
                {
                    TowerFloor f = TowerBook.Get(b * 10 + k);
                    if (f.Stage == boss.Stage) Assert.GreaterOrEqual(boss.BotSkill, f.BotSkill - 1e-4f, $"boss tầng {boss.Number} không kém tầng {f.Number}");
                }
                Assert.GreaterOrEqual(Strength(boss), Strength(TowerBook.Get(b * 10 + 1)) * 0.95f, $"boss tầng {boss.Number} đủ trâu");
            }
            Assert.Less(TowerBook.Get(1).BotSkill, TowerBook.Get(100).BotSkill);
        }

        [Test]
        public void BossPower_RisesBlockByBlock()
        {
            var c = new StatsConfig();
            float prev = 0f;
            for (int b = 0; b < 10; b++)
            {
                TowerFloor boss = TowerBook.Get(b * 10 + 10);
                float p = TowerService.FoeStatsFor(boss, c).Power;
                Assert.Greater(p, prev, $"boss khối {b + 1} mạnh hơn boss khối trước");
                prev = p;
            }
        }

        /// <summary>Số trận bé chuẩn (đúng giai đoạn, xoay 5 hệ), tay nghề vừa 0,6, thắng trong `n` trận. Seed cố định nên lần nào chạy cũng ra đúng số đó.</summary>
        private static int Wins(int floor, int n)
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

        [Test]
        public void ReferencePet_ClearsFirstFloor_StrugglesAtTheTop()
        {
            int first = Wins(1, 10), top = Wins(100, 10);
            Assert.GreaterOrEqual(first, 8, "bé chuẩn tay nghề vừa qua tầng 1 dễ dàng");
            Assert.Less(top, first, "đỉnh tháp khó hơn chân tháp");
            Assert.Greater(top, 0, "boss cuối vẫn đánh được");
        }

        /// <summary>
        /// Không tầng nào thành bức tường (22/12/2026: đối thủ biết đánh trả làm tầng 15, 16, 19, 39 tụt còn 11–23 % thắng).
        /// Đo kỹ hơn bằng Tools/TowerBalance; ở đây chỉ canh ngưỡng: tầng thường từ 1/4 số trận, trùm từ 1/12.
        /// </summary>
        [Test]
        public void NoFloorIsAWall_ForTheReferencePet()
        {
            const int n = 40;
            var walls = new List<string>();
            foreach (TowerFloor f in TowerBook.Floors)
            {
                if (f.Monster && !f.Boss && !f.Elite) continue;   // quái thường luôn dễ hơn
                int w = Wins(f.Number, n), need = f.Boss ? n / 12 : n / 4;
                if (w < need) walls.Add($"tầng {f.Number} ({f.FoeName}): thắng {w}/{n}, cần {need}");
            }
            Assert.IsEmpty(walls, string.Join("; ", walls));
        }
    }
}
