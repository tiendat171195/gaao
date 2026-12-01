using System;
using PawFit.Core;

namespace PawFit.Pet
{
    /// <summary>
    /// Sinh DNA ngẫu nhiên theo phân bố "dễ nhìn" (màu không quá chói / quá tối, tỉ lệ tập trung ở giữa).
    /// Phase 19: rồi chọn loài theo độ hiếm (Rồng ≈ 1%), biến thể trong loài, dung mạo theo loài (miệng, màu nhấn, mặt, cánh, cỡ).
    /// Gene Gen 1 bốc theo đúng thứ tự cũ; gene loài bốc bằng 1 bộ bốc riêng lấy mầm từ gene Gen 1 vừa bốc, KHÔNG ăn thêm số của rng
    /// (gene ẩn / mọi thứ bốc sau vẫn y như trước Phase 19).
    /// </summary>
    public static class DnaGenerator
    {
        /// <summary>species / variant: ép loài / biến thể (bảng DEV, bộ thú test); null = bốc theo độ hiếm.</summary>
        public static PetDna Random(IRandom rng, int gen = 1, Species? species = null, int? variant = null)
        {
            PetDna d = new PetDna
            {
                Gen = gen,
                EyeShape = (EyeShape)rng.Next(6),
                EyeColor = rng.Next(12),
                FurHue = rng.Next(64),
                FurSat = rng.Range(2, 7),                         // 2..6: tránh xám xịt / chói gắt
                FurVal = rng.Range(3, 8),                         // 3..7: tránh quá tối
                BellyTone = Weighted(rng, 10, 30, 35, 25),
                Pattern = (FurPattern)Weighted(rng, 45, 30, 25),  // trơn 45%, sọc 30%, đốm 25%
                PatternHue = rng.Next(8),
                Ear = (EarType)rng.Next(4),
                HornCount = Weighted(rng, 40, 25, 25, 10),        // 0 sừng 40% ... 3 sừng 10%
                Horn = (HornShape)rng.Next(3),
                Tail = (TailType)rng.Next(5),
                HeadSize = Triangle(rng, 16),
                Chubby = Triangle(rng, 16),
                LegLength = Triangle(rng, 16),
                PawsDark = Weighted(rng, 40, 25, 20, 15),
                EarTipDark = Weighted(rng, 35, 25, 25, 15),
            };
            var sub = new SeededRandom(Mix(d), 77UL);
            Species s = species ?? SpeciesCatalog.RollSpecies(sub);
            d.Species = (int)s;
            int vRolled = SpeciesCatalog.RollVariant(s, sub);
            int count = SpeciesCatalog.Get(s).Variants.Length;
            d.Variant = Math.Max(0, Math.Min(Math.Max(0, count - 1), variant ?? vRolled));
            d.Mouth = sub.Next(4);
            d.Accent = sub.Next(8);
            d.Face = Weighted(sub, 50, 18, 18, 14);        // không / mặt nạ / sọc trán / đốm má
            d.Wing = sub.Next(4);
            d.Size = Weighted(sub, 55, 20, 18, 7);         // vừa / nhỏ / to / rất to
            return d;
        }

        /// <summary>Băm chuỗi ổn định (FNV-1a; string.GetHashCode đổi theo mỗi lần chạy nên không dùng được cho việc cần lặp lại).</summary>
        public static ulong StableHash(string s)
        {
            ulong h = 14695981039346656037UL;
            if (s != null)
                foreach (char c in s)
                {
                    h ^= c;
                    h *= 1099511628211UL;
                }
            return h;
        }

        /// <summary>Mầm 64 bit từ gene Gen 1 (FNV-1a): DNA khác nhau ra loài khác nhau mà không ăn thêm số ngẫu nhiên.</summary>
        public static ulong Mix(PetDna d)
        {
            ulong h = 14695981039346656037UL;
            foreach (int v in new[] { d.Gen, (int)d.EyeShape, d.EyeColor, d.FurHue, d.FurSat, d.FurVal, d.BellyTone, (int)d.Pattern, d.PatternHue,
                                      (int)d.Ear, d.HornCount, (int)d.Horn, (int)d.Tail, d.HeadSize, d.Chubby, d.LegLength, d.PawsDark, d.EarTipDark })
            {
                h ^= (ulong)(uint)v;
                h *= 1099511628211UL;
            }
            return h;
        }

        public static HiddenGenes RandomHidden(IRandom rng)
        {
            return new HiddenGenes { Seed = rng.NextUInt(), Personality = (Personality)rng.Next(8) };
        }

        /// <summary>Chọn chỉ số theo trọng số (vd 40, 25, 25, 10).</summary>
        private static int Weighted(IRandom rng, params int[] weights)
        {
            int total = 0;
            foreach (int w in weights) total += w;
            int r = rng.Next(total);
            for (int i = 0; i < weights.Length; i++)
            {
                if (r < weights[i]) return i;
                r -= weights[i];
            }
            return weights.Length - 1;
        }

        /// <summary>Phân bố tam giác trong [0, n): giá trị giữa hay gặp hơn 2 đầu.</summary>
        private static int Triangle(IRandom rng, int n) => (rng.Next(n) + rng.Next(n)) / 2;
    }
}
