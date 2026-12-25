using System;
using System.Collections.Generic;
using System.Numerics;
using NUnit.Framework;
using PawAI.Core;
using PawAI.Garden;
using PawAI.Garden.Scenery;

namespace PawAI.Tests
{
    /// <summary>Vườn rau dễ chạm, giỏ quả, mặt cát sống (Dat 24/12).</summary>
    public class GardenPatchTests
    {
        // ------------------------------------------------------------------ chạm luống

        [Test]
        public void Rows_FarEnoughApart_EveryPointBetweenThemPicksTheNearest()
        {
            GardenLayout l = GardenLayout.CreateDefault();
            Assert.AreEqual(3, l.FarmPlots.Count);
            for (int i = 1; i < 3; i++) Assert.GreaterOrEqual(l.FarmPlots[i].Y - l.FarmPlots[i - 1].Y, 1.2f, "luống cách nhau đủ để ngón tay không trúng nhầm");
            for (int i = 0; i < 3; i++)
                foreach (float dx in new[] { -1.6f, 0f, 1.6f })
                    foreach (float dz in new[] { -0.35f, 0f, 0.35f, 0.6f })
                        Assert.AreEqual(i, l.FarmRowAt(l.FarmPlots[i] + new Vector2(dx, dz)), "luống " + i + " lệch " + dx + ", " + dz);
            for (float z = l.FarmPlots[0].Y; z <= l.FarmPlots[2].Y; z += 0.05f)
                Assert.GreaterOrEqual(l.FarmRowAt(new Vector2(l.FarmPlots[0].X, z)), 0, "không có khe chết giữa 2 luống");
            Assert.AreEqual(-1, l.FarmRowAt(l.FarmPlots[0] + new Vector2(2.4f, 0f)), "ra ngoài đầu luống");
            Assert.AreEqual(-1, l.FarmRowAt(l.FarmPlots[0] + new Vector2(0f, -1.2f)), "bãi cỏ phía trước");
            Assert.AreEqual(-1, l.FarmRowAt(GardenSpots.LitterBox), "góc cát không bị luống rau giành chạm");
        }

        [Test]
        public void PlantsTaps_FromGardenCamera_HitTheirOwnRow()
        {
            // nhìn chếch 50° xuống: chạm vào thân cây cao h thì tia chạm đất lùi ra sau h / tan 50°
            GardenLayout l = GardenLayout.CreateDefault();
            for (int i = 0; i < 3; i++)
                foreach (float h in new[] { 0.1f, 0.25f, 0.4f, 0.55f })
                    Assert.AreEqual(i, l.FarmRowAt(l.FarmPlots[i] + new Vector2(0.3f, h / (float)Math.Tan(50 * Math.PI / 180))), "luống " + i + ", chạm cây ở độ cao " + h);
        }

        // ------------------------------------------------------------------ giỏ quả

        [Test]
        public void Basket_FruitStaysInside_PilesUp()
        {
            Assert.AreEqual(0, BasketPile.Arrange(new[] { 0, 0, 0, 0 }).Count);
            foreach (int[] counts in new[] { new[] { 3, 0, 0, 0 }, new[] { 0, 0, 0, 2 }, new[] { 5, 6, 4, 0 }, new[] { 20, 20, 20, 20 } })
            {
                List<BasketFruit> pile = BasketPile.Arrange(counts);
                Assert.Greater(pile.Count, 0);
                Assert.LessOrEqual(pile.Count, BasketPile.MaxShown);
                float top = 0f;
                foreach (BasketFruit f in pile)
                {
                    float r = BasketPile.Radius(f.Kind), d = new Vector2(f.At.X, f.At.Z).Length();
                    Assert.LessOrEqual(d + r, BasketPile.Inner + 1e-3f, "quả không xuyên thành giỏ");
                    Assert.GreaterOrEqual(f.At.Y, BasketPile.Floor, "không lòi dưới đáy");
                    Assert.LessOrEqual(f.At.Y, BasketPile.Top + 1e-3f);
                    top = Math.Max(top, f.At.Y + r);
                }
                if (counts[0] == 20) Assert.Greater(top, BasketPile.Mouth, "giỏ đầy: quả vun trên miệng giỏ");
            }
            List<BasketFruit> a = BasketPile.Arrange(new[] { 4, 4, 0, 1 }), b = BasketPile.Arrange(new[] { 4, 4, 0, 1 });
            for (int i = 0; i < a.Count; i++) Assert.AreEqual(a[i].At, b[i].At, "mở lại vườn vẫn xếp y như cũ");
        }

