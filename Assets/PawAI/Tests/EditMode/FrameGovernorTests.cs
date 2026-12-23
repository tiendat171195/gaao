using System;
using NUnit.Framework;
using PawAI.Core;

namespace PawAI.Tests
{
    /// <summary>Canh khung hình (23/12): máy chậm thật thì hạ nấc, khựng thoáng qua thì không, hạ vô ích thì trả lại.</summary>
    public sealed class FrameGovernorTests
    {
        /// <summary>Chạy `seconds` giây với tốc độ máy tùy nấc; trả về số lần đổi nấc.</summary>
        private static int Run(FrameGovernor g, float seconds, Func<int, float> fps)
        {
            int changes = 0;
            for (float t = 0f; t < seconds;)
            {
                float dt = 1f / fps(g.Level);
                t += dt;
                if (g.Step(dt)) changes++;
            }
            return changes;
        }

        [Test]
        public void FastPhone_KeepsFullDetail()
        {
            var g = new FrameGovernor();
            Assert.AreEqual(0, Run(g, 300f, _ => 58f));
            Assert.AreEqual(0, Run(g, 300f, _ => 45f), "trên ngưỡng thì giữ nét");
            Assert.AreEqual(0, g.Level);
        }

        [Test]
        public void SlowGpu_StepsDownUntilSmooth()
        {
            var g = new FrameGovernor();
            Assert.AreEqual(1, Run(g, 25f, l => l == 0 ? 36f : 46f));
            Assert.AreEqual(1, g.Level, "nấc 1 đã đủ mượt thì dừng");
            Assert.AreEqual(0, Run(g, 300f, l => 46f));

            var weak = new FrameGovernor();
            Assert.AreEqual(2, Run(weak, 60f, l => l == 0 ? 25f : l == 1 ? 31f : 37f));
            Assert.AreEqual(FrameGovernor.MaxLevel, weak.Level);
            Assert.AreEqual(0, Run(weak, 300f, _ => 20f), "hết nấc thì thôi");
        }

        [Test]
        public void FirstStep_WaitsForSustainedSlowness()
        {
            var g = new FrameGovernor();
            Run(g, 10f, _ => 60f);
            Assert.AreEqual(0, Run(g, 5f, _ => 30f), "chậm 5 giây (nạp, lưu, bộ não đang nghĩ) chưa hạ");
            Assert.AreEqual(0, Run(g, 30f, _ => 60f));
            Assert.AreEqual(1, Run(g, 14f, l => l == 0 ? 30f : 50f), "chậm hẳn thì hạ trong vòng 14 giây");
        }

        [Test]
        public void PhoneLockedAt30_GetsItsDetailBack()
        {
            var g = new FrameGovernor();
            Assert.AreEqual(2, Run(g, 600f, _ => 30f), "hạ 1 lần, không nhanh hơn nên trả lại, rồi thôi");
            Assert.AreEqual(0, g.Level);
        }

        [Test]
        public void LoadingHitches_AreNotSlowness()
        {
            var g = new FrameGovernor();
            for (int i = 0; i < 200; i++)
            {
                Assert.IsFalse(g.Step(0.6f));
                Assert.IsFalse(g.Step(1f / 60f));
            }
            Assert.AreEqual(0, g.Level);
            // vừa hạ nấc thì sang cảnh khác nặng hơn: không so nhầm rồi trả lại nét
            var h = new FrameGovernor();
            for (int i = 0; h.Level == 0 && i < 2000; i++) h.Step(1f / 30f);
            Assert.AreEqual(1, h.Level);
            h.Step(1.5f);
            Assert.AreEqual(0, Run(h, 7f, _ => 29f));
            Assert.AreEqual(1, h.Level);
        }
    }
}
