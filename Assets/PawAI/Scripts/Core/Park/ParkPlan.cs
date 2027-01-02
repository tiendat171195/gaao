using System;
using System.Collections.Generic;
using System.Numerics;

namespace PawAI.Core
{
    /// <summary>1 chỗ chơi ở công viên.</summary>
    public enum ParkSpotKind { Fountain = 0, Sand = 1, Trampoline = 2, Slide = 3, Pond = 4, Scratch = 5, Picnic = 6, Bubbles = 7 }

    /// <summary>
    /// Sơ đồ + luật chung của công viên (G108): máy chủ, máy người chơi và bé hàng xóm cùng đọc 1 bảng này nên ai cũng thấy giống nhau.
    /// Toạ độ mét quanh đài phun nước, x = phải, y = z của cảnh (cổng ở phía -z).
    /// </summary>
    public static class ParkPlan
    {
        /// <summary>Bé đi được trong vòng tròn này (bên trong hàng rào).</summary>
        public const float Radius = 16.6f;

        /// <summary>Tối đa bấy nhiêu bé trong 1 công viên; đông hơn thì mở thêm công viên nữa.</summary>
        public const int Seats = 8;

        /// <summary>Bãi cỏ trống để 2 bé chơi với nhau: bán kính phải đủ cho trò rượt đuổi.</summary>
        public const float GroundRadius = 3.2f;

        public static readonly Vector2 Gate = new Vector2(0f, -15.2f);

        public static readonly Vector2[] Spots =
        {
            new Vector2(0f, 0f), new Vector2(-9.4f, -5.6f), new Vector2(9.4f, -5.2f), new Vector2(-11.6f, 2.4f),
            new Vector2(11.2f, 4.8f), new Vector2(-7.4f, 9.6f), new Vector2(0.4f, 13f), new Vector2(7.6f, 11.8f),
        };

        /// <summary>Mỗi chỗ cùng lúc mấy bé chơi được.</summary>
        public static readonly int[] SpotSeats = { 4, 3, 2, 2, 3, 2, 3, 3 };

        public static readonly string[] SpotNames =
        {
            "Đài phun nước", "Hố cát", "Bạt nhún", "Cầu trượt", "Ao vịt", "Trụ cào móng", "Thảm nắng", "Máy bong bóng",
        };

        public static readonly Vector2[] Grounds = { new Vector2(4.2f, -10.6f), new Vector2(-4.2f, -10.6f), new Vector2(0.4f, 7f), new Vector2(-5.4f, 2.6f) };

        /// <summary>Chỗ thoáng cho bé hàng xóm thong thả đi dạo.</summary>
        public static readonly Vector2[] Strolls =
        {
            new Vector2(0f, -8f), new Vector2(4.5f, -2.5f), new Vector2(-4.6f, -3.4f), new Vector2(4.6f, 3.6f), new Vector2(-3.4f, 6.4f), new Vector2(3.6f, 8.6f),
            new Vector2(-6f, -11f), new Vector2(6f, -11f), new Vector2(13f, -1.2f), new Vector2(-13.4f, -2f),
        };

        /// <summary>
        /// Câu nói / biểu cảm có sẵn. Ở chỗ toàn người lạ nên không có chữ tự gõ: trẻ em chơi được, khỏi lo bị nói bậy hay hỏi thông tin riêng.
        /// Chỉ thêm ở cuối (máy khác gửi số thứ tự).
        /// </summary>
        public static readonly string[] Phrases =
        {
            "Chào bạn!", "Chơi với nhau không?", "Bé nhà bạn dễ thương quá!", "Haha vui ghê", "Cảm ơn nha!", "Ra đài phun nước đi!", "Ra bãi cỏ chơi đi!", "Mình về đây, hẹn gặp lại!",
        };

        /// <summary>Lời rủ chơi chờ bấy nhiêu giây; bị từ chối thì chờ bấy nhiêu giây mới rủ lại bé đó; 2 lần từ chối = thôi hẳn trong lần ghé này.</summary>
        public const double AskSeconds = 12, AskAgainSeconds = 30;
        public const int MaxRefusals = 2;

        /// <summary>1 lượt chơi dài nhất (giây): quá thì máy chủ tự kết thúc, không để 2 bé dính nhau mãi.</summary>
        public const double PlaySeconds = 90;

        /// <summary>Đứng im không làm gì quá lâu thì nhường chỗ.</summary>
        public const double IdleSeconds = 600;

        /// <summary>Số trò chơi chung hợp lệ (MeetAct 1..6: rượt đuổi, đánh nhau, liếm lông, nằm cạnh, nhảy nhót, hát đối).</summary>
        public static bool IsPlay(int act) => act >= 1 && act <= 6;

        public static bool IsSpot(int spot) => spot >= 0 && spot < Spots.Length;

        /// <summary>Kéo điểm về trong hàng rào; số hỏng (NaN, vô cực) thì về cổng.</summary>
        public static Vector2 Clamp(float x, float z)
        {
            if (float.IsNaN(x) || float.IsNaN(z) || float.IsInfinity(x) || float.IsInfinity(z)) return Gate;
            var p = new Vector2(x, z);
            float l = p.Length();
            return l > Radius ? p * (Radius / l) : p;
        }

        /// <summary>Bãi cỏ gần 2 bé nhất mà chưa cặp nào chơi.</summary>
        public static int NearestGround(Vector2 at, ICollection<int> busy)
        {
            int best = -1;
            float near = float.MaxValue;
            for (int i = 0; i < Grounds.Length; i++)
            {
                float d = Vector2.DistanceSquared(at, Grounds[i]);
                if (d >= near || (busy != null && busy.Contains(i))) continue;
                near = d;
                best = i;
            }
            return best;
        }
    }

    /// <summary>
    /// Bé được gì sau 1 buổi công viên: vui lên theo số trò đã chơi, nhưng cả ngày chỉ tới trần (ra vô liên tục không cày được, G102), và có mệt đi.
    /// </summary>
    public static class ParkRewards
    {
        public const float MoodPerPlay = 5f, MoodPerSpot = 3f, MoodPerDay = 24f, EnergyPerPlay = 2f, EnergyPerSpot = 1f, MaxEnergy = 14f;

        /// <param name="plays">Số lượt chơi trọn với bé khác.</param>
        /// <param name="spots">Số chỗ KHÁC NHAU đã chơi.</param>
        /// <param name="today">Hôm nay đã nhận bao nhiêu điểm vui từ công viên.</param>
        public static float Mood(int plays, int spots, float today) =>
            Math.Max(0f, Math.Min(MoodPerDay - Math.Max(0f, today), MoodPerPlay * Math.Max(0, plays) + MoodPerSpot * Math.Max(0, spots)));

        public static float Energy(int plays, int spots) => Math.Min(MaxEnergy, EnergyPerPlay * Math.Max(0, plays) + EnergyPerSpot * Math.Max(0, spots));
    }
}
