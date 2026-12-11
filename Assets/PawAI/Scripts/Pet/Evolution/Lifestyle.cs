using System;

namespace PawAI.Pet
{
    /// <summary>Việc nuôi làm đổi dáng thân (Phase 22): ăn, vận động (chơi nhảy, đi dạo, chạy), tập luyện (sân tập, đi săn).</summary>
    public enum LifeActivity { Food = 0, Move = 1, Train = 2 }

    /// <summary>
    /// Nhật ký cách nuôi của 1 con (lưu cùng PetGrowth). Food / Move / Train = mức gần đây (giảm một nửa sau mỗi
    /// <see cref="LifestyleRules.HalfLifeDays"/> ngày, nên dáng thân theo cách nuôi mấy ngày nay); Total = tổng cả đời (chỉ tăng, quyết định cỡ thân).
    /// Đơn vị: 1 bữa ăn = 1, 1 lượt chơi = 1, 100 m đi dạo / chạy = 1, 1 buổi tập / đi săn = 1.
    /// </summary>
    public sealed class Lifestyle
    {
        public float Food, Move, Train;
        public float Total;

        public float Get(LifeActivity a) => a == LifeActivity.Food ? Food : a == LifeActivity.Move ? Move : Train;
    }

    /// <summary>Dáng thân do cách nuôi: Fat 0..1 (ăn nhiều, ít vận động), Fit 0..1 (tập nhiều, săn chắc), Size = hệ số cỡ (lớn dần theo tổng việc nuôi).</summary>
    public struct BodyLook
    {
        public float Fat, Fit, Size;

        public static BodyLook Default => new BodyLook { Size = 1f };

        public override string ToString() => "mập " + Fat.ToString("0.00") + " · săn chắc " + Fit.ToString("0.00") + " · cỡ ×" + Size.ToString("0.00");
    }

    /// <summary>
    /// Luật dáng thân theo cách nuôi (C# thuần). DNA cố định (màu lông, màu mắt, cỡ đầu, độ dài xương) không đổi;
    /// chỉ độ mập, độ săn chắc và cỡ thân đổi theo việc ăn uống, chơi, đi dạo, tập luyện.
    /// </summary>
    public static class LifestyleRules
    {
        /// <summary>Mức gần đây giảm một nửa sau bấy nhiêu ngày.</summary>
        public const double HalfLifeDays = 3.0;

        /// <summary>Mập: bữa ăn trừ vận động (Move nhân hệ số, Train nhân hệ số), trừ ngưỡng, chia thang.</summary>
        public const float FatMove = 0.6f, FatTrain = 1f, FatFree = 8f, FatRange = 10f;

        /// <summary>Săn chắc: buổi tập + một phần vận động, trừ ngưỡng, chia thang.</summary>
        public const float FitMove = 0.3f, FitFree = 3f, FitRange = 8f;

        /// <summary>Cỡ thân: từ SizeMin (mới nở, chưa nuôi gì) tới SizeMin + SizeGain, nhanh dần rồi chậm lại theo tổng việc nuôi.</summary>
        public const float SizeMin = 0.9f, SizeGain = 0.25f, SizeScale = 250f;

        public static void Add(Lifestyle l, LifeActivity a, float units)
        {
            if (l == null || !(units > 0f) || float.IsInfinity(units)) return;
            switch (a)
            {
                case LifeActivity.Food: l.Food += units; break;
                case LifeActivity.Move: l.Move += units; break;
                default: l.Train += units; break;
            }
            l.Total += units;
        }

        /// <summary>Thời gian trôi: mức gần đây giảm dần (tổng cả đời giữ nguyên).</summary>
        public static void Decay(Lifestyle l, double hours)
        {
            if (l == null || !(hours > 0)) return;
            float k = (float)Math.Pow(0.5, hours / 24.0 / HalfLifeDays);
            l.Food *= k;
            l.Move *= k;
            l.Train *= k;
        }

        public static BodyLook Body(Lifestyle l)
        {
            if (l == null) return BodyLook.Default;
            float fat = Clamp01((l.Food - FatMove * l.Move - FatTrain * l.Train - FatFree) / FatRange);
            float fit = Clamp01((l.Train + FitMove * l.Move - FitFree) / FitRange);
            float size = SizeMin + SizeGain * (1f - (float)Math.Exp(-Math.Max(0f, l.Total) / SizeScale));
            return new BodyLook { Fat = fat, Fit = fit, Size = size };
        }

        private static float Clamp01(float v) => v < 0f || float.IsNaN(v) ? 0f : v > 1f ? 1f : v;
    }
}
