using System;
using System.Collections.Generic;
using System.Numerics;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    /// <summary>
    /// Cây hoa từng cảnh của tuyến đi dạo (23/12): mỗi khúc đường một loại cây chủ đạo, trồng thành lớp — hoa thấp sát mép đường, khóm cao phía sau, thân cây 1,5–3 m
    /// cách đường để tán che trên đầu, lùm cây xa khép chân trời.
    /// </summary>
    public static partial class WalkScenery
    {
        private sealed partial class Builder
        {
            public void Plants()
            {
                GreatTrees();
                SpotProps();
                FallsCliff();
                CherryTunnel();
                Canopy();
                BirchGrove();
                MapleAvenue();
                TallPines();
                Willows();
                HillFlank();
                Groves();
                NookPlants();
                TrailMouths();
                SeasonPlaces();
                HydrangeaLane();
                DaQuyThickets();
                PinkHill();
                SilverGrass();
                LavenderSlope();
                Borders();
                Rocks();
                WaterPlants();
                ForestFloor();
                UnderTrees();
                Fallen();
                Mushrooms();
                FarTrees();
            }

            /// <summary>Cứ chừng 35 m chừa 1 chỗ trống cạnh lối cho đồ theo mùa (G118): sau khi cây lớn đã đứng, trước khi hoa cỏ mọc kín.</summary>
            private void SeasonPlaces()
            {
                int n = 0;
                foreach (WalkEdge e in _m.Edges)
                    for (float s = 12f; s < e.Length - 6f; s += 3f)
                    {
                        Vector2 p = e.Point(s, out Vector2 dir), side = new Vector2(dir.Y, -dir.X) * (n % 2 == 0 ? 1f : -1f);
                        bool put = false;
                        for (int k = 0; k < 4 && !put; k++)
                        {
                            Vector2 q = p + side * (k % 2 == 0 ? 1f : -1f) * (_m.PathHalf(e.Id, s) + 1.3f + 0.45f * (k / 2));
                            if (!SeasonRoom(q)) continue;
                            _s.SeasonSpots.Add(new WalkPlacement { Slot = "Season", Pos = G(q), Yaw = WalkPlacement.YawFacing(p - dir * 1.5f - q), Seed = n++ % SeasonAssets.Spots });
                            Block(q, 0.8f);
                            _open.Add((q, q, 1.35f));
                            foreach (float ahead in new[] { -7f, 7f })   // đi từ đầu nào tới cũng thấy, không bị bụi hoa che
                                _open.Add((q, e.Point(Clamp(s + ahead, 0f, e.Length), out _), 0.55f));
                            put = true;
                        }
                        if (put) s += 32f;
                    }
            }

            /// <summary>Khoảng quang giữa lối đi và đồ theo mùa: bụi hoa không mọc vào (đoạn thẳng + bán kính).</summary>
            private readonly List<(Vector2 a, Vector2 b, float r)> _open = new List<(Vector2 a, Vector2 b, float r)>();

            private bool InOpen(Vector2 q, float pad)
            {
                foreach ((Vector2 a, Vector2 b, float r) in _open)
                {
                    Vector2 d = b - a;
                    float t = d.LengthSquared() > 1e-4f ? Clamp(Vector2.Dot(q - a, d) / d.LengthSquared(), 0f, 1f) : 0f;
                    if (Vector2.Distance(q, a + d * t) < r + pad) return true;
                }
                return false;
            }

            private bool SeasonRoom(Vector2 q)
            {
                if (Off(q) < 1.05f || TrailD(q) < 1.5f || !Dry(q, 1.2f) || !Clear(q, 1f) || NearSpotLook(q, 4f)) return false;
                foreach (WalkPlacement o in _s.SeasonSpots)
                    if (Vector2.Distance(q, new Vector2(o.Pos.X, o.Pos.Z)) < 22f) return false;
                float h = H(q);
                foreach (Vector2 d in new[] { new Vector2(0.7f, 0f), new Vector2(-0.7f, 0f), new Vector2(0f, 0.7f), new Vector2(0f, -0.7f) })
                    if (Math.Abs(H(q + d) - h) > 0.13f) return false;   // dốc quá thì món đứng xiên, hở đáy
                return true;
            }

            // ---------------------------------------------------------- đặt cây

            private void Tree(Vector2 q, TreeKind k, float scale, float block = 0.4f, float? yaw = null)
            {
                float dp = PathD(q);
                // ít hạt giống + cỡ làm tròn → lưới cây dựng 1 lần dùng lại nhiều chỗ (nhẹ máy); cây xa đường: bản ít chi tiết
                float near = k == TreeKind.Willow ? 28f : k == TreeKind.GreatOak ? 99f : k == TreeKind.TallPine ? 8f : k == TreeKind.Birch ? 8f : 12f;
                Add(new SceneryItem
                {
                    Kind = PropKind.Tree, Slot = "Tree_" + k, Seed = 9300 + (int)k * 10 + (k == TreeKind.GreatOak ? 0 : _rnd.Int(k == TreeKind.TallPine ? 8 : 6)), Pos = G(q, -0.05f),
                    Scale = (float)Math.Round(scale * 10f) / 10f, Tree = k, Yaw = yaw ?? _rnd.Range(0f, 360f), Inside = dp < near,
                }, block);
                float wide = k == TreeKind.Birch ? 1.3f : k == TreeKind.TallPine ? 1.5f : k == TreeKind.GreatOak ? 5f : 2.2f;
                Shade(q, wide * scale, k == TreeKind.Birch || k == TreeKind.TallPine ? 0.2f : 0.3f);
                Shade(q, 0.75f * scale, 0.42f);
            }

            /// <summary>Chỗ trồng cây được không: cách mép đường `off`, cách gốc khác `r`, khô, không chắn lối nhỏ, không chắn tầm nhìn ở góc bé hay dừng.</summary>
            private bool TreeOk(Vector2 q, float off, float r = 1.6f) =>
                Off(q) > off && TrailD(q) > 1.05f && Dry(q, 1.2f) && Clear(q, r) && !_m.OnCrossing(q) && q.Y > 4f && !InView(q);

            /// <summary>Đứng giữa bé và cảnh bé đang ngắm (góc nhỏ, chốn nhỏ, ghế đỉnh đồi nhìn xuống thung lũng).</summary>
            private bool InView(Vector2 q)
            {
                foreach (WalkSpot p in _m.Spots)
                    if (SegmentDistance(q, p.At, p.Look, out _) < (p.Rest ? 1.9f : 1.0f)) return true;
                foreach (WalkNook k in _m.Nooks)
                {
                    if (SegmentDistance(q, k.At, k.Look, out _) < 1.7f || SegmentDistance(q, k.At, WalkNookProps.CameraAt(k), out _) < 1f) return true;
                    // mỏm đá mây, xích đu: cả khoảng trời phía trước để trống
                    float far = k.Act == NookAct.Cairn ? 36f : k.Act == NookAct.Swing ? 17f : 0f, l = Vector2.Distance(q, k.At);
                    if (l < far && l > 0.1f && Vector2.Dot((q - k.At) / l, WalkNookProps.Dir(k)) > (k.Act == NookAct.Cairn ? 0.82f : 0.9f)) return true;
                }
                Vector2 v = q - _m.Nodes[3].At;
                float d = v.Length();
                return d < 24f && d > 0.1f && Vector2.Dot(v / d, new Vector2(0.717f, -0.697f)) > 0.8f;
            }

            /// <summary>Nằm trong khoảng nhìn xa `far` m từ `from` theo hướng `dir` (cos góc &gt; `wide`).</summary>
            private static bool InVista(Vector2 q, Vector2 from, Vector2 dir, float far, float wide)
            {
                float l = Vector2.Distance(q, from);
                return l < far && l > 0.1f && Vector2.Dot((q - from) / l, dir) > wide;
            }

            /// <summary>Rải quanh 1 cảnh: chỗ ngẫu nhiên dọc khúc đường, cách mép đường off0..off1 (dày phía gần theo `power`), cách nhau `space` m.</summary>
            private void Scatter(WalkZone zone, int count, float off0, float off1, float space, Action<Vector2, float> put, float power = 1.5f)
            {
                var parts = new List<WalkStretch>();
                float total = 0f;
                foreach (WalkStretch t in WalkZones.All)
                    if (t.Zone == zone)
                    {
                        parts.Add(t);
                        total += Math.Min(_m.Edges[t.Edge].Length, t.S1) - t.S0;
                    }
                for (int tries = 0, n = 0; tries < count * 40 && n < count; tries++)
                {
                    float at = _rnd.Next() * total;
                    WalkStretch t = parts[parts.Count - 1];
                    foreach (WalkStretch o in parts)
                    {
                        float l = Math.Min(_m.Edges[o.Edge].Length, o.S1) - o.S0;
                        if (at < l) { t = o; break; }
                        at -= l;
                    }
                    WalkEdge e = _m.Edges[t.Edge];
                    float s = Math.Min(e.Length, t.S0 + at), off = off0 + (off1 - off0) * (float)Math.Pow(_rnd.Next(), power);
                    Vector2 p = e.Point(s, out Vector2 dir), q = p + new Vector2(-dir.Y, dir.X) * ((_rnd.Chance(0.5f) ? 1f : -1f) * (_m.PathHalf(t.Edge, s) + off));
                    if (!TreeOk(q, off0 * 0.92f, space)) continue;
                    put(q, off);
                    n++;
                }
            }

            /// <summary>Hàng cây so le 2 bên đường: thân cách mép đường off0..off1 nên tán giao nhau trên đầu. `side` = 0 cả 2 bên, 1 / −1 = chỉ bên phía suối / xa suối.</summary>
            private void Row(int edge, float s0, float s1, float step, float off0, float off1, float scale0, float scale1, int side, params TreeKind[] kinds)
            {
                WalkEdge e = _m.Edges[edge];
                float sg = _rnd.Chance(0.5f) ? 1f : -1f;
                for (float s = s0; s < Math.Min(s1, e.Length); s += step * _rnd.Range(0.85f, 1.15f), sg = -sg)
                {
                    Vector2 p = e.Point(s, out Vector2 dir), n = new Vector2(-dir.Y, dir.X);
                    float g = sg;
                    if (side != 0)
                    {
                        Vector2 a = p + n * 3f, b = p - n * 3f;
                        bool left = Wet(a) < Wet(b);
                        g = left == side > 0 ? 1f : -1f;
                    }
                    for (int k = 0; k < 4; k++)
                    {
                        Vector2 q = p + n * (g * (_m.PathHalf(edge, s) + _rnd.Range(off0, off1))) + dir * _rnd.Range(-0.8f, 0.8f);
                        if (!TreeOk(q, off0 * 0.85f, 1.5f)) continue;
                        Tree(q, kinds[_rnd.Int(kinds.Length)], _rnd.Range(scale0, scale1), 0.32f);
                        break;
                    }
                }
            }

            private float Wet(Vector2 q) => Math.Min(_m.StreamDistance(q.X, q.Y, 14f, out _), Math.Max(0f, Vector2.Distance(q, _m.PondCenter) - _m.PondRadius));

            /// <summary>Cây sồi già ở đồng cỏ (cành ngang chĩa ra chỗ treo xích đu) + cây cô đơn trên gò cỏ hồng (cành ngang treo chuông gió).</summary>
            private void GreatTrees()
            {
                foreach (WalkNook k in _m.Nooks)
                {
                    if (k.Act != NookAct.Swing && k.Act != NookAct.Chimes) continue;
                    Vector2 at = k.Act == NookAct.Swing ? _m.OldOak : _m.LoneTree, d = k.At - at;
                    if (k.Act == NookAct.Chimes) d = WalkNookProps.ChimesAt(_m) - at;
                    Tree(at, TreeKind.GreatOak, WalkNookProps.OakScale(k.Act), 0.85f, WalkPlacement.YawAlong(d));
                }
            }

            private void CherryTunnel()
            {
                Row(0, 6f, 27f, 2.4f, 1.15f, 1.75f, 1.4f, 1.7f, 0, TreeKind.Cherry);
                Row(0, 5f, 27f, 3.2f, 4.2f, 7f, 1.2f, 1.6f, 0, TreeKind.Cherry, TreeKind.Cherry, TreeKind.Birch);
            }

            /// <summary>Tán che đường ở khúc dương xỉ, ven suối (phía xa suối), lối cẩm tú cầu, quanh ao, gần cổng.</summary>
            private void Canopy()
            {
                Row(1, 5f, 29f, 4.6f, 1.5f, 2.3f, 1.2f, 1.5f, 0, TreeKind.Oak, TreeKind.Oak, TreeKind.Birch);
                Row(1, 5f, 29f, 4.6f, 4.5f, 8f, 1.2f, 1.6f, 0, TreeKind.Oak, TreeKind.Birch);
                Row(1, 31f, 60f, 5.4f, 1.7f, 2.8f, 1.2f, 1.5f, -1, TreeKind.Birch, TreeKind.Oak);
                Row(1, 31f, 60f, 5f, 5f, 9f, 1.2f, 1.6f, -1, TreeKind.Oak, TreeKind.Birch);
                Row(5, 39f, 62f, 4.8f, 2.4f, 3.3f, 1.3f, 1.6f, 0, TreeKind.Oak);
                Row(5, 39f, 62f, 5f, 6f, 10f, 1.2f, 1.6f, 0, TreeKind.Oak, TreeKind.Birch);
                Row(6, 29f, 60f, 6.4f, 1.9f, 3f, 1.2f, 1.5f, -1, TreeKind.Oak, TreeKind.Birch);
                Row(6, 99f, 107f, 4f, 2f, 3f, 1.2f, 1.4f, 0, TreeKind.Apple, TreeKind.Cherry);
                Row(2, 0f, 10f, 5f, 5f, 8f, 1.2f, 1.5f, 0, TreeKind.Birch, TreeKind.Oak);
            }

            private void BirchGrove() => Scatter(WalkZone.Birch, 42, 1.1f, 15f, 1.35f, (q, off) => Tree(q, TreeKind.Birch, _rnd.Range(1.1f, 1.6f), 0.24f));

            private void MapleAvenue()
            {
                Row(2, 59f, 88f, 3.3f, 1.3f, 2.1f, 1.2f, 1.6f, 0, TreeKind.Maple);
                Row(2, 60f, 86f, 4.5f, 4.5f, 9f, 1.1f, 1.5f, 0, TreeKind.Maple, TreeKind.Birch);
            }

            private void TallPines()
            {
                Scatter(WalkZone.Pine, 84, 1.25f, 26f, 1.9f, (q, off) => Tree(q, TreeKind.TallPine, _rnd.Range(0.9f, 1.3f), 0.32f), 1.25f);
                Scatter(WalkZone.Clearing, 14, 6.5f, 20f, 2.2f, (q, off) => Tree(q, TreeKind.TallPine, _rnd.Range(0.8f, 1.1f), 0.32f));
            }

            private void Willows()
            {
                // quanh ao (phía xa đường) + vài cây rủ xuống suối
                foreach (float a in new[] { 0.35f, 1.35f, 2.45f, 4.75f })
                {
                    Vector2 q = _m.PondCenter + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * (_m.PondRadius + 1.7f);
                    if (TreeOk(q, 2.2f, 1.2f)) Tree(q, TreeKind.Willow, _rnd.Range(1.15f, 1.4f), 0.45f);
                }
                foreach (float along in new[] { 9f, 26f, 38f, 60f, 104f, 128f })
                {
                    Vector2 p = PolylinePoint(_m.Stream, along, out Vector2 dir);
                    foreach (float sg in new[] { 1f, -1f })
                    {
                        Vector2 q = p + new Vector2(-dir.Y, dir.X) * sg * (_m.StreamHalfAt(along) + 1.7f);
                        if (TreeOk(q, 2.6f, 1.4f)) { Tree(q, TreeKind.Willow, _rnd.Range(1.1f, 1.35f), 0.45f); break; }
                    }
                }
            }

            /// <summary>Sườn đồi trước mặt lúc tới đá bước: lùm bạch dương + sồi khép tầm nhìn, chừa khe nhìn lên thác.</summary>
            private void HillFlank()
            {
                for (int tries = 0, n = 0; tries < 900 && n < 17; tries++)
                {
                    var q = new Vector2(_rnd.Range(-70f, -47f), _rnd.Range(71f, 90f));
                    if (Vector2.Distance(q, new Vector2(-76f, 74f)) < 12f || Vector2.Distance(q, _m.FallsFoot) < 6.5f || !TreeOk(q, 2.2f, 1.8f)) continue;
                    if (SegmentDistance(q, new Vector2(-46f, 90f), _m.FallsFoot, out _) < 2.6f) continue;
                    Tree(q, _rnd.Chance(0.6f) ? TreeKind.Birch : TreeKind.Oak, _rnd.Range(1.1f, 1.6f));
                    if (_rnd.Chance(0.5f)) Rock(q + _rnd.InDisc() * 1.6f, _rnd.Range(0.35f, 0.8f), 0.1f, 0.85f, 0.36f, true);
                    Patch(ClumpKind.Bracken, q, 1.5f, 5);
                    n++;
                }
            }

            /// <summary>Lùm cây lá rộng giữa đồng: khép chân trời, tránh gò cỏ hồng, đỉnh đồi, rừng thông.</summary>
            private void Groves()
            {
                for (int tries = 0, n = 0; tries < 6000 && n < 48; tries++)
                {
                    var q = new Vector2(_rnd.Range(-98f, 74f), _rnd.Range(6f, 112f));
                    if ((float)Math.Exp(-2.0 * ((q.X + 76f) * (q.X + 76f) + (q.Y - 74f) * (q.Y - 74f)) / (16f * 16f)) > 0.35f) continue;   // đỉnh đồi trống để ngắm cảnh
                    if (WalkZones.Pink(q.X, q.Y) > 0.02f || Vector2.Distance(q, _m.LoneTree) < 15f || Vector2.Distance(q, _m.OldOak) < 8.5f) continue;
                    if (_rnd.Next() > Smooth(0.36f, 0.62f, Fbm(q.X * 0.06f, q.Y * 0.06f, 2, 833))) continue;
                    if (!TreeOk(q, 6f, 2.4f)) continue;
                    float ds = _m.StreamDistance(q.X, q.Y, 12f, out _), r = _rnd.Next();
                    TreeKind k = ds < 9f ? TreeKind.Birch : r < 0.62f ? TreeKind.Oak : r < 0.78f ? TreeKind.Birch : r < 0.9f ? TreeKind.Cherry : TreeKind.Maple;
                    Tree(q, k, _rnd.Range(1.1f, 1.6f));
                    n++;
                }
            }

            // ---------------------------------------------------------- khóm thấp

            private static bool Flat(ClumpKind k) => k == ClumpKind.Petals || k == ClumpKind.Leaves || (k >= ClumpKind.Clover && k <= ClumpKind.VioletPetals);

            /// <summary>Gốc khóm cách mép đường ít nhất bao nhiêu (m, cỡ 1): cây cao đứng lùi vào cho khỏi che bé.</summary>
            private static float Margin(ClumpKind k)
            {
                switch (k)
                {
                    case ClumpKind.Silver: return 0.72f;
                    case ClumpKind.DaQuy: return 0.95f;
                    case ClumpKind.Muhly: return 0.3f;
                    case ClumpKind.Bracken: return 0.34f;
                    case ClumpKind.Cosmos: return 0.42f;
                    case ClumpKind.Lupine:
                    case ClumpKind.Iris:
                    case ClumpKind.Wild:
                    case ClumpKind.Poppy: return 0.3f;
                    case ClumpKind.Fern:
                    case ClumpKind.Hosta:
                    case ClumpKind.Lavender: return 0.22f;
                    default: return Flat(k) ? -9f : 0.1f;
                }
            }

            /// <summary>Khóm cao quá lưng bé: bán kính phải chừa ra quanh sân khấu của chốn nhỏ (0 = khóm thấp, mọc sát được).</summary>
            private static float Tall(ClumpKind k)
            {
                switch (k)
                {
                    case ClumpKind.Silver:
                    case ClumpKind.DaQuy: return 0.6f;
                    case ClumpKind.Muhly: return 0.5f;
                    case ClumpKind.Bracken:
                    case ClumpKind.Cosmos: return 0.32f;
                    case ClumpKind.Lupine:
                    case ClumpKind.Iris:
                    case ClumpKind.Poppy: return 0.2f;
                    default: return 0f;
                }
            }

            /// <summary>1 khóm nếu chỗ còn trống: không mọc giữa đường, giữa lối nhỏ, dưới nước, đè gốc cây, chỗ bé đứng ngắm.</summary>
            private bool Clump(ClumpKind kind, Vector2 q, float scale, float dry = 0.3f)
            {
                bool flat = Flat(kind);
                if (!Dry(q, dry) || _m.OnCrossing(q) || Off(q) < Margin(kind) * scale) return false;
                float tall = Tall(kind) * scale;
                if (tall > 0f && OnStage(q, tall)) return false;
                if (flat ? Slope(_m, q.X, q.Y) > 0.15f : TrailD(q) < 0.36f || !Clear(q, 0.08f) || InOpen(q, 0.1f) || NearSpotLook(q, 0.7f) || NearNook(q, 0.8f)) return false;
                int tone = (int)Clamp((Fbm(q.X * 0.06f + 31f, q.Y * 0.06f + 7f, 2, 1787) - 0.28f) * 9.1f, 0f, 3.99f);   // đám gần nhau cùng tông hoa
                Add(new SceneryItem
                {
                    Kind = PropKind.Clump, Slot = "Clump_" + kind, Seed = 6000 + (int)kind * 100 + tone * 4 + _rnd.Int(4), Pos = G(q, flat ? 0.014f : -0.015f), Clump = kind,
                    Yaw = _rnd.Range(0f, 360f), Scale = scale * _rnd.Range(0.84f, 1.16f), Inside = true, Flag = Off(q) > 2.2f && TrailD(q) > 1.6f,
                }, 0f);
                return true;
            }

            private bool NearNook(Vector2 q, float r)
            {
                foreach (WalkNook k in _m.Nooks)
                    if (Vector2.Distance(q, k.At) < r) return true;
                return false;
            }

            /// <summary>1 đám khóm cùng loại: dày ở giữa, thưa và thấp dần ra mép.</summary>
            private void Patch(ClumpKind kind, Vector2 at, float r, int count, float scale = 1f)
            {
                for (int k = 0; k < count; k++)
                {
                    float d = _rnd.Next();
                    float a = _rnd.Range(0f, 2f * Pi);
                    Clump(kind, at + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * (r * d), scale * (1.1f - 0.25f * d));
                }
            }

            /// <summary>1 dải khóm cùng loại chạy dọc `dir`.</summary>
            private void Drift(ClumpKind kind, Vector2 at, Vector2 dir, float length, float width, int count, float scale = 1f, float dry = 0.3f)
            {
                dir = Vector2.Normalize(dir);
                var side = new Vector2(-dir.Y, dir.X);
                for (int k = 0; k < count; k++)
                {
                    float t = _rnd.Next() + _rnd.Next() - 1f, w = _rnd.Range(-1f, 1f) * (1f - 0.55f * Math.Abs(t));
                    Clump(kind, at + dir * (t * length * 0.5f) + side * (w * width * 0.5f), scale * (1.12f - 0.3f * Math.Abs(t)), dry);
                }
            }

            /// <summary>
            /// 2 dải khóm chạy dọc khúc đường: `perMeter` khóm mỗi mét mỗi bên, cách mép đường off0..off1 m. Loại cây đổi theo từng đám (nhiễu mượt) nên thành mảng, không lốm đốm.
            /// </summary>
            private void Band(WalkZone zone, float perMeter, float off0, float off1, float scale, params ClumpKind[] kinds)
            {
                foreach (WalkStretch t in WalkZones.All)
                {
                    if (t.Zone != zone) continue;
                    WalkEdge e = _m.Edges[t.Edge];
                    float end = Math.Min(e.Length, t.S1 + 1f);
                    for (int sg = -1; sg <= 1; sg += 2)
                        for (float s = Math.Max(0f, t.S0 - 1f); s < end; s += _rnd.Range(0.6f, 1.4f) / perMeter)
                        {
                            Vector2 p = e.Point(s, out Vector2 dir);
                            float k = _rnd.Next();
                            Vector2 q = p + new Vector2(-dir.Y, dir.X) * (sg * (_m.PathHalf(t.Edge, s) + off0 + (off1 - off0) * k * (0.5f + 0.5f * k)));
                            float pick = Fbm(q.X * 0.2f + 40f, q.Y * 0.2f + (int)zone * 7f, 2, 841);
                            Clump(kinds[(int)Clamp((pick - 0.3f) / 0.4f * kinds.Length, 0f, kinds.Length - 0.01f)], q, scale);
                        }
                }
            }

            /// <summary>Dải hoa cỏ thấp 2 bên đường của từng cảnh.</summary>
            private void Borders()
            {
                Band(WalkZone.Gate, 1.4f, 0.1f, 1.6f, 1f, ClumpKind.Meadow, ClumpKind.Mix, ClumpKind.Lavender, ClumpKind.Mix);
                Band(WalkZone.Cherry, 1.6f, 0.05f, 2f, 0.95f, ClumpKind.Clover, ClumpKind.Mix, ClumpKind.Fern, ClumpKind.Dandelion, ClumpKind.Meadow);
                Band(WalkZone.Meadow, 2.2f, 0.1f, 1.3f, 1f, ClumpKind.Mix, ClumpKind.Dandelion, ClumpKind.Meadow, ClumpKind.Mix);
                Band(WalkZone.Meadow, 3f, 0.7f, 4.6f, 1.05f, ClumpKind.Cosmos, ClumpKind.Mix, ClumpKind.Cosmos, ClumpKind.Poppy);
                Band(WalkZone.Oak, 1.5f, 0.05f, 2.4f, 1f, ClumpKind.Dandelion, ClumpKind.Clover, ClumpKind.Mix, ClumpKind.Dandelion, ClumpKind.Fern);
                Band(WalkZone.Fern, 1.3f, 0.05f, 0.7f, 1.05f, ClumpKind.Fern, ClumpKind.Hosta, ClumpKind.Clover, ClumpKind.Fern);
                Band(WalkZone.Fern, 2.5f, 0.35f, 3.6f, 1.05f, ClumpKind.Bracken, ClumpKind.Bracken, ClumpKind.Hosta, ClumpKind.Bracken);
                Band(WalkZone.Stream, 2.2f, 0.1f, 2.2f, 1f, ClumpKind.Bracken, ClumpKind.Mix, ClumpKind.Iris, ClumpKind.Bracken, ClumpKind.Lupine);
                Band(WalkZone.Falls, 2.8f, 0.1f, 2.8f, 1.05f, ClumpKind.Bracken, ClumpKind.Hosta, ClumpKind.Bracken, ClumpKind.Fern);
                Band(WalkZone.Birch, 2.1f, 0.1f, 3.6f, 1f, ClumpKind.Bracken, ClumpKind.Lupine, ClumpKind.Mix, ClumpKind.Bracken, ClumpKind.Lupine);
                Band(WalkZone.Silver, 1.1f, 0.05f, 0.8f, 1f, ClumpKind.Mix, ClumpKind.Dandelion);
                Band(WalkZone.Maple, 1.9f, 0.1f, 2.8f, 1f, ClumpKind.Lupine, ClumpKind.Bracken, ClumpKind.Mix, ClumpKind.Lupine);
                Band(WalkZone.Pine, 1.7f, 0.1f, 4.4f, 1.05f, ClumpKind.Bracken, ClumpKind.Hosta, ClumpKind.Bracken, ClumpKind.Fern, ClumpKind.Bracken);
                Band(WalkZone.Clearing, 2.6f, 0.05f, 4f, 1f, ClumpKind.Mix, ClumpKind.Lupine, ClumpKind.Dandelion, ClumpKind.Mix);
                Band(WalkZone.Hilltop, 1.3f, 0.05f, 2.6f, 0.95f, ClumpKind.Dandelion, ClumpKind.Mix, ClumpKind.Wild, ClumpKind.Dandelion);
                Band(WalkZone.Hydrangea, 1.5f, 0.02f, 0.6f, 0.9f, ClumpKind.Hosta, ClumpKind.Fern, ClumpKind.Clover);
                Band(WalkZone.DaQuy, 1.3f, 0.05f, 0.8f, 0.95f, ClumpKind.Mix, ClumpKind.Dandelion, ClumpKind.Meadow);
                Band(WalkZone.HillMeadow, 2.4f, 0.05f, 3.6f, 1f, ClumpKind.Mix, ClumpKind.Dandelion, ClumpKind.Meadow, ClumpKind.Mix, ClumpKind.Cosmos);
                Band(WalkZone.Pond, 1.9f, 0.05f, 2.4f, 1.1f, ClumpKind.Iris, ClumpKind.Fern, ClumpKind.Mix, ClumpKind.Hosta, ClumpKind.Iris);
                Band(WalkZone.Poppy, 2.2f, 0.1f, 1.3f, 1f, ClumpKind.Mix, ClumpKind.Poppy, ClumpKind.Dandelion);
                Band(WalkZone.Poppy, 4f, 0.7f, 6.5f, 1.1f, ClumpKind.Poppy, ClumpKind.Poppy, ClumpKind.Cosmos, ClumpKind.Poppy, ClumpKind.Mix);
            }

            /// <summary>Gò cỏ hồng: mây cỏ phủ kín 2 bên đường, thưa và to dần ra xa.</summary>
            private void PinkHill()
            {
                for (float x = 12f; x < 58f; x += 0.68f)
                    for (float z = 56f; z < 92f; z += 0.68f)
                    {
                        var q = new Vector2(x + _rnd.Range(-0.32f, 0.32f), z + _rnd.Range(-0.32f, 0.32f));
                        float w = WalkZones.Pink(q.X, q.Y), dp = w > 0.05f ? PathD(q) : 99f;
                        if (_rnd.Next() > w * (dp < 4f ? 0.92f : dp < 9f ? 0.5f : 0.26f)) continue;
                        Clump(ClumpKind.Muhly, q, dp < 4f ? 1f : dp < 9f ? 1.25f : 1.5f);
                    }
            }

            /// <summary>Cỏ lau cao quá đầu bé 2 bên đường: lối vào gò cỏ hồng và đoạn xuống cầu.</summary>
            private void SilverGrass()
            {
                Band(WalkZone.Silver, 2.4f, 0.6f, 2.6f, 1.02f, ClumpKind.Silver);
                Band(WalkZone.Silver, 2f, 2.2f, 7f, 1.2f, ClumpKind.Silver);
                Band(WalkZone.Pink, 0.12f, 1.2f, 6f, 0.9f, ClumpKind.Silver);
            }

            /// <summary>Dốc oải hương: các luống chạy song song theo đường, luống xa to và thưa hơn.</summary>
            private void LavenderSlope()
            {
                foreach (WalkStretch t in WalkZones.All)
                {
                    if (t.Zone != WalkZone.Lavender) continue;
                    WalkEdge e = _m.Edges[t.Edge];
                    float[] rows = { 0.42f, 1.1f, 1.8f, 2.55f, 3.6f, 4.8f, 6.1f, 7.5f };
                    for (int sg = -1; sg <= 1; sg += 2)
                        for (int r = 0; r < rows.Length; r++)
                        {
                            bool far = r > 3;
                            for (float s = t.S0 + r * 0.13f; s < t.S1; s += far ? 0.62f : 0.42f)
                            {
                                Vector2 p = e.Point(s, out Vector2 dir);
                                Clump(ClumpKind.Lavender, p + new Vector2(-dir.Y, dir.X) * (sg * (_m.PathHalf(t.Edge, s) + rows[r] + _rnd.Range(-0.05f, 0.05f))) + dir * _rnd.Range(-0.08f, 0.08f), far ? 1.5f : 1.08f);
                            }
                        }
                }
            }

            private void HydrangeaLane()
            {
                Vector4[] tints = { Pal.Hex("#8EA8E6"), Pal.Hex("#A99BE2"), Pal.Hex("#F2A6C2"), Pal.Hex("#DDE6F2") };
                foreach (WalkStretch t in WalkZones.All)
                {
                    if (t.Zone != WalkZone.Hydrangea) continue;
                    WalkEdge e = _m.Edges[t.Edge];
                    for (int sg = -1; sg <= 1; sg += 2)
                        for (float s = t.S0 - 0.5f; s < t.S1; s += _rnd.Range(1.15f, 1.7f))
                        {
                            float r = _rnd.Range(0.5f, 0.85f);
                            Vector2 p = e.Point(s, out Vector2 dir), q = p + new Vector2(-dir.Y, dir.X) * (sg * (_m.PathHalf(t.Edge, s) + 0.28f + r * _rnd.Range(0.85f, 1.05f)));
                            Bush(q, r, tints[(int)Clamp((Fbm(q.X * 0.17f, q.Y * 0.17f + 5f, 2, 847) - 0.28f) / 0.44f * 4f, 0f, 3.99f)]);
                        }
                }
                // cổng vườn: 2 bên lối ra
                foreach (float x in new[] { -2.1f, 2.2f, -3.2f, 3.4f }) Bush(new Vector2(x, 0.4f + Math.Abs(x) * 0.25f), 0.62f, tints[x < 0f ? 0 : 2]);
            }

            private void Bush(Vector2 q, float r, Vector4? tint)
            {
                if (Off(q) < r * 0.62f + 0.12f || TrailD(q) < r * 0.7f + 0.3f || !Dry(q, 0.6f) || !Clear(q, r * 0.45f) || InOpen(q, r * 0.6f) || NearSpotLook(q, 1.1f) || NearNook(q, 1.4f)) return;
                Add(new SceneryItem
                {
                    Kind = PropKind.Bush, Slot = tint.HasValue ? "Bush_Flower" : "Bush_Round", Seed = 9400 + _rnd.Int(8), Pos = G(q, -0.04f), Scale = (float)Math.Round(r * 10f) / 10f,
                    Inside = true, Yaw = _rnd.Range(0f, 360f), Tint = tint,
                }, r * 0.6f);
                Shade(q, r * 1.5f, 0.38f);
            }

            private void DaQuyThickets()
            {
                Band(WalkZone.DaQuy, 1.15f, 0.95f, 1.7f, 1f, ClumpKind.DaQuy);
                Band(WalkZone.DaQuy, 1.3f, 1.9f, 4.6f, 1.2f, ClumpKind.DaQuy);
            }

            // ---------------------------------------------------------- góc nhỏ, lối vào chốn nhỏ

            /// <summary>Món riêng của từng góc nhỏ (đá lớn, thông cổ thụ, liễu, cụm hoa...).</summary>
            private void SpotProps()
            {
                foreach (WalkSpot p in _m.Spots)
                {
                    Vector2 lk = p.Look, d = Vector2.Normalize(lk - p.At);
                    switch (p.Kind)
                    {
                        case WalkSpotKind.BigRock:
                            Rock(lk + d * 0.6f, 1.6f, 0f, 0.65f, 0.3f, true);
                            Rock(lk + d * 0.9f + new Vector2(d.Y, -d.X) * 1.1f, 0.7f, 0f, 0.6f, 0.3f, true);
                            break;
                        case WalkSpotKind.PineTrunk: Tree(lk + d * 0.5f, TreeKind.TallPine, 1.5f, 0.5f); break;
                        case WalkSpotKind.Willow: Tree(lk + d * 0.8f, TreeKind.Willow, 1.4f, 0.5f); break;
                        case WalkSpotKind.Pinecones:
                            Tree(lk + d * 1.2f, TreeKind.TallPine, 1.3f, 0.45f);
                            for (int i = 0; i < 6; i++) Clump(ClumpKind.Needles, lk + _rnd.InDisc() * 1.1f, 1f);
                            break;
                        case WalkSpotKind.Flowers:
                            Patch(ClumpKind.Mix, lk, 1.7f, 12);
                            Patch(ClumpKind.Cosmos, lk + d * 1.2f, 1.5f, 9, 0.95f);
                            break;
                        case WalkSpotKind.Wildflowers:
                            Patch(ClumpKind.Mix, lk, 1.8f, 12);
                            Patch(ClumpKind.Lupine, lk + d * 1.3f, 1.6f, 9);
                            Patch(ClumpKind.Cosmos, lk + d * 1.9f, 1.4f, 6);
                            break;
                        case WalkSpotKind.Dandelions:
                            Patch(ClumpKind.Dandelion, lk, 1.7f, 22, 1.1f);
                            Models("Walk_Dandelion", lk, 4, 0.9f);
                            break;
                        case WalkSpotKind.Butterflies:
                            Patch(ClumpKind.Cosmos, lk, 1.7f, 13);
                            Patch(ClumpKind.Lavender, lk + d * 1.4f, 1.2f, 8);
                            break;
                        case WalkSpotKind.Meadow:
                            Patch(ClumpKind.Mix, lk, 1.8f, 12);
                            Patch(ClumpKind.Cosmos, lk + d, 1.7f, 9);
                            break;
                        case WalkSpotKind.TallGrass: Patch(ClumpKind.Silver, lk + d * 0.7f, 2f, 14); break;
                        case WalkSpotKind.Mushrooms:
                            if (Has("Walk_MossStump"))   // gốc cây rêu, nấm mọc quanh
                            {
                                Vector2 st = lk + d * 0.7f;
                                Place("Walk_MossStump", G(st, -0.04f), WalkPlacement.YawFacing(p.At - st));
                                Block(st, 0.35f);
                                Shade(st, 0.9f, 0.4f);
                            }
                            for (int i = 0; i < 9; i++) Mushroom(lk + _rnd.InDisc() * 0.8f, _rnd.Range(1.1f, 1.9f));
                            Patch(ClumpKind.Moss, lk, 1.2f, 7);
                            Patch(ClumpKind.Bracken, lk + d * 1.5f, 1.2f, 7);
                            break;
                        case WalkSpotKind.Clearing:
                            Patch(ClumpKind.Mix, lk, 2.4f, 14);
                            Patch(ClumpKind.Lupine, lk + d * 1.5f, 1.8f, 10);
                            break;
                        case WalkSpotKind.Reeds:
                            for (int i = 0; i < 6; i++) Reeds(lk + _rnd.InDisc() * 0.9f, _rnd.Range(0.9f, 1.2f));
                            Patch(ClumpKind.Iris, lk - d * 0.4f, 1.2f, 6);
                            break;
                        case WalkSpotKind.StreamBank: Patch(ClumpKind.Iris, lk + new Vector2(d.Y, -d.X) * 1.6f, 0.9f, 6); break;
                    }
                }
            }

            /// <summary>Vài cụm hoa model ở góc hoa (có file).</summary>
            private void Models(string slot, Vector2 at, int n, float r)
            {
                if (!Has(slot)) return;
                for (int i = 0; i < n; i++)
                {
                    float a = i * 2f * Pi / n + 0.6f;
                    Vector2 q = at + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * r * (0.55f + 0.15f * i);
                    if (!Dry(q, 0.2f) || Off(q) < 0.3f) continue;
                    Place(slot, G(q, -0.02f), i * 97f % 360f);
                }
            }

            /// <summary>Chỗ rẽ vào chốn nhỏ: dương xỉ + bụi khép lại 2 bên, đi ngang chỉ thấy khe cỏ rạp — bé đánh hơi mới biết.</summary>
            private void TrailMouths()
            {
                foreach (WalkNook k in _m.Nooks)
                {
                    bool open = k.Act == NookAct.Chimes || k.Act == NookAct.Cairn || k.Act == NookAct.LeafBoat;   // gò cỏ, đỉnh đồi, bờ ao: chỗ trống không trồng bụi
                    for (int sg = -1; sg <= 1; sg += 2)
                    {
                        Vector2 p = k.Point(1.7f, out Vector2 dir), n = new Vector2(-dir.Y, dir.X) * sg;
                        if (!open) Bush(p + n * _rnd.Range(0.85f, 1.05f) + dir * _rnd.Range(-0.2f, 0.5f), _rnd.Range(0.42f, 0.55f), null);
                        for (int i = 0; i < (open ? 2 : 4); i++)
                        {
                            Vector2 q = k.Point(_rnd.Range(0.7f, 4.5f), out Vector2 d2);
                            Clump(open ? ClumpKind.Mix : ClumpKind.Bracken, q + new Vector2(-d2.Y, d2.X) * (sg * _rnd.Range(0.4f, 0.75f)), 1.15f);
                        }
                    }
                }
            }

            // ---------------------------------------------------------- đá

            private void Rock(Vector2 q, float sz, float wet, float moss, float sink, bool block, float tall = 0f)
            {
                var size = new Vector3(sz, sz * (tall > 0f ? tall : _rnd.Range(0.5f, 0.7f)), sz * _rnd.Range(0.7f, 1f));
                string slot = sz < 0.35f ? "Rock_Small" : sz < 0.75f ? "Rock_Medium" : "Rock_Large";
                Add(new SceneryItem
                {
                    Kind = PropKind.Rock, Slot = slot, Seed = 9500 + _rnd.Int(12), Pos = G(q, -size.Y * sink), Yaw = _rnd.Range(0f, 360f), Size = size,
                    Scale = 1f, Inside = true, Wet = wet, Moss = moss, Faceted = _rnd.Chance(0.5f),
                }, block ? sz * 0.5f : 0f);
                if (sz > 0.3f) Shade(q, sz * 0.95f, 0.36f);
            }

            private void Rocks()
            {
                // gò cỏ hồng: vài đá lớn nhô lên giữa cỏ
                for (int tries = 0, n = 0; tries < 600 && n < 8; tries++)
                {
                    Vector2 q = new Vector2(36f, 75f) + _rnd.InDisc() * 14f;
                    float sz = _rnd.Range(0.5f, 1.2f);
                    if (Off(q) < 0.9f + sz * 0.5f || TrailD(q) < 0.6f + sz * 0.5f || !Clear(q, sz * 0.5f + 0.3f) || !Dry(q, 1f) || InView(q)) continue;
                    Rock(q, sz, 0f, 0.55f, 0.28f, true);
                    n++;
                }
                // ven suối: đá cuội ướt tụ thành đám (1 hòn lớn, vài hòn nhỏ quanh), lấn ra giữa dòng
                for (float along = 4f; along < 190f; along += _rnd.Range(2.6f, 6.5f))
                {
                    Vector2 p = PolylinePoint(_m.Stream, along, out Vector2 dir);
                    if (p.X > InX1 - 4f) break;
                    Vector2 side = new Vector2(-dir.Y, dir.X) * (_rnd.Chance(0.5f) ? 1f : -1f), c = p + side * (_m.StreamHalfAt(along) * _rnd.Range(0.7f, 1.15f));
                    for (int k = _rnd.Int(4); k >= 0; k--)
                    {
                        float sz = k == 0 ? _rnd.Range(0.45f, 1.0f) : _rnd.Range(0.16f, 0.4f);
                        Vector2 q = k == 0 ? c : c + dir * _rnd.Range(-0.9f, 0.9f) + side * _rnd.Range(-0.5f, 0.45f);
                        if (Off(q) < 0.45f + sz * 0.5f || TrailD(q) < 0.5f + sz * 0.5f || _m.OnCrossing(q) || !Clear(q, sz * 0.5f) || NearSpotLook(q, 0.9f)) continue;
                        Rock(q, sz, 0.9f, 0.6f, 0.38f, sz > 0.4f);
                    }
                }
                // đá phủ rêu nửa chìm trong khúc dương xỉ, ven suối, gần thác, rừng
                void Mossy(WalkZone z, int n, float off1) =>
                    Scatter(z, n, 0.45f, off1, 0.5f, (q, off) =>
                    {
                        float sz = Math.Min(_rnd.Range(0.35f, 1.05f), off * 1.3f);
                        if (sz > 0.25f) Rock(q, sz, 0.1f, 0.85f, 0.36f, sz > 0.35f);
                    }, 1.2f);
                Mossy(WalkZone.Fern, 12, 4f);
                Mossy(WalkZone.Stream, 10, 3f);
                Mossy(WalkZone.Falls, 9, 4f);
                Mossy(WalkZone.Birch, 8, 6f);
                Mossy(WalkZone.Pine, 26, 7f);
                Mossy(WalkZone.Hilltop, 7, 5f);
                Mossy(WalkZone.HillMeadow, 4, 5f);
                Mossy(WalkZone.Pond, 8, 3f);
            }

            /// <summary>Vách đá sau thác: đá tảng rêu xếp 3 bậc che sườn dốc, chừa 3 lạch nước đổ, dương xỉ mọc trong khe.</summary>
            private void FallsCliff()
            {
                Vector2 o = _m.FallsOut, side = new Vector2(-o.Y, o.X), f = _m.FallsFoot;
                float edge = _m.StreamLevel[0];
                foreach ((float depth, float sink, float s0, float s1) in new[] { (0.35f, 0.22f, 1.0f, 1.5f), (-0.05f, 0.3f, 1.0f, 1.7f), (-0.62f, 0.42f, 0.8f, 1.3f) })
                    for (float u = -6f; u <= 6f; u += _rnd.Range(0.85f, 1.25f))
                    {
                        float a = Math.Abs(u);
                        if (depth > -0.3f ? a < 1.35f : a < 0.95f) continue;
                        float sz = _rnd.Range(s0, s1) * Smooth(7.5f, 4f, a);
                        if (sz < 0.4f) continue;
                        Vector2 q = f + side * u + o * (depth + _rnd.Range(-0.14f, 0.14f));
                        if (Off(q) < 0.5f + sz * 0.5f || TrailD(q) < 0.35f + sz * 0.5f || SegmentDistance(q, _m.Nooks[1].At, _m.Nooks[1].Look, out _) < 0.6f + sz * 0.5f) continue;
                        Rock(q, sz, a < 2.6f ? 0.75f : 0.2f, 0.75f, sink, true, _rnd.Range(0.72f, 0.95f));
                    }
                // đá ướt trong màn nước + quanh vũng
                foreach ((float u, float d, float sz) in new[] { (-0.5f, -0.05f, 0.75f), (0.48f, -0.08f, 0.7f), (-1.3f, 0.95f, 0.55f), (1.35f, 0.9f, 0.6f), (0.2f, 0.6f, 0.4f), (-0.35f, 1.0f, 0.34f), (0.75f, 1.5f, 0.3f) })
                    Rock(f + side * u + o * d, sz, 1f, 0.35f, 0.4f, false, 0.7f);
                for (int k = 0; k < 26; k++)
                {
                    float u = (_rnd.Chance(0.5f) ? 1f : -1f) * _rnd.Range(1.1f, 6f);
                    Clump(k % 3 == 0 ? ClumpKind.Hosta : ClumpKind.Bracken, f + side * u + o * _rnd.Range(-1.6f, 1.3f), _rnd.Range(1f, 1.4f), 0.1f);
                }
                // dây leo rủ từ gờ vách
                var vines = new MeshData("FallsVines") { LeafMat = SceneryMat.Wild };
                Vector3 at = new Vector3(f.X, edge, f.Y);
                for (float u = -5f; u <= 5f; u += _rnd.Range(0.5f, 0.9f))
                {
                    if (Math.Abs(u) < 1.35f) continue;
                    Vector2 top2 = f + side * u - o * 0.55f, low2 = f + side * (u + _rnd.Range(-0.1f, 0.1f)) + o * _rnd.Range(0.35f, 0.6f);
                    float y1 = H(top2) + 0.12f, len = _rnd.Range(0.9f, 1.7f);
                    var path = new[] { new Vector3(top2.X, y1, top2.Y) - at, new Vector3(low2.X, y1 - 0.1f, low2.Y) - at, new Vector3(low2.X, y1 - len * 0.55f, low2.Y) - at, new Vector3(low2.X, y1 - len, low2.Y) - at };
                    Leafage.Ribbon(vines, path, new Vector3(side.X, 0f, side.Y), _rnd.Range(0.6f, 0.95f), WildCell.Vine, LeafCell.Tint(0.95f), LeafCell.Tint(1.15f), 0.02f, 0.3f, new Vector3(o.X, 0.6f, o.Y), hang: true);
                }
                Mesh(vines, at, false);
            }

            /// <summary>Thêm 1 lưới riêng (đỉnh tính quanh `at`). `small` = món sát đất, không đổ bóng, tắt sớm khi ở xa.</summary>
            private void Mesh(MeshData m, Vector3 at, bool small)
            {
                if (m.IsEmpty) return;
                Add(new SceneryItem { Kind = PropKind.Custom, Slot = "Walk_Mesh", Seed = _seed++, Pos = at, Mesh = m, Flag = small, Inside = true }, 0f);
            }

            // ---------------------------------------------------------- mặt đất rừng, lá rụng

            private void ForestFloor()
            {
                Scatter(WalkZone.Pine, 150, 0.1f, 9f, 0.05f, (q, off) => Clump(_rnd.Chance(0.14f) ? ClumpKind.Moss : ClumpKind.Needles, q, _rnd.Range(0.9f, 1.4f)), 1.1f);
                Scatter(WalkZone.Falls, 12, 0.3f, 3f, 0.05f, (q, off) => Clump(ClumpKind.Moss, q, 1.1f), 1f);
                Scatter(WalkZone.Birch, 46, 0.3f, 6f, 0.05f, (q, off) => Flower(q, FlowerKind.Bluebell), 1f);
                Scatter(WalkZone.Cherry, 26, 0.2f, 3f, 0.05f, (q, off) => Flower(q, _rnd.Chance(0.6f) ? FlowerKind.Daisy : FlowerKind.Bluebell), 1f);
            }

            /// <summary>Gốc cây gần đường: cánh hoa dưới anh đào, lá phong, lá rụng, lá kim; dương xỉ + ngọc trâm nép gốc.</summary>
            private void UnderTrees()
            {
                foreach (SceneryItem t in _s.Items.FindAll(i => i.Kind == PropKind.Tree))
                {
                    var b = new Vector2(t.Pos.X, t.Pos.Z);
                    if (t.Tree == TreeKind.Willow || Off(b) > 11f) continue;
                    ClumpKind litter = t.Tree == TreeKind.Cherry ? ClumpKind.Petals : t.Tree == TreeKind.Maple ? ClumpKind.MapleLeaves : t.Tree == TreeKind.TallPine ? ClumpKind.Needles : ClumpKind.Leaves;
                    int n = t.Tree == TreeKind.Cherry || t.Tree == TreeKind.Maple ? 7 : t.Tree == TreeKind.GreatOak ? 16 : t.Tree == TreeKind.TallPine ? 2 : 3;
                    float r = t.Tree == TreeKind.GreatOak ? 4f : t.Tree == TreeKind.Birch || t.Tree == TreeKind.TallPine ? 1.2f : 1.9f * t.Scale;
                    for (int k = 0; k < n; k++) Clump(litter, b + _rnd.InDisc() * r, _rnd.Range(0.9f, 1.3f), 0.1f);
                    for (int k = 0; k < (t.Tree == TreeKind.GreatOak ? 6 : 2); k++)
                        Clump(_rnd.Chance(0.65f) ? ClumpKind.Bracken : ClumpKind.Hosta, b + Vector2.Normalize(_rnd.InDisc() + new Vector2(1e-3f, 0f)) * _rnd.Range(0.35f, 0.7f) * (0.6f + t.Scale * 0.6f), 1f);
                }
            }

            /// <summary>Cánh hoa, lá rụng nằm ngay trên đường mòn ở các khúc có tán che.</summary>
            private void Fallen()
            {
                Strew(0, 5f, 28f, SceneryMat.Foliage, LeafCell.Petals, 3.2f, 1.7f, 0.5f, LeafCell.Tint(1.02f));
                Strew(2, 58f, 88f, SceneryMat.Wild, WildCell.MapleFallen, 3f, 1.8f, 0.46f, LeafCell.Tint(0.95f));
                Strew(1, 8f, 60f, SceneryMat.Foliage, LeafCell.Fallen, 0.8f, 1.2f, 0.42f, LeafCell.Tint(0.8f, 0.76f, 0.7f));
                Strew(1, 74f, 114f, SceneryMat.Foliage, LeafCell.Fallen, 1.8f, 1.6f, 0.46f, LeafCell.Tint(1.25f, 1.08f, 0.62f));
                Strew(3, 0f, 88f, SceneryMat.Wild, WildCell.Needles, 1.9f, 1.8f, 0.6f, LeafCell.Tint(0.92f));
            }

            /// <summary>Thảm lá bám theo mặt đất dốc, nằm cả trên đường: từng miếng ảnh 3 × 3 đỉnh, đỉnh nào cũng lấy độ cao thật.</summary>
            private void Strew(int edge, float s0, float s1, SceneryMat mat, Vector4 cell, float perMeter, float reach, float r, Vector4 tint)
            {
                WalkEdge e = _m.Edges[edge];
                const float piece = 7f;
                for (float a = s0; a < Math.Min(s1, e.Length); a += piece)
                {
                    float b = Math.Min(Math.Min(s1, e.Length), a + piece);
                    Vector3 o = G(e.Point((a + b) * 0.5f));
                    var m = new MeshData("Strew") { LeafMat = mat };
                    for (float s = a; s < b; s += _rnd.Range(0.6f, 1.4f) / perMeter)
                    {
                        Vector2 p = e.Point(s, out Vector2 dir);
                        p += new Vector2(-dir.Y, dir.X) * ((_rnd.Next() + _rnd.Next() - 1f) * reach);
                        if (!Dry(p, r) || _m.OnCrossing(p)) continue;
                        Patch9(m, o, p, r * _rnd.Range(0.7f, 1.2f), cell, Pal.Mul(tint, _rnd.Range(0.9f, 1.08f)), 0.012f + 0.006f * _rnd.Next());
                    }
                    Mesh(m, o, true);
                }
            }

            private void Patch9(MeshData m, Vector3 o, Vector2 c, float half, Vector4 cell, Vector4 tint, float lift)
            {
                float a = _rnd.Range(0f, 2f * Pi);
                Vector2 x = new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * half, z = new Vector2(-x.Y, x.X);
                Vector3 n = Normal(_m, c.X, c.Y);
                int first = m.VertexCount;
                for (int j = 0; j < 3; j++)
                    for (int i = 0; i < 3; i++)
                    {
                        Vector2 q = c + x * (i - 1f) + z * (j - 1f);
                        m.AddVertex(new Vector3(q.X, H(q) + lift, q.Y) - o, n, Pal.WithA(tint, 0f), LeafCell.At(cell, i * 0.5f, j * 0.5f));
                    }
                for (int j = 0; j < 2; j++)
                    for (int i = 0; i < 2; i++)
                    {
                        int k = first + j * 3 + i;
                        m.AddQuad(m.LeafMat, k, k + 3, k + 4, k + 1);
                    }
            }

            private void Flower(Vector2 q, FlowerKind k)
            {
                if (!Dry(q, 0.4f) || Off(q) < 0.15f || TrailD(q) < 0.3f || _m.OnCrossing(q)) return;
                Add(new SceneryItem { Kind = PropKind.Flower, Slot = "Flower_" + k, Seed = 9600 + (int)k * 8 + _rnd.Int(8), Pos = G(q, -0.01f), Flower = k, Yaw = _rnd.Range(0f, 360f), Scale = _rnd.Range(0.85f, 1.2f), Inside = true }, 0f);
            }

            private void Mushroom(Vector2 q, float scale)
            {
                if (!Dry(q, 0.5f) || Off(q) < 0.2f || TrailD(q) < 0.3f) return;
                Add(new SceneryItem { Kind = PropKind.Mushroom, Slot = "Plant_Mushroom", Seed = 9700 + _rnd.Int(6), Pos = G(q, -0.005f), Yaw = _rnd.Range(0f, 360f), Scale = (float)Math.Round(scale * 10f) / 10f, Inside = true }, 0f);
            }

            private void Mushrooms() => Scatter(WalkZone.Pine, 34, 0.2f, 7f, 0.1f, (q, off) => Mushroom(q, _rnd.Range(0.8f, 1.4f)), 1.2f);

            // ---------------------------------------------------------- cây nước

            private void Reeds(Vector2 q, float scale)
            {
                if (Off(q) < 0.45f || TrailD(q) < 0.6f || _m.OnCrossing(q) || !Clear(q, 0.15f)) return;
                Add(new SceneryItem { Kind = PropKind.Reeds, Slot = "Plant_Reeds", Seed = 9800 + _rnd.Int(6), Pos = G(q, -0.02f), Yaw = _rnd.Range(0f, 360f), Scale = (float)Math.Round(scale * 10f) / 10f, Inside = true }, 0f);
            }

            private void WaterPlants()
            {
                // lau sậy + diên vĩ thành đám quanh ao, chừa phía ghế và cầu ao cho thoáng
                for (int i = 0; i < 9; i++)
                {
                    float a = _rnd.Range(0f, 2f * Pi);
                    var d = new Vector2((float)Math.Cos(a), (float)Math.Sin(a));
                    Vector2 q = _m.PondCenter + d * (_m.PondRadius + _rnd.Range(-0.3f, 0.3f)), t = new Vector2(-d.Y, d.X);
                    if (InView(q)) continue;
                    for (int k = 0; k < 3; k++) Reeds(q + t * _rnd.Range(-0.9f, 0.9f), _rnd.Range(0.8f, 1.2f));
                    Drift(ClumpKind.Iris, q + d * 0.5f, t, 2.4f, 0.7f, 5, 1.05f, 0.05f);
                }
                // bờ suối: từng đám lau, xen dương xỉ + diên vĩ + ngọc trâm phủ mép nước
                for (float along = 5f; along < 185f; along += _rnd.Range(1.5f, 3.4f))
                {
                    Vector2 p = PolylinePoint(_m.Stream, along, out Vector2 dir);
                    if (p.X > InX1 - 4f) break;
                    Vector2 side = new Vector2(-dir.Y, dir.X) * (_rnd.Chance(0.5f) ? 1f : -1f);
                    float r = _rnd.Next(), hw = _m.StreamHalfAt(along);
                    if (r < 0.2f)
                        for (int k = _rnd.Int(3) + 2; k > 0; k--) Reeds(p + side * (hw + _rnd.Range(-0.1f, 0.35f)) + dir * _rnd.Range(-0.8f, 0.8f), _rnd.Range(0.7f, 1.1f));
                    else Drift(r < 0.5f ? ClumpKind.Fern : r < 0.72f ? ClumpKind.Iris : r < 0.84f ? ClumpKind.Hosta : ClumpKind.Wild, p + side * (hw + 0.5f), dir, 2.8f, 0.8f, 4 + _rnd.Int(4), 1.1f, 0.08f);
                }
                // lá súng trên ao, tụ phía xa cầu ao
                int lilies = 0;
                for (int tries = 0; tries < 300 && lilies < 18; tries++)
                {
                    Vector2 q = _m.PondCenter + _rnd.InDisc() * (_m.PondRadius - 0.8f);
                    bool clash = NearDeck(q, 0.7f);
                    foreach (SceneryItem o in _s.Items)
                        if (o.Kind == PropKind.LilyPad && Vector2.Distance(q, new Vector2(o.Pos.X, o.Pos.Z)) < 0.42f) { clash = true; break; }
                    if (clash) continue;
                    Add(new SceneryItem
                    {
                        Kind = PropKind.LilyPad, Slot = "Plant_LilyPad", Seed = 9850 + lilies % 5, Pos = new Vector3(q.X, _m.PondLevel, q.Y), Yaw = _rnd.Range(0f, 360f),
                        Scale = _rnd.Range(0.18f, 0.28f), Flag = lilies % 4 == 1, Inside = true,
                    }, 0f);
                    lilies++;
                }
                for (int i = 0; i < 9; i++)   // bèo tấm dạt vào bờ
                {
                    float a = _rnd.Range(0f, 2f * Pi);
                    Vector2 q = _m.PondCenter + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * (_m.PondRadius - _rnd.Range(0.5f, 1.1f));
                    if (NearDeck(q, 0.7f)) continue;
                    Add(new SceneryItem { Kind = PropKind.Clump, Slot = "Clump_Duckweed", Clump = ClumpKind.Duckweed, Seed = 6000 + (int)ClumpKind.Duckweed * 100 + _rnd.Int(4), Pos = new Vector3(q.X, _m.PondLevel - 0.022f, q.Y), Yaw = _rnd.Range(0f, 360f), Scale = _rnd.Range(0.8f, 1.3f), Inside = true }, 0f);
                }
                if (!Has("Walk_Lotus")) return;
                for (int i = 0; i < WalkNookProps.LotusCount; i++)   // 3 khóm sen nở trên ao (có file)
                {
                    Vector2 q = WalkNookProps.LotusAt(_m, i);
                    Place("Walk_Lotus", new Vector3(q.X, _m.PondLevel - 0.02f, q.Y), 90f + i * 137f);
                }
            }

            private bool NearDeck(Vector2 q, float r)
            {
                foreach (WalkDeck d in _m.Decks)
                    if (SegmentDistance(q, d.A, d.B, out _) < d.Width * 0.5f + r) return true;
                return false;
            }

            // ---------------------------------------------------------- rừng xa

            /// <summary>Rừng xa trên đồi bao quanh (cây xa rẻ máy): thông phía bắc và phía sau rừng thông, lùm lá rộng xen anh đào các phía khác.</summary>
            private void FarTrees()
            {
                foreach ((float u, float w, TreeKind k, float sc) in new[]
                {
                    (52f, -13.5f, TreeKind.Oak, 1.5f), (54f, -11f, TreeKind.Oak, 1.3f), (49f, -17f, TreeKind.Willow, 1.2f), (53f, 2f, TreeKind.Birch, 1.4f), (52.5f, 17.5f, TreeKind.Cherry, 1.6f), (50f, 20.5f, TreeKind.Cherry, 1.4f),
                    (46f, 27f, TreeKind.Oak, 1.6f), (58f, -33f, TreeKind.Pine, 1.7f), (66f, -34f, TreeKind.Pine, 1.9f), (76f, -36f, TreeKind.Pine, 1.8f), (60f, 33f, TreeKind.Oak, 1.7f), (70f, 35f, TreeKind.Pine, 1.9f),
                    (103f, -14f, TreeKind.Pine, 1.8f), (105f, -4f, TreeKind.Oak, 1.8f), (104f, 9f, TreeKind.Pine, 2f), (106f, 19f, TreeKind.Oak, 1.7f), (30f, -27f, TreeKind.Oak, 1.5f), (27f, 27f, TreeKind.Birch, 1.5f),
                })
                {
                    Vector2 q = WalkValley.At(u, w);
                    Add(new SceneryItem
                    {
                        Kind = PropKind.FarTree, Slot = k == TreeKind.Pine ? "FarTree_Pine" : "FarTree_Broadleaf", Seed = 700 + _rnd.Int(40) + (int)(k == TreeKind.Willow ? TreeKind.Oak : k) * 60,
                        Pos = new Vector3(q.X, FarSurface(_m, q.X, q.Y) - 0.3f, q.Y), Scale = sc, Tree = k == TreeKind.Willow ? TreeKind.Oak : k, Yaw = _rnd.Range(0f, 360f),
                    }, 0f);
                }
                for (int tries = 0, n = 0; tries < 14000 && n < 360; tries++)
                {
                    var q = new Vector2(_rnd.Range(-200f, 180f), _rnd.Range(-90f, 260f));
                    bool inBox = q.X > InX0 + 6f && q.X < InX1 - 6f && q.Y > InZ0 + 6f && q.Y < InZ1 - 6f;
                    float dp = PathD(q), pine = WalkZones.Pine(_m, q.X, q.Y);
                    if (inBox && !(pine > 0.4f && dp > 19f) && q.Y < 132f) continue;
                    if (dp < 14f || !Clear(q, 2f)) continue;
                    if (q.Y < 0f && Math.Abs(q.X) < 30f) continue;   // sau cổng vườn: trống
                    if (InVista(q, _m.Nooks[(int)NookAct.Cairn].At, WalkNookProps.Dir(_m.Nooks[(int)NookAct.Cairn]), 74f, 0.76f) || InVista(q, _m.Nodes[3].At, new Vector2(0.717f, -0.697f), 40f, 0.8f)) continue;
                    float forest = Fbm(q.X * 0.02f, q.Y * 0.02f, 2, 837) + Smooth(120f, 170f, q.Y) * 0.4f + (inBox ? 0.35f : 0f);
                    if (_rnd.Next() > Smooth(0.35f, 0.75f, forest)) continue;
                    if (!Dry(q, 2f)) continue;
                    bool conifer = q.Y > 112f || pine > 0.3f || _rnd.Chance(0.22f);
                    TreeKind k = conifer ? TreeKind.Pine : _rnd.Chance(0.1f) ? TreeKind.Cherry : _rnd.Chance(0.2f) ? TreeKind.Birch : TreeKind.Oak;
                    Add(new SceneryItem
                    {
                        Kind = PropKind.FarTree, Slot = conifer ? "FarTree_Pine" : "FarTree_Broadleaf", Seed = 700 + _rnd.Int(40) + (int)k * 60,
                        Pos = new Vector3(q.X, (inBox ? _m.Raw(q.X, q.Y) : FarSurface(_m, q.X, q.Y)) - 0.3f, q.Y), Scale = (float)Math.Round(_rnd.Range(1.4f, conifer ? 2.4f : 2.1f) * 10f) / 10f, Tree = k, Yaw = _rnd.Range(0f, 360f),
                    }, 0f);
                    n++;
                }
            }
        }
    }
}
