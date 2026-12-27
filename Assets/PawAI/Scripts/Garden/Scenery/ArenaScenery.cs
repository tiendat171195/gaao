using System;
using System.Collections.Generic;
using System.Numerics;
using PawAI.Battle;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden.Scenery
{
    /// <summary>Cảnh 1 bãi săn đã bố trí (toạ độ trong khung bãi: tâm bãi = gốc, camera nhìn về +Z).</summary>
    public sealed class ArenaScene
    {
        public int Region;
        public float Radius;
        /// <summary>Món cảnh vật như vườn: có model ngoài cùng ô thì Unity đặt model, không thì dựng bằng code (cùng bộ dựng của vườn).</summary>
        public readonly List<SceneryItem> Items = new List<SceneryItem>();
        /// <summary>Mặt đất (vật liệu Terrain, khuôn đỉnh như vườn: màu cỏ + trọng số đất / đá / sỏi).</summary>
        public MeshData Ground;
        /// <summary>Mặt nước (vật liệu Water), null = không có nước.</summary>
        public MeshData Water;
        /// <summary>Công trình dựng bằng code: cột / cổng đá đổ, khúc gỗ khổng lồ, rễ cây, cầu ván, bến gỗ (vật liệu Solid, đổ bóng). Null = không có.</summary>
        public MeshData Structures;
        /// <summary>Bãi đánh nằm trong nước cạn (Hồ Sương): bé + quái lội nước, cần gợn sóng / bắn nước. Mặt nước ở `WaterY`.</summary>
        public bool Shallow;
        public float WaterY;
        /// <summary>Sương theo vùng: bắt đầu / hết (m), màu pha vào màu sương giờ hiện tại của vườn theo `FogMix`.</summary>
        public float FogStart, FogEnd, FogMix;
        public Vector4 FogTint;

        /// <summary>G96: màu của map khoác lên bãi (10 map dùng chung 3 bãi). null = màu gốc.</summary>
        public HuntMap Look;

        public float HeightAt(float x, float z) => ArenaScenery.Height(Region, Radius, x, z);
    }

    /// <summary>
    /// Bãi săn chương 1–3 (C# thuần, tất định theo vùng): chủ đề nằm ngay dưới chân trận đánh, không chỉ là cảnh nền.
    ///  * Chương 1 Đồi Cỏ Gió: đỉnh đồi phủ hoa dại sát mép vực. Phía sau bãi đất đổ xuống thung lũng (thấy trời, rừng xa), lối mòn
    ///    băng ngang bãi (quái theo lối vào từ 2 bên), phế tích cột đá + cổng đá bên mép vực, rào gỗ cũ, cây sồi lớn.
    ///  * Chương 2 Rừng Nấm: hõm đất rêu dưới tán nấm khổng lồ (mũ nấm vươn che trên bãi), rễ cây bò ngang nền, nấm nhỏ mọc giữa bãi,
    ///    khúc gỗ đổ khổng lồ phía sau có nấm mọc trên lưng.
    ///  * Chương 3 Hồ Sương: giữa hồ. Bãi là bãi cát ngập nước cạn (bé lội bì bõm), lá súng + đá kê quanh chân, cồn đất có liễu / lau,
    ///    cầu ván nối các cồn, bến gỗ đổ.
    /// Vùng chơi của trận lấy đúng hình <see cref="HuntArena"/> của chương (logic dùng chung): mép cảnh bám theo mép đi được, đá / cột đổ /
    /// cụm nấm / gốc cây trong bãi đặt đúng chỗ vật cản (chỗ nào trông chặn thì chặn thật), Hồ Sương có doi cát khô (không lội) đúng chỗ.
    /// Camera nhìn nghiêng từ −Z: phía trước bãi chỉ món thấp; ngoài vật cản ra, trong bãi chỉ món sát đất (hoa, nấm nhỏ, đá kê, lá súng,
    /// rễ thấp) để không che bé / quái.
    /// </summary>
    public static class ArenaScenery
    {
        /// <summary>Cụm nấm lớn / khổng lồ dựng bằng code (<see cref="MushroomGen"/>), không dùng model của ô nấm nhỏ.</summary>
        public const string LargeMushroom = "Arena_Mushroom";

        public const float Extent = 72f;
        /// <summary>Hồ Sương: mặt nước, đáy bãi cát (bé / quái đứng ở y = 0 → nước ngập chân), đáy hồ sâu.</summary>
        public const float LakeWater = 0.07f, LakeFloor = -0.12f, LakeDeep = -0.9f;
        /// <summary>Rừng Nấm: cây trầm và ngả lạnh hơn cây trong vườn.</summary>
        private static readonly Vector4 DeepWood = new Vector4(0.6f, 0.72f, 0.68f, 1f);
        private static readonly Vector4[] Hydrangea = { Pal.Hex("#7EA4E0"), Pal.Hex("#F2A6C2"), Pal.Hex("#F4F1EA"), Pal.Hex("#B48ADA") };

        public static bool Supports(int region) => region >= 0 && region <= 2;

        /// <summary>Món sát đất được đặt trong bãi (bé / quái đi xuyên qua, không che).</summary>
        public static bool IsFloorItem(SceneryItem it) =>
            it.Kind == PropKind.Flower || it.Kind == PropKind.LilyPad || it.Kind == PropKind.SteppingStone ||
            (it.Kind == PropKind.Mushroom && it.Scale <= 2.6f) || (it.Kind == PropKind.Clump && it.Clump == ClumpKind.Leaves);

        // ------------------------------------------------------------------ hình dạng

        /// <summary>Hình bãi đi được của chương (dùng chung với trận).</summary>
        public static HuntArena WalkArea(int region, float radius) => HuntArena.For(region, radius);

        /// <summary>Mép cảnh quanh bãi theo góc: mép đi được + 0,4..1,6 m (Hồ Sương: bãi cát loang rộng hơn, tới + 3).</summary>
        public static float EdgeAt(int region, float radius, float x, float z)
        {
            float a = (float)Math.Atan2(z, x);
            float n = Fbm((float)Math.Cos(a) * 1.3f + 7f, (float)Math.Sin(a) * 1.3f, 3, 211 + region);
            return WalkArea(region, radius).EdgeAngle(a) + 0.4f + (region == 2 ? 2.6f : 1.2f) * n;
        }

        /// <summary>Hồ Sương: 0..1 độ nhô của doi cát (1 = mặt cát khô ngay dưới chân, nước rút ra quanh).</summary>
        public static float SandbarAt(int region, float radius, float x, float z, float outer, float inner)
        {
            float best = 0f;
            foreach (ArenaSandbar b in WalkArea(region, radius).Sandbars)
            {
                float d = (float)Math.Sqrt((x - b.X) * (x - b.X) + (z - b.Y) * (z - b.Y)) + (Fbm(x * 0.9f, z * 0.9f, 2, 401) - 0.5f) * 0.12f;
                best = Math.Max(best, Smooth(b.Radius + outer, b.Radius + inner, d));
            }
            return best;
        }

        /// <summary>Mặt nước Hồ Sương ở (x, z): phẳng ở LakeWater, rút xuống thấp hơn mặt cát trên doi cát.</summary>
        public static float WaterLevel(int region, float radius, float x, float z) =>
            region == 2 ? LakeWater - 0.13f * SandbarAt(region, radius, x, z, 0.1f, -0.4f) : LakeWater;

        /// <summary>Lối mòn chương 1: băng ngang bãi từ trái sang phải (z theo x), quái theo lối vào.</summary>
        public static float PathZ(float x) => 0.9f * (float)Math.Sin(x * 0.33f + 0.6f) - 0.4f;

        /// <summary>Cồn đất giữa hồ (chương 3): (x, z, bán kính).</summary>
        private static readonly Vector3[] Islands =
        {
            new Vector3(-9.6f, 6.2f, 2.6f), new Vector3(10.2f, 4.4f, 2.2f), new Vector3(-3.5f, 13.5f, 3.2f), new Vector3(6.5f, 15.5f, 2.6f),
            new Vector3(-15f, -1.5f, 2.4f), new Vector3(16f, 10f, 3f), new Vector3(1.5f, 22f, 3.5f),
        };

        /// <summary>Độ cao mặt đất theo vùng (bãi phẳng ở y = 0; Hồ Sương: đáy cát LakeFloor dưới mặt nước).</summary>
        public static float Height(int region, float radius, float x, float z)
        {
            float r = (float)Math.Sqrt(x * x + z * z);
            float edge = EdgeAt(region, radius, x, z);
            float walk = WalkArea(region, radius).EdgeAt(x, z);
            float out1 = Smooth(walk + 0.4f, edge + 1.5f, r);
            float bumps = (Fbm(x * 0.12f + 3.7f, z * 0.12f - 1.3f, 3, 61 + region) - 0.5f) * 1.4f;
            switch (region)
            {
                case 0:
                {
                    // đỉnh đồi: phía sau đổ xuống thung lũng, 2 bên gò thấp, xa xa đồi khác
                    float cliff = Smooth(radius + 2.5f, radius + 10f, z + 0.15f * x * Fbm(x * 0.1f, 2f, 2, 5)) * 9.5f;
                    float sides = Smooth(radius + 3f, 24f, Math.Abs(x)) * 2.2f * Smooth(radius + 6f, 0f, z);
                    float far = Smooth(40f, 70f, z) * 6f * (0.6f + 0.6f * Fbm(x * 0.03f, 1.7f, 2, 9));
                    return out1 * (Math.Max(-0.05f, bumps) * (1f - Smooth(radius + 3f, radius + 6f, z)) + sides) - cliff + far;
                }
                case 1:
                {
                    // hõm đất: vòng đất dâng quanh; 2 bên (lối quái vào) thấp, phía trước (dưới camera) thấp
                    float a = (float)Math.Atan2(z, x);
                    float sin = (float)Math.Sin(a);
                    float gate = Smooth(0.55f, 0.15f, Math.Abs(sin));
                    float bowl = Smooth(edge, edge + 9f, r) * (2.8f - 1.8f * gate) * Lerp(1f, 0.35f, Smooth(-0.3f, -0.9f, sin));
                    bowl += Smooth(radius + 12f, 45f, r) * 2.5f * Fbm(x * 0.05f, z * 0.05f, 2, 71);
                    return out1 * Math.Max(-0.05f, bumps * 0.7f) + bowl;
                }
                default:
                {
                    // giữa hồ: bãi cát ngập nước cạn, ra ngoài sâu dần, cồn đất nhô lên, bờ xa phía sau / 2 bên
                    float shallow = Smooth(edge + 2.5f, edge - 0.3f, r);
                    for (int k = 0; k < 3; k++)   // doi cát nông nối bãi ra 3 cồn gần (lội ra được, không phải 1 đĩa tròn)
                    {
                        Vector3 i = Islands[k];
                        float d = SegmentDistance(new Vector2(x, z), Vector2.Zero, new Vector2(i.X, i.Y), out float _) - 0.9f - 0.8f * Fbm(x * 0.3f, z * 0.3f, 2, 89 + k);
                        shallow = Math.Max(shallow, Smooth(1.6f, -0.2f, d));
                    }
                    float h = LakeDeep + (LakeFloor - LakeDeep) * shallow;
                    h += (Fbm(x * 0.4f, z * 0.4f, 2, 81) - 0.5f) * 0.05f * Smooth(walk - 0.5f, walk + 1f, r);
                    h = Lerp(h, -0.008f, SandbarAt(region, radius, x, z, 0.6f, -0.2f));   // doi cát: mặt cát ngang chân bé, nước rút ra quanh
                    foreach (Vector3 i in Islands)
                    {
                        float d = (float)Math.Sqrt((x - i.X) * (x - i.X) + (z - i.Y) * (z - i.Y)) / i.Z;
                        h = Math.Max(h, LakeWater + 0.28f - 1.25f * Smooth(0.45f, 1.25f, d) + (Fbm(x * 0.5f, z * 0.5f, 2, 83) - 0.5f) * 0.2f);
                    }
                    float shore = Math.Max(Smooth(28f, 36f, z + 2f * Fbm(x * 0.08f, 3f, 2, 85)), Smooth(30f, 40f, Math.Abs(x)));
                    float land = LakeWater + 0.3f + Smooth(36f, 60f, Math.Max(z, Math.Abs(x))) * 3f * Fbm(x * 0.04f, z * 0.04f, 2, 87);
                    return Lerp(h, Math.Max(h, land), shore);
                }
            }
        }

        public static ArenaScene Build(int region, float radius, HuntMap look = null)
        {
            var s = new ArenaScene { Region = region, Radius = radius, Look = look, Structures = new MeshData("ArenaStructures") };
            if (region == 2)
            {
                s.Shallow = true;
                s.WaterY = LakeWater;
            }
            s.Ground = GroundMesh(s);
            var b = new Builder(s);
            switch (region)
            {
                case 0: b.Hilltop(); break;
                case 1: b.MushroomHollow(); break;
                default: b.Lake(); break;
            }
            if (region == 2) s.Water = WaterMesh(s);
            if (s.Structures.IsEmpty) s.Structures = null;
            else s.Structures.RecalculateNormals(false);
            switch (region)
            {
                // camera đi săn cách bé ~23 m: sương bắt đầu sau bãi, đậm dần về rừng xa
                case 0: s.FogStart = 36f; s.FogEnd = 150f; s.FogMix = 0f; s.FogTint = Pal.Srgb("#CFE6F2"); break;
                case 1: s.FogStart = 26f; s.FogEnd = 78f; s.FogMix = 0.5f; s.FogTint = Pal.Srgb("#8E86A8"); break;
                default: s.FogStart = 26f; s.FogEnd = 85f; s.FogMix = 0.45f; s.FogTint = Pal.Srgb("#E4ECEF"); break;
            }
            if (look?.Fog != null)
            {
                s.FogTint = Pal.Srgb(look.Fog);
                s.FogMix = look.FogMix;
                s.FogEnd = Math.Min(s.FogEnd, 110f);
            }
            if (look?.Leaf != null)   // tán lá ngả màu map (bản dựng bằng code; model ngoài thì View nhuộm)
                foreach (SceneryItem it in s.Items)
                    if (it.Kind == PropKind.Tree || it.Kind == PropKind.Bush) it.Tint = LeafTint(look);
            return s;
        }

        /// <summary>Hệ số nhân màu tán lá của map (1 = giữ nguyên).</summary>
        public static Vector4 LeafTint(HuntMap look)
        {
            Vector4 c = Pal.Srgb(look.Leaf) * 1.7f;
            c = Vector4.Lerp(Vector4.One, c, look.Tint);
            c.W = 1f;
            return c;
        }

        // ------------------------------------------------------------------ mặt đất

        /// <summary>Màu cỏ / rêu + trọng số vân (khuôn đỉnh như <see cref="TerrainMesher.Shade"/>).</summary>
        private static void GroundLook(ArenaScene s, float x, float z, float y, float slope, out Vector4 col, out Vector2 uv, out Vector4 extra)
        {
            float R = s.Radius, r = (float)Math.Sqrt(x * x + z * z);
            float n = Fbm(x * 0.21f, z * 0.21f, 3, 91 + s.Region);
            float big = Fbm(x * 0.05f + 9f, z * 0.05f, 2, 93 + s.Region);
            float edge = EdgeAt(s.Region, R, x, z);
            float inArena = Smooth(edge - 0.2f, WalkArea(s.Region, R).EdgeAt(x, z) - 0.6f, r);   // nền bãi hoà dần ra ngoài theo mép không tròn
            float rock = Smooth(0.45f, 0.9f, slope);
            float dirt, pebble = 0f, depth = 0f, tone = 0f, dark = 0f;
            switch (s.Region)
            {
                case 0:
                {
                    // cùng bảng màu đồng cỏ với vườn + đường dạo (23/12: màu cũ pha cho shader đất cũ, sang shader mới thành xanh chói)
                    col = Pal.Lerp(TerrainMesher.LushGrass, TerrainMesher.MeadowGreen, Math.Max(Smooth(0.4f, 0.65f, big), inArena * 0.5f));
                    col = Pal.Lerp(col, TerrainMesher.HayGold, Smooth(0.42f, 0.7f, Fbm(x * 0.11f + 1f, z * 0.11f, 3, 94)) * 0.5f);   // vạt cỏ khô trên đỉnh gió
                    float path = Clamp01(0.5f + (0.72f - Math.Abs(z - PathZ(x)) + (n - 0.5f) * 0.6f) / 1.3f) * Smooth(26f, 14f, Math.Abs(x));   // mép thoải: shader tự cắt theo ngọn cỏ
                    float gravel = 0.35f * Smooth(0.45f, 0.65f, Fbm(x * 0.8f, z * 0.8f, 2, 92));
                    dirt = path * (1f - gravel);
                    pebble = path * gravel;
                    col = Pal.Lerp(col, TerrainMesher.FarHill, Smooth(-1f, -6f, y) * 0.75f);   // thung lũng dưới vực: cỏ đậm
                    break;
                }
                case 1:
                {
                    // nền rừng: rêu trầm loang đậm nhạt, đất mùn lộ dần giữa rêu (mép thoải, không thành mảng nâu viền gọn)
                    col = Pal.Lerp(TerrainMesher.ForestFloor, Pal.Hex("#4A5440"), Smooth(0.4f, 0.7f, big));
                    col = Pal.Lerp(col, Pal.Hex("#54682F"), inArena * 0.45f);
                    float moss = Smooth(0.48f, 0.72f, Fbm(x * 0.24f, z * 0.24f + 4f, 3, 96));
                    col = Pal.Lerp(col, Pal.Hex("#6B8238"), moss * 0.55f);
                    float litter = Smooth(0.4f, 0.78f, Fbm(x * 0.3f + 2f, z * 0.3f, 3, 95)) * (1f - 0.7f * moss);
                    dirt = 0.12f + litter * 0.66f;
                    tone = -0.35f;
                    dark = 0.22f * litter;   // đất rừng ẩm, tối
                    break;
                }
                default:
                {
                    // đáy cát lẫn sỏi dưới nước cạn → bùn ở chỗ sâu; cồn / bờ: cát ướt rồi cỏ
                    float wet = LakeWater - y;
                    float bar = SandbarAt(s.Region, R, x, z, 0.2f, -0.3f);   // doi cát khô: cát sáng
                    col = Pal.Lerp(TerrainMesher.LushGrass, Pal.Hex("#667F4A"), big);
                    float sand = Math.Max(Smooth(0.25f, 0.05f, -wet), bar);
                    pebble = sand * 0.55f * Smooth(0.5f, 0.72f, Fbm(x * 0.9f, z * 0.9f, 2, 97)) * (1f - bar);
                    dirt = sand - pebble;
                    float weed = Smooth(0.58f, 0.75f, Fbm(x * 0.35f + 5f, z * 0.35f, 3, 98)) * Smooth(-0.02f, 0.03f, wet) * (1f - bar);   // đám rong dưới nước
                    dirt *= 1f - 0.6f * weed;
                    tone = Lerp(0.85f, -0.5f, Smooth(0.2f, 0.75f, wet));
                    depth = Clamp01(wet / 0.9f) * (1f - bar);
                    dark = 0.3f * Smooth(-0.06f, 0.02f, wet) * (1f - bar);
                    rock = 0f;
                    break;
                }
            }
            if (s.Look?.Ground != null)   // màu của map: đất nứt đỏ, tuyết, cỏ cháy...; mảng đất lộ bớt đi cho màu mới hiện rõ
            {
                float k = s.Look.Tint;
                col = Pal.Lerp(col, Pal.Hex(s.Look.Ground), k);
                dirt *= 1f - 0.75f * k;
                pebble *= 1f - 0.5f * k;
                dark *= 1f - 0.6f * k;
            }
            col = Pal.Mul(col, 0.9f + 0.2f * n);
            dirt *= 1f - rock;
            pebble *= 1f - rock;
            col.W = dark;
            uv = new Vector2(Clamp01(dirt), rock);
            extra = new Vector4(Clamp01(pebble), depth, tone, Fbm(x * 0.8f + 5f, z * 0.8f, 2, 99));
        }

        private static MeshData GroundMesh(ArenaScene s)
        {
            var m = new MeshData("ArenaGround");
            var rings = new List<float>();
            float R = s.Radius;
            for (float r = 0f; r < Extent;)
            {
                rings.Add(r);
                r += r < R + 3f ? 0.5f : r < R + 16f ? 0.75f : r < 32f ? 1.6f : 4f;
            }
            rings.Add(Extent);
            const int seg = 144;
            int Vtx(float x, float z)
            {
                float y = Height(s.Region, R, x, z);
                const float e = 0.6f;
                float gx = (Height(s.Region, R, x + e, z) - Height(s.Region, R, x - e, z)) / (2f * e);
                float gz = (Height(s.Region, R, x, z + e) - Height(s.Region, R, x, z - e)) / (2f * e);
                float slope = (float)Math.Sqrt(gx * gx + gz * gz);
                GroundLook(s, x, z, y, slope, out Vector4 c, out Vector2 uv, out Vector4 ex);
                return m.AddVertex(new Vector3(x, y, z), Vector3.UnitY, c, uv, ex);
            }
            int center = Vtx(0f, 0f);
            int prev = -1;
            for (int i = 1; i < rings.Count; i++)
            {
                int first = m.VertexCount;
                for (int k = 0; k < seg; k++)
                {
                    float a = k * 2f * Pi / seg;
                    Vtx((float)Math.Cos(a) * rings[i], (float)Math.Sin(a) * rings[i]);
                }
                for (int k = 0; k < seg; k++)
                {
                    int k1 = (k + 1) % seg;
                    if (prev < 0) m.AddTri(SceneryMat.Terrain, center, first + k1, first + k);
                    else m.AddQuad(SceneryMat.Terrain, prev + k, prev + k1, first + k1, first + k);
                }
                prev = first;
            }
            m.RecalculateNormals(false);
            return m;
        }

        /// <summary>Mặt hồ phủ cả vùng nhìn thấy (chương 3): màu đỉnh R = độ sâu 0..1, G = bọt sát cồn / bờ (shader nước của vườn).</summary>
        private static MeshData WaterMesh(ArenaScene s)
        {
            var m = new MeshData("ArenaLake");
            var rings = new List<float>();
            for (float r = 0f; r < 62f; r += r < 6.5f ? 0.3f : r < 24f ? 0.8f : 3f) rings.Add(r);
            rings.Add(62f);
            const int seg = 160;
            int Vtx(float x, float z)
            {
                float y = WaterLevel(s.Region, s.Radius, x, z);
                float d = y - Height(s.Region, s.Radius, x, z);
                float depth = Clamp01(d / 0.9f);
                float foam = Smooth(0.07f, 0f, Math.Abs(d)) * 0.8f;
                return m.AddVertex(new Vector3(x, y, z), Vector3.UnitY, new Vector4(depth, foam, 0f, 1f), new Vector2(x, z));
            }
            int center = Vtx(0f, 0f);
            int prev = -1;
            for (int i = 1; i < rings.Count; i++)
            {
                int first = m.VertexCount;
                for (int k = 0; k < seg; k++)
                {
                    float a = k * 2f * Pi / seg;
                    Vtx((float)Math.Cos(a) * rings[i], (float)Math.Sin(a) * rings[i]);
                }
                for (int k = 0; k < seg; k++)
                {
                    int k1 = (k + 1) % seg;
                    if (prev < 0) m.AddTri(SceneryMat.Water, center, first + k1, first + k);
                    else m.AddQuad(SceneryMat.Water, prev + k, prev + k1, first + k1, first + k);
                }
                prev = first;
            }
            return m;
        }

        // ------------------------------------------------------------------ công trình dựng bằng code

        private static readonly Vector4 StoneExtra = new Vector4(0.06f, 0f, 0f, 1f), WoodExtra = new Vector4(0.08f, 0f, 0.75f, 0f), BarkExtra = new Vector4(0.06f, 0f, 0.6f, 0.15f);

        private static PaintFn Stone(Vector4 c, int seed) => (p, n) =>
        {
            float v = Fbm(p.X * 5f + seed, p.Y * 5f + p.Z * 3f, 3, seed);
            Vector4 col = Pal.Mul(c, 0.8f + 0.35f * v);
            col = Pal.Lerp(col, Pal.Hex("#6E8642"), 0.5f * Smooth(0.6f, 0.8f, v) * Smooth(0.2f, 0.8f, n.Y));   // rêu trên mặt hướng lên
            return Pal.WithA(col, 0f);
        };

        private static PaintFn Wood(Vector4 c, int seed) => (p, n) =>
        {
            float v = Fbm(p.X * 2.5f + seed, p.Y * 9f + p.Z * 2.5f, 2, seed);
            return Pal.WithA(Pal.Mul(c, 0.85f + 0.25f * v), 0f);
        };

        /// <summary>Cột đá vuông (phế tích): chân + các khối thân + đầu cột; `broken` = ngọn gãy lệch, không đầu cột.</summary>
        private static void Pillar(MeshData m, Vector3 at, float height, float yaw, int seed, bool broken)
        {
            Vector4 c = Pal.Lerp(Pal.Hex("#B0AA9C"), Pal.Hex("#9A9486"), Rand(seed, 1, 301));
            float tilt = (Rand(seed, 2, 301) - 0.5f) * 6f;
            Shapes.RoundedBox(m, SceneryMat.Solid, Shapes.Place(at + new Vector3(0f, 0.12f, 0f), yaw), new Vector3(0.78f, 0.24f, 0.78f), Stone(Pal.Mul(c, 0.9f), seed), 0.04f, StoneExtra);
            int blocks = Math.Max(1, (int)(height / 0.55f));
            float y = 0.24f;
            for (int i = 0; i < blocks; i++)
            {
                float h = height / blocks;
                float w = 0.56f - 0.02f * i;
                float off = broken && i == blocks - 1 ? 0.08f : 0f;
                Matrix4x4 xf = Shapes.Place(at + new Vector3(off, y + h * 0.5f, off * 0.5f), yaw + (Rand(seed, 10 + i, 301) - 0.5f) * 8f, 1f, tilt * (i + 1) / blocks, 0f);
                Shapes.RoundedBox(m, SceneryMat.Solid, xf, new Vector3(w, h - 0.03f, w), Stone(c, seed + i), 0.05f, StoneExtra);
                y += h;
            }
            if (!broken)
                Shapes.RoundedBox(m, SceneryMat.Solid, Shapes.Place(at + new Vector3(0f, y + 0.1f, 0f), yaw, 1f, tilt, 0f), new Vector3(0.74f, 0.2f, 0.74f), Stone(Pal.Mul(c, 0.95f), seed + 50), 0.04f, StoneExtra);
        }

        /// <summary>Cổng đá: 2 cột + xà ngang hơi nghiêng.</summary>
        private static void Arch(MeshData m, Vector3 at, float yaw, int seed)
        {
            float rad = yaw * Pi / 180f;
            var right = new Vector3((float)Math.Cos(rad), 0f, -(float)Math.Sin(rad));
            Pillar(m, at - right * 1.25f, 2.3f, yaw, seed, false);
            Pillar(m, at + right * 1.25f, 2.3f, yaw, seed + 7, false);
            Matrix4x4 xf = Matrix4x4.CreateRotationZ(0.05f) * Matrix4x4.CreateRotationY(rad) * Matrix4x4.CreateTranslation(at + new Vector3(0f, 2.85f, 0f));
            Shapes.RoundedBox(m, SceneryMat.Solid, xf, new Vector3(3.4f, 0.36f, 0.7f), Stone(Pal.Hex("#A8A294"), seed + 20), 0.05f, StoneExtra);
        }

        /// <summary>Cột đá đổ nằm trên cỏ (3 khúc rời).</summary>
        private static void FallenPillar(MeshData m, Vector3 at, float yaw, int seed)
        {
            float rad = yaw * Pi / 180f;
            var dir = new Vector3((float)Math.Cos(rad), 0f, -(float)Math.Sin(rad));
            Vector4 c = Pal.Hex("#A39D8F");
            for (int i = 0; i < 3; i++)
            {
                Vector3 p = at + dir * (i * 0.62f) + new Vector3(0f, 0.22f, 0f);
                Matrix4x4 xf = Matrix4x4.CreateRotationY(rad + (Rand(seed, i, 303) - 0.5f) * 0.3f) * Matrix4x4.CreateTranslation(p);
                Shapes.RoundedBox(m, SceneryMat.Solid, xf, new Vector3(0.56f, 0.5f, 0.5f), Stone(c, seed + i), 0.06f, StoneExtra);
            }
        }

        /// <summary>2 khúc cột đá đổ nằm sát nhau (vật cản thấp trong bãi, gọn trong vòng bán kính ~0,55 m).</summary>
        private static void FallenDrums(MeshData m, Vector3 at, float yaw, int seed)
        {
            float rad = yaw * Pi / 180f;
            var dir = new Vector3((float)Math.Cos(rad), 0f, -(float)Math.Sin(rad));
            Vector4 c = Pal.Hex("#A39D8F");
            for (int i = 0; i < 2; i++)
            {
                Vector3 p = at + dir * ((i - 0.5f) * 0.5f) + new Vector3(0f, 0.2f - 0.03f * i, 0f);
                Matrix4x4 xf = Matrix4x4.CreateRotationZ((Rand(seed, i + 5, 303) - 0.5f) * 0.12f) * Matrix4x4.CreateRotationY(rad + (Rand(seed, i, 303) - 0.5f) * 0.35f) * Matrix4x4.CreateTranslation(p);
                Shapes.RoundedBox(m, SceneryMat.Solid, xf, new Vector3(0.48f, 0.46f - 0.06f * i, 0.5f), Stone(c, seed + i), 0.07f, StoneExtra);
            }
            Matrix4x4 chip = Shapes.Place(at + dir * 0.62f + new Vector3(0.1f, 0.06f, 0.2f), yaw + 30f, 1f, 8f, 5f);   // mảnh vụn
            Shapes.RoundedBox(m, SceneryMat.Solid, chip, new Vector3(0.2f, 0.12f, 0.16f), Stone(c, seed + 9), 0.03f, StoneExtra);
        }

        /// <summary>Gốc cây cụt thấp (vật cản trong bãi): thân ngắn + rễ loe ra sát đất.</summary>
        private static void Stump(MeshData m, Vector3 at, float radius, int seed)
        {
            Vector4 bark = Pal.Hex("#5B4636");
            Log(m, new[] { at + new Vector3(0f, -0.1f, 0f), at + new Vector3(0f, 0.25f, 0f), at + new Vector3(0.03f, 0.48f, 0f) },
                new[] { radius * 1.08f, radius * 0.96f, radius * 0.9f }, bark, seed, 14);
            for (int i = 0; i < 4; i++)
            {
                float a = (i + Rand(seed, i, 307) * 0.6f) * Pi / 2f;
                var d = new Vector3((float)Math.Cos(a), 0f, (float)Math.Sin(a));
                Log(m, new[] { at + d * (radius * 0.6f) + new Vector3(0f, 0.18f, 0f), at + d * (radius * 1.05f) + new Vector3(0f, 0.06f, 0f), at + d * (radius * 1.3f) + new Vector3(0f, -0.03f, 0f) },
                    new[] { 0.12f, 0.08f, 0.03f }, bark, seed + 10 + i, 7, false);
            }
        }

        /// <summary>Thân gỗ tròn (khúc gỗ đổ, rễ, cọc) theo đường `path`.</summary>
        private static void Log(MeshData m, IReadOnlyList<Vector3> path, IReadOnlyList<float> radii, Vector4 bark, int seed, int sides = 12, bool caps = true, float moss = 0f)
        {
            Shapes.Tube(m, SceneryMat.Solid, path, radii, sides, (p, n) =>
            {
                float ring = (float)Math.Sin(p.X * 2f * Pi * 5f + Fbm(p.Y * 30f, seed, 2, seed) * 6f);
                Vector4 c = Pal.Mul(bark, 0.82f + 0.12f * ring + 0.12f * Fbm(p.X * 8f, p.Y * 40f, 2, seed + 1));
                if (moss <= 0f || p.Z > 0.5f) return Pal.WithA(p.Z > 0.5f && moss > 0f ? Pal.Hex("#A98A5E") : c, 0f);   // khúc gỗ đổ: lõi gỗ sáng ở đầu gãy
                float v = Fbm((float)Math.Cos(p.X * 2f * Pi) * 1.4f + 7f, p.Y * 16f, 3, seed + 2);
                c = Pal.Mul(c, Lerp(0.55f, 1f, Smooth(-0.95f, 0.1f, n.Y)));   // bụng gỗ sát đất tối
                return Pal.WithA(Pal.Lerp(c, Pal.Lerp(Pal.Hex("#3F5224"), Pal.Hex("#66773A"), Smooth(0.3f, 0.7f, v)), moss * Smooth(0.25f, 0.85f, n.Y + (v - 0.5f) * 2f)), 0f);
            }, caps, caps, 0f, 0f, BarkExtra, moss > 0f ? (u, v) => 1f + 0.05f * (float)Math.Cos(u * 6f * Pi + v * 7f) + 0.16f * (Fbm((float)Math.Cos(u * 2f * Pi) * 1.1f + 3f, v * 9f + (float)Math.Sin(u * 2f * Pi) * 1.1f, 2, seed + 4) - 0.5f) : (Func<float, float, float>)null);
        }

        /// <summary>Cầu ván / sàn gỗ từ `a` tới `b` (x, z) ở độ cao `y`, rộng `w`, cọc chống xuống đáy `floorY`; `gaps` = tỉ lệ ván gãy.</summary>
        private static void Boardwalk(MeshData m, Vector2 a, Vector2 b, float y, float w, int seed, float floorY, float gaps)
        {
            Vector2 d = b - a;
            float len = d.Length();
            float yawRad = (float)Math.Atan2(-d.Y, d.X);
            var dir = new Vector3(d.X, 0f, d.Y) / Math.Max(1e-4f, len);
            var side = new Vector3(-dir.Z, 0f, dir.X);
            var a3 = new Vector3(a.X, y, a.Y);
            int planks = (int)(len / 0.3f);
            for (int i = 0; i < planks; i++)
            {
                if (Rand(seed, i, 305) < gaps) continue;
                Vector3 p = a3 + dir * ((i + 0.5f) * len / planks);
                p.Y = y + (Rand(seed, i + 100, 305) - 0.5f) * 0.03f;
                Vector4 c = Pal.Vary(StructureGen.WoodRail, Rand(seed, i + 200, 305) - 0.5f, 0.04f, 0.12f);
                Matrix4x4 xf = Matrix4x4.CreateRotationY(yawRad + Pi / 2f + (Rand(seed, i + 300, 305) - 0.5f) * 0.08f) * Matrix4x4.CreateTranslation(p);
                Shapes.RoundedBox(m, SceneryMat.Solid, xf, new Vector3(w * (0.92f + 0.1f * Rand(seed, i + 400, 305)), 0.06f, 0.26f), Wood(c, seed + i), 0.012f, WoodExtra);
            }
            foreach (float sgn in new[] { -1f, 1f })   // 2 dầm dọc
            {
                Matrix4x4 xf = Matrix4x4.CreateRotationY(yawRad) * Matrix4x4.CreateTranslation(a3 + dir * (len * 0.5f) + side * (sgn * w * 0.38f) + new Vector3(0f, -0.07f, 0f));
                Shapes.RoundedBox(m, SceneryMat.Solid, xf, new Vector3(len, 0.09f, 0.1f), Wood(StructureGen.WoodPost, seed + 9), 0.015f, WoodExtra);
            }
            int posts = Math.Max(2, (int)(len / 1.6f) + 1);
            for (int i = 0; i < posts; i++)
                foreach (float sgn in new[] { -1f, 1f })
                {
                    Vector3 p = a3 + dir * (i * len / (posts - 1)) + side * (sgn * w * 0.45f);
                    Log(m, new[] { new Vector3(p.X, floorY - 0.1f, p.Z), new Vector3(p.X, y + 0.12f, p.Z) }, new[] { 0.07f, 0.065f }, StructureGen.WoodPost, seed + i * 3 + (int)sgn, 7);
                }
        }

        // ------------------------------------------------------------------ bố trí món

        private sealed class Builder
        {
            private readonly ArenaScene _s;
            private readonly float _r;
            private readonly SceneryRng _rnd;
            private readonly HuntArena _a;
            private readonly List<KeyValuePair<Vector2, float>> _blocked = new List<KeyValuePair<Vector2, float>>();
            private int _seed;

            public Builder(ArenaScene s)
            {
                _s = s;
                _r = s.Radius;
                _rnd = new SceneryRng(4100 + s.Region * 97);
                _a = WalkArea(s.Region, s.Radius);
                _seed = 5000 + s.Region * 1000;
            }

            /// <summary>Phía trước bãi (giữa camera và bãi): chỉ món thấp.</summary>
            private bool Front(Vector2 q) => q.Y < -_r * 0.2f;

            /// <summary>Ngoài khung hình (sau lưng camera).</summary>
            private bool Hidden(Vector2 q) => q.Y < -_r - 3f && Math.Abs(q.X) < _r + 10f;

            private bool Clear(Vector2 q, float rad)
            {
                foreach (KeyValuePair<Vector2, float> b in _blocked)
                    if (Vector2.Distance(q, b.Key) < b.Value + rad) return false;
                return true;
            }

            /// <summary>Chỗ trống: `inside` = món sát đất đặt trong bãi; còn lại phải ra ngoài vùng chơi (Hồ Sương: trên cồn / nước nông).</summary>
            private bool Free(Vector2 q, float rad, bool inside = false)
            {
                if (inside) { if (!_a.Inside(q.X, q.Y, 0.2f)) return false; }
                else if (_a.Inside(q.X, q.Y, -(0.35f + rad))) return false;
                if (_s.Region == 2 && !inside && !Shallow(q)) return false;
                return Clear(q, rad);
            }

            private bool OnLand(Vector2 q) => _s.HeightAt(q.X, q.Y) > LakeWater + 0.05f;
            private bool Shallow(Vector2 q) => _s.HeightAt(q.X, q.Y) > LakeWater - 0.35f;

            private Vector3 G(Vector2 q, float dy = 0f) => new Vector3(q.X, _s.HeightAt(q.X, q.Y) + dy, q.Y);

            private void Block(Vector2 q, float rad) => _blocked.Add(new KeyValuePair<Vector2, float>(q, rad));

            private void Add(SceneryItem it, float block)
            {
                _s.Items.Add(it);
                if (block > 0f) Block(new Vector2(it.Pos.X, it.Pos.Z), block);
            }

            /// <summary>Điểm ngẫu nhiên trong vành [r0, r1], góc a0..a1 (rad, 0 = +X, π/2 = phía sau).</summary>
            private Vector2 Ring(float r0, float r1, float a0 = 0f, float a1 = 2f * Pi)
            {
                float a = _rnd.Range(a0, a1), d = (float)Math.Sqrt(_rnd.Range(r0 * r0, r1 * r1));
                return new Vector2((float)Math.Cos(a) * d, (float)Math.Sin(a) * d);
            }

            /// <summary>Điểm quanh mép cảnh (không tròn): mép + [d0, d1].</summary>
            private Vector2 Rim(float d0, float d1, float a0 = 0f, float a1 = 2f * Pi)
            {
                float a = _rnd.Range(a0, a1);
                var dir = new Vector2((float)Math.Cos(a), (float)Math.Sin(a));
                return dir * (EdgeAt(_s.Region, _r, dir.X, dir.Y) + _rnd.Range(d0, d1));
            }

            private Vector4? Wood => _s.Region == 1 ? DeepWood : (Vector4?)null;

            private void Tree(Vector2 q, string slot, TreeKind kind, float scale, float block = 1.3f) =>
                Add(new SceneryItem { Kind = PropKind.Tree, Slot = slot, Seed = _seed++, Pos = G(q, -0.05f), Scale = scale, Tree = kind, Yaw = _rnd.Range(0f, 360f), Tint = Wood }, block);

            private void Trees(int count, float d0, float d1, Func<SceneryRng, (string slot, TreeKind kind)> pick, float s0, float s1, Func<Vector2, bool> ok = null)
            {
                for (int tries = 0, n = 0; tries < 900 && n < count; tries++)
                {
                    Vector2 q = Rim(d0, d1);
                    if (q.Y < -1.2f || Hidden(q) || !Free(q, 1.3f) || (ok != null && !ok(q))) continue;
                    (string slot, TreeKind kind) = pick(_rnd);
                    Tree(q, slot, kind, _rnd.Range(s0, s1));
                    n++;
                }
            }

            private void FarTrees(int count, float pineChance)
            {
                for (int tries = 0, n = 0; tries < 8000 && n < count; tries++)
                {
                    Vector2 q = Ring(_r + 9f, 56f, -0.35f, Pi + 0.35f);
                    if (Hidden(q) || q.Y < -6f) continue;
                    if (_s.Region == 2 && !OnLand(q)) continue;
                    float forest = Fbm(q.X * 0.06f, q.Y * 0.06f, 2, 313 + _s.Region);
                    if (_rnd.Next() > 0.25f + Smooth(0.35f, 0.6f, forest) * 0.75f) continue;
                    if (!Free(q, 1.1f)) continue;
                    TreeKind k = _rnd.Chance(pineChance) ? TreeKind.Pine : TreeKind.Oak;
                    Add(new SceneryItem
                    {
                        Kind = PropKind.FarTree, Slot = k == TreeKind.Pine ? "FarTree_Pine" : "FarTree_Broadleaf", Seed = 700 + (_seed++ % 400),
                        Pos = G(q, -0.1f), Scale = _rnd.Range(1.1f, 1.8f), Tree = k, Yaw = _rnd.Range(0f, 360f), Tint = Wood,
                    }, 1.1f);
                    n++;
                }
            }

            private void Bush(Vector2 q, float rad, bool flower) =>
                Add(new SceneryItem
                {
                    Kind = PropKind.Bush, Slot = flower ? "Bush_Flower" : "Bush_Round", Seed = _seed++, Pos = G(q, -0.04f), Scale = rad, Inside = true,
                    Tint = flower ? Hydrangea[_rnd.Int(Hydrangea.Length)] : (Vector4?)null, Yaw = _rnd.Range(0f, 360f),
                }, rad);

            private void Bushes(int count, float d0, float d1, float flowerChance, float rad0 = 0.45f, float rad1 = 0.85f, Func<Vector2, bool> ok = null)
            {
                for (int tries = 0, n = 0; tries < 900 && n < count; tries++)
                {
                    Vector2 q = Rim(d0, d1);
                    float rad = _rnd.Range(rad0, rad1);
                    if (Front(q))   // phía trước: chỉ bụi thấp ở 2 góc khung hình, không chắn giữa bãi
                    {
                        if (Math.Abs(q.X) < _r * 0.6f) continue;
                        rad = Math.Min(rad, 0.5f);
                    }
                    if (Hidden(q) || !Free(q, rad) || (ok != null && !ok(q))) continue;
                    Bush(q, rad, _rnd.Chance(flowerChance));
                    n++;
                }
            }

            private void Rock(Vector2 q, float sz, float wet, float moss, float sink = 0.22f)
            {
                var size = new Vector3(sz, sz * _rnd.Range(0.45f, 0.7f), sz * _rnd.Range(0.7f, 1f));
                string slot = sz < 0.35f ? "Rock_Small" : sz < 0.75f ? "Rock_Medium" : "Rock_Large";
                Add(new SceneryItem
                {
                    Kind = PropKind.Rock, Slot = slot, Seed = _seed++, Pos = G(q, -size.Y * sink), Yaw = _rnd.Range(0f, 360f), Size = size,
                    Scale = 1f, Inside = true, Wet = wet, Moss = moss, Faceted = _rnd.Chance(0.6f),
                }, sz * 0.5f);
            }

            private void Rocks(int count, float d0, float d1, float s0, float s1, float wet, float moss)
            {
                for (int tries = 0, n = 0; tries < 900 && n < count; tries++)
                {
                    Vector2 q = Rim(d0, d1);
                    float sz = _rnd.Range(s0, s1);
                    if (Front(q)) sz = Math.Min(sz, 0.42f);   // phía trước: đá thấp
                    if (Hidden(q) || !Free(q, sz * 0.5f)) continue;
                    Rock(q, sz, wet, moss);
                    n++;
                }
            }

            private void FlowerPatch(Vector2 c, FlowerKind k, int count, float spread, bool inside)
            {
                for (int i = 0; i < count; i++)
                {
                    Vector2 q = c + new Vector2(_rnd.Range(-spread, spread), _rnd.Range(-spread * 0.7f, spread * 0.7f));
                    if (!Free(q, 0.06f, inside)) continue;
                    Add(new SceneryItem { Kind = PropKind.Flower, Slot = "Flower_" + k, Seed = _seed++, Pos = G(q, -0.01f), Flower = k, Scale = _rnd.Range(0.85f, 1.2f), Yaw = _rnd.Range(0f, 360f) }, 0.07f);
                }
            }

            private void Shroom(Vector3 at, float scale, float block) =>
                Add(new SceneryItem
                {
                    Kind = PropKind.Mushroom, Slot = scale >= MushroomGen.LargeFrom ? LargeMushroom : "Plant_Mushroom", Seed = _seed++, Pos = at,
                    Yaw = _rnd.Range(0f, 360f), Scale = scale, Inside = true,
                }, block);

            private void Mushroom(Vector2 q, float scale, bool inside)
            {
                float rad = 0.05f * scale;
                if (!Free(q, rad, inside)) return;
                Shroom(G(q, -0.005f), scale, rad);
            }

            private void Reeds(Vector2 q, float scale)
            {
                if (Front(q) || Hidden(q) || !Free(q, 0.3f)) return;
                Add(new SceneryItem { Kind = PropKind.Reeds, Slot = "Plant_Reeds", Seed = _seed++, Pos = G(q, -0.02f), Yaw = _rnd.Range(0f, 360f), Scale = scale, Inside = true }, 0.3f);
            }

            /// <summary>Khóm cây thấp quanh bãi (hoa đồng nội, dương xỉ, lá rụng...): cùng khóm với vườn và đường dạo.</summary>
            private bool Clump(ClumpKind kind, Vector2 q, float scale)
            {
                bool flat = kind == ClumpKind.Leaves;
                if (Hidden(q) || !Free(q, flat ? 0.05f : 0.2f * scale, flat && _a.Inside(q.X, q.Y, 0.2f)) || (_s.Region == 2 && !OnLand(q))) return false;
                Add(new SceneryItem
                {
                    Kind = PropKind.Clump, Slot = "Clump_" + kind, Seed = 6000 + (int)kind * 100 + _rnd.Int(16), Pos = G(q, flat ? 0.01f : -0.015f), Clump = kind,
                    Yaw = _rnd.Range(0f, 360f), Scale = scale, Inside = true,
                }, flat ? 0f : 0.2f * scale);
                return true;
            }

            private void Fence(Vector3 a, Vector3 b, int seed)
            {
                Add(new SceneryItem { Kind = PropKind.FencePost, Slot = "Fence_Post", Seed = seed, Pos = a, Inside = true }, 0f);
                Add(new SceneryItem { Kind = PropKind.FenceRails, Slot = "Fence_Rails", Seed = seed, Pos = a, End = b, Inside = true }, 0f);
            }

            private void Step(Vector2 q, float y, float scale) =>
                Add(new SceneryItem { Kind = PropKind.SteppingStone, Slot = "Stone_Step", Seed = _seed++, Pos = new Vector3(q.X, y, q.Y), Yaw = _rnd.Range(0f, 360f), Scale = scale }, scale * 0.6f);

            /// <summary>Rễ cây xoắn từ mép cảnh hướng `dir` vào trong `reach` m, lún nửa vào đất, có nhánh con.</summary>
            private void Root(MeshData m, Vector2 dir, float reach, float r0, int seed, bool branch)
            {
                var side = new Vector2(-dir.Y, dir.X);
                float start = EdgeAt(_s.Region, _r, dir.X, dir.Y) + 1.2f;
                var path = new List<Vector3>();
                var rad = new List<float>();
                const int n = 10;
                for (int i = 0; i <= n; i++)
                {
                    float t = i / (float)n;
                    float wig = (Fbm(t * 3f, seed, 2, seed) - 0.5f) * 1.6f;
                    Vector2 q = dir * Lerp(start, _a.EdgeAt(dir.X, dir.Y) - reach, t) + side * wig;
                    float rr = Lerp(r0, 0.03f, t * t * 0.4f + t * 0.6f);
                    path.Add(new Vector3(q.X, _s.HeightAt(q.X, q.Y) + rr * 0.25f, q.Y));
                    rad.Add(rr);
                }
                Log(m, path, rad, Pal.Hex("#4E3E30"), seed, 8, false);
                if (!branch) return;
                for (int b = 0; b < 2; b++)
                {
                    int at = 3 + b * 3;
                    Vector3 p = path[at];
                    float sgn = b == 0 ? 1f : -1f;
                    var bd = Vector2.Normalize(-dir * 0.6f + side * sgn);
                    var bp = new List<Vector3>();
                    var br = new List<float>();
                    for (int i = 0; i <= 5; i++)
                    {
                        float t = i / 5f;
                        Vector2 q = new Vector2(p.X, p.Z) + bd * (t * _rnd.Range(0.9f, 1.4f)) + dir * (-0.3f * t * t);
                        float rr = Lerp(rad[at] * 0.6f, 0.02f, t);
                        bp.Add(new Vector3(q.X, _s.HeightAt(q.X, q.Y) + rr * 0.25f, q.Y));
                        br.Add(rr);
                    }
                    Log(m, bp, br, Pal.Hex("#4E3E30"), seed + 7 + b, 6, false);
                }
            }

            /// <summary>
            /// Dải đất trước bãi (giữa camera và bãi, vẫn trong khung hình) để cận cảnh không trống: món thấp `low` rải theo cụm,
            /// đá thấp và bụi thấp ở 2 góc (không chắn giữa bãi).
            /// </summary>
            private void Foreground(Action<Vector2> low, float moss, bool flowerBush)
            {
                for (int i = 0; i < 26; i++)
                {
                    var q = new Vector2(_rnd.Range(-_r - 6f, _r + 6f), _rnd.Range(-_r - 3f, -_r * 0.2f));
                    if (_a.Inside(q.X, q.Y, -0.6f)) continue;
                    low(q);
                }
                for (int i = 0; i < 10; i++)
                {
                    var q = new Vector2(_rnd.Range(-_r - 6f, _r + 6f), _rnd.Range(-_r - 3f, -_r * 0.3f));
                    float sz = _rnd.Range(0.22f, 0.42f);
                    if (Free(q, sz * 0.5f)) Rock(q, sz, _s.Region == 2 ? 0.9f : 0f, moss);
                }
                for (int i = 0; i < 6; i++)
                {
                    float side = i % 2 == 0 ? -1f : 1f;
                    var q = new Vector2(side * _rnd.Range(_r * 0.75f, _r + 5f), _rnd.Range(-_r - 2.5f, -_r * 0.3f));
                    float rad = _rnd.Range(0.35f, 0.5f);
                    if (Free(q, rad)) Bush(q, rad, flowerBush && _rnd.Chance(0.5f));
                }
            }

            /// <summary>
            /// Đặt món chắn đúng chỗ vật cản của trận (<see cref="HuntArena.Obstacles"/>): đá lớn + vài đá nhỏ, 2 khúc cột đổ, cụm nấm vừa,
            /// gốc cây cụt. Gọi trước mọi món khác trong bãi để hoa / nấm nhỏ / lá súng không mọc đè lên.
            /// </summary>
            private void Obstacles(float wet, float moss)
            {
                MeshData st = _s.Structures;
                int i = 0;
                foreach (ArenaObstacle o in _a.Obstacles)
                {
                    var q = new Vector2(o.X, o.Y);
                    bool front = Front(q);
                    switch (o.Kind)
                    {
                        case ArenaObstacleKind.Rock:
                        {
                            Rock(q, o.Radius * 2.05f, wet, moss, front ? 0.38f : 0.2f);
                            for (int k = 0; k < 2; k++)   // vài đá nhỏ dựa chân tảng lớn (vẫn trong vòng chặn)
                            {
                                float a = _rnd.Range(0f, 2f * Pi);
                                Rock(q + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * o.Radius * 0.78f, o.Radius * _rnd.Range(0.45f, 0.6f), wet, moss);
                            }
                            break;
                        }
                        case ArenaObstacleKind.Pillar:
                            FallenDrums(st, G(q, -0.04f), _rnd.Range(-30f, 30f), 81 + i);
                            break;
                        case ArenaObstacleKind.Mushroom:
                        {
                            Shroom(G(q, -0.01f), o.Radius * 18f, 0f);
                            for (int k = 0; k < 3; k++)
                            {
                                float a = k * 2.1f + _rnd.Range(-0.3f, 0.3f);
                                Vector2 p = q + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * o.Radius * 0.7f;
                                Shroom(G(p, -0.01f), _rnd.Range(3.5f, 5.5f), 0f);
                            }
                            break;
                        }
                        case ArenaObstacleKind.Stump:
                        {
                            Stump(st, G(q, 0f), o.Radius * 0.85f, 141 + i);
                            for (int k = 0; k < 2; k++)
                                Shroom(G(q, 0.47f) + new Vector3(_rnd.Range(-0.15f, 0.15f), 0f, _rnd.Range(-0.15f, 0.15f)), _rnd.Range(1.6f, 2.4f), 0f);
                            break;
                        }
                    }
                    Block(q, o.Radius + 0.25f);
                    i++;
                }
            }

            // ------------------------------------------------------------------ chương 1: đỉnh đồi

            /// <summary>
            /// Đồi Cỏ Gió: bãi là đỉnh đồi phủ hoa dại, lối mòn đá kê băng ngang (quái theo lối vào 2 bên), sau lưng là mép vực nhìn xuống
            /// thung lũng. Mép vực: phế tích (cổng đá, cột gãy, cột đổ), rào gỗ cũ gãy đoạn; sồi lớn bên trái, táo bên phải.
            /// </summary>
            public void Hilltop()
            {
                MeshData st = _s.Structures;
                Obstacles(0f, 0.35f);
                var arch = new Vector2(2.6f, _r + 2.6f);   // cổng đá ở mép vực phía sau, lệch phải (không chắn giữa)
                Arch(st, G(arch, -0.05f), -12f, 31);
                Block(arch, 2.2f);
                var pillars = new[] { new Vector2(-4.2f, _r + 1.8f), new Vector2(-6.8f, _r - 0.4f), new Vector2(7.6f, _r - 1.2f), new Vector2(-1.4f, _r + 3.2f), new Vector2(6.0f, _r + 2.0f) };
                float[] hs = { 1.7f, 1.1f, 1.4f, 0.8f, 2.0f };
                for (int i = 0; i < pillars.Length; i++)
                {
                    Vector2 q = pillars[i];
                    if (q.Length() < _r + 0.9f) q *= (_r + 0.9f) / q.Length();
                    Pillar(st, G(q, -0.06f), hs[i], _rnd.Range(0f, 90f), 40 + i, true);
                    Block(q, 0.7f);
                }
                var fallen = new Vector2(-8.4f, 3.4f);
                FallenPillar(st, G(fallen, -0.05f), 25f, 61);
                Block(fallen + new Vector2(0.6f, -0.3f), 1.2f);
                for (int i = 0; i < 5; i++)   // rào gỗ cũ dọc mép vực (gãy 1 đoạn)
                {
                    if (i == 2) continue;
                    float x0 = -7.5f + i * 1.9f, x1 = x0 + 1.9f;
                    var a = new Vector2(x0, _r + 3.6f + 0.25f * (float)Math.Sin(x0));
                    var b = new Vector2(x1, _r + 3.6f + 0.25f * (float)Math.Sin(x1));
                    if (Vector2.Distance(a, arch) < 2.2f || Vector2.Distance(b, arch) < 2.2f) continue;
                    Fence(G(a), G(b), 70 + i);
                }
                Tree(new Vector2(-9.5f, 1.2f), "Tree_Oak", TreeKind.Oak, 1.6f, 2.4f);
                Tree(new Vector2(10.5f, 3.8f), "Tree_Apple", TreeKind.Apple, 1.15f);
                Trees(7, 2.5f, 8f, rnd =>
                {
                    float p = rnd.Next();
                    return p < 0.35f ? ("Tree_Oak", TreeKind.Oak) : p < 0.6f ? ("Tree_Cherry", TreeKind.Cherry) : p < 0.8f ? ("Tree_Apple", TreeKind.Apple) : ("Tree_Pine", TreeKind.Pine);
                }, 0.9f, 1.25f, q => q.Y < _r + 2.2f);   // không mọc ở sườn vực
                Bushes(16, 0.2f, 3.5f, 0.4f, 0.45f, 0.85f, q => q.Y < _r + 3f);
                Rocks(12, 0.1f, 5f, 0.25f, 0.8f, 0f, 0.4f);
                for (float x = -_a.MaxEdge + 0.6f; x < _a.MaxEdge - 0.5f; x += _rnd.Range(1.4f, 2.4f))   // đá kê trên lối mòn
                {
                    var q = new Vector2(x, PathZ(x) + _rnd.Range(-0.3f, 0.3f));
                    float sc = _rnd.Range(0.32f, 0.45f);
                    if (Free(q, sc * 0.6f, true)) Step(q, -0.025f, sc);
                }
                var kinds = new[] { FlowerKind.Daisy, FlowerKind.Poppy, FlowerKind.Buttercup, FlowerKind.Bluebell, FlowerKind.Lavender };
                for (int p = 0; p < 60; p++)   // thảm hoa dại phủ cả trong bãi (sát đất), chừa lối mòn
                {
                    Vector2 c = Ring(0.8f, _a.MaxEdge - 0.4f);
                    if (Math.Abs(c.Y - PathZ(c.X)) < 1f) continue;
                    FlowerPatch(c, kinds[_rnd.Int(kinds.Length)], 9, 0.6f, true);
                }
                for (int p = 0; p < 70; p++)
                {
                    Vector2 c = Rim(-0.4f, 6f);
                    if (Hidden(c) || c.Y > _r + 2.6f) continue;
                    FlowerPatch(c, kinds[_rnd.Int(kinds.Length)], 9, 0.8f, false);
                }
                for (int tries = 0, k = 0; tries < 700 && k < 74; tries++)   // khóm hoa đồng nội / cỏ hoa tím mọc thành dải quanh mép bãi
                {
                    Vector2 c = Rim(0.3f, 5.5f);
                    if (c.Y > _r + 3.2f || Math.Abs(c.Y - PathZ(c.X)) < 1.1f || Fbm(c.X * 0.3f, c.Y * 0.3f, 2, 317) < 0.46f) continue;
                    if (Clump(_rnd.Chance(0.6f) ? ClumpKind.Meadow : _rnd.Chance(0.55f) ? ClumpKind.Wild : ClumpKind.Lavender, c, _rnd.Range(0.85f, 1.25f))) k++;
                }
                Foreground(q => { FlowerPatch(q, kinds[_rnd.Int(kinds.Length)], 10, 0.8f, false); }, 0.35f, true);
                FarTrees(150, 0.4f);
            }

            // ------------------------------------------------------------------ chương 2: dưới tán nấm

            /// <summary>
            /// Rừng Nấm: hõm đất rêu dưới tán nấm khổng lồ (thân ở mép, mũ vươn che trên bãi), rễ cây bò ngang nền, cụm nấm nhỏ giữa bãi,
            /// khúc gỗ đổ khổng lồ vắt phía sau có nấm mọc trên lưng; cây rừng tối + thông sẫm quanh hõm.
            /// </summary>
            public void MushroomHollow()
            {
                MeshData st = _s.Structures;
                Obstacles(0.15f, 1f);
                var logPath = new List<Vector3>();
                var logR = new List<float>();
                const int logN = 40;
                for (int i = 0; i <= logN; i++)
                {
                    float t = i / (float)logN, x = Lerp(-12f, 11f, t), z = _r + 3.4f + 1.2f * (float)Math.Sin(t * 3.1f) + t * 1.5f;
                    float ground = Height(1, _r, x, z);
                    logPath.Add(new Vector3(x, Math.Max(ground + 0.6f, 0.75f + 0.5f * (float)Math.Sin(t * Pi)), z));
                    logR.Add(0.85f - 0.25f * t);
                }
                Log(st, logPath, logR, Pal.Hex("#5B4636"), 11, 20, true, 0.95f);
                for (int i = 0; i <= logN; i += 4)
                {
                    Block(new Vector2(logPath[i].X, logPath[i].Z), logR[i] + 0.3f);
                    if (i == 0 || i == logN || !_rnd.Chance(0.75f)) continue;
                    Vector3 top = logPath[i] + new Vector3(_rnd.Range(-0.2f, 0.2f), logR[i] * 0.9f, _rnd.Range(-0.2f, 0.2f));
                    Shroom(top, _rnd.Range(3f, 7f), 0f);
                }
                for (int k = 0; k < 6; k++)   // rễ cây xoắn bò sát nền từ mép (2 bên + phía sau) vào bãi, lún nửa vào đất
                {
                    float a = Lerp(-0.25f, Pi + 0.25f, k / 5f) + _rnd.Range(-0.15f, 0.15f);
                    Root(st, new Vector2((float)Math.Cos(a), (float)Math.Sin(a)), _rnd.Range(1.2f, 2.2f), 0.16f, 120 + k, true);
                }
                for (int tries = 0, giants = 0; tries < 400 && giants < 7; tries++)   // nấm khổng lồ ở mép, mũ vươn trên bãi
                {
                    Vector2 q = Rim(0.1f, 1.4f, -0.3f, Pi + 0.3f);
                    if (q.Y < -1f || !Free(q, 0.9f)) continue;
                    Shroom(G(q, -0.02f), _rnd.Range(30f, 42f), 1.4f);
                    giants++;
                }
                for (int tries = 0, n = 0; tries < 400 && n < 12; tries++)   // nấm vừa quanh mép (phía trước: thấp)
                {
                    Vector2 q = Rim(-0.2f, 3f);
                    if (Hidden(q)) continue;
                    float sc = Front(q) ? _rnd.Range(3f, 4f) : _rnd.Range(8f, 16f);
                    if (!Free(q, 0.05f * sc)) continue;
                    Mushroom(q, sc, false);
                    n++;
                }
                for (int c = 0; c < 16; c++)   // cụm nấm nhỏ mọc giữa bãi
                {
                    Vector2 center = Ring(0.6f, _a.MaxEdge - 0.5f);
                    int k = _rnd.Int(4) + 2;
                    for (int i = 0; i < k; i++) Mushroom(center + new Vector2(_rnd.Range(-0.3f, 0.3f), _rnd.Range(-0.25f, 0.25f)), _rnd.Range(1.2f, 2.4f), true);
                }
                for (int i = 0; i < 26; i++) Clump(ClumpKind.Leaves, Ring(0.5f, _a.MaxEdge + 2.5f), _rnd.Range(0.9f, 1.5f));   // lá rụng nằm bẹp trên rêu
                for (int tries = 0, k = 0; tries < 500 && k < 46; tries++)   // dương xỉ + ngọc trâm quanh mép, dưới tán nấm
                    if (Clump(_rnd.Chance(0.8f) ? ClumpKind.Fern : ClumpKind.Hosta, Rim(0.1f, 5f), _rnd.Range(1f, 1.7f))) k++;
                Trees(9, 2.5f, 9f, rnd => rnd.Chance(0.6f) ? ("Tree_Oak", TreeKind.Oak) : ("Tree_Pine", TreeKind.Pine), 0.95f, 1.35f);
                Rocks(14, 0f, 6f, 0.35f, 1.0f, 0.15f, 1f);
                Bushes(10, 0.6f, 5f, 0f, 0.5f, 0.9f);
                Foreground(q =>
                {
                    int k = _rnd.Int(3) + 2;
                    for (int i = 0; i < k; i++) Mushroom(q + new Vector2(_rnd.Range(-0.35f, 0.35f), _rnd.Range(-0.3f, 0.3f)), _rnd.Range(1.4f, 3.2f), false);
                }, 1f, false);
                FarTrees(140, 0.6f);
            }

            // ------------------------------------------------------------------ chương 3: giữa hồ

            /// <summary>
            /// Hồ Sương: bãi cát ngập nước cạn giữa hồ (bé lội), lá súng + đá kê trong bãi, cồn đất có liễu / lau / đá ướt quanh bãi,
            /// cầu ván nối mép bãi với cồn sau và cồn phải, bến gỗ đổ bên trái, bờ xa có liễu + rừng.
            /// </summary>
            public void Lake()
            {
                MeshData st = _s.Structures;
                Obstacles(0.9f, 0.3f);
                Vector3 back = Islands[2], right = Islands[3];
                var walks = new[]
                {
                    (new Vector2(-2.4f, _r + 0.6f), new Vector2(back.X + 0.2f, back.Y - back.Z * 0.8f), LakeWater + 0.22f, 1.1f, 0.08f),
                    (new Vector2(back.X + back.Z * 0.6f, back.Y + 0.3f), new Vector2(right.X - right.Z * 0.8f, right.Y - 0.2f), LakeWater + 0.25f, 1.0f, 0.15f),
                    (new Vector2(-_r - 0.6f, -1.6f), new Vector2(-_r - 4.2f, -2.4f), LakeWater + 0.2f, 1.0f, 0.25f),   // bến đổ bên trái
                };
                for (int i = 0; i < walks.Length; i++)
                {
                    var w = walks[i];
                    Boardwalk(st, w.Item1, w.Item2, w.Item3, w.Item4, 91 + i * 2, LakeDeep, w.Item5);
                    for (float t = 0f; t <= 1.001f; t += 0.2f) Block(Vector2.Lerp(w.Item1, w.Item2, t), 0.8f);
                }
                for (int i = 0; i < Islands.Length; i++)   // cồn đất: liễu / thông / bụi / lau / đá
                {
                    Vector3 isl = Islands[i];
                    var c = new Vector2(isl.X, isl.Y);
                    bool pine = i % 3 == 2;
                    if (isl.Z > 2.3f) Tree(c + new Vector2(_rnd.Range(-0.5f, 0.5f), _rnd.Range(0f, 0.6f)), pine ? "Tree_Pine" : "Tree_Willow", pine ? TreeKind.Pine : TreeKind.Willow, _rnd.Range(1f, 1.25f), 1.4f);
                    if (isl.Z > 2.5f)
                    {
                        Vector2 bq = c + new Vector2(isl.Z * 0.45f, -isl.Z * 0.3f);
                        if (Free(bq, 0.6f)) Bush(bq, 0.6f, _rnd.Chance(0.4f));
                    }
                    for (int k = 0; k < 5; k++)
                    {
                        float a = _rnd.Range(0f, 2f * Pi);
                        Vector2 q = c + new Vector2((float)Math.Cos(a), (float)Math.Sin(a)) * isl.Z * _rnd.Range(0.75f, 1.05f);
                        if (_rnd.Chance(0.6f)) Reeds(q, _rnd.Range(0.9f, 1.3f));
                        else if (!Front(q) && Free(q, 0.3f)) Rock(q, _rnd.Range(0.3f, 0.7f), 0.8f, 0.4f, 0.35f);
                    }
                }
                for (int tries = 0, n = 0; tries < 400 && n < 12; tries++)   // lau sậy quanh mép bãi (nước nông)
                {
                    Vector2 q = Rim(0f, 1.6f);
                    if (Front(q) || Hidden(q)) continue;
                    Reeds(q, _rnd.Range(0.9f, 1.25f));
                    n++;
                }
                for (int tries = 0, k = 0; tries < 500 && k < 34; tries++)   // hoa dại, dương xỉ trên cồn
                {
                    Vector3 isl = Islands[_rnd.Int(4)];
                    Vector2 q = new Vector2(isl.X, isl.Y) + _rnd.InDisc() * isl.Z;
                    if (Clump(_rnd.Chance(0.4f) ? ClumpKind.Meadow : _rnd.Chance(0.5f) ? ClumpKind.Wild : ClumpKind.Fern, q, _rnd.Range(0.85f, 1.2f))) k++;
                }
                Rocks(8, 0f, 2.5f, 0.3f, 0.9f, 0.9f, 0.3f);
                Foreground(q =>
                {
                    if (OnLand(q) || !Clear(q, 0.22f)) return;
                    Add(new SceneryItem { Kind = PropKind.LilyPad, Slot = "Plant_LilyPad", Seed = _seed++, Pos = new Vector3(q.X, LakeWater + 0.012f, q.Y), Scale = _rnd.Range(0.2f, 0.34f), Yaw = _rnd.Range(0f, 360f), Flag = _rnd.Chance(0.3f) }, 0.25f);
                }, 0.3f, false);
                for (int i = 0; i < 9; i++)   // đá kê nhô khỏi mặt nước trong bãi
                {
                    Vector2 q = Ring(1f, _a.MaxEdge - 0.6f);
                    float sc = _rnd.Range(0.38f, 0.55f);
                    if (_a.WaterAt(q.X, q.Y) > 0.9f && Free(q, sc * 0.6f, true)) Step(q, LakeWater + 0.035f, sc);
                }
                for (int i = 0; i < 30; i++)   // lá súng nổi trong bãi + quanh mép
                {
                    Vector2 q = Ring(0.8f, _r + 5f);
                    bool inside = _a.Inside(q.X, q.Y, 0.2f);
                    if (inside ? (_a.WaterAt(q.X, q.Y) < 0.9f || !Free(q, 0.22f, true)) : (_a.Inside(q.X, q.Y, -0.3f) || Hidden(q) || OnLand(q) || !Clear(q, 0.22f))) continue;
                    Add(new SceneryItem
                    {
                        Kind = PropKind.LilyPad, Slot = "Plant_LilyPad", Seed = _seed++, Pos = new Vector3(q.X, LakeWater + 0.012f, q.Y),
                        Scale = _rnd.Range(0.2f, 0.34f), Yaw = _rnd.Range(0f, 360f), Flag = _rnd.Chance(0.3f),
                    }, 0.25f);
                }
                for (int tries = 0, n = 0; tries < 600 && n < 8; tries++)   // bờ xa: liễu + thông
                {
                    var q = new Vector2(_rnd.Range(-26f, 26f), _rnd.Range(30f, 40f));
                    if (!OnLand(q) || !Free(q, 1.4f)) continue;
                    bool willow = _rnd.Chance(0.7f);
                    Tree(q, willow ? "Tree_Willow" : "Tree_Pine", willow ? TreeKind.Willow : TreeKind.Pine, _rnd.Range(1.1f, 1.4f));
                    n++;
                }
                FarTrees(120, 0.5f);
            }
        }
    }
}
