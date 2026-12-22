using System;
using System.Collections.Generic;
using System.Numerics;
using PawAI.Pet;

namespace PawAI.Battle
{
    /// <summary>1 chiếc gai mọc trên lưng thú: chỗ mọc + hướng chĩa (toạ độ thú: mặt trước +Z, chân ở y = 0), dài bao nhiêu, đỉnh da gần nhất.</summary>
    public struct SpineThorn
    {
        public Vector3 Root, Dir;
        public float Length;

        /// <summary>Đỉnh lưới ngay chỗ mọc: gai bám theo xương của đỉnh này.</summary>
        public int Vertex;

        /// <summary>0 = sát gáy, 1 = sát đuôi.</summary>
        public float Along;

        /// <summary>Hàng giữa sống lưng (gai to) hay 2 hàng bên.</summary>
        public bool Ridge;
    }

    /// <summary>
    /// Gai bóng của bé nhiễm bóng (Leo tháp). Dat 22/12: "mèo boss có 4 cục gì trên lưng nhìn như lỗi" — bản cũ đặt 4 khối hộp ở 1 chỗ cố định nên lơ lửng
    /// trên lưng. Giờ đo thẳng từ lưới model: cắt lưới bằng mặt phẳng dọc giữa thân ra đường sống lưng, lấy đoạn không bị đầu / đuôi che, gai mọc đúng mặt da
    /// từ vai tới sát đuôi, ngả về đuôi. Cắt theo tam giác chứ không dò theo đỉnh: lưng trơn có rất ít đỉnh, dò theo đỉnh thì gai dồn cục ở mông.
    /// Không đo được (model lạ, lưới không đọc được) thì không có gai nào — không bao giờ lơ lửng.
    /// </summary>
    public static class SpineThorns
    {
        private const int Bins = 48;

        /// <summary>1 lát cắt dọc thân ở x = Line: độ cao da lưng ở từng ô, đỉnh lưới gần nhất, độ cao phần không thuộc thân (đầu, đuôi) ở ô đó.</summary>
        private sealed class Slice
        {
            public float Line, Back, Step;
            public readonly float[] Y = new float[Bins], Cover = new float[Bins];
            public readonly int[] Vertex = new int[Bins];

            public bool Has(int b) => b >= 0 && b < Bins && Vertex[b] >= 0;

            /// <summary>Độ cao da lưng ở z (nội suy 2 ô kề); false = chỗ này không có da.</summary>
            public bool At(float z, out float y, out int vertex)
            {
                float f = (z - Back) / Step - 0.5f;
                int b = (int)Math.Floor(f);
                y = 0f;
                vertex = -1;
                if (!Has(b) && !Has(b + 1)) return false;
                int near = Has(b) && (f - b < 0.5f || !Has(b + 1)) ? b : b + 1;
                vertex = Vertex[near];
                y = Has(b) && Has(b + 1) ? Y[b] + (Y[b + 1] - Y[b]) * (f - b) : Y[near];
                return true;
            }
        }

        /// <summary>
        /// Tìm chỗ mọc gai. `tris` = tam giác của lưới (3 chỉ số / mặt); `torso(i)` = đỉnh i thuộc thân (thân sau, eo, ngực), đỉnh khác (đầu, tai, đuôi) là thứ
        /// che lưng. `ridge` = số gai giữa sống lưng; `sides` = số gai mỗi hàng bên (0 = không có).
        /// </summary>
        public static List<SpineThorn> Find(IReadOnlyList<Vector3> pts, IReadOnlyList<int> tris, Func<int, bool> torso, int ridge, int sides)
        {
            var found = new List<SpineThorn>();
            if (pts == null || tris == null || torso == null || ridge < 1) return found;
            var own = new bool[pts.Count];
            var zs = new List<float>();
            var xs = new List<float>();
            float lo = float.MaxValue, hi = float.MinValue;
            for (int i = 0; i < own.Length; i++)
            {
                lo = Math.Min(lo, pts[i].Y);
                hi = Math.Max(hi, pts[i].Y);
                if (!(own[i] = torso(i))) continue;
                zs.Add(pts[i].Z);
                xs.Add(pts[i].X);
            }
            float tall = hi - lo;
            if (zs.Count < 24 || !(tall > 0.01f)) return found;
            zs.Sort();
            xs.Sort();
            float back = zs[(int)(zs.Count * 0.01f)], front = zs[(int)(zs.Count * 0.99f)], mid = xs[xs.Count / 2], span = front - back;
            if (!(span > tall * 0.15f)) return found;

            float step = span / Bins, stair = step * 1.2f + tall * 0.008f;
            Slice spine = Cut(pts, tris, own, mid, back, step);
            // đoạn liền dài nhất: da lưng lộ ra (không bị đầu / đuôi che) và không dựng đứng (chân bờm, gáy)
            int from = 0, len = 0;
            for (int b = 0, at = 0; b < Bins; b++)
            {
                if (!spine.Has(b) || spine.Cover[b] > spine.Y[b] + tall * 0.02f)
                {
                    at = b + 1;
                    continue;
                }
                if (b > at && Math.Abs(spine.Y[b] - spine.Y[b - 1]) > stair) at = b;
                if (b - at + 1 <= len) continue;
                from = at;
                len = b - at + 1;
            }
            // chừa 2 đầu cho gai không chọc vào đuôi / gáy
            float za = back + from * step + tall * 0.03f, zb = back + (from + len) * step - tall * 0.035f, run = zb - za;
            if (!(run > tall * 0.1f)) return found;
            Row(found, spine, spine, 0f, ridge, za, zb, tall);
            if (sides > 0)
                foreach (float side in new[] { -1f, 1f })   // so le với hàng giữa thành 1 bờm gai, không phải 3 hàng rời
                    Row(found, Cut(pts, tris, own, mid + side * tall * 0.05f, back, step), spine, side, sides, za + run * 0.5f / ridge, zb - run * 0.5f / ridge, tall);
            return found;
        }

