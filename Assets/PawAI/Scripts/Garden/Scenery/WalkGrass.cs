using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading.Tasks;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    /// <summary>
    /// Cỏ tuyến đi dạo (23/12 làm lại): mọc sát mép đường và ngả ra che bớt mép, ngắn ở mép rồi cao dần tới ngang ngực bé trong ~1,5 m; càng xa đường càng thưa.
    /// Mỗi cảnh một kiểu cỏ (cỏ thấp mướt dưới anh đào, thưa trong rừng thông, dày cao ngoài đồng). Lối nhỏ vào chốn ẩn: cỏ rạp thấp hẳn.
    /// </summary>
    public static partial class WalkScenery
    {
        private const float GrassStep = 0.27f, GrassReach = 22f;

        private struct Tuft
        {
            public Vector2 At;
            public Vector3 Root;
            public Vector4 Ground;
            public float Height, Dry, Dark;
            public int Seed;
            public bool Tall, Near;
        }

        /// <summary>Kiểu cỏ của 1 cảnh: cao (nhân), dày (nhân), phần lá úa, có hoa li ti không.</summary>
        private static void GrassOf(WalkZone z, out float tall, out float dense, out float dry, out float bloom)
        {
            tall = 1f;
            dense = 1f;
            dry = 0.08f;
            bloom = 1f;
            switch (z)
            {
                case WalkZone.Gate: tall = 0.7f; break;
                case WalkZone.Cherry: tall = 0.6f; bloom = 0.7f; break;
                case WalkZone.Meadow: tall = 1.05f; break;
                case WalkZone.Oak: tall = 0.85f; break;
                case WalkZone.Fern: tall = 0.9f; dense = 0.8f; bloom = 0.3f; break;
                case WalkZone.Stream: tall = 0.95f; break;
                case WalkZone.Falls: tall = 0.8f; dense = 0.8f; bloom = 0.3f; break;
                case WalkZone.Birch: tall = 0.75f; dense = 0.85f; dry = 0.12f; break;
                case WalkZone.Silver: tall = 1.15f; dry = 0.3f; bloom = 0.3f; break;
                case WalkZone.Pink: tall = 0.8f; dense = 0.75f; dry = 0.35f; bloom = 0f; break;
                case WalkZone.Maple: tall = 0.7f; dense = 0.75f; dry = 0.25f; bloom = 0.3f; break;
                case WalkZone.Pine: tall = 0.62f; dense = 0.3f; dry = 0.2f; bloom = 0f; break;
                case WalkZone.Clearing: tall = 0.9f; break;
                case WalkZone.Hilltop: tall = 0.8f; dry = 0.35f; break;
                case WalkZone.Lavender: tall = 0.7f; dry = 0.25f; bloom = 0.4f; break;
                case WalkZone.Hydrangea: tall = 0.65f; dense = 0.9f; break;
                case WalkZone.HillMeadow: tall = 1.1f; dry = 0.2f; break;
                case WalkZone.Pond: tall = 0.9f; break;
                case WalkZone.Poppy: tall = 1f; dry = 0.15f; break;
            }
        }

        /// <summary>Rải cỏ: chọn chỗ từng cột song song, chia về khúc theo đúng thứ tự, dựng lá từng khúc song song (như <see cref="GrassField"/>).</summary>
        private static void BuildGrass(WalkScene s)
        {
            WalkMap m = s.Map;
            var xs = new List<float>();
            for (float x = m.Min.X - GrassReach; x < m.Max.X + GrassReach; x += GrassStep) xs.Add(x);
            var columns = new List<Tuft>[xs.Count];
            Parallel.For(0, xs.Count, ix => columns[ix] = GrassColumn(s, ix, xs[ix]));
            var chunks = new Dictionary<(int, int), GrassField.Chunk>();
            var content = new Dictionary<GrassField.Chunk, List<Tuft>>();
            var order = new List<GrassField.Chunk>();
            foreach (List<Tuft> column in columns)
                foreach (Tuft u in column)
                {
                    GrassField.Chunk c = GrassField.At(chunks, u.At, WalkScene.GrassChunk, "WalkGrass");
                    if (!content.TryGetValue(c, out List<Tuft> list))
                    {
                        content[c] = list = new List<Tuft>();
                        order.Add(c);
                    }
                    list.Add(u);
                }
            Parallel.For(0, order.Count, i => GrowGrass(order[i], content[order[i]]));
            s.Grass.AddRange(order);
        }

        private static List<Tuft> GrassColumn(WalkScene s, int ix, float x)
        {
            WalkMap m = s.Map;
            var o = new List<Tuft>();
            int iz = 0;
            for (float z = m.Min.Y - GrassReach; z < m.Max.Y + GrassReach; z += GrassStep, iz++)
            {
                var q = new Vector2(x + Rand(ix, iz, 821) * GrassStep, z + Rand(ix, iz, 822) * GrassStep);
                float pick = Rand(ix, iz, 823);
                float dp = m.PathDistance(q.X, q.Y, GrassReach + 1f, out int edge, out float es);
                if (dp > GrassReach || edge < 0) continue;
                // dày sát đường, thưa dần ra xa (xa thì khóm to hơn bù lại)
                float keep = dp < 2.4f ? 1f : dp < 5f ? 0.5f : dp < 9f ? 0.26f : 0.075f;
                if (pick > keep) continue;
                GrassOf(WalkZones.At(edge, es + (Rand(ix, iz, 829) - 0.5f) * 5f), out float tall, out float dense, out float dry, out float bloom);
                if (pick > keep * dense) continue;
                float half = m.PathHalf(edge, es), rough = (Fbm(q.X * 0.9f, q.Y * 0.9f, 2, 827) - 0.5f) * 0.32f;
                float off = dp - half - rough;   // cách mép đường (âm = trên đường)
                if (off < -0.04f) continue;
                if (m.Water(q.X, q.Y, out _)) continue;
                float ds = m.StreamDistance(q.X, q.Y, 4f, out float along);
                if (ds < 4f && ds < m.StreamHalfAt(along) + 0.12f) continue;
                if (Vector2.Distance(q, m.PondCenter) < m.PondRadius + 0.25f) continue;
                if (m.OnCrossing(q) || s.Blocked(q, 0.03f)) continue;
                float h = m.Height(q.X, q.Y);
                float slope = Slope(m, q.X, q.Y);
                if (slope > 0.9f) continue;
                GroundLook(m, q.X, q.Y, h, slope, out Vector4 ground, out Vector2 uv, out Vector4 gx);
                float g = 1f - uv.X - uv.Y - gx.X;
                if (off > 0.5f && (g < 0.3f || Rand(ix, iz, 824) > Smooth(0.3f, 0.7f, g))) continue;
                // sát mép đường cỏ ngắn, vào trong cao dần tới cỏ dại lay gió
                float wild = Smooth(0.02f, 0.95f, off), clump = Fbm(q.X * 0.45f, q.Y * 0.45f, 2, 825);
                float ht = Lerp(0.12f, 0.42f, wild) * (0.6f + 0.85f * clump) * Lerp(1f, tall, 0.35f + 0.65f * wild);
                if (dp > 9f) ht = Lerp(0.34f, 0.58f, clump) * Lerp(1f, tall, 0.5f);
                // lối nhỏ: cỏ rạp
                float dt = m.TrailDistance(q.X, q.Y, 1.5f, out int nook, out float ts);
                if (nook >= 0 && dt < 0.75f)
                {
                    if (dt < 0.2f && Rand(ix, iz, 830) < 0.62f) continue;
                    ht *= Lerp(0.42f, 1f, Smooth(0.12f, 0.75f, dt));
                }
                o.Add(new Tuft
                {
                    At = q, Root = new Vector3(q.X, h - 0.012f, q.Y), Ground = Pal.WithA(ground, 0f), Height = ht, Dark = s.Shade(q), Dry = Clamp01(dry * (0.5f + clump)),
                    Seed = (ix * 7919 + iz) * 4 + (bloom > Rand(ix, iz, 831) ? 1 : 0), Tall = ht > 0.24f, Near = dp < 9f,
                });
            }
            return o;
        }

        private static void GrowGrass(GrassField.Chunk c, List<Tuft> tufts)
        {
            int near = 0, nearTris = 0, far = 0;
            foreach (Tuft u in tufts)
            {
                near += u.Tall ? 8 * 5 : 7 * 4;
                nearTris += u.Tall ? 8 * 3 : 7 * 2;
                if ((u.Seed >> 2) % 3 == 0 || !u.Near) far += 6;
            }
            c.Near.Reserve(near + near / 8, nearTris + nearTris / 8);
            c.Far.Reserve(far * 4 + far / 2, far * 2 + far / 4);
            foreach (Tuft u in tufts)
            {
                bool tall = u.Tall;
                int seed = u.Seed >> 2;
                GrassBlades.Tuft(c.Near, u.Root, Vector3.UnitY, seed, u.Height * 0.92f, u.Near ? (tall ? 0.15f : 0.11f) : 0.26f, tall ? 8 : 7, u.Near ? (tall ? 0.0125f : 0.0105f) : 0.024f, u.Ground, u.Dark, u.Dry, tall);
                if (seed % 3 == 0 || !u.Near) GrassBlades.Tuft(c.Far, u.Root, Vector3.UnitY, seed, u.Height, 0.24f, 6, tall ? 0.03f : 0.024f, u.Ground, u.Dark, u.Dry);
                if (!tall && (u.Seed & 3) == 1) GrassField.Flowers(c, u.At, u.Root, seed, u.Height, 1f - u.Dark);
            }
        }
    }
}
