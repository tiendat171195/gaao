using System;
using System.Collections.Generic;

namespace PawAI.Battle
{
    /// <summary>1 map săn quái (G96): tên, lời giới thiệu, bầy quái, trùm, tên 10 màn, bãi dùng lại và màu khoác lên bãi.</summary>
    public sealed class HuntMap
    {
        public string Name, Blurb;

        /// <summary>Hình bãi dùng lại: 0 đồi cỏ, 1 hõm nấm, 2 hồ cạn (<see cref="HuntArena"/>).</summary>
        public int Arena;

        /// <summary>Bộ màu quái + loại hạt giống rơi (0..4: đồi cỏ, rừng nấm, hồ sương, núi lửa, hang pha lê).</summary>
        public int Kin;

        /// <summary>Quái gặp ở map này; con thứ i bắt đầu xuất hiện từ màn From[i].</summary>
        public MonsterKind[] Pool;
        public int[] From;

        public MonsterKind Boss;
        public string BossName;

        /// <summary>Tên màn 1..9 (màn 10 = tên trùm).</summary>
        public string[] Titles;

        /// <summary>Màu khoác lên bãi (hex, null = giữ màu gốc): mặt đất, tán lá, sương; Tint = đậm nhạt 0..1. Hour = giờ trong ngày của map (-1 = theo giờ vườn).</summary>
        public string Ground, Leaf, Fog;
        public float Tint, FogMix;
        public float Hour = -1f;

        /// <summary>Hồ đóng băng: không có lá súng.</summary>
        public bool Frozen;
    }

    /// <summary>
    /// 10 map săn quái × 10 màn (G96, Dat 27/12: "Làm 10 map pve, mỗi map có 10 cảnh"). Map 1–3 cho bé chưa có hệ, từ map 4 cần bé đã tiến hóa vào hệ.
    /// 3 bãi có sẵn được khoác màu, sương, giờ trong ngày khác nhau thành 10 cảnh; mô hình riêng cho từng map ghi ở Docs/MODELS_TODO.md.
    /// </summary>
    public static class HuntMaps
    {
        private const MonsterKind Slime = MonsterKind.Slime, Bat = MonsterKind.Bat, Mush = MonsterKind.Mushroom, Boar = MonsterKind.Boar, Rock = MonsterKind.Golem;

