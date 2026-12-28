using System;
using System.Collections.Generic;
using System.Numerics;
using PawAI.Core;
using Noise3 = PawAI.Pet.Noise;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    /// <summary>
    /// Món nhỏ của vườn trước đây ghép bằng khối cầu / hộp (23/12, Dat: vườn "đẹp hơn, yên bình hơn, giống thật hơn"), C# thuần:
    ///  * <see cref="Heart"/>: trái tim căng tròn lơ lửng trên sổ tay của bé (bản cũ = 2 cầu + 1 hộp, sáng phẳng lì);
    ///  * <see cref="Puddle"/>: vũng nước mưa mép loang không đều, nông dần ra mép, dùng chung nước của ao (soi trời, vòng mưa rơi);
    ///  * <see cref="HeldLeaf"/> + <see cref="LeafWater"/>: lá sen bé ngậm đi múc nước và nước đọng trong lòng lá;
    ///  * <see cref="Curl"/>: bãi bé bậy (xoắn mềm);
    ///  * <see cref="WickerBasket"/>: giỏ mây đan đựng bánh ở chân cối xay.
    /// </summary>
    public static class TrinketGen
    {
        /// <summary>Trái tim căng tròn rộng `width` m, dày ~45% bề rộng, gốc ở giữa, nằm trong mặt xy. `glow` = tự sáng nhẹ (0..1).</summary>
        public static MeshData Heart(float width, Vector4 color, float glow = 0.3f)
        {
            const int around = 32, rings = 6;
            var m = new MeshData("Heart");
            float k = width / 32f, thick = width * 0.225f;
            Vector3 At(float t, float s, int side)
            {
                double sin = Math.Sin(t);
                float x = (float)(16.0 * sin * sin * sin), y = (float)(13.0 * Math.Cos(t) - 5.0 * Math.Cos(2 * t) - 2.0 * Math.Cos(3 * t) - Math.Cos(4 * t));
                return new Vector3(x * s * k, (y * s + 2.5f) * k, side * thick * (float)Math.Sqrt(Math.Max(0f, 1f - s * s)));
            }
            var extra = new Vector4(0.8f, glow, 0f, 0f);
            for (int side = -1; side <= 1; side += 2)
            {
                int first = m.AddVertex(At(0f, 0f, side), new Vector3(0f, 0f, side), Pal.WithA(color, 0f), default, extra);
                for (int r = 1; r <= rings; r++)
                {
                    float s = r == rings ? 1f : (float)Math.Sin(r * Pi * 0.5f / rings);   // vòng dày ở mép: viền tròn đều; vòng cuối đúng 1 để 2 nửa khít nhau
                    for (int i = 0; i < around; i++)
                    {
                        float t = (i + 0.5f) * 2f * Pi / around, e = 0.01f;   // lệch nửa bước: không có đỉnh nằm đúng khe tim (pháp tuyến không xác định)
                        Vector3 p = At(t, s, side), n;
                        Vector3 along = At(t + e, s, side) - At(t - e, s, side);
                        if (r == rings) n = new Vector3(-along.Y, along.X, 0f);
                        else n = Vector3.Cross(along, At(t, s + e, side) - At(t, s - e, side));
                        n = n.LengthSquared() > 1e-14f ? Vector3.Normalize(n) : new Vector3(0f, 0f, side);
                        Vector3 outward = r == rings ? new Vector3(p.X, p.Y - 2.5f * k, 0f) : new Vector3(0f, 0f, side);
                        if (Vector3.Dot(n, outward) < 0f) n = -n;
                        m.AddVertex(p, n, Pal.WithA(color, 0f), default, extra);
                    }
                }
                for (int i = 0; i < around; i++)
                {
                    int j = (i + 1) % around;
                    Face(m, SceneryMat.Solid, first, first + 1 + i, first + 1 + j);
                    for (int r = 1; r < rings; r++)
                    {
                        int a = first + 1 + (r - 1) * around;
                        Face(m, SceneryMat.Solid, a + i, a + around + i, a + around + j);
                        Face(m, SceneryMat.Solid, a + i, a + around + j, a + j);
                    }
                }
            }
            return m;
        }

        /// <summary>Giọt nước cao `height` m, gốc ở giữa bụng giọt, tự sáng nhẹ: báo luống rau đang khát (25/12).</summary>
        public static MeshData WaterDrop(float height)
        {
            var m = new MeshData("WaterDrop");
            var profile = new Vector2[13];
            float r = height * 0.31f;
            for (int i = 0; i < profile.Length; i++)
            {
                float t = i / (float)(profile.Length - 1), a = t * Pi;   // t = 0 đáy tròn .. 1 đỉnh nhọn
                float wide = (float)Math.Sin(a) * (t < 0.42f ? 1f : (float)Math.Pow(Math.Max(0.0, (1f - t) / 0.58f), 0.75));
                profile[i] = new Vector2(Math.Max(0.0005f, r * wide * 1.03f), height * (t < 0.42f ? 0.31f * (1f - (float)Math.Cos(a)) / (1f - (float)Math.Cos(0.42f * Pi)) : 0.31f + 0.69f * (t - 0.42f) / 0.58f) - height * 0.35f);
            }
            Vector4 deep = Pal.Hex("#2F8FD0"), light = Pal.Hex("#A9E2FA");
            Shapes.Lathe(m, SceneryMat.Solid, Matrix4x4.Identity, profile, 16, (p, n) => Pal.WithA(Pal.Lerp(deep, light, Clamp01(0.35f + 0.55f * n.Y + 0.25f * n.X)), 0f), new Vector4(0.85f, 0.35f, 0f, 0f));
            return m;
        }

        /// <summary>Dấu chân bé (28/12): 1 đệm lớn + 4 đệm ngón phồng nhẹ, rộng `width` m, nằm trong mặt xy, mặt trước nhìn về -z (camera). Hiện trên luống bạn đã nhờ bé.</summary>
        public static MeshData PawMark(float width)
        {
            var m = new MeshData("PawMark");
            Vector4 pad = Pal.Hex("#F08A8A"), light = Pal.Hex("#FFC9BF"), rim = Pal.Hex("#8A4B3C");
            void Pad(float x, float y, float rx, float ry, float turn)
            {
                Matrix4x4 at = Matrix4x4.CreateRotationZ(turn) * Matrix4x4.CreateTranslation(x * width, y * width, 0f);
                Shapes.Ico(m, SceneryMat.Solid, at, new Vector3(rx, ry, 0.075f) * width, 2, null, (p, n) => Pal.WithA(Pal.Lerp(pad, light, Clamp01(0.3f + 0.5f * n.Y - 0.2f * n.Z)), 0f), extra: new Vector4(0.6f, 0.3f, 0f, 0f));
                Shapes.Ico(m, SceneryMat.Solid, at * Matrix4x4.CreateTranslation(0f, 0f, 0.03f * width), new Vector3(rx + 0.035f, ry + 0.035f, 0.05f) * width, 2, null, (p, n) => Pal.WithA(rim, 0f), extra: new Vector4(0.3f, 0.1f, 0f, 0f));
            }
            Pad(0f, -0.15f, 0.27f, 0.21f, 0f);
            Pad(-0.36f, 0.08f, 0.1f, 0.135f, 0.45f);
            Pad(-0.13f, 0.27f, 0.105f, 0.15f, 0.12f);
            Pad(0.13f, 0.27f, 0.105f, 0.15f, -0.12f);
            Pad(0.36f, 0.08f, 0.1f, 0.135f, -0.45f);
            return m;
        }

        /// <summary>
        /// Chỗ nước mưa đọng lại: lòng lối mòn (đất trống, trũng, phẳng), gần giữa vườn trước, cách nhau ≥ 2,4 m; tránh ụ kho báu, đồ chơi, khu chức năng, sân đá.
        /// Vector4 = x, z, hướng lối đi (độ, để vũng nằm dọc lối), cỡ (m).
        /// </summary>
        public static List<Vector4> PuddleSpots(GardenTerrain t, int count = 6)
        {
            var all = new List<Vector4>();
            GardenLayout l = t.Layout;
            int k = 0;
            foreach (List<Vector2> path in t.Paths)
            {
                float len = PolylineLength(path);
                for (float a = 0.6f; a < len - 0.4f; a += 0.22f, k++)
                {
                    Vector2 c = PolylinePoint(path, a, out Vector2 dir), p = c + new Vector2(-dir.Y, dir.X) * ((k % 2 == 0 ? 1f : -1f) * 0.14f);
                    if (!l.Contains(p, 0.8f) || l.ZoneAt(p) != ZoneType.None || Vector2.Distance(p, l.PetSpawn) < GardenTerrain.PlazaRadius + 0.55f || t.WaterSurface(p, out _)) continue;
                    bool near = false;
                    foreach (Vector2 d in l.DigSpots) near |= Vector2.Distance(p, d) < 1.1f;
                    foreach (ToyKind toy in new[] { ToyKind.Ball, ToyKind.Feather, ToyKind.Bubbles }) near |= Vector2.Distance(p, GardenSpots.Toy(toy)) < 0.8f;
                    float h = t.HeightAt(p.X, p.Y), slope = 0f, dirt = 1f;
                    for (int q = 0; q < 6; q++)
                    {
                        float b = q * Pi / 3f;
                        Vector2 e = p + new Vector2((float)Math.Cos(b), (float)Math.Sin(b)) * 0.34f;
                        slope = Math.Max(slope, Math.Abs(t.HeightAt(e.X, e.Y) - h));
                        dirt = Math.Min(dirt, 1f - t.MixAt(e).Grass);
                    }
                    if (near || slope > 0.03f || dirt < 0.25f || t.MixAt(p).Grass > 0.15f) continue;
                    all.Add(new Vector4(p.X, p.Y, (float)Math.Atan2(-dir.Y, dir.X) * 180f / Pi, 0.62f + 0.4f * dirt + 0.18f * Rand(k, 5, 233)));
                }
            }
            all.Sort((a, b) => Vector2.Distance(new Vector2(a.X, a.Y), l.PetSpawn).CompareTo(Vector2.Distance(new Vector2(b.X, b.Y), l.PetSpawn)));
            var o = new List<Vector4>();
            foreach (Vector4 s in all)
            {
                bool far = true;
                foreach (Vector4 q in o) far &= Vector2.Distance(new Vector2(s.X, s.Y), new Vector2(q.X, q.Y)) > 2.4f;
                if (far) o.Add(s);
                if (o.Count == count) break;
            }
            return o;
        }

        /// <summary>
        /// Vũng nước mưa rộng cỡ 1 × 0,8 m (gốc giữa vũng, mặt nước ở y = 0): mép lượn từng thùy, quanh mép là viền đất ướt sẫm tan dần. Vật liệu: SceneryUnity.PuddleMat.
        /// </summary>
        public static MeshData Puddle(int seed)
        {
            const int around = 32;
            float[] ring = { 0f, 0.48f, 0.76f, 0.85f, 0.89f, 0.95f, 1f }, deep = { 0.5f, 0.42f, 0.26f, 0.12f, 0f, 0f, 0f }, alpha = { 0.93f, 0.93f, 0.93f, 0.92f, 0.66f, 0.5f, 0f };   // 0,85 → 0,89: mép nước gọn; ngoài nữa là viền đất ướt
            var m = new MeshData("Puddle" + seed);
            float p2 = Rand(seed, 1, 211) * 6.28f, p3 = Rand(seed, 2, 211) * 6.28f, p5 = Rand(seed, 3, 211) * 6.28f, squash = 0.74f + 0.14f * Rand(seed, 4, 211);
            for (int r = 0; r < ring.Length; r++)
                for (int i = 0; i < (r == 0 ? 1 : around); i++)
                {
                    float a = i * 2f * Pi / around;
                    float rim = 0.5f * (1f + 0.17f * (float)Math.Sin(2f * a + p2) + 0.13f * (float)Math.Sin(3f * a + p3) + 0.06f * (float)Math.Sin(5f * a + p5));
                    float u = ring[r], x = (float)Math.Cos(a) * rim * u, z = (float)Math.Sin(a) * rim * u * squash;
                    m.AddVertex(new Vector3(x, 0f, z), Vector3.UnitY, new Vector4(deep[r], 0f, 0f, alpha[r]));
                }
            for (int i = 0; i < around; i++)
            {
                int j = (i + 1) % around;
                Face(m, SceneryMat.Water, 0, 1 + i, 1 + j);
                for (int r = 1; r < ring.Length - 1; r++)
                {
                    int a = 1 + (r - 1) * around, b = a + around;
                    Face(m, SceneryMat.Water, a + i, b + i, b + j);
                    Face(m, SceneryMat.Water, a + i, b + j, a + j);
                }
            }
            return m;
        }

        /// <summary>Lá sen bé ngậm: 1 lá tròn lõm lòng, gốc ở tâm lá, rộng 2 × `radius` m (ảnh lá sen trong FoliageAtlas).</summary>
        public static MeshData HeldLeaf(float radius)
        {
            var m = new MeshData("HeldLeaf");
            Leafage.Pad(m, Matrix4x4.Identity, radius, LeafCell.LotusLeaf, LeafCell.Tint(1.02f), 0.16f, 0.14f, 0f, 5);
            return m;
        }

        /// <summary>Vũng nước nhỏ đọng trong lòng lá sen bé ngậm (mặt nước ở y = 0), cùng vật liệu nước của ao.</summary>
        public static MeshData LeafWater(float radius)
        {
            const int around = 18;
            var m = new MeshData("LeafWater");
            m.AddVertex(Vector3.Zero, Vector3.UnitY, new Vector4(0.3f, 0f, 0f, 0.66f));
            for (int ring = 1; ring <= 2; ring++)
                for (int i = 0; i < around; i++)
                {
                    float a = i * 2f * Pi / around, r = radius * (ring == 1 ? 0.9f : 1f) * (1f + 0.05f * (float)Math.Sin(3f * a + 1f));
                    m.AddVertex(new Vector3((float)Math.Cos(a) * r, 0f, (float)Math.Sin(a) * r), Vector3.UnitY, new Vector4(0.2f, ring == 1 ? 0f : 0.8f, 0f, ring == 1 ? 0.68f : 0.6f));
                }
            for (int i = 0; i < around; i++)
            {
                int j = (i + 1) % around;
                Face(m, SceneryMat.Water, 0, 1 + i, 1 + j);
                Face(m, SceneryMat.Water, 1 + i, 1 + around + i, 1 + around + j);
                Face(m, SceneryMat.Water, 1 + i, 1 + around + j, 1 + j);
            }
            return m;
        }

        /// <summary>
        /// Lá sen bé đội che mưa lúc đi dạo (23/12): tán lá úp tròn, mép rủ gợn sóng, cọng cong xuống trước mặt cho bé ngậm.
        /// Đơn vị = bán kính đầu bé (người gọi co theo đầu thật), gốc = đỉnh đầu, +Z = hướng mặt. Cao hơn đỉnh đầu 0,8–1,4 nên không đè lên tai.
        /// `mouthY`, `mouthZ` = miệng so với tâm đầu (thấp hơn thì âm, ra trước thì dương): cọng lá kết thúc ở <see cref="RainLeafMouth"/>.
        /// </summary>
        public static MeshData RainLeaf(float mouthY, float mouthZ)
        {
            const int sides = 26, rings = 4;
            const float wide = 2.25f, top = 1.42f;
            var m = new MeshData("RainLeaf");
            Vector4 tint = LeafCell.Tint(1.04f);
            int first = m.AddVertex(new Vector3(0f, top, 0f), Vector3.UnitY, Pal.WithA(tint, 0f), LeafCell.At(LeafCell.LotusLeaf, 0.5f, 0.5f));
            for (int ring = 1; ring <= rings; ring++)
                for (int k = 0; k < sides; k++)
                {
                    float t = ring / (float)rings, a = k * 2f * Pi / sides, x = (float)Math.Sin(a) * t, z = -(float)Math.Cos(a) * t;
                    float wave = t * t * (0.1f * (float)Math.Sin(3f * a + 1f) + 0.055f * (float)Math.Sin(5f * a + 2.3f));
                    Vector3 n = Vector3.Normalize(new Vector3(x * 0.62f, 1f, z * 0.62f));
                    m.AddVertex(new Vector3(x * wide, top - 0.5f * t * t - 0.14f * t * t * t * t + wave, z * wide), n, Pal.WithA(Pal.Mul(tint, 1.05f - 0.13f * t), 0f),   // a = 0: shader lá không làm thưa mặt lá nhìn nghiêng
                                LeafCell.At(LeafCell.LotusLeaf, 0.5f + x * 0.49f, 0.5f + z * 0.49f));
                }
            for (int ring = 0; ring < rings; ring++)
                for (int k = 0; k < sides; k++)
                {
                    int j = (k + 1) % sides, c = first + 1 + ring * sides, b = c - sides;
                    if (ring == 0) m.AddTri(m.LeafMat, first, c + k, c + j);
                    else m.AddQuad(m.LeafMat, b + k, c + k, c + j, b + j);
                }
            // cọng vòng ra trước mặt rồi cong về đúng miệng (mõm dài ngắn tùy loài)
            float my = Math.Min(-0.9f, mouthY - 1f), mz = Math.Max(0.5f, mouthZ);
            var path = new List<Vector3>
            {
                new Vector3(0f, top - 0.04f, 0f), new Vector3(0f, 1.24f, 0.45f * mz), new Vector3(0f, 0.8f, 0.95f * mz + 0.1f), new Vector3(0f, 0.1f, mz + 0.52f),
                new Vector3(0f, 0.55f * my, mz + 0.6f), new Vector3(0f, 0.86f * my, mz + 0.4f), new Vector3(0f, my, mz - 0.04f),
            };
            FloraGen.Stalk(m, path, 0.055f, 0.045f, 0f, 0f, 0.8f);
            return m;
        }

        /// <summary>Đầu cọng lá (chỗ bé ngậm) trong toạ độ của <see cref="RainLeaf"/>.</summary>
        public static Vector3 RainLeafMouth(float mouthY, float mouthZ) => new Vector3(0f, Math.Min(-0.9f, mouthY - 1f), Math.Max(0.5f, mouthZ) - 0.04f);

        /// <summary>Bãi bé bậy trên cỏ: 1 dải mềm cuộn 2 vòng rưỡi nhỏ dần lên đỉnh. Rộng ~13 cm, cao ~9 cm.</summary>
        public static MeshData Curl(int seed)
        {
            const int steps = 30;
            var m = new MeshData("Curl" + seed);
            var path = new List<Vector3>(steps + 1);
            var radii = new List<float>(steps + 1);
            float turn = Rand(seed, 1, 223) * 6.28f;
            for (int i = 0; i <= steps; i++)
            {
                float u = i / (float)steps, a = turn + u * 2.5f * 2f * Pi, r = 0.042f * (1f - u * 0.78f);   // không nhỏ hơn bán kính dải: khỏi tự cắt vào mình
                path.Add(new Vector3((float)Math.Cos(a) * r, 0.018f + 0.062f * (float)Math.Pow(u, 1.15), (float)Math.Sin(a) * r));
                radii.Add(Lerp(0.024f, 0.006f, u * u));
            }
            Vector4 dark = Pal.Hex("#553720"), light = Pal.Hex("#7E5733");
            var off = new Vector3(seed * 1.7f, 0f, 0f);
            Shapes.Tube(m, SceneryMat.Solid, path, radii, 7, (p, n) => Pal.WithA(Pal.Lerp(dark, light, Noise3.Fbm(p * 60f + off, 2) * 0.8f + n.Y * 0.2f), 0f),
                        capStart: true, capEnd: true, extra: new Vector4(0.3f, 0f, 0f, 0.3f));
            return m;
        }

        /// <summary>Lòng giỏ mây (bánh đặt lên đây).</summary>
        public const float BasketFloor = 0.09f;

        /// <summary>Giỏ mây đan có quai: nan ngang luồn trên dưới nan đứng (mặt lưới gồ ghề thật, không phải ảnh). Rộng 0,36 m, thành cao 0,15 m, quai cao 0,33 m.</summary>
        public static MeshData WickerBasket()
        {
            const int ribs = 22, rows = 6;
            var m = new MeshData("WickerBasket");
            Vector4 straw = Pal.Hex("#B98A52"), dark = Pal.Hex("#6E4A28"), pale = Pal.Hex("#D9B27A");
            var gloss = new Vector4(0.2f, 0f, 0f, 0f);
            float Wall(float y) => 0.135f + 0.034f * Smooth(0f, 0.13f, y);
            for (int row = 0; row < rows; row++)   // mỗi nan ngang 1 vòng ống, phồng ra ở nan đứng lẻ, lặn vào ở nan chẵn
            {
                float y = 0.012f + row * 0.023f;
                var ring = new List<Vector3>(ribs * 2 + 1);
                for (int i = 0; i <= ribs * 2; i++)
                {
                    float a = i * Pi / ribs, r = Wall(y) + 0.0055f * (float)Math.Cos((i + row * 2) * Pi * 0.5f);
                    ring.Add(new Vector3((float)Math.Cos(a) * r, y, (float)Math.Sin(a) * r));
                }
                float tone = 0.85f + 0.3f * Rand(row, 3, 229);
                int shift = row * 2;
                Shapes.Tube(m, SceneryMat.Solid, ring, Even(ring.Count, 0.0122f), 5, (p, n) =>
                {
                    float at = p.Y * ribs * 2 + shift, over = 0.5f + 0.5f * (float)Math.Cos(at * Pi * 0.5f);
                    return Pal.WithA(Pal.Mul(Pal.Lerp(Pal.Lerp(dark, straw, 0.35f + 0.65f * over), pale, Math.Max(0f, n.Y) * 0.35f), tone), 0f);
                }, capEnd: false, extra: gloss);
            }
            var rim = new List<Vector3>(33);   // vành miệng giỏ xoắn 2 sợi
            for (int twist = 0; twist < 2; twist++)
            {
                rim.Clear();
                for (int i = 0; i <= 44; i++)
                {
                    float a = i * 2f * Pi / 44f, w = a * 11f + twist * Pi, r = Wall(0.15f) + 0.007f * (float)Math.Cos(w);
                    rim.Add(new Vector3((float)Math.Cos(a) * r, 0.149f + 0.007f * (float)Math.Sin(w), (float)Math.Sin(a) * r));
                }
                Shapes.Tube(m, SceneryMat.Solid, rim, Even(rim.Count, 0.0085f), 5, Shapes.Flat(Pal.Mul(twist == 0 ? straw : pale, 0.95f)), capEnd: false, extra: gloss);
            }
            for (int twist = 0; twist < 2; twist++)   // quai xoắn 2 sợi
            {
                var arc = new List<Vector3>(25);
                for (int i = 0; i <= 24; i++)
                {
                    float u = i / 24f, a = u * Pi, w = u * 26f + twist * Pi;
                    arc.Add(new Vector3((float)Math.Cos(a) * (Wall(0.15f) - 0.004f), 0.13f + 0.19f * (float)Math.Sin(a) + 0.006f * (float)Math.Sin(w), 0.007f * (float)Math.Cos(w)));
                }
                Shapes.Tube(m, SceneryMat.Solid, arc, Even(arc.Count, 0.0085f), 5, Shapes.Flat(Pal.Mul(twist == 0 ? straw : dark, 1.05f)), capEnd: false, extra: gloss);
            }
            // khăn lót kẻ ô trong lòng giỏ, mép khăn vắt lên miệng
            Vector4 cloth = Pal.Hex("#F3E9D8"), check = Pal.Hex("#C95F55");
            Shapes.Lathe(m, SceneryMat.Solid, Matrix4x4.Identity, new[] { new Vector2(0.158f, 0.16f), new Vector2(0.142f, 0.145f), new Vector2(0.12f, 0.105f), new Vector2(0.075f, 0.09f), new Vector2(0f, BasketFloor) }, 24,
                         (p, n) => Pal.WithA(Pal.Lerp(cloth, check, 0.8f * Math.Max(Stripe(p.X), Stripe(p.Z)) - 0.2f * Stripe(p.X) * Stripe(p.Z)), 0f), new Vector4(0.04f, 0f, 0f, 0f));
            return m;
        }

        private static float[] Even(int count, float radius)
        {
            var r = new float[count];
            for (int i = 0; i < count; i++) r[i] = radius;
            return r;
        }

        private static float Stripe(float v) => (float)Math.Abs(Math.Floor(v / 0.034f)) % 2 < 0.5f ? 1f : 0f;

        /// <summary>Thêm tam giác, tự lật cho mặt trước cùng phía pháp tuyến đỉnh.</summary>
        private static void Face(MeshData m, SceneryMat mat, int a, int b, int c)
        {
            Vector3 g = Vector3.Cross(m.Pos[b] - m.Pos[a], m.Pos[c] - m.Pos[a]);
            if (Vector3.Dot(g, m.Nrm[a] + m.Nrm[b] + m.Nrm[c]) < 0f) m.AddTri(mat, a, c, b);
            else m.AddTri(mat, a, b, c);
        }
    }
}
