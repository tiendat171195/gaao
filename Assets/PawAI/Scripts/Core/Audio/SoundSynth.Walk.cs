using System;

namespace PawAI.Core.Audio
{
    /// <summary>
    /// Tiếng ở "chốn nhỏ" trên đường đi dạo (23/12): đều nhỏ, mềm, ngân dài. Ống chuông, nấm sáng, chuông đồng phát ở nhiều cao độ (Sfx.Play pitch)
    /// theo thang ngũ cung nên chạm bừa cũng êm tai.
    /// </summary>
    public static partial class SoundSynth
    {
        /// <summary>Cộng 1 âm ngân: các bậc rung `ratio` (nhân với `f`), bậc cao tắt nhanh hơn.</summary>
        private static void Ring(float[] b, float start, float f, float[] ratio, float[] gain, float[] decay, float level, float attack)
        {
            int s = N(start);
            for (int k = 0; k < ratio.Length; k++)
            {
                var p = new Sine(f * ratio[k]);
                for (int i = 0; s + i < b.Length; i++)
                {
                    float t = T(i);
                    b[s + i] += p.Next() * gain[k] * Exp(t, decay[k]) * Attack(t, attack) * level;
                }
            }
        }

        private static void FadeTail(float[] b, float seconds)
        {
            int n = Math.Min(b.Length, N(seconds));
            for (int i = 0; i < n; i++) b[b.Length - 1 - i] *= i / (float)n;
        }

        /// <summary>1 ống chuông gió đồng thau (La 5): ngân dài, bậc rung của ống rỗng (2,76 · 5,40 · 8,93), hai ống lệch nhau chút xíu nên tiếng rung rinh.</summary>
        private static float[] ChimeTube()
        {
            float[] b = Buf(1.95f);
            float[] ratio = { 1f, 1.004f, 2.76f, 5.4f, 8.93f }, gain = { 0.6f, 0.35f, 0.34f, 0.14f, 0.05f }, decay = { 1.6f, 1.8f, 2.9f, 6f, 11f };
            Ring(b, 0f, 880f, ratio, gain, decay, 1f, 0.002f);
            FadeTail(b, 0.9f);
            return Normalize(b, 0.62f);
        }

        /// <summary>Nốt nấm sáng: như đàn kalimba gỗ — vào mềm, ấm, tắt sau 1 giây.</summary>
        private static float[] GlowNote()
        {
            float[] b = Buf(1.3f);
            float[] ratio = { 1f, 2f, 3.01f, 5.9f }, gain = { 0.8f, 0.16f, 0.12f, 0.06f }, decay = { 3.6f, 6f, 12f, 26f };
            Ring(b, 0f, 523.25f, ratio, gain, decay, 1f, 0.006f);
            var n = new Noise(601u);
            var lp = new OnePole(900f);
            for (int i = 0; i < N(0.05f); i++) b[i] += lp.Run(n.Next()) * Exp(T(i), 90f) * 0.35f;   // ngón tay chạm phím
            FadeTail(b, 0.25f);
            return Normalize(b, 0.6f);
        }

        /// <summary>Chuông đồng nhỏ ở miếu: gõ 1 tiếng, ngân ấm gần 2 giây, có nhịp rung chậm.</summary>
        private static float[] Bowl()
        {
            float[] b = Buf(1.95f);
            float[] ratio = { 1f, 1.005f, 2.71f, 2.72f, 5.15f, 8.2f }, gain = { 0.55f, 0.5f, 0.3f, 0.22f, 0.12f, 0.05f }, decay = { 1f, 1.05f, 1.5f, 1.6f, 3.2f, 7f };
            Ring(b, 0f, 293.66f, ratio, gain, decay, 1f, 0.004f);
            FadeTail(b, 1.1f);
            return Normalize(b, 0.6f);
        }

