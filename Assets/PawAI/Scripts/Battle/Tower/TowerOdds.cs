using System;

namespace PawAI.Battle
{
    /// <summary>
    /// Cửa thắng từng tầng tháp (22/12/2026): nhãn Dễ / Vừa sức / Khó / Rất khó và lực chiến đề nghị trên thẻ tầng phải nói đúng độ khó thật.
    /// Trước đây chỉ so lực chiến 2 bên nên trùm tầng 100 (bé chuẩn thắng 23 %) cũng hiện "Vừa sức", còn tầng 45 (91 %) lại hiện "Khó".
    /// Bảng số đo bằng bot tay nghề vừa (0,6) với bé khỏe, đúng giai đoạn của tầng, xoay đủ 5 hệ. Đổi số của tháp hay luật trận thì chạy
    /// `Tools/TowerBalance rates` rồi dán lại vào đây (TowerOddsTests báo khi bảng lệch xa trận thật).
    /// </summary>
    public static class TowerOdds
    {
        /// <summary>% trận bé chuẩn thắng, tầng 1..100 (mỗi dòng 1 khối).</summary>
        private static readonly byte[] Rates =
        {
            99, 100, 90, 99, 97, 92, 89, 99, 83, 74,
            86, 100, 78, 98, 50, 64, 74, 99, 52, 62,
            83, 100, 80, 99, 83, 64, 65, 93, 56, 60,
            78, 95, 68, 90, 54, 56, 59, 99, 42, 47,
            82, 98, 73, 90, 91, 83, 88, 98, 76, 77,
            87, 98, 78, 97, 69, 72, 69, 95, 66, 47,
            74, 87, 64, 84, 62, 56, 48, 96, 49, 37,
            66, 82, 69, 85, 52, 55, 58, 77, 41, 28,
            91, 99, 83, 97, 70, 69, 67, 87, 61, 38,
            74, 97, 77, 82, 60, 56, 68, 92, 43, 23,
        };

        /// <summary>Lực chiến × 1,05 đẩy cửa thắng 50 % lên khoảng 73 %, × 0,95 kéo xuống 26 % (đo bằng cách nhân chỉ số bé × 0,6 … 1,5).</summary>
        private const double Slope = 20.0;

        /// <summary>Cửa thắng từ mốc này trở lên là Dễ / Vừa sức / Khó; thấp hơn nữa là Rất khó.</summary>
        public const float EasyFrom = 0.8f, FairFrom = 0.6f, HardFrom = 0.4f;

        /// <summary>Tỉ lệ thắng đo được của bé chuẩn ở tầng `floor` (0..1).</summary>
        public static float Reference(int floor) => Rates[floor - 1] / 100f;

        /// <summary>Cửa thắng ước tính (0..1) khi lực chiến của bé gấp `ratio` lần bé chuẩn ở giai đoạn của tầng.</summary>
        public static float Chance(int floor, float ratio)
        {
            if (ratio <= 0f) return 0f;
            return (float)(1.0 / (1.0 + Math.Exp(-(Logit(Reference(floor)) + Slope * Math.Log(ratio)))));
        }

        /// <summary>Lực chiến đề nghị gấp mấy lần bé chuẩn: vừa đủ để cửa thắng chạm mốc "Vừa sức".</summary>
        public static float RecommendedRatio(int floor) => (float)Math.Exp((Logit(FairFrom) - Logit(Reference(floor))) / Slope);

        public static AdventureDifficulty Difficulty(float chance)
        {
            const float eps = 1e-3f;   // bé đúng bằng mức đề nghị phải ra "Vừa sức", không rơi xuống vì sai số làm tròn
            if (chance >= EasyFrom - eps) return AdventureDifficulty.Easy;
            if (chance >= FairFrom - eps) return AdventureDifficulty.Fair;
            return chance >= HardFrom - eps ? AdventureDifficulty.Hard : AdventureDifficulty.VeryHard;
        }

        private static double Logit(double p)
        {
            p = Math.Max(0.03, Math.Min(0.97, p));
            return Math.Log(p / (1.0 - p));
        }
    }
}
