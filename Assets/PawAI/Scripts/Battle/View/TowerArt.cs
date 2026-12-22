using System;
using System.Collections.Generic;
using PawAI.Core.Unity;
using UnityEngine;

namespace PawAI.Battle.View
{
    /// <summary>
    /// Hình vẽ bằng code cho bản đồ tháp (22/12, không cần file ảnh): gạch, cửa vòm, cửa cổng trùm, bậc thang, cờ, mây, chóp tháp, lỗ châu mai,
    /// tia sáng, dãy bóng cảnh nền và vật nhỏ bám gờ tường theo 10 chủ đề. Tất cả màu trắng, tô bằng Image.color; dựng lần đầu dùng rồi giữ lại.
    /// </summary>
    public static class TowerArt
    {
        private static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();

        private static Sprite Get(string key, int w, int h, Func<float, float, float> alpha)
        {
            if (Cache.TryGetValue(key, out Sprite s) && s != null) return s;
            s = UiSprites.Make(w, h, alpha, Vector4.zero);
            Cache[key] = s;
            return s;
        }

        // ------------------------------------------------------------------ tường tháp

        /// <summary>Gạch lát (xếp lặp): khe vữa đậm + mỗi viên đậm nhạt khác nhau. Tô đen mờ đè lên tường.</summary>
        public static Sprite Brick() => Get("brick", 192, 96, (x, y) =>
        {
            float px = x + 96f, py = y + 48f;
            int row = (int)(py / 48f) & 1;
            float bx = Mathf.Repeat(px + (row == 0 ? 0f : 48f), 96f), by = Mathf.Repeat(py, 48f);
            int id = row * 2 + ((int)(Mathf.Repeat(px + (row == 0 ? 0f : 48f), 192f) / 96f) & 1);
            float edge = Mathf.Min(Mathf.Min(bx, 96f - bx), Mathf.Min(by, 48f - by));
            float joint = Mathf.Clamp01(1.6f - edge * 0.45f);
            float shade = (id == 0 ? 0.05f : id == 1 ? 0.3f : id == 2 ? 0.22f : 0.12f) + 0.16f * Mathf.Clamp01(1f - by / 14f);   // cạnh dưới mỗi viên tối hơn
            return Mathf.Max(joint, shade);
        });

        /// <summary>Mờ dần từ trên (đặc) xuống dưới (trong).</summary>
        public static Sprite FadeDown() => Get("fadeDown", 4, 64, (x, y) => Ease(Mathf.Clamp01((y + 32f) / 64f)));

        /// <summary>Mờ dần từ trái (đặc) sang phải (trong).</summary>
        public static Sprite FadeRight() => Get("fadeRight", 64, 4, (x, y) => Ease(Mathf.Clamp01((32f - x) / 64f)));

        private static float Ease(float t) => t * t * (3f - 2f * t);

        /// <summary>Cửa vòm (đáy phẳng, đỉnh tròn) 128 × 160.</summary>
        public static Sprite Arch() => Get("arch", 128, 160, (x, y) => Aa(ArchDist(x, y, 62f, 78f)));

        /// <summary>Khung cửa vòm dày 11.</summary>
        public static Sprite ArchFrame() => Get("archFrame", 128, 160, (x, y) => Aa(Mathf.Max(ArchDist(x, y, 62f, 78f), -ArchDist(x, y + 3f, 51f, 67f))));

        /// <summary>Song sắt trong cửa vòm (tầng khóa).</summary>
        public static Sprite ArchBars() => Get("archBars", 128, 160, (x, y) =>
        {
            float bars = Mathf.Min(Mathf.Abs(Mathf.Repeat(x + 15f, 30f) - 15f) - 3f, Mathf.Min(Mathf.Abs(y - 26f), Mathf.Abs(y + 38f)) - 3f);
            return Aa(Mathf.Max(ArchDist(x, y, 52f, 68f), bars));
        });

        private static float ArchDist(float x, float y, float hw, float hh)
        {
            float top = hh - hw;   // tâm nửa vòng tròn
            return y > top ? Len(x, y - top) - hw : Mathf.Max(Mathf.Abs(x) - hw, -hh - y);
        }

        /// <summary>Cánh cổng trùm: 2 cánh gỗ nẹp sắt có đinh (nét khắc, đè lên cửa vòm).</summary>
        public static Sprite GateDoor() => Get("gateDoor", 192, 224, (x, y) =>
        {
            float d = Mathf.Abs(x) - 3f;                                                            // khe giữa
            d = Mathf.Min(d, Mathf.Abs(Mathf.Repeat(Mathf.Abs(x), 30f) - 15f - 14f) - 1.2f);        // ván đứng
            foreach (float by in new[] { -70f, 0f, 62f })
            {
                float band = Mathf.Abs(y - by) - 10f;
                if (band < 0f) return Aa(ArchDist(x, y, 90f, 106f)) * (Len(Mathf.Repeat(Mathf.Abs(x), 30f) - 15f, y - by) < 5f ? 0.15f : 0.9f);
            }
            return Aa(Mathf.Max(d, ArchDist(x, y, 90f, 106f))) * 0.75f;
        });

