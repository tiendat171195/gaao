using System;

namespace PawAI.Core.Audio
{
    /// <summary>
    /// 17/12 (Dat: "thay đổi các âm thanh đang dùng khi bé ăn hoặc touch vào bé, nghe không tự nhiên"):
    ///  * mỗi tiếng ăn / tiếng kêu có vài bản khác nhau (<see cref="Variants"/>), lúc phát bốc ngẫu nhiên và không lặp bản vừa phát
    ///    (bản cũ chỉ 1 mảng mẫu, đổi cao độ ±9% vẫn nghe như máy nhai);
    ///  * nhai = vết nứt thật (cú tách + mảnh rung tắt rất nhanh, rải ngẫu nhiên, vài vết to nhiều vết nhỏ) + tiếng hàm khép trầm,
    ///    tất cả qua "khoang miệng" (lọc thấp) vì bé nhai ngậm miệng; đồ mềm = nhóp nhép (bọt nhỏ vỡ) + tặc lưỡi;
    ///    liếm = giọt nước bật lên (bong bóng cao dần) chứ không phải nhiễu;
    ///  * giọng mèo có rung cao độ / độ to từng chu kỳ (jitter, shimmer) + hơi thở theo nhịp thanh quản như giọng thật.
    /// </summary>
    public static partial class SoundSynth
    {
        /// <summary>Số bản khác nhau của 1 tiếng (1 = chỉ 1 bản). Tối đa 8.</summary>
        public static int Variants(SoundId id)
        {
            switch (id)
            {
                case SoundId.ChewDry: case SoundId.ChewSoft: case SoundId.LapOne: return 6;
                case SoundId.BiteDry: case SoundId.BiteCrisp: case SoundId.TearSoft: case SoundId.Swallow: return 4;
                case SoundId.CatMeow: case SoundId.CatTrill: case SoundId.CatChirp: case SoundId.CatMeowAsk: case SoundId.CatMewSad:
                case SoundId.CatYawn: case SoundId.CatMrr: case SoundId.CatMew: case SoundId.CatGrumble: return 4;
                case SoundId.Munch: case SoundId.Gulp: case SoundId.Crunch: case SoundId.Lap: return 3;
                default: return 1;
            }
        }

        /// <summary>Mỗi bản 1 chuỗi ngẫu nhiên riêng (bản 0 = seed gốc).</summary>
        private static Noise Seeded(uint seed, int variant) => new Noise(seed + 7919u * (uint)Math.Max(0, variant));

        // ------------------------------------------------------------------ tiếng ăn

        /// <summary>1 lần hàm khép trên hạt khô: tiếng hàm trầm + 6–11 vết nứt giòn rải ngẫu nhiên, nghe qua khoang miệng.</summary>
        private static float[] ChewDry(int v)
        {
            Noise n = Seeded(401u, v);
            float[] b = Buf(0.17f);
            Thud(b, n, 0f, 160f + 90f * n.Unit(), 0.28f);
            Fracture(b, n, 0.002f + 0.004f * n.Unit(), 0.045f + 0.03f * n.Unit(), 6 + (int)(n.Unit() * 6f), 1300f, 4200f, 0.6f);
            if (n.Unit() < 0.5f) Fracture(b, n, 0.07f + 0.025f * n.Unit(), 0.03f, 2 + (int)(n.Unit() * 3f), 1500f, 3500f, 0.22f);   // mảnh vụn vỡ thêm
            Muffle(b, 4600f + 800f * n.Unit());
            return Normalize(b, 0.52f + 0.1f * n.Unit());
        }

