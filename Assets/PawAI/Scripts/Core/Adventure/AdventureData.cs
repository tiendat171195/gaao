using System.Collections.Generic;

namespace PawAI.Core
{
    /// <summary>
    /// Tiến độ Thám hiểm (Phase 7.2, trong file lưu game). Bé mất thì về 0 hết (sao, số trận, sổ tay quái), bé mới đánh lại từ 1-1.
    /// </summary>
    public sealed class AdventureData
    {
        /// <summary>Số sao (0..3) của từng màn, theo thứ tự trên bản đồ. Thiếu phần tử = 0 sao.</summary>
        public List<int> Stars = new List<int>();

        public int Wins;
        public int Losses;

        /// <summary>Sổ tay quái rừng (Phase 10.3): số con đã hạ theo loại quái (chỉ số = số của MonsterKind).</summary>
        public List<int> Kills = new List<int>();

        /// <summary>Sổ tay: mỗi loại quái đã nhận thưởng tới mốc thứ mấy (0 = chưa mốc nào).</summary>
        public List<int> BookLevel = new List<int>();

        /// <summary>Kiểu bản đồ lúc ghi sao (Phase 24): 0 = 5 vùng × 5 màn cũ, 1 = 3 chương × 6 màn, 2 = 10 map × 10 màn. AdventureService tự đổi chỗ sao khi cũ hơn.</summary>
        public int Layout;

        /// <summary>G96: 6 chiêu người chơi chọn mang vào 1vs1 / Leo tháp (bit theo SkillId; 0 = chưa chọn, game tự chọn). Chiêu đã học không ghi riêng: tính từ sao.</summary>
        public int Loadout;

        /// <summary>Bản lưu trước 27/12: bé đã có hệ giữ lại các chiêu hệ đang dùng (bit theo SkillId).</summary>
        public int KeptSkills;
    }

    /// <summary>Vừa đi săn xong: hạ được `Count` quái (nhiệm vụ ngày "hạ N quái rừng" nghe sự kiện này).</summary>
    public readonly struct MonstersHunted
    {
        public readonly int Count;
        public MonstersHunted(int count) { Count = count; }
    }

    /// <summary>
    /// Hết 1 lần đi săn, thắng hay thua (Phase 27 mốc 3, bộ não nghe): Auto = bé tự đánh phần lớn trận, Taught = chủ tự đánh (dạy bé),
    /// Unlocked = trận này vừa dạy đủ để mở nút Auto.
    /// </summary>
    public readonly struct HuntFinished
    {
        public readonly bool Won;
        public readonly bool Auto;
        public readonly bool Taught;
        public readonly bool Unlocked;

        public HuntFinished(bool won, bool auto, bool taught, bool unlocked)
        {
            Won = won;
            Auto = auto;
            Taught = taught;
            Unlocked = unlocked;
        }
    }

    /// <summary>Vừa thắng 1 màn Thám hiểm (nhiệm vụ ngày nghe sự kiện này). NewStars = số sao mới có thêm.</summary>
    public readonly struct AdventureWon
    {
        public readonly int Stage;
        public readonly int Stars;
        public readonly int NewStars;
        public readonly bool FirstClear;

        public AdventureWon(int stage, int stars, int newStars, bool firstClear)
        {
            Stage = stage;
            Stars = stars;
            NewStars = newStars;
            FirstClear = firstClear;
        }
    }
}
