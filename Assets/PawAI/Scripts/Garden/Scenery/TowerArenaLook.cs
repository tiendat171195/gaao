using System.Numerics;

namespace PawAI.Garden.Scenery
{
    /// <summary>Thứ bay lơ lửng trong sân (hạt rẻ, vẽ bằng GlowFx): mỗi chủ đề 1 kiểu.</summary>
    public enum ArenaMote : byte { Spores = 0, Mist = 1, Petals = 2, Sparkles = 3, Embers = 4, Wisps = 5, Snow = 6, Sand = 7, SoulAsh = 8, Rain = 9 }

    /// <summary>
    /// Ánh sáng, sương, trời, màu phát sáng của 1 chủ đề sân tháp (22/12, C# thuần). Màu là mã sRGB #RRGGBB; cường độ để riêng.
    /// TowerArena (Unity) và Tools/TowerPreview (ảnh xem trước) đọc chung lớp này nên hai bên ra cùng 1 màu.
    /// </summary>
    public sealed class TowerArenaLook
    {
        /// <summary>Đèn chính: màu, cường độ, góc (độ: ngửa xuống, xoay ngang), độ đậm bóng.</summary>
        public string Sun = "#FFF2DB";
        public float SunPower = 1.1f, SunPitch = 50f, SunYaw = -35f, Shadow = 0.7f;

        /// <summary>Ánh sáng môi trường: trên, ngang, dưới.</summary>
        public string AmbSky, AmbSide, AmbGround;

        /// <summary>Sương: màu + bắt đầu / mù kín (m tính từ camera).</summary>
        public string Fog;
        public float FogStart = 12f, FogEnd = 40f;

        /// <summary>Vòm trời: đỉnh, chân trời; màu mây; 0 = ngày .. 1 = đêm (cây cỏ, nước tối theo).</summary>
        public string SkyTop, SkyLow, Cloud = "#FFFFFF";
        public float Night;

        /// <summary>2 nguồn sáng riêng của chủ đề (ấn giữa sân, nấm, pha lê, dung nham = A; đèn lồng, chớp = B) + độ mạnh HDR.</summary>
        public string GlowA, GlowB;
        public float PowerA = 1.4f, PowerB = 1.4f;

        /// <summary>Mù dưới chân tháp: màu, độ cao bắt đầu, sâu thêm bao nhiêu mét thì kín, độ đậm tối đa (0 = tắt).</summary>
        public string Mist = "#000000";
        public float MistTop, MistDepth = 4f, MistMax;

        /// <summary>Mặt chảy tự sáng (dung nham, biển mây): sáng nhất, giữa, tối + độ mạnh HDR của màu sáng nhất.</summary>
        public string FlowA = "#FFFFFF", FlowB = "#808080", FlowC = "#101010";
        public float FlowPower = 1f, FlowScale = 0.12f, FlowSpeed = 1f;

        /// <summary>Nước quanh sân / vũng lầy: chỗ nông, chỗ sâu, bọt; độ gợn.</summary>
        public string WaterShallow = "#5C8F93", WaterDeep = "#1E4A58", WaterFoam = "#E6F6F6";
        public float WaterWave = 1f;

        /// <summary>Lúc đánh nhân ánh sáng của cả sân với số này: sân sáng màu (cỏ, tuyết, cát, sương) tối bớt để hiệu ứng và 2 bé nổi lên.</summary>
        public float Fight = 1f;

        /// <summary>Gió (cây cỏ, cờ bay) 0..1.</summary>
        public float Wind = 0.35f;

        public ArenaMote Mote;

        /// <summary>Màu sRGB → số tuyến tính × `power` (đặt thẳng vào biến shader, không để Unity đổi thêm lần nữa).</summary>
        public static Vector4 Linear(string hex, float power = 1f)
        {
            Vector4 c = ArenaKit.C(hex);
            return new Vector4(c.X * power, c.Y * power, c.Z * power, 1f);
        }

