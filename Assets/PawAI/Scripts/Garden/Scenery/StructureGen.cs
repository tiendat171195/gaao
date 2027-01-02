using System;
using System.Collections.Generic;
using System.Numerics;
using Noise3 = PawAI.Pet.Noise;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    /// <summary>Nhà / công trình đã dựng: lưới + điểm gắn (Anchor_*) cho game (đèn lồng treo, cửa, khay đồ ăn...).</summary>
    public sealed class StructureModel
    {
        public MeshData Mesh;

        /// <summary>Hộp chắn (trong khung công trình): tâm + cỡ, để GardenBuilder đặt collider cho NavMesh / chạm.</summary>
        public Vector3 BlockCenter, BlockSize;

        public readonly Dictionary<string, Vector3> Anchors = new Dictionary<string, Vector3>();
    }

    /// <summary>
    /// Công trình gỗ / đá (Phase 21, C# thuần): hàng rào, cổng, nhà gỗ ở chòi ăn. Dựng từ hộp bo cạnh nên mọi cạnh bắt sáng, trông có khối;
    /// màu đỉnh mỗi tấm ván lệch nhẹ + thớ gỗ (vân SurfaceDetail). Gốc khung ở mặt đất.
    /// </summary>
    public static class StructureGen
    {
        public static readonly Vector4 WoodPost = Pal.Hex("#7B5C40"), WoodRail = Pal.Hex("#A07C56"), WoodLight = Pal.Hex("#B98E60");
        private static readonly Vector4 WoodExtra = new Vector4(0.08f, 0f, 0.75f, Shapes.Grain), StoneExtra = new Vector4(0.06f, 0f, 0f, 1f);

        private static PaintFn Wood(Vector4 c, int seed) => (p, n) =>
        {
            float v = Noise3.Value(new Vector3(p.X * 3.1f + seed, p.Y * 11f, p.Z * 3.1f - seed));
            return Pal.WithA(Pal.Mul(c, 0.88f + 0.22f * v), 0f);
        };

        private static PaintFn Stone(Vector4 c, int seed) => (p, n) =>
        {
            float v = Noise3.Fbm(new Vector3(p.X * 6f + seed, p.Y * 6f, p.Z * 6f), 3);
            Vector4 s = Pal.Mul(c, 0.8f + 0.35f * v);
            return Pal.WithA(Pal.Lerp(s, Pal.Hex("#6E8642"), 0.4f * Smooth(0.7f, 0.85f, v) * Smooth(0.3f, 0.8f, n.Y)), 0f);
        };

        // ------------------------------------------------------------------ hàng rào

        /// <summary>Cột rào gỗ ở `ground` (chân cột trên mặt đất), cao `height` m trên mặt đất, đầu vát.</summary>
        public static void FencePost(MeshData m, Vector3 ground, int seed, float height = 0.85f)
        {
            float tilt = (Rand(seed, 1, 81) - 0.5f) * 3f, yaw = Rand(seed, 2, 81) * 20f;
            Vector4 c = Pal.Vary(WoodPost, Rand(seed, 3, 81) - 0.5f, 0.03f, 0.1f);
            Matrix4x4 xf = Shapes.Place(ground + new Vector3(0f, (height - 0.12f) * 0.5f, 0f), yaw, 1f, tilt, -tilt * 0.6f);
            Shapes.RoundedBox(m, SceneryMat.Solid, xf, new Vector3(0.11f, height + 0.12f, 0.11f), Wood(c, seed), 0.018f, WoodExtra);
            // đầu cột vát chóp 4 mặt
            var prof = new[] { new Vector2(0.075f, 0f), new Vector2(0.06f, 0.02f), new Vector2(0.002f, 0.075f) };
            Matrix4x4 cap = Matrix4x4.CreateRotationY(Pi / 4f) * Shapes.Place(ground + new Vector3(0f, height - 0.005f, 0f), yaw, 1f, tilt, -tilt * 0.6f);
            Shapes.Lathe(m, SceneryMat.Solid, cap, prof, 4, Wood(Pal.Mul(c, 0.92f), seed + 1), WoodExtra);
        }

        /// <summary>2 thanh ngang giữa 2 chân cột `a`, `b` (trên mặt đất), nghiêng theo dốc.</summary>
        public static void FenceRails(MeshData m, Vector3 a, Vector3 b, int seed)
        {
            Vector3 d = b - a;
            float len = new Vector2(d.X, d.Z).Length();
            if (len < 0.05f) return;
            float yawRad = (float)Math.Atan2(-d.Z, d.X);   // trục X của thanh → hướng a→b (RotationY: X ↦ (cos, 0, −sin))
            float pitch = (float)Math.Atan2(d.Y, len);
            foreach (float y in new[] { 0.32f, 0.64f })
            {
                Vector4 c = Pal.Vary(WoodRail, Rand(seed, (int)(y * 10f), 83) - 0.5f, 0.03f, 0.1f);
                Vector3 mid = (a + b) * 0.5f + new Vector3(0f, y, 0f);
                // dài theo X, nghiêng quanh Z theo độ dốc, xoay quanh Y theo hướng đoạn rào
                Matrix4x4 xf = Matrix4x4.CreateRotationZ(pitch) * Matrix4x4.CreateRotationY(yawRad) * Matrix4x4.CreateTranslation(mid);
                Shapes.RoundedBox(m, SceneryMat.Solid, xf, new Vector3((float)Math.Sqrt(len * len + d.Y * d.Y) + 0.06f, 0.095f, 0.034f), Wood(c, seed + (int)(y * 100)), 0.012f, WoodExtra);
            }
        }

        /// <summary>Cột cổng cao có đèn lồng trên đỉnh (lối Thám hiểm). Kính đèn = Glow (tối tự sáng).</summary>
        public static void GatePost(MeshData m, Vector3 ground, int seed)
        {
            Shapes.RoundedBox(m, SceneryMat.Solid, Shapes.Place(ground + new Vector3(0f, 0.72f, 0f)), new Vector3(0.2f, 1.6f, 0.2f), Wood(Pal.Mul(WoodPost, 0.85f), seed), 0.025f, WoodExtra);
            Shapes.RoundedBox(m, SceneryMat.Solid, Shapes.Place(ground + new Vector3(0f, 1.54f, 0f)), new Vector3(0.28f, 0.05f, 0.28f), Wood(Pal.Mul(WoodPost, 0.7f), seed + 1), 0.01f, WoodExtra);
            Shapes.RoundedBox(m, SceneryMat.Glow, Shapes.Place(ground + new Vector3(0f, 1.68f, 0f)), new Vector3(0.16f, 0.22f, 0.16f), Shapes.Flat(Pal.Hex("#FFD27A", 0f)), 0.02f, new Vector4(0.6f, 1f, 0f, 0f));
            Shapes.RoundedBox(m, SceneryMat.Solid, Shapes.Place(ground + new Vector3(0f, 1.82f, 0f)), new Vector3(0.24f, 0.05f, 0.24f), Wood(Pal.Mul(WoodPost, 0.7f), seed + 2), 0.01f, WoodExtra);
        }

        /// <summary>
        /// 1 cánh cổng vườn (G116): bản lề ở gốc khung, cánh chạy dọc +X dài `length`, mặt đẹp (nan + bàn chân mèo) nhìn về −Z (`face` = 1) hoặc +Z (−1). Nan đứng đầu tròn cao dần
        /// về phía giữa cổng, 2 cánh khép lại thành vòng cung.
        /// </summary>
        public static MeshData GateLeaf(float length, float face, int seed)
        {
            var m = new MeshData("GateLeaf");
            Vector4 iron = Pal.Hex("#4A4744");
            var ironExtra = new Vector4(0.35f, 0f, 0f, 0f);
            Matrix4x4 At(float x, float y, float z) => Shapes.Place(new Vector3(x, y, z * face));
            foreach (float y in new[] { 0.3f, 0.74f })
            {
                Shapes.RoundedBox(m, SceneryMat.Solid, At(length * 0.5f, y, 0.02f), new Vector3(length - 0.02f, 0.1f, 0.04f), Wood(WoodRail, seed + (int)(y * 50f)), 0.012f, WoodExtra);
                Shapes.RoundedBox(m, SceneryMat.Solid, At(0.11f, y, -0.034f), new Vector3(0.24f, 0.05f, 0.012f), Shapes.Flat(iron), 0.004f, ironExtra);   // tai bản lề
            }
            float dx = length - 0.16f, dy = 0.36f;
            Matrix4x4 brace = Matrix4x4.CreateRotationZ((float)Math.Atan2(dy, dx)) * At(length * 0.5f, 0.52f, 0.022f);
            Shapes.RoundedBox(m, SceneryMat.Solid, brace, new Vector3((float)Math.Sqrt(dx * dx + dy * dy), 0.075f, 0.03f), Wood(Pal.Mul(WoodRail, 0.9f), seed + 7), 0.01f, WoodExtra);
            const int Slats = 6;
            float step = (length - 0.03f) / Slats;
            for (int i = 0; i < Slats; i++)
            {
                float x = 0.015f + step * (i + 0.5f), k = (i + 0.5f) / Slats, top = 0.88f + 0.26f * (float)Math.Sin(k * Pi * 0.5f);
                Vector4 c = Pal.Vary(WoodLight, Rand(seed, i, 91) - 0.5f, 0.03f, 0.12f);
                Shapes.RoundedBox(m, SceneryMat.Solid, At(x, (top + 0.1f) * 0.5f, -0.012f), new Vector3(step * 0.8f, top - 0.1f, 0.034f), Wood(c, seed + i * 3), 0.014f, WoodExtra);
                // đầu nan bo tròn: đĩa dày bằng nan, nửa dưới chìm trong nan
                Matrix4x4 cap = Matrix4x4.CreateRotationX(-Pi * 0.5f) * At(x, top, face > 0f ? 0.005f : -0.029f);
                float r = step * 0.4f;
                Shapes.Lathe(m, SceneryMat.Solid, cap, new[] { new Vector2(0.001f, 0f), new Vector2(r - 0.008f, 0f), new Vector2(r, 0.008f), new Vector2(r, 0.026f), new Vector2(r - 0.008f, 0.034f), new Vector2(0.001f, 0.034f) }, 14,
                             Wood(c, seed + i * 3), WoodExtra);
            }
            // bàn chân mèo khắc giữa cánh: nhìn là biết cổng nhà bé
            Vector4 paw = Pal.Hex("#6B4A2E");
            void Pad(float x, float y, float w, float h) =>
                Shapes.Ico(m, SceneryMat.Solid, At(length * 0.52f + x, 0.52f + y, -0.03f), new Vector3(w, h, 0.016f), 2, null, Shapes.Flat(paw), true, -2f, WoodExtra);
            Pad(0f, -0.04f, 0.075f, 0.06f);
            for (int i = 0; i < 4; i++) Pad((i - 1.5f) * 0.06f, i == 1 || i == 2 ? 0.072f : 0.042f, 0.025f, 0.033f);
            return m;
        }

        /// <summary>Then cài ngang giữa 2 cánh cổng lúc đóng: gốc khung ở đầu then, chạy dọc +X.</summary>
        public static MeshData GateLatch(int seed)
        {
            var m = new MeshData("GateLatch");
            Shapes.RoundedBox(m, SceneryMat.Solid, Shapes.Place(new Vector3(0.2f, 0f, 0f)), new Vector3(0.44f, 0.065f, 0.045f), Wood(WoodPost, seed), 0.016f, WoodExtra);
            foreach (float x in new[] { 0.06f, 0.34f })
                Shapes.RoundedBox(m, SceneryMat.Solid, Shapes.Place(new Vector3(x, 0f, 0f)), new Vector3(0.035f, 0.1f, 0.06f), Shapes.Flat(Pal.Hex("#4A4744")), 0.006f, new Vector4(0.35f, 0f, 0f, 0f));
            return m;
        }

        // ------------------------------------------------------------------ nhà gỗ (chòi ăn)

        /// <summary>
        /// Nhà gỗ nhỏ ở khu chòi ăn: cửa nhìn về +X (giữa vườn), mái 2 dốc (sống mái theo X) nghiêng về ±Z, ống khói phía sau.
        /// Khung: gốc ở giữa đáy móng. Rộng 2,3 m (X) × 2,1 m (Z), cao ~3 m.
        /// </summary>
        public static StructureModel Cottage(int seed)
        {
            var sm = new StructureModel { Mesh = new MeshData("House_FoodHut") };
            MeshData m = sm.Mesh;
            const float W = 2.3f, D = 2.1f, wallTop = 1.68f, baseH = 0.26f, plank = 0.165f;
            var rnd = new SceneryRng(seed * 97 + 13);
            // móng đá
            Shapes.RoundedBox(m, SceneryMat.Solid, Shapes.Place(new Vector3(0f, baseH * 0.5f - 0.06f, 0f)), new Vector3(W + 0.16f, baseH + 0.12f, D + 0.16f),
                              Stone(Pal.Hex("#A29C90"), seed), 0.05f, StoneExtra);
            // tường ván ngang (chừa cửa + cửa sổ ở mặt +X, cửa sổ nhỏ ở mặt -Z)
            Vector4[] planks = { Pal.Hex("#B88B5C"), Pal.Hex("#A87B4F"), Pal.Hex("#C39868") };
            var openings = new List<(int face, float c0, float c1, float y0, float y1)>
            {
                (0, 0.05f, 0.8f, baseH, baseH + 1.18f),        // cửa ra vào (mặt +X, Z 0,05..0,8)
                (0, -0.85f, -0.3f, 0.85f, 1.32f),              // cửa sổ mặt +X
                (2, -0.5f, 0.25f, 0.85f, 1.3f),                // cửa sổ mặt -Z (nhìn về camera)
            };
            int row = 0;
            for (float y = baseH; y < wallTop - 0.01f; y += plank, row++)
            {
                float y1 = Math.Min(wallTop, y + plank - 0.008f);
                for (int face = 0; face < 4; face++)
                {
                    // face 0 = +X, 1 = -X, 2 = -Z, 3 = +Z; tọa độ dọc mặt c chạy theo Z (mặt X) hoặc X (mặt Z)
                    float half = face < 2 ? D * 0.5f : W * 0.5f;
                    var segs = new List<(float, float)> { (-half, half) };
                    foreach (var o in openings)
                    {
                        if (o.face != face || y1 <= o.y0 || y >= o.y1) continue;
                        var next = new List<(float, float)>();
                        foreach (var sgm in segs)
                        {
                            if (o.c1 <= sgm.Item1 || o.c0 >= sgm.Item2) { next.Add(sgm); continue; }
                            if (o.c0 > sgm.Item1) next.Add((sgm.Item1, o.c0));
                            if (o.c1 < sgm.Item2) next.Add((o.c1, sgm.Item2));
                        }
                        segs = next;
                    }
                    foreach (var sgm in segs)
                    {
                        float len = sgm.Item2 - sgm.Item1;
                        if (len < 0.04f) continue;
                        float mid = (sgm.Item1 + sgm.Item2) * 0.5f;
                        Vector4 c = Pal.Vary(planks[(row + face) % 3], rnd.Range(-1f, 1f), 0.03f, 0.06f);
                        Vector3 center, size;
                        float t = 0.07f;
                        if (face < 2) { center = new Vector3((face == 0 ? 1f : -1f) * (W * 0.5f - t * 0.5f), (y + y1) * 0.5f, mid); size = new Vector3(t, y1 - y, len); }
                        else { center = new Vector3(mid, (y + y1) * 0.5f, (face == 3 ? 1f : -1f) * (D * 0.5f - t * 0.5f)); size = new Vector3(len, y1 - y, t); }
                        Shapes.RoundedBox(m, SceneryMat.Solid, Shapes.Place(center), size, Wood(c, seed + row * 7 + face), 0.014f, WoodExtra);
                    }
                }
            }
            // đầu hồi tam giác 2 mặt ±X (ván ngắn dần theo mái)
            const float pitchDeg = 38f, over = 0.28f;
            float rise = (float)Math.Tan(pitchDeg * Pi / 180f) * (D * 0.5f);
            for (float y = wallTop; y < wallTop + rise - 0.05f; y += plank, row++)
            {
                float frac = 1f - (y + plank * 0.5f - wallTop) / rise;
                float len = D * frac;
                if (len < 0.08f) break;
                foreach (float sx in new[] { 1f, -1f })
                {
                    Vector4 c = Pal.Vary(planks[row % 3], rnd.Range(-1f, 1f), 0.03f, 0.06f);
                    Shapes.RoundedBox(m, SceneryMat.Solid, Shapes.Place(new Vector3(sx * (W * 0.5f - 0.035f), y + plank * 0.5f, 0f)), new Vector3(0.07f, plank - 0.008f, len),
                                      Wood(c, seed + row * 3), 0.012f, WoodExtra);
                }
            }
            // cột góc
            foreach (float sx in new[] { -1f, 1f })
            foreach (float sz in new[] { -1f, 1f })
                Shapes.RoundedBox(m, SceneryMat.Solid, Shapes.Place(new Vector3(sx * (W * 0.5f - 0.02f), (baseH + wallTop) * 0.5f, sz * (D * 0.5f - 0.02f))),
                                  new Vector3(0.14f, wallTop - baseH + 0.02f, 0.14f), Wood(Pal.Hex("#77583C"), seed + 50), 0.02f, WoodExtra);
            // cửa ra vào: ván dọc sẫm + khung + tay nắm + bậc thềm
            float dx = W * 0.5f + 0.005f;
            for (int k = 0; k < 5; k++)
            {
                float z = 0.05f + 0.075f + k * 0.15f;
                Shapes.RoundedBox(m, SceneryMat.Solid, Shapes.Place(new Vector3(dx - 0.03f, baseH + 0.58f, z)), new Vector3(0.05f, 1.14f, 0.142f),
                                  Wood(Pal.Vary(Pal.Hex("#8A5A3A"), rnd.Range(-1f, 1f), 0.02f, 0.06f), seed + 70 + k), 0.01f, WoodExtra);
            }
            Frame(m, new Vector3(dx, baseH, 0.425f), 0.79f, 1.22f, true, Pal.Hex("#6B4A31"), seed + 80);
            Shapes.Ico(m, SceneryMat.Solid, Matrix4x4.CreateTranslation(dx + 0.02f, baseH + 0.6f, 0.15f), new Vector3(0.028f), 1, null,
                       Shapes.Flat(Pal.Hex("#D9A441")), true, -2f, new Vector4(0.8f, 0f, 0f, 0f));
            Shapes.RoundedBox(m, SceneryMat.Solid, Shapes.Place(new Vector3(W * 0.5f + 0.28f, baseH - 0.08f, 0.425f)), new Vector3(0.5f, 0.12f, 0.95f),
                              Stone(Pal.Hex("#B0AA9E"), seed + 90), 0.03f, StoneExtra);
            // cửa sổ: kính (Glow — đêm sáng ấm) + khung + cánh chớp + hộp hoa
            Window(m, new Vector3(dx, 0.85f, -0.575f), 0.55f, 0.47f, true, seed + 100);
            Window(m, new Vector3(-0.125f, 0.85f, -D * 0.5f - 0.005f), 0.75f, 0.45f, false, seed + 120);
            // mái ngói: từng hàng ngói chồng lên nhau, sống mái chạy theo X
            float slopeLen = (D * 0.5f + over) / (float)Math.Cos(pitchDeg * Pi / 180f);
            int rows = 8;
            Vector4[] tiles = { Pal.Hex("#B4533B"), Pal.Hex("#A14834"), Pal.Hex("#C2654A") };
            foreach (float sz in new[] { -1f, 1f })
            {
                for (int r = 0; r < rows; r++)
                {
                    float s0 = r / (float)rows * slopeLen;   // tính từ mép mái lên sống mái
                    float along = s0 + slopeLen / rows * 0.5f;
                    float zEdge = sz * (D * 0.5f + over);
                    float yEdge = wallTop - over * (float)Math.Tan(pitchDeg * Pi / 180f);
                    float z = zEdge - sz * along * (float)Math.Cos(pitchDeg * Pi / 180f);
                    float yy = yEdge + along * (float)Math.Sin(pitchDeg * Pi / 180f) + 0.06f;
                    Vector4 c = Pal.Vary(tiles[(r + (sz > 0 ? 1 : 0)) % 3], rnd.Range(-1f, 1f), 0.03f, 0.08f);
                    // nghiêng theo mái + thêm 4° cho mép dưới hàng trên đè lên hàng dưới
                    float tilt = sz * (pitchDeg + 4f);
                    Matrix4x4 xf = Matrix4x4.CreateRotationX(tilt * Pi / 180f) * Matrix4x4.CreateTranslation(0f, yy, z);
                    Shapes.RoundedBox(m, SceneryMat.Solid, xf, new Vector3(W + over * 2f, 0.045f, slopeLen / rows + 0.07f), Wood(c, seed + 200 + r), 0.018f,
                                      new Vector4(0.12f, 0f, 0.2f, 0.4f));
                }
            }
            float ridgeY = wallTop + rise + 0.1f;
            var ridge = new List<Vector3> { new Vector3(-W * 0.5f - over, ridgeY, 0f), new Vector3(W * 0.5f + over, ridgeY, 0f) };
            Shapes.Tube(m, SceneryMat.Solid, ridge, new[] { 0.075f, 0.075f }, 8, Shapes.Flat(Pal.Hex("#8E3D2C")), capStart: true, capEnd: true, extra: new Vector4(0.15f, 0f, 0f, 0f));
            // ống khói đá phía sau
            Shapes.RoundedBox(m, SceneryMat.Solid, Shapes.Place(new Vector3(-0.55f, ridgeY + 0.05f, 0.55f)), new Vector3(0.36f, 1.0f, 0.36f), Stone(Pal.Hex("#9C968A"), seed + 300), 0.03f, StoneExtra);
            Shapes.RoundedBox(m, SceneryMat.Solid, Shapes.Place(new Vector3(-0.55f, ridgeY + 0.57f, 0.55f)), new Vector3(0.44f, 0.07f, 0.44f), Stone(Pal.Hex("#85807A"), seed + 301), 0.02f, StoneExtra);
            sm.BlockCenter = new Vector3(0f, 1.0f, 0f);
            sm.BlockSize = new Vector3(W + 0.2f, 2.0f, D + 0.2f);
            sm.Anchors["Anchor_Lamp"] = new Vector3(W * 0.5f + 0.16f, 1.52f, -1.0f);
            sm.Anchors["Anchor_Door"] = new Vector3(W * 0.5f + 0.4f, 0f, 0.425f);
            sm.Anchors["Anchor_Chimney"] = new Vector3(-0.55f, ridgeY + 0.62f, 0.55f);
            return sm;
        }

        /// <summary>Khung cửa / cửa sổ trên mặt tường (mặt X nếu `onX`, ngược lại mặt Z). `at` = giữa đáy khung.</summary>
        private static void Frame(MeshData m, Vector3 at, float w, float h, bool onX, Vector4 c, int seed)
        {
            const float t = 0.06f, depth = 0.05f;
            Vector3 along = onX ? Vector3.UnitZ : Vector3.UnitX;
            Vector3 thick = onX ? new Vector3(depth, 0f, 0f) : new Vector3(0f, 0f, depth);
            Vector3 sideSize = onX ? new Vector3(depth, h, t) : new Vector3(t, h, depth);
            Vector3 topSize = onX ? new Vector3(depth, t, w + t) : new Vector3(w + t, t, depth);
            Shapes.RoundedBox(m, SceneryMat.Solid, Shapes.Place(at + along * (w * 0.5f) + new Vector3(0f, h * 0.5f, 0f)), sideSize, Wood(c, seed), 0.01f, WoodExtra);
            Shapes.RoundedBox(m, SceneryMat.Solid, Shapes.Place(at - along * (w * 0.5f) + new Vector3(0f, h * 0.5f, 0f)), sideSize, Wood(c, seed + 1), 0.01f, WoodExtra);
            Shapes.RoundedBox(m, SceneryMat.Solid, Shapes.Place(at + new Vector3(0f, h, 0f)), topSize, Wood(c, seed + 2), 0.01f, WoodExtra);
            if (!onX || h < 1f)
                Shapes.RoundedBox(m, SceneryMat.Solid, Shapes.Place(at), topSize, Wood(c, seed + 3), 0.01f, WoodExtra);
        }

        /// <summary>Giữa 2 ô kính cửa sổ của <see cref="Cottage"/> (mặt +X cạnh cửa, mặt -Z).</summary>
        public static readonly Vector3[] CottageWindows = { new Vector3(1.17f, 1.085f, -0.575f), new Vector3(-0.125f, 1.075f, -1.07f) };

        private static void Window(MeshData m, Vector3 bottomCenter, float w, float h, bool onX, int seed)
        {
            Vector3 along = onX ? Vector3.UnitZ : Vector3.UnitX;
            Vector3 outward = onX ? Vector3.UnitX : -Vector3.UnitZ;
            Vector3 glassSize = onX ? new Vector3(0.02f, h, w) : new Vector3(w, h, 0.02f);
            Shapes.RoundedBox(m, SceneryMat.Glow, Shapes.Place(bottomCenter - outward * 0.03f + new Vector3(0f, h * 0.5f, 0f)), glassSize,
                              Shapes.Flat(Pal.Hex("#3E5B72", 0f)), 0.005f, new Vector4(0.9f, 0.35f, 0f, 0f));
            Frame(m, bottomCenter, w, h, onX, Pal.Hex("#F1E6D2"), seed);
            // chấn song chữ thập
            Vector3 bar1 = onX ? new Vector3(0.03f, h, 0.035f) : new Vector3(0.035f, h, 0.03f);
            Vector3 bar2 = onX ? new Vector3(0.03f, 0.035f, w) : new Vector3(w, 0.035f, 0.03f);
            Shapes.RoundedBox(m, SceneryMat.Solid, Shapes.Place(bottomCenter + new Vector3(0f, h * 0.5f, 0f)), bar1, Shapes.Flat(Pal.Hex("#F1E6D2")), 0.006f);
            Shapes.RoundedBox(m, SceneryMat.Solid, Shapes.Place(bottomCenter + new Vector3(0f, h * 0.5f, 0f)), bar2, Shapes.Flat(Pal.Hex("#F1E6D2")), 0.006f);
            // cánh chớp 2 bên
            Vector4 shutter = Pal.Hex("#7FA88E");
            foreach (float s in new[] { -1f, 1f })
            {
                Vector3 c = bottomCenter + along * (s * (w * 0.5f + 0.17f)) + outward * 0.02f + new Vector3(0f, h * 0.5f, 0f);
                Vector3 size = onX ? new Vector3(0.03f, h + 0.06f, 0.3f) : new Vector3(0.3f, h + 0.06f, 0.03f);
                Shapes.RoundedBox(m, SceneryMat.Solid, Shapes.Place(c), size, Wood(shutter, seed + (s > 0 ? 5 : 6)), 0.01f, WoodExtra);
            }
            // hộp hoa dưới cửa sổ
            Vector3 boxC = bottomCenter + outward * 0.12f - new Vector3(0f, 0.08f, 0f);
            Vector3 boxS = onX ? new Vector3(0.2f, 0.14f, w + 0.1f) : new Vector3(w + 0.1f, 0.14f, 0.2f);
            Shapes.RoundedBox(m, SceneryMat.Solid, Shapes.Place(boxC), boxS, Wood(Pal.Hex("#8C603F"), seed + 9), 0.015f, WoodExtra);
            var rnd = new SceneryRng(seed);
            Vector4[] petals = { Pal.Hex("#E8546A"), Pal.Hex("#F6C343"), Pal.Hex("#FFFFFF"), Pal.Hex("#C77DD8") };
            for (int k = 0; k < 9; k++)
            {
                float t = (k + 0.5f) / 9f - 0.5f;
                Vector3 p = boxC + along * (t * w) + new Vector3(0f, 0.09f + rnd.Range(0f, 0.05f), 0f) + outward * rnd.Range(-0.04f, 0.04f);
                Shapes.Ico(m, SceneryMat.Grass, Matrix4x4.CreateTranslation(p), new Vector3(0.045f, 0.035f, 0.045f), 0, null,
                           Shapes.Flat(Pal.WithA(k % 2 == 0 ? Pal.Hex("#4F8A36") : petals[rnd.Int(petals.Length)], 0.3f)));
            }
        }
    }

    /// <summary>Vòm trời + mây + dãy núi xa (Phase 21): cho vườn có chiều sâu tới tận chân trời.</summary>
    public static class SkyGen
    {
        /// <summary>Vòm trời (bán cầu, gốc ở tâm vườn): màu đỉnh R = độ cao (0 chân trời → 1 đỉnh trời) — shader tô màu theo giờ (DayNightView).</summary>
        public static MeshData Dome(float radius = 290f)
        {
            var m = new MeshData("SkyDome");
            const int segs = 32, rings = 9;
            for (int r = 0; r <= rings; r++)
            {
                float el = Lerp(-0.12f, Pi / 2f, r / (float)rings);
                for (int s = 0; s <= segs; s++)
                {
                    float az = s / (float)segs * 2f * Pi;
                    var d = new Vector3((float)(Math.Cos(el) * Math.Cos(az)), (float)Math.Sin(el), (float)(Math.Cos(el) * Math.Sin(az)));
                    m.AddVertex(d * radius, -d, new Vector4(Clamp01((float)Math.Sin(el)), 0f, 0f, 1f));
                }
            }
            for (int r = 0; r < rings; r++)
            for (int s = 0; s < segs; s++)
            {
                int a = r * (segs + 1) + s, b = a + 1, c = a + segs + 2, d = a + segs + 1;
                // nhìn từ bên trong: đảo chiều
                m.AddTri(SceneryMat.Sky, a, b, c);
                m.AddTri(SceneryMat.Sky, a, c, d);
            }
            return m;
        }

        /// <summary>Mây: thẻ ảnh mây (TextureGen.Cloud) quay vào tâm vườn, lơ lửng xa (shader Sky, không sương).</summary>
        public static MeshData Clouds(int seed, int count = 14, float radius = 230f)
        {
            var m = new MeshData("Clouds");
            var rnd = new SceneryRng(seed);
            for (int k = 0; k < count; k++)
            {
                float az = k / (float)count * 2f * Pi + rnd.Range(-0.2f, 0.2f);
                float r = radius * rnd.Range(0.85f, 1.05f);
                var c = new Vector3((float)Math.Cos(az) * r, rnd.Range(45f, 95f), (float)Math.Sin(az) * r);
                Vector3 toCenter = Vector3.Normalize(new Vector3(-c.X, 0f, -c.Z));
                Vector3 right = Vector3.Normalize(Vector3.Cross(Vector3.UnitY, toCenter)) * rnd.Range(40f, 75f);
                Vector3 up = Vector3.UnitY * rnd.Range(12f, 22f);
                Shapes.Card(m, SceneryMat.Sky, c, right, up, Vector2.Zero, Vector2.One, new Vector4(1f, 1f, 1f, 1f), toCenter, 1f, 1f);
            }
            // đánh dấu mây (G = 1) để shader Sky dùng ảnh mây thay vì dải màu trời
            for (int i = 0; i < m.VertexCount; i++) m.Col[i] = new Vector4(m.Col[i].X, 1f, 0f, 1f);
            return m;
        }

        /// <summary>
        /// Núi xa quanh tâm (23/12 làm lại): 4 lớp đồi núi chồng nhau, lớp sau cao và nhạt, lớp trước thấp và đậm; sườn chia múi nên nắng xiên thấy khối.
        /// Núi nằm ngoài tầm sương nên trước chỉ là 1 mảng màu phẳng; giờ shader Sky tự pha từ màu trời theo giờ (bình minh ửng hồng, đêm xanh sẫm), chân núi
        /// chìm trong hơi nước. Màu đỉnh: R = độ cao trong lớp (0 chân .. 1 sống núi), B = độ đậm của lớp (> 0 = núi). Vẽ bằng SceneryUnity.MountainMat.
        /// </summary>
        public static MeshData Mountains(int seed, float radius = 165f)
        {
            var m = new MeshData("Mountains");
            const int layers = 4, segs = 256, rows = 5;
            for (int l = 0; l < layers; l++)   // xa trước, gần sau (không ghi độ sâu: lớp vẽ sau che lớp trước)
            {
                float near = l / (layers - 1f), R = radius * Lerp(1.14f, 0.92f, near), tall = radius * Lerp(0.23f, 0.075f, near), freq = Lerp(1.5f, 4.2f, near);
                float ink = Lerp(0.26f, 0.52f, near);
                int start = m.VertexCount;
                for (int s = 0; s <= segs; s++)
                {
                    float az = s / (float)segs * 2f * Pi, cx = (float)Math.Cos(az), cz = (float)Math.Sin(az);
                    float soft = Fbm(cx * freq + 10f + l * 7f, cz * freq + 10f, 4, seed + l), sharp = 1f - Math.Abs(2f * Fbm(cx * freq * 1.6f + 3f, cz * freq * 1.6f + l * 5f, 4, seed + 11 + l) - 1f);
                    // lớp xa: đỉnh nhọn chen nhau, phía sau vườn (+Z) cao hơn; lớp gần: đồi rừng tròn
                    float peak = tall * Lerp((0.18f + 0.95f * sharp * sharp * (0.45f + soft)) * (0.85f + 0.2f * cz), 0.35f + 1.1f * soft * soft, near);
                    float fold = Fbm(cx * freq * 5f, cz * freq * 5f + 2f, 3, seed + 21 + l);   // múi sườn: chân núi chỗ nhô chỗ lõm
                    for (int k = 0; k <= rows; k++)
                    {
                        float t = k / (float)rows, r = R - (1f - t) * tall * (0.5f + 2.2f * fold);
                        m.AddVertex(new Vector3(cx * r, Lerp(-7f, peak, t), cz * r), Vector3.UnitY, new Vector4(t, 0f, ink, 1f));
                    }
                }
                for (int s = 0; s < segs; s++)
                    for (int k = 0; k < rows; k++)
                    {
                        int a = start + s * (rows + 1) + k, b = a + 1, c = b + rows + 1, d = c - 1;
                        m.AddTri(SceneryMat.Sky, a, b, c);   // mặt quay vào trong (về phía vườn)
                        m.AddTri(SceneryMat.Sky, a, c, d);
                    }
            }
            m.RecalculateNormals(false);
            return m;
        }
    }
}
