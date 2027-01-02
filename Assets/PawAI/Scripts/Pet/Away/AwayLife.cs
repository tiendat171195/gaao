using System;
using System.Collections.Generic;

namespace PawAI.Pet
{
    /// <summary>Bé đang làm gì lúc bạn không mở game (GDD G107). Lưu file theo số: chỉ thêm ở cuối.</summary>
    public enum AwayAct
    {
        None = 0,
        Job = 1,      // việc vườn bạn đã nhờ
        Sleep = 2,
        Play = 3,     // tập tính của loài (AwayNote.What = HabitKind)
        Drink = 4,
        Toilet = 5,
        Hungry = 6,   // đói: ngồi chờ ở khay ăn
        Wait = 7,     // đúng giờ bạn hay ghé: ngồi ngóng bạn
        Rest = 8,     // nằm nghỉ, liếm lông, ngó quanh
    }

    /// <summary>1 loại việc bé đã làm lúc bạn vắng: mấy lần, tổng bao nhiêu phút.</summary>
    public sealed class AwayNote
    {
        public AwayAct Act;

        /// <summary>Play: HabitKind; Job: FarmJob; loại khác: 0.</summary>
        public int What;
        public int Times;
        public double Minutes;
    }

    /// <summary>Sổ của lần vắng gần nhất (trong file lưu): để kể lại cho bạn, cho bộ não AI và để dựng đúng cảnh lúc bạn mở game.</summary>
    public sealed class AwayLog
    {
        public DateTime LeftUtc, BackUtc;
        public List<AwayNote> Did = new List<AwayNote>();

        /// <summary>Lúc bạn mở game bé đang làm gì + từ lúc nào.</summary>
        public AwayAct Now;
        public int NowWhat;
        public DateTime NowSinceUtc;

        public double Hours => Math.Max(0.0, (BackUtc - LeftUtc).TotalHours);

        public AwayNote Find(AwayAct act, int what = 0)
        {
            if (Did != null)
                foreach (AwayNote n in Did)
                    if (n != null && n.Act == act && n.What == what) return n;
            return null;
        }

        public void Add(AwayAct act, int what, double minutes, bool again)
        {
            AwayNote n = Find(act, what);
            if (n == null) Did.Add(n = new AwayNote { Act = act, What = what });
            if (again || n.Times == 0) n.Times++;
            n.Minutes += Math.Max(0.0, minutes);
        }

        public double Minutes(AwayAct act)
        {
            double t = 0.0;
            if (Did != null)
                foreach (AwayNote n in Did)
                    if (n != null && n.Act == act) t += n.Minutes;
            return t;
        }
    }

    /// <summary>
    /// Nếp sống của bé lúc bạn không mở game. PetService hỏi khi tính bù khoảng vắng; thông báo hỏi khi đoán trước. Không có ai trả lời (null) thì coi
    /// như bé ngủ suốt như trước.
    /// </summary>
    public interface IAwayLife
    {
        /// <param name="dry">true = chỉ đoán trước trên bản sao: không đụng tới vườn, không lưu sổ.</param>
        IAwaySession Leave(PetData pet, DateTime fromUtc, bool dry);
    }

    /// <summary>1 lần vắng đang được chạy lại từ đầu tới cuối.</summary>
    public interface IAwaySession
    {
        /// <summary>Bé đang ngủ hay thức ở lúc `at` (gọi theo giờ tăng dần), và giữ nguyên như vậy tới `until`.</summary>
        bool Asleep(PetData pet, DateTime at, out DateTime until);

        /// <summary>Tính xong tới `now`: bạn đã quay lại (hoặc bé đã mất).</summary>
        void Back(PetData pet, DateTime now);
    }
}