        // ------------------------------------------------------------------ 1 chỗ cho ăn (25/12)

        [Test]
        public void Basket_StandsByTheTray_ClearOfHouseAndBeds()
        {
            GardenLayout l = GardenLayout.CreateDefault();
            GardenZone hut = l.Get(ZoneType.FoodHut);
            Vector2 tray = GardenSpots.FoodTray(hut);
            float gap = Vector2.Distance(l.FarmBasket, tray) - 0.55f - 0.3f;
            Assert.That(gap, Is.InRange(0.02f, 0.25f), "giỏ quả đứng sát khay ăn, không đè lên khay");
            Assert.Greater(l.FarmBasket.X - 0.3f, hut.Center.X + 1.68f - 0.08f, "không lún vào vách nhà");
            float dx = Math.Max(0f, l.FarmPlots[0].X - GardenLayout.FarmHalfRow - 0.12f - l.FarmBasket.X), dz = Math.Max(0f, l.FarmPlots[0].Y - 0.4f - l.FarmBasket.Y);
            Assert.Greater(Math.Sqrt(dx * dx + dz * dz), 0.3, "không đè lên luống rau");
            Assert.AreEqual(-1, l.FarmRowAt(l.FarmBasket), "chạm đất cạnh giỏ không thành chạm luống");
            foreach (DressingSpot d in GardenSpots.Dressing)
            {
                Assert.IsFalse(d.Contains(l.FarmBasket, 0.3f), d.Slot + " đè lên giỏ quả");
                Assert.IsFalse(d.Contains(tray, 0.55f), d.Slot + " đè lên khay ăn");
            }
            Assert.IsTrue(l.UnderFeeding(tray) && l.UnderFeeding(l.FarmBasket));
            Assert.IsFalse(l.UnderFeeding(hut.UsePoint), "chỗ bé đứng ăn vẫn có cỏ");
        }

        [Test]
        public void EveryDish_FitsInsideTheTrayRim()
        {
            // Dat 25/12: "cho ăn có thể bị lỗi UI phần dĩa trên khay" — đĩa rộng 0,5 m đặt lệch cứng 0,22 m thì thò qua vành
            float inner = PropCatalog.Get("FoodTray").Size.X * 0.5f * 0.9f;
            foreach (string dish in new[] { "Prop_FoodBowl", "Prop_FoodPlate", "Prop_MilkSaucer" })
            {
                float r = PropCatalog.Get(dish).Size.X * 0.5f;
                Assert.Greater(inner - r - 0.015f, 0.2f, dish + ": còn chỗ xê về phía bé mà vẫn lọt trong vành");
            }
        }

        // ------------------------------------------------------------------ mặt cát

        private static readonly Vector2 Spot = new Vector2(0.26f, -0.38f);

        [Test]
        public void Sand_DiggingMakesAHole_CoveringFillsItBack()
        {
            var s = new SandBed();
            float rest = s.Height(Spot);
            for (int i = 0; i < 6; i++) s.Scoop(Spot, new Vector2(0f, 1f));
            float hole = s.Relief(Spot);
            Assert.Less(hole, -0.03f, "6 nhát cào: hố sâu hơn 3 cm");
            Assert.GreaterOrEqual(hole, -SandBed.MaxDig - 1e-4f);
            Assert.Greater(s.Relief(Spot + new Vector2(0f, 0.2f)), 0.01f, "cát bới lên thành gờ phía sau");
            for (int i = 0; i < 7; i++) s.Fill(Spot, 0.012f, 1.25f);
            Assert.Greater(s.Relief(Spot), -0.006f, "lấp xong: hết hố");
            Assert.AreEqual(rest, s.Height(Spot), 0.025f);
            for (int i = 0; i < 9; i++) s.Fill(Spot, 0.035f, 1.25f);
            Assert.Greater(s.Relief(Spot), 0.02f, "vùi xong đi vệ sinh: thành ụ");
        }

