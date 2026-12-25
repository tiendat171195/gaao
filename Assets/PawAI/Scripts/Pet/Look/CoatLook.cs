using System;

namespace PawAI.Pet
{
    /// <summary>
    /// Bộ lông + mắt của 1 bé trên model 3D, tính từ DNA (cố định cả đời) + hệ + phong cách (<see cref="PetStyle"/>). C# thuần: chỉ là số,
    /// ModelDress đưa vào shader PawAI/ModelSkin (cùng 2 ảnh vùng nướng sẵn của model: Tools/Blender/coat_masks.py).
    /// Mọi gene hình dạng của mèo đều hiện ở đây hoặc ở <see cref="MorphLook"/>: màu lông (3 gene), hoa văn + độ lệch màu hoa văn, bụng sáng, chân sẫm,
    /// chóp tai sẫm, mặt, màu nhấn, màu mắt, dáng mắt, biến thể (Mướp, Tam Thể, Xiêm, Mun, Tuyết, Linh Miêu).
    /// </summary>
    public sealed class CoatLook
    {
        // ---- màu (sRGB)
        public PetColor Fur, Light, Mark, Point, PatchA, PatchB, IrisL, IrisR, Blush, WarPaint, Nose;

        // ---- độ mạnh 0..1: vùng sáng, vằn, đốm, mặt nạ, bàn chân, chóp tai, đuôi, vệt trắng giữa mặt, mảng tam thể
        public float LightAmt, Stripes, Spots, Mask, Paws, Ears, Tail, Blaze, PatchAmtA, PatchAmtB;

        /// <summary>Mầm mảng tam thể (mỗi bé 1 kiểu) + cỡ mảng.</summary>
        public float PatchSeed, PatchScale = 1.9f;

        // ---- phong cách
        public float BlushAmt, PaintAmt, Depth = 1f, Fuzz = 0.8f;

        // ---- mắt: mí trên / dưới (1 = tròn như model gốc), nghiêng (khoé ngoài hất lên), mày cau, đồng tử (0,1 khe hẹp … 0,8 tròn to), cỡ mống mắt, kẻ mắt, đốm sáng, tự sáng
        public float EyeTop = 1f, EyeBottom = 1f, EyeTilt, EyeBrow, Pupil = 0.5f, Iris = 1f, Liner = 0.06f, Catchlight = 1f, EyeGlow;

        /// <summary>Cỡ khe mắt so với chuẩn của mèo thật (<see cref="CoatProps.EyeWidth"/>).</summary>
        public float EyeSize = 1f;

        /// <summary>Nửa bề ngang mũi so với khoảng cách 2 mắt.</summary>
        public float NoseSize = 0.13f;

        /// <summary>12 màu mắt của gene EyeColor: màu mắt mèo có thật (đồng, hổ phách, vàng, lục, lam), 2 màu hiếm ngả tím và ngả hồng.</summary>
        public static readonly string[] EyeHex =
        {
            "#63B3B0", "#D9A03A", "#74A9DA", "#9A6430", "#74B565", "#8F8BD6", "#DC7A2A", "#C97766", "#4678C4", "#DDBE45", "#A2C48C", "#A98C4A",
        };

        private static readonly string[] SiameseEyes = { "#6FB2E4", "#4F8ED6", "#8AC4E2", "#7C9FE0" };
        private static readonly string[] GoldEyes = { "#E8B53A", "#DE9630", "#E0C24A", "#BCC552" };

