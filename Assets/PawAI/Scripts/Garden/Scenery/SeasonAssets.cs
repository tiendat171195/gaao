using System;
using System.Collections.Generic;
using System.Text;
using PawAI.Core;

namespace PawAI.Garden.Scenery
{
    /// <summary>Loại đồ trong bảng mùa.</summary>
    public enum SeasonKind { Tree, Plant, Ground, Prop, Animal, Moment }

    /// <summary>
    /// 1 cây / 1 model 3D trong bảng mùa: mùa nào có mặt, mùa nào là mùa chính, mỗi mùa trông ra sao.
    /// Viết bằng các hàm nối nhau ở <see cref="SeasonAssets"/>; không ghi mùa nào = quanh năm (kể cả mùa thêm sau này).
    /// </summary>
    public sealed class SeasonAsset
    {
        public readonly string Id, Title;
        public readonly SeasonKind Kind;

        /// <summary>Chỗ bày trong vườn (0..3, <see cref="GardenSpots.Dressing"/> "Season_n"). −1 = không phải đồ bày theo mùa.</summary>
        public int Spot { get; private set; } = -1;

        private int _only, _main;
        private readonly Dictionary<YearSeason, string> _now = new Dictionary<YearSeason, string>(), _later = new Dictionary<YearSeason, string>();

        public SeasonAsset(string id, string title, SeasonKind kind)
        {
            Id = id;
            Title = title;
            Kind = kind;
        }

        /// <summary>Chỉ có mặt ở (các) mùa này. Cũng là mùa chính.</summary>
        public SeasonAsset Only(params YearSeason[] s)
        {
            foreach (YearSeason x in s) _only |= 1 << (int)x;
            return Main(s);
        }

        /// <summary>Mùa chính: món này là nét riêng của mùa đó (các mùa khác vẫn có mặt).</summary>
        public SeasonAsset Main(params YearSeason[] s)
        {
            foreach (YearSeason x in s) _main |= 1 << (int)x;
            return this;
        }

        /// <summary>Dáng riêng ở mùa này, game ĐÃ làm.</summary>
        public SeasonAsset Look(YearSeason s, string text) { _now[s] = text; return this; }

        /// <summary>Dáng riêng dự định cho mùa này, game CHƯA làm (bảng ghi rõ "chưa làm").</summary>
        public SeasonAsset Later(YearSeason s, string text) { _later[s] = text; return this; }

        /// <summary>Bày ở chỗ thứ mấy trong vườn.</summary>
        public SeasonAsset At(int spot) { Spot = spot; return this; }

        public bool AllYear => _only == 0;
        public bool In(YearSeason s) => _only == 0 || (_only & 1 << (int)s) != 0;
        public bool IsMain(YearSeason s) => (_main & 1 << (int)s) != 0;
        public bool HasMain => _main != 0;
        public string LookIn(YearSeason s) => _now.TryGetValue(s, out string t) ? t : null;
        public string PlanIn(YearSeason s) => _later.TryGetValue(s, out string t) ? t : null;

        /// <summary>Món này có gì khác nhau giữa các mùa không.</summary>
        public bool Changes => _only != 0 || _main != 0 || _now.Count > 0 || _later.Count > 0;
    }

    /// <summary>
    /// BẢNG MÙA (GDD G118, Dat: "Đánh dấu rõ cây nào, vật model 3d nào dùng cho mùa nào"): nơi DUY NHẤT ghi cây nào, model nào thuộc mùa nào.
    /// Game đọc thẳng bảng này để bày đồ theo mùa ở vườn và đường dạo; Docs/SEASON_ASSETS.md in ra từ đây
    /// (dotnet run --project Tools/GardenPreview -- --seasons).
    ///
    /// Thêm mùa mới: 1) thêm tên vào cuối <see cref="YearSeason"/>, 2) tăng SeasonCalendar.Count + thêm tên ở SeasonCalendar.Name,
    /// 3) thêm các dòng .Only(mùa mới).At(0..3) ở dưới. Cột của bảng, chỗ bày và máy chủ tự theo.
    /// </summary>
    public static class SeasonAssets
    {
        private const YearSeason Xuan = YearSeason.Spring, Ha = YearSeason.Summer, Thu = YearSeason.Autumn, Dong = YearSeason.Winter;

