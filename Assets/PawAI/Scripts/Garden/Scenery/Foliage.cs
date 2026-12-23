using System;
using System.Collections.Generic;
using System.Numerics;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    /// <summary>
    /// Ô trong ảnh lá Resources/Garden/Textures/FoliageAtlas.png (22/12): 2048², 4 × 4 ô, ô góc trên phải chia 4 ô nhỏ.
    /// Ảnh do Tools/Blender/garden_leaves.py chụp từ lá + hoa dựng khối, giữ đúng thứ tự ô ở đây (đổi thì sửa cả hai).
    /// Ảnh mang màu thật nên màu đỉnh của thẻ lá là HỆ SỐ nhuộm: 0,5 = giữ nguyên màu ảnh (shader nhân 2), không phải màu.
    /// </summary>
    public static class LeafCell
    {
        private static Vector4 C(float x, float y, float s = 1f) => new Vector4(x * 0.25f, y * 0.25f, (x + s) * 0.25f, (y + s) * 0.25f);

        /// <summary>Chùm lá sồi / lá trái xoan nhỏ / chùm hoa anh đào / nhánh thông (gốc giữa mép dưới, ngọn trên).</summary>
        public static readonly Vector4 Oak = C(0, 0), Small = C(1, 0), Cherry = C(2, 0), Pine = C(3, 0);
        /// <summary>Sợi liễu (treo từ mép trên) / bông cẩm tú cầu trắng (nhuộm màu) / tàu dương xỉ + tàu lá cà rốt (mỗi tàu nửa ô) / khóm hồng leo.</summary>
        public static readonly Vector4 Willow = C(0, 1), Hydrangea = C(1, 1), Fern = C(2, 1), Rose = C(3, 1);
        /// <summary>2 lá ngọc trâm / dây thường xuân / lau + bông nến / cỏ dại có bông.</summary>
        public static readonly Vector4 Hosta = C(0, 2), Ivy = C(1, 2), Reeds = C(2, 2), Wild = C(3, 2);
        /// <summary>Đỗ quyên / oải hương / 16 đầu hoa đồng nội rời (<see cref="Head"/>).</summary>
        public static readonly Vector4 Azalea = C(0, 3), Lavender = C(1, 3), Meadow = C(2, 3);
        /// <summary>Phần lá (không bông) của ô cỏ dại: nền lá mảnh cho khóm hoa.</summary>
        public static readonly Vector4 Blades = new Vector4(0.75f, 0.5f, 1f, 0.642f);
        /// <summary>Nhìn từ trên: cánh hoa rụng, lá rụng, lá sen, lá súng.</summary>
        public static readonly Vector4 Petals = C(3, 3, 0.5f), Fallen = C(3.5f, 3, 0.5f), LotusLeaf = C(3, 3.5f, 0.5f), LilyPad = C(3.5f, 3.5f, 0.5f);

        /// <summary>1 tàu dương xỉ (nửa trái ô Fern), `mirror` = lật trái phải cho đỡ giống nhau.</summary>
        public static Vector4 Frond(bool mirror) => mirror ? new Vector4(0.625f, 0.25f, 0.5f, 0.5f) : new Vector4(0.5f, 0.25f, 0.625f, 0.5f);

        /// <summary>1 tàu lá cà rốt xẻ nhỏ (nửa phải ô Fern): cuống từ mép dưới lên ~1/3, phần lá ở trên.</summary>
        public static Vector4 CarrotLeaf(bool mirror) => mirror ? new Vector4(0.75f, 0.25f, 0.625f, 0.5f) : new Vector4(0.625f, 0.25f, 0.75f, 0.5f);

        /// <summary>Nửa trái / phải của ô có 2 lá đứng cạnh nhau (Fern, Hosta).</summary>
        public static Vector4 Half(Vector4 cell, bool right)
        {
            float mid = (cell.X + cell.Z) * 0.5f;
            return right ? new Vector4(mid, cell.Y, cell.Z, cell.W) : new Vector4(cell.X, cell.Y, mid, cell.W);
        }

        /// <summary>
        /// Đầu hoa thứ `i` trong ô Meadow (4 × 4 ô con, nhìn thẳng mặt hoa): 0–3 cánh bướm hồng nhạt / hồng / hồng sẫm / trắng hồng, 4–7 cúc trắng,
        /// 8–9 thanh cúc xanh, 10–11 thạch thảo tím, 12–13 mao lương vàng, 14 anh túc đỏ, 15 anh túc cam.
        /// </summary>
        public static Vector4 Head(int i) => new Vector4(0.5f + (i % 4) * 0.0625f, 0.75f + (i / 4) * 0.0625f, 0.5f + (i % 4 + 1) * 0.0625f, 0.75f + (i / 4 + 1) * 0.0625f);

        public static Vector2 At(Vector4 cell, float u, float v) => new Vector2(cell.X + (cell.Z - cell.X) * u, cell.Y + (cell.W - cell.Y) * v);

        /// <summary>Hệ số nhuộm (1 = nguyên màu ảnh) → màu đỉnh.</summary>
        public static Vector4 Tint(float r, float g, float b) => new Vector4(r * 0.5f, g * 0.5f, b * 0.5f, 0f);

        public static Vector4 Tint(float k = 1f) => Tint(k, k, k);
    }

    /// <summary>
    /// Ô trong bảng ảnh cây cỏ hoang Resources/Garden/Textures/FoliageWild.png (23/12, tuyến đi dạo), chụp bằng Tools/Blender/walk_leaves.py — cùng khuôn với
    /// <see cref="LeafCell"/>. Lưới dùng ô này phải đặt `MeshData.LeafMat = SceneryMat.Wild`.
    /// </summary>
    public static class WildCell
    {
        private static Vector4 C(float x, float y, float s = 1f) => new Vector4(x * 0.25f, y * 0.25f, (x + s) * 0.25f, (y + s) * 0.25f);

        /// <summary>Túm lá thông ba lá (nhìn từ đầu cành) / chùm lá phong đỏ / cỏ hồng / cỏ lau (mọc từ mép dưới).</summary>
        public static readonly Vector4 PineTuft = C(0, 0), Maple = C(1, 0), Muhly = C(2, 0), Silver = C(3, 0);
        /// <summary>Hoa cánh bướm / lupin / dã quỳ (mọc từ mép dưới) / tử đằng (rủ từ mép trên).</summary>
        public static readonly Vector4 Cosmos = C(0, 1), Lupine = C(1, 1), DaQuy = C(2, 1), Wisteria = C(3, 1);
        /// <summary>Thảm cỏ ba lá, lá kim rụng + quả thông (nhìn từ trên) / dây leo rủ từ mép trên / cỏ hoa đồng nội lẫn lộn.</summary>
        public static readonly Vector4 Clover = C(0, 2), Needles = C(1, 2), Vine = C(2, 2), Mix = C(3, 2);
        /// <summary>Anh túc / diên vĩ / bồ công anh.</summary>
        public static readonly Vector4 Poppy = C(0, 3), Iris = C(1, 3), Dandelion = C(2, 3);
        /// <summary>Nhìn từ trên: lá phong rụng, đệm rêu, bèo tấm, cánh tử đằng rụng.</summary>
        public static readonly Vector4 MapleFallen = C(3, 3, 0.5f), Moss = C(3.5f, 3, 0.5f), Duckweed = C(3, 3.5f, 0.5f), VioletPetals = C(3.5f, 3.5f, 0.5f);
        /// <summary>Phần lá mảnh (không bông) ở gốc ô cỏ lau.</summary>
        public static readonly Vector4 Blades = new Vector4(0.75f, 0f, 1f, 0.125f);
        /// <summary>1 quả thông / 1 chùm bồ công anh lẻ cắt từ ô lớn (nhìn từ trên).</summary>
        public static readonly Vector4 Cone = new Vector4(0.3945f, 0.6328f, 0.4336f, 0.6719f);
    }

    /// <summary>
    /// Mảnh ghép tán lá (22/12, C# thuần): thẻ lá phồng, dải lá uốn cong, bông tròn, khóm mọc từ gốc. Dùng cho cây, bụi, dương xỉ, khóm hoa, cây thủy sinh.
    /// </summary>
    public static class Leafage
    {
        /// <summary>
        /// Thẻ lá phồng: 4 góc + 1 đỉnh giữa nhô ra `bulge` (tỉ lệ nửa cạnh), pháp tuyến tỏa từ `core` nên cả chùm sáng tối như 1 khối tròn.
        /// </summary>
        public static void Puff(MeshData m, Vector3 c, Vector3 right, Vector3 up, Vector4 cell, Vector4 tint, Vector3 core, float wind, float bulge = 0.3f)
        {
            Vector3 face = Vector3.Cross(up, right);
            float len = face.Length(), half = (float)Math.Sqrt(len);
            face = len > 1e-9f ? face / len : Vector3.UnitY;
            if (Vector3.Dot(face, c - core) < 0f) face = -face;
            int first = m.VertexCount;
            Vector3 low = c - face * (half * bulge * 0.55f);
            Vert(m, low - right - up, 0f, 0f);
            Vert(m, low - right + up, 0f, 1f);
            Vert(m, low + right + up, 1f, 1f);
            Vert(m, low + right - up, 1f, 0f);
            Vert(m, c + face * (half * bulge * 0.45f), 0.5f, 0.5f);
            for (int k = 0; k < 4; k++) m.AddTri(m.LeafMat, first + k, first + (k + 1) % 4, first + 4);

            void Vert(MeshData mm, Vector3 p, float u, float v)
            {
                Vector3 n = p - core;
                n = n.LengthSquared() > 1e-8f ? Vector3.Normalize(n) : face;
                mm.AddVertex(p, Vector3.Normalize(n + face * 0.45f + new Vector3(0f, 0.25f, 0f)), Pal.WithA(tint, wind), LeafCell.At(cell, u, v));
            }
        }

        /// <summary>
        /// Dải lá uốn theo `path` (gốc → ngọn, ảnh từ mép dưới lên; `hang` = treo từ mép trên xuống): cành thông, sợi liễu, tàu dương xỉ, lá ngọc trâm.
        /// `side` = hướng bề ngang; `fold` > 0 = gập chữ V theo gân giữa (3 đỉnh mỗi hàng). `lift` = kéo pháp tuyến về phía này cho mảng lá sáng mềm.
        /// </summary>
        public static void Ribbon(MeshData m, IReadOnlyList<Vector3> path, Vector3 side, float width, Vector4 cell, Vector4 tintRoot, Vector4 tintTip,
                                  float windRoot, float windTip, Vector3 lift, float fold = 0f, bool hang = false, float taper = 0f)
        {
            int n = path.Count, cols = fold > 0f ? 3 : 2, first = m.VertexCount;
            side = Vector3.Normalize(side);
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)(n - 1);
                Vector3 d = path[Math.Min(n - 1, i + 1)] - path[Math.Max(0, i - 1)];
                Vector3 up = Vector3.Normalize(Vector3.Cross(d, side));
                if (Vector3.Dot(up, lift) < 0f) up = -up;
                Vector3 nrm = Vector3.Normalize(up * 0.6f + lift * 0.6f);
                Vector4 col = Pal.WithA(Pal.Lerp(tintRoot, tintTip, t), Lerp(windRoot, windTip, t));
                float w = width * (1f - taper * t);
                for (int k = 0; k < cols; k++)
                {
                    float u = k / (float)(cols - 1), x = (u - 0.5f) * w;
                    m.AddVertex(path[i] + side * x + up * (Math.Abs(x) * fold), nrm + side * (cols == 3 ? (0.5f - u) * fold : 0f), col, LeafCell.At(cell, u, hang ? 1f - t : t));
                }
            }
            for (int i = 0; i + 1 < n; i++)
                for (int k = 0; k + 1 < cols; k++)
                {
                    int a = first + i * cols + k, b = a + cols;
                    m.AddQuad(m.LeafMat, a, b, b + 1, a + 1);
                }
        }

        /// <summary>Bông tròn (cẩm tú cầu): vòm 6 cạnh, ảnh chiếu từ hướng nhìn `dir` nên có khối thật khi camera xoay.</summary>
        public static void Dome(MeshData m, Vector3 c, Vector3 dir, float r, float depth, Vector4 cell, Vector4 tint, float wind, float spin)
        {
            dir = Vector3.Normalize(dir);
            Vector3 right = Vector3.Normalize(Vector3.Cross(Math.Abs(dir.Y) < 0.95f ? Vector3.UnitY : Vector3.UnitX, dir)), up = Vector3.Cross(dir, right);
            int first = m.AddVertex(c + dir * depth, dir, Pal.WithA(tint, wind), LeafCell.At(cell, 0.5f, 0.5f));
            const int sides = 6;
            for (int ring = 1; ring <= 2; ring++)
            {
                float rr = ring == 1 ? 0.62f : 1f, h = ring == 1 ? 0.72f : -0.12f;
                for (int k = 0; k < sides; k++)
                {
                    float a = spin + (k + ring * 0.5f) * 2f * Pi / sides, x = (float)Math.Cos(a), y = (float)Math.Sin(a);
                    Vector3 o = right * x + up * y;
                    m.AddVertex(c + o * (r * rr) + dir * (depth * h), Vector3.Normalize(o * (ring == 1 ? 0.6f : 1.2f) + dir * (ring == 1 ? 0.9f : 0.35f)),
                                Pal.WithA(Pal.Mul(tint, ring == 1 ? 0.97f : 0.8f), wind), LeafCell.At(cell, 0.5f + x * rr * 0.49f, 0.5f + y * rr * 0.49f));
                }
            }
            for (int k = 0; k < sides; k++)
            {
                int a = first + 1 + k, b = first + 1 + (k + 1) % sides, d = first + 1 + sides + k, e = first + 1 + sides + (k + 1) % sides;
                m.AddTri(m.LeafMat, first, a, b);
                m.AddTri(m.LeafMat, a, d, b);
                m.AddTri(m.LeafMat, b, d, e);
            }
        }

        /// <summary>
        /// Khóm mọc từ gốc (oải hương, hoa đồng nội, lau, cỏ dại): `cards` thẻ đứng quanh gốc, mỗi thẻ cong dần ra ngoài → camera nhìn chếch xuống vẫn thấy bông.
        /// Gốc sẫm dần (như cỏ rậm che nắng), ngọn lay theo gió.
        /// </summary>
        public static void Fan(MeshData m, Vector3 root, SceneryRng rnd, Vector4 cell, float width, float height, int cards, float lean, Vector4 tint, float wind = 1f, float spread = 0.06f)
        {
            float a0 = rnd.Range(0f, 2f * Pi);
            for (int k = 0; k < cards; k++)
            {
                float a = a0 + (k + rnd.Range(-0.25f, 0.25f)) * 2f * Pi / cards;
                var o = new Vector3((float)Math.Cos(a), 0f, (float)Math.Sin(a));
                Vector3 side = new Vector3(-o.Z, 0f, o.X) * (rnd.Chance(0.5f) ? 1f : -1f);
                float h = height * rnd.Range(0.86f, 1.1f), l = lean * (k % 2 == 0 ? 1.15f : 0.55f) * rnd.Range(0.8f, 1.2f), w = width * rnd.Range(0.9f, 1.1f);
                Vector3 p0 = root + o * (spread * rnd.Range(0.5f, 1.2f));
                if (k % 2 == 1) p0 -= o * (spread * 1.7f + h * l * 0.5f);   // 23/12: thẻ lẻ mọc từ phía kia, ngả qua giữa khóm → nhìn từ trên xuống ruột khóm không rỗng
                float v = rnd.Range(0.92f, 1.08f);
                var c0 = Pal.Mul(tint, 0.5f * v);
                int first = m.VertexCount;
                Vector3 n = Vector3.Normalize(new Vector3(0f, 0.9f, 0f) + o * 0.5f);
                for (int i = 0; i < 3; i++)
                {
                    float t = i * 0.5f;
                    Vector3 p = p0 + new Vector3(0f, h * (t - 0.18f * l * t * t), 0f) + o * (h * l * (0.35f * t + 0.65f * t * t));
                    Vector4 col = Pal.WithA(i == 0 ? c0 : Pal.Mul(tint, v * (i == 1 ? 0.86f : 1.06f)), wind * t * t);
                    m.AddVertex(p - side * (w * 0.5f), n, col, LeafCell.At(cell, 0f, t));
                    m.AddVertex(p + side * (w * 0.5f), n, col, LeafCell.At(cell, 1f, t));
                }
                m.AddQuad(m.LeafMat, first, first + 2, first + 3, first + 1);
                m.AddQuad(m.LeafMat, first + 2, first + 4, first + 5, first + 3);
            }
        }

        /// <summary>Bán kính thật của đầu hoa thứ `i` (m).</summary>
        public static float HeadRadius(int i) => i < 4 ? 0.05f : i < 8 ? 0.038f : i < 10 ? 0.035f : i < 12 ? 0.037f : i < 14 ? 0.03f : 0.046f;

        /// <summary>1 bông hoa thật: cọng mảnh từ `root` lên `top` + đầu hoa có ảnh ngửa theo `face` (nhìn từ trên xuống vẫn thấy trọn mặt hoa). 2–4 tam giác.</summary>
        public static void Bloom(MeshData m, Vector3 root, Vector3 top, Vector3 face, int head, float size, Vector4 tint, float wind, float spin, bool stem = true)
        {
            face = Vector3.Normalize(face);
            if (stem)
            {
                Vector3 w = Vector3.Normalize(Vector3.Cross(top - root, new Vector3((float)Math.Sin(spin * 3f), 0f, (float)Math.Cos(spin * 3f)))) * 0.0035f;
                Vector2 uv = LeafCell.At(LeafCell.LotusLeaf, 0.5f, 0.28f);
                Vector4 c0 = Pal.WithA(LeafCell.Tint(0.6f, 0.62f, 0.45f), 0f), c1 = Pal.WithA(LeafCell.Tint(0.95f, 1f, 0.7f), wind);
                int s0 = m.AddVertex(root - w, Vector3.UnitY, c0, uv), s1 = m.AddVertex(root + w, Vector3.UnitY, c0, uv);
                int s2 = m.AddVertex(top + w * 0.7f, Vector3.UnitY, c1, uv), s3 = m.AddVertex(top - w * 0.7f, Vector3.UnitY, c1, uv);
                m.AddQuad(m.LeafMat, s0, s1, s2, s3);
            }
            float r = HeadRadius(head) * size * 1.12f;   // ảnh chừa mép trống quanh bông
            Vector3 x = Vector3.Normalize(Vector3.Cross(Math.Abs(face.Z) < 0.95f ? Vector3.UnitZ : Vector3.UnitX, face)), y = Vector3.Cross(face, x);
            float cs = (float)Math.Cos(spin) * r, sn = (float)Math.Sin(spin) * r;
            Vector3 a = x * cs + y * sn, b = y * cs - x * sn, n = Vector3.Normalize(Vector3.UnitY * 0.8f + face * 0.5f);
            Vector4 cell = LeafCell.Head(head), col = Pal.WithA(tint, wind);
            int i0 = m.AddVertex(top - a - b, n, col, LeafCell.At(cell, 0f, 0f)), i1 = m.AddVertex(top - a + b, n, col, LeafCell.At(cell, 0f, 1f));
            int i2 = m.AddVertex(top + a + b, n, col, LeafCell.At(cell, 1f, 1f)), i3 = m.AddVertex(top + a - b, n, col, LeafCell.At(cell, 1f, 0f));
            m.AddQuad(m.LeafMat, i0, i1, i2, i3);
        }

        /// <summary>Khóm dương xỉ: `fronds` tàu lá tỏa quanh gốc, vồng lên rồi rủ xuống.</summary>
        /// <remarks>`low` = tàu lá phẳng ít đốt (khóm ở xa); `upright` > 1 = tàu lá vươn cao.</remarks>
        public static void Fern(MeshData m, Vector3 root, SceneryRng rnd, float size, int fronds, Vector4 tint, bool low = false, float upright = 1f)
        {
            int n = low ? 4 : 5;
            float a0 = rnd.Range(0f, 2f * Pi);
            for (int k = 0; k < fronds; k++)
            {
                float a = a0 + k * 2.39996f + rnd.Range(-0.2f, 0.2f), inner = k / (float)fronds;
                float len = size * rnd.Range(0.85f, 1.1f) * (1.05f - 0.35f * inner), rise = (0.55f + 0.5f * inner) * upright;
                var o = new Vector3((float)Math.Cos(a), 0f, (float)Math.Sin(a));
                var path = new Vector3[n];
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)(n - 1);
                    path[i] = root + o * (len * (0.03f + 0.86f * t)) + new Vector3(0f, len * (rise * (1.5f * t - 1.35f * t * t) + 0.02f), 0f);
                }
                Vector4 c = Pal.Mul(Pal.Vary(tint, rnd.Range(-1f, 1f), 0.03f, 0.1f), 0.86f + 0.2f * inner);
                Ribbon(m, path, new Vector3(-o.Z, 0f, o.X), len * 0.46f, LeafCell.Frond(k % 2 == 1), Pal.Mul(c, 0.55f), c, 0f, 0.7f, new Vector3(0f, 1f, 0f), low ? 0f : 0.22f);
            }
        }

        /// <summary>Khóm ngọc trâm (lá to viền kem / xanh lam) mọc chỗ râm.</summary>
        public static void Hosta(MeshData m, Vector3 root, SceneryRng rnd, float size, int leaves, bool blue, Vector4 tint, bool low = false)
        {
            int n = low ? 4 : 5;
            float a0 = rnd.Range(0f, 2f * Pi);
            for (int k = 0; k < leaves; k++)
            {
                float a = a0 + k * 2.39996f + rnd.Range(-0.2f, 0.2f), inner = k / (float)leaves;
                float len = size * rnd.Range(0.88f, 1.1f) * (1f - 0.25f * inner), rise = 0.42f + 0.75f * inner;
                var o = new Vector3((float)Math.Cos(a), 0f, (float)Math.Sin(a));
                var path = new Vector3[n];
                for (int i = 0; i < n; i++)
                {
                    float t = i / (float)(n - 1);
                    path[i] = root + o * (len * (0.04f + (0.95f - 0.4f * inner) * t)) + new Vector3(0f, len * (rise * (1.45f * t - 1.15f * t * t) + 0.02f), 0f);
                }
                Vector4 c = Pal.Mul(Pal.Vary(tint, rnd.Range(-1f, 1f), 0.02f, 0.08f), 0.84f + 0.22f * inner);
                Ribbon(m, path, new Vector3(-o.Z, 0f, o.X), len * 0.62f, LeafCell.Half(LeafCell.Hosta, blue), Pal.Mul(c, 0.5f), c, 0f, 0.35f, new Vector3(0f, 1f, 0f), low ? 0f : 0.28f);
            }
        }

        /// <summary>Lá tròn nổi / dựng (lá súng, lá sen): đĩa 12 cạnh có ảnh, `dish` = lõm giữa (tỉ lệ bán kính), mép gợn nhẹ.</summary>
        public static void Pad(MeshData m, Matrix4x4 xf, float r, Vector4 cell, Vector4 tint, float dish, float wavy, float wind, int seed)
        {
            const int sides = 12;
            Vector3 up = Vector3.Normalize(Vector3.TransformNormal(Vector3.UnitY, xf));
            int first = m.AddVertex(Vector3.Transform(new Vector3(0f, -dish * r, 0f), xf), up, Pal.WithA(Pal.Mul(tint, 1.04f), wind), LeafCell.At(cell, 0.5f, 0.5f));
            for (int ring = 1; ring <= 2; ring++)
                for (int k = 0; k < sides; k++)
                {
                    float a = k * 2f * Pi / sides, rr = ring == 1 ? 0.55f : 1f, x = (float)Math.Sin(a) * rr, z = -(float)Math.Cos(a) * rr;
                    float y = ring == 1 ? -dish * 0.55f : wavy * (Rand(seed, k, 57) - 0.35f);
                    Vector3 n = Vector3.Normalize(Vector3.TransformNormal(new Vector3(-x * dish, 1f, -z * dish), xf));
                    m.AddVertex(Vector3.Transform(new Vector3(x * r, y * r, z * r), xf), n, Pal.WithA(Pal.Mul(tint, ring == 1 ? 1f : 0.94f), wind), LeafCell.At(cell, 0.5f + x * 0.49f, 0.5f + z * 0.49f));
                }
            for (int k = 0; k < sides; k++)
            {
                int a = first + 1 + k, b = first + 1 + (k + 1) % sides, d = a + sides, e = b + sides;
                m.AddTri(m.LeafMat, first, a, b);
                m.AddQuad(m.LeafMat, a, d, e, b);
            }
        }
    }
}
