using System;
using System.Collections.Generic;
using System.Globalization;
using System.Numerics;
using PawFit.Core;

namespace PawFit.Pet
{
    /// <summary>
    /// Tên xương chuẩn (Phase 19). Model thú nào (dựng bằng code, FBX mẫu, hay model đẹp làm bằng tool gen 3D sau này) chỉ cần có
    /// các Transform / xương ĐÚNG TÊN này là game tự chạy mọi chuyển động (đi, bay, trườn, cào, mổ, đập cánh, quất đuôi, giáp bám người...).
    /// Quy ước: đơn vị mét, +Y hướng lên, +Z hướng mặt thú nhìn, gốc "root" đặt trên mặt đất dưới giữa thân.
    /// </summary>
    public static class SpeciesBones
    {
        public const string Root = "root";
        public const string Body = "body";          // thân sau / hông (thú 4 chân), giữa thân (chim, rắn)
        public const string Chest = "chest";        // ngực / vai
        public const string Neck = "neck";
        public const string Head = "head";          // đầu 2 / 3: head_2, head_3 (cổ neck_2, neck_3)
        public const string Jaw = "jaw";            // hàm dưới / mỏ dưới: xoay quanh X để há miệng
        public const string EarL = "ear_l", EarR = "ear_r";
        public const string EyeL = "eye_l", EyeR = "eye_r";
        public const string LegFL = "leg_fl", LegFR = "leg_fr", LegBL = "leg_bl", LegBR = "leg_br";   // + "_lower", "_foot"
        public const string LegL = "leg_l", LegR = "leg_r";                                          // chim: 2 chân
        public const string WingL = "wing_l", WingR = "wing_r";                                       // + "_tip"
        public const string Tail = "tail";          // tail_0, tail_1, ... (gốc đuôi -> chóp đuôi)
        public const string Spine = "spine";        // rắn: spine_1, spine_2, ... (sau "body", về phía đuôi)
        public const string Shell = "shell";        // rùa: mai

        // Điểm gắn hiệu ứng / giáp (Transform rỗng)
        public const string SocketMouth = "socket_mouth";
        public const string SocketHeadTop = "socket_head_top";
        public const string SocketBack = "socket_back";
        public const string SocketChest = "socket_chest";
        public const string SocketBelly = "socket_belly";
        public const string SocketTailTip = "socket_tail_tip";

        public static string Lower(string leg) => leg + "_lower";
        public static string Foot(string leg) => leg + "_foot";
        public static string Tip(string wing) => wing + "_tip";
        public static string TailN(int i) => Tail + "_" + i;
        public static string SpineN(int i) => Spine + "_" + i;
        public static string HeadN(int n) => n <= 1 ? Head : Head + "_" + n;
        public static string NeckN(int n) => n <= 1 ? Neck : Neck + "_" + n;
        public static string JawN(int n) => n <= 1 ? Jaw : Jaw + "_" + n;

        /// <summary>Xương BẮT BUỘC của từng dáng thân (model ngoài thiếu xương nào thì chuyển động đó không chạy).</summary>
        public static string[] Required(BodyPlan plan)
        {
            switch (plan)
            {
                case BodyPlan.GroundBird:
                case BodyPlan.Flyer:
                    return new[] { Root, Body, Chest, Neck, Head, Jaw, WingL, Tip(WingL), WingR, Tip(WingR), LegL, Lower(LegL), Foot(LegL), LegR, Lower(LegR), Foot(LegR),
                                   TailN(0), SocketMouth, SocketHeadTop, SocketBack, SocketChest };
                case BodyPlan.Serpent:
                    return new[] { Root, Body, SpineN(1), SpineN(2), SpineN(3), SpineN(4), SpineN(5), SpineN(6), Neck, Head, Jaw, SocketMouth, SocketHeadTop, SocketBack, SocketTailTip };
                case BodyPlan.Shelled:
                    return new[] { Root, Body, Shell, Chest, Neck, Head, Jaw, LegFL, LegFR, LegBL, LegBR, TailN(0), SocketMouth, SocketHeadTop, SocketBack };
                case BodyPlan.Dragon:
                    return new[] { Root, Body, Chest, Neck, Head, Jaw, EarL, EarR, LegFL, Lower(LegFL), Foot(LegFL), LegFR, Lower(LegFR), Foot(LegFR),
                                   LegBL, Lower(LegBL), Foot(LegBL), LegBR, Lower(LegBR), Foot(LegBR), WingL, Tip(WingL), WingR, Tip(WingR),
                                   TailN(0), TailN(1), TailN(2), TailN(3), SocketMouth, SocketHeadTop, SocketBack, SocketChest, SocketTailTip };
                default:   // 4 chân, thỏ
                    return new[] { Root, Body, Chest, Neck, Head, Jaw, EarL, EarR, LegFL, Lower(LegFL), Foot(LegFL), LegFR, Lower(LegFR), Foot(LegFR),
                                   LegBL, Lower(LegBL), Foot(LegBL), LegBR, Lower(LegBR), Foot(LegBR), TailN(0), SocketMouth, SocketHeadTop, SocketBack,
                                   SocketChest, SocketTailTip };
            }
        }
    }

