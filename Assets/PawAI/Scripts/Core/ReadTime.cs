using System;

namespace PawAI.Core
{
    /// <summary>Một câu ngắn trên màn hình phải đứng yên bấy nhiêu giây mới kịp đọc (27/12, Dat: "phần hướng dẫn đầu game đang bị gấp quá").</summary>
    public static class ReadTime
    {
        public const float MinSeconds = 1.8f, MaxSeconds = 6f;

        /// <summary>Đọc thong thả khoảng 22 ký tự mỗi giây, cộng chút thời gian để mắt tìm tới chữ.</summary>
        public static float Of(string text) =>
            string.IsNullOrEmpty(text) ? 0f : Math.Max(MinSeconds, Math.Min(MaxSeconds, 0.8f + text.Length / 22f));
    }
}