        /// <summary>Thang gỗ dựng đứng (xếp lặp dọc): 2 thanh + bậc ngang, dây buộc.</summary>
        public static Sprite Ladder() => Get("ladder", 64, 40, (x, y) =>
        {
            float ax = Mathf.Abs(x);
            float rail = ax - 25f;
            float rails = Mathf.Abs(rail) - 5f;
            float rung = Mathf.Max(Mathf.Abs(y) - 5f, ax - 25f);
            float knot = UiSprites.RoundBox(ax - 25f, y, 8f, 7.5f, 3f);
            return Mathf.Max(Aa(rung) * 0.82f, Mathf.Max(Aa(rails) * 0.94f, Aa(knot)));
        });

        /// <summary>Cờ dài đuôi én.</summary>
        public static Sprite Banner() => Get("banner", 64, 160, (x, y) =>
        {
            float sway = Mathf.Sin(y * 0.045f) * 2.5f, ax = Mathf.Abs(x - sway);
            float tail = -80f + 26f - ax * 0.85f + 2f;
            return Aa(Mathf.Max(Mathf.Max(ax - 27f, y - 78f), Mathf.Max(-(y + 80f), tail - y)));
        });

        /// <summary>Mây / sương: chùm bóng tròn mềm mép.</summary>
        public static Sprite Cloud() => Get("cloud", 256, 96, (x, y) =>
        {
            float a = 0f;
            float[] c = { -84f, -18f, 30f, -44f, -4f, 40f, 2f, -10f, 44f, 48f, -6f, 36f, 88f, -20f, 28f };
            for (int i = 0; i < c.Length; i += 3)
            {
                float d = Len(x - c[i], (y - c[i + 1]) * 1.15f) / c[i + 2];
                a = 1f - (1f - a) * (1f - Ease(Mathf.Clamp01(1.25f - d)));
            }
            return a * Mathf.Clamp01((y + 48f) / 26f);
        });

        /// <summary>Chóp tháp kiểu mũ phù thủy, mái loe.</summary>
        public static Sprite Roof() => Get("roof", 256, 256, (x, y) => Aa(RoofDist(x, y)));

        /// <summary>Bóng của chóp tháp: nửa phải tối dần + các hàng ngói (đè lên Roof, tô đen mờ).</summary>
        public static Sprite RoofShade() => Get("roofShade", 256, 256, (x, y) =>
        {
            float t = Mathf.Clamp01((y + 116f) / 236f), w = 118f * Mathf.Pow(1f - t, 1.55f) + 4f;
            float side = Ease(Mathf.Clamp01((x / w + 0.15f) / 1.1f));
            float row = Mathf.Repeat(y + 116f + 5f * Mathf.Sin(x / w * 2.2f), 26f);
            float tile = y > -104f ? Mathf.Clamp01(1f - Mathf.Abs(row - 13f) / 2.2f) * 0.5f : 0f;
            return Aa(RoofDist(x, y) + 1f) * Mathf.Clamp01(Mathf.Max(side, tile));
        });

        private static float RoofDist(float x, float y)
        {
            float t = Mathf.Clamp01((y + 116f) / 236f);
            float w = 118f * Mathf.Pow(1f - t, 1.55f) + 4f;
            float body = Mathf.Max(Mathf.Abs(x) - w, Mathf.Max(-116f - y, y - 121f));
            return Mathf.Min(body, UiSprites.RoundBox(x, y + 114f, 124f, 9f, 9f));
        }

        /// <summary>Lỗ châu mai (xếp lặp ngang).</summary>
        public static Sprite Crenel() => Get("crenel", 72, 48, (x, y) => Mathf.Max(Aa(UiSprites.RoundBox(x, y + 4f, 23f, 26f, 5f)), Aa(y + 12f)));

        /// <summary>Trăng to sau tháp (400 × 400): mép mềm, vài vết lõm nhạt.</summary>
        public static Sprite Moon() => Get("moon", 400, 400, (x, y) =>
        {
            float r = Len(x, y), a = Mathf.Clamp01((195f - r) / 3.5f);
            if (a <= 0f) return 0f;
            float dent = 0f;
            float[] c = { -150f, 60f, 34f, 158f, -30f, 40f, -128f, -92f, 26f, 128f, 104f, 24f, -60f, 150f, 30f, 60f, -146f, 32f };   // lõm nằm 2 bên (giữa bị tháp che)
            for (int i = 0; i < c.Length; i += 3) dent = Mathf.Max(dent, Mathf.Clamp01((c[i + 2] - Len(x - c[i], y - c[i + 1])) / 5f));
            return a * (1f - 0.16f * dent) * (0.86f + 0.14f * r / 195f);
        });

