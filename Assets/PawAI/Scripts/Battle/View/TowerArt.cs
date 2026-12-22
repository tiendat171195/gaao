using System;
using System.Collections.Generic;
using PawAI.Core.Unity;
using UnityEngine;

namespace PawAI.Battle.View
{
    /// <summary>
    /// Hình vẽ bằng code cho giao diện tháp (22/12, không cần file ảnh): biểu tượng 10 chủ đề, dải mờ. Màu trắng, tô bằng Image.color; dựng lần đầu dùng rồi giữ lại.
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

        /// <summary>Mờ dần từ trên (đặc) xuống dưới (trong).</summary>
        public static Sprite FadeDown() => Get("fadeDown", 4, 64, (x, y) =>
        {
            float t = Mathf.Clamp01((y + 32f) / 64f);
            return t * t * (3f - 2f * t);
        });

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
    }
}
