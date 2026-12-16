using System;
using System.IO;
using System.Numerics;
using NUnit.Framework;
using PawAI.Battle;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>
    /// Mèo chớp mắt: nhịp chớp tự nhiên (<see cref="BlinkRhythm"/>: chớp nhanh / đôi / chậm, chớp "yêu" khi nhìn chủ, ngủ không chớp),
    /// gắn vào bộ chuyển động của loài, và dữ liệu mí mắt nướng sẵn cho 12 model mèo Hunyuan (<see cref="EyeLidData"/>).
    /// </summary>
    public class BlinkTests
    {
        private const float Dt = 1f / 60f;

        private static BlinkRhythm Rhythm(int seed = 5) => new BlinkRhythm(new Random(seed));

        // chạy `seconds` giây, đếm số lần bắt đầu từng kiểu chớp + độ khép lớn nhất
        private static int[] Run(BlinkRhythm b, float seconds, out float maxShut)
        {
            var count = new int[Enum.GetValues(typeof(BlinkKind)).Length];
            maxShut = 0f;
            BlinkKind last = BlinkKind.None;
            int n = (int)Math.Round(seconds / Dt);
            for (int i = 0; i < n; i++)
            {
                b.Update(Dt);
                if (b.Kind != BlinkKind.None && b.Kind != last) count[(int)b.Kind]++;
                last = b.Kind;
                maxShut = Math.Max(maxShut, b.Shut);
                Assert.That(b.Shut, Is.InRange(0f, 1f));
            }
            return count;
        }

        private static int Total(int[] c) => c[(int)BlinkKind.Quick] + c[(int)BlinkKind.Double] + c[(int)BlinkKind.Slow] + c[(int)BlinkKind.Love];

        [Test]
        public void Rhythm_BlinksEveryFewSeconds_MostlyQuick()
        {
            BlinkRhythm b = Rhythm();
            int[] c = Run(b, 120f, out float max);
            int total = Total(c);
            Assert.That(total, Is.InRange(18, 50), "2 phút chớp ~20–45 lần (mỗi 2,5–6 giây)");
            Assert.Greater(c[(int)BlinkKind.Quick], total / 2, "phần lớn là chớp nhanh");
            Assert.Greater(c[(int)BlinkKind.Double], 0, "thỉnh thoảng chớp đôi");
            Assert.AreEqual(0, c[(int)BlinkKind.Love], "không nhìn chủ thì không chớp yêu");
            Assert.That(max, Is.GreaterThan(0.99f), "chớp là nhắm kín");
        }

        [Test]
        public void Rhythm_Sleepy_BlinksMoreAndSlower()
        {
            BlinkRhythm awake = Rhythm(), sleepy = Rhythm();
            sleepy.Sleepy = 0.9f;
            int[] a = Run(awake, 180f, out _);
            int[] s = Run(sleepy, 180f, out _);
            Assert.Greater(Total(s), Total(a), "buồn ngủ chớp dày hơn");
            Assert.Greater(s[(int)BlinkKind.Slow], Total(s) / 2, "buồn ngủ phần nhiều là chớp chậm");
            Assert.Less(a[(int)BlinkKind.Slow], Total(a) / 3);
        }

        [Test]
        public void Rhythm_LookingAtOwner_GivesLoveBlink_WithCooldown()
        {
            BlinkRhythm b = Rhythm();
            b.AtOwner = true;
            Run(b, BlinkRhythm.LoveAfter + 0.6f, out _);
            Assert.AreEqual(1, b.LoveCount, "nhìn chủ hơn 1 giây là chớp chậm yêu");
            Assert.AreEqual(BlinkKind.Love, b.Kind);
            Run(b, 5f, out _);
            Assert.AreEqual(1, b.LoveCount, "không chớp yêu liên tục");
            Run(b, 60f, out _);
            Assert.That(b.LoveCount, Is.InRange(4, 8), "nhìn chủ cả phút: chớp yêu mỗi 9–14 giây");
        }

        [Test]
        public void Rhythm_LoveBlink_HoldsClosedLongerThanQuick()
        {
            float closedLove = 0f, closedQuick = 0f;
            for (float t = 0f; t < BlinkRhythm.Length(BlinkKind.Love); t += 0.01f)
                if (BlinkRhythm.Curve(BlinkKind.Love, t) > 0.95f) closedLove += 0.01f;
            for (float t = 0f; t < BlinkRhythm.Length(BlinkKind.Quick); t += 0.005f)
                if (BlinkRhythm.Curve(BlinkKind.Quick, t) > 0.95f) closedQuick += 0.005f;
            Assert.Greater(closedLove, 0.5f, "chớp yêu nhắm hẳn hơn nửa giây");
            Assert.Less(closedQuick, 0.06f);
            // nheo nửa mắt trước khi nhắm
            Assert.That(BlinkRhythm.Curve(BlinkKind.Love, 0.3f), Is.InRange(0.3f, 0.6f));
            foreach (BlinkKind k in new[] { BlinkKind.Quick, BlinkKind.Double, BlinkKind.Slow, BlinkKind.Love })
            {
                Assert.AreEqual(0f, BlinkRhythm.Curve(k, 0f), 1e-4f, k + " bắt đầu mở");
                Assert.AreEqual(0f, BlinkRhythm.Curve(k, BlinkRhythm.Length(k)), 1e-3f, k + " kết thúc mở lại");
            }
            // chớp đôi: mở ra giữa 2 lần
            Assert.Less(BlinkRhythm.Curve(BlinkKind.Double, 0.2f), 0.05f);
            Assert.Greater(BlinkRhythm.Curve(BlinkKind.Double, 0.37f), 0.9f);
        }

        [Test]
        public void Rhythm_Paused_NeverBlinks_ThenResumes()
        {
            BlinkRhythm b = Rhythm();
            b.Paused = true;
            b.AtOwner = true;
            int[] c = Run(b, 30f, out float max);
            Assert.AreEqual(0, Total(c));
            Assert.AreEqual(0f, max);
            b.Paused = false;
            c = Run(b, 10f, out _);
            Assert.Greater(Total(c), 0, "dậy thì chớp lại");
        }

        [Test]
        public void Rhythm_IsDeterministicPerSeed()
        {
            BlinkRhythm a = Rhythm(9), b = Rhythm(9);
            for (int i = 0; i < 2000; i++)
            {
                a.Update(Dt);
                b.Update(Dt);
                Assert.AreEqual(a.Shut, b.Shut);
            }
        }

        // ------------------------------------------------------------------ gắn vào bộ chuyển động

        private static CreatureMotion Cat()
        {
            SculptSpec spec = SpeciesSculpt.For(DnaGenerator.Random(new SeededRandom(21), 1, Species.Cat, 0), EvolutionStage.Adult, AdultForm.Fire);
            CreatureMotion cm = CreatureMotion.Create(spec, SpeciesCatalog.Get(Species.Cat), 3);
            cm.Scale = spec.Scale;
            return cm;
        }

        [Test]
        public void Motion_EyesBlinkWhileAwake_StayClosedAsleep()
        {
            CreatureMotion cm = Cat();
            float min = 1f;
            for (int i = 0; i < 60 * 20; i++)
            {
                cm.Update(Dt);
                min = Math.Min(min, cm.EyeOpen);
            }
            Assert.Less(min, 0.05f, "thức thì có chớp nhắm kín");
            cm.Sleep = true;
            for (int i = 0; i < 60 * 4; i++) cm.Update(Dt);
            float max = 0f;
            for (int i = 0; i < 60 * 10; i++)
            {
                cm.Update(Dt);
                max = Math.Max(max, cm.EyeOpen);
            }
            Assert.Less(max, 0.02f, "ngủ nhắm mắt suốt");
        }

        [Test]
        public void Motion_OwnerGaze_LoveBlinks()
        {
            CreatureMotion cm = Cat();
            cm.OwnerGaze = true;
            cm.LookAt = new Vector3(0f, 0.4f, 2f);
            for (int i = 0; i < 60 * 3; i++) cm.Update(Dt);
            Assert.GreaterOrEqual(cm.Blinks.LoveCount, 1);
        }

        // ------------------------------------------------------------------ dữ liệu mí

        [Test]
        public void Lid_CoverFormula_OpenClosedAndBow()
        {
            // mở: trong mắt không bị phủ
            for (float r = -1f; r <= 1f; r += 0.25f)
                for (float s = -1f; s <= 1f; s += 0.25f)
                    Assert.LessOrEqual(EyeLidData.Cover(r, s, 0f), 0f);
            // nhắm: phủ kín mọi chỗ trừ đúng đường mí
            for (float r = -1f; r <= 1f; r += 0.25f)
                foreach (float s in new[] { -1f, -0.6f, 0.3f, 1f })
                    Assert.Greater(EyeLidData.Cover(r, s, 1f), 0f, "r=" + r + " s=" + s);
            // nửa nhắm: mí trên đã qua đỉnh mắt, giữa mắt còn hở
            Assert.Greater(EyeLidData.Cover(0f, 0.9f, 0.5f), 0f);
            Assert.LessOrEqual(EyeLidData.Cover(0f, 0f, 0.5f), 0f);
            // đường mí nhắm cong ◡: giữa thấp hơn 2 khoé
            float mid = EyeLidData.Meet - EyeLidData.Bow, corner = EyeLidData.Meet;
            Assert.Less(mid, corner);
            Assert.AreEqual(0f, EyeLidData.Cover(0f, mid, 1f), 1e-4f);
            Assert.AreEqual(0f, EyeLidData.Cover(1f, corner, 1f), 1e-4f);
            // mép ngoài mờ dần, ngoài tầm thì không vẽ
            Assert.AreEqual(1f, EyeLidData.Alpha(0f, 0.5f, 1f), 1e-4f);
            Assert.AreEqual(0f, EyeLidData.Alpha(0f, 1.4f, 1f), 1e-4f);
            Assert.That(EyeLidData.Alpha(1.2f, 0f, 1f), Is.InRange(0.01f, 0.99f));
        }

        [Test]
        public void Lid_Fit_MapsReferenceBones_AnyRotationAndScale()
        {
            Vector3 head = new Vector3(0f, 0.4f, 0.27f), top = new Vector3(0f, 0.6f, 0.37f), mouth = new Vector3(0f, 0.41f, 0.5f);
            Quaternion q = Quaternion.CreateFromYawPitchRoll(0.7f, -1.2f, 0.3f);
            const float k = 100f;   // vd Unity nhập FBX đổi mét ra cm
            Vector3 off = new Vector3(3f, -1f, 2f);
            Vector3 Map(Vector3 p) => Vector3.Transform(p, q) * k + off;
            Assert.IsTrue(EyeLidData.TryFit(head, top, mouth, Map(head), Map(top), Map(mouth), out EyeLidData.Fit fit));
            Assert.AreEqual(k, fit.Scale, 1e-3f);
            var eye = new Vector3(-0.08f, 0.46f, 0.46f);
            Vector3 got = fit.Point(eye), want = Map(eye);
            Assert.Less(Vector3.Distance(got, want), 1e-3f * k);
            Vector3 n = Vector3.Normalize(new Vector3(-0.24f, -0.07f, 0.97f));
            Assert.Less(Vector3.Distance(fit.Direction(n), Vector3.Normalize(Vector3.Transform(n, q))), 1e-4f);
            Assert.IsFalse(EyeLidData.TryFit(head, head, mouth, head, top, mouth, out _), "mốc trùng thì không ghép");
        }

        [Test]
        public void Lid_Parse_RejectsBrokenFiles()
        {
            Assert.IsNull(EyeLidData.Parse("", out string e1));
            Assert.IsNotNull(e1);
            Assert.IsNull(EyeLidData.Parse("lids 2\n", out string e2));
            StringAssert.Contains("định dạng", e2);
            string one = "eye 0 0 0 0 0 1 0 1 0 0.04 0.03\nv 0 0 0 0 0 1 0.8 0.8 0.7 0 0\nv 1 0 0 0 0 1 0.8 0.8 0.7 1 0\nv 0 1 0 0 0 1 0.8 0.8 0.7 0 1\n";
            string refs = "ref head 0 0.4 0.27\nref socket_head_top 0 0.6 0.37\nref socket_mouth 0 0.41 0.5\n";
            Assert.IsNotNull(EyeLidData.Parse("lids 1\nbone head\n" + refs + one + "t 0 1 2\n" + one + "t 0 2 1\n", out string ok), ok);
            Assert.IsNull(EyeLidData.Parse("lids 1\n" + refs + one + "t 0 1 5\n" + one + "t 0 1 2\n", out string e3));
            StringAssert.Contains("ngoài tầm", e3);
            Assert.IsNull(EyeLidData.Parse("lids 1\n" + one + "t 0 1 2\n" + one + "t 0 1 2\n", out string e4));
            StringAssert.Contains("mốc", e4);
            Assert.IsNull(EyeLidData.Parse("lids 1\n" + refs + one + "t 0 1 2\n", out string e5));
            StringAssert.Contains("2 mắt", e5);
            Assert.IsNull(EyeLidData.Parse("lids 1\n" + refs + "v 0 0 0\n", out string e6));
            StringAssert.Contains("dòng", e6);
        }

        private static string LidFolder()
        {
            foreach (string start in new[] { Directory.GetCurrentDirectory(), AppContext.BaseDirectory })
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
        public void Lid_ShippedFiles_AllCatModelsHaveGoodLids()
        {
            string folder = LidFolder();
            Assert.IsNotNull(folder, "không thấy Resources/Pets/Lids");
            var models = new System.Collections.Generic.List<string> { "Cat_Baby", "Cat_Teen" };
            foreach (string stage in new[] { "Adult", "Ultimate" })
                foreach (AdultForm f in new[] { AdultForm.Fire, AdultForm.Water, AdultForm.Light, AdultForm.Steel, AdultForm.Shadow })
                    models.Add("Cat_" + stage + "_" + f);
            foreach (string m in models)
            {
                string path = Path.Combine(folder, m + ".txt");
                Assert.IsTrue(File.Exists(path), m + " thiếu file mí");
                EyeLidData d = EyeLidData.Parse(File.ReadAllText(path), out string error);
                Assert.IsNotNull(d, m + ": " + error);
                Assert.AreEqual("head", d.Bone, m);
                EyeLidData.Eye a = d.Eyes[0], b = d.Eyes[1];
                Vector3 head = d.Refs["head"], mouth = d.Refs["socket_mouth"];
                Vector3 face = Vector3.Normalize(mouth - head);
                float headSize = Vector3.Distance(d.Refs["socket_head_top"], head);
                foreach (EyeLidData.Eye e in d.Eyes)
                {
                    Assert.Greater(Vector3.Dot(e.Normal, face), 0.3f, m + ": mắt nhìn về phía mõm");
                    Assert.That(e.A / headSize, Is.InRange(0.08f, 0.45f), m + ": cỡ mắt hợp lý");
                    Assert.That(e.B / e.A, Is.InRange(0.25f, 1.5f), m);
                    Assert.Greater(e.Center.Y, mouth.Y - 0.1f * headSize, m + ": mắt trên mõm");
                    foreach (Vector2 l in e.Lid) Assert.LessOrEqual(l.Length(), EyeLidData.Reach + 0.25f, m);
                }
                // 2 mắt ở 2 bên mõm, cách nhau rõ
                float sep = Math.Abs(a.Center.X - b.Center.X);
                Assert.Greater(sep, 2f * Math.Max(a.A, b.A), m + ": 2 mắt tách nhau");
                Assert.Less(Math.Min(a.Center.X, b.Center.X), mouth.X + 0.05f * headSize, m);
                Assert.Greater(Math.Max(a.Center.X, b.Center.X), mouth.X - 0.05f * headSize, m);
                // màu mí là màu lông (sáng, ít bão hoà), không phải màu mống mắt / đồng tử
                foreach (Vector3 c in a.Colors)
                {
                    float mx = Math.Max(c.X, Math.Max(c.Y, c.Z)), mn = Math.Min(c.X, Math.Min(c.Y, c.Z));
                    Assert.Greater(mx, 0.4f, m + ": mí không tối");
                    Assert.Less((mx - mn) / mx, 0.45f, m + ": mí không rực màu");
                }
            }
        }
    }
}
