using System;
using System.Collections.Generic;
using PawAI.Pet;
using L = PawAI.Battle.SkillLook;
using M = PawAI.Pet.AttackMotion;

namespace PawAI.Battle
{
    /// <summary>
    /// Bộ chiêu của 1 dạng Loài × Hệ (Phase 20): 3 chiêu hệ (mở lúc Child / Teen / Adult), Tuyệt chiêu 2 cấp (Adult / Ultimate),
    /// thế thủ hệ (Teen). Mèo Lửa dùng bộ chiêu của Mèo Lửa — không lấy được chiêu của Rồng Lửa hay Mèo Nước.
    /// </summary>
    public sealed class FormSkillSet
    {
        public Species Species;
        public BattleElement Element;

        /// <summary>Tên dạng (vd "Mèo Hỏa Ngục").</summary>
        public string FormName;

        /// <summary>true = loài chưa làm đẹp trọn (Phase 20 làm 5 loài trước): tạm dùng bộ chiêu chung của hệ.</summary>
        public bool Temporary;

        /// <summary>
        /// Hệ số cân bằng nhân vào sức (Power) mọi chiêu của dạng — dò bằng Tools/BattleBalance (forms-tune) cho mỗi dạng thắng ~50%
        /// khi đấu cả 60 dạng (Rồng huyền thoại ~54%). Số gốc từng chiêu giữ nguyên cho dễ đọc.
        /// </summary>
        public float PowerScale = 1f;

        /// <summary>Hệ số cân bằng riêng của Tuyệt chiêu cấp 1 (Adult) / cấp 2 (Ultimate) — dò cùng lúc với PowerScale.</summary>
        public float UltScale1 = 1f, UltScale2 = 1f;

        internal readonly SkillSpec[] Specials = new SkillSpec[3];
        internal SkillSpec Ultimate1, Ultimate2;
        internal GuardSpec Guard;

        /// <summary>Tên 3 chiêu hệ + Tuyệt chiêu cấp 1 / 2 + thế thủ (sổ tay, test).</summary>
        public string SpecialName(int slot) => Specials[Math.Max(0, Math.Min(2, slot))].Name;

        /// <summary>Bản sao riêng của 1 chiêu, đã nhân hệ số cân bằng.</summary>
        internal SkillSpec Copy(SkillSpec s)
        {
            SkillSpec c = s.Clone();
            c.Power *= s == Ultimate1 ? UltScale1 : s == Ultimate2 ? UltScale2 : PowerScale;
            return c;
        }
        public string UltimateName(int level) => (level >= 2 ? Ultimate2 : Ultimate1).Name;
        public string GuardName => Guard.Name;
    }

    /// <summary>
    /// Sách chiêu theo Loài × Hệ (Phase 20, C# thuần, dùng chung máy chủ). Mỗi loài có cách đánh riêng, mỗi hệ có tác dụng riêng:
    ///  * Mèo: vuốt nhiều nhát → xoay đuôi → vồ; nhanh, dễ chí mạng, phản đòn rộng tay.
    ///  * Hổ: vuốt 1 nhát nặng → gầm (sóng âm) → rình rồi vồ (không bị cắt ngang); Tuyệt chiêu làm đối thủ khiếp sợ (chậm lại).
    ///  * Chim: phi lông vũ → gió cánh → lao bổ; mọi chiêu bắt được đối thủ đang nhảy, lấy đà nhanh nhưng sức nhẹ hơn chút.
    ///  * Rắn: táp nanh (độc) → quấn siết (không né được) → phun / ánh mắt (hóa đá, chói lòa).
    ///  * Rồng: phun (cầu / luồng hơi thở) → lốc cánh / quét đuôi → hơi thở lớn; mạnh nhất nhưng lấy đà lâu nhất.
    /// Số liệu xoay quanh bộ chiêu chung của hệ (ElementSkills) để các hệ vẫn cân nhau; đo lại bằng Tools/BattleBalance (forms).
    /// 7 loài chưa làm đẹp (Chó, Cáo, Thỏ, Gấu, Gà, Đại bàng, Rùa) tạm dùng bộ chiêu chung của hệ (Temporary).
    /// </summary>
    public static class FormSkills
    {
        // dựng lần đầu dùng (bảng hệ số Tuned khai báo phía dưới phải có trước khi dựng)
        private static Dictionary<int, FormSkillSet> _sets;
        private static Dictionary<int, FormSkillSet> Sets => _sets ?? (_sets = Build());

        private static int Key(Species s, BattleElement e) => (int)s * 8 + (int)e;

        /// <summary>Bộ chiêu của loài + hệ (hệ None = chưa có, trả null).</summary>
        public static FormSkillSet Of(Species s, BattleElement e)
        {
            if (e == BattleElement.None) return null;
            return Sets.TryGetValue(Key(s, e), out FormSkillSet set) ? set : Generic(s, e);
        }

        /// <summary>Bộ chiêu của 1 bộ chiêu trận (kit không theo loài = bộ chung của hệ như trước Phase 20).</summary>
        public static FormSkillSet Of(BattleKit kit) =>
            kit.Element == BattleElement.None ? null : kit.HasSpecies ? Of((Species)kit.Species, kit.Element) : Generic(null, kit.Element);

        /// <summary>Chiêu hệ ô `slot` (0 = Child, 1 = Teen, 2 = Adult) — bản sao riêng. Không hệ = null.</summary>
        public static SkillSpec Special(BattleKit kit, int slot)
        {
            FormSkillSet set = Of(kit);
            return set?.Copy(set.Specials[Math.Max(0, Math.Min(2, slot))]);
        }

        /// <summary>Tuyệt chiêu cấp `level` (1 = Adult, 2 = Ultimate) — bản sao riêng. level 0 = null.</summary>
        public static SkillSpec Ultimate(BattleKit kit, int level)
        {
            if (level <= 0) return null;
            FormSkillSet set = Of(kit);
            return set == null ? ElementSkills.Ultimate(BattleElement.None, level) : set.Copy(level >= 2 ? set.Ultimate2 : set.Ultimate1);
        }

        /// <summary>Thế thủ: thường (chưa tới Teen / chưa có hệ) hay thế thủ hệ riêng của dạng.</summary>
        public static GuardSpec Guard(BattleKit kit, bool elemental)
        {
            FormSkillSet set = elemental ? Of(kit) : null;
            return set != null ? set.Guard.Clone() : ElementSkills.Guard(kit.Element, false);
        }

        /// <summary>Số liệu chiêu theo ô (0..2 = chiêu hệ 1..3, 3 = Tuyệt chiêu) theo đúng giai đoạn đã mở; null = chưa mở / không có.</summary>
        public static SkillSpec SlotSpec(BattleKit k, int slot)
        {
            if (k.Element == BattleElement.None) return null;
            switch (slot)
            {
                case 0: return k.HasSpecial ? Special(k, 0) : null;
                case 1: return k.HasSpecial2 ? Special(k, 1) : null;
                case 2: return k.HasSpecial3 ? Special(k, 2) : null;
                case 3: return k.HasUltimate ? Ultimate(k, k.UltimateLevel) : null;
                default: return null;
            }
        }

        /// <summary>Số liệu chiêu theo ô, bỏ qua giai đoạn (sân tập / sổ chiêu xem trước chiêu sẽ mở).</summary>
        public static SkillSpec PreviewSpec(BattleKit k, int slot)
        {
            FormSkillSet set = Of(k);
            if (set == null) return null;
            return set.Copy(slot >= 3 ? set.Ultimate1 : set.Specials[Math.Max(0, slot)]);
        }

        /// <summary>Tên dạng của bộ chiêu ("Mèo Hỏa Ngục"); không theo loài / chưa có hệ = tên hệ.</summary>
        public static string FormName(BattleKit k)
        {
            if (k.Element == BattleElement.None) return ElementSkills.ElementName(k.Element);
            return k.HasSpecies ? SpeciesForms.Get((Species)k.Species, (AdultForm)(int)k.Element).Name : "hệ " + ElementSkills.ElementName(k.Element);
        }

        public static string SpecialLabel(BattleKit k) => k.HasSpecial && Of(k) != null ? Of(k).SpecialName(0) : k.HasSpecial ? "Chiêu riêng" : "mở khi lên Child";

