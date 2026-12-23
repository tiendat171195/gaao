using System;
using System.Collections.Generic;
using System.Numerics;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    /// <summary>Cảnh thung lũng nhìn từ mỏm đá mây: mặt đất dày quanh hồ, mặt hồ, ruộng bậc thang, xóm ven hồ, thuyền nan. Xem <see cref="WalkValley"/>.</summary>
    public static partial class WalkScenery
    {
        private const float ValleyCell = 2f;

        private static bool InValley(float x, float z) => x >= WalkValley.X0 - 0.01f && x <= WalkValley.X1 + 0.01f && z >= WalkValley.Z0 - 0.01f && z <= WalkValley.Z1 + 0.01f;

        private static void BuildVista(WalkScene s)
        {
            s.Vista.Add(ValleyGround(s.Map));
            s.Vista.Add(LakeMesh(s.Map));
            MeshData fields = Terraces(s.Map);
            fields.RecalculateNormals(false);
            s.Vista.Add(fields);
            MeshData village = Village(s);
            village.RecalculateNormals(false);
            s.Vista.Add(village);
        }

        /// <summary>Đất quanh hồ: lưới 2 m thay lưới đồi xa 8 m; mép ngoài lấy đúng mặt lưới thưa nên không hở khe.</summary>
        private static MeshData ValleyGround(WalkMap m)
        {
            var mesh = new MeshData("WalkValley");
            int nx = (int)Math.Round((WalkValley.X1 - WalkValley.X0) / ValleyCell), nz = (int)Math.Round((WalkValley.Z1 - WalkValley.Z0) / ValleyCell);
            for (int j = 0; j <= nz; j++)
                for (int i = 0; i <= nx; i++)
                {
                    float x = WalkValley.X0 + i * ValleyCell, z = WalkValley.Z0 + j * ValleyCell;
                    float y = i == 0 || j == 0 || i == nx || j == nz ? CoarseFar(m, x, z) : m.Raw(x, z);
                    GroundLook(m, x, z, y, 0.2f, out Vector4 c, out Vector2 uv, out Vector4 ex);
                    Vector2 v = WalkValley.Of(x, z);
                    float e = WalkValley.Lake(v.X, v.Y);
                    if (e < 1.5f)   // bãi sỏi hẹp ven hồ
                    {
                        uv.X = Math.Max(uv.X, Smooth(1.24f, 1.02f, e) * 0.7f);
                        ex.X = Math.Max(ex.X, Smooth(1.26f, 1f, e));
                    }
                    mesh.AddVertex(new Vector3(x, y, z), Vector3.UnitY, c, uv, ex);
                }
            int w = nx + 1;
            for (int j = 0; j < nz; j++)
                for (int i = 0; i < nx; i++)
                {
                    int a = j * w + i;
                    mesh.AddQuad(SceneryMat.Terrain, a, a + w, a + w + 1, a + 1);
                }
            mesh.RecalculateNormals(false);
            return mesh;
        }

        private static MeshData LakeMesh(WalkMap m)
        {
            var mesh = new MeshData("WalkLake");
            const int segs = 48;
            float[] ring = { 0f, 0.35f, 0.6f, 0.74f, 0.84f, 0.92f, 1f, 1.08f, 1.16f, 1.24f, 1.32f };   // dày ở quanh mép nước: dải nước nông hẹp, bờ uốn mềm
            int rings = ring.Length - 1;
            var open = new Vector4(0f, 0f, 1f, 0f);
            Vector4 Col(Vector2 q)
            {
                float d = WalkValley.LakeLevel - m.Raw(q.X, q.Y);
                return new Vector4(Clamp01(d / 1.1f), 0f, 0f, 1f);
            }
            int center = -1;
            for (int r = 0; r <= rings; r++)
                for (int k = 0; k < segs; k++)
                {
                    if (r == 0 && k > 0) break;
                    float a = k / (float)segs * 2f * Pi, t = ring[r];
                    float w = (float)Math.Cos(a) * t * WalkValley.LakeW, u = WalkValley.LakeU + 0.006f * w * w + (float)Math.Sin(a) * t * WalkValley.LakeD;
                    Vector2 q = WalkValley.At(u, w);
                    int id = mesh.AddVertex(new Vector3(q.X, WalkValley.LakeLevel, q.Y), Vector3.UnitY, Col(q), q, open);
                    if (r == 0) center = id;
                }
            for (int k = 0; k < segs; k++) mesh.AddTri(SceneryMat.Water, center, 1 + k, 1 + (k + 1) % segs);
            for (int r = 1; r < rings; r++)
                for (int k = 0; k < segs; k++)
                {
                    int a = 1 + (r - 1) * segs + k, b = 1 + (r - 1) * segs + (k + 1) % segs, c = a + segs, d = b + segs;
                    mesh.AddTri(SceneryMat.Water, a, d, b);
                    mesh.AddTri(SceneryMat.Water, a, c, d);
                }
            FaceUp(mesh, SceneryMat.Water);
            return mesh;
        }

        /// <summary>Lật tam giác quay xuống (hệ (u, w) thuận hay nghịch tuỳ hướng nhìn).</summary>
        private static void FaceUp(MeshData m, SceneryMat mat)
        {
            List<int> t = m.Tris[(int)mat];
            for (int i = 0; i + 2 < t.Count; i += 3)
            {
                Vector3 a = m.Pos[t[i]], n = Vector3.Cross(m.Pos[t[i + 1]] - a, m.Pos[t[i + 2]] - a);
                if (n.Y >= 0f) continue;
                int k = t[i + 1];
                t[i + 1] = t[i + 2];
                t[i + 2] = k;
            }
        }

        private enum Crop : byte { Water, Young, Lush, Gold }

        /// <summary>
        /// Ruộng bậc thang: mỗi bậc là 1 dải men theo đường đồng mức của sườn đồi. Bờ đất cỏ → gờ ruộng → lúa (thấp non xanh, vàng chín) hoặc mặt ruộng ngập nước soi trời.
        /// </summary>
        private static MeshData Terraces(WalkMap m)
        {
            var mesh = new MeshData("WalkTerraces");
            const float step = 0.95f, dw = 2.2f, low = 2.1f, bund = 0.45f;
            int cols = (int)(2f * WalkValley.SlopeW / dw), levels = 15;
            var cut = new float[cols + 1, levels + 1];
            for (int c = 0; c <= cols; c++)
            {
                float w = -WalkValley.SlopeW + c * dw, best = -99f;
                int k = 0;
                for (float u = WalkValley.SlopeU0 - 1f; u < WalkValley.SlopeU1 + 14f && k <= levels; u += 0.5f)
                {
                    Vector2 q = WalkValley.At(u, w);
                    best = Math.Max(best, m.Raw(q.X, q.Y) + 0.3f * (float)Math.Sin(w * 0.33f + 1f) + 0.18f * (float)Math.Sin(w * 0.71f));
                    while (k <= levels && best >= low + k * step) cut[c, k++] = u;
                }
                while (k <= levels) cut[c, k++] = WalkValley.SlopeU1 + 14f;
            }
            Vector4 bank = Pal.Hex("#5B7434"), bankDark = Pal.Hex("#4A5A2A"), ridge = Pal.Hex("#7F9A48");
            Vector4 Col(Crop k) => Pal.Hex(k == Crop.Gold ? "#D9B441" : k == Crop.Young ? "#9CC24A" : "#6FA23A");
            for (int k = 0; k < levels; k++)
            {
                // đoạn ruộng: mỗi bậc chia vài thửa, thửa bậc thấp hay ngập nước
                var plot = new Crop[cols];
                for (int c = 0, left = 0; c < cols; c++)
                {
                    if (left-- <= 0)
                    {
                        left = 3 + (int)(Rand(k, c, 7461) * 6f);
                        float r = Rand(k, c, 7463), wet = k < 8 ? 0.5f : 0.2f;
                        plot[c] = r < wet ? Crop.Water : r < wet + 0.22f ? Crop.Gold : r < wet + 0.42f ? Crop.Young : Crop.Lush;
                    }
                    else plot[c] = plot[c - 1];
                    if (Math.Min(c, cols - 1 - c) * dw < 6f && plot[c] == Crop.Water) plot[c] = Crop.Lush;   // 2 mép ruộng dốc theo sườn: không ngập nước
                }
                float y = low + (k + 1) * step + 0.1f;
                Vector3 P(int c, float u, float dy)
                {
                    float w = -WalkValley.SlopeW + c * dw, edge = Smooth(WalkValley.SlopeW - 5f, WalkValley.SlopeW, Math.Abs(w));
                    Vector2 q = WalkValley.At(u, w);
                    return new Vector3(q.X, Lerp(y + dy, m.Raw(q.X, q.Y) + 0.04f, edge), q.Y);
                }
                for (int c = 0; c < cols; c++)
                {
                    float a0 = cut[c, k], a1 = cut[c + 1, k], b0 = cut[c, k + 1], b1 = cut[c + 1, k + 1];
                    if (a0 > WalkValley.SlopeU1 + 12f || a1 > WalkValley.SlopeU1 + 12f || (b0 - a0 < 0.3f && b1 - a1 < 0.3f)) continue;
                    b0 = Math.Min(b0, a0 + 7f);
                    b1 = Math.Min(b1, a1 + 7f);
                    float f0 = Math.Min(bund, (b0 - a0) * 0.4f), f1 = Math.Min(bund, (b1 - a1) * 0.4f);
                    Crop crop = plot[c];
                    float tone = 0.9f + 0.2f * Rand(c, k, 7467), lift = crop == Crop.Water ? -0.08f : crop == Crop.Young ? 0.2f : 0.4f;
                    // bờ đất (đứng) → gờ cỏ → mặt trước vạt lúa → mặt ruộng
                    Quad(mesh, SceneryMat.Terrain, P(c, a0, -step - 0.25f), P(c + 1, a1, -step - 0.25f), P(c + 1, a1, 0.05f), P(c, a0, 0.05f), Pal.Mul(bankDark, tone), Pal.Mul(bank, tone));
                    Quad(mesh, SceneryMat.Terrain, P(c, a0, 0.05f), P(c + 1, a1, 0.05f), P(c + 1, a1 + f1, 0.05f), P(c, a0 + f0, 0.05f), ridge, ridge);
                    if (crop == Crop.Water)
                    {
                        WaterQuad(mesh, P(c, a0 + f0, lift), P(c + 1, a1 + f1, lift), P(c + 1, b1 + 0.2f, lift), P(c, b0 + 0.2f, lift));
                        continue;
                    }
                    Vector4 col = Pal.Mul(Col(crop), tone);
                    Quad(mesh, SceneryMat.Terrain, P(c, a0 + f0, 0.03f), P(c + 1, a1 + f1, 0.03f), P(c + 1, a1 + f1 + 0.08f, lift), P(c, a0 + f0 + 0.08f, lift), Pal.Mul(col, 0.62f), col);
                    Quad(mesh, SceneryMat.Terrain, P(c, a0 + f0 + 0.08f, lift), P(c + 1, a1 + f1 + 0.08f, lift), P(c + 1, b1 + 0.2f, lift), P(c, b0 + 0.2f, lift), col, col);
                }
            }
            return mesh;
        }

        /// <summary>1 mảnh 4 cạnh: a, b = mép gần (thấp), c, d = mép xa (cao). Quay mặt về phía người nhìn / lên trời.</summary>
        private static void Quad(MeshData m, SceneryMat mat, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector4 near, Vector4 far)
        {
            var ex = new Vector4(0f, 0f, 0f, 0.5f);
            Vector3 n = Vector3.Cross(b - a, c - a), toward = new Vector3(-WalkValley.Dir.X, 1.2f, -WalkValley.Dir.Y);
            int i = m.AddVertex(a, Vector3.UnitY, near, Vector2.Zero, ex), j = m.AddVertex(b, Vector3.UnitY, near, Vector2.Zero, ex);
            int k = m.AddVertex(c, Vector3.UnitY, far, Vector2.Zero, ex), l = m.AddVertex(d, Vector3.UnitY, far, Vector2.Zero, ex);
            if (Vector3.Dot(n, toward) >= 0f) m.AddQuad(mat, i, j, k, l);
            else m.AddQuad(mat, l, k, j, i);
        }

        private static void WaterQuad(MeshData m, Vector3 a, Vector3 b, Vector3 c, Vector3 d)
        {
            var col = new Vector4(0.35f, 0f, 0f, 1f);
            var open = new Vector4(0f, 0f, 1f, 0f);
            int i = m.AddVertex(a, Vector3.UnitY, col, Vector2.Zero, open), j = m.AddVertex(b, Vector3.UnitY, col, Vector2.Zero, open);
            int k = m.AddVertex(c, Vector3.UnitY, col, Vector2.Zero, open), l = m.AddVertex(d, Vector3.UnitY, col, Vector2.Zero, open);
            if (Vector3.Cross(b - a, c - a).Y >= 0f) m.AddQuad(SceneryMat.Water, i, j, k, l);
            else m.AddQuad(SceneryMat.Water, l, k, j, i);
        }

        /// <summary>Xóm 3 mái nhà bên kia hồ (cửa nhìn ra hồ, đêm có đèn) + bến gỗ + 2 thuyền nan. Ống khói ghi vào <see cref="WalkScene.Smoke"/>.</summary>
        private static MeshData Village(WalkScene s)
        {
            var mesh = new MeshData("WalkVillage");
            WalkMap m = s.Map;
            MeshData hut = StructureGen.Cottage(43).Mesh;
            float face = (float)Math.Atan2(WalkValley.Dir.Y, -WalkValley.Dir.X);   // cửa (+X của nhà) nhìn về phía mỏm đá
            foreach ((float u, float w, float turn, float scale) in new[] { (50.5f, -8.5f, 0.25f, 1.25f), (51.5f, -3f, -0.2f, 1.1f), (50f, 13.5f, 0.5f, 1.2f) })
            {
                Vector2 q = WalkValley.At(u, w);
                var at = new Vector3(q.X, m.Raw(q.X, q.Y) - 0.1f, q.Y);
                Matrix4x4 xf = Matrix4x4.CreateScale(scale) * Matrix4x4.CreateRotationY(face + turn) * Matrix4x4.CreateTranslation(at);
                mesh.Append(hut, xf);
                foreach (Vector3 glass in StructureGen.CottageWindows) s.Windows.Add(Vector3.Transform(glass, xf));
                s.Smoke.Add(at + new Vector3(0f, 3.3f * scale, 0f));
            }
            // bến gỗ chìa ra hồ
            Vector2 a = WalkValley.At(47.8f, -5.5f), b = WalkValley.At(43.2f, -5.8f), dir = Vector2.Normalize(b - a);
            float yaw = (float)Math.Atan2(-dir.Y, dir.X), len = Vector2.Distance(a, b);
            Shapes.RoundedBox(mesh, SceneryMat.Solid, Matrix4x4.CreateRotationY(yaw) * Matrix4x4.CreateTranslation(new Vector3((a.X + b.X) * 0.5f, WalkValley.LakeLevel + 0.32f, (a.Y + b.Y) * 0.5f)),
                              new Vector3(len, 0.08f, 1.1f), Wood(StructureGen.WoodRail, 9601), 0.01f, WoodExtra);
            for (int i = 0; i < 3; i++)
                for (int sd = -1; sd <= 1; sd += 2)
                {
                    Vector2 q = a + dir * (len * (0.4f + 0.3f * i)) + new Vector2(-dir.Y, dir.X) * (0.5f * sd);
                    Shapes.RoundedBox(mesh, SceneryMat.Solid, Matrix4x4.CreateTranslation(new Vector3(q.X, WalkValley.LakeLevel - 0.1f, q.Y)), new Vector3(0.13f, 1.3f, 0.13f), Wood(StructureGen.WoodPost, 9602 + i), 0f, WoodExtra);
                }
            foreach ((float u, float w, float turn) in new[] { (41.6f, -7.2f, 0.5f), (34f, 6f, 1.9f) })
            {
                Vector2 q = WalkValley.At(u, w);
                Sampan(mesh, Matrix4x4.CreateRotationY(face + turn) * Matrix4x4.CreateTranslation(new Vector3(q.X, WalkValley.LakeLevel, q.Y)));
            }
            return mesh;
        }

        /// <summary>Thuyền nan dài 3 m: thân cong 2 đầu vểnh, trong lòng có 2 thanh ngang.</summary>
        private static void Sampan(MeshData m, Matrix4x4 xf)
        {
            var hull = new MeshData("Sampan");
            const int n = 8;
            Vector4 outside = Pal.Hex("#5A4630"), inside = Pal.Hex("#8A6A45");
            for (int side = 0; side < 2; side++)
            {
                int first = hull.VertexCount;
                Vector4 col = side == 0 ? outside : inside;
                float shrink = side == 0 ? 1f : 0.88f;
                for (int i = 0; i <= n; i++)
                {
                    float t = i / (float)n * 2f - 1f, w = 0.46f * (float)Math.Pow(Math.Max(0f, 1f - Math.Pow(Math.Abs(t), 2.4)), 0.7) * shrink, up = 0.34f * t * t, x = t * 1.55f * (side == 0 ? 1f : 0.95f);
                    float floor = side == 0 ? -0.12f + up * 0.9f : 0.02f + up * 0.9f;
                    foreach (Vector3 p in new[] { new Vector3(x, 0.26f + up, -w), new Vector3(x, floor, -w * 0.45f), new Vector3(x, floor, w * 0.45f), new Vector3(x, 0.26f + up, w) })
                        hull.AddVertex(p, Vector3.UnitY, col, default, WoodExtra.W == Shapes.Grain ? new Vector4(0.08f, 0f, 0.4f, 0f) : WoodExtra);
                }
                for (int i = 0; i < n; i++)
                    for (int c = 0; c < 3; c++)
                    {
                        int a = first + i * 4 + c, b = a + 1, d = a + 4, e = d + 1;
                        if (side == 0) hull.AddQuad(SceneryMat.Solid, a, d, e, b);
                        else hull.AddQuad(SceneryMat.Solid, a, b, e, d);
                    }
            }
            for (int i = -1; i <= 1; i += 2)
                Shapes.RoundedBox(hull, SceneryMat.Solid, Matrix4x4.CreateTranslation(new Vector3(0.45f * i, 0.24f, 0f)), new Vector3(0.18f, 0.03f, 0.8f), Wood(StructureGen.WoodRail, 9611), 0f, WoodExtra);
            m.Append(hull, xf);
        }
    }
}
