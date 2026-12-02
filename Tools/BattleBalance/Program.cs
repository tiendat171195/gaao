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

        /// <summary>
        /// Phase 20: các dạng Loài × Hệ đấu vòng tròn (25 dạng của 5 loài đã làm đẹp, hoặc cả 60 dạng), cùng giai đoạn + chỉ số gốc
        /// (+ điểm cộng của dạng Adult), bot Thường đấu bot Thường, mỗi seed 2 trận đổi bên. In % thắng trung bình từng dạng + gộp theo loài / hệ.
        /// Mục tiêu: mỗi dạng 40–60%, mỗi loài / hệ trung bình 45–55% (rồng huyền thoại ≤ 58%).
        /// </summary>
        private static Dictionary<(Species, BattleElement), double> Forms(string label, int stage, FighterStats basis, int battles, bool all, bool print = true)
        {
            var forms = new List<(Species s, BattleElement e)>();
            foreach (SpeciesDef d in SpeciesCatalog.All)
                if (all || SpeciesForms.IsShowcase(d.Id))
                    foreach (BattleElement e in ElementSkills.Elements) forms.Add((d.Id, e));
            int n = forms.Count;
            var score = new double[n, n];
            System.Threading.Tasks.Parallel.For(0, n, ri =>
            {
                for (int ci = ri + 1; ci < n; ci++)
                {
                    int wins = 0, draws = 0, played = 0;
                    for (ulong seed = 1; seed <= (ulong)Math.Max(1, battles / 2); seed++)
                        for (int flipI = 0; flipI < 2; flipI++)
                        {
                            bool flip = flipI == 1;
                            var f0 = flip ? forms[ci] : forms[ri];
                            var f1 = flip ? forms[ri] : forms[ci];
                            var sim = new BattleSimulation(WithForm(basis, f0.e, stage), WithForm(basis, f1.e, stage), new BattleConfig(), seed * 7919 + (ulong)(ri * 131 + ci),
                                                           null, null, 0, new BattleKit(f0.e, stage, (int)f0.s, 0), new BattleKit(f1.e, stage, (int)f1.s, 0));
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
                    score[ri, ci] = pct;
                    score[ci, ri] = 100.0 - pct;
                }
            });
            var result = new Dictionary<(Species, BattleElement), double>();
            if (print)
            {
                Console.WriteLine();
                Console.WriteLine(label + " · % thắng trung bình của mỗi dạng khi đấu mọi dạng khác (" + battles + " trận mỗi cặp)");
            }
            var bySpecies = new Dictionary<Species, List<double>>();
            var byElement = new Dictionary<BattleElement, List<double>>();
            for (int i = 0; i < n; i++)
            {
                double sum = 0, worst = 100, best = 0;
                for (int j = 0; j < n; j++)
                    if (j != i)
                    {
                        sum += score[i, j];
                        worst = Math.Min(worst, score[i, j]);
                        best = Math.Max(best, score[i, j]);
                    }
                double avg = sum / (n - 1);
                result[forms[i]] = avg;
                string name = SpeciesForms.Get(forms[i].s, (AdultForm)(int)forms[i].e).Name;
                if (print && (all ? SpeciesForms.IsShowcase(forms[i].s) || avg < 40 || avg > 60 : true))
                    Console.WriteLine($"  {name,-22} {avg,5:0.0}%   (khó nhất {worst,3:0}% · dễ nhất {best,3:0}%){(avg < 40 || avg > 60 ? "   <== lệch" : "")}");
                if (!bySpecies.ContainsKey(forms[i].s)) bySpecies[forms[i].s] = new List<double>();
                if (!byElement.ContainsKey(forms[i].e)) byElement[forms[i].e] = new List<double>();
                bySpecies[forms[i].s].Add(avg);
                byElement[forms[i].e].Add(avg);
            }
            if (print)
            {
                Console.Write("  Theo loài:");
                foreach (var kv in bySpecies) Console.Write($"  {SpeciesCatalog.Get(kv.Key).Name} {Avg(kv.Value):0.0}");
                Console.WriteLine();
                Console.Write("  Theo hệ:  ");
                foreach (var kv in byElement) Console.Write($"  {ElementSkills.ElementName(kv.Key)} {Avg(kv.Value):0.0}");
                Console.WriteLine();
            }
            return result;
        }

        /// <summary>
        /// Phase 20: dò hệ số cân bằng (PowerScale) của 25 bộ chiêu riêng cho tới khi mỗi dạng thắng trung bình ~50% (Rồng ~54%) khi đấu cả 60 dạng,
        /// tính trung bình Teen + Adult + Ultimate; in bảng số để chép vào FormSkills.Tuned.
        /// </summary>
        private static void TuneForms(int battles, int rounds)
        {
            for (int round = 1; round <= rounds; round++)
            {
                var teen = Forms("Teen", 2, new FighterStats(220, 22, 22, 22, 5), battles, true, false);
                var adult = Forms("Adult", 3, new FighterStats(320, 32, 32, 32, 5), battles, true, false);
                var ult = Forms("Ultimate", 4, new FighterStats(420, 42, 42, 42, 5), battles, true, false);
                Console.WriteLine("Vòng " + round + ":");
                foreach (FormSkillSet set in FormSkills.Designed)
                {
                    var key = (set.Species, set.Element);
                    double target = SpeciesCatalog.Get(set.Species).Rarity == Rarity.Legendary ? 54.0 : 50.0;
                    float F(double pct) => (float)Math.Max(0.85, Math.Min(1.15, Math.Pow(target / Math.Max(5.0, pct), 0.5)));
                    float Cap(float v) => (float)Math.Round(Math.Max(0.7f, Math.Min(1.45f, v)), 3);   // không để chiêu nào lệch quá xa số gốc
                    set.PowerScale = Cap(set.PowerScale * F(teen[key]));   // Teen: chỉ có chiêu hệ 1-2
                    set.UltScale1 = Cap(set.UltScale1 * F(adult[key]));    // Adult: + chiêu hệ 3 + Tuyệt chiêu cấp 1
                    set.UltScale2 = Cap(set.UltScale2 * F(ult[key]));      // Ultimate: Tuyệt chiêu cấp 2
                    Console.WriteLine($"  {set.FormName,-22} Teen {teen[key],5:0.0} Adult {adult[key],5:0.0} Ultimate {ult[key],5:0.0}  =>  {set.PowerScale:0.000} / {set.UltScale1:0.000} / {set.UltScale2:0.000}");
                }
            }
            Console.WriteLine("Chép vào FormSkills.Tuned (mỗi dòng 1 dạng: chiêu hệ / Tuyệt chiêu 1 / Tuyệt chiêu 2):");
            var inv = System.Globalization.CultureInfo.InvariantCulture;
            foreach (Species s in SpeciesForms.ShowcaseSpecies)
            {
                var row = new List<string>();
                foreach (BattleElement e in ElementSkills.Elements)
                {
                    FormSkillSet f = FormSkills.Of(s, e);
                    row.Add("{ " + f.PowerScale.ToString("0.000", inv) + "f, " + f.UltScale1.ToString("0.000", inv) + "f, " + f.UltScale2.ToString("0.000", inv) + "f }");
                }
                Console.WriteLine("            " + string.Join(", ", row) + ",");
            }
        }

        /// <summary>Phase 20: soi 1 dạng — sát thương chia theo đòn (trung bình mỗi trận) khi đấu cả 25 dạng, để biết chiêu nào làm lệch cân bằng.</summary>
        private static void Probe(Species sp, BattleElement el, int stage, int battles)
        {
            var dmg = new Dictionary<string, double>();
            var uses = new Dictionary<string, double>();
            int fights = 0;
            FighterStats basis = new FighterStats(320, 32, 32, 32, 5);
            foreach (Species os in SpeciesForms.ShowcaseSpecies)
                foreach (BattleElement oe in ElementSkills.Elements)
                    for (ulong seed = 1; seed <= (ulong)battles; seed++)
                    {
                        var sim = new BattleSimulation(WithForm(basis, el, stage), WithForm(basis, oe, stage), new BattleConfig(), seed * 7919, null, null, 0,
                                                       new BattleKit(el, stage, (int)sp, 0), new BattleKit(oe, stage, (int)os, 0));
                        var ba = new BattleBot(0, BotLevel.Normal, seed * 3);
                        var bb = new BattleBot(1, BotLevel.Normal, seed * 5);
                        var ev = new List<BattleEvent>();
                        while (!sim.IsOver)
                        {
                            SwipeResult? x = ba.Think(sim);
                            if (x.HasValue) sim.Submit(0, x.Value, ev);
                            SwipeResult? y = bb.Think(sim);
                            if (y.HasValue) sim.Submit(1, y.Value, ev);
                            sim.Tick(ev);
                        }
                        fights++;
                        if (sim.Outcome == BattleOutcome.Win0) dmg["#thắng"] = (dmg.TryGetValue("#thắng", out double wv) ? wv : 0) + 100;
                        dmg["#giây"] = (dmg.TryGetValue("#giây", out double tv) ? tv : 0) + sim.Time;
                        foreach (BattleEvent e in ev)
                        {
                            if (e.Side == 1 && (e.Kind == BattleEventKind.Hit || e.Kind == BattleEventKind.Blocked))
                                dmg["#bị đánh: " + e.Move] = (dmg.TryGetValue("#bị đánh: " + e.Move, out double hv) ? hv : 0) + e.Damage;
                            if (e.Side == 0 && (e.Kind == BattleEventKind.Burn || e.Kind == BattleEventKind.Dot))
                                dmg["#bị đốt/độc"] = (dmg.TryGetValue("#bị đốt/độc", out double bv) ? bv : 0) + e.Damage;
                            if (e.Side == 0 && e.Kind == BattleEventKind.Healed)
                                dmg["#hồi máu"] = (dmg.TryGetValue("#hồi máu", out double qv) ? qv : 0) + e.Damage;
                            if (e.Side == 1 && e.Kind == BattleEventKind.Stunned)
                                dmg["#làm choáng (lần)"] = (dmg.TryGetValue("#làm choáng (lần)", out double sv) ? sv : 0) + 1;
                            string key = null;
                            if (e.Side == 0 && (e.Kind == BattleEventKind.Hit || e.Kind == BattleEventKind.Blocked)) key = sim.SpecOf(0, e.Move)?.Name ?? e.Move.ToString();
                            else if (e.Side == 1 && e.Kind == BattleEventKind.Burn) key = "(đốt)";
                            else if (e.Side == 1 && e.Kind == BattleEventKind.Dot) key = "(độc/máu/băng)";
                            else if (e.Side == 1 && e.Kind == BattleEventKind.Countered) key = "(phản đòn)";
                            if (key != null) dmg[key] = (dmg.TryGetValue(key, out double v) ? v : 0) + e.Damage;
                            if (e.Side == 0 && e.Kind == BattleEventKind.AttackStarted)
                            {
                                string u = sim.SpecOf(0, e.Move)?.Name ?? e.Move.ToString();
                                uses[u] = (uses.TryGetValue(u, out double w) ? w : 0) + 1;
                            }
                        }
                    }
            Console.WriteLine($"Soi {SpeciesForms.Get(sp, (AdultForm)(int)el).Name} (giai đoạn {stage}, {fights} trận): sát thương / lượt ra đòn trung bình mỗi trận");
            foreach (var kv in dmg) Console.WriteLine($"  {kv.Key,-24} {kv.Value / fights,7:0.0}   ra {(uses.TryGetValue(kv.Key, out double c) ? c / fights : 0),4:0.0} lần");
        }

        private static double Avg(List<double> v)
        {
            double s = 0;
            foreach (double x in v) s += x;
            return v.Count == 0 ? 0 : s / v.Count;
        }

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
            if (args.Length > 1 && args[1] == "forms-tune")
            {
                TuneForms(args.Length > 0 && int.TryParse(args[0], out int fb) ? fb : 20, args.Length > 2 && int.TryParse(args[2], out int fr) ? fr : 4);
                return;
            }
            if (args.Length > 1 && (args[1] == "forms" || args[1] == "forms-all"))   // Phase 20: dạng Loài × Hệ
            {
                int n = args.Length > 0 && int.TryParse(args[0], out int m) ? m : 20;
                bool all = args[1] == "forms-all";
                Forms("Teen (2 chiêu + thế thủ hệ)", 2, new FighterStats(220, 22, 22, 22, 5), n, all);
                Forms("Adult (3 chiêu + Tuyệt chiêu)", 3, new FighterStats(320, 32, 32, 32, 5), n, all);
                return;
            }
            if (args.Length > 3 && args[1] == "probe")   // vd: 10 probe Cat Fire [3]
            {
                Probe((Species)Enum.Parse(typeof(Species), args[2]), (BattleElement)Enum.Parse(typeof(BattleElement), args[3]),
                      args.Length > 4 ? int.Parse(args[4]) : 3, int.TryParse(args[0], out int pb) ? pb : 10);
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
