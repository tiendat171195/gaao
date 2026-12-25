using System;
using System.Collections.Generic;

namespace PawAI.Battle
{
    /// <summary>
    /// Kịch bản quái của Săn quái (vẽ đường săn, G70 → G75 đủ 3 chương): quái kéo tới theo ĐỘI HÌNH (hàng dọc, cánh cung, vòng vây) để có hình mà vẽ,
    /// 1 phần mang ấn trên đầu phải vẽ đúng hình mới phá. <see cref="HuntPlan.Create"/> gọi vào đây rồi đánh dấu con nào là quái phụ.
    ///  * Chương 1 Đồi Cỏ Gió: làm quen từng hình.
    ///  * Chương 2 Rừng Nấm: nấm độc đứng xa bắn, phải lao tới hoặc gom; ấn 2 lớp, có hình xoắn từ sớm.
    ///  * Chương 3 Hồ Sương: Đá Rêu trâu đi đầu mang ấn, cuộn tròn lăn tới; ấn 2–3 lớp, nước làm chậm.
    /// </summary>
    public static class HuntScripts
    {
        private const float Right = 0f, Left = (float)Math.PI;
        private const Shape V = Shape.V, Hat = Shape.Caret, Bolt = Shape.Z, Round = Shape.Circle, Curl = Shape.Spiral;

        /// <summary>Dựng các đợt quái cho `p` (đã có chương, số màn, mục tiêu). `pool` = bầy của chương, con đặc trưng đứng đầu.</summary>
        public static void Build(HuntPlan p, MonsterKind[] pool)
        {
            switch (p.Region)
            {
                case 0: Hills(p); break;
                case 1: Mushrooms(p); break;
                default: Lake(p, pool); break;   // chương sau mượn đội hình Hồ Sương với bầy của mình, tới lúc mở thì soạn riêng
            }
        }

