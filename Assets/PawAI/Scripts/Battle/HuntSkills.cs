using System;

namespace PawAI.Battle
{
    /// <summary>Hình vùng đánh trên mặt đất: vòng tròn / vệt thẳng / hình quạt (nón).</summary>
    public enum ZoneShape { Circle = 0, Line = 1, Cone = 2 }

    /// <summary>
    /// 1 vùng đánh trên mặt đất (m, mặt phẳng X–Y của bãi rừng). Quái lấy đà thì vẽ vùng đỏ; chiêu của bé rơi xuống thì vẽ vùng vàng.
    /// Circle: tâm (X, Y) + Radius. Line: gốc (X, Y), hướng (DirX, DirY), dài Length, rộng Width. Cone: gốc, hướng, dài Radius, nửa góc HalfAngle (radian).
    /// </summary>
    public struct HuntZone
    {
        public ZoneShape Shape;
        public float X, Y;
        public float DirX, DirY;
        public float Radius;
        public float Length, Width;
        public float HalfAngle;

        public static HuntZone Circle(float x, float y, float radius) =>
            new HuntZone { Shape = ZoneShape.Circle, X = x, Y = y, Radius = radius, DirX = 1f };

        public static HuntZone Line(float x, float y, float dx, float dy, float length, float width)
        {
            Unit(ref dx, ref dy);
            return new HuntZone { Shape = ZoneShape.Line, X = x, Y = y, DirX = dx, DirY = dy, Length = length, Width = width };
        }

        public static HuntZone Cone(float x, float y, float dx, float dy, float length, float halfAngleDeg)
        {
            Unit(ref dx, ref dy);
            return new HuntZone { Shape = ZoneShape.Cone, X = x, Y = y, DirX = dx, DirY = dy, Radius = length, HalfAngle = halfAngleDeg * (float)Math.PI / 180f };
        }

        /// <summary>Thân tròn bán kính `pad` ở (x, y) có chạm vùng không.</summary>
        public bool Touches(float x, float y, float pad) => Distance(x, y) <= pad;

        /// <summary>Khoảng cách từ (x, y) tới mép vùng: âm = đang ở trong (càng âm càng sâu).</summary>
        public float Distance(float x, float y)
        {
            float px = x - X, py = y - Y;
            switch (Shape)
            {
                case ZoneShape.Line:
                {
                    float along = px * DirX + py * DirY;
                    float across = Math.Abs(-px * DirY + py * DirX) - Width * 0.5f;
                    float beyond = along < 0f ? -along : along > Length ? along - Length : 0f;
                    if (beyond <= 0f) return across;
                    return across <= 0f ? beyond : (float)Math.Sqrt(beyond * beyond + across * across);
                }
                case ZoneShape.Cone:
                {
                    float dist = (float)Math.Sqrt(px * px + py * py);
                    if (dist < 1e-4f) return -0.01f;
                    float cos = (px * DirX + py * DirY) / dist;
                    float ang = (float)Math.Acos(Math.Max(-1f, Math.Min(1f, cos)));
                    float outArc = dist - Radius;
                    if (ang <= HalfAngle) return Math.Max(outArc, -Math.Min(Radius - dist, dist * (float)Math.Sin(HalfAngle - ang)));
                    float side = dist * (float)Math.Sin(Math.Min(ang - HalfAngle, (float)Math.PI * 0.5f));
                    return Math.Max(side, outArc);
                }
                default:
                    return (float)Math.Sqrt(px * px + py * py) - Radius;
            }
        }

        private static void Unit(ref float dx, ref float dy)
        {
            float m = (float)Math.Sqrt(dx * dx + dy * dy);
            if (m < 1e-5f)
            {
                dx = 1f;
                dy = 0f;
                return;
            }
            dx /= m;
            dy /= m;
        }
    }

