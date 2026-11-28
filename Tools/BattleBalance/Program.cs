using System;
using System.Collections.Generic;
using PawFit.Battle;

namespace PawFit.Tools
{
    /// <summary>
    /// Đo nhịp trận bằng bot đấu bot (cùng luật BattleSimulation trong game + máy chủ).
    /// Dùng khi chỉnh số trong BattleConfig / BotConfig: trận ngang sức nên khoảng 25–30 giây, mỗi bên 2–3 Tuyệt chiêu.
    /// </summary>
    public static class Program
    {
        private static void Run(string label, BotLevel a, BotLevel b, FighterStats sa, FighterStats sb, int battles)
        {
            int winsB = 0, ko = 0, ults = 0, hits = 0, maxCombo = 0;
            double time = 0;
            for (ulong seed = 1; seed <= (ulong)battles; seed++)
            {
                var sim = new BattleSimulation(sa, sb, new BattleConfig(), seed);
                var ba = new BattleBot(0, a, seed * 3);
                var bb = new BattleBot(1, b, seed * 5);
                var ev = new List<BattleEvent>();
                while (!sim.IsOver)
                {
                    SwipeResult? x = ba.Think(sim);
                    if (x.HasValue) sim.Submit(0, x.Value, ev);
                    SwipeResult? y = bb.Think(sim);
                    if (y.HasValue) sim.Submit(1, y.Value, ev);
                    sim.Tick(ev);
                }
                if (sim.Outcome == BattleOutcome.Win1) winsB++;
                if (sim.Fighters[0].Hp <= 0f || sim.Fighters[1].Hp <= 0f) ko++;
                time += sim.Time;
                foreach (BattleEvent e in ev)
                {
                    if (e.Kind == BattleEventKind.AttackStarted && e.Move == MoveKind.Ultimate) ults++;
                    if (e.Kind != BattleEventKind.Hit) continue;
                    hits++;
                    maxCombo = Math.Max(maxCombo, e.Combo);
                }
            }
            double n = battles;
            Console.WriteLine($"{label,-22} {a,-6} vs {b,-6}  {time / n,5:0.0} s  KO {100 * ko / n,3:0}%  bên phải thắng {100 * winsB / n,3:0}%  " +
                              $"đòn trúng {hits / n,4:0.0}  Tuyệt chiêu {ults / n,3:0.0}  combo dài nhất {maxCombo}");
        }

        /// <summary>
        /// Phase 11: 5 hệ đấu vòng tròn (cùng giai đoạn, cùng chỉ số gốc + điểm cộng của dạng như trong game), bot Thường đấu bot Thường.
        /// In % thắng của hệ hàng so với hệ cột (mục tiêu: mọi ô 35–65%, mỗi hệ trung bình 45–55%).
        /// </summary>
        private static void Elements(string label, int stage, FighterStats basis, int battles)
        {
            Console.WriteLine();
            Console.WriteLine(label + " · % thắng của hệ hàng khi đấu hệ cột (" + battles + " trận mỗi ô)");
            Console.Write("            ");
            foreach (BattleElement c in ElementSkills.Elements) Console.Write($"{c,8}");
            Console.WriteLine("   trung bình");
            foreach (BattleElement r in ElementSkills.Elements)
            {
                Console.Write($"{r,-12}");
                double sum = 0;
                foreach (BattleElement c in ElementSkills.Elements)
                {
                    int wins = 0, draws = 0;
                    for (ulong seed = 1; seed <= (ulong)battles; seed++)
                    {
                        bool flip = seed % 2 == 0;   // nửa số trận hệ hàng đứng bên 1: triệt lợi thế bên tính trước khi 2 đòn trúng cùng lúc
                        BattleElement e0 = flip ? c : r, e1 = flip ? r : c;
                        var sim = new BattleSimulation(WithForm(basis, e0, stage), WithForm(basis, e1, stage), new BattleConfig(), seed, null, null, 0,
                                                       new BattleKit(e0, stage), new BattleKit(e1, stage));
                        var ba = new BattleBot(0, BotLevel.Normal, seed * 3);
                        var bb = new BattleBot(1, BotLevel.Normal, seed * 5);
                        while (!sim.IsOver)
                        {
                            SwipeResult? x = ba.Think(sim);
                            if (x.HasValue) sim.Submit(0, x.Value);
                            SwipeResult? y = bb.Think(sim);
                            if (y.HasValue) sim.Submit(1, y.Value);
                            sim.Tick();
                        }
                        BattleOutcome mine = flip ? BattleOutcome.Win1 : BattleOutcome.Win0;
                        if (sim.Outcome == mine) wins++;
                        else if (sim.Outcome == BattleOutcome.Draw) draws++;
                    }
                    double pct = 100.0 * (wins + 0.5 * draws) / battles;
                    sum += pct;
                    Console.Write($"{pct,8:0}");
                }
                Console.WriteLine($"   {sum / ElementSkills.Elements.Length,6:0.0}");
            }
        }

        /// <summary>Điểm cộng của dạng Adult (như StatsRules.Compute: +15% ATK / SPD / HP / DEF, Bóng Tối +5% chí mạng).</summary>
        private static FighterStats WithForm(FighterStats s, BattleElement e, int stage)
        {
            if (stage < 3) return s;
            switch (e)
            {
                case BattleElement.Fire: s.Atk *= 1.15f; break;
                case BattleElement.Water: s.Spd *= 1.15f; break;
                case BattleElement.Light: s.Hp *= 1.15f; break;
                case BattleElement.Steel: s.Def *= 1.15f; break;
                case BattleElement.Shadow: s.Crit += 5f; break;
            }
            return s;
        }

        public static void Main(string[] args)
        {
            if (args.Length > 1 && args[1] == "elements")
            {
                int n = args.Length > 0 && int.TryParse(args[0], out int m) ? m : 200;
                Elements("Child (chiêu hệ cấp 1)", 1, new FighterStats(150, 15, 15, 15, 5), n);
                Elements("Teen (+ thế thủ hệ)", 2, new FighterStats(220, 22, 22, 22, 5), n);
                Elements("Adult (chiêu riêng + Tuyệt chiêu)", 3, new FighterStats(320, 32, 32, 32, 5), n);
                Elements("Ultimate (Tuyệt chiêu cấp 2)", 4, new FighterStats(420, 42, 42, 42, 5), n);
                return;
            }
            int battles = args.Length > 0 && int.TryParse(args[0], out int k) ? k : 400;
            var even = new FighterStats(320, 32, 32, 32, 5);
            var adult = new FighterStats(900, 60, 55, 50, 8);
            Console.WriteLine($"Mỗi cặp {battles} trận · máu trong trận ×{new BattleConfig().HpScale}");
            Run("Ngang sức (Child)", BotLevel.Normal, BotLevel.Normal, even, even, battles);
            Run("Ngang sức (Child)", BotLevel.Easy, BotLevel.Normal, even, even, battles);
            Run("Ngang sức (Child)", BotLevel.Easy, BotLevel.Hard, even, even, battles);
            Run("Ngang sức (Adult)", BotLevel.Normal, BotLevel.Hard, adult, adult, battles);
        }
    }
}
