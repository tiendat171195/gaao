namespace PawAI.Garden
{
    /// <summary>Lời kể về từng chốn nhỏ (23/12): giác quan dẫn đường lúc bé rủ, trang sổ đi dạo (cách chơi từng chỗ nằm ở Walk/View/NookPlays.cs). Chỗ chưa tìm ra chỉ hé 1 câu gợi ý.</summary>
    public static class NookBook
    {
        public const int Count = 8;

        public static string Name(int id)
        {
            WalkMap m = WalkMap.For(WalkRoute.HillsAndStream);
            return id >= 0 && id < m.Nooks.Count ? m.Nooks[id].Name : null;
        }

        /// <summary>Lúc bé dừng lại đánh hơi: tai nghe, mũi ngửi thấy gì (`name` = tên bé).</summary>
        public static string Sense(NookAct act, string name)
        {
            switch (act)
            {
                case NookAct.Swing: return name + " vểnh tai… có tiếng dây thừng kẽo kẹt";
                case NookAct.Breathe: return name + " nghe tiếng nước đổ rì rào phía kia";
                case NookAct.Chimes: return name + " nghe leng keng trong gió";
                case NookAct.Lamps: return name + " đánh hơi thấy mùi dầu đèn ấm ấm";
                case NookAct.Glow: return name + " thấy gì đó lấp ló sáng trong rừng";
                case NookAct.Cairn: return name + " thấy gió thổi lên từ dưới thung lũng";
                case NookAct.LeafBoat: return name + " ngửi thấy mùi sen";
                default: return name + " ngửi thấy hương hoa thoang thoảng";
            }
        }

        /// <summary>Trang sổ khi đã tìm ra: ở đó có gì.</summary>
        public static string Story(NookAct act)
        {
            switch (act)
            {
                case NookAct.Swing: return "Xích đu treo dưới cành sồi già, trước mặt là đồng hoa";
                case NookAct.Breathe: return "Thác nhỏ đầu nguồn suối, ngồi thở cùng nhau thật chậm";
                case NookAct.Chimes: return "Chuông gió dưới cây đứng một mình giữa đồi cỏ hồng";
                case NookAct.Lamps: return "Miếu mèo đá trong rừng, mỗi lần ghé thắp thêm một ngọn đèn";
                case NookAct.Glow: return "Gốc cây rỗng có nấm phát sáng, chạm vào nghe như tiếng đàn";
                case NookAct.Cairn: return "Mỏm đá nhìn xuống hồ và ruộng bậc thang, mỗi lần ghé xếp thêm một hòn đá";
                case NookAct.LeafBoat: return "Cầu gỗ ra ao sen, thả chiếc thuyền lá cho trôi";
                default: return "Lối đi dưới giàn hoa tím rủ, cánh hoa rơi đầy tay";
            }
        }

        /// <summary>Trang sổ khi chưa tìm ra: gợi ý nhẹ nó nằm ở đâu, không nói tên.</summary>
        public static string Clue(NookAct act)
        {
            switch (act)
            {
                case NookAct.Swing: return "Gần cây sồi già, ngay trước ngã rẽ đầu tiên";
                case NookAct.Breathe: return "Đi ngược dòng suối tới tận đầu nguồn";
                case NookAct.Chimes: return "Có tiếng leng keng trên đồi cỏ hồng";
                case NookAct.Lamps: return "Sâu trong rừng thông, chỗ có cây phong đỏ";
                case NookAct.Glow: return "Trong rừng thông, về tối dễ thấy hơn";
                case NookAct.Cairn: return "Ra khỏi rừng, trước khi lên tới đỉnh đồi";
                case NookAct.LeafBoat: return "Bên cái ao dưới chân đồi";
                default: return "Theo mùi hương trên lối cẩm tú cầu";
            }
        }

        /// <summary>Tả cho LLM (chỉ có chuyện thật trong game).</summary>
        public static string Scene(NookAct act)
        {
            switch (act)
            {
                case NookAct.Swing: return "chiếc xích đu treo dưới cây sồi già, trước mặt là đồng hoa";
                case NookAct.Breathe: return "cái thác nhỏ đầu nguồn suối, hơi nước mát rượi";
                case NookAct.Chimes: return "chùm chuông gió treo dưới cái cây đứng một mình giữa đồi cỏ hồng";
                case NookAct.Lamps: return "ngôi miếu mèo bằng đá trong rừng, có mấy ngọn đèn dầu nhỏ";
                case NookAct.Glow: return "gốc cây rỗng mọc đầy nấm phát sáng trong rừng";
                case NookAct.Cairn: return "mỏm đá nhìn xuống thung lũng có hồ nước và ruộng bậc thang";
                case NookAct.LeafBoat: return "cầu gỗ nhỏ chìa ra ao sen, có chiếc thuyền lá";
                default: return "giàn hoa tím rủ xuống như mưa";
            }
        }
    }
}
