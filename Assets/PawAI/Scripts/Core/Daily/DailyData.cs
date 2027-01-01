using System.Collections.Generic;

namespace PawAI.Core
{
    /// <summary>Loại nhiệm vụ battle pass (GDD G92). Số cũ giữ nguyên để đọc được file lưu; thêm mới thì thêm số mới.</summary>
    public enum QuestKind
    {
        Feed = 0, Bathe = 1, Cuddle = 2, Workout = 3, WinAdventure = 4, AdventureStar = 5, WinBattle = 6, PlayPvp = 7, Dig = 8, Play = 9,
        Hunt = 10, Harvest = 11, Trick = 12, Walk = 13, Wish = 14,

        // ---- battle pass 26/12
        Water = 15, Photo = 16, Talk = 17, Fight = 18, Tower = 19, Plant = 20,
    }

    /// <summary>Vừa xong 1 nhiệm vụ ngày (Phase 23: +15 phút lớn).</summary>
    public readonly struct QuestCompleted
    {
        public readonly QuestKind Kind;
        public QuestCompleted(QuestKind kind) { Kind = kind; }
    }

    /// <summary>
    /// Điểm danh theo chuỗi ngày + điểm đào kho báu (Phase 7.3, trong file lưu game; bé mất thì chuỗi ngày bắt đầu lại).
    /// "Ngày" là ngày game (<see cref="GameDay"/>: đổi lúc 6 giờ sáng GMT+7), dạng yyyy-MM-dd.
    /// </summary>
    public sealed class DailyData
    {
        /// <summary>Ngày của bộ điểm đào hiện tại.</summary>
        public string Day;

        /// <summary>Ngày mở game gần nhất + chuỗi ngày mở game liên tiếp (1..) + quà hôm nay đã nhận chưa.</summary>
        public string LastLoginDay;
        public int Streak;
        public bool GiftClaimed;

        /// <summary>Ngày mà bảng điểm danh đã tự mở (mỗi ngày tự mở 1 lần).</summary>
        public string ShownDay;

        /// <summary>Điểm đào hôm nay đã đào (chỉ số trong danh sách điểm đào của hôm nay).</summary>
        public List<int> Dug = new List<int>();

        /// <summary>Số ngẫu nhiên riêng của người chơi: mỗi người 1 bộ nhiệm vụ / điểm đào khác nhau mỗi ngày.</summary>
        public uint Salt;

        /// <summary>Ngày bé đã ăn túi bánh của cối xay gió (Phase 8.4). Khác hôm nay = hôm nay cối xay gió còn bánh.</summary>
        public string WindmillDay;
    }

    /// <summary>Vừa hết 1 trận. Mode = số của BattleMode (0 Huấn luyện, 1 Đấu Bot / Leo tháp, 2 PvP, 3 Thám hiểm). Nhiệm vụ battle pass nghe sự kiện này.</summary>
    public readonly struct BattleEnded
    {
        public readonly int Mode;
        public readonly bool Won;

        /// <summary>Mình tự bỏ cuộc: không tính nhiệm vụ (không thì vào trận rồi thoát ngay là xong).</summary>
        public readonly bool Left;

        /// <summary>Trận ở Leo tháp (chung Mode 1 với đấu Bot): giờ lớn tính theo sao chứ không tính là 1 buổi tập.</summary>
        public readonly bool Tower;

        public BattleEnded(int mode, bool won, bool left = false, bool tower = false)
        {
            Tower = tower;
            Mode = mode;
            Won = won;
            Left = left;
        }
    }
}
