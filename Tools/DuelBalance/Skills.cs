using System;
using System.Threading.Tasks;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Pet;
using PawAI.Tests;

/// <summary>G96: sức của từng chiêu khi mang đi đấu. Bên A mang Vồ + chiêu đang đo + 1 chiêu nền, bên B mang Vồ + 2 chiêu nền (Tia Sét, Hất Tung); cùng chỉ số, cùng tay nghề.
/// 50 % = ngang chiêu nền. Chạy: DuelBalance -- chieu [trận = 200] [tay nghề = 0.5]</summary>
static class Skills
{
    public static void Run(string[] args)
    {
        int n = args.Length > 0 ? int.Parse(args[0]) : 200;
        float skill = args.Length > 1 ? float.Parse(args[1], System.Globalization.CultureInfo.InvariantCulture) : 0.5f;
        var stats = new StatsConfig();
        int B(SkillId id) => SkillBook.Bit(id);
        foreach (SkillInfo k in SkillBook.All)
        {
            if (k.Id == SkillId.Slam || k.Id == SkillId.Ultimate) continue;
            var win = new float[k.Elemental ? 5 : 1];
            var secs = new float[win.Length];
            Parallel.For(0, win.Length, e =>
            {
                int stage = k.Elemental ? 4 : 2;
                BattleElement el = k.Elemental ? (BattleElement)(e + 1) : BattleElement.None;
                HunterStats h = HunterStats.From(StatsRules.Compute((EvolutionStage)stage, (AdultForm)(int)el, 1f, stats));
                var kit = new BattleKit(el, stage, (int)Species.Cat, 0);
                SkillId pair = k.Id == SkillId.Bolt ? SkillId.Toss : SkillId.Bolt;
                for (int i = 0; i < n; i++)
                {
                    bool swap = i % 2 == 1;
                    BattleKit a = kit.WithMoves(B(SkillId.Slam) | B(pair) | k.Bit), b = kit.WithMoves(B(SkillId.Slam) | B(SkillId.Bolt) | B(SkillId.Toss));
                    ulong seed = (ulong)((int)k.Id * 100000 + e * 10000 + i + 1);
                    var s = new DuelSimulation(h, h, swap ? b : a, swap ? a : b, seed);
                    var p = new[] { new BotController(skill, seed * 3 + 1), new BotController(skill, seed * 5 + 2) };
                    while (!s.IsOver)
                    {
                        for (int side = 0; side < 2; side++) s.Apply(side, p[side].Think(s, side));
                        s.Step();
                    }
                    win[e] += s.Outcome == BattleOutcome.Draw ? 0.5f : (s.Outcome == BattleOutcome.Win0) != swap ? 1f : 0f;
                    secs[e] += s.Time;
                }
            });
            float sum = 0f, t = 0f;
            string each = "";
            for (int e = 0; e < win.Length; e++)
            {
                sum += win[e];
                t += secs[e];
                if (win.Length > 1) each += $" {win[e] / n * 100f:0}";
            }
            Console.WriteLine($"{k.LessonCode,5} {k.Name,-14} {sum / (n * win.Length) * 100f,4:0}%  {t / (n * win.Length):0} giây {each}");
        }
    }

    /// <summary>`bo [trận = 60]`: 5 hệ đấu vòng tròn với bộ 6 chiêu tự chọn sẵn của từng tuổi (kiểu bot và kiểu người lao vào đánh), kèm thời lượng.</summary>
    public static void Sets(string[] args)
    {
        int n = args.Length > 0 ? int.Parse(args[0]) : 60;
        var stats = new StatsConfig();
        for (int stage = 0; stage <= 4; stage++)
            for (int kind = 0; kind < 3; kind++)
            {
                int m = stage >= 3 ? 5 : 1;
                var win = new float[m];
                float secs = 0f;
                int games = 0;
                object gate = new object();
                Parallel.For(0, m * m, c =>
                {
                    int a = c / m, b = c % m;
                    if (m > 1 && a == b) return;
                    BattleKit K(int e)
                    {
                        var k = new BattleKit(stage >= 3 ? (BattleElement)(e + 1) : BattleElement.None, stage, (int)Species.Cat, 0);
                        return k.WithMoves(SkillBook.Safe(0, k));
                    }
                    HunterStats H(int e) => HunterStats.From(StatsRules.Compute((EvolutionStage)stage, stage >= 3 ? (AdultForm)(e + 1) : AdultForm.None, 1f, stats));
                    float w = 0f, t = 0f;
                    for (int i = 0; i < n; i++)
                    {
                        ulong seed = (ulong)(stage * 1000000 + kind * 100000 + c * 1000 + i + 1);
                        var s = new DuelSimulation(H(a), H(b), K(a), K(b), seed);
                        IDuelController P(ulong q) => kind == 0 ? new BotController(0.3f, q) : kind == 1 ? new BotController(0.7f, q) : new PressingPlayer(q, 0.6f);
                        var p = new[] { P(seed * 3 + 1), P(seed * 5 + 2) };
                        while (!s.IsOver)
                        {
                            for (int side = 0; side < 2; side++) s.Apply(side, p[side].Think(s, side));
                            s.Step();
                        }
                        w += s.Outcome == BattleOutcome.Win0 ? 1f : s.Outcome == BattleOutcome.Draw ? 0.5f : 0f;
                        t += s.Time;
                    }
                    lock (gate)
                    {
                        win[a] += w;
                        win[b] += n - w;
                        secs += t;
                        games += n;
                    }
                });
                string line = $"{(EvolutionStage)stage,-9} {(kind == 0 ? "bot 0,3" : kind == 1 ? "bot 0,7" : "lao vào"),-8} {secs / games:0} giây";
                if (m > 1)
                    for (int e = 0; e < m; e++) line += $"  {(BattleElement)(e + 1)} {win[e] / (2 * (m - 1) * n) * 100f:0}%";
                Console.WriteLine(line);
            }
    }
}
