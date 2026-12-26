using System;
using System.Collections.Generic;
using PawAI.Core;

namespace PawAI.Pet
{
    /// <summary>Lứa mèo đang chờ người chơi chọn (nằm trong file lưu: tắt game giữa chừng, mở lại vẫn đúng 4 bé đó).</summary>
    public sealed class LitterData
    {
        public List<PetDna> Options = new List<PetDna>();

        /// <summary>Đã bấm "Xem 4 bé khác" mấy lần.</summary>
        public int Rerolls;
    }

    /// <summary>
    /// 4 mẫu mèo cho người chơi chọn lúc đầu game và mỗi lần nở trứng mới (Dat 26/12: "cho người chơi 4 option dna để chọn. Xem họ thích mẫu dna mèo nào").
    /// 4 bé luôn khác giống; mỗi giống bốc nhiều DNA rồi lấy bé KHÁC 3 bé kia nhất (đo trên màu lông, mặt, bụng, hoa văn, mắt thật sự hiện ra), nên nhìn là phân biệt được. Dáng tai cũng mỗi bé một kiểu.
    /// "Xem 4 bé khác": 2 giống chưa thấy ở lứa trước chắc chắn có mặt. C# thuần.
    /// </summary>
    public static class CatLitter
    {
        public const int Count = 4;

        /// <summary>Số lần "Xem 4 bé khác" (miễn phí).</summary>
        public const int MaxRerolls = 3;

        /// <summary>Mỗi giống bốc bấy nhiêu DNA rồi chọn 1.</summary>
        private const int Tries = 16;

        /// <summary>4 DNA mới. parent + trait: cả 4 mang nét thừa hưởng của bé cũ (trứng). before: lứa vừa xem (null = lứa đầu).</summary>
        public static List<PetDna> Roll(IRandom rng, int gen = 1, PetDna parent = null, InheritedTrait trait = default, IList<PetDna> before = null)
        {
            if (rng == null) throw new ArgumentNullException(nameof(rng));
            var picked = new List<PetDna>();
            var looks = new List<CoatLook>();
            List<int> order = Breeds(rng, before), byRange = new List<int>(order);
            byRange.Sort((a, b) => b.CompareTo(a));   // Mướp (giống 0) đủ dải màu nên chọn sau cùng: né được màu của 3 bé kia
            // 4 bé, 4 dáng tai (nhọn, tròn, cụp, xòe); trứng thừa hưởng đôi tai thì cả lứa giữ tai của bé cũ
            Dictionary<int, EarType> ears = parent == null || trait != InheritedTrait.Ears ? EarsFor(order, rng) : null;
            foreach (int breed in byRange)
            {
                PetDna best = null;
                CoatLook bestLook = null;
                float bestGap = -1f;
                for (int i = 0; i < Tries; i++)
                {
                    PetDna d = DnaGenerator.Random(rng, gen, Species.Cat, breed);
                    if (parent != null) EggFactory.CopyTrait(parent, d, trait);
                    if (ears != null) d.Ear = ears[breed];
                    CoatLook l = LookOf(d);
                    float gap = float.MaxValue;
                    for (int k = 0; k < picked.Count; k++) gap = Math.Min(gap, Difference(d, l, picked[k], looks[k]));
                    if (before != null)
                        foreach (PetDna b in before)   // cùng giống với lứa trước: cũng phải khác bé đó
                            if (b.Variant == breed) gap = Math.Min(gap, Difference(d, l, b, LookOf(b)) * 1.5f);
                    if (gap <= bestGap) continue;
                    best = d;
                    bestLook = l;
                    bestGap = gap;
                    if (picked.Count == 0 && before == null) break;   // bé đầu tiên: chưa có ai để so
                }
                picked.Add(best);
                looks.Add(bestLook);
            }
            var four = new List<PetDna>();
            foreach (int breed in order) four.Add(picked.Find(d => d.Variant == breed));
            return four;
        }