    /// <summary>Kiểu hình chiêu của bé khi săn (View vẽ theo): đòn thường + chiêu hệ + Tuyệt chiêu.</summary>
    public enum HuntLook
    {
        Bite = 0, Bolt = 1,
        Fireball = 2, FireBreath = 3, Meteor = 4,
        Bubble = 5, WaterJet = 6, Tsunami = 7,
        Ray = 8, Pillar = 9, Judgement = 10,
        Spikes = 11, Hammer = 12, Fortress = 13,
        Claw = 14, Clones = 15, BlackHole = 16,
        Shockwave = 17,

        // Phase 24: đòn theo loài (tự đánh sát bên + nút Vồ) — xem HuntSpecies
        Swipe = 18, Peck = 19, PounceSlam = 20, Tackle = 21, TailSweep = 22, Stomp = 23, TalonDive = 24, WingGust = 25, Coil = 26,
    }

    /// <summary>Chiêu tác động thế nào: đạn bay / vệt thẳng / hình quạt / rơi xuống chỗ quái / quanh mình / lướt chém / hố hút.</summary>
    public enum HuntSkillForm { Projectile = 0, Line = 1, Cone = 2, AtTargets = 3, AroundSelf = 4, Dash = 5, Vortex = 6 }

    /// <summary>1 chiêu của bé khi săn (đạn hệ tự bắn, chiêu hệ nút V, Tuyệt chiêu nút Z).</summary>
    public sealed class HuntSkillDef
    {
        public string Name;
        public HuntLook Look;
        public HuntSkillForm Form;

        /// <summary>Phase 25: kiểu vẽ riêng theo Loài × Hệ (None = kiểu chung của hệ). Chỉ là hình, không đổi luật.</summary>
        public MoveStyle Style;

        /// <summary>Hệ của đòn (khắc hệ, Phase 24). None = không theo hệ (cắn, vồ). HuntSimulation gán theo hệ của bé.</summary>
        public BattleElement Element;

        /// <summary>Sức mỗi lần trúng (nhân vào công thức sát thương như đòn cắn = 1,15).</summary>
        public float Power;
        public float Cooldown;

        /// <summary>Kích thước: bán kính nổ / vùng tròn, dài + rộng vệt, nửa góc quạt (độ).</summary>
        public float Radius, Length, Width, HalfAngle;

        /// <summary>Số đạn / số chỗ rơi / số nhịp (phun lửa 5 nhịp); tỏa đạn bao nhiêu độ.</summary>
        public int Count = 1;
        public float Spread;

        /// <summary>Tung xong bao lâu thì trúng (cột sáng, búa, thiên thạch); các lần cách nhau Gap giây.</summary>
        public float Delay, Gap;

        /// <summary>Đạn: tốc độ (m/s), xuyên được bao nhiêu con. Lướt: tốc độ + quãng lướt (Length).</summary>
        public float Speed;
        public int Pierce;

        public float BurnSeconds, BurnPower, SlowSeconds, StunSeconds, Knockback, CritBonus, Heal, LifeSteal;

        /// <summary>Hố đen: hút quái trong bán kính Length về tâm trong PullSeconds giây rồi nổ (Radius).</summary>
        public float PullSeconds;

        /// <summary>Đạn thép: bỏ qua bấy nhiêu phần phòng thủ của quái.</summary>
        public float ArmorPierce;

        /// <summary>Pháo đài thép: tung xong bé có giáp (nhận đòn × ArmorFactor) bấy nhiêu giây.</summary>
        public float ArmorSeconds, ArmorFactor = 1f;
    }

    /// <summary>Thế thủ hệ khi săn (nút thủ, từ Teen): bật lên bấy nhiêu giây.</summary>
    public sealed class HuntDefenseDef
    {
        public string Name;
        public float Seconds, Cooldown;

        /// <summary>Đòn nhận × DamageTaken (giáp thép 0,2).</summary>
        public float DamageTaken = 1f;

        /// <summary>Màn nước: khiên đỡ bằng bấy nhiêu phần máu tối đa + hồi ngay HealFrac.</summary>
        public float ShieldFrac, HealFrac;