        /// <summary>Tia sáng tỏa tròn, mờ dần ra ngoài.</summary>
        public static Sprite Rays() => Get("rays", 256, 256, (x, y) =>
        {
            float r = Len(x, y) / 128f, a = Mathf.Atan2(y, x);
            float ray = Mathf.Pow(0.5f + 0.5f * Mathf.Cos(a * 9f), 2f) * 0.7f + Mathf.Pow(0.5f + 0.5f * Mathf.Cos(a * 5f + 1.3f), 3f) * 0.5f;
            return Mathf.Clamp01(ray) * Mathf.Clamp01(1f - r) * Mathf.Clamp01(r * 4f);
        });

        /// <summary>Bán kính góc gốc của <see cref="Outline"/> (Image.pixelsPerUnitMultiplier = OutlineRadius / bán kính muốn).</summary>
        public const float OutlineRadius = 40f;

        private static Sprite _outline;

        /// <summary>Viền khung bo góc rỗng ruột (9 mảnh): tầng đang chọn.</summary>
        public static Sprite Outline()
        {
            if (_outline != null) return _outline;
            const int r = (int)OutlineRadius, n = r * 2 + 8;
            float half = n * 0.5f - 1f;
            _outline = UiSprites.Make(n, n, (x, y) =>
            {
                float d = UiSprites.RoundBox(x, y, half, half, r);
                return Mathf.Clamp01(0.5f - d) * Mathf.Clamp01(0.5f + d + 6.5f);
            }, new Vector4(r + 3, r + 3, r + 3, r + 3));
            return _outline;
        }

        /// <summary>Mắt xích (xếp lặp ngang) cho khối niêm phong.</summary>
        public static Sprite Chain() => Get("chain", 64, 32, (x, y) =>
        {
            float ring = Mathf.Abs(UiSprites.RoundBox(x, y, 23f, 11f, 11f)) - 3.5f;
            float link = UiSprites.RoundBox(Mathf.Abs(x) - 32f, y, 15f, 3.5f, 3.5f);
            return Aa(Mathf.Min(ring, link));
        });

        // ------------------------------------------------------------------ cảnh nền theo chủ đề

        /// <summary>Dãy bóng cảnh nền (384 × 176) của chủ đề: rừng nấm, bến hồ, đồi cối xay, rừng pha lê, núi lửa, đầm cây chết, rừng thông tuyết, sa mạc, thành cổ, mỏm đá giông.</summary>
        public static Sprite Skyline(int theme) => Get("sky" + theme, 384, 176, (x, y) => Aa(Mathf.Min(SkyDist(theme, x + 192f, y + 88f), y + 88f - 3f)));