        /// <summary>Số chỗ bày đồ theo mùa trong vườn.</summary>
        public const int Spots = 4;

        private const string Bare = "cành trơ đọng tuyết";

        public static readonly SeasonAsset[] All =
        {
            // ---------------------------------------------------------------- đồ bày riêng từng mùa (Tools/Blender/season_build.py)
            Prop("Spring_Kumquat", "Chậu quất Tết").Only(Xuan).At(0),
            Prop("Spring_Nest", "Tổ chim 3 trứng xanh").Only(Xuan).At(1),
            Prop("Spring_Barrow", "Xe cút kít chở hoa").Only(Xuan).At(2),
            Prop("Spring_Mai", "Chậu mai vàng").Only(Xuan).At(3),

            Prop("Summer_Sunflowers", "Khóm hướng dương").Only(Ha).At(0),
            Prop("Summer_Melons", "Thùng dưa hấu").Only(Ha).At(1),
            Prop("Summer_Parasol", "Ô che nắng, tấm trải, giỏ mây").Only(Ha).At(2),
            Prop("Summer_Pool", "Bể phao, vịt cao su").Only(Ha).At(3),

            Prop("Autumn_StarLantern", "Đèn ông sao").Only(Thu).At(0),
            Prop("Autumn_Mums", "3 chậu cúc").Only(Thu).At(1),
            Prop("Autumn_Harvest", "Rơm, bí ngô, bắp").Only(Thu).At(2),
            Prop("Autumn_LeafPile", "Đống lá phong, cào tre").Only(Thu).At(3),

            Prop("Winter_Fir", "Cây thông đèn phủ tuyết").Only(Dong).At(0),
            Prop("Winter_RedPlum", "Chậu mai đỏ trong tuyết").Only(Dong).At(1),
            Prop("Winter_Snowman", "Người tuyết").Only(Dong).At(2),
            Prop("Winter_Sled", "Xe trượt tuyết chở quà").Only(Dong).At(3),

            // ---------------------------------------------------------------- cây
            Tree("Tree_Cherry", "Cây anh đào").Main(Xuan).Look(Xuan, "nở hồng kín cành, cánh bay").Later(Ha, "lá xanh").Later(Thu, "lá đỏ cam").Later(Dong, Bare),
            Tree("Tree_Apple", "Cây táo").Main(Xuan, Thu).Look(Xuan, "điểm hoa trắng hồng").Later(Ha, "quả xanh").Later(Thu, "quả chín đỏ").Later(Dong, Bare),
            Tree("Tree_Maple", "Cây phong").Main(Thu).Look(Xuan, "lá non xanh tươi").Later(Ha, "lá xanh đậm").Look(Thu, "lá đỏ cam").Later(Dong, Bare),
            Tree("Tree_Birch", "Cây bạch dương").Main(Thu).Look(Xuan, "lá non").Later(Thu, "lá vàng").Later(Dong, Bare),
            Tree("Tree_Oak", "Cây sồi").Look(Xuan, "lá non").Later(Ha, "tán xanh đậm").Later(Thu, "lá vàng nâu").Later(Dong, Bare),
            Tree("Tree_GreatOak", "Sồi già treo xích đu").Look(Xuan, "lá non").Later(Ha, "tán xanh đậm").Later(Thu, "lá vàng nâu").Later(Dong, Bare),
            Tree("Tree_Willow", "Cây liễu rủ").Main(Ha).Look(Xuan, "lá non").Later(Thu, "lá vàng").Later(Dong, "cành rủ đọng tuyết"),
            Tree("Tree_Pine", "Cây thông").Main(Dong).Later(Dong, "tán đọng tuyết dày"),
            Tree("Tree_TallPine", "Thông cao").Main(Dong).Later(Dong, "tán đọng tuyết dày"),
            Tree("FarTree_Broadleaf", "Cây lá rộng ở xa").Look(Xuan, "lá non").Later(Thu, "rừng vàng đỏ").Later(Dong, Bare),
            Tree("FarTree_Pine", "Thông ở xa").Later(Dong, "tán đọng tuyết dày"),

            // ---------------------------------------------------------------- bụi, hoa, cỏ
            Plant("Spring_Tulip", "Khóm uất kim hương").Only(Xuan),
            Plant("Spring_Daffodil", "Khóm thủy tiên").Only(Xuan),
            Plant("Spring_Hyacinth", "Khóm dạ lan hương").Only(Xuan),
            Plant("Bush_Round", "Bụi lá tròn").Look(Xuan, "lá non").Later(Thu, "lá đỏ").Later(Dong, "phủ tuyết"),
            Plant("Bush_Flower", "Bụi cẩm tú cầu").Main(Ha).Later(Ha, "bông to, xanh tím").Later(Thu, "bông khô").Later(Dong, "phủ tuyết"),
            Plant("Flower_Daisy", "Hoa cúc trắng").Main(Xuan, Ha).Later(Dong, "ẩn dưới tuyết"),
            Plant("Flower_Poppy", "Hoa anh túc").Main(Xuan).Later(Dong, "ẩn dưới tuyết"),
            Plant("Flower_Bluebell", "Hoa chuông xanh").Main(Xuan).Later(Dong, "ẩn dưới tuyết"),
            Plant("Flower_Buttercup", "Hoa mao lương").Main(Xuan).Later(Dong, "ẩn dưới tuyết"),
            Plant("Flower_Lavender", "Oải hương").Main(Ha).Later(Dong, "ẩn dưới tuyết"),
            Plant("Clump_Lavender", "Khóm oải hương").Main(Ha).Later(Dong, "khô, phủ tuyết"),
            Plant("Clump_Meadow", "Khóm hoa đồng nội").Main(Xuan, Ha).Later(Dong, "khô, phủ tuyết"),
            Plant("Clump_Poppy", "Khóm anh túc").Main(Xuan).Later(Dong, "khô, phủ tuyết"),
            Plant("Clump_Lupine", "Khóm đậu cánh chim").Main(Xuan).Later(Dong, "khô, phủ tuyết"),
            Plant("Clump_Iris", "Khóm diên vĩ").Main(Xuan).Later(Dong, "khô, phủ tuyết"),
            Plant("Clump_Dandelion", "Khóm bồ công anh").Main(Xuan).Later(Dong, "ẩn dưới tuyết"),
            Plant("Walk_Dandelion", "Bồ công anh ven đường").Main(Xuan).Later(Dong, "ẩn dưới tuyết"),
            Plant("Clump_Mix", "Khóm hoa dại trộn").Main(Xuan, Ha).Later(Dong, "khô, phủ tuyết"),
            Plant("Clump_Cosmos", "Khóm sao nhái").Main(Thu).Later(Dong, "khô, phủ tuyết"),
            Plant("Clump_DaQuy", "Khóm dã quỳ").Main(Thu).Later(Dong, "khô, phủ tuyết"),
            Plant("Clump_Muhly", "Cỏ hồng").Main(Thu).Later(Dong, "khô, phủ tuyết"),
            Plant("Clump_Silver", "Cỏ lau bạc").Main(Thu).Later(Dong, "khô, phủ tuyết"),
            Plant("Clump_Wild", "Bụi cỏ bông").Later(Thu, "ngả vàng").Later(Dong, "khô, phủ tuyết"),
            Plant("Clump_Fern", "Khóm dương xỉ"),
            Plant("Clump_Bracken", "Dương xỉ rừng").Later(Thu, "ngả nâu đồng"),
            Plant("Clump_Hosta", "Khóm ngọc trâm"),
            Plant("Plant_Reeds", "Lau sậy bờ hồ").Later(Thu, "ngả vàng").Later(Dong, "khô, phủ tuyết"),
            Plant("Plant_LilyPad", "Lá súng").Main(Ha).Later(Dong, "ẩn, mặt ao đóng băng"),
            Plant("Plant_Lotus", "Khóm sen").Main(Ha).Later(Xuan, "lá non, chưa có bông").Later(Dong, "ẩn, mặt ao đóng băng"),
            Plant("Walk_Lotus", "Sen trên đầm đường dạo").Main(Ha).Later(Xuan, "lá non, chưa có bông").Later(Dong, "ẩn"),
            Plant("Plant_Mushroom", "Cụm nấm").Main(Thu).Later(Dong, "ẩn dưới tuyết"),

            // ---------------------------------------------------------------- thảm trên đất
            Ground("Clump_Petals", "Thảm cánh anh đào rụng").Main(Xuan).Later(Ha, "ẩn").Later(Thu, "ẩn").Later(Dong, "ẩn"),
            Ground("Clump_VioletPetals", "Thảm cánh hoa tím").Main(Xuan).Later(Thu, "ẩn").Later(Dong, "ẩn"),
            Ground("Clump_Leaves", "Thảm lá rụng").Main(Thu).Later(Xuan, "ẩn").Later(Ha, "ẩn"),
            Ground("Clump_MapleLeaves", "Thảm lá phong").Main(Thu).Later(Xuan, "ẩn").Later(Ha, "ẩn"),
            Ground("Clump_Needles", "Thảm lá thông"),
            Ground("Clump_Clover", "Thảm cỏ ba lá").Main(Xuan),
            Ground("Clump_Moss", "Thảm rêu"),
            Ground("Clump_Duckweed", "Bèo tấm").Main(Ha).Later(Dong, "ẩn"),

            // ---------------------------------------------------------------- con vật, điều kỳ diệu trên đường dạo
            new SeasonAsset("Spring_Swallow", "Chim én", SeasonKind.Animal).Only(Xuan),
            new SeasonAsset("Wonder_PetalDance", "Lốc hoa đào", SeasonKind.Moment).Only(Xuan),
            new SeasonAsset("Wonder_Carps", "Cờ cá chép", SeasonKind.Moment).Only(Xuan),
            new SeasonAsset("Wonder_GlowBlooms", "Hoa đêm phát sáng", SeasonKind.Moment).Only(Xuan),
            new SeasonAsset("Peek_Bud", "Bạn nụ hoa", SeasonKind.Moment).Only(Xuan),
            new SeasonAsset("Peek_Moonflower", "Bạn hoa quỳnh", SeasonKind.Moment).Only(Xuan),
        };

