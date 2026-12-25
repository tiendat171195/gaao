using System;
using PawAI.Pet;

namespace PawAI.Battle
{
    /// <summary>Đòn tự đánh sát bên khi săn theo loài (mèo cào, gà mổ 2 nhát, rắn cắn có độc...) — thay cho cú cắn chung của mọi loài.</summary>
    public sealed class HuntMeleeDef
    {
        public string Name;
        public HuntLook Look;

        /// <summary>Đánh mấy nhát 1 lần (mổ liên hoàn, cào 2 chân), tổng sức × PowerMul chia đều cho các nhát.</summary>
        public int Hits = 1;
        public float PowerMul = 1f;

        /// <summary>Mỗi nhát có DotChance gây sát thương theo thời gian (chảy máu / độc / băng / lửa).</summary>
        public float DotChance;
        public DotKind Dot = DotKind.Bleed;
        public float DotPerSecond = 0.25f, DotSeconds = 2.5f;

        /// <summary>
        /// Hệ của đòn thường (Dat 13/12: mèo đánh thường luôn cận chiến, kể cả khi đã tiến hóa; lên hệ thì đòn mang hiệu ứng + cách áp sát
        /// theo hệ, chỉ chiêu mới được đánh xa). None = cào lông thường (Baby / chưa có hệ).
        /// </summary>
        public BattleElement Element;

        /// <summary>Hiệu ứng hệ mỗi nhát: đốt (Lửa), làm chậm (Nước), xuyên giáp (Thép), chí mạng + hút máu (Bóng tối), choáng ngắn.</summary>
        public float BurnSeconds, BurnPower, SlowSeconds, ArmorPierce, CritBonus, LifeSteal, StunChance, StunSeconds;

        /// <summary>Nước: nhát cào tóe sóng trúng thêm quái quanh mục tiêu (bán kính, phần sức).</summary>
        public float SplashRadius, SplashShare;

        /// <summary>Hồi đòn × bấy nhiêu (Thép nặng tay chậm hơn chút).</summary>
        public float CooldownMul = 1f;

        /// <summary>Cách áp sát quái để cào: chạy lao, lướt sóng, vệt chớp, húc thép, hay biến vào bóng hiện cạnh quái.</summary>
        public HuntDash Dash = HuntDash.Run;

        /// <summary>Tầm tự áp sát (m, mép tới mép) + tốc độ lao (m/s). 0 = theo HuntConfig (LungeRange / LungeSpeed).</summary>
        public float DashRange, DashSpeed;
    }

    /// <summary>Cách bé tự áp sát quái để đánh thường (hình + luật lao). Blink = biến mất, hiện ngay cạnh quái (Bóng tối).</summary>
    public enum HuntDash { Run = 0, Ember = 1, Glide = 2, Streak = 3, Charge = 4, Blink = 5 }

    /// <summary>
    /// Vồ (đòn riêng của loài ở trận 1vs1 / Leo tháp, có từ Baby — Phase 24): nhảy tới quái gần, đòn mạnh của loài.
    /// Mèo vồ ghim quái xuống, chó húc văng, rồng / rùa quất đuôi xoay tròn quét quanh, đại bàng bổ móng chí mạng, rắn quấn siết choáng lâu...
    /// </summary>
    public sealed class HuntPounceDef
    {
        public string Name;
        public AttackMotion Motion;
        public HuntLook Look;
        public float Power;

        /// <summary>0 = chỉ trúng con bị vồ; &gt; 0 = trúng mọi quái quanh chỗ đáp trong bán kính này.</summary>
        public float Radius;
        public float Knockback;
        public float StunChance, StunSeconds;
        public float CritBonus;
        public float DotChance;
        public DotKind Dot = DotKind.Bleed;
        public float DotPerSecond = 0.25f, DotSeconds = 2.5f;
        public float Cooldown = 3.4f;

        /// <summary>Tầm vồ thêm (m) so với HuntConfig.PounceRange (đại bàng bổ từ xa hơn).</summary>
        public float ExtraRange;
    }