        /// <summary>Khoảng cách có dấu tới dãy bóng (x 0..384, y 0..176 từ dưới lên).</summary>
        private static float SkyDist(int theme, float x, float y)
        {
            float hill = y - (34f + 12f * Mathf.Sin(x * 0.0164f * 2f + theme) + 7f * Mathf.Sin(x * 0.0491f + theme * 2.1f));
            float d = hill;
            switch (theme)
            {
                case 0:
                    d = Mathf.Min(d, Shroom(x, y, 46f, 92f, 34f));
                    d = Mathf.Min(d, Shroom(x, y, 104f, 62f, 22f));
                    d = Mathf.Min(d, Shroom(x, y, 172f, 138f, 46f));
                    d = Mathf.Min(d, Shroom(x, y, 236f, 78f, 26f));
                    d = Mathf.Min(d, Shroom(x, y, 292f, 112f, 38f));
                    d = Mathf.Min(d, Shroom(x, y, 352f, 70f, 24f));
                    return d;
                case 1:
                    d = y - 22f - 2f * Mathf.Sin(x * 0.09f);   // mặt hồ phẳng
                    for (int i = 0; i < 22; i++)               // lau sậy
                    {
                        float rx = i * 18.3f + 7f * Mathf.Sin(i * 2.4f), rh = 48f + 34f * Mathf.Abs(Mathf.Sin(i * 1.7f)), bend = Mathf.Sin(i * 3.1f) * 9f;
                        d = Mathf.Min(d, Seg(x, y, rx, 0f, rx + bend, rh, 1.6f));
                        d = Mathf.Min(d, Seg(x, y, rx + bend, rh - 4f, rx + bend * 1.1f, rh + 12f, 3.6f));
                    }
                    d = Mathf.Min(d, Mathf.Min(Mathf.Min(Box(x, y, 150f, 60f, 5f, 62f), Box(x, y, 234f, 60f, 5f, 62f)),    // cổng gỗ giữa hồ
                                               Mathf.Min(Box(x, y, 192f, 122f, 62f, 6f), Box(x, y, 192f, 100f, 50f, 4f))));
                    return d;
                case 2:
                    d = y - (44f + 20f * Mathf.Sin(x * 0.0327f + 0.6f) + 8f * Mathf.Sin(x * 0.0818f));
                    d = Mathf.Min(d, Mathf.Max(Mathf.Abs(x - 118f) - (14f - (y - 60f) * 0.07f), Mathf.Abs(y - 88f) - 36f));   // cối xay
                    for (int i = 0; i < 4; i++)
                    {
                        float a = 0.5f + i * Mathf.PI * 0.5f, cx = Mathf.Cos(a), cy = Mathf.Sin(a);
                        d = Mathf.Min(d, Seg(x, y, 118f, 126f, 118f + cx * 42f, 126f + cy * 42f, 1.6f));
                        d = Mathf.Min(d, Seg(x, y, 118f + cx * 18f - cy * 5f, 126f + cy * 18f + cx * 5f, 118f + cx * 40f - cy * 5f, 126f + cy * 40f + cx * 5f, 4.4f));
                    }
                    d = Mathf.Min(d, Tree(x, y, 262f, 60f, 26f));
                    d = Mathf.Min(d, Tree(x, y, 300f, 52f, 19f));
                    d = Mathf.Min(d, Tree(x, y, 30f, 58f, 22f));
                    return d;
                case 3:
                    for (int i = 0; i < 15; i++)
                    {
                        float cx = i * 27.4f + 8f * Mathf.Sin(i * 5.1f), h = 56f + 84f * Mathf.Abs(Mathf.Sin(i * 2.3f + 0.4f)), lean = Mathf.Sin(i * 1.9f) * 0.34f;
                        d = Mathf.Min(d, Shard(x, y, cx, 0f, h, 11f + 7f * Mathf.Abs(Mathf.Sin(i * 3.7f)), lean));
                    }
                    return d;
                case 4:
                    d = Mathf.Min(d, Mathf.Max(y - 150f + 9f * Mathf.Abs(Mathf.Sin((x - 192f) * 0.12f)), Slope(x, y, 192f, 24f, 158f, 176f, 0.62f)));   // miệng núi lửa
                    d = Mathf.Min(d, Mathf.Max(y - 92f + 6f * Mathf.Abs(Mathf.Sin(x * 0.16f)), Slope(x, y, 330f, 14f, 98f, 86f, 0.7f)));
                    for (int i = 0; i < 9; i++)
                        d = Mathf.Min(d, Shard(x, y, i * 46f + 10f * Mathf.Sin(i * 4f), 0f, 44f + 30f * Mathf.Abs(Mathf.Sin(i * 2.9f)), 17f, Mathf.Sin(i * 2.2f) * 0.25f));
                    return d;
                case 5:
                    d = y - 24f - 4f * Mathf.Sin(x * 0.05f);
                    d = Mathf.Min(d, DeadTree(x, y, 60f, 128f, 1f));
                    d = Mathf.Min(d, DeadTree(x, y, 188f, 156f, -1f));
                    d = Mathf.Min(d, DeadTree(x, y, 306f, 112f, 1f));
                    d = Mathf.Min(d, DeadTree(x, y, 362f, 80f, -1f));
                    return d;
                case 6:
                    d = Mathf.Min(y - 40f - 8f * Mathf.Sin(x * 0.03f), Slope(x, y, 250f, 0f, 170f, 150f, 1f));   // núi nhọn
                    for (int i = 0; i < 10; i++) d = Mathf.Min(d, Pine(x, y, i * 41f + 9f * Mathf.Sin(i * 2.7f), 20f, 66f + 40f * Mathf.Abs(Mathf.Sin(i * 1.9f + 1f))));
                    return d;
                case 7:
                    d = y - (30f + 16f * Mathf.Abs(Mathf.Sin(x * 0.0205f + 0.3f)));
                    d = Mathf.Min(d, Slope(x, y, 110f, 0f, 92f, 118f, 1f));    // kim tự tháp
                    d = Mathf.Min(d, Slope(x, y, 196f, 0f, 54f, 72f, 1f));
                    d = Mathf.Min(d, Mathf.Max(Mathf.Abs(x - 292f) - (9f - (y - 40f) * 0.03f), Mathf.Abs(y - 68f) - 56f));   // cột đá nhọn
                    d = Mathf.Min(d, Tri(x, y, 284f, 122f, 300f, 122f, 292f, 140f));
                    d = Mathf.Min(d, Palm(x, y, 348f, 92f));
                    d = Mathf.Min(d, Palm(x, y, 28f, 76f));
                    return d;
                case 8:
                    d = y - 46f;
                    float[] tw = { 26f, 20f, 92f, 84f, 15f, 118f, 142f, 26f, 104f, 196f, 21f, 142f, 246f, 15f, 100f, 300f, 28f, 112f, 358f, 18f, 88f };
                    for (int i = 0; i < tw.Length; i += 3)
                    {
                        d = Mathf.Min(d, Box(x, y, tw[i], tw[i + 2] * 0.5f, tw[i + 1], tw[i + 2] * 0.5f));
                        d = Mathf.Min(d, Tri(x, y, tw[i] - tw[i + 1] - 5f, tw[i + 2] - 2f, tw[i] + tw[i + 1] + 5f, tw[i + 2] - 2f, tw[i], tw[i + 2] + tw[i + 1] * 1.5f));
                    }
                    for (int i = 0; i < 24; i++) d = Mathf.Min(d, Box(x, y, i * 17f, 50f, 5f, 8f));
                    return d;
                default:
                    for (int i = 0; i < 8; i++)   // mỏm đá lơ lửng giữa mây
                        d = Mathf.Min(d, Shard(x, y, i * 54f + 12f * Mathf.Sin(i * 3.3f), 0f, 70f + 78f * Mathf.Abs(Mathf.Sin(i * 1.8f + 0.8f)), 20f, Mathf.Sin(i * 4.1f) * 0.12f));
                    for (int i = 0; i < 9; i++)
                        d = Mathf.Min(d, Len(x - i * 48f, y - 22f - 9f * Mathf.Sin(i * 2.6f)) - 30f);
                    return d;
            }
        }

