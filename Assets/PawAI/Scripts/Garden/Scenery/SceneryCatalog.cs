using System;
using System.Collections.Generic;
using System.Numerics;

namespace PawAI.Garden.Scenery
{
    /// <summary>
    /// 1 ô model ngoài của cảnh vật vườn (Phase 21.6): có file Resources/Garden/Models/&lt;Name&gt; thì game đặt model đó thay cho bản dựng bằng code.
    /// Cỡ, gốc, hướng, ngân sách: Docs/GARDEN_SPEC.md (bảng ở đó in từ đây: dotnet run --project Tools/GardenPreview -- --slots).
    /// </summary>
    public sealed class SlotInfo
    {
        public readonly string Name;
        public readonly PropKind Kind;

        /// <summary>Tên tiếng Việt (bảng DEV, tài liệu).</summary>
        public readonly string Title;

        /// <summary>
        /// Khung bao của món chuẩn (m, trong khung món: X rộng, Y cao, Z sâu; gốc (0, 0, 0) = chỗ game đặt món trên mặt đất), ở tỉ lệ 1.
        /// Đúng bằng lưới của khuôn FBX. Model làm đúng cỡ này thì game đặt nguyên cỡ (rồi co giãn theo từng chỗ như bản dựng bằng code).
        /// </summary>
        public readonly Vector3 Min, Max;

        /// <summary>Số tam giác tối đa nên có của 1 model (điện thoại; món lặp nhiều lần thì ít).</summary>
        public readonly int TriBudget;

        /// <summary>Game co giãn model theo gì (ghi vào tài liệu).</summary>
        public readonly string ScaleRule;

        public SlotInfo(string name, PropKind kind, string title, Vector3 min, Vector3 max, int triBudget, string scaleRule)
        {
            Name = name;
            Kind = kind;
            Title = title;
            Min = min;
            Max = max;
            TriBudget = triBudget;
            ScaleRule = scaleRule;
        }

        public Vector3 Size => Max - Min;

        /// <summary>Cạnh dài nhất của khung bao chuẩn (so cỡ model ngoài).</summary>
        public float Longest => Math.Max(Size.X, Math.Max(Size.Y, Size.Z));
    }

    /// <summary>
    /// Kết quả soát 1 model ngoài: cỡ đo được so với cỡ chuẩn, số tam giác so với ngân sách, và phần game tự chỉnh
    /// (dời gốc về đáy / giữa khi file xuất lệch tâm — tool AI hay để gốc ở giữa khối; thanh rào giãn cho vừa 2 cột).
    /// </summary>
    public struct ModelCheck
    {
        public float SizeRatio;     // cạnh dài nhất đo được / cạnh dài nhất chuẩn (thanh rào: theo cao)
        public float HeightRatio;   // cao đo được / cao chuẩn
        public bool SizeOk;
        public bool TrisOk;
        public Vector3 Offset;      // game dời model bấy nhiêu (khung món, tỉ lệ 1) cho gốc khớp món chuẩn
        public float ScaleX;        // giãn trục X (chỉ thanh rào: vừa đúng khoảng 2 cột)
        public bool Turned;         // thanh rào chạy dọc Z thay vì dọc X (xoay 90°) → không đạt, game không giãn

        public bool Fixed => Offset != Vector3.Zero || Math.Abs(ScaleX - 1f) > 1e-3f;
    }

    /// <summary>
    /// Danh mục ô model cảnh vật (Phase 21.6, C# thuần): tên ô, cỡ chuẩn, cách co giãn, ngân sách tam giác + món chuẩn để xuất khuôn FBX.
    /// Một ô có thể có tới <see cref="MaxVariants"/> kiểu: &lt;Tên&gt;, &lt;Tên&gt;_2, &lt;Tên&gt;_3, &lt;Tên&gt;_4 — game chọn kiểu theo từng món (tất định).
    /// </summary>
    public static class SceneryCatalog
    {
        // ---- cỡ chuẩn của các ô co giãn theo kích thước món (bản dựng bằng code dùng đúng các số này)
        public const float RockSmallWidth = 0.3f, RockMediumWidth = 0.6f, RockLargeWidth = 1.0f;
        public const float BushRadius = 0.5f, StepStoneScale = 0.36f, LilyPadScale = 0.2f;