        public static string GuardLabel(BattleKit k) =>
            Guard(k, k.ElementGuard).Name + (k.ElementGuard || k.Element == BattleElement.None ? "" : " (thủ hệ mở khi lên Teen)");

        public static string UltimateLabel(BattleKit k) => k.HasUltimate ? Ultimate(k, k.UltimateLevel).Name : "mở khi lên Adult";

        /// <summary>"Vuốt Lửa (vẽ dấu mũ)" — tên chiêu + hình vẽ (hình vẽ theo hệ + ô, xem SkillGestures).</summary>
        public static string WithGesture(BattleKit k, int slot, SkillSpec s) =>
            s == null ? "" : s.Name + " (vẽ " + ShapeBook.Name(SkillGestures.Of(k.Element, slot)) + ")";

        /// <summary>
        /// Bé vừa lên giai đoạn `kit.Stage`: câu báo chiêu mới mở (ở vườn). null = giai đoạn này không mở gì.
        /// Phase 26 (Dat): tiến hóa không giải thích vì sao ra hệ nào, chỉ nêu đặc điểm của hệ đó — trước Adult không nhắc hệ đang nghiêng,
        /// lên Adult báo tên dạng + đặc điểm hệ.
        /// </summary>
        public static string UnlockText(BattleKit kit)
        {
            BattleElement e = kit.Element;
            FormSkillSet set = Of(kit);
            switch (kit.Stage)
            {
                case 1:
                    return set == null ? null
                        : "Bé học được chiêu " + WithGesture(kit, 0, Special(kit, 0)) + "!";
                case 2:
                    return set == null ? null
                        : "Chiêu mới: " + WithGesture(kit, 1, Special(kit, 1)) + " + thế thủ " + set.GuardName + " (vuốt xuống đỡ đòn, " +
                          ElementSkills.Describe(set.Guard) + ").";
                case 3:
                    return set == null
                        ? "Trưởng thành! Tuyệt chiêu (đầy Nộ thì vẽ chữ Z)."
                        : "Trưởng thành! Bé đã thành " + FormName(kit) + Traits(e) + ". Chiêu " + WithGesture(kit, 2, Special(kit, 2)) +
                          " + Tuyệt chiêu " + WithGesture(kit, 3, Ultimate(kit, 1)) + " khi đầy Nộ.";
                case 4:
                    return "Tuyệt chiêu mạnh hơn: " + Ultimate(kit, 2).Name + "!";
                default:
                    return null;
            }
        }

        private static string Traits(BattleElement e)
        {
            string t = ElementScale.Traits((AdultForm)(int)e);
            return t != null ? " (" + t + ")" : "";
        }

        /// <summary>Bộ chiêu chung của hệ (7 loài chưa làm đẹp + kit không theo loài): đúng số liệu ElementSkills như trước Phase 20.</summary>
        private static FormSkillSet Generic(Species? s, BattleElement e)
        {
            var set = new FormSkillSet
            {
                Species = s ?? Species.Cat, Element = e, Temporary = true,
                FormName = s.HasValue ? SpeciesForms.Get(s.Value, (AdultForm)(int)e).Name : "hệ " + ElementSkills.ElementName(e),
                Ultimate1 = ElementSkills.Ultimate(e, 1), Ultimate2 = ElementSkills.Ultimate(e, 2), Guard = ElementSkills.Guard(e, true),
            };
            set.Specials[0] = ElementSkills.Special(e, 1);
            set.Specials[1] = ElementSkills.Special2(e);
            set.Specials[2] = ElementSkills.Special(e, 2);
            return set;
        }

        /// <summary>Tất cả bộ chiêu riêng (25 dạng của 5 loài đã làm đẹp) — Tools/BattleBalance dò hệ số cân bằng trên chính các bộ này.</summary>
        public static IEnumerable<FormSkillSet> Designed => Sets.Values;

        /// <summary>
        /// Hệ số cân bằng từng dạng (Tools/BattleBalance: `dotnet run --project Tools/BattleBalance -c Release -- 24 forms-tune 10`, chép số in ra vào đây):
        /// dò sao cho mỗi dạng thắng ~50% (Rồng ~54%) khi đấu cả 60 dạng ở Teen / Adult / Ultimate. Giới hạn 0,7..1,45 để chiêu không lệch xa số gốc.
        /// </summary>
        private static float TunedScale(Species s, BattleElement e, int which)
        {
            int i = Array.IndexOf(SpeciesForms.ShowcaseSpecies, s), j = (int)e - 1;
            return i >= 0 && j >= 0 && j < 5 ? Tuned[i * 5 + j, which] : 1f;
        }

        // mỗi dòng 1 dạng: { chiêu hệ 1-3, Tuyệt chiêu cấp 1, Tuyệt chiêu cấp 2 }; thứ tự loài Mèo, Chim, Rắn, Hổ, Rồng × hệ Lửa, Nước, Ánh Sáng, Thép, Bóng Tối
        private static readonly float[,] Tuned =
        {
            { 0.779f, 0.760f, 0.720f }, { 0.749f, 1.197f, 1.146f }, { 1.116f, 1.366f, 1.098f }, { 1.078f, 1.188f, 1.147f }, { 0.870f, 1.289f, 1.318f },   // Mèo
            { 0.709f, 1.195f, 0.862f }, { 0.838f, 1.169f, 1.296f }, { 1.101f, 1.384f, 1.201f }, { 1.338f, 1.450f, 1.433f }, { 1.061f, 1.352f, 1.332f },   // Chim
            { 0.985f, 1.127f, 1.157f }, { 0.700f, 1.025f, 1.144f }, { 1.059f, 1.219f, 1.068f }, { 1.079f, 0.864f, 1.039f }, { 0.841f, 1.154f, 1.129f },   // Rắn
            { 0.971f, 0.932f, 1.124f }, { 0.987f, 0.947f, 1.084f }, { 1.326f, 0.875f, 0.916f }, { 1.200f, 0.805f, 0.719f }, { 0.958f, 1.222f, 1.279f },   // Hổ
            { 0.948f, 1.078f, 0.977f }, { 1.054f, 0.700f, 0.799f }, { 1.266f, 0.994f, 0.951f }, { 1.284f, 0.888f, 0.933f }, { 1.253f, 0.871f, 0.845f },   // Rồng
        };

        // ================================================================== số liệu 25 dạng (5 loài đã làm đẹp × 5 hệ)

