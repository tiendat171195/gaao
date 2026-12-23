using System;
using System.Collections.Generic;
using System.Numerics;

namespace PawAI.Garden.Scenery
{
    /// <summary>
    /// Ảnh vòng cảnh quanh mặt ao (C# thuần, tất định): đứng giữa ao nhìn quanh 360 độ, ghi màu cây, hoa, bờ cỏ, đồi xa vào 1 ảnh nhỏ (ngang = hướng, dọc = tan góc ngước).
    /// PawAI/Water soi ảnh này theo tia phản chiếu (_RingTex + _RingAt) nên bóng cây, dải hoa bên kia bờ nằm đúng chỗ, rung theo gợn nước, thay cho 1 màu trời đều.
    /// Nửa dưới ảnh = màu + độ phủ (A, nhạt dần theo khoảng cách như sương nên bóng tan vào màu chân trời); nửa trên = khoảng cách từ tâm ao tới cây ở hướng đó,
    /// để shader dò đúng chỗ tia phản chiếu chạm cây (cây sát bờ và cây cách 25 m đều soi ngay dưới gốc). Rẻ: ghi 1 lần lúc dựng cảnh, lúc vẽ chỉ đọc ảnh, không cần camera phụ.
    /// </summary>
    public sealed class WaterMirror
    {
        public const int Wide = 256, High = 64;

        /// <summary>tan góc ngước ở mép trên ảnh (cây sát bờ cao nhất cũng nằm gọn).</summary>
        public const float Top = 1.6f;

        /// <summary>Khoảng cách (m) ứng với màu trắng ở nửa trên ảnh; shader đọc cùng số này (RING_FAR).</summary>
        public const float Far = 64f;

        private const int Fine = 2, W = Wide * Fine, H = High * Fine;   // ghi to gấp đôi rồi thu nhỏ cho mép mịn
        private const float TwoPi = 6.2831853f;

        public readonly Vector2 Center;
        public readonly float Level, Near, Reach, TopTan, Haze;

        private readonly float[] _dist = new float[W * H];
        private readonly Vector3[] _col = new Vector3[W * H];
        private uint _roll = 0x9E3779B9;

        /// <param name="near">Bỏ những gì gần tâm hơn chừng này (sen, cầu ao nằm trong ao).</param>
        /// <param name="reach">Bỏ những gì xa hơn chừng này.</param>
        /// <param name="top">tan góc ngước ở mép trên ảnh: hồ rộng, cảnh ở xa thì hạ xuống cho nét (báo cho shader qua _RingAt.w).</param>
        /// <param name="haze">Quãng (m) để bóng nhạt đi 1/e vì sương: hồ rộng nhìn từ trên cao thì trong hơn.</param>
        public WaterMirror(Vector2 center, float level, float near, float reach, float top = Top, float haze = 70f)
        {
            TopTan = top;
            Haze = haze;
            Center = center;
            Level = level;
            Near = near;
            Reach = reach;
            for (int i = 0; i < _dist.Length; i++) _dist[i] = float.MaxValue;
        }

        private float Roll()
        {
            _roll ^= _roll << 13;
            _roll ^= _roll >> 17;
            _roll ^= _roll << 5;
            return (_roll & 0xFFFFFF) / 16777216f;
        }

        /// <summary>Lưới có nằm trong tầm soi không (theo vài đỉnh thưa).</summary>
        private bool InReach(List<Vector3> pos)
        {
            for (int i = 0; i < pos.Count; i += Math.Max(1, pos.Count / 64))
                if (new Vector2(pos[i].X - Center.X, pos[i].Z - Center.Y).Length() < Reach + 8f) return true;
            return false;
        }

