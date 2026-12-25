using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using PawAI.Economy;
using PawAI.Core;
using PawAI.Garden;

namespace PawAI.Tests
{
    /// <summary>Màn pháo hoa + thả đèn trời có điều ước (26/12): lịch bắn, đường bay của tia, góc máy (cái gì cũng phải lọt khung hình), chữ trên đèn.</summary>
    public class SkyShowTests
    {
        private static List<ShellPlan> Plan(bool big, int seed) => FireworkShow.Plan(big, ShowRules.RocketsOf(big ? ShopGood.FireworksBig : ShopGood.FireworksSmall), new Random(seed));

        /// <summary>Điểm (khung sân khấu, tính từ hộp) nằm ở đâu trên màn: x, y trong [-1, 1] là trong khung.</summary>
        private static Vector2 OnScreen(SkyPose p, Vector3 stage, float aspect)
        {
            Vector2 g = SkyStage.Spot + SkyStage.Right * stage.X + SkyStage.Away * stage.Z;
            Vector3 v = new Vector3(g.X, stage.Y, g.Y) - p.Eye;
            float yaw = p.Yaw * (float)Math.PI / 180f, pitch = p.Pitch * (float)Math.PI / 180f;
            var right = new Vector3((float)Math.Cos(yaw), 0f, -(float)Math.Sin(yaw));
            var fwd = new Vector3((float)(Math.Sin(yaw) * Math.Cos(pitch)), -(float)Math.Sin(pitch), (float)(Math.Cos(yaw) * Math.Cos(pitch)));
            Vector3 up = Vector3.Cross(fwd, right);
            float z = Vector3.Dot(v, fwd), tan = (float)Math.Tan(p.Fov * Math.PI / 360.0);
            Assert.Greater(z, 0.3f, "phải ở trước ống kính");
            return new Vector2(Vector3.Dot(v, right) / (z * tan * aspect), Vector3.Dot(v, up) / (z * tan));
        }

        [Test]
        public void Plan_RightNumberOfRockets_LastIsThePaw()
        {
            for (int seed = 0; seed < 20; seed++)
            {
                Assert.AreEqual(3, Plan(false, seed).Count);
                Assert.AreEqual(8, Plan(true, seed).Count);
                foreach (bool big in new[] { false, true })
                {
                    List<ShellPlan> p = Plan(big, seed);
                    Assert.AreEqual(ShellKind.Paw, p[p.Count - 1].Kind, "quả chốt");
                    Assert.GreaterOrEqual(p.Select(s => s.Kind).Distinct().Count(), big ? 6 : 3, "mỗi quả một kiểu");
                    for (int i = 1; i < p.Count; i++) Assert.Greater(p[i].LaunchAt, p[i - 1].LaunchAt);
                    Assert.GreaterOrEqual(p[0].LaunchAt, FireworkShow.Fuse, "máy quay kịp ngước lên");
                    Assert.LessOrEqual(FireworkShow.SecondsOf(p) + 7f, HabitService.ShowSeconds + 4f, "bé xem được tới hết");
                }
            }
            Assert.AreEqual(5, FireworkShow.Plan(true, 5, new Random(1)).Count);
            Assert.AreEqual(1, FireworkShow.Plan(false, 0, new Random(1)).Count);
        }

        // hình không lấp kín khung [-1, 1]: đỉnh thật của trái tim / dấu chân
        private static readonly float HeartTop = FireworkShow.HeartPoints().Max(v => v.Y), PawTop = FireworkShow.PawPoints().Max(v => v.Y);

        /// <summary>Lý do làm lại: pháo cũ nổ ngoài mép trên màn hình. Mọi quả phải nổ gọn trong khung, cả máy 9:16, 9:20 lẫn máy tính bảng.</summary>
        [Test]
        public void EveryBurst_IsInsideTheFrame([Values(9f / 16f, 9f / 20f, 9f / 21f, 3f / 4f)] float aspect)
        {
            SkyPose cam = SkyStage.Fireworks(0f, aspect);
            for (int seed = 0; seed < 30; seed++)
                foreach (bool big in new[] { false, true })
                    foreach (ShellPlan p in Plan(big, seed))
                    {
                        Vector2 c = OnScreen(cam, p.Burst, aspect);
                        Assert.Less(Math.Abs(c.X), 0.62f, p.Kind + " tâm nổ lệch");
                        Assert.That(c.Y, Is.InRange(-0.05f, 0.75f), p.Kind + " tâm nổ cao thấp");
                        bool whole = p.Kind != ShellKind.Willow && p.Kind != ShellKind.Palm;   // liễu, cọ là quả phụ ở 2 bên: được tràn mép
                        float r = p.Radius * (p.Kind == ShellKind.Saturn ? 0.9f : p.Kind == ShellKind.Heart ? HeartTop : p.Kind == ShellKind.Paw ? PawTop : 1f);
                        Vector2 top = OnScreen(cam, p.Burst + new Vector3(0f, r, 0f), aspect);
                        if (whole) Assert.Less(top.Y, p.Kind == ShellKind.Paw || p.Kind == ShellKind.Heart ? 0.84f : 1f, p.Kind + " bị cắt mép trên (hình trái tim, dấu chân phải nằm dưới bảng tên bé)");
                        if (whole && p.Kind == ShellKind.Paw) Assert.Less(Math.Abs(OnScreen(cam, p.Burst + new Vector3(r * 0.9f, 0f, 0f), aspect).X), 1.02f, "dấu chân bị cắt 2 bên");
                    }
        }

