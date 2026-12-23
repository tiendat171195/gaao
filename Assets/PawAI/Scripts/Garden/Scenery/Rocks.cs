using System;
using System.Collections.Generic;
using System.Numerics;
using Noise3 = PawAI.Pet.Noise;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    /// <summary>Đá tảng, đá cuội có rêu (bờ hồ, thác, lòng suối, chân dốc) + đá lát lối đi. Dựng bằng code, C# thuần.</summary>
    public static class RockGen
    {
        public static readonly Vector4 StoneLight = Pal.Hex("#9A958A"), StoneDark = Pal.Hex("#68645C"), Moss = Pal.Hex("#5F7F34");

        // đá thật lẫn vài tông: xám ấm, nâu xám, xám xanh, be nhạt
        private static readonly Vector4[] Stones = { Pal.Hex("#9B9384"), Pal.Hex("#827867"), Pal.Hex("#83878A"), Pal.Hex("#A89C86"), Pal.Hex("#8B857B") };
        private static readonly Vector4 Lichen = Pal.Hex("#BDB9A2");

        /// <summary>
        /// Hòn đá (22/12 tạc lại): khối bị chặt bởi nhiều mặt phẳng quanh tâm, cạnh mòn tròn, mặt gợn; pháp tuyến tính từ hình thật nên ít tam giác vẫn
        /// ra mặt cắt rõ. Gốc ở tâm đáy (y = 0), khít hộp `size` (rộng, cao, sâu — m). Màu đỉnh: tông đá + vệt loang + địa y nhạt, chân và chỗ lõm tối.
        /// Rêu nằm ở Extra.z (shader Scenery vẽ rêu theo vân đá từng điểm ảnh, bám mặt ngửa lên).
        /// </summary>
        /// <param name="faceted">true = đá núi góc cạnh, false = đá cuội tròn.</param>
        /// <param name="detail">Mỗi cạnh khối 20 mặt chia mấy khúc: 20·detail² tam giác (2 = 80, 4 = 320, 6 = 720).</param>
        /// <param name="tint">Tông đá riêng (đá phế tích, đá ướt...); null = tự chọn theo `seed`.</param>
        public static MeshData Rock(int seed, Vector3 size, float moss = 0.5f, float wet = 0f, bool faceted = true, int detail = 4, Vector4? tint = null)
        {
            var m = new MeshData("Rock" + seed);
            var rnd = new SceneryRng(seed * 37 + 11);
            var off = new Vector3(seed * 1.37f + 3.1f, seed * 0.91f - 7.7f, seed * 2.13f + 1.9f);
            int cuts = faceted ? 13 : 10;
            var dir = new Vector3[cuts];
            var dist = new float[cuts];
            for (int i = 0; i < cuts; i++)   // hướng mặt chặt rải đều (xoắn ốc) + lệch ngẫu nhiên
            {
                float y = 1f - (i + 0.5f) * 2f / cuts, r = (float)Math.Sqrt(1f - y * y), a = i * 2.39996f + seed;
                dir[i] = Vector3.Normalize(new Vector3((float)Math.Cos(a) * r, y, (float)Math.Sin(a) * r) + rnd.InSphere() * 0.45f);
                dist[i] = faceted ? rnd.Range(0.58f, 0.98f) : rnd.Range(0.8f, 1f);
            }
            float sharp = faceted ? 19f : 6f, bump = faceted ? 0.1f : 0.05f;   // 23/12: 13 → 19, mặt vỡ rõ cạnh hơn
            float Radius(Vector3 u)
            {
                float sum = 0f;
                for (int i = 0; i < cuts; i++)
                {
                    float c = Vector3.Dot(u, dir[i]);
                    if (c > 0.15f) sum += (float)Math.Exp(-sharp * dist[i] / c);
                }
                float r = sum > 1e-12f ? -(float)Math.Log(sum) / sharp : 1.4f;
                r = Math.Min(r, 1.35f);
                return r * (1f + bump * 2f * (Noise3.Fbm(u * 1.9f + off, 2) - 0.5f) + 0.05f * (Noise3.Fbm(u * 5.5f + off, 2) - 0.5f));
            }
            Shapes.GeodesicBase(detail, out List<Vector3> dirs, out List<int> tris);
            int n = dirs.Count;
            var raw = new Vector3[n];
            Vector3 lo = new Vector3(float.MaxValue), hi = new Vector3(float.MinValue);
            Vector3 Point(Vector3 u)
            {
                Vector3 q = u * Radius(u);
                if (q.Y < -0.5f) q.Y = -0.5f + (q.Y + 0.5f) * 0.2f;   // đáy bẹt
                return q;
            }
            for (int i = 0; i < n; i++)
            {
                raw[i] = Point(dirs[i]);
                lo = Vector3.Min(lo, raw[i]);
                hi = Vector3.Max(hi, raw[i]);
            }
            Vector3 k = new Vector3(size.X / (hi.X - lo.X), size.Y / (hi.Y - lo.Y), size.Z / (hi.Z - lo.Z));
            Vector3 mid = new Vector3((lo.X + hi.X) * 0.5f, lo.Y, (lo.Z + hi.Z) * 0.5f);
            Vector4 stone = tint ?? Pal.Lerp(Stones[rnd.Int(Stones.Length)], Stones[rnd.Int(Stones.Length)], rnd.Next());
            stone = Pal.Mul(stone, rnd.Range(0.74f, 0.98f));
            float eps = 0.5f / detail;
            for (int i = 0; i < n; i++)
            {
                Vector3 u = dirs[i], t1 = Vector3.Normalize(Vector3.Cross(Math.Abs(u.Y) < 0.9f ? Vector3.UnitY : Vector3.UnitX, u)), t2 = Vector3.Cross(u, t1);
                Vector3 a = Point(Vector3.Normalize(u + t1 * eps)), b = Point(Vector3.Normalize(u - t1 * eps)), c = Point(Vector3.Normalize(u + t2 * eps)), d = Point(Vector3.Normalize(u - t2 * eps));
                Vector3 nrm = Vector3.Normalize(Vector3.Cross((a - b) * k, (c - d) * k));
                if (Vector3.Dot(nrm, u) < 0f) nrm = -nrm;
                float hollow = (raw[i].Length() - (a.Length() + b.Length() + c.Length() + d.Length()) * 0.25f) / raw[i].Length();   // &gt; 0 cạnh lồi, &lt; 0 chỗ lõm
                Vector3 p = (raw[i] - mid) * k, q = raw[i];
                float mott = Noise3.Fbm(q * 2.6f + off, 3), h = p.Y / size.Y;
                Vector4 col = Pal.Mul(stone, 0.74f + 0.5f * mott);
                col = Pal.Lerp(col, Lichen, Smooth(0.6f, 0.72f, Noise3.Fbm(q * 4.7f + off + new Vector3(17f), 2)) * Smooth(-0.1f, 0.5f, nrm.Y) * 0.45f);
                col = Pal.Mul(col, (1f + Clamp(hollow * 4f, -0.4f, 0.22f)) * Lerp(0.5f, 1f, Smooth(0.02f, 0.42f, h)));
                col = Pal.Mul(col, 1f - 0.42f * wet * Smooth(0.62f, 0.3f, h));   // sát nước: ngấn ướt sẫm
                float cover = moss * (0.75f * Smooth(0.3f, 0.85f, nrm.Y) + 0.55f * Smooth(0.01f, -0.05f, hollow)) * (0.35f + 1.3f * Smooth(0.35f, 0.65f, Noise3.Fbm(q * 1.7f + off + new Vector3(9f), 2)));
                m.AddVertex(p, nrm, Pal.WithA(col, 0f), default, new Vector4(0.06f + 0.34f * wet * Smooth(0.75f, 0.35f, h), 0f, Clamp01(cover), 1f));
            }
            for (int i = 0; i < tris.Count; i += 3)
                if (m.Pos[tris[i]].Y > 1e-3f || m.Pos[tris[i + 1]].Y > 1e-3f || m.Pos[tris[i + 2]].Y > 1e-3f) m.AddTri(SceneryMat.Solid, tris[i], tris[i + 1], tris[i + 2]);
            return m;
        }

        /// <summary>Độ mịn theo cỡ hòn đá: tảng to nhiều mặt hơn, đá xa ít mặt.</summary>
        public static int DetailFor(float width, bool near) => !near ? (width > 0.9f ? 3 : 2) : width > 0.7f ? 6 : width > 0.42f ? 5 : width > 0.27f ? 4 : 3;

        private static readonly Vector4[] Slabs = { Pal.Hex("#8C8475"), Pal.Hex("#9A8F7C"), Pal.Hex("#7C7A73"), Pal.Hex("#A09680"), Pal.Hex("#848078") };
        private static readonly Vector4 SlabMoss = Pal.Hex("#5C6E34");

        /// <summary>
        /// Đá lát (22/12 làm lại): phiến đá tự nhiên nhiều cạnh, mép sứt không đều, vát cạnh, mặt trên hơi vồng, rêu bám mép. `size` = bề ngang (m).
        /// `outline` = đường viền cho sẵn (đá sân ghép khít), null = tự sinh đa giác lồi theo `seed`. Gốc ở mặt đất, mặt đá cao hơn 3–4 cm.
        /// </summary>
        public static MeshData SteppingStone(int seed, float size, Vector2[] outline = null)
        {
            var rim = new List<Vector2>();
            if (outline == null)
            {
                int n = 6 + (int)(Hash01(seed * 3 + 5) * 3f);
                float a0 = Hash01(seed * 3 + 1) * 2f * Pi, squash = 0.76f + 0.16f * Hash01(seed * 3 + 2);
                outline = new Vector2[n];
                for (int k = 0; k < n; k++)
                {
                    float a = a0 + (k + (Rand(seed, k, 41) - 0.5f) * 0.55f) * 2f * Pi / n, r = size * 0.5f * (0.9f + 0.14f * Rand(seed, k, 42));
                    outline[k] = new Vector2((float)Math.Cos(a) * r, (float)Math.Sin(a) * r * squash);
                }
            }
            for (int k = 0; k < outline.Length; k++)   // góc mẻ tròn + cạnh hơi lồi lõm
            {
                Vector2 p = outline[(k + outline.Length - 1) % outline.Length], c = outline[k], q = outline[(k + 1) % outline.Length];
                float cut = Math.Min(0.05f, 0.24f * Math.Min(Vector2.Distance(p, c), Vector2.Distance(c, q)));
                Vector2 u = Vector2.Normalize(p - c), v = Vector2.Normalize(q - c);
                rim.Add(c + u * cut);
                rim.Add(c + (u + v) * (cut * 0.22f));
                rim.Add(c + v * cut);
                Vector2 e = (c + v * cut + q - v * cut) * 0.5f, nrm = new Vector2(v.Y, -v.X);
                if (Vector2.Distance(c, q) > 0.16f) rim.Add(e + nrm * ((Rand(seed, k, 43) - 0.6f) * 0.022f));
            }
            var m = new MeshData("Step" + seed);
            Vector4 stone = Pal.Mul(Pal.Lerp(Slabs[(int)(Hash01(seed * 7 + 1) * Slabs.Length) % Slabs.Length], Slabs[(int)(Hash01(seed * 7 + 2) * Slabs.Length) % Slabs.Length], Hash01(seed * 7 + 3)), 0.86f + 0.3f * Hash01(seed * 7 + 4));
            float top = StepTop(seed) - 0.005f, tiltX = (Hash01(seed * 7 + 6) - 0.5f) * 0.035f, tiltZ = (Hash01(seed * 7 + 8) - 0.5f) * 0.035f;
            var off = new Vector3(seed * 0.7f, 1.3f, seed * 1.9f);
            var ex = new Vector4(0.08f, 0f, 0f, 1f);
            int cnt = rim.Count;
            // vòng 0 = chân (dưới đất), 1 = mép trên cạnh đứng, 2 = trong mép vát, 3 = giữa mặt; rồi tâm
            for (int ring = 0; ring < 4; ring++)
            for (int k = 0; k < cnt; k++)
            {
                Vector2 c = rim[k], t = rim[(k + 1) % cnt] - rim[(k + cnt - 1) % cnt], o = Vector2.Normalize(new Vector2(t.Y, -t.X));
                Vector2 q = ring < 2 ? c : ring == 2 ? c - o * 0.02f : c * 0.5f;
                float y = ring == 0 ? -0.03f : ring == 1 ? top - 0.013f : ring == 2 ? top : top + 0.004f;
                float wave = Noise3.Fbm(new Vector3(q.X, 0f, q.Y) * 6f + off, 2) - 0.5f;
                if (ring > 0) y += q.X * tiltX + q.Y * tiltZ + (ring == 3 ? wave * 0.01f : 0f);
                Vector3 nrm = ring == 0 ? new Vector3(o.X, 0.1f, o.Y) : ring == 1 ? new Vector3(o.X, 0.75f, o.Y) : ring == 2 ? new Vector3(o.X * 0.25f, 1f, o.Y * 0.25f) : new Vector3(-tiltX, 1f, -tiltZ);
                m.AddVertex(new Vector3(q.X, y, q.Y), Vector3.Normalize(nrm), Paint(new Vector3(q.X, y, q.Y), ring), default, ex);
            }
            int mid = m.AddVertex(new Vector3(0f, top + 0.005f, 0f), Vector3.Normalize(new Vector3(-tiltX, 1f, -tiltZ)), Paint(Vector3.Zero, 4), default, ex);
            for (int k = 0; k < cnt; k++)
            {
                int n = (k + 1) % cnt;
                for (int ring = 0; ring < 3; ring++)
                {
                    int a = ring * cnt + k, b = ring * cnt + n;
                    m.AddTri(SceneryMat.Solid, a, a + cnt, b + cnt);
                    m.AddTri(SceneryMat.Solid, a, b + cnt, b);
                }
                m.AddTri(SceneryMat.Solid, 3 * cnt + k, mid, 3 * cnt + n);
            }
            return m;

            Vector4 Paint(Vector3 p, int ring)
            {
                float k = Noise3.Fbm(p * 7f + off, 3);
                Vector4 c = Pal.Mul(stone, 0.84f + 0.32f * k);
                float edge = ring == 0 ? 1f : ring == 1 ? 0.75f : ring == 2 ? 0.45f : 0.08f;
                c = Pal.Lerp(c, Pal.Mul(SlabMoss, 0.7f + 0.6f * k), edge * Smooth(0.42f, 0.62f, Noise3.Fbm(p * 5f + off + new Vector3(4f), 2)));
                return Pal.WithA(Pal.Mul(c, ring == 0 ? 0.35f : ring == 1 ? 0.8f : 1f), 0f);
            }
        }

        /// <summary>Mặt phiến đá lát `seed` cao hơn gốc phiến bao nhiêu (m, giữa phiến).</summary>
        public static float StepTop(int seed) => 0.035f + 0.012f * Hash01(seed * 7 + 5);

        internal static float Hash01(int i) => Rand(i, 17, 991);
    }
}