        /// <summary>Ghi 1 lưới của cảnh (nước, trời, đồ phát sáng thì bỏ qua). `ground` = màu của mặt đất tại 1 chỗ.</summary>
        public void Add(MeshData m, Func<float, float, Vector3> ground = null)
        {
            if (m == null || m.IsEmpty || !InReach(m.Pos)) return;
            for (int k = 0; k < m.Tris.Length; k++)
            {
                var mat = (SceneryMat)k;
                if (mat == SceneryMat.Water || mat == SceneryMat.Sky || mat == SceneryMat.Glow) continue;
                bool leaf = mat == SceneryMat.Foliage || mat == SceneryMat.Wild;
                List<int> t = m.Tris[k];
                for (int i = 0; i + 2 < t.Count; i += 3)
                {
                    int a = t[i], b = t[i + 1], c = t[i + 2];
                    Vector4 v = (m.Col[a] + m.Col[b] + m.Col[c]) / 3f;
                    var col = new Vector3(v.X, v.Y, v.Z);
                    float cover = 1f;
                    if (leaf)
                    {
                        Vector4 tint = LeafTints.At(mat, (m.Uv[a] + m.Uv[b] + m.Uv[c]) / 3f);
                        col *= new Vector3(tint.X, tint.Y, tint.Z);
                        cover = tint.W;
                    }
                    else if (mat == SceneryMat.Terrain && ground != null)
                    {
                        Vector3 g = (m.Pos[a] + m.Pos[b] + m.Pos[c]) / 3f;
                        col = ground(g.X, g.Z);
                    }
                    float up = m.Nrm.Count > c ? (m.Nrm[a].Y + m.Nrm[b].Y + m.Nrm[c].Y) / 3f : 0.5f;
                    Triangle(m.Pos[a], m.Pos[b], m.Pos[c], col * (0.72f + 0.28f * up), cover);
                }
            }
        }

        /// <summary>Ghi 1 khúc cỏ.</summary>
        public void Add(BladeMesh m)
        {
            if (m == null || m.IsEmpty || !InReach(m.Pos)) return;
            for (int i = 0; i + 2 < m.Tris.Count; i += 3)
            {
                uint c = m.Col[m.Tris[i + 2]];
                Triangle(m.Pos[m.Tris[i]], m.Pos[m.Tris[i + 1]], m.Pos[m.Tris[i + 2]], new Vector3(c & 255, (c >> 8) & 255, (c >> 16) & 255) / 255f, 1f);
            }
        }

        private Vector3 See(Vector3 p)
        {
            float x = p.X - Center.X, z = p.Z - Center.Y, d = (float)Math.Sqrt(x * x + z * z);
            float u = (float)Math.Atan2(z, x) / TwoPi;
            return new Vector3((u < 0f ? u + 1f : u) * W, (p.Y - Level) / Math.Max(d, 0.01f) / TopTan * H, d);
        }

        private void Triangle(Vector3 pa, Vector3 pb, Vector3 pc, Vector3 col, float cover)
        {
            if (cover < 0.03f) return;
            Vector3 a = See(pa), b = See(pb), c = See(pc);
            float dist = (a.Z + b.Z + c.Z) / 3f;
            if (a.Z < Near || b.Z < Near || c.Z < Near || dist > Reach) return;
            // tam giác vắt qua mép nối của vòng tròn: dời về cùng 1 phía
            if (b.X - a.X > W * 0.5f) b.X -= W; else if (a.X - b.X > W * 0.5f) b.X += W;
            if (c.X - a.X > W * 0.5f) c.X -= W; else if (a.X - c.X > W * 0.5f) c.X += W;
            float area = (b.X - a.X) * (c.Y - a.Y) - (b.Y - a.Y) * (c.X - a.X);
            float size = Math.Abs(area) * 0.5f;
            if (size < 1e-6f) return;
            int x0 = (int)Math.Ceiling(Math.Min(a.X, Math.Min(b.X, c.X)) - 0.5f), x1 = (int)Math.Floor(Math.Max(a.X, Math.Max(b.X, c.X)) - 0.5f);
            int y0 = Math.Max(0, (int)Math.Ceiling(Math.Min(a.Y, Math.Min(b.Y, c.Y)) - 0.5f)), y1 = Math.Min(H - 1, (int)Math.Floor(Math.Max(a.Y, Math.Max(b.Y, c.Y)) - 0.5f));
            bool hit = false;
            float inv = 1f / area;
            for (int y = y0; y <= y1; y++)
                for (int x = x0; x <= x1; x++)
                {
                    float px = x + 0.5f, py = y + 0.5f;
                    float w0 = ((b.X - px) * (c.Y - py) - (b.Y - py) * (c.X - px)) * inv, w1 = ((c.X - px) * (a.Y - py) - (c.Y - py) * (a.X - px)) * inv;
                    if (w0 < 0f || w1 < 0f || w0 + w1 > 1f) continue;
                    hit = true;
                    if (cover >= 0.97f || Roll() < cover) Put(x, y, dist, col);
                }
            if (hit) return;
            // nhỏ hơn 1 điểm ảnh: ghi theo xác suất bằng diện tích
            if (Roll() < size * cover) Put((int)Math.Floor((a.X + b.X + c.X) / 3f), (int)Math.Floor((a.Y + b.Y + c.Y) / 3f), dist, col);
        }

