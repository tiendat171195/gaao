namespace PawAI.Pet
{
    /// <summary>Lúc thân bé chạm / rời đất: màn chơi nghe để phát tiếng đúng khung hình bàn chân đặt xuống (24/12, G73).</summary>
    public enum BodyTouchKind : byte { Step = 0, Jump = 1, Land = 2, Lie = 3, Rise = 4 }

    public readonly struct BodyTouch
    {
        public readonly BodyTouchKind Kind;
        /// <summary>Mạnh nhẹ 0..1 (bước: theo tốc độ; đáp: theo tốc độ rơi).</summary>
        public readonly float Force;
        /// <summary>Chân nào (0 trước trái, 1 trước phải, 2 sau trái, 3 sau phải); −1 = cả thân.</summary>
        public readonly sbyte Paw;

        public BodyTouch(BodyTouchKind kind, float force, int paw = -1)
        {
            Kind = kind;
            Force = force;
            Paw = (sbyte)paw;
        }
    }

    /// <summary>Mặt đất dưới chân bé, chỉ để chọn tiếng bước.</summary>
    public enum StepGround : byte { Grass = 0, Dirt = 1, Stone = 2, Wood = 3, Sand = 4, Leaves = 5, Water = 6 }
}
