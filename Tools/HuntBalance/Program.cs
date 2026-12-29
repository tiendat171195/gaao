// Đo cân bằng Săn quái (10 map × 10 màn): máy chơi từng màn ở mấy mức tay nghề, in thắng / máu / giây / số nét / khoanh / chiêu...
//   cd Tools/HuntBalance && dotnet run -c Release -- [số lần mỗi màn, 60] [hệ từ Child trở lên, Fire] [bé lệch giai đoạn màn: 1 / -1] [Số=giá trị ...]
// `Số=giá trị` thử số của HuntPathConfig khỏi sửa code; `Map=1,2` chỉ đo mấy map, `Màn=1,10` chỉ đo mấy màn của mỗi map, `gọn` = in ngắn 3 mức tay nghề. "bỏ tay" = không làm gì, "chỉ chạm" = chạm để chạy mà không vẽ.
//   dotnet run -c Release -- nhịp [số trận mỗi màn, 24] [hệ, Light] [Số=giá trị ...]
// đo riêng việc chậm quái lúc vẽ: trước (chậm ở cả 10 map) và nay (chỉ map 1), 4 kiểu tay: mới nắn nót, thường, giỏi, bé tự đánh do tay thường dạy.
using System;
using System.Collections.Generic;
using System.Linq;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Pet;

//   dotnet run -c Release -- lực [số trận mỗi màn, 12] [hệ, Light] [Số=giá trị ...] [MapAtk=a,b,...] [MapLevels=a,b,...]
// % thắng từng map theo lực chiến của bé: kém 1 tuổi, đang Mệt (-30%), đúng tuổi, đúng tuổi + đủ bí ngô (+10% Máu, Công), hơn 1 tuổi; tay thường, người mới nắn nót, bé tự đánh.
static class Program
{
    static void Main(string[] a)
    {
        if (a.Length > 0 && a[0] == "lực")
        {
            PowerTable.Run(a.Skip(1).ToArray());
            return;
        }
        if (a.Length > 0 && a[0] == "nhịp")
        {
            Tempo.Run(a.Skip(1).ToArray());
            return;
        }
        int runs = a.Length > 0 ? int.Parse(a[0]) : 60;
        BattleElement element = a.Length > 1 ? Enum.Parse<BattleElement>(a[1]) : BattleElement.Fire;
        int shift = a.Length > 2 ? int.Parse(a[2]) : 0;
        HuntConfig Make()
        {
            var c = new HuntConfig();
            foreach (string kv in a.Skip(3))
            {
                string[] p = kv.Split('=');
                if (p[0] == "Map" || p[0] == "Màn" || p.Length < 2) continue;
                System.Reflection.FieldInfo fi = typeof(HuntPathConfig).GetField(p[0]);
                fi.SetValue(c.Path, fi.FieldType == typeof(int) ? (object)int.Parse(p[1]) : float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture));
            }
            return c;
        }
        var cfg = GameConfig.CreateDefault();
        var adv = new AdventureConfig();
        string only = a.Skip(3).FirstOrDefault(x => x.StartsWith("Map="));
        string pick = a.Skip(3).FirstOrDefault(x => x.StartsWith("Màn="));   // "Màn=1,2,5": chỉ đo mấy màn đó của mỗi map
        var numbers = pick == null ? null : pick.Substring(4).Split(',').Select(int.Parse).ToHashSet();
        bool brief = a.Contains("gọn");
        var skills = brief ? new[] { 0.1f, 0.5f, 0.9f } : new[] { -1f, -2f, 0.1f, 0.5f, 0.9f };
        var stages = Enumerable.Range(0, 100).Where(k => (only == null || only.Substring(4).Split(',').Contains((k / 10 + 1).ToString())) && (numbers == null || numbers.Contains(k % 10 + 1))).ToList();
        var lines = new string[stages.Count];
        System.Threading.Tasks.Parallel.For(0, stages.Count, at =>
        {
            int k = stages[at], r = k / 10, n = k % 10 + 1;
            var text = new System.Text.StringBuilder();
            EvolutionStage stage = AdventureConfig.StageFor(k);
            int ps = Math.Max(0, Math.Min(4, (int)stage + shift));
            PetStats pet = StatsRules.Compute((EvolutionStage)ps, ps >= 3 ? (AdultForm)(int)element : AdultForm.None, 1f, cfg.Stats);
            var kit = new BattleKit(ps < 3 ? BattleElement.None : element, ps, (int)Species.Cat, 0, SkillBook.Learned(i => i < k));
            HuntPlan plan = HuntPlan.Create(r, n, n == 10, AdventureService.StatsAt(adv.LevelAt(k), cfg.Stats));
            plan.PathAtk = adv.AtkAt(k, plan.Goal);
            text.AppendLine($"{r + 1}-{n} {plan.Goal} [{(EvolutionStage)ps}] {plan.TotalMonsters} con, ấn {string.Concat(plan.SealShapes.Select(ShapeBook.Glyph))}{(plan.Lesson != null ? " · dạy " + plan.Lesson.Name : "")}");
            foreach (float sk in skills)
            {
                int wins = 0;
                double strikes = 0, moves = 0, shapes = 0, seals = 0, flow = 0, storms = 0, cuts = 0, hp = 0, time = 0, strokes = 0, sweeps = 0, swept = 0, loops = 0, hurts = 0, perfect = 0, hits = 0, quiet = 0, one = 0, slash = 0, monsters = 0, ults = 0, skills = 0;
                for (int i = 0; i < runs; i++)
                {
                    var sim = new HuntSimulation(plan, HunterStats.From(pet), (ulong)(1000 + i * 7919 + n * 31 + r * 101), Make(), kit);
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
                if (brief) text.AppendLine($"  tay {sk:0.0}: thắng {100 * wins / runs,3}% máu {(wins > 0 ? hp / wins * 100 : 0),3:0}% {time / runs,4:0}s · trúng đòn {hurts / runs:0.0} · ấn {seals / runs:0.0} · chiêu {strikes / runs:0.0} · bão {storms / runs:0.0}");
                else text.AppendLine($"  {(sk == -1f ? "bỏ tay" : sk < 0 ? "chỉ chạm" : "tay " + sk.ToString("0.0"))}: thắng {100 * wins / runs,3}% máu {(wins > 0 ? hp / wins * 100 : 0),3:0}% {time / runs,4:0}s | nét/10s {strokes / time * 10:0.0} · quét {(sweeps > 0 ? swept / sweeps : 0):0.0} con/nét, dài nhất {one / runs:0.0} · khoanh {loops / runs:0.0} (chiêu {skills / runs:0.0}, tuyệt {ults / runs:0.0}) · đòn/s {hits / time:0.0} · trống {quiet / time * 100:0}% · trúng đòn {hurts / runs:0.0} · né chuẩn {perfect / runs:0.0} · quái trên bãi {monsters / time:0.0} · hình {shapes / runs:0.0} · ấn {seals / runs:0.0} · nhịp {flow / runs:0.0} · bão {storms / runs:0.0} ({cuts / runs:0} nhát) · đòn hình {strikes / runs:0.0} · chạm {moves / runs:0.0}");
            }
            lines[at] = text.ToString();
        });
        foreach (string l in lines) Console.Write(l);
    }
}
