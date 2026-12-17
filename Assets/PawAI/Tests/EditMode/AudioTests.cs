using System;
using System.Collections.Generic;
using NUnit.Framework;
using PawAI.Core.Audio;

namespace PawAI.Tests
{
    /// <summary>Âm thanh tạo bằng code (Phase 8.1): đủ to, không vỡ tiếng, nhạc + tiếng lặp nối vòng liền mạch.</summary>
    public class AudioTests
    {
        private static void AssertClean(float[] s, string name, float minPeak = 0.05f)
        {
            Assert.IsNotNull(s, name);
            Assert.Greater(s.Length, 100, name + " quá ngắn");
            float peak = 0f;
            foreach (float v in s)
            {
                Assert.IsFalse(float.IsNaN(v) || float.IsInfinity(v), name + " có NaN");
                Assert.LessOrEqual(Math.Abs(v), 1f, name + " vượt -1..1 (vỡ tiếng)");
                peak = Math.Max(peak, Math.Abs(v));
            }
            Assert.GreaterOrEqual(peak, minPeak, name + " gần như câm");
        }

        /// <summary>Chỗ nối cuối → đầu không "bụp": bước nhảy ở chỗ nối không lớn hơn bước nhảy lớn nhất bên trong mảng.</summary>
        private static void AssertSeamless(float[] s, string name)
        {
            float maxStep = 0f;
            for (int i = 1; i < s.Length; i++) maxStep = Math.Max(maxStep, Math.Abs(s[i] - s[i - 1]));
            float seam = Math.Abs(s[0] - s[s.Length - 1]);
            Assert.LessOrEqual(seam, maxStep * 1.05f + 1e-4f, name + " nối vòng bị gãy");
        }

        [Test]
        public void EverySound_IsAudible_AndClipFree()
        {
            foreach (SoundId id in (SoundId[])Enum.GetValues(typeof(SoundId)))
            {
                float[] s = SoundSynth.Sound(id);
                AssertClean(s, id.ToString());
                Assert.Less(s.Length, SoundSynth.Rate * 2, id + ": tiếng ngắn phải dưới 2 giây");
            }
        }

        [Test]
        public void Loops_AreSeamless()
        {
            foreach (LoopId id in (LoopId[])Enum.GetValues(typeof(LoopId)))
            {
                float[] s = SoundSynth.Loop(id);
                AssertClean(s, id.ToString());
                AssertSeamless(s, id.ToString());
            }
        }

        [Test]
        public void Music_LengthMatchesTempo_AndLoopsSeamlessly()
        {
            foreach (MusicId id in new[] { MusicId.Garden, MusicId.Battle, MusicId.Walk })
            {
                float[] s = SoundSynth.Music(id);
                AssertClean(s, id.ToString(), 0.3f);
                AssertSeamless(s, id.ToString());
                Assert.AreEqual(SoundSynth.MusicSeconds(id) * SoundSynth.Rate, s.Length, SoundSynth.Rate * 0.01, id + ": 8 ô nhịp");
            }
            Assert.AreEqual(32f * 60f / 90f, SoundSynth.MusicSeconds(MusicId.Garden), 1e-3f, "nhạc vườn 90 nhịp / phút");
            Assert.Less(SoundSynth.MusicSeconds(MusicId.Battle), SoundSynth.MusicSeconds(MusicId.Garden), "nhạc trận nhanh hơn");
            Assert.Greater(SoundSynth.MusicSeconds(MusicId.Walk), SoundSynth.MusicSeconds(MusicId.Garden), "nhạc đi dạo chậm hơn nhạc vườn");
        }

        [Test]
        public void SameName_SameSamples()
        {
            CollectionAssert.AreEqual(SoundSynth.Sound(SoundId.Splash), SoundSynth.Sound(SoundId.Splash));
            CollectionAssert.AreEqual(SoundSynth.Loop(LoopId.Wind), SoundSynth.Loop(LoopId.Wind));
            CollectionAssert.AreNotEqual(SoundSynth.Sound(SoundId.Step0), SoundSynth.Sound(SoundId.Step1), "3 tiếng bước chân khác nhau");
            Assert.AreEqual(440f, SoundSynth.Midi(69), 1e-3f);
        }

        // ------------------------------------------------------------------ 17/12: tiếng ăn + tiếng kêu khi chạm tự nhiên hơn

