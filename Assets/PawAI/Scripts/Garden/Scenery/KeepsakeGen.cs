using System;
using System.Collections.Generic;
using System.Numerics;
using PawAI.Garden;
using Noise3 = PawAI.Pet.Noise;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    /// <summary>
    /// 12 kỷ vật bé ngậm về lúc đi dạo, dựng lưới thật (26/12, Dat gửi ảnh "mũi bé lỗi khi đi dạo": quả thông cũ là 1 viên nâu tròn dính ngay chóp mũi).
    /// Món có cuống thì bé ngậm NGANG cuống, món treo ra 1 bên má nên không che mũi và nhìn ra ngay là món gì; sỏi, vỏ ốc thì ngậm giữa miệng, nhỏ hơn mũi.
    /// Đơn vị = bán kính đầu bé, gốc = chỗ ngậm (ngay dưới mũi), +X ra má phải, +Y lên, +Z hướng mặt. Toàn màu đỉnh, không cần ảnh.
    /// </summary>
    public static class KeepsakeGen
    {
        /// <summary>Không món nào nhô lên quá mức này ở ngay dưới mũi (|x| nhỏ hơn <see cref="NoseHalf"/>): mũi cách chỗ ngậm 0,2.</summary>
        public const float NoseClear = 0.13f, NoseHalf = 0.2f;

        private static readonly Vector4 Bark = Pal.Hex("#6B4A30"), BarkLit = Pal.Hex("#8E6A48");

        /// <summary>`held` = kèm cuống ngang miệng; false = chỉ riêng món, tâm ở gốc (rơi dưới đất, vẽ trong sổ).</summary>
        public static MeshData Make(WalkKeepsake kind, bool held = true)
        {
            var m = new MeshData("Keepsake" + kind);
            switch (kind)
            {
                case WalkKeepsake.MapleLeaf:
                    if (held) Stem(m, Pal.Hex("#9A4A2A"), 0.02f, V(-0.2f, 0f, 0.02f), V(0f, 0.012f, 0.045f), V(0.24f, -0.01f, 0.02f), V(0.42f, -0.07f, -0.02f));
                    Maple(m, held ? Place(0.42f, -0.07f, -0.02f, -112f) : Place(0f, -0.26f, 0f, 0f), 0.52f);
                    break;
                case WalkKeepsake.PineNeedle:
                    Needles(m, held ? Matrix4x4.Identity : Matrix4x4.CreateTranslation(-0.2f, 0f, 0f));
                    break;
                case WalkKeepsake.RoundPebble:
                    Pebble(m, held ? V(0f, -0.045f, 0.05f) : default, V(0.15f, 0.095f, 0.12f), Pal.Hex("#7F7A74"), Pal.Hex("#A8A29A"), 3);
                    break;
                case WalkKeepsake.WhitePebble:
                    Pebble(m, held ? V(0f, -0.04f, 0.05f) : default, V(0.14f, 0.09f, 0.11f), Pal.Hex("#DAD5CB"), Pal.Hex("#FBF9F4"), 8);
                    break;
                case WalkKeepsake.DuckFeather:
                    Feather(m, held ? Matrix4x4.Identity : Matrix4x4.CreateTranslation(-0.3f, 0f, 0f));
                    break;
                case WalkKeepsake.Pinecone:
                    if (held)
                    {
                        Twig(m, 0.03f, V(-0.24f, 0.02f, 0f), V(0f, 0.01f, 0.05f), V(0.28f, 0.03f, 0.02f), V(0.44f, -0.03f, -0.02f));
                        Tuft(m, V(-0.2f, 0.02f, 0.01f), V(-1f, -0.25f, 0.1f), 0.22f, 9, 5);
                    }
                    Pinecone(m, held ? Place(0.44f, -0.03f, -0.02f, 172f, 0.86f) : Matrix4x4.CreateTranslation(0f, -0.2f, 0f));
                    break;
                case WalkKeepsake.DryDandelion:
                    if (held) Stem(m, Pal.Hex("#86A862"), 0.018f, V(-0.3f, -0.05f, -0.03f), V(0f, 0.005f, 0.045f), V(0.26f, 0.03f, 0.02f), V(0.48f, 0.06f, -0.02f));
                    Dandelion(m, held ? V(0.48f, 0.06f, -0.02f) : default, 0.2f);
                    break;
                case WalkKeepsake.SnailShell:
                    Snail(m, held ? V(0f, -0.06f, 0.08f) : default, 0.15f);
                    break;
                case WalkKeepsake.PressedFlower:
                    if (held)
                    {
                        Stem(m, Pal.Hex("#5F8F45"), 0.018f, V(-0.32f, -0.06f, -0.04f), V(0f, 0.005f, 0.045f), V(0.26f, -0.02f, 0.03f), V(0.42f, -0.06f, 0.02f));
                        Leaf(m, V(-0.14f, -0.02f, 0.03f), V(-0.5f, -1f, 0.3f), Vector3.UnitZ, 0.2f, 0.045f, Pal.Hex("#4F7F3A"), Pal.Hex("#86B25C"));
                    }
                    Flower(m, held ? V(0.43f, -0.06f, 0.03f) : default, held ? Vector3.Normalize(V(0.45f, 0.1f, 1f)) : Vector3.UnitZ, 0.17f);
                    break;
                case WalkKeepsake.WillowTwig:
                    Willow(m, held ? Matrix4x4.Identity : Matrix4x4.CreateTranslation(-0.1f, 0.15f, 0f));
                    break;
                case WalkKeepsake.Acorn:
                    if (held)
                    {
                        Twig(m, 0.026f, V(-0.22f, 0.01f, 0f), V(0f, 0.008f, 0.05f), V(0.26f, 0.03f, 0.03f), V(0.38f, 0.01f, 0f));
                        OakLeaf(m, V(0.3f, 0.03f, 0.01f), V(1f, 0.55f, -0.15f), 0.34f);
                        Acorn(m, Place(0.28f, 0.02f, 0.04f, 178f, 0.9f));
                        Acorn(m, Place(0.4f, 0.01f, 0f, -150f, 0.82f));
                    }
                    else Acorn(m, Matrix4x4.CreateTranslation(0f, -0.13f, 0f));
                    break;
                case WalkKeepsake.GlowStone:
                    Crystal(m, held ? V(0f, -0.05f, 0.06f) : default);
                    break;
                default:
                    Pebble(m, default, V(0.12f, 0.09f, 0.1f), Pal.Hex("#B8B0A0"), Pal.Hex("#D8D0C0"), 1);
                    break;
            }
            return m;
        }

        // ------------------------------------------------------------------ từng món (trục +Y = từ cuống ra ngọn)

        private static void Maple(MeshData m, Matrix4x4 xf, float size)
        {
            // viền lá phong 5 thuỳ (nửa phải, đơn vị = chiều dài lá, gốc ở cuống)
            var half = new[]
            {
                new Vector2(0.03f, 0.02f), new Vector2(0.2f, -0.06f), new Vector2(0.24f, 0.05f), new Vector2(0.46f, 0.12f), new Vector2(0.4f, 0.22f), new Vector2(0.62f, 0.44f),
                new Vector2(0.47f, 0.45f), new Vector2(0.44f, 0.56f), new Vector2(0.24f, 0.44f), new Vector2(0.28f, 0.7f), new Vector2(0.17f, 0.68f), new Vector2(0f, 1f),
            };
            Vector4 dark = Pal.Hex("#B5341F"), lit = Pal.Hex("#F07A35"), vein = Pal.Hex("#8E2B1C");
            var rim = new List<Vector3>();
            for (int i = half.Length - 1; i >= 0; i--) rim.Add(Curl(new Vector2(-half[i].X, half[i].Y)));
            for (int i = 0; i < half.Length - 1; i++) rim.Add(Curl(half[i]));
            Vector3 Curl(Vector2 p) => new Vector3(p.X, p.Y, 0.22f * p.X * p.X - 0.1f * p.Y * p.Y + 0.03f * (float)Math.Sin(p.X * 14f)) * size;   // hơi cong như lá khô
            Fan(m, xf, new Vector3(0f, 0.3f * size, -0.015f * size), rim, p => Pal.Lerp(lit, dark, Clamp01(1.5f * new Vector2(p.X, p.Y - 0.3f * size).Length() / size)), lit);
            foreach (Vector2 tip in new[] { half[5], half[11], new Vector2(-half[5].X, half[5].Y), half[3], new Vector2(-half[3].X, half[3].Y) })
                Vein(m, xf, V(0f, 0.02f * size, 0.006f), Curl(tip * 0.88f) + V(0f, 0f, 0.008f), 0.012f * size, vein);
        }

        private static void Needles(MeshData m, Matrix4x4 xf)
        {
            Tube(m, xf, Pal.Hex("#5E432C"), Pal.Hex("#7C5C3E"), new[] { V(-0.16f, 0f, 0.02f), V(-0.06f, 0f, 0.045f), V(0.02f, 0f, 0.045f) }, new[] { 0.022f, 0.028f, 0.02f }, 6);
            for (int i = 0; i < 7; i++)
            {
                float a = (i - 3f) / 3f, up = 0.09f * a, back = -0.06f - 0.05f * (float)Math.Cos(i * 2.4f);
                Vector4 c = Pal.Lerp(Pal.Hex("#3F6B34"), Pal.Hex("#7DA850"), Rand(i, 2, 61));
                Tube(m, xf, c, Pal.Mul(c, 1.2f), new[] { V(0f, 0f, 0.045f), V(0.28f, up * 0.8f, 0.04f), V(0.66f + 0.06f * Rand(i, 5, 61), up * 1.9f - 0.04f, back) }, new[] { 0.011f, 0.012f, 0.004f }, 4);
            }
        }

        private static void Pebble(MeshData m, Vector3 at, Vector3 r, Vector4 dark, Vector4 lit, int seed)
        {
            var off = new Vector3(seed * 3.1f, 0f, 0f);
            Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(at), r, 3, d => 1f + 0.09f * (Noise3.Fbm(d * 1.3f + off, 2) - 0.5f),
                       (p, n) => Pal.WithA(Pal.Lerp(dark, lit, Clamp01(0.45f + 0.35f * n.Y + 1.1f * (Noise3.Fbm(p * 26f + off, 3) - 0.5f))), 0f), extra: new Vector4(0.55f, 0f, 0f, 0f));
        }

        private static void Feather(MeshData m, Matrix4x4 xf)
        {
            // lông vũ dài cong nhẹ: ống trắng, phiến lông nâu xám có dải xanh biếc như cánh vịt
            const int n = 13;
            Vector4 brown = Pal.Hex("#7E6A58"), pale = Pal.Hex("#CDBFAE"), teal = Pal.Hex("#2F7F9A"), white = Pal.Hex("#F6F1E8");
            Vector3 At(float t) => V(-0.16f + 0.86f * t, 0.1f * t * t - 0.02f * t, 0.045f - 0.14f * t * t);
            var quill = new List<Vector3>();
            for (int i = 0; i < n; i++) quill.Add(At(i / (n - 1f)));
            Tube(m, xf, white, Pal.Hex("#E4DACB"), quill, Taper(n, 0.013f, 0.003f), 5);
            for (int s = -1; s <= 1; s += 2)
            {
                float Wide(float t) => t < 0.22f ? 0f : (s > 0 ? 0.075f : 0.115f) * (float)Math.Pow(Math.Max(0.0, Math.Sin(Pi * Clamp01((t - 0.2f) / 0.83f))), 0.6);
                Vector4 Tone(float t, float u) => Pal.Lerp(t > 0.42f && t < 0.62f ? teal : t > 0.62f && t < 0.68f ? white : brown, pale, 0.45f * u + (t > 0.9f ? 0.3f : 0f));
                for (int i = 0; i + 1 < n; i++)
                {
                    float a = i / (n - 1f), b = (i + 1) / (n - 1f), nick = i == 8 && s < 0 ? 0.35f : 1f;   // 1 chỗ lông tách cho thật
                    Vector3 pa = At(a), pb = At(b), oa = pa + V(-0.03f, s * Wide(a), 0.01f), ob = pb + V(-0.03f * nick, s * Wide(b) * nick, 0.01f);
                    if (Wide(b) <= 0f) continue;
                    Sheet(m, xf, pa, oa, ob, pb, Tone(a, 0f), Tone(a, 1f), Tone(b, 1f), Tone(b, 0f));
                }
            }
        }

        private static void Pinecone(MeshData m, Matrix4x4 xf)
        {
            const float len = 0.4f, wide = 0.15f;
            Vector4 dark = Pal.Hex("#4A2F1C"), mid = Pal.Hex("#8A5E3A"), tip = Pal.Hex("#C79A66");
            float R(float t) => wide * (float)Math.Pow(Math.Sin(Pi * (0.12f + 0.84f * t)), 0.8) * (1.1f - 0.4f * t);
            Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(0f, 0.5f * len, 0f) * xf, V(wide * 0.62f, len * 0.5f, wide * 0.62f), 1, null, Shapes.Flat(Pal.WithA(dark, 0f)));
            const int n = 58;
            for (int i = 0; i < n; i++)   // vảy xếp xoắn ốc, mở ra ngoài
            {
                float t = (i + 0.5f) / n, a = i * 2.39996f, r = R(t), s = 0.075f * (1.15f - 0.55f * t);
                var o = new Vector3((float)Math.Cos(a), 0f, (float)Math.Sin(a));
                Vector3 side = Vector3.Cross(Vector3.UnitY, o), root = V(0f, t * len * 0.94f, 0f) + o * (0.35f * r);
                Vector3 end = V(0f, t * len * 0.94f + 0.05f + 0.03f * t, 0f) + o * r;
                Sheet(m, xf, root - side * (0.35f * s), end - side * (0.62f * s), end + side * (0.62f * s), root + side * (0.35f * s), dark, mid, mid, dark);
                Sheet(m, xf, end - side * (0.62f * s), end + o * (0.22f * s) + V(0f, 0.3f * s, 0f) - side * (0.25f * s), end + o * (0.22f * s) + V(0f, 0.3f * s, 0f) + side * (0.25f * s), end + side * (0.62f * s), mid, tip, tip, mid);
            }
        }

        private static void Dandelion(MeshData m, Vector3 at, float r)
        {
            Vector4 seed = Pal.Hex("#9A8260"), silk = Pal.Hex("#FBF9F2");
            Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(at), new Vector3(0.18f * r), 1, null, Shapes.Flat(Pal.WithA(seed, 0f)));
            const int n = 64;
            for (int i = 0; i < n; i++)
            {
                float y = 1f - 2f * (i + 0.5f) / n, a = i * 2.39996f, q = (float)Math.Sqrt(1f - y * y);
                var o = new Vector3(q * (float)Math.Cos(a), y, q * (float)Math.Sin(a));
                Vector3 side = Vector3.Normalize(Vector3.Cross(o, Math.Abs(o.Y) < 0.9f ? Vector3.UnitY : Vector3.UnitX)), up = Vector3.Cross(side, o), hub = at + o * (0.72f * r);
                Tube(m, Matrix4x4.Identity, seed, silk, new[] { at + o * (0.16f * r), hub }, new[] { 0.004f, 0.003f }, 3);
                for (int k = 0; k < 5; k++)   // chùm tơ xoè như dù
                {
                    float b = k * 2f * Pi / 5f + i;
                    Vector3 d = side * (float)Math.Cos(b) + up * (float)Math.Sin(b), e = hub + o * (0.28f * r) + d * (0.2f * r), w = Vector3.Cross(o, d) * (0.026f * r);
                    Sheet(m, Matrix4x4.Identity, hub, e - w, e + w, hub, silk, silk, silk, silk);
                }
            }
        }

        private static void Snail(MeshData m, Vector3 at, float r)
        {
            // vỏ ốc cuộn 2,4 vòng, mặt xoắn quay ra trước
            const int n = 46;
            Vector4 dark = Pal.Hex("#8A5F3C"), lit = Pal.Hex("#E8CFA4");
            var path = new List<Vector3>();
            var radii = new List<float>();
            for (int i = 0; i < n; i++)
            {
                float t = i / (n - 1f), a = -2.4f * 2f * Pi * t - 0.4f, k = (float)Math.Pow(1f - t, 1.25);
                path.Add(at + V((float)Math.Cos(a) * 0.62f * r * k, (float)Math.Sin(a) * 0.62f * r * k, 0.42f * r * t));
                radii.Add(r * (0.05f + 0.36f * k));
            }
            Shapes.Tube(m, SceneryMat.Solid, path, radii, 9, (p, nr) => Pal.WithA(Pal.Lerp(dark, lit, Clamp01(0.55f + 0.4f * (float)Math.Sin(p.Y * 40f) + 0.2f * nr.Z)), 0f),
                        capStart: true, capEnd: true, extra: new Vector4(0.6f, 0f, 0f, 0f));
        }

        private static void Flower(MeshData m, Vector3 at, Vector3 face, float r)
        {
            Vector3 side = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, face)), up = Vector3.Cross(face, side);
            Vector4 deep = Pal.Hex("#D9568C"), pale = Pal.Hex("#FBC6DA"), gold = Pal.Hex("#F5C63C");
            for (int i = 0; i < 6; i++)
            {
                float a = i * 2f * Pi / 6f + 0.3f;
                Vector3 d = side * (float)Math.Cos(a) + up * (float)Math.Sin(a);
                Leaf(m, at + d * (0.12f * r) - face * (0.02f * r), d + 0.22f * face, face, 0.95f * r, 0.36f * r, deep, pale, round: true);
            }
            Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(at + face * (0.06f * r)), new Vector3(0.24f * r), 2, d => 1f + 0.14f * (Noise3.Fbm(d * 6f, 2) - 0.5f),
                       (p, n) => Pal.WithA(Pal.Mul(gold, 0.85f + 0.3f * Clamp01(Vector3.Dot(n, face))), 0f));
        }

        private static void Willow(MeshData m, Matrix4x4 xf)
        {
            // cành liễu mềm ngậm giữa, 2 đầu rủ xuống 2 bên má
            var path = new List<Vector3>();
            for (int i = 0; i <= 12; i++)
            {
                float x = Lerp(-0.42f, 0.66f, i / 12f);
                path.Add(V(x, 0.01f - 0.75f * x * x, 0.045f - 0.32f * x * x));
            }
            Tube(m, xf, Pal.Hex("#7A6A3C"), Pal.Hex("#A8964E"), path, Taper(path.Count, 0.017f, 0.007f), 5);
            for (int i = 0; i <= 12; i++)
            {
                if (Math.Abs(path[i].X) < 0.13f) continue;   // chừa chỗ ngậm
                Vector3 along = Vector3.Normalize(path[Math.Min(12, i + 1)] - path[Math.Max(0, i - 1)]) * Math.Sign(path[i].X);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 at = Vector3.Transform(path[i], xf), d = along * 0.7f + V(0f, -0.75f, 0.25f * s);
                    Leaf(m, at, d, V(0.2f * s, 0.3f, 1f), 0.21f + 0.05f * Rand(i, s + 3, 67), 0.026f, Pal.Hex("#5F8C3C"), Pal.Hex("#A9CC70"));
                }
            }
        }

        private static void Acorn(MeshData m, Matrix4x4 xf)
        {
            // +Y: từ cuống (mũ) ra chóp hạt
            Vector4 nut = Pal.Hex("#A8682E"), nutLit = Pal.Hex("#DDA056"), cap = Pal.Hex("#5E452C"), capLit = Pal.Hex("#94744E");
            Tube(m, xf, cap, capLit, new[] { V(0f, 0f, 0f), V(0.004f, 0.05f, 0f) }, new[] { 0.014f, 0.018f }, 6);
            Shapes.Lathe(m, SceneryMat.Solid, xf, new[] { new Vector2(0.075f, 0.1f), new Vector2(0.088f, 0.15f), new Vector2(0.084f, 0.21f), new Vector2(0.062f, 0.262f), new Vector2(0.026f, 0.293f), new Vector2(0.01f, 0.315f), new Vector2(0f, 0.32f) }, 14,
                         (p, n) => Pal.WithA(Pal.Lerp(nut, nutLit, Clamp01(0.4f + 0.5f * (float)Math.Sin(Math.Atan2(p.Z, p.X) * 9f) * 0.25f + 0.35f * n.Y)), 0f), new Vector4(0.7f, 0f, 0f, 0f));
            Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(0f, 0.095f, 0f) * xf, V(0.104f, 0.062f, 0.104f), 3,
                       d => 1f + 0.07f * (float)(Math.Sin(Math.Atan2(d.Z, d.X) * 10f + d.Y * 9f) * Math.Sin(d.Y * 16f)),
                       (p, n) => Pal.WithA(Pal.Lerp(cap, capLit, Clamp01(9f * (new Vector2(p.X, p.Z).Length() - 0.06f) + 0.3f)), 0f));
        }

        private static void OakLeaf(MeshData m, Vector3 at, Vector3 dir, float len)
        {
            Vector3 d = Vector3.Normalize(dir), n = Vector3.Normalize(Vector3.UnitZ - d * d.Z), side = Vector3.Cross(n, d);
            var rim = new List<Vector3>();
            const int k = 22;
            float W(float t) => len * 0.24f * (float)Math.Sin(Pi * Math.Pow(t, 0.75)) * (1f + 0.32f * (float)Math.Cos(t * 4f * 2f * Pi));   // thuỳ tròn kiểu lá sồi
            Vector3 P(float t, float s) => at + d * (len * t) + side * (s * W(t)) + n * (-0.25f * len * t * t + 0.4f * W(t) * W(t) / len);
            for (int i = 0; i <= k; i++) rim.Add(P(i / (float)k, 1f));
            for (int i = k - 1; i > 0; i--) rim.Add(P(i / (float)k, -1f));
            Vector4 dark = Pal.Hex("#7E6A2C"), lit = Pal.Hex("#C9A548");
            for (int i = 0; i < k; i++)
            for (int s = -1; s <= 1; s += 2)
            {
                float a = i / (float)k, b = (i + 1) / (float)k;
                Vector3 ma = at + d * (len * a) - n * (0.25f * len * a * a), mb = at + d * (len * b) - n * (0.25f * len * b * b);
                Sheet(m, Matrix4x4.Identity, ma, P(a, s), P(b, s), mb, dark, lit, lit, dark);
            }
        }

        private static void Crystal(MeshData m, Vector3 at)
        {
            Vector4 ice = Pal.Hex("#9FD8FF"), white = Pal.Hex("#F2FBFF");
            var glow = new Vector4(0.9f, 0.55f, 0f, 0f);
            Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateRotationZ(0.5f) * Matrix4x4.CreateTranslation(at), V(0.13f, 0.1f, 0.1f), 1, d => 0.9f + 0.22f * Noise3.Fbm(d * 2.3f, 2),
                       (p, n) => Pal.WithA(Pal.Lerp(ice, white, Clamp01(0.5f + 0.5f * n.Y)), 0f), smooth: false, extra: glow);
        }

        // ------------------------------------------------------------------ đồ nghề

        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        /// <summary>Đặt món (trục +Y từ cuống ra ngọn) ở `x,y,z`, xoay `tilt` độ quanh trục Z (−90 = chĩa sang +X, 180 = treo thẳng xuống).</summary>
        private static Matrix4x4 Place(float x, float y, float z, float tilt, float scale = 1f) =>
            Matrix4x4.CreateScale(scale) * Matrix4x4.CreateRotationZ(tilt * Pi / 180f) * Matrix4x4.CreateTranslation(x, y, z);

        private static float[] Taper(int n, float a, float b)
        {
            var r = new float[n];
            for (int i = 0; i < n; i++) r[i] = Lerp(a, b, i / (n - 1f));
            return r;
        }

        private static void Tube(MeshData m, Matrix4x4 xf, Vector4 dark, Vector4 lit, IReadOnlyList<Vector3> path, IReadOnlyList<float> radii, int sides)
        {
            var at = new Vector3[path.Count];
            for (int i = 0; i < at.Length; i++) at[i] = Vector3.Transform(path[i], xf);
            Shapes.Tube(m, SceneryMat.Solid, at, radii, sides, (p, n) => Pal.WithA(Pal.Lerp(dark, lit, Clamp01(0.5f + 0.5f * n.Y)), 0f), capStart: true, capEnd: true);
        }

        private static void Stem(MeshData m, Vector4 c, float r, params Vector3[] path) => Tube(m, Matrix4x4.Identity, Pal.Mul(c, 0.8f), Pal.Mul(c, 1.15f), Smooth(path), Taper(9, r, r * 0.75f), 6);

        private static void Twig(MeshData m, float r, params Vector3[] path) => Tube(m, Matrix4x4.Identity, Bark, BarkLit, Smooth(path), Taper(9, r, r * 0.7f), 7);

        /// <summary>Đường cong mượt qua 4 điểm, 9 mốc.</summary>
        private static Vector3[] Smooth(Vector3[] p)
        {
            var o = new Vector3[9];
            for (int i = 0; i < 9; i++)
            {
                float t = i / 8f * (p.Length - 1);
                int k = Math.Min(p.Length - 2, (int)t);
                Vector3 a = p[Math.Max(0, k - 1)], b = p[k], c = p[k + 1], d = p[Math.Min(p.Length - 1, k + 2)];
                float u = t - k;
                o[i] = 0.5f * (2f * b + (c - a) * u + (2f * a - 5f * b + 4f * c - d) * (u * u) + (3f * b - a - 3f * c + d) * (u * u * u));
            }
            return o;
        }

        private static void Tuft(MeshData m, Vector3 at, Vector3 dir, float len, int n, int seed)
        {
            Vector3 d = Vector3.Normalize(dir);
            for (int i = 0; i < n; i++)
            {
                Vector3 o = Vector3.Normalize(d + 0.75f * V(Rand(i, 1, seed) - 0.5f, Rand(i, 2, seed) - 0.5f, Rand(i, 3, seed) - 0.5f));
                Vector4 c = Pal.Lerp(Pal.Hex("#3F6B34"), Pal.Hex("#7DA850"), Rand(i, 4, seed));
                Tube(m, Matrix4x4.Identity, c, Pal.Mul(c, 1.2f), new[] { at, at + o * len }, new[] { 0.009f, 0.004f }, 3);
            }
        }

        private static void Vein(MeshData m, Matrix4x4 xf, Vector3 a, Vector3 b, float r, Vector4 c) => Tube(m, xf, c, c, new[] { a, b }, new[] { r, r * 0.4f }, 4);

        /// <summary>1 lá / cánh hoa mỏng có gân giữa lõm: gốc `at`, dài theo `dir`, mặt quay về `face`.</summary>
        private static void Leaf(MeshData m, Vector3 at, Vector3 dir, Vector3 face, float len, float half, Vector4 dark, Vector4 lit, bool round = false)
        {
            Vector3 d = Vector3.Normalize(dir), n = Vector3.Normalize(face - d * Vector3.Dot(face, d)), side = Vector3.Cross(n, d);
            const int k = 6;
            float W(float t) => half * (float)Math.Pow(Math.Max(0.0, Math.Sin(Pi * Math.Pow(Clamp01(t), round ? 1.5 : 0.8))), round ? 0.7 : 1.0)   /* sin(π) làm tròn ra số âm: mũ lẻ thành NaN, trắng cả màn */;
            Vector3 Mid(float t) => at + d * (len * t) - n * (0.18f * len * t * t);
            for (int i = 0; i < k; i++)
            for (int s = -1; s <= 1; s += 2)
            {
                float a = i / (float)k, b = (i + 1) / (float)k;
                Sheet(m, Matrix4x4.Identity, Mid(a), Mid(a) + side * (s * W(a)) + n * (0.25f * W(a)), Mid(b) + side * (s * W(b)) + n * (0.25f * W(b)), Mid(b),
                      Pal.Lerp(dark, lit, 0.7f * a), Pal.Lerp(dark, lit, 0.35f + 0.65f * a), Pal.Lerp(dark, lit, 0.35f + 0.65f * b), Pal.Lerp(dark, lit, 0.7f * b));
            }
        }

        /// <summary>Quạt tam giác quanh `c` theo viền kín `rim`, 2 mặt.</summary>
        private static void Fan(MeshData m, Matrix4x4 xf, Vector3 c, List<Vector3> rim, Func<Vector3, Vector4> paint, Vector4 mid)
        {
            for (int i = 0; i < rim.Count; i++)
            {
                Vector3 a = rim[i], b = rim[(i + 1) % rim.Count];
                Sheet(m, xf, c, a, b, c, mid, paint(a), paint(b), mid);
            }
        }

        /// <summary>Miếng mỏng 4 góc nhìn được từ 2 phía (vật liệu Solid chỉ vẽ mặt trước nên dựng 2 mặt).</summary>
        private static void Sheet(MeshData m, Matrix4x4 xf, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector4 ca, Vector4 cb, Vector4 cc, Vector4 cd)
        {
            a = Vector3.Transform(a, xf);
            b = Vector3.Transform(b, xf);
            c = Vector3.Transform(c, xf);
            d = Vector3.Transform(d, xf);
            Vector3 n = Vector3.Cross(b - a, c - a) + Vector3.Cross(c - a, d - a);
            if (n.LengthSquared() < 1e-16f) return;
            n = Vector3.Normalize(n);
            for (int s = 1; s >= -1; s -= 2)
            {
                int i = m.AddVertex(a, n * s, Pal.WithA(ca, 0f)), j = m.AddVertex(b, n * s, Pal.WithA(cb, 0f)), k = m.AddVertex(c, n * s, Pal.WithA(cc, 0f)), l = m.AddVertex(d, n * s, Pal.WithA(cd, 0f));
                if (s > 0) m.AddQuad(SceneryMat.Solid, i, j, k, l);
                else m.AddQuad(SceneryMat.Solid, l, k, j, i);
            }
        }
    }
}
