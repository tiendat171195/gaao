using System;
using System.Collections.Generic;
using System.Numerics;

namespace PawAI.Garden.Scenery
{
    /// <summary>
    /// Vật liệu của 1 phần lưới cảnh vật (Unity: mỗi loại 1 material dùng chung cho cả vườn).
    /// Solid = gỗ / đá / vỏ cây / mái nhà (màu đỉnh + vân chi tiết), Foliage = lá / hoa dạng thẻ có lỗ (cắt theo alpha của ảnh lá, 2 mặt, lay theo gió),
    /// Grass = lá cỏ (2 mặt, lay theo gió, rạp xuống khi bé đi qua), Water = mặt nước trong suốt, Glow = tự sáng (đèn, kính cửa sổ ban đêm),
    /// Terrain = mặt đất (màu đỉnh trộn cỏ / đất / cát / đá + vân chi tiết + tối dần dưới nước), Sky = vòm trời (không sương, không bóng),
    /// Wild = như Foliage nhưng dùng bảng ảnh cây cỏ hoang của tuyến đi dạo (WildCell, FoliageWild.png).
    /// </summary>
    public enum SceneryMat : byte { Solid = 0, Foliage = 1, Grass = 2, Water = 3, Glow = 4, Terrain = 5, Sky = 6, Wild = 7 }

    /// <summary>
    /// Lưới cảnh vật C# thuần (Phase 21): vị trí, pháp tuyến, màu đỉnh, UV, tam giác chia theo vật liệu.
    /// Màu đỉnh: RGB = màu, A = độ lay theo gió (0 = gốc / đứng yên, 1 = ngọn cỏ / mép lá).
    /// UV0: thẻ lá dùng ô trong ảnh lá (LeafCell; màu đỉnh khi đó là hệ số nhuộm, 0,5 = nguyên màu ảnh); mặt nước: U = quãng đường dọc suối (nước chảy), V = 0.
    /// Extra (UV1, 4 số): x = độ bóng (0..1), y = phát sáng (0..1), z = thớ dọc (vỏ cây / gỗ dựng), w = lốm đốm (đá).
    /// Mặt đất (22/12): RGB = màu cỏ, A = bóng râm sát vật (0 = thoáng, 1 = đen), UV0 = (đất, đá), Extra = (sỏi, độ sâu dưới nước 0..1 — âm = đèn lồng hắt ở sân 1vs1,
    /// giọng đất −1 bùn .. 0 đất .. +1 cát, mảng lớn 0..1 cho đỡ lặp vân); phần còn lại là cỏ. Ảnh vân: Resources/Garden/Textures/Ground_*.
    /// Unity đổi ra Mesh; công cụ xem trước đổi ra PLY cho Blender.
    /// </summary>
    public sealed class MeshData
    {
        public readonly List<Vector3> Pos = new List<Vector3>();
        public readonly List<Vector3> Nrm = new List<Vector3>();
        public readonly List<Vector4> Col = new List<Vector4>();
        public readonly List<Vector2> Uv = new List<Vector2>();
        public readonly List<Vector4> Extra = new List<Vector4>();
        public readonly List<int>[] Tris;

        public string Name;

        /// <summary>Bảng ảnh lá đang dùng cho các mảnh ghép <see cref="Leafage"/>: Foliage (vườn) hoặc Wild (cây cỏ hoang).</summary>
        public SceneryMat LeafMat = SceneryMat.Foliage;

        public MeshData(string name = null)
        {
            Name = name;
            Tris = new List<int>[Enum.GetValues(typeof(SceneryMat)).Length];
            for (int i = 0; i < Tris.Length; i++) Tris[i] = new List<int>();
        }

        public int VertexCount => Pos.Count;

        public int TriangleCount
        {
            get
            {
                int n = 0;
                foreach (List<int> t in Tris) n += t.Count / 3;
                return n;
            }
        }

        public bool IsEmpty => Pos.Count == 0;

        /// <summary>Chừa sẵn chỗ cho `verts` đỉnh + `tris` tam giác của 1 vật liệu.</summary>
        public void Reserve(int verts, SceneryMat mat, int tris)
        {
            Pos.Capacity = Nrm.Capacity = Col.Capacity = Uv.Capacity = Extra.Capacity = Math.Max(Pos.Count + verts, Pos.Capacity);
            Tris[(int)mat].Capacity = Math.Max(Tris[(int)mat].Count + tris * 3, Tris[(int)mat].Capacity);
        }

        /// <summary>Chừa sẵn chỗ vừa khít cho các lưới sắp gộp vào (khỏi nới mảng nhiều lần, đỡ rác bộ nhớ).</summary>
        public void Reserve(IReadOnlyList<MeshData> parts)
        {
            int n = Pos.Count;
            foreach (MeshData p in parts) n += p.VertexCount;
            Pos.Capacity = Nrm.Capacity = Col.Capacity = Uv.Capacity = Extra.Capacity = Math.Max(n, Pos.Capacity);
            for (int k = 0; k < Tris.Length; k++)
            {
                int t = Tris[k].Count;
                foreach (MeshData p in parts) t += p.Tris[k].Count;
                if (t > Tris[k].Capacity) Tris[k].Capacity = t;
            }
        }

