using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using PawAI.Garden.Scenery;

namespace PawAI.Tests
{
    /// <summary>
    /// Khăn lau sau tắm làm lại (26/12): khăn gấp tư có đủ 4 lớp, vải rủ thật ôm lưng bé (không lún, không giãn, không lao đi), bung ra từ chỗ gấp,
    /// theo tay chà, cất đi; ảnh vòng bông lặp liền, dải dệt phẳng.
    /// </summary>
    public class TowelTests
    {
        private const float Dt = 1f / 60f;

        /// <summary>Thân bé giả: ống tròn dốc lên về phía đầu (dáng ngồi) + đầu tròn.</summary>
        private static List<Vector3> Pet(float half, float slope, float shift = 0f)
        {
            var pts = new List<Vector3>();
            for (int i = 0; i <= 60; i++)
            for (int k = 0; k < 40; k++)
            {
                float z = -0.35f + i * 0.011f, a = k / 40f * 2f * (float)Math.PI;
                pts.Add(new Vector3(shift + half * (float)Math.Sin(a), 0.34f + slope * z + half * (float)Math.Cos(a), z));
            }
            return pts;
        }

        private static List<Vector3> Head(Vector3 c, float r)
        {
            var pts = new List<Vector3>();
            for (int i = 0; i < 200; i++)
            {
                float y = 1f - 2f * (i + 0.5f) / 200f, q = (float)Math.Sqrt(1f - y * y), a = i * 2.4f;
                pts.Add(c + r * new Vector3(q * (float)Math.Cos(a), y, q * (float)Math.Sin(a)));
            }
            return pts;
        }

        private static TowelMotion Motion(float half = 0.14f, float slope = 0.5f)
        {
            var m = new TowelMotion();
            Assert.IsTrue(m.Body.Measure(Pet(half, slope)));
            m.Body.MeasureHead(Head(new Vector3(0f, 0.78f, 0.33f), 0.17f));
            return m;
        }

        private static Vector3 Hand(TowelMotion m, float t) =>
            new Vector3(0.1f * (float)Math.Sin(t * 7f), 0.6f, m.Body.MinZ + m.Body.Back * (0.5f + 0.2f * (float)Math.Sin(t * 2.6f)));

        private static void Wipe(TowelMotion m, float seconds, Action<float> each = null)
        {
            for (float t = 0f; t < seconds; t += Dt)
            {
                m.Rub(Hand(m, t), 1f - t / seconds);
                Assert.IsTrue(m.Update(Dt));
                each?.Invoke(t);
            }
        }

        [Test]
        public void BodyShell_FollowsTheRealSkin()
        {
            var b = new BodyShell();
            Assert.IsFalse(b.Measure(new List<Vector3>()), "không có điểm: giữ hình cũ");
            Assert.IsTrue(b.Measure(Pet(0.14f, 0.5f, 0.03f)));
            Assert.That(b.Half, Is.EqualTo(0.14f).Within(0.01f));
            foreach (float z in new[] { -0.2f, -0.05f, 0.1f })
            {
                Assert.That(b.CenterX(z), Is.EqualTo(0.03f).Within(0.01f), "bé nghiêng sang bên thì khăn nghiêng theo");
                Assert.That(b.Point(z, 0f).Y, Is.EqualTo(0.34f + 0.5f * z + 0.14f).Within(0.02f), "đỉnh lưng");
                Assert.That(b.Normal(z, 0f).Y, Is.GreaterThan(0.75f));
                Assert.That(b.Normal(z, 0f).Z, Is.LessThan(-0.2f), "lưng dốc lên phía đầu: pháp tuyến ngả ra sau");
                Vector3 inside = b.Point(z, 0.6f, -0.03f);
                Assert.IsTrue(b.PushOut(ref inside, 0.01f, out _));
                Assert.That((inside - new Vector3(b.CenterX(z), b.CenterY(z), inside.Z)).Length(), Is.GreaterThan(b.Radius(z, 0.6f) - 0.01f));
            }
            Vector3 far = new Vector3(0.6f, 0.4f, 0f);
            Assert.IsFalse(b.PushOut(ref far, 0.01f, out _));
        }