        private static readonly Dictionary<string, SeasonAsset> ById = Index();

        private static SeasonAsset Prop(string id, string title) => new SeasonAsset(id, title, SeasonKind.Prop);
        private static SeasonAsset Tree(string id, string title) => new SeasonAsset(id, title, SeasonKind.Tree);
        private static SeasonAsset Plant(string id, string title) => new SeasonAsset(id, title, SeasonKind.Plant);
        private static SeasonAsset Ground(string id, string title) => new SeasonAsset(id, title, SeasonKind.Ground);

        private static Dictionary<string, SeasonAsset> Index()
        {
            var d = new Dictionary<string, SeasonAsset>(StringComparer.Ordinal);
            foreach (SeasonAsset a in All) d.Add(a.Id, a);
            return d;
        }

        /// <summary>Dòng của món trong bảng. null = không có dòng riêng, tức là dùng quanh năm.</summary>
        public static SeasonAsset Get(string id) => id != null && ById.TryGetValue(id, out SeasonAsset a) ? a : null;

        /// <summary>Món này có mặt ở mùa `s` không (không có dòng trong bảng = quanh năm).</summary>
        public static bool In(string id, YearSeason s) => Get(id)?.In(s) ?? true;

        /// <summary>Model bày ở chỗ thứ `spot` vào mùa `s` (null = mùa này chưa có món cho chỗ đó, hoặc game chưa biết mùa).</summary>
        public static string PropAt(YearSeason? s, int spot)
        {
            if (s is YearSeason now)
                foreach (SeasonAsset a in All)
                    if (a.Spot == spot && a.In(now)) return a.Id;
            return null;
        }

