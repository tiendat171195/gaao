using System;
using PawFit.Pet;

namespace PawFit.Battle
{
    /// <summary>Hệ của thú khi đấu (Phase 11) = dạng Adult; trước Adult = dạng bé đang nghiêng tới. Số giống AdultForm.</summary>
    public enum BattleElement { None = 0, Fire = 1, Water = 2, Light = 3, Steel = 4, Shadow = 5 }

    /// <summary>
    /// Bộ chiêu 1 bên mang vào trận: hệ + giai đoạn tiến hóa (0 Baby … 4 Ultimate) + loài (Phase 19). Chiêu mở dần theo tiến hóa (Phase 11, Phase 16):
    ///  * Baby: chỉ cắn (chạm), húc (giữ rồi thả), nhảy + bổ xuống, né, đỡ;
    ///  * Child: mở chiêu hệ 1 (vd Lửa: Cầu lửa, vẽ dấu ∧);
    ///  * Teen: chiêu hệ 2 (vd Lửa: Lốc lửa, vẽ xoắn ốc) + thế đỡ thành thế thủ hệ (vd Thép: giáp thép mọc trên thân);
    ///  * Adult: chiêu hệ 3 (vd Lửa: Phun lửa, vẽ chữ W) + Tuyệt chiêu hệ (cần đầy Nộ, vd Lửa: Thiên thạch, vẽ ngôi sao);
    ///  * Ultimate: Tuyệt chiêu lên cấp 2.
    /// Mỗi chiêu 1 hình vẽ riêng theo hệ (<see cref="SkillGestures"/>).
    /// Phase 19: loài (số của PawFit.Pet.Species, −1 = không theo loài = luật cũ) + biến thể quyết định hệ số chỉ số,
    /// tên + kiểu đòn cơ bản (cào / mổ / cắn / quất đuôi...), đòn nhiều nhát, độc / chảy máu, choáng, thủ riêng (xem <see cref="SpeciesCatalog"/>).
    /// Máy chủ dựng được bộ chiêu từ đúng các số gửi trong NetPlayer (Stage / Form / DnaCode).
    /// </summary>
    public readonly struct BattleKit : IEquatable<BattleKit>
    {
        public readonly BattleElement Element;
        public readonly int Stage;

        /// <summary>Loài (−1 = không theo loài) + biến thể của loài.</summary>
        public readonly int Species, Variant;

        public BattleKit(BattleElement element, int stage) : this(element, stage, -1, 0)
        {
        }

        public BattleKit(BattleElement element, int stage, int species, int variant)
        {
            Element = element;
            Stage = stage < 0 ? 0 : stage > 4 ? 4 : stage;
            Species = SpeciesCatalog.IsKnown(species) ? species : -1;
            Variant = Species >= 0 && variant > 0 ? variant : 0;
        }

        /// <summary>Từ số giai đoạn (EvolutionStage) + số dạng (AdultForm; trước Adult là dạng đang nghiêng).</summary>
        public static BattleKit For(int stage, int form) =>
            new BattleKit(form >= 1 && form <= 5 ? (BattleElement)form : BattleElement.None, stage);

        /// <summary>Phase 19: thêm loài + biến thể đọc từ mã DNA (mã trống / hỏng = không theo loài).</summary>
        public static BattleKit For(int stage, int form, string dnaCode)
        {
            BattleKit k = For(stage, form);
            return !string.IsNullOrEmpty(dnaCode) && DnaCodec.TryDecode(dnaCode, out PetDna dna) ? k.WithSpecies(dna.Species, dna.Variant) : k;
        }

        public BattleKit WithSpecies(int species, int variant) => new BattleKit(Element, Stage, species, variant);

        public BattleKit WithElement(BattleElement element) => new BattleKit(element, Stage, Species, Variant);

        /// <summary>Không hệ, mở hết (luật cũ trước Phase 11 — test, hình nộm đời cũ).</summary>
        public static readonly BattleKit Classic = new BattleKit(BattleElement.None, 4);

        public bool HasSpecies => Species >= 0;

        /// <summary>Loài của bộ chiêu (không theo loài thì null).</summary>
        public SpeciesDef SpeciesDef => HasSpecies ? SpeciesCatalog.Get((PawFit.Pet.Species)Species) : null;

        public bool HasSpecial => Stage >= 1;
        public int SpecialLevel => Stage >= 3 ? 2 : Stage >= 1 ? 1 : 0;

        /// <summary>Phase 16: chiêu hệ 2 (Teen) / chiêu hệ 3 (Adult) — chỉ thú có hệ.</summary>
        public bool HasSpecial2 => Stage >= 2 && Element != BattleElement.None;
        public bool HasSpecial3 => Stage >= 3 && Element != BattleElement.None;
        public bool ElementGuard => Stage >= 2 && Element != BattleElement.None;
        public bool HasUltimate => Stage >= 3;
        public int UltimateLevel => Stage >= 4 ? 2 : Stage >= 3 ? 1 : 0;

        public bool Equals(BattleKit o) => o.Element == Element && o.Stage == Stage && o.Species == Species && o.Variant == Variant;
        public override bool Equals(object obj) => obj is BattleKit k && Equals(k);
        public override int GetHashCode() => (((int)Element * 8 + Stage) * 64 + Species + 1) * 16 + Variant;
        public override string ToString() => Element + "/" + Stage + (HasSpecies ? "/" + (PawFit.Pet.Species)Species + ":" + Variant : "");
    }