        /// <summary>Tim đèn bén lửa: "phù" khẽ + vài tiếng lách tách.</summary>
        private static float[] LampLight()
        {
            float[] b = Buf(0.7f);
            var n = new Noise(607u);
            var lp = new OnePole(700f);
            var hp = new OnePole(140f);
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i), x = n.Next();
                lp.SetCutoff(500f + 900f * Exp(t, 7f));
                b[i] = lp.Run(x - hp.Run(x)) * Attack(t, 0.05f) * Exp(t, 6.5f);
            }
            for (int k = 0; k < 5; k++) Chirp(b, 0.12f + n.Unit() * 0.4f, 0.008f, 1700f + 1500f * n.Unit(), 0.7f, 0.1f, 420f, false);
            FadeTail(b, 0.1f);
            return Normalize(b, 0.5f);
        }

        /// <summary>Đặt hòn đá lên chồng: "cộc" đục, đá chạm đá rồi lắc nhẹ 1 cái.</summary>
        private static float[] StoneSet()
        {
            float[] b = Buf(0.42f);
            var n = new Noise(613u);
            var lp = new OnePole(2100f);
            foreach ((float at, float level) in new[] { (0f, 1f), (0.11f, 0.4f), (0.175f, 0.2f) })
            {
                Ring(b, at, 410f, new[] { 1f, 2.32f, 4.25f }, new[] { 0.8f, 0.5f, 0.24f }, new[] { 34f, 52f, 80f }, level, 0.001f);
                int s = N(at);
                for (int i = 0; i < N(0.03f) && s + i < b.Length; i++) b[s + i] += lp.Run(n.Next()) * Exp(T(i), 170f) * level;
            }
            return Normalize(b, 0.7f);
        }

        /// <summary>Dây thừng xích đu kẽo kẹt: các xung cọ xát dày dần rồi thưa, vang trong gỗ.</summary>
        private static float[] Creak()
        {
            const float len = 0.62f;
            float[] b = Buf(len);
            var n = new Noise(617u);
            double ph = 0;
            float body = 0f, vel = 0f;
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i), u = t / len, rate = 34f + 46f * (float)Math.Sin(Math.PI * u);
                ph += rate / Rate;
                float kick = 0f;
                if (ph >= 1.0) { ph -= 1.0; kick = 0.7f + 0.5f * n.Unit(); }
                // hộp cộng hưởng ~620 Hz trượt lên nhẹ
                float w = (float)(TwoPi * (560f + 160f * u) / Rate);
                vel += -w * w * body - 0.045f * vel + kick * w;
                body += vel;
                b[i] = body * (float)Math.Sin(Math.PI * u);
            }
            return Normalize(b, 0.42f);
        }

        /// <summary>Đầu ngón tay chạm mặt nước: 1 giọt "tõm" trong veo + 2 giọt nhỏ theo sau.</summary>
        private static float[] WaterDrop()
        {
            float[] b = Buf(0.5f);
            Chirp(b, 0f, 0.09f, 520f, 2.3f, 0.8f, 26f, false);
            Chirp(b, 0.12f, 0.06f, 900f, 1.9f, 0.3f, 42f, false);
            Chirp(b, 0.21f, 0.05f, 1250f, 1.7f, 0.16f, 55f, false);
            return Normalize(b, 0.55f);
        }

        /// <summary>Bé khịt khịt đánh hơi: 4 hơi hít ngắn qua mũi.</summary>
        private static float[] Sniff()
        {
            float[] b = Buf(0.72f);
            var n = new Noise(631u);
            var hp = new OnePole(1300f);
            var lp = new OnePole(4200f);
            float[] at = { 0f, 0.15f, 0.29f, 0.5f }, len = { 0.1f, 0.09f, 0.1f, 0.16f };
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i), x = n.Next(), v = lp.Run(x - hp.Run(x)), env = 0f;
                for (int k = 0; k < at.Length; k++)
                {
                    float u = (t - at[k]) / len[k];
                    if (u > 0f && u < 1f) env += (float)Math.Pow(Math.Sin(Math.PI * Math.Pow(u, 0.7)), 1.5);
                }
                b[i] = v * env;
            }
            return Normalize(b, 0.4f);
        }

        /// <summary>Tìm ra chốn nhỏ: chuỗi nốt đàn hạc đi lên, nốt sau chồng nốt trước, ngân tan dần.</summary>
        private static float[] Discover()
        {
            float[] b = Buf(1.95f);
            float[] midi = { 62f, 66f, 69f, 73f, 76f, 81f }, ratio = { 1f, 2f, 3f, 4.02f }, gain = { 0.7f, 0.3f, 0.12f, 0.06f }, decay = { 1.9f, 3f, 5f, 9f };
            for (int k = 0; k < midi.Length; k++) Ring(b, 0.115f * k + 0.012f * k * k, Midi(midi[k]), ratio, gain, decay, 0.5f + 0.06f * k, 0.004f);
            FadeTail(b, 0.85f);
            return Normalize(b, 0.62f);
        }

        /// <summary>Cu gáy xa xa giữa trưa đồng quê: "cúc cu… cu, cu". Giọng tròn, nhiều hơi, tiếng thứ hai rung nhẹ trong cổ.</summary>
        private static float[] Dove()
        {
            float[] b = Buf(1.75f);
            var n = new Noise(661u);
            (float at, float len, float hz, float level)[] notes = { (0f, 0.17f, 520f, 0.6f), (0.24f, 0.42f, 486f, 1f), (0.82f, 0.27f, 474f, 0.75f), (1.2f, 0.24f, 466f, 0.55f) };
            for (int k = 0; k < notes.Length; k++)
            {
                (float at, float len, float hz, float level) = notes[k];
                int s0 = N(at), count = N(len);
                var lp = new OnePole(800f);
                double ph = 0;
                for (int i = 0; i < count && s0 + i < b.Length; i++)
                {
                    float t = T(i), u = i / (float)count;
                    ph += TwoPi * hz * (1.0 + 0.05 * Exp(u, 9f) - 0.025 * u) / Rate;
                    float env = (float)Math.Pow(Math.Sin(Math.PI * Math.Min(1.0, u * 1.02)), 0.75), purr = k == 1 ? 0.8f + 0.2f * (float)Math.Sin(TwoPi * 24.0 * t) : 1f;
                    b[s0 + i] += ((float)(Math.Sin(ph) + 0.12 * Math.Sin(2 * ph) + 0.05 * Math.Sin(3 * ph)) + 0.3f * lp.Run(n.Next())) * env * purr * level;
                }
            }
            FadeTail(b, 0.12f);
            return Normalize(b, 0.55f);
        }

        /// <summary>Gõ kiến gõ thân cây vọng trong rừng: một tràng ~14 tiếng nhanh dần, nhỏ dần, có tiếng dội.</summary>
        private static float[] Pecker()
        {
            float[] b = Buf(1.3f);
            var n = new Noise(673u);
            float at = 0f;
            for (int k = 0; k < 14; k++)
            {
                float u = k / 13f, level = (0.55f + 0.45f * (float)Math.Sin(Math.PI * Math.Min(1f, u * 1.7f))) * (1f - 0.55f * u);
                foreach ((float late, float soft) in new[] { (0f, 1f), (0.12f, 0.22f), (0.21f, 0.1f) })   // tiếng dội từ mấy thân cây quanh đó
                {
                    Ring(b, at + late, 910f + 26f * n.Next(), new[] { 1f, 1.74f, 2.9f }, new[] { 0.8f, 0.42f, 0.2f }, new[] { 62f, 95f, 150f }, level * soft, 0.0008f);
                }
                at += 0.056f - 0.017f * u;
            }
            var lp = new OnePole(2300f);   // xa nên mất tiếng cao
            for (int i = 0; i < b.Length; i++) b[i] = lp.Run(b[i]);
            FadeTail(b, 0.2f);
            return Normalize(b, 0.55f);
        }

        /// <summary>Ếch kêu xa xa ban đêm: "ộp… ộp ộp".</summary>
        private static float[] Frog()
        {
            float[] b = Buf(0.9f);
            var n = new Noise(641u);
            foreach ((float at, float level) in new[] { (0f, 0.8f), (0.42f, 1f), (0.63f, 0.7f) })
            {
                int s = N(at), len = N(0.17f);
                double ph = 0;
                for (int i = 0; i < len && s + i < b.Length; i++)
                {
                    float t = T(i), u = i / (float)len;
                    ph += TwoPi * (240f + 130f * u) / Rate;
                    float croak = 0.55f + 0.45f * (float)Math.Sin(TwoPi * 62.0 * t);   // cổ họng rung
                    b[s + i] += (float)(Math.Sin(ph) + 0.45 * Math.Sin(2.02 * ph) + 0.2 * Math.Sin(3.1 * ph) + 0.05 * n.Next()) * croak * (float)Math.Sin(Math.PI * u) * level;
                }
            }
            return Normalize(b, 0.5f);
        }

        /// <summary>1 đợt gió lùa qua đồng cỏ: dâng lên rồi tan, gần 2 giây.</summary>
        private static float[] Breeze()
        {
            const float len = 1.95f;
            float[] b = Buf(len);
            var n = new Noise(643u);
            var hp = new OnePole(260f);
            var lp = new OnePole(900f);
            var grass = new OnePole(3000f);
            for (int i = 0; i < b.Length; i++)
            {
                float t = T(i), u = t / len, swell = (float)Math.Pow(Math.Sin(Math.PI * Math.Pow(u, 0.75)), 1.6), x = n.Next();
                lp.SetCutoff(500f + 1100f * swell);
                b[i] = (lp.Run(x - hp.Run(x)) + (x - grass.Run(x)) * 0.05f * (0.6f + 0.4f * (float)Math.Sin(t * 31f))) * swell;
            }
            return Normalize(b, 0.45f);
        }
    }
}
