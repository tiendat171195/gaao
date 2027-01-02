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
    /// 2/1 (Dat: "model mèo đang lỗi phần râu", "phần cử động xương ... xương cử động sai thì sửa"): khớp đầu / hàm / tai đặt lại theo mặt thật, râu mọc từ da,
    /// tay giơ cào không xoắn bẹp cổ tay. Lưới thử: 1 quả cầu đầu có 2 tai, 2 sừng, mõm nhô + 1 quả cầu thân.
    /// </summary>
    public class HeadRigTests
    {
        private static readonly Vector3 Skull = new Vector3(0f, 0.6f, 0.3f), Eye0 = new Vector3(-0.08f, 0.62f, 0.44f), Eye1 = new Vector3(0.08f, 0.62f, 0.44f);
        private const float R = 0.17f, S = 0.16f;

        private static readonly string[] Names =
        {
            SpeciesBones.Body, SpeciesBones.Chest, SpeciesBones.Neck, SpeciesBones.Head, HeadRig.Jaw, SpeciesBones.EarL, SpeciesBones.EarL + "_tip", SpeciesBones.EarR, SpeciesBones.EarR + "_tip",
        };

        private sealed class Cat
        {
            public readonly List<Vector3> Pos = new List<Vector3>();
            public readonly List<int> Tris = new List<int>();
            public int[] Bones;
            public float[] Weights;
            public int HeadEnd;
            public readonly Dictionary<string, Vector3> Joint = new Dictionary<string, Vector3>();

            public int Nearest(Vector3 p, int from = 0)
            {
                int best = from;
                for (int i = from; i < Pos.Count; i++)
                    if (Vector3.DistanceSquared(Pos[i], p) < Vector3.DistanceSquared(Pos[best], p)) best = i;
                return best;
            }

            public float On(int v, params string[] bones)
            {
                float w = 0f;
                for (int k = 0; k < 4; k++)
                    if (Weights[4 * v + k] > 0f && bones.Contains(Names[Bones[4 * v + k]])) w += Weights[4 * v + k];
                return w;
            }

            public Dictionary<string, Vector3> Refit() => HeadRig.Refit(Pos, Tris, Bones, Weights, Names, b => Joint.TryGetValue(b, out Vector3 p) ? p : (Vector3?)null, Eye0, Eye1, Vector3.UnitZ);
        }

        private static readonly Vector3 EarDir = Vector3.Normalize(new Vector3(0.75f, 0.66f, 0f)), HornDir = Vector3.Normalize(new Vector3(0.28f, 0.95f, 0.05f));

        private static void Ball(Cat c, Vector3 at, float r, Func<Vector3, float> bump)
        {
            const int rows = 90, cols = 140;
            int first = c.Pos.Count;
            for (int i = 0; i <= rows; i++)
                for (int j = 0; j <= cols; j++)
                {
                    float a = MathF.PI * i / rows, b = 2f * MathF.PI * (j % cols) / cols;
                    var d = new Vector3(MathF.Sin(a) * MathF.Sin(b), MathF.Cos(a), MathF.Sin(a) * MathF.Cos(b));
                    c.Pos.Add(at + d * (r * (1f + bump(d))));
                }
            for (int i = 0; i < rows; i++)
                for (int j = 0; j < cols; j++)
                {
                    int q = first + i * (cols + 1) + j;
                    if (i > 0) c.Tris.AddRange(new[] { q, q + cols + 1, q + 1 });
                    if (i < rows - 1) c.Tris.AddRange(new[] { q + 1, q + cols + 1, q + cols + 2 });
                }
        }

        private static float Spike(Vector3 d, Vector3 way, float high, float wide)
        {
            float a = MathF.Acos(Math.Min(1f, Vector3.Dot(d, way)));
            return high * MathF.Exp(-a * a / (wide * wide));
        }

        private static Vector3 Mirror(Vector3 v) => new Vector3(-v.X, v.Y, v.Z);

        /// <summary>`low` = gắn hỏng như các bé Ultimate: khớp đầu trong ngực, nửa thân theo đầu. Sừng luôn bị gắn nhầm vào xương tai.</summary>
        private static Cat Make(bool low, bool horns)
        {
            var c = new Cat();
            Ball(c, Skull, R, d => Spike(d, EarDir, 0.7f, 0.2f) + Spike(d, Mirror(EarDir), 0.7f, 0.2f) + Spike(d, Vector3.Normalize(new Vector3(0f, -0.25f, 1f)), 0.16f, 0.35f) +
                                   (horns ? Spike(d, HornDir, 0.9f, 0.12f) + Spike(d, Mirror(HornDir), 0.9f, 0.12f) : 0f));
            c.HeadEnd = c.Pos.Count;
            Ball(c, new Vector3(0f, 0.3f, 0.05f), 0.16f, d => 0f);
            c.Joint[SpeciesBones.Body] = new Vector3(0f, 0.3f, -0.1f);
            c.Joint[SpeciesBones.Chest] = low ? new Vector3(0f, 0.42f, 0.1f) : new Vector3(0f, 0.36f, 0.16f);
            c.Joint[SpeciesBones.Neck] = low ? new Vector3(0f, 0.4f, 0.12f) : new Vector3(0f, 0.45f, 0.22f);
            c.Joint[SpeciesBones.Head] = low ? new Vector3(0f, 0.34f, 0.15f) : new Vector3(0f, 0.55f, 0.27f);
            c.Joint[HeadRig.Jaw] = new Vector3(0f, 0.5f, 0.38f);
            Vector3 tip = horns ? Skull + HornDir * (R * 1.9f) : Skull + EarDir * (R * 1.7f), root = Skull + (horns ? HornDir : EarDir) * R;
            c.Joint[SpeciesBones.EarL] = Mirror(root);
            c.Joint[SpeciesBones.EarL + "_tip"] = Mirror(tip);
            c.Joint[SpeciesBones.EarR] = root;
            c.Joint[SpeciesBones.EarR + "_tip"] = tip;
            c.Bones = new int[4 * c.Pos.Count];
            c.Weights = new float[4 * c.Pos.Count];
            for (int v = 0; v < c.Pos.Count; v++)
            {
                string b;
                if (v >= c.HeadEnd) b = low && c.Pos[v].Y > 0.3f ? SpeciesBones.Head : SpeciesBones.Chest;
                else
                {
                    Vector3 d = Vector3.Normalize(c.Pos[v] - Skull), way = horns ? HornDir : EarDir;
                    float near = MathF.Acos(Math.Min(1f, Math.Max(Vector3.Dot(d, way), Vector3.Dot(d, Mirror(way)))));
                    b = near < 0.22f ? d.X < 0f ? SpeciesBones.EarL : SpeciesBones.EarR : d.Z > 0.55f ? HeadRig.Jaw : SpeciesBones.Head;   // hàm ăn cả mõm trên, mũi
                }
                c.Bones[4 * v] = Array.IndexOf(Names, b);
                c.Weights[4 * v] = 1f;
            }
            return c;
        }

        [Test]
        public void EveryVertex_KeepsFullWeight([Values(false, true)] bool low, [Values(false, true)] bool horns)
        {
            Cat c = Make(low, horns);
            Dictionary<string, Vector3> moved = c.Refit();
            foreach (KeyValuePair<string, Vector3> kv in moved) Assert.IsFalse(float.IsNaN(kv.Value.X + kv.Value.Y + kv.Value.Z), kv.Key);
            for (int v = 0; v < c.Pos.Count; v++)
            {
                float sum = 0f;
                for (int k = 0; k < 4; k++)
                {
                    Assert.IsFalse(float.IsNaN(c.Weights[4 * v + k]));
                    Assert.GreaterOrEqual(c.Weights[4 * v + k], 0f);
                    sum += c.Weights[4 * v + k];
                }
                Assert.AreEqual(1f, sum, 0.02f, "đỉnh " + v);
            }
        }

        [Test]
        public void HeadJointInTheChest_MovesIntoTheSkull_AndTheBodyLetsGo()
        {
            Cat c = Make(true, false);
            Dictionary<string, Vector3> m = c.Refit();
            Vector3 head = m[SpeciesBones.Head], neck = m[SpeciesBones.Neck], chest = m[SpeciesBones.Chest];
            Assert.Less(Vector3.Distance(head, Skull), R, "khớp đầu nằm trong sọ");
            Assert.Greater(head.Y, neck.Y + 0.05f);
            Assert.Greater(neck.Y, chest.Y + 0.05f, "ngực – cổ – đầu xếp đúng thứ tự");
            int back = c.Nearest(new Vector3(0f, 0.34f, -0.1f), c.HeadEnd), crown = c.Nearest(Skull + new Vector3(0f, R, 0f));
            Assert.Less(c.On(back, SpeciesBones.Head, HeadRig.Jaw), 0.01f, "lưng không quay theo đầu nữa");
            Assert.Greater(c.On(crown, SpeciesBones.Head), 0.95f);
        }

        [Test]
        public void GoodHead_StaysWhereItWas()
        {
            Cat c = Make(false, false);
            Dictionary<string, Vector3> m = c.Refit();
            Assert.IsFalse(m.ContainsKey(SpeciesBones.Head), "khớp đã đúng thì không dời");
            Assert.IsFalse(m.ContainsKey(SpeciesBones.EarL));
            Assert.Greater(c.On(c.Nearest(Skull + EarDir * (R * 1.7f)), SpeciesBones.EarR), 0.95f, "tai đúng thì giữ");
            int belly = c.Nearest(new Vector3(0f, 0.14f, 0.05f), c.HeadEnd);
            Assert.AreEqual(1f, c.On(belly, SpeciesBones.Chest), 1e-4f, "thân không đụng tới");
        }

        [Test]
        public void Horns_FollowTheHead_RealEarsGetTheEarBones()
        {
            Cat c = Make(false, true);
            Dictionary<string, Vector3> m = c.Refit();
            int horn = c.Nearest(Skull + HornDir * (R * 1.9f)), ear = c.Nearest(Skull + EarDir * (R * 1.7f));
            Assert.Less(c.On(horn, SpeciesBones.EarL, SpeciesBones.EarR), 0.05f, "cụp tai thì sừng đứng yên");
            Assert.Greater(c.On(ear, SpeciesBones.EarR), 0.9f, "tai thật theo xương tai");
            Assert.Less(Vector3.Distance(m[SpeciesBones.EarR + "_tip"], c.Pos[ear]), 0.02f);
            Assert.Less(m[SpeciesBones.EarL].X, 0f, "trái phải không lẫn");
        }

        [Test]
        public void Jaw_TakesOnlyTheSkinUnderTheMouth()
        {
            Cat c = Make(false, false);
            c.Refit();
            int nose = -1;
            for (int v = 0; v < c.HeadEnd; v++)
                if (MathF.Abs(c.Pos[v].X) < 0.02f && (nose < 0 || c.Pos[v].Z > c.Pos[nose].Z)) nose = v;
            Assert.AreEqual(0f, c.On(nose, HeadRig.Jaw), 1e-4f, "mũi đứng yên lúc há miệng");
            float most = 0f;
            for (int v = 0; v < c.Pos.Count; v++)
            {
                float j = c.On(v, HeadRig.Jaw);
                most = Math.Max(most, j);
                if (j > 0.01f) Assert.Less(c.Pos[v].Y, c.Pos[nose].Y - 0.2f * S, "hàm chỉ ăn dưới đường miệng");
            }
            Assert.Greater(most, 0.5f, "vẫn há được");
        }

        [Test]
        public void MissingBonesOrEyes_LeavesTheModelAlone()
        {
            Cat c = Make(true, true);
            int[] b = (int[])c.Bones.Clone();
            c.Joint.Remove(SpeciesBones.Head);
            Assert.AreEqual(0, c.Refit().Count);
            CollectionAssert.AreEqual(b, c.Bones);
            Assert.AreEqual(0, HeadRig.Refit(c.Pos, c.Tris, c.Bones, c.Weights, Names, _ => Vector3.Zero, Eye0, Eye0, Vector3.UnitZ).Count, "2 mắt trùng chỗ");
            CollectionAssert.AreEqual(b, c.Bones);
        }

        // ---------------------------------------------------------------- râu

        private static MorphAnchors Face(Cat c)
        {
            var a = new MorphAnchors
            {
                Eyes = new[]
                {
                    new MorphAnchors.Eye { Center = Eye0, Normal = Vector3.Normalize(new Vector3(-0.3f, 0f, 1f)), Up = Vector3.UnitY, A = 0.03f, B = 0.02f },
                    new MorphAnchors.Eye { Center = Eye1, Normal = Vector3.Normalize(new Vector3(0.3f, 0f, 1f)), Up = Vector3.UnitY, A = 0.03f, B = 0.02f },
                },
            };
            a.FindNose(c.Pos);
            return a;
        }

        /// <summary>Điểm nằm sâu trong đầu bao nhiêu (m, âm = ngoài): dò bằng đỉnh gần nhất.</summary>
        private static float Deep(Cat c, Vector3 p) => Vector3.Distance(c.Pos[c.Nearest(p)], Skull) - Vector3.Distance(p, Skull);

        [Test]
        public void Whiskers_GrowFromTheSkin_NeverThroughTheFace([Values(EvolutionStage.Baby, EvolutionStage.Teen, EvolutionStage.Ultimate)] EvolutionStage stage)
        {
            Cat c = Make(false, false);
            MorphAnchors a = Face(c);
            WhiskerLook look = WhiskerLook.For(stage, AdultForm.None, default);
            Whiskers w = Whiskers.Grow(c.Pos, c.Tris, a, a.Nose, look);
            Assert.NotNull(w);
            Assert.GreaterOrEqual(w.Strands.Count, 16, "mỗi bên mõm ít nhất 8 sợi");
            Assert.AreEqual(w.Strands.Count(s => s[0].X < a.Nose.X), w.Strands.Count(s => s[0].X > a.Nose.X), 2, "2 bên đều nhau");
            foreach (Vector3[] s in w.Strands)
            {
                Assert.AreEqual(0f, Deep(c, s[0]), 0.012f, "gốc râu dính da");
                for (int k = 2; k < s.Length; k++) Assert.Less(Deep(c, s[k]), 0.004f, "sợi râu không đâm xuyên má");
                Assert.Greater(Vector3.Distance(s[0], s[s.Length - 1]), 0.3f * w.Reach * 0.4f);
            }
            foreach (Vector3 p in w.Pos) Assert.IsFalse(float.IsNaN(p.X + p.Y + p.Z));
            Assert.AreEqual(0, w.Tris.Length % 3);
            Assert.Less(w.Tris.Max(), w.Pos.Length);
            Assert.Less(w.Width.Max(), 0.0035f, "râu mảnh, không phải que dày như model gen");
        }

        [Test]
        public void Whiskers_LongerAsTheCatGrows_NoBrowHairUnderAHelmet()
        {
            float Len(EvolutionStage s) => WhiskerLook.For(s, AdultForm.None, default).Length;
            Assert.Less(Len(EvolutionStage.Baby), Len(EvolutionStage.Child));
            Assert.Less(Len(EvolutionStage.Child), Len(EvolutionStage.Teen));
            Assert.Less(Len(EvolutionStage.Teen), Len(EvolutionStage.Ultimate));
            Assert.IsFalse(WhiskerLook.For(EvolutionStage.Adult, AdultForm.Steel, default).Brow);
            Assert.IsTrue(WhiskerLook.For(EvolutionStage.Adult, AdultForm.Fire, default).Brow);
        }

        /// <summary>Cắt râu gen cũ làm khung đo ngắn lại 4%: mảng tam thể của bé đang nuôi vẫn phải nằm đúng chỗ cũ. Số đo từ Cat_Adult_Water.fbx trước / sau khi cắt.</summary>
        [Test]
        public void CuttingOldWhiskers_KeepsTheCalicoPatchesInPlace()
        {
            Vector3[] Box(float front) => new[] { new Vector3(-0.201f, -0.0045f, -0.5105f), new Vector3(0.201f, 0.9025f, front), new Vector3(0f, 0.3f, 0f) };
            CoatProps.RestFrame was = CoatProps.RestFrame.Measure(Box(0.5085f)), now = CoatProps.RestFrame.Measure(Box(0.4625f), "Cat_Adult_Water");
            var cheek = new Vector3(0.1f, 0.62f, 0.3f);
            Assert.Less(Vector4.Distance(was.Of(cheek), now.Of(cheek)), 0.003f);
            Assert.Greater(Vector4.Distance(was.Of(cheek), CoatProps.RestFrame.Measure(Box(0.4625f)).Of(cheek)), 0.02f, "không giữ khung thì hoa văn trượt");
        }

        private static WhiskerSway Sway() => new WhiskerSway(new Vector3(-0.2f, 0.55f, 0.45f), new Vector3(0.2f, 0.55f, 0.45f), Vector3.UnitY, Vector3.UnitZ, 0.16f);

        [Test]
        public void Whiskers_StillWhileWalkingSteadily_SwayWhenTheHeadStops_ThenSettle()
        {
            WhiskerSway w = Sway();
            const float dt = 1f / 60f;
            Vector3 at = Vector3.Zero;
            float walk = 0f, stop = 0f, rest = 0f;
            for (int i = 0; i < 150; i++)
            {
                at.Z += 1.2f * dt;
                w.Step(Quaternion.Identity, at, 1f, dt);
                if (i > 90) walk = Math.Max(walk, w.Left.Length());
            }
            for (int i = 0; i < 90; i++)
            {
                w.Step(Quaternion.Identity, at, 1f, dt);
                if (i < 20) stop = Math.Max(stop, w.Left.Length());
                if (i > 70) rest = Math.Max(rest, w.Left.Length());
            }
            Assert.Less(walk, 0.002f, "đi đều thì râu nằm yên, không rung");
            Assert.Greater(stop, 0.008f, "dừng lại thì râu đưa theo đà");
            Assert.Less(rest, 0.002f);
        }

        [Test]
        public void Whiskers_NeverFlyOff_WhenTheCatTeleportsOrTheFrameIsBad()
        {
            WhiskerSway w = Sway();
            var rnd = new Random(4);
            for (int i = 0; i < 600; i++)
            {
                var q = Quaternion.CreateFromYawPitchRoll((float)rnd.NextDouble() * 6f, (float)rnd.NextDouble(), 0f);
                var at = new Vector3((float)rnd.NextDouble() * (i % 50 == 0 ? 20f : 0.3f), 0f, 0f);
                w.Step(q, at, 0.4f + (float)rnd.NextDouble(), i % 40 == 7 ? 0f : i % 60 == 9 ? 0.4f : 1f / 60f);
                w.Mood = i % 3 - 1;
                Assert.LessOrEqual(w.Left.Length(), WhiskerSway.Most * 0.16f + 1e-4f);
                Assert.IsFalse(float.IsNaN(w.Left.X + w.Right.Y));
            }
            w.Step(Quaternion.Identity, new Vector3(float.NaN, 0f, 0f), 1f, 1f / 60f);
            Assert.IsFalse(float.IsNaN(w.Left.X));
        }

        // ---------------------------------------------------------------- lưới

        [Test]
        public void SoundMesh_IsLeftAlone_InsideOutIsNot()
        {
            Cat c = Make(false, false);
            int[] t = c.Tris.ToArray();
            Vector3[] n = c.Pos.Select((p, v) => Vector3.Normalize(p - (v < c.HeadEnd ? Skull : new Vector3(0f, 0.3f, 0.05f)))).ToArray();
            if (!MeshWinding.Sound(c.Pos, t, n)) for (int i = 0; i < t.Length; i += 3) (t[i + 1], t[i + 2]) = (t[i + 2], t[i + 1]);
            Assert.IsTrue(MeshWinding.Sound(c.Pos, t, n), "lưới lành");
            (t[4], t[5]) = (t[5], t[4]);
            Assert.IsFalse(MeshWinding.Sound(c.Pos, t, n), "1 mặt lộn là thấy");
            (t[4], t[5]) = (t[5], t[4]);
            for (int i = 0; i < t.Length; i += 3) (t[i + 1], t[i + 2]) = (t[i + 2], t[i + 1]);
            Assert.IsFalse(MeshWinding.Sound(c.Pos, t, n.Select(x => -x).ToArray()), "cả lưới lộn trong ra ngoài");
            Assert.IsFalse(MeshWinding.Sound(c.Pos, t, null));
        }

        // ---------------------------------------------------------------- xương tay, chân

        private static CreatureMotion Moving(EvolutionStage stage, AdultForm form, int seed = 3)
        {
            SculptSpec spec = SpeciesSculpt.For(DnaGenerator.Random(new SeededRandom(21), 1, Species.Cat, 0), stage, form);
            CreatureMotion cm = CreatureMotion.Create(spec, SpeciesCatalog.Get(Species.Cat), seed);
            cm.Supple = CreatureMotion.SuppleOf(stage);
            return cm;
        }

        private static float Twist(CreatureRig rig, int bone, int parent, Vector3 axis)
        {
            Quaternion r = Quaternion.Normalize(Quaternion.Inverse(rig.WorldRot[parent]) * rig.WorldRot[bone]);
            return MathF.Abs(BodyTrack.Wrap(2f * MathF.Atan2(Vector3.Dot(new Vector3(r.X, r.Y, r.Z), Vector3.Normalize(axis)), r.W) * 180f / MathF.PI));
        }

        [Test]
        public void RaisedPaw_TwistIsSharedAlongTheArm_ElbowBends()
        {
            CreatureMotion cm = Moving(EvolutionStage.Adult, AdultForm.Fire);
            for (int i = 0; i < 20; i++) cm.Update(1f / 60f);
            float worst = 0f, high = 0f;
            for (int n = 0; n < 3; n++)
            {
                cm.PlayAttack(AttackMotion.ClawSwipe, 0.31f);
                for (int i = 0; i < 55; i++)
                {
                    cm.Update(1f / 60f);
                    foreach (string leg in new[] { SpeciesBones.LegFL, SpeciesBones.LegFR })
                    {
                        int up = cm.Rig[leg], low = cm.Rig[SpeciesBones.Lower(leg)], foot = cm.Rig[SpeciesBones.Foot(leg)];
                        if (cm.Rig.WorldPos[foot].Y < cm.Rig.Rest[foot].Y + 0.1f) continue;
                        worst = Math.Max(worst, Twist(cm.Rig, foot, low, cm.Rig.Rest[foot] - cm.Rig.Rest[low]));
                        high = Math.Max(high, (cm.Rig.WorldPos[foot].Y - cm.Rig.WorldPos[up].Y) / (cm.Rig.Rest[up].Y - cm.Rig.Rest[foot].Y));
                    }
                }
            }
            Assert.Less(worst, 95f, "cổ tay không gánh hết cú vặn (trước đây tới 170°)");
            Assert.Greater(high, 0.3f, "vẫn giơ cao hơn vai");
            Assert.Less(high, 0.9f, "nhưng gập khuỷu, không duỗi thẳng đứng");
        }

        [Test]
        public void JumpDown_KneesDoNotWhipAround()
        {
            // xương đo từ Cat_Adult_Shadow.fbx: chân sau có khớp cổ chân (hock), rút lên là cổ chân đi sát háng
            var spec = new SculptSpec { Name = "Cat_Adult_Shadow" };
            void B(string n, string parent, float x, float y, float z) => spec.AddBone(n, parent, new Vector3(x, y, z));
            B(SpeciesBones.Body, null, 0f, 0.327f, -0.29f);
            B("waist", SpeciesBones.Body, 0f, 0.355f, -0.045f);
            B(SpeciesBones.Chest, "waist", 0f, 0.39f, 0.201f);
            B(SpeciesBones.Neck, SpeciesBones.Chest, 0f, 0.48f, 0.223f);
            B(SpeciesBones.Head, SpeciesBones.Neck, 0f, 0.59f, 0.249f);
            for (int s = -1; s <= 1; s += 2)
            {
                string front = s < 0 ? SpeciesBones.LegFL : SpeciesBones.LegFR, back = s < 0 ? SpeciesBones.LegBL : SpeciesBones.LegBR;
                B(front, SpeciesBones.Chest, s * 0.07f, 0.34f, 0.2f);
                B(SpeciesBones.Lower(front), front, s * 0.07f, 0.211f, 0.183f);
                B(SpeciesBones.Foot(front), SpeciesBones.Lower(front), s * 0.07f, 0.071f, 0.214f);
                B(back, SpeciesBones.Body, s * 0.076f, 0.281f, -0.29f);
                B(SpeciesBones.Lower(back), back, s * 0.079f, 0.19f, -0.261f);
                B(back + "_hock", SpeciesBones.Lower(back), s * 0.079f, 0.099f, -0.318f);
                B(SpeciesBones.Foot(back), back + "_hock", s * 0.094f, 0.022f, -0.257f);
            }
            CreatureMotion cm = CreatureMotion.Create(spec, SpeciesCatalog.Get(Species.Cat), 3);
            cm.Supple = 1f;
            for (int i = 0; i < 20; i++) cm.Update(1f / 60f);
            cm.PlayHop(CreatureMotion.JumpKind.Down);
            var last = new Dictionary<string, Vector3>();
            float worst = 0f;
            for (int i = 0; i < 80; i++)
            {
                cm.Update(1f / 60f);
                foreach (string leg in new[] { SpeciesBones.LegBL, SpeciesBones.LegBR })
                {
                    int up = cm.Rig[leg], low = cm.Rig[SpeciesBones.Lower(leg)];
                    Vector3 knee = Vector3.Normalize(cm.Rig.WorldPos[low] - cm.Rig.WorldPos[up]);
                    if (i >= 18 && i <= 27 && last.TryGetValue(leg, out Vector3 was)) worst = Math.Max(worst, MathF.Acos(Math.Min(1f, Vector3.Dot(knee, was))) * 180f / MathF.PI);
                    last[leg] = knee;
                }
            }
            Assert.Less(worst, 32f, "đoạn rút chân trên không: gối không lật (trước đây 42° trong 1 khung)");
        }
    }
}
