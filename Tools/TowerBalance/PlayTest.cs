using System;
using System.Collections.Generic;
using System.Linq;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Pet;
using PawAI.Tests;

/// <summary>Đo đối thủ có đánh trả không: khoảng dài nhất / phần thời gian không ra đòn dù thấy bé và làm gì cũng được.</summary>
sealed class PassiveMeter
{
    public float Free, Idle, Away, AwayEdge, Longest, LongestEdge, LowTime, LowIdle, EdgeTime, EdgeIdle, Wall;
    public int Attacks, Over2, Over3, Bursts, Shoved, WonFights;
    public float HpLeft;
    public List<string> Gaps;   // đặt khác null thì ghi lại từng đoạn > 2,5 giây không ra đòn
    private float _since, _edgeSince, _gapFrom;
    private string _how = "";
    private float _px, _py;

    /// <summary>Gọi sau mỗi bước.</summary>
    public void Tick(DuelSimulation s, int foe, float dt)
    {
        DuelFighter f = s.Fighters[foe], me = s.Fighters[1 - foe];
        bool struck = false;
        foreach (DuelEvent e in s.Events)
        {
            if (e.Side != foe) continue;
            if (e.Kind == HuntEventKind.Slam && e.Value == (int)MonsterMove.Burst)
            {
                Bursts++;
                if (me.PullLeft > 0f) Shoved++;
            }
            struck |= e.Kind == HuntEventKind.Bite || e.Kind == HuntEventKind.Lunge || e.Kind == HuntEventKind.Pounce || e.Kind == HuntEventKind.Skill || e.Kind == HuntEventKind.Ultimate ||
                      e.Kind == HuntEventKind.Telegraph || e.Kind == HuntEventKind.Attack || e.Kind == HuntEventKind.Defend;
        }
        float vx = f.X - _px, vy = f.Y - _py, r = MathF.Sqrt(f.X * f.X + f.Y * f.Y);
        _px = f.X;
        _py = f.Y;
        bool blocked = f.BurstLeft > 0f || f.StunLeft > 0f || f.RoarLeft > 0f || me.Body.Invisible || !f.Alive || f.IsMonster && (f.Monster.StaggerLeft > 0f || f.Monster.RoarLeft > 0f || f.Monster.Phase == MonsterPhase.Stunned);
        bool busy = f.IsMonster && f.Monster.Phase != MonsterPhase.Approach;
        if (struck) Attacks++;
        if (struck || blocked || busy)
        {
            Close();
            if (!blocked) Free += dt;
            return;
        }
        Free += dt;
        if (_since <= 0f) _gapFrom = s.Time;
        _since += dt;
        if (Gaps != null && ((int)(_since * 30f)) % 15 == 0) _how += $" {s.Gap:0.0}m/{(f.IsMonster ? f.Monster.Cooldown.ToString("0.0") : f.Body.Action.ToString())}/{s.Config.ArenaRadius - f.Size - r:0.0}";
        bool edge = r + f.Size > s.Config.ArenaRadius - 0.6f;
        if (edge) _edgeSince += dt;
        bool idle = _since > 1f;
        if (idle) Idle += dt;
        if (f.Hp01 < 0.45f)
        {
            LowTime += dt;
            if (idle) LowIdle += dt;
        }
        if (edge)
        {
            EdgeTime += dt;
            if (idle) EdgeIdle += dt;
        }
        float dx = f.X - me.X, dy = f.Y - me.Y, d = MathF.Max(0.01f, MathF.Sqrt(dx * dx + dy * dy));
        bool wants = !f.IsMonster && (f.Body.MoveX * dx + f.Body.MoveY * dy) / d > 0.3f;
        if (wants || f.IsMonster && (vx * dx + vy * dy) / d > 0.01f)
        {
            Away += dt;
            if (edge) AwayEdge += dt;
        }
        if (wants && edge && MathF.Sqrt(vx * vx + vy * vy) < 1.2f * dt) Wall += dt;   // muốn chạy mà viền chặn: chạy tại chỗ
    }