        public static CoatLook For(PetDna dna, EvolutionStage stage, AdultForm form, PetStyle style)
        {
            dna = dna ?? new PetDna();
            var l = new CoatLook();
            SpeciesVariant v = SpeciesCatalog.VariantOf(dna);
            VariantFeature f = v?.Features ?? VariantFeature.None;
            bool cat = (Species)dna.Species == Species.Cat;

            // ---- màu nền
            PetColor gene = FurPalette.Of(dna.FurHue, dna.FurSat, dna.FurVal);
            PetColor fur = cat && string.IsNullOrEmpty(v?.Main) ? gene : PetColor.Hex(BlueprintMain(dna, v));
            l.Light = PetColor.Lerp(fur, PetColor.Hex("#FFF8EE"), 0.72f + dna.BellyTone * 0.06f);
            l.Mark = Darker(fur, 0.42f + dna.PatternHue * 0.02f, dna.PatternHue);
            l.Point = Darker(fur, 0.62f, dna.PatternHue);
            l.LightAmt = new[] { 0f, 0.42f, 0.66f, 0.86f }[Idx(dna.BellyTone, 4)];
            l.Paws = new[] { 0f, 0.45f, 0.75f, 1f }[Idx(dna.PawsDark, 4)];
            l.Ears = new[] { 0f, 0.5f, 0.8f, 1f }[Idx(dna.EarTipDark, 4)];
            l.Tail = 0.55f * l.Ears + 0.25f * l.Paws;
            if (dna.PawsDark == 0 && dna.BellyTone == 3) l.LightAmt = 0.97f;   // bụng trắng nhất + chân không sẫm: đi tất trắng

            // ---- hoa văn: trơn thì vẫn có vằn mờ (lông mèo thật), nên không bé nào trơn như tượng
            if (dna.Pattern == FurPattern.Stripes) l.Stripes = 0.9f;
            else if (dna.Pattern == FurPattern.Spots) l.Spots = 0.95f;
            else l.Stripes = 0.22f;

            // ---- mặt
            if (dna.Face == 1) l.Mask = 0.72f;
            else if (dna.Face == 2) l.Blaze = 1f;
            else if (dna.Face == 3) l.BlushAmt = 0.45f;   // đốm má

            // ---- biến thể mèo
            uint seed = (uint)(DnaGenerator.Mix(dna) >> 13);
            l.PatchSeed = seed % 1000 / 25f;
            l.PatchScale = 1.6f + seed / 1000 % 100 / 100f * 0.8f;
            if (cat && Has(f, VariantFeature.Calico))
            {
                bool dilute = dna.FurSat <= 3;   // tam thể nhạt: kem + xám lam thay cho cam + đen
                PetColor warm = FurPalette.Of(dna.FurHue % 13, Math.Max(3, dna.FurSat), 6);
                l.PatchA = dilute ? PetColor.Lerp(warm, PetColor.Hex("#F0D3A8"), 0.45f) : warm;
                l.PatchB = dilute ? PetColor.Hex("#7F8796") : PetColor.Hex("#2E282B");
                l.PatchAmtA = 0.62f + dna.PatternHue * 0.03f;
                l.PatchAmtB = 0.42f + dna.BellyTone * 0.07f;
                l.LightAmt = Math.Max(0.55f, l.LightAmt * 0.8f);
                l.Stripes *= 0.25f;
                l.Spots = 0f;
                l.Mark = PetColor.Hex("#8A6A55");
                l.Point = l.PatchB;
                l.Paws = 0f;
                l.Mask = 0f;
            }
            else if (cat && Has(f, VariantFeature.Points))
            {
                // Xiêm: thân kem, chóp theo gene màu lông (nâu hạt dẻ, lam, tím, hồng quế...)
                PetColor tip = FurPalette.Of(dna.FurHue, Math.Max(2, dna.FurSat), 2);
                fur = PetColor.Lerp(fur, tip, 0.06f + (7 - dna.FurVal) * 0.018f);
                l.Point = tip;
                l.Mark = PetColor.Lerp(fur, tip, 0.45f);
                l.Mask = 0.92f;
                l.Paws = 0.95f;
                l.Ears = 1f;
                l.Tail = 1f;
                l.Blaze = 0f;
                l.Stripes *= 0.35f;
                l.Spots *= 0.4f;
                l.LightAmt = Math.Min(0.5f, l.LightAmt);
            }
            else if (cat && dna.Variant == 3)
            {
                // Mun: đen nhung ngả theo gene màu; vằn / đốm chìm chỉ thấy khi nắng xiên
                fur = PetColor.Lerp(fur, gene, 0.14f);
                l.Mark = fur.Scale(0.55f);
                l.Point = fur.Scale(0.6f);
                bool tuxedo = dna.BellyTone == 3 || dna.Face == 2;   // bụng trắng nhất / vệt trắng giữa mặt = mèo "tuxedo"
                l.Light = tuxedo ? PetColor.Lerp(fur, PetColor.White, 0.92f) : PetColor.Lerp(fur, gene, 0.25f);
                l.Mask = 0f;
                l.Depth = 1.25f;
            }
            else if (cat && Has(f, VariantFeature.WhiteCoat))
            {
                // Tuyết: trắng thật nhưng có ánh màu + chóp phớt, không phải trắng trơn
                PetColor tint = FurPalette.Of(dna.FurHue, Math.Max(4, dna.FurSat), Math.Max(5, dna.FurVal));   // ánh màu phải đủ tươi mới nhận ra trên nền trắng
                fur = PetColor.Lerp(fur, tint, 0.12f);
                l.Mark = PetColor.Lerp(fur, tint, 0.4f);
                l.Point = PetColor.Lerp(fur, tint, 0.7f);
                l.Light = PetColor.White;
                l.Stripes *= 0.8f;
                l.Ears = Math.Max(0.65f, l.Ears);
                l.Tail = Math.Max(0.7f, l.Tail);
                l.Depth = 1.2f;
            }
            else if (cat && Has(f, VariantFeature.Mane))
            {
                // Linh Miêu: lông rừng lốm đốm, bờm má sáng, chóp tai đen
                fur = PetColor.Lerp(fur, gene, 0.3f);
                l.Mark = Darker(fur, 0.6f, dna.PatternHue);
                l.Point = PetColor.Hex("#2A211E");
                l.Spots = 1f;
                l.Stripes = 0.45f;
                l.Ears = 1f;
                l.Tail = 0.75f;
                l.LightAmt = Math.Max(0.72f, l.LightAmt);
            }
            l.Fur = fur;

            // ---- mắt
            string iris = EyeHex[Idx(dna.EyeColor, EyeHex.Length)];
            if (cat && Has(f, VariantFeature.Points)) iris = SiameseEyes[dna.EyeColor % SiameseEyes.Length];
            else if (cat && dna.Variant == 3) iris = GoldEyes[dna.EyeColor % GoldEyes.Length];
            l.IrisL = l.IrisR = PetColor.Hex(iris);
            if (cat && Has(f, VariantFeature.WhiteCoat) && dna.PatternHue < 4)   // Tuyết: có bé 2 mắt 2 màu
            {
                l.IrisL = PetColor.Hex("#4FA8F0");
                if (dna.EyeColor == 2 || dna.EyeColor == 8 || dna.EyeColor == 0) l.IrisR = PetColor.Hex("#F2B030");
            }
            EyeShapeOf(dna.EyeShape, l);
            // mèo con: khe mắt tròn hơn, khoé ngoài chưa xếch, con ngươi to — không làm mắt rộng thêm
            float young = stage == EvolutionStage.Baby ? 1f : stage == EvolutionStage.Child ? 0.75f : stage == EvolutionStage.Teen ? 0.3f : 0f;
            l.EyeTop *= 1f + 0.1f * young;
            l.EyeBottom *= 1f + 0.07f * young;
            l.EyeTilt -= 0.07f * young;
            l.EyeBrow *= 1f - 0.7f * young;
            l.Pupil += (0.62f - l.Pupil) * 0.4f * young;

            // ---- mũi: hồng, gạch, hồng tím, nâu (gene miệng); mèo sẫm / chóp sẫm thì mũi sẫm theo
            PetColor nose = PetColor.Hex(new[] { "#E58C88", "#C9685A", "#D98FA6", "#8A5548" }[Idx(dna.Mouth, 4)]);
            float dark = Math.Max(Smooth(0.42f, 0.2f, FurPalette.Luma(l.Fur)), l.Mask * Smooth(0.6f, 0.3f, FurPalette.Luma(l.Point)));
            l.Nose = PetColor.Lerp(nose, PetColor.Hex("#2A2124"), 0.8f * dark);

            // ---- hệ (Adult 30%, Ultimate 40%): lông ngả về màu hệ, hoa văn ngả nhiều hơn chút để ăn với sừng / vây / giáp
            float mix = ModelCatalog.ElementFurMix(stage, form);
            if (mix > 0f)
            {
                PetColor e = PetColor.Hex(BlueprintBuilder.GlowOf(form, "#FFFFFF"));
                l.Fur = PetColor.Lerp(l.Fur, e, mix * 0.75f);
                l.Mark = PetColor.Lerp(l.Mark, form == AdultForm.Shadow ? PetColor.Hex("#2A1838") : e.Scale(0.6f), mix * 0.8f);
                l.PatchA = PetColor.Lerp(l.PatchA, e, mix * 0.5f);
                l.Light = PetColor.Lerp(l.Light, e, mix * 0.2f);
                if (form == AdultForm.Shadow) l.EyeGlow = stage == EvolutionStage.Ultimate ? 0.9f : 0.5f;
            }

            ApplyStyle(l, dna, form, stage, style);
            return l;
        }