        /// <summary>4 trong 6 giống mèo, thứ tự ngẫu nhiên, không trùng; giống chưa có ở lứa trước đứng trong danh sách trước.</summary>
        private static List<int> Breeds(IRandom rng, IList<PetDna> before)
        {
            int n = SpeciesCatalog.Get(Species.Cat).Variants.Length;
            var all = new List<int>();
            for (int i = 0; i < n; i++) all.Add(i);
            Shuffle(all, rng);
            if (before != null)
            {
                var fresh = new List<int>();
                var seen = new List<int>();
                foreach (int b in all)
                {
                    bool was = false;
                    foreach (PetDna d in before) was |= d.Variant == b;
                    (was ? seen : fresh).Add(b);
                }
                fresh.AddRange(seen);
                all = fresh;
            }
            List<int> four = all.GetRange(0, Math.Min(Count, n));
            Shuffle(four, rng);   // giống mới không phải lúc nào cũng nằm ô đầu
            return four;
        }

        private static Dictionary<int, EarType> EarsFor(List<int> breeds, IRandom rng)
        {
            var kinds = new List<int> { (int)EarType.Pointed, (int)EarType.Round, (int)EarType.Folded, (int)EarType.Fin };
            Shuffle(kinds, rng);
            int lynx = breeds.IndexOf(5);   // Linh Miêu giống nào cũng có túm lông tai, không cụp được: nhận dáng xòe
            if (lynx >= 0)
            {
                int fin = kinds.IndexOf((int)EarType.Fin);
                (kinds[lynx], kinds[fin]) = (kinds[fin], kinds[lynx]);
            }
            var o = new Dictionary<int, EarType>();
            for (int i = 0; i < breeds.Count; i++) o[breeds[i]] = (EarType)kinds[i];
            return o;
        }

        private static void Shuffle(List<int> l, IRandom rng)
        {
            for (int i = l.Count - 1; i > 0; i--)
            {
                int k = rng.Next(i + 1);
                (l[i], l[k]) = (l[k], l[i]);
            }
        }

        private static CoatLook LookOf(PetDna d) => CoatLook.For(d, EvolutionStage.Baby, AdultForm.None, new PetStyle(PetStyleRules.CuteFloor(EvolutionStage.Baby), 0f));

        /// <summary>2 bé nhìn khác nhau cỡ nào (0 = như nhau; từ 0,5 là nhận ra ngay, đo bằng ảnh dựng của cặp sát nhau nhất trong 400 lứa): thân, mặt, bụng, hoa văn, mắt, tai.</summary>
        public static float Difference(PetDna a, PetDna b) => Difference(a, LookOf(a), b, LookOf(b));

        private static float Difference(PetDna a, CoatLook x, PetDna b, CoatLook y)
        {
            float s = 0.9f * Gap(BodyOf(x), BodyOf(y)) + 0.6f * Gap(FaceOf(x), FaceOf(y)) + 0.3f * Gap(BellyOf(x), BellyOf(y));
            s += 0.12f * Math.Abs(x.Stripes - y.Stripes) + 0.12f * Math.Abs(x.Spots - y.Spots) + 0.2f * Math.Abs(x.PatchAmtA - y.PatchAmtA) + 0.15f * Math.Abs(x.Mask - y.Mask);
            s += 0.25f * Gap(x.IrisL, y.IrisL);
            if (a.Ear != b.Ear) s += 0.06f;
            if (a.Tail != b.Tail) s += 0.03f;
            return s;
        }

        private static PetColor BodyOf(CoatLook l)
        {
            PetColor c = PetColor.Lerp(l.Fur, l.Mark, 0.3f * Math.Max(l.Stripes, l.Spots));
            c = PetColor.Lerp(c, l.PatchA, 0.4f * l.PatchAmtA);
            return PetColor.Lerp(c, l.PatchB, 0.35f * l.PatchAmtB);
        }

        private static PetColor FaceOf(CoatLook l) => PetColor.Lerp(BodyOf(l), l.Point, l.Mask);

        private static PetColor BellyOf(CoatLook l) => PetColor.Lerp(l.Fur, l.Light, l.LightAmt);

        /// <summary>Khoảng cách màu 0..~1,3: sáng tối và sắc màu tính riêng (mắt nhạy với cả hai).</summary>
        private static float Gap(PetColor a, PetColor b)
        {
            float la = FurPalette.Luma(a), lb = FurPalette.Luma(b), dl = la - lb;
            float dr = (a.R - la) - (b.R - lb), dg = (a.G - la) - (b.G - lb), db = (a.B - la) - (b.B - lb);
            return (float)Math.Sqrt(dl * dl + 1.6f * (dr * dr + dg * dg + db * db));
        }
    }

