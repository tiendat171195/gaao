using System;
using System.Numerics;
using PawFit.Core;

namespace PawFit.Pet
{
    /// <summary>
    /// Đồ nghề chung cho các bộ dựng thân da liền (Phase 20): bảng màu (kiểu lông lúc bé → màu của dạng Loài × Hệ khi lớn), tỉ lệ theo DNA /
    /// giai đoạn / dáng chỉ số, hàm toán nhỏ, đặt mắt sát mặt da, chuỗi khối nối nhau (đuôi, cổ, thân rắn).
    /// </summary>
    public sealed class SculptCtx
    {
        public readonly PetDna Dna;
        public readonly SpeciesDef Def;
        public readonly SpeciesVariant Variant;
        public readonly SpeciesForm Form;
        public readonly EvolutionStage Stage;
        public readonly AdultForm Element;
        public readonly BodyShape Shape;
        public readonly SculptSpec Spec = new SculptSpec();

        /// <summary>1 = Baby … 0 = Adult: bé đầu to, chân ngắn, mắt to.</summary>
        public readonly float Young;

        /// <summary>Hệ số tỉ lệ từ gene + dáng chỉ số: đầu, bề ngang thân, chiều dài chân, độ dày chân, chiều dài đuôi, nét dữ (cơ bắp).</summary>
        public readonly float HeadK, BodyW, LegL, LegT, TailL, Fierce;

        /// <summary>Màu (RGB 0..1): lông chính, phụ (bụng / mõm), nhấn (hoa văn, móng), phát sáng, tối (chóp tai / chân), mắt.</summary>
        public Vector3 Main, Second, Accent, Glow, Dark, Iris;

        /// <summary>Mức "đã thành dạng hệ" 0..1 (Teen nghiêng dần, Adult = 1): nét của hệ (lửa, vây, giáp...) hiện theo mức này.</summary>
        public readonly float FormK;

        private static readonly string[] EyeHex =
            { "#3FA9F5", "#5CC48A", "#F2B544", "#B07A3E", "#7A6CF0", "#E85D75", "#4FD1C5", "#A3D65C", "#F08A3C", "#8E9AA6", "#C77DFF", "#FFD15C" };

        public SculptCtx(PetDna dna, EvolutionStage stage, AdultForm form, BodyShape shape)
        {
            Dna = dna ?? new PetDna();
            Def = SpeciesCatalog.Of(Dna);
            Variant = Def.Variant(Dna.Variant);
            Stage = stage;
            Element = stage >= EvolutionStage.Teen ? form : AdultForm.None;
            Form = SpeciesForms.Get(Def.Id, Element);
            Shape = shape;
            FormK = Form == null ? 0f : stage >= EvolutionStage.Adult ? 1f : 0.45f;
            Young = stage == EvolutionStage.Baby ? 1f : stage == EvolutionStage.Child ? 0.6f : stage == EvolutionStage.Teen ? 0.25f : 0f;
            Fierce = shape.Muscle * (1f - 0.75f * Young);
            HeadK = (0.92f + Dna.HeadSize / 15f * 0.16f) * (1f + 0.28f * Young);
            BodyW = (0.92f + Dna.Chubby / 15f * 0.16f) * (1f + shape.Bulk * 0.22f - shape.Slim * 0.14f + shape.Muscle * 0.05f) * (1f + 0.04f * Young);
            LegL = (0.9f + Dna.LegLength / 15f * 0.2f) * (1f + shape.Slim * 0.12f - shape.Bulk * 0.06f) * (1f - 0.24f * Young);
            LegT = 1f + shape.Bulk * 0.22f + shape.Muscle * 0.18f - shape.Slim * 0.12f;
            TailL = (1f + shape.Slim * 0.18f) * (1f - 0.18f * Young);
            Spec.Name = Form != null && stage >= EvolutionStage.Adult ? Form.Name : Variant?.Name ?? Def.Name;
            Spec.Scale = Def.Size * BlueprintBuilder.SizeScale(Dna.Size) * BlueprintBuilder.StageScale(stage);
            Palette();
        }

        private void Palette()
        {
            string main = Variant?.Main;
            if (string.IsNullOrEmpty(main))
            {
                string[] pal = Def.Palette;
                main = pal.Length > 0 ? pal[Dna.FurHue % pal.Length] : "#C8A27A";
            }
            Vector3 m = C(main) * (0.94f + Dna.FurVal / 7f * 0.12f);
            Vector3 s = Variant?.Second != null ? C(Variant.Second) : Vector3.Lerp(m, Vector3.One, 0.6f + Dna.BellyTone * 0.08f);
            Vector3 a = Variant?.Accent != null ? C(Variant.Accent) : Vector3.Lerp(m, new Vector3(0.12f, 0.09f, 0.08f), 0.55f);
            Vector3 g = new Vector3(1f, 0.85f, 0.5f);
            Iris = C(EyeHex[Dna.EyeColor % EyeHex.Length]);
            if (Form != null)
            {
                float k = FormK;
                m = Vector3.Lerp(m, C(Form.Main), k * 0.88f);
                s = Vector3.Lerp(s, C(Form.Second), k * 0.9f);
                a = Vector3.Lerp(a, C(Form.Accent), k);
                g = C(Form.Glow);
                Vector3 formIris = Element == AdultForm.Fire ? C("#FFB238") : Element == AdultForm.Water ? C("#4FD1E8") : Element == AdultForm.Light ? C("#FFD86B")
                                 : Element == AdultForm.Steel ? C("#8FE3FF") : C("#C38BFF");
                Iris = Vector3.Lerp(Iris, formIris, k * 0.85f);
            }
            Main = Clamp(m);
            Second = Clamp(s);
            Accent = Clamp(a);
            Glow = g;
            Dark = Vector3.Lerp(Main, new Vector3(0.1f, 0.08f, 0.08f), 0.55f);
        }

