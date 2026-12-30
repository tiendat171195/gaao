using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Pet;
using PawAI.Tests;

/// <summary>
/// % thắng từng map theo lực chiến của bé (Dat 29/12: "còn tùy vào lực chiến của bé nữa chứ, bé mạnh lên thì qua màn sau dễ hơn. Còn bé child thì tới chương 3 là khó là đúng").
/// </summary>
static class PowerTable
{
    private static readonly (string name, int grown, float k, int tonic, float trained)[] Pets =
    {
        // điểm tập: 0 = chưa tập, -1 = nuôi vừa phải ở tuổi đó (StatsConfig.TrainingNormal), 600 = đầy
        ("kém 1 tuổi", -1, 1f, 0, -1f), ("đúng tuổi, chưa tập", 0, 1f, 0, 0f), ("đúng tuổi, vừa phải", 0, 1f, 0, -1f), ("đúng tuổi, tập đầy", 0, 1f, 0, 600f),
        ("tập đầy + bí ngô", 0, 1f, 10, 600f), ("hơn 1 tuổi", 1, 1f, 0, -1f),
    };

    private static readonly (string name, int hand, bool auto)[] Hands = { ("tay thường", 1, false), ("người mới, nắn nót", 0, false), ("bé tự đánh", 3, true) };

    public static void Run(string[] a)
    {
        int runs = a.Length > 0 ? int.Parse(a[0]) : 12;
        BattleElement e = a.Length > 1 ? Enum.Parse<BattleElement>(a[1]) : BattleElement.Light;
        var adv = new AdventureConfig();
        var knobs = new List<(FieldInfo f, string v)>();
        foreach (string kv in a.Skip(2).Where(x => x.Contains('=')))
        {
            string[] p = kv.Split('=');
            FieldInfo m = typeof(AdventureConfig).GetField(p[0]);
            if (m != null) m.SetValue(adv, m.FieldType == typeof(float[]) ? p[1].Split(',').Select(F).ToArray() : (object)F(p[1]));
            else knobs.Add((typeof(HuntPathConfig).GetField(p[0]), p[1]));
        }
        HuntConfig Cfg()
        {
            var c = new HuntConfig();
            foreach ((FieldInfo f, string v) in knobs) f.SetValue(c.Path, f.FieldType == typeof(int) ? (object)int.Parse(v) : F(v));
            return c;
        }
        StatsConfig stats = GameConfig.CreateDefault().Stats;

        bool Fits(int stage, int pet)
        {
            int age = (int)AdventureConfig.StageFor(stage) + Pets[pet].grown;
            return age >= 0 && age <= 4 && (stage < 30 || age >= 3);   // map 4 trở đi cần bé có hệ
        }

        HuntSimulation New(int stage, int pet, ulong seed)
        {
            HuntPlan plan = HuntRig.Stage(stage, e, out _, out BattleKit kit, Pets[pet].grown, adv);
            int age = (int)AdventureConfig.StageFor(stage) + Pets[pet].grown;
            PetStats s = StatsRules.Compute((EvolutionStage)age, age >= 3 ? (AdultForm)(int)e : AdultForm.None, Pets[pet].k, stats, Pets[pet].tonic,
                                          Pets[pet].trained < 0f ? stats.TrainingNormal[age] : Pets[pet].trained);
            return new HuntSimulation(plan, HunterStats.From(s), seed, Cfg(), kit);
        }

        var wins = new int[Hands.Length, Pets.Length, 100];
        var hp = new double[Hands.Length, Pets.Length, 100];
        Parallel.For(0, Hands.Length * Pets.Length * 100, job =>
        {
            int stage = job % 100, pet = job / 100 % Pets.Length, h = job / 100 / Pets.Length;
            if (!Fits(stage, pet)) return;
            HuntHand hand = Tempo.HandOf(Hands[h].hand);
            if (Hands[h].auto)
            {
                var style = new HuntStyle();
                OwnerRules.Fix(style);
                for (int f = 0; f < 10; f++)
                {
                    HuntSimulation t = New(Fits(stage / 10 * 10 + f, pet) ? stage / 10 * 10 + f : stage, pet, 900UL + (ulong)f);
                    SessionPlayer.Teach(t, new HuntRecorder(style), Tempo.HandOf(Hands[h].hand), 900UL + (ulong)f);
                    HuntLearn.Credit(style, false, t.Outcome == HuntOutcome.Won, t.ScoreHp01);
                }
                hand = HuntPilot.HandOf(style);
            }
            for (int i = 0; i < runs; i++)
            {
                HuntSimulation sim = New(stage, pet, (ulong)(1000 + i * 7919 + stage * 31));
                if (HuntPathBot.Play(sim, new HuntPathBot(hand, (ulong)(77 + i)), out float left) != HuntOutcome.Won) continue;
                wins[h, pet, stage]++;
                hp[h, pet, stage] += left;
            }
        });

        for (int h = 0; h < Hands.Length; h++)
        {
            Console.WriteLine("== " + Hands[h].name + " (% thắng, máu còn khi thắng): " + string.Join(" | ", Pets.Select(p => p.name)));
            for (int map = 0; map < 10; map++)
            {
                var cells = new List<string>();
                for (int p = 0; p < Pets.Length; p++)
                {
                    int n = 0, w = 0;
                    double left = 0;
                    for (int s = map * 10; s < map * 10 + 10; s++)
                    {
                        if (!Fits(s, p)) continue;
                        n += runs;
                        w += wins[h, p, s];
                        left += hp[h, p, s];
                    }
                    cells.Add(n == 0 ? "   –    " : $"{100.0 * w / n,3:0} ({(w > 0 ? 100 * left / w : 0),2:0})");
                }
                Console.WriteLine($"map {map + 1,2} | " + string.Join(" | ", cells));
            }
        }
    }

    private static float F(string v) => float.Parse(v, CultureInfo.InvariantCulture);
}
