using System;
using System.Collections.Generic;

namespace PawAI.Core
{
    /// <summary>1 bãi bé đi bậy trên cỏ, chờ bạn dọn (toạ độ vườn).</summary>
    public sealed class ToiletMess
    {
        public float X, Y;
        public DateTime AtUtc;
    }

    /// <summary>Đi vệ sinh của bé (16/12, Dat). Lưu trong PetData; bé mất thì mất theo.</summary>
    public sealed class ToiletData
    {
        /// <summary>0..1: buồn đi tới đâu (1 = phải đi).</summary>
        public float Urge;
        public DateTime UpdatedUtc;

        /// <summary>Số ngày bé đã đi đúng góc cát (bạn dẫn hoặc tự đi). Đủ ~7 ngày là quen hẳn.</summary>
        public int SandDays;
        public string LastSandDay;

        /// <summary>Số ngày đã có góc cát (bé tự học dần theo bản năng, chậm).</summary>
        public int Days;
        public string LastDay;

        /// <summary>Góc cát bẩn: số lần đi chưa cào dọn. LastRakeUtc = lần cuối bạn cào cát.</summary>
        public int Dirt;
        public DateTime LastRakeUtc;

        public List<ToiletMess> Mess = new List<ToiletMess>();
    }
}