    /// <summary>1 chiêu đánh: thời gian lấy đà, sức mỗi đòn, số đòn, và tác dụng kèm theo. Chỉ là số, không có trạng thái.</summary>
    public sealed class SkillSpec
    {
        public string Name;
        public float Windup;

        /// <summary>Sức mỗi đòn (nhân vào công thức sát thương). Nhiều đòn: mỗi đòn cách nhau HitGap giây (bé bận suốt lúc đó).</summary>
        public float Power;
        public int Hits = 1;
        public float HitGap;

        /// <summary>Đốt: cháy BurnSeconds giây, mỗi giây mất BurnPerSecond × sát thương 1 đòn (đốt không đỡ được, trúng mới cháy).</summary>
        public float BurnSeconds, BurnPerSecond;

        /// <summary>Làm chậm: đối thủ lấy đà + hồi chiêu chậm hơn trong SlowSeconds giây. Choáng: không làm gì được StunSeconds giây.</summary>
        public float SlowSeconds, StunSeconds;

        /// <summary>Hồi máu (phần máu tối đa) khi trúng; hút máu (phần sát thương gây ra).</summary>
        public float Heal, LifeSteal;

        /// <summary>Giáp sau khi ra chiêu: ArmorSeconds giây chỉ mất ArmorFactor sát thương mỗi đòn.</summary>
        public float ArmorSeconds, ArmorFactor = 1f;

        /// <summary>Xuyên giáp: bỏ qua phần DEF này của đối thủ (0..1). Chí mạng cộng thêm (điểm %).</summary>
        public float Pierce, CritBonus;

        /// <summary>Không phản đòn được (đỡ đúng lúc cũng chỉ tính là đỡ). Lúc lấy đà không bị đòn mạnh cắt ngang.</summary>
        public bool Unparryable, SuperArmor;

        /// <summary>Hất văng: cắt đòn đang vung của đối thủ (kể cả đòn nhanh) + đối thủ phải chờ thêm 1 chút. Hút sạch Nộ đối thủ.</summary>
        public bool Knockback, DrainRage;

        /// <summary>
        /// Phase 16: bắt được đối thủ đang nhảy (tia sáng, cột sáng, lốc xoáy, vòi rồng...) / không né sang bên được (xoáy nước cuốn vào) /
        /// phá thế đỡ (bổ xuống: đỡ cũng trúng đủ, không phản đòn được).
        /// </summary>
        public bool HitsAir, Undodgeable, GuardBreak;

        /// <summary>Tổng sức nếu trúng hết (không tính đốt / tác dụng) — để so cân bằng.</summary>
        public float TotalPower => Power * Math.Max(1, Hits);

        /// <summary>Từ lúc bắt đầu lấy đà tới đòn cuối.</summary>
        public float Duration => Windup + Math.Max(0, Hits - 1) * HitGap;
    }

