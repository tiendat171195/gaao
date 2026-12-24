using System;
using System.Collections.Generic;
using System.Linq;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Pet;
using PawAI.Tests;

/// <summary>
/// Đo nhịp trận (24/12/2026, Dat: "nhịp độ phải nhanh và cuốn"): trận dài bao lâu, mỗi giây trúng mấy đòn, mỗi 10 giây ra mấy chiêu,
/// có đoạn nào "chết" (không đòn nào trúng, không ai ra chiêu). Chạy: dotnet run -c Release --project Tools/DuelBalance -- nhip [số trận]
/// </summary>
static class Rhythm
{
    private sealed class Meter
    {
        public readonly List<float> Seconds = new List<float>(), Quiet = new List<float>();
        public int Hits, Moves, Ultimates, Rolls, Perfects, Chains, Fights;
        public float Time, Dead;

        public void Add(DuelSimulation s, Func<DuelCommand> a, Func<DuelCommand> b)
        {
            float quiet = 0f, worst = 0f, dt = s.Config.TickSeconds;
            while (!s.IsOver)
            {
                s.Apply(0, a());
                s.Apply(1, b());
                s.Step();
                bool alive = false;
                foreach (DuelEvent e in s.Events)
                {
                    if (e.Kind == HuntEventKind.Hit) Hits++;
                    if (e.Kind == HuntEventKind.Skill || e.Kind == HuntEventKind.Ultimate || e.Kind == HuntEventKind.Defend || e.Kind == HuntEventKind.Pounce)
                        if (e.Side == 0) Moves++;
                    if (e.Kind == HuntEventKind.Ultimate && e.Side == 0) Ultimates++;
                    if (e.Kind == HuntEventKind.Roll && e.Side == 0) Rolls++;
                    if (e.Kind == HuntEventKind.PerfectDodge && e.Side == 0) Perfects++;
                    if (e.Kind.ToString() == "Chain" && e.Side == 0) Chains++;
                    alive |= e.Kind == HuntEventKind.Hit || e.Kind == HuntEventKind.Skill || e.Kind == HuntEventKind.Ultimate || e.Kind == HuntEventKind.Pounce || e.Kind == HuntEventKind.PerfectDodge;
                }
                quiet = alive ? 0f : quiet + dt;
                worst = Math.Max(worst, quiet);
                if (quiet > 1f) Dead += dt;
            }
            Seconds.Add(s.Time);
            Quiet.Add(worst);
            Time += s.Time;
            Fights++;
        }

        public override string ToString()
        {
            Seconds.Sort();
            Quiet.Sort();
            return $"{Fights,4} trận · dài {Seconds.Average(),4:0}s (giữa {Seconds[Seconds.Count / 2],3:0}s, 90% dưới {Seconds[(int)(Seconds.Count * 0.9f)],3:0}s) · trúng {Hits / Time,4:0.0} đòn/giây · " +
                   $"mình ra {Moves * 10f / Time,4:0.0} chiêu/10s · {Ultimates / (float)Fights,3:0.0} tuyệt chiêu/trận · lướt {Rolls * 10f / Time,3:0.0}/10s (chuẩn {Perfects * 10f / Time,3:0.0}) · " +
                   $"liên chiêu {Chains * 10f / Time,3:0.0}/10s · im > 1s: {Dead * 100f / Time,3:0}% giờ, dài nhất (giữa) {Quiet[Quiet.Count / 2],3:0.0}s";
        }
    }

    public static void Run(string[] args)
    {
        int n = args.Length > 0 ? int.Parse(args[0]) : 6;
        var stats = new StatsConfig();
        var elements = new[] { BattleElement.Fire, BattleElement.Water, BattleElement.Light, BattleElement.Steel, BattleElement.Shadow };
        foreach (int stage in new[] { 0, 1, 2, 3, 4 })
        {
            var m = new Meter();
            for (int a = 0; a < 5; a++)
            for (int b = 0; b < 5; b++)
            for (int i = 0; i < n; i++)
            {
                BattleElement ea = stage < 3 ? BattleElement.None : elements[a], eb = stage < 3 ? BattleElement.None : elements[b];
                ulong seed = (ulong)(stage * 10000 + a * 1000 + b * 100 + i + 1);
                HunterStats At(BattleElement e) => HunterStats.From(StatsRules.Compute((EvolutionStage)stage, (AdultForm)(int)e, 1f, stats));
                var s = new DuelSimulation(At(ea), At(eb), new BattleKit(ea, stage, (int)Species.Cat, 0), new BattleKit(eb, stage, (int)Species.Cat, 0), seed);
                IDuelController p = new BotController(0.6f, seed * 3 + 1), q = new BotController(0.6f, seed * 5 + 2);
                m.Add(s, () => p.Think(s, 0), () => q.Think(s, 1));
            }
            Console.WriteLine($"1vs1 {(EvolutionStage)stage,-8}  {m}");
        }
        for (int block = 0; block < 10; block++)
        {
            var m = new Meter();
            for (int floor = block * 10 + 1; floor <= block * 10 + 10; floor++)
            for (int i = 0; i < n; i++)
            {
                ulong seed = TowerReference.Seed(floor, i);
                TowerFight t = TowerReference.Build(TowerBook.Get(floor), i, seed);
                IDuelController p = new BotController(0.6f, seed * 3 + 1);
                m.Add(t.Sim, () => p.Think(t.Sim, 0), () => t.Foe.Think(t.Sim, 1));
            }
            Console.WriteLine($"Tháp {block * 10 + 1,2}–{block * 10 + 10,-3}   {m}");
        }
    }
}