        /// <summary>Vật nhỏ bám gờ tường (128 × 96) theo chủ đề: cụm nấm, lau, cỏ + hoa, pha lê, đá nứt, dây leo, băng nhọn, xương rồng, nến, cột thu lôi.</summary>
        public static Sprite Decor(int theme) => Get("decor" + theme, 128, 96, (x, y) => Aa(DecorDist(theme, x + 64f, y + 48f)));

        private static float DecorDist(int theme, float x, float y)
        {
            float d = 99f;
            switch (theme)
            {
                case 0: return Mathf.Min(Shroom(x, y, 40f, 60f, 24f), Mathf.Min(Shroom(x, y, 80f, 84f, 30f), Shroom(x, y, 108f, 38f, 15f)));
                case 1:   // lau + hoa sen
                    for (int i = 0; i < 3; i++)
                    {
                        float rx = 74f + i * 18f, rh = 50f + 18f * Mathf.Abs(Mathf.Sin(i * 1.9f + 0.7f)), bend = 4f + i * 5f;
                        d = Mathf.Min(d, Mathf.Min(Seg(x, y, rx, 0f, rx + bend, rh, 2.2f), Seg(x, y, rx + bend, rh, rx + bend + 1.5f, rh + 17f, 5.5f)));
                    }
                    for (int i = -2; i <= 2; i++) d = Mathf.Min(d, Shard(x, y, 38f + i * 5f, 8f, 38f - Mathf.Abs(i) * 5f, 9f, i * 0.42f));
                    return Mathf.Min(d, UiSprites.RoundBox(x - 40f, y - 7f, 36f, 5.5f, 5.5f));
                case 2:
                    for (int i = 0; i < 9; i++)
                    {
                        float rx = 14f + i * 12.5f, lean = (i - 4f) * 4.5f;
                        d = Mathf.Min(d, Shard(x, y, rx, 0f, 30f + 22f * Mathf.Abs(Mathf.Sin(i * 2.1f)), 5f, lean * 0.02f));
                    }
                    return Mathf.Min(d, Mathf.Min(Len(x - 36f, y - 62f) - 8f, Mathf.Min(Len(x - 86f, y - 70f) - 9f, Mathf.Min(Seg(x, y, 38f, 0f, 36f, 60f, 1.6f), Seg(x, y, 82f, 0f, 86f, 68f, 1.6f)))));
                case 3: return Mathf.Min(Shard(x, y, 40f, 0f, 62f, 14f, -0.32f), Mathf.Min(Shard(x, y, 64f, 0f, 92f, 17f, 0.04f), Shard(x, y, 90f, 0f, 56f, 13f, 0.36f)));
                case 4: return Mathf.Min(Shard(x, y, 36f, 0f, 44f, 20f, -0.2f), Mathf.Min(Shard(x, y, 70f, 0f, 68f, 24f, 0.08f), Shard(x, y, 100f, 0f, 38f, 18f, 0.3f)));
                case 5:   // dây leo rủ xuống
                    for (int i = 0; i < 5; i++)
                    {
                        float rx = 18f + i * 23f, bottom = 26f - 22f * Mathf.Sin(i * 2.3f);
                        d = Mathf.Min(d, Seg(x + 4f * Mathf.Sin(y * 0.12f + i), y, rx, 96f, rx, bottom, 2.2f));
                        for (float ly = bottom; ly < 92f; ly += 17f) d = Mathf.Min(d, Len(x + 4f * Mathf.Sin(ly * 0.12f + i) - rx - (((int)ly & 1) == 0 ? 6f : -6f), y - ly) - 6f);
                    }
                    return d;
                case 6:   // băng nhọn rủ xuống + gờ tuyết
                    for (int i = 0; i < 7; i++) d = Mathf.Min(d, Shard(x, -y + 80f, 14f + i * 17f, 0f, 34f + 34f * Mathf.Abs(Mathf.Sin(i * 2.6f)), 8f, 0f));
                    return Mathf.Min(d, UiSprites.RoundBox(x - 64f, y - 82f, 62f, 13f, 12f));
                case 7:
                    d = Mathf.Min(Seg(x, y, 64f, 0f, 64f, 78f, 13f), Mathf.Min(Seg(x, y, 34f, 34f, 34f, 56f, 9f), Seg(x, y, 34f, 34f, 62f, 32f, 9f)));
                    return Mathf.Min(d, Mathf.Min(Seg(x, y, 94f, 46f, 94f, 66f, 8f), Seg(x, y, 94f, 46f, 66f, 44f, 8f)));
                case 8:   // giá nến 3 ngọn
                    d = Mathf.Min(Seg(x, y, 64f, 0f, 64f, 52f, 4f), Mathf.Min(Seg(x, y, 30f, 34f, 98f, 34f, 3.5f), Box(x, y, 64f, 2f, 20f, 4f)));
                    for (int i = -1; i <= 1; i++)
                    {
                        float cx = 64f + i * 34f, top = i == 0 ? 60f : 46f;
                        d = Mathf.Min(d, Mathf.Min(Box(x, y, cx, top - 6f, 6f, 9f), Mathf.Min(Len(x - cx, y - top - 11f) - 5.5f, Tri(x, y, cx - 5f, top + 13f, cx + 5f, top + 13f, cx, top + 28f))));
                    }
                    return d;
                default:   // cột thu lôi quấn dây
                    d = Mathf.Min(Seg(x, y, 64f, 0f, 64f, 78f, 3.5f), Mathf.Min(Len(x - 64f, y - 80f) - 9f, Box(x, y, 64f, 6f, 18f, 7f)));
                    for (int i = 0; i < 3; i++) d = Mathf.Min(d, Mathf.Abs(Len(x - 64f, (y - 30f - i * 14f) * 2.2f) - 12f) - 2.6f);
                    return d;
            }
        }