        /// <summary>Màu dễ nhận nhất của bé (đốm trứng, thẻ thú): nền trắng / kem thì lấy màu chóp hoặc mảng cam thay cho màu nền.</summary>
        public PetColor Signature => PatchAmtA > 0f ? PatchA : FurPalette.Luma(Fur) > 0.78f ? Point : Fur;

        /// <summary>6 dáng mắt của gene EyeShape.</summary>
        private static void EyeShapeOf(EyeShape s, CoatLook l)
        {
            switch (s)
            {
                case EyeShape.Round: l.EyeTop = 1.06f; l.EyeBottom = 1.04f; l.Pupil = 0.5f; break;
                case EyeShape.Almond: l.EyeTop = 0.92f; l.EyeBottom = 0.9f; l.EyeTilt = 0.05f; l.Pupil = 0.36f; break;
                case EyeShape.Cat: l.EyeTop = 0.98f; l.EyeBottom = 0.92f; l.EyeTilt = 0.14f; l.Pupil = 0.24f; l.Liner = 0.075f; break;
                case EyeShape.Sleepy: l.EyeTop = 0.6f; l.EyeBottom = 0.98f; l.EyeTilt = -0.02f; l.Pupil = 0.42f; break;
                case EyeShape.Puppy: l.EyeTop = 1.06f; l.EyeBottom = 1.02f; l.EyeTilt = -0.09f; l.Pupil = 0.6f; break;
                default: l.EyeTop = 0.82f; l.EyeBottom = 0.8f; l.EyeTilt = 0.19f; l.EyeBrow = 0.22f; l.Pupil = 0.18f; l.Liner = 0.08f; break;
            }
        }

