using System;
using PawAI.Pet;

namespace PawAI.Battle
{
    /// <summary>1 chiêu thêm bé mang vào trận (G96), ngoài 4 đòn gốc Vồ / chiêu hệ / khiên hệ / Tuyệt chiêu.</summary>
    public sealed class DuelMove
    {
        public SkillInfo Info;

        /// <summary>Số liệu đòn (null: chiêu không ra đòn — khiên lá, hồi máu, bốn lá...).</summary>
        public HuntSkillDef Def;

        /// <summary>Còn bao giây mới dùng lại được.</summary>
        public float Cd;
    }

    /// <summary>Bẫy 1 bé đặt trên sân 1vs1 / Leo tháp: đối thủ bước vào (sau khi bẫy lên xong) thì sập.</summary>
    public sealed class DuelTrap
    {
        public int Id, Owner;
        public SkillId Skill;
        public float X, Y, Radius, Left, Arm;
        public bool Alive = true;
    }

    /// <summary>
    /// Bảng 20 chiêu (<see cref="SkillBook"/>) khi đấu 1vs1 / Leo tháp (G96): 4 chiêu đi theo 4 đòn gốc đã cân bằng từng hệ (V = Vồ, con cá = chiêu hệ, ∞ = khiên hệ,
    /// ngôi sao = Tuyệt chiêu), 16 chiêu còn lại có số riêng ở đây. Mỗi bé mang tối đa 6 chiêu (<see cref="BattleKit.Moves"/>); Moves = 0 là bộ 4 đòn cũ theo tuổi.
    /// </summary>
    public static class DuelMoves
    {
        /// <summary>Mã thao tác của chiêu thêm = ExtraBase + SkillId.</summary>
        public const int ExtraBase = 16;

        public static DuelAction ActionOf(SkillId id)
        {
            switch (id)
            {
                case SkillId.None: return DuelAction.None;
                case SkillId.Slam: return DuelAction.Pounce;
                case SkillId.Element: return DuelAction.Skill;
                case SkillId.Guard: return DuelAction.Defend;
                case SkillId.Ultimate: return DuelAction.Ultimate;
                default: return (DuelAction)(ExtraBase + (int)id);
            }
        }

        public static SkillId SkillOf(DuelAction a)
        {
            switch (a)
            {
                case DuelAction.Pounce: return SkillId.Slam;
                case DuelAction.Skill: return SkillId.Element;
                case DuelAction.Defend: return SkillId.Guard;
                case DuelAction.Ultimate: return SkillId.Ultimate;
                default: return (int)a > ExtraBase ? (SkillId)((int)a - ExtraBase) : SkillId.None;
            }
        }

        public static bool IsExtra(DuelAction a) => (int)a > ExtraBase;

        /// <summary>Mã thao tác đọc từ mạng có nghĩa không.</summary>
        public static bool Valid(int a) => a >= 0 && a <= (int)DuelAction.Dodge || a > ExtraBase && a <= ExtraBase + SkillBook.Count && ActionOf((SkillId)(a - ExtraBase)) == (DuelAction)a;

        public static bool IsTrap(SkillId id) => id == SkillId.Thorns || id == SkillId.Net || id == SkillId.Mine;

        /// <summary>Hồi chiêu lúc đấu của đúng bé này (giây; Tuyệt chiêu = 0: đợi đầy Nộ).</summary>
        public static float Wait(SkillId id, BattleKit kit)
        {
            var c = new DuelConfig();
            switch (id)
            {
                case SkillId.Slam: return HuntSpecies.Pounce(kit).Cooldown * c.PounceCooldownMul;
                case SkillId.Element: return (HuntSkills.Special(kit)?.Cooldown ?? 0f) * c.SkillCooldownMul;
                case SkillId.Guard:
                    return (HuntSkills.Defense(kit)?.Cooldown ?? 0f) * DuelConfig.At(kit.Stage >= (int)EvolutionStage.Adult ? c.AdultGuardCooldownMul : c.GuardCooldownMul, kit.Element);
                default: return SkillBook.Get(id)?.DuelCooldown ?? 0f;
            }
        }