    /// <summary>Thế đỡ (vuốt xuống). Từ Teen thế đỡ mang tác dụng của hệ (Phase 11).</summary>
    public sealed class GuardSpec
    {
        public string Name;
        public float Seconds = 0.45f;
        public float ParryWindow = 0.2f;

        /// <summary>Đỡ được thì chỉ mất bấy nhiêu phần sát thương.</summary>
        public float BlockFactor = 0.2f;

        /// <summary>Đỡ / phản đòn được: kẻ tấn công bị đốt (giây) — vòng lửa.</summary>
        public float BurnAttackerSeconds, BurnPerSecond;

        /// <summary>Đỡ được thì hồi bấy nhiêu phần máu tối đa (phản đòn: gấp đôi) — màn nước.</summary>
        public float HealOnBlock;

        /// <summary>Đỡ được thì dội lại bấy nhiêu phần sát thương gốc lên kẻ tấn công — lá chắn sáng.</summary>
        public float Reflect;

        /// <summary>Đỡ được xong còn giáp ArmorAfterSeconds giây (mất ArmorAfterFactor sát thương) — giáp thép.</summary>
        public float ArmorAfterSeconds, ArmorAfterFactor = 1f;

        /// <summary>Phản đòn = né hẳn (không mất máu, dập lửa đang cháy trên người) + đòn phản chắc chắn chí mạng — ẩn mình.</summary>
        public bool EvadeCounter;
    }

    /// <summary>
    /// Sách chiêu theo hệ (Phase 11, C# thuần): tên + số liệu từng chiêu của 5 hệ. PvP (BattleSimulation) dùng trực tiếp;
    /// Săn quái dùng tên + ý tưởng chiêu (số liệu riêng). Đo cân bằng bằng Tools/BattleBalance (các hệ đấu nhau ~50%).
    /// </summary>
    public static class ElementSkills
    {
        public static readonly BattleElement[] Elements =
            { BattleElement.Fire, BattleElement.Water, BattleElement.Light, BattleElement.Steel, BattleElement.Shadow };

        public static string ElementName(BattleElement e)
        {
            switch (e)
            {
                case BattleElement.Fire: return "Lửa";
                case BattleElement.Water: return "Nước";
                case BattleElement.Light: return "Ánh Sáng";
                case BattleElement.Steel: return "Thép";
                case BattleElement.Shadow: return "Bóng Tối";
                default: return "Chưa có hệ";
            }
        }

        public static string StageName(int stage) =>
            stage <= 0 ? "Baby" : stage == 1 ? "Child" : stage == 2 ? "Teen" : stage == 3 ? "Adult" : "Ultimate";

        /// <summary>Chiêu V (chiêu hệ). level 1 = Child, 2 = Adult (chiêu riêng). level 0 = chưa mở (trả null).</summary>
        public static SkillSpec Special(BattleElement e, int level)
        {
            if (level <= 0) return null;
            bool big = level >= 2;
            switch (e)
            {
                case BattleElement.Fire:
                    return big
                        ? new SkillSpec { Name = "Phun lửa", Windup = 0.3f, Power = 0.5f, Hits = 5, HitGap = 0.16f, BurnSeconds = 2.5f, BurnPerSecond = 0.25f }
                        : new SkillSpec { Name = "Cầu lửa", Windup = 0.45f, Power = 1.8f, BurnSeconds = 2.5f, BurnPerSecond = 0.2f };
                case BattleElement.Water:
                    return big
                        ? new SkillSpec { Name = "Vòi rồng nước", Windup = 0.5f, Power = 2.7f, Knockback = true, SlowSeconds = 3f, HitsAir = true }
                        : new SkillSpec { Name = "Bóng nước", Windup = 0.4f, Power = 2.05f, SlowSeconds = 3f };
                case BattleElement.Light:
                    return big
                        ? new SkillSpec { Name = "Cột sáng", Windup = 0.55f, Power = 2.4f, StunSeconds = 0.6f, HitsAir = true }
                        : new SkillSpec { Name = "Tia sáng", Windup = 0.36f, Power = 1.7f, Unparryable = true, HitsAir = true };
                case BattleElement.Steel:
                    return big
                        ? new SkillSpec { Name = "Búa thép", Windup = 0.6f, Power = 3.1f, SuperArmor = true, Pierce = 0.3f }
                        : new SkillSpec { Name = "Đinh thép", Windup = 0.45f, Power = 2.05f, Pierce = 0.5f };
                case BattleElement.Shadow:
                    return big
                        ? new SkillSpec { Name = "Phân thân", Windup = 0.35f, Power = 1.1f, Hits = 3, HitGap = 0.12f, CritBonus = 30f }
                        : new SkillSpec { Name = "Vuốt bóng", Windup = 0.4f, Power = 1.95f, CritBonus = 40f };
                default:
                    return big
                        ? new SkillSpec { Name = "Chiêu riêng", Windup = 0.45f, Power = 2.4f }
                        : new SkillSpec { Name = "Chiêu riêng", Windup = 0.45f, Power = 2f };
            }
        }