        public bool Has(SceneryMat mat) => Tris[(int)mat].Count > 0;

        public int AddVertex(Vector3 p, Vector3 n, Vector4 c, Vector2 uv = default, Vector4 extra = default)
        {
            Pos.Add(p);
            Nrm.Add(n);
            Col.Add(c);
            Uv.Add(uv);
            Extra.Add(extra);
            return Pos.Count - 1;
        }

        public void AddTri(SceneryMat mat, int a, int b, int c)
        {
            List<int> t = Tris[(int)mat];
            t.Add(a);
            t.Add(b);
            t.Add(c);
        }

        /// <summary>Tứ giác a-b-c-d (theo chiều ngược kim đồng hồ khi nhìn từ phía mặt trước).</summary>
        public void AddQuad(SceneryMat mat, int a, int b, int c, int d)
        {
            AddTri(mat, a, b, c);
            AddTri(mat, a, c, d);
        }

        /// <summary>Gộp lưới khác vào (biến đổi bằng ma trận `m`, nhân màu `tint` nếu có).</summary>
        public void Append(MeshData o, Matrix4x4 m, Vector4? tint = null)
        {
            if (o == null || o.IsEmpty) return;
            int baseIndex = Pos.Count;
            Matrix4x4 nm = NormalMatrix(m);
            for (int i = 0; i < o.Pos.Count; i++)
            {
                Vector3 n = Vector3.TransformNormal(o.Nrm[i], nm);
                float len = n.Length();
                Vector4 c = o.Col[i];
                if (tint.HasValue) c = new Vector4(c.X * tint.Value.X, c.Y * tint.Value.Y, c.Z * tint.Value.Z, c.W);
                Vector2 uv = o.Uv[i];
                if (uv.X > 8.9f && uv.X < 11.1f && uv.Y > 8.9f && uv.Y < 11.1f)   // hướng thớ gỗ nằm (Shapes.Grain) xoay theo món
                {
                    Vector3 g = Vector3.TransformNormal(new Vector3(uv.X - 10f, 0f, uv.Y - 10f), m);
                    float l = (float)Math.Sqrt(g.X * g.X + g.Z * g.Z);
                    if (l > 1e-6f) uv = new Vector2(10f + g.X / l, 10f + g.Z / l);
                }
                AddVertex(Vector3.Transform(o.Pos[i], m), len > 1e-6f ? n / len : Vector3.UnitY, c, uv, o.Extra[i]);
            }
            bool flip = m.GetDeterminant() < 0f;
            for (int k = 0; k < Tris.Length; k++)
            {
                List<int> src = o.Tris[k], dst = Tris[k];
                for (int i = 0; i + 2 < src.Count; i += 3)
                {
                    dst.Add(baseIndex + src[i]);
                    if (flip)
                    {
                        dst.Add(baseIndex + src[i + 2]);
                        dst.Add(baseIndex + src[i + 1]);
                    }
                    else
                    {
                        dst.Add(baseIndex + src[i + 1]);
                        dst.Add(baseIndex + src[i + 2]);
                    }
                }
            }
        }

        public void Append(MeshData o) => Append(o, Matrix4x4.Identity);

        /// <summary>Ma trận đổi pháp tuyến (nghịch đảo chuyển vị phần 3×3).</summary>
        public static Matrix4x4 NormalMatrix(Matrix4x4 m)
        {
            Matrix4x4 r = m;
            r.M41 = r.M42 = r.M43 = 0f;
            if (!Matrix4x4.Invert(r, out Matrix4x4 inv)) return r;
            return Matrix4x4.Transpose(inv);
        }

        /// <summary>Tính lại pháp tuyến mượt từ tam giác (gộp đỉnh trùng vị trí nếu `weld`).</summary>
        public void RecalculateNormals(bool weld = true)
        {
            var acc = new Vector3[Pos.Count];
            foreach (List<int> t in Tris)
                for (int i = 0; i + 2 < t.Count; i += 3)
                {
                    Vector3 a = Pos[t[i]], b = Pos[t[i + 1]], c = Pos[t[i + 2]];
                    Vector3 n = Vector3.Cross(b - a, c - a);
                    acc[t[i]] += n;
                    acc[t[i + 1]] += n;
                    acc[t[i + 2]] += n;
                }
            if (weld)
            {
                var map = new Dictionary<(int, int, int), Vector3>();
                for (int i = 0; i < Pos.Count; i++)
                {
                    var key = Key(Pos[i]);
                    map[key] = map.TryGetValue(key, out Vector3 s) ? s + acc[i] : acc[i];
                }
                for (int i = 0; i < Pos.Count; i++) acc[i] = map[Key(Pos[i])];
            }
            for (int i = 0; i < Pos.Count; i++)
            {
                float len = acc[i].Length();
                Nrm[i] = len > 1e-9f ? acc[i] / len : Vector3.UnitY;
            }
        }