        private static readonly HuntMap[] Table =
        {
            new HuntMap
            {
                Name = "Đồi Cỏ Gió", Blurb = "Đồi cỏ sau vườn, chất nhờn hiền khô. Chỗ để tập vẽ những nét đầu tiên.",
                Arena = 0, Kin = 0, Pool = new[] { Slime, Bat }, From = new[] { 1, 4 }, Boss = MonsterKind.KingSlime, BossName = "Vua Chất Nhờn",
                Titles = new[] { "Ba chú chất nhờn", "Dấu sét trên cỏ", "Lối mòn đầu đồi", "Dơi gió ghé chơi", "Mũi tên lên trời", "Bầy nhờn trưa nắng", "Tổ chim sẻ", "Vòng cỏ xoay", "Đầu đàn đồi cỏ" },
            },
            new HuntMap
            {
                Name = "Rừng Nấm", Blurb = "Rừng rậm đầy nấm phát sáng. Nấm độc bắn bào tử dọc vệt đỏ: bước ngang là né được.",
                Arena = 1, Kin = 1, Pool = new[] { Slime, Mush, Bat }, From = new[] { 1, 1, 3 }, Boss = MonsterKind.MushroomKing, BossName = "Chúa Nấm",
                Titles = new[] { "Nấm độc ven rừng", "Chiếc lá che mưa", "Dơi hang nấm", "Đầu đàn dưới tán nấm", "Vết cào trên thân cây", "Bào tử bay", "Tổ chim gõ kiến", "Trái tim rêu xanh", "Hõm nấm khổng lồ" },
            },
            new HuntMap
            {
                Name = "Hồ Sương", Blurb = "Hồ nước phủ sương mờ, lội nước thì chậm chân. Đá rêu cuộn tròn lăn tới.",
                Arena = 2, Kin = 2, Pool = new[] { Slime, Rock, Bat, Mush }, From = new[] { 1, 1, 2, 5 }, Boss = MonsterKind.StoneGolem, BossName = "Người Đá Sương",
                Titles = new[] { "Đá rêu bờ hồ", "Gai nhọn dưới nước", "Dơi mặt hồ", "Đầu đàn trong sương", "Tiếng gầm vọng núi", "Nấm trôi sông", "Tổ vịt trời", "Mành lưới cũ", "Cầu ván gãy" },
            },
            new HuntMap
            {
                Name = "Núi Lửa", Blurb = "Đất nứt đỏ rực, tro bay mù trời. Heo rừng lao húc theo đường thẳng.",
                Arena = 0, Kin = 3, Pool = new[] { Slime, Boar, Bat, Rock }, From = new[] { 1, 1, 2, 5 }, Boss = MonsterKind.BoarChief, BossName = "Heo Lửa Đầu Đàn",
                Titles = new[] { "Lốc tro", "Heo rừng nham thạch", "Dơi lửa", "Số tám trên đá", "Đá nung", "Dốc tro nóng", "Tổ chim lửa", "Cá vượt dung nham", "Đầu đàn miệng núi" },
                Ground = "#6B4438", Leaf = "#C4703A", Fog = "#E08A5A", Tint = 0.72f, FogMix = 0.6f, Hour = 17.4f,
            },
            new HuntMap
            {
                Name = "Hang Pha Lê", Blurb = "Nấm khổng lồ và đá pha lê tím. Tiếng dơi dội khắp hang.",
                Arena = 1, Kin = 4, Pool = new[] { Bat, Rock, Mush, Boar }, From = new[] { 1, 1, 2, 5 }, Boss = MonsterKind.CrystalGolem, BossName = "Người Đá Pha Lê",
                Titles = new[] { "Dơi pha lê", "Đá tím chắn lối", "Đồng hồ cát", "Đầu đàn hang sâu", "Heo lạc hang", "Vách đá vọng", "Tổ chim hang", "Mưa mảnh pha lê", "Lòng hang" },
                Ground = "#5A5288", Leaf = "#8C7BD6", Fog = "#7466B8", Tint = 0.6f, FogMix = 0.65f, Hour = 20.5f,
            },
            new HuntMap
            {
                Name = "Đồng Hoàng Hôn", Blurb = "Đồng cỏ vàng rực lúc chiều xuống, bầy quái kéo về đông nghịt.",
                Arena = 0, Kin = 0, Pool = new[] { Slime, Boar, Bat, Mush }, From = new[] { 1, 1, 1, 4 }, Boss = MonsterKind.KingSlime, BossName = "Vua Nhờn Hoàng Kim",
                Titles = new[] { "Ngôi sao đầu tiên", "Heo trên đồng", "Gió chiều", "Đầu đàn cỏ cháy", "Nấm bên đường", "Suối trong lòng đất", "Tổ chim di cư", "Bầy về chuồng", "Vệt nắng cuối" },
                Ground = "#D8A548", Leaf = "#E8923C", Fog = "#F6C489", Tint = 0.55f, FogMix = 0.4f, Hour = 17.8f,
            },
            new HuntMap
            {
                Name = "Rừng Đêm", Blurb = "Rừng nấm lúc nửa đêm, chỉ còn mũ nấm phát sáng soi đường.",
                Arena = 1, Kin = 1, Pool = new[] { Mush, Bat, Slime, Rock }, From = new[] { 1, 1, 1, 3 }, Boss = MonsterKind.MushroomKing, BossName = "Chúa Nấm Đêm",
                Titles = new[] { "Mắt trong bóng tối", "Bầy dơi nửa đêm", "Đá ngủ", "Đầu đàn không ngủ", "Vương miện rơi", "Nấm mộng", "Tổ cú mèo", "Tiếng động sau lưng", "Trăng khuất" },
                Ground = "#2F4A5E", Leaf = "#3E6E8E", Fog = "#30496B", Tint = 0.5f, FogMix = 0.75f, Hour = 23f,
            },
            new HuntMap
            {
                Name = "Hồ Băng", Blurb = "Mặt hồ đóng băng trắng xóa. Quái ở đây dày da, phải phá ấn mới đau.",
                Arena = 2, Kin = 2, Pool = new[] { Slime, Rock, Bat, Boar }, From = new[] { 1, 1, 1, 3 }, Boss = MonsterKind.StoneGolem, BossName = "Người Đá Băng",
                Titles = new[] { "Băng mỏng", "Đá trượt băng", "Heo tuyết", "Cỏ bốn lá dưới tuyết", "Bão tuyết", "Dấu chân lạ", "Tổ chim cánh cụt", "Khe nứt", "Đầu đàn băng giá" },
                Ground = "#DCEBF5", Leaf = "#CFE4F0", Fog = "#E9F4FB", Tint = 0.78f, FogMix = 0.7f, Hour = 9f, Frozen = true,
            },
            new HuntMap
            {
                Name = "Đỉnh Mây", Blurb = "Đỉnh núi trên biển mây. Gió mạnh, dơi bay thành đàn.",
                Arena = 0, Kin = 4, Pool = new[] { Bat, Boar, Rock, Mush }, From = new[] { 1, 1, 1, 3 }, Boss = MonsterKind.BoarChief, BossName = "Heo Sấm Đầu Đàn",
                Titles = new[] { "Trên biển mây", "Heo gió", "Viên ngọc đứng yên", "Đầu đàn đỉnh gió", "Mây giông", "Đá treo", "Tổ đại bàng", "Lưng chừng trời", "Cổng gió" },
                Ground = "#A9C4DA", Leaf = "#BFD8EC", Fog = "#FFFFFF", Tint = 0.5f, FogMix = 0.8f, Hour = 6.5f,
            },
            new HuntMap
            {
                Name = "Cổng Sao", Blurb = "Cổng đá cổ dưới trời sao, nơi mọi loài quái tụ về. Chỉ dành cho bé giỏi nhất.",
                Arena = 0, Kin = 3, Pool = new[] { Rock, Boar, Bat, Mush, Slime }, From = new[] { 1, 1, 1, 1, 1 }, Boss = MonsterKind.CrystalGolem, BossName = "Người Đá Sao",
                Titles = new[] { "Mặt mèo trên trời", "Mưa sao băng", "Bầy canh cổng", "Đầu đàn cổng sao", "Vòng xoáy bạc", "Bóng cũ trở lại", "Tổ phượng hoàng", "Bậc thang sáng", "Trước cổng" },
                Ground = "#5B3E8C", Leaf = "#E08BD0", Fog = "#5A3C96", Tint = 0.55f, FogMix = 0.7f, Hour = 1f,
            },
        };

        public static int Count => Table.Length;

        public static HuntMap Get(int map) => Table[Math.Max(0, Math.Min(Table.Length - 1, map))];

        public static IReadOnlyList<HuntMap> All => Table;
    }
}
