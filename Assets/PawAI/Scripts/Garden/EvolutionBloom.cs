using System;
using System.Numerics;

namespace PawAI.Garden
{
    /// <summary>Bông hoa ánh sáng của lễ tiến hóa ở 1 lúc: mọc tới đâu, nở tới đâu, sáng bao nhiêu.</summary>
    public readonly struct BloomPose
    {
        /// <summary>0 = chưa mọc, 1 = cánh đủ dài.</summary>
        public readonly float Grow;

        /// <summary>1 = nở xòe sát đất, 0 = cánh dựng quanh bé như chén sen (không bao giờ khép kín trên đầu bé: khép kín nhìn lại ra bong bóng).</summary>
        public readonly float Open;

        /// <summary>Độ sáng 0..1.</summary>
        public readonly float Glow;

        public BloomPose(float grow, float open, float glow)
        {
            Grow = grow;
            Open = open;
            Glow = glow;
        }
    }

    /// <summary>
    /// Hình của lễ tiến hóa (26/12, Dat: "phần tiến hóa làm đẹp hơn, không hiện 1 cục bong bóng nữa"), C# thuần: theo giây của
    /// <see cref="EvolutionCeremony"/> cho biết dải lụa sáng bay ở đâu, cánh hoa cong thế nào. View (EvolutionCeremonyFx) chỉ việc vẽ.
    /// Tọa độ tính từ chân bé, đơn vị = nửa thân bé (bé con hay Ultimate đều vừa vặn).
    /// 0–3 giây lụa sáng từ xa lượn về, mầm hoa nhú · 3–7,5 lụa cuốn quanh bé, cánh sen mọc xòe rồi dựng dần lên quanh bé ·
    /// 8 bé lớn lên giữa đóa sen · sau đó hoa nở bung, lụa bay vút lên, cánh hoa tan.
    /// </summary>
    public static class EvolutionBloom
    {
        public const int Ribbons = 5;
        public const int OuterPetals = 7, InnerPetals = 5;

        /// <summary>Chiều dài vệt lụa phía sau đầu dải (giây).</summary>
        public const float RibbonTail = 0.62f;

        /// <summary>Đầu dải lụa `i` ở giây `t` (vẽ cả dải = lấy các giây trước đó).</summary>
        public static Vector3 Ribbon(int i, float t)
        {
            float phase = i * MathF.PI * 2f / Ribbons;
            float s = MathF.Max(0f, t);
            float turn = phase + 0.9f * s + 0.27f * s * s;   // xoay nhanh dần đều: êm, không giật
            float far = 4.6f + 0.5f * MathF.Sin(i * 2.3f);
            float r = Lerp(far, 1.45f + 0.18f * MathF.Sin(1.7f * s + i * 1.9f), Smooth(s / 3.2f));
            float weave = 0.5f + 0.5f * MathF.Sin(1.15f * s + phase * 2f);
            float y = Lerp(0.5f + 0.35f * i, 0.2f + 2.1f * weave, Smooth(s / 3f));
            float gather = Smooth((s - 7.1f) / 0.9f);   // hút vào tim bé ngay trước lúc lớn
            r = Lerp(r, 0.35f, gather);
            y = Lerp(y, 1.1f, gather);
            float fly = MathF.Max(0f, s - EvolutionCeremony.EvolveAt);   // rồi bay vút ra và lên
            r += 2.7f * EaseOut(fly / 1.5f);
            y += (0.7f + 0.45f * i) * EaseOut(fly / 1.5f);
            return new Vector3(MathF.Cos(turn) * r, y, MathF.Sin(turn) * r);
        }

        public static float RibbonGlow(float t) => Smooth(t / 0.7f) * (1f - Smooth((t - 8.5f) / 1.1f));

        public static BloomPose At(float t)
        {
            float grow = 0.32f * Smooth((t - 1.5f) / 1.5f) + 0.68f * Smooth((t - 3f) / 2.6f);
            float open = 1f - Smooth((t - 4.4f) / 3f);
            if (t > 8.05f) open = BackOut((t - 8.05f) / 1.15f);
            float glow = 0.75f * Smooth((t - 1.5f) / 1.6f) + 0.25f * Smooth((t - 5f) / 2.5f);
            glow *= 1f - Smooth((t - 8.95f) / 0.95f);
            return new BloomPose(grow, open, glow);
        }

        /// <summary>
        /// 1 điểm trên cánh hoa: `ring` 0 = vòng ngoài, 1 = vòng trong; `along` 0 gốc → 1 đầu cánh; `across` -1..1 ngang cánh.
        /// </summary>
        public static Vector3 Petal(in BloomPose p, int ring, int i, float across, float along)
        {
            int n = ring == 0 ? OuterPetals : InnerPetals;
            float s = along * p.Grow;
            float open = ring == 0 ? p.Open : p.Open * 0.62f;   // vòng trong đứng hơn: hoa có tầng
            float size = ring == 0 ? 1f : 0.86f;
            float r = LerpFree(0.5f + 1.05f * MathF.Sin(MathF.PI * 0.5f * MathF.Min(1f, s * 1.35f)) + 0.32f * s * s * s, 0.5f + 2.05f * s, open) * size;   // dựng: thành chén, đầu cánh loe ra
            float y = LerpFree(0.5f * s + 0.95f * s * s, 1.5f * s - 0.95f * s * s, open) * size;
            float turn = (i + (ring == 0 ? 0f : 0.5f)) * MathF.PI * 2f / n + 0.14f * s * (1f - open);   // cánh dựng hơi nghiêng một chiều, có đà xoay
            float half = (ring == 0 ? 0.64f : 0.7f) * size * (0.35f + 0.65f * p.Grow);
            r -= (0.3f + 0.3f * s * (1f - open)) * across * across * half;   // lòng cánh khum vào
            float c = MathF.Cos(turn), z = MathF.Sin(turn);
            return new Vector3(c * r - z * half * across, MathF.Max(0.02f, y), z * r + c * half * across);
        }

        /// <summary>Vòng phép: bán kính ngoài.</summary>
        public static float CircleRadius(float t) => (1.5f + 0.55f * Smooth((t - 1f) / 2.5f)) * (1f + 0.45f * EaseOut((t - 8f) / 1.6f));

        /// <summary>Vòng phép tự vẽ ra trong 1,4 giây đầu.</summary>
        public static float CircleSweep(float t) => Smooth(t / 1.4f);

        public static float CircleGlow(float t) => Smooth(t / 0.5f) * (1f - Smooth((t - 8.8f) / 1.1f));

        /// <summary>Khung cảnh dịu tối quanh bé (ban ngày hiệu ứng mới nổi), trả lại đủ sáng ngay khi bé hiện hình.</summary>
        public static float Dusk(float t) => Smooth(t / 1.8f) * (1f - Smooth((t - 8.7f) / 1.2f));

        public static float Smooth(float x)
        {
            x = Clamp01(x);
            return x * x * (3f - 2f * x);
        }

        public static float EaseOut(float x)
        {
            x = 1f - Clamp01(x);
            return 1f - x * x * x;
        }

        /// <summary>Nở quá đà một chút rồi về (cánh hoa bật ra).</summary>
        private static float BackOut(float x)
        {
            x = Clamp01(x) - 1f;
            return 1f + 2.2f * x * x * x + 1.2f * x * x;
        }

        private static float Lerp(float a, float b, float k) => a + (b - a) * Clamp01(k);
        private static float LerpFree(float a, float b, float k) => a + (b - a) * k;
        private static float Clamp01(float x) => x < 0f ? 0f : x > 1f ? 1f : x;
    }
}
