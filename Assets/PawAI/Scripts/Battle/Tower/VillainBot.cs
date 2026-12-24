namespace PawAI.Battle
{
    /// <summary>
    /// Bé nhiễm bóng ở Leo tháp (tầng thường, tinh anh, trùm): đọc trận và vẽ chiêu như <see cref="BotController"/>, nhưng ra tay dồn dập hơn bot 1vs1.
    /// Trước G69 (24/12/2026) lớp này lo cả chuyện áp sát / lùi / phá vây; giờ bé nào cũng tự áp sát và cào liên tục
    /// (<see cref="DuelSimulation"/> phần Auto) nên không còn cảnh trùm chạy vòng mà không đánh trả.
    /// </summary>
    public sealed class VillainBot : BotController
    {
        public VillainBot(float skill, ulong seed, BotStyle style = BotStyle.Balanced) : base(skill, seed, style)
        {
        }

        protected override float Tempo => 0.85f;
    }
}
