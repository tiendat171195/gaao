using System;
using System.Collections.Generic;

namespace PawAI.Pet
{
    /// <summary>
    /// Luật bé học cách chủ đi săn (Phase 27 mốc 3, C# thuần, không ngẫu nhiên): đếm nét chủ vẽ, phai dần theo trận,
    /// tỉ lệ bắt chước có mức nền (bé mới học thì còn theo bản năng), đủ số trận thì mở Tự đánh. Trận bé tự đánh không dạy thêm.
    /// </summary>
    public static class HuntLearn
    {
        /// <summary>Mỗi trận chủ tự đánh, mọi số đã đếm nhân hệ số này: trận gần quan trọng hơn, đổi cách đánh thì bé đổi theo sau vài trận.</summary>
        public const float DecayPerFight = 0.85f;

        /// <summary>Mức nền đè lên dữ liệu (như thêm bấy nhiêu lần chọn theo bản năng).</summary>
        public const float PriorWeight = 4f;

        /// <summary>Bản năng lúc chưa học: chủ yếu quẹt chém, lâu lâu khoanh, gần như chưa biết đổi hình (thứ tự HuntStyle.Kinds).</summary>
        private static readonly float[] StrokePrior = { 0.66f, 0.03f, 0.02f, 0.02f, 0.02f, 0.1f, 0.05f, 0.1f };

        /// <summary>Bé chưa học thì né vùng đỏ khoảng bấy nhiêu phần (mèo con lóng ngóng).</summary>
        public const float RedPrior = 0.3f;

        /// <summary>Bé chưa học thì phá được khoảng bấy nhiêu phần số ấn nhìn thấy.</summary>
        public const float SealPrior = 0.5f;

        /// <summary>Trận chủ tự đánh dưới bấy nhiêu giây thì không tính là đã dạy (vào rồi bỏ ngay).</summary>
        public const float MinTeachSeconds = 15f;

        /// <summary>Đầu trận chủ tự đánh: phai số cũ.</summary>
        public static void NewFight(HuntStyle h)
        {
            if (h == null) return;
            OwnerRules.Fix(h);
            for (int i = 0; i < h.Strokes.Count; i++) h.Strokes[i] *= DecayPerFight;
            for (int i = 0; i < h.Target.Count; i++) h.Target[i] *= DecayPerFight;
            h.SealSeen *= DecayPerFight;
            h.SealBroke *= DecayPerFight;
            h.SealAsked *= DecayPerFight;
            h.SealDrawn *= DecayPerFight;
            h.RedSeen *= DecayPerFight;
            h.RedDodged *= DecayPerFight;
        }

        public static void Count(HuntStyle h, int kind)
        {
            if (h == null || kind < 0 || kind >= HuntStyle.Kinds) return;
            h.Strokes[kind] += 1f;
        }

        public static void CountTarget(HuntStyle h, int target)
        {
            if (h == null || target < 0 || target >= HuntStyle.Targets) return;
            h.Target[target] += 1f;
        }

        /// <summary>1 đường chém xuyên `monsters` con.</summary>
        public static void NoteChain(HuntStyle h, int monsters)
        {
            if (h == null || monsters <= 0) return;
            h.Chain = h.Chain < 0f ? monsters : h.Chain * 0.93f + monsters * 0.07f;
        }

        /// <summary>Chủ nghỉ tay `seconds` giây giữa 2 nét.</summary>
        public static void NoteRest(HuntStyle h, float seconds)
        {
            if (h == null || seconds < 0f) return;
            float s = Math.Min(6f, seconds);
            h.Rest = h.Rest < 0f ? s : h.Rest * 0.95f + s * 0.05f;
        }

        /// <summary>1 nét dài `meters` vẽ mất `seconds` giây (bỏ nhịp đặt tay / nhấc tay). Nét ngắn quá thì không đo được.</summary>
        public static void NoteSpeed(HuntStyle h, float meters, float seconds)
        {
            if (h == null || !(meters >= 1.5f) || !(seconds > 0f)) return;
            float v = Math.Min(20f, meters / Math.Max(0.05f, seconds - TouchSeconds));
            h.Speed = h.Speed < 0f ? v : h.Speed * 0.95f + v * 0.05f;
        }

        /// <summary>Đặt tay + nhấc tay mất bấy nhiêu giây, không tính vào tốc độ vẽ.</summary>
        public const float TouchSeconds = 0.12f;

        /// <summary>Phần (0..1) chủ chọn loại nét `kind`, có mức nền.</summary>
        public static float StrokeShare(HuntStyle h, int kind)
        {
            float prior = StrokePrior[Math.Max(0, Math.Min(HuntStyle.Kinds - 1, kind))];
            if (h?.Strokes == null || h.Strokes.Count < HuntStyle.Kinds) return prior;
            float total = 0f;
            foreach (float c in h.Strokes) total += c;
            return (h.Strokes[kind] + prior * PriorWeight) / (total + PriorWeight);
        }

