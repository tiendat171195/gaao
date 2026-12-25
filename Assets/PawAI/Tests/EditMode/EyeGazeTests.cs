using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using NUnit.Framework;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Ánh nhìn của mắt vẽ bằng shader (26/12, Dat: "mắt vẫn hơi vô hồn").</summary>
    public class EyeGazeTests
    {
        private const float Dt = 1f / 60f;

        private static Vector3 Dir(float yaw, float pitch, float far = 2f)
        {
            float y = yaw * MotionMath.Deg, p = pitch * MotionMath.Deg;
            return new Vector3(MathF.Sin(y) * MathF.Cos(p), MathF.Sin(p), MathF.Cos(y) * MathF.Cos(p)) * far;
        }

        private static void Run(EyeGaze g, float seconds, Action<EyeGaze> each = null)
        {
            for (float t = 0f; t < seconds; t += Dt)
            {
                g.Step(Dt);
                each?.Invoke(g);
            }
        }

        [Test]
        public void BothEyesPointAtTheTarget()
        {
            var g = new EyeGaze(1) { Target = Dir(18f, 10f) };
            Run(g, 1f);
            Assert.That(g.Yaw, Is.EqualTo(18f).Within(2.5f));
            Assert.That(g.Pitch, Is.EqualTo(10f).Within(2.5f));
            // nhìn sang phải (+X): mắt phải ngả ra thái dương, mắt trái ngả vào mũi — cùng 1 hướng trên mặt
            Assert.Greater(g.Offset(1).X, 0.03f);
            Assert.Less(g.Offset(0).X, -0.1f);
            Assert.Greater(g.Offset(0).Y, 0.03f);
            Assert.AreEqual(g.Offset(0).Y, g.Offset(1).Y, 1e-5f);
        }

        [Test]
        public void NearThings_BringTheEyesTogether()
        {
            Vector2 far = EyeGaze.Offset(0, 0f, 0f, 0f), near = EyeGaze.Offset(0, 0f, 0f, 1f);
            Assert.Less(near.X, far.X, "gần thì 2 con ngươi chụm vào mũi");
            Assert.AreEqual(near.X, EyeGaze.Offset(1, 0f, 0f, 1f).X, 1e-6f, "nhìn thẳng thì 2 mắt đối xứng");
        }

        [Test]
        public void EyesJump_ThenHoldTheSpot_WhileTheHeadCatchesUp()
        {
            var g = new EyeGaze(3) { Target = Dir(0f, 0f) };
            Run(g, 0.5f);
            g.Target = Dir(24f, 0f);
            int frames = 0;
            while (g.Yaw < 20f && frames < 60)
            {
                g.Step(Dt);
                frames++;
            }
            TestContext.Out.WriteLine("đảo mắt 24° trong " + frames * Dt * 1000f + " ms");
            Assert.Less(frames, 12, "mắt phóng tới trong chưa đầy 0,2 giây, đầu mới quay theo sau");
            for (int i = 0; i <= 60; i++)   // đầu quay dần tới nơi: mắt vẫn giữ điểm nhìn, về lại giữa hốc
            {
                g.Head = MotionMath.Euler(0f, 24f * i / 60f, 0f);
                g.Step(Dt);
                Assert.That(g.Yaw + 24f * i / 60f, Is.EqualTo(24f).Within(4f));
            }
            Assert.Less(Math.Abs(g.Yaw), 3f);
        }

        [Test]
        public void NeverFrozen_NeverRollsOutOfTheSocket()
        {
            var g = new EyeGaze(5) { Owner = Dir(5f, 12f) };
            var seen = new List<float>();
            float still = 0f, longest = 0f, was = 0f, owner = 0f, n = 0f;
            Run(g, 60f, e =>
            {
                Assert.LessOrEqual(Math.Abs(e.Yaw), EyeGaze.MaxYaw + 1e-3f);
                Assert.That(e.Pitch, Is.InRange(-EyeGaze.MaxDown - 1e-3f, EyeGaze.MaxUp + 1e-3f));
                still = Math.Abs(e.Yaw - was) < 0.02f ? still + Dt : 0f;
                longest = Math.Max(longest, still);
                was = e.Yaw;
                seen.Add(e.Yaw);
                if (e.AtOwner) owner++;
                n++;
            });
            TestContext.Out.WriteLine($"đứng im lâu nhất {longest:F2} giây, nhìn bạn {100f * owner / n:F0}% thời gian, ngang {seen.Min():F0}..{seen.Max():F0}°");
            Assert.Less(longest, 1.4f, "mắt đứng im quá lâu");
            Assert.That(owner / n, Is.InRange(0.25f, 0.85f), "rảnh thì hay nhìn bạn, nhưng không nhìn chằm chằm");
            Assert.Greater(seen.Max() - seen.Min(), 12f);
        }

        [Test]
        public void PupilsFollowTheLight()
        {
            var day = new EyeGaze(7) { Light = 1f, Target = Dir(0f, 0f) };
            var night = new EyeGaze(7) { Light = 0f, Target = Dir(0f, 0f) };
            Run(day, 3f);
            Run(night, 3f);
            Assert.Greater(night.Pupil, day.Pupil * 1.35f);
        }

        [Test]
        public void HappyEyesSmile_AlertEyesOpen()
        {
            var calm = new EyeGaze(9) { Target = Dir(0f, 0f) };
            var happy = new EyeGaze(9) { Target = Dir(0f, 0f), Happy = 1f };
            var alert = new EyeGaze(9) { Target = Dir(0f, 0f), Alert = 1f };
            var tired = new EyeGaze(9) { Target = Dir(0f, 0f), Tired = 1f };
            foreach (EyeGaze g in new[] { calm, happy, alert, tired }) Run(g, 2f);
            Assert.Greater(happy.LowerLid, calm.LowerLid + 0.2f, "vui thì mí dưới đẩy lên");
            Assert.Less(alert.UpperLid, calm.UpperLid);
            Assert.Greater(tired.UpperLid, calm.UpperLid + 0.1f);
        }

        [Test]
        public void BadNumbers_StayOut([Values(float.NaN, float.PositiveInfinity)] float bad)
        {
            var g = new EyeGaze(11) { Target = new Vector3(bad, 0f, 1f), Owner = new Vector3(0f, bad, 0f), Head = new Quaternion(bad, 0f, 0f, 1f) };
            Run(g, 1f);
            g.Target = Vector3.Zero;
            g.Step(bad);
            g.Step(Dt);
            foreach (float v in new[] { g.Yaw, g.Pitch, g.Near, g.Pupil, g.UpperLid, g.LowerLid, g.Offset(0).X, g.Offset(1).Y }) Assert.IsTrue(float.IsFinite(v));
        }
    }
}