        /// <summary>Ngoạm hạt từ tô: vài hạt lách cách chạm tô, rồi 1 chuỗi vỡ dài hơn ChewDry.</summary>
        private static float[] BiteDry(int v)
        {
            Noise n = Seeded(403u, v);
            float[] b = Buf(0.24f);
            for (int k = 0; k < 2 + (int)(n.Unit() * 2f); k++)   // hạt chạm thành tô
                Ring(b, 0.004f + 0.03f * n.Unit(), 2800f + 2400f * n.Unit(), 70f + 50f * n.Unit(), 0.1f + 0.06f * n.Unit(), n.Unit() * 6.28f);
            Thud(b, n, 0.03f, 150f + 70f * n.Unit(), 0.4f);
            Fracture(b, n, 0.034f, 0.08f + 0.04f * n.Unit(), 11 + (int)(n.Unit() * 7f), 1200f, 4000f, 0.7f);
            Muffle(b, 5200f);
            return Normalize(b, 0.62f);
        }

        /// <summary>Nhai mềm ướt (cá, cháo, món nấu, quả chín): nhóp nhép + vài bọt nhỏ vỡ + thỉnh thoảng tặc lưỡi.</summary>
        private static float[] ChewSoft(int v)
        {
            Noise n = Seeded(407u, v);
            float[] b = Buf(0.18f);
            Thud(b, n, 0f, 140f + 60f * n.Unit(), 0.3f);
            Squelch(b, n, 0.004f, 0.11f + 0.04f * n.Unit(), 600f + 450f * n.Unit(), 0.55f);
            for (int k = 0; k < 2 + (int)(n.Unit() * 3f); k++)
                Chirp(b, 0.01f + 0.11f * n.Unit(), 0.012f + 0.008f * n.Unit(), 1100f + 1300f * n.Unit(), 1.4f + 0.5f * n.Unit(), 0.1f + 0.08f * n.Unit(), 200f, false);
            if (n.Unit() < 0.5f) Smack(b, n, 0.1f + 0.04f * n.Unit(), 0.3f);
            Muffle(b, 3600f);
            return Normalize(b, 0.42f + 0.06f * n.Unit());
        }

        /// <summary>Cắn miếng táo / quả giòn: "rắc" dày + nước quả xì, lép bép bọt nhỏ.</summary>
        private static float[] BiteCrisp(int v)
        {
            Noise n = Seeded(409u, v);
            float[] b = Buf(0.3f);
            Thud(b, n, 0f, 190f + 60f * n.Unit(), 0.3f);
            Fracture(b, n, 0.004f, 0.035f + 0.015f * n.Unit(), 14 + (int)(n.Unit() * 8f), 1800f, 5200f, 0.8f);
            Squelch(b, n, 0.03f, 0.18f, 1300f + 300f * n.Unit(), 0.2f);
            for (int k = 0; k < 4 + (int)(n.Unit() * 4f); k++)
                Chirp(b, 0.04f + 0.2f * n.Unit(), 0.01f, 1500f + 1700f * n.Unit(), 1.3f, 0.05f + 0.06f * n.Unit(), 260f, false);
            Muffle(b, 6500f);
            return Normalize(b, 0.6f);
        }

        /// <summary>Giật đầu xé miếng cá: "rẹt" mềm nhám, thớ cá đứt lách tách ở cuối.</summary>
        private static float[] TearSoft(int v)
        {
            Noise n = Seeded(411u, v);
            float len = 0.18f + 0.08f * n.Unit();
            float[] b = Buf(len + 0.04f);
            Biquad bp = Biquad.BandPass(900f + 500f * n.Unit(), 0.9f);
            var grain = new OnePole(60f + 30f * n.Unit());
            for (int i = 0; i < N(len); i++)
            {
                float t = T(i), u = t / len;
                float rough = 0.5f + Math.Min(1.1f, Math.Abs(grain.Run(n.Next()) * 7f));
                b[i] += bp.Run(n.Next()) * (float)Math.Sin(Math.PI * Math.Min(1f, u * 1.15f)) * rough;
            }
            for (int k = 0; k < 2 + (int)(n.Unit() * 3f); k++) Crack(b, n, len * (0.55f + 0.4f * n.Unit()), 900f + 900f * n.Unit(), 400f, 0.25f);
            Muffle(b, 4200f);
            return Normalize(b, 0.4f);
        }

