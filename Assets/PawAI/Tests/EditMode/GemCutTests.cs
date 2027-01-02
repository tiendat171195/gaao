using System;
using NUnit.Framework;
using PawAI.Garden;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Đá chọn hệ mài 3D (GDD G89): khối kín, xoay góc nào cũng vẽ được, có lúc lóe sáng, không quá nặng.</summary>
    public class GemCutTests
    {
        private static readonly AdultForm[] Forms = { AdultForm.Fire, AdultForm.Water, AdultForm.Light, AdultForm.Steel, AdultForm.Shadow };

        [TestCaseSource(nameof(Forms))]
        public void Gem_is_a_closed_solid_facing_out(AdultForm f)
        {
            GemCut c = GemCut.Of(f);
            Assert.That(c.Closed, Is.True, "hở cạnh là viên đá lòi lỗ khi xoay");
            Assert.That(c.Volume, Is.GreaterThan(0.2f), "mặt đá phải quay ra ngoài");
            Assert.That(GemCut.Of(f), Is.SameAs(c), "mỗi hệ chỉ dựng khối 1 lần");
        }

        [TestCaseSource(nameof(Forms))]
        public void Every_angle_draws_within_budget_and_some_flash(AdultForm f)
        {
            GemCut c = GemCut.Of(f);
            int flashes = 0, calm = 0;
            for (int i = 0; i < 180; i++)
            {
                float t = i * GemMotion.Turn / 180f;
                c.Build(GemMotion.Yaw(t), GemMotion.Tilt(t), 0.02f);
                Assert.That(c.Verts.Count, Is.InRange(60, 1400));
                Assert.That(c.Tris.Count % 3, Is.Zero);
                foreach (int k in c.Tris) Assert.That(k, Is.InRange(0, c.Verts.Count - 1));
                foreach (GemVert v in c.Verts)
                {
                    Assert.That(Math.Abs(v.X) + Math.Abs(v.Y), Is.LessThan(2.2f));   // NaN cũng trượt
                    Assert.That(v.R + v.G + v.B + v.A, Is.InRange(0f, 4f));
                }
                if (c.Flashes.Count > 0) flashes++;
                else calm++;
            }
            Assert.That(flashes, Is.GreaterThan(18), "phải có lúc lóe sáng");
            Assert.That(calm, Is.GreaterThan(9), "lóe suốt thì không còn lấp lánh");
        }

        [Test]
        public void Cat_eye_gem_is_closed_and_the_eye_always_looks_out()
        {
            GemCut c = GemCut.CatEye;
            Assert.That(c.Closed, Is.True);
            Assert.That(c.Volume, Is.GreaterThan(0.2f));
            for (int i = 0; i < 120; i++)
            {
                float yaw = GemMotion.Sway(i * 0.1f);
                Assert.That(Math.Abs(yaw), Is.LessThan(0.8f), "chỉ nghiêng, không quay lưng");
                c.Build(yaw, GemMotion.Tilt(i * 0.1f), 0.02f);
                int dark = 0;
                foreach (GemVert v in c.Verts)
                {
                    Assert.That(Math.Abs(v.X) + Math.Abs(v.Y), Is.LessThan(2.2f));
                    if (v.A > 0.99f && v.R < 0.04f && v.G < 0.16f && v.B < 0.14f) dark++;
                }
                Assert.That(dark, Is.EqualTo(26), "con ngươi vẽ đúng 1 lần, ở phía nhìn ra");
                foreach (int k in c.Tris) Assert.That(k, Is.InRange(0, c.Verts.Count - 1));
            }
        }

        [Test]
        public void Spin_never_goes_back_and_lingers_on_the_face()
        {
            float last = GemMotion.Yaw(0f);
            int face = 0, edge = 0;
            for (int i = 1; i <= 3000; i++)
            {
                float y = GemMotion.Yaw(i * 0.005f);
                Assert.That(y, Is.GreaterThan(last));
                last = y;
                if (i * 0.005f < GemMotion.Entrance) continue;
                if (Math.Abs(Math.Cos(y)) > 0.707) face++;
                else edge++;
            }
            Assert.That(face, Is.GreaterThan(edge * 2), "phần lớn thời gian nhìn ra dáng viên đá");
            Assert.That(GemMotion.Grow(0f), Is.EqualTo(0f).Within(1e-4f));
            Assert.That(GemMotion.Grow(5f), Is.EqualTo(1f).Within(1e-4f));
        }
    }
}
