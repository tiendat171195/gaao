using System;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Đồ nghề chung cho các test Săn quái: chạy theo hướng, tung chiêu vào 1 con, dựng đúng màn thật với bé đúng tuổi.</summary>
    internal static class HuntRig
    {
        /// <summary>Chạm bãi cách bé (dx, dy) mét: bé chạy tới đó.</summary>
        public static void Go(this HuntSimulation s, float dx, float dy) => s.MoveTo(s.Hunter.X + dx, s.Hunter.Y + dy);

        public static bool SkillAt(this HuntSimulation s, HuntMonster m) => s.Skill(m.X, m.Y);
        public static bool UltimateAt(this HuntSimulation s, HuntMonster m) => s.Ultimate(m.X, m.Y);

        public static BattleKit Cat(int stage, BattleElement e = BattleElement.None) => new BattleKit(stage == 0 ? BattleElement.None : e, stage, (int)Species.Cat, 0);

        /// <summary>Màn thật thứ `stage` (0..17 = 1-1..3-6). `grown` = bé lớn hơn (+) / nhỏ hơn (-) giai đoạn của màn mấy bậc.</summary>
        public static HuntPlan Stage(int stage, BattleElement e, out HunterStats pet, out BattleKit kit, int grown = 0)
        {
            StatsConfig cfg = GameConfig.CreateDefault().Stats;
            var adv = new AdventureConfig();
            int r = stage / 6, n = stage % 6 + 1;
            EvolutionStage of = adv.ChapterStages[r][n - 1];
            int ps = Math.Max(0, Math.Min(4, (int)of + grown));
            pet = HunterStats.From(StatsRules.Compute((EvolutionStage)ps, ps >= 3 ? (AdultForm)(int)e : AdultForm.None, 1f, cfg));
            kit = Cat(ps, e);
            PetStats m = StatsRules.Compute(of, AdultForm.None, 1f, cfg);
            float f = adv.StageFactors[n - 1];
            m.Hp *= f;
            m.Atk *= f;
            m.Def *= f;
            m.Spd *= f;
            return HuntPlan.Create(r, n, n == 6, m);
        }

        public static string Code(int stage) => (stage / 6 + 1) + "-" + (stage % 6 + 1);
    }

    /// <summary>Chủ (máy) chơi qua HuntSession như ngón tay thật: vẽ, chạm, bão nét đều đi qua phiên săn nên bé ngồi xem mà học.</summary>
    internal static class SessionPlayer
    {
        public static void Play(HuntSession s, float skill, ulong seed, Func<bool> stop = null, Action each = null) => Play(s, HuntHand.Of(skill), seed, stop, each);

        public static void Play(HuntSession s, HuntHand hand, ulong seed, Func<bool> stop = null, Action each = null)
        {
            var bot = new HuntPathBot(hand, seed);
            var stroke = new HuntStroke();
            float dt = s.Sim.Config.TickSeconds, left = 0f, took = 0f;
            bool drawing = false;
            for (int i = 0; i < 20000 && !s.Finished && (stop == null || !stop()); i++)
            {
                if (s.Sim.StormReady && s.StartStorm()) drawing = false;
                if (s.Sim.Storming)
                {
                    if (bot.StormFinger(s.Sim, dt, out float x, out float y)) s.StormMove(x, y);
                }
                else if (drawing)
                {
                    if ((left -= dt) <= 0f)
                    {
                        drawing = false;
                        stroke.Clear();
                        foreach (PathPoint p in bot.Plan) stroke.Add(p.X, p.Y, s.Sim.InkReach, s.Sim.Config.Path.StrokeMax);
                        s.Stroke(stroke, took);
                        bot.Rest();
                    }
                }
                else if (bot.Think(s.Sim, dt, out took))
                {
                    drawing = true;
                    left = took;
                    s.Draw(true);
                }
                else if (bot.Tap(s.Sim, dt, out PathPoint to)) s.MoveTo(to.X, to.Y);
                s.Update(dt);
                each?.Invoke();
            }
        }

        /// <summary>Như <see cref="Play(HuntSession,HuntHand,ulong,Func{bool},Action)"/> nhưng đánh thẳng trong mô phỏng, `rec` ngồi xem.</summary>
        public static void Teach(HuntSimulation sim, HuntRecorder rec, HuntHand hand, ulong seed)
        {
            var bot = new HuntPathBot(hand, seed);
            var stroke = new HuntStroke();
            float dt = sim.Config.TickSeconds, left = 0f, took = 0f;
            bool drawing = false;
            while (sim.Outcome == HuntOutcome.None)
            {
                if (sim.StormReady && sim.StartStorm()) drawing = false;
                if (sim.Storming)
                {
                    if (bot.StormFinger(sim, dt, out float x, out float y)) sim.StormMove(x, y);
                }
                else if (drawing)
                {
                    if ((left -= dt) <= 0f)
                    {
                        drawing = false;
                        stroke.Clear();
                        foreach (PathPoint p in bot.Plan) stroke.Add(p.X, p.Y, sim.InkReach, sim.Config.Path.StrokeMax);
                        rec.Stroked(sim, sim.CanStroke(stroke, took) ? sim.Plot(stroke, took) : null, stroke.Length, took);
                        sim.Stroke(stroke, took);
                        bot.Rest();
                    }
                }
                else if (bot.Think(sim, dt, out took))
                {
                    drawing = true;
                    left = took;
                    sim.SetDrawing(true);
                }
                else if (bot.Tap(sim, dt, out PathPoint to) && sim.MoveTo(to.X, to.Y)) rec.Tapped();
                rec.Observe(sim, dt);
                sim.Step();
                foreach (HuntEvent e in sim.Events) rec.Saw(e);
            }
        }
    }
}