        private static Dictionary<int, FormSkillSet> Build()
        {
            var d = new Dictionary<int, FormSkillSet>();

            void Add(Species s, BattleElement e, SkillSpec s1, SkillSpec s2, SkillSpec s3, SkillSpec u1, SkillSpec u2, GuardSpec g)
            {
                var set = new FormSkillSet
                {
                    Species = s, Element = e, FormName = SpeciesForms.Get(s, (AdultForm)(int)e).Name, Ultimate1 = u1, Ultimate2 = u2, Guard = g,
                    PowerScale = TunedScale(s, e, 0), UltScale1 = TunedScale(s, e, 1), UltScale2 = TunedScale(s, e, 2),
                };
                set.Specials[0] = s1;
                set.Specials[1] = s2;
                set.Specials[2] = s3;
                d[Key(s, e)] = set;
            }

            const BattleElement Fire = BattleElement.Fire, Water = BattleElement.Water, Light = BattleElement.Light,
                                Steel = BattleElement.Steel, Shadow = BattleElement.Shadow;

            // Thế thủ chung theo hệ (số giống bộ chiêu chung để các hệ vẫn cân nhau), tên + lời kể theo dạng.
            GuardSpec FireGuard(string name, string story, float parry = 0.2f) =>
                new GuardSpec { Name = name, Story = story, ParryWindow = parry, BurnAttackerSeconds = 2.5f, BurnPerSecond = 0.3f };
            GuardSpec WaterGuard(string name, string story, float heal = 0.025f, float parry = 0.2f) =>
                new GuardSpec { Name = name, Story = story, ParryWindow = parry, HealOnBlock = heal };
            GuardSpec LightGuard(string name, string story, float reflect = 0.35f, float parry = 0.2f) =>
                new GuardSpec { Name = name, Story = story, ParryWindow = parry, Reflect = reflect };
            GuardSpec SteelGuard(string name, string story, float block = 0.06f, float after = 0.7f) =>
                new GuardSpec { Name = name, Story = story, Seconds = 0.8f, BlockFactor = block, ArmorAfterSeconds = 2.5f, ArmorAfterFactor = after };
            GuardSpec ShadowGuard(string name, string story) =>
                new GuardSpec { Name = name, Story = story, ParryWindow = 0.32f, BlockFactor = 0.15f, EvadeCounter = true };

            // ---------------------------------------------------------------- MÈO: vuốt nhiều nhát → xoay đuôi → vồ
            Add(Species.Cat, Fire,
                new SkillSpec { Name = "Vuốt Lửa", Motion = M.DoubleClaw, Look = L.ClawSlash, Windup = 0.35f, Power = 0.72f, Hits = 3, HitGap = 0.09f, BurnSeconds = 2.5f, BurnPerSecond = 0.18f, CritBonus = 10f,
                                Story = "Cào liền 3 vuốt lửa, trúng là bén lửa." },
                new SkillSpec { Name = "Đuôi Hỏa Luân", Motion = M.Spin, Look = L.FireTornado, Windup = 0.42f, Power = 0.6f, Hits = 4, HitGap = 0.13f, HitsAir = true, BurnSeconds = 2f, BurnPerSecond = 0.15f,
                                Story = "Xoay tròn, đuôi lửa vẽ thành vòng lửa cuốn cả đối thủ đang nhảy." },
                new SkillSpec { Name = "Vồ Hỏa Ngục", Motion = M.Pounce, Look = L.PounceImpact, Windup = 0.45f, Power = 2.6f, GuardBreak = true, BurnSeconds = 2.5f, BurnPerSecond = 0.22f,
                                Story = "Bật cao vồ xuống, đất nổ tung lửa — đỡ cũng không kịp." },
                new SkillSpec { Name = "Cửu Mạng Hỏa Miêu", Motion = M.Roar, Look = L.Clones, Windup = 0.7f, Power = 1.05f, Hits = 3, HitGap = 0.15f, BurnSeconds = 3f, BurnPerSecond = 0.2f, Heal = 0.08f,
                                Story = "9 linh hồn mèo lửa lao ra cào, bé hồi lại 1 mạng." },
                new SkillSpec { Name = "Hỏa Ngục Cửu Trùng", Motion = M.Roar, Look = L.Clones, Windup = 0.7f, Power = 1.3f, Hits = 3, HitGap = 0.15f, BurnSeconds = 4f, BurnPerSecond = 0.25f, Heal = 0.1f,
                                Story = "9 tầng lửa địa ngục bùng lên quanh đối thủ." },
                FireGuard("Lông Lửa Dựng", "Xù lông dựng đứng thành ngọn lửa: ai đánh trúng là bỏng tay.", 0.24f));
            Add(Species.Cat, Water,
                new SkillSpec { Name = "Vuốt Bọt Nước", Motion = M.DoubleClaw, Look = L.ClawSlash, Windup = 0.36f, Power = 1.05f, Hits = 2, HitGap = 0.1f, SlowSeconds = 3f,
                                Story = "2 vuốt nước bắn tung bọt, đối thủ ướt sũng chậm hẳn lại." },
                new SkillSpec { Name = "Trăng Nước Xoáy", Motion = M.Spin, Look = L.WaterVortex, Windup = 0.42f, Power = 1.95f, SlowSeconds = 2.5f, Undodgeable = true, HitsAir = true,
                                Story = "Xoay tròn như vầng trăng in đáy nước, hút đối thủ vào giữa." },
                new SkillSpec { Name = "Mèo Lướt Sóng", Motion = M.Pounce, Look = L.WaterJet, Windup = 0.45f, Power = 2.6f, Knockback = true, SlowSeconds = 3f, HitsAir = true,
                                Story = "Cưỡi trên ngọn sóng lao tới, hất văng đối thủ." },
                new SkillSpec { Name = "Thủy Nguyệt Triều", Motion = M.Roar, Look = L.Tsunami, Windup = 0.7f, Power = 3.33f, Heal = 0.15f,
                                Story = "Gọi thủy triều dưới trăng cuốn đối thủ, nước mát hồi máu cho bé." },
                new SkillSpec { Name = "Hải Nguyệt Đại Triều", Motion = M.Roar, Look = L.Tsunami, Windup = 0.7f, Power = 3.91f, Heal = 0.17f,
                                Story = "Cả biển nước dâng lên theo trăng rằm." },
                WaterGuard("Bọt Nước Ôm", "Cuộn mình trong bong bóng nước: đỡ được là mát lành, hồi chút máu.", 0.025f, 0.24f));
            Add(Species.Cat, Light,
                new SkillSpec { Name = "Vuốt Sao Băng", Motion = M.DoubleClaw, Look = L.ClawSlash, Windup = 0.34f, Power = 0.86f, Hits = 2, HitGap = 0.09f, Unparryable = true, HitsAir = true,
                                Story = "2 vuốt sáng như sao băng, nhanh tới mức không phản đòn kịp." },
                new SkillSpec { Name = "Mắt Mèo Thần", Motion = M.Gaze, Look = L.Prism, Windup = 0.38f, Power = 0.72f, Hits = 3, HitGap = 0.1f, HitsAir = true, CritBonus = 15f,
                                Story = "Mắt mèo lóe sáng bắn ra 3 tia, nhắm trúng chỗ hiểm." },
                new SkillSpec { Name = "Thánh Quang Trảo", Motion = M.Pounce, Look = L.Pillar, Windup = 0.5f, Power = 2.4f, StunSeconds = 0.6f, StunAs = StunLook.Blind, HitsAir = true,
                                Story = "Vồ xuống kèm cột sáng từ trời, đối thủ chói mắt đứng sững." },
                new SkillSpec { Name = "Thiên Miêu Giáng Thế", Motion = M.Roar, Look = L.Judgement, Windup = 0.7f, Power = 2.9f, StunSeconds = 1f, StunAs = StunLook.Blind,
                                Story = "Mèo thần trên trời giáng xuống phán xử." },
                new SkillSpec { Name = "Thánh Miêu Thiên Quang", Motion = M.Roar, Look = L.Heaven, Windup = 0.7f, Power = 3.3f, StunSeconds = 1.1f, StunAs = StunLook.Blind, Heal = 0.05f,
                                Story = "Ánh sáng thánh khiết phủ kín sân đấu." },
                LightGuard("Hào Quang Mèo", "Vòng hào quang bừng sáng: đòn đánh vào bị dội ngược lại.", 0.35f, 0.24f));
            Add(Species.Cat, Steel,
                new SkillSpec { Name = "Trảo Thép", Motion = M.DoubleClaw, Look = L.ClawSlash, Windup = 0.36f, Power = 1.05f, Hits = 2, HitGap = 0.1f, Pierce = 0.5f,
                                Story = "2 móng thép xé toạc cả giáp." },
                new SkillSpec { Name = "Lưỡi Thép Xoay", Motion = M.Spin, Look = L.SpinShield, Windup = 0.35f, Power = 1.7f, Knockback = true, ArmorSeconds = 3f, ArmorFactor = 0.6f,
                                Story = "Cuộn tròn thành bánh xe lưỡi thép, hất văng đối thủ rồi giữ giáp." },
                new SkillSpec { Name = "Vồ Thiết Trảo", Motion = M.Pounce, Look = L.PounceImpact, Windup = 0.55f, Power = 2.95f, SuperArmor = true, Pierce = 0.35f,
                                Story = "Vồ xuống bằng 4 móng thép, đánh cũng không làm bé khựng lại." },
                new SkillSpec { Name = "Thiết Miêu Bất Hoại", Motion = M.Roar, Look = L.Fortress, Windup = 0.7f, Power = 2.8f, ArmorSeconds = 5f, ArmorFactor = 0.5f,
                                Story = "Toàn thân hóa thép, đập 1 phát rồi đứng vững như tượng." },
                new SkillSpec { Name = "Kim Cương Bất Hoại", Motion = M.Roar, Look = L.Citadel, Windup = 0.7f, Power = 3.3f, ArmorSeconds = 6f, ArmorFactor = 0.4f,
                                Story = "Lớp thép cứng như kim cương, không gì phá nổi." },
                SteelGuard("Giáp Lông Thép", "Lông dựng thành giáp thép: đỡ lâu, gần như không mất máu."));
            Add(Species.Cat, Shadow,
                new SkillSpec { Name = "Vuốt Bóng Đêm", Motion = M.ClawSwipe, Look = L.Claw, Windup = 0.36f, Power = 1.9f, CritBonus = 40f,
                                Story = "Biến mất trong bóng tối rồi cào 1 vuốt trúng chỗ hiểm." },
                new SkillSpec { Name = "Bóng Mèo Lượn", Motion = M.Spin, Look = L.ShadowTornado, Windup = 0.42f, Power = 0.55f, Hits = 4, HitGap = 0.12f, LifeSteal = 0.3f, HitsAir = true,
                                Story = "Bóng mèo lượn vòng quanh đối thủ, mỗi vòng hút 1 chút máu." },
                new SkillSpec { Name = "Cửu Ảnh Miêu", Motion = M.Pounce, Look = L.Clones, Windup = 0.35f, Power = 1.1f, Hits = 3, HitGap = 0.12f, CritBonus = 30f,
                                Story = "Phân thân thành 3 bóng mèo cùng vồ." },
                new SkillSpec { Name = "Đêm Không Trăng", Motion = M.Gaze, Look = L.BlackHole, Windup = 0.7f, Power = 3.8f, DrainRage = true, LifeSteal = 0.45f,
                                Story = "Nuốt hết ánh sáng quanh đối thủ, hút cả máu lẫn Nộ." },
                new SkillSpec { Name = "Vĩnh Dạ", Motion = M.Gaze, Look = L.Abyss, Windup = 0.7f, Power = 4.45f, DrainRage = true, LifeSteal = 0.5f,
                                Story = "Đêm dài vĩnh viễn phủ xuống sân đấu." },
                ShadowGuard("Ẩn Vào Bóng", "Tan vào bóng của chính mình: phản đòn đúng lúc là né hẳn rồi cào lại chí mạng."));

            // ---------------------------------------------------------------- HỔ: vuốt nặng → gầm → rình rồi vồ; Tuyệt chiêu làm khiếp sợ
            Add(Species.Tiger, Fire,
                new SkillSpec { Name = "Hổ Trảo Viêm", Motion = M.ClawSwipe, Look = L.ClawSlash, Windup = 0.42f, Power = 1.95f, BurnSeconds = 2.5f, BurnPerSecond = 0.2f,
                                Story = "1 vuốt lửa nặng trịch xé gió." },
                new SkillSpec { Name = "Viêm Hống", Motion = M.Roar, Look = L.Roar, Windup = 0.45f, Power = 0.62f, Hits = 4, HitGap = 0.14f, HitsAir = true, BurnSeconds = 2f, BurnPerSecond = 0.15f,
                                Story = "Gầm ra luồng sóng lửa, nhảy lên cũng không thoát." },
                new SkillSpec { Name = "Mãnh Hổ Hạ Sơn", Motion = M.Stalk, Look = L.PounceImpact, Windup = 0.55f, Power = 2.85f, SuperArmor = true, Knockback = true, BurnSeconds = 2f, BurnPerSecond = 0.2f,
                                Story = "Rình sát đất rồi lao xuống như hổ xuống núi, không gì cản nổi." },
                new SkillSpec { Name = "Viêm Vương Nộ Hống", Motion = M.Roar, Look = L.Meteor, Windup = 0.7f, Power = 3f, BurnSeconds = 4f, BurnPerSecond = 0.12f, SlowSeconds = 2f,
                                Story = "Tiếng gầm của vua lửa gọi thiên thạch, đối thủ khiếp sợ chậm hẳn lại." },
                new SkillSpec { Name = "Thiêu Sơn Hổ Vương", Motion = M.Roar, Look = L.MeteorRain, Windup = 0.7f, Power = 1.45f, Hits = 3, HitGap = 0.2f, BurnSeconds = 4f, BurnPerSecond = 0.25f, SlowSeconds = 2f,
                                Story = "Mưa lửa thiêu cả ngọn núi." },
                FireGuard("Bờm Lửa Uy", "Bờm vai bùng cháy: ai đánh vào là bỏng."));
            Add(Species.Tiger, Water,
                new SkillSpec { Name = "Trảo Băng", Motion = M.ClawSwipe, Look = L.ClawSlash, Windup = 0.42f, Power = 2.05f, AfflictKind = DotKind.Frost, AfflictSeconds = 2f, AfflictPerSecond = 0.2f,
                                Story = "Vuốt băng để lại vết giá lạnh, đối thủ cóng người chậm lại." },
                new SkillSpec { Name = "Băng Hống", Motion = M.Roar, Look = L.Roar, Windup = 0.45f, Power = 2f, SlowSeconds = 2.5f, Undodgeable = true, HitsAir = true,
                                Story = "Gầm ra gió tuyết, né cũng không thoát." },
                new SkillSpec { Name = "Hổ Vồ Băng Sơn", Motion = M.Stalk, Look = L.PounceImpact, Windup = 0.55f, Power = 2.6f, Knockback = true, StunSeconds = 0.5f, StunAs = StunLook.Freeze, HitsAir = true,
                                Story = "Vồ xuống như núi băng sụp, đối thủ đông cứng trong chốc lát." },
                new SkillSpec { Name = "Bạch Hổ Phong Tuyết", Motion = M.Roar, Look = L.Deluge, Windup = 0.7f, Power = 3.33f, Heal = 0.15f, SlowSeconds = 2f,
                                Story = "Bão tuyết của bạch hổ, tuyết tan hồi máu cho bé." },
                new SkillSpec { Name = "Băng Sơn Vĩnh Cửu", Motion = M.Roar, Look = L.Deluge, Windup = 0.7f, Power = 3.91f, Heal = 0.17f, SlowSeconds = 2f,
                                Story = "Cả sân đấu đóng băng nghìn năm." },
                WaterGuard("Lông Băng Phủ", "Lông phủ băng mát lạnh: đỡ được là hồi chút máu."));
            Add(Species.Tiger, Light,
                new SkillSpec { Name = "Kim Trảo", Motion = M.ClawSwipe, Look = L.ClawSlash, Windup = 0.4f, Power = 2f, Unparryable = true, HitsAir = true,
                                Story = "Vuốt vàng nhanh như tia nắng, không phản đòn được." },
                new SkillSpec { Name = "Hổ Gầm Kim Quang", Motion = M.Roar, Look = L.Roar, Windup = 0.45f, Power = 0.85f, Hits = 3, HitGap = 0.1f, HitsAir = true, CritBonus = 15f,
                                Story = "Tiếng gầm thành 3 vòng sóng sáng." },
                new SkillSpec { Name = "Kim Hổ Vồ Mồi", Motion = M.Stalk, Look = L.Pillar, Windup = 0.55f, Power = 2.45f, StunSeconds = 0.7f, StunAs = StunLook.Blind, HitsAir = true,
                                Story = "Rình rồi vồ trong cột sáng chói lòa." },
                new SkillSpec { Name = "Vương Giả Sơn Lâm", Motion = M.Roar, Look = L.Judgement, Windup = 0.7f, Power = 3f, StunSeconds = 1f, StunAs = StunLook.Blind,
                                Story = "Uy của chúa sơn lâm: ánh vàng giáng xuống, đối thủ đứng sững." },
                new SkillSpec { Name = "Thiên Hổ Kim Quang", Motion = M.Roar, Look = L.Heaven, Windup = 0.7f, Power = 3.35f, StunSeconds = 1.1f, StunAs = StunLook.Blind, Heal = 0.05f,
                                Story = "Hổ thần bằng ánh sáng hiện lên giữa trời." },
                LightGuard("Kim Quang Hộ Thể", "Ánh vàng bao quanh thân, dội ngược đòn đánh."));
            Add(Species.Tiger, Steel,
                new SkillSpec { Name = "Thiết Trảo Xé", Motion = M.ClawSwipe, Look = L.ClawSlash, Windup = 0.42f, Power = 2.05f, Pierce = 0.5f, AfflictKind = DotKind.Bleed, AfflictSeconds = 2f, AfflictPerSecond = 0.15f,
                                Story = "Móng thép xé rách cả giáp, để lại vết rỉ máu." },
                new SkillSpec { Name = "Thiết Giáp Xung Phong", Motion = M.Tackle, Look = L.SpinShield, Windup = 0.38f, Power = 1.75f, Knockback = true, ArmorSeconds = 3f, ArmorFactor = 0.6f,
                                Story = "Cúi đầu lao tới như xe bọc thép, húc văng rồi giữ giáp." },
                new SkillSpec { Name = "Hổ Vồ Thiết Sơn", Motion = M.Stalk, Look = L.Hammer, Windup = 0.6f, Power = 3.1f, SuperArmor = true, Pierce = 0.3f,
                                Story = "Vồ xuống nặng như núi thép." },
                new SkillSpec { Name = "Thép Hổ Bất Hoại", Motion = M.Roar, Look = L.Fortress, Windup = 0.7f, Power = 2.85f, ArmorSeconds = 5f, ArmorFactor = 0.5f, SlowSeconds = 1.5f,
                                Story = "Gầm vang, vằn thép khép thành giáp kín người." },
                new SkillSpec { Name = "Thiết Sơn Vương", Motion = M.Roar, Look = L.Citadel, Windup = 0.7f, Power = 3.35f, ArmorSeconds = 6f, ArmorFactor = 0.4f, SlowSeconds = 1.5f,
                                Story = "Vua núi thép, không gì lay chuyển." },
                SteelGuard("Vằn Thép Khép", "Vằn thép khép lại thành giáp: đỡ lâu, gần như không mất máu."));
            Add(Species.Tiger, Shadow,
                new SkillSpec { Name = "Huyết Trảo", Motion = M.ClawSwipe, Look = L.Claw, Windup = 0.4f, Power = 1.9f, CritBonus = 35f, AfflictKind = DotKind.Bleed, AfflictSeconds = 2f, AfflictPerSecond = 0.2f,
                                Story = "Vuốt đỏ thẫm trong đêm, trúng là rỉ máu." },
                new SkillSpec { Name = "U Minh Hống", Motion = M.Roar, Look = L.Roar, Windup = 0.45f, Power = 0.55f, Hits = 4, HitGap = 0.12f, LifeSteal = 0.3f, HitsAir = true,
                                Story = "Tiếng gầm từ cõi u minh hút hồn đối thủ." },
                new SkillSpec { Name = "Hổ Ảnh Tập Kích", Motion = M.Stalk, Look = L.Clones, Windup = 0.38f, Power = 1.1f, Hits = 3, HitGap = 0.12f, CritBonus = 30f,
                                Story = "3 bóng hổ từ 3 phía cùng vồ." },
                new SkillSpec { Name = "Nanh U Minh", Motion = M.Bite, Look = L.BlackHole, Windup = 0.7f, Power = 3.5f, DrainRage = true, LifeSteal = 0.45f, SlowSeconds = 1.5f,
                                Story = "Cú cắn từ bóng tối hút cạn máu lẫn Nộ." },
                new SkillSpec { Name = "Hắc Hổ Diệt Thế", Motion = M.Bite, Look = L.Abyss, Windup = 0.7f, Power = 4.05f, DrainRage = true, LifeSteal = 0.5f, SlowSeconds = 1.5f,
                                Story = "Hắc hổ nuốt chửng cả bóng đêm." },
                ShadowGuard("Ẩn Thân Rừng Đêm", "Lẩn vào bóng rừng: phản đòn đúng lúc là né hẳn rồi vồ lại chí mạng."));

            // ---------------------------------------------------------------- CHIM: phi lông → gió cánh → lao bổ; mọi chiêu bắt được đối thủ đang nhảy
            Add(Species.Sparrow, Fire,
                new SkillSpec { Name = "Lông Lửa Phi Tiêu", Motion = M.FeatherVolley, Look = L.FeatherVolley, Windup = 0.32f, Power = 0.62f, Hits = 3, HitGap = 0.08f, HitsAir = true, BurnSeconds = 2f, BurnPerSecond = 0.18f,
                                Story = "Phóng 3 lông vũ cháy rực như phi tiêu." },
                new SkillSpec { Name = "Hỏa Phong Vũ", Motion = M.WingStorm, Look = L.FireTornado, Windup = 0.4f, Power = 0.6f, Hits = 4, HitGap = 0.13f, HitsAir = true, BurnSeconds = 2f, BurnPerSecond = 0.15f,
                                Story = "Đập cánh thành lốc gió lửa." },
                new SkillSpec { Name = "Hỏa Điểu Lao Xuống", Motion = M.TalonDive, Look = L.DiveStrike, Windup = 0.42f, Power = 2.45f, GuardBreak = true, HitsAir = true, BurnSeconds = 2.5f, BurnPerSecond = 0.2f,
                                Story = "Lao xuống như 1 đốm lửa rơi, phá cả thế đỡ." },
                new SkillSpec { Name = "Mưa Lông Lửa", Motion = M.WingStorm, Look = L.MeteorRain, Windup = 0.7f, Power = 1.05f, Hits = 3, HitGap = 0.18f, HitsAir = true, BurnSeconds = 4f, BurnPerSecond = 0.2f,
                                Story = "Bay lên cao rắc mưa lông vũ lửa." },
                new SkillSpec { Name = "Phượng Hoàng Tái Sinh", Motion = M.WingStorm, Look = L.MeteorRain, Windup = 0.7f, Power = 1.45f, Hits = 3, HitGap = 0.18f, HitsAir = true, BurnSeconds = 3f, BurnPerSecond = 0.2f, Heal = 0.06f,
                                Story = "Bùng cháy như phượng hoàng rồi tái sinh, hồi máu." },
                FireGuard("Cánh Lửa Che", "Khép 2 cánh lửa che thân: ai đánh trúng là bỏng."));
            Add(Species.Sparrow, Water,
                new SkillSpec { Name = "Mũi Tên Bói Cá", Motion = M.TalonDive, Look = L.WaterJet, Windup = 0.34f, Power = 1.95f, SlowSeconds = 3f, HitsAir = true, Pierce = 0.15f,
                                Story = "Lao thẳng như bói cá bắt mồi, kéo theo vệt nước." },
                new SkillSpec { Name = "Gió Mưa Băng", Motion = M.WingStorm, Look = L.WaterVortex, Windup = 0.4f, Power = 1.9f, SlowSeconds = 2.5f, Undodgeable = true, HitsAir = true,
                                Story = "Đập cánh gọi gió mưa xoáy, né cũng không thoát." },
                new SkillSpec { Name = "Lông Băng Vũ", Motion = M.FeatherVolley, Look = L.FeatherVolley, Windup = 0.4f, Power = 1f, Hits = 3, HitGap = 0.09f, HitsAir = true, SlowSeconds = 2f,
                                AfflictKind = DotKind.Frost, AfflictSeconds = 2.5f, AfflictPerSecond = 0.18f, Story = "3 lông vũ băng găm vào, đối thủ cóng người." },
                new SkillSpec { Name = "Mưa Rào Mùa Hạ", Motion = M.WingStorm, Look = L.Deluge, Windup = 0.7f, Power = 3.28f, Heal = 0.15f, HitsAir = true,
                                Story = "Gọi cơn mưa rào xối xả, mưa mát hồi máu cho bé." },
                new SkillSpec { Name = "Băng Lam Hải Triều", Motion = M.WingStorm, Look = L.Tsunami, Windup = 0.7f, Power = 3.85f, Heal = 0.17f, HitsAir = true,
                                Story = "Sóng biển xanh biếc dâng theo cánh chim." },
                WaterGuard("Màn Sương Cánh", "Rũ cánh thành màn sương: đỡ được là hồi chút máu.", 0.03f));
            Add(Species.Sparrow, Light,
                new SkillSpec { Name = "Tia Lông Sáng", Motion = M.FeatherVolley, Look = L.Ray, Windup = 0.32f, Power = 1.65f, Unparryable = true, HitsAir = true,
                                Story = "Lông vũ phát sáng phóng đi như tia nắng." },
                new SkillSpec { Name = "Tiếng Hót Thiên Quang", Motion = M.Roar, Look = L.Roar, Windup = 0.4f, Power = 0.7f, Hits = 3, HitGap = 0.1f, HitsAir = true, CritBonus = 15f,
                                Story = "Tiếng hót trong như chuông thành 3 vòng sóng sáng." },
                new SkillSpec { Name = "Thiên Quang Lao Xuống", Motion = M.TalonDive, Look = L.Pillar, Windup = 0.48f, Power = 2.35f, StunSeconds = 0.6f, StunAs = StunLook.Blind, HitsAir = true,
                                Story = "Lao xuống trong cột sáng, đối thủ lóa mắt." },
                new SkillSpec { Name = "Bình Minh Rực Rỡ", Motion = M.WingStorm, Look = L.Judgement, Windup = 0.7f, Power = 3.2f, StunSeconds = 1f, StunAs = StunLook.Blind, HitsAir = true,
                                Story = "Dang cánh như mặt trời mọc, ánh sáng chói lòa cả sân." },
                new SkillSpec { Name = "Thiên Điểu Giáng Lâm", Motion = M.WingStorm, Look = L.Heaven, Windup = 0.7f, Power = 3.25f, StunSeconds = 1.1f, StunAs = StunLook.Blind, Heal = 0.05f, HitsAir = true,
                                Story = "Chim trời giáng xuống trong ánh hào quang." },
                LightGuard("Cánh Sáng Phản Chiếu", "Cánh sáng như gương, dội ngược đòn đánh."));
            Add(Species.Sparrow, Steel,
                new SkillSpec { Name = "Phi Đao Lông Thép", Motion = M.FeatherVolley, Look = L.FeatherVolley, Windup = 0.36f, Power = 0.8f, Hits = 3, HitGap = 0.08f, Pierce = 0.5f, HitsAir = true,
                                Story = "3 lông thép bay ra như phi đao, xuyên cả giáp." },
                new SkillSpec { Name = "Cánh Thép Xoáy", Motion = M.WingStorm, Look = L.SpinShield, Windup = 0.35f, Power = 1.85f, Knockback = true, ArmorSeconds = 3f, ArmorFactor = 0.6f, HitsAir = true,
                                Story = "Xoay cánh thép như cánh quạt, hất văng đối thủ." },
                new SkillSpec { Name = "Mỏ Thép Khoan", Motion = M.TalonDive, Look = L.DiveStrike, Windup = 0.5f, Power = 2.9f, SuperArmor = true, Pierce = 0.35f, HitsAir = true,
                                Story = "Xoáy người lao xuống, mỏ thép khoan thủng mọi thứ." },
                new SkillSpec { Name = "Bão Lông Thép", Motion = M.WingStorm, Look = L.Fortress, Windup = 0.7f, Power = 2.75f, ArmorSeconds = 5f, ArmorFactor = 0.5f, HitsAir = true,
                                Story = "Cơn bão lông thép quây kín đối thủ, bé được giáp." },
                new SkillSpec { Name = "Thiết Vũ Thiên Binh", Motion = M.WingStorm, Look = L.Citadel, Windup = 0.7f, Power = 3.25f, ArmorSeconds = 6f, ArmorFactor = 0.4f, HitsAir = true,
                                Story = "Đạo quân lông thép từ trời giáng xuống." },
                SteelGuard("Lá Chắn Lông Thép", "Xòe lông thép kín người: đỡ lâu, gần như không mất máu."));
            Add(Species.Sparrow, Shadow,
                new SkillSpec { Name = "Mổ Bóng Đêm", Motion = M.Peck, Look = L.Claw, Windup = 0.34f, Power = 0.95f, Hits = 2, HitGap = 0.08f, CritBonus = 35f, HitsAir = true,
                                Story = "Hiện ra từ bóng đêm mổ 2 phát trúng chỗ hiểm." },
                new SkillSpec { Name = "Gió Đêm Hút Hồn", Motion = M.WingStorm, Look = L.ShadowTornado, Windup = 0.4f, Power = 0.55f, Hits = 4, HitGap = 0.12f, LifeSteal = 0.3f, HitsAir = true,
                                Story = "Lốc gió đêm hút máu đối thủ." },
                new SkillSpec { Name = "Bầy Chim Bóng", Motion = M.FeatherVolley, Look = L.Clones, Windup = 0.35f, Power = 1.05f, Hits = 3, HitGap = 0.12f, CritBonus = 30f, HitsAir = true,
                                Story = "Gọi bầy chim bóng lao vào mổ." },
                new SkillSpec { Name = "Đêm Vô Tận", Motion = M.WingStorm, Look = L.BlackHole, Windup = 0.7f, Power = 3.8f, DrainRage = true, LifeSteal = 0.45f, HitsAir = true,
                                Story = "Cánh đêm che kín trời, hút cạn máu lẫn Nộ." },
                new SkillSpec { Name = "Dạ Điểu Hư Vô", Motion = M.WingStorm, Look = L.Abyss, Windup = 0.7f, Power = 4.4f, DrainRage = true, LifeSteal = 0.5f, HitsAir = true,
                                Story = "Chim đêm từ hư vô nuốt mọi ánh sáng." },
                ShadowGuard("Tan Vào Đêm", "Tan vào bóng đêm: phản đòn đúng lúc là né hẳn rồi mổ lại chí mạng."));

            // ---------------------------------------------------------------- RẮN: táp nanh độc → quấn siết → phun / ánh mắt
            Add(Species.Snake, Fire,
                new SkillSpec { Name = "Nanh Dung Nham", Motion = M.CoilStrike, Look = L.VenomFang, Windup = 0.34f, Power = 1.7f, BurnSeconds = 2.5f, BurnPerSecond = 0.2f,
                                AfflictKind = DotKind.Poison, AfflictSeconds = 2.5f, AfflictPerSecond = 0.12f, Story = "Táp bằng nanh nóng như nham thạch: vừa bỏng vừa ngấm độc." },
                new SkillSpec { Name = "Vòng Lửa Siết", Motion = M.Constrict, Look = L.Constrict, Windup = 0.45f, Power = 0.62f, Hits = 4, HitGap = 0.14f, Undodgeable = true, BurnSeconds = 2f, BurnPerSecond = 0.15f,
                                Story = "Quấn quanh đối thủ thành vòng lửa siết chặt, né không thoát." },
                new SkillSpec { Name = "Phun Nham Thạch", Motion = M.Spit, Look = L.Fireball, Windup = 0.38f, Power = 2.35f, BurnSeconds = 3f, BurnPerSecond = 0.25f,
                                Story = "Ngửa cổ phun cục nham thạch đỏ rực." },
                new SkillSpec { Name = "Núi Lửa Thức Giấc", Motion = M.Roar, Look = L.Meteor, Windup = 0.7f, Power = 3f, BurnSeconds = 4f, BurnPerSecond = 0.12f,
                                Story = "Đất nứt, núi lửa dưới chân đối thủ phun trào." },
                new SkillSpec { Name = "Hỏa Xà Phun Trào", Motion = M.Roar, Look = L.MeteorRain, Windup = 0.7f, Power = 1.45f, Hits = 3, HitGap = 0.2f, BurnSeconds = 4f, BurnPerSecond = 0.25f,
                                Story = "3 cột nham thạch phun lên liên tiếp." },
                FireGuard("Vảy Nham Thạch", "Vảy nứt ra nham thạch đỏ: ai đánh vào là bỏng."));
            Add(Species.Snake, Water,
                new SkillSpec { Name = "Nanh Băng", Motion = M.CoilStrike, Look = L.VenomFang, Windup = 0.34f, Power = 1.9f, AfflictKind = DotKind.Frost, AfflictSeconds = 2.5f, AfflictPerSecond = 0.18f,
                                Story = "Nanh băng găm vào, đối thủ cóng người chậm lại." },
                new SkillSpec { Name = "Xoáy Nước Quấn", Motion = M.Constrict, Look = L.WaterVortex, Windup = 0.42f, Power = 1.95f, SlowSeconds = 2.5f, Undodgeable = true, HitsAir = true,
                                Story = "Cuộn thân thành xoáy nước hút đối thủ vào giữa." },
                new SkillSpec { Name = "Phun Băng Tiễn", Motion = M.Spit, Look = L.WaterJet, Windup = 0.45f, Power = 2.6f, Knockback = true, SlowSeconds = 3f, HitsAir = true,
                                Story = "Phun tia nước băng mạnh như vòi rồng, hất văng đối thủ." },
                new SkillSpec { Name = "Lốc Xoáy Ngọc Bích", Motion = M.Constrict, Look = L.Tsunami, Windup = 0.7f, Power = 3.33f, Heal = 0.15f,
                                Story = "Lốc nước xanh ngọc cuốn đối thủ, nước mát hồi máu cho bé." },
                new SkillSpec { Name = "Băng Ngọc Hải Long", Motion = M.Constrict, Look = L.Deluge, Windup = 0.7f, Power = 3.91f, Heal = 0.17f,
                                Story = "Rắn hóa rồng biển, kéo cả đại dương lên." },
                WaterGuard("Lột Xác Băng", "Lột lớp da băng cũ: đỡ được là lành hẳn chỗ đau, hồi máu nhiều hơn.", 0.035f));
            Add(Species.Snake, Light,
                new SkillSpec { Name = "Kim Xà Thiểm", Motion = M.CoilStrike, Look = L.Ray, Windup = 0.32f, Power = 1.7f, Unparryable = true, HitsAir = true,
                                Story = "Phóng tới nhanh như tia chớp vàng, không phản đòn kịp." },
                new SkillSpec { Name = "Vòng Kim Quang", Motion = M.Constrict, Look = L.Prism, Windup = 0.4f, Power = 0.72f, Hits = 3, HitGap = 0.1f, HitsAir = true, CritBonus = 15f,
                                Story = "Cuộn thành vòng vàng bắn ra 3 tia sáng." },
                new SkillSpec { Name = "Ánh Mắt Chói Lòa", Motion = M.Gaze, Look = L.Gaze, Windup = 0.45f, Power = 2.3f, StunSeconds = 0.8f, StunAs = StunLook.Blind, HitsAir = true,
                                Story = "Mắt vàng lóe sáng, đối thủ chói mắt đứng sững." },
                new SkillSpec { Name = "Kim Xà Thăng Thiên", Motion = M.Roar, Look = L.Judgement, Windup = 0.7f, Power = 2.9f, StunSeconds = 1f, StunAs = StunLook.Blind,
                                Story = "Rắn vàng vút lên trời, ánh sáng giáng xuống đối thủ." },
                new SkillSpec { Name = "Thái Dương Kim Xà", Motion = M.Roar, Look = L.Heaven, Windup = 0.7f, Power = 3.3f, StunSeconds = 1.1f, StunAs = StunLook.Blind, Heal = 0.05f,
                                Story = "Cuộn mình thành mặt trời rực rỡ." },
                LightGuard("Vảy Vàng Phản Quang", "Vảy vàng sáng như gương, dội ngược đòn đánh."));
            Add(Species.Snake, Steel,
                new SkillSpec { Name = "Nanh Thép", Motion = M.CoilStrike, Look = L.VenomFang, Windup = 0.34f, Power = 1.95f, Pierce = 0.5f, AfflictKind = DotKind.Poison, AfflictSeconds = 2.5f, AfflictPerSecond = 0.1f,
                                Story = "Nanh thép xuyên giáp, để lại chút nọc độc." },
                new SkillSpec { Name = "Thép Siết", Motion = M.Constrict, Look = L.Constrict, Windup = 0.42f, Power = 1.6f, StunSeconds = 0.45f, StunAs = StunLook.Bind, ArmorSeconds = 3f, ArmorFactor = 0.6f,
                                Story = "Quấn chặt đối thủ bằng thân thép, siết tới mức không cựa nổi." },
                new SkillSpec { Name = "Ánh Mắt Hóa Đá", Motion = M.Gaze, Look = L.Gaze, Windup = 0.55f, Power = 2.5f, StunSeconds = 1f, StunAs = StunLook.Petrify, Pierce = 0.3f,
                                Story = "Nhìn thẳng vào mắt đối thủ: đối thủ hóa đá trong chốc lát." },
                new SkillSpec { Name = "Thạch Xà Vạn Niên", Motion = M.Constrict, Look = L.Fortress, Windup = 0.7f, Power = 2.8f, ArmorSeconds = 5f, ArmorFactor = 0.5f, StunSeconds = 0.5f, StunAs = StunLook.Petrify,
                                Story = "Rắn đá vạn năm: đối thủ hóa đá, bé cứng như thép." },
                new SkillSpec { Name = "Thạch Hóa Thiên Địa", Motion = M.Constrict, Look = L.Citadel, Windup = 0.7f, Power = 3.2f, ArmorSeconds = 5f, ArmorFactor = 0.45f, StunSeconds = 0.5f, StunAs = StunLook.Petrify,
                                Story = "Cả sân đấu hóa đá dưới ánh mắt rắn." },
                SteelGuard("Hóa Đá", "Rắn hóa đá cả thân: đòn nào đập vào cũng như đập vào đá.", 0.05f));
            Add(Species.Snake, Shadow,
                new SkillSpec { Name = "Nanh Kịch Độc", Motion = M.CoilStrike, Look = L.VenomFang, Windup = 0.34f, Power = 1.6f, CritBonus = 30f, AfflictKind = DotKind.Poison, AfflictSeconds = 3f, AfflictPerSecond = 0.25f,
                                Story = "Nọc kịch độc từ bóng tối: trúng là ngấm độc mất máu dần." },
                new SkillSpec { Name = "Độc Vụ", Motion = M.Spit, Look = L.ShadowTornado, Windup = 0.42f, Power = 0.55f, Hits = 4, HitGap = 0.12f, LifeSteal = 0.3f, HitsAir = true,
                                AfflictKind = DotKind.Poison, AfflictSeconds = 2f, AfflictPerSecond = 0.1f, Story = "Phun ra màn sương độc xoáy quanh đối thủ." },
                new SkillSpec { Name = "Ảnh Xà Phân Thân", Motion = M.CoilStrike, Look = L.Clones, Windup = 0.35f, Power = 1.05f, Hits = 3, HitGap = 0.12f, CritBonus = 30f,
                                Story = "3 bóng rắn từ 3 phía cùng táp." },
                new SkillSpec { Name = "Vạn Xà Độc Ảnh", Motion = M.Constrict, Look = L.BlackHole, Windup = 0.7f, Power = 3.35f, DrainRage = true, LifeSteal = 0.45f,
                                AfflictKind = DotKind.Poison, AfflictSeconds = 3f, AfflictPerSecond = 0.12f, Story = "Vạn bóng rắn độc kéo đối thủ vào bóng tối." },
                new SkillSpec { Name = "Độc Long Hư Vô", Motion = M.Constrict, Look = L.Abyss, Windup = 0.7f, Power = 3.95f, DrainRage = true, LifeSteal = 0.5f,
                                AfflictKind = DotKind.Poison, AfflictSeconds = 3f, AfflictPerSecond = 0.12f, Story = "Rồng độc từ hư vô nuốt chửng đối thủ." },
                ShadowGuard("Lẩn Trong Cỏ", "Lẩn vào bóng cỏ: phản đòn đúng lúc là né hẳn rồi táp lại chí mạng."));

            // ---------------------------------------------------------------- RỒNG: phun → lốc cánh / quét đuôi → hơi thở lớn; mạnh nhất, lấy đà lâu nhất
            Add(Species.Dragon, Fire,
                new SkillSpec { Name = "Long Hỏa Cầu", Motion = M.Breath, Look = L.Fireball, Windup = 0.48f, Power = 1.95f, BurnSeconds = 2.5f, BurnPerSecond = 0.22f,
                                Story = "Phun quả cầu lửa rồng to bằng cả cái đầu." },
                new SkillSpec { Name = "Long Quyển Hỏa", Motion = M.WingStorm, Look = L.FireTornado, Windup = 0.48f, Power = 0.66f, Hits = 4, HitGap = 0.14f, HitsAir = true, BurnSeconds = 2f, BurnPerSecond = 0.16f,
                                Story = "Đập 2 cánh lớn cuộn lên lốc lửa." },
                new SkillSpec { Name = "Hơi Thở Rồng Lửa", Motion = M.Breath, Look = L.FireBreath, Windup = 0.36f, Power = 0.54f, Hits = 5, HitGap = 0.16f, BurnSeconds = 2.5f, BurnPerSecond = 0.27f,
                                Story = "Phun luồng lửa dài thiêu rụi mọi thứ trước mặt." },
                new SkillSpec { Name = "Thiên Hỏa Long Nộ", Motion = M.Roar, Look = L.Meteor, Windup = 0.75f, Power = 3.2f, BurnSeconds = 4f, BurnPerSecond = 0.13f,
                                Story = "Rồng gầm lên, thiên thạch lửa từ trời rơi xuống." },
                new SkillSpec { Name = "Diệt Thế Long Viêm", Motion = M.Roar, Look = L.MeteorRain, Windup = 0.75f, Power = 1.55f, Hits = 3, HitGap = 0.2f, BurnSeconds = 4f, BurnPerSecond = 0.27f,
                                Story = "Mưa lửa rồng thiêu cả thế gian." },
                FireGuard("Cánh Lửa Khép", "Khép 2 cánh lửa che thân: ai đánh trúng là bỏng nặng."));
            Add(Species.Dragon, Water,
                new SkillSpec { Name = "Long Châu Thủy", Motion = M.Breath, Look = L.Bubble, Windup = 0.45f, Power = 2.15f, SlowSeconds = 3f,
                                Story = "Phun viên ngọc nước to tròn, đối thủ ướt sũng chậm lại." },
                new SkillSpec { Name = "Long Quyển Thủy", Motion = M.WingStorm, Look = L.WaterVortex, Windup = 0.46f, Power = 2.1f, SlowSeconds = 2.5f, Undodgeable = true, HitsAir = true,
                                Story = "Cuộn mây gọi vòi rồng nước hút đối thủ." },
                new SkillSpec { Name = "Thủy Long Ngâm", Motion = M.Breath, Look = L.BreathStream, Windup = 0.52f, Power = 2.85f, Knockback = true, SlowSeconds = 3f, HitsAir = true,
                                Story = "Rồng ngâm 1 tiếng, luồng nước mạnh như thác đổ." },
                new SkillSpec { Name = "Hô Phong Hoán Vũ", Motion = M.Roar, Look = L.Deluge, Windup = 0.75f, Power = 3.05f, Heal = 0.13f,
                                Story = "Gọi gió gọi mưa, nước trời hồi máu cho bé." },
                new SkillSpec { Name = "Thủy Thần Giáng Thế", Motion = M.Roar, Look = L.Tsunami, Windup = 0.75f, Power = 3.55f, Heal = 0.15f,
                                Story = "Thủy thần hiện ra giữa sóng lớn." },
                WaterGuard("Màn Mưa Rồng", "Màn mưa bao quanh thân rồng: đỡ được là hồi chút máu.", 0.028f));
            Add(Species.Dragon, Light,
                new SkillSpec { Name = "Long Quang Tiễn", Motion = M.Breath, Look = L.Ray, Windup = 0.4f, Power = 1.8f, Unparryable = true, HitsAir = true,
                                Story = "Phun ra mũi tên ánh sáng, không phản đòn được." },
                new SkillSpec { Name = "Thái Dương Luân", Motion = M.TailWhip, Look = L.Prism, Windup = 0.42f, Power = 0.76f, Hits = 3, HitGap = 0.1f, HitsAir = true, CritBonus = 15f,
                                Story = "Quất đuôi vẽ vòng mặt trời, bắn ra 3 tia sáng." },
                new SkillSpec { Name = "Hơi Thở Thái Dương", Motion = M.Breath, Look = L.BreathStream, Windup = 0.52f, Power = 2.5f, StunSeconds = 0.6f, StunAs = StunLook.Blind, HitsAir = true,
                                Story = "Phun luồng sáng chói như mặt trời giữa trưa." },
                new SkillSpec { Name = "Nhật Long Phán Quyết", Motion = M.Roar, Look = L.Judgement, Windup = 0.75f, Power = 3.05f, StunSeconds = 0.8f, StunAs = StunLook.Blind,
                                Story = "Rồng mặt trời phán xử: ánh sáng giáng xuống." },
                new SkillSpec { Name = "Thái Dương Thần Long", Motion = M.Roar, Look = L.Heaven, Windup = 0.75f, Power = 3.45f, StunSeconds = 0.85f, StunAs = StunLook.Blind, Heal = 0.03f,
                                Story = "Thần long bay trước vầng thái dương." },
                LightGuard("Vảy Mặt Trời", "Vảy rồng sáng rực, dội ngược đòn đánh.", 0.37f));
            Add(Species.Dragon, Steel,
                new SkillSpec { Name = "Vảy Thép Phi", Motion = M.WingBuffet, Look = L.Spikes, Windup = 0.48f, Power = 2.15f, Pierce = 0.5f,
                                Story = "Rũ mình phóng ra những vảy thép sắc lẹm." },
                new SkillSpec { Name = "Đuôi Thép Quét", Motion = M.TailWhip, Look = L.TailSweep, Windup = 0.4f, Power = 1.8f, Knockback = true, ArmorSeconds = 3f, ArmorFactor = 0.6f,
                                Story = "Quét đuôi thép sát đất, hất văng đối thủ." },
                new SkillSpec { Name = "Long Trảo Thiết Sơn", Motion = M.BodySlam, Look = L.Hammer, Windup = 0.62f, Power = 3.25f, SuperArmor = true, Pierce = 0.3f,
                                Story = "Đứng dậy giáng vuốt thép xuống như núi đổ." },
                new SkillSpec { Name = "Thiết Long Thành Trì", Motion = M.Roar, Look = L.Fortress, Windup = 0.75f, Power = 2.95f, ArmorSeconds = 4f, ArmorFactor = 0.55f,
                                Story = "Vảy thép khép kín như tường thành." },
                new SkillSpec { Name = "Bất Diệt Thiết Long", Motion = M.Roar, Look = L.Citadel, Windup = 0.75f, Power = 3.45f, ArmorSeconds = 5f, ArmorFactor = 0.5f,
                                Story = "Rồng thép bất diệt, không gì xuyên thủng." },
                SteelGuard("Giáp Vảy Rồng", "Vảy thép xếp lớp: đỡ lâu, gần như không mất máu.", 0.05f, 0.68f));
            Add(Species.Dragon, Shadow,
                new SkillSpec { Name = "Long Ảnh Trảo", Motion = M.ClawSwipe, Look = L.Claw, Windup = 0.45f, Power = 2.05f, CritBonus = 40f,
                                Story = "Vuốt rồng từ bóng tối, trúng chỗ hiểm." },
                new SkillSpec { Name = "Hư Không Quyển", Motion = M.WingStorm, Look = L.ShadowTornado, Windup = 0.46f, Power = 0.58f, Hits = 4, HitGap = 0.12f, LifeSteal = 0.3f, HitsAir = true,
                                Story = "Đập cánh đêm cuộn lốc hư không hút máu." },
                new SkillSpec { Name = "Hơi Thở Hư Vô", Motion = M.Breath, Look = L.BreathStream, Windup = 0.38f, Power = 0.6f, Hits = 5, HitGap = 0.14f, CritBonus = 20f, LifeSteal = 0.2f,
                                Story = "Phun luồng hơi thở hư vô, nuốt cả ánh sáng." },
                new SkillSpec { Name = "Hố Đen Long Tộc", Motion = M.Roar, Look = L.BlackHole, Windup = 0.75f, Power = 3.6f, DrainRage = true, LifeSteal = 0.45f,
                                Story = "Rồng mở hố đen hút cạn máu lẫn Nộ." },
                new SkillSpec { Name = "Hư Không Diệt Thế", Motion = M.Roar, Look = L.Abyss, Windup = 0.75f, Power = 4.2f, DrainRage = true, LifeSteal = 0.5f,
                                Story = "Hư không nuốt trọn sân đấu." },
                ShadowGuard("Cánh Đêm Che", "Khép cánh đêm tan vào bóng tối: phản đòn đúng lúc là né hẳn rồi đánh lại chí mạng."));

            return d;
        }
    }
}
