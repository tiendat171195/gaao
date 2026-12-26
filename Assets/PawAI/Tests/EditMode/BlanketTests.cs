using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using PawAI.Garden.Scenery;

namespace PawAI.Tests
{
    /// <summary>
    /// Chăn đắp lúc bé ốm nằm ngủ (27/12, Dat: "Đổi luôn cái chăn"): phủ theo dáng nằm (thẳng, cuộn tròn), không lún vào bé, không trùm đầu, nằm yên thì thôi tính,
    /// thở theo bé, bé trở mình thì rủ lại, khăn ấm lau trên mặt chăn.
    /// </summary>
    public class BlanketTests
    {
        private const float Dt = 1f / 60f;

        private sealed class Lying
        {
            public readonly List<Vector3> Body = new List<Vector3>(), Tail = new List<Vector3>(), Head = new List<Vector3>();
            public readonly List<Vector3> Bones = new List<Vector3>();
        }

        /// <summary>Bé giả nằm: ống bán kính 0,13 chạy theo cung tròn `curl` rad (0 = nằm thẳng), đầu tròn ở 1 đầu, đuôi mảnh ở đầu kia.</summary>
        private static Lying Pet(float curl, Func<float, float, float> floor = null)
        {
            var p = new Lying();
            const float len = 0.6f, r = 0.13f;
            Vector3 At(float s)   // s = 0 hông .. 1 ngực
            {
                float a = curl * (s - 0.5f);
                Vector3 c = curl < 0.01f ? new Vector3(0f, 0f, (s - 0.5f) * len) : new Vector3((float)(Math.Cos(a) - 1.0), 0f, (float)Math.Sin(a)) * (len / curl);
                c.Y = r + (floor != null ? floor(c.X, c.Z) : 0f);
                return c;
            }
            for (int i = 0; i <= 50; i++)
            {
                Vector3 c = At(i / 50f), d = Vector3.Normalize(At(i / 50f + 0.01f) - At(i / 50f - 0.01f)), side = Vector3.Normalize(new Vector3(d.Z, 0f, -d.X));
                for (int k = 0; k < 36; k++)
                {
                    float a = k / 36f * 2f * (float)Math.PI;
                    p.Body.Add(c + r * ((float)Math.Sin(a) * side + (float)Math.Cos(a) * Vector3.UnitY));
                }
            }
            Vector3 back = Vector3.Normalize(At(0f) - At(0.05f));
            for (int i = 0; i < 20; i++) p.Tail.Add(At(0f) + back * (0.13f + i * 0.015f) - new Vector3(0f, 0.09f, 0f));
            Vector3 h = At(1f) + Vector3.Normalize(At(1f) - At(0.95f)) * 0.24f + new Vector3(0f, 0.02f, 0f);
            for (int i = 0; i < 200; i++)
            {
                float y = 1f - 2f * (i + 0.5f) / 200f, q = (float)Math.Sqrt(1f - y * y), a = i * 2.4f;
                p.Head.Add(h + 0.15f * new Vector3(q * (float)Math.Cos(a), y, q * (float)Math.Sin(a)));
            }
            p.Bones.AddRange(new[] { At(0.9f), At(0.5f), At(0.1f) });
            return p;
        }

        private static BlanketMotion Laid(Lying p, float seconds, Func<float, float, float> floor = null, bool snug = false)
        {
            var b = new BlanketMotion();
            Assert.IsTrue(b.Body.Measure(p.Body, p.Tail, p.Head, floor));
            b.Lay(snug);
            Run(b, p, seconds);
            return b;
        }

        private static void Run(BlanketMotion b, Lying p, float seconds)
        {
            for (float t = 0f; t < seconds; t += Dt) Assert.IsTrue(b.Update(Dt, p.Bones));
        }

        [Test]
        public void Shell_KnowsHowThePetLies()
        {
            Lying p = Pet(0f);
            var s = new LieShell();
            Assert.IsFalse(s.Measure(new List<Vector3>(), null, null), "không có điểm: giữ hình cũ");
            Assert.IsTrue(s.Measure(p.Body, p.Tail, p.Head));
            Assert.That(s.Height(0f, 0f), Is.EqualTo(0.26f).Within(0.02f), "lưng");
            Assert.That(s.Height(0.6f, 0f), Is.EqualTo(0f).Within(1e-3f), "cỏ");
            Assert.That(s.Tall, Is.EqualTo(0.26f).Within(0.02f));
            Assert.That(s.Ahead.Y, Is.GreaterThan(0.99f), "đầu ở phía +Z");
            Vector3 inside = new Vector3(0.02f, 0.1f, 0f);
            Assert.IsTrue(s.PushOut(ref inside, 0.01f, out Vector3 n));
            Assert.That(n.Y, Is.GreaterThan(0.3f));
            Vector3 face = s.Head + new Vector3(0.03f, 0f, -0.05f);
            s.PushOut(ref face, 0.01f, out _);
            Assert.That(Vector2.Distance(new Vector2(face.X, face.Z), new Vector2(s.Head.X, s.Head.Z)), Is.GreaterThan(s.HeadRadius * 0.85f), "chăn né đầu");
            float straight = s.Bulk;
            Lying round = Pet(2.6f);
            Assert.IsTrue(s.Measure(round.Body, round.Tail, round.Head));
            Assert.That(s.Bulk, Is.EqualTo(straight).Within(0.06f), "đổi kiểu nằm thì khổ chăn gần như không đổi");
        }

