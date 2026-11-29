namespace PawFit.Pet
{
    /// <summary>
    /// Độ thuần thục đòn vẽ hình (Phase 16.3, C# thuần): mỗi lần bạn tự vẽ ra chiêu, độ thuần thục nhích 0,15 về phía độ đẹp nét vẽ
    /// (hệ số 0,85 → 0, 1,3 → 1). Sao: từ 0,7 = 3 sao, từ 0,4 = 2 sao, đã thuộc = ít nhất 1 sao. Chỉ để bạn thấy mình dạy bé tới đâu,
    /// không đổi luật trận (máy chủ không cần biết).
    /// </summary>
    public static class MasteryRules
    {
        public const float QualityMin = 0.85f, QualityMax = 1.3f;

        /// <summary>Mỗi lần vẽ nhích bấy nhiêu phần về phía độ đẹp của lần đó (khoảng 10 lần vẽ đẹp liền là lên 3 sao).</summary>
        public const float Rate = 0.15f;

        public const float TwoStars = 0.4f, ThreeStars = 0.7f;

        public static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;

        /// <summary>Độ đẹp 0..1 của 1 lần vẽ (theo hệ số đòn).</summary>
        public static float Score(float quality) => Clamp01((quality - QualityMin) / (QualityMax - QualityMin));

        public static float Step(float old, float quality)
        {
            float o = Clamp01(old);
            return Clamp01(o + (Score(quality) - o) * Rate);
        }

        public static int Stars(float mastery, bool learned)
        {
            if (!learned) return 0;
            float m = Clamp01(mastery);
            return m >= ThreeStars - 1e-4f ? 3 : m >= TwoStars - 1e-4f ? 2 : 1;
        }
    }
}
