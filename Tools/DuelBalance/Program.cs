using System;
using System.Collections.Generic;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Pet;
using PawAI.Tests;

// Đo trận 1vs1 (DuelSimulation): thời lượng, tỉ lệ thắng theo hệ (vòng tròn) và theo tay nghề.
// 22/12/2026: chỉ số lấy đúng như trận thật (StatsRules + bonus dạng từ Adult; trước đây cho 5 hệ chỉ số y nhau nên ra 45–55% mà trận thật lệch hẳn),
// đo thêm mấy kiểu NGƯỜI chơi: hai bên cùng dí (né 60% / né giỏi / vụng), người quên khiên, người không bao giờ lướt.
// Cách chạy: dotnet run -c Release --project Tools/DuelBalance -- [số trận / cặp] [matrix]
int n = args.Length > 0 ? int.Parse(args[0]) : 60;
bool matrix = args.Length > 1 && args[1] == "matrix";
var stats = new StatsConfig();
// thử số mới không cần sửa code: DUEL_MELEE / DUEL_SKILL / DUEL_SHIELD / DUEL_GUARDCD / DUEL_GUARDCUT = "6 số theo BattleElement", DUEL_PIERCE = 1 số
float[] Env(string name, float[] def)
{
    string v = Environment.GetEnvironmentVariable(name);
    if (string.IsNullOrEmpty(v)) return def;
    return Array.ConvertAll(v.Split(','), x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture));
}
DuelConfig NewConfig()
{
    var c = new DuelConfig();
    c.MeleeMul = Env("DUEL_MELEE", c.MeleeMul);
    c.AdultMeleeMul = Env("DUEL_MELEE3", c.AdultMeleeMul);
    c.UltimateStageMeleeMul = Env("DUEL_MELEE4", c.UltimateStageMeleeMul);
    c.StunMul = Env("DUEL_STUN", c.StunMul);
    c.SkillMul = Env("DUEL_SKILL", c.SkillMul);
    c.BigSkillMul = Env("DUEL_SKILL2", c.BigSkillMul);
    c.HpScale = Env("DUEL_HPSCALE", new[] { c.HpScale })[0];
    c.WeakMultiplier = Env("DUEL_WEAK", new[] { c.WeakMultiplier })[0];
    c.ResistMultiplier = Env("DUEL_RESIST", new[] { c.ResistMultiplier })[0];
    c.UltimateMul = Env("DUEL_ULT", c.UltimateMul);
    c.SkillHealMul = Env("DUEL_HEAL", new[] { c.SkillHealMul })[0];
    c.SkillSlowMul = Env("DUEL_SLOW", new[] { c.SkillSlowMul })[0];
    c.ShieldMul = Env("DUEL_SHIELD", c.ShieldMul);
    c.GuardCooldownMul = Env("DUEL_GUARDCD", c.GuardCooldownMul);
    c.AdultGuardCooldownMul = Env("DUEL_GUARDCD2", c.AdultGuardCooldownMul);
    c.GuardCut = Env("DUEL_GUARDCUT", c.GuardCut);
    c.ArmorPierceMul = Env("DUEL_PIERCE", new[] { c.ArmorPierceMul })[0];
    return c;
}
var elements = new[] { BattleElement.Fire, BattleElement.Water, BattleElement.Light, BattleElement.Steel, BattleElement.Shadow };
string[] stageNames = { "Baby", "Child", "Teen", "Adult", "Ultimate" };

HunterStats StatsAt(int stage, BattleElement e) =>
    HunterStats.From(StatsRules.Compute((EvolutionStage)stage, stage >= 3 ? (AdultForm)(int)e : AdultForm.None, 1f, stats));

(BattleOutcome outcome, float seconds, string reason) Play(int stage, BattleElement a, BattleElement b, ulong seed, Func<ulong, IDuelController> pa, Func<ulong, IDuelController> pb)
{
    var ka = new BattleKit(stage == 0 ? BattleElement.None : a, stage, (int)Species.Cat, 0);
    var kb = new BattleKit(stage == 0 ? BattleElement.None : b, stage, (int)Species.Cat, 0);
    var s = new DuelSimulation(StatsAt(stage, a), StatsAt(stage, b), ka, kb, seed, NewConfig());
    var p = new[] { pa(seed * 3 + 1), pb(seed * 5 + 2) };
    while (!s.IsOver)
    {
        for (int side = 0; side < 2; side++) s.Apply(side, p[side].Think(s, side));
        s.Step();
    }
    return (s.Outcome, s.Time, s.Reason);
}

