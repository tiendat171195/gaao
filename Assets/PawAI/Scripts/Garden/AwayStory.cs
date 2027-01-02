using System;
using System.Collections.Generic;
using PawAI.Core;
using PawAI.Pet;

namespace PawAI.Garden
{
    /// <summary>
    /// Kể lại lúc bạn vắng bé đã làm gì (GDD G107), từ sổ <see cref="AwayLog"/>: dòng báo của game, hình trong mây suy nghĩ, sự thật đưa cho bộ não AI.
    /// Không viết câu nói thay bé: lời của bé chỉ do AI trên máy viết.
    /// </summary>
    public static class AwayStory
    {
        /// <summary>Tên việc, kể ở ngôi thứ ba ("đuổi bướm"). null = không đáng kể.</summary>
        public static string NameOf(AwayAct act, int what)
        {
            switch (act)
            {
                case AwayAct.Sleep: return "ngủ";
                case AwayAct.Drink: return "ra hồ uống nước";
                case AwayAct.Toilet: return "đi vệ sinh";
                case AwayAct.Hungry: return "ngồi chờ ăn bên khay";
                case AwayAct.Wait: return "ngồi ngóng bạn";
                case AwayAct.Rest: return "nằm chơi";
                case AwayAct.Play: return PlayName((HabitKind)what);
                case AwayAct.Job:
                    switch ((FarmJob)what)
                    {
                        case FarmJob.Sow: return "gieo hạt";
                        case FarmJob.Bug: return "bắt sâu";
                        case FarmJob.Water: return "tưới rau";
                        default: return "hái quả";
                    }
                default: return null;
            }
        }

        private static string PlayName(HabitKind k)
        {
            switch (k)
            {
                case HabitKind.ChaseButterfly: return "đuổi bướm";
                case HabitKind.Prowl: return "rình lá rơi";
                case HabitKind.ClawTree: return "mài vuốt gốc cây";
                case HabitKind.CircleTree: return "bay quanh cây";
                case HabitKind.PerchTree: return "đậu cành cây hót";
                case HabitKind.Sunbathe: return "phơi nắng";
                case HabitKind.CoilShade: return "nằm bóng cây";
                case HabitKind.SkyLoop: return "bay lượn trên vườn";
                case HabitKind.Zoomies: return "chạy vòng vòng";
                case HabitKind.RollGrass: return "lăn cỏ";
                case HabitKind.ChaseTail: return "đuổi đuôi";
                case HabitKind.PounceLeaf: return "vồ lá rơi";
                case HabitKind.BellyUp: return "nằm phơi bụng";
                case HabitKind.PawWater: return "vọc nước bờ hồ";
                case HabitKind.HideBush: return "chui bụi trốn";
                default: return "khám phá vườn";
            }
        }

        /// <summary>"10 phút", "8 giờ", "3 ngày".</summary>
        public static string Span(double hours)
        {
            if (hours >= 48) return (int)(hours / 24) + " ngày";
            if (hours >= 1) return Math.Max(1, (int)Math.Round(hours)) + " giờ";
            return Math.Max(1, (int)Math.Round(hours * 60)) + " phút";
        }

        /// <summary>Những việc đáng kể nhất, việc bạn nhờ trước: "tưới 2 luống", "ngủ 7 giờ", "đuổi bướm".</summary>
        public static List<string> Did(AwayLog log, int max)
        {
            var list = new List<string>();
            if (log?.Did == null) return list;
            foreach (AwayNote n in log.Did)
                if (n != null && n.Act == AwayAct.Job && list.Count < max)
                    list.Add((FarmJob)n.What == FarmJob.Sow ? "gieo " + n.Times + " luống" : (FarmJob)n.What == FarmJob.Bug ? "bắt " + n.Times + " con sâu"
                             : (FarmJob)n.What == FarmJob.Water ? "tưới " + n.Times + " luống" : "hái " + n.Times + " luống");
            double slept = log.Minutes(AwayAct.Sleep);
            if (slept >= 20 && list.Count < max) list.Add("ngủ " + Span(slept / 60.0));
            foreach (AwayNote n in Plays(log))
                if (list.Count < max) list.Add(NameOf(n.Act, n.What));
            if (list.Count < max && log.Find(AwayAct.Wait) != null) list.Add(NameOf(AwayAct.Wait, 0));
            if (list.Count < max && log.Find(AwayAct.Drink) != null) list.Add(NameOf(AwayAct.Drink, 0));
            if (list.Count == 0 && log.Find(AwayAct.Rest) != null) list.Add(NameOf(AwayAct.Rest, 0));
            return list;
        }

        /// <summary>Các trò đã chơi, trò chơi lâu nhất trước.</summary>
        private static List<AwayNote> Plays(AwayLog log)
        {
            List<AwayNote> p = log.Did.FindAll(n => n != null && n.Act == AwayAct.Play);
            p.Sort((a, b) => b.Minutes != a.Minutes ? b.Minutes.CompareTo(a.Minutes) : a.What.CompareTo(b.What));
            return p;
        }

        public static string Join(List<string> parts) =>
            parts.Count == 0 ? "" : parts.Count == 1 ? parts[0] : string.Join(", ", parts.GetRange(0, parts.Count - 1)) + " và " + parts[parts.Count - 1];

        /// <summary>Sự thật đưa cho bộ não AI viết lời bé (không hiện cho người chơi). null = không có gì để kể.</summary>
        public static string Facts(AwayLog log, int max = 3)
        {
            List<string> did = Did(log, max);
            return did.Count == 0 ? null : "Lúc bạn vắng " + Span(log.Hours) + ", bé " + Join(did) + ".";
        }

        /// <summary>Hình trong mây: việc bạn nhờ, rồi trò chơi, rồi ngủ.</summary>
        public static List<ThoughtPic> Pics(AwayLog log, int max)
        {
            var pics = new List<ThoughtPic>();
            void Add(ThoughtPic p)
            {
                if (p != ThoughtPic.None && pics.Count < max && !pics.Contains(p)) pics.Add(p);
            }
            if (log?.Did == null) return pics;
            if (log.Did.Exists(n => n != null && n.Act == AwayAct.Job)) Add(ThoughtPic.Farm);
            foreach (AwayNote n in Plays(log))
            {
                Add(PicOf((HabitKind)n.What));
                if (pics.Count >= 2) break;
            }
            if (log.Minutes(AwayAct.Sleep) >= 20) Add(ThoughtPic.Sleep);
            if (log.Find(AwayAct.Wait) != null) Add(ThoughtPic.Owner);
            if (log.Find(AwayAct.Hungry) != null) Add(ThoughtPic.Food);
            if (log.Find(AwayAct.Drink) != null) Add(ThoughtPic.Pond);
            return pics;
        }

        private static ThoughtPic PicOf(HabitKind k)
        {
            switch (k)
            {
                case HabitKind.ClawTree: return ThoughtPic.Claw;
                case HabitKind.Sunbathe:
                case HabitKind.BellyUp: return ThoughtPic.Sun;
                case HabitKind.CoilShade: return ThoughtPic.Shade;
                case HabitKind.PawWater: return ThoughtPic.Pond;
                default: return ThoughtPic.Spot;
            }
        }
    }
}
