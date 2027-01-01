using System;
using System.Collections.Generic;
using PawAI.Core;

namespace PawAI.Pet
{
    /// <summary>
    /// Các mốc đã đạt của 1 bé, thứ có thưởng 1 lần cho mỗi bé (GDD G105): sao săn, sao tháp, rương, sổ tay quái, tình thân, tuổi, giai đoạn. Máy chủ so 2 lần
    /// gửi để biết được phép có thêm bao nhiêu Coin. Bé mất thì tiến độ trong file lưu về 0, nên phải chép lại ở đây trước khi xóa: chơi không mạng qua đời bé
    /// trước rồi mới nối thì Coin bé đó kiếm vẫn được công nhận.
    /// </summary>
    public sealed class PetMarks
    {
        public string Id;
        public DateTime BornUtc;
        public EvolutionStage Stage;
        public AdultForm Form;
        public double Growth;
        public int UltimateStars, Bond, BirthdayDays;
        public List<int> Hunt = new List<int>(), Monsters = new List<int>(), Tower = new List<int>(), Trials = new List<int>(), Chests = new List<int>();

        public static PetMarks Of(GameSave g, PetData p)
        {
            if (g == null || p == null) return null;
            return new PetMarks
            {
                Id = p.Id,
                BornUtc = p.BornAtUtc,
                Stage = p.Growth?.Stage ?? EvolutionStage.Baby,
                Form = p.Growth?.Form ?? AdultForm.None,
                Growth = p.Growth?.GrowthHours ?? 0.0,
                UltimateStars = p.Growth?.UltimateStars ?? 0,
                Bond = p.Bond?.Level ?? 0,
                BirthdayDays = p.Bond?.BirthdayDays ?? 0,
                Hunt = Copy(g.Adventure?.Stars),
                Monsters = Copy(g.Adventure?.BookLevel),
                Tower = Copy(g.Tower?.Stars),
                Trials = Copy(g.Tower?.Trials),
                Chests = Copy(g.Tower?.Chests),
            };
        }

        private static List<int> Copy(List<int> l) => l == null ? new List<int>() : new List<int>(l);
    }
}