        /// <summary>Biểu tượng vuông (96 × 96) của chủ đề = luật bãi của nó: nấm, sương, gió, pha lê, dung nham, vũng lầy, bông tuyết, cát xoáy, đèn lồng, tia sét.</summary>
        public static Sprite Emblem(int theme) => Get("emblem" + theme, 96, 96, (x, y) => Aa(EmblemDist(theme, x, y)));

        private static float EmblemDist(int theme, float x, float y)
        {
            float d = 99f;
            switch (theme)
            {
                case 0:   // nấm đốm
                    d = Mathf.Min(Shroom(x + 48f, y + 48f, 38f, 62f, 32f), Shroom(x + 48f, y + 48f, 78f, 36f, 16f));
                    return Mathf.Max(d, -Mathf.Min(Len(x + 22f, y - 14f) - 6f, Mathf.Min(Len(x + 4f, y - 21f) - 5f, Len(x - 8f, y - 7f) - 4.5f)));
                case 1:   // mây sương + 2 vệt
                    d = Mathf.Min(Mathf.Min(Len(x + 18f, y - 8f) - 16f, Len(x - 2f, y - 18f) - 20f), Mathf.Min(Len(x - 22f, y - 7f) - 15f, UiSprites.RoundBox(x - 1f, y - 1f, 37f, 9f, 9f)));
                    return Mathf.Min(d, Mathf.Min(Seg(x, y, -32f, -20f, 22f, -20f, 4.5f), Seg(x, y, -16f, -35f, 34f, -35f, 4.5f)));
                case 2:   // 3 vệt gió cuộn
                    d = Mathf.Min(Seg(x, y, -40f, 8f, 16f, 8f, 4.6f), ArcLine(x, y, 16f, 21f, 13f, -1.571f, 2.5f, 4.6f));
                    d = Mathf.Min(d, Mathf.Min(Seg(x, y, -30f, -8f, 28f, -8f, 4.6f), ArcLine(x, y, 28f, -19f, 11f, -2.6f, 1.571f, 4.6f)));
                    return Mathf.Min(d, Mathf.Min(Seg(x, y, -40f, -24f, 2f, -24f, 4.6f), ArcLine(x, y, 2f, -33f, 9f, -2.6f, 1.571f, 4.6f)));
                case 3:   // cụm pha lê
                    d = Mathf.Min(Shard(x, y, -14f, -38f, 58f, 13f, -0.3f), Mathf.Min(Shard(x, y, 0f, -40f, 82f, 15f, 0.02f), Shard(x, y, 15f, -38f, 52f, 12f, 0.36f)));
                    return Mathf.Max(d, -(Mathf.Abs(x - 0.02f * (y + 40f) + 4f) - 1.4f + Mathf.Max(0f, Mathf.Abs(y) - 24f)));
                case 4:   // núi lửa phun
                    d = Mathf.Max(Slope(x, y + 40f, 0f, 9f, 44f, 48f, 0.75f), -y - 40f);
                    d = Mathf.Min(d, Mathf.Min(Teardrop(x, y - 30f, 9f), Mathf.Min(Teardrop((x + 21f) * 1.1f, y - 20f, 6f), Teardrop((x - 21f) * 1.1f, y - 20f, 6f))));
                    return Mathf.Max(d, -Seg(x, y, 2f, 2f, -6f, -22f, 3.6f));
                case 5:   // vũng lầy sủi bọt
                    d = Len(x / 42f, (y + 22f) / 16f) * 16f - 16f;
                    d = Mathf.Max(d, -(Mathf.Abs(Len((x + 4f) / 24f, (y + 21f) / 8f) * 8f - 8f) - 1.8f));
                    return Mathf.Min(d, Mathf.Min(Mathf.Abs(Len(x + 14f, y - 8f) - 10f) - 3.4f, Mathf.Min(Mathf.Abs(Len(x - 13f, y - 22f) - 13f) - 3.6f, Len(x + 8f, y - 34f) - 5f)));
                case 6:   // bông tuyết
                    for (int i = 0; i < 3; i++)
                    {
                        float a = i * 1.0472f + 1.5708f, ux = Mathf.Cos(a) * x + Mathf.Sin(a) * y, uy = -Mathf.Sin(a) * x + Mathf.Cos(a) * y;
                        ux = Mathf.Abs(ux);
                        uy = Mathf.Abs(uy);
                        d = Mathf.Min(d, Mathf.Min(Seg(ux, uy, 0f, 0f, 41f, 0f, 3.8f), Mathf.Min(Seg(ux, uy, 24f, 0f, 35f, 12f, 3.4f), Seg(ux, uy, 11f, 0f, 19f, 9f, 3f))));
                    }
                    return d;
                case 7:   // cát xoáy
                {
                    float r = Len(x, y * 1.5f), ang = Mathf.Atan2(y * 1.5f, x);
                    float arm = Mathf.Repeat(r - ang * 11f / Mathf.PI, 22f) - 11f;
                    return Mathf.Max(Mathf.Abs(arm) - 5f, r - 44f) * 0.75f;
                }
                case 8:   // đèn lồng
                    d = Mathf.Max(UiSprites.RoundBox(x, y + 6f, 21f, 25f, 9f), -UiSprites.RoundBox(x, y + 6f, 14f, 17f, 5f));
                    d = Mathf.Min(d, Mathf.Min(Tri(x, y, -26f, 19f, 26f, 19f, 0f, 40f), Box(x, y, 0f, -35f, 26f, 4.5f)));
                    return Mathf.Min(d, Mathf.Min(Mathf.Abs(Len(x, y - 38f) - 7f) - 2.6f, Teardrop(x, y + 9f, 7.5f)));
                default:   // mây + tia sét
                    d = Mathf.Min(Mathf.Min(Len(x + 17f, y - 16f) - 15f, Len(x - 2f, y - 24f) - 19f), Mathf.Min(Len(x - 21f, y - 15f) - 14f, UiSprites.RoundBox(x, y - 10f, 35f, 9f, 9f)));
                    return Mathf.Min(d, Mathf.Min(Tri(x, -y, -11f, 2f, 13f, 2f, -9f, 28f) , Tri(x, -y, -7f, 18f, 15f, 18f, -8f, 46f)));
            }
        }

