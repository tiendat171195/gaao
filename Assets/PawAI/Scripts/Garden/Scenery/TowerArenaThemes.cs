using System;
using System.Collections.Generic;
using System.Numerics;
using Noise3 = PawAI.Pet.Noise;
using static PawAI.Garden.Scenery.ArenaKit;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    /// <summary>Vật cảnh quanh sân của 10 chủ đề tháp + biểu tượng ấn giữa sân (phần 2 của <see cref="TowerArenaScenery"/>).</summary>
    public static partial class TowerArenaScenery
    {
        internal sealed partial class Builder
        {
            /// <summary>Chia đều `n` hướng quanh sân (lệch ngẫu nhiên), bán kính r0..r1, chừa `gate` mét 2 bên lối cổng.</summary>
            private List<Vector3> Slots(int n, float r0, float r1, float jitter, float gate = 2.4f, float phase = 0f)
            {
                var o = new List<Vector3>();
                for (int k = 0; k < n; k++)
                {
                    float a = (k + 0.5f + phase + _rng.Range(-jitter, jitter)) / n * 2f * Pi, r = _rng.Range(r0, r1);
                    if (r < GateDistance + 4f && Math.Abs(WrapAngle(a)) * r < gate) a += Math.Sign(WrapAngle(a) == 0f ? 1f : WrapAngle(a)) * (gate - Math.Abs(WrapAngle(a)) * r) / r;
                    o.Add(At(a, r));
                }
                return o;
            }

            /// <summary>Gắn lưới dựng sẵn của vườn (màu đỉnh vườn nhạt hơn: `tint` &lt; 1 kéo về tông của chủ đề).</summary>
            private static void Put(MeshData to, MeshData d, Vector3 at, float yaw, float scale, Vector4 tint)
            {
                to.Append(d, Shapes.Place(at, yaw, scale), tint);
            }

            /// <summary>Mặt phẳng tròn quanh sân (nước, dung nham, mây) từ r0 tới r1, lưới thưa dần ra xa. `look(x, z, r)` = màu đỉnh.</summary>
            private static void Sheet(MeshData m, SceneryMat mat, float r0, float r1, int seg, Func<float, float, float, float> height, Func<float, float, float, Vector4> look)
            {
                var rings = new List<float>();
                for (float r = r0; r < r1;)
                {
                    rings.Add(r);
                    r += r < 9f ? 0.6f : r < 16f ? 1.1f : r < 30f ? 2.4f : 6f;
                }
                rings.Add(r1);
                int prev = -1;
                foreach (float r in rings)
                {
                    int first = m.VertexCount;
                    for (int k = 0; k < seg; k++)
                    {
                        float a = k / (float)seg * 2f * Pi, x = (float)Math.Cos(a) * r, z = (float)Math.Sin(a) * r;
                        m.AddVertex(new Vector3(x, height(x, z, r), z), Vector3.UnitY, look(x, z, r), new Vector2(x, z));
                    }
                    if (prev >= 0)
                        for (int k = 0; k < seg; k++)
                        {
                            int k1 = (k + 1) % seg;
                            m.AddQuad(mat, prev + k, prev + k1, first + k1, first + k);
                        }
                    prev = first;
                }
            }

            /// <summary>Đồi / núi xa: khối tròn dẹt gồ ghề.</summary>
            private void Hill(Vector3 at, float r, float h, int seed, Vector4 low, Vector4 high)
            {
                var off = new Vector3(seed * 1.7f, 0f, seed * 0.9f);
                Shapes.Ico(_s.Far, SceneryMat.Solid, Matrix4x4.CreateTranslation(at), new Vector3(r, h, r * 0.8f), 2, d => 0.72f + 0.5f * Noise3.Fbm(d * 1.6f + off, 3),
                           (p, n) => Pal.WithA(Pal.Lerp(low, high, Smooth(0.1f, 0.9f, p.Y / h) * (0.6f + 0.4f * n.Y)), 0f), smooth: true, flattenBottom: -0.05f, extra: new Vector4(0.05f, 0f, 0f, 0.6f));
            }

            // ------------------------------------------------------------------ biểu tượng ấn (toạ độ -1..1, +Y = phía cổng)

            internal static IEnumerable<(Vector2[] pts, bool closed, float w)> Emblem(int theme)
            {
                const float W = 0.062f, T = 0.042f;
                Vector2 V(float x, float y) => new Vector2(x, y);
                Vector2[] Arc(float cx, float cy, float rx, float ry, float d0, float d1, int n)
                {
                    var o = new Vector2[n + 1];
                    for (int i = 0; i <= n; i++)
                    {
                        float a = Lerp(d0, d1, i / (float)n) * Pi / 180f;
                        o[i] = new Vector2(cx + (float)Math.Cos(a) * rx, cy + (float)Math.Sin(a) * ry);
                    }
                    return o;
                }
                Vector2[] Circle(float cx, float cy, float r, int n)
                {
                    Vector2[] a = Arc(cx, cy, r, r, 0f, 360f * (n - 1) / n, n - 1);
                    return a;
                }
                Vector2[] Soft(params Vector2[] c) => CatmullRom(c, 5).ToArray();
                switch (theme)
                {
                    case 0:   // nấm
                    {
                        var cap = new List<Vector2>(Arc(0f, 0.02f, 0.92f, 0.86f, 0f, 180f, 18));
                        cap.Add(V(-0.5f, -0.14f));
                        cap.Add(V(0f, -0.18f));
                        cap.Add(V(0.5f, -0.14f));
                        yield return (cap.ToArray(), true, W);
                        yield return (Soft(V(-0.24f, -0.18f), V(-0.2f, -0.5f), V(-0.34f, -0.92f), V(0f, -1f), V(0.34f, -0.92f), V(0.2f, -0.5f), V(0.24f, -0.18f)), false, W);
                        yield return (Circle(-0.4f, 0.3f, 0.13f, 9), true, T);
                        yield return (Circle(0.12f, 0.5f, 0.17f, 10), true, T);
                        yield return (Circle(0.5f, 0.2f, 0.1f, 8), true, T);
                        break;
                    }
                    case 1:   // giọt nước trên sóng
                        yield return (Soft(V(0f, 1.05f), V(-0.16f, 0.7f), V(-0.4f, 0.35f), V(-0.38f, 0.02f), V(0f, -0.18f), V(0.38f, 0.02f), V(0.4f, 0.35f), V(0.16f, 0.7f), V(0f, 1.05f)), false, W);
                        yield return (Arc(0f, 0.24f, 0.2f, 0.24f, 190f, 280f, 6), false, T);
                        for (int k = 0; k < 3; k++)
                        {
                            float y = -0.38f - k * 0.27f, half = 0.98f - k * 0.26f;
                            var w = new Vector2[17];
                            for (int i = 0; i <= 16; i++)
                            {
                                float t = i / 16f;
                                w[i] = V(Lerp(-half, half, t), y + 0.075f * (float)Math.Sin(t * 4f * Pi + k * 1.4f));
                            }
                            yield return (w, false, k == 0 ? W : T);
                        }
                        break;
                    case 2:   // 3 xoáy gió
                        for (int k = 0; k < 3; k++)
                        {
                            var s = new Vector2[22];
                            float rot = k * 2f * Pi / 3f + Pi * 0.5f;
                            Vector2 c = new Vector2((float)Math.Cos(rot), (float)Math.Sin(rot)) * 0.52f;
                            for (int i = 0; i < 22; i++)
                            {
                                float t = i / 21f, r = Lerp(0.07f, 0.52f, t), a = rot + Pi + 0.4f - (1f - t) * 8.2f;
                                s[i] = c + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * r;
                            }
                            yield return (s, false, W);
                        }
                        yield return (Circle(0f, 0f, 0.09f, 8), true, T);
                        break;
                    case 3:   // tinh thể
                        yield return (new[] { V(0f, 1.1f), V(0.56f, 0.46f), V(0.46f, -0.42f), V(0f, -1.1f), V(-0.46f, -0.42f), V(-0.56f, 0.46f) }, true, W);
                        yield return (new[] { V(-0.56f, 0.46f), V(-0.16f, 0.24f), V(0.22f, 0.24f), V(0.56f, 0.46f) }, false, T);
                        yield return (new[] { V(0f, 1.1f), V(-0.16f, 0.24f), V(0f, -1.1f), V(0.22f, 0.24f), V(0f, 1.1f) }, false, T);
                        yield return (new[] { V(-0.98f, 0.1f), V(-0.8f, 0.36f), V(-0.72f, -0.08f), V(-0.84f, -0.42f) }, true, T);
                        yield return (new[] { V(0.98f, 0.1f), V(0.8f, 0.36f), V(0.72f, -0.08f), V(0.84f, -0.42f) }, true, T);
                        break;
                    case 4:   // ngọn lửa
                        yield return (Soft(V(0.08f, 1.12f), V(0.1f, 0.72f), V(0.46f, 0.4f), V(0.76f, -0.06f), V(0.66f, -0.62f), V(0.28f, -0.98f), V(-0.24f, -0.98f), V(-0.66f, -0.62f), V(-0.74f, -0.1f), V(-0.5f, 0.3f), V(-0.36f, 0.06f), V(-0.22f, 0.5f), V(0.08f, 1.12f)), false, W);
                        yield return (Soft(V(0.06f, 0.24f), V(0.3f, -0.18f), V(0.34f, -0.54f), V(0f, -0.8f), V(-0.34f, -0.54f), V(-0.2f, -0.2f), V(0.06f, 0.24f)), false, T);
                        break;
                    case 5:   // mắt đầm lầy
                    {
                        var eye = new List<Vector2>(Arc(0f, -0.42f, 1.06f, 0.95f, 153f, 27f, 14));
                        eye.AddRange(Arc(0f, 0.42f, 1.06f, 0.95f, -27f, -153f, 14));
                        yield return (eye.ToArray(), true, W);
                        yield return (Circle(0f, 0f, 0.38f, 18), true, W);
                        yield return (new[] { V(0f, 0.3f), V(0.09f, 0f), V(0f, -0.3f), V(-0.09f, 0f) }, true, T);
                        yield return (Circle(-0.3f, 0.82f, 0.12f, 9), true, T);
                        yield return (Circle(0.1f, 0.98f, 0.08f, 8), true, T);
                        yield return (Circle(0.3f, -0.84f, 0.13f, 9), true, T);
                        yield return (Circle(-0.12f, -0.96f, 0.08f, 8), true, T);
                        break;
                    }
                    case 6:   // bông tuyết
                        for (int k = 0; k < 6; k++)
                        {
                            float a = k * Pi / 3f + Pi * 0.5f, c = (float)Math.Cos(a), s = (float)Math.Sin(a);
                            Vector2 R(float x, float y) => new Vector2(x * c - y * s, x * s + y * c);
                            yield return (new[] { R(0.12f, 0f), R(1.08f, 0f) }, false, W);
                            yield return (new[] { R(0.98f, 0.26f), R(0.72f, 0f), R(0.98f, -0.26f) }, false, T);
                            yield return (new[] { R(0.64f, 0.24f), R(0.4f, 0f), R(0.64f, -0.24f) }, false, T);
                        }
                        break;
                    case 7:   // mặt trời
                        yield return (Circle(0f, 0f, 0.44f, 24), true, W);
                        yield return (Circle(0f, 0f, 0.16f, 12), true, T);
                        for (int k = 0; k < 12; k++)
                        {
                            float a = k * Pi / 6f + Pi * 0.5f, l = k % 2 == 0 ? 1.1f : 0.82f, hw = 0.13f;
                            Vector2 tip = new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * l;
                            Vector2 p0 = new Vector2((float)Math.Cos(a - hw), (float)Math.Sin(a - hw)) * 0.56f, p1 = new Vector2((float)Math.Cos(a + hw), (float)Math.Sin(a + hw)) * 0.56f;
                            if (k % 2 == 0) yield return (new[] { p0, tip, p1 }, true, T);
                            else yield return (new[] { (p0 + p1) * 0.5f, tip }, false, T);
                        }
                        break;
                    case 8:   // trăng khuyết + sao
                    {
                        var moon = new List<Vector2>(Arc(-0.06f, 0f, 1f, 1f, 52f, 308f, 24));
                        moon.AddRange(Arc(0.3f, 0f, 0.84f, 0.84f, 290f, 70f, 20));
                        yield return (moon.ToArray(), true, W);
                        var star = new Vector2[8];
                        for (int k = 0; k < 8; k++)
                        {
                            float a = k * Pi / 4f + Pi * 0.5f, r = k % 2 == 0 ? 0.42f : 0.13f;
                            star[k] = new Vector2(0.42f + (float)Math.Cos(a) * r, (float)Math.Sin(a) * r);
                        }
                        yield return (star, true, T);
                        break;
                    }
                    default:   // tia sét
                        yield return (new[] { V(0.24f, 1.12f), V(-0.52f, -0.12f), V(-0.06f, -0.12f), V(-0.26f, -1.12f), V(0.54f, 0.24f), V(0.06f, 0.24f) }, true, W);
                        yield return (Arc(0f, 0f, 0.98f, 0.98f, 118f, 206f, 12), false, T);
                        yield return (Arc(0f, 0f, 0.98f, 0.98f, -62f, 26f, 12), false, T);
                        break;
                }
            }

            // ------------------------------------------------------------------ 0. rừng nấm

            private void MushroomForest()
            {
                Vector4 stem = C("#C9B8DE"), spot = C("#D6FFF1"), bark = C("#2C2340");
                Vector4[] caps = { C("#3C74B8"), C("#7D4CC0"), C("#2AA097"), C("#B4559F"), C("#4660C8") };
                foreach (Vector3 p in Slots(9, 7.9f, 9.4f, 0.28f))   // vòng gần: nhìn thấy cả mũ lẫn phiến nấm phát sáng
                {
                    float h = _rng.Range(1.9f, 3.0f), r = _rng.Range(0.85f, 1.3f);
                    bool violet = _rng.Chance(0.4f);
                    Vector3 top = Mushroom(Sector(p), p, h, r, _rng.Int(9999), stem, caps[_rng.Int(caps.Length)], spot, 0.55f, 1.35f, violet, 16);
                    Glow(top - new Vector3(0f, 0.35f, 0f), r * 2.9f, violet ? 0f : 1.05f, violet ? 1.05f : 0f);
                    Lamp(top - new Vector3(0f, 0.45f, 0f), r * 1.35f, violet ? C("#BB8AFF") : C("#6CF2CC"), 0.5f);
                    Take(p, r * 0.6f);
                }
                foreach (Vector3 p in Slots(9, 11.5f, 15f, 0.4f, 2.8f, 0.5f))   // vòng sau: nấm cổ thụ
                {
                    float h = _rng.Range(3.8f, 6.2f), r = _rng.Range(1.7f, 2.7f);
                    bool violet = _rng.Chance(0.5f);
                    Vector3 top = Mushroom(Sector(p), p, h, r, _rng.Int(9999), stem, caps[_rng.Int(caps.Length)], spot, 0.4f, 1.1f, violet, 16);
                    Glow(top - new Vector3(0f, 0.8f, 0f), r * 2.6f, violet ? 0f : 0.9f, violet ? 0.9f : 0f);
                    Lamp(top - new Vector3(0f, 0.9f, 0f), r * 1.5f, violet ? C("#BB8AFF") : C("#6CF2CC"), 0.45f);
                    Take(p, r * 0.5f);
                }
                for (int i = 0; i < 6; i++)
                    if (Spot(10.5f, 15f, 0.8f, out Vector3 p)) { DeadTree(Sector(p), p, _rng.Range(6f, 8.5f), _rng.Int(999), bark, 0.8f, 6); Occlude(p, 0.8f); }
                foreach ((float a, float r, bool v) in new[] { (-0.55f, 7.6f, false), (0.5f, 9f, true), (1.35f, 7.4f, false), (-1.7f, 8.2f, true), (2.7f, 8f, false) })   // trăng lọt qua tán nấm
                    Shaft(At(a, r) - new Vector3(0f, 0.3f, 0f), 1.5f, 9.5f, v ? C("#C9A8FF") : C("#A8F0E6"), 0.5f);
                for (int i = 0; i < 8; i++)
                    if (Spot(18f, 30f, 1.2f, out Vector3 p, false))
                    {
                        float r = _rng.Range(2.4f, 4.4f);
                        Mushroom(_s.Far, p, _rng.Range(6f, 11f), r, _rng.Int(9999), Pal.Mul(stem, 0.6f), caps[_rng.Int(caps.Length)], spot, 0.35f, 0.8f, _rng.Chance(0.5f), 12);
                    }
                for (int i = 0; i < 15; i++)   // khóm nấm con sát viền
                    if (Spot(6.45f, 7.7f, 0.42f, out Vector3 p))
                    {
                        bool violet = _rng.Chance(0.4f);
                        Vector4 cap = caps[_rng.Int(caps.Length)];
                        int n = 2 + _rng.Int(3);
                        for (int k = 0; k < n; k++)
                        {
                            float a = _rng.Range(0f, 2f * Pi), d = k == 0 ? 0f : _rng.Range(0.16f, 0.34f), s = k == 0 ? 1f : _rng.Range(0.45f, 0.7f);
                            Mushroom(_s.Low, p + new Vector3((float)Math.Cos(a) * d, 0f, (float)Math.Sin(a) * d), 0.72f * s, 0.27f * s, _rng.Int(9999), stem, cap, spot, 0.6f, 1.4f, violet, 9);
                        }
                        Glow(p + new Vector3(0f, 0.4f, 0f), 1.5f, violet ? 0f : 0.85f, violet ? 0.85f : 0f);
                        Occlude(p, 0.4f);
                    }
                Rocks(9, 6.6f, 9f, 0.5f, 1.1f, C("#5A5378"), C("#3F7A4C"), 0.85f);
                Tufts(130, CurbOut + 0.05f, 9.5f, 0.42f, C("#1C3A30"), C("#4FA583"), 0.55f);
            }

            /// <summary>2 khe nhìn thấy cả lúc đánh lẫn lúc ra trận: ngay 2 bên cổng (rad tính từ cổng).</summary>
            private static readonly float[] FallSlots = { -0.46f, 0.47f };

            /// <summary>Vách đá cao `h` m + thác rộng `w` đổ xuống mặt nước (hoặc mặt đất nếu cao hơn). Trả về chỗ dòng chảy chạm đáy.</summary>
            private Vector3 Waterfall(float fromGate, float h, float w, Vector4 stone, Vector4 cover, float amount, float r = 10.7f)
            {
                Cliff(At(fromGate, r), h, 1.55f, stone, cover, amount);
                Vector3 lip = At(fromGate, r - 1.0f);
                float y = Theme == 7 ? Height(lip.X, lip.Z) + 0.08f : _s.SurfaceY;
                Pour(new Vector3(lip.X, h - 0.55f, lip.Z), y, w, 0.3f);
                return new Vector3(lip.X, y, lip.Z);
            }

            /// <summary>Vách đá xếp tầng cao `h` m (nơi thác đổ xuống): 5 tảng chồng lùi dần, mặt trên phủ rêu / tro / cát.</summary>
            private void Cliff(Vector3 at, float h, float r, Vector4 stone, Vector4 cover, float amount)
            {
                MeshData m = Sector(at);
                float yaw = FaceIn(at), base0 = Math.Min(at.Y, 0f) - 0.4f;
                Matrix4x4 xf = Shapes.Place(new Vector3(at.X, 0f, at.Z), yaw);
                int k = 0;
                foreach ((float x, float z, float top, float s) in new[] { (0f, 0.2f, 1f, 1f), (-0.8f, 0.05f, 0.7f, 0.7f), (0.82f, 0.1f, 0.84f, 0.66f), (-0.62f, -0.5f, 0.3f, 0.5f), (0.66f, -0.46f, 0.24f, 0.48f) })
                {
                    Vector3 p = Vector3.Transform(new Vector3(x * r, 0f, z * r), xf);
                    float hh = h * top - base0;
                    Boulder(m, new Vector3(p.X, base0 + hh * 0.42f, p.Z), new Vector3(r * s * 1.5f, hh * 1.12f, r * s * 1.25f), _rng.Int(999), stone, cover, amount, yaw + _rng.Range(-20f, 20f), k++ == 0 ? 2 : 1, 0.12f);
                }
                _taken.Add(new Vector3(at.X, at.Z, r));
                Occlude(at, r);
            }

            /// <summary>Đảo bay: mặt cỏ, đáy đá vót nhọn (đồi gió).</summary>
            private void Islet(Vector3 at, float r, Vector4 stone, Vector4 grass)
            {
                int id = _rng.Int(999);
                var off = new Vector3(id * 0.31f, id * 0.17f, 0f);
                Shapes.Ico(_s.Far, SceneryMat.Solid, Shapes.Place(at, _rng.Range(0f, 360f)), new Vector3(r, r * 1.15f, r), 2,
                           d => (d.Y > 0f ? 1f - 0.76f * d.Y : 1f - 0.18f * (1f - Math.Abs(d.Y))) * (0.8f + 0.4f * Noise3.Fbm(d * 2f + off, 3)),
                           (q, n) => Pal.WithA(Pal.Lerp(Pal.Mul(stone, 0.6f + 0.5f * Noise3.Fbm(q * 1.4f + off, 2)), grass, Smooth(0.45f, 0.75f, n.Y)), 0f), smooth: false, extra: new Vector4(0.08f, 0f, 0f, 1f));
                for (int k = 0; k < 3; k++)
                {
                    float a = _rng.Range(0f, 2f * Pi), d = r * _rng.Range(0.15f, 0.5f), s = r * _rng.Range(0.2f, 0.32f);
                    Shapes.Ico(_s.Far, SceneryMat.Solid, Matrix4x4.CreateTranslation(at + new Vector3((float)Math.Cos(a) * d, r * 0.26f + s * 0.8f, (float)Math.Sin(a) * d)), new Vector3(s, s * 1.15f, s), 1, v => 0.86f + 0.3f * Noise3.Value(v * 2f + off),
                               (q, n) => Pal.WithA(Pal.Mul(grass, 0.62f + 0.4f * n.Y), 0f), extra: new Vector4(0.05f, 0f, 0f, 0.6f));
                }
            }

            /// <summary>Ốc đảo: mặt nước ngọc trong lòng chảo, viền đá, sậy.</summary>
            private void Oasis(Vector3 i, Vector4 stone, Vector4 sand)
            {
                MeshData w = _s.Water;
                const int seg = 24;
                float y = _s.SurfaceY;
                int c = w.AddVertex(new Vector3(i.X, y, i.Y), Vector3.UnitY, new Vector4(0.75f, 0f, 0f, 1f), new Vector2(i.X, i.Y)), first = w.VertexCount;
                for (int j = 0; j < 2; j++)
                for (int k = 0; k <= seg; k++)
                {
                    float a = k / (float)seg * 2f * Pi, r = i.Z * (j == 0 ? 0.62f : 1.05f);
                    float x = i.X + (float)Math.Cos(a) * r, z = i.Y + (float)Math.Sin(a) * r, d = y - Height(x, z);
                    w.AddVertex(new Vector3(x, y, z), Vector3.UnitY, new Vector4(Clamp01(d * 2f), Smooth(0.09f, 0f, d) * 0.7f, 0f, 1f), new Vector2(x, z));
                }
                for (int k = 0; k < seg; k++)
                {
                    w.AddTri(SceneryMat.Water, c, first + k + 1, first + k);
                    w.AddQuad(SceneryMat.Water, first + k, first + k + 1, first + seg + 2 + k, first + seg + 1 + k);
                }
                for (int k = 0; k < 9; k++)
                {
                    float a = k * 0.7f + _rng.Range(-0.15f, 0.15f), r = i.Z * _rng.Range(0.86f, 1.02f);
                    var p = new Vector3(i.X + (float)Math.Cos(a) * r, 0f, i.Y + (float)Math.Sin(a) * r);
                    p.Y = Height(p.X, p.Z) - 0.05f;
                    if (k % 3 == 0) Put(_s.Plants, FloraGen.Reeds(_rng.Int(999), _rng.Range(0.8f, 1.2f)), p, a * 57f, 1f, new Vector4(0.5f, 0.66f, 0.36f, 1f));
                    else Boulder(_s.Low, p, new Vector3(0.42f, 0.24f, 0.34f) * _rng.Range(0.8f, 1.5f), _rng.Int(999), stone, sand, 0.5f, a * 57f, 1);
                }
                Vector3 palm = new Vector3(i.X, 0f, i.Y) * ((float)Math.Sqrt(i.X * i.X + i.Y * i.Y) + i.Z * 0.95f) / (float)Math.Sqrt(i.X * i.X + i.Y * i.Y);
                palm.Y = Height(palm.X, palm.Z);
                Palm(Sector(palm), palm, _rng.Range(3.2f, 4.2f), _rng.Int(999), C("#8E6A44"), C("#6E9A3C"));
                Take(palm, 0.4f);
            }

            /// <summary>Thảm từ viền sân tới bậc cổng: nền đỏ, 2 mép vàng.</summary>
            private void Carpet(Vector4 cloth, Vector4 trim)
            {
                MeshData m = _s.Ground;
                const int rows = 8;
                int start = m.VertexCount;
                float a = _spec.GateAngle;
                Vector2 f = Polar(1f, a), side = new Vector2(-f.Y, f.X);
                for (int j = 0; j <= rows; j++)
                {
                    float r = Lerp(CurbOut + 0.02f, GateDistance - 0.9f, j / (float)rows);
                    foreach ((float u, Vector4 c) in new[] { (-0.62f, trim), (-0.54f, trim), (-0.53f, cloth), (0.53f, cloth), (0.54f, trim), (0.62f, trim) })
                    {
                        Vector2 q = f * r + side * u;
                        m.AddVertex(new Vector3(q.X, 0.012f + 0.01f * (float)Math.Sin(r * 7f + u * 3f), q.Y), Vector3.UnitY, Pal.WithA(c, 0f), default, new Vector4(0.15f, 0.04f, 0f, 0.2f));
                    }
                }
                for (int j = 0; j < rows; j++)
                foreach (int i in new[] { 0, 2, 4 })
                {
                    int q = start + j * 6 + i;
                    m.AddQuad(SceneryMat.Solid, q, q + 6, q + 7, q + 1);
                }
            }

            private void Rocks(int count, float r0, float r1, float s0, float s1, Vector4 stone, Vector4 cover, float amount, float gloss = 0.08f)
            {
                for (int i = 0; i < count; i++)
                {
                    float s = _rng.Range(s0, s1);
                    if (!Spot(r0, r1, s * 0.5f, out Vector3 p)) continue;
                    Boulder(_s.Low, p - new Vector3(0f, 0.08f, 0f), new Vector3(s, s * _rng.Range(0.6f, 0.95f), s * _rng.Range(0.75f, 1f)), _rng.Int(999), stone, cover, amount, _rng.Range(0f, 360f), s > 0.75f ? 2 : 1, gloss);
                    Occlude(p, s * 0.5f);
                }
            }

            // ------------------------------------------------------------------ 1. hồ sương mù

            private void MistLake()
            {
                Vector3 g = At(0f, 8.5f);
                _islets.Add(new Vector3(g.X, g.Z, 2.7f));
                foreach (Vector3 p in Slots(7, 8.6f, 11.8f, 0.3f, 3.6f)) _islets.Add(new Vector3(p.X, p.Z, _rng.Range(1.2f, 2.1f)));
                _s.SurfaceY = -0.36f;
                Sheet(_s.Water, SceneryMat.Water, CurbOut - 0.3f, 46f, 72, (x, z, r) => _s.SurfaceY, (x, z, r) =>
                {
                    float d = _s.SurfaceY - Height(x, z);
                    return new Vector4(Clamp01(d * 1.1f), Smooth(0.16f, 0f, d) * 0.8f, 0f, 1f);
                });
                Vector4 stone = C("#7C9199"), moss = C("#5E8C62");
                for (int k = 1; k < _islets.Count; k++)
                {
                    Vector3 i = _islets[k];
                    var c = new Vector3(i.X, Height(i.X, i.Y), i.Y);
                    float yaw = _rng.Range(0f, 360f);
                    if (k % 2 == 1)
                    {
                        TreeModel t = TreeGen.Build(k % 4 == 1 ? TreeKind.Willow : TreeKind.Pine, _rng.Int(999), _rng.Range(0.62f, 0.8f), true);
                        Put(Sector(c), t.Mesh, c, yaw, 1f, new Vector4(0.42f, 0.62f, 0.62f, 1f));
                        Take(c, 0.6f);
                    }
                    else
                    {
                        Vector3 lamp = StoneLantern(Sector(c), c, 1.7f, stone, moss, 0.6f, true, 1.9f);
                        Glow(lamp, 3.2f, 0f, 1.2f);
                        Lamp(lamp, 1.7f, C("#FFB45C"), 0.85f);
                        Take(c, 0.4f);
                    }
                    for (int q = 0; q < 3; q++)
                    {
                        float a = _rng.Range(0f, 2f * Pi), d = i.Z * _rng.Range(0.5f, 0.75f), x = i.X + (float)Math.Cos(a) * d, z = i.Y + (float)Math.Sin(a) * d;
                        var at = new Vector3(x, Height(x, z) - 0.05f, z);
                        if (q == 0) Boulder(_s.Low, at, new Vector3(0.7f, 0.5f, 0.6f) * _rng.Range(0.8f, 1.4f), _rng.Int(999), stone, moss, 0.7f, a * 57f, 1, 0.35f);
                        else Put(_s.Plants, FloraGen.Reeds(_rng.Int(999), _rng.Range(0.9f, 1.4f)), at, a * 57f, 1f, new Vector4(0.42f, 0.6f, 0.55f, 1f));
                    }
                }
                foreach (float s in new[] { -0.52f, 0.52f, -1.35f, 1.35f, -2.25f, 2.25f, Pi })   // trụ đèn đá mọc từ mặt nước quanh sân
                {
                    Vector3 p = At(s, 6.95f);
                    p.Y = -0.12f;
                    PaintFn wet = (q, n) => Pal.WithA(Pal.Lerp(Pal.Mul(stone, 0.7f + 0.35f * Noise3.Fbm(q * 2.4f, 2)), moss, 0.6f * Smooth(0.5f, 0.9f, n.Y)), 0f);
                    Prism(_s.Low, Shapes.Place(p, s * 40f), 7, 0.5f, 0.38f, 0.16f, 0f, wet, wet, new Vector4(0.4f, 0f, 0f, 1f), 1.1f);
                    Vector3 lamp = StoneLantern(_s.Low, p + new Vector3(0f, 0.16f, 0f), 1.12f, stone, moss, 0.55f, true, 2f);
                    Glow(lamp, 3f, 0f, 1.5f);
                    Lamp(lamp, 1.25f, C("#FFB45C"), 0.95f);
                    _taken.Add(new Vector3(p.X, p.Z, 0.7f));
                }
                for (int i = 0; i < 26; i++)
                    if (Spot(6.7f, 12f, 0.45f, out Vector3 p) && p.Y < -0.6f)
                    {
                        p.Y = _s.SurfaceY + 0.012f;
                        if (i % 3 == 0) Put(_s.Plants, FloraGen.Lotus(_rng.Int(999), _rng.Range(1.1f, 1.7f)), p, _rng.Range(0f, 360f), 1f, new Vector4(0.62f, 0.72f, 0.68f, 1f));
                        else
                            for (int k = 0; k < 3; k++)
                                Put(_s.Plants, FloraGen.LilyPad(_rng.Int(999), _rng.Range(0.16f, 0.32f), _rng.Chance(0.3f)), p + new Vector3(_rng.Range(-0.4f, 0.4f), k * 0.002f, _rng.Range(-0.4f, 0.4f)), _rng.Range(0f, 360f), 1f, new Vector4(0.42f, 0.62f, 0.55f, 1f));
                    }
                Rocks(8, 6.7f, 10f, 0.6f, 1.2f, stone, moss, 0.6f, 0.4f);
                foreach (float s in FallSlots)   // vách đá phủ rêu, thác đổ xuống hồ 2 bên cổng
                {
                    Vector3 lip = Waterfall(s, s < 0f ? 3.7f : 3.0f, 1.2f, stone, moss, 0.55f);
                    Lamp(new Vector3(lip.X, _s.SurfaceY + 0.2f, lip.Z), 1.3f, C("#E8FBFF"), 0.45f);
                }
                foreach (float s in new[] { -0.3f, 0.95f, -1.5f }) Shaft(At(s, 9.5f), 1.7f, 10f, C("#FFF0CC"), 0.42f);
            }

            // ------------------------------------------------------------------ 2. đồi cỏ gió

            private void WindHill()
            {
                Vector4 stone = C("#A8A690"), moss = C("#6F9A46"), pole = C("#8A6A4A");
                Vector4[] cloth = { C("#E0503F"), C("#F2B438"), C("#3FA6C9"), C("#F4F1E4"), C("#7BB84A") };
                foreach (Vector3 p in Slots(7, 7.6f, 8.8f, 0.3f, 2.7f))   // bia đá cổ dựng quanh sân
                {
                    float h = _rng.Range(1.3f, 2.3f);
                    MeshData m = Sector(p);
                    int id = _rng.Int(999);
                    var off = new Vector3(id * 0.3f, 0f, id * 0.7f);
                    PaintFn paint = (q, n) => Pal.WithA(Pal.Lerp(Pal.Mul(stone, 0.68f + 0.5f * Noise3.Fbm(q * 1.7f + off, 3)), moss, 0.85f * Smooth(0.45f, 0.85f, n.Y) + 0.5f * Smooth(0.5f, 0f, q.Y) * Noise3.Value(q * 3f + off)), 0f);
                    Matrix4x4 xf = Shapes.Place(p - new Vector3(0f, 0.15f, 0f), FaceIn(p) + _rng.Range(-14f, 14f), 1f, _rng.Range(-7f, 7f), _rng.Range(-6f, 6f));
                    Shapes.RoundedBox(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(0f, h * 0.5f, 0f) * xf, new Vector3(0.78f, h, 0.42f), paint, 0.12f, new Vector4(0.08f, 0f, 0f, 1f));
                    int from = m.VertexCount;
                    for (int k = 0; k < 3; k++)   // chữ khắc sáng nhẹ, quay vào sân
                        Shapes.RoundedBox(m, SceneryMat.Solid, Shapes.Place(new Vector3(_rng.Range(-0.1f, 0.1f), h * (0.35f + 0.2f * k), -0.215f), 0f, 1f, 0f, _rng.Range(-40f, 40f)) * xf, new Vector3(0.05f, 0.26f, 0.02f), Shapes.Flat(new Vector4(0.9f, 0.95f, 0.8f, 0f)), 0f);
                    SetOwn(m, from, 0.8f, 0f);
                    Take(p, 0.5f);
                }
                int c0 = 0;
                foreach (float s in new[] { -0.36f, 0.36f, -0.95f, 0.95f, -1.7f, 1.7f, -2.5f, 2.5f })   // cờ đuôi nheo
                {
                    Vector3 p = At(s, 6.75f);
                    Pennant(Sector(p), p, _rng.Range(2.3f, 2.8f), 1.5f, 55f + _rng.Range(-12f, 12f), pole, cloth[c0 % cloth.Length], cloth[(c0 + 3) % cloth.Length]);
                    c0++;
                    Take(p, 0.15f);
                }
                Windmill(At(0.72f, 12.2f));
                foreach (Vector3 p in Slots(5, 10f, 12f, 0.35f, 4f, 0.3f))
                {
                    TreeModel t = TreeGen.Build(_rng.Chance(0.5f) ? TreeKind.Birch : TreeKind.Oak, _rng.Int(999), _rng.Range(0.75f, 0.95f), true);
                    Put(Sector(p), t.Mesh, p - new Vector3(0f, 0.08f, 0f), _rng.Range(0f, 360f), 1f, new Vector4(0.62f, 0.68f, 0.42f, 1f));
                    Take(p, 0.9f);
                }
                Rocks(8, 6.6f, 10f, 0.4f, 0.9f, stone, moss, 0.8f);
                Tufts(260, CurbOut + 0.02f, 11f, 0.4f, C("#4C7A2C"), C("#A8CC58"));
                for (int i = 0; i < 44; i++)
                    if (Spot(6.3f, 9.5f, 0.12f, out Vector3 p, true, 6))
                        Put(_s.Plants, FloraGen.Flower((FlowerKind)_rng.Int(5), _rng.Int(999)), p, _rng.Range(0f, 360f), _rng.Range(1.3f, 1.9f), new Vector4(0.8f, 0.8f, 0.72f, 1f));
                foreach (Vector3 p in Slots(5, 34f, 46f, 0.4f, 0f)) Hill(new Vector3(p.X, -9f, p.Z), _rng.Range(10f, 17f), _rng.Range(9f, 14f), _rng.Int(99), C("#4C8A4C"), C("#8FB86A"));
                foreach ((float a, float r, float y, float s) in new[] { (-0.62f, 15f, 4.4f, 1.9f), (0.36f, 21f, 7.4f, 2.4f), (1.5f, 16f, 5f, 1.8f), (-1.9f, 17f, 5.6f, 2f) })   // đảo bay có thác
                {
                    Vector3 p = At(a, r);
                    p.Y = y;
                    Islet(p, s, C("#9A8C70"), C("#7FB04A"));
                    Vector3 lip = p - new Vector3((float)Math.Cos(_spec.GateAngle + a), 0f, (float)Math.Sin(_spec.GateAngle + a)) * (s * 0.8f);
                    Pour(lip + new Vector3(0f, s * 0.2f, 0f), y - 7.5f, s * 0.55f, 0.5f);
                }
                foreach (float s in new[] { -0.95f, 0.5f, 1.9f }) Shaft(At(s, 9f), 1.9f, 11f, C("#FFF3C0"), 0.32f);
            }

            /// <summary>Cối xay gió: thân tháp vôi trắng, mái đỏ; cánh quạt là lưới riêng để quay lúc chơi.</summary>
            private void Windmill(Vector3 p)
            {
                MeshData m = Sector(p);
                p.Y = Height(p.X, p.Z) - 0.2f;
                float yaw = FaceIn(p);
                Matrix4x4 xf = Shapes.Place(p, yaw);
                Vector4 wall = C("#E9E0CC"), roof = C("#C8553F"), wood = C("#8A6242"), stone = C("#9A9684");
                PaintFn plaster = (q, n) => Pal.WithA(Pal.Mul(wall, 0.8f + 0.3f * Noise3.Fbm(q * 1.6f, 2)), 0f);
                Shapes.Lathe(m, SceneryMat.Solid, xf, new[] { new Vector2(1.25f, -0.4f), new Vector2(1.18f, 0.55f), new Vector2(1.06f, 0.6f) }, 12, (q, n) => Pal.WithA(Pal.Mul(stone, 0.7f + 0.5f * Noise3.Fbm(q * 3f, 2)), 0f), new Vector4(0.05f, 0f, 0f, 1f));
                Shapes.Lathe(m, SceneryMat.Solid, xf, new[] { new Vector2(1.04f, 0.6f), new Vector2(0.86f, 2.1f), new Vector2(0.74f, 3.5f) }, 12, plaster, new Vector4(0.05f, 0f, 0f, 0.6f));
                Shapes.Lathe(m, SceneryMat.Solid, xf, new[] { new Vector2(0.98f, 3.42f), new Vector2(0.94f, 3.52f), new Vector2(0.5f, 4.15f), new Vector2(0.02f, 4.6f) }, 12, (q, n) => Pal.WithA(Pal.Mul(roof, 0.8f + 0.3f * ((q.Y * 5f) % 1f)), 0f), new Vector4(0.1f, 0f, 0f, 0.4f));
                Shapes.RoundedBox(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(0f, 0.75f, -1.0f) * xf, new Vector3(0.55f, 1.05f, 0.14f), Shapes.Flat(wood), 0.03f, new Vector4(0.1f, 0f, 1f, 0f));
                int from = m.VertexCount;
                Shapes.RoundedBox(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(0f, 2.25f, -0.84f) * xf, new Vector3(0.34f, 0.42f, 0.1f), Shapes.Flat(new Vector4(1f, 0.85f, 0.55f, 0f)), 0.03f);
                SetOwn(m, from, 0.9f, 0f);
                Shapes.Tube(m, SceneryMat.Solid, new[] { Vector3.Transform(new Vector3(0f, 3.3f, -0.5f), xf), Vector3.Transform(new Vector3(0f, 3.3f, -1.12f), xf) }, new[] { 0.08f, 0.08f }, 7, Shapes.Flat(wood));
                // cánh quạt: gốc ở trục, quay quanh trục -Z của cối xay
                MeshData s = _s.Spin;
                for (int k = 0; k < 4; k++)
                {
                    Matrix4x4 r = Matrix4x4.CreateRotationZ(k * Pi * 0.5f);
                    Shapes.RoundedBox(s, SceneryMat.Solid, Matrix4x4.CreateTranslation(0f, 1.05f, 0f) * r, new Vector3(0.08f, 2.1f, 0.07f), Shapes.Flat(wood), 0f, new Vector4(0.1f, 0f, 1f, 0f));
                    for (int j = 0; j < 5; j++)
                        Shapes.RoundedBox(s, SceneryMat.Solid, Matrix4x4.CreateTranslation(0.24f, 0.55f + j * 0.36f, 0.02f) * r, new Vector3(0.44f, 0.3f, 0.02f), Shapes.Flat(j % 2 == 0 ? wall : C("#D9E8E4")), 0f, new Vector4(0.05f, 0.08f, 0f, 0f));
                }
                Shapes.Ico(s, SceneryMat.Solid, Matrix4x4.Identity, new Vector3(0.16f), 1, null, Shapes.Flat(roof));
                Vector3 hub = Vector3.Transform(new Vector3(0f, 3.3f, -1.16f), xf);
                _s.SpinPos = hub;
                _s.SpinYaw = yaw;
                _taken.Add(new Vector3(p.X, p.Z, 1.8f));
                Occlude(p, 1.3f);
            }

            // ------------------------------------------------------------------ 3. hang pha lê

            private void CrystalCave()
            {
                Vector4[] dark = { C("#47248C"), C("#1D5A8C"), C("#8A2A7C") }, bright = { C("#CFA2FF"), C("#8CEBFF"), C("#FFA6E8") };
                Vector4 rock = C("#3C2E6A"), rockHi = C("#6A55AE");
                int k = 0;
                foreach (Vector3 p in Slots(9, 7.3f, 8.5f, 0.3f, 2.5f))   // cụm pha lê lớn sát mép vực
                {
                    int c = k++ % 3;
                    float h = _rng.Range(1.6f, 3.1f);
                    CrystalCluster(Sector(p), p, h, _rng.Range(0.24f, 0.36f), 6, _rng.Int(999), dark[c], bright[c], 1f, 0.7f);
                    Boulder(_s.Low, p - new Vector3(0f, 0.1f, 0f), new Vector3(1.3f, 0.5f, 1.1f), _rng.Int(99), rock, rockHi, 0.3f, _rng.Range(0f, 360f), 1, 0.3f);
                    Glow(p + new Vector3(0f, h * 0.45f, 0f), 3.3f, c == 1 ? 0f : 1f, c == 1 ? 1f : 0f);
                    Lamp(p + new Vector3(0f, h * 0.5f, 0f), h * 0.95f, c == 0 ? C("#B884FF") : c == 1 ? C("#6AE2FF") : C("#FF8AE0"), 0.5f);
                    Shine(p + new Vector3(0f, h * 0.92f, 0f), 0.55f, 0.55f, 3, C("#F3E6FF"), 1.7f);
                    Take(p, 0.8f);
                }
                for (int i = 0; i < 16; i++)   // pha lê con mọc sát viền
                    if (Spot(6.4f, 7.6f, 0.3f, out Vector3 p))
                    {
                        int c = _rng.Int(3);
                        CrystalCluster(_s.Low, p, _rng.Range(0.35f, 0.75f), 0.09f, 4, _rng.Int(999), dark[c], bright[c], 1.1f, 0.8f);
                        Glow(p + new Vector3(0f, 0.25f, 0f), 1.3f, c == 1 ? 0f : 0.8f, c == 1 ? 0.8f : 0f);
                    }
                foreach (Vector3 p in Slots(12, 11f, 16f, 0.4f, 3f))   // măng đá khổng lồ mọc từ đáy vực
                {
                    float h = _rng.Range(9f, 14f);
                    var at = new Vector3(p.X, -7.5f, p.Z);
                    Spire(Sector(p), at, h, _rng.Range(1.3f, 2.2f), _rng.Int(999), rock, rockHi, 0.35f);
                    if (_rng.Chance(0.6f))
                    {
                        int c = _rng.Int(3);
                        CrystalCluster(Sector(p), at + new Vector3(0f, h * 0.55f, 0f), 2.2f, 0.3f, 4, _rng.Int(999), dark[c], bright[c], 0.9f, 1.4f);
                    }
                }
                var hang = new MeshData("Hang");   // nhũ đá treo từ trần hang (thấy ở góc máy thấp)
                foreach (Vector3 p in Slots(12, 10f, 24f, 0.45f, 0f))
                {
                    var one = new MeshData();
                    Spire(one, Vector3.Zero, _rng.Range(5f, 10f), _rng.Range(0.9f, 1.8f), _rng.Int(999), Pal.Mul(rock, 0.7f), rockHi, 0.35f);
                    hang.Append(one, Matrix4x4.CreateRotationX(Pi) * Matrix4x4.CreateTranslation(p.X, _rng.Range(13f, 17f), p.Z));
                }
                _s.Far.Append(hang);
                foreach ((float a, float r, bool cyan) in new[] { (-0.5f, 8.6f, true), (0.45f, 9.4f, false), (1.25f, 8f, true), (-1.6f, 8.6f, false), (2.6f, 8.4f, true) })   // tia sáng lọt qua trần hang
                    Shaft(At(a, r) - new Vector3(0f, 0.4f, 0f), 1.25f, 11f, cyan ? C("#8CEBFF") : C("#CFA2FF"), 0.55f);
                foreach (Vector3 p in Slots(6, 24f, 32f, 0.4f, 0f))
                {
                    Spire(_s.Far, new Vector3(p.X, -8f, p.Z), _rng.Range(16f, 26f), _rng.Range(3f, 5f), _rng.Int(999), Pal.Mul(rock, 0.8f), rockHi, 0.2f);
                    int c = _rng.Int(3);
                    CrystalCluster(_s.Far, new Vector3(p.X * 0.86f, 0f, p.Z * 0.86f), _rng.Range(4f, 7f), 0.7f, 5, _rng.Int(999), dark[c], bright[c], 1f, 0.7f);
                }
                Rocks(9, 6.5f, 8.6f, 0.4f, 0.9f, rock, rockHi, 0.35f, 0.35f);
            }

            // ------------------------------------------------------------------ 4. núi lửa

            private void LavaLake()
            {
                Vector3 g = At(0f, 8.5f);
                _islets.Add(new Vector3(g.X, g.Z, 2.7f));
                List<Vector3> big = Slots(8, 8.4f, 11f, 0.3f, 3.8f);
                foreach (Vector3 p in big) _islets.Add(new Vector3(p.X, p.Z, _rng.Range(1.0f, 1.7f)));
                _s.SurfaceY = -0.52f;
                _s.FlowKind = TowerFlowKind.Lava;
                Sheet(_s.Flow, SceneryMat.Glow, CurbOut - 0.4f, 40f, 64, (x, z, r) => _s.SurfaceY, (x, z, r) =>
                {
                    float d = _s.SurfaceY - Height(x, z);
                    float shore = Math.Max(Smooth(0.5f, 0.02f, d), Smooth(CurbOut + 0.55f, CurbOut + 0.05f, r));
                    return new Vector4(shore, 0f, 0f, 1f);
                });
                Vector4 rock = C("#3B2E2D"), top = C("#5B4844"), ash = C("#241B1C");
                foreach (Vector3 p in big)   // cụm cột đá núi lửa 6 cạnh, cao thấp như ống sáo
                {
                    float h0 = _rng.Range(1.1f, 2.6f);
                    MeshData m = Sector(p);
                    int n = 6 + _rng.Int(4);
                    for (int k = 0; k < n; k++)
                    {
                        float a = k * 2.4f, d = 0.34f * (float)Math.Sqrt(k), h = Math.Max(0.25f, h0 * (1f - 0.12f * k) * _rng.Range(0.75f, 1.1f)), tone = _rng.Range(0.8f, 1.15f);
                        Prism(m, Shapes.Place(new Vector3(p.X + (float)Math.Cos(a) * d, -0.35f, p.Z + (float)Math.Sin(a) * d), _rng.Range(0f, 60f), 1f, _rng.Range(-3f, 3f), _rng.Range(-3f, 3f)), 6, 0.24f, 0.22f, h + 0.35f, _rng.Range(-0.1f, 0.1f),
                              (q, nn) => Pal.WithA(Pal.Mul(rock, tone * (0.7f + 0.5f * Smooth(0f, h, q.Y))), 0f), (q, nn) => Pal.WithA(Pal.Mul(top, tone), 0f), new Vector4(0.18f, 0f, 0.4f, 0.8f), 0.6f);
                    }
                    Occlude(p, 0.8f);
                    Glow(new Vector3(p.X, -0.35f, p.Z), 2.4f, 0.9f, 0f);
                }
                for (int k = 0; k < 18; k++)   // ánh dung nham hắt lên viền sân
                {
                    float a = k / 18f * 2f * Pi;
                    Glow(new Vector3((float)Math.Cos(a) * 6.75f, -0.4f, (float)Math.Sin(a) * 6.75f), 2.1f, 0.62f, 0f);
                }
                foreach (float s in new[] { -0.36f, 0.36f, -1.25f, 1.25f, -2.2f, 2.2f })   // chậu lửa trên viền
                {
                    Vector3 p = At(s, 5.72f);
                    p.Y = CurbTop;
                    Vector3 f = Brazier(_s.Low, p, 0.62f, C("#4A3A38"), false, 1.8f);
                    Fire(f - new Vector3(0f, 0.04f, 0f), 0.85f, C("#FF7A2A"));
                    Glow(f + new Vector3(0f, 0.2f, 0f), 2.2f, 0.95f, 0f);
                }
                for (int i = 0; i < 12; i++)   // tảng đá trôi trên dung nham
                    if (Spot(7f, 13f, 0.6f, out Vector3 p))
                    {
                        float s = _rng.Range(0.6f, 1.3f);
                        Boulder(_s.Low, new Vector3(p.X, -0.72f, p.Z), new Vector3(s, 0.55f, s * 0.8f), _rng.Int(999), rock, ash, 0.6f, _rng.Range(0f, 360f), 1, 0.15f);
                        Glow(new Vector3(p.X, -0.5f, p.Z), s * 1.1f, 0.7f, 0f);
                    }
                foreach (Vector3 p in Slots(8, 16f, 20f, 0.45f, 0f)) Spire(_s.Far, new Vector3(p.X, -1f, p.Z), _rng.Range(4f, 9f), _rng.Range(1.4f, 2.6f), _rng.Int(999), rock, ash, 0.1f, 0f, 0.2f);
                foreach (float s in FallSlots)   // vách đá, dung nham đổ xuống hồ
                {
                    float h = s < 0f ? 3.9f : 3.2f;
                    Vector3 lip = Waterfall(s, h, 1.05f, rock, ash, 0.2f);
                    Lamp(new Vector3(lip.X, _s.SurfaceY + 0.4f, lip.Z), 1.8f, C("#FF7A2A"), 0.9f);
                    Lamp(new Vector3(lip.X, h * 0.5f, lip.Z), 1.7f, C("#FF5A1E"), 0.5f);
                    Glow(new Vector3(lip.X, h * 0.45f, lip.Z), 3f, 1.2f, 0f);
                }
            }

            // ------------------------------------------------------------------ 5. đầm lầy

            private void Swamp()
            {
                _s.SurfaceY = -0.2f;
                Sheet(_s.Water, SceneryMat.Water, CurbOut - 0.3f, 44f, 72, (x, z, r) => _s.SurfaceY, (x, z, r) =>
                {
                    float d = _s.SurfaceY - Height(x, z);
                    return new Vector4(Clamp01(d * 2.2f), Smooth(0.07f, 0f, d) * 0.5f, 0f, 1f);
                });
                Vector4 bark = C("#3E3826"), moss = C("#6E9430"), stem = C("#C6C79A"), spot = C("#F2FFC4");
                foreach (Vector3 p in Slots(6, 8f, 10.5f, 0.3f, 2.8f))   // cây khô rễ chằng chịt, rêu rủ
                {
                    MeshData m = Sector(p);
                    int from = m.VertexCount;
                    float h = _rng.Range(3.2f, 5f);
                    DeadTree(m, new Vector3(p.X, Math.Max(p.Y, _s.SurfaceY - 0.1f), p.Z), h, _rng.Int(999), bark, 1.25f, 7);
                    Vines(m, from, 7, moss);
                    Take(p, 0.7f);
                }
                for (int i = 0; i < 5; i++)
                    if (Spot(14f, 22f, 1f, out Vector3 p, false)) DeadTree(_s.Far, p, _rng.Range(6f, 10f), _rng.Int(999), Pal.Mul(bark, 0.7f), 1.1f, 4);
                foreach (float s in FallSlots)   // vách đá ngấm nhựa độc
                {
                    float h = s < 0f ? 3.3f : 2.7f;
                    Vector3 lip = Waterfall(s, h, 1f, C("#5C5646"), moss, 0.7f);
                    Lamp(new Vector3(lip.X, _s.SurfaceY + 0.3f, lip.Z), 1.5f, C("#BDF24E"), 0.6f);
                    Glow(new Vector3(lip.X, h * 0.4f, lip.Z), 2.8f, 0.8f, 0f);
                }
                foreach (float s in new[] { -0.3f, 1.1f, -1.6f }) Shaft(At(s, 8.8f), 1.5f, 9f, C("#E6FFA8"), 0.4f);
                Vector4[] caps = { C("#8A4FB0"), C("#A8842C"), C("#7A3F9A") };
                for (int i = 0; i < 8; i++)
                    if (Spot(6.5f, 8.6f, 0.4f, out Vector3 p))
                    {
                        for (int k = 0; k < 2; k++)
                        {
                            float a = k * 2.2f + i, s = k == 0 ? 1f : 0.6f, d = k == 0 ? 0f : 0.26f;
                            Mushroom(_s.Low, p + new Vector3((float)Math.Cos(a) * d, 0f, (float)Math.Sin(a) * d), 0.62f * s, 0.26f * s, _rng.Int(999), stem, caps[_rng.Int(3)], spot, 0.35f, 1.2f, false, 9);
                        }
                        Glow(p + new Vector3(0f, 0.35f, 0f), 1.5f, 0.8f, 0f);
                        Lamp(p + new Vector3(0f, 0.4f, 0f), 0.75f, C("#B884FF"), 0.45f);
                    }
                for (int i = 0; i < 20; i++)
                    if (Spot(6.5f, 12f, 0.3f, out Vector3 p))
                    {
                        if (p.Y < _s.SurfaceY - 0.04f && i % 2 == 0)
                            for (int k = 0; k < 3; k++)
                                Put(_s.Plants, FloraGen.LilyPad(_rng.Int(999), _rng.Range(0.14f, 0.26f), _rng.Chance(0.2f)), new Vector3(p.X + _rng.Range(-0.35f, 0.35f), _s.SurfaceY + 0.012f + k * 0.002f, p.Z + _rng.Range(-0.35f, 0.35f)), _rng.Range(0f, 360f), 1f, new Vector4(0.42f, 0.5f, 0.26f, 1f));
                        else Put(_s.Plants, FloraGen.Reeds(_rng.Int(999), _rng.Range(0.8f, 1.35f)), p, _rng.Range(0f, 360f), 1f, new Vector4(0.45f, 0.5f, 0.28f, 1f));
                    }
                Rocks(9, 6.5f, 10f, 0.45f, 1f, C("#5A5D44"), moss, 0.95f, 0.3f);
                Tufts(120, CurbOut + 0.03f, 9.5f, 0.42f, C("#2A3418"), C("#7C9C36"), 0.3f);
                foreach (Vector3 p in Slots(4, 6.9f, 7.4f, 0.3f, 2f, 0.4f))   // đèn lồng ma trơi treo cọc gỗ
                {
                    MeshData m = _s.Low;
                    Vector4 wood = C("#4E4228");
                    Shapes.Tube(m, SceneryMat.Solid, new[] { p - new Vector3(0f, 0.3f, 0f), p + new Vector3(0.05f, 0.7f, 0f), p + new Vector3(0.02f, 1.25f, 0.03f) }, new[] { 0.06f, 0.05f, 0.04f }, 6, Shapes.Flat(wood), extra: new Vector4(0.05f, 0f, 1f, 0f));
                    float a = FaceIn(p) * Pi / 180f;
                    var d = new Vector3(-(float)Math.Sin(a), 0f, -(float)Math.Cos(a)) * 0.34f;
                    Shapes.Tube(m, SceneryMat.Solid, new[] { p + new Vector3(0f, 1.18f, 0f), p + d + new Vector3(0f, 1.24f, 0f) }, new[] { 0.03f, 0.02f }, 5, Shapes.Flat(wood), extra: new Vector4(0.05f, 0f, 1f, 0f));
                    int from = m.VertexCount;
                    Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(p + d + new Vector3(0f, 1.02f, 0f)), new Vector3(0.1f, 0.13f, 0.1f), 1, null, Shapes.Flat(new Vector4(0.95f, 1f, 0.8f, 0f)));
                    SetOwn(m, from, 0f, 2f);
                    Glow(p + d + new Vector3(0f, 1f, 0f), 2.7f, 0f, 1.3f);
                    _s.Flames.Add(new Vector4(p.X + d.X, 1.02f, p.Z + d.Z, 0.3f));
                    Lamp(p + d + new Vector3(0f, 1.02f, 0f), 1.1f, C("#4FE8B4"), 0.95f);
                    Occlude(p, 0.2f);
                }
            }

            /// <summary>Rêu / dây leo rủ từ cành (chọn đỉnh cao của cây vừa dựng làm chỗ treo).</summary>
            private void Vines(MeshData m, int from, int count, Vector4 col)
            {
                int n = m.VertexCount - from;
                if (n < 40) return;
                for (int k = 0, tries = 0; k < count && tries < count * 8; tries++)
                {
                    Vector3 a = m.Pos[from + _rng.Int(n)];
                    if (a.Y < 1.7f) continue;
                    k++;
                    float len = Math.Min(a.Y - 0.8f, _rng.Range(0.5f, 1.5f)), ang = _rng.Range(0f, Pi), w = _rng.Range(0.05f, 0.1f);
                    var side = new Vector3((float)Math.Cos(ang), 0f, (float)Math.Sin(ang)) * w;
                    var nrm = Vector3.Normalize(new Vector3(-side.Z, 0.05f, side.X) * 8f + new Vector3(0f, 0.5f, 0f));
                    int start = m.VertexCount;
                    for (int i = 0; i <= 4; i++)
                    {
                        float t = i / 4f, ww = 1f - 0.8f * t * t;
                        Vector3 c = a - new Vector3(0f, len * t, 0f);
                        Vector4 cc = Pal.WithA(Pal.Mul(col, 0.55f + 0.5f * t), 0.1f + 0.7f * t);
                        m.AddVertex(c - side * ww, nrm, cc);
                        m.AddVertex(c + side * ww, nrm, cc);
                    }
                    for (int i = 0; i < 4; i++)
                    {
                        int q = start + i * 2;
                        m.AddQuad(SceneryMat.Grass, q, q + 1, q + 3, q + 2);
                    }
                }
            }

            // ------------------------------------------------------------------ 6. đồng tuyết

            private void SnowField()
            {
                Vector4 needle = C("#2F5D63"), snow = C("#F3F8FD"), rock = C("#7E93AA"), iceD = C("#3F86BE"), iceB = C("#D4F3FF");
                foreach (Vector3 p in Slots(9, 8.3f, 10f, 0.32f, 2.9f))
                {
                    SnowPine(Sector(p), p, _rng.Range(2.7f, 4.4f), _rng.Int(999), needle, snow, 0.9f);
                    Take(p, 0.9f);
                }
                foreach (Vector3 p in Slots(8, 11.5f, 15f, 0.45f, 2.8f, 0.5f)) SnowPine(Sector(p), p, _rng.Range(4.5f, 7f), _rng.Int(999), needle, snow, 0.8f);
                for (int i = 0; i < 5; i++)
                    if (Spot(18f, 26f, 1.2f, out Vector3 p, false)) SnowPine(_s.Far, p, _rng.Range(6f, 9.5f), _rng.Int(999), needle, snow, 0.7f);
                foreach (Vector3 p in Slots(6, 7.0f, 7.9f, 0.32f, 2.4f, 0.35f))   // gai băng
                {
                    float h = _rng.Range(0.9f, 1.7f);
                    CrystalCluster(h > 1.4f ? Sector(p) : _s.Low, p, h, 0.2f, 5, _rng.Int(999), iceD, iceB, 0.34f, 0.65f);
                    Glow(p + new Vector3(0f, 0.4f, 0f), 1.9f, 0.4f, 0f);
                    Shine(p + new Vector3(0.05f, h * 0.9f, 0f), 0.5f, 0.5f, 3, C("#EAFBFF"), 1.6f);
                    Lamp(p + new Vector3(0f, h * 0.45f, 0f), h * 0.9f, C("#8FDCFF"), 0.35f);
                    Take(p, 0.6f);
                }
                foreach (float s in new[] { -0.4f, 0.4f, -1.5f, 1.5f, -2.6f, 2.6f })   // đèn đá phủ tuyết, ánh vàng ấm giữa trời xanh lạnh
                {
                    Vector3 p = At(s, 6.55f);
                    Vector3 lamp = StoneLantern(_s.Low, p - new Vector3(0f, 0.04f, 0f), 1.1f, rock, snow, 0.95f, true, 2f);
                    Glow(lamp, 2.8f, 0f, 1.35f);
                    Lamp(lamp, 1.2f, C("#FFB45C"), 0.85f);
                    Take(p, 0.35f);
                }
                Snowman(At(-0.72f, 7.35f), snow);
                Rocks(9, 6.8f, 10f, 0.5f, 1.2f, rock, snow, 1f);
                foreach (float a in new[] { -0.42f, 0.5f, 1.9f }) Peak(At(a, 40f), _rng.Range(11f, 17f), _rng.Range(8f, 12f), C("#7D9CBE"), snow);
            }

            private void Snowman(Vector3 p, Vector4 snow)
            {
                MeshData m = _s.Low;
                float yaw = FaceIn(p);
                Matrix4x4 xf = Shapes.Place(p, yaw);
                PaintFn body = (q, n) => Pal.WithA(Pal.Mul(snow, 0.92f + 0.1f * Noise3.Value(q * 6f)), 0f);
                var ex = new Vector4(0.2f, 0f, 0f, 0.1f);
                Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(0f, 0.26f, 0f) * xf, new Vector3(0.36f, 0.32f, 0.36f), 2, d => 0.97f + 0.06f * Noise3.Value(d * 3f), body, extra: ex);
                Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(0f, 0.68f, 0f) * xf, new Vector3(0.26f, 0.24f, 0.26f), 2, null, body, extra: ex);
                Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(0f, 1.0f, 0f) * xf, new Vector3(0.19f), 2, null, body, extra: ex);
                Shapes.Tube(m, SceneryMat.Solid, new[] { Vector3.Transform(new Vector3(0f, 1.0f, -0.17f), xf), Vector3.Transform(new Vector3(0f, 0.98f, -0.4f), xf) }, new[] { 0.035f, 0.004f }, 6, Shapes.Flat(C("#F08A2E")));
                foreach (float s in new[] { -1f, 1f })
                {
                    Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(s * 0.07f, 1.06f, -0.17f) * xf, new Vector3(0.022f), 0, null, Shapes.Flat(C("#1D1A22")));
                    Shapes.Tube(m, SceneryMat.Solid, new[] { Vector3.Transform(new Vector3(s * 0.22f, 0.72f, 0f), xf), Vector3.Transform(new Vector3(s * 0.52f, 0.95f, -0.05f), xf) }, new[] { 0.018f, 0.01f }, 4, Shapes.Flat(C("#5A4030")));
                }
                Shapes.Lathe(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(0f, 0.84f, 0f) * xf, new[] { new Vector2(0.19f, 0f), new Vector2(0.22f, 0.045f), new Vector2(0.17f, 0.09f) }, 12, Shapes.Flat(C("#D8452F")), new Vector4(0.05f, 0f, 1f, 0f));   // khăn
                Take(p, 0.45f);
            }

            private void Peak(Vector3 p, float h, float r, Vector4 rock, Vector4 snow)
            {
                int id = _rng.Int(99);
                var off = new Vector3(id * 1.3f, 0f, id * 0.7f);
                MeshData m = _s.Far;
                var cone = new MeshData();
                Shapes.Ico(cone, SceneryMat.Solid, Matrix4x4.CreateTranslation(p.X, -1f, p.Z), new Vector3(r, h, r), 3,
                           d => { float up = Math.Max(0f, d.Y); return (1f - 0.42f * (float)Math.Sin(up * Pi)) * (0.8f + 0.42f * Noise3.Fbm(d * 2.2f + off, 3)); },
                           (q, n) => Pal.WithA(Pal.Lerp(rock, snow, Smooth(0.18f, 0.55f, n.Y * 0.7f + q.Y / h * 0.6f + 0.25f * (Noise3.Fbm(q * 0.3f + off, 2) - 0.5f))), 0f), smooth: false, flattenBottom: -0.02f, extra: new Vector4(0.1f, 0f, 0f, 0.4f));
                m.Append(cone);
            }

            // ------------------------------------------------------------------ 7. sa mạc

            private void Desert()
            {
                Vector4 stone = C("#D2A971"), sand = C("#EACB96"), gold = C("#FFD777"), clay = C("#B8643C"), teal = C("#3BB8A6"), red = C("#C23B2E");
                foreach (float s in new[] { -0.86f, 2.2f })   // ốc đảo nhỏ: nước ngọc, cọ mọc quanh
                {
                    Vector3 o = At(s, 8.9f);
                    _islets.Add(new Vector3(o.X, o.Z, 2.1f));
                    _taken.Add(new Vector3(o.X, o.Z, 1.7f));
                }
                _s.SurfaceY = -0.2f;
                foreach (Vector3 i in _islets) Oasis(i, stone, sand);
                foreach (float s in new[] { -0.52f, 0.52f, -1.12f, 1.12f, -1.95f, 1.95f, -2.75f, 2.75f })   // cờ vải đỏ / ngọc bay trong gió nóng
                {
                    Vector3 p = At(s, 6.6f);
                    Pennant(Sector(p), p, _rng.Range(2.2f, 2.7f), 1.35f, 50f + _rng.Range(-12f, 12f), C("#7A4E2C"), Math.Abs(s) < 1f || Math.Abs(s) > 2.5f ? red : teal, gold);
                    Take(p, 0.15f);
                }
                foreach (float s in new[] { -0.6f, 0.6f }) Waterfall(s, s < 0f ? 3.9f : 3.3f, 0.95f, C("#B98A56"), sand, 0.7f, 12.2f);   // vách sa thạch, cát chảy qua chỗ vỡ
                foreach (float s in new[] { -0.28f, 1.5f, -1.7f }) Shaft(At(s, 9f), 1.7f, 10f, C("#FFD08A"), 0.4f);
                int k = 0;
                foreach (Vector3 p in Slots(7, 7.5f, 9f, 0.3f, 2.9f))   // phế tích: cột nguyên / cột gãy xen kẽ
                {
                    bool broken = k++ % 3 != 0;
                    Column(Sector(p), p - new Vector3(0f, 0.1f, 0f), broken ? _rng.Range(0.9f, 2.2f) : 3f, 0.34f, _rng.Int(999), stone, sand, 0.7f, broken, _rng.Range(0f, 360f));
                    Take(p, 0.55f);
                    if (broken && Spot(7f, 9.4f, 0.8f, out Vector3 q)) FallenDrum(q, stone);
                }
                foreach (float s in new[] { -0.42f, 0.42f })
                {
                    Vector3 p = At(s, 8.6f);
                    Obelisk(Sector(p), p - new Vector3(0f, 0.1f, 0f), FaceIn(p), 3.4f, 0.5f, stone, gold, 1.1f);
                    Glow(p + new Vector3(0f, 3.1f, 0f), 2f, 0.7f, 0f);
                    Take(p, 0.6f);
                }
                foreach (Vector3 p in Slots(6, 9.4f, 11.5f, 0.4f, 4f, 0.2f)) { Palm(Sector(p), p, _rng.Range(3f, 4.6f), _rng.Int(999), C("#8E6A44"), C("#7C9A3C")); Take(p, 0.4f); }
                for (int i = 0; i < 9; i++)
                    if (Spot(6.4f, 7.7f, 0.32f, out Vector3 p)) Jar(p, _rng.Chance(0.35f) ? teal : clay, gold);
                foreach (float s in new[] { -0.33f, 0.33f, -1.3f, 1.3f, -2.4f, 2.4f })
                {
                    Vector3 p = At(s, 5.72f);
                    p.Y = CurbTop;
                    Vector3 f = Brazier(_s.Low, p, 0.62f, C("#8A5F34"), false, 1.7f);
                    Fire(f - new Vector3(0f, 0.04f, 0f), 0.78f, C("#FF9A3C"));
                    Glow(f + new Vector3(0f, 0.2f, 0f), 2.1f, 0.65f, 0f);
                }
                Rocks(9, 6.6f, 10f, 0.4f, 1f, stone, sand, 0.9f);
                foreach ((float a, float r, float h) in new[] { (0.24f, 40f, 17f), (-0.35f, 52f, 23f) })   // kim tự tháp xa
                {
                    Vector3 p = At(a, r);
                    p.Y = -1.5f;
                    PaintFn brick = (q, n) => Pal.WithA(Pal.Mul(stone, 0.8f + 0.18f * ((q.Y * 0.9f) % 1f)), 0f);
                    Prism(_s.Far, Shapes.Place(p, _rng.Range(0f, 90f)), 4, h * 0.95f, 0.01f, h, 0f, brick, brick, new Vector4(0.05f, 0f, 0f, 0.4f));
                }
            }

            private void FallenDrum(Vector3 p, Vector4 stone)
            {
                var one = new MeshData();
                int id = _rng.Int(99);
                PaintFn paint = (q, n) => Pal.WithA(Pal.Mul(stone, (0.7f + 0.5f * Noise3.Fbm(q * 1.5f + new Vector3(id), 2)) * (0.85f + 0.15f * (float)Math.Cos(Math.Atan2(q.Z, q.X) * 12.0))), 0f);
                Shapes.Lathe(one, SceneryMat.Solid, Matrix4x4.Identity, new[] { new Vector2(0.001f, 0f), new Vector2(0.31f, 0f), new Vector2(0.33f, 0.02f), new Vector2(0.33f, 0.78f), new Vector2(0.31f, 0.8f), new Vector2(0.001f, 0.8f) }, 14, paint, new Vector4(0.08f, 0f, 0f, 1f));
                _s.Low.Append(one, Matrix4x4.CreateRotationX(Pi * 0.5f + _rng.Range(-0.1f, 0.1f)) * Matrix4x4.CreateRotationY(_rng.Range(0f, 6f)) * Matrix4x4.CreateTranslation(p.X, p.Y + 0.24f, p.Z));
                Occlude(p, 0.6f);
            }

            private void Jar(Vector3 p, Vector4 clay, Vector4 band)
            {
                float s = _rng.Range(0.75f, 1.25f);
                Shapes.Lathe(_s.Low, SceneryMat.Solid, Shapes.Place(p - new Vector3(0f, 0.03f, 0f), 0f, s, _rng.Range(-6f, 6f), _rng.Range(-6f, 6f)),
                             new[] { new Vector2(0.11f, 0f), new Vector2(0.22f, 0.16f), new Vector2(0.23f, 0.3f), new Vector2(0.13f, 0.47f), new Vector2(0.1f, 0.53f), new Vector2(0.14f, 0.58f), new Vector2(0.09f, 0.57f), new Vector2(0.05f, 0.4f) }, 12,
                             (q, n) => Pal.WithA(q.Y > 0.27f && q.Y < 0.33f ? band : Pal.Mul(clay, 0.75f + 0.4f * Clamp01(q.Y * 2f)), 0f), new Vector4(0.25f, 0f, 0f, 0.6f));
                Occlude(p, 0.28f);
            }

            // ------------------------------------------------------------------ 8. thành cổ bóng tối

            private void DarkCourt()
            {
                Vector4 stone = C("#4F4A70"), dust = C("#6A6394"), iron = C("#2B2740"), lit = new Vector4(1f, 0.78f, 0.45f, 0f);
                var extra = new Vector4(0.4f, 0f, 0f, 0.9f);
                Paving(2, CurbOut + 0.04f, 7.9f, _st.Wall, extra);
                int k = 0;
                foreach (Vector3 p in Slots(7, 8.1f, 9f, 0.22f, 3.1f))
                {
                    MeshData m = Sector(p);
                    Vector3 at = new Vector3(p.X, -0.16f, p.Z);
                    switch (k++ % 3)
                    {
                        case 0: Arch(m, at, FaceIn(p) + _rng.Range(-10f, 10f), 2.1f, 3.9f, 0.42f, _rng.Chance(0.5f) ? 1f : 0.62f, _rng.Int(999), stone, dust, 0.5f, true); break;
                        case 1: Column(m, at, _rng.Range(1.4f, 2.4f), 0.33f, _rng.Int(999), stone, dust, 0.5f, true, _rng.Range(0f, 360f)); break;
                        default: Arch(m, at, FaceIn(p) + _rng.Range(-10f, 10f), 1.7f, 3.1f, 0.38f, 0.42f, _rng.Int(999), stone, dust, 0.5f, true); break;
                    }
                    Take(p, 0.8f);
                }
                foreach (float s in new[] { -0.4f, 0.4f, -1.2f, 1.2f, -2.05f, 2.05f, Pi })   // chậu lửa tím
                {
                    Vector3 p = At(s, 6.75f);
                    p.Y = -0.1f;
                    Vector3 f = Brazier(_s.Low, p, 1.05f, iron, false, 1.9f);
                    bool amber = Math.Abs(s) > 0.9f && Math.Abs(s) < 2f;   // xen kẽ lửa tím và lửa vàng
                    Fire(f - new Vector3(0f, 0.05f, 0f), 1.05f, amber ? C("#FF9A3C") : C("#A470FF"), 1.9f);
                    Glow(f + new Vector3(0f, 0.25f, 0f), 3.4f, amber ? 0f : 1.3f, amber ? 1.3f : 0f);
                    Take(p, 0.35f);
                }
                Rocks(8, 6.6f, 9f, 0.3f, 0.7f, stone, dust, 0.4f, 0.3f);
                int id = 0;
                Carpet(C("#8E1F34"), C("#D9A04A"));
                foreach (float s in new[] { -0.66f, 0.66f }) Banner(Sector(At(s, 7.5f)), At(s, 7.5f) + new Vector3(0f, 0.05f, 0f), 2.9f, FaceIn(At(s, 7.5f)), iron, C("#8E1F34"), C("#E0AC50"));
                foreach (Vector3 p in Slots(7, 19f, 32f, 0.4f, 0f))   // các tháp của toà thành quanh vực, cửa sổ sáng đèn
                {
                    float h = _rng.Range(13f, 24f), r = _rng.Range(1.6f, 3f);
                    Spired(new Vector3(p.X, -10f, p.Z), h, r, stone, C("#2A2350"), lit, id++);
                }
            }

            private void Paving(int rows, float r0, float r1, Vector4 stone, Vector4 extra)
            {
                float step = (r1 - r0) / rows;
                for (int j = 0; j < rows; j++)
                {
                    int count = 26 + j * 4;
                    for (int k = 0; k < count; k++)
                    {
                        float a0 = (k + j * 0.5f) / count * 2f * Pi, a1 = (k + 1 + j * 0.5f) / count * 2f * Pi, mid = (a0 + a1) * 0.5f;
                        if (Math.Abs(WrapAngle(mid - _spec.GateAngle)) * (r0 + step * (j + 0.5f)) < 1.2f && j > 0) continue;
                        var tilt = new Vector2(Rand(k, j + _seed, 671) - 0.5f, Rand(k, j + _seed, 672) - 0.5f) * 0.04f;
                        Slab(_s.Ground, r0 + step * j, r0 + step * (j + 1), a0, a1, 0.05f, -0.07f - 0.04f * Rand(k, j, 673), tilt, 0.03f, 0.1f, 3, 1, SlabPaint(stone, 300 + j * 60 + k, 0.7f), extra);
                    }
                }
            }

            /// <summary>Tháp xa: thân 10 cạnh, vành lỗ châu mai, mái nhọn, cửa sổ sáng.</summary>
            private void Spired(Vector3 at, float h, float r, Vector4 stone, Vector4 roof, Vector4 lit, int seed)
            {
                MeshData m = _s.Far;
                PaintFn wall = (q, n) => Pal.WithA(Pal.Mul(stone, 0.55f + 0.5f * Noise3.Fbm(q * 0.6f + at * 0.1f, 2)), 0f);
                Matrix4x4 xf = Shapes.Place(at, seed * 23f);
                Shapes.Lathe(m, SceneryMat.Solid, xf, new[] { new Vector2(r * 1.15f, 0f), new Vector2(r, h * 0.3f), new Vector2(r * 0.95f, h), new Vector2(r * 1.25f, h + r * 0.3f), new Vector2(r * 1.25f, h + r * 0.75f) }, 10, wall, new Vector4(0.1f, 0f, 0f, 0.8f));
                Shapes.Lathe(m, SceneryMat.Solid, xf, new[] { new Vector2(r * 1.4f, h + r * 0.7f), new Vector2(r * 0.7f, h + r * 2.1f), new Vector2(0.02f, h + r * 4.2f) }, 10, Shapes.Flat(roof), new Vector4(0.2f, 0f, 0f, 0.3f));
                int from = m.VertexCount;
                for (int k = 0; k < 7; k++)
                {
                    float a = Rand(seed, k, 675) * 2f * Pi, y = h * (0.5f + 0.45f * Rand(seed, k, 676));
                    var o = new Vector3((float)Math.Cos(a), 0f, (float)Math.Sin(a));
                    Shapes.RoundedBox(m, SceneryMat.Solid, Shapes.Place(o * r * 0.97f + new Vector3(0f, y, 0f), YawOut(a)) * xf, new Vector3(r * 0.17f, r * 0.36f, 0.16f), Shapes.Flat(lit), 0f, new Vector4(0f, 1.5f, 0f, 0f));
                }
                SetOwn(m, from, 0f, 0f);
            }

            // ------------------------------------------------------------------ 9. đỉnh tháp sấm

            private void StormTop()
            {
                Vector4 stone = C("#6A7CA3"), hi = C("#8FA3C8"), metal = C("#C9D8EC"), copper = C("#5FA79C");
                var extra = new Vector4(0.45f, 0f, 0f, 0.95f);
                // lối đi quanh sân + tường lỗ châu mai của đỉnh tháp
                for (int j = 0; j < 1; j++)
                    for (int k = 0; k < 28; k++)
                    {
                        float a0 = k / 28f * 2f * Pi, a1 = (k + 1) / 28f * 2f * Pi;
                        Slab(_s.Ground, CurbIn, 6.62f, a0, a1, 0.04f, -0.02f - 0.012f * Rand(k, _seed, 681), new Vector2(Rand(k, 1, 682) - 0.5f, Rand(k, 2, 682) - 0.5f) * 0.012f, 0.025f, 0.1f, 3, 2, SlabPaint(_st.Curb, 240 + k, 0.6f), extra);
                    }
                const int merlons = 26;
                for (int k = 0; k < merlons; k++)
                {
                    float a0 = k / (float)merlons * 2f * Pi, a1 = (k + 1) / (float)merlons * 2f * Pi, mid = (a0 + a1) * 0.5f;
                    if (Math.Abs(WrapAngle(mid - _spec.GateAngle)) * 7f < 1.95f) continue;
                    Slab(_s.Low, 6.64f, 7.5f, a0, a1, 0.02f, 0.38f, default, 0.03f, 0.75f, 3, 1, SlabPaint(stone, 400 + k, 0.5f), extra);
                    if (k % 2 == 0) Slab(_s.Low, 6.7f, 7.44f, a0 + 0.012f, a1 - 0.012f, 0.05f, 0.92f + 0.05f * Rand(k, _seed, 683), default, 0.045f, 0.6f, 3, 1, SlabPaint(hi, 440 + k, 0.5f), extra);
                }
                foreach (float s in new[] { -0.52f, 0.52f, -1.3f, 1.3f, -2.1f, 2.1f, Pi })   // cột thu lôi: tia điện nhảy trên đầu cột
                {
                    Vector3 p = At(s, 7.1f);
                    p.Y = 0.36f;
                    MeshData m = Sector(p);
                    PaintFn body = (q, n) => Pal.WithA(Pal.Mul(stone, 0.75f + 0.4f * Noise3.Fbm(q * 2f, 2)), 0f);
                    Prism(m, Shapes.Place(p), 8, 0.34f, 0.26f, 0.7f, 0f, body, body, extra);
                    Shapes.Tube(m, SceneryMat.Solid, new[] { p + new Vector3(0f, 0.6f, 0f), p + new Vector3(0f, 2.7f, 0f) }, new[] { 0.055f, 0.035f }, 7, Shapes.Flat(metal), extra: new Vector4(0.8f, 0f, 0.4f, 0f));
                    for (int k = 0; k < 4; k++)
                        Shapes.Lathe(m, SceneryMat.Solid, Shapes.Place(p + new Vector3(0f, 1.1f + k * 0.4f, 0f)), new[] { new Vector2(0.05f, 0f), new Vector2(0.17f - k * 0.02f, 0.05f), new Vector2(0.17f - k * 0.02f, 0.09f), new Vector2(0.05f, 0.14f) }, 10, Shapes.Flat(copper), new Vector4(0.6f, 0f, 0f, 0f));
                    int from = m.VertexCount;
                    Vector3 tip = p + new Vector3(0f, 2.82f, 0f);
                    Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(tip), new Vector3(0.15f), 1, null, Shapes.Flat(new Vector4(0.9f, 0.96f, 1f, 0f)));
                    SetOwn(m, from, 1.6f, 0.8f);
                    _s.Sparks.Add(tip);
                    Glow(tip, 2.4f, 0.6f, 0.3f);
                    Lamp(tip, 0.95f, C("#9AD4FF"), 0.9f);
                    Shine(tip + new Vector3(0f, 1.5f, 0f), 0.75f, 1.6f, 5, C("#CFE6FF"), 3.2f);
                    _taken.Add(new Vector3(p.X, p.Z, 0.5f));
                }
                Glow(new Vector3(0f, 6f, 0f), 13f, 0f, 0.55f);   // chớp: cả sân loé theo nguồn B
                foreach (float s in new[] { -0.34f, 0.34f, -0.92f, 0.92f, -1.7f, 1.7f, -2.6f, 2.6f })   // cờ đỏ vàng + lồng đèn ấm trên tường thành
                {
                    Vector3 p = At(s, 7.05f);
                    p.Y = 0.5f;
                    if (Math.Abs(s) < 0.5f || Math.Abs(s) > 1.5f) Pennant(Sector(p), p, 2.5f, 1.4f, 55f + _rng.Range(-10f, 10f), C("#5A4A3C"), C("#C2402F"), C("#F0B848"));
                    int lamp = _s.Low.VertexCount;
                    Vector3 l = p + new Vector3(0f, 0.62f, 0f);
                    Shapes.RoundedBox(_s.Low, SceneryMat.Solid, Matrix4x4.CreateTranslation(l), new Vector3(0.2f, 0.28f, 0.2f), Shapes.Flat(C("#FFC46A")), 0.03f, new Vector4(0f, 2.1f, 0f, 0f));
                    SetOwn(_s.Low, lamp, 0f, 0f);
                    Prism(_s.Low, Shapes.Place(l + new Vector3(0f, 0.13f, 0f)), 6, 0.2f, 0.03f, 0.13f, 0f, Shapes.Flat(C("#5A4030")), Shapes.Flat(C("#5A4030")), new Vector4(0.2f, 0f, 0f, 0f));
                    Lamp(l, 1.15f, C("#FFB45C"), 0.95f);
                }
                foreach (Vector3 p in Slots(9, 10.5f, 16f, 0.4f, 3.2f)) FloatingRock(new Vector3(p.X, _rng.Range(-1.8f, 1.6f), p.Z), _rng.Range(0.8f, 1.7f), stone, Sector(p));
                _s.SurfaceY = -4.2f;
                _s.FlowKind = TowerFlowKind.Clouds;
                Sheet(_s.Flow, SceneryMat.Glow, 7f, 90f, 56, (x, z, r) => _s.SurfaceY - 1.4f + 3.2f * Fbm(x * 0.13f + 3f, z * 0.13f, 3, 696) * Smooth(7f, 11f, r) + Smooth(30f, 90f, r) * 4f, (x, z, r) => new Vector4(0f, 0f, 0f, 1f));
                int id = 40;
                foreach (Vector3 p in Slots(4, 22f, 36f, 0.4f, 0f)) Spired(new Vector3(p.X, -14f, p.Z), _rng.Range(14f, 21f), _rng.Range(1.6f, 2.8f), stone, C("#3A5A94"), new Vector4(1f, 0.85f, 0.55f, 0f), id++);
            }

            /// <summary>Đảo đá bay: mặt trên bằng phủ cỏ / tuyết, đáy vót nhọn, vài tinh thể sấm.</summary>
            private void FloatingRock(Vector3 at, float r, Vector4 stone, MeshData m)
            {
                int id = _rng.Int(999);
                var off = new Vector3(id * 0.31f, id * 0.17f, 0f);
                Shapes.Ico(m, SceneryMat.Solid, Shapes.Place(at, _rng.Range(0f, 360f)), new Vector3(r, r * 1.25f, r), 2,
                           d => (d.Y > 0f ? 1f - 0.72f * d.Y : 1f - 0.18f * (1f - Math.Abs(d.Y))) * (0.8f + 0.4f * Noise3.Fbm(d * 2f + off, 3)),
                           (q, n) => Pal.WithA(Pal.Lerp(Pal.Mul(stone, 0.55f + 0.5f * Noise3.Fbm(q * 1.4f + off, 2)), C("#8FA3C8"), Smooth(0.5f, 0.85f, n.Y) * 0.8f), 0f), smooth: false, extra: new Vector4(0.15f, 0f, 0f, 1f));
                CrystalCluster(m, at + new Vector3(0f, r * 0.24f, 0f), r * 0.9f, r * 0.12f, 4, id, C("#2C5EA8"), C("#BFE9FF"), 1.1f, 0.6f);
                Glow(at + new Vector3(0f, r * 0.5f, 0f), r * 2f, 0.9f, 0f);
            }

            // ------------------------------------------------------------------ tầng trùm

            /// <summary>Tầng trùm: cờ đại 2 bên cổng + quanh sân, 2 đuốc lớn cạnh cổng.</summary>
            private void BossDressing()
            {
                Vector4 metal = C("#3A2F3C"), red = C("#A8213A"), gold = C("#FFCB5E");
                foreach (float s in new[] { -0.31f, 0.31f, -0.78f, 0.78f, -1.62f, 1.62f, -2.62f, 2.62f })
                {
                    float r = Math.Abs(s) < 0.4f ? 7.35f : 6.75f;
                    Vector3 p = At(s, r);
                    if (Theme == 1 || Theme == 4) p.Y = -0.4f;
                    Banner(Sector(p), p, 3.1f, FaceIn(p), metal, red, gold);
                }
                foreach (float s in new[] { -0.24f, 0.24f })
                {
                    Vector3 p = At(s, 6.35f);
                    p.Y = Math.Max(-0.05f, Math.Min(p.Y, 0.1f));
                    Vector3 f = Brazier(_s.Low, p, 0.95f, metal, false, 2.1f);
                    Fire(f - new Vector3(0f, 0.05f, 0f), 1.25f, Theme == 8 ? C("#A470FF") : C("#FF8A34"), 2f);
                    Glow(f + new Vector3(0f, 0.3f, 0f), 2.8f, 1f, 0f);
                }
            }

            private static void Banner(MeshData m, Vector3 at, float h, float yaw, Vector4 metal, Vector4 cloth, Vector4 trim)
            {
                Matrix4x4 xf = Shapes.Place(at, yaw);
                Vector3 W(float x, float y, float z) => Vector3.Transform(new Vector3(x, y, z), xf);
                var ex = new Vector4(0.5f, 0f, 0f, 0.3f);
                Shapes.Tube(m, SceneryMat.Solid, new[] { W(0f, -0.4f, 0f), W(0f, h, 0f) }, new[] { 0.06f, 0.045f }, 6, Shapes.Flat(metal), extra: ex);
                Shapes.Tube(m, SceneryMat.Solid, new[] { W(-0.46f, h - 0.16f, -0.05f), W(0.46f, h - 0.16f, -0.05f) }, new[] { 0.03f, 0.03f }, 5, Shapes.Flat(metal), capStart: true, extra: ex);
                Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(0f, h + 0.08f, 0f) * xf, new Vector3(0.09f, 0.14f, 0.09f), 0, null, Shapes.Flat(trim), smooth: false, extra: new Vector4(0.7f, 0.35f, 0f, 0f));
                int start = m.VertexCount;
                const int rows = 6;
                float top = h - 0.18f, len = 1.55f;
                Vector3 nrm = Vector3.Normalize(Vector3.TransformNormal(new Vector3(0f, 0.55f, -1f), xf));
                for (int j = 0; j <= rows; j++)
                {
                    float t = j / (float)rows, y = top - len * t;
                    for (int i = 0; i <= 4; i++)
                    {
                        float u = i / 2f - 1f, x = u * 0.4f, tail = j == rows ? 0.26f * (1f - Math.Abs(u)) : 0f;   // đuôi cờ nhọn 2 bên
                        bool edge = i == 0 || i == 4;
                        Vector4 c = edge ? trim : Pal.Mul(cloth, 1.05f - 0.35f * t);
                        m.AddVertex(W(x, y + tail, -0.06f - 0.05f * (float)Math.Sin(t * 5f + u)), nrm, Pal.WithA(c, t * 0.45f), default, new Vector4(0.1f, edge ? 0.25f : 0.05f, 0f, 0f));
                    }
                }
                for (int j = 0; j < rows; j++)
                for (int i = 0; i < 4; i++)
                {
                    int q = start + j * 5 + i;
                    m.AddQuad(SceneryMat.Grass, q, q + 1, q + 6, q + 5);
                }
                // dấu ấn vàng giữa cờ
                int s0 = m.VertexCount;
                foreach ((float x, float y) in new[] { (0f, 0.17f), (0.13f, 0f), (0f, -0.2f), (-0.13f, 0f) })
                    m.AddVertex(W(x, top - 0.55f + y, -0.125f), nrm, Pal.WithA(trim, 0.1f), default, new Vector4(0.3f, 0.5f, 0f, 0f));
                m.AddQuad(SceneryMat.Grass, s0, s0 + 1, s0 + 2, s0 + 3);
            }
        }
    }
}