    /// <summary>Lời tả ngắn của 1 mẫu mèo trên màn chọn: chỉ nói thứ nhìn thấy được trên model.</summary>
    public static class CatWords
    {
        /// <summary>Tên giống gọn cho ô nhỏ ("Mèo Tam Thể" → "Tam Thể").</summary>
        public static string Short(PetDna d)
        {
            string n = SpeciesCatalog.NameOf(d);
            return n.StartsWith("Mèo ", StringComparison.Ordinal) ? n.Substring(4) : n;
        }

        /// <summary>"Lông vằn cam đất · mắt hổ phách · tai cụp".</summary>
        public static string Line(PetDna d) => Coat(d) + " · " + Eyes(d) + " · " + Ears(d);

        /// <summary>Màu lông lấy từ màu thật sự hiện trên model (biến thể có màu riêng thì nói theo giống).</summary>
        private static string Coat(PetDna d)
        {
            switch (d.Variant)
            {
                case 1: return d.FurSat <= 3 ? "Mảng kem và xám" : "Mảng cam và đen";
                case 2: return "Mặt và chân sẫm";
                case 3: return d.BellyTone == 3 || d.Face == 2 ? "Đen nhung, ngực trắng" : "Đen nhung";
                case 4: return "Trắng ánh " + Hue(d.FurHue);
                case 5: return "Lốm đốm, má xù";
                default:
                    string p = d.Pattern == FurPattern.Stripes ? "Vằn " : d.Pattern == FurPattern.Spots ? "Đốm " : "Lông ";
                    return p + Hue(d.FurHue) + (d.FurVal <= 3 ? " đậm" : "");
            }
        }

        private static string Eyes(PetDna d)
        {
            if (d.Variant == 2) return "mắt xanh biếc";
            if (d.Variant == 3) return "mắt vàng";
            if (d.Variant == 4 && d.PatternHue < 4) return "mắt 2 màu";
            return "mắt " + EyeNames[((d.EyeColor % EyeNames.Length) + EyeNames.Length) % EyeNames.Length];
        }

        /// <summary>Theo thứ tự CoatLook.EyeHex.</summary>
        private static readonly string[] EyeNames = { "xanh ngọc", "hổ phách", "xanh da trời", "nâu đồng", "xanh lá", "tím khói", "cam", "hồng đất", "xanh dương", "vàng", "xanh cốm", "nâu ô liu" };

        private static string Ears(PetDna d) => d.Variant == 5 ? "tai có túm lông" : d.Ear == EarType.Round ? "tai tròn" : d.Ear == EarType.Folded ? "tai cụp" : d.Ear == EarType.Fin ? "tai xòe" : "tai nhọn";

        /// <summary>Tên màu của gene FurHue, theo màu mốc gần nhất của FurPalette.</summary>
        public static string Hue(int hue)
        {
            int h = ((hue % 64) + 64) % 64;
            return h < 2 || h >= 61 ? "nâu đỏ" : h < 6 ? "cam" : h < 10 ? "vàng mật" : h < 14 ? "kem" : h < 19 ? "nâu cát" : h < 24 ? "rêu" : h < 30 ? "bạc hà"
                 : h < 36 ? "xanh cổ vịt" : h < 42 ? "xám lam" : h < 48 ? "tím khói" : h < 54 ? "tím hoa cà" : "hồng khói";
        }

        /// <summary>Nét thừa hưởng nói cho người chơi; null = gene chưa hiện trên model mèo (sừng) nên không nhắc.</summary>
        public static string Trait(InheritedTrait t)
        {
            switch (t)
            {
                case InheritedTrait.EyeShape: return "dáng mắt";
                case InheritedTrait.EyeColor: return "màu mắt";
                case InheritedTrait.FurColor: return "màu lông";
                case InheritedTrait.Pattern: return "hoa văn";
                case InheritedTrait.Ears: return "đôi tai";
                case InheritedTrait.Horns: return null;
                case InheritedTrait.Tail: return "cái đuôi";
                default: return "vóc dáng";
            }
        }
    }
}
