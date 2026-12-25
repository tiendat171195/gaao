using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>
    /// Phase 20.4: chuyển động riêng từng loài trên thân da liền (CreatureMotion, C# thuần) — đủ 5 loài có bộ chuyển động (loài khác chưa có),
    /// không bao giờ ra NaN dù chạy mọi kiểu đòn / thủ / tập tính / trò / ngủ / bay, đứng yên thì 4 bàn chân bám đất, đi thì có chân nhấc lên mà
    /// chân đứng vẫn chạm đất, cùng lệnh ra cùng dáng (tất định), mỗi kiểu đòn của loài làm thân đổi dáng thật, ngồi / nằm hạ thân, chồm nâng ngực,
    /// chim / rồng muốn bay thì bay lên, rắn cuộn thì chóp đuôi về gần thân trước.
    /// </summary>
    public class MotionTests
    {
        private const float Dt = 1f / 60f;

        private static (SculptSpec spec, CreatureMotion cm) Make(Species s, int variant = 0, AdultForm form = AdultForm.Fire, int seed = 3)
        {
            SculptSpec spec = SpeciesSculpt.For(DnaGenerator.Random(new SeededRandom(21), 1, s, variant), EvolutionStage.Adult, form);
            CreatureMotion cm = CreatureMotion.Create(spec, SpeciesCatalog.Get(s), seed);
            cm.Scale = spec.Scale;
            return (spec, cm);
        }

        private static void Run(CreatureMotion cm, float seconds)
        {
            int n = Math.Max(1, (int)Math.Round(seconds / Dt));
            for (int i = 0; i < n; i++) cm.Update(Dt);
        }

        private static bool Finite(CreatureMotion cm)
        {
            CreatureRig r = cm.Rig;
            for (int i = 0; i < r.Count; i++)
                if (!MotionMath.Finite(r.Local[i]) || !MotionMath.Finite(r.Offset[i]) || !MotionMath.Finite(r.WorldPos[i])) return false;
            return MotionMath.Finite(cm.RootPos) && MotionMath.Finite(cm.RootRot) && MotionMath.Finite(cm.RootScale) && float.IsFinite(cm.EyeOpen);
        }

        /// <summary>Góc lệch lớn nhất (độ) giữa 2 bộ xoay cục bộ.</summary>
        private static float MaxDiff(Quaternion[] a, Quaternion[] b)
        {
            float best = 0f;
            for (int i = 0; i < a.Length; i++)
            {
                float d = Math.Abs(Quaternion.Dot(Quaternion.Normalize(a[i]), Quaternion.Normalize(b[i])));
                float deg = 2f * MathF.Acos(Math.Min(1f, d)) / MotionMath.Deg;
                best = Math.Max(best, deg);
            }
            return best;
        }

        private static string[] Paws(Species s) =>
            s == Species.Sparrow ? new[] { SpeciesBones.Foot(SpeciesBones.LegL), SpeciesBones.Foot(SpeciesBones.LegR) }
            : new[] { SpeciesBones.Foot(SpeciesBones.LegFL), SpeciesBones.Foot(SpeciesBones.LegFR), SpeciesBones.Foot(SpeciesBones.LegBL), SpeciesBones.Foot(SpeciesBones.LegBR) };

        [Test]
        public void Create_OnlyShowcaseSpeciesHaveMotion()
        {
            foreach (Species s in SpeciesForms.ShowcaseSpecies)
            {
                var (spec, cm) = Make(s);
                Assert.IsNotNull(cm, s.ToString());
                Assert.AreEqual(spec.Bones.Count, cm.Rig.Count, s.ToString());
            }
            Assert.IsNull(CreatureMotion.Create(null, SpeciesCatalog.Get(Species.Cat), 1));
            SculptSpec cat = SpeciesSculpt.For(DnaGenerator.Random(new SeededRandom(2), 1, Species.Cat, 0), EvolutionStage.Adult, AdultForm.Water);
            Assert.IsNull(CreatureMotion.Create(cat, SpeciesCatalog.Get(Species.Dog), 1), "loài chưa làm đẹp dùng hoạt cảnh cũ");
        }

        [Test]
        public void EveryActionOfEverySpecies_StaysFinite()
        {
            var motions = (AttackMotion[])Enum.GetValues(typeof(AttackMotion));
            var idles = (IdleAct[])Enum.GetValues(typeof(IdleAct));
            var tricks = (TrickKind[])Enum.GetValues(typeof(TrickKind));
            foreach (Species s in SpeciesForms.ShowcaseSpecies)
            {
                var (_, cm) = Make(s, 5, AdultForm.Shadow);   // dòng máu đặc biệt (2 đầu, răng kiếm...) cũng phải chạy
                foreach (AttackMotion m in motions)
                {
                    cm.PlayAttack(m, 0.45f, 0.3f);
                    Run(cm, 1.2f);
                    Assert.IsTrue(Finite(cm), s + " đòn " + m);
                }
                foreach (IdleAct a in idles)
                {
                    cm.PlayIdle(a, 2f);
                    Run(cm, 2.1f);
                    Assert.IsTrue(Finite(cm), s + " tập tính " + a);
                }
                foreach (TrickKind k in tricks)
                {
                    cm.PlayTrick(k);
                    Run(cm, 2.5f);
                    Assert.IsTrue(Finite(cm), s + " trò " + k);
                }
                cm.SetGuard(1f);
                Run(cm, 0.8f);
                cm.SetGuard(0f);
                cm.PlayEat();
                cm.PlayBathe();
                cm.PlayYawn();
                cm.PlayCry();
                cm.PlayRefuse();
                cm.PlayHop();
                cm.PlayTrain(1f);
                cm.PettedGoal = 1f;
                cm.LookAt = new Vector3(0.6f, 0.3f, 1f);
                Run(cm, 2.5f);
                Assert.IsTrue(Finite(cm), s + " ăn / tắm / ngáp / kêu / tập / vuốt ve / nhìn");
                cm.Speed = 3.4f;
                cm.FlyWish = true;
                Run(cm, 2f);
                Assert.IsTrue(Finite(cm), s + " chạy / bay");
                cm.Speed = 0f;
                cm.FlyWish = false;
                cm.Sleep = true;
                Run(cm, 4f);
                Assert.IsTrue(Finite(cm), s + " ngủ");
                Assert.Less(cm.EyeOpen, 0.05f, s + " ngủ thì nhắm mắt");
            }
        }

        [Test]
        public void Standing_PawsStayOnTheGround()
        {
            foreach (Species s in new[] { Species.Cat, Species.Tiger, Species.Dragon, Species.Sparrow })
            {
                var (_, cm) = Make(s);
                Run(cm, 1f);
                foreach (string paw in Paws(s))
                {
                    int i = cm.Rig[paw];
                    Assert.GreaterOrEqual(i, 0, s + " có xương " + paw);
                    Assert.AreEqual(cm.Rig.Rest[i].Y, cm.Rig.WorldPos[i].Y, 0.012f, s + " " + paw + " đứng yên phải chạm đất");
                }
            }
        }

        [Test]
        public void Walking_LiftsFeetWhileStanceFeetTouchGround()
        {
            foreach (Species s in new[] { Species.Cat, Species.Tiger, Species.Dragon })
            {
                var (_, cm) = Make(s);
                cm.Speed = 1.6f;
                Run(cm, 0.6f);
                float maxLift = 0f;
                int grounded = 0, samples = 0;
                for (int f = 0; f < 90; f++)
                {
                    cm.Update(Dt);
                    foreach (string paw in Paws(s))
                    {
                        int i = cm.Rig[paw];
                        float lift = cm.Rig.WorldPos[i].Y - cm.Rig.Rest[i].Y;
                        maxLift = Math.Max(maxLift, lift);
                        samples++;
                        if (lift < 0.006f) grounded++;
                    }
                }
                TestContext.Out.WriteLine($"{s}: chạm đất {100f * grounded / samples:F0}% thời gian, nhấc {maxLift * 100f:F1} cm");
                Assert.Greater(maxLift, 0.015f, s + ": đi thì phải nhấc chân");
                Assert.Greater(grounded, samples / 3, s + ": phần lớn thời gian vẫn có chân bám đất");
            }
        }

        [Test]
        public void SameCommands_GiveSamePose()
        {
            foreach (Species s in SpeciesForms.ShowcaseSpecies)
            {
                var (_, a) = Make(s, seed: 9);
                var (_, b) = Make(s, seed: 9);
                foreach (CreatureMotion cm in new[] { a, b })
                {
                    cm.Speed = 1.6f;
                    Run(cm, 1.3f);
                    cm.Speed = 0f;
                    cm.PlayAttack(SpeciesCatalog.Get(s).Heavy, 0.5f, 0.2f);
                    Run(cm, 0.45f);
                }
                Assert.AreEqual(0f, MaxDiff(a.Rig.Local, b.Rig.Local), 1e-4f, s.ToString());
                Assert.AreEqual(a.RootPos.Y, b.RootPos.Y, 1e-6f, s.ToString());
            }
        }

        [Test]
        public void EachSpeciesAttack_ChangesThePose()
        {
            foreach (Species s in SpeciesForms.ShowcaseSpecies)
            {
                SpeciesDef def = SpeciesCatalog.Get(s);
                var used = new HashSet<AttackMotion> { def.Quick, def.Heavy, def.Dive, def.Cast, def.Ultimate };
                foreach (AttackMotion m in FormMotions(s)) used.Add(m);
                foreach (AttackMotion m in used)
                {
                    var (_, idle) = Make(s);
                    var (_, atk) = Make(s);
                    Run(idle, 0.5f);
                    Run(atk, 0.05f);
                    atk.PlayAttack(m, 0.45f, 0f);
                    Run(atk, 0.45f);
                    float diff = MaxDiff(idle.Rig.Local, atk.Rig.Local) + Math.Abs(idle.RootPos.Y - atk.RootPos.Y) * 100f
                                 + MathF.Acos(Math.Min(1f, Math.Abs(Quaternion.Dot(idle.RootRot, atk.RootRot)))) * 2f / MotionMath.Deg;
                    Assert.Greater(diff, 8f, s + ": đòn " + m + " phải đổi dáng rõ");
                }
            }
        }

        [Test]
        public void HeldPoses_BendCurlsBothEndsSameSide_SitLowersHips_BellyRollsOver()
        {
            var (_, still) = Make(Species.Cat);
            Run(still, 1f);
            int head = still.Rig[SpeciesBones.Head], tip = still.Rig[SpeciesBones.SocketTailTip], body = still.Rig[SpeciesBones.Body];
            float headX = still.Rig.WorldPos[head].X, tipX = still.Rig.WorldPos[tip].X;

            foreach (float bend in new[] { 50f, -50f })
            {
                var (_, cm) = Make(Species.Cat);
                cm.BendGoal = bend;
                Run(cm, 1.5f);
                float dh = cm.Rig.WorldPos[head].X - headX, dt = cm.Rig.WorldPos[tip].X - tipX;
                Assert.Greater(Math.Abs(dh), 0.03f, "uốn người: đầu phải lệch sang bên");
                Assert.Greater(Math.Abs(dt), 0.03f, "uốn người: chóp đuôi phải lệch sang bên");
                Assert.AreEqual(Math.Sign(dh), Math.Sign(dt), "uốn cong hình chữ C: đầu và đuôi cùng một phía (đuổi đuôi)");
                Assert.AreEqual(bend > 0 ? -1 : 1, Math.Sign(dh), "Bend dương = cong sang trái (-X)");
                Assert.IsTrue(Finite(cm));
            }

            var (_, sit) = Make(Species.Cat);
            sit.SitGoal = 1f;
            Run(sit, 1.5f);
            Assert.Less(sit.Rig.WorldPos[body].Y, still.Rig.WorldPos[body].Y - 0.03f, "ngồi giữ dáng: hông hạ xuống");

            foreach (bool rigid in new[] { false, true })
            {
                var (_, belly) = Make(Species.Cat);
                belly.RigidMesh = rigid;
                belly.BellyGoal = 1f;
                Run(belly, 3f);
                Vector3 up = Vector3.Transform(Vector3.UnitY, belly.RootRot);
                Assert.Less(up.Y, -0.5f, "nằm ngửa: lưng xuống đất, bụng lên trời (cả model cứng Hunyuan)");
                Assert.IsTrue(Finite(belly));
            }

            var (_, knead) = Make(Species.Cat);
            knead.KneadGoal = 1f;
            int fl = knead.Rig[SpeciesBones.Foot(SpeciesBones.LegFL)];
            float lo = 9f, hi = -9f;
            for (int i = 0; i < 90; i++) { knead.Update(Dt); lo = Math.Min(lo, knead.Rig.WorldPos[fl].Y); hi = Math.Max(hi, knead.Rig.WorldPos[fl].Y); }
            Assert.Greater(hi - lo, 0.01f, "nhồi đệm: chân trước nhấc lên giẫm xuống");
        }

        [Test]
        public void SitLieRear_MoveTheBody()
        {
            foreach (Species s in new[] { Species.Cat, Species.Tiger, Species.Dragon })
            {
                var (_, stand) = Make(s);
                Run(stand, 0.5f);
                int body = stand.Rig[SpeciesBones.Body], chest = stand.Rig[SpeciesBones.Chest];
                float hip = stand.Rig.WorldPos[body].Y, chestY = stand.Rig.WorldPos[chest].Y;

                var (_, sit) = Make(s);
                sit.PlayTrick(TrickKind.Sit);
                Run(sit, 0.85f);
                Assert.Less(sit.Rig.WorldPos[body].Y, hip - 0.03f, s + ": ngồi thì hông hạ xuống");

                var (_, sleep) = Make(s);
                sleep.Sleep = true;
                Run(sleep, 3f);
                Assert.Less(sleep.Rig.WorldPos[chest].Y, chestY - 0.03f, s + ": ngủ thì nằm xuống");

                var (_, rear) = Make(s);
                rear.PlayTrick(TrickKind.Dance);
                Run(rear, 1.2f);
                Assert.Greater(rear.Rig.WorldPos[chest].Y, chestY + 0.02f, s + ": nhảy múa đứng 2 chân thì ngực nâng lên");
            }
        }

        [Test]
        public void Flyers_TakeOffWhenTheyWantTo_GroundCreaturesDont()
        {
            foreach (Species s in new[] { Species.Sparrow, Species.Dragon })
            {
                var (_, cm) = Make(s);
                cm.FlyWish = true;
                Run(cm, 2f);
                Assert.Greater(cm.Air, 0.9f, s + " bay lên");
                Assert.Greater(cm.RootPos.Y, 0.25f, s + " ở trên cao");
                cm.FlyWish = false;
                Run(cm, 4f);
                Assert.Less(cm.Air, 0.05f, s + " đứng yên lâu thì đáp xuống");
            }
            foreach (Species s in new[] { Species.Cat, Species.Snake })
            {
                var (_, cm) = Make(s);
                cm.FlyWish = true;
                cm.Speed = 3.4f;
                Run(cm, 2f);
                Assert.AreEqual(0f, cm.Air, 1e-6f, s + " không bay");
            }
        }

        [Test]
        public void Swimming_PaddlesWithTheHeadUp_AndNeverFliesFromTheWater()
        {
            foreach (Species s in new[] { Species.Cat, Species.Tiger, Species.Dragon, Species.Snake, Species.Sparrow })
            {
                var (_, cm) = Make(s);
                cm.Bathing = true;
                cm.Swim = 1f;
                cm.FlyWish = true;   // muốn bay cũng không bay khỏi mặt nước
                Run(cm, 1.5f);
                Assert.IsTrue(Finite(cm), s + " bơi không ra NaN");
                Assert.AreEqual(0f, cm.Air, 1e-6f, s + " đang tắm không bay");
                Assert.Less(cm.Last.HeadPitch, -4f, s + " ngẩng đầu khỏi mặt nước");
                if (s == Species.Snake || s == Species.Sparrow) continue;
                float lifted = 0f;
                for (int f = 0; f < 60; f++)
                {
                    cm.Update(Dt);
                    foreach (string paw in Paws(s))
                    {
                        int i = cm.Rig[paw];
                        lifted = Math.Max(lifted, cm.Rig.WorldPos[i].Y - cm.Rig.Rest[i].Y);
                    }
                }
                Assert.Greater(lifted, 0.01f, s + " chân quạt nước (nhấc khỏi đáy)");
                cm.Bathing = false;
                cm.Swim = 0f;
                cm.FlyWish = false;
                Run(cm, 2f);
                foreach (string paw in Paws(s))
                {
                    int i = cm.Rig[paw];
                    Assert.AreEqual(cm.Rig.Rest[i].Y, cm.Rig.WorldPos[i].Y, 0.012f, s + " lên bờ: " + paw + " chạm đất lại");
                }
            }
        }

        [Test]
        public void SparrowHops_DragonWalks_WhenStrolling()
        {
            var (_, bird) = Make(Species.Sparrow);
            bird.Speed = 1.6f;
            float maxY = 0f;
            for (int i = 0; i < 120; i++)
            {
                bird.Update(Dt);
                maxY = Math.Max(maxY, bird.RootPos.Y);
            }
            Assert.Less(bird.Air, 0.05f, "chim đi dạo thì nhảy cóc trên đất, không bay");
            Assert.Greater(maxY, 0.01f, "nhảy cóc: thân nảy lên khỏi đất");

            var (_, dragon) = Make(Species.Dragon);
            dragon.Speed = 1.6f;
            Run(dragon, 2f);
            Assert.Less(dragon.Air, 0.05f, "rồng đi dạo thì đi bộ");
            dragon.Speed = 3.4f;
            Run(dragon, 2f);
            Assert.Greater(dragon.Air, 0.9f, "rồng chạy nhanh thì bay");
        }

        [Test]
        public void SnakeCoil_BringsTailTowardTheFront()
        {
            var (_, straight) = Make(Species.Snake);
            straight.PlayIdle(IdleAct.Sunbathe, 2.6f);
            Run(straight, 1.3f);
            var (_, coiled) = Make(Species.Snake);
            coiled.PlayIdle(IdleAct.CoilRest, 2.6f);
            Run(coiled, 1.3f);
            int body = straight.Rig[SpeciesBones.Body], tip = straight.Rig[SpeciesBones.SocketTailTip];
            float a = (straight.Rig.WorldPos[tip] - straight.Rig.WorldPos[body]).Length();
            float b = (coiled.Rig.WorldPos[tip] - coiled.Rig.WorldPos[body]).Length();
            Assert.Less(b, a * 0.6f, "cuộn tròn: chóp đuôi về gần thân trước");
        }

        [Test]
        public void GazeLightsTheEyes_AndPounceLeaps()
        {
            var (_, snake) = Make(Species.Snake);
            snake.PlayAttack(AttackMotion.Gaze, 0.5f);
            Run(snake, 0.5f);
            Assert.Greater(snake.EyeGlow, 0.6f, "nhìn hóa đá: mắt lóe sáng");

            var (_, cat) = Make(Species.Cat);
            cat.PlayAttack(AttackMotion.Pounce, 0.5f);
            float top = 0f;
            for (int i = 0; i < 40; i++)
            {
                cat.Update(Dt);
                top = Math.Max(top, cat.RootPos.Y);
            }
            Assert.Greater(top, 0.04f, "vồ: bật khỏi đất");
        }

        /// <summary>Mọi kiểu dáng tung chiêu mà 5 bộ chiêu Loài × Hệ của loài dùng (FormSkills: 3 chiêu hệ + 2 cấp Tuyệt chiêu).</summary>
        private static IEnumerable<AttackMotion> FormMotions(Species s)
        {
            foreach (BattleElement e in new[] { BattleElement.Fire, BattleElement.Water, BattleElement.Light, BattleElement.Steel, BattleElement.Shadow })
            {
                var kit = new BattleKit(e, 4, (int)s, 0);
                for (int slot = 0; slot < 4; slot++)
                {
                    SkillSpec spec = FormSkills.PreviewSpec(kit, slot);
                    if (spec?.Motion != null) yield return spec.Motion.Value;
                }
                SkillSpec ult2 = FormSkills.Ultimate(kit, 2);
                if (ult2?.Motion != null) yield return ult2.Motion.Value;
            }
        }
    }
}
