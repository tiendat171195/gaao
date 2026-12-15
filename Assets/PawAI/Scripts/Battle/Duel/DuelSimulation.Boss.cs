namespace PawAI.Battle
{
    /// <summary>Boss bé nhiễm bóng (Leo tháp): giai đoạn, nổi giận, đổi hệ.</summary>
    public sealed partial class DuelSimulation
    {
        /// <summary>Boss đang gầm sang giai đoạn mới: đứng yên (true = bỏ qua bước này).</summary>
        private bool UpdateBoss(DuelFighter f, float dt) => false;

        /// <summary>Boss vừa mất máu: sang giai đoạn / nổi giận / đổi hệ.</summary>
        private void BossHurt(DuelFighter o)
        {
        }
    }
}