        private static readonly TowerArenaLook[] All =
        {
            // 0. Rừng Nấm: đêm tím, nấm xanh ngọc + tím
            new TowerArenaLook
            {
                Sun = "#CDD6FF", SunPower = 0.95f, SunPitch = 54f, AmbSky = "#7E72C8", AmbSide = "#56808F", AmbGround = "#3B6152",
                Fog = "#2C2156", FogStart = 11f, FogEnd = 38f, SkyTop = "#150F33", SkyLow = "#5A3C8E", Cloud = "#6A55A8", Night = 0.75f,
                GlowA = "#6CF2CC", GlowB = "#BB8AFF", PowerA = 1.5f, PowerB = 1.6f, Wind = 0.25f, Mote = ArenaMote.Spores,
            },
            // 1. Hồ Sương Mù: sáng bạc, đèn đá ấm
            new TowerArenaLook
            {
                Sun = "#FFF3DC", SunPower = 1.08f, SunPitch = 46f, Shadow = 0.6f, AmbSky = "#8DB4C4", AmbSide = "#7398A2", AmbGround = "#4A6A6A",
                Fog = "#7CAABB", FogStart = 15f, FogEnd = 46f, SkyTop = "#5587A0", SkyLow = "#BCD9DD", Cloud = "#E3F0F2", Night = 0.2f,
                GlowA = "#A8F4F2", GlowB = "#FFBE6E", PowerA = 1.25f, PowerB = 2f, WaterShallow = "#3F8C92", WaterDeep = "#0F4356", WaterFoam = "#EAF8F7", WaterWave = 0.8f,
                Wind = 0.2f, Mote = ArenaMote.Mist, Fight = 0.84f,
            },
            // 2. Đồi Cỏ Gió: ban ngày trong veo
            new TowerArenaLook
            {
                Sun = "#FFF1CF", SunPower = 1.3f, SunPitch = 46f, SunYaw = -42f, AmbSky = "#A9CDEB", AmbSide = "#B4CBA0", AmbGround = "#74894E",
                Fog = "#C2E2D0", FogStart = 20f, FogEnd = 78f, SkyTop = "#3A8BD2", SkyLow = "#CDEBDC", Night = 0f,
                GlowA = "#F0F68C", GlowB = "#7FE0FF", PowerA = 1.2f, PowerB = 1.2f, Wind = 1f, Mote = ArenaMote.Petals, Fight = 0.62f,
            },
            // 3. Hang Pha Lê: tím sâu, tinh thể tím + xanh
            new TowerArenaLook
            {
                Sun = "#DCCEFF", SunPower = 0.85f, SunPitch = 58f, AmbSky = "#7E66C8", AmbSide = "#6250AA", AmbGround = "#4E3E94",
                Fog = "#2B1858", FogStart = 11f, FogEnd = 38f, SkyTop = "#0E0724", SkyLow = "#54329A", Cloud = "#4B2C86", Night = 0.8f,
                GlowA = "#C98FFF", GlowB = "#6AE2FF", PowerA = 1.7f, PowerB = 1.7f, Mist = "#7A4CD6", MistTop = -0.35f, MistDepth = 5.5f, MistMax = 0.95f, Wind = 0.05f, Mote = ArenaMote.Sparkles,
            },
            // 4. Núi Lửa: dung nham hắt từ dưới lên
            new TowerArenaLook
            {
                Sun = "#FFD6B0", SunPower = 1f, SunPitch = 50f, AmbSky = "#8E6260", AmbSide = "#8A5644", AmbGround = "#9A4C28",
                Fog = "#54201A", FogStart = 12f, FogEnd = 44f, SkyTop = "#14060C", SkyLow = "#A83A1C", Cloud = "#6B2A20", Night = 0.55f,
                GlowA = "#FF7C24", GlowB = "#FF4A1C", PowerA = 2.1f, PowerB = 1.6f, FlowA = "#FFD27A", FlowB = "#F2560F", FlowC = "#2A0F0C", FlowPower = 2.4f, FlowScale = 0.15f, FlowSpeed = 1f,
                Wind = 0.2f, Mote = ArenaMote.Embers,
            },
            // 5. Đầm Lầy Độc: xanh vàng đục
            new TowerArenaLook
            {
                Sun = "#FFF0C8", SunPower = 1.05f, SunPitch = 50f, Shadow = 0.65f, AmbSky = "#8A9C92", AmbSide = "#7C8468", AmbGround = "#565E40",
                Fog = "#4A5A3C", FogStart = 11f, FogEnd = 38f, SkyTop = "#16232A", SkyLow = "#8AA050", Cloud = "#5E7A3A", Night = 0.45f,
                GlowA = "#BDF24E", GlowB = "#4FE8B4", PowerA = 1.5f, PowerB = 1.7f, WaterShallow = "#4F6E3A", WaterDeep = "#1C3022", WaterFoam = "#B4C766", WaterWave = 0.55f,
                Wind = 0.2f, Mote = ArenaMote.Wisps,
            },
            // 6. Đồng Tuyết: nắng lạnh, đèn vàng ấm
            new TowerArenaLook
            {
                Sun = "#FFF4E2", SunPower = 1.12f, SunPitch = 42f, SunYaw = -40f, AmbSky = "#A6C9EE", AmbSide = "#AEC6E0", AmbGround = "#97B2D0",
                Fog = "#CCE1F1", FogStart = 16f, FogEnd = 64f, SkyTop = "#1E4C92", SkyLow = "#D3E6F6", Night = 0.05f,
                GlowA = "#B9F0FF", GlowB = "#FFB45C", PowerA = 1.15f, PowerB = 2f, Wind = 0.45f, Mote = ArenaMote.Snow, Fight = 0.54f,
            },
            // 7. Sa Mạc: hoàng hôn, bóng dài
            new TowerArenaLook
            {
                Sun = "#FFD9A0", SunPower = 1.35f, SunPitch = 36f, SunYaw = -48f, AmbSky = "#D7AE92", AmbSide = "#CFA57E", AmbGround = "#A37A50",
                Fog = "#EDBE88", FogStart = 18f, FogEnd = 70f, SkyTop = "#4A4A86", SkyLow = "#FFBE78", Cloud = "#FFC79A", WaterShallow = "#3FB8AC", WaterDeep = "#125A66", WaterFoam = "#F0FFF6", WaterWave = 0.6f, Night = 0.1f,
                GlowA = "#FFC75C", GlowB = "#45E0CC", PowerA = 1.5f, PowerB = 1.4f, Wind = 0.55f, Mote = ArenaMote.Sand, Fight = 0.78f,
            },
            // 8. Thành Cổ Bóng Tối: lửa tím, đèn vàng
            new TowerArenaLook
            {
                Sun = "#C6BCFF", SunPower = 0.9f, SunPitch = 52f, AmbSky = "#6A60A8", AmbSide = "#564C86", AmbGround = "#443A6C",
                Fog = "#181230", FogStart = 10f, FogEnd = 36f, SkyTop = "#0C0A22", SkyLow = "#5A3C8C", Cloud = "#2C2454", Night = 1f,
                GlowA = "#A072FF", GlowB = "#FFB65A", PowerA = 2f, PowerB = 2f, Mist = "#4B37A6", MistTop = -0.7f, MistDepth = 7f, MistMax = 0.95f, Wind = 0.25f, Mote = ArenaMote.SoulAsh,
            },
            // 9. Đỉnh Tháp Sấm: trên biển mây, chớp
            new TowerArenaLook
            {
                Sun = "#D0E0FF", SunPower = 0.95f, SunPitch = 48f, AmbSky = "#7690C2", AmbSide = "#6479A8", AmbGround = "#5A6F9E",
                Fog = "#3A5080", FogStart = 18f, FogEnd = 72f, SkyTop = "#0A1024", SkyLow = "#6282BC", Cloud = "#5C76A8", Night = 0.55f,
                GlowA = "#86CEFF", GlowB = "#CFE6FF", PowerA = 1.7f, PowerB = 0f, Mist = "#4C6596", MistTop = -1.2f, MistDepth = 7f, MistMax = 0.85f,
                FlowA = "#D3E3FA", FlowB = "#7790C2", FlowC = "#2B3B66", FlowScale = 0.085f, FlowSpeed = 1.6f, Wind = 0.8f, Mote = ArenaMote.Rain,
            },
        };

        public static int Count => All.Length;

        public static TowerArenaLook Of(int theme) => All[theme < 0 ? 0 : theme >= All.Length ? All.Length - 1 : theme];
    }
}