        private static void Hills(HuntPlan p)
        {
            const MonsterKind Slime = MonsterKind.Slime, Bat = MonsterKind.Bat;
            switch (p.Number)
            {
                case 1:   // hàng dọc, cánh cung để kéo nét dài; làm quen ấn V rồi ∧
                    p.PathAtk = 0.78f;   // màn đầu tiên: cho tay mới dễ thở
                    p.Waves.Add(Wave(Column(Slime, 6, Right, 0f), Column(Slime, 5, Left, 0.6f)));
                    p.Waves.Add(Wave(Seal(Bow(Slime, 4, Right, 0.8f, 0f), V), Bow(Slime, 8, Left, 1.7f, 0.8f)));
                    p.Waves.Add(Wave(Column(Slime, 6, Right + 0.35f, 0f), Seal(Bow(Slime, 4, Left, 0.9f, 0.5f), Hat), Column(Slime, 4, Left - 0.4f, 0.8f)));
                    p.Waves.Add(Wave(Ring(Slime, Slime, 12, 0f), Seal(Bow(Slime, 3, Right, 0.7f, 1f), V)));
                    p.Waves.Add(Wave(Seal(Bow(Slime, 4, Left, 0.8f, 0f), V), Seal(Bow(Slime, 4, Right, 0.8f, 0.2f), Hat), Bow(Slime, 8, Right, 1.8f, 1.2f)));
                    p.Waves.Add(Wave(Seal(Bow(Slime, 3, Left, 0.6f, 0f), V, Hat), Seal(Bow(Slime, 3, Right, 0.6f, 0.2f), Hat, V), Column(Slime, 6, Left + 0.5f, 1f), Column(Slime, 6, Right - 0.5f, 0.6f)));
                    break;
                case 2:   // dơi lượn nhanh, vòng vây; ấn tròn + ấn V
                    p.PathAtk = 0.84f;
                    p.Waves.Add(Wave(Bow(Bat, 8, Right, 1.6f, 0f), Column(Slime, 5, Left, 0.6f)));
                    p.Waves.Add(Wave(Seal(Ring(Slime, Slime, 5, 0f), Round), Column(Bat, 5, Left + 0.4f, 0.8f), Column(Bat, 5, Right - 0.4f, 0.8f)));
                    p.Waves.Add(Wave(Ring(Slime, Bat, 11, 0f), Seal(Bow(Bat, 4, Left, 0.9f, 1.2f), V)));
                    p.Waves.Add(Wave(Seal(Bow(Slime, 4, Right, 0.7f, 0f), Round), Seal(Bow(Bat, 4, Left, 0.8f, 0.4f), V), Column(Slime, 6, Left - 0.5f, 1f)));
                    p.Waves.Add(Wave(Bow(Bat, 9, Left, 1.8f, 0f), Seal(Column(Slime, 4, Right, 0.6f), Hat)));
                    p.Waves.Add(Wave(Seal(Ring(Bat, Slime, 6, 0f), Round, V), Column(Bat, 6, Right + 0.5f, 1.2f), Column(Slime, 5, Left - 0.5f, 0.8f)));
                    break;
                case 3:   // hái quả giữa đàn: từng tốp kéo tới mãi; ấn Z
                    p.GoalCount = 20;
                    p.Waves.Add(Wave(Column(Slime, 7, Right, 0f), Seal(Bow(Bat, 3, Left, 0.7f, 0.8f), Bolt)));
                    p.Waves.Add(Wave(Bow(Bat, 7, Left, 1.6f, 0f), Seal(Bow(Slime, 3, Right, 0.6f, 0.6f), Bolt)));
                    p.Waves.Add(Wave(Bow(Slime, 8, Right - 0.4f, 1.7f, 0f), Seal(Bow(Slime, 3, Left, 0.6f, 0.6f), V)));
                    p.Waves.Add(Wave(Column(Bat, 6, Right + 0.4f, 0f), Seal(Bow(Slime, 3, Left, 0.7f, 0.4f), Round, Bolt)));
                    break;
                case 4:   // (bé Child: đàn cắn nhẹ hơn 1 chút vì có nhiều con mang ấn cùng lúc) đầu đàn đeo 3 lớp ấn + vệ sĩ
                    p.PathAtk = 0.72f;
                    p.Waves.Add(Wave(Column(Slime, 6, Right, 0f), Seal(Bow(Bat, 4, Left, 0.8f, 0.5f), Hat), Column(Bat, 5, Left + 0.6f, 0.6f)));
                    p.Waves.Add(Wave(Ring(Bat, Slime, 11, 0f), Seal(Bow(Slime, 4, Right, 0.8f, 1f), Bolt)));
                    p.Waves.Add(Wave(Seal(Column(Bat, 4, Right - 0.5f, 0f), Round), Seal(Column(Slime, 4, Left + 0.3f, 0.3f), Hat), Bow(Slime, 8, Left, 1.7f, 1f)));
                    p.Waves.Add(Wave(Seal(Bow(Slime, 4, Right, 0.8f, 0f), Bolt, Hat), Bow(Bat, 9, Left, 1.8f, 0.6f)));
                    p.Waves.Add(Wave(Seal(Elite(Slime, Right), Hat, Bolt, Round), Bow(Slime, 7, Right, 1.4f, 0.4f), Seal(Bow(Bat, 4, Left, 0.9f, 1.5f), Bolt), Bow(Bat, 6, Left, 1.7f, 1.5f)));
                    break;
                case 5:   // giữ tổ: quái cướp tổ mang ấn, không phá kịp thì tổ bị cắn; thêm ấn xoắn
                    p.PathAtk = 0.75f;
                    p.Waves.Add(Wave(Raid(Column(Slime, 6, Right, 0f), 2), Seal(Raid(Bow(Bat, 4, Left, 0.8f, 0.8f), 2), Hat)));
                    p.Waves.Add(Wave(Seal(Raid(Bow(Slime, 4, Left, 0.8f, 0f), 2), Curl), Bow(Bat, 8, Right, 1.6f, 0.8f)));
                    p.Waves.Add(Wave(Raid(Ring(Slime, Bat, 11, 0f), 3), Seal(Bow(Bat, 4, Right, 0.8f, 1.2f), V)));
                    p.Waves.Add(Wave(Seal(Raid(Column(Bat, 4, Right, 0f), 2), Bolt), Raid(Column(Slime, 6, Left - 0.3f, 0.5f), 3), Bow(Bat, 5, Right, 1.6f, 1f)));
                    p.Waves.Add(Wave(Seal(Raid(Column(Slime, 4, Right - 0.4f, 0f), 2), Curl, Bolt), Seal(Raid(Column(Bat, 4, Left, 0.5f), 2), Hat), Bow(Bat, 8, Left, 1.8f, 1.2f)));
                    break;
                default:   // trùm: 2 đàn trước, rồi trùm + 2 cánh; trùm tự bật ấn hộ thể 3 lần
                    p.PathAtk = 0.56f;
                    p.Waves.Add(Wave(Bow(Slime, 7, Right, 1.6f, 0f), Seal(Bow(Bat, 4, Left, 0.8f, 0.6f), V)));
                    p.Waves.Add(Wave(Column(Bat, 6, Left, 0f), Seal(Bow(Slime, 4, Right, 0.8f, 0.5f), Bolt), Column(Slime, 5, Right + 0.6f, 0.6f)));
                    p.Waves.Add(Wave(One(MonsterKind.KingSlime, Right, 0f), Bow(Slime, 6, Left, 1.5f, 1.2f), Seal(Bow(Bat, 4, Left + 0.7f, 0.7f, 1.5f), Hat)));
                    break;
            }
        }

