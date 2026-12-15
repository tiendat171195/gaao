using System;
using System.Collections.Generic;

namespace PawAI.Pet
{
    /// <summary>
    /// Luật bé học cách chủ đi săn (Phase 27 mốc 3, C# thuần, không ngẫu nhiên): đếm việc chủ làm theo tình huống, phai dần theo trận,
    /// tỉ lệ bắt chước có mức nền (bé mới học thì còn theo bản năng), đủ số trận thì mở Auto. Trận tự đánh (Auto) không dạy thêm.
    /// </summary>
    public static class HuntLearn
    {
        /// <summary>Mỗi trận chủ tự đánh, mọi số đã đếm nhân hệ số này: trận gần quan trọng hơn, đổi cách đánh thì bé đổi theo sau vài trận.</summary>
        public const float DecayPerFight = 0.85f;

        /// <summary>Mức nền đè lên dữ liệu (như thêm bấy nhiêu lần chọn theo bản năng).</summary>
        public const float PriorWeight = 4f;

        /// <summary>Bản năng lúc chưa học: đứng cho bé tự cào / xông tới / lùi / chạy ngang.</summary>
        private static readonly float[] MovePrior = { 0.45f, 0.35f, 0.1f, 0.1f };

        /// <summary>Bản năng bấm nút mỗi nhịp sẵn sàng: chiêu hệ / thủ hệ / Tuyệt chiêu / Vồ.</summary>
        private static readonly float[] ButtonPrior = { 0.06f, 0.02f, 0.15f, 0.05f };

        /// <summary>Bé chưa học thì né vùng đỏ khoảng bấy nhiêu phần (mèo con lóng ngóng).</summary>
        public const float RedPrior = 0.3f;

        /// <summary>Trận chủ tự đánh dưới bấy nhiêu giây thì không tính là đã dạy (vào rồi bỏ ngay).</summary>
        public const float MinTeachSeconds = 15f;

        public static int Index(int situation, int action) => situation * HuntStyle.Actions + action;

        /// <summary>Đầu trận chủ tự đánh: phai số cũ.</summary>
        public static void NewFight(HuntStyle h)
        {
            if (h == null) return;
            OwnerRules.Fix(h);
            for (int i = 0; i < h.Counts.Count; i++) h.Counts[i] *= DecayPerFight;
            for (int i = 0; i < h.Ready.Count; i++) h.Ready[i] *= DecayPerFight;
            for (int i = 0; i < h.Target.Count; i++) h.Target[i] *= DecayPerFight;
            h.RedSeen *= DecayPerFight;
            h.RedDodged *= DecayPerFight;
        }

        public static void Count(HuntStyle h, int situation, int action, float w = 1f)
        {
            if (h == null || situation < 0 || situation >= HuntStyle.Situations || action < 0 || action >= HuntStyle.Actions) return;
            h.Counts[Index(situation, action)] += w;
        }

        public static void CountReady(HuntStyle h, int situation, int button, float w = 1f)
        {
            if (h == null || situation < 0 || situation >= HuntStyle.Situations || button < 0 || button >= HuntStyle.Buttons) return;
            h.Ready[situation * HuntStyle.Buttons + button] += w;
        }

        public static void CountTarget(HuntStyle h, int target)
        {
            if (h == null || target < 0 || target >= HuntStyle.Targets) return;
            h.Target[target] += 1f;
        }

        /// <summary>Chủ đứng cho bé tự cào: nhớ khoảng cách tới quái gần nhất (trung bình trượt).</summary>
        public static void NoteDistance(HuntStyle h, float edge)
        {
            if (h == null || edge < 0f || edge > 20f) return;
            h.Distance = h.Distance < 0f ? edge : h.Distance * 0.97f + edge * 0.03f;
        }

        /// <summary>Phần (0..1) chủ chọn việc chạy `move` (0..3) ở tình huống `s`, có mức nền.</summary>
        public static float MoveShare(HuntStyle h, int s, int move)
        {
            float prior = MovePrior[Math.Max(0, Math.Min(3, move))];
            if (h?.Counts == null || h.Counts.Count < HuntStyle.Situations * HuntStyle.Actions) return prior;
            float total = 0f;
            for (int a = 0; a < HuntStyle.FirstButton; a++) total += h.Counts[Index(s, a)];
            return (h.Counts[Index(s, move)] + prior * PriorWeight) / (total + PriorWeight);
        }

        /// <summary>Xác suất bấm nút `button` (0..3) mỗi nhịp nó sẵn sàng ở tình huống `s`, theo thói quen của chủ.</summary>
        public static float ButtonRate(HuntStyle h, int s, int button)
        {
            float prior = ButtonPrior[Math.Max(0, Math.Min(3, button))];
            if (h?.Ready == null || h.Ready.Count < HuntStyle.Situations * HuntStyle.Buttons) return prior;
            float ready = h.Ready[s * HuntStyle.Buttons + button];
            float pressed = h.Counts[Index(s, HuntStyle.FirstButton + button)];
            return Math.Min(1f, (pressed + prior * PriorWeight) / (ready + PriorWeight));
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

        public static int FightsToLearn(Species s) => Math.Max(1, SpeciesMind.For(s).FightsToLearn);

        /// <summary>Đã dạy đủ để bé tự đánh chưa.</summary>
        public static bool CanAuto(HuntStyle h, Species s) => h != null && h.OwnerFights >= FightsToLearn(s);

        /// <summary>Còn bấy nhiêu trận nữa mới đủ dạy (0 = đủ).</summary>
        public static int FightsLeft(HuntStyle h, Species s) => Math.Max(0, FightsToLearn(s) - (h?.OwnerFights ?? 0));

        /// <summary>Hết 1 trận: ghi công cho người dạy hay cho bé tự đánh.</summary>
        public static void Credit(HuntStyle h, bool auto, bool won)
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
            }
        }

        /// <summary>Lối săn bé đã học từ bạn (1 dòng, cho bộ não LLM). null = chưa học trận nào.</summary>
        public static string StyleLine(HuntStyle h, Species s)
        {
            if (h == null || h.OwnerFights <= 0) return null;
            int need = FightsToLearn(s);
            var parts = new List<string>();
            float stand = 0f, rush = 0f, back = 0f;
            for (int sit = 0; sit < HuntStyle.Situations; sit++)
            {
                stand += h.Counts[Index(sit, 0)];
                rush += h.Counts[Index(sit, 1)];
                back += h.Counts[Index(sit, 2)] + h.Counts[Index(sit, 3)];
            }
            if (back > rush && (h.Distance < 0f || h.Distance > 1.5f)) parts.Add("hay lùi ra giữ khoảng cách");
            else if (rush > back && h.Distance >= 0f && h.Distance < 1.2f) parts.Add("hay xông sát vào quái");
            else if (stand > 0f) parts.Add("hay đứng yên cho bé tự cào");
            int red = (int)Math.Round(RedShare(h) * 100f);
            if (h.RedSeen >= 3f) parts.Add("né vùng đỏ khoảng " + red + "%");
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
