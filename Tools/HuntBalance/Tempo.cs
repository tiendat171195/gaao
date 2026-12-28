using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using PawAI.Battle;
using PawAI.Pet;
using PawAI.Tests;

/// <summary>
/// Đo việc chậm quái lúc vẽ (Dat 29/12: chỉ map 1 còn chậm). Vẽ mất đúng bấy nhiêu giây thật như ngón tay người: người mới nắn nót 3 m bãi mỗi giây
/// (chữ V chừng 2 giây), tay thường 6 m, tay giỏi 11,4 m. Bé tự đánh do tay thường dạy 10 trận ngay ở map đó.
/// </summary>
static class Tempo
{
    private sealed class Sum
    {
        public int Fights, Wins, Untouched;
        public double Hurts, Hp, Time, DrawShare, StrokeTime;

        public void Add(Sum o)
        {
            Fights += o.Fights; Wins += o.Wins; Untouched += o.Untouched;
            Hurts += o.Hurts; Hp += o.Hp; Time += o.Time; DrawShare += o.DrawShare; StrokeTime += o.StrokeTime;
        }
    }

    public static readonly string[] Names = { "mới, nắn nót", "tay thường", "tay giỏi", "bé tự đánh", "mới, vẽ nhanh", "bé do tay giỏi dạy" };

    private static HuntHand HandOf(int who)
    {
        HuntHand h = HuntHand.Of(who == 0 || who == 4 ? 0.1f : who == 1 || who == 3 ? 0.5f : 0.9f);
        h.Pace = who == 0 ? 3f : who == 1 || who == 3 ? 6f : 0f;
        return h;
    }

    public static void Run(string[] a)
    {
        int runs = a.Length > 0 ? int.Parse(a[0]) : 24;
        BattleElement element = a.Length > 1 ? Enum.Parse<BattleElement>(a[1]) : BattleElement.Light;
        string[] tweak = a.Skip(2).Where(x => x.Contains('=')).ToArray();
        bool each = a.Contains("màn");
        string at = a.FirstOrDefault(x => x.StartsWith("cắn:"));   // "cắn:1,0.8,...": thử nhân sức cắn từng map (chỉ bên "nay")
        float[] atk = at == null ? new float[0] : at.Substring(4).Split(',').Select(x => float.Parse(x, System.Globalization.CultureInfo.InvariantCulture)).ToArray();
        HuntConfig Make(int slowMaps)
        {
            var c = new HuntConfig();
            c.Path.SlowDrawMaps = slowMaps;
            foreach (string kv in tweak)
            {
                string[] p = kv.Split('=');
                object on = typeof(HuntPathConfig).GetField(p[0]) != null ? c.Path : (object)c;
                System.Reflection.FieldInfo fi = on.GetType().GetField(p[0]);
                fi.SetValue(on, fi.FieldType == typeof(int) ? (object)int.Parse(p[1]) : float.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture));
            }
            return c;
        }

        HuntSimulation New(int stage, ulong seed, int slowMaps)
        {
            HuntPlan plan = HuntRig.GameStage(stage, element, out HunterStats pet, out BattleKit kit);
            if (slowMaps == 1 && atk.Length > 0) plan.PathAtk *= atk[stage / 10];
            return new HuntSimulation(plan, pet, seed, Make(slowMaps), kit);
        }

        var got = new Sum[2, 6, 100];
        Parallel.For(0, 1200, job =>
        {
            int age = job / 600, who = job / 100 % 6, stage = job % 100, slow = age == 0 ? 10 : 1;
            HuntStyle style = null;
            if (who == 3 || who == 5)
            {
                style = new HuntStyle();
                OwnerRules.Fix(style);
                for (int f = 0; f < 10; f++)   // dạy ngay ở map này, trải đều các màn
                {
                    HuntSimulation t = New(stage / 10 * 10 + f, 900UL + (ulong)f, slow);
                    SessionPlayer.Teach(t, new HuntRecorder(style), HandOf(who), 900UL + (ulong)f);
                    HuntLearn.Credit(style, false, t.Outcome == HuntOutcome.Won, t.ScoreHp01);
                }
            }
            var s = new Sum();
            for (int i = 0; i < runs; i++)
            {
                HuntSimulation sim = New(stage, (ulong)(1000 + i * 7919 + stage * 31), slow);
                var bot = new HuntPathBot(who == 3 || who == 5 ? HuntPilot.HandOf(style) : HandOf(who), (ulong)(77 + i));
                double drawn = 0;
                while (sim.Outcome == HuntOutcome.None)
                {
                    bot.Act(sim, sim.Config.TickSeconds);
                    if (sim.Drawing) drawn += sim.Config.TickSeconds;
                    sim.Step();
                }
                s.Fights++;
                s.Hurts += sim.Hurts;
                s.Time += sim.Time;
                s.DrawShare += drawn / sim.Time;
                s.StrokeTime += drawn / Math.Max(1, sim.Strokes);
                if (sim.Hurts == 0) s.Untouched++;
                if (sim.Outcome != HuntOutcome.Won) continue;
                s.Wins++;
                s.Hp += sim.Hunter.Hp01;
            }
            got[age, who, stage] = s;
        });

        string Cell(Sum s) => $"thắng {100.0 * s.Wins / s.Fights,3:0}% · trúng {s.Hurts / s.Fights,4:0.0} đòn · không trúng {100.0 * s.Untouched / s.Fights,3:0}% · máu {(s.Wins > 0 ? 100 * s.Hp / s.Wins : 0),3:0}% · {s.Time / s.Fights,3:0}s";
        for (int who = 0; who < 6; who++)
        {
            Console.WriteLine("== " + Names[who]);
            for (int map = 0; map < 10; map++)
            {
                var t = new[] { new Sum(), new Sum() };
                for (int age = 0; age < 2; age++)
                    for (int n = 0; n < 10; n++) t[age].Add(got[age, who, map * 10 + n]);
                Console.WriteLine($"map {map + 1,2} | trước {Cell(t[0])} | nay {Cell(t[1])} | vẽ {100 * t[1].DrawShare / t[1].Fights:0}% trận, {t[1].StrokeTime / t[1].Fights:0.0}s/nét");
                if (!each) continue;
                var line = new StringBuilder("       thắng từng màn, nay:");
                for (int n = 0; n < 10; n++) line.Append($" {100 * got[1, who, map * 10 + n].Wins / runs}");
                line.Append(" | trước:");
                for (int n = 0; n < 10; n++) line.Append($" {100 * got[0, who, map * 10 + n].Wins / runs}");
                Console.WriteLine(line);
            }
        }
    }
}
