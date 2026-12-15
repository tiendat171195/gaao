using System;
using System.Collections.Generic;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Pet;

// Đo trận 1vs1 bằng bot (DuelSimulation + BotController): thời lượng, tỉ lệ thắng theo hệ (vòng tròn) và theo tay nghề.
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

HunterStats StatsAt(int stage, BattleElement e)
{
    float k = stats.StageMultiplier[stage] * (stage >= 3 ? 1f + stats.FormBonus * 0.5f : 1f);
    return new HunterStats
    {
        Hp = stats.BaseHp * k, Atk = stats.BaseAtk * k, Def = stats.BaseDef * k, Spd = stats.BaseSpd * k,
        Crit = stats.BaseCrit + (e == BattleElement.Shadow && stage >= 3 ? stats.ShadowCritBonus : 0f),
    };
}

(BattleOutcome outcome, float seconds, string reason) Play(int stage, BattleElement a, BattleElement b, float skillA, float skillB, ulong seed)
{
    var ka = new BattleKit(stage == 0 ? BattleElement.None : a, stage, (int)Species.Cat, 0);
    var kb = new BattleKit(stage == 0 ? BattleElement.None : b, stage, (int)Species.Cat, 0);
    var s = new DuelSimulation(StatsAt(stage, a), StatsAt(stage, b), ka, kb, seed, NewConfig());
    var bots = new IDuelController[] { new BotController(skillA, seed * 3 + 1), new BotController(skillB, seed * 5 + 2) };
    while (!s.IsOver)
    {
        for (int side = 0; side < 2; side++) s.Apply(side, bots[side].Think(s, side));
        s.Step();
    }
    return (s.Outcome, s.Time, s.Reason);
}

string only = Environment.GetEnvironmentVariable("DUEL_STAGES");   // vd "1,3,4": chỉ đo các giai đoạn này
for (int stage = 0; stage <= 4; stage++)
{
    if (!string.IsNullOrEmpty(only) && Array.IndexOf(only.Split(','), stage.ToString()) < 0) continue;
    var times = new List<float>();
    int ko = 0, total = 0;
    var wins = new Dictionary<BattleElement, float>();
    var games = new Dictionary<BattleElement, int>();
    var pair = new Dictionary<(BattleElement, BattleElement), float>();
    ulong seed = 1000UL * (ulong)(stage + 1);
    BattleElement[] list = stage == 0 ? new[] { BattleElement.None } : elements;
    foreach (BattleElement a in list)
        foreach (BattleElement b in list)
        {
            if (stage > 0 && a == b) continue;
            for (int i = 0; i < n; i++)
            {
                var r = Play(stage, a, b, 0.5f, 0.5f, seed++);
                times.Add(r.seconds);
                total++;
                if (r.reason == "ko") ko++;
                float wa = r.outcome == BattleOutcome.Win0 ? 1f : r.outcome == BattleOutcome.Draw ? 0.5f : 0f;
                wins[a] = (wins.TryGetValue(a, out float x) ? x : 0f) + wa;
                wins[b] = (wins.TryGetValue(b, out float y) ? y : 0f) + 1f - wa;
                pair[(a, b)] = (pair.TryGetValue((a, b), out float pw) ? pw : 0f) + wa;
                games[a] = (games.TryGetValue(a, out int ga) ? ga : 0) + 1;
                games[b] = (games.TryGetValue(b, out int gb) ? gb : 0) + 1;
            }
        }
    times.Sort();
    float avg = 0f;
    foreach (float t in times) avg += t;
    avg /= times.Count;
    Console.Write($"{stageNames[stage],-8} trận {total,4} · trung bình {avg,5:F1}s · giữa {times[times.Count / 2],5:F1}s · KO {100f * ko / total,5:F1}%");
    if (stage > 0)
    {
        if (matrix) Console.WriteLine();
        Console.Write(" · thắng theo hệ:");
        foreach (BattleElement e in elements) Console.Write($" {e} {100f * wins[e] / games[e]:F0}%");
    }
    Console.WriteLine();
    if (matrix && stage > 0)
        foreach (BattleElement a in elements)
        {
            Console.Write($"   {a,-7}");
            foreach (BattleElement b in elements) Console.Write(a == b ? "    -" : $" {100f * pair[(a, b)] / n,4:F0}");
            Console.WriteLine();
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
            var r = Play(stage, e, e, i % 2 == 0 ? 0.85f : 0.2f, i % 2 == 0 ? 0.2f : 0.85f, seed++);
            int goodSide = i % 2 == 0 ? 0 : 1;
            if ((r.outcome == BattleOutcome.Win0 && goodSide == 0) || (r.outcome == BattleOutcome.Win1 && goodSide == 1)) good++;
            total++;
        }
    Console.WriteLine($"{stageNames[stage],-8} bot giỏi thắng bot dở: {100f * good / total:F0}% ({total} trận)");
}
