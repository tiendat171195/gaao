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
    }

    /// <summary>
    /// Vồ (nút đòn riêng của loài khi săn, mở từ Baby — Phase 24): nhảy tới quái gần, đòn mạnh của loài.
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
    /// không phải sửa code săn: đòn tự đánh sát bên = đòn nhanh của loài, nút Vồ = đòn mạnh của loài.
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
            if (sp == null) return new HuntMeleeDef { Name = "Cắn", Look = HuntLook.Bite };
            CombatTraits c = SpeciesCatalog.CombatOf(sp.Id, kit.Variant);
            return new HuntMeleeDef
            {
                Name = string.IsNullOrEmpty(sp.QuickName) ? "Cắn" : sp.QuickName,
                Look = LookOf(sp.Quick),
                Hits = Math.Max(1, Math.Min(3, c.QuickHits)),
                PowerMul = c.QuickTotal > 0f ? c.QuickTotal : 1f,
                DotChance = c.QuickDotChance, Dot = c.Dot, DotPerSecond = c.DotPerSecond, DotSeconds = c.DotSeconds,
            };
        }

        /// <summary>Đòn Vồ của loài (nút riêng, mở từ Baby).</summary>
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
