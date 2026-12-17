using System;
using System.Numerics;
using NUnit.Framework;
using PawAI.Garden;

namespace PawAI.Tests
{
    /// <summary>Cảnh mở đầu khi vừa mở game (17/12): toàn cảnh vườn rồi lướt chậm về bé.</summary>
    public class CameraIntroTests
    {
        private static readonly Vector2 Min = new Vector2(-10f, -13f), Max = new Vector2(10f, 14f);   // vườn mặc định

        /// <summary>Điểm đất (x, z) chiếu lên màn hình: trả (ngang, dọc) trong [-1, 1] nếu nằm trong khung.</summary>
        private static Vector2 Project(Vector2 ground, Vector2 center, float d, float vfov, float aspect, float yaw, float pitch)
        {
            Quaternion rot = Quaternion.CreateFromYawPitchRoll(yaw * (float)Math.PI / 180f, pitch * (float)Math.PI / 180f, 0f);
            Vector3 fwd = Vector3.Transform(Vector3.UnitZ, rot), right = Vector3.Transform(Vector3.UnitX, rot), up = Vector3.Transform(Vector3.UnitY, rot);
            Vector3 cam = new Vector3(center.X, 0f, center.Y) - fwd * d;
            Vector3 v = new Vector3(ground.X, 0f, ground.Y) - cam;
            float z = Vector3.Dot(v, fwd);
            float tanV = (float)Math.Tan(vfov * 0.5f * Math.PI / 180.0);
            return new Vector2(Vector3.Dot(v, right) / (z * tanV * aspect), Vector3.Dot(v, up) / (z * tanV));
        }

        [Test]
        public void Overview_SeesWholeGarden_OnPhoneAndTablet()
        {
            Vector2 c = (Min + Max) * 0.5f;
            foreach (float aspect in new[] { 0.46f, 0.5625f, 0.75f, 1.78f })
            foreach (float yaw in new[] { 0f, 35f, -120f })
            {
                float d = CameraIntro.FrameDistance(Min, Max, 40f, aspect, yaw, CameraIntro.Pitch);
                Assert.That(d, Is.GreaterThan(20f), "xa hơn góc quen xa nhất (20 m): thật sự là toàn cảnh");
                Assert.That(d, Is.InRange(CameraIntro.MinDistance, CameraIntro.MaxDistance));
                float share = aspect < 1f ? 0.85f : 1f;   // màn dọc: cắt bớt 2 mép trái phải
                float hx = (Max.X - Min.X) * 0.5f * share;
                if (d >= CameraIntro.MaxDistance - 0.01f) continue;
                if (Math.Abs(yaw) > 0.1f) continue;   // góc xoay: mép cắt nghiêng, chỉ kiểm tra khung thẳng
                foreach (var g in new[] { new Vector2(c.X - hx, Min.Y), new Vector2(c.X + hx, Min.Y), new Vector2(c.X - hx, Max.Y), new Vector2(c.X + hx, Max.Y) })
                {
                    Vector2 s = Project(g, c, d, 40f, aspect, yaw, CameraIntro.Pitch);
                    Assert.That(Math.Abs(s.X), Is.LessThanOrEqualTo(1.0f), $"aspect {aspect}: góc vườn {g} lọt khung ngang");
                    Assert.That(Math.Abs(s.Y), Is.LessThanOrEqualTo(1.0f), $"aspect {aspect}: góc vườn {g} lọt khung dọc");
                }
            }
        }

        [Test]
        public void Overview_FillsTheScreen_NotTinyInTheDistance()
        {
            Vector2 c = (Min + Max) * 0.5f;
            foreach (float aspect in new[] { 0.46f, 1.78f })
            {
                float d = CameraIntro.FrameDistance(Min, Max, 40f, aspect, 0f, CameraIntro.Pitch);
                float hx = (Max.X - Min.X) * 0.5f * (aspect < 1f ? 0.85f : 1f);
                float fill = 0f;
                foreach (var g in new[] { new Vector2(c.X - hx, Min.Y), new Vector2(c.X + hx, Min.Y), new Vector2(c.X - hx, Max.Y), new Vector2(c.X + hx, Max.Y) })
                {
                    Vector2 sp = Project(g, c, d, 40f, aspect, 0f, CameraIntro.Pitch);
                    fill = Math.Max(fill, Math.Max(Math.Abs(sp.X), Math.Abs(sp.Y)));
                }
                Assert.That(fill, Is.InRange(0.85f, 1f), $"aspect {aspect}: vườn chạm gần mép khung (d = {d:F1} m)");
            }
            Assert.That(CameraIntro.FrameDistance(Min, Max, 40f, 0.46f, 0f, CameraIntro.Pitch),
                Is.GreaterThan(CameraIntro.FrameDistance(Min, Max, 40f, 1.78f, 0f, CameraIntro.Pitch)), "màn dọc hẹp phải lùi xa hơn màn ngang");
        }