        /// <summary>Lá chắn sáng: chặn đạn + dội lại bấy nhiêu phần đòn cận chiến.</summary>
        public bool BlockShots;
        public float Reflect;

        /// <summary>Ẩn mình: quái mất dấu (thôi lấy đà), bé chạy nhanh hơn, đòn kế chí mạng.</summary>
        public bool Invisible;
        public float MoveBoost = 1f;

        /// <summary>Vòng lửa: đốt quái quanh mình (bán kính, sức mỗi nhịp, mỗi bao giây, đốt thêm bao giây).</summary>
        public float AuraRadius, AuraPower, AuraEvery, AuraBurn;
    }

    /// <summary>
    /// Bộ chiêu khi săn theo hệ + giai đoạn (Phase 11.3) — cùng tên với chiêu PvP (Phase 20: tên chiêu riêng của dạng Loài × Hệ, FormSkills) cho dễ nhớ:
    ///  Baby: chạy + tự lao tới cắn. Child: + tự bắn đạn hệ + nút chiêu hệ cấp 1. Teen: + nút thủ hệ.
    ///  Adult: chiêu hệ cấp 2 + nút Tuyệt chiêu (cần đầy Nộ). Ultimate: Tuyệt chiêu cấp 2.
    /// </summary>
    public static class HuntSkills
    {
        /// <summary>Đạn hệ tự bắn khi đứng yên (từ Child). null = chưa có (Baby / chưa có hệ): chỉ tự lao tới cắn.</summary>
        public static HuntSkillDef Bolt(BattleKit kit)
        {
            if (!kit.HasSpecial || kit.Element == BattleElement.None) return null;
            var b = new HuntSkillDef { Name = "Đạn " + ElementSkills.ElementName(kit.Element), Look = HuntLook.Bolt, Form = HuntSkillForm.Projectile, Power = 0.9f, Speed = 10f, Radius = 0.25f };
            switch (kit.Element)
            {
                case BattleElement.Fire: b.BurnSeconds = 1.5f; b.BurnPower = 0.12f; break;
                case BattleElement.Water: b.SlowSeconds = 1f; break;
                case BattleElement.Light: b.Pierce = 1; b.Speed = 14f; break;
                case BattleElement.Steel: b.ArmorPierce = 0.4f; b.Power = 0.95f; break;
                case BattleElement.Shadow: b.CritBonus = 15f; break;
            }
            return b;
        }

        /// <summary>Chiêu hệ (nút V): cấp 1 từ Child, cấp 2 từ Adult. null = chưa mở.</summary>
        public static HuntSkillDef Special(BattleKit kit)
        {
            HuntSkillDef d = SpecialRule(kit);
            if (d != null) d.Style = MoveStyles.For(kit, kit.SpecialLevel >= 2 ? 1 : 0);
            return d;
        }

