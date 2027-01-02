using System;
using System.Numerics;
using PawAI.Garden.Scenery;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden
{
    /// <summary>Độ to của từng tiếng nền ở 1 chỗ trên đường đi dạo.</summary>
    public struct WalkTones
    {
        /// <summary>Tiếng lặp: suối + thác, ao, lá xào xạc (0..1); gió nền nhân với hệ số `Wind`; chim nhỏ hót dày hay thưa (hệ số).</summary>
        public float Stream, Pond, Leaves, Wind, Birds;

        /// <summary>Tiếng thỉnh thoảng vọng từ xa: cu gáy, gõ kiến (0 = không có ở cảnh này).</summary>
        public float Dove, Pecker;
    }

    /// <summary>
    /// Âm thanh theo chỗ (23/12, Dat: "thật hơn... chữa lành"): nhắm mắt cũng biết đang ở đâu. Rừng bạch dương lá reo, rừng thông trầm và có cu gáy, trên đỉnh đồi chỉ còn gió,
    /// xuống suối nghe róc rách, càng ngược lên nguồn thác càng rõ, ra ao thì nước lặng. C# thuần, có test; WalkSkyView phát.
    /// </summary>
    public static class WalkSoundscape
    {
        /// <summary>Bao xa thì hết nghe suối / thác / ao (m).</summary>
        public const float StreamReach = 16f, FallsReach = 36f, PondReach = 10f;

        /// <summary>Công viên: lá cây quanh rào, đài phun nước rì rào ở giữa (mượn tiếng suối), ao lặng ở góc đông bắc.</summary>
        public static WalkTones Park(Vector2 at, float wind, float puff, float night, float rain)
        {
            float dry = 1f - 0.55f * Clamp01(rain), k = Clamp01(wind * (0.45f + 0.9f * puff));
            return new WalkTones
            {
                Stream = 0.34f * Smooth(15f, 2f, at.Length()),
                Pond = 0.4f * Smooth(PondReach + 3f, 3f, Vector2.Distance(at, PawAI.Core.ParkPlan.Spots[(int)PawAI.Core.ParkSpotKind.Pond])),
                Leaves = Clamp01(0.5f * k * dry), Wind = 0.75f, Birds = 1.1f * dry * (1f - night), Dove = 0.6f * (1f - night), Pecker = 0.2f * (1f - night),
            };
        }

        private readonly struct Row
        {
            public readonly float Leaves, Wind, Birds, Dove, Pecker;

            public Row(float leaves, float wind, float birds, float dove = 0f, float pecker = 0f)
            {
                Leaves = leaves;
                Wind = wind;
                Birds = birds;
                Dove = dove;
                Pecker = pecker;
            }
        }

        private static Row Of(WalkZone z)
        {
            switch (z)
            {
                case WalkZone.Cherry: return new Row(0.5f, 0.9f, 1.1f);
                case WalkZone.Meadow: return new Row(0.15f, 1.15f, 0.9f, 0.3f);
                case WalkZone.Oak: return new Row(0.85f, 0.8f, 1.1f, 0.4f, 0.5f);
                case WalkZone.Fern: return new Row(0.55f, 0.7f, 1f, 0.5f, 0.3f);
                case WalkZone.Stream: return new Row(0.4f, 0.8f, 0.9f, 0.2f);
                case WalkZone.Falls: return new Row(0.35f, 0.7f, 0.5f);
                case WalkZone.Birch: return new Row(0.95f, 0.7f, 1.2f, 0.4f, 1f);
                case WalkZone.Silver: return new Row(0.2f, 1.25f, 0.7f);
                case WalkZone.Pink: return new Row(0.2f, 1.35f, 0.6f, 0.2f);
                case WalkZone.Maple: return new Row(0.8f, 0.8f, 1f, 0.4f, 0.4f);
                case WalkZone.Pine: return new Row(0.7f, 0.6f, 0.8f, 1f, 0.7f);
                case WalkZone.Clearing: return new Row(0.45f, 0.9f, 1.1f, 0.8f, 0.5f);
                case WalkZone.Hilltop: return new Row(0.08f, 1.5f, 0.45f, 0.3f);
                case WalkZone.Lavender: return new Row(0.12f, 1.1f, 0.8f);
                case WalkZone.Hydrangea: return new Row(0.35f, 0.9f, 0.9f);
                case WalkZone.DaQuy: return new Row(0.35f, 1f, 0.9f, 0.3f);
                case WalkZone.HillMeadow: return new Row(0.1f, 1.3f, 0.8f, 0.2f);
                case WalkZone.Pond: return new Row(0.25f, 0.8f, 0.8f);
                case WalkZone.Poppy: return new Row(0.15f, 1.1f, 0.9f, 0.2f);
                default: return new Row(0.3f, 1f, 1f);
            }
        }

        /// <param name="swell">Đợt gió đang nổi 0..1.</param>
        public static WalkTones At(WalkMap map, Vector2 p, WalkZone zone, float wind, float swell, float night, float rain)
        {
            Row r = Of(zone);
            float calm = 1f - 0.35f * Clamp01(rain);   // mưa át bớt tiếng nước
            float bank = 0.3f * (1f - Smooth(1.5f, StreamReach, map.StreamDistance(p.X, p.Y, StreamReach + 1f, out _)));
            float falls = 0.55f * (1f - Smooth(4f, FallsReach, Vector2.Distance(p, map.FallsFoot)));
            float edge = Vector2.Distance(p, map.PondCenter) - map.PondRadius;
            return new WalkTones
            {
                Stream = Math.Max(bank, falls) * calm,
                Pond = 0.18f * (1f - Smooth(0f, PondReach, edge)) * calm,
                Leaves = WindGusts.RustleVolume(wind, swell, r.Leaves) * (0.2f + 0.45f * r.Leaves),
                Wind = r.Wind * (1f + 0.5f * Clamp01(swell)),
                Birds = r.Birds,
                Dove = r.Dove * Quiet(night, rain),
                Pecker = r.Pecker * Quiet(night, rain),
            };
        }

        /// <summary>Đêm và mưa thì cu gáy, gõ kiến im.</summary>
        private static float Quiet(float night, float rain) => night > 0.45f || rain > 0.3f ? 0f : 1f;
    }
}
