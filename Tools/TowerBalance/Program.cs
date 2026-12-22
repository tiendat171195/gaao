using System;
using System.Collections.Generic;
using System.Globalization;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Pet;

// Đo Leo tháp (GDD G53): bé chuẩn của đúng giai đoạn tầng (chỉ số đầy sức khỏe, 5 hệ xoay vòng) do bot tay nghề `skill` điều khiển
// đánh từng tầng `n` trận. Mong muốn: đầu giai đoạn dễ (~80–90 %), cuối giai đoạn khó dần, tinh anh / boss là bậc nhảy,
// không tầng nào bất khả (bé chuẩn tay nghề vừa vẫn thắng được), và tầng sau không dễ hơn tầng trước quá nhiều.
// Tham số: [n = 20] [skill = 0.6] [from = 1] [to = 100]; TOWER_MONHP / TOWER_MONATK = hệ số máu / công quái, TOWER_VATK = công bé nhiễm bóng.
// `play [n] [from] [to] [né] [ép viền 0/1] [từng tầng 0/1]`: người chơi "dí" đánh thử, đo lúc đối thủ không đánh trả (PlayTest.cs).
// `rates [n = 400]`: in bảng tỉ lệ thắng 100 tầng để dán vào TowerOdds.Rates (nhãn Dễ / Vừa sức / Khó + lực chiến đề nghị trên thẻ tầng).
if (args.Length > 0 && args[0] == "play")
{
    PlayTest.Run(args[1..]);
    return;
}
if (args.Length > 0 && args[0] == "trace")
{
    PlayTest.Trace(args[1..]);
    return;
}
if (args.Length > 0 && args[0] == "pvp")
{
    PlayTest.Pvp(args[1..]);
    return;
}
if (args.Length > 0 && args[0] == "rates")
{
    PlayTest.Rates(args[1..]);
    return;
}
bool grid = args.Length > 0 && args[0] == "grid";
if (grid) args = args[1..];
int n = args.Length > 0 ? int.Parse(args[0]) : 20;
float skill = args.Length > 1 ? float.Parse(args[1], CultureInfo.InvariantCulture) : 0.6f;
int from = args.Length > 2 ? int.Parse(args[2]) : 1, to = args.Length > 3 ? int.Parse(args[3]) : TowerConfig.Floors;
var stats = new StatsConfig();
var tc = new TowerConfig();
float Env(string name, float def)
{
    string v = Environment.GetEnvironmentVariable(name);
    return string.IsNullOrEmpty(v) ? def : float.Parse(v, CultureInfo.InvariantCulture);
}
tc.MonsterHp = Env("TOWER_MONHP", tc.MonsterHp);
tc.MonsterAtk = Env("TOWER_MONATK", tc.MonsterAtk);
TowerBook.Rebuild(tc);
if (Environment.GetEnvironmentVariable("TOWER_NOHAZ") == "1")   // so sánh: bỏ luật bãi
    foreach (TowerTheme th in TowerBook.Themes) th.Hazard = DuelHazard.None;
float vatk = Env("TOWER_VATK", 1f);   // thử nhanh: công × cho mọi bé nhiễm bóng
if (vatk != 1f)
    foreach (TowerFloor f in TowerBook.Floors)
        if (!f.Monster) f.AtkFactor *= vatk;
var elements = new[] { BattleElement.Fire, BattleElement.Water, BattleElement.Light, BattleElement.Steel, BattleElement.Shadow };