        /// <summary>Cung tròn dày 2 × r quanh (cx, cy) bán kính rad, từ góc a0 tới a1.</summary>
        private static float ArcLine(float x, float y, float cx, float cy, float rad, float a0, float a1, float r)
        {
            float px = x - cx, py = y - cy, a = Mathf.Atan2(py, px);
            if (a < a0) a += Mathf.PI * 2f;
            if (a <= a1) return Mathf.Abs(Len(px, py) - rad) - r;
            return Mathf.Min(Len(px - Mathf.Cos(a0) * rad, py - Mathf.Sin(a0) * rad), Len(px - Mathf.Cos(a1) * rad, py - Mathf.Sin(a1) * rad)) - r;
        }

        /// <summary>Giọt nhọn đầu trên, bán kính r, tâm giọt ở gốc.</summary>
        private static float Teardrop(float x, float y, float r)
        {
            float t = Mathf.Clamp01(y / (r * 2.4f));
            return Mathf.Min(Len(x, y) - r, Mathf.Max(Mathf.Abs(x) - r * (1f - t) * 0.96f, Mathf.Max(-y, y - r * 2.4f)));
        }

        // ------------------------------------------------------------------ hình cơ bản (âm = bên trong)

        private static float Aa(float d) => Mathf.Clamp01(0.5f - d);
        private static float Len(float x, float y) => Mathf.Sqrt(x * x + y * y);
        private static float Box(float x, float y, float cx, float cy, float hx, float hy) => Mathf.Max(Mathf.Abs(x - cx) - hx, Mathf.Abs(y - cy) - hy);

        private static float Seg(float x, float y, float ax, float ay, float bx, float by, float r)
        {
            float px = x - ax, py = y - ay, dx = bx - ax, dy = by - ay;
            float h = Mathf.Clamp01((px * dx + py * dy) / Mathf.Max(1e-5f, dx * dx + dy * dy));
            return Len(px - dx * h, py - dy * h) - r;
        }

        /// <summary>Tam giác đáy ngang (x0..x1 ở y0, đỉnh xt, yt).</summary>
        private static float Tri(float x, float y, float x0, float y0, float x1, float y1, float xt, float yt)
        {
            if (y < y0) return y0 - y;
            float t = (y - y0) / Mathf.Max(1f, yt - y0);
            float l = x0 + (xt - x0) * t, r = x1 + (xt - x1) * t;
            return Mathf.Max(Mathf.Max(l - x, x - r) * 0.8f, y - yt);
        }

