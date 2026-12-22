using System;
using System.Collections.Generic;
using System.Numerics;
using Noise3 = PawAI.Pet.Noise;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    /// <summary>
    /// Khối dựng sân đấu Leo tháp (22/12, C# thuần): phiến đá vát cạnh, dải ấn phát sáng, nấm khổng lồ, pha lê, cột đá, cây khô, thông tuyết,
    /// cọ, cờ, đèn... Màu nhận mã sRGB rồi đổi sang tuyến tính (<see cref="C"/>) nên ra đúng màu đã chọn trong game.
    /// UV0 của đỉnh = độ hắt sáng 2 nguồn (shader PawAI/Arena): để trống thì <see cref="TowerArenaScenery"/> tự nướng theo các chỗ sáng,
    /// tự đặt bằng <see cref="Own"/> (dải ấn, lõi đèn).
    /// </summary>
    internal static class ArenaKit
    {
        /// <summary>Mã màu sRGB → tuyến tính (màu đỉnh không được Unity tự đổi).</summary>
        public static Vector4 C(string hex)
        {
            Vector4 c = Pal.Hex(hex);
            return new Vector4(Lin(c.X), Lin(c.Y), Lin(c.Z), 0f);
        }

        public static float Lin(float c) => c <= 0.04045f ? c / 12.92f : (float)Math.Pow((c + 0.055) / 1.055, 2.4);

        /// <summary>UV0 "tự đặt" độ hắt sáng (a = nguồn A, b = nguồn B); số âm để bước nướng nhận ra và giữ nguyên.</summary>
        public static Vector2 Own(float a, float b) => new Vector2(-1f - a, -1f - b);

        public static void SetOwn(MeshData m, int from, float a, float b)
        {
            Vector2 uv = Own(a, b);
            for (int i = from; i < m.VertexCount; i++) m.Uv[i] = uv;
        }

        public static Vector2 Polar(float r, float a) => new Vector2((float)Math.Cos(a) * r, (float)Math.Sin(a) * r);

        /// <summary>Góc xoay (độ) để trục +Z của khối chỉ ra ngoài theo góc `a` (rad) quanh sân.</summary>
        public static float YawOut(float a) => 90f - a * 180f / Pi;

        private static readonly Vector4 StoneExtra = new Vector4(0.08f, 0f, 0f, 1f);

        // ------------------------------------------------------------------ mặt sân

        private static void UpTri(MeshData m, SceneryMat mat, int a, int b, int c)
        {
            Vector3 pa = m.Pos[a], pb = m.Pos[b], pc = m.Pos[c];
            float up = (pb.Z - pa.Z) * (pc.X - pa.X) - (pb.X - pa.X) * (pc.Z - pa.Z);
            if (up >= 0f) m.AddTri(mat, a, b, c);
            else m.AddTri(mat, a, c, b);
        }

        private static void UpQuad(MeshData m, SceneryMat mat, int a, int b, int c, int d)
        {
            UpTri(m, mat, a, b, c);
            UpTri(m, mat, a, c, d);
        }

        /// <summary>
        /// Phiến đá hình quạt (góc a0..a1, bán kính r0..r1): mặt trên ở `y` nghiêng nhẹ, cạnh vát `bevel`, sâu `depth`; khe giữa 2 phiến rộng `gap`.
        /// `paint(vị trí, pháp tuyến)` tô màu; mép vát sáng hơn (mòn), chân phiến tối dần xuống khe.
        /// </summary>
        public static void Slab(MeshData m, float r0, float r1, float a0, float a1, float gap, float y, Vector2 tilt, float bevel, float depth,
                                int na, int nr, PaintFn paint, Vector4 extra)
        {
            float mid = (r0 + r1) * 0.5f;
            float ga = gap * 0.5f / mid, ba = bevel / mid;
            float A0 = a0 + ga, A1 = a1 - ga, R0 = r0 + gap * 0.5f, R1 = r1 - gap * 0.5f;
            Vector2 c = Polar(mid, (a0 + a1) * 0.5f);
            float Y(Vector2 p) => y + (p.X - c.X) * tilt.X + (p.Y - c.Y) * tilt.Y;
            int start = m.VertexCount;
            for (int j = 0; j <= nr; j++)
            for (int i = 0; i <= na; i++)
            {
                float r = Lerp(R0 + bevel, R1 - bevel, j / (float)nr), a = Lerp(A0 + ba, A1 - ba, i / (float)na);
                Vector2 q = Polar(r, a);
                var p = new Vector3(q.X, Y(q), q.Y);
                m.AddVertex(p, Vector3.UnitY, paint(p, Vector3.UnitY), default, extra);
            }
            for (int j = 0; j < nr; j++)
            for (int i = 0; i < na; i++)
            {
                int k = start + j * (na + 1) + i;
                UpQuad(m, SceneryMat.Solid, k, k + 1, k + na + 2, k + na + 1);
            }
            // vòng mép: trong → phải → ngoài → trái
            var loop = new List<int>();
            for (int i = 0; i <= na; i++) loop.Add(i);
            for (int j = 1; j <= nr; j++) loop.Add(j * (na + 1) + na);
            for (int i = na - 1; i >= 0; i--) loop.Add(nr * (na + 1) + i);
            for (int j = nr - 1; j >= 1; j--) loop.Add(j * (na + 1));
            int n = loop.Count, b0 = m.VertexCount;
            for (int s = 0; s < n; s++)
            {
                int k = loop[s], i = k % (na + 1), j = k / (na + 1);
                float r = Lerp(R0 + bevel, R1 - bevel, j / (float)nr) + (j == 0 ? -bevel : j == nr ? bevel : 0f);
                float a = Lerp(A0 + ba, A1 - ba, i / (float)na) + (i == 0 ? -ba : i == na ? ba : 0f);
                Vector2 q = Polar(r, a), top = new Vector2(m.Pos[start + k].X, m.Pos[start + k].Z);
                Vector2 o = q - top;
                Vector3 side = o.LengthSquared() > 1e-10f ? Vector3.Normalize(new Vector3(o.X, 0f, o.Y)) : Vector3.UnitY;
                float yb = Y(q) - bevel * 0.8f;
                Vector4 col = m.Col[start + k];
                m.AddVertex(new Vector3(q.X, yb, q.Y), Vector3.Normalize(side + new Vector3(0f, 0.8f, 0f)), Pal.Mul(col, 1.16f), default, extra);
                m.AddVertex(new Vector3(q.X, yb - depth, q.Y), side, Pal.Mul(col, 0.3f), default, extra);
            }
            for (int s = 0; s < n; s++)
            {
                int t = (s + 1) % n;
                int ta = start + loop[s], tb = start + loop[t], ba0 = b0 + s * 2, bb0 = b0 + t * 2;
                OutQuad(m, ta, tb, bb0, ba0, c);
                OutQuad(m, ba0, bb0, bb0 + 1, ba0 + 1, c);
            }
        }

        /// <summary>Tứ giác mặt bên quay ra xa tâm `c` (tự chọn chiều tam giác).</summary>
        private static void OutQuad(MeshData m, int a, int b, int d, int e, Vector2 c)
        {
            Vector3 pa = m.Pos[a], pb = m.Pos[b], pd = m.Pos[d];
            Vector3 n = Vector3.Cross(pb - pa, pd - pa);
            Vector3 mid = (pa + pd) * 0.5f;
            var o = new Vector3(mid.X - c.X, 0.3f, mid.Z - c.Y);
            if (Vector3.Dot(n, o) >= 0f) m.AddQuad(SceneryMat.Solid, a, b, d, e);
            else m.AddQuad(SceneryMat.Solid, a, e, d, b);
        }

        /// <summary>Dải phẳng nằm trên mặt sân theo đường gấp khúc (x, z), nối góc liền: nét ấn, vòng sáng.</summary>
        public static void Strip(MeshData m, IReadOnlyList<Vector2> pts, float width, float y, bool closed, Vector4 col, float glowA, float glowB)
        {
            int n = pts.Count;
            if (n < 2) return;
            int start = m.VertexCount;
            Vector2 uv = Own(glowA, glowB);
            for (int i = 0; i < n; i++)
            {
                Vector2 prev = i > 0 ? pts[i - 1] : closed ? pts[n - 1] : pts[i] * 2f - pts[i + 1];
                Vector2 next = i < n - 1 ? pts[i + 1] : closed ? pts[0] : pts[i] * 2f - pts[i - 1];
                Vector2 d0 = Norm(pts[i] - prev), d1 = Norm(next - pts[i]);
                Vector2 t = Norm(d0 + d1);
                if (t.LengthSquared() < 1e-6f) t = d1;
                var side = new Vector2(-t.Y, t.X);
                float cos = Math.Max(0.45f, Vector2.Dot(side, new Vector2(-d1.Y, d1.X)));
                side *= width * 0.5f / cos;
                m.AddVertex(new Vector3(pts[i].X + side.X, y, pts[i].Y + side.Y), Vector3.UnitY, col, uv);
                m.AddVertex(new Vector3(pts[i].X - side.X, y, pts[i].Y - side.Y), Vector3.UnitY, col, uv);
            }
            int segs = closed ? n : n - 1;
            for (int i = 0; i < segs; i++)
            {
                int a = start + i * 2, b = start + (i + 1) % n * 2;
                UpQuad(m, SceneryMat.Solid, a, b, b + 1, a + 1);
            }
        }

        /// <summary>Dải sáng của ấn (ArenaFlow kiểu 4): UV0 = (mét dọc nét, ngang -1..1), rộng gấp `Halo` lần nét để chứa quầng; `run` = tốc độ mạch sáng chạy.</summary>
        public static void LightStrip(MeshData m, IReadOnlyList<Vector2> pts, float width, float y, bool closed, float a, float b, float run, float phase = 0f)
        {
            const float Halo = 2.7f;
            int n = pts.Count;
            if (n < 2) return;
            int count = closed ? n + 1 : n, start = m.VertexCount;
            var col = new Vector4(a, b, run, 1f);
            float len = phase;
            for (int i = 0; i < count; i++)
            {
                int k = i % n;
                Vector2 at = pts[k];
                Vector2 prev = k > 0 ? pts[k - 1] : closed ? pts[n - 1] : at * 2f - pts[k + 1];
                Vector2 next = k < n - 1 ? pts[k + 1] : closed ? pts[0] : at * 2f - pts[k - 1];
                Vector2 d0 = Norm(at - prev), d1 = Norm(next - at), t = Norm(d0 + d1);
                if (t.LengthSquared() < 1e-6f) t = d1;
                var side = new Vector2(-t.Y, t.X);
                side *= width * 0.5f * Halo / Math.Max(0.5f, Vector2.Dot(side, new Vector2(-d1.Y, d1.X)));
                if (i > 0) len += (at - pts[(k - 1 + n) % n]).Length();
                m.AddVertex(new Vector3(at.X + side.X, y, at.Y + side.Y), Vector3.UnitY, col, new Vector2(len, 1f));
                m.AddVertex(new Vector3(at.X - side.X, y, at.Y - side.Y), Vector3.UnitY, col, new Vector2(len, -1f));
            }
            for (int i = 0; i < count - 1; i++)
            {
                int q = start + i * 2;
                UpQuad(m, SceneryMat.Glow, q, q + 2, q + 3, q + 1);
            }
        }

        public static void LightRing(MeshData m, float r, float width, float y, int sides, float a, float b, float run, float a0 = 0f, float a1 = 2f * Pi)
        {
            bool full = a1 - a0 > 2f * Pi - 1e-3f;
            var pts = new List<Vector2>();
            int n = full ? sides : sides + 1;
            for (int i = 0; i < n; i++) pts.Add(Polar(r, a0 + (a1 - a0) * i / sides));
            LightStrip(m, pts, width, y, full, a, b, run, a0 * r);
        }

        private static Vector2 Norm(Vector2 v)
        {
            float l = v.Length();
            return l > 1e-6f ? v / l : Vector2.Zero;
        }

        public static void Ring(MeshData m, float r, float width, float y, int sides, Vector4 col, float glowA, float glowB, float a0 = 0f, float a1 = 2f * Pi)
        {
            bool full = a1 - a0 > 2f * Pi - 1e-3f;
            var pts = new List<Vector2>();
            int n = full ? sides : sides + 1;
            for (int i = 0; i < n; i++) pts.Add(Polar(r, a0 + (a1 - a0) * i / sides));
            Strip(m, pts, width, y, full, col, glowA, glowB);
        }

        /// <summary>1 chữ ấn cổ: vài nét trên lưới 3×4 ngẫu nhiên theo `seed`, đứng ở bán kính `r`, góc `a`.</summary>
        public static void Rune(MeshData m, float r, float a, float size, float width, float y, int seed, Vector4 col, float glowA, float glowB)
        {
            foreach (Vector2[] line in RuneLines(r, a, size, seed)) Strip(m, line, width, y, false, col, glowA, glowB);
        }

        /// <summary>Chữ ấn cổ vẽ bằng dải sáng (mạch sáng chạy qua từng chữ).</summary>
        public static void LightRune(MeshData m, float r, float a, float size, float width, float y, int seed, float glowA, float glowB)
        {
            foreach (Vector2[] line in RuneLines(r, a, size, seed)) LightStrip(m, line, width, y, false, glowA, glowB, 0.6f, a * 3f);
        }

        private static List<Vector2[]> RuneLines(float r, float a, float size, int seed)
        {
            var rnd = new SceneryRng(seed);
            var o = new List<Vector2[]>();
            Vector2 c = Polar(r, a), radial = Polar(1f, a), tang = new Vector2(-radial.Y, radial.X);
            Vector2 At(float u, float v) => c + tang * (u * size * 0.62f) + radial * (v * size);
            // nét đứng chính + 2..3 nét phụ: trông như chữ, không rối
            float x0 = rnd.Range(-0.5f, 0.5f) > 0f ? -0.5f : 0f;
            o.Add(new[] { At(x0, -0.5f), At(x0, 0.5f) });
            int extra = 2 + rnd.Int(2);
            for (int i = 0; i < extra; i++)
            {
                float v0 = -0.5f + rnd.Int(4) / 3f, v1 = Clamp(v0 + (rnd.Int(3) - 1) / 3f, -0.5f, 0.5f), u1 = x0 < 0f ? 0.5f : (rnd.Chance(0.5f) ? 0.5f : -0.5f);
                o.Add(rnd.Chance(0.3f) ? new[] { At(x0, v0), At((x0 + u1) * 0.5f, v1), At(u1, v0) } : new[] { At(x0, v0), At(u1, v1) });
            }
            return o;
        }

        // ------------------------------------------------------------------ đá

        /// <summary>Tảng đá góc cạnh màu tuỳ chọn, mặt trên phủ `cover` (rêu, tuyết, cát) theo `amount`. Gốc ở tâm đáy.</summary>
        public static void Boulder(MeshData m, Vector3 at, Vector3 size, int seed, Vector4 stone, Vector4 cover, float amount, float yaw = 0f, int subdiv = 1, float gloss = 0.08f)
        {
            var off = new Vector3(seed * 1.37f + 3.1f, seed * 0.91f - 7.7f, seed * 2.13f + 1.9f);
            Func<Vector3, float> disp = d => 0.78f + 0.42f * Noise3.Fbm(d * 1.5f + off, 3);
            PaintFn paint = (p, n) =>
            {
                float k = Noise3.Fbm(p * (1.6f / Math.Max(0.2f, size.X)) + off, 2);
                Vector4 c = Pal.Mul(stone, 0.72f + 0.55f * k);
                float low = Smooth(0.1f, -0.42f, p.Y / Math.Max(0.05f, size.Y));
                c = Pal.Mul(c, 1f - 0.45f * low);
                return Pal.WithA(Pal.Lerp(c, Pal.Mul(cover, 0.9f + 0.25f * k), amount * Smooth(0.35f, 0.8f, n.Y)), 0f);
            };
            Shapes.Ico(m, SceneryMat.Solid, Shapes.Place(at + new Vector3(0f, size.Y * 0.34f, 0f), yaw), size * 0.5f, subdiv, disp, paint, smooth: false, flattenBottom: -0.6f,
                       extra: new Vector4(gloss, 0f, 0f, 1f));
        }

        /// <summary>Lăng trụ nhiều cạnh mặt phẳng (cột đá núi lửa, bệ, tháp nhọn): bán kính đáy r0, đỉnh r1, mặt trên nghiêng `slant`.</summary>
        public static void Prism(MeshData m, Matrix4x4 xf, int sides, float r0, float r1, float h, float slant, PaintFn side, PaintFn top, Vector4 extra, float depth = 0f)
        {
            Matrix4x4 nm = MeshData.NormalMatrix(xf);
            Vector3 W(Vector3 p) => Vector3.Transform(p, xf);
            Vector3 Nn(Vector3 n) => Vector3.Normalize(Vector3.TransformNormal(n, nm));
            var lo = new Vector3[sides];
            var hi = new Vector3[sides];
            for (int k = 0; k < sides; k++)
            {
                float a = (k + 0.5f) / sides * 2f * Pi, ca = (float)Math.Cos(a), sa = (float)Math.Sin(a);
                lo[k] = new Vector3(ca * r0, -depth, sa * r0);
                hi[k] = new Vector3(ca * r1, h + ca * r1 * slant, sa * r1);
            }
            for (int k = 0; k < sides; k++)
            {
                int k1 = (k + 1) % sides;
                Vector3 n = Vector3.Normalize(Vector3.Cross(hi[k] - lo[k], lo[k1] - lo[k]));
                if (n.X * lo[k].X + n.Z * lo[k].Z < 0f) n = -n;
                Vector3 wn = Nn(n);
                int i0 = m.AddVertex(W(lo[k]), wn, side(lo[k], n), default, extra), i1 = m.AddVertex(W(hi[k]), wn, side(hi[k], n), default, extra);
                int i2 = m.AddVertex(W(hi[k1]), wn, side(hi[k1], n), default, extra), i3 = m.AddVertex(W(lo[k1]), wn, side(lo[k1], n), default, extra);
                m.AddQuad(SceneryMat.Solid, i0, i1, i2, i3);
            }
            if (r1 < 0.02f) return;
            Vector3 up = Nn(Vector3.Normalize(new Vector3(-slant, 1f, 0f)));
            var center = new Vector3(0f, h, 0f);
            int c = m.AddVertex(W(center), up, top(center, Vector3.UnitY), default, extra), first = m.VertexCount;
            for (int k = 0; k < sides; k++) m.AddVertex(W(hi[k]), up, top(hi[k], Vector3.UnitY), default, extra);
            for (int k = 0; k < sides; k++) m.AddTri(SceneryMat.Solid, c, first + (k + 1) % sides, first + k);
        }

        /// <summary>Cột đá tròn có rãnh dọc, mòn dần; `broken` = gãy ngang (đầu lởm chởm), không thì có đầu cột vuông. Chân cột có đế.</summary>
        public static void Column(MeshData m, Vector3 at, float h, float r, int seed, Vector4 stone, Vector4 cover, float amount, bool broken, float yaw = 0f)
        {
            var off = new Vector3(seed * 3.1f, seed * 1.7f, 0.4f);
            PaintFn paint = (p, n) =>
            {
                float k = Noise3.Fbm(p * 1.3f + off, 2);
                float flute = 0.82f + 0.18f * (float)Math.Cos(Math.Atan2(p.Z, p.X) * 12.0);
                Vector4 c = Pal.Mul(stone, (0.75f + 0.5f * k) * (Math.Abs(n.Y) < 0.5f ? flute : 1f));
                c = Pal.Mul(c, 0.62f + 0.38f * Smooth(0f, 0.7f, p.Y));
                return Pal.WithA(Pal.Lerp(c, cover, amount * Smooth(0.4f, 0.8f, n.Y)), 0f);
            };
            Matrix4x4 xf = Shapes.Place(at, yaw);
            Shapes.RoundedBox(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(0f, 0.09f, 0f) * xf, new Vector3(r * 2.9f, 0.18f, r * 2.9f), paint, 0.025f, StoneExtra);
            var prof = new List<Vector2> { new Vector2(r * 1.22f, 0.18f), new Vector2(r * 1.18f, 0.28f), new Vector2(r, 0.34f), new Vector2(r * 0.94f, h * 0.55f), new Vector2(r * 0.88f, h) };
            Shapes.Lathe(m, SceneryMat.Solid, xf, prof, 14, paint, StoneExtra);
            if (!broken)
            {
                Shapes.Lathe(m, SceneryMat.Solid, xf, new[] { new Vector2(r * 0.88f, h), new Vector2(r * 1.2f, h + 0.12f), new Vector2(r * 1.24f, h + 0.18f) }, 14, paint, StoneExtra);
                Shapes.RoundedBox(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(0f, h + 0.27f, 0f) * xf, new Vector3(r * 2.8f, 0.18f, r * 2.8f), paint, 0.025f, StoneExtra);
                return;
            }
            // mặt gãy: nắp lởm chởm
            int c0 = m.VertexCount;
            m.AddVertex(Vector3.Transform(new Vector3(0f, h + 0.05f, 0f), xf), Vector3.UnitY, paint(new Vector3(0f, h, 0f), Vector3.UnitY), default, StoneExtra);
            for (int k = 0; k <= 14; k++)
            {
                float a = k / 14f * 2f * Pi, jag = (Rand(seed, k % 14, 501) - 0.3f) * r * 0.9f;
                var p = new Vector3((float)Math.Cos(a) * r * 0.88f, h + Math.Max(-0.02f, jag), (float)Math.Sin(a) * r * 0.88f);
                Vector3 w = Vector3.Transform(p, xf);
                m.AddVertex(w, Vector3.Normalize(new Vector3(-p.X * 0.5f, 1f, -p.Z * 0.5f)), Pal.Mul(paint(p, Vector3.UnitY), 1.12f), default, StoneExtra);
                m.AddVertex(Vector3.Transform(new Vector3(p.X, h - 0.01f, p.Z), xf), Vector3.Normalize(new Vector3(p.X, 0f, p.Z)), paint(p, Vector3.UnitX), default, StoneExtra);
            }
            for (int k = 0; k < 14; k++)
            {
                int a = c0 + 1 + k * 2, b = a + 2;
                m.AddTri(SceneryMat.Solid, c0, b, a);
                m.AddQuad(SceneryMat.Solid, a, b, b + 1, a + 1);
            }
        }

        /// <summary>Vòm đá đổ nát: 2 trụ + các viên đá vòm tới `reach` (1 = đủ vòm, 0,55 = gãy giữa chừng). Rộng `w`, cao `h`; mặt vòm vuông góc trục Z.</summary>
        public static void Arch(MeshData m, Vector3 at, float yaw, float w, float h, float thick, float reach, int seed, Vector4 stone, Vector4 cover, float amount, bool pointed)
        {
            Matrix4x4 xf = Shapes.Place(at, yaw);
            var off = new Vector3(seed * 2.3f, 1.1f, seed * 0.7f);
            PaintFn Paint(float k0) => (p, n) =>
            {
                float k = Noise3.Fbm(p * 1.9f + off + new Vector3(k0), 2);
                return Pal.WithA(Pal.Lerp(Pal.Mul(stone, (0.72f + 0.5f * k) * k0), cover, amount * Smooth(0.45f, 0.85f, n.Y)), 0f);
            };
            float spring = pointed ? h * 0.52f : h - w * 0.5f;
            for (int s = -1; s <= 1; s += 2)
            {
                if (s > 0 && reach < 0.3f) break;
                int n = Math.Max(2, (int)Math.Round(spring / 0.42f));
                for (int i = 0; i < n; i++)
                {
                    float bh = spring / n, tone = 0.85f + 0.3f * Rand(seed, i + (s > 0 ? 40 : 0), 503);
                    var size = new Vector3(thick * (1.05f + 0.1f * Rand(seed, i, 504)), bh * 0.97f, thick * (1.05f + 0.1f * Rand(seed, i, 505)));
                    Shapes.RoundedBox(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(s * w * 0.5f, bh * (i + 0.5f), 0f) * xf, size, Paint(tone), 0.03f, StoneExtra);
                }
            }
            int vous = pointed ? 12 : 11;
            for (int i = 0; i < vous; i++)
            {
                float t = (i + 0.5f) / vous;
                if (t > reach) break;
                Vector2 P(float q)   // đường vòm: tròn hoặc nhọn kiểu gothic
                {
                    if (!pointed)
                    {
                        float a = Pi * (1f - q);
                        return new Vector2((float)Math.Cos(a) * w * 0.5f, spring + (float)Math.Sin(a) * w * 0.5f);
                    }
                    float u = q < 0.5f ? q * 2f : (1f - q) * 2f, side = q < 0.5f ? -1f : 1f;
                    float ang = u * 1.18f;
                    return new Vector2(side * (w * 0.5f - (1f - (float)Math.Cos(ang)) * w * 0.81f), spring + (float)Math.Sin(ang) * (h - spring) * 1.08f);
                }
                Vector2 p0 = P(i / (float)vous), p1 = P((i + 1) / (float)vous), mid = (p0 + p1) * 0.5f, d = p1 - p0;
                float tilt = (float)Math.Atan2(d.Y, d.X) * 180f / Pi;
                var size = new Vector3(d.Length() * 1.0f, thick * 0.95f, thick * 1.02f);
                Shapes.RoundedBox(m, SceneryMat.Solid, Shapes.Place(new Vector3(mid.X, mid.Y, 0f), 0f, 1f, 0f, tilt) * xf, size, Paint(0.85f + 0.3f * Rand(seed, i, 506)), 0.03f, StoneExtra);
            }
        }

        /// <summary>Bia đá nhọn (obelisk): thân thuôn 4 cạnh + chóp màu `tip` (tự sáng `tipGlow`).</summary>
        public static void Obelisk(MeshData m, Vector3 at, float yaw, float h, float w, Vector4 stone, Vector4 tip, float tipGlow, float lean = 0f)
        {
            Matrix4x4 xf = Shapes.Place(at, yaw, 1f, lean, lean * 0.5f);
            var off = new Vector3(h * 7f, w * 3f, 1f);
            PaintFn paint = (p, n) =>
            {
                float k = Noise3.Fbm(p * 1.4f + off, 2);
                float band = Math.Abs(p.Y - h * 0.3f) < 0.06f || Math.Abs(p.Y - h * 0.72f) < 0.05f ? 0.6f : 1f;
                return Pal.WithA(Pal.Mul(stone, (0.75f + 0.45f * k) * band * (0.7f + 0.3f * Smooth(0f, 0.8f, p.Y))), 0f);
            };
            Prism(m, xf, 4, w * 0.95f, w * 0.95f, 0.22f, 0f, paint, paint, StoneExtra);
            for (int i = 0; i < 4; i++)   // thân chia khúc để màu đỉnh có vân
            {
                float t0 = i / 4f, t1 = (i + 1) / 4f, y0 = 0.22f + (h - 0.5f) * t0, y1 = 0.22f + (h - 0.5f) * t1;
                Prism(m, Matrix4x4.CreateTranslation(0f, y0, 0f) * xf, 4, Lerp(w * 0.72f, w * 0.5f, t0), Lerp(w * 0.72f, w * 0.5f, t1), y1 - y0, 0f, (p, n) => paint(p + new Vector3(0f, y0, 0f), n), paint, StoneExtra);
            }
            Prism(m, Matrix4x4.CreateTranslation(0f, h - 0.28f, 0f) * xf, 4, w * 0.5f, 0.001f, 0.34f, 0f, Shapes.Flat(tip), Shapes.Flat(tip), new Vector4(0.6f, tipGlow, 0f, 0f));
        }

        // ------------------------------------------------------------------ pha lê, băng

        /// <summary>1 tinh thể 6 cạnh vót nhọn từ `root` theo `dir`: gốc sẫm → ngọn sáng, tự sáng theo màu của nó.</summary>
        public static void Crystal(MeshData m, Vector3 root, Vector3 dir, float len, float r, float spin, Vector4 dark, Vector4 bright, float emit)
        {
            dir = Vector3.Normalize(dir);
            Vector3 u = Vector3.Normalize(Vector3.Cross(Math.Abs(dir.Y) < 0.95f ? Vector3.UnitY : Vector3.UnitX, dir)), v = Vector3.Cross(dir, u);
            const int sides = 6;
            float body = len * 0.74f;
            for (int k = 0; k < sides; k++)
            {
                float a0 = spin + k / (float)sides * 2f * Pi, a1 = spin + (k + 1) / (float)sides * 2f * Pi;
                Vector3 d0 = u * (float)Math.Cos(a0) + v * (float)Math.Sin(a0), d1 = u * (float)Math.Cos(a1) + v * (float)Math.Sin(a1);
                Vector3 b0 = root + d0 * r * 0.8f, b1 = root + d1 * r * 0.8f, s0 = root + dir * body + d0 * r, s1 = root + dir * body + d1 * r, tip = root + dir * len;
                float facet = 0.78f + 0.44f * Rand(k, (int)(len * 97f), 511);   // mỗi mặt sáng tối khác nhau như soi qua thuỷ tinh
                Vector4 cb = Pal.Mul(dark, facet), cs = Pal.Mul(Pal.Lerp(dark, bright, 0.72f), facet), ct = bright;
                Face(m, b0, s0, s1, b1, cb, cs, cs, cb, root + dir * body * 0.5f, emit * 0.25f, emit * 0.8f * facet, emit * 0.8f * facet, emit * 0.25f);
                Face(m, s0, tip, s1, s1, Pal.Mul(cs, 1.08f), ct, Pal.Mul(cs, 1.08f), cs, root + dir * body, emit * 0.85f * facet, emit * 1.15f, emit * 0.85f * facet, emit);
            }
        }

        private static void Face(MeshData m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector4 ca, Vector4 cb, Vector4 cc, Vector4 cd, Vector3 inside,
                                 float ea, float eb, float ec, float ed)
        {
            Vector3 n = Vector3.Cross(b - a, c - a);
            if (n.LengthSquared() < 1e-12f) return;
            n = Vector3.Normalize(n);
            bool flip = Vector3.Dot(n, (a + b + c) / 3f - inside) < 0f;
            if (flip) n = -n;
            bool tri = (c - d).LengthSquared() < 1e-10f;
            int i0 = m.AddVertex(a, n, ca, default, new Vector4(0.85f, ea, 0f, 0f)), i1 = m.AddVertex(b, n, cb, default, new Vector4(0.85f, eb, 0f, 0f));
            int i2 = m.AddVertex(c, n, cc, default, new Vector4(0.85f, ec, 0f, 0f));
            if (flip) m.AddTri(SceneryMat.Solid, i0, i2, i1);
            else m.AddTri(SceneryMat.Solid, i0, i1, i2);
            if (tri) return;
            int i3 = m.AddVertex(d, n, cd, default, new Vector4(0.85f, ed, 0f, 0f));
            if (flip) m.AddTri(SceneryMat.Solid, i0, i3, i2);
            else m.AddTri(SceneryMat.Solid, i0, i2, i3);
        }

        /// <summary>Cụm tinh thể mọc từ 1 gốc: 1 cây chính + các cây con toả ra.</summary>
        public static void CrystalCluster(MeshData m, Vector3 at, float h, float r, int count, int seed, Vector4 dark, Vector4 bright, float emit, float spread = 0.6f)
        {
            var rnd = new SceneryRng(seed);
            for (int i = 0; i < count; i++)
            {
                float a = rnd.Range(0f, 2f * Pi), k = i == 0 ? 1f : rnd.Range(0.35f, 0.75f), out1 = i == 0 ? rnd.Range(0f, 0.14f) : rnd.Range(0.25f, 1f) * spread;
                var dir = new Vector3((float)Math.Cos(a) * out1, 1f, (float)Math.Sin(a) * out1);
                Vector3 root = at + new Vector3((float)Math.Cos(a), 0f, (float)Math.Sin(a)) * (i == 0 ? 0f : r * rnd.Range(0.6f, 1.3f)) - new Vector3(0f, 0.12f, 0f);
                Crystal(m, root, dir, h * k, r * (0.55f + 0.45f * k), rnd.Range(0f, 1f), dark, bright, emit * rnd.Range(0.8f, 1.15f));
            }
        }

        // ------------------------------------------------------------------ nấm

        /// <summary>
        /// Nấm khổng lồ: thân cong phình gốc, mũ khum có đốm sáng, mặt dưới mũ (phiến nấm) sáng nhất — nhìn chéo từ trên vẫn thấy viền sáng.
        /// `emit` = mũ tự sáng, `under` = mặt dưới hắt nguồn A / B theo `glowB`.
        /// </summary>
        public static Vector3 Mushroom(MeshData m, Vector3 at, float h, float capR, int seed, Vector4 stem, Vector4 cap, Vector4 spot, float emit, float under, bool glowB, int sides = 14)
        {
            var rnd = new SceneryRng(seed);
            float la = rnd.Range(0f, 2f * Pi), lean = rnd.Range(0.05f, 0.2f) * h;
            var top = at + new Vector3((float)Math.Cos(la) * lean, h * 0.8f, (float)Math.Sin(la) * lean);
            var path = new List<Vector3>();
            var rad = new List<float>();
            for (int i = 0; i <= 5; i++)
            {
                float t = i / 5f, bend = t * t;
                path.Add(at + new Vector3((top.X - at.X) * bend, h * 0.8f * t - 0.06f * (1f - t), (top.Z - at.Z) * bend));
                rad.Add(capR * Lerp(0.3f, 0.15f, Smooth(0f, 0.55f, t)) * (1f + 0.25f * Smooth(0.75f, 1f, t)));
            }
            float seedOff = seed * 0.31f;
            Shapes.Tube(m, SceneryMat.Solid, path, rad, sides > 9 ? 9 : 6, (p, n) =>
                Pal.WithA(Pal.Mul(stem, (0.55f + 0.45f * p.Y) * (0.85f + 0.3f * Noise3.Value(new Vector3(p.X * 9f, p.Y * 3f, seedOff)))), 0f), capEnd: false, extra: new Vector4(0.2f, 0.05f, 0.7f, 0f));
            // mũ nghiêng theo hướng ngả
            float tiltX = -(float)Math.Sin(la) * -14f, tiltZ = (float)Math.Cos(la) * -14f;
            Matrix4x4 xf = Shapes.Place(top, 0f, 1f, tiltX, tiltZ);
            float ch = capR * rnd.Range(0.5f, 0.72f);
            var prof = new[] { new Vector2(capR, 0f), new Vector2(capR * 1.02f, ch * 0.14f), new Vector2(capR * 0.93f, ch * 0.42f), new Vector2(capR * 0.72f, ch * 0.74f), new Vector2(capR * 0.4f, ch * 0.95f), new Vector2(0.002f, ch) };
            int from = m.VertexCount;
            Shapes.Lathe(m, SceneryMat.Solid, xf, prof, sides, (p, n) =>
            {
                float up = Clamp01(p.Y / ch);
                Vector4 c = Pal.Lerp(Pal.Mul(cap, 1.25f), Pal.Mul(cap, 0.62f), up);
                return Pal.WithA(c, 0f);
            }, new Vector4(0.45f, emit, 0f, 0f));
            // đốm sáng trên mũ
            int spots = sides > 9 ? 7 : 4;
            for (int i = 0; i < spots; i++)
            {
                float a = i * 2.4f + seedOff, d = capR * (0.22f + 0.6f * ((i * 0.37f + 0.2f) % 1f)), q = d / capR;
                float y = ch * (float)Math.Sqrt(Math.Max(0f, 1f - q * q * 0.92f)) - 0.01f;
                var nrm = Vector3.Normalize(new Vector3((float)Math.Cos(a) * q, 1.1f - q * 0.6f, (float)Math.Sin(a) * q));
                Spot(m, Vector3.Transform(new Vector3((float)Math.Cos(a) * d, y, (float)Math.Sin(a) * d) + nrm * capR * 0.03f, xf), nrm, capR * (0.08f + 0.06f * ((i * 0.61f) % 1f)), spot, emit * 1.6f);
            }
            // phiến nấm: hình nón ngửa dưới mũ, sáng ở mép
            from = m.VertexCount;
            var under1 = new[] { new Vector2(capR * 0.16f, -ch * 0.04f), new Vector2(capR * 0.6f, -ch * 0.06f), new Vector2(capR, 0f) };
            Shapes.Lathe(m, SceneryMat.Solid, xf, under1, sides, (p, n) => Pal.WithA(Pal.Mul(spot, 0.75f), 0f), new Vector4(0.1f, 0f, 0f, 0f));
            SetOwn(m, from, glowB ? 0f : under, glowB ? under : 0f);
            return top;
        }

        /// <summary>Đốm tròn dẹt 6 cạnh dán trên mặt cong.</summary>
        public static void Spot(MeshData m, Vector3 at, Vector3 n, float r, Vector4 col, float emit)
        {
            Vector3 u = Vector3.Normalize(Vector3.Cross(Math.Abs(n.Y) < 0.95f ? Vector3.UnitY : Vector3.UnitX, n)), v = Vector3.Cross(n, u);
            var extra = new Vector4(0.3f, emit, 0f, 0f);
            int c = m.AddVertex(at + n * r * 0.25f, n, col, default, extra), first = m.VertexCount;
            for (int k = 0; k < 7; k++)
            {
                float a = k / 7f * 2f * Pi;
                m.AddVertex(at + (u * (float)Math.Cos(a) + v * (float)Math.Sin(a)) * r, n, Pal.Mul(col, 0.8f), default, extra);
            }
            for (int k = 0; k < 7; k++) m.AddTri(SceneryMat.Solid, c, first + k, first + (k + 1) % 7);
        }

        // ------------------------------------------------------------------ cây

        /// <summary>Cây khô xoắn: thân + cành trơ chia nhánh, rễ bò quanh gốc. Cao khoảng `h`.</summary>
        public static void DeadTree(MeshData m, Vector3 at, float h, int seed, Vector4 bark, float twist = 1f, int roots = 5)
        {
            var rnd = new SceneryRng(seed);
            PaintFn paint = (p, n) => Pal.WithA(Pal.Mul(bark, (0.6f + 0.4f * Clamp01(p.Y * 1.6f + 0.2f)) * (0.8f + 0.4f * Noise3.Value(new Vector3(p.X * 7f, p.Y * 4f, seed * 0.7f)))), 0f);
            var ex = new Vector4(0.05f, 0f, 1f, 0f);
            void Grow(Vector3 from, Vector3 dir, float len, float r, int depth)
            {
                int n = depth == 0 ? 6 : 4;
                var path = new List<Vector3> { from };
                var rad = new List<float> { r };
                Vector3 p = from, d = Vector3.Normalize(dir);
                for (int i = 1; i <= n; i++)
                {
                    d = Vector3.Normalize(d + rnd.InSphere() * 0.34f * twist + new Vector3(0f, depth == 0 ? 0.12f : 0.06f, 0f));
                    p += d * (len / n);
                    path.Add(p);
                    rad.Add(r * Lerp(1f, depth >= 2 ? 0.12f : 0.42f, i / (float)n));
                }
                Shapes.Tube(m, SceneryMat.Solid, path, rad, depth == 0 ? 8 : depth == 1 ? 6 : 4, paint, capEnd: true, windTip: depth * 0.04f, extra: ex);
                if (depth >= 2) return;
                int kids = depth == 0 ? 4 : 2 + rnd.Int(2);
                for (int k = 0; k < kids; k++)
                {
                    int at1 = depth == 0 ? 3 + rnd.Int(n - 2) : 1 + rnd.Int(n);
                    Vector3 side = Vector3.Normalize(new Vector3(rnd.Range(-1f, 1f), rnd.Range(0.1f, 0.7f), rnd.Range(-1f, 1f)));
                    Grow(path[at1], Vector3.Normalize(d * 0.35f + side), len * rnd.Range(0.42f, 0.62f), rad[at1] * 0.68f, depth + 1);
                }
            }
            float r0 = h * 0.062f;
            Grow(at - new Vector3(0f, 0.1f, 0f), new Vector3(rnd.Range(-0.25f, 0.25f), 1f, rnd.Range(-0.25f, 0.25f)), h * 0.62f, r0, 0);
            for (int k = 0; k < roots; k++)
            {
                float a = k / (float)roots * 2f * Pi + rnd.Range(-0.3f, 0.3f), l = h * rnd.Range(0.18f, 0.32f);
                Vector3 o = new Vector3((float)Math.Cos(a), 0f, (float)Math.Sin(a));
                Vector3 s = new Vector3(-o.Z, 0f, o.X) * rnd.Range(-0.3f, 0.3f) * l;
                Shapes.Tube(m, SceneryMat.Solid, new[] { at + new Vector3(0f, r0 * 2.4f, 0f), at + o * l * 0.35f + new Vector3(0f, r0 * 1.3f, 0f), at + o * l * 0.75f + s + new Vector3(0f, r0 * 0.6f, 0f), at + o * l + s * 1.6f - new Vector3(0f, 0.12f, 0f) },
                            new[] { r0 * 0.75f, r0 * 0.6f, r0 * 0.4f, r0 * 0.15f }, 5, paint, capEnd: false, extra: ex);
            }
        }

        /// <summary>Thông phủ tuyết: thân ngắn + các tầng nón rủ mép răng cưa, mặt trên trắng tuyết, mặt dưới xanh sẫm.</summary>
        public static void SnowPine(MeshData m, Vector3 at, float h, int seed, Vector4 needle, Vector4 snow, float amount)
        {
            var rnd = new SceneryRng(seed);
            float yaw = rnd.Range(0f, 360f);
            Matrix4x4 xf = Shapes.Place(at, yaw, 1f, rnd.Range(-3f, 3f), rnd.Range(-3f, 3f));
            Shapes.Lathe(m, SceneryMat.Solid, xf, new[] { new Vector2(h * 0.045f, -0.1f), new Vector2(h * 0.032f, h * 0.3f) }, 6, Shapes.Flat(C("#4A3A33")), new Vector4(0.05f, 0f, 1f, 0f));
            int tiers = h > 2.6f ? 5 : 4;
            const int sides = 14;
            for (int t = 0; t < tiers; t++)
            {
                float u = t / (float)tiers, y0 = h * (0.13f + 0.72f * u), r = h * Lerp(0.3f, 0.09f, u), th = h * Lerp(0.3f, 0.24f, u);
                int start = m.VertexCount;
                for (int ring = 0; ring < 3; ring++)
                for (int k = 0; k <= sides; k++)
                {
                    float a = k / (float)sides * 2f * Pi + t * 0.7f;
                    bool tooth = k % 2 == 0;
                    float rr = ring == 0 ? r * (tooth ? 1.12f : 0.78f) : ring == 1 ? r * 0.55f : 0.004f;
                    float yy = ring == 0 ? y0 - (tooth ? h * 0.035f : 0f) : ring == 1 ? y0 + th * 0.42f : y0 + th;
                    var p = new Vector3((float)Math.Cos(a) * rr, yy, (float)Math.Sin(a) * rr);
                    var n = Vector3.Normalize(new Vector3((float)Math.Cos(a), 0.55f, (float)Math.Sin(a)));
                    float s = amount * (ring == 0 ? (tooth ? 0.95f : 0.25f) : ring == 1 ? 0.7f + 0.3f * Rand(seed + t, k % sides, 521) : 1f);
                    m.AddVertex(Vector3.Transform(p, xf), Vector3.Normalize(Vector3.TransformNormal(n, xf)), Pal.WithA(Pal.Lerp(Pal.Mul(needle, 0.8f + 0.4f * u), snow, s), 0.05f + 0.1f * u), default, new Vector4(0.1f, 0f, 0.5f, 0f));
                }
                for (int ring = 0; ring < 2; ring++)
                for (int k = 0; k < sides; k++)
                {
                    int a = start + ring * (sides + 1) + k;
                    m.AddQuad(SceneryMat.Solid, a, a + sides + 1, a + sides + 2, a + 1);
                }
                // mặt dưới tối
                int c = m.AddVertex(Vector3.Transform(new Vector3(0f, y0 + th * 0.12f, 0f), xf), -Vector3.UnitY, Pal.Mul(needle, 0.35f), default, default);
                int f = m.VertexCount;
                for (int k = 0; k <= sides; k++) m.AddVertex(m.Pos[start + k], -Vector3.UnitY, Pal.Mul(needle, 0.4f), default, default);
                for (int k = 0; k < sides; k++) m.AddTri(SceneryMat.Solid, c, f + k, f + k + 1);
            }
        }

        /// <summary>Cây cọ: thân cong có đốt + tàu lá rủ (vật liệu cỏ: 2 mặt, lay gió).</summary>
        public static void Palm(MeshData m, Vector3 at, float h, int seed, Vector4 bark, Vector4 leaf)
        {
            var rnd = new SceneryRng(seed);
            float la = rnd.Range(0f, 2f * Pi), lean = h * rnd.Range(0.16f, 0.32f);
            var path = new List<Vector3>();
            var rad = new List<float>();
            for (int i = 0; i <= 8; i++)
            {
                float t = i / 8f;
                path.Add(at + new Vector3((float)Math.Cos(la) * lean * t * t, h * t - 0.1f, (float)Math.Sin(la) * lean * t * t));
                rad.Add(h * 0.042f * Lerp(1.3f, 0.7f, t) * (i % 2 == 0 ? 1.08f : 0.94f));
            }
            Shapes.Tube(m, SceneryMat.Solid, path, rad, 7, (p, n) => Pal.WithA(Pal.Mul(bark, 0.7f + 0.4f * ((p.Y * 8f) % 1f)), 0f), extra: new Vector4(0.05f, 0f, 0.3f, 0f));
            Vector3 top = path[8];
            int leaves = 9;
            for (int k = 0; k < leaves; k++)
            {
                float a = k / (float)leaves * 2f * Pi + rnd.Range(-0.2f, 0.2f), len = h * rnd.Range(0.42f, 0.55f), rise = rnd.Range(0.1f, 0.5f);
                var o = new Vector3((float)Math.Cos(a), 0f, (float)Math.Sin(a));
                var s = new Vector3(-o.Z, 0f, o.X);
                int start = m.VertexCount;
                for (int i = 0; i <= 5; i++)
                {
                    float t = i / 5f, w = len * 0.13f * (float)Math.Sin(Pi * Clamp01(t * 0.86f + 0.12f));
                    Vector3 c = top + o * len * t + new Vector3(0f, len * (rise * t - (0.55f + rise) * t * t), 0f);
                    Vector4 col = Pal.WithA(Pal.Mul(leaf, 0.75f + 0.45f * t), 0.15f + 0.6f * t);
                    Vector3 n = Vector3.Normalize(new Vector3(0f, 1f, 0f) + o * t * 0.5f);
                    m.AddVertex(c - s * w - new Vector3(0f, w * 0.45f, 0f), n, Pal.WithA(Pal.Mul(col, 0.82f), col.W));
                    m.AddVertex(c, n, col);
                    m.AddVertex(c + s * w - new Vector3(0f, w * 0.45f, 0f), n, Pal.WithA(Pal.Mul(col, 0.82f), col.W));
                }
                for (int i = 0; i < 5; i++)
                {
                    int q = start + i * 3;
                    m.AddQuad(SceneryMat.Grass, q, q + 3, q + 4, q + 1);
                    m.AddQuad(SceneryMat.Grass, q + 1, q + 4, q + 5, q + 2);
                }
            }
        }

        // ------------------------------------------------------------------ cờ, đèn, đồ

        /// <summary>Cột cờ đuôi nheo bay theo gió (vải = vật liệu cỏ: 2 mặt, lay gió).</summary>
        public static void Pennant(MeshData m, Vector3 at, float h, float len, float yaw, Vector4 pole, Vector4 cloth, Vector4 stripe)
        {
            Shapes.Tube(m, SceneryMat.Solid, new[] { at - new Vector3(0f, 0.1f, 0f), at + new Vector3(0f, h, 0f) }, new[] { 0.045f, 0.03f }, 6, Shapes.Flat(pole), extra: new Vector4(0.1f, 0f, 1f, 0f));
            Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(at + new Vector3(0f, h + 0.05f, 0f)), new Vector3(0.07f), 0, null, Shapes.Flat(stripe), extra: new Vector4(0.6f, 0.15f, 0f, 0f));
            float a = yaw * Pi / 180f;
            var d = new Vector3((float)Math.Sin(a), 0f, (float)Math.Cos(a));
            var side = new Vector3(d.Z, 0f, -d.X);
            int start = m.VertexCount;
            const int seg = 8;
            for (int i = 0; i <= seg; i++)
            {
                float t = i / (float)seg, half = len * 0.17f * (1f - 0.88f * t);
                Vector3 c = at + new Vector3(0f, h - len * 0.19f - len * 0.1f * t * t, 0f) + d * (len * t) + side * ((float)Math.Sin(t * 7f) * 0.07f * len * t);
                Vector4 col = i % 3 == 1 ? stripe : cloth;
                m.AddVertex(c - new Vector3(0f, half, 0f), Vector3.Normalize(side + new Vector3(0f, 0.7f, 0f)), Pal.WithA(Pal.Mul(col, 0.85f), t * 0.9f));
                m.AddVertex(c + new Vector3(0f, half, 0f), Vector3.Normalize(side + new Vector3(0f, 0.9f, 0f)), Pal.WithA(col, t * 0.9f));
            }
            for (int i = 0; i < seg; i++)
            {
                int q = start + i * 2;
                m.AddQuad(SceneryMat.Grass, q, q + 1, q + 3, q + 2);
            }
        }

        /// <summary>Trụ đèn đá: bệ, thân, lồng đèn sáng (nguồn A / B), mái. Trả về tâm ngọn đèn.</summary>
        public static Vector3 StoneLantern(MeshData m, Vector3 at, float h, Vector4 stone, Vector4 cover, float amount, bool glowB, float glow)
        {
            PaintFn paint = (p, n) => Pal.WithA(Pal.Lerp(Pal.Mul(stone, 0.75f + 0.4f * Noise3.Fbm(p * 3f + at, 2)), cover, amount * Smooth(0.45f, 0.85f, n.Y)), 0f);
            Prism(m, Shapes.Place(at), 6, h * 0.24f, h * 0.2f, h * 0.12f, 0f, paint, paint, StoneExtra, 0.1f);
            Prism(m, Shapes.Place(at + new Vector3(0f, h * 0.12f, 0f)), 6, h * 0.09f, h * 0.075f, h * 0.46f, 0f, paint, paint, StoneExtra);
            Prism(m, Shapes.Place(at + new Vector3(0f, h * 0.58f, 0f)), 6, h * 0.1f, h * 0.2f, h * 0.07f, 0f, paint, paint, StoneExtra);
            int from = m.VertexCount;
            Prism(m, Shapes.Place(at + new Vector3(0f, h * 0.65f, 0f)), 6, h * 0.13f, h * 0.13f, h * 0.17f, 0f, Shapes.Flat(new Vector4(1f, 0.93f, 0.8f, 0f)), Shapes.Flat(Vector4.One), default);
            SetOwn(m, from, glowB ? 0f : glow, glowB ? glow : 0f);
            Prism(m, Shapes.Place(at + new Vector3(0f, h * 0.82f, 0f)), 6, h * 0.27f, h * 0.05f, h * 0.15f, 0f, paint, paint, StoneExtra);
            Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(at + new Vector3(0f, h, 0f)), new Vector3(h * 0.05f), 0, null, paint, extra: StoneExtra);
            return at + new Vector3(0f, h * 0.73f, 0f);
        }

        /// <summary>Chậu lửa trên chân 3 càng: lửa vẽ bằng hạt lúc chơi (trả về chỗ ngọn lửa), than trong chậu sáng sẵn.</summary>
        public static Vector3 Brazier(MeshData m, Vector3 at, float h, Vector4 metal, bool glowB, float glow)
        {
            var ex = new Vector4(0.45f, 0f, 0f, 0.4f);
            for (int k = 0; k < 3; k++)
            {
                float a = k / 3f * 2f * Pi + 0.4f;
                var o = new Vector3((float)Math.Cos(a), 0f, (float)Math.Sin(a));
                Shapes.Tube(m, SceneryMat.Solid, new[] { at + o * h * 0.3f - new Vector3(0f, 0.05f, 0f), at + o * h * 0.1f + new Vector3(0f, h * 0.45f, 0f), at + o * h * 0.24f + new Vector3(0f, h * 0.8f, 0f) }, new[] { h * 0.035f, h * 0.03f, h * 0.03f }, 5, Shapes.Flat(metal), extra: ex);
            }
            Shapes.Lathe(m, SceneryMat.Solid, Shapes.Place(at + new Vector3(0f, h * 0.68f, 0f)), new[] { new Vector2(h * 0.05f, 0f), new Vector2(h * 0.24f, h * 0.1f), new Vector2(h * 0.33f, h * 0.27f), new Vector2(h * 0.29f, h * 0.28f), new Vector2(h * 0.2f, h * 0.2f) }, 10, Shapes.Flat(metal), ex);
            int from = m.VertexCount;
            Shapes.Disc(m, SceneryMat.Solid, Shapes.Place(at + new Vector3(0f, h * 0.89f, 0f)), h * 0.25f, 9, Shapes.Flat(new Vector4(1f, 0.85f, 0.6f, 0f)));
            SetOwn(m, from, glowB ? 0f : glow, glowB ? glow : 0f);
            return at + new Vector3(0f, h * 0.96f, 0f);
        }

        /// <summary>Măng đá / cọc băng: nón gồ ghề nhiều đốt.</summary>
        public static void Spire(MeshData m, Vector3 at, float h, float r, int seed, Vector4 low, Vector4 high, float gloss, float emit = 0f, float lean = 0.12f)
        {
            var rnd = new SceneryRng(seed);
            float la = rnd.Range(0f, 2f * Pi), dx = (float)Math.Cos(la) * h * lean, dz = (float)Math.Sin(la) * h * lean;
            const int rings = 6, sides = 8;
            int start = m.VertexCount;
            for (int i = 0; i <= rings; i++)
            for (int k = 0; k <= sides; k++)
            {
                float t = i / (float)rings, a = k / (float)sides * 2f * Pi;
                float bump = 1f + 0.35f * (Rand(seed + i * 31, k % sides, 531) - 0.5f) + (i % 2 == 1 ? 0.12f : 0f);
                float rr = r * (1f - 0.97f * (float)Math.Pow(t, 0.8)) * bump;
                var o = new Vector3((float)Math.Cos(a), 0f, (float)Math.Sin(a));
                m.AddVertex(at + new Vector3(dx * t, h * t - 0.1f, dz * t) + o * rr, Vector3.Normalize(o + new Vector3(0f, r / h, 0f)), Pal.WithA(Pal.Lerp(low, high, t * (0.85f + 0.3f * Rand(seed, i * 9 + k % sides, 532))), 0f), default,
                            new Vector4(gloss, emit * t, 0.3f, 0.5f));
            }
            for (int i = 0; i < rings; i++)
            for (int k = 0; k < sides; k++)
            {
                int a = start + i * (sides + 1) + k;
                m.AddQuad(SceneryMat.Solid, a, a + sides + 1, a + sides + 2, a + 1);
            }
        }
    }
}
