using System;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using PawAI.Battle;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>G74 "Vẽ đường săn": chạm để bé chạy tới, chạm quái để tới cào, phân biệt chạm / vẽ, hồi chiêu riêng của từng hình.</summary>
    public class HuntWalkTests
    {
        private static readonly HunterStats Pet = new HunterStats { Hp = 100f, Atk = 10f, Def = 10f, Spd = 10f, Crit = 0f };

        private static HuntSimulation Field(int n, out List<HuntMonster> m, HuntConfig cfg = null, int stage = 0, BattleElement e = BattleElement.None, params Shape[] seals)
        {
            var p = new HuntPlan { RefHp = 4000f, RefAtk = 10f, RefDef = 10f, RefSpd = 10f, Title = "test" };
            var w = new HuntWave();
            for (int i = 0; i < n; i++) w.Spawns.Add(new HuntSpawn { Kind = MonsterKind.Slime, Side = 1, Delay = 0.02f, Seals = i == 0 && seals.Length > 0 ? seals : null });
            p.Waves.Add(w);
            var s = new HuntSimulation(p, Pet, 3, cfg ?? HuntPathConfig.Create(), new BattleKit(e, stage, (int)Species.Cat, 0));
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
            s.Hunter.X = -4f;
            s.Hunter.Y = 0f;
            if (seals.Length > 0)
            {
                s.SetDrawing(true);
                Steps(s, s.Config.Path.SealShowSeconds + 0.2f);
                s.SetDrawing(false);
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

        private static HuntStroke V(float x, float y, float r = 1.3f)
        {
            var s = new HuntStroke();
            for (int i = 0; i <= 24; i++) s.Add(x - r + i * r / 12f, y - r * 1.2f + Math.Abs(i - 12) * r * 2.4f / 12f);
            return s;
        }

        private static HuntStroke Line(params float[] xy)
        {
            var s = new HuntStroke();
            for (int i = 0; i + 1 < xy.Length; i += 2) s.Add(xy[i], xy[i + 1]);
            return s;
        }

        // ------------------------------------------------------------------ chạy tới chỗ chạm

        [Test]
        public void Tap_RunsThere_Fast_ForFree_AndStaysAWhile()
        {
            HuntSimulation s = Field(1, out _);
            float ink = s.Ink;
            Assert.IsTrue(s.MoveTo(1f, 2f));
            Assert.IsTrue(s.Walking);
            List<HuntEvent> e = Steps(s, 0.1f);
            Assert.AreEqual(1, e.Count(x => x.Kind == HuntEventKind.MoveTo));
            Assert.AreEqual(HunterAction.Move, s.Hunter.Action);
            Steps(s, 1.1f);   // 5,4 m
            Assert.IsFalse(s.Walking);
            Assert.AreEqual(1f, s.Hunter.X, 0.1f);
            Assert.AreEqual(2f, s.Hunter.Y, 0.1f);
            Assert.AreEqual(ink, s.Ink, 1e-3f, "không tốn mực");
            Steps(s, 0.4f);
            Assert.AreEqual(1f, s.Hunter.X, 0.1f, "tới nơi thì đứng lại, không tự chạy đi");
        }

        [Test]
        public void Tap_OutsideTheArena_RunsToTheEdge_AndTapAgain_ChangesTheGoal()
        {
            HuntSimulation s = Field(1, out _);
            s.MoveTo(40f, 0f);
            float x = s.WalkGoal.X, y = s.WalkGoal.Y;
            s.Arena.Clamp(ref x, ref y, s.Config.HunterSize);
            Assert.AreEqual(x, s.WalkGoal.X, 1e-3f, "chỗ tới nằm trong bãi");
            Assert.Less(x, 9f);
            Steps(s, 0.3f);
            s.MoveTo(-4f, 0f);
            Steps(s, 1f);
            Assert.AreEqual(-4f, s.Hunter.X, 0.1f);
            Assert.AreEqual(2, s.Moves);
        }

        [Test]
        public void Tap_GoesAroundRocks()
        {
            for (int region = 0; region < 3; region++)
            {
                var cfg = GameConfigPlan(region, out HuntPlan p);
                var s = new HuntSimulation(p, Pet, 5, cfg, new BattleKit(BattleElement.None, 0, (int)Species.Cat, 0));
                foreach (ArenaObstacle o in s.Arena.Obstacles)
                {
                    s.Hunter.X = o.X - o.Radius - 1f;
                    s.Hunter.Y = o.Y;
                    s.Arena.Clamp(ref s.Hunter.X, ref s.Hunter.Y, s.Config.HunterSize);
                    s.MoveTo(o.X + o.Radius + 1f, o.Y);
                    for (int i = 0; i < 90; i++)
                    {
                        s.Step();
                        Assert.GreaterOrEqual(HuntMath.Dist(s.Hunter.X, s.Hunter.Y, o.X, o.Y), o.Radius + s.Config.HunterSize * 0.8f, "chạy xuyên đá");
                    }
                }
            }
        }

        private static HuntConfig GameConfigPlan(int region, out HuntPlan p)
        {
            PetStats m = StatsRules.Compute(EvolutionStage.Child, AdultForm.None, 1f, PawAI.Core.GameConfig.CreateDefault().Stats);
            p = HuntPathPlans.Create(0, 1 + region, false, m);
            return HuntPathConfig.Create();
        }

        [Test]
        public void TapOnAMonster_RunsUpAndClawsThatOne_NotTheNearerOne()
        {
            HuntSimulation s = Field(2, out List<HuntMonster> m);
            m[0].X = -1.5f;   // gần hơn
            m[0].Y = 0f;
            m[1].X = 2.5f;
            m[1].Y = 2.5f;
            Assert.IsTrue(s.MoveTo(m[1].X, m[1].Y, m[1].Id));
            Assert.AreEqual(m[1].Id, s.Chasing);
            List<HuntEvent> e = Steps(s, 3f);
            HuntEvent first = e.First(x => x.Kind == HuntEventKind.Hit);
            Assert.AreEqual(m[1].Id, first.Monster);
            Assert.Greater(e.Count(x => x.Kind == HuntEventKind.Hit && x.Monster == m[1].Id), 2, "bám theo đánh tiếp");
            Assert.AreEqual(0, e.Count(x => x.Kind == HuntEventKind.Hit && x.Monster == m[0].Id && !((x.Tag & HuntHitTag.Finisher) != 0)));
        }

        [Test]
        public void ADrawnStroke_TakesOver_AndATapDuringADash_WaitsForItsEnd()
        {
            HuntSimulation s = Field(1, out _);
            s.MoveTo(4f, 3f);
            Steps(s, 0.1f);
            Assert.IsTrue(s.Stroke(Line(-3.5f, 0f, -1f, -2f, 1f, -2f), 0.6f));
            Assert.IsFalse(s.Walking, "vẽ nét mới thì thôi chạy");
            Steps(s, 0.05f);
            Assert.IsNotNull(s.Route);
            s.MoveTo(0f, 3f);
            Steps(s, 0.05f);
            Assert.IsNotNull(s.Route, "đang lao thì lao cho hết nét");
            for (int i = 0; i < 90 && s.Route != null; i++) s.Step();
            Assert.AreEqual(1f, s.Hunter.X, 0.3f);
            Steps(s, 1.4f);
            Assert.AreEqual(3f, s.Hunter.Y, 0.15f, "rồi mới chạy tới chỗ chạm");
        }

        [Test]
        public void KeepsRunning_WhileTheNextStrokeIsBeingDrawn()
        {
            HuntSimulation s = Field(1, out _);
            s.MoveTo(3f, 0f);
            s.SetDrawing(true);
            float x = s.Hunter.X;
            Steps(s, 0.3f);
            Assert.Greater(s.Hunter.X, x + 0.8f);
        }

        [Test]
        public void WalkingOutOfTheRedZone_AvoidsTheBlow()
        {
            for (int i = 0; i < 4; i++)
            {
                HuntSimulation s = Field(1, out List<HuntMonster> m);
                m[0].X = s.Hunter.X + 2.2f;
                m[0].Y = 0f;
                m[0].StunLeft = 0f;
                m[0].Phase = MonsterPhase.Approach;
                m[0].Cooldown = 0f;
                s.SetDrawing(true);
                for (int k = 0; k < 400 && !m[0].HasTelegraph; k++) s.Step();
                Assert.IsTrue(m[0].HasTelegraph);
                s.SetDrawing(false);
                int hurts = s.Hurts;
                float away = s.Hunter.Y > 0f ? 4f : -4f;
                s.MoveTo(s.Hunter.X, s.Hunter.Y + away);
                Steps(s, HandPlay.WindupLeftSeconds(m[0]) + 0.3f);
                Assert.AreEqual(hurts, s.Hurts);
                Assert.AreEqual(0, s.PerfectDodges, "né chuẩn thì phải vuốt");
            }
        }

        [Test]
        public void OldStyle_IgnoresTaps()
        {
            HuntSimulation s = Field(1, out _, new HuntConfig());
            Assert.IsFalse(s.MoveTo(1f, 1f));
            Assert.IsFalse(s.Walking);
        }

        [Test]
        public void SwipeInsideTheRedZone_IsAlwaysADodge_EvenAcrossAMonster()
        {
            HuntSimulation s = Field(1, out List<HuntMonster> m);
            m[0].X = s.Hunter.X + 2.2f;
            m[0].Y = 0f;
            HuntStroke swipe = Line(s.Hunter.X, 0f, s.Hunter.X + 4.4f, 0f);
            Assert.IsFalse(s.Plot(swipe, 0.15f).Flick, "yên lành thì quẹt ngang quái là chém");
            m[0].StunLeft = 0f;
            m[0].Phase = MonsterPhase.Approach;
            m[0].Cooldown = 0f;
            s.SetDrawing(true);
            for (int k = 0; k < 400 && !m[0].HasTelegraph; k++) s.Step();
            Assert.IsTrue(m[0].HasTelegraph, "quái phải lấy đà");
            swipe = Line(s.Hunter.X, s.Hunter.Y, m[0].X * 2f - s.Hunter.X, m[0].Y * 2f - s.Hunter.Y);
            Assert.IsTrue(s.Plot(swipe, 0.15f).Flick);
        }

        // ------------------------------------------------------------------ hồi chiêu

        [Test]
        public void Shape_RechargesBeforeItStrikesAgain_ButStillCutsAlongTheLine()
        {
            HuntSimulation s = Field(1, out _);
            Assert.IsTrue(s.ShapeReady(Shape.V));
            s.Stroke(V(0f, 0f), 0.6f);
            Assert.AreEqual(s.Config.Path.SlamCooldown, s.ShapeCooldown(Shape.V), 0.01f);
            Assert.AreEqual(1f, s.ShapeCooldown01(Shape.V), 0.01f);
            Assert.IsTrue(s.ShapeReady(Shape.Z), "hình khác không bị hồi theo");
            Assert.AreEqual(1, Steps(s, 1.2f).Count(x => x.Kind == HuntEventKind.ShapeHit));

            HuntRoute r = s.Plot(V(0f, 0f), 0.6f);
            Assert.AreEqual(Shape.V, r.Seen, "vẫn nói cho biết là đã nhận ra chữ V");
            Assert.IsFalse(r.Strike);
            Assert.IsTrue(s.Stroke(V(0f, 0f), 0.6f));
            List<HuntEvent> e = Steps(s, 1.2f);
            Assert.AreEqual(1, e.Count(x => x.Kind == HuntEventKind.Cooling && x.Value == (int)Shape.V && x.Amount > 0f));
            Assert.AreEqual(0, e.Count(x => x.Kind == HuntEventKind.ShapeHit));
            Assert.AreEqual(1, e.Count(x => x.Kind == HuntEventKind.PathRun), "bé vẫn lao theo nét");

            Steps(s, s.Config.Path.SlamCooldown);
            Assert.IsTrue(s.ShapeReady(Shape.V));
            s.Stroke(V(0f, 0f), 0.6f);
            Assert.AreEqual(1, Steps(s, 1.2f).Count(x => x.Kind == HuntEventKind.ShapeHit));
        }

        [Test]
        public void WaitingSeal_BreaksEvenWhileTheShapeRecharges()
        {
            HuntSimulation s = Field(1, out List<HuntMonster> m, null, 0, BattleElement.None, Shape.V, Shape.V);
            Assert.AreEqual(2, m[0].Seals.Count);
            Assert.IsTrue(s.Stroke(V(-3f, 2f, 1f), 0.6f));
            Assert.IsFalse(s.ShapeReady(Shape.V));
            Assert.IsTrue(s.Stroke(V(-3f, 2f, 1f), 0.6f));
            Assert.AreEqual(0, m[0].Seals.Count, "đang hồi vẫn phá được ấn");
            Assert.AreEqual(1, Steps(s, 3f).Count(x => x.Kind == HuntEventKind.ShapeHit), "nhưng đòn nện chỉ ra 1 lần");
        }

        [Test]
        public void ElementSkill_TakesLongerToRecharge_ThanInTheOldStyle()
        {
            HuntSimulation s = Field(3, out List<HuntMonster> m, null, 1, BattleElement.Fire);
            for (int i = 0; i < 3; i++)
            {
                m[i].X = 0.5f * (i - 1);
                m[i].Y = 0f;
            }
            var ring = new HuntStroke();
            for (int i = 0; i <= 40; i++) ring.Add((float)Math.Cos(i * Math.PI / 20) * 1.5f, (float)Math.Sin(i * Math.PI / 20) * 1.5f);
            s.Stroke(ring, 0.8f);
            Assert.AreEqual(1, Steps(s, 1.6f).Count(x => x.Kind == HuntEventKind.Skill));
            Assert.Greater(s.Hunter.SkillCd, s.SkillDef.Cooldown);
            Assert.That(s.SkillCooldown01, Is.InRange(0.5f, 1f));
        }

        // ------------------------------------------------------------------ chạm hay vẽ

        [Test]
        public void Touch_TellsTapFromStroke()
        {
            var t = new PathTouch();
            t.Begin(0.2f, 0.5f, 10f);
            Assert.IsFalse(t.Move(0.204f, 0.503f, 10.05f), "tay hơi xê dịch");
            Assert.AreEqual(PathTouch.Result.Tap, t.End());

            t.Begin(0.2f, 0.5f, 10f);   // gõ nhanh hơi trượt tay vẫn là chạm
            t.Move(0.219f, 0.5f, 10.08f);
            Assert.AreEqual(PathTouch.Result.Tap, t.End());

            t.Begin(0.2f, 0.5f, 10f);
            t.Move(0.21f, 0.5f, 10.02f);
            Assert.IsTrue(t.Move(0.24f, 0.5f, 10.05f), "đi xa là vẽ");
            Assert.AreEqual(3, t.Held.Count, "không mất đoạn đầu của nét");
            Assert.IsFalse(t.Move(0.3f, 0.5f, 10.1f), "chỉ báo 1 lần");
            Assert.IsTrue(t.Drawing);
            Assert.AreEqual(PathTouch.Result.Stroke, t.End());
            Assert.AreEqual(PathTouch.Result.None, t.End());
        }

        [Test]
        public void Touch_HoldThenSwipe_CountsTimeFromTheSwipe()
        {
            var t = new PathTouch();
            t.Begin(0.2f, 0.5f, 10f);
            for (int i = 1; i <= 20; i++) t.Move(0.2f, 0.5f, 10f + i * 0.05f);
            t.Move(0.26f, 0.5f, 11.08f);
            t.Move(0.4f, 0.5f, 11.15f);
            Assert.AreEqual(PathTouch.Result.Stroke, t.End());
            Assert.AreEqual(0.15f, t.Seconds(11.15f), 0.01f);
        }

        [Test]
        public void FakeFingers_FlicksAndShapes_AreNeverMistakenForTaps()
        {
            var hand = new HandDrawn(4);
            for (int i = 0; i < 200; i++)
            {
                List<GPoint> p = i % 2 == 0 ? hand.Flick() : hand.Draw(Shape.V, 1f);
                var t = new PathTouch();
                t.Begin(p[0].X / 2400f, p[0].Y / 2400f, 0f);
                for (int k = 1; k < p.Count; k++) t.Move(p[k].X / 2400f, p[k].Y / 2400f, k / 60f);
                Assert.AreEqual(PathTouch.Result.Stroke, t.End());
            }
        }
    }
}