    public void Close()
    {
        Longest = MathF.Max(Longest, _since);
        LongestEdge = MathF.Max(LongestEdge, _edgeSince);
        if (_since > 2f) Over2++;
        if (_since > 3f) Over3++;
        if (Gaps != null && _since > 2.5f) Gaps.Add($"{_gapFrom,5:0.0}s dài {_since:0.0}s:{_how}");
        _how = "";
        _since = _edgeSince = 0f;
    }
}

static class PlayTest
{
    /// <summary>play [n] [from] [to] [né 0..1] [1 = từng tầng, 2 = từng đoạn > 2,5 giây không ra đòn] [kiểu 0 chơi đủ / 1 buông tay / 2 vẽ hoài không né]</summary>
    public static void Run(string[] args)
    {
        int n = args.Length > 0 ? int.Parse(args[0]) : 10, from = args.Length > 1 ? int.Parse(args[1]) : 1, to = args.Length > 2 ? int.Parse(args[2]) : 100;
        float dodge = args.Length > 3 ? float.Parse(args[3], System.Globalization.CultureInfo.InvariantCulture) : 0.6f;
        bool detail = args.Length > 4 && args[4] == "1";
        var rows = new (string Name, int Floors, float Win, float Sec, PassiveMeter M, int Fights)[4];
        string[] groups = { "bé nhiễm bóng", "trùm bé nhiễm bóng", "quái", "trùm quái" };
        for (int g = 0; g < 4; g++) rows[g] = (groups[g], 0, 0f, 0f, new PassiveMeter(), 0);
        var lines = new string[to + 1];
        int style = args.Length > 5 ? int.Parse(args[5]) : 0;   // kiểu người chơi (PressStyle)
        bool gaps = args.Length > 4 && args[4] == "2";   // 2 = in từng đoạn > 2,5 giây đối thủ không ra đòn
        var gapLines = new List<string>[to + 1];
        var got = new (int G, float Win, float Sec, PassiveMeter M)[to + 1];
        var byElement = new float[to + 1, 5];   // thắng theo hệ bé mình (tầng có hệ)
        var byFoe = new Dictionary<BattleElement, (float W, int N)>();
        TowerBook.Get(1);   // sách tháp dựng 1 lần trước khi chia luồng
        System.Threading.Tasks.Parallel.For(from, to + 1, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = 3 }, floor =>
        {
            TowerFloor f = TowerBook.Get(floor);
            var sum = new PassiveMeter();
            float win = 0f, sec = 0f;
            for (int i = 0; i < n; i++)
            {
                ulong seed = TowerReference.Seed(floor, i);
                TowerFight t = TowerReference.Build(f, i, seed);
                var player = new PressingPlayer(seed * 11 + 5, dodge) { Style = (PressStyle)style };
                var m = new PassiveMeter { Gaps = gaps ? new List<string>() : null };
                DuelSimulation s = t.Sim;
                while (!s.IsOver)
                {
                    s.Apply(0, player.Think(s, 0));
                    s.Apply(1, t.Foe.Think(s, 1));
                    s.Step();
                    m.Tick(s, 1, s.Config.TickSeconds);
                }
                m.Close();
                if (gaps)
                    foreach (string g in m.Gaps) (gapLines[floor] ??= new List<string>()).Add($"  tầng {floor} {f.FoeName} trận {i}: {g}");
                if (s.Outcome == BattleOutcome.Win0)
                {
                    m.WonFights++;
                    m.HpLeft += s.Fighters[0].Hp01;
                    win++;
                    byElement[floor, i % 5]++;
                }
                if (!f.Monster && f.Stage > EvolutionStage.Baby)
                    lock (byFoe)
                    {
                        byFoe.TryGetValue(t.FoeElement, out var w);
                        byFoe[t.FoeElement] = (w.W + (s.Outcome == BattleOutcome.Win0 ? 1f : 0f), w.N + 1);
                    }
                sec += s.Time;
                Add(sum, m);
            }
            got[floor] = (f.Monster ? f.Boss ? 3 : 2 : f.Boss ? 1 : 0, win / n, sec / n, sum);
            lines[floor] = $"{floor,4} {(f.Boss ? "TRÙM" : f.Elite ? "t.anh" : ""),-6}{(f.Monster ? "[quái] " : "") + f.FoeName,-31} thắng {win / n * 100f,4:0}%  {sec / n,4:0}s  nghỉ tay {Pct(sum.Idle, sum.Free)}  máu thấp {Pct(sum.LowIdle, sum.LowTime)}  sát viền {Pct(sum.EdgeIdle, sum.EdgeTime)}  chạy {Pct(sum.Away, sum.Free)}  chạy tại chỗ {sum.Wall / n,4:0.0}s  lâu nhất {sum.Longest,4:0.0}s  >3s {sum.Over3 / (float)n,4:0.0} lần";
        });
        for (int floor = from; floor <= to; floor++)
        {
            if (detail) Console.WriteLine(lines[floor]);
            if (gapLines[floor] != null)
                foreach (string g in gapLines[floor]) Console.WriteLine(g);
            var x = got[floor];
            var row = rows[x.G];
            row.Floors++;
            row.Win += x.Win;
            row.Sec += x.Sec;
            Add(row.M, x.M);
            rows[x.G] = row;
        }
        Console.WriteLine($"Người chơi {new[] { "chơi đủ", "buông tay", "vẽ hoài không né" }[style]} (né {dodge:0.0}), {n} trận / tầng, tầng {from}–{to}");
        foreach (var r in rows)
        {
            if (r.Floors == 0) continue;
            float c = r.Floors * n;
            Console.WriteLine($"  {r.Name,-20} thắng {r.Win / r.Floors * 100f,4:0}%  {r.Sec / r.Floors,4:0}s  nghỉ tay {Pct(r.M.Idle, r.M.Free)}  máu thấp {Pct(r.M.LowIdle, r.M.LowTime)}  sát viền {Pct(r.M.EdgeIdle, r.M.EdgeTime)}  chạy {Pct(r.M.Away, r.M.Free)}  chạy tại chỗ {r.M.Wall / c,4:0.0}s  lâu nhất {r.M.Longest,4:0.0}s  >2s {r.M.Over2 / c,4:0.0}  >3s {r.M.Over3 / c,4:0.0} lần/trận  ra đòn {r.M.Attacks / Math.Max(1f, r.M.Free),4:0.00}/s  phá vây {r.M.Bursts / c:0.0} (trúng {(r.M.Bursts > 0 ? r.M.Shoved * 100f / r.M.Bursts : 0f):0}%)  thắng còn {r.M.HpLeft / Math.Max(1, r.M.WonFights) * 100f:0}% máu");
        }
        Elements(n, from, to, byElement, byFoe);
    }

    /// <summary>trace [tầng] [trận] [né]: in diễn biến 1 trận (đòn của đối thủ, khoảng cách, mép bãi) để xem vì sao nó đứng / chạy.</summary>
    public static void Trace(string[] args)
    {
        int floor = args.Length > 0 ? int.Parse(args[0]) : 10, i = args.Length > 1 ? int.Parse(args[1]) : 0;
        float dodge = args.Length > 2 ? float.Parse(args[2], System.Globalization.CultureInfo.InvariantCulture) : 0.6f;
        TowerFloor f = TowerBook.Get(floor);
        ulong seed = TowerReference.Seed(floor, i);
        TowerFight t = TowerReference.Build(f, i, seed);
        var player = new PressingPlayer(seed * 11 + 5, dodge);
        DuelSimulation s = t.Sim;
        float shown = 0f;
        while (!s.IsOver)
        {
            s.Apply(0, player.Think(s, 0));
            s.Apply(1, t.Foe.Think(s, 1));
            s.Step();
            DuelFighter o = s.Fighters[1];
            string ev = "";
            foreach (DuelEvent x in s.Events)
                if (x.Kind != HuntEventKind.Hit && x.Kind != HuntEventKind.Burn && x.Kind != HuntEventKind.Bite) ev += $" [{(x.Side == 1 ? "ĐỐI" : "bé")} {x.Kind}{(x.Kind == HuntEventKind.Telegraph || x.Kind == HuntEventKind.Attack || x.Kind == HuntEventKind.Slam ? ":" + (MonsterMove)x.Value : "")}]";
            if (ev == "" && s.Time - shown < 0.5f) continue;
            shown = s.Time;
            float r = MathF.Sqrt(o.X * o.X + o.Y * o.Y);
            string st = o.IsMonster ? $"{o.Monster.Phase} cd {o.Monster.Cooldown:0.0}" : o.Body.Action.ToString();
            Console.WriteLine($"{s.Time,5:0.0}s  máu {o.Hp01 * 100f,3:0}% / {s.Fighters[0].Hp01 * 100f,3:0}%  cách {s.Gap,4:0.0}  còn {s.Arena.EdgeAt(o.X, o.Y) - o.Size - r,3:0.0} m tới viền  {st,-20}{ev}");
        }
        Console.WriteLine(s.Outcome);
    }

    /// <summary>rates [n = 400]: % trận bé chuẩn (TowerReference: khỏe, đúng giai đoạn, bot tay nghề 0,6) thắng ở 100 tầng, in sẵn dạng mảng C# cho TowerOdds.Rates.</summary>
    public static void Rates(string[] args)
    {
        int n = args.Length > 0 ? int.Parse(args[0]) : 400;
        TowerBook.Rebuild();
        var rate = new int[TowerConfig.Floors];
        System.Threading.Tasks.Parallel.For(0, TowerConfig.Floors, k => rate[k] = (int)MathF.Round(TowerReference.Fight(k + 1, n) * 100f / n));
        for (int b = 0; b < 10; b++) Console.WriteLine("            " + string.Join(", ", rate.Skip(b * 10).Take(10)) + ",");
    }

    /// <summary>tap [n = 40] [tay nghề = 0.6]: % thắng từng khối 10 tầng khi bé chưa tập, nuôi vừa phải, tập đầy, tập đầy + đủ bí ngô (30/12/2026).</summary>
    public static void Trained(string[] args)
    {
        int n = args.Length > 0 ? int.Parse(args[0]) : 40;
        float skill = args.Length > 1 ? float.Parse(args[1], System.Globalization.CultureInfo.InvariantCulture) : TowerReference.Skill;
        var c = new StatsConfig();
        (string name, float points, int tonic)[] pets = { ("chưa tập", 0f, 0), ("vừa phải", -1f, 0), ("tập đầy", c.TrainingFull, 0), ("đầy + bí ngô", c.TrainingFull, c.TonicMax) };
        TowerBook.Rebuild();
        var wins = new int[pets.Length, TowerConfig.Floors];
        System.Threading.Tasks.Parallel.For(0, pets.Length * TowerConfig.Floors, job =>
        {
            int p = job / TowerConfig.Floors, f = job % TowerConfig.Floors;
            for (int i = 0; i < n; i++)
                if (TowerReference.Play(f + 1, i, skill, null, pets[p].points, pets[p].tonic).Outcome == BattleOutcome.Win0) wins[p, f]++;
        });
        Console.WriteLine($"% thắng, tay nghề {skill:0.0}: " + string.Join(" | ", pets.Select(p => p.name)));
        for (int b = 0; b < 10; b++)
            Console.WriteLine($"tầng {b * 10 + 1,2}-{b * 10 + 10,3}: " + string.Join(" | ", Enumerable.Range(0, pets.Length).Select(p => $"{Enumerable.Range(b * 10, 10).Sum(f => wins[p, f]) * 10f / n,4:0}")));
    }

    /// <summary>chinh [n = 120] [vòng = 7]: chia đôi khoảng (theo log) sức đánh đối thủ ở từng tầng tới khi bé chuẩn thắng đúng TowerConfig.TargetWin.</summary>
    public static void Fit(string[] args)
    {
        int n = args.Length > 0 ? int.Parse(args[0]) : 120, rounds = args.Length > 1 ? int.Parse(args[1]) : 7;
        var cfg = new TowerConfig();
        for (int i = 0; i < cfg.FloorAtk.Length; i++) cfg.FloorAtk[i] = 1f;
        TowerBook.Rebuild(cfg);
        var best = new float[TowerConfig.Floors];
        var got = new float[TowerConfig.Floors];
        System.Threading.Tasks.Parallel.For(0, TowerConfig.Floors, k =>
        {
            TowerFloor f = TowerBook.Get(k + 1);
            float was = f.AtkFactor;
            Seek(cfg.TargetWin(f), TowerReference.Skill, false);
            if (cfg.EasyWin(f) > 0f) Seek(cfg.EasyWin(f), TowerConfig.EasySkill, true);   // tầng đầu: người còn vụng cũng phải qua được, lấy số nào nhẹ hơn
            f.AtkFactor = was;
            void Seek(float want, float skill, bool cap)
            {
            float lo = MathF.Log(0.3f), hi = MathF.Log(5f), miss = 9f, pick = 1f, hit = 0f;
            for (int r = 0; r < rounds; r++)
            {
                float mid = (lo + hi) * 0.5f;
                f.AtkFactor = was * MathF.Exp(mid);
                int w = 0;
                for (int i = 0; i < n; i++)
                    if (TowerReference.Play(k + 1, i + 40, skill).Outcome == BattleOutcome.Win0) w++;
                float rate = (float)w / n;
                if (MathF.Abs(rate - want) < miss)
                {
                    miss = MathF.Abs(rate - want);
                    pick = MathF.Exp(mid);
                    hit = rate;
                }
                if (rate > want) lo = mid;
                else hi = mid;
            }
            if (cap && pick >= best[k]) return;
            if (cap && hit < want - 0.08f) Console.WriteLine($"  tầng {k + 1}: người vụng muốn {want * 100f:0}%, được {hit * 100f:0}%");
            best[k] = pick;
            if (!cap) got[k] = hit;
            }
        });
        for (int b = 0; b < 10; b++) Console.WriteLine("            " + string.Join(", ", best.Skip(b * 10).Take(10).Select(x => x.ToString("0.00", System.Globalization.CultureInfo.InvariantCulture) + "f")) + ",");
        for (int k = 0; k < TowerConfig.Floors; k++)
            if (MathF.Abs(got[k] - cfg.TargetWin(TowerBook.Get(k + 1))) > 0.06f) Console.WriteLine($"  tầng {k + 1}: muốn {cfg.TargetWin(TowerBook.Get(k + 1)) * 100f:0}%, được {got[k] * 100f:0}%");
    }

    /// <summary>pvp [n] [né]: 2 người chơi "dí" cùng chỉ số đấu nhau, thắng theo hệ — xem số 1vs1 còn cân khi 2 bên cùng lao vào đánh không.</summary>
    public static void Pvp(string[] args)
    {
        int n = args.Length > 0 ? int.Parse(args[0]) : 40;
        float dodge = args.Length > 1 ? float.Parse(args[1], System.Globalization.CultureInfo.InvariantCulture) : 0.6f;
        var stats = new StatsConfig();
        var elements = new[] { BattleElement.Fire, BattleElement.Water, BattleElement.Light, BattleElement.Steel, BattleElement.Shadow };
        for (int stage = 1; stage <= 4; stage++)
        {
            var win = new float[5];
            float secs = 0f;
            int games = 0;
            for (int a = 0; a < 5; a++)
                for (int b = 0; b < 5; b++)
                {
                    if (a == b) continue;
                    for (int i = 0; i < n; i++)
                    {
                        AdultForm fa = stage >= 3 ? (AdultForm)(int)elements[a] : AdultForm.None, fb = stage >= 3 ? (AdultForm)(int)elements[b] : AdultForm.None;
                        ulong seed = (ulong)(stage * 100000 + a * 9000 + b * 900 + i + 1);
                        var s = new DuelSimulation(HunterStats.From(StatsRules.Compute((EvolutionStage)stage, fa, 1f, stats)), HunterStats.From(StatsRules.Compute((EvolutionStage)stage, fb, 1f, stats)),
                                                   new BattleKit(elements[a], stage, (int)Species.Cat, 0), new BattleKit(elements[b], stage, (int)Species.Cat, 0), seed);
                        var p = new IDuelController[] { new PressingPlayer(seed * 3 + 1, dodge), new PressingPlayer(seed * 5 + 2, dodge) };
                        while (!s.IsOver)
                        {
                            for (int side = 0; side < 2; side++) s.Apply(side, p[side].Think(s, side));
                            s.Step();
                        }
                        float w = s.Outcome == BattleOutcome.Win0 ? 1f : s.Outcome == BattleOutcome.Draw ? 0.5f : 0f;
                        win[a] += w;
                        win[b] += 1f - w;
                        secs += s.Time;
                        games++;
                    }
                }
            Console.WriteLine($"  1vs1 dí nhau, {(EvolutionStage)stage}: Lửa {win[0] / (8f * n) * 100f:0}% Nước {win[1] / (8f * n) * 100f:0}% Sáng {win[2] / (8f * n) * 100f:0}% Thép {win[3] / (8f * n) * 100f:0}% Bóng {win[4] / (8f * n) * 100f:0}%  · {secs / games:0} giây");
        }
    }

    /// <summary>Thắng theo hệ bé mình (tầng bé nhiễm bóng / tầng quái) + theo hệ đối thủ.</summary>
    private static void Elements(int n, int from, int to, float[,] by, Dictionary<BattleElement, (float W, int N)> foes)
    {
        string[] names = { "Lửa", "Nước", "Sáng", "Thép", "Bóng" };
        for (int kind = 0; kind < 2; kind++)
        {
            string line = kind == 0 ? "  thắng theo hệ bé mình, gặp bé nhiễm bóng:" : "  gặp quái:";
            for (int e = 0; e < 5; e++)
            {
                float w = 0f, c = 0f;
                for (int f = Math.Max(from, 46); f <= to; f++)   // từ Adult bé mới có hệ
                {
                    if (TowerBook.Get(f).Monster != (kind == 1)) continue;
                    w += by[f, e];
                    c += n / 5f;
                }
                line += $" {names[e]} {(c > 0f ? w / c * 100f : 0f):0}%";
            }
            Console.WriteLine(line);
        }
        Console.WriteLine("  thắng khi đối thủ hệ: " + string.Join(" ", foes.OrderBy(x => (int)x.Key).Select(x => $"{names[(int)x.Key - 1]} {x.Value.W / Math.Max(1, x.Value.N) * 100f:0}%")));
    }

    private static string Pct(float a, float b) => $"{(b > 0.01f ? a / b * 100f : 0f),3:0}%";

    private static void Add(PassiveMeter t, PassiveMeter m)
    {
        t.Free += m.Free;
        t.Idle += m.Idle;
        t.Away += m.Away;
        t.AwayEdge += m.AwayEdge;
        t.LowTime += m.LowTime;
        t.LowIdle += m.LowIdle;
        t.EdgeTime += m.EdgeTime;
        t.EdgeIdle += m.EdgeIdle;
        t.Wall += m.Wall;
        t.Attacks += m.Attacks;
        t.Over2 += m.Over2;
        t.Bursts += m.Bursts;
        t.Shoved += m.Shoved;
        t.WonFights += m.WonFights;
        t.HpLeft += m.HpLeft;
        t.Over3 += m.Over3;
        t.Longest = MathF.Max(t.Longest, m.Longest);
        t.LongestEdge = MathF.Max(t.LongestEdge, m.LongestEdge);
    }
}