        [Test]
        public void Glide_HoldsOverview_ThenEndsExactlyOnTheFamiliarView()
        {
            const float yaw0 = 352f, pitch0 = 58f, dist0 = 48f, yaw1 = 0f, pitch1 = 50f, dist1 = 12.5f;
            float hold = CameraIntro.HoldSeconds, glide = CameraIntro.GlideSeconds;
            IntroPose start = CameraIntro.Pose(0f, hold, glide, yaw0, pitch0, dist0, yaw1, pitch1, dist1);
            Assert.That(start.Distance, Is.EqualTo(dist0).Within(1e-3f));
            Assert.That(start.Pitch, Is.EqualTo(pitch0).Within(1e-3f));
            Assert.That(start.FocusK, Is.EqualTo(0f).Within(1e-4f));
            Assert.That(start.Done, Is.False);

            IntroPose held = CameraIntro.Pose(hold, hold, glide, yaw0, pitch0, dist0, yaw1, pitch1, dist1);
            Assert.That(held.Distance, Is.EqualTo(dist0).Within(1e-3f), "lúc ngắm toàn cảnh: chưa zoom");
            Assert.That(held.FocusK, Is.EqualTo(0f).Within(1e-4f));
            float turned = held.Yaw - yaw0;
            Assert.That(turned, Is.InRange(0.3f, 2f), "lúc ngắm: xoay rất nhẹ, có chuyển động");

            IntroPose end = CameraIntro.Pose(hold + glide, hold, glide, yaw0, pitch0, dist0, yaw1, pitch1, dist1);
            Assert.That(end.Done, Is.True);
            Assert.That(end.Distance, Is.EqualTo(dist1).Within(1e-3f));
            Assert.That(end.Pitch, Is.EqualTo(pitch1).Within(1e-3f));
            Assert.That(Math.Min(end.Yaw, 360f - end.Yaw), Is.LessThan(1e-3f));
            Assert.That(end.FocusK, Is.EqualTo(1f).Within(1e-4f));
        }

        [Test]
        public void Glide_IsSlowAndSmooth_ZoomFeelsEven_TakesTheShortWayRound()
        {
            const float yaw0 = 352f, dist0 = 48f, dist1 = 12.5f;
            float hold = CameraIntro.HoldSeconds, glide = CameraIntro.GlideSeconds;
            Assert.That(glide, Is.GreaterThanOrEqualTo(4f), "zoom từ từ, không vụt");
            IntroPose prev = CameraIntro.Pose(0f, hold, glide, yaw0, 58f, dist0, 0f, 50f, dist1);
            float maxRatio = 0f, maxYawStep = 0f;
            for (int i = 1; i <= (int)((hold + glide) * 60f) + 2; i++)
            {
                IntroPose p = CameraIntro.Pose(i / 60f, hold, glide, yaw0, 58f, dist0, 0f, 50f, dist1);
                Assert.That(p.Distance, Is.LessThanOrEqualTo(prev.Distance + 1e-4f), "chỉ tiến lại gần, không giật lùi");
                Assert.That(p.FocusK, Is.GreaterThanOrEqualTo(prev.FocusK - 1e-5f));
                maxRatio = Math.Max(maxRatio, prev.Distance / p.Distance);
                float dy = Math.Abs(p.Yaw - prev.Yaw);
                maxYawStep = Math.Max(maxYawStep, Math.Min(dy, 360f - dy));
                prev = p;
            }
            Assert.That(maxRatio, Is.LessThan(1.02f), "mỗi khung hình zoom vào không quá 2%: êm, đều");
            Assert.That(maxYawStep, Is.LessThan(0.2f), "xoay về 8° theo đường ngắn (qua 360), không vòng cả vườn");

            IntroPose mid = CameraIntro.Pose(hold + glide * 0.5f, hold, glide, yaw0, 58f, dist0, 0f, 50f, dist1);
            float geo = (float)Math.Sqrt(dist0 * dist1);
            Assert.That(mid.Distance, Is.EqualTo(geo).Within(geo * 0.05f), "giữa đường: khoảng cách giữa theo cấp số nhân (zoom cảm giác đều)");
        }

        [Test]
        public void Hurry_FinishesQuickly_FromWhereverTheCameraIs()
        {
            IntroPose p = CameraIntro.Pose(CameraIntro.HurrySeconds, 0f, CameraIntro.HurrySeconds, 10f, 55f, 30f, 0f, 50f, 12.5f);
            Assert.That(p.Done, Is.True);
            Assert.That(p.Distance, Is.EqualTo(12.5f).Within(1e-3f));
            Assert.That(CameraIntro.HurrySeconds, Is.LessThanOrEqualTo(1.2f));
            IntroPose first = CameraIntro.Pose(1f / 60f, 0f, CameraIntro.HurrySeconds, 10f, 55f, 30f, 0f, 50f, 12.5f);
            Assert.That(first.Distance, Is.EqualTo(30f).Within(0.2f), "bắt đầu lướt nhanh từ đúng chỗ camera đang đứng, không nhảy");
        }
    }
}
