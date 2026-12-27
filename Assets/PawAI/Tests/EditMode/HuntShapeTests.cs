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
    /// G71 "Vẽ đường săn" bản dồn dập: đọc hình từ nét tay, ấn trên đầu quái, đòn của từng hình, vẽ nối, nhịp, Bão nét, số quái cùng lúc trên bãi.
    /// </summary>
    public class HuntShapeTests
    {
        private static readonly HuntPathConfig C = new HuntPathConfig();
        private static readonly HunterStats Pet = new HunterStats { Hp = 100f, Atk = 10f, Def = 10f, Spd = 10f, Crit = 0f };

        /// <summary>1 đợt chất nhờn trâu đứng yên, seals[i] = ấn của con thứ i (null = không).</summary>
        private static HuntSimulation Field(out List<HuntMonster> m, params Shape[][] seals) => Field(MonsterKind.Slime, 4000f, out m, seals);

        private static HuntSimulation Field(MonsterKind kind, float hp, out List<HuntMonster> m, params Shape[][] seals)
        {
            var p = new HuntPlan { RefHp = hp, RefAtk = 10f, RefDef = 10f, RefSpd = 10f, Title = "test" };
            var w = new HuntWave();
            foreach (Shape[] s in seals) w.Spawns.Add(new HuntSpawn { Kind = kind, Side = 1, Delay = 0.02f, Seals = s });
            p.Waves.Add(w);
            p.BossSeals = new[] { new[] { Shape.V, Shape.Circle } };
            var sim = new HuntSimulation(p, Pet, 3, null, new BattleKit(BattleElement.Fire, 4, (int)Species.Cat, 0).WithMoves(SkillBook.Everything));
            for (int i = 0; i < 600 && sim.Monsters.Count < seals.Length; i++) sim.Step();
            m = sim.Monsters.ToList();
            for (int i = 0; i < m.Count; i++)
            {
                HuntMonster x = m[i];
                x.Entered = true;
                x.Cooldown = 99f;
                x.StunLeft = 99f;
                x.Phase = MonsterPhase.Stunned;
                x.X = 3.5f;
                x.Y = -4f + i * 1.3f;
            }
            sim.Hunter.X = -4f;
            sim.Hunter.Y = 3f;
            sim.SetDrawing(true);   // bé đứng yên, không tự cào
            for (float t = 0f; t < C.SealShowSeconds + 0.1f; t += sim.Config.TickSeconds) sim.Step();
            return sim;
        }

        private static Shape[] Seal(params Shape[] s) => s;

        /// <summary>Vẽ hình `s` như trên màn hình (máy nhìn xiên: bề dọc trên đất dài hơn), tay run `wobble` mét.</summary>
        private static HuntStroke Hand(Shape s, float x = 0f, float y = 0f, float r = 1.2f, float wobble = 0f, ulong seed = 1, bool mirror = false, float turn = 0f)
        {
            var rng = new Random((int)seed);
            var h = new HuntStroke();
            List<GPoint> t = ShapeBook.Template(s);
            float wx = 0f, wy = 0f, cos = (float)Math.Cos(turn), sin = (float)Math.Sin(turn);
            for (int i = 1; i < t.Count; i++)
                for (int k = i == 1 ? 0 : 1; k <= 12; k++)
                {
                    float px = (t[i - 1].X + (t[i].X - t[i - 1].X) * k / 12f - 0.5f) * 2f * r * (mirror ? -1f : 1f), py = (t[i - 1].Y + (t[i].Y - t[i - 1].Y) * k / 12f - 0.5f) * 2f * r;
                    wx = wx * 0.8f + ((float)rng.NextDouble() - 0.5f) * wobble;
                    wy = wy * 0.8f + ((float)rng.NextDouble() - 0.5f) * wobble;
                    h.Add(x + px * cos - py * sin + wx, y + (px * sin + py * cos) / C.ViewSquash + wy);
                }
            return h;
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

        private static int Count(List<HuntEvent> e, HuntEventKind k) => e.Count(x => x.Kind == k);

        // ------------------------------------------------------------------ đọc hình

        [TestCase(Shape.V)]
        [TestCase(Shape.Caret)]
        [TestCase(Shape.Z)]
        [TestCase(Shape.Circle)]
        [TestCase(Shape.Spiral)]
        public void Read_HandDrawnShape_IsUnderstood(Shape s)
        {
            Assert.AreEqual(s, Hand(s).Read(C), "nét chuẩn");
            int right = 0, n = 0;
            foreach (float r in new[] { 0.8f, 1.2f, 1.8f })
                foreach (float lean in new[] { -0.2f, 0f, 0.2f })
                    for (ulong seed = 1; seed <= 10; seed++, n++)
                        if (Hand(s, 1f, -1f, r, 0.1f, seed, false, lean).Read(C) == s) right++;
            Assert.GreaterOrEqual(right, (int)(n * 0.9f), "to nhỏ, nghiêng, tay run: " + right + "/" + n);
        }

        [Test]
        public void Read_LightningDrawnAnyWay_IsStillLightning()
        {
            Assert.AreEqual(Shape.Z, Hand(Shape.Z, mirror: true).Read(C), "Z ngược");
            Assert.AreEqual(Shape.Z, Hand(Shape.Z, turn: (float)Math.PI * 0.5f).Read(C), "chữ N");
        }

        [Test]
        public void Read_PlainStrokes_AreNotShapes()
        {
            HuntStroke Line(params float[] xy)
            {
                var s = new HuntStroke();
                for (int i = 0; i + 3 < xy.Length; i += 2)
                    for (int k = 0; k <= 10; k++) s.Add(xy[i] + (xy[i + 2] - xy[i]) * k / 10f, xy[i + 1] + (xy[i + 3] - xy[i + 1]) * k / 10f);
                return s;
            }
            Assert.AreEqual(Shape.None, Line(-4f, 0f, 4f, 0.5f).Read(C), "đường thẳng");
            Assert.AreEqual(Shape.None, Line(-4f, 0f, 0f, 0.6f, 4f, 0f).Read(C), "hơi cong");
            Assert.AreEqual(Shape.None, Line(0f, 0f, 0.4f, 0.7f, 0.8f, 0f).Read(C), "nhỏ quá");
        }

        // ------------------------------------------------------------------ ấn

        [Test]
        public void MatchingShape_AnywhereOnTheField_BreaksEverySealOfThatKind_AtOnce()
        {
            HuntSimulation s = Field(out List<HuntMonster> m, Seal(Shape.V), Seal(Shape.V), Seal(Shape.Z), null);
            Assert.AreEqual(2, s.Waiting(Shape.V));
            float z = m[2].Hp;
            Assert.IsTrue(s.Stroke(Hand(Shape.V, -3f, 3f), 0.6f), "vẽ ở góc khác hẳn chỗ quái đứng");
            Assert.AreEqual(0, m[0].Seals.Count + m[1].Seals.Count, "vỡ ngay lúc nhấc tay");
            Assert.Less(m[0].Hp, m[0].MaxHp);
            Assert.Greater(m[0].StunLeft, 0f);
            Assert.AreEqual(1, m[2].Seals.Count, "hình khác thì còn nguyên");
            Assert.AreEqual(z, m[2].Hp, 1e-3f);
            Assert.AreEqual(2, s.BestBreak);
            Assert.AreEqual(s.Config.Path.InkMax, s.Ink, 1e-3f, "vẽ trúng ấn không tốn mực");
            List<HuntEvent> e = Steps(s, 0.1f);
            Assert.AreEqual(2, Count(e, HuntEventKind.SealBreak));
            Assert.AreEqual(2f, e.First(x => x.Kind == HuntEventKind.Drawn).Amount);
        }

        [Test]
        public void SealedMonster_BarelyFeelsPlainSlashes()
        {
            float Slash(Shape[] seal)
            {
                HuntSimulation s = Field(out List<HuntMonster> m, seal);
                m[0].X = -2f;
                m[0].Y = 3f;
                var line = new HuntStroke();
                for (int i = 0; i <= 10; i++) line.Add(-3.5f + i * 0.35f, 3f);
                s.Stroke(line, 0.5f);
                Steps(s, 0.5f);
                return m[0].MaxHp - m[0].Hp;
            }
            float free = Slash(null), sealed_ = Slash(Seal(Shape.Z));
            Assert.Greater(sealed_, 0f);
            Assert.Less(sealed_, free * 0.25f);
        }

        [Test]
        public void Layers_MustBeDrawnInOrder()
        {
            HuntSimulation s = Field(out List<HuntMonster> m, Seal(Shape.Caret, Shape.Z));
            s.Stroke(Hand(Shape.Z, -3f, 3f), 0.6f);
            Assert.AreEqual(2, m[0].Seals.Count, "chưa tới lượt Z");
            s.Stroke(Hand(Shape.Caret, -3f, 3f), 0.6f);
            Assert.AreEqual(Shape.Z, m[0].Seal);
            Assert.AreEqual(m[0].MaxHp, m[0].Hp, 1e-3f, "còn lớp thì chưa nổ");
            s.Stroke(Hand(Shape.Z, -3f, 3f), 0.6f);
            Assert.AreEqual(0, m[0].Seals.Count);
            Assert.Less(m[0].Hp, m[0].MaxHp);
        }

        [Test]
        public void Seal_ShowsOnlyAfterTheMonsterIsWellInside()
        {
            HuntSimulation s = Field(out List<HuntMonster> m, Seal(Shape.V));
            m[0].SealIn = 0.5f;
            Assert.AreEqual(Shape.None, m[0].Seal);
            Assert.AreEqual(0, s.Waiting(Shape.V));
            s.Stroke(Hand(Shape.V, -3f, 3f), 0.6f);
            Assert.AreEqual(1, m[0].Seals.Count, "vẽ trước lúc ấn hiện thì chưa ăn");
            Assert.AreEqual(1, Count(Steps(s, 0.8f), HuntEventKind.SealOn));
        }

        [Test]
        public void Boss_RaisesSeals_AsItsHealthDrops_AndCollapsesWhenTheyAreAllDrawn()
        {
            HuntSimulation s = Field(MonsterKind.KingSlime, 60f, out List<HuntMonster> m, new Shape[][] { null });
            HuntMonster boss = m[0];
            boss.Hp = boss.MaxHp * 0.81f;
            Shape[] want = s.Plan.BossSeals[0];
            for (int i = 0; i < 12 && boss.Seals.Count == 0; i++)
            {
                boss.StunLeft = 99f;
                boss.X = -2f;
                boss.Y = 3f;
                var line = new HuntStroke();
                for (int k = 0; k <= 10; k++) line.Add(s.Hunter.X + (boss.X * 2f - s.Hunter.X * 2f) * k / 10f, s.Hunter.Y + 0.01f * k);
                s.Stroke(line, 0.5f);
                Steps(s, 0.6f);
            }
            CollectionAssert.AreEqual(want, boss.Seals.ToArray(), "tụt máu tới mốc thì bật ấn hộ thể");
            boss.StaggerLeft = 0f;
            boss.SealIn = 0f;
            float hp = boss.Hp;
            foreach (Shape x in want) s.Stroke(Hand(x, -3f, 3f), 0.6f);
            Assert.AreEqual(0, boss.Seals.Count);
            Assert.Less(boss.Hp, hp);
            Assert.AreEqual(s.Config.Path.BossBreak, boss.StaggerLeft, 0.05f, "sụp thế lâu");
        }

        // ------------------------------------------------------------------ đòn của hình

        private static HuntSimulation Crowd(Shape s, out List<HuntMonster> m, out List<HuntEvent> e, float after = 1.4f)
        {
            HuntSimulation sim = Field(out m, null, null, null);
            HuntStroke stroke = Hand(s);
            PathPoint at = s == Shape.V || s == Shape.Caret ? stroke.Tip() : stroke.Middle();
            for (int i = 0; i < 3; i++)   // đứng quanh mũi nhọn / giữa hình, ngoài tầm chém của nét
            {
                m[i].X = at.X + (i - 1) * 1.1f;
                m[i].Y = at.Y + (s == Shape.V ? -1.2f : s == Shape.Caret ? 1.5f : 2.4f);
                m[i].StunLeft = 0.01f;
            }
            Assert.IsTrue(sim.Stroke(stroke, 0.7f));
            e = Steps(sim, after);
            return sim;
        }

        [Test]
        public void V_SlamsAtItsTip()
        {
            Crowd(Shape.V, out List<HuntMonster> m, out List<HuntEvent> e);
            Assert.AreEqual(1, e.Count(x => x.Kind == HuntEventKind.ShapeHit && x.Value == (int)Shape.V));
            Assert.Less(m[1].Hp, m[1].MaxHp, "không nằm trên nét mà vẫn dính cú nện");
        }

        [Test]
        public void Caret_TossesTheCrowd_IntoALongStun()
        {
            HuntSimulation s = Crowd(Shape.Caret, out List<HuntMonster> m, out List<HuntEvent> e, 0.7f);
            Assert.AreEqual(1, e.Count(x => x.Kind == HuntEventKind.ShapeHit && x.Value == (int)Shape.Caret));
            Assert.Greater(m[1].StunLeft, 0.5f);
            Assert.Greater(s.Config.Path.TossStun, s.Config.Path.SlamStun);
        }

        [Test]
        public void Z_JumpsFromOneToTheNext()
        {
            Crowd(Shape.Z, out List<HuntMonster> m, out List<HuntEvent> e);
            CollectionAssert.AreEquivalent(m.Select(x => x.Id), e.Where(x => x.Kind == HuntEventKind.Zap).Select(x => x.Monster));
        }

        [Test]
        public void Spiral_CallsATwister_ThatPullsAndBites()
        {
            HuntSimulation s = Field(out List<HuntMonster> m, null, null);
            for (int i = 0; i < 2; i++)
            {
                m[i].X = i == 0 ? -1.9f : 1.9f;
                m[i].Y = 0f;
            }
            s.Stroke(Hand(Shape.Spiral, r: 1f), 0.9f);
            for (int i = 0; i < 90 && s.Twisters.Count == 0; i++) s.Step();
            Assert.AreEqual(1, s.Twisters.Count);
            Steps(s, 1.5f);
            foreach (HuntMonster x in m)
            {
                Assert.Less(HuntMath.Dist(x.X, x.Y, 0f, 0f), 1.5f, "bị cuốn vào");
                Assert.Less(x.Hp, x.MaxHp);
            }
            Steps(s, 3f);
            Assert.AreEqual(0, s.Twisters.Count, "rồi tan");
        }

        // ------------------------------------------------------------------ vẽ nối + nhịp

        [Test]
        public void Strokes_CanBeQueued_AndRunOneAfterAnother()
        {
            HuntSimulation s = Field(out _, new Shape[][] { null });
            HuntStroke Go(float x0, float x1)
            {
                var l = new HuntStroke();
                for (int i = 0; i <= 10; i++) l.Add(x0 + (x1 - x0) * i / 10f, 3f);
                return l;
            }
            Assert.IsTrue(s.Stroke(Go(-4f, -2f), 0.4f));
            Assert.IsTrue(s.Stroke(Go(-2f, 0f), 0.4f));
            Assert.IsTrue(s.Stroke(Go(0f, 1.5f), 0.4f));
            Assert.AreEqual(3, s.QueuedStrokes);
            Assert.AreEqual(3, Count(Steps(s, 1.6f), HuntEventKind.PathRun));
            Assert.AreEqual(0, s.QueuedStrokes);
        }

        [Test]
        public void Flow_ClimbsWithDifferentShapes_FadesWhenIdle_DropsWhenHurt()
        {
            HuntSimulation s = Field(out List<HuntMonster> m, Seal(Shape.V, Shape.Z, Shape.Caret, Shape.V), Seal(Shape.V, Shape.V));
            s.Stroke(Hand(Shape.V, -3f, 3f), 0.6f);
            Assert.AreEqual(1, s.Flow);
            s.Stroke(Hand(Shape.V, -3f, 3f), 0.6f);
            Assert.AreEqual(2, s.Flow, "hình cũ: +1");
            s.Stroke(Hand(Shape.Z, -3f, 3f), 0.6f);
            Assert.AreEqual(4, s.Flow, "đổi hình: +2");
            s.Stroke(Hand(Shape.Caret, -3f, 3f), 0.6f);
            Assert.AreEqual(6, s.Flow);
            Assert.AreEqual(6, s.BestFlow);
            Steps(s, 1.6f + s.Config.Path.FlowSeconds + s.Config.Path.FlowFade * 7f);
            Assert.AreEqual(0, s.Flow, "nghỉ tay thì tụt hết");
        }

        // ------------------------------------------------------------------ Bão nét

        private static HuntSimulation Stormy(out List<HuntMonster> m)
        {
            HuntSimulation s = Field(MonsterKind.Slime, 40000f, out m, null, null, Seal(Shape.Spiral));   // trâu: thanh đầy chậm, đừng gục trước
            for (int i = 0; i < 3; i++)
            {
                m[i].X = -1f + i;
                m[i].Y = 0f;
            }
            for (int i = 0; i < 600 && !s.StormReady; i++)   // vẽ nhiều nét trúng đàn cho đầy thanh
            {
                var l = new HuntStroke();
                for (int k = 0; k <= 12; k++) l.Add((i % 2 == 0 ? 1f : -1f) * (-3f + k * 0.5f), 0f);
                s.Stroke(l, 0.5f);
                Steps(s, 0.6f);
            }
            Assert.IsTrue(s.StormReady, "hạ quái / trúng nhiều thì đầy thanh");
            for (int i = 0; i < 3; i++)   // vẽ cả phút thì choáng đã hết, quái đi lung tung: xếp lại chỗ cũ
            {
                m[i].X = -1f + i;
                m[i].Y = 0f;
                m[i].StunLeft = 99f;
                m[i].Phase = MonsterPhase.Stunned;
            }
            return s;
        }

        [Test]
        public void Storm_TheFingerIsTheBlade_AndEndsWithABlast()
        {
            HuntSimulation s = Stormy(out List<HuntMonster> m);
            Assert.IsTrue(s.StartStorm());
            Assert.IsFalse(s.StartStorm(), "đang bão rồi");
            Assert.AreEqual(0f, s.Storm01);
            int hurts = s.Hurts;
            var all = new List<HuntEvent>();
            for (int i = 0; s.Storming && i < 600; i++)
            {
                s.StormMove(i % 2 == 0 ? 2.5f : -2.5f, 0f);
                s.Step();
                all.AddRange(s.Events);
            }
            Assert.Greater(s.StormCuts, 15);
            Assert.AreEqual(s.StormCuts, all.First(x => x.Kind == HuntEventKind.StormEnd).Value);
            Assert.AreEqual(3, all.Count(x => x.Kind == HuntEventKind.Hit && (x.Tag & HuntHitTag.Storm) != 0 && (x.Tag & HuntHitTag.Finisher) != 0), "hết bão: mọi con vừa bị chém nổ 1 lượt");
            Assert.AreEqual(0, m[2].Seals.Count, "chém loạn cũng vỡ ấn");
            Assert.AreEqual(hurts, s.Hurts);
            Assert.AreEqual(1, s.Storms);
        }

        [Test]
        public void Storm_HoldingStill_CutsNothing()
        {
            HuntSimulation s = Stormy(out _);
            s.StartStorm();
            s.StormMove(-4f, 3f);
            int cuts = s.StormCuts;
            for (int i = 0; i < 30; i++)
            {
                s.StormMove(-4f, 3f);
                s.Step();
            }
            Assert.AreEqual(cuts, s.StormCuts);
        }

        // ------------------------------------------------------------------ đàn quái

        /// <summary>G96: màn đầu vài con, càng về sau càng đông; ấn chỉ dùng hình bé đã học + hình đang dạy ở đúng màn đó.</summary>
        [Test]
        public void Stages_GrowFromAHandfulToACrowd_AndOnlyAskForShapesAlreadyTaught()
        {
            float first = 0f, last = 0f;
            for (int k = 0; k < SkillBook.StagesPerMap * SkillBook.Maps; k++)
            {
                HuntPlan p = HuntRig.Stage(k, BattleElement.Fire, out HunterStats pet, out BattleKit kit);
                int known = SkillBook.Shapes(SkillBook.Learned(i => i <= k));
                IEnumerable<Shape> asked = p.Waves.SelectMany(w => w.Spawns).Where(x => x.Seals != null).SelectMany(x => x.Seals);
                if (p.BossSeals != null) asked = asked.Concat(p.BossSeals.SelectMany(x => x));
                foreach (Shape x in asked.Distinct()) Assert.AreNotEqual(0, known & (1 << (int)x), HuntRig.Code(k) + " đòi hình chưa học: " + x);
                SkillInfo lesson = SkillBook.TaughtAt(k);
                if (lesson != null) CollectionAssert.Contains(asked.ToList(), lesson.Shape, HuntRig.Code(k) + " phải có ấn của chiêu sắp học");
                if (k < 10) first += p.TotalMonsters / 10f;
                if (k >= 90) last += p.TotalMonsters / 10f;
                if (k % 10 != 5) continue;
                var sim = new HuntSimulation(p, pet, 7, null, kit);
                var bot = new HuntPathBot(0.5f, 3);
                int most = 0;
                for (int i = 0; i < 3600 && sim.Outcome == HuntOutcome.None; i++)
                {
                    bot.Act(sim, sim.Config.TickSeconds);
                    sim.Step();
                    most = Math.Max(most, sim.Monsters.Count(x => x.IsAlive && !x.Def.Boss));
                }
                Assert.LessOrEqual(most, sim.Config.Path.MaxAlive + 3, HuntRig.Code(k));
            }
            Assert.Less(first, 25f, "map 1 ít quái");
            Assert.Greater(last, first * 1.8f, "map 10 đông");
        }

        /// <summary>G75: càng về sau ấn càng nhiều lớp; trùm nào cũng tự bật ấn hộ thể.</summary>
        [Test]
        public void LaterChapters_StackMoreSealLayers()
        {
            float Layers(int region)
            {
                int seals = 0, layers = 0;
                for (int n = 0; n < 6; n++)
                    foreach (HuntSpawn s in HuntRig.Stage(region * 10 + n, BattleElement.Fire, out _, out _).Waves.SelectMany(w => w.Spawns))
                        if (s.Seals != null)
                        {
                            seals++;
                            layers += s.Seals.Length;
                        }
                return layers / (float)seals;
            }
            Assert.Greater(Layers(4), Layers(0));
            Assert.Greater(Layers(9), Layers(4));
            for (int map = 0; map < 10; map++)
                Assert.GreaterOrEqual(HuntRig.Stage(map * 10 + 9, BattleElement.Fire, out _, out _).BossSeals.Length, 2, "trùm map " + (map + 1));
        }
    }
}