        /// <summary>Cắt lưới bằng mặt phẳng x = `line`: mỗi ô dọc thân giữ mặt da cao nhất.</summary>
        private static Slice Cut(IReadOnlyList<Vector3> pts, IReadOnlyList<int> tris, bool[] own, float line, float back, float step)
        {
            var s = new Slice { Line = line, Back = back, Step = step };
            for (int b = 0; b < Bins; b++)
            {
                s.Vertex[b] = -1;
                s.Y[b] = s.Cover[b] = float.MinValue;
            }
            var hit = new Vector3[2];
            for (int t = 0; t + 2 < tris.Count; t += 3)
            {
                int i0 = tris[t], i1 = tris[t + 1], i2 = tris[t + 2];
                Vector3 a = pts[i0], b = pts[i1], c = pts[i2];
                bool sa = a.X >= line, sb = b.X >= line, sc = c.X >= line;
                if (sa == sb && sb == sc) continue;
                int n = 0;
                if (sa != sb) hit[n++] = Vector3.Lerp(a, b, (line - a.X) / (b.X - a.X));
                if (sb != sc) hit[n++] = Vector3.Lerp(b, c, (line - b.X) / (c.X - b.X));
                if (sc != sa && n < 2) hit[n] = Vector3.Lerp(c, a, (line - c.X) / (a.X - c.X));
                Vector3 p = hit[0], q = hit[1];
                if (p.Z > q.Z) (p, q) = (q, p);
                bool body = (own[i0] ? 1 : 0) + (own[i1] ? 1 : 0) + (own[i2] ? 1 : 0) >= 2;
                int first = Math.Max(0, (int)Math.Ceiling((p.Z - back) / step - 0.5f)), last = Math.Min(Bins - 1, (int)Math.Floor((q.Z - back) / step - 0.5f));
                for (int k = first; k <= last; k++)
                {
                    float z = back + (k + 0.5f) * step, y = q.Z - p.Z > 1e-6f ? p.Y + (q.Y - p.Y) * (z - p.Z) / (q.Z - p.Z) : Math.Max(p.Y, q.Y);
                    if (!body)
                    {
                        s.Cover[k] = Math.Max(s.Cover[k], y);
                        continue;
                    }
                    if (y <= s.Y[k]) continue;
                    s.Y[k] = y;
                    var at = new Vector3(line, y, z);
                    float da = Vector3.DistanceSquared(a, at), db = Vector3.DistanceSquared(b, at), dc = Vector3.DistanceSquared(c, at);
                    s.Vertex[k] = da <= db && da <= dc ? i0 : db <= dc ? i1 : i2;
                }
            }
            return s;
        }

        /// <summary>1 hàng gai cách đều từ gáy về đuôi. `side` −1 / 0 / 1 = bên trái / giữa / bên phải (chân gai sát hàng giữa, ngọn xoè ra).</summary>
        private static void Row(List<SpineThorn> to, Slice skin, Slice spine, float side, int count, float za, float zb, float tall)
        {
            var fan = new Vector3((float)Math.Sin(side * 0.62f), (float)Math.Cos(side * 0.62f), 0f);
            float reach = Math.Max(skin.Step * 2f, tall * 0.04f);
            for (int k = 0; k < count; k++)
            {
                float u = count > 1 ? k / (float)(count - 1) : 0.4f, z = zb + (za - zb) * u;   // 0 gáy → 1 đuôi
                if (!skin.At(z, out float y, out int vertex)) continue;
                if (side != 0f && (!spine.At(z, out float ridge, out _) || Math.Abs(ridge - y) > tall * 0.07f)) continue;   // chỗ này là cánh / giáp, không phải lưng
                // dốc của lưng ngay chỗ này; không đo quá 2 đầu đoạn lưng (ngoài đó là ngực / mông, gai sẽ chĩa ngược)
                float z1 = Math.Min(zb, z + reach), z0 = Math.Max(za, z - reach), slope = 0f;
                if (z1 - z0 > 1e-4f && skin.At(z1, out float y1, out _) && skin.At(z0, out float y0, out _)) slope = Math.Clamp((y1 - y0) / (z1 - z0), -0.5f, 0.5f);
                var along = Vector3.Normalize(new Vector3(0f, slope, 1f));           // dọc lưng, về phía đầu
                Vector3 up = Vector3.Normalize(fan - along * Vector3.Dot(fan, along));
                float size = 0.62f + 0.38f * (float)Math.Sin(Math.PI * Math.Min(1f, 0.28f + 0.72f * u));   // to ở vai, nhỏ dần về đuôi
                if (u > 0.75f) size *= 1f - (u - 0.75f) * 0.9f;
                to.Add(new SpineThorn
                {
                    Root = new Vector3(skin.Line, y, z),
                    Dir = Vector3.Normalize(up - along * (0.45f + 0.35f * u)),        // càng về đuôi càng ngả
                    Length = tall * (side == 0f ? 0.25f : 0.17f) * size,
                    Vertex = vertex,
                    Along = u,
                    Ridge = side == 0f,
                });
            }
        }

