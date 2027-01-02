using System;
using System.Collections.Generic;
using System.Numerics;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    /// <summary>1 khóm hoa xuân: chỗ, hướng, cỡ, kiểu (chẵn lẻ lần lượt uất kim hương / thủy tiên / dạ lan hương, đổi màu theo số).</summary>
    public struct SpringSpot
    {
        public Vector3 At;
        public float Yaw, Scale;
        public int Variant;
    }

    /// <summary>
    /// Đồ riêng của mùa xuân (G112), dựng bằng code: khóm uất kim hương, thủy tiên, dạ lan hương mọc ven lối và chim én. C# thuần.
    /// Hoa dùng vật liệu Grass (màu đỉnh, A = độ lay) nên lay gió, dạt quanh chân bé, đọng tuyết như cỏ. Chim: vật liệu Solid, +Z = đầu.
    /// </summary>
    public static class SpringGen
    {
        public const int Variants = 9;

        private static readonly string[] TulipTone = { "#E8455A", "#F7A8C4", "#FFD34A", "#F4F0E6" };
        private static readonly string[] HyacinthTone = { "#8E7BE0", "#F08DB8", "#7FB2F0" };
        private static readonly Vector4 Leaf = Pal.Hex("#5E9A4A"), LeafTip = Pal.Hex("#9CCB6A"), Stem = Pal.Hex("#7CB45C");

        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        /// <summary>1 khóm 5–8 bông, rộng ~0,45 m, cao ~0,3 m.</summary>
        public static MeshData Clump(int variant)
        {
            var m = new MeshData("Spring_" + variant);
            var rnd = new SceneryRng(9100 + variant * 17);
            int kind = variant % 3, tone = variant / 3, n = 5 + rnd.Int(4);
            for (int i = 0; i < n; i++)
            {
                float a = i * 2.39996f + rnd.Range(-0.3f, 0.3f), r = 0.2f * (float)Math.Sqrt((i + 0.4f) / n);
                Vector3 foot = V(r * (float)Math.Cos(a), 0f, r * (float)Math.Sin(a));
                float h = (kind == 2 ? 0.2f : 0.27f) * rnd.Range(0.82f, 1.18f);
                Vector3 lean = V((float)Math.Cos(a), 0f, (float)Math.Sin(a)) * rnd.Range(0.01f, 0.06f), top = foot + lean + V(0f, h, 0f);
                Shapes.Tube(m, SceneryMat.Grass, new[] { foot, foot + lean * 0.35f + V(0f, h * 0.55f, 0f), top }, new[] { 0.008f, 0.007f, 0.006f }, 4, (p, q) => Pal.WithA(Stem, Clamp01(p.Y / h) * 0.55f), capEnd: false);
                for (int k = 0; k < 2; k++) Blade(m, foot, a + 1.2f + k * 2.9f + rnd.Range(-0.4f, 0.4f), h * rnd.Range(0.6f, 0.85f), kind == 0 ? 0.03f : 0.017f);
                if (kind == 0) Tulip(m, top, Pal.Hex(TulipTone[(tone + (i % 4 == 3 ? 1 : 0)) % TulipTone.Length]), rnd);
                else if (kind == 1) Daffodil(m, top, a, tone, rnd);
                else Hyacinth(m, top, Pal.Hex(HyacinthTone[tone % HyacinthTone.Length]), rnd);
            }
            return m;
        }

        private static void Blade(MeshData m, Vector3 foot, float ang, float h, float wide)
        {
            Vector3 o = V((float)Math.Cos(ang), 0f, (float)Math.Sin(ang)), side = V(-o.Z, 0f, o.X), nrm = Vector3.Normalize(V(o.X * 0.3f, 1f, o.Z * 0.3f));
            int first = m.VertexCount;
            for (int i = 0; i <= 3; i++)
            {
                float t = i / 3f, w = wide * (1f - t * t) + 0.001f;
                Vector3 p = foot + o * (0.02f + 0.11f * t * t) + V(0f, h * t * (1f - 0.18f * t), 0f);
                Vector4 c = Pal.WithA(Pal.Lerp(Leaf, LeafTip, t), 0.6f * t);
                m.AddVertex(p - side * w, nrm, c);
                m.AddVertex(p + side * w, nrm, c);
            }
            for (int i = 0; i < 3; i++) m.AddQuad(SceneryMat.Grass, first + i * 2, first + i * 2 + 2, first + i * 2 + 3, first + i * 2 + 1);
        }

        /// <summary>Uất kim hương: chén 6 cạnh múi lượn sóng, miệng hơi khép.</summary>
        private static void Tulip(MeshData m, Vector3 at, Vector4 tone, SceneryRng rnd)
        {
            float s = rnd.Range(0.9f, 1.15f);
            var prof = new[] { new Vector2(0.004f, -0.004f), new Vector2(0.026f, 0.008f), new Vector2(0.036f, 0.03f), new Vector2(0.033f, 0.055f), new Vector2(0.024f, 0.078f), new Vector2(0.012f, 0.07f) };
            int first = m.VertexCount;
            Shapes.Lathe(m, SceneryMat.Grass, Matrix4x4.CreateScale(s) * Matrix4x4.CreateRotationY(rnd.Range(0f, 6f)) * Matrix4x4.CreateTranslation(at), prof, 9,
                         (p, n) => Pal.WithA(Pal.Lerp(Pal.Mul(tone, 0.72f), Pal.Mul(tone, 1.08f), Clamp01(p.Y / 0.07f)), 0.6f));
            for (int i = first; i < m.VertexCount; i++)   // 3 cánh ngoài nhô lên, 3 cánh trong thấp hơn
            {
                Vector3 d = m.Pos[i] - at;
                float up = Clamp01(d.Y / (0.078f * s));
                m.Pos[i] += V(0f, 0.014f * s * up * up * (float)Math.Cos(3.0 * Math.Atan2(d.Z, d.X)), 0f);
            }
        }

        /// <summary>Thủy tiên: 6 cánh xoè ngả ra, giữa là cái loa nhỏ.</summary>
        private static void Daffodil(MeshData m, Vector3 at, float ang, int tone, SceneryRng rnd)
        {
            Vector4 petal = Pal.Hex(tone % 2 == 0 ? "#FFE36B" : "#FFFBEF"), cup = Pal.Hex(tone == 2 ? "#FF9A3C" : "#F7B52C");
            Vector3 face = Vector3.Normalize(V((float)Math.Cos(ang), 0.75f, (float)Math.Sin(ang))), u = Vector3.Normalize(Vector3.Cross(face, Vector3.UnitY)), v = Vector3.Cross(face, u);
            Vector3 lit = Vector3.Normalize(face + Vector3.UnitY);
            for (int i = 0; i < 6; i++)
            {
                float a = i * 1.0472f, a0 = a - 0.42f, a1 = a + 0.42f;
                Vector3 D(float q, float r) => at + (u * (float)Math.Cos(q) + v * (float)Math.Sin(q)) * r;
                Vector4 c = Pal.WithA(Pal.Mul(petal, i % 2 == 0 ? 1f : 0.9f), 0.6f);
                int k = m.AddVertex(at, lit, Pal.WithA(Pal.Mul(petal, 0.8f), 0.6f));
                m.AddVertex(D(a0, 0.03f), lit, c);
                m.AddVertex(D(a, 0.052f) - face * 0.006f, lit, c);
                m.AddVertex(D(a1, 0.03f), lit, c);
                m.AddQuad(SceneryMat.Grass, k, k + 1, k + 2, k + 3);
            }
            var xf = new Matrix4x4(u.X, u.Y, u.Z, 0f, face.X, face.Y, face.Z, 0f, v.X, v.Y, v.Z, 0f, at.X, at.Y, at.Z, 1f);
            Shapes.Lathe(m, SceneryMat.Grass, xf, new[] { new Vector2(0.011f, 0f), new Vector2(0.014f, 0.018f), new Vector2(0.02f, 0.028f) }, 8, (p, n) => Pal.WithA(Pal.Mul(cup, 0.75f + p.Y * 12f), 0.6f));
        }

        /// <summary>Dạ lan hương: bắp hoa dày, nhiều bông nhỏ xếp vòng.</summary>
        private static void Hyacinth(MeshData m, Vector3 at, Vector4 tone, SceneryRng rnd)
        {
            const int Rings = 4, Around = 5;
            for (int y = 0; y < Rings; y++)
                for (int i = 0; i < Around; i++)
                {
                    float t = y / (float)(Rings - 1), a = (i + y * 0.5f) * 6.2832f / Around, r = 0.03f * (1f - 0.55f * t * t);
                    Vector3 o = V((float)Math.Cos(a), 0.25f, (float)Math.Sin(a));
                    Shapes.Ico(m, SceneryMat.Grass, Matrix4x4.CreateTranslation(at + V(o.X * r, -0.075f + 0.135f * t, o.Z * r)), V(0.019f, 0.018f, 0.019f), 0, null,
                               Shapes.Flat(Pal.WithA(Pal.Mul(tone, rnd.Range(0.8f, 1.15f)), 0.5f)));
                }
        }

        // ------------------------------------------------------------------ chim én

        /// <summary>Thân chim én dài ~0,3 m (đuôi chẻ), không có cánh: cánh rời để vỗ (<see cref="SwallowWing"/>).</summary>
        public static MeshData Swallow()
        {
            var m = new MeshData("Swallow");
            Vector4 back = Pal.Hex("#27406E"), belly = Pal.Hex("#F7EEE2"), throat = Pal.Hex("#B8492F"), beak = Pal.Hex("#1E1B22");
            Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.Identity, V(0.042f, 0.04f, 0.115f), 2, d => 1f - 0.35f * Math.Max(0f, -d.Z) * Math.Abs(d.Z), (p, n) => Pal.WithA(n.Y < -0.15f ? belly : back, 0f));
            Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(0f, 0.018f, 0.105f), V(0.036f, 0.034f, 0.038f), 2, null, (p, n) => Pal.WithA(n.Y < 0.05f && n.Z > 0f ? throat : back, 0f));
            Shapes.Tube(m, SceneryMat.Solid, new[] { V(0f, 0.016f, 0.135f), V(0f, 0.01f, 0.163f) }, new[] { 0.011f, 0.002f }, 5, Shapes.Flat(Pal.WithA(beak, 0f)));
            for (int s = -1; s <= 1; s += 2)
            {
                Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(s * 0.029f, 0.027f, 0.122f), V(0.006f, 0.007f, 0.007f), 1, null, Shapes.Flat(Pal.WithA(beak, 0f)));
                Sheet(m, V(0f, 0f, -0.075f), V(s * 0.03f, 0f, -0.09f), V(s * 0.085f, 0.004f, -0.255f), V(s * 0.012f, 0f, -0.15f), back, Pal.Mul(back, 0.8f));
            }
            return WalkWonderGen.Sleek(m);
        }

        /// <summary>1 cánh én lưỡi liềm dài 0,26 m, gốc ở (0, 0, 0). `side` = 1 cánh phải (+X), −1 cánh trái.</summary>
        public static MeshData SwallowWing(int side)
        {
            var m = new MeshData("SwallowWing");
            Vector4 back = Pal.Hex("#27406E"), dark = Pal.Hex("#18253F");
            Sheet(m, V(0f, 0f, 0.05f), V(side * 0.13f, 0f, 0.065f), V(side * 0.15f, 0f, -0.012f), V(0f, 0f, -0.05f), back, dark);
            Sheet(m, V(side * 0.13f, 0f, 0.065f), V(side * 0.2f, 0f, 0.035f), V(side * 0.29f, 0f, -0.075f), V(side * 0.15f, 0f, -0.012f), back, dark);
            return WalkWonderGen.Sleek(m);
        }

        private static void Sheet(MeshData m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector4 tone, Vector4 edge)
        {
            for (int s = 1; s >= -1; s -= 2)
            {
                Vector3 n = V(0f, s, 0f);
                int k = m.AddVertex(a, n, Pal.WithA(tone, 0f));
                m.AddVertex(b, n, Pal.WithA(tone, 0f));
                m.AddVertex(c, n, Pal.WithA(edge, 0f));
                m.AddVertex(d, n, Pal.WithA(edge, 0f));
                bool up = Vector3.Cross(b - a, c - a).Y * s > 0f;
                if (up) m.AddQuad(SceneryMat.Solid, k, k + 1, k + 2, k + 3);
                else m.AddQuad(SceneryMat.Solid, k, k + 3, k + 2, k + 1);
            }
        }

        // ------------------------------------------------------------------ chỗ mọc trên đường dạo

        /// <summary>Hoa xuân 2 bên đường mòn: thành từng đám 3–5 khóm, chừa gốc cây, tảng đá, chỗ có nước. Tất định theo bản đồ.</summary>
        public static List<SpringSpot> Along(WalkMap map, IReadOnlyList<Vector3> blockers)
        {
            var list = new List<SpringSpot>();
            var rnd = new SceneryRng(4711);
            foreach (WalkEdge e in map.Edges)
                for (float s = 2f + rnd.Range(0f, 3f); s < e.Length - 1f; s += rnd.Range(5.5f, 10f))
                {
                    Vector2 p = e.Point(s, out Vector2 dir), side = new Vector2(dir.Y, -dir.X) * (rnd.Chance(0.5f) ? 1f : -1f);
                    Vector2 mid = p + side * rnd.Range(1.5f, 2.3f);
                    int n = 3 + rnd.Int(3), tone = rnd.Int(Variants);
                    for (int i = 0; i < n; i++)
                    {
                        Vector2 q = mid + dir * ((i - (n - 1) * 0.5f) * 0.55f) + rnd.InDisc() * 0.22f;
                        if (map.Water(q.X, q.Y, out _) || Trod(map, q) || Hit(blockers, q)) continue;
                        list.Add(new SpringSpot { At = new Vector3(q.X, map.Height(q.X, q.Y) - 0.01f, q.Y), Yaw = rnd.Range(0f, 360f), Scale = rnd.Range(0.85f, 1.25f), Variant = (tone + (i % 3 == 2 ? 3 : 0)) % Variants });
                    }
                }
            return list;
        }

        private static bool Trod(WalkMap map, Vector2 q)
        {
            foreach (WalkEdge e in map.Edges)
                if (PolylineDistance(e.Points, q, out _) < 1.05f) return true;
            return false;
        }

        private static bool Hit(IReadOnlyList<Vector3> blockers, Vector2 q)
        {
            if (blockers == null) return false;
            foreach (Vector3 b in blockers)
                if (Vector2.Distance(new Vector2(b.X, b.Y), q) < b.Z + 0.25f) return true;
            return false;
        }
    }

    public sealed partial class SceneryPlan
    {
        /// <summary>Chỗ hoa xuân mọc trong vườn: từng đám ven lối mòn và góc trống, không đè lối đi, đồ chơi, luống rau.</summary>
        public List<SpringSpot> SpringSpots(int most = 54)
        {
            var list = new List<SpringSpot>();
            var rnd = new SceneryRng(2026);
            GardenLayout l = Terrain.Layout;
            for (int tries = 0; tries < 700 && list.Count < most; tries++)
            {
                var mid = new Vector2(rnd.Range(l.Min.X + 0.7f, l.Max.X - 0.7f), rnd.Range(l.Min.Y + 0.7f, l.Max.Y - 0.7f));
                float path = PathDistance(mid);
                if (path > 2.2f && !rnd.Chance(0.25f)) continue;   // phần lớn mọc ven lối
                if (!Free(mid, 0.25f, true, false, 0.4f)) continue;
                bool dig = false;
                foreach (Vector2 d in l.DigSpots) dig |= Vector2.Distance(d, mid) < 1.3f;   // không mọc trên ụ đất bé đào
                if (dig) continue;
                int n = 3 + rnd.Int(3), tone = rnd.Int(SpringGen.Variants);
                for (int i = 0; i < n && list.Count < most; i++)
                {
                    Vector2 q = mid + rnd.InDisc() * 0.6f;
                    if (!Free(q, 0.16f, true, false, 0.35f)) continue;
                    bool close = false;
                    foreach (SpringSpot o in list) close |= Vector2.Distance(new Vector2(o.At.X, o.At.Z), q) < 0.34f;
                    if (close) continue;
                    list.Add(new SpringSpot { At = G(q, -0.01f), Yaw = rnd.Range(0f, 360f), Scale = rnd.Range(0.85f, 1.2f), Variant = (tone + (i % 3 == 2 ? 3 : 0)) % SpringGen.Variants });
                }
            }
            return list;
        }
    }
}