        /// <summary>1 lần lưỡi liếm: lưỡi chạm mặt sữa (ướt rất nhỏ) rồi kéo cột nước lên, hàm đớp: "plíp" như giọt nước.</summary>
        private static float[] LapOne(int v)
        {
            Noise n = Seeded(413u, v);
            float[] b = Buf(0.12f);
            Squelch(b, n, 0f, 0.03f, 900f + 400f * n.Unit(), 0.22f);
            Chirp(b, 0.012f + 0.008f * n.Unit(), 0.03f, 650f + 450f * n.Unit(), 1.5f + 0.6f * n.Unit(), 0.55f, 95f + 40f * n.Unit(), false);
            if (n.Unit() < 0.4f) Chirp(b, 0.05f + 0.03f * n.Unit(), 0.015f, 1500f + 1000f * n.Unit(), 1.3f, 0.12f, 220f, false);   // giọt nhỏ rơi lại
            Muffle(b, 4000f);
            return Normalize(b, 0.36f + 0.06f * n.Unit());
        }

        /// <summary>Nuốt: "ực" trầm mềm + tiếng "ck" họng nhỏ, có lúc tặc lưỡi trước.</summary>
        private static float[] Swallow(int v)
        {
            Noise n = Seeded(417u, v);
            float[] b = Buf(0.28f);
            if (n.Unit() < 0.5f) Smack(b, n, 0.01f, 0.12f);
            Biquad bp = Biquad.BandPass(220f + 80f * n.Unit(), 0.8f);
            float body = 0.15f + 0.04f * n.Unit(), s0 = 0.02f;
            for (int i = 0; i < N(body); i++)
            {
                float t = T(i);
                Put(b, N(s0) + i, bp.Run(n.Next()) * (float)Math.Sin(Math.PI * t / body) * 1.4f, false);
            }
            Ring(b, s0 + body * (0.65f + 0.15f * n.Unit()), 300f + 120f * n.Unit(), 90f, 0.35f);
            Muffle(b, 2000f);
            return Normalize(b, 0.4f);
        }

        /// <summary>Ăn bánh thưởng (mua ở quầy): ngoạm + 3 lần nhai + nuốt.</summary>
        private static float[] Munch(int v)
        {
            float[] b = Buf(1.32f);
            Mix(b, BiteDry(v), 0f, 1f);
            Mix(b, ChewDry(v * 3), 0.32f, 0.85f);
            Mix(b, ChewDry(v * 3 + 1), 0.6f, 0.75f);
            Mix(b, ChewDry(v * 3 + 2), 0.88f, 0.6f);
            Mix(b, Swallow(v), 1.03f, 0.7f);
            return Normalize(b, 0.7f);
        }

        /// <summary>Uống (nước / thuốc ở quầy): 4 lần liếm + nuốt.</summary>
        private static float[] Gulp(int v)
        {
            float[] b = Buf(1.15f);
            for (int k = 0; k < 4; k++) Mix(b, LapOne(v * 4 + k), k * 0.21f, k == 2 ? 0.8f : 1f);
            Mix(b, Swallow(v + 1), 0.86f, 0.9f);
            return Normalize(b, 0.6f);
        }

        /// <summary>Nhai hạt 1 hồi (0,9 giây): 4 lần hàm khép.</summary>
        private static float[] CrunchRun(int v)
        {
            float[] b = Buf(0.9f);
            for (int k = 0; k < 4; k++) Mix(b, ChewDry(v * 4 + k), k * 0.19f, 1f - 0.1f * k);
            return Normalize(b, 0.7f);
        }

        /// <summary>Liếm 1 hồi (0,7 giây): 4 lần liếm.</summary>
        private static float[] LapRun(int v)
        {
            float[] b = Buf(0.7f);
            for (int k = 0; k < 4; k++) Mix(b, LapOne(v * 4 + k), k * 0.15f, 1f - 0.08f * k);
            return Normalize(b, 0.6f);
        }

