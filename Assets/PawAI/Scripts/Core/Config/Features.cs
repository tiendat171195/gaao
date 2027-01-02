namespace PawAI.Core
{
    /// <summary>
    /// Công tắc tính năng của bản phát hành (C# thuần, test được). Phase 1 (Dat, 11/12/2026): gác lại 5 tính năng vì cần thêm model /
    /// map — Đi dạo, PvP, Dạy trò, Bếp nhỏ, Quầy hàng + phụ kiện. Code + dữ liệu lưu của chúng vẫn giữ nguyên (service vẫn chạy,
    /// file save không đổi), chỉ ẩn mọi lối vào: vật trong vườn, nút, thẻ sổ tay, mẹo, nhiệm vụ ngày, mong muốn của bé, chữ hướng dẫn.
    /// Bật lại 1 tính năng = đổi giá trị mặc định ở <see cref="Reset"/> (hoặc bảng DEV ▸ "Tính năng gác lại", có tác dụng lần mở app sau).
    /// Các nút DEV mở thẳng các màn này (quầy hàng, đấu trường...) vẫn chạy được để test.
    /// </summary>
    public static class Features
    {
        /// <summary>
        /// Đi dạo (biển gỗ ▸ Đi dạo cùng bé, thẻ Đi dạo trong sổ tay, mong muốn / nhiệm vụ đi dạo). Dat 15/12: làm lại thành tính năng
        /// chính, chill, chữa lành cho người không thích đánh nhau, nên không còn gác: mặc định bật, không tính vào nhóm gác lại.
        /// </summary>
        public static bool Walks;

        /// <summary>
        /// PvP = đấu 1vs1 (cổng đấu trường ở sân sau, cạnh hòm thư ▸ sảnh ▸ DuelScene, nhiệm vụ đấu PvP; GDD G52). Đấu hình nộm ở sân tập +
        /// Thám hiểm không thuộc PvP. Dat 16/12: "bật lên trong giao diện game luôn" — mặc định bật, không tính vào nhóm gác lại.
        /// Chưa có máy chủ (Resources/PawAIServer.txt trống) thì đấu với người chơi ảo ngay trên máy.
        /// </summary>
        public static bool Pvp;

        /// <summary>
        /// Leo tháp (GDD G53): 100 tầng đấu 1vs1 với bot — bé nhiễm bóng + quái rừng, boss mỗi 10 tầng, 10 chủ đề. Cổng đấu trường
        /// mở khi bật PvP hoặc Leo tháp (chỉ bật tháp thì cổng mở thẳng bản đồ tháp). Dat 16/12: mặc định bật (sảnh đấu trường ▸ nút Leo tháp),
        /// không tính vào nhóm gác lại.
        /// </summary>
        public static bool Tower;

        /// <summary>Dạy trò (thẻ Trò trong sổ tay, giữ bé + vuốt mũi tên, bé tự làm trò, mong muốn / nhiệm vụ làm trò).</summary>
        public static bool Tricks;

        /// <summary>Bếp nhỏ (giỏ quả ▸ Nấu món / Hộp món, nồi trên giỏ, món khoái + sổ công thức, mong muốn ăn món nấu).</summary>
        public static bool Kitchen;

        /// <summary>
        /// Quầy hàng (quầy trong vườn, chạm Coin trên HUD = mở quầy): kệ Thức ăn (hạt, sữa, pate... mọi món ở khay chòi ăn đều mua
        /// bằng Coin), Đồ chơi 1 lần (pháo hoa, đèn trời), Thuốc &amp; vitamin (kèm nước tăng lực), Túi đồ. Dat 18/12 làm lại quầy
        /// ("không giữ các phần trước đó"): bật mặc định, không còn tính là "gác lại" (thức ăn phải mua ở đây). Các mục của quầy cũ
        /// nằm ở <see cref="DurableGoods"/>, <see cref="SeedShop"/>, <see cref="ShopAds"/>: đều tắt.
        /// </summary>
        public static bool Shop;

        /// <summary>
        /// Đồ lâu dài của quầy cũ: phụ kiện, trang trí, đồ chơi trong vườn (mua 1 lần, có mãi). Gác theo lời Dat 18/12 "Làm lại phần cửa
        /// hàng (không giữ các phần trước đó)". Đồ đã có từ trước vẫn nằm trong vườn / trên người bé; bé chưa có đồ chơi thì được tặng
        /// trái bóng; lên Ultimate tặng Coin thay vương miện; lên Adult vẫn được tặng 1 món trang trí theo hệ.
        /// </summary>
        public static bool DurableGoods;

        /// <summary>2 nút "Xem quảng cáo" (+Coin, +năng lượng) của quầy cũ. Gác cùng đợt với <see cref="DurableGoods"/>.</summary>
        public static bool ShopAds;

        /// <summary>
        /// Mua hạt giống (luống hết hạt ▸ "Mua hạt giống", và mục Hạt giống trong quầy). Phase 1 gác (Dat 11/12: "Ẩn hạt
        /// giống vườn trồng rau luôn"): hạt chỉ có từ gói khởi đầu, săn quái, quà tình thân, quà lên Teen; vườn rau vẫn gieo / tưới / hái.
        /// </summary>
        public static bool SeedShop;

        /// <summary>
        /// Sổ tay đầy đủ (Sở thích, Trò, Kỷ niệm, Đi dạo, Bộ não). Phase 1 gác (Dat 11/12: "Ẩn sổ tay luôn... Mong muốn tình thân thì giữ
        /// lại... giữ phần nhật ký suy nghĩ hàng ngày của bé"): gốc cây + nút tên bé mở "Nhật ký của bé" chỉ có thẻ Tình thân + Nhật ký.
        /// </summary>
        public static bool Book;

        /// <summary>
        /// Battle pass free + VIP với nhiệm vụ kiếm điểm (GDD G92, Dat 26/12), thay cho 3 nhiệm vụ ngày trả Coin ở hòm thư (Phase 7.3, từng ẩn từ 12/12).
        /// Bật mặc định, không tính vào nhóm gác lại. Tắt thì menu không có mục Battle pass, nhiệm vụ không đếm; điểm danh vẫn tự mở.
        /// </summary>
        public static bool BattlePass;

        /// <summary>
        /// Khu tưởng niệm (Phase 2.1 / 15.4): bia đá trên đồi + bia mộ khắc tên, ảnh của từng bé đã mất, cảnh camera lia sang bia
        /// mới nhô lên lúc bé mất. Phase 1 gác (Dat 13/12: "Tạm ẩn phần mộ luôn, sẽ làm ở phase khác"): vườn không dựng tượng đá lẫn
        /// bia; bé mất thì camera sang thẳng quả trứng. Dữ liệu bia mộ vẫn ghi vào file lưu như cũ (bật lại là hiện đủ bia cũ).
        /// </summary>
        public static bool Memorial;

        /// <summary>
        /// Hình nộm ở sân sau (1 con, vật trang trí): chạm vào là bé ra cào móng / khoe chiêu, được Sức mạnh; bé cũng tự ra chơi. Dat 26/12: bỏ hẳn mode đánh
        /// với hình nộm (Huấn luyện, Đấu thử, Sổ chiêu, bảng luyện vẽ), chỉ giữ 1 con. Lên Ultimate KHÔNG đòi 4 chiêu học ở sân tập như bản cũ
        /// (GameBootstrap giữ <c>EvolutionConfig.UltimateNeedsSkills</c> = false).
        /// </summary>
        public static bool TrainingGround;

        /// <summary>
        /// Trứng nở ra đủ 12 loài (bốc theo độ hiếm). Phase 1 chỉ có Mèo (Dat: "Cat only"; model 3D mới có đủ 12 dạng Mèo) nên mặc
        /// định tắt: thú mới + trứng sau khi bé mất đều là Mèo. Không thuộc nhóm "tính năng gác lại" của bảng DEV (bật nó lên thì
        /// loài khác mượn tạm model Mèo). Test bộ loài Phase 19 tự bật.
        /// </summary>
        public static bool AllSpecies;

        /// <summary>
        /// Vòm hồng / vườn bướm (đồ trang trí FlowerArch). Dat 17/12 tạm tắt ("cổng vườn bướm tạm off, bướm thì vẫn giữ"), 23/12 bật lại ở chỗ mới:
        /// vườn nào cũng có sẵn, bắc qua đầu lối dạo ven hồ (GardenSpots.Decor). Tắt thì vườn không dựng vòm, bướm bay trong vườn vẫn có.
        /// Không thuộc nhóm "gác lại" của bảng DEV.
        /// </summary>
        public static bool FlowerArch;

        /// <summary>
        /// Đá chọn hệ (GDD G89, Dat 26/12: "hỏi họ có muốn mua đá để tiến hóa theo hệ mong muốn không, nếu không sẽ tiến hóa theo rule hiện tại").
        /// Tắt thì chạm bé là lớn luôn theo luật cũ, quầy không bán đá.
        /// </summary>
        public static bool ElementStone;

        /// <summary>Mua bằng tiền thật (GDD G90). Tắt thì không bán Ngọc Mắt Mèo nữa; Ngọc đã có vẫn tiêu được, đơn đã trả tiền vẫn được giao đủ.</summary>
        public static bool RealMoney;

        /// <summary>
        /// Bạn bè (GDD G103): kết bạn bằng mã, nhắn tin, khiêu chiến, qua thăm nhà bạn cho 2 bé chơi với nhau. Chưa có máy chủ thì bạn là hàng xóm của game.
        /// </summary>
        public static bool Friends;

        /// <summary>Công viên chung (GDD G108): biển gỗ ▸ Ra ngoài ▸ Công viên. Chưa có máy chủ thì chỉ gặp bé hàng xóm của game.</summary>
        public static bool Park;

        static Features() => Reset();

        /// <summary>Về đúng bản Phase 1: mọi tính năng gác lại đều tắt (đi dạo, PvP 1vs1, Leo tháp bật).</summary>
        public static void Reset()
        {
            Walks = true;   // Dat 15/12: đi dạo là tính năng chính, không gác nữa
            Pvp = true;     // Dat 16/12: cổng đấu trường hiện trong vườn
            Tower = true;   // Dat 16/12
            Tricks = false;
            Kitchen = false;
            Shop = true;   // Dat 18/12: quầy hàng làm lại, thức ăn mua bằng Coin
            DurableGoods = false;   // Dat 18/12: "không giữ các phần trước đó" (phụ kiện, trang trí, đồ chơi vườn)
            ShopAds = false;
            SeedShop = false;
            Book = false;
            BattlePass = true;   // Dat 26/12
            Memorial = false;
            TrainingGround = true;   // Dat 16/12: sân tập + đấu trường gộp ở sân sau
            AllSpecies = false;
            FlowerArch = true;   // Dat 23/12: bật lại vòm hồng, dời ra lối dạo ven hồ
            ElementStone = true;   // Dat 26/12
            RealMoney = true;      // Dat 26/12
            Friends = true;
            Park = true;
        }

        /// <summary>Bật hết (bảng DEV / test của các tính năng đã gác).</summary>
        public static void EnableAll()
        {
            Walks = true;
            Pvp = true;
            Tower = true;
            Tricks = true;
            Kitchen = true;
            Shop = true;
            DurableGoods = true;
            ShopAds = true;
            SeedShop = true;
            Book = true;
            BattlePass = true;
            Memorial = true;
            TrainingGround = true;
            ElementStone = true;
            RealMoney = true;
            Friends = true;
            Park = true;
        }

        /// <summary>Mọi tính năng gác lại đều đang tắt (đúng bản Phase 1). Đi dạo, PvP, Leo tháp, sân tập, quầy hàng không còn là gác lại.</summary>
        public static bool IsPhase1 => !Tricks && !Kitchen && !DurableGoods && !ShopAds && !SeedShop && !Book && !Memorial;

        /// <summary>Số tính năng gác lại đang bật (bảng DEV hiện).</summary>
        public static int DeferredOn => (Tricks ? 1 : 0) + (Kitchen ? 1 : 0) + (DurableGoods ? 1 : 0) + (ShopAds ? 1 : 0) +
                                       (SeedShop ? 1 : 0) + (Book ? 1 : 0) +
                                       (Memorial ? 1 : 0);
    }
}
