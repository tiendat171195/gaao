using System.Collections.Generic;

namespace PawAI.Core
{
    /// <summary>
    /// "Dạo cùng bé" (làm lại từ đầu, file lưu bản 14; bé mất thì về 0 như các phần khác của bé).
    /// Chỉ ghi những gì cần nhớ giữa các chuyến: đếm chuyến, khoảnh khắc đã gặp, bạn thú quen, kỷ vật, bưu thiếp, góc bé thích.
    /// Mọi danh sách đếm dùng chỉ số = giá trị enum trong WalkCatalog (Garden); danh sách ngắn hơn thì coi như 0.
    /// </summary>
    public sealed class WalkData
    {
        /// <summary>Tổng số chuyến đã đi (mọi tuyến).</summary>
        public int Trips;

        /// <summary>Tổng số phút đã đi dạo.</summary>
        public float Minutes;

        /// <summary>Ngày (yyyy-MM-dd, giờ trên máy) của chuyến gần nhất + số chuyến trong ngày đó.</summary>
        public string Day;
        public int TripsToday;

        /// <summary>Ngày đã nhận phần thưởng "chuyến đầu trong ngày" (đi đủ lâu). Chuyến sau trong cùng ngày chỉ vui ít.</summary>
        public string RewardDay;

        /// <summary>Số lần gặp từng khoảnh khắc (chỉ số = WalkMoment).</summary>
        public List<int> Moments = new List<int>();

        /// <summary>Các khoảnh khắc của chuyến gần nhất (chống gặp lại 2 chuyến liền).</summary>
        public List<int> LastMoments = new List<int>();

        /// <summary>Số lần gặp từng bạn thú (chỉ số = WalkCritter): càng gặp nhiều càng quen.</summary>
        public List<int> Critters = new List<int>();

        /// <summary>Số kỷ vật bé mang về theo loại (chỉ số = WalkKeepsake). Chỉ để ngắm, không bán.</summary>
        public List<int> Keepsakes = new List<int>();

        /// <summary>Bưu thiếp, cũ trước mới sau (giữ tối đa WalkRules.MaxPostcards tấm).</summary>
        public List<WalkPostcard> Postcards = new List<WalkPostcard>();

        /// <summary>Bé thích từng góc nhỏ trên tuyến bao nhiêu (chỉ số = góc nhỏ của tuyến 0). Brain dùng để kéo bé về chỗ thích.</summary>
        public List<float> SpotLikes = new List<float>();
    }

    /// <summary>1 tấm bưu thiếp cuối chuyến: khoảnh khắc đẹp nhất, câu bé viết, kỷ vật, giờ + trời lúc đi.</summary>
    public sealed class WalkPostcard
    {
        /// <summary>Ngày (yyyy-MM-dd, giờ trên máy).</summary>
        public string Day;

        public int Hour;
        public int Route;

        /// <summary>Khoảnh khắc đẹp nhất của chuyến (WalkMoment), -1 = chuyến chỉ đi dạo.</summary>
        public int Moment = -1;

        /// <summary>Kỷ vật bé mang về (WalkKeepsake), -1 = không có.</summary>
        public int Keepsake = -1;

        /// <summary>Câu bé viết (LLM). null = chưa có bộ não AI: bưu thiếp in dấu chân + biểu tượng.</summary>
        public string Caption;

        /// <summary>Tên file ảnh chụp lúc khoảnh khắc (trong thư mục ảnh của game). null = chưa có ảnh.</summary>
        public string Photo;

        /// <summary>Trời hôm đó (WeatherKind) + đang mưa không.</summary>
        public int Weather;
        public bool Rain;

        public float Minutes;
    }

    /// <summary>Bé vừa đi dạo xong 1 chuyến (nhật ký, nhiệm vụ ngày, mong muốn, lớn lên, Brain nghe sự kiện này).</summary>
    public readonly struct WalkDone
    {
        public readonly int Route;
        public readonly float Minutes;

        /// <summary>Số khoảnh khắc gặp trong chuyến + số khoảnh khắc lần đầu gặp.</summary>
        public readonly int Moments;
        public readonly int NewMoments;

        /// <summary>Kỷ vật mang về (-1 = không).</summary>
        public readonly int Keepsake;

        /// <summary>Chuyến đầu trong ngày, đi đủ lâu: bé vui hẳn, tính nhiệm vụ ngày, thêm giờ lớn.</summary>
        public readonly bool Counted;

        public WalkDone(int route, float minutes, int moments, int newMoments, int keepsake, bool counted)
        {
            Route = route;
            Minutes = minutes;
            Moments = moments;
            NewMoments = newMoments;
            Keepsake = keepsake;
            Counted = counted;
        }
    }
}