        [Test]
        public void Folded_IsAStackOfFourSoftLayers()
        {
            MeshData m = TowelGen.Folded();
            Assert.IsTrue(m.IsValid(out string why), why);
            m.Bounds(out Vector3 min, out Vector3 max);
            Assert.That(max.Y - min.Y, Is.InRange(TowelGen.FoldHeight * 0.85f, TowelGen.FoldHeight * 1.2f));
            Assert.That(min.Y, Is.GreaterThan(-0.004f), "nằm trên cỏ");
            Assert.That(max.Z - min.Z, Is.InRange(TowelGen.FoldDepth * 0.9f, TowelGen.FoldDepth * 1.15f));
            Assert.That(max.X - min.X, Is.InRange(TowelGen.Length * 0.95f, TowelGen.Length * 1.15f));
            Assert.That(m.TriangleCount, Is.LessThan(12000));
            // đi dọc mặt vải: không đứt, không nhảy
            Vector3 last = TowelGen.FoldPoint(0f, 0.3f, out _);
            float way = 0f;
            for (int i = 1; i <= 400; i++)
            {
                Vector3 p = TowelGen.FoldPoint(i / 400f, 0.3f, out Vector3 n);
                Assert.That(n.Length(), Is.EqualTo(1f).Within(1e-3f));
                float d = Vector3.Distance(p, last);
                Assert.That(d, Is.LessThan(0.004f), "đứt chỗ u = " + i / 400f);
                way += d;
                last = p;
            }
            Assert.That(way, Is.InRange(TowelGen.Width * 0.85f, TowelGen.Width * 1.15f), "gấp lại vẫn dài bằng khăn trải ra");
        }

        [Test]
        public void Textures_TerryTilesSeamlessly_BandAndHemAreFlat()
        {
            TexData t = TowelGen.Terry(128);
            float seam = 0f, inner = 0f;
            for (int y = 0; y < 128; y++)
            {
                seam += Math.Abs(t.Get(0, y, 0) - t.Get(127, y, 0)) + Math.Abs(t.Get(y, 0, 0) - t.Get(y, 127, 0));
                inner += Math.Abs(t.Get(60, y, 0) - t.Get(61, y, 0)) + Math.Abs(t.Get(y, 60, 0) - t.Get(y, 61, 0));
            }
            Assert.That(seam, Is.LessThan(inner * 1.5f), "ghép ô không thấy đường nối");
            Assert.AreEqual(1f, TowelGen.Paint(0.5f, 0.5f).W, 1e-3f, "giữa khăn: vòng bông cao đủ");
            float mid = (TowelGen.BandFrom + TowelGen.BandTo) * 0.5f;
            Assert.AreEqual(0f, TowelGen.Paint(mid, 0.5f).W, "dải dệt phẳng");
            Assert.AreEqual(0f, TowelGen.Paint(1f - mid, 0.5f).W, "2 đầu khăn đều có dải");
            Assert.AreEqual(0f, TowelGen.Paint(0.5f, TowelGen.HemV * 0.5f).W, "viền may phẳng");
            Vector4 band = TowelGen.Paint(TowelGen.BandFrom + 0.002f, 0.5f), body = TowelGen.Paint(0.5f, 0.5f);
            Assert.That(band.X - body.X, Is.GreaterThan(0.2f), "dải kem nổi trên nền xanh");
        }