        /// <summary>
        /// Chiêu hệ 2 (Phase 16, mở lúc Teen): Lửa = Lốc lửa (lốc xoáy lửa nhiều đòn, đốt, bắt được đối thủ đang nhảy), Nước = Xoáy nước
        /// (cuốn vào: không né sang bên được, làm chậm), Ánh Sáng = Lăng kính (3 tia, dễ chí mạng), Thép = Khiên xoay (hất văng + giáp),
        /// Bóng Tối = Lốc bóng tối (nhiều đòn, hút máu).
        /// </summary>
        public static SkillSpec Special2(BattleElement e)
        {
            switch (e)
            {
                case BattleElement.Fire:
                    return new SkillSpec { Name = "Lốc lửa", Windup = 0.45f, Power = 0.62f, Hits = 4, HitGap = 0.14f, HitsAir = true, BurnSeconds = 2f, BurnPerSecond = 0.15f };
                case BattleElement.Water:
                    return new SkillSpec { Name = "Xoáy nước", Windup = 0.42f, Power = 2f, SlowSeconds = 2.5f, Undodgeable = true, HitsAir = true };
                case BattleElement.Light:
                    return new SkillSpec { Name = "Lăng kính", Windup = 0.38f, Power = 0.72f, Hits = 3, HitGap = 0.1f, HitsAir = true, CritBonus = 15f };
                case BattleElement.Steel:
                    return new SkillSpec { Name = "Khiên xoay", Windup = 0.35f, Power = 1.7f, Knockback = true, ArmorSeconds = 3f, ArmorFactor = 0.6f };
                case BattleElement.Shadow:
                    return new SkillSpec { Name = "Lốc bóng tối", Windup = 0.42f, Power = 0.55f, Hits = 4, HitGap = 0.12f, LifeSteal = 0.3f, HitsAir = true };
                default:
                    return null;
            }
        }

        /// <summary>Chiêu Z (Tuyệt chiêu, cần đầy Nộ). level 1 = Adult, 2 = Ultimate. Lúc lấy đà luôn không bị cắt ngang.</summary>
        public static SkillSpec Ultimate(BattleElement e, int level)
        {
            if (level <= 0) return null;
            bool big = level >= 2;
            switch (e)
            {
                case BattleElement.Fire:
                    return big
                        ? new SkillSpec { Name = "Mưa thiên thạch", Windup = 0.7f, Power = 1.45f, Hits = 3, HitGap = 0.2f, BurnSeconds = 4f, BurnPerSecond = 0.25f }
                        : new SkillSpec { Name = "Thiên thạch", Windup = 0.7f, Power = 3f, BurnSeconds = 4f, BurnPerSecond = 0.12f };
                case BattleElement.Water:
                    return new SkillSpec { Name = big ? "Đại hồng thủy" : "Sóng thần", Windup = 0.7f, Power = big ? 3.4f : 2.9f, Heal = big ? 0.14f : 0.12f };
                case BattleElement.Light:
                    return new SkillSpec
                    {
                        Name = big ? "Thiên quang" : "Phán quyết ánh sáng", Windup = 0.7f, Power = big ? 3.3f : 2.9f,
                        StunSeconds = big ? 1.1f : 1f, Heal = big ? 0.05f : 0f,
                    };
                case BattleElement.Steel:
                    return new SkillSpec
                    {
                        Name = big ? "Thành trì thép" : "Pháo đài thép", Windup = 0.7f, Power = big ? 3.3f : 2.8f,
                        ArmorSeconds = big ? 6f : 5f, ArmorFactor = big ? 0.4f : 0.5f,
                    };
                case BattleElement.Shadow:
                    return new SkillSpec
                    {
                        Name = big ? "Vực thẳm" : "Hố đen", Windup = 0.7f, Power = big ? 4.1f : 3.5f, DrainRage = true, LifeSteal = big ? 0.5f : 0.45f,
                    };
                default:
                    return new SkillSpec { Name = "Tuyệt chiêu", Windup = 0.7f, Power = big ? 3.8f : 3.2f };
            }
        }