        // ---- viên gạch

        /// <summary>
        /// Chuỗi `count` vết nứt trong ~`span` giây: khoảng cách theo phân bố mũ (lúc dồn lúc thưa), độ to lệch nhiều (vài vết to,
        /// nhiều vết nhỏ, nhỏ dần về cuối), mỗi vết 1 tần số mảnh vỡ trong `fLo..fHi`.
        /// </summary>
        private static void Fracture(float[] b, Noise n, float start, float span, int count, float fLo, float fHi, float gain)
        {
            float t = start, mean = span / Math.Max(1, count);
            for (int k = 0; k < count; k++)
            {
                float u = k / (float)Math.Max(1, count - 1);
                float a = gain * (0.2f + 0.8f * (float)Math.Pow(n.Unit(), 2.2)) * (1f - 0.5f * u);
                Crack(b, n, t, fLo + (fHi - fLo) * n.Unit(), 450f + 750f * n.Unit(), a);
                t += -mean * (float)Math.Log(1.0 - 0.95 * n.Unit());
            }
        }

        /// <summary>1 vết nứt: cú tách vài mẫu + mảnh rung tắt rất nhanh.</summary>
        private static void Crack(float[] b, Noise n, float start, float freq, float decay, float gain)
        {
            int s = N(start);
            for (int i = 0; i < 3; i++) Put(b, s + i, n.Next() * gain * 0.6f, false);
            Ring(b, start, freq, decay, gain, n.Unit() * 6.28f);
        }

        /// <summary>Dao động tắt dần (sin × e^(−decay·t)) cộng vào mảng.</summary>
        private static void Ring(float[] b, float start, float freq, float decay, float gain, float phase = 0f)
        {
            int s = N(start), len = N(Math.Min(0.5f, 7f / Math.Max(1f, decay)));
            double w = TwoPi * Math.Min(freq, Rate * 0.45f) / Rate;
            for (int i = 0; i < len; i++) Put(b, s + i, (float)Math.Sin(w * i + phase) * Exp(T(i), decay) * gain, false);
        }

        /// <summary>Hàm khép lên miếng ăn: nhiễu trầm vào nhanh tắt nhanh + 1 vành rung trầm (tiếng "tộc" nghe qua má).</summary>
        private static void Thud(float[] b, Noise n, float start, float freq, float gain)
        {
            Biquad lp = Biquad.LowPass(freq * 2.2f, 0.8f);
            int s = N(start);
            for (int i = 0; i < N(0.05f); i++)
            {
                float t = T(i);
                Put(b, s + i, lp.Run(n.Next()) * Attack(t, 0.002f) * Exp(t, 70f) * gain * 2f, false);
            }
            Ring(b, start, freq, 55f, gain * 0.5f);
        }

        /// <summary>Nhóp nhép ướt: nhiễu dải quanh `center`, độ to lổn nhổn theo hạt (bọt nhỏ vỡ trong miệng).</summary>
        private static void Squelch(float[] b, Noise n, float start, float seconds, float center, float gain)
        {
            Biquad bp = Biquad.BandPass(center, 1.6f);
            var grain = new OnePole(90f);
            int s = N(start);
            for (int i = 0; i < N(seconds); i++)
            {
                float t = T(i), u = t / seconds;
                float g = Math.Min(1.6f, Math.Abs(grain.Run(n.Next())) * 9f);
                float env = Attack(t, seconds * 0.15f) * (float)Math.Pow(1f - u, 1.5);
                Put(b, s + i, bp.Run(n.Next()) * g * env * gain * 2.5f, false);
            }
        }