        /// <summary>
        /// Lưới 1 chiếc gai cao 1 (gốc ở 0, chĩa +Y, cong về −Z): 4 mặt sắc cạnh như mảnh pha lê bóng tối, gốc đen tím, ngọn sáng rực.
        /// Kèm màu đỉnh tuyến tính (A = phát sáng) + bề mặt như <see cref="SculptMesh"/>, dùng shader PawAI/CreatureSkin.
        /// </summary>
        public static void Blade(Vector3 tip, List<Vector3> pos, List<Vector3> nrm, List<Vector4> col, List<Vector4> surf, List<int> tris)
        {
            // (cao, lùi về sau, nửa bề ngang, nửa bề dọc)
            var rows = new[]
            {
                new Vector4(-0.18f, 0.03f, 0.125f, 0.17f), new Vector4(0.12f, 0f, 0.135f, 0.19f), new Vector4(0.42f, -0.045f, 0.1f, 0.15f),
                new Vector4(0.72f, -0.15f, 0.055f, 0.09f), new Vector4(1f, -0.32f, 0f, 0f),
            };
            var dark = new Vector3(0.01f, 0.004f, 0.022f);
            var body = new Vector3(0.035f, 0.009f, 0.085f);
            for (int side = 0; side < 4; side++)
            {
                // 4 cạnh: phải, sau, trái, trước (mặt giữa 2 cạnh kề nhau)
                (float x, float z) = side == 0 ? (1f, 0f) : side == 1 ? (0f, -1f) : side == 2 ? (-1f, 0f) : (0f, 1f);
                (float x2, float z2) = side == 0 ? (0f, -1f) : side == 1 ? (-1f, 0f) : side == 2 ? (0f, 1f) : (1f, 0f);
                for (int r = 0; r + 1 < rows.Length; r++)
                {
                    Vector4 p = rows[r], q = rows[r + 1];
                    Vector3 a = P(p, x, z), b = P(p, x2, z2), c = P(q, x2, z2), d = P(q, x, z);
                    Vector3 n = Vector3.Cross(b - a, d - a);
                    if (n.LengthSquared() < 1e-12f) n = Vector3.Cross(b - a, c - a);
                    n = Vector3.Normalize(n);
                    if (Vector3.Dot(n, (a + b) * 0.5f - new Vector3(0f, p.X, p.Y)) < 0f) n = -n;
                    int at = pos.Count;
                    Put(a, n, p.X);
                    Put(b, n, p.X);
                    Put(c, n, q.X);
                    Put(d, n, q.X);
                    Tri(at, at + 1, at + 2);
                    Tri(at, at + 2, at + 3);
                }
            }

            Vector3 P(Vector4 row, float x, float z) => new Vector3(x * row.Z, row.X, row.Y + z * row.W);

            void Put(Vector3 p, Vector3 n, float h)
            {
                float t = Math.Clamp(h, 0f, 1f);
                Vector3 c = Vector3.Lerp(Vector3.Lerp(dark, body, Math.Min(1f, t * 2f)), tip, t * t * t * t * t);
                pos.Add(p);
                nrm.Add(n);
                col.Add(new Vector4(c, t * t * t * t * t));   // chỉ ngọn phát sáng, gốc đen như mọc từ da ra
                surf.Add(new Vector4(0.5f, 0.1f, 0f, 0.5f));
            }

            void Tri(int a, int b, int c)
            {
                Vector3 f = Vector3.Cross(pos[b] - pos[a], pos[c] - pos[a]);
                if (f.LengthSquared() < 1e-14f) return;
                bool flip = Vector3.Dot(f, nrm[a]) < 0f;
                tris.Add(a);
                tris.Add(flip ? c : b);
                tris.Add(flip ? b : c);
            }
        }
    }
}
