using System;
using System.Collections.Generic;

namespace PawAI.Battle
{
    /// <summary>Mục tiêu thêm của 1 tầng: sao thứ 2 (giữ máu), sao thứ 3 (nhanh), thử thách của tầng.</summary>
    public enum TowerGoalKind { KeepHp = 0, Fast = 1, Trial = 2 }

    /// <summary>1 dòng mục tiêu hiện trong trận. Seconds &gt; 0 = có hạn giờ (HUD đếm ngược theo số này).</summary>
    public readonly struct TowerGoal
    {
        public readonly TowerGoalKind Kind;
        public readonly string Text;
        public readonly float Seconds;

        public TowerGoal(TowerGoalKind kind, string text, float seconds = 0f)
        {
            Kind = kind;
            Text = text;
            Seconds = seconds;
        }
    }

    /// <summary>
    /// Mục tiêu sao + thử thách của 1 tầng, 1 nguồn duy nhất: HUD trong trận hỏi <see cref="Met"/> mỗi khung hình, lúc tính sao
    /// <see cref="TowerService.StarsFor"/> hỏi đúng hàm này — thứ người chơi thấy đang giữ được luôn là thứ được tính.
    /// </summary>
    public static class TowerGoals
    {
        public static List<TowerGoal> Of(TowerFloor f, TowerConfig c = null)
        {
            c = c ?? TowerBook.Config;
            var l = new List<TowerGoal>
            {
                new TowerGoal(TowerGoalKind.KeepHp, "Còn từ " + Percent(c.TwoStarHp) + "% máu"),
                new TowerGoal(TowerGoalKind.Fast, "Trong " + (int)f.TimeTarget + " giây", f.TimeTarget),
            };
            switch (f.Trial)
            {
                case TowerTrial.Fast:
                    l.Add(new TowerGoal(TowerGoalKind.Trial, "Trong " + (int)c.TrialFastSeconds + " giây", c.TrialFastSeconds));
                    break;
                case TowerTrial.KeepHp:
                    l.Add(new TowerGoal(TowerGoalKind.Trial, "Còn từ " + Percent(c.TrialKeepHp) + "% máu"));
                    break;
                case TowerTrial.NoGuard:
                    l.Add(new TowerGoal(TowerGoalKind.Trial, "Không dùng khiên hệ"));
                    break;
            }
            return l;
        }

        /// <summary>Thắng ngay lúc này thì mục tiêu có đạt không (máu còn, giây đã đánh, đã dùng khiên chưa).</summary>
        public static bool Met(TowerFloor f, TowerGoalKind kind, float hp01, float seconds, bool usedGuard, TowerConfig c = null)
        {
            c = c ?? TowerBook.Config;
            switch (kind)
            {
                case TowerGoalKind.KeepHp: return hp01 >= c.TwoStarHp - 1e-4f;
                case TowerGoalKind.Fast: return seconds <= f.TimeTarget + 1e-3f;
                default: return TowerService.TrialMet(f, true, hp01, seconds, usedGuard, c);
            }
        }

        private static int Percent(float k) => (int)Math.Round(k * 100f);
    }
}
