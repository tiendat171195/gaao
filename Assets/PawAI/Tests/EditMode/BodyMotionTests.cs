using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>
    /// 24/12 (Dat: "làm nét model và xương, cách di chuyển, cử động, lông da bay trong gió không lỗi; không đi xuyên vật thể cứng"):
    /// bàn chân bám đất, xoay có đà, đầu / mông / đuôi không vào tường, thịt rung rồi đứng, lông ngả theo đà, 5 kiểu nằm, các kiểu nhảy và cào khác nhau thật,
    /// da giữa 2 chân không bị kéo toạc, khớp không bật.
    /// </summary>
    public class BodyMotionTests
    {
        private const float Dt = 1f / 60f;
        private const float Deg = MathF.PI / 180f;

        /// <summary>Mèo có số đo da: mỗi khối thân là 1 vỏ cầu / ống quanh khớp (đủ để đo như lưới thật).</summary>
        private static FelineMotion Cat(int seed = 5) => Cat(seed, false, out _, out _);

        /// <summary>`legs` = bọc cả da chân; `skin`, `owner` = mọi đỉnh da + xương của nó (để đo da thật chạm đất).</summary>
        private static FelineMotion Cat(int seed, bool legs, out List<Vector3> skin, out List<int> owner)
        {
            SculptSpec spec = SpeciesSculpt.For(DnaGenerator.Random(new SeededRandom(21), 1, Species.Cat, 0), EvolutionStage.Adult, AdultForm.Fire);
            var cm = (FelineMotion)CreatureMotion.Create(spec, SpeciesCatalog.Get(Species.Cat), seed);
            CreatureRig r = cm.Rig;
            var pos = new List<Vector3>();
            var bones = new List<int>();
            void Ball(string bone, Vector3 c, Vector3 radii)
            {
                int b = r[bone];
                if (b < 0) return;
                for (int i = 0; i <= 8; i++)
                    for (int j = 0; j < 12; j++)
                    {
                        float a = i / 8f * MathF.PI, h = j / 12f * MathF.PI * 2f;
                        pos.Add(c + new Vector3(MathF.Sin(a) * MathF.Cos(h) * radii.X, MathF.Cos(a) * radii.Y, MathF.Sin(a) * MathF.Sin(h) * radii.Z));
                        bones.Add(b);
                    }
            }
            Vector3 body = r.Rest[r[SpeciesBones.Body]], chest = r.Rest[r[SpeciesBones.Chest]], head = r.Rest[r[SpeciesBones.Head]];
            float belly = 0.45f * body.Y;
            Ball(SpeciesBones.Body, body, new Vector3(belly, belly, belly));
            Ball(SpeciesBones.Chest, chest, new Vector3(belly * 0.9f, belly * 0.9f, belly * 0.9f));
            float skull = Math.Max(0.06f, spec.HeadRadius);
            Ball(SpeciesBones.Head, new Vector3(0f, head.Y + 0.4f * skull, head.Z + 0.2f * skull), new Vector3(skull));
            var tail = new List<Vector3>();
            for (int i = 0; r[SpeciesBones.TailN(i)] >= 0; i++)
            {
                tail.Add(r.Rest[r[SpeciesBones.TailN(i)]]);
                Ball(SpeciesBones.TailN(i), tail[i], new Vector3(0.025f));
            }
            if (legs)
                foreach (string leg in new[] { SpeciesBones.LegFL, SpeciesBones.LegFR, SpeciesBones.LegBL, SpeciesBones.LegBR })
                    for (int i = 0; i < r.Count; i++)
                        if (r.Names[i].StartsWith(leg, StringComparison.Ordinal))
                        {
                            float thick = Math.Min(0.03f, Math.Max(0.008f, r.Rest[i].Y));
                            Ball(r.Names[i], r.Rest[i], new Vector3(thick));
                        }
            skin = pos;
            owner = bones;
            var w4 = new float[4 * pos.Count];
            var b4 = new int[4 * pos.Count];
            for (int i = 0; i < pos.Count; i++)
            {
                w4[4 * i] = 1f;
                b4[4 * i] = bones[i];
            }
            cm.Fit = BodyFit.Measure(pos, b4, w4, r.Names, tail);
            Assert.IsNotNull(cm.Fit);
            Assert.Greater(cm.Fit.HeadRadius, 0f);
            Assert.Greater(cm.Fit.Head.Count, 5);
            return cm;
        }

        private static void Run(CreatureMotion cm, float seconds, Action<float> each = null)
        {
            int n = (int)Math.Round(seconds / Dt);
            for (int i = 0; i < n; i++)
            {
                cm.Update(Dt);
                each?.Invoke((i + 1) * Dt);
            }
        }

        private static float Angle(Quaternion a, Quaternion b) => 2f * MathF.Acos(Math.Min(1f, MathF.Abs(Quaternion.Dot(Quaternion.Normalize(a), Quaternion.Normalize(b))))) / Deg;

        private static float PoseGap(Quaternion[] a, Quaternion[] b) => a.Zip(b, Angle).Max();

        // ---------------------------------------------------------------- xoay người, bước chân

        [Test]
        public void Turn_HasWeight_NeverSnapsNorOvershoots()
        {
            var t = new BodyTrack();
            t.Place(Vector3.Zero, 0f);
            t.Update(Dt, 0f, 420f);
            float last = t.Yaw, most = 0f;
            for (int i = 0; i < 90; i++)
            {
                t.Place(Vector3.Zero, 140f);
                t.Update(Dt, 0f, 420f);
                float step = MathF.Abs(BodyTrack.Wrap(t.Yaw - last));
                Assert.LessOrEqual(step, 420f * Dt + 0.01f, "không giật góc");
                most = Math.Max(most, t.Yaw);
                last = t.Yaw;
                if (i == 3) Assert.Less(t.Yaw, 20f, "bắt đầu êm");
            }
            Assert.AreEqual(140f, t.Yaw, 1f);
            Assert.Less(most, 146f, "tới nơi hãm lại, không văng quá");
        }

        [Test]
        public void Turn_GoalReversedMidTurn_SpineFlowsNoJump()
        {
            FelineMotion cm = Cat();
            cm.Place(Vector3.Zero, 0f);
            Run(cm, 0.5f);
            Quaternion[] was = null;
            float worst = 0f;
            for (int i = 0; i < 100; i++)
            {
                cm.Place(Vector3.Zero, i < 40 ? 150f : -60f);
                cm.Update(Dt);
                Quaternion[] now = { cm.Rig.Local[cm.Rig[SpeciesBones.Chest]], cm.Rig.Local[cm.Rig[SpeciesBones.Body]] };
                if (was != null) worst = Math.Max(worst, PoseGap(was, now));
                was = now;
            }
            Assert.Less(worst, 7f, "ngực / hông không bật khi đổi hướng đột ngột");
        }

        private static (PawSteps s, Vector3[] home, float[] phase) Steps() =>
            (new PawSteps(), new[] { new Vector3(-0.08f, 0f, 0.2f), new Vector3(0.08f, 0f, 0.2f), new Vector3(-0.08f, 0f, -0.2f), new Vector3(0.08f, 0f, -0.2f) }, new float[4]);

        [Test]
        public void Walk_PlantedPawsStayPut_ThenSettleUnderBody()
        {
            var (s, home, phase) = Steps();
            Vector3 pos = Vector3.Zero, vel = new Vector3(0f, 0f, 0.8f);
            float[] off = { 0.25f, 0.75f, 0f, 0.5f };
            float gait = 0f;
            var last = new Vector3[4];
            var planted = new bool[4];
            int lifted = 0;
            for (int f = 0; f < 240; f++)
            {
                bool go = f < 150;
                if (go) pos += vel * Dt;
                gait += Dt * 1.8f;
                for (int i = 0; i < 4; i++) phase[i] = MotionMath.Frac(gait + off[i]);
                s.Step(Dt, pos, 0f, go ? vel : Vector3.Zero, 0f, home, phase, go, 0.62f, 1.8f, 0.4f, 0.06f, false, null, 0.02f);
                for (int i = 0; i < 4; i++)
                {
                    PawSteps.Out o = s.Result[i];
                    bool down = o.Swing <= 0f && o.At.Y < 0.004f;
                    float move = f > 0 ? Vector3.Distance(o.At, last[i]) : 0f;
                    Assert.Less(move, 0.09f, "bàn chân không nhảy cóc (khung " + f + ")");
                    if (down && planted[i] && f > 30 && go) Assert.Less(move, 0.012f, "đã đặt xuống thì không trượt (khung " + f + ")");
                    if (!down) lifted++;
                    planted[i] = down;
                    last[i] = o.At;
                }
            }
            Assert.Greater(lifted, 60, "có nhấc chân");
            for (int i = 0; i < 4; i++) Assert.Less(Vector3.Distance(s.Result[i].At, pos + home[i]), 0.08f, "đứng lại thì chân về dưới thân");
            Assert.AreEqual(0, s.Swinging);
        }

        [Test]
        public void TurnInPlace_StepsAround_NeverMoreThanTwoPawsUp()
        {
            var (s, home, phase) = Steps();
            int steps = 0;
            for (int f = 0; f < 200; f++)
            {
                float yaw = Math.Min(120f, f * 1.6f);
                s.Step(Dt, Vector3.Zero, yaw, Vector3.Zero, f * 1.6f < 120f ? 96f : 0f, home, phase, false, 0.62f, 1.8f, 0.3f, 0.06f, false, null, 0.02f);
                Assert.LessOrEqual(s.Swinging, 2);
                if (s.Swinging > 0) steps++;
            }
            Assert.Greater(steps, 20, "xoay tại chỗ thì phải bước chân");
            for (int i = 0; i < 4; i++) Assert.Less(MathF.Abs(BodyTrack.Wrap(s.Result[i].Yaw - 120f)), 25f, "bàn chân xoay theo thân");
        }

        // ---------------------------------------------------------------- vật cứng

        [Test]
        public void Solid_PushesPointAllTheWayOut()
        {
            var shapes = new[]
            {
                Solid.Box(new Vector3(1f, 0.5f, 0f), new Vector3(0.3f, 0.5f, 0.6f), MotionMath.Euler(0f, 35f, 0f)),
                Solid.Ball(new Vector3(1f, 0.5f, 0f), 0.5f),
                Solid.Post(new Vector3(1f, 0.5f, 0f), 0.2f, 0.5f),
            };
            var rnd = new Random(4);
            foreach (Solid s in shapes)
                for (int i = 0; i < 300; i++)
                {
                    var p = new Vector3(1f + (float)rnd.NextDouble() - 0.5f, (float)rnd.NextDouble(), (float)rnd.NextDouble() - 0.5f);
                    if (s.Push(p, 0.05f, out Vector3 a))
                    {
                        Assert.IsTrue(MotionMath.Finite(a));
                        Assert.IsFalse(s.Push(p + a * 1.002f, 0.049f, out Vector3 again) && again.Length() > 0.004f, s.Shape + " đẩy 1 lần là ra hẳn");
                    }
                    if (s.PushFlat(p, 0.05f, out Vector3 b)) Assert.AreEqual(0f, b.Y, 1e-5f, "đẩy ngang: bé không bị nhấc lên");
                }
            Assert.IsFalse(shapes[0].Push(new Vector3(3f, 0.5f, 0f), 0.05f, out _));
        }

        [TestCase(0f, 0.3f)]
        [TestCase(90f, 0.1f)]
        [TestCase(180f, 0.2f)]
        public void HeadRumpAndTail_StayOutOfWall(float yaw, float wall)
        {
            FelineMotion cm = Cat();
            // tường ở z ≥ wall: bé quay mặt, quay hông, quay mông vào tường
            cm.Solids = new List<Solid> { Solid.Box(new Vector3(0f, 1f, wall + 0.5f), new Vector3(3f, 1f, 0.5f), Quaternion.Identity) };
            for (int f = 0; f < 150; f++)
            {
                cm.Place(Vector3.Zero, yaw);
                cm.Update(Dt);
                if (f < 40) continue;
                CreatureRig r = cm.Rig;
                foreach (BodyFit.Point p in cm.Fit.Head)
                {
                    int b = r[p.Bone];
                    float z = cm.ToWorld(r.WorldPos[b] + MotionMath.Rotate(r.WorldRot[b], p.At - r.Rest[b])).Z;
                    Assert.Less(z, wall + 0.02f, "đầu không vào tường");
                }
                for (int i = 0; r[SpeciesBones.TailN(i)] >= 0; i++) Assert.Less(cm.ToWorld(r.WorldPos[r[SpeciesBones.TailN(i)]]).Z, wall + 0.02f, "đuôi không vào tường");
            }
            Assert.Greater(cm.Pushed, 0.01f, "thân tự lùi ra");
            cm.Solids.Clear();
            for (int f = 0; f < 120; f++)
            {
                cm.Place(Vector3.Zero, yaw);
                cm.Update(Dt);
            }
            Assert.Less(cm.Pushed, 0.005f, "hết tường thì về chỗ");
        }

        [Test]
        public void Tail_NeverUnderGround([Values(0, 1, 2, 3, 4)] int rest)
        {
            FelineMotion cm = Cat();
            cm.RestWish = rest;
            cm.Sleep = true;
            Run(cm, 4f, t =>
            {
                for (int i = 0; cm.Rig[SpeciesBones.TailN(i)] >= 0; i++) Assert.Greater(cm.ToWorld(cm.Rig.WorldPos[cm.Rig[SpeciesBones.TailN(i)]]).Y, -0.03f, "đuôi đốt " + i + " lúc " + t);
            });
        }

        [Test]
        public void SceneSolids_OnlyNearOnes_QuietWhileRiding()
        {
            try
            {
                MotionSolids.Set(new[] { Solid.Post(new Vector3(3000f, 0.8f, 0f), 0.3f, 0.8f), Solid.Post(new Vector3(3010f, 0.8f, 0f), 0.3f, 0.8f) });
                var near = new List<Solid>();
                MotionSolids.Near(new Vector3(3001f, 0f, 0f), 1.3f, near);
                Assert.AreEqual(1, near.Count);
                MotionSolids.Quiet = true;   // đang ngồi trên ván xích đu
                near.Clear();
                MotionSolids.Near(new Vector3(3001f, 0f, 0f), 1.3f, near);
                Assert.AreEqual(0, near.Count);
                MotionSolids.Set(null);
                Assert.IsFalse(MotionSolids.Quiet, "sang cảnh khác thì tránh vật lại như thường");
            }
            finally
            {
                MotionSolids.Clear();
            }
        }

        // ---------------------------------------------------------------- nằm, nhảy, cào

        private static Quaternion[] RestPose(int rest, out FelineMotion cm)
        {
            cm = Cat();
            cm.RestWish = rest;
            cm.Sleep = true;
            Run(cm, 3f);
            return (Quaternion[])cm.Rig.WorldRot.Clone();
        }

        [Test]
        public void RestStyles_FiveDifferentPoses_AllDownOnGround()
        {
            var poses = new List<Quaternion[]>();
            foreach (FelineMotion.RestStyle s in Enum.GetValues(typeof(FelineMotion.RestStyle)))
            {
                poses.Add(RestPose((int)s, out FelineMotion cm).Select(q => MotionMath.Rotate(cm.RootRot, Vector3.Zero) == Vector3.Zero ? Quaternion.Normalize(cm.RootRot * q) : q).ToArray());
                Assert.AreEqual((int)s, cm.Rest);
                Vector3 hip = cm.ToWorld(cm.Rig.WorldPos[cm.Rig[SpeciesBones.Body]]);
                Assert.Less(hip.Y, 0.95f * cm.Rig.Rest[cm.Rig[SpeciesBones.Body]].Y, s + ": thân hạ xuống");
            }
            for (int i = 0; i < poses.Count; i++)
                for (int j = i + 1; j < poses.Count; j++) Assert.Greater(PoseGap(poses[i], poses[j]), 18f, "kiểu nằm " + i + " và " + j + " phải khác nhau rõ");
        }

        [Test]
        public void Lean_ChoosesTheSideTheFaceTurnsTo_WhenCurledUp()
        {
            foreach (float side in new[] { 1f, -1f })
                for (int seed = 1; seed < 6; seed++)
                {
                    FelineMotion cm = Cat(seed);
                    cm.RestWish = (int)FelineMotion.RestStyle.Curl;
                    cm.Lean = side;
                    cm.Sleep = true;
                    Run(cm, 4f);
                    int head = cm.Rig[SpeciesBones.Head];
                    Vector3 face = MotionMath.Rotate(cm.RootRot * cm.Rig.WorldRot[head], Vector3.UnitZ);
                    Assert.Greater(face.X * side, 0.3f, $"seed {seed}: nằm ghế thì mặt quay ra trước, không úp vào lưng tựa");
                }
        }

        [Test]
        public void TurningInTheAir_IsDoneByTheTimeTheFeetLand()
        {
            FelineMotion cm = Cat();
            cm.Place(Vector3.Zero, 0f);
            Run(cm, 0.5f);
            cm.PlayLeap(0.6f);
            for (float t = 0f; t < 0.6f; t += 1f / 60f)
            {
                cm.Place(Vector3.Zero, 90f * SeatFit.Swivel(t / 0.6f));
                cm.Update(1f / 60f);
            }
            Assert.Less(Math.Abs(cm.Track.Lag), 12f, "nhảy lên ghế: đáp xuống là thân đã nằm dọc ghế, mông không quét qua lưng tựa");
        }

        [Test]
        public void HardBack_NeverPicksBellyUp_ByItself()
        {
            for (int seed = 0; seed < 25; seed++)
            {
                FelineMotion cm = Cat(seed);
                cm.HardBack = true;
                cm.Cute = 1f;
                cm.Sleep = true;
                Run(cm, 0.2f);
                Assert.AreNotEqual((int)FelineMotion.RestStyle.Belly, cm.Rest, "lưng có gai / vây thì không nằm ngửa");
            }
        }

        [Test]
        public void JumpKinds_LookDifferentInAir_AndLandBack()
        {
            var mid = new List<(CreatureMotion.JumpKind k, Quaternion[] q)>();
            foreach (CreatureMotion.JumpKind k in new[] { CreatureMotion.JumpKind.Pronk, CreatureMotion.JumpKind.Twist, CreatureMotion.JumpKind.Bounce, CreatureMotion.JumpKind.Up, CreatureMotion.JumpKind.Down })
            {
                FelineMotion cm = Cat();
                Run(cm, 0.3f);
                cm.PlayHop(k);
                Assert.AreEqual(k, cm.CurrentJump);
                float high = 0f;
                Quaternion[] at = null;
                Run(cm, 1.4f, t =>
                {
                    high = Math.Max(high, cm.RootPos.Y);
                    if (at == null && t >= 0.27f) at = (Quaternion[])cm.Rig.WorldRot.Clone();
                });
                mid.Add((k, at));
                Assert.Greater(high, 0.08f, k + ": rời đất thật");
                Assert.IsNull(cm.CurrentJump);
                Assert.AreEqual(0f, cm.RootPos.Y, 0.03f, k + ": về lại mặt đất");
            }
            for (int i = 0; i < mid.Count; i++)
                for (int j = i + 1; j < mid.Count; j++) Assert.Greater(PoseGap(mid[i].q, mid[j].q), 10f, mid[i].k + " / " + mid[j].k);
        }

        [Test]
        public void Claws_ThreeStrokesInARow_DifferentPaths_AlternatePaws()
        {
            FelineMotion cm = Cat();
            Run(cm, 0.3f);
            int[] paws = { cm.Rig[SpeciesBones.Foot(SpeciesBones.LegFL)], cm.Rig[SpeciesBones.Foot(SpeciesBones.LegFR)] };
            var paths = new List<Vector3[]>();
            for (int n = 0; n < 3; n++)
            {
                cm.PlayAttack(AttackMotion.ClawSwipe, 0.31f);
                var track = new List<(Vector3 l, Vector3 r)>();
                Run(cm, 1f, t => track.Add((cm.Rig.WorldPos[paws[0]], cm.Rig.WorldPos[paws[1]])));
                float ml = track.Max(p => Vector3.Distance(p.l, track[0].l)), mr = track.Max(p => Vector3.Distance(p.r, track[0].r));
                float reach = Math.Max(ml, mr);
                Assert.Greater(reach, 0.12f, "nhát " + n + " vung chân thật");
                paths.Add(track.Select(p => { Vector3 v = mr > ml ? p.r : p.l; return new Vector3(MathF.Abs(v.X), v.Y, v.Z); }).ToArray());
            }
            for (int i = 0; i < 3; i++)
                for (int j = i + 1; j < 3; j++) Assert.Greater(paths[i].Zip(paths[j], Vector3.Distance).Max(), 0.05f, "nhát " + i + " và " + j + " vẽ đường khác nhau");
        }

        // ---------------------------------------------------------------- khớp không bật

        [Test]
        public void PoseEase_SpreadsAJump_LeavesSmoothMotionAlone()
        {
            var spec = new SculptSpec { Name = "thử" };
            spec.AddBone("a", null, Vector3.Zero);
            spec.AddBone("b", "a", new Vector3(0f, 0.2f, 0f));
            var rig = new CreatureRig(spec);
            var ease = new PoseEase(rig.Names);
            int b = rig["b"];
            float deg = 0f;
            for (int i = 0; i < 40; i++)   // quay đều 4°/khung: không đụng
            {
                rig.Local[b] = MotionMath.Euler(deg = i * 4f, 0f, 0f);
                Assert.IsFalse(ease.Step(rig, Dt, true));
            }
            Assert.AreEqual(0, ease.Caught);
            Quaternion last = rig.Local[b], goal = MotionMath.Euler(deg + 70f, 0f, 0f);
            for (int i = 0; i < 40; i++)
            {
                rig.Local[b] = goal;
                ease.Step(rig, Dt, true);
                Assert.Less(Angle(last, rig.Local[b]), 25f, "bật 70° phải được rải ra nhiều khung");
                last = rig.Local[b];
            }
            Assert.Greater(ease.Caught, 0);
            Assert.Less(Angle(goal, last), 1f, "rồi vẫn tới đúng dáng");
        }

        [Test]
        public void LieDownAndGetUp_JointsFlow([Values(0, 1, 2, 3, 4)] int rest)
        {
            FelineMotion cm = Cat();
            cm.RestWish = rest;
            Run(cm, 0.3f);
            Quaternion[] was = (Quaternion[])cm.Rig.Local.Clone();
            float worst = 0f;
            string at = "";
            void Look(float t)
            {
                for (int i = 0; i < was.Length; i++)
                {
                    bool tail = cm.Rig.Names[i].StartsWith("tail_", StringComparison.Ordinal);   // đuôi tròn: xoắn quanh trục không thấy được, chỉ so hướng
                    float a = tail ? MathF.Acos(MotionMath.Clamp(Vector3.Dot(MotionMath.Rotate(was[i], -Vector3.UnitZ), MotionMath.Rotate(cm.Rig.Local[i], -Vector3.UnitZ)), -1f, 1f)) / Deg : Angle(was[i], cm.Rig.Local[i]);
                    if (tail) a *= 0.66f;   // đuôi mô phỏng thật: thân lăn đè lên thì nó trượt nhanh ra ngoài, cho phép tới 45°
                    if (a > worst)
                    {
                        worst = a;
                        at = cm.Rig.Names[i] + " lúc " + t.ToString("0.00");
                    }
                    was[i] = cm.Rig.Local[i];
                }
            }
            cm.Sleep = true;
            Run(cm, 3f, Look);
            cm.Sleep = false;
            Run(cm, 2f, Look);
            Assert.Less(worst, 30f, "nằm xuống / đứng dậy không khớp nào bật: " + at);
        }

        // ---------------------------------------------------------------- da chạm đất (24/12, Dat: "sửa nốt chỗ giật lúc tiếp đất và thân lún khi nằm")

        /// <summary>Chỗ da thấp nhất so với mặt đất (m), và nó thuộc xương nào.</summary>
        private static float LowestSkin(FelineMotion cm, List<Vector3> skin, List<int> owner, out string bone)
        {
            float low = float.MaxValue;
            int who = 0;
            for (int i = 0; i < skin.Count; i++)
            {
                int b = owner[i];
                float y = cm.ToWorld(cm.Rig.WorldPos[b] + MotionMath.Rotate(cm.Rig.WorldRot[b], skin[i] - cm.Rig.Rest[b])).Y;
                if (y >= low) continue;
                low = y;
                who = b;
            }
            bone = cm.Rig.Names[who];
            return low;
        }

        /// <summary>Dáng đuôi muốn tới nằm dưới mặt đất (nằm, cuộn tròn trên nền phẳng): đuôi trải theo mặt đất, không đốt nào dựng đứng rồi lật hướng trong 1 khung.</summary>
        [Test]
        public void Tail_GoalUnderGround_LaysFlat_NeverFlips()
        {
            FelineMotion cm = Cat();
            CreatureRig rig = cm.Rig;
            var tail = new List<int>();
            for (int i = 0; rig[SpeciesBones.TailN(i)] >= 0; i++) tail.Add(rig[SpeciesBones.TailN(i)]);
            int tip = rig[SpeciesBones.SocketTailTip], last = tail[tail.Count - 1];
            Vector3 root = rig.Rest[tail[0]];
            float size = 0f;
            for (int i = 1; i < tail.Count; i++) size += (rig.Rest[tail[i]] - rig.Rest[tail[i - 1]]).Length();
            var goal = new float[tail.Count];
            float worst = 0f, deep = 0f, bulge = 0f, spun = 0f;
            var held = new Quaternion[tail.Count];
            string at = "";
            var rng = new Random(7);
            float Pick(float lo, float hi) => lo + (hi - lo) * (float)rng.NextDouble();
            for (int run = 0; run < 300; run++)
            {
                var chain = new TailChain(rig, tail.ToArray(), tip) { Radius = Pick(0.05f, 0.14f) * size, BodyRadius = 0.35f * size };
                chain.BodyA = root + new Vector3(0f, -0.05f, 0.25f * size);   // hông, thân nằm ngay trước gốc đuôi
                chain.BodyB = chain.BodyA + new Vector3(0.2f, 0.2f, 1f) * size;
                float high = Pick(0.4f, 1f) * size, low = Pick(0.05f, 0.2f) * size, before = 0f, first = -Pick(0f, 90f), next = Pick(-30f, 30f), turn = Pick(0f, 40f), speed = Pick(0.6f, 2.5f);
                Vector3 was = Vector3.Zero;
                for (int k = 0; k < 120; k++)
                {
                    rig.Reset();
                    float t = k / 60f, ground = root.Y - MotionMath.Lerp(high, low, MotionMath.Smooth(0.2f, 1.2f, t));   // thân hạ dần xuống mặt đất
                    for (int i = 0; i < tail.Count; i++)   // đuôi chúc xuống, vừa chúc vừa cuộn sang bên
                        rig.Local[tail[i]] = MotionMath.Euler((i == 0 ? first : next) * Math.Min(1f, t), turn * MathF.Sin(speed * t), 0f);
                    rig.Fk();
                    for (int i = 0; i < tail.Count; i++) goal[i] = rig.WorldPos[tail[i]].Y;
                    chain.Step(1f / 60f, 1f, ground, Vector3.Zero, 0f, null, p => p, d => d);
                    Vector3 now = rig.WorldPos[last];
                    deep = Math.Max(deep, ground - now.Y);
                    for (int i = 1; i < tail.Count; i++) bulge = Math.Max(bulge, rig.WorldPos[tail[i]].Y - Math.Max(goal[i], ground + chain.Radius));
                    for (int i = 0; i + 1 < tail.Count; i++)   // vây đuôi không lật nửa vòng quanh trục đốt đuôi trong 1 khung
                    {
                        Quaternion rot = rig.WorldRot[tail[i]];
                        Vector3 rest = Vector3.Normalize(rig.Rest[tail[i + 1]] - rig.Rest[tail[i]]), a = Vector3.Transform(rest, held[i]), to = Vector3.Transform(rest, rot);
                        if (k > 0)
                        {
                            Quaternion d = rot * Quaternion.Conjugate(Quaternion.Normalize(MotionMath.FromTo(a, to) * held[i]));
                            float twist = 2f * MathF.Atan2(Math.Abs(Vector3.Dot(new Vector3(d.X, d.Y, d.Z), to)), Math.Abs(d.W)) / MotionMath.Deg;
                            spun = Math.Max(spun, twist);
                        }
                        held[i] = rot;
                    }
                    float step = (now - was).Length();
                    if (k > 5 && step - 3f * before > worst)
                    {
                        worst = step - 3f * before;
                        at = $"lần {run} khung {k}";
                    }
                    before = Math.Max(step, 0.002f);
                    was = now;
                }
            }
            Assert.Less(deep, 0.002f, "đuôi không chui xuống đất");
            Assert.Less(bulge, 0.035f, "đuôi nằm theo mặt đất, không đốt nào bị dựng lên");
            Assert.Less(worst, 0.012f, "đuôi không lật hướng trong 1 khung: " + at);
            Assert.Less(spun, 9f, "đốt đuôi vặn quanh trục tối đa 8 độ mỗi khung");
        }

        [Test]
        public void LyingDown_SkinTouchesGround_NeitherSinksNorFloats([Values(0, 1, 2, 3, 4)] int rest)
        {
            FelineMotion cm = Cat(5, true, out List<Vector3> skin, out List<int> owner);
            cm.RestWish = rest;
            Run(cm, 0.3f);
            float deep = 0f;
            string at = "";
            void Look(float t)
            {
                float y = LowestSkin(cm, skin, owner, out string bone);
                if (y >= deep) return;
                deep = y;
                at = bone + " lúc " + t.ToString("0.00");
            }
            cm.Sleep = true;
            Run(cm, 3.5f, Look);
            float still = LowestSkin(cm, skin, owner, out string touch);
            Assert.Greater(still, -0.016f, "nằm yên không lún: " + touch);
            Assert.Less(still, 0.006f, "nằm yên không lơ lửng: " + touch);
            float trunk = float.MaxValue;
            for (int i = 0; i < skin.Count; i++)
            {
                int b = owner[i];
                if (cm.Rig.Names[b] != SpeciesBones.Body && cm.Rig.Names[b] != SpeciesBones.Chest) continue;
                trunk = Math.Min(trunk, cm.ToWorld(cm.Rig.WorldPos[b] + MotionMath.Rotate(cm.Rig.WorldRot[b], skin[i] - cm.Rig.Rest[b])).Y);
            }
            Assert.Less(trunk, 0.02f,   // khuỷu ở đây là quả cầu cứng 3 cm nên còn chống chút ít
                 "bụng / ngực phải tựa đất, không chống khuỷu đội thân lên; đang chống bằng " + touch + " " + (still * 1000f).ToString("0"));
            Assert.Greater(trunk, -0.012f, "bụng / ngực không lún");
            cm.Sleep = false;
            Run(cm, 2f, Look);
            Assert.Greater(deep, -0.03f, "nằm xuống, lật người, bò dậy cũng không lún: " + at);
        }

        [Test]
        public void Jump_TouchDown_NoJerk([Values(CreatureMotion.JumpKind.Pronk, CreatureMotion.JumpKind.Twist, CreatureMotion.JumpKind.Bounce, CreatureMotion.JumpKind.Up, CreatureMotion.JumpKind.Down)] CreatureMotion.JumpKind kind)
        {
            FelineMotion cm = Cat(5, true, out _, out _);
            Run(cm, 0.4f);
            cm.PlayHop(kind);
            var path = new List<Vector3[]>();
            int touch = -1;
            bool flew = false;
            Run(cm, 1.4f, t =>
            {
                path.Add(cm.Rig.WorldPos.Select(cm.ToWorld).ToArray());
                flew |= cm.RootPos.Y > 0.1f;
                if (flew && touch < 0 && cm.RootPos.Y < 0.004f) touch = path.Count - 1;
            });
            Assert.Greater(touch, 0);
            foreach (string leg in new[] { SpeciesBones.LegFL, SpeciesBones.LegFR })
            {
                Vector3 land = path[touch][cm.Rig[SpeciesBones.Foot(leg)]], end = path[path.Count - 1][cm.Rig[SpeciesBones.Foot(leg)]];
                Assert.Less(Vector3.Distance(land, end), 0.03f, "bàn chân trước chạm đất ở đâu thì đứng yên ở đó");
            }
            float worst = 0f;
            string at = "";
            for (int b = 0; b < cm.Rig.Count; b++)
                for (int f = 3; f < path.Count; f++)
                {
                    float a = Vector3.Distance(path[f - 2][b], path[f - 3][b]), m = Vector3.Distance(path[f - 1][b], path[f - 2][b]), z = Vector3.Distance(path[f][b], path[f - 1][b]);
                    float pop = m - 3f * Math.Max(a, z);   // 1 khung nhảy hẳn ra khỏi đà của khung trước và khung sau
                    if (pop <= worst) continue;
                    worst = pop;
                    at = cm.Rig.Names[b] + " lúc " + ((f - 1) * Dt).ToString("0.00");
                }
            Assert.Less(worst, 0.015f, "chân / thân không bật: " + at);
            // ngực: chạm đất rồi hãm dần, không từ đang rơi mà đứng khựng trong 1 khung
            int bust = cm.Rig[SpeciesBones.Chest];
            float stop = 0f;
            for (int f = 20; f < path.Count; f++) stop = Math.Max(stop, MathF.Abs(path[f][bust].Y - 2f * path[f - 1][bust].Y + path[f - 2][bust].Y));
            Assert.Less(stop, 0.028f, "ngực không khựng lúc tiếp đất");
        }

        [Test]
        public void GroundSkin_FindsLowestSkin_OfBlendedMesh()
        {
            var spec = new SculptSpec { Name = "thử" };
            spec.AddBone(SpeciesBones.Body, null, new Vector3(0f, 0.3f, 0f));
            spec.AddBone("waist", SpeciesBones.Body, new Vector3(0f, 0.3f, 0.15f));
            spec.AddBone(SpeciesBones.Chest, "waist", new Vector3(0f, 0.3f, 0.3f));
            var rig = new CreatureRig(spec);
            var pos = new List<Vector3>();
            var b4 = new List<int>();
            var w4 = new List<float>();
            for (int z = 0; z <= 40; z++)
                for (int a = 0; a < 24; a++)
                {
                    float h = a * MathF.PI * 2f / 24f, k = MotionMath.Clamp01(z / 40f) * 2f;
                    pos.Add(new Vector3(0.12f * MathF.Cos(h), 0.3f + 0.1f * MathF.Sin(h), -0.05f + 0.4f * z / 40f));
                    int i = k < 1f ? 0 : 1;
                    b4.AddRange(new[] { i, i + 1, 0, 0 });
                    w4.AddRange(new[] { 1f - (k - i), k - i, 0f, 0f });
                }
            BodyFit fit = BodyFit.Measure(pos, b4.ToArray(), w4.ToArray(), rig.Names);
            Assert.IsNotNull(fit?.Skin);
            Assert.Less(fit.Skin.Count, 700, "chỉ giữ vài trăm đỉnh");
            var rnd = new Random(3);
            for (int n = 0; n < 40; n++)
            {
                for (int b = 0; b < rig.Count; b++) rig.Local[b] = MotionMath.Euler((float)rnd.NextDouble() * 60f - 30f, (float)rnd.NextDouble() * 50f - 25f, b == 0 ? (float)rnd.NextDouble() * 360f : (float)rnd.NextDouble() * 30f);
                rig.Fk();
                Matrix4x4[] m = rig.SkinMatrices(Matrix4x4.Identity);
                float real = float.MaxValue, said = float.MaxValue;
                for (int v = 0; v < pos.Count; v++)
                    real = Math.Min(real, w4[4 * v] * Vector3.Transform(pos[v], m[b4[4 * v]]).Y + w4[4 * v + 1] * Vector3.Transform(pos[v], m[b4[4 * v + 1]]).Y);
                foreach (string b in new[] { SpeciesBones.Body, "waist", SpeciesBones.Chest })
                {
                    float y = fit.Skin.Lowest(rig, b, Vector3.UnitY, 0f, out Vector3 at);
                    if (y < float.MaxValue) Assert.AreEqual(at.Y, y, 1e-4f, "chỗ thấp nhất đúng là đỉnh đó");
                    said = Math.Min(said, y);
                }
                Assert.AreEqual(real, said, 0.004f, "đúng với da bọc thật (dáng " + n + ")");
            }
        }

        [Test]
        public void LiftFlow_SuddenLift_StartsSoft_ArrivesFully()
        {
            var spec = new SculptSpec { Name = "thử" };
            spec.AddBone("a", null, Vector3.Zero);
            var rig = new CreatureRig(spec);
            var flow = new LiftFlow(rig, 34f);
            float was = 0f, most = 0f;
            for (int i = 0; i < 40; i++)
            {
                rig.Reset();
                flow.Begin();
                rig.Local[0] = MotionMath.Euler(40f, 0f, 0f);
                flow.End(Dt);
                float now = Angle(Quaternion.Identity, rig.Local[0]);
                if (i == 0) Assert.Less(now, 9f, "khung đầu chỉ nhích nhẹ");
                most = Math.Max(most, now - was);
                was = now;
            }
            Assert.Less(most, 14f, "40° rải ra nhiều khung");
            Assert.AreEqual(40f, was, 0.5f);
            Assert.IsFalse(flow.Idle);
            for (int i = 0; i < 60; i++)
            {
                rig.Reset();
                flow.Begin();
                flow.End(Dt);
            }
            Assert.IsTrue(flow.Idle, "hết phải nâng thì về đúng dáng gốc");
            Assert.AreEqual(0f, Angle(Quaternion.Identity, rig.Local[0]), 0.2f);
        }

        // ---------------------------------------------------------------- da

        [Test]
        public void SkinSmooth_WebBetweenFrontLegs_FollowsChest()
        {
            string[] names = { SpeciesBones.Body, "waist", SpeciesBones.Chest, "leg_fl", "leg_fr" };
            const int nx = 33, nz = 9;
            var pos = new List<Vector3>();
            var bones = new int[4 * nx * nz];
            var w = new float[4 * nx * nz];
            for (int z = 0; z < nz; z++)
                for (int x = 0; x < nx; x++)
                {
                    int v = pos.Count;
                    float px = (x - (nx - 1) / 2) * 0.01f;
                    pos.Add(new Vector3(px, 0.2f + 0.3f * MathF.Abs(px), z * 0.01f));
                    float l = MotionMath.Clamp01(0.5f - px / 0.04f);   // giữa ức: 2 chân kéo mỗi bên 1 nửa
                    bones[4 * v] = 3;
                    bones[4 * v + 1] = 4;
                    bones[4 * v + 2] = 2;
                    w[4 * v] = 0.9f * l;
                    w[4 * v + 1] = 0.9f * (1f - l);
                    w[4 * v + 2] = 0.1f;
                }
            var tris = new List<int>();
            for (int z = 0; z + 1 < nz; z++)
                for (int x = 0; x + 1 < nx; x++)
                {
                    int a = z * nx + x;
                    tris.AddRange(new[] { a, a + 1, a + nx, a + 1, a + nx + 1, a + nx });
                }
            Assert.Greater(SkinSmooth.Relax(pos, tris, bones, w, names), 0);
            float Of(int v, int b)
            {
                float s = 0f;
                for (int k = 0; k < 4; k++)
                    if (bones[4 * v + k] == b) s += w[4 * v + k];
                return s;
            }
            for (int v = 0; v < pos.Count; v++)
            {
                float sum = w[4 * v] + w[4 * v + 1] + w[4 * v + 2] + w[4 * v + 3];
                Assert.AreEqual(1f, sum, 1e-3f);
                if (MathF.Abs(pos[v].X) < 0.006f) Assert.Less(Of(v, 3) + Of(v, 4), 0.25f, "giữa ức theo ngực");
                if (v + 1 < pos.Count && v % nx != nx - 1) Assert.Less(MathF.Abs(Of(v, 3) - Of(v + 1, 3)), 0.3f, "không có đường gãy giữa 2 đỉnh kề");
            }
            int mid = nz / 2 * nx;
            Assert.Greater(Of(mid, 3), 0.7f, "ngoài xa vẫn theo chân trái");
            Assert.Greater(Of(mid + nx - 1, 4), 0.7f, "ngoài xa vẫn theo chân phải");
        }

        [Test]
        public void TailFin_MovesAsOnePiece()
        {
            // ống đuôi 6 đốt dọc −Z + 1 vây dựng đứng trên đốt 4, mỗi góc vây bị gán 1 đốt khác nhau
            int[] tail = { 1, 2, 3, 4, 5, 6 };
            var chain = new List<Vector3>();
            for (int i = 0; i <= 6; i++) chain.Add(new Vector3(0f, 0.3f, -0.08f * i));
            var pos = new List<Vector3>();
            var bones = new List<int>();
            var w = new List<float>();
            var tris = new List<int>();
            void Add(Vector3 p, int b)
            {
                pos.Add(p);
                bones.AddRange(new[] { b, 0, 0, 0 });
                w.AddRange(new[] { 1f, 0f, 0f, 0f });
            }
            const int rings = 49, around = 10;
            for (int r = 0; r < rings; r++)
                for (int a = 0; a < around; a++)
                {
                    float h = a * MathF.PI * 2f / around, z = -0.01f * r;
                    Add(new Vector3(MathF.Cos(h) * 0.03f, 0.3f + MathF.Sin(h) * 0.03f, z), tail[Math.Min(5, r / 8)]);
                }
            for (int r = 0; r + 1 < rings; r++)
                for (int a = 0; a < around; a++)
                {
                    int p = r * around + a, q = r * around + (a + 1) % around;
                    tris.AddRange(new[] { p, q, p + around, q, q + around, p + around });
                }
            int fin = pos.Count, foot = 33 * around + 2;   // 2 = gần đỉnh ống
            for (int i = 0; i < 6; i++) Add(new Vector3(0f, 0.38f + 0.02f * i, -0.33f - 0.015f * i), tail[i % 6]);
            tris.AddRange(new[] { foot, foot + around, fin });
            for (int i = 0; i + 2 < 6; i++) tris.AddRange(new[] { fin + i, fin + i + 1, fin + i + 2 });
            int[] ba = bones.ToArray();
            float[] wa = w.ToArray();
            Assert.Greater(TailSkin.Fins(pos, tris, ba, wa, tail, chain), 0);
            string Skin(int v) => string.Join("|", Enumerable.Range(0, 4).Where(k => wa[4 * v + k] > 0.02f).OrderBy(k => ba[4 * v + k]).Select(k => ba[4 * v + k] + ":" + wa[4 * v + k].ToString("0.0")));
            for (int i = 1; i < 6; i++) Assert.AreEqual(Skin(fin), Skin(fin + i), "cả vây đi theo cùng 1 chỗ trên đuôi");
        }

        // ---------------------------------------------------------------- rung thịt, lông

        [Test]
        public void Flesh_JigglesAfterStop_ThenRests_FatMoreThanFit()
        {
            float Peak(float flab, out float rest)
            {
                var spec = new SculptSpec { Name = "thử" };
                spec.AddBone(SpeciesBones.Body, null, new Vector3(0f, 0.3f, 0f));
                spec.AddBone("waist", SpeciesBones.Body, new Vector3(0f, 0.3f, 0.1f));
                spec.AddBone(SoftFlesh.Belly, "waist", new Vector3(0f, 0.2f, 0.1f));
                var rig = new CreatureRig(spec);
                rig.Fk();
                var flesh = new FleshSprings(rig, 1f);
                Assert.IsTrue(flesh.Any);
                Vector3 at = Vector3.Zero;
                float peak = 0f;
                for (int i = 0; i < 240; i++)
                {
                    float v = i < 30 ? 0f : i < 60 ? 1.5f : 0f;   // đứng, lao tới, phanh gấp
                    at.Z += v * Dt;
                    Vector3 now = at;
                    flesh.Step(Dt, flab, 1f, p => p + now, d => d);
                    if (i == 25) Assert.Less(flesh.Largest, 1e-4f, "đứng yên thì không rung");
                    if (i > 60) peak = Math.Max(peak, flesh.Largest);
                    Assert.Less(flesh.Largest, 0.08f);
                }
                rest = flesh.Largest;
                return peak;
            }
            float fat = Peak(1f, out float r1), fit = Peak(0f, out float r2);
            Assert.Greater(fat, 0.008f, "mập: bụng đung đưa thấy được");
            Assert.Greater(fat, 1.3f * fit, "săn chắc rung ít hơn");
            Assert.Less(r1, 0.003f);
            Assert.Less(r2, 0.003f);
        }

        /// <summary>Phần rung nhanh (trên ~3,5 lần / giây) của 1 điểm: trừ đi đường trung bình trượt 0,28 giây. Trả về mm.</summary>
        private static float FastShake(List<Vector3> p)
        {
            const int half = 8;
            double sum = 0;
            int n = 0;
            for (int i = half; i < p.Count - half; i++)
            {
                Vector3 mean = Vector3.Zero;
                for (int k = -half; k <= half; k++) mean += p[i + k];
                sum += (p[i] - mean / (2 * half + 1)).LengthSquared();
                n++;
            }
            return 1000f * (float)Math.Sqrt(sum / Math.Max(1, n));
        }

        [Test]
        public void SteadyWalk_HeadGlides_FurDoesNotTremble([Values(0.8f, 1.25f, 1.8f)] float speed)
        {
            // 25/12 (Dat: "phần lông của bé cũng đang rung rung khá nhiều khi đi dạo"): đi đều thì đầu lướt, lông không giật theo từng bước
            FelineMotion cm = Cat();
            var sway = new FurSway();
            var head = new List<Vector3>();
            float lean = 0f, z = 0f;
            Vector3 was = Vector3.Zero;
            int n = (int)(6f / Dt);
            for (int i = 0; i < n; i++)
            {
                z += speed * Dt;
                cm.Speed = speed;
                cm.Place(new Vector3(0f, 0f, z), 0f);
                cm.Update(Dt);
                Vector3 at = cm.ToWorld(cm.Rig.WorldPos[cm.Rig[SpeciesBones.Head]]);
                sway.Step(cm.ToWorld(cm.Rig.WorldPos[cm.Rig[SpeciesBones.Body]]), Dt);
                if (i * Dt > 2f)
                {
                    head.Add(at - new Vector3(0f, 0f, z));
                    lean = Math.Max(lean, (sway.Lean - was).Length() / Dt);
                }
                was = sway.Lean;
            }
            float shake = FastShake(head);
            TestContext.Out.WriteLine($"{speed} m/s: đầu rung {shake:F2} mm, lông đổi hướng nhanh nhất {lean:F2} /giây");
            Assert.Less(shake, 4f, "đầu rung nhanh khi đi đều");
            Assert.Less(lean, 0.05f, "lông giật theo bước chân");
        }

        [Test]
        public void FurSway_LagsBehindMotion_ThenSettles()
        {
            var s = new FurSway();
            Vector3 at = Vector3.Zero;
            s.Step(at, Dt);
            for (int i = 0; i < 60; i++) s.Step(at += new Vector3(0f, 0f, 2f * Dt), Dt);
            Assert.Less(s.Lean.Z, -0.4f, "lao tới thì lông bạt ra sau");
            float front = 0f;
            for (int i = 0; i < 180; i++)
            {
                s.Step(at, Dt);
                front = Math.Max(front, s.Lean.Z);
                Assert.LessOrEqual(s.Lean.Length(), FurSway.Most + 1e-3f);
            }
            Assert.Greater(front, 0.03f, "phanh gấp thì đổ tới trước");
            Assert.Less(s.Lean.Length(), 0.02f, "rồi đứng yên");
            s.Step(at + new Vector3(30f, 0f, 0f), Dt);
            Assert.Less(s.Lean.Length(), 0.02f, "dịch chuyển tức thời không giật lông");
        }

        [Test]
        public void FurStrands_TileSeamlessly_SameEveryTime()
        {
            const int size = 64;
            byte[] a = FurCoat.Strands(size, 12), b = FurCoat.Strands(size, 12);
            CollectionAssert.AreEqual(a, b);
            float edge = 0f, inside = 0f;
            for (int y = 0; y < size; y++)
            {
                edge += Math.Abs(a[4 * (y * size)] - a[4 * (y * size + size - 1)]);
                inside += Math.Abs(a[4 * (y * size + size / 2)] - a[4 * (y * size + size / 2 - 1)]);
            }
            Assert.Less(edge, 2.2f * inside + 200f, "mép trái nối liền mép phải");
        }

        [Test]
        public void Fluff_FollowsBreedAndStyle()
        {
            float Of(int variant, float cute = 0f, float cool = 0f) =>
                FurCoat.FluffOf(new PetDna { Species = (int)Species.Cat, Variant = variant }, EvolutionStage.Teen, new PetStyle(cute, cool));
            Assert.Less(Of(2), Of(0), "Xiêm lông sát");
            Assert.Greater(Of(4), Of(0), "Tuyết lông dài");
            Assert.Greater(Of(0, 1f), Of(0, 0f, 1f), "dễ thương bông hơn ngầu");
            for (int v = 0; v < 6; v++)
            {
                Assert.GreaterOrEqual(Of(v), 0.5f);
                Assert.LessOrEqual(Of(v, 1f), 1.45f);
            }
        }

        [Test]
        public void Wind_BendsTail_Downwind()
        {
            float Tip(float wind)
            {
                FelineMotion cm = Cat();
                cm.Wind = new Vector3(wind, 0f, 0f);
                float sum = 0f;
                int n = 0;
                Run(cm, 3f, t =>
                {
                    if (t < 1f) return;
                    int last = 0;
                    while (cm.Rig[SpeciesBones.TailN(last + 1)] >= 0) last++;
                    sum += cm.ToWorld(cm.Rig.WorldPos[cm.Rig[SpeciesBones.TailN(last)]]).X;
                    n++;
                });
                return sum / n;
            }
            Assert.Greater(Tip(6f), Tip(-6f) + 0.01f, "gió thổi sang phải thì đuôi ngả sang phải");
        }
    
        // ---------------------------------------------------------------- số hỏng (máy thật 25/12: mọi xương nhận NaN trong 1 khung)

        [Test]
        public void BadInput_NeverReachesTheBones([Values(0, 1, 2, 3)] int what)
        {
            FelineMotion cm = Cat();
            for (int i = 0; i < 600; i++)
            {
                bool bad = i % 7 == 3;
                cm.Speed = bad && what == 0 ? float.NaN : i % 200 < 100 ? 2f : 0f;
                cm.LookAt = bad && what == 1 ? new Vector3(float.NaN, float.PositiveInfinity, 0f) : new Vector3(1f, 0.5f, 2f);
                cm.Wind = bad && what == 2 ? new Vector3(float.NegativeInfinity, 0f, float.NaN) : new Vector3(1f, 0f, 0.5f);
                cm.Sleep = i > 400;
                cm.Place(bad && what == 3 ? new Vector3(float.NaN) : new Vector3(0f, 0f, i * 0.01f), bad && what == 3 ? float.NaN : i * 0.5f);
                if (i % 150 == 20) cm.PlayAttack(AttackMotion.ClawSwipe, 0.3f);
                cm.Update(i % 11 == 0 ? 0f : i % 13 == 0 ? float.NaN : Dt);
                Assert.IsFalse(cm.Broken, "khung " + i);
                for (int b = 0; b < cm.Rig.Count; b++)
                    Assert.IsTrue(MotionMath.Finite(cm.Rig.Local[b]) && MotionMath.Finite(cm.Rig.Offset[b]) && MotionMath.Finite(cm.Rig.WorldPos[b]), cm.Rig.Names[b] + " khung " + i);
            }
        }

        [Test]
        public void ParentShrunkToNothing_BoneOffsetsStayFinite()
        {
            Assert.AreEqual(0.5f, ModelPose.Shrink(2f), 1e-6f);
            Assert.AreEqual(100f, ModelPose.Shrink(0.01f), 1e-3f, "xương Blender mang cỡ 0,01");
            foreach (float bad in new[] { 0f, float.NaN, float.PositiveInfinity, 1e-9f }) Assert.AreEqual(1f, ModelPose.Shrink(bad), "cỡ " + bad);
        }

        [Test]
        public void HeldForMinutes_EasingDoesNotDivideByZero()
        {
            FelineMotion cm = Cat();
            cm.Sleep = true;
            for (int i = 0; i < 60 * 40; i++)
            {
                cm.Place(Vector3.Zero, i / 300 % 2 == 0 ? 0f : 140f);
                cm.Update(Dt);
                Assert.IsFalse(cm.Broken, "khung " + i);
            }
        }
}
}