        /// <summary>Sườn dốc 2 bên quanh cx: đỉnh rộng 2 × top, đáy rộng 2 × foot, cao h, độ cong p (1 = thẳng).</summary>
        private static float Slope(float x, float y, float cx, float top, float foot, float h, float p)
        {
            float t = Mathf.Clamp01(1f - y / h);
            return Mathf.Max((Mathf.Abs(x - cx) - (top + (foot - top) * Mathf.Pow(t, 1f / Mathf.Max(0.1f, p)))) * 0.7f, y - h);
        }

        /// <summary>Mảnh nhọn (pha lê, đá, ngọn cỏ) mọc từ (cx, y0), cao h, nửa rộng w, nghiêng lean.</summary>
        private static float Shard(float x, float y, float cx, float y0, float h, float w, float lean)
        {
            float t = (y - y0) / h, mid = 0.62f;
            float half = t < mid ? w * (0.72f + 0.28f * t / mid) : w * (1f - (t - mid) / (1f - mid));
            return Mathf.Max(Mathf.Abs(x - cx - (y - y0) * lean) - half, Mathf.Max(y0 - y, y - y0 - h)) * 0.9f;
        }

        private static float Shroom(float x, float y, float cx, float h, float r)
        {
            float stem = Mathf.Max(Mathf.Abs(x - cx) - r * (0.2f + 0.1f * Mathf.Pow(Mathf.Clamp01(1f - y / h), 2f)), Mathf.Max(-y, y - h));
            float cap = Mathf.Max(Len((x - cx) / r, (y - h + r * 0.35f) / (r * 0.78f)) * r - r, h - r * 0.35f - y);
            return Mathf.Min(stem, cap);
        }

        private static float Tree(float x, float y, float cx, float y0, float r) =>
            Mathf.Min(Box(x, y, cx, y0 * 0.7f, r * 0.13f, y0 * 0.7f), Mathf.Min(Len(x - cx, y - y0 - r) - r, Mathf.Min(Len(x - cx - r * 0.7f, y - y0 - r * 0.6f) - r * 0.66f, Len(x - cx + r * 0.7f, y - y0 - r * 0.6f) - r * 0.66f)));

        private static float Pine(float x, float y, float cx, float y0, float h)
        {
            float d = Box(x, y, cx, y0 + h * 0.1f, h * 0.045f, h * 0.2f);
            for (int i = 0; i < 3; i++)
            {
                float by = y0 + h * (0.14f + 0.25f * i), w = h * (0.3f - 0.07f * i);
                d = Mathf.Min(d, Tri(x, y, cx - w, by, cx + w, by, cx, by + h * 0.42f));
            }
            return d;
        }

        private static float Palm(float x, float y, float cx, float h)
        {
            float d = Seg(x, y, cx, 0f, cx + 8f, h, 2.8f);
            for (int i = 0; i < 6; i++)
            {
                float a = 0.15f + i * 0.57f, ex = cx + 8f + Mathf.Cos(a) * 26f, ey = h + Mathf.Sin(a) * 14f - 8f;
                d = Mathf.Min(d, Mathf.Min(Seg(x, y, cx + 8f, h, (cx + 8f + ex) * 0.5f, h + Mathf.Sin(a) * 13f + 3f, 2.6f), Seg(x, y, (cx + 8f + ex) * 0.5f, h + Mathf.Sin(a) * 13f + 3f, ex, ey, 1.7f)));
            }
            return d;
        }

        private static float DeadTree(float x, float y, float cx, float h, float side)
        {
            float k = h / 128f;
            float d = Seg(x, y, cx, 0f, cx + 6f * side, h * 0.55f, 5.5f * k);
            d = Mathf.Min(d, Seg(x, y, cx + 6f * side, h * 0.55f, cx - 8f * side * k, h, 3.2f * k));
            d = Mathf.Min(d, Seg(x, y, cx + 4f * side, h * 0.45f, cx + 40f * side * k, h * 0.74f, 3f * k));
            d = Mathf.Min(d, Seg(x, y, cx + 40f * side * k, h * 0.74f, cx + 46f * side * k, h * 0.95f, 1.8f * k));
            d = Mathf.Min(d, Seg(x, y, cx + 28f * side * k, h * 0.65f, cx + 56f * side * k, h * 0.68f, 1.8f * k));
            d = Mathf.Min(d, Seg(x, y, cx + 5f * side, h * 0.58f, cx - 36f * side * k, h * 0.8f, 2.6f * k));
            d = Mathf.Min(d, Seg(x, y, cx - 24f * side * k, h * 0.73f, cx - 34f * side * k, h * 1.0f, 1.7f * k));
            return Mathf.Min(d, Seg(x, y, cx - 4f * side * k, h * 0.84f, cx + 18f * side * k, h * 1.02f, 1.7f * k));
        }
    }
}