    /// <summary>Hình khối 1 bộ phận (đơn vị: Size = kích thước toàn phần theo trục local của bộ phận).</summary>
    public enum PartShape
    {
        Sphere = 0,    // elip tâm ở Pos
        Capsule = 1,   // viên thuốc dọc trục Y local, tâm ở Pos, dài Size.y
        Cylinder = 2,  // trụ dọc trục Y local, tâm ở Pos
        Cone = 3,      // nón: đáy tâm ở Pos, chóp ở +Y local cao Size.y (tai nhọn, sừng, mỏ, móng, gai)
        Box = 4,       // hộp tâm ở Pos
        Disc = 5,      // đĩa dẹt nằm trong mặt XZ local (vây, mảng lông, hoa văn mặt)
    }

    /// <summary>Ô màu (bảng màu dựng từ DNA + loài + biến thể, xem SpeciesBlueprint.Colors).</summary>
    public enum ColorSlot
    {
        Main = 0, Second = 1, Accent = 2, Dark = 3, Pattern = 4, Eye = 5, Pupil = 6, White = 7, Nose = 8, Tongue = 9,
        Beak = 10, Claw = 11, Horn = 12, Comb = 13, Shell = 14, Membrane = 15, Glow = 16, Inner = 17,
    }

    /// <summary>1 xương: tên, xương cha, vị trí lúc đứng yên (local theo xương cha), góc xoay lúc đứng yên (độ, thứ tự Z → X → Y như Unity).</summary>
    public sealed class BoneSpec
    {
        public string Name, Parent;
        public Vector3 Pos, Euler;
    }

    /// <summary>1 bộ phận khối cứng gắn vào 1 xương (model dựng bằng code / FBX mẫu).</summary>
    public sealed class PartSpec
    {
        public string Name, Bone;
        public PartShape Shape;
        public Vector3 Pos, Euler, Size;
        public ColorSlot Color;

        /// <summary>Tự phát sáng (lửa, đốm sao, mắt sáng, vằn sét).</summary>
        public bool Glow;

        /// <summary>Lớp hiệu ứng của biến thể / hệ (đuôi lửa, khói bóng tối...): model ngoài có thể bỏ, game vẫn tự thêm hiệu ứng hạt.</summary>
        public bool Fx;
    }

