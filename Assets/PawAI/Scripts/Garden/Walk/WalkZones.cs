using System;
using System.Collections.Generic;
using System.Numerics;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden
{
    /// <summary>Cảnh riêng của từng khúc đường (23/12, Dat: "cảnh đẹp hơn... mang tính khám phá"): đi vài chục mét là sang một cảnh khác hẳn.</summary>
    public enum WalkZone : byte
    {
        Gate = 0, Cherry = 1, Meadow = 2, Oak = 3, Fern = 4, Stream = 5, Falls = 6, Birch = 7, Silver = 8, Pink = 9, Maple = 10, Pine = 11,
        Clearing = 12, Hilltop = 13, Lavender = 14, Hydrangea = 15, DaQuy = 16, HillMeadow = 17, Pond = 18, Poppy = 19,
    }

    /// <summary>1 khúc đường mòn [S0, S1] (m) của đoạn `Edge` thuộc cảnh `Zone`.</summary>
    public readonly struct WalkStretch
    {
        public readonly int Edge;
        public readonly float S0, S1;
        public readonly WalkZone Zone;

        public WalkStretch(int edge, float s0, float s1, WalkZone zone)
        {
            Edge = edge;
            S0 = s0;
            S1 = s1;
            Zone = zone;
        }
    }

    /// <summary>
    /// Bảng cảnh của tuyến "Đồi Cỏ và Suối": màu đất, mặt đường, cây trồng, âm thanh, hạt bay trong gió đều đọc từ đây nên luôn khớp nhau.
    /// Rặng anh đào → đồng hoa → sồi già | dương xỉ → ven suối → thác → rừng bạch dương | cỏ lau → đồi cỏ hồng → hàng phong | rừng thông → trảng trống →
    /// đỉnh đồi | dốc oải hương → cẩm tú cầu → dã quỳ | đồi hoa → ao sen → đồng anh túc.
    /// </summary>
    public static class WalkZones
    {
        public static readonly WalkStretch[] All =
        {
            new WalkStretch(0, 0f, 5f, WalkZone.Gate), new WalkStretch(0, 5f, 26f, WalkZone.Cherry), new WalkStretch(0, 26f, 47f, WalkZone.Meadow), new WalkStretch(0, 47f, 999f, WalkZone.Oak),
            new WalkStretch(1, 0f, 8f, WalkZone.Oak), new WalkStretch(1, 8f, 28f, WalkZone.Fern), new WalkStretch(1, 28f, 61f, WalkZone.Stream), new WalkStretch(1, 61f, 74f, WalkZone.Falls),
            new WalkStretch(1, 74f, 999f, WalkZone.Birch),
            new WalkStretch(2, 0f, 14f, WalkZone.Silver), new WalkStretch(2, 14f, 42f, WalkZone.Pink), new WalkStretch(2, 42f, 60f, WalkZone.Silver), new WalkStretch(2, 60f, 999f, WalkZone.Maple),
            new WalkStretch(3, 0f, 86f, WalkZone.Pine), new WalkStretch(3, 86f, 99f, WalkZone.Clearing), new WalkStretch(3, 99f, 999f, WalkZone.Hilltop),
            new WalkStretch(4, 0f, 999f, WalkZone.Hilltop),
            new WalkStretch(5, 0f, 7f, WalkZone.Hilltop), new WalkStretch(5, 7f, 38f, WalkZone.Lavender), new WalkStretch(5, 38f, 63f, WalkZone.Hydrangea), new WalkStretch(5, 63f, 999f, WalkZone.DaQuy),
            new WalkStretch(6, 0f, 7f, WalkZone.Hilltop), new WalkStretch(6, 7f, 28f, WalkZone.HillMeadow), new WalkStretch(6, 28f, 60f, WalkZone.Pond), new WalkStretch(6, 60f, 98f, WalkZone.Poppy),
            new WalkStretch(6, 98f, 999f, WalkZone.Gate),
        };

        public static WalkZone At(int edge, float s)
        {
            foreach (WalkStretch t in All)
                if (t.Edge == edge && s < t.S1) return t.Zone;
            return WalkZone.Gate;
        }

        /// <summary>Độ đậm 0..1 của khúc `t` tại mét `s` (chuyển cảnh mềm trên `soft` × 2 mét).</summary>
        public static float Weight(in WalkStretch t, float s, float soft = 2.5f) =>
            (t.S0 <= 0f ? 1f : Smooth(t.S0 - soft, t.S0 + soft, s)) * (t.S1 >= 999f ? 1f : Smooth(t.S1 + soft, t.S1 - soft, s));

        /// <summary>Đồi cỏ hồng phủ cả gò phía đông chứ không chỉ 2 mép đường.</summary>
        public static float Pink(float x, float z)
        {
            float dx = (x - 34f) / 19f, dz = (z - 73.5f) / 13f;
            return Smooth(1.06f, 0.78f, (float)Math.Sqrt(dx * dx + dz * dz) + 0.22f * (Fbm(x * 0.12f, z * 0.12f, 2, 7431) - 0.5f));
        }

        /// <summary>Rừng thông: sườn bắc + vạt vòng phía tây tới trảng trống.</summary>
        public static float Pine(WalkMap m, float x, float z)
        {
            float n = (Fbm(x * 0.12f + 7f, z * 0.12f, 2, 7433) - 0.5f) * 7f;
            float north = Smooth(109f, 119f, z + n) * Smooth(14f, 4f, x);
            float west = Smooth(13f, 6f, SegmentDistance(new Vector2(x, z), new Vector2(-57f, 114f), new Vector2(-73f, 107.5f), out _) + n * 0.4f);
            return Math.Max(north, west);
        }

        /// <summary>Tên hiện nhẹ góc màn hình lần đầu bước vào cảnh (null = không có tên riêng).</summary>
        public static string Title(WalkZone z)
        {
            switch (z)
            {
                case WalkZone.Cherry: return "Rặng anh đào";
                case WalkZone.Meadow: return "Đồng cỏ hoa";
                case WalkZone.Stream: return "Bên dòng suối";
                case WalkZone.Birch: return "Rừng bạch dương";
                case WalkZone.Pink: return "Đồi cỏ hồng";
                case WalkZone.Maple: return "Hàng phong đỏ";
                case WalkZone.Pine: return "Rừng thông";
                case WalkZone.Hilltop: return "Đỉnh đồi lộng gió";
                case WalkZone.Lavender: return "Dốc oải hương";
                case WalkZone.Hydrangea: return "Lối cẩm tú cầu";
                case WalkZone.Pond: return "Ao sen";
                case WalkZone.Poppy: return "Đồng anh túc";
                default: return null;
            }
        }
    }
}
