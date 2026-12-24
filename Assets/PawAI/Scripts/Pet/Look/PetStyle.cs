using System;

namespace PawAI.Pet
{
    /// <summary>
    /// Hai hướng hình ảnh của 1 bé (24/12/2026): Dễ thương (nuôi theo hướng chăm sóc) và Ngầu (nuôi theo hướng chiến đấu), mỗi hướng 0..1.
    /// Không loại trừ nhau: vừa chăm kỹ vừa đi săn nhiều thì có cả 2 (mắt to long lanh + kẻ mắt sắc, má phúng phính + vệt chiến binh).
    /// Chỉ đổi hình; DNA và chỉ số không đổi.
    /// </summary>
    public struct PetStyle
    {
        public float Cute, Cool;

        public PetStyle(float cute, float cool)
        {
            Cute = PetStyleRules.Clamp01(cute);
            Cool = PetStyleRules.Clamp01(cool);
        }

        public override string ToString() => PetStyleRules.NameOf(this) + " (dễ thương " + Cute.ToString("0.00") + " · ngầu " + Cool.ToString("0.00") + ")";
    }

    /// <summary>Luật tính phong cách từ cách nuôi (C# thuần).</summary>
    public static class PetStyleRules
    {
        /// <summary>Điểm Chăm sóc / điểm Sức mạnh + Tốc độ để đi được ~63% quãng đường (mỗi hướng tập tối đa 30 điểm 1 ngày: khoảng 3 ngày chăm).</summary>
        public const float CareScale = 80f, FightScale = 80f;

        /// <summary>Bé con nào cũng dễ thương sẵn; lớn lên thì phải do cách nuôi.</summary>
        public static float CuteFloor(EvolutionStage s) =>
            s == EvolutionStage.Baby ? 0.6f : s == EvolutionStage.Child ? 0.45f : s == EvolutionStage.Teen ? 0.25f : 0.1f;

        /// <summary>Mèo con chưa ngầu hẳn được dù tập nhiều.</summary>
        public static float CoolCap(EvolutionStage s) =>
            s == EvolutionStage.Baby ? 0.35f : s == EvolutionStage.Child ? 0.6f : s == EvolutionStage.Teen ? 0.85f : 1f;

        /// <summary>Bảng DEV: ép phong cách của bé mình để xem (null = tính theo cách nuôi). Không lưu.</summary>
        public static PetStyle? Force;

        /// <summary>Phong cách của bé: điểm Chăm sóc (nhân mức chăm 7 ngày) → dễ thương; điểm Sức mạnh + Tốc độ → ngầu.</summary>
        public static PetStyle Of(PetGrowth g)
        {
            if (Force.HasValue) return Force.Value;
            if (g == null) return new PetStyle(CuteFloor(EvolutionStage.Baby), 0f);
            float care = g.Training != null ? g.Training.Care : 0f;
            float fight = g.Training != null ? g.Training.Strength + g.Training.Speed : 0f;
            float score = EvolutionRules.CareScore(g) / 100f;
            float cute = Reach(care, CareScale) * (0.55f + 0.45f * Clamp01(score));
            return Mix(g.Stage, cute, Reach(fight, FightScale));
        }

        /// <summary>Chỉ biết giai đoạn (đối thủ trong đấu trường): vừa phải, hơi ngả về ngầu.</summary>
        public static PetStyle OfStage(EvolutionStage s) => Mix(s, 0.15f, 0.55f);

        private static PetStyle Mix(EvolutionStage s, float cute, float cool)
        {
            float floor = CuteFloor(s);
            return new PetStyle(floor + (1f - floor) * cute, CoolCap(s) * cool);
        }

        /// <summary>Tên gọi cho bảng DEV / thẻ thú.</summary>
        public static string NameOf(PetStyle s)
        {
            const float on = 0.5f;
            if (s.Cute >= on && s.Cool >= on) return "Vừa ngầu vừa dễ thương";
            if (s.Cool >= on) return "Ngầu";
            if (s.Cute >= on) return "Dễ thương";
            return s.Cool > s.Cute + 0.1f ? "Hơi ngầu" : s.Cute > s.Cool + 0.1f ? "Hơi dễ thương" : "Tự nhiên";
        }

        private static float Reach(float points, float scale) => points > 0f ? 1f - (float)Math.Exp(-points / scale) : 0f;

        public static float Clamp01(float v) => v < 0f || float.IsNaN(v) ? 0f : v > 1f ? 1f : v;
    }
}