        [Test]
        public void BoxAndPet_StayAtTheBottomOfTheFrame([Values(9f / 16f, 9f / 20f, 3f / 4f)] float aspect)
        {
            SkyPose cam = SkyStage.Fireworks(0f, aspect);
            Vector2 box = OnScreen(cam, new Vector3(0f, 0.2f, 0f), aspect), pet = OnScreen(cam, new Vector3(SkyStage.PetSide, 0.3f, -SkyStage.PetBack), aspect);
            Assert.That(box.X, Is.InRange(-0.6f, 0f));
            Assert.That(pet.X, Is.InRange(0f, 0.7f));
            Assert.That(box.Y, Is.InRange(-0.95f, -0.4f));
            Assert.That(pet.Y, Is.InRange(-0.95f, -0.4f));
        }

        /// <summary>Chỗ đặt hộp phải là bãi trống: ngoài mọi khu, trong vườn, máy quay không chui vào khu nào.</summary>
        [Test]
        public void Stage_IsOnOpenGround()
        {
            GardenLayout l = GardenLayout.CreateDefault();
            Vector2 eye = SkyStage.Spot - SkyStage.Away * SkyStage.Back;
            foreach (Vector2 p in new[] { SkyStage.Spot, SkyStage.PetSpot, SkyStage.LanternPetSpot, eye })
            {
                Assert.That(p.X, Is.InRange(l.Min.X + 0.5f, l.Max.X - 0.5f));
                Assert.That(p.Y, Is.InRange(l.Min.Y + 0.5f, l.Max.Y - 0.5f));
                foreach (GardenZone z in l.Zones) Assert.Greater(Vector2.Distance(p, z.Center), z.Radius + 0.4f, z.Type.ToString());
                Assert.Greater(Vector2.Distance(p, GardenSpots.EggNest), 0.9f);
                Assert.Greater(Vector2.Distance(p, GardenSpots.GiftBox), 0.6f);
            }
        }

        [Test]
        public void Stars_OpenFast_ThenFall_AndShapesFaceTheViewer()
        {
            var stars = new List<ShellStar>();
            foreach (ShellKind k in Enum.GetValues(typeof(ShellKind)))
            {
                var p = new ShellPlan(k, 0f, 1f, Vector3.Zero, 3f, FireworkShow.Rose, FireworkShow.Gold);
                FireworkShow.Stars(p, Vector3.UnitX, Vector3.UnitY, new Random(4), stars);
                Assert.That(stars.Count, Is.InRange(30, 140), k.ToString());
                foreach (ShellStar s in stars)
                {
                    Assert.AreEqual(0f, FireworkShow.At(s, 3f, 0f).Length(), 1e-5f);
                    float early = FireworkShow.At(s, 3f, 0.3f).Length(), full = (s.Dir * 3f).Length();
                    Assert.Greater(early, full * 0.3f, k + ": bung nhanh");
                    Assert.LessOrEqual(s.Life, FireworkShow.LifeOf(k) + 1e-3f);
                    Assert.LessOrEqual(s.Pop, FireworkShow.LifeOf(k) - 0.1f, "lách tách xong trước khi quả tắt");
                    float a = FireworkShow.At(s, 3f, s.Life * 0.7f).Y, b = FireworkShow.At(s, 3f, s.Life).Y;
                    if (s.Dir.Y <= 0f) Assert.Less(b, a, k + ": tàn rơi xuống");
                    if (k == ShellKind.Heart || k == ShellKind.Paw) Assert.AreEqual(0f, s.Dir.Z, 1e-5f, "hình phẳng quay về người xem");
                }
            }
            Assert.AreEqual(0f, FireworkShow.Glow(1f));
            Assert.Greater(FireworkShow.Glow(0.3f), 0.9f);
        }

