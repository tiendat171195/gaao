using System;

namespace PawAI.Battle
{
    /// <summary>
    /// Cửa thắng từng tầng tháp (22/12/2026): nhãn Dễ / Vừa sức / Khó / Rất khó và lực chiến đề nghị trên thẻ tầng phải nói đúng độ khó thật.
    /// Trước đây chỉ so lực chiến 2 bên nên trùm tầng 100 (bé chuẩn thắng 23 %) cũng hiện "Vừa sức", còn tầng 45 (91 %) lại hiện "Khó".
    /// Bảng số đo bằng bot tay nghề vừa (0,6) với bé khỏe, đúng giai đoạn của tầng (Baby / Child / Teen chưa có hệ, từ Adult xoay đủ 5 hệ).
    /// Đổi số của tháp hay luật trận thì chạy `Tools/TowerBalance rates` rồi dán lại vào đây (TowerOddsTests báo khi bảng lệch xa trận thật).
    /// </summary>
    public static class TowerOdds
    {
        /// <summary>% trận bé chuẩn thắng, tầng 1..100 (mỗi dòng 1 khối).</summary>
        private static readonly byte[] Rates =
        {
            99, 100, 90, 99, 96, 85, 81, 92, 77, 69,
            78, 100, 63, 80, 42, 58, 65, 99, 41, 53,
            87, 100, 82, 100, 68, 80, 60, 79, 54, 55,
            77, 84, 68, 78, 52, 49, 48, 97, 36, 42,
            76, 96, 64, 81, 84, 80, 92, 98, 72, 75,
            71, 95, 82, 92, 53, 65, 49, 90, 60, 49,
            79, 87, 66, 88, 69, 53, 52, 96, 43, 42,
            74, 87, 79, 90, 69, 48, 68, 76, 39, 30,
            94, 99, 87, 99, 71, 67, 74, 88, 53, 40,
            50, 97, 79, 88, 72, 50, 69, 94, 42, 25,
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
