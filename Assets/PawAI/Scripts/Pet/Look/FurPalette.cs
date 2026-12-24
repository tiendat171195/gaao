using System;

namespace PawAI.Pet
{
    /// <summary>
    /// Màu lông mèo từ 3 gene FurHue (0..63) / FurSat (0..7) / FurVal (0..7). Trước 24/12/2026 mèo Mướp chỉ có 6 màu (FurHue % 6), 4 màu trong đó gần trắng,
    /// gene độ đậm bỏ không. Nay FurHue đi vòng qua các màu mốc (hung, cam, vàng mật, kem, nâu rừng, xám rêu, bạc hà, lam khói, tím khói, hồng khói),
    /// pha mượt giữa 2 mốc gần nhất; FurSat = đậm / nhạt màu, FurVal = sáng / tối. Màu mốc chọn tay cho dịu mắt, không có trắng.
    /// </summary>
    public static class FurPalette
    {
        // (gene FurHue, màu) — theo đúng chiều vòng màu để DNA trượt / di truyền vẫn hợp lý
        private static readonly int[] At = { 0, 4, 8, 12, 16, 21, 27, 33, 39, 45, 51, 57 };
        private static readonly PetColor[] Anchor =
        {
            PetColor.Hex("#B9553A"), PetColor.Hex("#E2803A"), PetColor.Hex("#EBA646"), PetColor.Hex("#E2BE82"), PetColor.Hex("#A9885E"), PetColor.Hex("#8C9470"),
            PetColor.Hex("#7DAA94"), PetColor.Hex("#5F97A3"), PetColor.Hex("#6D87AE"), PetColor.Hex("#8A84BC"), PetColor.Hex("#AE86B8"), PetColor.Hex("#C9808F"),
        };

        /// <summary>Màu lông chính (sRGB).</summary>
        public static PetColor Of(int hue, int sat, int val)
        {
            hue = ((hue % 64) + 64) % 64;
            int i = At.Length - 1;
            while (i > 0 && hue < At[i]) i--;
            int from = At[i], to = i + 1 < At.Length ? At[i + 1] : 64;
            PetColor c = PetColor.Lerp(Anchor[i], Anchor[(i + 1) % Anchor.Length], (hue - from) / (float)(to - from));
            c = Saturate(c, 0.45f + Clamp(sat, 7) / 7f * 0.85f);           // 0: gần xám khói, 5: đúng mốc, 7: rực
            float v = Clamp(val, 7) / 7f;
            return c.Scale(0.42f + 0.68f * v);                             // 0: sô cô la / than, 6–7: sáng
        }

        public static PetColor Saturate(PetColor c, float k)
        {
            float l = Luma(c);
            return new PetColor(Clamp01(l + (c.R - l) * k), Clamp01(l + (c.G - l) * k), Clamp01(l + (c.B - l) * k));
        }

        public static float Luma(PetColor c) => 0.299f * c.R + 0.587f * c.G + 0.114f * c.B;

        private static int Clamp(int v, int max) => Math.Max(0, Math.Min(max, v));
        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }
}
