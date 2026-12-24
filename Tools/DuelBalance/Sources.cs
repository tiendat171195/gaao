using System;
using System.Collections.Generic;
using System.Linq;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Pet;
using PawAI.Tests;

/// <summary>nguon [trận/cặp]: máu 1 bé lấy của đối thủ mỗi trận đến từ đâu (theo loại đòn), đỡ được bao nhiêu, hồi bao nhiêu — xem 1 hệ mạnh / yếu vì cái gì.</summary>
static class Sources
{
    public static void Run(int n, Func<DuelConfig> config, Func<int, BattleElement, HunterStats> stats)
    {
        var elements = new[] { BattleElement.Fire, BattleElement.Water, BattleElement.Light, BattleElement.Steel, BattleElement.Shadow };
        for (int stage = 2; stage <= 4; stage++)
            foreach (BattleElement e in elements)
            {
                var by = new Dictionary<string, (float Sum, int N)>();
                float secs = 0f, heal = 0f, shield = 0f, hp = 0f;
                int games = 0, stun = 0;
                foreach (BattleElement o in elements)
                    for (int i = 0; i < n && o != e; i++)
                    {
                        ulong seed = (ulong)(stage * 7000 + (int)e * 900 + (int)o * 100 + i);
                        var s = new DuelSimulation(stats(stage, e), stats(stage, o), new BattleKit(e, stage, (int)Species.Cat, 0), new BattleKit(o, stage, (int)Species.Cat, 0), seed, config());
                        var p = new IDuelController[] { new PressingPlayer(seed * 3 + 1), new PressingPlayer(seed * 5 + 2) };
                        float was = s.Fighters[1].Body.Hp;
                        hp = s.Fighters[0].Body.MaxHp;
                        while (!s.IsOver)
                        {
                            for (int k = 0; k < 2; k++) s.Apply(k, p[k].Think(s, k));
                            s.Step();
                            foreach (DuelEvent x in s.Events)
                            {
                                if (x.Side != 0) continue;
                                if (x.Kind == HuntEventKind.Healed) heal += x.Amount;
                                if (x.Kind == HuntEventKind.Shielded) shield += x.Amount;
                                if (x.Kind == HuntEventKind.PetHurt && x.Value == 1) stun++;
                                if (x.Kind != HuntEventKind.Hit && x.Kind != HuntEventKind.Burn) continue;
                                string key = x.Kind == HuntEventKind.Burn ? "Cháy" : ((HuntLook)x.Value).ToString();
                                by.TryGetValue(key, out var v);
                                by[key] = (v.Sum + x.Amount, v.N + 1);
                            }
                        }
                        secs += s.Time;
                        games++;
                    }
                Console.WriteLine($"{(EvolutionStage)stage,-9}{e,-7}{secs / games,3:0}s máu {hp,5:0} | mỗi trận: đỡ {shield / games,4:0} hồi {heal / games,4:0} | " +
                                  string.Join(" · ", by.OrderByDescending(x => x.Value.Sum).Select(x => $"{x.Key} {x.Value.Sum / games:0} ({(float)x.Value.N / games:0.0}×{x.Value.Sum / x.Value.N:0})")));
            }
    }
}