        private static HuntSkillDef SpecialRule(BattleKit kit)
        {
            if (!kit.HasSpecial) return null;
            bool big = kit.SpecialLevel >= 2;
            string name = FormSkills.Special(kit, kit.SpecialLevel >= 2 ? 2 : 0)?.Name ?? "Chiêu riêng";   // Phase 20: tên chiêu của dạng Loài × Hệ
            switch (kit.Element)
            {
                case BattleElement.Fire:
                    return big
                        ? new HuntSkillDef { Name = name, Look = HuntLook.FireBreath, Form = HuntSkillForm.Cone, Power = 0.85f, Radius = 3.4f, HalfAngle = 32f, Count = 5, Gap = 0.16f, Delay = 0.12f, Cooldown = 6f, BurnSeconds = 3f, BurnPower = 0.2f }
                        : new HuntSkillDef { Name = name, Look = HuntLook.Fireball, Form = HuntSkillForm.Projectile, Power = 2.4f, Radius = 1.5f, Speed = 9f, Cooldown = 5.5f, BurnSeconds = 3f, BurnPower = 0.18f };
                case BattleElement.Water:
                    return big
                        ? new HuntSkillDef { Name = name, Look = HuntLook.WaterJet, Form = HuntSkillForm.Line, Power = 2.8f, Length = 6f, Width = 1.1f, Delay = 0.25f, Cooldown = 6f, Knockback = 1.6f, SlowSeconds = 3f }
                        : new HuntSkillDef { Name = name, Look = HuntLook.Bubble, Form = HuntSkillForm.Projectile, Power = 2f, Radius = 1.7f, Speed = 7f, Cooldown = 5.5f, SlowSeconds = 3f };
                case BattleElement.Light:
                    return big
                        ? new HuntSkillDef { Name = name, Look = HuntLook.Pillar, Form = HuntSkillForm.AtTargets, Power = 2.6f, Radius = 1.2f, Count = 3, Delay = 0.5f, Gap = 0.08f, Cooldown = 6.5f, StunSeconds = 1.2f }
                        : new HuntSkillDef { Name = name, Look = HuntLook.Ray, Form = HuntSkillForm.Line, Power = 2.3f, Length = 7f, Width = 0.65f, Delay = 0.15f, Cooldown = 5f };
                case BattleElement.Steel:
                    return big
                        ? new HuntSkillDef { Name = name, Look = HuntLook.Hammer, Form = HuntSkillForm.AtTargets, Power = 3.4f, Radius = 1.7f, Count = 1, Delay = 0.45f, Cooldown = 6f, StunSeconds = 0.8f }
                        : new HuntSkillDef { Name = name, Look = HuntLook.Spikes, Form = HuntSkillForm.Projectile, Power = 1.45f, Count = 3, Spread = 14f, Speed = 12f, Pierce = 2, Radius = 0.3f, Cooldown = 5f, ArmorPierce = 0.5f };
                case BattleElement.Shadow:
                    return big
                        ? new HuntSkillDef { Name = name, Look = HuntLook.Clones, Form = HuntSkillForm.AtTargets, Power = 1.9f, Radius = 0.85f, Count = 3, Delay = 0.1f, Gap = 0.12f, Cooldown = 5.5f, CritBonus = 30f }
                        : new HuntSkillDef { Name = name, Look = HuntLook.Claw, Form = HuntSkillForm.Dash, Power = 2.2f, Length = 3.6f, Width = 1.1f, Speed = 14f, Cooldown = 5f, CritBonus = 40f };
                default:
                    return new HuntSkillDef { Name = name, Look = HuntLook.Shockwave, Form = HuntSkillForm.AroundSelf, Power = 2f, Radius = 2f, Delay = 0.2f, Cooldown = 6f, Knockback = 1f };
            }
        }

        /// <summary>Thế thủ hệ (nút thủ): từ Teen. null = chưa mở.</summary>
        public static HuntDefenseDef Defense(BattleKit kit)
        {
            if (!kit.ElementGuard) return null;
            string name = FormSkills.Guard(kit, true).Name;
            switch (kit.Element)
            {
                case BattleElement.Fire: return new HuntDefenseDef { Name = name, Seconds = 3f, Cooldown = 9f, DamageTaken = 0.6f, AuraRadius = 1.6f, AuraPower = 0.55f, AuraEvery = 0.4f, AuraBurn = 1.5f };
                case BattleElement.Water: return new HuntDefenseDef { Name = name, Seconds = 4f, Cooldown = 9f, ShieldFrac = 0.25f, HealFrac = 0.08f };
                case BattleElement.Light: return new HuntDefenseDef { Name = name, Seconds = 2.5f, Cooldown = 8f, DamageTaken = 0.5f, BlockShots = true, Reflect = 0.6f };
                case BattleElement.Steel: return new HuntDefenseDef { Name = name, Seconds = 3.5f, Cooldown = 9f, DamageTaken = 0.2f };
                case BattleElement.Shadow: return new HuntDefenseDef { Name = name, Seconds = 1.6f, Cooldown = 7f, Invisible = true, MoveBoost = 1.35f };
                default: return null;
            }
        }

