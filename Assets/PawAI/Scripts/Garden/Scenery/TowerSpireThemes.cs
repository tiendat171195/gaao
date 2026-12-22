using System;
using System.Collections.Generic;
using System.Numerics;
using Noise3 = PawAI.Pet.Noise;
using static PawAI.Garden.Scenery.ArenaKit;
using static PawAI.Garden.Scenery.TowerSpireMath;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    /// <summary>Đồ trang trí thân tháp + bệ + đảo bay xa theo 10 chủ đề của Leo tháp.</summary>
    public static partial class TowerSpire
    {
        private sealed partial class Builder
        {
            // ------------------------------------------------------------------ cửa sổ, ô khắc

            /// <summary>Cửa sổ vòm nhỏ có khung đá + bệ, kính sáng (tối đi khi đoạn tường còn khóa).</summary>
            private void Window(float a, float y, int id, float s = 1f)
            {
                float half = 0.2f * s, spring = 0.42f * s;
                Frame w = Frame.Wall(a, y);
                _holes.Add(new Vector4(a, y - 0.02f, y + spring + half * 0.9f, half + 0.01f));
                int from = _m.VertexCount;
                ArchFrame(_m, w, half, spring, 0.12f * s, 0.14f, 2, 5, Pal.Mul(_st.Curb, 1.04f), id + 300, 1.25f);
                Brick(_m, w, Rect(-half - 0.17f * s, -0.12f * s, half + 0.17f * s, -0.005f), -0.02f, 0.2f, 0.03f, Pal.Mul(_st.Curb, 1.1f), _ex, 0.8f * _st.Cover0);
                Vector4 hot = _b == 8 || _b == 3 ? Pal.Lerp(C(_look.GlowA), White, 0.25f) : C("#FFD28A"), low = _b == 8 || _b == 3 ? Pal.Mul(C(_look.GlowA), 0.7f) : C("#D9742F");
                bool on = Rand(id, _seed, 901) > 0.22f;
                Pane(_m, w, ArchShape(half, spring, 5), new Vector2(0f, spring * 0.5f), 0.005f, p => on ? Pal.Lerp(hot, low, Clamp01(Math.Abs(p.X) * 2f + p.Y * 0.6f)) : C("#1C1A2C"), p => on ? 1.25f : 0.35f);
                Brick(_m, w, Rect(-0.018f, 0f, 0.018f, spring + half * 0.9f), 0.0f, 0.03f, 0.008f, _iron, default);
                Brick(_m, w, Rect(-half, spring * 0.62f, half, spring * 0.62f + 0.035f), 0.0f, 0.03f, 0.008f, _iron, default);
                Tag(_m, from, TagAt(y + 0.3f));
                if (!on || !Lit(TagAt(y + 0.3f))) return;
                Halo(w.P(0f, spring * 0.6f, 0.3f), 0.55f * s, 0.7f * s, 0, hot, 0.36f);
                Glow(w.P(0f, spring * 0.6f, 0.45f), 1f, _b == 8 || _b == 3 ? 0.45f : 0f, _b == 8 || _b == 3 ? 0f : 0.45f);
            }

            /// <summary>Ô tròn khắc biểu tượng chủ đề, nét sáng.</summary>
            private void Medal(float a, float y, float r, int id)
            {
                Frame w = Frame.Wall(a, y);
                Vector2[] Poly(float q)
                {
                    var p = new Vector2[16];
                    for (int i = 0; i < p.Length; i++) p[i] = Polar(q, (i + 0.5f) / p.Length * 2f * Pi);
                    return p;
                }
                
                int from = _m.VertexCount;
                Brick(_m, w, Poly(r), -0.02f, 0.13f, 0.05f, Pal.Mul(_st.Curb, 1.08f), _ex, 0.6f * _st.Cover0);
                Brick(_m, w, Poly(r * 0.82f), 0.12f, 0.1f, 0.03f, Pal.Mul(_st.Medal, 0.62f), _ex);
                var mark = new MeshData();
                Emblem(mark, _b, r * 0.56f, 0f, C(_look.GlowA), 1.35f, 0.06f);
                _m.Append(mark, w.OnFace(0f, 0f, 0.112f, 1f));
                Tag(_m, from, TagAt(y));
                Glow(w.P(0f, 0f, 0.4f), r * 1.9f, 0.5f, 0f);
            }

            /// <summary>Dây leo / rêu / vải rách rủ dọc tường (2 mặt, lay nhẹ).</summary>
            private void Vine(in Frame w, float x, float y, float len, float width, Vector4 col, int seed, float z = 0.13f)
            {
                int start = _m.VertexCount;
                const int seg = 6;
                for (int i = 0; i <= seg; i++)
                {
                    float t = i / (float)seg, hw = width * (0.5f + 0.35f * (float)Math.Sin(i * 2.4f + seed)) * (1f - 0.75f * t), cx = x + 0.08f * (float)Math.Sin(t * 4f + seed);
                    Vector4 c = Pal.WithA(Pal.Mul(col, 0.7f + 0.55f * Rand(seed, i, 903)), 0.25f * t);
                    _m.AddVertex(w.P(cx - hw, y - len * t, z), w.N(cx, -0.5f, 0.35f, 1f), c, default, new Vector4(0.02f, 0f, 0f, 0f));
                    _m.AddVertex(w.P(cx + hw, y - len * t - 0.05f, z + 0.03f), w.N(cx, 0.5f, 0.35f, 1f), c, default, new Vector4(0.02f, 0f, 0f, 0f));
                }
                for (int i = 0; i < seg; i++)
                {
                    int q = start + i * 2;
                    _m.AddQuad(SceneryMat.Grass, q, q + 2, q + 3, q + 1);
                }
            }

            /// <summary>Mảng lá thường xuân: nhiều lá nhỏ bám tường quanh 1 đường cong.</summary>
            private void Ivy(in Frame w, float x0, float y0, float x1, float y1, int leaves, Vector4 col, int seed, Vector4? flower = null)
            {
                for (int i = 0; i < leaves; i++)
                {
                    float t = Rand(seed, i, 905), s = 0.075f + 0.07f * Rand(seed, i, 906), spin = Rand(seed, i, 907) * 6.3f;
                    float x = Lerp(x0, x1, t) + 0.16f * (float)Math.Sin(t * 7f + seed) + 0.32f * (Rand(seed, i, 908) - 0.5f), y = Lerp(y0, y1, t) + 0.28f * (Rand(seed, i, 909) - 0.5f);
                    bool bloom = flower.HasValue && i % 6 == 0;
                    Vector4 c = bloom ? flower.Value : Pal.Mul(col, 0.6f + 0.8f * Rand(seed, i, 910));
                    if (bloom) s *= 0.75f;
                    float z = 0.1f + 0.05f * Rand(seed, i, 911);
                    var ex = new Vector4(0.05f, bloom ? 0.25f : 0f, 0f, 0f);
                    int q = _m.VertexCount;
                    for (int k = 0; k < 4; k++)
                    {
                        float a = spin + k * Pi * 0.5f, l = k % 2 == 0 ? s : s * 0.62f;
                        _m.AddVertex(w.P(x + (float)Math.Cos(a) * l, y + (float)Math.Sin(a) * l, z + (k % 2 == 0 ? 0.035f : 0f)), w.N(x, (float)Math.Cos(a) * 0.5f, 0.4f + 0.4f * (float)Math.Sin(a), 1f), Pal.WithA(Pal.Mul(c, k == 0 ? 1.2f : 0.9f), 0.04f), default, ex);
                    }
                    TriOut(_m, SceneryMat.Solid, q, q + 1, q + 2, w.N(x, 0f, 0f, 1f));
                    TriOut(_m, SceneryMat.Solid, q, q + 2, q + 3, w.N(x, 0f, 0f, 1f));
                }
            }

            /// <summary>Vết nứt sáng / ống dẫn sáng chạy trên tường.</summary>
            private void Crack(in Frame w, float x, float y, float len, float width, Vector4 col, float emit, int seed, float jag = 0.16f)
            {
                var pts = new List<Vector2>();
                const int seg = 6;
                for (int i = 0; i <= seg; i++) pts.Add(new Vector2(jag * (Rand(seed, i, 913) - 0.5f) * 2f, -len * i / seg));
                var one = new MeshData();
                Strip(one, pts, width, 0f, false, col, 0f, 0f);
                if (jag > 0.05f)
                    for (int i = 1; i < seg; i += 2) Strip(one, new[] { pts[i], pts[i] + new Vector2((i % 4 == 1 ? 1f : -1f) * (0.14f + 0.16f * Rand(seed, i, 914)), -0.12f) }, width * 0.6f, 0f, false, col, 0f, 0f);
                int from = _m.VertexCount;
                _m.Append(one, w.OnFace(x, y, 0.098f, 1f));
                for (int i = from; i < _m.VertexCount; i++) _m.Extra[i] = new Vector4(0f, emit, 0f, 0f);
            }

            // ------------------------------------------------------------------ thân tháp

            /// <summary>Rải cửa sổ, ô khắc, đồ của chủ đề lên tường: mỗi cột góc 36° (đúng góc của 1 tầng) cách nhau ~2 m, chừa bệ + cửa của tầng đó.</summary>
            private void Dress()
            {
                float top = High - 1.95f;
                for (int k = 1; k <= PerBlock; k++)
                {
                    int floor = _b * PerBlock + k;
                    float a = Angle(floor), h = HeightOf(floor);
                    bool gate = _b > 0 && k == PerBlock || _b == 0 && k == PerBlock;   // cột có cổng trùm khối dưới (hoặc cửa chính): chừa chân cột
                    float low = Low + (gate ? 3.15f : 0.75f);
                    int slot = 0;
                    for (float y = h + 2.15f; y < top - 0.5f && k < PerBlock; y += 1.95f) Slot(a, y, k * 31 + slot++, slot);
                    slot = 1;
                    for (float y = (k == PerBlock ? h - 3.5f : h - 2.55f); y > low; y -= 1.95f) Slot(a, y, k * 37 + 500 + slot, ++slot);
                }
            }

            /// <summary>Thác của 1 khối: (giữa 2 cột tầng nào, miệng thác cách bậc ở đó mấy mét, đổ dài bao nhiêu). Trên bậc và dưới bậc đều có nên nhìn tầng nào cũng gặp.</summary>
            private static readonly Vector3[] Spouts =
            {
                new Vector3(0.5f, 9.6f, 6.6f), new Vector3(2.5f, 8.2f, 5.4f), new Vector3(4.5f, 6.4f, 4.2f), new Vector3(3.5f, -0.9f, 3.6f), new Vector3(5.5f, -0.9f, 5.4f), new Vector3(8.5f, -3.2f, 7.2f),
            };

            /// <summary>Vài dòng thác đổ từ miệng đá giữa 2 cột tầng (nước, dung nham, nhựa độc, cát, lửa hồn tuỳ chủ đề).</summary>
            private void Pour()
            {
                if (!HasFalls(_b)) return;
                FallColors(_b, out Vector4 hot, out Vector4 mid, out _);
                bool lit = _b == 4 || _b == 8;
                for (int i = 0; i < Spouts.Length; i++)
                {
                    float k = _b * PerBlock + Spouts[i].X, a = Angle(k), y = Math.Min(Height(k) + Spouts[i].Y, High - 1.75f), len = Math.Min(Spouts[i].Z, y - Low - 0.5f), w = 0.26f + 0.1f * Rand(i, _seed, 962);
                    if (len < 2f) continue;
                    int tag = TagAt(y - 1f), from = _m.VertexCount;
                    Frame f = Frame.Wall(a, y);
                    // miệng đá: 2 má + máng + mái
                    Brick(_m, f, Rect(-0.46f, -0.16f, 0.46f, 0f), -0.02f, 0.44f, 0.04f, Pal.Mul(_st.Curb, 1.05f), _ex, 0.4f);
                    for (int s = -1; s <= 1; s += 2) Brick(_m, f, Rect(s < 0 ? -0.48f : 0.32f, 0f, s < 0 ? -0.32f : 0.48f, 0.32f), -0.02f, 0.4f, 0.04f, _st.Curb, _ex, 0.6f);
                    Brick(_m, f, Rect(-0.5f, 0.32f, 0.5f, 0.48f), -0.02f, 0.34f, 0.04f, Pal.Mul(_st.Curb, 1.1f), _ex, 0.8f);
                    Pane(_m, f, Rect(-0.32f, 0f, 0.32f, 0.32f), new Vector2(0f, 0.15f), 0.02f, p => Pal.Mul(Pal.WithA(mid, 0f), 0.8f), p => lit ? 1.2f : 0.35f);
                    Tag(_m, from, tag);
                    const int seg = 7;
                    int start = _s.Falls.VertexCount;
                    float phase = Rand(i, _seed, 963);
                    for (int j = 0; j <= seg; j++)
                    {
                        float t = j / (float)seg, yy = 0.05f - len * t * (0.35f + 0.65f * t), z = 0.3f + 0.28f * (float)Math.Sqrt(t), ww = w * (1f + 0.35f * t);
                        float fade = Smooth(0f, 0.04f, t) * Smooth(1f, 0.45f, t);
                        for (int s = -1; s <= 1; s += 2) _s.Falls.AddVertex(f.P(s * ww, yy, z), f.N(0f, 0f, 0f, 1f), new Vector4(1f, 1f, 1f, fade), new Vector2(s, -yy * 1.4f), new Vector4(0f, 0f, 0f, phase));
                    }
                    for (int j = 0; j < seg; j++)
                    {
                        int q = start + j * 2;
                        _s.Falls.AddQuad(SceneryMat.Glow, q, q + 1, q + 3, q + 2);
                    }
                    Halo(f.P(0f, -len * 0.82f, 0.55f), 0.7f, 0.6f, 0, Pal.WithA(Vector4.Lerp(mid, White, lit ? 0f : 0.4f), 1f), lit ? 0.6f : 0.22f);   // chân thác toả hơi
                    if (!lit) continue;
                    for (int j = 0; j < 3; j++) Glow(f.P(0f, -0.4f - len * 0.27f * j, 0.7f), 1.7f, 0.85f, 0f);
                    Halo(f.P(0f, -len * 0.3f, 0.35f), 0.8f, len * 0.34f, 0, C(_look.GlowA), 0.4f);
                }
            }

            private void Slot(float a, float y, int id, int i)
            {
                float roll = Rand(id, _seed, 916);
                int kind = (i + (int)Math.Round(WrapAngle(a) / Turn) + 20) % 3;
                if (kind == 0) Window(a + 0.1f * (Rand(id, _seed, 917) - 0.5f), y + 0.3f * (Rand(id, _seed, 918) - 0.5f), id, 1f + 0.25f * Rand(id, _seed, 915));
                else if (kind == 1 && roll < 0.2f) Medal(a, y + 0.35f, 0.5f, id);
                else if (roll < 0.66f)
                {
                    int from = _m.VertexCount;
                    Growth(a + 0.26f * (Rand(id, _seed, 919) - 0.5f), y + 0.7f * (Rand(id, _seed, 920) - 0.5f), id);
                    Tag(_m, from, TagAt(y + 0.2f));
                }
            }

            private void Growth(float a, float y, int id)
            {
                Frame w = Frame.Wall(a, y);
                float R(int n) => Rand(id, n, 921);
                Vector4 ga = C(_look.GlowA), gb = C(_look.GlowB);
                switch (_b)
                {
                    case 0:   // nấm mọc trên tường + dây leo
                        for (int i = 0; i < 2 + id % 2; i++)
                        {
                            bool violet = (id + i) % 3 == 0;
                            Vector3 p = w.P((R(i) - 0.5f) * 0.9f, -0.25f + 0.35f * i, 0.04f);
                            float cap = 0.2f + 0.16f * R(i + 5);
                            Mushroom(_m, p, cap * 1.7f, cap, id + i, C("#D9CDB8"), violet ? C("#7B4FC4") : C("#2FA08E"), violet ? C("#E2C6FF") : C("#B9FFE9"), 0.3f, 1.2f, violet, 9);
                            Glow(p + Dir(a) * 0.2f + new Vector3(0f, cap * 1.2f, 0f), 0.9f, violet ? 0f : 0.7f, violet ? 0.7f : 0f);
                        }
                        Ivy(w, -0.55f, 0.75f, 0.5f, 0.1f, 9, C("#3F8A4E"), id);
                        break;
                    case 1:   // hốc đèn + dây leo ướt
                        if (id % 2 == 0)
                        {
                            Vector3 lamp = StoneLantern(_m, w.P(0f, -0.3f, 0.2f), 0.75f, Pal.Mul(_st.Curb, 0.95f), _st.Cover, 0.5f, true, 1.5f);
                            Brick(_m, w, Rect(-0.28f, -0.42f, 0.28f, -0.29f), -0.02f, 0.42f, 0.03f, _st.Curb, _ex, 0.6f);
                            if (Lit(TagAt(y)))
                            {
                                Halo(lamp, 0.5f, 0.5f, 0, gb, 0.7f);
                                Glow(lamp, 1.5f, 0f, 0.9f);
                            }
                        }
                        Vine(w, -0.42f, 0.75f, 1.3f, 0.22f, C("#4F8A66"), id);
                        Vine(w, 0.4f, 0.85f, 0.95f, 0.18f, C("#5D9A6C"), id + 1);
                        Ivy(w, -0.5f, 0.8f, 0.5f, 0.75f, 10, C("#5B9A68"), id);
                        break;
                    case 2:   // chậu hoa + chong chóng
                        if (id % 2 == 0)
                        {
                            Brick(_m, w, Rect(-0.42f, -0.1f, 0.42f, 0.1f), -0.02f, 0.3f, 0.03f, C("#A6683F"), new Vector4(0.1f, 0f, 1f, 0f));
                            Ivy(Frame.Wall(a, y), -0.4f, 0.2f, 0.4f, 0.22f, 16, C("#5FA33E"), id, id % 4 == 0 ? C("#FF7A9C") : C("#FFD84E"));
                            for (int i = 0; i < 3; i++) Leafy(w.P(-0.27f + 0.27f * i, 0.17f, 0.17f), 0.17f, id + i, C("#3E7A30"), C("#93CC55"));
                        }
                        else Pinwheel(w, 0.1f, 0.42f, id);
                        break;
                    case 3:   // pha lê đâm ra từ tường
                        for (int i = 0; i < 4; i++)
                        {
                            bool cyan = (id + i) % 3 == 0;
                            Vector3 d = w.N(0f, (R(i) - 0.5f) * 1.5f, 0.75f * R(i + 4) - 0.05f, 1f);
                            Crystal(_m, w.P((R(i + 8) - 0.5f) * 0.55f, (R(i + 12) - 0.5f) * 0.4f, -0.05f), d, (i == 0 ? 0.85f : 0.45f) + 0.25f * R(i), i == 0 ? 0.14f : 0.09f, i, cyan ? C("#2A6FB8") : C("#5B2FA8"), cyan ? C("#C9F6FF") : C("#EBCBFF"), 0.95f);
                        }
                        Glow(w.P(0f, 0.1f, 0.4f), 1.2f, 0.8f, 0f);
                        break;
                    case 4:   // khe nứt dung nham + mỏm đá
                        Crack(w, 0f, 0.8f, 1.5f, 0.055f, ga, 1.6f, id);
                        for (int i = 0; i < 2; i++) Boulder(_m, w.P((i == 0 ? -0.45f : 0.42f), -0.35f + 0.5f * R(i), 0.02f), new Vector3(0.46f, 0.4f, 0.38f), id + i, C("#54403C"), C("#2A1E1C"), 0.4f, R(i) * 360f, 0, 0.2f);
                        Glow(w.P(0f, 0f, 0.35f), 1.3f, 0.75f, 0f);
                        break;
                    case 5:   // rễ + rêu rủ + nấm độc
                        for (int i = 0; i < 2; i++)
                        {
                            float x = i == 0 ? -0.3f : 0.34f;
                            var path = new List<Vector3>();
                            var rad = new List<float>();
                            for (int q = 0; q <= 5; q++)
                            {
                                float t = q / 5f;
                                path.Add(w.P(x + 0.28f * (float)Math.Sin(t * 3.4f + id + i), -0.75f + 1.6f * t, 0.05f + 0.05f * (float)Math.Sin(t * 6f)));
                                rad.Add(0.1f * (1f - 0.7f * t));
                            }
                            Shapes.Tube(_m, SceneryMat.Solid, path, rad, 6, Shapes.Flat(C("#4B3B29")), extra: new Vector4(0.15f, 0f, 1f, 0f));
                        }
                        Vine(w, 0f, 0.95f, 1.35f, 0.26f, C("#6E9A34"), id);
                        if (id % 2 == 0)
                        {
                            Vector3 p = w.P(0.05f, -0.45f, 0.1f);
                            Mushroom(_m, p, 0.34f, 0.17f, id, C("#C9C79A"), C("#6E8F2A"), C("#E4FF8E"), 0.45f, 1.3f, false, 8);
                            Glow(p + Dir(a) * 0.2f + new Vector3(0f, 0.3f, 0f), 0.8f, 0.8f, 0f);
                        }
                        break;
                    case 6:   // gờ tuyết + nhũ băng
                    {
                        Brick(_m, w, Rect(-0.55f, 0.28f, 0.55f, 0.42f), -0.02f, 0.34f, 0.03f, _st.Curb, _ex, 0.6f);
                        Shapes.Ico(_m, SceneryMat.Solid, Matrix4x4.CreateScale(1f, 0.42f, 0.55f) * w.OnFaceUp(0f, 0.43f, 0.17f), new Vector3(0.6f, 0.36f, 0.42f), 1, d => 0.85f + 0.25f * Noise3.Value(d * 2f + new Vector3(id)), Shapes.Flat(C("#F4F9FE")), extra: new Vector4(0.3f, 0f, 0f, 0f));
                        for (int i = 0; i < 6; i++) Icicle(w.P(-0.46f + 0.185f * i, 0.29f, 0.12f + 0.16f * R(i)), 0.28f + 0.5f * R(i + 3), 0.05f);
                        break;
                    }
                    case 7:   // vải sọc + bình gốm
                        if (id % 2 == 0)
                        {
                            Banner(a, y + 0.85f, 0.62f, 1.35f, id % 4 == 0 ? C("#C8553D") : C("#2F8F8A"), 0.9f);
                        }
                        else
                        {
                            Brick(_m, w, Rect(-0.42f, -0.2f, 0.42f, -0.06f), -0.02f, 0.4f, 0.03f, _st.Curb, _ex, 0.4f);
                            Pot(w.P(-0.17f, -0.06f, 0.2f), 0.8f, C("#B5603A"), C("#F0D9A8"));
                            Pot(w.P(0.2f, -0.06f, 0.2f), 0.58f, C("#3E8F86"), C("#F0D9A8"));
                        }
                        break;
                    case 8:   // nến + xích + cờ tím
                        if (id % 2 == 0)
                        {
                            Brick(_m, w, Rect(-0.4f, -0.2f, 0.4f, -0.07f), -0.02f, 0.34f, 0.03f, _st.Curb, _ex);
                            for (int i = 0; i < 4; i++) Candle(w.P(-0.27f + 0.18f * i, -0.07f, 0.13f + 0.09f * R(i)), 0.16f + 0.2f * R(i + 2), Lit(TagAt(y)));
                            Glow(w.P(0f, 0.3f, 0.3f), 1.3f, 0f, 0.85f);
                        }
                        else Banner(a, y + 0.85f, 0.56f, 1.45f, C("#4A2C93"), 1f);
                        break;
                    default:   // ống dẫn sét đồng
                    {
                        Vector4 copper = C("#58B0A4");
                        for (int s = -1; s <= 1; s += 2)
                            Shapes.Tube(_m, SceneryMat.Solid, new[] { w.P(s * 0.2f, -0.85f, 0.12f), w.P(s * 0.2f, 0.85f, 0.12f) }, new[] { 0.045f, 0.045f }, 6, Shapes.Flat(copper), extra: new Vector4(0.7f, 0f, 0f, 0.3f));
                        for (int i = 0; i < 3; i++) Brick(_m, w, Rect(-0.32f, -0.6f + 0.56f * i, 0.32f, -0.5f + 0.56f * i), -0.02f, 0.2f, 0.02f, Pal.Mul(copper, 0.8f), new Vector4(0.6f, 0f, 0f, 0.3f));
                        Crack(w, 0f, 0.85f, 1.7f, 0.07f, C("#A9E2FF"), 1.7f, id, 0.02f);
                        Glow(w.P(0f, 0f, 0.35f), 1.1f, 0.8f, 0f);
                        break;
                    }
                }
            }

            private void Icicle(Vector3 at, float len, float r)
            {
                Vector4 top = C("#CFE6F6"), tip = C("#8FC4EA");
                Prism(_m, Shapes.Place(at, len * 90f, 1f, 180f), 5, r, 0.004f, len, 0f, (p, n) => Pal.WithA(Pal.Lerp(top, tip, p.Y / len), 0f), Shapes.Flat(tip), new Vector4(0.9f, 0.18f, 0f, 0f));
            }

            private void Pot(Vector3 at, float s, Vector4 clay, Vector4 band) =>
                Shapes.Lathe(_m, SceneryMat.Solid, Shapes.Place(at, 0f, s), new[] { new Vector2(0.09f, 0f), new Vector2(0.18f, 0.14f), new Vector2(0.19f, 0.26f), new Vector2(0.11f, 0.4f), new Vector2(0.09f, 0.45f), new Vector2(0.13f, 0.5f), new Vector2(0.06f, 0.46f) }, 10,
                             (q, n) => Pal.WithA(q.Y > 0.2f && q.Y < 0.3f ? band : Pal.Mul(clay, 0.75f + 0.8f * q.Y), 0f), new Vector4(0.3f, 0f, 0f, 0.4f));

            private void Candle(Vector3 at, float h, bool lit)
            {
                Prism(_m, Shapes.Place(at), 6, 0.05f, 0.046f, h, 0f, Shapes.Flat(C("#E9DFC9")), Shapes.Flat(C("#FFF3D6")), new Vector4(0.15f, 0.12f, 0f, 0f));
                Prism(_m, Shapes.Place(at + new Vector3(0f, h, 0f)), 5, 0.022f, 0.002f, 0.12f, 0f, Shapes.Flat(C("#FFD27A")), Shapes.Flat(White), new Vector4(0f, lit ? 2.6f : 0.1f, 0f, 0f));
                if (lit) Flame(at + new Vector3(0f, h, 0f), 0.24f, C("#FF9E45"), 1.5f);
            }

            /// <summary>Chong chóng 6 cánh màu gắn trên tường (đồi gió).</summary>
            private void Pinwheel(in Frame w, float x, float y, int id)
            {
                Shapes.Tube(_m, SceneryMat.Solid, new[] { w.P(x, y - 0.9f, 0.1f), w.P(x, y, 0.3f) }, new[] { 0.03f, 0.024f }, 5, Shapes.Flat(_wood), extra: new Vector4(0.1f, 0f, 1f, 0f));
                Vector4[] cols = { C("#FF7D6B"), C("#FFD65C"), C("#6CC8F2") };
                for (int i = 0; i < 6; i++)
                {
                    float a = i * Pi / 3f + id, b = a + 0.62f;
                    int s = _m.AddVertex(w.P(x, y, 0.33f), w.N(x, 0f, 0f, 1f), cols[i % 3], default, new Vector4(0.2f, 0.08f, 0f, 0f));
                    _m.AddVertex(w.P(x + (float)Math.Cos(a) * 0.42f, y + (float)Math.Sin(a) * 0.42f, 0.33f), w.N(x, 0.3f, 0.2f, 1f), cols[i % 3], default, new Vector4(0.2f, 0.08f, 0f, 0f));
                    _m.AddVertex(w.P(x + (float)Math.Cos(b) * 0.3f, y + (float)Math.Sin(b) * 0.3f, 0.43f), w.N(x, -0.3f, 0.5f, 1f), Pal.Mul(cols[i % 3], 1.2f), default, new Vector4(0.2f, 0.08f, 0f, 0f));
                    _m.AddTri(SceneryMat.Grass, s, s + 1, s + 2);
                }
                Gem(_m, w.P(x, y, 0.34f), w.N(x, 1f, 0f, 0f), Vector3.UnitY, 0.06f, 0.06f, _gold, 0.6f);
            }

            // ------------------------------------------------------------------ bệ tầng

            /// <summary>Vài món nhỏ ở mép trong của bệ (chừa giữa cho quái / bé đứng).</summary>
            private void LedgeProps(Vector3 at, float a, int floor)
            {
                Vector3 o = Dir(a), t = Tangent(a);
                Vector3 P(float x, float z) => at + t * x + o * z;
                float R(int n) => Rand(floor, n, 931);
                Vector3 p1 = P(0.56f, -0.24f), p2 = P(-0.5f, -0.38f), p3 = P(0.66f, 0.18f);
                switch (_b)
                {
                    case 0:
                        Mushroom(_m, p1, 0.52f, 0.25f, floor, C("#D9CDB8"), C("#2FA08E"), C("#B9FFE9"), 0.32f, 1.3f, false, 10);
                        Mushroom(_m, p3, 0.26f, 0.13f, floor + 3, C("#D9CDB8"), C("#7B4FC4"), C("#E2C6FF"), 0.32f, 1.3f, true, 8);
                        Glow(p1 + new Vector3(0f, 0.35f, 0f), 1.1f, 0.9f, 0f);
                        break;
                    case 1:
                        Boulder(_m, p1, new Vector3(0.46f, 0.4f, 0.4f), floor, C("#6E8890"), _st.Cover, 0.8f, floor * 40f, 0, 0.5f);
                        for (int i = 0; i < 4; i++) Reed(P(-0.5f + 0.1f * i, -0.42f + 0.07f * R(i)), 0.42f + 0.25f * R(i + 4));
                        break;
                    case 2:
                        for (int i = 0; i < 2; i++) Bush(i == 0 ? p1 : P(-0.56f, -0.2f), 0.18f + 0.05f * R(i), floor + i, C("#5A9C3C"), i == 0 ? C("#FF8FB0") : C("#FFE06A"));
                        break;
                    case 3:
                        CrystalCluster(_m, p1, 0.62f, 0.1f, 4, floor, C("#5B2FA8"), C("#EBCBFF"), 0.9f);
                        CrystalCluster(_m, p2, 0.36f, 0.07f, 3, floor + 5, C("#2A6FB8"), C("#C9F6FF"), 0.9f);
                        Glow(p1 + new Vector3(0f, 0.3f, 0f), 1.1f, 1f, 0f);
                        break;
                    case 4:
                        Prism(_m, Shapes.Place(p1 - new Vector3(0f, 0.05f, 0f), floor * 30f), 6, 0.15f, 0.13f, 0.5f, 0.2f, Stone(C("#3A2E30"), floor), Stone(C("#54464A"), floor), _ex);
                        Prism(_m, Shapes.Place(P(0.72f, 0f) - new Vector3(0f, 0.05f, 0f), floor * 17f), 6, 0.12f, 0.1f, 0.28f, -0.3f, Stone(C("#3A2E30"), floor + 1), Stone(C("#54464A"), floor + 1), _ex);
                        break;
                    case 5:
                        Snag(p1 - new Vector3(0f, 0.03f, 0f), 0.95f, floor, C("#5B4A36"));
                        Mushroom(_m, p2, 0.24f, 0.12f, floor, C("#C9C79A"), C("#6E8F2A"), C("#E4FF8E"), 0.45f, 1.3f, false, 8);
                        Glow(p2 + new Vector3(0f, 0.2f, 0f), 0.7f, 0.9f, 0f);
                        break;
                    case 6:
                        SnowPine(_m, p1, 0.85f, floor, C("#2F6B55"), C("#F4F9FE"), 0.8f);
                        Shapes.Ico(_m, SceneryMat.Solid, Matrix4x4.CreateTranslation(p2), new Vector3(0.24f, 0.13f, 0.2f), 1, null, Shapes.Flat(C("#F4F9FE")), extra: new Vector4(0.3f, 0f, 0f, 0f));
                        break;
                    case 7:
                        Pot(p1, 1f, C("#B5603A"), C("#F0D9A8"));
                        Pot(P(0.72f, 0.06f), 0.62f, C("#3E8F86"), C("#F0D9A8"));
                        break;
                    case 8:
                        for (int i = 0; i < 4; i++) Candle(P(0.44f + 0.12f * i, -0.3f + 0.14f * i), 0.14f + 0.2f * R(i), Lit((floor - 1) % PerBlock + 1));
                        Glow(p1 + new Vector3(0f, 0.3f, 0f), 1.1f, 0f, 0.8f);
                        break;
                    default:
                        Shapes.Tube(_m, SceneryMat.Solid, new[] { p1, p1 + new Vector3(0f, 0.9f, 0f) }, new[] { 0.045f, 0.028f }, 6, Shapes.Flat(C("#58B0A4")), extra: new Vector4(0.7f, 0f, 0f, 0f));
                        Shapes.Ico(_m, SceneryMat.Solid, Matrix4x4.CreateTranslation(p1 + new Vector3(0f, 0.98f, 0f)), new Vector3(0.1f), 1, null, Shapes.Flat(C("#CFEFFF")), extra: new Vector4(0.8f, 1.2f, 0f, 0f));
                        Halo(p1 + new Vector3(0f, 0.98f, 0f), 0.36f, 0.36f, 0, C("#8FD4FF"), 0.8f);
                        Halo(p1 + new Vector3(0f, 1.2f, 0f), 0.3f, 0.5f, 5, C("#CFEFFF"), 2.6f);
                        Glow(p1 + new Vector3(0f, 0.9f, 0f), 1.1f, 0.9f, 0f);
                        break;
                }
            }

            /// <summary>Cây khô con 1 thân 4 cành (rẻ hơn DeadTree 8 lần).</summary>
            private void Snag(Vector3 at, float h, int seed, Vector4 bark)
            {
                float R(int n) => Rand(seed, n, 933);
                var ex = new Vector4(0.1f, 0f, 1f, 0f);
                Vector3 mid = at + new Vector3(0.12f * (R(0) - 0.5f), h * 0.45f, 0.12f * (R(1) - 0.5f)), tip = at + new Vector3(0.35f * (R(2) - 0.5f), h, 0.3f * (R(3) - 0.5f));
                Shapes.Tube(_m, SceneryMat.Solid, new[] { at, mid, tip }, new[] { h * 0.09f, h * 0.055f, h * 0.014f }, 6, Shapes.Flat(bark), extra: ex);
                for (int i = 0; i < 4; i++)
                {
                    float a = i * 1.7f + seed, t = 0.35f + 0.15f * i;
                    Vector3 b = Vector3.Lerp(mid, tip, t), e = b + new Vector3((float)Math.Cos(a), 0.7f, (float)Math.Sin(a)) * h * (0.32f - 0.05f * i);
                    Shapes.Tube(_m, SceneryMat.Solid, new[] { b, (b + e) * 0.5f - new Vector3(0f, 0.03f, 0f), e }, new[] { h * 0.032f, h * 0.022f, h * 0.006f }, 4, Shapes.Flat(bark), extra: ex);
                }
            }

            private void Reed(Vector3 at, float h)
            {
                Shapes.Tube(_m, SceneryMat.Solid, new[] { at, at + new Vector3(0.02f, h, 0.02f) }, new[] { 0.014f, 0.01f }, 4, Shapes.Flat(C("#6F9A5A")), extra: new Vector4(0.05f, 0f, 0f, 0f));
                Prism(_m, Shapes.Place(at + new Vector3(0.02f, h, 0.02f)), 5, 0.032f, 0.026f, 0.14f, 0f, Shapes.Flat(C("#6B4630")), Shapes.Flat(C("#8A5C3E")), default);
            }

            // ------------------------------------------------------------------ đảo bay sau lưng tháp

            /// <summary>
            /// Cảnh xa của khối, trong khung quay theo camera (x phải, y cao thật, z = ra xa sau trục tháp): vài đảo bay theo chủ đề 2 bên + dải mây ở ranh khối.
            /// </summary>
            private void Skyline()
            {
                MeshData m = _s.Far;
                (float x, float y, float z, float r)[] spots = { (-6.6f, 0.8f, 11f, 1.25f), (7.6f, 4.4f, 16f, 1.7f), (-9.6f, 8.4f, 26f, 2.5f), (6.7f, 12.6f, 12f, 1.2f), (11.8f, 9.4f, 34f, 3.1f), (-7.2f, 14.6f, 17f, 1.5f), (-13f, 3.4f, 38f, 3.2f) };
                for (int i = 0; i < spots.Length; i++)
                {
                    (float x, float y, float z, float r) = spots[(i + _b) % spots.Length];
                    float flip = _b % 2 == 0 ? 1f : -1f;
                    Island(m, new Vector3(x * flip, Low + y + 1.2f * (Rand(i, _seed, 941) - 0.5f), z), r, i + _b * 10);
                }
                for (int i = 0; i < 7; i++)   // mây: thẻ đứng quay về camera
                {
                    float x = (Rand(i, _seed, 943) - 0.5f) * 44f, y = High - 2f + (Rand(i, _seed, 944) - 0.5f) * 13f, z = 34f + 18f * Rand(i, _seed, 945), s = 7f + 8f * Rand(i, _seed, 946);
                    Shapes.Card(_s.Cloud, SceneryMat.Sky, new Vector3(x, y, z), new Vector3(s, 0f, 0f), new Vector3(0f, s * 0.3f, 0f), Vector2.Zero, Vector2.One, new Vector4(1f, 1f, 0f, 1f), -Vector3.UnitZ, 1f, 1f);
                }
            }

            private void Island(MeshData m, Vector3 at, float r, int seed)
            {
                Vector4 stone = Pal.Mul(_st.Wall, 1.15f), cover = _b == 4 ? C("#4A3836") : _st.Cover;
                var off = new Vector3(seed * 1.7f, seed * 0.9f, 3f);
                (float k, float y)[] prof = { (0.02f, 0.08f), (0.62f, 0.07f), (0.95f, -0.03f), (1.02f, -0.14f), (0.82f, -0.4f), (0.7f, -0.62f), (0.44f, -0.86f), (0.3f, -1.18f), (0.05f, -1.5f) };
                const int seg = 13;
                var ring = new Vector3[prof.Length * (seg + 1)];
                for (int j = 0; j < prof.Length; j++)
                for (int i = 0; i <= seg; i++)
                {
                    Vector3 d = Dir(i / (float)seg * 2f * Pi);
                    float bump = 0.62f + 0.78f * Noise3.Fbm(new Vector3(d.X * 1.6f, prof[j].y * 2.2f, d.Z * 1.6f) + off, 2);
                    ring[j * (seg + 1) + i] = at + d * (prof[j].k * r * bump) + new Vector3(0f, prof[j].y * r * (j > 3 ? 0.7f + 0.5f * bump : 1f), 0f);
                }
                int start = m.VertexCount;
                for (int j = 0; j < 4; j++)   // mặt đảo mượt
                for (int i = 0; i <= seg; i++)
                {
                    Vector3 p = ring[j * (seg + 1) + i], d = Dir(i / (float)seg * 2f * Pi);
                    m.AddVertex(p, Vector3.Normalize(d * (j == 0 ? 0f : j == 3 ? 0.9f : 0.3f) + Vector3.UnitY), Pal.WithA(Pal.Mul(cover, (j == 3 ? 0.62f : 0.85f) + 0.4f * Noise3.Value(p * 0.9f)), 0f), default, new Vector4(0.03f, 0f, 0f, 0.5f));
                }
                for (int j = 0; j < 3; j++)
                for (int i = 0; i < seg; i++)
                {
                    int q = start + j * (seg + 1) + i;
                    Vector3 o = Dir((i + 0.5f) / seg * 2f * Pi) + new Vector3(0f, 2f, 0f);
                    TriOut(m, SceneryMat.Solid, q, q + 1, q + seg + 2, o);
                    TriOut(m, SceneryMat.Solid, q, q + seg + 2, q + seg + 1, o);
                }
                for (int j = 3; j + 1 < prof.Length; j++)   // vách đá gãy cạnh: mỗi mặt 1 pháp tuyến
                for (int i = 0; i < seg; i++)
                {
                    Vector3 p0 = ring[j * (seg + 1) + i], p1 = ring[j * (seg + 1) + i + 1], p2 = ring[(j + 1) * (seg + 1) + i + 1], p3 = ring[(j + 1) * (seg + 1) + i], o = Dir((i + 0.5f) / seg * 2f * Pi);
                    Vector3 n = Vector3.Cross(p1 - p0, p2 - p0);
                    if (n.LengthSquared() < 1e-10f) continue;
                    n = Vector3.Normalize(n);
                    if (Vector3.Dot(n, o) < 0f) n = -n;
                    float t = (j - 3f) / (prof.Length - 4f), v = 0.62f + 0.6f * Rand(seed + j, i, 949);
                    int q = m.VertexCount;
                    foreach (Vector3 p in new[] { p0, p1, p2, p3 }) m.AddVertex(p, n, Pal.WithA(Pal.Mul(stone, v * (1.1f - 0.5f * t)), 0f), default, new Vector4(0.05f, 0f, 0f, 0.8f));
                    TriOut(m, SceneryMat.Solid, q, q + 1, q + 2, o);
                    TriOut(m, SceneryMat.Solid, q, q + 2, q + 3, o);
                }
                float R(int n) => Rand(seed, n, 951);
                Vector3 On(float x, float z) => at + new Vector3(x * r, 0.02f * r, z * r);
                Vector4 ga = C(_look.GlowA), gb = C(_look.GlowB);
                switch (_b)
                {
                    case 0:
                        Mushroom(m, On(0.05f, 0f), r * 1.15f, r * 0.62f, seed, C("#C9BDD0"), C("#2FA08E"), C("#B9FFE9"), 0.4f, 1.6f, false, 12);
                        Mushroom(m, On(-0.52f, -0.2f), r * 0.6f, r * 0.32f, seed + 1, C("#C9BDD0"), C("#7B4FC4"), C("#E2C6FF"), 0.4f, 1.6f, true, 9);
                        break;
                    case 1:
                        for (int i = 0; i < 2; i++) Column(m, On(-0.35f + 0.6f * i, 0.1f), r * (0.7f + 0.35f * i), r * 0.12f, seed + i, _st.StoneA, _st.Cover, 0.6f, i == 0);
                        Boulder(m, On(0.55f, -0.2f), new Vector3(r * 0.5f), seed, _st.Wall, _st.Cover, 0.8f);
                        break;
                    case 2:
                        for (int i = 0; i < 3; i++) FarTree(m, On(-0.4f + 0.42f * i, 0.2f * (i % 2)), r * (0.62f + 0.3f * R(i)), seed + i, C("#4E8C3C"), C("#A6D860"));
                        break;
                    case 3:
                        CrystalCluster(m, On(0f, 0f), r * 1.5f, r * 0.2f, 6, seed, C("#5B2FA8"), C("#EBCBFF"), 1f, 0.8f);
                        break;
                    case 4:
                        Spire(m, On(0f, 0f), r * 1.35f, r * 0.75f, seed, C("#2A1C1C"), C("#5A3A32"), 0.1f, 0f, 0.05f);
                        Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(On(0.05f, 0f) + new Vector3(0f, r * 1.25f, 0f)), new Vector3(r * 0.13f), 1, null, Shapes.Flat(ga), extra: new Vector4(0f, 2f, 0f, 0f));
                        break;
                    case 5:
                        DeadTree(m, On(0f, 0f), r * 1.5f, seed, C("#3B3224"), 1.5f, 4);
                        break;
                    case 6:
                        for (int i = 0; i < 3; i++) SnowPine(m, On(-0.42f + 0.42f * i, 0.2f * (i % 2)), r * (0.75f + 0.35f * R(i)), seed + i, C("#2F6B55"), C("#F4F9FE"), 0.9f);
                        break;
                    case 7:
                        if (seed % 2 == 0) Obelisk(m, On(0f, 0f), seed * 30f, r * 1.5f, r * 0.24f, C("#D9B27C"), C("#FFD977"), 0.8f, 4f);
                        else
                        {
                            Palm(m, On(-0.2f, 0f), r * 1.1f, seed, C("#8A6642"), C("#6FA04A"));
                            Palm(m, On(0.35f, 0.1f), r * 0.8f, seed + 1, C("#8A6642"), C("#6FA04A"));
                        }
                        break;
                    case 8:
                    {
                        Vector3 p = On(0f, 0f);
                        for (int i = 0; i < 3; i++)
                        {
                            float h = r * (i == 0 ? 1.5f : 0.95f), rr = r * (i == 0 ? 0.26f : 0.19f);
                            Vector3 q = p + new Vector3(i == 0 ? 0f : (i == 1 ? -0.42f : 0.42f) * r, -0.05f * r, 0.1f * r * i);
                            Shapes.Lathe(m, SceneryMat.Solid, Shapes.Place(q), new[] { new Vector2(rr * 1.1f, 0f), new Vector2(rr, h * 0.8f), new Vector2(rr * 1.25f, h * 0.86f), new Vector2(rr * 1.25f, h) }, 9, Shapes.Flat(Pal.Mul(_st.StoneA, 0.85f)), new Vector4(0.1f, 0f, 0f, 0.8f));
                            Shapes.Lathe(m, SceneryMat.Solid, Shapes.Place(q), new[] { new Vector2(rr * 1.4f, h * 0.98f), new Vector2(rr * 0.6f, h * 1.3f), new Vector2(0.01f, h * 1.62f) }, 9, Shapes.Flat(C("#3A2C78")), new Vector4(0.2f, 0f, 0f, 0f));
                            Shapes.RoundedBox(m, SceneryMat.Solid, Shapes.Place(q + new Vector3(0f, h * 0.62f, -rr * 0.98f)), new Vector3(rr * 0.4f, rr * 0.85f, 0.1f), Shapes.Flat(C("#FFD08A")), 0f, new Vector4(0f, 1.8f, 0f, 0f));
                        }
                        break;
                    }
                    default:
                        Obelisk(m, On(0f, 0f), seed * 21f, r * 1.4f, r * 0.2f, _st.StoneA, C("#A9E2FF"), 2f);
                        break;
                }
            }

            private static void FarTree(MeshData m, Vector3 at, float h, int seed, Vector4 low, Vector4 hi)
            {
                Shapes.Tube(m, SceneryMat.Solid, new[] { at - new Vector3(0f, 0.2f, 0f), at + new Vector3(0f, h * 0.55f, 0f) }, new[] { h * 0.07f, h * 0.04f }, 5, Shapes.Flat(C("#6B4A32")), extra: new Vector4(0.05f, 0f, 1f, 0f));
                for (int i = 0; i < 3; i++)
                {
                    Vector3 c = at + new Vector3((i - 1) * h * 0.2f, h * (i == 1 ? 0.78f : 0.62f), 0f);
                    var off = new Vector3(seed + i);
                    Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(c), new Vector3(h * 0.27f, h * 0.25f, h * 0.27f), 1, d => 0.88f + 0.3f * Noise3.Fbm(d * 2f + off, 2), (p, n) => Pal.WithA(Pal.Lerp(low, hi, Smooth(-0.6f, 0.9f, n.Y)), 0f), smooth: false);
                }
            }
        }
    }
}
