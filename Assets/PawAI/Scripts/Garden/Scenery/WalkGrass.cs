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
    /// 23/12 lần 2: lúc dựng cảnh chỉ chọn chỗ từng khóm; lá của cả bản đồ là ~3 triệu đỉnh (hơn 100 MB) trong khi mỗi lúc chỉ thấy vài khúc quanh bé,
    /// nên từng khúc (<see cref="WalkGrassPatch"/>) tự dựng lá khi được hỏi. Màn đi dạo hỏi dần theo đường đi (WalkGrassView).
    /// </summary>
    public static partial class WalkScenery
    {
        private const float GrassStep = 0.27f, GrassReach = 22f;

        internal struct Tuft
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

        /// <summary>Rải cỏ: chọn chỗ từng cột song song, chia về khúc theo đúng thứ tự (chưa dựng lá).</summary>
        private static void BuildGrass(WalkScene s)
        {
            WalkMap m = s.Map;
            var xs = new List<float>();
            for (float x = m.Min.X - GrassReach; x < m.Max.X + GrassReach; x += GrassStep) xs.Add(x);
            var columns = new List<Tuft>[xs.Count];
            Parallel.For(0, xs.Count, ix => columns[ix] = GrassColumn(s, ix, xs[ix]));
            var patches = new Dictionary<(int, int), WalkGrassPatch>();
            foreach (List<Tuft> column in columns)
                foreach (Tuft u in column)
                {
                    var key = ((int)Math.Floor(u.At.X / WalkScene.GrassChunk), (int)Math.Floor(u.At.Y / WalkScene.GrassChunk));
                    if (!patches.TryGetValue(key, out WalkGrassPatch c))
                    {
                        patches[key] = c = new WalkGrassPatch(new Vector2(key.Item1, key.Item2) * WalkScene.GrassChunk);
                        s.Grass.Add(c);
                    }
                    c.Tufts.Add(u);
                }
            foreach (WalkGrassPatch c in s.Grass) c.Tufts.TrimExcess();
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
                // quanh lối nhỏ và chốn ẩn bé cũng tới tận nơi: cỏ dày, lá mảnh như sát đường, chứ không phải khóm thưa lá to của cỏ ở xa
                float dt = m.TrailDistance(q.X, q.Y, 7f, out int nook, out float ts), far = nook >= 0 ? Math.Min(dp, dt + 1.4f) : dp;
                // dày sát đường, thưa dần ra xa (xa thì khóm to hơn bù lại)
                float keep = far < 2.4f ? 1f : far < 5f ? 0.5f : far < 9f ? 0.26f : 0.075f;
                if (pick > keep) continue;
                GrassOf(WalkZones.At(edge, es + (Rand(ix, iz, 829) - 0.5f) * 5f), out float tall, out float dense, out float dry, out float bloom);
                if (pick > keep * dense) continue;
                float half = m.PathHalf(edge, es), rough = (Fbm(q.X * 0.9f, q.Y * 0.9f, 2, 827) - 0.5f) * 0.32f;
                float off = dp - half - rough;   // cách mép đường (âm = trên đường)
                if (off < -0.04f) continue;
                if (m.Water(q.X, q.Y, out _)) continue;
                float ds = m.StreamDistance(q.X, q.Y, 4f, out float along);
                if (ds < 4f && ds < m.StreamHalfAt(along) + 0.12f) continue;
                if (Vector2.Distance(q, m.PondCenter) < m.PondEdge(q.X, q.Y) + 0.25f) continue;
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
                if (far > 9f) ht = Lerp(0.34f, 0.58f, clump) * Lerp(1f, tall, 0.5f);
                // lối nhỏ: cỏ rạp trên lối, thấp như thảm quanh đó rồi mới cao dần
                if (nook >= 0)
                {
                    if (dt < 0.2f && Rand(ix, iz, 830) < 0.62f) continue;
                    ht *= Lerp(0.36f, 0.62f, Smooth(0.12f, 0.75f, dt)) + 0.38f * Smooth(0.9f, 3.6f, dt);
                }
                o.Add(new Tuft
                {
                    At = q, Root = new Vector3(q.X, h - 0.012f, q.Y), Ground = Pal.WithA(ground, 0f), Height = ht, Dark = s.Shade(q), Dry = Clamp01(dry * (0.5f + clump)),
                    Seed = (ix * 7919 + iz) * 4 + (bloom > Rand(ix, iz, 831) ? 1 : 0), Tall = ht > 0.24f, Near = far < 9f,
                });
            }
            return o;
        }

        internal static void GrowGrass(BladeMesh to, List<Tuft> tufts, bool near)
        {
            int verts = 0, tris = 0;
            foreach (Tuft u in tufts)
            {
                if (near)
                {
                    verts += u.Tall ? 8 * 5 : 7 * 4;
                    tris += u.Tall ? 8 * 3 : 7 * 2;
                }
                else if (InFar(u))
                {
                    verts += 6 * 4;
                    tris += 6 * 2;
                }
            }
            to.Reserve(verts + verts / 8, tris + tris / 8);
            foreach (Tuft u in tufts)
            {
                bool tall = u.Tall;
                int seed = u.Seed >> 2;
                if (near) GrassBlades.Tuft(to, u.Root, Vector3.UnitY, seed, u.Height * 0.92f, u.Near ? (tall ? 0.15f : 0.11f) : 0.26f, tall ? 8 : 7, u.Near ? (tall ? 0.0125f : 0.0105f) : 0.024f, u.Ground, u.Dark, u.Dry, tall);
                else if (InFar(u)) GrassBlades.Tuft(to, u.Root, Vector3.UnitY, seed, u.Height, 0.24f, 6, tall ? 0.03f : 0.024f, u.Ground, u.Dark, u.Dry);
                if (!tall && (u.Seed & 3) == 1) GrassField.Flowers(near ? to : null, near ? null : to, u.At, u.Root, seed, u.Height, 1f - u.Dark);
            }
        }

        /// <summary>Khóm có mặt trong bản nhìn xa: 1/3 số khóm sát đường, đủ khóm ở xa đường (vốn đã thưa).</summary>
        private static bool InFar(Tuft u) => (u.Seed >> 2) % 3 == 0 || !u.Near;
    }

    /// <summary>1 khúc cỏ 8 × 8 m của cảnh đi dạo: giữ danh sách khóm (nhẹ hơn lưới lá khoảng 20 lần), dựng lá khi cần. Dựng ở luồng phụ được, lần nào cũng ra y hệt.</summary>
    public sealed class WalkGrassPatch
    {
        /// <summary>Góc nhỏ nhất của khúc (x, z).</summary>
        public readonly Vector2 Min;

        internal readonly List<WalkScenery.Tuft> Tufts = new List<WalkScenery.Tuft>();

        internal WalkGrassPatch(Vector2 min) => Min = min;

        public int Count => Tufts.Count;

        public Vector2 Center => Min + new Vector2(WalkScene.GrassChunk * 0.5f);

        /// <summary>Dựng lá cỏ của khúc vào `to`: `near` = đủ khóm (nhìn gần), không thì bản thưa (nhìn xa).</summary>
        public void Grow(BladeMesh to, bool near) => WalkScenery.GrowGrass(to, Tufts, near);
    }
}
