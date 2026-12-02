namespace PawFit.Pet
{
    /// <summary>
    /// Thời lượng 6 trò (Phase 12.2) — C# thuần để cả hoạt cảnh cũ (TrickMotion, Unity) lẫn chuyển động thân da liền (CreatureMotion)
    /// và khung giờ "đang bận làm trò" của vườn dùng chung 1 số.
    /// </summary>
    public static class TrickCurves
    {
        public static float Seconds(TrickKind kind)
        {
            switch (kind)
            {
                case TrickKind.Sit: return 1.7f;
                case TrickKind.Spin: return 1.1f;
                case TrickKind.Jump: return 1.05f;
                case TrickKind.Roll: return 1.5f;
                case TrickKind.Bow: return 1.5f;
                default: return 2.4f;
            }
        }
    }
}
