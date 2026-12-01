using System;
using System.Collections.Generic;
using PawFit.Battle;
using PawFit.Pet;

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

        /// <summary>
        /// Phase 19: 12 loài đấu vòng tròn (cùng chỉ số gốc, cùng hệ, biến thể 0), bot Thường đấu bot Thường; hệ số loài + đặc trưng đòn
        /// (nhiều nhát, độc / chảy máu, choáng, mai rùa, chim bay né...) đều tính trong BattleSimulation như trận thật.
        /// Mục tiêu: mỗi loài trung bình 45–55% (rồng huyền thoại ≤ 58%), không ô nào ngoài 30–70%. Trả % thắng trung bình từng loài.
        /// </summary>
        private static double[] SpeciesRound(string label, int stage, BattleElement element, FighterStats basis, int battles, bool print = true, int variant = 0)
        {
            int n = SpeciesCatalog.All.Length;
            var avg = new double[n];
            if (print)
            {
                Console.WriteLine();
                Console.WriteLine(label + " · % thắng của loài hàng khi đấu loài cột (" + battles + " trận mỗi ô)");
                Console.Write("          ");
                foreach (SpeciesDef c in SpeciesCatalog.All) Console.Write($"{Short(c.Id),6}");
                Console.WriteLine("   TB");
            }
            for (int ri = 0; ri < n; ri++)
            {
                SpeciesDef r = SpeciesCatalog.All[ri];
                if (print) Console.Write($"{r.Id,-10}");
                double sum = 0;
                foreach (SpeciesDef c in SpeciesCatalog.All)
                {
                    // mỗi seed đấu 2 trận đổi bên (bot + seed gắn theo bên, không theo loài) => ô (r, c) + ô (c, r) = 100% đúng tuyệt đối
                    int wins = 0, draws = 0, played = 0;
                    for (ulong seed = 1; seed <= (ulong)Math.Max(1, battles / 2); seed++)
                        for (int flipI = 0; flipI < 2; flipI++)
                        {
                            bool flip = flipI == 1;
                            SpeciesDef s0 = flip ? c : r, s1 = flip ? r : c;
                            var k0 = new BattleKit(element, stage, (int)s0.Id, variant);
                            var k1 = new BattleKit(element, stage, (int)s1.Id, variant);
                            FighterStats st = WithForm(basis, element, stage);
                            var sim = new BattleSimulation(st, st, new BattleConfig(), seed * 7919, null, null, 0, k0, k1);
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
                            played++;
                        }
                    double pct = 100.0 * (wins + 0.5 * draws) / played;
                    sum += pct;
                    if (print) Console.Write($"{pct,6:0}");
                }
                avg[ri] = sum / n;
                if (print) Console.WriteLine($"   {avg[ri],5:0.0}");
            }
            return avg;
        }

        /// <summary>
        /// Phase 19: dò hệ số máu + công của từng loài (giữ nguyên tỉ lệ thủ / tốc độ = nét riêng của loài) cho tới khi mỗi loài thắng
        /// trung bình ~50% (huyền thoại ~54%) ở 3 giai đoạn; in hệ số mới để chép vào SpeciesCatalog.
        /// </summary>
        private static void Tune(int battles, int rounds)
        {
            int n = SpeciesCatalog.All.Length;
            for (int round = 1; round <= rounds; round++)
            {
                var avg = new double[n];
                double[] a = SpeciesRound("Baby", 0, BattleElement.None, new FighterStats(100, 10, 10, 10, 5), battles, false);
                double[] b = SpeciesRound("Teen Lửa", 2, BattleElement.Fire, new FighterStats(220, 22, 22, 22, 5), battles, false);
                double[] c = SpeciesRound("Adult Thép", 3, BattleElement.Steel, new FighterStats(320, 32, 32, 32, 5), battles, false);
                Console.WriteLine("Vòng " + round + ":");
                for (int i = 0; i < n; i++)
                {
                    SpeciesDef d = SpeciesCatalog.All[i];
                    avg[i] = (a[i] + b[i] + c[i]) / 3.0;
                    double target = d.Rarity == Rarity.Legendary ? 54.0 : 50.0;
                    float f = (float)Math.Max(0.9, Math.Min(1.1, Math.Pow(target / Math.Max(5.0, avg[i]), 0.3)));
                    StatMul m = d.Stats;
                    Console.WriteLine($"  {d.Id,-8} {a[i],5:0.0} {b[i],5:0.0} {c[i],5:0.0}  TB {avg[i],5:0.0}  =>  new StatMul({m.Hp * f:0.00}f, {m.Atk * f:0.00}f, {m.Def:0.00}f, {m.Spd:0.00}f)");
                    d.Stats = new StatMul((float)Math.Round(m.Hp * f, 3), (float)Math.Round(m.Atk * f, 3), m.Def, m.Spd);
                }
            }
        }

        private static string Short(Species s) => s.ToString().Length > 5 ? s.ToString().Substring(0, 5) : s.ToString();

        public static void Main(string[] args)
        {
            if (args.Length > 1 && args[1] == "tune")
            {
                Tune(args.Length > 0 && int.TryParse(args[0], out int tb) ? tb : 30, args.Length > 2 && int.TryParse(args[2], out int tr) ? tr : 4);
                return;
            }
            if (args.Length > 1 && args[1] == "species")
            {
                int n = args.Length > 0 && int.TryParse(args[0], out int m) ? m : 100;
                SpeciesRound("Baby (đòn cơ bản)", 0, BattleElement.None, new FighterStats(100, 10, 10, 10, 5), n);
                SpeciesRound("Teen hệ Lửa", 2, BattleElement.Fire, new FighterStats(220, 22, 22, 22, 5), n);
                SpeciesRound("Adult hệ Thép", 3, BattleElement.Steel, new FighterStats(320, 32, 32, 32, 5), n);
                return;
            }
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
