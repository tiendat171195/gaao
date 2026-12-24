using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>
    /// Model mèo 3D (Dat 17/12): model Teen+ gen sẵn đầu ngoái trái → đo hướng mặt từ 2 mắt (<see cref="HeadAim"/>) để chuyển động bù cho nhìn thẳng;
    /// đuôi loang trọng số vào mông → dọn lúc nhập (<see cref="TailSkin"/>) + gốc đuôi giữ ít góc xoay (<see cref="CreatureMotion.TailRootShare"/>).
    /// </summary>
    public class ModelShapeTests
    {
        private const float Dt = 1f / 60f;

        private static float YawOf(Vector3 v) => MathF.Atan2(v.X, v.Z) / MotionMath.Deg;

        private static float AngleBetween(Quaternion a, Quaternion b)
        {
            float d = Math.Abs(Quaternion.Dot(Quaternion.Normalize(a), Quaternion.Normalize(b)));
            return 2f * MathF.Acos(Math.Min(1f, d)) / MotionMath.Deg;
        }

        // 2 mắt cách nhau 8 cm, nhìn theo `face` (quay ngang `yaw` độ, nghiêng `roll` độ)
        private static void Eyes(float yaw, float roll, float pitchDown, out Vector3 a, out Vector3 b, out Vector3 na, out Vector3 nb)
        {
            Quaternion q = MotionMath.Euler(pitchDown, yaw, roll);
            Vector3 c = new Vector3(0f, 0.5f, 0.4f);
            a = c + Vector3.Transform(new Vector3(-0.04f, 0f, 0f), q);
            b = c + Vector3.Transform(new Vector3(0.04f, 0f, 0f), q);
            na = Vector3.Transform(Vector3.Normalize(new Vector3(-0.3f, 0f, 1f)), q);   // mắt hơi liếc ra 2 bên như mèo thật
            nb = Vector3.Transform(Vector3.Normalize(new Vector3(0.3f, 0f, 1f)), q);
        }

        [Test]
        public void HeadAim_StraightFace_NoCorrection_TurnedFace_MeasuredAndClamped()
        {
            Eyes(0f, 0f, HeadAim.NaturalPitch, out Vector3 a, out Vector3 b, out Vector3 na, out Vector3 nb);
            Assert.IsTrue(HeadAim.Measure(a, b, na, nb, out float y0, out float p0, out float r0));
            Assert.AreEqual(0f, y0, 1e-3f);
            Assert.AreEqual(0f, p0, 1e-3f);
            Assert.AreEqual(0f, r0, 1e-3f);
            Assert.Less(AngleBetween(HeadAim.FaceRest(a, b, na, nb), Quaternion.Identity), 0.01f, "model thẳng (Baby): không bù");

            Eyes(-28f, 3f, HeadAim.NaturalPitch, out a, out b, out na, out nb);
            Assert.IsTrue(HeadAim.Measure(b, a, nb, na, out float y1, out _, out float r1), "thứ tự 2 mắt không quan trọng");
            Assert.AreEqual(-28f, y1, 1.5f, "đầu ngoái trái 28°");
            Assert.AreEqual(3f, r1, 1.5f);

            Eyes(-70f, 0f, HeadAim.NaturalPitch, out a, out b, out na, out nb);
            Assert.IsTrue(HeadAim.Measure(a, b, na, nb, out float y2, out _, out _));
            Assert.AreEqual(-HeadAim.MaxYaw, y2, 1e-3f, "đo lệch quá thì kẹp, không bẻ cổ");

            Assert.IsFalse(HeadAim.Measure(a, a, na, na, out _, out _, out _), "2 mắt trùng = dữ liệu hỏng");
            Assert.IsFalse(HeadAim.Measure(new Vector3(-0.04f, 0f, 0f), new Vector3(0.04f, 0f, 0f), -Vector3.UnitZ, -Vector3.UnitZ, out _, out _, out _),
                           "mắt nhìn ra sau = dò sai");
            Assert.AreEqual(Quaternion.Identity, HeadAim.FaceRest(null));
        }

        private static string LidFolder()
        {
            foreach (string start in new[] { TestContext.CurrentContext.TestDirectory, Directory.GetCurrentDirectory() })
            {
                var dir = new DirectoryInfo(start);
                while (dir != null)
                {
                    string p = Path.Combine(dir.FullName, "Assets", "PawAI", "Resources", "Pets", "Lids");
                    if (Directory.Exists(p)) return p;
                    dir = dir.Parent;
                }
            }
            return null;
        }

        [Test]
        public void HeadAim_ShippedCats_TeenAndUpTurnedLeft_BabyStraight_CorrectionFacesForward()
        {
            string folder = LidFolder();
            Assert.IsNotNull(folder);
            var models = new List<string> { "Cat_Baby", "Cat_Teen" };
            foreach (string stage in new[] { "Adult", "Ultimate" })
                foreach (string f in new[] { "Fire", "Water", "Light", "Steel", "Shadow" })
                    models.Add("Cat_" + stage + "_" + f);
            foreach (string m in models)
            {
                EyeLidData d = EyeLidData.Parse(File.ReadAllText(Path.Combine(folder, m + ".txt")), out string error);
                Assert.IsNotNull(d, error);
                EyeLidData.Eye e0 = d.Eyes[0], e1 = d.Eyes[1];
                Assert.IsTrue(HeadAim.Measure(e0.Center, e1.Center, e0.Normal, e1.Normal, out float yaw, out float pitch, out float roll), m);
                if (m == "Cat_Baby") Assert.AreEqual(0f, yaw, 0.01f, "Baby nhìn thẳng sẵn");
                else Assert.Less(yaw, -7f, m + ": tool gen ra đầu ngoái trái (Dat: 'ngước cố định qua trái')");
                Assert.That(pitch, Is.InRange(-HeadAim.MaxPitch, HeadAim.MaxPitch), m);
                Assert.That(roll, Is.InRange(-HeadAim.MaxRoll, HeadAim.MaxRoll), m);

                // bù xong: hướng nhìn trung bình của 2 mắt về gần thẳng trước
                Quaternion fix = Quaternion.Inverse(HeadAim.FaceRest(d));
                Vector3 look = Vector3.Transform(Vector3.Normalize(e0.Normal + e1.Normal), fix);
                Assert.Less(Math.Abs(YawOf(look)), 7f, m + ": bù xong mặt nhìn thẳng");
            }
        }

        private static CreatureMotion Cat(int seed = 4)
        {
            SculptSpec spec = SpeciesSculpt.For(DnaGenerator.Random(new SeededRandom(21), 1, Species.Cat, 0), EvolutionStage.Teen, AdultForm.None);
            CreatureMotion cm = CreatureMotion.Create(spec, SpeciesCatalog.Get(Species.Cat), seed);
            cm.Scale = spec.Scale;
            return cm;
        }

        private static void Run(CreatureMotion cm, float seconds)
        {
            for (int i = 0; i < (int)(seconds / Dt); i++) cm.Update(Dt);
        }

        [Test]
        public void Motion_FaceRest_HeadTurnsBack_SoFaceLooksForward()
        {
            CreatureMotion plain = Cat(), fixedCat = Cat();
            Quaternion rest = MotionMath.Euler(0f, -28f, 0f);   // model gen sẵn ngoái trái 28°
            fixedCat.FaceRest = rest;
            plain.Sleep = fixedCat.Sleep = true;   // ngủ: không tự làm tập tính / ngó nghiêng, đầu về dáng nghỉ
            Run(plain, 3f);
            Run(fixedCat, 3f);
            int head = plain.Rig[SpeciesBones.Head];
            Assert.GreaterOrEqual(head, 0);
            Vector3 facePlain = Vector3.Transform(Vector3.UnitZ, Quaternion.Normalize(plain.Rig.WorldRot[head] * rest));
            Vector3 faceFixed = Vector3.Transform(Vector3.UnitZ, Quaternion.Normalize(fixedCat.Rig.WorldRot[head] * rest));
            Assert.Less(YawOf(facePlain), -20f, "chưa bù: mặt vẫn ngoái trái");
            Assert.Less(Math.Abs(YawOf(faceFixed)), 6f, "bù xong: mặt nhìn thẳng");
            int neck = plain.Rig[SpeciesBones.Neck];
            if (neck >= 0) Assert.Greater(AngleBetween(fixedCat.Rig.Local[neck], plain.Rig.Local[neck]), 3f, "cổ cũng cong theo (không chỉ đầu quay)");
        }

        [Test]
        public void Motion_TailRootShare_RootMovesLess_TailDirectionKept()
        {
            CreatureMotion full = Cat(9), shared = Cat(9);
            shared.TailRootShare = 0.3f;
            full.Droop = shared.Droop = 1f;   // ủ rũ: đuôi buông (gốc đuôi gập mạnh nhất)
            full.PettedGoal = shared.PettedGoal = 1f;   // được vuốt: đuôi vẫy
            Run(full, 2f);
            Run(shared, 2f);
            int t0 = full.Rig[SpeciesBones.TailN(0)], t1 = full.Rig[SpeciesBones.TailN(1)], t2 = full.Rig[SpeciesBones.TailN(2)];
            Assert.GreaterOrEqual(t2, 0);
            float rootFull = AngleBetween(full.Rig.Local[t0], Quaternion.Identity);
            float rootShared = AngleBetween(shared.Rig.Local[t0], Quaternion.Identity);
            Assert.Greater(rootFull, 1.5f);
            Assert.Less(rootShared, rootFull * 0.4f, "gốc đuôi (ăn da mông) gập ít");
            // 24/12: đuôi là chuỗi có quán tính, gốc dời vài mm thì đốt sau đong đưa lệch nhau dưới 1°
            Assert.Less(AngleBetween(full.Rig.WorldRot[t1], shared.Rig.WorldRot[t1]), 1.5f, "đốt sau vẫn đúng hướng cũ");
            Assert.Less(AngleBetween(full.Rig.WorldRot[t2], shared.Rig.WorldRot[t2]), 1.5f);
        }

        // ống đuôi bán kính 3 cm dọc +Z sau mông (z 0 → 0,5), thân là khối z < 0
        private static void TailMesh(out List<Vector3> pos, out int[] bones, out float[] w, out int[] tail, out List<Vector3> chain)
        {
            const int body = 0;
            tail = new[] { 1, 2, 3, 4, 5, 6 };
            chain = new List<Vector3>();
            for (int i = 0; i <= 6; i++) chain.Add(new Vector3(0f, 0.3f, i * 0.08f));
            pos = new List<Vector3>();
            var bl = new List<int>();
            var wl = new List<float>();
            var rnd = new Random(3);
            for (int i = 0; i < 400; i++)   // vỏ ống đuôi: trọng số của đốt gần nhất
            {
                float z = (float)rnd.NextDouble() * 0.48f, a = (float)rnd.NextDouble() * MathF.PI * 2f;
                pos.Add(new Vector3(MathF.Cos(a) * 0.03f, 0.3f + MathF.Sin(a) * 0.03f, z));
                bl.AddRange(new[] { tail[Math.Min(5, (int)(z / 0.08f))], 0, 0, 0 });
                wl.AddRange(new[] { 1f, 0f, 0f, 0f });
            }
            for (int i = 0; i < 100; i++)   // da mông quanh gốc đuôi, cách trục 8–14 cm: bị loang trọng số đốt 0–1
            {
                float a = (float)rnd.NextDouble() * MathF.PI * 2f, r = 0.08f + (float)rnd.NextDouble() * 0.06f;
                pos.Add(new Vector3(MathF.Cos(a) * r, 0.3f + MathF.Sin(a) * r, 0.01f));
                bl.AddRange(new[] { body, tail[0], tail[1], 0 });
                wl.AddRange(new[] { 0.4f, 0.35f, 0.25f, 0f });
            }
            bones = bl.ToArray();
            w = wl.ToArray();
        }

        [Test]
        public void TailSkin_ButtSkinGoesBackToBody_TubeUntouched_WeightsNormalized()
        {
            TailMesh(out List<Vector3> pos, out int[] bones, out float[] w, out int[] tail, out List<Vector3> chain);
            float[] before = (float[])w.Clone();
            float r = TailSkin.TubeRadius(pos, bones, w, tail, chain);
            Assert.AreEqual(0.03f, r, 0.004f, "đo đúng bán kính ống đuôi");
            int changed = TailSkin.Tidy(pos, bones, w, tail, chain, 0);
            Assert.That(changed, Is.InRange(90, 100), "da mông được dọn");
            for (int v = 0; v < pos.Count; v++)
            {
                float sum = 0f, tw = 0f;
                for (int k = 0; k < 4; k++)
                {
                    sum += w[4 * v + k];
                    if (Array.IndexOf(tail, bones[4 * v + k]) >= 0) tw += w[4 * v + k];
                }
                Assert.AreEqual(1f, sum, 1e-4f, "tổng trọng số = 1");
                if (v < 400) Assert.AreEqual(before[4 * v], w[4 * v], 1e-6f, "ống đuôi giữ nguyên");
                else Assert.Less(tw, 0.12f, "da mông gần như không còn theo đuôi");
            }
            Assert.AreEqual(0, TailSkin.Tidy(pos, bones, w, tail, chain, 0), "chạy lại không đổi gì");
            Assert.AreEqual(0, TailSkin.Tidy(pos, bones, w, new[] { 1, 2 }, chain, 0), "đuôi quá ngắn: không đụng");
        }
    }
}