        [Test]
        public void Sand_RakeFlattens_ResetShowsLumps_StepsStayShallow()
        {
            var s = new SandBed();
            s.Reset(3);
            for (int k = 0; k < SandBed.MaxLumps; k++)
            {
                Assert.IsTrue(s.Contains(SandBed.LumpSpot(k), 0.1f), "ụ nằm trong bãi");
                if (k < 3) Assert.Greater(s.Relief(SandBed.LumpSpot(k)), 0.02f, "ụ " + k);
            }
            int v = s.Version;
            s.Rake(-SandBed.HalfX, 0f);
            Assert.Greater(s.Version, v);
            Assert.AreEqual(0f, s.Relief(SandBed.LumpSpot(0) * new Vector2(-1f, 1f)), 1e-5f, "nửa trái đã cào phẳng");
            s.Rake(-SandBed.HalfX, SandBed.HalfX);
            for (int k = 0; k < 3; k++) Assert.AreEqual(0f, s.Relief(SandBed.LumpSpot(k)), 1e-5f);
            for (int i = 0; i < 40; i++) s.Press(Spot);
            Assert.Greater(s.Relief(Spot), -0.02f, "giẫm mãi 1 chỗ cũng không thành hố");
        }

        [Test]
        public void Sand_WindSmoothsScratches_KeepsBuriedLumps()
        {
            var s = new SandBed();
            s.Reset(1);
            for (int i = 0; i < 6; i++) s.Scoop(new Vector2(-0.3f, -0.55f), new Vector2(0f, 1f));
            float lump = s.Relief(SandBed.LumpSpot(0));
            int n = 0;
            while (s.Settle(0.07f, 1) && n < 500) n++;
            Assert.Less(n, 500, "phẳng rồi thì thôi, không vẽ lại mãi");
            Assert.AreEqual(0f, s.Relief(new Vector2(-0.3f, -0.55f)), 1e-3f, "vệt cào mờ hẳn");
            Assert.AreEqual(lump, s.Relief(SandBed.LumpSpot(0)), 1e-6f, "ụ bé vùi vẫn còn chờ bạn cào");
        }

        [Test]
        public void Sand_MeshIsValid_SinksUnderGrassAtTheRim()
        {
            var s = new SandBed();
            int[] t = s.Triangles();
            Assert.Greater(t.Length, 3000);
            Assert.Less(s.Pos.Length, 65000, "chỉ số 16 bit");
            foreach (int i in t) Assert.IsTrue(i >= 0 && i < s.Pos.Length);
            for (int i = 0; i < t.Length; i += 3)
            {
                Vector3 a = s.Pos[t[i]], b = s.Pos[t[i + 1]], c = s.Pos[t[i + 2]];
                Assert.Greater(Vector3.Cross(b - a, c - a).Y, 0f, "mặt cát quay lên trên (Unity: kim đồng hồ nhìn từ trên)");
            }
            foreach (Vector3 n in s.Nrm) Assert.Greater(n.Y, 0.3f);
            for (float a = 0f; a < 6.28f; a += 0.2f)
            {
                float r = SandBed.RimRadius(a) + 0.05f;
                var p = new Vector2((float)Math.Cos(a) * r, (float)Math.Sin(a) * r * 0.92f);
                Assert.Less(s.Height(p), 0f, "mép bãi chìm dưới cỏ, không thấy cạnh tấm");
            }
        }
    }
}