        [Test]
        public void Blanket_CoversTheBody_NotTheFace_InEveryPose()
        {
            foreach (float curl in new[] { 0f, 1.3f, 2.6f })
            {
                Lying p = Pet(curl);
                BlanketMotion b = Laid(p, 4.5f);
                Assert.IsTrue(b.Still, "nằm yên rồi thì thôi tính vải");
                foreach (Vector3 c in b.Cloth.Pos)
                {
                    Assert.IsFalse(float.IsNaN(c.X + c.Y + c.Z));
                    Assert.That(c.Y, Is.GreaterThan(b.Body.Height(c.X, c.Z) - 0.003f), "không lún vào bé");
                    Assert.That(c.Length(), Is.LessThan(1.2f), "không văng đi");
                    Assert.That(Vector2.Distance(new Vector2(c.X, c.Z), new Vector2(b.Body.Head.X, b.Body.Head.Z)), Is.GreaterThan(b.Body.HeadRadius * 0.8f), "không trùm đầu");
                }
                int under = 0;
                foreach (Vector3 q in p.Body)
                    foreach (Vector3 c in b.Cloth.Pos)
                        if (c.Y > q.Y && (c.X - q.X) * (c.X - q.X) + (c.Z - q.Z) * (c.Z - q.Z) < 0.0012f)
                        {
                            under++;
                            break;
                        }
                Assert.That(under / (float)p.Body.Count, Is.GreaterThan(0.6f), "phủ phần lớn thân, cong " + curl);
            }
        }

        [Test]
        public void Blanket_LiesOnASlope()
        {
            Func<float, float, float> hill = (x, z) => 0.18f * x - 0.05f * z;
            Lying p = Pet(0f, hill);
            BlanketMotion b = Laid(p, 4.5f, hill);
            int ground = 0;
            foreach (Vector3 c in b.Cloth.Pos)
            {
                float gap = c.Y - hill(c.X, c.Z);
                Assert.That(gap, Is.GreaterThan(0.004f), "không chui xuống cỏ dốc");
                if (gap < 0.045f) ground++;
            }
            Assert.That(ground, Is.GreaterThan(20), "mép chăn chạm cỏ, không lơ lửng");
        }

        [Test]
        public void Blanket_FitsOnTheBench()
        {
            Func<float, float, float> bench = (x, z) => x > 0.33f ? -0.35f : x < -0.22f ? 0.4f : 0f;   // mép trước ghế hẫng, sau lưng là lưng tựa
            Lying p = Pet(0f);
            BlanketMotion b = Laid(p, 4.5f, bench, true);
            Assert.IsTrue(b.Still);
            Assert.That(b.Body.Tall, Is.EqualTo(0.26f).Within(0.03f), "lưng tựa không bị tính là thân bé");
            int on = 0;
            foreach (Vector3 c in b.Cloth.Pos)
            {
                Assert.That(c.Y, Is.GreaterThan(b.Body.Height(c.X, c.Z) - 0.003f));
                Assert.IsFalse(c.X < -0.24f && c.Y < 0.38f, "không đâm qua lưng tựa");
                if (Math.Abs(c.X) < 0.14f && c.Y > 0.2f) on++;
            }
            Assert.That(on, Is.GreaterThan(TowelCloth.Count / 5), "vẫn nằm trên lưng bé");
        }

