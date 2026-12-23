using System;
using System.Collections.Generic;
using System.Numerics;
using static PawAI.Garden.TerrainMath;

namespace PawAI.Garden
{
    // Phần "tính" của việc nhỏ ở chốn nhỏ (23/12, C# thuần, có test). Không điểm, không thua, không đếm giờ: đẩy lệch nhịp vẫn đu, chạm sai vẫn ra nốt hay.

    /// <summary>Xích đu: con lắc thật theo chiều dài dây. Góc dương = đu ra phía trước (phía cảnh bé ngắm).</summary>
    public sealed class SwingMotion
    {
        /// <summary>Đu cao nhất ~30 độ: êm, bé không sợ.</summary>
        public const float MaxAngle = 0.52f;
        private const float Gravity = 9.8f, Friction = 0.05f, Breeze = 0.035f;

        private readonly float _rope;

        public float Angle { get; private set; }
        public float Velocity { get; private set; }

        public SwingMotion(float rope) => _rope = Math.Max(0.5f, rope);

        /// <summary>1 nhịp đu đủ vòng (giây).</summary>
        public float Period => 2f * Pi * (float)Math.Sqrt(_rope / Gravity);

        /// <summary>Góc cao nhất sẽ đu tới (suy từ năng lượng đang có).</summary>
        public float Amplitude => (float)Math.Acos(Clamp(1f - Height, -1f, 1f));

        /// <summary>Năng lượng đang có, tính bằng độ cao (phần chiều dài dây) sẽ lên tới.</summary>
        private float Height => 0.5f * Velocity * Velocity * _rope / Gravity + 1f - (float)Math.Cos(Angle);

        /// <param name="wind">0..1: gió nhẹ giữ xích đu trống luôn đung đưa một chút.</param>
        public void Step(float dt, float wind = 0f)
        {
            for (float left = Math.Min(dt, 0.25f); left > 0f; left -= 1f / 120f)
            {
                float h = Math.Min(left, 1f / 120f);
                float calm = Amplitude < Breeze * (0.4f + wind) ? -0.35f : Friction;   // gần đứng yên thì gió đẩy lại, đang đu thì chậm dần
                Velocity += (-Gravity / _rope * (float)Math.Sin(Angle) - calm * Velocity) * h;
                if (Math.Abs(Velocity) < 1e-4f && Math.Abs(Angle) < 1e-4f) Velocity = 0.01f;
                Angle += Velocity * h;
            }
        }

        /// <summary>Người chơi đẩy 1 cái, luôn thuận chiều đang đu nên không bao giờ hãm lại. Trả về độ khớp nhịp 0..1 (khớp nhất: xích đu vừa quay về, bắt đầu lao tới).</summary>
        public float Push()
        {
            float dir = Math.Abs(Velocity) > 0.1f ? Math.Sign(Velocity) : Angle > 0.02f ? -1f : 1f;
            float fit = dir > 0f ? Smooth(MaxAngle, 0f, Angle) : 0.25f;
            float goal = Math.Min(MaxAngle, Amplitude + 0.06f + 0.08f * fit);
            float speed = 2f * Gravity / _rope * ((float)Math.Cos(Angle) - (float)Math.Cos(goal));
            Velocity = dir * Math.Max(Math.Abs(Velocity), (float)Math.Sqrt(Math.Max(0f, speed)));
            return fit;
        }
    }

    public enum BreathStep : byte { In = 0, Hold = 1, Out = 2, Rest = 3 }

    /// <summary>Thở cùng bé bên thác: hít 4 giây, giữ 1,5 giây, thở ra 5,5 giây (ra dài hơn vào thì người dịu xuống), nghỉ 1 giây.</summary>
    public sealed class BreathGuide
    {
        public const float InTime = 4f, HoldTime = 1.5f, OutTime = 5.5f, RestTime = 1f, Cycle = InTime + HoldTime + OutTime + RestTime;

        /// <summary>Số nhịp thở thì cầu vồng hiện trong hơi nước.</summary>
        public const int Enough = 3;

        private float _t;

        /// <summary>Số nhịp thở trọn vẹn đã xong.</summary>
        public int Breaths => (int)((_t + 1e-3f) / Cycle);

        public BreathStep Step
        {
            get
            {
                float u = _t - Breaths * Cycle;
                return u < InTime ? BreathStep.In : u < InTime + HoldTime ? BreathStep.Hold : u < InTime + HoldTime + OutTime ? BreathStep.Out : BreathStep.Rest;
            }
        }

        /// <summary>Đóa sáng nở bao nhiêu: 0 = khép, 1 = nở hết (lồng ngực đầy hơi).</summary>
        public float Open
        {
            get
            {
                float u = _t - Breaths * Cycle;
                if (u < InTime) return Smooth(0f, InTime, u);
                u -= InTime + HoldTime;
                return u < 0f ? 1f : Smooth(OutTime, 0f, u);
            }
        }

        /// <summary>Trôi `dt` giây; true = vừa sang nhịp khác (hít / giữ / thở ra).</summary>
        public bool Tick(float dt)
        {
            BreathStep was = Step;
            _t += Math.Max(0f, dt);
            return Step != was;
        }
    }

    /// <summary>Cao độ các nốt: thang ngũ cung nên chạm kiểu gì, nhanh chậm ra sao nghe cũng êm.</summary>
    public static class NookTunes
    {
        private static readonly int[] ChimeSteps = { -5, -3, 0, 2, 4, 7, 9 };
        private static readonly int[] GlowSteps = { -12, -10, -8, -5, -3, 0, 2, 4, 7, 9, 12 };

