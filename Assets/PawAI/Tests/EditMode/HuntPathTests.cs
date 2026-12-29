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
    /// G70 "Vẽ đường săn" (từ G75 là cách chơi duy nhất, đủ 3 chương): nét vẽ + mực, lao chém theo đường, nhát kết, vuốt né, khoanh gom đàn, hái quả bằng 1 nét,
    /// kịch bản 18 màn, phần thưởng theo số quái được tính, độ khó đo bằng người chơi máy.
    /// </summary>
    public class HuntPathTests
    {
        private static readonly HunterStats Pet = new HunterStats { Hp = 100f, Atk = 10f, Def = 10f, Spd = 10f, Crit = 0f };

        private static BattleKit Cat(int stage, BattleElement e = BattleElement.None) => new BattleKit(e, stage, (int)Species.Cat, 0);

        /// <summary>1 đợt `n` chất nhờn trâu (không chết giữa nét) đứng yên, đặt đâu nằm đó.</summary>
        private static HuntSimulation Field(int n, BattleKit kit, out List<HuntMonster> m, HuntConfig cfg = null, int map = 0)
        {
            var p = new HuntPlan { Region = map, RefHp = 4000f, RefAtk = 10f, RefDef = 10f, RefSpd = 10f, Title = "test" };
            var w = new HuntWave();
            for (int i = 0; i < n; i++) w.Spawns.Add(new HuntSpawn { Kind = MonsterKind.Slime, Side = 1, Delay = 0.02f });
            p.Waves.Add(w);
            var s = new HuntSimulation(p, Pet, 3, cfg, kit);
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

        /// <summary>Dat 29/12: chỉ chương 1 (map 1) còn chậm lúc vẽ, các chương sau giữ nhịp bình thường.</summary>
        [Test]
        public void OnlyTheFirstMap_SlowsWhileDrawing()
        {
            for (int map = 0; map < HuntMaps.Count; map++)
            {
                HuntSimulation s = Field(1, Cat(0), out _, null, map);
                s.SetDrawing(true);
                s.Step();
                Assert.AreEqual(map == 0, s.SlowsWhileDrawing, "map " + (map + 1));
                Assert.AreEqual(map == 0 ? s.Config.Path.DrawScale : 1f, s.DrawScaleNow, 1e-3f, "map " + (map + 1));
            }
        }

        /// <summary>Từ map 2: quái lấy đà lúc ngón tay đang vẽ nhanh đúng như số liệu của đòn, không trễ hơn. Map 1 thì đòn tới chậm hơn hẳn.</summary>
        [Test]
        public void FromTheSecondMap_BlowsLandOnTime_WhileDrawing()
        {
            float late = Blow(0), onTime = Blow(1), windup = new HuntPathConfig().SlimeLeap.Windup;
            Assert.AreEqual(windup, onTime, 0.05f, "map 2: đang vẽ thì đòn vẫn tới đúng lúc");
            Assert.Greater(late, windup + 0.3f, "map 1: đang vẽ thì đòn tới chậm");

            // đang vẽ từ đầu tới cuối nên bé đứng yên, không cào ngắt đòn; nét mới bắt đầu đúng lúc quái lấy đà
            float Blow(int map)
            {
                HuntSimulation s = Field(1, Cat(0), out List<HuntMonster> m, null, map);
                m[0].X = s.Hunter.X + 2.2f;
                m[0].Y = 0f;
                m[0].StunLeft = 0f;
                m[0].Phase = MonsterPhase.Approach;
                m[0].Cooldown = 0f;
                s.SetDrawing(true);
                for (int k = 0; k < 400 && !m[0].HasTelegraph; k++) s.Step();
                Assert.IsTrue(m[0].HasTelegraph);
                s.SetDrawing(false);
                s.SetDrawing(true);
                float from = s.Time;
                for (int k = 0; k < 400 && m[0].Phase == MonsterPhase.Windup; k++) s.Step();
                return s.Time - from;
            }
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
            Assert.AreEqual(0, Count(e, HuntEventKind.Skill), "Baby chưa có chiêu");
            Assert.Greater(Count(e, HuntEventKind.Strike), 0, "xoáy cào");
            foreach (HuntMonster x in m)
            {
                Assert.Less(HuntMath.Dist(x.X, x.Y, 0f, 0f), 0.95f, "bị hút vào giữa");
                Assert.Less(x.Hp, x.MaxHp);
            }
        }

        [Test]
        public void Circle_AroundNothing_KeepsTheSkill()
        {
            HuntSimulation s = Field(1, Cat(1, BattleElement.Fire), out _);
            s.Stroke(Circle(0f, 0f, 1.3f), 0.8f);
            List<HuntEvent> e = Steps(s, 1.5f);
            Assert.AreEqual(0, Count(e, HuntEventKind.Loop) + Count(e, HuntEventKind.Skill));
            Assert.IsTrue(s.ShapeReady(Shape.Circle), "chiêu còn nguyên");
        }

        // ------------------------------------------------------------------ kịch bản + phần thưởng

        [Test]
        public void Plans_GrowSlowly_ButOnlyAFewMonstersCountForRewards()
        {
            for (int k = 0; k < 100; k++)
            {
                HuntPlan p = HuntRig.Stage(k, BattleElement.Fire, out _, out _);
                Assert.AreEqual(HuntPlan.GoalFor(k % 10 + 1, k % 10 == 9), p.Goal, HuntRig.Code(k));
                int counted = p.Waves.SelectMany(w => w.Spawns).Count(x => !x.Extra);
                Assert.That(counted, Is.InRange(5, HuntPlan.CountedKills + 1), HuntRig.Code(k) + ": thưởng không phình theo đàn quái");
                Assert.IsTrue(p.Waves.SelectMany(w => w.Spawns).Any(x => x.Seals != null && x.Seals.Length > 0), HuntRig.Code(k) + ": màn nào cũng có ấn phải vẽ");
            }
            Assert.LessOrEqual(HuntRig.Stage(0, BattleElement.None, out _, out _).TotalMonsters, 12, "màn đầu cho bé làm quen: ít quái");
            Assert.Greater(HuntRig.Stage(98, BattleElement.Fire, out _, out _).TotalMonsters, 30, "map cuối: cả đàn");
        }

        [Test]
        public void Session_Rewards_CountOnlyRealMonsters_AndTeachesThePet()
        {
            var bus = new EventBus();
            GameConfig c = GameConfig.CreateDefault();
            var time = new ManualTimeProvider(GardenFixture.T0);
            var pets = new PetService(time, new SeededRandom(3), new InMemorySaveService(new NewtonsoftSerializer()), bus, c);
            pets.LoadOrCreate("Kem");
            var health = new HealthService(pets, time, c);
            var evo = new EvolutionService(pets, health, time, bus, c);
            var adv = new AdventureService(pets, evo, health, null, bus);
            int hunted = 0;
            bus.Subscribe<MonstersHunted>(e => hunted += e.Count);

            HuntSession s = adv.StartHunt(9, 7);   // 1-10: vua chất nhờn gọi thêm con
            s.Events = bus;
            SessionPlayer.Play(s, 0.7f, 5);
            Assert.IsTrue(s.Finished && s.Won);
            Assert.IsTrue(s.TaughtThisFight);
            Assert.AreEqual(1, pets.Brain.Hunt.OwnerFights, "1 trận chủ tự vẽ = 1 trận dạy");
            Assert.Greater(s.StrengthGained, 0f);
            Assert.Greater(s.Sim.ExtraKills, 0);
            Assert.AreEqual(s.Sim.Kills - s.Sim.ExtraKills, hunted, "quái phụ không tính nhiệm vụ");
            Assert.LessOrEqual(hunted, adv.PlanFor(9).TotalMonsters);
            Assert.Greater(adv.StarsOf(9), 0);
        }

        // ------------------------------------------------------------------ độ khó

        /// <summary>Mỗi màn 1 hệ (xoay vòng 5 hệ): tay vừa qua được, không làm gì thì thua (trừ màn mở đầu). Bảng đầy đủ đo bằng Tools/HuntBalance.</summary>
        [TestCase(0)]
        [TestCase(1)]
        [TestCase(2)]
        [TestCase(3)]
        [TestCase(4)]
        [TestCase(5)]
        [TestCase(6)]
        [TestCase(7)]
        [TestCase(8)]
        [TestCase(9)]
        [TestCase(10)]
        [TestCase(11)]
        [TestCase(12)]
        [TestCase(13)]
        [TestCase(14)]
        [TestCase(15)]
        [TestCase(16)]
        [TestCase(17)]
        public void Balance_AveragePlayerWinsMostly_ButDoingNothingLoses(int stage)
        {
            BattleElement e = ElementSkills.Elements[stage % ElementSkills.Elements.Length];
            HuntPlan plan = HuntRig.Stage(stage, e, out HunterStats pet, out BattleKit kit);
            const int Runs = 8;
            int wins = 0;
            for (int i = 0; i < Runs; i++)
            {
                var s = new HuntSimulation(plan, pet, (ulong)(400 + i * 31), null, kit);
                if (HuntPathBot.Play(s, new HuntPathBot(0.5f, (ulong)(9 + i)), out _) == HuntOutcome.Won) wins++;
                Assert.Less(s.Time, 130f, "trận không lê thê");
            }
            Assert.GreaterOrEqual(wins, stage % 6 == 5 ? 5 : 6, HuntRig.Code(stage) + " " + e);
            int alone = 0;
            for (int i = 0; i < Runs; i++)
                if (HuntPathBot.Play(new HuntSimulation(plan, pet, (ulong)(400 + i * 31), null, kit), null, out _) == HuntOutcome.Won) alone++;
            TestContext.WriteLine("không vẽ gì: thắng " + alone + "/" + Runs);
            if (stage == 0) return;   // màn mở đầu rất hiền: bé tự cào cũng qua được, chỉ là lâu (gần 2 phút)
            Assert.LessOrEqual(alone, stage == 6 ? Runs / 2 : 0, "không vẽ gì thì không qua được (màn giữ tổ 1-7: hên xui)");
        }

        [Test]
        public void SameSeed_SameFight()
        {
            HuntPlan plan = HuntRig.Stage(3, BattleElement.None, out HunterStats pet, out _);
            string Play()
            {
                var s = new HuntSimulation(plan, pet, 77, null, Cat(1));
                HuntPathBot.Play(s, new HuntPathBot(0.5f, 3), out float hp);
                return s.Outcome + " " + s.Time + " " + hp + " " + s.Kills + " " + s.Strokes + " " + s.Loops;
            }
            Assert.AreEqual(Play(), Play());
        }

        // ------------------------------------------------------------------ mẹo lần đầu

        /// <summary>Dat 29/12: "còn tùy vào lực chiến của bé nữa chứ, bé mạnh lên thì qua màn sau dễ hơn. Còn bé child thì tới chương 3 là khó là đúng".</summary>
        [Test]
        public void StrongerPet_FacesTheSameFoes()
        {
            var foes = new List<(float hp, float atk)>();
            foreach (int grown in new[] { 0, 1 })
            {
                HuntPlan plan = HuntRig.Stage(34, BattleElement.Light, out HunterStats pet, out BattleKit kit, grown);
                var s = new HuntSimulation(plan, pet, 5, null, kit);
                for (int i = 0; i < 600 && s.Monsters.Count == 0; i++) s.Step();
                foes.Add((s.Monsters[0].MaxHp, s.Monsters[0].Atk));
            }
            Assert.AreEqual(foes[0].hp, foes[1].hp, 1e-2f, "quái không trâu lên theo bé");
            Assert.AreEqual(foes[0].atk, foes[1].atk, 1e-2f, "quái không cắn đau lên theo bé");
        }

        [Test]
        public void StrongerPet_WinsMore_AndChildStrugglesInMap3()
        {
            int child = Wins(23, 27, -1), teen = Wins(23, 27, 0), adult = Wins(53, 57, 0), ultimate = Wins(53, 57, 1);
            TestContext.WriteLine("map 3: Child " + child + "/40, Teen " + teen + "/40 · map 6: Adult " + adult + "/40, Ultimate " + ultimate + "/40");
            Assert.Less(child, 16, "Child tới map 3 là khó");
            Assert.Greater(teen, child + 12);
            Assert.Greater(ultimate, adult + 8);

            int Wins(int from, int to, int grown)
            {
                int wins = 0;
                for (int stage = from; stage <= to; stage++)
                {
                    if (stage % 10 == 6) continue;   // màn giữ tổ hiền hơn hẳn
                    HuntPlan plan = HuntRig.Stage(stage, BattleElement.Light, out HunterStats pet, out BattleKit kit, grown);
                    HuntHand hand = HuntHand.Of(0.5f);
                    hand.Pace = 6f;
                    for (int i = 0; i < 10; i++)
                        if (HuntPathBot.Play(new HuntSimulation(plan, pet, (ulong)(700 + i * 31), null, kit), new HuntPathBot(hand, (ulong)i), out _) == HuntOutcome.Won) wins++;
                }
                return wins;
            }
        }

        [Test]
        public void Tutorial_TeachesTapDrawSealEscape()
        {
            HuntTutorial t = new HuntTutorial();
            var order = new[] { (HuntTutorial.Step.Go, HuntEventKind.MoveTo), (HuntTutorial.Step.Cut, HuntEventKind.Sweep), (HuntTutorial.Step.Seal, HuntEventKind.SealBreak), (HuntTutorial.Step.Escape, HuntEventKind.PerfectDodge) };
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
