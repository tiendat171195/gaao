using System;

namespace PawAI.Battle
{
    /// <summary>
    /// Boss bé nhiễm bóng (Leo tháp, tầng 60/70/80/90/100): còn ≤ 66 % máu thì gầm sang giai đoạn 2 (đứng yên + miễn thương
    /// một lúc, đánh mạnh hơn), ≤ 33 % thì nổi giận (chạy nhanh hơn, chiêu / khiên hồi nhanh hơn). Chúa Tể Bóng Đêm (Shifter)
    /// đổi hệ mỗi khi mất thêm 1/5 máu: bộ chiêu đổi theo hệ mới, người chơi phải đổi cách né / khắc.
    /// </summary>
    public sealed partial class DuelSimulation
    {
        /// <summary>Thứ tự đổi hệ của Chúa Tể Bóng Đêm.</summary>
        private static readonly BattleElement[] ShiftOrder =
            { BattleElement.Shadow, BattleElement.Fire, BattleElement.Water, BattleElement.Light, BattleElement.Steel };

        /// <summary>Đánh dấu bé bên `side` là boss (gọi trước bước đầu; quái thì bỏ qua — trùm quái theo MonsterDef).</summary>
        public void SetBoss(int side, DuelBossKind kind)
        {
            DuelFighter f = _f[Side(side)];
            if (f.IsMonster) return;
            f.Boss = kind;
        }

        /// <summary>Hồi chiêu / khiên của boss nổi giận ngắn lại.</summary>
        private float BossCooldown(DuelFighter f) => f.Enraged ? _cfg.BossEnrageCooldown : 1f;

        /// <summary>Boss đang gầm sang giai đoạn mới: đứng yên (true = bỏ qua phần còn lại của bước này).</summary>
        private bool UpdateBoss(DuelFighter f, float dt)
        {
            if (f.Boss == DuelBossKind.None) return false;
            BossHurt(f);   // đốt / độc cũng có thể đẩy boss qua ngưỡng
            if (f.RoarLeft <= 0f) return false;
            f.RoarLeft -= dt;
            Hunter h = f.Body;
            h.BiteT = -1f;
            h.LungeLeft = 0f;
            h.MoveX = h.MoveY = 0f;
            f.VelX = f.VelY = 0f;
            if (h.Action != HunterAction.Cast) SetAction(h, HunterAction.Cast);
            if (f.RoarLeft <= 0f) SetAction(h, HunterAction.Idle);
            return true;
        }

        /// <summary>Boss vừa mất máu: sang giai đoạn / nổi giận / đổi hệ.</summary>
        private void BossHurt(DuelFighter o)
        {
            if (o.Boss == DuelBossKind.None || !o.Alive || IsOver) return;
            Hunter h = o.Body;
            float hp01 = h.Hp / Math.Max(1f, h.MaxHp);
            if (o.BossPhase == 0 && hp01 <= _h.PhaseTwoBelow)
            {
                o.BossPhase = 1;
                o.RoarLeft = _cfg.BossRoarSeconds;
                h.InvulnLeft = Math.Max(h.InvulnLeft, _cfg.BossRoarSeconds);
                h.Atk *= _cfg.BossPhaseTwoAtk;
                o.StunLeft = 0f;
                CancelBurst(o);
                Emit(HuntEventKind.BossPhase, o.Side, -1, 0f, false, h.X, h.Y, 1);
            }
            if (!o.Enraged && hp01 <= _h.EnrageBelow)
            {
                o.Enraged = true;
                o.BossPhase = 2;
                h.SkillCd = Math.Min(h.SkillCd, 0.5f);
                Emit(HuntEventKind.Enrage, o.Side, -1, 0f, false, h.X, h.Y, 0);
            }
            if (o.Boss == DuelBossKind.Shifter)
            {
                int step = Math.Min(ShiftOrder.Length - 1, (int)((1f - hp01) * 5f + 1e-4f));
                if (step > o.ShiftStep)
                {
                    o.ShiftStep = step;
                    Shift(o, ShiftOrder[step]);
                }
            }
        }

        /// <summary>Đổi hệ giữa trận: bộ chiêu dựng lại theo hệ mới (hồi chiêu đang chạy giữ nguyên, khiên đang bật giữ tới hết).</summary>
        private void Shift(DuelFighter f, BattleElement e)
        {
            BattleKit kit = f.Kit.WithElement(e);
            f.Kit = kit;
            f.SkillDef = HuntSkills.Special(kit);
            f.DefenseDef = HuntSkills.Defense(kit);
            f.UltimateDef = HuntSkills.Ultimate(kit);
            f.Melee = HuntSpecies.Melee(kit);
            f.PounceDef = HuntSpecies.Pounce(kit);
            if (f.SkillDef != null) f.SkillDef.Element = e;
            if (f.UltimateDef != null) f.UltimateDef.Element = e;
            Tune(f);
            Emit(HuntEventKind.Shift, f.Side, -1, 0f, false, f.X, f.Y, (int)e);
        }
    }
}