        /// <summary>Thế đỡ: thường (Baby / Child, hoặc chưa có hệ) hay thế thủ hệ (từ Teen).</summary>
        public static GuardSpec Guard(BattleElement e, bool elemental)
        {
            if (!elemental) return new GuardSpec { Name = "Đỡ" };
            switch (e)
            {
                case BattleElement.Fire: return new GuardSpec { Name = "Vòng lửa", BurnAttackerSeconds = 2.5f, BurnPerSecond = 0.3f };
                case BattleElement.Water: return new GuardSpec { Name = "Màn nước", HealOnBlock = 0.025f };
                case BattleElement.Light: return new GuardSpec { Name = "Lá chắn sáng", Reflect = 0.35f };
                case BattleElement.Steel:
                    return new GuardSpec { Name = "Giáp thép", Seconds = 0.8f, BlockFactor = 0.06f, ArmorAfterSeconds = 2.5f, ArmorAfterFactor = 0.7f };
                case BattleElement.Shadow: return new GuardSpec { Name = "Ẩn mình", ParryWindow = 0.32f, BlockFactor = 0.15f, EvadeCounter = true };
                default: return new GuardSpec { Name = "Đỡ" };
            }
        }

        /// <summary>Chữ ngắn cho thẻ / HUD: chiêu hệ 1, thế đỡ, Tuyệt chiêu của bộ chiêu này (chưa mở thì ghi mở khi lên giai đoạn nào).</summary>
        public static string SpecialLabel(BattleKit k) =>
            k.HasSpecial ? Special(k.Element, 1).Name : "mở khi lên Child";

        /// <summary>Số liệu chiêu theo ô (0..2 = chiêu hệ 1..3, 3 = Tuyệt chiêu) của bộ chiêu này; null = chưa mở / không có.</summary>
        public static SkillSpec SlotSpec(BattleKit k, int slot)
        {
            if (k.Element == BattleElement.None) return null;
            switch (slot)
            {
                case 0: return k.HasSpecial ? Special(k.Element, 1) : null;
                case 1: return k.HasSpecial2 ? Special2(k.Element) : null;
                case 2: return k.HasSpecial3 ? Special(k.Element, 2) : null;
                case 3: return k.HasUltimate ? Ultimate(k.Element, k.UltimateLevel) : null;
                default: return null;
            }
        }

        /// <summary>"Cầu lửa (vẽ dấu ∧)" — tên chiêu + hình vẽ.</summary>
        public static string WithGesture(BattleElement e, int slot, SkillSpec s) =>
            s == null ? "" : s.Name + " (vẽ " + ShapeBook.Name(SkillGestures.Of(e, slot)) + ")";

        /// <summary>Tên đòn có tên (Phase 16) để hiện chữ to trên màn.</summary>
        public static string SignatureName(Signature s)
        {
            switch (s)
            {
                case Signature.Meteor: return "Sao băng";
                case Signature.Riposte: return "Phản công";
                case Signature.Flurry: return "Liên hoàn trảo";
                case Signature.Crush: return "Bổ núi";
                default: return "";
            }
        }

        public static string GuardLabel(BattleKit k) => Guard(k.Element, k.ElementGuard).Name + (k.ElementGuard || k.Element == BattleElement.None ? "" : " (thủ hệ mở khi lên Teen)");

