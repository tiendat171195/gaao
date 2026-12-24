using System;
using System.Collections.Generic;
using System.Numerics;
using System.Threading.Tasks;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    /// <summary>
    /// Mặt đất tuyến đi dạo (23/12 làm lại): màu + vân theo từng cảnh (<see cref="WalkZones"/>), lưới tự mịn 0,4 m sát đường mòn, lối nhỏ, mép nước, vách thác
    /// và thưa dần tới 3,2 m ngoài đồng — mép đường lượn tự nhiên mà cả cảnh ít tam giác hơn lưới đều 0,8 m trước đây.
    /// </summary>
    public static partial class WalkScenery
    {
        // ------------------------------------------------------------------ màu đất

        private struct Tint
        {
            public Vector4 Color;
            public float Strength;
            /// <summary>Mặt đường: phần sỏi, giọng đất (−1 bùn .. 1 cát).</summary>
            public float Gravel, Tone;

            public Tint(string hex, float strength, float gravel, float tone)
            {
                Color = Pal.Hex(hex);
                Strength = strength;
                Gravel = gravel;
                Tone = tone;
            }
        }

        /// <summary>Màu cỏ nền + chất đất mặt đường của từng cảnh.</summary>
        private static Tint TintOf(WalkZone z)
        {
            switch (z)
            {
                case WalkZone.Cherry: return new Tint("#93A062", 0.35f, 0.12f, 0.05f);
                case WalkZone.Meadow: return new Tint("#7F9A45", 0.3f, 0.16f, 0.1f);
                case WalkZone.Oak: return new Tint("#6F8A3E", 0.4f, 0.14f, 0f);
                case WalkZone.Fern: return new Tint("#4F7434", 0.5f, 0.2f, -0.12f);
                case WalkZone.Stream: return new Tint("#567C38", 0.4f, 0.5f, -0.1f);
                case WalkZone.Falls: return new Tint("#4A7034", 0.55f, 0.5f, -0.2f);
                case WalkZone.Birch: return new Tint("#7E9340", 0.45f, 0.1f, -0.05f);
                case WalkZone.Silver: return new Tint("#A39A56", 0.55f, 0.14f, 0.3f);
                case WalkZone.Pink: return new Tint("#A08A58", 0.4f, 0.12f, 0.4f);
                case WalkZone.Maple: return new Tint("#8C7436", 0.5f, 0.12f, 0f);
                case WalkZone.Pine: return new Tint("#6A5433", 0.55f, 0.08f, -0.05f);
                case WalkZone.Clearing: return new Tint("#6E9044", 0.35f, 0.1f, 0f);
                case WalkZone.Hilltop: return new Tint("#9A9A54", 0.5f, 0.3f, 0.35f);
                case WalkZone.Lavender: return new Tint("#8B8C58", 0.4f, 0.24f, 0.35f);
                case WalkZone.Hydrangea: return new Tint("#4F7A3C", 0.45f, 0.24f, 0f);
                case WalkZone.DaQuy: return new Tint("#7C8E3C", 0.35f, 0.18f, 0.2f);
                case WalkZone.HillMeadow: return new Tint("#8D9A4C", 0.35f, 0.16f, 0.15f);
                case WalkZone.Pond: return new Tint("#5C8240", 0.45f, 0.2f, -0.05f);
                case WalkZone.Poppy: return new Tint("#8A9A48", 0.35f, 0.14f, 0.15f);
                default: return new Tint("#7C9646", 0.2f, 0.26f, 0.1f);
            }
        }

        private static readonly Tint[] Tints = MakeTints();

        private static Tint[] MakeTints()
        {
            var o = new Tint[Enum.GetValues(typeof(WalkZone)).Length];
            for (int i = 0; i < o.Length; i++) o[i] = TintOf((WalkZone)i);
            return o;
        }

        /// <summary>
        /// Màu cỏ + trọng số vân của 1 điểm mặt đất (cỏ / đất đường mòn / sỏi bờ suối / lá kim rừng thông / đá dốc): khuôn đỉnh như <see cref="TerrainMesher.Shade"/>.
        /// </summary>
        public static void GroundLook(WalkMap m, float x, float z, float h, float slope, out Vector4 col, out Vector2 uv, out Vector4 extra)
        {
            float n = Fbm(x * 0.3f, z * 0.3f, 3, 811), n2 = Fbm(x * 0.55f, z * 0.55f, 2, 813), fine = Fbm(x * 1.3f, z * 1.3f, 2, 819);
            float big = Fbm(x * 0.035f + 4f, z * 0.035f, 3, 815);
            // đồng cỏ: cùng bảng màu với vườn; vạt cỏ khô, lên cao khô hơn (đỉnh đồi gió)
            Vector4 grass = Pal.Lerp(TerrainMesher.LushGrass, TerrainMesher.MeadowGreen, Smooth(0.35f, 0.65f, big));
            float hay = Math.Max(Smooth(0.52f, 0.76f, big) * 0.6f, Smooth(4.5f, 8f, h) * 0.45f);
            grass = Pal.Lerp(grass, TerrainMesher.HayGold, hay);

            float dp = m.PathDistance(x, z, 14f, out int edge, out float s);
            float gravel = 0.18f, tone = 0f, half = 0.5f;
            if (edge >= 0)
            {
                // màu riêng của từng khúc, nhạt dần ra xa đường
                float side = Smooth(13f, 4f, dp + (n - 0.5f) * 5f), sum = 0f, g = 0f, tn = 0f, st = 0f;
                Vector4 c0 = Vector4.Zero;
                foreach (WalkStretch t in WalkZones.All)
                {
                    if (t.Edge != edge) continue;
                    float w = WalkZones.Weight(t, s);
                    if (w <= 0f) continue;
                    Tint k = Tints[(int)t.Zone];
                    c0 += k.Color * w;
                    st += k.Strength * w;
                    g += k.Gravel * w;
                    tn += k.Tone * w;
                    sum += w;
                }
                if (sum > 0f)
                {
                    grass = Pal.Lerp(grass, c0 / sum, st / sum * side);
                    gravel = g / sum;
                    tone = tn / sum;
                }
                half = m.PathHalf(edge, s);
            }
            // đồi cỏ hồng: nền ngả hồng tro để nhìn xa vẫn thấy cả gò hồng
            float pink = WalkZones.Pink(x, z);
            grass = Pal.Lerp(grass, Pal.Lerp(Pal.Hex("#A9727C"), Pal.Hex("#8E6A58"), n2), pink * 0.62f);
            // rừng thông: nền lá kim nâu
            float pine = WalkZones.Pine(m, x, z);
            grass = Pal.Lerp(grass, Pal.Lerp(TerrainMesher.ForestFloor, Pal.Hex("#6B4F30"), n2), pine * 0.72f);
            // xa ngoài thung lũng: xanh đậm hơn (đồi xa)
            float bx = Math.Max(Math.Max(InX0 + 8f - x, x - InX1 + 8f), 0f), bz = Math.Max(Math.Max(InZ0 + 8f - z, z - InZ1 + 8f), 0f);
            grass = Pal.Lerp(grass, Pal.Lerp(TerrainMesher.FarHill, TerrainMesher.MeadowGreen, big), Smooth(0f, 60f, (float)Math.Sqrt(bx * bx + bz * bz)) * 0.6f);
            Vector4 c = Pal.Mul(grass, 0.78f + 0.44f * n);
            float dirt = pine * 0.5f * Smooth(0.3f, 0.7f, n2), pebble = 0f, depth = 0f, dark = 0f;   // rừng thông: đất + lá kim lộ ra giữa cỏ
            float pathTone = 0f;

            // đường mòn: hẹp vừa 1 người 1 bé, mép lồi lõm (cỏ lấn vào); lối nhỏ vào chốn ẩn: chỉ là vệt cỏ rạp lộ chút đất
            float path = Clamp01(0.5f + (half - dp + (n2 - 0.5f) * 0.34f + (fine - 0.5f) * 0.2f) / 0.62f);
            float trail = 0f;
            if (path < 1f)
            {
                float dt = m.TrailDistance(x, z, 2f, out int nook, out float ts);
                if (nook >= 0) trail = Clamp01(0.5f + (0.2f - dt + (n2 - 0.5f) * 0.3f) / 0.7f) * Lerp(0.72f, 0.42f, Smooth(0f, 2.5f, ts)) * (0.6f + 0.8f * fine);
            }
            float way = Math.Max(path, trail);
            if (way > 0f)
            {
                // giữa đường nhiều đất nện, 2 vệt chân + mép lẫn sỏi nhỏ
                float gv = Clamp01(gravel * (0.35f + 1.3f * n) + 0.25f * Smooth(0.56f, 0.72f, fine) * path);
                dirt = Math.Max(dirt, way * (1f - gv));
                pebble = way * gv;
                pathTone = tone * path + (fine - 0.5f) * 0.25f * path;
                dark = 0.16f * pine * path + 0.16f * path * Smooth(half - 0.3f, half + 0.1f, dp);   // sát mép cỏ: bóng cỏ đổ xuống
            }

            // khoảnh đất trống ở chốn nhỏ (sân sỏi trước miếu, đất mòn dưới xích đu, nền giàn hoa)
            float bare = m.NookFloor(x, z, n2 - 0.5f + (fine - 0.5f) * 0.5f, out float fp);
            if (bare > 0f)
            {
                float gv = Clamp01(fp * (0.6f + 0.8f * n));
                dirt = Math.Max(dirt * (1f - bare), bare * (1f - gv));
                pebble = Math.Max(pebble, bare * gv);
            }

            // bờ suối: khúc bãi sỏi rộng, khúc bờ đất hẹp cỏ mọc sát nước; lòng suối: sỏi ngập nước
            float ds = m.StreamDistance(x, z, WalkMap.StreamSpan, out float along);
            if (ds < WalkMap.StreamSpan)
            {
                float hw = m.StreamEdge(x, z, along), lvl = m.StreamLevelAt(along);
                float bar = Smooth(0.4f, 0.62f, Fbm(x * 0.14f + 9f, z * 0.14f, 2, 817));
                float bank = Smooth(hw + Lerp(0.7f, 1.6f, bar) + (n - 0.5f) * 0.6f, hw + 0.1f, ds), stone = Math.Max(Lerp(0.3f, 1f, bar), Smooth(hw + 0.1f, hw - 0.25f, ds));
                dirt = Math.Max(dirt * (1f - bank), bank * (1f - stone));
                pebble = Math.Max(pebble, bank * stone);
                pathTone = Lerp(pathTone, -0.45f, bank * (1f - stone));   // đất bờ ẩm
                // dưới nước: shader tự tối + ngả xanh theo độ sâu. Chỉ trong lòng suối: đất ngoài bờ trũng hơn mặt suối vẫn là đất khô
                if (h < lvl) depth = Clamp01((lvl - h) / 0.5f) * Smooth(hw + 0.35f, hw + 0.05f, ds);
                else dark = Math.Max(dark, 0.4f * Smooth(hw + 0.55f, hw, ds));   // dải ướt sát mép
            }
            // bờ ao: cát ẩm rồi bùn
            float dpo = Vector2.Distance(new Vector2(x, z), m.PondCenter);
            if (dpo < m.PondRadius + WalkMap.PondBay + 2.5f)
            {
                float pr = m.PondEdge(x, z), bank = Smooth(pr + 0.9f + n * 0.7f, pr - 0.2f, dpo);
                pebble *= 1f - bank;
                dirt = Math.Max(dirt, bank);
                pathTone = Lerp(pathTone, Lerp(0.3f, -0.8f, Smooth(m.PondLevel + 0.1f, m.PondLevel - 0.35f, h)), bank);
                if (h < m.PondLevel) depth = Math.Max(depth, Clamp01((m.PondLevel - h) / 0.8f) * Smooth(pr + 0.35f, pr + 0.05f, dpo));
                else dark = Math.Max(dark, 0.35f * Smooth(pr + 0.6f, pr, dpo));
            }

            // dốc gắt: đá lộ
            float rock = Smooth(0.85f, 1.25f, slope + (m.Cliff(x, z) > 0.05f ? 0.35f : 0f)) * (1f - path);
            dirt *= 1f - rock;
            pebble *= 1f - rock;
            float total = Math.Max(1f, dirt + pebble + rock);
            col = Pal.WithA(c, dark);
            uv = new Vector2(dirt / total, rock / total);
            extra = new Vector4(pebble / total, depth, Clamp(pathTone, -1f, 1f), Fbm(x * 0.8f + 5f, z * 0.8f, 2, 821));
        }

        private static float Slope(WalkMap m, float x, float z)
        {
            Vector3 n = Normal(m, x, z);
            return (float)Math.Sqrt(n.X * n.X + n.Z * n.Z) / n.Y;
        }

        /// <summary>Pháp tuyến tính từ hàm độ cao: 2 ô đất cạnh nhau cùng pháp tuyến ở mép chung nên không lộ đường nối.</summary>
        private static Vector3 Normal(WalkMap m, float x, float z)
        {
            float e = m.Cliff(x, z) > 0.05f ? 0.2f : 0.45f;
            return Vector3.Normalize(new Vector3(m.Height(x - e, z) - m.Height(x + e, z), 2f * e, m.Height(x, z - e) - m.Height(x, z + e)));
        }

        // ------------------------------------------------------------------ lưới tự mịn

        private const float Unit = 0.4f;
        private const int Root = 8, TileRoots = 8;   // ô gốc 3,2 m; 1 ô vẽ = 25,6 m

        /// <summary>Cỡ ô (m) cần ở vòng tròn tâm (x, z) bán kính r: càng sát đường mòn, lối nhỏ, mép nước, vách thác càng mịn.</summary>
        private static float CellNeed(WalkMap m, float x, float z, float r)
        {
            float need = 3.2f;
            float dp = m.PathDistance(x, z, 24f) - r;
            need = Math.Min(need, dp < 1.1f ? 0.4f : dp < 2.6f ? 0.8f : dp < 6.5f ? 1.6f : 3.2f);
            if (need <= 0.4f) return need;
            float dt = m.TrailDistance(x, z, 7f) - r;
            need = Math.Min(need, dt < 0.6f ? 0.4f : dt < 1.8f ? 0.8f : dt < 4.5f ? 1.6f : 3.2f);
            if (need <= 0.4f) return need;
            var q = new Vector2(x, z);
            float ds = m.StreamDistance(x, z, 9f, out float along);
            if (ds < 9f)
            {
                float edge = Math.Abs(ds - m.StreamEdge(x, z, along)) - r;
                bool seen = dp < 24f - r;   // khúc suối xa tuyến: không cần mịn
                need = Math.Min(need, edge < 0.4f ? (seen ? 0.4f : 0.8f) : edge < 1.8f ? (seen ? 0.8f : 1.6f) : edge < 5f ? 1.6f : 3.2f);
            }
            float po = Math.Abs(Vector2.Distance(q, m.PondCenter) - m.PondEdge(x, z)) - r;
            need = Math.Min(need, po < 0.4f ? 0.4f : po < 1.8f ? 0.8f : po < 4.5f ? 1.6f : 3.2f);
            Vector2 f = q - m.FallsFoot;
            if ((f + m.FallsOut * 4f).Length() - r < 9.5f)
            {
                float front = Math.Abs(Vector2.Dot(f, m.FallsOut)) - r;
                need = Math.Min(need, front < 1f ? 0.4f : 0.8f);
            }
            return need;
        }

        private struct Leaf
        {
            public int X, Z, Size;
        }

        private static void BuildGround(WalkScene s)
        {
            WalkMap m = s.Map;
            int rx = (int)Math.Round((InX1 - InX0) / (Unit * Root)), rz = (int)Math.Round((InZ1 - InZ0) / (Unit * Root));
            int w = rx * Root + 1, d = rz * Root + 1;
            // bước 1: chia ô, đánh dấu mọi đỉnh đang dùng (ô thưa cạnh ô mịn phải nối qua các đỉnh này, không thì hở khe)
            var used = new bool[w * d];
            var leaves = new List<Leaf>[rx * rz];
            Parallel.For(0, rx * rz, k =>
            {
                var list = new List<Leaf>();
                Split(m, k % rx * Root, k / rx * Root, Root, list);
                foreach (Leaf l in list)
                {
                    used[l.Z * w + l.X] = true;
                    used[l.Z * w + l.X + l.Size] = true;
                    used[(l.Z + l.Size) * w + l.X] = true;
                    used[(l.Z + l.Size) * w + l.X + l.Size] = true;
                }
                leaves[k] = list;
            });
            // bước 2: từng ô vẽ 24 m độc lập
            int tx = (rx + TileRoots - 1) / TileRoots, tz = (rz + TileRoots - 1) / TileRoots;
            var tiles = new MeshData[tx * tz];
            Parallel.For(0, tiles.Length, k =>
            {
                int x0 = k % tx * TileRoots, z0 = k / tx * TileRoots;
                var part = new List<Leaf>();
                for (int j = z0; j < Math.Min(rz, z0 + TileRoots); j++)
                    for (int i = x0; i < Math.Min(rx, x0 + TileRoots); i++) part.AddRange(leaves[j * rx + i]);
                tiles[k] = GroundTile(s, part, used, w, "WalkGround_" + k % tx + "_" + k / tx);
            });
            s.Ground.AddRange(tiles);
        }

        private static void Split(WalkMap m, int x, int z, int size, List<Leaf> o)
        {
            float half = size * Unit * 0.5f;
            if (size > 1 && CellNeed(m, InX0 + x * Unit + half, InZ0 + z * Unit + half, half * 1.4142f) < size * Unit * 0.99f)
            {
                int k = size / 2;
                Split(m, x, z, k, o);
                Split(m, x + k, z, k, o);
                Split(m, x, z + k, k, o);
                Split(m, x + k, z + k, k, o);
            }
            else o.Add(new Leaf { X = x, Z = z, Size = size });
        }

        private static MeshData GroundTile(WalkScene s, List<Leaf> part, bool[] used, int w, string name)
        {
            var mesh = new MeshData(name);
            mesh.Reserve(part.Count + part.Count / 4 + 64, SceneryMat.Terrain, part.Count * 2 + part.Count / 3);
            var index = new Dictionary<int, int>(part.Count + part.Count / 4);
            int Vert(int ix, int iz)
            {
                int key = iz * w + ix;
                if (index.TryGetValue(key, out int v)) return v;
                return index[key] = GroundVertex(mesh, s, InX0 + ix * Unit, InZ0 + iz * Unit, true);
            }
            var rim = new List<int>(16);
            foreach (Leaf l in part)
            {
                // viền ô theo chiều (z tăng → x tăng → z giảm → x giảm), nhặt cả đỉnh của ô mịn bên cạnh
                rim.Clear();
                for (int i = 0; i < l.Size; i++) if (i == 0 || used[(l.Z + i) * w + l.X]) rim.Add(Vert(l.X, l.Z + i));
                for (int i = 0; i < l.Size; i++) if (i == 0 || used[(l.Z + l.Size) * w + l.X + i]) rim.Add(Vert(l.X + i, l.Z + l.Size));
                for (int i = 0; i < l.Size; i++) if (i == 0 || used[(l.Z + l.Size - i) * w + l.X + l.Size]) rim.Add(Vert(l.X + l.Size, l.Z + l.Size - i));
                for (int i = 0; i < l.Size; i++) if (i == 0 || used[l.Z * w + l.X + l.Size - i]) rim.Add(Vert(l.X + l.Size - i, l.Z));
                if (rim.Count == 4)
                {
                    // chẻ theo đường chéo thoải hơn: mép đường, sườn dốc đỡ răng cưa
                    if (Math.Abs(mesh.Pos[rim[0]].Y - mesh.Pos[rim[2]].Y) <= Math.Abs(mesh.Pos[rim[1]].Y - mesh.Pos[rim[3]].Y)) mesh.AddQuad(SceneryMat.Terrain, rim[0], rim[1], rim[2], rim[3]);
                    else mesh.AddQuad(SceneryMat.Terrain, rim[1], rim[2], rim[3], rim[0]);
                    continue;
                }
                float c = l.Size * 0.5f;
                int mid = GroundVertex(mesh, s, InX0 + (l.X + c) * Unit, InZ0 + (l.Z + c) * Unit, false);
                for (int i = 0; i < rim.Count; i++) mesh.AddTri(SceneryMat.Terrain, mid, rim[i], rim[(i + 1) % rim.Count]);
            }
            return mesh;
        }

        private static int GroundVertex(MeshData mesh, WalkScene s, float x, float z, bool snap)
        {
            WalkMap m = s.Map;
            var q = new Vector2(x, z);
            float shore = float.NaN;
            if (snap) q = SnapToShore(m, q, Unit * 0.45f, out shore);   // đỉnh sát bờ dời đúng lên mép nước: bờ lượn theo dòng, không gãy góc
            float y = float.IsNaN(shore) ? m.Height(q.X, q.Y) : shore;
            Vector3 nrm = Normal(m, q.X, q.Y);
            GroundLook(m, q.X, q.Y, y, (float)Math.Sqrt(nrm.X * nrm.X + nrm.Z * nrm.Z) / nrm.Y, out Vector4 c, out Vector2 uv, out Vector4 ex);
            c.W = 1f - (1f - c.W) * (1f - s.Shade(q));
            if (ex.Y > 0f) nrm = Vector3.Normalize(Vector3.Lerp(nrm, Vector3.UnitY, 0.65f * Clamp01(ex.Y * 6f)));   // dưới nước nắng tán đều: sườn lòng suối khuất nắng không đen kịt sát mép
            return mesh.AddVertex(new Vector3(q.X, y, q.Y), nrm, c, uv, ex);
        }

        /// <summary>Đỉnh lưới cách mép nước dưới `reach` thì dời ngang đúng lên mép (`level` = mực nước ở đó; NaN = giữ nguyên chỗ).</summary>
        private static Vector2 SnapToShore(WalkMap m, Vector2 q, float reach, out float level)
        {
            level = float.NaN;
            if (m.Cliff(q.X, q.Y) > 0.02f) return q;   // vách thác: bờ là đá dựng
            float ds = m.StreamDistance(q.X, q.Y, 5f, out float along);
            if (ds < 5f && ds > 1e-3f && along > 0.5f)
            {
                float off = m.StreamEdge(q.X, q.Y, along) - ds;
                if (Math.Abs(off) < reach)
                {
                    Vector2 c = PolylinePoint(m.Stream, along, out _), dir = (q - c) / ds, to = q + dir * off;
                    to = q + dir * (m.StreamEdge(to.X, to.Y, along) - ds);   // mép lượn: đo lại ở chỗ vừa dời tới
                    level = m.StreamLevelAt(along) + 0.004f;
                    return to;
                }
            }
            float dp = Vector2.Distance(q, m.PondCenter);
            if (dp > 1e-3f && dp < m.PondRadius + 2f)
            {
                float off = m.PondEdge(q.X, q.Y) - dp;
                if (Math.Abs(off) < reach)
                {
                    level = m.PondLevel + 0.004f;
                    return q + (q - m.PondCenter) / dp * off;
                }
            }
            return q;
        }

        // ------------------------------------------------------------------ đồi xa

        private const float FarR = 320f, FarCell = 8f;

        /// <summary>Độ cao của lưới đồi xa ở (x, z) — nội suy đúng như mặt lưới thưa, cây xa cắm theo số này mới không lơ lửng.</summary>
        private static float FarSurface(WalkMap m, float x, float z) => InValley(x, z) ? m.Raw(x, z) : CoarseFar(m, x, z);

        private static float CoarseFar(WalkMap m, float x, float z)
        {
            float u = (x + FarR) / FarCell, v = (z - 50f + FarR) / FarCell;
            float x0 = -FarR + (float)Math.Floor(u) * FarCell, z0 = -FarR + (float)Math.Floor(v) * FarCell + 50f, fu = u - (float)Math.Floor(u), fv = v - (float)Math.Floor(v);
            return Lerp(Lerp(m.Raw(x0, z0), m.Raw(x0 + FarCell, z0), fu), Lerp(m.Raw(x0, z0 + FarCell), m.Raw(x0 + FarCell, z0 + FarCell), fu), fv);
        }

        /// <summary>Đồi xa: lưới 8 m tới 320 m, chồng vào mép vùng mịn 1 ô và hạ thấp 0,25 m ở đó (không hở khe).</summary>
        private static MeshData FarGround(WalkScene s)
        {
            WalkMap m = s.Map;
            const float R = FarR, cell = FarCell;
            int n = (int)(2f * R / cell);
            var mesh = new MeshData("WalkFarGround");
            var idx = new int[n + 1, n + 1];
            for (int j = 0; j <= n; j++)
                for (int i = 0; i <= n; i++)
                {
                    float x = -R + i * cell + 0f, z = -R + j * cell + 50f;
                    bool inner = x > InX0 + cell && x < InX1 - cell && z > InZ0 + cell && z < InZ1 - cell;
                    float y = m.Raw(x, z) - (inner || (x >= InX0 - 0.1f && x <= InX1 + 0.1f && z >= InZ0 - 0.1f && z <= InZ1 + 0.1f) ? 0.25f : 0f);
                    GroundLook(m, x, z, y, 0.2f, out Vector4 c, out Vector2 uv, out Vector4 ex);
                    idx[i, j] = mesh.AddVertex(new Vector3(x, y, z), Vector3.UnitY, c, uv, ex);
                }
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++)
                {
                    float x0 = -R + i * cell, z0 = -R + j * cell + 50f;
                    // bỏ ô nằm trọn trong vùng mịn (chừa 1 ô chồng mép)
                    if (x0 >= InX0 + cell && x0 + cell <= InX1 - cell && z0 >= InZ0 + cell && z0 + cell <= InZ1 - cell) continue;
                    if (InValley(x0, z0) && InValley(x0 + cell, z0 + cell)) continue;   // thung lũng hồ: có lưới dày riêng
                    mesh.AddQuad(SceneryMat.Terrain, idx[i, j], idx[i, j + 1], idx[i + 1, j + 1], idx[i + 1, j]);
                }
            mesh.RecalculateNormals(false);
            return mesh;
        }
    }
}