        private static (int, int, int) Key(Vector3 p) =>
            ((int)Math.Round(p.X * 2000f), (int)Math.Round(p.Y * 2000f), (int)Math.Round(p.Z * 2000f));

        /// <summary>Hộp bao (nhỏ nhất / lớn nhất).</summary>
        public void Bounds(out Vector3 min, out Vector3 max)
        {
            min = new Vector3(float.MaxValue);
            max = new Vector3(float.MinValue);
            foreach (Vector3 p in Pos)
            {
                min = Vector3.Min(min, p);
                max = Vector3.Max(max, p);
            }
            if (Pos.Count == 0) min = max = Vector3.Zero;
        }

        /// <summary>Kiểm tra lưới hợp lệ: không NaN, chỉ số tam giác trong phạm vi.</summary>
        public bool IsValid(out string why)
        {
            for (int i = 0; i < Pos.Count; i++)
            {
                Vector3 p = Pos[i], n = Nrm[i];
                if (float.IsNaN(p.X + p.Y + p.Z) || float.IsInfinity(p.X + p.Y + p.Z)) { why = "đỉnh " + i + " NaN"; return false; }
                if (float.IsNaN(n.X + n.Y + n.Z)) { why = "pháp tuyến " + i + " NaN"; return false; }
            }
            foreach (List<int> t in Tris)
            {
                if (t.Count % 3 != 0) { why = "số chỉ số không chia hết cho 3"; return false; }
                foreach (int i in t)
                    if (i < 0 || i >= Pos.Count) { why = "chỉ số " + i + " ngoài phạm vi"; return false; }
            }
            why = null;
            return true;
        }
    }

    /// <summary>
    /// Màu (RGB 0..1 + A) cho màu đỉnh cảnh vật. Mã màu "#RRGGBB" là màu mắt nhìn thấy (sRGB); Unity không tự đổi màu đỉnh sang tuyến tính
    /// như ảnh / vật liệu, nên <see cref="Hex"/> đổi sẵn (22/12: trước đây quên bước này → cỏ, đất, gỗ, đá trong vườn bạc trắng hơn mã màu đã chọn).
    /// </summary>
    public static class Pal
    {
        /// <summary>Dự án dựng hình tuyến tính (mặc định). SceneryUnity đặt lại theo QualitySettings.activeColorSpace trước khi dựng cảnh đầu tiên.</summary>
        public static bool Linear = true;

        /// <summary>Mã màu → màu để ghi vào đỉnh lưới.</summary>
        public static Vector4 Hex(string hex, float a = 0f)
        {
            Vector4 c = Srgb(hex, a);
            return Linear ? new Vector4(ToLinear(c.X), ToLinear(c.Y), ToLinear(c.Z), a) : c;
        }

        /// <summary>Mã màu → đúng số của mã (chưa đổi tuyến tính): cho Color của Unity / phép so màu.</summary>
        public static Vector4 Srgb(string hex, float a = 0f)
        {
            string h = hex.TrimStart('#');
            float r = Convert.ToInt32(h.Substring(0, 2), 16) / 255f;
            float g = Convert.ToInt32(h.Substring(2, 2), 16) / 255f;
            float b = Convert.ToInt32(h.Substring(4, 2), 16) / 255f;
            return new Vector4(r, g, b, a);
        }

        public static float ToLinear(float c) => c <= 0.04045f ? c / 12.92f : (float)Math.Pow((c + 0.055) / 1.055, 2.4);

        public static Vector4 Lerp(Vector4 a, Vector4 b, float t) => Vector4.Lerp(a, b, TerrainMath.Clamp01(t));

        /// <summary>Đổi sáng / tối (k &gt; 1 sáng hơn), giữ alpha.</summary>
        public static Vector4 Mul(Vector4 c, float k) => new Vector4(Math.Min(1f, c.X * k), Math.Min(1f, c.Y * k), Math.Min(1f, c.Z * k), c.W);

        public static Vector4 WithA(Vector4 c, float a) => new Vector4(c.X, c.Y, c.Z, a);

        /// <summary>Lệch màu nhẹ cho tự nhiên: t ∈ [-1, 1] dịch về ấm (vàng) hoặc lạnh (xanh), độ sáng ± `light`. Dịch theo tỉ lệ nên màu tối không bị lệch hẳn.</summary>
        public static Vector4 Vary(Vector4 c, float t, float warm = 0.06f, float light = 0.1f)
        {
            float k = 1f + t * light;
            return new Vector4(Clamp(c.X * k * (1f + t * warm * 4f)), Clamp(c.Y * k * (1f + t * warm)), Clamp(c.Z * k * (1f - t * warm * 3f)), c.W);
        }

        private static float Clamp(float v) => v < 0f ? 0f : (v > 1f ? 1f : v);
    }
}