        private void Put(int x, int y, float dist, Vector3 col)
        {
            if (y < 0 || y >= H) return;
            x %= W;
            int i = y * W + (x < 0 ? x + W : x);
            if (dist >= _dist[i]) return;
            _dist[i] = dist;
            _col[i] = col;
        }

        /// <summary>Phần còn thấy qua sương ở khoảng cách `d` (m).</summary>
        private float Clear(float d) => (float)Math.Exp(-Math.Max(0f, d - 10f) / Haze);

        /// <summary>Thu nhỏ thành ảnh cao gấp đôi <see cref="High"/>: nửa dưới RGB (sRGB) = màu, A = độ phủ × phần thấy qua sương; nửa trên = khoảng cách / Far (cũng mã sRGB).
        /// Chỗ trống lấy màu, khoảng cách của ô ngay dưới để lọc ảnh không lem đen, tia lướt qua ngọn cây vẫn so với đúng cây đó.</summary>
        public TexData Bake(string name)
        {
            var rgb = new Vector3[Wide * High];
            var a = new float[Wide * High];
            var near = new float[Wide * High];
            for (int y = 0; y < High; y++)
                for (int x = 0; x < Wide; x++)
                {
                    Vector3 sum = Vector3.Zero;
                    float n = 0f, clear = 0f, first = float.MaxValue;
                    for (int j = 0; j < Fine; j++)
                        for (int i = 0; i < Fine; i++)
                        {
                            int k = (y * Fine + j) * W + x * Fine + i;
                            if (_dist[k] >= float.MaxValue) continue;
                            sum += _col[k];
                            clear += Clear(_dist[k]);
                            first = Math.Min(first, _dist[k]);
                            n++;
                        }
                    int o = y * Wide + x;
                    if (n > 0f) rgb[o] = sum / n;
                    a[o] = clear / (Fine * Fine);
                    near[o] = first;
                }
            for (int x = 0; x < Wide; x++)   // lấp lỗ li ti giữa tán lá + kéo màu lên khoảng trời phía trên
                for (int y = 1; y < High; y++)
                    if (a[y * Wide + x] <= 0f)
                    {
                        rgb[y * Wide + x] = rgb[(y - 1) * Wide + x];
                        near[y * Wide + x] = near[(y - 1) * Wide + x];
                    }
            // khoảng cách: lấy vật gần nhất trong 3 × 3 ô, lỗ hở giữa tán lá không làm tia nhảy ra đồi xa phía sau
            var calm = new float[Wide * High];
            for (int y = 0; y < High; y++)
                for (int x = 0; x < Wide; x++)
                {
                    float m = float.MaxValue;
                    for (int j = Math.Max(0, y - 1); j <= Math.Min(High - 1, y + 1); j++)
                        for (int i = -1; i <= 1; i++) m = Math.Min(m, near[j * Wide + (x + i + Wide) % Wide]);
                    calm[y * Wide + x] = Math.Min(m, Far);
                }
            var d = new TexData(name, Wide, High * 2);
            for (int y = 0; y < High; y++)
                for (int x = 0; x < Wide; x++)
                {
                    int o = y * Wide + x;
                    float top = Math.Min(1f, (High - 1 - y) / 4f);   // mép trên luôn trống: tia ngước cao hơn ảnh thì soi trời
                    d.Rgba[o * 4] = Srgb(rgb[o].X);
                    d.Rgba[o * 4 + 1] = Srgb(rgb[o].Y);
                    d.Rgba[o * 4 + 2] = Srgb(rgb[o].Z);
                    d.Rgba[o * 4 + 3] = (byte)Math.Round(255f * Math.Min(1f, a[o] * top));
                    int far = (o + Wide * High) * 4;
                    d.Rgba[far] = d.Rgba[far + 1] = d.Rgba[far + 2] = Srgb(calm[o] / Far);
                    d.Rgba[far + 3] = 255;
                }
            return d;
        }

        private static byte Srgb(float v)
        {
            v = Math.Max(0f, Math.Min(1f, v));
            return (byte)Math.Round(255.0 * (v <= 0.0031308f ? v * 12.92 : 1.055 * Math.Pow(v, 1.0 / 2.4) - 0.055));
        }
    }
}