        private static void Mushrooms(HuntPlan p)
        {
            const MonsterKind Slime = MonsterKind.Slime, Bat = MonsterKind.Bat, Mush = MonsterKind.Mushroom;
            switch (p.Number)
            {
                case 1:   // nấm đứng xa bắn, chất nhờn che phía trước: lao xuyên hàng trước rồi nện V, khoanh tròn gom nấm
                    p.PathAtk = 1.0f;
                    p.Waves.Add(Wave(Column(Slime, 6, Right, 0f), Seal(Bow(Mush, 3, Left, 0.8f, 0.5f), V)));
                    p.Waves.Add(Wave(Bow(Bat, 8, Left, 1.6f, 0f), Seal(Bow(Mush, 4, Right, 0.9f, 0.5f), Round)));
                    p.Waves.Add(Wave(Ring(Slime, Bat, 11, 0f), Seal(Bow(Mush, 3, Left, 0.6f, 1f), Hat)));
                    p.Waves.Add(Wave(Seal(Bow(Mush, 4, Right, 0.8f, 0f), V, Round), Column(Slime, 6, Left + 0.4f, 0.6f), Column(Bat, 4, Left - 0.4f, 0.8f)));
                    p.Waves.Add(Wave(Seal(Ring(Mush, Slime, 6, 0f), Round), Bow(Bat, 8, Right, 1.8f, 1f)));
                    p.Waves.Add(Wave(Seal(Bow(Mush, 3, Left, 0.6f, 0f), Hat, V), Seal(Bow(Mush, 3, Right, 0.6f, 0.2f), V, Hat), Bow(Slime, 8, Left, 1.8f, 1f)));
                    break;
                case 2:   // dơi hang nấm: đàn dơi đông nhất game; ấn Z và ấn xoắn
                    p.PathAtk = 0.84f;
                    p.Waves.Add(Wave(Bow(Bat, 9, Right, 1.7f, 0f), Seal(Column(Mush, 3, Left, 0.5f), Bolt)));
                    p.Waves.Add(Wave(Seal(Ring(Bat, Bat, 6, 0f), Bolt), Column(Slime, 6, Left + 0.5f, 0.8f)));
                    p.Waves.Add(Wave(Seal(Bow(Bat, 5, Left, 1f, 0f), Hat), Seal(Bow(Mush, 3, Right, 0.6f, 0.4f), Bolt), Column(Bat, 5, Right - 0.5f, 0.9f)));
                    p.Waves.Add(Wave(Ring(Bat, Slime, 12, 0f), Seal(Bow(Mush, 3, Right, 0.6f, 1f), Curl)));
                    p.Waves.Add(Wave(Seal(Bow(Bat, 5, Right, 1f, 0f), Bolt, Hat), Bow(Mush, 4, Left, 1.2f, 0.6f), Column(Slime, 5, Left - 0.5f, 0.9f)));
                    p.Waves.Add(Wave(Seal(Ring(Bat, Mush, 6, 0f), Curl), Seal(Bow(Slime, 4, Left, 0.8f, 0.8f), Bolt), Bow(Bat, 7, Right, 1.6f, 1.2f)));
                    break;
                case 3:   // hái quả giữa rừng: nấm bắn từ rìa, phải phá ấn nấm mới yên mà hái
                    p.PathAtk = 1.25f;
                    p.GoalCount = 24;
                    p.Waves.Add(Wave(Column(Slime, 7, Left, 0f), Seal(Bow(Mush, 3, Right, 0.7f, 0.6f), Round)));
                    p.Waves.Add(Wave(Bow(Bat, 7, Right, 1.6f, 0f), Seal(Bow(Mush, 3, Left, 0.7f, 0.6f), Bolt)));
                    p.Waves.Add(Wave(Ring(Slime, Bat, 10, 0f), Seal(Bow(Mush, 3, Right, 0.6f, 0.8f), Hat, V)));
                    p.Waves.Add(Wave(Bow(Slime, 8, Left - 0.3f, 1.7f, 0f), Seal(Bow(Bat, 4, Right, 0.8f, 0.6f), Curl)));
                    break;
                case 4:   // đầu đàn nấm 4 lớp ấn + vệ sĩ
                    p.PathAtk = 0.92f;
                    p.Waves.Add(Wave(Column(Slime, 6, Right, 0f), Seal(Bow(Mush, 4, Left, 0.9f, 0.5f), V)));
                    p.Waves.Add(Wave(Ring(Bat, Slime, 11, 0f), Seal(Bow(Mush, 3, Right, 0.6f, 0.9f), Bolt)));
                    p.Waves.Add(Wave(Seal(Column(Bat, 5, Left + 0.5f, 0f), Hat), Seal(Bow(Mush, 4, Right, 0.9f, 0.4f), Round), Bow(Slime, 6, Left, 1.4f, 1f)));
                    p.Waves.Add(Wave(Seal(Bow(Slime, 5, Right, 1f, 0f), Curl), Seal(Bow(Mush, 3, Left, 0.6f, 0.3f), Bolt, V), Column(Bat, 6, Right + 0.6f, 0.9f)));
                    p.Waves.Add(Wave(Seal(Elite(Mush, Right), Round, Bolt, Curl, V), Bow(Mush, 4, Left, 1.3f, 0.4f), Seal(Bow(Slime, 4, Right, 0.9f, 1f), Hat), Bow(Bat, 6, Left, 1.7f, 1.5f)));
                    break;
                case 5:   // giữ tổ: nấm bắn tổ từ xa, phải phá ấn nấm trước
                    p.PathAtk = 0.66f;
                    p.Waves.Add(Wave(Raid(Column(Slime, 6, Left, 0f), 2), Seal(Raid(Bow(Mush, 3, Right, 0.8f, 0.6f), 2), V)));
                    p.Waves.Add(Wave(Seal(Raid(Bow(Bat, 5, Right, 1f, 0f), 2), Hat), Bow(Slime, 7, Left, 1.6f, 0.8f)));
                    p.Waves.Add(Wave(Raid(Ring(Slime, Bat, 11, 0f), 3), Seal(Raid(Bow(Mush, 3, Left, 0.7f, 1f), 3), Curl)));
                    p.Waves.Add(Wave(Seal(Raid(Bow(Mush, 4, Right, 0.9f, 0f), 2), Round, Bolt), Raid(Column(Slime, 6, Left - 0.3f, 0.5f), 3), Bow(Bat, 5, Right, 1.6f, 1f)));
                    p.Waves.Add(Wave(Seal(Raid(Column(Slime, 4, Right - 0.4f, 0f), 2), Curl, V), Seal(Raid(Bow(Mush, 3, Left, 0.7f, 0.5f), 2), Bolt), Bow(Bat, 8, Left, 1.8f, 1.2f)));
                    break;
                default:   // Chúa Nấm: nấm con canh 2 cánh, trùm bắn 3 phát rồi mưa bào tử
                    p.PathAtk = 0.7f;
                    p.Waves.Add(Wave(Bow(Slime, 7, Left, 1.6f, 0f), Seal(Bow(Mush, 4, Right, 0.9f, 0.6f), Round)));
                    p.Waves.Add(Wave(Seal(Ring(Bat, Slime, 6, 0f), Curl), Column(Bat, 6, Right, 0.6f), Column(Slime, 5, Left - 0.6f, 0.8f)));
                    p.Waves.Add(Wave(One(MonsterKind.MushroomKing, Right, 0f), Bow(Slime, 6, Left, 1.5f, 1.2f), Seal(Bow(Mush, 3, Left + 0.7f, 0.7f, 1.5f), Bolt)));
                    break;
            }
        }

