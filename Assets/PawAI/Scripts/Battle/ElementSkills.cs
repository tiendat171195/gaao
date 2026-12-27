using System;
using PawAI.Pet;

namespace PawAI.Battle
{
    /// <summary>Hệ của thú khi đấu (Phase 11) = dạng Adult đã chốt; trước Adult chưa có hệ (16/12: nghiêng tới dạng nào cũng chưa có chiêu hệ). Số giống AdultForm.</summary>
    public enum BattleElement { None = 0, Fire = 1, Water = 2, Light = 3, Steel = 4, Shadow = 5 }

    /// <summary>
    /// Bộ chiêu 1 bên mang vào trận: hệ + giai đoạn tiến hóa (0 Baby … 4 Ultimate) + loài (Phase 19). Chiêu mở dần theo tiến hóa (Phase 11, Phase 16):
    ///  * Baby: chỉ cắn (chạm), húc (giữ rồi thả), nhảy + bổ xuống, né, đỡ;
    ///  * Child / Teen (thú của người chơi + đối thủ 1vs1): chưa có hệ (16/12) — chỉ Chiêu riêng không hệ (vẽ V), dù đang nghiêng tới dạng nào;
    ///  * Adult (tiến hóa vào hệ): mở cả 3 chiêu hệ + thế thủ hệ + Tuyệt chiêu hệ (cần đầy Nộ, vd Lửa: Thiên thạch, vẽ ngôi sao);
    ///  (bộ chiêu dựng thẳng bằng constructor — Tháp, boss — vẫn mở theo luật cũ: Child chiêu hệ 1, Teen chiêu hệ 2 + thế thủ hệ, Adult chiêu hệ 3;)
    ///  * Ultimate: Tuyệt chiêu lên cấp 2.
    /// Mỗi chiêu 1 hình vẽ riêng theo hệ (<see cref="SkillGestures"/>).
    /// Phase 19: loài (số của PawAI.Pet.Species, −1 = không theo loài = luật cũ) + biến thể quyết định hệ số chỉ số,
    /// tên + kiểu đòn cơ bản (cào / mổ / cắn / quất đuôi...), đòn nhiều nhát, độc / chảy máu, choáng, thủ riêng (xem <see cref="SpeciesCatalog"/>).
    /// Máy chủ dựng được bộ chiêu từ đúng các số gửi trong NetPlayer (Stage / Form / DnaCode).
    /// </summary>
    public readonly struct BattleKit : IEquatable<BattleKit>
    {
        public readonly BattleElement Element;
        public readonly int Stage;

        /// <summary>Loài (−1 = không theo loài) + biến thể của loài.</summary>
        public readonly int Species, Variant;

        /// <summary>G96: các chiêu bé mang vào trận (bit theo <see cref="SkillId"/>). 0 = không nói: dùng trọn bộ theo tuổi (bé nhiễm bóng ở tháp, test).</summary>
        public readonly int Moves;

        public BattleKit(BattleElement element, int stage) : this(element, stage, -1, 0)
        {
        }

        public BattleKit(BattleElement element, int stage, int species, int variant, int moves = 0)
        {
            Moves = moves & SkillBook.Everything;
            Element = element;
            Stage = stage < 0 ? 0 : stage > 4 ? 4 : stage;
            Species = SpeciesCatalog.IsKnown(species) ? species : -1;
            Variant = Species >= 0 && variant > 0 ? variant : 0;
        }

        /// <summary>Giai đoạn bé có hệ: Adult = lúc tiến hóa vào dạng hệ (mô hình Adult / Ultimate riêng theo hệ).</summary>
        public const int ElementStage = 3;

        /// <summary>
        /// Từ số giai đoạn (EvolutionStage) + số dạng (AdultForm). Trước Adult bỏ qua dạng (người chơi vẫn gửi dạng đang nghiêng để dựng dáng),
        /// nên bé chưa tiến hóa vào hệ thì không có chiêu hệ / thế thủ hệ — máy chủ dựng trận 1vs1 cũng theo đúng luật này.
        /// </summary>
        public static BattleKit For(int stage, int form) =>
            new BattleKit(stage >= ElementStage && form >= 1 && form <= 5 ? (BattleElement)form : BattleElement.None, stage);

        /// <summary>Phase 19: thêm loài + biến thể đọc từ mã DNA (mã trống / hỏng = không theo loài).</summary>
        public static BattleKit For(int stage, int form, string dnaCode)
        {
            BattleKit k = For(stage, form);
            return !string.IsNullOrEmpty(dnaCode) && DnaCodec.TryDecode(dnaCode, out PetDna dna) ? k.WithSpecies(dna.Species, dna.Variant) : k;
        }

        /// <summary>G96: bộ 1vs1 đủ cả 6 chiêu mang theo (2 máy + máy chủ cùng dựng bằng hàm này nên luôn giống nhau).</summary>
        public static BattleKit For(int stage, int form, string dnaCode, int moves)
        {
            BattleKit k = For(stage, form, dnaCode);
            return k.WithMoves(SkillBook.Safe(moves, k));
        }

        public BattleKit WithSpecies(int species, int variant) => new BattleKit(Element, Stage, species, variant, Moves);

        public BattleKit WithElement(BattleElement element) => new BattleKit(element, Stage, Species, Variant, Moves);

        /// <summary>Cùng bé này, mang đúng các chiêu `moves`.</summary>
        public BattleKit WithMoves(int moves) => new BattleKit(Element, Stage, Species, Variant, moves);

        /// <summary>Đã tiến hóa vào hệ (dùng được chiêu hệ).</summary>
        public bool HasElement => Stage >= ElementStage && Element != BattleElement.None;

        /// <summary>Không hệ, mở hết (luật cũ trước Phase 11 — test, hình nộm đời cũ).</summary>
        public static readonly BattleKit Classic = new BattleKit(BattleElement.None, 4);

        public bool HasSpecies => Species >= 0;

        /// <summary>Loài của bộ chiêu (không theo loài thì null).</summary>
        public SpeciesDef SpeciesDef => HasSpecies ? SpeciesCatalog.Get((PawAI.Pet.Species)Species) : null;

        public bool HasSpecial => Stage >= 1;
        public int SpecialLevel => Stage >= 3 ? 2 : Stage >= 1 ? 1 : 0;

        /// <summary>Phase 16: chiêu hệ 2 (Teen) / chiêu hệ 3 (Adult) — chỉ thú có hệ.</summary>
        public bool HasSpecial2 => Stage >= 2 && Element != BattleElement.None;
        public bool HasSpecial3 => Stage >= 3 && Element != BattleElement.None;
        public bool ElementGuard => Stage >= 2 && Element != BattleElement.None;
        public bool HasUltimate => Stage >= 3;
        public int UltimateLevel => Stage >= 4 ? 2 : Stage >= 3 ? 1 : 0;

        public bool Equals(BattleKit o) => o.Element == Element && o.Stage == Stage && o.Species == Species && o.Variant == Variant && o.Moves == Moves;
        public override bool Equals(object obj) => obj is BattleKit k && Equals(k);
        public override int GetHashCode() => ((((int)Element * 8 + Stage) * 64 + Species + 1) * 16 + Variant) ^ (Moves * 486187739);
        public override string ToString() => Element + "/" + Stage + (HasSpecies ? "/" + (PawAI.Pet.Species)Species + ":" + Variant : "");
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

        /// <summary>Hồi máu (phần máu tối đa, tổng cả chiêu — chiêu nhiều đòn chia đều mỗi đòn trúng); hút máu (phần sát thương gây ra).</summary>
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

        // ---- Phase 20: chiêu riêng theo Loài × Hệ (FormSkills) ----

        /// <summary>Kiểu hình hiệu ứng (null = theo hệ + ô chiêu như cũ) và dáng thân khi ra chiêu (null = kiểu tung chiêu của loài).</summary>
        public SkillLook? Look;
        public AttackMotion? Motion;

        /// <summary>Trúng thì dính độc / chảy máu / băng giá (băng giá kèm làm chậm): AfflictSeconds giây, mỗi giây mất AfflictPerSecond × sát thương 1 đòn.</summary>
        public DotKind AfflictKind = DotKind.Poison;
        public float AfflictSeconds, AfflictPerSecond;

        /// <summary>Choáng (StunSeconds) trông ra sao: choáng sao bay / hóa đá / đóng băng / bị siết / chói mắt — chỉ khác hình, luật như nhau.</summary>
        public StunLook StunAs = StunLook.Daze;

        /// <summary>1 câu kể chiêu làm gì (sổ chiêu, sân tập, thẻ tiến hóa).</summary>
        public string Story;

        /// <summary>Tổng sức nếu trúng hết (không tính đốt / tác dụng) — để so cân bằng.</summary>
        public float TotalPower => Power * Math.Max(1, Hits);

        /// <summary>Từ lúc bắt đầu lấy đà tới đòn cuối.</summary>
        public float Duration => Windup + Math.Max(0, Hits - 1) * HitGap;

        /// <summary>Bản sao riêng (trận đấu có thể chỉnh số trên bản của mình, không đụng danh mục).</summary>
        public SkillSpec Clone() => (SkillSpec)MemberwiseClone();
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

        /// <summary>Phase 20: 1 câu kể thế thủ (vd "Rắn hóa đá cả thân, đòn nào cũng như đập vào đá").</summary>
        public string Story;

        public GuardSpec Clone() => (GuardSpec)MemberwiseClone();
    }