        /// <summary>Ống chuông thứ i (0 = dài nhất, trầm nhất).</summary>
        public static float Chime(int i) => Ratio(ChimeSteps[Math.Max(0, Math.Min(ChimeSteps.Length - 1, i))]);

        /// <summary>Nấm sáng: `rank` = thứ hạng cỡ (0 = to nhất, trầm nhất).</summary>
        public static float Glow(int rank) => Ratio(GlowSteps[Math.Max(0, Math.Min(GlowSteps.Length - 1, rank))]);

        /// <summary>3 đóa sen: 3 nốt của 1 hợp âm.</summary>
        public static float Lotus(int i) => Ratio(new[] { 0, 4, 7 }[Math.Abs(i) % 3]);

        public static float Ratio(int semitones) => (float)Math.Pow(2.0, semitones / 12.0);
    }

    /// <summary>
    /// Thuyền lá trên ao sen: chạm mặt nước thì gợn sóng đẩy thuyền ra xa chỗ chạm. Thuyền không chìm, không lật, tới bờ thì nảy nhẹ ra,
    /// trôi tới đóa sen nào thì đóa đó nở bừng.
    /// </summary>
    public sealed class LeafBoat
    {
        private const float Drag = 0.42f, MaxSpeed = 0.75f, Radius = 0.22f, Reach = 0.85f;

        private readonly Vector2 _center;
        private readonly float _pond;
        private readonly WalkDeck _pier;
        private readonly IReadOnlyList<Vector2> _lotus;
        private readonly bool[] _visited;

        public Vector2 Pos { get; private set; }
        public Vector2 Vel { get; private set; }

        /// <summary>Hướng mũi thuyền (rad, 0 = +Z), quay từ từ theo chiều trôi.</summary>
        public float Heading { get; private set; }

        /// <summary>Số đóa sen đã ghé.</summary>
        public int Visited { get; private set; }

        public LeafBoat(WalkMap map, Vector2 start, float heading, IReadOnlyList<Vector2> lotus)
        {
            _center = map.PondCenter;
            _pond = map.PondRadius;
            _pier = map.Decks.Count > 0 ? map.Decks[0] : null;
            _lotus = lotus;
            _visited = new bool[lotus.Count];
            Pos = start;
            Heading = heading;
        }

        /// <summary>Gợn sóng từ chỗ chạm: càng gần càng đẩy mạnh, cách 3 m thì hết.</summary>
        public void Ripple(Vector2 at, float power = 1f)
        {
            Vector2 away = Pos - at;
            float d = away.Length();
            if (d > 3f) return;
            Vector2 dir = d > 0.05f ? away / d : new Vector2((float)Math.Sin(Heading), (float)Math.Cos(Heading));
            Vel += dir * (0.5f * power * (1f - Smooth(0.3f, 3f, d)));
            float v = Vel.Length();
            if (v > MaxSpeed) Vel *= MaxSpeed / v;
        }

        /// <summary>Trôi `dt` giây; trả về số thứ tự đóa sen vừa ghé lần đầu, −1 = không có.</summary>
        public int Step(float dt, Vector2 breeze)
        {
            dt = Clamp(dt, 0f, 0.1f);
            Vel += (breeze * 0.05f - Vel * Drag) * dt;
            Vector2 p = Pos + Vel * dt;
            // bờ ao: nảy nhẹ vào trong
            Vector2 c = p - _center;
            float r = c.Length(), room = _pond - 0.55f;
            if (r > room)
            {
                Vector2 n = c / r;
                p = _center + n * room;
                float outward = Vector2.Dot(Vel, n);
                if (outward > 0f) Vel -= n * (outward * 1.4f);
            }
            // chân cầu ao: trượt dọc theo cầu, không chui xuống dưới
            if (_pier != null)
            {
                float d = SegmentDistance(p, _pier.A, _pier.B, out float t), gap = _pier.Width * 0.5f + Radius;
                if (d < gap)
                {
                    Vector2 near = _pier.A + (_pier.B - _pier.A) * t, n = d > 1e-3f ? (p - near) / d : Vector2.Normalize(_pier.B - _pier.A);
                    p = near + n * gap;
                    float inward = Vector2.Dot(Vel, n);
                    if (inward < 0f) Vel -= n * (inward * 1.3f);
                }
            }
            int found = -1;
            for (int i = 0; i < _lotus.Count; i++)
            {
                Vector2 v = p - _lotus[i];
                float d = v.Length();
                if (d < Reach && !_visited[i])
                {
                    _visited[i] = true;
                    Visited++;
                    found = i;
                }
                if (d < 0.5f && d > 1e-3f)   // chạm lá sen: khựng lại, lách ra
                {
                    p = _lotus[i] + v / d * 0.5f;
                    float inward = Vector2.Dot(Vel, v / d);
                    if (inward < 0f) Vel -= v / d * (inward * 1.2f);
                }
            }
            Pos = p;
            float speed = Vel.Length();
            if (speed > 0.03f)
            {
                float want = (float)Math.Atan2(Vel.X, Vel.Y), diff = (float)Math.IEEERemainder(want - Heading, 2.0 * Math.PI);
                Heading += diff * (1f - (float)Math.Exp(-dt * 2.2f * Math.Min(1f, speed * 4f)));
            }
            return found;
        }
    }
}