        public bool Has(VariantFeature f) => Variant != null && Variant.Has(f);

        public bool Is(AdultForm e) => Element == e && FormK > 0f;

        // ---------------------------------------------------------------- toán nhỏ

        public static Vector3 C(string hex)
        {
            PetColor c = PetColor.Hex(hex);
            return new Vector3(c.R, c.G, c.B);
        }

        public static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);

        public static Vector3 Clamp(Vector3 v) => Vector3.Clamp(v, Vector3.Zero, Vector3.One);

        public static float Smooth(float a, float b, float x)
        {
            float t = (x - a) / (b - a);
            t = t < 0f ? 0f : t > 1f ? 1f : t;
            return t * t * (3f - 2f * t);
        }

        public static float Lerp(float a, float b, float t) => a + (b - a) * t;

        /// <summary>Xoay quanh trục (độ).</summary>
        public static Quaternion Rot(Vector3 axis, float deg) => Quaternion.CreateFromAxisAngle(Vector3.Normalize(axis), deg * (float)Math.PI / 180f);

        // ---------------------------------------------------------------- dựng chung

        public int Bone(string name, string parent, Vector3 pos) => Spec.AddBone(name, parent, pos);

        public Vector3 BonePos(string name)
        {
            int i = Spec.BoneIndex(name);
            return i >= 0 ? Spec.Bones[i].Pos : Vector3.Zero;
        }

        /// <summary>Chuỗi nón nối các điểm (đuôi, cổ, thân rắn): đoạn i thuộc xương bones[i], bán kính nội suy r[i] → r[i+1], tên "&lt;xương&gt;_seg".</summary>
        public void Chain(string[] bones, Vector3[] pts, float[] r, int region, float blend)
        {
            for (int i = 0; i + 1 < pts.Length; i++)
            {
                string bone = bones[Math.Min(i, bones.Length - 1)];
                Blob b = Spec.Cone(bone, region, pts[i], pts[i + 1], r[i], r[i + 1], blend);
                if (i < bones.Length) b.Name = bone + "_seg";
            }
        }

        /// <summary>
        /// Đặt 1 mắt: tìm điểm mặt da theo hướng `dir` từ tâm đầu, lún vào `embed` bán kính (mắt nằm trong hốc nông, không lồi như hạt cườm).
        /// </summary>
        public SculptEye Eye(string headBone, Vector3 headCenter, Vector3 dir, float radius, float embed, int side, float pupilX, float pupilY, float glow = 0f)
        {
            dir = Vector3.Normalize(dir);
            Vector3 surf = Sculptor.SurfacePoint(Spec, headCenter, dir, 1f);
            Vector3 center = surf - dir * (radius * embed);
            var e = new SculptEye
            {
                Bone = Spec.BoneIndex(headBone), Center = center, Forward = dir, Radius = radius, Side = side, PupilX = pupilX, PupilY = pupilY, Glow = glow,
                Iris = new PetColor(Iris.X, Iris.Y, Iris.Z),
            };
            Spec.Eyes.Add(e);
            return e;
        }

        /// <summary>Nhiễu tiện dùng cho hoa văn (0..1), mỗi bé 1 khác nhờ seed từ DNA.</summary>
        public float N(Vector3 p, float freq, int octaves = 2) => Noise.Fbm(p * freq + new Vector3(Dna.FurHue * 1.7f, Dna.PatternHue * 2.3f, Dna.EyeColor * 0.9f), octaves);

        /// <summary>Lông thường: màu + bóng nhẹ + lông tơ ở viền.</summary>
        public static Surf Fur(Vector3 c, float fuzz = 1f) => new Surf(c, 0.1f, fuzz);

        public static Surf Skin(Vector3 c, float gloss = 0.35f) => new Surf(c, gloss, 0.15f);

        public static Surf Horn(Vector3 c) => new Surf(c, 0.55f, 0f);

        public static Surf Metal(Vector3 c) => new Surf(c, 0.75f, 0f, 0.85f);

        public static Surf Lit(Vector3 c, float glow) => new Surf(c, 0.3f, 0.2f, 0f, glow);
    }
}