        /// <summary>Mỗi hình vẽ lại hết từ đầu: màn lớn không được vượt sức chứa của GlowFx (1.600 đốm, 1.200 tia).</summary>
        [Test]
        public void BigShow_FitsTheParticleBudget()
        {
            var stars = new List<ShellStar>();
            for (int seed = 0; seed < 10; seed++)
            {
                List<ShellPlan> plan = Plan(true, seed);
                for (float t = 0f; t < FireworkShow.SecondsOf(plan); t += 0.1f)
                {
                    int live = 0;
                    foreach (ShellPlan p in plan)
                    {
                        if (t < p.BurstAt || t > p.EndAt) continue;
                        FireworkShow.Stars(p, Vector3.UnitX, Vector3.UnitY, new Random(seed), stars);
                        live += stars.Count;
                    }
                    Assert.Less(live, 420, "giây " + t);
                }
            }
        }

        // ------------------------------------------------------------------ đèn trời

        [Test]
        public void Lantern_HoversToBeRead_ThenRises_AlwaysInFrame([Values(9f / 16f, 9f / 20f, 3f / 4f)] float aspect)
        {
            float read = 0f, last = 0f;
            for (float t = 0f; t < SkyStage.LanternSeconds; t += 0.05f)
            {
                Vector3 l = SkyStage.Lantern(t);
                Vector2 at = OnScreen(SkyStage.LanternShot(t, 0f, aspect), l, aspect);
                Assert.Less(Math.Abs(at.X), 0.7f, "giây " + t);
                Assert.That(at.Y, Is.InRange(-0.4f, 0.85f), "giây " + t);
                Assert.GreaterOrEqual(l.Y, last - 0.05f, "không tụt xuống");
                last = Math.Max(last, l.Y);
                if (t > SkyStage.Inflate && l.Z < 1f && l.Y < 2f) read += 0.05f;
            }
            Assert.Greater(read, 3.5f, "đủ thời gian đọc điều ước");
            Assert.Greater(SkyStage.Lantern(SkyStage.LanternSeconds).Y, 7f, "bay cao hẳn lên");
        }

        [Test]
        public void Wish_Clean_KeepsVietnamese_DropsWhatTheFontLacks()
        {
            Assert.AreEqual("Mong bé luôn khỏe", WishRules.Clean("  Mong bé\nluôn   khỏe  "));
            Assert.AreEqual("Ước mơ", WishRules.Clean("U\u031Bo\u031B\u0301c mo\u031B"), "gộp dấu rời");
            Assert.AreEqual("yêu bé", WishRules.Clean("yêu \U0001F63B bé \u2764\uFE0F"), "bỏ emoji");
            Assert.AreEqual("", WishRules.Clean(null));
            Assert.AreEqual("", WishRules.Clean("   \n "));
            Assert.LessOrEqual(WishRules.Clean(new string('m', 300)).Length, WishRules.MaxChars);
            Assert.AreEqual(WishRules.MaxChars - 3, WishRules.Left("abc"));
        }

        [TestCase("Bình an")]
        [TestCase("Mong bé Mochi luôn khỏe mạnh và cả nhà bình an")]
        [TestCase("Thượng lộ bình an, thi đỗ, khỏe mạnh, giàu to nhé!")]
        [TestCase("mmmmmmmmmmmmmmmmmmmmmmmmmmmmmmmmmmmmmmmmmmmmmmmmmm")]
        [TestCase("MONG CẢ NHÀ MÌNH LUÔN MẠNH KHỎE VÀ HẠNH PHÚC MÃI")]
        public void Wish_Layout_FitsThePaper(string raw)
        {
            string wish = WishRules.Clean(raw);
            const float tall = 0.3f / 0.29f;   // mặt giấy của ToyShowView.Lantern
            List<string> lines = WishRules.Layout(wish, tall, out float size);
            Assert.AreEqual(wish.Replace(" ", ""), string.Concat(lines).Replace(" ", ""), "không mất chữ nào");
            foreach (string l in lines) Assert.LessOrEqual(WishRules.Width(l) * size, 1.001f, l);
            Assert.LessOrEqual(lines.Count * size * WishRules.LineHeight, tall * 1.12f, lines.Count + " dòng cỡ " + size);
            Assert.GreaterOrEqual(size, WishRules.MinSize - 1e-3f);
        }

        [Test]
        public void Wish_ShortOnesAreWrittenBig_EmptyWritesNothing()
        {
            WishRules.Layout("Bình an", 1f, out float big);
            WishRules.Layout("Mong bé Mochi luôn khỏe mạnh và cả nhà bình an", 1f, out float small);
            Assert.Greater(big, small);
            Assert.IsEmpty(WishRules.Layout("", 1f, out _));
            Assert.AreEqual(WishRules.Width("a"), WishRules.Width("ậ"), 1e-4f, "dấu không làm chữ rộng thêm");
            Assert.AreEqual(WishRules.Width("d"), WishRules.Width("đ"), 0.01f);
        }
    }
}