    /// <summary>Màu RGB 0..1 (C# thuần: Pet không dùng UnityEngine).</summary>
    public readonly struct PetColor
    {
        public readonly float R, G, B;

        public PetColor(float r, float g, float b)
        {
            R = r;
            G = g;
            B = b;
        }

        public static PetColor Hex(string hex)
        {
            if (string.IsNullOrEmpty(hex)) return new PetColor(1f, 0f, 1f);
            string h = hex.TrimStart('#');
            if (h.Length < 6 || !int.TryParse(h.Substring(0, 6), NumberStyles.HexNumber, CultureInfo.InvariantCulture, out int v)) return new PetColor(1f, 0f, 1f);
            return new PetColor(((v >> 16) & 255) / 255f, ((v >> 8) & 255) / 255f, (v & 255) / 255f);
        }

        public static PetColor Lerp(PetColor a, PetColor b, float t)
        {
            t = t < 0f ? 0f : t > 1f ? 1f : t;
            return new PetColor(a.R + (b.R - a.R) * t, a.G + (b.G - a.G) * t, a.B + (b.B - a.B) * t);
        }

        public PetColor Scale(float k) => new PetColor(Clamp(R * k), Clamp(G * k), Clamp(B * k));

        public string ToHex() => "#" + Byte(R).ToString("X2") + Byte(G).ToString("X2") + Byte(B).ToString("X2");

        private static float Clamp(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
        private static int Byte(float v) => (int)Math.Round(Clamp(v) * 255f);

        public static readonly PetColor White = new PetColor(1f, 1f, 1f);
        public static readonly PetColor Black = new PetColor(0.08f, 0.06f, 0.07f);
    }

    /// <summary>
    /// Dáng thân theo chỉ số (Phase 19): Muscle (đánh mạnh → vai ngực to, cổ dày, mày cau, nanh / móng to), Bulk (thủ + máu nhiều →
    /// mập mạp, chân to, có mảnh giáp nhô), Slim (nhanh → thon gọn, chân dài, đuôi dài). 0..1, cộng dồn được.
    /// </summary>
    public struct BodyShape
    {
        public float Muscle, Bulk, Slim;

        public static readonly BodyShape Neutral = new BodyShape();

        public override string ToString() => "cơ bắp " + Muscle.ToString("0.00") + " · mập " + Bulk.ToString("0.00") + " · thon " + Slim.ToString("0.00");
    }

    /// <summary>Tính dáng thân từ chỉ số thật (đã nhân hệ số loài + dạng Adult): chỉ số nào trội hơn trung bình thì dáng đó rõ hơn.</summary>
    public static class BodyShapeRules
    {
        public static BodyShape From(float hp, float atk, float def, float spd, StatsConfig c)
        {
            float h = hp / Math.Max(1f, c.BaseHp), a = atk / Math.Max(1f, c.BaseAtk), d = def / Math.Max(1f, c.BaseDef), s = spd / Math.Max(1f, c.BaseSpd);
            float m = (h + a + d + s) * 0.25f;
            if (m <= 1e-4f) return BodyShape.Neutral;
            return new BodyShape
            {
                Muscle = Clamp01((a / m - 1f) * 4f),
                Bulk = Clamp01(((d + h) * 0.5f / m - 1f) * 4f),
                Slim = Clamp01((s / m - 1f) * 3f),
            };
        }

        /// <summary>Dáng thân của 1 con ở giai đoạn đó: chỉ số chuẩn của giai đoạn × hệ số loài + thưởng dạng Adult (hình không phụ thuộc bệnh / máu hiện tại).</summary>
        public static BodyShape ShapeFor(PetDna dna, EvolutionStage stage, AdultForm form, StatsConfig c)
        {
            PetStats raw = StatsRules.Compute(stage, form, 1f, c);
            PetStats s = Apply(raw, SpeciesCatalog.Of(dna).Stats);
            return From(s.Hp, s.Atk, s.Def, s.Spd, c);
        }

        /// <summary>Chỉ số của bé sau khi nhân hệ số loài (hiện ở sổ tay + dùng cho dáng thân).</summary>
        public static PetStats Apply(PetStats s, StatMul k) =>
            new PetStats { Hp = s.Hp * k.Hp, Atk = s.Atk * k.Atk, Def = s.Def * k.Def, Spd = s.Spd * k.Spd, Crit = s.Crit, Power = s.Power };

        private static float Clamp01(float v) => v < 0f ? 0f : v > 1f ? 1f : v;
    }

    /// <summary>
    /// "Bản vẽ kỹ thuật" của 1 con thú (Phase 19): bộ xương chuẩn + danh sách bộ phận khối cứng + bảng màu, dựng từ DNA + loài + biến thể +
    /// dáng theo chỉ số + giai đoạn. Cùng 1 bản vẽ dùng để: dựng thú trong game (SpeciesModel), xuất FBX mẫu bằng Blender (Tools/Blender),
    /// và làm khuôn cho model đẹp làm sau (đúng tên xương + socket là ráp được, xem Docs/SPECIES_SPEC.md).
    /// </summary>
    public sealed class SpeciesBlueprint
    {
        public Species Species;
        public BodyPlan Plan;
        public int VariantIndex;
        public string Name;
        public AdultForm Element;
        public VariantFeature Features;
        public EvolutionStage Stage;
        public BodyShape Shape;

        /// <summary>Số đầu (1..3).</summary>
        public int Heads = 1;

        /// <summary>Hệ số phóng to cả con (loài × cỡ DNA × giai đoạn).</summary>
        public float Scale = 1f;

        /// <summary>Chiều cao tới đỉnh đầu lúc đứng (m, chưa nhân Scale) — đặt bong bóng / chữ trên đầu.</summary>
        public float HeadTopY;

        public readonly List<BoneSpec> Bones = new List<BoneSpec>();
        public readonly List<PartSpec> Parts = new List<PartSpec>();
        public readonly Dictionary<ColorSlot, string> Colors = new Dictionary<ColorSlot, string>();

        public bool Has(VariantFeature f) => (Features & f) != 0;

        public BoneSpec Bone(string name)
        {
            foreach (BoneSpec b in Bones)
                if (b.Name == name) return b;
            return null;
        }

        public string Color(ColorSlot slot) => Colors.TryGetValue(slot, out string hex) ? hex : "#FF00FF";

        /// <summary>Vị trí lúc đứng yên của 1 xương trong không gian gốc "root" (cộng dồn vị trí, bỏ qua góc xoay — đủ cho kiểm tra / xem trước).</summary>
        public Vector3 RestPosition(string bone)
        {
            Vector3 p = Vector3.Zero;
            BoneSpec b = Bone(bone);
            int guard = 0;
            while (b != null && guard++ < 64)
            {
                p += b.Pos;
                b = b.Parent != null ? Bone(b.Parent) : null;
            }
            return p;
        }
    }
}