        [Test]
        public void PetSounds_HaveSeveralTakes_AllClean_AllDifferent()
        {
            // Dat: "thay đổi các âm thanh khi bé ăn hoặc touch vào bé, nghe không tự nhiên" — mỗi tiếng vài bản, lúc phát bốc xen kẽ
            foreach (SoundId id in new[] { SoundId.ChewDry, SoundId.BiteDry, SoundId.ChewSoft, SoundId.BiteCrisp, SoundId.TearSoft, SoundId.LapOne,
                                           SoundId.Swallow, SoundId.CatChirp, SoundId.CatTrill, SoundId.CatMrr, SoundId.CatMeow, SoundId.Munch, SoundId.Gulp })
            {
                int count = SoundSynth.Variants(id);
                Assert.That(count, Is.InRange(3, 8), id + ": vài bản để xen kẽ");
                CollectionAssert.AreEqual(SoundSynth.Sound(id), SoundSynth.Sound(id, 0), id + ": bản 0 = tiếng gốc");
                var sigs = new HashSet<string>();
                for (int v = 0; v < count; v++)
                {
                    float[] s = SoundSynth.Sound(id, v);
                    AssertClean(s, id + "#" + v);
                    Assert.Less(s.Length, SoundSynth.Rate * 2, id + "#" + v);
                    double sum = 0;
                    foreach (float x in s) sum += Math.Abs(x);
                    sigs.Add(s.Length + ":" + Math.Round(sum, 2));
                }
                Assert.AreEqual(count, sigs.Count, id + ": các bản khác nhau thật");
            }
            Assert.AreEqual(1, SoundSynth.Variants(SoundId.UiTap), "tiếng giao diện giữ 1 bản");
            CollectionAssert.AreEqual(SoundSynth.Sound(SoundId.UiTap), SoundSynth.Sound(SoundId.UiTap, 3), "1 bản: bỏ qua số bản");
        }

        [Test]
        public void Chewing_IsMuffled_CatVoice_IsCatSized_Purr_IsLow()
        {
            for (int v = 0; v < SoundSynth.Variants(SoundId.ChewDry); v++)
            {
                Assert.Less(Above(SoundSynth.Sound(SoundId.ChewDry, v), 5000f), 0.03f, "nhai ngậm miệng: gần như không có tiếng xì trên 5 kHz");
                Assert.Greater(Above(SoundSynth.Sound(SoundId.ChewDry, v), 1500f), 0.15f, "nhưng vẫn nghe rõ tiếng hạt vỡ giòn");
                Assert.Less(Above(SoundSynth.Sound(SoundId.ChewSoft, v), 5000f), 0.03f);
            }
            Assert.Greater(Centroid(SoundSynth.Sound(SoundId.CatMeow)), 1000f, "khoang miệng mèo nhỏ: tiếng sáng, không đục như người giả tiếng mèo");
            Assert.Greater(Centroid(SoundSynth.Sound(SoundId.CatChirp)), 900f);
            Assert.Less(Above(SoundSynth.Loop(LoopId.Purr), 1500f), 0.01f, "gừ gừ trầm, nghe qua lồng ngực");
        }

        /// <summary>Tỉ lệ năng lượng trên `hz`.</summary>
        private static double Above(float[] s, float hz)
        {
            double[] p = Power(s, out double binHz);
            double all = 0, hi = 0;
            for (int k = 0; k < p.Length; k++)
            {
                all += p[k];
                if (k * binHz > hz) hi += p[k];
            }
            return hi / Math.Max(1e-12, all);
        }

        /// <summary>Trọng tâm phổ (Hz).</summary>
        private static double Centroid(float[] s)
        {
            double[] p = Power(s, out double binHz);
            double all = 0, w = 0;
            for (int k = 0; k < p.Length; k++)
            {
                all += p[k];
                w += p[k] * k * binHz;
            }
            return w / Math.Max(1e-12, all);
        }

        /// <summary>Phổ công suất cả tiếng (FFT cơ số 2, đệm 0).</summary>
        private static double[] Power(float[] s, out double binHz)
        {
            int n = 1;
            while (n < s.Length) n <<= 1;
            var re = new double[n];
            var im = new double[n];
            for (int i = 0; i < s.Length; i++) re[i] = s[i];
            for (int i = 1, j = 0; i < n; i++)
            {
                int bit = n >> 1;
                for (; (j & bit) != 0; bit >>= 1) j ^= bit;
                j ^= bit;
                if (i < j)
                {
                    (re[i], re[j]) = (re[j], re[i]);
                    (im[i], im[j]) = (im[j], im[i]);
                }
            }
            for (int len = 2; len <= n; len <<= 1)
            {
                double a = -2 * Math.PI / len;
                for (int i = 0; i < n; i += len)
                    for (int k = 0; k < len / 2; k++)
                    {
                        double c = Math.Cos(a * k), sn = Math.Sin(a * k);
                        int u = i + k, v = i + k + len / 2;
                        double xr = re[v] * c - im[v] * sn, xi = re[v] * sn + im[v] * c;
                        re[v] = re[u] - xr;
                        im[v] = im[u] - xi;
                        re[u] += xr;
                        im[u] += xi;
                    }
            }
            var p = new double[n / 2];
            for (int k = 0; k < p.Length; k++) p[k] = re[k] * re[k] + im[k] * im[k];
            binHz = SoundSynth.Rate / (double)n;
            return p;
        }
    }
}