    /// <summary>
    /// Chiêu săn theo LOÀI (Phase 24), đọc từ dữ liệu loài (SpeciesDef: Quick / Heavy + CombatTraits) nên thêm loài mới
    /// không phải sửa code săn: đòn tự đánh sát bên = đòn nhanh của loài, Vồ (1vs1 / Leo tháp) = đòn mạnh của loài.
    /// Không theo loài (thú đời cũ / test) thì cắn + vồ chung.
    /// </summary>
    public static class HuntSpecies
    {
        /// <summary>Hình đòn khi săn theo dáng đòn của loài.</summary>
        public static HuntLook LookOf(AttackMotion m)
        {
            switch (m)
            {
                case AttackMotion.ClawSwipe:
                case AttackMotion.DoubleClaw: return HuntLook.Swipe;
                case AttackMotion.Pounce:
                case AttackMotion.Stalk: return HuntLook.PounceSlam;
                case AttackMotion.Tackle:
                case AttackMotion.BodySlam: return HuntLook.Tackle;
                case AttackMotion.Peck: return HuntLook.Peck;
                case AttackMotion.WingBuffet:
                case AttackMotion.WingStorm:
                case AttackMotion.FeatherVolley: return HuntLook.WingGust;
                case AttackMotion.TalonDive: return HuntLook.TalonDive;
                case AttackMotion.TailWhip:
                case AttackMotion.ShellSpin:
                case AttackMotion.Spin: return HuntLook.TailSweep;
                case AttackMotion.Kick:
                case AttackMotion.HopStomp: return HuntLook.Stomp;
                case AttackMotion.CoilStrike:
                case AttackMotion.Constrict: return HuntLook.Coil;
                default: return HuntLook.Bite;
            }
        }

        /// <summary>Đòn tự đánh sát bên (đứng yên, quái kề bên).</summary>
        public static HuntMeleeDef Melee(BattleKit kit)
        {
            SpeciesDef sp = kit.SpeciesDef;
            HuntMeleeDef d;
            if (sp == null) d = new HuntMeleeDef { Name = "Cắn", Look = HuntLook.Bite };
            else
            {
                CombatTraits c = SpeciesCatalog.CombatOf(sp.Id, kit.Variant);
                d = new HuntMeleeDef
                {
                    Name = string.IsNullOrEmpty(sp.QuickName) ? "Cắn" : sp.QuickName,
                    Look = LookOf(sp.Quick),
                    Hits = Math.Max(1, Math.Min(3, c.QuickHits)),
                    PowerMul = c.QuickTotal > 0f ? c.QuickTotal : 1f,
                    DotChance = c.QuickDotChance, Dot = c.Dot, DotPerSecond = c.DotPerSecond, DotSeconds = c.DotSeconds,
                };
            }
            if (kit.HasSpecial && kit.Element != BattleElement.None) AddElement(d, kit);
            return d;
        }

        /// <summary>
        /// Đòn thường theo hệ (từ Child, mọi dạng tiến hóa): vẫn là cào sát bên, chỉ thêm hiệu ứng + đổi cách áp sát. Đủ bù cho việc
        /// bỏ đạn hệ tự bắn (trước 13/12): tầm tự áp sát xa hơn Baby, nhưng bé phải tới sát mới gây sát thương.
        /// </summary>
        private static void AddElement(HuntMeleeDef d, BattleKit kit)
        {
            d.Element = kit.Element;
            switch (kit.Element)
            {
                case BattleElement.Fire:   // vuốt rực lửa: mỗi nhát đốt cháy, lao tới để lại vệt than hồng
                    d.Name = "Cào Lửa";
                    d.BurnSeconds = 1.5f;
                    d.BurnPower = 0.14f;
                    d.Dash = HuntDash.Ember;
                    d.DashRange = 3.2f;
                    d.DashSpeed = 8.5f;
                    break;
                case BattleElement.Water:   // vuốt sóng: tóe nước trúng thêm quái đứng sát, làm chậm con bị cào; lướt trên sóng tới
                    d.Name = "Cào Sóng";
                    d.SlowSeconds = 0.6f;
                    d.SplashRadius = 0.8f;
                    d.SplashShare = 0.2f;
                    d.Dash = HuntDash.Glide;
                    d.DashRange = 3.2f;
                    d.DashSpeed = 8f;
                    break;
                case BattleElement.Light:   // vuốt chớp: thêm 1 nhát cào nhanh, lóe thành vệt sáng tới quái từ xa hơn
                    d.Name = "Cào Chớp";
                    d.Hits = Math.Min(3, d.Hits + 1);
                    d.PowerMul *= 1.4f;
                    d.Dash = HuntDash.Streak;
                    d.DashRange = 3.8f;
                    d.DashSpeed = 14f;
                    break;
                case BattleElement.Steel:   // trảo thép: nặng tay, xuyên giáp, đôi khi làm quái choáng; húc thẳng tới
                    d.Name = "Cào Thép";
                    d.PowerMul *= 1.15f;
                    d.CooldownMul = 1.15f;
                    d.ArmorPierce = 0.4f;
                    d.StunChance = 0.12f;
                    d.StunSeconds = 0.4f;
                    d.Dash = HuntDash.Charge;
                    d.DashRange = 3f;
                    d.DashSpeed = 9f;
                    break;
                case BattleElement.Shadow:   // vuốt bóng: dễ chí mạng, hút chút máu; tan vào bóng rồi hiện ngay sau lưng quái
                    d.Name = "Cào Bóng";
                    d.CritBonus = 10f;
                    d.LifeSteal = 0.04f;
                    d.Dash = HuntDash.Blink;
                    d.DashRange = 3.4f;
                    break;
            }
        }

