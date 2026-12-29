using System.Numerics;
using NUnit.Framework;
using PawAI.Pet;

namespace PawAI.Tests
{
    /// <summary>Khói mùi lúc bé dơ (29/12): làn khói liền, mềm 2 đầu, bốc lên từ lưng, tan hẳn khi bé sạch.</summary>
    public class StinkPlumeTests
    {
        private static readonly Vector3 Back = new Vector3(2f, 0.4f, -3f);

        private static void Run(StinkPlume p, float seconds, bool on = true, float fps = 60f, Vector3 speed = default, float from = 0f)
        {
            for (int i = 0; i < (int)(seconds * fps); i++) p.Step(1f / fps, on, Back + speed * (from + i / fps), Vector3.UnitX, Vector3.UnitZ, 1f);
        }

        /// <summary>Độ đậm lớn nhất của cả đám khói; `far` = điểm còn thấy được (đậm hơn 0,05) xa lưng nhất.</summary>
        private static float Peak(StinkPlume p, Vector3 back, out float far)
        {
            float peak = 0f;
            far = 0f;
            for (int s = 0; s < StinkPlume.Strands; s++)
                for (int k = 0; k < p.Count(s); k++)
                {
                    p.Sample(s, k, out Vector3 at, out float sway, out float width, out float alpha);
                    Assert.IsTrue(alpha >= 0f && alpha <= 1f, "độ đậm " + alpha);
                    Assert.IsTrue(width > 0f && width < 0.3f, "bề rộng " + width);
                    Assert.IsTrue(sway > -0.12f && sway < 0.12f, "khúc lượn " + sway);
                    if (alpha > peak) peak = alpha;
                    if (alpha > 0.05f) far = System.Math.Max(far, Vector3.Distance(at, back));
                }
            return peak;
        }

        [TestCase(60f)]
        [TestCase(30f)]
        [TestCase(9f)]
        public void Standing_AlwaysSmells_CloseAboveTheBack(float fps)
        {
            var p = new StinkPlume();
            Run(p, 2.5f, true, fps);
            for (int i = 0; i < 30; i++)
            {
                Run(p, 0.25f, true, fps);
                Assert.IsTrue(Peak(p, Back, out float far) > 0.35f, "có lúc không thấy khói, giây " + i * 0.25f);
                Assert.IsTrue(far < 1f, "khói lên cao " + far + " m, rời khỏi bé");
            }
        }

        [Test]
        public void Strands_AreUnbroken_WithSoftEnds()
        {
            var p = new StinkPlume();
            Run(p, 3f);
            for (int i = 0; i < 200; i++)
            {
                p.Step(1f / 60f, true, Back, Vector3.UnitX, Vector3.UnitZ, 1f);
                for (int s = 0; s < StinkPlume.Strands; s++)
                {
                    int n = p.Count(s);
                    Vector3 last = default;
                    float faded = 0f, sat = 0f;
                    for (int k = 0; k < n; k++)
                    {
                        p.Sample(s, k, out Vector3 at, out float sway, out _, out float alpha);
                        if (k == 0 || k == n - 1) Assert.IsTrue(alpha < 0.02f, "đầu làn khói bị cắt ngang, đậm " + alpha);
                        else
                        {
                            Assert.IsTrue(System.Math.Abs(alpha - faded) < 0.45f, "đậm nhạt nhảy bậc");
                            if (alpha > 0.1f && faded > 0.1f) Assert.IsTrue(Vector3.Distance(at, last) + System.Math.Abs(sway - sat) < 0.09f, "làn khói đứt khúc");
                        }
                        last = at;
                        faded = alpha;
                        sat = sway;
                    }
                }
            }
        }

        [Test]
        public void Clean_SmokeFadesAway()
        {
            var p = new StinkPlume();
            Run(p, 4f);
            Assert.IsTrue(p.Alive);
            Run(p, 0.1f, false);
            for (int s = 0; s < StinkPlume.Strands; s++)
            {
                if (p.Count(s) == 0) continue;
                p.Sample(s, p.Count(s) - 1, out _, out _, out _, out float foot);
                Assert.IsTrue(foot < 0.05f, "chân khói bị cắt ngang, đậm " + foot);
            }
            Run(p, StinkPlume.Life + 0.1f, false);
            Assert.IsFalse(p.Alive);
        }

        [Test]
        public void Walking_SmokeLeansBack_ButStaysWithThePet()
        {
            var p = new StinkPlume();
            var speed = new Vector3(0f, 0f, 1.3f);
            Run(p, 6f, true, 60f, speed);
            Vector3 now = Back + speed * 6f;
            Assert.IsTrue(Peak(p, now, out float far) > 0.3f);
            Assert.IsTrue(far < 1.4f, "khói tụt lại sau " + far + " m");
            for (int s = 0; s < StinkPlume.Strands; s++)
                if (p.Count(s) > 4) Assert.IsTrue(p.Lean(s).Z <= 0.02f && p.Lean(s).Y > 0f, "ngả sai phía");
        }

        [Test]
        public void Teleport_LeavesNoLongStreak()
        {
            var p = new StinkPlume();
            Run(p, 3f);
            Vector3 away = Back + new Vector3(6f, 0f, 4f);
            for (int i = 0; i < 40; i++)
            {
                p.Step(1f / 60f, true, away, Vector3.UnitX, Vector3.UnitZ, 1f);
                for (int s = 0; s < StinkPlume.Strands; s++)
                    for (int k = 1; k < p.Count(s); k++)
                    {
                        p.Sample(s, k - 1, out Vector3 a, out _, out _, out float fa);
                        p.Sample(s, k, out Vector3 b, out _, out _, out float fb);
                        if (Vector3.Distance(a, b) > 1f) Assert.IsTrue(fa < 0.01f && fb < 0.01f, "vệt dài nối 2 chỗ");
                    }
            }
        }
    }
}
