using System.Collections.Generic;

namespace PawAI.Core
{
    /// <summary>1 nhiệm vụ battle pass: cần làm `Target` lần, đã làm `Progress` lần, xong thì tự cộng `Points` điểm (không phải bấm nhận).</summary>
    public sealed class PassMission
    {
        public QuestKind Kind;
        public int Target;
        public int Progress;
        public int Points;

        public bool Done => Progress >= Target;
    }

    /// <summary>1 mùa của người chơi. Id = số mùa (1, 2, 3...). File lưu trước chiều 26/12 dùng tháng (202612), PassService tự đổi.</summary>
    public sealed class PassSeason
    {
        public int Id;
        public int Points;

        /// <summary>Đã mua VIP cho mùa này (hết mùa là hết, không tự gia hạn).</summary>
        public bool Vip;

        /// <summary>Các mốc đã nhận quà (1..30) ở hàng thường / hàng VIP.</summary>
        public List<int> Free = new List<int>();
        public List<int> Paid = new List<int>();

        /// <summary>Mùa đã khép: quà chưa nhận đã tự chuyển vào túi.</summary>
        public bool Closed;
    }

    /// <summary>
    /// Battle pass trong file lưu (GDD G92). Của người chơi: bé mất thì điểm, VIP, quà đã nhận vẫn còn nguyên. Ngày / tuần tính theo <see cref="GameDay"/>.
    /// </summary>
    public sealed class PassData
    {
        public List<PassSeason> Seasons = new List<PassSeason>();

        /// <summary>Bảng DEV đã nhảy trước mấy mùa (người chơi thật luôn là 0).</summary>
        public int DebugSeasons;

        public int Day;
        public List<PassMission> Daily = new List<PassMission>();

        /// <summary>Đã cộng điểm thưởng xong cả 3 nhiệm vụ ngày / đã dùng lượt đổi nhiệm vụ hôm nay.</summary>
        public bool AllDone;
        public bool Swapped;

        /// <summary>Ngày thứ Hai của tuần đang chạy.</summary>
        public int Week;
        public List<PassMission> Weekly = new List<PassMission>();
    }

    /// <summary>Battle pass vừa đổi (điểm, nhiệm vụ, quà, VIP, mùa mới).</summary>
    public readonly struct PassChanged
    {
    }

    /// <summary>Vừa xong 1 nhiệm vụ battle pass: +điểm. LevelUp = vừa lên mốc mới (Level).</summary>
    public readonly struct PassPointsWon
    {
        public readonly string What;
        public readonly int Points;
        public readonly int Level;
        public readonly bool LevelUp;

        public PassPointsWon(string what, int points, int level, bool levelUp)
        {
            What = what;
            Points = points;
            Level = level;
            LevelUp = levelUp;
        }
    }

    /// <summary>Người chơi vừa cất 1 tấm ảnh tự chụp vào album.</summary>
    public readonly struct PhotoKept
    {
    }

    /// <summary>Người chơi vừa tưới 1 luống rau (bé tự tưới thì không báo).</summary>
    public readonly struct CropWatered
    {
        public readonly int Plot;
        public CropWatered(int plot) { Plot = plot; }
    }
}