// Kiểu chơi. Child / Teen: bé người chơi chưa có hệ (G58), chỉ bé nhiễm bóng trong tháp có -> chỉ đo bot. Từ Adult: đo cả mấy kiểu người chơi.
var styles = new (string Name, bool Human, Func<ulong, IDuelController> Make)[]
{
    ("bot 0,5", false, x => new BotController(0.5f, x)),
    ("bot 0,8", true, x => new BotController(0.8f, x)),
    ("dí, né 30%", true, x => new PressingPlayer(x, 0.3f)),
    ("dí, né 60%", true, x => new PressingPlayer(x, 0.6f)),
    ("dí, né 90%", true, x => new PressingPlayer(x, 0.9f)),
    ("quên khiên", true, x => new PressingPlayer(x, 0.6f) { NoGuard = true }),
    ("không lướt", true, x => new PressingPlayer(x, 0.6f) { NoRoll = true }),
};

string only = Environment.GetEnvironmentVariable("DUEL_STAGES");   // vd "1,3,4": chỉ đo các giai đoạn này
for (int stage = 0; stage <= 4; stage++)
{
    if (!string.IsNullOrEmpty(only) && Array.IndexOf(only.Split(','), stage.ToString()) < 0) continue;
    BattleElement[] list = stage == 0 ? new[] { BattleElement.None } : elements;
    foreach (var style in styles)
    {
        if (style.Human && stage < 3) continue;
        var jobs = new List<(int a, int b, ulong seed)>();
        ulong seed = 1000UL * (ulong)(stage + 1);
        for (int a = 0; a < list.Length; a++)
            for (int b = 0; b < list.Length; b++)
                if (stage == 0 || a != b)
                    for (int i = 0; i < n; i++) jobs.Add((a, b, seed++));
        var got = new (BattleOutcome outcome, float seconds, string reason)[jobs.Count];
        System.Threading.Tasks.Parallel.For(0, jobs.Count, k => got[k] = Play(stage, list[jobs[k].a], list[jobs[k].b], jobs[k].seed, style.Make, style.Make));
        var pair = new float[5, 5];
        var times = new List<float>();
        int ko = 0;
        for (int k = 0; k < jobs.Count; k++)
        {
            pair[jobs[k].a, jobs[k].b] += got[k].outcome == BattleOutcome.Win0 ? 1f : got[k].outcome == BattleOutcome.Draw ? 0.5f : 0f;
            times.Add(got[k].seconds);
            if (got[k].reason == "ko") ko++;
        }
        times.Sort();
        float avg = 0f;
        foreach (float t in times) avg += t;
        Console.Write($"{stageNames[stage],-8} {style.Name,-10} trận {jobs.Count,4} · trung bình {avg / times.Count,5:F1}s · giữa {times[times.Count / 2],5:F1}s · KO {100f * ko / jobs.Count,5:F1}%");
        if (stage == 0)
        {
            Console.WriteLine();
            continue;
        }
        float Beat(int a, int b) => 100f * (pair[a, b] + n - pair[b, a]) / (2f * n);   // a thắng b, tính cả 2 phía sân
        Console.Write(" · thắng theo hệ:");
        float counter = 0f;
        for (int a = 0; a < 5; a++)
        {
            float sum = 0f;
            for (int b = 0; b < 5; b++)
            {
                if (a == b) continue;
                sum += Beat(a, b);
                if (DuelElements.Beats(elements[a]) == elements[b]) counter += Beat(a, b) / 5f;
            }
            Console.Write($" {elements[a]} {sum / 4f:F0}%");
        }
        Console.WriteLine($" · hệ khắc thắng {counter:F0}%");
        if (!matrix) continue;
        for (int a = 0; a < 5; a++)
        {
            Console.Write($"   {elements[a],-7}");
            for (int b = 0; b < 5; b++) Console.Write(a == b ? "    -" : $" {Beat(a, b),4:F0}");
            Console.WriteLine();
        }
    }
}

// tay nghề: giỏi (0,85) đấu dở (0,2), cùng hệ cùng chỉ số
foreach (int stage in new[] { 2, 4 })
{
    if (Environment.GetEnvironmentVariable("DUEL_NOSKILL") == "1") break;
    int good = 0, total = 0;
    ulong seed = 77000UL + (ulong)stage;
    foreach (BattleElement e in elements)
        for (int i = 0; i < n; i++)
        {
            int goodSide = i % 2;
            var r = Play(stage, e, e, seed++, x => new BotController(goodSide == 0 ? 0.85f : 0.2f, x), x => new BotController(goodSide == 0 ? 0.2f : 0.85f, x));
            if ((r.outcome == BattleOutcome.Win0 && goodSide == 0) || (r.outcome == BattleOutcome.Win1 && goodSide == 1)) good++;
            total++;
        }
    Console.WriteLine($"{stageNames[stage],-8} bot giỏi thắng bot dở: {100f * good / total:F0}% ({total} trận)");
}
