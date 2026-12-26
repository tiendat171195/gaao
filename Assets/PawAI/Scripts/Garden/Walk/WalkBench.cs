using System;
using System.Collections.Generic;
using System.Numerics;
using PawAI.Pet;

namespace PawAI.Garden
{
    /// <summary>
    /// Ghế gỗ ven đường là VẬT CỨNG (26/12, Dat: "bé đi xuyên qua ghế và ngồi xuyên qua ghế"): kích thước thật của ghế, chỗ bé đứng trước khi nhảy lên,
    /// và lối đi vòng quanh ghế. Tâm ghế = WalkSpot.At, mặt ghế quay về WalkSpot.Look. C# thuần, test được.
    /// </summary>
    public static class WalkBench
    {
        /// <summary>Nửa chiều dài ghế; mép sau (chân lưng tựa) và mép trước của cả cái ghế, tính từ tâm theo hướng ghế quay mặt (m).</summary>
        public const float Half = 0.8f, Back = -0.4f, Front = 0.4f;

        /// <summary>Phần mặt ghế ngồi được: từ mặt trước lưng tựa tới mép trước, cao bao nhiêu (model Walk_Bench, trong vườn là Decor_Bench).</summary>
        public const float SeatBack = -0.09f, SeatFront = 0.39f, SeatY = 0.48f;

        /// <summary>Ghế dựng bằng mã (chưa có model): lưng tựa lùi sâu hơn, mặt ghế ngắn hơn phía trước.</summary>
        public const float CodeSeatBack = -0.24f, CodeSeatFront = 0.2f;

        /// <summary>Bé đứng trước ghế bấy nhiêu mét rồi mới nhảy lên: mũi con lớn nhất cũng chưa chạm mép ghế.</summary>
        public const float Step = 1.25f;

        /// <summary>Đi vòng thì cách mép ghế chừng này (nửa bề ngang con lớn nhất + lông + lúc xoay người).</summary>
        public const float Clear = 0.34f;

        /// <summary>Hướng ghế quay mặt, và bên phải của ghế.</summary>
        public static Vector2 Facing(WalkSpot p) => Vector2.Normalize(p.Look - p.At);
        public static Vector2 Right(WalkSpot p)
        {
            Vector2 f = Facing(p);
            return new Vector2(f.Y, -f.X);
        }

        /// <summary>Toạ độ theo ghế: X = dọc ghế (phải +), Y = trước mặt ghế (+).</summary>
        public static Vector2 Local(WalkSpot p, Vector2 q)
        {
            Vector2 d = q - p.At;
            return new Vector2(Vector2.Dot(d, Right(p)), Vector2.Dot(d, Facing(p)));
        }

        public static Vector2 World(WalkSpot p, Vector2 l) => p.At + Right(p) * l.X + Facing(p) * l.Y;

        /// <summary>Ghế thành 2 khối cứng để đầu, thân, đuôi bé né: mặt ghế (kể cả chân) và lưng tựa. `top` = độ cao mặt ghế, `back` = mặt trước lưng tựa.</summary>
        public static Solid[] Solids(WalkSpot p, float top, float back)
        {
            Vector2 f = Facing(p), seat = p.At + f * (0.5f * (Back + Front)), rest = p.At + f * (0.5f * (Back + back));
            Quaternion q = Quaternion.CreateFromAxisAngle(Vector3.UnitY, (float)Math.Atan2(f.X, f.Y));
            const float leg = 0.46f, tall = 0.52f;
            return new[]
            {
                Solid.Box(new Vector3(seat.X, top - 0.5f * leg - 0.01f, seat.Y), new Vector3(Half, 0.5f * leg, 0.5f * (Front - Back)), q),
                Solid.Box(new Vector3(rest.X, top + 0.5f * tall, rest.Y), new Vector3(Half, 0.5f * tall, 0.5f * (back - Back)), q),
            };
        }

        /// <summary>Bé khổ `box` ngồi ghế này thì gốc avatar ở đâu, thân quay hướng nào (độ, 0 = +Z). `side` = +1 quay sang phải ghế, −1 sang trái.</summary>
        public static Vector2 Sit(WalkSpot p, in SitBox box, float seatBack, float seatFront, float side, out float yaw)
        {
            SeatPose s = SeatFit.Bench(box, seatBack, seatFront, Half, side);
            Vector2 f = Facing(p);
            yaw = (float)Math.Atan2(f.X, f.Y) * 180f / (float)Math.PI + s.Turn;
            return p.At + Right(p) * s.Side + f * s.Ahead;
        }

        /// <summary>Cách mép ghế bao xa (m); 0 = đang nằm trong ghế.</summary>
        public static float Distance(WalkSpot p, Vector2 q)
        {
            Vector2 l = Local(p, q);
            float dx = Math.Max(0f, Math.Abs(l.X) - Half), dy = Math.Max(0f, Math.Max(Back - l.Y, l.Y - Front));
            return (float)Math.Sqrt(dx * dx + dy * dy);
        }

        /// <summary>Đi thẳng từ a tới b có phạm vào ghế (nới thêm `pad` m) không.</summary>
        public static bool Crosses(WalkSpot p, Vector2 a, Vector2 b, float pad)
        {
            Vector2 s = Local(p, a), d = Local(p, b) - s;
            float t0 = 0f, t1 = 1f;
            return Slab(s.X, d.X, -Half - pad, Half + pad, ref t0, ref t1) && Slab(s.Y, d.Y, Back - pad, Front + pad, ref t0, ref t1) && t1 - t0 > 1e-4f;
        }

        private static bool Slab(float s, float d, float lo, float hi, ref float t0, ref float t1)
        {
            if (Math.Abs(d) < 1e-6f) return s > lo && s < hi;
            float a = (lo - s) / d, b = (hi - s) / d;
            t0 = Math.Max(t0, Math.Min(a, b));
            t1 = Math.Min(t1, Math.Max(a, b));
            return t0 < t1;
        }

        /// <summary>Các điểm phải ghé qua để đi từ a tới b mà vòng quanh ghế (không kể b). Rỗng = đi thẳng được.</summary>
        public static List<Vector2> Around(WalkSpot p, Vector2 a, Vector2 b)
        {
            var way = new List<Vector2>();
            // đang đứng sát ghế (vd đường mòn chạy gần): nới ít lại để còn lối ra
            float pad = Math.Max(0.02f, Math.Min(Clear, Math.Min(Distance(p, a), Distance(p, b)) - 0.01f));
            if (!Crosses(p, a, b, pad)) return way;
            float x = Half + pad + 0.02f, back = Back - pad - 0.02f, front = Front + pad + 0.02f;
            Vector2[] c = { World(p, new Vector2(-x, back)), World(p, new Vector2(-x, front)), World(p, new Vector2(x, front)), World(p, new Vector2(x, back)) };
            float best = float.MaxValue;
            for (int i = 0; i < 4; i++)
            {
                if (Crosses(p, a, c[i], pad)) continue;
                float first = Vector2.Distance(a, c[i]);
                if (!Crosses(p, c[i], b, pad) && first + Vector2.Distance(c[i], b) < best)
                {
                    best = first + Vector2.Distance(c[i], b);
                    way.Clear();
                    way.Add(c[i]);
                }
                foreach (int j in new[] { (i + 1) % 4, (i + 3) % 4 })
                {
                    float len = first + Vector2.Distance(c[i], c[j]) + Vector2.Distance(c[j], b);
                    if (Crosses(p, c[j], b, pad) || len >= best) continue;
                    best = len;
                    way.Clear();
                    way.Add(c[i]);
                    way.Add(c[j]);
                }
            }
            return way;
        }
    }
}