        [Test]
        public void Blanket_BreathesWithThePet_ThenDrapesAgainWhenItTurns()
        {
            Lying p = Pet(0f);
            BlanketMotion b = Laid(p, 4.5f);
            Vector3[] before = (Vector3[])b.Cloth.Pos.Clone();
            for (int i = 0; i < p.Bones.Count; i++) p.Bones[i] += new Vector3(0f, 0.006f, 0f);
            Run(b, p, 0.1f);
            Assert.IsTrue(b.Still, "nhịp thở không làm chăn rủ lại");
            float top = 0f, edge = 0f;
            for (int a = 0; a < before.Length; a++)
            {
                float up = b.Cloth.Pos[a].Y - before[a].Y;
                if (before[a].Y > 0.24f) top = Math.Max(top, up);
                if (before[a].Y < b.Cloth.Offset + 0.004f) edge = Math.Max(edge, Math.Abs(up));
            }
            Assert.That(top, Is.EqualTo(0.006f).Within(0.001f), "phần trên lưng phập phồng theo");
            Assert.That(edge, Is.LessThan(0.001f), "mép nằm trên cỏ đứng yên");

            Lying round = Pet(2.2f);
            b.Update(Dt, round.Bones);
            Assert.IsTrue(b.Settling, "trở mình: rủ lại");
            Assert.IsTrue(b.Body.Measure(round.Body, round.Tail, round.Head));
            Run(b, round, 5f);
            Assert.IsTrue(b.Still);
            foreach (Vector3 c in b.Cloth.Pos) Assert.That(c.Y, Is.GreaterThan(b.Body.Height(c.X, c.Z) - 0.003f), "dáng mới cũng không lún");
        }

        [Test]
        public void Blanket_IsPutAwayQuickly_AndCanBeLaidAgain()
        {
            Lying p = Pet(0f);
            var none = new BlanketMotion();
            none.Lay(false);
            Assert.IsFalse(none.Update(Dt, p.Bones), "chưa đo hình bé thì chưa đắp");
            BlanketMotion b = Laid(p, 1f);
            b.TakeOff();
            int n = 0;
            while (b.Update(Dt, p.Bones)) Assert.That(++n, Is.LessThan(30));
            Assert.IsFalse(b.Showing);
            b.Lay(true);
            Assert.IsTrue(b.Update(Dt, p.Bones));
            Assert.That(b.Scale, Is.LessThan(Laid(p, 0.1f).Scale), "trên đệm, ghế: chăn gọn hơn");
        }

        [Test]
        public void WarmTowel_WipesOnTopOfTheBlanket()
        {
            Lying p = Pet(0f);
            BlanketMotion b = Laid(p, 4.5f);
            var towel = new TowelMotion(TowelGen.Warm);
            Assert.IsNull(new BlanketMotion().Top(new List<Vector3>()), "không có chăn: khăn nằm trên người bé");
            void Measure()
            {
                var pts = new List<Vector3>(p.Body);
                towel.Over = b.Top(pts);
                Assert.IsNotNull(towel.Over);
                towel.Body.Measure(pts, 0.6f);
                towel.Body.MeasureHead(p.Head);
            }
            Measure();
            towel.WipeOnce();
            int f = 0;
            for (float t = 0f; t < 1.4f; t += Dt)
            {
                if (++f % 7 == 0) Measure();
                towel.Update(Dt);
                if (t < 0.6f) continue;
                foreach (Vector3 c in towel.Cloth.Pos)
                {
                    float under = float.MinValue;
                    foreach (Vector3 q in b.Cloth.Pos)
                        if ((c.X - q.X) * (c.X - q.X) + (c.Z - q.Z) * (c.Z - q.Z) < 0.0002f) under = Math.Max(under, q.Y);
                    Assert.That(c.Y, Is.GreaterThan(under - 0.002f), "khăn không chui xuống dưới chăn");
                }
            }
        }

        [Test]
        public void Paint_IsAQuilt()
        {
            TowelGen.Style s = TowelGen.Blanket;
            Vector4 body = s.Paint(1.5f / s.CellsU, 1.93f / s.CellsV + 0.1f / s.CellsV), cuff = s.Paint(0.47f / 1f, 0.93f), line = s.Paint(2f / s.CellsU, 1.4f / s.CellsV);
            Assert.That(cuff.Z - body.Z, Is.GreaterThan(0.25f), "đầu chăn màu kem");
            Assert.AreEqual(0f, line.W, "đường chần dệt phẳng");
            Assert.AreEqual(0f, s.Paint(0.002f, 0.5f).W, "mép có viền");
            var sheet = new TowelGen.Sheet(s);
            var cloth = new TowelCloth();
            cloth.Resize(s.Width, s.Length);
            cloth.StartFrom((u, v) => new Vector3(u * s.Width, 0f, v * s.Length));
            sheet.Fill(cloth, s.Thick);
            Assert.IsTrue(sheet.Mesh.IsValid(out string why), why);
            sheet.Mesh.Bounds(out Vector3 lo, out Vector3 hi);
            Assert.That(hi.Y, Is.GreaterThan(s.Thick), "ô bông phồng lên mặt trên");
            Assert.That(lo.Y, Is.EqualTo(-s.Thick * 0.5f).Within(1e-3f), "mặt dưới phẳng");
        }
    }
}
