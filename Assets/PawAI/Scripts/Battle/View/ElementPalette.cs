using UnityEngine;

namespace PawAI.Battle.View
{
    /// <summary>
    /// Bảng màu HDR theo hệ: lõi (sáng nhất) / thân / viền. Lớn hơn 1 => Bloom tỏa sáng.
    /// Body = độ đục của phần thân (lửa cam, nước xanh, khói tím tối) để vẫn rõ màu trên nền trời sáng; lõi + tia lửa luôn cộng sáng.
    /// </summary>
    public readonly struct ElementPalette
    {
        public readonly Color Core, Main, Edge;
        public readonly float Body;

        public ElementPalette(Color core, Color main, Color edge, float body)
        {
            Core = core;
            Main = main;
            Edge = edge;
            Body = body;
        }

        public static readonly ElementPalette Fire = new ElementPalette(new Color(3f, 1.75f, 0.5f), new Color(2.4f, 0.72f, 0.1f), new Color(1.1f, 0.16f, 0.03f), 0.45f);
        public static readonly ElementPalette Water = new ElementPalette(new Color(1.3f, 2.3f, 2.8f), new Color(0.18f, 0.8f, 2.1f), new Color(0.05f, 0.28f, 1.05f), 0.5f);
        public static readonly ElementPalette Light = new ElementPalette(new Color(3.2f, 3f, 2f), new Color(2.6f, 1.8f, 0.45f), new Color(1.2f, 0.7f, 0.12f), 0.18f);
        public static readonly ElementPalette Steel = new ElementPalette(new Color(2.4f, 2.6f, 3f), new Color(1.05f, 1.25f, 1.7f), new Color(2.8f, 1.25f, 0.35f), 0.25f);
        public static readonly ElementPalette Shadow = new ElementPalette(new Color(1.5f, 0.7f, 2.8f), new Color(0.5f, 0.09f, 1.15f), new Color(1.5f, 0.18f, 1.05f), 0.65f);
        public static readonly ElementPalette Plain = new ElementPalette(new Color(2.2f, 2.2f, 2.2f), new Color(0.5f, 1.1f, 2f), new Color(2.2f, 1.5f, 0.4f), 0.25f);
        /// <summary>Bé chưa có hệ ở kiểu "Vẽ đường săn": hồng mèo con, nổi trên cỏ xanh và không lẫn với vùng đỏ cam của quái.</summary>
        public static readonly ElementPalette Kitten = new ElementPalette(new Color(3f, 2.1f, 2.6f), new Color(2.1f, 0.5f, 1.25f), new Color(1.05f, 0.14f, 0.85f), 0.4f);
        public static readonly ElementPalette Rage = new ElementPalette(new Color(3f, 2f, 0.8f), new Color(2.5f, 1.05f, 0.22f), new Color(1.3f, 0.35f, 0.07f), 0.4f);
        public static readonly ElementPalette Heal = new ElementPalette(new Color(1.6f, 2.8f, 1.7f), new Color(0.45f, 2f, 0.9f), new Color(0.2f, 1f, 0.55f), 0.2f);

        public static ElementPalette Of(BattleElement e)
        {
            switch (e)
            {
                case BattleElement.Fire: return Fire;
                case BattleElement.Water: return Water;
                case BattleElement.Light: return Light;
                case BattleElement.Steel: return Steel;
                case BattleElement.Shadow: return Shadow;
                default: return Plain;
            }
        }
    }
}