        [Test]
        public void Wiping_DrapesOnTheBack_NoSinking_NoStretching_NoExploding()
        {
            foreach (float half in new[] { 0.09f, 0.14f, 0.22f })
            {
                TowelMotion m = Motion(half);
                Wipe(m, 5f, t =>
                {
                    if (t < 0.8f) return;
                    float loose = 0f;
                    for (int i = 0; i < TowelCloth.Count; i++)
                    {
                        Vector3 p = m.Cloth.Pos[i], q = p;
                        Assert.IsFalse(float.IsNaN(p.X + p.Y + p.Z));
                        Assert.That(p.Length(), Is.LessThan(1.6f), "khăn không văng đi");
                        Assert.That(p.Y, Is.GreaterThan(0f), "không chui xuống đất");
                        if (m.Body.PushOut(ref q, 0f, out _)) Assert.That(Vector3.Distance(p, q), Is.LessThan(0.006f), "không lún vào thân");
                    }
                    for (int i = 0; i + 1 < TowelCloth.Nu; i++)
                    for (int k = 0; k < TowelCloth.Nv; k++)
                        if (Vector3.Distance(m.Cloth.Pos[TowelCloth.At(i, k)], m.Cloth.Pos[TowelCloth.At(i + 1, k)]) > 1.25f * m.Cloth.Width / (TowelCloth.Nu - 1)) loose++;
                    Assert.That(loose / TowelCloth.Count, Is.LessThan(0.12f), "vải không giãn như cao su");
                });
                // vắt qua lưng: 2 đầu buông 2 bên, thấp hơn đỉnh lưng rõ
                Vector3 a = Vector3.Zero, b = Vector3.Zero;
                for (int k = 0; k < TowelCloth.Nv; k++)
                {
                    a += m.Cloth.Pos[TowelCloth.At(0, k)] / TowelCloth.Nv;
                    b += m.Cloth.Pos[TowelCloth.At(TowelCloth.Nu - 1, k)] / TowelCloth.Nv;
                }
                Assert.That(a.X * b.X, Is.LessThan(0f), "2 đầu khăn ở 2 bên hông");
                Assert.That(Math.Max(a.Y, b.Y), Is.LessThan(m.Contact.Y - 0.3f * half));
                Assert.IsTrue(m.Sheet.Mesh.IsValid(out string why), why);
            }
        }

        [Test]
        public void Offer_ShowsTheFoldedTowel_RubUnfoldsItFromThere_HidePutsItAway()
        {
            TowelMotion m = Motion();
            Assert.IsFalse(m.Showing);
            m.Offer();
            for (int i = 0; i < 40; i++) Assert.IsFalse(m.Update(Dt), "đang gấp: chưa có vải rủ");
            Assert.AreEqual(1f, m.FoldShown);
            Assert.That(m.FoldAt.X, Is.GreaterThan(m.Body.Half + 0.3f * TowelGen.Length * m.Scale), "đặt cạnh bé, không đè lên chân");

            m.Rub(Hand(m, 0f), 1f);
            Assert.AreEqual(0f, m.FoldShown, "nhấc khăn lên thì chồng gấp biến mất ngay");
            Assert.IsTrue(m.Update(Dt));
            Vector3 mid = Vector3.Zero;
            foreach (Vector3 p in m.Cloth.Pos) mid += p / TowelCloth.Count;
            Assert.That(Vector3.Distance(mid, m.FoldAt), Is.LessThan(0.12f), "vải bắt đầu đúng ở chỗ khăn gấp");
            Wipe(m, 1f);
            mid = Vector3.Zero;
            foreach (Vector3 p in m.Cloth.Pos) mid += p / TowelCloth.Count;
            Assert.That(Math.Abs(mid.X), Is.LessThan(0.12f), "1 giây sau đã nằm trên lưng");

            m.Hide();
            int n = 0;
            while (m.Update(Dt)) Assert.That(++n, Is.LessThan(40), "nhấc lên rồi biến đi nhanh");
            Assert.IsFalse(m.Showing);

            m.Rub(Hand(m, 0f), 1f);   // ướt mưa, không có khăn gấp: khăn hiện ngay trên lưng
            Assert.IsTrue(m.Update(Dt));
            m.Offer();                // thả tay khi bé còn ngồi chờ: cất vải, khăn gấp hiện lại
            for (int i = 0; i < 90; i++) m.Update(Dt);
            Assert.IsFalse(m.Draped);
            Assert.AreEqual(1f, m.FoldShown);
        }

