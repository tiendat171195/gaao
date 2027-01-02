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

        /// <summary>Số lần đi từng lối ở ngã rẽ (chỉ số = ngã rẽ * 2 + nhánh). Bé tò mò thích lối lạ, bé khác quen lối cũ.</summary>
        public List<int> ForkPicks = new List<int>();

        /// <summary>Bé đã quen tiếng ếch, tiếng vịt, quả thông rơi tới đâu (0 = mới gặp, càng nhiều chuyến càng dạn).</summary>
        public float Courage;

        /// <summary>Đã có lần bé đứng nhìn ếch / vịt / quả thông rơi mà không giật mình (kỷ niệm 1 lần trong Brain).</summary>
        public bool BravedOnce;

        /// <summary>Giờ (0..23, giờ trên máy) bé đã đi dạo bao nhiêu lần: Brain học giờ bạn hay dắt đi.</summary>
        public List<int> Hours = new List<int>();

        /// <summary>Số lần đã ghé từng "chốn nhỏ" (chỉ số = Id trong WalkMap.Nooks). 0 = chưa tìm ra.</summary>
        public List<int> Nooks = new List<int>();

        /// <summary>Số lần tìm ra từng bạn tí hon / thấy từng điều lạ (chỉ số = WalkPeek / WalkWonder).</summary>
        public List<int> Peeks = new List<int>();
        public List<int> Wonders = new List<int>();

        /// <summary>Điều lạ của các chuyến gần đây (cũ trước) + điều muốn ngắm của chuyến gần nhất: chuyến sau chọn thứ khác.</summary>
        public List<int> LastWonders = new List<int>();
        public List<int> LastWishes = new List<int>();

        /// <summary>Số tem đi dạo (làm đủ 3 điều muốn ngắm trong 1 chuyến). Không đổi ra gì, chỉ mở thêm điều lạ.</summary>
        public int Stamps;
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

        /// <summary>Chốn nhỏ trong ảnh / đáng nhớ nhất của chuyến (Id trong WalkMap.Nooks), -1 = không ghé.</summary>
        public int Nook = -1;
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

        /// <summary>Khoảnh khắc + bạn thú gặp trong chuyến (nhật ký, Brain). null = không có.</summary>
        public readonly int[] MomentList;
        public readonly int[] CritterList;

        /// <summary>Bé giật mình / dạn dĩ không sợ mấy lần (Brain: nhút nhát lớn dần).</summary>
        public readonly int Startles;
        public readonly int Braved;

        /// <summary>Bé ghé chỗ mình thích nhất trên tuyến.</summary>
        public readonly bool Favourite;

        /// <summary>Chốn nhỏ đã vào trong chuyến (Id). null = không ghé chỗ nào.</summary>
        public readonly int[] NookList;

        public WalkDone(int route, float minutes, int moments, int newMoments, int keepsake, bool counted,
                        int[] momentList = null, int[] critterList = null, int startles = 0, int braved = 0, bool favourite = false, int[] nookList = null)
        {
            Route = route;
            Minutes = minutes;
            Moments = moments;
            NewMoments = newMoments;
            Keepsake = keepsake;
            Counted = counted;
            MomentList = momentList;
            CritterList = critterList;
            Startles = startles;
            Braved = braved;
            Favourite = favourite;
            NookList = nookList;
        }
    }
}