        /// <summary>Khoảng cách 2 cột rào (m): đoạn Fence_Rails chuẩn chạy dọc +X từ chân cột đầu (gốc) tới chân cột sau (x = 2).</summary>
        public const float RailLength = 2f;

        /// <summary>Số kiểu tối đa của 1 ô (Tree_Oak, Tree_Oak_2, Tree_Oak_3, Tree_Oak_4).</summary>
        public const int MaxVariants = 4;

        private const string TreeRule = "hệ số cỡ cây theo chỗ đặt";
        private const string RockRule = "cỡ hòn đá theo chỗ đặt";
        private const string FlowerRule = "hệ số cỡ khóm theo chỗ đặt";
        private const string ClumpRule = "hệ số cỡ khóm theo chỗ đặt";

        /// <summary>34 ô (khung bao = lưới khuôn FBX, đo bằng Tools/GardenPreview --slots; LogicTests kiểm còn khớp bộ dựng).</summary>
        public static readonly SlotInfo[] Slots =
        {
            new SlotInfo("Tree_Oak", PropKind.Tree, "Cây sồi", new Vector3(-2.265f, -0.071f, -1.805f), new Vector3(1.89f, 4.579f, 2.094f), 5000, TreeRule),
            new SlotInfo("Tree_Apple", PropKind.Tree, "Cây táo (có quả)", new Vector3(-1.559f, -0.061f, -1.305f), new Vector3(1.553f, 2.964f, 1.939f), 6500, TreeRule),
            new SlotInfo("Tree_Birch", PropKind.Tree, "Cây bạch dương", new Vector3(-1.02f, -0.054f, -1.215f), new Vector3(1.391f, 5.064f, 0.956f), 4000, TreeRule),
            new SlotInfo("Tree_Pine", PropKind.Tree, "Cây thông", new Vector3(-1.624f, -0.1f, -1.55f), new Vector3(1.581f, 4.222f, 1.662f), 4000, TreeRule),
            new SlotInfo("Tree_Cherry", PropKind.Tree, "Cây anh đào", new Vector3(-1.603f, -0.09f, -1.888f), new Vector3(2.005f, 3.18f, 2.129f), 5000, TreeRule),
            new SlotInfo("Tree_Willow", PropKind.Tree, "Cây liễu rủ", new Vector3(-1.885f, -0.079f, -2.124f), new Vector3(1.882f, 3.564f, 1.94f), 5000, TreeRule),
            new SlotInfo("FarTree_Broadleaf", PropKind.FarTree, "Cây xa lá rộng (rừng ngoài rào)", new Vector3(-1.892f, -0.08f, -1.959f), new Vector3(1.985f, 5.196f, 1.942f), 400, TreeRule),
            new SlotInfo("FarTree_Pine", PropKind.FarTree, "Thông xa (rừng ngoài rào)", new Vector3(-1.824f, -0.08f, -1.83f), new Vector3(1.507f, 5.936f, 1.819f), 240, TreeRule),
            new SlotInfo("Bush_Round", PropKind.Bush, "Bụi lá tròn", new Vector3(-0.547f, -0.145f, -0.5f), new Vector3(0.597f, 0.688f, 0.499f), 400, "bán kính bụi theo chỗ đặt"),
            new SlotInfo("Bush_Flower", PropKind.Bush, "Bụi hoa cẩm tú cầu", new Vector3(-0.536f, -0.187f, -0.592f), new Vector3(0.55f, 0.711f, 0.542f), 500, "bán kính bụi theo chỗ đặt"),
            new SlotInfo("Rock_Small", PropKind.Rock, "Đá nhỏ (cuội)", new Vector3(-0.15f, 0f, -0.12f), new Vector3(0.15f, 0.19f, 0.12f), 350, RockRule),
            new SlotInfo("Rock_Medium", PropKind.Rock, "Đá vừa", new Vector3(-0.3f, 0f, -0.263f), new Vector3(0.3f, 0.443f, 0.263f), 550, RockRule),
            new SlotInfo("Rock_Large", PropKind.Rock, "Đá lớn (chìm 1 phần dưới đất)", new Vector3(-0.5f, 0f, -0.487f), new Vector3(0.5f, 0.63f, 0.487f), 800, RockRule),
            new SlotInfo("Stone_Step", PropKind.SteppingStone, "Phiến đá lát lối mòn", new Vector3(-0.174f, -0.03f, -0.156f), new Vector3(0.168f, 0.042f, 0.144f), 240, "cỡ phiến đá theo chỗ đặt"),
            new SlotInfo("Flower_Daisy", PropKind.Flower, "Hoa cúc trắng", new Vector3(-0.057f, 0f, -0.079f), new Vector3(0.078f, 0.204f, 0.042f), 120, FlowerRule),
            new SlotInfo("Flower_Poppy", PropKind.Flower, "Hoa anh túc đỏ", new Vector3(-0.052f, 0f, -0.104f), new Vector3(0.098f, 0.376f, 0.05f), 120, FlowerRule),
            new SlotInfo("Flower_Bluebell", PropKind.Flower, "Hoa chuông xanh", new Vector3(-0.075f, -0.001f, -0.043f), new Vector3(0.075f, 0.261f, 0.093f), 150, FlowerRule),
            new SlotInfo("Flower_Lavender", PropKind.Flower, "Oải hương", new Vector3(-0.033f, 0f, -0.046f), new Vector3(0.045f, 0.309f, 0.045f), 120, FlowerRule),
            new SlotInfo("Flower_Buttercup", PropKind.Flower, "Hoa mao lương vàng", new Vector3(-0.028f, 0f, -0.056f), new Vector3(0.066f, 0.2f, 0.037f), 120, FlowerRule),
            new SlotInfo("Plant_Reeds", PropKind.Reeds, "Khóm lau sậy bờ hồ", new Vector3(-0.38f, 0f, -0.46f), new Vector3(0.466f, 0.964f, 0.466f), 300, "hệ số cỡ khóm theo chỗ đặt"),
            new SlotInfo("Plant_LilyPad", PropKind.LilyPad, "Lá súng (nổi trên mặt nước)", new Vector3(-0.2f, 0.014f, -0.2f), new Vector3(0.2f, 0.079f, 0.2f), 160, "cỡ lá theo chỗ đặt"),
            new SlotInfo("Plant_Lotus", PropKind.Lotus, "Khóm sen (lá tròn nổi + lá vươn cao + bông sen hồng, gốc ở mặt nước)", new Vector3(-0.487f, -0.001f, -0.441f), new Vector3(0.445f, 0.534f, 0.389f), 1500, "hệ số cỡ khóm theo chỗ đặt"),
            new SlotInfo("Plant_Mushroom", PropKind.Mushroom, "Cụm nấm nhỏ", new Vector3(-0.048f, 0f, -0.046f), new Vector3(0.048f, 0.094f, 0.046f), 150, "hệ số cỡ cụm theo chỗ đặt"),
            new SlotInfo("Clump_Lavender", PropKind.Clump, "Khóm oải hương", new Vector3(-0.341f, 0f, -0.345f), new Vector3(0.342f, 0.436f, 0.29f), 200, ClumpRule),
            new SlotInfo("Clump_Meadow", PropKind.Clump, "Khóm hoa đồng nội", new Vector3(-0.224f, -0.002f, -0.258f), new Vector3(0.28f, 0.392f, 0.25f), 200, ClumpRule),
            new SlotInfo("Clump_Fern", PropKind.Clump, "Khóm dương xỉ", new Vector3(-0.374f, 0.006f, -0.382f), new Vector3(0.347f, 0.159f, 0.407f), 250, ClumpRule),
            new SlotInfo("Clump_Hosta", PropKind.Clump, "Khóm ngọc trâm lá to", new Vector3(-0.279f, 0.005f, -0.325f), new Vector3(0.296f, 0.132f, 0.289f), 250, ClumpRule),
            new SlotInfo("Clump_Wild", PropKind.Clump, "Bụi cỏ bông", new Vector3(-0.313f, 0f, -0.362f), new Vector3(0.336f, 0.576f, 0.316f), 200, ClumpRule),
            new SlotInfo("Clump_Petals", PropKind.Clump, "Thảm cánh anh đào rụng", new Vector3(-0.578f, 0.03f, -0.645f), new Vector3(0.519f, 0.042f, 0.778f), 20, ClumpRule),
            new SlotInfo("Clump_Leaves", PropKind.Clump, "Thảm lá rụng", new Vector3(-0.704f, 0.03f, -0.53f), new Vector3(0.53f, 0.042f, 0.686f), 20, ClumpRule),
            new SlotInfo("Fence_Post", PropKind.FencePost, "Cột rào gỗ", new Vector3(-0.06f, -0.12f, -0.06f), new Vector3(0.06f, 0.92f, 0.06f), 60, "không co giãn"),
            new SlotInfo("Fence_GatePost", PropKind.GatePost, "Cột cổng có đèn lồng (lối Thám hiểm)", new Vector3(-0.14f, -0.08f, -0.14f), new Vector3(0.14f, 1.845f, 0.14f), 600, "không co giãn"),
            new SlotInfo("Fence_Rails", PropKind.FenceRails, "Đoạn thanh rào giữa 2 cột", new Vector3(-0.03f, 0.272f, -0.017f), new Vector3(2.03f, 0.688f, 0.017f), 60, "giãn dọc X cho vừa 2 cột, nghiêng theo dốc"),
            new SlotInfo("House_FoodHut", PropKind.House, "Nhà gỗ (khu chòi ăn)", new Vector3(-1.43f, -0.12f, -1.366f), new Vector3(1.68f, 3.205f, 1.366f), 6000, "không co giãn"),
        };