        /// <summary>Hiệu ứng hệ của đòn thường, ngắn gọn cho thẻ màn / sổ chiêu.</summary>
        public static string MeleeEffect(HuntMeleeDef d)
        {
            switch (d.Dash)
            {
                case HuntDash.Ember: return "đốt cháy";
                case HuntDash.Glide: return "lướt sóng tới, tóe nước trúng quái đứng cạnh, làm chậm";
                case HuntDash.Streak: return "lóe tới như tia chớp, cào thêm 1 nhát";
                case HuntDash.Charge: return "xuyên giáp, đôi khi làm choáng";
                case HuntDash.Blink: return "hiện ra sau lưng quái, dễ chí mạng, hút chút máu";
                default: return "";
            }
        }

        /// <summary>Đòn Vồ của loài (1vs1 / Leo tháp).</summary>
        public static HuntPounceDef Pounce(BattleKit kit)
        {
            SpeciesDef sp = kit.SpeciesDef;
            AttackMotion motion = sp != null ? sp.Heavy : AttackMotion.Pounce;
            HuntPounceDef d = Template(motion);
            d.Motion = motion;
            d.Look = LookOf(motion);
            if (d.Look == HuntLook.Bite) d.Look = HuntLook.Tackle;   // dáng đòn mạnh lạ (gầm, phun...) thì lao húc
            if (sp == null)
            {
                d.Name = "Vồ";
                return d;
            }
            CombatTraits c = SpeciesCatalog.CombatOf(sp.Id, kit.Variant);
            d.Name = string.IsNullOrEmpty(sp.HeavyName) ? "Vồ" : sp.HeavyName;
            d.Power *= c.HeavyMul > 0f ? c.HeavyMul : 1f;
            if (c.HeavyStunChance > 0f)
            {
                d.StunChance = Math.Max(d.StunChance, c.HeavyStunChance);
                d.StunSeconds = Math.Max(d.StunSeconds, c.StunSeconds);
            }
            if (c.HeavyDotChance > 0f)
            {
                d.DotChance = Math.Max(d.DotChance, c.HeavyDotChance);
                d.Dot = c.Dot;
                d.DotPerSecond = c.DotPerSecond;
                d.DotSeconds = c.DotSeconds;
            }
            return d;
        }

        /// <summary>Số đo chung theo dáng đòn (rồi nhân đặc trưng của loài).</summary>
        private static HuntPounceDef Template(AttackMotion m)
        {
            switch (LookOf(m))
            {
                case HuntLook.PounceSlam: return new HuntPounceDef { Power = 2.6f, StunChance = 1f, StunSeconds = 0.7f, CritBonus = 10f };    // ghim xuống
                case HuntLook.Tackle: return new HuntPounceDef { Power = 2.3f, Radius = 1f, Knockback = 1.4f };                                // húc văng cả đám
                case HuntLook.TailSweep: return new HuntPounceDef { Power = 1.9f, Radius = 1.5f, Knockback = 0.8f };                            // quét tròn
                case HuntLook.Stomp: return new HuntPounceDef { Power = 2.2f, Radius = 1.1f, StunChance = 0.5f, StunSeconds = 0.5f };           // đạp đất
                case HuntLook.TalonDive: return new HuntPounceDef { Power = 2.8f, CritBonus = 25f, ExtraRange = 1f };                           // bổ móng
                case HuntLook.WingGust: return new HuntPounceDef { Power = 1.8f, Radius = 1.4f, Knockback = 1.8f };                             // đập cánh
                case HuntLook.Coil: return new HuntPounceDef { Power = 2f, StunChance = 1f, StunSeconds = 1.2f, DotChance = 1f, Dot = DotKind.Poison }; // quấn siết
                case HuntLook.Swipe: return new HuntPounceDef { Power = 2.4f, DotChance = 0.4f, Dot = DotKind.Bleed };                          // cào mạnh
                default: return new HuntPounceDef { Power = 2.4f, DotChance = 0.3f };                                                           // cắn mạnh
            }
        }
    }

    /// <summary>Khắc hệ khi săn (Phase 24): đòn hệ trúng quái sợ hệ đó đau hơn, quái kháng hệ đó thì nhẹ đi. Cắn / vồ không theo hệ.</summary>
    public static class HuntElements
    {
        /// <summary>+1 = khắc (đau hơn), -1 = bị kháng, 0 = thường.</summary>
        public static int Match(BattleElement attack, MonsterDef def)
        {
            if (attack == BattleElement.None || def == null) return 0;
            if (def.Weak == attack) return 1;
            return def.Resist == attack ? -1 : 0;
        }

        public static float Factor(BattleElement attack, MonsterDef def, HuntConfig cfg)
        {
            int m = Match(attack, def);
            return m > 0 ? cfg.WeakMultiplier : m < 0 ? cfg.ResistMultiplier : 1f;
        }
    }
}
