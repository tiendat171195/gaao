// G70: đo kiểu săn vẽ đường. `-- ve [số lần, 60] [hệ của bé Child, Fire] [lệch giai đoạn] [Số=giá trị ...]` (thử số của HuntPathConfig khỏi sửa code)
using System;
using System.Collections.Generic;
using System.Linq;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Pet;

static class PathTable
{
    public static void Run(string[] a)
    {
        int runs = a.Length > 1 ? int.Parse(a[1]) : 60;
        BattleElement element = a.Length > 2 ? Enum.Parse<BattleElement>(a[2]) : BattleElement.Fire;
        int shift = a.Length > 3 ? int.Parse(a[3]) : 0;
        HuntConfig Make()
        {
            HuntConfig c = HuntPathConfig.Create();
            foreach (string kv in a.Skip(4))
            {
                string[] p = kv.Split('=');
                System.Reflection.FieldInfo fi = typeof(HuntPathConfig).GetField(p[0]);
                fi.SetValue(c.Path, fi.FieldType == typeof(int) ? (object)int.Parse(p[1]) : float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture));
            }
            return c;
        }
        var cfg = GameConfig.CreateDefault();
        var adv = new AdventureConfig();
        for (int n = 1; n <= 6; n++)
        {
            EvolutionStage stage = adv.ChapterStages[0][n - 1];
            int ps = Math.Max(0, Math.Min(4, (int)stage + shift));
            PetStats pet = StatsRules.Compute((EvolutionStage)ps, ps >= 3 ? (AdultForm)(int)element : AdultForm.None, 1f, cfg.Stats);
            var kit = new BattleKit(ps == 0 ? BattleElement.None : element, ps, (int)Species.Cat, 0);
            PetStats m = StatsRules.Compute(stage, AdultForm.None, 1f, cfg.Stats);
            float f = adv.StageFactors[n - 1];
            m.Hp *= f; m.Atk *= f; m.Def *= f; m.Spd *= f;
            HuntPlan plan = HuntPathPlans.Create(0, n, n == 6, m);
            Console.WriteLine($"1-{n} {plan.Goal} [{(EvolutionStage)ps}] {plan.TotalMonsters} con");
            foreach (float sk in new[] { -1f, -2f, 0.1f, 0.5f, 0.9f })
            {
                int wins = 0;
                double strikes = 0, moves = 0, shapes = 0, seals = 0, flow = 0, storms = 0, cuts = 0, hp = 0, time = 0, strokes = 0, sweeps = 0, swept = 0, loops = 0, hurts = 0, perfect = 0, hits = 0, quiet = 0, one = 0, slash = 0, monsters = 0, ults = 0, skills = 0;
                for (int i = 0; i < runs; i++)
                {
                    var sim = new HuntSimulation(plan, HunterStats.From(pet), (ulong)(1000 + i * 7919 + n * 31), Make(), kit);
                    var bot = sk == -1f ? null : new HuntPathBot(sk < 0 ? 0.6f : sk, (ulong)(77 + i)) { TapOnly = sk < 0 };
                    float lastHit = 0f;
                    while (sim.Outcome == HuntOutcome.None)
                    {
                        bot?.Act(sim, sim.Config.TickSeconds);
                        sim.Step();
                        monsters += sim.AliveCount * sim.Config.TickSeconds;
                        foreach (HuntEvent e in sim.Events)
                            switch (e.Kind)
                            {
                                case HuntEventKind.Hit:
                                    hits++;
                                    if (sim.Time - lastHit > 1.5f) quiet += sim.Time - lastHit;
                                    lastHit = sim.Time;
                                    break;
                                case HuntEventKind.Slash: slash++; break;
                                case HuntEventKind.Sweep: sweeps++; swept += e.Value; break;
                                case HuntEventKind.Skill: skills++; break;
                                case HuntEventKind.StormEnd: cuts += e.Value; break;
                                case HuntEventKind.Ultimate: ults++; break;
                                case HuntEventKind.ShapeHit: strikes++; break;
                            }
                    }
                    moves += sim.Moves; time += sim.Time; strokes += sim.Strokes; loops += sim.Loops; hurts += sim.Hurts; perfect += sim.PerfectDodges; one += sim.BestSweep; shapes += sim.ShapesDrawn; seals += sim.SealsBroken; flow += sim.BestFlow; storms += sim.Storms;
                    if (sim.Outcome == HuntOutcome.Won) { wins++; hp += sim.ScoreHp01; }
                }
                Console.WriteLine($"  {(sk == -1f ? "bỏ tay" : sk < 0 ? "chỉ chạm" : "tay " + sk.ToString("0.0"))}: thắng {100 * wins / runs,3}% máu {(wins > 0 ? hp / wins * 100 : 0),3:0}% {time / runs,4:0}s | nét/10s {strokes / time * 10:0.0} · quét {(sweeps > 0 ? swept / sweeps : 0):0.0} con/nét, dài nhất {one / runs:0.0} · khoanh {loops / runs:0.0} (chiêu {skills / runs:0.0}, tuyệt {ults / runs:0.0}) · đòn/s {hits / time:0.0} · trống {quiet / time * 100:0}% · trúng đòn {hurts / runs:0.0} · né chuẩn {perfect / runs:0.0} · quái trên bãi {monsters / time:0.0} · hình {shapes / runs:0.0} · ấn {seals / runs:0.0} · nhịp {flow / runs:0.0} · bão {storms / runs:0.0} ({cuts / runs:0} nhát) · đòn hình {strikes / runs:0.0} · chạm {moves / runs:0.0}");
            }
        }
    }
}