    /// <summary>
    /// Sách chiêu chung theo hệ (Phase 11, C# thuần): tên + số liệu từng chiêu của 5 hệ. Phase 20: mỗi dạng Loài × Hệ có bộ chiêu riêng
    /// (<see cref="FormSkills"/>, số liệu xoay quanh bộ chung này); bộ chung còn dùng tạm cho 7 loài chưa làm đẹp + kit không theo loài.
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

        // Phase 20: nhãn / ô chiêu / câu báo mở chiêu theo bộ chiêu Loài × Hệ nằm ở FormSkills (bộ chiêu chung của hệ dưới đây là bộ tạm
        // cho 7 loài chưa làm đẹp + kit không theo loài).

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

        /// <summary>Tác dụng chiêu (chữ ngắn tiếng Việt) để hiện ở thẻ.</summary>
        public static string Describe(SkillSpec s)
        {
            if (s == null) return "";
            var parts = new System.Collections.Generic.List<string>();
            parts.Add(s.Hits > 1 ? s.Hits + " đòn liên tiếp" : "sát thương ×" + s.Power.ToString("0.#"));
            if (s.BurnSeconds > 0f) parts.Add("đốt cháy " + s.BurnSeconds.ToString("0.#") + " giây");
            if (s.AfflictSeconds > 0f && s.AfflictPerSecond > 0f)   // Phase 20: độc / chảy máu / băng giá
                parts.Add(s.AfflictKind == DotKind.Poison ? "ngấm độc" : s.AfflictKind == DotKind.Frost ? "đóng băng chậm lại" : s.AfflictKind == DotKind.Bleed ? "chảy máu" : "đốt cháy");
            if (s.SlowSeconds > 0f) parts.Add("làm chậm");
            if (s.StunSeconds > 0f)
                parts.Add(s.StunAs == StunLook.Petrify ? "hóa đá đối thủ" : s.StunAs == StunLook.Freeze ? "đông cứng đối thủ" : s.StunAs == StunLook.Bind ? "siết chặt không cựa được"
                        : s.StunAs == StunLook.Blind ? "chói mắt đứng sững" : "làm choáng");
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
