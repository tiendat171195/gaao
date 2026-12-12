using PawAI.Pet;

namespace PawAI.Battle
{
    /// <summary>
    /// Phase 25: hình riêng của từng chiêu theo LOÀI × HỆ (luật chiêu vẫn theo hệ ở HuntSkills / ElementSkills — đây chỉ chọn kiểu vẽ).
    /// Dùng chung cho Săn quái (PvE) và đấu (PvP): cùng 1 chiêu thì cùng 1 hiệu ứng, chỉ khác góc camera.
    /// Số = thứ tự khai báo: thêm mới thì thêm ở cuối. None = vẽ kiểu chung của hệ.
    /// </summary>
    public enum MoveStyle
    {
        None = 0,
        CatFireClaws = 1,        // Vuốt Lửa: 3 vuốt lửa hình lưỡi liềm bay ra, nổ thành dấu móng cháy
        CatFirePounce = 2,       // Vồ Hỏa Ngục: đất nổ tung từng cột lửa theo hướng vồ
        CatFireNineLives = 3,    // Cửu Mạng Hỏa Miêu / Hỏa Ngục Cửu Trùng: linh hồn mèo lửa lao xuống cào
        CatWaterClaws = 4,       // Vuốt Bọt Nước: 2 vuốt nước bay, vỡ bọt
        CatWaterSurf = 5,        // Mèo Lướt Sóng: ngọn sóng cuộn chạy dọc đường lao
        CatWaterMoonTide = 6,    // Thủy Nguyệt Triều / Hải Nguyệt Đại Triều: trăng nước mọc sau lưng, triều dâng
        CatLightStarClaws = 7,   // Vuốt Sao Băng: 2 vuốt sao băng vụt dọc tia
        CatLightHolyPounce = 8,  // Thánh Quang Trảo: cột sáng + vuốt vàng từ trời
        CatLightDescent = 9,     // Thiên Miêu Giáng Thế / Thánh Miêu Thiên Quang: chòm sao mặt mèo trên trời phán xử
        CatSteelClaws = 10,      // Trảo Thép: lưỡi móng thép xoay bay
        CatSteelPounce = 11,     // Vồ Thiết Trảo: 4 móng thép khổng lồ cào xuống đất
        CatSteelUnbreakable = 12,// Thiết Miêu Bất Hoại / Kim Cương Bất Hoại: thân hóa thép, nện đất, gai thép mọc
        CatShadowClaw = 13,      // Vuốt Bóng Đêm: tan vào khói, hiện ra cào 1 vuốt tím
        CatShadowClones = 14,    // Cửu Ảnh Miêu: 3 bóng mèo mắt sáng cùng vồ
        CatShadowMoonless = 15,  // Đêm Không Trăng / Vĩnh Dạ: nhật thực đen, đêm nuốt sân, hút máu về bé
    }

    public static class MoveStyles
    {
        /// <summary>Kiểu vẽ chiêu: slot 0 = chiêu hệ cấp 1 (Child), 1 = chiêu hệ cấp 2 (Adult), 2 = Tuyệt chiêu.</summary>
        public static MoveStyle For(BattleKit kit, int slot)
        {
            if (!kit.HasSpecies || (Species)kit.Species != Species.Cat) return MoveStyle.None;
            int s = slot < 0 ? 0 : slot > 2 ? 2 : slot;
            switch (kit.Element)
            {
                case BattleElement.Fire: return (MoveStyle)(1 + s);
                case BattleElement.Water: return (MoveStyle)(4 + s);
                case BattleElement.Light: return (MoveStyle)(7 + s);
                case BattleElement.Steel: return (MoveStyle)(10 + s);
                case BattleElement.Shadow: return (MoveStyle)(13 + s);
                default: return MoveStyle.None;
            }
        }

        /// <summary>Là Tuyệt chiêu (có màn mở đầu tối sân, vòng phép lớn...).</summary>
        public static bool IsUltimate(MoveStyle s) => s != MoveStyle.None && ((int)s - 1) % 3 == 2;
    }
}
