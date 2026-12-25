using System;
using System.Numerics;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    /// <summary>
    /// Đồ làm nổi cổng thi đấu ở sân sau (26/12, Dat: "cổng thi đấu thể hiện rõ ra để dễ click"): huy hiệu 2 kiếm chéo trên xà cổng,
    /// 2 chậu lửa và thảm đỏ dẫn vào cổng. Mặt trước nhìn -Z (camera), gốc = chân món.
    /// </summary>
    public static class GateGen
    {
        /// <summary>Chỗ gắn huy hiệu trong khung cổng (cổng cỡ gốc 2,6 m): giữa xà, nhô ra trước.</summary>
        public static readonly Vector3 EmblemAt = new Vector3(0f, 3.0f, -0.12f);

        /// <summary>2 chậu lửa: lệch sang bên và ra trước cổng (m, vườn).</summary>
        public const float BowlX = 1.75f, BowlZ = -1.5f;

        /// <summary>Miệng chậu lửa cao so với chân.</summary>
        public const float FlameY = 0.98f;

        public const float CarpetHalf = 0.72f, CarpetFrom = 0.25f, CarpetTo = -2.75f;

        private static readonly Vector4 Steel = Pal.Hex("#DCE3EA"), SteelDark = Pal.Hex("#8E9AA6"), Gold = Pal.Hex("#E3BE6A"), GoldDeep = Pal.Hex("#A87B3A"),
                                        Red = Pal.Hex("#A8483A"), RedDeep = Pal.Hex("#74352B"), Oak = Pal.Hex("#8A5E36"), OakDark = Pal.Hex("#5C3B22"),
                                        Iron = Pal.Hex("#4A4744"), Rock = Pal.Hex("#A9A294"), Leather = Pal.Hex("#6B3A22");

        /// <summary>Khiên gỗ tròn vành vàng, mặt đỏ, 2 thanh kiếm bắt chéo to hơn khiên (nhìn từ xa vẫn ra "chỗ đánh nhau"); ngửa 24° lên phía camera.</summary>
        public static MeshData Emblem()
        {
            var m = new MeshData("GateEmblem");
            Matrix4x4 face = Matrix4x4.CreateRotationX(-(90f - 24f) * Pi / 180f);   // +Y của khung → ra trước + hơi ngửa lên; +Z của khung → lên trên
            var shine = new Vector4(0.6f, 0f, 0f, 0f);
            Shapes.Lathe(m, SceneryMat.Solid, face, new[]
            {
                new Vector2(0.4f, -0.06f), new Vector2(0.49f, -0.04f), new Vector2(0.505f, 0.02f), new Vector2(0.47f, 0.06f), new Vector2(0.42f, 0.05f), new Vector2(0.41f, 0.025f),
            }, 28, (p, n) => Vector4.Lerp(GoldDeep, Gold, 0.5f + 0.5f * Math.Max(0f, n.Y)), shine);
            Shapes.Lathe(m, SceneryMat.Solid, face, new[] { new Vector2(0.42f, 0.02f), new Vector2(0.3f, 0.045f), new Vector2(0.12f, 0.06f), new Vector2(0.001f, 0.062f) }, 28,
                         (p, n) => Vector4.Lerp(Red, RedDeep, Smooth(0.2f, 0.42f, (float)Math.Sqrt(p.X * p.X + p.Z * p.Z))), new Vector4(0.25f, 0f, 0f, 0f));
            for (int s = -1; s <= 1; s += 2) Sword(m, Matrix4x4.CreateRotationY(s * 42f * Pi / 180f) * Matrix4x4.CreateTranslation(0f, s > 0 ? 0.15f : 0.1f, 0f) * face);
            Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(0f, 0.2f, 0f) * face, new Vector3(0.085f, 0.05f, 0.085f), 1, null, Shapes.Flat(Gold), true, -2f, shine);
            return m;
        }

        /// <summary>1 thanh kiếm nằm dọc trục Z, mũi về +Z, giữa lưỡi ở gốc khung.</summary>
        private static void Sword(MeshData m, Matrix4x4 xf)
        {
            var shine = new Vector4(0.75f, 0f, 0f, 0f);
            int at = m.VertexCount;   // lưỡi: gờ giữa cao, 2 bên vát, mũi nhọn
            var rows = new[] { (-0.3f, 0.075f), (0.52f, 0.068f), (0.78f, 0f) };
            Matrix4x4 nm = MeshData.NormalMatrix(xf);
            foreach (int side in new[] { -1, 1 })
            {
                int b = m.VertexCount;
                Vector3 n = Vector3.Normalize(Vector3.TransformNormal(Vector3.Normalize(new Vector3(side * 0.5f, 1f, 0f)), nm));
                Vector4 c = side > 0 ? Steel : SteelDark;
                foreach ((float z, float w) in rows)
                {
                    m.AddVertex(Vector3.Transform(new Vector3(0f, w > 0f ? 0.03f : 0f, z), xf), n, c, Vector2.Zero, shine);
                    m.AddVertex(Vector3.Transform(new Vector3(side * w, 0f, z), xf), n, c, Vector2.Zero, shine);
                }
                for (int i = 0; i < 2; i++)
                {
                    int a = b + i * 2;
                    if (side > 0) m.AddQuad(SceneryMat.Solid, a, a + 2, a + 3, a + 1);
                    else m.AddQuad(SceneryMat.Solid, a, a + 1, a + 3, a + 2);
                }
            }
            Shapes.RoundedBox(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(0f, 0.005f, -0.33f) * xf, new Vector3(0.36f, 0.06f, 0.07f), Shapes.Flat(Gold), 0.02f, shine);
            Shapes.RoundedBox(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(0f, 0.005f, -0.47f) * xf, new Vector3(0.065f, 0.055f, 0.22f), (p, n) => Pal.Mul(Leather, 0.85f + 0.3f * (float)Math.Abs(Math.Sin(p.Z * 70f))), 0.02f);
            Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(0f, 0.005f, -0.61f) * xf, new Vector3(0.06f, 0.05f, 0.06f), 1, null, Shapes.Flat(Gold), true, -2f, shine);
        }

        /// <summary>Chậu lửa: bệ đá, trụ gỗ, chậu sắt đầy than hồng. Lửa do ArenaGateFx vẽ.</summary>
        public static MeshData FireBowl(int seed)
        {
            var m = new MeshData("FireBowl");
            Matrix4x4 id = Matrix4x4.Identity;
            Shapes.Lathe(m, SceneryMat.Solid, id, new[] { new Vector2(0.25f, 0f), new Vector2(0.24f, 0.13f), new Vector2(0.19f, 0.17f), new Vector2(0.18f, 0.27f), new Vector2(0.12f, 0.3f), new Vector2(0.001f, 0.3f) }, 9,
                         (p, n) => Pal.Mul(Rock, 0.72f + 0.35f * Math.Max(0f, n.Y) + 0.12f * (float)Math.Sin(p.X * 19f + p.Z * 23f + seed * 2f)), new Vector4(0.1f, 0f, 0f, 0.5f));
            Shapes.Tube(m, SceneryMat.Solid, new[] { new Vector3(0f, 0.26f, 0f), new Vector3(0f, 0.55f, 0f), new Vector3(0f, 0.8f, 0f) }, new[] { 0.085f, 0.07f, 0.085f }, 9,
                        (p, n) => Vector4.Lerp(OakDark, Oak, 0.5f + 0.5f * (float)Math.Sin(p.X * 38f)));
            Shapes.Lathe(m, SceneryMat.Solid, id, new[]
            {
                new Vector2(0.06f, 0.76f), new Vector2(0.17f, 0.8f), new Vector2(0.25f, 0.9f), new Vector2(0.285f, 0.99f), new Vector2(0.255f, 0.99f), new Vector2(0.22f, 0.92f),
            }, 14, (p, n) => Pal.Mul(Iron, 0.85f + 0.4f * Math.Max(0f, n.Y)), new Vector4(0.45f, 0f, 0f, 0f));
            Shapes.Lathe(m, SceneryMat.Glow, id, new[] { new Vector2(0.235f, 0.935f), new Vector2(0.13f, 0.975f), new Vector2(0.001f, 0.985f) }, 12,
                         (p, n) => Vector4.Lerp(Pal.Hex("#FF7A1E", 0f), Pal.Hex("#5A1E10", 0f), 0.5f + 0.5f * (float)Math.Sin(p.X * 47f + seed) * (float)Math.Cos(p.Z * 41f)), new Vector4(0.2f, 0.85f, 0f, 0f));
            return m;
        }

        /// <summary>Thảm đỏ viền vàng từ lòng cổng ra sân, đuôi thảm xẻ chữ V, nằm sát theo mặt đất. `ground(x, z)` = độ cao đất so với chân cổng.</summary>
        public static MeshData Carpet(Func<float, float, float> ground)
        {
            var m = new MeshData("Carpet");
            const int nx = 12, nz = 26;
            for (int j = 0; j <= nz; j++)
            for (int i = 0; i <= nx; i++)
            {
                float u = i / (float)nx * 2f - 1f, v = j / (float)nz;
                float x = u * CarpetHalf, z = Lerp(CarpetFrom, CarpetTo + 0.42f * Math.Abs(u), v);
                float side = CarpetHalf - Math.Abs(x), end = (1f - v) * (CarpetFrom - CarpetTo);
                float edge = Math.Min(side, end);
                Vector4 c = edge < 0.05f ? RedDeep : edge < 0.13f ? Gold : Red;
                if (edge >= 0.13f)   // hoa văn thoi nhạt giữa thảm
                {
                    float d = Math.Abs(x) / 0.3f + Math.Abs((z * 1.55f - (float)Math.Floor(z * 1.55f)) - 0.5f) * 1.7f;
                    c = Vector4.Lerp(Pal.Mul(Red, 1.22f), Red, Smooth(0.55f, 0.72f, d));
                }
                c = Pal.Mul(c, 0.93f + 0.09f * (float)Math.Sin(z * 9f + x * 2f));
                m.AddVertex(new Vector3(x, ground(x, z) + 0.028f + 0.006f * (float)Math.Sin(z * 9f), z), Vector3.UnitY, new Vector4(c.X, c.Y, c.Z, 0f), new Vector2(u, v), Vector4.Zero);
            }
            for (int j = 0; j < nz; j++)
            for (int i = 0; i < nx; i++)
            {
                int a = j * (nx + 1) + i, b = a + nx + 1;
                m.AddQuad(SceneryMat.Solid, a, a + 1, b + 1, b);
            }
            return m;
        }
    }
}
