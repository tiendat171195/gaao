using System;

namespace PawAI.Battle
{
    /// <summary>
    /// G60 — đánh theo tay (Dat: "người nào thao tác tốt thì đánh tốt hơn, lực chiến thấp vẫn có thể thắng lực chiến cao").
    /// Luật dùng chung cho Săn quái, 1vs1, Leo tháp (C# thuần, máy chủ biên dịch chung):
    ///  * <b>lướt né</b>: vuốt nhanh 1 hướng, lao đi + không bị trúng đòn lúc lướt (2 lần, hồi dần);
    ///  * <b>né chuẩn</b>: đòn tới đúng lúc vừa lướt (kiểu Witch Time / Perfect Dodge) — thưởng to;
    ///  * <b>đỡ đòn</b>: chạm đúng lúc vùng đỏ lóe vàng (kiểu Parry của Sekiro / Assassin's Creed) — hủy đòn, quái choáng;
    ///  * <b>vẽ ấn chiêu</b>: vẽ đẹp thì chiêu mạnh hơn (kiểu Okami).
    /// Đòn cào thường vẫn tự đánh khi đứng yên (Dat: "Giữ tự cào").
    /// </summary>
    public static class HandPlay
    {
        /// <summary>Hạng nét vẽ ấn: 2 Hoàn hảo, 1 thường, 0 Tạm.</summary>
        public static int RuneGrade(float score, HuntConfig c) => score >= c.RunePerfect ? 2 : score >= c.RuneGood ? 1 : 0;

        /// <summary>Chiêu × bấy nhiêu theo hạng nét vẽ.</summary>
        public static float RunePower(int grade, HuntConfig c) => grade >= 2 ? c.RunePerfectPower : grade == 1 ? 1f : c.RuneRoughPower;

        /// <summary>Chữ hiện trên đầu bé khi vẽ xong ("" = thường, không hiện).</summary>
        public static string RuneLabel(int grade) => grade >= 2 ? "Hoàn hảo!" : grade == 1 ? "" : "Tạm";

        /// <summary>Phần trăm gửi qua mạng (byte): 0 = không có nét vẽ (nút / bot) = thường.</summary>
        public static int GradeByte(int grade) => grade + 1;
        public static int GradeOf(int b) => b <= 0 ? 1 : Math.Min(2, b - 1);

        public static int RollsLeft(Hunter h, HuntConfig c) => Math.Max(0, c.RollCharges - h.RollSpent);

        /// <summary>Lần lướt đang hồi được bao nhiêu (0..1; 1 = đủ lần).</summary>
        public static float Recharge01(Hunter h, HuntConfig c) =>
            h.RollSpent <= 0 ? 1f : 1f - HuntMath.Clamp(h.RollRecharge / Math.Max(0.01f, c.RollRecharge), 0f, 1f);

        public static bool CanRoll(Hunter h, HuntConfig c) =>
            RollsLeft(h, c) > 0 && h.Action != HunterAction.Dead && h.Action != HunterAction.Dash && h.Action != HunterAction.Roll &&
            !(h.Action == HunterAction.Pounce && !h.PounceLanded);

        /// <summary>Bắt đầu lướt theo hướng (x, y) trên bãi (không có hướng = lùi khỏi hướng đang nhìn). false = hết lần lướt / đang bận.</summary>
        public static bool StartRoll(Hunter h, float x, float y, HuntConfig c)
        {
            if (!CanRoll(h, c)) return false;
            float m = (float)Math.Sqrt(x * x + y * y);
            if (m < 1e-3f)
            {
                x = -h.FaceX;
                y = -h.FaceY;
                m = (float)Math.Sqrt(x * x + y * y);
                if (m < 1e-3f)
                {
                    x = 0f;
                    y = -1f;
                    m = 1f;
                }
            }
            if (h.RollSpent <= 0) h.RollRecharge = c.RollRecharge;
            h.RollSpent++;
            h.RollDirX = x / m;
            h.RollDirY = y / m;
            h.RollLeft = c.RollSeconds;
            h.RollT = 0f;
            h.RollPerfect = false;
            h.BiteT = -1f;
            h.LungeLeft = 0f;
            h.FaceX = h.RollDirX;
            h.FaceY = h.RollDirY;
            h.Action = HunterAction.Roll;
            h.ActionT = 0f;
            return true;
        }

