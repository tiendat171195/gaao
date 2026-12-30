using System.Collections.Generic;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>
    /// Bé chuẩn để đo độ khó của tháp: khỏe, nuôi vừa phải (StatsRules.Normal), đúng giai đoạn của tầng, đúng luật bé thật — Baby / Child / Teen chưa có hệ (G58), từ Adult xoay 5 hệ kèm
    /// chỉ số theo dạng. (22/12/2026: trước đó Child / Teen cũng xoay 5 hệ nên tầng 6–45 đo ra dễ hơn trận thật cả 30 điểm.)
    /// Dùng chung cho test và Tools/TowerBalance; mỗi tầng chỉ đánh 1 lần rồi nhớ cho các test khác.
    /// </summary>
    public static class TowerReference
    {
        public const int Fights = 40;

        /// <summary>Tay nghề của bot cầm bé chuẩn.</summary>
        public const float Skill = 0.6f;

        private static readonly StatsConfig Stats = new StatsConfig();
        private static readonly Dictionary<int, int> Cache = new Dictionary<int, int>();

        public static BattleElement ElementFor(TowerFloor f, int i) => f.Stage >= EvolutionStage.Adult ? (BattleElement)(i % 5 + 1) : BattleElement.None;

        /// <summary>G96: bé chuẩn mang 6 chiêu cỡ thường học được ở tuổi đó.</summary>
        public static BattleKit Kit(BattleElement e, int stage)
        {
            var k = new BattleKit(e, stage, (int)Species.Cat, 0);
            return k.WithMoves(SkillBook.Safe(0, k));
        }

        /// <summary>Trận thứ `i` của bé chuẩn ở tầng này.</summary>
        /// <param name="trained">Điểm tập của bé (âm = mức nuôi vừa phải của giai đoạn), `tonic` = số bí ngô đã ăn.</param>
        public static TowerFight Build(TowerFloor f, int i, ulong seed, TowerConfig tc = null, float trained = -1f, int tonic = 0)
        {
            BattleElement e = ElementFor(f, i);
            HunterStats me = HunterStats.From(trained < 0f ? StatsRules.Normal(f.Stage, (AdultForm)(int)e, Stats)
                                                           : StatsRules.Compute(f.Stage, (AdultForm)(int)e, 1f, Stats, tonic, trained));
            return TowerFights.Build(f, me, Kit(e, (int)f.Stage), TowerService.FoeStatsFor(f, Stats), seed, null, tc);
        }

        /// <summary>Hạt giống trận thứ `i` ở tầng `floor` (test và Tools dùng chung nên ra cùng con số).</summary>
        public static ulong Seed(int floor, int i) => (ulong)(floor * 1000 + i + 1);

        /// <summary>Bot tay nghề `skill` cầm bé chuẩn đánh trận thứ `i` ở tầng `floor`: đánh tới hết trận.</summary>
        public static DuelSimulation Play(int floor, int i, float skill = Skill, TowerConfig tc = null, float trained = -1f, int tonic = 0)
        {
            ulong seed = Seed(floor, i);
            TowerFight t = Build(TowerBook.Get(floor), i, seed, tc, trained, tonic);
            var bot = new BotController(skill, seed * 3 + 1);
            DuelSimulation s = t.Sim;
            while (!s.IsOver)
            {
                s.Apply(0, bot.Think(s, 0));
                s.Apply(1, t.Foe.Think(s, 1));
                s.Step();
            }
            return s;
        }

        /// <summary>Số trận thắng trong 40 trận ở tầng `floor`. Seed cố định nên lần nào chạy cũng ra đúng số đó.</summary>
        public static int Wins(int floor)
        {
            if (!Cache.TryGetValue(floor, out int w)) Cache[floor] = w = Fight(floor, Fights);
            return w;
        }

        public static int Fight(int floor, int n)
        {
            int w = 0;
            for (int i = 0; i < n; i++)
                if (Play(floor, i).Outcome == BattleOutcome.Win0) w++;
            return w;
        }
    }
}