if (grid)   // lưới: bé chuẩn (tay nghề `skill`) đấu bé nhiễm bóng chỉ số × f, tay nghề bot s — mỗi giai đoạn; quái: máu × / công ×
{
    float[] fs = { 0.9f, 0.95f, 1f, 1.05f, 1.1f }, ss = { 0.15f, 0.3f, 0.45f, 0.6f, 0.75f };
    for (int st = 0; st < 5; st++)
    {
        Console.WriteLine($"Giai đoạn {(EvolutionStage)st}: hàng = chỉ số đối thủ ×, cột = tay nghề bot đối thủ");
        foreach (float fk in fs)
        {
            string line = $"  ×{fk:0.00} ";
            foreach (float sk in ss)
            {
                int w = 0;
                for (int i = 0; i < n; i++)
                {
                    BattleElement e = st == 0 ? BattleElement.None : elements[i % 5], fe = st == 0 ? BattleElement.None : elements[(i / 5 + i) % 5];
                    AdultForm form = st >= 3 ? (AdultForm)(int)e : AdultForm.None, ff = st >= 3 ? (AdultForm)(int)fe : AdultForm.None;
                    HunterStats me = HunterStats.From(StatsRules.Compute((EvolutionStage)st, form, 1f, stats));
                    PetStats foe = StatsRules.Compute((EvolutionStage)st, ff, 1f, stats);
                    foe.Hp *= fk; foe.Atk *= fk; foe.Def *= fk;
                    ulong seed = (ulong)(st * 100000 + i * 31 + 7);
                    var sim = new DuelSimulation(me, HunterStats.From(foe), new BattleKit(e, st, (int)Species.Cat, 0), new BattleKit(fe, st, (int)Species.Cat, 0), seed);
                    var a = new BotController(skill, seed * 3 + 1);
                    var b = new BotController(sk, seed * 5 + 2);
                    while (!sim.IsOver) { sim.Apply(0, a.Think(sim, 0)); sim.Apply(1, b.Think(sim, 1)); sim.Step(); }
                    if (sim.Outcome == BattleOutcome.Win0) w++;
                }
                line += $"{w * 100 / n,5}%";
            }
            Console.WriteLine(line);
        }
    }
    return;
}
Console.WriteLine($"Leo tháp — {n} trận / tầng, bé chuẩn đúng giai đoạn, tay nghề {skill:0.00}");
Console.WriteLine("tầng  loại     đối thủ                         gđ   thắng   giây  máu còn  sao TB");
var blockWins = new float[10];
var blockCount = new int[10];
for (int floor = from; floor <= to; floor++)
{
    TowerFloor f = TowerBook.Get(floor);
    int wins = 0, starSum = 0;
    float secs = 0f, hpLeft = 0f;
    for (int i = 0; i < n; i++)
    {
        BattleElement e = f.Stage == EvolutionStage.Baby ? BattleElement.None : elements[i % elements.Length];
        AdultForm form = f.Stage >= EvolutionStage.Adult ? (AdultForm)(int)e : AdultForm.None;
        HunterStats me = HunterStats.From(StatsRules.Compute(f.Stage, form, 1f, stats));
        var kit = new BattleKit(e, (int)f.Stage, (int)Species.Cat, 0);
        ulong seed = (ulong)(floor * 1000 + i + 1);
        TowerFight t = TowerFights.Build(f, me, kit, TowerService.FoeStatsFor(f, stats), seed, null, tc);
        var bot = new BotController(skill, seed * 3 + 1);
        DuelSimulation s = t.Sim;
        while (!s.IsOver)
        {
            s.Apply(0, bot.Think(s, 0));
            s.Apply(1, t.Foe.Think(s, 1));
            s.Step();
        }
        bool won = s.Outcome == BattleOutcome.Win0;
        if (won)
        {
            wins++;
            secs += s.Time;
            hpLeft += s.Fighters[0].Hp01;
        }
        starSum += TowerService.StarsFor(f, won, s.Fighters[0].Hp01, s.Time, tc);
    }
    float wr = wins / (float)n;
    blockWins[f.Block] += wr;
    blockCount[f.Block]++;
    string kind = f.Boss ? "BOSS" : f.Elite ? "tinh anh" : f.Trial != TowerTrial.None ? "thử thách" : f.CounterPick ? "khắc hệ" : "";
    string foe = (f.Monster ? "[quái] " : "") + f.FoeName;
    Console.WriteLine($"{floor,4}  {kind,-8} {foe,-31} {f.Stage.ToString().Substring(0, 2),-3} {wr * 100f,5:0}%  {(wins > 0 ? secs / wins : 0f),5:0}  {(wins > 0 ? hpLeft / wins * 100f : 0f),5:0}%  {starSum / (float)n,5:0.0}");
}
Console.WriteLine();
for (int b = 0; b < 10; b++)
    if (blockCount[b] > 0) Console.WriteLine($"Khối {b + 1,2} {TowerBook.Themes[b].Name,-20} thắng TB {blockWins[b] / blockCount[b] * 100f,5:0}%");