        private static void Lake(HuntPlan p, MonsterKind[] pool)
        {
            MonsterKind Rock = pool[0], Slime = pool[1], Bat = pool[2], Mush = pool[3];
            switch (p.Number)
            {
                case 1:   // Đá Rêu đi đầu, trâu: chém thường gần như vô ích, phải vẽ đúng ấn
                    p.PathAtk = 0.9f;
                    p.Waves.Add(Wave(Seal(Bow(Rock, 3, Right, 0.9f, 0f), V), Column(Slime, 6, Left, 0.6f)));
                    p.Waves.Add(Wave(Bow(Bat, 9, Left, 1.7f, 0f), Seal(Bow(Rock, 3, Right, 0.9f, 0.5f), Round)));
                    p.Waves.Add(Wave(Ring(Slime, Bat, 11, 0f), Seal(Bow(Mush, 4, Right, 0.9f, 0.9f), Hat)));
                    p.Waves.Add(Wave(Seal(Bow(Rock, 3, Left, 0.9f, 0f), V, Hat), Seal(Bow(Rock, 2, Right, 0.6f, 0.3f), Bolt), Bow(Bat, 8, Right, 1.7f, 0.9f)));
                    p.Waves.Add(Wave(Seal(Ring(Rock, Mush, 6, 0f), Curl), Column(Slime, 7, Left + 0.4f, 1f)));
                    p.Waves.Add(Wave(Seal(Bow(Rock, 3, Right, 0.9f, 0f), Round, V), Seal(Bow(Rock, 3, Left, 0.9f, 0.3f), Hat, Bolt), Bow(Bat, 8, Left, 1.8f, 1f)));
                    break;
                case 2:   // dơi mặt hồ: dơi không bị nước làm chậm
                    p.PathAtk = 0.9f;
                    p.Waves.Add(Wave(Bow(Bat, 9, Right, 1.7f, 0f), Seal(Bow(Rock, 3, Left, 0.9f, 0.4f), Hat)));
                    p.Waves.Add(Wave(Seal(Ring(Bat, Bat, 7, 0f), Bolt), Column(Slime, 6, Left + 0.5f, 0.8f)));
                    p.Waves.Add(Wave(Seal(Bow(Bat, 5, Left, 1f, 0f), Curl), Seal(Bow(Rock, 3, Right, 0.9f, 0.3f), V), Column(Bat, 5, Right - 0.5f, 0.9f)));
                    p.Waves.Add(Wave(Ring(Bat, Slime, 12, 0f), Seal(Bow(Mush, 4, Left, 0.9f, 1f), Bolt, Round)));
                    p.Waves.Add(Wave(Seal(Bow(Bat, 5, Right, 1f, 0f), Hat, Curl), Seal(Bow(Rock, 3, Left, 0.9f, 0.4f), Bolt), Bow(Slime, 6, Left, 1.6f, 1f)));
                    p.Waves.Add(Wave(Seal(Ring(Bat, Rock, 6, 0f), Curl, V), Seal(Bow(Mush, 4, Right, 0.8f, 0.8f), Bolt), Bow(Bat, 8, Left, 1.7f, 1.2f)));
                    break;
                case 3:   // hái quả trong sương
                    p.PathAtk = 1.25f;
                    p.GoalCount = 28;
                    p.Waves.Add(Wave(Column(Slime, 7, Right, 0f), Seal(Bow(Rock, 2, Left, 0.7f, 0.5f), V)));
                    p.Waves.Add(Wave(Bow(Bat, 8, Left, 1.6f, 0f), Seal(Bow(Mush, 3, Right, 0.7f, 0.6f), Bolt)));
                    p.Waves.Add(Wave(Ring(Slime, Bat, 10, 0f), Seal(Bow(Rock, 3, Right, 0.9f, 0.8f), Round, Hat)));
                    p.Waves.Add(Wave(Bow(Slime, 8, Right - 0.3f, 1.7f, 0f), Seal(Bow(Bat, 5, Left, 0.9f, 0.6f), Curl)));
                    break;
                case 4:   // đầu đàn đá 5 lớp ấn
                    p.PathAtk = 0.88f;
                    p.Waves.Add(Wave(Seal(Bow(Rock, 3, Left, 0.9f, 0f), Hat), Column(Slime, 6, Right, 0.4f)));
                    p.Waves.Add(Wave(Ring(Bat, Slime, 11, 0f), Seal(Bow(Mush, 4, Right, 0.8f, 0.9f), Bolt)));
                    p.Waves.Add(Wave(Seal(Column(Bat, 6, Left + 0.5f, 0f), Curl), Seal(Bow(Rock, 3, Right, 0.9f, 0.3f), Round, V), Bow(Slime, 6, Left, 1.4f, 1f)));
                    p.Waves.Add(Wave(Seal(Bow(Slime, 5, Right, 1f, 0f), Bolt, Hat), Seal(Bow(Mush, 4, Left, 0.8f, 0.3f), Curl), Column(Bat, 7, Right + 0.6f, 0.9f)));
                    p.Waves.Add(Wave(Seal(Elite(Rock, Right), V, Bolt, Round, Curl, Hat), Seal(Bow(Rock, 2, Left, 0.8f, 0.4f), V), Bow(Bat, 7, Left, 1.7f, 1.2f), Seal(Bow(Slime, 4, Right, 0.9f, 1.4f), Hat)));
                    break;
                case 5:   // giữ tổ: đá lăn vào tổ
                    p.PathAtk = 0.62f;
                    p.Waves.Add(Wave(Raid(Column(Slime, 6, Right, 0f), 2), Seal(Raid(Bow(Rock, 2, Left, 0.8f, 0.6f), 2), V)));
                    p.Waves.Add(Wave(Seal(Raid(Bow(Mush, 4, Left, 0.9f, 0f), 2), Round), Bow(Bat, 8, Right, 1.6f, 0.8f)));
                    p.Waves.Add(Wave(Raid(Ring(Slime, Bat, 11, 0f), 3), Seal(Raid(Bow(Rock, 3, Right, 0.9f, 1f), 3), Bolt)));
                    p.Waves.Add(Wave(Seal(Raid(Column(Bat, 5, Right, 0f), 2), Hat, Curl), Raid(Column(Slime, 6, Left - 0.3f, 0.5f), 3), Seal(Bow(Mush, 3, Left, 0.7f, 1f), V)));
                    p.Waves.Add(Wave(Seal(Raid(Bow(Rock, 3, Left, 0.9f, 0f), 2), Curl, V), Seal(Raid(Column(Bat, 4, Right, 0.5f), 2), Bolt), Bow(Bat, 8, Right, 1.8f, 1.2f)));
                    break;
                default:   // Người Đá Sương: đá con mở đường, trùm đập đất vòng to
                    p.PathAtk = 0.7f;
                    p.Waves.Add(Wave(Bow(Slime, 7, Right, 1.6f, 0f), Seal(Bow(Rock, 3, Left, 0.9f, 0.6f), V)));
                    p.Waves.Add(Wave(Seal(Ring(Bat, Mush, 6, 0f), Bolt), Column(Bat, 6, Left, 0.6f), Column(Slime, 6, Right + 0.6f, 0.8f)));
                    p.Waves.Add(Wave(One(p.BossKind, Right, 0f), Bow(Bat, 7, Left, 1.6f, 1.2f), Seal(Bow(Rock, 2, Left + 0.7f, 0.7f, 1.5f), Hat)));
                    break;
            }
        }