        /// <summary>Phần (0..1) chủ nhắm loại quái `target`, có mức nền (bản năng: nhắm con gần nhất).</summary>
        public static float TargetShare(HuntStyle h, int target)
        {
            float prior = target == 0 ? 0.8f : 0.1f;
            if (h?.Target == null || h.Target.Count < HuntStyle.Targets) return prior;
            float total = 0f;
            foreach (float t in h.Target) total += t;
            return (h.Target[target] + prior * PriorWeight) / (total + PriorWeight);
        }

        /// <summary>Phần (0..1) vùng đỏ chủ né kịp, có mức nền: dạy né giỏi thì bé né giỏi, không né thì bé cũng đứng chịu đòn.</summary>
        public static float RedShare(HuntStyle h)
        {
            if (h == null) return RedPrior;
            return (h.RedDodged + RedPrior * PriorWeight) / (h.RedSeen + PriorWeight);
        }

        /// <summary>Phần (0..1) ấn chủ vẽ đúng hình phá được, có mức nền.</summary>
        public static float SealShare(HuntStyle h)
        {
            if (h == null) return SealPrior;
            return Math.Min(1f, (h.SealBroke + SealPrior * PriorWeight) / (h.SealSeen + PriorWeight));
        }

        public static int FightsToLearn(Species s) => Math.Max(1, SpeciesMind.For(s).FightsToLearn);

        /// <summary>Đã dạy đủ để bé tự đánh chưa.</summary>
        public static bool CanAuto(HuntStyle h, Species s) => h != null && h.OwnerFights >= FightsToLearn(s);

        /// <summary>Còn bấy nhiêu trận nữa mới đủ dạy (0 = đủ).</summary>
        public static int FightsLeft(HuntStyle h, Species s) => Math.Max(0, FightsToLearn(s) - (h?.OwnerFights ?? 0));

        /// <summary>Hết 1 trận: ghi công cho người dạy hay cho bé tự đánh.</summary>
        public static void Credit(HuntStyle h, bool auto, bool won, float hpLeft01 = 1f)
        {
            if (h == null) return;
            if (auto)
            {
                h.AutoFights++;
                if (won) h.AutoWins++;
            }
            else
            {
                h.OwnerFights++;
                if (won) h.OwnerWins++;
                h.FormFights = h.FormFights * DecayPerFight + 1f;
                h.FormScore = h.FormScore * DecayPerFight + (won ? 0.5f + 0.5f * Math.Max(0f, Math.Min(1f, hpLeft01)) : 0f);
            }
        }

        /// <summary>Lối săn bé đã học từ bạn (1 dòng, cho bộ não LLM). null = chưa học trận nào.</summary>
        public static string StyleLine(HuntStyle h, Species s)
        {
            if (h == null || h.OwnerFights <= 0) return null;
            OwnerRules.Fix(h);
            int need = FightsToLearn(s);
            var parts = new List<string>();
            float shapes = 0f, all = 0f;
            for (int k = 0; k < HuntStyle.Kinds; k++)
            {
                all += h.Strokes[k];
                if (k >= 1 && k <= 4) shapes += h.Strokes[k];
            }
            if (all >= 5f)
            {
                if (h.Strokes[5] / all >= 0.14f) parts.Add("hay khoanh gom cả đàn");
                else if (shapes / all >= 0.25f) parts.Add("hay đổi hình vẽ liên tục");
                else if (h.Strokes[0] / all >= 0.5f) parts.Add("hay quẹt đường chém");
                if (h.Strokes[7] / all >= 0.35f) parts.Add("hay chạm cho bé chạy vòng quanh");
            }
            if (h.Chain >= 3f) parts.Add("mỗi nét nối khoảng " + (int)Math.Round(h.Chain) + " con");
            if (h.SealSeen >= 3f) parts.Add("phá ấn khoảng " + (int)Math.Round(SealShare(h) * 100f) + "%");
            if (h.RedSeen >= 3f) parts.Add("né vùng đỏ khoảng " + (int)Math.Round(RedShare(h) * 100f) + "%");
            if (TargetShare(h, 1) >= 0.35f) parts.Add("hay nhắm quái yếu máu");
            else if (TargetShare(h, 2) >= 0.35f) parts.Add("hay nhắm con mạnh nhất");
            string head = h.OwnerFights >= need
                ? "Bé đã học đủ cách bạn đi săn (" + h.OwnerFights + " trận), giờ tự săn được"
                : "Bé đang học bạn đi săn (" + h.OwnerFights + "/" + need + " trận)";
            string line = parts.Count > 0 ? head + ": bạn " + string.Join(", ", parts) : head;
            if (h.AutoFights > 0) line += "; bé tự săn " + h.AutoFights + " trận, thắng " + h.AutoWins;
            return line;
        }
    }
}