        private static void ApplyStyle(CoatLook l, PetDna dna, AdultForm form, EvolutionStage stage, PetStyle st)
        {
            float cute = st.Cute, cool = st.Cool;

            // mắt: dễ thương = mở to, đồng tử + đốm sáng to; ngầu = mày cau, đồng tử khe, kẻ mắt dày, mống mắt sáng
            l.EyeTop *= 1f + 0.08f * cute - 0.06f * cool;
            l.EyeBottom *= 1f + 0.06f * cute - 0.1f * cool;
            l.EyeBrow = Math.Min(0.75f, l.EyeBrow + 0.55f * Smooth(0.15f, 0.95f, cool) * (1f - 0.35f * cute));
            l.EyeTilt += 0.08f * cool - 0.03f * cute;
            l.Pupil = Clamp(l.Pupil * (1f + 0.45f * cute - 0.5f * cool), 0.1f, 0.78f);
            l.EyeSize *= 1f + 0.1f * cute - 0.02f * cool;
            l.Iris *= 1f + 0.1f * cute;
            l.Liner += 0.045f * cool;
            l.Catchlight = 0.95f + 0.25f * cute - 0.1f * cool;
            l.EyeGlow += 0.45f * cool;

            // mặt: má hồng / vệt chiến binh màu hệ (chưa có hệ thì màu nhấn DNA)
            l.Blush = PetColor.Hex("#FF7F7A");
            l.BlushAmt = Clamp(l.BlushAmt + 0.55f * Smooth(0.35f, 1f, cute) * (1f - 0.6f * cool), 0f, 0.9f);
            PetColor accent = PetColor.Hex(SpeciesCatalog.AccentColors[Idx(dna.Accent, SpeciesCatalog.AccentColors.Length)]);
            l.WarPaint = stage >= EvolutionStage.Adult && form != AdultForm.None ? PetColor.Hex(BlueprintBuilder.GlowOf(form, "#FFFFFF")) : accent;
            if (Math.Abs(FurPalette.Luma(l.WarPaint) - FurPalette.Luma(l.Fur)) < 0.14f) l.WarPaint = FurPalette.Luma(l.Fur) > 0.5f ? l.WarPaint.Scale(0.45f) : PetColor.Lerp(l.WarPaint, PetColor.White, 0.55f);
            l.PaintAmt = 0.92f * Smooth(0.45f, 0.75f, cool);

            // lông: ngầu = tương phản, hoa văn đậm; dễ thương = tơ mềm, viền sáng
            l.Depth *= 1f + 0.3f * cool - 0.12f * cute;
            l.Fuzz = 0.75f + 0.45f * cute - 0.25f * cool;
            l.Mark = l.Mark.Scale(1f - 0.18f * cool);
            if (l.Stripes > 0f) l.Stripes = Clamp(l.Stripes + 0.12f * cool, 0f, 1f);
        }

        // ------------------------------------------------------------------

        /// <summary>Màu nền của biến thể (có màu riêng) hoặc của loài khác Mèo (bảng màu loài, như bản vẽ).</summary>
        private static string BlueprintMain(PetDna dna, SpeciesVariant v) =>
            !string.IsNullOrEmpty(v?.Main) ? v.Main : BlueprintBuilder.For(dna, EvolutionStage.Teen, AdultForm.None).Color(ColorSlot.Main);

        /// <summary>Màu hoa văn: đậm hơn lông `k`, ngả ấm (gene thấp) hay lạnh (gene cao).</summary>
        private static PetColor Darker(PetColor c, float k, int patternHue)
        {
            PetColor deep = PetColor.Lerp(PetColor.Hex("#4A1E12"), PetColor.Hex("#1E1E3A"), Idx(patternHue, 8) / 7f);
            return PetColor.Lerp(FurPalette.Saturate(c, 1.2f), deep, k);
        }

        private static bool Has(VariantFeature all, VariantFeature f) => (all & f) != 0;
        private static int Idx(int v, int n) => ((v % n) + n) % n;
        private static float Clamp(float v, float a, float b) => v < a ? a : v > b ? b : v;

        private static float Smooth(float a, float b, float v)
        {
            float t = Clamp((v - a) / (b - a), 0f, 1f);
            return t * t * (3f - 2f * t);
        }
    }
}