        /// <summary>Tặc lưỡi / môi tách ra: "tch" ngắn ướt.</summary>
        private static void Smack(float[] b, Noise n, float start, float gain)
        {
            Biquad bp = Biquad.BandPass(1100f + 500f * n.Unit(), 1.2f);
            int s = N(start);
            for (int i = 0; i < N(0.025f); i++)
            {
                float t = T(i);
                Put(b, s + i, bp.Run(n.Next()) * Attack(t, 0.0008f) * Exp(t, 160f) * gain * 2f, false);
            }
            Chirp(b, start + 0.002f, 0.02f, 700f + 400f * n.Unit(), 1.5f, gain * 0.35f, 180f, false);
        }

        /// <summary>Nghe qua khoang miệng đang ngậm: lọc thấp cả mảng.</summary>
        private static void Muffle(float[] b, float cutoff)
        {
            Biquad lp = Biquad.LowPass(cutoff, 0.707f);
            for (int i = 0; i < b.Length; i++) b[i] = lp.Run(b[i]);
        }

        /// <summary>Trộn `src` vào `dst` từ giây `start` (phần tràn bỏ đi).</summary>
        private static void Mix(float[] dst, float[] src, float start, float gain)
        {
            int s = N(start);
            for (int i = 0; i < src.Length && s + i < dst.Length; i++) dst[s + i] += src[i] * gain;
        }

        /// <summary>Bộ lọc 2 cực (công thức RBJ): thấp / dải (đỉnh 0 dB).</summary>
        private struct Biquad
        {
            private float _b0, _b1, _b2, _a1, _a2, _x1, _x2, _y1, _y2;

            public static Biquad LowPass(float freq, float q)
            {
                Prep(freq, q, out double cw, out double alpha);
                double a0 = 1.0 + alpha;
                return Make((1.0 - cw) / 2.0, 1.0 - cw, (1.0 - cw) / 2.0, a0, -2.0 * cw, 1.0 - alpha);
            }

            public static Biquad BandPass(float freq, float q)
            {
                Prep(freq, q, out double cw, out double alpha);
                double a0 = 1.0 + alpha;
                return Make(alpha, 0.0, -alpha, a0, -2.0 * cw, 1.0 - alpha);
            }

            private static void Prep(float freq, float q, out double cw, out double alpha)
            {
                double w = TwoPi * Math.Max(20f, Math.Min(freq, Rate * 0.45f)) / Rate;
                cw = Math.Cos(w);
                alpha = Math.Sin(w) / (2.0 * Math.Max(0.1f, q));
            }

            private static Biquad Make(double b0, double b1, double b2, double a0, double a1, double a2) => new Biquad
            {
                _b0 = (float)(b0 / a0), _b1 = (float)(b1 / a0), _b2 = (float)(b2 / a0), _a1 = (float)(a1 / a0), _a2 = (float)(a2 / a0),
            };

            public float Run(float x)
            {
                float y = _b0 * x + _b1 * _x1 + _b2 * _x2 - _a1 * _y1 - _a2 * _y2;
                _x2 = _x1;
                _x1 = x;
                _y2 = _y1;
                _y1 = y;
                return y;
            }
        }

        // ------------------------------------------------------------------ biến thể giọng mèo

        /// <summary>
        /// Bản `variant` của 1 tiếng kêu: dài ngắn ±13%, cả câu cao thấp ±5%, từng mốc cao độ ±3% (giữ dáng lên / xuống giọng),
        /// miệng mở khác chút. Bản 0 giữ nguyên.
        /// </summary>
        private static void VaryVoice(int variant, uint seed, ref float len, float[] f0, float[] open)
        {
            if (variant <= 0) return;
            Noise n = Seeded(seed ^ 0x5bd1e995u, variant);
            len *= 0.87f + 0.26f * n.Unit();
            float all = 0.95f + 0.1f * n.Unit();
            for (int i = 0; i < f0.Length; i++) f0[i] *= all * (0.97f + 0.06f * n.Unit());
            for (int i = 0; i < open.Length; i++) open[i] = Clamp01(open[i] + (n.Unit() - 0.5f) * 0.2f);
        }
    }
}
