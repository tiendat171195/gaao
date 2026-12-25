using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>
    /// G70 "Vẽ đường săn" (bản thử chương 1): nét vẽ + mực, lao chém theo đường, nhát kết, vuốt né, khoanh gom đàn, hái quả bằng 1 nét,
    /// kịch bản 6 màn, phần thưởng bằng kiểu cũ, độ khó đo bằng người chơi máy; kiểu cũ không đổi.
    /// </summary>
    public class HuntPathTests
    {
        private static readonly HunterStats Pet = new HunterStats { Hp = 100f, Atk = 10f, Def = 10f, Spd = 10f, Crit = 0f };

        private static BattleKit Cat(int stage, BattleElement e = BattleElement.None) => new BattleKit(e, stage, (int)Species.Cat, 0);

        /// <summary>1 đợt `n` chất nhờn trâu (không chết giữa nét) đứng yên, đặt đâu nằm đó.</summary>
        private static HuntSimulation Field(int n, BattleKit kit, out List<HuntMonster> m, HuntConfig cfg = null)
        {
            var p = new HuntPlan { RefHp = 4000f, RefAtk = 10f, RefDef = 10f, RefSpd = 10f, Title = "test" };
            var w = new HuntWave();
            for (int i = 0; i < n; i++) w.Spawns.Add(new HuntSpawn { Kind = MonsterKind.Slime, Side = 1, Delay = 0.02f });
            p.Waves.Add(w);
            var s = new HuntSimulation(p, Pet, 3, cfg ?? HuntPathConfig.Create(), kit);
            for (int i = 0; i < 600 && s.Monsters.Count < n; i++) s.Step();
            m = s.Monsters.ToList();
            foreach (HuntMonster x in m)
            {
                x.Entered = true;
                x.Cooldown = 99f;
                x.StunLeft = 99f;
                x.Phase = MonsterPhase.Stunned;
                x.X = 5f;
                x.Y = -5f;
            }
            s.Hunter.X = -3f;
            s.Hunter.Y = 0f;
            return s;
        }

        private static HuntStroke Line(float max, params float[] xy)
        {
            var s = new HuntStroke();
            for (int i = 0; i + 1 < xy.Length; i += 2) s.Add(xy[i], xy[i + 1], max);
            return s;
        }

        private static HuntStroke Circle(float cx, float cy, float r, float turns = 1f, float ink = float.MaxValue, float roundMax = 0f, float wobble = 0f)
        {
            var s = new HuntStroke();
            for (int i = 0; i <= 40; i++)
            {
                double a = i / 40.0 * Math.PI * 2 * turns;
                float k = r + wobble * (float)Math.Sin(a * 5);
                s.Add(cx + (float)Math.Cos(a) * k, cy + (float)Math.Sin(a) * k, ink, roundMax);
            }
            return s;
        }

        private static List<HuntEvent> Steps(HuntSimulation s, float seconds)
        {
            var all = new List<HuntEvent>();
            for (float t = 0f; t < seconds && s.Outcome == HuntOutcome.None; t += s.Config.TickSeconds)
            {
                s.Step();
                all.AddRange(s.Events);
            }
            return all;
        }

        /// <summary>Chạy tới lúc bé vừa đi hết nét (sau đó bé lại tự đánh nên sẽ rời chỗ).</summary>
        private static bool RunOut(HuntSimulation s)
        {
            for (int i = 0; i < 5 && !s.Hunter.OnPath; i++) s.Step();
            bool ran = s.Hunter.OnPath;
            for (int i = 0; i < 60 && s.Hunter.OnPath; i++) s.Step();
            return ran && !s.Hunter.OnPath;
        }

        private static int Count(List<HuntEvent> e, HuntEventKind k) => e.Count(x => x.Kind == k);

        // ------------------------------------------------------------------ nét vẽ + mực

        [Test]
        public void Stroke_StopsExactlyWhereInkRunsOut()
        {
            HuntStroke s = Line(3f, 0f, 0f, 2f, 0f, 9f, 0f);
            Assert.IsTrue(s.Dry);
            Assert.AreEqual(3f, s.Length, 0.01f);
            Assert.AreEqual(3f, s[s.Count - 1].X, 0.01f);
            Assert.IsFalse(s.Add(9f, 9f, 3f), "hết mực: kéo tiếp cũng không dài thêm");
            s.Clear();
            Assert.IsFalse(s.Dry);
            Assert.AreEqual(0, s.Count);
        }

        [Test]
        public void Ink_LongStrokeIsCheaperPerMetre_AndReachUndoesCost()
        {
            var c = new HuntPathConfig();
            Assert.AreEqual(3f, c.InkCost(3f), 1e-4f);
            Assert.Less(c.InkCost(10f), 10f, "nét dài rẻ dần: đủ mực khoanh trọn 1 vòng");
            foreach (float ink in new[] { 1f, 4f, 6f, 8f }) Assert.AreEqual(ink, c.InkCost(c.InkReach(ink)), 1e-3f, "mực " + ink);
            Assert.AreEqual(c.StrokeMax, c.InkReach(c.InkMax), 1e-4f, "đầy mực cũng không vẽ dài vô tận");
        }

        [Test]
        public void DrawingPastTheInk_IsRemembered_ButAPlainLineStopsWhereItRanOut()
        {
            var c = new HuntPathConfig();
            HuntStroke s = Circle(0f, 0f, 1.4f, 1f, 5f, c.StrokeMax);
            Assert.IsTrue(s.Dry);
            Assert.Greater(s.Count, s.InkCount);
            Assert.AreEqual(5f, s.InkLength, 0.05f);
            Assert.AreEqual(Shape.Circle, s.Read(c), "hết mực giữa chừng vẫn đọc ra vòng tròn");
            Assert.IsTrue(s.FindLoop(c, out _, out _));
            s.Cut();
            Assert.AreEqual(5f, s.Length, 0.05f);
            Assert.AreEqual(s.InkCount, s.Count);
        }

        [Test]
        public void ShapesCanBeDrawn_EvenWithNoInkLeft_PlainStrokesCannot()
        {
            HuntSimulation s = Field(1, Cat(0), out _);
            while (s.Ink >= s.Config.Path.InkMinCost)
            {
                Assert.IsTrue(s.Stroke(Line(s.InkReach, -3f, 0f, 3f, 0f), 0.5f));
                s.Step();
            }
            Assert.IsFalse(s.Stroke(Line(s.InkReach, -3f, 0f, 3f, 0f), 0.5f), "hết mực");
            var v = new HuntStroke();
            for (int i = 0; i <= 20; i++) v.Add(-1.5f + i * 0.15f, 2f - (10 - Math.Abs(i - 10)) * 0.25f, s.InkReach, s.Config.Path.StrokeMax);
            HuntRoute r = s.Plot(v, 0.6f);
            Assert.AreEqual(Shape.V, r.Shape);
            Assert.IsTrue(r.Whole && r.Strike);
            Assert.IsTrue(s.Stroke(v, 0.6f), "vẽ ra hình thì vẫn được");
        }

        [Test]
        public void Loop_IsFoundInRoughCircles_ButNotInLinesOrZigzags()
        {
            var c = new HuntPathConfig();
            Assert.IsTrue(Circle(1f, 1f, 1.3f).FindLoop(c, out _, out _), "tròn đều");
            Assert.IsTrue(Circle(1f, 1f, 1.3f, 1.25f).FindLoop(c, out _, out _), "vẽ lố thêm 1/4 vòng");
            Assert.IsTrue(Circle(1f, 1f, 1.3f, 0.93f).FindLoop(c, out _, out _), "hở 1 chút");
            Assert.IsTrue(Circle(1f, 1f, 1.5f, 1f, float.MaxValue, 0f, 0.15f).FindLoop(c, out _, out _), "méo, tay run");
            Assert.IsFalse(Circle(1f, 1f, 1.3f, 0.6f).FindLoop(c, out _, out _), "mới hơn nửa vòng");
            Assert.IsFalse(Line(99f, -4f, 0f, 4f, 0.5f).FindLoop(c, out _, out _), "đường thẳng");
            Assert.IsFalse(Line(99f, 0f, 0f, 3f, 0f, 0f, 0.3f, 3f, 0.6f).FindLoop(c, out _, out _), "vẽ qua vẽ lại");
        }

        // ------------------------------------------------------------------ lao chém

        [Test]
        public void DrawThroughCrowd_CutsEachOne_ThenFinishesAllAtOnce()
        {
            HuntSimulation s = Field(4, Cat(0), out List<HuntMonster> m);
            for (int i = 0; i < 3; i++)
            {
                m[i].X = -1f + i * 1.5f;
                m[i].Y = 0.1f;
            }
            float away = m[3].Hp;
            Assert.IsTrue(s.Stroke(Line(99f, -2.5f, 0f, 3.5f, 0f), 0.6f));
            List<HuntEvent> e = Steps(s, 0.9f);
            CollectionAssert.AreEqual(new[] { m[0].Id, m[1].Id, m[2].Id }, e.Where(x => x.Kind == HuntEventKind.Slash).Select(x => x.Monster).ToArray(), "đúng thứ tự trên đường");
            HuntEvent sweep = e.First(x => x.Kind == HuntEventKind.Sweep);
            Assert.AreEqual(3, sweep.Value);
            Assert.AreEqual(3, s.BestSweep);
            List<HuntEvent> last = e.Where(x => x.Kind == HuntEventKind.Hit && (x.Tag & HuntHitTag.Finisher) != 0).ToList();
            CollectionAssert.AreEquivalent(new[] { m[0].Id, m[1].Id, m[2].Id }, last.Select(x => x.Monster).ToArray(), "nhát kết trúng đúng 3 con vừa chém");
            Assert.AreEqual(away, m[3].Hp, "con ngoài đường không sao");
        }

        [Test]
        public void MoreMonstersInOneStroke_HurtEachOfThemMore()
        {
            float PerMonster(int n)
            {
                HuntSimulation s = Field(n, Cat(0), out List<HuntMonster> m);
                for (int i = 0; i < n; i++)
                {
                    m[i].X = -2f + i * 1.1f;
                    m[i].Y = 0f;
                }
                s.Stroke(Line(99f, -2.5f, 0f, -1f + n * 1.1f, 0f), 0.6f);
                return Steps(s, 1f).Where(x => x.Kind == HuntEventKind.Hit && (x.Tag & HuntHitTag.Finisher) != 0).Average(x => x.Amount);
            }
            Assert.Greater(PerMonster(5), PerMonster(2) * 1.25f);
        }

        [Test]
        public void SingleMonster_IsCut_WithoutFinisher()
        {
            HuntSimulation s = Field(1, Cat(0), out List<HuntMonster> m);
            m[0].X = 0f;
            m[0].Y = 0f;
            float hp = m[0].Hp;
            s.Stroke(Line(99f, -2.5f, 0f, 2f, 0f), 0.5f);
            List<HuntEvent> e = Steps(s, 0.5f);
            Assert.AreEqual(1, Count(e, HuntEventKind.Slash));
            Assert.AreEqual(0, Count(e, HuntEventKind.Sweep));
            Assert.Less(m[0].Hp, hp);
        }

        [Test]
        public void RunningAlongThePath_CannotBeHurt_AndEndsWhereTheLineEnds()
        {
            HuntSimulation s = Field(1, Cat(0), out _);
            s.Stroke(Line(99f, -3f, 0f, -1f, 2f, 1f, 0f), 0.5f);
            Assert.IsTrue(RunOut(s));
            Assert.AreEqual(1f, s.Hunter.X, 0.25f);
            Assert.AreEqual(0f, s.Hunter.Y, 0.25f);
            Assert.AreEqual(0, s.Hurts);
        }

        [Test]
        public void Stroke_CostsInk_RefillsWhenNotRunning_AndTinyTapIsIgnored()
        {
            HuntSimulation s = Field(1, Cat(0), out _);
            float full = s.Ink;
            Assert.IsFalse(s.Stroke(Line(99f, 0f, 0f, 0.2f, 0f), 0.1f), "chấm 1 cái không tính là nét");
            Assert.AreEqual(full, s.Ink, 1e-4f, "và không tốn mực");
            Assert.IsTrue(s.Stroke(Line(99f, -3f, 0f, 1f, 0f), 0.5f));
            Assert.AreEqual(full - s.Config.Path.InkCost(4f), s.Ink, 0.05f);
            Steps(s, 1f + s.Config.Path.InkMax / s.Config.Path.InkRegen);
            Assert.AreEqual(full, s.Ink, 1e-3f);
        }

        // ------------------------------------------------------------------ lúc đang vẽ

        [Test]
        public void WhileDrawing_MonstersCrawl_ButNotForever()
        {
            HuntSimulation s = Field(1, Cat(0), out _);
            s.SetDrawing(true);
            s.Step();
            Assert.AreEqual(s.Config.Path.DrawScale, s.DrawScaleNow, 1e-3f);
            Steps(s, s.Config.Path.DrawSeconds + s.Config.Path.DrawFade + 0.2f);
            Assert.IsTrue(s.Drawing);
            Assert.AreEqual(1f, s.DrawScaleNow, 1e-3f, "giữ ngón tay mãi không ngưng giờ được");
            s.SetDrawing(false);
            s.Step();
            Assert.IsFalse(s.Drawing);
        }

        [Test]
        public void NotDrawing_PetStillClawsTheNearest()
        {
            HuntSimulation s = Field(1, Cat(0), out List<HuntMonster> m);
            m[0].X = 0f;
            m[0].Y = 0f;
            Assert.Greater(Count(Steps(s, 2f), HuntEventKind.Hit), 0);
        }

        // ------------------------------------------------------------------ vuốt né

        [Test]
        public void QuickSwipeIntoEmptyGround_RollsFromWhereThePetStands()
        {
            HuntSimulation s = Field(1, Cat(0), out _);
            s.Hunter.X = 0f;
            s.Hunter.Y = -1f;
            HuntStroke swipe = Line(99f, 3f, 2f, 3f, 3.2f);   // vuốt ở chỗ khác hẳn chỗ bé đứng, hướng lên
            Assert.IsTrue(s.Plot(swipe, 0.12f).Flick);
            Assert.IsFalse(s.Plot(swipe, 0.8f).Flick, "vẽ chậm = đường chạy, không phải vuốt né");
            s.Stroke(swipe, 0.12f);
            Assert.IsTrue(RunOut(s));
            Assert.AreEqual(0f, s.Hunter.X, 0.3f, "né theo hướng vuốt, không chạy tới chỗ ngón tay");
            Assert.Greater(s.Hunter.Y, -1f + s.Config.Path.FlickMin - 0.15f);
        }

        [Test]
        public void QuickSwipeThroughAMonster_IsASlash_NotARoll()
        {
            HuntSimulation s = Field(1, Cat(0), out List<HuntMonster> m);
            m[0].X = -1.5f;
            m[0].Y = 0f;
            Assert.IsFalse(s.Plot(Line(99f, -2.5f, 0f, -0.5f, 0f), 0.12f).Flick);
        }

        [Test]
        public void LeavingTheRedZone_DodgesTheBlow()
        {
            int perfect = 0;
            for (int i = 0; i < 6; i++)
            {
                HuntSimulation s = Field(1, Cat(0), out List<HuntMonster> m);
                m[0].X = s.Hunter.X + 2.2f;   // xa hơn tầm chém: vuốt ra chứ không chém ngắt đòn
                m[0].Y = 0f;
                m[0].StunLeft = 0f;
                m[0].Phase = MonsterPhase.Approach;
                m[0].Cooldown = 0f;
                s.SetDrawing(true);   // đang ngắm: bé đứng yên, không cào ngắt đòn quái
                for (int k = 0; k < 400 && !m[0].HasTelegraph; k++) s.Step();
                Assert.IsTrue(m[0].HasTelegraph, "quái phải lấy đà");
                for (int k = 0; k < 200 && HandPlay.WindupLeftSeconds(m[0]) > 0.35f; k++) s.Step();
                int hurts = s.Hurts;
                s.Stroke(Line(99f, s.Hunter.X, s.Hunter.Y, s.Hunter.X - 0.8f, s.Hunter.Y - 2.4f), 0.1f);
                Steps(s, 0.6f);
                Assert.AreEqual(hurts, s.Hurts, "ra khỏi vùng đỏ thì không trúng");
                perfect += s.PerfectDodges;
            }
            Assert.Greater(perfect, 0, "ra sát giờ = né chuẩn");
        }

        // ------------------------------------------------------------------ khoanh tròn

        private static HuntSimulation Roped(int stage, BattleElement e, bool rage, out List<HuntEvent> ev, out List<HuntMonster> m)
        {
            HuntSimulation s = Field(3, Cat(stage, e), out m);
            for (int i = 0; i < 3; i++)
            {
                m[i].X = 0.6f * (i - 1);
                m[i].Y = i == 1 ? 0.6f : -0.3f;
            }
            if (rage) s.Hunter.Rage = s.Config.RageMax;
            Assert.IsTrue(s.Stroke(Circle(0f, 0f, 1.5f), 0.8f));
            ev = Steps(s, 1.6f);
            return s;
        }

        [Test]
        public void Circle_PullsTheCrowdTogether_BabyWhirls()
        {
            HuntSimulation s = Roped(0, BattleElement.None, false, out List<HuntEvent> e, out List<HuntMonster> m);
            Assert.AreEqual(1, Count(e, HuntEventKind.Loop));
            Assert.AreEqual(3, s.LastRoped);
            Assert.AreEqual(0, s.LoopMove);
            Assert.AreEqual(0, Count(e, HuntEventKind.Skill), "Baby chưa có chiêu");
            Assert.Greater(Count(e, HuntEventKind.Strike), 0, "xoáy cào");
            foreach (HuntMonster x in m)
            {
                Assert.Less(HuntMath.Dist(x.X, x.Y, 0f, 0f), 0.95f, "bị hút vào giữa");
                Assert.Less(x.Hp, x.MaxHp);
            }
        }

        [Test]
        public void Circle_CastsTheSkill_AndTheUltimateWhenRageIsFull()
        {
            Roped(1, BattleElement.Fire, false, out List<HuntEvent> child, out _);
            Assert.AreEqual(1, Count(child, HuntEventKind.Skill));
            Roped(3, BattleElement.Fire, true, out List<HuntEvent> adult, out _);
            Assert.AreEqual(1, Count(adult, HuntEventKind.Ultimate));
        }

        [Test]
        public void Circle_AroundNothing_KeepsTheSkill()
        {
            HuntSimulation s = Field(1, Cat(1, BattleElement.Fire), out _);
            s.Stroke(Circle(0f, 0f, 1.3f), 0.8f);
            List<HuntEvent> e = Steps(s, 1.5f);
            Assert.AreEqual(0, Count(e, HuntEventKind.Loop) + Count(e, HuntEventKind.Skill));
            Assert.AreEqual(1, s.LoopMove, "chiêu còn nguyên");
        }

        // ------------------------------------------------------------------ hái quả

        [Test]
        public void OneStrokeThroughTheWholeRow_PicksAll_AndRefillsInk()
        {
            HuntPlan plan = Plans(3, out HunterStats pet);
            var s = new HuntSimulation(plan, pet, 5, HuntPathConfig.Create(), Cat(0));
            for (int i = 0; i < 400 && s.Pickups.Count < 3; i++) s.Step();
            Assert.GreaterOrEqual(s.Pickups.Count, 3, "quả mọc theo dãy");
            foreach (HuntMonster m in s.Monsters) m.StunLeft = 9f;
            var line = new HuntStroke();
            foreach (HuntPickup p in s.Pickups) line.Add(p.X, p.Y);
            int row = s.Pickups.Count;
            Assert.AreEqual(row, s.Fruits(s.Plot(line, 0.6f)));
            s.Stroke(line, 0.6f);
            List<HuntEvent> e = Steps(s, 1.2f);
            Assert.GreaterOrEqual(Count(e, HuntEventKind.Collected), row);
            Assert.AreEqual(1, Count(e, HuntEventKind.Trail));
            Assert.AreEqual(s.Config.Path.InkMax, s.Ink, 1e-3f);
        }

        // ------------------------------------------------------------------ kịch bản + phần thưởng

        private static HuntPlan Plans(int number, out HunterStats pet, bool old = false)
        {
            GameConfig cfg = GameConfig.CreateDefault();
            var adv = new AdventureConfig();
            EvolutionStage stage = adv.ChapterStages[0][number - 1];
            pet = HunterStats.From(StatsRules.Compute(stage, AdultForm.None, 1f, cfg.Stats));
            PetStats m = StatsRules.Compute(stage, AdultForm.None, 1f, cfg.Stats);
            float f = adv.StageFactors[number - 1];
            m.Hp *= f;
            m.Atk *= f;
            m.Def *= f;
            m.Spd *= f;
            return old ? HuntPlan.Create(0, number, number == 6, m) : HuntPathPlans.Create(0, number, number == 6, m);
        }

        [Test]
        public void Plans_KeepGoalAndCountedMonsters_OfTheOldStyle()
        {
            for (int n = 1; n <= 6; n++)
            {
                HuntPlan old = Plans(n, out _, true), now = Plans(n, out _);
                Assert.AreEqual(old.Goal, now.Goal, "1-" + n);
                Dictionary<MonsterKind, int> Kinds(HuntPlan p, bool extra) =>
                    p.Waves.SelectMany(w => w.Spawns).Where(x => x.Extra == extra).GroupBy(x => x.Kind).ToDictionary(g => g.Key, g => g.Count());
                Dictionary<MonsterKind, int> a = Kinds(old, false), b = Kinds(now, false);
                foreach (KeyValuePair<MonsterKind, int> kv in b) Assert.LessOrEqual(kv.Value, a.TryGetValue(kv.Key, out int k) ? k : 0, "1-" + n + " " + kv.Key + ": thưởng không nhiều hơn kiểu cũ");
                Assert.AreEqual(0, Kinds(old, true).Count, "kiểu cũ không có quái phụ");
                Assert.Greater(now.TotalMonsters, old.TotalMonsters, "đông hơn mới có đàn mà vẽ");
            }
            Assert.IsTrue(HuntPathConfig.Has(0));
            Assert.IsFalse(HuntPathConfig.Has(1), "bản thử: mới có chương 1");
        }

        [Test]
        public void OldStyle_IgnoresStrokes_AndHasNoInk()
        {
            HuntSimulation s = Field(1, Cat(0), out _, new HuntConfig());
            Assert.IsFalse(s.PathMode);
            Assert.AreEqual(0f, s.Ink);
            Assert.IsFalse(s.Stroke(Line(99f, 0f, 0f, 3f, 0f), 0.5f));
            s.SetDrawing(true);
            Assert.IsFalse(s.Drawing);
        }

        [Test]
        public void Session_PathStyle_RewardsLikeOldStyle_AndDoesNotTeachAuto()
        {
            var bus = new EventBus();
            GameConfig c = GameConfig.CreateDefault();
            var time = new ManualTimeProvider(GardenFixture.T0);
            var pets = new PetService(time, new SeededRandom(3), new InMemorySaveService(new NewtonsoftSerializer()), bus, c);
            pets.LoadOrCreate("Kem");
            var health = new HealthService(pets, time, c);
            var evo = new EvolutionService(pets, health, time, bus, c);
            var adv = new AdventureService(pets, evo, health, null, bus);
            Assert.IsTrue(adv.HasPath(0));
            Assert.IsFalse(adv.HasPath(6), "chương 2 chưa có");
            int hunted = 0;
            bus.Subscribe<MonstersHunted>(e => hunted += e.Count);

            HuntSession s = adv.StartHunt(0, 7, HuntPathConfig.Create());
            s.Events = bus;
            Assert.IsTrue(s.Sim.PathMode);
            Assert.IsFalse(s.SetAuto(true));
            var bot = new HuntPathBot(0.7f, 5);
            var stroke = new HuntStroke();
            for (int i = 0; i < 20000 && !s.Finished; i++)
            {
                float dt = s.Sim.Config.TickSeconds;
                if (bot.Think(s.Sim, dt, out float seconds))
                {
                    s.Draw(true);
                    stroke.Clear();
                    foreach (PathPoint p in bot.Plan) stroke.Add(p.X, p.Y, s.Sim.InkReach, s.Sim.Config.Path.StrokeMax);
                    s.Stroke(stroke, seconds);
                    bot.Rest();
                }
                s.Update(dt);
            }
            Assert.IsTrue(s.Finished && s.Won);
            Assert.IsFalse(s.TaughtThisFight);
            Assert.AreEqual(0, pets.Brain.Hunt.OwnerFights, "bé chưa học cách vẽ đường để tự đánh");
            Assert.Greater(s.StrengthGained, 0f);
            Assert.Greater(s.Sim.ExtraKills, 0);
            Assert.AreEqual(s.Sim.Kills - s.Sim.ExtraKills, hunted, "quái phụ không tính nhiệm vụ");
            Assert.LessOrEqual(hunted, adv.PlanFor(0).TotalMonsters);
            Assert.Greater(adv.StarsOf(0), 0);
        }

        // ------------------------------------------------------------------ độ khó

        [TestCase(1, 0.1f, 0.5f)]   // G71 khó hơn (góp ý "hơi dễ"): tay mới thua được, tay vừa vẫn thắng
        [TestCase(1, 0.5f, 0.9f)]
        [TestCase(2, 0.5f, 0.9f)]
        [TestCase(3, 0.5f, 0.9f)]
        [TestCase(4, 0.5f, 0.9f)]
        [TestCase(5, 0.5f, 0.9f)]
        [TestCase(6, 0.5f, 0.75f)]
        public void Balance_PlayerOfThatSkill_WinsMostly_ButDoingNothingLoses(int stage, float skill, float atLeast)
        {
            HuntPlan plan = Plans(stage, out HunterStats pet);
            BattleKit kit = Cat(stage <= 3 ? 0 : 1);
            const int Runs = 12;
            int wins = 0;
            for (int i = 0; i < Runs; i++)
            {
                var s = new HuntSimulation(plan, pet, (ulong)(400 + i * 31), HuntPathConfig.Create(), kit);
                if (HuntPathBot.Play(s, new HuntPathBot(skill, (ulong)(9 + i)), out _) == HuntOutcome.Won) wins++;
                Assert.Less(s.Time, 100f, "trận không lê thê");
            }
            Assert.GreaterOrEqual(wins, (int)Math.Floor(Runs * atLeast), "1-" + stage);
            Assert.AreEqual(HuntOutcome.Lost, HuntPathBot.Play(new HuntSimulation(plan, pet, 400, HuntPathConfig.Create(), kit), null, out _), "không vẽ gì thì không qua được");
        }

        [Test]
        public void SameSeed_SameFight()
        {
            HuntPlan plan = Plans(4, out HunterStats pet);
            string Play()
            {
                var s = new HuntSimulation(plan, pet, 77, HuntPathConfig.Create(), Cat(1));
                HuntPathBot.Play(s, new HuntPathBot(0.5f, 3), out float hp);
                return s.Outcome + " " + s.Time + " " + hp + " " + s.Kills + " " + s.Strokes + " " + s.Loops;
            }
            Assert.AreEqual(Play(), Play());
        }

        // ------------------------------------------------------------------ mẹo lần đầu

        [Test]
        public void Tutorial_ForPath_TeachesTapDrawSealEscapeCircle()
        {
            HuntTutorial t = HuntTutorial.ForPath("xoáy cào");
            var order = new[] { (HuntTutorial.Step.Go, HuntEventKind.MoveTo), (HuntTutorial.Step.Cut, HuntEventKind.Sweep), (HuntTutorial.Step.Seal, HuntEventKind.SealBreak), (HuntTutorial.Step.Escape, HuntEventKind.PerfectDodge), (HuntTutorial.Step.Rope, HuntEventKind.Loop) };
            foreach ((HuntTutorial.Step step, HuntEventKind done) in order)
            {
                Assert.AreEqual(step, t.Current);
                Assert.LessOrEqual(t.Text.Length, 60, t.Text);
                t.OnEvent(HuntEventKind.Spawn);
                t.Tick(HuntTutorial.MinSeconds + 0.1f);
                Assert.AreEqual(step, t.Current, "chưa làm thì chưa qua");
                t.OnEvent(done);
                t.Tick(0.1f);
            }
            Assert.IsTrue(t.Done);
        }
    }
}
