using System;
using System.Collections.Generic;
using System.Numerics;
using static PawAI.Garden.Scenery.ArenaKit;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    /// <summary>Khách ngồi xem quanh sới (thú nhỏ của vườn).</summary>
    public enum CourtGuestKind : byte { Rabbit = 0, Duck = 1, Duckling = 2 }

    public struct CourtGuest
    {
        public CourtGuestKind Kind;
        public Vector3 Pos;
        /// <summary>Góc xoay (độ, quanh trục đứng) để mặt nhìn vào sới.</summary>
        public float Yaw;
    }

    /// <summary>Ô vải giữa 1 lá cờ hội: đỉnh nào của lưới, mỗi đỉnh sáng bao nhiêu (nếp gấp vải), cờ bên bé mình hay bên đối thủ.</summary>
    public sealed class CourtCloth
    {
        public MeshData Mesh;
        public bool Mine;
        public readonly List<int> At = new List<int>();
        public readonly List<float> Shade = new List<float>();
    }

    /// <summary>
    /// Sới hội làng của trận 1vs1 (23/12, C# thuần; toạ độ như sân tháp: tâm sới = gốc, cổng ở góc GateAngle, bán kính bãi đánh 5,2 m).
    ///  * Nền: đất nện thật (shader Terrain của vườn), vôi vẽ dấu chân + vạch xuất phát, dấu chân thú, cánh đào rơi; viền là vòng bó rơm; ngoài viền là cỏ.
    ///    Camera lúc đánh nhìn xuống 40° nên nền + dải 5–9 m quanh sới chiếm gần hết màn: dồn chi tiết vào đó.
    ///  * Quanh sới: cổng làng mái ngói, 2 trống hội, cờ ngũ sắc (giữa cờ là màu hệ mỗi bên), đèn lồng, hàng rào tre, đào nở, bụi hoa, cây rơm, xóm nhà xa.
    ///  * Chiều / tối: đèn lồng hắt sáng nướng sẵn vào đất, đồ gỗ, cây cỏ; không tốn đèn điểm.
    /// </summary>
    public static partial class TowerArenaScenery
    {
        internal sealed partial class Builder
        {
            /// <summary>Vòng rơm: bán kính tâm, bán kính bó. Đất trong vòng phẳng ở y = 0, cỏ ngoài thấp hơn `CourtDrop`.</summary>
            private const float StrawR = 5.62f, StrawFat = 0.13f, CourtDrop = 0.13f, FenceR = 7.35f, RoadHalf = 0.8f;

            private static readonly Vector4 Straw = C("#CBAA62"), StrawTie = C("#6B4A2A"), BambooDry = C("#B5A660"), BambooNode = C("#6F6236"), Lacquer = C("#7E2F24"), Timber = C("#6A4A33"), Gilt = C("#D9A441");
            private static readonly Vector4 WoodEx = new Vector4(0.12f, 0f, 0.8f, 0f), RockEx = new Vector4(0.05f, 0f, 0f, 1f), ClothEx = new Vector4(0f, 0f, 0f, 0f);

            private CourtLight Light => (CourtLight)_spec.Floor;

            /// <summary>Đèn đã thắp (chiều, tối).</summary>
            private bool Lit => Light != CourtLight.Day;

            private void CourtScene()
            {
                CourtRing();
                CourtGate();
                CourtDrums();
                CourtFence();
                CourtLanterns();
                CourtFlags();
                CourtTrees();
                CourtVillage();
                CourtPlants();
                CourtGuests();
                CourtGroundMesh();
                Bake();
                if (Lit) CourtWarmth();
            }

            // ------------------------------------------------------------------ mặt đất

            private static float CourtN(float x, float z) => Fbm(x * 0.23f, z * 0.23f, 3, 1003);

            /// <summary>Đường làng từ cổng ra ngoài: khoảng cách ngang tới tim đường (m), `along` = đã đi xa bao nhiêu kể từ tâm sới.</summary>
            private float CourtRoad(float x, float z, out float along)
            {
                float gx = (float)Math.Cos(_spec.GateAngle), gz = (float)Math.Sin(_spec.GateAngle);
                along = x * gx + z * gz;
                float bend = Smooth(9f, 30f, along) * 5.5f * (float)Math.Sin((along - 9f) * 0.11f);
                return Math.Abs(-x * gz + z * gx - bend);
            }

            private float CourtHeight(float x, float z)
            {
                float r = (float)Math.Sqrt(x * x + z * z);
                float h = -CourtDrop * Smooth(5.66f, 6.3f, r);
                h += (Fbm(x * 0.17f + 5f, z * 0.17f, 3, 1001) - 0.5f) * 0.42f * Smooth(8.4f, 13f, r);
                float road = CourtRoad(x, z, out float along), front = r > 1f ? Smooth(0.1f, 0.85f, along / r) : 0f;
                h += Smooth(12f, 31f, r) * (1.1f + 2.5f * front);   // sườn đồi sau cổng: xóm nhà + đường làng nhô lên trên mái cổng
                h += Smooth(15f, 46f, r) * (Fbm(x * 0.05f, z * 0.05f + 3f, 2, 1002) - 0.45f) * 5f * (along > 0f ? Lerp(0.3f, 1f, Smooth(1f, 5f, road)) : 1f);
                return h;
            }

            /// <summary>Đỉnh đất (khuôn <see cref="TerrainMesher.Shade"/>). `extra.Y` âm = đèn lồng hắt xuống (nướng sau).</summary>
            private void CourtLook(float x, float z, out Vector4 col, out Vector2 uv, out Vector4 extra)
            {
                float r = (float)Math.Sqrt(x * x + z * z), n = CourtN(x, z), big = Fbm(x * 0.06f + 9f, z * 0.06f, 2, 1004);
                col = Pal.Lerp(TerrainMesher.LushGrass, TerrainMesher.MeadowGreen, Smooth(0.4f, 0.65f, big));
                col = Pal.Lerp(col, TerrainMesher.HayGold, Smooth(0.5f, 0.74f, Fbm(x * 0.13f + 1f, z * 0.13f, 3, 1006)) * 0.34f);
                col = Pal.Lerp(col, TerrainMesher.FarHill, Smooth(24f, 52f, r) * 0.5f);
                col = Pal.Mul(col, 0.92f + 0.16f * n);
                // sới: đất nện, mép loang vào cỏ dưới vòng rơm; đường làng ra cổng
                float clay = Smooth(5.98f + (n - 0.5f) * 0.7f, 5.5f, r);
                float road = CourtRoad(x, z, out float along);
                float path = Smooth(RoadHalf + 0.45f, RoadHalf - 0.3f, road + (n - 0.5f) * 0.9f) * Smooth(5f, 5.8f, along) * Smooth(52f, 40f, along);
                float dirt = Math.Max(clay, path);
                float gravel = dirt * 0.45f * Smooth(0.52f, 0.74f, Fbm(x * 0.9f, z * 0.9f, 2, 1007)) * Smooth(4.6f, 5.6f, r);
                float worn = Smooth(4.4f, 0.8f, r), damp = Smooth(0.47f, 0.7f, Fbm(x * 0.5f + 2f, z * 0.5f, 3, 1008));
                float tone = clay * (0.12f + 0.2f * worn - 0.26f * damp * (1f - 0.7f * worn));   // giữa sới giẫm nhiều nên nhẵn, khô, sáng; ra rìa còn ẩm
                float ao = 1f - 0.42f * Smooth(0.34f, 0.06f, Math.Abs(r - StrawR));   // chân vòng rơm
                foreach (Vector3 q in _occluders)
                {
                    float d2 = (q.X - x) * (q.X - x) + (q.Y - z) * (q.Y - z), rr = q.Z * 1.7f;
                    if (d2 < rr * rr) ao *= 1f - 0.55f * Smooth(1f, 0.25f, (float)Math.Sqrt(d2) / rr);
                }
                col.W = Clamp01(1f - ao);
                uv = new Vector2(Clamp01(dirt - gravel), 0f);
                extra = new Vector4(Clamp01(gravel), 0f, tone, Fbm(x * 0.8f + 5f, z * 0.8f, 2, 1009));
            }

            private void CourtGroundMesh()
            {
                MeshData m = _s.Ground;
                var rings = new List<float>();
                for (float r = 0.42f; r < 62f;)
                {
                    rings.Add(r);
                    r += r < 4.4f ? 0.5f : r < 6.6f ? 0.17f : r < 10f ? 0.42f : r < 17f ? 0.8f : r < 30f ? 1.7f : 5f;
                }
                rings.Add(62f);
                const int seg = 112;
                int start = m.VertexCount;
                var tmp = new MeshData();
                int Vtx(float x, float z)
                {
                    CourtLook(x, z, out Vector4 c, out Vector2 uv, out Vector4 ex);
                    return tmp.AddVertex(new Vector3(x, CourtHeight(x, z), z), Vector3.UnitY, c, uv, ex);
                }
                int center = Vtx(0f, 0f), prev = -1;
                foreach (float r in rings)
                {
                    int first = tmp.VertexCount;
                    for (int k = 0; k < seg; k++) Vtx((float)Math.Cos(k * 2f * Pi / seg) * r, (float)Math.Sin(k * 2f * Pi / seg) * r);
                    for (int k = 0; k < seg; k++)
                    {
                        int k1 = (k + 1) % seg;
                        if (prev < 0) tmp.AddTri(SceneryMat.Terrain, center, first + k1, first + k);
                        else tmp.AddQuad(SceneryMat.Terrain, prev + k, prev + k1, first + k1, first + k);
                    }
                    prev = first;
                }
                tmp.RecalculateNormals(false);
                m.Append(tmp);
                CourtChalk();
            }

            // ------------------------------------------------------------------ vôi, dấu chân, ấn sáng

            /// <summary>Điểm (phải, về phía cổng) của hình vẽ giữa sới → toạ độ sân.</summary>
            private Vector2 ToGate(float u, float v)
            {
                float gx = (float)Math.Cos(_spec.GateAngle), gz = (float)Math.Sin(_spec.GateAngle);
                return new Vector2(gz * u + gx * v, -gx * u + gz * v);
            }

            private int ChalkVertex(Vector2 p, float k, float y)
            {
                CourtLook(p.X, p.Y, out Vector4 c, out Vector2 uv, out Vector4 ex);
                float wear = 0.62f + 0.55f * Smooth(0.34f, 0.62f, Fbm(p.X * 2.3f + 3f, p.Y * 2.3f, 2, 1011));   // chỗ đậm chỗ mòn
                ex.Z = Lerp(ex.Z, k > 0f ? 1f : -1f, Clamp01(Math.Abs(k) * wear));
                return _s.Ground.AddVertex(new Vector3(p.X, y, p.Y), Vector3.UnitY, c, uv, ex);
            }

            /// <summary>Nét vôi: lưới cùng vật liệu đất, giữa nét trắng, 2 mép trùng màu nền nên tan vào đất.</summary>
            private void ChalkLine(IReadOnlyList<Vector2> pts, float width, bool closed, float k, float y = 0.005f)
            {
                MeshData m = _s.Ground;
                int n = pts.Count, start = m.VertexCount;
                for (int i = 0; i < n; i++)
                {
                    Vector2 d = pts[closed ? (i + 1) % n : Math.Min(n - 1, i + 1)] - pts[closed ? (i + n - 1) % n : Math.Max(0, i - 1)];
                    d = Vector2.Normalize(d);
                    var s = new Vector2(-d.Y, d.X);
                    ChalkVertex(pts[i] - s * (width * 0.5f + 0.035f), 0f, y);
                    ChalkVertex(pts[i] - s * (width * 0.5f - 0.01f), k, y);
                    ChalkVertex(pts[i] + s * (width * 0.5f - 0.01f), k, y);
                    ChalkVertex(pts[i] + s * (width * 0.5f + 0.035f), 0f, y);
                }
                for (int i = 0; i < (closed ? n : n - 1); i++)
                {
                    int a = start + i * 4, b = start + (i + 1) % n * 4;
                    for (int q = 0; q < 3; q++) m.AddQuad(SceneryMat.Terrain, a + q, a + q + 1, b + q + 1, b + q);
                }
            }

            /// <summary>Mảng vôi (k > 0) hoặc vết lõm sẫm (k &lt; 0): bán kính theo góc, mép tan vào đất. Góc tính trong khung (phải, về cổng) xoay `turn`.</summary>
            private void ChalkBlob(Vector2 at, float rx, float ry, float turn, float k, int seg, float y = 0.005f, Func<float, float> shape = null)
            {
                MeshData m = _s.Ground;
                float ct = (float)Math.Cos(turn), st = (float)Math.Sin(turn), soft = Math.Min(0.05f, 0.35f * Math.Min(rx, ry));
                Vector2 P(float a, float grow)
                {
                    float f = shape != null ? shape(a) : 1f, u = (float)Math.Cos(a) * (rx * f + grow), v = (float)Math.Sin(a) * (ry * f + grow);
                    return at + ToGate(u * ct - v * st, u * st + v * ct);
                }
                int c = ChalkVertex(at, k, y), first = m.VertexCount;
                for (int j = 0; j < 2; j++)
                for (int i = 0; i < seg; i++) ChalkVertex(P(i * 2f * Pi / seg, j == 0 ? -soft * 0.5f : soft * 0.5f), j == 0 ? k : 0f, y);
                for (int i = 0; i < seg; i++)
                {
                    int i1 = (i + 1) % seg;
                    m.AddTri(SceneryMat.Terrain, c, first + i1, first + i);
                    m.AddQuad(SceneryMat.Terrain, first + i, first + i1, first + seg + i1, first + seg + i);
                }
            }

            private static readonly (float u, float v, float rx, float ry, float turn)[] Toes = { (-0.29f, 0.5f, 0.155f, 0.215f, 0.12f), (0.29f, 0.5f, 0.155f, 0.215f, -0.12f), (-0.69f, 0.13f, 0.14f, 0.2f, 0.5f), (0.69f, 0.13f, 0.14f, 0.2f, -0.5f) };

            /// <summary>Đệm chân: tam giác tròn, đỉnh hướng về cổng.</summary>
            private static float PadShape(float a) => 1f + 0.11f * (float)Math.Cos(3f * a + Pi * 0.5f);

            private const float PawScale = 1.24f, PadY = -0.3f;

            private void CourtChalk()
            {
                const float k = 0.72f;
                Vector2 At2(float u, float v) => ToGate(u * PawScale, v * PawScale);
                ChalkBlob(At2(0f, PadY), 0.5f * PawScale, 0.45f * PawScale, 0f, k, 26, 0.005f, PadShape);
                foreach ((float u, float v, float rx, float ry, float turn) in Toes) ChalkBlob(At2(u, v), rx * PawScale, ry * PawScale, turn, k, 14);
                List<Vector2> Round(float r, int seg)
                {
                    var l = new List<Vector2>();
                    for (int i = 0; i < seg; i++) l.Add(Polar(r, i * 2f * Pi / seg));
                    return l;
                }
                ChalkLine(Round(1.74f, 56), 0.085f, true, 0.8f);
                ChalkLine(Round(4.93f, 112), 0.1f, true, 0.85f);
                foreach (float s in new[] { -1f, 1f })   // vạch xuất phát: 2 bé đứng cách tâm 2,3 m trên trục lệch 38° so với hướng cổng
                {
                    float a = _spec.GateAngle - 38f * Pi / 180f;
                    Vector2 c = Polar(2.3f * s, a) + Polar(0.44f * s, a), t = Polar(1f, a + Pi * 0.5f);
                    ChalkLine(new[] { c - t * 0.5f, c - t * 0.17f, c + t * 0.17f, c + t * 0.5f }, 0.075f, false, 0.8f);
                }
                // vệt chổi quét sới: cung mờ đồng tâm, chỗ sáng chỗ sẫm
                for (int i = 0; i < 20; i++)
                {
                    float r = 1.95f + 2.8f * (i + _rng.Next()) / 20f, a = _rng.Range(0f, 2f * Pi), arc = _rng.Range(0.9f, 2.4f) / r;
                    var pts = new Vector2[9];
                    for (int j = 0; j < pts.Length; j++) pts[j] = Polar(r + 0.05f * (float)Math.Sin(j * 0.9f + i), a + arc * j / (pts.Length - 1f));
                    ChalkLine(pts, _rng.Range(0.05f, 0.11f), false, i % 3 == 0 ? -0.3f : 0.2f, 0.0035f);
                }
                // dấu chân thú lạc ngang sới
                for (int trail = 0; trail < 3; trail++)
                {
                    float a = _rng.Range(0f, 2f * Pi);
                    Vector2 p = Polar(_rng.Range(2.6f, 3.6f), a), dir = Polar(1f, a + _rng.Range(1.7f, 2.6f)), side = new Vector2(-dir.Y, dir.X);
                    for (int i = 0; i < 7; i++)
                    {
                        Vector2 q = p + dir * (i * 0.33f) + side * ((i % 2 == 0 ? 0.07f : -0.07f) + 0.12f * (float)Math.Sin(i * 0.7f + trail));
                        if (q.Length() > 4.7f) break;
                        PawPrint(q, (float)Math.Atan2(dir.Y, dir.X));
                    }
                }
            }

            /// <summary>1 dấu chân nhỏ in trên đất (hướng đi `a` rad trên mặt sân).</summary>
            private void PawPrint(Vector2 at, float a)
            {
                float turn = a - _spec.GateAngle;   // khung hình vẽ: "lên" = về cổng
                Vector2 f = Polar(1f, a), s = new Vector2(-f.Y, f.X);
                ChalkBlob(at, 0.042f, 0.036f, turn, -0.75f, 7, 0.0075f);
                for (int k = -1; k <= 1; k++) ChalkBlob(at + f * (0.062f - 0.012f * Math.Abs(k)) + s * (k * 0.037f), 0.016f, 0.021f, turn, -0.75f, 5, 0.0075f);
            }

            /// <summary>Vòng rơm quanh sới + ấn sáng trên nét vôi (bừng lên lúc ra chiêu, đếm ngược, thắng).</summary>
            private void CourtRing()
            {
                MeshData m = _s.Low;
                const int bales = 22;
                float[] at = { 0f, 0.05f, 0.18f, 0.21f, 0.24f, 0.47f, 0.5f, 0.53f, 0.76f, 0.79f, 0.82f, 0.95f, 1f };
                for (int k = 0; k < bales; k++)
                {
                    float a0 = (k + 0.02f) / bales * 2f * Pi, a1 = (k + 0.98f) / bales * 2f * Pi, fat = StrawFat * _rng.Range(0.94f, 1.07f), shade = _rng.Range(0.88f, 1.1f);
                    var path = new Vector3[at.Length];
                    var radii = new float[at.Length];
                    for (int i = 0; i < at.Length; i++)
                    {
                        Vector2 q = Polar(StrawR + 0.012f * (float)Math.Sin(k * 5f + i), Lerp(a0, a1, at[i]));
                        path[i] = new Vector3(q.X, 0.045f, q.Y);
                        bool tie = i == 3 || i == 6 || i == 9;
                        radii[i] = fat * (i == 0 || i == at.Length - 1 ? 0.62f : tie ? 0.84f : 1f);
                    }
                    int seed = k;
                    Shapes.Tube(m, SceneryMat.Solid, path, radii, 8, (p, n) =>
                    {
                        float v = Rand((int)(p.X * 8f + 0.5f), seed * 13 + (int)(p.Y * 12f), 1021);
                        bool tie = Math.Abs(p.Y - 0.21f) < 0.012f || Math.Abs(p.Y - 0.5f) < 0.012f || Math.Abs(p.Y - 0.79f) < 0.012f;
                        Vector4 c = tie ? StrawTie : Pal.Mul(Straw, shade * (0.78f + 0.4f * v) * (0.62f + 0.38f * Smooth(-0.5f, 0.6f, n.Y)));
                        return Pal.WithA(c, 0f);
                    }, true, true, extra: new Vector4(0.06f, 0f, 1f, 0f));
                }

                MeshData g = _s.Runes;
                const float y = 0.014f;
                Vector2 At2(float u, float v) => ToGate(u * PawScale, v * PawScale);
                List<Vector2> Outline(Vector2 c, float rx, float ry, float turn, int seg, Func<float, float> shape)
                {
                    var l = new List<Vector2>();
                    float ct = (float)Math.Cos(turn), st = (float)Math.Sin(turn);
                    for (int i = 0; i < seg; i++)
                    {
                        float a = i * 2f * Pi / seg, f = shape != null ? shape(a) : 1f, u = (float)Math.Cos(a) * rx * f, v = (float)Math.Sin(a) * ry * f;
                        l.Add(c + ToGate(u * ct - v * st, u * st + v * ct));
                    }
                    return l;
                }
                LightStrip(g, Outline(At2(0f, PadY), 0.5f * PawScale, 0.45f * PawScale, 0f, 28, PadShape), 0.045f, y, true, 0.6f, 0f, 1f);
                foreach ((float u, float v, float rx, float ry, float turn) in Toes) LightStrip(g, Outline(At2(u, v), rx * PawScale, ry * PawScale, turn, 14, null), 0.04f, y, true, 0.6f, 0f, 1f, u * 3f);
                LightRing(g, 1.74f, 0.05f, y, 56, 0.5f, 0f, -0.8f);
                LightRing(g, _spec.Radius + 0.02f, 0.05f, y, 72, 0.45f, 0f, 0.5f);
                for (int k = 0; k < 8; k++)   // 8 nút (chỗ cột sáng mọc): bông đào 5 cánh
                {
                    float a = _spec.GateAngle + (k + 0.5f) / 8f * 2f * Pi;
                    LightStrip(g, Outline(Polar(3.55f, a), 0.17f, 0.17f, a, 25, q => 0.72f + 0.42f * Math.Abs((float)Math.Cos(q * 2.5f))), 0.026f, y, true, 0.5f, 0f, 0.8f, k);
                }
            }

            // ------------------------------------------------------------------ cổng làng

            private static PaintFn CourtWood(Vector4 c, int seed) => (p, n) => Pal.WithA(Pal.Mul(c, 0.78f + 0.4f * Fbm(p.X * 3f + seed, p.Y * 7f + p.Z * 3f, 2, 1031 + seed)), 0f);

            private static PaintFn CourtRock(Vector4 c, int seed, float moss) => (p, n) =>
            {
                float v = Fbm(p.X * 4f + seed, p.Y * 4f + p.Z * 3f, 3, 1041 + seed);
                return Pal.WithA(Pal.Lerp(Pal.Mul(c, 0.72f + 0.5f * v), RockGen.Moss, moss * Smooth(0.35f, 0.9f, n.Y + (v - 0.5f) * 1.2f)), 0f);
            };

            /// <summary>Mái ngói ống 2 dốc, đầu đao cong: rộng `w`, sâu `d`, cao `rise`; gốc = giữa chân mái.</summary>
            private static void TileRoof(MeshData into, Matrix4x4 xf, float w, float d, float rise, int tiles, Vector4 tile, int seed)
            {
                var m = new MeshData();
                const int rows = 6, sub = 4;
                int cols = tiles * sub;
                float Top(float u, float t) => rise * (float)Math.Pow(1f - t, 1.4) + 0.32f * (float)Math.Pow(Math.Abs(2f * u - 1f), 3.4) * (0.35f + 0.65f * t);
                foreach (float s in new[] { -1f, 1f })
                {
                    int start = m.VertexCount;
                    for (int j = 0; j <= rows; j++)
                    for (int i = 0; i <= cols; i++)
                    {
                        float u = i / (float)cols, t = j / (float)rows, f = i % sub / (float)sub;
                        float bump = 0.05f * (float)Math.Sin(f * Pi), step = j > 0 && j < rows ? 0.012f * (j % 2) : 0f;
                        int id = i / sub;
                        float v = Rand(id, j + seed, 1051), moss = Smooth(0.62f, 0.9f, Fbm(u * 9f, t * 3f + s * 4f, 2, 1052)) * 0.6f;
                        Vector4 c = Pal.Lerp(Pal.Mul(tile, (0.62f + 0.5f * v) * (0.55f + 0.45f * (float)Math.Sin(f * Pi))), C("#66703C"), moss);
                        m.AddVertex(new Vector3((u - 0.5f) * w * (1f + 0.05f * t), Top(u, t) + bump + step, s * t * d * 0.5f), Vector3.UnitY, Pal.WithA(c, 0f), default, new Vector4(0.16f, 0f, 0f, 0.7f));
                    }
                    for (int j = 0; j < rows; j++)
                    for (int i = 0; i < cols; i++)
                    {
                        int a = start + j * (cols + 1) + i;
                        if (s > 0f) m.AddQuad(SceneryMat.Solid, a, a + cols + 1, a + cols + 2, a + 1);
                        else m.AddQuad(SceneryMat.Solid, a, a + 1, a + cols + 2, a + cols + 1);
                    }
                    // gầm mái (gỗ sẫm)
                    const int uc = 10;
                    int under = m.VertexCount;
                    for (int j = 0; j <= 2; j++)
                    for (int i = 0; i <= uc; i++)
                    {
                        float u = i / (float)uc, t = j / 2f;
                        m.AddVertex(new Vector3((u - 0.5f) * w * (1f + 0.05f * t), Top(u, t) - 0.05f, s * t * d * 0.5f), -Vector3.UnitY, Pal.Mul(Timber, 0.55f), default, WoodEx);
                    }
                    for (int j = 0; j < 2; j++)
                    for (int i = 0; i < uc; i++)
                    {
                        int a = under + j * (uc + 1) + i;
                        if (s > 0f) m.AddQuad(SceneryMat.Solid, a, a + 1, a + uc + 2, a + uc + 1);
                        else m.AddQuad(SceneryMat.Solid, a, a + uc + 1, a + uc + 2, a + 1);
                    }
                }
                m.RecalculateNormals(false);
                // diềm mái + bờ nóc cong, đầu đao vểnh
                foreach (float s in new[] { -1f, 0f, 1f })
                {
                    const int n = 14;
                    var path = new Vector3[n + 1];
                    var radii = new float[n + 1];
                    for (int i = 0; i <= n; i++)
                    {
                        float u = i / (float)n, t = Math.Abs(s), tip = Math.Max(0f, Math.Abs(2f * u - 1f) - 0.86f) / 0.14f;
                        path[i] = new Vector3((u - 0.5f) * w * (1f + 0.05f * t + 0.03f * tip), Top(u, t) + (s == 0f ? 0.05f : 0f) + 0.09f * tip * tip, s * d * 0.5f);
                        radii[i] = (s == 0f ? 0.075f : 0.04f) * (1f - 0.45f * tip);
                    }
                    Shapes.Tube(m, SceneryMat.Solid, path, radii, 6, Shapes.Flat(s == 0f ? Pal.Mul(tile, 0.72f) : Pal.Mul(Lacquer, 0.9f)), true, true, extra: new Vector4(0.2f, 0f, 0f, 0.4f));
                }
                into.Append(m, xf);
            }

            /// <summary>Đèn lồng lụa treo ở `top` (móc treo): thân tròn có gân, 2 nắp vàng, tua rua. Hắt sáng ấm nếu đã thắp.</summary>
            private void SilkLantern(MeshData m, Vector3 top, float r, Vector4 silk, int seed)
            {
                const int sides = 12;
                float drop = r * 0.9f;
                Vector3 c = top - new Vector3(0f, drop + r * 0.86f, 0f);
                Shapes.Tube(m, SceneryMat.Solid, new[] { top, top - new Vector3(0f, drop, 0f) }, new[] { 0.007f, 0.007f }, 4, Shapes.Flat(StrawTie));
                int from = m.VertexCount;
                Shapes.Lathe(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(c), new[] { new Vector2(r * 0.42f, -r * 0.8f), new Vector2(r * 0.82f, -r * 0.5f), new Vector2(r, -r * 0.08f), new Vector2(r * 0.96f, r * 0.26f), new Vector2(r * 0.72f, r * 0.62f), new Vector2(r * 0.42f, r * 0.8f) }, sides,
                    (p, n) => Pal.WithA(Pal.Mul(silk, (int)Math.Round(Math.Atan2(p.Z, p.X) / (2.0 * Math.PI) * sides) % 2 == 0 ? 1f : 0.8f), 0f), new Vector4(0.3f, Light == CourtLight.Day ? 0.12f : 0.3f, 0f, 0f));
                SetOwn(m, from, 1.25f, 0f);
                foreach (float s in new[] { -1f, 1f })
                    Prism(m, Shapes.Place(c + new Vector3(0f, s * r * 0.8f - (s < 0f ? r * 0.16f : 0f), 0f)), 8, r * 0.46f, r * 0.42f, r * 0.16f, 0f, Shapes.Flat(Gilt), Shapes.Flat(Gilt), new Vector4(0.7f, 0f, 0f, 0f), s < 0f ? 0f : 0.01f);
                Shapes.Tube(m, SceneryMat.Solid, new[] { c - new Vector3(0f, r * 0.94f, 0f), c - new Vector3(0f, r * 1.08f, 0f), c - new Vector3(0f, r * 1.75f, 0f) }, new[] { 0.012f, r * 0.13f, r * 0.1f }, 6, Shapes.Flat(Pal.Mul(silk, 0.8f)), extra: new Vector4(0f, 0f, 1f, 0f));
                if (!Lit) return;
                Vector4 warm = Pal.Lerp(C("#FFB765"), silk, 0.25f);
                Glow(c, 2.5f, 1.15f, 0f);
                Glow(new Vector3(c.X, 0.1f, c.Z), 2.3f, 0.6f, 0f);
                Lamp(c, r * 5.2f, warm, Light == CourtLight.Night ? 0.62f : 0.36f);
            }

            private static readonly Vector4[] Silks = { C("#C62F26"), C("#E0962B"), C("#C62F26"), C("#D8622A"), C("#B32F4E") };

            private void CourtGate()
            {
                float a = _spec.GateAngle;
                Vector2 q = Polar(GateDistance, a);
                _s.GatePos = new Vector3(q.X, 0f, q.Y);
                var at = new Vector3(q.X, CourtHeight(q.X, q.Y), q.Y);
                Matrix4x4 xf = Shapes.Place(at, YawOut(a));
                MeshData m = _s.Gate;
                Matrix4x4 L(float x, float y, float z, float tz = 0f) => Shapes.Place(new Vector3(x, y, z), 0f, 1f, 0f, tz) * xf;
                Vector3 W(float x, float y, float z) => Vector3.Transform(new Vector3(x, y, z), xf);
                PaintFn red = CourtWood(Lacquer, 3), dark = CourtWood(Timber, 5);
                Vector4 stone = C("#A39C8C");
                const float px = 1.4f, beam = 2.42f;
                foreach (float s in new[] { -1f, 1f })
                {
                    // chân tảng đá + cột tròn sơn son + tường thấp 2 bên
                    Shapes.RoundedBox(m, SceneryMat.Solid, L(s * px, 0.08f, 0f), new Vector3(0.62f, 0.4f, 0.62f), CourtRock(stone, 7 + (int)s, 0.6f), 0.05f, RockEx);
                    Shapes.RoundedBox(m, SceneryMat.Solid, L(s * px, 0.32f, 0f), new Vector3(0.46f, 0.12f, 0.46f), CourtRock(stone, 9 + (int)s, 0.3f), 0.03f, RockEx);
                    Shapes.Tube(m, SceneryMat.Solid, new[] { W(s * px, 0.3f, 0f), W(s * px, 0.5f, 0f), W(s * px, beam + 0.4f, 0f) }, new[] { 0.165f, 0.15f, 0.135f }, 10, red, false, true, extra: WoodEx);
                    foreach (float y in new[] { 0.46f, beam - 0.3f })
                        Shapes.Tube(m, SceneryMat.Solid, new[] { W(s * px, y, 0f), W(s * px, y + 0.09f, 0f) }, new[] { 0.175f, 0.175f }, 10, Shapes.Flat(Gilt), true, true, extra: new Vector4(0.6f, 0f, 0f, 0f));
                    for (int i = 0; i < 4; i++)
                        Shapes.RoundedBox(m, SceneryMat.Solid, L(s * (px + 0.52f + i * 0.4f), 0.16f + 0.05f * Rand(i, 3, 1061), 0f), new Vector3(0.39f, 0.62f + 0.06f * Rand(i, 4, 1061), 0.36f), CourtRock(stone, 20 + i, 0.75f), 0.05f, RockEx);
                }
                // 2 xà, đấu kê, bảng gỗ có dấu chân vàng
                Shapes.RoundedBox(m, SceneryMat.Solid, L(0f, beam - 0.42f, 0f), new Vector3(3.34f, 0.15f, 0.17f), red, 0.02f, WoodEx);
                Shapes.RoundedBox(m, SceneryMat.Solid, L(0f, beam + 0.08f, 0f), new Vector3(3.9f, 0.2f, 0.24f), red, 0.03f, WoodEx);
                for (int i = 0; i < 5; i++) Shapes.RoundedBox(m, SceneryMat.Solid, L((i - 2) * 0.86f, beam + 0.27f, 0f), new Vector3(0.2f, 0.18f, 0.5f), dark, 0.02f, WoodEx);
                Shapes.RoundedBox(m, SceneryMat.Solid, L(0f, beam - 0.16f, -0.06f), new Vector3(1.24f, 0.42f, 0.06f), Shapes.Flat(Gilt), 0.02f, new Vector4(0.6f, 0f, 0f, 0f));
                Shapes.RoundedBox(m, SceneryMat.Solid, L(0f, beam - 0.16f, -0.085f), new Vector3(1.16f, 0.34f, 0.05f), CourtWood(C("#4A1D18"), 8), 0.02f, new Vector4(0.35f, 0f, 0f, 0f));
                int paw = m.VertexCount;
                Matrix4x4 Face(float x, float y) => Matrix4x4.CreateTranslation(x, beam - 0.17f + y, -0.112f) * xf;
                Shapes.Ico(m, SceneryMat.Solid, Face(0f, -0.045f), new Vector3(0.088f, 0.07f, 0.014f), 1, null, Shapes.Flat(Gilt), extra: new Vector4(0.8f, 0.12f, 0f, 0f));
                foreach ((float u, float v) in new[] { (-0.05f, 0.075f), (0.05f, 0.075f), (-0.118f, 0.02f), (0.118f, 0.02f) }) Shapes.Ico(m, SceneryMat.Solid, Face(u, v), new Vector3(0.03f, 0.041f, 0.014f), 1, null, Shapes.Flat(Gilt), extra: new Vector4(0.8f, 0.12f, 0f, 0f));
                SetOwn(m, paw, 0.5f, 0f);
                TileRoof(m, L(0f, beam + 0.33f, 0f), 4.9f, 1.8f, 0.62f, 18, C("#A85A3E"), 11);
                TileRoof(m, L(0f, beam + 0.98f, 0f), 2.7f, 1.25f, 0.46f, 10, C("#A85A3E"), 12);
                Shapes.RoundedBox(m, SceneryMat.Solid, L(0f, beam + 0.86f, 0f), new Vector3(1.7f, 0.42f, 0.5f), dark, 0.02f, WoodEx);
                // đèn lồng treo dưới xà
                SilkLantern(m, W(-0.86f, beam - 0.5f, -0.02f), 0.17f, Silks[0], 1);
                SilkLantern(m, W(0.86f, beam - 0.5f, -0.02f), 0.17f, Silks[0], 2);
                SilkLantern(m, W(-1.98f, beam + 0.08f, -0.3f), 0.14f, Silks[1], 3);
                SilkLantern(m, W(1.98f, beam + 0.08f, -0.3f), 0.14f, Silks[1], 4);
                _taken.Add(new Vector3(q.X, q.Y, 2.6f));
                foreach (float s in new[] { -1f, 1f }) Occlude(W(s * (px + 0.4f), 0f, 0f), 0.75f);
            }

            // ------------------------------------------------------------------ trống hội

            /// <summary>Trống hội: khung riêng (gốc = chân giá, mặt trống quay về −Z) để trong trận nảy theo nhịp đếm.</summary>
            private void CourtDrums()
            {
                MeshData m = _s.Drum;
                var body = new MeshData();
                Vector4 red = C("#A5291F"), hide = C("#E9D9B4");
                const float r = 0.37f, len = 0.62f;
                Shapes.Lathe(body, SceneryMat.Solid, Matrix4x4.Identity, new[] { new Vector2(r, -len * 0.5f), new Vector2(r * 1.02f, -len * 0.44f), new Vector2(r * 1.13f, -len * 0.2f), new Vector2(r * 1.17f, 0f), new Vector2(r * 1.13f, len * 0.2f), new Vector2(r * 1.02f, len * 0.44f), new Vector2(r, len * 0.5f) }, 20,
                    (p, n) => Pal.WithA(Math.Abs(p.Y) > len * 0.42f ? Gilt : Pal.Mul(red, 0.82f + 0.22f * (float)Math.Cos(Math.Atan2(p.Z, p.X) * 10.0)), 0f), new Vector4(0.45f, 0f, 0f, 0f));
                foreach (float s in new[] { -1f, 1f })   // 2 mặt da: mép trong sáng, tâm sẫm vì đánh nhiều
                    Shapes.Lathe(body, SceneryMat.Solid, Matrix4x4.CreateRotationX(s < 0f ? Pi : 0f), new[] { new Vector2(r, len * 0.5f), new Vector2(r * 0.94f, len * 0.5f + 0.02f), new Vector2(r * 0.6f, len * 0.5f + 0.022f), new Vector2(r * 0.55f, len * 0.5f + 0.022f), new Vector2(0.001f, len * 0.5f + 0.022f) }, 20,
                        (p, n) => Pal.WithA(p.X * p.X + p.Z * p.Z < r * r * 0.33f ? C("#C9A878") : hide, 0f), new Vector4(0.12f, 0f, 0f, 0.35f));
                for (int k = 0; k < 18; k++)   // đinh đồng quanh mặt trước
                {
                    float a = k / 18f * 2f * Pi;
                    Shapes.Ico(body, SceneryMat.Solid, Matrix4x4.CreateTranslation((float)Math.Cos(a) * r * 1.01f, len * 0.43f, (float)Math.Sin(a) * r * 1.01f), new Vector3(0.022f), 0, null, Shapes.Flat(Gilt), extra: new Vector4(0.8f, 0f, 0f, 0f));
                }
                // trục trống: +Y của khối → −Z (hướng vào sới), ngửa lên 14°
                m.Append(body, Matrix4x4.CreateRotationX(-Pi * 0.5f + 14f * Pi / 180f) * Matrix4x4.CreateTranslation(0f, 0.86f, 0f));
                PaintFn wood = CourtWood(C("#5B2A20"), 4);
                foreach (float z in new[] { -0.2f, 0.2f })
                foreach (float s in new[] { -1f, 1f })
                    Shapes.Tube(m, SceneryMat.Solid, new[] { new Vector3(s * 0.44f, -0.12f, z), new Vector3(-s * 0.3f, 0.62f, z * 0.9f) }, new[] { 0.045f, 0.04f }, 6, wood, true, true, extra: WoodEx);
                foreach (float s in new[] { -1f, 1f }) Shapes.Tube(m, SceneryMat.Solid, new[] { new Vector3(s * 0.4f, 0f, -0.26f), new Vector3(s * 0.4f, 0f, 0.26f) }, new[] { 0.032f, 0.032f }, 6, wood, true, true, extra: WoodEx);
                foreach (float s in new[] { -1f, 1f })
                {
                    Vector3 at = At(s * 0.62f, 6.95f);
                    _s.DrumAt.Add(new Vector4(at, FaceIn(at)));
                    Take(at, 0.75f);
                }
            }

            // ------------------------------------------------------------------ hàng rào tre, đèn lồng, cờ

            private void Bamboo(MeshData m, Vector3 a, Vector3 b, float r, int seed, bool nodes)
            {
                float len = Vector3.Distance(a, b), tone = 0.82f + 0.36f * Rand(seed, 1, 1071);
                Vector4 c = Pal.Mul(Pal.Lerp(BambooDry, C("#8E9A52"), Rand(seed, 2, 1071) * 0.7f), tone);
                if (!nodes)
                {
                    Shapes.Tube(m, SceneryMat.Solid, new[] { a, b }, new[] { r, r * 0.9f }, 5, Shapes.Flat(c), false, false, extra: new Vector4(0.25f, 0f, 0.5f, 0f));
                    return;
                }
                var path = new List<Vector3>();
                var radii = new List<float>();
                int n = Math.Max(1, (int)(len / 0.32f));
                for (int i = 0; i <= n; i++)
                {
                    float t = i / (float)n;
                    if (i > 0 && i < n)
                    {
                        path.Add(Vector3.Lerp(a, b, t - 0.02f));
                        radii.Add(r);
                    }
                    path.Add(Vector3.Lerp(a, b, t));
                    radii.Add(i > 0 && i < n ? r * 1.16f : r);
                    if (i <= 0 || i >= n) continue;
                    path.Add(Vector3.Lerp(a, b, t + 0.02f));
                    radii.Add(r);
                }
                Shapes.Tube(m, SceneryMat.Solid, path, radii, 6, (p, q) =>
                {
                    float f = p.Y * n;
                    bool node = p.Y > 0.02f && p.Y < 0.98f && Math.Abs(f - (float)Math.Round(f)) < 0.01f;
                    return Pal.WithA(node ? BambooNode : c, 0f);
                }, false, true, extra: new Vector4(0.25f, 0f, 0.5f, 0f));
            }

            /// <summary>Hàng rào tre mắt cáo thấp quanh sới, chừa cổng.</summary>
            private void CourtFence()
            {
                MeshData m = _s.Low;
                const int posts = 40;
                const float open = 0.44f;   // rad 2 bên cổng (tường đá + trống nằm trong khoảng này)
                Vector3 P(int i, float h, float dr = 0f)
                {
                    float a = _spec.GateAngle + open + (2f * Pi - 2f * open) * i / posts, r = FenceR + 0.14f * (float)Math.Sin(i * 1.7f) + dr;
                    Vector2 q = Polar(r, a);
                    return new Vector3(q.X, CourtHeight(q.X, q.Y) + h, q.Y);
                }
                for (int i = 0; i <= posts; i++)
                {
                    Vector3 foot = P(i, -0.08f), top = P(i, 0.6f + 0.05f * Rand(i, 2, 1081));
                    Bamboo(m, foot, top, 0.036f, i, true);
                    Occlude(foot, 0.12f);
                    if (i == posts) break;
                    foreach (float h in new[] { 0.16f, 0.5f }) Bamboo(m, P(i, h, -0.035f), P(i + 1, h + 0.012f, -0.035f), 0.022f, 100 + i, false);
                    Bamboo(m, P(i, 0.08f, 0.03f), P(i + 1, 0.56f, 0.03f), 0.015f, 200 + i, false);
                    Bamboo(m, P(i, 0.56f, 0.045f), P(i + 1, 0.08f, 0.045f), 0.015f, 300 + i, false);
                }
            }

            /// <summary>8 cần tre cong treo đèn lồng, đúng 8 hướng nút sáng trên sới.</summary>
            private void CourtLanterns()
            {
                for (int k = 0; k < 8; k++)
                {
                    float from = (k + 0.5f) / 8f * 2f * Pi;
                    Vector3 foot = At(from, 6.62f);
                    MeshData m = Math.Abs(WrapAngle(from)) < 2f ? _s.Low : Sector(foot);
                    float a = _spec.GateAngle + from;
                    var into = new Vector3(-(float)Math.Cos(a), 0f, -(float)Math.Sin(a));
                    Vector3 P(float h, float d) => foot + new Vector3(0f, h, 0f) + into * d;
                    Shapes.Tube(m, SceneryMat.Solid, new[] { P(-0.1f, 0f), P(0.6f, -0.05f), P(1.2f, -0.02f), P(1.52f, 0.12f), P(1.62f, 0.34f), P(1.56f, 0.5f) }, new[] { 0.032f, 0.029f, 0.025f, 0.02f, 0.015f, 0.01f }, 6, CourtWood(Pal.Mul(BambooDry, 0.85f), k), true, true, extra: new Vector4(0.25f, 0f, 0.6f, 0f));
                    SilkLantern(m, P(1.56f, 0.48f), 0.155f, Silks[k % Silks.Length], 10 + k);
                    Take(foot, 0.3f);
                }
            }

            /// <summary>Cờ hội: 5 khung màu lồng nhau, tua răng cưa 3 mép; ô giữa là màu hệ của bên đó.</summary>
            private void FestivalFlag(Vector3 foot, float h, float size, float yaw, bool mine, int turnColors)
            {
                MeshData m = Sector(foot);
                var heart = new CourtCloth { Mesh = m, Mine = mine };
                _s.Cloths.Add(heart);
                Shapes.Tube(m, SceneryMat.Solid, new[] { foot - new Vector3(0f, 0.12f, 0f), foot + new Vector3(0f, h, 0f) }, new[] { 0.036f, 0.022f }, 6, CourtWood(Pal.Mul(Lacquer, 0.95f), 6), true, true, extra: WoodEx);
                Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(foot + new Vector3(0f, h + 0.05f, 0f)), new Vector3(0.045f, 0.075f, 0.045f), 1, null, Shapes.Flat(Gilt), extra: new Vector4(0.8f, 0.1f, 0f, 0f));
                float a = yaw * Pi / 180f;
                var d = new Vector3((float)Math.Sin(a), 0f, (float)Math.Cos(a));
                var side = new Vector3(d.Z, 0f, -d.X);
                Vector4[] frame = { C("#C8332A"), C("#E3B23C"), C("#2E7F5A"), C("#EDE6D6"), C("#2F66A8") };
                const int cells = 10;
                float top = h - 0.1f;
                Vector3 nrm = Vector3.Normalize(side + new Vector3(0f, 0.8f, 0f));
                Vector3 P(float u, float v) => foot + new Vector3(0f, top - size * (v + 0.1f * u * u), 0f) + d * (0.03f + size * u * 0.97f) + side * (float)(Math.Sin(u * 5.2 + v * 1.4) * 0.07 * u * size);
                float Fold(float u, float v) => 0.84f + 0.2f * (float)Math.Cos(u * 5.2 + v * 1.4);
                Vector4 Shade(Vector4 c, float u, float v) => Pal.WithA(Pal.Mul(c, Fold(u, v)), u * 0.85f);
                for (int j = 0; j < cells; j++)
                for (int i = 0; i < cells; i++)
                {
                    int ring = Math.Min(Math.Min(i, j), Math.Min(cells - 1 - i, cells - 1 - j));
                    Vector4 c = ring >= 3 ? Vector4.One : frame[(ring + turnColors) % frame.Length];
                    float u0 = i / (float)cells, u1 = (i + 1) / (float)cells, v0 = j / (float)cells, v1 = (j + 1) / (float)cells;
                    int q = m.AddVertex(P(u0, v1), nrm, Shade(c, u0, v1));
                    m.AddVertex(P(u0, v0), nrm, Shade(c, u0, v0));
                    m.AddVertex(P(u1, v0), nrm, Shade(c, u1, v0));
                    m.AddVertex(P(u1, v1), nrm, Shade(c, u1, v1));
                    m.AddQuad(SceneryMat.Grass, q, q + 1, q + 2, q + 3);
                    if (ring < 3) continue;
                    foreach ((int at, float shade) in new[] { (q, Fold(u0, v1)), (q + 1, Fold(u0, v0)), (q + 2, Fold(u1, v0)), (q + 3, Fold(u1, v1)) })
                    {
                        heart.At.Add(at);
                        heart.Shade.Add(shade);
                    }
                }
                Vector4 fringe = frame[(1 + turnColors) % frame.Length];
                const int teeth = 7;
                for (int e = 0; e < 3; e++)   // tua: trên, dưới, mép bay
                for (int k = 0; k < teeth; k++)
                {
                    float t0 = k / (float)teeth, t1 = (k + 1) / (float)teeth, tm = (t0 + t1) * 0.5f;
                    (float u, float v) A = e == 0 ? (t0, 0f) : e == 1 ? (t0, 1f) : (1f, t0), B = e == 0 ? (t1, 0f) : e == 1 ? (t1, 1f) : (1f, t1), T = e == 0 ? (tm, -0.1f) : e == 1 ? (tm, 1.1f) : (1.1f, tm);
                    int q = m.AddVertex(P(A.u, A.v), nrm, Shade(fringe, A.u, A.v));
                    m.AddVertex(P(B.u, B.v), nrm, Shade(fringe, B.u, B.v));
                    m.AddVertex(P(T.u, T.v), nrm, Shade(fringe, T.u, T.v));
                    m.AddTri(SceneryMat.Grass, q, q + 1, q + 2);
                }
                Take(foot, 0.25f);
            }

            private void CourtFlags()
            {
                // nhìn từ máy quay: bên trái cổng là cờ của bé mình, bên phải là cờ đối thủ (góc dương quay sang trái)
                int i = 0;
                foreach ((float from, float r, float h, float size) in new[] { (0.42f, 7.75f, 3.3f, 1.05f), (-0.42f, 7.75f, 3.3f, 1.05f), (0.97f, 7.05f, 2.75f, 0.92f), (-0.97f, 7.05f, 2.75f, 0.92f), (1.72f, 7.1f, 2.75f, 0.92f), (-1.72f, 7.1f, 2.75f, 0.92f) })
                {
                    Vector3 foot = At(from, r);
                    // cờ bay cùng chiều gió, gần như vuông góc với hướng máy nhìn
                    FestivalFlag(foot, h, size, YawOut(_spec.GateAngle) + 78f + 9f * Rand(i, 5, 1091), from > 0f, i++);
                }
                _s.Dye(_spec.FlagMine, _spec.FlagFoe);
            }

            // ------------------------------------------------------------------ cây, xóm nhà

            private void Tree(TreeKind kind, float from, float r, float scale, bool low, MeshData into = null)
            {
                Vector3 at = At(from, r);
                TreeModel t = TreeGen.Build(kind, 1101 + (int)(r * 10f) + (int)(from * 37f), scale, low);
                (into ?? Sector(at)).Append(t.Mesh, Shapes.Place(at - new Vector3(0f, 0.05f, 0f), _rng.Range(0f, 360f)));
                Take(at, Math.Max(0.4f, t.TrunkRadius * 2.4f));
                if (kind != TreeKind.Cherry) return;
                for (int k = 0; k < 5; k++)   // thảm cánh hoa dưới gốc
                {
                    Vector2 o = _rng.InDisc() * 1.9f * scale;
                    float x = at.X + o.X, z = at.Z + o.Y;
                    if (x * x + z * z < 6.1f * 6.1f) continue;
                    _s.Plants.Append(FloraGen.Clump(ClumpKind.Petals, 40 + k), Shapes.Place(new Vector3(x, CourtHeight(x, z) + 0.015f, z), _rng.Range(0f, 360f), _rng.Range(1f, 1.7f)));
                }
            }

            private void CourtTrees()
            {
                foreach ((float a, float r, float s) in new[] { (0.86f, 9.7f, 1.3f), (-0.84f, 10f, 1.36f), (0.4f, 12.8f, 1.42f), (-0.42f, 12.4f, 1.36f) }) Tree(TreeKind.Cherry, a, r, s, false);
                foreach ((float a, float r, float s) in new[] { (1.38f, 9.1f, 1.12f), (-1.42f, 9.2f, 1.18f), (2.02f, 9f, 1.2f), (-2.08f, 8.8f, 1.2f), (2.72f, 9.2f, 1.1f), (-2.66f, 9.4f, 1.15f) }) Tree(TreeKind.Cherry, a, r, s, true);
                Tree(TreeKind.Willow, 1.1f, 14.4f, 1.3f, true, _s.Far);
                Tree(TreeKind.Oak, -1.12f, 14.8f, 1.35f, true, _s.Far);
                TreeKind[] kinds = { TreeKind.Oak, TreeKind.Willow, TreeKind.Oak, TreeKind.Pine, TreeKind.Cherry, TreeKind.Oak };
                for (int i = 0; i < 34; i++)   // lùm cây xa hai bên xóm nhà, dày phía trước mặt máy
                {
                    float side = i % 2 == 0 ? 1f : -1f, a = i % 4 == 3 ? _rng.Range(-Pi, Pi) : side * _rng.Range(0.16f, 1.1f), r = _rng.Range(23f, 50f);
                    Vector3 at = At(a, r);
                    if (CourtRoad(at.X, at.Z, out float along) < 2.6f && along > 0f || Math.Abs(WrapAngle(a)) < 0.42f && r < 36f) continue;
                    _s.Far.Append(TreeGen.Distant(kinds[i % kinds.Length], 1201 + i, _rng.Range(0.95f, 1.5f)), Shapes.Place(at - new Vector3(0f, 0.1f, 0f), _rng.Range(0f, 360f)));
                }
            }

            /// <summary>Nhà tranh xa: tường vôi, mái rơm 2 dốc, cửa gỗ.</summary>
            private void Hut(float from, float r, float yaw, float s)
            {
                Vector3 at = At(from, r);
                Matrix4x4 xf = Shapes.Place(at - new Vector3(0f, 0.15f, 0f), yaw, s);
                MeshData m = _s.Far;
                Matrix4x4 L(float x, float y, float z) => Matrix4x4.CreateTranslation(x, y, z) * xf;
                Shapes.RoundedBox(m, SceneryMat.Solid, L(0f, 0.75f, 0f), new Vector3(3.4f, 1.6f, 2.2f), CourtRock(C("#E4D3AE"), 3, 0f), 0f, new Vector4(0f, 0f, 0f, 0.4f));
                Shapes.RoundedBox(m, SceneryMat.Solid, L(-0.3f, 0.62f, -1.11f), new Vector3(0.7f, 1.25f, 0.06f), Shapes.Flat(Timber), 0f, WoodEx);
                int w0 = m.VertexCount;
                Shapes.RoundedBox(m, SceneryMat.Solid, L(0.95f, 0.85f, -1.11f), new Vector3(0.6f, 0.5f, 0.06f), Shapes.Flat(Lit ? C("#FFC36A") : C("#4A3A2C")), 0f, new Vector4(0f, Lit ? 0.9f : 0f, 0f, 0f));
                SetOwn(m, w0, 0f, 0f);
                var roof = new MeshData();
                Vector4 thatch = C("#A98A50");
                const int n = 8;
                foreach (float sd in new[] { -1f, 1f })
                {
                    int start = roof.VertexCount;
                    for (int j = 0; j <= 3; j++)
                    for (int i = 0; i <= n; i++)
                    {
                        float u = i / (float)n, t = j / 3f;
                        roof.AddVertex(new Vector3((u - 0.5f) * 4.3f, 2.95f - 1.55f * t + 0.14f * (float)Math.Sin(t * Pi) - (j == 3 ? 0.06f * Rand(i, 5, 1112) : 0f), sd * 1.65f * t), Vector3.UnitY, Pal.Mul(thatch, (0.8f + 0.3f * Rand(i, j, 1111)) * (j == 3 ? 0.55f : j == 0 ? 0.8f : 1f)), default, new Vector4(0f, 0f, 1f, 0f));
                    }
                    for (int j = 0; j < 3; j++)
                    for (int i = 0; i < n; i++)
                    {
                        int q = start + j * (n + 1) + i;
                        if (sd > 0f) roof.AddQuad(SceneryMat.Solid, q, q + n + 1, q + n + 2, q + 1);
                        else roof.AddQuad(SceneryMat.Solid, q, q + 1, q + n + 2, q + n + 1);
                    }
                }
                foreach (float sx in new[] { -1f, 1f })   // 2 đầu hồi
                {
                    int q = roof.AddVertex(new Vector3(sx * 1.7f, 2.9f, 0f), new Vector3(sx, 0f, 0f), Pal.Mul(C("#D6C49C"), 0.9f));
                    roof.AddVertex(new Vector3(sx * 1.7f, 1.45f, -1.1f), new Vector3(sx, 0f, 0f), C("#D6C49C"));
                    roof.AddVertex(new Vector3(sx * 1.7f, 1.45f, 1.1f), new Vector3(sx, 0f, 0f), C("#D6C49C"));
                    if (sx > 0f) roof.AddTri(SceneryMat.Solid, q, q + 2, q + 1);
                    else roof.AddTri(SceneryMat.Solid, q, q + 1, q + 2);
                }
                roof.RecalculateNormals(false);
                m.Append(roof, xf);
                Shapes.Tube(m, SceneryMat.Solid, new[] { Vector3.Transform(new Vector3(-2.2f, 2.97f, 0f), xf), Vector3.Transform(new Vector3(0f, 2.93f, 0f), xf), Vector3.Transform(new Vector3(2.2f, 2.97f, 0f), xf) }, new[] { 0.13f * s, 0.12f * s, 0.13f * s }, 6, Shapes.Flat(Pal.Mul(thatch, 0.75f)), true, true, extra: new Vector4(0f, 0f, 1f, 0f));
                if (Lit) Lamp(Vector3.Transform(new Vector3(0.95f, 0.85f, -1.3f), xf), 1.5f, C("#FFC36A"), 0.5f);
            }

            private void CourtVillage()
            {
                Hut(0.165f, 29f, YawOut(_spec.GateAngle) + 22f, 1.15f);
                Hut(-0.17f, 32f, YawOut(_spec.GateAngle) - 26f, 1.2f);
                Hut(0.36f, 34f, YawOut(_spec.GateAngle) + 40f, 1.15f);
                Hut(-0.02f, 41f, YawOut(_spec.GateAngle) + 4f, 1.25f);
                foreach ((TreeKind k, float a, float r, float sc) in new[] { (TreeKind.Cherry, 0.075f, 33f, 1.15f), (TreeKind.Oak, -0.085f, 36f, 1.3f), (TreeKind.Oak, 0.265f, 30f, 1.2f), (TreeKind.Cherry, -0.275f, 30.5f, 1.2f), (TreeKind.Willow, 0.02f, 47f, 1.5f) })
                {
                    Vector3 p = At(a, r);
                    _s.Far.Append(TreeGen.Distant(k, 1251 + (int)r, sc), Shapes.Place(p - new Vector3(0f, 0.1f, 0f), r * 40f));
                }
                // cây rơm: chóp tròn quanh cọc
                Vector3 hay = At(-0.63f, 13.4f);
                Shapes.Lathe(Sector(hay), SceneryMat.Solid, Shapes.Place(hay - new Vector3(0f, 0.1f, 0f)), new[] { new Vector2(1.02f, 0f), new Vector2(1.2f, 0.35f), new Vector2(1.24f, 0.8f), new Vector2(1.06f, 1.35f), new Vector2(0.66f, 1.95f), new Vector2(0.24f, 2.4f), new Vector2(0.05f, 2.55f) }, 16,
                    (p, n) => Pal.WithA(Pal.Mul(Straw, (0.7f + 0.45f * Fbm((float)Math.Atan2(p.Z, p.X) * 6f, p.Y * 1.3f, 3, 1121)) * (0.7f + 0.3f * Clamp01(p.Y))), 0f), new Vector4(0f, 0f, 1f, 0f));
                Shapes.Tube(Sector(hay), SceneryMat.Solid, new[] { hay + new Vector3(0f, 2.2f, 0f), hay + new Vector3(0.05f, 3.05f, 0f) }, new[] { 0.05f, 0.035f }, 6, Shapes.Flat(Timber), extra: WoodEx);
                Take(hay, 1.3f);
                foreach ((float a, float r) in new[] { (0.245f, 8.75f), (0.31f, 8.45f), (-0.3f, 8.7f) })   // chum sành bên tường cổng
                {
                    Vector3 p = At(a, r);
                    Jar(p, C("#8A4B32"), C("#5E3324"));
                    _taken.Add(new Vector3(p.X, p.Z, 0.35f));
                }
                foreach ((float a, float yaw) in new[] { (1.2f, 0f), (-1.2f, 0f), (-1.95f, 4f) })   // ghế băng ngồi xem
                {
                    Vector3 p = At(a, 8.05f);
                    Matrix4x4 xf = Shapes.Place(p, FaceIn(p) + yaw);
                    Shapes.RoundedBox(_s.Low, SceneryMat.Solid, Matrix4x4.CreateTranslation(0f, 0.36f, 0f) * xf, new Vector3(1.5f, 0.09f, 0.34f), CourtWood(C("#9A7350"), 7), 0.02f, WoodEx);
                    foreach (float s in new[] { -0.52f, 0.52f }) Shapes.Tube(_s.Low, SceneryMat.Solid, new[] { Vector3.Transform(new Vector3(s, -0.1f, 0f), xf), Vector3.Transform(new Vector3(s, 0.32f, 0f), xf) }, new[] { 0.15f, 0.13f }, 8, CourtWood(Timber, 9), extra: WoodEx);
                    Take(p, 0.6f);
                }
            }

            // ------------------------------------------------------------------ hoa cỏ, khách xem

            private void Blades(BladeMesh b)
            {
                MeshData m = _s.Plants;
                int v0 = m.VertexCount;
                m.Reserve(b.VertexCount, SceneryMat.Grass, b.TriangleCount);
                for (int i = 0; i < b.VertexCount; i++)
                {
                    uint c = b.Col[i];
                    m.AddVertex(b.Pos[i], b.Nrm[i], new Vector4((c & 255u) / 255f, ((c >> 8) & 255u) / 255f, ((c >> 16) & 255u) / 255f, (c >> 24) / 255f));
                }
                for (int i = 0; i + 2 < b.Tris.Count; i += 3) m.AddTri(SceneryMat.Grass, v0 + b.Tris[i], v0 + b.Tris[i + 1], v0 + b.Tris[i + 2]);
            }

            private bool OnRoad(float x, float z, float extra) => CourtRoad(x, z, out float along) < RoadHalf + extra && along > 0f;

            private void CourtPlants()
            {
                // bụi hoa dọc rào: đỗ quyên + cẩm tú cầu
                Vector4[] blooms = { C("#F2A6C2"), C("#F4F1EA"), C("#E86F8E"), C("#8FA8E8"), C("#C79BE0") };
                foreach ((float a, float r, float s, bool azalea) in new[] { (0.77f, 7.95f, 0.46f, true), (-0.76f, 8f, 0.5f, false), (1.02f, 8.1f, 0.42f, false), (-1.02f, 7.95f, 0.44f, true), (1.5f, 7.95f, 0.5f, true), (-1.55f, 8.05f, 0.46f, true), (1.9f, 8f, 0.48f, false), (-1.8f, 8.1f, 0.42f, false), (2.35f, 7.95f, 0.44f, true), (-2.4f, 8f, 0.46f, true) })
                {
                    Vector3 at = At(a, r);
                    int id = (int)(Math.Abs(a) * 50f) + (azalea ? 1 : 0);
                    _s.Plants.Append(TreeGen.Bush(1301 + id, s, blooms[id % blooms.Length], azalea), Shapes.Place(at - new Vector3(0f, 0.03f, 0f), _rng.Range(0f, 360f)));
                    Take(at, s * 0.9f);
                }
                // khóm hoa thấp 2 bên hàng rào
                ClumpKind[] kinds = { ClumpKind.Meadow, ClumpKind.Lavender, ClumpKind.Meadow, ClumpKind.Wild, ClumpKind.Hosta, ClumpKind.Fern };
                for (int i = 0; i < 44; i++)
                {
                    if (!Spot(6.15f, i % 3 == 0 ? 11f : 8.7f, 0.22f, out Vector3 at, false)) continue;
                    if (OnRoad(at.X, at.Z, 0.3f)) continue;
                    ClumpKind k = kinds[i % kinds.Length];
                    _s.Plants.Append(FloraGen.Clump(k, 1401 + i, 1f), Shapes.Place(at, _rng.Range(0f, 360f), _rng.Range(0.95f, 1.45f)));
                }
                var b = new BladeMesh("Court");
                void Grass(float x, float z, float h, int blades, bool tall)
                {
                    if (OnRoad(x, z, 0f)) return;
                    CourtLook(x, z, out Vector4 c, out Vector2 uv, out Vector4 _);
                    if (uv.X > 0.45f && x * x + z * z < 36f) return;
                    int id = (int)(x * 911f) ^ (int)(z * 577f);
                    GrassBlades.Tuft(b, new Vector3(x, CourtHeight(x, z) - 0.01f, z), Vector3.UnitY, id, h, 0.055f + h * 0.25f, blades, 0.016f + 0.03f * h, c, c.W * 0.7f, 0.06f, tall);
                }
                for (int i = 0; i < 180; i++)   // cỏ ôm chân vòng rơm
                {
                    float a = (i + _rng.Next()) / 180f * 2f * Pi, r = 5.78f + 0.5f * _rng.Next() * _rng.Next();
                    Vector2 p = Polar(r, a);
                    Grass(p.X, p.Y, _rng.Range(0.09f, 0.19f), 4, false);
                }
                for (int i = 0; i < 210; i++)   // cỏ dưới chân rào, thưa dần
                {
                    float a = _rng.Range(0f, 2f * Pi), t = _rng.Next(), r = i % 2 == 0 ? FenceR + _rng.Range(-0.28f, 0.28f) : Lerp(6.2f, 11.5f, t);
                    Vector2 p = Polar(r, a);
                    bool tall = i % 5 == 0;
                    Grass(p.X, p.Y, tall ? _rng.Range(0.26f, 0.4f) : _rng.Range(0.1f, 0.22f), 4, tall);
                }
                for (int i = 0; i < 90; i++)   // cúc, mao lương, hoa tím li ti trong cỏ
                {
                    float a = _rng.Range(0f, 2f * Pi), r = Lerp(6f, 10.5f, _rng.Next());
                    Vector2 p = Polar(r, a);
                    if (OnRoad(p.X, p.Y, 0.1f)) continue;
                    GrassBlades.LawnFlower(b, new Vector3(p.X, CourtHeight(p.X, p.Y), p.Y), i * 31, i % 5 == 0 ? 2 : i % 3 == 0 ? 1 : 0, _rng.Range(0.1f, 0.18f), _rng.Range(0.026f, 0.04f), 1f);
                }
                Blades(b);
                // cánh đào gió dồn vào chân vòng rơm, lác đác vài đám nhỏ trong sới
                for (int i = 0; i < 26; i++)
                {
                    float a = _rng.Range(0f, 2f * Pi), r = i < 19 ? _rng.Range(5.02f, 5.38f) : _rng.Range(2.4f, 4.6f);
                    Vector2 p = Polar(r, a);
                    _s.Plants.Append(FloraGen.Clump(ClumpKind.Petals, 60 + i % 7), Shapes.Place(new Vector3(p.X, 0.016f, p.Y), _rng.Range(0f, 360f), i < 19 ? _rng.Range(0.4f, 0.75f) : _rng.Range(0.3f, 0.5f)));
                }
            }

            private void CourtGuests()
            {
                void Sit(CourtGuestKind kind, float from, float r, float turn = 0f)
                {
                    Vector3 at = At(from, r);
                    _s.Guests.Add(new CourtGuest { Kind = kind, Pos = at, Yaw = FaceIn(at) + 180f + turn });
                    Occlude(at, kind == CourtGuestKind.Duckling ? 0.08f : 0.15f);
                }
                Sit(CourtGuestKind.Rabbit, 0.93f, 6.3f, 8f);
                Sit(CourtGuestKind.Rabbit, 1.03f, 6.42f, -12f);
                Sit(CourtGuestKind.Rabbit, -1.42f, 6.35f, 10f);
                Sit(CourtGuestKind.Duck, -0.9f, 6.42f, -14f);
                Sit(CourtGuestKind.Duckling, -0.975f, 6.28f, 6f);
                Sit(CourtGuestKind.Duckling, -1.02f, 6.42f, -4f);
                Sit(CourtGuestKind.Duckling, -1.075f, 6.26f, 12f);
            }

            // ------------------------------------------------------------------ đèn hắt

            /// <summary>Chiều / tối: đèn lồng hắt ấm xuống đất (UV1.y âm, shader Terrain nhân màu đèn) và lên cỏ cây quanh đèn (sáng màu đỉnh).</summary>
            private void CourtWarmth()
            {
                float K(Vector3 p)
                {
                    float a = 0f;
                    foreach (ArenaGlow g in _glows)
                    {
                        float d2 = Vector3.DistanceSquared(g.Pos, p), r2 = g.Radius * g.Radius;
                        if (d2 >= r2) continue;
                        float k = 1f - d2 / r2;
                        a += g.A * k * k;
                    }
                    return a;
                }
                MeshData m = _s.Ground;
                var ground = new bool[m.VertexCount];
                foreach (int i in m.Tris[(int)SceneryMat.Terrain]) ground[i] = true;
                for (int i = 0; i < m.VertexCount; i++)
                {
                    if (!ground[i]) continue;
                    Vector4 e = m.Extra[i];
                    m.Extra[i] = new Vector4(e.X, -Math.Min(1f, K(m.Pos[i]) / 2.5f), e.Z, e.W);
                }
                float power = Light == CourtLight.Night ? 1.5f : 0.6f;
                foreach (MeshData p in new[] { _s.Plants, _s.Sectors[0], _s.Sectors[1], _s.Sectors[2], _s.Sectors[3], _s.Sectors[4], _s.Sectors[5], _s.Sectors[6], _s.Sectors[7] })
                {
                    var soft = new bool[p.VertexCount];
                    foreach (int i in p.Tris[(int)SceneryMat.Grass]) soft[i] = true;
                    foreach (int i in p.Tris[(int)SceneryMat.Foliage]) soft[i] = true;
                    for (int i = 0; i < p.VertexCount; i++)
                    {
                        if (!soft[i]) continue;
                        float k = K(p.Pos[i]) * power;
                        if (k < 0.01f) continue;
                        Vector4 c = p.Col[i];
                        p.Col[i] = new Vector4(Math.Min(1f, c.X * (1f + k)), Math.Min(1f, c.Y * (1f + 0.62f * k)), Math.Min(1f, c.Z * (1f + 0.2f * k)), c.W);
                    }
                }
            }
        }
    }
}