        private static readonly Dictionary<string, SlotInfo> ByName = BuildIndex();

        private static Dictionary<string, SlotInfo> BuildIndex()
        {
            var d = new Dictionary<string, SlotInfo>(StringComparer.Ordinal);
            foreach (SlotInfo s in Slots) d[s.Name] = s;
            return d;
        }

        public static SlotInfo Get(string name) => name != null && ByName.TryGetValue(name, out SlotInfo s) ? s : null;

        /// <summary>Tên file của kiểu thứ `variant` (0 = &lt;Tên&gt;, 1 = &lt;Tên&gt;_2 ...).</summary>
        public static string VariantName(string slot, int variant) => variant <= 0 ? slot : slot + "_" + (variant + 1);

        /// <summary>
        /// Món nào dùng kiểu nào khi ô có `count` kiểu (tất định theo hạt giống của món). Hạt giống các món đứng cạnh nhau thường liền số
        /// (cột rào 0, 1, 2...) nên trộn bit trước khi chia: không ra hàng lặp đều 1-2-3-4-1-2-3-4.
        /// </summary>
        public static int PickVariant(SceneryItem it, int count)
        {
            if (count <= 1) return 0;
            uint h = (uint)it.Seed;
            h ^= h >> 16;
            h *= 0x7feb352du;
            h ^= h >> 15;
            h *= 0x846ca68bu;
            h ^= h >> 16;
            return (int)(h % (uint)count);
        }

