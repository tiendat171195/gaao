namespace PawAI.Battle
{
    /// <summary>
    /// Bộ màu của 1 chủ đề tháp (22/12, C# thuần, mã màu #RRGGBB): dùng chung cho bản đồ tháp (trời, dãy bóng xa / gần, tường tháp, ánh sáng)
    /// và sân đấu của khối đó — nhìn bản đồ thấy khối màu gì thì vào trận đúng màu đó.
    /// </summary>
    public sealed class TowerLook
    {
        /// <summary>Bản đồ: trời trên / dưới, dãy bóng xa / gần, đá tường tháp, ánh sáng riêng của chủ đề (nấm, pha lê, dung nham...).</summary>
        public string SkyTop, SkyLow, Far, Near, Stone, Glow;

        /// <summary>Khối ban ngày (đồi cỏ, đồng tuyết, sa mạc): mặt trời thay trăng, ít sao.</summary>
        public bool Day;
    }

    /// <summary>Màu của 10 chủ đề, cùng thứ tự với <see cref="TowerBook.Themes"/>.</summary>
    public static class TowerLooks
    {
        private static readonly TowerLook[] All =
        {
            new TowerLook { SkyTop = "#150F33", SkyLow = "#51357F", Far = "#3A2A68", Near = "#1F1744", Stone = "#6A5F88", Glow = "#7DF0CF" },                  // Rừng Nấm
            new TowerLook { SkyTop = "#0E2233", SkyLow = "#5E8FA5", Far = "#3B6A80", Near = "#1C3D50", Stone = "#64808F", Glow = "#B5F0F5" },                  // Hồ Sương Mù
            new TowerLook { SkyTop = "#1F5F92", SkyLow = "#A9D9A0", Far = "#5E9E7C", Near = "#2E6649", Stone = "#8B9A80", Glow = "#F2F7A6", Day = true },       // Đồi Cỏ Gió
            new TowerLook { SkyTop = "#160B33", SkyLow = "#7245B8", Far = "#46298A", Near = "#271557", Stone = "#67549A", Glow = "#D3A8FF" },                  // Hang Pha Lê
            new TowerLook { SkyTop = "#25090F", SkyLow = "#C24A22", Far = "#6B201A", Near = "#38100F", Stone = "#7A4E45", Glow = "#FFA24A" },                  // Núi Lửa
            new TowerLook { SkyTop = "#0E1C13", SkyLow = "#5D7C2C", Far = "#355226", Near = "#1C2F18", Stone = "#687447", Glow = "#C2F564" },                  // Đầm Lầy Độc
            new TowerLook { SkyTop = "#2C5488", SkyLow = "#C5E1F2", Far = "#8FB6D6", Near = "#5684AB", Stone = "#94AEC6", Glow = "#EAFBFF", Day = true },       // Đồng Tuyết
            new TowerLook { SkyTop = "#6A3431", SkyLow = "#F3BC74", Far = "#C78750", Near = "#8A5436", Stone = "#B38E60", Glow = "#FFE7A6", Day = true },       // Sa Mạc Cát
            new TowerLook { SkyTop = "#07060F", SkyLow = "#352A63", Far = "#211A44", Near = "#120E27", Stone = "#4A4468", Glow = "#A98BFF" },                  // Thành Cổ Bóng Tối
            new TowerLook { SkyTop = "#080D20", SkyLow = "#466199", Far = "#2A3F6C", Near = "#162345", Stone = "#53628A", Glow = "#A6DCFF" },                  // Đỉnh Tháp Sấm
        };

        public static int Count => All.Length;

        public static TowerLook Of(int block) => All[block < 0 ? 0 : block >= All.Length ? All.Length - 1 : block];

        /// <summary>Màu sáng của 5 hệ trên bản đồ tháp (vòng ấn + ngọc ở bệ tầng, vòng chọn); null = không hệ.</summary>
        public static string ElementHex(BattleElement e)
        {
            switch (e)
            {
                case BattleElement.Fire: return "#FF7A4A";
                case BattleElement.Water: return "#4FA8FF";
                case BattleElement.Light: return "#FFD95C";
                case BattleElement.Shadow: return "#A07BFF";
                case BattleElement.Steel: return "#BFD0E0";
                default: return null;
            }
        }
    }
}
