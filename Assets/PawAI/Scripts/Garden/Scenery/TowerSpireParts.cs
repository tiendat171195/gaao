using System;
using System.Collections.Generic;
using System.Numerics;
using Noise3 = PawAI.Pet.Noise;
using static PawAI.Garden.Scenery.ArenaKit;
using static PawAI.Garden.Scenery.TowerSpireMath;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    /// <summary>Phần còn lại của tháp 3D: sân thượng trùm, bậc nhảy, đảo dưới chân tháp, chóp tháp, phông trời.</summary>
    public static partial class TowerSpire
    {
        /// <summary>Nửa rộng cổng trùm, chỗ bắt đầu cong, bề dày khung.</summary>
        private const float GateHalf = 0.76f, GateSpring = 1.12f, GateBand = 0.3f;

        private sealed partial class Builder
        {
            // ------------------------------------------------------------------ bậc nhảy

            /// <summary>Các hòn đá bay nối tầng trước lên tầng này (như đường chấm của bản đồ màn chơi): bé nhảy theo đường này.</summary>
            private void Hops(int floor, int k)
            {
                Vector3[] path = Path(floor);
                Vector4 glow = C(_look.GlowA);
                for (int i = 0; i < path.Length; i++)
                {
                    float r = 0.23f * (0.9f + 0.25f * Rand(floor, i, 851)), yaw = Rand(floor, i, 852) * 360f;
                    Vector3 p = path[i];
                    var ex = new Vector4(_st.Gloss * 0.5f, 0f, 0f, 0.6f);
                    Vector4 top = Pal.Mul(_st.StoneA, 1.3f + 0.2f * Rand(floor, i, 854)), low = Pal.Mul(_st.StoneB, 0.95f);
                    // phiến tròn vát mép, dưới lồi như đáy bát
                    Shapes.Lathe(_m, SceneryMat.Solid, Shapes.Place(p, yaw), new[] { new Vector2(0.01f, -0.24f), new Vector2(r * 0.55f, -0.2f), new Vector2(r * 0.92f, -0.115f), new Vector2(r, -0.03f), new Vector2(r * 0.93f, 0f), new Vector2(0.001f, 0f) }, 9,
                                 (q, n) => Pal.WithA(q.Y > -0.02f ? top : Pal.Lerp(Pal.Mul(low, 0.5f), Pal.Mul(top, 0.92f), Smooth(-0.22f, -0.02f, q.Y)), 0f), ex);
                    int from = _m.VertexCount;
                    var one = new MeshData();
                    Ring(one, r * 0.64f, 0.036f, 0f, 9, glow, 0f, 0f);
                    _m.Append(one, Matrix4x4.CreateTranslation(p + new Vector3(0f, 0.008f, 0f)));
                    for (int q = from; q < _m.VertexCount; q++) _m.Extra[q] = new Vector4(0f, 1.6f, 0f, 0f);
                }
            }

            // ------------------------------------------------------------------ sân thượng trùm

            private void Terrace(int floor, int k, SpireFloor f)
            {
                float a = Angle(floor), h = HeightOf(floor);
                Vector3 o = Dir(a), t = Tangent(a), at = o * BalconyR + new Vector3(0f, h + 0.03f, 0f);
                int from = _m.VertexCount;
                Vector4 tint = f.Tint != null ? C(f.Tint) : C("#FF5468"), red = C("#A8213A"), iron = C("#3A2F3C");
                var extra = new Vector4(_st.Gloss, 0f, 0f, 0.85f);
                const int slabs = 20;
                for (int i = 0; i < slabs; i++)   // sàn vòng quanh tháp
                {
                    float a0 = a + (i - 0.5f) / slabs * 2f * Pi, a1 = a0 + 2f * Pi / slabs;
                    bool under = i <= 1 || i >= slabs - 1;   // nằm dưới ban công
                    if (!under) Slab(_m, WallR - 0.06f, TerraceR - 0.24f, a0, a1, 0.026f, h, default, 0.026f, 0.1f, 2, 1, Stone(Pal.Mul(_st.StoneA, 0.88f + 0.3f * Rand(i, floor, 861)), i), extra);
                    Slab(_m, TerraceR - 0.26f, TerraceR, a0, a1, 0.026f, h + 0.05f, default, 0.034f, 0.3f, 2, 1, Stone(Pal.Mul(_st.Curb, 0.92f + 0.22f * Rand(i, floor, 862)), i + 30), extra);
                    if (i % 2 == 0 && !under)   // răng tường
                        Shapes.RoundedBox(_m, SceneryMat.Solid, Shapes.Place(Dir((a0 + a1) * 0.5f) * (TerraceR - 0.13f) + new Vector3(0f, h + 0.2f, 0f), YawOut((a0 + a1) * 0.5f)), new Vector3(0.44f, 0.34f, 0.19f), Stone(_st.Curb, i + 60), 0f, extra);
                }
                // gờ đỡ dưới sàn + con sơn
                Moulding(h, new[] { new Vector2(WallR - 0.02f, -1f), new Vector2(WallR + 0.16f, -0.9f), new Vector2(WallR + 0.2f, -0.72f), new Vector2(TerraceR - 0.34f, -0.42f), new Vector2(TerraceR - 0.1f, -0.36f), new Vector2(TerraceR - 0.07f, -0.24f) }, 63, Pal.Mul(_st.Curb, 0.8f));
                for (int i = 0; i < 20; i++)
                {
                    float q = a + (i + 0.5f) / 20f * 2f * Pi;
                    Shapes.RoundedBox(_m, SceneryMat.Solid, Shapes.Place(Dir(q) * (TerraceR - 0.36f) + new Vector3(0f, h - 0.5f, 0f), YawOut(q), 1f, 26f), new Vector3(0.17f, 0.24f, 0.56f), Stone(_st.StoneB, i + 80), 0f, extra);
                }
                var top = new MeshData();
                Disc(top, BalconyS, floor, tint, f.State, 20);
                Emblem(top, _b, BalconyS * 0.3f, 0.012f, tint, f.State == SpireState.Locked ? 0.55f : 1.25f, 0.045f);
                _m.Append(top, Shapes.Place(at, YawOut(a)));
                Corbel(at, a, BalconyS, 2f, floor, 20);
                Gems(at, a, BalconyS, 6, tint, f.State == SpireState.Locked ? 0.6f : 1.6f);
                Plaque(at, a, BalconyS, floor, f);
                BossGate(a, h, floor, f, red, iron);
                for (int s = -1; s <= 1; s += 2)
                {
                    Vector3 p = at + o * 0.1f + t * (s * (BalconyS - 0.2f));
                    Vector3 fire = Brazier(_m, p, 0.82f, iron, false, 1.7f);
                    if (f.State != SpireState.Locked)
                    {
                        _s.Flames.Add(new Vector4(fire, 1f));
                        Flame(fire - new Vector3(0f, 0.05f, 0f), 0.78f, C("#FF7A2E"), 1.35f);
                        Glow(fire + new Vector3(0f, 0.2f, 0f), 2.3f, 0f, 1.2f);
                    }
                    Banner(a + s * 0.62f, h + 2.75f, 0.62f, 1.95f, red, 1f);
                }
                Chest(at + o * 0.35f - t * 0.88f, a - 0.45f, f.State == SpireState.Cleared);
                Hops(floor, k);
                Tag(_m, from, k);
                // cờ đỏ rủ dưới sân thượng quanh tháp: nhìn từ tầng thường cũng biết trên kia là trùm
                from = _m.VertexCount;
                for (int i = 1; i < 10; i++)
                    if (i % 2 == 1) Banner(a + i * Turn, h - 0.42f, 0.5f, 1.35f, red, 0.8f, TerraceR + 0.02f);
                Tag(_m, from, k);
                Dark(new Vector3(0f, h - 0.5f, 0f), TerraceR + 0.2f, 0.62f);
            }

            /// <summary>Cổng lớn sau lưng trùm: khung vòm 2 lớp, sừng, ngọc đỏ, màng xoáy (hoặc song sắt + ổ khóa).</summary>
            private void BossGate(float a, float h, int floor, SpireFloor f, Vector4 red, Vector4 iron)
            {
                Frame w = Frame.Wall(a, h);
                ArchFrame(_m, w, GateHalf, GateSpring, GateBand, 0.34f, 4, 9, Pal.Mul(_st.Curb, 1.1f), floor * 17, 1.5f);
                for (int s = -1; s <= 1; s += 2)   // 2 trụ ngoài + sừng cong
                {
                    float x = s * (GateHalf + GateBand + 0.16f);
                    for (int i = 0; i < 3; i++) Brick(_m, w, Rect(x - 0.15f + 0.02f * i, 0.55f * i + 0.01f, x + 0.15f - 0.02f * i, 0.55f * (i + 1) - 0.01f), -0.02f, 0.4f - 0.03f * i, 0.035f, Pal.Mul(_st.StoneA, 0.95f + 0.15f * Rand(i, floor + s, 865)), _ex, 0.3f * _st.Cover0);
                    Gem(_m, w.P(x, 1.84f, 0.2f), w.N(x, 1f, 0f, 0f), Vector3.UnitY, 0.1f, 0.17f, C("#FF4860"), 1.4f);
                    var path = new List<Vector3>();
                    var rad = new List<float>();
                    for (int i = 0; i <= 7; i++)
                    {
                        float q = i / 7f, r = GateHalf + GateBand + 0.02f;
                        float ang = Lerp(58f, 24f, q) * Pi / 180f;
                        path.Add(w.P(s * ((float)Math.Cos(ang) * r + 0.42f * q * q * (1f - 0.5f * q)), GateSpring + (float)Math.Sin(ang) * r * (1f - 0.1f * q) + 1.15f * q * q, 0.16f + 0.3f * (float)Math.Sin(q * Pi * 0.8f)));
                        rad.Add(0.15f * (1f - q) + 0.012f);
                    }
                    Shapes.Tube(_m, SceneryMat.Solid, path, rad, 7, (p, n) => Pal.WithA(Pal.Lerp(C("#4A3B45"), C("#E9DCC4"), Smooth(0.1f, 0.95f, p.Y)), 0f), extra: new Vector4(0.4f, 0f, 0f, 0.5f));
                }
                Gem(_m, w.P(0f, GateSpring + GateHalf + 0.24f, 0.44f), Tangent(a), Vector3.UnitY, 0.17f, 0.24f, C("#FF3F5C"), 1.8f);
                // ruột cổng: nền tối + màng xoáy
                List<Vector2> shape = ArchShape(GateHalf, GateSpring, 10);
                Pane(_m, w, shape, new Vector2(0f, 0.7f), -0.02f, p => C("#150A18"), p => 0.2f);
                Vector2 Uv(Vector2 p) => new Vector2(0.5f + p.X / (2f * GateHalf), p.Y / (GateSpring + GateHalf));
                Vector3 n1 = Dir(a);
                int c = _s.Gate.AddVertex(w.P(0f, 0.92f, 0.03f), n1, Vector4.One, Uv(new Vector2(0f, 0.92f))), first = _s.Gate.VertexCount;
                foreach (Vector2 p in shape) _s.Gate.AddVertex(w.P(p.X, p.Y, 0.03f), n1, Vector4.One, Uv(p));
                for (int i = 0; i < shape.Count; i++) _s.Gate.AddTri(SceneryMat.Glow, c, first + i, first + (i + 1) % shape.Count);
                if (f.State != SpireState.Locked)
                {
                    bool now = f.State == SpireState.Current;
                    Vector4 aura = C(now ? "#FF5A6E" : _look.GlowA);
                    Halo(w.P(0f, 1.15f, 0.05f), 3.1f, 3.1f, 6, aura, now ? 1.15f : 0.4f);
                    Halo(w.P(0f, 1f, 0.2f), 1.8f, 2f, 0, aura, now ? 0.85f : 0.45f);
                    Glow(w.P(0f, 0.9f, 0.7f), 2.6f, 1.1f, 0f);
                    return;
                }
                var ex = new Vector4(0.45f, 0f, 0f, 0.4f);
                for (int i = -2; i <= 2; i++)   // song sắt
                {
                    float x = i * 0.28f, y = GateSpring + (float)Math.Sqrt(Math.Max(0f, GateHalf * GateHalf - x * x)) - 0.02f;
                    Brick(_m, w, Rect(x - 0.035f, 0f, x + 0.035f, y), 0.05f, 0.13f, 0.02f, _iron, ex);
                }
                foreach (float y in new[] { 0.35f, 0.95f, 1.45f }) Brick(_m, w, Rect(-GateHalf + 0.03f, y - 0.035f, GateHalf - 0.03f, y + 0.035f), 0.08f, 0.15f, 0.015f, _iron, ex);
                Padlock(w, 0f, 0.82f, 0.14f, 1.75f);
            }

            private void Padlock(in Frame w, float x, float y, float z, float s)
            {
                Brick(_m, w, new[] { new Vector2(x - 0.12f * s, y - 0.09f * s), new Vector2(x, y - 0.115f * s), new Vector2(x + 0.12f * s, y - 0.09f * s), new Vector2(x + 0.12f * s, y + 0.09f * s), new Vector2(x - 0.12f * s, y + 0.09f * s) },
                      z - 0.02f, z + 0.09f * s, 0.025f * s, _brass, new Vector4(0.8f, 0f, 0f, 0f), 0f, 0.35f);
                var arc = new List<Vector3>();
                var rad = new List<float>();
                for (int i = 0; i <= 6; i++)
                {
                    float t = Pi * i / 6f;
                    arc.Add(w.P(x + (float)Math.Cos(t) * 0.078f * s, y + 0.08f * s + (float)Math.Sin(t) * 0.13f * s, z + 0.04f * s));
                    rad.Add(0.02f * s);
                }
                Shapes.Tube(_m, SceneryMat.Solid, arc, rad, 5, Shapes.Flat(C("#C9C6D4")), extra: new Vector4(0.8f, 0.1f, 0f, 0f));
                Brick(_m, w, Rect(x - 0.018f * s, y - 0.06f * s, x + 0.018f * s, y + 0.02f * s), z + 0.08f * s, z + 0.098f * s, 0.003f, C("#2A2030"), default);
            }

            /// <summary>Rương thưởng trên ban công trùm: khép + hắt vàng khi chưa lấy, mở nắp khi đã lấy.</summary>
            private void Chest(Vector3 at, float a, bool open)
            {
                const float s = 1.75f;
                var tint = new Vector4(0.62f, 0.5f, 0.42f, 1f);
                Matrix4x4 xf = Shapes.Place(at + new Vector3(0f, 0.01f, 0f), YawOut(a), s);
                _m.Append(DigSpotGen.Chest(3), xf, tint);
                Matrix4x4 lid = Matrix4x4.CreateRotationX(open ? -1.75f : 0f) * Matrix4x4.CreateTranslation(0f, DigSpotGen.ChestH, -DigSpotGen.ChestD * 0.5f) * xf;
                _m.Append(DigSpotGen.ChestLid(3), lid, tint);
                if (open) return;
                Halo(at + new Vector3(0f, 0.42f, 0f), 0.62f, 0.55f, 0, _gold, 0.7f);
                Halo(at + new Vector3(0f, 0.45f, 0f), 0.85f, 0.85f, 6, _gold, 1f);
                Halo(at + new Vector3(0.05f, 0.72f, 0f), 0.2f, 0.2f, 3, C("#FFF0B8"), 2.2f);
                Glow(at + new Vector3(0f, 0.6f, 0f), 1.1f, 0f, 0.7f);
            }

            /// <summary>Cờ treo trên tường (hoặc rủ dưới mép sân thượng nếu có `radius`): vải đỏ, viền vàng, biểu tượng chủ đề. Lay theo gió.</summary>
            private void Banner(float a, float y, float width, float len, Vector4 cloth, float emblem, float radius = 0f)
            {
                float r = radius > 0f ? radius : WallR + 0.16f;
                Frame w = Frame.Upright(Dir(a) * r + new Vector3(0f, y, 0f), a);
                var ex = new Vector4(0.5f, 0f, 0f, 0.3f);
                Shapes.Tube(_m, SceneryMat.Solid, new[] { w.P(-width * 0.62f, 0f, 0.02f), w.P(width * 0.62f, 0f, 0.02f) }, new[] { 0.028f, 0.028f }, 5, Shapes.Flat(_gold), capStart: true, extra: ex);
                const int rows = 5, cols = 4;
                int start = _m.VertexCount;
                for (int j = 0; j <= rows; j++)
                for (int i = 0; i <= cols; i++)
                {
                    float t = j / (float)rows, u = i / (float)cols * 2f - 1f, tail = j == rows ? 0.2f * width / 0.5f * (1f - Math.Abs(u)) : 0f;
                    bool edge = i == 0 || i == cols || j == rows;
                    Vector4 c = edge ? _gold : Pal.Mul(cloth, 1.12f - 0.4f * t + 0.12f * (float)Math.Cos(u * 7f));
                    _m.AddVertex(w.P(u * width * 0.5f, -len * t + tail, 0.05f + 0.035f * (float)Math.Sin(t * 5f + u * 2f)), w.N(0f, 0f, 0.5f, 1f), Pal.WithA(c, t * 0.22f), default, new Vector4(0.1f, edge ? 0.3f : 0.12f, 0f, 0f));
                }
                for (int j = 0; j < rows; j++)
                for (int i = 0; i < cols; i++)
                {
                    int q = start + j * (cols + 1) + i;
                    _m.AddQuad(SceneryMat.Grass, q, q + cols + 1, q + cols + 2, q + 1);
                }
                var mark = new MeshData();
                Emblem(mark, _b, width * 0.3f * emblem, 0f, _gold, 0.9f, 0.05f);
                int from = _m.VertexCount;
                _m.Append(mark, w.OnFace(0f, -len * 0.42f, 0.11f, 1f));
                for (int i = from; i < _m.VertexCount; i++) _m.Col[i] = Pal.WithA(_m.Col[i], 0.09f);
            }

            /// <summary>Biểu tượng chủ đề bằng nét tự sáng, bán kính `r`, trên mặt XZ (z+ = lên).</summary>
            private static void Emblem(MeshData m, int theme, float r, float y, Vector4 col, float emit, float width)
            {
                int from = m.VertexCount;
                foreach ((Vector2[] pts, bool closed, float w) in TowerArenaScenery.Builder.Emblem(theme))
                {
                    var p = new Vector2[pts.Length];
                    for (int i = 0; i < p.Length; i++) p[i] = pts[i] * r;
                    Strip(m, p, Math.Max(width * 0.55f, w * r), y, closed, col, 0f, 0f);
                }
                for (int i = from; i < m.VertexCount; i++) m.Extra[i] = new Vector4(0f, emit, 0f, 0f);
            }

            // ------------------------------------------------------------------ chân tháp

            public TowerSpirePart Ground()
            {
                Vector4 grass = C("#3F7446"), dry = C("#5F9155"), rock = C("#6A6478"), soil = C("#5B4A48"), path = C("#A79FB4");
                float A0 = Angle(0);
                // mặt đảo: cỏ + lối đá, mép lượn
                float Edge(float a) => 7.4f + 1.5f * (Noise3.Fbm(new Vector3((float)Math.Cos(a) * 1.3f + 5f, 2f, (float)Math.Sin(a) * 1.3f), 3) - 0.5f) * 2f;
                float Y(float x, float z)
                {
                    float r = (float)Math.Sqrt(x * x + z * z);
                    return -0.02f + 0.22f * (Fbm(x * 0.4f, z * 0.4f, 3, 71) - 0.5f) * Smooth(2.6f, 4.5f, r) - 0.55f * Smooth(5.6f, 8.6f, r);
                }
                const int seg = 44, rings = 9;
                int start = _m.VertexCount;
                for (int j = 0; j <= rings; j++)
                for (int i = 0; i <= seg; i++)
                {
                    float a = i / (float)seg * 2f * Pi, r = Lerp(WallR - 0.2f, Edge(a), (float)Math.Pow(j / (float)rings, 0.85));
                    float x = (float)Math.Cos(a) * r, z = (float)Math.Sin(a) * r;
                    float n = Fbm(x * 0.8f + 3f, z * 0.8f, 3, 73), lane = PathWeight(x, z, A0);
                    Vector4 c = Pal.Lerp(grass, dry, Smooth(0.35f, 0.75f, n));
                    c = Pal.Lerp(c, Pal.Mul(path, 0.8f + 0.4f * n), lane);
                    c = Pal.Mul(c, 1f - 0.3f * Smooth(3.2f, WallR, r));
                    _m.AddVertex(new Vector3(x, Y(x, z), z), Vector3.UnitY, Pal.WithA(c, 0f), default, new Vector4(0.05f, 0f, 0f, 0.4f));
                }
                Grid(start, seg, rings);
                // vách đá thả xuống
                start = _m.VertexCount;
                (float k, float y)[] cliff = { (1f, 0f), (1.03f, -0.35f), (0.94f, -1.2f), (0.98f, -2f), (0.78f, -3.4f), (0.8f, -4.2f), (0.52f, -6.2f), (0.3f, -8.4f), (0.06f, -10.5f) };
                for (int j = 0; j < cliff.Length; j++)
                for (int i = 0; i <= seg; i++)
                {
                    float a = i / (float)seg * 2f * Pi, bump = 1f + 0.16f * (Noise3.Fbm(new Vector3((float)Math.Cos(a) * 2.4f, cliff[j].y * 0.6f, (float)Math.Sin(a) * 2.4f), 3) - 0.5f) * (j == 0 ? 0f : 2f);
                    float r = Edge(a) * cliff[j].k * bump;
                    var p = new Vector3((float)Math.Cos(a) * r, 0f, (float)Math.Sin(a) * r);
                    p.Y = (j == 0 ? Y(p.X, p.Z) : cliff[j].y - 0.5f);
                    Vector4 c = j == 0 ? Pal.Mul(grass, 0.85f) : j == 1 ? Pal.Lerp(grass, soil, 0.5f) : Pal.Mul(rock, 0.55f + 0.5f * Noise3.Fbm(p * 0.9f, 3));
                    _m.AddVertex(p, Vector3.Normalize(new Vector3(p.X, j < 2 ? 1.5f : -1.2f, p.Z)), Pal.WithA(c, 0f), default, new Vector4(0.05f, 0f, 0f, 0.9f));
                }
                for (int j = 0; j + 1 < cliff.Length; j++)
                for (int i = 0; i < seg; i++)
                {
                    int q = start + j * (seg + 1) + i;
                    Vector3 o = Dir((i + 0.5f) / seg * 2f * Pi);
                    TriOut(_m, SceneryMat.Solid, q, q + 1, q + seg + 2, o);
                    TriOut(_m, SceneryMat.Solid, q, q + seg + 2, q + seg + 1, o);
                }
                // bệ chân tháp 2 bậc + lối lát đá
                for (int j = 0; j < 2; j++)
                {
                    const int n = 24;
                    for (int i = 0; i < n; i++)
                        Slab(_m, WallR - 0.1f, WallR + 0.62f - 0.3f * j, (i + j * 0.5f) / n * 2f * Pi, (i + 1 + j * 0.5f) / n * 2f * Pi, 0.02f, 0.14f + 0.15f * j, default, 0.03f, 0.25f, 2, 1, Stone(Pal.Mul(_st.Curb, 0.9f + 0.2f * Rand(i, j, 871)), i + j * 30), _ex);
                }
                for (int i = 0; i < 16; i++)
                {
                    float r = 2.95f + i * 0.3f, off = (Rand(i, 1, 872) - 0.5f) * 0.55f;
                    Vector3 p = Dir(A0) * r + Tangent(A0) * (off + (i % 2 == 0 ? 0.26f : -0.26f));
                    p.Y = Y(p.X, p.Z) + 0.02f;
                    Prism(_m, Shapes.Place(p, Rand(i, 2, 873) * 360f), 7, 0.29f, 0.27f, 0.05f, 0f, Shapes.Flat(Pal.Mul(path, 0.6f)), Stone(Pal.Mul(path, 1.05f), i), _ex, 0.1f);
                }
                Entrance(A0);
                // cây, bụi, đá, đèn
                foreach (Vector3 q in new[] { new Vector3(1.15f, 5.6f, 2.5f), new Vector3(-1f, 5.9f, 2.9f), new Vector3(2.1f, 6.1f, 2.7f), new Vector3(-2f, 5.6f, 2.3f), new Vector3(3f, 5.9f, 3f) })
                {
                    Vector3 p = Dir(A0 + q.X) * q.Y;
                    p.Y = Y(p.X, p.Z);
                    Tree(p, q.Z, (int)(q.Z * 100f));
                }
                for (int i = 0; i < 16; i++)
                {
                    float a = A0 + (i % 2 == 0 ? 1f : -1f) * (0.42f + 0.17f * i), r = _rng.Range(3.7f, 6.6f);
                    Vector3 p = Dir(a) * r;
                    p.Y = Y(p.X, p.Z) - 0.05f;
                    if (i % 3 == 0) Boulder(_m, p, new Vector3(_rng.Range(0.4f, 0.9f), _rng.Range(0.35f, 0.7f), _rng.Range(0.4f, 0.8f)), i * 7, rock, grass, 0.6f, i * 40f);
                    else Bush(p, _rng.Range(0.28f, 0.5f), i, C("#3F7A48"), i % 3 == 1 ? C("#FFD3E4") : C("#FFE27A"));
                }
                foreach (float s in new[] { -0.32f, 0.32f })
                {
                    Vector3 p = Dir(A0 + s) * 4.1f;
                    p.Y = Y(p.X, p.Z);
                    Vector3 lamp = StoneLantern(_m, p, 1.15f, _st.Curb, grass, 0.3f, true, 1.7f);
                    Halo(lamp, 0.7f, 0.7f, 0, C("#FFC46A"), 0.8f);
                    Glow(lamp, 2.2f, 0f, 1f);
                }
                foreach (float s in new[] { -0.52f, 1f }) Pennant(_m, Dir(A0 + s) * 5.4f + new Vector3(0f, -0.1f, 0f), 2.3f, 1.1f, 100f, _wood, C("#7A4FD0"), _gold);
                Bake(_m);
                return _s;
            }

            private static float PathWeight(float x, float z, float a)
            {
                Vector3 d = Dir(a), t = Tangent(a);
                float along = x * d.X + z * d.Z, side = Math.Abs(x * t.X + z * t.Z + 0.25f * (float)Math.Sin(along * 1.3f));
                return along < 1f ? 0f : Smooth(0.95f, 0.5f, side);
            }

            private void Grid(int start, int seg, int rings)
            {
                for (int j = 0; j < rings; j++)
                for (int i = 0; i < seg; i++)
                {
                    int q = start + j * (seg + 1) + i;
                    TriOut(_m, SceneryMat.Solid, q, q + 1, q + seg + 2, Vector3.UnitY);
                    TriOut(_m, SceneryMat.Solid, q, q + seg + 2, q + seg + 1, Vector3.UnitY);
                }
            }

            /// <summary>Cửa chính dưới đất: vòm lớn, 2 cánh gỗ mở, ánh ấm, bảng tên.</summary>
            private void Entrance(float a)
            {
                Frame w = Frame.Wall(a, 0.1f);
                ArchFrame(_m, w, 0.74f, 1.02f, 0.27f, 0.3f, 4, 9, Pal.Mul(_st.Curb, 1.1f), 5, 1.4f);
                Pane(_m, w, ArchShape(0.74f, 1.02f, 10), new Vector2(0f, 0.7f), 0.01f, p => Pal.Lerp(C("#FFE2A6"), C("#D9772F"), Smooth(0.1f, 1.5f, Math.Abs(p.X) + p.Y * 0.5f)), p => 1.5f);
                for (int s = -1; s <= 1; s += 2) Brick(_m, w, Rect(s < 0 ? -0.78f : 0.56f, 0.02f, s < 0 ? -0.56f : 0.78f, 1.22f), -0.02f, 0.2f, 0.02f, _wood, new Vector4(0.1f, 0f, 1f, 0f));
                Halo(w.P(0f, 0.8f, 0.6f), 1.7f, 1.7f, 0, C("#FFB25A"), 0.75f);
                Glow(w.P(0f, 0.8f, 0.6f), 2.6f, 0f, 1f);
                Gem(_m, w.P(0f, 1.98f, 0.34f), Tangent(a), Vector3.UnitY, 0.13f, 0.18f, _gold, 1.4f);
            }

            private void Tree(Vector3 at, float h, int seed)
            {
                var top = at + new Vector3(0.12f * h * (Rand(seed, 1, 881) - 0.5f), h * 0.62f, 0.12f * h * (Rand(seed, 2, 881) - 0.5f));
                Shapes.Tube(_m, SceneryMat.Solid, new[] { at - new Vector3(0f, 0.15f, 0f), Vector3.Lerp(at, top, 0.5f) + new Vector3(0.05f, 0f, 0f), top }, new[] { h * 0.075f, h * 0.05f, h * 0.035f }, 6, Shapes.Flat(C("#6B4A32")), extra: new Vector4(0.05f, 0f, 1f, 0f));
                Vector4 low = C("#2A5C46"), hi = C("#5F9E5A");
                for (int i = 0; i < 4; i++)
                {
                    float a = i * 2.2f + seed, r = h * (i == 0 ? 0.3f : 0.21f);
                    Vector3 c = top + (i == 0 ? new Vector3(0f, h * 0.12f, 0f) : new Vector3((float)Math.Cos(a) * h * 0.2f, h * (0.02f + 0.05f * i), (float)Math.Sin(a) * h * 0.2f));
                    Leafy(c, r, seed + i, low, hi);
                }
                Dark(at, h * 0.35f, 0.4f);
            }

            private void Leafy(Vector3 c, float r, int seed, Vector4 low, Vector4 hi)
            {
                var off = new Vector3(seed * 1.7f);
                Shapes.Ico(_m, SceneryMat.Solid, Matrix4x4.CreateTranslation(c), new Vector3(r, r * 0.86f, r), 1, d => 0.86f + 0.34f * Noise3.Fbm(d * 2.2f + off, 2),
                           (p, n) => Pal.WithA(Pal.Lerp(low, hi, Smooth(-0.7f, 0.9f, n.Y) * (0.75f + 0.5f * Noise3.Value(p * 6f + off))), 0f), smooth: r < 0.5f, extra: new Vector4(0.02f, 0f, 0f, 0f));
            }

            private void Bush(Vector3 at, float r, int seed, Vector4 leaf, Vector4 flower)
            {
                Leafy(at + new Vector3(0f, r * 0.6f, 0f), r, seed, Pal.Mul(leaf, 0.7f), Pal.Mul(leaf, 1.5f));
                for (int i = 0; i < 4; i++)
                {
                    float a = i * 1.7f + seed, e = 0.5f + 0.25f * (i % 3);
                    var n = Vector3.Normalize(new Vector3((float)Math.Cos(a), e, (float)Math.Sin(a)));
                    Spot(_m, at + new Vector3(0f, r * 0.6f, 0f) + n * r * 0.95f, n, 0.055f, flower, 0.25f);
                }
            }

            // ------------------------------------------------------------------ chóp tháp

            public TowerSpirePart Top()
            {
                float y0 = HeightOf(Floors), a0 = Angle(Floors);
                _holes.Add(new Vector4(a0, y0 - 0.1f, y0 + GateSpring + GateHalf * 0.95f, GateHalf + 0.03f));
                for (int i = 1; i < 10; i++)
                    if (i != 5) Window(a0 + i * Turn, y0 + 1.15f, i);
                Masonry(y0, y0 + 3.1f);
                float y = y0 + 3.1f;
                Vector4 roof = C("#3D4FA8"), roofHi = C("#6F8BE8"), trim = _gold;
                Moulding(y, new[] { new Vector2(WallR - 0.02f, -0.3f), new Vector2(WallR + 0.2f, -0.12f), new Vector2(WallR + 0.52f, 0.08f), new Vector2(WallR + 0.52f, 0.3f), new Vector2(WallR + 0.3f, 0.34f) }, 64);
                RoofCone(Vector3.UnitY * (y + 0.3f), WallR + 0.72f, 5.4f, 9, 26, roof, roofHi, trim);
                for (int i = 0; i < 4; i++)   // 4 tháp con quanh mép mái
                {
                    float a = a0 + Pi * 0.25f + i * Pi * 0.5f;
                    Vector3 c = Dir(a) * (WallR + 0.42f) + new Vector3(0f, y - 1f, 0f);
                    Shapes.Lathe(_m, SceneryMat.Solid, Shapes.Place(c), new[] { new Vector2(0.02f, -0.8f), new Vector2(0.4f, 0f), new Vector2(0.4f, 1.9f), new Vector2(0.5f, 2f), new Vector2(0.5f, 2.2f) }, 12, Stone(_st.StoneA, 90 + i), _ex);
                    RoofCone(c + new Vector3(0f, 2.2f, 0f), 0.6f, 1.7f, 4, 12, roof, roofHi, trim);
                    Frame w = Frame.Upright(c + Dir(a) * 0.4f + new Vector3(0f, 1.05f, 0f), a);
                    Pane(_m, w, ArchShape(0.11f, 0.3f, 5), new Vector2(0f, 0.2f), 0.012f, p => C("#FFD58A"), p => 1.6f);
                }
                // tinh thể đỉnh
                Vector3 tip = new Vector3(0f, y + 6.35f, 0f);
                Vector4 dark = C("#3B7FD8"), bright = C("#DDF3FF");
                Crystal(_m, tip - new Vector3(0f, 0.55f, 0f), Vector3.UnitY, 1.7f, 0.34f, 0.2f, dark, bright, 1.5f);
                for (int i = 0; i < 3; i++) Crystal(_m, tip - new Vector3(0f, 0.6f, 0f), Dir(i * 2.1f) * 0.75f + Vector3.UnitY, 0.95f, 0.2f, i, dark, bright, 1.2f);
                Halo(tip + new Vector3(0f, 0.4f, 0f), 2.8f, 2.8f, 0, C("#9FDCFF"), 1.3f);
                Halo(tip + new Vector3(0f, 0.5f, 0f), 1.5f, 1.5f, 3, C("#EAF8FF"), 2f);
                Bake(_m);
                return _s;
            }

            /// <summary>Mái nhọn lợp ngói từng hàng (mỗi hàng 1 vòng vảy chìa ra), gờ vàng ở chân mái.</summary>
            private void RoofCone(Vector3 at, float r, float h, int rows, int tiles, Vector4 low, Vector4 hi, Vector4 trim)
            {
                Shapes.Lathe(_m, SceneryMat.Solid, Shapes.Place(at), new[] { new Vector2(r * 0.9f, -0.06f), new Vector2(r * 1.03f, -0.05f), new Vector2(r * 1.03f, 0.05f), new Vector2(r * 0.95f, 0.08f) }, tiles, Shapes.Flat(trim), new Vector4(0.7f, 0.12f, 0f, 0f));
                float R(float t) => r * (float)Math.Pow(1f - t, 1.22) + 0.015f;
                for (int j = 0; j < rows; j++)
                {
                    float t0 = j / (float)rows, t1 = (j + 1f) / rows, r0 = R(t0) + 0.05f, r1 = R(t1), y0 = h * t0, y1 = h * t1 + 0.02f;
                    int n = Math.Max(8, (int)Math.Round(tiles * Math.Max(0.35f, R(t0) / r)));
                    for (int i = 0; i < n; i++)
                    {
                        float a = (i + (j % 2) * 0.5f) / n * 2f * Pi, d = Pi / n;
                        Vector4 c = Pal.Lerp(low, hi, 0.25f * t0 + 0.55f * Rand(i, j, 891));
                        Vector3 V(float q, float rr, float yy) => at + Dir(q) * rr + new Vector3(0f, yy, 0f);
                        Vector3 nn = Vector3.Normalize(Dir(a) + new Vector3(0f, (r0 - r1) / Math.Max(0.05f, y1 - y0), 0f));
                        var ex = new Vector4(0.35f, 0f, 0f, 0.2f);
                        int s = _m.AddVertex(V(a - d, r0, y0 + 0.05f), nn, Pal.Mul(c, 0.72f), default, ex);
                        _m.AddVertex(V(a, r0 + 0.012f, y0 - 0.05f), nn, Pal.Mul(c, 0.8f), default, ex);
                        _m.AddVertex(V(a + d, r0, y0 + 0.05f), nn, Pal.Mul(c, 0.72f), default, ex);
                        _m.AddVertex(V(a + d, r1, y1), nn, c, default, ex);
                        _m.AddVertex(V(a - d, r1, y1), nn, c, default, ex);
                        TriOut(_m, SceneryMat.Solid, s, s + 1, s + 2, nn);
                        TriOut(_m, SceneryMat.Solid, s, s + 2, s + 3, nn);
                        TriOut(_m, SceneryMat.Solid, s, s + 3, s + 4, nn);
                    }
                }
            }
        }

        /// <summary>
        /// Đường nhảy từ tầng trước lên tầng `floor`: các điểm đặt chân (mặt trên của hòn đá), vòng ra ngoài mép bệ.
        /// Lên tầng trùm thì đi vòng phía trái bệ dưới rồi lên sân thượng: đá không chắn trước mặt bé đang đứng chờ.
        /// </summary>
        public static Vector3[] Path(int floor)
        {
            floor = Math.Max(1, Math.Min(Floors, floor));
            bool toBoss = IsBoss(floor), fromBoss = IsBoss(floor - 1), ground = floor == 1;
            float h0 = HeightOf(floor - 1), h1 = HeightOf(floor), dh = h1 - h0;
            float a0 = Angle(floor - 1) + (fromBoss ? 0.36f : ground ? 0.3f : toBoss ? -0.24f : 0.21f), a1 = toBoss ? Angle(floor - 1) - 0.44f : Angle(floor) - 0.15f;
            float r0 = fromBoss ? 4.25f : ground ? 4.2f : LedgeR + 0.62f, r1 = toBoss ? 3.45f : LedgeR + 0.62f, bulge = toBoss || fromBoss ? 0.12f : 0.42f;
            int n = Math.Max(3, (int)Math.Round(dh / 0.4f) - 1);
            var o = new Vector3[n];
            for (int i = 0; i < n; i++)
            {
                float t = (i + 1f) / (n + 1f);
                o[i] = Dir(Lerp(a0, a1, t)) * (Lerp(r0, r1, t) + bulge * (float)Math.Sin(t * Pi)) + new Vector3(0f, h0 + dh * t, 0f);
            }
            return o;
        }

        /// <summary>Cả đường bé đi lên tầng `floor`: chỗ đứng cũ, các hòn đá, (tầng trùm) 2 bước trên sân thượng, chỗ đứng mới.</summary>
        public static Vector3[] Climb(int floor)
        {
            floor = Math.Max(1, Math.Min(Floors, floor));
            var o = new List<Vector3> { Spot(floor - 1) };
            o.AddRange(Path(floor));
            if (IsBoss(floor))
                foreach (float back in new[] { 0.92f, 0.48f }) o.Add(Dir(Angle(floor) - back) * (WallR + 0.45f) + new Vector3(0f, HeightOf(floor), 0f));
            o.Add(Spot(floor));
            return o.ToArray();
        }

        /// <summary>
        /// Phông trời đi theo camera (gốc = mắt máy quay, +Z = hướng nhìn ngang): máy quay luôn chúc xuống nên dải màu trải từ 32° dưới chân trời
        /// tới 14° trên; vẽ bằng shader PawAI/Sky.
        /// </summary>
        public static MeshData Backdrop(float radius = 150f)
        {
            var m = new MeshData("SpireSky");
            const int segs = 14, rings = 14;
            for (int r = 0; r <= rings; r++)
            for (int s = 0; s <= segs; s++)
            {
                float el = Lerp(-1.1f, 0.9f, r / (float)rings), az = Lerp(-1.35f, 1.35f, s / (float)segs);
                var d = new Vector3((float)(Math.Sin(az) * Math.Cos(el)), (float)Math.Sin(el), (float)(Math.Cos(az) * Math.Cos(el)));
                float t = Clamp01((el + 0.5f) / 0.72f);
                m.AddVertex(d * radius, -d, new Vector4(t * t * (0.55f + 0.45f * t), 0f, 0f, 1f));
            }
            for (int r = 0; r < rings; r++)
            for (int s = 0; s < segs; s++)
            {
                int a = r * (segs + 1) + s;
                m.AddQuad(SceneryMat.Sky, a, a + segs + 1, a + segs + 2, a + 1);
            }
            return m;
        }

        /// <summary>
        /// Trăng / mặt trời lớn sau lưng tháp + sao lấp lánh, sao băng, chớp xa; cùng khung với <see cref="Backdrop"/> (PawAI/ArenaFlow kiểu 3).
        /// </summary>
        public static MeshData Heaven(int block)
        {
            var m = new MeshData("SpireHeaven");
            TowerArenaLook look = TowerArenaLook.Of(block);
            const float far = 120f;
            Vector3 At(float az, float el) => new Vector3((float)(Math.Sin(az) * Math.Cos(el)), (float)Math.Sin(el), (float)(Math.Cos(az) * Math.Cos(el))) * far;
            Vector4 c = C(look.GlowA);
            var rnd = new SceneryRng(5 + block);
            if (SpireLook.Day(block))
            {
                LightCard(m, At(0.2f, -0.03f), 42f, 42f, 0, C("#FFF3CF"), 0.7f);
                LightCard(m, At(0.2f, -0.03f), 74f, 74f, 6, C("#FFE9B8"), 0.55f, 0.3f);
                return m;
            }
            bool fire = block == 4, storm = block == 9;
            Vector4 pale = fire ? C("#FF8A3C") : Pal.Lerp(c, White, 0.55f);
            if (!storm) LightCard(m, At(0.17f, -0.075f), 30f, 30f, 1, pale, fire ? 1.5f : 1.05f);
            LightCard(m, At(0.17f, -0.075f), 66f, 66f, 0, fire ? C("#FF5A1E") : c, 0.34f);
            for (int i = 0; i < 54; i++)
            {
                float az = rnd.Range(-0.5f, 0.5f), el = rnd.Range(-0.34f, 0.2f), s = rnd.Range(0.35f, 0.95f) * (i % 9 == 0 ? 2.1f : 1f);
                LightCard(m, At(az, el), s, s, 3, fire ? C("#FFB46A") : Pal.Lerp(White, c, rnd.Next() * 0.7f), rnd.Range(0.8f, 2.4f), rnd.Next());
            }
            if (storm)   // chớp xa trong mây
                foreach ((float az, float el, float w, float h, float p) in new[] { (-0.17f, -0.14f, 9f, 24f, 0.13f), (0.19f, -0.1f, 11f, 30f, 0.57f), (0.12f, -0.3f, 7f, 18f, 0.86f), (-0.21f, -0.36f, 8f, 20f, 0.37f) })
                    LightCard(m, At(az, el), w, h, 5, C("#CFE6FF"), 3.2f, p);
            else if (!fire)
                foreach ((float az, float el, float p) in new[] { (0.2f, 0.02f, 0.05f), (-0.05f, 0.03f, 0.46f), (0.24f, -0.12f, 0.74f) })
                    LightCard(m, At(az, el), 8f, 0.32f, 7, Pal.Lerp(White, c, 0.3f), 3f, p);
            return m;
        }

        /// <summary>Màu thác của chủ đề (sáng nhất, giữa, tối; A của màu tối = độ đục).</summary>
        public static void FallColors(int block, out Vector4 hot, out Vector4 mid, out Vector4 dark)
        {
            Vector4 L(string hex, float power, float a = 1f)
            {
                Vector4 v = TowerArenaLook.Linear(hex, power);
                v.W = a;
                return v;
            }
            switch (block)
            {
                case 1: hot = L("#F4FFFF", 0.9f); mid = L("#A9D6DC", 0.85f); dark = L("#5E98A6", 0.8f, 0.6f); break;
                case 2: hot = L("#FFFFFF", 0.95f); mid = L("#BFEAF2", 0.95f); dark = L("#6BB8CC", 0.9f, 0.55f); break;
                case 4: hot = L("#FFC25A", 1.7f); mid = L("#FF5A14", 1.7f); dark = L("#8A2408", 1.1f, 1f); break;
                case 5: hot = L("#EEFF9A", 1.3f); mid = L("#9BD63A", 1f); dark = L("#3F6A1E", 0.9f, 0.88f); break;
                case 7: hot = L("#FFF0C4", 0.7f); mid = L("#E9BE7E", 0.95f); dark = L("#B98A50", 0.9f, 0.85f); break;
                default: hot = L("#E3CCFF", 1.7f); mid = L("#8E5CF0", 1.3f); dark = L("#2E1A66", 0.9f, 0.5f); break;
            }
        }

        public static bool HasFalls(int block) => block == 1 || block == 2 || block == 4 || block == 5 || block == 7 || block == 8;
    }
}