        /// <summary>
        /// Tỉ lệ game đặt cho model ngoài của món (model làm đúng cỡ chuẩn): đá theo bề ngang, bụi theo bán kính, đá lát / lá súng theo cỡ,
        /// cây / hoa / nấm / lau theo hệ số cỡ của bố trí (1 = món chuẩn). Rào: chỉ giãn trục X lúc đặt (<see cref="RailLength"/>).
        /// </summary>
        public static float ModelScale(SceneryItem it)
        {
            switch (it.Kind)
            {
                case PropKind.Rock:
                    float w = Math.Max(it.Size.X, it.Size.Z);
                    return w / RockWidth(it.Slot);
                case PropKind.Bush: return it.Scale / BushRadius;
                case PropKind.SteppingStone: return it.Scale / StepStoneScale;
                case PropKind.LilyPad: return it.Scale / LilyPadScale;
                case PropKind.FencePost:
                case PropKind.GatePost:
                case PropKind.FenceRails:
                case PropKind.House:
                    return 1f;
                default: return it.Scale;
            }
        }

        public static float RockWidth(string slot) => slot == "Rock_Small" ? RockSmallWidth : slot == "Rock_Large" ? RockLargeWidth : RockMediumWidth;

        /// <summary>
        /// Món mọc / cắm từ 1 gốc (cây, bụi, hoa, lau, nấm, cột rào): gốc file = chân thân / chân cột, tán có thể lệch hẳn sang 1 bên
        /// (cây nghiêng, cành vươn) — game chỉ dời ngang khi gốc nằm hẳn ngoài khối model (file xuất lệch chỗ), không ép tâm khối.
        /// </summary>
        public static bool IsRooted(PropKind k) =>
            k == PropKind.Tree || k == PropKind.FarTree || k == PropKind.Bush || k == PropKind.Flower || k == PropKind.Reeds ||
            k == PropKind.Mushroom || k == PropKind.Clump || k == PropKind.FencePost || k == PropKind.GatePost;

