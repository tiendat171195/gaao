using System;
using System.Collections.Generic;
using UnityEngine;

namespace FxRender
{
    /// <summary>
    /// Tô mesh của GlowFx giống GPU: chiếu phối cảnh, nội suy đúng phối cảnh, thử độ sâu với nền (ZTest LEqual, không ghi sâu),
    /// màu theo đúng shader GlowAdd (lõi nóng → trắng, premultiplied One OneMinusSrcAlpha), vẽ theo thứ tự tam giác.
    /// Nền: mặt đất + 2 khối giả (mèo kem, quái tím) để thấy hiệu ứng đè lên cái gì. Sau đó Bloom giả + tone map Neutral.
    /// </summary>
    public sealed class Renderer
    {
        public readonly int W, H;
        public readonly float[] R, G, B, Depth;
        private readonly int _ss;
        private Vector3 _eye, _right, _up, _fwd;
        private float _tanHalf, _aspect;

        public struct Blob { public Vector3 C, Rad; public Color Col; }
        public readonly List<Blob> Blobs = new List<Blob>();
        public Color Ground = new Color(0.16f, 0.2f, 0.13f);

        public Renderer(int w, int h, int supersample = 2)
        {
            _ss = supersample;
            W = w * supersample;
            H = h * supersample;
            R = new float[W * H]; G = new float[W * H]; B = new float[W * H]; Depth = new float[W * H];
        }

        public void SetCamera(Transform t, float fovDeg)
        {
            _eye = t.position; _right = t.right; _up = t.up; _fwd = t.forward;
            _tanHalf = MathF.Tan(fovDeg * Mathf.Deg2Rad * 0.5f);
            _aspect = W / (float)H;
        }

        // ------------------------------------------------------------------ nền

        /// <summary>Nền dựng sẵn (Blender): float32 RGB tuyến tính + độ sâu theo trục nhìn, w × h, dòng trên cùng trước.</summary>
        public void LoadBackdrop(string path)
        {
            int w = W / _ss, h = H / _ss;
            var f = new float[w * h * 4];
            Buffer.BlockCopy(System.IO.File.ReadAllBytes(path), 0, f, 0, f.Length * 4);
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    int s = (y / _ss * w + x / _ss) * 4, i = y * W + x;
                    R[i] = f[s]; G[i] = f[s + 1]; B[i] = f[s + 2]; Depth[i] = f[s + 3];
                }
        }

