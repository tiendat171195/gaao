using System;
using System.Numerics;
using static PawAI.Pet.MotionMath;

namespace PawAI.Pet
{
    /// <summary>
    /// Theo dõi chỗ đứng thật của bé trong thế giới (24/12): avatar báo vị trí + hướng mỗi frame, ở đây tính ra
    ///  * hướng thân hiện (<see cref="Yaw"/>) xoay có đà theo hướng đích: bắt đầu êm, tới nơi hãm lại, không giật góc như chong chóng;
    ///  * vận tốc, gia tốc, tốc độ xoay đã lọc rung để uốn sống lưng, nghiêng người, rung thịt, đuôi trễ.
    /// Avatar không báo chỗ (công cụ xem trước, test cũ) thì coi như bé chạy thẳng theo Speed. C# thuần.
    /// </summary>
    public sealed class BodyTrack
    {
        /// <summary>Đã được báo chỗ đứng.</summary>
        public bool Placed { get; private set; }

        /// <summary>Vị trí gốc của avatar + hướng đích (độ, quanh Y).</summary>
        public Vector3 Pos { get; private set; }
        public float Goal { get; private set; }

        /// <summary>Hướng thân đang hiện (độ) và tốc độ xoay (độ/giây, + = sang phải).</summary>
        public float Yaw { get; private set; }
        public float YawRate { get; private set; }

        /// <summary>Thân còn phải xoay bấy nhiêu độ nữa mới tới hướng đích (+ = sang phải).</summary>
        public float Lag => Wrap(Goal - Yaw);

        /// <summary>Vận tốc thật (m/giây, thế giới), đã lọc; gia tốc theo trục của thân (X phải, Y lên, Z trước).</summary>
        public Vector3 Velocity { get; private set; }
        public Vector3 LocalAccel { get; private set; }

        /// <summary>
        /// Chỗ đứng dùng để đặt bàn chân: = Pos, trừ khi cảnh bắt bé chạy tại chỗ (Speed &gt; 0 mà vị trí đứng im — sân khấu, thẻ xem trước):
        /// lúc đó mặt đất coi như trôi ngược lại nên chân vẫn sải bước chứ không giậm tại chỗ.
        /// </summary>
        public Vector3 Ground => Pos + _drift;

        /// <summary>Vận tốc so với mặt đất đó (m/giây, thế giới).</summary>
        public Vector3 GroundVelocity { get; private set; }

        private Vector3 _drift;
        private float _still;

        /// <summary>Vừa bị dời chỗ tức thì (warp, vào cảnh): chân, đuôi, lò xo phải đặt lại.</summary>
        public bool Jumped { get; private set; }

        private bool _fresh, _has;
        private Vector3 _next, _slow;
        private float _nextYaw, _led;

        /// <summary>Avatar báo chỗ đứng (gọi trước Update mỗi frame).</summary>
        public void Place(Vector3 world, float yaw)
        {
            if (!Finite(world) || !float.IsFinite(yaw)) return;
            _next = world;
            _nextYaw = yaw;
            _fresh = true;
        }

        /// <summary>`turn` = tốc độ xoay tối đa (độ/giây). `led` = cảnh tự xoay bé theo 1 đường cong êm sẵn (đuổi đuôi): thân theo sát, không trễ.</summary>
        public void Update(float dt, float speed, float turn, bool led = false)
        {
            Jumped = false;
            Vector3 was = Pos;
            float goal = Goal;
            if (_fresh)
            {
                if (!Placed || !_has || (_next - Pos).Length() > 1.2f)
                {
                    Jumped = true;
                    was = _next;
                    Yaw = Goal = _nextYaw;
                    YawRate = 0f;
                    Velocity = _slow = Vector3.Zero;
                }
                Placed = true;
                _has = true;
                Pos = _next;
                Goal = _nextYaw;
            }
            else if (!Placed) Pos += new Vector3(0f, 0f, speed * dt);   // không ai báo: chạy thẳng tới trước
            _fresh = false;

            // xoay có đà: gia tốc về phía đích, hãm vừa tới nơi thì dừng (lò xo tắt dần tới hạn, chặn tốc độ)
            float lag = Lag, w = Math.Max(6f, turn / 55f);
            _led = Damp(_led, led && !Jumped ? Clamp(Wrap(Goal - goal) / dt, -500f, 500f) : 0f, led ? 30f : 8f, dt);   // tốc độ xoay của cảnh: bù trước phần trễ của lò xo
            float acc = w * w * lag - 2f * w * (YawRate - _led);
            YawRate = Clamp(YawRate + acc * dt, -turn, turn);
            float step = YawRate * dt;
            if (Math.Abs(lag) < 0.05f && Math.Abs(YawRate) < 1f)
            {
                Yaw = Goal;
                YawRate = 0f;
            }
            else Yaw = Wrap(Yaw + step);
            if (Math.Abs(Lag) > 150f) Yaw = Wrap(Goal - 150f * Math.Sign(lag == 0f ? 1f : lag));   // không bao giờ quay lưng hẳn với hướng thật

            Vector3 v = (Pos - was) / dt;
            Velocity = Damp(Velocity, v, 14f, dt);
            Vector3 before = _slow;
            _slow = Damp(_slow, Velocity, 9f, dt);
            Vector3 a = (_slow - before) / dt;
            LocalAccel = Rotate(Inv(Euler(0f, Yaw, 0f)), a);

            // chạy tại chỗ: vị trí gần như đứng im quá 0,15 giây mà vẫn bảo đang đi
            bool stuck = Placed && speed > 0.3f && new Vector2(Velocity.X, Velocity.Z).Length() < 0.25f * speed;
            _still = stuck ? _still + dt : 0f;
            Vector3 slip = _still > 0.15f ? Rotate(Euler(0f, Yaw, 0f), new Vector3(0f, 0f, speed)) - new Vector3(Velocity.X, 0f, Velocity.Z) : Vector3.Zero;
            _drift += slip * dt;
            GroundVelocity = new Vector3(Velocity.X, 0f, Velocity.Z) + slip;
        }

        /// <summary>Vận tốc theo trục thân (X phải, Z trước).</summary>
        public Vector3 LocalVelocity => Rotate(Inv(Euler(0f, Yaw, 0f)), Velocity);

        public static float Wrap(float deg)
        {
            deg %= 360f;
            return deg > 180f ? deg - 360f : deg < -180f ? deg + 360f : deg;
        }
    }
}