        /// <summary>Món nhỏ sát đất (hoa, nấm, lau, lá súng, khóm sen, đá lát): không đổ bóng, gộp lô riêng.</summary>
        public static bool IsSmall(PropKind k) =>
            k == PropKind.Flower || k == PropKind.Mushroom || k == PropKind.Reeds || k == PropKind.LilyPad || k == PropKind.SteppingStone || k == PropKind.Lotus || k == PropKind.Clump;

        public static bool IsSmall(SceneryItem it) => it.Kind == PropKind.Custom ? it.Flag : IsSmall(it.Kind);

        /// <summary>
        /// Món chuẩn của ô: gốc (0, 0, 0), không xoay, <see cref="ModelScale"/> = 1 — lấy theo món đầu tiên của ô trong bản bố trí
        /// (cùng hạt giống, màu). Dùng xuất khuôn FBX + kiểm cỡ chuẩn. null nếu bố trí không có món nào của ô.
        /// </summary>
        /// <summary>Seed cố định của khuôn từng loài hoa (16/12): trước lấy seed bông đầu tiên trong vườn nên dời bố cục là khuôn đổi cỡ.
        /// Các seed này cho đúng cỡ đã ghi trong danh mục (đo lại bằng bản code).</summary>
        public static int FlowerSeed(FlowerKind kind)
        {
            switch (kind)
            {
                case FlowerKind.Daisy: return 1912;
                case FlowerKind.Poppy: return 364;
                case FlowerKind.Bluebell: return 1749;
                case FlowerKind.Lavender: return 738;
                default: return 497;
            }
        }

        public static SceneryItem Standard(SceneryPlan plan, string slot)
        {
            if (Get(slot) == null || plan == null) return null;
            SceneryItem src = null;
            foreach (SceneryItem it in plan.Items)
                if (it.Slot == slot && (src == null || (it.Inside && !src.Inside))) { src = it; if (it.Inside) break; }
            if (src == null) return null;
            var s = new SceneryItem
            {
                Kind = src.Kind, Slot = slot, Seed = src.Seed, Pos = Vector3.Zero, Yaw = 0f, Scale = 1f, Size = src.Size, Tree = src.Tree,
                Flower = src.Flower, Clump = src.Clump, Tint = src.Tint, Wet = src.Wet, Moss = src.Moss, Faceted = src.Faceted, Flag = src.Flag, Inside = true,
            };
            switch (src.Kind)
            {
                case PropKind.Rock:
                    float w = Math.Max(src.Size.X, src.Size.Z);
                    s.Size = w > 1e-4f ? src.Size * (RockWidth(slot) / w) : src.Size;
                    break;
                case PropKind.Bush: s.Scale = BushRadius; break;
                case PropKind.SteppingStone: s.Scale = StepStoneScale; break;
                case PropKind.LilyPad: s.Scale = LilyPadScale; break;
                case PropKind.Flower: s.Seed = FlowerSeed(src.Flower); break;   // 16/12: khuôn hoa không đổi theo bố cục vườn
                case PropKind.Clump: s.Seed = 6000 + (int)src.Clump * 100; break;   // 23/12: khóm cây, lau, sen, nấm cũng vậy
                case PropKind.FarTree: s.Seed = 700; s.Tree = slot == "FarTree_Pine" ? TreeKind.Pine : TreeKind.Oak; break;
                case PropKind.Reeds: s.Seed = 2100; break;
                case PropKind.Lotus: s.Seed = 2300; break;
                case PropKind.Mushroom: s.Seed = 5000; break;
                case PropKind.FenceRails: s.End = new Vector3(RailLength, 0f, 0f); break;
            }
            return s;
        }

