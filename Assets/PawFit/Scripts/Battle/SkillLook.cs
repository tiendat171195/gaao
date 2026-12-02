namespace PawFit.Battle
{
    /// <summary>
    /// Kiểu hình của 1 chiêu (để vẽ hiệu ứng, Phase 11.2) — Phase 20 chuyển vào phần logic thuần để mỗi chiêu Loài × Hệ (FormSkills) tự mang
    /// kiểu hình riêng. Màu theo hệ của bên ra đòn. Số = thứ tự khai báo: thêm mới thì thêm ở cuối.
    /// </summary>
    public enum SkillLook
    {
        Bite, Headbutt, Spin, Dive,
        Fireball, FireBreath, Meteor, MeteorRain,
        Bubble, WaterJet, Tsunami, Deluge,
        Ray, Pillar, Judgement, Heaven,
        Spikes, Hammer, Fortress, Citadel,
        Claw, Clones, BlackHole, Abyss,

        /// <summary>Phase 16: chiêu hệ thứ 2 (Teen) — lốc lửa, xoáy nước, lăng kính, khiên xoay, lốc bóng tối; bổ xuống từ trên cao.</summary>
        FireTornado, WaterVortex, Prism, SpinShield, ShadowTornado, DiveStrike,

        /// <summary>
        /// Phase 20 (chiêu theo loài, màu theo hệ): vết vuốt nhiều nhát, vồ xuống nổ tung, tiếng gầm sóng âm, phi lông vũ, gió cánh,
        /// nanh độc, vòng siết quanh đối thủ, ánh mắt (hóa đá / chói lòa), quét đuôi sát đất, luồng hơi thở theo hệ, hào quang quanh thân.
        /// </summary>
        ClawSlash, PounceImpact, Roar, FeatherVolley, WingGust, VenomFang, Constrict, Gaze, TailSweep, BreathStream, Aura,
    }

    /// <summary>Choáng trông ra sao trên người bị dính (Phase 20): choáng sao bay, hóa đá, đóng băng, bị siết chặt, chói mắt. Số gửi trong BattleEvent.Index.</summary>
    public enum StunLook { Daze = 0, Petrify = 1, Freeze = 2, Bind = 3, Blind = 4 }
}