        /// <summary>Hồi lần lướt (gọi mỗi bước).</summary>
        public static void Recharge(Hunter h, float dt, HuntConfig c)
        {
            if (h.ParryLock > 0f) h.ParryLock -= dt;
            if (h.RollSpent <= 0) return;
            h.RollRecharge -= dt;
            if (h.RollRecharge > 0f) return;
            h.RollSpent--;
            h.RollRecharge = h.RollSpent > 0 ? c.RollRecharge : 0f;
        }

        /// <summary>Đi 1 bước lướt (bên gọi kẹp trong bãi). true = vẫn đang lướt.</summary>
        public static bool StepRoll(Hunter h, float dt, HuntConfig c)
        {
            if (h.Action != HunterAction.Roll) return false;
            float step = c.RollDistance / Math.Max(0.01f, c.RollSeconds) * Math.Min(dt, Math.Max(0f, h.RollLeft));
            h.X += h.RollDirX * step;
            h.Y += h.RollDirY * step;
            h.RollT += dt;
            h.RollLeft -= dt;
            if (h.RollLeft > 0f) return true;
            h.RollLeft = 0f;
            h.Action = HunterAction.Idle;
            h.ActionT = 0f;
            return false;
        }

        /// <summary>Đòn tới lúc bé vừa lướt (trong PerfectWindow giây đầu, cú lướt này chưa né chuẩn lần nào) => né chuẩn.</summary>
        public static bool JustRolled(Hunter h, HuntConfig c) => h.Rolling && h.RollT <= c.PerfectWindow + 1e-4f && !h.RollPerfect;

        /// <summary>Phản đòn × bao nhiêu.</summary>
        public static float CounterMul(Hunter h, HuntConfig c) => h.CounterPower > 0f ? h.CounterPower : c.CounterBonus;

        /// <summary>Mở phản đòn mạnh (né chuẩn / đỡ đòn): giữ mức cao nhất đang có.</summary>
        public static void ArmCounter(Hunter h, HuntConfig c, float power)
        {
            if (h.CounterLeft <= 0f) h.CounterPower = 0f;
            h.CounterLeft = Math.Max(h.CounterLeft, c.CounterWindow);
            h.CounterPower = Math.Max(h.CounterPower, power);
        }

        /// <summary>Đòn còn bao giây nữa thì ra (gần đúng: tỉ lệ lấy đà còn lại × thời gian lấy đà gốc). -1 = không lấy đà.</summary>
        public static float WindupLeftSeconds(HuntMonster m)
        {
            if (m == null || m.Phase != MonsterPhase.Windup || m.Attack == null || m.WindupLeft01 < 0f) return -1f;
            return m.WindupLeft01 * m.Attack.Windup;
        }

        /// <summary>Vùng đỏ đang lóe vàng: còn ≤ ParryWindow giây là đòn ra.</summary>
        public static bool ParryFlash(HuntMonster m, HuntConfig c)
        {
            float left = WindupLeftSeconds(m);
            return left >= 0f && left <= c.ParryWindow;
        }

        /// <summary>Bản sao chiêu với sức × k (vẽ ấn đẹp / tạm).</summary>
        public static HuntSkillDef Scaled(HuntSkillDef s, float k)
        {
            if (s == null || Math.Abs(k - 1f) < 1e-4f) return s;
            HuntSkillDef copy = s.Copy();
            copy.Power *= k;
            return copy;
        }
    }
}