        [Test]
        public void Motion_IsSteadyAtLowFrameRate()
        {
            TowelMotion m = Motion();
            for (float t = 0f; t < 4f; t += 1f / 15f)   // máy yếu 15 hình / giây
            {
                m.Rub(Hand(m, t), 0.5f);
                m.Update(1f / 15f);
                foreach (Vector3 p in m.Cloth.Pos) Assert.That(p.Length(), Is.LessThan(1.6f));
            }
            m.Update(3f);   // khựng 3 giây (chuyển ứng dụng) rồi quay lại
            foreach (Vector3 p in m.Cloth.Pos) Assert.That(p.Length(), Is.LessThan(1.6f));
        }

        [Test]
        public void ShortBackBigHead_TowelStaysOffTheHead()
        {
            var m = new TowelMotion();
            m.Body.Measure(Pet(0.16f, 0.2f));
            m.Body.MeasureHead(Head(new Vector3(0f, 0.55f, 0.18f), 0.22f));   // bé sơ sinh: đầu to che gần hết lưng
            Assert.That(m.Scale, Is.LessThan(0.16f / TowelGen.BodyHalf));
            Wipe(m, 3f, t =>
            {
                if (t < 0.8f) return;
                foreach (Vector3 p in m.Cloth.Pos) Assert.That(Vector3.Distance(p, m.Body.Head), Is.GreaterThan(m.Body.HeadRadius * 0.9f));
            });
        }

        /// <summary>2/1/2027, Dat: "Khăn lau hiện tại hơi khó xem. Làm khăn trùm lên bé nhiều hơn".</summary>
        [Test]
        public void BathTowel_WrapsFromRumpToShoulders_BothSides()
        {
            foreach (float slope in new[] { 0f, 0.5f, 0.9f })   // đứng, ngồi, ngồi dốc lưng
            {
                TowelMotion m = Motion(0.14f, slope);
                float worst = 1f, rump = float.MaxValue, neck = float.MinValue, left = 0f, right = 0f;
                int frames = 0;
                Wipe(m, 4f, t =>
                {
                    if (t < 1.2f) return;
                    frames++;
                    int on = 0, all = 0;
                    for (float z = m.Body.MinZ + 0.04f; z < m.Body.MinZ + 0.9f * m.Body.Back; z += 0.04f)
                    for (float a = -1.2f; a <= 1.21f; a += 0.4f)   // lưng + 2 bên hông
                    {
                        all++;
                        Vector3 skin = m.Body.Point(z, a);
                        foreach (Vector3 p in m.Cloth.Pos)
                            if (Vector3.DistanceSquared(p, skin) < 0.0036f)
                            {
                                on++;
                                break;
                            }
                    }
                    worst = Math.Min(worst, on / (float)all);
                    foreach (Vector3 p in m.Cloth.Pos)
                    {
                        rump = Math.Min(rump, p.Z);
                        neck = Math.Max(neck, p.Z);
                        left = Math.Min(left, p.X);
                        right = Math.Max(right, p.X);
                    }
                });
                Assert.That(frames, Is.GreaterThan(0));
                Assert.That(worst, Is.GreaterThan(0.75f), "lúc nào cũng trùm gần kín lưng + hông, dốc " + slope);
                Assert.That(neck, Is.GreaterThan(m.Body.MinZ + m.Body.Back), "2 góc trước ôm qua vai, nhìn từ phía mặt bé vẫn thấy khăn");
                Assert.That(left, Is.LessThan(-0.12f));
                Assert.That(right, Is.GreaterThan(0.12f));
            }
        }

        [Test]
        public void BathTowel_StandsOutFromTheFur()
        {
            Assert.AreSame(TowelGen.Bath, TowelGen.BathFor(0.89f, 0.75f, 0.51f), "lông kem, cam: khăn xanh");
            Assert.AreSame(TowelGen.Bath, TowelGen.BathFor(0.5f, 0.5f, 0.5f));
            Assert.AreSame(TowelGen.BathSun, TowelGen.BathFor(0.43f, 0.53f, 0.68f), "lông lam khói: khăn vàng");
            Vector4 blue = TowelGen.Bath.Paint(0.5f, 0.5f), sun = TowelGen.BathSun.Paint(0.5f, 0.5f);
            Assert.That(blue.Z - blue.X, Is.GreaterThan(0.3f));
            Assert.That(sun.X - sun.Z, Is.GreaterThan(0.4f));
        }