        public void DrawBackdrop()
        {
            var sun = new Vector3(-0.4f, 0.85f, -0.35f).normalized;
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    float sx = ((x + 0.5f) / W * 2f - 1f) * _tanHalf * _aspect, sy = (1f - (y + 0.5f) / H * 2f) * _tanHalf;
                    Vector3 dir = (_fwd + _right * sx + _up * sy).normalized;
                    float best = 1e9f;
                    Color c = new Color(0.25f, 0.32f, 0.42f);   // trời
                    if (dir.y < -1e-4f)
                    {
                        float t = -_eye.y / dir.y;
                        Vector3 p = _eye + dir * t;
                        float checker = ((Mathf.FloorToInt(p.x * 1f) + Mathf.FloorToInt(p.z * 1f)) & 1) == 0 ? 1f : 0.9f;
                        float n = 0.92f + 0.08f * MathF.Sin(p.x * 7.3f) * MathF.Sin(p.z * 6.1f);
                        c = Ground * (checker * n);
                        best = t;
                    }
                    foreach (Blob b in Blobs)
                    {
                        // tia chạm ellipsoid: đổi về hình cầu đơn vị
                        Vector3 o = Div(_eye - b.C, b.Rad), d = Div(dir, b.Rad);
                        float A = Vector3.Dot(d, d), Bq = 2f * Vector3.Dot(o, d), C = Vector3.Dot(o, o) - 1f;
                        float disc = Bq * Bq - 4f * A * C;
                        if (disc < 0f) continue;
                        float t = (-Bq - MathF.Sqrt(disc)) / (2f * A);
                        if (t <= 0f || t >= best) continue;
                        Vector3 hit = o + d * t, nrm = Div(hit, b.Rad).normalized;
                        float lam = MathF.Max(0f, Vector3.Dot(nrm, sun)) * 0.75f + 0.3f;
                        c = b.Col * lam;
                        best = t;
                    }
                    int i = y * W + x;
                    R[i] = c.r; G[i] = c.g; B[i] = c.b;
                    Depth[i] = best * Vector3.Dot(dir, _fwd);   // độ sâu theo trục nhìn
                }
        }

        private static Vector3 Div(Vector3 a, Vector3 b) => new Vector3(a.x / b.x, a.y / b.y, a.z / b.z);

        // ------------------------------------------------------------------ mesh hiệu ứng

        private struct V { public float X, Y, Z, IW; public float U, Vv, Op; public Color C; }

        public void DrawMesh(Mesh m, Atlas tex)
        {
            var vs = new V[m.Verts.Count];
            for (int i = 0; i < vs.Length; i++)
            {
                Vector3 p = m.Verts[i] - _eye;
                float z = Vector3.Dot(p, _fwd);
                var v = new V { Z = z, U = m.Uv0[i].x, Vv = m.Uv0[i].y, Op = m.Uv1[i].x, C = m.Cols[i] };
                if (z > 0.05f)
                {
                    v.IW = 1f / z;
                    float sx = Vector3.Dot(p, _right) / (z * _tanHalf * _aspect), sy = Vector3.Dot(p, _up) / (z * _tanHalf);
                    v.X = (sx * 0.5f + 0.5f) * W;
                    v.Y = (0.5f - sy * 0.5f) * H;
                }
                vs[i] = v;
            }
            for (int t = 0; t + 2 < m.Tris.Count; t += 3)
            {
                V a = vs[m.Tris[t]], b = vs[m.Tris[t + 1]], c = vs[m.Tris[t + 2]];
                if (a.Z <= 0.05f || b.Z <= 0.05f || c.Z <= 0.05f) continue;   // bỏ tam giác cắt mặt phẳng gần (tấm tối phủ camera vẫn trong)
                Tri(a, b, c, tex);
            }
        }

        private void Tri(in V a, in V b, in V c, Atlas tex)
        {
            float area = (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);
            if (MathF.Abs(area) < 1e-6f) return;
            int x0 = Math.Max(0, (int)MathF.Floor(MathF.Min(a.X, MathF.Min(b.X, c.X)))), x1 = Math.Min(W - 1, (int)MathF.Ceiling(MathF.Max(a.X, MathF.Max(b.X, c.X))));
            int y0 = Math.Max(0, (int)MathF.Floor(MathF.Min(a.Y, MathF.Min(b.Y, c.Y)))), y1 = Math.Min(H - 1, (int)MathF.Ceiling(MathF.Max(a.Y, MathF.Max(b.Y, c.Y))));
            if (x0 > x1 || y0 > y1) return;
            float inv = 1f / area;
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    float w0 = ((b.X - px) * (c.Y - py) - (b.Y - py) * (c.X - px)) * inv;
                    float w1 = ((c.X - px) * (a.Y - py) - (c.Y - py) * (a.X - px)) * inv;
                    float w2 = 1f - w0 - w1;
                    if (w0 < 0f || w1 < 0f || w2 < 0f) continue;
                    float iw = w0 * a.IW + w1 * b.IW + w2 * c.IW;
                    float z = 1f / iw;
                    int i = y * W + x;
                    if (z > Depth[i]) continue;   // ZTest LEqual
                    float k0 = w0 * a.IW * z, k1 = w1 * b.IW * z, k2 = w2 * c.IW * z;
                    float u = k0 * a.U + k1 * b.U + k2 * c.U, v = k0 * a.Vv + k1 * b.Vv + k2 * c.Vv;
                    float op = Math.Clamp(k0 * a.Op + k1 * b.Op + k2 * c.Op, 0f, 1f);
                    float cr = k0 * a.C.r + k1 * b.C.r + k2 * c.C.r, cg = k0 * a.C.g + k1 * b.C.g + k2 * c.C.g, cb = k0 * a.C.b + k1 * b.C.b + k2 * c.C.b;
                    float ca = Math.Clamp(k0 * a.C.a + k1 * b.C.a + k2 * c.C.a, 0f, 1f);
                    tex.Sample(u, v, out float ta, out float tr);
                    float mm = ta * ca;
                    if (mm <= 0f) continue;
                    float peak = MathF.Max(cr, MathF.Max(cg, cb)) * 1.1f, hk = Math.Clamp(tr * 1f, 0f, 1f);   // _Hot = 1
                    cr += (peak - cr) * hk; cg += (peak - cg) * hk; cb += (peak - cb) * hk;
                    float sa = mm * op;
                    R[i] = cr * mm + R[i] * (1f - sa);
                    G[i] = cg * mm + G[i] * (1f - sa);
                    B[i] = cb * mm + B[i] * (1f - sa);
                }
        }

        // ------------------------------------------------------------------ hậu kỳ

        /// <summary>Bloom giả (ngưỡng 1,05, cường độ 0,6 như màn Săn, 3 tầng mờ) + tone map Neutral (Png.Write đổi gamma), thu nhỏ siêu mẫu → ảnh cuối.</summary>
        public (float r, float g, float b)[] Finish(float bloom = 0.6f, bool tone = true)
        {
            int w = W / _ss, h = H / _ss;
            var r = new float[w * h]; var g = new float[w * h]; var b = new float[w * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    float sr = 0, sg = 0, sb = 0;
                    for (int j = 0; j < _ss; j++)
                        for (int i = 0; i < _ss; i++)
                        {
                            int k = (y * _ss + j) * W + x * _ss + i;
                            sr += R[k]; sg += G[k]; sb += B[k];
                        }
                    float n = _ss * _ss;
                    int o = y * w + x;
                    r[o] = sr / n; g[o] = sg / n; b[o] = sb / n;
                }
            var br = new float[w * h]; var bg = new float[w * h]; var bb = new float[w * h];
            for (int i = 0; i < br.Length; i++)
            {
                float l = MathF.Max(r[i], MathF.Max(g[i], b[i]));
                float k = l > 1.05f ? (l - 1.05f) / MathF.Max(l, 1e-4f) : 0f;
                br[i] = r[i] * k; bg[i] = g[i] * k; bb[i] = b[i] * k;
            }
            var acc = new float[3][] { new float[w * h], new float[w * h], new float[w * h] };
            foreach (int rad in new[] { 3, 9, 22 })
            {
                float[] cr = Blur(br, w, h, rad), cg = Blur(bg, w, h, rad), cb = Blur(bb, w, h, rad);
                for (int i = 0; i < acc[0].Length; i++) { acc[0][i] += cr[i]; acc[1][i] += cg[i]; acc[2][i] += cb[i]; }
            }
            var px = new (float, float, float)[w * h];
            for (int i = 0; i < px.Length; i++)
                px[i] = !tone ? (MathF.Min(1f, r[i] + acc[0][i] * bloom / 3f), MathF.Min(1f, g[i] + acc[1][i] * bloom / 3f), MathF.Min(1f, b[i] + acc[2][i] * bloom / 3f)) : (Tone(r[i] + acc[0][i] * bloom / 3f), Tone(g[i] + acc[1][i] * bloom / 3f), Tone(b[i] + acc[2][i] * bloom / 3f));   // Png.Write tự đổi gamma
            return px;
        }

        private static float[] Blur(float[] s, int w, int h, int rad)
        {
            var tmp = new float[s.Length]; var o = new float[s.Length];
            for (int pass = 0; pass < 2; pass++)   // 2 lượt hộp ~ Gauss
            {
                float[] src = pass == 0 ? s : o;
                for (int y = 0; y < h; y++)
                {
                    float sum = 0; int cnt = 0;
                    for (int x = -rad; x < w; x++)
                    {
                        int add = x + rad, rem = x - rad - 1;
                        if (add < w) { sum += src[y * w + add]; cnt++; }
                        if (rem >= 0) { sum -= src[y * w + rem]; cnt--; }
                        if (x >= 0) tmp[y * w + x] = sum / Math.Max(1, cnt);
                    }
                }
                for (int x = 0; x < w; x++)
                {
                    float sum = 0; int cnt = 0;
                    for (int y = -rad; y < h; y++)
                    {
                        int add = y + rad, rem = y - rad - 1;
                        if (add < h) { sum += tmp[add * w + x]; cnt++; }
                        if (rem >= 0) { sum -= tmp[rem * w + x]; cnt--; }
                        if (y >= 0) o[y * w + x] = sum / Math.Max(1, cnt);
                    }
                }
            }
            return o;
        }

        /// <summary>Tone map "Neutral" của URP (đúng chế độ màn Săn dùng, GardenScene) + postExposure 0,1.</summary>
        private static float Tone(float x)
        {
            x *= MathF.Pow(2f, 0.1f);
            const float whiteLevel = 5.3f, whiteClip = 1f;
            float ws = 1f / Curve(whiteLevel);
            return Math.Clamp(Curve(x * ws) * ws / whiteClip, 0f, 1f);
        }

        private static float Curve(float x)
        {
            const float a = 0.2f, b = 0.29f, c = 0.24f, d = 0.272f, e = 0.02f, f = 0.3f;
            return (x * (a * x + c * b) + d * e) / (x * (a * x + b) + d * f) - e / f;
        }
    }

    /// <summary>Texture đúng của GlowFx (lấy từ Material sau khi GlowFx tự dựng), đọc song tuyến.</summary>
    public sealed class Atlas
    {
        private readonly int _w, _h;
        private readonly float[] _a, _r;

        public Atlas(Texture2D t)
        {
            _w = t.width; _h = t.height;
            _a = new float[_w * _h]; _r = new float[_w * _h];
            for (int i = 0; i < _a.Length; i++) { _a[i] = t.Pixels[i].a / 255f; _r[i] = t.Pixels[i].r / 255f; }
        }

        public void Sample(float u, float v, out float a, out float r)
        {
            float x = Math.Clamp(u * _w - 0.5f, 0f, _w - 1.001f), y = Math.Clamp(v * _h - 0.5f, 0f, _h - 1.001f);
            int x0 = (int)x, y0 = (int)y;
            float fx = x - x0, fy = y - y0;
            int i = y0 * _w + x0;
            a = Lerp2(_a[i], _a[i + 1], _a[i + _w], _a[i + _w + 1], fx, fy);
            r = Lerp2(_r[i], _r[i + 1], _r[i + _w], _r[i + _w + 1], fx, fy);
        }

        private static float Lerp2(float a, float b, float c, float d, float fx, float fy) =>
            (a + (b - a) * fx) * (1 - fy) + (c + (d - c) * fx) * fy;
    }
}