        /// <summary>Đòn của chiêu thêm: chiêu chung không hệ, chiêu hệ mang tác dụng của hệ. null = chiêu không ra đòn.</summary>
        public static HuntSkillDef Def(SkillId id, BattleElement e)
        {
            switch (id)
            {
                case SkillId.Bolt:
                    return new HuntSkillDef { Look = HuntLook.Ray, Form = HuntSkillForm.AtTargets, Power = 2.3f, Radius = 0.95f, StunSeconds = 0.25f };
                case SkillId.Toss:
                    return new HuntSkillDef { Look = HuntLook.Shockwave, Form = HuntSkillForm.AtTargets, Power = 1.7f, Radius = 1.1f, StunSeconds = 0.6f, Knockback = 0.6f };
                case SkillId.Gather:
                    return new HuntSkillDef { Look = HuntLook.Swipe, Form = HuntSkillForm.Vortex, Power = 1.7f, Radius = 1.5f, Length = 7f, PullSeconds = 0.75f, SlowSeconds = 2f };
                case SkillId.Flurry:
                    return new HuntSkillDef { Look = HuntLook.Swipe, Form = HuntSkillForm.Cone, Power = 0.72f, Radius = 2.6f, HalfAngle = 45f, Count = 4, Gap = 0.13f };
                case SkillId.Roar:
                    return new HuntSkillDef { Look = HuntLook.Shockwave, Form = HuntSkillForm.AroundSelf, Power = 2.6f, Radius = 2.5f, Knockback = 1.5f, SlowSeconds = 1f };
                case SkillId.Thorns:
                    return new HuntSkillDef { Look = HuntLook.Shockwave, Form = HuntSkillForm.AroundSelf, Power = 2f, Radius = 1.2f, SlowSeconds = 2f };
                case SkillId.Net:
                    return new HuntSkillDef { Look = HuntLook.Shockwave, Form = HuntSkillForm.AroundSelf, Power = 1.4f, Radius = 1.5f, StunSeconds = 0.7f };
                case SkillId.Twister:
                    return SkillBook.Infuse(new HuntSkillDef { Look = SkillBook.FallLook(e), Form = HuntSkillForm.AtTargets, Power = 1.65f, Radius = 1.05f, Count = 4, Gap = 0.26f }, e);
                case SkillId.Mine:
                    return SkillBook.Infuse(new HuntSkillDef { Look = SkillBook.FallLook(e), Form = HuntSkillForm.AroundSelf, Power = 2.5f, Radius = 1.6f }, e);
                case SkillId.Rain:
                    return SkillBook.Infuse(new HuntSkillDef { Look = SkillBook.FallLook(e), Form = HuntSkillForm.AtTargets, Power = 1.7f, Radius = 0.9f, Count = 6, Gap = 0.13f }, e);
                case SkillId.Freeze:
                    return new HuntSkillDef { Look = HuntLook.Shockwave, Form = HuntSkillForm.AtTargets, Power = 3.6f, Radius = 1.6f, Delay = 0.7f, StunSeconds = 1f, SlowSeconds = 2f };
                case SkillId.Spirit:
                    return SkillBook.Infuse(new HuntSkillDef { Look = HuntLook.Swipe, Form = HuntSkillForm.AtTargets, Power = 2.5f, Radius = 1.05f }, e);
                default: return null;
            }
        }
    }

    public sealed partial class DuelConfig
    {
        /// <summary>
        /// G96, chiêu thêm: sức mọi đòn × ExtraPower; hồi máu ngay / cả vòng suối (phần máu tối đa); khiên lá; Bốn Lá; mèo thần đánh mỗi SpiritEvery giây;
        /// bẫy lên trong TrapArm giây, chờ TrapLife giây.
        /// </summary>
        public float ExtraPower = 1f;

        /// <summary>Chiêu thêm của từng hệ × bấy nhiêu (đo bằng `Tools/DuelBalance -- bo`: 5 hệ cùng mang 6 chiêu).</summary>
        public float[] ExtraMul = { 1f, 1.55f, 1.05f, 0.75f, 0.55f, 1.35f };
        public float MendShare = 0.045f, OasisShare = 0.09f, OasisSeconds = 6f, OasisRadius = 2.2f;
        public float LeafSeconds = 2.5f, LeafTaken = 0.7f, LeafShield = 0.01f;
        public float MightSeconds = 8f, MightPower = 1.18f;
        public float SpiritSeconds = 6f, SpiritEvery = 0.7f, SpiritTell = 0.4f;
        public float TrapArm = 0.6f, TrapLife = 7f;

        /// <summary>Máu CẢ 2 bên × bấy nhiêu khi có bên mang chiêu thêm: nhiều chiêu hơn thì gục nhanh hơn, kéo trận về cùng độ dài.</summary>
        public float LoadoutHp = 1.12f;
    }
}
