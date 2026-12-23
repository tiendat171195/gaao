using System;
using System.Collections.Generic;
using System.Numerics;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    /// <summary>Màu 1 đỉnh theo vị trí (trong khung của khối) + pháp tuyến: vân gỗ, rêu trên đá, sọc vỏ cây...</summary>
    public delegate Vector4 PaintFn(Vector3 local, Vector3 normal);

    /// <summary>
    /// Khối hình cơ bản cho cảnh vật (Phase 21, C# thuần). Quy ước tam giác giống Unity: mặt trước theo chiều kim đồng hồ khi nhìn từ ngoài,
    /// tức Cross(b − a, c − a) hướng ra ngoài. Mọi khối dựng trong khung riêng rồi biến đổi bằng ma trận `xf` (System.Numerics: v × M).
    /// </summary>
    public static class Shapes
    {
        public static PaintFn Flat(Vector4 c) => (p, n) => c;

        /// <summary>Ma trận đặt khối: co giãn → xoay quanh trục đứng `yawDeg` (và nghiêng `tiltX/Z`) → dời tới `pos`.</summary>
        public static Matrix4x4 Place(Vector3 pos, float yawDeg = 0f, float scale = 1f, float tiltXDeg = 0f, float tiltZDeg = 0f)
        {
            const float d2r = Pi / 180f;
            return Matrix4x4.CreateScale(scale)
                   * Matrix4x4.CreateRotationZ(tiltZDeg * d2r)
                   * Matrix4x4.CreateRotationX(tiltXDeg * d2r)
                   * Matrix4x4.CreateRotationY(yawDeg * d2r)
                   * Matrix4x4.CreateTranslation(pos);
        }

        /// <summary>
        /// Hộp bo cạnh (cạnh tròn bán kính `round`): bề mặt = điểm trong hộp thu nhỏ + hướng ra ngoài × round.
        /// Mỗi mặt lưới 4×4 (mép bo 1 nấc) — bắt sáng ở cạnh nên trông "có khối" hơn hộp vuông. Tâm hộp ở gốc khung.
        /// </summary>
        public static void RoundedBox(MeshData m, SceneryMat mat, Matrix4x4 xf, Vector3 size, PaintFn paint, float round = 0.02f, Vector4 extra = default)
        {
            Vector2? grain = null;
            if (extra.W == Grain)
            {
                extra.W = 0f;
                grain = GrainUv(Vector3.TransformNormal(size.X >= size.Y && size.X >= size.Z ? Vector3.UnitX : size.Y >= size.Z ? Vector3.UnitY : Vector3.UnitZ, xf));
            }
            Vector3 h = size * 0.5f;
            float r = Math.Max(0f, Math.Min(round, Math.Min(h.X, Math.Min(h.Y, h.Z)) * 0.45f));
            if (r < 0.019f) r = 0f;   // bo cạnh dưới 2 cm: ở khoảng cách camera vườn không thấy → hộp thường 12 tam giác (thay vì 108)
            Vector3 inner = h - new Vector3(r);
            float[] ticks(float hh, float ii) => r > 1e-5f ? new[] { -hh, -ii, ii, hh } : new[] { -hh, hh };
            Matrix4x4 nm = MeshData.NormalMatrix(xf);
            for (int axis = 0; axis < 3; axis++)
            for (int sgn = -1; sgn <= 1; sgn += 2)
            {
                // 2 trục còn lại của mặt (u, v) sao cho Cross(u, v) = hướng ra ngoài
                int ua = (axis + 1) % 3, va = (axis + 2) % 3;
                if (sgn < 0) { int t = ua; ua = va; va = t; }
                float[] us = ticks(Get(h, ua), Get(inner, ua)), vs = ticks(Get(h, va), Get(inner, va));
                int nu = us.Length, nv = vs.Length, start = m.VertexCount;
                for (int j = 0; j < nv; j++)
                for (int i = 0; i < nu; i++)
                {
                    var p = new Vector3();
                    p = Set(p, axis, sgn * Get(h, axis));
                    p = Set(p, ua, us[i]);
                    p = Set(p, va, vs[j]);
                    Vector3 q = Vector3.Clamp(p, -inner, inner);
                    Vector3 d = p - q;
                    float len = d.Length();
                    Vector3 n = len > 1e-6f ? d / len : Set(new Vector3(), axis, sgn);
                    Vector3 surf = q + n * r;
                    if (r <= 1e-5f) surf = p;
                    Vector3 wn = Vector3.Normalize(Vector3.TransformNormal(n, nm));
                    m.AddVertex(Vector3.Transform(surf, xf), wn, paint(surf, n), grain ?? new Vector2(i / (float)(nu - 1), j / (float)(nv - 1)), extra);
                }
                for (int j = 0; j + 1 < nv; j++)
                for (int i = 0; i + 1 < nu; i++)
                {
                    int a = start + j * nu + i;
                    // Cross(u, v) hướng ra ngoài: a(i,j) → (i+1,j) → (i+1,j+1) → (i,j+1)
                    m.AddQuad(mat, a, a + 1, a + nu + 1, a + nu);
                }
            }
        }

        /// <summary>
        /// Đặt vào Extra.W của gỗ để hộp / ống tự ghi hướng thớ: thanh nằm ngang (ván cầu, tay vịn, cành cây) thì thớ chạy dọc thanh, không còn lốm đốm như thảm.
        /// Chỉ dùng cho lưới vẽ bằng shader PawAI/Scenery; tháp + sới dùng UV0 vào việc khác nên giữ W ≥ 0.
        /// </summary>
        public const float Grain = -1f;

        /// <summary>UV0 của gỗ nằm = 10 + hướng thanh (x, z). Thanh đứng: null (thớ dọc sẵn trong shader).</summary>
        private static Vector2? GrainUv(Vector3 dir)
        {
            float l = (float)Math.Sqrt(dir.X * dir.X + dir.Z * dir.Z);
            return l < 0.7f * dir.Length() || l < 1e-6f ? (Vector2?)null : new Vector2(10f + dir.X / l, 10f + dir.Z / l);
        }

        private static float Get(Vector3 v, int i) => i == 0 ? v.X : (i == 1 ? v.Y : v.Z);

        private static Vector3 Set(Vector3 v, int i, float x)
        {
            if (i == 0) v.X = x;
            else if (i == 1) v.Y = x;
            else v.Z = x;
            return v;
        }

        /// <summary>
        /// Ống cong theo đường `path` (thân cây, cành, cọng sậy, dây thừng): bán kính `radii[i]` ở từng điểm, `sides` cạnh.
        /// Khung xoay theo kiểu "chuyển song song" nên ống không bị xoắn. `paint(local, n)`: local.X = vòng quanh (0..1), local.Y = dọc ống (0..1).
        /// `capEnd` = bịt đầu cuối (ngọn cụt), `capStart` = bịt gốc. `shape(vòng 0..1, dọc 0..1)` = hệ số bán kính (múi rễ, u bướu). Trả về chỉ số đỉnh đầu tiên.
        /// </summary>
        public static int Tube(MeshData m, SceneryMat mat, IReadOnlyList<Vector3> path, IReadOnlyList<float> radii, int sides, PaintFn paint,
                               bool capStart = false, bool capEnd = true, float windBase = 0f, float windTip = 0f, Vector4 extra = default, Func<float, float, float> shape = null)
        {
            int n = path.Count;
            if (n < 2) return m.VertexCount;
            bool grain = extra.W == Grain;
            if (grain) extra.W = 0f;
            int start = m.VertexCount;
            // hướng tiếp tuyến + khung chuyển song song
            var tang = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                Vector3 d = i == 0 ? path[1] - path[0] : (i == n - 1 ? path[n - 1] - path[n - 2] : path[i + 1] - path[i - 1]);
                tang[i] = d.LengthSquared() > 1e-12f ? Vector3.Normalize(d) : Vector3.UnitY;
            }
            Vector3 up = Math.Abs(tang[0].Y) < 0.9f ? Vector3.UnitY : Vector3.UnitX;
            Vector3 nrm = Vector3.Normalize(Vector3.Cross(up, tang[0]));
            float total = 0f;
            var along = new float[n];
            for (int i = 1; i < n; i++) along[i] = total += Vector3.Distance(path[i], path[i - 1]);
            if (total < 1e-6f) total = 1f;
            for (int i = 0; i < n; i++)
            {
                if (i > 0)
                {
                    Vector3 axis = Vector3.Cross(tang[i - 1], tang[i]);
                    float s = axis.Length();
                    if (s > 1e-6f)
                    {
                        float ang = (float)Math.Atan2(s, Vector3.Dot(tang[i - 1], tang[i]));
                        nrm = Vector3.Transform(nrm, Quaternion.CreateFromAxisAngle(axis / s, ang));
                    }
                    nrm = Vector3.Normalize(nrm - tang[i] * Vector3.Dot(nrm, tang[i]));
                }
                Vector3 bin = Vector3.Cross(tang[i], nrm);
                float v = along[i] / total;
                Vector2? lying = grain ? GrainUv(tang[i]) : null;
                float wind = Lerp(windBase, windTip, v * v);
                for (int k = 0; k <= sides; k++)
                {
                    float a = k / (float)sides * 2f * Pi;
                    Vector3 dir = nrm * (float)Math.Cos(a) + bin * (float)Math.Sin(a);
                    Vector4 c = paint(new Vector3(k / (float)sides, v, 0f), dir);
                    c.W = wind;
                    m.AddVertex(path[i] + dir * (radii[i] * (shape != null ? shape(k / (float)sides, v) : 1f)), dir, c, lying ?? new Vector2(k / (float)sides, v), extra);
                }
            }
            int ring = sides + 1;
            for (int i = 0; i + 1 < n; i++)
            for (int k = 0; k < sides; k++)
            {
                int a = start + i * ring + k, b = a + 1, c = a + ring + 1, d = a + ring;
                // vòng quanh theo (nrm → bin), dọc theo tang: Cross(quanh, dọc) hướng ra ngoài
                m.AddQuad(mat, a, b, c, d);
            }
            if (capEnd) Cap(m, mat, path[n - 1], tang[n - 1], start + (n - 1) * ring, sides, paint, Lerp(windBase, windTip, 1f), true, extra);
            if (capStart) Cap(m, mat, path[0], -tang[0], start, sides, paint, windBase, false, extra);
            return start;
        }

        private static void Cap(MeshData m, SceneryMat mat, Vector3 center, Vector3 outward, int ringStart, int sides, PaintFn paint, float wind, bool end, Vector4 extra)
        {
            Vector4 c = paint(new Vector3(0.5f, end ? 1f : 0f, 1f), outward);
            c.W = wind;
            int ci = m.AddVertex(center, outward, c, default, extra);
            int first = m.VertexCount;
            for (int k = 0; k <= sides; k++)
            {
                Vector3 p = m.Pos[ringStart + k];
                Vector4 cc = m.Col[ringStart + k];
                m.AddVertex(p, outward, cc, m.Uv[ringStart + k], extra);
            }
            for (int k = 0; k < sides; k++)
            {
                int a = first + k, b = first + k + 1;
                if (end) m.AddTri(mat, ci, a, b);
                else m.AddTri(mat, ci, b, a);
            }
        }

        /// <summary>
        /// Khối xoay quanh trục đứng (chậu, cột tròn, mũ nấm, đèn lồng): `profile` = (bán kính, độ cao) từ dưới lên.
        /// Pháp tuyến tính theo đường viền nên mặt cong trông mượt.
        /// </summary>
        public static void Lathe(MeshData m, SceneryMat mat, Matrix4x4 xf, IReadOnlyList<Vector2> profile, int sides, PaintFn paint, Vector4 extra = default)
        {
            int n = profile.Count;
            if (n < 2) return;
            Matrix4x4 nm = MeshData.NormalMatrix(xf);
            int start = m.VertexCount;
            for (int i = 0; i < n; i++)
            {
                Vector2 prev = profile[Math.Max(0, i - 1)], next = profile[Math.Min(n - 1, i + 1)];
                Vector2 t = next - prev;
                var n2 = new Vector2(t.Y, -t.X);   // vuông góc với đường viền, hướng ra ngoài
                if (n2.LengthSquared() < 1e-10f) n2 = new Vector2(1f, 0f);
                n2 = Vector2.Normalize(n2);
                for (int k = 0; k <= sides; k++)
                {
                    float a = k / (float)sides * 2f * Pi;
                    float ca = (float)Math.Cos(a), sa = (float)Math.Sin(a);
                    var local = new Vector3(profile[i].X * ca, profile[i].Y, profile[i].X * sa);
                    var nl = Vector3.Normalize(new Vector3(n2.X * ca, n2.Y, n2.X * sa));
                    m.AddVertex(Vector3.Transform(local, xf), Vector3.Normalize(Vector3.TransformNormal(nl, nm)), paint(local, nl),
                                new Vector2(k / (float)sides, i / (float)(n - 1)), extra);
                }
            }
            int ring = sides + 1;
            for (int i = 0; i + 1 < n; i++)
            for (int k = 0; k < sides; k++)
            {
                int a = start + i * ring + k;
                m.AddQuad(mat, a, a + ring, a + ring + 1, a + 1);
            }
        }

        /// <summary>
        /// Cầu đa diện chia nhỏ (icosphere) rồi kéo theo `radii` (elip) và đẩy bề mặt theo `displace(hướng)` (đá sần, bụi cây).
        /// `subdiv` 0..3 (2 = 320 tam giác). `smooth` = pháp tuyến mượt (false = mặt phẳng từng tam giác, kiểu đá gồ ghề).
        /// </summary>
        public static void Ico(MeshData m, SceneryMat mat, Matrix4x4 xf, Vector3 radii, int subdiv, Func<Vector3, float> displace, PaintFn paint,
                               bool smooth = true, float flattenBottom = -2f, Vector4 extra = default)
        {
            IcoBase(subdiv, out List<Vector3> verts, out List<int> tris);
            var pos = new Vector3[verts.Count];
            for (int i = 0; i < verts.Count; i++)
            {
                Vector3 d = verts[i];
                float k = displace != null ? displace(d) : 1f;
                Vector3 p = new Vector3(d.X * radii.X, d.Y * radii.Y, d.Z * radii.Z) * k;
                if (p.Y < flattenBottom * radii.Y) p.Y = flattenBottom * radii.Y + (p.Y - flattenBottom * radii.Y) * 0.15f;
                pos[i] = p;
            }
            var local = new MeshData();
            if (smooth)
            {
                for (int i = 0; i < pos.Length; i++) local.AddVertex(pos[i], verts[i], Vector4.One, default, extra);
                for (int i = 0; i < tris.Count; i += 3) local.AddTri(mat, tris[i], tris[i + 1], tris[i + 2]);
                local.RecalculateNormals(false);
            }
            else
            {
                for (int i = 0; i < tris.Count; i += 3)
                {
                    Vector3 a = pos[tris[i]], b = pos[tris[i + 1]], c = pos[tris[i + 2]];
                    Vector3 fn = Vector3.Normalize(Vector3.Cross(b - a, c - a));
                    int ia = local.AddVertex(a, fn, Vector4.One, default, extra);
                    int ib = local.AddVertex(b, fn, Vector4.One, default, extra);
                    int ic = local.AddVertex(c, fn, Vector4.One, default, extra);
                    local.AddTri(mat, ia, ib, ic);
                }
            }
            for (int i = 0; i < local.VertexCount; i++) local.Col[i] = paint(local.Pos[i], local.Nrm[i]);
            m.Append(local, xf);
        }

        private static readonly Dictionary<int, KeyValuePair<List<Vector3>, List<int>>> GeoCache = new Dictionary<int, KeyValuePair<List<Vector3>, List<int>>>();

        /// <summary>Mặt cầu đơn vị chia đều: mỗi cạnh khối 20 mặt chia `f` khúc (20·f² tam giác, 10·f² + 2 đỉnh) — chọn được số mặt mịn hơn icosphere (chỉ nhân 4).</summary>
        public static void GeodesicBase(int f, out List<Vector3> verts, out List<int> tris)
        {
            lock (GeoCache)
            {
                if (GeoCache.TryGetValue(f, out KeyValuePair<List<Vector3>, List<int>> hit))
                {
                    verts = hit.Key;
                    tris = hit.Value;
                    return;
                }
            }
            IcoBase(0, out List<Vector3> bv, out List<int> bt);
            var v = new List<Vector3>();
            var t = new List<int>();
            var at = new Dictionary<(int, int, int), int>();
            int Add(Vector3 p)
            {
                p = Vector3.Normalize(p);
                var key = ((int)Math.Round(p.X * 4096f), (int)Math.Round(p.Y * 4096f), (int)Math.Round(p.Z * 4096f));
                if (at.TryGetValue(key, out int i)) return i;
                v.Add(p);
                at[key] = v.Count - 1;
                return v.Count - 1;
            }
            for (int k = 0; k < bt.Count; k += 3)
            {
                Vector3 a = bv[bt[k]], b = bv[bt[k + 1]], c = bv[bt[k + 2]];
                int P(int i, int j) => Add(a + (b - a) * (i / (float)f) + (c - a) * (j / (float)f));
                for (int i = 0; i < f; i++)
                    for (int j = 0; j < f - i; j++)
                    {
                        t.Add(P(i, j)); t.Add(P(i + 1, j)); t.Add(P(i, j + 1));
                        if (i + j < f - 1) { t.Add(P(i + 1, j)); t.Add(P(i + 1, j + 1)); t.Add(P(i, j + 1)); }
                    }
            }
            verts = v;
            tris = t;
            lock (GeoCache) GeoCache[f] = new KeyValuePair<List<Vector3>, List<int>>(v, t);
        }

        private static readonly Dictionary<int, KeyValuePair<List<Vector3>, List<int>>> IcoCache = new Dictionary<int, KeyValuePair<List<Vector3>, List<int>>>();

        /// <summary>Icosphere đơn vị (đã chia `subdiv` lần), tam giác theo quy ước mặt ngoài.</summary>
        public static void IcoBase(int subdiv, out List<Vector3> verts, out List<int> tris)
        {
            lock (IcoCache)
            {
                if (IcoCache.TryGetValue(subdiv, out KeyValuePair<List<Vector3>, List<int>> hit))
                {
                    verts = hit.Key;
                    tris = hit.Value;
                    return;
                }
            }
            float t = (1f + (float)Math.Sqrt(5.0)) / 2f;
            var v = new List<Vector3>
            {
                new Vector3(-1, t, 0), new Vector3(1, t, 0), new Vector3(-1, -t, 0), new Vector3(1, -t, 0),
                new Vector3(0, -1, t), new Vector3(0, 1, t), new Vector3(0, -1, -t), new Vector3(0, 1, -t),
                new Vector3(t, 0, -1), new Vector3(t, 0, 1), new Vector3(-t, 0, -1), new Vector3(-t, 0, 1),
            };
            for (int i = 0; i < v.Count; i++) v[i] = Vector3.Normalize(v[i]);
            var f = new List<int>
            {
                0, 11, 5, 0, 5, 1, 0, 1, 7, 0, 7, 10, 0, 10, 11, 1, 5, 9, 5, 11, 4, 11, 10, 2, 10, 7, 6, 7, 1, 8,
                3, 9, 4, 3, 4, 2, 3, 2, 6, 3, 6, 8, 3, 8, 9, 4, 9, 5, 2, 4, 11, 6, 2, 10, 8, 6, 7, 9, 8, 1,
            };
            for (int s = 0; s < subdiv; s++)
            {
                var mid = new Dictionary<long, int>();
                int Mid(int a, int b)
                {
                    long key = a < b ? ((long)a << 32) | (uint)b : ((long)b << 32) | (uint)a;
                    if (mid.TryGetValue(key, out int idx)) return idx;
                    v.Add(Vector3.Normalize((v[a] + v[b]) * 0.5f));
                    mid[key] = v.Count - 1;
                    return v.Count - 1;
                }
                var nf = new List<int>();
                for (int i = 0; i < f.Count; i += 3)
                {
                    int a = f[i], b = f[i + 1], c = f[i + 2];
                    int ab = Mid(a, b), bc = Mid(b, c), ca = Mid(c, a);
                    nf.AddRange(new[] { a, ab, ca, b, bc, ab, c, ca, bc, ab, bc, ca });
                }
                f = nf;
            }
            // đảm bảo mặt ngoài theo quy ước Cross(b − a, c − a) hướng ra ngoài
            for (int i = 0; i < f.Count; i += 3)
            {
                Vector3 a = v[f[i]], b = v[f[i + 1]], c = v[f[i + 2]];
                if (Vector3.Dot(Vector3.Cross(b - a, c - a), a + b + c) < 0f)
                {
                    int tmp = f[i + 1];
                    f[i + 1] = f[i + 2];
                    f[i + 2] = tmp;
                }
            }
            verts = v;
            tris = f;
            lock (IcoCache) IcoCache[subdiv] = new KeyValuePair<List<Vector3>, List<int>>(v, f);
        }

        /// <summary>
        /// Thẻ lá / hoa (1 tứ giác 2 mặt, shader tắt cull): tâm `c`, 2 nửa cạnh `right`, `up`, ô ảnh `uvMin..uvMax`.
        /// Pháp tuyến bẻ ra ngoài theo `normal` (hướng từ tâm tán cây) để cả tán sáng mềm như 1 khối. A = độ lay gió.
        /// </summary>
        public static void Card(MeshData m, SceneryMat mat, Vector3 c, Vector3 right, Vector3 up, Vector2 uvMin, Vector2 uvMax,
                                Vector4 color, Vector3 normal, float windBottom, float windTop, Vector4? colorTop = null)
        {
            Vector4 cb = Pal.WithA(color, windBottom), ct = Pal.WithA(colorTop ?? color, windTop);
            int a = m.AddVertex(c - right - up, normal, cb, new Vector2(uvMin.X, uvMin.Y));
            int b = m.AddVertex(c - right + up, normal, ct, new Vector2(uvMin.X, uvMax.Y));
            int cc = m.AddVertex(c + right + up, normal, ct, new Vector2(uvMax.X, uvMax.Y));
            int d = m.AddVertex(c + right - up, normal, cb, new Vector2(uvMax.X, uvMin.Y));
            m.AddQuad(mat, a, b, cc, d);
        }

        /// <summary>Đĩa tròn nằm ngang (mặt trên nhìn lên): lá súng, nắp, đế.</summary>
        public static void Disc(MeshData m, SceneryMat mat, Matrix4x4 xf, float radius, int sides, PaintFn paint, float notch = 0f)
        {
            Matrix4x4 nm = MeshData.NormalMatrix(xf);
            Vector3 up = Vector3.Normalize(Vector3.TransformNormal(Vector3.UnitY, nm));
            int ci = m.AddVertex(Vector3.Transform(Vector3.Zero, xf), up, paint(Vector3.Zero, Vector3.UnitY));
            int first = m.VertexCount;
            for (int k = 0; k <= sides; k++)
            {
                float a = notch + k / (float)sides * (2f * Pi - 2f * notch);
                var p = new Vector3((float)Math.Cos(a) * radius, 0f, (float)Math.Sin(a) * radius);
                m.AddVertex(Vector3.Transform(p, xf), up, paint(p, Vector3.UnitY));
            }
            for (int k = 0; k < sides; k++) m.AddTri(mat, ci, first + k + 1, first + k);
        }
    }
}