        /// <summary>Tuyệt chiêu (nút Z, cần đầy Nộ): cấp 1 từ Adult, cấp 2 ở Ultimate. null = chưa mở.</summary>
        public static HuntSkillDef Ultimate(BattleKit kit)
        {
            HuntSkillDef d = UltimateRule(kit);
            if (d != null) d.Style = MoveStyles.For(kit, 2);
            return d;
        }

        private static HuntSkillDef UltimateRule(BattleKit kit)
        {
            if (!kit.HasUltimate) return null;
            bool big = kit.UltimateLevel >= 2;
            string name = FormSkills.Ultimate(kit, kit.UltimateLevel).Name;
            switch (kit.Element)
            {
                case BattleElement.Fire:
                    return new HuntSkillDef { Name = name, Look = HuntLook.Meteor, Form = HuntSkillForm.AtTargets, Power = big ? 3.2f : 3.4f, Radius = 1.6f, Count = big ? 8 : 4, Delay = 0.6f, Gap = big ? 0.09f : 0.12f, BurnSeconds = 3f, BurnPower = 0.2f };
                case BattleElement.Water:
                    return new HuntSkillDef { Name = name, Look = HuntLook.Tsunami, Form = HuntSkillForm.AroundSelf, Power = big ? 3.4f : 2.9f, Radius = 5.5f, Delay = 0.45f, Knockback = 2.5f, Heal = big ? 0.2f : 0.15f, SlowSeconds = 3f };
                case BattleElement.Light:
                    return new HuntSkillDef { Name = name, Look = HuntLook.Judgement, Form = HuntSkillForm.AtTargets, Power = big ? 3.3f : 2.9f, Radius = 1.3f, Count = 99, Delay = 0.55f, Gap = 0.05f, StunSeconds = 1.5f, Heal = big ? 0.08f : 0f };
                case BattleElement.Steel:
                    return new HuntSkillDef { Name = name, Look = HuntLook.Fortress, Form = HuntSkillForm.AroundSelf, Power = big ? 3.8f : 3.4f, Radius = big ? 3.4f : 2.8f, Delay = 0.35f, StunSeconds = 0.6f, ArmorSeconds = big ? 6f : 5f, ArmorFactor = big ? 0.4f : 0.5f };
                case BattleElement.Shadow:
                    return new HuntSkillDef { Name = name, Look = HuntLook.BlackHole, Form = HuntSkillForm.Vortex, Power = big ? 4.6f : 4f, Radius = big ? 2.2f : 1.8f, Length = 4.5f, PullSeconds = 1.2f, LifeSteal = 0.4f };
                default:
                    return new HuntSkillDef { Name = name, Look = HuntLook.Shockwave, Form = HuntSkillForm.AroundSelf, Power = 3.2f, Radius = 3f, Delay = 0.35f, Knockback = 1.5f };
            }
        }

        /// <summary>Mô tả ngắn cho thẻ màn / HUD: bé đang đánh được những gì.</summary>
        public static string Describe(BattleKit kit)
        {
            HuntSkillDef v = Special(kit), z = Ultimate(kit);
            HuntDefenseDef d = Defense(kit);
            string s = Bolt(kit) != null ? "Đứng yên: tự bắn đạn " + ElementSkills.ElementName(kit.Element) : "Đứng yên: tự lao tới đánh gần";
            s += v != null ? " · Chiêu: " + v.Name : " · Chiêu hệ mở khi lên Child";
            s += d != null ? " · Thủ: " + d.Name : " · Thủ hệ mở khi lên Teen";
            s += z != null ? " · Tuyệt chiêu: " + z.Name : " · Tuyệt chiêu mở khi lên Adult";
            return s;
        }
    }
}