        /// <summary>Cả nhóm mang ấn (nhiều hình = nhiều lớp, vẽ lần lượt).</summary>
        private static List<HuntSpawn> Seal(List<HuntSpawn> g, params Shape[] seals)
        {
            for (int i = 0; i < g.Count; i++)
            {
                HuntSpawn s = g[i];
                s.Seals = seals;
                g[i] = s;
            }
            return g;
        }

        private static HuntWave Wave(params List<HuntSpawn>[] groups)
        {
            var w = new HuntWave();
            foreach (List<HuntSpawn> g in groups) w.Spawns.AddRange(g);
            return w;
        }

        private static List<HuntSpawn> One(MonsterKind kind, float angle, float delay) =>
            new List<HuntSpawn> { new HuntSpawn { Kind = kind, Placed = true, Angle = angle, Side = Math.Cos(angle) >= 0 ? 1 : -1, Delay = delay } };

        private static List<HuntSpawn> Elite(MonsterKind kind, float angle)
        {
            List<HuntSpawn> one = One(kind, angle, 0f);
            HuntSpawn s = one[0];
            s.Elite = true;
            one[0] = s;
            return one;
        }

        /// <summary>Hàng dọc: con sau nối đuôi con trước.</summary>
        private static List<HuntSpawn> Column(MonsterKind kind, int n, float angle, float delay)
        {
            var g = new List<HuntSpawn>();
            for (int i = 0; i < n; i++)
                g.Add(new HuntSpawn { Kind = kind, Placed = true, Angle = angle, Back = i * 0.85f, Side = Math.Cos(angle) >= 0 ? 1 : -1, Delay = i == 0 ? delay : 0f });
            return g;
        }