        /// <summary>Tên ô "Season_n" trong <see cref="GardenSpots.Dressing"/> → n (−1 = món cố định bình thường).</summary>
        public static int SpotOf(string slot) => slot != null && slot.StartsWith("Season_", StringComparison.Ordinal) ? slot[7] - '0' : -1;

        // ------------------------------------------------------------------ tài liệu

        private static readonly (SeasonKind kind, string title)[] Heads =
        {
            (SeasonKind.Tree, "Cây"), (SeasonKind.Plant, "Bụi, hoa, cỏ, cây nước"), (SeasonKind.Ground, "Thảm trên mặt đất"),
            (SeasonKind.Animal, "Con vật"), (SeasonKind.Moment, "Điều kỳ diệu, bạn tí hon trên đường dạo"),
        };

        /// <summary>Nội dung Docs/SEASON_ASSETS.md. `hasFile` = có file Resources/Garden/&lt;đường dẫn không đuôi&gt; không.</summary>
        public static string Markdown(Func<string, bool> hasFile)
        {
            var b = new StringBuilder();
            b.Append("# Cây nào, model nào dùng cho mùa nào\n\n");
            b.Append("> File này in ra từ `Assets/PawAI/Scripts/Garden/Scenery/SeasonAssets.cs` (sửa ở đó, không sửa ở đây):\n");
            b.Append("> `dotnet run --project Tools/GardenPreview -- --seasons`\n\n");
            b.Append("**★** mùa chính của món · **có** có mặt · **–** không có mặt · *(chưa làm)* dáng dự định, hiện mùa đó vẫn trông như thường\n\n");

            b.Append("## Đồ bày riêng từng mùa\n\nẢnh mẫu: `Docs/art/87_mau_vat_pham_4_mua.jpg`. Vườn có " + Spots + " chỗ bày, tới mùa nào thì bày món mùa đó; đường dạo bày xen kẽ cùng những món này.\n\n| Chỗ |");
            for (int s = 0; s < SeasonCalendar.Count; s++) b.Append(' ').Append(SeasonCalendar.Name((YearSeason)s)).Append(" |");
            Rule(b, 1);
            for (int i = 0; i < Spots; i++)
            {
                b.Append("| ").Append(i + 1).Append(" |");
                for (int s = 0; s < SeasonCalendar.Count; s++)
                {
                    string id = PropAt((YearSeason)s, i);
                    b.Append(id == null ? " (chưa có) |" : " " + Get(id).Title + "<br>`" + id + "` |");
                }
                b.Append('\n');
            }
            foreach ((SeasonKind kind, string title) in Heads)
            {
                b.Append("\n## ").Append(title).Append("\n\n| Món | Tên trong game | Hình |");
                for (int s = 0; s < SeasonCalendar.Count; s++) b.Append(' ').Append(SeasonCalendar.Name((YearSeason)s)).Append(" |");
                Rule(b, 3);
                foreach (SeasonAsset a in All)
                {
                    if (a.Kind != kind) continue;
                    b.Append("| ").Append(a.Title).Append(" | `").Append(a.Id).Append("` | ").Append(File(a.Id, hasFile)).Append(" |");
                    for (int s = 0; s < SeasonCalendar.Count; s++) b.Append(' ').Append(Cell(a, (YearSeason)s)).Append(" |");
                    b.Append('\n');
                }
            }
            b.Append("\n## Dùng quanh năm, mùa nào cũng như nhau\n\n| Món | Tên trong game | Hình |\n|---|---|---|\n");
            foreach (SlotInfo i in SceneryCatalog.Slots)
                if (Get(i.Name) == null) Row(b, i.Title, i.Name, hasFile);
            foreach (PropSlot p in PropCatalog.Slots)
                if (Get(p.Name) == null) Row(b, p.Title, p.Name, hasFile);
            return b.ToString();
        }

        private static void Row(StringBuilder b, string title, string id, Func<string, bool> hasFile) =>
            b.Append("| ").Append(title).Append(" | `").Append(id).Append("` | ").Append(File(id, hasFile)).Append(" |\n");

        private static void Rule(StringBuilder b, int lead)
        {
            b.Append("\n|");
            for (int i = 0; i < lead + SeasonCalendar.Count; i++) b.Append("---|");
            b.Append('\n');
        }

        private static string File(string id, Func<string, bool> has) => has("Props/" + id) ? "file 3D" : has("Models/" + id) ? "file 3D" : "dựng bằng code";

        private static string Cell(SeasonAsset a, YearSeason s)
        {
            if (!a.In(s)) return "–";
            string text = a.LookIn(s) ?? (a.PlanIn(s) is string p ? p + " *(chưa làm)*" : null);
            if (a.IsMain(s)) return text == null ? "★" : "★ " + text;
            return text ?? "có";
        }
    }
}