        /// <summary>
        /// Soát model ngoài: `min` / `max` = khung bao đo được trong khung món (tỉ lệ 1, chưa xoay), `tris` = số tam giác.
        /// Cỡ lệch quá 2 lần (to / nhỏ) hoặc cao lệch quá 2,5 lần → không đạt. Gốc lệch (đáy không ở chỗ đáy của món chuẩn, khối lệch tâm)
        /// → <see cref="ModelCheck.Offset"/> = dời cho khớp, đáy / tâm tính theo cỡ thật của model. Thanh rào: giãn X cho chạy đúng như khuôn (x = 0 → 2 m).
        /// </summary>
        public static ModelCheck Check(SlotInfo slot, Vector3 min, Vector3 max, int tris)
        {
            Vector3 size = max - min, std = slot.Size;
            var c = new ModelCheck { ScaleX = 1f, TrisOk = tris <= slot.TriBudget * 3 / 2 };
            c.HeightRatio = std.Y > 0.02f ? size.Y / std.Y : 1f;
            bool rails = slot.Kind == PropKind.FenceRails, rooted = IsRooted(slot.Kind);
            float longest = Math.Max(size.X, Math.Max(size.Y, size.Z));
            c.SizeRatio = rails ? c.HeightRatio : slot.Longest > 1e-4f ? longest / slot.Longest : 1f;
            c.SizeOk = c.SizeRatio >= 0.5f && c.SizeRatio <= 2f && c.HeightRatio >= 0.4f && c.HeightRatio <= 2.5f;
            c.Turned = rails && size.Z > size.X;
            if (c.Turned) c.SizeOk = false;

            float k = c.SizeRatio > 1e-3f ? c.SizeRatio : 1f;   // món to / nhỏ hơn chuẩn: đáy, tâm chuẩn cũng to / nhỏ theo
            float h = std.Y > 0.02f ? c.HeightRatio : 1f;
            var off = Vector3.Zero;
            if (rails && !c.Turned)   // thanh rào phải chạy đúng như khuôn: từ x = Min.X (lấn vào cột đầu) tới x = Max.X (lấn vào cột sau)
            {
                float sx = size.X > 0.05f ? std.X / size.X : 1f;
                float ox = slot.Min.X - min.X * sx;
                if (Math.Abs(sx - 1f) > 0.02f || Math.Abs(ox) > 0.02f)
                {
                    c.ScaleX = sx;
                    off.X = ox;
                }
            }
            else if (!rails)
            {
                float cx = (min.X + max.X) * 0.5f, sx = (slot.Min.X + slot.Max.X) * 0.5f * k;
                if (rooted ? OffRoot(min.X, max.X) : Math.Abs(cx - sx) > Math.Max(0.05f, 0.2f * std.X * k)) off.X = sx - cx;
            }
            float cz = (min.Z + max.Z) * 0.5f, sz = (slot.Min.Z + slot.Max.Z) * 0.5f * k;
            if (rooted ? OffRoot(min.Z, max.Z) : Math.Abs(cz - sz) > Math.Max(0.05f, 0.2f * Math.Max(std.Z * k, 0.05f))) off.Z = sz - cz;
            float bottom = slot.Min.Y * h;   // đá chìm 1 phần dưới đất; thanh rào cao hơn đất
            if (Math.Abs(min.Y - bottom) > Math.Max(0.05f, 0.15f * Math.Max(size.Y, std.Y))) off.Y = bottom - min.Y;
            c.Offset = off;
            return c;
        }

        /// <summary>Gốc (0) nằm ngoài bề ngang khối model (chừa 10%) → file xuất lệch chỗ, không phải cây nghiêng.</summary>
        private static bool OffRoot(float lo, float hi)
        {
            float m = Math.Max(0.02f, 0.1f * (hi - lo));
            return lo - m > 0f || hi + m < 0f;
        }
    }
}