        /// <summary>Cánh cung: dàn ngang trong góc `spread` (rad) quanh hướng `angle`.</summary>
        private static List<HuntSpawn> Bow(MonsterKind kind, int n, float angle, float spread, float delay)
        {
            var g = new List<HuntSpawn>();
            for (int i = 0; i < n; i++)
            {
                float a = angle + (n > 1 ? (i / (float)(n - 1) - 0.5f) * spread : 0f);
                g.Add(new HuntSpawn { Kind = kind, Placed = true, Angle = a, Side = Math.Cos(angle) >= 0 ? 1 : -1, Delay = i == 0 ? delay : 0f });
            }
            return g;
        }

        /// <summary>Vòng vây: 2 loài xen kẽ khắp vòng (chừa phía trước mặt camera và lưng đồi).</summary>
        private static List<HuntSpawn> Ring(MonsterKind a, MonsterKind b, int n, float delay)
        {
            var g = new List<HuntSpawn>();
            int right = (n + 1) / 2;
            for (int i = 0; i < n; i++)
            {
                bool r = i < right;
                int k = r ? i : i - right, m = r ? right : n - right;
                float t = m > 1 ? k / (float)(m - 1) * 2f - 1f : 0f;
                g.Add(new HuntSpawn { Kind = i % 2 == 0 ? a : b, Placed = true, Angle = (r ? Right : Left) + t * 1.2f, Side = r ? 1 : -1, Delay = i == 0 ? delay : 0f });
            }
            return g;
        }

        /// <summary>Mỗi `every` con thì 1 con là quái cướp tổ.</summary>
        private static List<HuntSpawn> Raid(List<HuntSpawn> g, int every)
        {
            for (int i = 0; i < g.Count; i += every)
            {
                HuntSpawn s = g[i];
                s.Raider = true;
                g[i] = s;
            }
            return g;
        }
    }
}
