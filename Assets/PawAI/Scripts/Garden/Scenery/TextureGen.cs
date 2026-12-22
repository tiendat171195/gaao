using System;
using System.Numerics;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    /// <summary>Ảnh dựng bằng code (RGBA 8 bit, hàng 0 = dưới cùng như Unity). Unity đổi ra Texture2D; công cụ xem trước ghi ra PNG.</summary>
    public sealed class TexData
    {
        public readonly string Name;
        public readonly int Width, Height;
        public readonly byte[] Rgba;

        public TexData(string name, int width, int height)
        {
            Name = name;
            Width = width;
            Height = height;
            Rgba = new byte[width * height * 4];
        }

        public void Set(int x, int y, float r, float g, float b, float a)
        {
            int i = (y * Width + x) * 4;
            Rgba[i] = ToByte(r);
            Rgba[i + 1] = ToByte(g);
            Rgba[i + 2] = ToByte(b);
            Rgba[i + 3] = ToByte(a);
        }

        public float Get(int x, int y, int channel) => Rgba[(y * Width + x) * 4 + channel] / 255f;

        private static byte ToByte(float v) => (byte)Math.Round(Clamp01(v) * 255f);
    }

    /// <summary>
    /// Ảnh nhỏ cho cảnh vật dựng bằng code (C# thuần, tất định): <see cref="WaterNoise"/> vân nước, <see cref="Cloud"/> đám mây mềm (alpha).
    /// Ảnh lá, vân bề mặt, mặt đất là file trong Resources/Garden/Textures (Docs/GARDEN_SPEC.md mục ảnh).
    /// </summary>
    public static class TextureGen
    {
        // ------------------------------------------------------------------ nhiễu lặp liền (vòng xuyến)

        private static float Hash(int x, int y, int seed)
        {
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 1442695041);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / (float)0xFFFFFF;
            }
        }

        private static int Wrap(int v, int p) => ((v % p) + p) % p;

        /// <summary>Nhiễu giá trị lặp lại sau `period` ô (ảnh ghép liền không thấy đường nối).</summary>
        public static float PNoise(float x, float y, int period, int seed)
        {
            int xi = (int)Math.Floor(x), yi = (int)Math.Floor(y);
            float fx = x - xi, fy = y - yi;
            fx = fx * fx * (3f - 2f * fx);
            fy = fy * fy * (3f - 2f * fy);
            int x0 = Wrap(xi, period), x1 = Wrap(xi + 1, period), y0 = Wrap(yi, period), y1 = Wrap(yi + 1, period);
            return Lerp(Lerp(Hash(x0, y0, seed), Hash(x1, y0, seed), fx), Lerp(Hash(x0, y1, seed), Hash(x1, y1, seed), fx), fy);
        }

        /// <summary>Tổng nhiều tầng nhiễu lặp liền; u, v ∈ [0, 1) trên toàn ảnh, `freq` ô ở tầng đầu.</summary>
        public static float PFbm(float u, float v, int freq, int octaves, int seed)
        {
            float s = 0f, amp = 0.5f, norm = 0f;
            for (int o = 0; o < octaves; o++)
            {
                s += PNoise(u * freq, v * freq, freq, seed + o * 31) * amp;
                norm += amp;
                freq *= 2;
                amp *= 0.5f;
            }
            return s / norm;
        }

        /// <summary>Ô Voronoi lặp liền: F1, F2 (khoảng cách tới 2 hạt gần nhất, đơn vị ô).</summary>
        private static void PVoronoi(float x, float y, int period, int seed, out float f1, out float f2)
        {
            int xi = (int)Math.Floor(x), yi = (int)Math.Floor(y);
            f1 = f2 = 9f;
            for (int j = -1; j <= 1; j++)
            for (int i = -1; i <= 1; i++)
            {
                int cx = xi + i, cy = yi + j;
                float px = cx + Hash(Wrap(cx, period), Wrap(cy, period), seed);
                float py = cy + Hash(Wrap(cx, period), Wrap(cy, period), seed + 7);
                float d = (float)Math.Sqrt((px - x) * (px - x) + (py - y) * (py - y));
                if (d < f1) { f2 = f1; f1 = d; }
                else if (d < f2) f2 = d;
            }
        }

        // ------------------------------------------------------------------ vân mặt nước, mây

        /// <summary>
        /// Vân mặt nước lặp liền (16/12, mặc định 256²) cho shader PawAI/Water: R = gợn mịn (suối kéo dài thành vệt chảy),
        /// G = ô bọt (cạnh ô Voronoi lổn nhổn như bọt li ti), B = nhiễu mịn, A = sóng lớn (mặt hồ).
        /// </summary>
        public static TexData WaterNoise(int size = 256)
        {
            var t = new TexData("WaterNoise", size, size);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)size, v = y / (float)size;
                float r = PFbm(u, v, 8, 3, 71);
                PVoronoi(u * 10f, v * 10f, 10, 73, out float f1, out float f2);
                float lace = Smooth(0.14f, 0.0f, f2 - f1);                       // gân bọt giữa các ô
                float dots = Smooth(0.2f, 0.08f, f1) * (PNoise(u * 10f, v * 10f, 10, 77) > 0.55f ? 1f : 0f);   // bong bóng nhỏ
                float g = Math.Max(lace, dots * 0.8f) * (0.55f + 0.45f * PFbm(u, v, 4, 2, 79));
                float b = PFbm(u, v, 32, 2, 75);
                float a = PFbm(u, v, 2, 3, 41);
                t.Set(x, y, r, g, b, a);
            }
            return t;
        }

        /// <summary>Đám mây mềm (alpha), mặc định 128².</summary>
        public static TexData Cloud(int size = 128)
        {
            var t = new TexData("Cloud", size, size);
            for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float u = x / (float)(size - 1) * 2f - 1f, v = y / (float)(size - 1) * 2f - 1f;
                float r = (float)Math.Sqrt(u * u * 0.8f + v * v * 2.2f);
                float n = PFbm(x / (float)size, y / (float)size, 4, 4, 71);
                float a = Clamp01((1f - r) * 1.6f + (n - 0.5f) * 1.2f - 0.15f);
                a = a * a * (3f - 2f * a);
                float shade = 0.82f + 0.18f * Clamp01(v * 0.5f + 0.6f);
                t.Set(x, y, shade, shade, Math.Min(1f, shade + 0.03f), a);
            }
            return t;
        }
    }
}