        // ------------------------------------------------------------------ khăn ấm lúc bé ốm (27/12)

        private static TowelMotion WarmMotion()
        {
            var m = new TowelMotion(TowelGen.Warm);
            Assert.IsTrue(m.Body.Measure(Pet(0.14f, 0.5f)));
            m.Body.MeasureHead(Head(new Vector3(0f, 0.78f, 0.33f), 0.17f));
            return m;
        }

        [Test]
        public void WarmTowel_LooksDifferentFromTheBathTowel()
        {
            TowelGen.Style w = TowelGen.Warm, b = TowelGen.Bath;
            Assert.That(w.Width, Is.LessThan(b.Width * 0.9f), "khăn mặt nhỏ hơn khăn tắm");
            Assert.That(w.Damp, Is.GreaterThan(0f));
            Assert.AreEqual(0f, b.Damp);
            Vector4 warm = w.Paint(0.5f, 0.5f), bath = b.Paint(0.5f, 0.5f);
            Assert.That(warm.X - warm.Z, Is.GreaterThan(0.25f), "nền cam đào");
            Assert.That(bath.X - bath.Z, Is.LessThan(0.15f), "khăn tắm nền kem");
            Vector4 paw = w.Paint(0.17f, 0.5f), other = w.Paint(0.83f, 0.5f);
            Assert.AreEqual(0f, paw.W, "dấu chân thêu phẳng");
            Assert.AreEqual(0f, other.W, "2 đầu đều có dấu chân");
            Assert.That(warm.Y - paw.Y, Is.GreaterThan(0.15f), "dấu chân đậm hơn nền");
            TexData t = TowelGen.Design(w, 64, 32);
            Assert.AreEqual("TowelWarm", t.Name);
            Assert.AreEqual("TowelDesign", TowelGen.Design(null, 64, 32).Name);
        }

        [Test]
        public void WarmTowel_OneTapWipesTheBackThenPutsItselfAway()
        {
            TowelMotion m = WarmMotion();
            Assert.IsFalse(m.Update(Dt), "chưa chạm: không có khăn");
            m.WipeOnce();
            Assert.IsTrue(m.Showing);
            float left = 1f, right = -1f, t = 0f;
            bool lay = false;
            for (; t < 4f && m.Showing; t += Dt)
            {
                m.Update(Dt);
                if (t < 0.7f || m.AutoLeft <= 0f) continue;
                left = Math.Min(left, m.Contact.X);
                right = Math.Max(right, m.Contact.X);
                int near = 0;
                foreach (Vector3 p in m.Cloth.Pos)
                {
                    Vector3 q = p;
                    if (m.Body.PushOut(ref q, 0f, out _)) Assert.That(Vector3.Distance(p, q), Is.LessThan(0.006f), "không lún vào thân");
                    q = p;
                    if (m.Body.PushOut(ref q, 0.03f, out _)) near++;
                }
                lay |= near > TowelCloth.Count / 2;
            }
            Assert.That(t, Is.InRange(TowelMotion.AutoSeconds, TowelMotion.AutoSeconds + 0.6f), "lau xong tự cất");
            Assert.IsTrue(lay, "khăn áp vào lưng, không lơ lửng");
            Assert.That(right - left, Is.GreaterThan(0.05f), "có chà qua lại");
            m.WipeOnce();   // lần chạm sau lau lại được
            for (int i = 0; i < 30; i++) m.Update(Dt);
            Assert.IsTrue(m.Draped);
        }

        [Test]
        public void WarmTowel_TappingAgainKeepsWiping()
        {
            TowelMotion m = WarmMotion();
            for (float t = 0f; t < 3f; t += Dt)
            {
                if ((int)(t / Dt) % 40 == 0) m.WipeOnce();
                m.Update(Dt);
                if (t > 0.1f) Assert.IsTrue(m.Draped, "chạm liên tục: khăn không nháy tắt mở");
            }
        }
    }
}
