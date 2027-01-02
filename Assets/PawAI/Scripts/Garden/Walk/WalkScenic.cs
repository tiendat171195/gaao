using System;
using System.Numerics;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden
{
    /// <summary>
    /// Cảnh đẹp nằm về phía nào của đường mòn (2/1, Dat: "làm lại góc camera để người dùng ngắm cảnh"): máy quay mặc định nghiêng dần về phía đó trong lúc bé đi
    /// (suối, thác, ao sen, đồi cỏ hồng, thung lũng nhìn từ đỉnh đồi) thay vì nhìn mãi theo lưng bé. C# thuần.
    /// </summary>
    public static class WalkScenic
    {
        /// <summary>Máy lệch khỏi hướng đi nhiều nhất bấy nhiêu độ: quá nữa thì bé đi ngang màn hình, không còn thấy đường phía trước.</summary>
        public const float MostYaw = 48f;

        /// <summary>Không có gì đặc biệt thì máy đứng chếch sau lưng bấy nhiêu độ, đổi bên từ từ theo quãng đường.</summary>
        public const float RestYaw = 24f;

        /// <summary>Cảnh đáng ngắm nhất quanh chỗ này. false = khúc đường thường.</summary>
        public static bool View(WalkMap map, int edge, float s, Vector2 pos, out Vector2 at)
        {
            at = default;
            switch (WalkZones.At(edge, s))
            {
                case WalkZone.Stream:
                    at = Nearest(map, pos);
                    return true;
                case WalkZone.Falls:
                    at = map.Stream[0];
                    return true;
                case WalkZone.Pond:
                    at = map.PondCenter;
                    return true;
                case WalkZone.Pink:
                    at = new Vector2(34f, 73.5f);   // đỉnh gò cỏ hồng
                    return true;
                case WalkZone.Hilltop:
                    at = new Vector2(-58f, 58f) + Vector2.Normalize(new Vector2(11f, -11f)) * 40f;   // thung lũng, hồ dưới chân đồi (hướng ghế đá nhìn ra)
                    return true;
                default:
                    return false;
            }
        }

        /// <summary>Khúc suối gần nhất, lấy chếch về phía hạ nguồn một chút cho thấy dòng chảy.</summary>
        private static Vector2 Nearest(WalkMap map, Vector2 pos)
        {
            int best = 0;
            float d = float.MaxValue;
            for (int i = 0; i < map.Stream.Count; i++)
            {
                float q = Vector2.DistanceSquared(map.Stream[i], pos);
                if (q >= d) continue;
                d = q;
                best = i;
            }
            return map.Stream[best];
        }

        /// <summary>
        /// Máy nên xoay khỏi hướng đi bao nhiêu độ (dương = nhìn chếch sang phải). Gần tới cảnh thì xoay nhiều, cảnh đã ở sau lưng thì thôi.
        /// `facing` = hướng bé đi (đã chuẩn hoá).
        /// </summary>
        public static float Yaw(WalkMap map, int edge, float s, Vector2 pos, Vector2 facing)
        {
            float rest = RestYaw * (float)Math.Sin((edge * 37f + s) * 0.055f + 1.2f);
            rest = rest >= 0f ? Math.Max(rest, 13f) : Math.Min(rest, -13f);
            if (!View(map, edge, s, pos, out Vector2 at)) return rest;
            Vector2 d = at - pos;
            float len = d.Length();
            if (len < 0.5f || facing.LengthSquared() < 1e-6f) return rest;
            float turn = Turn(facing, d / len), off = Math.Abs(turn);
            float want = Math.Sign(turn) * Math.Min(MostYaw, Math.Max(18f, off * 0.62f));
            float k = Smooth(170f, 120f, off) * Smooth(60f, 30f, len);
            return Lerp(rest, want, k);
        }

        /// <summary>Góc từ hướng `a` sang hướng `b` (độ, dương = sang phải).</summary>
        public static float Turn(Vector2 a, Vector2 b) =>
            (float)(Math.Atan2(a.Y * b.X - a.X * b.Y, a.X * b.X + a.Y * b.Y) * 180.0 / Math.PI);
    }
}