        public static string UltimateLabel(BattleKit k) =>
            k.HasUltimate ? Ultimate(k.Element, k.UltimateLevel).Name : "mở khi lên Adult";

        /// <summary>
        /// Bé vừa lên giai đoạn `kit.Stage` (Phase 11.2): câu báo chiêu mới mở để hiện ở vườn; null = giai đoạn này không mở gì.
        /// Trước Adult, hệ là dáng bé đang nghiêng về (đổi theo cách tập) nên câu báo nhắc điều đó.
        /// </summary>
        public static string UnlockText(BattleKit kit)
        {
            BattleElement e = kit.Element;
            string el = ElementName(e);
            switch (kit.Stage)
            {
                case 1:
                    return e == BattleElement.None ? null
                        : "Bé học được chiêu hệ " + el + ": " + WithGesture(e, 0, Special(e, 1)) + "! Hệ theo dáng bé đang nghiêng về khi tập.";
                case 2:
                    return e == BattleElement.None ? null
                        : "Chiêu hệ mới: " + WithGesture(e, 1, Special2(e)) + " + thế thủ hệ " + Guard(e, true).Name + " (vuốt xuống đỡ đòn, " +
                          Describe(Guard(e, true)) + ").";
                case 3:
                    return e == BattleElement.None
                        ? "Trưởng thành! Tuyệt chiêu (đầy Nộ thì vẽ chữ Z)."
                        : "Trưởng thành! Chiêu hệ " + WithGesture(e, 2, Special(e, 2)) + " + Tuyệt chiêu " + WithGesture(e, 3, Ultimate(e, 1)) +
                          " khi đầy Nộ.";
                case 4:
                    return "Tuyệt chiêu mạnh hơn: " + Ultimate(e, 2).Name + "!";
                default:
                    return null;
            }
        }

        /// <summary>Tác dụng chiêu (chữ ngắn tiếng Việt) để hiện ở thẻ.</summary>
        public static string Describe(SkillSpec s)
        {
            if (s == null) return "";
            var parts = new System.Collections.Generic.List<string>();
            parts.Add(s.Hits > 1 ? s.Hits + " đòn liên tiếp" : "sát thương ×" + s.Power.ToString("0.#"));
            if (s.BurnSeconds > 0f) parts.Add("đốt cháy " + s.BurnSeconds.ToString("0.#") + " giây");
            if (s.SlowSeconds > 0f) parts.Add("làm chậm");
            if (s.StunSeconds > 0f) parts.Add("làm choáng");
            if (s.Heal > 0f) parts.Add("hồi " + Math.Round(s.Heal * 100f) + "% máu");
            if (s.LifeSteal > 0f) parts.Add("hút máu");
            if (s.ArmorSeconds > 0f) parts.Add("giáp " + s.ArmorSeconds.ToString("0") + " giây");
            if (s.Pierce > 0f) parts.Add("xuyên giáp");
            if (s.CritBonus > 0f) parts.Add("dễ chí mạng");
            if (s.Unparryable) parts.Add("không phản đòn được");
            if (s.SuperArmor) parts.Add("không bị cắt ngang");
            if (s.Knockback) parts.Add("hất văng");
            if (s.DrainRage) parts.Add("hút sạch Nộ đối thủ");
            if (s.HitsAir) parts.Add("bắt được đối thủ đang nhảy");
            if (s.Undodgeable) parts.Add("không né sang bên được");
            if (s.GuardBreak) parts.Add("phá thế đỡ");
            return string.Join(", ", parts);
        }

        public static string Describe(GuardSpec g)
        {
            if (g == null) return "";
            if (g.BurnAttackerSeconds > 0f) return "đỡ được thì đốt kẻ tấn công";
            if (g.HealOnBlock > 0f) return "đỡ được thì hồi máu";
            if (g.Reflect > 0f) return "đỡ được thì dội lại sát thương";
            if (g.ArmorAfterSeconds > 0f) return "đỡ lâu hơn, gần như không mất máu, còn giáp sau đó";
            if (g.EvadeCounter) return "phản đòn = né hẳn, dập lửa + đánh lại chí mạng";
            return "mất ít máu, đỡ đúng lúc = phản đòn";
        }
    }
}
